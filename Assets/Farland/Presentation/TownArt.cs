using UnityEngine;
using UnityEngine.UIElements;
using static Farland.Presentation.PanelArt;

namespace Farland.Presentation
{
    // The same eight-pointed star appears on the village banners, the coins and the menu rails.
    internal static class TownArt
    {
        static readonly Color Gold = new Color32(245, 211, 142, 255);
        static readonly Color Brass = new Color32(168, 125, 67, 255);
        static readonly Color Navy = new Color32(10, 19, 39, 250);

        public static void Shade(MeshGenerationContext ctx)
        {
            var r = ctx.visualElement.contentRect;
            var ink = new Color(.023f, .049f, .119f, .76f);
            var clear = new Color(ink.r, ink.g, ink.b, 0);
            Quad(ctx, new Rect(0, 0, r.width, 213), ink, clear);
            Quad(ctx, new Rect(0, r.height - 382, r.width, 210), clear, Navy);
            Quad(ctx, new Rect(0, r.height - 172, r.width, 172), Navy, Navy);
        }

        static void Star(Painter2D pen, float x, float y, float radius)
        {
            pen.fillColor = Gold;
            pen.BeginPath();
            for (int i = 0; i < 16; i++)
            {
                float r =
                    radius
                    * (
                        i % 2 == 1 ? .21f
                        : i % 4 == 0 ? 1
                        : .54f
                    );
                float a = i * Mathf.PI / 8;
                var v = new Vector2(x + r * Mathf.Cos(a), y + r * Mathf.Sin(a));
                if (i == 0)
                    pen.MoveTo(v);
                else
                    pen.LineTo(v);
            }
            pen.ClosePath();
            pen.Fill();
        }

        public static void Book(MeshGenerationContext ctx)
        {
            var pen = ctx.painter2D;
            pen.lineWidth = 1.8f;
            pen.strokeColor = Gold;
            for (int side = -1; side <= 1; side += 2)
            {
                float edge = 16 + side * 14,
                    spine = 16 + side * 5;
                pen.BeginPath();
                pen.MoveTo(new(16, 8));
                pen.BezierCurveTo(new(spine, 4), new(edge, 4), new(edge, 5));
                pen.LineTo(new(edge, 23));
                pen.BezierCurveTo(new(edge, 22), new(spine, 22), new(16, 26));
                pen.ClosePath();
                pen.Stroke();
            }
        }

        public static void Compass(MeshGenerationContext ctx)
        {
            var pen = ctx.painter2D;
            var center = ctx.visualElement.contentRect.center;
            pen.lineWidth = 1.5f;
            pen.strokeColor = Brass;
            pen.BeginPath();
            pen.Arc(center, 15, 0, 360);
            pen.Stroke();
            Star(pen, center.x, center.y, 20);
        }

        public static void Tankard(MeshGenerationContext ctx)
        {
            var foam = new Color32(255, 247, 209, 255);
            var amber = new Color32(218, 120, 36, 255);
            var pen = ctx.painter2D;
            pen.BeginPath();
            pen.MoveTo(new(30, 17));
            pen.BezierCurveTo(new(49, 12), new(49, 35), new(30, 34));
            pen.strokeColor = Gold;
            pen.lineWidth = 4;
            pen.Stroke();
            Quad(ctx, new Rect(7, 14, 24, 26), Gold, amber);
            for (int i = 0; i < 3; i++)
                Quad(ctx, new Rect(10 + 7 * i, 19, 3, 16), foam, Gold);
            Quad(ctx, new Rect(5, 37, 28, 5), foam, Brass);
            Quad(ctx, new Rect(5, 13, 28, 5), foam, Brass);
            pen.fillColor = foam;
            pen.BeginPath();
            pen.MoveTo(new(5, 14));
            pen.BezierCurveTo(new(4, 8), new(9, 5), new(13, 7));
            pen.BezierCurveTo(new(14, 1), new(24, 1), new(24, 7));
            pen.BezierCurveTo(new(31, 4), new(35, 12), new(33, 15));
            pen.ClosePath();
            pen.Fill();
        }

