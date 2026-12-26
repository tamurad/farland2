-- Progress is still per profession. An earned rank activates the job's main
-- ability for free; a purchase permanently unlocks one rank for use as a sub.
-- The original ability IDs, purchase prices and replay command letters stay valid.
alter table game.ability
  drop constraint ability_check1, drop constraint ability_stat_check,
  add column level int not null default 1 references game.job_rank,
  add column previous_id int references game.ability,
  add column is_main boolean not null default false,
  add column counter_power int not null default 100 check(counter_power between 100 and 200),
  add check(stat in ('experience','strong_blow','parry','counter','first','dodge','discount','regen','prayer','skill')),
  add check(not is_main or move is null),
  add check((level=1)=(previous_id is null)),
  add check(case when level>1 then id=level*1000+job*10+id%10 and id%10 between 5 and 9
                 when job=0 then id in (5,6,7) else (id/10=job and id%10 between 5 and 9) or id=job*100+5 end);
create unique index ability_main on game.ability(job,level) where is_main;
create unique index ability_next on game.ability(previous_id) where previous_id is not null;
update game.ability set is_main=true where id in (15,25,35,45);
update game.ability set description='専用スキルの消費MPを最大15%軽減。' where id=35;
insert into game.ability(id,name,description,job,cost,stat,bonus,move,level,previous_id,is_main,counter_power) values
  (7,'EXPアップ','戦闘で得るEXPが5%増える。',0,50,'experience',5,null,1,null,true,100),
  (2007,'EXPアップⅡ','戦闘で得るEXPが10%増える。',0,100,'experience',10,null,2,7,true,100),
  (3007,'EXPアップⅢ','戦闘で得るEXPが15%増える。',0,300,'experience',15,null,3,2007,true,100),
  (4007,'EXPアップⅣ','戦闘で得るEXPが20%増える。',0,500,'experience',20,null,4,3007,true,100),
  (5007,'EXPアップⅤ','戦闘で得るEXPが25%増える。',0,1000,'experience',25,null,5,4007,true,100),
  (2015,'反撃（強）','攻撃を受けると25%で反撃。',1,500,'counter',25,null,2,15,true,100),
  (3015,'返しの刃','攻撃を受けると30%で反撃。',1,750,'counter',30,null,3,2015,true,100),
  (4015,'反撃（極）','攻撃を受けると35%で反撃。',1,1000,'counter',35,null,4,3015,true,100),
  (5015,'反撃の極意','攻撃を受けると50%で威力120%の反撃。',1,1500,'counter',50,null,5,4015,true,120),
  (2025,'先制（強）','戦闘開始時、先攻になる確率+25%。',2,500,'first',25,null,2,25,true,100),
  (3025,'疾風の先制','戦闘開始時、先攻になる確率+32%。',2,750,'first',32,null,3,2025,true,100),
  (4025,'神速の先制','戦闘開始時、先攻になる確率+40%。',2,1000,'first',40,null,4,3025,true,100),
  (5025,'絶対先制','戦闘開始時、必ず先攻になる。',2,1500,'first',50,null,5,4025,true,100),
  (2026,'見切り（強）','命中した攻撃をさらに15%で回避。',2,500,'dodge',15,null,2,26,false,100),
  (3026,'残影の見切り','命中した攻撃をさらに18%で回避。',2,750,'dodge',18,null,3,2026,false,100),
  (4026,'見切り（極）','命中した攻撃をさらに20%で回避。',2,1000,'dodge',20,null,4,3026,false,100),
  (5026,'見切りの極意','命中した攻撃をさらに25%で回避。',2,1500,'dodge',25,null,5,4026,false,100),
  (2035,'詠唱集中（強）','専用スキルの消費MPを最大22%軽減。',3,500,'discount',22,null,2,35,true,100),
  (3035,'深い集中','専用スキルの消費MPを最大26%軽減。',3,750,'discount',26,null,3,2035,true,100),
  (4035,'詠唱集中（極）','専用スキルの消費MPを最大30%軽減。',3,1000,'discount',30,null,4,3035,true,100),
  (5035,'詠唱の極意','専用スキルの消費MPを最大40%軽減。',3,1500,'discount',40,null,5,4035,true,100),
  (2045,'自動回復（強）','毎ターン最大HPの0〜4%を回復。',4,500,'regen',4,null,2,45,true,100),
  (3045,'再生の息吹','毎ターン最大HPの0〜5%を回復。',4,750,'regen',5,null,3,2045,true,100),
  (4045,'自動回復（極）','毎ターン最大HPの0〜6%を回復。',4,1000,'regen',6,null,4,3045,true,100),
  (5045,'自動回復の極意','毎ターン最大HPの0〜7%を回復。',4,1500,'regen',7,null,5,4045,true,100),
  (2046,'祈祷（強）','知力・信仰+4%。毎ターンMPが0〜4%回復。',4,500,'prayer',4,null,2,46,false,100),
  (3046,'祝福の祈祷','知力・信仰+5%。毎ターンMPが0〜5%回復。',4,750,'prayer',5,null,3,2046,false,100),
  (4046,'祈祷（極）','知力・信仰+6%。毎ターンMPが0〜6%回復。',4,1000,'prayer',6,null,4,3046,false,100),
  (5046,'祈祷の極意','知力・信仰+7%。毎ターンMPが0〜7%回復。',4,1500,'prayer',7,null,5,4046,false,100),
  (2016,'闘気充填（強）',null,1,200,'skill',1,'M',2,16,false,100),
  (3016,'闘気練成',null,1,300,'skill',1,'M',3,2016,false,100),
  (4016,'闘気充填（極）',null,1,500,'skill',1,'M',4,3016,false,100),
  (5016,'覇気の覚醒',null,1,1000,'skill',1,'M',5,4016,false,100),
  (2017,'リインフォース',null,1,200,'skill',1,'D',2,17,false,100),
  (3017,'堅牢の構え',null,1,300,'skill',1,'D',3,2017,false,100),
  (4017,'アイアンガード',null,1,500,'skill',1,'D',4,3017,false,100),
  (5017,'鋼鉄壁',null,1,1000,'skill',1,'D',5,4017,false,100),
  (2018,'シールドスマッシュ',null,1,200,'skill',1,'B',2,18,false,100),
  (3018,'砕甲打',null,1,300,'skill',1,'B',3,2018,false,100),
  (4018,'シールドクラッシュ',null,1,500,'skill',1,'B',4,3018,false,100),
  (5018,'大盾粉砕',null,1,1000,'skill',1,'B',5,4018,false,100),
  (2019,'強撃',null,1,200,'skill',1,'P',2,19,false,100),
  (3019,'旋風斬り',null,1,300,'skill',1,'P',3,2019,false,100),
  (4019,'ヘビースラッシュ',null,1,500,'skill',1,'P',4,3019,false,100),
  (5019,'流星斬り',null,1,1000,'skill',1,'P',5,4019,false,100),
  (2027,'精密急所',null,2,200,'skill',1,'W',2,27,false,100),
  (3027,'急所貫き',null,2,300,'skill',1,'W',3,2027,false,100),
  (4027,'必殺急所',null,2,500,'skill',1,'W',4,3027,false,100),
  (5027,'死神の眼',null,2,1000,'skill',1,'W',5,4027,false,100),
  (2028,'ラピッドエッジ',null,2,200,'skill',1,'Q',2,28,false,100),
  (3028,'双影斬',null,2,300,'skill',1,'Q',3,2028,false,100),
  (4028,'連撃乱舞',null,2,500,'skill',1,'Q',4,3028,false,100),
  (5028,'神速連撃',null,2,1000,'skill',1,'Q',5,4028,false,100),
  (2029,'強毒の刃',null,2,200,'skill',1,'T',2,29,false,100),
  (3029,'劇毒の刃',null,2,300,'skill',1,'T',3,2029,false,100),
  (4029,'猛毒の刃',null,2,500,'skill',1,'T',4,3029,false,100),
  (5029,'滅びの毒',null,2,1000,'skill',1,'T',5,4029,false,100),
  (2047,'リインフォース',null,4,200,'skill',1,'D',2,47,false,100),
  (3047,'堅牢の構え',null,4,300,'skill',1,'D',3,2047,false,100),
  (4047,'アイアンガード',null,4,500,'skill',1,'D',4,3047,false,100),
  (5047,'鋼鉄壁',null,4,1000,'skill',1,'D',5,4047,false,100),
  (2048,'リカバリー',null,4,200,'skill',1,'H',2,48,false,100),
  (3048,'キュアライト',null,4,300,'skill',1,'H',3,2048,false,100),
  (4048,'ハイヒール',null,4,500,'skill',1,'H',4,3048,false,100),
  (5048,'グレートヒール',null,4,1000,'skill',1,'H',5,4048,false,100),
  (2036,'グレートファイア',null,3,200,'skill',1,'R',2,36,false,100),
  (3036,'フレアバースト',null,3,300,'skill',1,'R',3,2036,false,100),
  (4036,'メガファイア',null,3,500,'skill',1,'R',4,3036,false,100),
  (5036,'極大爆炎',null,3,1000,'skill',1,'R',5,4036,false,100),
  (2037,'フロストストーム',null,3,200,'skill',1,'I',2,37,false,100),
  (3037,'氷嵐',null,3,300,'skill',1,'I',3,2037,false,100),
  (4037,'ブリザードストーム',null,3,500,'skill',1,'I',4,3037,false,100),
  (5037,'大氷河',null,3,1000,'skill',1,'I',5,4037,false,100);

