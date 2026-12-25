-- Local transaction fixtures only. Quest rewards and unlocks are settled together.
savepoint mine;
do $$begin
 assert (select count(*)=10 and min(xp)=30 and max(xp)=45 and sum(xp)=373
    and min(gold)=435 and max(gold)=890 and sum(gold)=6735
    and min(hp)>122 and min(attack)>28 from game.opponent where species between 13 and 22);
 assert game.draw('mine',0) is null and game.draw('mine',2125085001) is null;
 assert (select min(n)=940 and max(n)=940 and count(*)=10 from (
   select game.draw('mine',((2*(i/100)+1)::bigint*21250850/200*100+i%100+1)::int) kind,count(*) n
    from generate_series(0,9999) i group by kind) s where kind between 13 and 22);
 assert (select count(*) filter(where kind=11)=400 and count(*) filter(where kind=12)=200
    from (select game.draw('mine',i) kind from generate_series(1,10000) i) s);
 assert (game.encounter('mine',95)).gold=25000 and (game.encounter('mine',2125084998)).gold=50000;
 assert (game.encounter('mine',2125085000)).gold=3368 and (game.encounter('mine',100)).xp=1000;
 assert (select gold=3000 and reward_item is null and target=23 from game.hunt where id='blackhorn');
end $$;

-- The draw follows the table: raising a rate takes tickets from the ordinary monsters.
savepoint special_rates;
update game.special_rate set tickets=10 where area='mine' and species=11;
do $$begin
 assert (select count(*) filter(where kind=11)=1000 and count(*) filter(where kind=12)=200
    from (select game.draw('mine',i) kind from generate_series(1,10000) i) s);
 assert (select count(*) filter(where kind=11)=400 from (select game.draw('grassland',i) kind from generate_series(1,10000) i) s);
 assert (select max(t)<100 from (select sum(tickets) t from game.special_rate group by area) s);
end $$;
rollback to savepoint special_rates;

select set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000023',true);
insert into game.account(user_id,gold) values(game.uid(),300);
insert into game.owned values(game.uid(),'sword',50);
-- The harness fixes the seed of each test, never an API input.
create or replace function game.issue_seeds() returns int[]
language sql volatile set search_path = '' as $$ select array_fill(2,array[10]) $$;
set local role authenticated;
do $$declare r jsonb; op uuid:=gen_random_uuid(); slot uuid;
begin
 begin perform public.depart(gen_random_uuid(),0,'mine'); raise exception 'early unlock';
 exception when others then if sqlerrm<>'field locked' then raise; end if; end;
 begin perform public.depart(gen_random_uuid(),0,'mine','blackhorn'); raise exception 'boss before acceptance';
 exception when others then if sqlerrm<>'hunt not active' then raise; end if; end;
 begin perform public.accept_hunt(gen_random_uuid(),0,'missing'); raise exception 'unknown hunt accepted';
 exception when others then if sqlerrm<>'unknown hunt' then raise; end if; end;
 r:=public.accept_hunt(op,0,'blackhorn');
 assert r=public.accept_hunt(op,0,'blackhorn') and r#>>'{hunts,blackhorn}'='accepted' and r->>'gold'='300';
 begin perform public.accept_hunt(gen_random_uuid(),1,'blackhorn'); raise exception 'duplicate acceptance';
 exception when others then if sqlerrm<>'hunt already accepted' then raise; end if; end;
 begin perform public.depart(gen_random_uuid(),1,'grassland','blackhorn'); raise exception 'wrong route';
 exception when others then if sqlerrm<>'hunt not active' then raise; end if; end;
 begin perform public.depart(gen_random_uuid(),1,'mine'); raise exception 'acceptance opened mine';
 exception when others then if sqlerrm<>'field locked' then raise; end if; end;
 op:=gen_random_uuid();
 r:=public.depart(op,1,'mine','blackhorn'); slot:=(r->>'run_id')::uuid;
 assert r=public.depart(op,1,'mine','blackhorn') and jsonb_array_length(r->'seeds')=1;
 begin perform public.depart(op,1,'mine'); raise exception 'removed hunt';
 exception when others then if sqlerrm<>'operation conflict' then raise; end if; end;
 begin perform public.accept_hunt(gen_random_uuid(),2,'blackhorn'); raise exception 'accepted during hunt';
 exception when others then if sqlerrm<>'active run' then raise; end if; end;
 begin perform public.settle(gen_random_uuid(),2,slot,array['F','F']); raise exception 'second boss';
 exception when others then if sqlerrm<>'bad battle count' then raise; end if; end;
 r:=public.settle(gen_random_uuid(),2,slot,array['F']);
 assert r @> '{"reward":0,"gold":300,"job_gain":0,"hp":90,"xp":0,"hunts":{"blackhorn":"accepted"}}';
 r:=public.travel(gen_random_uuid(),3,'Galdobel');
 assert r#>>'{hunts,blackhorn}'='accepted';
