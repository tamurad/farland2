using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static Farland.Presentation.PanelArt;
using static UnityEngine.Mathf;

public sealed partial class Arena
{
    Color TechniqueColor =>
        Action.Trigger == Trigger.DoubleBlow ? Hex(0xffb541)
        : Action.Trigger == Trigger.DoubleBlowFinish ? Hex(0xff7436)
        : Action.Trigger == Trigger.Poison ? Hex(0xbc86ff)
        : Action.Skill?.Move switch
        {
            Move.Heal => Hex(0x69ffbd),
            Move.Guard or Move.ShieldBash => Gold,
            Move.PoisonBlade => Hex(0xcc80ff),
            Move.Fireball => Hex(0xff7134),
            Move.Blizzard => Hex(0xa3edff),
            Move.PowerAttack => Hex(0xffbc65),
            _ => Blue,
        };

    // Use the projected footprint so the halo stays attached as the camera turns.
    void AuraEffect(MeshGenerationContext ctx)
    {
        float t = Elapsed;
        if (t < -.42f || t > .58f)
            return;
        float alpha =
            SmoothStep(0, 1, (t + .42f) / .34f) * (1 - SmoothStep(0, 1, (t - .11f) / .47f));
        var feet = stage.Project(
            Action.Self ? stage.PlayerFeet : stage.RivalFeet,
            contentRect.size
        );
        float h = Max(48, feet.y - DamagePoint.y);
        var tint = TechniqueColor;
        var p = ctx.painter2D;
        float radius = h * (.28f + .17f * SmoothStep(0, 1, (t + .4f) / .73f));
        Halo(ctx, feet - Vector2.up * h * .07f, Fade(tint, .64f * alpha), radius * 1.45f, .42f);
        Halo(ctx, feet - Vector2.up * h * .45f, Fade(tint, .24f * alpha), radius * 1.7f);
        for (int j = 0; j < 2; j++)
        {
            float r = radius * (1 - j * .24f);
            p.lineWidth = (j == 0 ? 3.5f : 1.5f);
            p.strokeColor = Fade(j == 0 ? tint : Color.white, alpha);
            p.BeginPath();
            for (int i = 0; i <= 42; i++)
            {
                float a = i * 2 * PI / 42;
                var pt = feet + new Vector2(r * Cos(a), r * .24f * Sin(a));
                if (i == 0)
                    p.MoveTo(pt);
                else
                    p.LineTo(pt);
            }
            p.Stroke();
        }
        for (int i = 0; i < 18; i++)
        {
            float a = i * 2.39996f + t * 1.67f,
                life = Repeat(t + i * .27f, 1);
            var position = feet + new Vector2(radius * Cos(a), -life * h + radius * .16f * Sin(a));
            Glint(
                p,
                position,
                h * .043f * Sin(PI * life),
                Fade(i % 3 == 0 ? Color.white : tint, alpha)
            );
        }
        if (Action.Skill?.Move != Move.Guard)
            return;
        var c = feet + new Vector2(.24f, -.53f) * h;
        var top = c - Vector2.up * h * .24f;
        var bottom = c + Vector2.up * h * .29f;
        for (int sign = -1; sign <= 1; sign += 2)
        {
            var edge = c + Vector2.right * (sign * h * .17f);
            var upper = edge - Vector2.up * h * .18f;
            var lower = edge + Vector2.up * h * .08f;
            Poly(p, Fade(Gold, (sign == 1 ? .55f : .32f) * alpha), top, upper, lower, bottom);
            p.strokeColor = Fade(Color.white, alpha);
            p.lineWidth = 3;
            p.BeginPath();
            p.MoveTo(top);
            p.LineTo(upper);
            p.LineTo(lower);
            p.LineTo(bottom);
            p.Stroke();
        }
        Glint(p, c, h * .14f, Fade(Color.white, alpha));
    }

    void SpellEffect(
        MeshGenerationContext ctx,
        Vector2 hit,
        Vector2 bolt,
        float scale,
        float t,
        float alpha
    )
    {
        var p = ctx.painter2D;
        if (Action.Skill?.Move == Move.Blizzard)
        {
            for (int i = 0; i < 15; i++)
            {
                float fall = Clamp01((t + .24f - (i % 5) * .028f) * 4.7f);
                var pt =
                    hit
                    + new Vector2(
                        ((i * 7) % 15 - 7) * .078f + .38f * (1 - fall),
                        -1.65f * (1 - fall)
                    ) * scale;
                var step = new Vector2(-.05f, .22f) * scale;
                var side = new Vector2(.047f, .013f) * scale;
                Poly(
                    p,
                    Fade(TechniqueColor, .93f * alpha),
                    pt - step,
                    pt + side,
                    pt + step,
                    pt - side
                );
                Poly(p, Fade(Color.white, .86f * alpha), pt - step, pt + side, pt + step);
            }
        }
        else
        {
            for (int i = 0; i < 13; i++)
            {
                float angle = i * 2.39996f + Time * 15f;
                var point = bolt + new Vector2(Cos(angle) * .21f, Sin(angle) * .16f) * scale;
                var trail = new Vector2(-(.37f + i % 4 * .06f), -.11f + Sin(angle) * .13f) * scale;
                var side = new Vector2(0, .05f) * scale;
                Poly(
                    p,
                    Fade(i % 3 == 0 ? Gold : TechniqueColor, alpha),
                    point - side,
                    point + side,
                    point + trail
                );
            }
            Halo(ctx, bolt, Fade(Gold, .91f * alpha), scale * .32f);
        }
    }
}
