using UnityEngine;
using UnityEngine.UIElements;
using static Farland.Presentation.JourneyUI;
using static Farland.Presentation.PanelArt;
using static UnityEngine.Mathf;

namespace Farland.Presentation
{
    // The reward has already been saved. This layer has no input handlers,
    // scheduled callbacks or network access, even when a battle ends early.
    internal sealed class StarChest : VisualElement
    {
        internal const float Landing = .72f;
        internal const float OpenAt = 1.62f;
        const float Duration = OpenAt + 3.7f;
        readonly Label rank,
            title,
            stats,
            story;
        readonly Texture2D art = Resources.Load<Texture2D>("Art/Encounter/VictoryLoot");
        readonly bool rainbow;
        float time;
        public Relic Item { get; }
        public bool Finished => time >= Duration;

        public StarChest(Relic item, string detail)
        {
            Item = item;
            rainbow = item.rank != "R";
            name = "starChest";
            pickingMode = PickingMode.Ignore;
            rank = Note(this, rainbow ? "虹の宝箱" : "金の宝箱", "dropRank");
            title = Note(this, item.Caption, "dropName");
            stats = Note(this, detail, "dropStats");
            story = Note(this, item.flavor, "dropStory");
            style.opacity = 0;
            RegisterCallback<GeometryChangedEvent>(_ => Arrange());
            generateVisualContent += ctx => JourneyArt.Starfall(ctx, art, time, rainbow, Wide);
        }

        bool Wide => contentRect.width > contentRect.height * 1.65f;

        void Arrange()
        {
            float w = contentRect.width,
                h = contentRect.height;
            if (w <= 0 || h <= 0)
                return;
            float span = w * (Wide ? .56f : .94f);
            float center = w * (Wide ? .695f : .5f);
            float size = Clamp(
                Min(h * (Wide ? .16f : .085f), span / (Item.Caption.Length + 1)),
                28,
                54
            );
            void Place(Label label, float fraction, float fontSize, float lines = 1)
            {
                float height = fontSize * (lines * 1.45f + .2f);
                label.style.left = center - span * .5f;
                label.style.width = span;
                label.style.height = height;
                label.style.top = h * fraction - height * .5f;
                label.style.fontSize = fontSize;
            }
            Place(rank, Wide ? .17f : .082f, Clamp(size * .57f, 22, 29));
            Place(title, Wide ? .38f : .194f, size);
            Place(stats, Wide ? .61f : .812f, Clamp(span / 23, 20, 26));
            Place(story, Wide ? .815f : .918f, Clamp(span / 26, 19, 24), 2);
        }

        // Use the reveal clock so battle speed cannot shorten the drop.
        public bool Advance(float dt)
        {
            float before = time;
            time += dt;
            float age = time - OpenAt;
            bool opened = before < OpenAt && age >= 0;
            if (opened)
                rank.text = "レア装備獲得";
            style.opacity =
                SmoothStep(0, 1, time / .25f) * SmoothStep(0, 1, (Duration - time) / .46f);
            rank.style.opacity =
                age < 0
                    ? SmoothStep(0, 1, (time - Landing) / .27f) * Clamp01(-age / .18f)
                    : SmoothStep(0, 1, age / .3f);
            title.style.opacity = SmoothStep(0, 1, (age - .09f) / .32f);
            stats.style.opacity = story.style.opacity = SmoothStep(0, 1, (age - .27f) / .35f);
            MarkDirtyRepaint();
            return opened;
        }
    }

