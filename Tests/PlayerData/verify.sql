\set ON_ERROR_STOP on
-- Only run with psql against an isolated local test database, never the Supabase stack.
-- This transaction creates fake identities and disposable roles, then rolls back.
begin;
set local plpgsql.check_asserts = on;
-- Stand-ins for the roles Supabase provides. Tests sign in by setting
-- request.jwt.claim.sub, which game.uid() reads like PostgREST's JWT settings.
create role authenticated nologin;
create role anon nologin;
-- Only the linked-session fields used for market eligibility. No live auth records.
create schema auth;
create table auth.users(id uuid primary key,email_confirmed_at timestamptz,is_anonymous boolean);
create table auth.sessions(id uuid primary key,user_id uuid,ip inet,not_after timestamptz);

-- The production schema itself, migration by migration.
\ir ../../supabase/migrations/20261225000000_initial_schema.sql
\ir ../../supabase/migrations/20261225010000_master_tables.sql
\ir ../../supabase/migrations/20261225020000_cloud_load.sql
\ir ../../supabase/migrations/20261225030000_sell_unequipped.sql
\ir ../../supabase/migrations/20261225040000_mimic_odds.sql
\ir ../../supabase/migrations/20261225050000_stamina.sql
\ir ../../supabase/migrations/20261225060000_drill.sql
-- EXPLORATION
\ir ../../supabase/migrations/20261225070000_exploration_masters.sql
\ir ../../supabase/migrations/20261225080000_journey.sql
\ir ../../supabase/migrations/20261225090000_exploration_rolls.sql
\ir ../../supabase/migrations/20261225100000_relics.sql
\ir ../../supabase/migrations/20261225110000_exploration_combat.sql
\ir ../../supabase/migrations/20261225120000_exploration_runs.sql
\ir ../../supabase/migrations/20261225130000_market.sql
\ir ../../supabase/migrations/20261225140000_battle_rules.sql
\ir ../../supabase/migrations/20261225150000_job_ranks.sql
\ir ../../supabase/migrations/20261225160000_thief_titles.sql
\ir ../../supabase/migrations/20261225170000_double_blow.sql
-- Exercise established fixtures at their original odds with no extra sites,
-- gilded enemies, or witch offers. The exploration suite controls its own rolls.
savepoint classic;
create or replace function game.luck() returns float8 language sql volatile set search_path='' as $$select .85::float8$$;
-- They also predate the coin flip for the opening and the town's element. -v rules=1 covers both.
create or replace function game.hero_opens(seed int,bonus int) returns boolean language sql immutable set search_path='' as $$select true$$;
create or replace function game.terrain(personal int,land int) returns int language sql immutable set search_path='' as $$select 100$$;
\ir checks.sql
\ir double-blow.sql
\ir mine.sql
\ir world.sql
\ir career.sql
\ir job-ranks.sql
\ir cloud.sql
\ir stamina.sql
\ir drill.sql
rollback to classic;
-- Classic fixtures cover the former single duel. Test an upgrade in flight,
-- then use the current destinations for all exploration and parity checks.
\ir retirement.sql
\ir ../../supabase/migrations/20261225180000_encounter_destinations.sql
\ir bestiary-upgrade.sql
\ir ../../supabase/migrations/20261226000000_monster_bestiary.sql
\ir ../../supabase/migrations/20261226010000_game_settings.sql
\ir ../../supabase/migrations/20261226020000_dawn_temple.sql
create temp table old_loadout as select game.bonuses(0,array[5,6]) boost;
\ir ../../supabase/migrations/20261226030000_job_mastery.sql
\ir ../../supabase/migrations/20261226040000_job_change_bonus.sql
\ir ../../supabase/migrations/20261226050000_apprentice_return.sql
\ir ../../supabase/migrations/20261226060000_level_only_job_change.sql
\ir ../../supabase/migrations/20261226070000_exploration_encounters.sql
\ir ../../supabase/migrations/20261226080000_super_boost.sql
\ir ../../supabase/migrations/20261226100000_forest_hill.sql
\ir ../../supabase/migrations/20261226121700_super_boost_rate.sql
\ir ../../supabase/migrations/20261226154500_encounter_preview.sql
\ir job-mastery.sql
\ir job-change-bonus.sql
\ir job-change-level.sql
\ir apprentice-return.sql
\ir encounters.sql
\ir bestiary.sql
\ir game-settings.sql
\ir super-boost.sql
\ir encounter-preview.sql
\ir sanctuary.sql
\if :{?fixtures}
\ir encounter-fixtures.sql
\endif

