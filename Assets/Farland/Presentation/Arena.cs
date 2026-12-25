using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;
using static Farland.Presentation.PanelArt;
using static UnityEngine.Mathf;

// The HUD and hit effects use projected world positions from the same frame as the camera.
public sealed partial class Arena : VisualElement
{
    public float Clock,
        Time;
    public bool Active,
        HeroAlive,
        RivalAlive;
    public Strike Action;
    public float Contact =>
        Action.Passive ? .18f
        : Action.Trigger == Trigger.DoubleBlowFinish ? .25f
        : Heavy ? 1.02f
        : .49f;
    public float Elapsed => Active ? Time - Contact : -10;
    public bool Heavy => Active && Action.Heavy;
    public bool Parried => Active && Action.Parried;
    public bool Miss => Active && Action.Damage == 0 && !Action.Parried && !Action.Self;
    public int Direction => Active && Action.Enemy ? -1 : 1;
    public float Motion =>
        Elapsed < 0
            ? Elapsed
            : Max(
                0,
                Elapsed
                    - (
                        Miss ? 0
                        : Heavy ? .12f
                        : .065f
                    )
            );
    public float Impact => Elapsed < 0 || Miss || Action.Self ? 0 : Exp(-12 * Elapsed);
    public Vector2 DamagePoint =>
        Action.Self
            ? PlayerHead
            : stage.Project(stage.Defender + Vector3.up * 1.64f, contentRect.size);
    public Vector2 PlayerHead =>
        stage.Project(stage.PlayerFeet + Vector3.up * 1.78f, contentRect.size);
    public float EscapeProgress,
        PromotionTime = -1,
        PromotionMinY;

    readonly BattleStage stage;
    readonly CharacterDefinition[] fighters;

#if UNITY_EDITOR
    public bool Casting => stage.Casting;
    public float WeaponDistance => Vector3.Distance(stage.PlayerWeaponTip, stage.HitPoint);
#endif

    public void Equip(WeaponKind left, WeaponKind right) => stage.Equip(left, right);

    readonly Label skill,
        branchLabel;
    readonly VisualElement heroImage,
        rivalImage,
        gauge;
    readonly Label skillStatus;
    readonly Button strongBlow;
    float CutIn =>
        Heavy ? SmoothStep(0, 1, Time / .12f) * (1 - SmoothStep(0, 1, (Time - .48f) / .18f)) : 0;
    static readonly Color Gold = Hex(0xffdf98);
    static readonly Color Blue = Hex(0x71eaff),
        Red = Hex(0xff7854);

    public Arena(
        Camera camera,
        VisualElement hud,
        CharacterDefinition hero,
        CharacterDefinition rival
    )
    {
        pickingMode = PickingMode.Ignore;
        stage = new BattleStage(camera, hero, rival);
        fighters = new[] { hero, rival };
        arrival = hud.Q("arrival");
        arrival.generateVisualContent += ArrivalRibbon;
        heroImage = hud.Q("heroImage");
        rivalImage = hud.Q("rivalImage");
        heroImage.generateVisualContent += ctx => Portrait(ctx, true);
        rivalImage.generateVisualContent += ctx => Portrait(ctx, false);
        SetPlayer(0);
        gauge = hud.Q("gauge");
        skillStatus = gauge.Q<Label>("skillStatus");
        strongBlow = hud.Q<Button>("strongBlow");
        gauge.generateVisualContent += DrawCharge;
        strongBlow.generateVisualContent += DrawSkillButton;
        hud.Q("coin").generateVisualContent += DrawCoinIcon;
        skill = new Label { pickingMode = PickingMode.Ignore, name = "skill" };
        Add(skill);
        branchLabel = new Label($"{JobAbility.StrongBlow.Name}から派生！")
        {
            name = "branchLabel",
            pickingMode = PickingMode.Ignore,
        };
        Add(branchLabel);
        generateVisualContent += Draw;
    }

    public void SetVisible(bool visible) => stage.SetVisible(visible);

    public EncounterScenery Scenery => stage.Scenery;

    public void Encounter(FieldLayout field, Opponent foe, int seed, EncounterCard card = null)
    {
        stage.Encounter(field, foe, seed, card);
        StartArrival(foe);
        RepaintPortraits();
    }

