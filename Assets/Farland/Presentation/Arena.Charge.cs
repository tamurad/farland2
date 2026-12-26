using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static Farland.Presentation.PanelArt;
using static UnityEngine.Mathf;

public sealed partial class Arena
{
    int charge;
    bool ready;
    float readyAt;
    float ReadyAge => Clock - readyAt;
    float Pulse => .5f + .5f * Cos(ReadyAge * 3.1f);
    internal bool SkillReady => !Active && ready;
    internal float ChargePower =>
        Active || charge == 0 ? 0
        : ready ? .83f + .17f * Pulse
        : charge == Duel.StrongBlowCharges ? .14f
        : .34f;
    internal float ChargeBloom => SkillReady ? 1 - SmoothStep(0, 1, ReadyAge / .72f) : 0;

    // The gems change on impact. The "ready" cue waits for the counter and player input.
    public int Charge
    {
        get => charge;
        set
        {
            charge = value;
            gauge.MarkDirtyRepaint();
        }
    }

    public void ShowSkill(Duel duel)
    {
        if (duel.Foe.Visit)
        {
            ready = false;
            Charge = 0;
            gauge.style.visibility = Visibility.Hidden;
            HideSkillPrompt();
            return;
        }
        bool learned = duel.HasSkills;
        Charge = duel.Finished || !learned ? 0 : duel.Charge;
        if (!ready && duel.SkillReady)
            readyAt = Clock;
        ready = duel.SkillReady;
        bool full = charge == Duel.StrongBlowCharges;
        gauge.style.visibility = duel.Finished || !learned ? Visibility.Hidden : Visibility.Visible;
        // Shown even before anything is learned, as a reminder that skills cost job points.
        strongBlow.style.display = DisplayStyle.Flex;
        gauge.EnableInClassList("charged", full);
        gauge.EnableInClassList("ready", ready);
        string skillName = duel.Career.HasJobSkills ? "スキル" : JobAbility.StrongBlow.Name;
        skillStatus.text =
            ready ? $"{skillName}　発動可能"
            : full ? $"{skillName}　MP不足"
            : "";
        strongBlow.EnableInClassList("charged", full);
        strongBlow.EnableInClassList("ready", ready);
        strongBlow.SetEnabled(ready || (duel.Career.HasJobSkills && learned && !duel.Finished));
        strongBlow.text =
            !learned ? $"{skillName}\n<size=24>未習得</size>"
            : duel.Career.HasJobSkills
                ? skillName
                    + "\n<size=24>"
                    + (
                        ready ? "技を選択"
                        : full ? "MP不足"
                        : $"あと{Duel.StrongBlowCharges - charge}ターン"
                    )
                    + "</size>"
            : skillName
                + (
                    full
                        ? $"\n<size=24>MP {duel.Player.StrongBlowCost}　残り{duel.Mana / duel.Player.StrongBlowCost}回</size>"
                        : ""
                );
    }

    public void HideSkillPrompt()
    {
        gauge.RemoveFromClassList("charged");
        gauge.RemoveFromClassList("ready");
        strongBlow.SetEnabled(false);
        strongBlow.RemoveFromClassList("ready");
    }

    static void Glint(Painter2D p, Vector2 at, float size, Color color)
    {
        var up = Vector2.up * size;
        var right = Vector2.right * size * .78f;
        Poly(p, color, at - up, at + right * .16f, at + up, at - right * .16f);
        Poly(p, color, at - right, at + up * .11f, at + right, at - up * .11f);
    }

