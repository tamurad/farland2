-- Durable journey state. No public function accepts a trail or a reward.
-- The only fields the client can submit are a concrete choice and the usual
-- idempotency key / revision. An unresolved prompt survives a disconnect.
create type game.trail as (
  gauge int, boost int, dry int, pity int, blessing int,
  rush text, turns int, from_key boolean, extended boolean, queue text[], extension text,
  chance text, tries int, chances text[],
  destination text, source text, floor int, prompt text, hint text, answer text,
  boxes text[], key_target text, followup text, shift int
);
create function game.empty_trail() returns game.trail language sql immutable set search_path='' as $$
 select row(0,0,0,0,0,'',0,false,false,'{}','','',0,'{}','','',0,'','','','{}','','',1)::game.trail
$$;
create table game.journey(
 user_id uuid primary key references game.account, path game.trail not null default game.empty_trail(),
 jewels bigint not null default 0 check(jewels>=0), stones int not null default 0 check(stones>=0),
 keys int not null default 0 check(keys>=0), tower boolean not null default false,
 night boolean not null default false, lake boolean not null default false,
 announce boolean not null default false, title text not null default '', frame text not null default '',
 tint text not null default '', pending jsonb, area text
);
create table game.visit(
 user_id uuid references game.account, site text references game.place, visits int not null default 1,
 sign boolean not null default false, primary key(user_id,site)
);
create table game.passage(
 user_id uuid references game.account, source text references game.place, target text references game.place,
 primary key(user_id,source,target)
);
-- For a phantom, count distinct adventurers, never repeat visits or viewings.
create table game.discovery(
 site text references game.place, user_id uuid references game.account, first_seen timestamptz not null default clock_timestamp(),
 credited text, primary key(site,user_id)
);
create index discovery_time on game.discovery(site,first_seen,user_id);
create table game.news(
 id uuid primary key default gen_random_uuid(), happened timestamptz not null default clock_timestamp(),
 subject text not null, author text
);
create index latest_news on game.news(happened desc);
create table game.offer(
 id uuid primary key default gen_random_uuid(), user_id uuid references game.account not null,
 item text not null references game.gear, price int not null check(price>=0), expires timestamptz not null
);
create index valid_offers on game.offer(user_id,expires);
-- Only the trusted reward callback may insert a provider-verified, unique event.
-- Never accept an ad receipt, view counter, or a stamina value from a device.
create table game.ad_event(
 provider_id text primary key, user_id uuid references game.account not null,
 benefit text not null check(benefit in ('stamina','extend')),
 verified_at timestamptz not null default now(), redeemed timestamptz
);
create index ad_today on game.ad_event(user_id,benefit,redeemed);
alter table game.run add column plans jsonb;
alter table game.reward add column site text references game.place, add column jewels int not null default 0,
 add column rush text, add column tier int not null default 0, add column stones int not null default 0,
 add column artifact text, add column outcome text, add column shift int not null default 1,
 add column bonus_gold int not null default 0, add column bonus_jewels int not null default 0;

alter table game.journey enable row level security;
create policy self on game.journey to game_rules using(user_id=(select game.uid())) with check(user_id=(select game.uid()));
alter table game.visit enable row level security;
create policy self on game.visit to game_rules using(user_id=(select game.uid())) with check(user_id=(select game.uid()));
alter table game.passage enable row level security;
create policy self on game.passage to game_rules using(user_id=(select game.uid())) with check(user_id=(select game.uid()));
alter table game.offer enable row level security;
create policy self on game.offer to game_rules using(user_id=(select game.uid())) with check(user_id=(select game.uid()));
alter table game.ad_event enable row level security;
create policy self on game.ad_event to game_rules using(user_id=(select game.uid())) with check(user_id=(select game.uid()));


revoke all on game.journey,game.visit,game.passage,game.offer from public,anon,authenticated;
grant select,insert,update,delete on game.journey,game.visit,game.passage,game.offer to game_rules;


revoke all on game.discovery,game.news from public,anon,authenticated;
grant select,insert on game.discovery,game.news to game_rules;


