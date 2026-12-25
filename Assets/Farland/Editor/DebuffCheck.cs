using System;
using System.Collections;
using System.Collections.Generic;
using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    static void CheckDebuffs()
    {
        var thief = new Duel(new PlayerStats(Job.Thief, 500));
        var apprentice = new Duel(new PlayerStats(Job.Apprentice, 500));
        var resistant = new Duel(rivalMystery: 20);
        if (
            thief.Player.Mystery != 20
            || thief.Combat.StrongBlowDebuffRate != 40
            || thief.Combat.HeavyDebuffRate != 20
            || thief.Combat.Attack != apprentice.Combat.Attack
            || thief.Combat.Hero.Intelligence != apprentice.Combat.Hero.Intelligence
            || resistant.Combat.StrongBlowDebuffRate != 20
            || resistant.Combat.HeavyDebuffRate != 40
            || CombatStats.DebuffRate(30, 200, 10) != 90
            || CombatStats.DebuffRate(30, 10, 200) != 0
        )
            throw new Exception("Mystery must affect both debuff rates independently of damage");

        static IReadOnlyList<Strike> ChargeAndCastNow(Duel duel) => duel.Resolve(Move.StrongBlow);

        static IReadOnlyList<Strike> ChargeAndCast(Duel duel)
        {
            duel.Resolve(Move.Slash);
            duel.Resolve(Move.Slash);
            return duel.Resolve(Move.StrongBlow);
        }

        // Both duels roll 30 for StrongBlow and 29 for the counter. +1 Mystery changes both outcomes.
        var start = ChargeAndCast(new Duel(Trained(), seed: 17074, rivalSpeed: 13));
        var higher = ChargeAndCast(new Duel(Trained(100), seed: 17074, rivalSpeed: 13));
        if (
            start[0].Debuff != DebuffResult.Resisted
            || start[1].Debuff != DebuffResult.Applied
            || start[1].Damage != 29
            || higher[0].Debuff != DebuffResult.Applied
            || higher[1].Debuff != DebuffResult.Resisted
            || higher[1].Damage != 23
        )
            throw new Exception("Debuff hit or resistance threshold changed");

        var both = new Duel(Trained(), seed: 415);
        var exchange = ChargeAndCast(both);
        if (
            exchange[0].Debuff != DebuffResult.Applied
            || exchange[1].Debuff != DebuffResult.Applied
            || both.HeroWeakenTurns != 3
            || both.RivalWeakenTurns != 2
            || exchange[0].Damage != 26
            || exchange[1].Damage != 33
        )
            throw new Exception("Simultaneous debuffs or first-turn timing failed");
        var normal = both.Resolve(Move.Slash);
        if (normal[0].Damage != 15 || normal[1].Damage != 10)
            throw new Exception("Weakened attacks do not match the original rolls");
        // Seed 25 branches. Give the pursuer enough HP to see both debuffs expire.
        var gear = new Loadout(ItemId.WatchKnife, ItemId.Plate, ItemId.SapphireCharm);
        var sturdy = new Opponent(
            Species.Pursuer,
            "紅の追手",
            "紅蓮斬",
            Element.Fire,
            5,
            new UnitStats(220, 30, 27, 3, 12, 31, 3, 10),
            100,
            25
        );
        var duration = new Duel(Trained(), gear, sturdy, 25);
        var pair = ChargeAndCast(duration);
        if (pair[1].Trigger != Trigger.DoubleBlowFinish || pair[1].Debuff != DebuffResult.Applied)
            throw new Exception("The pair should apply weakness only after both impacts");
        duration.Resolve(Move.Slash);
        duration.Resolve(Move.Slash);
        if (duration.HeroWeakenTurns != 1 || duration.RivalWeakenTurns != 0)
            throw new Exception("Rival debuff did not expire after three actions");
        var last = duration.Resolve(Move.Slash);
        if (duration.HeroWeakenTurns != 0 || last[0].Damage != 26 || last[1].Damage != 9)
            throw new Exception("Weakened attacks did not recover on expiry");

        var critical = new Duel(Trained(), seed: 10);
        ChargeAndCast(critical);
        var hit = critical.Resolve(Move.Slash)[0];
        if (!hit.Critical || hit.Damage != 24)
            throw new Exception("Weaken must apply once after critical damage");
        // The turn-3 heavy counter weakens the hero. Strong Blow is still charged on
        // turn 4 because it has not been used yet, so it lands while weakened.
        var repeat = new Duel(Trained(), equipment: gear, seed: 25);
        for (int i = 0; i < 3; i++)
            repeat.Resolve(Move.Slash);
        if (repeat.HeroWeakenTurns != 3 || ChargeAndCastNow(repeat)[0].Damage != 22)
            throw new Exception("Weakened skill damage changed");
        var lethal = ChargeAndCast(
            new Duel(Trained(), equipment: new Loadout(ItemId.SpringStaff), seed: 4282)
        );
        if (
            lethal.Count != 1
            || !lethal[0].Critical
            || lethal[0].Before != 75
            || lethal[0].Damage != 81
            || lethal[0].After != 0
            || lethal[0].Debuff != DebuffResult.None
        )
            throw new Exception(
                "Lethal physical staff critical lost damage or triggered a debuff or counter"
            );
        Debug.Log("Mystery, resistance, simultaneous debuffs and expiry checks passed");
    }

    static IEnumerable CheckDebuffScreen()
    {
        // Both effects land on turn three. Skip each animation and check the settled state.
        var root = doc.rootVisualElement;
        var hero = root.Q<Label>("heroEffect");
        var rival = root.Q<Label>("rivalEffect");
        screen.ReplaySeed = 415;
        Press("depart");
        yield return null;
        StartFixedDuel();
        yield return null;
        if (hero.text != "" || rival.text != "")
            throw new Exception("Weakness carried over to a new battle");
        foreach (string action in new[] { "slash", "slash", "strongBlow", "slash", "slash" })
        {
            Press(action);
            yield return null;
            Press("next");
            yield return null;
            if (action == "strongBlow")
            {
                if (
                    HP != "23 / 90"
                    || !hero.text.Contains("残り3ターン")
                    || !rival.text.Contains("残り2ターン")
                    || hero.worldBound.Overlaps(rival.worldBound)
                )
                    throw new Exception("Simultaneous debuff indicators failed");
                Capture("both-weakened");
            }
        }
        if (HP != "0 / 90" || hero.text != "" || rival.text != "")
            throw new Exception("Weakness remained after defeat");
        Press("next");
        yield return null;
        screen.ReplaySeed = ExampleSeed;
    }
}
