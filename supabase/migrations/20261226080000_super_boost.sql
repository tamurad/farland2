-- The forest branches share one draw. Only the spring branch changes.
update game.place_route set numerator=1500,denominator=10000 where source='forest' and target='spring';

-- Keep fractional multipliers all the way through entry normalization.
alter table game.explore_rule alter column boost_factor type numeric(6,2);
update game.explore_rule set boost_factor=1.5;
create function game.entry_odds(field text,boost numeric)
returns table(site text,probability float8)
language sql stable set search_path='' as $$
 with weights as (
   select z.site,(case when z.boostable then boost else 1 end)::float8/z.one_in w
   from game.place_rate z where field<>'grassland' or z.grass
 )
 select w.site,w.w*least(s.special_encounter_multiplier::float8,1/sum(w.w) over())
 from weights w cross join game.game_settings s
$$;
grant usage,create on schema game to game_rules;
alter function game.entry_odds(text,numeric) owner to game_rules;
revoke execute on function game.entry_odds(text,numeric) from public,anon,authenticated;
revoke create on schema game from game_rules;

-- Existing views and callers pass integer literals.
create or replace function game.entry_odds(field text,boost int)
returns table(site text,probability float8)
language sql stable set search_path='' as $$
 select * from game.entry_odds(field,boost::numeric)
$$;

-- boost is the total duration. super_boost is the part spent first, so a
-- new regular block cannot shorten, extend, or overwrite the stronger effect.
alter table game.explore_rule
 add column super_boost_in int not null default 15 check(super_boost_in>0),
 add column super_boost_turns int not null default 50 check(super_boost_turns between 1 and 999),
 add column super_boost_factor int not null default 5 check(super_boost_factor>boost_factor);
comment on column game.explore_rule.super_boost_in is '探索ゲージが満タンになるごとに1回、1 / この値で超ブースト。';
comment on column game.explore_rule.super_boost_turns is '当選1回につき得る超ブーストの戦数。通常分とは別に保持し、超ブーストから消費。';
comment on column game.explore_rule.super_boost_factor is '超ブースト中の対象入口の通常時に対する倍率。通常ブースト倍率とは重ねない。';

alter type game.trail add attribute super_boost int cascade;
create or replace function game.empty_trail() returns game.trail language sql immutable set search_path='' as $$
 select row(0,0,0,0,0,'',0,false,false,'{}','','',0,'{}','','',0,'','','','{}','','',1,'',0,0)::game.trail
$$;

-- Pre-upgrade paths read back with an extra null attribute. Keep their cached
-- rolls valid without changing the path, opponents, or any rewards already issued.
update game.journey set pending=jsonb_set(pending,'{path}',to_jsonb(path))
 where pending->'path'=to_jsonb(path)-'super_boost';

create or replace function game.advance_meter(s game.trail,card jsonb,counted int,r game.explore_rule)
returns game.trail language plpgsql immutable strict set search_path='' as $$
begin
 s.super_boost:=coalesce(s.super_boost,0);
 if s.tries=0 and s.turns=0 and s.boost>0 and coalesce((card->>'floor')::int,0)<2 then
   s.boost:=s.boost-1;
   s.super_boost:=greatest(0,s.super_boost-1);
 end if;
 s.gauge:=s.gauge+(card->>'gauge_gain')::int*counted;
 -- The lake at 100x can cross 30 thresholds at once.
 for i in 0..(s.gauge/r.gauge_max)-1 loop
   if (card->'boost_rolls'->>i)::boolean then
     s.super_boost:=s.super_boost+r.super_boost_turns;
     s.boost:=s.boost+r.super_boost_turns;
   else
     s.boost:=s.boost+r.boost_turns;
   end if;
 end loop;
 s.gauge:=s.gauge%r.gauge_max;
 return s;
end $$;

create or replace function game.arrival(s game.trail,area text,r game.explore_rule) returns jsonb
language plpgsql volatile set search_path='' as $$
declare site text:=nullif(s.destination,''); x float8; prob float8:=0; m record; entrance text;
 hit boolean:=false; forced boolean:=false; end_miss boolean:=false;
 factor numeric:=case when s.boost=0 or s.tries>0 or s.turns>0 then 1
                  when s.super_boost>0 then r.super_boost_factor else r.boost_factor end;
