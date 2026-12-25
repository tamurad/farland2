-- Resolve the destination before choosing any omens. Use the same conditional
-- likelihoods as game.omen_odds. One row per field (or chance) draw, no client RNG.
create function game.jewel_shift(site text) returns int language plpgsql volatile set search_path='' as $$
declare r game.explore_rule; x float8;
begin
 if not exists(select 1 from game.place where id=site and can_shift) then return 1; end if;
 select * into strict r from game.explore_rule;
 x:=game.luck();
 if x<1.0/r.rainbow_shift_in then return r.rainbow_factor; end if;
 if x<1.0/r.rainbow_shift_in+1.0/r.gold_shift_in then return r.gold_factor; end if;
 return 1;
end $$;

create function game.key_pick() returns text language plpgsql volatile set search_path='' as $$
declare x int; k record;
begin
 select game.pick_int(1,sum(weight)::int) into x from game.key_route;
 for k in select * from game.key_route order by site loop
   x:=x-k.weight;
   if x<=0 then return k.site; end if;
 end loop;
 raise exception 'no key routes';
end $$;

create function game.signals(p game.place) returns jsonb language plpgsql volatile set search_path='' as $$
declare
 x float8:=game.luck(); link record; destination text; hit boolean:=false;
 sky text; guide text; confirmed boolean; reverse_ boolean; r game.explore_rule;
begin
 for link in select * from game.place_route where source=p.id and kind='route' order by target loop
   x:=x-link.numerator::float8/link.denominator;
   if x<0 then destination:=link.target; hit:=link.jackpot; exit; end if;
 end loop;
 if not found then return '{}'::jsonb; end if;
 select * into strict r from game.explore_rule;
 x:=game.luck()*100;
 for link in select * from game.sky_rate order by color loop
   x:=x-case when hit then link.hit when destination is null then link.miss else link.step end;
   if x<0 then sky:=link.color; exit; end if;
 end loop;
 x:=game.luck();
 for link in select * from game.guide_weights(p.id,destination) order by icon loop
   x:=x-link.chance;
   if x<0 then guide:=link.icon; exit; end if;
 end loop;
 confirmed:=destination is not null and destination=p.sign_for and game.pick_int(1,r.sign_in)=1;
 reverse_:=hit and game.pick_int(1,r.reversal_in)=1;
 return jsonb_build_object('sky',sky,'guide',guide,'confirmed',case when confirmed then p.sign end,
     'jackpot',hit,'reversal',reverse_,'target',destination,'target_name',(select title from game.place where id=destination),
     'next_shift',game.jewel_shift(destination),
     'routes',(select jsonb_agg(jsonb_build_object('name',d.title,'id',d.id,
            'percent',round(100.0*l.numerator/l.denominator,3),'jackpot',l.jackpot) order by l.jackpot desc,d.position)
          from game.place_route l join game.place d on d.id=l.target where l.source=p.id and l.kind='route'));
end $$;

create function game.rush_roll(kind text) returns jsonb language plpgsql volatile set search_path='' as $$
declare x int; prize game.rush_prize;
begin
 select game.pick_int(1,sum(weight)::int) into x from game.rush_prize where rush=kind;
 for prize in select * from game.rush_prize where rush=kind order by tier desc loop
   x:=x-prize.weight;
   if x<=0 then
     return jsonb_build_object('tier',prize.tier,'amount',game.pick_int(prize.low,prize.high),'rush',kind);
   end if;
 end loop;
 raise exception 'no rush prizes';
end $$;

-- Difficulty is based on the expedition, not the placeholder sprite. Class
-- duels use the profession / natural stats of the recorded character.
create function game.guardian(p game.place,area text,stage int,a game.account) returns game.opponent
language plpgsql stable set search_path='' as $$
declare
 foe game.opponent; model game.opponent; player game.stats; rank_ int; kit record;