-- The two Guard lines share the same move and effects, but not their purchase.
create table game.skill_rank(
 move text references game.skill, level int references game.job_rank check(level>1),
 name text not null, description text not null,
 mana_percent int not null check(mana_percent between 0 and 100), power int not null check(power>0),
 poison_percent int not null check(poison_percent between 0 and 100),
 primary key(move,level)
);
insert into game.skill_rank values
  ('M',2,'闘気充填（強）','気を練り、最大MPの13%を回復する。',0,13,0),
  ('M',3,'闘気練成','気を練り、最大MPの15%を回復する。',0,15,0),
  ('M',4,'闘気充填（極）','気を練り、最大MPの17%を回復する。',0,17,0),
  ('M',5,'覇気の覚醒','気を練り、最大MPの20%を回復する。',0,20,0),
  ('D',2,'リインフォース','このターンから3ターン、防御が28%上がる。',25,28,0),
  ('D',3,'堅牢の構え','このターンから3ターン、防御が32%上がる。',25,32,0),
  ('D',4,'アイアンガード','このターンから3ターン、防御が35%上がる。',25,35,0),
  ('D',5,'鋼鉄壁','このターンから3ターン、防御が40%上がる。',25,40,0),
  ('B',2,'シールドスマッシュ','物理威力145%。このターンは防御が20%上がる。',29,145,0),
  ('B',3,'砕甲打','物理威力153%。このターンは防御が20%上がる。',29,153,0),
  ('B',4,'シールドクラッシュ','物理威力160%。このターンは防御が20%上がる。',29,160,0),
  ('B',5,'大盾粉砕','物理威力190%。このターンは防御が20%上がる。',29,190,0),
  ('P',2,'強撃','力を込めた一撃。物理威力165%。',39,165,0),
  ('P',3,'旋風斬り','力を込めた一撃。物理威力173%。',39,173,0),
  ('P',4,'ヘビースラッシュ','力を込めた一撃。物理威力180%。',39,180,0),
  ('P',5,'流星斬り','力を込めた一撃。物理威力210%。',39,210,0),
  ('W',2,'精密急所','物理威力110%。3ターン敵の防御を20%下げる。',25,110,0),
  ('W',3,'急所貫き','物理威力130%。3ターン敵の防御を20%下げる。',25,130,0),
  ('W',4,'必殺急所','物理威力150%。3ターン敵の防御を20%下げる。',25,150,0),
  ('W',5,'死神の眼','物理威力180%。3ターン敵の防御を20%下げる。',25,180,0),
  ('Q',2,'ラピッドエッジ','素早い二連撃。合計で物理威力135%。',29,135,0),
  ('Q',3,'双影斬','素早い二連撃。合計で物理威力143%。',29,143,0),
  ('Q',4,'連撃乱舞','素早い二連撃。合計で物理威力150%。',29,150,0),
  ('Q',5,'神速連撃','素早い二連撃。合計で物理威力200%。',29,200,0),
  ('T',2,'強毒の刃','物理威力125%。毒で5ターン、最大HPの5%を削る。',39,125,40),
  ('T',3,'劇毒の刃','物理威力133%。毒で5ターン、最大HPの5%を削る。',39,133,45),
  ('T',4,'猛毒の刃','物理威力140%。毒で5ターン、最大HPの5%を削る。',39,140,50),
  ('T',5,'滅びの毒','物理威力170%。毒で5ターン、最大HPの5%を削る。',39,170,75),
  ('H',2,'リカバリー','信仰の90%分、自分のHPを回復する。',29,90,0),
  ('H',3,'キュアライト','信仰の95%分、自分のHPを回復する。',29,95,0),
  ('H',4,'ハイヒール','信仰の100%分、自分のHPを回復する。',29,100,0),
  ('H',5,'グレートヒール','信仰の120%分、自分のHPを回復する。',29,120,0),
  ('R',2,'グレートファイア','火属性魔法。知力の225%。',29,225,0),
  ('R',3,'フレアバースト','火属性魔法。知力の243%。',31,243,0),
  ('R',4,'メガファイア','火属性魔法。知力の260%。',33,260,0),
  ('R',5,'極大爆炎','火属性魔法。知力の310%。',36,310,0),
  ('I',2,'フロストストーム','水属性魔法。知力の245%。',39,245,0),
  ('I',3,'氷嵐','水属性魔法。知力の268%。',40,268,0),
  ('I',4,'ブリザードストーム','水属性魔法。知力の290%。',42,290,0),
  ('I',5,'大氷河','水属性魔法。知力の340%。',44,340,0);
