using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Farland.Core;
using Farland.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

// Run in a dedicated batchmode editor. Capture after rendering actual gameplay;
// do not seek individual sprites or replace the HUD with fixture data.
[InitializeOnLoad]
public static partial class BattleCheck
{
    const string Key = "FarlandCheck";
    const int ExampleSeed = 1643;
    static RenderTexture target;
    static Texture2D buffer;
    static UIDocument doc;
    static BattleScreen screen;
    static Arena arena;
    static Camera camera;
    static IEnumerator checks;
    static int lastFrame = -1,
        startFrame,
        frameLimit = 4500;
    static bool failed;
    static ReplayCapture recorder;
    static string HP => doc.rootVisualElement.Q<Label>("hp").text;
    static string MP => doc.rootVisualElement.Q<Label>("mp").text;
    static string Rival => doc.rootVisualElement.Q<Label>("rp").text;

    static BattleCheck()
    {
        if (SessionState.GetBool(Key, false))
            EditorApplication.update += Tick;
    }

    public static void Run()
    {
        if (!Application.isBatchMode)
            throw new InvalidOperationException("Batch mode only");
        // On a fresh checkout Unity 6000.4's batch editor can start indexing before
        // its first Search.index exists. Preserve any existing editor preferences.
        const string search = "UserSettings/Search.index";
        if (!File.Exists(search))
        {
            Directory.CreateDirectory("UserSettings");
            File.WriteAllText(
                search,
                "{\"name\":\"Assets\",\"roots\":[\"Assets\"],\"options\":{\"types\":true,\"properties\":true,\"dependencies\":true},\"baseScore\":999}"
            );
        }
        var total = System.Diagnostics.Stopwatch.StartNew();
        Directory.CreateDirectory("Logs");
        var layout = TownLayout.Load(TownLayout.Start);
        foreach (var resident in layout.residents)
        {
            if (
                resident.gestures.Length < 2
                || !resident.portrait
                || !resident.poses
                || resident.dialogue.Length == 0
            )
                throw new Exception($"Missing resident data: {resident.caption}");
        }
        foreach (string role in new[] { "Azure", "Crimson" })
            if (Resources.Load<CharacterDefinition>(role).portraitUV.width <= 0)
                throw new Exception("Invalid portrait " + role);
        CheckProgression();
        CheckTraining();
        CheckSales();
        CheckDebuffs();
        CheckEquipment();
        CheckBattleRules();
        var args = Environment.GetCommandLineArgs();
        bool exhaustive = Array.IndexOf(args, "-exportDuels") >= 0;
        bool sample = !exhaustive && Array.IndexOf(args, "-exportSample") >= 0;
        CheckMarkets(exhaustive || sample);
        CheckFlee();
        CheckEnemyStats();
        CheckInnRules();
        CheckEncounterPool(layout.field);
        if (exhaustive || sample)
        {
            if (exhaustive)
            {
                CheckStartingBalance();
                ExportInnCosts();
            }
            ExportDuels(sample);
        }
        var duel = new Duel(Trained(), seed: ExampleSeed);
        duel.Resolve(Move.Slash);
        duel.Resolve(Move.Slash);
        if (duel.Hero != 62 || duel.Rival != 102 || !duel.CanStrongBlow)
            throw new Exception("Damage or charge failed");
        duel.Resolve(Move.StrongBlow);
        duel.Resolve(Move.Slash);
        duel.Resolve(Move.Slash);
        if (duel.Resolve(Move.Slash).Count != 1 || duel.Rival != 0)
            throw new Exception("KO failed");
        Debug.Log($"Timing common checks {total.ElapsedMilliseconds}ms");
        if (
            Array.IndexOf(args, "-checkRules") >= 0
            && !Array.Exists(
                args,
                a =>
                    a.StartsWith("-capture", StringComparison.Ordinal)
                    || (a.StartsWith("-check", StringComparison.Ordinal) && a != "-checkRules")
            )
        )
        {
            Debug.Log("Battle checks passed");
            EditorApplication.Exit(0);
            return;
        }
        EditorSceneManager.OpenScene("Assets/Farland/Battle.unity");
        SessionState.SetBool(Key, true);
        EditorApplication.EnterPlaymode();
    }

    static void CheckProgression()
    {
        var player = new PlayerStats(Job.Apprentice, 0);
        if (
            player.JobName != "見習い戦士"
            || player.Level != 1
            || player.ExpToNext != 100
            || player.MaxHp != 90
            || player.MaxMp != 50
            || player.Attack != 14
            || player.Defense != 10
            || player.Speed != 17
            || player.Intelligence != 15
            || player.Faith != 10
            || player.Mystery != 10
        )
            throw new Exception("Starting stats changed");
        var promoted = player.Gain(99).Gain(1);
        var cap = promoted.Gain(int.MaxValue);
        if (
            promoted.Level != 2
            || promoted.LevelExp != 0
            || promoted.MaxHp != 96
            || promoted.Attack != 15
            || promoted.Speed != 18
            || cap.Speed != 57
            || cap.Level != 100
            || cap.ExpToNext != 0
            || cap.Gain(25).Experience != PlayerStats.ExpCap
        )
            throw new Exception("XP thresholds or cap failed");
        var baseStats = player.Gain(300);
        if (
            new PlayerStats(Job.Warrior, 300).Attack <= baseStats.Attack
            || new PlayerStats(Job.Thief, 300).Mystery <= baseStats.Mystery
            || new PlayerStats(Job.Mage, 300).Intelligence <= baseStats.Intelligence
            || new PlayerStats(Job.Priest, 300).Faith <= baseStats.Faith
            || new PlayerStats(Job.Apprentice, 2000).Speed != 25
            || new PlayerStats(Job.Warrior, 2000).Speed != 25
            || new PlayerStats(Job.Thief, 2000).Speed != 30
            || new PlayerStats(Job.Mage, 2000).Speed != 27
            || new PlayerStats(Job.Priest, 2000).Speed != 23
        )
            throw new Exception("Job growth failed");
        var duel = new Duel(Trained(promoted.Experience));
        if (
            duel.Hero != promoted.MaxHp
            || duel.Mana != promoted.MaxMp
            || duel.Resolve(Move.Slash)[0].Damage != 13
            || duel.Hero != promoted.MaxHp - 12
        )
            throw new Exception("Growth missing in battle");
        duel.Resolve(Move.Slash);
        if (
            duel.Resolve(Move.StrongBlow)[0].Damage != 25
            || duel.Mana != promoted.MaxMp - promoted.StrongBlowCost
        )
            throw new Exception("Skill stats failed");
    }

    // One shared fixture for all field and equipment exports. Apprentice
    // bought both original techniques and has Parry in the active slot.
    static PlayerStats ReplayProfile(Job job, int xp) =>
        job == Job.Apprentice
            ? new PlayerStats(job, xp, new JobProgress(job, 110, 48), subAbility: JobAbility.Parry)
            : new PlayerStats(job, xp);