begin
 select * into strict foe from game.opponent where species=p.species;
 if foe.mechanic in ('dance','visit','boxes') then
   foe.gold:=0; foe.xp:=0; foe.hp:=1; foe.attack:=0; foe.mp:=0;
   return foe;
 end if;
 rank_:=case when p.id='tower' then stage+1 when p.id='spring' then 1
             else least(9,p.stars+1) end;
 select * into strict model from game.opponent where species=rank_+case when area='mine' then 12 else 0 end;
 foe.hp:=model.hp; foe.mp:=model.mp; foe.attack:=model.attack; foe.defense:=model.defense;
 foe.speed:=model.speed; foe.faith:=model.faith; foe.intelligence:=model.intelligence;
 foe.mystery:=model.mystery; foe.level:=model.level; foe.gold:=model.gold; foe.xp:=model.xp;
 if foe.mechanic='armor' then foe.defense:=foe.defense+foe.defense/2;
 elsif foe.mechanic='weak' then foe.hp:=greatest(1,foe.hp/2); foe.attack:=foe.attack/2;
 elsif foe.mechanic='waves' then foe.hp:=foe.hp*2/3;
 elsif foe.mechanic='tower' then
   foe.name:=foe.name||'・'||stage||'階'; foe.intensity:=stage;
   foe.hp:=(case when area='mine' then 105 else 30 end)+stage*18;
   foe.attack:=(case when area='mine' then 25 else 12 end)+stage*3;
   foe.defense:=(case when area='mine' then 10 else 2 end)+stage*2;
   foe.level:=(case when area='mine' then 10 else 0 end)+stage;
 elsif foe.mechanic in ('class','mirror') then
   player:=game.natural_stats(a.job,a.experience,game.fit_origin(a.job,a.experience,a.origin,a.caps));
   foe.name:=case when p.id='mirror' then coalesce(a.player_name,'剣士')||'の影'
                else (select name from game.job where id=a.job)||'の英霊' end;
   foe.hp:=player.hp; foe.mp:=player.mp; foe.attack:=player.attack; foe.defense:=player.defense;
   foe.speed:=player.speed; foe.faith:=player.faith; foe.intelligence:=player.intelligence;
   foe.mystery:=player.mystery; foe.level:=1+a.experience/100; foe.element:=a.personal_element;
   foe.intensity:=a.job;
   select coalesce((select sk.name from game.job_skill js join game.skill sk using(move)
              where js.job=a.job order by js.position limit 1),foe.skill) into foe.skill;
   if foe.mechanic='mirror' then
     select game.battle_gear('weapon',w,a.personal_element) blade,
            game.battle_gear('armor',d,a.personal_element) guard_,
            game.battle_gear('accessory',c,a.personal_element) charm,
            game.bonuses(a.job,b.learned,(select f.learned from game.training f where f.user_id=a.user_id and f.job=0)) passive
      into strict kit from game.gear w
       left join game.gear d on d.item=a.armor
       left join game.gear c on c.item=a.accessory
       left join game.training b on b.job=a.job and b.user_id=a.user_id
      where w.item=a.equipped;
     foe.intelligence:=player.intelligence+player.intelligence*(kit.passive).prayer/100;
     foe.faith:=player.faith+player.faith*(kit.passive).prayer/100;
     foe.attack:=case when (kit.blade).weapon_kind='staff' then foe.intelligence else player.attack end+(kit.blade).power;
     foe.defense:=player.defense+coalesce((kit.guard_).power,0);
     foe.speed:=greatest(1,player.speed-(kit.blade).weight-coalesce((kit.guard_).weight,0)-coalesce((kit.charm).weight,0));
     if (kit.charm).bonus='attack' then foe.attack:=foe.attack+(kit.charm).power;
     elsif (kit.charm).bonus='defense' then foe.defense:=foe.defense+(kit.charm).power;
     elsif (kit.charm).bonus='faith' then foe.faith:=foe.faith+(kit.charm).power; end if;
     if a.job=0 and (kit.passive).moves like '%N%' then foe.skill:='強打'; end if;
   end if;
 elsif foe.mechanic='still' then foe.speed:=1; foe.attack:=0;
 end if;
 if p.stars=7 then foe.gold:=0; foe.xp:=0; end if;
 return foe;
end $$;
-- A guaranteed sky interrupts a promised route for a single battle.
-- Preserve the next floor, branch and multiplier until the chest is won.
alter type game.trail add attribute retry_sky text, add attribute chance_length int cascade;
create or replace function game.empty_trail() returns game.trail language sql immutable set search_path='' as $$
 select row(0,0,0,0,0,'',0,false,false,'{}','','',0,'{}','','',0,'','','','{}','','',1,'',0)::game.trail
$$;
create or replace function game.resume(path game.trail) returns game.trail
language plpgsql stable set search_path='' as $$
declare r game.explore_rule;
begin
 if path.tries=0 and cardinality(path.chances)>0 then
   select * into strict r from game.explore_rule;
   path.chance:=path.chances[1]; path.chances:=path.chances[2:];
   path.tries:=r.rush_turns+r.blessing_turns*path.blessing;
   path.chance_length:=path.tries; path.blessing:=0;
 elsif path.tries=0 and path.turns=0 and path.extension='' and cardinality(path.queue)>0 then
   select * into strict r from game.explore_rule;
   path.from_key:=left(path.queue[1],1)='*';
   path.rush:=ltrim(path.queue[1],'*'); path.queue:=path.queue[2:];
   path.turns:=r.rush_turns+r.blessing_turns*path.blessing;
   path.extended:=false; path.blessing:=0;
 end if;
 return path;
