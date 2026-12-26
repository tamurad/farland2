using Farland.Core;
using UnityEngine.UIElements;

namespace Farland.Presentation
{
    internal sealed partial class TownScreen
    {
        void DrawHero(MeshGenerationContext ctx) => playerPortrait.Draw(ctx);

        void OpenIcons()
        {
            Show(false);
            AddToClassList("viewStatus");
            var panel = Box(options, "iconEditor");
            Text(panel, "アイコンと戦闘時の姿を変更", "panelTitle");
            var picker = new PortraitPicker(hero, bag.IconId);
            panel.Add(picker);
            var actions = Box(panel, "iconActions");
            Choice(actions, "cancelIcon", "キャンセル", OpenStatus);
            Choice(
                actions,
                "saveIcon",
                "変更する",
                () =>
                {
                    bag.ChangeIcon(picker.Selected);
                    playerPortrait = new PlayerPortrait(hero, bag.IconId);
                    menu.Q("portraitImage").MarkDirtyRepaint();
                    OpenStatus();
                }
            );
        }

        public System.Action OpenBestiary;

        internal void OpenStatus()
        {
            Show(false);
            AddToClassList("viewStatus");
            var stats = bag.Stats;
            var natural = stats.Natural;
            var caps = stats.Caps;
            var equipment = bag.Equipment;
            var combat = map.Preview(stats, equipment);

            // Keep navigation reachable even on short screens or with large safe-area insets.
            var scroll = new ScrollView(ScrollViewMode.Vertical)
            {
                name = "statusScroll",
                verticalScrollerVisibility = ScrollerVisibility.Hidden,
            };
            scroll.contentContainer.style.flexGrow = 1;
            options.Add(scroll);
            var page = Box(scroll, "statusPage");
            var head = Box(page, "statusHead");
            var avatar = Box(head, "statusPortrait");
            avatar.generateVisualContent += DrawHero;
            Choice(avatar, "changeIcon", "アイコン変更", OpenIcons);
            var profile = Box(head, "profile");
            Text(profile, "ステータス", "statusTitle");
            Box(profile, "statusRail").generateVisualContent += TownArt.Rail;
            Text(profile, HeroName, "statusName")
                .EnableInClassList("longName", HeroName.Length > 6);
            var nation = Box(profile, "statusNation");
            Heraldry.Crest(nation, bag.Allegiance, "statusShield");
            Text(
                nation,
                $"{bag.Allegiance.Name()}所属　{bag.PersonalElement.Name()}属性",
                "statusCountry"
            );
            Text(profile, $"Lv. {stats.Level}　{stats.JobName}", "statusJob");
            Text(
                profile,
                $"ジョブLv. {stats.Training.Level}　{stats.Training.Available} PT",
                "statusTraining"
            );
            Gauge(
                profile,
                "HP",
                $"{bag.CurrentHp} / {stats.MaxHp}",
                "statusHP",
                100f * bag.CurrentHp / stats.MaxHp,
                (natural.MaxHp, caps.MaxHp)
            );
            Gauge(
                profile,
                "MP",
                $"{bag.CurrentMp} / {stats.MaxMp}",
                "statusMP",
                100f * bag.CurrentMp / stats.MaxMp,
                (natural.MaxMp, caps.MaxMp)
            );
            Gauge(
                profile,
                "EXP",
                Growth.ExperienceText(stats),
                "statusExp",
                Growth.ExperiencePercent(stats)
            );

            var body = Box(page, "statusBody");
            string staff = equipment.Weapon.Kind == WeaponKind.Staff ? "杖は知力基準　" : "";
            Section(body, "能力値", $"{staff}括弧内は装備補正　{stats.Experience} EXP");
            var physical = Box(body, "physicalStats");
            Attribute(
                physical,
                "攻撃",
                combat.Attack,
                natural.Attack,
                caps.Attack,
                "power",
                combat.Attack - combat.BaseAttack
            );
            Attribute(
                physical,
                "防御",
                combat.Defense,
                natural.Defense,
                caps.Defense,
                "defense",
                combat.Defense - stats.Defense
            );
            Attribute(
                physical,
                "速さ",
                combat.Speed,
                natural.Speed,
                caps.Speed,
                "townSpeed",
                combat.Speed - stats.Speed
            );
            var mental = Box(body, "mentalStats");
            Attribute(
                mental,
                "知力",
                stats.Intelligence,
                natural.Intelligence,
                caps.Intelligence,
                "intelligence"
            );
            Attribute(
                mental,
                "信仰",
                combat.Faith,
                natural.Faith,
                caps.Faith,
                "faith",
                combat.Faith - stats.Faith
            );
            Attribute(mental, "神秘", stats.Mystery, natural.Mystery, caps.Mystery, "mystery");
            if (beforeLevelUp is PlayerStats before)
                LevelGains(
                    body,
                    new PlayerStats(
                        before.Profession,
                        before.Experience,
                        stats.Training,
                        stats.PersonalElement,
                        before.LevelOne,
                        stats.Foundation,
                        stats.Caps,
                        stats.SubAbility
                    ),
                    stats,
                    combat
                );

            AbilitySlots(body, () => OpenSubs(OpenStatus));
            Section(
                body,
                "装備",
                $"攻撃 {equipment.AttackElement.Name()}属性　防御 {equipment.DefenseElement.Name()}属性　総重量 {equipment.Weight}"
            );
            WornItem(body, EquipmentSlot.Weapon, equipment.Weapon);
            WornItem(body, EquipmentSlot.Armor, equipment.Armor);
            WornItem(body, EquipmentSlot.Accessory, equipment.Accessory);

            Section(
                body,
                $"{map.PreviewFoe.Name}との戦闘予測",
                $"対 {combat.RivalElement.Name()}属性　速さ {combat.RivalSpeed}　神秘 {combat.RivalMystery}"
            );
            var rates = Box(body, "statusRates");
            Metric(rates, "命中率", $"{combat.HitRate}%", "statusHit");
            Metric(rates, "会心率", $"{combat.CriticalRate}%");
            Metric(rates, "会心倍率", $"{combat.CriticalDamage}%");
            Metric(rates, "スキル倍率", $"{combat.SkillMultiplier}%", "statusSkill");
            var defenses = Box(body, "statusDefense");
            if (stats.ParryRate > 0)
                Metric(
                    defenses,
                    "回避 / パリィ",
                    $"{combat.DodgeRate}% / {stats.ParryRate}%",
                    "statusParry"
                );
            else
                Metric(defenses, "自動回避率", $"{combat.DodgeRate}%");
            if (JobChange.For(stats.Profession) is { HasJobSkills: true } career)
            {
                // Learned techniques, including Strong Blow kept from the apprentice.
                Metric(
                    defenses,
                    "習得スキル",
                    $"{stats.Techniques.Count} / {career.Skills.Count + 1} 種",
                    "special"
                );
                Metric(defenses, "MP軽減上限", $"{stats.ManaDiscount}%", "statusDiscount");
            }
            else
            {
                Metric(
                    defenses,
                    JobAbility.StrongBlow.Name,
                    stats.KnowsStrongBlow ? "物理" : "未習得",
                    "special"
                );
                Metric(
                    defenses,
                    "弱体付与率",
                    stats.KnowsStrongBlow ? $"{combat.StrongBlowDebuffRate}%" : "―",
                    "statusDebuff"
                );
            }
            Metric(
                defenses,
                "弱体を受ける率",
                $"{combat.HeavyDebuffRate}%",
                "statusVulnerability"
            );

            if (bag.Journey != null)
            {
                var book = Choice(body, "statusBestiary", "", () => OpenBestiary?.Invoke());
                Text(book, $"戦闘回数　{bag.Journey.battle_count:N0} 回", "battleCount");
                Text(book, bag.BestiaryReady ? "図鑑報酬あり　›" : "モンスター図鑑　›", "bookLink");
            }

            var actions = Box(options, "statusActions");
            actions.AddToClassList("profileActions");
            Choice(actions, "back", "広場に戻る", () => Home());
            Choice(actions, "changeJob", "転職", OpenJobChange)
                .EnableInClassList("available", bag.CanChangeJob);
            Choice(actions, "abilities", "アビリティ", () => OpenAbilities());
            Choice(actions, "drill", "鍛錬", () => OpenDrill());
            Choice(
                actions,
                "statusEquipment",
                "持ち物・装備",
                () => EnterShop(null, fromStatus: true)
            );
            guide.Status(options);
        }

