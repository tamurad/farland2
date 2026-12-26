using System;
using System.Collections;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    static PlayerStats Trained(int xp = 0) =>
        new(Job.Apprentice, xp, new JobProgress(Job.Apprentice, 10, 16));

    static void CheckDoubleBlow()
    {
        var trainee = Trained();
        var target = new Opponent(
            Species.Pursuer,
            "標的",
            "",
            Element.Fire,
            5,
            new UnitStats(500, 30, 27, 3, 12, 31, 3, 10),
            0,
            0,
            mechanic: "still"
        );
        int landed = 0,
            pairs = 0,
            critical = 0,
            missed = 0;
        var sword = new Loadout();
        for (int seed = 1; seed <= 50000; seed++)
        {
            var duel = new Duel(trainee, sword, target, seed);
            var hits = duel.Resolve(Move.StrongBlow);
            var first = hits[0];
            if (duel.Charge != 0 || duel.Mana != 38 || duel.Turn != 2)
                throw new Exception("Strong Blow must spend one charge, one action and 12 MP");
            if (first.Damage == 0)
                missed++;
            else
                landed++;
            if (seed == 117 && !first.IsDoubleBlow || seed == 276 && first.IsDoubleBlow)
                throw new Exception("Roll 19 must branch and roll 20 must stay single");
            if (!first.IsDoubleBlow)
            {
                if (hits.Count != 1)
                    throw new Exception("Unexpected extra hit on a single Strong Blow");
                continue;
            }
            var last = hits[1];
            if (
                first.Damage <= 0
                || hits.Count != 2
                || first.Trigger != Trigger.DoubleBlow
                || last.Trigger != Trigger.DoubleBlowFinish
                || first.Critical != last.Critical
                || first.Damage != last.Damage
                || first.Debuff != DebuffResult.None
                || first.After != last.Before
                || duel.Rival != target.MaxHp - 2 * first.Damage
            )
                throw new Exception("Double Blow lost its shared roll or debuff timing");
            pairs++;
            if (last.Critical)
                critical++;
        }
        if (
            missed == 0
            || critical == 0
            || JobSkill.DoubleBlowRate != 20
            || pairs * 100 < landed * 19
            || pairs * 100 > landed * 21
        )
            throw new Exception($"Unexpected double blow frequency {pairs}/{landed}");

        // Check all weapon families and a transferred skill on every advanced job.
        foreach (Job job in Enum.GetValues(typeof(Job)))
        {
            var stats =
                job == Job.Apprentice
                    ? trainee
                    : new PlayerStats(job, 0, foundation: trainee.Training);
            foreach (WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))
            {
                var gear = new Loadout(Gear.Starter(kind));
                var skill = new Duel(stats, gear, target, 10).Resolve(Move.StrongBlow);
                var slash = new Duel(stats, gear, target, 10).Resolve(Move.Slash);
                if (
                    skill.Count != 2
                    || !skill[1].IsDoubleBlow
                    || slash.Count != 1
                    || slash[0].IsDoubleBlow
                )
                    throw new Exception($"Invalid branch on {job} / {kind}");
            }
        }
        Debug.Log(
            $"Double blow checks passed: {pairs}/{landed} landed, {missed} misses, {critical} critical pairs"
        );
    }

    static void CheckCombatAbilities()
    {
        var locked = new Duel(seed: 16);
        locked.Resolve(Move.Slash);
        locked.Resolve(Move.Slash);
        if (locked.CanStrongBlow || locked.Charge != 0)
            throw new Exception("Unlearned skill charged");
        try
        {
            locked.Resolve(Move.StrongBlow);
            throw new Exception("Unlearned skill bypassed command lock");
        }
        catch (InvalidOperationException) { }
        if (locked.Mana != 50 || locked.Turn != 3)
            throw new Exception("Invalid skill spent a resource");

        var passive = new JobProgress(Job.Apprentice, 100, 32);
        if (passive.KnowsStrongBlow || passive.ParryRate != 5 || passive.Available != 0)
            throw new Exception("Abilities must be independent");
        var guarding = new PlayerStats(Job.Apprentice, 0, passive, subAbility: JobAbility.Parry);
        int hits = 0,
            blocked = 0,
            heavy = 0,
            fleeing = 0;
        for (int seed = 1; seed <= 210000; seed++)
        {
            var d = new Duel(guarding, seed: seed);
            if (d.RivalOpens)
                continue;
            var h = d.Resolve(Move.Slash)[1];
            if (h.Parried || h.Damage > 0)
                hits++;
            if (h.Parried)
            {
                blocked++;
                CheckParry(h);
            }
            d.Resolve(Move.Slash);
            if (d.Finished)
                continue;
            bool flee = seed % 2 != 0;
            int mana = d.RivalMana;
            var turn = d.Resolve(flee ? Move.Flee : Move.Slash);
            if (turn.Count == 0 || !turn[turn.Count - 1].Parried)
                continue;
            var counter = turn[turn.Count - 1];
            CheckParry(counter);
            if (
                !counter.Heavy
                || d.HeroWeakenTurns != 0
                || d.RivalMana != mana - Duel.EnemySkillCost
            )
                throw new Exception("Blocked skill applied debuff or refunded enemy MP");
            if (flee)
                fleeing++;
            else
                heavy++;
        }
        if (
            hits < 80000
            || blocked * 1000 < hits * 47
            || blocked * 1000 > hits * 53
            || heavy == 0
            || fleeing == 0
        )
            throw new Exception($"Parry probability or counter coverage failed {blocked} / {hits}");
        Debug.Log(
            $"Parry checks passed: {blocked} of {hits} hits, heavy {heavy}, failed escape {fleeing}"
        );

        static void CheckParry(Strike h)
        {
            if (
                !h.Enemy
                || h.Critical
                || h.Damage != 0
                || h.Before != h.After
                || h.Debuff != DebuffResult.None
            )
                throw new Exception("Incomplete parry");
        }
    }

    static (int level, int remaining, float percent) ExpectedJobRank(int points) =>
        points < 100 ? (1, 100 - points, points)
        : points < 500 ? (2, 500 - points, 100f * (points - 100) / 400)
        : points < 3000 ? (3, 3000 - points, 100f * (points - 500) / 2500)
        : points < 15000 ? (4, 15000 - points, 100f * (points - 3000) / 12000)
        : (5, 0, 100f);

    static void CheckJobRanks()
    {
        foreach (Job job in Enum.GetValues(typeof(Job)))
        {
            string previous = null;
            foreach (
                int points in new[]
                {
                    0,
                    99,
                    100,
                    499,
                    500,
                    1000,
                    1500,
                    2999,
                    3000,
                    9999,
                    14999,
                    15000,
                    15001,
                    int.MaxValue,
                }
            )
            {
                var training = new JobProgress(job, points, 0);
                var expected = ExpectedJobRank(points);
                var paid = training.Pay(points);
                var player = new PlayerStats(job, 0, paid);
                if (
                    training.Level != expected.level
                    || training.IsMaxLevel != (expected.level == 5)
                    || training.ToNext != expected.remaining
                    || paid.Level != training.Level
                    || paid.ToNext != training.ToNext
                    || paid.Available != 0
                    || paid.Name != training.Name
                    || player.JobName != training.Name
                    || string.IsNullOrEmpty(player.JobName)
                    || job == Job.Apprentice && player.JobName != "見習い戦士"
                    || job != Job.Apprentice
                        && previous == player.JobName
                        && points is 100 or 500 or 3000 or 15000
                    || points > 0
                        && new JobProgress(job, points - 1, 0).Win().Level != expected.level
                    || points == int.MaxValue && paid.Win(2).Earned != int.MaxValue
                )
                    throw new Exception($"Incorrect rank or title for {job} at {points} PT");
                previous = player.JobName;
            }
        }
        var jump = new JobProgress(Job.Warrior, 499, 0).Win(2);
        if (jump.Level != 3 || jump.Name != "剣豪" || jump.ToNext != 2499)
            throw new Exception("Promotion must keep excess PT from a multi-point victory");
    }

    static void CheckTraining()
    {
        CheckCombatAbilities();
        CheckDoubleBlow();
        CheckJobRanks();
        if (
            JobAbility.StrongBlow.Cost != 10
            || JobAbility.Parry.Cost != 100
            || new JobProgress(Job.Apprentice, 9, 16).KnowsStrongBlow
            || new JobProgress(Job.Apprentice, 99, 32).ParryRate != 0
            || new JobProgress(Job.Apprentice, 99, 0).TryLearn(6, out _)
            || !new JobProgress(Job.Apprentice, 100, 0).TryLearn(6, out var justParry)
            || justParry.Available != 0
            || justParry.ParryRate != 5
            || justParry.Level != 2
        )
            throw new Exception("Incorrect apprentice ability prices");
        var recent = TownInventory.Restore(
            "{\"training\":[{\"job\":0,\"earned\":15,\"learned\":16,\"recordedCosts\":true}]}"
        );
        var adjusted = TownInventory.Restore(JsonUtility.ToJson(recent)).Stats.Training;
        if (!adjusted.KnowsStrongBlow || adjusted.Available != 5 || adjusted.Earned != 15)
            throw new Exception("Current purchases did not reflect the 10 PT price after reload");
        var earlier = TownInventory.Restore(
            "{\"training\":[{\"job\":0,\"earned\":101,\"learned\":16}]}"
        );
        if (
            !earlier.Stats.Training.KnowsStrongBlow
            || earlier.Stats.Training.Available != 100
            || !earlier.TryLearn(6)
        )
            throw new Exception("Earlier Strong Blow purchase was lost or charged twice");
        var mixed = TownInventory.Restore(JsonUtility.ToJson(earlier)).Stats.Training.Win();
        if (
            !mixed.KnowsStrongBlow
            || mixed.ParryRate != 5
            || mixed.Available != 1
            || mixed.Level != 2
        )
            throw new Exception("Earlier and current prices did not survive reload and victory");
        var both = TownInventory
            .Restore("{\"training\":[{\"job\":0,\"earned\":10,\"learned\":48}]}")
            .Stats.Training;
        if (!both.KnowsStrongBlow || both.ParryRate != 5 || both.Available != 0)
            throw new Exception("Earlier apprentice purchases did not survive migration");
        var bag = TownInventory.Restore("{\"experience\":9900,\"gold\":0}");
        if (
            bag.Stats.Training.Level != 1
            || bag.Stats.Training.Available != 0
            || bag.TryLearn(JobAbility.StrongBlow.Id)
        )
            throw new Exception("Legacy save or empty balance");
        Duel first = null;
        for (int i = 1; i <= 200; i++)
        {
            var battle = new Duel(bag.Stats, bag.Equipment, Opponent.Find(Species.Slime), 2);
            while (!battle.Finished)
                battle.Resolve(Move.Slash);
            first ??= battle;
            bag.RecordResult(battle);
            bag.RecordResult(first);
            bag.RecordResult(battle);
            if (
                (i == 9 && bag.TryLearn(JobAbility.StrongBlow.Id))
                || (i == 109 && bag.TryLearn(JobAbility.Parry.Id))
            )
                throw new Exception("Ability granted one victory too early");
            if (
                i == 10
                && (
                    !bag.TryLearn(JobAbility.StrongBlow.Id)
                    || bag.TryLearn(JobAbility.StrongBlow.Id)
                    || bag.TryLearn(JobAbility.Parry.Id)
                )
            )
                throw new Exception("Ability cost or duplicate");
            if (
                i == 110
                && (
                    bag.TryLearn(11)
                    || bag.TryLearn(-1)
                    || bag.TryLearn(4)
                    || !bag.TryLearn(JobAbility.Parry.Id)
                    || bag.TryLearn(3)
                )
            )
                throw new Exception("Abilities must be learned only for the current profession");
            bag = TownInventory.Restore(JsonUtility.ToJson(bag));
            var t = bag.Stats.Training;
            if (
                t.Earned != i
                || t.Level != ExpectedJobRank(i).level
                || t.ToNext != ExpectedJobRank(i).remaining
                || t.Available
                    != i
                        - (
                            i >= 110 ? 110
                            : i >= 10 ? 10
                            : 0
                        )
                || !bag.Stats.IsMaxLevel
            )
                throw new Exception("Job level or balance mismatch after " + i + " victories");
        }

        bool lost = false,
            escaped = false;
        for (int seed = 1; seed <= 100 && !(lost && escaped); seed++)
        {
            var battle = new Duel(
                default,
                new Loadout(),
                Opponent.Pursuer(Element.Fire, 12, 10),
                seed,
                1
            );
            while (!battle.Finished)
                battle.Resolve(Move.Flee);
            bag.RecordResult(battle);
            lost |= battle.Hero == 0;
            escaped |= battle.Escaped;
        }
        if (
            !lost
            || !escaped
            || bag.Stats.Training.Earned != 200
            || bag.Stats.Training.Available != 90
        )
            throw new Exception("Flee or defeat awarded job points");

        foreach (Job job in Enum.GetValues(typeof(Job)))
        {
            int required = 0;
            foreach (var a in JobAbility.All)
                if (a.Profession == job)
                    required += a.Cost;
            int budget = Math.Max(required, 15000);
            var p = new JobProgress(job, budget, 0);
            foreach (var a in JobAbility.All)
            {
                if (a.Profession != job)
                    continue;
                if (
                    !p.TryLearn(a.Id, out var next)
                    || next.Available != p.Available - a.Cost
                    || next.Level != p.Level
                    || next.TryLearn(a.Id, out _)
                )
                    throw new Exception("Invalid ability " + a.Id);
                p = next;
            }
            var after = new PlayerStats(job, 0, p).Gain(100);
            var before = new PlayerStats(job, 100);
            if (
                p.Available != budget - required
                // Every job sells Strong Blow: the apprentice its own, the others a copy.
                || !p.KnowsStrongBlow
                || p.ParryRate != (job == Job.Apprentice ? 5 : 0)
                // Owning Prayer without equipping it must not change natural stats.
                || after.Attack != before.Attack
                || after.Defense != before.Defense
                || after.Mystery != before.Mystery
                || after.Speed != before.Speed
                || after.Faith != before.Faith
                || after.Intelligence != before.Intelligence
            )
                throw new Exception("Progression lost job passives: " + job);
        }
        var isolated = TownInventory.Restore(
            "{\"profession\":1,\"training\":[{\"job\":0,\"earned\":205,\"learned\":15},{\"job\":1,\"earned\":10,\"learned\":-1}]}"
        );
        if (
            isolated.Stats.Training.Earned != 10
            || isolated.Stats.Training.Level != 1
            || isolated.Stats.Training.Available != 0
            // Only the 10 PT Strong Blow copy (slot 10) fits; retired slots 1-4 stay empty.
            || isolated.Stats.Training.Learned != 1 << 9
            || isolated.Training(Job.Apprentice).Available != 205
            || isolated.Training(Job.Apprentice).Learned != 0
            || isolated.Training(Job.Apprentice).Level != 2
            || isolated.Training(Job.Mage).Earned != 0
        )
            throw new Exception("Mixed or invalid saved job data");
        // An advanced job learns only after Strong Blow, the skill of the job below.
        // Without the apprentice's, it buys its own copy first.
        var late = TownInventory.Restore(
            "{\"profession\":1,\"training\":[{\"job\":0,\"earned\":100,\"learned\":32,\"recordedCosts\":true},{\"job\":1,\"earned\":310,\"recordedCosts\":true}]}"
        );
        if (
            late.Stats.KnowsStrongBlow
            || late.Stats.ParryRate != 0
            || !late.TryEquipSub(JobAbility.Parry.Id)
            || late.Stats.ParryRate != JobAbility.Parry.Bonus
            || late.TryLearn(JobAbility.Counter.Id)
            || late.TryLearn(17)
            || !late.TryLearn(105)
            || late.TryLearn(105)
            || !late.Stats.KnowsStrongBlow
            || !late.TryLearn(JobAbility.Counter.Id)
            || late.Stats.Training.Available != 0
            || late.TryLearn(17)
            || late.TryLearn(JobAbility.StrongBlow.Id)
        )
            throw new Exception("Strong Blow must gate an advanced job's purchases");
        var inherited = TownInventory.Restore(
            "{\"profession\":2,\"training\":[{\"job\":0,\"earned\":110,\"learned\":48,\"recordedCosts\":true},{\"job\":2,\"earned\":100,\"recordedCosts\":true}]}"
        );
        if (
            !inherited.Stats.KnowsStrongBlow
            || inherited.Stats.Techniques.Count != 1
            || inherited.TryLearn(205)
            || !inherited.TryLearn(27)
            || !inherited.Stats.Knows(JobSkill.WeakPoint)
            || inherited.Stats.Techniques.Count != 2
            || new Duel(inherited.Stats).Skills.Count != 2
        )
            throw new Exception("Inherited Strong Blow or bought thief skill failed");
        Debug.Log(
            $"Training checks passed: 200 wins at EXP cap, {JobAbility.All.Count} abilities and skills, 5 jobs, spend, reload, duplicates, Strong Blow prerequisite, escape and defeat"
        );
    }

    static IEnumerable CheckJobScreen(bool film)
    {
        var root = doc.rootVisualElement;
        string Value(string id) => root.Q<Label>(id).text;
        screen.ReplaySeed = 2;
        const int total = 110;
        bool first = true;
        for (int win = 1; win <= total; win++)
        {
            if (first)
            {
                Press("depart");
                yield return null;
            }
            Press(first ? "grassland" : "continue");
            yield return null;
            first = false;
            if (film && (win == 100 || win == total))
            {
                recorder ??= new ReplayCapture("Logs/jobs-replay");
                recorder.Paused = false;
                for (int i = 0; i < 48; i++)
                    yield return null;
            }
            if (win == 2)
                Capture("job-round-2");
            if (win == 1 || win == 100 || win == total)
            {
                CheckBattleExperience();
                if (
                    arena.Charge != 0
                    || root.Q<Button>("strongBlow").enabledSelf
                    || !root.Q<Button>("strongBlow").text.Contains("未習得")
                    || root.Q("gauge").resolvedStyle.visibility != Visibility.Hidden
                )
                    throw new Exception("Locked technique visible or usable");
                screen.SendMessage("Play", Move.StrongBlow);
                yield return null;
                if (arena.Active)
                    throw new Exception("Forced skill before learning");
                Capture(win == 1 ? "job-locked" : "job-round-" + win);
            }
            for (int turn = 0; turn < 5 && !Rival.StartsWith("0 /"); turn++)
            {
                if (HP.StartsWith("0 /"))
                    throw new Exception($"Defeat at {win} turn {turn}");
                Press("slash");
                yield return null;
                if (film && (win == 100 || win == total))
                {
                    while (arena.Active)
                        yield return null;
                    for (int i = 0; i < 20; i++)
                        yield return null;
                }
                else
                {
                    Press("next");
                    yield return null;
                }
                if (arena.Charge != 0)
                    throw new Exception("Charge before learning");
            }
            if (
                screen.Player.Training.Earned != win
                || screen.Player.Training.Level != ExpectedJobRank(win).level
                || Value("rewardJob") != "ジョブPT +1"
            )
                throw new Exception($"Training milestone failed on win {win}");
            if (win == 100 && !Value("info").Contains("ジョブLv. 1 → 2"))
                throw new Exception("No job level message");
            if (win == 1 || win == 100)
            {
                for (int i = 0; i < 6; i++)
                    yield return null;
                if (
                    root.Q("continue").worldBound.xMax > root.Q("next").worldBound.xMin
                    || root.Q<Button>("next").text != "街に戻る"
                    || root.Q<Button>("continue").text != "戦闘を続ける"
                )
                    throw new Exception("Incorrect order of victory actions");
                CheckBattleExperience();
                if (
                    win == 100
                    && (
                        root.Q("jobPromotion").resolvedStyle.display != DisplayStyle.Flex
                        || root.Q("jobEvolution").resolvedStyle.display != DisplayStyle.None
                        || Value("jobPromotionTitle") != "ジョブLvアップ！"
                        || Value("jobLevelChange") != "1 → 2"
                        || !Value("jobMainChange").Contains("+10%")
                    )
                )
                    throw new Exception("Apprentice must level up without a name change");
                Capture(win == 1 ? "job-win" : "job-promotion");
            }
            if (film && win == 100)
            {
                for (int i = 0; i < 65; i++)
                    yield return null;
                // The next recorded draw is the last victory needed for both skills.
                recorder.Paused = true;
            }
            if (!film && win is 1 or 9 or 10 or 99 or 100)
            {
                bool strongBlow = win is 9 or 10;
                int price = strongBlow ? 10 : 100;
                foreach (
                    string key in new[]
                    {
                        "next",
                        "heroPortrait",
                        "abilities",
                        strongBlow ? "ability5" : "ability6",
                    }
                )
                {
                    Press(key);
                    for (int i = 0; i < 3; i++)
                        yield return null;
                }
                var learn = root.Q<Button>("learn");
                if (
                    learn.enabledSelf != (win >= price)
                    || learn.text != $"{price} PTで習得"
                    || (win < price && !Value("jobNote").Contains($"あと{price - win} PT"))
                )
                    throw new Exception($"Incorrect price or insufficient PT at {win} wins");
                Capture(win == 1 ? "job-insufficient" : "job-threshold-" + win);
                Press("back");
                yield return null;
                Press("back");
                yield return null;
                first = true;
            }
            if (win < total && screen.CurrentHp < 35)
            {
                if (!first)
                {
                    Press("next");
                    yield return null;
                }
                Press("innMenu");
                yield return null;
                first = true;
            }
        }
        for (int i = 0; i < (film ? 56 : 2); i++)
            yield return null;
        foreach (var action in new[] { "next", "heroPortrait", "abilities" })
        {
            Press(action);
            for (int i = 0; i < (film ? 46 : 4); i++)
                yield return null;
            Capture(
                action == "next" ? "job-town"
                : action == "heroPortrait" ? "job-status"
                : "job-book"
            );
        }
        if (
            root.Query<Button>(className: "abilityRow").ToList().Count != 3
            || root.Q<Button>("ability7").Q<Label>("abilityTitle").text != "EXPアップ"
            || root.Q<Button>("ability5").Q<Label>("abilityTitle").text != "強打"
            || root.Q<Button>("ability6").Q<Label>("abilityTitle").text != "パリィ"
        )
            throw new Exception("Incorrect apprentice book");
        if (!film)
        {
            foreach (var (w, h) in new[] { (720, 1560), (768, 1024), (1280, 720), (720, 1280) })
            {
                Resize(w, h);
                for (int i = 0; i < 6; i++)
                    yield return null;
                Capture($"job-book-{w}x{h}");
                if (
                    root.Q("ability6").worldBound.Overlaps(root.Q("trainingFoot").worldBound)
                    || root.Q("learn").worldBound.yMax > root.worldBound.yMax + 1
                )
                    throw new Exception("Training navigation clipped " + w);
            }
        }
        foreach (var key in new[] { "ability5", "learn", "ability6", "learn" })
        {
            Press(key);
            for (int i = 0; i < (film ? (key == "learn" ? 57 : 29) : 4); i++)
                yield return null;
            if (key == "ability6")
            {
                var learn = root.Q<Button>("learn");
                if (!learn.enabledSelf || learn.text != "100 PTで習得")
                    throw new Exception("Parry price after learning Strong Blow");
                Capture("job-ready");
            }
            if (key == "learn")
            {
                if (root.Q<Button>("learn").enabledSelf || !screen.Player.Training.KnowsStrongBlow)
                    throw new Exception("Learn did not persist");
                Capture(screen.Player.Training.ParryRate == 0 ? "job-learned" : "job-all");
            }
        }
        var stats = screen.Player.Training;
        if (
            stats.Available != total - 110
            || stats.ParryRate != 5
            || Value("jobLevel") != $"ジョブLv. {ExpectedJobRank(total).level}"
            || !Value("jobTotal").Contains($"{total} PT")
            || !Value("jobNext").Contains($"{ExpectedJobRank(total).remaining} PT")
        )
            throw new Exception("Spending changed job level or progress");
        screen.ReplaySeed = 4;
        foreach (var action in new[] { "back", "back", "depart" })
        {
            Press(action);
            for (int i = 0; i < (film ? 35 : 4); i++)
                yield return null;
            if (action == "back" && root.Q("statusTraining") != null)
                Capture("job-boost");
        }
        StartFixedDuel();
        for (int i = 0; i < (film ? 35 : 4); i++)
            yield return null;
        CheckBattleExperience();
        CheckCharge(Duel.StrongBlowCharges);
        Capture("job-after");
        bool parried = false,
            hit = false;
        int manaBefore = screen.CurrentMp,
            beforeCost = screen.Player.StrongBlowCost;
        foreach (string key in new[] { "slash", "slash", "strongBlow" })
        {
            Press(key);
            yield return null;
            while (arena.Active)
            {
                if (!parried && arena.Parried && arena.Elapsed > .08f)
                {
                    if (arena.Miss || Value("damagePopup") != "パリィ" || arena.Action.Damage != 0)
                        throw new Exception("Parry mistaken for a miss");
                    Capture("job-parry");
                    parried = true;
                }
                if (!hit && key == "strongBlow" && !arena.Action.Enemy && arena.Elapsed > .07f)
                {
                    if (
                        !arena.Heavy
                        || arena.Casting
                        || arena.Action.Damage <= 0
                        || !Value("info").Contains("強打")
                    )
                        throw new Exception("No learned physical attack");
                    Capture("job-strike");
                    hit = true;
                }
                yield return null;
            }
            for (int i = 0; i < (film ? 26 : 4); i++)
                yield return null;
            if (arena.Charge == Duel.StrongBlowCharges)
            {
                CheckCharge(Duel.StrongBlowCharges);
                Capture("job-charged");
            }
        }
        if (
            !parried
            || !hit
            || !MP.StartsWith((manaBefore - beforeCost) + " /")
            || arena.Charge != 0
        )
            throw new Exception("No learned abilities in battle");
        foreach (var frame in CheckPromotionScreen(film))
            yield return frame;
        if (film)
        {
            recorder.Dispose();
            recorder = null;
        }
        Debug.Log(
            $"Job screen checks passed: {total} live wins, Strong Blow, Parry, job Lv.{stats.Level}, {stats.Available} PT"
        );
    }

    static IEnumerable CheckPromotionScreen(bool film)
    {
        foreach (
            var (job, points, name) in new[]
            {
                (Job.Thief, 100, "熟練シーフ"),
                (Job.Mage, 500, "大魔導師"),
                (Job.Priest, 3000, "大司教"),
                (Job.Warrior, 15000, "剣神"),
                (Job.Thief, 15000, "アサシンクロス"),
            }
        )
        {
            bool finalThief = job == Job.Thief && points == 15000;
            if (finalThief && film)
                continue;
            if (film)
                recorder.Paused = true;
            var bag = TownInventory.Restore(CareerSave(9900, 110));
            var old = UnityEngine.Random.state;
            UnityEngine.Random.InitState(8423 + (int)job);
            if (!bag.TryChangeJob(job))
                throw new Exception("No career for promotion");
            UnityEngine.Random.state = old;
            // Trigger both level changes together with the longest new title.
            bool simultaneous = job == Job.Thief;
            if (finalThief)
                JsonUtility.FromJsonOverwrite("{\"playerName\":\"シルヴィアリーナ\"}", bag);
            JsonUtility.FromJsonOverwrite(
                "{\"experience\":"
                    + (finalThief ? 9899 : simultaneous ? 4899 : 9900)
                    + ",\"training\":[{\"job\":0,\"earned\":110,\"learned\":16,\"recordedCosts\":true},"
                    + $"{{\"job\":{(int)job},\"earned\":{points - 1},\"recordedCosts\":true}}]}}",
                bag
            );
            foreach (var frame in ReloadFromSnapshot(JsonUtility.ToJson(bag)))
                yield return frame;
            var root = doc.rootVisualElement;
            string Value(string id) => root.Q<Label>(id).text;
            screen.ReplaySeed = 2;
            foreach (string action in new[] { "depart", "grassland" })
            {
                Press(action);
                yield return null;
            }
            var before = screen.Player;
            CheckBattleExperience();
            if (film)
            {
                recorder.Paused = false;
                for (int i = 0; i < 30; i++)
                    yield return null;
            }
            for (int turn = 0; turn < 5 && !Rival.StartsWith("0 /"); turn++)
            {
                Press("slash");
                yield return null;
                if (!film)
                    Press("next");
                while (arena.Active)
                    yield return null;
                yield return null;
            }
            for (int i = 0; i < 6; i++)
                yield return null;
            CheckBattleExperience();
            CheckRewardAudio(true);
            if (
                screen.Player.Training.Earned != points
                || screen.Player.JobName != name
                || !Value("info").Contains(name + "に昇格")
            )
                throw new Exception($"Missing {name} promotion at {points} PT: " + Value("info"));
            void CheckBanner(string shot)
            {
                CheckBattleExperience();
                var banner = root.Q("levelUp");
                if (
                    banner.resolvedStyle.visibility != Visibility.Visible
                    || banner.resolvedStyle.display != DisplayStyle.Flex
                    || root.Q("jobEvolution").resolvedStyle.display != DisplayStyle.Flex
                    || root.Q("jobInsignia").Q("careerCrest") == null
                    || Value("jobPromotionTitle") != "職業進化！"
                    || Value("jobLevelChange")
                        != $"ジョブLv. {before.Training.Level} → {screen.Player.Training.Level}"
                    || !Value("jobMainChange").Contains(screen.Player.MainAbility.Name)
                    || Value("oldJobName") != before.JobName
                    || Value("newJobName") != name
                    || banner.worldBound.Overlaps(root.Q("vitals").worldBound)
                    || banner.worldBound.Overlaps(root.Q("rewards").worldBound)
                    || banner.worldBound.Overlaps(root.Q("footer").worldBound)
                    || banner.worldBound.yMax > arena.PlayerHead.y
                    || (root.Q("characterPromotion").resolvedStyle.display == DisplayStyle.Flex)
                        != simultaneous
                    || simultaneous
                        && (
                            Value("levelChange") != $"Lv. {before.Level} → {before.Level + 1}"
                            || root.Q("battleGains").childCount == 0
                        )
                )
                    throw new Exception(
                        $"Incorrect promotion banner in {shot} {banner.worldBound}, player {arena.PlayerHead}"
                    );
            }
            foreach (
                var f in WorldViews(
                    film,
                    finalThief ? "job-rank-assassin" : "job-rank-" + points,
                    90,
                    CheckBanner,
                    "oldJobName",
                    "newJobName",
                    "jobLevelChange",
                    "jobMainChange",
                    "jobPromotionTitle",
                    "battleJobNext"
                )
            )
                yield return f;
            if (film)
                continue;
            foreach (string action in new[] { "next", "heroPortrait", "abilities" })
            {
                Press(action);
                for (int i = 0; i < 4; i++)
                    yield return null;
                string displayed = Value(
                    action == "next" ? "profession"
                    : action == "heroPortrait" ? "statusJob"
                    : "jobName"
                );
                if (!displayed.Contains(name))
                    throw new Exception("Stale promoted name: " + displayed);
                if (finalThief)
                {
                    if (action != "abilities")
                        Capture("job-assassin-" + action);
                    if (action == "next")
                    {
                        var hero = Glyphs(root.Q<Label>("playerTitle"));
                        var level = Glyphs(root.Q<Label>("level"));
                        var title = Glyphs(root.Q<Label>("profession"));
                        if (hero.xMax >= level.xMin || level.xMax >= title.xMin)
                            throw new Exception("Crowded rank in town");
                    }
                }
            }
            if (
                points == 15000
                    && (
                        Value("jobNext") != "ジョブLv上限"
                        || root.Q("jobFill").style.width.value.value != 100
                    )
                || points == 100 && Value("jobNext") != "忍者まで 400 PT"
            )
                throw new Exception("Stale promotion goal: " + Value("jobNext"));
            Capture(finalThief ? "job-book-assassin" : "job-book-" + points);
            // The longest title must also fit the career tab and survive a retraining.
            if (finalThief)
            {
                foreach (string action in new[] { "back", "changeJob", "job2" })
                {
                    Press(action);
                    for (int i = 0; i < 4; i++)
                        yield return null;
                }
                foreach (
                    var f in WorldViews(
                        false,
                        "job-ranked-transfer",
                        0,
                        shot =>
                        {
                            var tab = root.Q("job2");
                            var title = tab.Q<Label>("careerName");
                            var text = Glyphs(title);
                            if (title.isElided || text.xMin < tab.worldBound.xMin || text.xMax > tab.worldBound.xMax)
                                throw new Exception("Clipped thief rank in " + shot);
                        },
                        "careerFrom",
                        "job2",
                        "chooseJob"
                    )
                )
                    yield return f;
                if (
                    !Value("careerFrom").Contains(name)
                    || root.Q("job2").Q<Label>("careerName").text != name
                    || root.Q("careerStat0").Q<Label>("careerBonus").text != "+350"
                    || root.Q("careerStat4").Q<Label>("careerBonus").text != "+170"
                    || !Value("careerRule").Contains("ジョブLv.5")
                )
                    throw new Exception("Rank lost from career list");
                foreach (string action in new[] { "chooseJob", "confirmJob" })
                {
                    Press(action);
                    for (int i = 0; i < 5; i++)
                        yield return null;
                    Capture("job-assassin-" + action);
                    if (!Value("careerPrompt").Contains(name))
                        throw new Exception("Wrong rank during transfer: " + Value("careerPrompt"));
                }
                if (
                    screen.Player.JobName != name
                    || screen.Player.Level != 1
                    || screen.Player.Training.Earned != points
                    || root.Q("careerStat0").Q<Label>("careerBonus").text != "+350"
                    || root.Q("careerStat0").Q<Label>("careerAfter").text
                        != screen.Player.LevelOne.MaxHp.ToString()
                )
                    throw new Exception("Retraining reset job rank or points");
                foreach (string action in new[] { "careerHome", "depart", "grassland", "strongBlow" })
                {
                    Press(action);
                    for (int i = 0; i < 4; i++)
                        yield return null;
                }
                if (Value("skillJob") != name + "のスキル")
                    throw new Exception("Stale thief skill title");
                Capture("job-assassin-skills");
                var crest = root.Q("skillHead").Q("careerCrest");
                if (crest.worldBound.width < 60)
                    throw new Exception("Long job title shrank the skill crest");
            }
        }
    }
}
