-- 暁鐘の神殿 is a normal expedition. The submerged temple remains a separate
-- special encounter. Existing runs retain their recorded opponents and payouts.
insert into game.opponent(species,element,hp,mp,attack,defense,speed,intelligence,faith,mystery,
 gold,xp,name,skill,level,job_points,guise) values
 (24,5,212,50,53,17,32,39,20,33,3100,45,'残照の亡霊','黄昏の灯',15,1,24),
 (25,4,285,20,56,25,21,21,15,21,2600,47,'暁の衛兵','陽盾突き',16,1,25),
 (26,4,290,30,59,24,24,28,31,22,3400,50,'蒼刃の聖騎士','蒼月斬',17,1,26),
 (27,3,336,20,60,28,20,26,21,27,3500,52,'首なしの槍騎兵','冥騎突貫',18,1,27),
 (28,3,276,30,63,22,35,24,15,25,3500,53,'鈴羽グリフォン','旋風爪',18,1,28),
 (29,5,248,70,52,21,28,48,34,37,2900,54,'蝕の祭司','日蝕の祈り',19,1,29),
 (30,1,296,30,69,22,30,34,17,28,3800,56,'劫火の魔人','紅蓮砕き',20,1,30),
 (31,0,390,20,58,33,16,20,28,19,3600,58,'青銅冠の巨像','王の鉄槌',21,1,31),
 (32,2,280,80,54,24,31,52,38,35,4000,59,'霜華の女王','白夜の吹雪',22,1,32),
 (33,1,350,50,66,27,29,48,34,39,4300,60,'暁光竜','天光の息吹',23,1,33),
 (34,1,410,40,74,30,29,30,27,34,0,60,'鎮鐘の獅子','破鐘の牙',25,1,34);

-- A contract may unlock its own route only after an earlier contract is cleared.
-- The destination and its gate already have a composite FK in the other direction.
alter table game.hunt drop constraint hunt_area_check,
 add foreign key(area) references game.destination(area),
 add column prerequisite text references game.hunt(id) check(prerequisite<>id);
insert into game.destination(area,job_points) values ('sanctuary',3);
insert into game.hunt(id,area,target,gold,title,brief,completed,starter_level,prerequisite)
 values ('bell_lion','sanctuary',34,10000,'暁を閉ざす獅子',
 '坑道の先、山頂の神殿で朝の鐘が途絶えた。参道を守る鎮鐘の獅子を討ち、鐘守たちの道を開いてくれ。',
 '鎮鐘の獅子は静かに眠りについた。雲を越え、澄んだ鐘の音がふもとの街に朝を告げる。',55,'blackhorn');
update game.destination set required_hunt='bell_lion' where area='sanctuary';
insert into game.special_rate(area,species,tickets,position) values
 ('sanctuary',12,2,1),('sanctuary',11,4,2);

create or replace function game.accept_hunt(op_id uuid,rev bigint,quest text)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid(); gate text; previous_ text;
 body jsonb:=jsonb_build_array('accept_hunt',rev,quest);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select d.required_hunt,q.prerequisite into gate,previous_ from game.hunt q join game.destination d using(area) where q.id=quest;
 if not found then raise exception 'unknown hunt'; end if;
 if previous_ is not null and not exists(
   select 1 from game.hunt_progress where user_id=u and hunt_id=previous_ and cleared
 ) then raise exception 'prerequisite hunt incomplete'; end if;
 if gate is not null and gate<>quest and not exists(
   select 1 from game.hunt_progress where user_id=u and hunt_id=gate and cleared
 ) then raise exception 'field locked'; end if;
 insert into game.hunt_progress(user_id,hunt_id) values(u,quest) on conflict do nothing;
 if not found then raise exception 'hunt already accepted'; end if;
 return game.record(op_id,body,jsonb_build_object('hunt',quest));
end $$;

-- Keep ordinary species in one ordered list, shared with the field award.
-- Common rare monsters, contract targets and special sites have no field section.
alter table game.bestiary_section add column quantity int not null default 1 check(quantity>0);
update game.bestiary_section set position=position*10;
insert into game.bestiary_section(id,position,tab,title,area,item,quantity)
 values ('sanctuary',25,'神殿','暁鐘の神殿','sanctuary','pill',2);
