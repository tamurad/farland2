-- Run by verify.sql after the basic suite. The actor IDs exist only in this transaction.
savepoint profiles_and_countries;
update game.country set treasury=0;
set local role authenticated;
do $$
declare
 op uuid:=gen_random_uuid(); result jsonb; before jsonb; t record; bad text;
begin
 perform set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000007',true);
 assert public.world() is null;
 begin update game.country set treasury=20; raise exception 'direct treasury update accepted';
 exception when insufficient_privilege then null; end;
 begin perform game.credit_town(500); raise exception 'direct credit accepted';
 exception when insufficient_privilege then null; end;
 foreach bad in array array[null,'','  ','123456789','<b>','-名前',E'ミ\nナ','名前・'] loop
   begin
     perform public.register(op,0,bad,1,5,2,true);
     raise exception 'invalid name accepted %',bad;
   exception when check_violation then null;
             when others then if sqlerrm<>'invalid profile' then raise; end if; end;
 end loop;
 for t in select * from (values(0,1,2),(4,1,2),(1,0,0),(2,6,1),(3,3,-1),(3,5,9),
                           (null,1,2),(1,null,2),(1,1,null)) x(nation,affinity,portrait) loop
   begin
     perform public.register(op,0,'フィオナ',t.nation,t.affinity,t.portrait,true);
     raise exception 'invalid profile accepted';
   exception when others then if sqlerrm<>'invalid profile' then raise; end if; end;
 end loop;
 assert public.world() is null;
 result:=public.register(op,0,' フィオナ ',1,5,2,true);
 assert result @> '{"player_name":"フィオナ","allegiance":1,"personal_element":5,"icon_id":2,"gold":50,"starting_gold":50,"revision":1,"town":"Haarlen"}';
 assert result=public.register(op,0,'フィオナ',1,5,2,true);
 begin perform public.register(op,0,'フィオナ',1,5,1,true); raise exception 'conflicting replay';
 exception when others then if sqlerrm<>'operation conflict' then raise; end if; end;
 begin perform public.register(gen_random_uuid(),1,'フィオナ',3,2,2,false); raise exception 'country reassigned';
 exception when others then if sqlerrm<>'already registered' then raise; end if; end;
 begin perform public.change_icon(gen_random_uuid(),1,9); raise exception 'nonexistent icon';
 exception when others then if sqlerrm<>'invalid portrait' then raise; end if; end;
 op:=gen_random_uuid();
 result:=public.change_icon(op,1,7);
 assert result @> '{"icon_id":7,"personal_element":5,"allegiance":1,"gold":50,"revision":2}';
 assert result=public.change_icon(op,1,7);
 before:=public.world();
 assert before @> '{"current_town":"Haarlen","towns":{"Haarlen":{"adjacent":false,"owner":3},"Galdobel":{"adjacent":true,"owner":1},"Lusena":{"adjacent":false}}}';
 assert before#>>'{countries,3,name}'='セフィル';
 begin perform public.travel(gen_random_uuid(),2,'Lusena'); raise exception 'jumped over intermediate town';
 exception when others then if sqlerrm<>'not adjacent' then raise; end if; end;
 begin perform public.travel(gen_random_uuid(),2,'Haarlen'); raise exception 'travelled in place';
 exception when others then if sqlerrm<>'not adjacent' then raise; end if; end;
 assert before=public.world();
end $$;
reset role;
-- Fund subsequent higher-cost shop cases independently of the starter grant.
update game.account set gold=300 where user_id=game.uid();
set local role authenticated;
do $$declare op uuid:=gen_random_uuid(); result jsonb;
begin
 result:=public.buy(op,2,'storefront','knife');
 assert result @> '{"gold":220,"treasury_added":80,"recipient":3,"treasury":80,"revision":3}';
 assert result=public.buy(op,2,'storefront','knife');
 assert public.world()#>>'{countries,3,treasury}'='80';
 begin perform public.buy(gen_random_uuid(),3,'storefront','knife'); raise exception 'bought twice';
 exception when others then if sqlerrm<>'already owned' then raise; end if; end;
 perform public.equip(gen_random_uuid(),3,'weapon','knife');
 perform public.travel(gen_random_uuid(),4,'Galdobel');
 assert public.world()#>>'{current_town}'='Galdobel';
 result:=public.buy(gen_random_uuid(),5,'storefront','hammer');
 assert result @> '{"gold":40,"recipient":1,"treasury":180,"treasury_added":180}';
 result:=public.sell(gen_random_uuid(),6,'hammer');
 assert result @> '{"gold":130,"proceeds":90}';
 assert public.world()#>>'{countries,1,treasury}'='180';
end $$;
reset role;
-- Controlled HP deficit. The register API accepts no HP, wealth, attribute values or items.
update game.account set hp=80 where user_id=game.uid();
set local role authenticated;
do $$
declare op uuid:=gen_random_uuid(); result jsonb; m jsonb;
begin
 result:=public.rest(op,7);
 assert result @> '{"paid":5,"gold":125,"hp":90,"treasury_added":5,"recipient":1,"treasury":185}';
 assert result=public.rest(op,7);
 m:=public.world();
 assert m @> '{"countries":{"1":{"treasury":185},"2":{"treasury":0},"3":{"treasury":80}}}';
 perform public.depart(gen_random_uuid(),8,'bridge');
 begin perform public.change_icon(gen_random_uuid(),9,1); raise exception 'portrait edit during battle';
 exception when others then if sqlerrm<>'active run' then raise; end if; end;
 begin perform public.register(gen_random_uuid(),9,'ノア',2,2,8,true); raise exception 'reset during battle';
 exception when others then if sqlerrm<>'active run' then raise; end if; end;
 assert public.world()=m;
