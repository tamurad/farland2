-- Job rank, active effects, portable ranks, replay snapshots and settlement.
savepoint job_mastery;
do $$
declare
 j int; r game.job_rank; b game.passives; native_ game.ability; old_ game.passives;
begin
 assert (select count(*)=96 and count(*) filter(where is_main)=25 from game.ability);
 assert (select count(*)=40 from game.skill_rank);
 assert not exists(
   select from game.ability a join game.ability lower on lower.id=a.previous_id
   where (a.job,a.level-1,a.stat,a.move,a.is_main) is distinct from
         (lower.job,lower.level,lower.stat,lower.move,lower.is_main)
 );
 assert not exists(select from game.ability a left join game.skill_rank s using(move,level)
     where a.move is not null and a.level>1 and a.name is distinct from s.name);
 assert not has_table_privilege('authenticated','game.skill_rank','select');
 assert not has_function_privilege('anon','public.equip_sub(uuid,bigint,integer)','execute');
 assert not has_function_privilege('authenticated','game.bonuses(int,int[],int[],int,int)','execute');
 assert not has_column_privilege('authenticated','game.account','sub_ability','update');
 select (p.boost).* into strict old_ from old_loadout p;
 assert old_.parry=5 and old_.upgrades is null and game.battle_exp(100,old_.exp_percent)=100;
 for j in 0..4 loop
  for r in select * from game.job_rank order by level loop
   select * into strict native_ from game.ability where job=j and level=r.level and is_main;
   b:=game.bonuses(j,'{}','{}',r.required_points,null);
   assert b.cost=0 and b.moves='' and b.parry=0 and b.dodge=0 and b.prayer=0;
   assert (case j when 0 then b.exp_percent when 1 then b.counter_rate when 2 then b.first_rate
           when 3 then b.discount else b.regen end)=native_.bonus;
   if j=0 then assert game.battle_exp(100,b.exp_percent)=100+r.level*5; end if;
  end loop;
 end loop;
 -- A learned passive alone cannot affect combat. Focusing one line costs
 -- every tier, with only one active command and one highest power.
 b:=game.bonuses(2,array[25,26,2025,2026,29,2029,3029,4029,5029],array[5,6,7],15000,null);
 assert b.first_rate=50 and b.parry=0 and b.dodge=0 and b.exp_percent=0 and b.moves='NT';
 assert b.upgrades->'T' @> '{"poison":75,"power":170,"mana":39}' and b.cost=3700;
 assert (game.bonuses(2,'{}','{}',500,3026)).dodge=18;
 assert (game.bonuses(4,'{}','{}',0,5015)).counter_power=120;
 assert (game.bonuses(3,'{}','{}',15000,35)).discount=40;
 assert game.battle_exp(10,5)=11 and game.battle_exp(0,25)=0;
end $$;

