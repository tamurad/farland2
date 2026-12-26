-- The third route opens only after both consecutive gate battles.
-- All deterministic rolls and test equipment are discarded at the savepoint.
savepoint sanctuary_cases;
set local request.jwt.claim.sub='00000000-0000-0000-0000-00000000bd01';
create or replace function game.luck() returns float8 language sql volatile set search_path='' as $$select .8::float8$$;
create or replace function game.issue_seeds() returns int[] language sql volatile set search_path='' as $$
 select array(select 212508500*i+1643 from generate_series(0,9) i)
$$;
create or replace function game.hero_opens(seed int,bonus int) returns boolean language sql immutable set search_path='' as $$select true$$;
update game.gear set power=5000,hit=1000 where item='sword';
insert into game.account(user_id,player_name,allegiance,personal_element,guide_version,pending_lessons)
 values(game.uid(),'鐘守の剣士',3,3,5,0);
insert into game.owned values(game.uid(),'sword',50);
do $$declare f game.opponent; s game.trail:=game.empty_trail(); a game.account; card jsonb;
begin
 assert (select count(*)=3 from game.destination where selectable);
 assert not has_table_privilege('authenticated','game.field_pool','select');
 assert (select array_agg(gold order by species)=array[3100,2600,3400,3500,3500,2900,3800,3600,4000,4300]
    and array_agg(xp order by species)=array[45,47,50,52,53,54,56,58,59,60] from game.opponent where species between 24 and 33);
 assert game.draw('sanctuary',0) is null and game.draw('sanctuary',2125085001) is null;
 assert game.draw('sanctuary',1)=24 and game.draw('sanctuary',2125084994)=33;
 assert game.draw('sanctuary',94)=24 and game.draw('sanctuary',95)=11 and game.draw('sanctuary',98)=11;
 assert (game.encounter('sanctuary',95)).gold=25000 and (game.encounter('sanctuary',2125084998)).gold=50000;
 f:=game.encounter('sanctuary',99);
 assert f.species=12 and f.gold=17350 and f.xp=1000;
 assert not exists((select site,probability from game.entry_odds('mine',1))
   except (select site,probability from game.entry_odds('sanctuary',1)));
 select * into strict a from game.account where user_id=game.uid();
 s.destination:='tower'; s.floor:=2;
 card:=game.plan_turn(s,'sanctuary',1643,3,a);
 assert card#>'{enemy}' @> '{"hp":251,"attack":54,"defense":23,"level":16,"intensity":2}', card;
 raise notice 'OK: sanctuary rewards, shared rare tickets, boosted areas and tower enemies';
end $$;

create temp table sanctuary_samples(key text primary key, data jsonb);
grant insert on sanctuary_samples to authenticated;
set local role authenticated;
do $$declare d jsonb; op uuid; paid jsonb; f jsonb;
begin
 begin perform public.accept_hunt(gen_random_uuid(),0,'bell_lion'); raise exception 'skipped first hunt';
 exception when others then if sqlerrm<>'prerequisite hunt incomplete' then raise; end if; end;
 begin perform public.depart(gen_random_uuid(),0,'sanctuary'); raise exception 'early departure';
 exception when others then if sqlerrm<>'field locked' then raise; end if; end;
 begin perform public.depart(gen_random_uuid(),0,'sanctuary','bell_lion'); raise exception 'started without contract';
 exception when others then if sqlerrm<>'hunt not active' then raise; end if; end;
 perform public.accept_hunt(gen_random_uuid(),0,'blackhorn');
 begin perform public.accept_hunt(gen_random_uuid(),1,'bell_lion'); raise exception 'uncleared first hunt';
 exception when others then if sqlerrm<>'prerequisite hunt incomplete' then raise; end if; end;
 d:=public.depart(gen_random_uuid(),1,'mine','blackhorn');
 paid:=public.settle(gen_random_uuid(),2,(d->>'run_id')::uuid,array['S']);
 assert paid @> '{"reward":3000,"hunts":{"blackhorn":"cleared"}}';
 op:=gen_random_uuid();
 paid:=public.accept_hunt(op,3,'bell_lion');
 assert paid=public.accept_hunt(op,3,'bell_lion') and paid#>>'{hunts,bell_lion}'='accepted';
 begin perform public.depart(gen_random_uuid(),4,'sanctuary'); raise exception 'acceptance opened field';
 exception when others then if sqlerrm<>'field locked' then raise; end if; end;
 d:=public.depart(gen_random_uuid(),4,'sanctuary','bell_lion');
 assert jsonb_array_length(d->'seeds')=1;
 assert d#>'{battles,0,foe}' @> '{"species":34,"gold":10000,"xp":60,"job_points":1}';
 op:=gen_random_uuid();
 paid:=public.settle(op,5,(d->>'run_id')::uuid,array['S']);
 assert paid=public.settle(op,5,(d->>'run_id')::uuid,array['S']);
 assert paid @> '{"reward":10000,"xp":110,"job_gain":1,"hunts":{"blackhorn":"cleared","bell_lion":"cleared"}}',paid;
 begin perform public.depart(gen_random_uuid(),6,'sanctuary','bell_lion'); raise exception 'repeated hunt';
 exception when others then if sqlerrm<>'hunt not active' then raise; end if; end;
 assert public.bestiary()#>>'{sections,4,defeated}'='2' and public.bestiary()#>>'{sections,2,defeated}'='0';
 d:=public.depart(gen_random_uuid(),6,'sanctuary');
 assert d->>'job_points_per_win'='3' and jsonb_array_length(d->'battles')=10;
 for i in 0..9 loop
   f:=d->'battles'->i->'foe';
   assert (f->>'species')::int=i+24 and f->>'job_points'='3';
 end loop;
 paid:=public.settle(gen_random_uuid(),7,(d->>'run_id')::uuid,array_fill('S'::text,array[10]));
 assert paid @> '{"reward":34700,"xp":672,"job_gain":30,"battles":10}',paid;
 assert public.load()->>'bestiary_ready'='true' and public.load()#>>'{journey,battle_count}'='12';
 assert public.bestiary()#>'{sections,2}' @> '{"total":10,"defeated":10,"quantity":2,"power":50,"claimed":false}';
 assert public.bestiary()#>>'{sections,2,entries,9,place}'='暁鐘の神殿';
 insert into sanctuary_samples values('before',public.load()),('book',public.bestiary());
 op:=gen_random_uuid();
 paid:=public.claim_bestiary(op,8,'sanctuary');
 assert paid=public.claim_bestiary(op,8,'sanctuary');
 assert paid#>>'{stamina,pills}'='2' and paid->>'bestiary_ready'='false';
 begin perform public.claim_bestiary(gen_random_uuid(),9,'sanctuary'); raise exception 'duplicate pills';
 exception when others then if sqlerrm<>'already claimed' then raise; end if; end;
 insert into sanctuary_samples values('after',public.load()),('paid',paid),('claimed',public.bestiary());
 raise notice 'OK: two ordered contracts, ten distinct sacred guardians, 34,700 G / 562 EXP with the apprentice''s 5%% / 30 PT and 2 pills once';
end $$;
reset role;
\if :{?fixtures}
\pset format unaligned
\pset tuples_only on
\o Logs/sanctuary.json
select jsonb_object_agg(key,data::text) from sanctuary_samples;
\o
\pset tuples_only off
\pset format aligned
\endif
rollback to sanctuary_cases;
release savepoint sanctuary_cases;
