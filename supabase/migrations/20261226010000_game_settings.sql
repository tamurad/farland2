-- One administrator-editable row. No player RPC can write these values.
-- Rates are multipliers (1 = normal), never percentages. Even at a very
-- high setting, every eligible destination retains its relative weight.
create table game.game_settings(
 id smallint primary key default 1 check(id=1),
 battle_multiplier int not null default 1 check(battle_multiplier between 1 and 100),
 special_encounter_multiplier numeric(8,3) not null default 1 check(special_encounter_multiplier between 0 and 1000),
 chain_multiplier numeric(8,3) not null default 1 check(chain_multiplier between 0 and 1000)
);
insert into game.game_settings default values;
comment on table game.game_settings is 'デバッグ倍率。id=1 の行を編集。全て1で通常設定。次の出撃から反映。';
comment on column game.game_settings.battle_multiplier is '戦闘勝利時の戦闘回数・EXP・戦闘Gold・ジョブPT。1～100の整数。スタミナと討伐数は実数。';
comment on column game.game_settings.special_encounter_multiplier is '特殊エリア・幻の遭遇の自然抽選。0～1000倍。希少モンスター・確定移動・天井を除く。';
comment on column game.game_settings.chain_multiplier is '特殊エリアの連鎖・チャンス・救済・昇格の抽選。0～1000倍。行き先の合計は最大100%。';
revoke all on game.game_settings from public,anon,authenticated;
grant select on game.game_settings to game_rules;

-- Snapshot the current multipliers on the run. Settings changes never rescale
-- an issued fight. A partial return can reuse a cached draw only under the
-- same settings. A changed setting is an administrator action, not a reroll RPC.
alter table game.run add column settings jsonb not null default
 '{"battle_multiplier":1,"special_encounter_multiplier":1,"chain_multiplier":1}';
alter table game.journey add column battle_count bigint not null default 0 check(battle_count>=0);
update game.journey j set battle_count=t.n from (
 select user_id,sum(defeats) n from game.bestiary_defeat group by user_id
) t where t.user_id=j.user_id;

-- Normalise only after applying the current field and exploration boost.
-- At 1x the original probability and order of each site are preserved.
create function game.entry_odds(field text,boost int)
returns table(site text,probability float8)
language sql stable set search_path='' as $$
 with weights as (
   select z.site,(case when z.boostable then boost else 1 end)::float8/z.one_in w
   from game.place_rate z where field<>'grassland' or z.grass
 )
 select w.site,w.w*least(s.special_encounter_multiplier::float8,1/sum(w.w) over())
 from weights w cross join game.game_settings s
$$;

-- Ordinary links out of a site share one draw. Chance, consolation and
-- upgrade are independent checks and each has its own 100% ceiling.
create view game.route_odds as
 with weights as (
   select r.*,numerator::float8/denominator w from game.place_route r
 )
 select w.source,w.target,w.numerator,w.denominator,w.kind,w.jackpot,
   w.w*least(s.chain_multiplier::float8,1/case when w.kind='route' then
       sum(w.w) over(partition by w.source,w.kind) else w.w end) probability
 from weights w cross join game.game_settings s;
create or replace function game.route_hit(a text,b text) returns boolean
 language sql volatile set search_path='' as $$
 select coalesce((select game.luck()<probability from game.route_odds where source=a and target=b),false)
$$;
create view game.effective_encounter_rates as
 select 'entry'::text kind,d.area as source,p.title as target,round((o.probability*100)::numeric,8) percent
 from game.destination d cross join lateral game.entry_odds(d.area,1) o
 join game.place p on p.id=o.site where d.selectable
 union all
 select r.kind,a.title,b.title,round((r.probability*100)::numeric,8)
 from game.route_odds r join game.place a on a.id=r.source join game.place b on b.id=r.target;
comment on view game.effective_encounter_rates is '倍率反映後の入口（ブーストなし）と連鎖の確率。percent は百分率。';
revoke all on game.route_odds,game.effective_encounter_rates from public,anon,authenticated;
grant select on game.route_odds,game.effective_encounter_rates to game_rules;
grant usage,create on schema game to game_rules;
alter function game.entry_odds(text,int) owner to game_rules;
revoke execute on function game.entry_odds(text,int) from public,anon,authenticated;
revoke create on schema game from game_rules;

