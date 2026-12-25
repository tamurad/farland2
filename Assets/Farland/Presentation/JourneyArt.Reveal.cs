using UnityEngine;
using UnityEngine.UIElements;
using static Farland.Presentation.PanelArt;
using static UnityEngine.Mathf;

namespace Farland.Presentation
{
    internal static partial class JourneyArt
    {
        // The original Farland encount.mp3 peaks at 0.44 s, after its rising whoosh.
        public const float StrikeTime = .44f;

        static Vector2 Direction(float a) => new(Cos(a), Sin(a));

        public static void Flash(
            MeshGenerationContext ctx,
            Vector2 at,
            float span,
            float time,
            Color tint,
            int stars
        )
        {
            float t = time - StrikeTime;
            if (span <= 0 || time < 0 || t >= .92f)
                return;
            var p = ctx.painter2D;
            bool rare = stars >= 5;
            var core = Color.Lerp(tint, Color.white, .68f);
            float charge = Clamp01(time / StrikeTime);
            float burst =
                SmoothStep(0, 1, (t + .045f) / .07f)
                * (1 - SmoothStep(0, 1, t / (rare ? .48f : .35f)));
            float glow = t < 0 ? charge : 1 - SmoothStep(0, 1, t / .59f);
            float scale = span * (rare ? 1 : .82f);
            Halo(ctx, at, Fade(tint, glow * .84f), scale * (.15f + .39f * burst));
            Halo(ctx, at, Fade(core, glow), scale * (.08f + .15f * burst));
            Halo(ctx, at, Fade(Color.white, glow), scale * (.03f + .08f * burst));
            if (burst > 0)
            {
                Halo(ctx, at, Fade(tint, burst), scale * .96f, .045f);
                Halo(ctx, at, Fade(Color.white, burst), scale * .86f, .009f);
                Halo(ctx, at, Fade(core, burst), scale * .012f, 30);
            }
            if (t < 0)
            {
                // Pull stray lights inward before the flash opens out.
                for (int i = 0; i < 16; i++)
                {
                    float phase = 1 - charge;
                    var dir = Direction(i * 2.4f + phase * .46f);
                    var tip = at + dir * (scale * phase * (.26f + .085f * (i % 5)));
                    var c = Fade(i % 2 == 0 ? tint : Gold, Sin(charge * PI));
                    Line(p, tip, tip + dir * scale * .056f, c, 1.5f);
                    Spark(p, tip, 7, c);
                }
                Spark(p, at, scale * charge * .084f, Color.white);
                return;
            }
            float expansion = 1 - Pow(1 - Clamp01(t / .92f), 3);
            float fade = 1 - SmoothStep(0, 1, t / (rare ? .92f : .69f));
            if (fade <= 0)
                return;
            // A fine engraved orbit opens into spark trails. Leave the landscape visible.
            float orbit = scale * (.064f + .46f * expansion);
            for (int ring = 0; ring < (rare ? 2 : 1); ring++)
            {
                float radius = orbit * (ring == 0 ? 1 : .89f);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * PI * .25f + (ring == 0 ? 1 : -1) * t * .55f;
                    var color =
                        stars == 7 ? Spectrum(i * .125f + t * .2f)
                        : ring == 0 ? Gold
                        : tint;
                    p.strokeColor = Fade(color, fade * .87f);
                    p.lineWidth = ring == 0 ? 2f : 1.35f;
                    p.BeginPath();
                    p.Arc(at, radius, a * Rad2Deg + 4, a * Rad2Deg + 41);
                    p.Stroke();
                    Spark(p, at + Direction(a) * radius, ring == 0 ? 11 : 6, Fade(core, fade));
                }
            }
            for (int i = 0; i < 16 + stars * 4; i++)
            {
                var dir = Direction(i * 2.4f);
                float distance = scale * (.08f + expansion * (.23f + .095f * (i % 6)));
                var point = at + dir * distance;
                var c =
                    stars == 7 ? Spectrum(i * .376f + t * .2f)
                    : i % 2 == 0 ? Gold
                    : tint;
                Line(
                    p,
                    point - dir * (distance * .52f * fade),
                    point,
                    Fade(c, fade * .57f),
                    1.3f + i % 3
                );
                Spark(p, point, fade * (i % 3 == 0 ? 14 : 6), Fade(Color.white, fade));
            }
            Spark(p, at, scale * .235f * burst, Fade(Color.white, burst));
        }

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
            float light = SmoothStep(0, 1, (time - StrikeTime + .035f) / .26f);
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
            float span = Min(w, starY * 1.69f);
            Flash(ctx, new Vector2(middle, starY * .54f), span, time, accent, count);
            if (time < StrikeTime)
                return;

            if (count >= 5)
            {
                // Filigree stays at the edges of the card, beyond the title and route text.
                float trim = light * .86f;
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side > 0 ? w - 20 : 20;
                    Vector2 At(float dx, float dy) => new(x - side * dx, 20 + dy);
                    var edge = Fade(Gold, trim);
                    Line(p, At(0, 0), At(0, h * .52f), edge, 1.6f);
                    Line(p, At(0, 0), At(middle - 20, 0), edge, 1.6f);
                    Line(p, At(8, 64), At(8, 8), edge);
                    Line(p, At(64, 8), At(8, 8), edge);
                    Line(p, At(0, 46), At(46, 0), edge, 1.5f);
                    Spark(p, At(23, 23), 13, Fade(accent, trim));
                    Spark(p, At(0, 0), 11, edge);
                    Spark(p, At(0, h * .52f), 8, edge);
                    float sweep = Repeat(time * .34f, .999f);
                    Halo(
                        ctx,
                        At((middle - 20) * sweep, 0),
                        Fade(accent, trim * Sin(PI * sweep)),
                        67,
                        .12f
                    );
                }
                Spark(p, new Vector2(middle, 20), 12, Fade(Gold, trim));
            }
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
            float line = SmoothStep(0, 1, (time - StrikeTime - .09f) / .44f);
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
                float delay = time - StrikeTime - .045f - i * .058f;
                float t = Clamp01(delay / .25f);
                if (t <= 0)
                    continue;
                float radius = spacing * .44f * (SmoothStep(0, 1, t) + .41f * Sin(t * PI));
                var at = new Vector2(startX + i * spacing, starY);
                Color color = count == 7 ? Spectrum(i * .125f + time * .04f) : Gold;
                float gleam = Clamp01(1 - Abs(time - StrikeTime - .91f - i * .071f) / .20f);
                Halo(ctx, at, Fade(color, (.40f + .53f * gleam) * t), radius * 2.2f);
                FacetedStar(p, at, radius, color);
                if (gleam > 0)
                    Spark(p, at + new Vector2(-.5f, -.57f) * radius, radius * gleam, Color.white);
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
