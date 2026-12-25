-- Ruleset 15 follows the previous game's battle rules.
-- * The opening is a coin flip. First Strike adds 15 points instead of an extra attack.
-- * One turn holds 1 to 1+speed/80 actions, for either side.
-- * Techniques recharge by turns instead of by attacks, so extra actions do not help.
-- * The town's element raises (+5%) or lowers (-10%) the hero's attack and defense.
-- * Equipment weight cannot take speed below 10, and a lowered defense keeps its fraction.
alter table game.town add column element int check(element between 1 and 5);
update game.town t set element=v.element from (values
 ('Haarlen',4),('Galdobel',1),('Miolca',2),('Rievel',3),('Nemris',5),('Lusena',2),('Solvane',4),('Safra',1)
) v(id,element) where t.id=v.id;
alter table game.town alter column element set not null;

update game.ability set description='戦闘開始時、先攻になる確率+15%。' where id=25;

-- The percentage a town applies to an adventurer born under another element.
create function game.terrain(personal int,land int) returns int
language sql immutable set search_path='' as $$
 select case when personal=0 or land=0 then 100 when personal=land then 105
             when game.affinity(land,personal)>100 then 90 else 100 end
$$;

-- Drawn from the seed itself, apart from the battle's shared stream (Duel.HeroOpens).
create function game.hero_opens(seed int,bonus int) returns boolean
language sql immutable set search_path='' as $$
 select (((seed::bigint*826207203+2570781094) & 4294967295) >> 16)%100 < 50+bonus
$$;

-- The town cannot change while a run is open, but keep the value the player departed with.
alter table game.run add column terrain int not null default 100 check(terrain between 1 and 200);

drop function game.replay(text,int,int,game.gear,game.gear,game.gear,game.opponent,int,int,int,game.passives,game.stats,boolean);
create function game.replay(moves text,job int,xp int,
    weapon game.gear,armor game.gear,charm game.gear,
    foe game.opponent,seed int,start_hp int default null,start_mp int default null,
    boost game.passives default row(0,false,0,0,0,0,0,0,0,'')::game.passives,
    origin game.stats default game.initial_stats(), details boolean default false,
    terrain int default 100)
returns text language plpgsql immutable set search_path = '' as $$
declare
 base game.stats:=game.natural_stats(job,xp,origin);
 hp int:=coalesce(start_hp,base.hp);
 mp int:=coalesce(start_mp,base.mp);
 attack int:=base.attack;
 defense int:=base.defense+coalesce(armor.power,0);
 intelligence int:=base.intelligence+base.intelligence*boost.prayer/100;
 faith int:=base.faith+base.faith*boost.prayer/100;
 mystery int:=base.mystery;
 strike_rate int:=greatest(0,least(90,30::bigint+mystery-foe.mystery));
 heavy_rate int:=greatest(0,least(90,30::bigint+foe.mystery-mystery));
 hero_weaken int:=0; rival_weaken int:=0;
 enemy int:=foe.hp; enemy_mp int:=foe.mp; charge int:=case when coalesce(boost.moves,'')<>'' then 3 else 0 end; c text;
 guard int:=0; defense_break int:=0; poison int:=0; armor_hit int;
 price int; rate int; power int; refresh boolean; hero_magic boolean; element_rate real;
 escaped boolean:=false;
 turn int:=1; actions int:=0; swings int; opening boolean; spent boolean:=false;
 weight int:=weapon.weight+coalesce(armor.weight,0)+coalesce(charm.weight,0);
 speed int:=greatest(10,base.speed-weight);
 speed_gap int:=speed-foe.speed;
 accuracy int:=weapon.hit-90;
 hero_miss real;
 rival_miss real:=game.miss_chance(-speed_gap,0);
 element int:=coalesce(nullif(weapon.element,0),charm.element,0);
 outgoing real:=game.affinity(element,foe.element)::real/100::real;
 incoming real:=game.affinity(foe.element,coalesce(armor.element,0))::real/100::real;
 rival_magic boolean:=case when foe.mechanic in ('class','mirror') then foe.intensity in (3,4)
        else foe.guise in (3,7,10,12,13,17,18,22) end;
 waves int:=1; flood int;
 crit_chance real:=least(100,weapon.crit+case when foe.mechanic='critical' then foe.intensity else 0 end)::real/100::real;
 hero_power real;
 rival_power real:=case when rival_magic then 1.9 when foe.species=0 then 1.8 else 1.5 end;
 rolls bigint:=seed;
 heavy boolean; damage int; counter int; outcome text;