    internal static partial class JourneyArt
    {
        // A field of stars converges on the lock, then scatters on opening.
        // Every path is a function of time and index, independent of combat RNG.
        public static void Starfall(
            MeshGenerationContext ctx,
            Texture2D art,
            float time,
            bool rainbow,
            bool wide
        )
        {
            var r = ctx.visualElement.contentRect;
            if (r.width < 1 || r.height < 1)
                return;
            var p = ctx.painter2D;
            float w = r.width,
                h = r.height;
            float size = Min(w * (wide ? .39f : .53f), h * (wide ? .86f : .54f));
            float after = time - StarChest.OpenAt;
            var feet = new Vector2(w * (wide ? .232f : .5f), h * (wide ? .84f : .742f));
            var focus = feet - Vector2.up * (size * .33f);
            Color hue = rainbow ? Violet : Gold;
            Color Light(int i) =>
                rainbow ? Spectrum(i * .137f + time * .11f)
                : i % 3 == 0 ? Aqua
                : Gold;
            Quad(ctx, r, new Color(.024f, .045f, .145f, .86f), new Color(.026f, .027f, .1f, .72f));
            Halo(ctx, focus, Fade(new Color(.12f, .22f, .59f), .72f), size * 1.45f);
            Stars(p, r, time, 78, .9f);
            for (int i = 0; i < 13; i++)
            {
                bool main = i == 0;
                float age = main ? time / StarChest.Landing : Repeat(time * .48f + i * .394f, 1);
                if (age > 1)
                    continue;
                Vector2 destination = main
                    ? focus
                    : new Vector2(w * Repeat(i * .618f, 1), h * (.44f + .095f * (i % 6)));
                Vector2 tail = new Vector2(.86f, -1) * h;
                Vector2 tip = destination + tail * (1 - age);
                float a = main ? 1 : .72f * Sin(PI * age);
                tail *= main ? .49f : .22f;
                Line(p, tip, tip + tail, Fade(Aqua, a * .31f), main ? 8 : 2);
                Line(p, tip, tip + tail * .74f, Fade(Color.white, a * .87f), main ? 3 : 1);
                Halo(ctx, tip, Fade(Aqua, a), main ? 48 : 15);
                Spark(p, tip, main ? 27 : 8, Fade(Color.white, a));
            }
            float arrival = SmoothStep(0, 1, (time - StarChest.Landing + .045f) / .35f);
            float landing = Clamp01(1 - Abs(time - StarChest.Landing) / .28f);
            float pulse = Sin(PI * Clamp01(after / .42f));
            if (arrival > 0)
            {
                Halo(ctx, focus, Fade(hue, arrival * (.31f + pulse * .4f)), size * .78f);
                Halo(ctx, feet, Fade(hue, .68f * arrival), size * .86f, .17f);
                for (int j = 0; j < 2; j++)
                {
                    float radius = size * arrival * (.49f + .068f * j);
                    Vector2 OnRing(float angle) =>
                        feet + new Vector2(Cos(angle), .136f * Sin(angle)) * radius;
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i * PI / 8 + time * (j == 0 ? .33f : -.23f);
                        Line(
                            p,
                            OnRing(a),
                            OnRing(a + PI / 8),
                            Fade(Light(i), .68f * arrival),
                            j + 1
                        );
                        if (j == 1 && i % 2 == 0)
                            Spark(p, OnRing(a), 6 * arrival, Color.white);
                    }
                }
                if (after > 0)
                {
                    for (int i = 0; i < 23; i++)
                    {
                        float angle = PI * (.04f + i * .042f) + .045f * Sin(i + after * 2);
                        Vector2 dir = new(Cos(angle), -Sin(angle));
                        float radius = (.64f + .15f * Sin(i * 14 + after)) * size;
                        Line(
                            p,
                            focus,
                            focus + dir * radius,
                            Fade(Light(i), .16f * (1 + pulse)),
                            2 + i % 4
                        );
                    }
                }

                // Match the feet of the closed and open images in the loot atlas.
                float prepare = after < 0 ? SmoothStep(0, 1, (after + .38f) / .36f) : 0;
                float scale = size * (.77f + .23f * arrival + .06f * pulse - .025f * prepare);
                Vector2 baseAt =
                    feet
                    + new Vector2(
                        prepare * Sin(time * 63) * 2.5f,
                        -(1 - arrival) * size * .17f - pulse * size * .035f
                    );
                var box = new Rect(
                    baseAt.x - scale / 2,
                    baseAt.y - (after < 0 ? .873f : .848f) * scale,
                    scale,
                    scale
                );
                var uv = new Rect(after < 0 ? .004f : .504f, .004f, .492f, .492f);
                var tint = Fade(Color.white, arrival);
                if (art)
                    Quad(ctx, box, tint, tint, art, uv);
                else
                    Chest(ctx, rainbow, after >= 0);
                if (after < 0)
                {
                    Vector2 lockAt = baseAt - Vector2.up * (scale * .344f);
                    Halo(ctx, lockAt, Fade(Aqua, .87f * prepare), size * .20f);
                    Spark(p, lockAt, 3 + prepare * 23, Fade(Color.white, arrival));
                }
                else
                {
                    var source = baseAt - Vector2.up * (scale * .41f);
                    Halo(ctx, source, Fade(hue, .63f + .2f * pulse), size * .48f, .24f);
                    for (int i = 0; i < 35; i++)
                    {
                        float u = Repeat(i * .618f + after * (.38f + .04f * (i % 6)), 1);
                        float x = Sin(i * 71.4f) * (.36f + u * .26f);
                        float jump = u * (1 - .63f * u) * (1.1f + i % 4 * .09f);
                        var at = source + new Vector2(x * (.48f + u), -jump) * size;
                        Spark(p, at, (3 + i % 8) * Sin(u * PI), Fade(Light(i), 1 - u * u));
                    }
                }
            }
            if (landing > 0)
            {
                Halo(ctx, focus, Fade(Aqua, landing), size * .92f);
                Halo(ctx, focus, Fade(Color.white, landing), size * .29f);
                Halo(ctx, focus, Fade(Color.white, landing), size, .023f);
            }
            Flash(ctx, focus, size * 1.17f, after + StrikeTime, hue, rainbow ? 7 : 5);
        }
    }
}
