-- Farland History II player data: schema, rules and master data.
-- Tables and rules live in the private schema game, which the Data API does not expose.
-- Players call the thin wrappers in public (RPC) as the authenticated role. Every
-- write runs in a security definer function owned by game_rules, under row level security.
-- Tests/PlayerData/verify.sql runs this file in a disposable Postgres with stand-ins for
-- Supabase's anon and authenticated roles.
do $$ begin
 if not exists(select from pg_roles where rolname='game_rules') then
  create role game_rules nologin nobypassrls;
 end if;
end $$;
-- Lets postgres hand function ownership to game_rules (PostgreSQL 16+). Name the role:
-- `to current_user` crashes the Supabase image's role hook.
grant game_rules to postgres;
create schema game;
revoke all on schema game from public,anon,authenticated;
-- A new owner needs CREATE on the schema. It is revoked again at the end of this file.
grant usage,create on schema game to game_rules;

-- The signed-in player, read like Supabase's game.uid() from the JWT that PostgREST
-- puts in the request settings. game_rules cannot be granted the auth schema, so the
-- rules use this copy.
create function game.uid() returns uuid language sql stable set search_path='' as $$
 select nullif(coalesce(current_setting('request.jwt.claim.sub',true),
                        current_setting('request.jwt.claims',true)::jsonb->>'sub'),'')::uuid
$$;

-- Included only by the isolated model. Numeric IDs match Core/Equipment.cs.
create table game.gear(
  id int unique not null, item text primary key,
  slot text not null check (slot in ('weapon','armor','accessory')),
  power int not null, weight int not null, element int not null check(element between 0 and 5),
  weapon_kind text, bonus text check (bonus in ('attack','defense','faith','accuracy')),
  hit int, crit int check (crit between 6 and 20), multiplier int, skill_multiplier int,
  check ((slot = 'weapon') = (weapon_kind is not null)),
  check ((slot = 'accessory') = (bonus is not null)),
  check (slot <> 'weapon' or (hit is not null and crit is not null
         and multiplier is not null and skill_multiplier is not null and skill_multiplier > 0))
);
-- Only the weapon family sets accuracy, critical and skill modifiers.
insert into game.gear
select i.*,p.hit,p.crit,p.multiplier,p.skill_multiplier from (values
  (0,'sword','weapon',10,5,0,'sword',null),
  (1,'knife','weapon',4,2,5,'knife',null),
  (2,'hammer','weapon',18,9,1,'hammer',null),
  (3,'spear','weapon',12,6,4,'spear',null),
  (4,'staff','weapon',8,4,2,'staff',null),
  (5,'leather','armor',5,3,0,null,null),
  (6,'plate','armor',15,12,0,null,null),
  (7,'robe','armor',3,1,2,null,null),
  (8,'ruby','accessory',4,2,1,null,'attack'),
  (9,'sapphire','accessory',5,1,2,null,'faith'),
  (10,'feather','accessory',6,1,3,null,'accuracy'),
  (11,'wood_ring','accessory',2,1,0,null,'defense'),
  (12,'light_charm','accessory',5,1,4,null,'defense'),
  (13,'wind_sword','weapon',88,16,3,'sword',null),
  (14,'kingfisher_dagger','weapon',33,7,2,'knife',null),
  (15,'stone_maul','weapon',72,25,0,'hammer',null),
  (16,'boar_spear','weapon',30,10,0,'spear',null),
  (17,'sapling_staff','weapon',20,7,3,'staff',null),
  (18,'silver_longsword','weapon',25,10,4,'sword',null),
  (19,'falcon_knife','weapon',19,5,3,'knife',null),
  (20,'mill_hammer','weapon',50,18,2,'hammer',null),
  (21,'swallow_spear','weapon',40,13,3,'spear',null),
  (22,'lamplighter_staff','weapon',45,14,1,'staff',null),
  (23,'dawn_sword','weapon',65,14,1,'sword',null),
  (24,'veiled_moon','weapon',55,8,5,'knife',null),
  (25,'thunder_hammer','weapon',100,35,4,'hammer',null),
  (26,'dusk_lance','weapon',78,18,5,'spear',null),
  (27,'stargazer_staff','weapon',86,16,4,'staff',null),
  (28,'petal_sword','weapon',17,7,4,'sword',null),
  (29,'sunrise_pike','weapon',136,30,4,'spear',null),
  (30,'chapel_rod','weapon',70,15,4,'staff',null),
  (31,'vow_blade','weapon',110,24,4,'sword',null),
  (32,'forge_hammer','weapon',26,12,1,'hammer',null),
  (33,'bells_hammer','weapon',215,56,1,'hammer',null),
  (34,'ember_sword','weapon',42,12,1,'sword',null),
  (35,'cinder_brand','weapon',156,38,1,'sword',null),
  (36,'foam_spear','weapon',22,8,2,'spear',null),
  (37,'tide_lance','weapon',160,22,2,'spear',null),
  (38,'reef_staff','weapon',58,13,2,'staff',null),
  (39,'beacon_staff','weapon',125,21,2,'staff',null),
  (40,'sail_knife','weapon',14,5,3,'knife',null),
  (41,'sky_knife','weapon',96,12,3,'knife',null),
  (42,'windsock_spear','weapon',54,14,3,'spear',null),
  (43,'gale_pike','weapon',180,16,3,'spear',null),
  (44,'drowsy_rod','weapon',34,11,5,'staff',null),
  (45,'moonroot','weapon',145,16,5,'staff',null),
  (46,'herbal_knife','weapon',41,7,5,'knife',null),
  (47,'mist_fang','weapon',166,12,5,'knife',null),
  (48,'morning_mail','armor',30,8,4,null,null),
  (49,'blossom_ring','accessory',18,3,4,null,'faith'),
  (50,'fire_apron','armor',40,25,1,null,null),
  (51,'bell_plate','armor',180,45,1,null,null),
  (52,'coal_ring','accessory',8,2,1,null,'attack'),
  (53,'foundry_seal','accessory',20,3,1,null,'defense'),
  (54,'reef_coat','armor',25,8,2,null,null),
  (55,'tide_armor','armor',110,25,2,null,null),
  (56,'shell_pendant','accessory',12,2,2,null,'faith'),
  (57,'pilot_ring','accessory',16,2,2,null,'accuracy'),
  (58,'sail_vest','armor',12,4,3,null,null),
  (59,'courier_mail','armor',130,18,3,null,null),
  (60,'feather_pin','accessory',10,1,3,null,'accuracy'),
  (61,'gust_ring','accessory',20,1,3,null,'attack'),
  (62,'dew_robe','armor',22,4,5,null,null),
  (63,'shadow_cuirass','armor',75,16,5,null,null),
  (64,'night_petal','accessory',28,2,5,null,'faith'),
  (65,'hush_ring','accessory',40,2,5,null,'attack'),
  (66,'company_guard','armor',18,7,1,null,null),
  (67,'owl_cloak','armor',55,8,3,null,null),
  (68,'silver_chain','accessory',8,2,0,null,'defense'),
  (69,'wind_seal','accessory',12,2,3,null,'attack'),
  (70,'solar_mail','armor',80,12,4,null,null),
  (71,'glacier_plate','armor',200,55,2,null,null),
  (72,'dune_hide','armor',50,8,1,null,null),
  (73,'sun_dial','accessory',30,1,4,null,'faith'),
  (74,'glacial_band','accessory',50,3,2,null,'attack'),
  (75,'sungrain_knife','weapon',29,6,4,'knife',null),
  (76,'clinker_maul','weapon',60,21,1,'hammer',null),
  (77,'crucible_sword','weapon',77,15,1,'sword',null),
  (78,'furnace_ram','weapon',122,36,1,'hammer',null),
  (79,'spray_gaff','weapon',47,14,2,'spear',null),
  (80,'deep_reed','weapon',105,18,2,'staff',null),
  (81,'kite_fang','weapon',128,13,3,'knife',null),
  (82,'lunar_sickle','weapon',74,10,5,'knife',null),
  (83,'icefall_maul','weapon',165,48,2,'hammer',null),
  (84,'lily_lance','weapon',35,11,4,'spear',null),
  (85,'sundial_staff','weapon',52,14,4,'staff',null),
  (86,'zenith_rod','weapon',175,17,4,'staff',null),
  (87,'caravan_lance','weapon',115,24,1,'spear',null),
  (88,'mirage_blade','weapon',195,50,1,'sword',null),
  (89,'scale_vest','armor',9,5,0,null,null),
  (90,'iron_breastplate','armor',21,14,0,null,null),
  (91,'steel_harness','armor',100,40,0,null,null),
  (92,'copper_guard','armor',16,9,1,null,null),
  (93,'cinder_mail','armor',64,18,1,null,null),
  (94,'basalt_plate','armor',150,35,5,null,null),
  (95,'tide_jacket','armor',14,4,2,null,null),
  (96,'swift_mantle','armor',45,7,3,null,null),
  (97,'snow_jacket','armor',14,6,2,null,null),
  (98,'winter_plate','armor',140,35,2,null,null),
  (99,'vigil_cuirass','armor',35,10,4,null,null),
  (100,'porcelain_vest','armor',59,12,4,null,null),
  (101,'sanctum_mail','armor',175,42,4,null,null),
  (102,'firmament_mail','armor',200,32,4,null,null),
  (103,'red_dune_mail','armor',132,32,1,null,null),
  (104,'fang_bangle','accessory',3,1,0,null,'attack'),
  (105,'hunter_pin','accessory',8,2,0,null,'accuracy'),
  (106,'pilgrim_bell','accessory',8,2,0,null,'faith'),
  (107,'shell_clasp','accessory',7,2,2,null,'defense'),
  (108,'anchor_charm','accessory',38,2,2,null,'attack'),
  (109,'tailwind_medal','accessory',36,1,3,null,'defense'),
  (110,'briar_ring','accessory',7,2,5,null,'attack'),
  (111,'shade_brooch','accessory',13,1,5,null,'defense'),
  (112,'light_band','accessory',11,2,4,null,'attack'),
  (113,'gate_seal','accessory',25,2,4,null,'defense'),
  (114,'sun_crown','accessory',64,4,4,null,'faith'),
  (115,'citrine_clasp','accessory',7,2,1,null,'defense'),
  (116,'falcon_eye','accessory',12,1,3,null,'accuracy'),
  (117,'oasis_vial','accessory',26,1,2,null,'faith'),
  (118,'salamander_band','accessory',55,5,1,null,'attack')
) i(id,item,slot,power,weight,element,weapon_kind,bonus)
left join (values
  ('sword', 90,10,150,100),
  ('knife', 95,20,190,110),
  ('hammer',74, 6,210, 90),
  ('spear', 93, 8,130, 95),
  ('staff', 88,15,160,125)
) p(kind,hit,crit,multiplier,skill_multiplier) on p.kind=i.weapon_kind;

