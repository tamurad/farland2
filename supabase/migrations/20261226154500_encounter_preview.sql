-- Keep encounter probabilities and random draws unchanged. Include the
-- applicable rush odds in the same snapshot as ordinary victory routes.
create or replace function game.signals(p game.place) returns jsonb language plpgsql volatile set search_path='' as $$
declare
 x float8:=game.luck(); link record; destination text; hit boolean:=false;
 sky text; guide text; confirmed boolean; reverse_ boolean; r game.explore_rule;
 paths jsonb;
begin
 -- These are the available rolls, never the reserved outcome. Upgrades
 -- (sky -> izayoi) were already rolled when entering the current site.
 select jsonb_agg(jsonb_build_object(
          'name',d.title,'id',d.id,'kind',l.kind,'jackpot',l.jackpot,
          'percent',round((100*l.probability)::numeric,5))
          order by l.kind='miss',l.jackpot desc,d.position)
 into paths
 from game.route_odds l join game.place d on d.id=l.target
 where l.source=p.id and l.kind in ('route','chance','miss');
 if paths is null then return '{}'::jsonb; end if;

 -- A rush draws in game.arrival, not here. Do not issue a destination
 -- or a sky / guide cue for a place with only conditional rolls.
 for link in select * from game.route_odds where source=p.id and kind='route' order by target loop
   x:=x-link.probability;
   if x<0 then destination:=link.target; hit:=link.jackpot; exit; end if;
 end loop;
 if not found then return jsonb_build_object('routes',paths); end if;
 select * into strict r from game.explore_rule;
 x:=game.luck()*100;
 for link in select * from game.sky_rate order by color loop
   x:=x-case when hit then link.hit when destination is null then link.miss else link.step end;
   if x<0 then sky:=link.color; exit; end if;
 end loop;
 x:=game.luck();
 for link in select * from game.guide_weights(p.id,destination) order by icon loop
   x:=x-link.chance;
   if x<0 then guide:=link.icon; exit; end if;
 end loop;
 confirmed:=destination is not null and destination=p.sign_for and game.pick_int(1,r.sign_in)=1;
 reverse_:=hit and game.pick_int(1,r.reversal_in)=1;
 return jsonb_build_object('sky',sky,'guide',guide,'confirmed',case when confirmed then p.sign end,
     'jackpot',hit,'reversal',reverse_,'target',destination,'target_name',(select title from game.place where id=destination),
     'next_shift',game.jewel_shift(destination),
     'routes',paths);
end $$;