end $$;
reset role;
create or replace function game.issue_seeds() returns int[]
language sql volatile set search_path = '' as $$ select array_fill(7,array[10]) $$;
set local role authenticated;
do $$declare r jsonb;
begin
 r:=public.depart(gen_random_uuid(),4,'mine','blackhorn');
 r:=public.settle(gen_random_uuid(),5,(r->>'run_id')::uuid,array['SSS']);
 assert r @> '{"reward":0,"gold":300,"job_gain":0,"hp":1,"xp":0,"hunts":{"blackhorn":"accepted"}}';
 begin perform public.depart(gen_random_uuid(),6,'mine'); raise exception 'loss opened mine';
 exception when others then if sqlerrm<>'field locked' then raise; end if; end;
end $$;
reset role;

-- State of the light recruit in RecruitCheck immediately before the accepted fight.
update game.account set gold=22176,experience=1238,hp=162,mp=86,personal_element=4,
 player_name='フィオナ',allegiance=1,equipped='petal_sword',armor='iron_breastplate',accessory='wood_ring' where user_id=game.uid();
insert into game.owned values(game.uid(),'petal_sword',520),(game.uid(),'iron_breastplate',7500),(game.uid(),'wood_ring',20);
insert into game.training values(game.uid(),0,12,array[5],10);
create or replace function game.issue_seeds() returns int[]
language sql volatile set search_path = '' as $$ select array_fill(54321,array[10]) $$;
set local role authenticated;
do $$declare r jsonb;
begin
 r:=public.depart(gen_random_uuid(),6,'mine','blackhorn');
 perform set_config('test.hunt_run',r->>'run_id',true);
end $$;
reset role;
-- Mid-run edits must never reprice a contract.
update game.hunt set gold=50000,reward_item='hunter_pin' where id='blackhorn';
set local role authenticated;
do $$declare r jsonb; op uuid:=gen_random_uuid(); slot uuid:=current_setting('test.hunt_run')::uuid;
begin
 begin perform public.settle(gen_random_uuid(),7,slot,array['SS']); raise exception 'incomplete battle';
 exception when others then if sqlerrm<>'invalid combat' then raise; end if; end;
 r:=public.settle(op,7,slot,array['SSNSSSN']);
 assert r @> '{"gold":25176,"reward":3000,"xp":1283,"job_gain":1,"job_earned":13,"hp":139,"mp":44,"reward_item":null,"hunts":{"blackhorn":"cleared"}}';
 assert r=public.settle(op,7,slot,array['SSNSSSN']);
 begin perform public.settle(gen_random_uuid(),8,slot,array['SSNSSSN']); raise exception 'second claim';
 exception when others then if sqlerrm<>'inactive run' then raise; end if; end;
 begin perform public.depart(gen_random_uuid(),8,'mine','blackhorn'); raise exception 'repeated boss';
 exception when others then if sqlerrm<>'hunt not active' then raise; end if; end;
 begin perform public.accept_hunt(gen_random_uuid(),8,'blackhorn'); raise exception 'reaccepted after clear';
 exception when others then if sqlerrm<>'hunt already accepted' then raise; end if; end;
 raise notice 'OK: exact hunt, flight, defeat, single 3000 G reward, accepted and cleared across towns';
end $$;
reset role;
do $$begin
 assert not exists(select 1 from game.owned where user_id=game.uid() and item='hunter_pin');
 assert (select count(*)=3 and sum(amount)=3000 and sum(job_pt)=1 from game.reward where user_id=game.uid());
end $$;
update game.hunt set gold=3000,reward_item=null where id='blackhorn';