revoke all on game.skill_rank from public,anon,authenticated;
grant select on game.skill_rank to game_rules;

-- Keep one slot across all professions. Migrate only passives previously active
-- on this character. Preserve the current job's secondary, then Parry.
alter table game.account add column sub_ability int references game.ability;
grant update(sub_ability) on game.account to game_rules;
update game.account a set sub_ability=(
 select b.id from game.training t join game.ability b on b.job=t.job and b.id=any(t.learned)
 where t.user_id=a.user_id and t.job in (a.job,0) and b.move is null and not b.is_main
 order by (t.job=a.job) desc,b.level desc,b.id limit 1
) where exists(select from game.training t where t.user_id=a.user_id and t.learned && array[6,26,46]);

-- A restart also sets job to zero. Never retain a sub on a fresh character or
-- stack a portable copy with the native passive after changing profession.
create function game.clear_redundant_sub() returns trigger language plpgsql set search_path='' as $$
begin
 if new.job=0 or exists(select from game.ability b where b.id=new.sub_ability and b.job=new.job and b.is_main) then
    new.sub_ability:=null;
 end if;
 return new;
end $$;
revoke execute on function game.clear_redundant_sub() from public,anon,authenticated;
create trigger job_sub before update of job on game.account
 for each row when (new.sub_ability is not null) execute function game.clear_redundant_sub();

