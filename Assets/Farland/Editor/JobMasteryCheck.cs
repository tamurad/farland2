using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    static void CheckRankPurchases()
    {
        foreach (Job job in Enum.GetValues(typeof(Job)))
        {
            var abilities = JobAbility.All.Where(a => a.Profession == job).ToList();
            var bits = new HashSet<int>();
            foreach (var a in abilities)
            {
                int bit = JobAbility.MaskOf(job, new[] { a.Id });
                if (
                    bit <= 0
                    || !bits.Add(bit)
                    || a != JobAbility.Find(a.Id)
                    || a != a.Root.AtLevel(a.Level)
                )
                    throw new Exception("Ability slot collision " + a.Id);
                if (a.Level == 1)
                    continue;
                if (
                    a.Previous?.Next != a
                    || a.Previous.Level != a.Level - 1
                    || a.Previous.Profession != job
                    || a.Previous.Skill?.Move != a.Skill?.Move
                    || a.Previous.Bonus > a.Bonus
                    || a.Previous.Skill?.Power >= a.Skill?.Power
                    || new JobProgress(job, 30000, bit).Has(a)
                    || new JobProgress(job, 30000, 0).TryLearn(a.Id, out _)
                )
                    throw new Exception("Broken prerequisite " + a.Id);
            }
            for (int i = 0; i < JobRank.All.Count; i++)
            {
                var progress = new JobProgress(job, JobRank.All[i].RequiredPoints, 0);
                var player = new PlayerStats(job, 0, progress);
                if (
                    player.MainAbility.Level != i + 1
                    || progress.Has(player.MainAbility)
                    || player.SubAbility != null
                    || player.MainAbility.Profession != job
                    || player.BattleExperience(100) != (job == Job.Apprentice ? 105 + i * 5 : 100)
                )
                    throw new Exception("Main rank mismatch " + job + " " + i);
            }
        }
        // A Lv.5 mage can still be using Lv.1 fire. Check every skill and
        // passive rank together, including Concentration as a non-mage sub.
        foreach (var entry in JobAbility.All)
        {
            if (entry.Skill is not { } move || entry.Profession == Job.Apprentice)
                continue;
            foreach (var rank in JobRank.All)
            foreach (int mp in new[] { 50, 51, 60, 103, 250, 799, 800, 2499, 2500 })
            {
                var origin = new UnitStats(160, mp, 30, 20, 24, 33, 24, 18);
                var stage = new JobProgress(entry.Profession, rank.RequiredPoints, 0);
                var player = new PlayerStats(
                    entry.Profession,
                    0,
                    stage,
                    levelOne: origin,
                    caps: Drill.Highest,
                    subAbility: JobAbility.Concentration.AtLevel(stage.Level)
                );
                int cost = move.ManaCost(player);
                if (move.Move == Move.Focus ? cost != 0 : cost <= 0 || mp / cost is < 2 or > 4)
                    throw new Exception($"Invalid MP budget {entry.Name} / {mp} / {cost}");
                if (
                    move.Move is Move.PowerAttack or Move.Blizzard or Move.PoisonBlade
                    && mp / cost > 3
                )
                    throw new Exception("Heavy attack too cheap: " + entry.Name);
                if (
                    move == JobSkill.StrongBlow && cost != mp / 4
                    || move.Move == Move.PowerAttack && cost >= mp * move.ManaPercent / 100
                )
                    throw new Exception("Wrong skill discounted: " + entry.Name);
            }
        }
        var p = new JobProgress(Job.Warrior, 14999, 0);
        foreach (int id in new[] { 19, 2019, 3019, 4019 })
            if (!p.TryLearn(id, out p))
                throw new Exception("Cannot buy previous ranks");
        if (
            p.TryLearn(5019, out _)
            || !p.Win().TryLearn(5019, out var final)
            || final.Spent != 2100
            || final.Level != 5
        )
            throw new Exception("Job level or mastery charge is wrong");
        var starter = new PlayerStats(
            Job.Apprentice,
            9899,
            new JobProgress(Job.Apprentice, 15000, 0)
        );
        if (starter.BattleExperience(100) != 1 || starter.Gain(1).BattleExperience(100) != 0)
            throw new Exception("XP exceeded cap");
        var thief = new PlayerStats(Job.Thief, 0, new JobProgress(Job.Thief, 15000, 0));
        if (Enumerable.Range(1, 500).Any(seed => new Duel(thief, seed: seed).RivalOpens))
            throw new Exception("Absolute initiative did not open");
    }

    // Export different ranks of one line at a time. Each case includes a
    // secondary passive and resolves a full sequence, including enemy turns.
    static void ExportMastery()
    {
        using var output = File.CreateText("Logs/mastery.tsv");
        int cases = 0;
        var foe = Opponent.Find(Species.CrystalWyrm);
        var start = new UnitStats(440, 200, 52, 32, 20, 70, 55, 13);
        foreach (var root in JobAbility.Roots.Where(a => a.Technique && a.Next != null))
            for (int rank = 1; rank <= 5; rank++)
            {
                var skill = root.AtLevel(rank).Skill;
                var job = root.Profession;
                var line = JobAbility.All.Where(a => a.Root == root && a.Level <= rank).ToList();
                var ids = line.Select(a => a.Id).ToArray();
                int earned = Math.Max(JobRank.All[rank - 1].RequiredPoints, line.Sum(a => a.Cost));
                var training = new JobProgress(job, earned, JobAbility.MaskOf(job, ids));
                foreach (
                    var second in new[]
                    {
                        JobAbility.Parry,
                        JobAbility.Dodge,
                        JobAbility.Prayer,
                        JobAbility.Counter,
                        JobAbility.FirstStrike,
                        JobAbility.Regen,
                        JobAbility.Concentration,
                        JobAbility.Experience,
                    }
                )
                {
                    if (second == JobAbility.MainOf(job))
                        continue;
                    var sub = second.AtLevel(rank) ?? second;
                    var player = new PlayerStats(
                        job,
                        0,
                        training,
                        Element.Neutral,
                        start,
                        new JobProgress(Job.Apprentice, 110, 16),
                        subAbility: sub
                    );
                    if (
                        player.Techniques.Count != 2
                        || player.Techniques[1] != skill
                        || player.SubAbility != sub
                        || player.Effect(second) != sub.Bonus
                        || player.Training.Spent != line.Sum(a => a.Cost)
                    )
                        throw new Exception("Active ability mismatch " + skill.Name);
                    foreach (var weapon in new[] { ItemId.ShortSword, ItemId.SpringStaff })
                    foreach (var seed in new[] { 1, 2, 3, 4, 17, 115 })
                    {
                        var duel = new Duel(player, new Loadout(weapon), foe, seed, 320, 150);
                        if (duel.RivalOpens)
                            duel.Open();
                        if (!duel.CanUse(skill.Move))
                            throw new Exception("Locked " + skill.Name);
                        var strikes = duel.Resolve(skill.Move);
                        if (strikes[0].Skill != skill)
                            throw new Exception("Wrong move rank " + skill.Name);
                        string moves = MasterExport.Code(skill.Move);
                        for (int turn = 0; turn < 3 && !duel.Finished; turn++)
                        {
                            duel.Resolve(Move.Slash);
                            moves += "S";
                        }
                        string result =
                            Verdict(duel, "")
                            + $":{duel.Charge}:{duel.GuardTurns}:{duel.BreakTurns}:{duel.PoisonTurns}";
                        output.WriteLine(
                            $"{(int)job}\t{earned}\t{{{string.Join(",", ids)}}}\t{sub.Id}\t{(int)weapon}\t{(int)foe.Kind}\t{seed}\t{moves}\t{result}"
                        );
                        cases++;
                    }
                }
            }
        Debug.Log($"Mastery replay cases: {cases}");
    }

    static IEnumerable CheckMastery()
    {
        CheckRankPurchases();
        WithFullRules(ExportMastery);
        var root = doc.rootVisualElement;
        IEnumerable Tap(string id)
        {
            var scroll = root.Q<ScrollView>("statusScroll");
            var btn = root.Q<Button>(id);
            if (scroll != null && btn != null && scroll.Contains(btn))
            {
                scroll.ScrollTo(btn);
                for (int i = 0; i < 5; i++)
                    yield return null;
            }
            Press(id);
            for (int i = 0; i < 6; i++)
                yield return null;
        }
        // Old characters cannot change back to Apprentice. Their unused
        // apprentice points can still be spent on the same XP progression.
        var old = TownInventory.Restore(CareerSave(4900, 600));
        if (!old.TryChangeJob(Job.Warrior))
            throw new Exception("Cannot change job");
        foreach (var f in ReloadFromSnapshot(JsonUtility.ToJson(old)))
            yield return f;
        foreach (var id in new[] { "heroPortrait", "abilitySlots", "learnApprenticeExp" })
        foreach (var f in Tap(id))
            yield return f;
        foreach (var f in WorldViews(false, "mastery-former", 0, "back", "removeSub", "setSub"))
            yield return f;
        foreach (var id in new[] { "setSub", "setSub", "learnApprenticeExp", "setSub" })
        foreach (var f in Tap(id))
            yield return f;
        if (
            screen.Player.ExperienceBonus != 10
            || screen.Player.Foundation.Available != 440
            || screen.Player.Training.Available != 0
            || screen.ReplayInventory.TryLearn(6)
        )
            throw new Exception("The wrong profession funded XP");
        Capture("mastery-former-sub");

        var bag = TownInventory.Restore(CareerSave(4900, 15000));
        if (
            !bag.TryLearn(7)
            || !bag.TryLearn(2007)
            || !bag.TryLearn(3007)
            || !bag.TryLearn(4007)
            || !bag.TryLearn(5007)
            || bag.TryEquipSub(7)
            || bag.Stats.ExperienceBonus != 25
            || !bag.TryLearn(6)
            || bag.EquippedSub != JobAbility.Parry
            || !bag.TryChangeJob(Job.Mage)
            || bag.Stats.ExperienceBonus != 0
            || bag.Stats.ManaDiscount != 15
            || bag.TryEquipSub(36)
            || bag.TryEquipSub(35)
            || bag.TryEquipSub(-1)
        )
            throw new Exception("Equipped a locked ability");
        JsonUtility.FromJsonOverwrite(
            "{\"training\":[{\"job\":0,\"earned\":15000,\"learned\":"
                + bag.Training(Job.Apprentice).Learned
                + ",\"recordedCosts\":true},{\"job\":3,\"earned\":15000,\"recordedCosts\":true}]}",
            bag
        );
        foreach (var f in ReloadFromSnapshot(JsonUtility.ToJson(bag)))
            yield return f;
        foreach (var id in new[] { "heroPortrait", "abilities", "mastery5", "ability5036" })
        foreach (var f in Tap(id))
            yield return f;
        if (
            root.Q<Button>("learn").enabledSelf
            || !root.Q<Label>("jobNote").text.Contains("メガファイア")
            || screen.Player.ManaDiscount != 40
            || screen.ReplayInventory.TryLearn(5036)
        )
            throw new Exception("Purchased beyond previous tier");
        foreach (var f in WorldViews(false, "mastery-locked", 0, "learn", "jobNote", "mastery5"))
            yield return f;
        for (int rank = 1; rank <= 5; rank++)
        {
            var a = JobAbility.Find(36).AtLevel(rank);
            foreach (var id in new[] { "mastery" + rank, "ability" + a.Id, "learn" })
            foreach (var f in Tap(id))
                yield return f;
            if (
                !screen.Player.Training.Has(a)
                || root.Q<Button>("learn").enabledSelf
                || screen.Player.Techniques.Count != (rank == 1 ? 2 : 3)
                || screen.Player.Techniques[1] != a.Skill
                || !screen.ReplayInventory.TryLearn(JobAbility.Find(37).AtLevel(rank).Id)
            )
                throw new Exception("Wrong active spell or duplicate after " + a.Name);
        }
        if (screen.Player.Training.Available != 10800)
            throw new Exception("Spent incorrect mastery");
        foreach (var f in Tap("mastery5"))
            yield return f;
        foreach (var f in Tap("mastery4"))
            yield return f;
        foreach (var f in WorldViews(false, "mastery-book", 0, "learn", "jobNote", "mastery4"))
            yield return f;
        foreach (var f in Tap("abilitySlots"))
            yield return f;
        foreach (var f in WorldViews(false, "mastery-subs", 0, "back", "setSub", "removeSub"))
            yield return f;
        foreach (var id in new[] { "sub5007", "setSub" })
        foreach (var f in Tap(id))
            yield return f;
        if (
            screen.Player.ParryRate != 0
            || screen.Player.ExperienceBonus != 25
            || root.Q<Button>("setSub").enabledSelf
            || screen.Player.ManaDiscount != 40
        )
            throw new Exception("Sub switch failed");
        Capture("mastery-equipped");
        foreach (var f in Tap("removeSub"))
            yield return f;
        if (screen.Player.SubAbility != null || screen.Player.ExperienceBonus != 0)
            throw new Exception("Sub removal retained effect");
        foreach (var id in new[] { "setSub", "back", "back" })
        foreach (var f in Tap(id))
            yield return f;
        foreach (var f in WorldViews(false, "mastery-status", 0, "back", "changeJob", "abilities"))
            yield return f;
        foreach (var f in ReloadFromSnapshot(TownInventory.TestSnapshot))
            yield return f;
        if (screen.Player.ExperienceBonus != 25 || screen.Player.Techniques[2].Name != "大氷河")
            throw new Exception("Sub or learned spell lost on reload");
        // Pick a landed spell, regardless of the transfer roll.
        var map = TownLayout.Load(screen.CurrentTown);
        screen.ReplaySeed = Enumerable
            .Range(1, 50)
            .First(seed =>
            {
                var test = new Duel(
                    screen.Player,
                    screen.Equipment,
                    map.field.Encounter(seed),
                    seed
                );
                test.Resolve(Move.Fireball);
                return test.Rival == 0;
            });
        foreach (var id in new[] { "depart", "grassland", "strongBlow" })
        foreach (var f in Tap(id))
            yield return f;
        foreach (
            var f in WorldViews(
                false,
                "mastery-battle",
                0,
                "useFireball",
                "useBlizzard",
                "cancelSkills"
            )
        )
            yield return f;
        if (
            root.Q<Button>("useFireball").Q<Label>("skillTitle").text != "極大爆炎"
            || root.Query<Button>(className: "skillRow").ToList().Count != 3
        )
            throw new Exception("Displayed more than the highest tier");
        int mana = screen.CurrentMp - screen.Player.Techniques[1].ManaCost(screen.Player);
        Press("useFireball");
        yield return null;
        if (arena.Action.Skill?.Power != 310)
            throw new Exception("Battle cast a lower spell");
        for (int n = 0; n < 10; n++)
            yield return null;
        Capture("mastery-fire");
        while (arena.Active)
            yield return null;
        for (int n = 0; n < 14; n++)
            yield return null;
        if (screen.Player.Experience != 13 || screen.CurrentMp != mana)
            throw new Exception(
                $"Ranked spell / portable EXP mismatch {Rival} {MP} {screen.Player.Experience} {screen.CurrentMp} / {mana}"
            );
        Capture("mastery-win");

        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-withEncounterFixtures") >= 0)
            foreach (var f in CheckMasteryReceipts())
                yield return f;
        Debug.Log(
            "Mastery passed: five native ranks, prerequisites, stronger spell, switching, reload and portable XP"
        );
    }

    [Serializable]
    sealed class MasteryFixture
    {
        public string before,
            bought,
            middle,
            equipped,
            after,
            renewed,
            trained;
    }

    static IEnumerable CheckMasteryReceipts()
    {
        var sample = JsonUtility.FromJson<MasteryFixture>(File.ReadAllText("Logs/mastery.json"));
        var state = JsonUtility.FromJson<CloudState>(sample.before);
        foreach (var f in ReloadFromSnapshot(JsonUtility.ToJson(TownInventory.FromCloud(state))))
            yield return f;
        int calls = 0,
            loads = 0;
        string Transport(string path, string body)
        {
            if (path == "rest/v1/rpc/load")
            {
                loads++;
                return calls == 1 ? sample.middle
                    : calls == 2 ? sample.after
                    : sample.trained;
            }
            if (
                path == "rest/v1/rpc/learn"
                && calls == 0
                && body.Contains("\"ability_id\":3019")
                && body.Contains("\"rev\":12")
                && !body.Contains("cost")
            )
            {
                calls++;
                return sample.bought;
            }
            if (
                path == "rest/v1/rpc/equip_sub"
                && calls == 1
                && body.Contains("\"ability_id\":6")
                && body.Contains("\"rev\":13")
                && !body.Contains("bonus")
            )
            {
                calls++;
                return sample.equipped;
            }
            if (
                path == "rest/v1/rpc/change_job"
                && calls == 2
                && body.Contains("\"target\":1")
                && body.Contains("\"rev\":14")
                && !body.Contains("bonus")
                && !body.Contains("level")
            )
            {
                calls++;
                return sample.renewed;
            }
            throw new Exception("Unexpected mastery RPC " + path + " " + body);
        }

        var session = CloudSession.BeginReplay(state, Transport);
        try
        {
            screen.AttachReplay(session);
            var bag = screen.ReplayInventory;
            if (
                bag.Stats.ExperienceBonus != 10
                || bag.Stats.MainAbility.Bonus != 35
                || !bag.TryLearn(3019)
            )
                throw new Exception("Authoritative rank missing");
            for (int i = 0; i < 40 && (loads < 1 || session.Busy); i++)
                yield return null;
            if (bag.Stats.Training.Available != 14099 || !bag.TryEquipSub(6))
                throw new Exception("Cloud purchase failed " + bag.Stats.Training.Available);
            for (int i = 0; i < 40 && (loads < 2 || session.Busy); i++)
                yield return null;
            if (
                session.Busy
                || loads != 2
                || calls != 2
                || screen.Player.ExperienceBonus != 0
                || screen.Player.ParryRate != 5
                || screen.Player.Techniques[1].Name != "旋風斬り"
                || bag.Fingerprint()
                    != TownInventory
                        .FromCloud(JsonUtility.FromJson<CloudState>(sample.after))
                        .Fingerprint()
            )
                throw new Exception($"Cloud mastery reload diverged {calls} / {loads}");

            // Retrain a Lv.4 warrior with an actual PostgreSQL receipt. The same
            // destination must work even when the profession ID does not change.
            var ui = doc.rootVisualElement;
            foreach (
                string action in new[]
                {
                    "heroPortrait",
                    "changeJob",
                    "job1",
                    "chooseJob",
                    "confirmJob",
                }
            )
            {
                Press(action);
                for (int f = 0; f < 5; f++)
                    yield return null;
            }
            for (int f = 0; f < 40 && (loads < 3 || session.Busy); f++)
                yield return null;
            var trained = TownInventory.FromCloud(JsonUtility.FromJson<CloudState>(sample.trained));
            var hpRow = ui.Q("careerStat0");
            if (
                calls != 3
                || loads != 3
                || session.Busy
                || screen.Player.Level != 1
                || hpRow?.Q<Label>("careerBonus").text != "+365"
                || hpRow.Q<Label>("careerAfter").text != trained.CurrentHp.ToString()
                || screen.ReplayInventory.Fingerprint() != trained.Fingerprint()
            )
                throw new Exception($"Retraining receipt or totals diverged {calls} / {loads}");
            Capture("mastery-transfer");
        }
        finally
        {
            session.EndReplay();
        }
    }
}
