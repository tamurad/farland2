-- Cloud-first client support. The device keeps no player data, so it reads the whole
-- state with public.load() at start-up and after a rejected or failed command, and stores
-- its newcomer-guide progress with public.set_guide(). Every other change still goes
-- through the per-operation commands, which recompute prices, rewards and rolls.

-- The guide also remembers whether the player once had enough gold for the tavern hint.
alter table game.account add column hunt_budget_reached boolean not null default false;

-- Everything the client shows about its own player, plus the item keys the commands use.
-- Shaped for Unity's JsonUtility: arrays instead of maps, -1 for no item, "" for no town,
-- and an empty run id when no sortie is open. null before the first registration.
create function game.load() returns jsonb
language sql stable security definer set search_path='' as $$
 select jsonb_build_object(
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
 from game.account a where a.user_id=game.uid()
$$;

-- The guide's progress changes no balance, item or stat, so the client reports it. Only
-- shape and references are checked: a town that exists and an item the player owns.
create function game.set_guide(op_id uuid,rev bigint,pending int,version int,origin_town text,item_id int,budget boolean)
returns jsonb language plpgsql security definer set search_path='' as $$
declare
 u uuid:=game.uid(); key text;
 body jsonb:=jsonb_build_array('set_guide',rev,pending,version,origin_town,item_id,budget);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if pending is not null and pending not between 0 and 16777215
   or version is null or version not between 0 and 1000 or budget is null
   or (origin_town is not null and not exists(select 1 from game.town where id=origin_town))
 then raise exception 'invalid guide'; end if;
 if item_id is not null then
   select o.item into key from game.owned o join game.gear g on g.item=o.item where o.user_id=u and g.id=item_id;
   if not found then raise exception 'invalid guide'; end if;
 end if;
 update game.account set pending_lessons=pending,guide_version=version,market_origin=origin_town,
   new_equipment=key,hunt_budget_reached=hunt_budget_reached or budget where user_id=u;
 return game.record(op_id,body,'{}'::jsonb);
end $$;

-- The device keeps a sortie's actions only in memory. If the game closes before the
-- return, the actions are gone and the run can never be settled. Closing it forfeits
-- every battle of the run and counts as a defeat (HP 1), so quitting is never better
-- than playing the battle out.
create function game.abandon(op_id uuid,rev bigint)
returns jsonb language plpgsql security definer set search_path='' as $$
declare
 u uuid:=game.uid();
 body jsonb:=jsonb_build_array('abandon',rev);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 update game.run set closed=true where user_id=u and not closed;
 if not found then raise exception 'no active run'; end if;
 update game.account set hp=1 where user_id=u;
 return game.record(op_id,body,'{}'::jsonb);
end $$;

grant usage,create on schema game to game_rules;
alter function game.load() owner to game_rules;
alter function game.set_guide(uuid,bigint,int,int,text,int,boolean) owner to game_rules;
alter function game.abandon(uuid,bigint) owner to game_rules;
revoke create on schema game from game_rules;
grant update(pending_lessons,guide_version,market_origin,new_equipment,hunt_budget_reached) on game.account to game_rules;

create function public.load() returns jsonb language sql stable security invoker
 set search_path='' as 'select game.load()';
create function public.abandon(op_id uuid,rev bigint)
 returns jsonb language sql security invoker set search_path = '' as 'select game.abandon($1,$2)';
create function public.set_guide(op_id uuid,rev bigint,pending int,version int,origin_town text,item_id int,budget boolean)
 returns jsonb language sql security invoker set search_path = '' as 'select game.set_guide($1,$2,$3,$4,$5,$6,$7)';

revoke execute on function game.abandon(uuid,bigint),public.abandon(uuid,bigint) from public,anon,authenticated;
grant execute on function game.abandon(uuid,bigint),public.abandon(uuid,bigint) to authenticated;
revoke execute on function game.load(),game.set_guide(uuid,bigint,int,int,text,int,boolean),
  public.load(),public.set_guide(uuid,bigint,int,int,text,int,boolean) from public,anon,authenticated;
grant execute on function game.load(),public.load(),
  game.set_guide(uuid,bigint,int,int,text,int,boolean),public.set_guide(uuid,bigint,int,int,text,int,boolean) to authenticated;
