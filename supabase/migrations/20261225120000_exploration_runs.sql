-- Ruleset 14. Batch ordinary battles as before. A special encounter, a choice,
-- an offer or a change of rush closes the batch early. The unspent part of the
-- reservation comes back on settlement, never on abandonment.
alter table game.visit add column design int not null default 0 check(design between 0 and 3);
create or replace function game.journey_view() returns jsonb language sql stable security definer set search_path='' as $$
 with current_path as (
  select coalesce(j.path,game.empty_trail()) path,j.jewels,j.stones,j.keys,j.tower,j.night,j.lake,j.announce,j.title,j.frame,j.tint
   from (select game.uid() uid) a left join game.journey j on j.user_id=a.uid
 )
 select (to_jsonb(s.path)-array['answer','boxes','key_target','followup','shift'])||
   jsonb_build_object('jewels',coalesce(s.jewels,0),'stones',coalesce(s.stones,0),'keys',coalesce(s.keys,0),
    'tower',s.tower,'night',s.night,'lake',s.lake,'announce',s.announce,'title',s.title,'frame',s.frame,'tint',s.tint,
    'limit',r.sky_limit,'gauge_max',r.gauge_max,'blessing_turns',r.blessing_turns,
    'next_name',(select title from game.place where id=coalesce(nullif((s.path).retry_sky,''),(s.path).destination) and stars<7),
    'merchant_design',(select design from game.visit where user_id=game.uid() and site='peddler'),
    'tower_points',r.tower_points,'box_gold',r.box_gold,'box_jewels',r.box_jewels,
    'stamina_ads',game.ad_left('stamina'),'extensions',game.ad_left('extend'),
    'ad_stamina',r.ad_stamina,'ad_turns',r.ad_turns,
    'stamina_ready',exists(select 1 from game.ad_event where user_id=game.uid() and benefit='stamina' and redeemed is null),
    'extend_ready',exists(select 1 from game.ad_event where user_id=game.uid() and benefit='extend' and redeemed is null),
    'offers',coalesce((select jsonb_agg(jsonb_build_object('id',id,'item',item,'price',price,
          'seconds',ceil(extract(epoch from expires-now()))::int) order by expires)
        from game.offer where user_id=game.uid() and expires>now()),'[]'))
 from current_path s cross join game.explore_rule r
$$;

create function game.arrived(card jsonb,moves text,won boolean) returns void language plpgsql volatile set search_path='' as $$
declare u uuid:=game.uid(); place_ text:=card->>'site'; via text:=card->>'source'; design_ int:=0;
begin
 if place_ is null then return; end if;
 if place_='peddler' and moves in ('V1','V2','V3') then design_:=right(moves,1)::int; end if;
 insert into game.visit as v(user_id,site,sign,design) values(u,place_,card->>'confirmed' is not null,design_)
   on conflict(user_id,site) do update set visits=v.visits+1,sign=v.sign or excluded.sign,
       design=case when excluded.design>0 then excluded.design else v.design end;
 if via is not null and via<>place_ then
    insert into game.passage(user_id,source,target) values(u,via,place_) on conflict do nothing;
    if card->>'arrival_sign' is not null then
      update game.visit set sign=true where user_id=u and site=via;
    end if;
 end if;
 if place_='desert' then perform game.say('月下の砂漠都市に到達'); end if;
 if (card->>'stars')::int=7 then
   insert into game.discovery(site,user_id,credited)
     select place_,u,case when j.announce then a.player_name end
       from game.account a join game.journey j using(user_id) where a.user_id=u
     on conflict do nothing;
 end if;
 update game.journey set
   tower=tower or (won and place_='tower' and (card->>'floor')::int=5),
   night=night or place_ in ('sky','izayoi'),
   lake=lake or (place_='lake' and (card->>'chance_hit')::boolean)
   where user_id=u;
end $$;

-- A free drill uses exactly the same job growth as a paid one. Current
-- HP and MP do not change.
create function game.waterfall() returns game.stats language plpgsql volatile set search_path='' as $$
declare a game.account; top game.stats:=game.last_caps(); raised game.stats;
begin
 select * into strict a from game.account where user_id=game.uid();
 select least(top.hp,(a.caps).hp+d.hp),least(top.mp,(a.caps).mp+d.mp),
        least(top.attack,(a.caps).attack+d.attack),least(top.defense,(a.caps).defense+d.defense),
        least(top.speed,(a.caps).speed+d.speed),least(top.intelligence,(a.caps).intelligence+d.intelligence),
        least(top.faith,(a.caps).faith+d.faith),least(top.mystery,(a.caps).mystery+d.mystery)
   into strict raised from game.job_drill d where d.job=a.job;

 update game.account set caps=raised where user_id=a.user_id;
 return raised;