-- Species and field order mirror Opponent.cs, Grassland and CrystalMine.
-- 23 is a quest target. Its gold is fixed by the quest at departure.
create table game.opponent(
  species int primary key, element int not null check(element between 0 and 5),
  hp int not null check(hp>0), mp int not null check(mp>=0),
  attack int not null check(attack>=0), defense int not null check(defense>=0),
  speed int not null check(speed>=1), intelligence int not null check(intelligence>=0),
  faith int not null check(faith>=0), mystery int not null check(mystery>=0),
  gold int not null check(gold>=0), xp int not null check(xp between 0 and 9900)
);
insert into game.opponent values
  (0,1,145,30,27,3,12,31,3,10,100,25),
  (1,2,40,10,16,3,6,5,2,2,16,10),
  (2,0,46,10,18,2,15,6,1,3,18,11),
  (3,3,56,20,17,3,7,10,4,8,20,12),
  (4,5,52,10,19,2,17,9,2,6,22,13),
  (5,3,62,10,21,3,18,10,2,5,24,14),
  (6,2,92,10,20,9,5,10,3,7,26,16),
  (7,1,72,20,22,3,16,14,5,10,28,17),
  (8,0,95,10,25,6,11,11,1,4,32,19),
  (9,3,96,20,26,5,19,13,2,6,34,22),
  (10,3,122,30,28,8,14,18,6,12,60,30),
  (11,5,110,20,25,11,7,8,2,8,25000,100),
  (12,4,100,30,24,7,20,18,8,14,5000,1000),
  (13,1,126,20,29,9,23,20,7,15,435,30),
  (14,2,148,10,31,15,11,12,6,8,480,31),
  (15,0,140,20,34,11,18,13,5,10,550,33),
  (16,3,145,20,36,10,25,16,6,14,670,35),
  (17,4,132,40,30,10,20,24,13,18,600,36),
  (18,5,156,30,32,12,21,23,8,20,635,38),
  (19,1,164,20,37,14,19,13,6,15,745,40),
  (20,2,192,20,35,19,10,16,10,12,855,42),
  (21,5,182,30,40,17,17,14,8,16,875,43),
  (22,4,210,40,39,16,21,26,11,22,890,45),
  (23,5,230,30,46,17,16,16,11,18,0,45);

create function game.draw(area text, seed int) returns int
language sql immutable strict set search_path = '' as $$
 select case
   when area='bridge' and seed between 1 and 2147483646 then 0
   when area in ('grassland','mine') and seed between 1 and 2125085000 then
     case when (seed-1)%100>=98 then 12
          when (seed-1)%100>=93 then 11
          else (case when area='mine' then 13 else 1 end)+(seed-1)/100*10/21250850 end end
$$;

-- Resolve both the species and the chest amount once, before sending the seed.
create function game.encounter(area text, seed int) returns game.opponent
language plpgsql stable strict set search_path='' as $$
declare foe game.opponent;
begin
 select * into strict foe from game.opponent where species=game.draw(area,seed);
 if foe.species=11 then foe.gold:=foe.gold+((seed-1)/100)%25001; end if;
 return foe;
end $$;
grant execute on function game.draw(text,int),game.encounter(text,int) to game_rules;

create function game.affinity(attacker int, defender int) returns int
language sql immutable as $$
 select case
   when (attacker,defender) in ((2,1),(1,3),(3,2),(4,5),(5,4)) then 120
   when (attacker,defender) in ((1,2),(3,1),(2,3)) then 80
   else 100 end
$$;

-- Seeds are fixed at departure. The client may replay a run but cannot submit rolls.
create function game.issue_seeds() returns int[]
language sql volatile set search_path = '' as $$
  select array(select 1+floor(random()*2125085000)::int from generate_series(1,10))
$$;

-- Origin is a server-owned Lv.1 draw. Gear and learned bonuses never enter a roll.
create type game.stats as
 (hp int,mp int,attack int,defense int,speed int,intelligence int,faith int,mystery int);
create function game.initial_stats() returns game.stats
language sql immutable set search_path='' as $$
 select 90,50,14,10,17,15,10,10
$$;
create function game.max_hp(job int,xp int,origin game.stats default game.initial_stats()) returns int
language sql immutable strict set search_path='' as $$
 select origin.hp + xp/100 * case job when 1 then 8 else 6 end
$$;
create function game.max_mp(job int,xp int,origin game.stats default game.initial_stats()) returns int
language sql immutable strict set search_path='' as $$
 select origin.mp + xp/100 * case when job in (3,4) then 5 else 3 end
$$;
create function game.natural_stats(job int,xp int,origin game.stats) returns game.stats
language sql immutable strict set search_path='' as $$
 select game.max_hp(job,xp,origin),game.max_mp(job,xp,origin),
        origin.attack+n*case job when 1 then 2 else 1 end,
        origin.defense+(n+1)/2+case job when 1 then n/2 else 0 end,
        origin.speed+(n*(case job when 2 then 13 when 3 then 10 when 4 then 6 else 8 end)+19)/20,
        origin.intelligence+case job when 3 then n*2 else n/2 end,
        origin.faith+case job when 4 then n*2 else n/2 end,
        origin.mystery+case job when 2 then n*2 else (n+1)/2 end
 from (values (xp/100)) levels(n)
$$;

