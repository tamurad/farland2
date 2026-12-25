using System;
using System.Collections;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    static void ExportInnCosts()
    {
        int max = 0;
        foreach (Job job in Enum.GetValues(typeof(Job)))
        {
            var stats = new PlayerStats(job, PlayerStats.ExpCap);
            max = Math.Max(max, stats.MaxHp - 1 + stats.MaxMp);
        }
        using var file = System.IO.File.CreateText("Logs/inn-cases.tsv");
        for (int dev = 0; dev <= 999; dev++)
        for (int missing = 0; missing <= max; missing++)
        {
            // Mirror the old game's Unity calculation separately from the portable Core.
            int legacy = missing == 0 ? 0 : 5;
            if (missing > 100)
            {
                float baseCost = (missing - 100) * 0.25f;
                float townFactor = 1f + dev / 1000f;
                legacy = Math.Max(5, Mathf.RoundToInt(baseCost * townFactor));
                if (dev >= 700)
                    legacy *= 6;
                else if (dev >= 300)
                    legacy *= 3;
            }
            int actual = Inn.Cost(missing / 2, missing - missing / 2, dev);
            if (actual != legacy)
                throw new Exception(
                    $"Incorrect fee at development {dev}, deficit {missing}: expected {legacy}, got {actual}"
                );
            file.WriteLine($"{missing}\t{dev}\t{legacy}");
        }
        Debug.Log($"Exported {1000 * (max + 1)} inn fees matching original Unity calculation");
    }

    static void CheckInnRules()
    {
        int development = TownLayout.Load(TownLayout.Start).development;
        if (
            development != 150
            || Inn.Cost(0, 0, development) != 0
            || Inn.Cost(0, 1, development) != 5
            || Inn.Cost(90, 10, 999) != 5
            || Inn.Cost(90, 11, 299) != 5
            || Inn.Cost(90, 11, 300) != 15
            || Inn.Cost(90, 11, 699) != 15
            || Inn.Cost(90, 11, 700) != 30
            || Inn.Cost(89, 50, development) != 11
            || Inn.Cost(120, 20, 300) != 39
            || Inn.Cost(120, 20, 700) != 102
            || Inn.Cost(122, 0, 0) != 6
            || Inn.Cost(126, 0, 0) != 6
        )
            throw new Exception("Inn price or development threshold changed");

        var old = TownInventory.Restore("{\"experience\":100,\"gold\":8}");
        if (old.CurrentHp != 96 || old.CurrentMp != 53 || old.Rest() != 0 || old.Gold != 8)
            throw new Exception("A full-health legacy save should not spend gold");
        var poor = TownInventory.Restore("{\"gold\":4,\"missingHp\":80,\"missingMp\":21}");
        if (poor.Rest() != 0 || poor.CurrentHp != 90 || poor.CurrentMp != 29 || poor.Gold != 4)
            throw new Exception("Camping should only recover HP");
        var camped = TownInventory.Restore(JsonUtility.ToJson(poor));
        if (camped.CurrentHp != 90 || camped.CurrentMp != 29 || camped.Gold != 4)
            throw new Exception("Camping changed after loading the save");
        var exact = TownInventory.Restore("{\"gold\":11,\"missingHp\":89,\"missingMp\":50}");
        if (
            exact.InnCost(development) != 11
            || exact.Rest() != 11
            || exact.CurrentHp != 90
            || exact.CurrentMp != 50
            || exact.Gold != 0
            || exact.Rest() != 0
        )
            throw new Exception("Exact payment or duplicate rest failed");
        var rescued = TownInventory.Restore("{\"missingHp\":9999,\"missingMp\":9999}");
        if (rescued.CurrentHp != 1 || rescued.CurrentMp != 0)
            throw new Exception("Invalid saved vitals were not bounded");
        CheckInnSaveRoundTrip(development);
        Debug.Log(
            "Inn fees, rounding, development tiers, camping, save migration and reload checks passed"
        );
    }

    static void CheckInnSaveRoundTrip(int development)
    {
        var bag = TownInventory.Restore("{\"experience\":90,\"missingHp\":20,\"missingMp\":10}");
        var slime = Opponent.Find(Species.Slime);
        var fight = new Duel(bag.Stats, bag.Equipment, slime, 2, bag.CurrentHp, bag.CurrentMp);
        fight.Resolve(Move.Slash);
        fight.Resolve(Move.Slash);
        bag.RecordResult(fight);
        bag.RecordResult(fight);
        var promoted = TownInventory.Restore(JsonUtility.ToJson(bag));
        if (
            promoted.Stats.Experience != 100
            || promoted.Gold != Countries.StartingGold + 16
            || promoted.CurrentHp != fight.Hero
            || promoted.CurrentMp != 40
            || promoted.InnCost(development) != 5
        )
            throw new Exception("Reload after promotion changed rewards, vitals or the inn price");

        promoted.Rest();
        var rested = TownInventory.Restore(JsonUtility.ToJson(promoted));
        if (
            rested.Gold != Countries.StartingGold + 11
            || rested.Treasury(MarketCatalog.Shared.Find(TownLayout.Start).owner) != 5
            || rested.CurrentHp != 96
            || rested.CurrentMp != 53
            || rested.InnCost(development) != 0
        )
            throw new Exception("Reload after resting changed payment or recovery");

        var loss = new Duel(rested.Stats, rested.Equipment, slime, 2, 1, 30);
        loss.Resolve(Move.Slash);
        rested.RecordResult(loss);
        var rescued = TownInventory.Restore(JsonUtility.ToJson(rested));
        if (
            rescued.Gold != Countries.StartingGold + 11
            || rescued.Stats.Experience != 100
            || rescued.CurrentHp != 1
            || rescued.CurrentMp != 30
            || rescued.InnCost(development) != 5
        )
            throw new Exception("Reload after defeat changed rewards, vitals or the inn price");
    }

    static IEnumerable CheckCamping()
    {
        var root = doc.rootVisualElement;
        // Spend the last 150 G at the armorer. The following escape leaves both HP and MP depleted.
        foreach (
            var key in new[]
            {
                "shop",
                "slotArmor",
                "item7",
                "buy",
                "item5",
                "buy",
                "toInventory",
                "equip",
                "back",
                "back",
            }
        )
        {
            Press(key);
            yield return null;
        }
        screen.ReplaySeed = 3;
        Press("depart");
        yield return null;
        StartFixedDuel();
        yield return null;
        foreach (var move in new[] { "slash", "slash", "strongBlow" })
        {
            Press(move);
            yield return null;
            Press("next");
            yield return null;
        }
        Press("flee");
        yield return null;
        Press("next");
        yield return null;
        CheckTownSummary();
        var button = root.Q<Button>("innMenu");
        if (
            screen.CurrentHp != 65
            || screen.CurrentMp != 42
            || root.Q<Label>("wallet").text != "0 G"
            || button.Q<Label>("commandTitle").text != "野宿"
            || button.Q<Label>("innPrice").text != "HPのみ"
        )
            throw new Exception("Camping was not offered after escape");
        Capture("camp");
        Press("innMenu");
        yield return null;
        CheckTownSummary();
        if (
            screen.CurrentHp != 102
            || screen.CurrentMp != 42
            || root.Q<Label>("wallet").text != "0 G"
            || !root.Q<Label>("townMessage").text.Contains("野宿")
        )
            throw new Exception("Camping did not recover HP only");
        Capture("camped");
        Press("inn");
        yield return null;
        if (screen.CurrentMp != 42 || !root.Q<Label>("townMessage").text.Contains("5 G"))
            throw new Exception("Free rest restored MP without sufficient funds");
        Debug.Log("Camping without gold after escape and MP carryover checks passed");
    }

    static IEnumerable CheckInnVisit(long gold, string entrance = "innMenu", bool capture = false)
    {
        var root = doc.rootVisualElement;
        var map = TownLayout.Load(TownLayout.Start);
        var stats = screen.Player;
        int cost = Inn.Cost(
            stats.MaxHp - screen.CurrentHp,
            stats.MaxMp - screen.CurrentMp,
            map.development
        );
        CheckTownSummary();
        var rest = root.Q<Button>("innMenu");
        if (
            cost < 5
            || !rest.enabledSelf
            || rest.Q<Label>("innPrice").text != $"{cost} G"
            || root.Q<Label>("wallet").text != $"{gold:N0} G"
            || !root.Q("inn").Q<Label>("shopSign").text.Contains($"{cost}G")
        )
            throw new Exception(
                $"Wrong inn price or balance before payment, expected {cost} G and {gold:N0} G"
            );
        if (capture)
        {
            Press("heroPortrait");
            yield return null;
            CheckStatusValues(map);
            Capture("injured");
            Press("back");
            yield return null;
            Capture("inn");
        }
        Press(entrance);
        yield return null;
        CheckTownSummary();
        if (
            screen.CurrentHp != stats.MaxHp
            || screen.CurrentMp != stats.MaxMp
            || root.Q<Label>("wallet").text != $"{gold - cost:N0} G"
            || rest.enabledSelf
            || !root.Q<Label>("townMessage").text.Contains($"−{cost} G")
        )
            throw new Exception($"Inn payment, refresh or restoration failed via {entrance}");
        if (capture)
        {
            Capture("rested");
            Press("inn");
            yield return null;
            if (root.Q<Label>("wallet").text != $"{gold - cost:N0} G")
                throw new Exception("Inn charged twice");
        }
        Debug.Log(
            $"Inn visit via {entrance}: {gold} - {cost} = {gold - cost}, HP {screen.CurrentHp}, MP {screen.CurrentMp}"
        );
    }
}
