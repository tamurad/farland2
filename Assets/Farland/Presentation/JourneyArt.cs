using System.Collections.Generic;
using System.Linq;
using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static Farland.Presentation.PanelArt;
using static UnityEngine.Mathf;

namespace Farland.Presentation
{
    // All effects are drawn over the live field. No repeatable server rolls
    // or input handlers depend on animation time.
    internal static partial class JourneyArt
    {
        static Color Gold => new Color32(255, 209, 124, 255);
        static Color Aqua => new Color32(124, 233, 255, 255);
        static Color Rose => new Color32(250, 98, 139, 255);
        static Color Violet => new Color32(193, 151, 255, 255);

        static Color Fade(Color c, float alpha)
        {
            c.a = Clamp01(alpha);
            return c;
        }

        static Color Spectrum(float f) => Color.HSVToRGB(Repeat(f, 1), .49f, 1);

        static Color Hue(string name) =>
            name switch
            {
                "gold" => Gold,
                "rainbow" => Violet,
                "blue" => Aqua,
                "crimson" => Rose,
                _ => Color.white,
            };

        static void Dot(Painter2D p, Vector2 pos, float r, Color c)
        {
            p.fillColor = c;
            p.BeginPath();
            p.Arc(pos, r, 0, 360);
            p.ClosePath();
            p.Fill();
        }

        static void Line(Painter2D p, Vector2 a, Vector2 b, Color c, float width = 1)
        {
            p.strokeColor = c;
            p.lineWidth = width;
            p.BeginPath();
            p.MoveTo(a);
            p.LineTo(b);
            p.Stroke();
        }

        static void Spark(Painter2D p, Vector2 at, float size, Color c)
        {
            p.fillColor = c;
            p.BeginPath();
            for (int i = 0; i < 8; i++)
            {
                float a = i * PI * .25f;
                var pt = at + new Vector2(Cos(a) * .73f, Sin(a)) * size * (i % 2 == 0 ? 1 : .32f);
                if (i == 0)
                    p.MoveTo(pt);
                else
                    p.LineTo(pt);
            }
            p.ClosePath();
            p.Fill();
        }

        static void Stars(Painter2D p, Rect rect, float t, int count, float alpha)
        {
            for (int i = 0; i < count; i++)
            {
                float v = .5f + .5f * Sin(i * 52.4f + t * (1.6f + i % 4 * .38f));
                var point =
                    rect.position
                    + new Vector2(
                        Repeat(i * .618f + .43f, 1) * rect.width,
                        Repeat(i * .414f + .17f, 1) * rect.height
                    );
                Spark(
                    p,
                    point,
                    1.5f + v * (i % 5 == 0 ? 6 : 2),
                    Fade(i % 4 == 0 ? Gold : Aqua, (.3f + .68f * v) * alpha)
                );
            }
        }

        public static void Frame(MeshGenerationContext ctx, string id, int gift)
        {
            if (string.IsNullOrEmpty(id))
                return;
            int shade = 0;
            foreach (var ch in id)
                shade = (shade * 7 + ch) % 360;
            var p = ctx.painter2D;
            var r = ctx.visualElement.contentRect;
            if (r.width < 8)
                return;
            if (id == "peddler" && gift > 0)
            {
                var pos = new Vector2(r.width * .79f, r.height * .8f);
                Dot(p, pos, 15, new Color32(14, 21, 43, 235));
                if (gift == 1)
                {
                    Line(p, pos + new Vector2(-9, 10), pos + new Vector2(9, -11), Violet, 3);
                    for (int i = 0; i < 4; i++)
                    {
                        var tip = pos + new Vector2(-4 + 3 * i, 4 - 3 * i);
                        Line(p, tip, tip + new Vector2(-2, -7), Aqua, 2);
                        Line(p, tip, tip + new Vector2(7, 2), Violet, 2);
                    }
                }
                else if (gift == 2)
                {
                    Dot(p, pos, 8, Gold);
                    Line(p, pos + new Vector2(-10, 5), pos + new Vector2(10, 5), Gold, 3);
                    Dot(p, pos + new Vector2(0, 9), 2, Color.white);
                }
                else
                {
                    Dot(p, pos, 10, Gold);
                    Dot(p, pos + new Vector2(4, -3), 9, new Color32(14, 21, 43, 255));
                    Spark(p, pos + new Vector2(7, -5), 6, Aqua);
                }
                shade = gift * 88;
            }
            p.lineWidth = 3;
            p.strokeColor = Spectrum(shade / 360f);
            p.BeginPath();
            p.Arc(r.center, r.width / 2 - 3, 0, 360);
            p.Stroke();
            for (int j = 0; j < 4; j++)
                Spark(
                    p,
                    r.center + new Vector2(Cos(j * PI / 2), Sin(j * PI / 2)) * (r.width * .5f - 4),
                    7,
                    Gold
                );
        }

