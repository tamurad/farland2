-- Shared field rares are never guardians. Keep the special species, rewards,
-- mechanics and physical/magic attack types; only the presentation changes.
update game.opponent o set guise=m.guise,name=coalesce(m.name,o.name),skill=coalesce(m.skill,o.skill)
from (values
  ('cache',25,null,null),                   -- dawn sentry
  ('lake',22,'星影の水竜','月光の水鏡'),   -- crystal wyrm
  ('king',31,'宝蔵の神像',null),            -- ten bronze idols
  ('pale',7,'白露の霊狐',null),
  ('moons',29,null,null),
  ('sea',13,null,null),
  ('myth2',17,null,null)
) m(site,guise,name,skill) join game.place p on p.id=m.site
where o.species=p.species;
update game.place set title='十箱の守護王',story='十の宝箱を守る神像が、一斉に目を開けた。'
 where id='king';
alter table game.place add constraint place_no_field_rares check(species not in (11,12));
alter table game.opponent add constraint reserve_rare_appearance check(guise not in (11,12) or species=guise);

comment on column game.game_settings.battle_multiplier is
 '戦闘勝利時の戦闘回数・EXP・戦闘Gold・ジョブPT・探索ゲージ・天井進行。1～100の整数。スタミナ・討伐数・ブースト消費は実数。';

-- Reuse this deterministic step for unplayed cards reserved before the
-- upgrade. A boost spends one real encounter and stays frozen during
-- chances, rushes and upper tower floors. Only a win earns multiplied progress.
create function game.advance_meter(s game.trail,card jsonb,counted int,r game.explore_rule)
returns game.trail language plpgsql immutable strict set search_path='' as $$
begin
 if s.tries=0 and s.turns=0 and s.boost>0 and coalesce((card->>'floor')::int,0)<2 then
   s.boost:=s.boost-1;
 end if;
 s.gauge:=s.gauge+(card->>'gauge_gain')::int*counted;
 -- The lake at 100x can cross 30 thresholds at once.
 s.boost:=s.boost+(s.gauge/r.gauge_max)*r.boost_turns;
 s.gauge:=s.gauge%r.gauge_max;
 return s;
end $$;
revoke execute on function game.advance_meter(game.trail,jsonb,int,game.explore_rule) from public,anon,authenticated;
grant execute on function game.advance_meter(game.trail,jsonb,int,game.explore_rule) to game_rules;

create or replace function game.advance(s game.trail,card jsonb,win boolean,r game.explore_rule) returns game.trail
language plpgsql volatile set search_path='' as $$
declare site text:=coalesce(card->>'site',''); rush_ text:=coalesce(card->>'starts','');
 stage int:=coalesce((card->>'floor')::int,0);
 counted int:=case when win then coalesce((card->>'battle_count')::int,1) else 1 end;
 chance_turn boolean:=(card->>'rolled_chance')::boolean;
begin
 if (card->>'forced')::boolean then
   s.retry_sky:=case when win then '' else site end;
 else
   s.destination:=''; s.source:=''; s.floor:=0; s.shift:=1;
 end if;
 s.dry:=case when site='forest' then 0 else least(r.forest_limit,s.dry+counted) end;
 s.pity:=case when win and site in ('sky','izayoi') then 0 else least(r.sky_limit,s.pity+counted) end;
 s:=game.advance_meter(s,card,counted,r);
 if s.tries>0 then
   if chance_turn then
     s.tries:=case when (card->>'chance_hit')::boolean then 0 else s.tries-1 end;
     if s.tries=0 then s.chance:=''; s.chance_length:=0; end if;
   end if;
 elsif s.turns>0 then
   s.turns:=s.turns-1;
   if s.turns=0 then
     if not s.from_key and not s.extended then s.extension:=s.rush; end if;
     s.rush:=''; s.from_key:=false; s.extended:=false;
   end if;
 end if;
 if win then
   if site='fairy' then s.blessing:=least(r.blessings_max,s.blessing+1); end if;
   if rush_ in ('sky','lake') then s.chances:=array_append(s.chances,rush_);
   elsif rush_<>'' then s.queue:=array_append(s.queue,rush_); end if;
   if card->>'target' is not null then
      s.destination:=card->>'target'; s.source:=site; s.shift:=(card->>'next_shift')::int;
   end if;
   if site='tower' and stage<cardinality(r.tower_points) then
     s.prompt:='tower'; s.floor:=stage;
     s.answer:=case game.pick_int(1,2) when 1 then 'left' else 'right' end;
     s.hint:=case when game.pick_int(1,r.hint_in)=1 then s.answer else '' end;
   elsif site='goddess' then
     s.prompt:='box';
     s.boxes:=array(select prize from unnest(array['gold','jewels','key','empty']) prize order by game.luck());
     s.key_target:=game.key_pick();
     if s.key_target='sky' and game.route_hit('sky','izayoi') then s.key_target:='izayoi'; end if;
     s.source:='goddess';
   end if;
 elsif site in ('sky','izayoi') and not (card->>'forced')::boolean then
   s.destination:=site; s.source:=coalesce(card->>'source','');
 end if;
 if (card->>'ruin')::boolean then s.followup:='forge'; end if;
 if s.destination='' and s.followup<>'' and s.prompt='' then
   s.destination:=s.followup; s.source:='moon'; s.followup:='';
 end if;
 return game.resume(s);
