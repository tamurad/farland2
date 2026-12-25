-- Escrow lives outside the seller's inventory. A listing holds exactly
-- one original instance until the buyer pays or the owner reclaims it.
-- Never expose account IDs or network data in the directory.
create table game.listing(
 id uuid primary key default gen_random_uuid(), seller uuid not null references game.account,
 instance uuid not null, code text not null references game.relic_type, price int not null check(price>0),
 address inet not null, offered timestamptz not null default now(), expires timestamptz not null,
 buyer uuid references game.account, sold timestamptz, proceeds int, collected timestamptz, returned timestamptz,
 check(buyer is null or (buyer<>seller and returned is null)),
 check((buyer is null)=(sold is null)), check((buyer is null)=(proceeds is null)),
 check(collected is null or sold is not null)
);
create index listings on game.listing(seller,offered desc);
create index purchases on game.listing(buyer,sold desc) where buyer is not null;
create index storefront on game.listing(expires) where buyer is null and returned is null;
create unique index escrow_item on game.listing(instance) where returned is null;
create table game.trade_audit(
 listing uuid not null references game.listing, user_id uuid not null references game.account,
 action text not null, address inet, amount int not null, happened timestamptz not null default clock_timestamp()
);

revoke all on game.listing from public,anon,authenticated;
grant select,insert,update on game.listing to game_rules;


revoke all on game.trade_audit from public,anon,authenticated;
grant insert on game.trade_audit to game_rules;

alter table game.listing enable row level security;
create policy market_read on game.listing for select to game_rules using(true);
create policy market_add on game.listing for insert to game_rules with check(seller=(select game.uid()));
create policy market_sale on game.listing for update to game_rules
 using(seller=(select game.uid()) or (buyer is null and returned is null))
 with check(seller=(select game.uid()) or buyer=(select game.uid()));
alter table game.trade_audit enable row level security;
create policy record_trade on game.trade_audit for insert to game_rules with check(user_id=(select game.uid()));

-- Auth stores the address for the signed session. A gateway header or an
-- address passed by the app cannot be used to populate this view.
create view game.linked_session with (security_barrier=true) as
 select s.ip from auth.sessions s join auth.users u on u.id=s.user_id
 where s.user_id=game.uid() and u.email_confirmed_at is not null and not u.is_anonymous
   and s.id=nullif(nullif(current_setting('request.jwt.claims',true),'')::jsonb->>'session_id','')::uuid
   and (s.not_after is null or s.not_after>now()) and s.ip is not null;

revoke all on game.linked_session from public,anon,authenticated;
grant select on game.linked_session to game_rules;

create function game.market() returns jsonb language sql stable security definer set search_path='' as $$
 with mine as (select game.uid() u,now() t), settings as (select * from game.relic_rule),
 items as (
   select l.*,l.seller=a.u own from game.listing l cross join mine a
    where l.returned is null and l.collected is null and (l.seller=a.u or (l.sold is null and l.expires>a.t))
 )
 select jsonb_build_object(
   'linked',exists(select 1 from game.linked_session),
   'quota',greatest(0,r.purchases-(select count(*) from game.listing where buyer=m.u and sold>m.t-make_interval(days=>r.rolling_days))),
   'wait_seconds',coalesce((select greatest(0,ceil(extract(epoch from (max(offered)+make_interval(hours=>r.listing_hours)-m.t))))::int
                   from game.listing where seller=m.u),0),
   'rules',to_jsonb(r),
   'listings',coalesce((select jsonb_agg(jsonb_build_object(
     'id',i.id,'own',i.own,'price',i.price,'proceeds',i.proceeds,'code',i.code,'name',t.name,'rank',t.rank,
     'seconds',greatest(0,ceil(extract(epoch from i.expires-now())))::int)
        order by i.own desc,i.offered desc) from items i join game.relic_type t using(code)),'[]'))
 from mine m cross join settings r
$$;

create function game.trade(op_id uuid,rev bigint,action text,choice uuid,price int) returns jsonb
 language plpgsql security definer set search_path='' as $$