begin
 if moves is null or length(moves)>128 or terrain is null or terrain not between 1 and 200 or job is null or job not between 0 and 4
    or xp is null or xp not between 0 and 9900 or seed is null or seed not between 1 and 2147483646
    or not (origin is not null) or hp not between 1 and base.hp or mp not between 0 and base.mp
    or weapon.slot is distinct from 'weapon' or armor.slot<>'armor' or charm.slot<>'accessory'
    or not (foe is not null) or foe.element not between 0 and 5 or foe.speed<1
    or foe.hp<=0 or foe.mp<0 or foe.attack<0 or foe.defense<0
    or foe.intelligence<0 or foe.faith<0 or foe.mystery<0 then return 'illegal'; end if;
 opening:=foe.mechanic not in ('dance','boxes','visit','still','sleep')
   and not game.hero_opens(seed,boost.first_rate);
 -- Only the opponent's opening attack can end a battle without a command.
 if moves='' and not opening then return 'illegal'; end if;
 if foe.mechanic in ('dance','boxes','visit') then
    if moves<>'V' and not (foe.species=208 and moves in ('V1','V2','V3')) then return 'illegal'; end if;
    return 'win:'||hp||':'||mp||':0:0:0:'||enemy_mp;
 elsif foe.mechanic='sleep' and moves='L' then
    return 'fled:'||hp||':'||mp||':'||enemy||':0:0:'||enemy_mp;
 end if;
 if weapon.weapon_kind='staff' then attack:=intelligence; end if;
 if charm.bonus='attack' then attack:=attack+charm.power; end if;
 if charm.bonus='faith' then faith:=faith+charm.power; end if;
 if charm.bonus='accuracy' then accuracy:=accuracy+charm.power; end if;
 if charm.bonus='defense' then defense:=defense+charm.power; end if;
 hero_miss:=game.miss_chance(speed_gap,accuracy);
 attack:=round((attack+weapon.power)::real*(terrain::real/100::real))::int;
 defense:=round(defense::real*(terrain::real/100::real))::int;
 -- Round zero is the opponent's opening. It has no command and no heavy attack.
 for t in (case when opening then 0 else 1 end)..length(moves) loop
  if t>0 then
    if actions=0 and foe.mechanic='orbit' and turn>1 then
       foe.element:=1+foe.element%5;
       outgoing:=game.affinity(element,foe.element)::real/100::real;
       incoming:=game.affinity(foe.element,coalesce(armor.element,0))::real/100::real;
    end if;
    c:=substr(moves,t,1);
    if hp<=0 or enemy<=0 then return 'illegal'; end if;
    -- Speed decides the number of actions before the first one of the turn.
    if actions=0 then
        refresh:=false; spent:=false; actions:=1;
        if speed>=80 then
            rolls:=game.next_roll(rolls);
            actions:=1+rolls%(1+speed/80);
        end if;
    end if;
    actions:=actions-1;
    if c='F' then
        rolls:=game.next_roll(rolls);
        if rolls%2=0 then
            if t<>length(moves) then return 'illegal'; end if;
            escaped:=true;
            exit;
        end if;
    else
        -- Codes are the stable order in TechniqueCheck.ExportCareerBattles.
        -- P/B/D/M power, bash, guard, focus. Q/W/T quick, weak point, poison.
        -- H heal. R/I fire and ice. Reject every move outside this job's list.
        if c<>'S' and not (
          position(c in coalesce(boost.moves,''))>0 and (
          (c='N' and boost.strong_blow is true) or
          (job=1 and c in ('P','B','D','M')) or (job=2 and c in ('Q','W','T')) or
          (job=3 and c in ('R','I')) or (job=4 and c in ('H','D')))
        ) then return 'illegal'; end if;
        hero_magic:=c in ('R','I');
        rate:=case when c in ('S','M') then 0 when c in ('N','D','W') then 25
                   when c in ('P','T','I') then 39 else 29 end;
        price:=case when rate=0 then 0 else greatest(1,base.mp*rate*
          (case when hero_magic then 100-boost.discount else 100 end)/10000) end;
        if (c<>'S' and charge<3) or mp<price or (c='M' and mp=base.mp) or (c='H' and hp=base.hp)
            then return 'illegal'; end if;
        armor_hit:=case when defense_break>0 then foe.defense-foe.defense*20/100 else foe.defense end;
        mp:=mp-price;
        if c='D' then
            guard:=3;
        elsif c='M' then
            mp:=least(base.mp,mp+greatest(1,base.mp/10));
        elsif c='H' then
            hp:=least(base.hp,hp+greatest(1,faith*80/100));
        else
            -- A two-hit attack shares a roll and only splits the displayed damage.
            power:=case c when 'P' then 150 when 'Q' then 120 when 'W' then 70 when 'T' then 110
                          when 'R' then 190 when 'I' then 200 else 130 end;
            hero_power:=case when hero_magic then power::real/100::real
                else (power*weapon.skill_multiplier)::real/10000::real end;
            element_rate:=case when hero_magic then
                game.affinity(case c when 'R' then 1 else 2 end,foe.element)::real/100::real
                else outgoing end;
            select r.rng,r.damage into rolls,damage from game.strike(
                rolls,attack,intelligence,faith,armor_hit,foe.faith,c<>'S',hero_magic,
                hero_power,element_rate,hero_miss,crit_chance,weapon.multiplier,
                case when hero_magic then weapon.skill_multiplier::real/100::real else 1::real end) r;
            if hero_weaken>0 and damage>0 then damage:=greatest(1,(damage*80+50)/100); end if;
            enemy:=greatest(0,enemy-damage);
            if c='B' then guard:=greatest(guard,1); end if;
            if enemy>0 and c in ('N','W','T') and damage>0 then
                rolls:=game.next_roll(rolls);
                rate:=case when c='W' then greatest(0,least(90,100+mystery-foe.mystery))
                         else strike_rate end;
                if rolls%100<rate then
                    if c='W' then defense_break:=3; refresh:=true;
                    elsif c='T' then poison:=5;
                    else rival_weaken:=3; end if;
                end if;
            end if;
        end if;
        if c<>'S' then charge:=0; spent:=true; end if;
    end if;
    -- Another action of the same turn. Nothing else advances until the last one.
    if enemy>0 and actions>0 then continue; end if;
    actions:=0;
    -- The turn that used a technique does not count towards its recharge.
    if coalesce(boost.moves,'')<>'' and not spent then charge:=least(3,charge+1); end if;
    hero_weaken:=greatest(0,hero_weaken-1);
    if not refresh then defense_break:=greatest(0,defense_break-1); end if;
  end if;
    if enemy>0 and foe.mechanic<>'still' then
      swings:=1;
      if foe.speed>=80 then
        rolls:=game.next_roll(rolls);
        swings:=1+rolls%(1+foe.speed/80);
      end if;
      for n in 1..swings loop
        exit when hp=0 or enemy=0;
        -- Only the first attack of the opponent's turn can be heavy.
        heavy:=t>0 and n=1 and turn%3=0 and enemy_mp>=10;
        if heavy then enemy_mp:=enemy_mp-10; end if;
        armor_hit:=case when guard>0 then defense*120/100 else defense end;
        select r.rng,r.damage into rolls,counter from game.strike(
          rolls,foe.attack,foe.intelligence,foe.faith,armor_hit,faith,heavy,heavy and rival_magic,
          rival_power,incoming,rival_miss,.10::real,150) r;
        if rival_weaken>0 and counter>0 then counter:=greatest(1,(counter*80+50)/100); end if;
        if counter>0 and boost.parry>0 then
            rolls:=game.next_roll(rolls);
            if rolls%100<boost.parry then counter:=0; end if;
        end if;
        if counter>0 and boost.dodge>0 then
            rolls:=game.next_roll(rolls);
            if rolls%100<boost.dodge then counter:=0; end if;
        end if;
        hp:=greatest(0,hp-counter);
        if hp>0 and heavy and counter>0 then
            rolls:=game.next_roll(rolls);
            if rolls%100<heavy_rate then hero_weaken:=3; end if;
        end if;
        if hp>0 and counter>0 and boost.counter_rate>0 then
            rolls:=game.next_roll(rolls);
            if rolls%100<boost.counter_rate then
                select r.rng,r.damage into rolls,damage from game.strike(
                    rolls,attack,intelligence,faith,foe.defense,foe.faith,false,false,
                    1::real,outgoing,hero_miss,crit_chance,weapon.multiplier) r;
                if hero_weaken>0 and damage>0 then damage:=greatest(1,(damage*80+50)/100); end if;
                enemy:=greatest(0,enemy-damage);
            end if;
        end if;
      end loop;
      rival_weaken:=greatest(0,rival_weaken-1);
    end if;
    if t>0 then guard:=greatest(0,guard-1); end if;
    if hp>0 and enemy>0 and poison>0 then
       enemy:=greatest(0,enemy-greatest(1,foe.hp/20));
       poison:=poison-1;
    end if;
    if hp>0 and enemy=0 and foe.mechanic='waves' and waves<foe.intensity then
       waves:=waves+1; enemy:=foe.hp; enemy_mp:=foe.mp;
       rival_weaken:=0; defense_break:=0; poison:=0;
    end if;
    if t=0 then continue; end if;
    if hp>0 and enemy>0 then
        if foe.mechanic='deadline' and turn>=foe.intensity then hp:=0;
        elsif foe.mechanic='flood' then
           flood:=greatest(1,base.hp*foe.intensity/100);
           hp:=greatest(0,hp-flood);
        end if;
    end if;
    if hp>0 and enemy>0 then
        if hp<base.hp and boost.regen>0 then
            rolls:=game.next_roll(rolls);
            hp:=least(base.hp,hp+rolls%(base.hp*boost.regen/100+1));
        end if;
        if mp<base.mp and boost.prayer>0 then
            rolls:=game.next_roll(rolls);
            mp:=least(base.mp,mp+rolls%(base.mp*boost.prayer/100+1));
        end if;
    end if;
    turn:=turn+1;
 end loop;
 if escaped or hp=0 or enemy=0 then
    hero_weaken:=0; rival_weaken:=0; guard:=0; defense_break:=0; poison:=0;
 end if;
 outcome:=case when escaped then 'fled' when enemy=0 then 'win' when hp=0 then 'loss' else 'unfinished' end;
 return outcome||':'||hp||':'||mp||':'||enemy||':'||hero_weaken||':'||rival_weaken||':'||enemy_mp
     ||case when details then ':'||charge||':'||guard||':'||defense_break||':'||poison else '' end;
