using System;
using System.Collections.Generic;
using System.Collections;
using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    static void CheckEnemyStats()
    {
        // Walking mushroom's spell has intelligence 10 and a 190% multiplier.
        var spell = new Duel(
            new PlayerStats(
                Job.Apprentice,
                0,
                new JobProgress(Job.Apprentice, 110, 48),
                subAbility: JobAbility.Parry
            ),
            new Loadout(),
            Opponent.Find(Species.Mushroom),
            1231
        );
        for (int turn = 0; turn < 3; turn++)
            spell.Resolve(Move.Slash);
        if (spell.Hero != 61 || spell.Rival != 9 || spell.RivalMana != 10)
            throw new Exception("Spell damage differs from the settlement calculation");
        var turtle = Opponent.Find(Species.Tortoise);
        var gear = new Loadout(ItemId.WatchKnife, ItemId.Plate, ItemId.SapphireCharm);
        var duel = new Duel(default, gear, turtle, 10);
        var rival = duel.Combat.Rival;
        if (
            rival.MaxHp != 92
            || rival.MaxMp != 10
            || rival.Attack != 20
            || rival.Defense != 9
            || rival.Intelligence != 10
            || rival.Faith != 3
            || rival.Speed != 5
            || rival.Mystery != 7
            || duel.Combat.Attack != 18
            || duel.Combat.Faith != 15
        )
            throw new Exception("Rival attributes not applied to attacks");
        for (int turn = 1; turn <= 6; turn++)
        {
            if (duel.Danger != (turn == 3))
                throw new Exception("Strong attack preview with insufficient MP");
            var counter = duel.Resolve(Move.Slash)[1];
            if (counter.Heavy != (turn == 3) || duel.RivalMana != (turn < 3 ? 10 : 0))
                throw new Exception("Strong attack cost or fallback changed");
        }
        if (duel.Hero != 79 || duel.Rival != 51)
            throw new Exception("Defense or faith did not reduce incoming damage");
        Debug.Log("Enemy attributes, MP use and exhausted skill checks passed");
    }

    static void CheckRewardAudio(bool promoted)
    {
        string name = promoted ? "lvup" : "Victory";
        var source = screen.ReplayResultAudio;
        if (
            !source || !source.clip || source.loop || source.clip != Resources.Load<AudioClip>(name)
            || source.clip.channels != 2
            || source.clip.length < 1.2f
            || (promoted && source.clip.length >= 3f) // Finish before the next auto battle.
            || source.pitch != 1f
            || source.volume <= 0
            || source.mute
        )
            throw new Exception("Missing battle result sound: " + name);
    }

    static bool HasEncounterSound()
    {
        var source = screen.ReplayRevealAudio;
        return source && source.clip && source.clip == Resources.Load<AudioClip>("encount")
            && source.clip.length > 2.3f && source.clip.channels == 2
            && !source.loop && source.pitch == 1f && source.volume > 0 && !source.mute;
    }

    static void CheckAutoStopAudio(bool expected)
    {
        var source = screen.ReplayAutoStopAudio;
        if (!source || (!expected && source.clip))
            throw new Exception("Unexpected auto stop cue");
        if (
            expected
            && (!source.clip || source.clip != Resources.Load<AudioClip>("battle_end")
                || source.clip.length < 2.6f || source.loop || source.pitch != 1f
                || source.mute || source.volume <= 0)
        )
            throw new Exception("Missing auto stop gong");
    }

    static void CheckFlee()
    {
        int escaped = 0,
            attempts = 0;
        for (int seed = 1; seed <= 100000; seed++)
        {
            var duel = new Duel(seed: seed);
            // BattleRulesCheck covers an opponent that won the opening.
            if (duel.RivalOpens)
                continue;
            attempts++;
            var strikes = duel.Resolve(Move.Flee);
            if (duel.Rival != 145 || duel.Mana != 50 || duel.Charge != 0 || duel.Turn != 2)
                throw new Exception("Flee changed the opponent, MP or charge");
            if (duel.Escaped)
            {
                escaped++;
                if (!duel.Finished || strikes.Count != 0 || duel.Hero != 90 || duel.CanStrongBlow)
                    throw new Exception("Escaped into another attack");
            }
            else if (
                duel.Finished
                || strikes.Count != 1
                || !strikes[0].Enemy
                || duel.Hero != 90 - strikes[0].Damage
            )
                throw new Exception("Expected one counter on failed escape");
        }
        if (Math.Abs(attempts - 2 * escaped) > attempts / 50)
            throw new Exception("Uneven flee draws");
        var retry = new Duel(seed: 7);
        retry.Resolve(Move.Flee);
        retry.Resolve(Move.Flee);
        if (!retry.Escaped || retry.Hero != 73)
            throw new Exception("Retry did not draw a fresh escape roll");
        try
        {
            retry.Resolve(Move.Slash);
            throw new Exception("Could still attack after escaping");
        }
        catch (InvalidOperationException) { }
        // The first battle that opens with the hero and fails to escape on turn three.
        Duel charged;
        IReadOnlyList<Strike> counter;
        int start = 0;
        do
        {
            charged = new Duel(Trained(), null, Opponent.Find(Species.Fox), ++start);
            counter = null;
            if (charged.RivalOpens)
                continue;
            charged.Resolve(Move.Slash);
            charged.Resolve(Move.Slash);
            counter = charged.Resolve(Move.Flee);
        } while (counter == null || charged.Escaped);
        if (
            charged.Escaped
            || !charged.CanStrongBlow
            || counter.Count != 1
            || !counter[0].Heavy
            || charged.RivalMana != 10
            || charged.Mana != 50
        )
            throw new Exception("Failed escape skipped heavy counter or consumed skill charge");
        Debug.Log($"Flee checks passed: {escaped}/{attempts} escapes");
    }

    static void CheckBattleExperience()
    {
        var root = doc.rootVisualElement;
        var stats = screen.Player;
        if (
            root.Q<Label>("battleExp").text
                != (stats.IsMaxLevel ? "MAX" : $"{stats.LevelExp} / 100")
            || root.Q<Label>("battleNext").text
                != (stats.IsMaxLevel ? "レベル上限" : $"次のLvまで {stats.ExpToNext}")
            || Mathf.Abs(
                root.Q("battleExpFill").style.width.value.value
                    - (stats.IsMaxLevel ? 100 : stats.LevelExp)
            ) > .01f
        )
            throw new Exception("Stale experience or next-level counter");
        var job = stats.Training;
        var rank = ExpectedJobRank(job.Earned);
        if (
            root.Q<Label>("battleJobLevel").text != $"ジョブLv. {rank.level}"
            || root.Q<Label>("battleJobPoints").text != $"ジョブPT {job.Available}"
            || root.Q<Label>("battleJobNext").text
                != (
                    rank.remaining == 0
                        ? "ジョブLv上限"
                        : $"次まで {(rank.remaining + screen.CurrentFoe.JobPoints - 1) / screen.CurrentFoe.JobPoints} 勝"
                )
            || Mathf.Abs(root.Q("battleJobFill").style.width.value.value - rank.percent) > .01f
            || root.Q("battleTraining").resolvedStyle.display == DisplayStyle.None
            || root.Q("battleJobTrack").worldBound.width < 50
        )
            throw new Exception("Stale or hidden job level, spendable points or job progress");
    }

    static void CheckHUD(Opponent foe)
    {
        var root = doc.rootVisualElement;
        var combat = new CombatStats(screen.Player, screen.Equipment, foe);
        var width = root.Q("heroTrack").worldBound.width;
        CheckBattleExperience();
        // A learned Strong Blow is fully charged at the start of every battle.
        CheckCharge(screen.Player.Training.KnowsStrongBlow ? Duel.StrongBlowCharges : 0);
        CheckNoRewards();
        foreach (var id in new[] { "heroTrack", "manaTrack", "rivalTrack", "rivalManaTrack" })
        {
            var track = root.Q(id);
            if (width < 120 || Mathf.Abs(track.worldBound.width - width) > 1)
                throw new Exception("Bars of unequal width: " + id);
            if (
                track.Q<Label>() != null
                // Labels sit flush against the track. Allow layout rounding.
                || track.parent.Q<Label>(className: "resource").worldBound.xMax
                    > track.worldBound.xMin + .5f
                || track.parent.Q<Label>(className: "value").worldBound.xMin
                    < track.worldBound.xMax - .5f
            )
                throw new Exception("Label inside or overlapping " + id);
        }
        foreach (string side in new[] { "hero", "rival" })
        foreach (string stat in new[] { "Attack", "Defense" })
        {
            var icon = root.Q(side + stat + "Icon");
            var value = root.Q<Label>(side + stat);
            if (
                icon == null
                || icon.worldBound.width < 20
                || icon.worldBound.xMax > value.worldBound.xMin
                || !int.TryParse(value.text, out _)
            )
                throw new Exception("Missing or overlapping combat icon: " + side + stat);
        }
        string Value(string id) => root.Q<Label>(id).text;
        if (
            root.Q("battleOdds") != null
            || root.Q<Button>("guard") != null
            || !root.Q<Button>("flee").text.StartsWith("逃げる")
            || !root.Q<Button>("flee").text.Contains("50%")
            || Value("heroAttack") != combat.Hero.Attack.ToString()
            || Value("heroDefense") != combat.Hero.Defense.ToString()
            || Value("rivalAttack") != foe.Stats.Attack.ToString()
            || Value("rivalDefense") != foe.Stats.Defense.ToString()
            || Value("rivalMp") != $"{foe.Stats.MaxMp} / {foe.Stats.MaxMp}"
            || root.Q("levelUp").resolvedStyle.display != DisplayStyle.None
            // The enemy row sits below the player row, with both HP bars in one column.
            || root.Q("heroAttack").worldBound.yMax > root.Q("rivalAttack").worldBound.yMin
            || root.Q("heroImage").worldBound.yMax > root.Q("rivalImage").worldBound.yMin
            || Mathf.Abs(root.Q("heroTrack").worldBound.xMin - root.Q("rivalTrack").worldBound.xMin)
                > 1
            || root.Q("heroImage").worldBound.xMax > root.Q("heroTrack").worldBound.xMin
            || root.Q("heroTrack").worldBound.xMax > root.Q("heroAttack").worldBound.xMin
        )
            throw new Exception("HUD or previous battle state at entry: " + foe.Name);
    }

    static void CheckCharge(int expected, int mana = -1)
    {
        var root = doc.rootVisualElement;
        var button = root.Q<Button>("strongBlow");
        var status = root.Q<Label>("skillStatus");
        bool full = expected == Duel.StrongBlowCharges;
        int cost = screen.Player.StrongBlowCost;
        if (mana < 0)
            mana = int.Parse(MP.Split('/')[0]);
        bool ready = full && mana >= cost;
        string label =
            ready ? "強打　発動可能"
            : full ? "強打　MP不足"
            : "";
        if (
            root.Q<Button>("slash").text != "攻撃"
            || button.text
                != (full ? $"強打\n<size=24>MP {cost}　残り{mana / cost}回</size>" : "強打")
            || button.enabledSelf != ready
            || button.ClassListContains("ready") != ready
            || arena.Charge != expected
            || status.text != label
            || (status.resolvedStyle.display == DisplayStyle.Flex) != full
            || (full && status.worldBound.Overlaps(root.Q("info").worldBound))
            || (ready && button.worldBound.Overlaps(root.Q("flee").worldBound))
        )
            throw new Exception(
                $"Incorrect skill cue: {expected} gems, {mana} MP, {status.text}, {button.text}"
            );
    }

    static void CheckChargeHidden()
    {
        var root = doc.rootVisualElement;
        if (
            root.Q<Button>("strongBlow").enabledSelf
            || root.Q("skillStatus").resolvedStyle.display != DisplayStyle.None
        )
            throw new Exception("Skill prompt visible outside command selection");
    }

    static void CheckNoRewards()
    {
        if (
            arena.RewardTime >= 0
            || doc.rootVisualElement.Q("rewards").resolvedStyle.display != DisplayStyle.None
        )
            throw new Exception("Rewards displayed without a win");
    }

    static void CheckRewards(Opponent foe)
    {
        CheckChargeHidden();
        var root = doc.rootVisualElement;
        var panel = root.Q("rewards");
        var rect = panel.worldBound;
        var hero = root.Q("levelUp");
        var head = arena.RivalHead;
        if (
            panel.resolvedStyle.visibility != Visibility.Visible
            || panel.resolvedStyle.display != DisplayStyle.Flex
            || root.Q<Label>("rewardGold").text != $"+{foe.Gold} G"
            || root.Q<Label>("rewardJob").text != $"ジョブPT +{foe.JobPoints}"
            || root.Q<Label>("rewardExp").text
                != $"+{screen.ReplayStart.BattleExperience(foe.Experience)} EXP"
            || root.Q<Label>("info").text != "勝利！"
            || rect.yMax > head.y
            || rect.xMin > head.x
            || rect.xMax < head.x
            || rect.Overlaps(root.Q("vitals").worldBound)
            || rect.Overlaps(root.Q("footer").worldBound)
            || (hero.resolvedStyle.display == DisplayStyle.Flex && rect.Overlaps(hero.worldBound))
            || arena.RewardTime < 0
            || arena.Charge != 0
        )
            throw new Exception(
                $"Incorrect reward or placement for {foe.Name}: {rect}, head {head}"
            );
    }

    // Use real commands and consecutive encounters. The remaining 42 MP cover three casts.
    static IEnumerable CheckLowMana()
    {
        Resize(720, 1280);
        for (int i = 0; i < 3; i++)
        {
            Press("flee");
            yield return null;
            if (arena.Active)
            {
                Press("next");
                yield return null;
            }
        }
        Press("next");
        yield return null;
        // The hammer finishes this tortoise on the third hit, even across three draws.
        screen.ReplaySeed = 1181116178;
        Press("depart");
        yield return null;
        for (int battle = 0; battle < 4; battle++)
        {
            Press(battle == 0 ? "grassland" : "continue");
            yield return null;
            CheckCharge(Duel.StrongBlowCharges);
            for (int i = 0; i < 2; i++)
            {
                Press("slash");
                yield return null;
                Press("next");
                yield return null;
            }
            CheckCharge(Duel.StrongBlowCharges, 42 - battle * screen.Player.StrongBlowCost);
            if (battle == 3)
                break;
            Press("strongBlow");
            yield return null;
            Press("next");
            yield return null;
        }
        if (MP != "0 / 56")
            throw new Exception("Low MP fixture no longer matches three casts");
        Capture("low-mana");
        Debug.Log("Charge, insufficient mana, reward and finishing damage checks passed");
    }

    static void CheckPromotion()
    {
        var root = doc.rootVisualElement;
        CheckBattleExperience();
        var banner = root.Q("levelUp");
        var gains = banner.Query<Label>(className: "increase").ToList();
        if (
            banner.resolvedStyle.display != DisplayStyle.Flex
            || banner.Q<Label>("levelChange").text != "Lv. 1 → 2"
            || root.Q<Label>("heroLevel").text != "Lv. 2"
            || gains.Count != 6
            || banner.resolvedStyle.visibility != Visibility.Visible
            || banner.worldBound.yMax > arena.PlayerHead.y
            || banner.worldBound.xMin > arena.PlayerHead.x
            || banner.worldBound.xMax < arena.PlayerHead.x
            || banner.worldBound.Overlaps(root.Q("vitals").worldBound)
            || banner.worldBound.Overlaps(root.Q("footer").worldBound)
        )
            throw new Exception(
                $"Missing, stale or obscured level gains: {banner.worldBound} (head {arena.PlayerHead})"
            );
        foreach (
            var (name, delta) in new[]
            {
                ("HP", 6),
                ("MP", 3),
                ("攻撃", 1),
                ("防御", 1),
                ("速さ", 1),
                ("神秘", 1),
            }
        )
            if (!gains.Exists(l => l.text.StartsWith(name + " ") && l.text.Contains($"+{delta}<")))
                throw new Exception("Wrong level gain: " + name);
    }

    static IEnumerable CheckFleeScreen()
    {
        var root = doc.rootVisualElement;
        string Value(string id) => root.Q<Label>(id).text;
        var initialGold = screen.ReplayInventory.Gold;
        int initialXp = screen.Player.Experience;
        screen.ReplaySeed = 7;
        Press("depart");
        yield return null;
        StartFixedDuel();
        yield return null;
        Press("flee");
        yield return null;
        if (!arena.Active || !arena.Action.Enemy || !Value("info").Contains("逃走失敗"))
            throw new Exception("No counter or failed escape feedback");
        screen.SendMessage("Play", Move.Flee);
        while (arena.Active)
            yield return null;
        if (HP != "79 / 96")
            throw new Exception("Escape failure applied the wrong retaliation");
        Capture("flee-failed");
        Press("flee");
        for (int i = 0; i < 24; i++)
            yield return null;
        if (
            !Value("info").Contains("逃走成功")
            || arena.Active
            || screen.Player.Experience != initialXp
            || root.Q("continue").resolvedStyle.display != DisplayStyle.None
        )
            throw new Exception("Escape was classified as a victory or defeat");
        CheckNoRewards();
        Capture("fled");
        Press("next");
        yield return null;
        if (
            Value("wallet") != $"{initialGold:N0} G"
            || screen.CurrentHp != 79
            || !Value("townMessage").Contains("振り切り")
        )
            throw new Exception("Escaping gave a reward");

        screen.ReplaySeed = 2;
        Press("depart");
        yield return null;
        Press("grassland");
        yield return null;
        for (int turn = 0; turn < 2; turn++)
        {
            Press("slash");
            yield return null;
            Press("next");
            yield return null;
        }
        screen.ReplaySeed = 2;
        Press("continue");
        yield return null;
        Press("flee");
        yield return null;
        if (
            !Value("info").Contains("逃走成功")
            || root.Q("continue").resolvedStyle.display != DisplayStyle.None
        )
            throw new Exception("Escaped into a new field battle");
        Press("next");
        yield return null;
        if (
            screen.Player.Experience != initialXp + 11
            || Value("wallet") != $"{initialGold + 16:N0} G"
            || screen.CurrentHp != 75
            || !Value("townMessage").Contains("1 勝")
            || !Value("townMessage").Contains("11 EXP")
        )
            throw new Exception("Fleeing changed a previous win");
        Debug.Log("Fixed duel escape retry and field escape after a win checks passed");
    }
}