    public void Dispose() => stage.Dispose();

    public void Present()
    {
        stage.Render(this);
        if (SkillReady)
        {
            gauge.MarkDirtyRepaint();
            strongBlow.MarkDirtyRepaint();
        }
        bool branch = CutIn > 0 && Action.IsDoubleBlow;
        branchLabel.style.display = branch ? DisplayStyle.Flex : DisplayStyle.None;
        if (branch)
        {
            branchLabel.style.opacity = CutIn;
            branchLabel.style.top = contentRect.height * .46f - 68;
        }
        if (CutIn > 0)
        {
            skill.EnableInClassList("branched", branch);
            skill.style.display = DisplayStyle.Flex;
            skill.style.opacity = CutIn;
            skill.style.top = contentRect.height * .46f - (branch ? 30 : 48);
            skill.style.left = contentRect.width * (Direction > 0 ? .52f : .03f);
            skill.text =
                branch ? JobSkill.DoubleBlowName
                : Direction > 0 ? Action.Skill?.Name ?? JobAbility.StrongBlow.Name
                : stage.Foe?.Skill ?? "紅蓮斬";
            skill.style.fontSize = Min(64, (contentRect.width * .44f - 8) / skill.text.Length - 6);
        }
        else
            skill.style.display = DisplayStyle.None;
        MarkDirtyRepaint();
    }

