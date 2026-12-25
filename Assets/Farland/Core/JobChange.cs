using System;
using System.Collections.Generic;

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
        public readonly UnitStats Bonus;
        public readonly IReadOnlyList<JobSkill> Skills;
        public string Name => PlayerStats.NameOf(Job);

        // The legacy job_change_roll table is HP, MP, ATK, DEF, INT, SPD, FTH.
        // UnitStats places speed before intelligence. Mystery is new to this game.
        public static readonly UnitStats Initial = new(90, 50, 14, 10, 17, 15, 10, 10);
        // The caps before any drill.
        public static readonly UnitStats Limits = new(1500, 800, 200, 200, 200, 200, 200, 200);

        public static readonly IReadOnlyList<JobChange> Choices = Array.AsReadOnly(
            new[]
            {
                new JobChange(
                    Job.Warrior,
                    "高いHPと攻防を生かし、敵の一撃に耐えて反撃する。",
                    new UnitStats(185, 0, 52, 52, 10, 0, 10, 0),
                    JobSkill.PowerAttack,
                    JobSkill.ShieldBash,
                    JobSkill.Guard,
                    JobSkill.Focus
                ),
                new JobChange(
                    Job.Thief,
                    "速さと神秘を生かし、連撃と毒で敵を追い詰める。",
                    new UnitStats(65, 7, 32, 0, 52, 20, 0, 52),
                    JobSkill.QuickAttack,
                    JobSkill.WeakPoint,
                    JobSkill.PoisonBlade
                ),
                new JobChange(
                    Job.Priest,
                    "信仰と守りに優れ、回復しながら長く戦える。",
                    new UnitStats(74, 52, 20, 26, 10, 27, 52, 10),
                    JobSkill.Heal,
                    JobSkill.Guard
                ),
                new JobChange(
                    Job.Mage,
                    "豊富なMPと知力で、炎と氷の魔法を使い分ける。",
                    new UnitStats(45, 82, 10, 10, 10, 52, 27, 27),
                    JobSkill.Fireball,
                    JobSkill.Blizzard
                ),
            }
        );

        JobChange(Job job, string specialty, UnitStats bonus, params JobSkill[] skills)
        {
            Job = job;
            Specialty = specialty;
            Bonus = bonus;
            Skills = Array.AsReadOnly(skills);
        }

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
        public (Transfer Low, Transfer High) Preview(PlayerStats player)
        {
            if (player.Experience < RequiredExperience)
                player = player.Gain(RequiredExperience - player.Experience);
            return (Roll(player, (low, _) => low), Roll(player, (_, high) => high));
        }

        public Transfer Roll(PlayerStats player, Func<int, int, int> inclusive)
        {
            var p = player.Natural;
            var caps = player.Caps;
            Portion Pick(int value, int minimum, int bonus, int limit)
            {
                int rate = Math.Clamp(inclusive(MinRate, MaxRate), MinRate, MaxRate);
                return new Portion(value, rate, minimum, bonus, limit);
            }
            return new Transfer(
                Pick(p.MaxHp, 100, Bonus.MaxHp, caps.MaxHp),
                Pick(p.MaxMp, 50, Bonus.MaxMp, caps.MaxMp),
                Pick(p.Attack, 20, Bonus.Attack, caps.Attack),
                Pick(p.Defense, 10, Bonus.Defense, caps.Defense),
                Pick(p.Speed, 12, Bonus.Speed, caps.Speed),
                Pick(p.Intelligence, 15, Bonus.Intelligence, caps.Intelligence),
                Pick(p.Faith, 10, Bonus.Faith, caps.Faith),
                Pick(p.Mystery, 10, Bonus.Mystery, caps.Mystery)
            );
        }
    }
}
