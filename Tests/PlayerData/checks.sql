-- Established characters funded for the shop, inn and resale cases.
insert into game.account(user_id) values ('00000000-0000-0000-0000-000000000001'),('00000000-0000-0000-0000-000000000002'),('00000000-0000-0000-0000-000000000003');
update game.account set gold=300;
update game.account set town='Galdobel' where user_id='00000000-0000-0000-0000-000000000001';
insert into game.owned select user_id,'sword',50 from game.account;
-- These replay fixtures already learned Strong Blow. Account 4 starts untrained below.
insert into game.training(user_id,job,earned,learned,spent) select user_id,0,10,array[5],10 from game.account;

-- Each tab includes the common items, and each slot has its own range.
do $$begin
 assert not exists (
   select t.id,s.slot from game.town t
     cross join (values ('weapon'),('armor'),('accessory')) s(slot)
     left join game.catalog c on c.shop='storefront' and (c.town is null or c.town=t.id)
     left join game.gear g on g.item=c.item and g.slot=s.slot
    group by t.id,s.slot having count(g.item) not between 6 and 12
 );
 assert (select array_agg(distinct g.weapon_kind order by g.weapon_kind)=array['knife','sword']
   from game.catalog c join game.gear g using(item)
   where c.shop='storefront' and (c.town is null or c.town='Haarlen') and g.slot='weapon');
 raise notice 'OK: 6-12 items per equipment slot in every main shop, only swords and knives in Haarlen';
end $$;

-- Check round-to-even, the small-deficit exception and the two development thresholds.
do $$begin
 assert game.inn_cost(0,0,150)=0 and game.inn_cost(0,1,150)=5;
 assert game.inn_cost(90,10,999)=5 and game.inn_cost(89,50,150)=11;
 assert game.inn_cost(90,11,299)=5 and game.inn_cost(90,11,300)=15;
 assert game.inn_cost(90,11,699)=15 and game.inn_cost(90,11,700)=30;
 assert game.inn_cost(120,20,300)=39 and game.inn_cost(120,20,700)=102;
 assert game.inn_cost(122,0,0)=6 and game.inn_cost(126,0,0)=6;
end $$;

do $$declare seeds int[]:=game.issue_seeds();
 bad_rate int;
begin
 assert cardinality(seeds)=10 and (select bool_and(n between 1 and 2125085000) from unnest(seeds) n);
 assert (select min(crit)=6 and max(crit)=20 from game.gear where slot='weapon');
 foreach bad_rate in array array[5,21] loop
   begin
     update game.gear set crit=bad_rate where item='sword';
     raise exception 'out-of-range critical rate accepted: %',bad_rate;
   exception when check_violation then null; end;
 end loop;
 raise notice 'OK: critical rate endpoints 6 and 20, rejected 5 and 21';
end $$;
-- Seed 17074 rolls 30 and 29 after two attacks. One point of Mystery changes both outcomes.
do $$declare sword game.gear; foe game.opponent;
 knife game.gear; plate game.gear; sapphire game.gear;
 hammer game.gear; ruby game.gear;
begin
 select * into strict sword from game.gear where item='sword';
 select * into strict foe from game.opponent where species=0;
 foe.speed:=13;
 assert game.replay('SSN',0,0,sword,null,null,foe,17074,null,null,game.bonuses(0,array[5]))='unfinished:26:38:56:3:0:20';
 assert game.replay('SSN',0,100,sword,null,null,foe,17074,null,null,game.bonuses(0,array[5]))='unfinished:38:40:52:0:2:20';
 foe.speed:=12;
 assert game.replay('SSN',0,0,sword,null,null,foe,415,null,null,game.bonuses(0,array[5]))='unfinished:23:38:87:3:2:20';
 assert game.replay('SSNSS',0,0,sword,null,null,foe,415,null,null,game.bonuses(0,array[5]))='loss:0:38:59:0:0:20';
 assert game.replay('F',0,0,sword,null,null,foe,2)='fled:90:50:145:0:0:30';
 assert game.replay('F',0,0,sword,null,null,foe,7)='unfinished:73:50:145:0:0:30';
 assert game.replay('FF',0,0,sword,null,null,foe,7)='fled:73:50:145:0:0:30';
 assert game.replay('FS',0,0,sword,null,null,foe,2)='illegal';
 assert game.replay('FSN',0,0,sword,null,null,foe,1)='illegal';
 assert game.replay('G',0,0,sword,null,null,foe,1)='illegal';
 assert game.replay('SSN',0,0,sword,null,null,foe,5,90,9,game.bonuses(0,array[5]))='illegal';
 assert game.replay('SSN',0,0,sword,null,null,foe,415)='illegal';
 assert game.replay('SSN',0,0,sword,null,null,foe,4,null,null,game.bonuses(0,array[6]))='illegal';
 assert game.replay('SSN',0,0,sword,null,null,foe,4,null,null,game.bonuses(0,array[5,6]))='unfinished:51:38:75:0:0:20';
 assert game.replay('S',0,0,sword,null,null,foe,5,91,50)='illegal';
 -- Advanced jobs use only bought skills, plus the apprentice's Strong Blow.
 assert game.replay('N',1,0,sword,null,null,foe,4,null,null,game.bonuses(1,'{}'))='illegal';
 assert game.replay('N',1,0,sword,null,null,foe,4,null,null,game.bonuses(1,'{}',array[5]))<>'illegal';
 assert game.replay('N',1,0,sword,null,null,foe,4,null,null,game.bonuses(1,array[105]))<>'illegal';
 assert game.replay('P',1,0,sword,null,null,foe,4,null,null,game.bonuses(1,'{}',array[5]))='illegal';
 assert game.replay('P',1,0,sword,null,null,foe,4,null,null,game.bonuses(1,array[19],array[5]))<>'illegal';
 assert game.replay('S',1,0,sword,null,null,foe,4,null,null,game.bonuses(1,'{}'))<>'illegal';
 assert (game.bonuses(1,array[19],array[5,6])).cost=100 and (game.bonuses(1,array[19],array[5,6])).parry=5;
 assert game.replay('S',0,0,sword,null,null,foe,5,0,50)='illegal';
 assert game.replay('F',0,0,sword,null,null,foe,2,1,0)='fled:1:0:145:0:0:30';
 foe.mystery:=-1;
 assert game.replay('SSN',0,0,sword,null,null,foe,5)='illegal';
 -- The hammer's 210% critical must turn 30 into 63 even when using float32 for variance.
 select * into strict hammer from game.gear where item='hammer';
 select * into strict ruby from game.gear where item='ruby';
 select * into strict foe from game.opponent where species=0;
 foe.element:=0;
 assert game.replay('S',1,100,hammer,null,ruby,foe,8)='unfinished:81:53:82:0:0:30';
 select * into strict foe from game.opponent where species=6;
 select * into strict knife from game.gear where item='knife';
 select * into strict plate from game.gear where item='plate';
 select * into strict sapphire from game.gear where item='sapphire';
 -- A tortoise has only enough MP for the first heavy attack. Turn six is a basic attack.
 assert game.replay('SSSSSS',0,0,knife,plate,sapphire,foe,10)='unfinished:79:50:51:0:0:0';
 assert (select min(xp)=10 and max(xp)=30 and sum(xp)=164 from game.opponent where species between 1 and 10);
 raise notice 'OK: bidirectional mystery, defense and faith, escape and retry, enemy MP and basic attack fallback';
