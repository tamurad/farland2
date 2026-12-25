-- The two field awards count ordinary species only. Appearance is not identity:
-- a forest guardian and a meadow wolf can use the very same artwork.
create table game.bestiary_section(
 id text primary key, position int not null unique, tab text not null, title text not null,
 area text unique references game.destination, item text check(item in ('herb','pill')),
 check((area is null)=(item is null))
);
insert into game.bestiary_section values
 ('grassland',1,'草原','そよ風の草原','grassland','herb'),
 ('mine',2,'坑道','蒼晶の坑道','mine','pill'),
 ('rare',3,'希少','全フィールド共通の希少種',null,null),
 ('hunt',4,'依頼','酒場の討伐依頼',null,null),
 ('special',5,'特殊','特殊な場所の主',null,null),
 ('phantom',6,'幻','幻の遭遇',null,null);
create table game.bestiary_species(
 species int primary key references game.opponent, section text not null references game.bestiary_section,
 lore text not null check(length(lore)>0)
);
insert into game.bestiary_species values
 (1,'grassland','朝露の残る草むらに集まる。体を透かすと、さっき飲み込んだ花びらが見える。'),
 (2,'grassland','跳ぶ前に、長い耳をぴたりと背に伏せる。小さな角には木の幹を貫く力がある。'),
 (3,'grassland','雨上がりに列をなして引っ越す。くしゃみをすると、傘から雲のような胞子が舞う。'),
 (4,'grassland','日暮れの鐘を合図に古い風車から飛び立つ。草の揺れる音だけで獲物の位置を当てる。'),
 (5,'grassland','巣に蓄えた蜜は、冬を越すと琥珀色に固まる。甘い香りのする草陰には鋭い針が待つ。'),
 (6,'grassland','背中の苔に小鳥が巣を作るほど、普段は動かない。怒らせると甲羅ごと坂を転げ下りてくる。'),
 (7,'grassland','尻尾に灯した火で旅人を迷わせる。夜明けの草原に丸い焦げ跡を残す。'),
 (8,'grassland','鼻先で土を掘り返し、好物の球根を探す。走り始めると、曲がることさえ忘れてしまう。'),
 (9,'grassland','風下から群れで近づく草原の狩人。一頭が遠吠えを始めたら、背後にも気を配ろう。'),
 (10,'grassland','芽吹きの季節に初めて空を飛ぶ若い竜。翼はまだ柔らかいが、ひと息で草木をなぎ倒す。'),
 (11,'rare','箱の中から聞こえる金貨の音は、獲物を呼ぶための歯ぎしり。口の奥には本物の財宝もある。'),
 (12,'rare','星明かりを枝角に宿し、夜道を駆ける。蹄の跡に触れた剣士は、幾百もの戦いの記憶を得るという。'),
 (13,'mine','坑夫のランプと同じ色に羽を光らせる。舞い落ちる鱗粉は火の粉のように熱い。'),
 (14,'mine','砕けた黄鉄鉱を背負って歩く。鋏で岩を打つ音は、遠くの採掘音とよく似ている。'),
 (15,'mine','捨てられた道具を器用に修理して使う。つるはしの柄には掘り当てた鉱脈の数が刻まれている。'),
 (16,'mine','鉱石に爪をこすりつけて電気を蓄える。暗闇に青い火花が散ったら、もう跳びかかっている。'),
 (17,'mine','廃坑の奥で帰りの鐘を待ち続ける。揺らめく灯火の中に、かつての仲間の顔が浮かぶ。'),
 (18,'mine','水気の多い岩壁に潜み、足もとへ霧を吐く。影を踏まれたように足が重くなる。'),
 (19,'mine','岩の裂け目に流れる溶岩で尾針を熱する。赤く光る針が冷める前に何度も獲物を刺す。'),
 (20,'mine','氷柱を鎧にして、地下水脈を守り続ける。砕けた拳も一晩のうちに凍りつき、元に戻る。'),
 (21,'mine','封鎖された坑道を今も巡回する黒い鎧。立入禁止の札を越えた者には容赦なく斧を振り下ろす。'),
 (22,'mine','角の水晶を震わせて仲間と歌い交わす。その声に共鳴して、坑道じゅうの結晶が紫に輝く。'),
 (23,'hunt','岩盤を突き破り、坑口に巣を作った獣。黒い角に残る無数の傷が、坑夫たちの苦闘を物語る。'),
 (101,'special','ひと声で森の枝先を揺らす。葉擦れにまぎれて近づき、森を荒らす者の前にだけ姿を見せる。'),
 (102,'special','空の玉座に今も忠誠を誓う衛兵。幾重にも重ねた黄金の盾が、主の留守を守り抜く。'),
 (103,'special','戦旗が倒れた夜を何度も繰り返す。最初の影を退けると、倒れた戦友がその武器を拾い上げる。'),
 (104,'special','夜ごと丘に落ちる隕石をかじる。飲み込んだ星によって、体に宿す属性が次々と変わる。'),
 (106,'special','盗賊が置き忘れた鍵を飲み込んだ番人。滅んだ王家の紋章を、今でも大事に磨いている。'),
 (107,'special','谷を満たす霧の中で足音だけが近づいてくる。刃が閃く一瞬だけ、その輪郭が見える。'),
 (108,'special','挑んだ者と同じ道を歩んだ古の英霊。剣を交えることこそが、後輩への何よりの教えだという。'),
 (109,'special','大扉の砂時計と命を分け合う。最後の一粒が落ちると、宝物庫は再び閉ざされる。'),
 (110,'special','祭壇を幾重にも取り巻く長い水蛇。戦いが長引くほど、水位が上がり息が苦しくなる。'),
 (112,'special','上階へ向かう修行者の前に立ちはだかる。高く昇るほど、試し斬りの一太刀も重くなる。'),
 (113,'special','泉の水を両手ですくうと、手のひらの上で笑う。星降る湖へ通じる水脈を知っている。'),
 (114,'special','湖に映る星を踏んで歩く。角を水に浸す夜には、月まで続く銀色の道が現れる。'),
 (115,'special','満月の光を爪に集めて跳ぶ。月が雲に隠れる瞬間まで、息を潜めて急所を狙っている。'),
 (116,'special','星座の隙間を泳ぎ、夜空の宝箱を守る竜。その吐息は細かな流れ星となって降り注ぐ。'),
 (117,'special','滝のしぶきを七色の盾に変える。十六夜の月が昇ると、滝音をかき消すほどの砲声が響く。'),
 (118,'special','火の消えた炉のそばで、最後の一振りを鍛え続ける。星槌の火花は神鍛の輝石になる。'),
 (119,'special','落ちる水に逆らって翼を鍛える飛竜。滝を昇りきった者だけを好敵手と認める。'),
 (120,'special','天空の石舞台で挑戦者を待つ。勝敗が決まると、剣の炎を静かに消して一礼する。'),
 (121,'special','金貨の山を寝床にしてきた竜。寝返りを打つたびに、鱗の隙間から古い金貨がこぼれる。'),
 (122,'special','深紅の月が照らす魔境の王。大鎌を振るうたび、刃からこぼれた炎が赤い宝石に変わる。'),
 (123,'special','砂の下に眠る都を治める大公。月が天頂を通るわずかな時だけ、謁見の間を開く。'),
 (201,'phantom','天と地が入れ替わった森で、根の上を駆ける狼。水たまりをのぞくと、空を走る姿が映る。'),
 (202,'phantom','鏡の向こうで別の道を選んだ剣士。武器の重さも構えの癖も、こちらと寸分違わない。'),
 (203,'phantom','十の宝箱が重なってできた王。どの箱が王冠をかぶるか、夜な夜な相談しているらしい。'),
 (204,'phantom','宙に浮いた雨粒の間で、剣を振り下ろす直前の一秒を生き続けている。'),
 (205,'phantom','色の消えた草原を渡る白い獣。足跡にたまった露だけが、朝日の色を覚えている。'),
 (209,'phantom','雲海にそびえる聖剣の下で出会った剣士。古い物語の結末を知る者は、もうほとんどいない。'),
 (212,'phantom','丘と見まがう巨体の持ち主。雨季にはひとつの足跡が小さな湖になる。'),
 (214,'phantom','長い夢の中で世界の始まりを見守る竜。寝息のたびに空の星がひとつずつ明滅する。');
