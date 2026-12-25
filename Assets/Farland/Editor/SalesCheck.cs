using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    static void CheckSales()
    {
        var map = UnityEngine.Object.Instantiate(TownLayout.Load(TownLayout.Start));
        map.name = TownLayout.Start;
        try
        {
            var shop = Array.Find(map.facilities, f => f.service == TownLayout.Service.Equipment);
            var bag = TownInventory.Restore("{\"gold\":300}");
            if (
                bag.SellPrice(ItemId.ShortSword) != null
                || bag.TrySell(ItemId.ShortSword)
                || bag.TrySell(ItemId.SmithHammer)
                || bag.TrySell(ItemId.None)
            )
                throw new Exception("Sold an unavailable item or the only weapon");
            shop.stock = new[]
            {
                new TownLayout.Offer { item = ItemId.WatchKnife, price = 75 },
            };
            if (!bag.TryBuy(map, shop.id, ItemId.WatchKnife))
                throw new Exception("Test purchase failed");
            shop.stock[0].price = 140;
            bag = TownInventory.Restore(JsonUtility.ToJson(bag));
            if (
                bag.SellPrice(ItemId.WatchKnife) != 37
                || !bag.TrySell(ItemId.WatchKnife)
                || bag.Gold != 262
                || bag.TrySell(ItemId.WatchKnife)
            )
                throw new Exception("Receipt price, odd amount rounding or repeated sale");
            shop.stock = Array.Empty<TownLayout.Offer>();
            foreach (
                var (id, slot, price) in new[]
                {
                    (ItemId.Feather, EquipmentSlot.Accessory, 80),
                    (ItemId.Leather, EquipmentSlot.Armor, 30),
                    (ItemId.WatchKnife, EquipmentSlot.Weapon, 80),
                }
            )
            {
                var gold = bag.Gold;
                var bare = slot == EquipmentSlot.Weapon ? ItemId.ShortSword : ItemId.None;
                // Equipped items cannot be sold until they are taken off.
                if (
                    !bag.TryBuy(map, shop.id, id)
                    || !bag.TryEquip(slot, id)
                    || bag.SellPrice(id) != null
                    || bag.TrySell(id)
                    || !bag.Owns(id)
                    || !bag.TryEquip(slot, bare)
                    || !bag.TrySell(id)
                    || bag.Gold != gold - price / 2
                    || bag.Owns(id)
                    || bag.Equipment.Get(slot)
                        != (slot == EquipmentSlot.Weapon ? ItemId.ShortSword : ItemId.None)
                )
                    throw new Exception("Sale of equipped or removed item " + id);
                bag = TownInventory.Restore(JsonUtility.ToJson(bag));
                if (bag.Owns(id) || bag.Gold != gold - price / 2 || bag.TrySell(id))
                    throw new Exception("Sold item reappeared after save " + id);
            }
            var migrated = TownInventory.Restore(
                "{\"items\":[0,1,5,8],\"weapon\":0,\"armor\":5,\"accessory\":8}"
            );
            if (
                migrated.SellPrice(ItemId.Leather) != null
                || migrated.SellPrice(ItemId.RubyRing) != null
                || migrated.SellPrice(ItemId.ShortSword) != null
                || !migrated.TryEquip(EquipmentSlot.Armor, ItemId.None)
                || !migrated.TryEquip(EquipmentSlot.Accessory, ItemId.None)
                || !migrated.TryEquip(EquipmentSlot.Weapon, ItemId.WatchKnife)
                || migrated.SellPrice(ItemId.Leather) != 15
                || migrated.SellPrice(ItemId.RubyRing) != 50
                || migrated.SellPrice(ItemId.ShortSword) != 25
                || !migrated.TrySell(ItemId.ShortSword)
            )
                throw new Exception("v2 sale price migration");
            migrated = TownInventory.Restore(JsonUtility.ToJson(migrated));
            if (
                migrated.Owns(ItemId.ShortSword)
                || migrated.Equipment.Weapon.Id != ItemId.WatchKnife
                || migrated.TrySell(ItemId.WatchKnife)
                || !migrated.TryBuy(map, shop.id, ItemId.ShortSword)
            )
                throw new Exception("Starter sword resurrected or not repurchasable");
            var oldSpear = TownInventory.Restore("{\"items\":[0,43]}");
            if (
                oldSpear.SellPrice(ItemId.GalePike) != 450
                || !oldSpear.TrySell(ItemId.GalePike)
                || oldSpear.Gold != Countries.StartingGold + 450
            )
                throw new Exception("Repricing applied to a previous purchase");
            var rich = TownInventory.Restore("{\"gold\":2147483647,\"items\":[0,1]}");
            if (!rich.TrySell(ItemId.WatchKnife) || rich.Gold <= int.MaxValue)
                throw new Exception("A large market balance was truncated");
            rich = TownInventory.Restore("{\"gold\":9223372036854775807,\"items\":[0,1]}");
            if (
                rich.TrySell(ItemId.WatchKnife)
                || !rich.Owns(ItemId.WatchKnife)
                || rich.Gold != long.MaxValue
            )
                throw new Exception("Sale overflow");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(map);
        }
        Debug.Log(
            "Sales checks passed: actual paid amount, migration, worn gear, last weapon, repeat, overflow"
        );
    }

    static IEnumerable CheckSalesScreen(bool film)
    {
        var root = doc.rootVisualElement;
        var bag = screen.ReplayInventory;
        string Value(string id) => root.Q<Label>(id).text;
        if (!screen.TryEnterTown("Galdobel"))
            throw new Exception("Hammer shop unavailable");
        for (int i = 0; i < 8; i++)
            yield return null;
        if (film)
            recorder = new ReplayCapture("Logs/sales-replay");
        for (int i = 0; i < (film ? 35 : 2); i++)
            yield return null;
        foreach (
            string key in new[]
            {
                "shop",
                "item2",
                "buy",
                "toInventory",
                "equip",
                "item0",
                "equip",
                "item2",
                "sell",
            }
        )
        {
            Press(key);
            for (int i = 0; i < (film ? 43 : 4); i++)
                yield return null;
            if (key == "equip" && screen.Equipment.Weapon.Id == ItemId.SmithHammer)
            {
                if (root.Q<Button>("sell").enabledSelf)
                    throw new Exception("Worn hammer for sale");
                Capture("sale-worn");
            }
        }
        if (
            Value("saleName") != Gear.Find(ItemId.SmithHammer).Name
            || !Value("saleQuestion").Contains("90 G")
            || !Value("saleBalance").Contains("210 G")
            || !Value("saleEffect").Contains("持ち物からなくなります")
        )
            throw new Exception("Incorrect confirmation");
        Capture("sale-confirm");
        if (root.Q("confirmSale").worldBound.xMin < root.worldBound.center.x)
            throw new Exception("Confirmation overlaps the initial sell button");
        if (!film)
        {
            foreach (var (w, h) in new[] { (720, 1560), (768, 1024), (1280, 720), (720, 1280) })
            {
                Resize(w, h);
                for (int i = 0; i < 6; i++)
                    yield return null;
                Capture($"sale-confirm-{w}x{h}");
                if (
                    root.Q("saleDetails").worldBound.Overlaps(root.Q("gearActions").worldBound)
                    || root.Q("confirmSale").worldBound.yMax > root.worldBound.yMax + 1
                )
                    throw new Exception("Clipped confirmation at " + w);
            }
        }
        Press("cancelSale");
        for (int i = 0; i < (film ? 36 : 4); i++)
            yield return null;
        if (
            bag.Gold != 120
            || screen.Equipment.Weapon.Id != ItemId.ShortSword
            || !bag.Owns(ItemId.SmithHammer)
        )
            throw new Exception("Cancel changed the inventory");
        Press("sell");
        for (int i = 0; i < (film ? 38 : 4); i++)
            yield return null;
        Press("confirmSale");
        for (int i = 0; i < (film ? 65 : 4); i++)
            yield return null;
        if (
            bag.Gold != 210
            || screen.Equipment.Weapon.Id != ItemId.ShortSword
            || bag.Owns(ItemId.SmithHammer)
            || root.Q("item2") != null
            || root.Q<Button>("sell").enabledSelf
            || Value("gearWallet") != "210 G"
            || Value("wallet") != "210 G"
            || !Value("storeNote").Contains("90 G")
        )
            throw new Exception("Incorrect successful sell state");
        Capture("sale-done");
        Press("back");
        for (int i = 0; i < (film ? 50 : 4); i++)
            yield return null;
        if (!root.Q<Button>("buy").enabledSelf || !root.Q<Button>("buy").text.Contains("180 G"))
            throw new Exception("Sold item should be purchasable again at its full price");
        Press("back");
        for (int i = 0; i < (film ? 33 : 4); i++)
            yield return null;
        if (film)
        {
            recorder.Dispose();
            recorder = null;
        }
        else
        {
            foreach (
                string key in new[]
                {
                    "shop",
                    "slotArmor",
                    "item5",
                    "buy",
                    "toInventory",
                    "equip",
                    "equip",
                    "sell",
                    "confirmSale",
                }
            )
            {
                Press(key);
                for (int i = 0; i < 4; i++)
                    yield return null;
            }
            Capture("sale-empty");
            if (
                bag.Gold != 195
                || bag.Equipment.Armor != null
                || root.Q("noGear") == null
                || root.Q("sell") != null
            )
                throw new Exception("Empty armor tab");
            foreach (string key in new[] { "back", "back", "heroPortrait", "statusEquipment" })
            {
                Press(key);
                for (int i = 0; i < 4; i++)
                    yield return null;
            }
            Capture("sale-inventory");
            Press("back");
            yield return null;
            if (root.Q("statusTraining") == null)
                throw new Exception("Lost status navigation during sale");
            Press("back");
            yield return null;
            // Verify eight-digit prices, independent of real PlayerPrefs.
            JsonUtility.FromJsonOverwrite("{\"gold\":36000000}", bag);
            if (!screen.TryEnterTown("Rievel"))
                throw new Exception("Price test town unavailable");
            for (int i = 0; i < 5; i++)
                yield return null;
            Capture("sale-rich");
            foreach (string key in new[] { "shop", "localGear" })
            {
                Press(key);
                for (int i = 0; i < 4; i++)
                    yield return null;
            }
            var pike = root.Q<Button>("item" + (int)ItemId.GalePike);
            root.Q<ScrollView>("stockList").ScrollTo(pike);
            for (int i = 0; i < 4; i++)
                yield return null;
            Press(pike.name);
            for (int i = 0; i < 5; i++)
                yield return null;
            foreach (var (w, h) in new[] { (720, 1560), (768, 1024), (1280, 720), (720, 1280) })
            {
                Resize(w, h);
                for (int i = 0; i < 6; i++)
                    yield return null;
                root.Q<ScrollView>("stockList").ScrollTo(pike);
                for (int i = 0; i < 4; i++)
                    yield return null;
                Capture($"price-{w}x{h}");
                var amount = pike.Q<Label>("price");
                if (
                    amount.text != "36,000,000 G"
                    || amount.isElided
                    || root.Q<Label>("gearWallet").isElided
                    || root.Q<Button>("buy").isElided
                    || !root.Q<Button>("buy").enabledSelf
                    || pike.Q("columnWeight").worldBound.xMax > amount.worldBound.xMin + 1
                )
                    throw new Exception("Clipped large price at " + w);
            }
            Press("buy");
            yield return null;
            Press("toInventory");
            for (int i = 0; i < 5; i++)
                yield return null;
            Capture("sale-pike");
            if (
                bag.Gold != 0
                || !root.Q<Button>("sell").text.Contains("18,000,000 G")
                || root.Q<Button>("sell").isElided
            )
                throw new Exception("Large sale button");
            Press("sell");
            for (int i = 0; i < 5; i++)
                yield return null;
            Capture("sale-pike-confirm");
            Press("confirmSale");
            for (int i = 0; i < 5; i++)
                yield return null;
            if (
                bag.Gold != 18000000
                || Value("wallet") != "18,000,000 G"
                || bag.Owns(ItemId.GalePike)
            )
                throw new Exception("Large sale proceeds");
            foreach (var frame in CheckRegionalSales())
                yield return frame;
            foreach (var frame in CheckFullInventory())
                yield return frame;
        }
        Debug.Log("Sale UI checks passed: equip, cancel, sell, replacement, wallet, repurchase");
    }

    static IEnumerable CheckFullInventory()
    {
        var bag = screen.ReplayInventory;
        var catalog = MarketCatalog.Shared;
        var prices = new Dictionary<ItemId, int>
        {
            [ItemId.ShortSword] = catalog.StandardPrice(ItemId.ShortSword),
        };
        foreach (var market in catalog.towns)
        {
            foreach (var frame in VisitTown(market.town))
                yield return frame;
            var town = TownLayout.Load(market.town);
            var shop = Array.Find(
                town.facilities,
                site => site.service == TownLayout.Service.Equipment
            );
            var remaining = catalog.Stock(town, shop).FindAll(offer => !bag.Owns(offer.item));
            int budget = remaining.Sum(offer => offer.price);
            JsonUtility.FromJsonOverwrite("{\"gold\":" + budget + "}", bag);
            foreach (var offer in remaining)
            {
                if (!bag.TryBuy(town, shop.id, offer.item))
                    throw new Exception("Could not add " + offer.item);
                prices.Add(offer.item, offer.price);
            }
            if (bag.Gold != 0)
                throw new Exception("Incorrect shop total for " + town.name);
        }
        foreach (var frame in VisitTown(TownLayout.Start))
            yield return frame;
        var root = doc.rootVisualElement;
        Press("equipment");
        for (int frame = 0; frame < 4; frame++)
            yield return null;
        foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
        {
            Press("slot" + slot);
            for (int frame = 0; frame < 4; frame++)
                yield return null;
            var list = root.Q<ScrollView>("stockList");
            var rows = list.Query<Button>(className: "stock").ToList();
            if (rows.Count != Gear.All.Count(item => item.Slot == slot))
                throw new Exception("Incomplete inventory for " + slot);
            var last = rows[rows.Count - 1];
            list.ScrollTo(last);
            for (int frame = 0; frame < 4; frame++)
                yield return null;
            Press(last.name);
            yield return null;
            Press("equip");
            for (int frame = 0; frame < 4; frame++)
                yield return null;
            if ((int)bag.Equipment.Get(slot) != int.Parse(last.name.Substring(4)))
                throw new Exception("Failed to equip final row of " + slot);
            Capture("full-inventory-" + slot);
        }
        Press("back");
        yield return null;
        var saved = TownInventory.Restore(JsonUtility.ToJson(bag));
        foreach (var gear in Gear.All)
            if (
                !saved.Owns(gear.Id)
                || saved.SellPrice(gear.Id)
                    != (saved.Wears(gear.Id) ? (int?)null : prices[gear.Id] / 2)
            )
                throw new Exception("Lost item or price after reload: " + gear.Id);
        // Reopening a long list should put the worn row in reach without scrolling again.
        Press("equipment");
        for (int frame = 0; frame < 5; frame++)
            yield return null;
        foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
        {
            var worn = saved.Equipment.Get(slot);
            if (worn != bag.Equipment.Get(slot))
                throw new Exception("Lost equipped item after reload: " + slot);
            Press("slot" + slot);
            for (int frame = 0; frame < 5; frame++)
                yield return null;
            if (root.Q<Label>("gearName").text != Gear.Find(worn).Name)
                throw new Exception("Wrong preview after reopening " + slot);
            Press("item" + (int)worn);
            yield return null;
        }
        Press("back");
        yield return null;
        foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
        {
            var worn = saved.Equipment.Get(slot);
            if (
                !saved.TryEquip(
                    slot,
                    slot == EquipmentSlot.Weapon ? ItemId.ShortSword : ItemId.None
                )
                || saved.SellPrice(worn) != prices[worn] / 2
            )
                throw new Exception("Lost paid price after changing " + slot);
        }
        Debug.Log($"Full inventory checks passed: {Gear.All.Count} items, equipment and receipts");
    }

    static IEnumerable CheckRegionalSales()
    {
        var root = doc.rootVisualElement;
        var bag = screen.ReplayInventory;
        foreach (var key in new[] { "back", "back" })
        {
            Press(key);
            yield return null;
        }
        foreach (
            var (id, owner, price) in new[]
            {
                (ItemId.GlacierPlate, "Lusena", 14960000),
                (ItemId.GlacialBand, "Lusena", 4320000),
                (ItemId.SolarMail, "Solvane", 400000),
                (ItemId.SunDial, "Solvane", 1200000),
                (ItemId.DuneHide, "Safra", 250000),
                (ItemId.SalamanderBand, "Safra", 4320000),
                (ItemId.BasaltPlate, "Galdobel", 2480000),
                (ItemId.LunarSickle, "Nemris", 650000),
                (ItemId.HunterPin, "Miolca", 2800),
                (ItemId.SungrainKnife, TownLayout.Start, 36000),
            }
        )
        {
            var gear = Gear.Find(id);
            var gold = bag.Gold;
            foreach (var frame in VisitTown(owner))
                yield return frame;
            foreach (var key in new[] { "shop", "slot" + gear.Slot })
            {
                Press(key);
                for (int i = 0; i < 3; i++)
                    yield return null;
            }
            var row = root.Q<Button>("item" + (int)id);
            root.Q<ScrollView>("stockList").ScrollTo(row);
            for (int i = 0; i < 3; i++)
                yield return null;
            Press(row.name);
            for (int i = 0; i < 3; i++)
                yield return null;
            var amount = row.Q<Label>("price");
            if (amount.isElided || amount.text != $"{price:N0} G" || root.Q<Button>("buy").isElided)
                throw new Exception("Incorrect regional price for " + id);
            Capture("seller-" + id);
            foreach (var key in new[] { "buy", "toInventory", "equip", "back", "back" })
            {
                Press(key);
                for (int i = 0; i < 3; i++)
                    yield return null;
            }
            foreach (var frame in VisitTown(TownLayout.Start))
                yield return frame;
            if (bag.Gold != gold - price || bag.Equipment.Get(gear.Slot) != id)
                throw new Exception("Lost purchase on return: " + id);
            var filter = MarketCatalog.Shared.Origin(id) == null ? "allGear" : "localGear";
            if (bag.SellPrice(id).HasValue)
                throw new Exception("Equipped item sellable");
            var unequip = gear.Slot == EquipmentSlot.Weapon ? ItemId.ShortSword : ItemId.None;
            if (!bag.TryEquip(gear.Slot, unequip))
                throw new Exception("Could not remove " + id);
            foreach (
                var key in new[]
                {
                    "equipment",
                    "slot" + gear.Slot,
                    filter,
                    "item" + (int)id,
                    "sell",
                }
            )
            {
                Press(key);
                for (int i = 0; i < 3; i++)
                    yield return null;
            }
            var total = root.Q<Label>("saleBalance");
            if (
                total.isElided
                || !total.text.Contains($"{gold - price + price / 2:N0} G")
                || !root.Q<Label>("saleQuestion").text.Contains($"{price / 2:N0} G")
            )
                throw new Exception("Incorrect regional proceeds for " + id);
            Capture("resale-" + id);
            Press("confirmSale");
            for (int i = 0; i < 4; i++)
                yield return null;
            bool weapon = gear.Slot == EquipmentSlot.Weapon;
            if (
                bag.Gold != gold - price + price / 2
                || bag.Equipment.Get(gear.Slot) != (weapon ? ItemId.ShortSword : ItemId.None)
                || bag.Owns(id)
                || (root.Q("noGear") == null) != weapon
                || (weapon ? root.Q<Button>("sell")?.enabledSelf != false : root.Q("sell") != null)
            )
                throw new Exception("Regional sale or empty filter failed for " + id);
            Press("back");
            yield return null;
        }
        if (bag.Gold != 3690600)
            throw new Exception("Unexpected balance after ten purchases and sales");
        Debug.Log(
            "Regional sale checks passed: common and exclusive equipment bought, equipped and sold in Haarlen"
        );
    }
}