declare
 u uuid:=game.uid(); body jsonb:=jsonb_build_array('trade',rev,action,choice,price);
 result jsonb:=game.prior(op_id,rev,body); address_ inet; sale game.listing; item_ game.relic;
 limits game.rarity; r game.relic_rule; change_ int:=0;
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select * into strict r from game.relic_rule;
 select ip into address_ from game.linked_session;
 if action in ('list','buy') and address_ is null then raise exception 'verified account required'; end if;
 if action='list' then
   if exists(select 1 from game.listing where seller=u and offered>now()-make_interval(hours=>r.listing_hours))
      or (select count(*) from game.listing where seller=u and returned is null and sold is null and expires>now())>=r.concurrent
     then raise exception 'listing limit';
   end if;
   select * into item_ from game.relic where user_id=u and id=choice and not locked and worn is null
      and stage=0 and not traded for update;
   if not found then raise exception 'unavailable relic'; end if;
   select k.* into strict limits from game.rarity k join game.relic_type t using(rank) where t.code=item_.code;
   if price is null or price not between limits.min_price and limits.max_price then raise exception 'invalid price'; end if;
   insert into game.listing(seller,instance,code,price,address,expires)
    values (u,item_.id,item_.code,price,address_,now()+make_interval(days=>r.lifetime_days)) returning * into sale;
   delete from game.relic where user_id=u and id=item_.id;
 else
   select * into sale from game.listing l where l.id=choice and l.returned is null and l.collected is null for update;
   if not found then raise exception 'unavailable listing'; end if;
   if action='buy' and sale.seller<>u and sale.sold is null and sale.expires>now() then
     if host(address_)=host(sale.address) then raise exception 'same network address'; end if;
     if (select count(*) from game.listing where buyer=u and sold>now()-make_interval(days=>r.rolling_days))>=r.purchases
       then raise exception 'purchase limit'; end if;
     select k.* into strict limits from game.rarity k join game.relic_type t using(rank) where t.code=sale.code;
     if sale.price not between limits.min_price and limits.max_price then raise exception 'invalid price'; end if;
     change_:=-sale.price;
     update game.listing set buyer=u,sold=now(),proceeds=(sale.price::bigint*(100-r.fee_percent)/100)::int
      where id=choice and buyer is null;
     insert into game.relic(id,user_id,code,traded) values(sale.instance,u,sale.code,true);
   elsif action='return' and sale.seller=u and sale.sold is null then
     update game.listing set returned=now() where id=choice;
     insert into game.relic(id,user_id,code) values(sale.instance,u,sale.code);
   elsif action='collect' and sale.seller=u and sale.sold is not null then
     update game.listing set collected=now() where id=choice;
     change_:=sale.proceeds;
   else raise exception 'unavailable listing';
   end if;
 end if;
 if change_<>0 then
   update game.account set gold=gold+change_ where user_id=u and gold+change_>=0;
   if not found then raise exception 'insufficient'; end if;
 end if;
 insert into game.trade_audit(listing,user_id,action,address,amount) values(sale.id,u,action,address_,change_);
 return game.record(op_id,body,jsonb_build_object('listing',sale.id,'change',change_));
end $$;

grant usage,create on schema game to game_rules;
create or replace function public.market() returns jsonb language sql security invoker set search_path='' as $$ select game.market() $$;
revoke execute on function public.market() from public,anon,authenticated;
grant execute on function public.market() to authenticated;
alter function game.market() owner to game_rules;
revoke execute on function game.market() from public,anon,authenticated;
grant execute on function game.market() to authenticated;
create or replace function public.trade(op_id uuid,rev bigint,action text,choice uuid,price int) returns jsonb language sql security invoker set search_path='' as $$ select game.trade($1,$2,$3,$4,$5) $$;
revoke execute on function public.trade(uuid,bigint,text,uuid,int) from public,anon,authenticated;
grant execute on function public.trade(uuid,bigint,text,uuid,int) to authenticated;
alter function game.trade(uuid,bigint,text,uuid,int) owner to game_rules;
revoke execute on function game.trade(uuid,bigint,text,uuid,int) from public,anon,authenticated;
grant execute on function game.trade(uuid,bigint,text,uuid,int) to authenticated;
revoke create on schema game from game_rules;


-- Monthly supply and inventory for balancing. Never exposed through an RPC.
-- The stock columns refer to offers from the month that are still on sale.
create view game.monthly_market as
 with sales as (
  select date_trunc('month',l.offered at time zone 'Asia/Tokyo')::date as month,
     t.rank, count(*) offered,
     count(*) filter(where sold is not null) sold,
     count(*) filter(where sold is null and returned is null and expires>now()) active,
     count(*) filter(where price=k.min_price and sold is null and returned is null and expires>now()) unsold_at_minimum
  from game.listing l join game.relic_type t using(code) join game.rarity k using(rank)
  group by 1,2
 ), changes as (
  select date_trunc('month',happened at time zone 'Asia/Tokyo')::date as month,t.rank,
    count(distinct user_id) owners,count(*) filter(where delta>0) issued,
    count(*) filter(where delta<0) consumed
  from game.relic_log join game.relic_type t using(code) group by 1,2
 )
 select month,rank,coalesce(owners,0) active_owners,coalesce(issued,0) issued,
        coalesce(consumed,0) consumed,round(issued::numeric/nullif(owners,0),2) issued_per_owner,
        round(consumed::numeric/nullif(owners,0),2) consumed_per_owner,
        coalesce(offered,0) offered,coalesce(sold,0) sold,coalesce(active,0) active,
        coalesce(unsold_at_minimum,0) unsold_at_minimum
 from changes full join sales using(month,rank);
revoke all on game.monthly_market from public,anon,authenticated;

-- The account uses bigint. Market sales and long expeditions can cross 2^31.
-- Equipped items cannot be sold: the player takes them off, or changes weapons, first.
-- A sale therefore never changes the equipment, and the last weapon (always equipped)
-- can never be sold.
create or replace function game.sell(op_id uuid,rev bigint,item_id text)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid(); proceeds int;
 body jsonb:=jsonb_build_array('sell',rev,item_id);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select o.paid/2 into proceeds from game.owned o where o.user_id=u and o.item=item_id;
 if not found then raise exception 'not owned'; end if;
 if exists(select 1 from game.account where user_id=u and item_id in (equipped,armor,accessory)) then
   raise exception 'equipped';
 end if;
 update game.account set gold=gold+proceeds
   where user_id=u and gold<=9223372036854775807::bigint-proceeds;
 if not found then raise exception 'gold limit'; end if;
 delete from game.owned where user_id=u and item=item_id;
 return game.record(op_id,body,jsonb_build_object('sold',item_id,'proceeds',proceeds));
end $$;

notify pgrst,'reload schema';