        void LevelGains(
            VisualElement body,
            PlayerStats before,
            PlayerStats stats,
            CombatStats combat
        )
        {
            var row = Box(body, "levelGains");
            Text(row, "成長", "gainTitle");
            Growth.ForEach(
                before,
                stats,
                combat.Equipment,
                (title, delta) => Text(row, $"{title} +{delta}", "gain")
            );
        }

        static void Gauge(
            VisualElement parent,
            string title,
            string value,
            string id,
            float percent,
            (int value, int cap)? growth = null
        )
        {
            var row = Box(parent, "statusVital");
            Text(row, title, "gaugeTitle");
            if (growth is { } stat)
                StatCap(row, id, stat.value, stat.cap);
            Text(row, value, id);
            Box(Box(parent, "statusTrack"), id + "Fill").style.width = Length.Percent(percent);
        }

        static void Section(VisualElement parent, string title, string note)
        {
            var header = Box(parent, "statusSection");
            Text(header, title, "sectionTitle");
            Box(header, "sectionRule");
            Text(header, note, "sectionNote");
        }

        // Equipment and abilities can push the displayed value
        // past the growth cap. Only compare the underlying stat with its cap.
        static void Attribute(
            VisualElement parent,
            string title,
            int value,
            int natural,
            int cap,
            string id,
            int gearDelta = 0
        )
        {
            var cell = Box(parent, "attribute");
            cell.EnableInClassList("divided", parent.childCount > 1);
            var total = Box(cell, "attributeLine");
            Text(total, title, "attributeTitle");
            Text(total, value.ToString(), id);
            if (gearDelta != 0)
            {
                var delta = Text(total, $"({gearDelta:+0;-0})", id + "Gear");
                delta.AddToClassList("gearDelta");
                delta.EnableInClassList("penalty", gearDelta < 0);
            }
            var growth = Box(cell, "attributeGrowth");
            Text(growth, $"基礎 {natural}", id + "Base");
            StatCap(growth, id, natural, cap);
        }