-- Keep one bounded record per species for this adventure. Restarting deletes
-- game.journey, while the immutable accounting history in game.reward survives.
alter table game.journey add column pills int not null default 0 check(pills>=0);
alter table game.stamina_rule add column pill_power int not null default 50 check(pill_power>0);
create table game.bestiary_defeat(
 user_id uuid references game.journey on delete cascade,
 species int references game.bestiary_species, defeats bigint not null check(defeats>0),
 specimen jsonb not null, primary key(user_id,species)
);
create table game.bestiary_claim(
 user_id uuid references game.journey on delete cascade, area text references game.bestiary_section(area),
 claimed_at timestamptz not null default now(), primary key(user_id,area)
);
alter table game.bestiary_defeat enable row level security;
alter table game.bestiary_claim enable row level security;
create policy self on game.bestiary_defeat to game_rules
 using(user_id=(select game.uid())) with check(user_id=(select game.uid()));
create policy self on game.bestiary_claim to game_rules
 using(user_id=(select game.uid())) with check(user_id=(select game.uid()));
revoke all on game.bestiary_section,game.bestiary_species,game.bestiary_defeat,game.bestiary_claim
 from public,anon,authenticated;
grant select on game.bestiary_section,game.bestiary_species to game_rules;
grant select,insert,update(defeats,specimen) on game.bestiary_defeat to game_rules;
grant select,insert on game.bestiary_claim to game_rules;

