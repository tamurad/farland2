-- Drills (鍛錬): spend the current job's points to raise the caps of its best stats.
-- Caps limit every stat, both at a career change and while levelling. A drill never
-- raises a stat itself. The client sends only "drill"; cost and gain are computed here.

create function game.first_caps() returns game.stats
language sql immutable set search_path='' as $$ select 1500,800,200,200,200,200,200,200 $$;
create function game.last_caps() returns game.stats
language sql immutable set search_path='' as $$ select 5000,2500,500,500,500,500,500,500 $$;

-- cost = base + step*L + square_tenths*L*L/10, where L grows by one per `weight` of raised caps.
create table game.drill_rule(
  id boolean primary key default true check(id),
  base int not null check(base>0), step int not null check(step>=0),
  square_tenths int not null check(square_tenths>=0), weight int not null check(weight>0)
);
insert into game.drill_rule values (true,100,50,4,200);

-- The previous game's gains: +2/+1/+1 on the best stats and 26 split over HP and MP
-- (MP counts twice). Mystery is new here: the thief's and the mage's own strength.
create table game.job_drill(
  job int primary key references game.job, hp int not null, mp int not null, attack int not null, defense int not null,
  speed int not null, intelligence int not null, faith int not null, mystery int not null
);
insert into game.job_drill values
  (0,16,5,2,1,1,0,0,0),
  (1,16,5,2,1,1,0,0,0),
  (2,14,6,1,0,1,0,0,2),
  (3,10,8,0,0,0,2,1,1),
  (4,11,7,0,1,0,1,2,0);

-- Natural growth is fixed, so taking the excess off the Lv.1 values caps every later
-- calculation (battle, inn, career change) without touching those formulas.
create function game.fit_origin(job int,xp int,origin game.stats,caps game.stats) returns game.stats
language sql immutable strict set search_path='' as $$
 select origin.hp-greatest(0,n.hp-caps.hp),origin.mp-greatest(0,n.mp-caps.mp),
        origin.attack-greatest(0,n.attack-caps.attack),origin.defense-greatest(0,n.defense-caps.defense),
        origin.speed-greatest(0,n.speed-caps.speed),origin.intelligence-greatest(0,n.intelligence-caps.intelligence),
        origin.faith-greatest(0,n.faith-caps.faith),origin.mystery-greatest(0,n.mystery-caps.mystery)
 from game.natural_stats(job,xp,origin) n
$$;

alter table game.account add column caps game.stats not null default game.first_caps() check(caps is not null);
update game.account set hp=least(hp,(caps).hp),mp=least(mp,(caps).mp) where hp>(caps).hp or mp>(caps).mp;
do $$
declare c text;
begin
 for c in select conname from pg_constraint where conrelid='game.account'::regclass and contype='c'
    and pg_get_constraintdef(oid) ~ 'max_[hm]p' loop
   execute format('alter table game.account drop constraint %I',c);
 end loop;
end $$;
alter table game.account
  add constraint account_hp_range check(hp between 1 and least((caps).hp,game.max_hp(job,experience,origin))),
  add constraint account_mp_range check(mp between 0 and least((caps).mp,game.max_mp(job,experience,origin)));

create function game.drill_cost(caps game.stats) returns int
language sql stable set search_path='' as $$
 select r.base+r.step*l.n+r.square_tenths*l.n*l.n/10
 from game.drill_rule r cross join game.first_caps() f
 cross join lateral (select greatest(0,caps.hp-f.hp+2*(caps.mp-f.mp)
   +5*(caps.attack+caps.defense+caps.speed+caps.intelligence+caps.faith+caps.mystery
      -f.attack-f.defense-f.speed-f.intelligence-f.faith-f.mystery))/r.weight) l(n)
$$;

create function game.drill(op_id uuid,rev bigint)
returns jsonb language plpgsql security definer set search_path='' as $$
declare
 u uuid:=game.uid(); a game.account; top game.stats:=game.last_caps(); raised game.stats; cost int;
 body jsonb:=jsonb_build_array('drill',rev);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select * into strict a from game.account where user_id=u;
 select least(top.hp,(a.caps).hp+d.hp),least(top.mp,(a.caps).mp+d.mp),
        least(top.attack,(a.caps).attack+d.attack),least(top.defense,(a.caps).defense+d.defense),
        least(top.speed,(a.caps).speed+d.speed),least(top.intelligence,(a.caps).intelligence+d.intelligence),
        least(top.faith,(a.caps).faith+d.faith),least(top.mystery,(a.caps).mystery+d.mystery)
   into strict raised from game.job_drill d where d.job=a.job;
 if raised=a.caps then raise exception 'cap reached'; end if;
 cost:=game.drill_cost(a.caps);
 update game.training set spent=spent+cost where user_id=u and job=a.job and earned-spent>=cost;
 if not found then raise exception 'insufficient job points'; end if;
 update game.account set caps=raised where user_id=u;
 return game.record(op_id,body,jsonb_build_object('cost',cost,'caps',raised));
end $$;

create function game.caps() returns jsonb
language sql stable security definer set search_path='' as $$
 select to_jsonb(a.caps) from game.account a where a.user_id=game.uid()
$$;