revoke all on game.ad_event from public,anon,authenticated;
grant select on game.ad_event to game_rules;

grant update(redeemed) on game.ad_event to game_rules;
grant update(credited) on game.discovery to game_rules;

create function game.open_journey() returns game.journey language plpgsql volatile set search_path='' as $$
declare j game.journey;
begin
 select * into j from game.journey where user_id=game.uid() for update;
 if not found then
   insert into game.journey(user_id) values(game.uid()) returning * into j;
 end if;
 return j;
end $$;

-- Resume queued rushes in FIFO order. A chance pauses both the existing rush
-- and the boost. A blessing is consumed only when a new rush actually starts.
create function game.resume(path game.trail) returns game.trail
language plpgsql stable set search_path='' as $$
declare r game.explore_rule;
begin
 if path.tries=0 and cardinality(path.chances)>0 then
   select * into strict r from game.explore_rule;
   path.chance:=path.chances[1]; path.chances:=path.chances[2:];
   path.tries:=r.rush_turns+r.blessing_turns*path.blessing;
   path.blessing:=0;
 elsif path.tries=0 and path.turns=0 and path.extension='' and cardinality(path.queue)>0 then
   select * into strict r from game.explore_rule;
   path.from_key:=left(path.queue[1],1)='*';
   path.rush:=ltrim(path.queue[1],'*'); path.queue:=path.queue[2:];
   path.turns:=r.rush_turns+r.blessing_turns*path.blessing;
   path.extended:=false; path.blessing:=0;
 end if;
 return path;
end $$;

create function game.say(subject text) returns void language sql volatile set search_path='' as $$
 insert into game.news(subject,author)
 select subject,case when j.announce then a.player_name end
 from game.account a join game.journey j using(user_id) where a.user_id=game.uid()
$$;

create function game.ad_left(kind text) returns int language sql stable set search_path='' as $$
 select greatest(0,(case kind when 'stamina' then r.ad_daily else r.ad_extensions end)-
     (select count(*) from game.ad_event where user_id=game.uid() and benefit=kind
       and redeemed>=((game.stamina_now()).today+time '05:00') at time zone 'Asia/Tokyo'))::int
 from game.explore_rule r
$$;
create or replace function game.stamina_now(out current int,out since timestamptz,out cap int,out today date,out bought int,out recovered int)
language sql stable set search_path='' as $$
 select case when s.stamina>=s.cap then s.stamina else least(s.cap,s.stamina+s.gained)::int end,
        case when s.stamina+s.gained>=s.cap then now() else s.stamina_at+s.gained*s.regen_seconds*interval '1 second' end,
        s.cap,s.today,
        case when s.stamina_day=s.today then s.herbs_bought else 0 end,
        case when s.stamina_day=s.today then s.item_recovery else 0 end
 from (
   select a.stamina,a.stamina_at,a.stamina_day,a.herbs_bought,a.item_recovery,r.regen_seconds,
          greatest(0,floor(extract(epoch from now()-a.stamina_at)/r.regen_seconds))::bigint gained,
          least(r.max_cap,r.base_cap+coalesce((select (j.tower::int+j.night::int+j.lake::int)*e.cap_bonus
              from game.journey j cross join game.explore_rule e where j.user_id=a.user_id),0)+
            coalesce((select sum(h.stamina_bonus) from game.hunt_progress p
             join game.hunt h on h.id=p.hunt_id where p.user_id=a.user_id and p.cleared),0))::int cap,
          ((now() at time zone 'Asia/Tokyo')-interval '5 hours')::date today
   from game.account a cross join game.stamina_rule r where a.user_id=game.uid()) s
$$;