-- Restore the same loadout and resources used by MineCheck. Keep the actual clear.
update game.account set town='Haarlen',gold=300,experience=800,hp=138,mp=74,personal_element=3,
 equipped='silver_longsword',armor='scale_vest',accessory='wood_ring' where user_id=game.uid();
update game.training set earned=50 where user_id=game.uid();
insert into game.owned values(game.uid(),'silver_longsword',1200),
 (game.uid(),'scale_vest',150);
create or replace function game.issue_seeds() returns int[]
language sql volatile set search_path = '' as $$ select array[5979825,216619630,428006913,643131586,852276435,1078987017,1282152042,1659178936,1811442223,2096829828] $$;
set local role authenticated;
do $$declare r jsonb; op uuid:=gen_random_uuid(); slot uuid; acts text[]:=array['SSNS','SSN','SSNSS','SSNSS'];
begin
 r:=public.depart(op,8,'mine'); slot:=(r->>'run_id')::uuid;
 assert r->>'area'='mine' and r->>'job_points_per_win'='2' and jsonb_array_length(r->'seeds')=10 and r=public.depart(op,8,'mine');
 op:=gen_random_uuid();
 r:=public.settle(op,9,slot,acts);
 assert r @> '{"gold":2435,"reward":2135,"xp":929,"hp":57,"mp":2,"job_gain":8,"job_earned":58}';
 assert r=public.settle(op,9,slot,acts);
 r:=public.rest(gen_random_uuid(),10);
 assert r @> '{"gold":2417,"paid":18,"hp":144,"mp":77}';
end $$;
reset role;
create or replace function game.issue_seeds() returns int[]
language sql volatile set search_path = '' as $$ select array[852276435,1078987017,1282152042,1659178936,1811442223,2096829828,2,95,100,2] $$;
set local role authenticated;
do $$declare r jsonb; op uuid:=gen_random_uuid(); slot uuid; acts text[]:=array['SSNS','SSN','SSNS'];
begin
 r:=public.depart(gen_random_uuid(),11,'mine'); slot:=(r->>'run_id')::uuid;
 r:=public.settle(op,12,slot,acts);
 assert r @> '{"gold":4397,"reward":1980,"xp":1043,"hp":91,"mp":19,"job_gain":6,"job_earned":64,"level":11}';
 assert r=public.settle(op,12,slot,acts);
 r:=public.rest(gen_random_uuid(),13);
 assert r @> '{"gold":4391,"paid":6,"hp":150,"mp":80}';
end $$;
reset role;
create or replace function game.issue_seeds() returns int[]
language sql volatile set search_path = '' as $$ select array[1659178936,1811442223,2096829828,2,2,2,2,95,100,2] $$;
set local role authenticated;
do $$declare r jsonb; op uuid:=gen_random_uuid(); slot uuid; acts text[]:=array['SSNSS','SSNSS','SSNSS'];
begin
 r:=public.depart(gen_random_uuid(),14,'mine'); slot:=(r->>'run_id')::uuid;
 r:=public.settle(op,15,slot,acts);
 assert r @> '{"gold":7011,"reward":2620,"xp":1173,"hp":63,"mp":20,"job_gain":6,"job_earned":70,"level":12}';
 assert r=public.settle(op,15,slot,acts);
end $$;
reset role;
do $$begin
 assert (select count(*)=10 and sum(amount)=6735 and sum(xp)=373 and sum(job_pt)=20 and min(job_pt)=2
         from game.reward l join game.run r on r.id=l.run_id where r.user_id=game.uid() and r.hunt_id is null);
 raise notice 'OK: ten mine species, 6735 G, 373 EXP, 20 job points, inn and idempotent settlement';
end $$;

-- A two-point win must cross a level boundary correctly and never reprice a
-- learned ability. The snapshot survives a subsequent change of field rules.
update game.training set earned=99 where user_id=game.uid();
update game.account set hp=156,mp=83 where user_id=game.uid();
-- Discard any unused rolls before injecting a new deterministic seed batch.
update game.journey set pending=null where user_id=game.uid();
create or replace function game.issue_seeds() returns int[]
language sql volatile set search_path = '' as $$ select array[95,100,2,2,2,2,2,2,2,2] $$;
set local role authenticated;
do $$declare r jsonb;
begin
 r:=public.depart(gen_random_uuid(),16,'mine');
 perform set_config('test.rare_mine_run',r->>'run_id',true);
