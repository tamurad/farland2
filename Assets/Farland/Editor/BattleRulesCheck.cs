using System;
using System.Collections;
using System.IO;
using System.Linq;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    // The opening, actions per turn, home ground, the speed floor and defense fractions.
    static void CheckBattleRules()
    {
        int[] opened = new int[2];
        const int samples = 100000;
        for (int i = 1; i <= samples; i++)
        for (int k = 0; k < 2; k++)
            if (Duel.HeroOpens(i * 21473, k * JobAbility.FirstStrike.Bonus))
                opened[k]++;
        if (Math.Abs(opened[0] - 50000) > 600 || Math.Abs(opened[1] - 65000) > 600)
            throw new Exception($"Opening odds changed: {opened[0]} {opened[1]}");

        var still = new PlayerStats(Job.Apprentice, 0);
        var heavy = new CombatStats(
            still,
            new Loadout(ItemId.ShortSword, ItemId.Plate),
            Element.Fire
        );
        if (
            heavy.Speed != CombatStats.SpeedFloor
            || CombatStats.Shift(17, CombatStats.BreakPercent) != 14
            || CombatStats.Shift(17, CombatStats.GuardPercent) != 20
            || CombatStats.TerrainPercent(Element.Wind, Element.Wind) != 105
            || CombatStats.TerrainPercent(Element.Wind, Element.Fire) != 90
            || CombatStats.TerrainPercent(Element.Fire, Element.Wind) != 100
            || CombatStats.TerrainPercent(Element.Dark, Element.Light) != 90
            || CombatStats.TerrainPercent(Element.Neutral, Element.Fire) != 100
        )
            throw new Exception("Speed floor, defense fraction or home ground changed");

        var swift = Swift(Job.Thief, 170, 5);
        int[] counts = new int[4];
        bool fallen = false;
        for (int seed = 1; seed <= 6000; seed++)
        {
            var weak = new Duel(default, null, Opponent.Find(Species.Mimic), seed, 1);
            if (weak.RivalOpens)
            {
                weak.Open();
                fallen |= weak.Hero == 0 && weak.Finished;
            }
            var duel = new Duel(swift, null, Element.Fire, seed, 12);
            if (duel.RivalOpens)
                duel.Open();
            int health = duel.Hero,
                actions = 0;
            do
            {
                if (duel.Hero != health || duel.Turn != 1)
                    throw new Exception("The opponent interrupted a turn");
                duel.Resolve(Move.Slash);
                actions++;
            } while (!duel.Finished && duel.BonusActions > 0);
            if (!duel.Finished)
                counts[actions]++;
        }
        if (!fallen)
            throw new Exception("An opening attack could not finish a weakened hero");
        if (counts[0] != 0 || counts.Skip(1).Any(n => n < 1500))
            throw new Exception("Actions per turn: " + string.Join(" ", counts));
        // Three full turns recharge a technique, however many actions they hold.
        int recharged = 0,
            extra = 0,
            fled = 0;
        for (int seed = 1; seed <= 3000; seed++)
        {
            var duel = new Duel(
                Swift(Job.Warrior, 170, 5),
                null,
                Opponent.Pursuer(Element.Fire, 12, 10),
                seed
            );
            if (duel.RivalOpens)
                duel.Open();
            duel.Resolve(Move.Guard);
            while (!duel.Finished && duel.Turn <= 4)
            {
                if (duel.Charge != Math.Max(0, duel.Turn - 2) || duel.SkillReady)
                    throw new Exception($"Charge {duel.Charge} on turn {duel.Turn}");
                extra += duel.BonusActions;
                var move = duel.Turn == 3 ? Move.Flee : Move.Slash;
                duel.Resolve(move);
                if (move == Move.Flee && !duel.Escaped)
                    fled++;
            }
            if (duel.Finished)
                continue;
            if (duel.Turn != 5 || duel.Charge != Duel.StrongBlowCharges || !duel.SkillReady)
                throw new Exception("Technique did not recharge after three turns");
            recharged++;
        }
        if (recharged < 300 || extra == 0 || fled == 0)
            throw new Exception($"Too few recharge samples: {recharged} {extra} {fled}");
        ExportBattleRules();
        Debug.Log("Opening, extra actions, home ground, speed floor and defense checks passed");
    }

    // Difficulty samples and exports for the server use the opening and the town as played.
    static void WithFullRules(Action check)
    {
        bool plain = Duel.PlainReplay;
        Duel.PlainReplay = false;
        check();
        Duel.PlainReplay = plain;
    }

    static PlayerStats Swift(Job job, int speed, int attack = 60) =>
        new(
            job,
            0,
            Mastered(job, 63),
            Element.Neutral,
            new UnitStats(400, 200, attack, 30, speed, 60, 60, 20),
            default,
            new UnitStats(999, 999, 999, 999, 999, 999, 999, 999)
        );

    // Random legal and illegal commands. verify.sql -v rules=1 replays every line.
    static void ExportBattleRules()
    {
        Directory.CreateDirectory("Logs");
        using (var land = File.CreateText("Logs/terrain.tsv"))
            for (int a = 0; a <= 5; a++)
            for (int b = 0; b <= 5; b++)
                land.WriteLine($"{a}\t{b}\t{CombatStats.TerrainPercent((Element)a, (Element)b)}");
        using var file = File.CreateText("Logs/rules.tsv");
        const string codes = "SFNPBDMQWTHRI";
        string[] usable = { "SSSSSSSF", "SSSPBDMPBDMF", "SSSQWTQWTF", "SSSRIRIF", "SSSHDHDF" };
        var random = new System.Random(20261225);
        foreach (Job job in Enum.GetValues(typeof(Job)))
        foreach (int speed in new[] { 12, 95, 260 })
        foreach (int rival in new[] { 12, 90, 250 })
        foreach (int terrain in new[] { 90, 100, 105 })
            for (int i = 0; i < 40; i++)
            {
                var player = Swift(job, speed);
                var gear = new Loadout(
                    (ItemId)random.Next(5),
                    random.Next(2) == 0 ? ItemId.None : ItemId.Plate
                );
                int seed = random.Next(1, int.MaxValue);
                int element = random.Next(1, 6);
                int hp = random.Next(4) == 0 ? 5 : player.MaxHp;
                string moves = "";
                int length = random.Next(0, 13);
                var duel = new Duel(
                    player,
                    gear,
                    Opponent.Pursuer((Element)element, rival, 10),
                    seed,
                    hp,
                    player.MaxMp,
                    terrain
                );
                bool legal = length > 0 || duel.RivalOpens;
                if (duel.RivalOpens)
                    duel.Open();
                // Mostly legal commands. One in forty ignores the rules or a finished battle.
                for (int n = 0; n < length && legal; n++)
                {
                    char key = usable[(int)job][random.Next(usable[(int)job].Length)];
                    if (!duel.CanUse((Move)codes.IndexOf(key)) && random.Next(40) > 0)
                        key = 'S';
                    var move = (Move)codes.IndexOf(key);
                    if (duel.Finished && random.Next(40) > 0)
                        break;
                    moves += key;
                    if (legal = duel.CanUse(move))
                        duel.Resolve(move);
                }
                // The opening may leave nothing to command, but an idle hero has no record.
                legal &= moves != "" || duel.Finished || length == 0;
                string result = legal
                    ? Verdict(duel, "")
                        + $":{duel.Charge}:{duel.GuardTurns}:{duel.BreakTurns}:{duel.PoisonTurns}"
                    : "illegal";
                string learned = string.Join(
                    ",",
                    JobAbility.All.Where(a => player.Training.Has(a)).Select(a => a.Id)
                );
                file.WriteLine(
                    $"{(int)job}\t{{{learned}}}\t{speed}\t{rival}\t{element}\t{terrain}\t{(int)gear.Weapon.Id}\t{(int)gear.Get(EquipmentSlot.Armor)}\t{seed}\t{hp}\t.{moves}\t{result}"
                );
            }
    }

    // The opponent's opening plays by itself, extra actions return the commands, and a
    // weakened hero can lose without a single command.
    static IEnumerable CheckOpening()
    {
        var root = doc.rootVisualElement;
        bool Commands() => root.Q("commands").resolvedStyle.display != DisplayStyle.None;
        foreach (int missing in new[] { 0, 99 })
        {
            string save =
                "{\"gold\":100,\"holdings\":[{\"item\":0,\"price\":50}],\"weapon\":0,\"armor\":-1,\"accessory\":-1,"
                + "\"currentTown\":\"Haarlen\",\"playerName\":\"旅人\",\"allegiance\":2,\"personalElement\":4,"
                + "\"treasuries\":[0,0,0],\"pendingLessons\":0,\"guideVersion\":5,\"profession\":1,\"experience\":0,"
                + $"\"missingHp\":{missing},\"training\":[{{\"job\":1,\"earned\":0,\"learned\":0,\"recordedCosts\":true}}],"
                + "\"careerStart\":{\"hp\":90,\"mp\":50,\"attack\":14,\"defense\":10,\"speed\":190,"
                + "\"intelligence\":15,\"faith\":10,\"mystery\":10}}";
            foreach (var f in ReloadFromSnapshot(save))
                yield return f;
            root = doc.rootVisualElement;
            var town = TownLayout.Load(TownLayout.Start);
            Duel Make(int s) =>
                new(
                    screen.Player,
                    screen.Equipment,
                    SparringPartner,
                    s,
                    screen.CurrentHp,
                    screen.CurrentMp,
                    town.TerrainFor(screen.Player)
                );
            Duel expected = null;
            int seed = 0;
            for (bool found = false; !found; )
            {
                expected = Make(++seed);
                if (!expected.RivalOpens)
                    continue;
                expected.Open();
                if (missing > 0)
                    found = expected.Finished;
                else
                {
                    int hp = expected.Hero;
                    expected.Resolve(Move.Slash);
                    found = hp < expected.Player.MaxHp && expected.BonusActions > 0;
                }
            }
            if (expected.Combat.Terrain != 105)
                throw new Exception("The hero is not on home ground");
            screen.ReplaySeed = seed;
            Press("depart");
            yield return null;
            StartFixedDuel();
            yield return null;
            if (Commands())
                throw new Exception("Commands offered before the opponent's opening");
            for (int i = 0; !screen.Animating; i++)
            {
                if (i > 400 || Commands())
                    throw new Exception("The opening attack did not start by itself");
                yield return null;
            }
            Capture("opening-" + missing);
            for (int i = 0; screen.Animating; i++)
            {
                if (i > 400)
                    throw new Exception("The opening attack did not end");
                yield return null;
            }
            yield return null;
            string info = root.Q<Label>("info").text;
            if (missing > 0)
            {
                if (Commands() || !HP.StartsWith("0 /"))
                    throw new Exception($"Defeat during the opening is not shown: {HP} {info}");
                Capture("opening-defeat");
                Press("next");
                yield return null;
                continue;
            }
            if (!Commands() || !info.Contains("先攻"))
                throw new Exception($"Opening result is not shown: {info}");
            Capture("opening-taken");
            Press("slash");
            for (int i = 0; screen.Animating && i < 400; i++)
                yield return null;
            yield return null;
            info = root.Q<Label>("info").text;
            if (
                !Commands()
                || !info.Contains("連続行動")
                || HP != $"{expected.Hero} / {expected.Player.MaxHp}"
                || Rival != $"{expected.Rival} / 145"
            )
                throw new Exception($"Extra action is not offered: {info} {HP} {Rival}");
            Capture("extra-action");
        }
        Debug.Log("Opponent opening, extra action and opening defeat screen checks passed");
    }
}
