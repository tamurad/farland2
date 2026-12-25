-- Night-sky equipment has an individual ID, so duplicates, locks, materials
-- and one-time trades are unambiguous. There is no device-supplied item grant.
create table game.rarity(
 rank text primary key, value int not null check(value>0), multiplier int not null,
 power_percent int not null, min_price int not null, max_price int not null,
 check(min_price>0 and max_price>=min_price)
);
insert into game.rarity values
 ('R',1,1,100,5000000,50000000),('SR',5,5,110,20000000,200000000),('UR',20,10,120,50000000,1000000000);
create table game.enhancement(
 rankup int primary key check(rankup between 1 and 4), gold int not null, percent int not null, units int not null
);
insert into game.enhancement values (1,5000000,3,1),(2,15000000,6,2),(3,50000000,9,3),(4,150000000,12,4);
create table game.relic_rule(
 single boolean primary key check(single), exchange int not null, keys int not null,
 fee_percent int not null, concurrent int not null, listing_hours int not null,
 lifetime_days int not null, purchases int not null, rolling_days int not null,
 check(exchange>1 and keys>0 and fee_percent between 1 and 99 and concurrent>0 and listing_hours>=0
       and lifetime_days>0 and purchases>0 and rolling_days>0)
);
insert into game.relic_rule values(true,3,5,10,1,24,7,2,30);
create table game.relic_type(
 code text primary key, rank text not null references game.rarity, name text unique not null,
 model text not null references game.gear, element int not null check(element between 1 and 5),
 flavor text not null
);
-- R matches the highest-priced piece of its type. Keep the original weapon
-- family (including hit/critical/skill modifiers), and accessory effect.
with series as (
 select rank,n,((n-1)/9)+1 element,((n-1)%9)+1 kind from
   (values ('R',45),('SR',43),('UR',39)) sizes(rank,qty) cross join lateral generate_series(1,qty) n
), motifs as (
 select * from (values
   (1,'紅蓮','暁星','日輪','燃え尽きたはずの炉に、いまも小さな火が眠る。'),
   (2,'澪標','月虹','海神','夜の湖に映った、二つ目の月のかけら。'),
   (3,'風花','天翔','世界樹','風がやむと、遠い森の梢がささやく。'),
   (4,'白銀','極光','創世','旅人の行く先に、一筋の朝日を招く。'),
   (5,'宵闇','黒曜','終焉','夜明けの直前だけ、星の名が浮かび上がる。')
 ) m(element,r,sr,ur,flavor)
), shapes as (
 select * from (values
   (1,'剣','mirage_blade'),(2,'双牙','mist_fang'),(3,'戦槌','bells_hammer'),(4,'槍','gale_pike'),
   (5,'錫杖','zenith_rod'),(6,'聖鎧','firmament_mail'),(7,'外套','firmament_mail'),
   (8,'腕輪','glacial_band'),(9,'宝冠','sun_crown')
 ) k(kind,title,model)
)
insert into game.relic_type
 select rank||'-'||lpad(n::text,2,'0'),rank,
     case rank when 'R' then r when 'SR' then sr else ur end||'の'||title,
     model,element,flavor from series join motifs using(element) join shapes using(kind);

create table game.relic(
 id uuid primary key default gen_random_uuid(), user_id uuid not null references game.account,
 code text not null references game.relic_type, acquired timestamptz not null default now(),
 stage int not null default 0 check(stage between 0 and 4),
 locked boolean not null default false, worn text check(worn in ('weapon','armor','accessory')),
 traded boolean not null default false, unique(user_id,worn)
);
create table game.dedication(
 user_id uuid references game.account, code text references game.relic_type, primary key(user_id,code)
);
-- Append-only supply ledger. Exchanges count as both a sink and a source.
create table game.relic_log(
 user_id uuid not null references game.account, instance uuid not null,
 code text not null references game.relic_type, reason text not null, delta int not null check(delta in (-1,1)),
 happened timestamptz not null default now()
);
create index relic_audit on game.relic_log(happened);
create view game.monthly_relics as
 select date_trunc('month',l.happened at time zone 'Asia/Tokyo')::date as month, t.rank,l.reason,
        count(*) filter(where l.delta>0) issued,count(*) filter(where l.delta<0) consumed,sum(l.delta) balance
 from game.relic_log l join game.relic_type t using(code) group by 1,2,3;

