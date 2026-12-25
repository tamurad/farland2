using UnityEngine;
using UnityEngine.UIElements;

namespace Farland.Presentation
{
    internal static class PanelArt
    {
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
