using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    // The recorded route buys in Galdobel, equips in Miolca and ends back in Haarlen.
    // Additional stores also go through the catalog-wide buy, equip, save and sell checks.
    static readonly string[] MarketTour =
    {
        "Galdobel",
        "Safra",
        "Nemris",
        "Miolca",
        "Lusena",
        "Solvane",
        "Rievel",
        TownLayout.Start,
    };

    static bool OnMarketTour(string town) => Array.IndexOf(MarketTour, town) >= 0;

    static void CheckStockSummary()
    {
        foreach (int count in new[] { 5, 6, 12, 13 })
        {
            var offers = new List<TownLayout.Offer>();
            foreach (var gear in Gear.All)
                if (MarketCatalog.CountInSlot(offers, gear.Slot) < count)
                    offers.Add(new TownLayout.Offer { item = gear.Id });
            var (text, warning) = TownLayoutPreview.StockSummary(offers);
            if (
                warning != (count is < 6 or > 12)
                || !text.Contains($"武器 {count}品")
                || !text.Contains($"防具 {count}品")
                || !text.Contains($"アクセサリ {count}品")
            )
                throw new Exception($"Wrong stock summary at {count}: {text}");
        }
    }

    static void CheckMarkets(bool export)
    {
        var conflict = TownAssets.ResidentConflict(out int residents);
        if (conflict != null)
            throw new Exception(conflict);
        Debug.Log($"Resident ownership checks passed: {residents} residents");
        var catalog = MarketCatalog.Shared;
        if (
            !catalog
            || catalog.ValidationError() != null
            || catalog.towns.Length < MarketTour.Length
        )
            throw new Exception("Missing market data: " + catalog?.ValidationError());
        CheckStockSummary();
        var names = new HashSet<string>();
        var stories = new HashSet<string>();
        var ids = new HashSet<ItemId>();
        const int startingBalance = 50000000;
        foreach (var gear in Gear.All)
        {
            if (
                !ids.Add(gear.Id)
                || !names.Add(gear.Name)
                || string.IsNullOrWhiteSpace(gear.Flavor)
                || !stories.Add(gear.Flavor)
            )
                throw new Exception("Missing or duplicate item data: " + gear.Name);
            if (
                catalog.Origin(gear.Id) == null
                && !Array.Exists(catalog.common, offer => offer.item == gear.Id)
            )
                throw new Exception("No seller for " + gear.Name);
        }

        foreach (WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))
        {
            // Compare within a family, since accuracy and critical profiles differ.
            var line = new List<Gear>();
            foreach (var gear in Gear.All)
                if (gear.Slot == EquipmentSlot.Weapon && gear.Kind == kind)
                    line.Add(gear);
            if (line.Count < 3)
                throw new Exception("Missing weapon tiers: " + kind);
            line.Sort((a, b) => a.Power.CompareTo(b.Power));
            for (int i = 1; i < line.Count; i++)
            {
                var previous = line[i - 1];
                var item = line[i];
                if (
                    item.Power <= previous.Power
                    || item.Power - 2 * item.Weight <= previous.Power - 2 * previous.Weight
                    || catalog.StandardPrice(item.Id) <= catalog.StandardPrice(previous.Id)
                )
                    throw new Exception("No upgrade after " + previous.Name + " for " + item.Name);
            }
        }
        using var output = export ? File.CreateText("Logs/market-cases.tsv") : null;
        var tracks = new HashSet<AudioClip>();
        foreach (var id in MarketTour)
            if (catalog.Find(id) == null)
                throw new Exception("Missing route " + id);
        int cases = 0;
        foreach (var market in catalog.towns)
        {
            var town = TownLayout.Load(market.town);
            if (
                !town
                || town.ValidationError() != null
                || town.title != market.title
                || town.residents.Length < 1
            )
                throw new Exception(
                    "Missing town: " + market.title + " " + town?.ValidationError()
                );
            if (
                OnMarketTour(market.town)
                && (!town.music || town.music.length < 60 || !tracks.Add(town.music))
            )
                throw new Exception("Short or missing town theme: " + market.town);
            var shop = Array.Find(
                town.facilities,
                site => site.service == TownLayout.Service.Equipment
            );
            var offers = catalog.Stock(town, shop);
            if (shop == null || offers.Count != catalog.common.Length + market.exclusive.Length)
                throw new Exception("Missing market: " + market.title);
            var (summary, warning) = TownLayoutPreview.StockSummary(offers);
            if (warning)
                throw new Exception($"Expected 6 to 12 per slot in {market.title}: {summary}");
            foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
            {
                if (
                    OnMarketTour(market.town)
                    && !Array.Exists(market.exclusive, o => Gear.Find(o.item).Slot == slot)
                )
                    throw new Exception($"Missing local {slot} in {market.title}");
            }
            int themed = 0;
            foreach (var gear in Gear.All)
            {
                var origin = catalog.Origin(gear.Id);
                bool sold = origin == null || origin == market;
                int index = offers.FindIndex(o => o.item == gear.Id);
                if (sold != (index >= 0))
                    throw new Exception($"Incorrect stock: {market.town} {gear.Name}");
                if (
                    sold
                    && market.town == TownLayout.Start
                    && gear.Slot == EquipmentSlot.Weapon
                    && gear.Kind != WeaponKind.Sword
                    && gear.Kind != WeaponKind.Knife
                )
                    throw new Exception("Unexpected starter weapon type: " + gear.Name);
                if (origin == market && gear.Element == market.element)
                    themed++;
                int price = index < 0 ? -1 : offers[index].price;
                if (output != null)
                {
                    var type =
                        gear.Slot == EquipmentSlot.Weapon
                            ? gear.Kind.ToString()
                            : gear.Bonus.ToString();
                    output.WriteLine(
                        $"{market.town}\t{town.development}\t{(int)gear.Id}\t{gear.Slot.ToString().ToLowerInvariant()}\t{type.ToLowerInvariant()}\t{gear.Power}\t{gear.Weight}\t{(int)gear.Element}\t{price}"
                    );
                }
                cases++;
                if (gear.Id == ItemId.ShortSword)
                    continue;
                var bag = TownInventory.Restore(
                    "{\"gold\":" + startingBalance + ",\"currentTown\":\"" + market.town + "\"}"
                );
                if (
                    bag.TryBuy(town, "inn", gear.Id)
                    || bag.TryBuy(town, "missing", gear.Id)
                    || bag.TryBuy(town, shop.id, gear.Id) != sold
                    || bag.Owns(gear.Id) != sold
                    || bag.Equipment.Weapon.Id != ItemId.ShortSword
                    || bag.Equipment.Armor != null
                    || bag.Equipment.Accessory != null
                    || bag.TryBuy(town, shop.id, gear.Id)
                    || bag.Gold != (sold ? startingBalance - price : startingBalance)
                )
                    throw new Exception($"Purchase failed: {market.town} {gear.Name}");
                var saved = TownInventory.Restore(JsonUtility.ToJson(bag));
                if (
                    saved.CurrentTown != market.town
                    || saved.Owns(gear.Id) != sold
                    || saved.TryEquip(gear.Slot, gear.Id) != sold
                    || (
                        sold
                        && (
                            saved.SellPrice(gear.Id) != null
                            || !saved.TryEquip(
                                gear.Slot,
                                gear.Slot == EquipmentSlot.Weapon ? ItemId.ShortSword : ItemId.None
                            )
                            || saved.SellPrice(gear.Id) != price / 2
                            || !saved.TrySell(gear.Id)
                            || saved.Gold != startingBalance - price + price / 2
                            || saved.TrySell(gear.Id)
                        )
                    )
                )
                    throw new Exception($"Owned item round trip: {market.town} {gear.Name}");
                foreach (var country in Countries.All)
                {
                    long expected = sold && country == market.owner ? price : 0;
                    if (bag.Treasury(country) != expected || saved.Treasury(country) != expected)
                        throw new Exception(
                            $"Wrong treasury after buy, reload or sale: {market.town} {gear.Name}"
                        );
                }
            }
            if (OnMarketTour(market.town) && themed * 2 <= market.exclusive.Length)
                throw new Exception("Missing town equipment: " + market.title);
        }
        var start = TownInventory.Restore("{\"gold\":5000}");
        if (start.TryBuy(TownLayout.Load("Galdobel"), "storefront", ItemId.ForgeHammer))
            throw new Exception("Allowed remote shopping");
        Debug.Log(
            $"Market checks passed: {catalog.towns.Length} towns, {ids.Count} items, {cases} combinations"
        );
    }

    static IEnumerable CheckTownGuide(bool film, string target, string capture)
    {
        var root = doc.rootVisualElement;
        var map = TownLayout.Load(screen.CurrentTown);
        var position = root.Q<Button>("resident0").worldBound.center;
        var music = Array.Find(screen.GetComponents<AudioSource>(), source => source.loop);
        Press("place", target);
        for (int i = 0; i < (film ? 100 : 4); i++)
            yield return null;
        var scroll = root.Q<ScrollView>("guideScroll");
        if (
            scroll == null
            || root.Q<Label>("guideName").text != map.title
            || root.Q<Label>("guideSize").text != map.SizeLabel
            || !music.isPlaying
            || music.clip != map.music
            || root.Q("field").resolvedStyle.display != DisplayStyle.None
        )
            throw new Exception("Failed to open the local guide: " + map.title);
        var data = map.guide;
        var bodies = scroll.Query<Label>("guideCopy").ToList();
        var owner = MarketCatalog.Shared.Find(map.name).owner;
        var sections = new[]
        {
            data.background,
            $"{owner.Title()} {owner.Name()}　国庫 {screen.ReplayInventory.Treasury(owner):N0} G",
            data.features,
            data.residents,
            data.specialty,
            data.products,
        };
        for (int i = 0; i < sections.Length; i++)
            if (string.IsNullOrWhiteSpace(sections[i]) || bodies[i].text != sections[i])
                throw new Exception("Missing guide entry " + map.title + " " + i);
        Capture(capture);
        if (film)
        {
            for (int i = 0; i < 48; i++)
            {
                scroll.scrollOffset = new Vector2(
                    0,
                    scroll.verticalScroller.highValue * Mathf.SmoothStep(0, 1, (i + 1f) / 48f)
                );
                yield return null;
            }
        }
        else
            scroll.ScrollTo(bodies[bodies.Count - 1]);
        for (int i = 0; i < (film ? 69 : 4); i++)
            yield return null;
        if (bodies[bodies.Count - 1].worldBound.yMax > root.Q("guideActions").worldBound.yMin + 2)
            throw new Exception("Guide cannot scroll to the end in " + map.title);
        Capture(capture + "-products");
        float y = scroll.scrollOffset.y;
        if (!film)
        {
            Press("guideShop");
            yield return null;
            if (!root.Q<Label>("gearLocation").text.Contains(map.title))
                throw new Exception("Guide opened a different market");
            Press("back");
            for (int i = 0; i < 4; i++)
                yield return null;
            if (Mathf.Abs(root.Q<ScrollView>("guideScroll").scrollOffset.y - y) > 2)
                throw new Exception(
                    $"Guide lost its reading position: {y} -> {root.Q<ScrollView>("guideScroll").scrollOffset.y}"
                );
        }
        Press("back");
        for (int i = 0; i < (film ? 18 : 3); i++)
            yield return null;
        if (
            screen.CurrentTown != map.name
            || Vector2.Distance(position, root.Q<Button>("resident0").worldBound.center) > 1
        )
            throw new Exception("Guide changed the town view");
    }

    static IEnumerable CheckPortraitLayouts(TownLayout town)
    {
        var root = doc.rootVisualElement;
        // Some phones have a shorter safe area than the portrait's native aspect.
        foreach (
            var (width, height) in new[] { (768, 1024), (1280, 720), (720, 1560), (720, 1280) }
        )
        {
            Resize(width, height);
            for (int i = 0; i < 5; i++)
                yield return null;
            for (int index = 0; index < town.residents.Length; index++)
            {
                var npc = town.residents[index];
                Press("resident" + index);
                for (int frame = 0; frame < 3; frame++)
                    yield return null;
                var box = root.Q("speaker").worldBound;
                float side = Mathf.Min(box.width, box.height);
                var image = new Rect(box.center.x - side / 2, box.yMax - side, side, side);
                var panel = root.Q("townPanel").worldBound;
                var bounds = root.worldBound;
                var line = root.Q("dialogue").worldBound;
                if (index == 0)
                    Capture($"portrait-{town.name}-{width}-{height}");
                if (
                    npc.portrait.width != npc.portrait.height
                    || side < .30f * Mathf.Min(bounds.width, bounds.height)
                    || (image.xMax > panel.xMin + 5 && image.yMax > panel.yMin + 5)
                    || image.yMin < bounds.yMin - 1
                    || image.yMax > bounds.yMax + 1
                    || line.yMax > root.Q("answers").worldBound.yMin + 1
                    || root.Q("answers").worldBound.yMax > bounds.yMax + 1
                )
                    throw new Exception(
                        $"Portrait does not fit: {npc.caption} {width}x{height} image {image} panel {panel} line {line} bounds {bounds}"
                    );
                Press("back");
                yield return null;
            }
        }
    }

    static IEnumerable VisitTown(string id, bool film = false)
    {
        if (screen.CurrentTown == id)
            yield break;
        var path = MarketCatalog.Shared.Route(screen.CurrentTown, id);
        foreach (var step in path)
        {
            if (film)
            {
                Press("travel");
                for (int i = 0; i < 20; i++)
                    yield return null;
                Press("visit" + step);
                for (int i = 0; i < 28; i++)
                    yield return null;
                Press("moveTown");
            }
            else if (!screen.TryEnterTown(step))
                throw new Exception("Cannot visit " + step);
            for (int i = 0; i < (film ? 43 : 4); i++)
                yield return null;
        }
        if (screen.CurrentTown != id)
            throw new Exception("Did not arrive at " + id);
    }

    static IEnumerable VisitSeller(ItemId item, bool film = false) =>
        VisitTown(MarketCatalog.Shared.Origin(item)?.town ?? TownLayout.Start, film);

    static IEnumerable CheckShopTab(TownLayout town, EquipmentSlot slot)
    {
        var root = doc.rootVisualElement;
        var catalog = MarketCatalog.Shared;
        var shop = Array.Find(
            town.facilities,
            site => site.service == TownLayout.Service.Equipment
        );
        var offers = catalog.Stock(town, shop).FindAll(offer => Gear.Find(offer.item).Slot == slot);
        var list = root.Q<ScrollView>("stockList");
        var tab = root.Q<Button>("slot" + slot).Q<Label>("slotName");
        var rows = list.Query<Button>(className: "stock").ToList();
        if (
            rows.Count is < 6 or > 12
            || rows.Count != offers.Count
            || !tab.text.Contains($"{offers.Count}品")
            || tab.isElided
        )
            throw new Exception($"Wrong count for {town.title} {slot}: {tab.text} ({rows.Count})");

        int previous = -1;
        foreach (var row in rows)
        {
            var id = (ItemId)int.Parse(row.name.Substring(4));
            int index = offers.FindIndex(offer => offer.item == id);
            if (index < 0 || offers[index].price < previous)
                throw new Exception("Missing, duplicated or unsorted item " + id);
            previous = offers[index].price;
            offers.RemoveAt(index);
            var name = row.Q<Label>("itemName");
            var price = row.Q<Label>("price");
            string expected =
                screen.Equipment.Get(slot) == id ? "装備中"
                : screen.ReplayInventory.Owns(id) ? "所持"
                : $"{previous:N0} G";
            if (
                name.text != Gear.Find(id).Name
                || name.isElided
                || price.text != expected
                || price.isElided
                || (row.Q("localTag") != null) != (catalog.Origin(id) != null)
            )
                throw new Exception($"Incorrect item row: {town.title} {id} {price.text}");
        }
        // Check every price tier through the real scrolling list, including entries below the fold.
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            list.ScrollTo(row);
            for (int frame = 0; frame < 2; frame++)
                yield return null;
            Press(row.name);
            for (int frame = 0; frame < 2; frame++)
                yield return null;
            if (
                root.Q<Label>("gearName").text != row.Q<Label>("itemName").text
                || root.Q("gearPreview").worldBound.yMax > root.Q("gearActions").worldBound.yMin + 1
            )
                throw new Exception($"Preview mismatch: {town.title} {row.name}");
            if (i == 0 || i == rows.Count - 1)
                Capture($"stock-{town.name}-{slot}-" + (i == 0 ? "first" : "last"));
        }
        // The largest shops fill the price column and require scrolling on shorter screens.
        if (rows.Count >= 9)
        {
            var last = rows[rows.Count - 1];
            foreach (var (w, h) in new[] { (768, 1024), (1280, 720), (720, 1560), (720, 1280) })
            {
                Resize(w, h);
                for (int frame = 0; frame < 5; frame++)
                    yield return null;
                list.ScrollTo(last);
                for (int frame = 0; frame < 3; frame++)
                    yield return null;
                Press(last.name);
                yield return null;
                var price = last.Q<Label>("price");
                if (
                    price.isElided
                    || tab.isElided
                    || last.Q("columnWeight").worldBound.xMax > price.worldBound.xMin + 1
                    || root.Q("gearPreview").worldBound.yMax
                        > root.Q("gearActions").worldBound.yMin + 1
                )
                    throw new Exception($"Clipped stock in {town.title} {slot} at {w}x{h}");
                Capture($"stock-{town.name}-{slot}-{w}x{h}");
            }
        }
        list.ScrollTo(rows[0]);
        for (int frame = 0; frame < 2; frame++)
            yield return null;
        Press(rows[0].name);
        yield return null;
    }

    static IEnumerable CheckMarketTravel(bool film)
    {
        var root = doc.rootVisualElement;
        var catalog = MarketCatalog.Shared;
        if (film)
            recorder = new ReplayCapture("Logs/markets-replay");
        int Frames(int frames) => film ? frames : 2;
        if (!film)
        {
            Press("equipment");
            yield return null;
            foreach (var tab in new[] { "slotArmor", "slotAccessory" })
            {
                Press(tab);
                yield return null;
                if (root.Q("noGear") == null || root.Q("equip") != null)
                    throw new Exception("Empty inventory is not handled");
            }
            Press("back");
            yield return null;
            foreach (var (w, h) in new[] { (768, 1024), (1280, 720), (720, 1560), (720, 1280) })
            {
                Resize(w, h);
                for (int i = 0; i < 6; i++)
                    yield return null;
                foreach (var frame in CheckTownGuide(false, "townTitle", "guide-" + w + "-" + h))
                    yield return frame;
                Press("travel");
                for (int i = 0; i < 4; i++)
                    yield return null;
                Capture("routes-" + w + "-" + h);
                Press("back");
                yield return null;
                Press("shop");
                yield return null;
                var scroll = root.Q<ScrollView>("stockList");
                var end = scroll.contentContainer[scroll.childCount - 1];
                scroll.ScrollTo(end);
                for (int i = 0; i < 4; i++)
                    yield return null;
                Press(end.name);
                yield return null;
                Capture("stock-" + w + "-" + h);
                if (
                    root.Q("gearPreview").worldBound.yMax
                    > root.Q("gearActions").worldBound.yMin + 1
                )
                    throw new Exception("Comparison overlaps action buttons");
                Press("back");
                yield return null;
            }
        }

        if (film)
        {
            for (int i = 0; i < 44; i++)
                yield return null;
            foreach (
                var frame in CheckTownGuide(true, "townDescription", "guide-" + TownLayout.Start)
            )
                yield return frame;
        }
        bool carryingHammer = false;
        foreach (var townId in MarketTour)
        {
            var market = catalog.Find(townId);
            for (int i = 0; i < Frames(41); i++)
                yield return null;
            Press("travel");
            yield return null;
            if (
                root.Query<Button>(className: "mapPin").ToList().Count != catalog.towns.Length
                || !catalog.Adjacent(screen.CurrentTown, townId)
            )
                throw new Exception("Incorrect world map or itinerary");
            for (int i = 0; i < Frames(townId == "Galdobel" ? 36 : 15); i++)
                yield return null;
            Press("visit" + townId);
            for (int i = 0; i < Frames(24); i++)
                yield return null;
            if (townId == "Galdobel")
                Capture("routes");
            screen.previewTownTime = TownLayout.Load(townId).originalLight;
            Press("moveTown");
            for (int i = 0; i < (film ? 92 : 8); i++)
                yield return null;
            Capture("plaza-" + townId);
            if (
                screen.CurrentTown != townId
                || root.Q<Label>("townTitle").text != market.title
                || root.Q<Label>("wallet").text != (townId == "Galdobel" ? "300 G" : "40 G")
            )
                throw new Exception("Failed to travel to " + townId);
            var town = TownLayout.Load(townId);
            if (!film || townId == "Miolca")
                foreach (var frame in CheckTownGuide(film, "townDescription", "guide-" + townId))
                    yield return frame;
            if (!film)
                foreach (var frame in CheckPortraitLayouts(town))
                    yield return frame;
            for (int npc = 0; npc < town.residents.Length; npc++)
            {
                if (film && (townId == TownLayout.Start || npc != 1))
                    continue;
                var local = town.residents[npc];
                Press("resident" + npc);
                for (int i = 0; i < Frames(67); i++)
                    yield return null;
                if (
                    root.Q<Label>("dialogue").text != local.Line(0, screen.previewTownTime)
                    || root.Q<Label>("panelTitle").text != local.caption
                )
                    throw new Exception(
                        "Missing local conversation " + townId + " " + local.caption
                    );
                Capture((npc == 0 ? "talk-" : "neighbor-" + npc + "-") + townId);
                if (!film)
                    for (int i = 1; i < local.dialogue.Length; i++)
                    {
                        Press("more");
                        yield return null;
                        if (root.Q<Label>("dialogue").text != local.dialogue[i])
                            throw new Exception("Incorrect dialogue " + local.caption);
                    }
                Press("back");
                for (int i = 0; i < Frames(14); i++)
                    yield return null;
            }

            Press("storefront");
            yield return null;
            var filter = root.Q<Button>("localGear");
            if (!filter.enabledSelf)
                throw new Exception("Missing filter " + townId);
            if (!film)
            {
                var weapons = root.Query<Button>(className: "stock").ToList();
                foreach (WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))
                {
                    int forSale = weapons
                        .FindAll(row =>
                            Gear.Find((ItemId)int.Parse(row.name.Substring(4))).Kind == kind
                        )
                        .Count;
                    if ((root.Q<Button>("kind" + kind) != null) != (forSale > 0))
                        throw new Exception("Incorrect weapon filter " + kind + " in " + townId);
                    if (forSale == 0)
                        continue;
                    Press("kind" + kind);
                    yield return null;
                    var rows = root.Query<Button>(className: "stock").ToList();
                    if (rows.Count != forSale)
                        throw new Exception("Missing items for " + kind + " in " + townId);
                    foreach (var row in rows)
                        if (Gear.Find((ItemId)int.Parse(row.name.Substring(4))).Kind != kind)
                            throw new Exception("Weapon filter mismatch");
                }
                Press("allGear");
                yield return null;
            }
            for (int i = 0; i < Frames(22); i++)
                yield return null;
            foreach (
                var slot in new[]
                {
                    EquipmentSlot.Weapon,
                    EquipmentSlot.Armor,
                    EquipmentSlot.Accessory,
                }
            )
            {
                if (slot != EquipmentSlot.Weapon)
                {
                    if (
                        film
                        && !(
                            townId == TownLayout.Start
                            || (townId == "Miolca" || townId == "Solvane")
                                && slot == EquipmentSlot.Armor
                            || (townId == "Nemris" || townId == "Safra")
                                && slot == EquipmentSlot.Accessory
                        )
                    )
                        continue;
                    Press("slot" + slot);
                    for (int i = 0; i < Frames(40); i++)
                        yield return null;
                }
                if (!film)
                {
                    foreach (var frame in CheckShopTab(town, slot))
                        yield return frame;
                }
                else if (
                    townId == "Solvane" && slot == EquipmentSlot.Armor
                    || townId == "Safra" && slot == EquipmentSlot.Accessory
                )
                {
                    var list = root.Q<ScrollView>("stockList");
                    var end = list.contentContainer[list.childCount - 1];
                    float start = list.verticalScroller.value;
                    for (int frame = 1; frame <= 24; frame++)
                    {
                        list.verticalScroller.value = Mathf.SmoothStep(
                            start,
                            list.verticalScroller.highValue,
                            frame / 24f
                        );
                        yield return null;
                    }
                    Press(end.name);
                    for (int frame = 0; frame < 54; frame++)
                        yield return null;
                }
                Press("localGear");
                for (int i = 0; i < Frames(57); i++)
                    yield return null;
                Capture("local-" + townId + "-" + slot);
                var expected = Array.FindAll(market.exclusive, o => Gear.Find(o.item).Slot == slot);
                if (root.Query<Button>(className: "stock").ToList().Count != expected.Length)
                    throw new Exception("Wrong number of local items in " + townId);
                foreach (var offer in expected)
                {
                    var row = root.Q<Button>("item" + (int)offer.item);
                    if (row == null || row.Q<Label>("itemName").text != Gear.Find(offer.item).Name)
                        throw new Exception("Missing item " + offer.item);
                }
                if (townId == "Galdobel" && slot == EquipmentSlot.Weapon)
                {
                    Press("item" + (int)ItemId.ForgeHammer);
                    for (int i = 0; i < Frames(37); i++)
                        yield return null;
                    Press("buy");
                    for (int i = 0; i < Frames(47); i++)
                        yield return null;
                    Capture("bought-local");
                    if (
                        screen.Equipment.Weapon.Id != ItemId.ShortSword
                        || root.Q<Label>("gearWallet").text != "40 G"
                    )
                        throw new Exception("Local purchase");
                }
            }
            Press("back");
            yield return null;
            if (townId == "Miolca")
            {
                for (int i = 0; i < Frames(22); i++)
                    yield return null;
                Press("equipment");
                for (int i = 0; i < Frames(34); i++)
                    yield return null;
                Press("localGear");
                for (int i = 0; i < Frames(38); i++)
                    yield return null;
                if (!root.Q<Label>("marketName").text.Contains("ガルドベル"))
                    throw new Exception("Owned item lost its origin");
                Capture("foreign-item");
                Press("equip");
                for (int i = 0; i < Frames(42); i++)
                    yield return null;
                Press("back");
                yield return null;
            }
            carryingHammer |= townId == "Miolca";
            if (carryingHammer && screen.Equipment.Weapon.Id != ItemId.ForgeHammer)
                throw new Exception("Cross town equipment failed");
        }
        for (int i = 0; i < Frames(44); i++)
            yield return null;
        recorder?.Dispose();
        recorder = null;
        screen.ReplaySeed = 16;
        Press("depart");
        yield return null;
        Press("grassland");
        yield return null;
        var duel = new Duel(
            screen.Player,
            screen.Equipment,
            TownLayout.Load(screen.CurrentTown).field.Encounter(16),
            16
        );
        var strike = duel.Resolve(Move.Slash)[0];
        Press("slash");
        while (arena.Elapsed < .06f)
            yield return null;
        if (arena.Action.Damage != strike.Damage)
            throw new Exception("Regional weapon does not match preview");
        Debug.Log(
            "Town guides, travel, local filters, scrolling, remote inventory and regional attack checks passed"
        );
    }
}
