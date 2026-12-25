-- Double Blow is decided by the combat seed, never by another command.
savepoint double_blow;
do $$declare
 w game.gear; f game.opponent; trained game.passives:=game.bonuses(0,array[5]);
begin
 select * into strict w from game.gear where item='sword';
 select * into strict f from game.opponent where species=0;
 assert (select branch_name='二連強打' and branch_percent=20 from game.skill where move='N');
 assert not exists(select 1 from game.skill where move<>'N' and branch_percent<>0);
 -- Rolls 19 and 20 straddle the 20% boundary. V15 only deals 34 for the same seed.
 assert game.replay('N',0,0,w,null,null,f,117,null,null,trained,game.initial_stats(),true)
   ='unfinished:74:38:77:0:0:30:0:0:0:0';
 assert game.replay('N',0,0,w,null,null,f,117,null,null,trained,game.initial_stats(),true,100,0)
   ='unfinished:74:38:111:0:0:30:0:0:0:0';
 assert game.replay('N',0,0,w,null,null,f,276,null,null,trained)='unfinished:69:38:115:0:0:30';
 -- No second chance on a miss. A living target can be weakened just once.
 assert game.replay('N',0,0,w,null,null,f,33,null,null,trained)='unfinished:90:38:145:0:0:30';
 assert game.replay('N',0,0,w,null,null,f,25,null,null,trained)='unfinished:80:38:87:0:2:30';
 assert game.replay('N',0,0,w,null,null,f,117)='illegal';
 assert game.replay('N',0,0,w,null,null,f,117,null,11,trained)='illegal';
 assert game.replay('NN',0,0,w,null,null,f,117,null,null,trained)='illegal';
 assert game.replay('X',0,0,w,null,null,f,117,null,null,trained)='illegal';
 f.hp:=1;
 assert game.replay('N',0,0,w,null,null,f,117,null,12,trained)='win:90:0:0:0:0:30';
end $$;

-- An in-flight run retains its rate even if the master changes before settlement.
select set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000db1',true);
create or replace function game.issue_seeds() returns int[]
language sql volatile set search_path='' as $$ select array_fill(117,array[10]) $$;
set local role authenticated;
select public.register(gen_random_uuid(),0,'フィオナ',1,1,1,true) is not null;
reset role;
insert into game.training(user_id,job,earned,spent,learned) values (game.uid(),0,10,10,array[5]);
set local role authenticated;
do $$declare r jsonb;
begin
 r:=public.set_guide(gen_random_uuid(),1,4194304,6,null,null,false);
 assert public.load() @> '{"pending_lessons":4194304,"guide_version":6}';
 r:=public.depart(gen_random_uuid(),2,'grassland');
 perform set_config('test.double_run',r->>'run_id',true);
end $$;
reset role;
do $$begin
 assert (select ruleset=16 and double_blow_percent=20 from game.run where id=current_setting('test.double_run')::uuid);
end $$;
update game.skill set branch_percent=1 where move='N';
set local role authenticated;
do $$declare r jsonb; slot uuid:=current_setting('test.double_run')::uuid; op uuid:=gen_random_uuid();
begin
 r:=public.settle(op,3,slot,array['N']);
 assert r @> '{"hp":90,"mp":38,"xp":10,"reward":16,"job_gain":1}';
 assert r=public.settle(op,3,slot,array['N']);
 perform public.set_guide(gen_random_uuid(),4,0,6,null,null,false);
 assert public.load() @> '{"pending_lessons":0,"guide_version":6}';
 raise notice 'OK: double blow odds, replay, MP, mastery, frozen rate, one reward, guide progress';
end $$;
reset role;
rollback to double_blow;
release savepoint double_blow;
