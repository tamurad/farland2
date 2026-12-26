using System;
using System.Collections;
using System.IO;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    [Serializable]
    sealed class BoostTrip
    {
        public string before,
            after;
        public EncounterCard[] cards;
    }

    // All durations and transitions come from the same rollback-only DB run
    // that checks reservation reuse, the weighted roll and settlement.
    static IEnumerable CheckSuperBoost(bool film)
    {
        var trip = JsonUtility.FromJson<BoostTrip>(File.ReadAllText("Logs/super-boost.json"));
        var root = doc.rootVisualElement;
        string Label(string name) => root.Q<Label>(name).text;
        bool Waiting() => root.Q("continue").ClassListContains("counting");
        IEnumerable Hold(int frames)
        {
            for (int i = 0; i < frames; i++)
                yield return null;
        }
        IEnumerable Start(int n)
        {
            var state = JsonUtility.FromJson<CloudState>(n == 0 ? trip.before : trip.after);
            foreach (
                var step in ReloadFromSnapshot(JsonUtility.ToJson(TownInventory.FromCloud(state)))
            )
                yield return step;
            screen.ReplayExplore(state.journey);
            Duel.PlainReplay = false;
            screen.ReplaySeed = 1643;
            screen.ReplayCard = trip.cards[n];
            if (n == 10)
            {
                Press("journal");
                foreach (var step in Hold(5))
                    yield return step;
                if (
                    !Label("journalBoost").Contains("超ブースト ×2")
                    || !Label("journalBoost").Contains("50 戦")
                )
                    throw new Exception("Missing super boost after reload");
                Capture("boost-journal");
                Press("journalBack");
                foreach (var step in Hold(5))
                    yield return step;
            }
            Press("depart");
            yield return null;
            Press("grassland");
            foreach (var step in Hold(26))
                yield return step;
        }
        void CheckBand(string shot)
        {
            var bar = root.Q("boostRibbon");
            if (
                bar.resolvedStyle.display != DisplayStyle.Flex
                || bar.worldBound.Overlaps(root.Q("round").worldBound)
                || bar.worldBound.Overlaps(root.Q("expeditionBar").worldBound)
            )
                throw new Exception("Boost band overlaps another row at " + shot);
            float x = bar.worldBound.xMin;
            foreach (var id in new[] { "boostTitle", "boostOdds", "boostRemaining" })
            {
                var label = root.Q<Label>(id);
                if (
                    label.isElided
                    || label.worldBound.xMin < x - 1
                    || label.worldBound.xMax > bar.worldBound.xMax + 1
                    || label.resolvedStyle.fontSize < 24
                )
                    throw new Exception("Clipped boost label " + id + " at " + shot);
                x = label.worldBound.xMax;
            }
        }
        var original = Resources.Load<AudioClip>("battle2");
        int cursor = -1;
        void CheckMusic(bool super)
        {
            var song = screen.ReplayBoostAudio;
            if (
                super
                && (
                    !song
                    || song.clip != original
                    || !song.clip
                    || song.clip.channels != 2
                    || song.clip.length < 230
                    || !song.loop
                    || song.mute
                    || Mathf.Abs(song.volume - .14f) > .001f
                    || (film && !song.isPlaying)
                )
            )
                throw new Exception("Missing original battle 2 music during super boost");
            if (film && super)
            {
                if (song.timeSamples < cursor)
                    throw new Exception("Battle 2 restarted during the streak");
                cursor = song.timeSamples;
            }
            if (!super && song && (song.isPlaying || song.volume > 0))
                throw new Exception("Super boost music leaked into the field or town");
        }
        IEnumerable Win()
        {
            Press("auto");
            for (int i = 0; i < 480 && !Waiting(); i++)
                yield return null;
            if (!Waiting())
                throw new Exception("Boost interrupted the normal auto countdown");
            foreach (var step in Hold(22))
                yield return step;
        }

        foreach (var step in Start(0))
            yield return step;
        if (film)
            recorder = new ReplayCapture("Logs/boost-replay");
        foreach (
            var step in WorldViews(
                film,
                "boost-normal",
                42,
                CheckBand,
                "boostRibbon",
                "slash",
                "auto"
            )
        )
            yield return step;
        CheckMusic(false);
        screen.ReplayCard = trip.cards[1];
        foreach (var step in Win())
            yield return step;
        if (
            Label("boostTitle") != "超ブースト中"
            || Label("boostOdds") != "特殊エリア ×2"
            || Label("boostRemaining") != "残り 50 戦"
            || Label("explorationMode") != "通常 +7戦"
        )
            throw new Exception(
                "Wrong super boost entry or queued turns: " + Label("boostRemaining")
            );
        CheckMusic(true);
        Capture("boost-entry");
        int position = screen.ReplayBoostAudio.timeSamples;
        for (int i = 0; i < 100 && Waiting(); i++)
            yield return null;
        if (Waiting() || !root.Q("auto").ClassListContains("running"))
            throw new Exception("Auto did not continue into super boost");
        foreach (var step in Hold(6))
            yield return step;
        CheckMusic(true);
        if (film && screen.ReplayBoostAudio.timeSamples <= position)
            throw new Exception("Super boost restarted the track on the next enemy");
        Capture("boost-active");
        for (int i = 0; i < 480 && !Waiting(); i++)
            yield return null;
        if (!Waiting() || Label("boostRemaining") != "残り 49 戦")
            throw new Exception("Did not spend exactly one super turn");
        screen.ReplayCard = trip.cards[14];
        for (int i = 0; i < 100 && screen.CurrentFoe?.Site != "forest"; i++)
        {
            CheckMusic(true);
            yield return null;
        }
        if (screen.CurrentFoe?.Site != "forest")
            throw new Exception("Auto did not reach the boosted forest");
        int introPosition = cursor;
        foreach (var step in WaitForIntro())
        {
            CheckMusic(true);
            yield return step;
        }
        if (film && cursor <= introPosition)
            throw new Exception("Special encounter paused the boost track");
        var ribbon = root.Q("boostRibbon");
        if (!ribbon.ClassListContains("super") || ribbon.ClassListContains("held"))
            throw new Exception("Super boost frame lost on entering the forest");
        Capture("boost-forest");
        for (int i = 0; i < 720 && !root.Q("auto").ClassListContains("paused"); i++)
        {
            CheckMusic(true);
            yield return null;
        }
        if (Waiting() || Label("boostRemaining") != "残り 48 戦" || arena.RewardTime < 0)
            throw new Exception("Forest did not stop auto after one boosted turn");
        foreach (var step in Hold(108))
        {
            CheckMusic(true);
            yield return step;
        }
        Capture("boost-forest-win");
        Press("next");
        foreach (var step in Hold(30))
            yield return step;
        CheckMusic(false);
        if (film)
        {
            recorder.Dispose();
            recorder = null;
            yield break;
        }
        foreach (var step in Start(10))
            yield return step;
        CheckMusic(true);
        foreach (
            var step in WorldViews(
                false,
                "boost-last",
                0,
                CheckBand,
                "boostRibbon",
                "slash",
                "auto"
            )
        )
            yield return step;
        foreach (var step in Win())
            yield return step;
        if (
            Label("boostTitle") != "ブースト中"
            || Label("boostOdds") != "特殊エリア ×1.5"
            || Label("boostRemaining") != "残り 7 戦"
        )
            throw new Exception("Normal boost did not resume");
        CheckMusic(false);
        if (root.Q("boostRibbon").ClassListContains("super"))
            throw new Exception("Super boost frame remained after the super boost ended");
        Capture("boost-normal-again");
        foreach (var step in Start(12))
            yield return step;
        if (Label("boostOdds") != "一時休止中" || Label("boostRemaining") != "残り 4 戦")
            throw new Exception("Rush did not suspend the super boost");
        CheckMusic(true);
        Capture("boost-held");
        foreach (var step in Win())
            yield return step;
        if (Label("boostOdds") != "特殊エリア ×2" || Label("boostRemaining") != "残り 4 戦")
            throw new Exception("Rush consumed a super turn");
        CheckMusic(true);

        // A monochrome phantom suppresses the battle effects. A top-tier
        // reward normally mutes the field. Neither may silence battle 2.
        foreach (var step in Start(15))
            yield return step;
        if (screen.CurrentFoe?.Mechanic != "white")
            throw new Exception("Missing silent phantom");
        foreach (var step in WaitForIntro())
        {
            CheckMusic(true);
            yield return step;
        }
        CheckMusic(true);
        Press("facePhantom");
        foreach (var step in Hold(12))
        {
            CheckMusic(true);
            yield return step;
        }
        foreach (var step in Start(16))
            yield return step;
        Press("auto");
        for (int i = 0; i < 480 && arena.RewardTime < .5f; i++)
        {
            CheckMusic(true);
            yield return null;
        }
        if (arena.RewardTime < .5f)
        {
            Capture("failed-boost-loot");
            throw new Exception(
                "Missing top-tier reward: " + Label("round") + "/" + root.Q<Button>("auto").text
            );
        }
        CheckMusic(true);
        foreach (var step in Hold(85))
            yield return step;
        Press("next");
        foreach (var step in Hold(6))
            yield return step;
        screen.ReplaySeed = null;
        Debug.Log(
            "Super boost passed: entry, 50 turns, auto continuation, music, HUD, queued boost, rush, town and reload"
        );
    }
}
