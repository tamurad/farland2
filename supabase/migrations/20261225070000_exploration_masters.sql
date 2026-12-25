-- Exploration masters. All probabilities are server data. Each site owns a
-- monster row, including the non-combat visits (these use no combat commands).
-- PostgreSQL stores the run snapshots as an array of the opponent row type.
-- Keep old runs and their original stats intact while extending that type.
alter table game.run drop constraint run_opponents_check, drop constraint run_check2;
alter table game.run alter column opponents type jsonb using to_jsonb(opponents);
alter table game.opponent
  add column jewels int not null default 0 check(jewels>=0),
  add column guise int,
  add column mechanic text not null default '',
  add column intensity int not null default 0;
update game.opponent set guise=species;
create function game.restore_foes(snapshot jsonb) returns game.opponent[]
language sql immutable strict set search_path='' as $$
 select array(select jsonb_populate_record(null::game.opponent,
    item||jsonb_build_object('jewels',0,'guise',item->'species','mechanic','','intensity',0))
    from jsonb_array_elements(snapshot) with ordinality f(item,idx) order by idx)
$$;
alter table game.run alter column opponents type game.opponent[] using game.restore_foes(opponents);
drop function game.restore_foes(jsonb);
alter table game.run add constraint run_opponents_check
 check(cardinality(opponents) between 1 and case when hunt_id is null then 10 else 1 end),
 add constraint run_check2 check(cardinality(seeds)=cardinality(opponents));

create table game.place(
 id text primary key, title text not null, stars int not null check(stars between 2 and 7),
 species int unique not null references game.opponent, gold_min int not null check(gold_min>=0),
 gold_max int not null check(gold_max>=gold_min), rush text not null default '',
 chest text, sign_for text, sign text not null, story text not null, honor text not null, position int unique not null,
 gauge int not null default 1 check(gauge>0), can_shift boolean not null default false
);