-- Show the opponent as actually fought (including tower floor and mirror stats)
-- and the last payout, including bonus gold and the EXP cap.
create function game.bestiary_sample(foe game.opponent,field text,payout game.reward)
returns jsonb language sql immutable set search_path='' as $$
 select to_jsonb(foe)||jsonb_build_object('field',field,'gold',payout.amount,
        'xp',payout.xp,'job_points',payout.job_pt,'jewels',payout.jewels)
$$;
-- Only server-validated wins enter the book. A successful visit without a
-- battle has no roster entry. This runs in the same transaction as settle.
create function game.record_defeat() returns trigger language plpgsql set search_path='' as $$
declare battle record;
begin
 select r.opponents[new.seq] foe,r.area into strict battle
   from game.run r where r.id=new.run_id and r.user_id=new.user_id;
 if exists(select from game.bestiary_species s where s.species=(battle.foe).species) then
   -- A quest can be the first departure and does not itself open a journey.
   insert into game.journey(user_id) values(new.user_id) on conflict do nothing;
   insert into game.bestiary_defeat as d(user_id,species,defeats,specimen)
    values(new.user_id,(battle.foe).species,1,game.bestiary_sample(battle.foe,battle.area,new))
    on conflict (user_id,species) do update set defeats=d.defeats+1,specimen=excluded.specimen;
 end if;
 return null;
end $$;
create trigger bestiary_win after insert on game.reward
 for each row when (new.outcome='win') execute function game.record_defeat();

