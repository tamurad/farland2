using System;
using System.Collections;
using System.IO;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    [Serializable]
    sealed class EncounterCases
    {
        [Serializable]
        public sealed class Row
        {
            public int number,
                seed;
            public string moves,
                verdict;
        }

        public EncounterCard[] cards;
        public Row[] matrix;
        public Atlas atlas;
        public Collection book;
        public CloudState save;
        public RelicMarket market;
        public SkyTrip trip;
    }

    [Serializable]
    sealed class SkyTrip
    {
        public string before,
            issued,
            opened,
            paid,
            after;
    }

    static IEnumerable CheckSkyRoundtrip(SkyTrip trip, bool film = false, bool leaveEarly = false)
    {
        var root = doc.rootVisualElement;
        int starts = 0,
            ends = 0,
            loads = 0;
        string transport(string path, string json)
        {
            switch (path)
            {
                case "rest/v1/rpc/depart":
                    if (
                        ++starts != 1
                        || !json.Contains("\"destination\":\"grassland\"")
                        || !json.Contains("\"rev\":0")
                    )
                        throw new Exception("Unexpected departure");
                    return trip.issued;
                case "rest/v1/rpc/load":
                    loads++;
                    return ends == 0 ? trip.opened : trip.after;
                case "rest/v1/rpc/settle":
                    if (
                        ++ends != 1
                        || !json.Contains("\"acts\":[\"SSSSSS\"]")
                        || !json.Contains("\"rev\":1")
                    )
                        throw new Exception("Unexpected settlement " + json);
                    return trip.paid;
                default:
                    throw new Exception("Unexpected call " + path);
            }
        }
        var session = CloudSession.BeginReplay(
            JsonUtility.FromJson<CloudState>(trip.before),
            transport
        );
        try
        {
            screen.AttachReplay(session);
            screen.ReplaySeed = null;
            for (int i = 0; i < 3; i++)
                yield return null;
            Press("depart");
            yield return null;
            if (film)
                recorder = new ReplayCapture("Logs/sky-replay");
            Press("grassland");
            for (int i = 0; i < 19; i++)
                yield return null;
            if (screen.CurrentFoe?.Site != "sky" || session.Busy || starts != 1)
                throw new Exception("Did not open the reserved night sky");
            foreach (var step in WaitForIntro())
                yield return step;
            Capture("exploration-sky");
            for (int move = 0; move < 6; move++)
            {
                Press("slash");
                yield return null;
                if (!screen.Animating)
                    throw new Exception("Missing turn " + move);
                // Start auto during the final attack, without changing the recorded commands.
                if (move == 5 && !leaveEarly)
                    Press("auto");
                if (!film)
                    Press("next");
                for (int j = 0; j < 300 && screen.Animating; j++)
                    yield return null;
                for (int j = 0; j < 2; j++)
                    yield return null;
            }
            for (int i = 0; i < 120 && root.Q("starChest") == null; i++)
                yield return null;
            for (int i = 0; i < 35; i++)
                yield return null;
            var after = JsonUtility.FromJson<CloudState>(trip.after);
            var owned = screen.ReplayInventory;
            if (
                ends != 1
                || loads != 2
                || session.Busy
                || owned.Relics.Length != 4
                || owned.CurrentHp != after.hp
                || owned.Gold != after.gold
                || owned.Stamina != 99
                || owned.Journey.Remaining != 30000
            )
                throw new Exception(
                    $"Client state diverged after settlement: {ends} {loads} {owned.Relics.Length} {owned.CurrentHp} {owned.Gold} {owned.Stamina} {owned.Journey.Remaining}"
                );
            CheckAutoStopAudio(!leaveEarly);
            if (
                root.Q("auto").ClassListContains("paused") != !leaveEarly
                || root.Q("auto").ClassListContains("running")
                || root.Q("continue").ClassListContains("counting")
            )
                throw new Exception("Auto continued past the night sky chest");
            var item = JsonUtility.FromJson<ExplorationResult>(trip.paid).drops[0];
            if (
                root.Q("starChest") == null
                || root.Q("journalShade") != null
                || root.Q<Label>("dropRank").text != "金の宝箱"
                || !Array.Exists(owned.Relics, r => r.id == item.id)
            )
                throw new Exception("The drop must be saved before the automatic reveal");
            if (!leaveEarly)
            {
                Capture("exploration-chest");
                for (int i = 0; i < 55; i++)
                    yield return null;
                if (
                    root.Q<Label>("dropName")?.text != item.Caption
                    || root.Q<Label>("dropName").resolvedStyle.opacity < .95f
                    || root.Q<Label>("dropRank").text != "レア装備獲得"
                )
                    throw new Exception("The saved item did not appear without tapping");
                Capture("exploration-prize");
                if (!film)
                {
                    foreach (var (w, h) in new[] { (1280, 720), (768, 1024), (1024, 768) })
                    {
                        Resize(w, h);
                        for (int i = 0; i < 6; i++)
                            yield return null;
                        Capture(
                            w == 1280 ? "exploration-prize-wide" : $"exploration-prize-{w}x{h}"
                        );
                    }
                    Resize(720, 1280);
                }
                for (int i = 0; i < 100; i++)
                    yield return null;
                if (root.Q("starChest") != null || !root.Q<Label>("info").text.Contains(item.name))
                    throw new Exception("The drop must dismiss itself and preserve the item name");
                if (film)
                {
                    recorder.Dispose();
                    recorder = null;
                }
            }
            Press("next");
            for (int i = 0; i < (leaveEarly ? 68 : 4); i++)
                yield return null;
            if (
                root.Q("hud").resolvedStyle.display != DisplayStyle.None
                || root.Q("starChest") != null
                || root.Q("hud").ClassListContains("showingDrop")
                || !Array.Exists(owned.Relics, r => r.id == item.id)
                || owned.Relics.Length != 4
                || loads != 2
                || ends != 1
                || session.CurrentRevision != 2
                || root.Q("journalShade") != null
            )
                throw new Exception("Chest display should never claim or duplicate a reward");
        }
        finally
        {
            session.EndReplay();
        }
        Debug.Log(
            leaveEarly
                ? "Encounter checks: one saved reward after return before the chest opens"
                : "Encounter checks: departure, reservation, six moves, single settlement, chest, reload and return"
        );
    }

    static EncounterCases ReadEncounterCases()
    {
        // Never trust a stale local fixture unless this invocation opts in.
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-withEncounterFixtures") < 0)
            return null;
        var f = JsonUtility.FromJson<EncounterCases>(File.ReadAllText("Logs/encounters.json"));
        if (
            f?.cards?.Length != 43
            || f.atlas?.places?.Length != 43
            || f.book?.types?.Length != 127
            || f.save?.relics?.Length != 3
            || f.matrix?.Length != 2842
        )
            throw new Exception("Incomplete encounter fixture. Run verify.sql with -v fixtures=1.");
        return f;
    }

    static EncounterCases LoadEncounterCases()
    {
        var f = ReadEncounterCases();
        if (f == null)
            return null;
        var gear = new Loadout();
        var rivals = Array.ConvertAll(f.cards, c => c.foe.Create(c));
        WithFullRules(() =>
        {
            foreach (var row in f.matrix)
            {
                var duel = new Duel(default, gear, rivals[row.number], row.seed);
                string result = Verdict(duel, row.moves);
                if (result != row.verdict)
                    throw new Exception(
                        $"Encounter {f.cards[row.number].site} seed {row.seed} moves {row.moves} returned {result}, server {row.verdict}"
                    );
            }
        });
        Debug.Log($"Encounter checks matched all {f.matrix.Length} server replays");
        return f;
    }

    static IEnumerable WaitForIntro(int expectedEndFrame = -1)
    {
        yield return null;
        var root = doc.rootVisualElement;
        var intro = root.Q("encounterIntro");
        if (intro == null || intro.style.display == DisplayStyle.None)
            throw new Exception("Missing special encounter reveal");
        for (int frame = 0; intro.style.display != DisplayStyle.None; frame++)
        {
            // The two longest reveals include a 1.45 s warning before the 4.55 s title.
            if (frame * Time.captureDeltaTime > 6.5f || screen.Animating || root.Q("journalShade") != null)
                throw new Exception("An opening action interrupted the reveal or the reveal stalled");
            yield return null;
        }
        if (expectedEndFrame >= 0 && Mathf.Abs(Time.frameCount - expectedEndFrame) > 1)
            throw new Exception($"Encounter title ended {Time.frameCount - expectedEndFrame} frames late");
        for (int frame = 0; frame < 4; frame++)
            yield return null;
    }

    static void CheckTowerTargets(string shot)
    {
        var fork = doc.rootVisualElement.Q("towerFork");
        var left = fork.Q<Button>("doorleft");
        var right = fork.Q<Button>("doorright");
        // Check the artwork itself. A short button can still be clicked at its own center.
        foreach (float x in new[] { .01f, .29f, .495f, .505f, .71f, .99f })
            foreach (float y in new[] { .01f, .43f, .65f, .89f, .99f })
            {
                var point = Rect.NormalizedToPoint(fork.worldBound, new Vector2(x, y));
                var picked = fork.panel.Pick(point);
                if (picked != (x < .5f ? left : right))
                    throw new Exception($"Tower tap at {x}, {y} hit {picked?.name} in {shot}");
            }
    }

    static IEnumerable CheckEncounters()
    {
        // The generated cases and the recorded RPC responses include the opening roll.
        Duel.PlainReplay = false;
        var f = LoadEncounterCases();
        if (f != null)
            CheckLocationArt(f);
        var root = doc.rootVisualElement;
        var journey =
            f?.save?.journey
            ?? new JourneyState
            {
                limit = 30000,
                gauge_max = 100,
                keys = 1,
                tower_points = new[] { 5, 10, 15, 20, 50 },
                box_gold = 1600000,
                box_jewels = 20,
            };
        screen.ReplayExplore(journey, f?.save.relics);
        if (f != null)
        {
            screen.ReplayAtlas = JsonUtility.ToJson(f.atlas);
            screen.ReplayCollection = JsonUtility.ToJson(f.book);
            screen.ReplayMarket = JsonUtility.ToJson(f.market);
        }
        for (int j = 0; j < 4; j++)
            yield return null;
        Capture("exploration-town");
        Press("journal");
        for (int j = 0; j < 4; j++)
            yield return null;
        if (!root.Q<Label>("skyPity").text.Contains("30,000"))
            throw new Exception("Missing night sky counter");
        Capture("exploration-journal");
        if (f != null)
        {
            foreach (
                var page in new[]
                {
                    "openAtlas",
                    "openPhantoms",
                    "openRelics",
                    "openBook",
                    "openMarket",
                    "openOdds",
                    "openPolicies",
                }
            )
            {
                var scroll = root.Q<ScrollView>("journalScroll");
                scroll.ScrollTo(root.Q<Button>(page));
                for (int j = 0; j < 3; j++)
                    yield return null;
                Press(page);
                for (int j = 0; j < 4; j++)
                    yield return null;
                Capture("exploration-" + page);
                if (page == "openAtlas")
                {
                    Press("node1");
                    for (int j = 0; j < 3; j++)
                        yield return null;
                    Capture("exploration-site");
                    Press("readOdds");
                    for (int j = 0; j < 3; j++)
                        yield return null;
                    Capture("exploration-paths");
                    Press("journalBack");
                    yield return null;
                    Press("journalBack");
                    yield return null;
                }
                if (page == "openPhantoms")
                {
                    Press("phantom1");
                    for (int j = 0; j < 3; j++)
                        yield return null;
                    Capture("exploration-memory");
                    Press("journalBack");
                    yield return null;
                }
                if (page == "openBook")
                {
                    Press("rankUR");
                    yield return null;
                }
                Press("journalBack");
                for (int j = 0; j < 4; j++)
                    yield return null;
            }
        }
        Press("journalBack");
        yield return null;
        foreach (var (prompt, hint, choice, prize, expected) in new[]
        {
            ("tower", "left", "left", "climb", "2階"),
            ("tower", "", "left", "miss", "行き止まり"),
            ("tower", "", "right", "climb", "2階"),
            ("tower", "right", "leave", "leave", "塔を後に"),
            ("box", "", "1", "gold", "手に入れた"),
        })
        {
            bool tower = prompt == "tower";
            journey.prompt = prompt;
            journey.floor = tower ? 1 : 0;
            journey.hint = hint;
            Press("journal");
            yield return null;
            Press("resumePrompt");
            for (int j = 0; j < 4; j++)
                yield return null;
            void CheckPath(string side)
            {
                string left = root.Q<Label>("leftExit").text;
                string right = root.Q<Label>("rightExit").text;
                if (left != (side == "" ? "" : side == "left" ? "2階への階段" : "行き止まり")
                    || right != (side == "" ? "" : side == "right" ? "2階への階段" : "行き止まり"))
                    throw new Exception("Unexpected tower exits " + left + " / " + right);
            }
            if (tower)
            {
                CheckPath(hint);
                if (hint == "left")
                    foreach (
                        var step in WorldViews(
                            false, "tower-taps", 0, CheckTowerTargets,
                            "doorleft", "doorright", "leaveTower"
                        )
                    )
                        yield return step;
                else
                    CheckTowerTargets("tower " + choice);
            }
            Capture("exploration-" + (tower ? "fork-" + (hint == "" ? "hidden" : hint) : "box"));
            int calls = 0;
            screen.ReplayRequest = (rpc, body) =>
            {
                if (rpc != "explore" || !body.Contains("\"action\":\"" + prompt + "\"")
                    || !body.Contains("\"choice\":\"" + choice + "\""))
                    throw new Exception("Wrong choice RPC " + body);
                calls++;
                journey.prompt = "";
                return JsonUtility.ToJson(new ExplorationResult { journey = journey, prize = prize });
            };
            if (tower && choice != "leave")
            {
                // Tap the stairs label, left arrow or right-hand floor, as a player would.
                var at =
                    hint == "left" ? new Vector2(.27f, .89f)
                    : choice == "left" ? new Vector2(.29f, .43f)
                    : new Vector2(.81f, .75f);
                var fork = root.Q("towerFork");
                Press("door" + choice, tapPosition: Rect.NormalizedToPoint(fork.worldBound, at));
            }
            else
                Press(tower ? "leaveTower" : "box1");
            for (int j = 0; j < 4; j++)
                yield return null;
            if (tower && choice != "leave")
            {
                CheckPath(prize == "climb" ? choice : choice == "left" ? "right" : "left");
                for (int j = 0; j < 17; j++)
                    yield return null;
                Capture($"exploration-fork-{choice}-{prize}");
                for (int j = 0; j < 70 && root.Q("towerFork") != null; j++)
                    yield return null;
            }
            if (calls != 1 || screen.ReplayInventory.Journey.Awaiting)
                throw new Exception("Choice was not committed exactly once");
            string outcome = root.Q<Label>("journalNotice").text;
            if (!outcome.Contains(expected))
                throw new Exception("Lost choice outcome after returning to journal: " + prompt);
            Press("journalBack");
            yield return null;
            journey = screen.ReplayInventory.Journey;
        }
        screen.ReplayRequest = null;
        var sight =
            f?.cards[42]
            ?? new EncounterCard
            {
                site = "myth2",
                title = "星の還る場所",
                stars = 7,
                honor = "星の帰りを待つ者",
                story = "すべての星が足もとに集まり、小さなひとつの光に還った。",
                pity = 30000,
                next_pity = 29999,
                gold = 2000000,
                jewels = 120,
                foe = new FieldEnemy
                {
                    species = 220,
                    guise = 12,
                    name = "最後の星",
                    skill = "幻影の調べ",
                    hp = 1,
                    speed = 20,
                    level = 3,
                    mechanic = "visit",
                },
            };
        screen.ReplayCard = sight;
        Press("depart");
        yield return null;
        Press("grassland");
        foreach (var step in WaitForIntro())
            yield return step;
        if (screen.CurrentFoe?.Name != sight.foe.name || root.Q<Button>("observe") == null)
            throw new Exception("Phantom did not pause for an observation");
        if (
            root.Q("commands").resolvedStyle.display != DisplayStyle.None
            || root.Q<Button>("auto").enabledSelf
            || root.Q("rivalVitals").resolvedStyle.display != DisplayStyle.None
            || root.Q("gauge").resolvedStyle.visibility != Visibility.Hidden
            || root.Q("debuffOdds").resolvedStyle.display != DisplayStyle.None
        )
            throw new Exception("Combat controls during a peaceful visit");
        Capture("exploration-phantom");
        Press("observe");
        for (int j = 0; j < 23; j++)
            yield return null;
        if (!arena.Reward.Treasure || arena.Reward.Jewels != sight.jewels
            || arena.Reward.Gold != sight.gold || !arena.Reward.Jackpot
            || root.Q<Label>("rewardGold").text != $"+{sight.gold:N0} G"
            || root.Q<Label>("rewardItem").text != $"ジュエル +{sight.jewels:N0}")
            throw new Exception("Missing dual prize on a phantom visit");
        Capture("exploration-gems");
        for (int j = 23; j < 55; j++)
            yield return null;
        Capture("exploration-observed");
        Press("next");
        for (int j = 0; j < 4; j++)
            yield return null;
        if (root.Q("journalShade") != null || screen.ReplayInventory.Gold != 300 + sight.gold)
            throw new Exception("Noncombat rewards or navigation were lost");
        if (f != null)
        {
            if (writeImages)
                foreach (var visit in f.cards)
                {
                    if (visit.foe.mechanic != "visit" || visit.site == sight.site)
                        continue;
                    screen.ReplayCard = visit;
                    Press("depart");
                    yield return null;
                    Press("grassland");
                    foreach (var step in WaitForIntro())
                        yield return step;
                    Capture("memory-" + visit.site);
                    Press(visit.site == "peddler" ? "takeV2" : "observe");
                    for (int j = 0; j < 55; j++)
                        yield return null;
                    Press("next");
                    for (int j = 0; j < 4; j++)
                        yield return null;
                }
            if (writeImages)
                foreach (
                    string id in new[]
                    {
                        "mist",
                        "camp",
                        "mirror",
                        "king",
                        "still",
                        "pale",
                        "veteran",
                        "giant",
                        "inverted",
                    }
                )
                {
                    var card = Array.Find(f.cards, c => c.site == id);
                    var foe = card.foe.Create(card);
                    int seed = 1;
                    for (; seed < 500; seed++)
                    {
                        var test = new Duel(screen.Player, screen.Equipment, foe, seed);
                        if (test.RivalOpens)
                            continue;
                        test.Resolve(Move.Flee);
                        if (test.Escaped)
                            break;
                    }
                    if (seed >= 500)
                        throw new Exception("Special battle cannot be escaped " + id);
                    screen.ReplaySeed = seed;
                    screen.ReplayCard = card;
                    Press("depart");
                    yield return null;
                    Press("grassland");
                    foreach (var step in WaitForIntro())
                        yield return step;
                    if (card.Phantom)
                    {
                        Capture("memory-" + id);
                        Press("facePhantom");
                        for (int j = 0; j < 4; j++)
                            yield return null;
                    }
                    if (
                        root.Q("commands").resolvedStyle.display != DisplayStyle.Flex
                        || !root.Q<Button>("auto").enabledSelf
                    )
                        throw new Exception("Commands failed to return after " + id);
                    Capture("exploration-" + id);
                    Press("flee");
                    for (int i = 0; i < 33; i++)
                        yield return null;
                    Press("next");
                    for (int i = 0; i < 3; i++)
                        yield return null;
                }
            foreach (var step in CheckSkyRoundtrip(f.trip, leaveEarly: true))
                yield return step;
            foreach (var step in CheckSkyRoundtrip(f.trip))
                yield return step;
            screen.ReplaySeed = ExampleSeed;
            screen.ReplayCard = f.cards[0];
            Press("depart");
            yield return null;
            Press("grassland");
            for (int j = 0; j < 34; j++)
                yield return null;
            if (
                root.Q("rivalVitals").resolvedStyle.display != DisplayStyle.Flex
                || root.Q("gauge").resolvedStyle.visibility != Visibility.Visible
                || !root.Q<Button>("strongBlow").enabledSelf
            )
                throw new Exception("Combat HUD did not return after observation");
            Capture("exploration-forest");
            Press("skipRoad");
            for (int j = 0; j < 5; j++)
                yield return null;
            Capture("exploration-omen");
            Resize(1280, 720);
            for (int j = 0; j < 5; j++)
                yield return null;
            Capture("exploration-wide");
            Resize(720, 1280);
            for (int j = 0; j < 5; j++)
                yield return null;
            Press("slash");
            yield return null;
            if (!screen.Animating)
                throw new Exception("Cannot attack a guardian");
            Press("next");
            yield return null;
            foreach (var step in CheckWavesAndOmen(f))
                yield return step;
        }
        Debug.Log("Encounter checks passed: journal, route decisions, phantom and combat");
    }
}
