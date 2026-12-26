-- No persistent odds changes. Tests override only the single settings row
-- and the random source in this transaction.
savepoint settings_checks;
set local request.jwt.claim.sub='00000000-0000-0000-0000-00000000bc01';
insert into game.account(user_id,player_name,allegiance,personal_element,guide_version,pending_lessons)
 values(game.uid(),'旅の剣士',1,1,5,0);
insert into game.owned values(game.uid(),'sword',50);
create or replace function game.luck() returns float8 language sql volatile set search_path='' as $$
 select coalesce(nullif(current_setting('test.roll',true),'')::float8,.8::float8)
$$;
create or replace function game.issue_seeds() returns int[] language sql volatile set search_path='' as $$
 select array_fill(1643,array[10])
$$;
do $$declare r game.explore_rule; s game.trail:=game.empty_trail(); a game.account; c jsonb; v jsonb;
begin
 select * into strict r from game.explore_rule;
 select * into strict a from game.account;
 assert (select count(*)=1 and bool_and(id=1 and battle_multiplier=1 and special_encounter_multiplier=1 and chain_multiplier=1) from game.game_settings);
 assert not has_table_privilege('authenticated','game.game_settings','update');
 assert not has_table_privilege('anon','game.game_settings','insert');
 assert not has_function_privilege('authenticated','game.entry_odds(text,integer)','execute');
 assert not has_function_privilege('authenticated','game.entry_odds(text,numeric)','execute');
 begin update game.game_settings set battle_multiplier=0; raise exception 'invalid battle factor';
 exception when check_violation then null; end;
 begin update game.game_settings set special_encounter_multiplier=-1; raise exception 'negative encounter rate';
 exception when check_violation then null; end;
 begin update game.game_settings set chain_multiplier='NaN'; raise exception 'invalid route factor';
 exception when check_violation then null; end;
 assert (select abs(sum(probability)-.0230954)<.0000001 from game.entry_odds('mine',1));
 assert (select abs(sum(probability)-.0183691)<.0000001 from game.entry_odds('grassland',1));
 perform set_config('test.roll','.15',true);
 assert game.arrival(s,'mine',r)->>'site' is null;
 update game.game_settings set special_encounter_multiplier=8.66;
 assert game.arrival(s,'mine',r)->>'site' is not null;
 assert (select abs(sum(probability)-.2)<.0001 from game.entry_odds('mine',1));
 assert (select count(*)=0 from game.entry_odds('grassland',1) where site in ('palace','ruins'));
 assert (select abs(probability-8.66*1.5/115)<1e-9 from game.entry_odds('grassland',r.boost_factor) where site='forest');
 assert (select abs(probability-8.66/100000)<1e-9 from game.entry_odds('mine',r.boost_factor) where site='abyss');
 assert (select count(*)=6 from game.special_rate where (species,tickets) in ((11,4),(12,2)));
 assert (select count(*) filter(where game.draw('grassland',n)=11)=4
             and count(*) filter(where game.draw('mine',n)=12)=2 from generate_series(1,100) n);
 assert not game.route_hit('spring','lake');
 -- A single draw divides the four routes and no-link outcome.
 assert (select abs(probability-.15)<1e-10 from game.route_odds where source='forest' and target='spring');
 assert (select abs(probability-.05)<1e-10 from game.route_odds where source='forest' and target='hill');
 assert (select abs(sum(probability)-.235)<1e-10 from game.route_odds where source='forest');
 assert public.atlas()->'routes' @> '[{"source":"forest","target":"spring","percent":15},
                                     {"source":"forest","target":"hill","percent":5}]';
 -- Cover each half-percent interval of the actual draw, including the 76.5% stop.
 for i in 1..200 loop
   perform set_config('test.roll',((i-.5)/200)::text,true);
   c:=game.signals((select p from game.place p where id='forest'));
   assert coalesce(c->>'target','')=case when i<=1 then 'dragon' when i<=7 then 'fairy'
                            when i<=17 then 'hill' when i<=47 then 'spring' else '' end;
 end loop;
 perform set_config('test.roll','.235001',true);
 update game.game_settings set chain_multiplier=2;
 c:=game.signals((select p from game.place p where id='forest'));
 assert c->>'target' is not null and (c->'routes') @> '[{"id":"spring","percent":30},{"id":"hill","percent":10}]';
 v:=public.atlas();
 assert v->'routes' @> '[{"source":"forest","target":"spring","percent":30}]';
 assert (select abs((x->>'mine_percent')::float8-866.0/115)<1e-6 from jsonb_array_elements(v->'places') x where x->>'id'='forest');
 assert (select percent=30 from game.effective_encounter_rates where source='神秘の森' and target='精霊の泉');
 assert (select percent=15 from game.encounter_rates where source='神秘の森' and target='精霊の泉');
 perform set_config('test.roll','.05',true);
 assert game.route_hit('spring','lake');
 update game.game_settings set special_encounter_multiplier=1000,chain_multiplier=1000;
 assert (select abs(sum(probability)-1)<1e-10 and min(probability)>0 from game.entry_odds('mine',2));
 assert (select abs(sum(probability)-1)<1e-10 and abs(max(probability)/min(probability)-30)<1e-10 from game.route_odds where source='forest');
 assert not exists(select from game.route_odds where probability>1 or probability<0);
 assert (select count(*)=0 from (select source,color,icon from game.omen_odds group by source,color,icon
                                    having abs(sum(percent)-100)>1e-6) b);
 perform set_config('test.roll','.999999',true);
 assert game.arrival(s,'mine',r)->>'site' is not null;
 assert game.signals((select p from game.place p where id='forest'))->>'target' is not null;
 update game.game_settings set special_encounter_multiplier=0,chain_multiplier=0;
 perform set_config('test.roll','0',true);
 assert game.arrival(s,'mine',r)->>'site' is null and not game.route_hit('sky','izayoi');
 assert game.signals((select p from game.place p where id='forest'))->>'target' is null;
 s.destination:='tower'; assert game.arrival(s,'mine',r)->>'site'='tower';
 s:=game.empty_trail(); s.pity:=r.sky_limit; assert game.arrival(s,'mine',r)->>'site'='sky';
 s:=game.empty_trail(); s.dry:=r.forest_limit; assert game.arrival(s,'mine',r)->>'site'='forest';
 raise notice 'OK: effective entry/chain odds, ceilings, locked destinations, scaling caps, rare tickets and controls';
