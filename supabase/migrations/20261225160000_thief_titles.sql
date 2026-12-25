-- Rename existing thief ranks without touching job IDs, earned PT or unlocks.
update game.job_title t
set name=v.title
from (values (3,'忍者'),(4,'アサシン'),(5,'アサシンクロス')) v(rank_level,title)
where t.job=2 and t.level=v.rank_level;
