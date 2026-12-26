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
    // Use real receipts and per-job costs. No experience or PT is injected between
    // the departure, final blow, reaching Lv.50, and changing jobs.
    static string CareerSave(int xp, int earned, int pending = 0) =>
        "{\"gold\":17554,\"weapon\":28,\"armor\":90,\"accessory\":11,"
        + "\"holdings\":[{\"item\":0,\"price\":50},{\"item\":28,\"price\":520},{\"item\":90,\"price\":7500},{\"item\":11,\"price\":20}],"
        + $"\"experience\":{xp},\"training\":[{{\"job\":0,\"earned\":{earned},\"learned\":{(earned >= JobAbility.StrongBlow.Cost ? 16 : 0)},\"recordedCosts\":true}}],"
        + $"\"pendingLessons\":{pending},\"guideVersion\":4,"
        + "\"clearedHunts\":[\"blackhorn\"],\"playerName\":\"フィオナ\",\"currentTown\":\"Haarlen\",\"personalElement\":4,\"iconId\":2,\"allegiance\":1,\"treasuries\":[37,0,8040]}";

    static void CheckCareerRules()
    {
        foreach (var pair in new[] { (0, 0), (4899, 99), (4899, 100), (4899, 15000) })
        {
            var locked = TownInventory.Restore(CareerSave(pair.Item1, pair.Item2));
            var before = JsonUtility.ToJson(locked);
            if (
                locked.CanChangeJob
                || locked.TryChangeJob(Job.Mage)
                || before != JsonUtility.ToJson(locked)
            )
                throw new Exception("Career changed before Lv.50 " + pair);
        }
        foreach (var option in JobChange.Choices)
        foreach (int earned in new[] { 0, 1, 99 })
        {
            var bag = TownInventory.Restore(CareerSave(4900, earned));
            if (
                !bag.CanChangeJob
                || !bag.TryChangeJob(option.Job)
                || bag.Stats.Profession != option.Job
                || bag.CanChangeJob
                || bag.Training(Job.Apprentice).Earned != earned
            )
                throw new Exception($"Invalid Lv.50 transfer into {option.Job} at {earned} PT");
        }
        var tested = 0;
        foreach (var option in JobChange.Advanced)
        foreach (int xp in new[] { 4900, 9900 })
        {
            var bag = TownInventory.Restore(CareerSave(xp, 110));
            if (
                !bag.TryLearn(JobAbility.Parry.Id)
                || bag.Stats.Training.Available != 0
                || !bag.CanChangeJob
                || bag.TryChangeJob((Job)(-1))
                || bag.TryChangeJob((Job)99)
            )
                throw new Exception("Job unlock used remaining points or trusted an unknown job");
            var old = bag.Stats;
            if (!bag.TryChangeJob(option.Job) || bag.TryChangeJob(option.Job))
                throw new Exception("Invalid repeat change");
            var (lower, upper) = option.Preview(old, 1);
            var rolled = bag.Stats.LevelOne;
            if (
                !Within(rolled, lower.LevelOne, upper.LevelOne)
                || bag.Stats.Level != 1
                || bag.Stats.Experience != 0
                || bag.CurrentHp != rolled.MaxHp
                || bag.CurrentMp != rolled.MaxMp
                || !bag.Stats.Natural.Equals(rolled)
                || bag.Stats.Profession != option.Job
            )
                throw new Exception(
                    "Career roll outside preview or vitals not reset " + option.Name
                );
            var saved = JsonUtility.ToJson(bag);
            var reload = TownInventory.Restore(saved);
            if (
                !reload.Stats.LevelOne.Equals(rolled)
                || reload.Training(Job.Apprentice).Learned != 48
                || reload.Training(Job.Apprentice).Available != 0
                || reload.Stats.Training.Earned != 0
                || reload.Stats.Training.KnowsStrongBlow
                || reload.Stats.Training.ParryRate != 0
                || reload.Equipment.Weapon.Id != ItemId.PetalSword
                || reload.Equipment.Accessory.Id != ItemId.WoodRing
                || reload.Equipment.Armor.Id != ItemId.IronBreastplate
                || reload.Gold != 17554
                || reload.IconId != 2
                || reload.Treasury(Country.Wind) != 8040
                || reload.HuntStatus("blackhorn") != HuntState.Cleared
                || !reload.Stats.Gain(int.MaxValue).LevelOne.Equals(rolled)
            )
                throw new Exception(
                    "Career save lost items, identity, growth, job records or unlocks"
                );
            var active = new JobProgress(option.Job, 999, 63);
            var trainee = new PlayerStats(option.Job, 9900, active, Element.Light, rolled);
            var untrained = new PlayerStats(option.Job, 9900, default, Element.Light, rolled);
            if (
                !option
                    .Preview(trainee, active.Level)
                    .High.LevelOne.Equals(option.Preview(untrained, active.Level).High.LevelOne)
            )
                throw new Exception("Passive bonuses entered the inheritance formula");
            JsonUtility.FromJsonOverwrite("{\"experience\":4900}", reload);
            if (!reload.TryChangeJob(option.Job))
                throw new Exception("Cannot renew the same career at Lv.50");
            tested++;
        }
        var warrior = JobChange.For(Job.Warrior);
        var apprentice = new PlayerStats(Job.Apprentice, 4900);
        if (
            !warrior
                .Preview(apprentice, 1)
                .Low.LevelOne.Equals(new UnitStats(330, 74, 75, 65, 24, 15, 22, 13))
            || !warrior
                .Preview(apprentice, 1)
                .High.LevelOne.Equals(new UnitStats(441, 131, 94, 75, 34, 26, 32, 23))
        )
            throw new Exception("Original lower/upper formulas changed");
        var (earlyLow, earlyHigh) = warrior.Preview(new PlayerStats(Job.Apprentice, 0), 1);
        if (
            !earlyLow.LevelOne.Equals(warrior.Preview(apprentice, 1).Low.LevelOne)
            || !earlyHigh.LevelOne.Equals(warrior.Preview(apprentice, 1).High.LevelOne)
            || earlyLow.Parts[0].Before != 384
            || earlyLow.Parts[0].Inherited != 145
            || earlyHigh.Parts[0].Inherited != 256
        )
            throw new Exception("Early preview must project the actual Lv.50 stats");
        var calls = 0;
        var mixed = warrior.Roll(apprentice, 1, (_, hi) => ++calls % 2 == 1 ? 1500 : hi);
        if (
            calls != 8
            || mixed.Parts[0].Percent != 50
            || mixed.Parts[0].Inherited != 192
            || mixed.Parts[1].Inherited != 131
            || mixed.Parts[2].Inherited != 31
            || !mixed.LevelOne.Equals(new UnitStats(377, 131, 83, 75, 28, 26, 27, 23))
        )
            throw new Exception("Apply independent random percentages before each job bonus");
        foreach (var change in JobChange.Choices)
            for (int rank = 1; rank <= JobRank.All.Count; rank++)
                foreach (
                    var source in new[]
                    {
                        apprentice,
                        apprentice.Gain(5000),
                        new PlayerStats(Job.Warrior, 9900, levelOne: JobChange.Limits),
                    }
                )
                {
                    var bounds = change.Preview(source, rank);
                    for (int rate = 1140; rate <= 2000; rate++)
                    {
                        var t = change.Roll(source, rank, (l, h) => rate);
                        if (!Within(t.LevelOne, bounds.Low.LevelOne, bounds.High.LevelOne))
                            throw new Exception("Rate outside displayed Lv.1 bounds");
                        for (int i = 0; i < t.Parts.Count; i++)
                        {
                            var part = t.Parts[i];
                            int minimum = i switch
                            {
                                0 => 100,
                                1 => 50,
                                2 => 20,
                                4 => 12,
                                5 => 15,
                                _ => 10,
                            };
                            int cap = i switch
                            {
                                0 => 1500,
                                1 => 800,
                                _ => 200,
                            };
                            int carried = Math.Max(minimum, part.Before * rate / 3000);
                            if (
                                part.Inherited != carried
                                || part.Total != Math.Min(cap, carried + part.Bonus)
                            )
                                throw new Exception("Mismatched rate or cap in career stat " + i);
                        }
                    }
                }
        foreach (var change in JobChange.Advanced)
        {
            UnitStats expected = change.Job switch
            {
                Job.Warrior => new(480, 160, 170, 150, 130, 80, 100, 0),
                Job.Thief => new(350, 200, 140, 100, 170, 110, 80, 170),
                Job.Mage => new(330, 400, 90, 110, 120, 180, 130, 130),
                Job.Priest => new(420, 320, 100, 120, 120, 120, 170, 120),
                _ => throw new Exception("Unknown job"),
            };
            if (!change.BonusAt(5).Equals(expected))
                throw new Exception("Wrong final job bonus: " + change.Name);
            int lastHp = 0;
            foreach (var rank in JobRank.All)
            {
                int earned = rank.RequiredPoints;
                string snapshot = CareerSave(4900, 15000)
                    .Replace(
                        "}],\"pendingLessons\"",
                        $"}},{{\"job\":{(int)change.Job},\"earned\":{earned},\"drilled\":{earned}}}],\"pendingLessons\""
                    );
                var bag = TownInventory.Restore(snapshot);
                var training = bag.Training(change.Job);
                var (low, high) = change.Preview(bag.Stats, training.Level);
                if (
                    training.Earned != earned
                    || training.Available != 0
                    || low.Parts[0].Bonus <= lastHp
                    || !bag.TryChangeJob(change.Job)
                    || !Within(bag.Stats.LevelOne, low.LevelOne, high.LevelOne)
                    || bag.Stats.Training.Level != training.Level
                )
                    throw new Exception(
                        $"Invalid re-entry {change.Name} with {earned} lifetime points"
                    );
                lastHp = low.Parts[0].Bonus;
            }
        }
        var novice = JobChange.For(Job.Apprentice);
        if (novice == null || novice.HasJobSkills || JobChange.Choices.Count != 5)
            throw new Exception("Apprentice is missing or has a skill menu");
        foreach (var option in JobChange.Advanced)
        foreach (int earned in new[] { 100, 500, 3000, 15000 })
        {
            var bag = TownInventory.Restore(CareerSave(4900, earned));
            int rank = bag.Stats.Training.Level;
            if (
                !bag.TryLearn(JobAbility.Experience.Id)
                || !bag.TryChangeJob(option.Job)
                || !bag.TryEquipSub(JobAbility.Experience.Id)
                || bag.TryChangeJob(Job.Apprentice)
            )
                throw new Exception("Missing level requirement on apprentice return");
            JsonUtility.FromJsonOverwrite("{\"experience\":4900}", bag);
            var (lo, hi) = novice.Preview(bag.Stats, rank);
            if (
                !novice.BonusAt(rank).Equals(warrior.BonusAt(rank))
                || !bag.TryChangeJob(Job.Apprentice)
                || !Within(bag.Stats.LevelOne, lo.LevelOne, hi.LevelOne)
            )
                throw new Exception("Apprentice transfer outside bounds " + option.Name);
            var restored = TownInventory.Restore(JsonUtility.ToJson(bag));
            var profile = restored.Stats;
            if (
                profile.Profession != Job.Apprentice
                || profile.Level != 1
                || !profile.LevelOne.Equals(bag.Stats.LevelOne)
                || profile.Training.Available != earned - 60
                || !profile.KnowsStrongBlow
                || profile.ExperienceBonus != rank * 5
                || profile.SubAbility != null
                || restored.CurrentHp != profile.MaxHp
                || restored.CurrentMp != profile.MaxMp
            )
                throw new Exception("Apprentice reload failed " + option.Name);
        }
        Debug.Log(
            "Career checks passed: "
                + tested
                + " job endpoints, reload, spending, gated transfer, repeat and independent rolls"
        );
        static bool Within(UnitStats v, UnitStats lo, UnitStats hi)
        {
            int[] Values(UnitStats x) =>
                new[]
                {
                    x.MaxHp,
                    x.MaxMp,
                    x.Attack,
                    x.Defense,
                    x.Speed,
                    x.Intelligence,
                    x.Faith,
                    x.Mystery,
                };
            var a = Values(v);
            var b = Values(lo);
            var c = Values(hi);
            for (int i = 0; i < a.Length; i++)
                if (a[i] < b[i] || a[i] > c[i])
                    return false;
            return true;
        }
    }

    [Serializable]
    sealed class ApprenticeFixture
    {
        public string before,
            changed,
            after;
    }

    // Exercise the live menu with a real authenticated transfer receipt. The
    // fixture also lets us check all eight fields after a completely fresh load.
    static IEnumerable CheckApprenticeReturn()
    {
        var data = JsonUtility.FromJson<ApprenticeFixture>(
            File.ReadAllText("Logs/apprentice-return.json")
        );
        var state = JsonUtility.FromJson<CloudState>(data.before);
        var after = JsonUtility.FromJson<CloudState>(data.after);
        foreach (var f in ReloadFromSnapshot(JsonUtility.ToJson(TownInventory.FromCloud(state))))
            yield return f;
        int changes = 0,
            loads = 0;
        string Transport(string path, string body)
        {
            if (
                path == "rest/v1/rpc/change_job"
                && body.Contains("\"target\":0")
                && body.Contains("\"rev\":7")
                && !body.Contains("level")
                && !body.Contains("origin")
                && !body.Contains("bonus")
            )
            {
                changes++;
                return data.changed;
            }
            if (path == "rest/v1/rpc/load")
            {
                loads++;
                return data.after;
            }
            throw new Exception("Unexpected apprentice transfer RPC " + path);
        }
        var session = CloudSession.BeginReplay(state, Transport);
        try
        {
            screen.AttachReplay(session);
            var root = doc.rootVisualElement;
            foreach (var action in new[] { "heroPortrait", "changeJob", "job0" })
            {
                Press(action);
                for (int i = 0; i < 5; i++)
                    yield return null;
            }
            foreach (
                var f in WorldViews(
                    false,
                    "apprentice-preview",
                    0,
                    "job0",
                    "careerSkills",
                    "careerAbilities",
                    "careerRule",
                    "careerAdvice",
                    "chooseJob"
                )
            )
                yield return f;
            if (
                !root.Q<Button>("chooseJob").text.Contains("見習い戦士")
                || !root.Q<Label>("careerSkills").text.Contains("強打　習得済")
                || !root.Q<Label>("careerSkills").text.Contains("パリィ（サブ）　習得済")
                || !root.Q<Label>("careerAbilities").text.Contains("+15%")
                || root.Q("careerStat0").Q<Label>("careerBonus").text != "+336"
            )
                throw new Exception("Incomplete apprentice preview");
            foreach (string action in new[] { "chooseJob", "cancelJob", "chooseJob", "confirmJob" })
            {
                if (changes != 0)
                    throw new Exception("Viewing apprentice bonuses caused a roll");
                if (action == "confirmJob")
                {
                    var notices = root.Query<Label>("careerWarning").ToList();
                    if (!notices.Exists(n => n.text.Contains("サブから外れます")))
                        throw new Exception("No notice of duplicate XP effect");
                    Capture("apprentice-confirm");
                }
                Press(action);
                for (int i = 0; i < 5; i++)
                    yield return null;
            }
            for (int i = 0; i < 40 && (loads < 1 || session.Busy); i++)
                yield return null;
            var profile = screen.Player;
            var restored = TownInventory.FromCloud(after);
            if (
                session.Busy
                || changes != 1
                || loads != 1
                || profile.Profession != Job.Apprentice
                || profile.Training.Available != 340
                || profile.Level != 1
                || profile.SubAbility != null
                || profile.ExperienceBonus != 15
                || !profile.KnowsStrongBlow
                || !profile.LevelOne.Equals(after.origin.Value)
                || !restored.Stats.LevelOne.Equals(after.origin.Value)
                || screen.ReplayInventory.Fingerprint() != restored.Fingerprint()
                || root.Q("careerStat0")?.Q<Label>("careerAfter").text != after.hp.ToString()
                || !root.Q<Label>("careerPrompt").text.Contains("見習い戦士")
            )
                throw new Exception(
                    "Apprentice receipt, active effects, rolled origin or reload mismatch"
                );
            Capture("apprentice-return");
        }
        finally
        {
            session.EndReplay();
        }
    }

    static IEnumerable CheckCareer(bool film)
    {
        CheckCareerRules();
        if (!film && Array.IndexOf(Environment.GetCommandLineArgs(), "-withEncounterFixtures") >= 0)
            foreach (var f in CheckApprenticeReturn())
                yield return f;
        var root = doc.rootVisualElement;
        TownInventory Bag() => screen.ReplayInventory;
        string Title() => root.Q<Label>("lessonTitle")?.text ?? "";
        IEnumerable Act(string id, int hold = 18)
        {
            Press(id);
            for (int i = 0; i < (film ? hold : 5); i++)
                yield return null;
        }
        IEnumerable Guide(string shot, string command, int frames = 90)
        {
            foreach (
                var f in WorldViews(
                    film,
                    "career-" + shot,
                    frames,
                    key => CheckLessonBounds(key, command),
                    "lessonTitle",
                    "lessonText",
                    command
                )
            )
                yield return f;
        }
        IEnumerable Preview(string shot, int frames = 78)
        {
            foreach (
                var f in WorldViews(
                    film,
                    "career-" + shot,
                    frames,
                    key =>
                    {
                        if (
                            root.Q("careerAdvice").worldBound.yMax
                            > root.Q("statusActions").worldBound.yMin + 1
                        )
                            throw new Exception("Career advice obscured by footer " + key);
                    },
                    "careerTitle",
                    "careerFrom",
                    "careerLevel",
                    "careerGoalName",
                    "careerNeed",
                    "careerSkills",
                    "careerAbilities",
                    "careerAdvice",
                    "job1",
                    "job2",
                    "job3",
                    "job4",
                    "job0",
                    "chooseJob",
                    "back"
                )
            )
                yield return f;
            if (
                root.Q<Label>("careerGoalName").text != "転職条件　キャラLv.50以上"
                || root.Q<Label>("careerNeed").text
                    != (shot == "locked" ? "あと10 EXP" : "条件達成")
                || root.Q("careerApprentice") != null
            )
                throw new Exception("Wrong character level requirement " + shot);
            if (root.Query<VisualElement>("careerAfter").ToList().Count != 9)
                throw new Exception("Incomplete job preview");
            if (
                root.Query<VisualElement>("careerCarry").ToList().Count != 9
                || root.Q("careerStat0").Q<Label>("careerBefore").text != "384"
                || root.Q("careerStat0").Q<Label>("careerCarry").text != "145〜256"
                || root.Q("careerColumns").Q<Label>("careerBefore").text
                    != (shot == "locked" ? "Lv.50時" : "転職前")
                || (
                    (shot == "locked" || shot == "warrior")
                    && root.Q("careerStat0").Q<Label>("careerAfter").text != "330〜441"
                )
            )
                throw new Exception("Incorrect projected stat or transfer range " + shot);
        }
        if (!film)
        {
            foreach (var f in ReloadFromSnapshot(CareerSave(4900, 99, 1966080)))
                yield return f;
            if (!Title().Contains("転職できます") || !Bag().CanChangeJob)
                throw new Exception("Missing Lv.50 advice with a rank 1 apprentice");
            foreach (var f in Act("dismissLesson"))
                yield return f;
            if (!Title().Contains("転職の準備"))
                throw new Exception("Lv.50 guidance still required apprentice training");
            // Only the retired job rank tip was pending in this older save.
            foreach (var f in ReloadFromSnapshot(CareerSave(4900, 0, 1048576)))
                yield return f;
            if (Title() != "" || Bag().HasTutorial || !Bag().CanChangeJob)
                throw new Exception("Skipped career guide gated jobs or showed again");
            foreach (var f in Act("depart"))
                yield return f;
            screen.ReplaySeed = 2;
            foreach (var f in Act("mine"))
                yield return f;
            if (Bag().TryChangeJob(Job.Warrior))
                throw new Exception("Career changed while deployed");
        }
        foreach (var f in ReloadFromSnapshot(CareerSave(4890, 10, 1966080)))
            yield return f;
        if (film)
            recorder = new ReplayCapture("Logs/career-replay");
        foreach (var f in Guide("goal", "depart"))
            yield return f;
        if (!Title().Contains("Lv.50"))
            throw new Exception("Missing post-mine goal");
        foreach (var f in Act("heroPortrait"))
            yield return f;
        Press("changeJob");
        foreach (var f in Preview("locked"))
            yield return f;
        if (root.Q<Button>("chooseJob").enabledSelf || Bag().CanChangeJob)
            throw new Exception("Premature career");
        foreach (var f in Act("back"))
            yield return f;
        foreach (var f in Act("back"))
            yield return f;
        Press("depart");
        foreach (var f in Guide("route", "mine", 59))
            yield return f;
        screen.ReplaySeed = 2;
        foreach (var f in Act("mine", 42))
            yield return f;
        for (int i = 0; i < 10 && !Rival.StartsWith("0 /"); i++)
        {
            Press("slash");
            yield return null;
            if (!film)
                Press("next");
            while (arena.Active)
                yield return null;
            yield return null;
        }
        if (
            !Rival.StartsWith("0 /")
            || screen.Player.Level != 50
            || screen.Player.Training.Earned != 12
            || screen.Player.Training.Level != 1
            || !Title().Contains("Lv.50")
            || !root.Q<Label>("lessonText").text.Contains("Lv.100")
            || !root.Q<Label>("lessonText").text.Contains("序盤")
        )
            throw new Exception("Did not explain Lv.50 transfer at job rank 1: " + Title());
        foreach (var f in Guide("fifty", "next", 132))
            yield return f;
        foreach (var f in Act("dismissLesson", 35))
            yield return f;
        Press("next");
        foreach (var f in Guide("ready", "heroPortrait", 63))
            yield return f;
        Press("heroPortrait");
        foreach (var f in Guide("status", "changeJob", 65))
            yield return f;
        Press("changeJob");
        foreach (var f in Preview("warrior"))
            yield return f;
        if (!root.Q<Button>("chooseJob").enabledSelf || !Bag().CanChangeJob)
            throw new Exception("Job transfer not enabled");
        var before = TownInventory.TestSnapshot;
        foreach (var option in JobChange.Advanced)
        {
            if (option.Job == Job.Warrior)
                continue;
            Press("job" + (int)option.Job);
            foreach (var f in Preview(option.Job.ToString().ToLowerInvariant()))
                yield return f;
            if (!root.Q<Label>("careerSkills").text.Contains(option.Skills[0].Name))
                throw new Exception("Wrong job details");
        }
        Press("chooseJob");
        foreach (
            var f in WorldViews(
                film,
                "career-confirm",
                95,
                "careerPrompt",
                "careerReset",
                "cancelJob",
                "confirmJob"
            )
        )
            yield return f;
        if (!film)
        {
            foreach (var f in Act("cancelJob"))
                yield return f;
            if (
                TownInventory.TestSnapshot != before
                || screen.Player.Profession != Job.Apprentice
                || !Bag().CanChangeJob
            )
                throw new Exception("Career preview modified a save");
            foreach (var f in Act("chooseJob"))
                yield return f;
        }
        Press("confirmJob");
        foreach (
            var f in WorldViews(
                film,
                "career-done",
                108,
                "careerPrompt",
                "careerRestored",
                "careerSkills",
                "back",
                "careerHome"
            )
        )
            yield return f;
        var start = screen.Player.LevelOne;
        var hpRow = root.Q("careerStat0");
        if (
            hpRow.Q<Label>("careerAfter").text != start.MaxHp.ToString()
            || !hpRow.Q<Label>("careerCarry").text.StartsWith((start.MaxHp - 45) + " (")
            || !hpRow.Q<Label>("careerCarry").text.EndsWith("%)")
        )
            throw new Exception("Displayed rate or inheritance does not match saved transfer");
        if (
            screen.Player.Profession != Job.Mage
            || screen.Player.Experience != 0
            || Bag().CanChangeJob
            || Bag().Training(Job.Apprentice).Available != 2
        )
            throw new Exception("Transfer lost the original job record");
        Press("back");
        foreach (
            var f in WorldViews(
                film,
                "career-profile",
                84,
                "changeJob",
                "abilities",
                "back",
                "statusName"
            )
        )
            yield return f;
        Press("abilities");
        foreach (
            var f in WorldViews(
                film,
                "career-abilities",
                85,
                "abilityTitle",
                "abilityCost",
                "jobInherited",
                "learn",
                "back"
            )
        )
            yield return f;
        if (!film)
        {
            foreach (var f in ReloadFromSnapshot(TownInventory.TestSnapshot))
                yield return f;
            if (!start.Equals(screen.Player.LevelOne) || Title() != "")
                throw new Exception("Reload rerolled starting values or repeated the lesson");
        }
        else
        {
            foreach (var f in Act("back", 14))
                yield return f;
            foreach (var f in Act("back", 20))
                yield return f;
        }
        // Skills are bought with job points. The new mage has none, so give it the
        // 100 PT for Fireball. Strong Blow carries over from the apprentice.
        var basic = Bag().Training(Job.Apprentice);
        JsonUtility.FromJsonOverwrite(
            "{\"training\":[{\"job\":0,\"earned\":"
                + basic.Earned
                + ",\"learned\":"
                + basic.Learned
                + ",\"recordedCosts\":true,\"legacyPurchases\":"
                + basic.LegacyPurchases
                + "},{\"job\":3,\"earned\":100,\"learned\":0,\"recordedCosts\":true}]}",
            Bag()
        );
        if (
            !Bag().Stats.KnowsStrongBlow
            || Bag().Stats.Knows(JobSkill.Fireball)
            || !Bag().TryLearn(36)
            || !Bag().Stats.Knows(JobSkill.Fireball)
            || Bag().Stats.Knows(JobSkill.Blizzard)
            || Bag().Stats.Training.Available != 0
        )
            throw new Exception("Could not buy Fireball with the mage's job points");
        screen.ReplaySeed = 2;
        foreach (var f in Act("depart"))
            yield return f;
        foreach (var f in Act("mine", 45))
            yield return f;
        // Every job opens with a full charge and may cast on the first turn.
        int charged = screen.CurrentMp;
        Press("strongBlow");
        foreach (
            var f in WorldViews(
                film,
                "career-magic",
                73,
                "skillJob",
                "skillMana",
                "skillHelp",
                "useStrongBlow",
                "useFireball",
                "cancelSkills"
            )
        )
            yield return f;
        if (!film)
        {
            foreach (var f in Act("cancelSkills"))
                yield return f;
            // Only learned techniques are listed: the inherited Strong Blow and Fireball.
            if (
                charged != screen.CurrentMp
                || arena.Charge != Duel.StrongBlowCharges
                || arena.Active
                || doc.rootVisualElement.Q("useBlizzard") != null
            )
                throw new Exception("Preview paid MP or listed an unlearned skill");
            foreach (var f in Act("strongBlow"))
                yield return f;
        }
        Press("useFireball");
        yield return null;
        if (arena.Action.Skill != JobSkill.Fireball)
            throw new Exception("Post-transfer spell missing");
        bool saw = false;
        while (arena.Active)
        {
            if (!saw && arena.Time >= .9f)
            {
                Capture("career-cast");
                if (!arena.Casting)
                    throw new Exception("Spell used the weapon charge");
                saw = true;
            }
            yield return null;
        }
        if (!saw || !MP.StartsWith((charged - JobSkill.Fireball.ManaCost(screen.Player)) + " /"))
            throw new Exception("Incorrect magic MP debit " + MP);
        for (int i = 0; i < (film ? 65 : 6); i++)
            yield return null;
        if (film)
        {
            recorder.Dispose();
            recorder = null;
        }
        Debug.Log(
            "Career screen checks passed: mine, Lv.50 at job rank 1, five destinations, confirmation, equipped Mage, first cast"
        );
    }
}