end $$;

-- Store the ordered subset of unused rolls on early return. They do not
-- count as visits and cannot confer a reward until individually replayed.
create function game.keep_plans(r game.run,used int,s game.trail) returns void
language plpgsql volatile set search_path='' as $$
declare cache jsonb; remaining jsonb:=coalesce(r.plans->-1->'reserve_tail','[]');
begin
 if used<cardinality(r.seeds) then
   remaining:=(select jsonb_agg(((r.plans->(i-1))-'reserve_tail')||
            jsonb_build_object('enemy',r.opponents[i],'seed',r.seeds[i]) order by i)
          from generate_series(used+1,cardinality(r.seeds)) i)||remaining;
 end if;
 if jsonb_array_length(remaining)>0 then
   cache:=jsonb_build_object('path',s,'job',r.job,'rolls',remaining);
 end if;
 update game.journey set path=s,pending=cache,area=r.area where user_id=r.user_id;
end $$;

create or replace function game.depart(op_id uuid,rev bigint,destination text default 'bridge',quest text default null)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid(); slot uuid; batch int[]; gate text; target game.opponent;
 owner_ game.account; j game.journey; s game.trail; reserve_ int;
 plan jsonb; plans_ jsonb; cache jsonb; cards jsonb:='[]'; seed_ int;
 foes game.opponent[]; bounty game.hunt; item_price int; points int; held int;
 body jsonb:=case when quest is null then jsonb_build_array('depart',rev,destination)
                  else jsonb_build_array('depart',rev,destination,quest) end;
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select d.required_hunt,d.job_points into gate,points from game.destination d where d.area=destination;
 if not found then raise exception 'unknown destination'; end if;
 -- Only an active quest for this exact field may start its own gate battle.
 if gate is not null and gate is distinct from quest and not exists(
    select 1 from game.hunt_progress where user_id=u and hunt_id=gate and cleared
 ) then raise exception 'field locked'; end if;
 -- Each battle costs one stamina. Reserve up to ten now; settle returns the unused part.
 perform game.refresh_stamina();
 select stamina into strict held from game.account where user_id=u;
 if held<1 then raise exception 'no stamina'; end if;
 batch:=game.issue_seeds();
 batch:=batch[1:least(cardinality(batch),held)];
 reserve_:=cardinality(batch);
 if quest is null and destination in ('grassland','mine') then
   select * into strict owner_ from game.account where user_id=u;
   j:=game.open_journey(); s:=j.path;
   if j.pending->'path'=to_jsonb(s) and j.area=destination and (j.pending->>'job')::int=owner_.job then
      cache:=j.pending->'rolls';
   elsif j.pending->'rolls'->0->'card'->>'site' in ('sky','izayoi') then
      if (j.pending->'rolls'->0->'card'->>'forced')::boolean then
        s.retry_sky:=j.pending->'rolls'->0->'card'->>'site';
      else
        s.destination:=j.pending->'rolls'->0->'card'->>'site';
      end if;
   end if;
   plans_:='[]';
   for i in 1..reserve_ loop
     plan:=cache->(i-1);
     if plan is null then
        plan:=game.plan_turn(s,destination,batch[i],points,owner_);
     else
        batch[i]:=(plan->>'seed')::int;
        if i=reserve_ and jsonb_array_length(cache)>reserve_ then
          -- A low-stamina return must not discard the rest of the original draw.
          plan:=plan||jsonb_build_object('reserve_tail',(select jsonb_agg(value order by n)
               from jsonb_array_elements(cache) with ordinality q(value,n) where n>reserve_));
        end if;
     end if;
     target:=jsonb_populate_record(null::game.opponent,plan->'enemy');
     foes:=array_append(foes,target);
     plans_:=plans_||jsonb_build_array(plan-'enemy'-'seed');
     cards:=cards||jsonb_build_array((plan->'card')||jsonb_build_object('foe',target));
     s:=jsonb_populate_record(null::game.trail,plan->'won');
     if (plan->'card'->>'stops')::boolean then batch:=batch[1:i]; exit; end if;
   end loop;
 elsif quest is null then
   foes:=array(select game.encounter(destination,batch[i]) from generate_subscripts(batch,1) i order by i);
 else
   select q.* into bounty from game.hunt q join game.hunt_progress p on q.id=p.hunt_id
    where q.id=quest and q.area=destination and p.user_id=u and not p.cleared;
   if not found then raise exception 'hunt not active'; end if;
   select * into strict target from game.opponent where species=bounty.target;
   target.gold:=bounty.gold;
   points:=1; -- A single contract fight is independent of the field's regular encounters.
   if bounty.reward_item is not null then
     select coalesce((select cost from game.catalog where shop='storefront' and item=bounty.reward_item),0) into item_price;
   end if;
   batch:=batch[1:1]; reserve_:=1;
   foes:=array[target];
 end if;
 if plans_ is null then
   for i in 1..cardinality(batch) loop
     target:=foes[i]; target.job_points:=points;
     cards:=cards||jsonb_build_array(jsonb_build_object('foe',target,'gold',target.gold,'shift',1));
   end loop;
 end if;
 update game.account set stamina=stamina-reserve_ where user_id=u;
 -- Store prices, gear and opponent stats before returning any seeds.
 insert into game.run(user_id,revision,ruleset,area,job_points,hunt_id,reward_item,reward_price,job,start_xp,start_hp,start_mp,boost,origin,weapon,armor,accessory,opponents,seeds,stamina,plans)
   select u,rev+1,14,destination,points,quest,bounty.reward_item,item_price,a.job,a.experience,a.hp,a.mp,game.bonuses(a.job,t.learned,
            (select f.learned from game.training f where f.user_id=u and f.job=0)),a.origin,
          game.battle_gear('weapon',w,a.personal_element),game.battle_gear('armor',d,a.personal_element),
          game.battle_gear('accessory',c,a.personal_element),foes,batch,reserve_,plans_
   from game.account a
   left join game.training t using(user_id,job)
   join game.gear w on a.equipped=w.item and w.slot='weapon'
   left join game.gear d on a.armor=d.item and d.slot='armor'
   left join game.gear c on a.accessory=c.item and c.slot='accessory'
   where a.user_id=u returning id,seeds into strict slot,batch;
 return game.record(op_id,body,jsonb_build_object('run_id',slot,'area',destination,'hunt',quest,'job_points_per_win',points,'seeds',batch,'reserved',reserve_,'battles',cards));
