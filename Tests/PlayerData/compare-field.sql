-- Called after exporting a field from the Unity combat model.
create temp table area_draws as
 select seed,game.encounter(:'current_field',seed) as foe, d.job_points from (select distinct seed from area_cases) s
 cross join game.destination d where d.area=:'current_field';
alter table area_draws add primary key(seed);
analyze area_draws;
create temp table area_comparison as
 select f.job,weapon,armor,accessory,kind,count(*) as cases,
        count(*) filter(where kind<>(e.foe).species or f.gold<>(e.foe).gold or reward_xp<>(e.foe).xp
          or f.job_pt<>e.job_points or expected is distinct from game.replay(seq,f.job,f.xp,w,d,c,e.foe,f.seed,null,null,j.boost,j.adjusted)) as mismatches
   from area_cases f
   join replay_jobs j on j.profession=f.job and j.experience=f.xp
   join game.gear w on weapon=w.id
   left join game.gear d on armor=d.id
   left join game.gear c on accessory=c.id
   join area_draws e on e.seed=f.seed
   group by f.job,weapon,armor,accessory,kind;
select :'current_field' field,sum(cases) cases,count(distinct job) jobs, count(distinct kind) species,
       count(distinct (weapon,armor,accessory)) loadouts,sum(mismatches) mismatches from area_comparison;
do $$begin
  assert (select sum(cases)=40800 and sum(mismatches)=0 and count(distinct job)=5
      and count(distinct kind)=12 and count(distinct (weapon,armor,accessory))=12 from area_comparison);
end$$;
drop table area_comparison,area_draws,area_cases;
