using UnityEngine;
using static UnityEngine.Mathf;

namespace Farland.Presentation
{
    // The panorama, storefronts and characters share a top-left, normalized map coordinate system.
    internal sealed class TownStage
    {
        readonly Camera camera;
        readonly TownLayout layout;
        public TownPeriod Period { get; private set; }
        public Texture2D Scenery { get; private set; }
        float lightBlend;
        readonly Transform root = new GameObject("Town").transform;
        readonly Material view = new Material(Resources.Load<Shader>("Square"));
        readonly Transform backdrop;
        readonly Actor[] actors;
        readonly Mesh quad;
        readonly float aspect;
        Rect window;
        float pan = .5f,
            clock;
        public bool CanPan => window.width < 1;

        sealed class Actor
        {
            public readonly TownLayout.Resident resident;
            public readonly Material paint;
            public readonly Transform transform;
            public readonly TownIdle idle;
            int gesture,
                key = -1;
            float remaining;

            public Actor(TownLayout.Resident resident, Transform transform, Material paint)
            {
                this.resident = resident;
                this.transform = transform;
                this.paint = paint;
                paint.mainTexture = resident.poses;
                idle = new TownIdle(resident, paint);
                transform.GetComponent<MeshFilter>().sharedMesh = idle.mesh;
                remaining = resident.initialDelay;
                Pose(0);
            }

            void Pose(int frame)
            {
                // Only the atlas UV changes. The seat, soles and tap target remain fixed.
                var uv = resident.FrameUV(frame);
                paint.mainTextureScale = uv.size;
                paint.mainTextureOffset = uv.position;
            }

            public void Animate(float time, float dt)
            {
                remaining -= dt;
                if (remaining <= 0 && resident.gestures.Length > 0)
                    NextPose();
                idle.Animate(time, dt, paint, key < 0);
            }

            void NextPose()
            {
                var sequence = resident.gestures[gesture].sequence;
                if (++key < sequence.Length)
                {
                    Pose(sequence[key].frame);
                    remaining += sequence[key].seconds;
                }
                else
                {
                    Pose(0);
                    key = -1;
                    gesture = (gesture + 1) % resident.gestures.Length;
                    remaining += 6.5f + PingPong(gesture * 2.31f + resident.initialDelay, 4);
                }
            }
        }

