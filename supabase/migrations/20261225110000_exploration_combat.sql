-- Ruleset 14 uses the snapshot's sprite family for basic enemy skills.
-- Existing species keep their old attributes and roll order. Environmental
-- effects are deterministic, never extra inputs supplied by the player.
create or replace function game.replay(moves text,job int,xp int,
    weapon game.gear,armor game.gear,charm game.gear,
    foe game.opponent,seed int,start_hp int default null,start_mp int default null,
    boost game.passives default row(0,false,0,0,0,0,0,0,0,'')::game.passives,
    origin game.stats default game.initial_stats(), details boolean default false)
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
 weight int:=weapon.weight+coalesce(armor.weight,0)+coalesce(charm.weight,0);
 speed int:=greatest(1,base.speed-weight);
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
 if moves is null or length(moves) not between 1 and 128 or job is null or job not between 0 and 4
    or xp is null or xp not between 0 and 9900 or seed is null or seed not between 1 and 2147483646
    or not (origin is not null) or hp not between 1 and base.hp or mp not between 0 and base.mp
    or weapon.slot is distinct from 'weapon' or armor.slot<>'armor' or charm.slot<>'accessory'
    or not (foe is not null) or foe.element not between 0 and 5 or foe.speed<1
    or foe.hp<=0 or foe.mp<0 or foe.attack<0 or foe.defense<0
    or foe.intelligence<0 or foe.faith<0 or foe.mystery<0 then return 'illegal'; end if;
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
 attack:=attack+weapon.power;
 for t in 1..length(moves) loop
    if foe.mechanic='orbit' and t>1 then
       foe.element:=1+foe.element%5;
       outgoing:=game.affinity(element,foe.element)::real/100::real;
       incoming:=game.affinity(foe.element,coalesce(armor.element,0))::real/100::real;
    end if;
    c:=substr(moves,t,1);
    if hp<=0 or enemy<=0 then return 'illegal'; end if;
    refresh:=false;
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
        armor_hit:=case when defense_break>0 then foe.defense*80/100 else foe.defense end;
        if t=1 and boost.first_rate>0 then
            rolls:=game.next_roll(rolls);
            if rolls%100<boost.first_rate then
                select r.rng,r.damage into rolls,damage from game.strike(
                    rolls,attack,intelligence,faith,armor_hit,foe.faith,false,false,
                    1::real,outgoing,hero_miss,crit_chance,weapon.multiplier) r;
                enemy:=greatest(0,enemy-damage);
            end if;
        end if;
        if enemy>0 then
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
            charge:=case when coalesce(boost.moves,'')='' or c<>'S' then 0 else least(3,charge+1) end;
        end if;
    end if;
    hero_weaken:=greatest(0,hero_weaken-1);
    if not refresh then defense_break:=greatest(0,defense_break-1); end if;
    if enemy>0 and foe.mechanic<>'still' then
        heavy:=t%3=0 and enemy_mp>=10;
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
        rival_weaken:=greatest(0,rival_weaken-1);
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
    end if;
    guard:=greatest(0,guard-1);
    if hp>0 and enemy>0 and poison>0 then
       enemy:=greatest(0,enemy-greatest(1,foe.hp/20));
       poison:=poison-1;
    end if;
    if hp>0 and enemy=0 and foe.mechanic='waves' and waves<foe.intensity then
       waves:=waves+1; enemy:=foe.hp; enemy_mp:=foe.mp;
       rival_weaken:=0; defense_break:=0; poison:=0;
    end if;
    if hp>0 and enemy>0 then
        if foe.mechanic='deadline' and t>=foe.intensity then hp:=0;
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
 end loop;
 if escaped or hp=0 or enemy=0 then
    hero_weaken:=0; rival_weaken:=0; guard:=0; defense_break:=0; poison:=0;
 end if;
 outcome:=case when escaped then 'fled' when enemy=0 then 'win' when hp=0 then 'loss' else 'unfinished' end;
 return outcome||':'||hp||':'||mp||':'||enemy||':'||hero_weaken||':'||rival_weaken||':'||enemy_mp
     ||case when details then ':'||charge||':'||guard||':'||defense_break||':'||poison else '' end;
end $$;