-- Match BattleCheck.ReplayProfile for all fields and duel samples.
create temp table replay_jobs as
 select j profession,lv*100 experience,case when j=0 then game.bonuses(0,array[5,6],'{}',110,6) else game.bonuses(j,'{}') end boost,
      game.fit_origin(j,lv*100,game.initial_stats(),game.first_caps()) adjusted
 from generate_series(0,4) j cross join generate_series(0,99) lv;
alter table replay_jobs add primary key(profession,experience);
analyze replay_jobs;

-- Catalog sizes change as equipment is added. A weapon is required, the other two slots may be empty.
create temp view loadout_count as
 select (count(*) filter (where slot='weapon')) *
        (1 + count(*) filter (where slot='armor')) *
        (1 + count(*) filter (where slot='accessory')) as n
 from game.gear;

\if :{?masters}
-- MasterExport.Run writes the game's catalogs. Each must equal the database row for row.
create temp table m_country(id int,name text,title text);
create temp table m_town(id text,title text,subtitle text,background text,features text,residents text,specialty text,products text,element int);
create temp table m_facility(town text,id text,position int,caption text,service text,destination text);
create temp table m_gear(id int,name text,flavor text);
create temp table m_opponent(species int,name text,skill text,level int,job_points int);
create temp table m_skill(move text,name text,description text,kind text,element int,mana_percent int,power int,branch_name text,branch_percent int);
create temp table m_job(id int,name text,specialty text,bonus_hp int,bonus_mp int,bonus_attack int,bonus_defense int,
  bonus_speed int,bonus_intelligence int,bonus_faith int,bonus_mystery int);
create temp table m_job_change_bonus (like game.job_change_bonus);
create temp table m_job_rank(job int,level int,required_points int,name text);
create temp view db_job_rank as
 select j.id job,r.level,r.required_points,coalesce(t.name,j.name) name
 from game.job j cross join game.job_rank r left join game.job_title t on t.job=j.id and t.level=r.level;
create temp table m_job_skill(job int,move text,position int);
create temp table m_ability(id int,name text,description text,job int,cost int,stat text,bonus int,move text,
    level int,previous_id int,is_main boolean,counter_power int);
create temp view db_ability as select id,name,description,job,cost,stat,bonus,move,level,previous_id,is_main,counter_power from game.ability;
create temp table m_skill_rank (like game.skill_rank);
create temp table m_hunt(id text,title text,brief text,completed text,starter_level int,area text,target int,gold int,prerequisite text);
create temp view db_hunt as select id,title,brief,completed,starter_level,area,target,gold,prerequisite from game.hunt;
create temp table m_field_pool(area text,title text,required_hunt text,job_points int,roster int[]);
create temp view db_field_pool as
 select d.area,s.title,d.required_hunt,d.job_points,f.roster from game.destination d
 left join game.bestiary_section s using(area) left join game.field_pool f using(area) where d.selectable;