-- Preserve the original float calculation, including ties rounded to the nearest even integer.
create function game.inn_cost(missing_hp int,missing_mp int,development int) returns int
language sql immutable strict set search_path='' as $$
 select case
   when missing_hp<0 or missing_mp<0 or development not between 0 and 999 then null
   when missing_hp+missing_mp=0 then 0
   when missing_hp+missing_mp<=100 then 5
   else greatest(5,round(((missing_hp+missing_mp-100)::real*0.25::real
                           * ((1000+development)::real/1000::real))::real)::int)
        * case when development>=700 then 6 when development>=300 then 3 else 1 end
 end
$$;
grant execute on function game.initial_stats(),game.natural_stats(int,int,game.stats),
 game.max_hp(int,int,game.stats),game.max_mp(int,int,game.stats),
 game.inn_cost(int,int,int) to game_rules;

-- Farland's xorshift32 and 24-bit fraction. Keep the state unsigned in a bigint.
create function game.next_roll(n bigint) returns bigint
language plpgsql immutable strict as $$
begin
 n:=n # ((n<<13) & 4294967295);
 n:=n # (n>>17);
 return n # ((n<<5) & 4294967295);
end $$;
create function game.fraction(n bigint) returns real
language sql immutable strict as $$
 select (n>>8)::real / 16777216::real
$$;
create function game.miss_chance(lead int, bonus int) returns real
language sql immutable strict as $$
 select greatest(0.05::real,least(0.40::real,
   greatest(0.05::real, least(0.30::real, 0.10::real -
     (case when lead>0 then 0.07 else 0.20 end)::real *
     tanh(lead::float8 / case when lead>0 then 120 else 180 end)::real))
    - bonus::real / 100::real))
$$;

-- One roll for either side, including magical and physical skills. Do not consume
-- RNG for an empty reduction/chip range, or for variance and criticals on a miss.
create function game.strike(
 inout rng bigint, attack int, intelligence int, faith int, defense int, target_faith int,
 skill boolean, magic boolean, power real, affinity real, miss real, crit real, multiplier int,
 spell_boost real default 1, out damage int)
language plpgsql immutable strict as $$
declare
 base int:=case when magic then intelligence*round(power*100::real)::int/100 else attack end;
 reduction int:=case when magic then defense/2 else defense + target_faith/4 end;
 blocked int:=round((reduction*80)::real / 100::real)::int;
 ceiling int:=round((reduction*40)::real / 100::real)::int;
 variance real;
begin
 if ceiling>0 then
    rng:=game.next_roll(rng);
    blocked:=blocked+rng%(ceiling+1);
 end if;
 damage:=greatest(0,base + case when magic then faith/4 else 0 end - blocked)
      + round(base::real * .03::real)::int;
 ceiling:=round(base::real * .10::real)::int;
 if ceiling>0 then
    rng:=game.next_roll(rng);
    damage:=damage + rng%(ceiling+1);
 end if;
 if magic then
    damage:=round(damage::real *
      (1::real - least(.60::real,target_faith::real * (7::real/100::real/100::real))))::int;
 end if;
 rng:=game.next_roll(rng);
 if game.fraction(rng)<miss then damage:=0; return; end if;
 rng:=game.next_roll(rng);
 variance:=.5::real + game.fraction(rng)*(1.1::real - .5::real);
 damage:=greatest(1,trunc(greatest(1,damage)::real * variance)::int);
 rng:=game.next_roll(rng);
 if game.fraction(rng)<crit then
    damage:=greatest(1,damage * multiplier / 100);
 end if;
 if skill and not magic then
    damage:=greatest(1,round(damage::real * power * affinity)::int + intelligence/4);
 else
    damage:=greatest(1,round(damage::real * spell_boost * affinity)::int);
 end if;
end $$;
grant execute on function game.next_roll(bigint),game.fraction(bigint),game.miss_chance(int,int),
 game.strike(bigint,int,int,int,int,int,boolean,boolean,real,real,real,real,int,real) to game_rules;

-- S = attack, F = flee, N = Strong Blow. A technique is available only if its
-- code is in boost.moves (bought with job points, or Strong Blow kept from the
-- apprentice) and it belongs to this job. The caller supplies only the commands.
-- A run uses the bonuses locked at departure, including learned passives.
create type game.passives as
 (cost int, strong_blow boolean, parry int,
  counter_rate int, first_rate int, dodge int, discount int, regen int, prayer int, moves text);

create function game.replay(moves text,job int,xp int,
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
 rival_magic boolean:=foe.species in (3,7,10,12,13,17,18,22);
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
 if weapon.weapon_kind='staff' then attack:=intelligence; end if;
 if charm.bonus='attack' then attack:=attack+charm.power; end if;
 if charm.bonus='faith' then faith:=faith+charm.power; end if;
 if charm.bonus='accuracy' then accuracy:=accuracy+charm.power; end if;
 if charm.bonus='defense' then defense:=defense+charm.power; end if;
 hero_miss:=game.miss_chance(speed_gap,accuracy);
 attack:=attack+weapon.power;
 for t in 1..length(moves) loop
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
                    1::real,outgoing,hero_miss,weapon.crit::real/100::real,weapon.multiplier) r;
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
                    hero_power,element_rate,hero_miss,weapon.crit::real/100::real,weapon.multiplier,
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
    if enemy>0 then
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
                    1::real,outgoing,hero_miss,weapon.crit::real/100::real,weapon.multiplier) r;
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
grant execute on function game.replay(text,int,int,game.gear,game.gear,game.gear,game.opponent,int,int,int,game.passives,game.stats,boolean),
    game.issue_seeds(),game.affinity(int,int) to game_rules;


create table game.country(
  id int primary key check(id between 1 and 3), name text unique not null,
  treasury bigint not null default 0 check(treasury>=0),
  -- Enlistment is funded separately from player purchases and inn receipts.
  starting_gold int not null default 50 check(starting_gold>=0)
);
insert into game.country(id,name) values (1,'グレンザ'),(2,'リュネリア'),(3,'セフィル');
create table game.town(
  id text primary key, development int not null check(development between 0 and 999),
  owner int not null references game.country
);
insert into game.town values
  ('Haarlen',150,3),
  ('Galdobel',525,1),
  ('Miolca',415,2),
  ('Rievel',335,3),
  ('Nemris',230,2),
  ('Lusena',285,2),
  ('Solvane',780,3),
  ('Safra',460,1);

-- One row per undirected road. Town attributes do not determine political control.
create table game.road(
  a text references game.town, b text references game.town,
  primary key(a,b), check(a<b)
);
insert into game.road values
  ('Galdobel','Haarlen'),
  ('Haarlen','Miolca'),
  ('Haarlen','Rievel'),
  ('Haarlen','Solvane'),
  ('Lusena','Miolca'),
  ('Lusena','Solvane'),
  ('Rievel','Solvane'),
  ('Galdobel','Rievel'),
  ('Galdobel','Safra'),
  ('Nemris','Safra'),
  ('Miolca','Nemris'),
  ('Haarlen','Nemris');

create table game.account(
  user_id uuid primary key, gold bigint not null default 50 check(gold>=0),
  town text not null default 'Haarlen' references game.town, equipped text not null default 'sword' references game.gear,
  armor text references game.gear, accessory text references game.gear,
  player_name text, allegiance int references game.country,
  personal_element int not null default 0 check(personal_element between 0 and 5),
  icon_id int not null default 0 check(icon_id between 0 and 8),
  check((player_name is null)=(allegiance is null)),
  check((player_name is null)=(personal_element=0)),
  check(player_name is null or (char_length(player_name) between 1 and 8
    and player_name collate "C" ~ '^[ぁ-ゖァ-ヺ一-鿿々〇ヶーＡ-Ｚａ-ｚ０-９A-Za-z0-9]+([・ -][ぁ-ゖァ-ヺ一-鿿々〇ヶーＡ-Ｚａ-ｚ０-９A-Za-z0-9]+)*$')),
  revision bigint not null default 0,
  job int not null default 0 check(job between 0 and 4),
  experience int not null default 0 check(experience between 0 and 9900),
  origin game.stats not null default game.initial_stats() check(origin is not null),
  hp int not null default 90 check(hp between 1 and game.max_hp(job,experience,origin)),
  mp int not null default 50 check(mp between 0 and game.max_mp(job,experience,origin))
);