end $$;

create or replace function game.guardian(p game.place,area text,stage int,a game.account) returns game.opponent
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
     foe.speed:=greatest(10,player.speed-(kit.blade).weight-coalesce((kit.guard_).weight,0)-coalesce((kit.charm).weight,0));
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

create or replace function game.depart(op_id uuid,rev bigint,destination text default 'bridge',quest text default null)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid(); slot uuid; batch int[]; gate text; target game.opponent;
 owner_ game.account; j game.journey; s game.trail; reserve_ int;
 plan jsonb; plans_ jsonb; cache jsonb; cards jsonb:='[]'; seed_ int;
 foes game.opponent[]; bounty game.hunt; item_price int; points int; held int;
 body jsonb:=case when quest is null then jsonb_build_array('depart',rev,destination)
                  else jsonb_build_array('depart',rev,destination,quest) end;
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select d.required_hunt,d.job_points into gate,points from game.destination d where d.area=destination;
 if not found then raise exception 'unknown destination'; end if;
 -- Only an active quest for this exact field may start its own gate battle.
 if gate is not null and gate is distinct from quest and not exists(
    select 1 from game.hunt_progress where user_id=u and hunt_id=gate and cleared
 ) then raise exception 'field locked'; end if;
 -- Each battle costs one stamina. Reserve up to ten now; settle returns the unused part.
 perform game.refresh_stamina();
 select stamina into strict held from game.account where user_id=u;
 if held<1 then raise exception 'no stamina'; end if;
 batch:=game.issue_seeds();
 batch:=batch[1:least(cardinality(batch),held)];
 reserve_:=cardinality(batch);
 if quest is null and destination in ('grassland','mine') then
   select * into strict owner_ from game.account where user_id=u;
   j:=game.open_journey(); s:=j.path;
   if j.pending->'path'=to_jsonb(s) and j.area=destination and (j.pending->>'job')::int=owner_.job then
      cache:=j.pending->'rolls';
   elsif j.pending->'rolls'->0->'card'->>'site' in ('sky','izayoi') then
      if (j.pending->'rolls'->0->'card'->>'forced')::boolean then
        s.retry_sky:=j.pending->'rolls'->0->'card'->>'site';
      else
        s.destination:=j.pending->'rolls'->0->'card'->>'site';
      end if;
   end if;
   plans_:='[]';
   for i in 1..reserve_ loop
     plan:=cache->(i-1);
     if plan is null then
        plan:=game.plan_turn(s,destination,batch[i],points,owner_);
     else
        batch[i]:=(plan->>'seed')::int;
        if i=reserve_ and jsonb_array_length(cache)>reserve_ then
          -- A low-stamina return must not discard the rest of the original draw.
          plan:=plan||jsonb_build_object('reserve_tail',(select jsonb_agg(value order by n)
               from jsonb_array_elements(cache) with ordinality q(value,n) where n>reserve_));
        end if;
     end if;
     target:=jsonb_populate_record(null::game.opponent,plan->'enemy');
     foes:=array_append(foes,target);
     plans_:=plans_||jsonb_build_array(plan-'enemy'-'seed');
     cards:=cards||jsonb_build_array((plan->'card')||jsonb_build_object('foe',target));
     s:=jsonb_populate_record(null::game.trail,plan->'won');
     if (plan->'card'->>'stops')::boolean then batch:=batch[1:i]; exit; end if;
   end loop;
 elsif quest is null then
   foes:=array(select game.encounter(destination,batch[i]) from generate_subscripts(batch,1) i order by i);
 else
   select q.* into bounty from game.hunt q join game.hunt_progress p on q.id=p.hunt_id
    where q.id=quest and q.area=destination and p.user_id=u and not p.cleared;
   if not found then raise exception 'hunt not active'; end if;
   select * into strict target from game.opponent where species=bounty.target;
   target.gold:=bounty.gold;
   points:=1; -- A single contract fight is independent of the field's regular encounters.
   if bounty.reward_item is not null then
     select coalesce((select cost from game.catalog where shop='storefront' and item=bounty.reward_item),0) into item_price;
   end if;
   batch:=batch[1:1]; reserve_:=1;
   foes:=array[target];
 end if;
 if plans_ is null then
   for i in 1..cardinality(batch) loop
     target:=foes[i]; target.job_points:=points;
     cards:=cards||jsonb_build_array(jsonb_build_object('foe',target,'gold',target.gold,'shift',1));
   end loop;
 end if;
 update game.account set stamina=stamina-reserve_ where user_id=u;
 -- Store prices, gear and opponent stats before returning any seeds.
 insert into game.run(user_id,revision,ruleset,area,job_points,hunt_id,reward_item,reward_price,job,start_xp,start_hp,start_mp,boost,origin,weapon,armor,accessory,opponents,seeds,stamina,plans,terrain)
   select u,rev+1,15,destination,points,quest,bounty.reward_item,item_price,a.job,a.experience,a.hp,a.mp,game.bonuses(a.job,t.learned,
            (select f.learned from game.training f where f.user_id=u and f.job=0)),a.origin,
          game.battle_gear('weapon',w,a.personal_element),game.battle_gear('armor',d,a.personal_element),
          game.battle_gear('accessory',c,a.personal_element),foes,batch,reserve_,plans_,
          game.terrain(a.personal_element,(select element from game.town where id=a.town))
   from game.account a
   left join game.training t using(user_id,job)
   join game.gear w on a.equipped=w.item and w.slot='weapon'
   left join game.gear d on a.armor=d.item and d.slot='armor'
   left join game.gear c on a.accessory=c.item and c.slot='accessory'
   where a.user_id=u returning id,seeds into strict slot,batch;
 return game.record(op_id,body,jsonb_build_object('run_id',slot,'area',destination,'hunt',quest,'job_points_per_win',points,'seeds',batch,'reserved',reserve_,'battles',cards));