end $$;

create or replace function game.settle(op_id uuid,rev bigint,slot uuid,acts text[])
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid(); runrow game.run; outcome text; wins int:=0; total bigint:=0; value int; xp int; gain int;
 points_left int; points int; total_points int:=0;
 enemy game.opponent; verdict text[]; remaining_hp int; remaining_mp int;
 card jsonb; plan jsonb; trail_ game.trail; prize jsonb; stone int; gems int;
 all_gems int:=0; all_stones int:=0; drops jsonb:='[]'; r game.explore_rule;
 caps game.stats; body jsonb; result jsonb;
begin
 if cardinality(acts) is null or cardinality(acts) not between 1 and 10 or array_ndims(acts)<>1 or array_lower(acts,1)<>1 then
    raise exception 'bad battle count';
 end if;
 if exists (select 1 from unnest(acts) as m where m is null or octet_length(m)>128) then
    raise exception 'invalid combat';
 end if;
 body:=jsonb_build_array('settle',rev,slot,acts);
 result:=game.prior(op_id,rev,body);
 if result is not null then return result; end if;
 select * into runrow from game.run where user_id=u and id=slot and revision=rev and not closed and ruleset in (13,14) for update;
 if not found then raise exception 'inactive run'; end if;
 if cardinality(acts)>cardinality(runrow.opponents) then raise exception 'bad battle count'; end if;
 points_left:=2147483647-coalesce((select earned from game.training where user_id=u and job=runrow.job),0);
 -- Caps cannot change while a run is open, so the account still holds the departure's.
 select (a.caps).* into strict caps from game.account a where a.user_id=u;
 if runrow.plans is not null then
   select * into strict r from game.explore_rule;
 end if;
 xp:=runrow.start_xp; remaining_hp:=runrow.start_hp; remaining_mp:=runrow.start_mp;
 for i in 1..cardinality(acts) loop
    enemy:=runrow.opponents[i];
    verdict:=string_to_array(game.replay(acts[i],runrow.job,xp,runrow.weapon,runrow.armor,
      runrow.accessory,enemy,runrow.seeds[i],remaining_hp,remaining_mp,runrow.boost,
      game.fit_origin(runrow.job,xp,runrow.origin,caps)),':');
    outcome:=verdict[1];
    if outcome is null or outcome not in ('win','loss','fled') or (outcome<>'win' and i<>cardinality(acts)) then
       raise exception 'invalid combat';
    end if;
    remaining_hp:=greatest(1,verdict[2]::int);
    remaining_mp:=verdict[3]::int;
    plan:=runrow.plans->(i-1); card:=plan->'card'; prize:=null;
    gems:=0; stone:=0;
    if plan is not null then
      trail_:=jsonb_populate_record(null::game.trail,plan->(case when outcome='win' then 'won' else 'lost' end));
      perform game.arrived(card,acts[i],outcome='win');
      if plan->>'offer' is not null then
        delete from game.offer where user_id=u and expires<=now();
        insert into game.offer(user_id,item,price,expires)
          select u,c.item,c.cost::bigint*r.witch_percent/100,now()+make_interval(hours=>r.witch_hours)
           from game.catalog c where shop='storefront' and c.item=plan->>'offer';
      end if;
      if outcome='win' then
        gems:=(card->>'jewels')::int;
        if card->>'site'='forge' then stone:=1;
        elsif card->>'site'='falls' and not (card->>'maxed')::boolean then
          caps:=game.waterfall();
        elsif card->>'chest' is not null then
          -- The only roll made after departure: the item inside a guaranteed chest.
          prize:=game.open_chest(card->>'chest');
          drops:=drops||jsonb_build_array(prize);
        end if;
      end if;
    end if;
    all_gems:=all_gems+gems; all_stones:=all_stones+stone;
    value:=case when outcome='win' then coalesce((card->>'gold')::int,enemy.gold) else 0 end;
    gain:=case when outcome='win' then least(9900-xp,enemy.xp) else 0 end;
    if outcome='win' then wins:=wins+1; end if;
    points:=case when outcome='win' then least(case when plan is null then runrow.job_points else enemy.job_points end,points_left) else 0 end;
    total_points:=total_points+points;
    points_left:=points_left-points;
    insert into game.reward(user_id,run_id,seq,amount,xp,job_pt,site,jewels,stones,rush,tier,artifact,outcome,shift,bonus_gold,bonus_jewels)
      values (u,slot,i,value,gain,points,card->>'site',gems,stone,card->>'rush',coalesce((card->>'tier')::int,0),
          prize->>'code',outcome,coalesce((card->>'shift')::int,1),
          case when outcome='win' and card->>'rush'='gold' then (card->>'amount')::int else 0 end,
          case when outcome='win' and card->>'rush'='crimson' then (card->>'amount')::int else 0 end);
    xp:=xp+gain;
    total:=total+value;
 end loop;
 if runrow.plans is not null then
   perform game.keep_plans(runrow,cardinality(acts),trail_);
   update game.journey set jewels=jewels+all_gems,stones=stones+all_stones where user_id=u;
 end if;
 update game.run set closed=true where id=slot and user_id=u;
 update game.account set gold=gold+total,experience=xp,hp=remaining_hp,mp=remaining_mp
  where user_id=u and experience=runrow.start_xp and job=runrow.job and origin=runrow.origin
    and hp=runrow.start_hp and mp=runrow.start_mp;
 if not found then raise exception 'inconsistent start'; end if;
 -- Battles that never started give their stamina back, up to the cap. A forfeited run does not.
 perform game.refresh_stamina();
 update game.account set stamina=greatest(stamina,least((game.stamina_now()).cap,stamina+greatest(0,runrow.stamina-cardinality(acts))))
   where user_id=u;
 if wins>0 then
    if runrow.hunt_id is not null then
       update game.hunt_progress set cleared=true where user_id=u and hunt_id=runrow.hunt_id and not cleared;
       if not found then raise exception 'hunt not active'; end if;
       if runrow.reward_item is not null then
          insert into game.owned(user_id,item,paid) values(u,runrow.reward_item,runrow.reward_price)
            on conflict(user_id,item) do nothing;
       end if;
    end if;
    insert into game.training as t(user_id,job,earned) values (u,runrow.job,total_points)
    on conflict(user_id,job) do update set earned=least(2147483647,t.earned::bigint+excluded.earned);
 end if;
 return game.record(op_id,body,jsonb_build_object('run_id',slot,'battles',cardinality(acts),'reward',total,'job_gain',total_points,
        'drops',drops,'gems',all_gems,'stones',all_stones,'journey',game.journey_view(),
        'hunt',runrow.hunt_id,'reward_item',case when wins=1 then runrow.reward_item end));
