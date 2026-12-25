using System;

namespace Farland.Core
{
    // Drills (鍛錬) spend the current job's points to raise the caps of its best stats.
    // They never raise a stat itself. Must match supabase/migrations/*_drill.sql, which
    // decides the real cost and gain; MasterExport compares both.
    public static class Drill
    {
        public static readonly UnitStats Highest = new(5000, 2500, 500, 500, 500, 500, 500, 500);
        const int BaseCost = 100,
            StepCost = 50,
            SquareTenths = 4,
            Weight = 200;

        // HP, MP, attack, defense, speed, intelligence, faith, mystery. Not UnitStats, whose
        // speed is at least one: a mage's and a priest's drills leave it alone.
        public static int[] Gain(Job job) =>
            job switch
            {
                Job.Thief => new[] { 14, 6, 1, 0, 1, 0, 0, 2 },
                Job.Mage => new[] { 10, 8, 0, 0, 0, 2, 1, 1 },
                Job.Priest => new[] { 11, 7, 0, 1, 0, 1, 2, 0 },
                _ => new[] { 16, 5, 2, 1, 1, 0, 0, 0 },
            };

        public static UnitStats Raise(UnitStats caps, Job job)
        {
            var gain = Gain(job);
            return new UnitStats(
                Math.Min(Highest.MaxHp, caps.MaxHp + gain[0]),
                Math.Min(Highest.MaxMp, caps.MaxMp + gain[1]),
                Math.Min(Highest.Attack, caps.Attack + gain[2]),
                Math.Min(Highest.Defense, caps.Defense + gain[3]),
                Math.Min(Highest.Speed, caps.Speed + gain[4]),
                Math.Min(Highest.Intelligence, caps.Intelligence + gain[5]),
                Math.Min(Highest.Faith, caps.Faith + gain[6]),
                Math.Min(Highest.Mystery, caps.Mystery + gain[7])
            );
        }

        public static int Cost(UnitStats caps)
        {
            int raised = Weigh(caps) - Weigh(JobChange.Limits);
            int level = Math.Max(0, raised) / Weight;
            return BaseCost + StepCost * level + SquareTenths * level * level / 10;
        }

        static int Weigh(UnitStats s) =>
            s.MaxHp
            + 2 * s.MaxMp
            + 5 * (s.Attack + s.Defense + s.Speed + s.Intelligence + s.Faith + s.Mystery);
    }
}
