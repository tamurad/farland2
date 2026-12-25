-- Ranks are derived from the lifetime total of one job. Leave existing training,
-- spent points, learned abilities, receipts and open expeditions untouched.
create table game.job_rank(
 level int primary key check(level>=1),
 required_points int not null unique check(required_points>=0)
);
insert into game.job_rank values (1,0),(2,100),(3,500),(4,3000),(5,15000);

-- Level 1 and the apprentice at every level use the base job name.
create table game.job_title(
 job int references game.job check(job<>0),
 level int references game.job_rank check(level>1),
 name text not null unique check(name<>''),
 primary key(job,level)
);
insert into game.job_title values
 (1,2,'熟練剣士'),(1,3,'剣豪'),(1,4,'剣聖'),(1,5,'剣神'),
 (2,2,'熟練シーフ'),(2,3,'怪盗'),(2,4,'大怪盗'),(2,5,'盗賊王'),
 (3,2,'魔導師'),(3,3,'大魔導師'),(3,4,'賢者'),(3,5,'大賢者'),
 (4,2,'司祭'),(4,3,'司教'),(4,4,'大司教'),(4,5,'教皇');
revoke all on game.job_rank,game.job_title from public,anon,authenticated;
grant select on game.job_rank,game.job_title to game_rules;

-- Zero points remaining means the final rank. Spending does not affect this query.
create function game.job_info(profession int,earned int) returns jsonb
language sql stable strict set search_path='' as $$
 select jsonb_build_object('job_level',r.level,'job_name',coalesce(t.name,j.name),
          'job_next',coalesce(n.required_points-earned,0))
 from game.job_rank r cross join game.job j
 left join game.job_title t on t.job=j.id and t.level=r.level
 left join game.job_rank n on n.level=r.level+1
 where j.id=profession and r.required_points<=earned
 order by r.level desc limit 1
$$;
revoke execute on function game.job_info(int,int) from public,anon,authenticated;
grant execute on function game.job_info(int,int) to game_rules;

-- Use the active job on the account and the server's earned total for every command.
create or replace function game.record(op_id uuid,body jsonb,extra jsonb)
returns jsonb language plpgsql set search_path = '' as $$
declare
 u uuid:=game.uid(); response jsonb; profession int; pt int; skills int[]; paid int;
begin
 update game.account set revision=revision+1 where user_id=u
 returning jsonb_build_object('gold',gold,'town',town,'player_name',player_name,'allegiance',allegiance,
           'personal_element',personal_element,'icon_id',icon_id,'revision',revision,'equipped',equipped,'armor',armor,'accessory',accessory,'xp',experience,'level',1+experience/100,'job',job,'origin',origin,'hp',hp,'mp',mp)||extra into strict response;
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
   'job',a.job,'xp',a.experience,'hp',a.hp,'mp',a.mp,'origin',to_jsonb(a.origin),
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
