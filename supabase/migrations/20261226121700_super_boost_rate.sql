-- Apply the new multiplier to future entry draws without touching any
-- reservations, remaining turns, or the debug multipliers.
alter table game.explore_rule alter column super_boost_factor set default 2;
update game.explore_rule set super_boost_factor=2;