-- The first rulesets stored no outcome. Losses and escapes gave zero of
-- everything. Ignore earlier characters on accounts that started over.
with restart as (
 select user_id,max((args->>1)::bigint) rev from game.receipt
 where args->>0='register' and args->>6='true' group by user_id
), wins as (
 select r.user_id,m.species,game.bestiary_sample(r.opponents[q.seq],r.area,q) specimen,
        count(*) over(partition by r.user_id,m.species) defeats,
        row_number() over(partition by r.user_id,m.species order by r.revision desc,q.seq desc) n
 from game.reward q join game.run r on r.id=q.run_id and r.user_id=q.user_id
 join game.bestiary_species m on m.species=(r.opponents[q.seq]).species
 left join restart f on f.user_id=r.user_id
 where r.revision>coalesce(f.rev,-1)
   and (q.outcome='win' or (q.outcome is null and (q.amount>0 or q.job_pt>0 or q.xp>0)))
), ensure_journey as (
 insert into game.journey(user_id) select distinct user_id from wins on conflict do nothing
)
insert into game.bestiary_defeat(user_id,species,defeats,specimen)
 select user_id,species,defeats,specimen from wins where n=1;

-- The badge, book and reward command use one completion rule. A second
-- victory over the same species updates the specimen, never the denominator.
create function game.bestiary_progress()
returns table(section text,area text,item text,total int,defeated int,claimed boolean)
language sql stable set search_path='' as $$
 select s.id,s.area,s.item,count(*)::int,count(d.species)::int,c.user_id is not null
 from game.bestiary_section s join game.bestiary_species m on m.section=s.id
 left join game.bestiary_defeat d on d.species=m.species and d.user_id=game.uid()
 left join game.bestiary_claim c on c.area=s.area and c.user_id=game.uid()
 group by s.id,c.user_id
$$;
create function game.bestiary_ready() returns boolean
language sql stable security definer set search_path='' as $$
 select exists(select from game.bestiary_progress() where item is not null and total=defeated and not claimed)