end $$;

-- Capture a normal fight on the real starter kit. Changing the settings
-- after issuance leaves both the rewards and the recorded combat untouched.
set local test.roll='.8';
create temp table boost_sample(data jsonb);
do $$declare d jsonb; b jsonb; opened jsonb; paid jsonb; op uuid:=gen_random_uuid();
 acts text; f game.run; c jsonb; a game.account; s game.trail:=game.empty_trail();
live_atlas jsonb;
begin
 update game.game_settings set battle_multiplier=10,special_encounter_multiplier=10,chain_multiplier=4;
 insert into game.journey(user_id) values(game.uid()) on conflict do nothing;
 update game.journey set path.gauge=90 where user_id=game.uid();
 live_atlas:=public.atlas();
 b:=public.load();
 d:=public.depart(op,0);
 assert d#>'{battles,0,foe}' @> '{"species":1,"gold":160,"xp":100,"job_points":10}';
 assert (d#>>'{battles,0,next_pity}')::int=29990;
 assert (d#>>'{battles,0,gold}')::int=160;
 assert d#>'{battles,0}' @> '{"gauge":90,"next_gauge":0,"next_boost":10,"lost_gauge":91,"lost_boost":0}';
 assert d#>'{battles,1}' @> '{"gauge":0,"boost":10,"next_gauge":10,"next_boost":9}';
 opened:=public.load();
 select * into strict f from game.run;
 select repeat('S',n) into strict acts from generate_series(1,12) n
  where game.replay(repeat('S',n),0,0,f.weapon,null,null,f.opponents[1],f.seeds[1],
                    f.start_hp,f.start_mp,f.boost,f.origin,false,f.terrain,f.double_blow_percent) like 'win:%';
 update game.game_settings set battle_multiplier=1,special_encounter_multiplier=1,chain_multiplier=1;
 assert d=public.depart(op,0);
 op:=gen_random_uuid();
 paid:=public.settle(op,1,f.id,array[acts]);
 assert paid=public.settle(op,1,f.id,array[acts]);
 assert paid @> '{"level":2,"reward":160,"xp":105,"job_gain":10,"battles":1}';
 assert public.load()#>>'{stamina,current}'='99';
 assert public.load()->'journey' @> '{"battle_count":10,"pity":10,"dry":10,"gauge":0,"boost":10}';
 assert public.bestiary()#>>'{sections,0,entries,0,defeats}'='1';
 insert into boost_sample select jsonb_build_object('before',b::text,'opened',opened::text,'issued',d::text,
   'paid',paid::text,'after',public.load()::text,'acts',acts,'atlas',live_atlas::text);
 d:=public.depart(gen_random_uuid(),2);
 assert d#>'{battles,0,foe}' @> '{"species":1,"gold":16,"xp":10,"job_points":1}';
 perform public.settle(gen_random_uuid(),3,(d->>'run_id')::uuid,array[acts]);
 assert public.load()->'journey' @> '{"battle_count":11,"pity":11,"gauge":1,"boost":9}';
 update game.game_settings set battle_multiplier=5;
 select * into strict a from game.account;
 c:=game.plan_turn(s,'mine',1643,2,a);
 assert c->'enemy' @> '{"species":13,"xp":150,"job_points":10}';
 assert c->'lost'->>'pity'='1';
 s.destination:='tower'; s.floor:=3;
 c:=game.plan_turn(s,'mine',1643,2,a);
 assert c->'enemy'->>'job_points'='75';
 s:=game.empty_trail(); s.destination:='hill';
 c:=game.plan_turn(s,'mine',1643,2,a);
 assert c->'card'->>'jewels'='10';
 s:=game.empty_trail(); s.destination:='desert'; s.rush:='gold'; s.turns:=2;
 update game.game_settings set battle_multiplier=100;
 c:=game.plan_turn(s,'mine',1643,2,a);
 assert (c->'card'->>'gold')::int>1600000000 and (c->'card'->>'gold')::int<2147483647;
 s:=game.empty_trail(); s.destination:='fairy';
 c:=game.plan_turn(s,'mine',1643,2,a);
 assert (c->'enemy'->>'job_points')::int=2;
 assert c->'card' @> '{"battle_count":1,"next_gauge":1,"next_boost":0}';
 s:=game.empty_trail(); s.destination:='lake'; s.source:='spring'; s.gauge:=74; s.boost:=7;
 c:=game.plan_turn(s,'mine',99,2,a);
 assert c->'card' @> '{"next_gauge":74,"next_boost":306,"lost_gauge":4,"lost_boost":16}';
 assert c->'won' @> '{"gauge":74,"boost":306}' and c->'lost' @> '{"gauge":4,"boost":16}';
 s.destination:='forest'; s.source:=''; s.turns:=5; s.rush:='gold';
 c:=game.plan_turn(s,'mine',95,2,a);
 assert c->'won' @> '{"gauge":74,"boost":107,"turns":4}';
 s.turns:=0; s.rush:=''; s.destination:='tower'; s.floor:=3;
 c:=game.plan_turn(s,'grassland',100,1,a);
 assert c->'won' @> '{"gauge":74,"boost":17}';
 raise notice 'OK: settings frozen at departure, 1 fight = 1 stamina and 1 kill, 10x EXP/Gold/PT/count/meter, multi-boost and overflow, no stale rolls';
end $$;
-- Read a pre-upgrade reservation without rerolling its seeds, destination,
-- treasure or route. Only the meter projections and old rare artwork change.
savepoint old_reservation;
do $$declare a game.account; s game.trail:=game.empty_trail(); first_ jsonb; last_ jsonb;
 saved jsonb; issued jsonb; path_ game.trail;
begin
 select * into strict a from game.account;
 update game.game_settings set battle_multiplier=10;
 s.gauge:=91;
 first_:=game.plan_turn(s,'grassland',1643,1,a);
 first_:=first_||jsonb_build_object('seed',1643,
   'card',((first_->'card')-'lost_gauge'-'lost_boost')||'{"next_gauge":92,"next_boost":0}'::jsonb,
   'won',(first_->'won')||'{"gauge":92,"boost":0}'::jsonb);
 path_:=jsonb_populate_record(null::game.trail,first_->'won');
 path_.destination:='lake'; path_.source:='spring';
 last_:=game.plan_turn(path_,'grassland',99,1,a);
 last_:=last_||jsonb_build_object('seed',99,
   'enemy',(last_->'enemy')||'{"guise":12,"name":"星影の大鹿"}'::jsonb,
   'card',(last_->'card')-'lost_gauge'-'lost_boost');
 saved:=jsonb_build_object('settings',(select to_jsonb(g)-'id' from game.game_settings g),
   'path',s,'job',a.job,'rolls',jsonb_build_array(first_,last_));
 update game.journey set path=s,pending=saved,area='grassland' where user_id=a.user_id;
 issued:=public.depart(gen_random_uuid(),a.revision,'grassland');
 assert issued->'seeds'='[1643,99]'::jsonb;
 assert issued#>'{battles,0}' @> '{"gauge":91,"next_gauge":1,"next_boost":10,"lost_gauge":92}';
 assert issued#>'{battles,1}' @> '{"site":"lake","gauge":1,"boost":10,"next_gauge":1,"next_boost":39,"lost_gauge":31,"lost_boost":9,"foe":{"species":114,"guise":22}}';
 assert issued#>'{battles,1,gold}'=last_#>'{card,gold}' and issued#>'{battles,1,jewels}'=last_#>'{card,jewels}';
 assert (select plans#>'{1,won,gauge}'='1'::jsonb and plans#>'{1,won,boost}'='39'::jsonb
         and plans#>'{1,lost,boost}'='9'::jsonb and (plans#>'{1,won}')-'boost'-'gauge'=(last_->'won')-'boost'-'gauge'
         from game.run where id=(issued->>'run_id')::uuid);
 raise notice 'OK: pre-upgrade reservations preserve rolls, route and loot with new meter projections and guardian art';
end $$;
rollback to old_reservation;
\if :{?fixtures}
\pset format unaligned
\pset tuples_only on
\o Logs/settings.json
select data from boost_sample;
\o
\pset tuples_only off
\pset format aligned
\endif
rollback to settings_checks;