        public TownStage(Camera camera, TownLayout layout, TownPeriod period)
        {
            this.camera = camera;
            this.layout = layout;
            aspect = (float)layout.scenery.width / layout.scenery.height;
            root.name = layout.name + " Square";
            pan = layout.initialPan;
            view.SetVector(
                "_Fountain",
                new Vector4(
                    layout.fountain.x,
                    layout.fountain.y,
                    layout.fountainRadius,
                    layout.floatingFlowers ? 1 : 0
                )
            );
            quad = new Mesh
            {
                name = "Town plane",
                vertices = new Vector3[] { new(-.5f, 0), new(.5f, 0), new(.5f, 1), new(-.5f, 1) },
                uv = new Vector2[] { new(0, 0), new(1, 0), new(1, 1), new(0, 1) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            backdrop = Plane("Village", view);
            actors = new Actor[layout.residents.Length];
            var shader = Resources.Load<Shader>("Villager");
            for (int i = 0; i < actors.Length; i++)
            {
                var resident = layout.residents[i];
                var material = new Material(shader);
                actors[i] = new Actor(resident, Plane(resident.caption, material), material);
            }
            SetPeriod(period);
        }

        public void SetPeriod(TownPeriod period)
        {
            var next = layout.SceneryAt(period);
            // Preserve the map projection and actor animation state while the light changes.
            lightBlend = Scenery && Scenery != next ? 0 : 1;
            view.SetTexture("_PreviousTex", lightBlend < 1 ? Scenery : null);
            view.SetFloat("_Blend", lightBlend);
            Scenery = next;
            Period = period;
            view.mainTexture = Scenery;
            view.SetVector(
                "_LightSource",
                new Vector4(layout.brazier.x, layout.brazier.y, (float)period, 0)
            );
            // XY projects the silhouette onto the cobbles. Z sets shadow strength.
            var (direction, tint) = period switch
            {
                TownPeriod.Morning => (
                    new Vector4(1.08f, -.92f, .78f, 0),
                    new Vector4(1.04f, 1, .96f, 0)
                ),
                TownPeriod.Evening => (
                    new Vector4(-1.20f, -1.12f, .83f, 0),
                    new Vector4(1.12f, .88f, .76f, 0)
                ),
                TownPeriod.Night => (
                    new Vector4(.24f, -.52f, .57f, 0),
                    new Vector4(.82f, .81f, 1.06f, 0)
                ),
                _ => (new Vector4(.54f, -.78f, 1, 0), Vector4.one),
            };
            foreach (var actor in actors)
            {
                actor.paint.SetVector("_Shadow", direction);
                actor.paint.SetVector("_Tint", tint);
            }
        }

        Transform Plane(string name, Material material)
        {
            var plane = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            plane.transform.SetParent(root, false);
            plane.GetComponent<MeshFilter>().sharedMesh = quad;
            plane.GetComponent<MeshRenderer>().sharedMaterial = material;
            return plane.transform;
        }

        public void Activate(bool active)
        {
            root.gameObject.SetActive(active);
            camera.orthographic = active;
        }

        public void Pan(float viewportDelta)
        {
            if (!CanPan)
                return;
            pan = Clamp01(pan - viewportDelta * window.width / (1 - window.width));
        }

        public Rect Project(Rect map) =>
            new Rect(
                (map.x - window.x) / window.width,
                (map.y - window.y) / window.height,
                map.width / window.width,
                map.height / window.height
            );

        public void Frame(float dt, bool plaza)
        {
            camera.orthographicSize = 5;
            var rotation = Quaternion.Euler(27, 0, 0);
            camera.transform.SetPositionAndRotation(rotation * Vector3.back * 15, rotation);
            backdrop.SetPositionAndRotation(
                camera.transform.TransformPoint(new Vector3(0, -5, 31)),
                rotation
            );
            backdrop.localScale = new Vector3(camera.aspect * 10, 10, 1);

            // On narrow phones, allow a look down both side streets. Keep the square
            // centred on tablets, and fit the whole frontage in landscape.
            float span = Clamp(camera.aspect / aspect * 1.1f, .72f, 1);
            float vertical = Clamp(aspect / camera.aspect, .8f, 1);
            span = Max(span, camera.aspect * vertical / aspect);
            window = new Rect(
                (1 - span) * (span < 1 ? pan : .5f),
                (1 - vertical) * .47f,
                span,
                vertical
            );
            view.SetVector("_Window", new Vector4(window.x, window.y, window.width, window.height));
            if (lightBlend < 1)
            {
                lightBlend = Min(1, lightBlend + dt / 1.25f);
                view.SetFloat("_Blend", SmoothStep(0, 1, lightBlend));
                if (lightBlend >= 1)
                    view.SetTexture("_PreviousTex", null);
            }
            view.SetFloat("_Focus", plaza ? 0 : 1);
            if (plaza)
                clock += dt;
            view.SetFloat("_Clock", clock);
            foreach (var actor in actors)
            {
                if (actor.transform.gameObject.activeSelf != plaza)
                    actor.transform.gameObject.SetActive(plaza);
                if (!plaza)
                    continue;
                actor.Animate(clock, dt);
                var data = actor.resident;
                var feet = Project(new Rect(data.feet, Vector2.zero)).position;
                var ray = camera.ViewportPointToRay(new Vector3(feet.x, 1 - feet.y, 0));
                actor.transform.SetPositionAndRotation(
                    ray.GetPoint(-ray.origin.y / ray.direction.y),
                    rotation
                );
                actor.transform.localScale = Vector3.one * (10 * data.height / vertical);
            }
        }

        public Rect Bounds(int i)
        {
            var data = actors[i].resident;
            var feet = Project(new Rect(data.feet, Vector2.zero)).position;
            float height = data.height / window.height;
            float width = height * .7f / camera.aspect;
            return new Rect(feet.x - width * .5f, feet.y - height, width, height);
        }

        public void Dispose()
        {
            if (root)
                Object.Destroy(root.gameObject);
            Object.Destroy(quad);
            Object.Destroy(view);
            foreach (var actor in actors)
            {
                Object.Destroy(actor.idle.mesh);
                Object.Destroy(actor.paint);
            }
        }
    }
}
