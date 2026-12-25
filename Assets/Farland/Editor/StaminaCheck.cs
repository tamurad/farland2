using System;
using System.Collections;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

public static partial class BattleCheck
{
    // The panel and the device's estimate. The server's rules are in Tests/PlayerData/stamina.sql.
    static IEnumerable CheckStamina()
    {
        string Save(int stamina, int herbs, int gold, int left, int next) =>
            "{\"gold\":" + gold
            + ",\"holdings\":[{\"item\":0,\"price\":50}],\"weapon\":0,\"armor\":-1,\"accessory\":-1,"
            + "\"currentTown\":\"Haarlen\",\"playerName\":\"旅人\",\"allegiance\":2,\"personalElement\":2,"
            + "\"treasuries\":[0,0,0],\"pendingLessons\":0,\"guideVersion\":5,"
            + $"\"stamina\":{stamina},\"herbs\":{herbs},\"itemRecovery\":{left},\"staminaNext\":{next},"
            + $"\"staminaClock\":{(long)(Time.realtimeSinceStartupAsDouble * 1000)}}}";

        var root = doc.rootVisualElement;
        string Text(string id) => root.Q<Label>(id).text;
        void Expect(bool ok, string what)
        {
            if (!ok)
                throw new Exception("Stamina: " + what);
        }

        // Points arrive every 200 seconds and stop at the cap.
        var idle = TownInventory.Restore(
            Save(60, 0, 0, 1318, 50).Replace("\"staminaClock\":", "\"staminaClock\":-1000000")
        );
        Expect(idle.Stamina == 100 && idle.StaminaWait == 0, "cap after a long wait");
        var soon = TownInventory.Restore(Save(60, 0, 0, 1318, 150));
        Expect(soon.Stamina == 60 && soon.StaminaWait is > 140 and <= 150, "time to the next point");

        foreach (var f in ReloadFromSnapshot(Save(75, 0, 2_099_999, 1318, 150)))
            yield return f;
        Expect(Text("staminaValue") == "スタミナ  75 / 100", Text("staminaValue"));
        Expect(Text("staminaWait").StartsWith("次の回復 2:"), Text("staminaWait"));
        foreach (var (w, h) in new[] { (720, 1280), (768, 1024), (1280, 720) })
        {
            Resize(w, h);
            for (int i = 0; i < 8; i++)
                yield return null;
            var row = root.Q("staminaRow").worldBound;
            Expect(
                root.worldBound.Contains(row.min)
                    && root.worldBound.Contains(row.max - Vector2.one)
                    && !row.Overlaps(root.Q("townMenu").worldBound)
                    && !row.Overlaps(root.Q("townExp").worldBound),
                $"town row overlaps at {w}x{h}"
            );
            Capture($"stamina-town-{w}x{h}");
            Press("staminaRow");
            for (int i = 0; i < 4; i++)
                yield return null;
            foreach (string id in new[] { "staminaPanelValue", "herbLimit", "buyHerb", "useHerb", "back" })
            {
                var box = root.Q(id).worldBound;
                Expect(
                    root.worldBound.Contains(box.min) && root.worldBound.Contains(box.max - Vector2.one),
                    $"{id} leaves the screen at {w}x{h}"
                );
            }
            Capture($"stamina-panel-{w}x{h}");
            Press("back");
            yield return null;
        }
        Resize(720, 1280);
        for (int i = 0; i < 4; i++)
            yield return null;

        // The second herb costs 100,000 G more, which this purse cannot pay.
        Press("staminaRow");
        yield return null;
        Expect(!root.Q<Button>("useHerb").enabledSelf, "used without a herb");
        Press("buyHerb");
        yield return null;
        var bag = screen.ReplayInventory;
        Expect(bag.Gold == 1_099_999 && bag.Herbs == 1 && bag.HerbPrice == 1_100_000, "purchase");
        Expect(!root.Q<Button>("buyHerb").enabledSelf && !bag.TryBuyHerb(), "bought without the gold");
        Press("useHerb");
        yield return null;
        Expect(bag.Stamina == 95 && bag.Herbs == 0 && bag.ItemRecoveryLeft == 1298, "recovery");
        Press("back");
        yield return null;

        // No room, or no allowance left: the herb stays.
        foreach (var f in ReloadFromSnapshot(Save(81, 1, 0, 1318, 150)))
            yield return f;
        Expect(!screen.ReplayInventory.TryUseHerb(), "herb wasted at the cap");
        foreach (var f in ReloadFromSnapshot(Save(10, 1, 0, 18, 150)))
            yield return f;
        Expect(!screen.ReplayInventory.TryUseHerb(), "daily allowance ignored");
        // Only a verified server record may offer a claim without an ad provider.
        foreach (var f in ReloadFromSnapshot(Save(0, 0, 0, 1318, 150)))
            yield return f;
        var trail = new JourneyState { limit = 30000, stamina_ads = 5, ad_stamina = 50 };
        screen.ReplayExplore(trail);
        Press("staminaRow");
        yield return null;
        Expect(root.Q<Button>("adRecovery") == null, "unconnected ad offered");
        Press("back");
        yield return null;
        trail.stamina_ready = true;
        Press("staminaRow");
        yield return null;
        Capture("stamina-claim");
        Press("adRecovery");
        yield return null;
        Expect(root.Q<Button>("ad_stamina").text.Contains("視聴済み"), "missing verified reward");
        Expect(screen.ReplayInventory.Stamina == 0, "opening the panel paid a reward");
        Press("journalBack");
        yield return null;
        Debug.Log("Stamina row, panel, herb price, recovery, verified ad and limits checks passed");
    }
}