-- The appearance refers to existing artwork and is independent of the species ID.
with sites(id,title,stars,species,guise,monster,skill,element,jewels,low,high,mechanic,rush,chest,sign_for,sign,story,honor,pos) as (
 values
  ('forest','神秘の森',2,101,9,'翠枝の主','木霊の牙',3,0,120000,240000,'','',null,'dragon','森じゅうの葉が黄金に染まる','','',1),
  ('palace','黄金の宮殿',3,102,21,'黄金の衛兵','王笏の盾',4,0,400000,1200000,'armor','',null,'dragon','玉座の竜像が目を開く','','',2),
  ('ruins','古戦場跡',3,103,17,'名もなき亡霊','亡者の鎌',5,10,0,0,'waves','',null,'arena','折れた戦旗がひとりでに立ち上がる','','',3),
  ('hill','隕石の丘',3,104,15,'星喰いの獣','隕石の雨',1,10,0,0,'orbit','',null,'spring','砕けた星が空へ舞い戻る','','',4),
  ('fairy','妖精の円舞',3,105,13,'風の妖精','祝福の踊り',3,0,0,0,'dance','',null,'spring','花冠が泉の方角を指す','','',5),
  ('cache','亡国の隠し蔵',3,106,11,'隠し蔵の番人','呪いの錠',5,0,400000,800000,'','',null,'dragon','錆びた錠が金の鱗に変わる','','',6),
  ('mist','霧の渓谷',4,107,4,'霧隠れの影','霞斬り',3,125,0,0,'mist','',null,'falls','霧の切れ間を蒼い翼がかすめる','','',7),
  ('camp','英霊の陣',4,108,21,'英霊','宿命の一撃',4,30,0,0,'class','',null,'arena','英霊が深紅の旗を掲げる','','',8),
  ('vault','宝物庫',4,109,14,'刻限の番人','封印の鎖',2,0,800000,1600000,'deadline','',null,'dragon','金貨が竜のかたちに集まる','','',9),
  ('temple','湖底の神殿',4,110,18,'深淵の水蛇','沈む祭壇',2,0,800000,1600000,'flood','',null,'falls','湖底から蒼い竜巻が立ちのぼる','','',10),
  ('goddess','女神像の間',4,111,17,'導きの女神','天啓',4,0,0,0,'boxes','',null,'falls','女神の瞳に滝が映る','','',11),
  ('tower','修行者の塔',2,112,15,'塔の試練','試し斬り',0,0,0,0,'tower','',null,'arena','最上階の扉が真紅に燃える','','',12),
  ('spring','精霊の泉',3,113,1,'泉の精霊','ひとしずく',2,0,0,0,'weak','lake',null,'lake','水面に星が映る','','',13),
  ('lake','星降る湖',4,114,12,'星影の大鹿','月光の角',2,20,0,0,'','',null,'moon','水に映る月だけが満ちている','','',14),
  ('moon','満月の夜空',5,115,16,'月白の山猫','流転の爪',4,0,0,0,'critical','sky',null,'sky','三つの流星が夜を切り裂く','','',15),
  ('sky','星降る夜空',5,116,22,'星座の守り竜','星界の息吹',4,0,0,0,'chest','','R',null,'星座が宝箱の鍵になる','','',16),
  ('izayoi','十六夜の滝',6,117,20,'虹霧の巨人','十六夜の砲声',2,0,0,0,'chest','','SR',null,'七色のしぶきが宝箱を包む','','',17),
  ('forge','輝石の廃都',6,118,21,'廃都の鍛冶守','星槌',1,0,0,0,'stone','',null,null,'砂の都に炉の火が戻る','','',18),
  ('falls','飛竜の滝',5,119,10,'蒼翼の飛竜','飛瀑の牙',3,0,0,0,'drill','',null,null,'蒼い竜が滝を昇る','','',19),
  ('arena','天空の闘技場',5,120,21,'紅蓮の決闘者','紅炎剣',1,30,0,0,'','crimson',null,null,'空に赤い剣が交わる','','',20),
  ('dragon','黄金竜の寝床',5,121,22,'黄金竜','黄金の咆哮',4,0,2000000,4000000,'','gold',null,null,'竜の寝床から金の光があふれる','','',21),
  ('abyss','深紅の魔境',6,122,19,'緋色の王','紅蓮の大鎌',1,600,0,0,'','crimson',null,null,'深紅の月が昇る','','',22),
  ('desert','月下の砂漠都市',6,123,14,'砂都の大公','砂塵の審判',5,0,16000000,16000000,'','',null,null,'砂漠に黄金の都が現れる','','',23),
  ('inverted','逆さの森',7,201,9,'樹海の天狼','幻影の調べ',1,120,2000000,2000000,'reverse','',null,null,'','空から根が伸び、鳥たちが地の底へ飛んでいく。','逆さの枝を渡る者',24),
  ('mirror','もう一人の自分',7,202,21,'いつかの自分','幻影の調べ',2,120,2000000,2000000,'mirror','',null,null,'','向こうの剣士が、あなたと同じ武器を構えた。','鏡界の旅人',25),
  ('king','ミミックの王',7,203,11,'宝箱の王','幻影の調べ',3,120,2000000,2000000,'stack','',null,null,'','足元の箱の上に、九つの箱が飛び乗った！','十箱の征服者',26),
  ('still','時の止まった戦場',7,204,15,'止まった兵士','幻影の調べ',4,120,2000000,2000000,'still','',null,null,'','雨粒は宙に浮き、剣先からしずくがこぼれない。','静止した一秒',27),
  ('pale','白い草原',7,205,12,'白露の霊獣','幻影の調べ',5,120,2000000,2000000,'white','',null,null,'','世界から色が抜けて、自分の足音だけが残った。','雪原の足跡',28),
  ('child','迷子の幼竜',7,206,10,'はぐれた幼竜','幻影の調べ',1,120,2000000,2000000,'visit','',null,null,'','翼がまだ小さい。山のほうから母竜の声がする。','竜の道しるべ',29),
  ('whale','空飛ぶ鯨',7,207,1,'雲海の主','幻影の調べ',2,120,2000000,2000000,'visit','',null,null,'','雲の中から大きな背が現れた。ひととき空の旅をしよう。','雲海の客人',30),
  ('peddler','真夜中の行商',7,208,17,'顔のない商人','幻影の調べ',3,120,2000000,2000000,'visit','',null,null,'','「お代は結構。お好きな飾りをひとつだけ」','宵の取引人',31),
  ('veteran','前作の勇者',7,209,21,'かつての勇者','幻影の調べ',4,120,2000000,2000000,'legacy','',null,null,'','見覚えのある石橋で、古い時代の勇者が挑んできた。','時代をつなぐ剣',32),
  ('feast','敵たちの宴',7,210,1,'宴の主催者','幻影の調べ',5,120,2000000,2000000,'visit','',null,null,'','たき火の周りで魔物たちが踊る。輪に入れてくれそうだ。','焚き火の仲間',33),
  ('picker','星拾いの少女',7,211,4,'星拾い','幻影の調べ',1,120,2000000,2000000,'visit','',null,null,'','「いっしょに、こぼれた星を拾ってくれませんか」','小さな星の友',34),
  ('giant','巨人の足跡',7,212,20,'山脈の巨人','幻影の調べ',2,120,2000000,2000000,'giant','',null,null,'','地面がせり上がった。山だと思ったものは巨人の足だった。','大地を揺らす者',35),
  ('moons','二つの月',7,213,12,'双月の旅人','幻影の調べ',3,120,2000000,2000000,'visit','',null,null,'','二つの月の下で、すべての導き手が天を見上げている。','双月の立会人',36),
  ('sleep','眠れる神竜',7,214,22,'眠れる神竜','幻影の調べ',4,120,2000000,2000000,'sleep','',null,null,'','神竜の長い夢。起こすか、そっと立ち去るか。','夢の守り手',37),
  ('future','滅びた未来の街',7,215,17,'忘れられた街','幻影の調べ',5,120,2000000,2000000,'visit','',null,null,'','花の街はひっそりと眠る。かすかに泉の音が聞こえる。','未来を知る者',38),
  ('sea','星の海',7,216,12,'星の海','幻影の調べ',1,120,2000000,2000000,'visit','',null,null,'','足もとに銀河が渦巻く。空も海も、どこまでも虹色だ。','天の川の渡し守',39),
  ('first','最初の冒険者',7,217,21,'最初の冒険者','幻影の調べ',2,120,2000000,2000000,'visit','',null,null,'','誰も踏み入れたことのない草原。最初の一歩の記憶をたどる。','はじまりの証人',40),
  ('root','世界樹の根元',7,218,6,'世界樹','幻影の調べ',3,120,2000000,2000000,'visit','',null,null,'','太い根の間に二十三の扉。これまでの道が一本につながる。','世界樹の巡礼者',41),
  ('myth1','夜明けの織り手',7,219,13,'夜明けの織り手','幻影の調べ',4,120,2000000,2000000,'visit','',null,null,'','旅路が光の糸になり、まだ誰も見たことのない朝を織り上げる。','暁を織る者',42),
  ('myth2','星の還る場所',7,220,12,'最後の星','幻影の調べ',5,120,2000000,2000000,'visit','',null,null,'','すべての星が足もとに集まり、小さなひとつの光に還った。','星の帰りを待つ者',43)
), monsters as (
 insert into game.opponent(species,element,hp,mp,attack,defense,speed,intelligence,faith,mystery,
   gold,xp,name,skill,level,job_points,jewels,guise,mechanic,intensity)
 select s.species,s.element,b.hp,b.mp,b.attack,b.defense,b.speed,b.intelligence,b.faith,b.mystery,
   b.gold,b.xp,s.monster,s.skill,b.level,1,s.jewels,s.guise,s.mechanic,
   case s.mechanic when 'flood' then 5 when 'deadline' then 3 when 'critical' then 25 when 'waves' then 2 else 0 end
 from sites s join game.opponent b on b.species=s.guise returning species
)
insert into game.place(id,title,stars,species,gold_min,gold_max,rush,chest,sign_for,sign,story,honor,position,gauge,can_shift)
 select s.id,s.title,s.stars,s.species,s.low,s.high,s.rush,s.chest,s.sign_for,s.sign,s.story,s.honor,s.pos,
 case s.id when 'forest' then 10 when 'lake' then 30 else 1 end,
 s.id in ('hill','ruins','camp','mist','arena','lake') from sites s join monsters using(species);