end $$;
reset role;
update game.destination set job_points=7 where area='mine';
set local role authenticated;
do $$declare r jsonb; slot uuid:=current_setting('test.rare_mine_run')::uuid; op uuid:=gen_random_uuid();
begin
 r:=public.settle(op,17,slot,array['SSSS','SSS','F']);
 assert r @> '{"reward":28368,"job_gain":4,"job_earned":103,"job_level":2,"job_points":93,"xp":2273}';
 assert r=public.settle(op,17,slot,array['SSSS','SSS','F']);
end $$;
reset role;
do $$begin
 assert (select array_agg(job_pt order by seq)=array[2,2,0] from game.reward
   where run_id=current_setting('test.rare_mine_run')::uuid);
end $$;
update game.destination set job_points=2 where area='mine';
-- Same monster on two independently accepted quests. Neither is a world unlock.
insert into game.hunt(id,area,target,gold,reward_item,title) values ('farm','grassland',1,0,'hunter_pin','畑の見回り'),('well','grassland',1,700,'hunter_pin','井戸の見回り');
select set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000024',true);
insert into game.account(user_id,gold) values(game.uid(),300);
insert into game.owned values(game.uid(),'sword',50);
create or replace function game.issue_seeds() returns int[]
language sql volatile set search_path = '' as $$ select array_fill(2,array[10]) $$;
set local role authenticated;
do $$declare r jsonb; op uuid:=gen_random_uuid(); slot uuid;
begin
 r:=public.accept_hunt(gen_random_uuid(),0,'well');
 r:=public.accept_hunt(gen_random_uuid(),1,'farm');
 assert r->'hunts'='{"well":"accepted","farm":"accepted"}';
 r:=public.depart(gen_random_uuid(),2,'grassland');
 r:=public.settle(gen_random_uuid(),3,(r->>'run_id')::uuid,array['SS']);
 assert r->>'gold'='316' and r->'hunts'='{"well":"accepted","farm":"accepted"}';
 r:=public.depart(gen_random_uuid(),4,'grassland','farm');
 slot:=(r->>'run_id')::uuid;
 r:=public.settle(op,5,slot,array['SS']);
 assert r @> '{"gold":316,"xp":20,"reward_item":"hunter_pin","hunts":{"well":"accepted","farm":"cleared"}}';
 assert r=public.settle(op,5,slot,array['SS']);
 r:=public.equip(gen_random_uuid(),6,'accessory','hunter_pin');
 assert r->>'accessory'='hunter_pin';
 r:=public.depart(gen_random_uuid(),7,'grassland','well');
 r:=public.settle(gen_random_uuid(),8,(r->>'run_id')::uuid,array['SS']);
 assert r @> '{"gold":1016,"xp":30,"hunts":{"well":"cleared","farm":"cleared"}}';
 begin perform public.sell(gen_random_uuid(),9,'hunter_pin'); raise exception 'sold equipped reward';
 exception when others then if sqlerrm<>'equipped' then raise; end if; end;
 r:=public.equip(gen_random_uuid(),9,'accessory',null);
 r:=public.sell(gen_random_uuid(),10,'hunter_pin');
 assert r->>'proceeds'='1400' and r->>'gold'='2416';
 begin perform public.depart(gen_random_uuid(),11,'mine'); raise exception 'other actor cleared this quest';
 exception when others then if sqlerrm<>'field locked' then raise; end if; end;
 raise notice 'OK: multiple hunt IDs, item-only and combined awards, retained receipt, scoped unlock';
end $$;
reset role;
insert into game.restart_grant values(game.uid(),11,gen_random_uuid(),clock_timestamp()+interval '1 minute');
select set_config('test.restart_op',op::text,true) from game.restart_grant where user_id=game.uid();
set local role authenticated;
do $$declare r jsonb;
begin
 r:=public.register(current_setting('test.restart_op')::uuid,11,'フィオナ',1,4,2,true);
 assert r->'hunts'='{}' and r->>'gold'='50' and r->>'xp'='0';
end $$;
reset role;
rollback to mine;
release savepoint mine;
