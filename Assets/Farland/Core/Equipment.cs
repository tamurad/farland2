using System;
using System.Collections.Generic;
using System.Linq;

namespace Farland.Core
{
    // Families select animation and rate modifiers. Individual weapons have their own ItemId.
    public enum WeaponKind
    {
        Sword = 0,
        Knife = 1,
        Hammer = 2,
        Spear = 3,
        Staff = 4,
    }

    public enum EquipmentSlot
    {
        Weapon,
        Armor,
        Accessory,
    }

    public enum AccessoryEffect
    {
        None,
        Attack,
        Faith,
        Accuracy,
        Defense,
    }

    public enum Element
    {
        Neutral = 0,
        Fire = 1,
        Water = 2,
        Wind = 3,
        Light = 4,
        Dark = 5,
    }

    // Serialized in saves, town stock and the replay model. Never reuse a number.
    public enum ItemId
    {
        ShortSword = 0,
        WatchKnife = 1,
        SmithHammer = 2,
        GateSpear = 3,
        SpringStaff = 4,
        Leather = 5,
        Plate = 6,
        Robe = 7,
        RubyRing = 8,
        SapphireCharm = 9,
        Feather = 10,
        WoodRing = 11,
        LightCharm = 12,
        WindSword = 13,
        KingfisherDagger = 14,
        StoneMaul = 15,
        BoarSpear = 16,
        SaplingStaff = 17,
        SilverLongsword = 18,
        FalconKnife = 19,
        MillHammer = 20,
        SwallowSpear = 21,
        LamplighterStaff = 22,
        DawnSword = 23,
        VeiledMoon = 24,
        ThunderHammer = 25,
        DuskLance = 26,
        StargazerStaff = 27,
        PetalSword = 28,
        SunrisePike = 29,
        ChapelRod = 30,
        VowBlade = 31,
        ForgeHammer = 32,
        BellsHammer = 33,
        EmberSword = 34,
        CinderBrand = 35,
        FoamSpear = 36,
        TideLance = 37,
        ReefStaff = 38,
        BeaconStaff = 39,
        SailKnife = 40,
        SkyKnife = 41,
        WindsockSpear = 42,
        GalePike = 43,
        DrowsyRod = 44,
        Moonroot = 45,
        HerbalKnife = 46,
        MistFang = 47,
        MorningMail = 48,
        BlossomRing = 49,
        FireApron = 50,
        BellPlate = 51,
        CoalRing = 52,
        FoundrySeal = 53,
        ReefCoat = 54,
        TideArmor = 55,
        ShellPendant = 56,
        PilotRing = 57,
        SailVest = 58,
        CourierMail = 59,
        FeatherPin = 60,
        GustRing = 61,
        DewRobe = 62,
        ShadowCuirass = 63,
        NightPetal = 64,
        HushRing = 65,
        CompanyGuard = 66,
        OwlCloak = 67,
        SilverChain = 68,
        WindSeal = 69,
        SolarMail = 70,
        GlacierPlate = 71,
        DuneHide = 72,
        SunDial = 73,
        GlacialBand = 74,
        SungrainKnife = 75,
        ClinkerMaul = 76,
        CrucibleSword = 77,
        FurnaceRam = 78,
        SprayGaff = 79,
        DeepReed = 80,
        KiteFang = 81,
        LunarSickle = 82,
        IcefallMaul = 83,
        LilyLance = 84,
        SundialStaff = 85,
        ZenithRod = 86,
        CaravanLance = 87,
        MirageBlade = 88,
        ScaleVest = 89,
        IronBreastplate = 90,
        SteelHarness = 91,
        CopperGuard = 92,
        CinderMail = 93,
        BasaltPlate = 94,
        TideJacket = 95,
        SwiftMantle = 96,
        SnowJacket = 97,
        WinterPlate = 98,
        VigilCuirass = 99,
        PorcelainVest = 100,
        SanctumMail = 101,
        FirmamentMail = 102,
        RedDuneMail = 103,
        FangBangle = 104,
        HunterPin = 105,
        PilgrimBell = 106,
        ShellClasp = 107,
        AnchorCharm = 108,
        TailwindMedal = 109,
        BriarRing = 110,
        ShadeBrooch = 111,
        LightBand = 112,
        GateSeal = 113,
        SunCrown = 114,
        CitrineClasp = 115,
        FalconEye = 116,
        OasisVial = 117,
        SalamanderBand = 118,
        None = -1,
    }

    // Rates in percentage points. A sword sets the baseline for every weapon family.
    public readonly struct WeaponProfile
    {
        public const int MinCriticalRate = 6;
        public const int MaxCriticalRate = 20;
        public readonly int HitRate,
            CriticalRate,
            CriticalDamage,
            SkillMultiplier;

        WeaponProfile(int hit, int critical, int damage, int skill)
        {
            HitRate = 90 + hit;
            CriticalRate = Math.Clamp(10 + critical, MinCriticalRate, MaxCriticalRate);
            CriticalDamage = 150 + damage;
            SkillMultiplier = 100 + skill;
        }

        public static WeaponProfile For(WeaponKind kind) =>
            kind switch
            {
                WeaponKind.Sword => new(0, 0, 0, 0),
                WeaponKind.Knife => new(5, 10, 40, 10),
                WeaponKind.Hammer => new(-16, -4, 60, -10),
                WeaponKind.Spear => new(3, -2, -20, -5),
                WeaponKind.Staff => new(-2, 5, 10, 25),
                _ => throw new ArgumentOutOfRangeException(nameof(kind)),
            };
    }