end $$;
-- Install deterministic server fixtures for the transaction tests only.
create or replace function game.issue_seeds() returns int[]
language sql volatile set search_path = '' as $$
  -- Ten slimes allow the hammer to win a full batch without healing.
  select array_fill(117,array[10])
$$;
do $checks$
declare role_name text; tbl text; fn record;
begin
 foreach role_name in array array['anon','authenticated'] loop
  foreach tbl in array array['country','road','town','restart_grant','account','owned','gear','catalog','opponent','ability','training','hunt','destination','hunt_progress','run','reward','receipt','facility','job','job_rank','job_title','skill','job_skill'] loop
   assert not has_table_privilege(role_name,'game.'||tbl,'SELECT, INSERT, UPDATE, DELETE, TRUNCATE');
   assert not has_any_column_privilege(role_name,'game.'||tbl,'SELECT, INSERT, UPDATE');
  end loop;
  assert not has_function_privilege(role_name, 'game.credit_town(int)', 'EXECUTE');
  assert not has_function_privilege(role_name, 'game.effective_gear(game.gear,int)', 'EXECUTE');
  assert not has_function_privilege(role_name, 'game.bonuses(int,int[],int[])', 'EXECUTE');
  assert not has_function_privilege(role_name, 'game.encounter(text,int)', 'EXECUTE');
  assert not has_function_privilege(role_name, 'game.wear(text,text)', 'EXECUTE');
  assert not has_function_privilege(role_name, 'game.issue_seeds()', 'EXECUTE');
  assert not has_function_privilege(role_name, 'game.record(uuid,jsonb,jsonb)', 'EXECUTE');
  assert not has_function_privilege(role_name, 'game.job_info(int,int)', 'EXECUTE');
  assert not has_function_privilege(role_name, 'game.prior(uuid,bigint,jsonb)', 'EXECUTE');
 end loop;
 for fn in select p.oid from pg_proc p join pg_namespace n on n.oid=p.pronamespace where n.nspname='game' or (n.nspname='public' and p.prosrc like 'select game.%') loop
  assert not has_function_privilege('anon',fn.oid,'EXECUTE');
 end loop;
 assert (select not rolbypassrls and not rolsuper and not rolcanlogin from pg_roles where rolname='game_rules');
 raise notice 'OK: no direct DML, column or internal accounting access; no anonymous commands';
end $checks$;
set local role authenticated;
do $checks$
declare
 x uuid:=gen_random_uuid(); b uuid:=gen_random_uuid(); s uuid:=gen_random_uuid();
 slot uuid; r jsonb; r2 jsonb; win text:='SS'; invalids text[];
