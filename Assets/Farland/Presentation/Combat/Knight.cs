using Farland.Core;
using UnityEngine;

namespace Farland.Presentation
{
    public enum Pose
    {
        Guard,
        Low,
        Raise,
        Dash,
        Thrust,
        Slash,
        Hurt,
        Evade,
        Fallen,
        Ready0,
        Ready1,
        Ready2,
        Ready3,
    }

    // Hand-drawn frames face right. Each pivot is between the soles in source pixels.
    // Adjacent blades and capes overlap in bounding-box space, so row two uses
    // trapezoids, not a uniform slice of the atlas.
    public sealed class Knight
    {
        Texture2D actions => data.actions;
        Texture2D idle => data.idle;
        Pose current = (Pose)(-1);
        readonly Mesh[] poses;
        Mesh lowThrust,
            lowStaff;
        Vector2? aim;
        readonly MeshFilter frame;
        readonly MeshRenderer renderer;
        readonly Material material;
        readonly float facing;

        CharacterDefinition data;
        WeaponKind weapon;

        internal void SetVisible(bool active) => frame.gameObject.SetActive(active);

        internal void Daylight(bool outdoors) => material.SetFloat("_Daylight", outdoors ? 1 : 0);

        internal void Appearance(int mode) => material.SetFloat("_Appearance", mode);

        // Match the bright point of each silhouette in Knight.shader.
        public Vector3 WeaponTip =>
            WeaponPoint(
                weapon switch
                {
                    WeaponKind.Knife => .52f,
                    WeaponKind.Hammer => .94f,
                    WeaponKind.Spear => 1.59f,
                    WeaponKind.Staff => 1.06f,
                    _ => 1,
                }
            );

        public void Charge(float power) => material.SetFloat("_Charge", power);

        public Vector3 WeaponPoint(float length)
        {
            // Bind clears the pose until the next Pose call. Strong Blow starts charged,
            // so the aura can ask for the tip in that frame: use the idle stance.
            var cel = data.frames[(int)(current < 0 ? Pose.Ready0 : current)];
            var axis = Axis(cel, aim);
            var delta = cel.GuardAt(axis, data.proportions) - cel.pivot + axis * length;
            return frame.transform.TransformPoint(
                new Vector3(delta.x * facing, -delta.y, 0) / cel.pixelsPerMetre
            );
        }

        public WeaponKind Weapon
        {
            get => weapon;
            set
            {
                weapon = value;
                material.SetFloat("_Weapon", (int)value);
            }
        }

        public static Material CreateMaterial()
        {
            var result = new Material(Resources.Load<Shader>("Knight"));
            result.SetTexture("_HammerTex", Resources.Load<Texture2D>("Art/ForgedHammer"));
            return result;
        }

        public Knight(Transform parent, bool enemy, CharacterDefinition data)
        {
            facing = enemy ? -1 : 1;
            var actor = new GameObject(data.name, typeof(MeshFilter), typeof(MeshRenderer));
            actor.transform.SetParent(parent, false);
            frame = actor.GetComponent<MeshFilter>();
            renderer = actor.GetComponent<MeshRenderer>();
            material = CreateMaterial();
            renderer.sharedMaterial = material;
            Weapon = data.defaultWeapon;
            poses = new Mesh[(int)Pose.Ready3 + 1];
            Bind(data);
        }

        // Retain the scene, equipment and material across portrait changes. The
        // two downward thrusts also contain UVs and grip coordinates from the old actor.
        internal void Bind(CharacterDefinition next)
        {
            if (data == next)
                return;
            if (data)
                ReleasePoses();
            data = next;
            frame.gameObject.name = next.name;
            current = (Pose)(-1);
            aim = null;
            material.SetFloat("_Baked", data.bakedSword ? 1 : 0);
            for (int i = 0; i < poses.Length; i++)
                poses[i] = Slice(
                    data.frames[i],
                    i >= (int)Pose.Ready0 ? idle : actions,
                    data.proportions,
                    facing
                );
        }

        static Vector2 Axis(CharacterDefinition.Frame pose, Vector2? direction)
        {
            var axis = pose.tip - pose.guard;
            return direction.HasValue ? direction.Value.normalized * axis.magnitude : axis;
        }

