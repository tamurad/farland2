using System;
using System.Collections;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    static IEnumerable CheckSpecial(bool weapons, bool film)
    {
        var root = doc.rootVisualElement;
        int initialEarned = screen.Player.Training.Earned;
        var field = TownLayout.Load(TownLayout.Start).field;
        string Value(string id) => root.Q<Label>(id).text;
        if (film)
            recorder = new ReplayCapture(weapons ? "Logs/weapons-replay" : "Logs/rare-replay");
        int gold = 300;
        for (int i = 0; i < (film ? 35 : 2); i++)
            yield return null;
        for (int n = 0; n < 2; n++)
        {
            bool mimic = n == 0;
            var kind = mimic ? Species.Mimic : Species.StarStag;
            string key = weapons ? (mimic ? "hammer" : "staff") : (mimic ? "mimic" : "stag");
            if (weapons)
            {
                var weapon = mimic ? ItemId.SmithHammer : ItemId.SpringStaff;
                foreach (var frame in VisitSeller(weapon, film))
                    yield return frame;
                foreach (
                    string name in new[]
                    {
                        "shop",
                        "item" + (int)weapon,
                        "buy",
                        "toInventory",
                        "equip",
                        "back",
                        "back",
                    }
                )
                {
                    Press(name);
                    for (
                        int i = 0;
                        i < (film ? (name.StartsWith("item") || name == "equip" ? 34 : 15) : 3);
                        i++
                    )
                        yield return null;
                    if (name.StartsWith("item"))
                        Capture(key + "-shop");
                    if (name == "equip")
                        Capture(key + "-bag");
                }
                if (screen.Equipment.Weapon.Id != weapon)
                    throw new Exception("Not equipped: " + weapon);
                gold -= MarketCatalog.Shared.StandardPrice(weapon);
                if (Value("wallet") != $"{gold:N0} G")
                    throw new Exception(
                        $"Incorrect weapon price for {weapon}: {Value("wallet")} expected {gold:N0} G"
                    );
            }
            if (weapons || mimic)
            {
                Press("depart");
                for (int i = 0; i < (film ? 28 : 4); i++)
                    yield return null;
            }

            int seed = mimic ? (weapons ? 3970996 : 2500095) : (weapons ? 800 : 435800);
            // Strong Blow is ready on turn 1, so the scripted fight depends on the draw.
            // Step by whole ticket-and-gold cycles: the encounter and its gold stay the
            // same and only the combat rolls change. The mimic win that keeps the most HP
            // is chosen, because the star stag follows straight after it.
            int ShowcaseHp(int candidate)
            {
                var trial = new Duel(
                    screen.Player,
                    screen.Equipment,
                    field.Encounter(candidate),
                    candidate,
                    screen.CurrentHp,
                    screen.CurrentMp
                );
                while (!trial.Finished && trial.Turn < 14)
                    trial.Resolve(trial.CanStrongBlow ? Move.StrongBlow : Move.Slash);
                return trial.Rival == 0 ? trial.Hero : -1;
            }
            int step = FieldLayout.Tickets * Opponent.MimicGoldCount,
                chosen = -1,
                kept = -1;
            for (int tries = 0; tries < 800 && (mimic || chosen < 0); tries++)
            {
                int candidate = seed + tries * step,
                    hp = ShowcaseHp(candidate);
                if (hp > kept)
                    (chosen, kept) = (candidate, hp);
            }
            if (chosen < 0)
                throw new Exception(
                    $"No winning showcase seed for {kind} at HP {screen.CurrentHp}/{screen.Player.MaxHp}"
                );
            seed = chosen;
            var foe = field.Encounter(seed);
            screen.ReplaySeed = seed;
            var expected = new Duel(
                screen.Player,
                screen.Equipment,
                foe,
                seed,
                screen.CurrentHp,
                screen.CurrentMp
            );
            Press(weapons || mimic ? "grassland" : "continue");
            for (int i = 0; i < 5; i++)
                yield return null;
            if (
                foe.Kind != kind
                || screen.CurrentFoe.Kind != kind
                || !arena.Introducing
                || !Value("rivalName").StartsWith(foe.Name)
                || Value("arrivalTitle").Length == 0
                || !Value("info").Contains(mimic ? "25,000〜50,000" : "一気に成長")
                || Value("info").Contains("EXP")
                || !Array.Exists(screen.GetComponents<AudioSource>(), a =>
                    a.clip && a.clip.name == (mimic ? "Kyupin" : "KyupinRare") && !a.mute)
            )
                throw new Exception("Special arrival mismatch: " + Value("info"));
            Capture(key + "-enter");
            for (int i = 0; i < 22; i++)
                yield return null;
            Capture(key + "-intro");
            if (
                root.Q("arrival").resolvedStyle.opacity < .8f
                || root.Q("arrival").worldBound.Overlaps(root.Q("vitals").worldBound)
            )
                throw new Exception("Unreadable arrival banner");
            if (!film)
            {
                foreach (var (w, h) in new[] { (768, 1024), (1280, 720), (720, 1560), (720, 1280) })
                {
                    Resize(w, h);
                    for (int i = 0; i < 5; i++)
                        yield return null;
                    Capture($"{key}-intro-{w}x{h}");
                    CheckBattleExperience();
                    if (root.Q("arrival").worldBound.Overlaps(root.Q("vitals").worldBound))
                        throw new Exception("Banner overlaps vitals");
                }
            }
            for (int i = 0; i < 43; i++)
                yield return null;
            if (arena.Introducing || root.Q("arrival").resolvedStyle.display != DisplayStyle.None)
                throw new Exception("Stale arrival banner");
            Capture(key + "-idle");
            bool contact = false,
                skill = false,
                enemy = false;
            while (!expected.Finished && expected.Turn < 14)
            {
                Move move = expected.CanStrongBlow ? Move.StrongBlow : Move.Slash;
                expected.Resolve(move);
                Press(move == Move.StrongBlow ? "strongBlow" : "slash");
                yield return null;
                bool windup = false;
                while (arena.Active)
                {
                    if (!arena.Action.Enemy && !arena.Heavy && !windup && arena.Elapsed >= -.20f)
                    {
                        Capture(key + "-raise");
                        windup = true;
                    }
                    if (!arena.Action.Enemy && !arena.Miss && arena.Elapsed >= .025f)
                    {
                        if (!contact && !arena.Heavy)
                        {
                            if (arena.Casting || (weapons && !mimic && arena.WeaponDistance > .31f))
                                throw new Exception(
                                    "No physical staff contact: " + arena.WeaponDistance
                                );
                            Capture(key + "-strike");
                            contact = true;
                        }
                        if (arena.Heavy && !skill)
                        {
                            if (arena.Casting || (weapons && !mimic && arena.WeaponDistance > .31f))
                                throw new Exception(
                                    "Strong Blow requires physical contact: " + arena.WeaponDistance
                                );
                            Capture(key + "-skill");
                            skill = true;
                        }
                    }
                    if (arena.Action.Enemy && !enemy && arena.Elapsed >= .025f)
                    {
                        Capture(key + "-counter");
                        enemy = true;
                    }
                    yield return null;
                }
                for (int i = 0; i < (film ? 10 : 3); i++)
                    yield return null;
            }
            if (expected.Rival != 0 || !contact || (weapons && !mimic && !skill))
                throw new Exception(
                    $"Showcase {kind}: {expected.Hero} vs {expected.Rival}, contact {contact} skill {skill}"
                );
            for (int i = 0; i < 12; i++)
                yield return null;
            if (arena.Reward.Treasure != mimic || arena.Reward.Jewels != 0)
                throw new Exception("Incorrect treasure effect on " + key);
            Capture(key + "-win");
            gold += foe.Gold;
            CheckRewards(foe);
            CheckBattleExperience();
            CheckRewardAudio(true);
            if (
                Value("levelChange") != (mimic ? "Lv. 1 → 2" : "Lv. 2 → 12")
                || screen.Player.Experience != (mimic ? 100 : 1100)
                || screen.Player.Training.Earned != initialEarned + n + 1
                || screen.CurrentHp != expected.Hero
                || screen.CurrentMp != expected.Mana
                || foe.Gold
                    != (
                        mimic
                            ? weapons
                                ? 39708
                                : 50000
                            : 140
                    )
            )
                throw new Exception(
                    "Incorrect special reward " + Value("levelChange") + " " + Value("rewardGold")
                );
            if (film)
            {
                for (int i = 0; i < 61; i++)
                    yield return null;
            }
            else
            {
                foreach (var (w, h) in new[] { (720, 1560), (768, 1024), (1280, 720), (720, 1280) })
                {
                    Resize(w, h);
                    for (int i = 0; i < 7; i++)
                        yield return null;
                    Capture($"{key}-win-{w}x{h}");
                    CheckRewards(foe);
                    if (root.Q("levelUp").worldBound.Overlaps(root.Q("vitals").worldBound))
                        throw new Exception("Promotion overlap " + w);
                }
            }
            if (!weapons && mimic)
                continue;
            Press("next");
            for (int i = 0; i < (film ? 44 : 5); i++)
                yield return null;
            if (Value("wallet") != $"{gold:N0} G")
                throw new Exception("Wrong wallet " + Value("wallet") + " expected " + gold);
            Capture(key + "-town");
            if (weapons && mimic && root.Q<Button>("innMenu").enabledSelf)
            {
                gold -= screen.ReplayInventory.InnCost(
                    TownLayout.Load(screen.CurrentTown).development
                );
                Press("innMenu");
                for (int i = 0; i < (film ? 37 : 4); i++)
                    yield return null;
            }
        }
        if (film)
        {
            recorder.Dispose();
            recorder = null;
            yield break;
        }

        // A command can end the effect early. Escaping cannot credit the announced bounty.
        foreach (int ticket in new[] { 95, 100 })
        {
            int fleeSeed = ticket;
            for (; fleeSeed < 100000; fleeSeed += 100)
            {
                var flee = new Duel(
                    screen.Player,
                    screen.Equipment,
                    field.Encounter(fleeSeed),
                    fleeSeed
                );
                flee.Resolve(Move.Flee);
                if (flee.Escaped)
                    break;
            }
            if (fleeSeed >= 100000)
                throw new Exception("No escape seed");
            screen.ReplaySeed = fleeSeed;
            Press("depart");
            yield return null;
            Press("grassland");
            yield return null;
            if (!arena.Introducing)
                throw new Exception("Missing intro on re-entry");
            Press("flee");
            yield return null;
            if (arena.Introducing)
                throw new Exception("Effect blocked escape");
            Press("next");
            yield return null;
            if (
                Value("wallet") != $"{gold:N0} G"
                || screen.Player.Experience != 1100
                || screen.Player.Training.Earned != initialEarned + 2
            )
                throw new Exception("Escape awarded bounty");
        }
        screen.ReplaySeed = 2;
        Press("depart");
        yield return null;
        Press("grassland");
        for (int i = 0; i < 5; i++)
            yield return null;
        if (arena.Introducing || root.Q("arrival").resolvedStyle.display != DisplayStyle.None)
            throw new Exception("Special effect leaked to ordinary encounter");
        Debug.Log(
            $"Special checks passed: {gold} G wallet, 1100 EXP, 2 job PT, instant escape, weapons={weapons}"
        );
    }
}
