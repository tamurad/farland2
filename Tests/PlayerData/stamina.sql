-- Run by verify.sql. now() is fixed inside the transaction, so tests move stamina_at instead.
savepoint stamina;
select set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000041',true);
create function pg_temp.refused(call text,message text) returns void language plpgsql as $$
begin
 execute call;
 raise exception 'accepted: %',call;
exception when others then if sqlerrm<>message then raise; end if;
end $$;
do $$
declare r jsonb; s jsonb; rev bigint; slot uuid; op uuid:=gen_random_uuid(); before bigint;
begin
 r:=public.register(gen_random_uuid(),0,'スタミナ',1,3,1,true); rev:=(r->>'revision')::bigint;
 s:=public.load()->'stamina';
 assert s @> '{"current":100,"max":100,"next":0,"period":200,"herbs":0,"herb_price":1000000,"item_left":1318}';
 assert (s->>'reset')::int between 1 and 86400;

 -- Ten battles are reserved. One is fought, nine come back.
 r:=public.depart(gen_random_uuid(),rev,'grassland'); slot:=(r->>'run_id')::uuid;
 assert jsonb_array_length(r->'seeds')=10 and public.load()->'stamina'->>'current'='90';
 assert public.load()->'stamina'->>'next'='200';
 -- Nothing is bought or used in the middle of a run.
 perform pg_temp.refused(format('select public.buy_herb(gen_random_uuid(),%s)',rev+1),'active run');
 perform pg_temp.refused(format('select public.use_herb(gen_random_uuid(),%s)',rev+1),'active run');
 update game.run set seeds=array_fill(2,array[10]),opponents=array_fill(game.encounter('grassland',2),array[10]) where id=slot;
 r:=public.settle(gen_random_uuid(),rev+1,slot,array['SS']); rev:=(r->>'revision')::bigint;
 assert r->>'battles'='1' and public.load()->'stamina'->>'current'='99';

 -- A forfeited run returns nothing.
 perform public.depart(gen_random_uuid(),rev,'grassland');
 r:=public.abandon(gen_random_uuid(),rev+1); rev:=(r->>'revision')::bigint;
 assert public.load()->'stamina'->>'current'='89';

 -- The last points buy a shorter run; without any, no sortie starts.
 update game.account set stamina=3,stamina_at=now() where user_id=game.uid();
 r:=public.depart(gen_random_uuid(),rev,'grassland');
 assert jsonb_array_length(r->'seeds')=3 and public.load()->'stamina'->>'current'='0';
 r:=public.abandon(gen_random_uuid(),rev+1); rev:=(r->>'revision')::bigint;
 perform pg_temp.refused(format('select public.depart(gen_random_uuid(),%s,%L)',rev,'grassland'),'no stamina');

 -- One point per 200 seconds. The remainder is kept, and a full tank stops the clock.
 update game.account set stamina_at=now()-interval '199 seconds' where user_id=game.uid();
 assert public.load()->'stamina' @> '{"current":0,"next":1}';
 update game.account set stamina_at=now()-interval '450 seconds' where user_id=game.uid();
 assert public.load()->'stamina' @> '{"current":2,"next":150}';
 update game.account set stamina_at=now()-interval '1 day',stamina=0 where user_id=game.uid();
 assert public.load()->'stamina' @> '{"current":100,"next":0}';
 r:=public.depart(gen_random_uuid(),rev,'grassland');
 assert public.load()->'stamina' @> '{"current":90,"next":200}';
 r:=public.abandon(gen_random_uuid(),rev+1); rev:=(r->>'revision')::bigint;

 -- Each herb of the day costs 100,000 G more. The town's country receives the payment.
 update game.account set gold=2099999,town='Haarlen' where user_id=game.uid();
 select sum(treasury) into before from game.country;
 r:=public.buy_herb(op,rev);
 assert r->>'paid'='1000000' and r->>'gold'='1099999' and r->'stamina'->>'herb_price'='1100000' and r->'stamina'->>'herbs'='1';
 assert public.buy_herb(op,rev)=r and (select sum(treasury) from game.country)=before+1000000;
 rev:=(r->>'revision')::bigint;
 perform pg_temp.refused(format('select public.buy_herb(gen_random_uuid(),%s)',rev),'insufficient');
 update game.account set gold=1100000 where user_id=game.uid();
 r:=public.buy_herb(gen_random_uuid(),rev); rev:=(r->>'revision')::bigint;
 assert r->>'gold'='0' and r->'stamina'->>'herb_price'='1200000';

 -- A herb restores 20, only when all of it fits.
 update game.account set stamina=81,stamina_at=now() where user_id=game.uid();
 perform pg_temp.refused(format('select public.use_herb(gen_random_uuid(),%s)',rev),'stamina full');
 update game.account set stamina=80 where user_id=game.uid();
 r:=public.use_herb(gen_random_uuid(),rev); rev:=(r->>'revision')::bigint;
 assert r->'stamina' @> '{"current":100,"herbs":1,"item_left":1298}';
 -- The day's allowance ends at 1,318, and the sixty-fifth herb is the last that fits.
 update game.account set stamina=0,item_recovery=1299 where user_id=game.uid();
 perform pg_temp.refused(format('select public.use_herb(gen_random_uuid(),%s)',rev),'daily limit');
 update game.account set item_recovery=1298 where user_id=game.uid();
 r:=public.use_herb(gen_random_uuid(),rev); rev:=(r->>'revision')::bigint;
 assert r->'stamina' @> '{"current":20,"herbs":0,"item_left":0}';
 perform pg_temp.refused(format('select public.use_herb(gen_random_uuid(),%s)',rev),'no herb');
 -- A new day restores the price and the allowance, not the stamina.
 update game.account set stamina_day=stamina_day-1 where user_id=game.uid();
 assert public.load()->'stamina' @> '{"current":20,"herb_price":1000000,"item_left":1318}';

 -- Natural recovery, ads and items stay within 2,000 a day.
 assert (select 86400/regen_seconds+250+item_daily=2000 from game.stamina_rule);

 -- The beast raises the cap by 25. Points earned under the old cap are not recounted.
 insert into game.hunt_progress values(game.uid(),'blackhorn',true);
 assert public.load()->'stamina' @> '{"max":125}';
 perform set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000042',true);
 assert public.load() is null and game.stamina() is null;
 raise notice 'OK: stamina, sorties, natural recovery, herbs, daily allowance';
