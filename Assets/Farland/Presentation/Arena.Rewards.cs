using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;
using static Farland.Presentation.PanelArt;
using static UnityEngine.Mathf;

public sealed partial class Arena
{
    public VictoryLoot Reward;
    readonly Texture2D lootArt = Resources.Load<Texture2D>("Art/Encounter/VictoryLoot");
    public const float PrizeOpen = .28f;
    public const float PrizeDuration = 1.94f;
    public float RewardTime = -1,
        RewardMinY,
        LootTop;
    Vector3 RewardOrigin => stage.Foe.Visit ? Vector3.zero : stage.RivalFeet;

    public Vector2 RivalHead =>
        stage.Project(
            RewardOrigin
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

    enum LootSprite
    {
        Closed,
        Open,
        Gem,
        Gold,
    }

    void LootImage(
        MeshGenerationContext ctx,
        LootSprite image,
        Vector2 center,
        float width,
        float height,
        float alpha
    )
    {
        int cell = (int)image;
        var uv = new Rect(cell % 2 * .5f + .004f, cell / 2 * .5f + .004f, .492f, .492f);
        var tint = Fade(Color.white, alpha);
        Quad(
            ctx,
            new Rect(center.x - width * .5f, center.y - height * .5f, width, height),
            tint,
            tint,
            lootArt,
            uv
        );
    }

    void DrawRewards(MeshGenerationContext ctx)
    {
        if (!Reward.Burst || !lootArt)
        {
            if (Reward.Gold > 0 && RewardTime < 1.65f)
                BounceCoins(ctx);
            return;
        }
        float t = RewardTime - Reward.Delay;
        if (t <= 0 || t >= PrizeDuration || float.IsNaN(LootTop))
            return;
        Vector2 size = contentRect.size;
        Vector2 floor = stage.Project(RewardOrigin, size);
        float room = floor.y - LootTop;
        if (room < 24)
            return;
        float box = Min(Min(size.x * .32f, room * .76f), 250);
        float appear = SmoothStep(0, 1, t / .17f);
        float open = t - PrizeOpen;
        float alpha = 1 - SmoothStep(0, 1, (t - 1.55f) / .39f);
        var origin = floor - Vector2.up * (box * (Reward.Treasure ? .44f : .57f));
        Color ruby = Hex(0xff4281);
        Color glow = Reward.Treasure ? Hex(0xffac20) : ruby;
        Halo(ctx, floor, Hex(0x200928, .85f * alpha * appear), box * .63f, .22f);
        Halo(ctx, origin, Fade(glow, .78f * appear * alpha), box * 1.12f);
        if (Reward.Treasure)
        {
            // Keep the clasp aligned as the lid snaps open. The feet are at 86% of each cell.
            float jump = Max(0, Sin(Clamp01(t / PrizeOpen) * PI));
            float spring = open < 0 ? 0 : Sin(open * 27) * Exp(-open * 9);
            float scale = (.38f + .62f * appear + .12f * jump);
            float width = box * scale * (1 - .11f * spring),
                height = box * scale * (1 + .16f * spring);
            var center = floor - Vector2.up * (.366f * height + box * .19f * jump);
            LootImage(
                ctx,
                open < 0 ? LootSprite.Closed : LootSprite.Open,
                center,
                width,
                height,
                alpha * appear
            );
        }
        if (Reward.Jewels > 0)
        {
            float delay = Reward.Treasure ? open - .065f : t;
            if (delay > 0)
            {
                float pop = SmoothStep(0, 1, delay / .21f);
                float bob = Sin(Min(1, delay / .56f) * PI);
                var center =
                    origin
                    - Vector2.up
                        * box
                        * ((Reward.Treasure ? .47f * pop : 0) + bob * .17f + .04f * Sin(t * 6));
                float scale = box * (Reward.Treasure ? .57f : .8f) * pop * (1 + .21f * bob);
                Halo(ctx, center, Fade(ruby, alpha * pop), box * .7f);
                LootImage(ctx, LootSprite.Gem, center, scale, scale, alpha * pop);
                Star(
                    ctx.painter2D,
                    center - new Vector2(.20f, .20f) * scale,
                    scale * (.13f + .07f * Sin(t * 16)),
                    Fade(Color.white, alpha)
                );
            }
        }
        if (open < 0)
            return;
        float flash = 1 - SmoothStep(0, 1, open / .32f);
        if (flash > 0)
        {
            Halo(ctx, origin, Fade(Color.white, flash), box * .77f);
            Halo(ctx, origin, Fade(Gold, flash), box * 1.4f, .12f);
        }
        // Scatter physically separate coins and rubies even when the two prizes arrive together.
        int count =
            Reward.Jackpot ? 32
            : Reward.Treasure || Reward.Jewels >= 8 ? 21
            : 10;
        float peak = Max(4, origin.y - LootTop - box * .11f);
        for (int i = 0; i < count; i++)
        {
            float u = (open - .022f * (i % 11)) / (.77f + .067f * (i % 6));
            if (u <= 0 || u >= 1)
                continue;
            bool gem = Reward.Jewels > 0 && (!Reward.Treasure || i % 3 == 0);
            float direction = (i % 2 == 0 ? -1 : 1) * (.35f + .64f * Repeat(i * .382f, 1));
            float high = peak * (.55f + .44f * Repeat(i * .718f, 1));
            float rise = 4 * u * (1 - u) * high;
            var point =
                origin
                + new Vector2(
                    direction * (.13f + u) * box * 1.34f,
                    -rise + u * u * (floor.y - origin.y)
                );
            float a = Clamp01(u * 12) * Clamp01((1 - u) * 6) * alpha;
            float diameter = box * (gem ? .214f : .175f) * (.75f + (i % 5) * .1f);
            float spin = Abs(Cos(i * .9f + u * (6 + i % 5)));
            var tint = gem ? ruby : Gold;
            Halo(ctx, point, Fade(tint, .65f * a), diameter);
            LootImage(
                ctx,
                gem ? LootSprite.Gem : LootSprite.Gold,
                point,
                diameter * Lerp(gem ? .66f : .2f, 1, spin),
                diameter,
                a
            );
            if (i % 3 == 0 || gem)
                Star(
                    ctx.painter2D,
                    point - Vector2.one * diameter * .25f,
                    diameter * (.17f + .17f * spin),
                    Fade(Color.white, a)
                );
        }
    }

    void BounceCoins(MeshGenerationContext ctx)
    {
        var p = ctx.painter2D;
        var size = contentRect.size;
        var origin = RewardOrigin;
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