create temp table m_special_rate(area text,species int,tickets int,position int);
create temp table m_job_drill(job int,hp int,mp int,attack int,defense int,speed int,intelligence int,faith int,mystery int);
create temp table m_drill_cost(caps game.stats,cost int);
\copy m_job_drill from 'Logs/masters/job_drill.tsv'
\copy m_drill_cost from 'Logs/masters/drill_cost.tsv'
\copy m_special_rate from 'Logs/masters/special_rate.tsv'
\copy m_country from 'Logs/masters/country.tsv'
\copy m_town from 'Logs/masters/town.tsv'
\copy m_facility from 'Logs/masters/facility.tsv'
\copy m_gear from 'Logs/masters/gear.tsv'
\copy m_opponent from 'Logs/masters/opponent.tsv'
\copy m_skill from 'Logs/masters/skill.tsv'
\copy m_job from 'Logs/masters/job.tsv'
\copy m_job_change_bonus from 'Logs/masters/job_change_bonus.tsv'
\copy m_job_rank from 'Logs/masters/job_rank.tsv'
\copy m_job_skill from 'Logs/masters/job_skill.tsv'
\copy m_skill_rank from 'Logs/masters/skill_rank.tsv'
\copy m_ability from 'Logs/masters/ability.tsv'
\copy m_hunt from 'Logs/masters/hunt.tsv'
\copy m_field_pool from 'Logs/masters/field_pool.tsv'
create temp table master_diff as
 select 'country' tbl,count(*) n from ((select id,name,title from game.country except select * from m_country)
   union all (select * from m_country except select id,name,title from game.country)) d
 union all select 'town',count(*) from ((select id,title,subtitle,background,features,residents,specialty,products,element from game.town except select * from m_town)
   union all (select * from m_town except select id,title,subtitle,background,features,residents,specialty,products,element from game.town)) d
 union all select 'facility',count(*) from ((select town,id,position,caption,service,destination from game.facility except select * from m_facility)
   union all (select * from m_facility except select town,id,position,caption,service,destination from game.facility)) d
 union all select 'gear',count(*) from ((select id,name,flavor from game.gear except select * from m_gear)
   union all (select * from m_gear except select id,name,flavor from game.gear)) d
 union all select 'opponent',count(*) from ((select species,name,skill,level,job_points from game.opponent where species in (select species from m_opponent) except select * from m_opponent)
   union all (select * from m_opponent except select species,name,skill,level,job_points from game.opponent)) d
 union all select 'skill',count(*) from ((select move,name,description,kind,element,mana_percent,power,branch_name,branch_percent from game.skill except select * from m_skill)
   union all (select * from m_skill except select move,name,description,kind,element,mana_percent,power,branch_name,branch_percent from game.skill)) d
 union all select 'job',count(*) from ((select * from game.job except select * from m_job) union all (select * from m_job except select * from game.job)) d
 union all select 'job_change_bonus',count(*) from ((select * from game.job_change_bonus except select * from m_job_change_bonus)
   union all (select * from m_job_change_bonus except select * from game.job_change_bonus)) d
 union all select 'job_rank',count(*) from ((select * from db_job_rank except select * from m_job_rank)
   union all (select * from m_job_rank except select * from db_job_rank)) d
 union all select 'job_skill',count(*) from ((select * from game.job_skill except select * from m_job_skill) union all (select * from m_job_skill except select * from game.job_skill)) d
 union all select 'skill_rank',count(*) from ((select * from game.skill_rank except select * from m_skill_rank)
   union all (select * from m_skill_rank except select * from game.skill_rank)) d
 union all select 'ability',count(*) from ((select * from db_ability except select * from m_ability)
   union all (select * from m_ability except select * from db_ability)) d
 union all select 'hunt',count(*) from ((select * from db_hunt except select * from m_hunt)
   union all (select * from m_hunt except select * from db_hunt)) d
 union all select 'field_pool',count(*) from ((select * from db_field_pool except select * from m_field_pool)
   union all (select * from m_field_pool except select * from db_field_pool)) d
 union all select 'special_rate',count(*) from ((select * from game.special_rate except select * from m_special_rate)
   union all (select * from m_special_rate except select * from game.special_rate)) d
 union all select 'job_drill',count(*) from ((select * from game.job_drill except select * from m_job_drill)
   union all (select * from m_job_drill except select * from game.job_drill)) d
 union all select 'drill_cost',count(*) from m_drill_cost where cost<>game.drill_cost(caps);
select * from master_diff where n>0;
do $$begin
 assert (select sum(n)=0 and count(*)=17 from master_diff);
 raise notice 'OK: masters match the game catalogs';
end $$;
\endif

