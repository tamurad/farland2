using Farland.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Farland.Presentation
{
    // A perspective camera with two hand-drawn actors on the projected battlefield.
    internal sealed class BattleStage
    {
        readonly Camera camera;
        readonly Transform scene,
            vista,
            seal;
        readonly Mesh sky;
        readonly Material chargeLight;
        readonly Knight blue,
            red;
        readonly FieldStage field;
        CharacterDefinition player;
        readonly CharacterDefinition opponent;
        public Opponent Foe { get; private set; }
        public bool Mirror => Foe?.Mechanic == "mirror";
        public MonsterArt Monster { get; private set; }
        public bool MonsterAttack { get; private set; }
        public bool Casting { get; private set; }

        public void SetPlayer(CharacterDefinition actor)
        {
            player = actor;
            blue.Bind(actor);
        }

        public void Equip(WeaponKind left, WeaponKind right)
        {
            blue.Weapon = left;
            red.Weapon = Mirror ? left : Foe?.Mechanic == "legacy" ? WeaponKind.Sword : right;
        }

        public BattleStage(Camera camera, CharacterDefinition hero, CharacterDefinition rival)
        {
            this.camera = camera;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 48;
            camera.allowHDR = false;
            scene = new GameObject("Haarlen").transform;
            sky = new Mesh
            {
                vertices = new Vector3[] { new(0, 0), new(1, 0), new(1, 1), new(0, 1) },
                uv = new Vector2[] { new(0, 0), new(1, 0), new(1, 1), new(0, 1) },
                triangles = new[] { 0, 2, 1, 0, 3, 2 },
            };
            field = new FieldStage(scene, camera, sky);
            vista = Place("Landscape", sky, field.Sky);
            chargeLight = new Material(Resources.Load<Shader>("Charge"));
            seal = Place("Star seal", sky, chargeLight);
            seal.localRotation = Quaternion.Euler(90, 0, 0);
            seal.gameObject.SetActive(false);
            player = hero;
            opponent = rival;
            blue = new Knight(scene, false, hero);
            red = new Knight(scene, true, rival);
        }

        Transform Place(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(scene, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go.transform;
        }

        public void SetVisible(bool visible) => scene.gameObject.SetActive(visible);

        public EncounterScenery Scenery { get; private set; }

        public void Encounter(FieldLayout map, Opponent foe, int seed, EncounterCard card)
        {
            Foe = foe;
            Scenery = EncounterScenery.ForBattle(map, foe);
            bool humanoid = foe.Kind == Species.Pursuer || foe.Mechanic is "mirror" or "class" or "legacy";
            // Peaceful visits are illustrated vignettes, with no floor for battle sprites.
            blue.SetVisible(!foe.Visit);
            blue.Daylight(true);
            blue.Appearance(foe.Mechanic == "white" ? 1 : 0);
            red.Bind(Mirror ? player : opponent);
            red.Daylight(true);
            red.Appearance(Mirror ? 2 : 0);
            red.SetVisible(humanoid && !foe.Visit);
            field.Enter(map, foe, seed, humanoid, card, Scenery);
            Monster = field.Art;
        }

        public void Dispose()
        {
            field?.Dispose();
            blue.Dispose();
            red.Dispose();
            if (scene)
                Object.Destroy(scene.gameObject);
            Object.Destroy(sky);
            Object.Destroy(chargeLight);
        }

        public Vector2 Project(Vector3 world, Vector2 viewport)
        {
            var p = camera.WorldToViewportPoint(world);
            return new Vector2(p.x * viewport.x, (1 - p.y) * viewport.y);
        }

        public Vector3 HitPoint { get; private set; }
        public Vector3 WeaponOrigin { get; private set; }
        public Vector3 Defender { get; private set; }
        public Vector3 LaunchPoint { get; private set; }
        public Vector3 PlayerFeet { get; private set; }
        public Vector3 RivalFeet { get; private set; }
        public Vector3 PlayerWeaponTip => blue.WeaponTip;

        void ShowCharge(Arena a)
        {
            float power = a.ChargePower;
            blue.Charge(power);
            if (seal.gameObject.activeSelf != (power > 0))
                seal.gameObject.SetActive(power > 0);
            if (power <= 0)
                return;
            float radius = a.SkillReady ? 1.07f - .22f * a.ChargeBloom : .77f;
            seal.localPosition = PlayerFeet + new Vector3(-radius, .012f, -radius);
            seal.localScale = new Vector3(2 * radius, 2 * radius, 1);
            chargeLight.SetVector(
                "_Glow",
                new Vector4(a.Clock, power, a.ChargeBloom, a.SkillReady ? 1 : 0)
            );
        }

        static float Smooth(float t) => SmoothStep(0, 1, t);

        public WeaponKind AttackWeapon { get; private set; }

        static Pose Ready(WeaponKind weapon, float phase)
        {
            float cycle = .5f - .5f * Cos(phase);
            return weapon switch
            {
                WeaponKind.Knife => cycle < .5f ? Pose.Low : Pose.Ready3,
                WeaponKind.Hammer => cycle < .6f ? Pose.Guard : Pose.Ready1,
                WeaponKind.Spear => cycle < .55f ? Pose.Ready3 : Pose.Ready2,
                WeaponKind.Staff => cycle < .6f ? Pose.Ready0 : Pose.Ready1,
                _ => Pose.Ready0 + FloorToInt(3.92f * cycle),
            };
        }

        static Pose AttackPose(WeaponKind weapon, float t, bool casting)
        {
            if (t < -.68f || t >= .62f)
                return Pose.Guard;
            switch (weapon)
            {
                case WeaponKind.Knife:
                    if (t < -.17f)
                        return Pose.Low;
                    if (t < -0.04f)
                        return Pose.Dash;
                    if (t < .055f)
                        return Pose.Thrust;
                    if (t < .15f)
                        return Pose.Slash;
                    return t < .31f ? Pose.Evade : Pose.Low;
                case WeaponKind.Hammer:
                    if (t < -.38f)
                        return Pose.Low;
                    if (t < -.066f)
                        return Pose.Raise;
                    if (t < -.012f)
                        return Pose.Thrust;
                    if (t < .29f)
                        return Pose.Slash;
                    return Pose.Low;
                case WeaponKind.Spear:
                    if (t < -.12f)
                        return Pose.Low;
                    if (t < .19f)
                        return Pose.Thrust;
                    return t < .38f ? Pose.Low : Pose.Ready3;
                case WeaponKind.Staff when !casting:
                    if (t < -.37f)
                        return Pose.Low;
                    if (t < -.175f)
                        return Pose.Raise;
                    if (t < -.076f)
                        return Pose.Guard;
                    if (t < .115f)
                        return Pose.Thrust;
                    if (t < .245f)
                        return Pose.Slash;
                    return t < .4f ? Pose.Low : Pose.Ready3;
                case WeaponKind.Staff:
                    if (t < -.34f)
                        return Pose.Guard;
                    if (t < -.22f)
                        return Pose.Raise;
                    if (t < .14f)
                        return Pose.Thrust;
                    return t < .35f ? Pose.Low : Pose.Guard;
            }
            if (t < -.68f)
                return Pose.Guard;
            if (t < -.43f)
                return Pose.Low;
            if (t < -.24f)
                return Pose.Raise;
            if (t < -.057f)
                return Pose.Dash;
            if (t < .085f)
                return Pose.Thrust;
            if (t < .285f)
                return Pose.Slash;
            if (t < .47f)
                return Pose.Evade;
            if (t < .62f)
                return Pose.Low;
            return Pose.Guard;
        }

        public void Render(Arena a)
        {
            float time = a.Clock,
                t = a.Motion;
            bool heavy = a.Heavy || (a.Active && a.Action.IsDoubleBlow);
            int dir = a.Direction;
            float aspect = camera.aspect;
            // Stand about a quarter of the viewport to each side of centre.
            // The lunge ends at home - reach, so weapon contact stays fixed.
            float span = Max(5.85f, 4.28f / aspect) * 1.1f;
            float home = Min(2.48f, span * aspect * .24f);
            float close = Smooth((t + .32f) / .35f) * (1 - Smooth((t - .18f) / .49f));
            float advance = Smooth((t + .26f) / .25f) - Smooth((t - .24f) / .31f);
            float retreat = Smooth((t + .46f) / .17f) * (1 - Smooth((t + .26f) / .18f));
            float jump = Sin(PI * Clamp01((t - .247f) / .27f));
            float recoil = a.Miss
                ? Smooth((t + .25f) / .25f) * (1 - Smooth((t - .14f) / .28f))
                : Smooth(t / .092f) * (1 - Smooth((t - .2f) / .3f));
            float reach = a.Miss ? 1.61f : 1.25f;
            var attacker = dir == 1 ? blue : red;
            MonsterAttack = Monster != null && dir < 0;
            Casting =
                heavy
                && (MonsterAttack && Monster.Casts || dir == 1 && a.Action.Skill?.Magic == true);
            AttackWeapon =
                Casting ? WeaponKind.Staff
                : MonsterAttack ? WeaponKind.Sword
                : attacker.Weapon;
            switch (AttackWeapon)
            {
                case WeaponKind.Knife:
                    advance = Smooth((t + .16f) / .15f) - Smooth((t - .09f) / .23f);
                    reach -= .24f;
                    jump = Sin(PI * Clamp01((t - .1f) / .21f));
                    break;
                case WeaponKind.Hammer:
                    advance = Smooth((t + .36f) / .36f) - Smooth((t - .29f) / .31f);
                    jump = 4.3f * Sin(PI * Clamp01((t + .35f) / .35f));
                    reach -= .16f;
                    break;
                case WeaponKind.Spear:
                    advance = Smooth((t + .145f) / .145f) - Smooth((t - .16f) / .27f);
                    retreat *= 2;
                    reach += .38f;
                    jump = 0;
                    break;
                case WeaponKind.Staff when !Casting:
                    // Step in, strike with the head of the staff, then follow through.
                    advance = Smooth((t + .245f) / .245f) - Smooth((t - .145f) / .355f);
                    retreat *= heavy ? 1.8f : 1.35f;
                    reach += .16f;
                    jump = (heavy ? 1.05f : .62f) * Sin(PI * Clamp01((t + .26f) / .26f));
                    break;
                case WeaponKind.Staff:
                    advance = 0;
                    jump = 0;
                    retreat = 0;
                    close *= .26f;
                    break;
            }
            // Stay in reach after the first impact. Pull back just enough to
            // wind up the second swing without resetting the dolly or jumping home.
            if (a.Active && a.Action.IsDoubleBlow)
            {
                if (a.Action.Trigger == Trigger.DoubleBlow && t >= 0)
                {
                    advance = close = 1;
                    retreat = jump = 0;
                }
                else if (a.Action.Trigger == Trigger.DoubleBlowFinish && t < 0)
                {
                    float windup = Clamp01(a.Time / a.Contact);
                    advance = 1 - .09f * Sin(PI * windup);
                    recoil = 1 - Smooth(windup);
                    close = 1;
                    retreat = jump = 0;
                }
            }
            if (MonsterAttack && !Casting)
            {
                reach = .28f + Monster.Width * .39f + (a.Miss ? .50f : 0);
                advance = Smooth((t + .23f) / .23f) - Smooth((t - .13f) / .35f);
                retreat *= 1.9f;
            }
            bool stationary = a.Active && (a.Action.Self || a.Action.Passive);
            if (stationary)
            {
                advance = retreat = jump = recoil = 0;
                close *= a.Action.Self ? .37f : .08f;
            }
            // Land a descending strike on small targets using the planted slash frame.
            bool lowTarget = !stationary && dir == 1 && Monster != null && Monster.Aim < .79f;
            bool lowStrike = lowTarget && AttackWeapon is WeaponKind.Sword or WeaponKind.Knife;
            bool airHammer =
                dir == 1 && Monster != null && Monster.Flying && AttackWeapon == WeaponKind.Hammer;
            if (lowStrike && !a.Miss)
                reach -= .28f;
            if (lowTarget && AttackWeapon == WeaponKind.Staff && !Casting)
                reach -= .19f;
            if (airHammer)
                reach += .16f;
            float attackerX = Lerp(-home, home - reach, advance) - retreat * .075f;
            if (a.Parried)
                recoil *= .17f;
            float victimX = home + recoil * (a.Miss ? .54f : .23f);
            float altitude = .11f * jump;
            if (MonsterAttack)
            {
                float flight = Clamp01((t + .23f) / .68f);
                altitude = Casting ? 0 : Monster.Leap * 4 * flight * (1 - flight);
            }
            Vector3 from = new(
                dir * attackerX,
                altitude,
                -dir * .065f * (1 - advance) - .12f * advance
            );
            Vector3 to = new(dir * victimX, a.Miss ? .38f * recoil : 0, dir * .065f);
            Pose attack = AttackPose(AttackWeapon, t, Casting);
            Pose defend = Pose.Guard;
            if (a.Parried && t > -.19f && t < .36f)
                defend = Pose.Guard;
            else if (a.Miss && t > -.19f && t < .32f)
                defend = Pose.Evade;
            else if (t >= 0 && t < .28f && !a.Miss)
                defend = Pose.Hurt;
            else if (t > .28f && t < .49f)
                defend = Pose.Low;
            if (a.Active && a.Action.DefeatsTarget && t >= .24f)
                defend = Pose.Fallen;

            Vector3 p1 = dir == 1 ? from : to;
            Vector3 p2 = dir == 1 ? to : from;
            float flash = a.Parried ? 0 : a.Impact * (heavy ? .75f : .52f);
            Pose left = dir == 1 ? attack : defend,
                right = dir == 1 ? defend : attack;
            if (!a.Active)
            {
                // The boots remain planted while the cape, head and sword change in each cel.
                left = Ready(blue.Weapon, time * 2.56f);
                right = Ready(red.Weapon, time * 2.18f + .6f);
            }
            if (!a.HeroAlive || !a.RivalAlive)
            {
                left = a.HeroAlive ? Pose.Low : Pose.Fallen;
                right = a.RivalAlive ? Pose.Low : Pose.Fallen;
            }
            if (lowStrike && t >= -.012f && t < .14f)
                left = Pose.Slash;
            // The head connects with a flying enemy before the hammer follows through.
            if (airHammer && t >= -.066f && t < .09f)
                left = Pose.Thrust;
            if (stationary)
            {
                left =
                    a.Action.Passive ? Ready(blue.Weapon, time * 2.56f)
                    : a.Action.Skill?.Move == Move.Guard ? Pose.Guard
                    : t < -.34f || t > .32f ? Pose.Guard
                    : Pose.Raise;
                if (a.Action.Self)
                    right = Ready(red.Weapon, time * 2.18f + .6f);
            }
            if (a.EscapeProgress > 0)
            {
                float step = a.EscapeProgress;
                p1.x -= Smooth(step) * (span * aspect * .5f + 1.5f - home);
                p1.y += .4f * Sin(PI * step);
                left = step < .12f ? Pose.Low : Pose.Evade;
            }
            if (Foe?.Mechanic == "still")
                p2 = new Vector3(home, 0, .065f);
            PlayerFeet = p1;
            RivalFeet = p2;
            ShowCharge(a);
            blue.Show(left, p1, dir == 1 ? 0 : flash, dir == 1, lowTarget && !Casting);
            if (Monster == null)
                red.Show(right, p2, dir == 1 ? flash : 0, dir == -1);

            // Dolly in on the blade, not on the midpoint of both starting positions.
            float sway = Sin(time * .52f);
            float orbit = -3f + 1.75f * sway + dir * close * (heavy ? 10.5f : 6f);
            float pitch = 14f + .65f * Cos(time * .46f) - close * (heavy ? 6 : 3);
            var rotation = Quaternion.Euler(pitch, orbit, 0);
            float distance =
                6.5f
                - close
                    * (
                        a.Miss ? .21f
                        : heavy ? 1.54f
                        : 1.21f
                    );
            float centre = (attackerX + victimX) * .5f;
            var target = new Vector3(dir * close * centre, Lerp(span * .176f, 1.02f, close), 0);
            float shake = a.Impact * (heavy ? .082f : .039f);
            target += new Vector3(Sin(a.Elapsed * 171), Cos(a.Elapsed * 118), 0) * shake;
            camera.fieldOfView = 2 * Rad2Deg * Atan(span / 13);
            camera.transform.SetPositionAndRotation(
                target - rotation * Vector3.forward * distance,
                rotation
            );

            // Leave space for the arrival ribbon and the crown above the antlers.
            if (a.Introducing && a.contentRect.height > 0 && a.ArrivalMinY > 0)
            {
                float crest = Monster.Foe.Kind == Species.Mimic ? 2.43f : 2.45f;
                float top = Project(p2 + Vector3.up * crest, a.contentRect.size).y;
                float offset = Clamp((a.ArrivalMinY - top) / a.contentRect.height, 0, .095f);
                camera.transform.position += camera.transform.up * (offset * span * a.ArrivalPower);
            }

            // Keep both result panels clear of the portraits and actors on short screens.
            if (a.RewardTime >= 0 && a.contentRect.height > 0)
            {
                float gap = a.RewardMinY - a.RivalHead.y;
                if (a.PromotionTime >= 0)
                    gap = Max(gap, a.PromotionMinY - a.PlayerHead.y);
                if (gap > 0)
                    camera.transform.position +=
                        camera.transform.up * (gap * span / a.contentRect.height);
            }

            // At this depth translation has little effect. Rotation still shifts the skyline.
            const float z = 34;
            float h = span * z / 6.5f;
            vista.SetPositionAndRotation(
                camera.transform.TransformPoint(new Vector3(-.5f * h * aspect, -.5f * h, z)),
                rotation
            );
            vista.localScale = new Vector3(h * aspect, h, 1);
            field.Render(a, p1, p2, close);
            Defender = to;
            if (dir == 1 && Monster != null)
                Defender += Vector3.up * (Monster.Height + Monster.Hover - 1.64f);
            LaunchPoint = new Vector3(-dir * (home + .38f), 0, -dir * .065f);
            float hitY = dir == 1 && Monster != null ? Monster.Aim : 1.06f;
            HitPoint =
                AttackWeapon == WeaponKind.Hammer && !a.Miss && !airHammer
                    ? new Vector3(dir * (home - .23f), .37f, -.07f)
                    : new Vector3(dir * (home - .045f), hitY, -.07f);
            WeaponOrigin = MonsterAttack
                ? from + new Vector3(-Monster.Width * .38f, Monster.Aim, 0)
                : AttackWeapon switch
                {
                    WeaponKind.Staff when Casting => attacker.WeaponTip,
                    WeaponKind.Sword => new Vector3(
                        from.x + dir * (lowStrike ? .36f : .61f),
                        lowStrike ? .73f : 1.044f,
                        from.z
                    ),
                    _ => attacker.WeaponPoint(0),
                };
        }
    }
}
