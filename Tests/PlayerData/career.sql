-- Commands from untrusted clients go through the same role as the other tests.
-- Only the harness advances time to test the independent unlock conditions.
savepoint careers;
select set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000025',true);
update game.country set treasury=0;
set local role authenticated;
do $$
declare r jsonb; op uuid:=gen_random_uuid();
begin
 r:=public.register(op,0,'アリサ',3,2,8,true);
 assert r @> '{"starting_gold":50,"gold":50,"equipped":"sword","armor":null,"accessory":null,"jobs_unlocked":false}';
 assert r=public.register(op,0,'アリサ',3,2,8,true);
 r:=public.buy(gen_random_uuid(),1,'storefront','leather');
 assert r @> '{"gold":20,"treasury_added":30,"armor":null}';
 perform public.equip(gen_random_uuid(),2,'armor','leather');
 r:=public.buy(gen_random_uuid(),3,'storefront','wood_ring');
 assert r @> '{"gold":0,"treasury_added":20,"accessory":null}';
 r:=public.equip(gen_random_uuid(),4,'accessory','wood_ring');
 assert r @> '{"armor":"leather","accessory":"wood_ring","gold":0,"job":0,"revision":5}';
 assert public.world()#>>'{countries,3,treasury}'='50';
 begin update game.account set job=1; raise exception 'client selected a job directly';
 exception when insufficient_privilege then null; end;
 begin update game.account set origin=null; raise exception 'client set starting stats';
 exception when insufficient_privilege then null; end;
 begin perform game.carry(100,1,1,1,2000); raise exception 'direct inheritance calculation';
 exception when insufficient_privilege then null; end;
end $$;
reset role;
insert into game.training(user_id,job,earned) values(game.uid(),0,99);
update game.account set experience=4900 where user_id=game.uid();
set local role authenticated;
do $$begin
 begin perform public.change_job(gen_random_uuid(),5,1); raise exception 'transferred one PT early';
 exception when others then if sqlerrm<>'job locked' then raise; end if; end;
end $$;
reset role;
update game.account set experience=4899 where user_id=game.uid();
update game.training set earned=110 where user_id=game.uid();
set local role authenticated;
do $$declare r jsonb;
begin
 perform public.learn(gen_random_uuid(),5,5);
 r:=public.learn(gen_random_uuid(),6,6);
 assert r @> '{"job_earned":110,"job_points":0,"job_level":2,"jobs_unlocked":true}';
 begin perform public.change_job(gen_random_uuid(),7,1); raise exception 'transferred one EXP early';
 exception when others then if sqlerrm<>'job locked' then raise; end if; end;
end $$;
reset role;
update game.account set experience=4900,hp=1,mp=0 where user_id=game.uid();
set local role authenticated;
do $$declare r jsonb; op uuid:=gen_random_uuid(); j int; idx int; actual int; rate int;
 keys text[]:=array['hp','mp','attack','defense','speed','intelligence','faith','mystery'];
 previous int[]:=array[384,197,63,35,37,39,34,35];
 minimum int[]:=array[100,50,20,10,12,15,10,10];
 bonus int[]:=array[185,0,52,52,10,0,10,0];
begin
 foreach j in array array[null,0,-1,5] loop
   begin perform public.change_job(op,7,j); raise exception 'bad job';
   exception when others then if sqlerrm<>'unknown job' then raise; end if; end;
 end loop;
 r:=public.change_job(op,7,1);
 assert r @> '{"previous_level":50,"previous_job":0,"job":1,"xp":0,"level":1,"job_level":1,"job_points":0,
   "jobs_unlocked":true,"abilities":[],"gold":0,"armor":"leather","accessory":"wood_ring","rate_denominator":3000}';
 assert r->'hp'=r#>'{origin,hp}' and r->'mp'=r#>'{origin,mp}';
 assert jsonb_array_length(r->'inheritance_rates')=8;
 for idx in 1..8 loop
   rate:=(r->'inheritance_rates'->>(idx-1))::int;
   actual:=(r->'origin'->>keys[idx])::int;
   assert rate between 1140 and 2000;
   assert actual=greatest(minimum[idx],previous[idx]*rate/3000)+bonus[idx];
 end loop;
 assert r=public.change_job(op,7,1);
 begin perform public.change_job(op,7,4); raise exception 'swapped target on retry';
 exception when others then if sqlerrm<>'operation conflict' then raise; end if; end;
 begin perform public.change_job(gen_random_uuid(),7,1); raise exception 'replayed prior revision';
 exception when others then if sqlerrm<>'stale revision' then raise; end if; end;
 begin perform public.change_job(gen_random_uuid(),8,3); raise exception 'reroll at Lv.1';
 exception when others then if sqlerrm<>'job locked' then raise; end if; end;
 perform set_config('test.career_receipt',op::text,true);
 raise notice 'OK: 50 G for both starter items, gates, individual rates before job bonuses, retry and reroll protection';
end $$;
reset role;
-- The same character has levelled as a warrior. Skills are bought with job
-- points; the apprentice's Strong Blow carries over, so the warrior's own copy is
-- refused. Test a bought attack, an out-of-job command, and a second transfer.
update game.account set experience=4900,hp=game.max_hp(job,4900,origin),mp=game.max_mp(job,4900,origin)
 where user_id=game.uid();
