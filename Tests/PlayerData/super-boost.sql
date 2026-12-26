-- Rollback-only. Keep all probabilities and progress on the database side.
savepoint super_boost_checks;
set local request.jwt.claim.sub='00000000-0000-0000-0000-00000000bc02';
insert into game.account(user_id,player_name,allegiance,personal_element,guide_version,pending_lessons)
 values(game.uid(),'旅の剣士',1,1,5,0);
insert into game.owned values(game.uid(),'sword',50);
insert into game.journey(user_id) values(game.uid());
create or replace function game.luck() returns float8 language sql volatile set search_path='' as $$
 select current_setting('test.roll')::float8
$$;
create or replace function game.issue_seeds() returns int[] language sql volatile set search_path='' as $$
 select array_fill(1643,array[10])
$$;
set local test.roll='.8';

do $$declare
 a game.account; s game.trail; r game.explore_rule; d jsonb; hits int:=0;
begin
 select * into strict a from game.account;
 select * into strict r from game.explore_rule;
 assert r.boost_factor=1.5 and r.boost_turns=10 and r.super_boost_in=15 and r.super_boost_turns=50 and r.super_boost_factor=2;
 assert public.atlas()->'rules' @> '{"boost_factor":1.5,"super_boost_in":15,"super_boost_turns":50,"super_boost_factor":2}';
 assert public.load()->'journey' @> '{"boost":0,"super_boost":0,"super_boost_factor":2,"boost_factor":1.5}';
 assert not has_table_privilege('authenticated','game.explore_rule','update');
 -- One of fifteen equal bins, with a sharp boundary at 1/15.
 s:=game.empty_trail(); s.gauge:=99;
 update game.game_settings set special_encounter_multiplier=0;
 for i in 0..14 loop
   perform set_config('test.roll',((i+.5)/15)::text,true);
   d:=game.plan_turn(s,'grassland',1643,1,a);
   if d#>>'{card,next_super_boost}'='50' then
     hits:=hits+1;
     assert d->'won' @> '{"boost":50,"super_boost":50,"gauge":0}';
     assert d->'lost' @> '{"boost":50,"super_boost":50,"gauge":0}';
   else
     assert d->'won' @> '{"boost":10,"super_boost":0,"gauge":0}';
   end if;
   assert not (d->'card' ? 'boost_rolls');
 end loop;
 assert hits=1;
 perform set_config('test.roll','0.06666667',true);
 assert game.plan_turn(s,'grassland',1643,1,a)->'won' @> '{"boost":10,"super_boost":0}';
 perform set_config('test.roll','0.06666666',true);
 s.boost:=8;
 d:=game.plan_turn(s,'grassland',1643,1,a);
 assert d->'won' @> '{"boost":57,"super_boost":50,"gauge":0}';
 s:=jsonb_populate_record(null::game.trail,d->'won');
 -- No super-roll while the gauge is growing. On turn 50 normal turns resume.
 for i in 1..50 loop
   d:=game.plan_turn(s,'grassland',1643,1,a);
   assert (d#>>'{card,super_boost}')::int=51-i;
   assert (d#>>'{card,next_super_boost}')::int=50-i;
   assert (d#>>'{card,lost_super_boost}')::int=50-i;
   s:=jsonb_populate_record(null::game.trail,d->'won');
 end loop;
 assert s.super_boost=0 and s.boost=7 and s.gauge=50;
 -- Three thresholds have independent results. A 100x lake win can earn 30 blocks.
 s:=game.empty_trail(); s.gauge:=73;
 s:=game.advance_meter(s,'{"gauge_gain":30,"boost_rolls":[true,false,true]}',10,r);
 assert s.boost=110 and s.super_boost=100 and s.gauge=73;
 update game.game_settings set battle_multiplier=100;
 s:=game.empty_trail(); s.destination:='lake'; s.gauge:=37;
 d:=game.plan_turn(s,'mine',99,2,a);
 assert d->'won' @> '{"gauge":37,"boost":1500,"super_boost":1500}';
 assert d->'lost' @> '{"gauge":67,"boost":0,"super_boost":0}';
 update game.game_settings set battle_multiplier=1,special_encounter_multiplier=1;
 -- At 1.5x the grassland pool sits between .02 and .03 (2x would hit both).
 s:=game.empty_trail(); s.boost:=7;
 perform set_config('test.roll','.02',true);
 assert game.arrival(s,'grassland',r)->>'site' is not null;
 perform set_config('test.roll','.03',true);
 assert game.arrival(s,'grassland',r)->>'site' is null;
 s.super_boost:=7;
 assert game.arrival(s,'grassland',r)->>'site' is not null;
 perform set_config('test.roll','.04',true);
 assert game.arrival(s,'grassland',r)->>'site' is null; -- double, not cumulative
 assert (select abs(probability-2.0/115)<1e-9 from game.entry_odds('grassland',r.super_boost_factor) where site='forest');
 assert (select abs(probability-1.0/100000)<1e-9 from game.entry_odds('grassland',r.super_boost_factor) where site='abyss');
 -- Rushes, chances and upper floors leave both counters untouched.
 s.rush:='gold'; s.turns:=2;
 assert game.arrival(s,'grassland',r)->>'site' is null;
 d:=game.plan_turn(s,'grassland',1643,1,a);
 assert d->'won' @> '{"boost":7,"super_boost":7,"turns":1}';
 assert d->'card' @> '{"next_duration":1,"next_mode":"gold"}';
 perform set_config('test.roll','.05',true); -- miss the 1/28 lake chance
 s.tries:=2; s.chance:='lake';
 assert game.plan_turn(s,'grassland',1643,1,a)->'won' @> '{"boost":7,"super_boost":7,"tries":1}';
 s:=game.empty_trail(); s.boost:=7; s.super_boost:=7;
 s.destination:='tower'; s.floor:=2;
 assert game.plan_turn(s,'mine',1643,2,a)->'won' @> '{"boost":7,"super_boost":7}';
 raise notice 'OK: 1/15 per fill, 50 actual battles, carry, 2x eligible entries, independent blocks, held modes';
end $$;

-- Reserve the same battle twice across an admin change and a return to town.
-- The second departure must reuse the first, including its boosted entry roll.
create temp table super_boost_sample(data jsonb);
set local test.roll='.05';
do $$declare
 start_ jsonb; d jsonb; again jsonb; paid jsonb; after_ jsonb; f game.run; acts text;
 op uuid:=gen_random_uuid(); cards jsonb:='[]'; a game.account; s game.trail; p jsonb;
begin
 -- At 11x the first and tenth cards each complete a meter (90 + 10*11 = 200).
 update game.game_settings set battle_multiplier=11,special_encounter_multiplier=0;
 update game.journey set path.gauge=90,path.boost=8;
 start_:=public.load();
 d:=public.depart(op,0,'grassland');
 assert d#>'{battles,0}' @> '{"boost":8,"super_boost":0,"next_boost":57,"next_super_boost":50,"lost_boost":7,"lost_super_boost":0}';
 assert d#>'{battles,1}' @> '{"boost":57,"super_boost":50,"next_boost":56,"next_super_boost":49}';
 assert not (d::text like '%boost_rolls%');
 select * into strict f from game.run;
 select repeat('S',n) into strict acts from generate_series(1,12) n
  where game.replay(repeat('S',n),0,0,f.weapon,null,null,f.opponents[1],f.seeds[1],
                    f.start_hp,f.start_mp,f.boost,f.origin,false,f.terrain,f.double_blow_percent) like 'win:%';
 perform set_config('test.roll','.8',true);
 update game.explore_rule set super_boost_in=200;
 assert d=public.depart(op,0,'grassland');
 op:=gen_random_uuid();
 paid:=public.settle(op,1,f.id,array[acts]);
 assert public.settle(op,1,f.id,array[acts])=paid;
 after_:=public.load();
 assert after_->'journey' @> '{"boost":57,"super_boost":50,"gauge":1}';
 again:=public.depart(gen_random_uuid(),2,'grassland');
 assert again#>'{battles,0}'=d#>'{battles,1}';
 assert again#>'{battles,8,next_super_boost}'='91'::jsonb;
 update game.explore_rule set super_boost_in=15;
 -- In-game preview of the last super turn, a regular follow-up and a rush.
 select * into strict a from game.account;
 s:=game.empty_trail(); s.boost:=8; s.super_boost:=1;
 for i in 1..4 loop
   if i=3 then s.super_boost:=4; s.rush:='gold'; s.turns:=1; end if;
   p:=game.plan_turn(s,'grassland',1643,1,a);
   cards:=cards||jsonb_build_array((p->'card')||jsonb_build_object('foe',p->'enemy'));
   s:=jsonb_populate_record(null::game.trail,p->'won');
 end loop;
 -- Exercise a real forest reveal after the second fight, then a silent
 -- phantom and a top-tier rush reward without affecting any reserved roll.
 s:=jsonb_populate_record(null::game.trail,f.plans#>'{1,won}');
 s.destination:='forest';
 for i in 1..3 loop
   if i=2 then s.destination:='pale'; end if;
   if i=3 then
     s.destination:=''; s.rush:='gold'; s.turns:=3;
     perform set_config('test.roll','.015',true);
   end if;
   p:=game.plan_turn(s,'grassland',1643,1,a);
   cards:=cards||jsonb_build_array((p->'card')||jsonb_build_object('foe',p->'enemy'));
 end loop;
 assert cards->4 @> '{"site":"forest","super_boost":49,"next_super_boost":48}';
 assert cards#>>'{5,foe,mechanic}'='white' and cards#>>'{6,tier}'='3';
 insert into super_boost_sample values(jsonb_build_object('before',start_::text,'after',after_::text,
   'cards',(d->'battles')||cards,'acts',acts));
 raise notice 'OK: idempotent super boost, win/loss projections, return, load and unplayed rolls';
end $$;
\if :{?fixtures}
\pset format unaligned
\pset tuples_only on
\o Logs/super-boost.json
select data from super_boost_sample;
\o
\pset tuples_only off
\pset format aligned
\endif
rollback to super_boost_checks;