    static Color Hex(int rgb, float a = 1) =>
        new Color((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);

    static Color Fade(Color c, float a) => new Color(c.r, c.g, c.b, a);

    PlayerPortrait playerPortrait;

    public void SetPlayer(int id)
    {
        stage.SetPlayer(PlayerPortrait.Combatant(fighters[0], id));
        playerPortrait = new PlayerPortrait(fighters[0], id);
        RepaintPortraits();
    }

    void RepaintPortraits()
    {
        heroImage.MarkDirtyRepaint();
        rivalImage.MarkDirtyRepaint();
    }

    // Each side's image sits at the start of its own HP/MP row.
    void Portrait(MeshGenerationContext ctx, bool hero)
    {
        Rect r = ctx.visualElement.contentRect;
        bool mirror = !hero && stage.Mirror;
        if (!hero && stage.Foe?.Mechanic == "mist")
        {
            var p = ctx.painter2D;
            for (int i = 0; i < 4; i++)
            {
                p.BeginPath();
                float y = r.height * (.3f + .14f * i);
                p.MoveTo(new Vector2(r.width * (i % 2 == 0 ? .13f : .2f), y));
                p.LineTo(new Vector2(r.width * (i % 2 == 0 ? .75f : .83f), y - 4));
                p.lineWidth = 4;
                p.strokeColor = Hex(0xbde9fc, .78f - i * .09f);
                p.Stroke();
            }
            return;
        }
        if (!hero && stage.Monster != null)
        {
            float inset = r.width * .08f;
            Creature(
                ctx,
                new Rect(r.x + inset, r.y + inset, r.width - inset * 2, r.height - inset * 2),
                0,
                Color.white
            );
            return;
        }
        Quad(
            ctx,
            r,
            mirror ? Hex(0xaea2ff) : Color.white,
            mirror ? Hex(0x7563b2) : Color.white,
            hero || mirror ? playerPortrait.Texture : fighters[1].portrait,
            hero || mirror ? playerPortrait.Crop : fighters[1].PortraitCrop()
        );
    }

    void Creature(MeshGenerationContext ctx, Rect box, int pose, Color tint)
    {
        if (stage.Foe?.Mechanic == "mist")
            return;
        var art = stage.Monster;
        var size = art.Size(pose);
        size *= Min(box.width / size.x, box.height / size.y);
        Quad(ctx, new Rect(box.center - size * .5f, size), tint, tint, art.Atlas, art.Frame(pose));
    }

    Color EnemyTint =>
        stage.Foe?.Element switch
        {
            Element.Water => Hex(0x4acbff),
            Element.Wind => Hex(0xa0ef84),
            Element.Light => Hex(0x94e6ff),
            Element.Dark => Hex(0xd596ff),
            Element.Neutral => Hex(0xffcf78),
            _ => Red,
        };

    static void Poly(Painter2D p, Color color, Vector2 a, Vector2 b, Vector2 c, Vector2? d = null)
    {
        p.fillColor = color;
        p.BeginPath();
        p.MoveTo(a);
        p.LineTo(b);
        p.LineTo(c);
        if (d.HasValue)
            p.LineTo(d.Value);
        p.ClosePath();
        p.Fill();
    }

    void Draw(MeshGenerationContext ctx)
    {
        float w = contentRect.width,
            h = contentRect.height;
        if (w <= 0 || h <= 0)
            return;
        var p = ctx.painter2D;
        // Atmospheric motes drift at different depths across the battlefield.
        for (int i = 0; i < 35; i++)
        {
            float a = i * .79f + Clock;
            float y = h * .78f - Repeat(i * 47 + Clock * (12 + i % 11), h * .53f);
            float x = Repeat(i * 129 + Clock * 17 + Sin(a) * 12, w);
            float r = 1.2f + (i % 5) * .5f;
            Poly(
                p,
                Fade(Gold, .44f + .38f * Sin(a)),
                new(x - r, y),
                new(x, y - r * 1.3f),
                new(x + r, y),
                new(x, y + r * 1.3f)
            );
        }
        if (Active && (Action.Self || Action.Passive))
            AuraEffect(ctx);
        else if (
            !stage.Casting
            && !(stage.MonsterAttack && stage.Monster.Flying)
            && Elapsed > -.24f
            && Elapsed < .16f
        )
            KickUp(p);
        if (
            !Action.Self
            && !Action.Passive
            && Motion > (stage.Casting ? -.34f : -.057f)
            && Motion < .30f
        )
            Burst(ctx);
        float shade = CutIn * .38f;
        Color night = Hex(0x080e20, .985f),
            clear = Hex(0x080e20, shade);
        if (stage.Monster != null)
        {
            float upper = Min(224, h * .24f);
            var ink = Hex(0x08132c, .78f);
            Quad(ctx, new Rect(0, 0, w, upper), night, ink);
            Quad(ctx, new Rect(0, upper, w, 110), ink, clear);
            Quad(ctx, new Rect(0, upper + 110, w, h - 2 * upper - 220), clear, clear);
            Quad(ctx, new Rect(0, h - upper - 110, w, 110), clear, ink);
            Quad(ctx, new Rect(0, h - upper, w, upper), ink, night);
        }
        else
        {
            Quad(ctx, new Rect(0, 0, w, h * .30f), night, clear);
            Quad(ctx, new Rect(0, h * .30f, w, h * .4f), clear, clear);
            Quad(ctx, new Rect(0, h * .70f, w, h * .30f), clear, night);
        }
        if (Introducing)
            ArrivalLights(ctx);
        if (ChargePower > 0)
            DrawAura(ctx);
        if (CutIn > 0)
            PortraitStrike(ctx, w, h);
        if (PromotionTime >= 0 && PromotionTime < 2)
            Promotion(ctx);
        if (RewardGold > 0 && RewardTime >= 0 && RewardTime < 1.65f)
            BounceCoins(ctx);
    }

    void Promotion(MeshGenerationContext ctx)
    {
        var feet = stage.Project(stage.PlayerFeet, contentRect.size);
        float height = feet.y - PlayerHead.y;
        float t = PromotionTime;
        float glow = Clamp01(1 - t * .5f);
        Halo(
            ctx,
            feet + Vector2.up * (height * .4f),
            Fade(Gold, .45f * glow * glow),
            height * .92f
        );
        var p = ctx.painter2D;
        for (int i = 0; i < 24; i++)
        {
            float f = Clamp01((t - (i % 7) * .085f) / (1 + (i % 4) * .10f));
            if (f <= 0 || f >= 1)
                continue;
            var at = feet + new Vector2(.64f * Sin(i * 4.1f + f), -1.12f * f) * height;
            var v = Vector2.up * (5 + i % 9) * Sin(f * PI);
            var u = Vector2.right * v.y * .32f;
            Poly(
                p,
                Fade(i % 3 == 0 ? Color.white : Gold, Sin(f * PI)),
                at + v,
                at + u,
                at - v,
                at - u
            );
        }
    }

    void PortraitStrike(MeshGenerationContext ctx, float w, float h)
    {
        bool hero = Direction > 0;
        float height = Min(315, h * .25f);
        float top = .46f * h - height * .5f;
        Color accent = hero ? TechniqueColor : EnemyTint;
        float fade = CutIn;
        Quad(ctx, new Rect(0, top, w, height), Fade(accent, .82f * fade), Hex(0x0a0c1f, fade));
        Quad(
            ctx,
            new Rect(0, top, w, height),
            Hex(0x0b0c1f, .89f * fade),
            Hex(0x070c1b, .12f * fade)
        );
        var p = ctx.painter2D;
        for (int j = 0; j < 23; j++)
        {
            float x = Repeat(j * 186 + Clock * Direction * 860, w + 260) - 130;
            float y = top + 13 + Repeat(j * 37, height - 28);
            Poly(
                p,
                Fade(accent, fade * .48f),
                new(x - 110, y + 9),
                new(x + 173, y - 10),
                new(x, y)
            );
        }
        float width = height * 1.5f;
        float drift = 90 * (1 - fade) + 38 * Time;
        float left = hero ? -drift : w - width + drift;
        var tint = Fade(Color.white, fade);
        if (!hero && stage.Monster != null)
            Creature(
                ctx,
                new Rect(w * .5f + drift * .35f, top + 6, .46f * w, height - 12),
                2,
                tint
            );
        else
            Quad(
                ctx,
                new Rect(left, top, width, height),
                tint,
                tint,
                hero || stage.Mirror ? playerPortrait.Texture : fighters[1].portrait,
                hero || stage.Mirror
                    ? new Rect(
                        playerPortrait.Crop.x,
                        playerPortrait.Crop.y + playerPortrait.Crop.height * .056f,
                        playerPortrait.Crop.width,
                        playerPortrait.Crop.height / 1.5f
                    )
                    : fighters[1].PortraitCrop(.056f, 1 / 1.5f)
            );
        var gold = Fade(Gold, fade);
        Quad(ctx, new Rect(0, top - 2, w, 2), gold, gold);
        Quad(ctx, new Rect(0, top + height, w, 2), gold, gold);
    }

    // The chips leave the rear boot in world space, so the camera can move past them.
    void KickUp(Painter2D p)
    {
        float t = Elapsed + .24f;
        for (int i = 0; i < 11; i++)
        {
            Vector3 v = new Vector3(
                Direction * (-.8f + .11f * i),
                .95f + .14f * (i % 7),
                Sin(i * 13) * .62f
            );
            var at = stage.LaunchPoint + t * v + Vector3.down * (4.9f * t * t);
            if (at.y <= 0)
                continue;
            var point = stage.Project(at, contentRect.size);
            float r = 1 + (i % 3);
            Poly(
                p,
                Hex(i % 2 == 0 ? 0xffd688 : 0x746077, .92f * (1 - t / .4f)),
                point + new Vector2(-2 * r, r),
                point + new Vector2(r, -r),
                point + new Vector2(r, r)
            );
        }
    }

    static void Halo(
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
        Color edge = Fade(colour, 0);
        for (ushort i = 0; i < count; i++)
        {
            float a = 2 * PI * i / count;
            Point(centre + new Vector2(Cos(a), Sin(a) * aspect) * radius, edge);
            mesh.SetNextIndex(0);
            mesh.SetNextIndex((ushort)(i + 1));
            mesh.SetNextIndex((ushort)((i + 1) % count + 1));
        }
    }

    void Burst(MeshGenerationContext ctx)
    {
        var p = ctx.painter2D;
        int dir = Direction;
        bool strong = Heavy || Action.IsDoubleBlow || Action.Critical;
        Color tint =
            Action.Critical ? Gold
            : dir > 0 ? TechniqueColor
            : EnemyTint;
        float t = Motion;
        float fade = 1 - SmoothStep(0, 1, t / .3f);
        Vector2 hit = stage.Project(stage.HitPoint, contentRect.size);
        Vector2 hand = stage.Project(stage.WeaponOrigin, contentRect.size);
        float scale = Vector2.Distance(
            hit,
            stage.Project(stage.HitPoint + Vector3.up, contentRect.size)
        );
        Vector2 Arc(Vector2 centre, float angle, float r) =>
            centre + new Vector2(dir * Cos(angle), Sin(angle)) * (r * scale);
        float head = Clamp(t * 12, -1.4f, 1.08f);
        if (Parried && t >= 0)
        {
            // A curved guard forms in front of the player and sheds sparks on contact.
            Vector2 centre = hit + Vector2.right * (scale * .38f);
            Halo(ctx, centre, Fade(Blue, .65f * fade), scale * .54f);
            for (int j = 0; j < 24; j++)
            {
                float angle = (j - 12) * .079f;
                float edge = .7f + t * .6f;
                Vector2 origin = centre - Vector2.right * (scale * edge);
                Vector2 Point(float a, float r) =>
                    origin + new Vector2(Cos(a), Sin(a)) * (scale * r);
                Poly(
                    p,
                    Fade(Blue, .95f * fade),
                    Point(angle, edge - .055f),
                    Point(angle + .081f, edge - .055f),
                    Point(angle + .081f, edge),
                    Point(angle, edge)
                );
                Poly(
                    p,
                    Fade(Color.white, fade),
                    Point(angle, edge),
                    Point(angle + .081f, edge),
                    Point(angle + .081f, edge + .017f),
                    Point(angle, edge + .017f)
                );
            }
            for (int i = 0; i < 11; i++)
            {
                float a = i * 2.4f;
                var ray = new Vector2(Cos(a) * .67f, Sin(a));
                var at = centre + ray * scale * (.12f + t * (1.8f + i % 4 * .63f));
                Glint(
                    p,
                    at,
                    scale * (.032f + .015f * (i % 4)) * fade,
                    Fade(i % 2 == 0 ? Gold : Color.white, fade)
                );
            }
            return;
        }
        if (!Miss && t >= 0)
        {
            Halo(ctx, hit, Fade(tint, fade * .37f), scale * (strong ? .85f : .48f));
            Halo(ctx, hit, Fade(Gold, fade * .92f), scale * (strong ? .43f : .23f));
        }
        var weapon = stage.AttackWeapon;
        if (stage.Casting && t < .14f)
        {
            float charge = SmoothStep(0, 1, (t + .34f) / .14f);
            float flight = Clamp01((t + .19f) / .19f);
            Vector2 bolt = Vector2.Lerp(hand, hit, flight);
            float glow = charge * (1 - Clamp01(t / .14f));
            Halo(ctx, hand, Fade(tint, glow), scale * (.12f + .18f * charge));
            for (int j = 0; j < 10; j++)
            {
                float tail = 1 - j * .1f;
                Vector2 point = Vector2.Lerp(hand, hit, Max(0, flight - j * .025f));
                Halo(ctx, point, Fade(tint, glow * tail), scale * .2f * tail);
            }
            if (Action.Skill?.Magic == true)
                SpellEffect(ctx, hit, bolt, scale, t, charge * fade);
            Halo(ctx, bolt, Fade(Color.white, glow), scale * .14f);
        }
        if (weapon == WeaponKind.Staff && !stage.Casting && t < .18f)
        {
            float sweep = Atan2(hit.y - hand.y, dir * (hit.x - hand.x)) + Clamp(t * 6, -.45f, .66f);
            for (int i = 0; i < 14; i++)
            {
                float angle = sweep - i * .056f;
                float taper = 1 - i / 14f;
                float alpha = taper * (1 - Clamp01(t / .18f));
                Poly(
                    p,
                    Fade(Gold, .72f * alpha),
                    Arc(hand, angle, .66f),
                    Arc(hand, angle - .06f, .66f),
                    Arc(hand, angle - .06f, .66f + .06f * taper),
                    Arc(hand, angle, .66f + .06f * taper)
                );
            }
        }
        if (weapon == WeaponKind.Spear || weapon == WeaponKind.Knife)
        {
            float length = weapon == WeaponKind.Spear ? 1.04f : .37f;
            Vector2 end = hand + Vector2.right * (dir * scale * length);
            if (stage.Monster != null && !stage.MonsterAttack)
                end = hand + (hit - hand).normalized * (scale * length);
            Vector2 axis = (end - hand).normalized;
            Vector2 side = new Vector2(axis.y, -axis.x) * scale * .046f;
            float opacity = 1 - Clamp01(t / .105f);
            Poly(p, Fade(tint, opacity), hand, end - side, end + (end - hand) * .13f, end + side);
            Poly(p, Fade(Color.white, opacity), hand, end - side * .34f, end, end + side * .34f);
        }
        if (weapon == WeaponKind.Hammer && t >= 0 && !Miss)
        {
            for (int j = 0; j < 24; j++)
            {
                float angle = j * PI / 12;
                float radius = .08f + t * 2.15f;
                Poly(
                    p,
                    Fade(Gold, fade),
                    Arc(hit, angle, radius),
                    Arc(hit, angle + .27f, radius),
                    Arc(hit, angle + .27f, radius + .05f * fade),
                    Arc(hit, angle, radius + .05f * fade)
                );
            }
        }
        if (stage.MonsterAttack && !stage.Casting && !Miss && t >= 0)
        {
            // Claw streaks follow the monster's pounce. Slimes and shells make a round impact.
            if (
                stage.Monster.Foe.Kind
                is Species.Slime
                    or Species.Tortoise
                    or Species.Boar
                    or Species.OreCrab
                    or Species.Blackhorn
                    or Species.IceGolem
            )
            {
                p.lineWidth = scale * .045f * fade;
                p.strokeColor = Fade(tint, fade);
                p.BeginPath();
                p.Arc(hit, scale * (.1f + t * 2.4f), Angle.Degrees(0), Angle.Degrees(360));
                p.Stroke();
            }
            else
            {
                for (int k = -1; k <= 1; k++)
                {
                    var c = hit + new Vector2(.1f, .07f) * scale * k;
                    var d = new Vector2(.36f, -.51f) * scale;
                    var side = new Vector2(.045f, .022f) * scale * fade;
                    Poly(p, Fade(tint, fade), c + d, c + side, c - d, c - side);
                }
            }
        }
        for (int i = 0; !stage.MonsterAttack && weapon == WeaponKind.Sword && i < 24; i++)
        {
            float a = head - i * .074f;
            float alpha = fade * (1 - i / 24f) * (Miss ? .63f : 1);
            float r =
                Miss ? .68f
                : Heavy ? .93f
                : .79f;
            Poly(
                p,
                Fade(tint, alpha * .82f),
                Arc(hand, a, r),
                Arc(hand, a - .076f, r),
                Arc(hand, a - .076f, r - .16f * alpha),
                Arc(hand, a, r - .16f * alpha)
            );
            Poly(
                p,
                Fade(Color.white, alpha),
                Arc(hand, a, r),
                Arc(hand, a - .076f, r),
                Arc(hand, a - .076f, r - .016f),
                Arc(hand, a, r - .016f)
            );
        }
        if (Miss || t < 0)
            return;
        if (Action.Trigger == Trigger.DoubleBlowFinish)
        {
            // Two intersecting trails punctuate the follow-through on any weapon.
            for (int i = -1; i <= 1; i += 2)
            {
                var axis = new Vector2(.82f, i * .58f);
                var ray = axis * (scale * (.66f + t * 2.7f));
                var edge = new Vector2(axis.y, -axis.x) * (scale * .074f * fade);
                Poly(p, Fade(tint, fade), hit - ray, hit + edge, hit + ray, hit - edge);
                edge *= .33f;
                Poly(p, Fade(Color.white, fade), hit - ray, hit + edge, hit + ray, hit - edge);
            }
        }
        for (int i = 0; i < (strong ? 32 : 19); i++)
        {
            float a = i * 2.4f,
                r = .028f + t * (1.5f + i % 7 * .63f);
            Poly(
                p,
                Fade(i % 3 == 0 ? tint : Gold, fade),
                Arc(hit, a - .034f, r + .11f),
                Arc(hit, a, r + .21f + i % 5 * .088f),
                Arc(hit, a + .045f, r + .11f),
                Arc(hit, a, r)
            );
        }
        for (int i = 0; i < 4; i++)
        {
            float a = -.32f + i * PI / 2;
            Poly(
                p,
                Fade(Color.white, fade),
                Arc(hit, a - PI / 2, .038f),
                Arc(hit, a, (strong ? .7f : .44f) * fade),
                Arc(hit, a + PI / 2, .038f)
            );
        }
    }
}
