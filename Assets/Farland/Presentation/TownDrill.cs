using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Farland.Presentation
{
    // 鍛錬: the server computes the cost and the raised caps (supabase/migrations/*_drill.sql).
    public sealed partial class TownInventory
    {
        [SerializeField]
        StartingValues caps;
        public UnitStats Caps => caps.AsCaps;
        public int DrillCost => Drill.Cost(Caps);
        public bool DrillDone => Drill.Raise(Caps, profession).Equals(Caps);
        public bool CanDrill =>
            !Deployed && !DrillDone && Training(profession).Available >= DrillCost;

        public bool TryDrill()
        {
            if (!CanDrill)
                return false;
            // A higher maximum does not heal: keep the current HP and MP.
            int hp = CurrentHp,
                mp = CurrentMp;
            SetTraining(Training(profession).Pay(DrillCost));
            caps = new StartingValues(Drill.Raise(Caps, profession));
            missingHp = Stats.MaxHp - hp;
            missingMp = Stats.MaxMp - mp;
            Cloud?.Send("drill");
            Save();
            return true;
        }
    }

    internal sealed partial class TownScreen
    {
        internal void OpenDrill(bool drilled = false)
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
            var stats = bag.Stats;
            int points = stats.Training.Available,
                cost = bag.DrillCost;
            var profile = Box(head, "jobProfile");
            Text(profile, "鍛錬", "statusTitle");
            Box(profile, "statusRail").generateVisualContent += TownArt.Rail;
            Text(profile, stats.JobName, "jobName");
            Text(profile, $"所持　{points:N0} PT", "jobBalance");

            var book = Box(page, "abilityBook");
            Text(
                book,
                "今の職業のジョブPTで、得意な能力の上限を上げます。能力そのものは、レベル上げと転職で伸ばします。",
                "jobRule"
            );
            var now = stats.Natural;
            var caps = bag.Caps;
            var next = Drill.Raise(caps, stats.Profession);
            var header = Box(book, "drillRow");
            header.AddToClassList("drillHeader");
            Text(header, "能力", "drillName");
            Text(header, "現在", "drillNow");
            Text(header, "上限", "drillCap");
            Text(header, "鍛錬後", "drillNext");
            void Row(string title, int value, int cap, int raised, int highest)
            {
                var row = Box(book, "drillRow");
                row.EnableInClassList("raised", raised > cap);
                Text(row, title, "drillName");
                Text(row, $"{value:N0}", "drillNow").EnableInClassList("full", value >= cap);
                Text(row, $"{cap:N0}", "drillCap");
                Text(
                    row,
                    raised > cap ? $"{raised:N0}（+{raised - cap}）"
                        : cap >= highest ? "最大"
                        : "―",
                    "drillNext"
                );
            }
            var top = Drill.Highest;
            Row("HP", now.MaxHp, caps.MaxHp, next.MaxHp, top.MaxHp);
            Row("MP", now.MaxMp, caps.MaxMp, next.MaxMp, top.MaxMp);
            Row("攻撃", now.Attack, caps.Attack, next.Attack, top.Attack);
            Row("防御", now.Defense, caps.Defense, next.Defense, top.Defense);
            Row("速さ", now.Speed, caps.Speed, next.Speed, top.Speed);
            Row("知力", now.Intelligence, caps.Intelligence, next.Intelligence, top.Intelligence);
            Row("信仰", now.Faith, caps.Faith, next.Faith, top.Faith);
            Row("神秘", now.Mystery, caps.Mystery, next.Mystery, top.Mystery);

            var foot = Box(options, "trainingFoot");
            var note = Text(
                foot,
                bag.DrillDone ? "この職業で上げられる上限は、すべて最大です。"
                    : drilled ? "鍛錬しました。能力の上限が上がりました。"
                    : points < cost ? $"鍛錬まで あと{cost - points:N0} PT"
                    : "鍛錬するほど、次に必要なPTが増えます。",
                "jobNote"
            );
            note.EnableInClassList("acquired", drilled);
            var actions = Box(foot, "statusActions");
            Choice(actions, "back", "アビリティへ", OpenAbilities);
            var learn = Choice(
                actions,
                "learn",
                bag.DrillDone ? "最大" : $"{cost:N0} PTで鍛錬",
                () =>
                {
                    float offset = scroll.scrollOffset.y;
                    if (!bag.TryDrill())
                        return;
                    OpenDrill(true);
                    var opened = options.Q<ScrollView>("statusScroll");
                    opened.schedule.Execute(() => opened.scrollOffset = new Vector2(0, offset));
                }
            );
            learn.SetEnabled(bag.CanDrill);
        }
    }
}
