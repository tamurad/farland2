-- The character level is sufficient even before the first job point.
savepoint job_change_level;
set local request.jwt.claim.sub='00000000-0000-0000-0000-00000000bc20';
set local role authenticated;
select public.register(gen_random_uuid(),0,'ユナ',1,1,2,true) is not null;
reset role;
update game.account set experience=4899 where user_id=game.uid();
insert into game.training(user_id,job,earned) values(game.uid(),0,15000);
set local role authenticated;
do $$
declare r jsonb:=public.change_icon(gen_random_uuid(),1,3); j int;
begin
 assert r @> '{"level":49,"job_level":5,"jobs_unlocked":false}',r;
 for j in 0..4 loop
   begin perform public.change_job(gen_random_uuid(),2,j); raise exception 'Lv.49 accepted for %',j;
   exception when others then if sqlerrm<>'job locked' then raise; end if; end;
 end loop;
 assert public.load() @> '{"revision":2,"job":0,"xp":4899}';
end $$;
reset role;
delete from game.training where user_id=game.uid();
update game.account set experience=4900 where user_id=game.uid();
set local role authenticated;
do $$
declare r jsonb:=public.change_icon(gen_random_uuid(),2,2);
begin
 assert r @> '{"level":50,"job_level":1,"job_earned":0,"jobs_unlocked":true}',r;
end $$;
reset role;
do $$
declare j int; rev bigint; r jsonb; op uuid;
begin
 -- Visit all jobs, then retrain in the apprentice job without earning any PT.
 foreach j in array array[1,2,3,4,0,0] loop
   update game.account set experience=4900 where user_id=game.uid() returning revision into strict rev;
   op:=gen_random_uuid();
   set local role authenticated;
   r:=public.change_job(op,rev,j);
   assert r=public.change_job(op,rev,j);
   assert r @> '{"previous_level":50,"level":1,"xp":0,"job_earned":0,"job_level":1,"jobs_unlocked":false}'
     and (r->>'job')::int=j and public.load()->'origin'=r->'origin',r;
   reset role;
 end loop;
 assert not exists(select from game.training where user_id=game.uid());
 raise notice 'OK: Lv.49 locked at maximum job rank, Lv.50 all jobs at 0 PT, retraining and receipt flags';
end $$;
rollback to job_change_level;
