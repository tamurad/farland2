using System;
using System.Collections.Generic;

namespace Farland.Core
{
    // A promotion changes the title, main passive and purchase eligibility. The job ID still owns all training.
    public readonly struct JobRank
    {
        public readonly int RequiredPoints;
        readonly string warrior,
            thief,
            mage,
            priest;

        JobRank(int points, string warrior, string thief, string mage, string priest)
        {
            RequiredPoints = points;
            this.warrior = warrior;
            this.thief = thief;
            this.mage = mage;
            this.priest = priest;
        }

        public string NameOf(Job job) =>
            job switch
            {
                Job.Warrior => warrior,
                Job.Thief => thief,
                Job.Mage => mage,
                Job.Priest => priest,
                _ => "見習い戦士",
            };

        // Ordered by lifetime points in a single job, starting at Lv.1.
        public static readonly IReadOnlyList<JobRank> All = Array.AsReadOnly(
            new[]
            {
                new JobRank(0, "剣士", "シーフ", "魔術師", "僧侶"),
                new JobRank(100, "熟練剣士", "熟練シーフ", "魔導師", "司祭"),
                new JobRank(500, "剣豪", "忍者", "大魔導師", "司教"),
                new JobRank(3000, "剣聖", "アサシン", "賢者", "大司教"),
                new JobRank(15000, "剣神", "アサシンクロス", "大賢者", "教皇"),
            }
        );
    }

    // Job level depends only on lifetime points. Spending changes learned abilities and the
    // available balance, even if the character has already reached the EXP cap.
    public readonly struct JobProgress
    {
        public readonly Job Profession;
        public readonly int Earned,
            Learned,
            Spent,
            Drilled,
            LegacyPurchases;

        // The apprentice's own Strong Blow, or the copy an advanced job bought.
        public bool KnowsStrongBlow => Knows(JobSkill.StrongBlow);

        public bool Knows(JobSkill skill)
        {
            if (skill == null || Learned == 0)
                return false;
            for (int i = 0; i < JobAbility.All.Count; i++)
            {
                var ability = JobAbility.All[i];
                if (ability.Skill == skill && Has(ability))
                    return true;
            }
            return false;
        }

        // Owning a main ability lets it be equipped in another profession.
        // The main effect itself is determined by earned points, never by spending.
        public JobAbility Main => JobAbility.MainOf(Profession).AtLevel(Level);

        public JobAbility Highest(JobAbility root)
        {
            if (!Has(root))
                return null;
            while (root.Next != null && Has(root.Next))
                root = root.Next;
            return root;
        }

        public int ParryRate => Has(JobAbility.Parry) ? JobAbility.Parry.Bonus : 0;
        public int Available => Earned - Spent;
        public int Level
        {
            get
            {
                int level = 1;
                while (level < JobRank.All.Count && Earned >= JobRank.All[level].RequiredPoints)
                    level++;
                return level;
            }
        }

        public string Name => JobRank.All[Level - 1].NameOf(Profession);
        public bool IsMaxLevel => Level == JobRank.All.Count;
        public int ToNext => IsMaxLevel ? 0 : JobRank.All[Level].RequiredPoints - Earned;

        public JobProgress(
            Job profession,
            int earned,
            int learned,
            int legacyPurchases = 0,
            int drilled = 0
        )
        {
            Profession = profession;
            Earned = Math.Max(0, earned);
            Learned = LegacyPurchases = 0;
            // Points paid for drills. They leave no ability behind, so keep the sum.
            Spent = Drilled = Math.Clamp(drilled, 0, Earned);
            if (learned == 0)
                return;
            // Rebuild from the catalog. Unknown, duplicate or unaffordable unlocks
            // in old or damaged local saves must not produce free stat bonuses.
            for (int i = 0; i < JobAbility.All.Count; i++)
            {
                var ability = JobAbility.All[i];
                if (
                    ability.Profession != profession
                    || (learned & ability.Bit) == 0
                    || (Learned & ability.Bit) != 0
                    || !MeetsRank(ability)
                )
                    continue;
                // Only already purchased apprentice abilities retain their original price.
                bool legacy =
                    (legacyPurchases & ability.Bit) != 0
                    && (ability == JobAbility.StrongBlow || ability == JobAbility.Parry);
                int paid = legacy ? (ability == JobAbility.StrongBlow ? 1 : 9) : ability.Cost;
                if (paid > Earned - Spent)
                    continue;
                Learned |= ability.Bit;
                Spent += paid;
                if (legacy)
                    LegacyPurchases |= ability.Bit;
            }
        }

        public bool Has(JobAbility ability) =>
            ability != null && ability.Profession == Profession && (Learned & ability.Bit) != 0;

        public bool MeetsRank(JobAbility ability) =>
            ability != null
            && ability.Profession == Profession
            && ability.Level <= Level
            && (ability.Previous == null || Has(ability.Previous));

        public bool CanLearn(JobAbility ability) =>
            MeetsRank(ability) && !Has(ability) && Available >= ability.Cost;

        public bool TryLearn(int abilityId, out JobProgress next)
        {
            next = this;
            var ability = JobAbility.Find(abilityId);
            if (!CanLearn(ability))
                return false;
            next = new JobProgress(
                Profession,
                Earned,
                Learned | ability.Bit,
                LegacyPurchases,
                Drilled
            );
            return true;
        }

        public static int WinsFor(int points, int reward)
        {
            if (reward < 1)
                throw new ArgumentOutOfRangeException(nameof(reward));
            return points <= 0 ? 0 : 1 + (points - 1) / reward;
        }

        public JobProgress Win(int points = 1)
        {
            if (points < 1)
                throw new ArgumentOutOfRangeException(nameof(points));
            int earned = Earned + Math.Min(points, int.MaxValue - Earned);
            return new JobProgress(Profession, earned, Learned, LegacyPurchases, Drilled);
        }

        public JobProgress Pay(int cost)
        {
            if (cost < 0 || cost > Available)
                throw new ArgumentOutOfRangeException(nameof(cost));
            return new JobProgress(Profession, Earned, Learned, LegacyPurchases, Drilled + cost);
        }
    }
}
