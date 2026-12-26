using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Farland.Core;
using Farland.Presentation;
using UnityEditor;
using UnityEngine;

// Writes every master table the database keeps (supabase/migrations) as TSV under
// Logs/masters. verify.sql with -v masters=1 compares them row by row, so the game's
// catalogs and the database cannot drift apart.
// Unity -batchmode -projectPath . -executeMethod MasterExport.Run -logFile Logs/masters.log
public static class MasterExport
{
    const string Folder = "Logs/masters";

    // Replay codes shared with game.ability.move and game.replay.
    public static string Code(Move move) =>
        move switch
        {
            Move.StrongBlow => "N",
            Move.PowerAttack => "P",
            Move.ShieldBash => "B",
            Move.Guard => "D",
            Move.Focus => "M",
            Move.QuickAttack => "Q",
            Move.WeakPoint => "W",
            Move.PoisonBlade => "T",
            Move.Heal => "H",
            Move.Fireball => "R",
            Move.Blizzard => "I",
            _ => throw new ArgumentOutOfRangeException(nameof(move)),
        };

    public static void Run()
    {
        try
        {
            int rows = Export();
            Debug.Log($"Exported {rows} master rows to {Folder}");
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    // Text format for psql \copy: tab separated, \N for null, escaped backslash and breaks.
    static string Cell(object value) =>
        value switch
        {
            null => "\\N",
            bool b => b ? "t" : "f",
            Enum e => Convert.ToInt32(e).ToString(),
            _ => value
                .ToString()
                .Replace("\\", "\\\\")
                .Replace("\t", "\\t")
                .Replace("\n", "\\n")
                .Replace("\r", "\\r"),
        };

    static int Write(string table, IEnumerable<object[]> rows)
    {
        Directory.CreateDirectory(Folder);
        int count = 0;
        using var file = new StreamWriter(Path.Combine(Folder, table + ".tsv"));
        foreach (var row in rows)
        {
            file.Write(string.Join("\t", row.Select(Cell)));
            file.Write('\n');
            count++;
        }
        if (count == 0)
            throw new Exception("Empty master table " + table);
        return count;
    }

    static string Text(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static int Export()
    {
        int total = 0;
        total += Write(
            "country",
            Countries.All.Select(c => new object[] { (int)c, c.Name(), c.Title() })
        );

        var towns = Resources
            .LoadAll<TownLayout>(TownLayout.Directory.TrimEnd('/'))
            .OrderBy(t => t.name, StringComparer.Ordinal)
            .ToList();
        total += Write(
            "town",
            towns.Select(t =>
                new object[]
                {
                    t.name,
                    t.title,
                    t.subtitle,
                    Text(t.guide.background),
                    Text(t.guide.features),
                    Text(t.guide.residents),
                    Text(t.guide.specialty),
                    Text(t.guide.products),
                    (int)t.Element,
                }
            )
        );
        total += Write(
            "facility",
            towns.SelectMany(t =>
                t.facilities.Select(
                    (f, i) =>
                        new object[]
                        {
                            t.name,
                            f.id,
                            i + 1,
                            f.caption,
                            f.service.ToString().ToLowerInvariant(),
                            Text(f.destination),
                        }
                )
            )
        );

        total += Write(
            "gear",
            Gear.All.Select(g => new object[] { (int)g.Id, g.Name, Text(g.Flavor) })
        );

        total += Write(
            "opponent",
            // Species zero remains a stable, fixed opponent for historical replays.
            Opponent
                .Monsters.Prepend(
                    Opponent.Pursuer(
                        Element.Neutral,
                        CombatStats.DefaultRivalSpeed,
                        CombatStats.DefaultRivalMystery
                    )
                )
                .Select(o =>
                    new object[] { (int)o.Kind, o.Name, Text(o.Skill), o.Level, o.JobPoints }
                )
        );

        var skills = JobAbility
            .Roots.Where(a => a.Skill != null)
            .Select(a => a.Skill)
            .Distinct()
            .ToList();
        total += Write(
            "skill",
            skills.Select(s =>
                new object[]
                {
                    Code(s.Move),
                    s.Name,
                    s.Description,
                    s.Kind.ToString().ToLowerInvariant(),
                    (int)s.Element,
                    s.ManaPercent,
                    s.Power,
                    s == JobSkill.StrongBlow ? JobSkill.DoubleBlowName : null,
                    s == JobSkill.StrongBlow ? JobSkill.DoubleBlowRate : 0,
                }
            )
        );

        var jobs = (Job[])Enum.GetValues(typeof(Job));
        total += Write(
            "job",
            jobs.Select(j =>
            {
                // The job table stores base specialty and bonuses for the
                // four advanced jobs. The transfer view covers all five.
                var choice = JobChange.Advanced.FirstOrDefault(c => c.Job == j);
                var bonus = choice?.BonusAt(1);
                return new object[]
                {
                    (int)j,
                    PlayerStats.NameOf(j),
                    choice?.Specialty,
                    bonus?.MaxHp,
                    bonus?.MaxMp,
                    bonus?.Attack,
                    bonus?.Defense,
                    bonus?.Speed,
                    bonus?.Intelligence,
                    bonus?.Faith,
                    bonus?.Mystery,
                };
            })
        );
        total += Write(
            "job_rank",
            JobRank.All.SelectMany(
                (rank, i) =>
                    jobs.Select(j =>
                        new object[] { (int)j, i + 1, rank.RequiredPoints, rank.NameOf(j) }
                    )
            )
        );
        static object[] Values(UnitStats s) =>
            new object[]
            {
                s.MaxHp,
                s.MaxMp,
                s.Attack,
                s.Defense,
                s.Speed,
                s.Intelligence,
                s.Faith,
                s.Mystery,
            };
        total += Write(
            "job_change_bonus",
            JobChange.Choices.SelectMany(c =>
                JobRank.All.Select(
                    (_, i) =>
                        Values(c.BonusAt(i + 1))
                            .Prepend((object)(i + 1))
                            .Prepend((int)c.Job)
                            .ToArray()
                )
            )
        );
        total += Write(
            "job_drill",
            jobs.Select(j => Drill.Gain(j).Prepend((int)j).Cast<object>().ToArray())
        );
        // Every price on the way to the last caps, drilling the jobs in turn.
        var prices = new List<object[]>();
        for (var caps = JobChange.Limits; !caps.Equals(Drill.Highest); )
            foreach (var j in jobs)
            {
                prices.Add(
                    new object[] { $"({string.Join(",", Values(caps))})", Drill.Cost(caps) }
                );
                caps = Drill.Raise(caps, j);
            }
        total += Write("drill_cost", prices);
        total += Write(
            "job_skill",
            JobChange.Choices.SelectMany(c =>
                c.Skills.Select((s, i) => new object[] { (int)c.Job, Code(s.Move), i + 1 })
            )
        );

        string Stat(JobAbility a)
        {
            if (a.Skill == JobSkill.StrongBlow)
                return "strong_blow";
            if (a.Technique)
                return "skill";
            if (a.Root == JobAbility.Experience)
                return "experience";
            if (a.Root == JobAbility.Parry)
                return "parry";
            if (a.Root == JobAbility.Counter)
                return "counter";
            if (a.Root == JobAbility.FirstStrike)
                return "first";
            if (a.Root == JobAbility.Dodge)
                return "dodge";
            if (a.Root == JobAbility.Concentration)
                return "discount";
            if (a.Root == JobAbility.Regen)
                return "regen";
            if (a.Root == JobAbility.Prayer)
                return "prayer";
            throw new ArgumentOutOfRangeException(nameof(a));
        }

        total += Write(
            "skill_rank",
            JobAbility
                .All.Where(a => a.Technique && a.Level > 1)
                .GroupBy(a => (a.Skill.Move, a.Level))
                .Select(g =>
                {
                    var first = g.First();
                    var s = first.Skill;
                    if (
                        g.Any(a =>
                            a.Name != s.Name
                            || a.Skill.Power != s.Power
                            || a.Skill.ManaPercent != s.ManaPercent
                            || a.Skill.PoisonRate != s.PoisonRate
                            || a.Skill.Description != s.Description
                        )
                    )
                        throw new InvalidOperationException("Conflicting skill ranks " + s.Name);
                    return new object[]
                    {
                        Code(s.Move),
                        first.Level,
                        s.Name,
                        s.Description,
                        s.ManaPercent,
                        s.Power,
                        s.PoisonRate,
                    };
                })
        );
        total += Write(
            "ability",
            JobAbility.All.Select(a =>
                new object[]
                {
                    a.Id,
                    a.Name,
                    // A skill purchase shows the skill's own text (game.skill).
                    a.Skill != null
                        ? null
                        : a.Description,
                    (int)a.Profession,
                    a.Cost,
                    Stat(a),
                    a.Technique ? 1 : a.Bonus,
                    a.Skill == null ? null : Code(a.Skill.Move),
                    a.Level,
                    a.Previous?.Id,
                    a.IsMain,
                    a.CounterPower,
                }
            )
        );

        var quests = Resources.Load<QuestCatalog>("QuestCatalog");
        total += Write(
            "hunt",
            quests.hunts.Select(h =>
                new object[]
                {
                    h.id,
                    h.title,
                    Text(h.brief),
                    Text(h.completed),
                    h.starterLevel,
                    h.routeId,
                    (int)h.target,
                    h.gold,
                    Text(h.prerequisite),
                }
            )
        );
        var fields = TownLayout.Load(TownLayout.Start).Fields.ToArray();
        total += Write(
            "field_pool",
            fields.Select(f =>
                new object[]
                {
                    f.routeId,
                    f.title,
                    Text(f.requiredQuest),
                    f.jobPoints,
                    "{" + string.Join(",", f.monsters.Select(kind => (int)kind)) + "}",
                }
            )
        );
        // Special monsters' odds per field, from the top ticket down (game.special_rate).
        total += Write(
            "special_rate",
            fields
                .Select(f => f.routeId)
                .SelectMany(area =>
                    new[]
                    {
                        new object[] { area, (int)Species.StarStag, FieldLayout.StagTickets, 1 },
                        new object[] { area, (int)Species.Mimic, FieldLayout.MimicTickets, 2 },
                    }
                )
        );
        return total;
    }
}
