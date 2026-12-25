using System;
using System.Collections;
using System.Collections.Generic;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    static IEnumerable CheckTimeOfDay(bool film)
    {
        var root = doc.rootVisualElement;
        var periods = new[]
        {
            TownPeriod.Morning,
            TownPeriod.Day,
            TownPeriod.Evening,
            TownPeriod.Night,
        };
        var expected = "夜夜夜夜夜朝朝朝朝朝昼昼昼昼昼昼夕夕夕夜夜夜夜夜";
        for (int hour = 0; hour < 24; hour++)
            if (TownClock.AtHour(hour).Label()[0] != expected[hour])
                throw new Exception("Wrong time of day at hour " + hour);

        // Start and finish in automatic mode, including runs that cross a real hour boundary.
        screen.previewTownTime = TownPeriod.Auto;
        for (int frame = 0; frame < 3; frame++)
            yield return null;
        if (!root.Q<Label>("subtitle").text.EndsWith(TownClock.AtHour(DateTime.Now.Hour).Label()))
            throw new Exception("Device time does not match the town");
        screen.previewTownTime = TownPeriod.Morning;
        for (int frame = 0; frame < 42; frame++)
            yield return null;

        if (film)
            recorder = new ReplayCapture("Logs/daylight-replay");
        var scenes = new HashSet<string>();
        var greetings = new HashSet<string>();
        var music = Array.Find(screen.GetComponents<AudioSource>(), source => source.loop);
        foreach (var market in MarketCatalog.Shared.towns)
        {
            var id = market.town;
            screen.previewTownTime = TownPeriod.Morning;
            foreach (var step in VisitTown(id))
                yield return step;
            var town = TownLayout.Load(id);
            var shop = Array.Find(
                town.facilities,
                site => site.service == TownLayout.Service.Equipment
            );
            for (int frame = 0; frame < 6; frame++)
                yield return null;
            var village = GameObject
                .Find(id + " Square/Village")
                .GetComponent<MeshRenderer>()
                .sharedMaterial;
            var anchor = root.Q<Button>("resident0").worldBound.center;
            var square = root.Q("town");
            foreach (var period in periods)
            {
                screen.previewTownTime = period;
                for (int frame = 0; frame < (film ? 90 : 43); frame++)
                    yield return null;
                var image = town.SceneryAt(period);
                if (
                    !image
                    || image != village.mainTexture
                    || !scenes.Add(image.name)
                    || Mathf.Abs(
                        (float)image.width / image.height
                            - (float)town.scenery.width / town.scenery.height
                    ) > .01f
                    || village.GetFloat("_Blend") != 1
                    || village.GetTexture("_PreviousTex")
                )
                    throw new Exception($"Incorrect scenery: {id} {period} {image?.name}");
                if (
                    screen.CurrentTown != id
                    || square != root.Q("town")
                    || root.Q<Label>("subtitle").text != town.subtitle + "　" + period.Label()
                    || screen.ReplayInventory.Gold != Countries.StartingGold
                    || root.Q<Label>("wallet").text != $"{Countries.StartingGold} G"
                    || !music.isPlaying
                    || music.clip != town.music
                    || Vector2.Distance(root.Q<Button>("resident0").worldBound.center, anchor) > 1
                )
                    throw new Exception($"Changing light disturbed the plaza: {id} {period}");
                Capture($"light-{id}-{period}");
                if (film)
                    continue;
                Press("inn");
                yield return null;
                Press("storefront");
                yield return null;
                if (
                    root.Q<Label>("storeNote").text != shop.greetings.At(period, shop.greeting)
                    || !greetings.Add(root.Q<Label>("storeNote").text)
                )
                    throw new Exception($"Missing shop greeting: {id} {period}");
                Press("back");
                yield return null;
                for (int npc = 0; npc < town.residents.Length; npc++)
                {
                    Press("resident" + npc);
                    yield return null;
                    var local = town.residents[npc];
                    var text = root.Q<Label>("dialogue").text;
                    if (
                        text != local.Line(0, period)
                        || !greetings.Add(text)
                        || root.Q<Label>("panelTitle").text != local.caption
                    )
                        throw new Exception($"Incorrect greeting: {local.caption} {period}");
                    if (id == TownLayout.Start && npc == 0)
                        Capture("greeting-" + period);
                    Press("back");
                    yield return null;
                }
            }
        }
        recorder?.Dispose();
        recorder = null;
        if (!film)
        {
            // Leave each panel open at the boundary. Reading position, dialogue and stock selection survive.
            foreach (var frame in Pan(70, false))
                yield return frame;
            var position = root.Q<Button>("resident0").worldBound.center;
            Press("place", "townTitle");
            for (int i = 0; i < 4; i++)
                yield return null;
            var guide = root.Q<ScrollView>("guideScroll");
            guide.scrollOffset = new Vector2(0, guide.verticalScroller.highValue);
            yield return null;
            var before = guide.scrollOffset;
            screen.previewTownTime = TownPeriod.Morning;
            for (int i = 0; i < 3; i++)
                yield return null;
            if (
                root.Q<ScrollView>("guideScroll") != guide
                || Vector2.Distance(guide.scrollOffset, before) > 1
                || !root.Q<Label>("guideSubtitle").text.EndsWith("朝")
            )
                throw new Exception("Lost guide reading position at dawn");
            Press("back");
            yield return null;
            Press("resident0");
            yield return null;
            var line = root.Q<Label>("dialogue");
            var previous = line.text;
            screen.previewTownTime = TownPeriod.Day;
            yield return null;
            if (root.Q<Label>("dialogue") != line || line.text != previous)
                throw new Exception("Dialogue interrupted by a change of time");
            Press("more");
            yield return null;
            Press("back");
            yield return null;
            Press("shop");
            yield return null;
            Press("localGear");
            yield return null;
            var selected = root.Q("stockList");
            var stock = selected.Query<Button>(className: "stock").ToList();
            screen.previewTownTime = TownPeriod.Evening;
            yield return null;
            if (
                root.Q("stockList") != selected
                || stock.Count == 0
                || !selected.Contains(stock[0])
                || stock.Count != selected.Query<Button>(className: "stock").ToList().Count
            )
                throw new Exception("Shop lost filters at sunset");
            Press("back");
            yield return null;
            screen.previewTownTime = TownPeriod.Auto;
            for (int i = 0; i < 43; i++)
                yield return null;
            if (
                Vector2.Distance(root.Q<Button>("resident0").worldBound.center, position) > 1
                || !root.Q<Label>("subtitle")
                    .text.EndsWith(TownClock.AtHour(DateTime.Now.Hour).Label())
            )
                throw new Exception("Automatic clock or pan was lost");
        }
        Debug.Log(
            $"Town time checks passed: 24 hours, {scenes.Count} scenes, {greetings.Count} greetings"
        );
    }
}
