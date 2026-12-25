using UnityEngine;
using UnityEngine.UIElements;

namespace Farland.Presentation
{
    internal static class PanelArt
    {
        public static void Halo(
            MeshGenerationContext ctx,
            Vector2 centre,
            Color colour,
            float radius,
            float aspect = 1
        )
        {
            const ushort count = 24;
            var mesh = ctx.Allocate(count + 1, count * 3);
            void Point(Vector2 position, Color c) =>
                mesh.SetNextVertex(
                    new Vertex
                    {
                        position = new Vector3(position.x, position.y, Vertex.nearZ),
                        tint = c,
                    }
                );
            Point(centre, colour);
            Color edge = new Color(colour.r, colour.g, colour.b, 0);
            for (ushort i = 0; i < count; i++)
            {
                float a = 2 * Mathf.PI * i / count;
                Point(centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * aspect) * radius, edge);
                mesh.SetNextIndex(0);
                mesh.SetNextIndex((ushort)(i + 1));
                mesh.SetNextIndex((ushort)((i + 1) % count + 1));
            }
        }

        // UV rectangles use top-left pixel coordinates normalized to the source texture.
        public static void Quad(
            MeshGenerationContext ctx,
            Rect r,
            Color top,
            Color bottom,
            Texture tex = null,
            Rect uv = default
        )
        {
            var m = ctx.Allocate(4, 6, tex);
            void Corner(float x, float y, float u, float v, Color tint)
            {
                m.SetNextVertex(
                    new Vertex
                    {
                        position = new Vector3(x, y, Vertex.nearZ),
                        tint = tint,
                        uv = new Vector2(u, 1 - v),
                    }
                );
            }
            Corner(r.xMin, r.yMin, uv.xMin, uv.yMin, top);
            Corner(r.xMax, r.yMin, uv.xMax, uv.yMin, top);
            Corner(r.xMax, r.yMax, uv.xMax, uv.yMax, bottom);
            Corner(r.xMin, r.yMax, uv.xMin, uv.yMax, bottom);
            m.SetNextIndex(0);
            m.SetNextIndex(1);
            m.SetNextIndex(2);
            m.SetNextIndex(2);
            m.SetNextIndex(3);
            m.SetNextIndex(0);
        }
    }
}