-- Only a trusted backend can issue this grant after accepting an overwrite request.
-- Bind it to the exact save and operation, so untrusted callers cannot repeatedly
-- reset their starter purse and transfer it to a shared treasury.
create table game.restart_grant(
  user_id uuid primary key references game.account,
  revision bigint not null,
  op uuid not null,
  expires_at timestamptz not null
);

create table game.owned(
  user_id uuid references game.account, item text not null references game.gear,
  paid int not null check(paid>=0), primary key(user_id,item)
);

-- NULL is common to every town. A single master price per shop/item prevents ambiguous matches.
create table game.catalog(
  town text references game.town, shop text, item text references game.gear, cost int not null check(cost>=0),
  primary key(shop,item)
);
insert into game.catalog values
  (null,'storefront','sword',50),
  ('Haarlen','storefront','knife',80),
  ('Galdobel','storefront','hammer',180),
  ('Solvane','storefront','spear',140),
  ('Miolca','storefront','staff',160),
  (null,'storefront','leather',30),
  ('Solvane','storefront','plate',250),
  ('Haarlen','storefront','robe',120),
  ('Safra','storefront','ruby',100),
  ('Lusena','storefront','sapphire',90),
  ('Haarlen','storefront','feather',80),
  (null,'storefront','wood_ring',20),
  ('Haarlen','storefront','light_charm',200),
  ('Rievel','storefront','wind_sword',870000),
  ('Lusena','storefront','kingfisher_dagger',68000),
  ('Lusena','storefront','stone_maul',94000),
  ('Safra','storefront','boar_spear',10000),
  ('Nemris','storefront','sapling_staff',1800),
  ('Haarlen','storefront','silver_longsword',1200),
  ('Haarlen','storefront','falcon_knife',5000),
  ('Lusena','storefront','mill_hammer',26000),
  ('Safra','storefront','swallow_spear',26000),
  ('Safra','storefront','lamplighter_staff',60000),
  ('Safra','storefront','dawn_sword',185000),
  ('Lusena','storefront','veiled_moon',234500),
  ('Lusena','storefront','thunder_hammer',225000),
  ('Safra','storefront','dusk_lance',322000),
  ('Solvane','storefront','stargazer_staff',560000),
  ('Haarlen','storefront','petal_sword',520),
  ('Solvane','storefront','sunrise_pike',3200000),
  ('Solvane','storefront','chapel_rod',260000),
  ('Solvane','storefront','vow_blade',1200000),
  ('Galdobel','storefront','forge_hammer',260),
  ('Galdobel','storefront','bells_hammer',26000000),
  ('Galdobel','storefront','ember_sword',65000),
  ('Galdobel','storefront','cinder_brand',5100000),
  ('Miolca','storefront','foam_spear',1800),
  ('Miolca','storefront','tide_lance',7940000),
  ('Miolca','storefront','reef_staff',146000),
  ('Miolca','storefront','beacon_staff',2900000),
  ('Rievel','storefront','sail_knife',620),
  ('Rievel','storefront','sky_knife',2150000),
  ('Rievel','storefront','windsock_spear',115000),
  ('Rievel','storefront','gale_pike',36000000),
  ('Nemris','storefront','drowsy_rod',37000),
  ('Nemris','storefront','moonroot',3500000),
  ('Nemris','storefront','herbal_knife',126000),
  ('Nemris','storefront','mist_fang',32000000),
  ('Haarlen','storefront','morning_mail',65000),
  ('Haarlen','storefront','blossom_ring',250000),
  ('Galdobel','storefront','fire_apron',56000),
  ('Galdobel','storefront','bell_plate',5160000),
  ('Galdobel','storefront','coal_ring',220),
  ('Galdobel','storefront','foundry_seal',340000),
  ('Miolca','storefront','reef_coat',25000),
  ('Miolca','storefront','tide_armor',900000),
  ('Miolca','storefront','shell_pendant',160000),
  ('Miolca','storefront','pilot_ring',160000),
  ('Rievel','storefront','sail_vest',2400),
  ('Rievel','storefront','courier_mail',1650000),
  ('Rievel','storefront','feather_pin',14000),
  ('Rievel','storefront','gust_ring',340000),
  ('Nemris','storefront','dew_robe',65200),
  ('Nemris','storefront','shadow_cuirass',360000),
  ('Nemris','storefront','night_petal',800000),
  ('Nemris','storefront','hush_ring',1800000),
  ('Safra','storefront','company_guard',8000),
  ('Lusena','storefront','owl_cloak',260000),
  ('Solvane','storefront','silver_chain',150),
  ('Safra','storefront','wind_seal',160000),
  ('Solvane','storefront','solar_mail',400000),
  ('Lusena','storefront','glacier_plate',14960000),
  ('Safra','storefront','dune_hide',250000),
  ('Solvane','storefront','sun_dial',1200000),
  ('Lusena','storefront','glacial_band',4320000),
  ('Haarlen','storefront','sungrain_knife',36000),
  ('Galdobel','storefront','clinker_maul',57000),
  ('Galdobel','storefront','crucible_sword',340000),
  ('Galdobel','storefront','furnace_ram',650000),
  ('Miolca','storefront','spray_gaff',73000),
  ('Miolca','storefront','deep_reed',1280000),
  ('Rievel','storefront','kite_fang',7550000),
  ('Nemris','storefront','lunar_sickle',650000),
  ('Lusena','storefront','icefall_maul',3280000),
  ('Solvane','storefront','lily_lance',17800),
  ('Solvane','storefront','sundial_staff',97000),
  ('Solvane','storefront','zenith_rod',14960000),
  ('Safra','storefront','caravan_lance',1760000),
  ('Safra','storefront','mirage_blade',15500000),
  (null,'storefront','scale_vest',150),
  (null,'storefront','iron_breastplate',7500),
  (null,'storefront','steel_harness',280000),
  ('Galdobel','storefront','copper_guard',3400),
  ('Galdobel','storefront','cinder_mail',244000),
  ('Galdobel','storefront','basalt_plate',2480000),
  ('Miolca','storefront','tide_jacket',4600),
  ('Rievel','storefront','swift_mantle',177000),
  ('Lusena','storefront','snow_jacket',2700),
  ('Lusena','storefront','winter_plate',1860000),
  ('Solvane','storefront','vigil_cuirass',56000),
  ('Solvane','storefront','porcelain_vest',205000),
  ('Solvane','storefront','sanctum_mail',5400000),
  ('Solvane','storefront','firmament_mail',42000000),
  ('Safra','storefront','red_dune_mail',1900000),
  (null,'storefront','fang_bangle',90),
  (null,'storefront','hunter_pin',2800),
  (null,'storefront','pilgrim_bell',12000),
  ('Miolca','storefront','shell_clasp',1200),
  ('Miolca','storefront','anchor_charm',1680000),
  ('Rievel','storefront','tailwind_medal',1500000),
  ('Nemris','storefront','briar_ring',160),
  ('Nemris','storefront','shade_brooch',74000),
  ('Solvane','storefront','light_band',35000),
  ('Solvane','storefront','gate_seal',590000),
  ('Solvane','storefront','sun_crown',11560000),
  ('Safra','storefront','citrine_clasp',360),
  ('Safra','storefront','falcon_eye',65000),
  ('Safra','storefront','oasis_vial',850000),
  ('Safra','storefront','salamander_band',4320000);

-- The client supplies an ability ID only. Job, price and passive bonuses live here.
-- Skills are bought like passives; move is the replay code a purchase unlocks.
-- An advanced job may buy its own Strong Blow (job*100+5) if the apprentice never did.
create table game.ability(
  id int primary key, job int not null check(job between 0 and 4),
  cost int not null check(cost>0), stat text not null check(stat in ('strong_blow','parry',
    'counter','first','dodge','discount','regen','prayer','skill')),
  bonus int not null check(bonus>0),
  move text check(move in ('N','P','B','D','M','Q','W','T','H','R','I')),
  check((stat in ('strong_blow','skill'))=(move is not null)),
  check(case when job=0 then id in (5,6) else (id/10=job and id%10 between 1 and 9) or id=job*100+5 end)
);
insert into game.ability(id,job,cost,stat,bonus) values
  (6,0,100,'parry',5),
  -- An advanced job's passives cost three times its skills.
  (15,1,300,'counter',15), (25,2,300,'first',15), (26,2,300,'dodge',10),
  (35,3,300,'discount',15), (45,4,300,'regen',3), (46,4,300,'prayer',3);