-- Use the active job on the account and the server's earned total for every command.
create or replace function game.record(op_id uuid,body jsonb,extra jsonb)
returns jsonb language plpgsql set search_path = '' as $$
declare
 u uuid:=game.uid(); response jsonb; profession int; pt int; skills int[]; paid int;
begin
 update game.account set revision=revision+1 where user_id=u
 returning jsonb_build_object('gold',gold,'town',town,'player_name',player_name,'allegiance',allegiance,
           'personal_element',personal_element,'icon_id',icon_id,'revision',revision,'equipped',equipped,'armor',armor,'accessory',accessory,'xp',experience,'level',1+experience/100,'job',job,'sub_ability',coalesce(sub_ability,0),'origin',origin,'hp',hp,'mp',mp)||extra into strict response;
 select a.job,coalesce(t.spent,0),coalesce(t.earned,0),coalesce(t.learned,'{}') into strict profession,paid,pt,skills
 from game.account a left join game.training t using(user_id,job) where a.user_id=u;
 response:=response||game.job_info(profession,pt)||jsonb_build_object('job_earned',pt,
           'job_points',pt-paid,'abilities',skills,
           'jobs_unlocked',exists(select 1 from game.training where user_id=u and job=0 and earned>=100),
           'hunts',coalesce((select jsonb_object_agg(hunt_id,case when cleared then 'cleared' else 'accepted' end)
             from game.hunt_progress where user_id=u),'{}'::jsonb));
 insert into game.receipt values (u,op_id,body,response);
 return response;
end $$;