create or replace view game.omen_odds as
 with links as (
    select source,target,jackpot,probability p from game.route_odds where kind='route'
 ), outcomes as (
    select * from links union all select source,null,false,greatest(0,1-sum(p)) from links group by source
 ), joint as (
    select r.source,s.color,w.icon,r.target,r.jackpot,
        r.p*w.chance*(case when r.jackpot then s.hit when r.target is null then s.miss else s.step end) p
    from outcomes r cross join game.sky_rate s cross join lateral game.guide_weights(r.source,r.target) w
 )
 select source,color,icon,target,jackpot,100*p/sum(p) over(partition by source,color,icon) percent
 from joint where p>0;

create or replace function game.signals(p game.place) returns jsonb language plpgsql volatile set search_path='' as $$
declare
 x float8:=game.luck(); link record; destination text; hit boolean:=false;
 sky text; guide text; confirmed boolean; reverse_ boolean; r game.explore_rule;
begin
 for link in select * from game.route_odds where source=p.id and kind='route' order by target loop
   x:=x-link.probability;
   if x<0 then destination:=link.target; hit:=link.jackpot; exit; end if;
 end loop;
 if not found then return '{}'::jsonb; end if;
 select * into strict r from game.explore_rule;
 x:=game.luck()*100;
 for link in select * from game.sky_rate order by color loop
   x:=x-case when hit then link.hit when destination is null then link.miss else link.step end;
   if x<0 then sky:=link.color; exit; end if;
 end loop;
 x:=game.luck();
 for link in select * from game.guide_weights(p.id,destination) order by icon loop
   x:=x-link.chance;
   if x<0 then guide:=link.icon; exit; end if;
 end loop;
 confirmed:=destination is not null and destination=p.sign_for and game.pick_int(1,r.sign_in)=1;
 reverse_:=hit and game.pick_int(1,r.reversal_in)=1;
 return jsonb_build_object('sky',sky,'guide',guide,'confirmed',case when confirmed then p.sign end,
     'jackpot',hit,'reversal',reverse_,'target',destination,'target_name',(select title from game.place where id=destination),
     'next_shift',game.jewel_shift(destination),
     'routes',(select jsonb_agg(jsonb_build_object('name',d.title,'id',d.id,
            'percent',round((100*l.probability)::numeric,3),'jackpot',l.jackpot) order by l.jackpot desc,d.position)
          from game.route_odds l join game.place d on d.id=l.target where l.source=p.id and l.kind='route'));
end $$;

create or replace function game.arrival(s game.trail,area text,r game.explore_rule) returns jsonb
language plpgsql volatile set search_path='' as $$
declare site text:=nullif(s.destination,''); x float8; prob float8:=0; m record; entrance text;
 hit boolean:=false; forced boolean:=false; end_miss boolean:=false;
 factor int:=case when s.boost>0 and s.tries=0 and s.turns=0 then r.boost_factor else 1 end;
begin
 if coalesce(s.retry_sky,'')<>'' or
    (s.pity>=r.sky_limit and coalesce(site,'') not in ('sky','izayoi')) then
   forced:=true;
   site:=coalesce(nullif(s.retry_sky,''),case when game.route_hit('sky','izayoi') then 'izayoi' else 'sky' end);
 elsif site is null then
   if s.tries>0 then
     if game.route_hit(case s.chance when 'lake' then 'spring' else 'moon' end,s.chance) then
        site:=s.chance; hit:=true;
     elsif s.tries=1 and s.chance='sky' and game.route_hit('moon','forge') then
        end_miss:=true;
     end if;
   end if;
   if site is null and s.dry>=r.forest_limit-1 then
     site:='forest'; entrance:='rainbow';
   elsif site is null then
     x:=game.luck();
     for m in select * from game.entry_odds(area,factor) o order by o.site loop
       prob:=least(1.0,prob+m.probability);
       if site is null and x<prob then site:=m.site; end if;
     end loop;
     if not exists(select 1 from game.place p where p.id=site and p.stars>=6) then
       entrance:=game.entry_color(prob,site is not null);
     end if;
   end if;
   if site='sky' and game.route_hit('sky','izayoi') then site:='izayoi'; end if;
 end if;
 return jsonb_build_object('site',site,'entrance',entrance,'forced',forced,'chance_hit',hit,
         'ruin',end_miss,'source',case when hit then case s.chance when 'lake' then 'spring' else 'moon' end
                               when not forced and s.destination<>'' then nullif(s.source,'') end);
end $$;