begin
 begin perform public.depart(x,0); raise exception 'unauthenticated accepted';
 exception when others then if sqlerrm<>'identity/request required' then raise;end if; end;
 perform set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000001',true);
 begin update game.account set gold=gold; raise exception 'direct update accepted'; exception when insufficient_privilege then null;end;
 begin perform public.buy(gen_random_uuid(),0,'closed','hammer'); raise exception 'wrong shop accepted';
 exception when others then if sqlerrm<>'not sold' then raise;end if;end;
 r:=public.buy(x,0,'storefront','hammer');
 assert r->>'gold'='120' and r->>'revision'='1' and r->>'equipped'='sword' and r->>'purchased'='hammer';
 assert r=public.buy(x,0,'storefront','hammer');
 begin perform public.buy(x,0,'storefront','staff'); raise exception 'operation conflict missed';
 exception when others then if sqlerrm<>'operation conflict' then raise;end if; end;
 begin perform public.buy(gen_random_uuid(),1,'storefront','forge_hammer'); raise exception 'overspending accepted';
 exception when others then if sqlerrm<>'insufficient' then raise; end if; end;
 begin perform public.buy(gen_random_uuid(),0,'storefront','staff'); raise exception 'stale revision accepted';
 exception when others then if sqlerrm<>'stale revision' then raise; end if; end;
 raise notice 'OK: direct write, missing identity, store, price, retry, conflict, stale revision, funds';
 begin perform public.rest(gen_random_uuid(),1); raise exception 'rested while full';
 exception when others then if sqlerrm<>'already rested' then raise; end if; end;
 r:=public.equip(gen_random_uuid(),1,'weapon','hammer');
 assert r->>'gold'='120' and r->>'equipped'='hammer';
 r:=public.depart(b,2,'grassland'); slot:=(r->>'run_id')::uuid;
 assert r=public.depart(b,2,'grassland') and jsonb_array_length(r->'seeds')=10;
 begin perform public.rest(gen_random_uuid(),3); raise exception 'rested during run';
 exception when others then if sqlerrm<>'active run' then raise; end if; end;
 begin perform public.equip(gen_random_uuid(),3,'weapon','sword'); raise exception 'equipment swap during run';
 exception when others then if sqlerrm<>'active run' then raise; end if; end;
 begin perform public.buy(gen_random_uuid(),3,'storefront','leather'); raise exception 'purchase during run';
 exception when others then if sqlerrm<>'active run' then raise; end if; end;
 begin perform public.depart(gen_random_uuid(),3); raise exception 'parallel departure accepted';
 exception when others then if sqlerrm<>'active run' then raise; end if; end;
 perform set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000002',true);
 begin perform public.settle(s,0,slot,array[win]); raise exception 'foreign run accepted';
 exception when others then if sqlerrm<>'inactive run' then raise; end if; end;
 perform set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000001',true);
 begin perform public.settle(s,3,slot,array_fill(win,array[11])); raise exception 'too many accepted';
 exception when others then if sqlerrm<>'bad battle count' then raise; end if; end;
 -- Seed 117 now branches on N (roll 19), killing the slime. Reject a fabricated
 -- second command after the kill, and the incomplete one-hit basic attack.
 foreach invalids slice 1 in array array[array[win,'NN'],array[win,'S'],array[win,'G'],array[win,'SSS'],array[win,'SSNSS'],array[win,null],array[win,'Z']] loop
   begin perform public.settle(s,3,slot,invalids); raise exception 'invalid battle accepted';
   exception when others then if sqlerrm<>'invalid combat' then raise; end if; end;
 end loop;
 begin perform public.settle(s,3,slot,array_fill(win,array[9])||array['S']); raise exception 'bad 10th accepted';
 exception when others then if sqlerrm<>'invalid combat' then raise; end if; end;
 raise notice 'OK: duplicate run, other player, excessive count, invalid moves, incomplete battle, extra actions, invalid tenth';
 r:=public.settle(s,3,slot,array_fill(win,array[10]));
 assert r->>'xp'='100' and r->>'level'='2' and r->>'gold'='280' and r->>'reward'='160';
 assert r->>'hp'='60' and r->>'mp'='50';
 assert r=public.settle(s,3,slot,array_fill(win,array[10]));
 begin perform public.settle(gen_random_uuid(),4,slot,array[win]); raise exception 'settled run reused';
 exception when others then if sqlerrm<>'inactive run' then raise; end if; end;
 r2:=public.depart(gen_random_uuid(),4);
 r2:=public.settle(gen_random_uuid(),5,(r2->>'run_id')::uuid,array['SSN']);
 assert r2->>'xp'='100' and r2->>'level'='2' and r2->>'gold'='280' and r2->>'reward'='0';
 assert r2->>'hp'='1' and r2->>'mp'='37';
 assert r=public.settle(s,3,slot,array_fill(win,array[10]));
 raise notice 'OK: 10 wins once, response lost/retried, run reuse rejected, carryover after level-up, defeat at one HP, old receipt';
end $checks$;
reset role;
do $$begin
 assert (select count(*)=11 and sum(amount)=160 and sum(xp)=100 from game.reward where user_id='00000000-0000-0000-0000-000000000001');
 assert (select count(*)=2 from game.owned where user_id='00000000-0000-0000-0000-000000000001');
 assert (select count(*)=6 from game.receipt where user_id='00000000-0000-0000-0000-000000000001');
 assert (select gold=280 and revision=6 and experience=100 and hp=1 and mp=37 from game.account where user_id='00000000-0000-0000-0000-000000000001');
 assert (select gold=300 and revision=0 and experience=0 from game.account where user_id='00000000-0000-0000-0000-000000000002');
 raise notice 'OK: no partial or duplicate rewards, unaffected second account';
end$$;

-- The bridge equipment fixture uses a separate seed from the ten slimes.
create or replace function game.issue_seeds() returns int[]
language sql volatile set search_path='' as $$ select array_fill(7,array[10]) $$;
set local role authenticated;
do $$
declare
 r jsonb; op uuid:=gen_random_uuid(); run uuid;
begin
 perform set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000003',true);
 begin perform public.equip(gen_random_uuid(),0,'weapon','hammer'); raise exception 'unowned gear';
 exception when others then if sqlerrm<>'invalid equipment' then raise; end if; end;
 begin perform public.equip(gen_random_uuid(),0,'armor','sword'); raise exception 'slot mismatch';
 exception when others then if sqlerrm<>'invalid equipment' then raise; end if; end;
 begin perform public.equip(gen_random_uuid(),0,'weapon',null); raise exception 'weapon removed';
 exception when others then if sqlerrm<>'invalid equipment' then raise; end if; end;
 r:=public.buy(op,0,'storefront','robe');
 assert r=public.buy(op,0,'storefront','robe') and r->>'armor' is null and r->>'gold'='180';
 begin perform public.buy(gen_random_uuid(),1,'storefront','robe'); raise exception 'owned item purchased again';
 exception when others then if sqlerrm<>'already owned' then raise; end if; end;
 r:=public.travel(gen_random_uuid(),1,'Miolca');
 r:=public.travel(gen_random_uuid(),2,'Lusena');
 r:=public.buy(gen_random_uuid(),3,'storefront','sapphire');
 assert r->>'accessory' is null and r->>'gold'='90';
 r:=public.travel(gen_random_uuid(),4,'Miolca');
 r:=public.travel(gen_random_uuid(),5,'Haarlen');
 r:=public.buy(gen_random_uuid(),6,'storefront','knife');
 assert r->>'equipped'='sword' and r->>'gold'='10';
 r:=public.equip(gen_random_uuid(),7,'armor','robe');
 r:=public.equip(gen_random_uuid(),8,'accessory','sapphire');
 r:=public.equip(gen_random_uuid(),9,'weapon','knife');
 assert r->>'equipped'='knife' and r->>'armor'='robe' and r->>'accessory'='sapphire';
 r:=public.equip(gen_random_uuid(),10,'armor',null);
 assert r->>'armor' is null and r->>'accessory'='sapphire';
 r:=public.equip(gen_random_uuid(),11,'armor','robe');
 r:=public.equip(gen_random_uuid(),12,'accessory',null);
 assert r->>'accessory' is null and r->>'armor'='robe';
 r:=public.equip(gen_random_uuid(),13,'accessory','sapphire');
 op:=gen_random_uuid();
 r:=public.equip(op,14,'weapon','sword');
 assert r=public.equip(op,14,'weapon','sword') and r->>'gold'='10';
 r:=public.depart(gen_random_uuid(),15);
 run:=(r->>'run_id')::uuid;
 -- The amulet gives the sword water affinity. A sixth action is already too late.
 begin perform public.settle(gen_random_uuid(),16,run,array['SSNSSS']); raise exception 'extra action accepted';
 exception when others then if sqlerrm<>'invalid combat' then raise; end if; end;
 r:=public.settle(gen_random_uuid(),16,run,array['SSNSS']);
 assert r->>'gold'='110' and r->>'xp'='25' and r->>'revision'='17';
 raise notice 'OK: three slots, ownership, duplicate purchase, free re-equip, removal and elemental replay';
