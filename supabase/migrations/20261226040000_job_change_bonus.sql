-- A bonus belongs to the destination title, not to the departing job. Base
-- jobs keep their original values. No changes to existing player origins.
-- Lv.2, 4, 5 correspond to Master, Hero, Celestial. Lv.3 is the rounded-up midpoint.
alter table game.job_title add column bonus game.stats;
update game.job_title t set bonus=b.stats
from (values
 -- HP, MP, attack, defense, speed, intelligence, faith, mystery
 -- 剣士 → 剣神（闘神）
 (1,2,row(306,0,76,76,30,10,26,0)::game.stats),
 (1,3,row(336,50,103,93,65,35,48,0)::game.stats),
 (1,4,row(365,100,130,110,100,60,70,0)::game.stats),
 (1,5,row(480,160,170,150,130,80,100,0)::game.stats),
 -- シーフ → アサシンクロス（影神）
 (2,2,row(138,27,46,33,76,30,10,76)::game.stats),
 (2,3,row(209,86,73,57,103,50,35,103)::game.stats),
 (2,4,row(280,145,100,80,130,70,60,130)::game.stats),
 (2,5,row(350,200,140,100,170,110,80,170)::game.stats),
 -- 魔術師 → 大賢者（賢者）
 (3,2,row(95,245,25,30,20,76,36,36)::game.stats),
 (3,3,row(178,299,53,60,50,108,68,68)::game.stats),
 (3,4,row(260,352,80,90,80,140,100,100)::game.stats),
 (3,5,row(330,400,90,110,120,180,130,130)::game.stats),
 -- 僧侶 → 教皇（聖人）
 (4,2,row(151,187,30,40,30,46,76,30)::game.stats),
 (4,3,row(231,234,60,70,60,68,103,60)::game.stats),
 (4,4,row(310,280,90,100,90,90,130,90)::game.stats),
 (4,5,row(420,320,100,120,120,120,170,120)::game.stats)
) b(job,level,stats) where t.job=b.job and t.level=b.level;
alter table game.job_title alter column bonus set not null, add check(bonus is not null);

create view game.job_change_bonus with (security_invoker=true) as
 select id job,1 level,bonus_hp hp,bonus_mp mp,bonus_attack attack,bonus_defense defense,
        bonus_speed speed,bonus_intelligence intelligence,bonus_faith faith,bonus_mystery mystery
 from game.job where id<>0
 union all
 select job,level,(bonus).* from game.job_title;
revoke all on game.job_change_bonus from public,anon,authenticated;
grant select on game.job_change_bonus to game_rules;

create or replace function game.change_job(op_id uuid,rev bigint,target int)
returns jsonb language plpgsql security definer set search_path='' as $$
declare
 u uuid:=game.uid(); a game.account;
 destination_level int;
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
 old_stats:=game.natural_stats(a.job,a.experience,game.fit_origin(a.job,a.experience,a.origin,a.caps));
 -- Use the destination's lifetime points, including for same-job retraining.
 -- Resolve the rank before looking up the bonus so a missing master fails closed.
 select r.level into strict destination_level from game.job_rank r
 where r.required_points<=coalesce((select t.earned from game.training t where t.user_id=u and t.job=target),0)
 order by r.level desc limit 1;
 select b.hp,b.mp,b.attack,b.defense,b.speed,b.intelligence,b.faith,b.mystery
 into strict bonus from game.job_change_bonus b where b.job=target and b.level=destination_level;
 -- Draw independently, once after all validations. Keep exact ratios in the original receipt.
 rates:=array(select 1140+floor(random()*861)::int from generate_series(1,8));
 rolled:=row(game.carry(old_stats.hp,100,bonus.hp,(a.caps).hp,rates[1]),
             game.carry(old_stats.mp,50,bonus.mp,(a.caps).mp,rates[2]),
             game.carry(old_stats.attack,20,bonus.attack,(a.caps).attack,rates[3]),
             game.carry(old_stats.defense,10,bonus.defense,(a.caps).defense,rates[4]),
             game.carry(old_stats.speed,12,bonus.speed,(a.caps).speed,rates[5]),
             game.carry(old_stats.intelligence,15,bonus.intelligence,(a.caps).intelligence,rates[6]),
             game.carry(old_stats.faith,10,bonus.faith,(a.caps).faith,rates[7]),
             game.carry(old_stats.mystery,10,bonus.mystery,(a.caps).mystery,rates[8]))::game.stats;
 update game.account set job=target,experience=0,origin=rolled,hp=rolled.hp,mp=rolled.mp where user_id=u;
 return game.record(op_id,body,jsonb_build_object('previous_job',a.job,'previous_level',1+a.experience/100,
        'job_bonus',bonus,'inheritance_rates',rates,'rate_denominator',3000));
end $$;
