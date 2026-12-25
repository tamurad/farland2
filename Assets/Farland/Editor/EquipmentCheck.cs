using System;
using System.Collections;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    static void CheckEquipment()
    {
        foreach (
            var (id, speed, hit, rate, multiplier, damage, crit, skill, strongBlowDamage) in new[]
            {
                (ItemId.ShortSword, 12, 90, 10, 150, 13, 28, 100, 32),
                (ItemId.WatchKnife, 15, 95, 20, 190, 9, 26, 110, 26),
                (ItemId.SmithHammer, 10, 74, 6, 210, 17, 52, 90, 37),
                (ItemId.GateSpear, 11, 93, 8, 130, 14, 26, 95, 31),
                (ItemId.SpringStaff, 13, 88, 15, 160, 14, 34, 125, 44),
            }
        )
        {
            var equipment = new Loadout(id);
            var sword = Gear.Find(ItemId.ShortSword);
            if (equipment.Weapon.Power - sword.Power != 2 * (equipment.Weight - sword.Weight))
                throw new Exception("Starter power/weight exchange changed: " + id);
            var normal = new Duel(equipment: equipment);
            var combat = normal.Combat;
            if (
                combat.Speed != speed
                || combat.HitRate != hit
                || combat.CriticalRate != rate
                || combat.CriticalDamage != multiplier
                || combat.SkillMultiplier != skill
                || normal.Resolve(Move.Slash)[0].Damage != damage
            )
                throw new Exception("Incorrect weapon profile: " + id);
            var critical = new Duel(equipment: equipment, seed: 8).Resolve(Move.Slash)[0];
            if (!critical.Critical || critical.Heavy || critical.Damage != crit)
                throw new Exception("Critical damage failed: " + id);
            var miss = new Duel(Trained(), equipment, seed: 21);
            var strike = miss.Resolve(Move.Slash)[0];
            // Strong Blow starts fully charged, and a miss keeps the charge full.
            if (
                strike.Damage != 0
                || strike.Critical
                || miss.Hero != 81
                || miss.Charge != Duel.StrongBlowCharges
            )
                throw new Exception("Miss or counter failed: " + id);
            miss.Resolve(Move.Slash);
            var strongBlow = miss.Resolve(Move.StrongBlow)[0];
            if (strongBlow.Damage != strongBlowDamage || !strongBlow.Heavy || strongBlow.Critical)
                throw new Exception("Incorrect skill damage or effect");
        }

        foreach (WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))
            if (WeaponProfile.For(kind).CriticalRate is < 6 or > 20)
                throw new Exception("Critical rate outside 6-20%: " + kind);

        var hammer = new Duel(
            new PlayerStats(Job.Warrior, 100),
            new Loadout(ItemId.SmithHammer, ItemId.None, ItemId.RubyRing),
            Element.Neutral,
            8
        );
        var smash = hammer.Resolve(Move.Slash)[0];
        if (!smash.Critical || smash.Damage != 63)
            throw new Exception("Hammer critical must truncate after multiplying by 210 percent");
        var skillMiss = new Duel(Trained(), seed: 23);
        skillMiss.Resolve(Move.Slash);
        skillMiss.Resolve(Move.Slash);
        var failed = skillMiss.Resolve(Move.StrongBlow)[0];
        if (
            failed.Damage != 0
            || failed.Critical
            || failed.Debuff != DebuffResult.None
            || skillMiss.Charge != 0
            || skillMiss.Mana != 38
        )
            throw new Exception("Missed skill applied a debuff or refunded charge");
        CombatStats Stats(ItemId armor, ItemId accessory) =>
            new(default, new Loadout(ItemId.ShortSword, armor, accessory), Element.Fire);
        var leather = Stats(ItemId.Leather, ItemId.RubyRing);
        var plate = Stats(ItemId.Plate, ItemId.Feather);
        var robe = Stats(ItemId.Robe, ItemId.SapphireCharm);
        if (
            leather.Defense != 15
            || leather.Attack != 28
            || leather.HitRate != 90
            || plate.Defense != 25
            || plate.Speed != CombatStats.SpeedFloor
            || plate.HitRate != 95
            || robe.Defense != 13
            || robe.Faith != 15
            || robe.Attack != 24
            || Stats(ItemId.None, ItemId.Feather).HitRate != 95
            || Stats(ItemId.Leather, ItemId.WoodRing).Defense != 17
            || Stats(ItemId.Leather, ItemId.LightCharm).Defense != 20
            || CombatStats.Affinity(Element.Wind, Element.Water) != 120
            || CombatStats.Affinity(Element.Dark, Element.Light) != 120
            || CombatStats.Affinity(Element.Light, Element.Dark) != 120
        )
            throw new Exception("Armor, accessory, weight or affinity failed");

        CheckSpeed();
        var legacy = TownInventory.Restore(
            "{\"gold\":120,\"owned\":5,\"equipped\":2,\"profession\":3,\"experience\":125}",
            true
        );
        if (
            legacy.Gold != 120
            || legacy.Stats.Profession != Job.Mage
            || legacy.Stats.Experience != 125
            || legacy.Equipment.Weapon.Id != ItemId.SmithHammer
            || !legacy.Owns(ItemId.ShortSword)
            || legacy.Equipment.Armor != null
            || legacy.TryEquip(EquipmentSlot.Armor, ItemId.SmithHammer)
            || legacy.TryEquip(EquipmentSlot.Weapon, ItemId.None)
            || legacy.TryEquip(EquipmentSlot.Weapon, ItemId.SpringStaff)
        )
            throw new Exception("Legacy inventory migration or slot validation failed");
        var town = TownLayout.Load(TownLayout.Start);
        if (
            !legacy.TryBuy(town, "storefront", ItemId.Robe)
            || legacy.TryBuy(town, "storefront", ItemId.Robe)
            || legacy.Gold != 0
            || legacy.TryBuy(town, "storefront", ItemId.Leather)
            || !legacy.Owns(ItemId.Robe)
            || legacy.Equipment.Armor != null
            || !legacy.TryEquip(EquipmentSlot.Armor, ItemId.Robe)
        )
            throw new Exception("Purchase, duplicate charge or manual equip failed");
        var saved = TownInventory.Restore(JsonUtility.ToJson(legacy));
        if (
            saved.Gold != 0
            || saved.Equipment.Armor?.Id != ItemId.Robe
            || saved.Equipment.Weapon.Id != ItemId.SmithHammer
            || !saved.TryEquip(EquipmentSlot.Armor, ItemId.None)
            || !saved.TryEquip(EquipmentSlot.Armor, ItemId.Robe)
            || saved.Stats.Experience != 125
        )
            throw new Exception("Inventory round trip failed");
        Debug.Log("Weapon profiles, armor, accessories, rolls and legacy inventory checks passed");
    }

    static void CheckSpeed()
    {
        var knife = new Loadout(ItemId.WatchKnife);
        var fast = new Duel(equipment: knife);
        var slow = new Duel(equipment: knife, rivalSpeed: 20);
        var high = new Duel(new PlayerStats(Job.Thief, PlayerStats.ExpCap), rivalSpeed: 1);
        if (
            fast.Combat.DodgeRate != 10
            || fast.Combat.HitRate != 95
            || slow.Combat.HitRate != 94
            || slow.Combat.DodgeRate != 10
            || high.Combat.DodgeRate != 18
            || high.Combat.HitRate != 94
            || new Duel(rivalSpeed: 90).Combat.HitRate != 82
            || new Duel(rivalSpeed: 8).Combat.HitRate != 90
        )
            throw new Exception("Speed comparison or passive dodge failed");
    }

    static void CheckStartingBalance()
    {
        const int samples = 100000;
        foreach (var item in Gear.All)
        {
            if (item.Slot != EquipmentSlot.Weapon)
                continue;
            var loadout = new Loadout(item.Id);
            var stats = new CombatStats(default, loadout, Element.Neutral);
            int hits = 0,
                criticals = 0,
                total = 0;
            for (int seed = 1; seed <= samples; seed++)
            {
                var duel = new Duel(default, loadout, Element.Neutral, seed);
                if (duel.RivalOpens)
                    duel.Open();
                var strike = duel.Resolve(Move.Slash)[0];
                if (strike.Damage > 0)
                    hits++;
                if (strike.Critical)
                    criticals++;
                total += strike.Damage;
            }
            double hit = 100.0 * hits / samples;
            double rate = 100.0 * criticals / hits;
            double average = (double)total / samples;
            if (
                Math.Abs(hit - stats.HitRate) > .55
                || Math.Abs(rate - stats.CriticalRate) > .5
                || average <= 0
            )
                throw new Exception("Weapon roll distribution changed: " + item.Id);
            Debug.Log(
                $"Balance {item.Id}: {samples} attacks, hit {hit:F2}%, crit {rate:F2}%, mean {average:F3}"
            );
        }
    }

    static IEnumerable CheckWeaponActions()
    {
        var root = doc.rootVisualElement;
        foreach (
            var (id, seed, power, damage) in new[]
            {
                (ItemId.SmithHammer, 1, 18, 17),
                (ItemId.WatchKnife, 2, 4, 13),
                (ItemId.GateSpear, 2, 12, 20),
                (ItemId.SpringStaff, 2, 8, 19),
            }
        )
        {
            screen.ReplaySeed = seed;
            if (screen.Equipment.Weapon.Id != id)
            {
                foreach (var frame in VisitSeller(id))
                    yield return frame;
                Press("shop");
                yield return null;
                Press("item" + (int)id);
                yield return null;
                if (root.Q<Label>("gearEffect").text != $"威力 {power}")
                    throw new Exception("Incorrect power preview for " + id);
                Capture("preview-" + id);
                foreach (string action in new[] { "buy", "toInventory", "equip", "back", "back" })
                {
                    Press(action);
                    yield return null;
                }
            }
            foreach (var frame in VisitTown(TownLayout.Start))
                yield return frame;
            Press("depart");
            yield return null;
            StartFixedDuel();
            yield return null;
            if (
                screen.Equipment.Weapon.Id != id
                || root.Q<Button>("slash").text != "攻撃"
                // Strong Blow is ready from turn 1, so the button also shows its MP cost.
                || !root.Q<Button>("strongBlow").text.StartsWith("強打\n")
            )
                throw new Exception("Wrong move after switching to " + id);
            Press("slash");
            while (arena.Elapsed < .05f)
                yield return null;
            if (arena.Action.Damage != damage || Rival != $"{145 - damage} / 145")
                throw new Exception("Wrong damage after switching to " + id);
            Capture("attack-" + id);
            Press("next");
            yield return null;
            foreach (
                string action in new[]
                {
                    "slash",
                    "strongBlow",
                    "slash",
                    "slash",
                    "slash",
                    "strongBlow",
                    "slash",
                    "slash",
                    "slash",
                }
            )
            {
                if (Rival == "0 / 145")
                    break;
                if (action == "strongBlow")
                {
                    CheckCharge(Duel.StrongBlowCharges);
                    Capture("ready-" + id);
                }
                Press(action);
                yield return null;
                Press("next");
                yield return null;
            }
            if (Rival != "0 / 145")
                throw new Exception("Weapon encounter did not finish: " + id);
            Press("next");
            yield return null;
            Press("innMenu");
            yield return null;
        }
        Press("equipment");
        yield return null;
        Press("item2");
        yield return null;
        Press("equip");
        yield return null;
        Press("back");
        yield return null;
        if (root.Q<Label>("wallet").text != "150 G" || screen.Player.Experience != 200)
            throw new Exception("Weapons or rewards applied twice");
        Debug.Log("All five equipped weapon actions and flat power checks passed");
    }

    static IEnumerable BuyPlate()
    {
        foreach (var frame in VisitSeller(ItemId.Plate))
            yield return frame;
        Press("shop");
        yield return null;
        Press("slotArmor");
        yield return null;
        Press("item6");
        yield return null;
        Capture("armor");
        Press("buy");
        yield return null;
        Press("back");
        yield return null;
        foreach (var frame in VisitTown(TownLayout.Start))
            yield return frame;
    }

    static IEnumerable CheckEquipmentScreen()
    {
        var root = doc.rootVisualElement;
        Press("shop");
        yield return null;
        Press("slotAccessory");
        yield return null;
        Press("item10");
        yield return null;
        Capture("accessory");
        Press("buy");
        yield return null;
        if (screen.Equipment.Armor != null || screen.Equipment.Accessory != null)
            throw new Exception("Bought items should stay in the bag until equipped");
        foreach (
            string action in new[]
            {
                "back",
                "equipment",
                "slotArmor",
                "equip",
                "slotAccessory",
                "equip",
                "back",
            }
        )
        {
            Press(action);
            yield return null;
        }
        if (
            root.Q<Label>("wallet").text != "165 G"
            || screen.Equipment.Armor?.Id != ItemId.Plate
            || screen.Equipment.Accessory?.Id != ItemId.Feather
        )
            throw new Exception("Equipment purchase or effective stats failed");
        CheckTownSummary();
        Press("heroPortrait");
        yield return null;
        CheckStatusValues(TownLayout.Load(TownLayout.Start));
        if (
            root.Q<Label>("defense").text != "26"
            || root.Q<Label>("townSpeed").text != "10"
            || !root.Q("levelGains")
                .Query<Label>("gain")
                .ToList()
                .Exists(l => l.text == "基礎速さ +1")
        )
            throw new Exception("Equipped stats missing");
        Capture("status-equipped");
        // A change made from the status page should be visible as soon as we return.
        Press("statusEquipment");
        yield return null;
        Press("slotArmor");
        yield return null;
        Capture("status-change");
        Press("equip");
        yield return null;
        Press("back");
        yield return null;
        CheckStatusValues(TownLayout.Load(TownLayout.Start));
        if (root.Q<Label>("defense").text != "11" || root.Q<Label>("townSpeed").text != "10")
            throw new Exception("Status did not refresh after removing armor");
        Press("statusEquipment");
        yield return null;
        Press("slotArmor");
        yield return null;
        Press("equip");
        yield return null;
        Press("back");
        yield return null;
        CheckStatusValues(TownLayout.Load(TownLayout.Start));
        Press("back");
        yield return null;
        Press("equipment");
        yield return null;
        Capture("equipment");
        foreach (var slot in new[] { EquipmentSlot.Armor, EquipmentSlot.Accessory })
        {
            Press("slot" + slot);
            yield return null;
            if (
                slot == EquipmentSlot.Armor
                && !root.Q("rates").Query<Label>("metricValue").ToList()[1].text.Contains("10")
            )
                throw new Exception("Speed left its floor when previewing without plate");
            var item = screen.Equipment.Get(slot);
            Press("equip");
            yield return null;
            if (screen.Equipment.Get(slot) != ItemId.None)
                throw new Exception("Unable to remove " + slot);
            Press("equip");
            yield return null;
            if (screen.Equipment.Get(slot) != item || root.Q<Label>("wallet").text != "165 G")
                throw new Exception("Unable to freely re-equip " + slot);
        }
        Press("back");
        yield return null;
        Press("innMenu");
        yield return null;
        foreach (int seed in new[] { 11, 8 })
        {
            screen.ReplaySeed = seed;
            Press("depart");
            yield return null;
            StartFixedDuel();
            yield return null;
            if (
                !root.Q<Label>("heroAttack").text.EndsWith("33")
                || !root.Q<Label>("heroDefense").text.EndsWith("26")
                || root.Q<Button>("slash").text != "攻撃"
            )
                throw new Exception("Equipment profile missing in battle");
            Press("slash");
            while (arena.Elapsed < .05f)
                yield return null;
            bool critical = seed == 8;
            if (
                arena.Action.Critical != critical
                || Rival != (critical ? "91 / 145" : "145 / 145")
                || root.Q<Label>("damagePopup").text != (critical ? "54" : "ミス")
            )
                throw new Exception("Miss/critical feedback failed");
            Capture(critical ? "critical" : "miss");
            Press("next");
            yield return null;
            if (HP != (critical ? "91 / 96" : "94 / 96"))
                throw new Exception("Armor failed to reduce counter damage");
            // The first attempt for seed 11 fails, the next one succeeds.
            for (int attempt = 0; attempt < (critical ? 1 : 2); attempt++)
            {
                Press("flee");
                yield return null;
                if (arena.Active)
                {
                    Press("next");
                    yield return null;
                }
            }
            if (!root.Q<Label>("info").text.Contains("逃走成功"))
                throw new Exception("Weapon test did not leave via escape");
            Press("next");
            yield return null;
            Press("innMenu");
            yield return null;
        }
        screen.ReplaySeed = ExampleSeed;
        Debug.Log("Equipment menu, loadout, miss and critical checks passed");
    }
}
