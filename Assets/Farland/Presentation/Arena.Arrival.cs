using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static Farland.Presentation.PanelArt;
using static UnityEngine.Mathf;

public sealed partial class Arena
{
    readonly VisualElement arrival;
    public const float ChestOpen = .39f;
    const float ArrivalLength = 2.15f;
    public float ArrivalTime { get; private set; } = -1;
    public float ArrivalMinY { get; private set; }
    public bool Introducing => ArrivalTime >= 0;
    public float ArrivalPower =>
        !Introducing
            ? 0
            : SmoothStep(0, 1, ArrivalTime / .26f)
                * (1 - SmoothStep(0, 1, (ArrivalTime - 1.45f) / .70f));
    bool Treasure => stage.Monster?.Foe.Kind == Species.Mimic;

    void StartArrival(Opponent foe)
    {
        EndArrival();
        if (!foe.Special)
            return;
        ArrivalTime = 0;
        arrival.EnableInClassList("treasure", Treasure);
        arrival.Q<Label>("arrivalTitle").text = Treasure ? "ミミック出現" : foe.Name;
        arrival.Q<Label>("arrivalKind").text = Treasure ? "TREASURE TRAP" : "RARE ENCOUNTER";
        arrival.style.opacity = 0;
        arrival.style.display = DisplayStyle.Flex;
        arrival.MarkDirtyRepaint();
    }

    public void AdvanceArrival(float dt, float header)
    {
        ArrivalTime += dt;
        if (ArrivalTime >= ArrivalLength)
        {
            EndArrival();
            return;
        }
        float rise = SmoothStep(0, 1, (ArrivalTime - (Treasure ? ChestOpen - .09f : .06f)) / .24f);
        arrival.style.top = header + 8 + 21 * (1 - rise);
        ArrivalMinY = arrival.parent.layout.y + header + 20 + arrival.layout.height;
        arrival.style.opacity = ArrivalPower * rise;
    }

    public void EndArrival()
    {
        ArrivalTime = -1;
        arrival.style.display = DisplayStyle.None;
    }

