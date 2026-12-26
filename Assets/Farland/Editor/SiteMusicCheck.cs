using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;

public static partial class BattleCheck
{
    // The five rare site themes override a boost up to the next encounter.
    static IEnumerable CheckSiteMusic(bool film)
    {
        var songs = new Dictionary<string, (string clip, float length)>
        {
            ["sky"] = ("star", 420),
            ["izayoi"] = ("star", 420),
            ["forge"] = ("stone", 116),
            ["abyss"] = ("kokushi", 128),
            ["desert"] = ("desert", 260),
        };
        var fixtures = ReadEncounterCases() ?? throw new Exception("Use -withEncounterFixtures");
        var trip = JsonUtility.FromJson<BoostTrip>(File.ReadAllText("Logs/super-boost.json"));
        var field = TownLayout.Load(TownLayout.Start).field.music;
        var inventory = TownInventory.FromCloud(JsonUtility.FromJson<CloudState>(trip.after));
        JsonUtility.FromJsonOverwrite("{\"experience\":4800}", inventory);
        string snapshot = JsonUtility.ToJson(inventory);
        AudioSource Field() =>
            Array.Find(screen.GetComponents<AudioSource>(), a => a.loop && a.clip == field);
        bool Playing() => screen.ReplaySiteAudio && screen.ReplaySiteAudio.volume > 0;
        bool BoostSong() => screen.ReplayBoostAudio && screen.ReplayBoostAudio.volume > .1f;
        IEnumerable Wait(int n)
        {
            for (int i = 0; i < n; i++)
                yield return null;
        }
        IEnumerable CheckWarning(string id)
        {
            // The warning lasts 1.45 s. Check the first second including entry.
            foreach (var step in Wait(30))
            {
                yield return step;
                if (
                    Playing()
                    || Field().volume > .001f
                    || (screen.ReplayBoostAudio && screen.ReplayBoostAudio.volume > .001f)
                )
                    throw new Exception("Music during the silent warning before " + id);
            }
        }
        IEnumerable Win()
        {
            for (int turn = 0; turn < 6 && arena.RivalAlive; turn++)
            {
                Press("slash");
                yield return null;
                if (screen.Animating && !film)
                    Press("next");
                for (int frame = 0; frame < 300 && screen.Animating; frame++)
                    yield return null;
                foreach (var step in Wait(3))
                    yield return step;
            }
            if (arena.RivalAlive || arena.RewardTime < 0)
                throw new Exception("Could not reach site music result");
            foreach (var step in Wait(86))
                yield return step;
        }

        // Play a complete streak in the recording. In tests, also use up the
        // last turn in each site and make sure battle 2 never comes back.
        foreach (
            string id in film
                ? new[] { "forge" }
                : new[] { "sky", "izayoi", "forge", "abyss", "desert", "falls" }
        )
        foreach (int turns in film ? new[] { trip.cards[1].next_super_boost } : new[] { 5, 1, 0 })
        {
            foreach (var step in ReloadFromSnapshot(snapshot))
                yield return step;
            Duel.PlainReplay = false;
            var card = Array.Find(fixtures.cards, c => c.site == id);
            bool themed = songs.TryGetValue(id, out var song);
            int queued = film ? trip.cards[1].next_boost - turns : 0;
            card.super_boost = turns;
            card.boost = turns + queued;
            card.next_super_boost = card.lost_super_boost = Math.Max(0, turns - 1);
            card.next_boost = card.lost_boost = card.next_super_boost + queued;
            screen.ReplayCard = film ? trip.cards[1] : card;
            screen.ReplaySeed = 1643;
            Press("depart");
            yield return null;
            if (film)
                recorder = new ReplayCapture("Logs/theme-replay");
            Press("grassland");
            int cursor = 0;
            if (film)
            {
                foreach (var step in Wait(55))
                    yield return step;
                if (!BoostSong())
                    throw new Exception("Missing battle 2 before the site");
                foreach (var step in Win())
                    yield return step;
                cursor = screen.ReplayBoostAudio.timeSamples;
                card.pity = trip.cards[1].next_pity;
                card.next_pity = card.pity - 1;
                card.gauge = trip.cards[1].next_gauge;
                card.next_gauge = card.gauge + card.gauge_gain;
                screen.ReplayCard = card;
                Press("continue");
            }
            if (id is "abyss" or "desert")
                foreach (var step in CheckWarning(id))
                    yield return step;
            foreach (var step in WaitForIntro())
                yield return step;
            if (!themed)
            {
                if (Playing() || BoostSong() != (turns > 0) || (turns == 0 && Field().volume < .1f))
                    throw new Exception("Unexpected site theme at " + id);
                continue;
            }
            var audio = screen.ReplaySiteAudio;
            if (
                !audio
                || audio.clip != Resources.Load<AudioClip>(song.clip)
                || !audio.clip
                || audio.clip.channels != 2
                || audio.clip.length < song.length
                || !audio.loop
                || audio.mute
                || audio.volume < .18f
                || audio.volume > .31f
                || Field().volume > .001f
                || (turns > 0 && !screen.ReplayBoostAudio)
                || (screen.ReplayBoostAudio && screen.ReplayBoostAudio.volume > .001f)
            )
                throw new Exception($"Wrong theme at {id}: {audio?.clip?.name} {audio?.volume}");
            var boost = screen.ReplayBoostAudio;
            foreach (var step in Wait(film ? 37 : 6))
                yield return step;
            foreach (var step in Win())
                yield return step;
            if (!Playing() || BoostSong() || Field().volume > .001f)
                throw new Exception("Theme left before continuing from " + id);
            if (film && (boost.timeSamples <= cursor || !audio.isPlaying))
                throw new Exception("Site did not keep the boost cursor running");
            if (film)
                cursor = boost.timeSamples;
            // Check jumps with a shared theme and with a different one. Even a
            // single frame of the underlying track would be audible between sites.
            if (!film && turns == 5 && id is "sky" or "izayoi" or "abyss")
            {
                string target = id switch
                {
                    "sky" => "izayoi",
                    "izayoi" => "forge",
                    _ => "abyss",
                };
                var chained = Array.Find(fixtures.cards, c => c.site == target);
                chained.boost = chained.super_boost = card.next_super_boost;
                chained.next_boost = chained.next_super_boost = chained.boost - 1;
                screen.ReplayCard = chained;
                Press("continue");
                if (target == "abyss")
                    foreach (var step in CheckWarning(target))
                        yield return step;
                foreach (var step in WaitForIntro())
                {
                    if (
                        Field().volume > .001f
                        || boost.volume > .001f
                        || (target != "abyss" && !Playing())
                    )
                        throw new Exception($"Music gap from {id} to {target}");
                    yield return step;
                }
                if (!Playing() || audio.clip != Resources.Load<AudioClip>(songs[target].clip))
                    throw new Exception("Wrong theme on arrival in " + target);
                foreach (var step in Win())
                    yield return step;
                card = chained;
                Debug.Log($"Site music stayed exclusive from {id} to {target}");
            }
            var next = trip.cards[2];
            next.boost = card.next_boost;
            next.super_boost = card.next_super_boost;
            next.pity = card.next_pity;
            next.gauge = card.next_gauge;
            next.turns = card.next_duration;
            next.rush = card.next_mode;
            screen.ReplayCard = next;
            Press("continue");
            foreach (var step in Wait(film ? 96 : 25))
                yield return step;
            bool remains = turns > 1;
            if (
                Playing()
                || !string.IsNullOrEmpty(screen.CurrentFoe?.Site)
                || BoostSong() != remains
                || (Field().volume > .1f) == remains
                || (film && (cursor >= boost.timeSamples || screen.ReplayBoostAudio != boost))
            )
                throw new Exception(
                    $"Wrong track after {id} with {next.super_boost} super turns left"
                );
            Debug.Log(
                $"Site theme {id}: {song.clip} to {(remains ? "battle2" : "field")} (started with {turns} super turns)"
            );
            if (film)
            {
                recorder.Dispose();
                recorder = null;
            }
        }
        foreach (var step in ReloadFromSnapshot(snapshot))
            yield return step;
        screen.ReplaySeed = null;
        if (Playing() || BoostSong())
            throw new Exception("Battle track leaked into town");
        Debug.Log("Site music passed: rare themes, silent warnings, result, next battle and town");
    }
}
