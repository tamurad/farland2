-- Stamina. Every battle costs one point. One point returns every 200 seconds (432 a day),
-- and items restore at most 1,318 a day. With the 250 kept for ads, which are not
-- implemented yet, a day never restores more than 2,000. The item allowance and the
-- herb's price start over at 5:00 Japan time. The server's clock decides everything.
create table game.stamina_rule(
  only_row boolean primary key default true check(only_row),
  regen_seconds int not null check(regen_seconds>0),
  base_cap int not null check(base_cap>0), max_cap int not null check(max_cap>=base_cap),
  item_daily int not null check(item_daily>=0),
  herb_power int not null check(herb_power>0),
  herb_price int not null check(herb_price>0), herb_step int not null check(herb_step>=0)
);
insert into game.stamina_rule values (true,200,100,200,1318,20,1000000,100000);

-- Achievements raise the cap from 100 towards 200. The black-horned beast is the first.
alter table game.hunt add column stamina_bonus int not null default 0 check(stamina_bonus>=0);
update game.hunt set stamina_bonus=25 where id='blackhorn';

-- stamina holds the value at stamina_at. Reads add the points earned since then.
alter table game.account
  add column stamina int not null default 100 check(stamina>=0),
  add column stamina_at timestamptz not null default now(),
  add column herbs int not null default 0 check(herbs between 0 and 9999),
  add column stamina_day date not null default '2000-01-01',
  add column herbs_bought int not null default 0 check(herbs_bought>=0),
  add column item_recovery int not null default 0 check(item_recovery>=0);
-- What a sortie reserved. A run holds as many battles as the player can pay for.
alter table game.run add column stamina int not null default 0 check(stamina between 0 and 10);
alter table game.run drop constraint run_check1;
alter table game.run add constraint run_opponents_check
  check(cardinality(opponents) between 1 and case when hunt_id is null then 10 else 1 end);

revoke all on game.stamina_rule from public,anon,authenticated;
grant select on game.stamina_rule to game_rules;
grant update(stamina,stamina_at,herbs,stamina_day,herbs_bought,item_recovery) on game.account to game_rules;

-- The signed-in player's stamina at this moment, without writing it.
create function game.stamina_now(out current int,out since timestamptz,out cap int,out today date,out bought int,out recovered int)
language sql stable set search_path='' as $$
 select case when s.stamina>=s.cap then s.stamina else least(s.cap,s.stamina+s.gained)::int end,
        case when s.stamina+s.gained>=s.cap then now() else s.stamina_at+s.gained*s.regen_seconds*interval '1 second' end,
        s.cap,s.today,
        case when s.stamina_day=s.today then s.herbs_bought else 0 end,
        case when s.stamina_day=s.today then s.item_recovery else 0 end
 from (
   select a.stamina,a.stamina_at,a.stamina_day,a.herbs_bought,a.item_recovery,r.regen_seconds,
          greatest(0,floor(extract(epoch from now()-a.stamina_at)/r.regen_seconds))::bigint gained,
          least(r.max_cap,r.base_cap+coalesce((select sum(h.stamina_bonus) from game.hunt_progress p
             join game.hunt h on h.id=p.hunt_id where p.user_id=a.user_id and p.cleared),0))::int cap,
          ((now() at time zone 'Asia/Tokyo')-interval '5 hours')::date today
   from game.account a cross join game.stamina_rule r where a.user_id=game.uid()) s
$$;

-- Writes that moment back. Call it with the account locked, before spending or adding.
create function game.refresh_stamina() returns void
language sql volatile set search_path='' as $$
 update game.account a set stamina=n.current,stamina_at=n.since,stamina_day=n.today,
   herbs_bought=n.bought,item_recovery=n.recovered
 from game.stamina_now() n where a.user_id=game.uid()
$$;