    // Item identity is independent of the animation family and of each shop's prices.
    public sealed class Gear
    {
        public readonly ItemId Id;
        public readonly string Name,
            Flavor;
        public readonly EquipmentSlot Slot;

        // Flat points added before element and critical multipliers.
        public readonly int Power,
            Weight;
        public readonly Element Element;

        public bool Matches(Element personal) => personal != Element.Neutral && personal == Element;

        // Match the original's round-to-nearest-even equipment bonus, once per item.
        public int PowerFor(Element personal) =>
            Matches(personal)
                ? (int)
                    Math.Round(
                        Power * (Slot == EquipmentSlot.Accessory ? 1.5 : 1.2),
                        MidpointRounding.ToEven
                    )
                : Power;

        public readonly WeaponKind Kind;
        public readonly AccessoryEffect Bonus;

        public readonly string Instance;
        public bool IsRelic => !string.IsNullOrEmpty(Instance);

        public static Gear Relic(
            string id,
            ItemId model,
            string name,
            string flavor,
            int power,
            int weight,
            Element element
        )
        {
            var normal = Find(model) ?? throw new ArgumentException("Unknown relic model");
            return new Gear(
                model,
                name,
                normal.Slot,
                power,
                weight,
                element,
                flavor,
                normal.Kind,
                normal.Bonus,
                id
            );
        }

        Gear(
            ItemId id,
            string name,
            EquipmentSlot slot,
            int power,
            int weight,
            Element element,
            string flavor,
            WeaponKind kind = default,
            AccessoryEffect bonus = default,
            string instance = null
        )
        {
            Instance = instance;
            Id = id;
            Name = name;
            Flavor = flavor;
            Slot = slot;
            Power = power;
            Weight = weight;
            Element = element;
            Kind = kind;
            Bonus = bonus;
        }

        static Gear Weapon(
            ItemId id,
            string name,
            int power,
            int weight,
            Element element,
            WeaponKind kind,
            string flavor
        ) => new(id, name, EquipmentSlot.Weapon, power, weight, element, flavor, kind);

        static Gear Armor(
            ItemId id,
            string name,
            int power,
            int weight,
            Element element,
            string flavor
        ) => new(id, name, EquipmentSlot.Armor, power, weight, element, flavor);

        static Gear Accessory(
            ItemId id,
            string name,
            int power,
            int weight,
            Element element,
            AccessoryEffect bonus,
            string flavor
        ) => new(id, name, EquipmentSlot.Accessory, power, weight, element, flavor, bonus: bonus);

