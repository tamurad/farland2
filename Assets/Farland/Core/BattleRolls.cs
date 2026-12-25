using System;

namespace Farland.Core
{
    // Match Farland's BattleRng. Hit, variance, critical and debuff checks share one stream.
    internal struct BattleRolls
    {
        uint state;

        public BattleRolls(int seed) => state = (uint)seed;

        // 1 + speed / 80 is the most actions one turn can hold; the count is drawn evenly.
        // Do not consume a roll when there is only one possibility.
        public int Actions(int speed)
        {
            int most = 1 + speed / CombatStats.SpeedPerAction;
            return most == 1 ? 1 : 1 + Below(most);
        }

        uint Next()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return state;
        }

        public int Below(int exclusive) => (int)(Next() % (uint)exclusive);

        float Value() => (Next() >> 8) / 16777216f;

        int UpTo(int maximum) => maximum > 0 ? Below(maximum + 1) : 0;

        // Unity's Mathf.RoundToInt rounds midpoint ties to the nearest even integer.
        static int Round(float value) => (int)MathF.Round(value, MidpointRounding.ToEven);

        int BaseDamage(
            UnitStats actor,
            UnitStats target,
            bool magic,
            int spellPercent,
            int defensePercent
        )
        {
            // Keep the spell base exact across Mono, IL2CPP and the settlement model.
            // Truncating 10 * 1.9f in extended precision can produce 18 instead of 19.
            int power = magic ? actor.Intelligence * spellPercent / 100 : actor.Attack;
            int defense = CombatStats.Shift(target.Defense, defensePercent);
            int reduction = magic ? defense / 2 : defense + target.Faith / 4;
            int blocked = Round(reduction * 80 / 100f) + UpTo(Round(reduction * 40 / 100f));
            int damage = Math.Max(0, power + (magic ? actor.Faith / 4 : 0) - blocked);
            damage += Round(power * .03f) + UpTo(Round(power * .10f));
            if (magic)
            {
                float faithCut = Math.Clamp(target.Faith * (7 / 100f / 100f), 0, .60f);
                damage = Round(damage * (1 - faithCut));
            }
            return Math.Max(1, damage);
        }

        public int Damage(
            in CombatStats stats,
            bool enemy,
            bool skill,
            out bool critical,
            JobSkill technique = null,
            int defensePercent = 100
        )
        {
            var actor = enemy ? stats.Rival : stats.Hero;
            var target = enemy ? stats.Hero : stats.Rival;
            bool magic = enemy ? skill && stats.RivalCasts : technique?.Magic == true;
            float power = enemy ? stats.RivalSkillPower : stats.HeroSkillPower;
            if (technique != null)
                power = technique.Power * stats.SkillMultiplier / 10000f;
            int damage = BaseDamage(
                actor,
                target,
                magic,
                technique?.Power ?? CombatStats.SpellPercent,
                defensePercent
            );
            critical = false;
            if (Value() < (enemy ? stats.RivalMiss : stats.HeroMiss))
                return 0;

            float variance = .5f + Value() * (1.1f - .5f);
            damage = Math.Max(1, (int)(damage * variance));
            critical = Value() < (enemy ? .1f : stats.CriticalRate / 100f);
            // Apply the percentage before truncating. 30 × 210% must be 63 on every runtime.
            if (critical)
                damage = Math.Max(1, damage * (enemy ? 150 : stats.CriticalDamage) / 100);

            float affinity = enemy ? stats.Incoming : stats.Outgoing;
            if (magic && technique != null)
            {
                affinity = CombatStats.Affinity(technique.Element, stats.RivalElement) / 100f;
                return Math.Max(1, Round(damage * (stats.SkillMultiplier / 100f) * affinity));
            }
            // Physical skills add one quarter of intelligence after elemental scaling.
            return Math.Max(
                1,
                skill && !magic
                    ? Round(damage * power * affinity) + actor.Intelligence / 4
                    : Round(damage * affinity)
            );
        }
    }
}