alter table game.relic enable row level security;
create policy self on game.relic to game_rules using(user_id=(select game.uid())) with check(user_id=(select game.uid()));
alter table game.dedication enable row level security;
create policy self on game.dedication to game_rules using(user_id=(select game.uid())) with check(user_id=(select game.uid()));
alter table game.relic_log enable row level security;
create policy self on game.relic_log to game_rules using(user_id=(select game.uid())) with check(user_id=(select game.uid()));


revoke all on game.relic from public,anon,authenticated;
grant select,insert,update,delete on game.relic to game_rules;


revoke all on game.dedication from public,anon,authenticated;
grant select,insert,delete on game.dedication to game_rules;


revoke all on game.relic_log from public,anon,authenticated;
grant insert on game.relic_log to game_rules;


revoke all on game.relic_type,game.enhancement,game.rarity,game.relic_rule from public,anon,authenticated;
grant select on game.relic_type,game.enhancement,game.rarity,game.relic_rule to game_rules;

revoke all on game.monthly_relics from public,anon,authenticated;

create function game.forged(code_ text,level_ int) returns game.gear language plpgsql stable strict set search_path='' as $$
declare g game.gear; t game.relic_type; pct int; base int;
begin
 select * into strict t from game.relic_type where code=code_;
 select * into strict g from game.gear where item=t.model;
 select power_percent into strict base from game.rarity where rank=t.rank;
 pct:=coalesce((select percent from game.enhancement where rankup=level_),0);
 g.element:=t.element; g.name:=t.name; g.flavor:=t.flavor;
 g.power:=round(round(g.power*base/100.0)*(100+pct)/100.0);
 g.weight:=round(g.weight*(100-pct)/100.0);
 return g;
end $$;

create function game.battle_gear(slot_id text,ordinary game.gear,personal int) returns game.gear
 language sql stable set search_path='' as $$
 select game.effective_gear(coalesce((select game.forged(code,stage) from game.relic
        where user_id=game.uid() and worn=slot_id),ordinary),personal)
$$;

create function game.relic_info(code_ text,level_ int) returns jsonb language sql stable set search_path='' as $$
 select jsonb_build_object('code',t.code,'rank',t.rank,'name',t.name,'flavor',t.flavor,'model',g.id,
     'slot',g.slot,'power',g.power,'weight',g.weight,'element',g.element,'stage',level_,
     'next_power',n.power,'next_weight',n.weight,'cost',e.gold,'units',e.units*r.multiplier,
     'value',r.value,'min_price',r.min_price,'max_price',r.max_price)
 from game.relic_type t join game.rarity r using(rank) cross join game.forged(t.code,level_) g
 left join game.enhancement e on e.rankup=level_+1
 left join lateral game.forged(t.code,e.rankup) n on true where t.code=code_
$$;

create function game.my_relics() returns jsonb language sql stable security definer set search_path='' as $$
 select coalesce(jsonb_agg(game.relic_info(o.code,o.stage)||
    jsonb_build_object('id',o.id,'locked',o.locked,'worn',o.worn is not null,'traded',o.traded)
    order by o.acquired,o.id),'[]') from game.relic o where user_id=game.uid()
$$;
create function game.collection() returns jsonb language sql stable security definer set search_path='' as $$
 select jsonb_build_object('types',jsonb_agg(game.relic_info(t.code,0)||jsonb_build_object('donated',d.code is not null)
           order by r.value,t.code),'rules',(select to_jsonb(m) from game.relic_rule m))
 from game.relic_type t join game.rarity r using(rank)
 left join game.dedication d on d.code=t.code and d.user_id=game.uid()
$$;

create function game.award_relic(which text,reason_ text) returns jsonb language plpgsql volatile set search_path='' as $$
declare id_ uuid;
begin
 insert into game.relic(user_id,code) values(game.uid(),which) returning id into id_;
 insert into game.relic_log(user_id,instance,code,reason,delta) values(game.uid(),id_,which,reason_,1);
 return game.relic_info(which,0)||jsonb_build_object('id',id_);
