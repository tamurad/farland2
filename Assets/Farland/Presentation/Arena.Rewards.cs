using UnityEngine;
using UnityEngine.UIElements;
using static UnityEngine.Mathf;

public sealed partial class Arena
{
    public int RewardGold;
    public float RewardTime = -1,
        RewardMinY;
    public Vector2 RivalHead =>
        stage.Project(
            stage.RivalFeet
                + Vector3.up
                    * (
                        stage.Monster == null
                            ? 1.60f
                            : Max(1.41f, Max(stage.Monster.Height, stage.Monster.Size(3).y))
                    ),
            contentRect.size
        );

    static void DrawCoinIcon(MeshGenerationContext ctx) =>
        Coin(ctx.painter2D, ctx.visualElement.contentRect.center, 16, .38f, 1);

    // Draw the embossed star, sunlit rim and the edge that appears as the coin spins.
    static void Coin(Painter2D p, Vector2 at, float radius, float spin, float alpha)
    {
        float edge = Sin(spin);
        float face = Abs(Cos(spin));
        Vector2 right = new Vector2(.977f, -.214f) * radius;
        Vector2 up = new Vector2(.214f, .977f) * radius;
        var shift = right * (.15f * edge);
        void Medallion(Vector2 centre, float size, int tint, bool star = false)
        {
            p.fillColor = Hex(tint, alpha);
            p.BeginPath();
            for (int k = 0; k < 16; k++)
            {
                float angle = k * PI / 8;
                float r =
                    size
                    * (
                        !star ? 1
                        : k % 2 == 1 ? .3f
                        : k % 4 == 0 ? 1
                        : .59f
                    );
                Vector2 point =
                    centre + (right * (Cos(angle) * Max(.08f, face)) + up * Sin(angle)) * r;
                if (k == 0)
                    p.MoveTo(point);
                else
                    p.LineTo(point);
            }
            p.ClosePath();
            p.Fill();
        }
        Medallion(at - shift, 1.08f, 0x813705);
        Medallion(at, 1.03f, 0xff9c24);
        Medallion(at + shift, 1, 0xffec84);
        if (face < .15f)
            return;
        Medallion(at + shift, .83f, 0xb4620b);
        Medallion(at + shift + up * .07f, .7f, 0xffb318);
        Medallion(at + shift, .63f, 0xfff3ab, true);
        Glint(
            p,
            at + shift - up * .79f + right * (.36f * face),
            radius * face * .56f,
            Fade(Color.white, alpha)
        );
    }

    void BounceCoins(MeshGenerationContext ctx)
    {
        var p = ctx.painter2D;
        var size = contentRect.size;
        var origin = stage.RivalFeet;
        float unit = stage.Project(origin, size).y - stage.Project(origin + Vector3.up, size).y;
        for (int i = 0; i < 7; i++)
        {
            float age = RewardTime - .037f * (i * 3 % 7);
            if (age <= 0)
                continue;
            // Three ballistic arcs. Each contact reduces both upward and lateral velocity.
            float speed = 6.2f - .48f * Abs(i - 3) + .34f * Sin(i * 8);
            float t = age,
                travel = 0,
                drag = 1;
            const float gravity = 18;
            for (int bounce = 0; bounce < 3; bounce++)
            {
                float flight = 2 * speed / gravity;
                travel += Min(t, flight) * drag;
                if (t < flight)
                    break;
                t -= flight;
                speed *= .43f;
                drag *= .54f;
            }
            float rise = Max(0, t * (speed - .5f * gravity * t));
            float alpha = 1 - SmoothStep(0, 1, (age - 1.04f) / .28f);
            if (alpha == 0)
                continue;
            var floor =
                origin + new Vector3((i - 3) * .33f * travel, .016f, -.30f - .18f * (i % 3));
            var at = stage.Project(floor + Vector3.up * (rise + .085f), size);
            float radius = unit * .091f;
            Halo(
                ctx,
                stage.Project(floor, size),
                Hex(0x26122e, alpha * .8f / (1 + 4 * rise)),
                radius * 1.7f,
                .32f
            );
            Halo(ctx, at, Hex(0xffb31a, alpha * .68f), radius * 2.4f);
            Coin(p, at, radius, i * 2.7f + travel * 11, alpha);
        }
    }
}
