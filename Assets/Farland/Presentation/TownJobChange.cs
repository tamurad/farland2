using System;
using System.Collections.Generic;
using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Farland.Presentation
{
    internal sealed partial class TownScreen
    {
        static readonly string[] statNames =
        {
            "HP",
            "MP",
            "攻撃",
            "防御",
            "速さ",
            "知力",
            "信仰",
            "神秘",
        };

        // The atlas follows menu order (priest before mage), independently of saved numeric IDs.
        internal static void Crest(VisualElement parent, JobChange career)
        {
            var crest = Box(parent, "careerCrest");
            if (career.Job == Job.Apprentice)
            {
                crest.generateVisualContent += ctx => TechniqueEmblem(ctx, true);
                return;
            }
            int i = career.Job switch
            {
                Job.Warrior => 0,
                Job.Thief => 1,
                Job.Priest => 2,
                _ => 3,
            };
            var image = Resources.Load<Texture2D>("Art/JobCrests");
            var crop = new Rect((i % 2) * .5f, (i / 2) * .5f, .5f, .5f);
            crest.generateVisualContent += ctx => TownArt.Portrait(ctx, image, crop);
        }

        void JobPage()
        {
            Show(false);
            AddToClassList("viewStatus");
            AddToClassList("viewCareer");
        }

        void OpenJobChange()
        {
            if (bag.CanChangeJob)
                bag.Complete(RecruitLesson.Career);
            var favorite = JobChange.Choices[0];
            if (favorite.Job == bag.Stats.Profession)
                favorite = JobChange.Choices[1];
            BrowseJobs(favorite);
        }

        void BrowseJobs(JobChange initial)
        {
            JobPage();
            var current = bag.Stats;
            var scroll = new ScrollView(ScrollViewMode.Vertical) { name = "statusScroll" };
            options.Add(scroll);
            scroll.contentContainer.style.flexGrow = 1;
            var book = Box(scroll, "careerBook");
            var left = Box(book, "careerChoice");
            var heading = Box(left, "careerHead");
            Text(heading, "転職", "careerTitle");
            Text(heading, $"現在　{current.JobName}　Lv. {current.Level}", "careerFrom");
            Box(left, "careerRail").generateVisualContent += TownArt.Rail;
            var goals = Box(left, "careerGoals");
            Requirement(
                goals,
                "キャラLv",
                current.Level,
                JobChange.MinimumLevel,
                bag.ToJobLevel,
                "EXP",
                "careerLevel"
            );
            Requirement(
                goals,
                "見習い戦士 ジョブLv",
                bag.Training(Job.Apprentice).Level,
                JobChange.MinimumApprenticeLevel,
                bag.ToJobUnlock,
                "PT",
                "careerApprentice"
            );
            var tabs = Box(left, "careerTabs");
            var advanced = Box(tabs, "advancedJobs");
            var buttons = new List<Button>();
            var details = Box(left, "careerDetails");
            var preview = Box(book, "careerPreview");
            var actions = Box(options, "statusActions");
            Choice(actions, "back", "ステータスへ", OpenStatus);
            var selected = initial;
            var decide = Choice(actions, "chooseJob", "", () => ConfirmCareer(selected));
            decide.SetEnabled(bag.CanChangeJob);
            foreach (var option in JobChange.Choices)
            {
                bool apprentice = option.Job == Job.Apprentice;
                var tab = Choice(
                    apprentice ? tabs : advanced,
                    "job" + (int)option.Job,
                    "",
                    () => Select(option)
                );
                tab.AddToClassList("careerTab");
                Crest(tab, option);
                var training = bag.Training(option.Job);
                tab.EnableInClassList("longName", training.Name.Length > 5);
                Text(tab, training.Name, "careerName");
                Text(tab, $"ジョブLv.{training.Level}", "careerRank");
                if (apprentice)
                    Text(tab, $"EXP {EffectValue(training.Main)}", "careerExp");
                buttons.Add(tab);
            }
            Select(initial);

            void Select(JobChange target)
            {
                selected = target;
                for (int i = 0; i < buttons.Count; i++)
                    buttons[i].EnableInClassList("chosen", JobChange.Choices[i] == target);
                decide.text =
                    bag.CanChangeJob
                        ? (
                            target.Job == current.Profession
                                ? "同じ職で鍛え直す"
                                : bag.Training(target.Job).Name + "に転職"
                        )
                    : !bag.JobsUnlocked ? "ジョブLv.2で解放"
                    : "Lv.50から転職可";
                details.Clear();
                Text(details, target.Specialty, "careerRole");
                Text(details, SkillSummary(target), "careerSkills");
                var main = bag.Training(target.Job).Main;
                string extra =
                    target.Job == Job.Thief ? "　サブ用　見切り"
                    : target.Job == Job.Priest ? "　サブ用　祈祷"
                    : "";
                Text(
                    details,
                    $"メイン　{main.Name}　{EffectValue(main)}{extra}",
                    "careerAbilities"
                );
                preview.Clear();
                StatTable(preview, current, target, null);
                Text(
                    preview,
                    current.IsMaxLevel
                        ? "Lv.100に到達。転職後はLv.1に戻ります。"
                        : "Lv.100に近いほど有利。序盤は早めの転職を。",
                    "careerAdvice"
                );
            }
        }

        string SkillSummary(JobChange job)
        {
            if (job.Job != Job.Apprentice)
                return "Lv.1の技　" + string.Join("　", Names(job));

            var progress = bag.Training(Job.Apprentice);
            string Price(JobAbility ability) =>
                progress.Has(ability) ? "習得済" : $"{ability.Cost} PT";
            return $"強打　{Price(JobAbility.StrongBlow)}　　パリィ（サブ）　{Price(JobAbility.Parry)}";
        }

        static IEnumerable<string> Names(JobChange job)
        {
            // Each skill with its price in job points, cheapest first as in the catalog.
            foreach (var ability in JobAbility.Roots)
                if (
                    ability.Profession == job.Job
                    && ability.Skill is { } skill
                    && skill != JobSkill.StrongBlow
                )
                    yield return $"<nobr>{skill.Name} {ability.Cost}PT</nobr>";
        }

        static void Requirement(
            VisualElement parent,
            string caption,
            int value,
            int required,
            int remaining,
            string unit,
            string id
        )
        {
            var pane = Box(parent, id);
            pane.AddToClassList("careerGoal");
            pane.EnableInClassList("met", remaining == 0);
            Text(pane, caption, "careerGoalName");
            var row = Box(pane, "careerGoalLine");
            Text(row, $"{value} / {required}", "careerRatio");
            Text(row, remaining == 0 ? "達成" : $"あと{remaining:N0} {unit}", "careerNeed");
            Box(Box(pane, "careerTrack"), "careerFill").style.width = Length.Percent(
                Math.Min(100, 100f * value / required)
            );
        }

        void StatTable(
            VisualElement parent,
            PlayerStats previous,
            JobChange target,
            JobChange.Transfer result
        )
        {
            bool predicting = result == null;
            bool projected = predicting && previous.Level < JobChange.MinimumLevel;
            int rank = bag.Training(target.Job).Level;
            var (low, high) = predicting ? target.Preview(previous, rank) : (result, result);
            var table = Box(parent, "careerTable");
            table.EnableInClassList("settled", !predicting);
            Row(
                "能力",
                projected ? $"Lv.{JobChange.MinimumLevel}時" : "転職前",
                predicting ? "引き継ぎ幅" : "引き継ぎ（率）",
                "職補正",
                predicting ? "Lv.1の範囲" : "転職後 Lv.1",
                "careerColumns"
            );
            bool capped = false;
            for (int i = 0; i < statNames.Length; i++)
            {
                var a = low.Parts[i];
                var b = high.Parts[i];
                capped |= b.Inherited + b.Bonus > b.Total;
                Row(
                    statNames[i],
                    a.Before.ToString(),
                    predicting
                        ? Range(a.Inherited, b.Inherited)
                        : $"{a.Inherited} ({a.Percent:0.#}%)",
                    a.Bonus > 0 ? "+" + a.Bonus : "―",
                    Range(a.Total, b.Total),
                    "careerStat" + i
                );
            }
            string note = predicting
                ? $"継承率38%〜2/3 ＋ 職補正（ジョブLv.{rank}）"
                : $"最低値を保証した引き継ぎ分に、ジョブLv.{rank}の職補正を加えました。";
            if (capped)
                note += predicting ? " ※上限適用" : " 上限を超えた分は反映されません。";
            Text(parent, note, "careerRule");

            static string Range(int lo, int hi) => lo == hi ? lo.ToString() : $"{lo}〜{hi}";

            void Row(
                string title,
                string before,
                string carry,
                string bonus,
                string next,
                string id
            )
            {
                var row = Box(table, id);
                row.AddToClassList("careerRow");
                row.EnableInClassList("alternate", table.childCount % 2 == 0);
                Text(row, title, "careerStat");
                Text(row, before, "careerBefore");
                Text(row, carry, "careerCarry");
                Text(row, bonus, "careerBonus");
                Text(row, next, "careerAfter");
            }
        }

        void ConfirmCareer(JobChange target)
        {
            if (!bag.CanChangeJob)
                return;
            var before = bag.Stats;
            JobPage();
            var sheet = Box(options, "careerDialog");
            Crest(sheet, target);
            string targetName = bag.Training(target.Job).Name;
            Text(sheet, $"{targetName}に転職しますか？", "careerPrompt");
            Text(sheet, $"キャラLv. {before.Level} → Lv. 1　　EXP → 0", "careerReset");
            Text(
                sheet,
                $"基礎能力ごとに引き継ぎ率を抽選し、転職先のジョブLv.{bag.Training(target.Job).Level}の職補正を加えます。HP・MPは全回復します。",
                "careerWarning"
            );
            Text(
                sheet,
                "装備と所持品、各職業のジョブLv・PT・習得した技は残ります。次の転職はキャラLv.50からです。",
                "careerWarning"
            );
            if (before.SubAbility is { } sub && sub.Root == JobAbility.MainOf(target.Job))
                Text(
                    sheet,
                    $"「{sub.Name}」は転職先のメインと同系統のため、サブから外れます。",
                    "careerWarning"
                );
            var actions = Box(options, "statusActions");
            Choice(actions, "cancelJob", "キャンセル", () => BrowseJobs(target));
            Button confirm = null;
            confirm = Choice(
                actions,
                "confirmJob",
                "転職する",
                () =>
                {
                    // The server draws the inheritance rates. Wait for them once.
                    confirm.SetEnabled(false);
                    bag.ChangeJob(
                        target.Job,
                        transfer =>
                        {
                            if (transfer == null)
                            {
                                if (options.Contains(confirm))
                                    confirm.SetEnabled(true);
                                return;
                            }
                            beforeLevelUp = null;
                            CareerResult(before, target, transfer);
                        }
                    );
                }
            );
        }

        void CareerResult(PlayerStats before, JobChange target, JobChange.Transfer transfer)
        {
            JobPage();
            var scroll = new ScrollView(ScrollViewMode.Vertical) { name = "statusScroll" };
            options.Add(scroll);
            scroll.contentContainer.style.flexGrow = 1;
            var book = Box(scroll, "careerBook");
            var left = Box(book, "careerSuccess");
            Crest(left, target);
            Text(left, bag.Stats.JobName + "に転職しました", "careerPrompt");
            Text(
                left,
                $"Lv. 1　 ジョブLv. {bag.Stats.Training.Level}　 HP・MP全回復",
                "careerRestored"
            );
            var right = Box(book, "careerPreview");
            StatTable(right, before, target, transfer);
            Text(right, SkillSummary(target), "careerSkills");
            var stats = bag.Stats;
            Text(
                right,
                target.Job == Job.Apprentice
                        ? $"メインの「{stats.MainAbility.Name}」で獲得EXPが{stats.ExperienceBonus}%増えます。見習い戦士の熟練度は残り{stats.Training.Available:N0} PTです。"
                    : stats.KnowsStrongBlow
                        ? $"見習い戦士の「{JobAbility.StrongBlow.Name}」はそのまま使えます。スキルはステータスの「アビリティ」でジョブPTを使って習得します。"
                    : $"まず「アビリティ」で「{JobAbility.StrongBlow.Name}」を{JobAbility.StrongBlow.Cost} PTで習得すると、ほかのスキルとアビリティを習得できます。",
                "careerAdvice"
            );
            var actions = Box(options, "statusActions");
            Choice(actions, "back", "ステータスへ", OpenStatus);
            Choice(actions, "careerHome", "広場に戻る", () => Home());
        }
    }
}