end $$;

create function game.open_chest(chest text) returns jsonb language plpgsql volatile set search_path='' as $$
declare choice text; chosen text:=chest; prize jsonb;
begin
 if chest='SR' and game.pick_int(1,(select ur_in from game.explore_rule))=1 then chosen:='UR'; end if;
 select code into strict choice from game.relic_type where rank=chosen order by game.luck() limit 1;
 prize:=game.award_relic(choice,'sky');
 if chosen='UR' then perform game.say('十六夜の滝で「'||(prize->>'name')||'」を発見'); end if;
 return prize;
end $$;

create function game.artifact(op_id uuid,rev bigint,action text,choice text,materials uuid[])
 returns jsonb language plpgsql security definer set search_path='' as $$
declare
 u uuid:=game.uid(); body jsonb:=jsonb_build_array('artifact',rev,action,choice,materials);
 result jsonb:=game.prior(op_id,rev,body); own game.relic; t game.relic_type;
 g game.gear; h game.enhancement; r game.relic_rule; need int; units int; bad boolean; n int; m int; prize jsonb;
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select * into strict r from game.relic_rule;
 n:=cardinality(materials);
 if n is null or n>100 or (n>0 and (array_ndims(materials)<>1 or array_lower(materials,1)<>1))
    or action is null or choice is null then raise exception 'invalid materials'; end if;
 if action='plain' and n=0 and choice='' then
   update game.journey set title='',frame='',tint='' where user_id=u;
 elsif action='cosmetic' then
   if n<>0 or not exists(select 1 from game.dedication where user_id=u and code=choice) then
      raise exception 'not dedicated';
   end if;
   select * into strict t from game.relic_type where code=choice;
   update game.journey set title=t.name||'の継承者',frame=choice,tint=choice where user_id=u;
 elsif action in ('exchange','upgrade','stone','wear','remove','lock','unlock','donate','melt') then
   if action<>'exchange' then
     select * into own from game.relic where user_id=u and id=choice::uuid for update;
     if not found then raise exception 'not owned'; end if;
     select * into strict t from game.relic_type where code=own.code;
     select * into strict g from game.gear where item=t.model;
     if action in ('upgrade','stone','donate','melt') and (own.locked or own.worn is not null) then
       raise exception 'protected relic';
     end if;
   end if;
   if action not in ('exchange','upgrade') and n<>0 then raise exception 'unexpected materials'; end if;
   if action in ('lock','unlock') then
     update game.relic set locked=action='lock' where id=own.id and user_id=u;
   elsif action='wear' then
     update game.relic set worn=null where user_id=u and worn=g.slot;
     update game.relic set worn=g.slot where user_id=u and id=own.id;
   elsif action='remove' then
     update game.relic set worn=null where user_id=u and id=own.id and worn is not null;
     if not found then raise exception 'not equipped'; end if;
   elsif action in ('donate','melt') then
     if action='donate' then
       insert into game.dedication values(u,t.code);
     elsif t.rank='R' then
       update game.journey set keys=keys+r.keys where user_id=u;
     else raise exception 'only R for keys';
     end if;
     materials:=array[own.id];
   else
     if action='exchange' then
       if n<>r.exchange or not exists(select 1 from game.relic_type where code=choice and rank='R') then
         raise exception 'invalid exchange';
       end if;
       need:=r.exchange;
     else
       select * into h from game.enhancement where rankup=own.stage+1;
       if not found then raise exception 'fully upgraded'; end if;
       select multiplier*h.units into strict need from game.rarity where rank=t.rank;
     end if;
     if action='stone' then
       if t.rank='R' then raise exception 'stone requires SR or UR'; end if;
       update game.journey set stones=stones-1 where user_id=u and stones>0;
       if not found then raise exception 'no stone'; end if;
     else
       -- Comparing the row count with the input length also rejects duplicates,
       -- NULLs, foreign/unknown IDs, the target, locked items and worn items.
       select count(*),coalesce(sum(k.value),0),bool_or(
           (action='exchange' and d.rank<>'R') or
           (t.rank='R' and (b.slot<>g.slot or d.rank<>'R')))
         into m,units,bad
       from game.relic o join game.relic_type d using(code) join game.rarity k using(rank)
           join game.gear b on b.item=d.model
       where o.user_id=u and o.id=any(materials) and o.id is distinct from own.id and not o.locked and o.worn is null;
       if m<>n or units<>need or bad then raise exception 'invalid materials'; end if;
       if action='upgrade' then
         update game.account set gold=gold-h.gold where user_id=u and gold>=h.gold;
         if not found then raise exception 'insufficient'; end if;
       end if;
     end if;
     if action='exchange' then prize:=game.award_relic(choice,action);
     else
       update game.relic set stage=stage+1 where id=own.id and user_id=u;
       prize:=game.relic_info(t.code,own.stage+1);
     end if;
   end if;
   if cardinality(materials)>0 then
     with consumed as (
       delete from game.relic where user_id=u and id=any(materials) and not locked and worn is null
       returning user_id,id,code
     )
     insert into game.relic_log(user_id,instance,code,reason,delta)
       select user_id,id,code,action,-1 from consumed;
     get diagnostics m=row_count;
     if m<>cardinality(materials) then raise exception 'materials changed'; end if;
   end if;
 else raise exception 'invalid relic action';
 end if;
 return game.record(op_id,body,jsonb_build_object('item',prize));