end $$;
reset role;

-- The fallback recovers HP only. No client-selected price, recovery amount or target user.
savepoint camping;
update game.account set gold=4,hp=1,mp=0 where user_id='00000000-0000-0000-0000-000000000002';
set local role authenticated;
do $$declare r jsonb; op uuid:=gen_random_uuid();
begin
 perform set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000002',true);
 r:=public.rest(op,0);
 assert r->>'gold'='4' and r->>'hp'='90' and r->>'mp'='0' and r->>'paid'='0' and r->>'camped'='true';
 assert public.rest(op,0)=r;
 begin perform public.rest(gen_random_uuid(),1); raise exception 'MP restored for free';
 exception when others then if sqlerrm<>'insufficient' then raise; end if; end;
end $$;
reset role;
update game.account set gold=11,hp=1,mp=0 where user_id='00000000-0000-0000-0000-000000000002';
set local role authenticated;
do $$declare r jsonb; op uuid:=gen_random_uuid();
begin
 r:=public.rest(op,1);
 assert r->>'gold'='0' and r->>'hp'='90' and r->>'mp'='50' and r->>'paid'='11' and r->>'camped'='false';
 assert r=public.rest(op,1);
 raise notice 'OK: 11 G for 139 missing, exact payment and free HP-only camping with insufficient funds';
end $$;
reset role;
rollback to camping;
release savepoint camping;

-- A balance update between departure and settlement must not change a pending fight.
savepoint staff_snapshot;
update game.account set town='Miolca' where user_id='00000000-0000-0000-0000-000000000002';
create or replace function game.issue_seeds() returns int[]
language sql volatile set search_path = '' as $$
  select array_fill(7,array[10])
$$;
set local role authenticated;
do $$declare r jsonb;
begin
 perform set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000002',true);
 r:=public.buy(gen_random_uuid(),0,'storefront','staff');
 assert r->>'equipped'='sword' and r->>'gold'='140';
 r:=public.equip(gen_random_uuid(),1,'weapon','staff');
 r:=public.depart(gen_random_uuid(),2);
 perform set_config('test.staff_run',r->>'run_id',true);
end $$;
reset role;
update game.gear set skill_multiplier=100 where item='staff';
do $$begin
 assert (select (weapon).skill_multiplier=125 and (opponents[1]).speed=12 and (opponents[1]).mystery=10 and ruleset=16
         and (opponents[1]).mp=30 and (opponents[1]).intelligence=31
         and (opponents[1]).attack=27 and (opponents[1]).defense=3 and (opponents[1]).faith=3
         from game.run where id=current_setting('test.staff_run')::uuid);
end $$;
set local role authenticated;
do $$declare r jsonb;
begin
 -- 24 + 20 + 73 + 30 defeats the enemy. Recalculating with the reduced multiplier would not.
 r:=public.settle(gen_random_uuid(),3,current_setting('test.staff_run')::uuid,array['SSNS']);
 assert r->>'gold'='240' and r->>'xp'='25';
 raise notice 'OK: staff skill multiplier and rival stats captured at departure';
end $$;
reset role;
rollback to staff_snapshot;
release savepoint staff_snapshot;

-- FieldCheck.cs uses these same ten seeds in the Unity player.
savepoint meadow;
create or replace function game.issue_seeds() returns int[]
language sql volatile set search_path = '' as $$
  select array[2,322122748,1395865835,751619355,1610619375,966368832,536871255,1825366091,1181120838,2040158077]
$$;
set local role authenticated;
do $$declare r jsonb; op uuid:=gen_random_uuid();
begin
 perform set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000002',true);
 begin perform public.depart(gen_random_uuid(),0,'slime'); raise exception 'client picked foe';
 exception when others then if sqlerrm<>'unknown destination' then raise; end if; end;
 r:=public.depart(op,0,'grassland');
 assert r->>'area'='grassland' and r=public.depart(op,0,'grassland');
 begin perform public.depart(op,0,'bridge'); raise exception 'destination changed';
 exception when others then if sqlerrm<>'operation conflict' then raise; end if; end;
 perform set_config('test.field_run',r->>'run_id',true);
end $$;
reset role;
do $$begin
 assert (select array_agg((r.opponents[i]).species order by i)=array[1,2,7,4,8,5,3,9,6,10]
         from game.run r,generate_subscripts(r.opponents,1) i
         where r.id=current_setting('test.field_run')::uuid);
end $$;
update game.opponent set gold=5000,xp=900,hp=200 where species=1;
set local role authenticated;
do $$declare r jsonb; op uuid:=gen_random_uuid(); id uuid:=current_setting('test.field_run')::uuid;
 actions text[]:=array['SS','SSS','SSFSS','SSSS','SSN','SSS','SSS'];
begin
 begin perform public.settle(gen_random_uuid(),1,id,array['SSS']); raise exception 'wrong opponent accepted';
 exception when others then if sqlerrm<>'invalid combat' then raise; end if; end;
 r:=public.settle(op,1,id,actions);
 assert r->>'gold'='460' and r->>'reward'='160' and r->>'xp'='96' and r->>'level'='1';
 assert r->>'hp'='14' and r->>'mp'='38';
 assert r=public.settle(op,1,id,actions);
 op:=gen_random_uuid();
 r:=public.rest(op,2);
 assert r->>'gold'='455' and r->>'paid'='5' and r->>'hp'='90' and r->>'mp'='50';
 assert r=public.rest(op,2);
 raise notice 'OK: field draw, seven wins, locked opponent snapshot and idempotent inn visit';
