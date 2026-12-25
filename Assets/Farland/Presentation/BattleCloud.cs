using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

// Cloud-first sorties. The server issues the seeds at departure and replays the
// actions at settlement, so the device never decides a battle's randomness or its
// reward. A run holds up to ten battles; a longer stay in a field settles and departs
// again. The actions live only in memory until they are sent.
public sealed partial class BattleScreen
{
    [Serializable]
    sealed class Departure
    {
        public string run_id;
        public int[] seeds;
        public int reserved;
        public EncounterCard[] battles;
    }

    static CloudSession Cloud => CloudSession.Active;

    string runId,
        runArea,
        runQuest;
    int[] runSeeds;
    int seedIndex,
        reserved;
    EncounterCard[] runCards;
    EncounterCard card;
    ExplorationResult settlement;
    bool resolvingTurn;
    readonly List<string> runActs = new();
    readonly StringBuilder battleActs = new();

    // connecting: the save is not read yet. The home screen shows it only once, when it is
    // built, so it must not open before (Update asks for it from the first frame).
    bool waitingForCloud,
        launching,
        connecting;
    Label connection;

    bool SeedsLeft => runSeeds != null && seedIndex < runSeeds.Length;

    void Connect()
    {
        if (Application.isBatchMode)
        {
            inventory = TownInventory.LoadTestSnapshot();
            OpenHome();
            return;
        }
        connecting = true;
        hud.style.display = arena.style.display = DisplayStyle.None;
        TownInventory.DeleteRetiredSaves();
        var session = CloudSession.Start();
        Attach(session);
        StartCoroutine(Open(session));
    }

    void Attach(CloudSession session)
    {
        session.LocalFingerprint = () => launching ? null : inventory?.Fingerprint();
        session.Replaced -= Replace;
        session.Replaced += Replace;
        session.Synced -= SyncStamina;
        session.Synced += SyncStamina;
    }

#if UNITY_EDITOR
    public void AttachReplay(CloudSession session)
    {
        if (!Application.isBatchMode)
            throw new InvalidOperationException();
        Attach(session);
        inventory.Overwrite(session.State);
        town.RefreshJourney();
    }
#endif

    void SyncStamina(CloudState state) => inventory?.SyncExtras(state);

    // Points in the account plus the battles this run already paid for.
    int StaminaLeft =>
        inventory.Stamina + (runSeeds == null ? 0 : Math.Max(0, reserved - seedIndex));

    IEnumerator Open(CloudSession session)
    {
        connecting = true;
        if (town != null)
        {
            // A failed settlement may reconnect from the result screen.
            // Dismount it before dropping the character it was displaying.
            EndExploration();
            if (journal != null)
                CloseJournal();
            arena.SetVisible(false);
            hud.style.display = arena.style.display = DisplayStyle.None;
            inTown = true;
        }
        ShowConnection("サーバーに接続しています…", null);
        inventory = null;
        bool ok = false;
        yield return session.Open(r => ok = r);
        // A sortie that ended with the app cannot be settled: its actions are gone.
        if (ok && session.State?.run?.Open == true)
        {
            bool closed = false;
            session.Send("abandon", "", reply => closed = reply != null);
            while (session.Busy)
                yield return null;
            ok = closed && session.State != null && session.State.run?.Open != true;
        }
        if (!ok && session.SignInLost)
        {
            ShowConnection(
                "ログインの記録が無効になっています。\nセーブデータはサーバーに残っている場合があります。\nタップしてタイトルへ",
                () =>
                {
                    HideConnection();
                    connecting = false;
                    OpenHome();
                }
            );
            yield break;
        }
        if (!ok)
        {
            ShowConnection(
                "サーバーに接続できませんでした。\nタップして再試行",
                () => StartCoroutine(Open(session))
            );
            yield break;
        }
        HideConnection();
        var state = session.State;
        inventory = state != null && state.registered ? TownInventory.FromCloud(state) : null;
        connecting = false;
        OpenHome();
    }

