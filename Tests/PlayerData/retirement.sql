-- Keep the previous departure valid through an upgrade, including receipt retries.
savepoint legacy_departure;
select set_config('request.jwt.claim.sub','00000000-0000-0000-0000-00000000da18',true);
insert into game.account(user_id,player_name,allegiance,personal_element,town,hp) values (game.uid(),'旧街道',1,1,'Miolca',1);
insert into game.owned values (game.uid(),'sword',50);
create or replace function game.issue_seeds() returns int[] language sql volatile set search_path='' as $$
 select array_fill((select min(s) from generate_series(1,2000) s, game.opponent e
   where e.species=0 and not game.hero_opens(s,0) and game.replay('',0,0,
     (select w from game.gear w where w.item='sword'),null,null,e,s,1,50,terrain=>90) like 'loss:%'),array[10])
$$;
set local role authenticated;
select set_config('test.old_depart',public.depart('00000000-0000-0000-0000-00000000ab18',0,'bridge')::text,true) is not null;
reset role;
\ir ../../supabase/migrations/20261225180000_encounter_destinations.sql
set local role authenticated;
do $$declare r jsonb; previous jsonb:=current_setting('test.old_depart')::jsonb;
begin
 assert previous=public.depart('00000000-0000-0000-0000-00000000ab18',0,'bridge');
 r:=public.settle(gen_random_uuid(),1,(previous->>'run_id')::uuid,array['']);
 assert r->>'battles'='1' and r->>'hp'='1';
 begin perform public.depart(gen_random_uuid(),2,'bridge'); raise exception 'retired field accepted';
 exception when others then if sqlerrm<>'unknown destination' then raise; end if; end;
 begin perform game.depart(gen_random_uuid(),2,'bridge'); raise exception 'internal retired field accepted';
 exception when others then if sqlerrm<>'unknown destination' then raise; end if; end;
 assert (public.load()->'stamina'->>'current')::int=99;
 r:=public.depart(gen_random_uuid(),2);
 assert r->>'area'='grassland';
 raise notice 'OK: retired bridge, existing settlement and receipt, grassland default';
end $$;
reset role;
rollback to legacy_departure;
