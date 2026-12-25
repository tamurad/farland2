using Farland.Core;
using UnityEngine;

namespace Farland.Presentation
{
    // Four individual drawings per row. Bounds are in source pixels, from the top left.
    internal sealed class MonsterArt
    {
        public readonly Opponent Foe;
        public readonly Texture2D Atlas;
        public readonly float Width,
            Height,
            Hover;
        readonly Rect[] frames;
        public bool Flying => Hover > 0;

        public Rect Frame(int pose) => frames[pose];

        public float Aim => Hover + Height * .55f;
        public bool Casts => Foe.Casts;
        public float Leap =>
            Foe.Kind switch
            {
                Species.Hare => .72f,
                Species.Mimic => .47f,
                Species.StarStag => .59f,
                Species.Slime => .51f,
                Species.Boar or Species.Tortoise or Species.OreCrab or Species.IceGolem => .10f,
                Species.VoltLynx => .81f,
                Species.MinerGoblin or Species.IronWarden => .44f,
                Species.Wisp or Species.LanternMoth or Species.MagmaScorpion => .19f,
                Species.CrystalWyrm => .16f,
                Species.Blackhorn or Species.HollowRider => .25f,
                Species.BellGriffin or Species.BellLion => .68f,
                Species.BronzeIdol or Species.RimeQueen => .1f,
                Species.DuskWraith or Species.EclipsePriest or Species.SolarDragon => .17f,
                Species.Bee or Species.Bat => .18f,
                _ => .36f,
            };

        MonsterArt(Species kind, string sheet, float width, float hover, params Rect[] pixels)
        {
            Foe = Opponent.Find(kind);
            Atlas = Resources.Load<Texture2D>("Art/Monsters" + sheet);
            Width = width;
            Height = width * pixels[0].height / pixels[0].width;
            Hover = hover;
            frames = pixels;
            // Use the authored atlas dimensions even when a device imports a smaller texture.
            var source =
                kind is Species.Blackhorn or Species.BellLion
                    ? new Vector2(1254, 1254)
                    : new Vector2(1774, 887);
            for (int i = 0; i < frames.Length; i++)
            {
                var r = frames[i];
                frames[i] = new Rect(r.position / source, r.size / source);
            }
        }

        public Vector2 Size(int pose)
        {
            Rect r = frames[pose];
            return new Vector2(
                Width * r.width / frames[0].width,
                Height * r.height / frames[0].height
            );
        }

        public float FloatHeight(float time)
        {
            if (Flying)
                return Hover + .06f * Mathf.Sin(time * 5.2f);
            if (Foe.Kind is not (Species.Slime or Species.Hare or Species.Mushroom))
                return 0;
            float t = Mathf.Clamp01((Mathf.Repeat(time, 2.8f) - 2.38f) / .42f);
            return .15f * 4 * t * (1 - t);
        }

        public int Idle(float time)
        {
            if (Flying && Foe.Kind is not (Species.Wisp or Species.DuskWraith))
                return Mathf.FloorToInt(time * (Foe.Kind == Species.Bee ? 14 : 7)) % 2;
            return Mathf.Repeat(time, 2.8f) > 2.16f ? 1 : 0;
        }

        const int Padding = 7;

        // The transparent margin in each cel belongs below the ground, not under its feet.
        public float GroundInset(int pose)
        {
            float sourceHeight = Atlas.width == Atlas.height ? 1254 : 887;
            float inset = Padding + (Foe.Kind == Species.MinerGoblin ? 7 : 0);
            return inset * Size(pose).y / (sourceHeight * Frame(pose).height);
        }

        static Rect Cell(int x, int y, int right, int bottom) =>
            Rect.MinMaxRect(x - Padding, y - Padding, right + Padding, bottom + Padding);

