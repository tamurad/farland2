using System;
using System.Collections;
using System.IO;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    // Capture the same interaction at phone, tablet and wide aspect ratios.
    static IEnumerable WorldViews(bool film, string shot, int frames, params string[] controls) =>
        WorldViews(film, shot, frames, null, controls);

    static IEnumerable WorldViews(
        bool film,
        string shot,
        int frames,
        Action<string> inspect,
        params string[] controls
    )
    {
        void Snapshot(string suffix)
        {
            Capture(shot + suffix);
            inspect?.Invoke(shot + suffix);
            foreach (var value in doc.rootVisualElement.Query<Label>(className: "funds").ToList())
            {
                var rowBounds = value.parent.parent.worldBound;
                if (
                    value.worldBound.xMax > rowBounds.xMax + 1
                    || value.worldBound.xMin < rowBounds.xMin
                    || value.worldBound.Overlaps(value.parent.Q<Label>("nationName").worldBound)
                )
                    throw new Exception(
                        $"Treasury label collision in {shot}{suffix}: {value.text}"
                    );
            }
            var root = doc.rootVisualElement;
            Rect bounds = root.worldBound;
            foreach (var id in controls)
            {
                var node = root.Q(id);
                if (
                    node == null
                    || node.worldBound.width < 1
                    || node.worldBound.height < 1
                    || node.worldBound.xMin < bounds.xMin - 1
                    || node.worldBound.yMin < bounds.yMin - 1
                    || node.worldBound.xMax > bounds.xMax + 1
                    || node.worldBound.yMax > bounds.yMax + 1
                    || (node is TextElement text && text.isElided)
                )
                    throw new Exception(
                        $"Clipped {id} in {shot}{suffix}, {node?.worldBound} / {bounds}"
                    );
            }
        }

        for (int i = 0; i < (film ? frames : 6); i++)
            yield return null;
        Snapshot("");
        if (film || controls.Length == 0)
            yield break;
        foreach (var (w, h) in new[] { (768, 1024), (1280, 720), (720, 1560), (720, 1280) })
        {
            Resize(w, h);
            for (int i = 0; i < 7; i++)
                yield return null;
            if (h != 1280)
                Snapshot($"-{h}");
        }
    }

    static IEnumerable CheckWorld(bool film)
    {
        var root = doc.rootVisualElement;
        var catalog = MarketCatalog.Shared;
        bool Available(string id) => root.Q<Button>(id).enabledInHierarchy;
        string ReadLabel(string id) => root.Q<Label>(id).text;
        int Hold(int frames) => film ? frames : 4;
        var name = "フィオナ";
        const string other = "シルヴィアリーナ";
        if (
            screen.CurrentTown != null
            || Available("resumeGame")
            || screen.TryEnterTown(TownLayout.Start)
        )
            throw new Exception("Reached the map before registration");
        if (film)
            recorder = new ReplayCapture("Logs/world-replay");

        foreach (var frame in WorldViews(film, "home", 65, "resumeGame", "newGame"))
            yield return frame;
        Press("newGame");
        for (int i = 0; i < Hold(25); i++)
            yield return null;
        var input = root.Q<TextField>("playerName");
        if (!film)
        {
            foreach (string invalid in new[] { "", "   ", "<b>", "名前・", "a\tb", "・" })
            {
                input.value = invalid;
                if (Available("nextProfile"))
                    throw new Exception("Accepted invalid name " + invalid);
            }
            if (
                Countries.ValidName("123456789")
                || !Countries.ValidName("エマ・リュウ")
                || !Countries.ValidName("A ３")
            )
                throw new Exception("Invalid name rules");
            for (int i = 0; i < 9; i++)
            {
                Press("face" + i);
                yield return null;
                if (
                    !root.Q("face" + i).ClassListContains("chosenFace")
                    || root.Query<Button>(className: "chosenFace").ToList().Count != 1
                )
                    throw new Exception("Portrait was not uniquely selected");
            }
        }
        for (int n = 1; n <= name.Length; n++)
        {
            input.value = name.Substring(0, n);
            for (int i = 0; i < Hold(4); i++)
                yield return null;
        }
        Press("face2");
        foreach (
            var frame in WorldViews(
                film,
                "join",
                55,
                "playerName",
                "face0",
                "face8",
                "cancelNewGame",
                "nextProfile"
            )
        )
            yield return frame;
        Press("nextProfile");
        for (int i = 0; i < Hold(21); i++)
            yield return null;
        if (Available("startGame"))
            throw new Exception("Unspecified profile");
        Press("joinFire");
        if (Available("startGame"))
            throw new Exception("Nation set a forced affinity");
        for (int i = 0; i < Hold(21); i++)
            yield return null;
        Press("affinityDark");
        foreach (
            var frame in WorldViews(
                film,
                "joined",
                70,
                "joinFire",
                "joinWind",
                "affinityDark",
                "backToName",
                "startGame"
            )
        )
            yield return frame;
        if (!film)
        {
            Press("backToName");
            yield return null;
            if (!root.Q("face2").ClassListContains("chosenFace") || input.value != name)
                throw new Exception("Lost name or portrait on back");
            Press("nextProfile");
            yield return null;
        }
        Press("startGame");
        for (int i = 0; i < Hold(56); i++)
            yield return null;
        Press("skipGuide");
        foreach (
            var frame in WorldViews(
                film,
                "world-town",
                70,
                "toHome",
                "travel",
                "heroPortrait",
                "playerTitle",
                "shop",
                "depart"
            )
        )
            yield return frame;
        var bag = screen.ReplayInventory;
        if (
            !bag.Registered
            || bag.IconId != 2
            || bag.PlayerName != name
            || bag.Allegiance != Country.Fire
            || bag.PersonalElement != Element.Dark
            || bag.Gold != 50
            || screen.CurrentTown != TownLayout.Start
            || ReadLabel("playerTitle") != name
            || bag.Stats.Gain(100).PersonalElement != Element.Dark
        )
            throw new Exception("Registration did not carry into town");
        // Check the resumed balance from before the new allowance as part of the trade tour.
        foreach (
            var f in ReloadFromSnapshot(
                JsonUtility.ToJson(bag).Replace("\"gold\":50,", "\"gold\":300,")
            )
        )
            yield return f;
        bag = screen.ReplayInventory;
        if (bag.Gold != 300)
            throw new Exception("Existing wallets must not be reset by a new allowance");

        Press("shop");
        for (int i = 0; i < Hold(20); i++)
            yield return null;
        Press("item1");
        foreach (var frame in WorldViews(film, "world-bonus", 58))
            yield return frame;
        if (ReadLabel("gearEffect") != "威力 5")
            throw new Exception("Wrong affinity in equipment details");
        Press("buy");
        foreach (var frame in WorldViews(film, "world-purchase", 44))
            yield return frame;
        if (
            bag.Gold != 220
            || bag.Treasury(Country.Wind) != 80
            || bag.Treasury(Country.Fire) != 0
            || bag.TryBuy(TownLayout.Load(TownLayout.Start), "storefront", ItemId.WatchKnife)
        )
            throw new Exception("Wrong recipient, amount, or double purchase");
        foreach (string action in new[] { "toInventory", "equip", "back", "back", "heroPortrait" })
        {
            Press(action);
            for (int i = 0; i < Hold(20); i++)
                yield return null;
        }
        foreach (
            var frame in WorldViews(
                film,
                "world-status",
                55,
                "statusName",
                "statusCountry",
                "changeIcon",
                "back"
            )
        )
            yield return frame;
        if (
            ReadLabel("statusName") != name
            || !ReadLabel("statusCountry").Contains(Country.Fire.Name())
            || !ReadLabel("statusCountry").Contains("闇")
            || ReadLabel("power")
                != Mathf.RoundToInt(
                        (bag.Stats.Attack + 5)
                            * TownLayout.Load(screen.CurrentTown).TerrainFor(bag.Stats)
                            / 100f
                    )
                    .ToString()
        )
            throw new Exception("Status differs from registered profile or attack");
        Press("changeIcon");
        for (int i = 0; i < Hold(22); i++)
            yield return null;
        Press("face7");
        foreach (
            var frame in WorldViews(film, "icons", 52, "face0", "face8", "cancelIcon", "saveIcon")
        )
            yield return frame;
        if (!film)
        {
            Press("cancelIcon");
            yield return null;
            if (bag.IconId != 2)
                throw new Exception("Cancelled icon edit committed");
            Press("changeIcon");
            yield return null;
            if (!root.Q("face2").ClassListContains("chosenFace"))
                throw new Exception("Lost original portrait");
            Press("face7");
            yield return null;
        }
        Press("saveIcon");
        for (int i = 0; i < Hold(36); i++)
            yield return null;
        if (
            bag.IconId != 7
            || bag.PersonalElement != Element.Dark
            || bag.Allegiance != Country.Fire
        )
            throw new Exception("Icon edit changed identity");
        Capture("icon-changed");
        Press("back");
        for (int i = 0; i < Hold(26); i++)
            yield return null;
        Press("travel");
        foreach (
            var frame in WorldViews(
                film,
                "world",
                67,
                "mapPaper",
                "visitLusena",
                "visitSafra",
                "treasuryWind",
                "moveTown",
                "back"
            )
        )
            yield return frame;
        if (Available("moveTown") || ReadLabel("treasuryWind") != "80 G")
            throw new Exception("Wrong starting map");
        Press("visitLusena");
        foreach (var frame in WorldViews(film, "world-route", 57))
            yield return frame;
        if (
            Available("moveTown")
            || screen.TryEnterTown("Lusena")
            || !ReadLabel("travelGuide").Contains("経由")
        )
            throw new Exception("Non-adjacent travel");
        Press("visitGaldobel");
        foreach (
            var frame in WorldViews(
                film,
                "world-visit",
                57,
                "routePlace",
                "mapOwner",
                "travelGuide",
                "moveTown"
            )
        )
            yield return frame;
        Press("moveTown");
        foreach (var frame in WorldViews(film, "world-arrival", 60))
            yield return frame;
        if (screen.CurrentTown != "Galdobel" || bag.Gold != 220 || bag.IconId != 7)
            throw new Exception("Wrong travel result");

        // Use an actual turn followed by a successful escape to incur an inn bill.
        var town = TownLayout.Load(screen.CurrentTown);
        for (int seed = 1; seed <= 100; seed++)
        {
            var duel = new Duel(bag.Stats, bag.Equipment, SparringPartner, seed);
            duel.Resolve(Move.Slash);
            if (duel.Finished || duel.Hero == bag.CurrentHp)
                continue;
            duel.Resolve(Move.Flee);
            if (!duel.Escaped)
                continue;
            screen.ReplaySeed = seed;
            break;
        }
        Press("depart");
        for (int i = 0; i < Hold(22); i++)
            yield return null;
        StartFixedDuel();
        foreach (var frame in WorldViews(film, "world-battle", 48))
            yield return frame;
        CheckActor(7);
        if (ReadLabel("heroName")
                != $"{name} <size=24><color=#ffdd9b>{"無火水風光闇"[(int)bag.PersonalElement]}</color></size>"
            || screen.TryEnterTown(TownLayout.Start))
            throw new Exception("Battle identity or travel lock");
        Press("slash");
        for (int i = 0; i < Hold(140); i++)
        {
            yield return null;
            if (root.Q("commands").resolvedStyle.display != DisplayStyle.None)
                break;
        }
        if (!film)
        {
            Press("next");
            yield return null;
        }
        Press("flee");
        for (int i = 0; i < Hold(33); i++)
            yield return null;
        Press("next");
        for (int i = 0; i < Hold(28); i++)
            yield return null;
        int fee = bag.InnCost(town.development);
        if (fee <= 0 || bag.Gold != 220)
            throw new Exception("Expected a bill after battle");
        Press("innMenu");
        foreach (var frame in WorldViews(film, "world-inn", 50))
            yield return frame;
        if (bag.Treasury(Country.Fire) != fee || bag.Gold != 220 - fee || bag.Rest() != 0)
            throw new Exception("Inn credited incorrectly");
        foreach (string key in new[] { "shop", "item2", "buy", "back", "travel" })
        {
            Press(key);
            for (int i = 0; i < Hold(key == "buy" ? 45 : 22); i++)
                yield return null;
        }
        foreach (var frame in WorldViews(film, "world-funds", 60))
            yield return frame;
        if (
            bag.Treasury(Country.Fire) != fee + 180
            || bag.Treasury(Country.Water) != 0
            || bag.Treasury(Country.Wind) != 80
            || bag.Gold != 40 - fee
            || ReadLabel("treasuryFire") != $"{fee + 180} G"
        )
            throw new Exception("Wrong balances after second payment");
        Press("back");
        for (int i = 0; i < Hold(18); i++)
            yield return null;
        Press("toHome");
        foreach (
            var frame in WorldViews(film, "home-saved", 68, "resumeGame", "resumeName", "newGame")
        )
            yield return frame;
        if (
            !ReadLabel("resumeName").Contains(name)
            || !ReadLabel("resumeName").Contains(catalog.Find("Galdobel").title)
        )
            throw new Exception("Wrong resume information");
        var loaded = TownInventory.Restore(JsonUtility.ToJson(bag));
        if (
            loaded.PlayerName != name
            || loaded.Allegiance != Country.Fire
            || loaded.PersonalElement != Element.Dark
            || loaded.IconId != 7
            || loaded.Treasury(Country.Fire) != fee + 180
            || loaded.Treasury(Country.Wind) != 80
            || loaded.CurrentTown != "Galdobel"
            || loaded.Equipment.Weapon.Id != ItemId.WatchKnife
            || !loaded.Owns(ItemId.SmithHammer)
        )
            throw new Exception("World snapshot did not roundtrip");
        if (!film)
        {
            Press("newGame");
            yield return null;
            Press("cancelNewGame");
            yield return null;
        }
        Press("resumeGame");
        foreach (var frame in WorldViews(film, "world-resumed", 54))
            yield return frame;
        if (screen.CurrentTown != "Galdobel" || bag.IconId != 7 || bag.Gold != 40 - fee)
            throw new Exception("Lost record on resume");
        if (film)
        {
            recorder.Dispose();
            recorder = null;
            Debug.Log(
                "World checks passed including profile, portraits, treasury, travel and resume"
            );
            yield break;
        }

        foreach (var frame in CheckRoutes())
            yield return frame;
        ExportPersonalElements();

        // Both cancellation points leave the original record intact.
        Press("toHome");
        yield return null;
        Press("newGame");
        yield return null;
        root.Q<TextField>("playerName").value = other;
        Press("face8");
        Press("nextProfile");
        yield return null;
        Press("joinWater");
        Press("affinityLight");
        yield return null;
        Press("startGame");
        foreach (
            var frame in WorldViews(
                false,
                "overwrite",
                0,
                "confirmOverwrite",
                "cancelOverwrite",
                "newIdentity"
            )
        )
            yield return frame;
        Press("cancelOverwrite");
        yield return null;
        if (screen.ReplayInventory != bag || bag.Gold != 40 - fee)
            throw new Exception("Overwrote before consent");
        Press("startGame");
        yield return null;
        Press("confirmOverwrite");
        yield return null;
        Press("skipGuide");
        foreach (
            var frame in WorldViews(
                false,
                "world-long-name",
                0,
                "playerTitle",
                "profession",
                "heroPortrait"
            )
        )
            yield return frame;
        var fresh = screen.ReplayInventory;
        if (
            fresh.PlayerName != other
            || fresh.IconId != 8
            || fresh.Allegiance != Country.Water
            || fresh.PersonalElement != Element.Light
            || fresh.Gold != 50
            || fresh.Owns(ItemId.SmithHammer)
            || fresh.CurrentTown != TownLayout.Start
            || fresh.Treasury(Country.Fire) != fee + 180
            || fresh.Treasury(Country.Wind) != 80
            || fresh.Stats.Level != 1
            || fresh.Stats.Training.Earned != 0
        )
            throw new Exception("Incorrect replacement or lost world funds");

        Press("heroPortrait");
        foreach (
            var frame in WorldViews(false, "status-long-name", 0, "statusName", "statusCountry")
        )
            yield return frame;
        Press("back");
        yield return null;
        Press("toHome");
        foreach (var frame in WorldViews(false, "resume-long-name", 0, "resumeName"))
            yield return frame;
        Press("resumeGame");
        yield return null;
        // Simulate a pre-registration save. Completing the profile must retain progress.
        JsonUtility.FromJsonOverwrite(
            "{\"playerName\":\"\",\"allegiance\":0,\"personalElement\":0,\"iconId\":0,\"experience\":234,\"gold\":127,\"missingHp\":9}",
            fresh
        );
        Press("toHome");
        yield return null;
        Press("resumeGame");
        foreach (var frame in WorldViews(false, "migration", 0, "entryHint", "nextProfile"))
            yield return frame;
        root.Q<TextField>("playerName").value = "旅人";
        Press("face1");
        Press("nextProfile");
        yield return null;
        Press("joinWind");
        Press("affinityWater");
        yield return null;
        Press("startGame");
        for (int i = 0; i < 6; i++)
            yield return null;
        if (
            screen.ReplayInventory != fresh
            || !fresh.Registered
            || fresh.IconId != 1
            || fresh.Allegiance != Country.Wind
            || fresh.PersonalElement != Element.Water
            || fresh.Stats.Experience != 234
            || fresh.Gold != 127
            || fresh.CurrentHp != fresh.Stats.MaxHp - 9
        )
            throw new Exception("Lost legacy progress");
        foreach (var step in CheckProfileLimits(fresh))
            yield return step;
        // World balances are long; partial saves and invalid portraits recover safely.
        var partial = TownInventory.Restore(
            "{\"treasuries\":[3100000000,-7],\"iconId\":300,\"personalElement\":99}"
        );
        if (
            partial.IconId != 0
            || partial.Registered
            || partial.Treasury(Country.Fire) != 3100000000L
            || partial.Treasury(Country.Water) != 0
            || partial.Treasury(Country.Wind) != 0
        )
            throw new Exception("World migration error");
        Debug.Log(
            $"World checks passed: 9 icons, 4 sizes, 3 countries, {catalog.towns.Length} origins, {catalog.roads.Length} roads, {Gear.All.Count} items, registration, treasury, resume, overwrite and migration"
        );
    }

    static IEnumerable CheckProfileLimits(TownInventory bag)
    {
        // The upper bounds can coexist on one save. Keep the name, map and purse readable.
        JsonUtility.FromJsonOverwrite(
            "{\"experience\":9900,\"playerName\":\"シルヴィアリーナ\",\"iconId\":8,\"allegiance\":2,\"gold\":2147483647,\"treasuries\":[3100000000,9223372036854775807,76543210]}",
            bag
        );
        foreach (var frame in VisitTown("Solvane"))
            yield return frame;
        Press("toHome");
        foreach (var frame in WorldViews(false, "world-cap-home", 0, "resumeName", "resumeGame"))
            yield return frame;
        Press("resumeGame");
        foreach (
            var frame in WorldViews(
                false,
                "world-cap-town",
                0,
                "playerTitle",
                "profession",
                "wallet",
                "travel",
                "toHome"
            )
        )
            yield return frame;
        Press("travel");
        foreach (
            var frame in WorldViews(
                false,
                "world-cap-treasuries",
                0,
                "moveTown",
                "treasuryFire",
                "treasuryWater",
                "treasuryWind"
            )
        )
            yield return frame;
        Press("back");
        yield return null;
        foreach (var frame in VisitTown("Miolca"))
            yield return frame;
        Press("place");
        for (int i = 0; i < 6; i++)
            yield return null;
        Capture("world-cap-owner");
        Press("back");
        yield return null;
        if (
            bag.Rest() != -1
            || bag.Gold != int.MaxValue
            || bag.Treasury(Country.Water) != long.MaxValue
        )
            throw new Exception("Treasury overflow partially charged the player");
        foreach (var frame in VisitTown(TownLayout.Start))
            yield return frame;
        Press("toHome");
        yield return null;
        // Use an alternate portrait with the normal skill timing and no head start in a live save.
        JsonUtility.FromJsonOverwrite(
            "{\"iconId\":2,\"experience\":0,\"missingHp\":0,\"gold\":300,\"training\":[{\"job\":0,\"earned\":10}]}",
            bag
        );
        if (!bag.TryLearn(JobAbility.StrongBlow.Id))
            throw new Exception("Could not prepare strong blow");
        Press("resumeGame");
        for (int i = 0; i < 6; i++)
            yield return null;
        screen.ReplaySeed = ExampleSeed;
        Press("depart");
        yield return null;
        StartFixedDuel();
        foreach (
            var frame in WorldViews(
                false,
                "long-name-battle",
                0,
                "heroName",
                "rivalName",
                "slash",
                "flee"
            )
        )
            yield return frame;
        foreach (string key in new[] { "slash", "next", "slash", "next", "strongBlow" })
        {
            Press(key);
            yield return null;
        }
        while (arena.Time < .31f)
            yield return null;
        if (!arena.Active || !arena.Heavy || arena.Action.Enemy)
            throw new Exception("No player cut-in");
        if (doc.rootVisualElement.Q<Label>("skill").text != JobAbility.StrongBlow.Name)
            throw new Exception("Player cut-in differs from the learned ability");
        Capture("world-cutin");
    }

    static IEnumerable CheckRoutes()
    {
        using var routes = File.CreateText("Logs/world-cases.tsv");
        var root = doc.rootVisualElement;
        var catalog = MarketCatalog.Shared;
        int directions = 0;
        foreach (var source in catalog.towns)
        {
            foreach (var frame in VisitTown(source.town))
                yield return frame;
            Press("travel");
            for (int i = 0; i < 4; i++)
                yield return null;
            foreach (var dest in catalog.towns)
            {
                Press("visit" + dest.town);
                yield return null;
                var path = catalog.Route(source.town, dest.town);
                bool adjacent = root.Q<Button>("moveTown").enabledInHierarchy;
                if (adjacent)
                    directions++;
                if (
                    root.Q<Label>("routePlace").text != dest.title
                    || root.Q<Label>("mapOwner").text != dest.owner.Name() + "領"
                    || adjacent != catalog.Adjacent(source.town, dest.town)
                    || adjacent != (path.Count == 1)
                    || (source.town != dest.town && path.Count == 0)
                    || (path.Count > 1 && screen.TryEnterTown(dest.town))
                )
                    throw new Exception($"Incorrect map link from {source.town} to {dest.town}");
                routes.WriteLine(
                    $"{source.town}\t{(int)source.owner}\t{source.owner.Name()}\t{dest.town}\t{(adjacent ? "t" : "f")}"
                );
            }
            Press("back");
            yield return null;
        }
        if (directions != 2 * catalog.roads.Length)
            throw new Exception("Streets must be bidirectional");
    }

    static void ExportPersonalElements()
    {
        using var output = File.CreateText("Logs/element-cases.tsv");
        foreach (var gear in Gear.All)
        foreach (Element element in Enum.GetValues(typeof(Element)))
        {
            int actual = gear.PowerFor(element);
            int expected =
                element != Element.Neutral && element == gear.Element
                    ? Mathf.RoundToInt(
                        gear.Power * (gear.Slot == EquipmentSlot.Accessory ? 1.5f : 1.2f)
                    )
                    : gear.Power;
            if (actual != expected)
                throw new Exception($"Wrong affinity for {gear.Name}/{element}");
            output.WriteLine($"{(int)gear.Id}\t{(int)element}\t{actual}");
        }
    }
}
