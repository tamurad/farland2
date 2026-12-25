using System;
using System.Collections.Generic;

namespace Farland.Core
{
    // IDs are job * 10 + slot. A save records learned slots for each profession.
    // Slots 1-4 of the advanced jobs held small stat-up passives that were retired.
    // Their bits stay unused; the catalog rebuild refunds what old saves paid.
    // Skills are bought like passives. An advanced job may also buy Strong Blow if the
    // apprentice never learned it; those entries use IDs job * 100 + 5 and slot 10.
    public sealed class JobAbility
    {
        public readonly int Id,
            Cost,
            Bonus;
        public readonly string Name,
            Description;
        public readonly Job Profession;
        // A battle technique learned by this purchase, or null for a passive.
        public readonly JobSkill Skill;
        internal readonly int Bit;
        public bool Technique => Skill != null;

        JobAbility(
            int id,
            string name,
            int cost,
            int bonus = 0,
            string description = null,
            JobSkill skill = null,
            Job? job = null,
            int slot = 0
        )
        {
            Id = id;
            Name = name;
            Description = description;
            Cost = cost;
            Bonus = bonus;
            Skill = skill;
            Profession = job ?? (Job)(id / 10);
            Bit = 1 << ((slot > 0 ? slot : id % 10) - 1);
        }

        // The learned bits of one job from the ability IDs the server stores.
        public static int MaskOf(Job job, IEnumerable<int> ids)
        {
            int mask = 0;
            foreach (int id in ids)
                foreach (var ability in All)
                    if (ability.Id == id && ability.Profession == job)
                        mask |= ability.Bit;
            return mask;
        }

        static JobAbility Learn(int id, JobSkill skill, int cost) =>
            new(id, skill.Name, cost, skill: skill);

        // An advanced job's own copy of Strong Blow, paid for with that job's points.
        static JobAbility LateStrongBlow(Job job) =>
            new(
                (int)job * 100 + 5,
                JobSkill.StrongBlow.Name,
                10,
                skill: JobSkill.StrongBlow,
                job: job,
                slot: 10
            );

        // Do not reuse the four retired apprentice bits. Old purchases are refunded
        // when the catalog rebuilds Spent, without changing lifetime wins.
        public static readonly JobAbility StrongBlow = new(5, "強打", 10, skill: JobSkill.StrongBlow);
        public static readonly JobAbility Parry = new(
            6,
            "パリィ",
            100,
            bonus: 5,
            description: "敵の攻撃が命中したとき、5%の確率でダメージと弱体を防ぐ。"
        );

        // An advanced job's passive costs about three times its skills (100 PT), the
        // same 300 as the previous game's first-tier abilities. Parry stays at 100 PT.
        public const int PassiveCost = 300;

        public static readonly JobAbility Counter = new(
            15,
            "反撃",
            PassiveCost,
            bonus: 15,
            description: "攻撃を受けると15%で反撃。"
        );
        public static readonly JobAbility FirstStrike = new(
            25,
            "先制",
            PassiveCost,
            bonus: 15,
            description: "戦闘開始時、先攻になる確率+15%。"
        );
        public static readonly JobAbility Dodge = new(
            26,
            "見切り",
            PassiveCost,
            bonus: 10,
            description: "命中した攻撃をさらに10%で回避。"
        );
        public static readonly JobAbility Concentration = new(
            35,
            "詠唱集中",
            PassiveCost,
            bonus: 15,
            description: "魔法の消費MPを15%軽減。"
        );
        public static readonly JobAbility Regen = new(
            45,
            "自動回復",
            PassiveCost,
            bonus: 3,
            description: "毎ターン最大HPの0〜3%を回復。"
        );
        public static readonly JobAbility Prayer = new(
            46,
            "祈祷",
            PassiveCost,
            bonus: 3,
            description: "知力・信仰+3%。毎ターンMPが0〜3%回復。"
        );

        // Like the previous game's mastery costs, a price depends on the job tier, not on
        // small gaps between skills: every skill of one tier costs the same. The previous
        // game gave each lower job its four skills as one set, and its first-tier
        // abilities (Counter, First Strike...) all cost the same 300 mastery.
        // Apprentice tier (Strong Blow): 10 PT. Advanced jobs: 100 PT, and their passives
        // three times that. Reference for jobs added later: about 500 PT one tier up.
        public static readonly IReadOnlyList<JobAbility> All = Array.AsReadOnly(
            new JobAbility[]
            {
                StrongBlow,
                Parry,
                LateStrongBlow(Job.Warrior),
                Learn(16, JobSkill.Focus, 100),
                Learn(17, JobSkill.Guard, 100),
                Learn(18, JobSkill.ShieldBash, 100),
                Learn(19, JobSkill.PowerAttack, 100),
                LateStrongBlow(Job.Thief),
                Learn(27, JobSkill.WeakPoint, 100),
                Learn(28, JobSkill.QuickAttack, 100),
                Learn(29, JobSkill.PoisonBlade, 100),
                LateStrongBlow(Job.Priest),
                Learn(47, JobSkill.Guard, 100),
                Learn(48, JobSkill.Heal, 100),
                LateStrongBlow(Job.Mage),
                Learn(36, JobSkill.Fireball, 100),
                Learn(37, JobSkill.Blizzard, 100),
                Counter,
                FirstStrike,
                Dodge,
                Concentration,
                Regen,
                Prayer,
            }
        );
    }

    // A promotion changes the display name only. The job ID still owns all training.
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
            if (Learned == 0)
                return false;
            for (int i = 0; i < JobAbility.All.Count; i++)
                if (JobAbility.All[i].Skill == skill && Has(JobAbility.All[i]))
                    return true;
            return false;
        }
        public int ParryRate => Has(JobAbility.Parry) ? JobAbility.Parry.Bonus : 0;

        public int Effect(JobAbility ability) => Has(ability) ? ability.Bonus : 0;

        public int PrayerRate => Effect(JobAbility.Prayer);
        public int ManaDiscount => Effect(JobAbility.Concentration);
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

        public JobProgress(Job profession, int earned, int learned, int legacyPurchases = 0, int drilled = 0)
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
            ability.Profession == Profession && (Learned & ability.Bit) != 0;

        public bool CanLearn(JobAbility ability) =>
            ability.Profession == Profession && !Has(ability) && Available >= ability.Cost;

        public bool TryLearn(int abilityId, out JobProgress next)
        {
            next = this;
            foreach (var ability in JobAbility.All)
            {
                if (ability.Id != abilityId || !CanLearn(ability))
                    continue;
                next = new JobProgress(
                    Profession,
                    Earned,
                    Learned | ability.Bit,
                    LegacyPurchases,
                    Drilled
                );
                return true;
            }
            return false;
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