create table game.place_rate(
 site text primary key references game.place, one_in int not null check(one_in>0),
 grass boolean not null, boostable boolean not null
);
insert into game.place_rate values
  ('forest',115,true,true),
  ('tower',134,true,true),
  ('palace',535,false,true),
  ('ruins',525,false,true),
  ('hill',860,true,true),
  ('fairy',1600,true,true),
  ('cache',1050,false,true),
  ('lake',3000,true,true),
  ('abyss',100000,true,false),
  ('desert',80000,true,false),
  ('inverted',200000,true,false),
  ('mirror',200000,true,false),
  ('king',200000,true,false),
  ('still',200000,true,false),
  ('pale',200000,true,false),
  ('child',200000,true,false),
  ('whale',200000,true,false),
  ('peddler',200000,true,false),
  ('veteran',200000,true,false),
  ('feast',200000,true,false),
  ('picker',200000,true,false),
  ('giant',200000,true,false),
  ('moons',900000,true,false),
  ('sleep',900000,true,false),
  ('future',900000,true,false),
  ('sea',900000,true,false),
  ('first',900000,true,false),
  ('root',900000,true,false),
  ('myth1',4000000,true,false),
  ('myth2',4000000,true,false);

create table game.place_route(
 source text references game.place, target text references game.place,
 numerator int not null check(numerator>0), denominator int not null check(denominator>=numerator),
 kind text not null check(kind in ('route','chance','miss','upgrade')), jackpot boolean not null,
 primary key(source,target)
);
insert into game.place_route values
  ('forest','dragon',50,10000,'route',true),
  ('forest','spring',500,10000,'route',true),
  ('forest','hill',1000,10000,'route',false),
  ('forest','fairy',300,10000,'route',false),
  ('palace','dragon',100,10000,'route',true),
  ('palace','goddess',800,10000,'route',false),
  ('palace','vault',1000,10000,'route',false),
  ('ruins','arena',300,10000,'route',true),
  ('ruins','camp',2000,10000,'route',false),
  ('hill','spring',1000,10000,'route',true),
  ('hill','fairy',2000,10000,'route',false),
  ('fairy','dragon',500,10000,'route',true),
  ('fairy','spring',500,10000,'route',true),
  ('fairy','falls',500,10000,'route',true),
  ('fairy','arena',500,10000,'route',true),
  ('cache','dragon',200,10000,'route',true),
  ('cache','vault',2000,10000,'route',false),
  ('mist','spring',500,10000,'route',true),
  ('mist','falls',1500,10000,'route',true),
  ('mist','arena',1500,10000,'route',true),
  ('camp','arena',800,10000,'route',true),
  ('camp','mist',1600,10000,'route',false),
  ('vault','dragon',500,10000,'route',true),
  ('temple','dragon',300,10000,'route',true),
  ('temple','falls',3000,10000,'route',true),
  ('goddess','dragon',500,10000,'route',true),
  ('goddess','spring',500,10000,'route',true),
  ('goddess','falls',3000,10000,'route',true),
  ('tower','arena',300,10000,'route',true),
  ('lake','moon',3000,10000,'route',true),
  ('lake','temple',2000,10000,'route',false),
  ('lake','forge',100,10000,'route',false),
  ('spring','lake',1,28,'chance',true),
  ('moon','sky',1,40,'chance',true),
  ('moon','forge',1,9,'miss',false),
  ('sky','izayoi',8,100,'upgrade',false);