end $$;

-- An open run from an older ruleset can only be abandoned, which the client does on restart.
create or replace function game.settle(op_id uuid,rev bigint,slot uuid,acts text[])
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid(); runrow game.run; outcome text; wins int:=0; total bigint:=0; value int; xp int; gain int;
 points_left int; points int; total_points int:=0;
 enemy game.opponent; verdict text[]; remaining_hp int; remaining_mp int;
 card jsonb; plan jsonb; trail_ game.trail; prize jsonb; stone int; gems int;
 all_gems int:=0; all_stones int:=0; drops jsonb:='[]'; r game.explore_rule;
 caps game.stats; body jsonb; result jsonb;
begin
 if cardinality(acts) is null or cardinality(acts) not between 1 and 10 or array_ndims(acts)<>1 or array_lower(acts,1)<>1 then
    raise exception 'bad battle count';
 end if;
 if exists (select 1 from unnest(acts) as m where m is null or octet_length(m)>128) then
    raise exception 'invalid combat';
 end if;
 body:=jsonb_build_array('settle',rev,slot,acts);
 result:=game.prior(op_id,rev,body);
 if result is not null then return result; end if;
 select * into runrow from game.run where user_id=u and id=slot and revision=rev and not closed and ruleset=15 for update;
 if not found then raise exception 'inactive run'; end if;
 if cardinality(acts)>cardinality(runrow.opponents) then raise exception 'bad battle count'; end if;
 points_left:=2147483647-coalesce((select earned from game.training where user_id=u and job=runrow.job),0);
 -- Caps cannot change while a run is open, so the account still holds the departure's.
 select (a.caps).* into strict caps from game.account a where a.user_id=u;
 if runrow.plans is not null then
   select * into strict r from game.explore_rule;
 end if;
 xp:=runrow.start_xp; remaining_hp:=runrow.start_hp; remaining_mp:=runrow.start_mp;
 for i in 1..cardinality(acts) loop
    enemy:=runrow.opponents[i];
    verdict:=string_to_array(game.replay(acts[i],runrow.job,xp,runrow.weapon,runrow.armor,
      runrow.accessory,enemy,runrow.seeds[i],remaining_hp,remaining_mp,runrow.boost,
      game.fit_origin(runrow.job,xp,runrow.origin,caps),false,runrow.terrain),':');
    outcome:=verdict[1];
    if outcome is null or outcome not in ('win','loss','fled') or (outcome<>'win' and i<>cardinality(acts)) then
       raise exception 'invalid combat';
    end if;
    remaining_hp:=greatest(1,verdict[2]::int);
    remaining_mp:=verdict[3]::int;
    plan:=runrow.plans->(i-1); card:=plan->'card'; prize:=null;
    gems:=0; stone:=0;
    if plan is not null then
      trail_:=jsonb_populate_record(null::game.trail,plan->(case when outcome='win' then 'won' else 'lost' end));
      perform game.arrived(card,acts[i],outcome='win');
      if plan->>'offer' is not null then
        delete from game.offer where user_id=u and expires<=now();
        insert into game.offer(user_id,item,price,expires)
          select u,c.item,c.cost::bigint*r.witch_percent/100,now()+make_interval(hours=>r.witch_hours)
           from game.catalog c where shop='storefront' and c.item=plan->>'offer';
      end if;
      if outcome='win' then
        gems:=(card->>'jewels')::int;
        if card->>'site'='forge' then stone:=1;
        elsif card->>'site'='falls' and not (card->>'maxed')::boolean then
          caps:=game.waterfall();
        elsif card->>'chest' is not null then
          -- The only roll made after departure: the item inside a guaranteed chest.
          prize:=game.open_chest(card->>'chest');
          drops:=drops||jsonb_build_array(prize);
        end if;
      end if;
    end if;
    all_gems:=all_gems+gems; all_stones:=all_stones+stone;
    value:=case when outcome='win' then coalesce((card->>'gold')::int,enemy.gold) else 0 end;
    gain:=case when outcome='win' then least(9900-xp,enemy.xp) else 0 end;
    if outcome='win' then wins:=wins+1; end if;
    points:=case when outcome='win' then least(case when plan is null then runrow.job_points else enemy.job_points end,points_left) else 0 end;
    total_points:=total_points+points;
    points_left:=points_left-points;
    insert into game.reward(user_id,run_id,seq,amount,xp,job_pt,site,jewels,stones,rush,tier,artifact,outcome,shift,bonus_gold,bonus_jewels)
      values (u,slot,i,value,gain,points,card->>'site',gems,stone,card->>'rush',coalesce((card->>'tier')::int,0),
          prize->>'code',outcome,coalesce((card->>'shift')::int,1),
          case when outcome='win' and card->>'rush'='gold' then (card->>'amount')::int else 0 end,
          case when outcome='win' and card->>'rush'='crimson' then (card->>'amount')::int else 0 end);
    xp:=xp+gain;
    total:=total+value;
 end loop;
 if runrow.plans is not null then
   perform game.keep_plans(runrow,cardinality(acts),trail_);
   update game.journey set jewels=jewels+all_gems,stones=stones+all_stones where user_id=u;
 end if;
 update game.run set closed=true where id=slot and user_id=u;
 update game.account set gold=gold+total,experience=xp,hp=remaining_hp,mp=remaining_mp
  where user_id=u and experience=runrow.start_xp and job=runrow.job and origin=runrow.origin
    and hp=runrow.start_hp and mp=runrow.start_mp;
 if not found then raise exception 'inconsistent start'; end if;
 -- Battles that never started give their stamina back, up to the cap. A forfeited run does not.
 perform game.refresh_stamina();
 update game.account set stamina=greatest(stamina,least((game.stamina_now()).cap,stamina+greatest(0,runrow.stamina-cardinality(acts))))
   where user_id=u;
 if wins>0 then
    if runrow.hunt_id is not null then
       update game.hunt_progress set cleared=true where user_id=u and hunt_id=runrow.hunt_id and not cleared;
       if not found then raise exception 'hunt not active'; end if;
       if runrow.reward_item is not null then
          insert into game.owned(user_id,item,paid) values(u,runrow.reward_item,runrow.reward_price)
            on conflict(user_id,item) do nothing;
       end if;
    end if;
    insert into game.training as t(user_id,job,earned) values (u,runrow.job,total_points)
    on conflict(user_id,job) do update set earned=least(2147483647,t.earned::bigint+excluded.earned);
 end if;
 return game.record(op_id,body,jsonb_build_object('run_id',slot,'battles',cardinality(acts),'reward',total,'job_gain',total_points,
        'drops',drops,'gems',all_gems,'stones',all_stones,'journey',game.journey_view(),
        'hunt',runrow.hunt_id,'reward_item',case when wins=1 then runrow.reward_item end));
end $$;

revoke execute on function game.terrain(int,int),game.hero_opens(int,int),
 game.replay(text,int,int,game.gear,game.gear,game.gear,game.opponent,int,int,int,game.passives,game.stats,boolean,int) from public,anon,authenticated;
grant execute on function game.terrain(int,int),game.hero_opens(int,int),
 game.replay(text,int,int,game.gear,game.gear,game.gear,game.opponent,int,int,int,game.passives,game.stats,boolean,int) to game_rules;

notify pgrst,'reload schema';
