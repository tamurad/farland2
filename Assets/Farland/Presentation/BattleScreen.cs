using System.Collections.Generic;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public sealed partial class BattleScreen : MonoBehaviour
{
    [SerializeField]
    Camera stageCamera;

    [SerializeField]
    CharacterDefinition heroCharacter,
        rivalCharacter;

    [SerializeField]
    WeaponKind heroWeapon,
        rivalWeapon;

    [SerializeField]
    bool useCharacterWeapons = true;
    Duel duel;
    VisualElement root,
        hud,
        vitals,
        rewards,
        levelUp;
    UnitStats displayHero;
    Arena arena;

    [SerializeField, TownId]
    string startingTown = TownLayout.Start;

    [
        SerializeField,
        Tooltip("新規プレイヤーの初期職業。セーブがある場合は記録された職業を使用します。")
    ]
    Job startingJob = Job.Apprentice;
    TownScreen town;
    HomeScreen home;
    RecruitGuide guide;
    WeaponKind initialWeapon;
    TownInventory inventory;
    public PlayerStats Player => inventory.Stats;
    public int CurrentHp => inventory.CurrentHp;
    public int CurrentMp => inventory.CurrentMp;
    public Loadout Equipment => inventory.Equipment;
#if UNITY_EDITOR
    public int? ReplaySeed { private get; set; }
    public bool ReplayGolden { private get; set; }
    public TownInventory ReplayInventory => Application.isBatchMode ? inventory : null;
    public Opponent CurrentFoe => duel?.Foe;
    public AudioSource ReplayResultAudio => resultSound;
    public AudioSource ReplayRevealAudio => revealSound;
    public AudioSource ReplayAutoStopAudio => autoStopSound;
    public AudioSource ReplayBoostAudio => boostMusic;

    [Tooltip("街の時間帯を再生中に確認します。ビルドでは常に端末の現地時刻を使います。")]
    public TownPeriod previewTownTime;
#endif
    TownPeriod localPeriod;
    float nextClockCheck;
    TownPeriod LocalPeriod
    {
        get
        {
#if UNITY_EDITOR
            if (previewTownTime != TownPeriod.Auto)
                return previewTownTime;
#endif
            if (localPeriod == TownPeriod.Auto || Time.realtimeSinceStartup >= nextClockCheck)
            {
                localPeriod = TownClock.AtHour(System.DateTime.Now.Hour);
                nextClockCheck = Time.realtimeSinceStartup + 1;
            }
            return localPeriod;
        }
    }
    public string CurrentTown => town?.Id;
    bool inTown;
    long departureGold;
    int wins;
    PlayerStats departureStats;

    // Keep the selected map for the whole run, including after a special encounter.
    FieldLayout activeField;
    bool InField => activeField != null;
    bool CanContinue => InField && duel.Foe.QuestId == null && duel.Rival == 0;
    Label popup;
    AudioSource sound,
        music,
        revealSound,
        resultSound,
        autoStopSound;
    readonly Dictionary<string, AudioClip> clips = new();
    IReadOnlyList<Strike> sequence;

    // A turn is still playing. Players cannot skip it; tests fast-forward with Finish.
    public bool Animating => sequence != null;
    int index;
    bool hit,
        swung,
        fleeFailed,
        ambushed,
        victoryPlayed;
    bool CharacterPromoted => duel.Rival == 0 && Player.Level > duel.Player.Level;
    bool JobPromoted => duel.Rival == 0 && Player.Training.Level > duel.Player.Training.Level;
    float playbackSpeed = 1;

    Button Button(string id) => root.Q<Button>(id);

    Label Label(string id) => root.Q<Label>(id);

    void OnEnable()
    {
        playbackSpeed = 1;
        sound = GetComponent<AudioSource>();
        foreach (
            var name in new[]
            {
                "attack",
                "damage",
                "critical",
                "Victory",
                "encount",
                "lvup",
                "battle_end",
                "Treasure",
                "CoinShower",
                "JewelShower",
                "Parry",
                "Rest",
                "Purchase",
                "Equip",
                "miss",
            }
        )
            clips[name] = Resources.Load<AudioClip>(name);
        root = GetComponent<UIDocument>().rootVisualElement;
        root.Clear();
        Resources.Load<VisualTreeAsset>("Battle").CloneTree(root);
        hud = root.Q("hud");
        levelUp = hud.Q("levelUp");
        rewards = hud.Q("rewards");
        vitals = hud.Q("vitals");
        foreach (var side in new[] { "hero", "rival" })
        {
            vitals.Q(side + "AttackIcon").generateVisualContent += StatIcons.Sword;
            vitals.Q(side + "DefenseIcon").generateVisualContent += StatIcons.Shield;
        }
        hud.RegisterCallback<GeometryChangedEvent>(e =>
        {
            hud.EnableInClassList("compactBattle", e.newRect.height < 1180);
            hud.EnableInClassList("wideBattle", e.newRect.width >= 1140);
        });
        if (!heroCharacter)
            heroCharacter = Resources.Load<CharacterDefinition>("Azure");
        if (!rivalCharacter)
            rivalCharacter = Resources.Load<CharacterDefinition>("Crimson");
        arena = new Arena(stageCamera, hud, heroCharacter, rivalCharacter);
        arena.StretchToParentSize();
        root.Insert(0, arena);
        popup = new Label { name = "damagePopup", pickingMode = PickingMode.Ignore };
        popup.style.position = Position.Absolute;
        popup.style.fontSize = 58;
        popup.style.width = PopupWidth;
        popup.style.unityTextAlign = TextAnchor.MiddleCenter;
        popup.AddToClassList("impact");
        hud.Add(popup);
        BindAuto();
        BindExploration();
        Button("slash").clicked += () => ManualMove(Move.Slash);
        Button("flee").clicked += () => ManualMove(Move.Flee);
        Button("strongBlow").clicked += OpenSkills;
        Button("speed").clicked += () =>
        {
            playbackSpeed = playbackSpeed == 1 ? 2 : 1;
            Button("speed").text = "× " + playbackSpeed;
        };
        Button("continue").clicked += ContinueBattle;
        Button("next").clicked += () =>
        {
            // Turns always play to the end: there is no skip during an animation.
            if (inTown || sequence != null || ExplorationBusy)
                return;
            if (duel.Finished)
                ReturnToTown();
        };
        revealSound = gameObject.AddComponent<AudioSource>();
        revealSound.playOnAwake = false;
        resultSound = gameObject.AddComponent<AudioSource>();
        resultSound.playOnAwake = false;
        autoStopSound = gameObject.AddComponent<AudioSource>();
        autoStopSound.playOnAwake = false;
        autoStopSound.volume = .82f;
        music = gameObject.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.loop = true;
        initialWeapon = useCharacterWeapons ? heroCharacter.defaultWeapon : heroWeapon;
        Connect();
    }

    void ReturnToTown(string note = null)
    {
        // A settled run is departing again: wait for its seeds first.
        if (inTown || duel == null || waitingForCloud || resolvingTurn)
            return;
        Settle();
        guide.LeaveResult();
        town.Return(duel, departureStats, departureGold, wins, note);
        ShowTown(true);
        // Guide progress made during the sortie is sent after the settlement.
        inventory.Save();
    }

    void OpenHome()
    {
        if (connecting || home != null || (town != null && !inTown) || waitingForCloud)
            return;
        bool returning = town != null;
        if (returning)
        {
            town.Activate(false);
            town.RemoveFromHierarchy();
            town.Dispose();
            town = null;
        }
        inTown = false;
        // Leaving the save for the home screen ends the choice with the session.
        autoMode = AutoMode.Off;
        duel = null;
        sequence = null;
        sound.Stop();
        resultSound.Stop();
        music.Stop();
        arena.SetVisible(false);
        hud.style.display = arena.style.display = DisplayStyle.None;
        guide?.RemoveFromHierarchy();
        guide = null;
        home = new HomeScreen(inventory, startingTown, heroCharacter, Launch);
        root.Add(home);
        music.clip = Resources.Load<AudioClip>("SolarMeridian");
        music.volume = .28f;
        if (music.clip)
            music.Play();
        if (returning)
            StartCoroutine(ReleasePreviousTown());
    }

    void Launch(bool fresh, string name, Country country, Element element, int icon)
    {
        if (home == null)
            return;
        if (Cloud != null)
        {
            LaunchCloud(fresh, name, country, element, icon);
            return;
        }
        // Offline only in batch checks.
        var next = fresh
            ? TownInventory.Create(initialWeapon, startingJob, inventory, country)
            : inventory;
        if (next == null || (!next.Registered && !next.Register(name, country, element, icon)))
            return;
        EnterWorld(next);
    }

    void EnterWorld(TownInventory next)
    {
        if (home == null)
            return;
        // Prepare the next view while Home is still mounted. Optional guide resources
        // must never leave an empty stage on an existing save.
        var nextGuide = new RecruitGuide(next);
        inventory = next;
        guide = nextGuide;
        Label("heroName").EnableInClassList("longName", inventory.PlayerName.Length > 6);
        playbackSpeed = 1;
        Button("speed").text = "× 1";
        if (
            !EnterTown(inventory.CurrentTown)
            && !EnterTown(startingTown)
            && !EnterTown(TownLayout.Start)
        )
            throw new System.InvalidOperationException("No valid starting town.");
        home.RemoveFromHierarchy();
        home = null;
        inventory.Save();
        StartCoroutine(ReleasePreviousTown());
    }

    // Towns are loaded by ID. Only the selected map is referenced by the active scene.
    public bool TryEnterTown(string id)
    {
        if (home != null || inventory == null || (town != null && !inTown))
            return false;
        return EnterTown(id);
    }

    // rebuild redraws the current town after the server replaced the player's state.
    bool EnterTown(string id, bool rebuild = false)
    {
        if (town != null && CurrentTown != id && !MarketCatalog.Shared.Adjacent(CurrentTown, id))
            return false;
        var map = TownLayout.Load(id);
        if (!map || map.ValidationError() != null)
            return false;
        if (CurrentTown == id && !rebuild)
            return true;

        var next = new TownScreen(
            stageCamera,
            heroCharacter,
            map,
            LocalPeriod,
            inventory,
            TryEnterTown,
            Depart,
            Cue,
            OpenHome,
            guide
        );
        bool changing = town != null;
        if (changing)
        {
            town.RemoveFromHierarchy();
            town.Dispose();
        }
        inventory.Arrive(map.name, changing && !rebuild);
        town = next;
        root.Add(town);
        town.OpenJournal = ShowJournal;
        town.OpenBestiary = () =>
            ReadBestiary(() =>
            {
                CloseJournal();
                town.OpenStatus();
            });
        if (guide.parent == null)
            root.Add(guide);
        else
            guide.BringToFront();
        ShowTown(true);
        if (changing)
            StartCoroutine(ReleasePreviousTown());
        return true;
    }

    static System.Collections.IEnumerator ReleasePreviousTown()
    {
        // Let deferred mesh/material destruction finish before checking for unreferenced art.
        yield return null;
        yield return Resources.UnloadUnusedAssets();
    }

    void ShowTown(bool visible)
    {
        inTown = visible;
        inventory.Deployed = !visible;
        if (visible)
        {
            PauseAuto();
            EndExploration();
            activeField = null;
        }
        arena.SetVisible(!visible);
        town.Activate(visible);
        music.Stop();
        music.clip =
            visible ? town.Layout.music
            : InField ? activeField.music
            : null;
        music.volume =
            visible ? town.Layout.volume
            : InField ? activeField.volume
            : 0;
        if (music.clip)
            music.Play();
        town.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        hud.style.display = arena.style.display = visible ? DisplayStyle.None : DisplayStyle.Flex;
    }

    void Depart(FieldLayout destination, string questId)
    {
        if (!inTown || !town.Layout.HasField(destination))
            return;
        QuestCatalog.Hunt hunt = null;
        if (questId != null)
        {
            hunt = town.Layout.quests ? town.Layout.quests.Find(questId) : null;
            if (
                hunt == null
                || !inventory.CanHunt(destination, hunt)
                || inventory.HuntStatus(questId) != HuntState.Accepted
            )
                return;
        }
        else if (!inventory.Unlocked(destination))
            return;
        // Batch checks play without the server and spend nothing.
        if (Cloud != null && inventory.Stamina < 1)
        {
            town.OpenStamina("スタミナがないため出撃できません。");
            return;
        }
        if (questId == null && inventory.Journey?.Awaiting == true)
        {
            ShowChoice(() => Depart(destination, questId));
            return;
        }
        DepartCloud(destination.routeId, questId, () => Sortie(destination, hunt?.Encounter()));
    }

#if UNITY_EDITOR
    public PlayerStats ReplayStart => duel.Player;

    // Exercise a fixed opponent for reproducible animation and combat tests, independently of
    // the town's list of destinations. This never sends a departure or awards online progress.
    public void ReplayDuel(Opponent opponent)
    {
        if (!Application.isBatchMode || Cloud != null || !inTown || opponent == null)
            throw new System.InvalidOperationException("Fixed duels require an offline batch test");
        Sortie(null, opponent);
    }
#endif

    void Sortie(FieldLayout destination, Opponent opponent)
    {
        if (useCharacterWeapons)
            rivalWeapon = rivalCharacter.defaultWeapon;
        useCharacterWeapons = false;
        guide.Hide();
        activeField = destination;
        if (opponent == null)
            inventory.Complete(RecruitLesson.Field | RecruitLesson.StarterKit);
        if (opponent == null && destination == town.Layout.HuntField)
            inventory.Complete(RecruitLesson.CareerGoal);
        arena.SetPlayer(inventory.IconId);
        var equipment = inventory.Equipment;
        heroWeapon = equipment.Weapon.Kind;
        departureGold = inventory.Gold;
        departureStats = Player;
        wins = 0;
        ShowTown(false);
        ResetBattle(equipment, opponent);
    }

    void OnDisable()
    {
        Silence(false);
        if (revealSound)
            Destroy(revealSound);
        if (resultSound)
            Destroy(resultSound);
        if (autoStopSound)
            Destroy(autoStopSound);
        if (boostMusic)
            Destroy(boostMusic);
        StopSiteMusic();
        if (siteMusic)
            Destroy(siteMusic);
        if (music)
            Destroy(music);
        town?.Dispose();
        town = null;
        home = null;
        guide = null;
        arena?.Dispose();
        arena = null;
    }

    void ResetBattle(Loadout equipment, Opponent target = null)
    {
        CloseSkills();
        CancelAutoStopSound();
        int seed =
            NextSeed() ?? Random.Range(1, InField ? FieldLayout.SeedCount + 1 : int.MaxValue);
#if UNITY_EDITOR
        seed = ReplaySeed ?? seed;
#endif
        var map = town.Layout;
        var foe =
            card != null
                ? card.foe.Create(card, runQuest)
                : target ?? activeField.Encounter(seed);
#if UNITY_EDITOR
        if (Application.isBatchMode && ReplayGolden)
        {
            foe = foe.WithGold(foe.Gold * 5);
            ReplayGolden = false;
        }
#endif
        duel = new Duel(
            Player,
            equipment,
            foe,
            seed,
            CurrentHp,
            CurrentMp,
            map.TerrainFor(Player)
        );
        fleeFailed = victoryPlayed = ambushed = false;
        arena.EscapeProgress = 0;
        arena.Reward = default;
        arena.RewardTime = arena.PromotionTime = -1;
        rewards.style.display = DisplayStyle.None;
        levelUp.style.display = DisplayStyle.None;
        arena.Encounter(activeField ? activeField : map.field, foe, seed, card);
        hud.EnableInClassList("fieldBattle", InField);
        var combat = duel.Combat;
        ShowRivalName(1);
        Label("heroName").text = inventory.PlayerName + ElementMark(duel.Player.PersonalElement);
        displayHero = combat.Hero;
        Attributes("hero", displayHero, duel.Player.Level);
        Attributes("rival", combat.Rival, foe.Level);
        // A successful continuation or new sortie releases the previous stop.
        // The new encounter can immediately pause again (e.g. a phantom).
        if (autoWanted)
            SetAuto(AutoMode.Running);
        BeginExploration();
        Finish();
        if (foe.Special)
        {
            resultSound.Stop();
            PlayReveal();
        }
        else if (card?.gilded == true && !card.Special)
            PlayReveal();
    }

    // The battle scene starts below the panel and the battle/turn line on top of it.
    const float PopupWidth = 270;

    float SceneTop => Mathf.Max(vitals.layout.yMax, hud.Q("round").layout.yMax);

    static string ElementMark(Element element) =>
        $" <size=24><color=#ffdd9b>{element.Name()}</color></size>";

    void ShowRivalName(int wave)
    {
        var foe = duel.Foe;
        string count = foe.Mechanic == "waves" ? $"　<size=26>{wave}/{foe.Intensity}</size>" : "";
        Label("rivalName").text = foe.Name + count + ElementMark(duel.Combat.RivalElement);
    }

    void Attributes(string side, UnitStats stats, int level)
    {
        Label(side + "Level").text = $"Lv. {level}";
        Label(side + "Attack").text = stats.Attack.ToString();
        Label(side + "Defense").text = stats.Defense.ToString();
        vitals.EnableInClassList(
            "largeValues",
            displayHero.MaxHp >= 1000 || duel.Foe.MaxHp >= 1000
        );
    }

    void ShowPromotion()
    {
        bool character = CharacterPromoted, job = JobPromoted;
        levelUp.Q("characterPromotion").style.display = character ? DisplayStyle.Flex : DisplayStyle.None;
        levelUp.Q("jobPromotion").style.display = job ? DisplayStyle.Flex : DisplayStyle.None;
        levelUp.EnableInClassList("dualPromotion", character && job);
        if (character)
            ShowCharacterGains();
        if (job)
            ShowJobPromotion();
        levelUp.style.visibility = Visibility.Hidden;
        levelUp.style.display = DisplayStyle.Flex;
        arena.PromotionTime = 0;
    }

    void ShowJobPromotion()
    {
        var before = duel.Player.Training;
        var after = Player.Training;
        bool evolved = before.Name != after.Name;
        var insignia = levelUp.Q("jobInsignia");
        insignia.Clear();
        levelUp.Q("jobEvolution").style.display = evolved ? DisplayStyle.Flex : DisplayStyle.None;
        Label("jobPromotionTitle").text = evolved ? "職業進化！" : "ジョブLvアップ！";
        Label("jobLevelChange").text =
            (evolved ? "ジョブLv. " : "") + $"{before.Level} → {after.Level}";
        Label("jobMainChange").text =
            $"メイン　{after.Main.Name}　{TownScreen.EffectValue(after.Main)}";
        if (!evolved)
            return;
        TownScreen.Crest(insignia, duel.Career);
        Label("oldJobName").text = before.Name;
        var newName = Label("newJobName");
        newName.text = after.Name;
        newName.EnableInClassList("longName", after.Name.Length > 5);
    }

    void ShowCharacterGains()
    {
        displayHero = new CombatStats(
            Player,
            duel.Combat.Equipment,
            duel.Foe,
            terrain: duel.Combat.Terrain
        ).Hero;
        Attributes("hero", displayHero, Player.Level);
        Label("levelChange").text = $"Lv. {duel.Player.Level} → {Player.Level}";
        var row = levelUp.Q("battleGains");
        row.Clear();
        Growth.ForEach(
            duel.Player,
            Player,
            duel.Combat.Equipment,
            (name, amount) =>
            {
                var gain = new Label($"{name} <color=#92ffd0>+{amount}</color>");
                gain.AddToClassList("increase");
                row.Add(gain);
            }
        );
        row.EnableInClassList("manyGains", row.childCount > 6);
    }

    void PositionPromotion()
    {
        var head = arena.PlayerHead - hud.layout.position;
        var size = levelUp.layout.size;
        if (!(size.x > 0 && size.y > 0))
            return;
        float left = Mathf.Clamp(head.x - size.x / 2, 18, hud.layout.width - size.x - 18);
        float top = Mathf.Max(SceneTop + 8, head.y - size.y - 18);
        levelUp.style.visibility = Visibility.Visible;
        levelUp.style.left = Mathf.Round(left);
        levelUp.style.top = Mathf.Round(top);
    }

    void DebuffForecast()
    {
        var odds = Label("debuffOdds");
        bool show = !duel.Finished && !duel.Foe.Visit && (duel.CanStrongBlow || duel.Danger);
        odds.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
        if (!show)
            return;
        var combat = duel.Combat;
        string outcome =
            duel.CanStrongBlow && duel.Danger
                ? $"敵を弱体化 {combat.StrongBlowDebuffRate}%　自分が弱体化 {combat.HeavyDebuffRate}%"
            : duel.Danger ? $"弱体を受ける確率 {combat.HeavyDebuffRate}%"
            : $"敵を弱体化 {combat.StrongBlowDebuffRate}%　与ダメ −{CombatStats.WeakenPercent}%（{Duel.WeakenDuration}ターン）";
        odds.text = $"神秘 {duel.Player.Mystery} 対 {combat.RivalMystery}｜{outcome}";
    }

    void ShowWeaken(bool rival, int turns, bool resisted = false)
    {
        var label = Label(rival ? "rivalEffect" : "heroEffect");
        label.EnableInClassList("guarded", !rival && duel.GuardTurns > 0);
        if (duel.Career.HasJobSkills && !resisted)
        {
            var effects = new List<string>();
            if (turns > 0)
                effects.Add($"与ダメ↓ {turns}");
            if (!rival && duel.GuardTurns > 0)
                effects.Add($"防御↑ {duel.GuardTurns}");
            if (rival && duel.BreakTurns > 0)
                effects.Add($"防御↓ {duel.BreakTurns}");
            if (rival && duel.PoisonTurns > 0)
                effects.Add($"毒 {duel.PoisonTurns}");
            label.text = string.Join("　", effects);
            label.style.display = effects.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            return;
        }
        label.style.display = turns > 0 || resisted ? DisplayStyle.Flex : DisplayStyle.None;
        label.text =
            resisted ? (rival ? "弱体を防がれた" : "弱体を防いだ")
            : turns > 0 ? $"与ダメ −{CombatStats.WeakenPercent}%　残り{turns}ターン"
            : "";
    }

    void Health(bool enemy, int hp)
    {
        int max = enemy ? duel.Combat.Rival.MaxHp : displayHero.MaxHp;
        root.Q(enemy ? "rival" : "hero").style.width = Length.Percent(100f * hp / max);
        Label(enemy ? "rp" : "hp").text = $"{hp} / {max}";
    }

    void Mana(bool enemy)
    {
        int mp = enemy ? duel.RivalMana : duel.Mana;
        int max = enemy ? duel.Combat.Rival.MaxMp : displayHero.MaxMp;
        Label(enemy ? "rivalMp" : "mp").text = $"{mp} / {max}";
        root.Q(enemy ? "rivalManaFill" : "manaFill").style.width = Length.Percent(
            max == 0 ? 0 : 100f * mp / max
        );
    }

    void Finish()
    {
        bool doubleBlow = sequence is { Count: > 0 } && sequence[0].Trigger == Trigger.DoubleBlow;
        bool parried = sequence is { Count: > 0 } && sequence[sequence.Count - 1].Parried;
        sound.Stop();
        sequence = null;
        arena.Active = false;
        arena.ShowSkill(duel);
        arena.HeroAlive = duel.Hero > 0;
        arena.RivalAlive = duel.Rival > 0;
        if (duel.Foe.Mechanic == "waves")
            ShowRivalName(duel.Wave);
        popup.style.display = DisplayStyle.None;
        if (duel.Rival == 0)
            ShowRewards();
        if (CharacterPromoted || JobPromoted)
            ShowPromotion();
        Label("battleExp").text = Growth.ExperienceText(Player);
        Label("battleNext").text = Player.IsMaxLevel
            ? "レベル上限"
            : $"次のLvまで {Player.ExpToNext}";
        vitals.Q("battleExpFill").style.width = Length.Percent(Growth.ExperiencePercent(Player));
        var job = Player.Training;
        Label("battleJobLevel").text = $"ジョブLv. {job.Level}";
        Label("battleJobPoints").text = $"ジョブPT {job.Available}";
        Label("battleJobNext").text =
            job.IsMaxLevel ? "ジョブLv上限"
            : card?.Special == true || duel.Foe.JobPoints == 0
                ? $"次まで {job.ToNext} PT"
                : $"次まで {JobProgress.WinsFor(job.ToNext, duel.Foe.JobPoints)} 勝";
        vitals.Q("battleJobFill").style.width = Length.Percent(Growth.JobPercent(job));
        vitals.Q("battleTraining").EnableInClassList("jobPromoted", JobPromoted);
        Health(false, duel.Hero);
        Health(true, duel.Rival);
        Mana(false);
        Mana(true);
        // No command is offered until an opponent that won the opening has attacked.
        bool commanding = !duel.Finished && !duel.RivalOpens && !waitingVisit;
        root.Q("commands").style.display = commanding ? DisplayStyle.Flex : DisplayStyle.None;
        root.Q("endActions").style.display =
            commanding || waitingVisit ? DisplayStyle.None : DisplayStyle.Flex;
        continueButton.style.display = CanContinue ? DisplayStyle.Flex : DisplayStyle.None;
        // Site battles wait for confirmation. Shared field rares use the usual
        // countdown, and peaceful visits keep their exploration choices.
        if (duel.Finished && !duel.Foe.Visit && card?.Special == true)
            PauseAuto();
        RefreshBattleStamina(newTurn: true);
        Button("next").text = "街に戻る";
        Button("next").style.visibility = duel.RivalOpens
            ? Visibility.Hidden
            : Visibility.Visible;
        DebuffForecast();
        ShowDefense(false, duel.HeroDefense);
        ShowDefense(true, duel.RivalDefense);
        ShowWeaken(false, duel.HeroWeakenTurns);
        ShowWeaken(true, duel.RivalWeakenTurns);
        Label("info").text = Message(parried);
        bool explainingSkill = doubleBlow && guide.ExplainDoubleBlow(hud, duel, ShowBattleGuide);
        if (!explainingSkill)
            ShowBattleGuide();
        if (explainingSkill || (duel.Finished && guide.ShowingTip))
            PauseAuto();
        FinishExploration();
        if (duel.Rival == 0)
            VictorySound();
    }

    void ShowRound(int stamina)
    {
        string location =
            card?.Special == true ? $"★{card.stars} {card.title}" + (card.floor > 0 ? $"  {card.floor}階" : "")
            : duel.Foe.QuestId != null ? $"討伐依頼　{duel.Foe.Name}"
            : InField ? $"{activeField.title}　第{wins + (duel.Rival == 0 ? 0 : 1)}戦"
            : town.Title;
        Label("round").text = duel.Foe.Visit
            ? $"{location}　/　スタミナ {stamina}"
            : $"{location}　/　TURN {duel.Turn - (duel.Finished ? 1 : 0):00}　/　スタミナ {stamina}";
    }

    void ShowBattleGuide()
    {
        if (card?.Special != true && !duel.RivalOpens)
            guide.Battle(hud, duel, InField && duel.Foe.QuestId == null);
    }

    string Message(bool parried)
    {
        if (duel.Foe.Visit)
            return duel.Finished ? $"{card.title} の記録を残した" : card.title;
        if (duel.Escaped)
            return duel.Foe.Mechanic == "sleep"
                ? "神竜を起こさず立ち去った"
                : "逃走成功！　敵を振り切った";
        if (duel.Hero == 0)
            return "敗北  /  DEFEAT";
        if (duel.Rival == 0 && duel.Foe.QuestId != null)
            return activeField.requiredQuest == duel.Foe.QuestId
                ? $"討伐達成！　{activeField.title} 解放"
                : "討伐依頼を達成！";
        if (duel.Rival == 0)
        {
            if (Player.Training.Level == duel.Player.Training.Level)
                return "勝利！";
            string promotion = Player.JobName == duel.Player.JobName ? "勝利！" : $"{Player.JobName}に昇格！";
            return $"{promotion}　ジョブLv. {duel.Player.Training.Level} → {Player.Training.Level}";
        }
        if (duel.BonusActions > 0)
            return $"連続行動！　{(fleeFailed ? "逃走失敗　" : "")}もう一度行動できます";
        if (ambushed && duel.Turn == 1)
            return parried ? "敵の先攻をパリィで防いだ！" : "敵に先攻を取られた！";
        if (InField && duel.Turn == 1 && duel.Foe.Special)
            return duel.Foe.Kind == Species.Mimic
                ? $"報酬の目安　{Opponent.MimicMinGold:N0}〜{Opponent.MimicMaxGold:N0} G"
                : "星冠の霊鹿を倒すと、一気に成長できる！";
        if (InField && duel.Turn == 1)
            return $"Lv. {duel.Foe.Level}　{duel.Foe.Name}が現れた！";
        if (duel.Danger)
            return $"{(parried ? "パリィ成功　" : fleeFailed ? "逃走失敗　" : "")}強攻撃の予兆　·　{duel.Foe.Skill}";
        if (parried)
            return fleeFailed ? "逃走失敗　パリィで攻撃を防いだ！" : "パリィ成功！　攻撃を防いだ";
        if (fleeFailed)
            return "逃げられなかった！";
        if (duel.Career.HasJobSkills)
            return !duel.HasSkills ? "スキルは街のアビリティ画面でジョブPTを使って習得"
                : duel.SkillReady ? $"{duel.Player.JobName}のスキルを選べます"
                : duel.Charge < Duel.StrongBlowCharges
                    ? $"あと{Duel.StrongBlowCharges - duel.Charge}ターンでチャージ完了"
                : "スキルに必要なMPが足りません";
        if (duel.CanStrongBlow)
            return $"物理　·　{JobAbility.StrongBlow.Name} {duel.Combat.StrikePercent:0.#}%";
        if (!duel.Player.KnowsStrongBlow)
            return duel.Player.Profession == Job.Apprentice
                ? $"{JobAbility.StrongBlow.Name}は街のアビリティ画面で習得"
                : "行動を選択してください";
        if (duel.Mana < duel.Player.StrongBlowCost)
            return $"{JobAbility.StrongBlow.Name}には {duel.Player.StrongBlowCost} MP 必要";
        return $"あと{Duel.StrongBlowCharges - duel.Charge}ターンでチャージ完了";
    }

    void ShowRewards()
    {
        ShowLoot(new VictoryLoot(duel.Foe, card));
    }

    void ShowLoot(VictoryLoot loot)
    {
        arena.Reward = loot;
        rewards.EnableInClassList("bounty", duel.Foe.Special);
        rewards.EnableInClassList("fortune", loot.Gold >= 100_000);
        rewards.Q("loot").style.display =
            loot.Gold > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        var item =
            duel.Foe.QuestId != null ? town.Layout.quests.Find(duel.Foe.QuestId)?.Item : null;
        var label = Label("rewardItem");
        string extra = item?.Name ?? "";
        if (loot.Jewels > 0)
            extra = $"ジュエル +{loot.Jewels:N0}";
        if (card?.site == "forge")
            extra = "神鍛の輝石 +1";
        if (loot.Gold == 0 && extra.Length == 0 && duel.Foe.JobPoints == 0 && duel.Foe.Experience == 0)
            return;
        label.style.display = extra.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
        label.text = extra;
        Label("rewardJob").style.display =
            duel.Foe.JobPoints == 0 ? DisplayStyle.None : DisplayStyle.Flex;
        Label("rewardExp").style.display =
            duel.Foe.Experience == 0 ? DisplayStyle.None : DisplayStyle.Flex;
        Label("rewardJob").text =
            $"ジョブPT +{Player.Training.Earned - duel.Player.Training.Earned}";
        Label("rewardGold").text =
            loot.Gold >= 100000 ? $"+{loot.Gold:N0} G" : $"+{loot.Gold} G";
        Label("rewardExp").text = duel.Player.IsMaxLevel
            ? "EXP MAX"
            : $"+{Player.Experience - duel.Player.Experience} EXP";
        rewards.style.visibility = Visibility.Hidden;
        rewards.style.display = DisplayStyle.Flex;
        arena.RewardTime = 0;
    }

    void PositionRewards()
    {
        var head = arena.RivalHead - hud.layout.position;
        var size = rewards.layout.size;
        if (!(size.x > 0 && size.y > 0))
            return;
        float minX = arena.PromotionTime >= 0 ? levelUp.layout.xMax + 10 : 18;
        float maxX = hud.layout.width - size.x - 18;
        float left = Mathf.Clamp(head.x - size.x / 2, Mathf.Min(minX, maxX), maxX);
        float lift = Mathf.SmoothStep(0, 14, arena.RewardTime / .32f);
        float top = Mathf.Max(SceneTop + (skipRoad.style.display == DisplayStyle.Flex ? 60 : 8),
            head.y - size.y - 10 - lift);
        rewards.style.visibility = Visibility.Visible;
        rewards.style.left = Mathf.Round(left);
        rewards.style.top = Mathf.Round(top);
        arena.LootTop = hud.layout.y + top + size.y + 8;
    }

    void Play(Move move)
    {
        if (
            inTown
            || sequence != null
            || ExplorationBusy
            || duel.Finished
            || skillMenu != null
            || duel.RivalOpens
            || !duel.CanUse(move)
        )
            return;
        if (arena.Introducing)
        {
            arena.EndArrival();
            sound.Stop();
        }
        sequence = duel.Resolve(move);
        RecordAct(move);
        guide.Played(move);
        RecordFinish();
        fleeFailed = move == Move.Flee && !duel.Escaped;
        // An escape, or a failed one with an action left, has nothing to animate.
        if (sequence.Count == 0)
        {
            Finish();
            return;
        }
        PlaySequence();
    }

    // The opponent won the opening. Its attack plays by itself once the arrival is over.
    void TickOpening()
    {
        if (
            !duel.RivalOpens
            || sequence != null
            || arena.Introducing
            || ExplorationBusy
            || ShowingArrival
            || guide.DialogOpen
        )
            return;
        sequence = duel.Open();
        ambushed = true;
        // A weakened hero can fall, or a counter can win, before any command.
        if (duel.Finished)
            RecordOpening();
        RecordFinish();
        PlaySequence();
    }

    // Settle once before the animation so closing on the result is safe.
    void RecordFinish()
    {
        if (!duel.Finished)
            return;
        inventory.RecordResult(duel);
        if (duel.Rival == 0)
            wins++;
        CloseBatch();
    }

    void PlaySequence()
    {
        arena.HideSkillPrompt();
        index = 0;
        Label("debuffOdds").style.display = DisplayStyle.None;
        root.Q("commands").style.display = DisplayStyle.None;
        // Keep the row's height so the footer does not jump, but offer no button.
        root.Q("endActions").style.display = DisplayStyle.Flex;
        continueButton.style.display = DisplayStyle.None;
        Button("next").style.visibility = Visibility.Hidden;
        BeginStrike();
    }

    void BeginStrike()
    {
        swung = hit = false;
        arena.Active = true;
        arena.Action = sequence[index];
        arena.Time = 0;
        var s = arena.Action;
        Label("info").text = s.Enemy
            ? (fleeFailed ? "逃走失敗！　" : "")
                + (s.Heavy ? duel.Foe.Skill : $"{duel.Foe.Name}の攻撃")
            : TechniqueMessage(s)
                ?? (
                    s.Heavy
                        ? $"戦技  ·  {JobAbility.StrongBlow.Name}　{duel.Combat.StrikePercent:0.#}%"
                        : $"攻撃  ·  {duel.Combat.Equipment.AttackElement.Name()}属性"
                );
        popup.style.display = DisplayStyle.None;
    }

    // This source survives the end of a turn, even when a rare monster is attacked immediately.
    void PlayReveal()
    {
        revealSound.clip = clips["encount"];
        if (revealSound.clip)
            revealSound.Play();
    }

    void Cue(string key)
    {
        if (clips[key])
            sound.PlayOneShot(clips[key], 0.65f);
    }

    // One result cue per victory, even when the same strike promotes both levels.
    void VictorySound()
    {
        if (victoryPlayed)
            return;
        victoryPlayed = true;
        bool promoted = CharacterPromoted || JobPromoted;
        if (promoted)
            revealSound.Stop();
        resultSound.clip = clips[promoted ? "lvup" : "Victory"];
        resultSound.volume = promoted ? 1f : .68f;
        resultSound.Play();
    }

    void Update()
    {
        if (connecting)
            return;
        var area = Screen.safeArea;
        float scale = root.layout.width / Screen.width;
        if (!(scale > 0))
            return;
        if (home != null)
        {
            home.Tick(
                (Screen.height - area.yMax) * scale,
                area.yMin * scale,
                area.xMin * scale,
                (Screen.width - area.xMax) * scale
            );
            return;
        }
        if (town == null || guide == null)
        {
            OpenHome();
            return;
        }
        guide.Tick(
            (Screen.height - area.yMax) * scale,
            area.yMin * scale,
            area.xMin * scale,
            (Screen.width - area.xMax) * scale
        );
        arena.Equip(
            useCharacterWeapons ? heroCharacter.defaultWeapon : heroWeapon,
            useCharacterWeapons ? rivalCharacter.defaultWeapon : rivalWeapon
        );
        if (inTown)
        {
            town.Tick(Mathf.Min(Time.deltaTime, .05f), LocalPeriod);
            town.Insets(
                (Screen.height - area.yMax) * scale,
                area.yMin * scale,
                area.xMin * scale,
                (Screen.width - area.xMax) * scale
            );
            return;
        }
        hud.style.marginTop = (Screen.height - area.yMax) * scale;
        hud.style.marginBottom = area.yMin * scale;
        hud.style.marginLeft = area.xMin * scale;
        hud.style.marginRight = (Screen.width - area.xMax) * scale;
        float dt = Mathf.Min(0.05f, Time.deltaTime) * playbackSpeed;
        arena.Clock += dt;
        if (arena.Introducing)
            arena.AdvanceArrival(RevealDelta, SceneTop);
        if (sequence != null)
            Advance(dt);
        if (sequence == null && InField)
            RefreshBattleStamina();
        TickExploration(dt);
        TickFieldMusic();
        TickSiteMusic();
        TickOpening();
        TickAuto();
        TickAutoStopSound();
        if (duel.Escaped)
            arena.EscapeProgress = Mathf.Min(1, arena.EscapeProgress + dt * 1.5f);
        if (arena.PromotionTime >= 0)
        {
            arena.PromotionTime += dt;
            arena.PromotionMinY = hud.layout.y + SceneTop + levelUp.layout.height + 26;
        }
        if (arena.RewardTime >= 0)
        {
            var loot = arena.Reward;
            float trigger = loot.Delay + Arena.PrizeOpen;
            bool beforeBurst = loot.Burst && arena.RewardTime < trigger;
            arena.RewardTime += loot.Burst ? RevealDelta : dt;
            if (beforeBurst && arena.RewardTime >= trigger)
            {
                if (loot.Treasure)
                    sound.PlayOneShot(clips["CoinShower"], .34f);
                if (loot.Jewels > 0)
                    sound.PlayOneShot(clips["JewelShower"], loot.Treasure ? .19f : .27f);
            }
            arena.RewardMinY = hud.layout.y + SceneTop + rewards.layout.height + 32;
        }
        arena.Present();
        if (arena.PromotionTime >= 0)
            PositionPromotion();
        if (arena.RewardTime >= 0)
            PositionRewards();
        if (sequence != null && hit)
        {
            var at = arena.DamagePoint - hud.layout.position;
            popup.style.left = Mathf.Clamp(
                at.x - PopupWidth / 2,
                0,
                hud.layout.width - PopupWidth
            );
            popup.style.top = Mathf.Max(SceneTop, at.y - 83 - 80 * Mathf.Sqrt(arena.Elapsed));
            popup.style.opacity = Mathf.Clamp01((.66f - arena.Elapsed) * 5);
        }
    }

    void Advance(float dt)
    {
        arena.Time += dt;
        var strike = arena.Action;
        float t = arena.Time - arena.Contact;
        if (!swung && t >= -0.19f)
        {
            swung = true;
            if (!strike.Passive && !strike.Self)
                Cue("attack");
        }
        if (!hit && t >= 0)
        {
            hit = true;
            arena.Charge = duel.Charge;
            if (arena.Reinforcing)
            {
                ShowRivalName(duel.Wave);
                Mana(true);
                ShowDefense(true, duel.RivalDefense);
            }
            else if (strike.Heavy || strike.RestoreMp > 0)
                Mana(strike.Enemy);
            Health(!strike.Enemy && !strike.Self, strike.After);
            if (strike.Skill?.Move == Move.Guard || strike.Skill?.Move == Move.ShieldBash)
                ShowDefense(false, CombatStats.Shift(duel.Combat.Hero.Defense, duel.GuardPercent));
            if (strike.Skill?.Move == Move.WeakPoint && strike.Debuff == DebuffResult.Applied)
                ShowDefense(
                    true,
                    CombatStats.Shift(duel.Combat.Rival.Defense, CombatStats.BreakPercent)
                );
            // Reveal rolls on impact, independently for each target.
            if (strike.Debuff == DebuffResult.Applied && strike.Skill == null)
                ShowWeaken(!strike.Enemy, Duel.WeakenDuration);
            else if (strike.Debuff == DebuffResult.Resisted)
                ShowWeaken(!strike.Enemy, 0, true);
            else if (strike.DefeatsTarget)
            {
                ShowWeaken(true, 0);
                ShowWeaken(false, 0);
            }
            // Clearing one wave is a hit. Only the last one awards a victory.
            if (!strike.Enemy && strike.DefeatsTarget && duel.Rival == 0)
                VictorySound();
            else if (!strike.Self && !strike.Passive)
                Cue(
                    strike.Parried ? "Parry"
                    : strike.Damage == 0 ? "miss"
                    : strike.Heavy || strike.IsDoubleBlow || strike.Critical ? "critical"
                    : "damage"
                );
            popup.text =
                arena.Reinforcing ? $"{duel.Wave}体目！"
                : strike.Self ? SupportResult(strike)
                : strike.Trigger == Trigger.Dodge
                    ? duel.Player.Active(JobAbility.Dodge)?.Name ?? "見切り"
                : strike.Parried ? "パリィ"
                : strike.Damage == 0 ? (strike.Enemy ? "回避" : "ミス")
                : strike.Damage.ToString();
            popup.style.fontSize =
                arena.Reinforcing ? 48
                : strike.Self ? 53
                : strike.Parried ? 53
                : strike.Critical ? 81
                : strike.Trigger == Trigger.DoubleBlowFinish ? 74
                : 58;
            popup.style.color =
                arena.Reinforcing ? new Color(.64f, .92f, 1f)
                : strike.Self ? new Color(.54f, 1f, .79f)
                : strike.Trigger == Trigger.Poison ? new Color(.86f, .65f, 1f)
                : strike.Parried ? new Color(.54f, 1f, .97f)
                : strike.Trigger == Trigger.DoubleBlowFinish ? new Color(1f, .69f, .26f)
                : strike.Heavy || strike.Critical ? new Color(1, .91f, .5f)
                : Color.white;
            popup.style.display = DisplayStyle.Flex;
        }
        if (t < (strike.Trigger == Trigger.DoubleBlow ? .34f : .82f))
            return;
        if (++index < sequence.Count)
            BeginStrike();
        else
            Finish();
    }
}