end $$;

create function game.arrival(s game.trail,area text,r game.explore_rule) returns jsonb
language plpgsql volatile set search_path='' as $$
declare site text:=nullif(s.destination,''); x float8; prob float8:=0; m record; entrance text;
 hit boolean:=false; forced boolean:=false; end_miss boolean:=false;
 factor int:=case when s.boost>0 and s.tries=0 and s.turns=0 then r.boost_factor else 1 end;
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
     for m in select z.site,z.boostable,
         (case when z.boostable then factor else 1 end)::float8/z.one_in rate
         from game.place_rate z where area<>'grassland' or z.grass order by z.site loop
       prob:=prob+m.rate;
       if site is null and x<prob then site:=m.site; end if;
     end loop;
     if prob>1 then raise exception 'entrance odds exceed one'; end if;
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

-- Advance one consumed battle only. Never grant a second reward for a retry.
-- Choice answers and key destinations exist exclusively in this private trail.
create function game.advance(s game.trail,card jsonb,win boolean,r game.explore_rule) returns game.trail
language plpgsql volatile set search_path='' as $$
declare site text:=coalesce(card->>'site',''); rush_ text:=coalesce(card->>'starts','');
 stage int:=coalesce((card->>'floor')::int,0);
 chance_turn boolean:=(card->>'rolled_chance')::boolean;
begin
 if (card->>'forced')::boolean then
   s.retry_sky:=case when win then '' else site end;
 else
   s.destination:=''; s.source:=''; s.floor:=0; s.shift:=1;
 end if;
 s.dry:=case when site='forest' then 0 else least(r.forest_limit,s.dry+1) end;
 s.pity:=case when win and site in ('sky','izayoi') then 0 else least(r.sky_limit,s.pity+1) end;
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
 elsif s.boost>0 and stage<2 then
   s.boost:=s.boost-1;
 end if;
 s.gauge:=s.gauge+(card->>'gauge_gain')::int;
 if s.gauge>=r.gauge_max then
   s.gauge:=s.gauge-r.gauge_max; s.boost:=s.boost+r.boost_turns;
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

-- Public fields are separate from the two continuation states. The server
-- retains the latter and selects one only after replaying the submitted moves.
create function game.plan_turn(s game.trail,area text,seed int,points int,a game.account) returns jsonb
language plpgsql volatile set search_path='' as $$
declare
 r game.explore_rule; p game.place; foe game.opponent;
 card jsonb; win game.trail; lost game.trail; prize jsonb:='{}';
 shift_ int:=1; stage int:=0; amount_ int:=0; jewel int:=0; pay int:=0;
 starts text:=''; promoted boolean:=false; golden boolean:=false; seen boolean:=false;
 full_ boolean:=false; chance_turn boolean; offer text;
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
 foe.job_points:=points;
 card:=card||prize||jsonb_build_object(
   'title',p.title,'stars',p.stars,'story',p.story,'honor',p.honor,'seen',seen,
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
   'next_gauge',win.gauge,'next_boost',win.boost,'next_pity',r.sky_limit-win.pity,'lost_pity',r.sky_limit-lost.pity);
 return jsonb_build_object('card',jsonb_strip_nulls(card),'enemy',foe,'won',win,'lost',lost,'offer',offer);
end $$;

grant usage,create on schema game to game_rules;
alter function game.jewel_shift(text) owner to game_rules;
revoke execute on function game.jewel_shift(text) from public,anon,authenticated;
alter function game.key_pick() owner to game_rules;
revoke execute on function game.key_pick() from public,anon,authenticated;
alter function game.signals(game.place) owner to game_rules;
revoke execute on function game.signals(game.place) from public,anon,authenticated;
alter function game.rush_roll(text) owner to game_rules;
revoke execute on function game.rush_roll(text) from public,anon,authenticated;
alter function game.guardian(game.place,text,int,game.account) owner to game_rules;
revoke execute on function game.guardian(game.place,text,int,game.account) from public,anon,authenticated;
alter function game.arrival(game.trail,text,game.explore_rule) owner to game_rules;
revoke execute on function game.arrival(game.trail,text,game.explore_rule) from public,anon,authenticated;
alter function game.advance(game.trail,jsonb,boolean,game.explore_rule) owner to game_rules;
revoke execute on function game.advance(game.trail,jsonb,boolean,game.explore_rule) from public,anon,authenticated;
alter function game.plan_turn(game.trail,text,int,int,game.account) owner to game_rules;
revoke execute on function game.plan_turn(game.trail,text,int,int,game.account) from public,anon,authenticated;
revoke create on schema game from game_rules;
