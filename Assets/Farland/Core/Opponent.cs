using System;
using System.Collections.Generic;

namespace Farland.Core
{
    // IDs are shared with field placements and the replay model. Never re-order them.
    public enum Species
    {
        Pursuer = 0,
        Slime = 1,
        Hare = 2,
        Mushroom = 3,
        Bat = 4,
        Bee = 5,
        Tortoise = 6,
        Fox = 7,
        Boar = 8,
        Wolf = 9,
        Drake = 10,
        Mimic = 11,
        StarStag = 12,
        LanternMoth = 13,
        OreCrab = 14,
        MinerGoblin = 15,
        VoltLynx = 16,
        Wisp = 17,
        ShadeCobra = 18,
        MagmaScorpion = 19,
        IceGolem = 20,
        IronWarden = 21,
        CrystalWyrm = 22,
        Blackhorn = 23,
        DuskWraith = 24,
        DawnSentry = 25,
        PaleKnight = 26,
        HollowRider = 27,
        BellGriffin = 28,
        EclipsePriest = 29,
        CinderFiend = 30,
        BronzeIdol = 31,
        RimeQueen = 32,
        SolarDragon = 33,
        BellLion = 34,
    }

    public sealed class Opponent
    {
        // Kind selects an existing animation. A field encounter also carries its
        // server-defined identity and mechanics, independent of that artwork.
        public readonly Species Kind;
        public readonly string Site,
            Mechanic;
        public readonly int Intensity;
        public bool Visit => Mechanic is "visit" or "dance" or "boxes";
        public readonly string Name,
            Skill;
        public readonly Element Element;
        public readonly int Level,
            Gold,
            Experience;
        public readonly UnitStats Stats;
        public int MaxHp => Stats.MaxHp;
        public bool Casts =>
            Mechanic is "mirror" or "class"
                ? Intensity is 3 or 4
                : Kind
                    is Species.Fox
                        or Species.Drake
                        or Species.Mushroom
                        or Species.StarStag
                        or Species.LanternMoth
                        or Species.Wisp
                        or Species.ShadeCobra
                        or Species.CrystalWyrm
                        or Species.DuskWraith
                        or Species.EclipsePriest
                        or Species.RimeQueen
                        or Species.SolarDragon;
        public readonly int JobPoints;
        public readonly string QuestId;
        public bool HuntOnly => Kind is Species.Blackhorn or Species.BellLion;
        public bool Special =>
            string.IsNullOrEmpty(Site) && Kind is Species.Mimic or Species.StarStag;

        public const int MimicMinGold = 25_000;
        public const int MimicMaxGold = 50_000;
        public const int MimicGoldCount = MimicMaxGold - MimicMinGold + 1;

        public Opponent(
            Species kind,
            string name,
            string skill,
            Element element,
            int level,
            UnitStats stats,
            int gold,
            int experience,
            string questId = null,
            int jobPoints = 1,
            string site = "",
            string mechanic = "",
            int intensity = 0
        )
        {
            Site = site ?? "";
            Mechanic = mechanic ?? "";
            Intensity = intensity;
            QuestId = questId;
            JobPoints = jobPoints;
            Kind = kind;
            Name = name;
            Skill = skill;
            Element = element;
            Level = level;
            Stats = stats;
            Gold = gold;
            Experience = experience;
        }

        // This encounter pays the posted bounty once. Ordinary random encounters
        // keep their own gold and cannot complete a quest for the same species.
        public Opponent ForHunt(string id, int bounty) =>
            new(Kind, Name, Skill, Element, Level, Stats, bounty, Experience, id);

        // Apply the selected field to a single encounter without changing the
        // shared special enemies or the independent rewards of a tavern quest.
        public Opponent WithGold(int gold) =>
            gold == Gold
                ? this
                : new Opponent(
                    Kind,
                    Name,
                    Skill,
                    Element,
                    Level,
                    Stats,
                    gold,
                    Experience,
                    QuestId,
                    JobPoints,
                    Site,
                    Mechanic,
                    Intensity
                );

        public Opponent WithJobPoints(int points) =>
            points == JobPoints
                ? this
                : new Opponent(
                    Kind,
                    Name,
                    Skill,
                    Element,
                    Level,
                    Stats,
                    Gold,
                    Experience,
                    QuestId,
                    points,
                    Site,
                    Mechanic,
                    Intensity
                );

        public static Opponent Pursuer(
            Element element,
            int speed,
            int mystery,
            int gold = 100,
            int exp = 25
        ) =>
            new(
                Species.Pursuer,
                "紅の追手",
                "紅蓮斬",
                element,
                5,
                new UnitStats(145, 30, 27, 3, speed, 31, 3, mystery),
                gold,
                exp
            );