end $$;
reset role;
-- Resume with the last three species from the Unity replay after the inn visit.
create or replace function game.issue_seeds() returns int[]
language sql volatile set search_path = '' as $$
  select array[1825366091,1181120838,2040158077,2,2,2,2,2,2,2]
$$;
set local role authenticated;
do $$declare r jsonb; op uuid:=gen_random_uuid(); id uuid;
begin
 r:=public.depart(gen_random_uuid(),3,'grassland');
 id:=(r->>'run_id')::uuid;
 -- The tortoise falls to a double blow on turn three, saving two counterattacks.
 r:=public.settle(op,4,id,array['SSSSSS','SSN','SSNSS']);
 assert r->>'gold'='575' and r->>'reward'='120' and r->>'xp'='164' and r->>'level'='2';
 assert r->>'hp'='28' and r->>'mp'='24';
 raise notice 'OK: the last three species preserve the remaining HP and MP through level-up';
end $$;
reset role;
-- Mirror CheckRecovery after the first ten wins. The last battle pays nothing.
update game.opponent set gold=16,xp=10,hp=40 where species=1;
-- Discard any unused rolls before injecting a new deterministic seed batch.
update game.journey set pending=null where user_id=game.uid();
create or replace function game.issue_seeds() returns int[]
language sql volatile set search_path = '' as $$
  select array[2,2,2000000259,751619760,966368267,1181116113,1395864374,1610613884,1825361232,2040109791]
$$;
set local role authenticated;
do $$declare r jsonb; op uuid:=gen_random_uuid(); id uuid;
 actions text[]:=array['SS','SS','SS'];
begin
 r:=public.depart(gen_random_uuid(),5,'grassland');
 id:=(r->>'run_id')::uuid;
 begin perform public.settle(op,6,id,actions||array['SS']); raise exception 'continued after loss';
 exception when others then if sqlerrm<>'invalid combat' then raise; end if; end;
 r:=public.settle(op,6,id,actions);
 assert r->>'battles'='3' and r->>'gold'='607' and r->>'reward'='32' and r->>'xp'='184';
 assert r=public.settle(op,6,id,actions);
 assert r->>'hp'='1' and r->>'mp'='24';
 r:=public.rest(gen_random_uuid(),7);
 assert r->>'gold'='600' and r->>'paid'='7' and r->>'hp'='96' and r->>'mp'='53';
 raise notice 'OK: two consecutive slimes, loss to drake and earlier field rewards preserved once';
end $$;
reset role;
do $$begin
 assert (select count(*)=13 and sum(job_pt)=12 and sum(amount)=312 and sum(xp)=184
         from game.reward where user_id='00000000-0000-0000-0000-000000000002');
end $$;
-- Match the UI path through a victory followed by an escape. The escape closes the run.
-- Discard any unused rolls before injecting a new deterministic seed batch.
update game.journey set pending=null where user_id=game.uid();
create or replace function game.issue_seeds() returns int[]
language sql volatile set search_path = '' as $$
  select array[2,2,11,751619760,966368267,1181116113,1395864374,1610613884,1825361232,2040109791]
$$;
set local role authenticated;
do $$declare r jsonb; op uuid:=gen_random_uuid(); id uuid;
 actions text[]:=array['SS','F'];
begin
 r:=public.depart(gen_random_uuid(),8,'grassland');
 id:=(r->>'run_id')::uuid;
 begin perform public.settle(op,9,id,actions||array['SS']); raise exception 'continued after escape';
 exception when others then if sqlerrm<>'invalid combat' then raise; end if; end;
 begin perform public.settle(op,9,id,array['SS','G']); raise exception 'old guard accepted';
 exception when others then if sqlerrm<>'invalid combat' then raise; end if; end;
 r:=public.settle(op,9,id,actions);
 assert r->>'battles'='2' and r->>'gold'='616' and r->>'reward'='16' and r->>'xp'='194';
 assert r=public.settle(op,9,id,actions);
 assert r->>'hp'='92' and r->>'mp'='53';
 raise notice 'OK: escaping closes the run without a reward, prior wins preserved once';
end $$;
reset role;
do $$begin
 assert (select count(*)=15 and sum(job_pt)=13 and sum(amount)=328 and sum(xp)=194
         from game.reward where user_id='00000000-0000-0000-0000-000000000002');
end $$;
rollback to meadow;
release savepoint meadow;