        // Percent coordinates keep the constellation and its tappable nodes aligned.
        static readonly Vector2[] StarsBySite =
        {
            new(14, 89),
            new(56, 87),
            new(84, 85),
            new(10, 69),
            new(35, 76),
            new(71, 93),
            new(78, 54),
            new(87, 68),
            new(64, 68),
            new(35, 37),
            new(47, 65),
            new(90, 36),
            new(22, 55),
            new(12, 38),
            new(17, 21),
            new(32, 9),
            new(49, 12),
            new(59, 47),
            new(81, 21),
            new(48, 30),
            new(92, 8),
            new(66, 7),
            new(35, 92),
        };

        public static Vector2 Location(int pos) =>
            pos >= 1 && pos <= StarsBySite.Length
                ? StarsBySite[pos - 1]
                : new(10 + Repeat(pos * 37, 80), 10 + Repeat(pos * 21, 80));

        public static void Map(MeshGenerationContext ctx, Site[] sites, SiteRoute[] links)
        {
            var r = ctx.visualElement.contentRect;
            var p = ctx.painter2D;
            Quad(ctx, r, new Color32(13, 19, 45, 255), new Color32(30, 57, 84, 255));
            Stars(p, r, .8f, 106, .7f);
            var points = sites.ToDictionary(
                s => s.id,
                s => Vector2.Scale(Location(s.pos) / 100, r.size)
            );
            foreach (var path in links)
                if (
                    points.TryGetValue(path.source, out var a)
                    && points.TryGetValue(path.target, out var b)
                )
                {
                    Line(p, a, b, Fade(Aqua, .19f), 8);
                    Line(p, a, b, Gold, 2);
                }
            foreach (var site in sites)
            {
                var at = points[site.id];
                if (site.visits > 0)
                    Dot(p, at, 31, Fade(Gold, .12f));
                Spark(p, at, 29, site.visits > 0 ? Gold : Fade(Aqua, .38f));
            }
        }