begin
 if coalesce(s.retry_sky,'')<>'' or
    (s.pity>=r.sky_limit and coalesce(site,'') not in ('sky','izayoi')) then
   forced:=true;
   site:=coalesce(nullif(s.retry_sky,''),case when game.route_hit('sky','izayoi') then 'izayoi' else 'sky' end);
 elsif site is null then
   if s.tries>0 then
     if game.route_hit(case s.chance when 'lake' then 'spring' else 'moon' end,s.chance) then
        site:=s.chance; hit:=true;
     elsif s.tries=1 and s.chance='sky' and game.route_hit('moon','forge') then
        end_miss:=true;
     end if;
   end if;
   if site is null and s.dry>=r.forest_limit-1 then
     site:='forest'; entrance:='rainbow';
   elsif site is null then
     x:=game.luck();
     for m in select * from game.entry_odds(area,factor) o order by o.site loop
       prob:=least(1.0,prob+m.probability);
       if site is null and x<prob then site:=m.site; end if;
     end loop;
     if not exists(select 1 from game.place p where p.id=site and p.stars>=6) then
       entrance:=game.entry_color(prob,site is not null);
     end if;
   end if;
   if site='sky' and game.route_hit('sky','izayoi') then site:='izayoi'; end if;
 end if;
 return jsonb_build_object('site',site,'entrance',entrance,'forced',forced,'chance_hit',hit,
         'ruin',end_miss,'source',case when hit then case s.chance when 'lake' then 'spring' else 'moon' end
                               when not forced and s.destination<>'' then nullif(s.source,'') end);
end $$;

create or replace function game.plan_turn(s game.trail,area text,seed int,points int,a game.account) returns jsonb
language plpgsql volatile set search_path='' as $$
declare
 r game.explore_rule; p game.place; foe game.opponent;
 card jsonb; win game.trail; lost game.trail; prize jsonb:='{}';
 shift_ int:=1; stage int:=0; amount_ int:=0; jewel int:=0; pay int:=0;
 starts text:=''; promoted boolean:=false; golden boolean:=false; seen boolean:=false;
 blocks int; mult int:=1; full_ boolean:=false; chance_turn boolean; offer text;