-- What the client shows. Times are seconds left, so the device's clock does not matter.
create function game.stamina() returns jsonb
language sql stable security definer set search_path='' as $$
 select jsonb_build_object('current',n.current,'max',n.cap,'period',r.regen_seconds,
   'next',case when n.current>=n.cap then 0 else greatest(1,ceil(r.regen_seconds-extract(epoch from now()-n.since)))::int end,
   'herbs',a.herbs,'herb_power',r.herb_power,'herb_price',r.herb_price+r.herb_step*n.bought,'herb_step',r.herb_step,
   'item_left',greatest(0,r.item_daily-n.recovered),
   'reset',ceil(extract(epoch from (n.today+1+time '5:00') at time zone 'Asia/Tokyo'-now()))::int)
 from game.account a cross join game.stamina_rule r cross join game.stamina_now() n where a.user_id=game.uid()
$$;

-- A herb gets dearer with each one bought that day. The client sends no price.
create function game.buy_herb(op_id uuid,rev bigint)
returns jsonb language plpgsql security definer set search_path='' as $$
declare
 u uuid:=game.uid(); price int;
 body jsonb:=jsonb_build_array('buy_herb',rev);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 perform game.refresh_stamina();
 select r.herb_price+r.herb_step*a.herbs_bought into strict price
   from game.account a cross join game.stamina_rule r where a.user_id=u;
 update game.account set gold=gold-price,herbs=herbs+1,herbs_bought=herbs_bought+1
   where user_id=u and gold>=price and herbs<9999;
 if not found then raise exception 'insufficient'; end if;
 result:=jsonb_build_object('paid',price,'stamina',game.stamina())||game.credit_town(price);
 return game.record(op_id,body,result);
end $$;

-- A herb is never wasted: it needs room for its whole effect under the cap and the day's allowance.
create function game.use_herb(op_id uuid,rev bigint)
returns jsonb language plpgsql security definer set search_path='' as $$
declare
 u uuid:=game.uid(); a game.account; r game.stamina_rule;
 body jsonb:=jsonb_build_array('use_herb',rev);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 perform game.refresh_stamina();
 select * into strict a from game.account where user_id=u;
 select * into strict r from game.stamina_rule;
 if a.herbs<1 then raise exception 'no herb'; end if;
 if a.item_recovery+r.herb_power>r.item_daily then raise exception 'daily limit'; end if;
 if a.stamina+r.herb_power>(game.stamina_now()).cap then raise exception 'stamina full'; end if;
 update game.account set herbs=herbs-1,stamina=stamina+r.herb_power,item_recovery=item_recovery+r.herb_power
   where user_id=u;
 return game.record(op_id,body,jsonb_build_object('stamina',game.stamina()));
end $$;

-- The commands below change only where stamina is reserved, returned or reset.
create or replace function game.depart(op_id uuid,rev bigint,destination text default 'bridge',quest text default null)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid(); slot uuid; batch int[]; gate text; target game.opponent;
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
 if quest is null then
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
   batch:=batch[1:1];
   foes:=array[target];
 end if;
 update game.account set stamina=stamina-cardinality(batch) where user_id=u;
 -- Store prices, gear and opponent stats before returning any seeds.
 insert into game.run(user_id,revision,ruleset,area,job_points,hunt_id,reward_item,reward_price,job,start_xp,start_hp,start_mp,boost,origin,weapon,armor,accessory,opponents,seeds,stamina)
   select u,rev+1,13,destination,points,quest,bounty.reward_item,item_price,a.job,a.experience,a.hp,a.mp,game.bonuses(a.job,t.learned,
            (select f.learned from game.training f where f.user_id=u and f.job=0)),a.origin,
          game.effective_gear(w,a.personal_element),game.effective_gear(d,a.personal_element),
          game.effective_gear(c,a.personal_element),foes,batch,cardinality(batch)
   from game.account a
   left join game.training t using(user_id,job)
   join game.gear w on a.equipped=w.item and w.slot='weapon'
   left join game.gear d on a.armor=d.item and d.slot='armor'
   left join game.gear c on a.accessory=c.item and c.slot='accessory'
   where a.user_id=u returning id,seeds into strict slot,batch;
 return game.record(op_id,body,jsonb_build_object('run_id',slot,'area',destination,'hunt',quest,'job_points_per_win',points,'seeds',batch));
end $$;