create or replace function game.atlas() returns jsonb language sql stable security definer set search_path='' as $$
 with places as (
  select p.*,v.visits,v.sign confirmed,v.site is not null seen,r.one_in,r.grass,r.boostable,
     o.guise,o.jewels,o.mechanic,g.probability grass_rate,m.probability mine_rate
  from game.place p left join game.visit v on v.site=p.id and v.user_id=game.uid()
  left join game.place_rate r on r.site=p.id join game.opponent o using(species)
  left join game.entry_odds('grassland',1) g on g.site=p.id
  left join game.entry_odds('mine',1) m on m.site=p.id
 )
 select jsonb_build_object(
  'places',(select jsonb_agg(jsonb_build_object('pos',position,'stars',stars,'one_in',one_in,'grass',grass,
    'grass_percent',100*grass_rate,'mine_percent',100*mine_rate,'boostable',boostable,'visits',coalesce(visits,0))||
    case when stars<7 or seen then jsonb_build_object('id',id,'name',title,'guise',guise,'low',gold_min,
       'high',gold_max,'rush',rush,'mechanic',mechanic,'jewels',jewels,'shift',can_shift,
       'sign',case when confirmed then sign end,'story',story,'honor',honor)
    else '{}'::jsonb end||
    case when stars=7 and seen then jsonb_build_object(
       'people',(select count(*) from game.discovery where site=id),
       'first',(select credited from game.discovery where site=id order by first_seen,user_id limit 1),
       'founder',(select user_id=game.uid() from game.discovery where site=id order by first_seen,user_id limit 1))
    else '{}'::jsonb end order by position) from places),
  'routes',(select jsonb_agg((to_jsonb(r)-'probability')||jsonb_build_object('percent',100*r.probability,'seen',p.user_id is not null) order by r.source,r.target)
       from game.route_odds r left join game.passage p on p.source=r.source and p.target=r.target and p.user_id=game.uid()),
  'paths',coalesce((select jsonb_agg(jsonb_build_object('source',source,'target',target))
       from game.passage where user_id=game.uid()),'[]'),
  'odds',(select jsonb_agg(to_jsonb(o) order by source,color,icon,percent desc) from game.omen_odds o),
  'skies',(select jsonb_agg(to_jsonb(s) order by entrance_every) from game.sky_rate s),
  'prizes',(select jsonb_agg(to_jsonb(p) order by rush,tier) from game.rush_prize p),
  'rules',(select to_jsonb(r) from game.explore_rule r),
  'settings',(select to_jsonb(g)-'id' from game.game_settings g),
  'news',coalesce((select jsonb_agg(to_jsonb(b)) from
    (select subject,author,to_char(happened at time zone 'Asia/Tokyo','MM/DD HH24:MI') stamp
       from game.news order by happened desc limit 20) b),'[]'))
$$;

create or replace function game.advance(s game.trail,card jsonb,win boolean,r game.explore_rule) returns game.trail
language plpgsql volatile set search_path='' as $$
declare site text:=coalesce(card->>'site',''); rush_ text:=coalesce(card->>'starts','');
 stage int:=coalesce((card->>'floor')::int,0);
 counted int:=case when win then coalesce((card->>'battle_count')::int,1) else 1 end;
 chance_turn boolean:=(card->>'rolled_chance')::boolean;