        // Keep one row per item so names, attributes and lore can be reviewed together.
        // csharpier-ignore
        public static readonly IReadOnlyList<Gear> All = Array.AsReadOnly(
            new[]
            {
                // Sword
                Weapon(ItemId.ShortSword, "ショートソード", 10, 5, Element.Neutral, WeaponKind.Sword, "旅立ちの日にガルが手渡す、最初の一振り。鞘には白い花を挿す小さな輪がある。"),
                Weapon(ItemId.PetalSword, "白花の剣", 17, 7, Element.Light, WeaponKind.Sword, "一輪を泉に浮かべ、もう一輪を剣に結ぶ。持ち主の帰る日まで、その花は枯れない。"),
                Weapon(ItemId.SilverLongsword, "白銀の長剣", 25, 10, Element.Light, WeaponKind.Sword, "霧の深い朝、隊長は剣を高く掲げた。迷子の新兵はその光を頼りに帰ってきた。"),
                Weapon(ItemId.EmberSword, "残り火の剣", 42, 12, Element.Fire, WeaponKind.Sword, "炉を閉じる前、最後の炭で打つ細身の剣。鞘ごと抱けば、雪の峠でも暖かい。"),
                Weapon(ItemId.DawnSword, "暁の騎士剣", 65, 14, Element.Fire, WeaponKind.Sword, "石橋を守り抜いた騎士が残した赤い剣。夜明けが来るたび、折れた刃が元に戻る。"),
                Weapon(ItemId.CrucibleSword, "坩堝の剣", 77, 15, Element.Fire, WeaponKind.Sword, "鋳鐘のたびに余った銅を鍔に流し込む。抜くときに小さく鐘が鳴る。"),
                Weapon(ItemId.WindSword, "風切りの剣", 88, 16, Element.Wind, WeaponKind.Sword, "風車小屋の兄弟が刃に細い溝を刻んだ。正しく振り抜くと、澄んだ音がひとつ鳴る。"),
                Weapon(ItemId.VowBlade, "誓いの護剣", 110, 24, Element.Light, WeaponKind.Sword, "ともに街を出た二人が一本ずつ帯びた剣。鍔の半月を合わせると、満月がひとつ。"),
                Weapon(ItemId.CinderBrand, "熾火の大剣", 156, 38, Element.Fire, WeaponKind.Sword, "溶けた鉄の流れを、岩肌に沿って冷やす。赤く残った一筋が、この剣の刃となる。"),
                Weapon(ItemId.MirageBlade, "蜃気楼の大剣", 195, 50, Element.Fire, WeaponKind.Sword, "砂丘に沈んだ都の宝剣。灼けた刃の向こうに水の都が映る。"),

                // Knife
                Weapon(ItemId.WatchKnife, "夜番の小刀", 4, 2, Element.Dark, WeaponKind.Knife, "月のない晩にも、手探りで抜けるように。柄には親指の形にくぼみが彫ってある。"),
                Weapon(ItemId.SailKnife, "帆縫いの小刀", 14, 5, Element.Wind, WeaponKind.Knife, "帆車の御者が腰に差す小さな曲がり刃。暴風の中でも、狙った綱を一本だけ断つ。"),
                Weapon(ItemId.FalconKnife, "隼の短刀", 19, 5, Element.Wind, WeaponKind.Knife, "鷹匠が弟子の独り立ちを祝って贈る短刀。鞘の飾りには、巣立った隼の羽を一本使う。"),
                Weapon(ItemId.SungrainKnife, "麦穂の短剣", 29, 6, Element.Light, WeaponKind.Knife, "刃に刻んだ一列の麦穂。道に迷うと穂先が故郷の風車を指す。"),
                Weapon(ItemId.KingfisherDagger, "川蝉の短剣", 33, 7, Element.Water, WeaponKind.Knife, "飛び込む川蝉の背に似た青い刃。魚の鱗を傷つけず、絡んだ網だけを切る。"),
                Weapon(ItemId.HerbalKnife, "夜摘みの小刀", 41, 7, Element.Dark, WeaponKind.Knife, "月明かりの下でしか開かない花を摘む刃。切り口には一滴の蜜も残さない。"),
                Weapon(ItemId.VeiledMoon, "月隠れ", 55, 8, Element.Dark, WeaponKind.Knife, "月が雲に隠れる一息の間だけ刃が消える。抜いた者の影には、今も刃が映っている。"),
                Weapon(ItemId.LunarSickle, "欠月の短剣", 74, 10, Element.Dark, WeaponKind.Knife, "月樹の枝を月の欠けた形に研ぎ上げた。切り分けた薬草は香りを失わない。"),
                Weapon(ItemId.SkyKnife, "空駆けの短剣", 96, 12, Element.Wind, WeaponKind.Knife, "帆車競べで三度勝った者に贈られる。銀の柄には、追い抜いた雲の模様がある。"),
                Weapon(ItemId.KiteFang, "天翔けの刃", 128, 13, Element.Wind, WeaponKind.Knife, "帆車の帆綱を一息で断つ救助用の刃。使った日は誰かが無事に帰る日だ。"),
                Weapon(ItemId.MistFang, "宵霧の牙", 166, 12, Element.Dark, WeaponKind.Knife, "薬市でただ一度、値のつかなかった短剣。霧の晴れた朝、台には鞘だけが残った。"),

                // Hammer
                Weapon(ItemId.SmithHammer, "鍛冶屋の大槌", 18, 9, Element.Fire, WeaponKind.Hammer, "ガルが親方から受け継いだ黒鉄の大槌。柄を握ると、炉の熱がまだ掌に伝わる。"),
                Weapon(ItemId.ForgeHammer, "炉番の槌", 26, 12, Element.Fire, WeaponKind.Hammer, "大鐘が鳴るたびに次の炉番に渡される。三代にわたり、一度も冷めたことがない。"),
                Weapon(ItemId.MillHammer, "水車の鉄槌", 50, 18, Element.Water, WeaponKind.Hammer, "洪水で止まった水車の軸から打ち直した。振り下ろした後に、大河の唸りが続く。"),
                Weapon(ItemId.ClinkerMaul, "鉱滓砕き", 60, 21, Element.Fire, WeaponKind.Hammer, "冷えた炉の底を割る鉄槌。柄についた焼け焦げは、炉を開けた数だけある。"),
                Weapon(ItemId.StoneMaul, "石割りの槌", 72, 25, Element.Neutral, WeaponKind.Hammer, "街道の石橋を架けた石工たちの道具。橋の下には同じ槌の跡が千も残る。"),
                Weapon(ItemId.ThunderHammer, "雷鳴の戦槌", 100, 35, Element.Light, WeaponKind.Hammer, "落雷で割れた鐘を鋳直した白金の戦槌。その一撃に、遠くの礼拝堂の鐘が応える。"),
                Weapon(ItemId.FurnaceRam, "炉門の破城槌", 122, 36, Element.Fire, WeaponKind.Hammer, "かつて炉門を閉ざした岩を砕いた。坑夫たちは今も頭を下げてこの槌の前を通る。"),
                Weapon(ItemId.IcefallMaul, "氷瀑の大槌", 165, 48, Element.Water, WeaponKind.Hammer, "滝が凍る一晩だけ、氷の奥に青い鉄が実る。打面の底でまだ水が動いている。"),
                Weapon(ItemId.BellsHammer, "緋鐘の大槌", 215, 56, Element.Fire, WeaponKind.Hammer, "初めて鋳た大鐘には、ひびが入っていた。槌に姿を変えてなお、街じゅうに響く。"),

                // Spear
                Weapon(ItemId.GateSpear, "門番の槍", 12, 6, Element.Light, WeaponKind.Spear, "朝日を真っ先に浴びる東門の槍。穂先が光ると、街のパン屋が戸を開ける。"),
                Weapon(ItemId.FoamSpear, "白波の手槍", 22, 8, Element.Water, WeaponKind.Spear, "引き潮に合わせて漁師が携える手槍。引き抜くと、穂先から白い泡がこぼれる。"),
                Weapon(ItemId.BoarSpear, "猪狩りの槍", 30, 10, Element.Neutral, WeaponKind.Spear, "穂元の横木でウリボアの突進を止める。古い柄には牙の跡が二つ並んでいる。"),
                Weapon(ItemId.LilyLance, "白百合の槍", 35, 11, Element.Light, WeaponKind.Spear, "聖堂の門に咲く百合と同じ白い穂先。巡礼の列が途切れるまで傾けてはならない。"),
                Weapon(ItemId.SwallowSpear, "飛燕の槍", 40, 13, Element.Wind, WeaponKind.Spear, "春の軒先をかすめ飛ぶ燕に学んだ槍術。返す穂先で、舞い落ちる羽を二度突く。"),
                Weapon(ItemId.SprayGaff, "飛沫の鉤槍", 47, 14, Element.Water, WeaponKind.Spear, "荒波の中で隣の舟を引き寄せる鉤槍。船乗りの手に合わせて柄は短い。"),
                Weapon(ItemId.WindsockSpear, "風見の槍", 54, 14, Element.Wind, WeaponKind.Spear, "街道の分かれ道に立てて風を読む槍。穂先の緑の布は、初代の帆車の帆だった。"),
                Weapon(ItemId.DuskLance, "宵闇の長槍", 78, 18, Element.Dark, WeaponKind.Spear, "日暮れの街道に現れる黒騎士の長槍。石畳を走る槍の影は、いつも馬より速い。"),
                Weapon(ItemId.CaravanLance, "赤砂の長槍", 115, 24, Element.Fire, WeaponKind.Spear, "砂嵐では隊商の先頭に掲げる。穂先を包む赤い火が、最後尾からも見える。"),
                Weapon(ItemId.SunrisePike, "朝焼けの長槍", 136, 30, Element.Light, WeaponKind.Spear, "見張りの槍が朝日を受けて光る。遠くの丘から羊飼いが鏡で光を返す。"),
                Weapon(ItemId.TideLance, "満潮の三叉槍", 160, 22, Element.Water, WeaponKind.Spear, "三つの穂先は沖の三つの岩礁をかたどる。満潮の夜だけ、潮の流れを押し返す。"),
                Weapon(ItemId.GalePike, "疾風の長槍", 180, 16, Element.Wind, WeaponKind.Spear, "帆車の横を駆ける護衛隊の得物。向かい風の強い日ほど、穂先はよく伸びる。"),

                // Staff
                Weapon(ItemId.SpringStaff, "泉の小杖", 8, 4, Element.Water, WeaponKind.Staff, "広場の泉に一晩浸した柳の杖。旅先で耳を当てると、噴水の音がする。"),
                Weapon(ItemId.SaplingStaff, "若木の杖", 20, 7, Element.Wind, WeaponKind.Staff, "森の外へ出た薬師が持ち歩く若木の杖。枝先は今も月樹の方へ伸び続けている。"),
                Weapon(ItemId.DrowsyRod, "夢見の杖", 34, 11, Element.Dark, WeaponKind.Staff, "眠れぬ子に、杖の先の蕾を数えさせる。最後まで数えた子は、まだ一人もいない。"),
                Weapon(ItemId.LamplighterStaff, "灯守の杖", 45, 14, Element.Fire, WeaponKind.Staff, "街灯をともすたび、杖の炎は小さくなる。最後のひと灯りは、灯守の帰り道のために。"),
                Weapon(ItemId.SundialStaff, "影踏みの杖", 52, 14, Element.Light, WeaponKind.Staff, "日時計の針を継いだ細い杖。石畳をとんと突けば、次の鐘までの時が分かる。"),
                Weapon(ItemId.ReefStaff, "珊瑚の杖", 58, 13, Element.Water, WeaponKind.Staff, "嵐の翌朝、灯台の扉に立てかけてあった。折れた細枝も、海に浸せばまた育つ。"),
                Weapon(ItemId.ChapelRod, "祈りの枝杖", 70, 15, Element.Light, WeaponKind.Staff, "礼拝堂の裏庭の、一本だけ花の咲く枝。小さな蕾には村人の祈りが詰まっている。"),
                Weapon(ItemId.StargazerStaff, "星詠みの杖", 86, 16, Element.Light, WeaponKind.Staff, "旅人ルカが星図の余白に描いた杖。先端の星は、持ち主の帰る街を指す。"),
                Weapon(ItemId.DeepReed, "海鳴りの杖", 105, 18, Element.Water, WeaponKind.Staff, "白い道の果てに流れ着いた流木。節の穴から、ときおり鯨の歌が漏れる。"),
                Weapon(ItemId.BeaconStaff, "潮読みの錫杖", 125, 21, Element.Water, WeaponKind.Staff, "杖の六つの輪は、潮が引く順に鳴る。最後の音が消えると灯台への道が現れる。"),
                Weapon(ItemId.Moonroot, "月樹の黒杖", 145, 16, Element.Dark, WeaponKind.Staff, "月樹の根を黒い蜜にひと冬漬け込んだ。闇にかざすと、枝先に小さな月が宿る。"),
                Weapon(ItemId.ZenithRod, "白昼の王笏", 175, 17, Element.Light, WeaponKind.Staff, "真昼に戴冠した女王が暦師に託した王笏。どの角度に立てても影を落とさない。"),

                // Armor
                Armor(ItemId.Robe, "水紋の法衣", 3, 1, Element.Water, "泉を渡る風の描いた波紋を織り込んだ。裾を絞ると、雨上がりの匂いがする。"),
                Armor(ItemId.Leather, "革鎧", 5, 3, Element.Neutral, "ハーレナの鞍職人が縫った軽い革鎧。胸の隠しポケットに、手紙が一通入る。"),
                Armor(ItemId.ScaleVest, "鉄片の胴衣", 9, 5, Element.Neutral, "小さな鉄片を革に縫いつけた。傷んだところだけ、どの街の鍛冶屋でも直せる。"),
                Armor(ItemId.SailVest, "帆布の軽鎧", 12, 4, Element.Wind, "帆車の競べで使い切った帆を再び縫う。縫い目はすべて、追い風の向きに沿う。"),
                Armor(ItemId.TideJacket, "水夫の上着", 14, 4, Element.Water, "海鳥の脂を染み込ませた丈夫な上着。袖を一振りすれば海水が玉になって転がる。"),
                Armor(ItemId.SnowJacket, "雪狩りの毛皮", 14, 6, Element.Water, "裏地に水鳥の綿毛を詰めた。夜通し湖を見張る渡し守の膝掛けにもなる。"),
                Armor(ItemId.Plate, "騎士の鎧", 15, 12, Element.Neutral, "胸当てには街の門をかたどった紋章。磨き込んだ銀の面に、守る人々の顔が映る。"),
                Armor(ItemId.CopperGuard, "赤銅の腹当て", 16, 9, Element.Fire, "赤銅を何度も叩いて薄く延ばした。新米の炉番が最初に自分の手で打つ品。"),
                Armor(ItemId.CompanyGuard, "旅団の胸当て", 18, 7, Element.Fire, "くぼみをひとつ、裏から叩き直した跡がある。古参の兵はそこを撫でてから、峠を越える。"),
                Armor(ItemId.IronBreastplate, "歩兵の胸甲", 21, 14, Element.Neutral, "街道警備の歩兵が着る胸甲。胸の刻印は配属された詰所の番号だ。"),
                Armor(ItemId.DewRobe, "夜露の法衣", 22, 4, Element.Dark, "月樹の花から採った糸で織った法衣。夜が深まるにつれ、星の刺繍が増えていく。"),
                Armor(ItemId.ReefCoat, "磯渡りの外套", 25, 8, Element.Water, "貝の油を塗った水先人の短い外套。海から上がると、水は玉になって転げ落ちる。"),
                Armor(ItemId.MorningMail, "朝露の鎖帷子", 30, 8, Element.Light, "巡礼者が朝の祈りのたびに一輪ずつ編んだ。細かな銀の輪に、朝露が宿る。"),
                Armor(ItemId.VigilCuirass, "衛士の儀礼鎧", 35, 10, Element.Light, "聖堂の衛士が祭日に着込む。胸の小さな輪は守り抜いた巡礼路の数。"),
                Armor(ItemId.FireApron, "炉番の胴着", 40, 25, Element.Fire, "幾重にも重ねた革に火山灰をすり込んだ。飛び散る火の粉を受けて、艶を増す。"),
                Armor(ItemId.SwiftMantle, "燕返しの外套", 45, 7, Element.Wind, "翻すと二つの裾が燕の尾のように開く。帆車の御者が競う日の正装。"),
                Armor(ItemId.DuneHide, "砂蜥蜴の胴鎧", 50, 8, Element.Fire, "砂漠の熱を逃がすよう、赤い鱗を少しずつ重ねた。砂を払うと、織り込んだ星図が現れる。"),
                Armor(ItemId.OwlCloak, "白梟の外套", 55, 8, Element.Wind, "裾を広げても羽音ひとつ立てない。雪をかぶった森で、梟だけが着る者を見つける。"),
                Armor(ItemId.PorcelainVest, "白磁の胸当て", 59, 12, Element.Light, "雲海の土を焼いた白い小札を連ねた。割れるたびに金で継ぎ、紋様が増えていく。"),
                Armor(ItemId.CinderMail, "火の粉の鎖鎧", 64, 18, Element.Fire, "小さな輪を二つずつ重ねた鎖鎧。肩に降る火の粉が隙間を縫って踊る。"),
                Armor(ItemId.ShadowCuirass, "影縫いの鎧", 75, 16, Element.Dark, "黒革を縫う針に、月の影を通して仕立てた。森を歩いても、葉擦れひとつ聞こえない。"),
                Armor(ItemId.SolarMail, "日輪の礼鎧", 80, 12, Element.Light, "暦が改まる朝にだけ磨かれる白金の鎧。最初の光を広場の鏡へと送り返す。"),
                Armor(ItemId.SteelHarness, "鋼鉄の全身鎧", 100, 40, Element.Neutral, "関節まで隙間なく覆う鋼の鎧。従者を頼む旅人のため、着付けの手順書がつく。"),
                Armor(ItemId.TideArmor, "青潮の鱗鎧", 110, 25, Element.Water, "銀青の小札を魚の鱗のように重ねた鎧。深く潜っても、継ぎ目に空気を抱いている。"),
                Armor(ItemId.CourierMail, "早駆けの胸甲", 130, 18, Element.Wind, "丘から丘へ文を運ぶ急使の胸当て。鎖の音で、帰りを待つ犬が顔を上げる。"),
                Armor(ItemId.RedDuneMail, "砂嵐の鱗鎧", 132, 32, Element.Fire, "赤い鱗を風下に向けて重ねた。砂嵐のあとでも、襟の中には砂一粒入らない。"),
                Armor(ItemId.WinterPlate, "冬湖の板金鎧", 140, 35, Element.Water, "春先の湖に走る氷の割れ目。あの線をまねて青い鋼板を継いだ。"),
                Armor(ItemId.BasaltPlate, "玄武岩の重鎧", 150, 35, Element.Dark, "峡谷の底の黒い岩を焼き固めた。真っ赤に熱しても内側はひんやり冷たい。"),
                Armor(ItemId.SanctumMail, "聖鐘の重鎧", 175, 42, Element.Light, "古い鐘を溶かして打ち直した鎧。正午の鐘が鳴ると、留め金がかすかに震える。"),
                Armor(ItemId.BellPlate, "熔鉄の重鎧", 180, 45, Element.Fire, "大鐘と同じ炉で、一晩かけて鋳た重鎧。歩くたび、胸の奥で低い音が鳴る。"),
                Armor(ItemId.GlacierPlate, "氷鏡の甲冑", 200, 55, Element.Water, "氷河の底から引き上げた青鉄の甲冑。胸を打つ槌音は、春に湖を走るひびの音に似る。"),
                Armor(ItemId.FirmamentMail, "蒼穹の聖鎧", 200, 32, Element.Light, "天球儀を支えた金属を薄く幾重にも重ねた。胸に映る空は雨の日も澄んでいる。"),

                // Accessory
                Accessory(ItemId.WoodRing, "木の指輪", 2, 1, Element.Neutral, AccessoryEffect.Defense, "街道の大樹から削り出した木の指輪。内側には、故郷へ続く道が刻んである。"),
                Accessory(ItemId.Feather, "風羽の飾り", 6, 1, Element.Wind, AccessoryEffect.Accuracy, "風車の丘で拾った渡り鳥の羽。矢羽の職人が一枚だけ手元に残した。"),
                Accessory(ItemId.SapphireCharm, "蒼玉の護符", 5, 1, Element.Water, AccessoryEffect.Faith, "巡礼者が泉の底に沈めて祈った護符。蒼い石を透かすと、水面の光が揺れている。"),
                Accessory(ItemId.FangBangle, "獣牙の腕輪", 3, 1, Element.Neutral, AccessoryEffect.Attack, "磨いた獣の牙を麻紐で結んだ。握り込んだときだけ手首に白い牙が並ぶ。"),
                Accessory(ItemId.RubyRing, "紅玉の指輪", 4, 2, Element.Fire, AccessoryEffect.Attack, "小さな紅玉の中で、火の粉がはぜる。鍛冶屋たちは炉を休める夜にこれをはめる。"),
                Accessory(ItemId.SilverChain, "銀鎖の首飾り", 8, 2, Element.Neutral, AccessoryEffect.Defense, "守りたい人の名を一文字ずつ刻む。いつしか鎖は、首を一周する長さになった。"),
                Accessory(ItemId.BriarRing, "黒茨の指輪", 7, 2, Element.Dark, AccessoryEffect.Attack, "夜市の裏で育つ茨を丸く編んだ。持ち主の指にだけ棘が触れない。"),
                Accessory(ItemId.LightCharm, "光のお守り", 5, 1, Element.Light, AccessoryEffect.Defense, "花売りのミナが白い花を押して作った。陽にかざすと、花びらの影まで白く輝く。"),
                Accessory(ItemId.CoalRing, "炭火の指輪", 8, 2, Element.Fire, AccessoryEffect.Attack, "見習いが初めて炉に灯した火を封じる。火が大きすぎた者は、冬場に重宝する。"),
                Accessory(ItemId.CitrineClasp, "黄玉の留め具", 7, 2, Element.Fire, AccessoryEffect.Defense, "水筒の口を縛る布に留める黄玉。隊商では一人前になった印でもある。"),
                Accessory(ItemId.ShellClasp, "巻貝の留め具", 7, 2, Element.Water, AccessoryEffect.Defense, "幼い水先人が初めての渡し賃で買う留め具。耳を当てると岸辺の笑い声がする。"),
                Accessory(ItemId.HunterPin, "狩人の胸飾り", 8, 2, Element.Neutral, AccessoryEffect.Accuracy, "獲物を見据える鷹を彫った真鍮の飾り。胸の動きで息の乱れを教えてくれる。"),
                Accessory(ItemId.PilgrimBell, "旅祈りの鈴", 8, 2, Element.Neutral, AccessoryEffect.Faith, "街道の祠を一つ越えるごとに鳴らす鈴。長い旅を経た鈴ほど音が澄む。"),
                Accessory(ItemId.FeatherPin, "渡り羽の留具", 10, 1, Element.Wind, AccessoryEffect.Accuracy, "翼を休めずに海を渡る鳥の羽飾り。風を読む御者は帽子の左にこれを留める。"),
                Accessory(ItemId.LightBand, "光条の腕輪", 11, 2, Element.Light, AccessoryEffect.Attack, "朝の光を集める細い切れ目がある。剣を天に掲げると、腕まで金に染まる。"),
                Accessory(ItemId.FalconEye, "砂鷹の耳飾り", 12, 1, Element.Wind, AccessoryEffect.Accuracy, "砂鷹が旋回する高さを測る飾り。風の向きで細い鎖が頬に触れる。"),
                Accessory(ItemId.ShadeBrooch, "月影の胸飾り", 13, 1, Element.Dark, AccessoryEffect.Defense, "月樹の葉を一枚だけ銀で覆った。夜道を歩く者の影にそっと二枚目の葉が重なる。"),
                Accessory(ItemId.ShellPendant, "潮騒の耳飾り", 12, 2, Element.Water, AccessoryEffect.Faith, "二枚貝を船乗りと待つ人で分け合う。離れた耳に、同じ波の音が届くように。"),
                Accessory(ItemId.PilotRing, "水先人の指輪", 16, 2, Element.Water, AccessoryEffect.Accuracy, "指を立てて水平線に石を重ねる。どれほど霧が深くても、浅瀬だけは青く映る。"),
                Accessory(ItemId.WindSeal, "風紋の腕輪", 12, 2, Element.Wind, AccessoryEffect.Attack, "一振りするたび、緑青の溝を風が走る。弓を射るような鋭い音が、その合図。"),
                Accessory(ItemId.BlossomRing, "花冠の指輪", 18, 3, Element.Light, AccessoryEffect.Faith, "花送りの白花を銀でかたどった指輪。祈るときだけ、かすかな花の香りが漂う。"),
                Accessory(ItemId.FoundrySeal, "鋳師の徽章", 20, 3, Element.Fire, AccessoryEffect.Defense, "鋳型を割る最後の一打を任された証し。託した親方の銘が裏に彫ってある。"),
                Accessory(ItemId.GustRing, "旋風の指輪", 20, 1, Element.Wind, AccessoryEffect.Attack, "なめらかな銀の輪が二重に重なる。風の吹く丘では、内側の輪だけが回り続ける。"),
                Accessory(ItemId.GateSeal, "聖門の徽章", 25, 2, Element.Light, AccessoryEffect.Defense, "聖門を閉ざす最後の一人に渡される。裏には夜明けまで守る家々が彫られている。"),
                Accessory(ItemId.NightPetal, "宵花の首飾り", 28, 2, Element.Dark, AccessoryEffect.Faith, "枯れる前に、花をひとつ黒い琥珀に封じる。夜の薬市に並ぶのは、一年に七つだけ。"),
                Accessory(ItemId.OasisVial, "泉守の小瓶", 26, 1, Element.Water, AccessoryEffect.Faith, "最初の井戸の水を一滴だけ封じた。喉が渇いたとき、泉の方へ傾くという。"),
                Accessory(ItemId.SunDial, "金環の日時計", 30, 1, Element.Light, AccessoryEffect.Faith, "手のひらに収まる聖都の日時計。正午の影が消えた時、裏側に一行の祈りが浮かぶ。"),
                Accessory(ItemId.TailwindMedal, "追い風の勲章", 36, 1, Element.Wind, AccessoryEffect.Defense, "横転した仲間を助けた御者に贈られた勲章。風が吹けば帆の紋が白く浮く。"),
                Accessory(ItemId.AnchorCharm, "青錨の腕飾り", 38, 2, Element.Water, AccessoryEffect.Attack, "大嵐を耐え抜いた錨の欠片。網を引く腕に深海の力が宿るという。"),
                Accessory(ItemId.HushRing, "静寂の指輪", 40, 2, Element.Dark, AccessoryEffect.Attack, "身につけると、指先の音だけが消え去る。薬師たちは眠る獣の爪を切るときに使う。"),
                Accessory(ItemId.GlacialBand, "湖心の腕輪", 50, 3, Element.Water, AccessoryEffect.Attack, "氷の張らない湖の真ん中で拾った水晶。漕ぎ手の腕の動きに合わせて、銀の魚影が走る。"),
                Accessory(ItemId.SalamanderBand, "火蜥蜴の腕輪", 55, 5, Element.Fire, AccessoryEffect.Attack, "赤砂の奥に棲む火蜥蜴の抜け殻を編んだ。腕から外しても一晩は熱を失わない。"),
                Accessory(ItemId.SunCrown, "天日の冠", 64, 4, Element.Light, AccessoryEffect.Faith, "日食の一瞬にだけ冠の内側に文字が現れる。読み解けた暦師はまだいない。"),
            }
        );

