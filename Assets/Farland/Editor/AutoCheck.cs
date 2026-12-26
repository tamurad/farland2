using System;
using System.Collections;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    static void CheckAutomaticMoves()
    {
        var target = Opponent.Find(Species.Blackhorn);
        foreach (Job job in Enum.GetValues(typeof(Job)))
        {
            var stats =
                job == Job.Apprentice ? new PlayerStats(job, 900) : new PlayerStats(job, 900, Mastered(job));
            var dry = new Duel(stats, new Loadout(), target, 7, currentMp: 0);
            if (dry.AutoMove() != Move.Slash)
                throw new Exception("Out of MP " + job);
            // Every job with a technique starts charged and may use it on turn 1.
            var choice = new Duel(stats, new Loadout(), target, 7, currentHp: stats.MaxHp / 2);
            var move = choice.AutoMove();
            var expected = job switch
            {
                Job.Warrior => Move.PowerAttack,
                Job.Thief => Move.QuickAttack,
                Job.Priest => Move.Heal,
                Job.Mage => Move.Blizzard,
                _ => Move.Slash,
            };
            if (!choice.CanUse(move) || move != expected)
                throw new Exception($"Unexpected automatic move {move} for {job}");
            choice.Resolve(move);
            if (!choice.Finished && choice.AutoMove() != Move.Slash)
                throw new Exception("Automatic moves did not respect charge");
        }
        var mage = new PlayerStats(Job.Mage, 0, Mastered(Job.Mage));
        var weak = new Duel(
            mage,
            new Loadout(),
            target,
            9,
            currentMp: JobSkill.Fireball.ManaCost(mage)
        );
        if (weak.AutoMove() != Move.Fireball)
            throw new Exception("No affordable spell fallback");
        var wind = new Duel(mage, new Loadout(), Element.Wind, 9);
        if (wind.AutoMove() != Move.Fireball)
            throw new Exception("Wrong automatic spell element");
    }

    static IEnumerable CheckAuto(bool film, bool doubleFilm)
    {
        CheckAutomaticMoves();
        var root = doc.rootVisualElement;
        Button B(string id) => root.Q<Button>(id);
        string Text(string id) => root.Q<Label>(id).text;
        bool Active() => B("auto").ClassListContains("running");
        bool Paused() => B("auto").ClassListContains("paused") && B("auto").text == "オートON";
        bool Waiting() => B("continue").ClassListContains("counting");
        string Save(
            int xp = 90,
            int missing = 0,
            int training = 1,
            int tips = 0,
            bool quest = false
        ) =>
            "{\"gold\":521,\"experience\":"
            + xp
            + ",\"weapon\":0,\"armor\":90,\"accessory\":11,\"missingHp\":"
            + missing
            + ","
            + "\"holdings\":[{\"item\":0,\"price\":50},{\"item\":90,\"price\":7500},{\"item\":11,\"price\":20}],"
            + (quest ? "\"acceptedHunts\":[\"blackhorn\"]," : "")
            + (
                training == 0
                    ? ""
                    : "\"training\":[{\"job\":0,\"earned\":10,\"learned\":16,\"recordedCosts\":true}],"
            )
            + "\"pendingLessons\":"
            + tips
            + ",\"guideVersion\":5,\"clearedHunts\":"
            + (quest ? "[]" : "[\"blackhorn\"]")
            + ","
            + "\"playerName\":\"リナ\",\"personalElement\":4,\"currentTown\":\"Haarlen\",\"allegiance\":1,\"iconId\":2}";
        EncounterCard Forest()
        {
            var cases = ReadEncounterCases();
            return cases != null
                ? Array.Find(cases.cards, c => c.site == "forest")
                : new EncounterCard
                {
                    site = "forest",
                    stars = 2,
                    title = "神秘の森",
                    gold = 120_000,
                    foe = new FieldEnemy
                    {
                        species = 1,
                        guise = 1,
                        name = "翠枝の主",
                        hp = 1,
                        speed = 8,
                        level = 1,
                        job_points = 1,
                    },
                };
        }
        IEnumerable Hold(int frames)
        {
            for (int i = 0; i < frames; i++)
                yield return null;
        }
        IEnumerable Act(string id, int frames = 5)
        {
            Press(id);
            foreach (var f in Hold(frames))
                yield return f;
        }
        IEnumerable Start(int seed, string destination = "grassland", bool carried = false)
        {
            foreach (var f in Act("depart"))
                yield return f;
            screen.ReplaySeed = seed;
            foreach (var f in Act(destination))
                yield return f;
            if (Active() != carried || Waiting() || arena.Active)
                throw new Exception("Auto choice was not carried over correctly");
        }
        IEnumerable Spar(int seed)
        {
            foreach (var f in Act("depart"))
                yield return f;
            screen.ReplaySeed = seed;
            StartFixedDuel();
            foreach (var f in Hold(5))
                yield return f;
        }

        // Auto and speed sit to the left and right of the skill gauge, with no title above.
        void CheckHeader(string shot)
        {
            var auto = B("auto");
            var speed = B("speed");
            var gauge = root.Q("gauge");
            var round = root.Q<Label>("round");
            foreach (var item in new[] { auto, speed })
            {
                var p = item.panel.Pick(item.worldBound.center);
                if (item.isElided || (p != item && !item.Contains(p)))
                    throw new Exception("Auto or speed lost hit target " + shot + " " + item.name);
            }
            if (
                root.Q<Label>(className: "logo") != null
                || round.isElided
                || auto.worldBound.xMax > gauge.worldBound.xMin + 1
                || speed.worldBound.xMin < gauge.worldBound.xMax - 1
                || Mathf.Abs(auto.worldBound.center.y - gauge.worldBound.center.y) > 2
                || Mathf.Abs(speed.worldBound.center.y - gauge.worldBound.center.y) > 2
                || root.Q("vitals").worldBound.yMin > root.Q("hud").worldBound.yMin + 12
            )
                throw new Exception("Auto/speed beside the skill gauge or top shift failed " + shot);
        }

        // A version 5 player with an unfinished guide gets the new lesson once.
        // A second win using the same seed must still be able to auto-continue.
        if (!film)
        {
            foreach (var f in ReloadFromSnapshot(Save(tips: 8)))
                yield return f;
            foreach (var f in Start(117))
                yield return f;
            if (doubleFilm)
            {
                recorder = new ReplayCapture("Logs/double-replay");
                foreach (var f in Hold(28))
                    yield return f;
            }
            Press("auto");
            bool cutIn = false,
                first = false,
                second = false;
            int damage = 0;
            for (int i = 0; i < 210 && root.Q("lessonTip") == null; i++)
            {
                yield return null;
                if (!arena.Active)
                    continue;
                var strike = arena.Action;
                if (!cutIn && arena.Time > .32f && strike.Trigger == Trigger.DoubleBlow)
                {
                    if (Text("skill") != "二連強打" || root.Q<Label>("branchLabel").isElided)
                        throw new Exception("Missing double blow cut-in");
                    Capture("double-blow");
                    cutIn = true;
                }
                if (arena.Elapsed < .08f)
                    continue;
                if (!first && strike.Trigger == Trigger.DoubleBlow)
                {
                    damage = strike.Damage;
                    Capture("double-first");
                    first = true;
                }
                if (!second && strike.Trigger == Trigger.DoubleBlowFinish)
                {
                    if (
                        damage <= 0
                        || Text("damagePopup") != damage.ToString()
                        || !strike.DefeatsTarget
                    )
                        throw new Exception("Second impact did not show full damage");
                    Capture("double-finish");
                    second = true;
                }
            }
            foreach (var f in Hold(12))
                yield return f;
            if (!cutIn || !first || !second || !Text("lessonTitle").Contains("二連強打"))
                throw new Exception("Missing first branch lesson");
            CheckLessonBounds("auto-double", "next");
            Capture("auto-double");
            foreach (var f in RequireManualResult())
                yield return f;
            foreach (var f in Act("dismissLesson", doubleFilm ? 70 : 6))
                yield return f;
            if (!Text("lessonTitle").Contains("レベルアップ") || Active() || Waiting())
                throw new Exception("Double blow displaced the level-up lesson");
            foreach (var f in Act("dismissLesson", doubleFilm ? 48 : 5))
                yield return f;
            if (doubleFilm)
            {
                recorder.Dispose();
                recorder = null;
                yield break;
            }
            foreach (var f in RequireManualResult())
                yield return f;
            foreach (var f in Act("next"))
                yield return f;
            foreach (var f in Start(117, carried: true))
                yield return f;
            foreach (var f in Hold(105))
                yield return f;
            if (!Active() || !Waiting() || root.Q("lessonTip") != null)
                throw new Exception("A repeated double blow stopped auto or repeated its lesson");

            // A result tip holds the result without forgetting the player's choice.
            foreach (var f in ReloadFromSnapshot(Save(tips: 8)))
                yield return f;
            foreach (var f in Start(2))
                yield return f;
            foreach (var f in Act("auto"))
                yield return f;
            for (int i = 0; i < 300 && Active() && !Waiting(); i++)
                yield return null;
            foreach (var f in Hold(6))
                yield return f;
            if (root.Q<Label>("lessonTitle")?.text.Contains("レベルアップ") != true)
                throw new Exception("Missing ordinary victory tip");
            foreach (var f in RequireManualResult())
                yield return f;
            foreach (var f in Act("dismissLesson"))
                yield return f;
            foreach (var f in RequireManualResult())
                yield return f;
            foreach (var f in Act("continue"))
                yield return f;
            if (!Active() || Paused() || Waiting() || arena.Active)
                throw new Exception("Manual continue after a lesson did not resume auto");

            // In a longer battle the player must also have time to read the lesson.
            foreach (var f in ReloadFromSnapshot(Save(0, tips: 8)))
                yield return f;
            foreach (var f in Spar(10))
                yield return f;
            foreach (var f in Act("auto", 195))
                yield return f;
            if (Active() || arena.Active || !Text("lessonTitle").Contains("二連強打"))
                throw new Exception("Missed branch lesson mid-fight");
            CheckLessonBounds("double-in-battle", "slash");
            Capture("double-in-battle");
            foreach (var f in Act("lessonSkip"))
                yield return f;
            foreach (var f in Act("skipLesson", 32))
                yield return f;
            if (!Paused() || Active() || arena.Active || root.Q("lessonTip") != null)
                throw new Exception("Skipping the branch tip resumed auto");
            // A pending route choice would otherwise cover the first branch lesson.
            foreach (var f in ReloadFromSnapshot(Save(tips: 8)))
                yield return f;
            screen.ReplayCard = new EncounterCard
            {
                site = "tower",
                stars = 2,
                title = "修行者の塔",
                floor = 1,
                foe = new FieldEnemy
                {
                    species = 1,
                    guise = 1,
                    name = "スライム",
                    hp = 1,
                    speed = 10,
                    level = 1,
                },
            };
            foreach (var f in Start(117))
                yield return f;
            screen.ReplayExplore(
                new JourneyState
                {
                    prompt = "tower",
                    floor = 1,
                    tower_points = new[] { 5, 10, 15, 20, 50 },
                }
            );
            foreach (var f in WaitForIntro())
                yield return f;
            foreach (var f in Act("auto", 250))
                yield return f;
            if (
                Active()
                || root.Q("journalShade") != null
                || !Text("lessonTitle").Contains("二連強打")
            )
                throw new Exception("The route choice covered the double blow tip");
            foreach (var f in Act("dismissLesson", 8))
                yield return f;
            if (root.Q("doorleft") == null || Active() || Waiting())
                throw new Exception("The route choice didn't wait for acknowledgement");
            screen.ReplayRequest = (rpc, body) =>
            {
                if (rpc != "explore" || !body.Contains("\"choice\":\"left\""))
                    throw new Exception("The tower door choice was lost");
                return JsonUtility.ToJson(
                    new ExplorationResult { journey = new JourneyState(), prize = "climb" }
                );
            };
            foreach (var f in Act("doorleft", 8))
                yield return f;
            screen.ReplayRequest = null;
            foreach (var f in RequireManualResult())
                yield return f;
            foreach (var f in Act("next"))
                yield return f;
            Debug.Log(
                "Automatic tutorial stops passed: ordinary, branch, chained, repeat, skip and tower"
            );
        }

        IEnumerable RequireManualResult(bool paused = true)
        {
            var round = Text("round");
            CheckAutoStopAudio(true);
            if (Active() || Paused() != paused || Waiting() || B("continue").text != "戦闘を続ける")
                throw new Exception("Unexpected auto state at a stop: " + B("auto").text);
            foreach (var f in Hold(100))
                yield return f;
            if (
                Active()
                || Paused() != paused
                || Waiting()
                || arena.Active
                || Text("round") != round
            )
                throw new Exception("The next fight started after an automatic stop");
        }

        foreach (var f in ReloadFromSnapshot(Save()))
            yield return f;
        foreach (var f in Start(2))
            yield return f;
        if (film)
            recorder = new ReplayCapture("Logs/auto-replay");
        foreach (
            var f in WorldViews(
                film,
                "auto-off",
                48,
                CheckHeader,
                "auto",
                "speed",
                "round",
                "slash",
                "flee"
            )
        )
            yield return f;
        if (Text("round").Contains("TURN 02"))
            throw new Exception("Automatic combat before enabling");
        Press("auto");
        foreach (var f in Hold(5))
            yield return f;
        Capture("auto-on");
        bool strong = false;
        int[] seeds = { 2, 1181120838, 95, 2 };
        for (int run = 0; run < 3; run++)
        {
            var foe = screen.CurrentFoe;
            var funds = screen.ReplayInventory.Gold;
            var before = screen.Player;
            var reference = new Duel(
                before,
                screen.Equipment,
                foe,
                seeds[run],
                screen.CurrentHp,
                screen.CurrentMp
            );
            while (!reference.Finished && reference.Turn < 40)
                reference.Resolve(reference.CanStrongBlow ? Move.StrongBlow : Move.Slash);
            if (reference.Rival != 0)
                throw new Exception("Auto fixture failed " + foe.Name);
            if (run == 1)
            {
                foreach (var f in Act("speed", 3))
                    yield return f;
                if (!B("speed").text.EndsWith("2"))
                    throw new Exception("Speed did not change");
                Capture("auto-next");
            }
            if (run == 2 && (foe.Kind != Species.Mimic || !arena.Introducing))
                throw new Exception("Special arrival skipped");
            int ticks = 0;
            while (Active() && !Waiting() && ++ticks < 1700)
            {
                if (arena.Introducing && arena.Active)
                    throw new Exception("Auto lost or interrupted arrival");
                if (
                    arena.Active
                    && arena.Action.Heavy
                    && arena.Action.Skill == null
                    && !arena.Action.Enemy
                )
                {
                    if (!strong && arena.Time > .68f)
                    {
                        Capture("auto-skill");
                        strong = true;
                    }
                }
                yield return null;
            }
            if (
                !Active()
                || !Waiting()
                || arena.Active
                || B("continue").text != "戦闘を続ける　3秒"
                || screen.CurrentHp != reference.Hero
                || screen.CurrentMp != reference.Mana
                || screen.ReplayInventory.Gold != funds + foe.Gold
                || screen.Player.Experience
                    != before.Experience + before.BattleExperience(foe.Experience)
                || screen.Player.Training.Earned != before.Training.Earned + foe.JobPoints
            )
                throw new Exception(
                    "Automated field settlement mismatch "
                        + foe.Name
                        + " "
                        + HP
                        + " "
                        + MP
                        + " "
                        + B("continue").text
                );
            CheckAutoStopAudio(false);
            screen.ReplaySeed = seeds[run + 1];
            if (run == 2)
                screen.ReplayCard = Forest();
            int start = Time.frameCount;
            for (int f = 0; f < 90; f++)
            {
                int expected = 3 - f / 30;
                if (
                    !Waiting()
                    || !B("continue").text.EndsWith(expected + "秒")
                    || screen.CurrentFoe != foe
                    || screen.ReplayInventory.Gold != funds + foe.Gold
                )
                    throw new Exception(
                        $"Countdown at frame {f} under {B("speed").text}: {B("continue").text}, rival {screen.CurrentFoe.Name}"
                    );
                if (f == 18 || f == 44 || f == 77)
                {
                    if (B("continue").isElided || root.Q("autoProgress").worldBound.width <= 0)
                        throw new Exception("Countdown clipped");
                    Capture($"auto-wait-{run}-{expected}");
                }
                yield return null;
            }
            if (
                Time.frameCount - start != 90
                || !Active()
                || Waiting()
                || screen.CurrentFoe == foe
                || (
                    run == 2
                        ? screen.CurrentFoe.Site != "forest"
                        : !Text("round").Contains($"第{run + 2}戦")
                )
            )
                throw new Exception(
                    $"Next foe did not arrive at 3 seconds {Time.frameCount - start} {Text("round")}"
                );
            Debug.Log(
                $"Automatic continuation at {B("speed").text}: {Time.frameCount - start} frames at 30 fps"
            );
        }
        if (!strong)
            throw new Exception("No automatic Strong Blow");
        // The mimic continues into a location encounter. Only the latter stops.
        foreach (var f in WaitForIntro())
            yield return f;
        for (int i = 0; i < 800 && Active() && !Waiting(); i++)
            yield return null;
        if (!Paused() || Waiting() || !B("continue").enabledSelf)
            throw new Exception("Forest encounter did not pause on victory");
        foreach (var f in Hold(42))
            yield return f;
        var settled = TownInventory.TestSnapshot;
        foreach (
            var f in WorldViews(
                film,
                "auto-stopped",
                104,
                CheckHeader,
                "speed",
                "auto",
                "continue",
                "next"
            )
        )
            yield return f;
        if (
            Active()
            || Waiting()
            || B("continue").text != "戦闘を続ける"
            || TownInventory.TestSnapshot != settled
        )
            throw new Exception("A site victory left a pending continuation");
        if (film)
        {
            foreach (var f in Act("next", 55))
                yield return f;
            recorder.Dispose();
            recorder = null;
            yield break;
        }

        foreach (var f in Hold(100))
            yield return f;
        if (
            TownInventory.TestSnapshot != settled
            || arena.Active
            || !B("continue").enabledInHierarchy
        )
            throw new Exception("Paused auto continued after 3 seconds");
        if (!Paused())
            throw new Exception("Forest result lost the auto preference");
        // A single tap on paused ON must switch it off, never start the timer.
        foreach (var f in Act("auto"))
            yield return f;
        foreach (var f in RequireManualResult(paused: false))
            yield return f;
        if (B("auto").text != "オート")
            throw new Exception("Manual OFF was ignored");
        foreach (var f in Act("auto", 30))
            yield return f;
        screen.ReplaySeed = 1181120838;
        foreach (var f in Act("continue", 3))
            yield return f;
        if (!Active() || Waiting() || screen.CurrentFoe.Kind != Species.Tortoise)
            throw new Exception("Early continue failed");
        while (!arena.Active)
            yield return null;
        foreach (var f in Act("auto", 2))
            yield return f;
        foreach (var f in Act("next", 96))
            yield return f;
        if (Active() || Waiting() || arena.Active || !Text("round").Contains("TURN 02"))
            throw new Exception("Toggling off during a strike failed");
        foreach (var f in Act("auto", 2))
            yield return f;
        foreach (var f in Act("slash", 2))
            yield return f;
        if (Active() || !arena.Active)
            throw new Exception("Manual attack failed to take control");
        foreach (var f in Act("next"))
            yield return f;

        IEnumerable CheckEnd(string test)
        {
            int frames = 0;
            while (Active() && ++frames < 2200)
                yield return null;
            var stable = TownInventory.TestSnapshot;
            foreach (var f in Hold(94))
                yield return f;
            if (
                Active()
                || Waiting()
                || B("auto").enabledSelf
                || arena.Active
                || B("continue").resolvedStyle.display != DisplayStyle.None
                || root.Q("hud").resolvedStyle.display == DisplayStyle.None
                || B("next").text != "街に戻る"
                || stable != TownInventory.TestSnapshot
            )
                throw new Exception(test + " failed to stop");
            foreach (var f in Act("next"))
                yield return f;
        }
        // A rare in the field advances on its own. A site needs confirmation.
        foreach (bool location in new[] { false, true })
        {
            foreach (var f in ReloadFromSnapshot(Save(4800)))
                yield return f;
            if (location)
            {
                screen.ReplayCard = Forest();
            }
            foreach (var f in Start(location ? 2 : 435800))
                yield return f;
            if (location)
            {
                foreach (var f in WaitForIntro())
                    yield return f;
            }
            else if (screen.CurrentFoe.Kind != Species.StarStag)
                throw new Exception("Missing star stag");
            Press("auto");
            while (Active() && !Waiting())
                yield return null;
            if (
                screen.Player.Training.Earned != 11
                || !B("continue").enabledSelf
                || root.Q("lessonTip") != null
            )
                throw new Exception("Special auto fight interrupted: " + Text("round"));
            screen.ReplaySeed = 2;
            if (location)
            {
                foreach (var f in RequireManualResult())
                    yield return f;
                Capture("auto-stop-forest");
                foreach (var f in Act("continue"))
                    yield return f;
            }
            else
            {
                if (!Active() || !Waiting() || Paused())
                    throw new Exception("Star stag stopped auto");
                CheckAutoStopAudio(false);
                foreach (var f in Hold(40))
                    yield return f;
                Capture("auto-wait-stag");
                foreach (var f in Hold(50))
                    yield return f;
            }
            if (!Active() || Paused() || Waiting() || screen.CurrentFoe.Kind != Species.Slime)
                throw new Exception("Auto did not resume after continuing a special result");
            CheckAutoStopAudio(false);
            for (int i = 0; i < 300 && Active() && !Waiting(); i++)
                yield return null;
            if (!Waiting() || screen.Player.Training.Earned != 12)
                throw new Exception("The next ordinary battle did not play and settle on auto");
        }
        Debug.Log("Auto and gong checks passed for mimic, star stag and forest");
        foreach (var f in ReloadFromSnapshot(Save(0, 89, 0)))
            yield return f;
        foreach (var f in Start(2040158077))
            yield return f;
        Press("auto");
        foreach (var f in CheckEnd("Defeat"))
            yield return f;
        if (screen.ReplayInventory.Gold != 521)
            throw new Exception("Defeat earned gold");
        foreach (var f in ReloadFromSnapshot(Save(1600)))
            yield return f;
        foreach (var f in Spar(2))
            yield return f;
        Press("auto");
        foreach (var f in CheckEnd("Duel"))
            yield return f;
        foreach (var f in ReloadFromSnapshot(Save(1600, quest: true)))
            yield return f;
        foreach (var f in Act("tavern"))
            yield return f;
        screen.ReplaySeed = 54321;
        foreach (var f in Act("startHunt"))
            yield return f;
        Press("auto");
        foreach (var f in CheckEnd("Hunt"))
            yield return f;
        if (screen.ReplayInventory.HuntStatus("blackhorn") != HuntState.Cleared)
            throw new Exception("Quest did not complete");
        foreach (var f in ReloadFromSnapshot(Save(1600)))
            yield return f;
        foreach (var f in Start(2))
            yield return f;
        foreach (var f in Act("auto", 2))
            yield return f;
        foreach (var f in Act("flee"))
            yield return f;
        foreach (var f in CheckEnd("Escape"))
            yield return f;
        foreach (var f in ReloadFromSnapshot(Save(3000)))
            yield return f;
        foreach (var f in Start(5979825, "mine"))
            yield return f;
        Press("auto");
        while (!Waiting() && Active())
            yield return null;
        if (!Waiting() || screen.Player.Training.Earned != 12)
            throw new Exception("Mine auto missed two job points");
        foreach (var f in Hold(41))
            yield return f;
        screen.SendMessage("OnApplicationPause", true);
        foreach (var f in Hold(100))
            yield return f;
        if (!Waiting() || !B("continue").text.EndsWith("2秒"))
            throw new Exception("Countdown ran in background");
        screen.SendMessage("OnApplicationPause", false);
        foreach (var f in Hold(45))
            yield return f;
        if (!B("continue").text.EndsWith("1秒"))
            throw new Exception("Countdown did not resume");
        var back = B("next");
        var mouse = new Event
        {
            type = EventType.MouseDown,
            mousePosition = back.worldBound.center,
            button = 0,
            clickCount = 1,
        };
        using (var down = PointerDownEvent.GetPooled(mouse))
            back.SendEvent(down);
        foreach (var f in Hold(18))
            yield return f;
        if (!Waiting())
            throw new Exception("Continued despite a press on Return");
        mouse.type = EventType.MouseUp;
        using (var up = PointerUpEvent.GetPooled(mouse))
            back.SendEvent(up);
        foreach (var f in Hold(100))
            yield return f;
        if (Active() || Waiting() || root.Q("hud").resolvedStyle.display != DisplayStyle.None)
            throw new Exception("Town return during automatic countdown failed");
        // The choice survives the town. The next sortie resumes automatically.
        foreach (var f in Start(2, carried: true))
            yield return f;
        // The carried auto plays the first move by itself. A strong hero may win on
        // turn 1, so check that a move was played, not that the turn advanced.
        string rivalStart = Rival;
        int carriedFrames = 0;
        while (Rival == rivalStart && !Waiting() && ++carriedFrames < 300)
            yield return null;
        if (!Active() || (Rival == rivalStart && !Waiting()))
            throw new Exception("Auto did not resume after returning to town");
        foreach (var f in Hold(2))
            yield return f;
        while (arena.Active)
            yield return null;
        // After a turn-1 win, continue by hand. That keeps auto on.
        if (Waiting())
        {
            foreach (var f in Act("continue"))
                yield return f;
            // Auto waits for the entrance and then .55 s, so the press lands first.
            while (arena.Introducing)
                yield return null;
        }
        if (!Active())
            throw new Exception("Manual continue stopped the carried auto");
        foreach (var f in Act("slash"))
            yield return f;
        if (Active())
            throw new Exception("Manual attack did not end the carried auto");
        // A new draw can legitimately return the same enemy. Measure the
        // round and the settlement, independent of identity and playback speed.
        foreach (var f in ReloadFromSnapshot(Save(9900)))
            yield return f;
        foreach (var f in Start(2))
            yield return f;
        Press("auto");
        int roundIndex = 1;
        float originalDelta = Time.captureDeltaTime;
        try
        {
            foreach (int fps in new[] { 60, 120 })
            {
                while (Active() && !Waiting())
                    yield return null;
                if (!Waiting() || screen.Player.Training.Earned != 10 + roundIndex)
                    throw new Exception("Repeated foe did not settle once");
                Time.captureDeltaTime = 1f / fps;
                int frame = Time.frameCount;
                for (int elapsed = 0; elapsed < fps * 3; elapsed++)
                {
                    if (elapsed == fps / 2)
                        Press("speed");
                    if (!Waiting() || !B("continue").text.EndsWith((3 - elapsed / fps) + "秒"))
                        throw new Exception($"Countdown drift at {fps} fps on frame {elapsed}");
                    yield return null;
                }
                Time.captureDeltaTime = originalDelta;
                roundIndex++;
                if (
                    Waiting()
                    || !Active()
                    || screen.CurrentFoe.Kind != Species.Slime
                    || !Text("round").Contains($"第{roundIndex}戦")
                    || Time.frameCount - frame != 3 * fps
                )
                    throw new Exception($"Failed to redraw the same species at {fps} fps");
                Debug.Log(
                    $"Automatic continuation with speed switch: {Time.frameCount - frame} frames at {fps} fps"
                );
            }
        }
        finally
        {
            Time.captureDeltaTime = originalDelta;
        }

        foreach (var f in ReloadFromSnapshot(Save(tips: 4)))
            yield return f;
        foreach (var f in Start(2))
            yield return f;
        // The first tip covers the gauge row, so auto beside the gauge is hidden by the
        // card. Turn it on from the keyboard instead of a pointer.
        using (var submit = NavigationSubmitEvent.GetPooled())
        {
            submit.target = B("auto");
            B("auto").SendEvent(submit);
        }
        foreach (var f in Hold(2))
            yield return f;
        if (!Active())
            throw new Exception("Keyboard submit did not turn on auto under the guide");
        foreach (var f in Act("lessonSkip", 100))
            yield return f;
        if (!Active() || arena.Active || !Text("round").Contains("TURN 01"))
            throw new Exception("Guide dialog did not pause auto");
        foreach (var f in Act("keepGuide", 24))
            yield return f;
        if (!arena.Active)
            throw new Exception("Guide dialog kept auto paused");
        Debug.Log(
            "Automatic combat checks passed: move choice, charge, settlement, real-time countdown, manual override, defeat, escape, duel, quest, mine, town and guide"
        );
    }
}