-- Slots 1-4 held stat-up passives (ids 11-14, 21-24, 31-34, 41-44). They were retired;
-- their ids no longer exist, so old purchases grant nothing.
-- Mirrors JobAbility.All. As in the previous game, a price depends on the job tier:
-- Strong Blow 10 PT, every advanced-job skill 100 PT.
insert into game.ability(id,job,cost,stat,bonus,move) values
  (5,0,10,'strong_blow',1,'N'),
  (105,1,10,'strong_blow',1,'N'),(205,2,10,'strong_blow',1,'N'),(305,3,10,'strong_blow',1,'N'),(405,4,10,'strong_blow',1,'N'),
  (16,1,100,'skill',1,'M'),(17,1,100,'skill',1,'D'),(18,1,100,'skill',1,'B'),(19,1,100,'skill',1,'P'),
  (27,2,100,'skill',1,'W'),(28,2,100,'skill',1,'Q'),(29,2,100,'skill',1,'T'),
  (47,4,100,'skill',1,'D'),(48,4,100,'skill',1,'H'),
  (36,3,100,'skill',1,'R'),(37,3,100,'skill',1,'I');

create table game.training(
  user_id uuid references game.account, job int check(job between 0 and 4),
  earned int not null check(earned>=0), learned int[] not null default '{}',
  -- Only the learn command charges points. Changing the catalog must never
  -- reprice a purchase on the next victory, load or retry.
  spent int not null default 0 check(spent between 0 and earned),
  primary key(user_id,job)
);
-- An advanced job keeps the apprentice's techniques and abilities (foundation).
-- cost counts only the current job's purchases.
create function game.bonuses(profession int,skills int[],foundation int[] default '{}') returns game.passives
language sql stable set search_path='' as $$
 select coalesce(sum(cost) filter(where job=profession),0)::int,
        count(*) filter(where stat='strong_blow')>0,
        coalesce(sum(bonus) filter(where stat='parry'),0)::int,
        coalesce(sum(bonus) filter(where stat='counter'),0)::int,
        coalesce(sum(bonus) filter(where stat='first'),0)::int,
        coalesce(sum(bonus) filter(where stat='dodge'),0)::int,
        coalesce(sum(bonus) filter(where stat='discount'),0)::int,
        coalesce(sum(bonus) filter(where stat='regen'),0)::int,
        coalesce(sum(bonus) filter(where stat='prayer'),0)::int,
        coalesce(string_agg(distinct move,'' order by move),'')
 from game.ability
 where (job=profession and id=any(skills)) or (profession<>0 and job=0 and id=any(foundation))
$$;
grant execute on function game.bonuses(int,int[],int[]) to game_rules;

-- Mirrors QuestCatalog and the field prerequisites. Orders and monster IDs are
-- not quest keys. Only this private catalog specifies a payout or an unlock.
create table game.hunt(
  id text primary key check(btrim(id)<>''), area text not null check(area in ('grassland','mine')),
  target int not null references game.opponent check(target not in (0,11,12)),
  gold int not null check(gold>=0), reward_item text references game.gear, unique(id,area)
);
insert into game.hunt values ('blackhorn','mine',23,3000,null);
create table game.destination(
  area text primary key, required_hunt text, job_points int not null check(job_points>=1),
  foreign key (required_hunt,area) references game.hunt(id,area)
);
insert into game.destination values ('bridge',null,1),('grassland',null,1),('mine','blackhorn',2);
create table game.hunt_progress(
  user_id uuid references game.account, hunt_id text references game.hunt,
  cleared boolean not null default false, primary key(user_id,hunt_id)
);
create table game.run(
  id uuid primary key default gen_random_uuid(), user_id uuid not null references game.account,
  revision bigint not null, ruleset int not null, area text not null references game.destination,
  job_points int not null check(job_points>=1),
  hunt_id text, reward_item text references game.gear, reward_price int check(reward_price>=0),
  foreign key(hunt_id,area) references game.hunt(id,area),
  check ((reward_item is null)=(reward_price is null) and (reward_item is null or hunt_id is not null)),
  start_xp int not null, job int not null, start_hp int not null, start_mp int not null,
  boost game.passives not null, origin game.stats not null,
  weapon game.gear not null, armor game.gear, accessory game.gear,
  opponents game.opponent[] not null check(cardinality(opponents)=case when hunt_id is null then 10 else 1 end),
  seeds int[] not null check(cardinality(seeds)=cardinality(opponents)),
  closed boolean not null default false, unique(user_id,id)
);
create unique index one_run on game.run(user_id) where not closed;

create table game.reward(
  user_id uuid not null, run_id uuid not null, seq int not null check(seq between 1 and 10),
  job_pt int not null check(job_pt>=0),
  xp int not null check(xp between 0 and 9900), amount int not null check(amount>=0), primary key(run_id,seq),
  foreign key(user_id,run_id) references game.run(user_id,id)
);

create table game.receipt(
  user_id uuid not null references game.account, op uuid not null,
  args jsonb not null, result jsonb not null, primary key(user_id,op)
);
do $body$
declare t text;
begin
  foreach t in array array['account','restart_grant','training','owned','hunt_progress','run','reward','receipt'] loop
    execute format('alter table game.%I enable row level security',t);
    execute format('create policy self on game.%I to game_rules using (user_id = (select game.uid())) with check (user_id = (select game.uid()))',t);
  end loop;
end $body$;
grant select on game.hunt,game.destination to game_rules;
grant select,insert,delete,update(cleared) on game.hunt_progress to game_rules;
grant select on game.country,game.road to game_rules;
grant update(treasury) on game.country to game_rules;
grant insert(user_id), update(player_name,allegiance,personal_element,icon_id,job,origin) on game.account to game_rules;
grant select,delete on game.restart_grant to game_rules;
grant delete on game.training to game_rules;
grant select on game.town,game.gear,game.opponent,game.account,game.owned,game.catalog,game.run,game.receipt to game_rules;
grant update(gold,town,equipped,armor,accessory,revision,experience,hp,mp) on game.account to game_rules;
grant select on game.ability,game.training to game_rules;
grant insert, update(earned,learned,spent) on game.training to game_rules;
grant update(closed) on game.run to game_rules;
grant delete on game.owned to game_rules;
grant insert on game.owned,game.run,game.receipt,game.reward to game_rules;
revoke all on all tables in schema game from public,authenticated,anon;

-- Illustrative draft tested against the local fixture, not a production migration.
-- The active user's row is always locked first. Retry wins over stale-revision rejection.

create function game.prior(op_id uuid,rev bigint,body jsonb)
returns jsonb language plpgsql set search_path = '' as $$
declare
 u uuid:=game.uid(); current_rev bigint; r game.receipt;
begin
 if u is null or op_id is null or rev is null then raise exception 'identity/request required'; end if;
 select revision into current_rev from game.account where user_id=u for update;
 if not found then raise exception 'account missing'; end if;
 select * into r from game.receipt where user_id=u and op=op_id;
 if found then
   if r.args is distinct from body then raise exception 'operation conflict'; end if;
   return r.result;
 end if;
 if current_rev<>rev then raise exception 'stale revision'; end if;
 return null;
end $$;

create function game.record(op_id uuid,body jsonb,extra jsonb)
returns jsonb language plpgsql set search_path = '' as $$
declare
 u uuid:=game.uid(); response jsonb; pt int; skills int[]; paid int;