        public static void InnIcon(MeshGenerationContext ctx)
        {
            var pen = ctx.painter2D;
            // The brass bed and crescent echo the stars on the menu frame.
            pen.fillColor = Gold;
            pen.BeginPath();
            pen.MoveTo(new(28, 2));
            pen.BezierCurveTo(new(13, 5), new(22, 27), new(36, 15));
            pen.BezierCurveTo(new(28, 17), new(24, 9), new(28, 2));
            pen.ClosePath();
            pen.Fill();
            Star(pen, 36, 8, 6);
            Star(pen, 13, 14, 3);
            var silk = new Color32(255, 248, 218, 255);
            Quad(ctx, new Rect(5, 28, 38, 7), silk, Brass);
            Quad(ctx, new Rect(7, 24, 12, 5), silk, Gold);
            Quad(
                ctx,
                new Rect(19, 22, 22, 12),
                new Color32(118, 197, 216, 255),
                new Color32(41, 81, 140, 255)
            );
            Quad(ctx, new Rect(22, 22, 2, 12), silk, Gold);
            Quad(ctx, new Rect(3, 34, 42, 4), Gold, Brass);
            Quad(ctx, new Rect(3, 18, 4, 25), Gold, Brass);
            Quad(ctx, new Rect(41, 26, 4, 17), Gold, Brass);
        }

        public static void Rail(MeshGenerationContext ctx)
        {
            var r = ctx.visualElement.contentRect;
            float half = r.width * .5f,
                y = r.height * .5f;
            var pen = ctx.painter2D;
            pen.lineWidth = 1.6f;
            pen.strokeColor = Gold;
            pen.BeginPath();
            pen.MoveTo(new Vector2(4, y));
            pen.LineTo(new Vector2(half - 14, y));
            pen.MoveTo(new Vector2(half + 14, y));
            pen.LineTo(new Vector2(r.width - 4, y));
            pen.Stroke();
            Star(pen, half, y, 12);
            Star(pen, 5, y, 5);
            Star(pen, r.width - 5, y, 5);
        }

        // The pointer sits just above the moving model. Its button extends down to the boots.
        public static void Marker(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            float x = ctx.visualElement.layout.width / 2;
            p.strokeColor = Gold;
            p.lineWidth = 1.8f;
            p.fillColor = Navy;
            p.BeginPath();
            p.MoveTo(new Vector2(x - 16, 2));
            p.LineTo(new Vector2(x + 16, 2));
            p.LineTo(new Vector2(x + 22, 8));
            p.LineTo(new Vector2(x + 22, 24));
            p.LineTo(new Vector2(x + 16, 30));
            p.LineTo(new Vector2(x + 6, 30));
            p.LineTo(new Vector2(x, 37));
            p.LineTo(new Vector2(x - 6, 30));
            p.LineTo(new Vector2(x - 16, 30));
            p.LineTo(new Vector2(x - 22, 24));
            p.LineTo(new Vector2(x - 22, 8));
            p.ClosePath();
            p.Fill();
            p.Stroke();
            for (int j = -1; j <= 1; j++)
                Star(p, x + j * 10, 16, j == 0 ? 6 : 4);
        }

        public static void Trim(MeshGenerationContext ctx)
        {
            var el = ctx.visualElement;
            float w = el.layout.width,
                h = el.layout.height;
            if (w < 18 || h < 18)
                return;
            var sheen = new Color(.86f, .92f, 1, .09f);
            Quad(ctx, new Rect(1, 1, w - 2, h - 2), sheen, new Color(.03f, .08f, .18f, .24f));
            var p = ctx.painter2D;
            p.lineWidth = 1;
            p.strokeColor = Brass;
            p.BeginPath();
            p.MoveTo(new Vector2(5, 12));
            p.LineTo(new Vector2(12, 5));
            p.LineTo(new Vector2(w - 12, 5));
            p.LineTo(new Vector2(w - 5, 12));
            p.LineTo(new Vector2(w - 5, h - 12));
            p.LineTo(new Vector2(w - 12, h - 5));
            p.LineTo(new Vector2(12, h - 5));
            p.LineTo(new Vector2(5, h - 12));
            p.ClosePath();
            p.Stroke();
            Star(p, 6, 6, 4);
            Star(p, w - 6, 6, 4);
            Star(p, 6, h - 6, 4);
            Star(p, w - 6, h - 6, 4);
        }

        // Keep the full silhouette and align the waist crop with the top of the dialogue panel.
        public static void Portrait(MeshGenerationContext ctx, Texture2D texture, Rect crop)
        {
            var r = ctx.visualElement.contentRect;
            float size = Mathf.Min(r.height, r.width);
            if (size <= 0 || !texture)
                return;
            Quad(
                ctx,
                new Rect((r.width - size) * .5f, r.height - size, size, size),
                Color.white,
                Color.white,
                texture,
                crop
            );
        }
    }
}
