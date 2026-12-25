using System.Collections.Generic;
using UnityEngine;

namespace Farland.Presentation
{
    // One static mesh for the deck, parapet and carved posts. Coordinates are in metres.
    internal static class Bridge
    {
        public static Mesh Build()
        {
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var colours = new List<Color>();
            var tris = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colour, Vector2 tiles)
            {
                int i = points.Count;
                points.Add(a);
                points.Add(b);
                points.Add(c);
                points.Add(d);
                uv.Add(Vector2.zero);
                uv.Add(new Vector2(tiles.x, 0));
                uv.Add(tiles);
                uv.Add(new Vector2(0, tiles.y));
                for (int j = 0; j < 4; ++j)
                    colours.Add(colour);
                tris.Add(i);
                tris.Add(i + 1);
                tris.Add(i + 2);
                tris.Add(i);
                tris.Add(i + 2);
                tris.Add(i + 3);
            }

            const float back = 3.6f;
            // A vertex alpha of 1 marks only the floor for inlays and foot shadows.
            Quad(
                new(-14, 0, -6),
                new(14, 0, -6),
                new(14, 0, back + .28f),
                new(-14, 0, back + .28f),
                Color.white,
                new(7, 2.5f)
            );

            void Stone(float x, float bottom, float top, float w, float d, float bevel, Color tint)
            {
                float h = top - bottom;
                Vector3 V(float a, float b, bool upper) =>
                    new(
                        x + a * (w * .5f + (upper ? bevel : 0)),
                        upper ? top : bottom,
                        back + b * (d * .5f + (upper ? bevel : 0))
                    );
                Vector3 a = V(-1, -1, false),
                    b = V(1, -1, false),
                    c = V(1, 1, false),
                    e = V(-1, 1, false);
                Vector3 A = V(-1, -1, true),
                    B = V(1, -1, true),
                    C = V(1, 1, true),
                    E = V(-1, 1, true);
                tint.a = 0;
                Quad(a, b, B, A, tint * .64f, new(w / 2.5f, h / 2.5f));
                Quad(e, a, A, E, tint * .76f, new(d / 2.5f, h / 2.5f));
                Quad(b, c, C, B, tint * .84f, new(d / 2.5f, h / 2.5f));
                Quad(c, e, E, C, tint, new(w / 2.5f, h / 2.5f));
                Quad(A, B, C, E, tint * 1.45f, new(w / 2.5f, d / 2.5f));
            }

            Color warm = new(1.28f, 1.02f, .93f);
            Color brass = new(2.9f, 1.94f, .88f);
            Stone(0, 0, .13f, 24, .44f, -.044f, Color.white);
            Stone(0, .13f, .16f, 24, .35f, 0, warm);
            Stone(0, .44f, .49f, 24, .18f, .035f, brass);
            Stone(0, .49f, .56f, 24, .30f, 0, warm);
            for (int i = -6; i <= 6; ++i)
            {
                float x = i * 2.36f;
                // Leave the main view through the valley open between piers.
                if (i != 0)
                {
                    Stone(x, 0, .21f, .58f, .56f, -.06f, warm);
                    Stone(x, .21f, .69f, .41f, .42f, 0, Color.white);
                    Stone(x, .69f, .74f, .43f, .45f, .022f, brass);
                    Stone(x, .74f, .83f, .55f, .56f, 0, warm);
                    Stone(x, .83f, .92f, .43f, .45f, -.12f, warm);
                }
                for (int j = 0; j < 5; j++)
                {
                    if (j == 0 && i != 0)
                        continue;
                    float p = x + j * .472f;
                    Stone(p, .16f, .26f, .19f, .19f, -.04f, warm);
                    Stone(p, .26f, .39f, .11f, .11f, .008f, Color.white);
                    Stone(p, .39f, .45f, .13f, .13f, .04f, warm);
                }
            }
            var mesh = new Mesh { name = "Haarlen bridge" };
            mesh.SetVertices(points);
            mesh.SetColors(colours);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tris, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