        public static MonsterArt Load(Species kind) =>
            kind switch
            {
                Species.Slime => new(
                    kind,
                    "Dew",
                    1.14f,
                    0,
                    Cell(57, 115, 363, 355),
                    Cell(513, 66, 815, 355),
                    Cell(913, 127, 1299, 350),
                    Cell(1393, 193, 1704, 362)
                ),
                Species.Hare => new(
                    kind,
                    "Dew",
                    .98f,
                    0,
                    Cell(75, 472, 362, 814),
                    Cell(486, 576, 815, 814),
                    Cell(918, 500, 1299, 774),
                    Cell(1384, 603, 1703, 814)
                ),
                Species.Mushroom => new(
                    kind,
                    "Grove",
                    1.21f,
                    0,
                    Cell(80, 109, 365, 369),
                    Cell(535, 86, 802, 369),
                    Cell(937, 122, 1254, 358),
                    Cell(1432, 83, 1697, 369)
                ),
                Species.Bat => new(
                    kind,
                    "Grove",
                    1.36f,
                    .62f,
                    Cell(54, 516, 391, 771),
                    Cell(509, 570, 813, 819),
                    Cell(937, 556, 1296, 791),
                    Cell(1435, 561, 1671, 791)
                ),
                Species.Bee => new(
                    kind,
                    "Pollen",
                    0.95f,
                    0.58f,
                    Cell(53, 51, 371, 367),
                    Cell(499, 163, 853, 370),
                    Cell(932, 58, 1293, 370),
                    Cell(1433, 106, 1693, 364)
                ),
                Species.Tortoise => new(
                    kind,
                    "Pollen",
                    1.42f,
                    0,
                    Cell(47, 530, 386, 803),
                    Cell(501, 544, 824, 802),
                    Cell(923, 538, 1281, 801),
                    Cell(1412, 550, 1719, 803)
                ),
                Species.Fox => new(
                    kind,
                    "Briar",
                    1.30f,
                    0,
                    Cell(76, 120, 385, 373),
                    Cell(512, 124, 813, 372),
                    Cell(920, 118, 1294, 330),
                    Cell(1420, 82, 1702, 383)
                ),
                Species.Boar => new(
                    kind,
                    "Briar",
                    1.42f,
                    0,
                    Cell(50, 530, 396, 813),
                    Cell(493, 547, 836, 809),
                    Cell(901, 514, 1296, 786),
                    Cell(1412, 514, 1720, 820)
                ),
                Species.Wolf => new(
                    kind,
                    "Hills",
                    1.74f,
                    0,
                    Cell(46, 92, 402, 366),
                    Cell(480, 139, 856, 362),
                    Cell(910, 104, 1304, 346),
                    Cell(1421, 104, 1719, 365)
                ),
                Species.Drake => new(
                    kind,
                    "Hills",
                    1.68f,
                    0,
                    Cell(69, 547, 394, 798),
                    Cell(475, 530, 829, 797),
                    Cell(909, 497, 1303, 788),
                    Cell(1431, 522, 1703, 815)
                ),
                Species.Mimic => new(
                    kind,
                    "Omen",
                    1.28f,
                    0,
                    Cell(96, 104, 371, 376),
                    Cell(521, 145, 809, 372),
                    Cell(912, 81, 1277, 365),
                    Cell(1415, 94, 1703, 365)
                ),
                Species.StarStag => new(
                    kind,
                    "Omen",
                    1.42f,
                    0,
                    Cell(82, 463, 368, 824),
                    Cell(466, 511, 841, 820),
                    Cell(905, 475, 1288, 788),
                    Cell(1405, 463, 1701, 824)
                ),
                Species.LanternMoth => new(
                    kind,
                    "Vein",
                    1.23f,
                    .51f,
                    Cell(56, 45, 387, 383),
                    Cell(478, 131, 856, 382),
                    Cell(918, 82, 1322, 358),
                    Cell(1387, 127, 1690, 379)
                ),
                Species.OreCrab => new(
                    kind,
                    "Vein",
                    1.46f,
                    0,
                    Cell(39, 510, 391, 827),
                    Cell(470, 512, 833, 820),
                    Cell(880, 512, 1306, 822),
                    Cell(1408, 508, 1735, 822)
                ),
                Species.MinerGoblin => new(
                    kind,
                    "Flint",
                    1.29f,
                    0,
                    Cell(76, 42, 349, 408),
                    Cell(501, 32, 791, 408),
                    Cell(921, 60, 1294, 417),
                    Cell(1415, 36, 1718, 410)
                ),
                Species.VoltLynx => new(
                    kind,
                    "Flint",
                    1.53f,
                    0,
                    Cell(54, 482, 379, 834),
                    Cell(478, 541, 822, 830),
                    Cell(888, 498, 1319, 801),
                    Cell(1412, 483, 1709, 839)
                ),
                Species.Wisp => new(
                    kind,
                    "Gloom",
                    1.28f,
                    .42f,
                    Cell(95, 42, 383, 401),
                    Cell(505, 34, 802, 400),
                    Cell(875, 60, 1322, 378),
                    Cell(1392, 42, 1734, 406)
                ),
                Species.ShadeCobra => new(
                    kind,
                    "Gloom",
                    1.37f,
                    0,
                    Cell(80, 501, 365, 844),
                    Cell(516, 468, 805, 844),
                    Cell(902, 510, 1278, 844),
                    Cell(1412, 511, 1713, 844)
                ),
                Species.MagmaScorpion => new(
                    kind,
                    "Frost",
                    1.72f,
                    0,
                    Cell(52, 93, 391, 385),
                    Cell(479, 79, 818, 376),
                    Cell(887, 119, 1305, 386),
                    Cell(1411, 83, 1739, 373)
                ),
                Species.IceGolem => new(
                    kind,
                    "Frost",
                    2.08f,
                    0,
                    Cell(39, 511, 395, 808),
                    Cell(468, 496, 817, 806),
                    Cell(861, 525, 1306, 806),
                    Cell(1391, 522, 1739, 808)
                ),
                Species.IronWarden => new(
                    kind,
                    "Crown",
                    1.99f,
                    0,
                    Cell(21, 97, 410, 387),
                    Cell(510, 15, 829, 381),
                    Cell(886, 114, 1309, 393),
                    Cell(1381, 81, 1748, 386)
                ),
                Species.CrystalWyrm => new(
                    kind,
                    "Crown",
                    2.20f,
                    0,
                    Cell(25, 570, 425, 814),
                    Cell(466, 508, 852, 815),
                    Cell(882, 557, 1321, 802),
                    Cell(1392, 497, 1753, 815)
                ),
                Species.Blackhorn => new(
                    kind,
                    "Blackhorn",
                    2.2f,
                    0,
                    Cell(36, 59, 611, 523),
                    Cell(642, 212, 1237, 513),
                    Cell(15, 760, 611, 1101),
                    Cell(687, 652, 1195, 1199)
                ),
                Species.DuskWraith => new(
                    kind,
                    "Vigil",
                    1.08f,
                    .24f,
                    Cell(95, 19, 381, 425),
                    Cell(503, 15, 851, 426),
                    Cell(898, 49, 1322, 407),
                    Cell(1404, 18, 1724, 425)
                ),
                Species.DawnSentry => new(
                    kind,
                    "Vigil",
                    1.74f,
                    0,
                    Cell(32, 464, 412, 847),
                    Cell(466, 468, 825, 845),
                    Cell(845, 491, 1337, 844),
                    Cell(1403, 477, 1752, 855)
                ),
                Species.PaleKnight => new(
                    kind,
                    "Oath",
                    1.96f,
                    0,
                    Cell(34, 60, 408, 371),
                    Cell(537, 59, 829, 369),
                    Cell(872, 111, 1318, 366),
                    Cell(1372, 66, 1726, 371)
                ),
                Species.HollowRider => new(
                    kind,
                    "Oath",
                    2.14f,
                    0,
                    Cell(33, 497, 408, 823),
                    Cell(456, 496, 852, 822),
                    Cell(889, 516, 1318, 823),
                    Cell(1408, 479, 1740, 822)
                ),
                Species.BellGriffin => new(
                    kind,
                    "Choir",
                    1.81f,
                    0,
                    Cell(63, 74, 400, 391),
                    Cell(472, 67, 834, 388),
                    Cell(881, 29, 1316, 394),
                    Cell(1393, 98, 1712, 390)
                ),
                Species.EclipsePriest => new(
                    kind,
                    "Choir",
                    1.22f,
                    0,
                    Cell(80, 463, 381, 853),
                    Cell(475, 486, 805, 847),
                    Cell(830, 503, 1295, 847),
                    Cell(1400, 503, 1690, 847)
                ),
                Species.CinderFiend => new(
                    kind,
                    "Relic",
                    2.14f,
                    0,
                    Cell(24, 65, 414, 378),
                    Cell(474, 56, 840, 378),
                    Cell(872, 72, 1312, 377),
                    Cell(1377, 45, 1757, 378)
                ),
                Species.BronzeIdol => new(
                    kind,
                    "Relic",
                    1.86f,
                    0,
                    Cell(26, 458, 406, 847),
                    Cell(485, 463, 831, 847),
                    Cell(856, 470, 1328, 847),
                    Cell(1365, 470, 1746, 847)
                ),
                Species.RimeQueen => new(
                    kind,
                    "Zenith",
                    1.39f,
                    0,
                    Cell(67, 19, 369, 397),
                    Cell(481, 21, 817, 391),
                    Cell(849, 28, 1324, 394),
                    Cell(1419, 19, 1715, 390)
                ),
                Species.SolarDragon => new(
                    kind,
                    "Zenith",
                    1.98f,
                    0,
                    Cell(38, 474, 401, 836),
                    Cell(435, 485, 823, 833),
                    Cell(848, 458, 1343, 838),
                    Cell(1391, 498, 1749, 829)
                ),
                Species.BellLion => new(
                    kind,
                    "BellLion",
                    2.07f,
                    0,
                    Cell(131, 108, 534, 500),
                    Cell(707, 177, 1146, 500),
                    Cell(92, 768, 562, 1073),
                    Cell(724, 711, 1148, 1108)
                ),
                _ => throw new System.ArgumentOutOfRangeException(nameof(kind)),
            };
    }
}
