-- A deterministic ten-battle sortie for each field. All UI samples below
-- are produced by the same RPCs as the game, never from a real account.
savepoint bestiary_cases;
set local request.jwt.claim.sub='00000000-0000-0000-0000-00000000bb01';
create or replace function game.luck() returns float8 language sql volatile set search_path='' as $$select .8::float8$$;
create or replace function game.issue_seeds() returns int[] language sql volatile set search_path='' as $$
 select array(select 212508500*i+1643 from generate_series(0,9) i)
$$;
create or replace function game.hero_opens(seed int,bonus int) returns boolean language sql immutable set search_path='' as $$select true$$;
update game.gear set power=5000,hit=1000 where item='sword';
insert into game.account(user_id,player_name,allegiance,personal_element,guide_version,pending_lessons)
 values(game.uid(),'蒼の剣士',3,3,5,0);
insert into game.owned values(game.uid(),'sword',50);
insert into game.hunt_progress values(game.uid(),'blackhorn',true);
create temp table book_samples(key text primary key, data jsonb);
grant insert on book_samples to authenticated;
do $$begin
 assert not has_table_privilege('authenticated','game.bestiary_defeat','insert');
 assert not has_table_privilege('authenticated','game.bestiary_claim','delete');
 assert not has_function_privilege('authenticated','game.record_defeat()','execute');
 assert not has_function_privilege('anon','public.claim_bestiary(uuid,bigint,text)','execute');
 assert not has_function_privilege('anon','public.bestiary()','execute');
 assert (select count(*)=63 from game.bestiary_species);
 assert not exists(select from game.opponent o left join game.bestiary_species b using(species)
     where (o.mechanic in ('dance','boxes','visit') or o.species=0)<>(b.species is null));
 assert not exists(select from game.bestiary_species b join game.bestiary_section s on b.section=s.id
   where s.area is not null and b.species<>game.draw(s.area,(b.species-case s.area when 'sanctuary' then 24 when 'mine' then 13 else 1 end)*212508500+1));