set local request.jwt.claim.sub='00000000-0000-0000-0000-00000000bc17';
set local role authenticated;
select public.register(gen_random_uuid(),0,'習練',1,1,2,true) is not null;
reset role;
update game.account set experience=4900 where user_id=game.uid();
insert into game.training(user_id,job,earned) values (game.uid(),0,500),(game.uid(),1,14999);
set local role authenticated;
do $$
declare r jsonb; op uuid:=gen_random_uuid();
begin
 assert public.load() @> '{"sub_ability":0,"job_level":3}';
 begin perform public.learn(gen_random_uuid(),1,2007); raise exception 'skipped XP purchase';
 exception when others then if sqlerrm<>'previous ability required' then raise; end if; end;
 r:=public.learn(op,1,7);
 assert r=public.learn(op,1,7) and r @> '{"cost":50,"job_level":3,"job_points":450,"sub_ability":0}';
 begin perform public.equip_sub(gen_random_uuid(),2,7); raise exception 'stacked main';
 exception when others then if sqlerrm<>'invalid sub ability' then raise; end if; end;
 perform public.learn(gen_random_uuid(),2,2007);
 perform public.learn(gen_random_uuid(),3,5);
 perform public.learn(gen_random_uuid(),4,6);
 assert public.load() @> '{"sub_ability":6}';
 perform public.change_job(gen_random_uuid(),5,1);
 assert public.load() @> '{"job_level":4,"sub_ability":6}';
 begin perform public.learn(gen_random_uuid(),6,5019); raise exception 'skipped job level';
 exception when others then if sqlerrm<>'job level required' then raise; end if; end;
 begin perform public.learn(gen_random_uuid(),6,2019); raise exception 'skipped base';
 exception when others then if sqlerrm<>'previous ability required' then raise; end if; end;
 begin perform public.learn(gen_random_uuid(),6,2027); raise exception 'foreign ability';
 exception when others then if sqlerrm<>'invalid ability' then raise; end if; end;
 perform public.learn(gen_random_uuid(),6,19);
 perform public.learn(gen_random_uuid(),7,2019);
 begin perform public.learn(gen_random_uuid(),8,2019); raise exception 'duplicate';
 exception when others then if sqlerrm<>'already learned' then raise; end if; end;
 begin perform public.equip_sub(gen_random_uuid(),8,2019); raise exception 'equipped a skill';
 exception when others then if sqlerrm<>'invalid sub ability' then raise; end if; end;
 begin perform public.equip_sub(gen_random_uuid(),8,3007); raise exception 'automatic main brought to other job';
 exception when others then if sqlerrm<>'invalid sub ability' then raise; end if; end;
 op:=gen_random_uuid();
 r:=public.equip_sub(op,8,2007);
 assert r=public.equip_sub(op,8,2007) and public.load() @> '{"sub_ability":2007,"job_level":4,"revision":9}';
 assert r @> '{"job_points":14699,"job_earned":14999}';
 r:=public.equip_sub(gen_random_uuid(),9,0);
 assert r @> '{"sub_ability":0}';
 perform public.learn(gen_random_uuid(),10,15);
 perform public.equip_sub(gen_random_uuid(),11,2007);
end $$;
reset role;
-- Replay a real purchase and a sub switch in the client without any live accounts.
\if :{?fixtures}
savepoint mastery_fixture;
update game.account set pending_lessons=0,guide_version=5,experience=4900 where user_id=game.uid();
create temp table mastery_fixture(data jsonb);
grant insert on mastery_fixture to authenticated;
set local role authenticated;
do $$declare before_ jsonb:=public.load(); bought jsonb; middle_ jsonb; equipped jsonb; after_ jsonb; renewed jsonb;
begin
 bought:=public.learn(gen_random_uuid(),12,3019);
 middle_:=public.load();
 equipped:=public.equip_sub(gen_random_uuid(),13,6);
 after_:=public.load();
 renewed:=public.change_job(gen_random_uuid(),14,1);
 assert renewed @> '{"job_level":4,"job_bonus":{"hp":365},"xp":0,"sub_ability":6}';
 insert into mastery_fixture values(jsonb_build_object('before',before_::text,'bought',bought::text,
    'middle',middle_::text,'equipped',equipped::text,'after',after_::text,
    'renewed',renewed::text,'trained',public.load()::text));
end $$;
reset role;
\pset format unaligned
\pset tuples_only on
\o Logs/mastery.json
select data from mastery_fixture;
\o
\pset tuples_only off
\pset format aligned
rollback to mastery_fixture;
\endif

-- Prove the same checks via authenticated roles, including mid-run changes.
create or replace function game.luck() returns float8 language sql volatile set search_path='' as $$select .8::float8$$;
create or replace function game.issue_seeds() returns int[] language sql volatile set search_path='' as $$select array_fill(2,array[10])$$;
create or replace function game.hero_opens(seed int,bonus int) returns boolean language sql immutable set search_path='' as $$select true$$;
update game.gear set power=5000,hit=1000 where item='sword';
set local role authenticated;
do $$declare d jsonb; paid jsonb; op uuid:=gen_random_uuid();
begin
 d:=public.depart(gen_random_uuid(),12);
 begin perform public.equip_sub(gen_random_uuid(),13,6); raise exception 'sub changed during run';
 exception when others then if sqlerrm<>'active run' then raise; end if; end;
 begin perform public.learn(gen_random_uuid(),13,3019); raise exception 'upgraded during run';
 exception when others then if sqlerrm<>'active run' then raise; end if; end;
 paid:=public.settle(op,13,(d->>'run_id')::uuid,array['P','S']);
 assert paid=public.settle(op,13,(d->>'run_id')::uuid,array['P','S']);
 assert paid @> '{"job_level":5,"job_gain":2,"xp":22,"sub_ability":2007}',paid;