begin
 update game.account set revision=revision+1 where user_id=u
 returning jsonb_build_object('gold',gold,'town',town,'player_name',player_name,'allegiance',allegiance,
           'personal_element',personal_element,'icon_id',icon_id,'revision',revision,'equipped',equipped,'armor',armor,'accessory',accessory,'xp',experience,'level',1+experience/100,'job',job,'origin',origin,'hp',hp,'mp',mp)||extra into strict response;
 select coalesce(t.spent,0),coalesce(t.earned,0),coalesce(t.learned,'{}') into strict paid,pt,skills
 from game.account a left join game.training t using(user_id,job) where a.user_id=u;
 response:=response||jsonb_build_object('job_earned',pt,'job_level',1+pt/100,
           'job_points',pt-paid,'abilities',skills,
           'jobs_unlocked',exists(select 1 from game.training where user_id=u and job=0 and earned>=100),
           'hunts',coalesce((select jsonb_object_agg(hunt_id,case when cleared then 'cleared' else 'accepted' end)
             from game.hunt_progress where user_id=u),'{}'::jsonb));
 insert into game.receipt values (u,op_id,body,response);
 return response;
end $$;
grant execute on function game.prior(uuid,bigint,jsonb),game.record(uuid,jsonb,jsonb) to game_rules;

-- This helper is private. Validate both slot and ownership even on free re-equips.
create function game.wear(slot_id text,item_id text) returns void
language plpgsql set search_path = '' as $$
declare u uuid:=game.uid();
begin
 if slot_id is null or slot_id not in ('weapon','armor','accessory') or (slot_id='weapon' and item_id is null)
   or (item_id is not null and not exists(
     select 1 from game.owned o join game.gear g on g.item=o.item
     where o.user_id=u and o.item=item_id and g.slot=slot_id
   )) then raise exception 'invalid equipment'; end if;
 update game.account set
   equipped=case when slot_id='weapon' then item_id else equipped end,
   armor=case when slot_id='armor' then item_id else armor end,
   accessory=case when slot_id='accessory' then item_id else accessory end
 where user_id=u;
end $$;
grant execute on function game.wear(text,text) to game_rules;

create function game.equip(op_id uuid,rev bigint,slot_id text,item_id text)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid();
 body jsonb:=jsonb_build_array('equip',rev,slot_id,item_id);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 perform game.wear(slot_id,item_id);
 return game.record(op_id,body,'{}'::jsonb);
end $$;

-- A single read returns public map data for the caller's current town.
create function game.world() returns jsonb
language sql stable security definer set search_path='' as $$
 select jsonb_build_object(
   'current_town',a.town,
   'countries',(select jsonb_object_agg(c.id,jsonb_build_object('name',c.name,'treasury',c.treasury))
                  from game.country c),
   'towns',(select jsonb_object_agg(t.id,jsonb_build_object('owner',t.owner,'adjacent',r.a is not null))
              from game.town t left join game.road r
                on r.a=least(t.id,a.town) and r.b=greatest(t.id,a.town)))
 from game.account a where a.user_id=game.uid()
$$;

-- The caller supplies only a profile, never stats, a treasury balance or an owner ID.
-- Existing unregistered characters can set their name and allegiance without resetting progress.
create function game.register(op_id uuid,rev bigint,chosen text,nation int,affinity_id int,portrait_id int,fresh boolean)
returns jsonb language plpgsql security definer set search_path='' as $$
declare
 u uuid:=game.uid(); title text:=btrim(chosen); created boolean:=false; allowance int;
 body jsonb:=jsonb_build_array('register',rev,title,nation,affinity_id,portrait_id,fresh); result jsonb;
begin
 if u is null or fresh is null then raise exception 'identity/request required'; end if;
 if fresh and rev=0 then
   insert into game.account(user_id) values(u) on conflict(user_id) do nothing;
   created:=found;
 end if;
 result:=game.prior(op_id,rev,body);
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select starting_gold into allowance from game.country where id=nation;
 if title is null or not found
   or affinity_id is null or affinity_id not between 1 and 5
   or portrait_id is null or portrait_id not between 0 and 8
 then raise exception 'invalid profile'; end if;
 if fresh then
   if not created then
     delete from game.restart_grant
       where user_id=u and revision=rev and op=op_id and expires_at>clock_timestamp();
     if not found then raise exception 'restart not approved'; end if;
   end if;
   delete from game.training where user_id=u;
   delete from game.hunt_progress where user_id=u;
   delete from game.owned where user_id=u;
   insert into game.owned(user_id,item,paid) select u,'sword',cost from game.catalog where item='sword';
   update game.account set player_name=title,allegiance=nation,personal_element=affinity_id,icon_id=portrait_id,gold=allowance,town='Haarlen',
     equipped='sword',armor=null,accessory=null,job=0,origin=game.initial_stats(),experience=0,hp=90,mp=50 where user_id=u;
 else
   update game.account set player_name=title,allegiance=nation,personal_element=affinity_id,icon_id=portrait_id where user_id=u and allegiance is null;
   if not found then raise exception 'already registered'; end if;
 end if;
 return game.record(op_id,body,jsonb_build_object('starting_gold',case when fresh then allowance else 0 end));
end $$;

-- Changing a portrait cannot change an affiliation, attribute, equipment or world balance.
create function game.change_icon(op_id uuid,rev bigint,portrait_id int)
returns jsonb language plpgsql security definer set search_path='' as $$
declare
 u uuid:=game.uid();
 body jsonb:=jsonb_build_array('change_icon',rev,portrait_id);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 if portrait_id is null or portrait_id not between 0 and 8 then raise exception 'invalid portrait'; end if;
 update game.account set icon_id=portrait_id where user_id=u and allegiance is not null;
 if not found then raise exception 'unregistered profile'; end if;
 return game.record(op_id,body,'{}'::jsonb);
end $$;

-- Invoked only by buy/rest after locking and charging the player. Retry returns the same receipt.
create function game.credit_town(paid int)
returns jsonb language plpgsql set search_path='' as $$
declare recipient int; amount bigint;
begin
 if paid<=0 then return jsonb_build_object('treasury_added',0); end if;
 update game.country c set treasury=c.treasury+paid
 from game.account a join game.town t on a.town=t.id
 where a.user_id=game.uid() and c.id=t.owner
 returning c.id,c.treasury into strict recipient,amount;
 return jsonb_build_object('recipient',recipient,'treasury_added',paid,'treasury',amount);
end $$;
grant execute on function game.credit_town(int) to game_rules;

create function game.buy(op_id uuid,rev bigint,shop_id text,item_id text)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid(); price int;
  body jsonb:=jsonb_build_array('buy',rev,shop_id,item_id);
  result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select cat.cost into price from game.catalog cat join game.account a on (cat.town is null or cat.town=a.town)
   where a.user_id=u and cat.shop=shop_id and cat.item=item_id;
 if not found then raise exception 'not sold'; end if;
 if exists(select 1 from game.owned where user_id=u and item=item_id) then raise exception 'already owned'; end if;
 update game.account set gold=gold-price where user_id=u and gold>=price;
 if not found then raise exception 'insufficient'; end if;
 insert into game.owned values(u,item_id,price);
 return game.record(op_id,body,jsonb_build_object('purchased',item_id)||game.credit_town(price));
end $$;

-- Calculate proceeds from the original receipt. The caller cannot submit an amount.
create function game.sell(op_id uuid,rev bigint,item_id text)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid(); proceeds int; chosen text;
 body jsonb:=jsonb_build_array('sell',rev,item_id);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select o.paid/2 into proceeds from game.owned o where o.user_id=u and o.item=item_id;
 if not found then raise exception 'not owned'; end if;
 select equipped into strict chosen from game.account where user_id=u;
 if chosen=item_id then
   select o.item into chosen from game.owned o join game.gear g on g.item=o.item
     where o.user_id=u and o.item<>item_id and g.slot='weapon' order by g.id limit 1;
   if not found then raise exception 'last weapon'; end if;
 end if;
 update game.account set gold=gold+proceeds, equipped=chosen,
        armor=nullif(armor,item_id), accessory=nullif(accessory,item_id)
   where user_id=u and gold<=2147483647-proceeds;
 if not found then raise exception 'gold limit'; end if;
 delete from game.owned where user_id=u and item=item_id;
 return game.record(op_id,body,jsonb_build_object('sold',item_id,'proceeds',proceeds));
end $$;