        public static readonly IReadOnlyList<ItemId> Weapons = Array.AsReadOnly(
            All.Where(item => item.Slot == EquipmentSlot.Weapon).Select(item => item.Id).ToArray()
        );
        static readonly Dictionary<ItemId, Gear> ById = All.ToDictionary(item => item.Id);

        // v1 inventories and character presets only identify a weapon family.
        public static ItemId Starter(WeaponKind kind) =>
            kind switch
            {
                WeaponKind.Sword => ItemId.ShortSword,
                WeaponKind.Knife => ItemId.WatchKnife,
                WeaponKind.Hammer => ItemId.SmithHammer,
                WeaponKind.Spear => ItemId.GateSpear,
                WeaponKind.Staff => ItemId.SpringStaff,
                _ => throw new ArgumentOutOfRangeException(nameof(kind)),
            };

        public static Gear Find(ItemId id) => ById.TryGetValue(id, out var item) ? item : null;
    }

    // Immutable snapshot shared by the shop preview and the entire duel.
    public sealed class Loadout
    {
        public readonly Gear Weapon,
            Armor,
            Accessory;
        public int Weight => Weapon.Weight + (Armor?.Weight ?? 0) + (Accessory?.Weight ?? 0);
        public Element AttackElement =>
            Weapon.Element == Element.Neutral
                ? Accessory?.Element ?? Element.Neutral
                : Weapon.Element;
        public Element DefenseElement => Armor?.Element ?? Element.Neutral;