-- Keep the frequently loaded snapshot small. Atlas, all gear and odds are
-- fetched only when their pages are opened.
create function game.journey_view() returns jsonb language sql stable security definer set search_path='' as $$
 with current_path as (
  select coalesce(j.path,game.empty_trail()) path,j.jewels,j.stones,j.keys,j.tower,j.night,j.lake,j.announce,j.title,j.frame,j.tint
   from (select game.uid() uid) a left join game.journey j on j.user_id=a.uid
 )
 select (to_jsonb(s.path)-array['answer','boxes','key_target','followup','shift'])||
   jsonb_build_object('jewels',coalesce(s.jewels,0),'stones',coalesce(s.stones,0),'keys',coalesce(s.keys,0),
    'tower',s.tower,'night',s.night,'lake',s.lake,'announce',s.announce,'title',s.title,'frame',s.frame,'tint',s.tint,
    'limit',r.sky_limit,'gauge_max',r.gauge_max,'blessing_turns',r.blessing_turns,
    'next_name',(select title from game.place where id=(s.path).destination and stars<7),
    'tower_points',r.tower_points,'box_gold',r.box_gold,'box_jewels',r.box_jewels,
    'stamina_ads',game.ad_left('stamina'),'extensions',game.ad_left('extend'),
    'ad_stamina',r.ad_stamina,'ad_turns',r.ad_turns,
    'stamina_ready',exists(select 1 from game.ad_event where user_id=game.uid() and benefit='stamina' and redeemed is null),
    'extend_ready',exists(select 1 from game.ad_event where user_id=game.uid() and benefit='extend' and redeemed is null),
    'offers',coalesce((select jsonb_agg(jsonb_build_object('id',id,'item',item,'price',price,
          'seconds',ceil(extract(epoch from expires-now()))::int) order by expires)
        from game.offer where user_id=game.uid() and expires>now()),'[]'))
 from current_path s cross join game.explore_rule r
$$;

-- Only the owner can look up visits, confirmed omens and paths. Keep all
-- undiscovered phantom content (even its ID, art or title) out of responses.
create function game.atlas() returns jsonb language sql stable security definer set search_path='' as $$
 with places as (
  select p.*,v.visits,v.sign confirmed,v.site is not null seen,r.one_in,r.grass,r.boostable,
     o.guise,o.jewels,o.mechanic
  from game.place p left join game.visit v on v.site=p.id and v.user_id=game.uid()
  left join game.place_rate r on r.site=p.id join game.opponent o using(species)
 )
 select jsonb_build_object(
  'places',(select jsonb_agg(jsonb_build_object('pos',position,'stars',stars,'one_in',one_in,'grass',grass,
    'boostable',boostable,'visits',coalesce(visits,0))||
    case when stars<7 or seen then jsonb_build_object('id',id,'name',title,'guise',guise,'low',gold_min,
       'high',gold_max,'rush',rush,'mechanic',mechanic,'jewels',jewels,'shift',can_shift,
       'sign',case when confirmed then sign end,'story',story,'honor',honor)
    else '{}'::jsonb end||
    case when stars=7 and seen then jsonb_build_object(
       'people',(select count(*) from game.discovery where site=id),
       'first',(select credited from game.discovery where site=id order by first_seen,user_id limit 1),
       'founder',(select user_id=game.uid() from game.discovery where site=id order by first_seen,user_id limit 1))
    else '{}'::jsonb end order by position) from places),
  'routes',(select jsonb_agg(to_jsonb(r)||jsonb_build_object('seen',p.user_id is not null) order by r.source,r.target)
       from game.place_route r left join game.passage p on p.source=r.source and p.target=r.target and p.user_id=game.uid()),
  'paths',coalesce((select jsonb_agg(jsonb_build_object('source',source,'target',target))
       from game.passage where user_id=game.uid()),'[]'),
  'odds',(select jsonb_agg(to_jsonb(o) order by source,color,icon,percent desc) from game.omen_odds o),
  'skies',(select jsonb_agg(to_jsonb(s) order by entrance_every) from game.sky_rate s),
  'prizes',(select jsonb_agg(to_jsonb(p) order by rush,tier) from game.rush_prize p),
  'rules',(select to_jsonb(r) from game.explore_rule r),
  'news',coalesce((select jsonb_agg(to_jsonb(b)) from
    (select subject,author,to_char(happened at time zone 'Asia/Tokyo','MM/DD HH24:MI') stamp
       from game.news order by happened desc limit 20) b),'[]'))