end $$;

-- Ordinary gear remains the fallback when removing a night-sky item.
-- An explicit normal equip clears the override for just that slot.
create or replace function game.equip(op_id uuid,rev bigint,slot_id text,item_id text)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid();
 body jsonb:=jsonb_build_array('equip',rev,slot_id,item_id);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 perform game.wear(slot_id,item_id);
 update game.relic set worn=null where user_id=u and worn=slot_id;
 return game.record(op_id,body,'{}'::jsonb);
end $$;

create or replace function public.load() returns jsonb language sql stable security invoker
 set search_path='' as $$
 select game.load()||jsonb_build_object('stamina',game.stamina(),'caps',game.caps(),
    'journey',game.journey_view(),'relics',game.my_relics())
$$;

grant usage,create on schema game to game_rules;
alter function game.forged(text,int) owner to game_rules;
revoke execute on function game.forged(text,int) from public,anon,authenticated;
alter function game.battle_gear(text,game.gear,int) owner to game_rules;
revoke execute on function game.battle_gear(text,game.gear,int) from public,anon,authenticated;
alter function game.relic_info(text,int) owner to game_rules;
revoke execute on function game.relic_info(text,int) from public,anon,authenticated;
alter function game.my_relics() owner to game_rules;
revoke execute on function game.my_relics() from public,anon,authenticated;
grant execute on function game.my_relics() to authenticated;
create or replace function public.collection() returns jsonb language sql security invoker set search_path='' as $$ select game.collection() $$;
revoke execute on function public.collection() from public,anon,authenticated;
grant execute on function public.collection() to authenticated;
alter function game.collection() owner to game_rules;
revoke execute on function game.collection() from public,anon,authenticated;
grant execute on function game.collection() to authenticated;
create or replace function public.artifact(op_id uuid,rev bigint,action text,choice text,materials uuid[]) returns jsonb language sql security invoker set search_path='' as $$ select game.artifact($1,$2,$3,$4,$5) $$;
revoke execute on function public.artifact(uuid,bigint,text,text,uuid[]) from public,anon,authenticated;
grant execute on function public.artifact(uuid,bigint,text,text,uuid[]) to authenticated;
alter function game.artifact(uuid,bigint,text,text,uuid[]) owner to game_rules;
revoke execute on function game.artifact(uuid,bigint,text,text,uuid[]) from public,anon,authenticated;
grant execute on function game.artifact(uuid,bigint,text,text,uuid[]) to authenticated;
alter function game.award_relic(text,text) owner to game_rules;
revoke execute on function game.award_relic(text,text) from public,anon,authenticated;
alter function game.open_chest(text) owner to game_rules;
revoke execute on function game.open_chest(text) from public,anon,authenticated;
revoke create on schema game from game_rules;