    // Optional input for the PostgreSQL reference model in Tests/PlayerData.
    static void ExportDuels(bool sample)
    {
        string suffix = sample ? "sample" : "cases";
        using var output = File.CreateText($"Logs/duel-{suffix}.tsv");
        using var fieldOutput = File.CreateText($"Logs/field-{suffix}.tsv");
        var field = TownLayout.Load(TownLayout.Start).field;
        int fieldCount = 0;
        int count = 0;
        var standard = new Loadout();
        foreach (Job job in Enum.GetValues(typeof(Job)))
        foreach (int xp in new[] { 0, 100, 200, 900, 9900 })
            WriteCases(ReplayProfile(job, xp), "");
        // Preserve the original matrix. Cover every additional loadout and every
        // field species, rotating jobs and rival profiles across the new combinations.
        static System.Collections.Generic.IEnumerable<ItemId> Options(EquipmentSlot slot)
        {
            yield return ItemId.None;
            foreach (var item in Gear.All)
                if (item.Slot == slot)
                    yield return item.Id;
        }
        int[] speeds =  { 6, 12, 24 },
            mysteries =  { 0, 10, 40 };
        var jobs = (Job[])Enum.GetValues(typeof(Job));
        var elements = (Element[])Enum.GetValues(typeof(Element));
        var weapons = new List<ItemId>(Gear.Weapons);
        var armors = new List<ItemId>(Options(EquipmentSlot.Armor));
        var accessories = new List<ItemId>(Options(EquipmentSlot.Accessory));
        var draws = new List<(int seed, Opponent enemy)>();
        foreach (int seed in FieldSeeds())
            draws.Add((seed, field.Encounter(seed)));
        if (sample)
        {
            // Rotate all catalog items through each slot. Keep quick fixtures
            // separate so a smoke run cannot overwrite exhaustive exports.
            int n = Math.Max(weapons.Count, Math.Max(armors.Count, accessories.Count));
            for (int i = 0; i < n; i++)
            {
                var gear = new Loadout(
                    weapons[i % weapons.Count],
                    armors[i % armors.Count],
                    accessories[i % accessories.Count]
                );
                var profile = ReplayProfile(jobs[i % jobs.Length], (i % 10) * 100);
                foreach (var element in elements)
                foreach (string moves in new[] { "SSNSS", "F", "SFF", "SSSSSS", "N" })
                    WriteCase(
                        profile,
                        gear,
                        element,
                        16 + i,
                        moves,
                        speeds[i % speeds.Length],
                        mysteries[i / 3 % mysteries.Length]
                    );
                WriteFieldCases(profile, gear);
            }
        }
        else
            foreach (var weapon in weapons)
            foreach (var armor in armors)
            foreach (var accessory in accessories)
            {
                var gear = new Loadout(weapon, armor, accessory);
                bool original = (int)weapon < 13 && (int)armor < 13 && (int)accessory < 13;
                int pick = (int)weapon * 199 + (1 + (int)armor) * 31 + 1 + (int)accessory;
                foreach (var job in jobs)
                {
                    if (!original && job != jobs[pick % jobs.Length])
                        continue;
                    var profile = ReplayProfile(job, (int)job * 100);
                    WriteFieldCases(profile, gear);
                    foreach (var element in elements)
                    foreach (int speed in speeds)
                    foreach (int mystery in mysteries)
                    {
                        if (
                            !original
                            && (
                                element != elements[pick % elements.Length]
                                || speed != speeds[pick / 6 % speeds.Length]
                                || mystery != mysteries[pick / 18 % mysteries.Length]
                            )
                        )
                            continue;
                        foreach (int seed in new[] { 16, 8, 21, 415, 1643 })
                        foreach (
                            string moves in new[]
                            {
                                "S",
                                "SS",
                                "SFF",
                                "SSS",
                                "F",
                                "FF",
                                "FSSN",
                                "SSN",
                                "SSFS",
                                "SSNSS",
                            }
                        )
                            WriteCase(profile, gear, element, seed, moves, speed, mystery);
                    }
                }
            }
        Debug.Log($"Exported {count} duel cases and {fieldCount} field cases");
        ExportTraining(field);

        IEnumerable<int> FieldSeeds()
        {
            int stride = FieldLayout.SeedCount / field.monsters.Length;
            for (int i = 0; i < field.monsters.Length; i++)
            {
                int start = i * stride + 1;
                yield return start;
                yield return start + 17;
                yield return start + 42;
                yield return start + 93;
                yield return start + stride - 7;
            }
            // Include the low and high chest payouts, rollover, and last valid seed.
            foreach (
                int seed in new[]
                {
                    95,
                    48996,
                    2500097,
                    2500198,
                    FieldLayout.SeedCount - FieldLayout.StagTickets,
                    100,
                    200,
                    25300,
                    800400,
                    FieldLayout.SeedCount,
                }
            )
                yield return seed;
        }

        void WriteFieldCases(PlayerStats profile, Loadout gear)
        {
            foreach (var (seed, foe) in draws)
            {
                foreach (
                    string moves in new[]
                    {
                        "S",
                        "SS",
                        "SSS",
                        "SSSS",
                        "F",
                        "SSN",
                        "SSFS",
                        "FF",
                        "FSSN",
                        "N",
                    }
                )
                {
                    string result = Verdict(new Duel(profile, gear, foe, seed), moves);
                    fieldOutput.WriteLine(
                        $"{(int)profile.Profession}\t{profile.Experience}\t{(int)gear.Weapon.Id}\t{(int)gear.Get(EquipmentSlot.Armor)}\t{(int)gear.Get(EquipmentSlot.Accessory)}\t{seed}\t{(int)foe.Kind}\t{foe.Gold}\t{foe.Experience}\t{moves}\t{result}"
                    );
                    fieldCount++;
                }
            }
        }

        void WriteCases(PlayerStats profile, string prefix)
        {
            if (prefix.Length == (sample ? 4 : 9))
                return;
            foreach (char key in "SFN")
            {
                string moves = prefix + key;
                WriteCase(profile, standard, Element.Fire, 16, moves);
                WriteCases(profile, moves);
            }
        }

        void WriteCase(
            PlayerStats profile,
            Loadout gear,
            Element element,
            int seed,
            string moves,
            int rivalSpeed = CombatStats.DefaultRivalSpeed,
            int rivalMystery = CombatStats.DefaultRivalMystery
        )
        {
            string result = Verdict(
                new Duel(profile, gear, element, seed, rivalSpeed, rivalMystery),
                moves
            );
            output.WriteLine(
                $"{(int)profile.Profession}\t{profile.Experience}\t{(int)gear.Weapon.Id}\t{(int)gear.Get(EquipmentSlot.Armor)}\t{(int)gear.Get(EquipmentSlot.Accessory)}\t{(int)element}\t{rivalSpeed}\t{rivalMystery}\t{seed}\t{moves}\t{result}"
            );
            count++;
        }
    }

    static void ExportTraining(FieldLayout field)
    {
        // Every combination of slots 5 and 6 (passives, Strong Blow and the first skills),
        // including physical staff attacks. 600 PT pays for both on an advanced job.
        using var abilities = File.CreateText("Logs/training-cases.tsv");
        int samples = 0;
        foreach (Job job in Enum.GetValues(typeof(Job)))
            for (int index = 0; index < 4; index++)
                foreach (int xp in new[] { 0, 200, 9900 })
                foreach (var kind in Enum.GetValues(typeof(WeaponKind)))
                foreach (int seed in new[] { 2, 2500095, 100, 2040116629 })
                {
                    int mask = index << 4;
                    var training = new JobProgress(job, job == Job.Apprentice ? 110 : 600, mask);
                    var profile = new PlayerStats(job, xp, training);
                    var foe = field.Encounter(seed);
                    var gear = new Loadout(Gear.Starter((WeaponKind)kind));
                    foreach (string commands in new[] { "S", "SS", "SSS", "SSN", "SSNS", "F" })
                    {
                        string expected = Verdict(new Duel(profile, gear, foe, seed), commands);
                        abilities.WriteLine(
                            $"{(int)job}\t{mask}\t{training.Spent}\t{xp}\t{(int)gear.Weapon.Id}\t{seed}\t{commands}\t{expected}"
                        );
                        samples++;
                    }
                }
        Debug.Log($"Exported {samples} training cases");
    }