-- Resume and command receipts show the same title, including before the first win.
create or replace function game.load() returns jsonb
language sql stable security definer set search_path='' as $$
 select game.job_info(a.job,coalesce(current_job.earned,0))||jsonb_build_object(
   'revision',a.revision,
   'registered',a.allegiance is not null,
   'player_name',coalesce(a.player_name,''),'allegiance',coalesce(a.allegiance,0),
   'personal_element',a.personal_element,'icon_id',a.icon_id,'gold',a.gold,'town',a.town,
   'weapon',(select g.id from game.gear g where g.item=a.equipped),
   'armor',coalesce((select g.id from game.gear g where g.item=a.armor),-1),
   'accessory',coalesce((select g.id from game.gear g where g.item=a.accessory),-1),
   'job',a.job,'sub_ability',coalesce(a.sub_ability,0),'xp',a.experience,'hp',a.hp,'mp',a.mp,'origin',to_jsonb(a.origin),
   'owned',coalesce((select jsonb_agg(jsonb_build_object('id',g.id,'paid',o.paid) order by g.id)
       from game.owned o join game.gear g on g.item=o.item where o.user_id=a.user_id),'[]'::jsonb),
   'training',coalesce((select jsonb_agg(jsonb_build_object('job',t.job,'earned',t.earned,'spent',t.spent,'learned',to_jsonb(t.learned)) order by t.job)
       from game.training t where t.user_id=a.user_id),'[]'::jsonb),
   'hunts',coalesce((select jsonb_agg(jsonb_build_object('id',p.hunt_id,'cleared',p.cleared) order by p.hunt_id)
       from game.hunt_progress p where p.user_id=a.user_id),'[]'::jsonb),
   'pending_lessons',coalesce(a.pending_lessons,-1),'guide_version',a.guide_version,
   'market_origin',coalesce(a.market_origin,''),
   'new_equipment',coalesce((select g.id from game.gear g where g.item=a.new_equipment),-1),
   'hunt_budget_reached',a.hunt_budget_reached,
   'run',coalesce((select jsonb_build_object('id',r.id,'area',r.area,'hunt',coalesce(r.hunt_id,''),'seeds',to_jsonb(r.seeds))
       from game.run r where r.user_id=a.user_id and not r.closed),
       jsonb_build_object('id','','area','','hunt','','seeds','[]'::jsonb)),
   'treasuries',(select jsonb_agg(c.treasury order by c.id) from game.country c),
   'items',(select jsonb_agg(jsonb_build_object('id',g.id,'key',g.item) order by g.id) from game.gear g))
 from game.account a left join game.training current_job using(user_id,job)
 where a.user_id=game.uid()
$$;

-- Job level comes from lifetime points. Automatic access to a main effect is
-- not proof of a purchase, even when it is stronger than the requested rank.
create or replace function game.learn(op_id uuid,rev bigint,ability_id int)
returns jsonb language plpgsql security definer set search_path='' as $$
declare
 u uuid:=game.uid(); profession int; known boolean; t game.training; b game.ability;
 body jsonb:=jsonb_build_array('learn',rev,ability_id);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select job into strict profession from game.account where user_id=u;
 -- Former apprentices cannot go back. Only the XP line may be bought
 -- later, using the apprentice's own balance, rank and earlier purchases.
 select * into b from game.ability where id=ability_id and (job=profession or (job=0 and stat='experience'));
 if not found then raise exception 'invalid ability'; end if;
 select * into t from game.training where user_id=u and job=b.job for update;
 if ability_id=any(t.learned) then raise exception 'already learned'; end if;
 if b.job<>0 then
    known:=exists(select 1 from game.training f where f.user_id=u and f.job=0 and 5=any(f.learned))
           or profession*100+5=any(coalesce(t.learned,'{}'));
    if b.stat='strong_blow' and known then raise exception 'already learned'; end if;
    if b.stat<>'strong_blow' and not known then raise exception 'strong blow required'; end if;
 end if;
 if not exists(select from game.job_rank r where r.level=b.level and r.required_points<=coalesce(t.earned,0)) then
    raise exception 'job level required';
 end if;
 if b.previous_id is not null and not b.previous_id=any(coalesce(t.learned,'{}')) then
    raise exception 'previous ability required';
 end if;
 if coalesce(t.earned-t.spent,0)<b.cost then raise exception 'insufficient job points'; end if;
 update game.training set learned=array_append(learned,b.id),spent=spent+b.cost where user_id=u and job=b.job;
 if b.move is null then
    update game.account set sub_ability=b.id where user_id=u and ((not b.is_main and sub_ability is null) or sub_ability=b.previous_id);
 end if;
 return game.record(op_id,body,jsonb_build_object('ability',b.id,'cost',b.cost));
end $$;

