using System;
using System.Collections;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    static void CheckEncounterPool(FieldLayout field)
    {
        if (field == null || field.ValidationError() != null || field.monsters.Length != 10)
            throw new Exception("Haarlen field does not have ten valid encounters");
        int wins = 0,
            turns = 0;
        int[] counts = new int[12];
        // Every possible chest payout, including both endpoints, occurs once per cycle.
        for (int row = 0; row < 25001; row++)
        {
            var chest = field.Encounter(100 * row + 95);
            if (chest.Kind != Species.Mimic || chest.Gold != 25000 + row || chest.Experience != 100)
                throw new Exception("Mimic reward sequence mismatch at " + row);
        }
        if (
            field.Encounter(FieldLayout.SeedCount).Kind != Species.StarStag
            || field.Encounter(FieldLayout.SeedCount - FieldLayout.StagTickets).Gold != 50000
        )
            throw new Exception("Final field tickets changed");
        foreach (int badSeed in new[] { 0, -1, FieldLayout.SeedCount + 1, int.MaxValue })
        {
            try
            {
                field.Encounter(badSeed);
                throw new Exception("Invalid field seed accepted");
            }
            catch (ArgumentOutOfRangeException) { }
        }
        var gear = new Loadout();
        for (int i = 0; i < 10000; i++)
        {
            // Sample all 100 tickets in each of 100 equally spaced bands.
            int draw = (int)((2L * (i / 100) + 1) * (FieldLayout.SeedCount / 100) / 200);
            int seed = 1 + draw * 100 + i % 100;
            var foe = field.Encounter(seed);
            counts[(int)foe.Kind - 1]++;
            if (foe.Kind == Species.StarStag && (foe.Gold != 140 || foe.Experience != 1000))
                throw new Exception("Star stag reward must be 140 G + 1000 EXP");
            var duel = new Duel(default, gear, foe, seed);
            while (!duel.Finished && duel.Turn <= 20)
                duel.Resolve(Move.Slash);
            if (duel.Rival == 0)
                wins++;
            turns += duel.Turn - 1;
        }
        for (int i = 0; i < 10; i++)
            if (counts[i] != 940)
                throw new Exception("Uneven ordinary encounter tickets");
        // The drake, the mimic and the star stag should usually beat a fresh Lv.1 sword.
        if (counts[10] != 400 || counts[11] != 200 || wins < 7500 || wins > 8500)
            throw new Exception("Uneven starting encounters or difficulty drift");
        Debug.Log(
            $"Grassland checks passed: 9400 ordinary / 400 mimic / 200 star stag, {wins}/10000 wins with sword at Lv.1, {turns / 10000f:F2} turns"
        );
    }

    static IEnumerable CheckField(AudioSource music, bool film)
    {
        var map = TownLayout.Load(TownLayout.Start);
        var root = doc.rootVisualElement;
        string Value(string name) => root.Q<Label>(name).text;
        if (film)
        {
            recorder = new ReplayCapture("Logs/field-replay");
            for (int i = 0; i < 41; i++)
                yield return null;
        }
        Press("depart");
        yield return null;
        Capture("departure");
        if (film)
            for (int i = 0; i < 58; i++)
                yield return null;
        else
        {
            foreach (var (w, h) in new[] { (720, 1560), (768, 1024), (1280, 720), (720, 1280) })
            {
                Resize(w, h);
                for (int i = 0; i < 6; i++)
                    yield return null;
                Capture($"routes{w}x{h}");
            }
            Press("back");
            yield return null;
            CheckTownSummary();
            Press("depart");
            yield return null;
        }

        // The recording also demonstrates two independent draws of the same species.
        (Species kind, int seed)[] examples =
        {
            (Species.Slime, 2),
            (Species.Hare, 322122748),
            (Species.Fox, 1395865835),
            (Species.Bat, 751619355),
            (Species.Bat, 751620303),
            (Species.Boar, 1610619375),
            (Species.Bee, 966368832),
            (Species.Mushroom, 536871255),
            (Species.Wolf, 1825366091),
            (Species.Tortoise, 1181120838),
            (Species.Drake, 2040158077),
        };
        int battle = 0,
            tripGold = 300;
        Species previous = Species.Pursuer;
        int xp = 0,
            gold = 300;
        foreach (var (kind, seed) in examples)
        {
            if (!film && kind == previous)
                continue;
            previous = kind;
            // Return with the exact resources left after the mushroom, pay for a room and set out again.
            if (kind == Species.Wolf)
            {
                Press("next");
                yield return null;
                if (
                    screen.CurrentHp != (film ? 9 : 14)
                    || screen.CurrentMp != 38
                    || !Value("townMessage").Contains($"{gold - tripGold} G")
                )
                    throw new Exception("Returning before an inn visit reset HP or MP");
                Capture("field-before-inn");
                if (film)
                    for (int i = 0; i < 52; i++)
                        yield return null;
                foreach (var frame in CheckInnVisit(gold))
                    yield return frame;
                tripGold = gold -= 5;
                Capture("field-rested");
                if (film)
                    for (int i = 0; i < 51; i++)
                        yield return null;
                Press("depart");
                yield return null;
                if (film)
                    for (int i = 0; i < 21; i++)
                        yield return null;
            }
            var foe = map.field.Encounter(seed);
            screen.ReplaySeed = seed;
            Press(battle == 0 || kind == Species.Wolf ? "grassland" : "continue");
            for (int i = 0; i < 5; i++)
                yield return null;
            string key = "field-" + foe.Kind;
            Capture(key);
            CheckHUD(foe);
            if (
                foe.Kind != kind
                || !Value("rivalName").StartsWith(foe.Name)
                || Rival != $"{foe.MaxHp} / {foe.MaxHp}"
                || HP != $"{screen.CurrentHp} / {screen.Player.MaxHp}"
                || MP != $"{screen.CurrentMp} / {screen.Player.MaxMp}"
                || !music.isPlaying
                || music.clip != map.field.music
                || screen.TryEnterTown(TownLayout.Start)
                || !Value("round").Contains(map.field.title)
                || root.Q("continue").resolvedStyle.display != DisplayStyle.None
            )
                throw new Exception("Wrong field, enemy, music or HP: " + foe.Kind);
            if (battle == 0 && !film)
            {
                foreach (var (w, h) in new[] { (720, 1560), (768, 1024), (1280, 720), (720, 1280) })
                {
                    Resize(w, h);
                    for (int i = 0; i < 6; i++)
                        yield return null;
                    CheckHUD(foe);
                    Capture($"grassland{w}x{h}");
                }
            }
            if (film)
                for (int i = 0; i < (battle == 0 ? 44 : 19); i++)
                    yield return null;
            if (battle == 1)
            {
                Press("speed");
                yield return null;
            }
            var expected = new Duel(
                screen.Player,
                screen.Equipment,
                foe,
                seed,
                screen.CurrentHp,
                screen.CurrentMp
            );
            while (!expected.Finished)
            {
                var move = kind switch
                {
                    // Mirror the SQL replay: two attacks, then Strong Blow on turn 3.
                    Species.Tortoise or Species.Boar or Species.Drake
                        when expected.CanStrongBlow && expected.Turn >= 3 =>
                        Move.StrongBlow,
                    Species.Fox when expected.Danger => Move.Flee,
                    _ => Move.Slash,
                };
                expected.Resolve(move);
                Press(
                    move == Move.StrongBlow ? "strongBlow"
                    : move == Move.Flee ? "flee"
                    : "slash"
                );
                yield return null;
                screen.SendMessage("Play", Move.Slash);
                if (
                    film
                    || kind == Species.Slime
                    || expected.Turn == 2
                    || (kind is Species.Fox or Species.Wolf && expected.Turn == 4)
                )
                {
                    bool impact = false,
                        counter = false,
                        heavy = false;
                    while (arena.Active)
                    {
                        if (!impact && !arena.Action.Enemy && arena.Elapsed >= .025f)
                        {
                            if (
                                kind == Species.Slime
                                && expected.Finished
                                && (
                                    !arena.Action.Critical
                                    || arena.Action.Before != 24
                                    || arena.Action.Damage != 34
                                    || arena.Action.After != 0
                                    || Value("damagePopup") != "34"
                                    || Rival != "0 / 40"
                                )
                            )
                                throw new Exception("Expected 34 critical damage against 24 HP");
                            Capture(key + "-hit");
                            impact = true;
                        }
                        if (arena.Action.Enemy)
                        {
                            if (arena.Heavy && !heavy && arena.Time > .26f)
                            {
                                Capture(key + "-skill");
                                heavy = true;
                            }
                            if (!counter && arena.Elapsed >= .025f)
                            {
                                Capture(key + "-counter");
                                counter = true;
                            }
                        }
                        yield return null;
                    }
                }
                else
                {
                    Press("next");
                    yield return null;
                }
                if (
                    HP != $"{expected.Hero} / {screen.Player.MaxHp}"
                    || Rival != $"{expected.Rival} / {foe.MaxHp}"
                    || Value("rivalMp") != $"{expected.RivalMana} / {foe.Stats.MaxMp}"
                )
                    throw new Exception("Field combat mismatch: " + foe.Kind);
                if (!expected.Finished)
                    CheckCharge(expected.Charge, expected.Mana);
                if (film && !expected.Finished)
                    for (int i = 0; i < (expected.CanStrongBlow ? 24 : 7); i++)
                        yield return null;
            }
            for (int i = 0; i < 6; i++)
                yield return null;
            CheckRewards(foe);
            CheckBattleExperience();
            CheckRewardAudio(screen.Player.Level > expected.Player.Level);
            gold += foe.Gold;
            xp += expected.Player.BattleExperience(foe.Experience);
            if (
                expected.Rival != 0
                || screen.Player.Experience != xp
                || expected.Hero != screen.CurrentHp
                || expected.Mana != screen.CurrentMp
                || root.Q("continue").resolvedStyle.display != DisplayStyle.Flex
                || screen.ReplayInventory.Gold != gold
                || Value("rewardGold") != $"+{foe.Gold} G"
                || Value("rewardExp") != $"+{expected.Player.BattleExperience(foe.Experience)} EXP"
            )
                throw new Exception("Missing or duplicate encounter reward: " + foe.Kind);
            if (screen.Player.Level > expected.Player.Level)
            {
                for (int i = 0; i < 8; i++)
                    yield return null;
                CheckPromotion();
                Capture("field-promotion");
                if (film)
                {
                    for (int i = 0; i < 53; i++)
                        yield return null;
                }
                else
                {
                    foreach (
                        var (w, h) in new[] { (720, 1560), (768, 1024), (1280, 720), (720, 1280) }
                    )
                    {
                        Resize(w, h);
                        for (int i = 0; i < 7; i++)
                            yield return null;
                        CheckPromotion();
                        CheckRewards(foe);
                        Capture($"promotion{w}x{h}");
                    }
                }
            }
            if (battle == 0 || kind == Species.Drake)
                Capture(key + "-win");
            if (film)
                for (int i = 0; i < (kind == Species.Drake ? 42 : 19); i++)
                    yield return null;
            battle++;
        }
        Press("next");
        yield return null;
        CheckTownSummary();
        Capture("field-return");
        if (
            Value("wallet") != $"{gold:N0} G"
            || gold != (film ? 597 : 575)
            || screen.CurrentHp != 34
            || screen.CurrentMp != 27
            || screen.Player.Level != 2
            || screen.Player.Experience != (film ? 189 : 175)
            || !Value("townMessage").Contains($"{gold - tripGold} G")
            || music.clip != map.music
            || !music.isPlaying
        )
            throw new Exception(
                $"Streak totals, town BGM or return failed {screen.CurrentHp} / {screen.CurrentMp} / {screen.Player.Experience}, {gold} G"
            );
        if (film)
        {
            for (int i = 0; i < 49; i++)
                yield return null;
            recorder.Dispose();
            recorder = null;
        }
        Press("heroPortrait");
        yield return null;
        CheckStatusValues(map);
        Press("back");
        yield return null;
        if (!film)
        {
            foreach (var frame in CheckRecovery())
                yield return frame;
            foreach (var frame in CheckInnVisit(607, "inn"))
                yield return frame;
            foreach (var frame in CheckFleeScreen())
                yield return frame;
            foreach (var frame in CheckRandomEncounters())
                yield return frame;
            foreach (var frame in CheckFieldWeapons())
                yield return frame;
            foreach (var frame in CheckTownDestinations())
                yield return frame;
        }
        Press("depart");
        yield return null;
        if (doc.rootVisualElement.Q("bridge") != null)
            throw new Exception("Retired destination reappeared after returning from a field");
        Press("back");
        yield return null;
        Debug.Log("Grassland navigation, ten enemy battles, rewards and return checks passed");
    }

    static IEnumerable CheckRecovery()
    {
        var root = doc.rootVisualElement;
        Press("depart");
        yield return null;
        // Two consecutive slimes, then a legitimate loss to the drake at level two.
        for (int i = 0; i < 3; i++)
        {
            screen.ReplaySeed = i < 2 ? 2 : 2000000259;
            Press(i == 0 ? "grassland" : "continue");
            yield return null;
            if (
                HP != $"{34 - i * 4} / 96"
                || MP != "27 / 53"
                || Rival != (i < 2 ? "40 / 40" : "122 / 122")
            )
                throw new Exception("Repeated enemy reset the player's HP or MP");
            for (int turn = 0; turn < (i == 2 ? 4 : 2) && !HP.StartsWith("0 /"); turn++)
            {
                Press("slash");
                yield return null;
                Press("next");
                yield return null;
            }
        }
        if (HP != "0 / 96" || root.Q("continue").resolvedStyle.display != DisplayStyle.None)
            throw new Exception("Continued after field defeat");
        CheckNoRewards();
        Capture("field-defeat");
        Press("next");
        yield return null;
        CheckTownSummary();
        if (
            screen.Player.Experience != 197
            || root.Q<Label>("wallet").text != "607 G"
            || screen.CurrentHp != 1
            || screen.CurrentMp != 27
            || !root.Q<Label>("townMessage").text.Contains("2 勝")
        )
            throw new Exception(
                $"Loss changed earlier field rewards {screen.CurrentHp} / {screen.CurrentMp} / {screen.Player.Experience}"
            );
        Debug.Log("Repeated foe, defeat and preserved prior rewards checks passed");
    }

    static IEnumerable CheckRandomEncounters()
    {
        // Use the normal random draw with no editor replay override.
        var root = doc.rootVisualElement;
        screen.ReplaySeed = null;
        var gold = screen.ReplayInventory.Gold;
        int xp = screen.Player.Experience,
            trip = 0;
        var map = TownLayout.Load(screen.CurrentTown);
        var seen = new System.Collections.Generic.HashSet<Species>();
        Press("depart");
        yield return null;
        for (int i = 0; i < 20; i++)
        {
            Press(trip == 0 ? "grassland" : "continue");
            trip++;
            yield return null;
            string label = root.Q<Label>("rivalName").text;
            var foe = screen.CurrentFoe;
            if (
                foe == null
                || !label.StartsWith(foe.Name)
                || (foe.Kind == Species.Mimic && foe.Gold is < 25000 or > 50000)
                || Rival != $"{foe.MaxHp} / {foe.MaxHp}"
                || !root.Q<Label>("round").text.Contains($"第{trip}戦")
            )
                throw new Exception("Random encounter did not match the pool or battle number");
            seen.Add(foe.Kind);
            for (int turn = 0; turn < 24; turn++)
            {
                Press(root.Q<Button>("strongBlow").enabledSelf ? "strongBlow" : "slash");
                yield return null;
                Press("next");
                yield return null;
                if (Rival.StartsWith("0 /") || HP.StartsWith("0 /"))
                    break;
            }
            bool won = Rival.StartsWith("0 /");
            if (won)
            {
                xp += screen.ReplayStart.BattleExperience(foe.Experience);
                gold += foe.Gold;
            }
            if (screen.Player.Experience != xp)
                throw new Exception("Random encounter EXP mismatch");
            if (
                won
                && screen.CurrentHp > 48
                && screen.CurrentMp >= screen.Player.StrongBlowCost
                && i < 19
            )
                continue;
            Press("next");
            yield return null;
            int fee = Inn.Cost(
                screen.Player.MaxHp - screen.CurrentHp,
                screen.Player.MaxMp - screen.CurrentMp,
                map.development
            );
            if (fee > 0)
            {
                Press("innMenu");
                yield return null;
                gold -= fee;
            }
            trip = 0;
            if (i < 19)
            {
                Press("depart");
                yield return null;
            }
        }
        CheckTownSummary();
        if (root.Q<Label>("wallet").text != $"{gold:N0} G")
            throw new Exception("Random encounter gold mismatch");
        Debug.Log(
            $"Random encounters and reward checks passed: {seen.Count} distinct enemies over 20 battles"
        );
    }

    static IEnumerable CheckFieldWeapons()
    {
        // Compare the first hit against both a short and a flying target.
        foreach (
            var id in new[]
            {
                ItemId.ShortSword,
                ItemId.WatchKnife,
                ItemId.SmithHammer,
                ItemId.GateSpear,
                ItemId.SpringStaff,
            }
        )
        {
            if (screen.Equipment.Weapon.Id != id)
            {
                foreach (var frame in VisitSeller(id))
                    yield return frame;
                foreach (
                    string button in new[]
                    {
                        "shop",
                        "item" + (int)id,
                        "buy",
                        "toInventory",
                        "equip",
                        "back",
                        "back",
                    }
                )
                {
                    Press(button);
                    yield return null;
                }
            }
            if (screen.Equipment.Weapon.Id != id)
                throw new Exception("Did not equip " + id);
            Press("depart");
            yield return null;
            foreach (int seed in new[] { 16, 751619760 })
            {
                screen.ReplaySeed = seed;
                Press(seed == 16 ? "grassland" : "continue");
                yield return null;
                var foe = TownLayout.Load(TownLayout.Start).field.Encounter(seed);
                var expected = new Duel(
                    screen.Player,
                    screen.Equipment,
                    foe,
                    seed,
                    screen.CurrentHp,
                    screen.CurrentMp
                );
                expected.Resolve(Move.Slash);
                Press("slash");
                while (arena.Elapsed < .025f)
                    yield return null;
                Capture($"field-{id}-{foe.Kind}");
                Press("next");
                yield return null;
                if (Rival != $"{expected.Rival} / {foe.MaxHp}" || expected.Rival == foe.MaxHp)
                    throw new Exception("Weapon hit did not match the field opponent: " + id);
                for (int turn = 1; turn < 15 && !expected.Finished; turn++)
                {
                    var move = expected.CanStrongBlow ? Move.StrongBlow : Move.Slash;
                    expected.Resolve(move);
                    Press(move == Move.StrongBlow ? "strongBlow" : "slash");
                    yield return null;
                    Press("next");
                    yield return null;
                }
                if (
                    !Rival.StartsWith("0 /")
                    || screen.CurrentHp != expected.Hero
                    || screen.CurrentMp != expected.Mana
                )
                    throw new Exception("Field weapon test failed: " + id);
            }
            Press("next");
            yield return null;
        }
        Debug.Log("Five weapons against grounded and flying enemies checks passed");
    }

    static IEnumerable CheckTownDestinations()
    {
        var root = doc.rootVisualElement;
        int fields = 0;
        var origin = TownLayout.Load(TownLayout.Start);
        var sharedField = origin.field;
        var sharedMine = Array.Find(origin.additionalFields, f => f.routeId == "mine");
        screen.ReplaySeed = 16;
        foreach (string id in TownAssets.Ids())
        {
            foreach (var step in VisitTown(id))
                yield return step;
            yield return null;
            var map = TownLayout.Load(id);

            if (!map.field || map.field != sharedField || map.field.title != "そよ風の草原")
                throw new Exception("Missing common grassland for " + id);
            if (map.PreviewFoe.Kind != Species.Drake || !Array.Exists(map.field.monsters, k => k == map.PreviewFoe.Kind))
                throw new Exception("Status opponent missing from the grassland in " + id);
            if (!sharedMine || !Array.Exists(map.additionalFields, f => f == sharedMine))
                throw new Exception("Missing common mine for " + id);
            fields++;
            foreach (var destination in new[] { sharedField, sharedMine })
            {
                Press("depart");
                yield return null;
                var meadow = root.Q<Button>("grassland");
                if (
                    meadow.Q<Label>("routeName").text != map.field.title
                    || !meadow.Q<Label>("routeLevel").text.StartsWith("目安 Lv. 1〜20　")
                    || !meadow.Q<Label>("routeDetail").text.Contains("10〜30 EXP")
                )
                    throw new Exception("Wrong field for " + id);
                if (root.Q("bridge") != null)
                    throw new Exception("Retired route in " + id);
                Press(destination.routeId);
                yield return null;
                if (destination == sharedMine && !screen.ReplayInventory.Unlocked(sharedMine))
                {
                    if (
                        root.Q<Button>("acceptHunt") == null
                        || root.Q<Label>("huntTitle").text
                            != map.quests.Find(sharedMine.requiredQuest).title
                        || root.Q("town").resolvedStyle.display != DisplayStyle.Flex
                    )
                        throw new Exception("Locked mine did not open the tavern in " + id);
                    Press("back");
                    yield return null;
                    continue;
                }
                var foe = destination.Encounter(16);
                if (!root.Q<Label>("rivalName").text.StartsWith(foe.Name))
                    throw new Exception("Wrong destination from " + id);
                while (!Rival.StartsWith("0 /") && !HP.StartsWith("0 /"))
                {
                    Press("slash");
                    yield return null;
                    Press("next");
                    yield return null;
                }
                Press("next");
                yield return null;
                if (
                    screen.CurrentTown != id
                    || root.Q("town").resolvedStyle.display != DisplayStyle.Flex
                )
                    throw new Exception("Wrong home town on return from " + id);
            }
        }
        foreach (var step in VisitTown(TownLayout.Start))
            yield return step;
        yield return null;
        Debug.Log(
            $"Town destination checks passed: grassland and mine from {fields} towns"
        );
    }
}