create table game.key_route(site text primary key references game.place, weight int not null check(weight>0));
insert into game.key_route values
 ('sky',1),('izayoi',1),('falls',1),('lake',1),('forge',1),('dragon',1),('arena',1);

create table game.rush_prize(
 rush text, tier int check(tier between 1 and 3),
 weight int not null check(weight>0), low int not null check(low>0), high int not null check(high>=low),
 primary key(rush,tier)
);
insert into game.rush_prize values
 ('gold',1,88,20000,60000),('gold',2,10,100000,300000),('gold',3,2,800000,1200000),
 ('crimson',1,88,1,5),('crimson',2,10,8,12),('crimson',3,2,20,40);

create table game.explore_rule(
 single boolean primary key default true check(single), forest_limit int not null, sky_limit int not null,
 gauge_max int not null, boost_turns int not null, boost_factor int not null, promote_in int not null,
 rush_turns int not null, blessing_turns int not null, blessings_max int not null,
 gold_shift_in int not null, rainbow_shift_in int not null, gold_factor int not null, rainbow_factor int not null,
 gilded_in int not null, gilded_factor int not null, stag_factor int not null, grass_divisor int not null,
 sign_in int not null, reversal_in int not null, tower_points int[] not null, hint_in int not null,
 fall_pt int not null, fall_jewels int not null, box_gold int not null, box_jewels int not null,
 cap_bonus int not null, witch_in int not null, witch_percent int not null, witch_hours int not null,
 ur_in int not null, ad_stamina int not null, ad_daily int not null, ad_turns int not null, ad_extensions int not null,
 check(0<all(array[forest_limit,sky_limit,gauge_max,boost_turns,boost_factor,promote_in,rush_turns,
    blessing_turns,blessings_max,gold_shift_in,rainbow_shift_in,gold_factor,rainbow_factor,gilded_in,
    gilded_factor,stag_factor,grass_divisor,sign_in,reversal_in,hint_in,witch_in,witch_hours,ur_in])),
 check(cardinality(tower_points)=5 and 0<all(tower_points)),
 check(ad_stamina*ad_daily<=250 and ad_stamina>0 and ad_daily>0)
);
insert into game.explore_rule values
 (true,300,30000,100,10,2,10,10,5,2,10,100,3,10,40,5,5,2,20,10,'{5,10,15,20,50}',3,
  150,50,1600000,20,25,200,70,24,5,50,5,5,3);