    static string Verdict(Duel duel, string moves)
    {
        if (duel.RivalOpens)
            duel.Open();
        foreach (char key in moves)
        {
            if (duel.Finished || (key == 'N' && !duel.CanStrongBlow))
                return "illegal";
            duel.Resolve(
                key == 'S' ? Move.Slash
                : key == 'F' ? Move.Flee
                : Move.StrongBlow
            );
        }
        string result =
            !duel.Finished ? "unfinished"
            : duel.Escaped ? "fled"
            : duel.Rival == 0 ? "win"
            : "loss";
        return $"{result}:{duel.Hero}:{duel.Mana}:{duel.Rival}:{duel.HeroWeakenTurns}:{duel.RivalWeakenTurns}:{duel.RivalMana}";
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || lastFrame == Time.frameCount)
            return;
        lastFrame = Time.frameCount;
        try
        {
            checks ??= Exercise();
            if (recorder != null && !recorder.Paused)
                recorder.Append(ReadFrame());
            if (!checks.MoveNext())
            {
                if (failed)
                    throw new Exception("Runtime error during battle");
                SessionState.SetBool(Key, false);
                Debug.Log("Battle checks passed");
                EditorApplication.Exit(0);
            }
            if (lastFrame - startFrame > frameLimit)
                throw new Exception(
                    $"Battle timed out at {arena.Time} active {arena.Active} enemy {arena.Action.Enemy}"
                );
        }
        catch (Exception e)
        {
            recorder?.Dispose();
            Debug.LogException(e);
            SessionState.SetBool(Key, false);
            EditorApplication.Exit(1);
        }
    }

    static bool writeImages;
    static readonly string[] Suites =
    {
        "-checkBattle",
        "-checkAuto",
        "-checkWorld",
        "-checkField",
        "-checkTutorial",
        "-checkRare",
        "-checkMine",
        "-checkSanctuary",
        "-checkHunts",
        "-checkJobs",
        "-checkMastery",
        "-checkCareer",
        "-checkTechniques",
        "-checkOpening",
        "-checkDrill",
        "-checkStamina",
        "-checkBestiary",
        "-checkEncounters",
        "-checkPlayers",
        "-checkWeapons",
        "-checkResume",
        "-checkRoster",
        "-checkTime",
        "-checkMarkets",
        "-checkSales",
    };

    static IEnumerator Exercise()
    {
        startFrame = Time.frameCount;
        var args = Environment.GetCommandLineArgs();
        bool filming = Array.Exists(args, a => a.StartsWith("-capture", StringComparison.Ordinal));
        writeImages = filming || Array.IndexOf(args, "-screenshots") >= 0;
        var suites = new List<string>();
        foreach (string a in args)
        {
            if (a == "-checkAll")
            {
                suites.AddRange(Suites);
                break;
            }
            if (Array.IndexOf(Suites, a) >= 0 && !suites.Contains(a))
                suites.Add(a);
        }
        if (filming && suites.Count > 1)
            throw new ArgumentException("Use a separate invocation for recordings");
        if (suites.Count == 0)
            suites.Add("-checkBattle");
        Application.logMessageReceived += (_, _, level) =>
        {
            if (level == LogType.Error || level == LogType.Exception || level == LogType.Assert)
                failed = true;
        };
        if (!filming)
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
        }
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < suites.Count; i++)
        {
            frameLimit = 4500;
            startFrame = Time.frameCount;
            if (i > 0)
            {
                TownInventory.TestSnapshot = null;
                EditorSceneManager.LoadSceneInPlayMode(
                    "Assets/Farland/Battle.unity",
                    new UnityEngine.SceneManagement.LoadSceneParameters(
                        UnityEngine.SceneManagement.LoadSceneMode.Single
                    )
                );
                yield return null;
            }
            string[] flags = suites.Count == 1 ? args : new[] { suites[i] };
            foreach (var step in ExerciseOne(flags))
                yield return step;
            if (failed)
                throw new Exception("Runtime error in " + suites[i]);
            Debug.Log(
                $"Suite {suites[i]} passed in {watch.ElapsedMilliseconds}ms ({Time.frameCount - startFrame} frames)"
            );
            watch.Restart();
        }
    }

    static IEnumerable ExerciseOne(string[] flags)
    {
        Duel.PlainReplay = Array.IndexOf(flags, "-checkOpening") < 0;
        Time.captureDeltaTime = 1 / 30f;
        doc = UnityEngine.Object.FindAnyObjectByType<UIDocument>();
        screen = doc.GetComponent<BattleScreen>();
        screen.previewTownTime = TownPeriod.Day;
        arena = doc.rootVisualElement.Q<Arena>();
        camera = UnityEngine.Object.FindAnyObjectByType<Camera>();
        Resize(720, 1280);
        for (int i = 0; i < 14; i++)
            yield return null;
        if (Array.IndexOf(flags, "-checkRoster") >= 0)
        {
            foreach (var step in CheckRoster())
                yield return step;
            yield break;
        }
        if (Array.IndexOf(flags, "-checkMastery") >= 0)
        {
            foreach (var step in CheckMastery())
                yield return step;
            yield break;
        }
        bool techniquesFilm = Array.IndexOf(flags, "-captureTechniques") >= 0;
        if (techniquesFilm || Array.IndexOf(flags, "-checkTechniques") >= 0)
        {
            foreach (var step in CheckTechniques(techniquesFilm))
                yield return step;
            yield break;
        }
        bool careerFilm = Array.IndexOf(flags, "-captureCareer") >= 0;
        if (careerFilm || Array.IndexOf(flags, "-checkCareer") >= 0)
        {
            foreach (var step in CheckCareer(careerFilm))
                yield return step;
            yield break;
        }
        if (Array.IndexOf(flags, "-checkOpening") >= 0)
        {
            foreach (var step in CheckOpening())
                yield return step;
            yield break;
        }
        if (Array.IndexOf(flags, "-checkDrill") >= 0)
        {
            foreach (var step in CheckDrill())
                yield return step;
            yield break;
        }
        if (Array.IndexOf(flags, "-captureBoost") >= 0)
        {
            foreach (var step in CheckSuperBoost(true))
                yield return step;
            yield break;
        }
        if (Array.IndexOf(flags, "-checkBestiary") >= 0)
        {
            foreach (var step in CheckBestiary())
                yield return step;
            yield break;
        }
        if (Array.IndexOf(flags, "-checkStamina") >= 0)
        {
            foreach (var step in CheckStamina())
                yield return step;
            yield break;
        }
        if (Array.IndexOf(flags, "-checkResume") >= 0)
        {
            foreach (var step in CheckResume())
                yield return step;
            yield break;
        }
        bool playersFilm = Array.IndexOf(flags, "-capturePlayers") >= 0;
        if (playersFilm || Array.IndexOf(flags, "-checkPlayers") >= 0)
        {
            foreach (var step in CheckPlayers(playersFilm))
                yield return step;
            yield break;
        }
        bool autoFilm = Array.IndexOf(flags, "-captureAuto") >= 0;
        bool doubleFilm = Array.IndexOf(flags, "-captureDoubleBlow") >= 0;
        if (autoFilm || doubleFilm || Array.IndexOf(flags, "-checkAuto") >= 0)
        {
            frameLimit = 9000;
            foreach (var f in CheckAuto(autoFilm, doubleFilm))
                yield return f;
            yield break;
        }
        if (Array.IndexOf(flags, "-capturePreparation") >= 0)
        {
            foreach (var step in CheckHuntPreparation(true))
                yield return step;
            yield break;
        }
        bool tutorialFilm = Array.IndexOf(flags, "-captureTutorial") >= 0;
        // Registration through the tavern hunt and first unlocked expedition.
        if (tutorialFilm || Array.IndexOf(flags, "-checkTutorial") >= 0)
        {
            frameLimit = 10000;
            foreach (var step in CheckTutorial(tutorialFilm))
                yield return step;
            yield break;
        }
        bool worldFilm = Array.IndexOf(flags, "-captureWorld") >= 0;
        if (worldFilm || Array.IndexOf(flags, "-checkWorld") >= 0)
        {
            foreach (var step in CheckWorld(worldFilm))
                yield return step;
            yield break;
        }
        Press("newGame");
        yield return null;
        doc.rootVisualElement.Q<TextField>("playerName").value = "蒼の剣士";
        Press("nextProfile");
        yield return null;
        Press("joinWind");
        Press("affinityWind");
        yield return null;
        Press("startGame");
        yield return null;
        Press("skipGuide");
        yield return null;
        bool jobsFilm = Array.IndexOf(flags, "-captureJobs") >= 0;
        bool jobs = jobsFilm || Array.IndexOf(flags, "-checkJobs") >= 0;
        bool salesFilm = Array.IndexOf(flags, "-captureSales") >= 0;
        bool sales = salesFilm || Array.IndexOf(flags, "-checkSales") >= 0;
        bool timeFilm = Array.IndexOf(flags, "-captureTime") >= 0;
        bool timeCheck = timeFilm || Array.IndexOf(flags, "-checkTime") >= 0;
        // Later combat and sale fixtures use a funded shopping balance.
        if (!timeCheck && Array.IndexOf(flags, "-checkHunts") < 0)
            JsonUtility.FromJsonOverwrite("{\"gold\":300}", screen.ReplayInventory);
        if (!jobs && !sales)
        {
            // Combat fixtures pay for Strong Blow through the normal learn path. New game checks start with none.
            JsonUtility.FromJsonOverwrite(
                "{\"training\":[{\"job\":0,\"earned\":10}]}",
                screen.ReplayInventory
            );
            if (!screen.ReplayInventory.TryLearn(JobAbility.StrongBlow.Id))
                throw new Exception("Could not prepare the learned skill fixture");
        }
        screen.ReplaySeed = ExampleSeed;
        if (!screen.TryEnterTown(TownLayout.Start))
            throw new Exception("Template town unavailable");
        Resize(720, 1280);
        for (int i = 0; i < 42; i++)
            yield return null;
        var bgm = Array.Find(
            screen.GetComponents<AudioSource>(),
            a => a.clip && a.clip.name == "Meadow"
        );
        if (!bgm || !bgm.loop || bgm.clip.length < 60 || !bgm.isPlaying)
            throw new Exception("Town BGM failed");
        bool arrivalsFilm = Array.IndexOf(flags, "-captureEncounters") >= 0;
        if (arrivalsFilm || Array.IndexOf(flags, "-checkEncounterArt") >= 0)
        {
            frameLimit = 11000;
            foreach (var step in CheckArrivals(arrivalsFilm))
                yield return step;
            yield break;
        }
        if (Array.IndexOf(flags, "-captureStarChest") >= 0)
        {
            Duel.PlainReplay = false;
            var trip =
                ReadEncounterCases()?.trip ?? throw new Exception("Use -withEncounterFixtures");
            foreach (var step in CheckSkyRoundtrip(trip, true))
                yield return step;
            yield break;
        }
        if (Array.IndexOf(flags, "-captureRuins") >= 0)
        {
            foreach (var step in CheckWavesAndOmen(ReadEncounterCases(), true))
                yield return step;
            yield break;
        }
        bool songFilm = Array.IndexOf(flags, "-captureSiteMusic") >= 0;
        if (songFilm || Array.IndexOf(flags, "-checkSiteMusic") >= 0)
        {
            frameLimit = 6500;
            foreach (var step in CheckSiteMusic(songFilm))
                yield return step;
            yield break;
        }
        if (Array.IndexOf(flags, "-checkEncounters") >= 0)
        {
            // Screenshot runs also play the full titles for visits and phantom battles.
            if (writeImages)
                frameLimit = 7500;
            foreach (var step in CheckEncounters())
                yield return step;
            yield break;
        }
        bool weapons =
            Array.IndexOf(flags, "-captureWeapons") >= 0
            || Array.IndexOf(flags, "-checkWeapons") >= 0;
        bool rareFilm = Array.IndexOf(flags, "-captureRare") >= 0;
        if (weapons || rareFilm || Array.IndexOf(flags, "-checkRare") >= 0)
        {
            foreach (
                var frame in CheckSpecial(
                    weapons,
                    rareFilm || Array.IndexOf(flags, "-captureWeapons") >= 0
                )
            )
                yield return frame;
            yield break;
        }
        if (sales)
        {
            foreach (var frame in CheckSalesScreen(salesFilm))
                yield return frame;
            yield break;
        }
        if (jobs)
        {
            if (!jobsFilm)
                WithFullRules(() => ExportTraining(TownLayout.Load(TownLayout.Start).field));
            foreach (var frame in CheckJobScreen(jobsFilm))
                yield return frame;
            yield break;
        }
        if (timeCheck)
        {
            foreach (var frame in CheckTimeOfDay(timeFilm))
                yield return frame;
            yield break;
        }
        bool marketFilm = Array.IndexOf(flags, "-captureMarkets") >= 0;
        if (marketFilm || Array.IndexOf(flags, "-checkMarkets") >= 0)
        {
            foreach (var frame in CheckMarketTravel(marketFilm))
                yield return frame;
            yield break;
        }
        if (Array.IndexOf(flags, "-checkHunts") >= 0)
        {
            foreach (var step in CheckHunts())
                yield return step;
            yield break;
        }
        if (Array.IndexOf(flags, "-checkSanctuary") >= 0)
        {
            foreach (var step in CheckSanctuary(bgm))
                yield return step;
            yield break;
        }
        bool mineFilm = Array.IndexOf(flags, "-captureMine") >= 0;
        if (mineFilm || Array.IndexOf(flags, "-checkMine") >= 0)
        {
            foreach (var frame in CheckMine(bgm, mineFilm))
                yield return frame;
            yield break;
        }
        bool fieldFilm = Array.IndexOf(flags, "-captureField") >= 0;
        if (fieldFilm || Array.IndexOf(flags, "-checkField") >= 0)
        {
            foreach (var frame in CheckField(bgm, fieldFilm))
                yield return frame;
            yield break;
        }
        bool film = Array.IndexOf(flags, "-captureTown") >= 0;
        if (film)
            recorder = new ReplayCapture("Logs/town-replay");
        Capture("town");
        CheckTownSummary();
        if (screen.Player.Experience != 0 || screen.Player.Level != 1)
            throw new Exception("Unexpected saved state in batch mode");
        var marker = doc.rootVisualElement.Q<Button>("resident0");
        var anchor = marker.worldBound.center;
        var map = TownLayout.Load(TownLayout.Start);
        foreach (var frame in CheckIdle(map))
            yield return frame;
        if (Vector2.Distance(marker.worldBound.center, anchor) > .5f)
            throw new Exception("Idle gesture moved the interaction point");
        Capture("gesture");
        if (!film)
            foreach (var frame in CheckFieldFocus(map))
                yield return frame;
        foreach (var site in map.facilities)
        {
            bool enabled = doc.rootVisualElement.Q<Button>(site.id) != null;
            if (enabled != (site.service != TownLayout.Service.Reserved))
                throw new Exception("Facility status mismatch: " + site.caption);
        }
        // Inspect the edges of the same map with real pointer capture.
        if (film)
            for (int i = 0; i < 104; i++)
                yield return null;
        foreach (var frame in CheckStatusScreen(film))
            yield return frame;
        if (!bgm.isPlaying || marker.worldBound.center != anchor)
            throw new Exception("Opening status changed the music or map position");
        if (film)
            for (int i = 0; i < 32; i++)
                yield return null;
        foreach (var step in Pan(80, film))
            yield return step;
        if (marker.worldBound.center.x < anchor.x + 60)
            throw new Exception("Town drag did not move the map");
        Capture("west");
        if (film)
            for (int i = 0; i < 20; i++)
                yield return null;
        foreach (var step in Pan(-160, film))
            yield return step;
        Capture("east");
        if (marker.worldBound.center.x > anchor.x - 60)
            throw new Exception("Town drag did not reach the east");
        if (film)
            for (int i = 0; i < 20; i++)
                yield return null;
        foreach (var step in Pan(80, film))
            yield return step;
        if (Vector2.Distance(marker.worldBound.center, anchor) > 1)
            throw new Exception("Town markers drifted");
        if (film)
            for (int i = 0; i < 46; i++)
                yield return null;
        else
        {
            foreach (var (w, h) in new[] { (720, 1280), (720, 1560), (768, 1024), (1280, 720) })
            {
                Resize(w, h);
                for (int i = 0; i < 6; i++)
                    yield return null;
                Capture("town" + w);
                Press("heroPortrait");
                for (int i = 0; i < 4; i++)
                    yield return null;
                Capture("status" + w);
                CheckStatusValues(map);
                var root = doc.rootVisualElement;
                if (
                    root.Q("statusDefense").worldBound.yMax
                    > root.Q("statusActions").worldBound.yMin + 1
                )
                    throw new Exception($"Status details obscured at {w}x{h} by {root.Q("statusDefense").worldBound.yMax - root.Q("statusActions").worldBound.yMin:0.#}");
                Press("back");
                yield return null;
                Press("storefront");
                yield return null;
                Capture("shop" + w);
                Press("back");
                yield return null;
            }
            Resize(720, 1280);
            for (int i = 0; i < 6; i++)
                yield return null;
        }
        for (int id = 2; id > 0; id--)
        {
            Press("resident" + id);
            yield return null;
            Capture("speaker" + id);
            if (film)
                for (int i = 0; i < 54; i++)
                    yield return null;
            Press("back");
            yield return null;
            if (film)
                for (int i = 0; i < 15; i++)
                    yield return null;
        }
        if (film)
        {
            Press("inn");
            for (int i = 0; i < 27; i++)
                yield return null;
        }
        Press("resident0");
        yield return null;
        if (film)
            for (int i = 0; i < 49; i++)
                yield return null;
        Press("more");
        yield return null;
        Capture("dialogue");
        if (film)
            for (int i = 0; i < 69; i++)
                yield return null;
        if (!film)
        {
            Press("people");
            yield return null;
            Capture("people");
        }
        Press("back");
        yield return null;
        if (film)
            for (int i = 0; i < 24; i++)
                yield return null;
        Press("storefront");
        yield return null;
        if (film)
            for (int i = 0; i < 61; i++)
                yield return null;
        Press("item1");
        for (int frame = 0; frame < (film ? 42 : 3); frame++)
            yield return null;
        Capture("starter-shop");
        var starter = doc.rootVisualElement;
        if (
            starter.Query<Button>(className: "stock").ToList().Count is < 6 or > 12
            || starter.Q("kindSword") == null
            || starter.Q("kindKnife") == null
            || starter.Q("kindHammer") != null
            || starter.Q("kindSpear") != null
            || starter.Q("kindStaff") != null
        )
            throw new Exception("Haarlen should only display swords and knives");
        Press("back");
        yield return null;
        if (!film)
        {
            foreach (var frame in VisitSeller(ItemId.SpringStaff))
                yield return frame;
            Press("shop");
            yield return null;
            Press("item4");
            yield return null;
            Capture("staff");
            var root = doc.rootVisualElement;
            var values = root.Q("results").Query<Label>("metricValue").ToList();
            if (
                !values[0].text.Contains("125%")
                || !root.Q("attacks").Query<Label>("metricValue").ToList()[3].text
                    .Contains($"{CombatStats.Affinity(Element.Water, Element.Wind)}%")
                || !root.Q<Label>("gearHint").text.Contains("若葉竜")
                || !root.Q("attacks").Query<Label>("metricValue").ToList()[1].text.Contains("15%")
            )
                throw new Exception("Staff skill preview failed");
            Press("back");
            yield return null;
        }
        foreach (var frame in VisitSeller(ItemId.SmithHammer, film))
            yield return frame;
        Press("shop");
        for (int i = 0; i < (film ? 30 : 2); i++)
            yield return null;
        Press("item2");
        yield return null;
        Capture("shop");
        string hint = doc.rootVisualElement.Q<Label>("gearHint").text;
        if (
            doc.rootVisualElement.Q<Label>("gearEffect").text != "威力 18"
            || !hint.Contains("14 ＋ 威力 18 ＝ 32")
            || hint.Contains("× 街")
        )
            throw new Exception($"Shop is not showing flat power: {hint}");
        if (
            doc.rootVisualElement.Q<Label>("wallet").text != "300 G"
            || screen.Equipment.Weapon.Id != ItemId.ShortSword
        )
            throw new Exception("Preview purchased gear");
        if (film)
            for (int i = 0; i < 46; i++)
                yield return null;
        Press("buy");
        yield return null;
        if (
            doc.rootVisualElement.Q<Label>("wallet").text != "120 G"
            || screen.Equipment.Weapon.Id != ItemId.ShortSword
            || doc.rootVisualElement.Q<Button>("buy") != null
            || doc.rootVisualElement.Q<Button>("item2").Q<Label>("price").text != "所持"
        )
            throw new Exception("Purchase equipped the item or failed to store it");
        Capture("bought");
        if (!film)
        {
            Press("item" + (int)ItemId.ForgeHammer);
            yield return null;
            if (doc.rootVisualElement.Q<Button>("buy").enabledSelf)
                throw new Exception("Unfunded purchase enabled");
        }
        if (film)
        {
            for (int i = 0; i < 42; i++)
                yield return null;
            Press("slotArmor");
            for (int i = 0; i < 60; i++)
                yield return null;
            Press("slotAccessory");
            for (int i = 0; i < 60; i++)
                yield return null;
        }
        Press("back");
        for (int i = 0; i < (film ? 23 : 1); i++)
            yield return null;
        foreach (var frame in VisitTown(TownLayout.Start, film))
            yield return frame;
        Press("equipment");
        for (int i = 0; i < (film ? 33 : 1); i++)
            yield return null;
        Press("item2");
        for (int i = 0; i < (film ? 45 : 1); i++)
            yield return null;
        Capture("inventory");
        Press("equip");
        yield return null;
        if (
            screen.Equipment.Weapon.Id != ItemId.SmithHammer
            || doc.rootVisualElement.Q<Button>("equip").enabledSelf
        )
            throw new Exception("Inventory did not equip the hammer");
        if (film)
        {
            for (int i = 0; i < 43; i++)
                yield return null;
            Press("back");
            for (int i = 0; i < 37; i++)
                yield return null;
            recorder.Dispose();
            recorder = null;
            Press("equipment");
            yield return null;
        }
        Press("item0");
        yield return null;
        Press("equip");
        yield return null;
        Press("back");
        yield return null;
        Press("depart");
        yield return null;
        Capture("departure");
        StartFixedDuel();
        for (int i = 0; i < 4; i++)
            yield return null;
        if (bgm.isPlaying)
            throw new Exception("Town music in battle");
        if (screen.TryEnterTown(TownLayout.Start))
            throw new Exception("Town switch during combat");
        CheckHUD(SparringPartner);
        Capture("idle");
        var slashButton = doc.rootVisualElement.Q<Button>("slash");
        if (slashButton.resolvedStyle.height < 80 || slashButton.worldBound.y < 1000)
            throw new Exception("The battle HUD stylesheet was not applied");
        if (Array.IndexOf(flags, "-checkWeaponPoses") >= 0)
        {
            var config = new SerializedObject(screen);
            var defaults = config.FindProperty("useCharacterWeapons");
            defaults.boolValue = false;
            for (int w = 1; w <= 4; w++)
            {
                config.FindProperty("heroWeapon").enumValueIndex = w;
                config.FindProperty("rivalWeapon").enumValueIndex = 5 - w;
                config.ApplyModifiedPropertiesWithoutUndo();
                yield return null;
                yield return null;
                Capture("weapon" + w);
            }
            defaults.boolValue = true;
            config.ApplyModifiedPropertiesWithoutUndo();
        }
        if (Array.IndexOf(flags, "-captureReplay") >= 0)
        {
            recorder = new ReplayCapture();
        }
        for (int i = 0; i < 27; i++)
            yield return null;
        Press("slash");
        if (Rival != "145 / 145")
            throw new Exception("Early HP update");
        while (arena.Elapsed < -.28f)
            yield return null;
        Capture("prepare");
        while (arena.Elapsed < -.12f)
            yield return null;
        Capture("dash");
        while (arena.Elapsed < .025f)
            yield return null;
        Capture("hit");
        if (Rival != "120 / 145")
            throw new Exception("Strike failed");
        while (arena.Elapsed < .18f)
            yield return null;
        Capture("slash");
        while (!arena.Action.Enemy || arena.Elapsed < .05f)
            yield return null;
        Capture("counter");
        while (arena.Active)
            yield return null;
        if (HP != "78 / 90")
            throw new Exception("Counter failed");
        // Strong Blow starts full and stays full until it is used.
        CheckCharge(Duel.StrongBlowCharges);
        Capture("charging");
        for (int i = 0; i < 12; i++)
            yield return null;
        Press("slash");
        while (arena.Active)
            yield return null;
        for (int i = 0; i < 16; i++)
            yield return null;
        CheckCharge(Duel.StrongBlowCharges);
        Capture("danger");
        if (recorder == null)
        {
            foreach (
                var (width, height) in new[] { (720, 1560), (768, 1024), (1280, 720), (720, 1280) }
            )
            {
                Resize(width, height);
                for (int i = 0; i < 6; i++)
                    yield return null;
                CheckCharge(Duel.StrongBlowCharges);
                Capture($"ready{width}x{height}");
            }
        }
        for (int i = 0; i < 37; i++)
            yield return null;
        var odds = doc.rootVisualElement.Q<Label>("debuffOdds");
        if (
            odds.resolvedStyle.display != DisplayStyle.Flex
            || !odds.text.Contains("敵を弱体化 30%")
            || !odds.text.Contains("自分が弱体化 30%")
        )
            throw new Exception("Debuff chances missing from preview");
        Press("strongBlow");
        while (arena.Time < .31f)
            yield return null;
        CheckChargeHidden();
        Capture("cutin");
        var rivalEffect = doc.rootVisualElement.Q<Label>("rivalEffect");
        if (rivalEffect.text != "")
            throw new Exception("Debuff shown before impact");
        while (arena.Elapsed < .05f)
            yield return null;
        Capture("nova");
        if (
            Rival != "55 / 145"
            || MP != "38 / 50"
            || doc.rootVisualElement.Q<Label>("rivalMp").text != "30 / 30"
            || !rivalEffect.text.Contains("残り3ターン")
        )
            throw new Exception("StrongBlow failed");
        while (arena.Elapsed < .21f)
            yield return null;
        Capture("burst");
        while (!arena.Action.Enemy || arena.Time < .31f)
            yield return null;
        Capture("red");
        while (arena.Active)
            yield return null;
        if (
            HP != "39 / 90"
            || doc.rootVisualElement.Q<Label>("rivalMp").text != "20 / 30"
            || !rivalEffect.text.Contains("残り2ターン")
        )
            throw new Exception("StrongBlow did not weaken the first counter");
        CheckCharge(0);
        Capture("rival-weakened");
        for (int i = 0; i < 12; i++)
            yield return null;
        Press("slash");
        while (arena.Active)
            yield return null;
        if (Rival != "35 / 145")
            throw new Exception("Unexpected HP after Strong Blow");
        Press("slash");
        while (arena.Active)
            yield return null;
        if (Rival != "22 / 145")
            throw new Exception("Unexpected HP before the final hit");
        Press("slash");
        while (arena.Elapsed < .09f)
            yield return null;
        if (
            arena.Action.Before != 22
            || arena.Action.Damage != 24
            || arena.Action.After != 0
            || Rival != "0 / 145"
            || doc.rootVisualElement.Q<Label>("damagePopup").text != "24"
        )
            throw new Exception("Finishing damage truncated to the remaining HP");
        Capture("finishing-hit");
        while (arena.Elapsed < .49f)
            yield return null;
        Capture("fallen");
        while (arena.Active)
            yield return null;
        for (int i = 0; i < 12; i++)
            yield return null;
        CheckRewards(SparringPartner);
        Capture("coins");
        for (int i = 0; i < 35; i++)
            yield return null;
        CheckRewardAudio(false);
        CheckBattleExperience();
        Capture("victory");
        recorder?.Dispose();
        recorder = null;
        if (Rival != "0 / 145" || HP != "15 / 90" || screen.Player.Experience != 26)
            throw new Exception("Victory failed");

        Press("next");
        yield return null;
        if (!bgm.isPlaying)
            throw new Exception("Missing music after return");
        if (
            doc.rootVisualElement.Q<Label>("wallet").text != "220 G"
            || screen.Player.Experience != 26
        )
            throw new Exception("Victory reward failed");
        Capture("town-reward");
        if (screen.CurrentHp != 15 || screen.CurrentMp != 38)
            throw new Exception("HP or MP reset before visiting the inn");
        foreach (var frame in CheckInnVisit(220, "innMenu", true))
            yield return frame;
        screen.ReplaySeed = 27;
        Press("depart");
        yield return null;
        StartFixedDuel();
        yield return null;
        if (HP != "90 / 90" || MP != "50 / 50" || Rival != "145 / 145")
            throw new Exception("Restart failed");
        Press("slash");
        yield return null;
        screen.SendMessage("Play", Move.Slash);
        Press("next");
        yield return null;
        if (HP != "65 / 90" || Rival != "120 / 145")
            throw new Exception("Skip or double input failed");
        Press("speed");
        yield return null;
        if (
            doc.rootVisualElement.Q<Button>("speed").text != "× 2"
        )
            throw new Exception("Speed toggle failed");
        screen.SendMessage("Play", Move.Slash);
        screen.SendMessage("Finish");
        int before = Time.frameCount;
        screen.SendMessage("Play", Move.Slash);
        while (!arena.Action.Enemy || arena.Elapsed < .045f)
            yield return null;
        Capture("heavy_counter");
        while (arena.Active)
            yield return null;
        if (Time.frameCount - before > 52 || HP != "22 / 90")
            throw new Exception("Double-speed heavy strike failed");
        if (
            !doc.rootVisualElement.Q<Label>("heroEffect").text.Contains("残り3ターン")
            || slashButton.text != "攻撃"
            || !doc.rootVisualElement.Q<Button>("strongBlow").enabledSelf
        )
            throw new Exception("Weakened hero skill and command check failed");
        CheckCharge(Duel.StrongBlowCharges);
        Capture("hero-weakened");
        screen.SendMessage("Play", Move.Slash);
        while (arena.Active)
            yield return null;
        yield return null;
        Capture("defeat");
        if (HP != "0 / 90")
            throw new Exception("Defeat failed");
        Press("speed");
        Press("next");
        yield return null;
        if (screen.CurrentHp != 1 || screen.CurrentMp != 50)
            throw new Exception("Defeat must return to town at one HP");
        foreach (var frame in CheckInnVisit(215, "inn"))
            yield return frame;
        foreach (var frame in CheckDebuffScreen())
            yield return frame;
        foreach (var frame in CheckInnVisit(210))
            yield return frame;
        Press("equipment");
        yield return null;
        Press("item2");
        yield return null;
        Press("equip");
        yield return null;
        Press("back");
        yield return null;
        foreach (var frame in CheckTownCatalog())
            yield return frame;
        if (
            screen.Player.Experience != 26
            || doc.rootVisualElement.Q<Label>("wallet").text != "205 G"
        )
            throw new Exception("Defeat or map change modified rewards");
        foreach (var frame in CheckLevelUp())
            yield return frame;
        foreach (var frame in CheckEquipmentScreen())
            yield return frame;
        foreach (var frame in CheckWeaponActions())
            yield return frame;
        foreach (var frame in CheckCamping())
            yield return frame;
        Press("depart");
        yield return null;
        StartFixedDuel();
        yield return null;
        if (
            HP != "102 / 102"
            || MP != "42 / 56"
            || new SerializedObject(screen).FindProperty("heroWeapon").enumValueIndex != 2
        )
            throw new Exception("Re-equipping a purchased weapon failed");
        Resize(720, 1560);
        for (int i = 0; i < 8; i++)
            yield return null;
        Capture("tall");
        Resize(768, 1024);
        for (int i = 0; i < 8; i++)
            yield return null;
        Capture("tablet");
        screen.SendMessage("Play", Move.Slash);
        while (arena.Elapsed < .04f)
            yield return null;
        Capture("tablet_hit");
        screen.SendMessage("Finish");
        Resize(1280, 720);
        for (int i = 0; i < 8; i++)
            yield return null;
        Capture("wide");
        foreach (var frame in CheckLowMana())
            yield return frame;
    }

    static IEnumerable CheckLevelUp()
    {
        screen.ReplaySeed = 3;
        for (int win = 2; win <= 4; win++)
        {
            // Buy the plate on the way home before the level-up so the gain summary is visible.
            if (win == 4)
                foreach (var frame in BuyPlate())
                    yield return frame;
            Press("depart");
            yield return null;
            StartFixedDuel();
            yield return null;
            foreach (var action in new[] { "slash", "slash", "strongBlow", "slash" })
            {
                Press(action);
                yield return null;
                Press("next");
                yield return null;
            }
            if (screen.Player.Experience != win * 26)
                throw new Exception("Skips changed the XP award");
            if (win == 4)
            {
                for (int i = 0; i < 8; i++)
                    yield return null;
                CheckRewardAudio(true);
                CheckPromotion();
                CheckRewards(SparringPartner);
                Capture("duel-promotion");
            }
            Press("next");
            yield return null;
            if (win < 4)
            {
                Press("innMenu");
                yield return null;
            }
        }
        var root = doc.rootVisualElement;
        if (
            root.Q<Label>("wallet").text != "245 G"
            || root.Q<Label>("level").text != "Lv. 2"
            || root.Q<Label>("townMessage").text.Contains("速さ")
            || root.Q<Label>("townMP").text != "MP  38 / 53"
            || !root.Q<Label>("townMessage").text.Contains("Lv. 1")
        )
            throw new Exception("Level up was not reflected on the town screen");
        Capture("level-up");
        CheckTownSummary();
        Press("heroPortrait");
        yield return null;
        if (
            root.Q<Label>("power").text != "33"
            || root.Q<Label>("townSpeed").text != "10"
            || !root.Q("levelGains").Query<Label>("gain").ToList().Exists(l => l.text == "速さ +1")
        )
            throw new Exception("Level gains missing on status screen");
        Capture("status-level-up");
        Press("back");
        yield return null;
        Debug.Log("Player progression checks passed");
    }

    static IEnumerable CheckIdle(TownLayout map)
    {
        var square = GameObject.Find(map.name + " Square").transform;
        var meshes = Array.ConvertAll(
            map.residents,
            npc => square.Find(npc.caption).GetComponent<MeshFilter>().sharedMesh
        );
        var before = Array.ConvertAll(meshes, mesh => mesh.vertices);
        for (int frame = 0; frame < 72; frame++)
        {
            yield return null;
            if ((frame + 1) % 12 != 0)
                continue;
            for (int i = 0; i < meshes.Length; i++)
            {
                var after = meshes[i].vertices;
                if (before[i][0] != after[0] || before[i][^1] == after[^1])
                    throw new Exception(
                        "Idle pose stopped or feet drifted: " + map.residents[i].caption
                    );
                before[i] = after;
            }
        }
    }

    static IEnumerable CheckFieldFocus(TownLayout map)
    {
        var root = doc.rootVisualElement;
        foreach (var button in root.Q("field").Query<Button>().ToList())
        {
            button.Focus();
            yield return null;
            if (button.focusController.focusedElement != button)
                throw new Exception("Cannot focus " + button.name);
            AssertTransparent(button, "focus");
            var mouse = new Event
            {
                type = EventType.MouseMove,
                mousePosition = button.worldBound.center,
                button = 0,
                clickCount = 1,
            };
            using (var move = PointerMoveEvent.GetPooled(mouse))
                button.SendEvent(move);
            yield return null;
            Capture("hover-" + button.name);
            AssertTransparent(button, "hover");
            // Travel replaces the entire screen. Its click is tested during the catalog tour.
            if (
                Array.Exists(
                    map.facilities,
                    site => site.service == TownLayout.Service.Travel && site.id == button.name
                )
            )
                continue;
            mouse.type = EventType.MouseDown;
            using (var down = PointerDownEvent.GetPooled(mouse))
                button.SendEvent(down);
            yield return null;
            Capture("press-" + button.name);
            AssertTransparent(button, "press");
            mouse.type = EventType.MouseUp;
            using (var up = PointerUpEvent.GetPooled(mouse))
                button.SendEvent(up);
            yield return null;
            if (
                !Array.Exists(
                    map.facilities,
                    site => site.service == TownLayout.Service.Inn && site.id == button.name
                )
            )
            {
                Press("back");
                yield return null;
            }
            AssertTransparent(button, "return");
        }
        Debug.Log("Town field focus, hover and press checks passed");
    }

    static void AssertTransparent(Button button, string state)
    {
        var s = button.resolvedStyle;
        if (
            s.backgroundColor.a > 0
            || s.backgroundImage.texture
            || s.borderLeftWidth + s.borderRightWidth + s.borderTopWidth + s.borderBottomWidth > 0
        )
            throw new Exception(
                $"{button.name} has a visible hit area on {state}: {s.backgroundColor}"
            );
    }

    static IEnumerable CheckTownCatalog()
    {
        var ids = TownAssets.Ids();
        var root = doc.rootVisualElement;
        var music = Array.Find(screen.GetComponents<AudioSource>(), source => source.loop);
        if (ids.Length == 0 || screen.TryEnterTown("") || screen.CurrentTown != TownLayout.Start)
            throw new Exception("Invalid town changed the map");
        foreach (var id in ids)
        {
            foreach (var frame in VisitTown(id))
                yield return frame;
            for (int frame = 0; frame < 5; frame++)
                yield return null;
            var map = TownLayout.Load(id);
            if (
                screen.CurrentTown != id
                || root.Q<Label>("townTitle").text != map.title
                || root.Q<Label>("wallet").text != "205 G"
                || music.clip != map.music
                || music.isPlaying != (map.music != null)
                || root.Query("town").ToList().Count != 1
                || root.Query<Button>(className: "townNpc").ToList().Count != map.residents.Length
            )
                throw new Exception("Area transition failed for " + id);
            CheckTownSummary();
            Press("heroPortrait");
            yield return null;
            CheckStatusValues(map);
            Press("back");
            yield return null;
            Press("equipment");
            yield return null;
            if (
                root.Q<Button>("item2")?.Q<Label>("price")?.text != "装備中"
                || root.Q<Button>("item0")?.Q<Label>("price")?.text != "所持"
                || root.Q<Button>("item1") != null
                || !root.Q<Label>("gearHint").text.Contains($"速さ {map.PreviewFoe.Stats.Speed}")
                || root.Q("rates").Query<Label>("metricValue").ToList()[2].text
                    != $"{map.Preview(screen.Player, screen.Equipment).HitRate}%"
            )
                throw new Exception("Equipment depends on local stock in " + id);
            Press("back");
            yield return null;
            if (map.residents.Length > 3)
            {
                Press("resident0");
                yield return null;
                for (int i = 1; i < map.residents[0].dialogue.Length; i++)
                {
                    Press("more");
                    yield return null;
                }
                Press("people");
                yield return null;
                if (
                    root.Q<ScrollView>("roster") == null
                    || root.Query<Button>(className: "resident").ToList().Count
                        != map.residents.Length
                )
                    throw new Exception("Incomplete roster in " + id);
                Press("back");
                yield return null;
            }
            var shop = Array.Find(map.facilities, f => f.service == TownLayout.Service.Equipment);
            if (shop != null)
            {
                Press("shop");
                yield return null;
                foreach (var offer in MarketCatalog.Shared.Stock(map, shop))
                {
                    var item = root.Q<Button>("item" + (int)offer.item);
                    if (item == null)
                    {
                        Press("slot" + Gear.Find(offer.item).Slot);
                        yield return null;
                        item = root.Q<Button>("item" + (int)offer.item);
                    }
                    if (
                        item == null
                        || (
                            offer.item == ItemId.SmithHammer
                            && item.Q<Label>("price").text != "装備中"
                        )
                    )
                        throw new Exception("Inventory not shared in " + id);
                    if (
                        offer.item == ItemId.WatchKnife
                        && !item.Q<Label>("price").text.EndsWith(offer.price + " G")
                    )
                        throw new Exception("Incorrect local price in " + id);
                }
                Press("back");
                yield return null;
            }
            var gate = Array.Find(map.facilities, f => f.service == TownLayout.Service.Travel);
            if (gate != null)
            {
                Press(gate.id);
                yield return null;
                if (screen.CurrentTown != gate.destination)
                    throw new Exception("Wrong destination in " + id);
            }
        }
        foreach (var step in VisitTown(TownLayout.Start))
            yield return step;
        for (int i = 0; i < 6; i++)
            yield return null;
        Debug.Log($"Town catalog checks passed: {ids.Length} maps");
    }

    static IEnumerable Pan(float pixels, bool film)
    {
        var field = doc.rootVisualElement.Q("field");
        Vector2 from = new(360, 880);
        if (field.panel.Pick(from) != field)
            throw new Exception("Map is blocked");
        var mouse = new Event
        {
            type = EventType.MouseDown,
            mousePosition = from,
            button = 0,
        };
        using (var down = PointerDownEvent.GetPooled(mouse))
            field.SendEvent(down);
        yield return null;
        int frames = film ? (int)(Mathf.Abs(pixels) * .27f) : 3;
        for (int j = 1; j <= frames; j++)
        {
            mouse.type = EventType.MouseDrag;
            mouse.mousePosition =
                from + Vector2.right * Mathf.SmoothStep(0, pixels, (float)j / frames);
            using (var move = PointerMoveEvent.GetPooled(mouse))
                field.SendEvent(move);
            yield return null;
        }
        mouse.type = EventType.MouseUp;
        using (var up = PointerUpEvent.GetPooled(mouse))
            field.SendEvent(up);
        yield return null;
    }

    // Fixed HP and turn order for combat regression cases, with no player-facing route.
    static readonly Opponent SparringPartner = Opponent.Pursuer(Element.Fire, 12, 10);

    static void StartFixedDuel()
    {
        if (doc.rootVisualElement.Q<Button>("grassland") == null || doc.rootVisualElement.Q("bridge") != null)
            throw new Exception("Expected a field selector without the retired duel");
        screen.ReplayDuel(SparringPartner);
    }

    static void Press(string name, string targetName = null, Vector2? tapPosition = null)
    {
        var button = doc.rootVisualElement.Q<Button>(name);
        // Battles have no skip. The old "next" press during a turn now checks that no
        // button is offered, then fast-forwards the turn for the test only.
        if (name == "next" && screen != null && screen.Animating)
        {
            if (
                button.resolvedStyle.visibility != Visibility.Hidden
                || doc.rootVisualElement.Q("commands").resolvedStyle.display != DisplayStyle.None
                || doc.rootVisualElement.Q<Button>("continue").resolvedStyle.display
                    != DisplayStyle.None
            )
                throw new Exception("A button is offered during a turn");
            screen.SendMessage("Finish");
            return;
        }
        if (
            button == null
            || !button.enabledInHierarchy
            || button.resolvedStyle.display == DisplayStyle.None
        )
            throw new Exception($"Button unavailable: {name}");
        Vector2 point =
            tapPosition ?? (targetName == null ? button : button.Q(targetName)).worldBound.center;
        var target = button.panel.Pick(point);
        if (target != button && !button.Contains(target))
            throw new Exception($"{name} blocked by {target?.name} at {point}");
        var mouse = new Event
        {
            type = EventType.MouseDown,
            mousePosition = point,
            button = 0,
            clickCount = 1,
        };
        using var down = PointerDownEvent.GetPooled(mouse);
        button.SendEvent(down);
        mouse.type = EventType.MouseUp;
        using var up = PointerUpEvent.GetPooled(mouse);
        button.SendEvent(up);
    }

    static void Resize(int w, int h)
    {
        var old = target;
        target = new RenderTexture(w, h, 24);
        doc.panelSettings.targetTexture = target;
        camera.targetTexture = target;
        if (old)
            UnityEngine.Object.Destroy(old);
        if (buffer)
            UnityEngine.Object.Destroy(buffer);
        buffer = new Texture2D(w, h, TextureFormat.RGB24, false);
    }

    // Only write presentation artifacts on request. Pixel assertions always call ReadFrame directly.
    static void Capture(string name)
    {
        InspectText(name);
        if (writeImages)
            File.WriteAllBytes($"Logs/{name}.png", ReadFrame().EncodeToPNG());
    }

    static Texture2D ReadFrame()
    {
        var old = RenderTexture.active;
        RenderTexture.active = target;
        try
        {
            buffer.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            return buffer;
        }
        finally
        {
            RenderTexture.active = old;
        }
    }
}