        public static void Chest(MeshGenerationContext ctx, bool rainbow, bool open = false)
        {
            var r = ctx.visualElement.contentRect;
            var p = ctx.painter2D;
            float w = Min(r.width * .46f, r.height * (open ? .62f : .78f));
            float x = r.center.x - w / 2,
                y = r.center.y - w * (open ? .1f : .43f);
            if (w < 4)
                return;
            Color c = rainbow ? Violet : Gold;
            Vector2 At(float a, float b) => new(x + a * w, y + b * w);
            void Block(float a, float b, float dw, float dh, Color top, Color bottom) =>
                Quad(ctx, new Rect(At(a, b), new Vector2(dw * w, dh * w)), top, bottom);
            Color wood = rainbow ? new Color32(52, 21, 91, 255) : new Color32(80, 33, 30, 255);
            Color bronze = rainbow ? new Color32(88, 71, 169, 255) : new Color32(122, 65, 31, 255);
            Color amber = rainbow ? Aqua : new Color32(199, 120, 48, 255);
            Color shade = new Color32(35, 14, 30, 255);
            float lid = open ? -.17f : 0;
            Block(.06f, .62f, .88f, .07f, new Color(0, 0, 0, .57f), Color.clear);
            Block(0, .24f, 1, .4f, c, bronze);
            Block(.04f, .28f, .92f, .30f, wood, shade);
            for (int i = 0; i < 3; i++)
                Block(.045f, .29f + i * .096f, .91f, .084f, Color.Lerp(wood, amber, .23f), wood);
            Block(.02f, lid, .96f, .23f, Color.white, c);
            Block(.06f, lid + .04f, .88f, .14f, wood, Color.Lerp(wood, amber, .48f));
            Block(.04f, lid + .18f, .92f, .05f, c, bronze);
            for (int i = 0; i < 2; i++)
            {
                float offset = .12f + .69f * i;
                Block(offset, lid, .075f, .23f, Color.white, amber);
                Block(offset, .24f, .075f, .36f, c, amber);
                Block(offset, .24f, .011f, .36f, Color.white, c);
                for (int j = 0; j < 3; j++)
                {
                    Vector2 nail = At(offset + .0375f, j == 0 ? lid + .11f : .07f + j * .235f);
                    Dot(p, nail, w * .022f, bronze);
                    Dot(p, nail - Vector2.one * w * .004f, w * .013f, Color.white);
                }
            }
            if (rainbow)
                for (int i = 0; i < 10; i++)
                {
                    Color jewel = Spectrum(.09f * i);
                    Block(i * .1f, .59f, .1f, .035f, Color.white, jewel);
                    Block(.02f + i * .096f, lid, .096f, .043f, jewel, Color.white);
                }
            float clasp = open ? .26f : .17f;
            Block(.41f, clasp, .18f, .19f, Color.white, c);
            Block(.43f, clasp + .02f, .14f, .15f, c, amber);
            Dot(p, At(.5f, clasp + .075f), w * .037f, shade);
            Line(p, At(.5f, clasp + .08f), At(.5f, clasp + .14f), shade, w * .034f);
            if (open)
            {
                Block(.05f, lid + .23f, .90f, .24f - lid - .23f, amber, Color.white);
                for (int i = 0; i < 17; i++)
                {
                    Vector2 a = At(.5f, .20f);
                    var b =
                        a + new Vector2((i / 16f - .5f) * 1.8f, -.35f - Abs(Sin(i * 4)) * .54f) * w;
                    Line(p, a, b, Fade(rainbow ? Spectrum(i / 17f) : Gold, .57f), 3);
                    Spark(p, b, 5 + i % 6, Color.white);
                }
            }
            else
            {
                Spark(p, At(.88f, -.01f), w * .105f, Color.white);
                Spark(p, At(.09f, .27f), w * .065f, Color.white);
                Spark(p, At(.99f, .60f), w * .055f, c);
            }
        }

        static readonly Dictionary<int, MonsterArt> illustrations = new();

        static void Draw(
            MeshGenerationContext ctx,
            int id,
            Vector2 center,
            float h,
            float time,
            Color tint,
            bool flip = false
        )
        {
            if (Opponent.Find((Species)id) == null)
                return;
            if (!illustrations.TryGetValue(id, out var art))
                illustrations[id] = art = MonsterArt.Load((Species)id);
            if (art?.Atlas == null)
                return;
            var uv = art.Frame(art.Idle(time));
            float w = h * uv.width * art.Atlas.width / (uv.height * art.Atlas.height);
            if (flip)
                uv = new Rect(uv.x, uv.yMax, uv.width, -uv.height);
            Quad(
                ctx,
                new Rect(center.x - w / 2, center.y - h / 2, w, h),
                tint,
                tint,
                art.Atlas,
                uv
            );
        }

        // The first meeting and the atlas share the same scene. Resolve the art
        // once on entry so animation frames do not load a texture or touch the save.
        public static void BindMemory(
            VisualElement scene,
            Site site,
            CharacterDefinition hero,
            CharacterDefinition rival,
            int face
        )
        {
            var portrait = site.id switch
            {
                "mirror" => new PlayerPortrait(hero, face),
                "first" => new PlayerPortrait(hero, 0),
                "veteran" => new PlayerPortrait(rival, 0),
                _ => default,
            };
            var landscape = EncounterScenery.Load(site.id);
            var picker = site.id == "picker" ? Resources.Load<Texture2D>("Art/Seren") : null;
            float origin = Time.realtimeSinceStartup;
            scene.generateVisualContent += ctx =>
                Memory(ctx, site, Time.realtimeSinceStartup - origin, portrait, landscape, picker);
            if (site.id != "still")
                scene.schedule.Execute(scene.MarkDirtyRepaint).Every(45);
        }

