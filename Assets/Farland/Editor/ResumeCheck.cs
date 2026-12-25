using System;
using System.Collections;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    // Recreate the document from serialized data, never touching the editor's own save.
    static IEnumerable RestartScreen(string snapshot)
    {
        screen.enabled = false;
        yield return null;
        TownInventory.TestSnapshot = snapshot;
        screen.enabled = true;
        arena = doc.rootVisualElement.Q<Arena>();
        for (int i = 0; i < 12; i++)
            yield return null;
    }

    static IEnumerable ReloadFromSnapshot(string snapshot)
    {
        foreach (var step in RestartScreen(snapshot))
            yield return step;
        if (!doc.rootVisualElement.Q<Button>("resumeGame").enabledSelf)
            throw new Exception("No resume button for a valid save");
        Press("resumeGame");
        for (int i = 0; i < 16; i++)
            yield return null;
    }

    static IEnumerable CheckResume()
    {
        // Registered V3 save from before guide flags existed.
        const string earlier =
            "{\"gold\":455,\"holdings\":[{\"item\":0,\"price\":50},{\"item\":1,\"price\":80}],\"weapon\":1,\"armor\":-1,\"accessory\":-1,\"profession\":0,\"experience\":101,\"training\":[{\"job\":0,\"earned\":8,\"learned\":0}],\"missingHp\":43,\"missingMp\":0,\"currentTown\":\"Haarlen\",\"playerName\":\"旅人\",\"allegiance\":2,\"personalElement\":2,\"iconId\":0,\"treasuries\":[0,0,15]}";
        foreach (var frame in ReloadFromSnapshot(earlier))
            yield return frame;
        var root = doc.rootVisualElement;
        void Verify(bool guiding = false)
        {
            var bag = screen.ReplayInventory;
            if (
                screen.CurrentTown != "Haarlen"
                || root.Q("homeScreen") != null
                || root.Q("letter") != null
                || bag.Gold != 455
                || !bag.Registered
                || !bag.HasTutorial
                || (!guiding && root.Q("lessonTip") != null)
                || bag.Stats.Level != 2
                || bag.Stats.Training.Available != 8
                || bag.CurrentHp != 53
                || bag.CurrentMp != 53
                || bag.Equipment.Weapon.Id != ItemId.WatchKnife
                || bag.Treasury(Country.Wind) != 15
            )
                throw new Exception("Save did not restore the plaza and inventory");
            // Catch a blank camera or an invisible document even if the model was restored.
            var image = ReadFrame();
            int lit = 0;
            for (int x = 5; x < 100; x += 10)
            for (int y = 15; y < 85; y += 10)
                if (
                    image.GetPixel(image.width * x / 100, image.height * y / 100).maxColorComponent
                    > .18f
                )
                    lit++;
            if (lit < 22 || root.Q<Button>("depart").worldBound.width < 10)
                throw new Exception($"Resume left a blank screen, {lit} samples");
        }
        Verify();
        Capture("resume-plaza");
        foreach (
            string button in new[]
            {
                "heroPortrait",
                "back",
                "toHome",
                "resumeGame",
                "depart",
                "back",
            }
        )
        {
            Press(button);
            for (int i = 0; i < 6; i++)
                yield return null;
        }
        Verify();
        foreach (var frame in ReloadFromSnapshot(TownInventory.TestSnapshot))
            yield return frame;
        Verify();
        var skipped = earlier.Replace("\"gold\":455", "\"gold\":455,\"pendingLessons\":0");
        foreach (var frame in ReloadFromSnapshot(skipped))
            yield return frame;
        if (
            screen.ReplayInventory.HasTutorial
            || root.Q("lessonTip") != null
            || root.Q("letter") != null
            || screen.ReplayInventory.Gold != 455
        )
            throw new Exception("New encounter hints reactivated a previously skipped guide");
        // A pending field tip must not block the plaza while the editor is
        // importing its optional stylesheet or if the asset was left out of a build.
        var active = earlier.Replace("\"gold\":455", "\"gold\":455,\"pendingLessons\":2");
        foreach (var frame in ReloadFromSnapshot(active))
            yield return frame;
        Verify(true);
        bool available = Resources.Load<StyleSheet>("Recruit");
        bool portrait = Resources.Load<Texture2D>("Art/RecruitAdvisor");
        if (
            (root.Q("lessonTip") != null) != available
            || (root.Q("advisorIcon") != null) != (available && portrait)
        )
            throw new Exception("Failed to restore the pending guide or its fallback");
        Press("depart");
        for (int i = 0; i < 5; i++)
            yield return null;
        if (root.Q<Button>("grassland") == null)
            throw new Exception("The restored guide blocked departure");
        Press("back");
        for (int i = 0; i < 5; i++)
            yield return null;
        Verify(true);
        Debug.Log(
            "Resume checks passed: V3 snapshot, rendered plaza, profile, destinations, Home and reload, guide stylesheet="
                + available
                + ", advisor="
                + portrait
        );
    }
}