    void ArrivalRibbon(MeshGenerationContext ctx)
    {
        var rect = arrival.contentRect;
        var p = ctx.painter2D;
        Vector2 c = rect.center;
        float radius = Min(335, rect.width * .46f),
            h = rect.height * .46f;
        Color rim = Treasure ? Hex(0xffcf70) : Hex(0x95ecff);
        Color velvet = Treasure ? Hex(0x351322, .94f) : Hex(0x0a153c, .94f);
        Vector2 x = Vector2.right * (radius - h),
            y = Vector2.up * h;
        Poly(p, velvet, c - x - y, c + x - y, c + x + y, c - x + y);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 edge = c + x * side;
            Poly(p, velvet, edge - y, c + Vector2.right * radius * side, edge + y);
            p.strokeColor = rim;
            p.lineWidth = 1.8f;
            p.BeginPath();
            p.MoveTo(c - y);
            p.LineTo(edge - y);
            p.LineTo(c + Vector2.right * radius * side);
            p.LineTo(edge + y);
            p.LineTo(c + y);
            p.Stroke();
            var jewel = edge - Vector2.right * side * 18f;
            Halo(ctx, jewel, Fade(rim, .55f), h * .83f);
            Star(p, jewel, h * .44f, rim);
            Star(p, jewel + Vector2.right * 27 * side, h * .18f, rim);
        }
        Halo(ctx, c, Fade(rim, .13f), radius * .95f, h / radius);
    }

    static void Star(Painter2D p, Vector2 at, float r, Color color)
    {
        p.fillColor = color;
        p.BeginPath();
        p.MoveTo(at + Vector2.up * r);
        for (int k = 1; k < 8; k++)
        {
            float a = k * PI / 4;
            p.LineTo(at + new Vector2(.74f * Sin(a), Cos(a)) * (r * (k % 2 == 0 ? 1 : .24f)));
        }
        p.ClosePath();
        p.Fill();
    }

    void ArrivalLights(MeshGenerationContext ctx)
    {
        var p = ctx.painter2D;
        Vector2 feet = stage.Project(stage.RivalFeet, contentRect.size);
        float scale = feet.y - stage.Project(stage.RivalFeet + Vector3.up, contentRect.size).y;
        float power = ArrivalPower,
            t = ArrivalTime;
        Color tint = Treasure ? Hex(0xffb538) : Hex(0x67deff);
        if (t < Farland.Presentation.JourneyArt.StrikeTime + .92f)
            Farland.Presentation.JourneyArt.Flash(
                ctx, feet - Vector2.up * scale * (Treasure ? .94f : 1.6f),
                scale * 2.5f, t, tint, Treasure ? 4 : 5
            );
        float age = Max(0, t - (Treasure ? ChestOpen : .16f));
        float spread = SmoothStep(0, 1, age / .49f);
        Halo(ctx, feet, Fade(tint, .74f * power), scale * (.6f + .65f * spread), .24f);
        // Ellipses stay on the road as the camera moves.
        for (int k = 0; k < 2; k++)
        {
            float r = scale * (.57f + spread * .42f + k * .12f);
            p.lineWidth = k == 0 ? 3 : 1.3f;
            p.strokeColor = Fade(tint, power * (k == 0 ? .84f : .54f));
            p.BeginPath();
            p.MoveTo(feet + Vector2.right * r);
            for (int i = 1; i <= 48; i++)
            {
                float angle = i * PI / 24;
                p.LineTo(feet + new Vector2(Cos(angle), Sin(angle) * .21f) * r);
            }
            p.ClosePath();
            p.Stroke();
        }
        if (Treasure)
        {
            if (age <= 0)
                return;
            var lid = feet - Vector2.up * scale * .94f;
            Halo(ctx, lid, Fade(Gold, .72f * (1 - spread)), scale * .91f);
            for (int i = 0; i < 10; i++)
            {
                float flight = (age - (i % 5) * .066f) / (.91f + .11f * (i % 3));
                if (flight <= 0 || flight >= 1)
                    continue;
                float height = (.92f + .19f * (i % 4)) * 4 * flight * (1 - flight);
                float direction = (i % 2 == 0 ? -1 : 1) * (.85f + .19f * (i % 5));
                var at =
                    lid
                    + new Vector2(direction * (.18f + .82f * flight), .88f * flight - height)
                        * scale;
                float a = power * Clamp01((1 - flight) * 6);
                float r = scale * (.068f + .012f * (i % 3));
                Halo(ctx, at, Fade(tint, .56f * a), r * 2.25f);
                Coin(p, at, r, age * (10 + i * .8f) + i, a);
                Star(p, at - new Vector2(r * .65f, r * .71f), r * .7f, Fade(Color.white, a));
            }
        }
        else
        {
            // A crown of stars rises around the antlers as the stag touches down.
            var crown = feet + Vector2.down * scale * (1.73f + .18f * spread);
            for (int j = 0; j < 7; j++)
            {
                float a = (j - 3) * .46f;
                var at = crown + new Vector2(Sin(a) * .91f, -Cos(a) * .34f) * scale;
                float pulse = .72f + .28f * Cos(t * 6 + j * 2);
                float r = scale * (j == 3 ? .17f : .092f) * pulse;
                Halo(ctx, at, Fade(tint, power * .94f), r * 2.6f);
                Star(p, at, r, Fade(j == 3 ? Gold : Color.white, power));
            }
            for (int i = 0; i < 29; i++)
            {
                float f = Repeat(i * .323f + t * (.35f + .05f * (i % 4)), 1);
                float a = power * Sin(f * PI);
                var at = feet + new Vector2(Sin(i * 7.7f + f) * 1.18f, -f * 2.42f) * scale;
                Color hue = i % 3 == 0 ? Hex(0xf2b4ff) : tint;
                float r = scale * (.027f + .012f * (i % 4));
                Halo(ctx, at, Fade(hue, .78f * a), r * 3f);
                Star(p, at, r, Fade(Color.white, a));
            }
        }
    }
}