        static void Memory(
            MeshGenerationContext ctx,
            Site site,
            float t,
            PlayerPortrait portrait,
            EncounterScenery landscape,
            Texture2D picker
        )
        {
            var r = ctx.visualElement.contentRect;
            if (r.width < 1 || r.height < 1)
                return;
            var p = ctx.painter2D;
            var c = r.center;
            string id = site.id;
            Quad(
                ctx, r, Color.white, Color.white,
                landscape.Atlas, landscape.Crop(r.width / r.height, id == "moons" ? .14f : .43f)
            );
            Stars(p, r, id == "still" ? 0 : t, 32, .81f);
            if (id is "future" or "child" or "whale" or "sleep")
                return;
            if (portrait.Texture)
            {
                float size = Min(r.height * .9f, r.width * .44f);
                void Face(float x, bool shadow)
                {
                    Rect uv = portrait.Crop;
                    if (shadow)
                        uv = new Rect(uv.xMax, uv.y, -uv.width, uv.height);
                    Quad(
                        ctx,
                        new Rect(x - size * .5f, r.yMax - size, size, size),
                        shadow ? Violet : Color.white,
                        shadow ? new Color(.38f, .22f, .67f) : Color.white,
                        portrait.Texture,
                        uv
                    );
                }
                if (id == "mirror")
                {
                    Face(c.x - size * .56f, false);
                    Face(c.x + size * .56f, true);
                    Line(p, new(c.x, 0), new(c.x, r.height), Fade(Aqua, .54f), 2);
                    Spark(p, c, 15 + 6 * Sin(t * 3), Color.white);
                }
                else
                    Face(id == "veteran" ? r.width * .23f : c.x, false);
                return;
            }
            if (id == "peddler")
            {
                for (int i = 0; i < 7; i++)
                {
                    float phase = t * 2 + i * 1.7f;
                    var lamp = new Vector2((i + 1) * r.width / 8, r.height * .74f + 12 * Sin(phase));
                    Dot(p, lamp, 15, Fade(Gold, .12f));
                    Spark(p, lamp, 6 + 4 * Cos(phase), Gold);
                }
                return;
            }
            if (id is "sea" or "myth2" or "myth1")
            {
                // A tide of colour, a gathering of stars, and the threads of dawn.
                float phase = .5f + .5f * Cos(t * 1.25f);
                for (int i = 0; i < 88; i++)
                {
                    float a = i * .34f + t * .42f;
                    float size = i / 88f * (id == "myth2" ? phase : 1);
                    Vector2 pos =
                        id == "myth1"
                            ? new Vector2(
                                r.width * (i % 22) / 21f,
                                c.y + r.height * (Sin(a * 1.4f) * .28f + .09f * (i / 22 - 1.5f))
                            )
                            : c + new Vector2(Cos(a) * r.width, Sin(a) * r.height) * size * .52f;
                    var color = Spectrum(i * .013f + t * .04f);
                    Spark(p, pos, 4 + i % 5, color);
                    if (id == "myth1")
                        Line(p, pos, new Vector2(pos.x, r.height), Fade(color, .32f), 1.5f);
                }
                Spark(p, c, id == "myth2" ? 55 - 36 * phase : 21, Color.white);
                return;
            }
            int count = id switch
            {
                "king" => 10,
                "feast" => 6,
                "moons" => 5,
                "child" => 2,
                "root" => 23,
                _ => 1,
            };
            if (id == "root")
            {
                for (int i = 0; i < count; i++)
                {
                    float angle = i * PI * 2 / count + t * .045f;
                    var at = c + new Vector2(Cos(angle) * r.width, Sin(angle) * r.height) * .4f;
                    Line(p, c, at, Fade(Aqua, .4f));
                    Spark(p, at, 10 + i % 5, i % 2 == 0 ? Aqua : Gold);
                }
                return;
            }
            if (id == "feast")
            {
                Dot(p, c, 27, Fade(Gold, .32f));
                Spark(p, c, 30 + 8 * Cos(t * 9), Gold);
            }
            if (id == "picker")
            {
                if (picker)
                {
                    float w = r.height * picker.width / picker.height;
                    Quad(
                        ctx,
                        new Rect(r.width * .23f - w * .5f, 0, w, r.height),
                        new Color(.54f, .59f, .92f),
                        new Color(.13f, .17f, .48f),
                        picker,
                        new Rect(0, 0, 1, 1)
                    );
                    Vector2 lamp = new Vector2(r.width * .23f, r.height * .67f);
                    Dot(p, lamp, 42, Fade(Gold, .15f));
                    Dot(p, lamp, 28, Fade(Gold, .39f));
                    Spark(p, lamp, 26 + 4 * Sin(t * 4), Color.white);
                }
                for (int i = 0; i < 9; i++)
                {
                    float y = Repeat(t * .44f + i * .125f, 1);
                    var pt = new Vector2(
                        Repeat(i * .4f + .18f - y * .33f, 1) * r.width,
                        y * r.height
                    );
                    Spark(p, pt, 9, Color.white);
                    Line(p, pt, pt + new Vector2(33, -41), Gold, 2);
                }
                return;
            }
            for (int i = 0; i < count; i++)
            {
                var at = c;
                float size = r.height * .62f;
                int guise = site.guise;
                if (id == "king")
                {
                    size = r.height * .21f;
                    int row =
                        i < 4 ? 0
                        : i < 7 ? 1
                        : i < 9 ? 2
                        : 3;
                    at += new Vector2(
                        (i - new[] { 1.5f, 5, 7.5f, 9 }[row]) * size * 1.4f,
                        r.height * (.33f - row * .222f)
                    );
                }
                else if (id is "feast" or "moons")
                {
                    float a = i * 2 * PI / count;
                    size = r.height * .27f;
                    guise = id == "feast" ? i + 1 : new[] { site.guise, 18, 10, 21, 2 }[i];
                    at += new Vector2(
                        Cos(a) * r.width * .31f,
                        Sin(a) * r.height * .3f + Sin(t * 6 + i) * 6
                    );
                }
                else if (id == "giant")
                    size *= .92f + .32f * Clamp01(t * .6f);
                else if (id == "still")
                    t = 0;
                else
                    at.y += Sin(t * 2) * 6;
                if (id == "moons" && i == 0)
                    DeerSign(p, at, t, false);
                else
                    Draw(ctx, guise, at, size, t + i, Color.white, id == "inverted");
            }
        }