        static void StatCap(VisualElement parent, string id, int natural, int cap)
        {
            var label = Text(parent, $"上限 {cap:N0}", id + "Cap");
            label.AddToClassList("statCap");
            label.EnableInClassList("full", natural >= cap);
        }

        void WornItem(VisualElement parent, EquipmentSlot slot, Gear item)
        {
            var row = Box(parent, "equipped" + slot);
            row.AddToClassList("wornItem");
            Text(
                row,
                slot == EquipmentSlot.Weapon && item != null ? item.Kind.Name() : slot.Name(),
                "equippedSlot"
            );
            var icon = Box(row, "equippedIcon");
            if (item != null)
                ItemIcon(icon, item, 50);
            var name = Text(row, item?.Name ?? "未装備", "equippedName");
            if (item == null)
            {
                name.AddToClassList("empty");
                return;
            }
            Text(row, item.Element.Name() + "属性", "equippedElement");
            Text(row, item.Effect(bag.PersonalElement), "equippedEffect")
                .EnableInClassList("matchingElement", item.Matches(bag.PersonalElement));
            Text(row, $"重さ {item.Weight}", "equippedWeight");
        }
    }

    internal static class Growth
    {
        public static string ExperienceText(PlayerStats stats) =>
            stats.IsMaxLevel ? "MAX" : $"{stats.LevelExp} / {PlayerStats.ExpPerLevel}";

        public static float JobPercent(JobProgress training)
        {
            int level = training.Level;
            if (level == JobRank.All.Count)
                return 100f;
            int start = JobRank.All[level - 1].RequiredPoints;
            return 100f * (training.Earned - start) / (JobRank.All[level].RequiredPoints - start);
        }

        public static float ExperiencePercent(PlayerStats stats) =>
            stats.IsMaxLevel ? 100f : 100f * stats.LevelExp / PlayerStats.ExpPerLevel;

        // Compare base attributes, so a staff or the speed floor cannot hide a gain.
        public static void ForEach(
            PlayerStats before,
            PlayerStats stats,
            Loadout equipment,
            System.Action<string, int> show
        )
        {
            void Gain(string title, int delta)
            {
                if (delta > 0)
                    show(title, delta);
            }
            Gain("HP", stats.MaxHp - before.MaxHp);
            Gain("MP", stats.MaxMp - before.MaxMp);
            Gain(
                equipment.Weapon.Kind == WeaponKind.Staff ? "基礎攻撃" : "攻撃",
                stats.Attack - before.Attack
            );
            Gain("防御", stats.Defense - before.Defense);
            int speedGain = stats.Speed - before.Speed;
            Gain(before.Speed - equipment.Weight < 1 ? "基礎速さ" : "速さ", speedGain);
            Gain("知力", stats.Intelligence - before.Intelligence);
            Gain("信仰", stats.Faith - before.Faith);
            Gain("神秘", stats.Mystery - before.Mystery);
        }
    }
}