begin
 if (card->>'forced')::boolean then
   s.retry_sky:=case when win then '' else site end;
 else
   s.destination:=''; s.source:=''; s.floor:=0; s.shift:=1;
 end if;
 s.dry:=case when site='forest' then 0 else least(r.forest_limit,s.dry+counted) end;
 s.pity:=case when win and site in ('sky','izayoi') then 0 else least(r.sky_limit,s.pity+counted) end;
 if s.tries>0 then
   if chance_turn then
     s.tries:=case when (card->>'chance_hit')::boolean then 0 else s.tries-1 end;
     if s.tries=0 then s.chance:=''; s.chance_length:=0; end if;
   end if;
 elsif s.turns>0 then
   s.turns:=s.turns-1;
   if s.turns=0 then
     if not s.from_key and not s.extended then s.extension:=s.rush; end if;
     s.rush:=''; s.from_key:=false; s.extended:=false;
   end if;
 elsif s.boost>0 and stage<2 then
   s.boost:=s.boost-1;
 end if;
 s.gauge:=s.gauge+(card->>'gauge_gain')::int;
 if s.gauge>=r.gauge_max then
   s.gauge:=s.gauge-r.gauge_max; s.boost:=s.boost+r.boost_turns;
 end if;
 if win then
   if site='fairy' then s.blessing:=least(r.blessings_max,s.blessing+1); end if;
   if rush_ in ('sky','lake') then s.chances:=array_append(s.chances,rush_);
   elsif rush_<>'' then s.queue:=array_append(s.queue,rush_); end if;
   if card->>'target' is not null then
      s.destination:=card->>'target'; s.source:=site; s.shift:=(card->>'next_shift')::int;
   end if;
   if site='tower' and stage<cardinality(r.tower_points) then
     s.prompt:='tower'; s.floor:=stage;
     s.answer:=case game.pick_int(1,2) when 1 then 'left' else 'right' end;
     s.hint:=case when game.pick_int(1,r.hint_in)=1 then s.answer else '' end;
   elsif site='goddess' then
     s.prompt:='box';
     s.boxes:=array(select prize from unnest(array['gold','jewels','key','empty']) prize order by game.luck());
     s.key_target:=game.key_pick();
     if s.key_target='sky' and game.route_hit('sky','izayoi') then s.key_target:='izayoi'; end if;
     s.source:='goddess';
   end if;
 elsif site in ('sky','izayoi') and not (card->>'forced')::boolean then
   s.destination:=site; s.source:=coalesce(card->>'source','');
 end if;
 if (card->>'ruin')::boolean then s.followup:='forge'; end if;
 if s.destination='' and s.followup<>'' and s.prompt='' then
   s.destination:=s.followup; s.source:='moon'; s.followup:='';
 end if;
 return game.resume(s);
end $$;

create or replace function game.plan_turn(s game.trail,area text,seed int,points int,a game.account) returns jsonb
language plpgsql volatile set search_path='' as $$
declare
 r game.explore_rule; p game.place; foe game.opponent;
 card jsonb; win game.trail; lost game.trail; prize jsonb:='{}';
 shift_ int:=1; stage int:=0; amount_ int:=0; jewel int:=0; pay int:=0;
 starts text:=''; promoted boolean:=false; golden boolean:=false; seen boolean:=false;
 mult int:=1; full_ boolean:=false; chance_turn boolean; offer text;
begin
 select * into strict r from game.explore_rule;
 s.extension:=''; s:=game.resume(s);
 if s.prompt<>'' then raise exception 'pending exploration choice'; end if;
 card:=game.arrival(s,area,r);
 chance_turn:=s.tries>0 and s.destination='' and not (card->>'forced')::boolean;
 if s.turns>0 and s.tries=0 then
   prize:=game.rush_roll(s.rush); amount_:=(prize->>'amount')::int;
 end if;
 if card->>'site' is null then
   foe:=game.encounter(area,seed);
   if foe.species not in (11,12) and game.pick_int(1,r.gilded_in)=1 then
     foe.gold:=foe.gold*r.gilded_factor;
     golden:=true;
   end if;
 else
   select * into strict p from game.place where id=card->>'site';
   seen:=exists(select 1 from game.visit where user_id=a.user_id and site=p.id);
   if p.id='tower' then stage:=greatest(1,s.floor); points:=r.tower_points[stage];
   elsif p.id='falls' then
     full_:=a.caps=game.last_caps();
     points:=case when full_ then 0 else r.fall_pt end;
   elsif p.stars=7 then points:=0;
   end if;
   foe:=game.guardian(p,area,stage,a);
   starts:=p.rush;
   if p.can_shift then
      shift_:=case when s.destination=p.id and s.source<>'goddess' then s.shift else game.jewel_shift(p.id) end;
   end if;
   if p.gold_max>0 then pay:=game.pick_int(p.gold_min,p.gold_max); end if;
   jewel:=case when full_ then r.fall_jewels else foe.jewels*shift_ end;
   if area='grassland' and p.stars<>7 and not full_ then jewel:=(jewel+r.grass_divisor-1)/r.grass_divisor; end if;
   if p.id<>'tower' or stage=cardinality(r.tower_points) then card:=card||game.signals(p); end if;
   if (card->>'chance_hit')::boolean then
     card:=card||jsonb_build_object('arrival_sign',(select sign from game.place where id=card->>'source'));
   end if;
 end if;
 if s.boost=1 and s.tries=0 and s.turns=0 and stage<2 and starts='' and game.pick_int(1,r.promote_in)=1 then
   starts:=case game.pick_int(1,2) when 1 then 'gold' else 'crimson' end;
   promoted:=true;
 end if;
 if game.pick_int(1,r.witch_in)=1 then
   select c.item into offer from game.catalog c where c.shop='storefront' and c.cost>0
    and not exists(select 1 from game.owned o where o.user_id=a.user_id and o.item=c.item)
    order by game.luck() limit 1;
 end if;
 -- Real victories advance the forest/sky counters by the same amount as
 -- the battle count. Timed effects, items, gems and visits are per encounter.
 if foe.mechanic not in ('dance','visit','boxes') then
   select battle_multiplier into strict mult from game.game_settings;
   foe.gold:=foe.gold*mult;
   foe.xp:=foe.xp*mult;
   pay:=pay*mult;
   if s.rush='gold' and s.turns>0 and s.tries=0 then
     amount_:=amount_*mult;
     prize:=prize||jsonb_build_object('amount',amount_);
   end if;
 end if;
 foe.job_points:=points*mult;
 card:=card||prize||jsonb_build_object(
   'battle_count',mult,'title',p.title,'stars',p.stars,'story',p.story,'honor',p.honor,'seen',seen,
   'floor',stage,'gilded',golden,'bonus',pay,'shift',shift_,'site_jewels',jewel,
   'chest',p.chest,'maxed',full_,'starts',starts,'promoted',promoted,'witch',offer is not null,
   'gauge_gain',coalesce(p.gauge,1),'gauge',s.gauge,'boost',s.boost,'blessing',s.blessing,
   'turns',s.turns,'chance',s.chance,'chance_length',s.chance_length,'tries',s.tries,'rolled_chance',chance_turn,
   'pity',greatest(0,r.sky_limit-s.pity),
   'gold',foe.gold+pay+case when s.rush='gold' then amount_ else 0 end,
   'jewels',jewel+case when s.rush='crimson' then amount_ else 0 end);
 win:=game.advance(s,card,true,r);
 lost:=game.advance(s,card,false,r);
 card:=card||jsonb_build_object('stops',p.id is not null or promoted or offer is not null or
          s.tries=1 or s.turns=1 or (card->>'ruin')::boolean,
   'next_gauge',win.gauge,'next_boost',win.boost,'next_pity',r.sky_limit-win.pity,'lost_pity',r.sky_limit-lost.pity);
 return jsonb_build_object('card',jsonb_strip_nulls(card),'enemy',foe,'won',win,'lost',lost,'offer',offer);