\if :{?mastery}
-- All five versions of every technique with an equipped passive and the true opening.
create temp table mastery_cases(job int,earned int,learned int[],sub_id int,weapon int,kind int,seed int,seq text,expected text);
\copy mastery_cases from 'Logs/mastery.tsv'
create temp table active_bonuses as
 select p.*,game.bonuses(job,learned,array[5],earned,sub_id) as boost
 from (select distinct job,earned,learned,sub_id from mastery_cases) p;
analyze active_bonuses;
create temp table mastery_verdicts as
 select t.*,game.replay(t.seq,t.job,0,w,null,null,e,t.seed,320,150,b.boost,
      row(440,200,52,32,20,70,55,13)::game.stats,true) actual
 from mastery_cases t join active_bonuses b using(job,earned,learned,sub_id)
 join game.gear w on w.id=t.weapon join game.opponent e on e.species=t.kind;
select job,count(*) cases,count(*) filter(where actual is distinct from expected) mismatches
 from mastery_verdicts group by job order by job;
select * from mastery_verdicts where actual is distinct from expected limit 4;
do $$begin
 assert (select count(*)=4620 and count(distinct job)=4 and count(distinct sub_id)=36
   and count(distinct cardinality(learned))=5 and bool_and(actual is not distinct from expected) from mastery_verdicts);
 raise notice 'OK: all five skill ranks and equipped sub effects match Unity';
end $$;
\endif

\if :{?career}
-- TechniqueCheck records post-transfer MP, status durations, charge and legality.
create temp table career_cases(job int, xp int, starting int[], learned int[], weapon int, kind int,
    seed int, hp int, mp int, seq text, expected text);
\copy career_cases from 'Logs/career.tsv'
create temp table career_bonuses as
 select job, learned, game.bonuses(job,learned,'{}',case when cardinality(learned)>0 then 100000 else 500 end,null) as boost from (select distinct job,learned from career_cases) a;
analyze career_bonuses;
create temp table career_starts as
 select job,xp,starting,game.fit_origin(job,xp,
       row(starting[1],starting[2],starting[3],starting[4],starting[5],starting[6],starting[7],starting[8])::game.stats,
       game.first_caps()) as adjusted from (select distinct job,xp,starting from career_cases) a;
analyze career_starts;
create temp table career_verdicts as
 select t.*,game.replay(t.seq,t.job,t.xp,w,null,null,e,t.seed,t.hp,t.mp,b.boost,
           s.adjusted,true) actual
 from career_cases t join career_bonuses b using(job,learned) join career_starts s using(job,xp,starting)
 join game.gear w on w.id=t.weapon join game.opponent e on e.species=t.kind;
select job,count(*) cases,count(*) filter(where actual is distinct from expected) mismatches
 from career_verdicts group by job order by job;
select * from career_verdicts where actual is distinct from expected limit 4;
do $$begin
 assert (select count(*)=157440 and count(distinct job)=4 and count(distinct xp)=4 and count(distinct weapon)=5
   and count(distinct seq)=82 and bool_and(actual is not distinct from expected) from career_verdicts);
end $$;
\endif

\if :{?world}
-- -checkWorld exports every actual map button state, including the eight unavailable self-links.
create temp table world_cases(town text, owner_id int, nation text, destination text, adjacent boolean,
 primary key(town,destination));
\copy world_cases from 'Logs/world-cases.tsv'
create temp table world_comparison as
 with actual as (
   select t.id town,t.owner owner_id,c.name nation,d.id destination,r.a is not null adjacent
   from game.town t join game.country c on c.id=t.owner cross join game.town d
   left join game.road r on r.a=least(t.id,d.id) and r.b=greatest(t.id,d.id)
 )
 select count(*) cases,count(*) filter (where a is distinct from m) mismatches
 from actual a full join world_cases m using(town,destination);
table world_comparison;
create temp table element_cases(gear_id int, personal int, power int, primary key(gear_id,personal));
\copy element_cases from 'Logs/element-cases.tsv'
create temp table element_comparison as
 with actual as (
   select g.id gear_id,e personal,(game.effective_gear(g,e)).power
     from game.gear g cross join generate_series(0,5) e
 )
 select count(*) cases,count(*) filter (where a is distinct from m) mismatches
 from actual a full join element_cases m using(gear_id,personal);
