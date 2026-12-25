-- Run by verify.sql.
savepoint drill;
select set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000042',true);
create function pg_temp.refused(call text,message text) returns void language plpgsql as $$
begin
 execute call;
 raise exception 'accepted: %',call;
exception when others then if sqlerrm<>message then raise; end if;
end $$;
do $$
declare r jsonb; s jsonb; rev bigint; op uuid:=gen_random_uuid(); slot uuid; high game.stats; foe game.opponent;
begin
 r:=public.register(gen_random_uuid(),0,'鍛錬',1,3,1,true); rev:=(r->>'revision')::bigint;
 assert public.load()->'caps'='{"hp":1500,"mp":800,"attack":200,"defense":200,"speed":200,"intelligence":200,"faith":200,"mystery":200}';
 perform pg_temp.refused(format('select public.drill(gen_random_uuid(),%s)',rev),'insufficient job points');
 insert into game.training(user_id,job,earned) values(game.uid(),0,250);
 r:=public.drill(op,rev);
 assert r @> '{"cost":100,"job_points":150,"job_earned":250,"job_level":2,"job_name":"見習い戦士","job_next":250,"hp":90,
   "caps":{"hp":1516,"mp":805,"attack":202,"defense":201,"speed":201,"intelligence":200,"faith":200,"mystery":200}}';
 assert r=public.drill(op,rev) and public.load()->'training'#>>'{0,spent}'='100';
 rev:=rev+1;
 r:=public.drill(gen_random_uuid(),rev); rev:=rev+1;
 assert r @> '{"cost":100,"job_points":50}';
 perform pg_temp.refused(format('select public.drill(gen_random_uuid(),%s)',rev),'insufficient job points');

 -- A levelled stat stops at its cap, in the inn, in battle and at a career change.
 high:=row(1490,790,199,195,190,199,199,199)::game.stats;
 update game.account set job=1,experience=9900,origin=high,caps=game.first_caps(),hp=1500,mp=800 where user_id=game.uid();
 perform pg_temp.refused('update game.account set hp=1501 where user_id=game.uid()',
   'new row for relation "account" violates check constraint "account_hp_range"');
 assert game.natural_stats(1,9900,game.fit_origin(1,9900,high,game.first_caps()))=game.first_caps();
 assert game.fit_origin(1,0,high,game.first_caps())=high;
 update game.account set hp=1400,gold=1000000 where user_id=game.uid();
 r:=public.rest(gen_random_uuid(),rev); rev:=rev+1;
 assert r @> '{"hp":1500,"mp":800,"camped":false,"paid":5}';
 r:=public.depart(gen_random_uuid(),rev,'grassland'); slot:=(r->>'run_id')::uuid; rev:=rev+1;
 perform pg_temp.refused(format('select public.drill(gen_random_uuid(),%s)',rev),'active run');
 foe:=game.encounter('grassland',2);
 update game.run set seeds=array_fill(2,array[10]),opponents=array_fill(foe,array[10]) where id=slot;
 r:=public.settle(gen_random_uuid(),rev,slot,array['S']); rev:=rev+1;
 assert (r->>'hp')::int<=1500 and r->>'battles'='1';
 r:=public.change_job(gen_random_uuid(),rev,1); rev:=rev+1;
 assert (r#>>'{origin,attack}')::int=least(200,200*(r#>>'{inheritance_rates,2}')::int/3000+52);

 -- The last caps cost most, never pass the limit, and then refuse further points.
 update game.account set caps=row(4999,2500,499,500,500,499,500,500)::game.stats where user_id=game.uid();
 insert into game.training(user_id,job,earned) values(game.uid(),1,1000000) on conflict(user_id,job) do update set earned=1000000,spent=0;
 r:=public.drill(gen_random_uuid(),rev); rev:=rev+1;
 assert r @> '{"cost":6546,"caps":{"hp":5000,"attack":500,"intelligence":499}}';
 perform pg_temp.refused(format('select public.drill(gen_random_uuid(),%s)',rev),'cap reached');
 raise notice 'OK: drill cost, gain, retry, caps in battle, inn and career change, and the final limit';
end $$;
set local role authenticated;
do $$begin
 begin perform game.first_caps(); raise exception 'private rule exposed';
 exception when insufficient_privilege then null; end;
 begin update game.account set caps=null; raise exception 'client set its caps';
 exception when insufficient_privilege then null; end;
end $$;
reset role;
rollback to savepoint drill;
