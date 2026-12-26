using System;
using System.Collections;
using System.IO;
using System.Linq;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    [Serializable]
    sealed class SettingsTrip
    {
        public string before,
            issued,
            opened,
            acts,
            paid,
            after,
            atlas;
    }

    // Only the test DB uses non-unit multipliers. The client receives exactly
    // the projections made before/after the admin restored the normal values.
    static IEnumerable CheckGameSettings()
    {
        var trip = JsonUtility.FromJson<SettingsTrip>(File.ReadAllText("Logs/settings.json"));
        var initial = JsonUtility.FromJson<CloudState>(trip.before);
        foreach (
            var step in ReloadFromSnapshot(JsonUtility.ToJson(TownInventory.FromCloud(initial)))
        )
            yield return step;
        Duel.PlainReplay = false;
        var root = doc.rootVisualElement;
        int starts = 0,
            ends = 0,
            loads = 0;
        string Transport(string path, string body)
        {
            switch (path)
            {
                case "rest/v1/rpc/atlas":
                    return trip.atlas;
                case "rest/v1/rpc/depart":
                    if (++starts != 1 || body.Contains("multiplier") || !body.Contains("\"rev\":0"))
                        throw new Exception("Unexpected boosted departure " + body);
                    return trip.issued;
                case "rest/v1/rpc/load":
                    loads++;
                    return ends == 0 ? trip.opened : trip.after;
                case "rest/v1/rpc/settle":
                    if (
                        ++ends != 1
                        || !body.Contains("\"acts\":[\"" + trip.acts + "\"]")
                        || body.Contains("multiplier")
                        || !body.Contains("\"rev\":1")
                    )
                        throw new Exception("Unexpected boosted settlement " + body);
                    return trip.paid;
                default:
                    throw new Exception("Unexpected call " + path + " " + body);
            }
        }

        var session = CloudSession.BeginReplay(initial, Transport);
        try
        {
            screen.AttachReplay(session);
            screen.ReplaySeed = null;
            for (int i = 0; i < 6; i++)
                yield return null;
            Press("journal");
            for (int i = 0; i < 4; i++)
                yield return null;
            root.Q<ScrollView>("journalScroll").ScrollTo(root.Q("openOdds"));
            for (int i = 0; i < 4; i++)
                yield return null;
            Press("openOdds");
            for (int i = 0; i < 8; i++)
                yield return null;
            if (
                !root.Q<Label>("activeMultipliers").text.Contains("連鎖 ×4")
                || !root.Query<Label>()
                    .ToList()
                    .Any(label => label.text.Contains("探索ゲージも10倍"))
                || !root.Query<Label>()
                    .ToList()
                    .Any(label => label.text.Contains("出現率が 1.5 倍"))
                || !root.Q<Label>("superBoostRule").text.Contains("1/15")
                || !root.Q<Label>("superBoostRule").text.Contains("50 戦")
                || !root.Q<Label>("superBoostRule").text.Contains("出現率が 2 倍")
                || !root.Q<Button>("odds1").text.Contains("8.695")
            )
                throw new Exception("Atlas omitted the configured multipliers");
            Capture("settings-odds");
            root.Q<ScrollView>("journalScroll").ScrollTo(root.Q("odds1"));
            for (int i = 0; i < 5; i++)
                yield return null;
            Press("odds1");
            for (int i = 0; i < 5; i++)
                yield return null;
            if (
                !root.Query<Label>().ToList().Any(label => label.text.Contains("精霊の泉　60%"))
                || !root.Query<Label>().ToList().Any(label => label.text.Contains("隕石の丘　20%"))
            )
                throw new Exception("Atlas omitted the effective forest route");
            Capture("settings-chain");
            for (int i = 0; i < 3; i++)
            {
                Press("journalBack");
                for (int j = 0; j < 6; j++)
                    yield return null;
            }
            Press("depart");
            yield return null;
            Press("grassland");
            for (int i = 0; i < 48; i++)
                yield return null;
            if (
                screen.CurrentFoe?.Experience != 100
                || screen.CurrentFoe?.JobPoints != 10
                || screen.CurrentFoe?.Gold != 160
                || root.Q<Label>("explorationMeter").text != "探索 90"
            )
                throw new Exception("Unity ignored the issued rewards");
            foreach (char move in trip.acts)
            {
                if (move != 'S')
                    throw new Exception("Expected an ordinary attack");
                Press("slash");
                yield return null;
                Press("next");
                for (int i = 0; i < 3; i++)
                    yield return null;
            }
            for (int i = 0; i < 15; i++)
                yield return null;
            if (
                screen.Player.Level != 2
                || root.Q<Label>("rewardJob").text != "ジョブPT +10"
                || root.Q<Label>("rewardExp").text != "+105 EXP"
                || root.Q<Label>("rewardGold").text != "+160 G"
                || root.Q<Label>("explorationMeter").text != "探索 0"
                || root.Q<Label>("boostTitle").text != "ブースト中"
                || root.Q<Label>("boostOdds").text != "特殊エリア ×1.5"
                || root.Q<Label>("boostRemaining").text != "残り 10 戦"
            )
                throw new Exception("Boosted victory display mismatch");
            Capture("settings-victory");
            Press("next");
            for (int i = 0; i < 18; i++)
                yield return null;
            var bag = screen.ReplayInventory;
            var after = JsonUtility.FromJson<CloudState>(trip.after);
            if (
                session.Busy
                || loads != 2
                || ends != 1
                || bag.CurrentHp != after.hp
                || bag.Stamina != 99
                || bag.Gold != 210
                || bag.Journey.battle_count != 10
                || bag.Journey.gauge != 0
                || bag.Journey.boost != 10
                || bag.Stats.Training.Available != 10
            )
                throw new Exception(
                    $"Boosted settlement mismatch {loads}/{ends} {bag.CurrentHp}/{after.hp} {bag.Stamina} {bag.Gold} {bag.Journey.battle_count}"
                );
        }
        finally
        {
            session.EndReplay();
        }
        Debug.Log(
            "Game settings passed: effective entry and chain rates, 10x victory, level and reload"
        );
        foreach (var step in CheckSuperBoost(false))
            yield return step;
    }
}