$$;

create function game.explore(op_id uuid,rev bigint,action text,choice text)
 returns jsonb language plpgsql security definer set search_path='' as $$
declare
 u uuid:=game.uid(); body jsonb:=jsonb_build_array('explore',rev,action,choice);
 result jsonb:=game.prior(op_id,rev,body); j game.journey; s game.trail; r game.explore_rule;
 reward text:=''; coins int:=0; jewels_ int:=0; offer_ game.offer; event_ text; name_ text;
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select * into strict r from game.explore_rule;
 j:=game.open_journey(); s:=j.path;
 if action='tower' and s.prompt='tower' and choice in ('left','right','leave') then
   if choice=s.answer then
     s.floor:=s.floor+1; s.destination:='tower'; s.source:='tower'; reward:='climb';
   else
     s.floor:=0; reward:=case when choice='leave' then 'leave' else 'miss' end;
   end if;
   s.prompt:=''; s.answer:=''; s.hint:='';
 elsif action='box' and s.prompt='box' and choice in ('1','2','3','4') then
   reward:=s.boxes[choice::int];
   if reward='gold' then coins:=r.box_gold;
   elsif reward='jewels' then jewels_:=r.box_jewels;
   elsif reward='key' then s.destination:=s.key_target; s.shift:=1;
   end if;
   s.prompt:=''; s.boxes:='{}'; s.key_target:='';
 elsif action='key' and choice in ('gold','crimson') and j.keys>0 and s.prompt='' then
   j.keys:=j.keys-1; s.queue:=array_append(s.queue,'*'||choice); s:=game.resume(s); reward:=choice;
 elsif action='witch' then
   delete from game.offer where user_id=u and id=choice::uuid and expires>now() returning * into offer_;
   if not found then raise exception 'expired offer'; end if;
   if exists(select 1 from game.owned where user_id=u and item=offer_.item) then raise exception 'already owned'; end if;
   update game.account set gold=gold-offer_.price where user_id=u and gold>=offer_.price;
   if not found then raise exception 'insufficient'; end if;
   insert into game.owned values(u,offer_.item,offer_.price);
   perform game.credit_town(offer_.price); reward:=offer_.item;
 elsif action='announce' and choice in ('yes','no') then
   j.announce:=choice='yes';
   select player_name into name_ from game.account where user_id=u;
   update game.discovery set credited=case when j.announce then name_ end where user_id=u;
 elsif action in ('title','frame') and
   (choice='' or exists(select 1 from game.visit v join game.place p on p.id=v.site
          where v.user_id=u and v.site=choice and p.stars=7)) then
   if action='title' then j.title:=coalesce((select honor from game.place where id=choice),'');
   else j.frame:=choice; end if;
 elsif action='ad' and choice in ('extend','stamina') and game.ad_left(choice)>0 then
   select provider_id into event_ from game.ad_event where user_id=u and benefit=choice and redeemed is null
      order by verified_at limit 1 for update;
   if not found then raise exception 'no verified ad'; end if;
   if choice='extend' then
     if s.extension='' then raise exception 'no extension'; end if;
     s.rush:=s.extension; s.extension:=''; s.extended:=true; s.from_key:=false; s.turns:=r.ad_turns;
   else
     perform game.refresh_stamina();
     update game.account set stamina=least((game.stamina_now()).cap,r.ad_stamina) where user_id=u and stamina=0;
     if not found then raise exception 'stamina remaining'; end if;
   end if;
   update game.ad_event set redeemed=now() where provider_id=event_;
 else raise exception 'invalid exploration choice';
 end if;
 if coins>0 then update game.account set gold=gold+coins where user_id=u; end if;
 update game.journey set path=s,jewels=j.jewels+jewels_,keys=j.keys,announce=j.announce,title=j.title,frame=j.frame
   where user_id=u;
 return game.record(op_id,body,jsonb_build_object('prize',reward,'coins',coins,'jewels',jewels_,
            'journey',game.journey_view()));
