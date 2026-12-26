using System;
using System.Collections;
using System.Collections.Generic;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;

public static partial class BattleCheck
{
    // The five sites with their own battle music in the original game.
    static IEnumerable CheckSiteMusic()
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
        var field = TownLayout.Load(TownLayout.Start).field.music;
        string snapshot = JsonUtility.ToJson(screen.ReplayInventory);
        AudioSource Field() =>
            Array.Find(screen.GetComponents<AudioSource>(), a => a.loop && a.clip == field);
        bool Playing() => screen.ReplaySiteAudio && screen.ReplaySiteAudio.volume > 0;
        IEnumerable Wait(int n)
        {
            for (int i = 0; i < n; i++)
                yield return null;
        }
        foreach (string id in new[] { "sky", "izayoi", "forge", "abyss", "desert", "falls" })
        {
            foreach (var step in ReloadFromSnapshot(snapshot))
                yield return step;
            Duel.PlainReplay = false;
            var card = JsonUtility.FromJson<EncounterCard>(
                JsonUtility.ToJson(Array.Find(fixtures.cards, c => c.site == id))
            );
            // The original site theme also plays over a running super boost.
            bool super = id == "izayoi";
            card.boost = card.super_boost = super ? 5 : 0;
            card.next_boost = card.next_super_boost = card.lost_boost = card.lost_super_boost =
                super ? 4 : 0;
            screen.ReplayCard = card;
            screen.ReplaySeed = 2;
            Press("depart");
            yield return null;
            Press("grassland");
            if (id is "abyss" or "desert")
            {
                foreach (var step in Wait(30))
                    yield return step;
                if (Playing() || Field().volume > .001f)
                    throw new Exception("Music during the silent warning before " + id);
            }
            foreach (var step in WaitForIntro())
                yield return step;
            if (!songs.TryGetValue(id, out var song))
            {
                if (Playing() || Field().volume < .1f)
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
                || super && (!screen.ReplayBoostAudio || screen.ReplayBoostAudio.volume > .001f)
            )
                throw new Exception(
                    $"Wrong theme at {id}: {audio?.clip?.name} {audio?.volume} field {Field()?.volume}"
                );
            if (id == "forge")
            {
                // Swap in an ordinary foe: the theme must fade out to the field track.
                card.site = null;
                foreach (var step in Wait(20))
                    yield return step;
                if (Playing() || Field().volume < .1f)
                    throw new Exception("Site theme did not return to the field music");
            }
            Debug.Log($"Site theme {id}: {song.clip} at {audio.volume:F2}");
        }
        foreach (var step in ReloadFromSnapshot(snapshot))
            yield return step;
        if (Playing())
            throw new Exception("Site theme leaked into town");
        Debug.Log("Site music passed: 5 sites, silent warnings, super boost, field and town");
    }
}
