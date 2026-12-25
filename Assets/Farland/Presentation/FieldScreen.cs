using System;
using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Farland.Presentation
{
    internal sealed partial class TownScreen
    {
        void Destinations()
        {
            Show(false, playerPortrait.Texture, playerPortrait.Crop);
            AddToClassList("destinations");
            var head = Box(options, "fieldHeading");
            Text(head, "出撃先を選択", "panelTitle");
            Text(head, $"Lv. {bag.Stats.Level}　{bag.Stats.JobName}", "fieldPlayer");

            foreach (var destination in map.Fields)
                FieldRoute(destination);
            Choice(options, "back", "広場に戻る", () => Home());
            guide.Destination(options, map);
        }

        // The EXP and Gold ranges exclude the rare encounters. Job PT applies to all rolls.
        void FieldRoute(FieldLayout destination)
        {
            int minGold = int.MaxValue,
                maxGold = 0,
                minExp = int.MaxValue,
                maxExp = 0;
            foreach (var kind in destination.monsters)
            {
                var foe = Opponent.Find(kind);
                minGold = Mathf.Min(minGold, foe.Gold);
                maxGold = Mathf.Max(maxGold, foe.Gold);
                minExp = Mathf.Min(minExp, foe.Experience);
                maxExp = Mathf.Max(maxExp, foe.Experience);
            }
            string Range(int min, int max) => min == max ? $"{min:N0}" : $"{min:N0}〜{max:N0}";
            string level =
                destination.recommendedMaxLevel == 0
                    ? $"{destination.recommendedMinLevel}〜"
                    : Range(destination.recommendedMinLevel, destination.recommendedMaxLevel);
            string guide = destination.equippedLevel > 0 ? "初期装備" : "目安";
            bool available = bag.Unlocked(destination);
            string levels = $"{guide} Lv. {level}";
            if (available || destination.equippedLevel == 0)
                levels += $"　通常{destination.monsters.Length}種・特殊2種";
            var button = Route(
                destination.routeId,
                destination.title,
                $"{Range(minExp, maxExp)} EXP　{Range(minGold, maxGold)} G　ジョブPT +{destination.jobPoints}",
                destination.scenery,
                destination.previewHorizon,
                () =>
                {
                    if (available)
                        depart(destination, null);
                    else
                        OpenTavern(map.quests.Find(destination.requiredQuest));
                },
                levels
            );
            if (destination.equippedLevel > 0)
                Text(button, destination.EquipmentHint, "routeGear");
            if (!available)
            {
                button.AddToClassList("locked");
                bool accepted = bag.HuntStatus(destination.requiredQuest) == HuntState.Accepted;
                Text(
                    button,
                    accepted
                        ? $"受注中　{Opponent.Find(map.quests.Find(destination.requiredQuest).target).Name}を討伐"
                        : "未解放　酒場で受注",
                    "routeLock"
                );
            }
        }

        Button Route(
            string id,
            string title,
            string note,
            Texture2D scene,
            float horizon,
            Action select,
            string level = null
        )
        {
            var button = Choice(options, id, "", select);
            button.AddToClassList("route");
            button.generateVisualContent += ctx =>
            {
                var r = ctx.visualElement.contentRect;
                if (r.width < 1 || r.height < 1)
                    return;
                float height = Mathf.Min(1, r.height * scene.width / (r.width * scene.height));
                float y = Mathf.Clamp(horizon - .48f * height, 0, 1 - height);
                var color = button.ClassListContains("locked")
                    ? new Color(.58f, .58f, .66f)
                    : Color.white;
                PanelArt.Quad(ctx, r, color, color, scene, new Rect(0, y, 1, height));
                var dark = new Color(.015f, .046f, .115f, .95f);
                var area = new Rect(r.x, r.y + .29f * r.height, r.width, .71f * r.height);
                PanelArt.Quad(ctx, area, new Color(dark.r, dark.g, dark.b, 0), dark);
                TownArt.Trim(ctx);
            };
            if (level != null)
                Text(button, level, "routeLevel");
            var row = Box(button, "routeLegend");
            Text(row, title, "routeName");
            Text(row, note.Replace("　", "  "), "routeDetail");
            return button;
        }
    }
}
