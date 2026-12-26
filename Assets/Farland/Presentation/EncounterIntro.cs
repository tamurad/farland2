using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using static Farland.Presentation.JourneyUI;
using static UnityEngine.Mathf;

namespace Farland.Presentation
{
    // Reveal only the current location. The destination stays secret until the result.
    internal sealed class EncounterIntro : VisualElement
    {
        readonly Label warning,
            rank,
            title,
            feature,
            prize,
            routes;
        EncounterCard card;
        EncounterScenery scenery;
        float clock,
            lead,
            duration,
            starY,
            ruleY;
        Color accent;

        public bool Showing => card != null;
        public bool Foreboding => Showing && clock <= lead && lead > 0;
        public bool Fading => clock >= lead + duration - .38f;
        public bool Finished => clock >= lead + duration;

        public EncounterIntro()
        {
            name = "encounterIntro";
            pickingMode = PickingMode.Position;
            this.StretchToParentSize();
            warning = Note(this, "空気が変わった…", "encounterWarning");
            rank = Note(this, "", "encounterRank");
            title = Note(this, "", "encounterTitle");
            feature = Note(this, "", "encounterFeature");
            prize = Note(this, "", "encounterBounty");
            routes = Note(this, "", "encounterRoutes");
            generateVisualContent += Draw;
            RegisterCallback<GeometryChangedEvent>(_ => Arrange());
            Close();
        }

        public void Begin(EncounterCard encounter, EncounterScenery art)
        {
            card = encounter;
            scenery = art;
            clock = 0;
            lead = card.site is "abyss" or "desert" ? 1.45f : 0;
            duration = card.stars switch
            {
                7 => 4.85f,
                6 => 4.55f,
                5 => 4.25f,
                _ => 2.95f,
            };
            accent = card.stars switch
            {
                7 => new Color32(194, 225, 255, 255),
                6 => new Color32(255, 180, 146, 255),
                5 => new Color32(255, 216, 133, 255),
                4 => new Color32(220, 188, 255, 255),
                3 => new Color32(145, 218, 255, 255),
                _ => new Color32(150, 240, 203, 255),
            };
            rank.text = card.stars switch
            {
                7 => "幻の遭遇",
                6 => "超希少な遭遇",
                5 => "希少な遭遇",
                _ => "特殊遭遇",
            };
            rank.style.color = accent;
            title.text = card.title + (card.floor > 0 ? $"　{card.floor}階" : "");
            feature.text = Description(card);
            prize.text = Reward(card);
            routes.text = Paths(card);
            style.display = DisplayStyle.Flex;
            Arrange();
            Paint();
        }

        static string Description(EncounterCard c)
        {
            if (c.Phantom)
                return c.story;
            if (c.chance_hit && !string.IsNullOrEmpty(c.arrival_sign))
                return c.arrival_sign;
            return c.site switch
            {
                "forest" => "木漏れ日の奥で、森の主が目を覚ます。",
                "cache" => "財宝の番人が、宝箱の中で息を潜めている。",
                "lake" => "水面に降りた星が、月への道を描く。",
                "fairy" => "妖精たちが花の輪を描いて踊る。",
                "goddess" => "女神が指し示す四つの宝箱。",
                "sky" => "星が降る旅路の果てに、宝箱が輝く。",
                "izayoi" => "月の光が、滝の奥の虹を照らす。",
                "dragon" => "黄金の山が、竜の息に合わせて揺れている。",
                "arena" => "雲を貫く闘技場に、開戦の鐘が響く。",
                "abyss" => "裂けた大地から、深紅の炎が立ち昇る。",
                "desert" => "月明かりの下、砂の都が姿を現した。",
                "tower" when c.floor == 5 => "最上階の試練",
                "tower" => "上の階へ続く道は、二つのうち一つ。",
                "falls" => "轟く滝を越え、飛竜の試練に挑む。",
                _ => Feature(c.foe.mechanic, c.foe.intensity),
            };
        }