end $$;

create or replace function game.plan_turn(s game.trail,area text,seed int,points int,a game.account) returns jsonb
language plpgsql volatile set search_path='' as $$
declare
 r game.explore_rule; p game.place; foe game.opponent;
 card jsonb; win game.trail; lost game.trail; prize jsonb:='{}';
 shift_ int:=1; stage int:=0; amount_ int:=0; jewel int:=0; pay int:=0;
 starts text:=''; promoted boolean:=false; golden boolean:=false; seen boolean:=false;
 mult int:=1; full_ boolean:=false; chance_turn boolean; offer text;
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
   'gauge_gain',coalesce(p.gauge,1),'gauge',s.gauge,'boost',s.boost,'blessing',s.blessing,
   'turns',s.turns,'chance',s.chance,'chance_length',s.chance_length,'tries',s.tries,'rolled_chance',chance_turn,
   'pity',greatest(0,r.sky_limit-s.pity),
   'gold',foe.gold+pay+case when s.rush='gold' then amount_ else 0 end,
   'jewels',jewel+case when s.rush='crimson' then amount_ else 0 end);
 win:=game.advance(s,card,true,r);
 lost:=game.advance(s,card,false,r);
 card:=card||jsonb_build_object('stops',p.id is not null or promoted or offer is not null or
          s.tries=1 or s.turns=1 or (card->>'ruin')::boolean,
   'lost_gauge',lost.gauge,'lost_boost',lost.boost,
   'next_gauge',win.gauge,'next_boost',win.boost,'next_pity',r.sky_limit-win.pity,'lost_pity',r.sky_limit-lost.pity);
 return jsonb_build_object('card',jsonb_strip_nulls(card),'enemy',foe,'won',win,'lost',lost,'offer',offer);
end $$;

-- A previous departure may still have unused rolls, including one reserved
-- special site. Upgrade that copy on read, also for a run settled after this
-- migration. Do not redraw foes, rewards, routes, tower answers or chest keys.
create or replace function game.open_journey() returns game.journey language plpgsql volatile set search_path='' as $$
declare j game.journey; s game.trail; won game.trail; lost game.trail; r game.explore_rule;
 plan jsonb; c jsonb; rolls jsonb:='[]'; face record;
begin
 select * into j from game.journey where user_id=game.uid() for update;
 if not found then
   insert into game.journey(user_id) values(game.uid()) returning * into j;
 end if;
 if j.pending#>'{rolls,0}' is null or j.pending#>'{rolls,0,card,lost_gauge}' is not null then
   return j;
 end if;
 select * into strict r from game.explore_rule;
 s:=jsonb_populate_record(null::game.trail,j.pending->'path');
 for plan in select value from jsonb_array_elements(j.pending->'rolls') loop
   c:=plan->'card';
   if c->>'site' is not null and (plan#>>'{enemy,guise}')::int in (11,12) then
     select p.title,p.story,o.name,o.guise,o.skill into strict face
       from game.place p join game.opponent o using(species) where p.id=c->>'site';
     c:=c||jsonb_build_object('title',face.title,'story',face.story);
     plan:=jsonb_set(plan,'{enemy}',(plan->'enemy')||
          jsonb_build_object('name',face.name,'guise',face.guise,'skill',face.skill));
   end if;
   won:=game.advance_meter(s,c,coalesce((c->>'battle_count')::int,1),r);
   lost:=game.advance_meter(s,c,1,r);
   c:=c||jsonb_build_object('gauge',s.gauge,'boost',s.boost,'next_gauge',won.gauge,'next_boost',won.boost,
                             'lost_gauge',lost.gauge,'lost_boost',lost.boost);
   plan:=plan||jsonb_build_object('card',c,
     'won',(plan->'won')||jsonb_build_object('gauge',won.gauge,'boost',won.boost),
     'lost',(plan->'lost')||jsonb_build_object('gauge',lost.gauge,'boost',lost.boost));
   rolls:=rolls||jsonb_build_array(plan);
   s:=jsonb_populate_record(null::game.trail,plan->'won');
 end loop;
 j.pending:=jsonb_set(j.pending,'{rolls}',rolls);
 return j;
end $$;
