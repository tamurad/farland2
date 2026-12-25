-- Equipped items cannot be sold: the player takes them off, or changes weapons, first.
-- A sale therefore never changes the equipment, and the last weapon (always equipped)
-- can never be sold.
create or replace function game.sell(op_id uuid,rev bigint,item_id text)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
 u uuid:=game.uid(); proceeds int;
 body jsonb:=jsonb_build_array('sell',rev,item_id);
 result jsonb:=game.prior(op_id,rev,body);
begin
 if result is not null then return result; end if;
 if exists(select 1 from game.run where user_id=u and not closed) then raise exception 'active run'; end if;
 select o.paid/2 into proceeds from game.owned o where o.user_id=u and o.item=item_id;
 if not found then raise exception 'not owned'; end if;
 if exists(select 1 from game.account where user_id=u and item_id in (equipped,armor,accessory)) then
   raise exception 'equipped';
 end if;
 update game.account set gold=gold+proceeds
   where user_id=u and gold<=2147483647-proceeds;
 if not found then raise exception 'gold limit'; end if;
 delete from game.owned where user_id=u and item=item_id;
 return game.record(op_id,body,jsonb_build_object('sold',item_id,'proceeds',proceeds));
end $$;
