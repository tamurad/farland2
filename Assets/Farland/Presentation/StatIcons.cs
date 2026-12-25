using UnityEngine;
using UnityEngine.UIElements;

namespace Farland.Presentation
{
    // Draw into the HUD at its resolved size, without relying on emoji fonts.
    public static class StatIcons
    {
        static void Face(MeshGenerationContext ctx, uint rgb, params int[] points)
        {
            var pen = ctx.painter2D;
            float scale = ctx.visualElement.contentRect.width / 32f;
            pen.fillColor = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            pen.BeginPath();
            pen.MoveTo(new Vector2(points[0], points[1]) * scale);
            for (int i = 2; i < points.Length; i += 2)
                pen.LineTo(new Vector2(points[i], points[i + 1]) * scale);
            pen.ClosePath();
            pen.Fill();
        }

        public static void Sword(MeshGenerationContext ctx)
        {
            Face(ctx, 0xead191, 2, 27, 10, 19, 13, 22, 5, 30);
            Face(ctx, 0x953e27, 4, 27, 10, 21, 11, 22, 5, 28);
            Face(ctx, 0x9bbbd7, 8, 18, 23, 3, 31, 1, 29, 9, 14, 24);
            Face(ctx, 0xfffdf0, 8, 18, 23, 3, 31, 1, 11, 21);
            Face(ctx, 0x5a799a, 11, 21, 31, 1, 16, 19, 14, 24);
            Face(ctx, 0xf0aa47, 3, 16, 4, 12, 8, 14, 18, 24, 20, 28, 16, 29, 14, 25, 7, 18);
            Face(ctx, 0xffefb2, 4, 12, 8, 14, 18, 24, 20, 28, 16, 25, 7, 16, 3, 16);
            Face(ctx, 0xffd77a, 0, 28, 4, 24, 8, 28, 4, 32);
            Face(ctx, 0xfffaec, 7, 20, 11, 16, 15, 20, 11, 24);
            Face(ctx, 0xc6482c, 9, 20, 11, 18, 13, 20, 11, 22);
        }

        public static void Shield(MeshGenerationContext ctx)
        {
            Face(ctx, 0xe6ac55, 2, 6, 16, 1, 30, 6, 29, 17, 25, 24, 16, 31, 7, 24, 3, 17);
            Face(
                ctx,
                0xffefb0,
                2,
                6,
                16,
                1,
                30,
                6,
                28,
                9,
                16,
                5,
                6,
                9,
                7,
                19,
                16,
                31,
                7,
                24,
                3,
                17
            );
            Face(ctx, 0x204c8a, 5, 8, 16, 4, 27, 8, 26, 16, 23, 22, 16, 27, 9, 22, 6, 16);
            Face(ctx, 0x67b5ef, 5, 8, 16, 4, 16, 27, 9, 22, 6, 16);
            Face(ctx, 0xffdf8e, 16, 5, 19, 12, 25, 14, 19, 16, 16, 25, 13, 16, 7, 14, 13, 12);
            Face(ctx, 0xfffcdf, 16, 5, 16, 14, 7, 14, 13, 12);
        }
    }
}
