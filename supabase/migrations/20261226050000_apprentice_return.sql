-- Job 0 can be a destination. No existing character is rerolled.
-- Apprentice and Warrior share the sword bonuses, as they do for drills.
-- Keep a single source for both sets of five ranks.
create or replace view game.job_change_bonus with (security_invoker=true) as
 with advanced as (
   select id job,1 level,bonus_hp hp,bonus_mp mp,bonus_attack attack,bonus_defense defense,
          bonus_speed speed,bonus_intelligence intelligence,bonus_faith faith,bonus_mystery mystery
   from game.job where id<>0
   union all
   select job,level,(bonus).* from game.job_title
 )
 select * from advanced
 union all
 select 0,level,hp,mp,attack,defense,speed,intelligence,faith,mystery from advanced where job=1;

-- A registration deletes training before restoring the starting job. A normal
-- transfer keeps all training, so only an unowned or duplicate sub is cleared.
create or replace function game.clear_redundant_sub() returns trigger
 language plpgsql set search_path='' as $$
begin
 if not exists(
    select from game.ability b join game.training t on t.job=b.job
    where t.user_id=new.user_id and b.id=new.sub_ability and b.id=any(t.learned)
      and b.move is null and not (b.is_main and b.job=new.job)
 ) then
    new.sub_ability:=null;
 end if;
 return new;
end $$;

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
 if target is null or target not between 0 and 4 then raise exception 'unknown job'; end if;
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
