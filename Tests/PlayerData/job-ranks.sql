-- Exercise the four thresholds and the persisted totals of a returning player.
savepoint ranks;
do $$
declare boundary record;
begin
 for boundary in select * from (values
    (0,1,100,'剣士'), (99,1,1,'剣士'), (100,2,400,'熟練剣士'),
    (499,2,1,'熟練剣士'), (500,3,2500,'剣豪'), (1500,3,1500,'剣豪'),
    (2999,3,1,'剣豪'), (3000,4,12000,'剣聖'), (9999,4,5001,'剣聖'),
    (14999,4,1,'剣聖'), (15000,5,0,'剣神'), (15001,5,0,'剣神'), (2147483647,5,0,'剣神')
 ) b(pt,lv,remaining,title) loop
   assert game.job_info(1,boundary.pt)=jsonb_build_object('job_level',boundary.lv,
     'job_name',boundary.title,'job_next',boundary.remaining);
   assert game.job_info(0,boundary.pt)=jsonb_build_object('job_level',boundary.lv,
     'job_name','見習い戦士','job_next',boundary.remaining);
 end loop;
 assert game.job_info(2,499)->>'job_name'='熟練シーフ';
 assert game.job_info(2,500) @> '{"job_level":3,"job_name":"忍者"}';
 assert game.job_info(2,3000) @> '{"job_level":4,"job_name":"アサシン"}';
 assert game.job_info(2,15000) @> '{"job_level":5,"job_name":"アサシンクロス"}';
end $$;

select set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000052',true);
set local role authenticated;
do $$declare r jsonb;
begin
 r:=public.register(gen_random_uuid(),0,'アルト',1,1,1,true);
 assert r @> '{"job_level":1,"job_name":"見習い戦士","job_next":100}';
 assert public.load() @> '{"job_level":1,"job_name":"見習い戦士","job_next":100}';
end $$;
reset role;
insert into game.training(user_id,job,earned,spent,learned) values
 (game.uid(),0,110,110,array[5,6]),(game.uid(),1,14999,0,'{}');
update game.account set job=1,experience=9900 where user_id=game.uid();
create or replace function game.issue_seeds() returns int[]
language sql volatile set search_path='' as $$ select array_fill(2,array[10]) $$;
set local role authenticated;
do $$declare r jsonb; op uuid:=gen_random_uuid(); slot uuid;
begin
 assert public.load() @> '{"job":1,"job_level":4,"job_name":"剣聖","job_next":1}';
 r:=public.depart(gen_random_uuid(),1,'grassland');
 slot:=(r->>'run_id')::uuid;
 r:=public.settle(op,2,slot,array['S']);
 assert r @> '{"job_gain":1,"job_earned":15000,"job_level":5,"job_name":"剣神","job_next":0}';
 assert r=public.settle(op,2,slot,array['S']);
 r:=public.learn(gen_random_uuid(),3,19);
 assert r @> '{"job_points":14900,"job_earned":15000,"job_level":5,"job_name":"剣神","job_next":0}';
 r:=public.depart(gen_random_uuid(),4,'grassland');
 r:=public.settle(gen_random_uuid(),5,(r->>'run_id')::uuid,array['S']);
 assert r @> '{"job_points":14901,"job_earned":15001,"job_level":5,"job_name":"剣神","job_next":0}';
 assert public.load() @> '{"job_level":5,"job_name":"剣神","job_next":0}';
 raise notice 'OK: job titles, all four thresholds, wins past max rank, spending, retry and reload';
end $$;
reset role;
rollback to ranks;
release savepoint ranks;