end $$;
reset role;
do $$begin
 assert (select (weapon).item='knife' and (weapon).power=5 and armor is null and accessory is null
         from game.run where user_id=game.uid() and not closed);
 assert (select power=4 from game.gear where item='knife');
end $$;
-- Second actor starts from a legacy save. A new character never resets other players or public funds.
insert into game.account(user_id,town,gold,hp,mp,experience) values
 ('00000000-0000-0000-0000-000000000008','Miolca',0,72,32,219);
insert into game.owned values ('00000000-0000-0000-0000-000000000008','sword',50);
insert into game.training(user_id,job,earned) values ('00000000-0000-0000-0000-000000000008',0,127);
set local role authenticated;
do $$
declare result jsonb; m jsonb;
begin
 perform set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000008',true);
 result:=public.register(gen_random_uuid(),0,'アル・レイ',3,1,0,false);
 assert result @> '{"town":"Miolca","gold":0,"starting_gold":0,"job_earned":127,"xp":219,"hp":72,"mp":32,"icon_id":0,"allegiance":3}';
 m:=public.world();
 result:=public.rest(gen_random_uuid(),1);
 assert result @> '{"camped":true,"paid":0,"treasury_added":0,"gold":0,"mp":32}';
 assert public.world()=m;
 begin
   insert into game.restart_grant values(game.uid(),2,gen_random_uuid(),now()+interval '1 minute');
   raise exception 'self-issued replacement';
 exception when insufficient_privilege then null; end;
 begin
   perform public.register(gen_random_uuid(),2,'シルヴィアリーナ',2,4,8,true);
   raise exception 'unapproved starter grant';
 exception when others then if sqlerrm<>'restart not approved' then raise; end if; end;
end $$;
reset role;
-- Stand in for a trusted backend. Expired permits and permits for old saves are unusable.
insert into game.restart_grant values
 (game.uid(),2,'00000000-0000-0000-0000-000000000018',clock_timestamp()-interval '1 minute');
set local role authenticated;
do $$begin
 begin
   perform public.register('00000000-0000-0000-0000-000000000018',2,'シルヴィアリーナ',2,4,8,true);
   raise exception 'expired grant';
 exception when others then if sqlerrm<>'restart not approved' then raise; end if; end;
end $$;
reset role;
update game.restart_grant set revision=1,expires_at=clock_timestamp()+interval '1 minute' where user_id=game.uid();
set local role authenticated;
do $$begin
 begin
   perform public.register('00000000-0000-0000-0000-000000000018',2,'シルヴィアリーナ',2,4,8,true);
   raise exception 'superseded grant';
 exception when others then if sqlerrm<>'restart not approved' then raise; end if; end;
end $$;
reset role;
update game.restart_grant set revision=2 where user_id=game.uid();
set local role authenticated;
do $$
declare result jsonb; m jsonb:=public.world(); op uuid:='00000000-0000-0000-0000-000000000018';
begin
 begin
   perform public.register(gen_random_uuid(),2,'シルヴィアリーナ',2,4,8,true);
   raise exception 'wrong restart operation';
 exception when others then if sqlerrm<>'restart not approved' then raise; end if; end;
 result:=public.register(op,2,'シルヴィアリーナ',2,4,8,true);
 assert result=public.register(op,2,'シルヴィアリーナ',2,4,8,true);
 begin
   perform public.register(gen_random_uuid(),3,'シルヴィアリーナ',2,4,8,true);
   raise exception 'repeating starter grant';
 exception when others then if sqlerrm<>'restart not approved' then raise; end if; end;
 assert result @> '{"player_name":"シルヴィアリーナ","town":"Haarlen","gold":50,"starting_gold":50,"job_earned":0,"xp":0,"hp":90,"mp":50,"icon_id":8,"allegiance":2,"personal_element":4}';
 assert public.world()->'countries'=m->'countries';
end $$;
reset role;
do $$begin
 assert not exists(select 1 from game.restart_grant where user_id=game.uid());
 assert (select count(*)=1 and min(item)='sword' from game.owned where user_id=game.uid());
 assert (select gold=125 and icon_id=7 and equipped='knife' from game.account
         where user_id='00000000-0000-0000-0000-000000000007');
end $$;
-- An overflow must roll back both payment and item receipt.
update game.account set gold=300 where user_id=game.uid();
update game.country set treasury=9223372036854775807 where id=3;
set local role authenticated;
do $$begin
 begin
   perform public.buy(gen_random_uuid(),3,'storefront','knife');
   raise exception 'overflow accepted';
 exception when numeric_value_out_of_range then null; end;
end $$;
reset role;
do $$begin
 assert (select gold=300 and revision=3 from game.account where user_id=game.uid());
 assert not exists(select 1 from game.owned where user_id=game.uid() and item='knife');
end $$;
update game.country set treasury=3100000000 where id=3;
set local role authenticated;
do $$begin
 assert public.buy(gen_random_uuid(),3,'storefront','knife') @> '{"recipient":3,"treasury":3100000080}';
 raise notice 'OK: new and migrated profiles, icons, affinity snapshots, travel, retry-safe treasuries, camping and independent characters';
end $$;
reset role;
rollback to profiles_and_countries;
release savepoint profiles_and_countries;