    void ShowConnection(string message, Action retry)
    {
        if (connection == null)
        {
            connection = new Label { name = "cloudConnection" };
            connection.style.position = Position.Absolute;
            connection.style.left =
                connection.style.right =
                connection.style.top =
                connection.style.bottom =
                    0;
            connection.style.unityTextAlign = TextAnchor.MiddleCenter;
            connection.style.fontSize = 34;
            connection.style.color = Color.white;
            connection.style.backgroundColor = new Color(0, 0, 0, .82f);
            connection.style.whiteSpace = WhiteSpace.Normal;
            connection.RegisterCallback<ClickEvent>(_ => (connection.userData as Action)?.Invoke());
        }
        connection.text = message;
        connection.userData = retry;
        if (connection.parent == null)
            root.Add(connection);
        connection.BringToFront();
    }

    void HideConnection() => connection?.RemoveFromHierarchy();

    // The server's state replaces the device's view after a refusal or a mismatch.
    void Replace(CloudState state)
    {
        if (inventory == null || state == null || home != null)
            return;
        // In-flight actions have not yet been submitted. A load immediately
        // after depart still has the pre-battle HP and wallet.
        if (inventory.Deployed && state.run?.Open == true && runId == state.run.id)
            return;
        inventory.Overwrite(state);
        if (inTown && town != null && journal == null)
            EnterTown(inventory.CurrentTown ?? TownLayout.Start, true);
    }

    // Registration happens on the server. A fresh start over an existing character
    // begins a new anonymous account, so the old record can never come back.
    void LaunchCloud(bool fresh, string name, Country country, Element element, int icon)
    {
        if (launching)
            return;
        if (!fresh && inventory != null && inventory.Registered)
        {
            EnterWorld(inventory);
            return;
        }
        StartCoroutine(Register(fresh, name, country, element, icon));
    }

    IEnumerator Register(bool fresh, string name, Country country, Element element, int icon)
    {
        launching = true;
        var session = Cloud;
        ShowConnection("冒険者を登録しています…", null);
        bool ok = true;
        if (fresh && (session.State != null || session.SignInLost))
            yield return session.StartOver(r => ok = r);
        string reply = null;
        if (ok)
        {
            session.Send(
                "register",
                $"\"chosen\":{CloudSession.Quote(name.Trim())},\"nation\":{(int)country},"
                    + $"\"affinity_id\":{(int)element},\"portrait_id\":{icon},\"fresh\":true",
                r => reply = r
            );
            while (session.Busy)
                yield return null;
        }
        launching = false;
        if (reply == null || session.State == null || !session.State.registered)
        {
            ShowConnection("登録できませんでした。\nタップして戻る", HideConnection);
            yield break;
        }
        HideConnection();
        var next = TownInventory.FromCloud(session.State);
        next.StartGuide(Job.Apprentice);
        EnterWorld(next);
    }

    // Departure asks the server for the run's seeds before the first battle starts.
    void DepartCloud(string area, string quest, Action begin)
    {
        if (Cloud == null)
        {
            begin();
            return;
        }
        if (waitingForCloud)
            return;
        waitingForCloud = true;
        inventory.Deployed = true;
        string fields =
            $"\"destination\":{CloudSession.Quote(area)}"
            + (quest == null ? "" : $",\"quest\":{CloudSession.Quote(quest)}");
        Cloud.Send(
            "depart",
            fields,
            reply =>
            {
                waitingForCloud = false;
                var departure = reply == null ? null : JsonUtility.FromJson<Departure>(reply);
                if (!inTown || !AcceptDeparture(departure, area, quest))
                {
                    inventory.Deployed = false;
                    return;
                }
                begin();
            }
        );
    }

    bool AcceptDeparture(Departure d, string area, string quest)
    {
        if (d?.seeds == null || d.seeds.Length == 0)
            return false;
        if (
            d.battles == null
            || d.battles.Length != d.seeds.Length
            || Array.Exists(d.battles, x => x?.foe == null)
        )
        {
            // Do not reconstruct a different opponent from a seed on an old server.
            Cloud.Send("abandon");
            ShowConnection(
                "出撃データの形式が異なります。サーバーの更新を確認してください。",
                HideConnection
            );
            return false;
        }
        runId = d.run_id;
        runArea = area;
        runQuest = quest;
        runSeeds = d.seeds;
        runCards = d.battles;
        reserved = Math.Max(d.reserved, runSeeds.Length);
        inventory.ChangeStamina(-reserved);
        seedIndex = 0;
        runActs.Clear();
        battleActs.Clear();
        return true;
    }