end $$;
reset role;
do $$declare b game.passives;
begin
 select (boost).* into strict b from game.run where user_id=game.uid();
 assert b.counter_rate=35 and b.upgrades->'P' @> '{"power":165}' and b.exp_percent=10;
 assert b.promotions->0 @> '{"points":1,"effect":{"counter_rate":50,"counter_power":120}}';
end $$;
update game.account set experience=4900 where user_id=game.uid();
set local role authenticated;
select public.change_job(gen_random_uuid(),14,2) is not null;
select public.equip_sub(gen_random_uuid(),15,15) is not null;
reset role;
update game.account set experience=4900 where user_id=game.uid();
insert into game.training(user_id,job,earned) values(game.uid(),2,799);
set local role authenticated;
do $$declare paid jsonb;
begin
 perform public.learn(gen_random_uuid(),16,26);
 assert public.load()->>'sub_ability'='15';
 begin perform public.learn(gen_random_uuid(),17,2026); raise exception 'overspent';
 exception when others then if sqlerrm<>'insufficient job points' then raise; end if; end;
 paid:=public.change_job(gen_random_uuid(),17,1);
 assert paid @> '{"job_level":5,"sub_ability":0,"job_points":14401}',paid;
end $$;
reset role;

-- The original job cannot be reselected. Purchasing the XP line later consumes
-- only the remaining apprentice points, never the active profession's balance.
set local role authenticated;
do $$begin
 begin perform public.learn(gen_random_uuid(),18,3007); raise exception 'spent current job on XP';
 exception when others then if sqlerrm<>'insufficient job points' then raise; end if; end;
 begin perform public.learn(gen_random_uuid(),18,6); raise exception 'other apprentice purchases';
 exception when others then if sqlerrm<>'invalid ability' then raise; end if; end;
end $$;
reset role;
update game.training set earned=600 where user_id=game.uid() and job=0;
set local role authenticated;
do $$declare r jsonb;
begin
 perform public.equip_sub(gen_random_uuid(),18,2007);
 r:=public.learn(gen_random_uuid(),19,3007);
 assert r @> '{"job_points":14401,"job_earned":15001,"sub_ability":3007,"cost":300}',r;
 assert public.load()->'training' @> '[{"job":0,"earned":600,"spent":560,"learned":[3007]}]';
 begin perform public.learn(gen_random_uuid(),20,4007); raise exception 'spent beyond old rank';
 exception when others then if sqlerrm<>'job level required' then raise; end if; end;
end $$;
reset role;

-- The rank is evaluated before each battle. At 99 and 100 points, the same
-- enemy yields 105 and 110 EXP. Catalog edits do not affect an issued run.
set local request.jwt.claim.sub='00000000-0000-0000-0000-00000000bc18';
select public.register(gen_random_uuid(),0,'新兵',1,1,2,true) is not null;
insert into game.training(user_id,job,earned) values(game.uid(),0,99);
update game.opponent set xp=100 where species=1;
do $$declare d jsonb; paid jsonb;
begin
 d:=public.depart(gen_random_uuid(),1);
 update game.ability set bonus=90 where stat='experience';
 paid:=public.settle(gen_random_uuid(),2,(d->>'run_id')::uuid,array_fill('S'::text,array[10]));
 assert paid @> '{"xp":1095,"job_earned":109,"job_level":2,"job_points":109,"battles":10}',paid;
 assert (select array_agg(xp order by seq)=array[105,110,110,110,110,110,110,110,110,110] from game.reward where user_id=game.uid());
 update game.account set experience=9899 where user_id=game.uid();
 d:=public.depart(gen_random_uuid(),3);
 paid:=public.settle(gen_random_uuid(),4,(d->>'run_id')::uuid,array['S','S']);
 assert paid->>'xp'='9900';
 assert (select sum(xp)=1 from game.reward where run_id=(d->>'run_id')::uuid);
 raise notice 'OK: ordered ranks, portable mains, one sub, transfer, frozen upgrades and mid-batch EXP';
end $$;
rollback to job_mastery;
