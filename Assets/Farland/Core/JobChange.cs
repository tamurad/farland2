using System;
using System.Collections.Generic;
using System.Linq;

namespace Farland.Core
{
    // The career is chosen by the player. The rolled Lv.1 values are the
    // starting point for every later level, including a second career change.
    public sealed class JobChange
    {
        public const int MinimumLevel = 50;
        public const int MinimumApprenticeLevel = 2;
        public static int RequiredPoints => JobRank.All[MinimumApprenticeLevel - 1].RequiredPoints;
        public const int RequiredExperience = (MinimumLevel - 1) * PlayerStats.ExpPerLevel;
        public readonly Job Job;
        public readonly string Specialty;
        readonly UnitStats[] bonuses;
        public readonly IReadOnlyList<JobSkill> Skills;
        public string Name => PlayerStats.NameOf(Job);

        // Destination ranks 1, 2, 4, 5 use the original Advanced, Master, Hero
        // and Celestial bonuses. Rank 3 is the midpoint rounded up. UnitStats
        // places speed before intelligence. Mystery follows this game's Lv.1 rule.
        public static readonly UnitStats Initial = new(90, 50, 14, 10, 17, 15, 10, 10);

        // The caps before any drill.
        public static readonly UnitStats Limits = new(1500, 800, 200, 200, 200, 200, 200, 200);

        // The apprentice and warrior share the sword line's bonuses and drills.
        // New characters still start from Initial, without a transfer roll.
        static readonly UnitStats[] SwordBonuses = new[]
        {
            new UnitStats(185, 0, 52, 52, 10, 0, 10, 0),
            new UnitStats(306, 0, 76, 76, 30, 10, 26, 0),
            new UnitStats(336, 50, 103, 93, 65, 35, 48, 0),
            new UnitStats(365, 100, 130, 110, 100, 60, 70, 0),
            new UnitStats(480, 160, 170, 150, 130, 80, 100, 0),
        };

        public static readonly IReadOnlyList<JobChange> Choices = Array.AsReadOnly(
            new[]
            {
                new JobChange(
                    Job.Warrior,
                    "高いHPと攻防を生かし、敵の一撃に耐えて反撃する。",
                    SwordBonuses,
                    JobSkill.PowerAttack,
                    JobSkill.ShieldBash,
                    JobSkill.Guard,
                    JobSkill.Focus
                ),
                new JobChange(
                    Job.Thief,
                    "速さと神秘を生かし、連撃と毒で敵を追い詰める。",
                    new[]
                    {
                        new UnitStats(65, 7, 32, 0, 52, 20, 0, 52),
                        new UnitStats(138, 27, 46, 33, 76, 30, 10, 76),
                        new UnitStats(209, 86, 73, 57, 103, 50, 35, 103),
                        new UnitStats(280, 145, 100, 80, 130, 70, 60, 130),
                        new UnitStats(350, 200, 140, 100, 170, 110, 80, 170),
                    },
                    JobSkill.QuickAttack,
                    JobSkill.WeakPoint,
                    JobSkill.PoisonBlade
                ),
                new JobChange(
                    Job.Priest,
                    "信仰と守りに優れ、回復しながら長く戦える。",
                    new[]
                    {
                        new UnitStats(74, 52, 20, 26, 10, 27, 52, 10),
                        new UnitStats(151, 187, 30, 40, 30, 46, 76, 30),
                        new UnitStats(231, 234, 60, 70, 60, 68, 103, 60),
                        new UnitStats(310, 280, 90, 100, 90, 90, 130, 90),
                        new UnitStats(420, 320, 100, 120, 120, 120, 170, 120),
                    },
                    JobSkill.Heal,
                    JobSkill.Guard
                ),
                new JobChange(
                    Job.Mage,
                    "豊富なMPと知力で、炎と氷の魔法を使い分ける。",
                    new[]
                    {
                        new UnitStats(45, 82, 10, 10, 10, 52, 27, 27),
                        new UnitStats(95, 245, 25, 30, 20, 76, 36, 36),
                        new UnitStats(178, 299, 53, 60, 50, 108, 68, 68),
                        new UnitStats(260, 352, 80, 90, 80, 140, 100, 100),
                        new UnitStats(330, 400, 90, 110, 120, 180, 130, 130),
                    },
                    JobSkill.Fireball,
                    JobSkill.Blizzard
                ),
                new JobChange(
                    Job.Apprentice,
                    "強打とパリィを磨き、EXPアップで成長を早める。",
                    SwordBonuses
                ),
            }
        );

