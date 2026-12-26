-- The intro lists all eligible links. Only the server rolls outcomes.
savepoint preview_checks;
do $$
declare p game.place; card jsonb; path jsonb; expected int; factor numeric;
begin
 foreach factor in array array[1, 2, 0, .001, 1000] loop
   update game.game_settings set chain_multiplier=factor;
   for p in select * from game.place loop
     card:=game.signals(p);
     select count(*) into expected from game.place_route where source=p.id and kind<>'upgrade';
     assert coalesce(jsonb_array_length(card->'routes'),0)=expected, p.id;
     for path in select value from jsonb_array_elements(card->'routes') loop
       assert exists(select 1 from game.route_odds r join game.place target on target.id=r.target
          where r.source=p.id and r.target=path->>'id' and r.kind=path->>'kind'
            and target.title=path->>'name'
            and abs(r.probability*100-(path->>'percent')::numeric)<.000006), p.id;
     end loop;
     if p.id in ('spring','moon') then
       assert card-'routes'='{}'::jsonb and expected>0, 'a rush preview cannot force a roll';
     end if;
     if p.id='sky' then assert card='{}'::jsonb, 'upgrade is an arrival, not a route'; end if;
   end loop;
 end loop;
 raise notice 'OK: all victory and rush previews reflect the effective rates, including capped chains';
end $$;
rollback to preview_checks;
