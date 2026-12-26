using System;
using System.Collections;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    // Play the full sequence. Skipping attacks would hide both the first
    // ghost's departure and an erroneous victory or miss on the next one.
    static IEnumerable CheckWavesAndOmen(EncounterCases f, bool film = false)
    {
        if (f == null)
            throw new Exception("Use -withEncounterFixtures");
        var inventory = TownInventory.FromCloud(JsonUtility.FromJson<CloudState>(f.trip.after));
        JsonUtility.FromJsonOverwrite("{\"experience\":4800}", inventory);
        string snapshot = JsonUtility.ToJson(inventory);
        bool preference = JourneyOptions.Pause;
        try
        {
            foreach (bool auto in film ? new[] { true } : new[] { true, false })
            {
                foreach (var step in ReloadFromSnapshot(snapshot))
                    yield return step;
                var root = doc.rootVisualElement;
                var toggle = root.Q<Button>("auto");
                string Text(string id) => root.Q<Label>(id).text;
                screen.ReplaySeed = 1643;
                screen.ReplayCard = Array.Find(f.cards, c => c.site == "ruins");
                JourneyOptions.Pause = true;
                Press("depart");
                yield return null;
                if (film)
                    recorder = new ReplayCapture("Logs/ruins-replay");
                Press("grassland");
                foreach (var step in WaitForIntro())
                    yield return step;
                if (!Text("rivalName").Contains("1/2"))
                    throw new Exception("Missing first ghost");
                if (auto)
                    Press("auto");
                bool arrived = false;
                for (int n = 0; n < 480 && arena.RewardTime < 0; n++)
                {
                    if (!auto && !screen.Animating)
                        Press("slash");
                    yield return null;
                    if (arena.Reinforcing)
                    {
                        if (arena.Miss || screen.ReplayResultAudio.clip || arena.RewardTime >= 0)
                            throw new Exception(
                                "A reinforcement triggered a miss or a premature victory"
                            );
                        if (!arrived && arena.Elapsed > .36f)
                        {
                            if (
                                !Text("rivalName").Contains("2/2")
                                || Text("damagePopup") != "2体目！"
                                || Text("rp").StartsWith("0 /")
                            )
                                throw new Exception("The new ghost was not identified");
                            arrived = true;
                            Capture("ruins-second");
                        }
                    }
                    if (arena.RewardTime < 0)
                        CheckAutoStopAudio(false);
                }
                if (
                    !arrived
                    || arena.RewardTime < 0
                    || !screen.ReplayResultAudio.clip
                    || arena.RivalAlive
                )
                    throw new Exception("Missing victory on the second ghost");
                for (int j = 0; j < (film ? 115 : 70); j++)
                    yield return null;
                CheckAutoStopAudio(auto);
                if (auto && !toggle.ClassListContains("paused"))
                    throw new Exception("The second ghost did not stop auto");

                // The lake has a guaranteed omen. It pauses before battle only
                // when that preference is on, and never schedules a result gong.
                if (!auto)
                    Press("auto");
                var next = Array.Find(f.cards, c => c.site == (auto ? "lake" : "sky"));
                if (auto)
                    next.confirmed = "水に映る月だけが満ちている";
                else
                    next.entrance = "rainbow";
                screen.ReplayCard = next;
                Press("continue");
                foreach (var step in WaitForIntro())
                {
                    yield return step;
                    CheckAutoStopAudio(false);
                }
                for (int j = 0; j < 45; j++)
                {
                    yield return null;
                    CheckAutoStopAudio(false);
                }
                if (!toggle.ClassListContains("paused") || screen.Animating)
                    throw new Exception("The omen must still wait for the player");
                if (film)
                {
                    recorder.Dispose();
                    recorder = null;
                }
            }
        }
        finally
        {
            JourneyOptions.Pause = preference;
            screen.ReplaySeed = null;
        }
        Debug.Log("Waves passed: two separate ghosts, one victory, silent arrival at the lake");
    }
}