end $$;
-- Changing the device's clock gains nothing: no command accepts a time, an amount or a
-- balance, and the server's own clock is the only one read.
do $$
declare r jsonb; rev bigint; f record;
begin
 for f in select p.proname,p.proargnames,pg_get_function_identity_arguments(p.oid) args from pg_proc p
   where p.pronamespace='public'::regnamespace and p.proname in ('load','depart','settle','abandon','buy_herb','use_herb') loop
  assert f.args !~ '(time|date|interval|double|real|numeric)',f.args;
  assert coalesce(not f.proargnames && array['now','clock','stamina','amount','price','current'],true),f.args;
 end loop;
 perform set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000043',true);
 r:=public.register(gen_random_uuid(),0,'時計',1,3,1,true); rev:=(r->>'revision')::bigint;
 update game.account set stamina=0,stamina_at=now() where user_id=game.uid();
 -- Another time zone or date style on the connection changes neither the points nor the day.
 r:=game.stamina();
 set local timezone='Pacific/Kiritimati';
 assert game.stamina()=r;
 set local timezone='Etc/GMT+12';
 assert game.stamina()=r;
 perform pg_temp.refused(format('select public.depart(gen_random_uuid(),%s,%L)',rev,'grassland'),'no stamina');
 -- A server clock that steps back adds nothing and removes nothing.
 update game.account set stamina=7,stamina_at=now()+interval '1 hour' where user_id=game.uid();
 assert game.stamina()->>'current'='7';
 raise notice 'OK: the device clock cannot restore stamina';
end $$;
-- Players reach stamina through the commands only.
set local role authenticated;
do $$begin
 begin update game.account set stamina=100; raise exception 'direct update'; exception when insufficient_privilege then null; end;
 begin perform game.refresh_stamina(); raise exception 'private function'; exception when insufficient_privilege then null; end;
 begin perform 1 from game.stamina_rule; raise exception 'private table'; exception when insufficient_privilege then null; end;
end $$;
reset role;
rollback to savepoint stamina;