        public Loadout(
            ItemId weapon = ItemId.ShortSword,
            ItemId armor = ItemId.None,
            ItemId accessory = ItemId.None
        )
        {
            Weapon = Resolve(weapon, EquipmentSlot.Weapon);
            Armor = Resolve(armor, EquipmentSlot.Armor);
            Accessory = Resolve(accessory, EquipmentSlot.Accessory);
        }

        Loadout(Gear weapon, Gear armor, Gear accessory)
        {
            Weapon = weapon;
            Armor = armor;
            Accessory = accessory;
        }

        public Loadout With(Gear item) =>
            item.Slot switch
            {
                EquipmentSlot.Weapon => new(item, Armor, Accessory),
                EquipmentSlot.Armor => new(Weapon, item, Accessory),
                EquipmentSlot.Accessory => new(Weapon, Armor, item),
                _ => throw new ArgumentException("Unknown equipment slot"),
            };

        static Gear Resolve(ItemId id, EquipmentSlot slot)
        {
            if (id == ItemId.None && slot != EquipmentSlot.Weapon)
                return null;
            var item = Gear.Find(id);
            return item?.Slot == slot ? item : throw new ArgumentException($"Invalid {slot}: {id}");
        }

        public ItemId Get(EquipmentSlot slot) => At(slot)?.Id ?? ItemId.None;

        // A unique equipment instance and its base catalog item can share an ID.
        public Gear At(EquipmentSlot slot) =>
            slot switch
            {
                EquipmentSlot.Weapon => Weapon,
                EquipmentSlot.Armor => Armor,
                EquipmentSlot.Accessory => Accessory,
                _ => throw new ArgumentOutOfRangeException(nameof(slot)),
            };

        public Loadout With(EquipmentSlot slot, ItemId id) =>
            slot switch
            {
                EquipmentSlot.Weapon => new(Resolve(id, slot), Armor, Accessory),
                EquipmentSlot.Armor => new(Weapon, Resolve(id, slot), Accessory),
                EquipmentSlot.Accessory => new(Weapon, Armor, Resolve(id, slot)),
                _ => throw new ArgumentOutOfRangeException(nameof(slot)),
            };
    }
}
