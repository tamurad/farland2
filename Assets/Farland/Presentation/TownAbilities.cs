using System.Collections.Generic;
using System.Linq;
using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Farland.Presentation
{
    internal sealed partial class TownScreen
    {
        // A sword and a shield distinguish a command from an automatic defense.
        static void TechniqueEmblem(MeshGenerationContext ctx, bool strongBlow)
        {
            var rect = ctx.visualElement.contentRect;
            var p = ctx.painter2D;
            float scale = rect.width / 100f;
            Vector2 At(float x, float y) => rect.center + new Vector2(x, y) * scale;
            var gold = new Color(1f, .83f, .49f);
            var ice = new Color(.69f, .95f, 1f);
            var blue = new Color(.19f, .53f, .75f);
            var ink = new Color(.045f, .086f, .16f);
            void Shape(Color color, params Vector2[] points)
            {
                p.BeginPath();
                p.MoveTo(points[0]);
                for (int i = 1; i < points.Length; i++)
                    p.LineTo(points[i]);
                p.ClosePath();
                p.fillColor = color;
                p.Fill();
            }
            Shape(gold, At(0, -50), At(50, 0), At(0, 50), At(-50, 0));
            Shape(ink, At(0, -47), At(47, 0), At(0, 47), At(-47, 0));
            if (strongBlow)
            {
                Shape(gold, At(-23, 20), At(-9, 6), At(-6, 9), At(-20, 23));
                Shape(ice, At(-16, 5), At(9, -20), At(26, -26), At(20, -9), At(-5, 16));
                Shape(blue, At(-10, 10), At(26, -26), At(20, -9), At(-5, 16));
                Shape(gold, At(-27, -4), At(-13, 5), At(-5, 13), At(4, 27), At(-5, 23), At(-23, 5));
                Shape(
                    gold,
                    At(-15, -25),
                    At(-12, -17),
                    At(-4, -14),
                    At(-12, -11),
                    At(-15, -3),
                    At(-18, -11),
                    At(-26, -14),
                    At(-18, -17)
                );
            }
            else
            {
                Shape(
                    gold,
                    At(0, -30),
                    At(24, -17),
                    At(19, 11),
                    At(0, 32),
                    At(-19, 11),
                    At(-24, -17)
                );
                Shape(
                    blue,
                    At(0, -25),
                    At(19, -14),
                    At(15, 9),
                    At(0, 25),
                    At(-15, 9),
                    At(-19, -14)
                );
                Shape(new Color(.12f, .26f, .51f), At(0, -25), At(19, -14), At(15, 9), At(0, 25));
                Shape(
                    ice,
                    At(0, -18),
                    At(4, -5),
                    At(15, -1),
                    At(4, 3),
                    At(0, 17),
                    At(-4, 3),
                    At(-15, -1),
                    At(-4, -5)
                );
            }
        }

        // The two active effects are separate from the player's list of purchases.
        System.Action AbilitySlots(VisualElement parent, System.Action open)
        {
            var slots = Choice(parent, "abilitySlots", "", open);
            var effects = Box(slots, "activeAbilities");
            var main = Text(effects, "", "mainAbility");
            var sub = Text(effects, "", "subAbility");
            Text(slots, "サブ設定  ›", "editSub");
            void Draw()
            {
                var stats = bag.Stats;
                main.text = $"メイン　{stats.MainAbility.Name}　{EffectValue(stats.MainAbility)}";
                sub.text = stats.SubAbility is { } equipped
                    ? $"サブ　　{equipped.Name}　{EffectValue(equipped)}"
                    : "サブ　　未設定";
            }
            Draw();
            return Draw;
        }

        internal static string EffectValue(JobAbility effect)
        {
            if (effect.Root == JobAbility.Concentration)
                return $"MP最大{effect.Bonus}%減";
            if (effect.Root == JobAbility.FirstStrike)
                return $"先攻 {50 + effect.Bonus}%";
            if (effect.Root == JobAbility.Regen)
                return $"HP 0〜{effect.Bonus}%";
            if (effect.Root == JobAbility.Prayer)
                return $"MP 0〜{effect.Bonus}%";
            if (effect.Root == JobAbility.Experience)
                return $"+{effect.Bonus}%";
            return $"{effect.Bonus}%";
        }

        void OpenSubs(System.Action back, JobAbility acquired = null)
        {
            Show(false);
            AddToClassList("viewStatus");
            var scroll = new ScrollView(ScrollViewMode.Vertical)
            {
                name = "statusScroll",
                verticalScrollerVisibility = ScrollerVisibility.Hidden,
            };
            options.Add(scroll);
            scroll.contentContainer.style.flexGrow = 1;
            var book = Box(scroll, "abilityBook");
            book.AddToClassList("subBook");
            Text(book, "サブアビリティ", "statusTitle");
            Box(book, "statusRail").generateVisualContent += TownArt.Rail;
            var main = bag.Stats.MainAbility;
            Section(book, "メイン", bag.Stats.JobName + "　ジョブLv." + bag.Stats.Training.Level);
            Text(book, main.Name + "　" + main.Description, "fixedMain");
            var apprentice = bag.Stats.Foundation;
            var xp = apprentice.Highest(JobAbility.Experience);
            var offer = xp == null ? JobAbility.Experience : xp.Next;
            if (!apprentice.CanLearn(offer))
                offer = null;
            var selected = acquired ?? bag.EquippedSub;
            var rows = new List<(JobAbility ability, Button row, Label state)>();
            var foot = Box(options, "trainingFoot");
            var note = Text(foot, "", "jobNote");
            var actions = Box(foot, "statusActions");
            Choice(actions, "back", "戻る", back);
            var unset = Choice(actions, "removeSub", "外す", null);
            var equip = Choice(actions, "setSub", "サブに設定", null);
            unset.clicked += () => Apply(0);
            equip.clicked += () =>
            {
                if (selected == null)
                    return;
                if (selected != offer)
                    Apply(selected.Id);
                else if (bag.TryLearn(offer.Id))
                    OpenSubs(back, offer);
            };
            if (offer != null)
            {
                Section(book, "見習い戦士の熟練度", $"残り {apprentice.Available:N0} PT");
                AddSubRow(offer);
            }
            Section(book, "サブ", "習得済みから1つ選択");
            Text(book, "他職からも選べます。メインと同系統は対象外です。", "jobRule");

            foreach (var root in JobAbility.Roots)
            {
                if (root.Technique || root == main.Root)
                    continue;
                var highest = bag.Training(root.Profession).Highest(root);
                for (var choice = highest; choice != null; choice = choice.Previous)
                    AddSubRow(choice);
            }

            void AddSubRow(JobAbility ability)
            {
                if (ability != offer)
                    selected ??= ability;
                var row = Choice(
                    book,
                    ability == offer ? "learnApprenticeExp" : "sub" + ability.Id,
                    "",
                    () =>
                    {
                        selected = ability;
                        Refresh();
                    }
                );
                row.AddToClassList("abilityRow");
                row.AddToClassList("passiveRow");
                var info = Box(row, "techInfo");
                var title = Box(info, "techLine");
                Text(title, ability.Name, "abilityTitle");
                Text(
                    title,
                    ability == offer
                        ? "未習得"
                        : $"{PlayerStats.NameOf(ability.Profession)} Lv.{ability.Level}",
                    "techType"
                );
                Text(info, ability.Description, "techDescription");
                rows.Add((ability, row, Text(row, "", "abilityCost")));
            }
            if (rows.Count == (offer == null ? 0 : 1))
                Text(
                    book,
                    offer == null
                        ? "設定できるアビリティはまだありません。\n各職のメインを習得すると、転職後に使えます。"
                        : "設定できるアビリティはまだありません。\n見習い戦士の熟練度でEXPアップを習得できます。",
                    "subEmpty"
                );
            Refresh();

            void Apply(int id)
            {
                if (!bag.TryEquipSub(id))
                    return;
                Refresh();
            }
            void Refresh()
            {
                var current = bag.EquippedSub;
                foreach (var (ability, row, state) in rows)
                {
                    row.EnableInClassList("selected", ability == selected);
                    row.EnableInClassList("known", ability == current);
                    state.text =
                        ability == offer ? $"{ability.Cost} PT"
                        : ability == current ? "設定中"
                        : "";
                }
                bool learning = offer != null && selected == offer;
                equip.text = learning ? $"{offer.Cost} PTで習得" : "サブに設定";
                note.text =
                    learning ? $"見習い戦士の熟練度を{offer.Cost} PT使います。"
                    : current == null ? "現在のサブ　未設定"
                    : $"現在のサブ　{current.Name}";
                unset.SetEnabled(current != null);
                equip.SetEnabled(selected != null && selected != current);
            }
        }

        void OpenAbilities() => OpenAbilities(1, null);

        void OpenAbilities(int rank, JobAbility focus)
        {
            Show(false);
            AddToClassList("viewStatus");
            var scroll = new ScrollView(ScrollViewMode.Vertical)
            {
                name = "statusScroll",
                verticalScrollerVisibility = ScrollerVisibility.Hidden,
            };
            options.Add(scroll);
            scroll.contentContainer.style.flexGrow = 1;
            var page = Box(scroll, "trainingPage");
            var head = Box(page, "jobHead");
            Box(head, "jobPortrait").generateVisualContent += DrawHero;
            var profile = Box(head, "jobProfile");
            Text(profile, "アビリティ", "statusTitle");
            Box(profile, "statusRail").generateVisualContent += TownArt.Rail;
            Text(profile, bag.Stats.JobName, "jobName");
            var level = Text(profile, "", "jobLevel");
            var balance = Text(profile, "", "jobBalance");
            var book = Box(page, "abilityBook");
            var progress = Box(book, "jobProgress");
            var total = Text(progress, "", "jobTotal");
            var next = Text(progress, "", "jobNext");
            var fill = Box(Box(book, "jobTrack"), "jobFill");
            bool apprentice = bag.Stats.Profession == Job.Apprentice;
            var initial = bag.Stats;
            JobAbility selected = focus;
            var drawSlots = AbilitySlots(book, () => OpenSubs(() => OpenAbilities(rank, selected)));
            var tabs = Box(book, "masteryRanks");
            for (int i = 1; i <= JobRank.All.Count; i++)
            {
                int stage = i;
                var tab = Choice(
                    tabs,
                    "mastery" + i,
                    "Lv." + i,
                    () =>
                    {
                        if (stage == rank)
                            return;
                        var target = selected?.AtLevel(stage);
                        OpenAbilities(stage, target);
                    }
                );
                tab.AddToClassList("rankButton");
                tab.EnableInClassList("rankLocked", stage > initial.Training.Level);
                tab.EnableInClassList("selected", stage == rank);
            }
            string SkillPrice(JobSkill skill)
            {
                int cost = skill.ManaCost(bag.Stats);
                return cost > 0
                    ? $"{skill.Type}  MP {cost}  最大{bag.Stats.MaxMp / cost}回"
                    : $"{skill.Type}　消費なし";
            }
            var requirement = JobRank.All[rank - 1];
            string title = requirement.NameOf(initial.Profession);
            Text(
                book,
                rank > initial.Training.Level
                        ? $"{title}　累計{requirement.RequiredPoints:N0} PTで解放"
                    : rank > 1 ? $"{title}　同じ系統の下位技から順に習得"
                    : "ジョブPT（熟練度）を使って習得します。",
                "jobRule"
            );
            Label inherited = null;
            if (!apprentice)
                inherited = Text(book, "", "jobInherited");
            var rows = new List<(JobAbility ability, Button row, Label price)>();
            var skillPrices = new List<(JobSkill skill, Label label)>();
            var foot = Box(options, "trainingFoot");
            var feedback = Text(foot, "", "jobNote");
            var actions = Box(foot, "statusActions");
            Choice(actions, "back", "ステータスへ", OpenStatus);
            Choice(actions, "drill", "鍛錬", () => OpenDrill());
            var learn = Choice(actions, "learn", "", null);
            learn.clicked += () =>
            {
                bool learned = bag.TryLearn(selected.Id);
                // A newly equipped sub can change the displayed MP cost.
                if (learned)
                    foreach (var (skill, label) in skillPrices)
                        label.text = SkillPrice(skill);
                Refresh(learned);
            };

            void AddRows(bool techniques)
            {
                foreach (var root in JobAbility.Roots)
                {
                    var ability = root.AtLevel(rank);
                    if (
                        ability == null
                        || !initial.Offers(ability)
                        || ability.Technique != techniques
                    )
                        continue;
                    var row = Choice(
                        book,
                        "ability" + ability.Id,
                        "",
                        () =>
                        {
                            selected = ability;
                            Refresh(false);
                        }
                    );
                    row.AddToClassList("abilityRow");
                    if (apprentice && !ability.IsMain)
                    {
                        bool strongBlow = ability == JobAbility.StrongBlow;
                        row.AddToClassList("technique");
                        var emblem = Box(row, "techEmblem");
                        emblem.generateVisualContent += ctx => TechniqueEmblem(ctx, strongBlow);
                        var info = Box(row, "techInfo");
                        var line = Box(info, "techLine");
                        Text(line, ability.Name, "abilityTitle");
                        Text(
                            line,
                            strongBlow ? $"戦技　MP {bag.Stats.StrongBlowCost}" : "パッシブ",
                            "techType"
                        );
                        Text(
                            info,
                            strongBlow
                                ? $"初手から使える物理技（{CombatStats.StrikeBasePercent}%）。命中時{JobSkill.DoubleBlowRate}%で{JobSkill.DoubleBlowName}に派生。時々敵を弱体化。再使用は{Duel.StrongBlowCharges}ターン後。"
                                : ability.Description,
                            "techDescription"
                        );
                    }
                    else if (ability.Skill is { } skill)
                    {
                        var summary = Box(row, "techInfo");
                        var title = Box(summary, "techLine");
                        Text(title, ability.Name, "abilityTitle");
                        skillPrices.Add((skill, Text(title, SkillPrice(skill), "techType")));
                        if (ability.Previous != null)
                            Text(summary, $"前提　{ability.Previous.Name}", "previousAbility");
                        string description = skill.Description;
                        if (skill.PoisonRate > 0)
                            description += $" 基本付与率{skill.PoisonRate}%";
                        Text(summary, description, "techDescription");
                        row.AddToClassList("passiveRow");
                        row.AddToClassList("skillAbility");
                    }
                    else
                    {
                        var summary = Box(row, "techInfo");
                        var title = Box(summary, "techLine");
                        Text(title, ability.Name, "abilityTitle");
                        Text(title, ability.IsMain ? "転職後のサブ用" : "サブ用", "techType");
                        if (ability.Previous != null)
                            Text(summary, $"前提　{ability.Previous.Name}", "previousAbility");
                        Text(summary, ability.Description, "techDescription");
                        row.AddToClassList("passiveRow");
                    }
                    rows.Add((ability, row, Text(row, "", "abilityCost")));
                    if (
                        focus == null
                        && !initial.Training.Has(ability)
                        && (
                            selected == null
                            || (!initial.CanLearn(selected) && initial.CanLearn(ability))
                        )
                    )
                        selected = ability;
                }
            }

            if (apprentice)
            {
                AddRows(true);
                AddRows(false);
            }
            else
            {
                Section(book, "スキル", "習得した最上位の技を使用");
                AddRows(true);
                Section(book, "アビリティ", "メインはジョブLvで自動強化");
                AddRows(false);
            }
            if (!rows.Exists(r => r.ability == selected))
                selected = rows[0].ability;
            Refresh(false);

            void Refresh(bool acquired)
            {
                var player = bag.Stats;
                var stats = player.Training;
                level.text = $"ジョブLv. {stats.Level}";
                balance.text = $"熟練度　{stats.Available:N0} PT";
                drawSlots();
                if (inherited != null)
                    inherited.text = player.KnowsStrongBlow
                        ? player.Foundation.KnowsStrongBlow
                            ? "見習い戦士から引き継ぎ　強打"
                            : "強打　習得済み"
                        : "まず「強打」を習得してください。";
                total.text = $"累計　{stats.Earned:N0} PT";
                next.text =
                    stats.IsMaxLevel ? "ジョブLv上限"
                    : apprentice ? $"次のジョブLvまで {stats.ToNext} PT"
                    : $"{JobRank.All[stats.Level].NameOf(stats.Profession)}まで {stats.ToNext} PT";
                fill.style.width = Length.Percent(Growth.JobPercent(stats));
                foreach (var (ability, row, price) in rows)
                {
                    bool known = stats.Has(ability);
                    bool locked = !known && !player.Prerequisite(ability);
                    row.EnableInClassList("selected", selected == ability);
                    row.EnableInClassList("known", known);
                    row.EnableInClassList("locked", locked);
                    price.text =
                        known ? "習得済"
                        : locked
                            ? (
                                stats.Level < ability.Level ? $"Lv.{ability.Level}"
                                : !player.KnowsStrongBlow ? "要 強打"
                                : "前提あり"
                            ) + $"\n{ability.Cost} PT"
                        : $"{ability.Cost} PT";
                }
                learn.SetEnabled(player.CanLearn(selected));
                learn.text = stats.Has(selected) ? "習得済" : $"{selected.Cost} PTで習得";
                feedback.EnableInClassList("acquired", acquired);
                feedback.text = TrainingMessage(player, selected, acquired);
                if (rank == 1)
                    guide.Abilities(options, selected);
                else
                    guide.Hide();
            }
        }

        static string TrainingMessage(PlayerStats player, JobAbility selected, bool acquired)
        {
            var stats = player.Training;
            if (!stats.Has(selected))
            {
                if (selected.Level > stats.Level)
                    return $"ジョブLv.{selected.Level}まで あと{JobRank.All[selected.Level - 1].RequiredPoints - stats.Earned:N0} PT";
                if (
                    !player.KnowsStrongBlow
                    && player.Profession != Job.Apprentice
                    && selected.Skill != JobSkill.StrongBlow
                )
                    return "Lv.1の「強打」を先に習得してください。";
                if (selected.Previous is { } previous && !stats.Has(previous))
                    return $"先にLv.{previous.Level}の「{previous.Name}」を習得してください。";
                if (!stats.CanLearn(selected))
                    return $"「{selected.Name}」の習得まで あと{selected.Cost - stats.Available} PT";
                if (selected.IsMain)
                    return "メインは自動で発動。習得すると転職後もサブに設定できます。";
                if (!selected.Technique && player.SubAbility == null)
                    return "習得すると空いているサブ枠に設定されます。";
                return "PTを使ってもジョブLvと累計PTは変わりません。";
            }
            string message = acquired ? $"「{selected.Name}」を習得！　" : "";
            if (selected.Technique)
            {
                var best = stats.Highest(selected.Root);
                if (selected.Next is { } next && !stats.Has(next))
                    return message + $"次はLv.{next.Level}の「{next.Name}」です。";
                return message + $"戦闘では「{best.Name}」を使えます。";
            }
            return message
                + (
                    selected.IsMain ? "転職後にサブに設定できます。"
                    : player.SubAbility == selected ? "サブに設定中です。"
                    : "「サブ設定」から選ぶと有効になります。"
                );
        }
    }
}
