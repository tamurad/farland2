using Farland.Core;
using UnityEngine;

namespace Farland.Presentation
{
    [CreateAssetMenu(menuName = "Farland/Character")]
    public sealed class CharacterDefinition : ScriptableObject
    {
        public Texture2D actions,
            idle,
            portrait;
        public Rect portraitUV = new(0, 0, 1, 1);
        public WeaponKind defaultWeapon;
        public bool bakedSword;

        [Tooltip(
            "Art calibration in world units. X is silhouette width, Y is leg length. Keep (1,1) for frames drawn to scale."
        )]
        public Vector2 proportions = Vector2.one;
        public Frame[] frames = new Frame[13];

        [System.Serializable]
        public struct Frame
        {
            public Vector2 pivot,
                guard,
                tip;
            public float pixelsPerMetre;

            [Tooltip(
                "Grip centre behind the guard in fractions of the blade length. Used when aiming down."
            )]
            [Range(0, 1)]
            public float gripOffset;

            [Tooltip(
                "Height from the soles to the waist (X) and chin (Y), in metres before fitting."
            )]
            public Vector2 landmarks;

            // The pose is fitted once when building the mesh. Keep boots on the floor,
            // elongate the legs below the belt, and preserve the head's aspect ratio.
            const float Ankle = .12f;

            public Vector2 BodyPoint(Vector2 source, Vector2 proportions)
            {
                if (landmarks.x <= Ankle || proportions == Vector2.one)
                    return source;
                float h = (pivot.y - source.y) / pixelsPerMetre;
                float legs = Mathf.Clamp(h, Ankle, landmarks.x) - Ankle;
                float head = Mathf.Max(0, h - landmarks.y);
                return new Vector2(
                    pivot.x + (source.x - pivot.x) * proportions.x,
                    source.y
                        - pixelsPerMetre * (legs * (proportions.y - 1) + head * (proportions.x - 1))
                );
            }

            // A weapon has its own physical size. Move the socket with the fist,
            // then rotate the blade about the socket in unscaled weapon space.
            public Vector2 GuardAt(Vector2 weaponAxis, Vector2 proportions)
            {
                var hand = guard - (tip - guard) * gripOffset;
                return BodyPoint(hand, proportions) + weaponAxis * gripOffset;
            }

            public Vector3[] MeshRows(Vector2 proportions)
            {
                if (landmarks.x <= Ankle || proportions == Vector2.one)
                    return rows;
                float floor = pivot.y,
                    scale = pixelsPerMetre;
                var fitted = new System.Collections.Generic.List<Vector3>(rows.Length + 3);
                for (int i = 1; i < rows.Length; i++)
                {
                    var a = rows[i - 1];
                    var b = rows[i];
                    fitted.Add(a);
                    void Split(float height)
                    {
                        float at = floor - height * scale;
                        if (at > a.x && at < b.x)
                            fitted.Add(Vector3.Lerp(a, b, (at - a.x) / (b.x - a.x)));
                    }
                    Split(landmarks.y);
                    Split(landmarks.x);
                    Split(Ankle);
                }
                fitted.Add(rows[rows.Length - 1]);
                return fitted.ToArray();
            }

            [Tooltip("Source pixels from top left. Each row is (y, left, right).")]
            public Vector3[] rows;
        }

        public bool Valid()
        {
            if (!actions || !idle || !portrait || frames == null || frames.Length != 13)
                return false;
            if (proportions.x <= 0 || proportions.y <= 0)
                return false;
            foreach (var frame in frames)
            {
                if (
                    frame.guard == frame.tip
                    || frame.pixelsPerMetre <= 0
                    || (
                        frame.landmarks != Vector2.zero
                        && (frame.landmarks.x <= .12f || frame.landmarks.y <= frame.landmarks.x)
                    )
                    || frame.rows == null
                    || frame.rows.Length < 2
                )
                    return false;
                float previous = -1;
                foreach (var row in frame.rows)
                {
                    if (row.x <= previous || row.y >= row.z)
                        return false;
                    previous = row.x;
                }
            }
            return true;
        }

        public Rect PortraitCrop(float bottom = 0, float height = 1) =>
            new(
                portraitUV.x,
                portraitUV.y + bottom * portraitUV.height,
                portraitUV.width,
                height * portraitUV.height
            );
    }
}
