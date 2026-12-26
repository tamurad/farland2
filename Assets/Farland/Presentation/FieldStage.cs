using Farland.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Farland.Presentation
{
    // A single opponent is rolled when entering the field. Reuse these renderers on a streak.
    internal sealed class FieldStage
    {
        readonly Transform root,
            sprite,
            heroShadow,
            monsterShadow;
        readonly Material paint,
            heroShade,
            monsterShade;
        readonly Mesh quad;
        readonly Camera camera;
        float horizon,
            appearance,
            arrivalTime;
        string mechanic;
        bool actor;
        EncounterScenery location;
        Transform[] stack;
        public MonsterArt Art { get; private set; }
        public readonly Material Sky;

        public FieldStage(Transform parent, Camera camera, Mesh quad)
        {
            this.camera = camera;
            this.quad = quad;
            root = new GameObject("Field").transform;
            root.SetParent(parent, false);
            Sky = new Material(Resources.Load<Shader>("Grassland"));
            var shader = Resources.Load<Shader>("Monster");
            paint = new Material(shader);
            heroShade = new Material(shader);
            monsterShade = new Material(shader);
            heroShade.SetShaderPassEnabled("FieldShadow", false);
            monsterShade.SetShaderPassEnabled("FieldShadow", false);
            heroShadow = Plane("Player shadow", heroShade, -1);
            monsterShadow = Plane("Monster shadow", monsterShade, -1);
            sprite = Plane("Monster", paint, 1);
        }

        Transform Plane(string name, Material mat, int order)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.GetComponent<MeshFilter>().sharedMesh = quad;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = order;
            return go.transform;
        }

        public void Enter(
            FieldLayout field,
            Opponent foe,
            int seed,
            bool humanoid,
            EncounterCard card,
            EncounterScenery scenery
        )
        {
            root.gameObject.SetActive(true);
            mechanic = foe.Mechanic;
            actor = humanoid;
            appearance =
                mechanic == "white" ? 2
                : card?.gilded == true || mechanic == "armor" ? 1
                : 0;
            arrivalTime = -1;
            bool visible = !actor && !foe.Visit && mechanic != "mist";
            heroShadow.gameObject.SetActive(!foe.Visit);
            sprite.gameObject.SetActive(visible);
            monsterShadow.gameObject.SetActive(!foe.Visit && (actor || visible));
            if (mechanic == "stack" && stack == null)
            {
                stack = new Transform[9];
                for (int i = 0; i < stack.Length; i++)
                    stack[i] = Plane("Guardian " + (i + 2), paint, 1);
            }
            if (stack != null)
                foreach (var cel in stack)
                    cel.gameObject.SetActive(mechanic == "stack");
            Sky.SetVector(
                "_Scene",
                new Vector4(
                    mechanic == "reverse" ? 1 : 0,
                    mechanic == "white" ? 1 : 0,
                    mechanic == "mist" ? 1 : 0,
                    mechanic == "still" ? 1 : 0
                )
            );
            // Always reset the light when a streak returns to normal terrain.
            Sky.SetVector(
                "_Atmosphere",
                new Vector4(
                    card?.Night == true ? 1 : 0,
                    card?.Water == true ? 1 : 0,
                    foe.Site is "desert" or "dragon" or "palace" or "forge" ? 1 : 0,
                    foe.Site is "abyss" or "arena" ? 1 : 0
                )
            );
            Sky.mainTexture = field.scenery;
            Sky.SetTexture("_PlaceArt", scenery.Atlas);
            location = scenery;
            var region = scenery.Region;
            Sky.SetVector(
                "_PlaceRect",
                scenery.Atlas
                    ? new Vector4(region.x, 1 - region.y, region.width, -region.height)
                    : Vector4.zero
            );
            Sky.SetFloat("_Underground", field.underground ? 1f : 0f);
            // Vary the section of the panorama independently of the species.
            horizon = scenery.Atlas ? .5f : .07f + .86f * (seed % 101) / 100f;
            if (actor)
            {
                Art = null;
                return;
            }
            if (Art?.Foe.Kind == foe.Kind)
                return;
            Art = MonsterArt.Load(foe.Kind);
            paint.mainTexture = Art.Atlas;
        }

        public void Dispose()
        {
            Object.Destroy(paint);
            Object.Destroy(heroShade);
            Object.Destroy(monsterShade);
            Object.Destroy(Sky);
        }

        void Ground(Transform plane, Material mat, Vector3 point, float width, float opacity = 1)
        {
            var size = new Vector3(width, width * .28f, 1);
            var floor = new Vector3(point.x, 0, point.z);
            var rotation = camera.transform.rotation;
            plane.SetPositionAndRotation(
                floor - rotation * new Vector3(width * .5f, size.y * .5f, 0),
                rotation
            );
            plane.localScale = size;
            mat.SetVector("_Paint", new Vector4(0, opacity / (1 + point.y * 2.1f), 1, 0));
        }

        void RenderMonster(Arena arena, Vector3 monster)
        {
            if (arrivalTime < 0)
                arrivalTime = arena.Clock;
            float t = arena.Motion;
            bool attacking = arena.Direction < 0;
            bool defeated =
                !arena.RivalAlive
                || (arena.Active && !attacking && arena.Action.DefeatsTarget && t > .16f);
            float lift = Art.FloatHeight(arena.Clock);
            int pose = Art.Idle(arena.Clock);
            float opacity = 1;
            if (arena.Introducing)
            {
                float when = arena.ArrivalTime;
                if (Art.Foe.Kind == Species.Mimic)
                {
                    pose = when < Arena.ChestOpen ? 1 : 0;
                    float f = Clamp01((when - Arena.ChestOpen) / .54f);
                    lift = .29f * 4 * f * (1 - f);
                    if (pose == 1)
                        monster.x += .028f * Sin(when * 58);
                }
                else
                {
                    float f = SmoothStep(0, 1, when / .58f);
                    opacity = SmoothStep(0, 1, when / .44f);
                    pose =
                        when < .50f ? 2
                        : when < .83f ? 1
                        : 0;
                    monster.x += .42f * (1 - f);
                    lift = .36f * (1 - f);
                }
            }
            // Let the ghost vanish completely before a different one glides in.
            if (arena.Reinforcing)
            {
                float entering = SmoothStep(0, 1, arena.Elapsed / .52f);
                opacity = entering;
                monster.x += .65f * (1 - entering);
                lift += .23f * (1 - entering);
            }
            else if (arena.Active && !arena.Action.Self)
            {
                lift = Art.Hover;
                if (attacking)
                    pose =
                        t < -.38f || t > .43f ? 0
                        : t < -.16f || t > .215f ? 1
                        : 2;
                else if (!arena.Miss && t >= 0 && t < .31f)
                    pose = 3;
                else if (arena.Miss && t > -.25f && t < .32f)
                    pose = 1;
            }
            if (defeated)
            {
                pose = 3;
                lift = 0;
                opacity =
                    mechanic == "waves"
                        ? arena.RivalAlive
                            ? 1 - SmoothStep(0, 1, (t - .16f) / .5f)
                            : 0
                        : .46f;
            }
            if (mechanic == "still" && !defeated)
            {
                pose = 0;
                lift = Art.Hover;
            }
            monster.y += lift;
            var frame = Art.Frame(pose);
            paint.mainTextureScale = frame.size;
            paint.mainTextureOffset = new Vector2(frame.x, 1 - frame.yMax);
            paint.SetVector(
                "_Paint",
                new Vector4(attacking ? 0 : arena.Impact * .78f, opacity, 0, appearance)
            );
            var size = Art.Size(pose);
            if (mechanic == "giant")
            {
                float rising = SmoothStep(0, 1, (arena.Clock - arrivalTime) * .85f);
                size *= Lerp(.55f, 1.36f, rising);
                size.y *= Lerp(.4f, 1, rising);
            }
            if (mechanic == "stack")
            {
                size *= .37f;
                int index = 0;
                for (int row = 0; row < 4; row++)
                for (int col = 0; col < 4 - row; col++)
                {
                    Transform cel = index == 0 ? sprite : stack[index - 1];
                    float x = (col - (3 - row) * .5f) * size.x * .86f;
                    float y = row * size.y * (defeated ? .15f : .86f);
                    cel.localPosition =
                        monster + new Vector3(x - size.x * .5f, y - .015f, -.01f * row);
                    cel.localScale = new Vector3(size.x, size.y, 1);
                    index++;
                }
            }
            else
            {
                sprite.localPosition = monster - new Vector3(size.x * .5f, Art.GroundInset(pose), 0);
                sprite.localScale = new Vector3(size.x, size.y, 1);
            }
            Ground(
                monsterShadow,
                monsterShade,
                monster,
                Art.Width * 1.48f,
                mechanic == "waves" ? opacity : 1
            );
        }

        public void Render(Arena arena, Vector3 hero, Vector3 monster, float zoom)
        {
            if (actor)
                Ground(monsterShadow, monsterShade, monster, 1.83f);
            else
                RenderMonster(arena, monster);
            Ground(heroShadow, heroShade, hero, 1.83f);

            // Keep the road under both feet while the battle camera moves.
            float height = .985f - .155f * zoom;
            float width = Min(
                1,
                height * camera.aspect * Sky.mainTexture.height / Sky.mainTexture.width
            );
            var centre = camera.WorldToViewportPoint(Vector3.zero);
            float windowX = Clamp(horizon - width * .5f + (.5f - centre.x) * .16f, 0, 1 - width);
            float windowY = Clamp(.635f - height * (1 - centre.y), 0, 1 - height);
            if (location.Atlas && location.Feet == 0)
            {
                // Crop the square painting to the camera without stretching it. Its focal point
                // sits between the two fighters, just above their heads.
                height = Min(2.18f, .985f / camera.aspect) * (1 - .14f * zoom);
                width = height * camera.aspect;
                windowX = Clamp((1 - width) * .5f + (.5f - centre.x) * .12f, 0, 1 - width);
                windowY = .39f - height * (.84f - centre.y);
            }
            Sky.SetVector("_Window", new Vector4(windowX, windowY, width, height));
            // Project the painted floor onto y=0 at the same scale as the swinging camera.
            Vector4 stage = Vector4.zero;
            if (location.Feet > 0)
            {
                float span = 13 * Tan(camera.fieldOfView * Deg2Rad * .5f);
                // Frame the landmark above the duel without reflecting the top of the
                // painting into the visible band on extra-tall phones.
                float heightLimit = location.Atlas == Sky.mainTexture
                    ? 1.83f * Clamp(camera.aspect / .56f, .70f, 1f)
                    : 1.83f;
                float scale = Min(heightLimit / location.Aspect, .84f / camera.aspect) / span;
                stage = new Vector4(scale, scale * location.Aspect, location.Feet, 0);
            }
            Sky.SetVector("_Stage", stage);
            Sky.SetVector(
                "_Light",
                new Vector4(
                    mechanic == "still" ? 0 : arena.Clock,
                    zoom,
                    arena.ArrivalPower,
                    Art?.Foe.Kind == Species.Mimic ? 1 : 0
                )
            );
        }
    }
}