    int? NextSeed()
    {
        settlement = null;
        card = null;
#if UNITY_EDITOR
        if (Application.isBatchMode && ReplayCard != null)
        {
            card = ReplayCard;
            ReplayCard = null;
        }
#endif
        if (Cloud == null)
            return null;
        if (!SeedsLeft)
            throw new InvalidOperationException("No server battle remaining");
        card = runCards[seedIndex];
        return runSeeds[seedIndex++];
    }

    void RecordAct(Move move)
    {
        if (Cloud == null || runId == null)
            return;
        battleActs.Append(Act(move));
        if (duel.Finished)
        {
            runActs.Add(battleActs.ToString());
            battleActs.Clear();
        }
    }

    // The battle ended during the opponent's opening, without a single command.
    void RecordOpening()
    {
        if (Cloud != null && runId != null)
            runActs.Add("");
    }

    static char Act(Move move) =>
        move switch
        {
            Move.Slash => 'S',
            Move.Flee => 'F',
            Move.StrongBlow => 'N',
            Move.PowerAttack => 'P',
            Move.ShieldBash => 'B',
            Move.Guard => 'D',
            Move.Focus => 'M',
            Move.QuickAttack => 'Q',
            Move.WeakPoint => 'W',
            Move.PoisonBlade => 'T',
            Move.Heal => 'H',
            Move.Fireball => 'R',
            Move.Blizzard => 'I',
            _ => throw new ArgumentOutOfRangeException(nameof(move)),
        };

    // Sends the finished battles. Commands queue in order, so the town can carry on.
    void Settle(Action<bool> done = null)
    {
        if (Cloud == null || runId == null)
        {
            done?.Invoke(true);
            return;
        }
        var acts = runActs.ToArray();
        string id = runId;
        int unused = reserved - acts.Length;
        runId = null;
        runCards = null;
        reserved = 0;
        runSeeds = null;
        runActs.Clear();
        battleActs.Clear();
        if (acts.Length == 0)
        {
            // No battle was finished: close the run as a forfeit.
            Cloud.Send("abandon", "", r => done?.Invoke(r != null));
            return;
        }
        // The server returns the stamina of battles that never took place.
        inventory.ChangeStamina(unused);
        var list = new StringBuilder();
        foreach (var act in acts)
            list.Append(list.Length == 0 ? "" : ",").Append(CloudSession.Quote(act));
        Cloud.Send(
            "settle",
            $"\"slot\":{CloudSession.Quote(id)},\"acts\":[{list}]",
            r =>
            {
                if (r != null)
                {
                    settlement = JsonUtility.FromJson<ExplorationResult>(r);
                    if (settlement?.journey != null)
                        inventory.Journey = settlement.journey;
                }
                done?.Invoke(r != null);
            }
        );
    }

    // The final slot may be a choice, a rare chest or a new route. Commit the
    // finishing move before its animation so the choices survive a restart.
    void CloseBatch()
    {
        if (Cloud == null || runId == null || (!duel.Finished) || (SeedsLeft && CanContinue))
            return;
        resolvingTurn = true;
        Settle(ok =>
        {
            resolvingTurn = false;
            if (!ok)
            {
                StopAuto();
                ShowConnection(
                    "戦闘結果を確認できませんでした。タップして再接続",
                    () => StartCoroutine(Open(Cloud))
                );
            }
        });
    }

    // After ten battles in a field, settle and depart again before the next one.
    bool ResupplyBeforeContinue()
    {
        if (Cloud == null || SeedsLeft)
            return false;
        if (waitingForCloud || resolvingTurn)
            return true;
        if (inventory.Stamina < 1)
        {
            ReturnToTown("スタミナを使い切ったので、街に戻った。");
            return true;
        }
        waitingForCloud = true;
        string area = runArea,
            quest = runQuest;
        Settle(ok =>
        {
            if (!ok)
            {
                waitingForCloud = false;
                ReturnToTown();
                return;
            }
            Cloud.Send(
                "depart",
                $"\"destination\":{CloudSession.Quote(area)}"
                    + (quest == null ? "" : $",\"quest\":{CloudSession.Quote(quest)}"),
                reply =>
                {
                    waitingForCloud = false;
                    var departure = reply == null ? null : JsonUtility.FromJson<Departure>(reply);
                    if (!AcceptDeparture(departure, area, quest))
                    {
                        ReturnToTown();
                        return;
                    }
                    if (!inTown)
                        ContinueBattle();
                }
            );
        });
        return true;
    }
}