$$;
create function game.bestiary() returns jsonb
language sql stable security definer set search_path='' as $$
 select jsonb_build_object('sections',jsonb_agg(jsonb_build_object(
    'id',s.id,'tab',s.tab,'title',s.title,'total',p.total,'defeated',p.defeated,'claimed',p.claimed,
    'area',s.area,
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

create or replace function game.stamina() returns jsonb
language sql stable security definer set search_path='' as $$
 select jsonb_build_object('current',n.current,'max',n.cap,'period',r.regen_seconds,
   'next',case when n.current>=n.cap then 0 else greatest(1,ceil(r.regen_seconds-extract(epoch from now()-n.since)))::int end,
   'herbs',a.herbs,'herb_power',r.herb_power,'herb_price',r.herb_price+r.herb_step*n.bought,'herb_step',r.herb_step,
   'pills',coalesce(j.pills,0),'pill_power',r.pill_power,
   'item_left',greatest(0,r.item_daily-n.recovered),
   'reset',ceil(extract(epoch from (n.today+1+time '5:00') at time zone 'Asia/Tokyo'-now()))::int)
 from game.account a left join game.journey j using(user_id)
 cross join game.stamina_rule r cross join game.stamina_now() n where a.user_id=game.uid()
$$;
create function game.claim_bestiary(op_id uuid,rev bigint,field text)
returns jsonb language plpgsql security definer set search_path='' as $$
declare
 u uuid:=game.uid(); reward_ record;
 body jsonb:=jsonb_build_array('claim_bestiary',rev,field);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select * into reward_ from game.bestiary_progress() where area=field;
 if not found or reward_.total<>reward_.defeated then raise exception 'incomplete bestiary'; end if;
 if reward_.claimed then raise exception 'already claimed'; end if;
 insert into game.bestiary_claim(user_id,area) values(u,field);
 if reward_.item='herb' then
   update game.account set herbs=herbs+1 where user_id=u and herbs<9999;
   if not found then raise exception 'herbs full'; end if;
 elsif reward_.item='pill' then
   update game.journey set pills=pills+1 where user_id=u;
 else raise exception 'unknown prize'; end if;
 return game.record(op_id,body,jsonb_build_object('stamina',game.stamina(),'bestiary_ready',game.bestiary_ready()));
end $$;

-- Herbs and pills use the same 05:00 JST reset, cap and daily allowance.
-- Never burn an item that cannot deliver its entire effect.
create function game.recover_with_item(op_id uuid,rev bigint,pill boolean)
returns jsonb language plpgsql set search_path='' as $$
declare
 u uuid:=game.uid(); a game.account; r game.stamina_rule; amount int;
 body jsonb:=jsonb_build_array(case when pill then 'use_pill' else 'use_herb' end,rev);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 perform game.refresh_stamina();
 select * into strict a from game.account where user_id=u;
 select * into strict r from game.stamina_rule;
 if pill then
   update game.journey set pills=pills-1 where user_id=u and pills>0;
   if not found then raise exception 'no pill'; end if;
   amount:=r.pill_power;
 else
   if a.herbs<1 then raise exception 'no herb'; end if;
   amount:=r.herb_power;
 end if;
 if a.item_recovery+amount>r.item_daily then raise exception 'daily limit'; end if;
 if a.stamina+amount>(game.stamina_now()).cap then raise exception 'stamina full'; end if;
 update game.account set herbs=herbs-case when pill then 0 else 1 end,
   stamina=stamina+amount,item_recovery=item_recovery+amount where user_id=u;
 return game.record(op_id,body,jsonb_build_object('stamina',game.stamina()));
end $$;
create or replace function game.use_herb(op_id uuid,rev bigint)
returns jsonb language sql security definer set search_path='' as 'select game.recover_with_item($1,$2,false)';
create function game.use_pill(op_id uuid,rev bigint)
returns jsonb language sql security definer set search_path='' as 'select game.recover_with_item($1,$2,true)';

create or replace function public.load() returns jsonb language sql stable security invoker
 set search_path='' as $$
 select game.load()||jsonb_build_object('stamina',game.stamina(),'caps',game.caps(),
    'journey',game.journey_view(),'relics',game.my_relics(),'bestiary_ready',game.bestiary_ready())
$$;
create function public.bestiary() returns jsonb
 language sql stable security invoker set search_path='' as 'select game.bestiary()';
create function public.claim_bestiary(op_id uuid,rev bigint,field text)
 returns jsonb language sql security invoker set search_path='' as 'select game.claim_bestiary($1,$2,$3)';
create function public.use_pill(op_id uuid,rev bigint)
 returns jsonb language sql security invoker set search_path='' as 'select game.use_pill($1,$2)';

grant usage,create on schema game to game_rules;
alter function game.bestiary_sample(game.opponent,text,game.reward) owner to game_rules;
alter function game.record_defeat() owner to game_rules;
alter function game.bestiary_progress() owner to game_rules;
alter function game.bestiary_ready() owner to game_rules;
alter function game.bestiary() owner to game_rules;
alter function game.claim_bestiary(uuid,bigint,text) owner to game_rules;
alter function game.recover_with_item(uuid,bigint,boolean) owner to game_rules;
alter function game.use_pill(uuid,bigint) owner to game_rules;
revoke create on schema game from game_rules;
revoke execute on function game.bestiary_sample(game.opponent,text,game.reward),
 game.record_defeat(), game.bestiary_progress(), game.recover_with_item(uuid,bigint,boolean),
 game.bestiary_ready(),game.bestiary(),game.claim_bestiary(uuid,bigint,text),game.use_pill(uuid,bigint),
 public.bestiary(),public.claim_bestiary(uuid,bigint,text),public.use_pill(uuid,bigint)
 from public,anon,authenticated;
grant execute on function game.bestiary_ready(),game.bestiary(),game.claim_bestiary(uuid,bigint,text),
 game.use_pill(uuid,bigint),public.bestiary(),public.claim_bestiary(uuid,bigint,text),public.use_pill(uuid,bigint)
 to authenticated;