insert into game.bestiary_species(species,section,lore) values
 (24,'sanctuary','夕陽を閉じ込めた香炉を抱く。夜明けの鐘が鳴るたびに、昨日の夕暮れをひとつ失う。'),
 (25,'sanctuary','空の鎧が交代で参道に立つ。盾の傷は、初めて鐘を鳴らした巫女を守ったときのもの。'),
 (26,'sanctuary','主の名も自分の名も忘れたが、朝の祈りの作法と剣の振り方は覚えている。'),
 (27,'sanctuary','石畳を打つ蹄の音は、いつも鐘と同じ拍子を刻む。馬だけが帰る道を覚えている。'),
 (28,'sanctuary','首の鈴を鳴らさずに飛べるほど腕の立つ狩人。雛に餌を運ぶときだけは、遠くから鈴を鳴らす。'),
 (29,'sanctuary','暁の光を杖の宝石に封じる。唱える祈りを逆から読むと、古い朝の賛歌になる。'),
 (30,'sanctuary','鋳造炉に残った火が人の形を得た。夜が冷え込むと、ひとりで古い炉に薪をくべている。'),
 (31,'sanctuary','戴冠の儀を見届けた石の王。足元の溝は、千年をかけて王座から歩いてきた跡だ。'),
 (32,'sanctuary','白い息が石床に触れると、氷の花が咲く。花のひとつひとつに、北の国の冬景色が映る。'),
 (33,'sanctuary','太陽にいちばん近い鐘楼をねぐらにする白竜。白い翼の裏にだけ、朝焼けの金が宿る。'),
 (34,'hunt','鐘守の最後の相棒。主が帰らぬ朝から、誰も鐘を鳴らせぬよう神殿の入口に伏せている。');

create view game.field_pool with (security_invoker=true) as
 select s.area,array_agg(m.species order by m.species) roster,avg(o.gold) mean_gold
 from game.bestiary_section s join game.bestiary_species m on m.section=s.id
 join game.opponent o using(species) where s.area is not null group by s.area;
revoke all on game.field_pool from public,anon,authenticated;
grant select on game.field_pool to game_rules;

-- As in FieldLayout.Encounter the last tickets choose a shared rare species.
-- Use the independent quotient for uniformly weighted ordinary encounters.
create or replace function game.draw(area text, seed int) returns int
language sql stable strict set search_path='' as $$
 select case
   when draw.area='bridge' and seed between 1 and 2147483646 then 0
   when seed between 1 and 2125085000 then (
     select coalesce(
       (select s.species from (
          select r.species,r.position,100-sum(r.tickets) over(order by r.position) low
            from game.special_rate r where r.area=draw.area) s
         where (seed-1)%100>=s.low order by s.position limit 1),
       f.roster[1+(seed-1)/100*cardinality(f.roster)/21250850])
     from game.field_pool f where f.area=draw.area) end
$$;

create or replace function game.encounter(area text, seed int) returns game.opponent
language plpgsql stable strict set search_path='' as $$
declare foe game.opponent;
begin
 select * into strict foe from game.opponent where species=game.draw(area,seed);
 if foe.species=11 then foe.gold:=foe.gold+((seed-1)/100)%25001;
 elsif foe.species=12 then
   select round(f.mean_gold*r.stag_factor)::int into strict foe.gold
     from game.field_pool f cross join game.explore_rule r where f.area=encounter.area;
 end if;
 return foe;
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
 select o.* into strict model from game.field_pool f
   join game.opponent o on o.species=f.roster[rank_] where f.area=guardian.area;
 foe.hp:=model.hp; foe.mp:=model.mp; foe.attack:=model.attack; foe.defense:=model.defense;
 foe.speed:=model.speed; foe.faith:=model.faith; foe.intelligence:=model.intelligence;
 foe.mystery:=model.mystery; foe.level:=model.level; foe.gold:=model.gold; foe.xp:=model.xp;
 if foe.mechanic='armor' then foe.defense:=foe.defense+foe.defense/2;
 elsif foe.mechanic='weak' then foe.hp:=greatest(1,foe.hp/2); foe.attack:=foe.attack/2;
 elsif foe.mechanic='waves' then foe.hp:=foe.hp*2/3;
 elsif foe.mechanic='tower' then
   foe.name:=foe.name||'・'||stage||'階'; foe.intensity:=stage;
   foe.hp:=(case area when 'sanctuary' then 215 when 'mine' then 105 else 30 end)+stage*18;
   foe.attack:=(case area when 'sanctuary' then 48 when 'mine' then 25 else 12 end)+stage*3;
   foe.defense:=(case area when 'sanctuary' then 19 when 'mine' then 10 else 2 end)+stage*2;
   foe.level:=(case area when 'sanctuary' then 14 when 'mine' then 10 else 0 end)+stage;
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

