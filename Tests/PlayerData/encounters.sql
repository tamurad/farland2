-- Fixed draws only inside this rollback-only test database.
savepoint exploration;
set local request.jwt.claim.sub = '00000000-0000-0000-0000-000000000001';
insert into game.account(user_id) values(game.uid());
insert into game.owned values(game.uid(),'sword',50);

create or replace function game.luck() returns float8 language sql volatile set search_path='' as $$
 select coalesce(nullif(current_setting('test.roll',true),'')::float8,.8::float8)
$$;
create or replace function game.issue_seeds() returns int[] language sql volatile set search_path='' as $$
 select array_fill(1643,array[10])
$$;
update game.gear set power=5000 where item='sword';
insert into game.journey(user_id) values(game.uid());
-- Force the same two field tickets through every destination, including
-- chained locations and phantoms. They must never borrow the shared rare art.
do $$declare f game.field_pool; loc game.place; s game.trail; a game.account; c jsonb; seed_ int; n int:=0;
begin
 select * into strict a from game.account;
 for f in select * from game.field_pool loop
   foreach seed_ in array array[95,99] loop
     s:=game.empty_trail();
     c:=game.plan_turn(s,f.area,seed_,1,a);
     assert c#>>'{card,site}' is null;
     assert (c#>>'{enemy,species}')::int=case seed_ when 95 then 11 else 12 end;
     for loc in select * from game.place loop
       s.destination:=loc.id;
       c:=game.plan_turn(s,f.area,seed_,1,a);
       assert c#>>'{card,site}'=loc.id and (c#>>'{enemy,species}')::int=loc.species;
       assert (c#>>'{enemy,species}')::int not in (11,12) and (c#>>'{enemy,guise}')::int not in (11,12);
       assert not (c#>>'{card,gilded}')::boolean;
       n:=n+1;
     end loop;
   end loop;
 end loop;
 assert n=258;
 assert not has_function_privilege('authenticated','game.advance_meter(game.trail,jsonb,integer,game.explore_rule)','execute');
 begin
   update game.place set species=11 where id='forest';
   raise exception 'site accepted a field rare';
 exception when check_violation then null; end;
 begin
   update game.opponent set guise=12 where species=114;
   raise exception 'site accepted a field rare appearance';
 exception when check_violation then null; end;
 raise notice 'OK: % field/site/ticket combinations and regular field rares',n;
end $$;

-- Repeated use of either the same RPC or the same departure must not roll
-- a new reward. At the pity limit a pending tower floor remains intact.
savepoint retry_sky;
create or replace function game.issue_seeds() returns int[] language sql volatile set search_path='' as $$
 select array_fill(2,array[10])
$$;
do $$declare d jsonb; again jsonb; op uuid:=gen_random_uuid(); settled jsonb; s game.trail;
begin
 s:=game.empty_trail();
 s.destination:='tower'; s.floor:=3; s.source:='tower'; s.pity:=30000;
 update game.journey set path=s;
 d:=public.depart(op,0,'grassland');
 assert d=public.depart(op,0,'grassland');
 assert d->'battles'->0->>'site'='sky' and d->'battles'->0->>'forced'='true';
 assert (select stamina=90 from game.account);
 perform public.abandon(gen_random_uuid(),1);
 assert (select stamina=90 and hp=1 from game.account);
 assert (select count(*)=0 from game.relic);
 again:=public.depart(gen_random_uuid(),2,'grassland');
 assert again->'battles'=d->'battles' and again->'seeds'=d->'seeds';
 settled:=public.settle(gen_random_uuid(),3,(again->>'run_id')::uuid,array['F']);
 assert settled->>'reward'='0' and jsonb_array_length(settled->'drops')=0;
 assert (select (path).destination='tower' and (path).retry_sky='sky' and (path).pity=30000 from game.journey);
 update game.account set hp=90;
 again:=public.depart(gen_random_uuid(),4,'grassland');
 assert again->'battles'->0->>'site'='sky';
 op:=gen_random_uuid();
 settled:=public.settle(op,5,(again->>'run_id')::uuid,array['S']);
 assert settled=public.settle(op,5,(again->>'run_id')::uuid,array['S']);
 assert jsonb_array_length(settled->'drops')=1;
 assert (select count(*)=1 from game.relic);
 assert (select stamina=88 from game.account);
 assert (select (path).destination='tower' and (path).floor=3 and (path).pity=0 from game.journey);
 d:=public.depart(gen_random_uuid(),6,'grassland');
 assert d->'battles'->0->>'site'='tower' and d->'battles'->0->>'floor'='3';
 raise notice 'OK: ceiling, abandon, locked sky, escape, one chest and interrupted floor';
end $$;
rollback to retry_sky;


savepoint choices;
do $$declare
 s game.trail; d jsonb; c jsonb; res jsonb; op uuid; choice text; choice_index text; next_ text; cash bigint; rev int:=0;
begin
 s:=game.empty_trail(); s.destination:='tower'; s.floor:=1;
 update game.journey set path=s;
 for i in 1..5 loop
   d:=public.depart(gen_random_uuid(),rev,'grassland'); rev:=rev+1;
   c:=d->'battles'->0;
   assert c->>'site'='tower' and (c->>'floor')::int=i;
   res:=public.settle(gen_random_uuid(),rev,(d->>'run_id')::uuid,array['S']); rev:=rev+1;
   assert (res->>'job_gain')::int=(array[5,10,15,20,50])[i];
   if i<5 then
     assert public.load()->'journey'->>'prompt'='tower';
     assert not (public.load()->'journey' ? 'answer');
     begin
       perform public.depart(gen_random_uuid(),rev,'grassland');
       raise exception 'skipped a decision';
     exception when others then if sqlerrm<>'pending exploration choice' then raise; end if; end;
     select (path).answer into choice from game.journey;
     op:=gen_random_uuid();
     res:=public.explore(op,rev,'tower',choice);
     assert res=public.explore(op,rev,'tower',choice) and res->>'prize'='climb';
     rev:=rev+1;
   end if;
 end loop;
 assert (select tower from game.journey) and (game.stamina_now()).cap=125;
 assert (select earned=100 from game.training);
 foreach choice in array array['gold','jewels','key','empty'] loop
   s:=game.empty_trail(); s.destination:='goddess';
   update game.journey set path=s;
   d:=public.depart(gen_random_uuid(),rev,'grassland'); rev:=rev+1;
   res:=public.settle(gen_random_uuid(),rev,(d->>'run_id')::uuid,array['V']); rev:=rev+1;
   assert res->'journey'->>'prompt'='box';
   assert not (public.load()->'journey' ?| array['key_target','boxes']);
   select (path).key_target, array_position((path).boxes,choice)::text into next_,choice_index from game.journey;
   select gold into cash from game.account;
   op:=gen_random_uuid();
   res:=public.explore(op,rev,'box',choice_index);
   assert res=public.explore(op,rev,'box',choice_index) and res->>'prize'=choice;
   rev:=rev+1;
   assert (select gold=cash+case when choice='gold' then 1600000 else 0 end from game.account);
   assert (res->>'jewels')::int=(case when choice='jewels' then 20 else 0 end);
   if choice='key' then
     assert res->'journey'->>'destination'=next_ and exists(select 1 from game.key_route where site=next_);
   else
     assert res->'journey'->>'destination'='';
   end if;
   begin
    perform public.explore(gen_random_uuid(),rev,'box','2');
    raise exception 'second chest';
   exception when others then if sqlerrm<>'invalid exploration choice' then raise; end if; end;
 end loop;
 raise notice 'OK: five tower floors, private answers, four goddess prizes and locked choices';
end $$;
rollback to choices;


savepoint rushes;
do $$declare
 s game.trail; after_ game.trail; r game.explore_rule; d jsonb; c jsonb; a game.account;
begin
 select * into strict r from game.explore_rule;
 select * into strict a from game.account;
 s:=game.empty_trail(); s.gauge:=99;
 d:=game.plan_turn(s,'grassland',1643,1,a);
 after_:=jsonb_populate_record(null::game.trail,d->'won');
 assert after_.gauge=0 and after_.boost=10;
 s:=after_; s.destination:='tower'; s.floor:=2;
 d:=game.plan_turn(s,'grassland',1643,1,a);
 assert d->'won'->>'boost'='10';
 s:=game.empty_trail(); s.destination:='spring'; s.boost:=4; s.blessing:=2; s.rush:='gold'; s.turns:=7;
 d:=game.plan_turn(s,'mine',1643,2,a);
 s:=jsonb_populate_record(null::game.trail,d->'won');
 assert s.tries=20 and s.turns=6 and s.blessing=0 and s.boost=4;
 d:=game.plan_turn(s,'mine',1643,2,a);
 assert d->'card'->>'amount' is null and d->'won'->>'turns'='6' and d->'won'->>'tries'='19';
 perform set_config('test.roll','0.001',true);
 d:=game.plan_turn(s,'mine',1643,2,a);
 c:=d->'card';
 assert c->>'site'='lake' and c->>'chance_hit'='true' and c->>'chance_length'='20';
 assert c->>'jewels'='200' and c->>'shift'='10' and d->'won'->>'turns'='6';
 assert d->'lost'->>'tries'='0' and d->'lost'->>'destination'='';
 s:=game.empty_trail(); s.destination:='hill'; s.shift:=10; s.rush:='crimson'; s.turns:=1; s.queue:='{gold}';
 d:=game.plan_turn(s,'grassland',1643,1,a); c:=d->'card';
 assert c->>'tier'='3' and c->>'amount'='20' and c->>'jewels'='70';
 assert d->'won'->>'turns'='0' and d->'lost'->>'extension'='crimson';
 s:=jsonb_populate_record(null::game.trail,d->'lost');
 d:=game.plan_turn(s,'mine',1643,2,a); c:=d->'card';
 assert c->>'rush'='gold' and c->>'turns'='10' and (c->>'amount')::int>=800000;
 assert (c->>'gold')::int=(d->'enemy'->>'gold')::int+(c->>'bonus')::int+(c->>'amount')::int;
 perform set_config('test.roll','0.056',true);
 assert game.rush_roll('crimson')->>'tier'='2';
 assert game.jewel_shift('lake')=3 and game.jewel_shift('abyss')=1;
 s:=game.empty_trail(); s.boost:=1;
 d:=game.plan_turn(s,'mine',1643,2,a);
 assert d->'card'->>'promoted'='true' and d->'won'->>'turns'='10' and d->'lost'->>'turns'='0';
 perform set_config('test.roll','0.8',true);
 s:=game.empty_trail(); s.dry:=r.forest_limit-1;
 d:=game.plan_turn(s,'mine',1643,2,a);
 assert d->'card'->>'site'='forest' and d->'won'->>'dry'='0';
 s:=game.empty_trail(); s.destination:='falls'; a.caps:=game.last_caps();
 d:=game.plan_turn(s,'grassland',1643,1,a);
 assert d->'card'->>'jewels'='50' and d->'enemy'->>'job_points'='0';
 s:=game.empty_trail(); s.chance:='sky'; s.tries:=1;
 perform set_config('test.roll','0.07',true);
 d:=game.plan_turn(s,'mine',1643,2,a);
 assert d->'card'->>'ruin'='true' and d->'won'->>'destination'='forge';
 perform set_config('test.roll','0.001',true);
 d:=game.plan_turn(s,'mine',1643,2,a);
 assert d->'card'->>'site'='izayoi' and d->'lost'->>'destination'='izayoi';
 assert d->'lost'->>'tries'='0';
 assert game.open_chest('SR')->>'rank'='UR';
 raise notice 'OK: boost, blessings, queues, chance interruption, bonuses, shifts, promotion, ruins and rare sky';
end $$;
rollback to rushes;


savepoint ad_limits;
do $$declare s game.trail; rev int:=0; op uuid; reply jsonb; k int;
begin
 update game.account set stamina=0;
 assert not has_table_privilege('authenticated','game.ad_event','insert')
     and not has_function_privilege('authenticated','game.award_relic(text,text)','execute');
 begin
   perform public.explore(gen_random_uuid(),rev,'ad','stamina');
   raise exception 'unverified ad';
 exception when others then if sqlerrm<>'no verified ad' then raise; end if; end;
 for k in 1..5 loop
   insert into game.ad_event(provider_id,user_id,benefit) values('s'||k,game.uid(),'stamina');
   op:=gen_random_uuid();
   reply:=public.explore(op,rev,'ad','stamina');
   assert reply=public.explore(op,rev,'ad','stamina');
   rev:=rev+1;
   assert (select stamina=50 from game.account);
   update game.account set stamina=0;
 end loop;
 assert game.ad_left('stamina')=0;
 insert into game.ad_event(provider_id,user_id,benefit) values('extra',game.uid(),'stamina');
 begin
   perform public.explore(gen_random_uuid(),rev,'ad','stamina');
   raise exception 'daily quota';
 exception when others then if sqlerrm<>'invalid exploration choice' then raise; end if; end;
 for k in 1..3 loop
   s:=game.empty_trail(); s.extension:='gold'; update game.journey set path=s;
   insert into game.ad_event(provider_id,user_id,benefit) values('r'||k,game.uid(),'extend');
   reply:=public.explore(gen_random_uuid(),rev,'ad','extend'); rev:=rev+1;
   assert reply->'journey'->>'turns'='5' and reply->'journey'->>'extended'='true';
   s:=jsonb_populate_record(null::game.trail,reply->'journey');
   s.turns:=1;
   s:=game.advance(s,'{"gauge_gain":1,"floor":0}',true,(select r from game.explore_rule r));
   assert s.extension='';
 end loop;
 assert game.ad_left('extend')=0;
 raise notice 'OK: verified impression, one-time receipt, five recoveries and three non-repeatable extensions';
end $$;
rollback to ad_limits;


savepoint workshop;
do $$declare
 main text; one_ uuid; two_ uuid; three_ uuid; cost bigint; res jsonb; before_ int; op uuid;
 silver text; rival text; red text; snap jsonb;
begin
 update game.account set gold=3000000000;
 update game.journey set stones=1;
 main:=game.award_relic('R-01','sky')->>'id';
 one_:=(game.award_relic('R-02','sky')->>'id')::uuid;
 two_:=(game.award_relic('R-06','sky')->>'id')::uuid;
 three_:=(game.award_relic('R-08','sky')->>'id')::uuid;
 silver:=game.award_relic('SR-03','sky')->>'id';
 rival:=game.award_relic('SR-04','sky')->>'id';
 red:=game.award_relic('UR-02','sky')->>'id';
 perform public.artifact(gen_random_uuid(),0,'lock',one_::text,'{}');
 begin
    perform public.artifact(gen_random_uuid(),1,'upgrade',main,array[one_]);
    raise exception 'locked';
 exception when others then if sqlerrm<>'invalid materials' then raise; end if; end;
 perform public.artifact(gen_random_uuid(),1,'unlock',one_::text,'{}');
 begin
    perform public.artifact(gen_random_uuid(),2,'upgrade',main,array[two_]);
    raise exception 'wrong slot';
 exception when others then if sqlerrm<>'invalid materials' then raise; end if; end;
 begin
    perform public.artifact(gen_random_uuid(),2,'exchange','R-02',array[one_,one_,three_]);
    raise exception 'duplicates';
 exception when others then if sqlerrm<>'invalid materials' then raise; end if; end;
 before_:=(game.forged('R-01',0)).power;
 op:=gen_random_uuid();
 res:=public.artifact(op,2,'upgrade',main,array[one_]);
 assert res=public.artifact(op,2,'upgrade',main,array[one_]);
 assert (res->'item'->>'power')::int=round(before_*1.03) and not exists(select from game.relic where id=one_);
 assert (select gold=2995000000 from game.account);
 perform public.artifact(gen_random_uuid(),3,'wear',main,'{}');
 assert (game.battle_gear('weapon',null,1)).name=(res->'item'->>'name');
 begin
    perform public.artifact(gen_random_uuid(),4,'melt',main,'{}');
    raise exception 'worn';
 exception when others then if sqlerrm<>'protected relic' then raise; end if; end;
 perform public.equip(gen_random_uuid(),4,'weapon','sword');
 assert not exists(select 1 from game.relic where worn is not null);
 perform public.artifact(gen_random_uuid(),5,'stone',red,'{}');
 assert (select stage=1 from game.relic where id=red::uuid) and (select stones=0 from game.journey);
 perform public.artifact(gen_random_uuid(),6,'upgrade',silver,array[rival::uuid]);
 assert (select stage=1 from game.relic where id=silver::uuid);
 assert (select gold=2990000000 from game.account);
 one_:=(game.award_relic('R-02','sky')->>'id')::uuid;
 res:=public.artifact(gen_random_uuid(),7,'exchange','R-10',array[one_,two_,three_]);
 assert res->'item'->>'code'='R-10';
 perform public.artifact(gen_random_uuid(),8,'donate',res->'item'->>'id','{}');
 perform public.artifact(gen_random_uuid(),9,'cosmetic','R-10','{}');
 assert public.load()->'journey'->>'tint'='R-10';
 perform public.artifact(gen_random_uuid(),10,'melt',main,'{}');
 assert public.load()->'journey'->>'keys'='5';
 res:=public.explore(gen_random_uuid(),11,'key','crimson');
 assert res->'journey'->>'keys'='4' and res->'journey'->>'from_key'='true';
 assert (select count(*)=2 from game.relic);
 insert into game.owned values(game.uid(),'knife',70);
 perform public.sell(gen_random_uuid(),12,'knife');
 assert (public.load()->>'gold')::bigint=2990000035;
 raise notice 'OK: 64-bit Gold, guards, gear overlay, enhancement, stones, exchange, dedication and keys';
end $$;
rollback to workshop;


savepoint witch_offer;
do $$declare item_ text; choice uuid; cost int; d jsonb; price_ int;
begin
 update game.account set gold=50000000,player_name='星の剣士',allegiance=1,personal_element=1,town='Haarlen';
 perform set_config('test.roll','0.001',true);
 d:=public.depart(gen_random_uuid(),0,'grassland');
 assert d->'battles'->0->>'witch'='true';
 perform public.settle(gen_random_uuid(),1,(d->>'run_id')::uuid,array['S']);
 select o.id,o.item,c.cost,o.price into strict choice,item_,cost,price_
   from game.offer o join game.catalog c using(item)
  where c.shop='storefront' and o.expires=now()+interval '24 hours';
 assert price_=cost::bigint*7/10;
 perform public.explore(gen_random_uuid(),2,'witch',choice::text);
 assert (select gold=50000000+(select amount from game.reward)-price_ from game.account);
 assert (select paid=price_ from game.owned where item=item_);
 insert into game.offer(user_id,item,price,expires) values(game.uid(),item_,price_,now()-interval '1 hour') returning id into choice;
 assert public.load()->'journey'->'offers'='[]'::jsonb;
 begin
   perform public.explore(gen_random_uuid(),3,'witch',choice::text);
   raise exception 'expired';
 exception when others then if sqlerrm<>'expired offer' then raise; end if; end;
 raise notice 'OK: witch offers, 30 percent discount, original price paid and expiry';
end $$;
rollback to witch_offer;


savepoint partial_reuse;
create or replace function game.issue_seeds() returns int[] language sql volatile set search_path='' as $$
 select array[1643,2,3,4,5,6,7,8,9,10]
$$;
do $$declare d jsonb; res jsonb; s game.trail;
begin
 d:=public.depart(gen_random_uuid(),0,'grassland');
 assert jsonb_array_length(d->'seeds')=10;
 res:=public.settle(gen_random_uuid(),1,(d->>'run_id')::uuid,array['S']);
 assert (select jsonb_array_length(pending->'rolls')=9 from game.journey);
 update game.account set stamina=1;
 d:=public.depart(gen_random_uuid(),2,'grassland');
 assert d->'seeds'='[2]'::jsonb and d->>'reserved'='1';
 assert not (d::text like '%reserve_tail%');
 res:=public.settle(gen_random_uuid(),3,(d->>'run_id')::uuid,array['F']);
 assert (select jsonb_array_length(pending->'rolls')=8 and (path).gauge=2 from game.journey);
 update game.account set stamina=8;
 d:=public.depart(gen_random_uuid(),4,'grassland');
 assert d->'seeds'='[3,4,5,6,7,8,9,10]'::jsonb;
 perform public.abandon(gen_random_uuid(),5);
 assert (select jsonb_array_length(pending->'rolls')=8 and (path).gauge=2 from game.journey);
 assert (select stamina=0 from game.account);
 raise notice 'OK: reducing a reservation to a single fight preserves all unused draws';
end $$;
rollback to partial_reuse;

do $$declare d jsonb; res jsonb; c jsonb; p game.place; rev bigint:=0; op uuid; slot uuid; moves text[];
begin
 assert (select count(*)=43 and count(*) filter(where stars=7)=20 from game.place);
 assert (select count(*)=20 and count(distinct id)=20 from game.place where stars=7);
 assert (select count(*)=127 from game.relic_type);
 assert (select count(*)=2 and round(sum(percent))=100 and round(max(percent) filter(where target='spring'))=88 from game.omen_odds
         where source='forest' and color='rainbow' and icon='rabbit');
 assert not exists(select 1 from game.omen_odds where color='rainbow' and not jackpot);
 assert not exists(select 1 from jsonb_array_elements(public.atlas()->'places') v
                   where v->>'stars'='7' and v ?| array['id','story','name','honor','guise']);
 for p in select * from game.place order by position loop
   update game.journey set path=jsonb_populate_record(game.empty_trail(),jsonb_build_object('destination',p.id)),pending=null;
   d:=public.depart(gen_random_uuid(),rev,'grassland'); rev:=rev+1;
   c:=d->'battles'->0; slot:=(d->>'run_id')::uuid;
   assert c->>'site'=p.id and (c->'foe'->>'species')::int=p.species and jsonb_array_length(d->'seeds')=1;
   assert not (d::text ~ '"(answer|key_target|won|lost)"');
   moves:=array[case when p.id='peddler' then 'V3' when c->'foe'->>'mechanic' in ('visit','dance','boxes') then 'V'
                     when p.id='ruins' then 'SS' else 'S' end];
   op:=gen_random_uuid();
   res:=public.settle(op,rev,slot,moves);
   assert public.settle(op,rev,slot,moves)=res;
   rev:=rev+1;
   assert (res->>'reward')::int=(c->>'gold')::int and (res->>'gems')::int=(c->>'jewels')::int;
   assert (res->>'job_gain')::int=(c->'foe'->>'job_points')::int;
   assert not ((res->'journey') ?| array['answer','boxes','key_target']);
   if p.stars=7 then assert res->>'reward'='2000000' and res->>'gems'='120' and res->>'job_gain'='0'; end if;
   if p.id='falls' then assert res->>'job_gain'='150' and (select caps<>game.first_caps() from game.account); end if;
   if p.id in ('sky','izayoi') then assert res->'drops'->0->>'rank'=p.chest; end if;
 end loop;
 assert (select count(*)=43 from game.reward);
 assert (select count(*)=20 from game.discovery);
 assert (select count(*)=2 from game.relic);
 assert (select stones=1 from game.journey);
 assert (select stamina=57 from game.account);
 raise notice 'OK: all 43 encounters, rewards, retry, private prompts, collection and stamina';
end $$;

rollback to exploration;

savepoint trade;
insert into auth.users select ('00000000-0000-0000-0000-'||lpad(i::text,12,'0'))::uuid,now(),false from generate_series(1,3) i;
insert into auth.sessions select id,id,case when right(id::text,1)='2' then '192.0.2.2' else '192.0.2.1' end::inet,null from auth.users;
insert into game.account(user_id,gold) select id,3000000000 from auth.users;
insert into game.journey(user_id) select id from auth.users;
set local request.jwt.claim.sub='00000000-0000-0000-0000-000000000001';
set local request.jwt.claims='{"session_id":"00000000-0000-0000-0000-000000000001"}';
select game.award_relic('R-05','sky')->>'id' item \gset
set local role authenticated;
select public.trade(gen_random_uuid(),0,'list',:'item'::uuid,5000000)->>'listing' listing \gset
set local request.jwt.claim.sub='00000000-0000-0000-0000-000000000003';
set local request.jwt.claims='{"session_id":"00000000-0000-0000-0000-000000000003"}';
do $$begin
 begin
   perform public.trade(gen_random_uuid(),0,'buy',(public.market()->'listings'->0->>'id')::uuid,0);
   raise exception 'bought from same address';
 exception when others then if sqlerrm<>'same network address' then raise; end if; end;
end $$;

set local request.jwt.claim.sub='00000000-0000-0000-0000-000000000002';
set local request.jwt.claims='{"session_id":"00000000-0000-0000-0000-000000000002"}';
do $$declare l uuid:=(public.market()->'listings'->0->>'id')::uuid; op uuid:=gen_random_uuid(); r jsonb;
begin
 r:=public.trade(op,0,'buy',l,1);
 assert (r->>'change')::int=-5000000 and r=public.trade(op,0,'buy',l,1);
 assert (public.load()->'relics'->0->>'traded')::boolean;
 begin
   perform public.trade(gen_random_uuid(),1,'list',(public.load()->'relics'->0->>'id')::uuid,5000000);
   raise exception 'resale';
 exception when others then if sqlerrm<>'unavailable relic' then raise; end if; end;
end $$;
set local request.jwt.claim.sub='00000000-0000-0000-0000-000000000001';
set local request.jwt.claims='{"session_id":"00000000-0000-0000-0000-000000000001"}';
do $$declare l uuid:=(public.market()->'listings'->0->>'id')::uuid;
begin
 assert (public.trade(gen_random_uuid(),1,'collect',l,999)->>'change')::int=4500000;
 begin
   perform public.trade(gen_random_uuid(),2,'collect',l,0);
   raise exception 'duplicate collection';
 exception when others then if sqlerrm<>'unavailable listing' then raise; end if; end;
end $$;
reset role;
do $$begin
 assert (select count(*)=3 and sum(amount)=-500000 from game.trade_audit);
 raise notice 'OK: authenticated escrow, same-IP rejection, commission, idempotency, resale and settlement';
end $$;
rollback to trade;