        // Only the current encounter owns its rolled payout. The shared roster stays immutable.
        public static Opponent Mimic(int gold) =>
            new(
                Species.Mimic,
                "ミミック",
                "黄金の牙",
                Element.Dark,
                3,
                new UnitStats(110, 20, 25, 11, 7, 8, 2, 8),
                gold is >= MimicMinGold and <= MimicMaxGold
                    ? gold
                    : throw new ArgumentOutOfRangeException(nameof(gold)),
                100
            );

        public static readonly IReadOnlyList<Opponent> Monsters = Array.AsReadOnly(
            new Opponent[]
            {
                // HP, MP, attack, defense, speed, intelligence, faith, mystery. Then G and EXP.
                new(
                    Species.Slime,
                    "スライム",
                    "泡はじき",
                    Element.Water,
                    1,
                    new UnitStats(40, 10, 16, 3, 6, 5, 2, 2),
                    16,
                    10
                ),
                new(
                    Species.Hare,
                    "ツノウサギ",
                    "角突き",
                    Element.Neutral,
                    1,
                    new UnitStats(46, 10, 18, 2, 15, 6, 1, 3),
                    18,
                    11
                ),
                new(
                    Species.Mushroom,
                    "歩き茸",
                    "胞子弾",
                    Element.Wind,
                    1,
                    new UnitStats(56, 20, 17, 3, 7, 10, 4, 8),
                    20,
                    12
                ),
                new(
                    Species.Bat,
                    "コウモリ",
                    "吸血牙",
                    Element.Dark,
                    1,
                    new UnitStats(52, 10, 19, 2, 17, 9, 2, 6),
                    22,
                    13
                ),
                new(
                    Species.Bee,
                    "琥珀バチ",
                    "毒針",
                    Element.Wind,
                    2,
                    new UnitStats(62, 10, 21, 3, 18, 10, 2, 5),
                    24,
                    14
                ),
                new(
                    Species.Tortoise,
                    "コケガメ",
                    "甲羅突進",
                    Element.Water,
                    2,
                    new UnitStats(92, 10, 20, 9, 5, 10, 3, 7),
                    26,
                    16
                ),
                new(
                    Species.Fox,
                    "火ギツネ",
                    "狐火",
                    Element.Fire,
                    2,
                    new UnitStats(72, 20, 22, 3, 16, 14, 5, 10),
                    28,
                    17
                ),
                new(
                    Species.Boar,
                    "ウリボア",
                    "猪突猛進",
                    Element.Neutral,
                    2,
                    new UnitStats(95, 10, 25, 6, 11, 11, 1, 4),
                    32,
                    19
                ),
                new(
                    Species.Wolf,
                    "野オオカミ",
                    "疾風牙",
                    Element.Wind,
                    3,
                    new UnitStats(96, 20, 26, 5, 19, 13, 2, 6),
                    34,
                    22
                ),
                new(
                    Species.Drake,
                    "若葉竜",
                    "竜の息吹",
                    Element.Wind,
                    3,
                    new UnitStats(122, 30, 28, 8, 14, 18, 6, 12),
                    60,
                    30
                ),
                Mimic(MimicMinGold),
                new(
                    Species.StarStag,
                    "星冠の霊鹿",
                    "星降り",
                    Element.Light,
                    3,
                    new UnitStats(100, 30, 24, 7, 20, 18, 8, 14),
                    140,
                    1_000
                ),
                // 蒼晶の坑道
                new(
                    Species.LanternMoth,
                    "灯羽蛾",
                    "焦熱の鱗粉",
                    Element.Fire,
                    6,
                    new UnitStats(126, 20, 29, 9, 23, 20, 7, 15),
                    435,
                    30
                ),
                new(
                    Species.OreCrab,
                    "黄鉄ヤドカリ",
                    "金剛ばさみ",
                    Element.Water,
                    6,
                    new UnitStats(148, 10, 31, 15, 11, 12, 6, 8),
                    480,
                    31
                ),
                new(
                    Species.MinerGoblin,
                    "坑道ゴブリン",
                    "つるはし割り",
                    Element.Neutral,
                    7,
                    new UnitStats(140, 20, 34, 11, 18, 13, 5, 10),
                    550,
                    33
                ),
                new(
                    Species.VoltLynx,
                    "雷爪の山猫",
                    "雷爪連牙",
                    Element.Wind,
                    7,
                    new UnitStats(145, 20, 36, 10, 25, 16, 6, 14),
                    670,
                    35
                ),
                new(
                    Species.Wisp,
                    "灯籠の亡霊",
                    "魂の灯火",
                    Element.Light,
                    8,
                    new UnitStats(132, 40, 30, 10, 20, 24, 13, 18),
                    600,
                    36
                ),
                new(
                    Species.ShadeCobra,
                    "影縫い蛇",
                    "影縫いの霧",
                    Element.Dark,
                    8,
                    new UnitStats(156, 30, 32, 12, 21, 23, 8, 20),
                    635,
                    38
                ),
                new(
                    Species.MagmaScorpion,
                    "溶岩サソリ",
                    "灼熱の毒針",
                    Element.Fire,
                    9,
                    new UnitStats(164, 20, 37, 14, 19, 13, 6, 15),
                    745,
                    40
                ),
                new(
                    Species.IceGolem,
                    "氷晶の巨兵",
                    "氷砕拳",
                    Element.Water,
                    10,
                    new UnitStats(192, 20, 35, 19, 10, 16, 10, 12),
                    855,
                    42
                ),
                new(
                    Species.IronWarden,
                    "黒鉄の番人",
                    "断罪の大斧",
                    Element.Dark,
                    11,
                    new UnitStats(182, 30, 40, 17, 17, 14, 8, 16),
                    875,
                    43
                ),
                new(
                    Species.CrystalWyrm,
                    "晶角竜",
                    "紫晶の咆哮",
                    Element.Light,
                    12,
                    new UnitStats(210, 40, 39, 16, 21, 26, 11, 22),
                    890,
                    45
                ),
                new(
                    Species.Blackhorn,
                    "黒角獣",
                    "破岩突進",
                    Element.Dark,
                    12,
                    new UnitStats(230, 30, 46, 17, 16, 16, 11, 18),
                    0,
                    45
                ),
                new(
                    Species.DuskWraith,
                    "残照の亡霊",
                    "黄昏の灯",
                    Element.Dark,
                    15,
                    new UnitStats(212, 50, 53, 17, 32, 39, 20, 33),
                    3100,
                    45
                ),
                new(
                    Species.DawnSentry,
                    "暁の衛兵",
                    "陽盾突き",
                    Element.Light,
                    16,
                    new UnitStats(285, 20, 56, 25, 21, 21, 15, 21),
                    2600,
                    47
                ),
                new(
                    Species.PaleKnight,
                    "蒼刃の聖騎士",
                    "蒼月斬",
                    Element.Light,
                    17,
                    new UnitStats(290, 30, 59, 24, 24, 28, 31, 22),
                    3400,
                    50
                ),
                new(
                    Species.HollowRider,
                    "首なしの槍騎兵",
                    "冥騎突貫",
                    Element.Wind,
                    18,
                    new UnitStats(336, 20, 60, 28, 20, 26, 21, 27),
                    3500,
                    52
                ),
                new(
                    Species.BellGriffin,
                    "鈴羽グリフォン",
                    "旋風爪",
                    Element.Wind,
                    18,
                    new UnitStats(276, 30, 63, 22, 35, 24, 15, 25),
                    3500,
                    53
                ),
                new(
                    Species.EclipsePriest,
                    "蝕の祭司",
                    "日蝕の祈り",
                    Element.Dark,
                    19,
                    new UnitStats(248, 70, 52, 21, 28, 48, 34, 37),
                    2900,
                    54
                ),
                new(
                    Species.CinderFiend,
                    "劫火の魔人",
                    "紅蓮砕き",
                    Element.Fire,
                    20,
                    new UnitStats(296, 30, 69, 22, 30, 34, 17, 28),
                    3800,
                    56
                ),
                new(
                    Species.BronzeIdol,
                    "青銅冠の巨像",
                    "王の鉄槌",
                    Element.Neutral,
                    21,
                    new UnitStats(390, 20, 58, 33, 16, 20, 28, 19),
                    3600,
                    58
                ),
                new(
                    Species.RimeQueen,
                    "霜華の女王",
                    "白夜の吹雪",
                    Element.Water,
                    22,
                    new UnitStats(280, 80, 54, 24, 31, 52, 38, 35),
                    4000,
                    59
                ),
                new(
                    Species.SolarDragon,
                    "暁光竜",
                    "天光の息吹",
                    Element.Fire,
                    23,
                    new UnitStats(350, 50, 66, 27, 29, 48, 34, 39),
                    4300,
                    60
                ),
                new(
                    Species.BellLion,
                    "鎮鐘の獅子",
                    "破鐘の牙",
                    Element.Fire,
                    25,
                    new UnitStats(410, 40, 74, 30, 29, 30, 27, 34),
                    0,
                    60
                ),
            }
        );

        public static Opponent Find(Species kind)
        {
            foreach (var monster in Monsters)
                if (monster.Kind == kind)
                    return monster;
            return null;
        }
    }
}
