-- Synthetic, rollback-only PostgREST shapes used by -checkEncounters.
-- Run before Unity so the same master data drives every UI and combat case.
savepoint encounters_export;
set local request.jwt.claim.sub='00000000-0000-0000-0000-000000000011';
insert into game.account(user_id) values(game.uid());
insert into game.journey(user_id,jewels,stones,keys) values(game.uid(),73,1,5);
insert into game.visit(user_id,site,sign) select game.uid(),id,position%2=0 from game.place where position<=27;
insert into game.discovery(site,user_id) select id,game.uid() from game.place where position between 24 and 27;
insert into game.passage select game.uid(),source,target from game.place_route where kind='route';
insert into game.relic(user_id,code) values(game.uid(),'R-01'),(game.uid(),'R-02'),(game.uid(),'SR-02');
create or replace function game.luck() returns float8 language sql volatile set search_path='' as $$select .042::float8$$;
create temp table fixture_cards as
 with turns as materialized (
   select p.id,p.position,game.plan_turn(jsonb_populate_record(game.empty_trail(),
        jsonb_build_object('destination',p.id,'gauge',65,'shift',case when can_shift then 3 else 1 end)),
      'grassland',1643,1,a) roll from game.place p cross join game.account a
 )
 select id,position,(roll->'card')||jsonb_build_object('foe',roll->'enemy') card,
      jsonb_populate_record(null::game.opponent,roll->'enemy') foe from turns;
create temp table fixture_export as
 select jsonb_build_object(
  'cards',(select jsonb_agg(card order by position) from fixture_cards),
  'matrix',(select jsonb_agg(jsonb_build_object('number',f.position-1,'seed',n,'moves',moves,'verdict',
      game.replay(moves,0,0,g,null,null,f.foe,n))) from fixture_cards f cross join game.gear g
     cross join unnest(array[1,2,10,35,87,1643,20153982]) n
     cross join (select repeat('S',i) moves from generate_series(1,12) i union all values ('F'),('SSFS')) actions
     where g.item='sword' and (f.foe).mechanic not in ('visit','dance','boxes')),
  'atlas',public.atlas(),'market',public.market(),'book',public.collection(),
  'save',public.load()
 ) data;

-- The real handoff on a winning sky encounter, with an intervening load.
-- Text fields retain the exact JSON response consumed by the Unity client.
create or replace function game.issue_seeds() returns int[] language sql volatile set search_path='' as $$
 select array_fill(1643,array[10])
$$;
create temp table sky_roundtrip(data jsonb);
do $$declare initial jsonb; issued jsonb; opened jsonb; paid jsonb;
begin
 update game.account set player_name='蒼の剣士',allegiance=3,personal_element=3,town='Haarlen',gold=300,pending_lessons=0,guide_version=5;
 insert into game.training(user_id,job,earned,learned,spent) values(game.uid(),0,10,array[5],10);
 insert into game.owned values(game.uid(),'sword',50);
 update game.journey set path=jsonb_populate_record(game.empty_trail(),'{"destination":"sky","pity":29998}');
 initial:=public.load();
 issued:=public.depart(gen_random_uuid(),0,'grassland');
 opened:=public.load();
 paid:=public.settle(gen_random_uuid(),1,(issued->>'run_id')::uuid,array['SSSSSS']);
 assert jsonb_array_length(paid->'drops')=1;
 insert into sky_roundtrip values(jsonb_build_object(
   'before',initial::text,'issued',issued::text,'opened',opened::text,
   'paid',paid::text,'after',public.load()::text));
end $$;
\pset format unaligned
\pset tuples_only on
\o Logs/encounters.json
select f.data||jsonb_build_object('trip',s.data) from fixture_export f cross join sky_roundtrip s;
\o
\pset tuples_only off
\pset format aligned
rollback to encounters_export;