create function game.equip_sub(op_id uuid,rev bigint,ability_id int)
returns jsonb language plpgsql security definer set search_path='' as $$
declare
 u uuid:=game.uid(); a game.account;
 body jsonb:=jsonb_build_array('equip_sub',rev,ability_id);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select * into strict a from game.account where user_id=u;
 if ability_id=coalesce(a.sub_ability,0) then raise exception 'sub unchanged'; end if;
 if ability_id is null or (ability_id<>0 and not exists(
    select from game.ability b join game.training t on t.job=b.job and t.user_id=u and b.id=any(t.learned)
    where b.id=ability_id and b.move is null and not (b.is_main and b.job=a.job)
 )) then raise exception 'invalid sub ability'; end if;
 update game.account set sub_ability=nullif(ability_id,0) where user_id=u;
 return game.record(op_id,body,'{}'::jsonb);
end $$;
create function public.equip_sub(op_id uuid,rev bigint,ability_id int)
 returns jsonb language sql security invoker set search_path='' as 'select game.equip_sub($1,$2,$3)';
grant usage,create on schema game to game_rules;
alter function game.equip_sub(uuid,bigint,int) owner to game_rules;
revoke create on schema game from game_rules;
revoke execute on function game.equip_sub(uuid,bigint,int),public.equip_sub(uuid,bigint,int) from public,anon,authenticated;
grant execute on function game.equip_sub(uuid,bigint,int),public.equip_sub(uuid,bigint,int) to authenticated;

-- The added fields are null in old snapshots. Replay treats those as original
-- techniques, 100% counter damage, no XP bonus and no mid-sortie promotions.
alter type game.passives add attribute upgrades jsonb,
    add attribute counter_power int, add attribute exp_percent int,
    add attribute promotions jsonb;

-- Only earned benefits go into a sortie. The server takes the equipped ID from
-- the protected slot. Learning a main alone cannot double the effect.
create function game.bonuses(profession int,skills int[],foundation int[],earned int,sub_id int)
returns game.passives language sql stable set search_path='' as $$
 with owned as (
    select * from game.ability where (job=profession and id=any(skills))
       or (job=0 and profession<>0 and id=5 and id=any(foundation))
 ), techniques as (
    select distinct on (move) move,level from owned where move is not null order by move,level desc
 ), native as (
    select a.*,r.required_points from game.ability a join game.job_rank r using(level)
    where a.job=profession and a.is_main
 ), current_main as (
    select id from native where required_points<=coalesce(earned,0) order by level desc limit 1
 ), effects as (
    select * from game.ability where id=(select id from current_main)
       or (id=sub_id and move is null and not (job=profession and is_main))
 )
 select coalesce((select sum(cost)::int from owned where job=profession),0),
        exists(select from techniques where move='N'),
        coalesce(max(bonus) filter(where stat='parry'),0),
        coalesce(max(bonus) filter(where stat='counter'),0),
        coalesce(max(bonus) filter(where stat='first'),0),
        coalesce(max(bonus) filter(where stat='dodge'),0),
        coalesce(max(bonus) filter(where stat='discount'),0),
        coalesce(max(bonus) filter(where stat='regen'),0),
        coalesce(max(bonus) filter(where stat='prayer'),0),
        coalesce((select string_agg(move,'' order by move) from techniques),''),
        (select jsonb_object_agg(move,jsonb_build_object('power',s.power,'mana',s.mana_percent,'poison',s.poison_percent))
           from techniques join game.skill_rank s using(move,level)),
        coalesce(max(counter_power) filter(where stat='counter'),100),
        coalesce(max(bonus) filter(where stat='experience'),0),
        -- Capture thresholds relative to the starting total and the corresponding
        -- main effects. A ten-battle settlement can cross several levels at once.
        (select jsonb_agg(jsonb_build_object('points',required_points-coalesce(earned,0),'effect',
            case stat when 'counter' then jsonb_build_object('counter_rate',bonus,'counter_power',counter_power)
                      when 'first' then jsonb_build_object('first_rate',bonus)
                      when 'experience' then jsonb_build_object('exp_percent',bonus)
                      else jsonb_build_object(stat,bonus) end) order by level)
           from native where required_points>coalesce(earned,0))
 from effects
$$;
revoke execute on function game.bonuses(int,int[],int[],int,int) from public,anon,authenticated;
grant execute on function game.bonuses(int,int[],int[],int,int) to game_rules;

-- Simulations without a training record start at rank one, with no sub equipped.
create or replace function game.bonuses(profession int,skills int[],foundation int[] default '{}')
returns game.passives language sql stable set search_path='' as $$
 select game.bonuses(profession,skills,foundation,0,null)
$$;

create function game.battle_exp(amount int,bonus int) returns int
language sql immutable set search_path='' as $$
 select ((amount::bigint*(100+coalesce(bonus,0))+50)/100)::int
