using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    // One regular encounter from every mine slot. Only the demonstration fixes
    // the order. The player and the verification run use FieldLayout.Encounter.
    static readonly int[] MineSeeds =
    {
        5979825,
        216619630,
        428006913,
        643131586,
        852276435,
        1078987017,
        1282152042,
        1659178936,
        1811442223,
        2096829828,
    };

    static void CheckMinePool(FieldLayout mine)
    {
        if (
            !mine
            || mine.ValidationError() != null
            || mine.monsters.Length != MineSeeds.Length
            || mine.jobPoints != 2
            || !mine.underground
            || !mine.music
            || mine.title != "蒼晶の坑道"
        )
            throw new Exception("Mine field definition is incomplete");
        var levelBoundary = new JobProgress(Job.Apprentice, 99, 16).Win(2);
        if (
            JobProgress.WinsFor(100, 2) != 50
            || JobProgress.WinsFor(3, 2) != 2
            || JobProgress.WinsFor(1, 2) != 1
            || levelBoundary.Level != 2
            || levelBoundary.Available != 91
            || levelBoundary.Earned != 101
            || new JobProgress(Job.Apprentice, int.MaxValue - 1, 16).Win(2).Earned != int.MaxValue
            || Opponent.Find(Species.Mimic).JobPoints != 1
            || Opponent.Find(Species.StarStag).JobPoints != 1
        )
            throw new Exception("Job point boundary or shared enemy reward drifted");
        var counts = new Dictionary<Species, int>();
        int wins = 0;
        for (int i = 0; i < 10000; i++)
        {
            int draw = (int)((2L * (i / 100) + 1) * (FieldLayout.SeedCount / 100) / 200);
            int seed = draw * 100 + i % 100 + 1;
            var foe = mine.Encounter(seed);
            counts.TryGetValue(foe.Kind, out var count);
            counts[foe.Kind] = count + 1;
            if (foe.JobPoints != 2)
                throw new Exception("Incorrect mine job points " + foe.Kind);
            if (foe.Special)
                continue;
            var d = new Duel(default, new Loadout(), foe, seed);
            while (!d.Finished && d.Turn <= 30)
                d.Resolve(Move.Slash);
            if (d.Rival == 0)
                wins++;
        }
        if (
            counts.Count != 12
            || counts[Species.Mimic] != 400
            || counts[Species.StarStag] != 200
            || mine.Encounter(FieldLayout.SeedCount - FieldLayout.StagTickets).Gold != 50000
            || mine.Encounter(FieldLayout.SeedCount).Experience != 1000
            || mine.Encounter(FieldLayout.SeedCount).Gold != 3368
            || wins > 470
        )
            throw new Exception("Mine specials or starting difficulty drifted");
        int gold = 0,
            exp = 0;
        for (int i = 0; i < MineSeeds.Length; i++)
        {
            var foe = mine.Encounter(MineSeeds[i]);
            if (
                (int)foe.Kind != i + 13
                || counts[foe.Kind] != 940
                || foe.Experience is < 30 or > 45
                || foe.Gold is < 435 or > 890
                || foe.MaxHp <= Opponent.Find(Species.Drake).MaxHp
                || foe.Stats.Attack <= Opponent.Find(Species.Drake).Stats.Attack
            )
                throw new Exception($"Wrong mine species, strength or reward at {i}: {foe.Name}");
            exp += foe.Experience;
            gold += foe.Gold;
        }
        if (exp != 373 || gold != 6735)
            throw new Exception("Mine reward totals drifted");
        Debug.Log(
            $"Mine pool checks passed: 9400 regular ({wins} wins with starting sword), 400 mimic, 200 stag, {gold} G / {exp} EXP"
        );
    }

    // The SQL model consumes these real Unity outcomes, including failed escape
    // and a mixture of normal, magic, charged and invalid attacks.
    static void ExportField(FieldLayout field)
    {
        using var rows = new StreamWriter($"Logs/{field.routeId}-cases.tsv");
        var seeds = new List<int>(MineSeeds)
        {
            95,
            100,
            FieldLayout.SeedCount - FieldLayout.StagTickets,
            FieldLayout.SeedCount,
        };
        for (int i = 0; i < field.monsters.Length; i++)
        {
            int step = FieldLayout.SeedCount / field.monsters.Length;
            seeds.Add(i * step + 1);
            seeds.Add((i + 1) * step - 6);
        }
        string[] sequences = { "S", "F", "FF", "SSN", "SSSS", "SSNS", "SSNSSN", "SSSSSSSS" };
        int n = 0;
        foreach (Job job in Enum.GetValues(typeof(Job)))
        foreach (int xp in field.routeId == "sanctuary"
            ? new[] { 0, 2400, 3400, 4400, 9900 }
            : new[] { 0, 500, 800, 1100, 9900 })
        foreach (
            var weapon in new[]
            {
                ItemId.ShortSword,
                ItemId.WatchKnife,
                ItemId.SmithHammer,
                ItemId.GateSpear,
                ItemId.SpringStaff,
                ItemId.SilverLongsword,
            }
        )
        {
            var player = ReplayProfile(job, xp);
            var gear =
                xp == 0
                    ? new Loadout(weapon)
                    : new Loadout(weapon, ItemId.ScaleVest, ItemId.WoodRing);
            foreach (int seed in seeds)
            {
                var foe = field.Encounter(seed);
                foreach (string moves in sequences)
                {
                    var expected = Verdict(new Duel(player, gear, foe, seed), moves);
                    rows.WriteLine(
                        $"{(int)job}\t{xp}\t{(int)weapon}\t{(int)gear.Get(EquipmentSlot.Armor)}\t{(int)gear.Get(EquipmentSlot.Accessory)}\t{seed}\t{(int)foe.Kind}\t{foe.Gold}\t{foe.Experience}\t{foe.JobPoints}\t{moves}\t{expected}"
                    );
                    n++;
                }
            }
        }
        Debug.Log($"Exported {n} {field.routeId} cases");
    }

    // Use the same seeds for all loadouts. Compare a full-health attempt against
    // each regular species and the gatekeeper. Do not count the two rare rolls.
    static void CheckFieldLevels(FieldLayout field, QuestCatalog.Hunt hunt)
    {
        var apprentice = new JobProgress(Job.Apprentice, JobAbility.StrongBlow.Cost, 0);
        if (!apprentice.TryLearn(JobAbility.StrongBlow.Id, out var trained))
            throw new Exception("Missing strong blow for difficulty test");
        var basic = new Loadout(ItemId.ShortSword);
        var outfitted = new Loadout(field.exampleWeapon, field.exampleArmor);
        const int trials = 1000;
        int count = field.monsters.Length;
        int draws = FieldLayout.SeedCount / FieldLayout.Tickets / count;
        var boss = hunt.Encounter();

        void Sample(int level, Loadout equipment, bool checkRegular, bool checkHunt)
        {
            int regular = 0,
                gate = 0;
            for (int slot = 0; slot <= count; slot++)
            for (int e = (int)Element.Fire; e <= (int)Element.Dark; e++)
            {
                var hero = new PlayerStats(
                    Job.Apprentice,
                    (level - 1) * PlayerStats.ExpPerLevel,
                    trained,
                    (Element)e
                );
                var rolls = new System.Random(48212 + slot * 39 + e);
                for (int i = 0; i < trials; i++)
                {
                    bool quest = slot == count;
                    int seed = quest
                        ? rolls.Next(1, FieldLayout.SeedCount + 1)
                        : 1
                            + FieldLayout.Tickets * rolls.Next(slot * draws, (slot + 1) * draws)
                            + rolls.Next(FieldLayout.OrdinaryTickets);
                    var fight = new Duel(
                        hero,
                        equipment,
                        quest ? boss : field.Encounter(seed),
                        seed
                    );
                    while (!fight.Finished && fight.Turn < 60)
                        fight.Resolve(fight.CanStrongBlow ? Move.StrongBlow : Move.Slash);
                    if (fight.Rival != 0)
                        continue;
                    if (quest)
                        gate++;
                    else
                        regular++;
                }
            }
            int perFoe = trials * ((int)Element.Dark - (int)Element.Fire + 1);
            Debug.Log(
                $"{field.routeId} level {level} {equipment.Weapon.Name} {equipment.Armor?.Name}: regular {regular}/{count * perFoe}, hunt {gate}/{perFoe}"
            );
            if (
                (checkRegular && regular < count * perFoe * .9) || (checkHunt && gate < perFoe * .9)
            )
                throw new Exception(
                    $"Recommended level {level} does not match full-health encounters"
                );
        }

        if (field.routeId == "mine")
            Sample(8, basic, false, false);
        Sample(field.recommendedMinLevel, basic, true, false);
        Sample(hunt.starterLevel, basic, false, true);
        Sample(field.equippedLevel, outfitted, true, true);
    }

    static IEnumerable CheckMine(AudioSource music, bool film)
    {
        var map = TownLayout.Load(TownLayout.Start);
        var mine = Array.Find(map.additionalFields, f => f.routeId == "mine");
        WithFullRules(() =>
        {
            CheckMinePool(mine);
            if (film)
                return;
            CheckFieldLevels(mine, map.quests.Find(mine.requiredQuest));
            ExportField(mine);
        });
        var root = doc.rootVisualElement;
        var bag = screen.ReplayInventory;
        // Set up a level 9 fighter, then buy and equip actual stock using the town rules.
        JsonUtility.FromJsonOverwrite(
            "{\"clearedHunts\":[\"blackhorn\"],\"gold\":1670,\"experience\":800,\"training\":[{\"job\":0,\"earned\":50,\"learned\":16,\"recordedCosts\":true}]}",
            bag
        );
        foreach (var item in new[] { ItemId.SilverLongsword, ItemId.ScaleVest, ItemId.WoodRing })
            if (!bag.TryBuy(map, "storefront", item) || !bag.TryEquip(Gear.Find(item).Slot, item))
                throw new Exception("Could not equip " + item);
        if (!screen.TryEnterTown(map.name) || bag.Gold != 300)
            throw new Exception("Wrong mine demonstration balance");
        IEnumerable Hold(int frames)
        {
            for (int i = 0; i < (film ? frames : 6); i++)
                yield return null;
        }
        foreach (var f in Hold(20))
            yield return f;
        if (film)
            recorder = new ReplayCapture("Logs/mine-replay");
        foreach (var f in Hold(32))
            yield return f;
        var gold = bag.Gold;
        int xp = screen.Player.Experience;
        int job = screen.Player.Training.Earned;
        int streak = 0;
        for (int i = 0; i < MineSeeds.Length; i++)
        {
            bool start = streak == 0;
            if (start)
            {
                Press("depart");
                foreach (
                    var f in WorldViews(
                        film,
                        "mine-departure",
                        i == 0 ? 79 : 30,
                        shot =>
                        {
                            var route = root.Q<Button>("mine");
                            foreach (var id in new[] { "grassland", "mine", "sanctuary" })
                            {
                                var card = root.Q<Button>(id);
                                var name = card.Q<Label>("routeName");
                                var detail = card.Q<Label>("routeDetail");
                                if (
                                    name.worldBound.xMax + 10 > detail.worldBound.xMin
                                    || detail.worldBound.xMax > card.worldBound.xMax - 5
                                    || name.isElided
                                    || detail.isElided
                                )
                                    throw new Exception(
                                        "Field name and reward labels collide: " + id + " " + shot
                                    );
                            }
                            if (
                                route.ClassListContains("locked")
                                || route.Q<Label>("routeName").text != mine.title
                                || !route
                                    .Q<Label>("routeLevel")
                                    .text.StartsWith("初期装備 Lv. 20〜　")
                                || route.Q<Label>("routeGear").text
                                    != "白花の剣＋歩兵の胸甲なら Lv. 10〜"
                                || route
                                    .Q("routeGear")
                                    .worldBound.Overlaps(route.Q("routeLegend").worldBound)
                                || route
                                    .Q("routeGear")
                                    .worldBound.Overlaps(route.Q("routeLevel").worldBound)
                                || route.Q<Label>("routeGear").isElided
                                || !route.Q<Label>("routeDetail").text.Contains("30〜45 EXP")
                                || !route.Q<Label>("routeDetail").text.Contains("435〜890 G")
                                || !route.Q<Label>("routeDetail").text.Contains("ジョブPT +2")
                                || route.worldBound.Overlaps(root.Q("grassland").worldBound)
                                || root.Q("bridge") != null
                                || route.panel.Pick(route.worldBound.center) != route
                            )
                                throw new Exception("Mine route layout: " + shot);
                        },
                        "mine",
                        "grassland",
                        "back"
                    )
                )
                    yield return f;
            }
            int seed = MineSeeds[i];
            screen.ReplaySeed = seed;
            Press(start ? "mine" : "continue");
            foreach (var f in Hold(i == 0 ? 50 : 29))
                yield return f;
            var foe = mine.Encounter(seed);
            var key = "mine-" + foe.Kind;
            CheckHUD(foe);
            if (
                screen.CurrentFoe.Kind != foe.Kind
                || music.clip != mine.music
                || !music.isPlaying
                || !root.Q<Label>("round").text.Contains($"{mine.title}　第{streak + 1}戦")
                || !root.Q<Label>("rivalName").text.StartsWith(foe.Name)
            )
                throw new Exception("Mine battle mismatch: " + foe.Name);
            Capture(key);
            if (!film && i == 9)
                foreach (
                    var f in WorldViews(
                        false,
                        key,
                        0,
                        shot => CheckHUD(foe),
                        "round",
                        "rivalName",
                        "slash",
                        "flee"
                    )
                )
                    yield return f;
            if (i == 0)
                Press("speed");
            var duel = new Duel(
                screen.Player,
                screen.Equipment,
                foe,
                seed,
                screen.CurrentHp,
                screen.CurrentMp
            );
            while (!duel.Finished)
            {
                var move = duel.CanStrongBlow ? Move.StrongBlow : Move.Slash;
                duel.Resolve(move);
                Press(move == Move.StrongBlow ? "strongBlow" : "slash");
                yield return null;
                bool struck = false;
                while (arena.Active)
                {
                    if (!struck && arena.Action.Enemy && arena.Elapsed > .015f)
                    {
                        Capture(key + (arena.Heavy ? "-skill" : "-counter"));
                        struck = true;
                    }
                    yield return null;
                }
                foreach (var f in Hold(6))
                    yield return f;
            }
            gold += foe.Gold;
            xp += screen.ReplayStart.BattleExperience(foe.Experience);
            job += 2;
            if (
                duel.Rival != 0
                || bag.Gold != gold
                || screen.Player.Experience != xp
                || screen.Player.Training.Earned != job
                || screen.CurrentHp != duel.Hero
                || screen.CurrentMp != duel.Mana
                || root.Q("continue").resolvedStyle.display != DisplayStyle.Flex
            )
                throw new Exception(
                    $"Mine victory mismatch {foe.Name} {duel.Hero}/{duel.Mana} {bag.Gold}/{gold} {screen.Player.Experience}/{xp}"
                );
            CheckRewards(foe);
            CheckBattleExperience();
            Capture(key + "-win");
            foreach (var f in Hold(i == 9 ? 63 : 31))
                yield return f;
            streak++;
            if (
                i + 1 < MineSeeds.Length
                && screen.CurrentMp >= screen.Player.StrongBlowCost
                && screen.CurrentHp > screen.Player.MaxHp / 3
            )
                continue;
            Press("next");
            foreach (var f in Hold(50))
                yield return f;
            CheckTownSummary();
            if (
                screen.CurrentTown != map.name
                || music.clip != map.music
                || !root.Q<Label>("townMessage")
                    .text.Contains(streak == 1 ? "勝利！" : $"{streak} 勝")
            )
                throw new Exception(
                    $"Wrong return after {streak} wins in the mine: {root.Q<Label>("townMessage").text}"
                );
            streak = 0;
            Capture(i + 1 < MineSeeds.Length ? "mine-inn" : "mine-return");
            if (i + 1 < MineSeeds.Length)
            {
                var fee = bag.InnCost(map.development);
                foreach (var f in CheckInnVisit(gold))
                    yield return f;
                gold -= fee;
                foreach (var f in Hold(35))
                    yield return f;
            }
        }
        if (film)
        {
            recorder.Dispose();
            recorder = null;
        }
        Debug.Log(
            $"Mine checks passed: 10 enemies, {gold} G balance, {xp} EXP, {job} job points, left {screen.CurrentHp}/{screen.CurrentMp}"
        );
        if (film)
            yield break;
        foreach (var f in CheckInnVisit(gold))
            yield return f;
        gold = bag.Gold;
        Press("depart");
        yield return null;
        foreach (int seed in new[] { 95, 100 })
        {
            screen.ReplaySeed = seed;
            var foe = mine.Encounter(seed);
            Press(seed == 95 ? "mine" : "continue");
            yield return null;
            if (
                screen.CurrentFoe.Kind != foe.Kind
                || !arena.Introducing
                || music.clip != mine.music
            )
                throw new Exception("Missing special in the mine");
            for (int i = 0; i < 17; i++)
                yield return null;
            Capture("mine-" + foe.Kind);
            int turn = 0;
            while (!Rival.StartsWith("0 /") && !HP.StartsWith("0 /") && turn++ < 18)
            {
                Press("slash");
                yield return null;
                Press("next");
                yield return null;
            }
            gold += foe.Gold;
            xp += screen.ReplayStart.BattleExperience(foe.Experience);
            if (
                !Rival.StartsWith("0 /")
                || bag.Gold != gold
                || screen.Player.Experience != xp
                || screen.Player.Training.Earned != job + 2
            )
                throw new Exception("Mine special rewards " + foe.Kind);
            job += 2;
        }
        // The next ordinary encounter stays in the mine. Switching fields resets the draw.
        foreach (var kind in new[] { Species.LanternMoth, Species.Slime })
        {
            screen.ReplaySeed = 2;
            if (kind == Species.Slime)
            {
                Press("depart");
                yield return null;
            }
            Press(kind == Species.Slime ? "grassland" : "continue");
            yield return null;
            if (screen.CurrentFoe.Kind != kind)
                throw new Exception("Leaked field selection");
            Press("flee");
            yield return null;
            if (
                !root.Q<Label>("info").text.Contains("逃走成功")
                || root.Q("continue").resolvedStyle.display != DisplayStyle.None
            )
                throw new Exception("Leaked continuation on escape");
            Press("next");
            yield return null;
            if (
                bag.Gold != gold
                || screen.Player.Experience != xp
                || screen.Player.Training.Earned != job
            )
                throw new Exception("Extra escape rewards");
        }
        foreach (var step in CheckTownDestinations())
            yield return step;
    }
}
