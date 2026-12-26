using UnityEngine;
using UnityEngine.UIElements;
using static Farland.Presentation.PanelArt;
using static UnityEngine.Mathf;

namespace Farland.Presentation
{
    internal static partial class JourneyArt
    {
        // A single strip per arc. The white thread, hot edges and translucent
        // falloff share a spine, including on the narrowest portrait layout.
        static void ElectricArc(
            MeshGenerationContext ctx,
            Vector2 from,
            Vector2 to,
            float time,
            float amplitude,
            float thickness,
            float phase
        )
        {
            Vector2 run = to - from;
            float length = run.magnitude;
            if (length < 8)
                return;
            Vector2 normal = new Vector2(-run.y, run.x) / length;
            int steps = Clamp(CeilToInt(length / (amplitude < 5 ? 8 : 10)), 6, 184);
            const int bands = 6;
            var mesh = ctx.Allocate((steps + 1) * bands, steps * (bands - 1) * 6);
            float head = Repeat(time * .73f + phase, 1);
            float wave = time * 6 + phase * 23;
            Vector2 spark = from;
            int sparkIndex = RoundToInt(head * steps);
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float behind = Repeat(head - t, 1);
                float surge = 1 - SmoothStep(0, 1, Min(behind * 2.1f, (1 - behind) * 14));
                float edge = Clamp01(Min(t, 1 - t) * 12);
                float offset =
                    (
                        .53f * Sin(i * 2.49f + wave)
                        + .35f * Sin(i * 7.9f - wave * 1.4f)
                        + .28f * Cos(i * 12.16f + phase)
                    ) * (.54f + .55f * surge);
                Vector2 at = from + run * t + normal * (edge * offset * amplitude);
                if (i == sparkIndex)
                    spark = at;
                float span = thickness * (.58f + .67f * surge + .2f * Sin(i * 1.8f + wave));
                Color rim = new Color(1, .67f, .09f, .52f + .47f * surge);
                Color core = new Color(1, .98f, .76f + .24f * surge, .73f + .27f * surge);
                Color outer = new Color(1, .28f, .025f, 0);
                Write(-11, outer);
                Write(-2.3f, rim);
                Write(-.75f, core);
                Write(.75f, core);
                Write(2.3f, rim);
                Write(11, outer);
                void Write(float u, Color tint)
                {
                    Vector2 v = at + normal * (span * u);
                    mesh.SetNextVertex(
                        new Vertex { position = new Vector3(v.x, v.y, Vertex.nearZ), tint = tint }
                    );
                }
                if (i == 0)
                    continue;
                for (int k = (i - 1) * bands; k < i * bands - 1; k++)
                {
                    mesh.SetNextIndex((ushort)k);
                    mesh.SetNextIndex((ushort)(k + bands));
                    mesh.SetNextIndex((ushort)(k + bands + 1));
                    mesh.SetNextIndex((ushort)(k + bands + 1));
                    mesh.SetNextIndex((ushort)(k + 1));
                    mesh.SetNextIndex((ushort)k);
                }
            }
            Halo(ctx, spark, new Color(1, .68f, .15f, .64f), 24 * thickness);
            Spark(ctx.painter2D, spark, 9 * thickness, Color.white);
        }

        static void StormFrame(MeshGenerationContext ctx, Rect r, float time)
        {
            var p = ctx.painter2D;
            float w = r.width,
                h = r.height;
            if (h < 80 || w < 160)
                return;
            var ink = new Color(.16f, .026f, .09f, .56f);
            Color bronze = new Color(1, .54f, .08f, .86f);
            var ivory = new Color(1, .96f, .74f);
            float beat = .5f + .5f * Cos(4 * time);
            for (int side = 0; side < 2; side++)
            {
                Vector2 At(float x, float y) => new(side == 0 ? x : w - x, y);
                // Tapered double rails, a corner setting and a travelling fork.
                Line(p, At(0, 0), At(0, h), ink, 18);
                Line(p, At(3, 0), At(3, h), bronze, 2.4f);
                Line(p, At(7, 0), At(7, h), Fade(Gold, .46f));
                float start = side == 0 ? 0 : h;
                float end = h - start;
                ElectricArc(ctx, At(13, start), At(13, end), time, 10.5f, 1.52f, side * .31f);
                float u = Repeat(time * .73f + side * .31f, 1);
                float y = Lerp(start, end, u);
                float tail = Lerp(start, end, Max(0, u - .16f));
                if (Abs(tail - y) > 12)
                    ElectricArc(ctx, At(13, tail), At(29, y), time, 8, .72f, u);
                for (int corner = 0; corner < 2; corner++)
                {
                    Vector2 V(float x, float dy) => At(x, corner == 0 ? dy : h - dy);
                    Halo(ctx, V(5, 4), new Color(1, .53f, .06f, .63f), 112, .54f);
                    Line(p, V(30, 1), V(5, 26), ink, 7);
                    Line(p, V(30, 1), V(5, 26), ivory, 2.2f);
                    Line(p, V(58, 1), V(22, 17), bronze, 2);
                    Line(p, V(22, 17), V(6, 53), bronze, 2);
                    Line(p, V(76, 2), V(6, 2), Gold, 2.4f);
                    Spark(p, V(16, 13), 12 + 5 * beat, ivory);
                    Spark(p, V(46, 6), 5 + 2 * beat, Gold);
                }
            }
            ElectricArc(ctx, new(w, h - 3), new(0, h - 3), time, 3, .92f, .19f);
        }
    }
}
