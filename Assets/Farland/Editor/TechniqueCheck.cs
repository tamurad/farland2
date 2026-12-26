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
    // Every skill of an advanced job bought with job points, plus the passives in
    // learned. The job's own Strong Blow copy is left out: use Foundation for that.
    static JobProgress Mastered(Job job, int learned = 0, int earned = 100000)
    {
        var progress = new JobProgress(job, earned, learned);
        foreach (var ability in JobAbility.Roots)
            if (
                ability.Profession == job
                && ability.Technique
                && ability.Skill != JobSkill.StrongBlow
                && !progress.Has(ability)
                && !progress.TryLearn(ability.Id, out progress)
            )
                throw new Exception("Could not buy " + ability.Name);
        return progress;
    }

    static void CheckManaBalance()
    {
        int samples = 0;
        void Cost(PlayerStats player, JobSkill action)
        {
            int cost = action.ManaCost(player);
            if (action == JobSkill.Focus)
            {
                if (cost != 0)
                    throw new Exception("MP restoration must work at 0 MP");
                return;
            }
            int target = action.Move switch
            {
                Move.Guard or Move.WeakPoint or Move.StrongBlow => 4,
                Move.PowerAttack or Move.Blizzard or Move.PoisonBlade => 2,
                _ => 3,
            };
            if (action.Magic && player.ManaDiscount > 0)
                target++;
            if (cost <= 0 || player.MaxMp / cost != target)
                throw new Exception(
                    $"Unexpected MP budget: {player.JobName} Lv.{player.Level} {action.Name} costs {cost}/{player.MaxMp} for {target} casts"
                );
            samples++;
        }
        for (int level = 1; level <= 100; level++)
        {
            int xp = 100 * (level - 1);
            Cost(Trained(xp), JobSkill.StrongBlow);
            foreach (var job in JobChange.Advanced)
            {
                // Exercise every value of inherited MP, including legacy and capped origins.
                for (int mp = 50; mp <= JobChange.Limits.MaxMp; mp++)
                {
                    var origin = new UnitStats(150, mp, 25, 20, 20, 25, 25, 20);
                    var player = new PlayerStats(job.Job, xp, default, Element.Wind, origin);
                    var growth = job.Job is Job.Mage or Job.Priest ? 5 : 3;
                    if (player.MaxMp != Math.Min(player.Caps.MaxMp, mp + growth * (level - 1)))
                        throw new Exception("Job MP curve mismatch");
                    for (int i = 0; i < job.Skills.Count; i++)
                    {
                        var skill = job.Skills[i];
                        Cost(player, skill);
                        if (skill.Magic)
                            Cost(
                                new PlayerStats(
                                    job.Job,
                                    xp,
                                    new JobProgress(job.Job, JobAbility.PassiveCost, 16),
                                    Element.Wind,
                                    origin
                                ),
                                skill
                            );
                    }
                }
            }
        }
        Debug.Log(
            $"Skill balance checks passed: {samples} budgets across Lv.1–100, 50–800 starting MP, including Concentration"
        );
    }

    static void CheckTechniqueRules()
    {
        CheckManaBalance();
        var foe = Opponent.Find(Species.CrystalWyrm);
        bool sawGuard = false,
            sawPoison = false,
            sawBreak = false,
            combo = false;
        var triggers = new HashSet<Trigger>();
        foreach (var career in JobChange.Advanced)
        {
            var start = career.Roll(Trained(4900), 1, (lo, hi) => lo).LevelOne;
            var profile = new PlayerStats(career.Job, 0, Mastered(career.Job), Element.Fire, start);
            Duel Make(int seed, int hp, int mp, PlayerStats? p = null) =>
                new Duel(p ?? profile, new Loadout(), foe, seed, hp, mp);
            // Every job opens with a full charge, like the apprentice's Strong Blow.
            Duel Charged(int seed, int hp, int mp)
            {
                var d = Make(seed, hp, mp);
                return d.RivalOpens || d.Charge != Duel.StrongBlowCharges ? null : d;
            }
            var duel = Make(1, profile.MaxHp, profile.MaxMp);
            if (
                duel.CanStrongBlow
                || !duel.SkillReady
                || duel.Charge != Duel.StrongBlowCharges
                || duel.CanUse(Move.Heal)
                || duel.CanUse(Move.Focus)
            )
                throw new Exception("Incorrect class command availability");
            foreach (Move move in Enum.GetValues(typeof(Move)))
            {
                if (move == Move.Flee || move == Move.Slash || career.FindSkill(move) != null)
                    continue;
                if (duel.CanUse(move))
                    throw new Exception("Foreign move enabled");
                try
                {
                    duel.Resolve(move);
                    throw new Exception("Foreign move accepted");
                }
                catch (InvalidOperationException) { }
                if (duel.Turn != 1 || duel.Mana != profile.MaxMp)
                    throw new Exception("Rejected command consumed a turn");
            }
            foreach (var skill in career.Skills)
            {
                int cost = skill.ManaCost(profile);
                if (cost > 0)
                {
                    Duel shortMp = null;
                    for (int seed = 1; shortMp == null; seed++)
                        shortMp =
                            seed > 200
                                ? throw new Exception("No charged duel for " + skill.Name)
                                : Charged(seed, profile.MaxHp - 90, cost - 1);
                    if (shortMp.CanUse(skill.Move))
                        throw new Exception("Overdraft accepted");
                    try
                    {
                        shortMp.Resolve(skill.Move);
                        throw new Exception("Resolved with insufficient MP");
                    }
                    catch (InvalidOperationException) { }
                    if (
                        shortMp.Turn != 1
                        || shortMp.Charge != Duel.StrongBlowCharges
                        || shortMp.Mana != cost - 1
                    )
                        throw new Exception("Rejected skill mutated the duel");
                }
                int charged = 0;
                for (int seed = 1; seed <= 200 && charged < 80; seed++)
                {
                    var test = Charged(seed, profile.MaxHp - 90, cost);
                    if (test == null)
                        continue;
                    charged++;
                    int rivalBefore = test.Rival,
                        heroBefore = test.Hero;
                    var strikes = test.Resolve(skill.Move);
                    var strike = strikes[0];
                    if (
                        strike.Skill != skill
                        || test.Charge != 0
                        || test.Mana != strike.RestoreMp
                        || test.CanUse(skill.Move)
                    )
                        throw new Exception("Mana or cooldown drift " + skill.Name);
                    // The CT: exactly StrongBlowCharges attacks recharge the technique.
                    if (seed == 1 && !test.Finished)
                    {
                        var again = Make(seed, profile.MaxHp - 90, profile.MaxMp - 1);
                        again.Resolve(skill.Move);
                        for (int n = 1; n <= Duel.StrongBlowCharges && !again.Finished; n++)
                        {
                            if (again.Charge != n - 1 || again.SkillReady)
                                throw new Exception("Technique recharged early " + skill.Name);
                            again.Resolve(Move.Slash);
                        }
                        if (!again.Finished && again.Charge != Duel.StrongBlowCharges)
                            throw new Exception("Technique did not recharge " + skill.Name);
                    }
                    if (
                        skill == JobSkill.Heal
                        && (
                            strike.RestoreHp
                                != Math.Min(profile.MaxHp - heroBefore, profile.Faith * 80 / 100)
                            || test.Rival != rivalBefore
                        )
                    )
                        throw new Exception("Incorrect heal");
                    if (
                        skill == JobSkill.Focus
                        && strike.RestoreMp != Math.Min(profile.MaxMp - cost, profile.MaxMp / 10)
                    )
                        throw new Exception("Incorrect focus");
                    if (
                        skill == JobSkill.Guard
                        && test.GuardTurns == 2
                        && test.HeroDefense > test.Combat.Hero.Defense
                    )
                        sawGuard = true;
                    if (
                        skill == JobSkill.PoisonBlade
                        && test.PoisonTurns == 4
                        && strikes.Last().Trigger == Trigger.Poison
                        && strikes.Last().Damage == foe.MaxHp * 5 / 100
                    )
                        sawPoison = true;
                    if (
                        skill == JobSkill.WeakPoint
                        && test.BreakTurns == 3
                        && test.RivalDefense == foe.Stats.Defense - foe.Stats.Defense * 20 / 100
                    )
                        sawBreak = true;
                    if (
                        skill == JobSkill.QuickAttack
                        && strikes.Count >= 2
                        && strikes[1].Trigger == Trigger.SecondHit
                        && test.Rival == rivalBefore - strikes[0].Damage - strikes[1].Damage
                    )
                        combo = true;
                }
                if (charged < 80)
                    throw new Exception("Too few charged duels for " + skill.Name);
            }
            var trained = new PlayerStats( // Equip the other passive for this profession.
                career.Job,
                0,
                Mastered(career.Job, 63),
                Element.Fire,
                start,
                subAbility: career.Job == Job.Thief ? JobAbility.Dodge
                    : career.Job == Job.Priest ? JobAbility.Prayer
                    : null
            );
            for (int seed = 1; seed < 500; seed++)
            {
                var test = Make(seed, start.MaxHp - 30, start.MaxMp - 40, trained);
                foreach (var s in test.Resolve(Move.Slash))
                    triggers.Add(s.Trigger);
            }
        }
        foreach (
            var key in new[]
            {
                Trigger.Counter,
                Trigger.Dodge,
                Trigger.Recovery,
            }
        )
            if (!triggers.Contains(key))
                throw new Exception("No passive proc " + key);
        if (!sawGuard || !sawBreak || !sawPoison || !combo)
            throw new Exception("No duration, poison or 2-hit coverage");
        Debug.Log(
            "Technique checks passed: 10 advanced commands, all passives, rejections, MP and special effects"
        );
    }

    // Single-character command log shared with the disposable settlement harness.
    // Keep the compact S/F/N records from the original check suite unchanged.
    static void ExportCareerBattles()
    {
        using var file = new StreamWriter("Logs/career.tsv");
        const string codes = "SFNPBDMQWTHRI";
        int n = 0;
        var samples = new HashSet<string>
        {
            "S",
            "SS",
            "F",
            "FS",
            "SSS",
            "SSN",
            "N",
            "SFS",
            "SSSS",
            "SSSSS",
            "SSSSSS",
            "SFFFF",
        };
        for (int i = 3; i < codes.Length; i++)
        {
            char key = codes[i];
            samples.Add(key.ToString());
            samples.Add(key + "S");
            samples.Add(key + "SS");
            samples.Add(key + "SS" + key);
            samples.Add(key + "F");
            samples.Add(key + "SSSSS");
            samples.Add(key + "" + key);
        }
        foreach (var job in JobChange.Advanced)
        foreach (bool learned in new[] { false, true })
        foreach (int xp in new[] { 0, 700, 4900, 9900 })
        foreach (int weapon in new[] { 0, 1, 2, 3, 4 })
        foreach (
            int seed in new[] { 1, 2, 16, 25, 115, 127, 439, 947, 1051, 2265, 13579, 2040158077 }
        )
        {
            var previous = new PlayerStats(Job.Apprentice, seed % 2 == 0 ? 4900 : 9900);
            var origin = job.Roll(previous, 1, (l, h) => l + (seed % (h - l + 1))).LevelOne;
            // Unlearned: no skills and no passives. Learned: every skill and passive.
            var training = learned ? Mastered(job.Job, 63) : new JobProgress(job.Job, 500, 0);
            var player = new PlayerStats(job.Job, xp, training, Element.Neutral, origin);
            var foe = Opponent.Find(
                (seed % 4) switch
                {
                    0 => Species.CrystalWyrm,
                    1 => Species.Blackhorn,
                    2 => Species.IceGolem,
                    _ => Species.LanternMoth,
                }
            );
            var gear = new Loadout((ItemId)weapon);
            var hp = player.MaxHp - (seed % 3 == 0 ? 0 : 60);
            var mp = seed == 115 ? 0 : player.MaxMp - (seed % 3 == 1 ? 45 : 0);
            string baseline =
                "{"
                + string.Join(
                    ",",
                    new[]
                    {
                        origin.MaxHp,
                        origin.MaxMp,
                        origin.Attack,
                        origin.Defense,
                        origin.Speed,
                        origin.Intelligence,
                        origin.Faith,
                        origin.Mystery,
                    }
                )
                + "}";
            string passives =
                "{"
                + string.Join(",", JobAbility.All.Where(a => training.Has(a)).Select(a => a.Id))
                + "}";
            foreach (var record in samples)
            {
                var d = new Duel(player, gear, foe, seed, hp, mp);
                if (d.RivalOpens)
                    d.Open();
                bool allowed = true;
                foreach (var c in record)
                {
                    var move = (Move)codes.IndexOf(c);
                    if (!d.CanUse(move))
                    {
                        allowed = false;
                        break;
                    }
                    d.Resolve(move);
                }
                string result = allowed
                    ? Verdict(d, "") + $":{d.Charge}:{d.GuardTurns}:{d.BreakTurns}:{d.PoisonTurns}"
                    : "illegal";
                file.WriteLine(
                    $"{(int)job.Job}\t{xp}\t{baseline}\t{passives}\t{weapon}\t{(int)foe.Kind}\t{seed}\t{hp}\t{mp}\t{record}\t{result}"
                );
                n++;
            }
        }
        Debug.Log($"Career replay cases: {n}");
    }

    static IEnumerable CheckTechniques(bool film)
    {
        CheckTechniqueRules();
        if (!film)
            WithFullRules(ExportCareerBattles);
        frameLimit = 10000;
        var root = doc.rootVisualElement;
        var mine = TownLayout.Load(TownLayout.Start).HuntField;
        IEnumerable Act(string id, int hold = 12)
        {
            Press(id);
            for (int i = 0; i < (film ? hold : 4); i++)
                yield return null;
        }
        void CheckMenu(string shot)
        {
            foreach (var label in root.Q("skillPanel").Query<Label>().ToList())
            {
                if (
                    label.isElided
                    || !root.Q("skillPanel").worldBound.Contains(label.worldBound.center)
                )
                    throw new Exception("Clipped skill text: " + label.text + " " + shot);
            }
            foreach (var row in root.Query<Button>(className: "skillRow").ToList())
            {
                var title = row.Q<Label>("skillTitle");
                var price = row.Q<Label>("skillPrice");
                if (
                    title.worldBound.xMax > price.worldBound.xMin + 1
                    || row.worldBound.yMax > root.Q("cancelSkills").worldBound.yMin + 1
                )
                    throw new Exception("Skill price overlap " + shot + " " + title.text);
            }
        }
        if (film)
            recorder = new ReplayCapture("Logs/techniques-replay") { Paused = true };
        foreach (var job in JobChange.Advanced)
        {
            if (film)
                recorder.Paused = true;
            var bag = TownInventory.Restore(CareerSave(4900, 110));
            var old = UnityEngine.Random.state;
            UnityEngine.Random.InitState(8423 + (int)job.Job);
            if (!bag.TryChangeJob(job.Job))
                throw new Exception("Could not transfer to " + job.Name);
            UnityEngine.Random.state = old;
            // Include the weapon families used in the demonstrations. The
            // weapon still controls regular attack motion even for spellcasters.
            ItemId weapon = job.Job switch
            {
                Job.Mage or Job.Priest => ItemId.SpringStaff,
                Job.Thief => ItemId.WatchKnife,
                _ => ItemId.PetalSword,
            };
            if (!bag.Owns(weapon))
            {
                foreach (var name in MarketCatalog.Shared.towns)
                {
                    if (!name.exclusive.Any(x => x.item == weapon))
                        continue;
                    JsonUtility.FromJsonOverwrite("{\"currentTown\":\"" + name.town + "\"}", bag);
                    var market = TownLayout.Load(name.town);
                    var shop = Array.Find(
                        market.facilities,
                        f => f.service == TownLayout.Service.Equipment
                    );
                    if (!bag.TryBuy(market, shop.id, weapon))
                        throw new Exception("Missing technique weapon " + weapon);
                }
            }
            if (!bag.TryEquip(EquipmentSlot.Weapon, weapon))
                throw new Exception("Failed to equip technique weapon");
            // Skills are bought with job points. Enough for every skill, the signature
            // passive and 200 PT to spare.
            var signature = JobAbility.Roots.First(a =>
                a.Profession == job.Job && a.Description != null
            );
            var purchases = JobAbility
                .Roots.Where(a =>
                    a.Profession == job.Job && a.Technique && a.Skill != JobSkill.StrongBlow
                )
                .ToList();
            int skillCost = purchases.Sum(a => a.Cost),
                earned = skillCost + signature.Cost + 200;
            JsonUtility.FromJsonOverwrite(
                "{\"currentTown\":\"Haarlen\",\"missingHp\":72,\"missingMp\":15,\"training\":[{\"job\":0,\"earned\":110,\"learned\":16,\"recordedCosts\":true},{\"job\":"
                    + (int)job.Job
                    + ",\"earned\":"
                    + earned
                    + ",\"recordedCosts\":true}]}",
                bag
            );
            foreach (var f in ReloadFromSnapshot(JsonUtility.ToJson(bag)))
                yield return f;
            foreach (var f in Act("heroPortrait"))
                yield return f;
            Press("abilities");
            var key = job.Job.ToString().ToLowerInvariant();
            foreach (
                var f in WorldViews(
                    false,
                    "skills-" + key + "-book",
                    0,
                    "jobInherited",
                    "back",
                    "learn"
                )
            )
                yield return f;
            var first = root.Q<Button>("ability" + signature.Id);
            root.Q<ScrollView>("statusScroll").ScrollTo(first);
            for (int i = 0; i < 8; i++)
                yield return null;
            if (film)
                recorder.Paused = false;
            for (int i = 0; i < (film ? 35 : 4); i++)
                yield return null;
            Press(first.name);
            yield return null;
            Press("learn");
            foreach (
                var f in WorldViews(
                    film,
                    "skills-" + key + "-learn",
                    40,
                    "jobNote",
                    "learn",
                    "back"
                )
            )
                yield return f;
            if (
                !screen.Player.Training.Has(signature)
                || screen.Player.Training.Available != skillCost + 200
                || screen.Player.Training.Level != ExpectedJobRank(earned).level
                || root.Q<Button>("learn").enabledSelf
            )
                throw new Exception("Incorrect passive purchase " + job.Name);
            // Strong Blow carries over from the apprentice, so the job's own copy is
            // neither offered nor sold. Buy the job's skills.
            if (
                root.Query<Button>(className: "abilityRow")
                    .Where(r => r.name == "ability" + ((int)job.Job * 100 + 5))
                    .ToList()
                    .Count != 0
                || screen.ReplayInventory.TryLearn((int)job.Job * 100 + 5)
            )
                throw new Exception("Inherited Strong Blow sold again " + job.Name);
            foreach (var purchase in purchases)
                if (!screen.ReplayInventory.TryLearn(purchase.Id))
                    throw new Exception("Could not buy " + purchase.Name);
            if (
                screen.Player.Training.Available != 200
                || screen.Player.Techniques.Count != job.Skills.Count + 1
            )
                throw new Exception("Skill purchases charged the wrong amount " + job.Name);
            if (film)
                recorder.Paused = true;
            var save = TownInventory.TestSnapshot;
            foreach (var skill in job.Skills)
            {
                foreach (var f in ReloadFromSnapshot(save))
                    yield return f;
                if (!screen.Player.Training.Has(signature))
                    throw new Exception("Passive lost on resume");
                int seed = 1950000001;
                Duel expected = null;
                IReadOnlyList<Strike> steps = null;
                int before = screen.CurrentMp,
                    rivalBefore = 0;
                for (; seed < 1950000400; seed++)
                {
                    expected = new Duel(
                        screen.Player,
                        screen.Equipment,
                        mine.Encounter(seed),
                        seed,
                        screen.CurrentHp,
                        screen.CurrentMp
                    );
                    // Every job opens with a full charge, so the technique is the first move.
                    if (!expected.CanUse(skill.Move))
                        continue;
                    before = expected.Mana;
                    rivalBefore = expected.Rival;
                    steps = expected.Resolve(skill.Move);
                    if (
                        steps[0].Skill != skill
                        || (!skill.Support && steps[0].Damage == 0)
                        || steps[0].Debuff == DebuffResult.Resisted
                    )
                        continue;
                    if (
                        skill == JobSkill.PowerAttack
                        && !steps.Any(s => s.Trigger == Trigger.Counter)
                    )
                        continue;
                    break;
                }
                if (seed >= 1950000400)
                    throw new Exception("No demonstration draw " + skill.Name);
                screen.ReplaySeed = seed;
                foreach (var f in Act("depart", 3))
                    yield return f;
                foreach (var f in Act("mine", 12))
                    yield return f;
                if (
                    root.Q<Label>("skillStatus").text != "スキル　発動可能"
                    || arena.Charge != Duel.StrongBlowCharges
                )
                    throw new Exception("Uncharged on entry: " + skill.Name);
                if (film)
                    recorder.Paused = false;
                for (int i = 0; i < (film ? 13 : 4); i++)
                    yield return null;
                Press("strongBlow");
                var id = "use" + skill.Move;
                if (skill == job.Skills[0])
                {
                    foreach (
                        var f in WorldViews(
                            film,
                            "skills-" + key,
                            73,
                            CheckMenu,
                            "skillHead",
                            "skillJob",
                            "skillMana",
                            "skillHelp",
                            id,
                            "cancelSkills"
                        )
                    )
                        yield return f;
                }
                else
                    for (int i = 0; i < (film ? 26 : 4); i++)
                        yield return null;
                var button = root.Q<Button>(id);
                int cost = skill.ManaCost(screen.Player);
                var caption = button.Q<Label>("skillPrice").text;
                if (
                    !button.enabledSelf
                    || (cost > 0 && caption != $"MP {cost}　残り{before / cost}回")
                )
                    throw new Exception("Incorrect price " + caption);
                Press(id);
                yield return null;
                int count = 0;
                bool captured = false,
                    impact = false;
                while (arena.Active)
                {
                    if (arena.Action.Heavy && arena.Time > .24f && !captured)
                    {
                        if (
                            root.Q<Label>("skill").text != skill.Name
                            || arena.Casting != skill.Magic
                            || root.Q<Label>("skill").isElided
                        )
                            throw new Exception("Wrong combat presentation " + skill.Name);
                        Capture("technique-" + skill.Move + "-title");
                        captured = true;
                    }
                    if (!impact && arena.Elapsed >= (skill.Magic ? -.09f : .04f))
                    {
                        if (
                            skill.Support
                            && (
                                root.Q<Label>("damagePopup").text.Contains("ミス")
                                || !Rival.StartsWith(rivalBefore + " /")
                            )
                        )
                            throw new Exception("Support targeted the monster");
                        Capture("technique-" + skill.Move);
                        impact = true;
                    }
                    if (++count > 300)
                        throw new Exception("Technique animation failed to settle");
                    yield return null;
                }
                for (int i = 0; i < (film ? 24 : 6); i++)
                    yield return null;
                if (
                    !captured
                    || !impact
                    || MP != $"{expected.Mana} / {screen.Player.MaxMp}"
                    || !HP.StartsWith(expected.Hero + " /")
                    || !Rival.StartsWith(expected.Rival + " /")
                    || arena.Charge != 0
                )
                    throw new Exception(
                        "Skill HUD drift " + skill.Name + " " + MP + " " + HP + " " + Rival
                    );
                if (!film && !expected.Finished)
                {
                    foreach (var f in Act("strongBlow"))
                        yield return f;
                    if (root.Query<Button>(className: "skillRow").ToList().Any(x => x.enabledSelf))
                        throw new Exception("Immediate skill repeat");
                    Capture("technique-" + skill.Move + "-cooldown");
                    foreach (var f in Act("cancelSkills"))
                        yield return f;
                }
                if (film)
                    recorder.Paused = true;
            }
        }
        if (film)
        {
            recorder.Dispose();
            recorder = null;
        }
        Debug.Log(
            "Technique screens passed: four job books, purchases, reload, eleven skill choices and command animations"
        );
    }
}