-- Town choice, local specialties and retained equipment are checked independently of the UI.
savepoint local_stock;
update game.account set gold=30000 where user_id='00000000-0000-0000-0000-000000000002';
set local role authenticated;
do $$declare r jsonb; op uuid:=gen_random_uuid();
begin
 perform set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000002',true);
 begin perform public.buy(gen_random_uuid(),0,'storefront','forge_hammer'); raise exception 'remote purchase';
 exception when others then if sqlerrm<>'not sold' then raise; end if; end;
 begin perform public.travel(gen_random_uuid(),0,'missing'); raise exception 'unknown town accepted';
 exception when others then if sqlerrm<>'unknown town' then raise; end if; end;
 r:=public.travel(op,0,'Galdobel');
 assert r=public.travel(op,0,'Galdobel') and r->>'town'='Galdobel' and r->>'gold'='30000';
 begin perform public.travel(op,0,'Miolca'); raise exception 'travel conflict';
 exception when others then if sqlerrm<>'operation conflict' then raise; end if; end;
 begin perform public.depart(gen_random_uuid(),1,'unknown'); raise exception 'unknown destination accepted';
 exception when others then if sqlerrm<>'unknown destination' then raise; end if; end;
 begin perform public.buy(gen_random_uuid(),1,'storefront','reef_coat'); raise exception 'remote armor';
 exception when others then if sqlerrm<>'not sold' then raise; end if; end;
 r:=public.buy(gen_random_uuid(),1,'storefront','forge_hammer');
 assert r->>'equipped'='sword' and r->>'gold'='29740' and r->>'purchased'='forge_hammer';
 r:=public.buy(gen_random_uuid(),2,'storefront','coal_ring');
 assert r->>'accessory' is null and r->>'gold'='29520';
 r:=public.travel(gen_random_uuid(),3,'Haarlen');
 r:=public.travel(gen_random_uuid(),4,'Miolca');
 begin perform public.buy(gen_random_uuid(),5,'storefront','coal_ring'); raise exception 'remote accessory';
 exception when others then if sqlerrm<>'not sold' then raise; end if; end;
 r:=public.buy(gen_random_uuid(),5,'storefront','reef_coat');
 assert r->>'armor' is null and r->>'gold'='4520';
 r:=public.buy(gen_random_uuid(),6,'storefront','leather');
 assert r->>'equipped'='sword' and r->>'gold'='4490';
 r:=public.equip(gen_random_uuid(),7,'weapon','forge_hammer');
 r:=public.equip(gen_random_uuid(),8,'armor','reef_coat');
 r:=public.equip(gen_random_uuid(),9,'accessory','coal_ring');
 r:=public.travel(gen_random_uuid(),10,'Nemris');
 assert r->>'town'='Nemris' and r->>'equipped'='forge_hammer' and r->>'accessory'='coal_ring'
   and r->>'armor'='reef_coat' and r->>'gold'='4490';
 r:=public.depart(gen_random_uuid(),11,'bridge');
 begin perform public.travel(gen_random_uuid(),12,'Rievel'); raise exception 'travel during battle';
 exception when others then if sqlerrm<>'active run' then raise; end if; end;
 raise notice 'OK: travel, common/local stock, regional loadout, no shopping or travel during battle';
end $$;
reset role;
rollback to local_stock;
release savepoint local_stock;

-- A special victory still gives exactly one job point. Neither XP nor Gold can substitute.
savepoint training_and_specials;
do $$begin
 assert game.draw('grassland',0) is null and game.draw('grassland',2125085001) is null;
 assert game.draw('bridge',100)=0;
 assert (select count(*) filter(where k<11)=9400 and count(*) filter(where k=11)=400
         and count(*) filter(where k=12)=200 from
         (select game.draw('grassland',i) k from generate_series(1,10000) i) x);
 assert (game.encounter('grassland',95)).gold=25000 and (game.encounter('grassland',2500098)).gold=50000;
 assert (game.encounter('grassland',2500195)).gold=25000 and (game.encounter('grassland',2125084998)).gold=50000;
 assert (game.encounter('grassland',2125085000)).gold=140 and (game.encounter('grassland',100)).xp=1000;
end $$;

create or replace function game.issue_seeds() returns int[]
language sql volatile set search_path='' as $$
 select array[437517495,470500,95,99,1,2,3,4,5,6]
$$;
insert into game.account(user_id,gold) values ('00000000-0000-0000-0000-000000000004',300);
insert into game.owned values ('00000000-0000-0000-0000-000000000004','sword',50);
set local role authenticated;
do $$declare r jsonb;
begin
 perform set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000004',true);
 begin perform public.learn(gen_random_uuid(),0,5); raise exception 'ability without points';
 exception when others then if sqlerrm<>'insufficient job points' then raise; end if; end;
 r:=public.depart(gen_random_uuid(),0,'grassland');
 assert r->>'job_level'='1' and r->>'job_points'='0';
 begin perform public.learn(gen_random_uuid(),1,5); raise exception 'learn during active run';
 exception when others then if sqlerrm<>'active run' then raise; end if; end;
end $$;
reset role;
do $$begin
 assert (select (opponents[1]).gold=50000 and (opponents[2]).gold=140 and (opponents[3]).gold=25000
         and not (boost).strong_blow and (boost).parry=0 from game.run where user_id=game.uid() and not closed);
end $$;
-- Mutating a catalog after departure must not alter this run's payout.
update game.opponent set gold=1,xp=1 where species in (11,12);
select set_config('test.run_id',(select id::text from game.run where user_id=game.uid() and not closed),true);
set local role authenticated;
do $$declare r jsonb; op uuid:=gen_random_uuid();
 id uuid:=current_setting('test.run_id')::uuid; moves text[]:=array['SSSSSSSSSS','SSSSSS'];
begin
 begin perform public.settle(gen_random_uuid(),1,id,array['SSNSSS']); raise exception 'unlearned skill';
 exception when others then if sqlerrm<>'invalid combat' then raise; end if; end;
 r:=public.settle(op,1,id,moves);
 assert r->>'gold'='50440' and r->>'xp'='1100' and r->>'level'='12';
 assert r->>'job_earned'='2' and r->>'job_gain'='2' and r->>'job_points'='2' and r->>'job_level'='1';
 assert r=public.settle(op,1,id,moves);
 begin perform public.settle(gen_random_uuid(),2,id,moves); raise exception 'duplicate special settlement';
 exception when others then if sqlerrm<>'inactive run' then raise; end if; end;
 begin perform public.learn(gen_random_uuid(),2,11); raise exception 'wrong profession accepted';
 exception when others then if sqlerrm<>'invalid ability' then raise; end if; end;
end $$;
reset role;
update game.training set earned=9 where user_id=game.uid() and job=0;
set local role authenticated;
do $$begin
 begin perform public.learn(gen_random_uuid(),2,5); raise exception 'Strong Blow with 9 PT';
 exception when others then if sqlerrm<>'insufficient job points' then raise; end if; end;
end $$;
reset role;
update game.training set earned=10 where user_id=game.uid() and job=0;
set local role authenticated;
do $$declare r jsonb; learn_op uuid:=gen_random_uuid();
begin
 r:=public.learn(learn_op,2,5);
 assert r @> '{"job_earned":10,"job_points":0,"job_level":1,"cost":10,"abilities":[5]}';
 assert r=public.learn(learn_op,2,5);
 begin perform public.learn(learn_op,2,6); raise exception 'conflicting request accepted';
 exception when others then if sqlerrm<>'operation conflict' then raise; end if; end;
 begin perform public.learn(gen_random_uuid(),3,5); raise exception 'duplicate purchase accepted';
 exception when others then if sqlerrm<>'already learned' then raise; end if; end;
 begin perform public.learn(gen_random_uuid(),3,6); raise exception 'overspend';
 exception when others then if sqlerrm<>'insufficient job points' then raise; end if; end;
 raise notice 'OK: special prizes fixed at departure, one PT per victory, exactly-once payouts and learning';