        // White deer are route signs. Keep them distinct from the field-only
        // star stag, even when an omen passes directly over the guardian.
        static void DeerSign(Painter2D p, Vector2 at, float t, bool golden)
        {
            Color horn = golden ? Gold : Color.white;
            Color ink = new Color32(32, 45, 74, 255);
            Dot(p, at, 33, Fade(golden ? Gold : Aqua, .16f + .04f * Cos(t * 6)));
            Dot(p, at, 28, Fade(ink, .8f));
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 Point(float x, float y) => at + new Vector2(side * x, y);
                p.strokeColor = horn;
                p.lineWidth = 3;
                p.BeginPath();
                p.MoveTo(Point(6, -2));
                p.BezierCurveTo(Point(9, -15), Point(22, -9), Point(22, -26));
                p.Stroke();
                Line(p, Point(12, -11), Point(11, -22), horn, 2.5f);
                Line(p, Point(19, -15), Point(28, -19), horn, 2);
                if (golden)
                    Spark(p, Point(22, -26), 7 + 2 * Cos(t * 9), Gold);
                p.fillColor = side < 0 ? Color.white : new Color32(201, 229, 250, 255);
                p.BeginPath();
                p.MoveTo(Point(0, -6));
                p.LineTo(Point(10, -2));
                p.LineTo(Point(24, -7));
                p.BezierCurveTo(Point(21, 1), Point(17, 4), Point(11, 4));
                p.LineTo(Point(5, 19));
                p.LineTo(Point(0, 23));
                p.ClosePath();
                p.Fill();
                Line(p, Point(8, 5), Point(5, 8), ink, 2.5f);
            }
            Dot(p, at + new Vector2(0, 18), 2.5f, ink);
            Spark(p, at + new Vector2(0, -16), 5 + Sin(t * 7), horn);
        }

