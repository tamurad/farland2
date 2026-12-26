-- Retraining and changing back use the rank of the destination. Exercise
-- every boundary with zero spendable points and all eight independent rolls.
savepoint job_change_bonus;
set local request.jwt.claim.sub='00000000-0000-0000-0000-00000000bc18';
set local role authenticated;
select public.register(gen_random_uuid(),0,'剣客',1,1,2,true) is not null;
reset role;
insert into game.training(user_id,job,earned,spent) values(game.uid(),0,15000,15000);
update game.account set experience=4900,pending_lessons=0,guide_version=5 where user_id=game.uid();

do $$
declare
 j int; e record; b game.stats; a game.account; original game.stats; receipt jsonb;
 rates int[]; op uuid; expected game.stats;
begin
 assert (select count(*)=25 from game.job_change_bonus);
 assert not exists(select from game.job_change_bonus novice join game.job_change_bonus w using(level)
    where novice.job=0 and w.job=1 and (to_jsonb(novice)-'job')<>(to_jsonb(w)-'job'));
 assert not has_table_privilege('authenticated','game.job_change_bonus','select');
 assert not has_column_privilege('authenticated','game.job_title','bonus','update');
 for j in 1..4 loop
  for e in select * from (values (0,1),(99,1),(100,2),(499,2),(500,3),(2999,3),
     (3000,4),(14999,4),(15000,5),(20000,5)) pts(earned,lvl) loop
   -- The first change into each profession has no destination training row.
   if e.earned>0 then
    insert into game.training(user_id,job,earned,spent) values(game.uid(),j,e.earned,e.earned)
      on conflict(user_id,job) do update set earned=excluded.earned,spent=excluded.spent;
   end if;
   update game.account set experience=4900 where user_id=game.uid() returning * into strict a;
   original:=game.natural_stats(a.job,a.experience,game.fit_origin(a.job,a.experience,a.origin,a.caps));
   select hp,mp,attack,defense,speed,intelligence,faith,mystery into strict b
   from game.job_change_bonus where job=j and level=e.lvl;
   if e.lvl=5 then
    assert b=case j
      when 1 then row(480,160,170,150,130,80,100,0)::game.stats
      when 2 then row(350,200,140,100,170,110,80,170)::game.stats
      when 3 then row(330,400,90,110,120,180,130,130)::game.stats
      when 4 then row(420,320,100,120,120,120,170,120)::game.stats end;
   end if;
   op:=gen_random_uuid();
   receipt:=public.change_job(op,a.revision,j);
   assert receipt=public.change_job(op,a.revision,j);
   assert receipt->'job_bonus'=to_jsonb(b) and (receipt->>'job_level')::int=e.lvl
     and receipt->>'job_points'='0' and receipt->>'xp'='0',receipt;
   rates:=array(select jsonb_array_elements_text(receipt->'inheritance_rates')::int);
   assert cardinality(rates)=8 and 1140<=all(rates) and 2000>=all(rates);
   expected:=row(game.carry(original.hp,100,b.hp,(a.caps).hp,rates[1]),
      game.carry(original.mp,50,b.mp,(a.caps).mp,rates[2]),
      game.carry(original.attack,20,b.attack,(a.caps).attack,rates[3]),
      game.carry(original.defense,10,b.defense,(a.caps).defense,rates[4]),
      game.carry(original.speed,12,b.speed,(a.caps).speed,rates[5]),
      game.carry(original.intelligence,15,b.intelligence,(a.caps).intelligence,rates[6]),
      game.carry(original.faith,10,b.faith,(a.caps).faith,rates[7]),
      game.carry(original.mystery,10,b.mystery,(a.caps).mystery,rates[8]))::game.stats;
   assert public.load()->'origin'=to_jsonb(expected) and receipt->'origin'=to_jsonb(expected),receipt;
  end loop;
 end loop;
 raise notice 'OK: 40 destination and retraining rolls, all ranks, spent PT, caps, receipts and reloads';
end $$;
rollback to job_change_bonus;
