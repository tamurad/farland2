using UnityEngine;
using UnityEngine.UIElements;
using static Farland.Presentation.PanelArt;
using static UnityEngine.Mathf;

namespace Farland.Presentation
{
    internal static partial class JourneyArt
    {
        public static void Reveal(
            MeshGenerationContext ctx,
            EncounterScenery art,
            int count,
            float time,
            Color accent,
            float starY,
            float ruleY
        )
        {
            Rect r = ctx.visualElement.contentRect;
            float w = r.width,
                h = r.height,
                middle = w * .5f;
            if (w < 1 || h < 1)
                return;
            var ink = new Color32(6, 11, 27, 255);
            Quad(ctx, r, Color.black, ink);
            if (time < 0)
                return;

            // Frame the landmark above the title. Keep the painting at its original aspect.
            float light = SmoothStep(0, 1, time / .42f);
            float height = Min(h, Max(w, h * .76f));
            var view = art.Crop(w / height);
            var white = Fade(Color.white, light);
            Quad(ctx, new Rect(0, 0, w, height), white, white, art.Atlas, view);
            Quad(ctx, new Rect(0, 0, w, h * .13f), Fade(ink, .43f), Fade(ink, 0));
            float shadeY = starY * .51f;
            Quad(ctx, new Rect(0, shadeY, w, starY - shadeY), Fade(ink, 0), Fade(ink, .81f));
            Quad(ctx, new Rect(0, starY, w, height - starY), Fade(ink, .81f), ink);
            if (height < h)
                Quad(ctx, new Rect(0, height, w, h - height), ink, ink);

            var p = ctx.painter2D;
            // Drifting motes in the illuminated area, with a brighter burst on rare arrivals.
            for (int i = 0; i < 18 + count * 4; i++)
            {
                float phase = Repeat(i * .618f + time * (.065f + .012f * (i % 4)), 1);
                float x = w * Repeat(i * .382f + .019f * Sin(i + time * 1.8f), 1);
                float y = (1 - phase) * ruleY * 1.19f;
                float pulse = Sin(phase * PI) * (.65f + .34f * Sin(time * 3 + i * 13.7f));
                Color c =
                    count == 7 ? Spectrum(i * .14f + time * .07f)
                    : i % 2 == 0 ? accent
                    : Gold;
                Spark(p, new Vector2(x, y), 1.5f + pulse * (3 + i % 7), Fade(c, pulse * light));
            }

            float spacing = Min(w * .104f, Clamp(h * .061f, 46, 70));
            float startX = middle - (count - 1) * spacing * .5f;
            float line = SmoothStep(0, 1, (time - .18f) / .44f);
            float reach = Min(w * .415f, 425);
            for (int side = -1; side <= 1; side += 2)
            {
                float start = middle + side * spacing * (count * .5f + .19f);
                float end = middle + side * reach;
                var edge = Fade(accent, .77f * line);
                Line(
                    p,
                    new Vector2(start, starY),
                    new Vector2(Lerp(start, end, line), starY),
                    edge,
                    1.5f
                );
                Spark(p, new Vector2(start, starY), 7, edge);
                Line(
                    p,
                    new Vector2(middle + side * 14, ruleY),
                    new Vector2(middle + side * reach * line, ruleY),
                    edge,
                    1.5f
                );
                Line(
                    p,
                    new Vector2(middle + side * 26, ruleY + 4),
                    new Vector2(middle + side * reach * .51f * line, ruleY + 4),
                    Fade(accent, .5f * line)
                );
                Spark(p, new Vector2(middle + side * reach * line, ruleY), 9, edge);
            }
            Spark(p, new Vector2(middle, ruleY), 14, Fade(accent, line));
            for (int i = 0; i < count; i++)
            {
                float delay = time - .12f - i * .064f;
                float t = Clamp01(delay / .25f);
                if (t <= 0)
                    continue;
                float radius = spacing * .44f * (SmoothStep(0, 1, t) + .41f * Sin(t * PI));
                var at = new Vector2(startX + i * spacing, starY);
                Color color = count == 7 ? Spectrum(i * .125f + time * .04f) : Gold;
                FacetedStar(p, at, radius, color);
                float shine = Clamp01(1 - Abs(delay - .32f) / .25f);
                if (shine > 0)
                    Spark(p, at + new Vector2(.45f, -.42f) * radius, radius * shine, Color.white);
            }
        }

        static void FacetedStar(Painter2D p, Vector2 at, float radius, Color tint)
        {
            Vector2 Arm(int i)
            {
                float a = (i * .2f - .5f) * PI;
                return at + new Vector2(Cos(a), Sin(a)) * (i % 2 == 0 ? radius : radius * .45f);
            }
            Dot(p, at, radius * 1.15f, Fade(tint, .13f));
            p.BeginPath();
            p.MoveTo(Arm(0));
            for (int i = 1; i < 10; i++)
                p.LineTo(Arm(i));
            p.ClosePath();
            p.fillColor = tint;
            p.Fill();
            p.strokeColor = Color.Lerp(tint, Color.white, .66f);
            p.lineWidth = 1.5f;
            p.Stroke();
            for (int i = 0; i < 10; i += 2)
            {
                p.BeginPath();
                p.MoveTo(at);
                p.LineTo(Arm(i));
                p.LineTo(Arm(i + 1));
                p.ClosePath();
                p.fillColor =
                    i == 0 || i == 8 ? Fade(Color.white, .64f) : new Color(.29f, .11f, .07f, .37f);
                p.Fill();
            }
        }
    }
}
