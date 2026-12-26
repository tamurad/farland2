using System;
using System.Collections;
using System.IO;
using System.Linq;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    [Serializable]
    sealed class SanctuaryBook
    {
        public string before,
            book,
            paid,
            after,
            claimed;
    }

    static IEnumerable TempleTap(params string[] controls)
    {
        foreach (string control in controls)
        {
            Press(control);
            for (int i = 0; i < 8; i++)
                yield return null;
        }
    }

    static IEnumerable CheckSanctuary(AudioSource music)
    {
        var map = TownLayout.Load("Galdobel");
        var field = map.FindField("sanctuary");
        var hunt = map.quests.Find(field.requiredQuest);
        if (
            !field
            || field.ValidationError() != null
            || field.jobPoints != 3
            || field.monsters.Length != 10
            || field.scenery == map.HuntField.scenery
            || !field.music
            || hunt?.target != Species.BellLion
            || hunt.prerequisite != map.HuntField.requiredQuest
            || hunt.gold != 10000
        )
            throw new Exception("Missing sanctuary or gate contract");
        foreach (string id in TownAssets.Ids())
            if (TownLayout.Load(id).FindField("sanctuary") != field)
                throw new Exception("Missing sanctuary in " + id);

        int[] gold = { 3100, 2600, 3400, 3500, 3500, 2900, 3800, 3600, 4000, 4300 };
        int[] exp = { 45, 47, 50, 52, 53, 54, 56, 58, 59, 60 };
        for (int i = 0; i < MineSeeds.Length; i++)
        {
            var foe = field.Encounter(MineSeeds[i]);
            if (
                (int)foe.Kind != i + 24
                || foe.Gold != gold[i]
                || foe.Experience != exp[i]
                || foe.JobPoints != 3
                || foe.HuntOnly
                || foe.Special
            )
                throw new Exception("Wrong sanctuary slot or reward " + i);
        }
        if (
            field.Encounter(95) is not { Kind: Species.Mimic, JobPoints: 3, Gold: 25000 }
            || field.Encounter(99) is not { Kind: Species.StarStag, JobPoints: 3, Gold: 17350 }
        )
            throw new Exception("Shared sanctuary ticket or reward changed");
        WithFullRules(() =>
        {
            CheckFieldLevels(field, hunt);
            ExportField(field);
        });

        var root = doc.rootVisualElement;
        var bag = screen.ReplayInventory;
        if (bag.TryAcceptHunt(hunt.id) || bag.Unlocked(field))
            throw new Exception("Sanctuary opened before the mine");
        foreach (var f in TempleTap("depart", "sanctuary"))
            yield return f;
        if (root.Q("acceptHunt") != null || root.Q("startHunt") != null)
            throw new Exception("Skipped the blackhorn hunt");
        foreach (
            var f in WorldViews(false, "sanctuary-locked", 0, "requiredHunt", "huntHint", "back")
        )
            yield return f;
        foreach (var f in TempleTap("requiredHunt", "back"))
            yield return f;

        // The first quest has already been completed in this save.
        JsonUtility.FromJsonOverwrite(
            "{\"clearedHunts\":[\"blackhorn\"],\"experience\":4900,\"gold\":82000,\"pendingLessons\":4096}",
            bag
        );
        foreach (var f in VisitTown(map.name))
            yield return f;
        foreach (var item in new[] { field.exampleWeapon, field.exampleArmor })
            if (!bag.TryBuy(map, "storefront", item) || !bag.TryEquip(Gear.Find(item).Slot, item))
                throw new Exception("Missing example equipment " + item);
        if (!screen.TryEnterTown(map.name))
            throw new Exception("Could not return to sanctuary town");
        yield return null;
        foreach (var f in TempleTap("tavern"))
            yield return f;
        foreach (
            var f in WorldViews(
                false,
                "sanctuary-board",
                0,
                "hunt-blackhorn",
                "hunt-bell_lion",
                "back"
            )
        )
            yield return f;
        foreach (var f in TempleTap("hunt-bell_lion", "acceptHunt"))
            yield return f;
        if (bag.HuntStatus(hunt.id) != HuntState.Accepted || bag.Unlocked(field))
            throw new Exception("Accepting the contract bypassed the lion");
        foreach (
            var f in WorldViews(
                false,
                "sanctuary-hunt",
                0,
                "startHunt",
                "huntAccess",
                "huntHint",
                "back"
            )
        )
            yield return f;

        long balance = bag.Gold;
        int xp = screen.Player.Experience,
            points = screen.Player.Training.Earned;
        IEnumerable Fight(Opponent foe)
        {
            if (screen.CurrentFoe.Kind != foe.Kind || music.clip != field.music)
                throw new Exception("Wrong sanctuary duel " + foe.Name);
            string key = "sanctuary-" + foe.Kind;
            CheckHUD(foe);
            Capture(key);
            if (foe.HuntOnly || foe.Kind == Species.SolarDragon)
                foreach (
                    var step in WorldViews(
                        false,
                        key,
                        0,
                        shot => CheckHUD(foe),
                        "slash",
                        "rivalName",
                        "flee"
                    )
                )
                    yield return step;
            int turns = 0;
            while (!Rival.StartsWith("0 /") && !HP.StartsWith("0 /") && turns++ < 20)
            {
                Press("slash");
                yield return null;
                Press("next");
                yield return null;
            }
            balance += foe.Gold;
            xp += screen.ReplayStart.BattleExperience(foe.Experience);
            points += foe.JobPoints;
            if (
                !Rival.StartsWith("0 /")
                || bag.Gold != balance
                || screen.Player.Experience != xp
                || screen.Player.Training.Earned != points
            )
                throw new Exception(
                    $"Sanctuary settlement {foe.Name} {bag.Gold}/{balance} {screen.Player.Experience}/{xp} {screen.Player.Training.Earned}/{points}"
                );
            if (foe.HuntOnly || foe.Kind == Species.SolarDragon)
            {
                for (int i = 0; i < 6; i++)
                    yield return null;
                Capture(key + "-win");
            }
        }
        screen.ReplaySeed = 1643;
        foreach (var f in TempleTap("startHunt"))
            yield return f;
        foreach (var f in Fight(hunt.Encounter()))
            yield return f;
        foreach (var f in TempleTap("next"))
            yield return f;
        foreach (
            var f in WorldViews(
                false,
                "sanctuary-unlock",
                0,
                shot => CheckLessonBounds(shot, "depart"),
                "dismissLesson",
                "lessonText",
                "depart"
            )
        )
            yield return f;
        if (
            root.Q<Label>("lessonTitle")?.text != "暁鐘の神殿を解放！"
            || !root.Q<Label>("lessonText").text.Contains(field.Rewards)
        )
            throw new Exception("Missing sanctuary reward guidance");
        foreach (var f in TempleTap("dismissLesson"))
            yield return f;
        if (!bag.Unlocked(field) || bag.TryAcceptHunt(hunt.id))
            throw new Exception("Lost sanctuary completion");
        foreach (var f in TempleTap("depart"))
            yield return f;
        foreach (
            var f in WorldViews(
                false,
                "sanctuary-depart",
                0,
                shot =>
                {
                    var card = root.Q<Button>("sanctuary");
                    if (
                        card.Q("routeLock") != null
                        || card.panel.Pick(card.worldBound.center) != card
                        || card.worldBound.Overlaps(root.Q("mine").worldBound)
                        || card.Q("routeLegend").worldBound.Overlaps(card.Q("routeGear").worldBound)
                        || !card.Q<Label>("routeDetail")
                            .text.Contains("45〜60 EXP 2,600〜4,300 G ジョブPT +3")
                        || card.Q("routeName").worldBound.xMax + 10
                            > card.Q("routeDetail").worldBound.xMin
                        || card.Query<Label>().ToList().Any(l => l.isElided)
                    )
                        throw new Exception("Sanctuary layout " + shot);
                },
                "grassland",
                "mine",
                "sanctuary",
                "back"
            )
        )
            yield return f;

        for (int i = 0; i < MineSeeds.Length; i++)
        {
            screen.ReplaySeed = MineSeeds[i];
            foreach (var f in TempleTap(i == 0 ? "sanctuary" : "continue"))
                yield return f;
            foreach (var f in Fight(field.Encounter(MineSeeds[i])))
                yield return f;
        }
        foreach (var f in TempleTap("next"))
            yield return f;
        if (bag.CurrentTown != map.name || !bag.Unlocked(field) || screen.CurrentHp < 1)
            throw new Exception("Sanctuary return");
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-withEncounterFixtures") >= 0)
            foreach (var f in SanctuaryReward())
                yield return f;
        Debug.Log(
            "Sanctuary passed: both gates, eight towns, ten duels, 34,700 G, 534 base EXP, 30 job points"
        );
    }

    static IEnumerable SanctuaryReward()
    {
        var f = JsonUtility.FromJson<SanctuaryBook>(File.ReadAllText("Logs/sanctuary.json"));
        var before = JsonUtility.FromJson<CloudState>(f.before);
        foreach (
            var step in ReloadFromSnapshot(JsonUtility.ToJson(TownInventory.FromCloud(before)))
        )
            yield return step;
        var root = doc.rootVisualElement;
        bool paid = false;
        string Reply(string path, string body)
        {
            if (path == "rest/v1/rpc/load")
                return paid ? f.after : f.before;
            if (path == "rest/v1/rpc/bestiary")
                return paid ? f.claimed : f.book;
            if (
                path == "rest/v1/rpc/claim_bestiary"
                && !paid
                && body.Contains("\"field\":\"sanctuary\"")
            )
            {
                paid = true;
                return f.paid;
            }
            throw new Exception(path + " " + body);
        }
        var session = CloudSession.BeginReplay(before, Reply);
        try
        {
            screen.AttachReplay(session);
            for (int i = 0; i < 6; i++)
                yield return null;
            foreach (var step in TempleTap("journal", "openBestiary"))
                yield return step;
            if (
                root.Q<Label>("bookPrizeName")?.text != "霊気の丹 ×2"
                || !root.Q<Button>("monster33").enabledSelf
            )
                throw new Exception("Missing sanctuary book");
            foreach (
                var step in WorldViews(
                    false,
                    "sanctuary-book",
                    0,
                    "claimBestiary",
                    "bookTabs",
                    "monster24"
                )
            )
                yield return step;
            // The compact layout scrolls to the last row.
            root.Q<ScrollView>("journalScroll").ScrollTo(root.Q("monster33"));
            for (int i = 0; i < 5; i++)
                yield return null;
            foreach (var step in TempleTap("monster33"))
                yield return step;
            Capture("sanctuary-dragon");
            foreach (var step in TempleTap("journalBack", "claimBestiary"))
                yield return step;
            if (!paid || screen.ReplayInventory.Pills != 2 || screen.ReplayInventory.BestiaryReady)
                throw new Exception("Incorrect sanctuary award");
            Capture("sanctuary-award");
        }
        finally
        {
            session.EndReplay();
        }
    }
}