begin
 select * into strict r from game.explore_rule;
 s.extension:=''; s:=game.resume(s);
 if s.prompt<>'' then raise exception 'pending exploration choice'; end if;
 card:=game.arrival(s,area,r);
 chance_turn:=s.tries>0 and s.destination='' and not (card->>'forced')::boolean;
 if s.turns>0 and s.tries=0 then
   prize:=game.rush_roll(s.rush); amount_:=(prize->>'amount')::int;
 end if;
 if card->>'site' is null then
   foe:=game.encounter(area,seed);
   if foe.species not in (11,12) and game.pick_int(1,r.gilded_in)=1 then
     foe.gold:=foe.gold*r.gilded_factor;
     golden:=true;
   end if;
 else
   select * into strict p from game.place where id=card->>'site';
   seen:=exists(select 1 from game.visit where user_id=a.user_id and site=p.id);
   if p.id='tower' then stage:=greatest(1,s.floor); points:=r.tower_points[stage];
   elsif p.id='falls' then
     full_:=a.caps=game.last_caps();
     points:=case when full_ then 0 else r.fall_pt end;
   elsif p.stars=7 then points:=0;
   end if;
   foe:=game.guardian(p,area,stage,a);
   starts:=p.rush;
   if p.can_shift then
      shift_:=case when s.destination=p.id and s.source<>'goddess' then s.shift else game.jewel_shift(p.id) end;
   end if;
   if p.gold_max>0 then pay:=game.pick_int(p.gold_min,p.gold_max); end if;
   jewel:=case when full_ then r.fall_jewels else foe.jewels*shift_ end;
   if area='grassland' and p.stars<>7 and not full_ then jewel:=(jewel+r.grass_divisor-1)/r.grass_divisor; end if;
   if p.id<>'tower' or stage=cardinality(r.tower_points) then card:=card||game.signals(p); end if;
   if (card->>'chance_hit')::boolean then
     card:=card||jsonb_build_object('arrival_sign',(select sign from game.place where id=card->>'source'));
   end if;
 end if;
 if s.boost=1 and s.tries=0 and s.turns=0 and stage<2 and starts='' and game.pick_int(1,r.promote_in)=1 then
   starts:=case game.pick_int(1,2) when 1 then 'gold' else 'crimson' end;
   promoted:=true;
 end if;
 if game.pick_int(1,r.witch_in)=1 then
   select c.item into offer from game.catalog c where c.shop='storefront' and c.cost>0
    and not exists(select 1 from game.owned o where o.user_id=a.user_id and o.item=c.item)
    order by game.luck() limit 1;
 end if;
 -- A win advances the exploration meter and both ceilings by the issued
 -- battle count. Timed effects, items, gems and visits are per encounter.
 if foe.mechanic not in ('dance','visit','boxes') then
   select battle_multiplier into strict mult from game.game_settings;
   foe.gold:=foe.gold*mult;
   foe.xp:=foe.xp*mult;
   pay:=pay*mult;
   if s.rush='gold' and s.turns>0 and s.tries=0 then
     amount_:=amount_*mult;
     prize:=prize||jsonb_build_object('amount',amount_);
   end if;
 end if;
 foe.job_points:=points*mult;
 card:=card||prize||jsonb_build_object(
   'battle_count',mult,'title',p.title,'stars',p.stars,'story',p.story,'honor',p.honor,'seen',seen,
   'floor',stage,'gilded',golden,'bonus',pay,'shift',shift_,'site_jewels',jewel,
   'chest',p.chest,'maxed',full_,'starts',starts,'promoted',promoted,'witch',offer is not null,
   'super_boost',coalesce(s.super_boost,0),
   'gauge_gain',coalesce(p.gauge,1),'gauge',s.gauge,'boost',s.boost,'blessing',s.blessing,
   'turns',s.turns,'chance',s.chance,'chance_length',s.chance_length,'tries',s.tries,'rolled_chance',chance_turn,
   'pity',greatest(0,r.sky_limit-s.pity),
   'gold',foe.gold+pay+case when s.rush='gold' then amount_ else 0 end,
   'jewels',jewel+case when s.rush='crimson' then amount_ else 0 end);
 -- Reserve each roll once, including when both outcomes cross the same
 -- threshold. A loss only counts its own base gain. No client roll or re-roll.
 blocks:=(s.gauge+coalesce(p.gauge,1)*mult)/r.gauge_max;
 if blocks>0 then
   card:=card||jsonb_build_object('boost_rolls',array(
     select game.pick_int(1,r.super_boost_in)=1 from generate_series(1,blocks)));
 end if;
 win:=game.advance(s,card,true,r);
 lost:=game.advance(s,card,false,r);
 card:=(card-'boost_rolls')||jsonb_build_object(
   'next_super_boost',win.super_boost,'lost_super_boost',lost.super_boost,
   'next_mode',case when win.tries>0 then win.chance else win.rush end,
   'next_duration',case when win.tries>0 then win.tries else win.turns end,
   'lost_mode',case when lost.tries>0 then lost.chance else lost.rush end,
   'lost_duration',case when lost.tries>0 then lost.tries else lost.turns end,
   'stops',p.id is not null or promoted or offer is not null or
          s.tries=1 or s.turns=1 or (card->>'ruin')::boolean,
   'lost_gauge',lost.gauge,'lost_boost',lost.boost,
   'next_gauge',win.gauge,'next_boost',win.boost,'next_pity',r.sky_limit-win.pity,'lost_pity',r.sky_limit-lost.pity);
 return jsonb_build_object('card',jsonb_strip_nulls(card),'enemy',foe,'won',win,'lost',lost,'offer',offer);
end $$;

create or replace function game.journey_view() returns jsonb language sql stable security definer set search_path='' as $$
 with current_path as (
  select coalesce(j.path,game.empty_trail()) path,j.battle_count,j.jewels,j.stones,j.keys,j.tower,j.night,j.lake,j.announce,j.title,j.frame,j.tint
   from (select game.uid() uid) a left join game.journey j on j.user_id=a.uid
 )
 select (to_jsonb(s.path)-array['answer','boxes','key_target','followup','shift'])||
   jsonb_build_object('battle_count',coalesce(s.battle_count,0),'jewels',coalesce(s.jewels,0),'stones',coalesce(s.stones,0),'keys',coalesce(s.keys,0),
    'tower',s.tower,'night',s.night,'lake',s.lake,'announce',s.announce,'title',s.title,'frame',s.frame,'tint',s.tint,
    'super_boost',coalesce((s.path).super_boost,0),
    'boost_factor',r.boost_factor,'super_boost_factor',r.super_boost_factor,
    'limit',r.sky_limit,'gauge_max',r.gauge_max,'blessing_turns',r.blessing_turns,
    'next_name',(select title from game.place where id=coalesce(nullif((s.path).retry_sky,''),(s.path).destination) and stars<7),
    'merchant_design',(select design from game.visit where user_id=game.uid() and site='peddler'),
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