        // The apprentice uses the single Strong Blow command. Only advanced
        // careers have dedicated techniques and a choice of battle skills.
        public bool HasJobSkills => Skills.Count > 0;
        public static readonly IReadOnlyList<JobChange> Advanced = Array.AsReadOnly(
            Choices.Where(c => c.HasJobSkills).ToArray()
        );

        JobChange(Job job, string specialty, UnitStats[] bonuses, params JobSkill[] skills)
        {
            Job = job;
            Specialty = specialty;
            if (bonuses.Length != JobRank.All.Count)
                throw new ArgumentException("Missing job change bonuses", nameof(bonuses));
            this.bonuses = bonuses;
            Skills = Array.AsReadOnly(skills);
        }

        public UnitStats BonusAt(int destinationLevel) => bonuses[destinationLevel - 1];

        public static JobChange For(Job job)
        {
            for (int i = 0; i < Choices.Count; i++)
                if (Choices[i].Job == job)
                    return Choices[i];
            return null;
        }

        public static bool Unlocked(JobProgress apprentice) =>
            apprentice.Profession == Job.Apprentice && apprentice.Level >= MinimumApprenticeLevel;

        public JobSkill FindSkill(Move move)
        {
            for (int i = 0; i < Skills.Count; i++)
                if (Skills[i].Move == move)
                    return Skills[i];
            return null;
        }

        // 3000 is divisible by both 100 and 3. The endpoints are exactly 38% and 2/3.
        // Each attribute gets its own rate. Round down only after applying it to
        // the previous permanent stat, then guarantee the minimum and add the bonus.
        const int Scale = 3000;
        const int MinRate = Scale * 38 / 100;
        const int MaxRate = Scale * 2 / 3;

        public readonly struct Portion
        {
            public readonly int Before,
                Inherited,
                Bonus,
                Total;
            public readonly double Percent;

            internal Portion(int before, int rate, int minimum, int bonus, int limit)
            {
                Before = before;
                Percent = rate * 100.0 / Scale;
                Inherited = Math.Max(minimum, (int)((long)before * rate / Scale));
                Bonus = bonus;
                Total = Math.Min(limit, Inherited + bonus);
            }
        }

        public sealed class Transfer
        {
            public readonly UnitStats LevelOne;
            public readonly IReadOnlyList<Portion> Parts;

            internal Transfer(
                Portion hp,
                Portion mp,
                Portion attack,
                Portion defense,
                Portion speed,
                Portion intelligence,
                Portion faith,
                Portion mystery
            )
            {
                Parts = Array.AsReadOnly(
                    new[] { hp, mp, attack, defense, speed, intelligence, faith, mystery }
                );
                LevelOne = new UnitStats(
                    hp.Total,
                    mp.Total,
                    attack.Total,
                    defense.Total,
                    speed.Total,
                    intelligence.Total,
                    faith.Total,
                    mystery.Total
                );
            }
        }

        // Below Lv.50 the current stats are not a possible transfer source.
        // Growth is deterministic, so we can show the earliest eligible preview.
        public (Transfer Low, Transfer High) Preview(PlayerStats player, int destinationLevel)
        {
            if (player.Experience < RequiredExperience)
                player = player.Gain(RequiredExperience - player.Experience);
            return (
                Roll(player, destinationLevel, (low, _) => low),
                Roll(player, destinationLevel, (_, high) => high)
            );
        }

        public Transfer Roll(
            PlayerStats player,
            int destinationLevel,
            Func<int, int, int> inclusive
        )
        {
            var bonus = BonusAt(destinationLevel);
            var p = player.Natural;
            var caps = player.Caps;
            Portion Pick(int value, int minimum, int bonus, int limit)
            {
                int rate = Math.Clamp(inclusive(MinRate, MaxRate), MinRate, MaxRate);
                return new Portion(value, rate, minimum, bonus, limit);
            }
            return new Transfer(
                Pick(p.MaxHp, 100, bonus.MaxHp, caps.MaxHp),
                Pick(p.MaxMp, 50, bonus.MaxMp, caps.MaxMp),
                Pick(p.Attack, 20, bonus.Attack, caps.Attack),
                Pick(p.Defense, 10, bonus.Defense, caps.Defense),
                Pick(p.Speed, 12, bonus.Speed, caps.Speed),
                Pick(p.Intelligence, 15, bonus.Intelligence, caps.Intelligence),
                Pick(p.Faith, 10, bonus.Faith, caps.Faith),
                Pick(p.Mystery, 10, bonus.Mystery, caps.Mystery)
            );
        }
    }
}
