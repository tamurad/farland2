using System;
using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Farland.Presentation
{
    internal static class JourneyUI
    {
        public static VisualElement Box(VisualElement parent, string style, string id = null)
        {
            var element = new VisualElement
            {
                name = id ?? style,
                pickingMode = PickingMode.Ignore,
            };
            element.AddToClassList(style);
            parent.Add(element);
            return element;
        }

        public static Label Note(
            VisualElement parent,
            string caption,
            string style = "journalNote",
            string id = null
        )
        {
            var label = new Label(caption) { name = id ?? style, pickingMode = PickingMode.Ignore };
            label.AddToClassList(style);
            parent.Add(label);
            return label;
        }

        public static Button ActionButton(
            VisualElement parent,
            string id,
            string caption,
            Action action,
            string style = "journalAction"
        )
        {
            var button = new Button(action)
            {
                name = id,
                text = caption,
                focusable = false,
            };
            button.AddToClassList(style);
            parent.Add(button);
            return button;
        }

        public static string Star(int n) => n == 7 ? "幻の遭遇" : "★" + n;

        public static string GuideName(string id) =>
            id switch
            {
                "rabbit" => "野兎",
                "snake" => "黄金蛇",
                "deer" => "白鹿",
                "horn" => "金の角の白鹿",
                "wyvern" => "飛竜",
                "knight" => "紅騎士",
                _ => "",
            };

        public static string SkyName(string id) =>
            id switch
            {
                "rainbow" => "虹",
                "gold" => "金",
                "blue" => "青",
                "white" => "白",
                _ => "なし",
            };

        public static string SkyCaption(string id) =>
            id switch
            {
                "blue" => "青空",
                "white" => "白い空",
                "gold" => "金色の空",
                "rainbow" => "虹色の空",
                _ => "空の気配",
            };

        public static string Feature(string id, int effect = 0) =>
            id switch
            {
                "waves" => "亡霊が二体続けて現れる",
                "orbit" => "毎ターン敵の属性が変化",
                "flood" => $"毎ターン最大HPの{(effect > 0 ? effect : 5)}%を失う",
                "deadline" => $"{(effect > 0 ? effect : 3)}ターン以内に撃破",
                "critical" => "会心率が上昇",
                "weak" => "泉を守る小さな精霊",
                "armor" => "防御の堅い黄金の衛兵",
                "class" => "同じ職業の英霊と一騎打ち",
                "mist" => "霧の中に敵が潜む",
                "drill" => "鍛錬とジョブPTの試練",
                "stone" => "神鍛の輝石が眠る遺跡",
                "tower" => "勝利後に進む道を選択",
                "boxes" => "四つの宝箱から一つを選ぶ",
                "dance" => "次のラッシュに妖精の祝福",
                "chest" => "勝利でレア装備を獲得",
                _ => "",
            };

        public static void Creature(
            VisualElement parent,
            int guise,
            string style = "creatureArt",
            bool silhouette = false,
            bool animate = false
        )
        {
            if (guise < 1 || guise > (int)Species.Blackhorn)
                return;
            var art = MonsterArt.Load((Species)guise);
            if (art?.Atlas == null)
                return;
            var box = Box(parent, style);
            var tint = silhouette ? new Color(.02f, .035f, .07f) : Color.white;
            if (animate)
                box.schedule.Execute(box.MarkDirtyRepaint).Every(85);
            box.generateVisualContent += ctx =>
            {
                Rect uv = art.Frame(animate ? art.Idle(Time.unscaledTime) : 0);
                float ratio = uv.width * art.Atlas.width / (uv.height * art.Atlas.height);
                var r = box.contentRect;
                float w = Mathf.Min(r.width, r.height * ratio);
                PanelArt.Quad(
                    ctx,
                    new Rect(r.center.x - w / 2, r.center.y - w / ratio / 2, w, w / ratio),
                    tint,
                    tint,
                    art.Atlas,
                    uv
                );
            };
        }
    }

    // Auto preferences are display/control settings only. No character state is
    // written to PlayerPrefs, and isolated editor tests never read live prefs.
    public static class JourneyOptions
    {
        public static bool Tower,
            Boxes,
            Pause = true;

        public static void Load()
        {
            if (Application.isBatchMode)
                return;
            Tower = PlayerPrefs.GetInt("FH2.Controls.Tower") == 1;
            Boxes = PlayerPrefs.GetInt("FH2.Controls.Boxes") == 1;
            Pause = PlayerPrefs.GetInt("FH2.Controls.Omens", 1) == 1;
        }

        public static void Save()
        {
            if (Application.isBatchMode)
                return;
            PlayerPrefs.SetInt("FH2.Controls.Tower", Tower ? 1 : 0);
            PlayerPrefs.SetInt("FH2.Controls.Boxes", Boxes ? 1 : 0);
            PlayerPrefs.SetInt("FH2.Controls.Omens", Pause ? 1 : 0);
        }
    }
}
