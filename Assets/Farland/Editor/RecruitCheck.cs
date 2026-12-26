using System;
using System.Collections;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    static void CheckLessonBounds(string shot, string button)
    {
        var root = doc.rootVisualElement;
        var tip = root.Q("lessonTip");
        var aim = root.Q(button);
        var frame = root.Q("lessonFrame");
        if (
            tip?.resolvedStyle.visibility != Visibility.Visible
            || aim == null
            || frame == null
            || !frame.worldBound.Contains(aim.worldBound.center)
            || tip.worldBound.Overlaps(aim.worldBound)
        )
            throw new Exception(
                $"Wrong guide target {shot} / {button}, {tip?.worldBound} {frame?.worldBound} {aim?.worldBound}"
            );
        foreach (var label in tip.Query<Label>().ToList())
        {
            var text = label.worldBound;
            var panel = tip.worldBound;
            if (
                label.isElided
                || text.xMin < panel.xMin
                || text.xMax > panel.xMax
                || text.yMin < panel.yMin
                || text.yMax > panel.yMax
            )
                throw new Exception($"Truncated {label.name} in {shot}: {label.text} ({text} outside {panel}, elided={label.isElided})");
        }
        if (tip.ClassListContains("besideBook"))
        {
            var portrait = root.Q("jobPortrait") ?? root.Q("statusPortrait");
            if (portrait == null || tip.worldBound.Overlaps(portrait.worldBound))
                throw new Exception($"Obscured the profile portrait in {shot}");
        }
        var picked = aim.panel.Pick(aim.worldBound.center);
        if (picked != aim && !aim.Contains(picked))
            throw new Exception($"{shot} blocks {button} with {picked?.name}");
        var keepClear = aim.parent.name switch
        {
            "townMenu" => root.Q("townStats"),
            "gearActions" => root.Q("slots"),
            "statusActions" => root.Q("jobProgress"),
            _ when aim.name == "grassland" => aim.parent.Q<Label>("panelTitle"),
            "commands" or "endActions" => root.Q("vitals"),
            _ => null,
        };
        if (keepClear != null && tip.worldBound.Overlaps(keepClear.worldBound))
            throw new Exception($"{shot} obscures {keepClear.name}");
    }

    static IEnumerable CheckTutorial(bool film)
    {
        // Only the random seeds are fixed. Walk the actual registration, combat,
        // inn, shop and training screens, including their normal charges and saves.
        TownInventory.TestSnapshot = "";
        var root = doc.rootVisualElement;
        TownInventory Bag() => screen.ReplayInventory;
        string Title() => root.Q<Label>("lessonTitle")?.text ?? "";
        IEnumerable Wait(int frames)
        {
            for (int i = 0; i < (film ? frames : 5); i++)
                yield return null;
        }
        IEnumerable Act(string id, int frames = 24)
        {
            Press(id);
            foreach (var f in Wait(frames))
                yield return f;
        }
        IEnumerable View(string key, string button, string title, int hold = 85)
        {
            foreach (
                var f in WorldViews(
                    film,
                    "tutorial-" + key,
                    hold,
                    shot => CheckLessonBounds(shot, button),
                    "lessonTitle",
                    "lessonText",
                    "advisorIcon",
                    "lessonSkip",
                    "lessonTip",
                    button
                )
            )
                yield return f;
            if (!Title().Contains(title))
                throw new Exception($"Expected {title} for {key}, received {Title()}");
        }

        if (film)
            recorder = new ReplayCapture("Logs/tutorial-replay");
        foreach (var f in Act("newGame", 12))
            yield return f;
        root.Q<TextField>("playerName").value = "フィオナ";
        foreach (var f in Act("face2", 39))
            yield return f;
        foreach (var f in Act("nextProfile"))
            yield return f;
        foreach (var f in Act("joinFire", 17))
            yield return f;
        foreach (var f in Act("affinityLight", 38))
            yield return f;
        Press("startGame");
        foreach (
            var f in WorldViews(
                film,
                "tutorial-letter",
                105,
                "commissionName",
                "kingIcon",
                "kingTitle",
                "commissionBody",
                "allowanceAmount",
                "acceptLetter",
                "skipGuide"
            )
        )
            yield return f;
        var start = TownInventory.TestSnapshot;
        if (
            Bag().Stats.Profession != Job.Apprentice
            || Bag().Gold != 50
            || Bag().Allegiance != Country.Fire
            || Bag().Stats.Training.Available != 0
            || !Bag().HasTutorial
            || !root.Q("kingIcon").ClassListContains("kingFire")
            || root.Q("advisorIcon") != null
            || !root.Q<Label>("commissionCountry").text.Contains(Country.Fire.Name())
            || !root.Q<Label>("allowanceAmount").text.Contains("50")
            || string.IsNullOrEmpty(start)
        )
            throw new Exception("Incorrect recruit allowance or profession");
        Press("acceptLetter");
        foreach (var f in View("allowance", "shop", "支度金", 83))
            yield return f;
        var text = root.Q<Label>("lessonText").text;
        if (
            root.Q("kingIcon") != null
            || root.Q("advisorIcon") == null
            || !text.Contains("革鎧（30 G）")
            || !text.Contains("木の指輪（20 G）")
            || Bag().Equipment.Armor != null
            || Bag().Equipment.Accessory != null
        )
            throw new Exception("Wrong starting loadout or allowance recommendation");
        var plaza = TownInventory.TestSnapshot;
        Press("shop");
        foreach (var f in View("leather", "buy", "革鎧", 64))
            yield return f;
        Press("buy");
        foreach (var f in View("leather-bought", "toInventory", "持ち物に追加", 42))
            yield return f;
        if (
            Bag().Gold != 20
            || !Bag().Owns(ItemId.Leather)
            || Bag().Equipment.Armor != null
            || Bag().Treasury(Country.Wind) != 30
        )
            throw new Exception("Initial armor was equipped automatically or charged incorrectly");
        var receipt = TownInventory.TestSnapshot;
        Press("toInventory");
        foreach (var f in View("leather-equip", "equip", "革鎧", 44))
            yield return f;
        Press("equip");
        foreach (var f in View("accessory", "back", "アクセサリ", 54))
            yield return f;
        if (
            Bag().Gold != 20
            || Bag().Equipment.Armor?.Id != ItemId.Leather
            || Bag().Equipment.Accessory != null
        )
            throw new Exception("Wrong starter armor");
        var wearing = TownInventory.TestSnapshot;
        Press("back");
        foreach (var f in View("ring", "buy", "木の指輪", 46))
            yield return f;
        Press("buy");
        foreach (var f in View("ring-bought", "toInventory", "持ち物に追加", 41))
            yield return f;
        Press("toInventory");
        foreach (var f in View("ring-equip", "equip", "木の指輪", 46))
            yield return f;
        foreach (var f in Act("equip", 38))
            yield return f;
        if (
            Bag().Gold != 0
            || Bag().Equipment.Accessory?.Id != ItemId.WoodRing
            || Bag().Treasury(Country.Wind) != 50
            || Bag().Equipment.Armor?.Id != ItemId.Leather
        )
            throw new Exception("Initial gear did not spend the 50 G allowance exactly once");
        Press("back");
        foreach (var f in View("plaza", "depart", "初めて"))
            yield return f;
        if (!root.Q<Label>("lessonText").text.Contains("一緒に腕を磨きましょうね"))
            throw new Exception("Missing field lesson after dressing");
        Press("lessonSkip");
        foreach (
            var f in WorldViews(film, "tutorial-skip", 56, "skipLesson", "skipGuide", "keepGuide")
        )
            yield return f;
        foreach (var f in Act("keepGuide", 21))
            yield return f;
        Press("depart");
        foreach (var f in View("route", "grassland", "出会い"))
            yield return f;
        if (
            root.Q("lessonMimic")?.worldBound.width is not >= 45
            || root.Q("lessonStag")?.worldBound.width is not >= 45
            || root.Query<Label>("encounterPrize").ToList().Count != 2
        )
            throw new Exception("Missing special encounter preview");

        // A dangerous opening encounter offers escape without consuming a training win.
        screen.ReplaySeed = 2000000002;
        Press("grassland");
        foreach (var f in View("drake", "flee", "若葉竜", 104))
            yield return f;
        if (
            !root.Q("advisorIcon").ClassListContains("moodConcern")
            || !root.Q<Label>("lessonText").text.Contains("50%")
        )
            throw new Exception("Missing danger or escape chance");
        foreach (var f in Act("flee", 40))
            yield return f;
        if (Bag().CurrentHp != 90 || Bag().Gold != 0 || Bag().Stats.Training.Earned != 0)
            throw new Exception("Escape advice changed the battle outcome");
        foreach (var f in Act("next", 17))
            yield return f;
        foreach (var f in Act("depart", 15))
            yield return f;

        string beforePurchase = null;
        bool fresh = true,
            rested = false,
            purchased = false;
        for (int win = 1; win <= 10; win++)
        {
            if (film)
                recorder.Paused = win is >= 2 and <= 4 or 7 or 8;
            screen.ReplaySeed = win switch
            {
                2 => 1610614882,
                3 => 1610615068,
                4 => 1610618341,
                5 => 1610619112,
                6 or 7 => 966368832,
                8 => 966368833,
                9 => 1005400,
                _ => 2,
            };
            // Two golden individuals bring the purse to 403 G before the stag.
            // Its field-relative payout then crosses the real shop threshold.
            screen.ReplayGolden = win is 6 or 8;
            Press(fresh ? "grassland" : "continue");
            fresh = false;
            yield return null;
            if (win == 9)
            {
                while (arena.Introducing)
                    yield return null;
                foreach (var f in View("stag", "slash", "星冠の霊鹿", 108))
                    yield return f;
                string reward = root.Q<Label>("lessonText").text;
                if (
                    !reward.Contains("2%")
                    || !reward.Contains("1,000 EXP")
                    || !reward.Contains("140 G")
                )
                    throw new Exception("Wrong star stag encounter rewards");
                foreach (var f in Act("dismissLesson", 10))
                    yield return f;
            }
            if (win == 1)
            {
                foreach (var f in View("attack", "slash", "一太刀"))
                    yield return f;
                CheckActor(2);
                if (root.Q<Button>("strongBlow").enabledSelf)
                    throw new Exception("New recruits must learn the skill");
            }
            for (int i = 0; i < 8 && !Rival.StartsWith("0 /"); i++)
            {
                Press("slash");
                yield return null;
                if (film && !recorder.Paused)
                {
                    while (arena.Active)
                        yield return null;
                    foreach (var f in Wait(9))
                        yield return f;
                }
                else
                {
                    Press("next");
                    yield return null;
                }
            }
            if (
                screen.Player.Training.Available != win
                || screen.Player.Training.KnowsStrongBlow
                || (win < 10 && Title().Contains("習得できます"))
            )
                throw new Exception(
                    $"Tutorial progression or threshold failed at {win} / {Title()}"
                );
            if (win == 1)
            {
                foreach (var f in View("training", "continue", "あと9勝"))
                    yield return f;
                if (!root.Q<Label>("lessonText").text.Contains("10 PT"))
                    throw new Exception("Training guide uses a different price");
            }
            if (win == 6)
            {
                foreach (var f in View("level", "next", "レベルアップ", 100))
                    yield return f;
                if (!root.Q("advisorIcon").ClassListContains("moodCelebration"))
                    throw new Exception("Missing celebration");
                Press("dismissLesson");
                yield return null;
            }
            if (film && win == 8)
                recorder.Paused = false;
            if (!rested && Bag().CurrentHp <= Bag().Stats.MaxHp / 2)
            {
                foreach (var f in View("rest", "next", "休憩", 60))
                    yield return f;
                Press("next");
                foreach (var f in View("inn", "innMenu", "備え", 61))
                    yield return f;
                foreach (var f in Act("innMenu", 42))
                    yield return f;
                rested = true;
                fresh = true;
                foreach (var f in Act("depart", 14))
                    yield return f;
            }
            if (win == 9)
            {
                foreach (var f in View("gold", "next", "所持金"))
                    yield return f;
                Press("next");
                foreach (var f in View("shopping", "shop", "装備を整え"))
                    yield return f;
                beforePurchase = TownInventory.TestSnapshot;
                if (
                    Bag().Stats.Experience != 1186
                    || Bag().Gold != 543
                    || Bag().Owns(ItemId.PetalSword)
                )
                    throw new Exception(
                        $"Unexpected reward or inn cost {Bag().Gold} G {Bag().Stats.Experience} EXP"
                    );
                Press("shop");
                foreach (
                    var f in WorldViews(
                        film,
                        "tutorial-weapons",
                        165,
                        shot =>
                        {
                            foreach (WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))
                            {
                                var row = root.Q("profile" + kind);
                                var p = WeaponProfile.For(kind);
                                if (
                                    row.Q<Label>("styleHit").text != $"{p.HitRate}%"
                                    || row.Q<Label>("styleCritical").text != $"{p.CriticalRate}%"
                                    || row.Q<Label>("styleDamage").text
                                        != $"×{p.CriticalDamage / 100f:0.0}"
                                    || row.Q<Label>("styleSkill").text != $"{p.SkillMultiplier}%"
                                )
                                    throw new Exception(
                                        "Weapon comparison drifted " + kind + " " + shot
                                    );
                            }
                        },
                        "styleTitle",
                        "styleAdvice",
                        "profileSword",
                        "profileKnife",
                        "profileHammer",
                        "profileSpear",
                        "profileStaff",
                        "styleNote",
                        "skipStyles",
                        "closeStyles"
                    )
                )
                    yield return f;
                Press("closeStyles");
                foreach (var f in View("shop", "buy", "白花の剣", 94))
                    yield return f;
                Press("buy");
                foreach (var f in View("purchase", "toInventory", "持ち物に追加", 65))
                    yield return f;
                if (
                    !Bag().Owns(ItemId.PetalSword)
                    || Bag().Gold != 23
                    || Bag().Equipment.Weapon.Id != ItemId.ShortSword
                    || Bag().Treasury(Country.Wind) != 575
                )
                    throw new Exception("Tutorial purchase bypassed equipment flow");
                Press("toInventory");
                foreach (var f in View("equip", "equip", "切り替え", 65))
                    yield return f;
                foreach (var f in Act("equip", 32))
                    yield return f;
                if (Bag().Equipment.Weapon.Id != ItemId.PetalSword)
                    throw new Exception("Could not equip the sword");
                purchased = true;
                foreach (var f in Act("back", 15))
                    yield return f;
                foreach (var f in Act("back", 22))
                    yield return f;
                foreach (var f in View("travel", "travel", "品ぞろえ", 94))
                    yield return f;
                if (
                    !root.Q<Label>("lessonText").text.Contains("属性")
                    || !root.Q<Label>("lessonText").text.Contains("武器種")
                )
                    throw new Exception("No regional weapon lesson");
                string beforeTravel = TownInventory.TestSnapshot;
                Press("travel");
                foreach (var f in View("map", "visitGaldobel", "隣の街", 92))
                    yield return f;
                if (!root.Q<Label>("lessonText").text.Contains("剣とナイフ"))
                    throw new Exception("Missing home specialties");
                Press("visitGaldobel");
                foreach (var f in View("move", "moveTown", "ガルドベル", 87))
                    yield return f;
                if (!root.Q<Label>("lessonText").text.Contains("槌と剣"))
                    throw new Exception("Missing neighboring specialties");
                Press("moveTown");
                foreach (var f in View("arrive", "shop", "ガルドベル", 77))
                    yield return f;
                if (!film)
                {
                    string arrived = TownInventory.TestSnapshot;
                    foreach (var f in ReloadFromSnapshot(beforeTravel))
                        yield return f;
                    foreach (var f in Act("travel"))
                        yield return f;
                    foreach (var f in Act("visitMiolca"))
                        yield return f;
                    if (!Title().Contains("ミオルカ"))
                        throw new Exception("Another neighbor cannot be selected");
                    foreach (var f in Act("moveTown"))
                        yield return f;
                    foreach (var f in Act("shop"))
                        yield return f;
                    foreach (var f in Act("localGear"))
                        yield return f;
                    if (!root.Q<Label>("lessonText").text.Contains("ミオルカ限定"))
                        throw new Exception("Regional items not from selected town");
                    foreach (var f in ReloadFromSnapshot(arrived))
                        yield return f;
                    if (!Title().Contains("ガルドベル"))
                        throw new Exception("Lost guidance after travel");
                }
                Press("shop");
                foreach (var f in View("local", "localGear", "限定", 83))
                    yield return f;
                Press("localGear");
                foreach (var f in View("specialty", "back", "見つけました", 96))
                    yield return f;
                if (
                    !root.Q<Label>("lessonText").text.Contains("鍛冶屋の大槌")
                    || root.Q<Button>("item0") != null
                    || Bag().Gold != 23
                    || Bag().Owns(ItemId.SmithHammer)
                    || Bag().CurrentTown != "Galdobel"
                )
                    throw new Exception("Wrong shop details or automatic purchase");
                foreach (var f in Act("dismissLesson", 40))
                    yield return f;
                if (!film)
                {
                    foreach (var f in Act("compareWeapons"))
                        yield return f;
                    if (root.Q("skipStyles") != null || root.Q("profileStaff") == null)
                        throw new Exception("Could not reopen weapon guide");
                    foreach (var f in Act("closeStyles"))
                        yield return f;
                }
                foreach (var f in Act("back", 29))
                    yield return f;
                foreach (var f in Act("depart", 17))
                    yield return f;
                fresh = true;
            }
        }
        if (!purchased || !rested || screen.Player.Training.Available != 10)
            throw new Exception("Skipped a recruit milestone");
        foreach (var f in View("eligible", "next", "習得できます"))
            yield return f;
        var beforeLearning = TownInventory.TestSnapshot;
        Press("next");
        foreach (var f in View("portrait", "heroPortrait", "10 PT"))
            yield return f;
        Press("heroPortrait");
        foreach (var f in View("status", "abilities", "アビリティ"))
            yield return f;
        Press("abilities");
        foreach (var f in View("book", "learn", "覚えましょう", 93))
            yield return f;
        if (root.Q<Button>("learn").text != "10 PTで習得")
            throw new Exception("Wrong cost on the learn button");
        Press("learn");
        foreach (var f in View("learned", "back", "習得！"))
            yield return f;
        if (
            screen.Player.Training.Available != 0
            || screen.Player.Training.Earned != 10
            || !screen.Player.Training.KnowsStrongBlow
            || screen.Player.Training.ParryRate != 0
        )
            throw new Exception("Failed to spend exactly 10 PT");
        var trained = TownInventory.TestSnapshot;
        Press("back");
        foreach (var f in View("ready", "back", "実戦", 49))
            yield return f;
        Press("back");
        foreach (var f in View("practice", "depart", "実戦練習", 68))
            yield return f;
        Press("depart");
        foreach (var f in View("retry", "grassland", "試しましょう", 57))
            yield return f;
        // The first practice hit on this chest branches. MP is live until settlement.
        int initialMp = Bag().CurrentMp,
            practiceCost = screen.Player.StrongBlowCost;
        screen.ReplaySeed = 895;
        Press("grassland");
        yield return null;
        while (arena.Introducing)
            yield return null;
        foreach (var f in View("mimic", "slash", "ミミック", 98))
            yield return f;
        Press("dismissLesson");
        // Strong Blow is charged at the start of every battle, so practice begins with it.
        foreach (var f in View("charge", "strongBlow", "使えます", 61))
            yield return f;
        Press("strongBlow");
        yield return null;
        while (arena.Active)
            yield return null;
        if (MP != $"{initialMp - practiceCost} / {screen.Player.MaxMp}")
            throw new Exception($"Missing technique cost, MP {MP}");
        foreach (var f in View("used", Rival.StartsWith("0 /") ? "next" : "slash", "二連強打", 100))
            yield return f;
        string advice = root.Q<Label>("lessonText").text;
        if (
            !advice.Contains("20%")
            || !advice.Contains("追加のMPなし")
            || !advice.Contains("3ターン")
        )
            throw new Exception("First hit must explain branching and recharge together");
        Press("dismissLesson");
        yield return null;
        if (Title().Contains("レベルアップ"))
            foreach (var f in Act("dismissLesson", 8))
                yield return f;
        for (int hits = 0; !Rival.StartsWith("0 /"); hits++)
        {
            if (hits == 8 || HP.StartsWith("0 /"))
                throw new Exception($"Practice mimic not defeated, HP {HP}, rival {Rival}");
            Press("slash");
            yield return null;
            while (arena.Active)
                yield return null;
            if (Title().Contains("レベルアップ"))
                foreach (var f in Act("dismissLesson", 8))
                    yield return f;
        }
        foreach (var f in Wait(33))
            yield return f;
        foreach (var f in View("windfall", "next", "討伐の準備", 82))
            yield return f;
        if (!Rival.StartsWith("0 /") || !root.Q<Label>("lessonText").text.Contains("防具"))
            throw new Exception("No windfall guidance after the mimic");
        if (Bag().Gold != 25047 || Bag().Stats.Experience != 1302)
            throw new Exception(
                $"Wrong rewards after mimic {Bag().Gold} G {Bag().Stats.Experience} EXP"
            );
        var town = TownLayout.Load(screen.CurrentTown);
        var mine = town.HuntField;
        var quest = town.quests.Find(mine.requiredQuest);
        if (quest == null || quest.gold != 3000 || quest.Item != null)
            throw new Exception("The blackhorn bounty must be gold only");
        var saved = TownInventory.TestSnapshot;
        if (!film)
            foreach (var f in ReloadFromSnapshot(saved))
                yield return f;
        if (film)
            Press("next");
        foreach (var f in View("outfit", "shop", "防具を新調"))
            yield return f;
        if (!root.Q<Label>("lessonText").text.Contains("歩兵の胸甲"))
            throw new Exception("No armor upgrade suggested after a windfall");
        var budget = Bag().Gold;
        Press("shop");
        foreach (var f in View("armor", "buy", "歩兵の胸甲"))
            yield return f;
        if (!root.Q<Button>("buy").text.Contains("7,500"))
            throw new Exception("Wrong armor selected");
        Press("buy");
        foreach (var f in View("armor-bought", "toInventory", "持ち物に追加", 56))
            yield return f;
        Press("toInventory");
        foreach (var f in View("armor-equip", "equip", "装備を切り替え", 56))
            yield return f;
        foreach (var f in Act("equip", 27))
            yield return f;
        if (Bag().Gold != budget - 7500 || Bag().Equipment.Armor?.Id != ItemId.IronBreastplate)
            throw new Exception("Armor purchase or equip failed");
        foreach (var f in Act("back", 15))
            yield return f;
        Press("back");
        foreach (var f in View("hunt-rest", "innMenu", "討伐の前にひと休み", 65))
            yield return f;
        int fee = Bag().InnCost(town.development);
        if (fee <= 0 || !root.Q<Label>("lessonText").text.Contains($"{fee} G"))
            throw new Exception("Hunt recovery suggested the wrong inn fee");
        Press("innMenu");
        foreach (var f in View("tavern", "tavern", "酒場で討伐"))
            yield return f;
        if (
            Bag().CurrentHp != Bag().Stats.MaxHp
            || Bag().CurrentMp != Bag().Stats.MaxMp
            || Bag().Gold != budget - 7500 - fee
        )
            throw new Exception("Did not heal before the tavern");
        if (!film)
            foreach (var f in ReloadFromSnapshot(TownInventory.TestSnapshot))
                yield return f;
        if (Bag().Unlocked(mine) || !Title().Contains("酒場"))
            throw new Exception("Missing tavern prompt after equipment");
        Press("tavern");
        foreach (
            var f in WorldViews(
                film,
                "hunt-offer",
                104,
                "huntTitle",
                "questMonster",
                "questStats",
                "huntStory",
                "huntAccess",
                "huntPay",
                "huntLevel",
                "huntHint",
                "acceptHunt",
                "prepareHunt",
                "back"
            )
        )
            yield return f;
        Press("acceptHunt");
        foreach (var f in WorldViews(film, "hunt-taken", 72, "questSeal", "startHunt", "back"))
            yield return f;
        if (
            Bag().HuntStatus(quest.id) != HuntState.Accepted
            || Bag().Unlocked(mine)
            || Bag().TryAcceptHunt(quest.id)
        )
            throw new Exception("Accepting the same hunt twice or early access");
        if (!film)
        {
            foreach (var f in ReloadFromSnapshot(TownInventory.TestSnapshot))
                yield return f;
            foreach (var f in Act("depart"))
                yield return f;
            if (
                !root.Q<Button>("mine").ClassListContains("locked")
                || !root.Q<Label>("routeLock").text.Contains("受注中")
                || root.Q("mine")
                    .Q("routeLevel")
                    .worldBound.Overlaps(root.Q("routeLock").worldBound)
            )
                throw new Exception("Missing accepted quest on resume");
            foreach (var f in Act("mine"))
                yield return f;
        }
        var entrance = Bag().Gold;
        var initialXp = screen.Player.Experience;
        int initialJobs = screen.Player.Training.Earned;
        screen.ReplaySeed = 54321;
        Press("startHunt");
        foreach (var f in WorldViews(film, "hunt-fight", 75, "round", "slash", "rivalName", "flee"))
            yield return f;
        if (
            screen.CurrentFoe.Kind != quest.target
            || !root.Q<Label>("round").text.Contains("討伐依頼")
        )
            throw new Exception("Quest routed to an ordinary encounter");
        int strikes = 0;
        while (!Rival.StartsWith("0 /") && !HP.StartsWith("0 /") && strikes++ < 25)
        {
            Press(
                arena.Charge == 2 && screen.CurrentMp >= screen.Player.StrongBlowCost
                    ? "strongBlow"
                    : "slash"
            );
            yield return null;
            while (arena.Active)
            {
                if (arena.Action.Enemy && arena.Elapsed > .02f)
                    Capture(arena.Heavy ? "hunt-charge" : "hunt-strike");
                yield return null;
            }
            foreach (var f in Wait(8))
                yield return f;
        }
        foreach (var f in WorldViews(film, "hunt-win", 98, "next", "info"))
            yield return f;
        if (
            !Bag().Unlocked(mine)
            || Bag().HuntStatus(quest.id) != HuntState.Cleared
            || Bag().Gold != entrance + quest.gold
            || screen.Player.Experience
                != initialXp
                    + screen.ReplayStart.BattleExperience(Opponent.Find(quest.target).Experience)
            || screen.Player.Training.Earned != initialJobs + 1
            || root.Q("continue").resolvedStyle.display != DisplayStyle.None
            || !root.Q<Label>("info").text.Contains("解放")
        )
            throw new Exception("Hunt reward, banner or progression failed " + HP + " / " + Rival);
        string cleared = TownInventory.TestSnapshot;
        Press("next");
        foreach (
            var f in WorldViews(
                film,
                "hunt-return",
                120,
                shot =>
                {
                    CheckLessonBounds(shot, "depart");
                    if (root.Q("townMessage").worldBound.Overlaps(root.Q("lessonTip").worldBound))
                        throw new Exception("Unlock guide covers quest payout in " + shot);
                },
                "townMessage",
                "lessonTitle",
                "lessonText",
                "dismissLesson",
                "lessonSkip",
                "depart"
            )
        )
            yield return f;
        string benefits = root.Q<Label>("lessonText").text;
        if (
            !Title().Contains(mine.title)
            || !benefits.Contains("EXP")
            || !benefits.Contains("Gold")
            || !benefits.Contains("特殊エリアの種類")
            || !benefits.Contains("黄金の宮殿")
            || !benefits.Contains("古戦場跡")
            || !benefits.Contains("ジュエル")
        )
            throw new Exception("Missing area rewards after the hunt");
        if (!film)
        {
            foreach (var f in Act("lessonSkip"))
                yield return f;
            foreach (var f in Act("keepGuide"))
                yield return f;
            if (root.Q<Label>("lessonText").text != benefits)
                throw new Exception("Could not return to the unlock explanation");
        }
        Press("dismissLesson");
        foreach (var f in WorldViews(film, "hunt-goal", 71, "townMessage", "tavern", "depart"))
            yield return f;
        if (
            !Title().Contains("キャラLv.50")
            || !root.Q<Label>("lessonText").text.Contains("転職")
            || root.Q<Label>("lessonText").text.Contains("ジョブLv")
        )
            throw new Exception("Missing career target after the hunt");
        CheckLessonBounds("hunt-goal", "depart");
        if (!root.Q<Label>("townMessage").text.Contains("解放"))
            throw new Exception("No hunt confirmation on return");
        if (!film)
        {
            foreach (var f in ReloadFromSnapshot(cleared))
                yield return f;
            if (!Bag().Unlocked(mine) || Bag().TryAcceptHunt(quest.id))
                throw new Exception("Hunt cleared before returning must persist");
            foreach (var f in Act("tavern"))
                yield return f;
            foreach (var f in Act("hunt-blackhorn"))
                yield return f;
            foreach (
                var f in WorldViews(
                    false,
                    "hunt-completed",
                    0,
                    "questSeal",
                    "enterField",
                    "huntAccess",
                    "huntPay",
                    "back"
                )
            )
                yield return f;
            if (root.Q("acceptHunt") != null || root.Q("startHunt") != null)
                throw new Exception("Cleared hunt can be repeated");
            foreach (var f in Act("back"))
                yield return f;
            foreach (var f in Act("back"))
                yield return f;
        }
        Press("depart");
        foreach (
            var f in WorldViews(film, "hunt-unlocked", 80, "grassland", "mine", "back")
        )
            yield return f;
        string goal = root.Q<Label>("lessonText").text;
        if (
            root.Q("mine").Q("routeLock") != null
            || !Title().Contains("坑道で腕を")
            || !goal.Contains($"{mine.jobPoints}ジョブPT")
            || !goal.Contains("キャラLv.50")
            || !goal.Contains($"あと{Bag().ExperienceToJobChange:N0} EXP")
            || goal.Contains("ジョブLv")
        )
            throw new Exception("Missing unlocked route or mine guidance");
        CheckLessonBounds("hunt-unlocked", "mine");
        screen.ReplaySeed = 2;
        Press("mine");
        foreach (var f in WorldViews(film, "hunt-first", 74, "slash", "round", "rivalName"))
            yield return f;
        if (screen.CurrentFoe.Kind != Species.LanternMoth)
            throw new Exception("Wrong first draw in unlocked field");
        if (!Bag().HasTutorial || root.Q("lessonTip") != null)
            throw new Exception("Expected only the later career milestones");
        if (film)
        {
            recorder.Dispose();
            recorder = null;
        }
        else
        {
            foreach (var f in ReloadFromSnapshot(TownInventory.TestSnapshot))
                yield return f;
            if (
                !Bag().HasTutorial
                || root.Q("lessonTip") != null
                || !screen.Player.Training.KnowsStrongBlow
                || root.Q("letter") != null
            )
                throw new Exception("Guide restarted after completion");
            foreach (var f in ReloadFromSnapshot(trained))
                yield return f;
            if (!Title().Contains("実戦練習") || screen.Player.Training.Available != 0)
                throw new Exception("Practice did not resume");
            foreach (var f in ReloadFromSnapshot(beforeLearning))
                yield return f;
            if (
                !Title().Contains("10 PT")
                || Bag().Gold != 39
                || Bag().Equipment.Weapon.Id != ItemId.PetalSword
            )
                throw new Exception("Ability prompt or purchase not restored");
            foreach (var f in Act("lessonSkip"))
                yield return f;
            foreach (var f in Act("skipLesson"))
                yield return f;
            if (
                Title() != ""
                || !Bag().HasTutorial
                || screen.Player.Training.Available != 10
                || screen.Player.Training.KnowsStrongBlow
            )
                throw new Exception("Skipping a lesson changed progression");
            // A recruit can afford both lessons on the tenth victory. Declining
            // the shop tip after learning must lead to practice, with no purchase.
            foreach (var f in ReloadFromSnapshot(beforePurchase))
                yield return f;
            screen.ReplaySeed = 2;
            foreach (var f in Act("depart"))
                yield return f;
            foreach (var f in Act("grassland"))
                yield return f;
            for (int i = 0; i < 2; i++)
            {
                Press("slash");
                yield return null;
                Press("next");
                yield return null;
            }
            if (!Title().Contains("習得できます"))
                throw new Exception("Purchasing gear blocked learning");
            foreach (string id in new[] { "next", "heroPortrait", "abilities", "ability6" })
            foreach (var f in Act(id))
                yield return f;
            if (root.Q<Button>("learn").enabledSelf || !Title().Contains("最初の戦技"))
                throw new Exception("The guide allowed a 100 PT purchase with 10 PT");
            foreach (string id in new[] { "ability5", "learn", "back", "back" })
            foreach (var f in Act(id))
                yield return f;
            if (!Title().Contains("装備を整え"))
                throw new Exception("Lost the shop milestone");
            foreach (string id in new[] { "lessonSkip", "skipLesson" })
            foreach (var f in Act(id))
                yield return f;
            if (
                !Title().Contains("実戦練習")
                || Bag().Gold != 559
                || Bag().Owns(ItemId.PetalSword)
                || Bag().Stats.Training.Available != 0
            )
                throw new Exception("Skipping the shop hid the practice lesson or spent gold");
            foreach (string id in new[] { "depart", "grassland" })
            foreach (var f in Act(id))
                yield return f;
            for (int i = 0; i < 2; i++)
            {
                Press("slash");
                yield return null;
                Press("next");
                yield return null;
            }
            if (!Title().Contains("次の相手") || !Bag().HasTutorial)
                throw new Exception("Killing a fragile target completed practice");
            // Fail once, see the repeat prompt, then escape. The same opponent
            // must not re-open an acknowledged warning after a save and reload.
            IEnumerable OpenField(string snapshot, int seed)
            {
                foreach (var f in ReloadFromSnapshot(snapshot))
                    yield return f;
                screen.ReplaySeed = seed;
                foreach (var f in Act("depart"))
                    yield return f;
                foreach (var f in Act("grassland"))
                    yield return f;
            }
            foreach (var f in OpenField(plaza, 2000000003))
                yield return f;
            if (!Title().Contains("若葉竜"))
                throw new Exception("No warning for a new fighter");
            Press("flee");
            yield return null;
            Press("next");
            foreach (var f in View("retreat", "flee", "もう一度逃げましょう"))
                yield return f;
            foreach (var f in Act("flee"))
                yield return f;
            if (Bag().CurrentHp != 77 || Bag().Gold != 50 || Bag().Stats.Training.Earned != 0)
                throw new Exception("Retry changed combat or granted victory rewards");
            foreach (var f in OpenField(TownInventory.TestSnapshot, 2000000002))
                yield return f;
            if (!Title().Contains("一太刀"))
                throw new Exception("Repeated a completed warning or lost the attack lesson");
            foreach (
                var f in OpenField(
                    plaza.Replace("\"experience\":0", "\"experience\":900"),
                    2000000002
                )
            )
                yield return f;
            if (Bag().Stats.Level != 10 || !Title().Contains("一太刀"))
                throw new Exception("Advised a healthy veteran to retreat");
            foreach (
                var f in OpenField(
                    plaza
                        .Replace("\"experience\":0", "\"experience\":900")
                        .Replace("\"missingHp\":0", "\"missingHp\":143"),
                    2000000002
                )
            )
                yield return f;
            if (Bag().CurrentHp != 1 || !Title().Contains("若葉竜"))
                throw new Exception("Ignored a wounded fighter");
            foreach (string id in new[] { "lessonSkip", "skipLesson" })
            foreach (var f in Act(id))
                yield return f;
            foreach (var f in OpenField(TownInventory.TestSnapshot, 100))
                yield return f;
            if (!Title().Contains("星冠の霊鹿"))
                throw new Exception("Skipping retreat also skipped the rare encounter");
            foreach (var f in ReloadFromSnapshot(receipt))
                yield return f;
            if (Bag().Gold != 20 || !Title().Contains("革鎧を装備"))
                throw new Exception(
                    "Reopening after a purchase duplicated the bill or hid the equip prompt"
                );
            foreach (var f in Act("equipment"))
                yield return f;
            if (!Title().Contains("革鎧") || !root.Q<Button>("equip").enabledSelf)
                throw new Exception("Missing inventory suggestion after reopening");
            foreach (var f in ReloadFromSnapshot(wearing))
                yield return f;
            if (!Title().Contains("木の指輪") || Bag().Gold != 20)
                throw new Exception("Starter accessory prompt lost on resume");
            foreach (var f in ReloadFromSnapshot(plaza))
                yield return f;
            foreach (
                string id in new[]
                {
                    "shop",
                    "slotAccessory",
                    "buy",
                    "toInventory",
                    "equip",
                    "back",
                }
            )
            foreach (var f in Act(id))
                yield return f;
            if (
                !Title().Contains("革鎧")
                || Bag().Equipment.Accessory?.Id != ItemId.WoodRing
                || Bag().Gold != 30
            )
                throw new Exception("Accessory-first purchase lost the armor suggestion");
            foreach (var f in ReloadFromSnapshot(plaza))
                yield return f;
            foreach (string id in new[] { "lessonSkip", "skipLesson" })
            foreach (var f in Act(id))
                yield return f;
            foreach (var f in ReloadFromSnapshot(TownInventory.TestSnapshot))
                yield return f;
            if (
                !Title().Contains("初めて")
                || Bag().Gold != 50
                || Bag().Owns(ItemId.Leather)
                || Bag().Owns(ItemId.WoodRing)
            )
                throw new Exception(
                    "Skipping initial gear spent the allowance or skipped departure"
                );
            foreach (var f in Act("lessonSkip"))
                yield return f;
            foreach (var f in Act("skipGuide"))
                yield return f;
            foreach (var f in ReloadFromSnapshot(TownInventory.TestSnapshot))
                yield return f;
            if (Bag().HasTutorial || root.Q("lessonTip") != null || Bag().Gold != 50)
                throw new Exception("All-lessons skip was not persistent");
            string skipped = TownInventory.TestSnapshot;
            foreach (var seed in new[] { 2000000002, 100 })
            {
                foreach (var f in OpenField(skipped, seed))
                    yield return f;
                if (root.Q("lessonTip") != null || Bag().HasTutorial)
                    throw new Exception("Skipping all lessons left an encounter hint active");
            }
            foreach (var country in new[] { Country.Water, Country.Wind })
            {
                var other = start.Replace("\"allegiance\":1", $"\"allegiance\":{(int)country}");
                foreach (var f in ReloadFromSnapshot(other))
                    yield return f;
                foreach (
                    var f in WorldViews(
                        false,
                        "tutorial-letter-" + country,
                        0,
                        "kingIcon",
                        "kingTitle",
                        "commissionCountry",
                        "commissionBody",
                        "acceptLetter",
                        "skipGuide"
                    )
                )
                    yield return f;
                if (
                    Bag().Allegiance != country
                    || !root.Q("kingIcon").ClassListContains("king" + country)
                    || !root.Q<Label>("commissionBody").text.Contains(country.Name())
                    || root.Q("advisorIcon") != null
                    || Bag().Gold != Countries.StartingGold
                )
                    throw new Exception("Wrong king or country on the letter: " + country);
                foreach (var f in Act("acceptLetter"))
                    yield return f;
                if (root.Q("kingIcon") != null || root.Q("advisorIcon") == null)
                    throw new Exception("Missing advisor after the letter: " + country);
            }
            foreach (var f in ReloadFromSnapshot(start))
                yield return f;
            foreach (var f in Act("skipGuide"))
                yield return f;
            if (Bag().HasTutorial || root.Q("letter") != null || Bag().Gold != 50)
                throw new Exception("Skipping at registration changed the allowance");
        }
        Debug.Log(
            "Tutorial checks passed: enlistment, 50 G, starter armor, accessory, drake, field, 10 wins, level, inn, weapon comparison, shopping, regional market tour, skill, mimic, practice, star stag, armor, tavern, hunt, mine, skip and resume"
        );
    }
}