end $$;

create or replace function game.keep_plans(r game.run,used int,s game.trail) returns void
language plpgsql volatile set search_path='' as $$
declare cache jsonb; remaining jsonb:=coalesce(r.plans->-1->'reserve_tail','[]');
begin
 if used<cardinality(r.seeds) then
   remaining:=(select jsonb_agg(((r.plans->(i-1))-'reserve_tail')||
            jsonb_build_object('enemy',r.opponents[i],'seed',r.seeds[i]) order by i)
          from generate_series(used+1,cardinality(r.seeds)) i)||remaining;
 end if;
 if jsonb_array_length(remaining)>0 then
   cache:=jsonb_build_object('settings',r.settings,'path',s,'job',r.job,'rolls',remaining);
 end if;
 update game.journey set path=s,pending=cache,area=r.area where user_id=r.user_id;
end $$;

create or replace function game.depart(op_id uuid,rev bigint,destination text default 'grassland',quest text default null)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid(); slot uuid; settings_ jsonb; mult int; batch int[]; gate text; target game.opponent;
 owner_ game.account; j game.journey; s game.trail; reserve_ int;
 plan jsonb; plans_ jsonb; cache jsonb; cards jsonb:='[]'; seed_ int;
 foes game.opponent[]; bounty game.hunt; item_price int; points int; held int;
 body jsonb:=case when quest is null then jsonb_build_array('depart',rev,destination)
                  else jsonb_build_array('depart',rev,destination,quest) end;
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select d.required_hunt,d.job_points into gate,points from game.destination d where d.area=destination and d.selectable;
 if not found then raise exception 'unknown destination'; end if;
 -- Only an active quest for this exact field may start its own gate battle.
 if gate is not null and gate is distinct from quest and not exists(
    select 1 from game.hunt_progress where user_id=u and hunt_id=gate and cleared
 ) then raise exception 'field locked'; end if;
 -- Each battle costs one stamina. Reserve up to ten now; settle returns the unused part.
 perform game.refresh_stamina();
 select stamina into strict held from game.account where user_id=u;
 if held<1 then raise exception 'no stamina'; end if;
 select to_jsonb(g)-'id',g.battle_multiplier into strict settings_,mult from game.game_settings g;
 batch:=game.issue_seeds();
 batch:=batch[1:least(cardinality(batch),held)];
 reserve_:=cardinality(batch);
 if quest is null then
   select * into strict owner_ from game.account where user_id=u;
   j:=game.open_journey(); s:=j.path;
   if j.pending->'path'=to_jsonb(s) and j.area=destination and (j.pending->>'job')::int=owner_.job
      and coalesce(j.pending->'settings','{"battle_multiplier":1,"special_encounter_multiplier":1,"chain_multiplier":1}')=settings_ then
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
   points:=points*mult;
 else
   select q.* into bounty from game.hunt q join game.hunt_progress p on q.id=p.hunt_id
    where q.id=quest and q.area=destination and p.user_id=u and not p.cleared;
   if not found then raise exception 'hunt not active'; end if;
   select * into strict target from game.opponent where species=bounty.target;
   target.gold:=bounty.gold; -- fixed payout advertised by the tavern
   target.xp:=target.xp*mult;
   points:=mult; -- A single contract fight is independent of the field's regular encounters.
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
 if settings_ is distinct from (select to_jsonb(g)-'id' from game.game_settings g) then
   raise exception 'settings changed during departure';
 end if;
 update game.account set stamina=stamina-reserve_ where user_id=u;
 -- Store prices, gear and opponent stats before returning any seeds.
 insert into game.run(user_id,revision,ruleset,area,job_points,hunt_id,reward_item,reward_price,job,start_xp,start_hp,start_mp,boost,origin,weapon,armor,accessory,opponents,seeds,stamina,plans,terrain,double_blow_percent,settings)
   select u,rev+1,16,destination,points,quest,bounty.reward_item,item_price,a.job,a.experience,a.hp,a.mp,game.bonuses(a.job,t.learned,
            (select f.learned from game.training f where f.user_id=u and f.job=0)),a.origin,
          game.battle_gear('weapon',w,a.personal_element),game.battle_gear('armor',d,a.personal_element),
          game.battle_gear('accessory',c,a.personal_element),foes,batch,reserve_,plans_,
          game.terrain(a.personal_element,(select element from game.town where id=a.town)),
          (select branch_percent from game.skill where move='N'),settings_
   from game.account a
   left join game.training t using(user_id,job)
   join game.gear w on a.equipped=w.item and w.slot='weapon'
   left join game.gear d on a.armor=d.item and d.slot='armor'
   left join game.gear c on a.accessory=c.item and c.slot='accessory'
   where a.user_id=u returning id,seeds into strict slot,batch;
 return game.record(op_id,body,jsonb_build_object('run_id',slot,'area',destination,'hunt',quest,'job_points_per_win',points,'seeds',batch,'reserved',reserve_,'battles',cards));