-- The commands below change only where a stat meets its cap.
create or replace function game.rest(op_id uuid,rev bigint)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid(); a game.account; dev int; cost int; camp boolean;
 body jsonb:=jsonb_build_array('rest',rev);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select * into strict a from game.account where user_id=u;
 a.origin:=game.fit_origin(a.job,a.experience,a.origin,a.caps);
 select development into strict dev from game.town where id=a.town;
 cost:=game.inn_cost(game.max_hp(a.job,a.experience,a.origin)-a.hp,
                         game.max_mp(a.job,a.experience,a.origin)-a.mp,dev);
 if cost=0 then raise exception 'already rested'; end if;
 camp:=a.gold<cost;
 if camp and a.hp=game.max_hp(a.job,a.experience,a.origin) then raise exception 'insufficient'; end if;
 if camp then cost:=0; end if;
 update game.account set gold=gold-cost,hp=game.max_hp(a.job,a.experience,a.origin),
   mp=case when camp then mp else game.max_mp(a.job,a.experience,a.origin) end where user_id=u;
 return game.record(op_id,body,jsonb_build_object('paid',cost,'camped',camp)||game.credit_town(cost));
end $$;

create or replace function game.change_job(op_id uuid,rev bigint,target int)
returns jsonb language plpgsql security definer set search_path='' as $$
declare
 u uuid:=game.uid(); a game.account;
 old_stats game.stats; bonus game.stats; rolled game.stats; rates int[];
 body jsonb:=jsonb_build_array('change_job',rev,target);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select * into strict a from game.account where user_id=u;
 if target is null or target not between 1 and 4 then raise exception 'unknown job'; end if;
 if a.experience<4900 or not exists(
    select 1 from game.training where user_id=u and job=0 and earned>=100
 ) then raise exception 'job locked'; end if;
 old_stats:=game.natural_stats(a.job,a.experience,game.fit_origin(a.job,a.experience,a.origin,a.caps));
 -- hp, mp, attack, defense, speed, intelligence, faith, mystery.
 bonus:=case target
    when 1 then row(185,0,52,52,10,0,10,0)::game.stats
    when 2 then row(65,7,32,0,52,20,0,52)::game.stats
    when 3 then row(45,82,10,10,10,52,27,27)::game.stats
    when 4 then row(74,52,20,26,10,27,52,10)::game.stats end;
 -- Draw independently, once after all validations. Keep exact ratios in the original receipt.
 rates:=array(select 1140+floor(random()*861)::int from generate_series(1,8));
 rolled:=row(game.carry(old_stats.hp,100,bonus.hp,(a.caps).hp,rates[1]),
             game.carry(old_stats.mp,50,bonus.mp,(a.caps).mp,rates[2]),
             game.carry(old_stats.attack,20,bonus.attack,(a.caps).attack,rates[3]),
             game.carry(old_stats.defense,10,bonus.defense,(a.caps).defense,rates[4]),
             game.carry(old_stats.speed,12,bonus.speed,(a.caps).speed,rates[5]),
             game.carry(old_stats.intelligence,15,bonus.intelligence,(a.caps).intelligence,rates[6]),
             game.carry(old_stats.faith,10,bonus.faith,(a.caps).faith,rates[7]),
             game.carry(old_stats.mystery,10,bonus.mystery,(a.caps).mystery,rates[8]))::game.stats;
 update game.account set job=target,experience=0,origin=rolled,hp=rolled.hp,mp=rolled.mp where user_id=u;
 return game.record(op_id,body,jsonb_build_object('previous_job',a.job,'previous_level',1+a.experience/100,
        'inheritance_rates',rates,'rate_denominator',3000));
end $$;

create or replace function game.settle(op_id uuid,rev bigint,slot uuid,acts text[])
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid(); runrow game.run; outcome text; wins int:=0; total bigint:=0; value int; xp int; gain int;
 points_left int; points int; total_points int:=0;
 enemy game.opponent; verdict text[]; remaining_hp int; remaining_mp int;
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
 select * into runrow from game.run where user_id=u and id=slot and revision=rev and not closed and ruleset=13 for update;
 if not found then raise exception 'inactive run'; end if;
 if cardinality(acts)>cardinality(runrow.opponents) then raise exception 'bad battle count'; end if;
 points_left:=2147483647-coalesce((select earned from game.training where user_id=u and job=runrow.job),0);
 -- Caps cannot change while a run is open, so the account still holds the departure's.
 select (a.caps).* into strict caps from game.account a where a.user_id=u;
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
     equipped='sword',armor=null,accessory=null,job=0,origin=game.initial_stats(),caps=game.first_caps(),experience=0,hp=90,mp=50,
     stamina=(select base_cap from game.stamina_rule),stamina_at=now(),herbs=0 where user_id=u;
 else
   update game.account set player_name=title,allegiance=nation,personal_element=affinity_id,icon_id=portrait_id where user_id=u and allegiance is null;
   if not found then raise exception 'already registered'; end if;
 end if;
 return game.record(op_id,body,jsonb_build_object('starting_gold',case when fresh then allowance else 0 end));
end $$;

grant select on game.drill_rule,game.job_drill to game_rules;
grant update(caps) on game.account to game_rules;
grant execute on function game.first_caps(),game.last_caps(),game.drill_cost(game.stats),
  game.fit_origin(int,int,game.stats,game.stats) to game_rules;
grant usage,create on schema game to game_rules;
alter function game.drill(uuid,bigint) owner to game_rules;
alter function game.caps() owner to game_rules;
revoke create on schema game from game_rules;

create or replace function public.load() returns jsonb language sql stable security invoker
 set search_path='' as $$select game.load()||jsonb_build_object('stamina',game.stamina(),'caps',game.caps())$$;
create function public.drill(op_id uuid,rev bigint)
 returns jsonb language sql security invoker set search_path='' as 'select game.drill($1,$2)';
revoke all on game.drill_rule,game.job_drill from public,anon,authenticated;
revoke execute on function game.first_caps(),game.last_caps(),game.drill_cost(game.stats),
  game.fit_origin(int,int,game.stats,game.stats),game.caps(),game.drill(uuid,bigint),public.drill(uuid,bigint)
  from public,anon,authenticated;
grant execute on function game.caps(),game.drill(uuid,bigint),public.drill(uuid,bigint) to authenticated;