        static void Guide(MeshGenerationContext ctx, string key, Vector2 at, float t)
        {
            int id = key switch
            {
                "knight" => 21,
                "wyvern" => 10,
                "snake" => 18,
                _ => 2,
            };
            Color c =
                key is "snake" or "horn" ? Gold
                : key == "knight" ? Rose
                : Color.white;
            var p = ctx.painter2D;
            for (int i = 0; i < 6; i++)
                Spark(
                    p,
                    at + new Vector2(34 + 15 * i, Sin(i + 5 * t) * 12),
                    5 - i * .45f,
                    Fade(c, 1 - i * .13f)
                );
            if (key is "deer" or "horn")
                DeerSign(p, at, t, key == "horn");
            else
                Draw(ctx, id, at, 64, t, c);
        }

        static void Moon(Painter2D p, Vector2 center, float radius, float t)
        {
            // Translucent rings taper out into the stars, away from the skip control.
            for (int i = 8; i > 0; i--)
                Dot(p, center, radius * (1 + .14f * i), Fade(Aqua, (.09f + .01f * Sin(t)) / i));
            Color rim = new Color32(255, 223, 154, 250);
            Dot(p, center, radius, rim);
            Dot(
                p,
                center + radius * new Vector2(-.045f, -.08f),
                radius * .91f,
                new Color32(255, 245, 210, 255)
            );
            for (int i = 0; i < 11; i++)
            {
                float a = i * 2.34f;
                var offset = new Vector2(Cos(a), Sin(a)) * radius * (.75f - .06f * i);
                Dot(p, center + offset, radius * (.06f + .04f * (i % 4)), Fade(rim, .42f));
            }
            Spark(p, center + radius * new Vector2(.68f, -.67f), radius * .32f, Color.white);
        }

