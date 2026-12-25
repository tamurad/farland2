-- Upgrade a player who started over on the same account. The history has
-- wins before/after the restart, including rows from before outcome existed.
savepoint old_book;
set local request.jwt.claim.sub='00000000-0000-0000-0000-00000000bb00';
insert into game.account(user_id) values(game.uid());
create or replace function game.luck() returns float8 language sql volatile set search_path='' as $$select .8::float8$$;
do $$declare d jsonb; op uuid:=gen_random_uuid();
begin
 d:=public.depart(gen_random_uuid(),0);
 update game.run set opponents[1]=(select o from game.opponent o where species=9),closed=true;
 insert into game.reward(user_id,run_id,seq,amount,job_pt,xp,outcome)
 values(game.uid(),(d->>'run_id')::uuid,1,34,1,22,'win');
 insert into game.restart_grant values(game.uid(),1,op,now()+interval '1 hour');
 perform public.register(op,1,'新たな剣士',1,1,0,true);
 d:=public.depart(gen_random_uuid(),2);
 update game.run set opponents=array(select o from unnest(array[1,2,3,1,4,105,0,23,11,5])
    with ordinality f(k,n) join game.opponent o on o.species=f.k order by f.n),closed=true where not closed;
 insert into game.reward(user_id,run_id,seq,amount,job_pt,xp,outcome)
 select game.uid(),(d->>'run_id')::uuid,n,gold,pt,0,outcome
 from (values (1,16,1,null),(2,0,0,null),(3,0,0,'fled'),(4,80,1,'win'),
              (5,0,0,'loss'),(6,0,1,'win'),(7,100,1,'win'),(8,0,1,null),(9,26500,1,'win')) q(n,gold,pt,outcome);
 delete from game.journey;
end $$;
\ir ../../supabase/migrations/20261226000000_monster_bestiary.sql
do $$begin
 assert (select array_agg(species order by species) from game.bestiary_defeat)=array[1,11,23];
 assert (select defeats=2 and specimen->>'gold'='80' from game.bestiary_defeat where species=1);
 assert (public.bestiary()#>>'{sections,0,defeated}')::int=1;
 raise notice 'OK: prior wins and last specimen restored without retired, peaceful, old character, lost or fled entries';
end $$;
rollback to old_book;
