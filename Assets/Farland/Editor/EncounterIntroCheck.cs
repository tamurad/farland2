using System;
using System.Collections;
using System.Collections.Generic;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    static void CheckLocationArt(EncounterCases fixtures)
    {
        var town = TownLayout.Load(TownLayout.Start);
        var images = new HashSet<(Texture2D, Rect)>();
        void Unique(EncounterScenery s, string id)
        {
            if (
                !s.Atlas
                || !images.Add((s.Atlas, s.Region))
                || s.Region.xMin < 0
                || s.Region.yMin < 0
                || s.Region.xMax > 1
                || s.Region.yMax > 1
            )
                throw new Exception("Missing or reused special background: " + id);
        }
        foreach (var c in fixtures.cards)
        {
            var landscape = EncounterScenery.ForBattle(town.field, c.foe.Create(c));
            Unique(landscape, c.site);
            var title = EncounterScenery.Load(c.site);
            if (!title.Atlas || !c.foe.Create(c).Visit
                && (title.Atlas == landscape.Atlas || landscape.Feet <= .5f))
                throw new Exception("Missing arrival or combat floor: " + c.site);
            if (c.site == "veteran" && !c.story.Contains("聖剣"))
                throw new Exception("Unexpected veteran scene: " + c.story);
        }
        foreach (var field in new[] { town.field, town.HuntField })
        {
            Unique(
                EncounterScenery.ForBattle(field, Opponent.Mimic(25000)),
                field.title + " mimic"
            );
            Unique(
                EncounterScenery.ForBattle(field, Opponent.Find(Species.StarStag)),
                field.title + " stag"
            );
            if (EncounterScenery.ForBattle(field, field.Encounter(2)).Atlas != null)
                throw new Exception("Normal enemy has a special background");
        }
        Debug.Log($"Encounter scenery checked {images.Count} distinct battle backgrounds");
    }

    // Verify the actual shader, not just the map of resource names.
    static void CheckBackdrop(EncounterScenery expected)
    {
        var sky = GameObject.Find("Haarlen/Landscape").GetComponent<MeshRenderer>().sharedMaterial;
        var rect = sky.GetVector("_PlaceRect");
        var uv = expected.Region;
        if (
            sky.GetTexture("_PlaceArt") != expected.Atlas
            || rect
                != (
                    expected.Atlas
                        ? new Vector4(uv.x, 1 - uv.y, uv.width, -uv.height)
                        : Vector4.zero
                )
        )
            throw new Exception("Battle material does not match the current opponent");
    }

    // Slow, opt-in visual pass. Only the compact assertions above run in the regular suite.
    static IEnumerable CheckArrivals(bool film)
    {
        var fixtures = LoadEncounterCases() ?? throw new Exception("Use -withEncounterFixtures");
        CheckLocationArt(fixtures);
        var town = TownLayout.Load(TownLayout.Start);
        string snapshot = JsonUtility.ToJson(screen.ReplayInventory);
        IEnumerable Wait(int n)
        {
            for (int i = 0; i < n; i++)
                yield return null;
        }
        if (film)
            recorder = new ReplayCapture("Logs/encounter-replay") { Paused = true };
        string[] sites = film
            ? new[] { "forest", "tower", "sky", "abyss", "veteran" }
            : Array.ConvertAll(fixtures.cards, c => c.site);
        foreach (string id in sites)
        {
            var c = Array.Find(fixtures.cards, x => x.site == id);
            c.seen = false;
            foreach (var step in ReloadFromSnapshot(snapshot))
                yield return step;
            var root = doc.rootVisualElement;
            screen.ReplayCard = c;
            screen.ReplaySeed = 2;
            Press("depart");
            yield return null;
            Press("grassland");
            yield return null;
            if (film)
                recorder.Paused = false;
            if (id is "abyss" or "desert")
            {
                foreach (var step in Wait(20))
                    yield return step;
                if (
                    root.Q("encounterWarning").resolvedStyle.opacity < .9f
                    || root.Q("encounterTitle").resolvedStyle.opacity > 0
                )
                    throw new Exception("Missing foreshadowing before " + id);
                Capture("warning-" + id);
                foreach (var step in Wait(24))
                    yield return step;
            }
            foreach (var step in Wait(7))
                yield return step;
            if (id is "tower" or "sky" or "veteran")
                Capture("flash-" + id);
            string cue = c.stars >= 5 || c.entrance == "rainbow" ? "KyupinRare" : "Kyupin";
            if (!Array.Exists(screen.GetComponents<AudioSource>(), a =>
                a.clip && a.clip.name == cue && !a.mute && a.volume > 0))
                throw new Exception("Missing reveal sound: " + id);
            foreach (var step in Wait(7))
                yield return step;
            if (id is "tower" or "sky" or "veteran")
                Capture("burst-" + id);
            foreach (var step in Wait(18))
                yield return step;
            var intro = root.Q("encounterIntro");
            if (
                !root.Q<Label>("encounterTitle").text.StartsWith(c.title)
                || root.Q("encounterRank").resolvedStyle.opacity < .95f
                || root.Q("skipRoad").resolvedStyle.display != DisplayStyle.None
                || root.panel.Pick(intro.worldBound.center) != intro
                || root.Q("journalShade") != null
                || screen.Animating
            )
            {
                Capture("failed-" + id);
                throw new Exception($"Interrupted first arrival {id} at {root.Q<Label>("encounterTitle").text}: {root.Q("encounterRank").resolvedStyle.opacity} skip {root.Q("skipRoad").resolvedStyle.display} pick {root.panel.Pick(intro.worldBound.center)?.name} journal {root.Q("journalShade") != null} attack {screen.Animating}");
            }
            Capture("arrival-" + id);
            if (!film && id is "tower" or "fairy" or "still" or "myth1" or "desert")
                foreach (var (w, h) in new[] { (1280, 720), (720, 1560), (768, 1024), (720, 1280) })
                {
                    Resize(w, h);
                    foreach (var step in Wait(4))
                        yield return step;
                    Capture($"arrival-{id}-{w}x{h}");
                }
            foreach (var step in WaitForIntro())
                yield return step;
            if (c.Phantom && c.foe.mechanic != "visit")
            {
                foreach (var step in Wait(film ? 37 : 2))
                    yield return step;
                Press(id == "sleep" ? "wake" : "facePhantom");
            }
            foreach (var step in Wait(8))
                yield return step;
            CheckBackdrop(EncounterScenery.ForBattle(town.field, c.foe.Create(c)));
            Capture("place-" + id);
            if (c.foe.mechanic == "visit" || id is "fairy" or "goddess")
            {
                Press(id == "peddler" ? "takeV2" : "observe");
                foreach (var step in Wait(48))
                    yield return step;
            }
            if (id == "tower" && !film)
            {
                foreach (var (w, h) in new[] { (1280, 720), (720, 1560), (768, 1024), (720, 1280) })
                {
                    Resize(w, h);
                    foreach (var step in Wait(4))
                        yield return step;
                    Capture($"place-{id}-{w}x{h}");
                }
                Press("slash");
                foreach (var step in Wait(11))
                    yield return step;
                Capture("place-tower-moving");
                foreach (var step in Wait(7))
                    yield return step;
                Capture("place-tower-hit");
            }
            if (film)
            {
                foreach (var step in Wait(40))
                    yield return step;
                if (id == "tower")
                {
                    Press("slash");
                    foreach (var step in Wait(78))
                        yield return step;
                }
                recorder.Paused = true;
            }
        }
        recorder?.Dispose();
        recorder = null;
        Debug.Log("Arrival captures checked " + sites.Length + " locations");
    }
}