table element_comparison;
do $$begin
 assert (select cases=(select count(*) from game.town t cross join game.town d) and mismatches=0 from world_comparison);
 assert (select cases=(select 6*count(*) from game.gear) and mismatches=0 from element_comparison);
end$$;
\endif

\if :{?markets}
create temp table market_cases(town text, development int, gear_id int, slot text, kind text,
 power int, weight int, element int, price int, primary key(town,gear_id));
\copy market_cases from 'Logs/market-cases.tsv'
create temp table market_comparison as
 with actual as (
   select t.id town, t.development, g.id gear_id, g.slot, coalesce(g.weapon_kind,g.bonus,'none') kind,
          g.power, g.weight, g.element, coalesce(c.cost,-1) price
     from game.town t cross join game.gear g
     left join game.catalog c on c.shop='storefront' and c.item=g.item and (c.town is null or c.town=t.id)
 )
 select count(*) cases, count(*) filter (where a is distinct from m) mismatches
 from actual a full join market_cases m on a.town=m.town and a.gear_id=m.gear_id;
table market_comparison;
do $$begin
 assert (select cases=(select count(*) from game.town cross join game.gear) and mismatches=0 from market_comparison);
end$$;
\endif
\if :{?inns}
create temp table inn_cases(missing int, development int, expected int);
\copy inn_cases from 'Logs/inn-cases.tsv'
create temp table inn_comparison as
 select count(*) as cases,
        count(*) filter(where expected is distinct from game.inn_cost(missing/2,missing-missing/2,development)) as mismatches
 from inn_cases;
table inn_comparison;
do $$begin
 assert (select cases=1229000 and mismatches=0 from inn_comparison);
end$$;
\endif
-- The small deterministic export has its own files. Require every piece of
-- market gear, job, element and field species even in the shorter run.
\if :{?sample}
\set duels 1
\set fields 1
create temp view sample_size as
 select greatest(count(*) filter(where slot='weapon'),1+count(*) filter(where slot='armor'),
                 1+count(*) filter(where slot='accessory')) n from game.gear;
\endif
\if :{?duels}
create temp table cases(job int, xp int, weapon int, armor int, accessory int, foe int,
    rival_speed int, rival_mystery int, seed int, seq text, expected text);
\if :{?sample}
\copy cases from 'Logs/duel-sample.tsv'
\else
\copy cases from 'Logs/duel-cases.tsv'
\endif
-- There are only 54 distinct rival profiles in the large export.
create temp table rivals as
 select r.*, jsonb_populate_record(e,jsonb_build_object('element',r.foe,'speed',r.rival_speed,'mystery',r.rival_mystery)) as rival
 from (select distinct foe,rival_speed,rival_mystery from cases) r
 cross join game.opponent e where e.species=0;
alter table rivals add primary key(foe,rival_speed,rival_mystery);
analyze rivals;
create temp table comparison as
  select job,cases.xp,weapon,armor,accessory,foe,rival_speed,rival_mystery,count(*) as cases,
         count(*) filter(where expected is distinct from game.replay(seq,job,cases.xp,w,d,c,
             r.rival,seed,null,null,j.boost,j.adjusted)) as mismatches
    from cases
    join replay_jobs j on j.profession=cases.job and j.experience=cases.xp
    join rivals r using(foe,rival_speed,rival_mystery)
    join game.gear w on weapon=w.id
    left join game.gear d on armor=d.id
    left join game.gear c on accessory=c.id
    group by job,cases.xp,weapon,armor,accessory,foe,rival_speed,rival_mystery;
select sum(cases) cases,count(distinct job) jobs,count(distinct xp) levels,
       count(distinct (weapon,armor,accessory)) loadouts, count(distinct foe) elements,
       count(distinct rival_speed) speeds, count(distinct rival_mystery) mysteries,
       sum(mismatches) mismatches from comparison;
\if :{?sample}
do $$begin
 assert (select sum(cases)=3000+30*(select n from sample_size) and sum(mismatches)=0 and count(distinct job)=5
     and count(distinct foe)=6 and count(distinct rival_speed)>=3 and count(distinct rival_mystery)>=3 from comparison);
 assert not exists(select id from game.gear except (select weapon from comparison union select armor from comparison union select accessory from comparison));