end $$;
reset role;
update game.training set earned=99 where user_id=game.uid() and job=0;
update game.account set experience=9900 where user_id=game.uid();
-- Discard any unused rolls before injecting a new deterministic seed batch.
update game.journey set pending=null where user_id=game.uid();
create or replace function game.issue_seeds() returns int[]
language sql volatile set search_path='' as $$ select array_fill(2,array[10]) $$;
set local role authenticated;
do $$declare r jsonb; id uuid;
begin
 r:=public.depart(gen_random_uuid(),3,'grassland');
 id:=(r->>'run_id')::uuid;
 assert r->>'job_earned'='99' and r->>'job_level'='1' and r->>'job_points'='89';
 r:=public.settle(gen_random_uuid(),4,id,array['S']);
 assert r->>'xp'='9900' and r->>'job_gain'='1' and r->>'job_level'='2' and r->>'job_points'='90';
end $$;
reset role;
update game.training set earned=109 where user_id=game.uid() and job=0;
set local role authenticated;
do $$begin
 begin perform public.learn(gen_random_uuid(),5,6); raise exception 'Parry with 99 PT';
 exception when others then if sqlerrm<>'insufficient job points' then raise; end if; end;
end $$;
reset role;
update game.training set earned=110 where user_id=game.uid() and job=0;
set local role authenticated;
do $$declare r jsonb;
begin
 r:=public.learn(gen_random_uuid(),5,6);
 assert r @> '{"job_points":0,"job_earned":110,"job_level":2,"cost":100}';
 assert r->'abilities'='[5,6]'::jsonb;
 r:=public.depart(gen_random_uuid(),6,'grassland');
 raise notice 'OK: victory at EXP cap, job Lv.2 with both abilities and 0 PT left';
end $$;
reset role;
do $$begin
 assert (select (boost).strong_blow and (boost).parry=5 and (boost).cost=110
         from game.run where user_id=game.uid() and not closed);
 assert (select sum(job_pt)=3 from game.reward where user_id=game.uid());
end $$;
rollback to training_and_specials;
release savepoint training_and_specials;

-- Simulate a server-owned history predating the price change, with 101 wins.
-- Keep the old receipt, charge the new price on the other ability and never
-- allow a caller to supply the historical price or the remaining balance.
savepoint old_ability_prices;
insert into game.account(user_id) values ('00000000-0000-0000-0000-000000000004');
insert into game.training(user_id,job,earned) values ('00000000-0000-0000-0000-000000000004',0,101);
select set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000004',true);
select set_config('test.old_ability_op',gen_random_uuid()::text,true);
update game.ability set cost=1 where id=5;
set local role authenticated;
do $$declare r jsonb;
begin
 r:=public.learn(current_setting('test.old_ability_op')::uuid,0,5);
 assert r @> '{"cost":1,"job_earned":101,"job_points":100,"abilities":[5]}';
 begin update game.training set spent=0; raise exception 'client could change prior ability cost';
 exception when insufficient_privilege then null; end;
end $$;
reset role;
update game.ability set cost=10 where id=5;
set local role authenticated;
do $$declare r jsonb; op uuid:=gen_random_uuid();
begin
 r:=public.learn(op,1,6);
 assert r @> '{"cost":100,"job_earned":101,"job_points":0,"job_level":2,"abilities":[5,6]}';
 assert r=public.learn(op,1,6);
 assert (public.learn(current_setting('test.old_ability_op')::uuid,0,5)->>'cost')='1';
end $$;
reset role;
do $$begin
 assert (select spent=101 and learned=array[5,6] from game.training where user_id=game.uid() and job=0);
 raise notice 'OK: earlier Strong Blow receipt retained, Parry charged at the new price only once';
end $$;
rollback to old_ability_prices;
release savepoint old_ability_prices;

-- Receipts survive catalog changes. Only the authenticated owner's row can be sold.
savepoint sales_and_routes;
insert into game.account(user_id,gold) values ('00000000-0000-0000-0000-000000000005',300),
 ('00000000-0000-0000-0000-000000000006',300);
insert into game.owned select user_id,'sword',50 from game.account
 where user_id in ('00000000-0000-0000-0000-000000000005','00000000-0000-0000-0000-000000000006');
update game.catalog set cost=75 where item='knife';
set local role authenticated;
do $$declare r jsonb;
begin
 perform set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000005',true);
 begin perform public.sell(gen_random_uuid(),0,'sword'); raise exception 'sold last weapon';
 exception when others then if sqlerrm<>'equipped' then raise; end if; end;
 r:=public.buy(gen_random_uuid(),0,'storefront','knife');
 assert r->>'gold'='225';
 r:=public.equip(gen_random_uuid(),1,'weapon','sword');
 perform set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000006',true);
 begin perform public.sell(gen_random_uuid(),0,'knife'); raise exception 'another owner';
 exception when others then if sqlerrm<>'not owned' then raise; end if; end;