end $$;

create or replace function game.record_defeat() returns trigger language plpgsql set search_path='' as $$
declare battle record;
begin
 select r.opponents[new.seq] foe,r.area,(r.settings->>'battle_multiplier')::int mult into strict battle
   from game.run r where r.id=new.run_id and r.user_id=new.user_id;
 if (battle.foe).mechanic in ('visit','dance','boxes') or (battle.foe).species=0 then return null; end if;
 -- Count battles independently of a species being listed in the book.
 insert into game.journey as j(user_id,battle_count) values(new.user_id,battle.mult)
   on conflict (user_id) do update set battle_count=j.battle_count+excluded.battle_count;
 if exists(select from game.bestiary_species s where s.species=(battle.foe).species) then
   insert into game.bestiary_defeat as d(user_id,species,defeats,specimen)
    values(new.user_id,(battle.foe).species,1,game.bestiary_sample(battle.foe,battle.area,new))
    on conflict (user_id,species) do update set defeats=d.defeats+1,specimen=excluded.specimen;
 end if;
 return null;
end $$;

create or replace function game.journey_view() returns jsonb language sql stable security definer set search_path='' as $$
 with current_path as (
  select coalesce(j.path,game.empty_trail()) path,j.battle_count,j.jewels,j.stones,j.keys,j.tower,j.night,j.lake,j.announce,j.title,j.frame,j.tint
   from (select game.uid() uid) a left join game.journey j on j.user_id=a.uid
 )
 select (to_jsonb(s.path)-array['answer','boxes','key_target','followup','shift'])||
   jsonb_build_object('battle_count',coalesce(s.battle_count,0),'jewels',coalesce(s.jewels,0),'stones',coalesce(s.stones,0),'keys',coalesce(s.keys,0),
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
