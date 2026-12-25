using System;
using System.Collections;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    static IEnumerable CheckHunts()
    {
        // Keep both gate contracts and install two extra contracts in memory
        // for this test; both name the same species and one has an item-only bounty.
        var map = TownLayout.Load(screen.CurrentTown);
        var book = map.quests;
        var mine = map.HuntField;
        var original = book.hunts;
        var boss = book.Find(mine.requiredQuest);
        var lion = book.Find("bell_lion");
        TownInventory Bag() => screen.ReplayInventory;
        var root = doc.rootVisualElement;
        TownInventory.TestSnapshot = "";
        IEnumerable Steps(params string[] actions)
        {
            foreach (var id in actions)
            {
                Press(id);
                for (int i = 0; i < 4; i++)
                    yield return null;
            }
        }
        IEnumerable Fight()
        {
            int n = 0;
            while (!Rival.StartsWith("0 /") && !HP.StartsWith("0 /") && n++ < 25)
                foreach (var step in Steps("slash", "next"))
                    yield return step;
        }
        if (Bag().HasTutorial || Bag().Unlocked(mine) || Bag().TryAcceptHunt("missing"))
            throw new Exception("Fresh recruit started with hidden progress");
        foreach (var step in Steps("depart"))
            yield return step;
        foreach (
            var step in WorldViews(
                false,
                "hunt-locked",
                0,
                shot =>
                {
                    var panel = root.Q<Button>("mine");
                    if (
                        panel.Q("routeLock").worldBound.Overlaps(panel.Q("routeLevel").worldBound)
                        || panel.Q("routeGear").worldBound.Overlaps(panel.Q("routeLock").worldBound)
                        || panel
                            .Q("routeGear")
                            .worldBound.Overlaps(panel.Q("routeLegend").worldBound)
                        || !panel.Q<Label>("routeLevel").text.Contains("初期装備 Lv. 20〜")
                        || !root.Q<Button>("grassland")
                            .Q<Label>("routeLevel")
                            .text.Contains("1〜20")
                    )
                        throw new Exception(
                            $"Field lock or recommended levels overlap {shot}: level {panel.Q("routeLevel").worldBound}, gear {panel.Q("routeGear").worldBound}, lock {panel.Q("routeLock").worldBound}, legend {panel.Q("routeLegend").worldBound}"
                        );
                },
                "routeLock",
                "mine",
                "grassland"
            )
        )
            yield return step;
        foreach (var step in Steps("mine"))
            yield return step;
        var advice = root.Q<Label>("huntLevel");
        if (
            advice.text != "初期装備 Lv. 25〜　白花の剣＋歩兵の胸甲なら Lv. 10〜"
            || advice.isElided
        )
            throw new Exception("Gatekeeper and field have different recommended starter levels");
        foreach (var step in Steps("prepareHunt", "back", "acceptHunt"))
            yield return step;
        if (
            Bag().HuntStatus(boss.id) != HuntState.Accepted
            || Bag().Gold != Countries.StartingGold
            || Bag().Unlocked(mine)
        )
            throw new Exception("Premature payment or mine access");
        int earned = screen.Player.Training.Earned;
        screen.ReplaySeed = 2;
        foreach (var step in Steps("startHunt", "flee", "next"))
            yield return step;
        if (
            Bag().Gold != Countries.StartingGold
            || Bag().CurrentHp != Bag().Stats.MaxHp
            || Bag().Unlocked(mine)
            || Bag().HuntStatus(boss.id) != HuntState.Accepted
        )
            throw new Exception("Flight cleared the quest");
        foreach (var step in VisitTown("Galdobel"))
            yield return step;
        screen.ReplaySeed = 7;
        foreach (var step in Steps("tavern", "startHunt"))
            yield return step;
        if (screen.CurrentFoe.Kind != boss.target)
            throw new Exception("Changing towns lost quest");
        foreach (var step in Fight())
            yield return step;
        foreach (var step in Steps("next"))
            yield return step;
        if (
            Bag().Gold != Countries.StartingGold
            || Bag().CurrentHp != 1
            || Bag().Stats.Experience != 0
            || Bag().Stats.Training.Earned != earned
            || Bag().Unlocked(mine)
            || Bag().HuntStatus(boss.id) != HuntState.Accepted
            || Bag().CurrentTown != "Galdobel"
        )
            throw new Exception("Failed hunt paid a reward");
        foreach (var step in Steps("innMenu"))
            yield return step;
        foreach (var step in VisitTown(map.name))
            yield return step;
        var first = new QuestCatalog.Hunt
        {
            id = "farm",
            title = "麦畑の小さな影",
            routeId = "grassland",
            target = Species.Slime,
            brief = "麦畑のスライムを討伐してくれ。",
            completed = "畑に平穏が戻った。",
            rewardItem = ItemId.HunterPin,
        };
        var second = new QuestCatalog.Hunt
        {
            id = "well",
            title = "井戸の見張り",
            routeId = "grassland",
            target = Species.Slime,
            brief = "井戸を守ってほしい。",
            completed = "澄んだ水が汲めるようになった。",
            gold = 700,
            rewardItem = ItemId.HunterPin,
        };
        try
        {
            book.hunts = new[] { boss, lion, first, first };
            if (map.ValidationError() == null)
                throw new Exception("Duplicate quest ID allowed");
            book.hunts = new[] { boss, lion, first, second };
            if (map.ValidationError() != null)
                throw new Exception(map.ValidationError());
            foreach (var step in Steps("tavern"))
                yield return step;
            foreach (
                var step in WorldViews(
                    false,
                    "hunt-test-board",
                    0,
                    "hunt-blackhorn",
                    "hunt-farm",
                    "hunt-well",
                    "back"
                )
            )
                yield return step;
            foreach (
                var step in Steps(
                    "hunt-well",
                    "acceptHunt",
                    "back",
                    "hunt-farm",
                    "acceptHunt",
                    "back",
                    "back"
                )
            )
                yield return step;
            book.hunts = new[] { first, second, boss, lion };
            foreach (var step in ReloadFromSnapshot(TownInventory.TestSnapshot))
                yield return step;
            foreach (var quest in book.hunts)
                if (
                    Bag().HuntStatus(quest.id) != (quest == lion ? HuntState.Offered : HuntState.Accepted)
                    || Bag().TryAcceptHunt(quest.id)
                )
                    throw new Exception("State changed with board ordering");
            screen.ReplaySeed = 2;
            foreach (var step in Steps("depart", "grassland"))
                yield return step;
            foreach (var step in Fight())
                yield return step;
            foreach (var step in Steps("next"))
                yield return step;
            if (Bag().Owns(first.rewardItem) || Bag().HuntStatus(first.id) != HuntState.Accepted)
                throw new Exception("Roving monster credited a contract");
            var gold = Bag().Gold;
            foreach (var step in Steps("tavern", "hunt-farm", "startHunt"))
                yield return step;
            foreach (var step in Fight())
                yield return step;
            Capture("hunt-test-item");
            if (
                Bag().Gold != gold
                || !Bag().Owns(first.rewardItem)
                || Bag().Equipment.Accessory != null
                || Bag().HuntStatus(first.id) != HuntState.Cleared
                || Bag().HuntStatus(second.id) != HuntState.Accepted
                || root.Q<Label>("rewardItem").text != first.Item.Name
                || root.Q("loot").resolvedStyle.display != DisplayStyle.None
            )
                throw new Exception("Item-only bounty did not settle independently");
            foreach (
                var step in Steps(
                    "next",
                    "tavern",
                    "hunt-farm",
                    "seeReward",
                    "equip",
                    "back",
                    "back",
                    "hunt-well",
                    "startHunt"
                )
            )
                yield return step;
            foreach (var step in Fight())
                yield return step;
            Capture("hunt-test-both");
            foreach (var step in ReloadFromSnapshot(TownInventory.TestSnapshot))
                yield return step;
            if (
                Bag().Gold != gold + 700
                || Bag().Equipment.Accessory?.Id != first.rewardItem
                || Bag().SellPrice(first.rewardItem) != null
                || !Bag().TryEquip(EquipmentSlot.Accessory, ItemId.None)
                || Bag().SellPrice(first.rewardItem) != 1400
                || Bag().TryAcceptHunt(first.id)
                || Bag().TryAcceptHunt(second.id)
                || Bag().HuntStatus(second.id) != HuntState.Cleared
                || Bag().HuntStatus(boss.id) != HuntState.Accepted
                || Bag().Unlocked(mine)
                || !Bag().TrySell(first.rewardItem)
                || Bag().Owns(first.rewardItem)
            )
                throw new Exception("Repeated or conflicting quest payment");
            foreach (var step in Steps("toHome", "newGame"))
                yield return step;
            Debug.Log(
                "Hunt checks passed: locks, decline and retry, 2 towns, loss, flee, 3 simultaneous IDs, normal draw, item-only and combined rewards, inventory and reload"
            );
        }
        finally
        {
            book.hunts = original;
        }
        foreach (var step in CheckHuntPreparation())
            yield return step;
    }

    static void CheckPreparationBalance()
    {
        int ready = 0,
            waiting = 0,
            wins = 0,
            worst = 500;
        string low = "";
        foreach (var market in MarketCatalog.Shared.towns)
        {
            var town = TownLayout.Load(market.town);
            var field = town.HuntField;
            if (!field)
                continue;
            var target = town.quests.Find(field.requiredQuest).Encounter();
            var shop = Array.Find(town.facilities, x => x.service == TownLayout.Service.Equipment);
            foreach (int level in new[] { 2, 6, 10, 13, 20 })
            foreach (bool skill in new[] { false, true })
                for (int element = 1; element <= 5; element++)
                {
                    var bag = TownInventory.Restore(
                        "{\"experience\":"
                            + (level - 1) * 100
                            + ",\"gold\":25000,\"armor\":5,\"accessory\":11,"
                            + "\"currentTown\":\""
                            + market.town
                            + "\",\"personalElement\":"
                            + element
                            + ",\"playerName\":\"リナ\",\"allegiance\":2,"
                            + "\"holdings\":[{\"item\":0,\"price\":50},{\"item\":5,\"price\":30},{\"item\":11,\"price\":20}]"
                            + (
                                skill
                                    ? ",\"training\":[{\"job\":0,\"earned\":10,\"learned\":16,\"recordedCosts\":true}]"
                                    : ""
                            )
                            + "}"
                    );
                    if (bag.Stats.Training.KnowsStrongBlow != skill)
                        throw new Exception("Training setup");
                    var plan = bag.PrepareHunt(town);
                    for (int i = 0; i < 4 && plan.Step == TownInventory.HuntStep.Equipment; i++)
                    {
                        var funds = bag.Gold;
                        if (
                            (!bag.Owns(plan.Item) && !bag.TryBuy(town, shop.id, plan.Item))
                            || bag.Gold != funds - plan.Price
                            || bag.Equipment.Get(plan.Gear.Slot) == plan.Item
                            || !bag.TryEquip(plan.Gear.Slot, plan.Item)
                        )
                            throw new Exception(
                                $"Unavailable recommendation {market.town} {plan.Item} at {funds} G"
                            );
                        plan = bag.PrepareHunt(town);
                    }
                    if (plan.Step == TownInventory.HuntStep.Training)
                    {
                        waiting++;
                        continue;
                    }
                    if (plan.Step != TownInventory.HuntStep.Ready)
                        throw new Exception($"Incomplete plan {market.town} {plan.Step}");
                    var profile = bag.Stats;
                    var kit = bag.Equipment;
                    var rng = new System.Random(89342 + element + level * 22);
                    int n = 0;
                    for (int i = 0; i < 500; i++)
                    {
                        var duel = new Duel(
                            profile,
                            kit,
                            target,
                            rng.Next(1, FieldLayout.SeedCount + 1),
                            terrain: town.TerrainFor(profile)
                        );
                        while (!duel.Finished && duel.Turn <= 40)
                            duel.Resolve(duel.CanStrongBlow ? Move.StrongBlow : Move.Slash);
                        if (duel.Rival == 0)
                            n++;
                    }
                    if (n < worst)
                    {
                        worst = n;
                        low =
                            $"{market.town} Lv.{level} {element} {kit.Weapon.Name} {kit.Armor?.Name} learned={skill}";
                    }
                    ready++;
                    wins += n;
                }
        }
        Debug.Log(
            $"Preparation balance: {ready} sent, {waiting} train, {wins}/{ready * 500} wins, lowest {worst}/500 {low}"
        );
        if (ready == 0 || waiting == 0 || worst < 450 || wins < ready * 490)
            throw new Exception("Hunt advice sent vulnerable recruits to the quest");
    }

    static IEnumerable CheckHuntPreparation(bool film = false)
    {
        if (!film)
            WithFullRules(CheckPreparationBalance);
        // Reconstruct the troublesome paths with real equipment slots, real
        // receipts and the old guide flags. Only the starting snapshots are staged.
        string Recruit(
            int gold = 25000,
            int xp = 900,
            int armor = 5,
            int pending = 24576,
            bool accepted = false,
            bool ownsSword = false,
            int missing = 0,
            int guide = 5
        )
        {
            return "{\"gold\":"
                + gold
                + ",\"experience\":"
                + xp
                + ",\"weapon\":0,\"armor\":"
                + armor
                + ",\"accessory\":11,"
                + "\"holdings\":[{\"item\":0,\"price\":50},{\"item\":11,\"price\":20},{\"item\":"
                + armor
                + ",\"price\":"
                + (armor == 90 ? 7500 : 30)
                + "}"
                + (ownsSword ? ",{\"item\":18,\"price\":1200}" : "")
                + "],"
                + "\"reachedHuntBudget\":true,\"missingHp\":"
                + missing
                + ",\"pendingLessons\":"
                + pending
                + ",\"guideVersion\":"
                + guide
                + ","
                + "\"acceptedHunts\":"
                + (accepted ? "[\"blackhorn\"]" : "[]")
                + ","
                + "\"playerName\":\"リナ\",\"currentTown\":\"Haarlen\",\"personalElement\":4,\"iconId\":2,\"allegiance\":1}";
        }
        var root = doc.rootVisualElement;
        TownInventory Bag() => screen.ReplayInventory;
        string Caption() => root.Q<Label>("lessonTitle")?.text ?? "";
        string Message() => root.Q<Label>("lessonText")?.text ?? "";
        IEnumerable Visit(params string[] actions)
        {
            foreach (var name in actions)
            {
                Press(name);
                int hold = film
                    ? name switch
                    {
                        "back" => 22,
                        "prepareHunt" => 54,
                        "acceptHunt" => 61,
                        _ => 46,
                    }
                    : 5;
                for (int i = 0; i < hold; i++)
                    yield return null;
            }
        }
        IEnumerable Lesson(string shot, string button, string title)
        {
            if (!Caption().Contains(title))
                throw new Exception(
                    $"Hunt guidance {shot}: expected {title}, got {Caption()} {Message()}"
                );
            foreach (
                var f in WorldViews(
                    film,
                    "hunt-" + shot,
                    57,
                    name => CheckLessonBounds(name, button),
                    "lessonTitle",
                    "lessonText",
                    "advisorIcon",
                    "lessonSkip",
                    "lessonTip",
                    button
                )
            )
                yield return f;
        }

        foreach (var f in ReloadFromSnapshot(Recruit()))
            yield return f;
        if (film)
            recorder = new ReplayCapture("Logs/preparation-replay");
        foreach (var f in Lesson("armor-first", "shop", "防具を新調"))
            yield return f;
        foreach (var f in Visit("shop", "buy", "toInventory", "equip"))
            yield return f;
        if (
            Bag().Gold != 17500
            || Bag().Equipment.Armor?.Id != ItemId.IronBreastplate
            || Bag().Equipment.Weapon.Id != ItemId.ShortSword
        )
            throw new Exception("Expected the starter sword with the new armor");
        foreach (var f in Lesson("next-weapon", "back", "次は武器"))
            yield return f;
        foreach (var f in Visit("back"))
            yield return f;
        foreach (var f in Lesson("better-weapon", "buy", "白銀の長剣"))
            yield return f;
        foreach (var f in Visit("back"))
            yield return f;
        foreach (var f in Lesson("weapon-advice", "shop", "武器を新調"))
            yield return f;
        if (!Message().Contains("1,200 G"))
            throw new Exception("Selected a poor weapon for the purse");
        foreach (var f in Visit("tavern"))
            yield return f;
        if (
            root.Q<Button>("prepareHunt").text != "武器を見る"
            || !root.Q<Label>("huntHint").text.Contains("白銀の長剣")
        )
            throw new Exception(
                "The tavern did not direct an under-equipped player to the weapon shop"
            );
        foreach (
            var f in WorldViews(
                film,
                "hunt-warning",
                57,
                "questStats",
                "huntHint",
                "huntLevel",
                "prepareHunt",
                "acceptHunt",
                "back"
            )
        )
            yield return f;
        foreach (var f in Visit("prepareHunt", "buy"))
            yield return f;
        if (
            Bag().Gold != 16300
            || !Bag().Owns(ItemId.SilverLongsword)
            || Bag().Equipment.Weapon.Id != ItemId.ShortSword
        )
            throw new Exception("Purchase should not auto-equip");
        if (film)
        {
            foreach (var f in Visit("toInventory", "equip", "back", "back", "back"))
                yield return f;
        }
        else
        {
            foreach (var f in ReloadFromSnapshot(TownInventory.TestSnapshot))
                yield return f;
            foreach (var f in Lesson("equip-weapon", "equipment", "身につけて"))
                yield return f;
            foreach (var f in Visit("equipment", "equip", "back"))
                yield return f;
        }
        if (Bag().Equipment.Weapon.Id != ItemId.SilverLongsword || Bag().Gold != 16300)
            throw new Exception("Did not use the already purchased weapon");
        foreach (var f in Lesson("prepared", "tavern", "酒場で討伐"))
            yield return f;

        foreach (var f in Visit("tavern", "acceptHunt"))
            yield return f;
        if (
            root.Q<Button>("startHunt").text != "討伐に出る"
            || Bag().HuntStatus("blackhorn") != HuntState.Accepted
        )
            throw new Exception("Well-equipped recruit did not reach the quest");
        screen.ReplaySeed = 54321;
        Press("startHunt");
        foreach (var f in WorldViews(film, "hunt-recruit-fight", 54, "rivalName", "slash", "flee"))
            yield return f;
        // Exercise the harder route. This character never learned Strong Blow.
        if (Bag().Stats.Training.KnowsStrongBlow || screen.CurrentFoe.Kind != Species.Blackhorn)
            throw new Exception("Unexpected skill or enemy in the early hunt");
        for (int i = 0; i < 30 && !Rival.StartsWith("0 /") && !HP.StartsWith("0 /"); i++)
        {
            Press("slash");
            yield return null;
            while (arena.Active)
                yield return null;
            for (int frame = 0; frame < (film ? 9 : 1); frame++)
                yield return null;
        }
        foreach (var f in WorldViews(film, "hunt-recruit-win", 79, "next", "info"))
            yield return f;
        if (
            !Rival.StartsWith("0 /")
            || Bag().Gold != 19300
            || Bag().Stats.Experience != 945
            || Bag().Training(Job.Apprentice).Earned != 1
            || Bag().HuntStatus("blackhorn") != HuntState.Cleared
        )
            throw new Exception(
                $"Recommended recruit loadout did not defeat the boss {Rival}, {HP}, {Bag().Gold}"
            );
        foreach (var f in Visit("next"))
            yield return f;
        foreach (
            var f in WorldViews(film, "hunt-recruit-return", 46, "townMessage", "depart", "tavern")
        )
            yield return f;
        if (
            !Bag().Unlocked(TownLayout.Load(screen.CurrentTown).HuntField)
            || !root.Q<Label>("townMessage").text.Contains("解放")
        )
            throw new Exception("Prepared recruit did not unlock the mine");
        if (film)
        {
            recorder.Dispose();
            recorder = null;
            yield break;
        }

        foreach (var f in ReloadFromSnapshot(Recruit(17500, armor: 90, pending: 16384, guide: 4)))
            yield return f;
        foreach (var f in Lesson("legacy-weapon", "shop", "武器を新調"))
            yield return f;
        foreach (
            var f in ReloadFromSnapshot(
                Recruit(
                    100,
                    armor: 90,
                    pending: 131072,
                    accepted: true,
                    ownsSword: true,
                    missing: 143,
                    guide: 4
                )
            )
        )
            yield return f;
        foreach (var f in Lesson("after-loss", "innMenu", "ひと休み"))
            yield return f;
        foreach (var f in Visit("innMenu"))
            yield return f;
        var funds = Bag().Gold;
        foreach (var f in Lesson("owned-weapon", "equipment", "武器を装備"))
            yield return f;
        foreach (var f in Visit("equipment", "equip", "back"))
            yield return f;
        if (
            Bag().HuntStatus("blackhorn") != HuntState.Accepted
            || Bag().Equipment.Weapon.Id != ItemId.SilverLongsword
            || Bag().Gold != funds
            || Bag().CurrentHp != Bag().Stats.MaxHp
        )
            throw new Exception("Equipment advice lost a contract, funds or recovery");
        foreach (var f in Lesson("try-again", "tavern", "再挑戦"))
            yield return f;
        foreach (var f in Visit("tavern"))
            yield return f;
        if (
            root.Q<Button>("startHunt").text != "討伐に出る"
            || root.Q<Button>("acceptHunt") != null
        )
            throw new Exception("The completed preparation was not reflected in the tavern");
        foreach (var f in ReloadFromSnapshot(Recruit(0, 0, 90)))
            yield return f;
        foreach (var f in Lesson("train-more", "depart", "まだ強敵"))
            yield return f;
        foreach (var f in ReloadFromSnapshot(Recruit(0, 0, 90, 0, true, guide: 4)))
            yield return f;
        if (Caption() != "" || Bag().HasTutorial)
            throw new Exception("Skip All was undone by preparation");
        foreach (var f in Visit("tavern"))
            yield return f;
        if (
            root.Q<Button>("prepareHunt").text != "草原で鍛える"
            || root.Q<Button>("startHunt").text != "強敵に挑む"
        )
            throw new Exception("Risk information missing outside of tutorial");
        foreach (var f in Visit("prepareHunt"))
            yield return f;
        if (root.Q<Button>("grassland") == null)
            throw new Exception("Training path has no destination");
        Debug.Log(
            "Hunt preparation passed: armor then weapon, real purchase, new and old saves, equipment, inn, retry, training and Skip All"
        );
    }
}
