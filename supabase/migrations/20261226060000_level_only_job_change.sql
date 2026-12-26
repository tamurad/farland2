-- Character Lv.50 (4,900 EXP) is enough for every destination, including
-- returning to Apprentice and retraining. Rank still determines the bonus.
create function game.job_change_level_met(xp int) returns boolean
 language sql immutable set search_path='' as $$select coalesce(xp >= 4900,false)$$;
revoke execute on function game.job_change_level_met(int) from public,anon,authenticated;
grant execute on function game.job_change_level_met(int) to game_rules;

-- Keep the receipt field for existing clients. It reflects the character's
-- current level, so returning to Lv.1 clears it. Prior receipts stay intact.
create or replace function game.record(op_id uuid,body jsonb,extra jsonb)
returns jsonb language plpgsql set search_path = '' as $$
declare
 u uuid:=game.uid(); response jsonb; profession int; pt int; skills int[]; paid int;
begin
 update game.account set revision=revision+1 where user_id=u
 returning jsonb_build_object('gold',gold,'town',town,'player_name',player_name,'allegiance',allegiance,
           'personal_element',personal_element,'icon_id',icon_id,'revision',revision,'equipped',equipped,'armor',armor,'accessory',accessory,'xp',experience,
           'level',1+experience/100,'jobs_unlocked',game.job_change_level_met(experience),
           'job',job,'sub_ability',coalesce(sub_ability,0),'origin',origin,'hp',hp,'mp',mp)||extra into strict response;
 select a.job,coalesce(t.spent,0),coalesce(t.earned,0),coalesce(t.learned,'{}') into strict profession,paid,pt,skills
 from game.account a left join game.training t using(user_id,job) where a.user_id=u;
 response:=response||game.job_info(profession,pt)||jsonb_build_object('job_earned',pt,
           'job_points',pt-paid,'abilities',skills,
           'hunts',coalesce((select jsonb_object_agg(hunt_id,case when cleared then 'cleared' else 'accepted' end)
             from game.hunt_progress where user_id=u),'{}'::jsonb));
 insert into game.receipt values (u,op_id,body,response);
 return response;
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
 if not game.job_change_level_met(a.experience) then raise exception 'job locked'; end if;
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