$$;
revoke execute on function game.battle_exp(int,int) from public,anon,authenticated;
grant execute on function game.battle_exp(int,int) to game_rules;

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
            game.bonuses(a.job,b.learned,(select f.learned from game.training f where f.user_id=a.user_id and f.job=0),b.earned,a.sub_ability) passive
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

create or replace function game.replay(moves text,job int,xp int,
    weapon game.gear,armor game.gear,charm game.gear,
    foe game.opponent,seed int,start_hp int default null,start_mp int default null,
    boost game.passives default row(0,false,0,0,0,0,0,0,0,'',null,100,0,null)::game.passives,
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
 technique jsonb; guard_power int:=20; guard int:=0; defense_break int:=0; poison int:=0; armor_hit int;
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
        technique:=boost.upgrades->c;
        hero_magic:=c in ('R','I');
        rate:=coalesce((technique->>'mana')::int,case when c in ('S','M') then 0 when c in ('N','D','W') then 25
                   when c in ('P','T','I') then 39 else 29 end);
        -- Concentration works on dedicated skills in either slot. Exclude
        -- Strong Blow. A full bar supports at most 3 heavy or 4 light casts.
        price:=case when rate=0 then 0 else greatest(base.mp/(case when c in ('P','T','I') then 4 else 5 end)+1,base.mp*rate*
          (case when c='N' then 100 else 100-boost.discount end)/10000) end;
        if (c<>'S' and charge<3) or mp<price or (c='M' and mp=base.mp) or (c='H' and hp=base.hp)
            then return 'illegal'; end if;
        armor_hit:=case when defense_break>0 then foe.defense-foe.defense*20/100 else foe.defense end;
        mp:=mp-price;
        if c='D' then
            guard:=3; guard_power:=coalesce((technique->>'power')::int,20);
        elsif c='M' then
            mp:=least(base.mp,mp+greatest(1,base.mp*coalesce((technique->>'power')::int,10)/100));
        elsif c='H' then
            hp:=least(base.hp,hp+greatest(1,faith*coalesce((technique->>'power')::int,80)/100));
        else
            -- Quick Attack (Q) splits the rolled damage. Double Blow (N) repeats it.
            power:=coalesce((technique->>'power')::int,case c when 'P' then 150 when 'Q' then 120 when 'W' then 70 when 'T' then 110
                          when 'R' then 190 when 'I' then 200 else 130 end);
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
            if c='B' and guard=0 then guard:=1; guard_power:=20; end if;
            if enemy>0 and c in ('N','W','T') and damage>0 then
                rolls:=game.next_roll(rolls);
                rate:=case when c='W' then greatest(0,least(90,100+mystery-foe.mystery))
                         when c='T' then greatest(0,least(90,coalesce((technique->>'poison')::int,30)+mystery-foe.mystery))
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
        armor_hit:=case when guard>0 then defense*(100+guard_power)/100 else defense end;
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
                damage:=damage*coalesce(boost.counter_power,100)/100;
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

create or replace function game.depart(op_id uuid,rev bigint,destination text default 'grassland',quest text default null)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid(); slot uuid; settings_ jsonb; mult int; batch int[]; gate text; target game.opponent;
 owner_ game.account; j game.journey; s game.trail; reserve_ int;
 plan jsonb; plans_ jsonb; cache jsonb; cards jsonb:='[]'; seed_ int;
 foes game.opponent[]; bounty game.hunt; item_price int; points int; held int;
 body jsonb:=case when quest is null then jsonb_build_array('depart',rev,destination)
                  else jsonb_build_array('depart',rev,destination,quest) end;
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select d.required_hunt,d.job_points into gate,points from game.destination d where d.area=destination and d.selectable;
 if not found then raise exception 'unknown destination'; end if;
 -- Only an active quest for this exact field may start its own gate battle.
 if gate is not null and gate is distinct from quest and not exists(
    select 1 from game.hunt_progress where user_id=u and hunt_id=gate and cleared
 ) then raise exception 'field locked'; end if;
 -- Each battle costs one stamina. Reserve up to ten now; settle returns the unused part.
 perform game.refresh_stamina();
 select stamina into strict held from game.account where user_id=u;
 if held<1 then raise exception 'no stamina'; end if;
 select to_jsonb(g)-'id',g.battle_multiplier into strict settings_,mult from game.game_settings g;
 batch:=game.issue_seeds();
 batch:=batch[1:least(cardinality(batch),held)];
 reserve_:=cardinality(batch);
 if quest is null then
   select * into strict owner_ from game.account where user_id=u;
   j:=game.open_journey(); s:=j.path;
   if j.pending->'path'=to_jsonb(s) and j.area=destination and (j.pending->>'job')::int=owner_.job
      and coalesce(j.pending->'settings','{"battle_multiplier":1,"special_encounter_multiplier":1,"chain_multiplier":1}')=settings_ then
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
   points:=points*mult;
 else
   select q.* into bounty from game.hunt q join game.hunt_progress p on q.id=p.hunt_id
    where q.id=quest and q.area=destination and p.user_id=u and not p.cleared;
   if not found then raise exception 'hunt not active'; end if;
   select * into strict target from game.opponent where species=bounty.target;
   target.gold:=bounty.gold; -- fixed payout advertised by the tavern
   target.xp:=target.xp*mult;
   points:=mult; -- A single contract fight is independent of the field's regular encounters.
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
 if settings_ is distinct from (select to_jsonb(g)-'id' from game.game_settings g) then
   raise exception 'settings changed during departure';
 end if;
 update game.account set stamina=stamina-reserve_ where user_id=u;
 -- Store prices, gear and opponent stats before returning any seeds.
 insert into game.run(user_id,revision,ruleset,area,job_points,hunt_id,reward_item,reward_price,job,start_xp,start_hp,start_mp,boost,origin,weapon,armor,accessory,opponents,seeds,stamina,plans,terrain,double_blow_percent,settings)
   select u,rev+1,17,destination,points,quest,bounty.reward_item,item_price,a.job,a.experience,a.hp,a.mp,game.bonuses(a.job,t.learned,
            (select f.learned from game.training f where f.user_id=u and f.job=0),t.earned,a.sub_ability),a.origin,
          game.battle_gear('weapon',w,a.personal_element),game.battle_gear('armor',d,a.personal_element),
          game.battle_gear('accessory',c,a.personal_element),foes,batch,reserve_,plans_,
          game.terrain(a.personal_element,(select element from game.town where id=a.town)),
          (select branch_percent from game.skill where move='N'),settings_
   from game.account a
   left join game.training t using(user_id,job)
   join game.gear w on a.equipped=w.item and w.slot='weapon'
   left join game.gear d on a.armor=d.item and d.slot='armor'
   left join game.gear c on a.accessory=c.item and c.slot='accessory'
   where a.user_id=u returning id,seeds into strict slot,batch;
 return game.record(op_id,body,jsonb_build_object('run_id',slot,'area',destination,'hunt',quest,'job_points_per_win',points,'seeds',batch,'reserved',reserve_,'battles',cards));
end $$;

create or replace function game.settle(op_id uuid,rev bigint,slot uuid,acts text[])
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid(); runrow game.run; outcome text; wins int:=0; total bigint:=0; value int; xp int; gain int;
 points_left int; points int; total_points int:=0;
 enemy game.opponent; verdict text[]; remaining_hp int; remaining_mp int;
 card jsonb; plan jsonb; trail_ game.trail; prize jsonb; stone int; gems int;
 all_gems int:=0; all_stones int:=0; drops jsonb:='[]'; r game.explore_rule;
 promotion jsonb; caps game.stats; body jsonb; result jsonb;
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
 select * into runrow from game.run where user_id=u and id=slot and revision=rev and not closed and ruleset in (15,16,17) for update;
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
    -- Only points from earlier victories affect this fight's main ability.
    if i>1 and (runrow.boost).promotions is not null then
       select v->'effect' into promotion from jsonb_array_elements((runrow.boost).promotions) v
        where (v->>'points')::int<=total_points order by (v->>'points')::int desc limit 1;
       if found then runrow.boost:=jsonb_populate_record(runrow.boost,promotion); end if;
    end if;
    enemy:=runrow.opponents[i];
    verdict:=string_to_array(game.replay(acts[i],runrow.job,xp,runrow.weapon,runrow.armor,
      runrow.accessory,enemy,runrow.seeds[i],remaining_hp,remaining_mp,runrow.boost,
      game.fit_origin(runrow.job,xp,runrow.origin,caps),false,runrow.terrain,runrow.double_blow_percent),':');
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
    gain:=case when outcome='win' then least(9900-xp,game.battle_exp(enemy.xp,(runrow.boost).exp_percent)) else 0 end;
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

notify pgrst,'reload schema';