create function game.travel(op_id uuid,rev bigint,destination text)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid();
 body jsonb:=jsonb_build_array('travel',rev,destination);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 if not exists(select 1 from game.town where id=destination) then raise exception 'unknown town'; end if;
 if not exists (
    select 1 from game.account p join game.road r
      on r.a=least(p.town,destination) and r.b=greatest(p.town,destination)
     where p.user_id=u
 ) then raise exception 'not adjacent'; end if;
 update game.account set town=destination where user_id=u;
 return game.record(op_id,body,'{}'::jsonb);
end $$;

-- Resolve the fee and the fallback to camping from the locked account. The client supplies no amounts.
create function game.rest(op_id uuid,rev bigint)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid(); a game.account; dev int; cost int; camp boolean;
 body jsonb:=jsonb_build_array('rest',rev);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select * into strict a from game.account where user_id=u;
 select development into strict dev from game.town where id=a.town;
 cost:=game.inn_cost(game.max_hp(a.job,a.experience,a.origin)-a.hp,
                         game.max_mp(a.job,a.experience,a.origin)-a.mp,dev);
 if cost=0 then raise exception 'already rested'; end if;
 camp:=a.gold<cost;
 if camp and a.hp=game.max_hp(a.job,a.experience,a.origin) then raise exception 'insufficient'; end if;
 if camp then cost:=0; end if;
 update game.account set gold=gold-cost,hp=game.max_hp(job,experience,origin),
   mp=case when camp then mp else game.max_mp(job,experience,origin) end where user_id=u;
 return game.record(op_id,body,jsonb_build_object('paid',cost,'camped',camp)||game.credit_town(cost));
end $$;

create function game.learn(op_id uuid,rev bigint,ability_id int)
returns jsonb language plpgsql security definer set search_path='' as $$
declare
 u uuid:=game.uid(); profession int; price int; kind text; known boolean; t game.training;
 body jsonb:=jsonb_build_array('learn',rev,ability_id);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select job into strict profession from game.account where user_id=u;
 select cost,stat into price,kind from game.ability where id=ability_id and job=profession;
 if not found then raise exception 'invalid ability'; end if;
 select * into t from game.training where user_id=u and job=profession for update;
 if ability_id=any(t.learned) then raise exception 'already learned'; end if;
 -- An advanced job learns only after Strong Blow, the skill of the job below.
 -- Without the apprentice's, it may buy its own copy first.
 if profession<>0 then
   known:=exists(select 1 from game.training f where f.user_id=u and f.job=0 and 5=any(f.learned))
          or profession*100+5=any(coalesce(t.learned,'{}'));
   if kind='strong_blow' and known then raise exception 'already learned'; end if;
   if kind<>'strong_blow' and not known then raise exception 'strong blow required'; end if;
 end if;
 if coalesce(t.earned-t.spent,0)<price then
   raise exception 'insufficient job points';
 end if;
 update game.training set learned=array_append(learned,ability_id),spent=spent+price where user_id=u and job=profession;
 return game.record(op_id,body,jsonb_build_object('ability',ability_id,'cost',price));
end $$;

-- Draw once inside the same transaction as the receipt. No client-supplied
-- stats, seed, level, points, or identity enter this command.
create function game.carry(value int,minimum int,bonus int,ceiling int,rate int) returns int
language sql immutable strict set search_path='' as $$
 select least(ceiling,greatest(minimum,value*rate/3000)+bonus)
$$;
revoke all on function game.carry(int,int,int,int,int) from public;
grant execute on function game.carry(int,int,int,int,int) to game_rules;

create function game.change_job(op_id uuid,rev bigint,target int)
returns jsonb language plpgsql security definer set search_path='' as $$
declare
 u uuid:=game.uid(); a game.account;
 old_stats game.stats; bonus game.stats; rolled game.stats; rates int[];
 body jsonb:=jsonb_build_array('change_job',rev,target);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select * into strict a from game.account where user_id=u;
 if target is null or target not between 1 and 4 then raise exception 'unknown job'; end if;
 if a.experience<4900 or not exists(
    select 1 from game.training where user_id=u and job=0 and earned>=100
 ) then raise exception 'job locked'; end if;
 old_stats:=game.natural_stats(a.job,a.experience,a.origin);
 -- hp, mp, attack, defense, speed, intelligence, faith, mystery.
 bonus:=case target
    when 1 then row(185,0,52,52,10,0,10,0)::game.stats
    when 2 then row(65,7,32,0,52,20,0,52)::game.stats
    when 3 then row(45,82,10,10,10,52,27,27)::game.stats
    when 4 then row(74,52,20,26,10,27,52,10)::game.stats end;
 -- Draw independently, once after all validations. Keep exact ratios in the original receipt.
 rates:=array(select 1140+floor(random()*861)::int from generate_series(1,8));
 rolled:=row(game.carry(old_stats.hp,100,bonus.hp,1500,rates[1]),
             game.carry(old_stats.mp,50,bonus.mp,800,rates[2]),
             game.carry(old_stats.attack,20,bonus.attack,200,rates[3]),
             game.carry(old_stats.defense,10,bonus.defense,200,rates[4]),
             game.carry(old_stats.speed,12,bonus.speed,200,rates[5]),
             game.carry(old_stats.intelligence,15,bonus.intelligence,200,rates[6]),
             game.carry(old_stats.faith,10,bonus.faith,200,rates[7]),
             game.carry(old_stats.mystery,10,bonus.mystery,200,rates[8]))::game.stats;
 update game.account set job=target,experience=0,origin=rolled,hp=rolled.hp,mp=rolled.mp where user_id=u;
 return game.record(op_id,body,jsonb_build_object('previous_job',a.job,'previous_level',1+a.experience/100,
        'inheritance_rates',rates,'rate_denominator',3000));
end $$;

-- Adjust the positive integer power exactly once, before freezing the loadout.
-- With nearest-even rounding, 1.5 times an odd power rounds up only for powers 1 mod 4.
create function game.effective_gear(g game.gear,personal int)
returns game.gear language plpgsql immutable strict set search_path='' as $$
begin
 if personal>0 and g.element=personal then
   g.power:=case when g.slot='accessory'
      then g.power*3/2 + case when g.power%4=1 then 1 else 0 end
      else (g.power*6+2)/5 end;
 end if;
 return g;
end $$;
grant execute on function game.effective_gear(game.gear,int) to game_rules;

create function game.accept_hunt(op_id uuid,rev bigint,quest text)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid(); gate text;
 body jsonb:=jsonb_build_array('accept_hunt',rev,quest);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select d.required_hunt into gate from game.hunt q join game.destination d using(area) where q.id=quest;
 if not found then raise exception 'unknown hunt'; end if;
 if gate is not null and gate<>quest and not exists(
   select 1 from game.hunt_progress where user_id=u and hunt_id=gate and cleared
 ) then raise exception 'field locked'; end if;
 insert into game.hunt_progress(user_id,hunt_id) values(u,quest) on conflict do nothing;
 if not found then raise exception 'hunt already accepted'; end if;
 return game.record(op_id,body,jsonb_build_object('hunt',quest));
end $$;

create function game.depart(op_id uuid,rev bigint,destination text default 'bridge',quest text default null)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid(); slot uuid; batch int[]; gate text; target game.opponent;
 foes game.opponent[]; bounty game.hunt; item_price int; points int;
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
 batch:=game.issue_seeds();
 if quest is null then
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
   batch:=batch[1:1];
   foes:=array[target];
 end if;
 -- Store prices, gear and opponent stats before returning any seeds.
 insert into game.run(user_id,revision,ruleset,area,job_points,hunt_id,reward_item,reward_price,job,start_xp,start_hp,start_mp,boost,origin,weapon,armor,accessory,opponents,seeds)
   select u,rev+1,13,destination,points,quest,bounty.reward_item,item_price,a.job,a.experience,a.hp,a.mp,game.bonuses(a.job,t.learned,
            (select f.learned from game.training f where f.user_id=u and f.job=0)),a.origin,
          game.effective_gear(w,a.personal_element),game.effective_gear(d,a.personal_element),
          game.effective_gear(c,a.personal_element),foes,batch
   from game.account a
   left join game.training t using(user_id,job)
   join game.gear w on a.equipped=w.item and w.slot='weapon'
   left join game.gear d on a.armor=d.item and d.slot='armor'
   left join game.gear c on a.accessory=c.item and c.slot='accessory'
   where a.user_id=u returning id,seeds into strict slot,batch;
 return game.record(op_id,body,jsonb_build_object('run_id',slot,'area',destination,'hunt',quest,'job_points_per_win',points,'seeds',batch));
