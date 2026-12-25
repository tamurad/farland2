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

        void OpenAbilities()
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
            var thresholds = JobRank.All.Skip(1).Select(rank => rank.RequiredPoints.ToString("N0"));
            Text(
                book,
                $"戦闘に勝つとジョブPTを獲得します。\n累計 {string.Join("・", thresholds)} PT で昇格します。",
                "jobRule"
            );
            bool apprentice = bag.Stats.Profession == Job.Apprentice;
            string SkillPrice(JobSkill skill)
            {
                int cost = skill.ManaCost(bag.Stats);
                return cost > 0
                    ? $"{skill.Type}  MP {cost}  最大{bag.Stats.MaxMp / cost}回"
                    : $"{skill.Type}　消費なし";
            }
            var initial = bag.Stats;
            var inherited = new List<string>();
            foreach (var ability in JobAbility.All)
                if (initial.Foundation.Has(ability))
                    inherited.Add(ability.Name);
            if (!apprentice)
                Text(
                    book,
                    inherited.Count > 0
                        ? $"見習い戦士から引き継ぎ　{string.Join("・", inherited)}"
                        : $"「{JobAbility.StrongBlow.Name}」を習得すると、ほかのスキルとアビリティを習得できます。",
                    "jobInherited"
                );
            var rows = new List<(JobAbility ability, Button row, Label price)>();
            var skillPrices = new List<(JobSkill skill, Label label)>();
            JobAbility selected = null;
            var foot = Box(options, "trainingFoot");
            var feedback = Text(foot, "", "jobNote");
            var actions = Box(foot, "statusActions");
            Choice(actions, "back", "ステータスへ", OpenStatus);
            Choice(actions, "drill", "鍛錬", () => OpenDrill());
            var learn = Choice(actions, "learn", "", null);
            learn.clicked += () =>
            {
                bool learned = bag.TryLearn(selected.Id);
                // Concentration lowers the MP shown for spells.
                if (learned)
                    foreach (var (skill, label) in skillPrices)
                        label.text = SkillPrice(skill);
                Refresh(learned);
            };

            void AddRows(bool techniques)
            {
                foreach (var ability in JobAbility.All)
                {
                    if (!initial.Offers(ability) || ability.Technique != techniques)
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
                    if (apprentice)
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
                        Text(summary, skill.Description, "techDescription");
                        row.AddToClassList("passiveRow");
                        row.AddToClassList("skillAbility");
                    }
                    else
                    {
                        var summary = Box(row, "techInfo");
                        var title = Box(summary, "techLine");
                        Text(title, ability.Name, "abilityTitle");
                        Text(summary, ability.Description, "techDescription");
                        row.AddToClassList("passiveRow");
                    }
                    rows.Add((ability, row, Text(row, "", "abilityCost")));
                    if (
                        !initial.Training.Has(ability)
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
                Section(book, "見習い戦士の技", "習得する技を選択");
                AddRows(true);
                AddRows(false);
            }
            else
            {
                Section(book, "スキル", "ジョブPTで習得。戦闘開始時から使用可能");
                AddRows(true);
                Section(book, "パッシブアビリティ", "習得後は自動で有効");
                AddRows(false);
            }
            selected ??= rows[0].ability;
            Refresh(false);

            void Refresh(bool acquired)
            {
                var player = bag.Stats;
                var stats = player.Training;
                level.text = $"ジョブLv. {stats.Level}";
                balance.text = $"所持　{stats.Available} PT";
                total.text = $"累計　{stats.Earned} PT";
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
                        : locked ? $"要 {JobAbility.StrongBlow.Name}"
                        : $"{ability.Cost} PT";
                }
                learn.SetEnabled(player.CanLearn(selected));
                learn.text = stats.Has(selected) ? "習得済" : $"{selected.Cost} PTで習得";
                feedback.EnableInClassList("acquired", acquired);
                feedback.text = TrainingMessage(player, selected, acquired);
                guide.Abilities(options, selected);
            }
        }

        static string TrainingMessage(PlayerStats player, JobAbility selected, bool acquired)
        {
            var stats = player.Training;
            if (!stats.Has(selected) && !player.Prerequisite(selected))
                return $"先に「{JobAbility.StrongBlow.Name}」を習得すると習得できます。";
            if (!stats.Has(selected))
                return stats.CanLearn(selected)
                    ? "PTを使ってもジョブLvと累計PTは変わりません。"
                    : $"「{selected.Name}」の習得まで あと{selected.Cost - stats.Available} PT";
            if (!acquired)
                return selected.Technique
                    ? $"「{selected.Name}」は戦闘開始時から使え、使用後は{Duel.StrongBlowCharges}ターンで再び使えます。"
                    : $"「{selected.Name}」の効果を適用中";
            string effect = selected.Technique
                ? "戦闘中に使えるようになりました。"
                : "戦闘中に自動で発動します。";
            return $"「{selected.Name}」を習得！　{effect}";
        }
    }
}
