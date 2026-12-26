using System;
using System.Collections.Generic;

namespace Farland.Core
{
    // First ranks keep their original IDs and per-profession slots.
    // Slots 1-4 of the advanced jobs held small stat-up passives that were retired.
    // Their bits stay unused; the catalog rebuild refunds what old saves paid.
    // Skills are bought like passives. An advanced job may also buy Strong Blow if the
    // apprentice never learned it; those entries use IDs job * 100 + 5 and slot 10.
    public sealed class JobAbility
    {
        public readonly int Id,
            Cost,
            Bonus,
            CounterPower,
            Level;
        public readonly JobAbility Previous;
        public readonly JobAbility Root;
        public JobAbility Next { get; private set; }
        public bool IsMain => Root == MainOf(Profession);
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
            int slot = 0,
            JobAbility previous = null,
            int counterPower = 100
        )
        {
            Id = id;
            Name = name;
            CounterPower = counterPower;
            Previous = previous;
            Level = (previous?.Level ?? 0) + 1;
            Root = previous?.Root ?? this;
            if (previous != null)
                previous.Next = this;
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
                if (Find(id) is { } ability && ability.Profession == job)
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
        public static readonly JobAbility StrongBlow = new(
            5,
            "強打",
            10,
            skill: JobSkill.StrongBlow
        );
        public static readonly JobAbility Parry = new(
            6,
            "パリィ",
            100,
            bonus: 5,
            description: "敵の攻撃が命中したとき、5%の確率でダメージと弱体を防ぐ。"
        );

        public static readonly JobAbility Experience = new(
            7,
            "EXPアップ",
            50,
            bonus: 5,
            description: "戦闘で得るEXPが5%増える。"
        );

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
            description: "専用スキルの消費MPを最大15%軽減。"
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

        public static readonly IReadOnlyList<JobAbility> Roots = Array.AsReadOnly(
            new JobAbility[]
            {
                StrongBlow,
                Parry,
                Experience,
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
        public static readonly IReadOnlyList<JobAbility> All = Build();
        static readonly Dictionary<int, JobAbility> ById = Index();

        static Dictionary<int, JobAbility> Index()
        {
            var index = new Dictionary<int, JobAbility>();
            foreach (var ability in All)
                index.Add(ability.Id, ability);
            return index;
        }

        public static JobAbility Find(int id) => ById.TryGetValue(id, out var value) ? value : null;

        public static JobAbility MainOf(Job job) =>
            job switch
            {
                Job.Warrior => Counter,
                Job.Thief => FirstStrike,
                Job.Mage => Concentration,
                Job.Priest => Regen,
                _ => Experience,
            };

        public JobAbility AtLevel(int level)
        {
            var node = Root;
            while (node != null && node.Level < level)
                node = node.Next;
            return node;
        }

        // Ranks 1, 2, 4 and 5 follow the previous game's four stages.
        // Lv.3 bridges the two middle stages. No IDs or bits are reused.
        static IReadOnlyList<JobAbility> Build()
        {
            var entries = new List<JobAbility>(Roots);
            int[] passiveCost = { 500, 750, 1000, 1500 };
            int[] skillCost = { 200, 300, 500, 1000 };
            int[] apprenticeCost = { 100, 300, 500, 1000 };

            void Add(JobAbility root, string name, int power, int secondary = 0, int mana = 0)
            {
                var previous = root;
                while (previous.Next != null)
                    previous = previous.Next;
                int level = previous.Level + 1;
                int slot = 11 + 5 * (level - 2) + root.Id % 10 - 5;
                var skill = root.Skill?.Upgrade(name, power, secondary, mana);
                int price = (
                    root == Experience ? apprenticeCost
                    : skill == null ? passiveCost
                    : skillCost
                )[level - 2];
                entries.Add(
                    new JobAbility(
                        1000 * level + root.Id,
                        name,
                        price,
                        skill == null ? power : 0,
                        skill != null ? null : PassiveText(root, power, secondary),
                        skill,
                        root.Profession,
                        slot,
                        previous,
                        root == Counter && secondary > 0 ? secondary : 100
                    )
                );
            }

            Add(Experience, "EXPアップⅡ", 10);
            Add(Experience, "EXPアップⅢ", 15);
            Add(Experience, "EXPアップⅣ", 20);
            Add(Experience, "EXPアップⅤ", 25);

            Add(Counter, "反撃（強）", 25);
            Add(Counter, "返しの刃", 30);
            Add(Counter, "反撃（極）", 35);
            Add(Counter, "反撃の極意", 50, 120);
            Add(FirstStrike, "先制（強）", 25);
            Add(FirstStrike, "疾風の先制", 32);
            Add(FirstStrike, "神速の先制", 40);
            Add(FirstStrike, "絶対先制", 50);
            Add(Dodge, "見切り（強）", 15);
            Add(Dodge, "残影の見切り", 18);
            Add(Dodge, "見切り（極）", 20);
            Add(Dodge, "見切りの極意", 25);
            Add(Concentration, "詠唱集中（強）", 22);
            Add(Concentration, "深い集中", 26);
            Add(Concentration, "詠唱集中（極）", 30);
            Add(Concentration, "詠唱の極意", 40);
            Add(Regen, "自動回復（強）", 4);
            Add(Regen, "再生の息吹", 5);
            Add(Regen, "自動回復（極）", 6);
            Add(Regen, "自動回復の極意", 7);
            Add(Prayer, "祈祷（強）", 4);
            Add(Prayer, "祝福の祈祷", 5);
            Add(Prayer, "祈祷（極）", 6);
            Add(Prayer, "祈祷の極意", 7);

            foreach (var root in Roots)
            {
                switch (root.Skill?.Move)
                {
                    case Move.PowerAttack:
                        Add(root, "強撃", 165);
                        Add(root, "旋風斬り", 173);
                        Add(root, "ヘビースラッシュ", 180);
                        Add(root, "流星斬り", 210);
                        break;
                    case Move.ShieldBash:
                        Add(root, "シールドスマッシュ", 145);
                        Add(root, "砕甲打", 153);
                        Add(root, "シールドクラッシュ", 160);
                        Add(root, "大盾粉砕", 190);
                        break;
                    case Move.Guard:
                        Add(root, "リインフォース", 28);
                        Add(root, "堅牢の構え", 32);
                        Add(root, "アイアンガード", 35);
                        Add(root, "鋼鉄壁", 40);
                        break;
                    case Move.Focus:
                        Add(root, "闘気充填（強）", 13);
                        Add(root, "闘気練成", 15);
                        Add(root, "闘気充填（極）", 17);
                        Add(root, "覇気の覚醒", 20);
                        break;
                    case Move.QuickAttack:
                        Add(root, "ラピッドエッジ", 135);
                        Add(root, "双影斬", 143);
                        Add(root, "連撃乱舞", 150);
                        Add(root, "神速連撃", 200);
                        break;
                    case Move.WeakPoint:
                        Add(root, "精密急所", 110);
                        Add(root, "急所貫き", 130);
                        Add(root, "必殺急所", 150);
                        Add(root, "死神の眼", 180);
                        break;
                    case Move.PoisonBlade:
                        Add(root, "強毒の刃", 125, 40);
                        Add(root, "劇毒の刃", 133, 45);
                        Add(root, "猛毒の刃", 140, 50);
                        Add(root, "滅びの毒", 170, 75);
                        break;
                    case Move.Fireball:
                        Add(root, "グレートファイア", 225, mana: 29);
                        Add(root, "フレアバースト", 243, mana: 31);
                        Add(root, "メガファイア", 260, mana: 33);
                        Add(root, "極大爆炎", 310, mana: 36);
                        break;
                    case Move.Blizzard:
                        Add(root, "フロストストーム", 245, mana: 39);
                        Add(root, "氷嵐", 268, mana: 40);
                        Add(root, "ブリザードストーム", 290, mana: 42);
                        Add(root, "大氷河", 340, mana: 44);
                        break;
                    case Move.Heal:
                        Add(root, "リカバリー", 90);
                        Add(root, "キュアライト", 95);
                        Add(root, "ハイヒール", 100);
                        Add(root, "グレートヒール", 120);
                        break;
                }
            }
            return entries.AsReadOnly();
        }

        static string PassiveText(JobAbility root, int power, int extra)
        {
            if (root == Experience)
                return $"戦闘で得るEXPが{power}%増える。";
            if (root == Counter)
                return extra == 0
                    ? $"攻撃を受けると{power}%で反撃。"
                    : $"攻撃を受けると{power}%で威力{extra}%の反撃。";
            if (root == FirstStrike)
                return power >= 50
                    ? "戦闘開始時、必ず先攻になる。"
                    : $"戦闘開始時、先攻になる確率+{power}%。";
            if (root == Dodge)
                return $"命中した攻撃をさらに{power}%で回避。";
            if (root == Concentration)
                return $"専用スキルの消費MPを最大{power}%軽減。";
            if (root == Regen)
                return $"毎ターン最大HPの0〜{power}%を回復。";
            if (root == Prayer)
                return $"知力・信仰+{power}%。毎ターンMPが0〜{power}%回復。";
            throw new ArgumentException(nameof(root));
        }
    }
}