end $$;

-- An interrupted sortie still forfeits the reservation and leaves HP at one.
-- Keep its unrevealed rolls and outstanding choices, including a promised sky.
create or replace function game.abandon(op_id uuid,rev bigint)
returns jsonb language plpgsql security definer set search_path='' as $$
declare
 u uuid:=game.uid(); r game.run;
 body jsonb:=jsonb_build_array('abandon',rev);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 update game.run set closed=true where user_id=u and not closed returning * into r;
 if not found then raise exception 'no active run'; end if;
 if r.plans is not null then
   perform game.keep_plans(r,0,(select path from game.journey where user_id=u));
 end if;
 update game.account set hp=1 where user_id=u;
 return game.record(op_id,body,'{}'::jsonb);
end $$;


create or replace function game.register(op_id uuid,rev bigint,chosen text,nation int,affinity_id int,portrait_id int,fresh boolean)
returns jsonb language plpgsql security definer set search_path='' as $$
declare
 u uuid:=game.uid(); title text:=btrim(chosen); created boolean:=false; allowance int;
 body jsonb:=jsonb_build_array('register',rev,title,nation,affinity_id,portrait_id,fresh); result jsonb;
begin
 if u is null or fresh is null then raise exception 'identity/request required'; end if;
 if fresh and rev=0 then
   insert into game.account(user_id) values(u) on conflict(user_id) do nothing;
   created:=found;
 end if;
 result:=game.prior(op_id,rev,body);
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select starting_gold into allowance from game.country where id=nation;
 if title is null or not found
   or affinity_id is null or affinity_id not between 1 and 5
   or portrait_id is null or portrait_id not between 0 and 8
 then raise exception 'invalid profile'; end if;
 if fresh then
   if not created then
     delete from game.restart_grant
       where user_id=u and revision=rev and op=op_id and expires_at>clock_timestamp();
     if not found then raise exception 'restart not approved'; end if;
   end if;
   delete from game.offer where user_id=u;
   delete from game.relic where user_id=u;
   delete from game.dedication where user_id=u;
   delete from game.visit where user_id=u;
   delete from game.passage where user_id=u;
   delete from game.journey where user_id=u;
   delete from game.training where user_id=u;
   delete from game.hunt_progress where user_id=u;
   delete from game.owned where user_id=u;
   insert into game.owned(user_id,item,paid) select u,'sword',cost from game.catalog where item='sword';
   update game.account set player_name=title,allegiance=nation,personal_element=affinity_id,icon_id=portrait_id,gold=allowance,town='Haarlen',
     equipped='sword',armor=null,accessory=null,job=0,origin=game.initial_stats(),caps=game.first_caps(),experience=0,hp=90,mp=50,
     stamina=(select base_cap from game.stamina_rule),stamina_at=now(),herbs=0 where user_id=u;
 else
   update game.account set player_name=title,allegiance=nation,personal_element=affinity_id,icon_id=portrait_id where user_id=u and allegiance is null;
   if not found then raise exception 'already registered'; end if;
 end if;
 return game.record(op_id,body,jsonb_build_object('starting_gold',case when fresh then allowance else 0 end));
end $$;

grant usage,create on schema game to game_rules;
alter function game.arrived(jsonb,text,boolean) owner to game_rules;
revoke execute on function game.arrived(jsonb,text,boolean) from public,anon,authenticated;
alter function game.waterfall() owner to game_rules;
revoke execute on function game.waterfall() from public,anon,authenticated;
alter function game.keep_plans(game.run,int,game.trail) owner to game_rules;
revoke execute on function game.keep_plans(game.run,int,game.trail) from public,anon,authenticated;
revoke create on schema game from game_rules;

notify pgrst,'reload schema';