create or replace function game.settle(op_id uuid,rev bigint,slot uuid,acts text[])
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid(); runrow game.run; outcome text; wins int:=0; total bigint:=0; value int; xp int; gain int;
 points_left int; points int; total_points int:=0;
 enemy game.opponent; verdict text[]; remaining_hp int; remaining_mp int;
 body jsonb; result jsonb;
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
 select * into runrow from game.run where user_id=u and id=slot and revision=rev and not closed and ruleset=13 for update;
 if not found then raise exception 'inactive run'; end if;
 if cardinality(acts)>cardinality(runrow.opponents) then raise exception 'bad battle count'; end if;
 points_left:=2147483647-coalesce((select earned from game.training where user_id=u and job=runrow.job),0);
 xp:=runrow.start_xp; remaining_hp:=runrow.start_hp; remaining_mp:=runrow.start_mp;
 for i in 1..cardinality(acts) loop
    enemy:=runrow.opponents[i];
    verdict:=string_to_array(game.replay(acts[i],runrow.job,xp,runrow.weapon,runrow.armor,
      runrow.accessory,enemy,runrow.seeds[i],remaining_hp,remaining_mp,runrow.boost,runrow.origin),':');
    outcome:=verdict[1];
    if outcome is null or outcome not in ('win','loss','fled') or (outcome<>'win' and i<>cardinality(acts)) then
       raise exception 'invalid combat';
    end if;
    remaining_hp:=greatest(1,verdict[2]::int);
    remaining_mp:=verdict[3]::int;
    value:=case when outcome='win' then enemy.gold else 0 end;
    gain:=case when outcome='win' then least(9900-xp,enemy.xp) else 0 end;
    if outcome='win' then wins:=wins+1; end if;
    points:=case when outcome='win' then least(runrow.job_points,points_left) else 0 end;
    total_points:=total_points+points;
    points_left:=points_left-points;
    insert into game.reward(user_id,run_id,seq,amount,xp,job_pt)
      values (u,slot,i,value,gain,points);
    xp:=xp+gain;
    total:=total+value;
 end loop;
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
        'hunt',runrow.hunt_id,'reward_item',case when wins=1 then runrow.reward_item end));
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
   delete from game.training where user_id=u;
   delete from game.hunt_progress where user_id=u;
   delete from game.owned where user_id=u;
   insert into game.owned(user_id,item,paid) select u,'sword',cost from game.catalog where item='sword';
   update game.account set player_name=title,allegiance=nation,personal_element=affinity_id,icon_id=portrait_id,gold=allowance,town='Haarlen',
     equipped='sword',armor=null,accessory=null,job=0,origin=game.initial_stats(),experience=0,hp=90,mp=50,
     stamina=(select base_cap from game.stamina_rule),stamina_at=now(),herbs=0 where user_id=u;
 else
   update game.account set player_name=title,allegiance=nation,personal_element=affinity_id,icon_id=portrait_id where user_id=u and allegiance is null;
   if not found then raise exception 'already registered'; end if;
 end if;
 return game.record(op_id,body,jsonb_build_object('starting_gold',case when fresh then allowance else 0 end));
end $$;

grant usage,create on schema game to game_rules;
alter function game.stamina_now() owner to game_rules;
alter function game.refresh_stamina() owner to game_rules;
alter function game.stamina() owner to game_rules;
alter function game.buy_herb(uuid,bigint) owner to game_rules;
alter function game.use_herb(uuid,bigint) owner to game_rules;
revoke create on schema game from game_rules;

create or replace function public.load() returns jsonb language sql stable security invoker
 set search_path='' as $$select game.load()||jsonb_build_object('stamina',game.stamina())$$;
create function public.buy_herb(op_id uuid,rev bigint)
 returns jsonb language sql security invoker set search_path='' as 'select game.buy_herb($1,$2)';
create function public.use_herb(op_id uuid,rev bigint)
 returns jsonb language sql security invoker set search_path='' as 'select game.use_herb($1,$2)';
revoke execute on function game.stamina_now(),game.refresh_stamina(),game.stamina(),
  game.buy_herb(uuid,bigint),game.use_herb(uuid,bigint),
  public.buy_herb(uuid,bigint),public.use_herb(uuid,bigint) from public,anon,authenticated;
grant execute on function game.stamina(),game.buy_herb(uuid,bigint),game.use_herb(uuid,bigint),
  public.buy_herb(uuid,bigint),public.use_herb(uuid,bigint) to authenticated;