end $$;
\else
do $$begin
  assert (select sum(cases)=738075+1620000+50*((select n from loadout_count)-120) and sum(mismatches)=0 and count(distinct rival_speed)=3
       and count(distinct rival_mystery)=3
       and count(distinct (weapon,armor,accessory))=(select n from loadout_count) and count(distinct foe)=6 from comparison);
end$$;
\endif
\endif
\if :{?fields}
create temp table field_cases(job int, xp int, weapon int, armor int, accessory int, seed int,
      kind int, gold int, reward_xp int, seq text, expected text);
\if :{?sample}
\copy field_cases from 'Logs/field-sample.tsv'
\else
\copy field_cases from 'Logs/field-cases.tsv'
\endif
create temp table field_draws as
 select seed,game.encounter('grassland',seed) as foe from (select distinct seed from field_cases) s;
alter table field_draws add primary key(seed);
analyze field_draws;
create temp table field_comparison as
 select f.job,weapon,armor,accessory,kind,count(*) as cases,
        count(*) filter(where kind<>(e.foe).species or f.gold<>(e.foe).gold or reward_xp<>(e.foe).xp
          or expected is distinct from game.replay(seq,f.job,f.xp,w,d,c,e.foe,f.seed,null,null,j.boost,j.adjusted)) as mismatches
   from field_cases f
   join replay_jobs j on j.profession=f.job and j.experience=f.xp
   join game.gear w on weapon=w.id
   left join game.gear d on armor=d.id
   left join game.gear c on accessory=c.id
   join field_draws e on e.seed=f.seed
   group by f.job,weapon,armor,accessory,kind;
select sum(cases) cases,count(distinct job) jobs, count(distinct kind) species,
       count(distinct (weapon,armor,accessory)) loadouts,sum(mismatches) mismatches from field_comparison;
\if :{?sample}
do $$begin
 assert (select sum(cases)=600*(select n from sample_size) and sum(mismatches)=0 and count(distinct kind)=12
      and count(distinct job)=5 from field_comparison);
 assert not exists(select id from game.gear except (select weapon from field_comparison union select armor from field_comparison union select accessory from field_comparison));
end $$;
\else
do $$begin
  assert (select sum(cases)=12*50*(120*5+(select n from loadout_count)-120) and sum(mismatches)=0 and count(distinct job)=5
      and count(distinct kind)=12 and count(distinct (weapon,armor,accessory))=(select n from loadout_count) from field_comparison);
end$$;
\endif
\endif
\if :{?mine}
\set current_field mine
create temp table area_cases(job int, xp int, weapon int, armor int, accessory int, seed int,
      kind int, gold int, reward_xp int, job_pt int, seq text, expected text);
\copy area_cases from 'Logs/mine-cases.tsv'
\ir compare-field.sql
\endif
\if :{?sanctuary}
\set current_field sanctuary
create temp table area_cases(job int, xp int, weapon int, armor int, accessory int, seed int,
      kind int, gold int, reward_xp int, job_pt int, seq text, expected text);
\copy area_cases from 'Logs/sanctuary-cases.tsv'
\ir compare-field.sql
\endif
\if :{?training}
create temp table training_cases(job int,mask int,spent int,xp int,weapon int,seed int,seq text,expected text);
\copy training_cases from 'Logs/training-cases.tsv'
create temp table passives as
 select job,mask,game.bonuses(job,array(
     select job*10+k from generate_series(1,6) k where (mask & (1<<(k-1)))<>0
 ),'{}',case when job=0 then 110 else 600 end,null) as boost from generate_series(0,4) job,generate_series(0,48) mask
 where mask in (0,16,32,48);
create temp table training_draws as
 select seed,game.encounter('grassland',seed) as opponent from (select distinct seed from training_cases) s;