end $$;

create function game.settle(op_id uuid,rev bigint,slot uuid,acts text[])
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid(); runrow game.run; outcome text; wins int:=0; total bigint:=0; value int; xp int; gain int;
 points_left int; points int; total_points int:=0;
 enemy game.opponent; verdict text[]; remaining_hp int; remaining_mp int;
 body jsonb; result jsonb;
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
 select * into runrow from game.run where user_id=u and id=slot and revision=rev and not closed and ruleset=13 for update;
 if not found then raise exception 'inactive run'; end if;
 if cardinality(acts)>cardinality(runrow.opponents) then raise exception 'bad battle count'; end if;
 points_left:=2147483647-coalesce((select earned from game.training where user_id=u and job=runrow.job),0);
 xp:=runrow.start_xp; remaining_hp:=runrow.start_hp; remaining_mp:=runrow.start_mp;
 for i in 1..cardinality(acts) loop
    enemy:=runrow.opponents[i];
    verdict:=string_to_array(game.replay(acts[i],runrow.job,xp,runrow.weapon,runrow.armor,
      runrow.accessory,enemy,runrow.seeds[i],remaining_hp,remaining_mp,runrow.boost,runrow.origin),':');
    outcome:=verdict[1];
    if outcome is null or outcome not in ('win','loss','fled') or (outcome<>'win' and i<>cardinality(acts)) then
       raise exception 'invalid combat';
    end if;
    remaining_hp:=greatest(1,verdict[2]::int);
    remaining_mp:=verdict[3]::int;
    value:=case when outcome='win' then enemy.gold else 0 end;
    gain:=case when outcome='win' then least(9900-xp,enemy.xp) else 0 end;
    if outcome='win' then wins:=wins+1; end if;
    points:=case when outcome='win' then least(runrow.job_points,points_left) else 0 end;
    total_points:=total_points+points;
    points_left:=points_left-points;
    insert into game.reward(user_id,run_id,seq,amount,xp,job_pt)
      values (u,slot,i,value,gain,points);
    xp:=xp+gain;
    total:=total+value;
 end loop;
 update game.run set closed=true where id=slot and user_id=u;
 update game.account set gold=gold+total,experience=xp,hp=remaining_hp,mp=remaining_mp
  where user_id=u and experience=runrow.start_xp and job=runrow.job and origin=runrow.origin
    and hp=runrow.start_hp and mp=runrow.start_mp;
 if not found then raise exception 'inconsistent start'; end if;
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
        'hunt',runrow.hunt_id,'reward_item',case when wins=1 then runrow.reward_item end));
end $$;

-- One private definer per operation, limited owner with enforced RLS. Only typed, invoker wrappers in exposed API.
alter function game.sell(uuid,bigint,text) owner to game_rules;
alter function game.learn(uuid,bigint,int) owner to game_rules;
alter function game.world() owner to game_rules;
alter function game.change_job(uuid,bigint,int) owner to game_rules;
alter function game.change_icon(uuid,bigint,int) owner to game_rules;
alter function game.register(uuid,bigint,text,int,int,int,boolean) owner to game_rules;
alter function game.equip(uuid,bigint,text,text) owner to game_rules;
alter function game.buy(uuid,bigint,text,text) owner to game_rules;
alter function game.travel(uuid,bigint,text) owner to game_rules;
alter function game.rest(uuid,bigint) owner to game_rules;
alter function game.accept_hunt(uuid,bigint,text) owner to game_rules;
alter function game.depart(uuid,bigint,text,text) owner to game_rules;
alter function game.settle(uuid,bigint,uuid,text[]) owner to game_rules;
create function public.world() returns jsonb language sql stable security invoker
 set search_path='' as 'select game.world()';
create function public.register(op_id uuid,rev bigint,chosen text,nation int,affinity_id int,portrait_id int,fresh boolean)
 returns jsonb language sql security invoker set search_path = '' as 'select game.register($1,$2,$3,$4,$5,$6,$7)';
create function public.change_job(op_id uuid,rev bigint,target int)
 returns jsonb language sql security invoker set search_path = '' as 'select game.change_job($1,$2,$3)';
create function public.change_icon(op_id uuid,rev bigint,portrait_id int)
 returns jsonb language sql security invoker set search_path = '' as 'select game.change_icon($1,$2,$3)';
create function public.sell(op_id uuid,rev bigint,item_id text)
 returns jsonb language sql security invoker set search_path = '' as 'select game.sell($1,$2,$3)';
create function public.learn(op_id uuid,rev bigint,ability_id int)
 returns jsonb language sql security invoker set search_path = '' as 'select game.learn($1,$2,$3)';
create function public.equip(op_id uuid,rev bigint,slot_id text,item_id text)
 returns jsonb language sql security invoker set search_path = '' as 'select game.equip($1,$2,$3,$4)';
create function public.buy(op_id uuid,rev bigint,shop_id text,item_id text)
 returns jsonb language sql security invoker set search_path = '' as 'select game.buy($1,$2,$3,$4)';
create function public.travel(op_id uuid,rev bigint,destination text)
 returns jsonb language sql security invoker set search_path = '' as 'select game.travel($1,$2,$3)';
create function public.rest(op_id uuid,rev bigint)
 returns jsonb language sql security invoker set search_path = '' as 'select game.rest($1,$2)';
create function public.accept_hunt(op_id uuid,rev bigint,quest text)
 returns jsonb language sql security invoker set search_path = '' as 'select game.accept_hunt($1,$2,$3)';
create function public.depart(op_id uuid,rev bigint,destination text default 'bridge',quest text default null)
 returns jsonb language sql security invoker set search_path = '' as 'select game.depart($1,$2,$3,$4)';
create function public.settle(op_id uuid,rev bigint,slot uuid,acts text[])
 returns jsonb language sql security invoker set search_path = '' as 'select game.settle($1,$2,$3,$4)';
revoke execute on all functions in schema game from public,anon,authenticated;
grant execute on function game.uid() to game_rules;
revoke create on schema game from game_rules;
-- Supabase grants new public functions to anon and authenticated by default. Revoke the
-- wrappers here; the grants below reopen them to signed-in players only.
do $$ declare f regprocedure; begin
 for f in select p.oid::regprocedure from pg_proc p
   where p.pronamespace='public'::regnamespace and p.prosrc like 'select game.%' loop
  execute format('revoke execute on function %s from public,anon,authenticated',f);
 end loop;
end $$;
grant usage on schema game to authenticated;
grant execute on function game.world(),public.world() to authenticated;
grant execute on function game.change_job(uuid,bigint,int),public.change_job(uuid,bigint,int) to authenticated;
grant execute on function game.change_icon(uuid,bigint,int),public.change_icon(uuid,bigint,int) to authenticated;
grant execute on function game.register(uuid,bigint,text,int,int,int,boolean),public.register(uuid,bigint,text,int,int,int,boolean) to authenticated;
grant execute on function game.sell(uuid,bigint,text),public.sell(uuid,bigint,text) to authenticated;
grant execute on function game.learn(uuid,bigint,int),public.learn(uuid,bigint,int) to authenticated;
grant execute on function game.travel(uuid,bigint,text),game.equip(uuid,bigint,text,text),game.buy(uuid,bigint,text,text),game.rest(uuid,bigint),game.accept_hunt(uuid,bigint,text),game.depart(uuid,bigint,text,text),game.settle(uuid,bigint,uuid,text[]) to authenticated;
grant execute on function public.travel(uuid,bigint,text),public.equip(uuid,bigint,text,text),public.buy(uuid,bigint,text,text),public.rest(uuid,bigint),public.accept_hunt(uuid,bigint,text),public.depart(uuid,bigint,text,text),public.settle(uuid,bigint,uuid,text[]) to authenticated;