create table game.sky_rate(
 color text primary key, hit int not null, step int not null, miss int not null,
 entrance_every int, entrance_trust float8 not null,
 check(hit>=0 and step>=0 and miss>=0 and entrance_trust between 0 and 1)
);
insert into game.sky_rate values
 ('white',5,20,60,null,0.004),('blue',20,45,32,7,0.1),('gold',45,35,8,25,0.4),('rainbow',30,0,0,250,1);

create table game.guide_rule(
 single boolean primary key check(single), own_rate float8, rabbit_rate float8, miss_rabbit float8,
 horn_hit float8, horn_miss float8
);
insert into game.guide_rule values (true,.6,.25,.7,35.0/75,.1);
create table game.guide(
 target text primary key references game.place, icon text not null, except_at text
);
insert into game.guide values ('spring','deer',null),('moon','deer',null),('dragon','snake','forest'),
                              ('falls','wyvern',null),('arena','knight',null);

-- Private, server-owned randomness. No RPC accepts a seed, timestamp, prize or roll.
create function game.luck() returns float8 language sql volatile set search_path='' as $$select random()$$;
create function game.pick_int(lo int,hi int) returns int language sql volatile strict set search_path='' as $$
 select lo+floor(game.luck()*(hi-lo+1))::int
$$;
create function game.route_hit(a text,b text) returns boolean language sql volatile set search_path='' as $$
 select coalesce((select game.luck() < numerator::float8/denominator from game.place_route where source=a and target=b),false)
$$;
-- Conditional likelihoods are shared between the live rolls and the atlas.
-- A forest-to-dragon result always keeps the rabbit, even under rainbow skies.
create function game.guide_weights(place text,dest text)
 returns table(icon text,chance float8) language sql stable set search_path='' as $$
 with options as (
   select r.target,g.icon from game.place_route r join game.guide g using(target)
    where r.source=place and r.kind='route' and g.except_at is distinct from place
 ), c as (
   select count(*) n,coalesce(bool_or(target=dest),false) known,
      (exists(select 1 from game.guide where target=dest and except_at=place) or count(*)=0) hidden
   from options
 ), amounts as (
   select o.icon,coalesce(o.target=dest,false) real_guide,
     case when c.hidden then 0
          when not c.known then (1-r.miss_rabbit)/c.n
          when c.n=1 then 1-r.rabbit_rate
          when o.target=dest then r.own_rate
          else (1-r.own_rate-r.rabbit_rate)/(c.n-1) end p
   from options o cross join c cross join game.guide_rule r
   union all select 'rabbit',false,case when hidden then 1 when known then r.rabbit_rate else r.miss_rabbit end
    from c cross join game.guide_rule r
 )
 select t.icon,t.chance from amounts m cross join game.guide_rule r cross join lateral
  (select case when m.real_guide then r.horn_hit else r.horn_miss end h) x
 cross join lateral (values(m.icon,case when m.icon='deer' then m.p*(1-x.h) else m.p end),
                           ('horn',case when m.icon='deer' then m.p*x.h else 0 end)) t(icon,chance)
 where t.chance>0
