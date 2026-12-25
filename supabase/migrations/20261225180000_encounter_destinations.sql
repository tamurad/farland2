-- Closed runs and unclaimed receipts keep their original references.
-- Only a fresh departure must select an active field.
alter table game.destination add column selectable boolean not null default true;
update game.destination set selectable=false where area='bridge';
update game.place set story='雲海を貫く聖剣の下、かつての勇者が静かに剣を抜く。' where id='veteran';

create or replace function game.depart(op_id uuid,rev bigint,destination text default 'grassland',quest text default null)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid(); slot uuid; batch int[]; gate text; target game.opponent;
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
 batch:=game.issue_seeds();
 batch:=batch[1:least(cardinality(batch),held)];
 reserve_:=cardinality(batch);
 if quest is null then
   select * into strict owner_ from game.account where user_id=u;
   j:=game.open_journey(); s:=j.path;
   if j.pending->'path'=to_jsonb(s) and j.area=destination and (j.pending->>'job')::int=owner_.job then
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
   batch:=batch[1:1]; reserve_:=1;
   foes:=array[target];
 end if;
 if plans_ is null then
   for i in 1..cardinality(batch) loop
     target:=foes[i]; target.job_points:=points;
     cards:=cards||jsonb_build_array(jsonb_build_object('foe',target,'gold',target.gold,'shift',1));
   end loop;
 end if;
 update game.account set stamina=stamina-reserve_ where user_id=u;
 -- Store prices, gear and opponent stats before returning any seeds.
 insert into game.run(user_id,revision,ruleset,area,job_points,hunt_id,reward_item,reward_price,job,start_xp,start_hp,start_mp,boost,origin,weapon,armor,accessory,opponents,seeds,stamina,plans,terrain,double_blow_percent)
   select u,rev+1,16,destination,points,quest,bounty.reward_item,item_price,a.job,a.experience,a.hp,a.mp,game.bonuses(a.job,t.learned,
            (select f.learned from game.training f where f.user_id=u and f.job=0)),a.origin,
          game.battle_gear('weapon',w,a.personal_element),game.battle_gear('armor',d,a.personal_element),
          game.battle_gear('accessory',c,a.personal_element),foes,batch,reserve_,plans_,
          game.terrain(a.personal_element,(select element from game.town where id=a.town)),
          (select branch_percent from game.skill where move='N')
   from game.account a
   left join game.training t using(user_id,job)
   join game.gear w on a.equipped=w.item and w.slot='weapon'
   left join game.gear d on a.armor=d.item and d.slot='armor'
   left join game.gear c on a.accessory=c.item and c.slot='accessory'
   where a.user_id=u returning id,seeds into strict slot,batch;
 return game.record(op_id,body,jsonb_build_object('run_id',slot,'area',destination,'hunt',quest,'job_points_per_win',points,'seeds',batch,'reserved',reserve_,'battles',cards));
end $$;

create or replace function public.depart(op_id uuid,rev bigint,destination text default 'grassland',quest text default null)
 returns jsonb language sql security invoker set search_path = '' as 'select game.depart($1,$2,$3,$4)';