end $$;
set local role authenticated;
do $$declare d jsonb; paid jsonb; book jsonb; op uuid; slot uuid;
begin
 book:=public.bestiary();
 assert (book#>'{sections,0}') @> '{"total":10,"defeated":0,"prize":"滋養草","power":20,"claimed":false}';
 assert (book#>'{sections,1}') @> '{"total":10,"defeated":0,"prize":"霊気の丹","power":50,"claimed":false}';
 assert (book#>'{sections,2}') @> '{"id":"sanctuary","total":10,"defeated":0,"prize":"霊気の丹","quantity":2,"power":50}';
 assert (book#>'{sections,3}') @> '{"total":2,"defeated":0}';
 assert (book#>'{sections,0,entries,0}')='{"defeats":0,"species":1,"guise":1}'::jsonb;
 begin perform public.claim_bestiary(gen_random_uuid(),0,'rare'); raise exception 'non-field prize';
 exception when others then if sqlerrm<>'incomplete bestiary' then raise; end if; end;
 d:=public.depart(gen_random_uuid(),0);
 slot:=(d->>'run_id')::uuid;
 assert public.bestiary()=book;
 begin perform public.settle(gen_random_uuid(),1,slot,array['V']); raise exception 'forged defeat';
 exception when others then if sqlerrm<>'invalid combat' then raise; end if; end;
 assert public.bestiary()=book;
 op:=gen_random_uuid();
 paid:=public.settle(op,1,slot,array_fill('S'::text,array[9]));
 assert paid=public.settle(op,1,slot,array_fill('S'::text,array[9]));
 book:=public.bestiary();
 assert (book#>'{sections,0}') @> '{"defeated":9,"total":10}';
 assert book#>>'{sections,0,entries,0,foe,name}'='スライム';
 assert book#>>'{sections,0,entries,0,defeats}'='1';
 assert book#>'{sections,0,entries,9,foe}' is null;
 assert public.load()->>'bestiary_ready'='false';
 insert into book_samples values('partial',book),('before',public.load());
 begin perform public.claim_bestiary(gen_random_uuid(),2,'grassland'); raise exception 'early reward';
 exception when others then if sqlerrm<>'incomplete bestiary' then raise; end if; end;
 d:=public.depart(gen_random_uuid(),2);
 assert d#>>'{battles,0,foe,species}'='10';
 perform public.settle(gen_random_uuid(),3,(d->>'run_id')::uuid,array['S']);
 assert public.load()->>'bestiary_ready'='true';
 d:=public.depart(gen_random_uuid(),4,'mine');
 begin perform public.claim_bestiary(gen_random_uuid(),5,'grassland'); raise exception 'claim in flight';
 exception when others then if sqlerrm<>'active run' then raise; end if; end;
 perform public.settle(gen_random_uuid(),5,(d->>'run_id')::uuid,array_fill('S'::text,array[10]));
 book:=public.bestiary();
 assert book#>>'{sections,0,defeated}'='10' and book#>>'{sections,1,defeated}'='10';
 assert book#>>'{sections,3,defeated}'='0' and book#>>'{sections,4,defeated}'='0';
 assert public.load()#>>'{journey,battle_count}'='20';
 raise notice 'OK: two fields unlocked by ten distinct species each, without any rares or quest targets';
end $$;
reset role;

-- The same two rare IDs have a single shared record. A guardian using
-- the wolf's appearance does not inflate that species' defeat count.
create or replace function game.issue_seeds() returns int[] language sql volatile set search_path='' as $$
 select array[95,99,1643,2,3,4,5,6,7,8]
$$;
do $$declare d jsonb; book jsonb; rev int:=6; place_ text;
begin
 foreach place_ in array array['grassland','mine'] loop
   update game.journey set pending=null;
   d:=public.depart(gen_random_uuid(),rev,place_);
   perform public.settle(gen_random_uuid(),rev+1,(d->>'run_id')::uuid,array['S','S']);
   rev:=rev+2;
 end loop;
 foreach place_ in array array['forest','fairy','veteran','desert'] loop
   update game.journey set pending=null,path=jsonb_populate_record(game.empty_trail(),jsonb_build_object('destination',place_));
   d:=public.depart(gen_random_uuid(),rev);
   perform public.settle(gen_random_uuid(),rev+1,(d->>'run_id')::uuid,array[case when place_='fairy' then 'V' else 'S' end]);
   rev:=rev+2;
 end loop;
 book:=public.bestiary();
 assert book#>>'{sections,3,defeated}'='2' and book#>>'{sections,3,entries,1,defeats}'='2';
 assert book#>>'{sections,3,entries,0,place}'='蒼晶の坑道';
 assert book#>>'{sections,0,entries,8,defeats}'='1';
 assert book#>>'{sections,5,defeated}'='2' and book#>>'{sections,6,defeated}'='1';
 assert public.load()#>>'{journey,battle_count}'='27';
 insert into book_samples values('completed',book);
end $$;
update game.account set stamina=125,stamina_at=now();
insert into book_samples values ('ready',public.load());
set local role authenticated;
do $$declare herb jsonb; pill jsonb; op uuid:=gen_random_uuid();
begin
 begin perform public.claim_bestiary(gen_random_uuid(),17,'grassland'); raise exception 'stale claim';
 exception when others then if sqlerrm<>'stale revision' then raise; end if; end;
 herb:=public.claim_bestiary(op,18,'grassland');
 assert herb=public.claim_bestiary(op,18,'grassland');
 assert herb->'stamina' @> '{"current":125,"herbs":1,"pills":0,"herb_price":1000000}';
 assert herb->>'bestiary_ready'='true' and public.bestiary()#>>'{sections,0,claimed}'='true';
 begin perform public.claim_bestiary(op,18,'mine'); raise exception 'reused id';
 exception when others then if sqlerrm<>'operation conflict' then raise; end if; end;
 begin perform public.claim_bestiary(gen_random_uuid(),19,'grassland'); raise exception 'duplicate herb';
 exception when others then if sqlerrm<>'already claimed' then raise; end if; end;
 insert into book_samples values('afterHerb',public.load());
 op:=gen_random_uuid();
 pill:=public.claim_bestiary(op,19,'mine');
 assert pill=public.claim_bestiary(op,19,'mine');
 assert pill->'stamina' @> '{"current":125,"herbs":1,"pills":1,"pill_power":50}';
 assert pill->>'bestiary_ready'='false' and public.load()->>'bestiary_ready'='false';
 begin perform public.claim_bestiary(gen_random_uuid(),20,'mine'); raise exception 'duplicate pill';
 exception when others then if sqlerrm<>'already claimed' then raise; end if; end;
 begin perform public.use_pill(gen_random_uuid(),20); raise exception 'pill wasted at cap';
 exception when others then if sqlerrm<>'stamina full' then raise; end if; end;
 insert into book_samples values('herb',herb),('pill',pill),('claimed',public.bestiary()),('full',public.load());
end $$;
reset role;
update game.account set stamina=55,item_recovery=1269;
do $$begin
 begin perform public.use_pill(gen_random_uuid(),20); raise exception 'daily limit bypassed';
 exception when others then if sqlerrm<>'daily limit' then raise; end if; end;
 assert public.load()#>>'{stamina,pills}'='1';
end $$;
update game.account set item_recovery=1248;
insert into book_samples values('rest',public.load());
set local role authenticated;
do $$declare r jsonb; op uuid:=gen_random_uuid();
begin
 r:=public.use_pill(op,20);
 assert r=public.use_pill(op,20) and r->'stamina' @> '{"current":105,"pills":0,"herbs":1,"item_left":20}';
 insert into book_samples values('used',r),('afterUse',public.load());
 begin perform public.use_pill(gen_random_uuid(),21); raise exception 'no item consumed';
 exception when others then if sqlerrm<>'no pill' then raise; end if; end;
 r:=public.use_herb(gen_random_uuid(),21);
 assert r->'stamina' @> '{"current":125,"pills":0,"herbs":0,"item_left":0}';
 raise notice 'OK: idempotent field rewards, recovery cap, same daily budget and no duplicate consumption';
end $$;
reset role;
set local request.jwt.claim.sub='00000000-0000-0000-0000-00000000bb02';
insert into game.account(user_id) values(game.uid());
set local role authenticated;
do $$begin
 assert public.bestiary()#>>'{sections,1,defeated}'='0' and public.load()->>'bestiary_ready'='false';
 begin perform public.claim_bestiary(gen_random_uuid(),0,'mine'); raise exception 'another player claimed';
 exception when others then if sqlerrm<>'incomplete bestiary' then raise; end if; end;
end $$;
reset role;
set local request.jwt.claim.sub='00000000-0000-0000-0000-00000000bb01';
do $$declare op uuid:=gen_random_uuid();
begin
 insert into game.restart_grant values(game.uid(),22,op,now()+interval '1 hour');
 perform public.register(op,22,'別の旅',1,1,0,true);
 assert not exists(select from game.bestiary_defeat where user_id=game.uid());
 assert not exists(select from game.bestiary_claim where user_id=game.uid());
 assert public.load()#>>'{journey,battle_count}'='0';
 raise notice 'OK: one adventure per book, private to the signed-in player';
end $$;
\if :{?fixtures}
\pset format unaligned
\pset tuples_only on
\o Logs/bestiary.json
select jsonb_object_agg(key,data::text) from book_samples;
\o
\pset tuples_only off
\pset format aligned
\endif
rollback to bestiary_cases;