        static string Reward(EncounterCard c)
        {
            if (c.Phantom)
                return $"限定称号「{c.honor}」";
            string prize = c.site switch
            {
                "tower" => c.floor == 5 ? "修行者の塔を踏破" : "次の階への分かれ道",
                "fairy" => "妖精の祝福で次のラッシュが延長",
                "spring" => "湖チャンスラッシュ",
                "moon" => "夜空チャンスラッシュ",
                "goddess" => "宝箱を一つ選べる",
                "sky" => "金の宝箱　レア装備",
                "izayoi" => "虹の宝箱　SR以上の装備",
                "forge" => "神鍛の輝石",
                "falls" when c.maxed => "鍛錬に代えてジュエル",
                "falls" => "鍛錬で能力の上限が上昇",
                "dragon" => "大量のGold ＋ 黄金ラッシュ",
                "arena" or "abyss" => "大量のジュエル ＋ 深紅ラッシュ",
                "desert" => "莫大なGold",
                _ when c.bonus > 0 => "大量のGold",
                _ when c.site_jewels > 0 => c.site_jewels >= 8 ? "大量のジュエル" : "ジュエル",
                _ => "",
            };
            if (c.shift > 1)
            {
                string change = c.shift >= 10 ? "虹" : "金";
                prize =
                    $"{change}の変化　ジュエル ×{c.shift}"
                    + (c.site == "arena" ? " ＋ 深紅ラッシュ" : "");
            }
            return c.foe.mechanic is "boxes" or "dance" || prize == "" ? prize : "勝利で　" + prize;
        }

        static string Paths(EncounterCard c)
        {
            if (c.routes == null || c.routes.Length == 0)
                return "";
            // These are the effective rates on this reservation. Neither the
            // jackpot flag nor the rolled destination limits the list.
            bool rush = c.routes.Any(x => x.kind is "chance" or "miss");
            string header = rush ? "ラッシュ中の抽選" : "連鎖確率";
            var lines = c.routes.Select(
                (x, index) =>
                {
                    string when = x.kind switch
                    {
                        "chance" => "毎戦　",
                        "miss" => "最終戦で外れた場合　",
                        _ => "",
                    };
                    string rate = x.percent < .01f ? $"{x.percent:0.#####}" : $"{x.percent:0.##}";
                    string separator = rush || index % 2 == 0 ? "\n" : "　　 ";
                    return $"{separator}{when}{x.name}  {rate}%";
                }
            );
            return $"<color=#ffd995>{header}</color>" + string.Concat(lines);
        }

        void Arrange()
        {
            float w = contentRect.width,
                h = contentRect.height;
            if (!Showing || !(w > 0 && h > 0))
                return;
            // Keep the type together on unusually tall phones and leave space for the skip control.
            float unit = Clamp(h, 720, 1230);
            int lines = routes.text.Length == 0 ? 0 : 1 + routes.text.Count(c => c == '\n');
            float routeHeight = lines * 36 + 6;
            float bottom = lines > 0 ? unit * .25f + routeHeight + 76 : unit * .31f + 64;
            float y = Min(h * .59f, h - bottom);
            starY = y - unit * .094f;
            ruleY = y + unit * .068f;
            float size = Clamp(Min(unit * .083f, (w - 80) / title.text.Length - 4), 24, 92);
            title.style.fontSize = size;
            void Center(Label label, float center, float height)
            {
                label.style.top = center - height * .5f;
                label.style.height = height;
            }
            Center(warning, h * .5f, 74);
            Center(rank, starY - unit * .071f, 46);
            Center(title, y, size * 1.48f);
            Center(feature, ruleY + unit * .061f, unit * .10f);
            Center(prize, ruleY + unit * .145f, unit * .063f);
            Center(routes, ruleY + unit * .182f + routeHeight * .5f, routeHeight);
        }

        public void Close()
        {
            card = null;
            scenery = default;
            style.display = DisplayStyle.None;
        }

        // Advance with real time so high battle speed does not skip the reveal.
        public bool Advance(float elapsed)
        {
            bool cue = clock <= lead && clock + elapsed > lead;
            clock += elapsed;
            Paint();
            return cue;
        }

        void Paint()
        {
            float t = clock - lead;
            style.opacity = SmoothStep(0, 1, (duration - t) / .38f);
            warning.style.opacity =
                lead > 0 ? SmoothStep(0, 1, clock / .35f) * Clamp01(-t / .33f) : 0;
            float afterFlash = t - JourneyArt.StrikeTime;
            rank.style.opacity = SmoothStep(0, 1, (afterFlash - .04f) / .25f);
            title.style.opacity = SmoothStep(0, 1, (afterFlash - .13f) / .32f);
            feature.style.opacity =
                prize.style.opacity =
                routes.style.opacity =
                    SmoothStep(0, 1, (afterFlash - .24f) / .30f);
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            if (Showing)
                JourneyArt.Reveal(ctx, scenery, card.stars, clock - lead, accent, starY, ruleY);
        }
    }
}
