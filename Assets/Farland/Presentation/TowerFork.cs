using System;
using UnityEngine;
using UnityEngine.UIElements;
using static Farland.Presentation.JourneyUI;
using static Farland.Presentation.PanelArt;
using static UnityEngine.Mathf;

namespace Farland.Presentation
{
    // The server discloses just a hint until the player commits to a path.
    internal sealed class TowerFork : VisualElement
    {
        readonly Texture2D hall = Resources.Load<Texture2D>("Art/Encounter/TowerFork");
        readonly Label left,
            right;
        readonly string hint;
        readonly int next;
        string stairs,
            choice,
            hover;
        float time,
            reveal;
        bool skip;

        public bool Finished => choice != null && (reveal >= 2.45f || skip);

        public TowerFork(int floor, string hint, Action<string> choose)
        {
            this.hint = hint;
            next = floor + 1;
            name = "towerFork";
            RegisterCallback<GeometryChangedEvent>(e =>
            {
                if (
                    e.newRect.width > 0
                    && !Mathf.Approximately(e.newRect.height, e.newRect.width * .5f)
                )
                    style.height = e.newRect.width * .5f;
            });
            generateVisualContent += Paint;
            foreach (string side in new[] { "left", "right" })
            {
                // Transparent tap regions follow the arches, including the arrows on the floor.
                var path = ActionButton(this, "door" + side, "", () => choose(side), "forkPath");
                path.tooltip = side == "left" ? "左の道へ" : "右の道へ";
                path.RegisterCallback<PointerEnterEvent>(_ => hover = side);
                path.RegisterCallback<PointerLeaveEvent>(_ => hover = null);
            }
            left = Note(this, "", "forkLabel", "leftExit");
            right = Note(this, "", "forkLabel", "rightExit");
            RegisterCallback<ClickEvent>(_ =>
            {
                if (reveal > .4f)
                    skip = true;
            });
            if (!string.IsNullOrEmpty(hint))
                ShowExits(hint);
        }

        void ShowExits(string correct)
        {
            stairs = correct;
            string ascent = next + "階への階段";
            left.text = stairs == "left" ? ascent : "行き止まり";
            right.text = stairs == "right" ? ascent : "行き止まり";
            left.EnableInClassList("ascent", stairs == "left");
            right.EnableInClassList("ascent", stairs == "right");
        }

        public void Resolve(string side, bool climbed)
        {
            choice = side;
            ShowExits(
                climbed ? side
                : side == "left" ? "right"
                : "left"
            );
            foreach (var b in this.Query<Button>().ToList())
                b.style.display = DisplayStyle.None;
            reveal = 0;
            Tick(0);
        }

        public void Tick(float seconds)
        {
            time += seconds;
            if (choice != null)
                reveal += seconds;
            float opacity = string.IsNullOrEmpty(stairs) ? 0 : Blend;
            left.style.opacity = right.style.opacity = opacity;
            MarkDirtyRepaint();
        }

        float Blend => !string.IsNullOrEmpty(hint) ? 1 : SmoothStep(0, 1, reveal / .34f);

        void Paint(MeshGenerationContext ctx)
        {
            var rect = contentRect;
            if (!hall || rect.width < 1 || rect.height < 1)
                return;
            float w = rect.width,
                h = rect.height;
            if (Blend < 1)
                Quad(
                    ctx,
                    rect,
                    Color.white,
                    Color.white,
                    hall,
                    new Rect(.004f, .005f, .992f, .49f)
                );
            if (Blend > 0)
            {
                var tint = new Color(1, 1, 1, Blend);
                var uv =
                    stairs == "left"
                        ? new Rect(.004f, .505f, .992f, .49f)
                        : new Rect(.996f, .505f, -.992f, .49f);
                Quad(ctx, rect, tint, tint, hall, uv);
            }
            var p = ctx.painter2D;
            for (int k = -1; k <= 1; k += 2)
            {
                string path = k < 0 ? "left" : "right";
                float x = w * (.5f + k * .225f);
                bool chosen = choice == path,
                    up = stairs == path;
                if (up)
                {
                    for (int j = 0; j < 22; j++)
                    {
                        float phase = Repeat(time * (.28f + .035f * (j % 4)) + j * .357f, 1);
                        var pos = new Vector2(
                            x + Cos(j * 12.23f + phase) * w * .1f,
                            h * (.79f - .6f * phase)
                        );
                        var gold = new Color(1, .87f, .43f, Sin(phase * PI) * Blend);
                        Halo(ctx, pos, gold, 6 + j % 5);
                    }
                }
                if (choice != null && !chosen)
                    continue;
                float beat = .5f + .5f * Sin(4.8f * time);
                bool bright = up || (stairs == null && hover == path);
                Color light =
                    chosen && !up ? new Color32(255, 129, 98, 255)
                    : up ? new Color32(255, 216, 105, 255)
                    : stairs != null ? new Color32(160, 155, 164, 255)
                    : bright ? new Color32(203, 245, 255, 255)
                    : new Color32(146, 229, 255, 255);
                float lift = beat * .025f + (chosen ? .085f * Blend : 0);
                Vector2 point = new(x - k * w * .014f, h * (.45f - lift));
                Vector2 root = new(w * .5f, h * .88f);
                Vector2 corner = new(w * .5f, h * .78f);
                Vector2 axis = (point - corner).normalized;
                Vector2 side = new Vector2(-axis.y, axis.x);
                float r = h * (bright ? .113f : .098f);
                Halo(
                    ctx,
                    point,
                    new Color(light.r, light.g, light.b, .68f + beat * .26f),
                    2.35f * r
                );
                // Both branches share a stem; only the chosen arrow remains on the reveal.
                void Arrow(Color color, float stroke)
                {
                    p.BeginPath();
                    p.MoveTo(root);
                    p.LineTo(corner);
                    p.BezierCurveTo(
                        corner + Vector2.down * r,
                        point - axis * 2 * r,
                        point - axis * .5f * r
                    );
                    p.strokeColor = color;
                    p.lineWidth = stroke;
                    p.Stroke();
                    p.BeginPath();
                    p.MoveTo(point + axis * .47f * r);
                    p.LineTo(point + (-axis * 1.23f + side * .86f) * r);
                    p.LineTo(point - axis * .79f * r);
                    p.LineTo(point + (-axis * 1.23f - side * .86f) * r);
                    p.ClosePath();
                    p.fillColor = color;
                    p.Fill();
                }
                Arrow(new Color(.04f, .05f, .15f, .86f), r * .58f);
                Arrow(light, r * .36f);
                p.BeginPath();
                p.MoveTo(point + axis * .47f * r);
                p.LineTo(point + (-axis * 1.23f + side * .86f) * r);
                p.LineTo(point - axis * .79f * r);
                p.ClosePath();
                p.fillColor = Color.white;
                p.Fill();
            }
        }
    }
}
