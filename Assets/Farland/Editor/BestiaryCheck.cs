using System;
using System.Collections;
using System.IO;
using System.Linq;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    [Serializable]
    sealed class BookCases
    {
        public string before,
            partial,
            ready,
            completed,
            herb,
            afterHerb,
            pill,
            full,
            claimed,
            rest,
            used,
            afterUse;
    }

    static IEnumerable CheckBestiary()
    {
        var root = doc.rootVisualElement;
        void Require(bool ok, string message)
        {
            if (!ok)
                throw new Exception("Bestiary: " + message);
        }
        // A bare Unity run still covers the missing-directory path, without
        // importing anyone's live save or reusing stale local fixtures.
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-withEncounterFixtures") < 0)
        {
            foreach (
                var step in ReloadFromSnapshot(
                    "{\"gold\":50,\"weapon\":0,\"armor\":-1,\"accessory\":-1,\"playerName\":\"旅人\",\"allegiance\":1,\"personalElement\":1,\"currentTown\":\"Haarlen\",\"guideVersion\":5}"
                )
            )
                yield return step;
            screen.ReplayExplore(new JourneyState());
            yield return null;
            Press("journal");
            for (int i = 0; i < 4; i++)
                yield return null;
            Press("openBestiary");
            for (int i = 0; i < 5; i++)
                yield return null;
            Require(
                root.Q<Label>("journalNotice").text.Contains("読み込めません"),
                "missing records"
            );
            Press("journalBack");
            yield break;
        }

        var f = JsonUtility.FromJson<BookCases>(File.ReadAllText("Logs/bestiary.json"));
        var before = JsonUtility.FromJson<CloudState>(f.before);
        foreach (
            var step in ReloadFromSnapshot(JsonUtility.ToJson(TownInventory.FromCloud(before)))
        )
            yield return step;
        root = doc.rootVisualElement;
        var examples = JsonUtility.FromJson<Bestiary>(f.completed);
        Require(
            examples.sections.Length == 6 && examples.sections.Sum(s => s.total) == 52,
            "roster"
        );
        var current = f.before;
        var book = f.partial;
        bool interruptRefresh = true;
        int claims = 0,
            uses = 0;
        string Transport(string path, string body)
        {
            switch (path)
            {
                case "rest/v1/rpc/load":
                    // Lose only the refresh following a successful herb claim.
                    if (claims == 1 && interruptRefresh)
                    {
                        interruptRefresh = false;
                        return null;
                    }
                    return current;
                case "rest/v1/rpc/bestiary":
                    Require(body == "{}", "read should not submit any player data");
                    return book;
                case "rest/v1/rpc/claim_bestiary":
                    string area = claims == 0 ? "grassland" : "mine";
                    Require(
                        claims < 2
                            && body.Contains("\"field\":\"" + area + "\"")
                            && body.Contains(
                                "\"rev\":" + JsonUtility.FromJson<CloudState>(current).revision
                            )
                            && !body.Contains("prize"),
                        "unexpected claim " + body
                    );
                    current = claims == 0 ? f.afterHerb : f.full;
                    return claims++ == 0 ? f.herb : f.pill;
                case "rest/v1/rpc/use_pill":
                    Require(
                        ++uses == 1
                            && body.Contains(
                                "\"rev\":" + JsonUtility.FromJson<CloudState>(current).revision
                            )
                            && !body.Contains("power"),
                        "unexpected use " + body
                    );
                    current = f.afterUse;
                    return f.used;
                default:
                    throw new Exception("Unexpected request " + path + " " + body);
            }
        }
        IEnumerable Tap(string id)
        {
            Press(id);
            for (int i = 0; i < 9; i++)
                yield return null;
        }
        var session = CloudSession.BeginReplay(before, Transport);
        try
        {
            screen.AttachReplay(session);
            for (int i = 0; i < 6; i++)
                yield return null;
            foreach (var step in Tap("journal"))
                yield return step;
            foreach (var step in Tap("openBestiary"))
                yield return step;
            Require(root.Q<Label>("bookCount").text == "9 / 10 種", "partial progress");
            Require(
                root.Q("claimBestiary") == null
                    && !root.Q<Button>("monster10").enabledSelf
                    && root.Q("monster10").Q<Label>("bookName").text == "？？？",
                "hidden entry"
            );
            foreach (
                var step in WorldViews(
                    false,
                    "bestiary-partial",
                    0,
                    "bookTabgrassland",
                    "bookTabphantom",
                    "monster1",
                    "monster2"
                )
            )
                yield return step;
            foreach (var step in Tap("monster1"))
                yield return step;
            Require(
                root.Q<Label>("monsterName").text == "スライム"
                    && root.Query(className: "monsterStat").ToList().Count == 8
                    && root.Q("monsterSkill").Q<Label>("statResult").text == "泡はじき",
                "slime details"
            );
            foreach (
                var step in WorldViews(
                    false,
                    "bestiary-detail",
                    0,
                    "monsterName",
                    "nextMonster",
                    "previousMonster"
                )
            )
                yield return step;
            foreach (var step in Tap("previousMonster"))
                yield return step;
            Require(
                root.Q<Label>("monsterName").text == "野オオカミ",
                "navigation revealed a locked entry"
            );
            foreach (var step in Tap("nextMonster"))
                yield return step;
            foreach (var step in Tap("journalBack"))
                yield return step;
            foreach (var step in Tap("bookTabmine"))
                yield return step;
            Require(
                !root.Q<Button>("monster13").enabledSelf && root.Q("claimBestiary") == null,
                "empty mine"
            );
            Capture("bestiary-locked");
            foreach (var step in Tap("journalBack"))
                yield return step;
            foreach (var step in Tap("journalBack"))
                yield return step;
            foreach (var step in Tap("heroPortrait"))
                yield return step;
            root.Q<ScrollView>("statusScroll").ScrollTo(root.Q("statusBestiary"));
            for (int i = 0; i < 4; i++)
                yield return null;
            Capture("bestiary-status");
            foreach (var step in Tap("statusBestiary"))
                yield return step;
            Require(root.Q<Label>("bookCount").text == "9 / 10 種", "status did not open the book");
            foreach (var step in Tap("journalBack"))
                yield return step;
            Require(
                root.Q("statusBestiary") != null && root.Q("journalShade") == null,
                "return to status"
            );
            foreach (var step in Tap("back"))
                yield return step;
        }
        finally
        {
            session.EndReplay();
        }
        yield return null;

        current = f.ready;
        book = f.completed;
        session = CloudSession.BeginReplay(JsonUtility.FromJson<CloudState>(current), Transport);
        try
        {
            screen.AttachReplay(session);
            for (int i = 0; i < 5; i++)
                yield return null;
            Require(root.Q<Button>("journal").text.Contains("！"), "town reward badge");
            Capture("bestiary-town");
            foreach (var step in Tap("journal"))
                yield return step;
            Capture("bestiary-journal");
            foreach (var step in Tap("openBestiary"))
                yield return step;
            foreach (
                var step in WorldViews(
                    false,
                    "bestiary-grass",
                    0,
                    "claimBestiary",
                    "monster1",
                    "kingIcon"
                )
            )
                yield return step;
            foreach (var step in Tap("claimBestiary"))
                yield return step;
            Require(
                claims == 1
                    && !interruptRefresh
                    && screen.ReplayInventory.Herbs == 1
                    && screen.ReplayInventory.BestiaryReady,
                "one herb, second field ready"
            );
            foreach (
                var step in WorldViews(
                    false,
                    "bestiary-king",
                    0,
                    "kingIcon",
                    "openRecovery",
                    "backToBook"
                )
            )
                yield return step;
            foreach (var step in Tap("backToBook"))
                yield return step;
            Require(root.Q("claimBestiary") == null, "herb remained claimable");
            foreach (var s in new[] { "rare", "hunt", "special", "phantom" })
            {
                foreach (var step in Tap("bookTab" + s))
                    yield return step;
                Require(root.Q("claimBestiary") == null, s + " has an award");
                Capture("bestiary-" + s);
                if (s == "rare")
                {
                    foreach (var step in Tap("monster12"))
                        yield return step;
                    Require(
                        root.Q<Label>("monsterName").text == "星冠の霊鹿"
                            && root.Q<Label>("monsterTotal").text.Contains("2"),
                        "two fields, one rare record"
                    );
                    Capture("bestiary-stag");
                    foreach (var step in Tap("journalBack"))
                        yield return step;
                }
                if (s == "special")
                {
                    foreach (var step in Tap("monster101"))
                        yield return step;
                    Capture("bestiary-forest");
                    foreach (var step in Tap("journalBack"))
                        yield return step;
                    var scroll = root.Q<ScrollView>("journalScroll");
                    scroll.ScrollTo(root.Q("monster123"));
                    for (int i = 0; i < 4; i++)
                        yield return null;
                    float y = scroll.scrollOffset.y;
                    Require(y > 100, "long section did not scroll");
                    foreach (var step in Tap("monster123"))
                        yield return step;
                    Require(
                        root.Q<Label>("monsterName").text == "砂都の大公",
                        "bottom row could not open"
                    );
                    Capture("bestiary-desert");
                    foreach (var step in Tap("journalBack"))
                        yield return step;
                    Require(
                        Mathf.Abs(root.Q<ScrollView>("journalScroll").scrollOffset.y - y) < 2,
                        "return lost the scroll position"
                    );
                }
            }
            foreach (var step in Tap("bookTabmine"))
                yield return step;
            Capture("bestiary-mine");
            foreach (var step in Tap("claimBestiary"))
                yield return step;
            Require(
                claims == 2
                    && screen.ReplayInventory.Pills == 1
                    && !screen.ReplayInventory.BestiaryReady,
                "pill or badge"
            );
            Capture("bestiary-pill");
            foreach (var step in Tap("openRecovery"))
                yield return step;
            Require(
                !root.Q<Button>("usePill").enabledSelf && !screen.ReplayInventory.TryUsePill(),
                "wasted pill at cap"
            );
            Capture("bestiary-full");
            foreach (var step in Tap("back"))
                yield return step;
            book = f.claimed;
            foreach (var step in Tap("journal"))
                yield return step;
            foreach (var step in Tap("openBestiary"))
                yield return step;
            Require(
                root.Q("bookReceived") != null && root.Q("claimBestiary") == null,
                "paid fields after reopen"
            );
            Capture("bestiary-received");
            foreach (var step in Tap("journalBack"))
                yield return step;
            foreach (var step in Tap("journalBack"))
                yield return step;
        }
        finally
        {
            session.EndReplay();
        }
        yield return null;
        current = f.rest;
        session = CloudSession.BeginReplay(JsonUtility.FromJson<CloudState>(current), Transport);
        try
        {
            screen.AttachReplay(session);
            for (int i = 0; i < 5; i++)
                yield return null;
            foreach (var step in Tap("staminaRow"))
                yield return step;
            foreach (
                var step in WorldViews(
                    false,
                    "bestiary-rest",
                    0,
                    "herbCount",
                    "usePill",
                    "buyHerb",
                    "back"
                )
            )
                yield return step;
            foreach (var step in Tap("usePill"))
                yield return step;
            var bag = screen.ReplayInventory;
            Require(
                uses == 1
                    && bag.Stamina == 105
                    && bag.ItemRecoveryLeft == 20
                    && bag.Pills == 0
                    && bag.Herbs == 1
                    && !bag.TryUsePill(),
                "one +50 recovery"
            );
            Capture("bestiary-used");
            foreach (var step in Tap("back"))
                yield return step;
        }
        finally
        {
            session.EndReplay();
        }
        yield return null;
        foreach (var step in CheckGameSettings())
            yield return step;
        Debug.Log(
            "Bestiary passed: 52 entries, locked profiles, both field claims, shared rare species, cap, use, reload"
        );
    }
}