end $$;

create or replace function public.load() returns jsonb language sql stable security invoker
 set search_path='' as $$
 select game.load()||jsonb_build_object('stamina',game.stamina(),'caps',game.caps(),'journey',game.journey_view())
$$;

grant usage,create on schema game to game_rules;
alter function game.empty_trail() owner to game_rules;
revoke execute on function game.empty_trail() from public,anon,authenticated;
alter function game.open_journey() owner to game_rules;
revoke execute on function game.open_journey() from public,anon,authenticated;
alter function game.resume(game.trail) owner to game_rules;
revoke execute on function game.resume(game.trail) from public,anon,authenticated;
alter function game.say(text) owner to game_rules;
revoke execute on function game.say(text) from public,anon,authenticated;
alter function game.ad_left(text) owner to game_rules;
revoke execute on function game.ad_left(text) from public,anon,authenticated;
alter function game.journey_view() owner to game_rules;
revoke execute on function game.journey_view() from public,anon,authenticated;
grant execute on function game.journey_view() to authenticated;
create or replace function public.atlas() returns jsonb language sql security invoker set search_path='' as $$ select game.atlas() $$;
revoke execute on function public.atlas() from public,anon,authenticated;
grant execute on function public.atlas() to authenticated;
alter function game.atlas() owner to game_rules;
revoke execute on function game.atlas() from public,anon,authenticated;
grant execute on function game.atlas() to authenticated;
create or replace function public.explore(op_id uuid,rev bigint,action text,choice text) returns jsonb language sql security invoker set search_path='' as $$ select game.explore($1,$2,$3,$4) $$;
revoke execute on function public.explore(uuid,bigint,text,text) from public,anon,authenticated;
grant execute on function public.explore(uuid,bigint,text,text) to authenticated;
alter function game.explore(uuid,bigint,text,text) owner to game_rules;
revoke execute on function game.explore(uuid,bigint,text,text) from public,anon,authenticated;
grant execute on function game.explore(uuid,bigint,text,text) to authenticated;
revoke create on schema game from game_rules;


-- Studio convenience view. The percentages are derived, never a second master.
comment on column game.place_rate.one_in is '入口の基本確率の分母。115 なら 1/115。';
comment on column game.place_rate.grass is '草原からも直接出現する。';
comment on column game.place_rate.boostable is '探索ブースト中に確率が増える。';
comment on column game.place_route.numerator is '条件付き移動確率の分子。分母は denominator。';
comment on column game.place_route.denominator is '条件付き移動確率の分母。';
comment on column game.place_route.kind is 'route 勝利時、chance チャンス毎戦、miss チャンス終了、upgrade 十六夜への変化。';
comment on column game.special_rate.tickets is '通常の戦闘での出現率（100枚中の枚数）。';
comment on column game.opponent.jewels is '勝利時の基礎ジュエル。草原補正・変化・ラッシュは別に計算。';
create view game.encounter_rates as
 select 'entry'::text kind, null::text source, p.title target, 1 numerator, r.one_in denominator,
        round(100.0/r.one_in,8) percent, r.grass, r.boostable
 from game.place_rate r join game.place p on p.id=r.site
 union all
 select r.kind, a.title, b.title, r.numerator, r.denominator, round(100.0*r.numerator/r.denominator,8), null,null
 from game.place_route r join game.place a on a.id=r.source join game.place b on b.id=r.target
 union all
 select 'monster', r.area, o.name,r.tickets,100,r.tickets::numeric,null,null
 from game.special_rate r join game.opponent o using(species)
 union all
 select 'key','女神像の鍵',p.title,k.weight,sum(k.weight) over()::int,
        round(100.0*k.weight/sum(k.weight) over(),8),null,null
 from game.key_route k join game.place p on p.id=k.site;
comment on view game.encounter_rates is '入口・移動・特殊モンスター・鍵の基本確率。percent は百分率。';

revoke all on game.encounter_rates from public,anon,authenticated;
grant select on game.encounter_rates to game_rules;
