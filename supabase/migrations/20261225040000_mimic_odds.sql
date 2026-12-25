-- The odds of special monsters live in a table. Out of 100 tickets each area gives
-- `tickets` to a special monster, counted down from ticket 99 in `position` order; the
-- rest go to the area's ordinary monsters in equal parts. Mimics drop from 5 tickets to
-- 4 (1/25) and still hold 25,000-50,000 G.
-- The game reads the same odds from FieldLayout.cs: verify.sql -v masters=1 compares them.
create table game.special_rate(
  area text not null references game.destination,
  species int not null references game.opponent,
  tickets int not null check(tickets between 1 and 99),
  position int not null check(position>=1),
  primary key(area,species), unique(area,position)
);
insert into game.special_rate values
  ('grassland',12,2,1),
  ('grassland',11,4,2),
  ('mine',12,2,1),
  ('mine',11,4,2);
revoke all on game.special_rate from public,anon,authenticated;
grant select on game.special_rate to game_rules;

create or replace function game.draw(area text, seed int) returns int
language sql stable strict set search_path = '' as $$
 select case
   when draw.area='bridge' and seed between 1 and 2147483646 then 0
   when draw.area in ('grassland','mine') and seed between 1 and 2125085000 then
     coalesce(
       (select s.species from (
          select r.species,r.position,100-sum(r.tickets) over(order by r.position) low
            from game.special_rate r where r.area=draw.area) s
         where (seed-1)%100>=s.low order by s.position limit 1),
       (case when draw.area='mine' then 13 else 1 end)+(seed-1)/100*10/21250850) end
$$;