    void DrawCharge(MeshGenerationContext ctx)
    {
        var p = ctx.painter2D;
        var r = ctx.visualElement.contentRect;
        var centre = r.center;
        bool full = !Active && charge == Duel.StrongBlowCharges;
        // The gauge shares its row with the auto and speed buttons, so stay inside it.
        float offset = full ? Min(164, centre.x - 40) : 24;
        var rim = SkillReady ? Hex(0xffedaf) : Gold;
        if (full)
        {
            // The two filled gems frame the status without displacing the danger preview.
            float h = r.height * .48f;
            var top = SkillReady ? Hex(0x115179, .99f) : Hex(0x43263e, .98f);
            var bottom = Hex(0x07132c, .98f);
            Quad(ctx, new Rect(centre.x - offset, centre.y - h, offset * 2, h * 2), top, bottom);
            for (int s = -1; s <= 1; s += 2)
            {
                var edge = centre + Vector2.up * (s * h);
                Poly(
                    p,
                    rim,
                    edge + Vector2.left * offset,
                    edge + Vector2.up * 1.4f,
                    edge + Vector2.right * offset,
                    edge - Vector2.up * 1.4f
                );
            }
        }

        // While charging, one gem per required attack sits in a row. When full,
        // two large gems frame the status text instead.
        int gems = full ? 2 : Duel.StrongBlowCharges;
        float spacing = full ? offset * 2 : 48;
        float first = -spacing * (gems - 1) / 2;
        for (int i = 0; i < gems; i++)
        {
            float x = first + spacing * i;
            float s = Sign(x);
            var gem = centre + new Vector2(x, 0);
            void Diamond(float size, Color color) =>
                Poly(
                    p,
                    color,
                    gem + new Vector2(0, -size),
                    gem + new Vector2(.77f * size, 0),
                    gem + new Vector2(0, size),
                    gem + new Vector2(-.77f * size, 0)
                );
            if (full)
            {
                float h = r.height * .48f;
                Poly(
                    p,
                    Hex(0x0d2442, .98f),
                    gem + Vector2.up * h,
                    gem + new Vector2(s * Min(70, centre.x - offset), 0),
                    gem - Vector2.up * h
                );
                if (SkillReady)
                    Halo(ctx, gem, Fade(Blue, .58f + .24f * Pulse), 59);
            }
            float scale = full ? 1.36f : 1;
            Diamond(18 * scale, rim);
            Diamond(15 * scale, Hex(0x101628));
            if (full || i < charge)
            {
                bool shortOfMana = full && !ready;
                Diamond(12 * scale, shortOfMana ? Hex(0x987691) : Blue);
                Poly(
                    p,
                    Color.white,
                    gem + new Vector2(0, -11) * scale,
                    gem,
                    gem + new Vector2(-9, 0) * scale
                );
                Poly(
                    p,
                    shortOfMana ? Hex(0x594061) : Hex(0x2576ce),
                    gem,
                    gem + new Vector2(0, 12) * scale,
                    gem + new Vector2(9, 0) * scale
                );
                if (SkillReady)
                    Glint(p, gem, 9 + 8 * Pulse, Color.white);
            }
            // Only the outer gems carry the wings toward the gauge edges.
            if (i != 0 && i != gems - 1)
                continue;
            float reach = Min(centre.x - 8, 181) - Abs(x);
            Vector2 At(float dx, float y) => gem + new Vector2(s * dx, y);
            if (reach > 30)
                Poly(p, rim, At(26, -1.5f), At(reach, 0), At(26, 1.5f));
            Poly(p, rim, At(24, 0), At(36, -5), At(Min(55, Max(37, reach)), 0), At(36, 5));
        }
    }

    void DrawSkillButton(MeshGenerationContext ctx)
    {
        if (!SkillReady)
            return;
        var r = ctx.visualElement.localBound;
        var p = ctx.painter2D;
        float w = r.width,
            h = r.height;
        var light = Hex(0xfff7cb, .19f);
        Quad(ctx, new Rect(3, 3, w - 6, h - 6), light, Hex(0xed871b, .10f));
        var brass = Hex(0xad6022);
        for (int s = 0; s < 2; s++)
        {
            float x = s == 0 ? 8 : w - 8;
            Poly(p, brass, new(x, 6), new(x + 2, h / 2), new(x, h - 6), new(x - 2, h / 2));
            float y = s == 0 ? 2 : h - 2;
            var point = new Vector2(Lerp(7, w - 7, s == 0 ? Pulse : 1 - Pulse), y);
            Halo(ctx, point, Fade(Gold, .95f), 33);
            Glint(p, point, 13 + 6 * ChargeBloom, Color.white);
        }
    }

    // Project particles from the same rig as the equipment, even as the camera sways.
    void DrawAura(MeshGenerationContext ctx)
    {
        var p = ctx.painter2D;
        var size = contentRect.size;
        bool charged = SkillReady;
        var foot = stage.PlayerFeet;
        float scale = (stage.Project(foot, size).y - PlayerHead.y) / 1.78f;
        float power = ChargePower;
        float bloom = ChargeBloom;
        var tip = stage.Project(stage.PlayerWeaponTip, size);
        Halo(ctx, tip, Fade(Blue, .64f * power), scale * (.23f + .17f * bloom));
        if (charged)
        {
            Halo(ctx, tip, Fade(Color.white, .79f), .11f * scale);
            Glint(p, tip, scale * (.125f + .056f * Pulse + .11f * bloom), Color.white);
        }
        for (int i = 0; i < (charged ? 24 : 9); i++)
        {
            float life = Repeat(Clock * (.45f + i % 5 * .073f) + i * .618f, 1);
            float angle = i * 2.4f + life * 1.43f;
            float radius = (.51f + .11f * Sin(4.3f * i)) * (1 + .26f * life);
            float y = life * (charged ? 1.85f : 1.16f);
            var local = new Vector3(Cos(angle) * radius, y, Sin(angle) * radius);
            // On the far side, leave the face and the middle of the body clear.
            if (local.z > 0 && Abs(local.x) < .38f)
                continue;
            var at = stage.Project(foot + local, size);
            float alpha = Sin(PI * life) * power;
            var tint = i % 3 == 0 && charged ? Gold : Blue;
            Halo(ctx, at, Fade(tint, alpha * .7f), scale * .1f);
            float ray = (.034f + .027f * (i % 4)) * scale * alpha;
            Glint(p, at, ray, Fade(Color.white, Clamp01(alpha * 1.6f)));
            var tail = new Vector2(Sin(angle) * .054f, .24f) * scale * alpha;
            var side = new Vector2(tail.y, -tail.x) * .05f;
            Poly(p, Fade(tint, .96f * alpha), at - side, at + tail, at + side);
        }
    }
}