alter table training_draws add primary key(seed);
analyze training_draws;
create temp table training_comparison as
 select t.job,t.mask,count(*) cases,count(*) filter(where t.spent<>(p.boost).cost
      or t.expected is distinct from game.replay(t.seq,t.job,t.xp,w,null,null,
        e.opponent,t.seed,null,null,p.boost,j.adjusted)) mismatches
 from training_cases t join training_draws e using(seed) join passives p using(job,mask) join replay_jobs j on j.profession=t.job and j.experience=t.xp join game.gear w on w.id=t.weapon
 group by t.job,t.mask;
select sum(cases) cases,count(*) combinations,sum(mismatches) mismatches from training_comparison;
do $$begin
 assert (select sum(cases)=7200 and count(*)=20 and min(cases)=360 and sum(mismatches)=0 from training_comparison);
end$$;
\endif
\if :{?rules}
-- BattleRulesCheck: the opening, actions per turn, home ground, speed floor and defense fractions.
create temp table terrain_cases(personal int,land int,expected int);
\copy terrain_cases from 'Logs/terrain.tsv'
create temp table rule_cases(job int,learned int[],speed int,rival_speed int,element int,terrain int,
  weapon int,armor int,seed int,hp int,seq text,expected text);
\copy rule_cases from 'Logs/rules.tsv'
create temp table rule_verdicts as
 select t.*,game.replay(substr(t.seq,2),t.job,0,w,d,null,
     jsonb_populate_record(e,jsonb_build_object('element',t.element,'speed',t.rival_speed,'mystery',10)),
     t.seed,t.hp,200,game.bonuses(t.job,t.learned,'{}',100000,null),
     row(400,200,60,30,t.speed,60,60,20)::game.stats,true,t.terrain) actual
 from rule_cases t join game.gear w on w.id=t.weapon left join game.gear d on d.id=t.armor
 cross join game.opponent e where e.species=0;
select split_part(expected,':',1) outcome,count(*) cases,count(*) filter(where seq='.') without_command,
       count(*) filter(where actual is distinct from expected) mismatches from rule_verdicts group by 1 order by 1;
select * from rule_verdicts where actual is distinct from expected limit 4;
do $$begin
 assert (select count(*)=36 and bool_and(expected=game.terrain(personal,land)) from terrain_cases);
 assert (select count(*)=5400 and bool_and(actual is not distinct from expected) from rule_verdicts);
 raise notice 'OK: opening, extra actions and home ground match the client';
end$$;
-- A run settles when the opening ends the battle without a command, and records the town's effect.
insert into game.account(user_id,player_name,allegiance,personal_element,town,hp) values ('00000000-0000-0000-0000-0000000000a5','先攻',1,1,'Miolca',1);
insert into game.owned values ('00000000-0000-0000-0000-0000000000a5','sword',50);
create or replace function game.luck() returns float8 language sql volatile set search_path='' as $$select .85::float8$$;
create or replace function game.issue_seeds() returns int[] language sql volatile set search_path='' as $$
 select array_fill((select min(s) from generate_series(1,2000) s, game.opponent e
   where e.species=game.draw('grassland',s) and not game.hero_opens(s,0) and game.replay('',0,0,
     (select w from game.gear w where w.item='sword'),null,null,e,s,1,50,terrain=>90) like 'loss:%'),array[10])
$$;
set local role authenticated;
do $$declare r jsonb; id uuid;
begin
 perform set_config('request.jwt.claim.sub','00000000-0000-0000-0000-0000000000a5',true);
 r:=public.depart(gen_random_uuid(),0,'grassland'); id:=(r->>'run_id')::uuid;
 begin perform public.settle(gen_random_uuid(),1,id,array['S']); raise exception 'command after the opening';
 exception when others then if sqlerrm<>'invalid combat' then raise; end if; end;
 r:=public.settle(gen_random_uuid(),1,id,array['']);
 assert r->>'battles'='1' and r->>'reward'='0' and r->>'hp'='1' and r->>'xp'='0';
end$$;
reset role;
do $$begin
 assert (select terrain=90 and closed and ruleset=17 from game.run where user_id='00000000-0000-0000-0000-0000000000a5');
 raise notice 'OK: a defeat during the opening settles once without a command';
end$$;
\endif
rollback;
