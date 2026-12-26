using System;

namespace Farland.Core
{
    public enum SkillKind
    {
        Physical,
        Magic,
        Support,
    }

    // Techniques are bought with job points (see JobAbility). A move belongs to a
    // particular job's list, so learning a passive never authorizes a new move.
    public sealed class JobSkill
    {
        public readonly Move Move;
        public readonly string Name,
            Description;
        public readonly int ManaPercent,
            Power,
            PoisonRate;
        public readonly SkillKind Kind;
        public readonly Element Element;
        public bool Support => Kind == SkillKind.Support;
        public bool Magic => Kind == SkillKind.Magic;
        public string Type =>
            Magic ? (Element == Element.Fire ? "火魔法" : "氷魔法")
            : Support ? "補助"
            : "物理";

        JobSkill(
            Move move,
            string name,
            int manaPercent,
            int power,
            string description,
            SkillKind kind = SkillKind.Physical,
            Element element = Element.Neutral,
            int poisonRate = 0
        )
        {
            Move = move;
            Name = name;
            ManaPercent = manaPercent;
            Power = power;
            PoisonRate = poisonRate;
            Description = description;
            Kind = kind;
            Element = element;
        }

        // Upgrades retain the command, animation and element. Only the best learned
        // version occupies the command slot and the replay still transmits one move.
        internal JobSkill Upgrade(string name, int power, int poisonRate, int mana)
        {
            string text = Move switch
            {
                Move.ShieldBash => $"物理威力{power}%。このターンは防御が20%上がる。",
                Move.Guard => $"このターンから3ターン、防御が{power}%上がる。",
                Move.Focus => $"気を練り、最大MPの{power}%を回復する。",
                Move.QuickAttack => $"素早い二連撃。合計で物理威力{power}%。",
                Move.WeakPoint => $"物理威力{power}%。3ターン敵の防御を20%下げる。",
                Move.PoisonBlade => $"物理威力{power}%。毒で5ターン、最大HPの5%を削る。",
                Move.Heal => $"信仰の{power}%分、自分のHPを回復する。",
                Move.Fireball => $"火属性魔法。知力の{power}%。",
                Move.Blizzard => $"水属性魔法。知力の{power}%。",
                _ => $"力を込めた一撃。物理威力{power}%。",
            };
            return new JobSkill(
                Move,
                name,
                mana > 0 ? mana : ManaPercent,
                power,
                text,
                Kind,
                Element,
                poisonRate
            );
        }

        // Use the job's actual maximum (rolled start plus +3 or +5 per level).
        // Concentration applies to job-specific skills in either slot. A full
        // MP bar pays for at most four casts, or three heavy ones. Keep heavy
        // attacks more expensive than light ones even at the smallest MP pool.
        const int Light = 25,
            Standard = 29,
            Heavy = 39;

        public int ManaCost(PlayerStats player)
        {
            if (ManaPercent == 0)
                return 0;
            int discount = Move == Move.StrongBlow ? 0 : player.ManaDiscount;
            int mp = player.MaxMp;
            int maxCasts = Move is Move.Blizzard or Move.PowerAttack or Move.PoisonBlade ? 3 : 4;
            return Math.Max(mp / (maxCasts + 1) + 1, mp * ManaPercent * (100 - discount) / 10000);
        }

        public const int DoubleBlowRate = 20;
        public const string DoubleBlowName = "二連強打";

        public static readonly JobSkill StrongBlow = new(
            Move.StrongBlow,
            // A literal, not JobAbility.StrongBlow.Name: JobAbility refers to these
            // skills, and a reference back would make static initialization order-dependent.
            "強打",
            Light,
            CombatStats.StrikeBasePercent,
            $"物理技。命中時{DoubleBlowRate}%で{DoubleBlowName}に派生。ときどき敵を弱体化。"
        );

        public static readonly JobSkill PowerAttack = new(
            Move.PowerAttack,
            "パワーアタック",
            Heavy,
            150,
            "力を込めた一撃。物理威力150%。"
        );
        public static readonly JobSkill ShieldBash = new(
            Move.ShieldBash,
            "シールドバッシュ",
            Standard,
            130,
            "物理威力130%。このターンは防御が20%上がる。"
        );
        public static readonly JobSkill Guard = new(
            Move.Guard,
            "ガード",
            Light,
            20,
            "このターンから3ターン、防御が20%上がる。",
            SkillKind.Support
        );
        public static readonly JobSkill Focus = new(
            Move.Focus,
            "闘気充填",
            0,
            10,
            "気を練り、最大MPの10%を回復する。",
            SkillKind.Support
        );

        public static readonly JobSkill QuickAttack = new(
            Move.QuickAttack,
            "クイックアタック",
            Standard,
            120,
            "素早い二連撃。合計で物理威力120%。"
        );
        public static readonly JobSkill WeakPoint = new(
            Move.WeakPoint,
            "急所狙い",
            Light,
            70,
            "物理威力70%。3ターン敵の防御を20%下げる。"
        );
        public static readonly JobSkill PoisonBlade = new(
            Move.PoisonBlade,
            "毒の刃",
            Heavy,
            110,
            "物理威力110%。毒で5ターン、最大HPの5%を削る。",
            poisonRate: 30
        );

        public static readonly JobSkill Heal = new(
            Move.Heal,
            "ヒール",
            Standard,
            80,
            "信仰の80%分、自分のHPを回復する。",
            SkillKind.Support
        );
        public static readonly JobSkill Fireball = new(
            Move.Fireball,
            "ファイアボール",
            Standard,
            190,
            "炎の球を放つ火属性魔法。知力の190%。",
            SkillKind.Magic,
            Element.Fire
        );
        public static readonly JobSkill Blizzard = new(
            Move.Blizzard,
            "ブリザード",
            Heavy,
            200,
            "氷の嵐を起こす水属性魔法。知力の200%。",
            SkillKind.Magic,
            Element.Water
        );
    }
}