end $$;
reset role;
update game.catalog set cost=999 where item='knife';
create or replace function game.issue_seeds() returns int[]
language sql volatile set search_path='' as $$ select array_fill(2,array[10]) $$;
set local role authenticated;
do $$declare r jsonb; op uuid:=gen_random_uuid(); id uuid; place text; rev bigint:=14;
begin
 perform set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000005',true);
 r:=public.sell(op,2,'knife');
 assert r->>'sold'='knife' and r->>'gold'='262' and r->>'proceeds'='37' and r->>'equipped'='sword';
 assert r=public.sell(op,2,'knife');
 begin perform public.sell(op,2,'sword'); raise exception 'changed receipt';
 exception when others then if sqlerrm<>'operation conflict' then raise; end if; end;
 begin perform public.sell(gen_random_uuid(),2,'knife'); raise exception 'old sale';
 exception when others then if sqlerrm<>'stale revision' then raise; end if; end;
 begin perform public.sell(gen_random_uuid(),3,'knife'); raise exception 'double sale';
 exception when others then if sqlerrm<>'not owned' then raise; end if; end;
 r:=public.buy(gen_random_uuid(),3,'storefront','leather');
 r:=public.travel(gen_random_uuid(),4,'Galdobel');
 r:=public.travel(gen_random_uuid(),5,'Safra');
 r:=public.buy(gen_random_uuid(),6,'storefront','ruby');
 r:=public.equip(gen_random_uuid(),7,'armor','leather');
 r:=public.equip(gen_random_uuid(),8,'accessory','ruby');
 -- Equipped items are refused until they are taken off.
 begin perform public.sell(gen_random_uuid(),9,'leather'); raise exception 'sold equipped armor';
 exception when others then if sqlerrm<>'equipped' then raise; end if; end;
 begin perform public.sell(gen_random_uuid(),9,'ruby'); raise exception 'sold equipped accessory';
 exception when others then if sqlerrm<>'equipped' then raise; end if; end;
 r:=public.equip(gen_random_uuid(),9,'armor',null);
 r:=public.sell(gen_random_uuid(),10,'leather');
 assert r->>'armor' is null and r->>'accessory'='ruby' and r->>'gold'='147';
 r:=public.equip(gen_random_uuid(),11,'accessory',null);
 r:=public.sell(gen_random_uuid(),12,'ruby');
 assert r->>'accessory' is null and r->>'gold'='197';
 r:=public.buy(gen_random_uuid(),13,'storefront','leather');
 assert r->>'gold'='167';
 foreach place in array array['Galdobel','Rievel','Solvane','Lusena','Miolca','Haarlen','Nemris','Safra'] loop
   r:=public.travel(gen_random_uuid(),rev,place);
   r:=public.depart(gen_random_uuid(),rev+1,'grassland');
   assert r->>'area'='grassland' and r->>'town'=place;
   id:=(r->>'run_id')::uuid;
   begin perform public.sell(gen_random_uuid(),rev+2,'leather'); raise exception 'sold during battle';
   exception when others then if sqlerrm<>'active run' then raise; end if; end;
   r:=public.settle(gen_random_uuid(),rev+2,id,array['F']);
   assert r->>'town'=place and r->>'gold'='167' and r->>'job_earned'='0';
   rev:=rev+3;
 end loop;
 r:=public.sell(gen_random_uuid(),rev,'leather');
 assert r->>'gold'='182' and r->>'town'='Safra';
 raise notice 'OK: all towns share grassland, return to origin, equipment sales, exact receipt and retry checks';
end $$;
reset role;

-- Exercise the same cross-town purchases as the Unity shop and inventory checks.
update game.account set gold=18000000 where user_id='00000000-0000-0000-0000-000000000006';
set local role authenticated;
do $$declare r jsonb; offer record; rev bigint:=0; wallet int:=18000000; via text;
begin
 perform set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000006',true);
 for offer in select * from (values
   ('Lusena','glacier_plate','armor',14960000),
   ('Lusena','glacial_band','accessory',4320000),
   ('Solvane','solar_mail','armor',400000),
   ('Solvane','sun_dial','accessory',1200000),
   ('Safra','dune_hide','armor',250000),
   ('Safra','salamander_band','accessory',4320000),
   ('Galdobel','basalt_plate','armor',2480000),
   ('Nemris','lunar_sickle','weapon',650000),
   ('Miolca','hunter_pin','accessory',2800),
   ('Haarlen','sungrain_knife','weapon',36000)
 ) as expected(town,item,slot,price) loop
   -- The hunter pin is common. The sungrain knife is sold here in the starting town.
   if offer.town<>'Haarlen' and offer.item<>'hunter_pin' then
     begin perform public.buy(gen_random_uuid(),rev,'storefront',offer.item); raise exception 'remote purchase accepted';
     exception when others then if sqlerrm<>'not sold' then raise; end if; end;
   end if;
   via:=case offer.town when 'Safra' then 'Galdobel' when 'Lusena' then 'Miolca' end;
   if via is not null then
     r:=public.travel(gen_random_uuid(),rev,via); rev:=rev+1;
   end if;
   if offer.town<>'Haarlen' then
     r:=public.travel(gen_random_uuid(),rev,offer.town); rev:=rev+1;
   end if;
   r:=public.buy(gen_random_uuid(),rev,'storefront',offer.item); rev:=rev+1;
   wallet:=wallet-offer.price;
   assert (r->>'gold')::int=wallet and r->>'purchased'=offer.item and (r->>'treasury_added')::int=offer.price;
   r:=public.equip(gen_random_uuid(),rev,offer.slot,offer.item); rev:=rev+1;
   if via is not null then
     r:=public.travel(gen_random_uuid(),rev,via); rev:=rev+1;
   end if;
   if offer.town<>'Haarlen' then
     r:=public.travel(gen_random_uuid(),rev,'Haarlen'); rev:=rev+1;
   end if;
   assert r->>(case when offer.slot='weapon' then 'equipped' else offer.slot end)=offer.item;
   begin perform public.sell(gen_random_uuid(),rev,offer.item); raise exception 'sold equipped item';
   exception when others then if sqlerrm<>'equipped' then raise; end if; end;
   r:=public.equip(gen_random_uuid(),rev,offer.slot,case when offer.slot='weapon' then 'sword' end); rev:=rev+1;
   r:=public.sell(gen_random_uuid(),rev,offer.item);
   wallet:=wallet+offer.price/2;
   assert (r->>'gold')::int=wallet and (r->>'proceeds')::int=offer.price/2;
   if offer.slot='weapon' then
     assert r->>'equipped'='sword';
   else
     assert r->>offer.slot is null;
   end if;
   rev:=rev+1;
 end loop;
 assert wallet=3690600;
 raise notice 'OK: local and common items in all three slots, travel, refused equipped sales and paid prices';
end $$;
reset role;
rollback to sales_and_routes;
release savepoint sales_and_routes;