insert into game.training(user_id,job,earned) values(game.uid(),1,410);
create or replace function game.issue_seeds() returns int[]
language sql volatile set search_path='' as $$ select array_fill(2,array[10]) $$;
set local role authenticated;
do $$declare r jsonb; old jsonb; op uuid:=current_setting('test.career_receipt')::uuid;
 slot uuid; mana int; cost int; initial_hp int;
begin
 old:=public.change_job(op,7,1);
 begin perform public.learn(gen_random_uuid(),8,105); raise exception 'bought Strong Blow twice';
 exception when others then if sqlerrm<>'already learned' then raise; end if; end;
 begin perform public.learn(gen_random_uuid(),8,36); raise exception 'learned another job''s skill';
 exception when others then if sqlerrm<>'invalid ability' then raise; end if; end;
 r:=public.learn(gen_random_uuid(),8,19);
 assert r @> '{"job":1,"abilities":[19],"job_points":310,"job_level":2,"job_name":"熟練剣士","job_next":90}';
 r:=public.learn(gen_random_uuid(),9,15);
 assert r @> '{"job":1,"abilities":[19,15],"job_points":10}';
 assert r->'origin'=old->'origin';
 r:=public.depart(gen_random_uuid(),10,'grassland');
 slot:=(r->>'run_id')::uuid;
 mana:=(r->>'mp')::int;
 cost:=mana*39/100;
 begin perform public.change_job(gen_random_uuid(),11,3); raise exception 'changed during a battle';
 exception when others then if sqlerrm<>'active run' then raise; end if; end;
 begin perform public.settle(gen_random_uuid(),11,slot,array['R']); raise exception 'wrong skill for job';
 exception when others then if sqlerrm<>'invalid combat' then raise; end if; end;
 begin perform public.settle(gen_random_uuid(),11,slot,array['B']); raise exception 'unbought skill';
 exception when others then if sqlerrm<>'invalid combat' then raise; end if; end;
 -- Every job opens with a full charge, so a technique may be the first move.
 r:=public.settle(gen_random_uuid(),11,slot,array['P']);
 assert r @> '{"job":1,"xp":4910,"job_gain":1,"job_earned":411,"job_points":11,"reward":16}';
 assert (r->>'mp')::int=mana-cost;
 assert r->'origin'=old->'origin';
 r:=public.change_job(gen_random_uuid(),12,3);
 assert r @> '{"job":3,"level":1,"xp":0,"previous_job":1,"previous_level":50,"abilities":[],"job_points":0}';
 initial_hp:=(old->>'hp')::int+8*49;
 assert (r->>'hp')::int=initial_hp*(r#>>'{inheritance_rates,0}')::int/3000+45;
 assert (r->>'mp')::int=mana*(r#>>'{inheritance_rates,1}')::int/3000+82;
 assert public.change_job(op,7,1)=old;
end $$;
reset role;

-- Without the apprentice's Strong Blow, a mage must buy its own copy before any
-- other skill or ability.
update game.training set learned=array[6],spent=100 where user_id=game.uid() and job=0;
insert into game.training(user_id,job,earned) values(game.uid(),3,110);
set local role authenticated;
do $$declare r jsonb;
begin
 begin perform public.learn(gen_random_uuid(),13,36); raise exception 'skill before Strong Blow';
 exception when others then if sqlerrm<>'strong blow required' then raise; end if; end;
 begin perform public.learn(gen_random_uuid(),13,35); raise exception 'ability before Strong Blow';
 exception when others then if sqlerrm<>'strong blow required' then raise; end if; end;
 r:=public.learn(gen_random_uuid(),13,305);
 assert r @> '{"job":3,"abilities":[305],"job_points":100}';
 r:=public.learn(gen_random_uuid(),14,36);
 assert r @> '{"job":3,"abilities":[305,36],"job_points":0}';
end $$;
reset role;
update game.training set learned=array[5,6],spent=110 where user_id=game.uid() and job=0;

-- Return to an already trained job and check that the new base plus capped
-- growth is used, while profession-specific PT and skills are retained.
update game.account set experience=9900 where user_id=game.uid();
set local role authenticated;
do $$declare r jsonb;
begin
 r:=public.change_job(gen_random_uuid(),15,1);
 assert r @> '{"previous_level":100,"previous_job":3,"job":1,"level":1,"job_earned":411,"job_points":11,"job_level":2,"job_name":"熟練剣士","job_next":89,"abilities":[19,15]}';
end $$;
reset role;
do $$begin
 assert (select spent=110 and earned=110 and learned=array[5,6]
    from game.training where user_id=game.uid() and job=0);
 assert (select origin=(select origin from game.run where user_id=game.uid())
    from (select jsonb_populate_record(null::game.stats,result->'origin') origin from game.receipt
        where user_id=game.uid() and op=current_setting('test.career_receipt')::uuid) snapshot);
 assert (select count(*)=16 from game.receipt where user_id=game.uid());
 assert (select count(*)=3 from game.owned where user_id=game.uid());
 assert (select bool_and(game.carry(384,100,185,1500,i)=384*i/3000+185
                   and game.carry(39,15,0,200,i)=greatest(15,39*i/3000)
                   and game.carry(398,20,52,200,i)=200)
         from generate_series(1140,2000)i);
 raise notice 'OK: bought job skills, inherited and late Strong Blow, MP from rolled origin, later careers, capped stats and per-job training';
end $$;
rollback to careers;
release savepoint careers;
