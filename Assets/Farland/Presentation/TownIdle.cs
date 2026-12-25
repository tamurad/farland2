using UnityEngine;
using static UnityEngine.Mathf;

namespace Farland.Presentation
{
    // A shallow, articulated cutout. The two horizontal hinges correspond to the belt and
    // collar. Breathing opens the ribcage; the collar carries the head, with a small lag.
    // UVs never move inside a cel. The legs, stool and contact line stay fixed.
    internal sealed class TownIdle
    {
        const float Collar = .755f;
        const int Columns = 7,
            Rows = 4;
        readonly Vector3[] rest = new Vector3[Rows * Columns];
        readonly Vector3[] posed = new Vector3[Rows * Columns];
        readonly Vector3 hips,
            neck;
        readonly float rate,
            phase;
        float untilBlink;
        int blinkIndex;
        public readonly Mesh mesh = new Mesh { name = "Resident" };

        public TownIdle(TownLayout.Resident npc, Material material)
        {
            rate = 2 * PI / Max(npc.breathSeconds, 1.5f);
            phase = npc.initialDelay * 1.7f;
            untilBlink = 1 + Repeat(phase, 3.82f);
            material.SetVector(
                "_Eyes",
                new Vector4(npc.eyeA.x, npc.eyeA.y, npc.eyeB.x, npc.eyeB.y)
            );
            hips = new Vector3(0, npc.waist, 0);
            neck = new Vector3(0, Collar, -.116f);
            var uv = new Vector2[posed.Length];
            int[] indices = new int[(Rows - 1) * (Columns - 1) * 6];
            float[] levels = { 0, hips.y, neck.y, 1 };
            int cursor = 0;
            for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Columns; c++)
            {
                int i = r * Columns + c;
                float u = c / (Columns - 1f);
                float x = u - .5f;
                float depth = r < 2 ? 0 : neck.z + x * x * .52f;
                uv[i] = new Vector2(u, levels[r]);
                rest[i] = new Vector3(x, levels[r], depth);
                if (c == 0 || r == 0)
                    continue;
                indices[cursor++] = i - Columns - 1;
                indices[cursor++] = i - Columns;
                indices[cursor++] = i;
                indices[cursor++] = i;
                indices[cursor++] = i - 1;
                indices[cursor++] = i - Columns - 1;
            }
            mesh.MarkDynamic();
            mesh.vertices = rest;
            mesh.uv = uv;
            mesh.triangles = indices;
            mesh.bounds = new Bounds(Vector3.up * .5f, new Vector3(1.4f, 1.4f, .65f));
        }

        public void Animate(float time, float dt, Material material, bool neutral)
        {
            float t = time * rate + phase;
            float breath = Sin(t) + .14f * Sin(t * 2 - .4f);
            float turn = Sin(.63f * t + 1) + .35f * Sin(1.33f * t);
            var chest = Quaternion.Euler(5.6f * breath, 3.8f * turn, 0);
            var glance = Quaternion.Euler(2.8f * Sin(t - .72f), 4.1f * Sin(.87f * t), 0);
            var raisedNeck = hips + chest * (neck - hips);
            for (int i = 0; i < rest.Length; i++)
            {
                if (i < Columns * 2)
                    posed[i] = rest[i];
                else if (i < Columns * 3)
                    posed[i] = hips + chest * (rest[i] - hips);
                else
                    posed[i] = raisedNeck + chest * (glance * (rest[i] - neck));
            }
            mesh.SetVertices(
                posed,
                0,
                posed.Length,
                UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds
            );

            untilBlink -= dt;
            if (untilBlink < -.16f)
                untilBlink = 2.75f + Repeat(++blinkIndex * 1.83f + phase, 2.96f);
            // The eye locations belong to the neutral drawing. Other poses have their own gaze.
            material.SetFloat("_Blink", neutral && untilBlink < 0 ? 1 : 0);
        }
    }
}
