-- Run by verify.sql. The client reads its whole state with load() and keeps no save.
set local role authenticated;
do $$
declare
 r jsonb; s jsonb; rev bigint;
begin
 perform set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000031',true);
 -- Nothing exists before the first registration.
 assert public.load() is null;
 r:=public.register(gen_random_uuid(),0,'クラウド',2,3,1,true);
 s:=public.load();
 assert s->>'registered'='true' and s->>'player_name'='クラウド' and (s->>'allegiance')::int=2;
 assert s->'treasuries'=jsonb_build_array(0,0,0) or jsonb_array_length(s->'treasuries')=3;
 assert (s->>'revision')::bigint=(r->>'revision')::bigint;
 assert s->'owned'=jsonb_build_array(jsonb_build_object('id',0,'paid',50)) and (s->>'weapon')::int=0;
 assert (s->>'armor')::int=-1 and (s->>'accessory')::int=-1 and s->'training'='[]'::jsonb and s->'hunts'='[]'::jsonb and s->'run'->>'id'='';
 assert s->'items'->0=jsonb_build_object('id',0,'key','sword') and jsonb_array_length(s->'items')>=100;
 assert (s->>'pending_lessons')::int=-1 and (s->>'guide_version')::int=0 and s->>'market_origin'='' and (s->>'new_equipment')::int=-1;
 rev:=(s->>'revision')::bigint;
 -- Guide progress: shape and references only. It never moves gold or items.
 begin perform public.set_guide(gen_random_uuid(),rev,-1,5,null,null,false); raise exception 'negative lessons';
 exception when others then if sqlerrm<>'invalid guide' then raise; end if; end;
 begin perform public.set_guide(gen_random_uuid(),rev,3,5,'Atlantis',null,false); raise exception 'unknown town';
 exception when others then if sqlerrm<>'invalid guide' then raise; end if; end;
 begin perform public.set_guide(gen_random_uuid(),rev,3,5,null,1,false); raise exception 'unowned item';
 exception when others then if sqlerrm<>'invalid guide' then raise; end if; end;
 r:=public.set_guide(gen_random_uuid(),rev,1023,5,'Haarlen',0,true);
 assert (r->>'revision')::bigint=rev+1 and (r->>'gold')::int=(s->>'gold')::int;
 s:=public.load();
 assert (s->>'pending_lessons')::int=1023 and (s->>'guide_version')::int=5 and s->>'market_origin'='Haarlen'
   and (s->>'new_equipment')::int=0 and (s->>'hunt_budget_reached')::boolean;
 -- The budget flag never resets, and an old revision is refused.
 r:=public.set_guide(gen_random_uuid(),rev+1,0,5,null,null,false);
 assert (public.load()->>'hunt_budget_reached')='true';
 begin perform public.set_guide(gen_random_uuid(),rev,0,5,null,null,false); raise exception 'stale accepted';
 exception when others then if sqlerrm<>'stale revision' then raise; end if; end;
 -- A sortie appears in load() with its seeds until it is settled.
 r:=public.depart(gen_random_uuid(),rev+2,'grassland');
 s:=public.load();
 assert s->'run'->>'id'=r->>'run_id' and s->'run'->'seeds'=r->'seeds' and s->'run'->>'area'='grassland';
 -- A run lost with the app is closed as a defeat: no reward, HP 1.
 begin perform public.abandon(gen_random_uuid(),rev+2); raise exception 'stale abandon';
 exception when others then if sqlerrm<>'stale revision' then raise; end if; end;
 r:=public.abandon(gen_random_uuid(),rev+3);
 assert (r->>'hp')::int=1 and (r->>'gold')::int=(s->>'gold')::int and (r->>'xp')::int=(s->>'xp')::int;
 assert public.load()->'run'->>'id'='';
 begin perform public.abandon(gen_random_uuid(),rev+4); raise exception 'second abandon';
 exception when others then if sqlerrm<>'no active run' then raise; end if; end;
 -- Another player cannot read this state.
 perform set_config('request.jwt.claim.sub','00000000-0000-0000-0000-000000000032',true);
 assert public.load() is null;
 raise notice 'OK: cloud load, guide progress, open and abandoned sortie, isolation';
end $$;
reset role;