$$;

-- Per-destination odds conditional on each observed sky and guide.
create view game.omen_odds as
 with links as (
    select source,target,jackpot,numerator::float8/denominator p from game.place_route where kind='route'
 ), outcomes as (
    select * from links union all select source,null,false,1-sum(p) from links group by source
 ), joint as (
    select r.source,s.color,w.icon,r.target,r.jackpot,
        r.p*w.chance*(case when r.jackpot then s.hit when r.target is null then s.miss else s.step end) p
    from outcomes r cross join game.sky_rate s cross join lateral game.guide_weights(r.source,r.target) w
 )
 select source,color,icon,target,jackpot,100*p/sum(p) over(partition by source,color,icon) percent
 from joint where p>0;

-- Calibrate sky frequency to the actual field and boost. Scaling the suggested
-- frequencies is necessary: the grassland's total entrance chance is < 1/7*10%+1/25*40%+1/250.
create function game.entry_color(p float8,hit boolean) returns text
language plpgsql volatile set search_path='' as $$
declare base float8; scale float8; x float8:=game.luck(); row_ record;
begin
 if p>=1 then return 'rainbow'; end if;
 if p<=0 then return ''; end if;
 select entrance_trust into base from game.sky_rate where color='white';
 select greatest(0,(p-base)/sum((entrance_trust-base)/entrance_every)) into scale
    from game.sky_rate where entrance_every>0;
 for row_ in select * from game.sky_rate where entrance_every>0 order by entrance_every desc loop
   x:=x-scale/row_.entrance_every*case when hit then row_.entrance_trust/p else (1-row_.entrance_trust)/(1-p) end;
   if x<0 then return row_.color; end if;
 end loop;
 return '';
end $$;

-- Monster ticket odds come from special_rate. The stag pays 5x the mean
-- ordinary gold in its own field. Gold remains integral, rounded half up.
create or replace function game.encounter(area text, seed int) returns game.opponent
language plpgsql stable strict set search_path='' as $$
declare foe game.opponent;
begin
 select * into strict foe from game.opponent where species=game.draw(area,seed);
 if foe.species=11 then foe.gold:=foe.gold+((seed-1)/100)%25001;
 elsif foe.species=12 then
   select round(avg(o.gold)*r.stag_factor)::int into strict foe.gold
    from game.opponent o cross join game.explore_rule r
    where (area='grassland' and species between 1 and 10) or (area='mine' and species between 13 and 22)
    group by r.stag_factor;
 end if;
 return foe;
end $$;

revoke all on game.place,game.place_rate,game.place_route,game.key_route,game.rush_prize,game.explore_rule,game.sky_rate,game.guide_rule,game.guide,game.omen_odds from public,anon,authenticated;
grant select on game.place,game.place_rate,game.place_route,game.key_route,game.rush_prize,game.explore_rule,game.sky_rate,game.guide_rule,game.guide,game.omen_odds to game_rules;

grant usage,create on schema game to game_rules;
alter function game.luck() owner to game_rules;
revoke execute on function game.luck() from public,anon,authenticated;
alter function game.pick_int(int,int) owner to game_rules;
revoke execute on function game.pick_int(int,int) from public,anon,authenticated;
alter function game.route_hit(text,text) owner to game_rules;
revoke execute on function game.route_hit(text,text) from public,anon,authenticated;
alter function game.guide_weights(text,text) owner to game_rules;
revoke execute on function game.guide_weights(text,text) from public,anon,authenticated;
alter function game.entry_color(float8,boolean) owner to game_rules;
revoke execute on function game.entry_color(float8,boolean) from public,anon,authenticated;
revoke create on schema game from game_rules;