        public static Mesh Slice(
            CharacterDefinition.Frame pose,
            Texture2D atlas,
            Vector2 proportions,
            float facing = 1,
            Vector2? direction = null
        )
        {
            var rows = pose.MeshRows(proportions);
            int n = rows.Length * 2;
            var points = new Vector3[n + 4];
            var uv = new Vector2[n + 4];
            var blade = new Vector3[n + 4];
            var triangles = new int[rows.Length * 6];
            Vector2 axis = pose.tip - pose.guard;
            Vector2 normal = new(-axis.y, axis.x);
            // The replacement pivots at the hand. The baked sword mask stays on its original axis.
            Vector2 weaponAxis = Axis(pose, direction);
            Vector2 weaponNormal = new(-weaponAxis.y, weaponAxis.x);
            Vector2 guard = pose.GuardAt(weaponAxis, proportions);
            for (int i = 0; i < n + 4; i++)
            {
                Vector2 source;
                if (i < n)
                {
                    Vector3 row = rows[i / 2];
                    source = new Vector2(i % 2 == 0 ? row.y : row.z, row.x);
                    uv[i] = new Vector2(source.x / atlas.width, 1 - source.y / atlas.height);
                    Vector2 delta = source - pose.guard;
                    blade[i] =
                        new Vector3(Vector2.Dot(delta, axis), Vector2.Dot(delta, normal), 0)
                        / axis.sqrMagnitude;
                    source = pose.BodyPoint(source, proportions);
                }
                else
                {
                    // Separate quad lets a spear extend outside the original atlas cell.
                    // Bare-hand atlases draw a grip and pommel behind the crossguard.
                    float x = i < n + 2 ? -.43f : 1.65f;
                    float y = i % 2 == 0 ? -.5f : .5f;
                    source = guard + x * weaponAxis + y * weaponNormal;
                    blade[i] = new Vector3(x, y, 1);
                }
                points[i] =
                    new Vector3((source.x - pose.pivot.x) * facing, pose.pivot.y - source.y)
                    / pose.pixelsPerMetre;
            }
            for (int i = 0; i < rows.Length; i++)
            {
                int k = i == rows.Length - 1 ? n : i * 2;
                int t = i * 6;
                triangles[t] = k;
                triangles[t + 1] = k + 1;
                triangles[t + 2] = k + 2;
                triangles[t + 3] = k + 2;
                triangles[t + 4] = k + 1;
                triangles[t + 5] = k + 3;
            }
            var mesh = new Mesh
            {
                vertices = points,
                uv = uv,
                triangles = triangles,
            };
            mesh.SetUVs(1, blade);
            return mesh;
        }

        public void Show(
            Pose pose,
            Vector3 position,
            float flash,
            bool inFront,
            bool aimDown = false
        )
        {
            frame.transform.localPosition = position;
            Mesh next = poses[(int)pose];
            aim = null;
            if (aimDown && pose == Pose.Thrust)
            {
                if (weapon == WeaponKind.Spear)
                {
                    aim = new Vector2(.88f, .475f);
                    next = lowThrust ??= Slice(
                        data.frames[(int)pose],
                        actions,
                        data.proportions,
                        facing,
                        aim
                    );
                }
                else if (weapon == WeaponKind.Staff)
                {
                    aim = new Vector2(.70f, .714f);
                    next = lowStaff ??= Slice(
                        data.frames[(int)pose],
                        actions,
                        data.proportions,
                        facing,
                        aim
                    );
                }
            }
            if (frame.sharedMesh != next)
                frame.sharedMesh = next;
            if (current != pose)
            {
                current = pose;
                Texture2D atlas = pose >= Pose.Ready0 ? idle : actions;
                material.mainTexture = atlas;
                var cel = data.frames[(int)pose];
                Vector2 axis = cel.tip - cel.guard;
                material.SetVector(
                    "_CapeOffset",
                    pose == Pose.Hurt
                        ? new Vector4(-axis.y / atlas.width, -axis.x / atlas.height, 0, 0)
                        : Vector4.zero
                );
            }
            renderer.sortingOrder = inFront ? 2 : 1;
            material.SetFloat("_Flash", flash);
        }

        void ReleasePoses()
        {
            if (frame)
                frame.sharedMesh = null;
            material.mainTexture = null;
            if (lowThrust)
                Object.Destroy(lowThrust);
            if (lowStaff)
                Object.Destroy(lowStaff);
            foreach (var mesh in poses)
                Object.Destroy(mesh);
            lowThrust = lowStaff = null;
        }

        public void Dispose()
        {
            ReleasePoses();
            Object.Destroy(material);
        }
    }
}