create or replace function game.bestiary() returns jsonb
language sql stable security definer set search_path='' as $$
 select jsonb_build_object('sections',jsonb_agg(jsonb_build_object(
    'id',s.id,'tab',s.tab,'title',s.title,'total',p.total,'defeated',p.defeated,'claimed',p.claimed,
    'area',s.area,'quantity',s.quantity,
    'prize',case s.item when 'herb' then '滋養草' when 'pill' then '霊気の丹' end,
    'power',case s.item when 'herb' then r.herb_power when 'pill' then r.pill_power end,
    'entries',(select jsonb_agg(jsonb_build_object('species',m.species,'guise',o.guise,
      'defeats',coalesce(d.defeats,0)) ||
      case when d.species is null then '{}'::jsonb else
       jsonb_build_object('lore',m.lore,'foe',d.specimen,'place',coalesce(loc.title,f.title),'site',loc.id)
      end order by m.species)
      from game.bestiary_species m join game.opponent o using(species)
      left join game.bestiary_defeat d on d.species=m.species and d.user_id=game.uid()
      left join game.place loc on loc.species=m.species
      left join game.bestiary_section f on f.area=d.specimen->>'field'
      where m.section=s.id)
   ) order by s.position))
 from game.bestiary_progress() p join game.bestiary_section s on s.id=p.section
 cross join game.stamina_rule r
$$;

create or replace function game.claim_bestiary(op_id uuid,rev bigint,field text)
returns jsonb language plpgsql security definer set search_path='' as $$
declare
 u uuid:=game.uid(); reward_ record;
 body jsonb:=jsonb_build_array('claim_bestiary',rev,field);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select p.*,s.quantity into reward_ from game.bestiary_progress() p
 join game.bestiary_section s on s.id=p.section where p.area=field;
 if not found or reward_.total<>reward_.defeated then raise exception 'incomplete bestiary'; end if;
 if reward_.claimed then raise exception 'already claimed'; end if;
 insert into game.bestiary_claim(user_id,area) values(u,field);
 if reward_.item='herb' then
   update game.account set herbs=herbs+reward_.quantity where user_id=u and herbs<=9999-reward_.quantity;
   if not found then raise exception 'herbs full'; end if;
 elsif reward_.item='pill' then
   update game.journey set pills=pills+reward_.quantity where user_id=u;
 else raise exception 'unknown prize'; end if;
 return game.record(op_id,body,jsonb_build_object('stamina',game.stamina(),'bestiary_ready',game.bestiary_ready()));
end $$;

-- Ruleset 16 is unchanged for all existing guises. The four new spell casters
-- use the same damage type as their Unity counterparts in Opponent.Casts.
create or replace function game.replay(moves text,job int,xp int,
    weapon game.gear,armor game.gear,charm game.gear,
    foe game.opponent,seed int,start_hp int default null,start_mp int default null,
    boost game.passives default row(0,false,0,0,0,0,0,0,0,'')::game.passives,
    origin game.stats default game.initial_stats(), details boolean default false,
    terrain int default 100,branch_rate int default null)
returns text language plpgsql stable set search_path = '' as $$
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
        else foe.guise in (3,7,10,12,13,17,18,22,24,29,32,33) end;
 waves int:=1; flood int;
 crit_chance real:=least(100,weapon.crit+case when foe.mechanic='critical' then foe.intensity else 0 end)::real/100::real;
 hero_power real;
 rival_power real:=case when rival_magic then 1.9 when foe.species=0 then 1.8 else 1.5 end;
 rolls bigint:=seed;
 -- Independent xorshift stream shared with Duel. Only landed N commands draw from it.
 branch_rolls bigint:=seed::bigint # 2654435769;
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
 -- Settlement always passes the frozen rate. Direct simulations use the current master.
 if branch_rate is null and strpos(moves,'N')>0 then
    select branch_percent into strict branch_rate from game.skill where move='N';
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
            -- Quick Attack (Q) splits the rolled damage. Double Blow (N) repeats it.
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
            if c='N' and damage>0 and branch_rate>0 then
                branch_rolls:=game.next_roll(branch_rolls);
                if branch_rolls%100<branch_rate then damage:=damage*2; end if;
            end if;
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
