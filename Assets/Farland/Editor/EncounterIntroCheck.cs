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
            var guardian = c.foe.Create(c);
            if (
                !c.Special
                || guardian.Special
                || c.foe.species is 11 or 12
                || guardian.Kind is Species.Mimic or Species.StarStag
            )
                throw new Exception("Field rare used as a site guardian: " + c.site);
            var landscape = EncounterScenery.ForBattle(town.field, guardian);
            Unique(landscape, c.site);
            var title = EncounterScenery.Load(c.site);
            if (
                !title.Atlas
                || !guardian.Visit && (title.Atlas == landscape.Atlas || landscape.Feet <= .5f)
            )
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

    static void CheckPrizeLayout()
    {
        var root = doc.rootVisualElement;
        var banner = root.Q("roadPanel");
        if (banner.resolvedStyle.display != DisplayStyle.Flex)
            throw new Exception("Missing encounter outcome");
        foreach (string name in new[] { "info", "auto", "speed", "levelUp", "rewards", "skipRoad" })
        {
            var other = root.Q(name);
            if (
                other.resolvedStyle.display != DisplayStyle.None
                && banner.worldBound.Overlaps(other.worldBound)
            )
                throw new Exception(
                    "Encounter outcome overlaps "
                        + name
                        + " "
                        + banner.worldBound
                        + " "
                        + other.worldBound
                );
        }
    }

    static void CheckRoutePreview(VisualElement intro, EncounterCard card)
    {
        var label = intro.Q<Label>("encounterRoutes");
        string text = label.text;
        if (card.routes == null || card.routes.Length == 0)
        {
            if (text.Length != 0)
                throw new Exception("Stale routes at " + card.site);
            return;
        }
        if (
            label.isElided
            || label.resolvedStyle.opacity < .95f
            || label.worldBound.yMin < intro.Q("encounterBounty").worldBound.yMax - 1
            || label.worldBound.yMax > intro.worldBound.yMax - 60
            || text.Split('%').Length != card.routes.Length + 1
        )
            throw new Exception("Hidden or clipped route odds at " + card.site + ": " + text);
        foreach (var link in card.routes)
        {
            string when = link.kind switch
            {
                "chance" => "毎戦　",
                "miss" => "最終戦で外れた場合　",
                _ => "",
            };
            int index = text.IndexOf(when + link.name, StringComparison.Ordinal);
            int start = index + when.Length + link.name.Length;
            int end = text.IndexOf('%', start);
            if (
                index < 0
                || end <= start
                || !float.TryParse(text.Substring(start, end - start), out float shown)
                || Mathf.Abs(shown - link.percent) > .00501f
            )
                throw new Exception($"Missing {link.name} at {card.site}: {text}");
        }
        if (card.shift > 1 && !intro.Q<Label>("encounterBounty").text.Contains("×" + card.shift))
            throw new Exception("Jewel bonus hidden by routes at " + card.site);
    }

    // Slow, opt-in visual pass. Only the compact assertions above run in the regular suite.
    static IEnumerable CheckArrivals(bool film)
    {
        var fixtures = LoadEncounterCases() ?? throw new Exception("Use -withEncounterFixtures");
        CheckLocationArt(fixtures);
        var town = TownLayout.Load(TownLayout.Start);
        if (film)
            JsonUtility.FromJsonOverwrite("{\"experience\":4800}", screen.ReplayInventory);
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
            float warning = id is "abyss" or "desert" ? 1.45f : 0;
            float title = c.stars < 5 ? 2.95f : 4.25f + .30f * (c.stars - 5);
            int endFrame = Time.frameCount + Mathf.CeilToInt((warning + title) / Time.captureDeltaTime);
            Press("grassland");
            yield return null;
            if (film)
                recorder.Paused = false;
            if (warning > 0)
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
            foreach (var step in Wait(14))
                yield return step;
            if (id is "tower" or "sky" or "veteran")
                Capture("flash-" + id);
            if (!HasEncounterSound())
                throw new Exception("Missing reveal sound: " + id);
            foreach (var step in Wait(7))
                yield return step;
            if (id is "tower" or "sky" or "veteran")
                Capture("burst-" + id);
            foreach (var step in Wait(11))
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
                throw new Exception(
                    $"Interrupted first arrival {id} at {root.Q<Label>("encounterTitle").text}: {root.Q("encounterRank").resolvedStyle.opacity} skip {root.Q("skipRoad").resolvedStyle.display} pick {root.panel.Pick(intro.worldBound.center)?.name} journal {root.Q("journalShade") != null} attack {screen.Animating}"
                );
            }
            string bounty = root.Q<Label>("encounterBounty").text;
            if (
                bounty.Contains("EXP")
                || bounty.Contains("ジョブPT")
                || c.bonus > 0 && bounty.Contains(c.gold.ToString("N0"))
                || c.site_jewels > 0 && bounty.Contains("+" + c.site_jewels)
            )
                throw new Exception("A reveal disclosed the reserved reward: " + bounty);
            CheckRoutePreview(intro, c);
            Capture("arrival-" + id);
            if (
                !film
                && id
                    is "tower"
                        or "fairy"
                        or "still"
                        or "myth1"
                        or "desert"
                        or "forest"
                        or "moon"
                        or "spring"
                        or "ruins"
            )
                foreach (var (w, h) in new[] { (1280, 720), (720, 1560), (768, 1024), (720, 1280) })
                {
                    Resize(w, h);
                    foreach (var step in Wait(4))
                        yield return step;
                    CheckRoutePreview(intro, c);
                    Capture($"arrival-{id}-{w}x{h}");
                }
            foreach (var step in WaitForIntro(endFrame))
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
                if (!film && id == "whale")
                {
                    foreach (var step in Wait(10))
                        yield return step;
                    foreach (
                        var (w, h) in new[] { (1280, 720), (768, 1024), (720, 1560), (720, 1280) }
                    )
                    {
                        Resize(w, h);
                        foreach (var step in Wait(4))
                            yield return step;
                        Capture($"prize-{id}-{w}x{h}");
                        CheckPrizeLayout();
                    }
                }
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
                foreach (var step in Wait(28))
                    yield return step;
                if (id == "tower")
                {
                    screen.ReplayExplore(
                        new JourneyState
                        {
                            prompt = "tower",
                            floor = c.floor,
                            gauge_max = 100,
                        }
                    );
                    screen.ReplayRequest = (rpc, data) =>
                    {
                        if (rpc != "explore" || !data.Contains("\"choice\":\"right\""))
                            throw new Exception("Unexpected tower choice: " + data);
                        return JsonUtility.ToJson(
                            new ExplorationResult
                            {
                                prize = "climb",
                                journey = new JourneyState { floor = 2 },
                            }
                        );
                    };
                }
                if (id != "sky")
                {
                    long gold = screen.ReplayInventory.Gold;
                    for (int turn = 0; turn < 5 && arena.RivalAlive; turn++)
                    {
                        Press(
                            id != "tower" && root.Q<Button>("strongBlow").enabledSelf
                                ? "strongBlow"
                                : "slash"
                        );
                        do
                        {
                            yield return null;
                        } while (screen.Animating);
                        foreach (var step in Wait(7))
                            yield return step;
                    }
                    if (arena.RivalAlive || screen.ReplayInventory.Gold != gold + c.gold)
                        throw new Exception("No captured victory at " + id);
                    foreach (var step in Wait(15))
                        yield return step;
                    Capture("prize-" + id);
                    CheckPrizeLayout();
                    if (id == "tower")
                    {
                        foreach (var step in Wait(65))
                            yield return step;
                        Capture("prize-tower-fork");
                        Press("doorright");
                        foreach (var step in Wait(24))
                            yield return step;
                        Capture("prize-tower-stairs");
                        foreach (var step in Wait(77))
                            yield return step;
                        screen.ReplayRequest = null;
                    }
                    else
                    {
                        foreach (var step in Wait(55))
                            yield return step;
                    }
                }
                recorder.Paused = true;
            }
        }
        if (!film)
        {
            foreach (var step in ReloadFromSnapshot(snapshot))
                yield return step;
            screen.ReplaySeed = 2;
            Press("depart");
            yield return null;
            Press("grassland");
            foreach (var step in Wait(6))
                yield return step;
            CheckBackdrop(default);
        }
        recorder?.Dispose();
        recorder = null;
        Debug.Log("Arrival captures checked " + sites.Length + " locations");
    }
}
