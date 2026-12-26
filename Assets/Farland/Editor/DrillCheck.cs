using System;
using System.Collections;
using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    // The panel and the shared rules. The server's side is in Tests/PlayerData/drill.sql.
    static IEnumerable CheckDrill()
    {
        void Expect(bool ok, string what)
        {
            if (!ok)
                throw new Exception("Drill: " + what);
        }
        var high = new UnitStats(1490, 790, 199, 195, 190, 199, 199, 199);
        var capped = new PlayerStats(Job.Warrior, PlayerStats.ExpCap, levelOne: high);
        Expect(capped.Natural.Equals(JobChange.Limits), "levels pass the caps");
        Expect(new PlayerStats(Job.Warrior, 0, levelOne: high).Natural.Equals(high), "level one changed");
        Expect(Drill.Cost(new UnitStats(4999, 2500, 499, 500, 500, 499, 500, 500)) == 6546, "last cost");

        foreach (Job job in Enum.GetValues(typeof(Job)))
        {
            var once = Drill.Raise(JobChange.Limits, job);
            Expect(!once.Equals(JobChange.Limits) && Drill.Cost(once) == 100, $"{job}'s first drill");
        }

        string save =
            "{\"gold\":0,\"holdings\":[{\"item\":0,\"price\":50}],\"weapon\":0,\"armor\":-1,\"accessory\":-1,"
            + "\"currentTown\":\"Haarlen\",\"playerName\":\"旅人\",\"allegiance\":2,\"personalElement\":2,"
            + "\"treasuries\":[0,0,0],\"pendingLessons\":0,\"guideVersion\":5,\"profession\":1,\"experience\":9900,"
            + "\"missingHp\":100,\"training\":[{\"job\":1,\"earned\":250,\"learned\":0,\"recordedCosts\":true}],"
            + "\"careerStart\":{\"hp\":1490,\"mp\":790,\"attack\":199,\"defense\":195,\"speed\":190,"
            + "\"intelligence\":199,\"faith\":199,\"mystery\":199}}";
        foreach (var f in ReloadFromSnapshot(save))
            yield return f;
        var root = doc.rootVisualElement;
        foreach (var (w, h) in new[] { (720, 1280), (768, 1024), (1280, 720) })
        {
            Resize(w, h);
            Press("heroPortrait");
            for (int i = 0; i < 4; i++)
                yield return null;
            var enter = root.Q("drill").worldBound;
            var abilities = root.Q("abilities").worldBound;
            Expect(
                enter.xMin >= abilities.xMax && Mathf.Abs(enter.center.y - abilities.center.y) <= 1,
                $"drill must be next to abilities at {w}x{h}"
            );
            Expect(
                root.panel.Pick(enter.center) == root.Q<Button>("drill"),
                "drill is not tappable"
            );
            Expect(
                root.worldBound.Contains(enter.min)
                    && root.worldBound.Contains(enter.max - Vector2.one),
                $"entrance at {w}x{h}"
            );
            CheckStatusGrowth();
            Capture($"drill-entrance-{w}x{h}");
            Press("drill");
            for (int i = 0; i < 6; i++)
                yield return null;
            var button = root.Q("learn").worldBound;
            Expect(root.worldBound.Contains(button.min) && root.worldBound.Contains(button.max - Vector2.one), $"button at {w}x{h}");
            Capture($"drill-{w}x{h}");
            Press("back");
            yield return null;
            Expect(root.Q("statusPage") != null, "drill did not return to status");
            Press("abilities");
            yield return null;
            Expect(
                root.Q("drill") == null && root.Q("abilityBook") != null,
                "old drill link still present"
            );
            Press("back");
            yield return null;
            Press("back");
            yield return null;
        }
        Press("heroPortrait");
        yield return null;
        Press("drill");
        yield return null;
        Press("learn");
        yield return null;
        var bag = screen.ReplayInventory;
        Expect(bag.Caps.Equals(new UnitStats(1516, 805, 202, 201, 201, 200, 200, 200)), "gain");
        Expect(bag.Stats.Attack == 202 && bag.Stats.Training.Available == 150, "points");
        Expect(bag.CurrentHp == 1400 && bag.Stats.MaxHp == 1516, "a drill healed");
        Press("back");
        for (int i = 0; i < 4; i++)
            yield return null;
        Expect(
            root.Q<Label>("statusHPCap").text == "上限 1,516"
                && root.Q<Label>("statusMPCap").text == "上限 805"
                && root.Q<Label>("powerCap").text == "上限 202"
                && root.Q<Label>("powerBase").text == "基礎 202",
            "stale caps after a drill"
        );
        CheckStatusGrowth();
        Capture("drill-updated");
        Press("drill");
        yield return null;
        Press("learn");
        yield return null;
        Expect(
            bag.Stats.Training.Available == 50
                && !root.Q<Button>("learn").enabledSelf
                && !bag.TryDrill(),
            "drilled without points"
        );
        Expect(
            bag.Stats.Training.Win(1).Available == 51 && bag.Stats.Training.Level == 2,
            "points after a win"
        );
        foreach (var frame in CheckGearBreakdown())
            yield return frame;
        Debug.Log("Drill caps, cost, gain, points, status and equipment checks passed");
    }

    static IEnumerable CheckGearBreakdown()
    {
        // A staff uses INT, even though the Attack panel still tracks the base attack cap.
        // The starting town favors light and penalizes dark in battle only.
        foreach (var element in new[] { Element.Light, Element.Dark })
        {
            bool light = element == Element.Light;
            int charm = (int)(light ? ItemId.BlossomRing : ItemId.LightBand);
            var save =
                "{\"gold\":0,\"weapon\":27,\"armor\":48,\"accessory\":"
                + charm
                + ",\"holdings\":[{\"item\":27,\"price\":50},{\"item\":48,\"price\":50},{\"item\":"
                + charm
                + ",\"price\":50}],"
                + "\"currentTown\":\"Haarlen\",\"playerName\":\"リタ\",\"allegiance\":2,\"personalElement\":"
                + (int)element
                + ",\"pendingLessons\":0,\"guideVersion\":5,\"experience\":0"
                + (
                    light
                        ? ""
                        : ",\"caps\":{\"hp\":5000,\"mp\":2500,\"attack\":500,\"defense\":499,\"speed\":498,\"intelligence\":497,\"faith\":496,\"mystery\":495}"
                )
                + "}";
            foreach (var f in ReloadFromSnapshot(save))
                yield return f;
            var root = doc.rootVisualElement;
            var town = Farland.Presentation.TownLayout.Load(screen.CurrentTown);
            Press("heroPortrait");
            for (int i = 0; i < 4; i++)
                yield return null;
            CheckStatusValues(town);
            var stats = screen.Player;
            var gear = screen.Equipment;
            var battle = new CombatStats(
                stats,
                gear,
                town.PreviewFoe,
                terrain: town.TerrainFor(stats)
            );
            string Read(string id) => root.Q<Label>(id)?.text;
            if (
                battle.Terrain != (light ? 105 : 90)
                || town.Preview(stats, gear).Terrain != 100
                || Read("power") != (light ? "118" : "112")
                || Read("powerGear") != (light ? "(+103)" : "(+97)")
                || Read("defenseGear") != (light ? "(+36)" : "(+30)")
                || Read("faithGear") != (light ? "(+27)" : null)
                || Read("townSpeedGear") != "(-7)"
                || battle.Attack.ToString() == Read("power")
                || battle.Defense.ToString() == Read("defense")
            )
                throw new Exception(
                    $"Incorrect {element} preview: {Read("power")} {Read("powerGear")} {Read("defenseGear")} {Read("townSpeedGear")} {Read("faithGear")}"
                );
            Capture("status-staff-" + element);
        }
    }
}