        public static void BoostBand(MeshGenerationContext ctx, float time, bool super, bool active)
        {
            Rect r = ctx.visualElement.contentRect;
            if (r.width < 1 || r.height < 1)
                return;
            var rim =
                !active ? new Color32(112, 129, 153, 255)
                : super ? new Color32(255, 200, 89, 255)
                : new Color32(86, 245, 229, 255);
            Color top =
                !active ? new Color32(41, 53, 77, 255)
                : super ? new Color32(132, 53, 24, 255)
                : new Color32(13, 83, 110, 255);
            Color bottom = super ? new Color32(57, 20, 44, 255) : new Color32(5, 25, 49, 255);
            Quad(ctx, r, top, bottom);
            float pulse = active ? .5f + .5f * Cos(time * 3) : 0;
            float flare = active ? 1 - Clamp01(time / .85f) : 0;
            Color glow = Fade(rim, .12f + .13f * pulse + .24f * flare);
            Halo(ctx, r.center, glow, r.width * .48f, r.height * 1.4f / r.width);
            if (active && super)
            {
                ElectricArc(
                    ctx,
                    new(0, 3),
                    new(r.width, 3),
                    time,
                    Min(3.2f, r.height * .063f),
                    1,
                    .03f
                );
                ElectricArc(
                    ctx,
                    new(r.width, r.height - 3),
                    new(0, r.height - 3),
                    time,
                    Min(3.2f, r.height * .063f),
                    1,
                    .42f
                );
            }
            var pen = ctx.painter2D;
            float sideSpace = Min(
                ctx.visualElement[0].layout.xMin,
                r.width - ctx.visualElement[2].layout.xMax
            );
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector2 At(float x, float y) => new(sign < 0 ? x : r.width - x, r.center.y + y);
                float h = (r.height - 3) * .5f;
                Line(pen, At(0, -h), At(r.width * .5f, -h), rim, 2);
                Line(pen, At(0, h), At(r.width * .5f, h), Fade(rim, .78f), 1.5f);
                if (!(sideSpace > 35))
                    continue;
                float gem = sideSpace - 23;
                float size = Min(15, h - 4);
                Halo(ctx, At(gem, 0), Fade(rim, .38f + .22f * pulse), size * 2.2f);
                for (int k = -1; k <= 1; k += 2)
                {
                    Line(pen, At(0, k * 6), At(gem - 20, k * 6), Fade(rim, .58f));
                    Line(pen, At(gem - 20, k * 6), At(gem - 11, 0), rim, 1.5f);
                    Line(pen, At(gem - 11, 0), At(gem, k * size), rim, 1.5f);
                    Line(pen, At(gem, k * size), At(gem + 11, 0), rim, 1.5f);
                }
                if (active && super && gem > 24)
                    ElectricArc(ctx, At(0, 0), At(gem, 0), time, h * .48f, 1.24f, sign * .25f);
                Spark(pen, At(gem, 0), size * (.65f + .24f * pulse), Color.white);
                if (active && gem > 26)
                {
                    float x = Repeat(time * .65f, 1) * (gem - 22);
                    Spark(pen, At(x, 0), 5, rim);
                    if (super)
                        Spark(pen, At(gem - 22 - x, -h), 7, Color.white);
                }
            }
        }

        public static void Sky(
            MeshGenerationContext ctx,
            EncounterCard c,
            float time,
            float finish,
            bool won,
            string tint,
            bool boosting,
            bool super,
            float boostTime
        )
        {
            var r = ctx.visualElement.contentRect;
            float w = r.width,
                h = r.height;
            if (w <= 1 || h <= 1)
                return;
            var p = ctx.painter2D;
            bool arrival = time < 1 && !string.IsNullOrEmpty(c.entrance);
            bool night = c.Night;
            bool lake = c.Water;
            bool huge = c.tier == 3 && finish >= 0 && won;
            if (huge && finish < .3f)
            {
                Quad(ctx, r, Color.black, Color.black);
                return;
            }
            Color sky =
                c.shift > 1
                    ? c.shift >= 10
                        ? Spectrum(time * .23f)
                        : Gold
                    : arrival
                        ? Hue(c.entrance)
                        : night
                            ? new Color(.12f, .11f, .38f)
                            : lake
                                ? new Color(.04f, .46f, .77f)
                                : c.HasOmen
                                    ? Hue(c.sky)
                                    : c.gilded
                                        ? Gold
                                        : c.turns > 0
                                            ? Hue(c.rush)
                                            : boosting
                                                ? super
                                                    ? Gold
                                                    : Aqua
                                                : Violet;
            if (c.turns > 0 && !string.IsNullOrEmpty(tint))
                sky = Spectrum((tint[^1] % 10) * .1f);
            if (c.Special || c.turns > 0 || c.tries > 0 || boosting || arrival || c.gilded)
            {
                float a =
                    c.Special ? c.HasOmen || arrival ? .31f : .12f
                    : arrival || night ? .75f
                    : c.HasOmen || c.turns > 0 ? .53f
                    : .28f;
                Quad(ctx, new Rect(0, 0, w, h * .68f), Fade(sky, a), Fade(sky, 0));
                if (c.sky == "rainbow" || c.shift >= 10 || c.entrance == "rainbow" && arrival)
                    for (int i = 0; i < 11; i++)
                        Quad(
                            ctx,
                            new Rect(i * w / 11, 0, w / 11 + 1, h * .5f),
                            Fade(Spectrum(i / 11f + time * .22f), .54f),
                            Color.clear
                        );
                if (night)
                {
                    Stars(p, new Rect(0, 0, w, h * .58f), time, 68, .96f);
                    if (!c.Special)
                        Moon(p, new Vector2(w * .163f, h * .283f), Min(w, h) * .081f, time);
                }
                if (lake)
                {
                    Quad(
                        ctx,
                        new Rect(0, h * .6f, w, h * .4f),
                        Fade(Aqua, 0),
                        Fade(new Color(.05f, .39f, .79f), c.Special ? .26f : .72f)
                    );
                    for (int i = 0; i < 7; i++)
                    {
                        float x = Repeat(i * .232f + time * .043f, 1) * w;
                        float y = h * (.79f + i * .018f) + 5 * Cos(i + time * 2);
                        Line(p, new Vector2(x, y), new Vector2(x + 88, y), Fade(Aqua, .65f), 2);
                    }
                }
                if (boosting)
                {
                    if (super)
                        StormFrame(ctx, r, boostTime);
                    // Embers stay at the edges, clear of the fighters and reward text.
                    Color edge = super ? Gold : Aqua;
                    float flash = 1 - Clamp01(boostTime / 1.15f);
                    int count = super ? 28 : 14;
                    for (int i = 0; i < count; i++)
                    {
                        float u = Repeat(i * .618f + boostTime * (.13f + .03f * (i % 4)), 1);
                        float x = 8 + 33 * (.5f + .5f * Sin(3 * u + i * 4)) + flash * 38;
                        Vector2 pos = new(i % 2 == 0 ? x : w - x, h * (1 - u));
                        float size = (4 + i % 5 + 4 * flash) * Sin(PI * u);
                        Spark(p, pos, size, Fade(i % 3 == 0 ? Color.white : edge, .85f));
                    }
                }
                if (boosting || c.turns > 0 || c.tries > 0)
                {
                    float lum = boosting ? 1.25f + .24f * Cos(boostTime * 3) : 1;
                    for (int k = 1; k <= 4; k++)
                    {
                        Color edge = Fade(sky, lum * .2f / k);
                        Line(p, new(0, 0), new(0, h), edge, k * 12);
                        Line(p, new(w, 0), new(w, h), edge, k * 12);
                    }
                }
            }
            if (c.tries > 0)
            {
                int total = c.chance_hit ? Max(c.chance_length, c.tries) : c.tries;
                for (int k = 0; k < total; k++)
                {
                    Vector2 v = new(
                        w * .5f + (k - (total - 1) * .5f) * Min(35, w * .8f / total),
                        h * .87f + Sin(k + time * 2) * 3
                    );
                    if (c.chance == "sky")
                        Spark(p, v, 10, Gold);
                    else
                    {
                        p.BeginPath();
                        p.Arc(v, 8, 0, 360);
                        p.strokeColor = Aqua;
                        p.lineWidth = 2;
                        p.Stroke();
                    }
                }
            }
            if (c.chance_hit && time < 2)
                for (int i = 0; i < 3; i++)
                {
                    float t = Clamp01((time - i * .17f) * .93f);
                    Vector2 pos = new(w * (.96f - i * .16f - t * .49f), h * .69f * t);
                    Line(p, pos, pos + new Vector2(145, -102), Fade(Gold, 1 - t), 3);
                    Spark(p, pos, 16, Color.white);
                }
            if (c.HasOmen && finish < 0 && time > .12f && time < 2.52f)
                Guide(
                    ctx,
                    c.guide,
                    new Vector2(
                        Lerp(w + 65, -65, (time - .12f) / 2.4f),
                        h * .37f + 9 * Sin(time * 5)
                    ),
                    time
                );
            if (c.site == "still")
            {
                for (int i = 0; i < 81; i++)
                {
                    var drop = new Vector2(
                        w * Repeat(.13f + i * .4736f, 1),
                        h * Repeat(.64f + i * .1672f, 1)
                    );
                    Line(p, drop, drop + new Vector2(-3, 8 + i % 6), Fade(Aqua, .51f), 1.5f);
                    Dot(p, drop, 1.6f, Color.white);
                }
            }
            else if (c.Phantom && c.site != "pale" || c.site == "hill" || c.gilded || c.shift > 1)
                Stars(p, r, time, 28, .72f);
            if (c.site is "desert" or "forge" || c.ruin && finish > 0)
                for (int i = 0; i < 27; i++)
                {
                    var point = new Vector2(
                        Repeat(i * .377f - time * .79f, 1) * w,
                        h * Repeat(i * .252f, 1)
                    );
                    Line(p, point, point + new Vector2(64, -13), Fade(Gold, .54f), 3);
                }
            if (!won || finish < 0)
                return;
            if (c.target != null && c.target.Length > 0 && finish > (c.reversal ? 1.34f : .59f))
            {
                for (int i = 0; i < 7; i++)
                {
                    Vector2 At(int k) =>
                        new Vector2(w * (.14f + .12f * k), h * (.32f + .074f * Cos(k * 2.27f)));
                    Spark(p, At(i), 8 + Sin(time * 4 + i) * 3, Gold);
                    if (i > 0)
                        Line(p, At(i - 1), At(i), Fade(Gold, .72f), 1.5f);
                }
            }
        }
    }
}
