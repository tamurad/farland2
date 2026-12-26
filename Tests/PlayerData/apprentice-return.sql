-- Returning to job 0 is a transfer, not a new registration.
savepoint apprentice_return;
set local request.jwt.claim.sub='00000000-0000-0000-0000-00000000bc19';
set local role authenticated;
select public.register(gen_random_uuid(),0,'ノエル',1,1,2,true) is not null;
reset role;
update game.account set experience=4900,pending_lessons=0,guide_version=5 where user_id=game.uid();
insert into game.training(user_id,job,earned) values(game.uid(),0,99),(game.uid(),1,300);
set local role authenticated;
do $$
begin
 begin perform public.change_job(gen_random_uuid(),1,0); raise exception 'no apprentice rank check';
 exception when others then if sqlerrm<>'job locked' then raise; end if; end;
end $$;
reset role;
update game.training set earned=500 where user_id=game.uid() and job=0;
set local role authenticated;
do $$
begin
 perform public.learn(gen_random_uuid(),1,5);
 perform public.learn(gen_random_uuid(),2,7);
 perform public.learn(gen_random_uuid(),3,6);
 perform public.change_job(gen_random_uuid(),4,1);
 perform public.learn(gen_random_uuid(),5,15);
 perform public.equip_sub(gen_random_uuid(),6,7);
 assert public.load() @> '{"job":1,"sub_ability":7,"xp":0}';
 begin perform public.change_job(gen_random_uuid(),7,0); raise exception 'no character level check';
 exception when others then if sqlerrm<>'job locked' then raise; end if; end;
end $$;
reset role;
update game.account set experience=4900 where user_id=game.uid();
create temp table apprentice_fixture(data jsonb);
grant insert on apprentice_fixture to authenticated;
set local role authenticated;
do $$
declare before_ jsonb:=public.load(); r jsonb; back_ jsonb; op uuid:=gen_random_uuid(); j int;
begin
 foreach j in array array[-1,5,null] loop
   begin perform public.change_job(gen_random_uuid(),7,j); raise exception 'invalid job accepted';
   exception when others then if sqlerrm<>'unknown job' then raise; end if; end;
 end loop;
 r:=public.change_job(op,7,0);
 assert r=public.change_job(op,7,0);
 assert r @> '{"job":0,"previous_job":1,"job_level":3,"job_name":"見習い戦士","level":1,
                "xp":0,"sub_ability":0,"job_points":340,"job_bonus":{"hp":336,"attack":103}}',r;
 back_:=public.load();
 assert back_->'origin'=r->'origin' and back_->'hp'=r->'origin'->'hp' and back_->'mp'=r->'origin'->'mp';
 assert back_->'training'=before_->'training' and back_->'gold'=before_->'gold'
    and back_->'owned'=before_->'owned' and back_->'sub_ability'='0'::jsonb;
 insert into apprentice_fixture values(jsonb_build_object('before',before_::text,'changed',r::text,'after',back_::text));
 perform public.equip_sub(gen_random_uuid(),8,15);
end $$;
reset role;
\if :{?fixtures}
\pset format unaligned
\pset tuples_only on
\o Logs/apprentice-return.json
select data from apprentice_fixture;
\o
\pset tuples_only off
\pset format aligned
\endif

-- The apprentice keeps other equipped passives, can train as an apprentice,
-- earn PT, and leave and return again. The job's boosted origin powers combat.
update game.account set experience=4900 where user_id=game.uid();
set local role authenticated;
do $$declare r jsonb;
begin
 r:=public.change_job(gen_random_uuid(),9,0);
 assert r @> '{"sub_ability":15,"job":0,"job_level":3}';
 perform public.learn(gen_random_uuid(),10,2007);
end $$;
reset role;
create or replace function game.luck() returns float8 language sql volatile set search_path='' as $$select .8::float8$$;
create or replace function game.issue_seeds() returns int[] language sql volatile set search_path='' as $$select array_fill(2,array[10])$$;
create or replace function game.hero_opens(seed int,bonus int) returns boolean language sql immutable set search_path='' as $$select true$$;
update game.gear set power=5000,hit=1000 where item='sword';
set local role authenticated;
do $$declare d jsonb; paid jsonb;
begin
 d:=public.depart(gen_random_uuid(),11);
 begin perform public.change_job(gen_random_uuid(),12,0); raise exception 'job changed during a sortie';
 exception when others then if sqlerrm<>'active run' then raise; end if; end;
 paid:=public.settle(gen_random_uuid(),12,(d->>'run_id')::uuid,array['N']);
 assert paid @> '{"xp":12,"job":0,"job_level":3,"job_earned":501,"job_points":241,"sub_ability":15}',paid;
end $$;
reset role;
do $$declare s game.run;
begin
 select * into strict s from game.run where user_id=game.uid();
 assert s.job=0 and (s.origin).hp>=436 and (s.boost).exp_percent=15
   and (s.boost).counter_rate=15 and (s.boost).moves='N';
end $$;
update game.account set experience=4900 where user_id=game.uid();
set local role authenticated;
do $$declare r jsonb;
begin
 r:=public.change_job(gen_random_uuid(),13,1);
 assert r @> '{"job":1,"job_level":2,"job_points":0,"sub_ability":0}';
 perform public.equip_sub(gen_random_uuid(),14,6);
end $$;
reset role;
update game.account set experience=4900 where user_id=game.uid();
set local role authenticated;
do $$declare r jsonb;
begin
 r:=public.change_job(gen_random_uuid(),15,0);
 assert r @> '{"job":0,"job_earned":501,"sub_ability":6,"job_points":241}';
end $$;
reset role;

-- An approved character restart still clears the sub and the rolled origin.
do $$declare op uuid:=gen_random_uuid(); r jsonb;
begin
 insert into game.restart_grant values(game.uid(),16,op,clock_timestamp()+interval '1 minute');
 r:=public.register(op,16,'新人',1,1,2,true);
 assert r @> '{"job":0,"job_level":1,"sub_ability":0,"job_points":0,"hp":90,"mp":50}';
 assert r->'origin'=to_jsonb(game.initial_stats());
 raise notice 'OK: apprentice return, duplicate sub removal, retraining, EXP, combat, second transfer and restart';
end $$;
rollback to apprentice_return;
