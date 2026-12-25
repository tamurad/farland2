using Farland.Core;
using UnityEngine;

namespace Farland.Presentation
{
    // Titles, rules and rarity come from the server. A site id selects only its artwork.
    public readonly struct EncounterScenery
    {
        public readonly Texture2D Atlas;
        public readonly Rect Region;
        // A nonzero line is the standing position in a combat painting (top-down UV).
        public readonly float Feet;
        public float Aspect => Atlas ? Region.width * Atlas.width / (Region.height * Atlas.height) : 1;

        EncounterScenery(Texture2D scene, float feet)
        {
            Atlas = scene;
            Region = new Rect(0, 0, 1, 1);
            Feet = feet;
        }

        EncounterScenery(string sheet, int cell, float feet = 0)
        {
            Feet = feet;
            Atlas = Resources.Load<Texture2D>("Art/Encounter/" + sheet);
            // PanelArt uses top-left UVs. Avoid sampling across a cell edge on mip levels.
            const float pad = .011f;
            Region = new Rect(
                (cell % 2) * .5f + pad,
                (cell / 2) * .5f + pad,
                .5f - pad * 2,
                .5f - pad * 2
            );
        }

        // Center-crop the same scene for a tall arrival or a wide journal illustration.
        public Rect Crop(float aspect, float focus = .38f)
        {
            float u = Mathf.Min(1, aspect / Aspect);
            float v = Mathf.Min(1, Aspect / aspect);
            return new Rect(
                Region.x + Region.width * (.5f - .5f * u),
                Region.y + Region.height * (1 - v) * focus,
                Region.width * u,
                Region.height * v
            );
        }

        public static EncounterScenery ForBattle(FieldLayout field, Opponent foe)
        {
            // A site's own environment takes precedence even when its guardian looks like a mimic.
            if (foe.Special)
            {
                int index = (field.underground ? 2 : 0) + (foe.Kind == Species.StarStag ? 1 : 0);
                return new EncounterScenery("Apparitions", index, field.underground ? .81f : .75f);
            }
            if (string.IsNullOrEmpty(foe.Site))
                return field && field.projectedFeet > 0 ? new EncounterScenery(field.scenery, field.projectedFeet) : default;
            if (foe.Site == "tower")
                return new EncounterScenery(Resources.Load<Texture2D>("Art/Encounter/TrainingHall"), .72f);
            var (sheet, cell) = foe.Site switch
            {
                "forest" => ("Woodland", 0),
                "spring" => ("Woodland", 1),
                "mist" => ("Woodland", 2),
                "inverted" => ("Woodland", 3),
                "lake" => ("Celestial", 0),
                "moon" => ("Celestial", 1),
                "sky" => ("Celestial", 2),
                "izayoi" => ("Celestial", 3),
                "palace" => ("Treasury", 0),
                "cache" => ("Treasury", 1),
                "vault" => ("Treasury", 2),
                "king" => ("Treasury", 3),
                "ruins" => ("Frontier", 0),
                "hill" => ("Frontier", 1),
                "camp" => ("Frontier", 2),
                "still" => ("Frontier", 3),
                "temple" => ("Sanctums", 0),
                "falls" => ("Sanctums", 1),
                "arena" => ("Sanctums", 2),
                "dragon" => ("Sanctums", 3),
                "forge" => ("Wastes", 0),
                "abyss" => ("Wastes", 1),
                "desert" => ("Wastes", 2),
                "pale" => ("Wastes", 3),
                "mirror" => ("Legendary", 0),
                "veteran" => ("Legendary", 1),
                "giant" => ("Legendary", 2),
                "sleep" => ("Legendary", 3),
                _ => (null, 0),
            };
            if (sheet == null)
                return Load(foe.Site);
            float line = foe.Site switch
            {
                "arena" => .68f,
                "falls" => .70f,
                "dragon" => .69f,
                _ => .72f,
            };
            return new EncounterScenery(sheet, cell, line);
        }

        public static EncounterScenery Load(string site)
        {
            if (string.IsNullOrEmpty(site))
                return default;
            var (sheet, cell) = site switch
            {
                "forest" => ("Grove", 0),
                "tower" => ("Grove", 1),
                "spring" => ("Grove", 2),
                "fairy" => ("Grove", 3),
                "palace" => ("Treasures", 0),
                "cache" => ("Treasures", 1),
                "vault" => ("Treasures", 2),
                "goddess" => ("Treasures", 3),
                "ruins" => ("Paths", 0),
                "hill" => ("Paths", 1),
                "mist" => ("Paths", 2),
                "camp" => ("Paths", 3),
                "lake" => ("Stars", 0),
                "moon" => ("Stars", 1),
                "sky" => ("Stars", 2),
                "izayoi" => ("Stars", 3),
                "temple" => ("Heights", 0),
                "falls" => ("Heights", 1),
                "arena" => ("Heights", 2),
                "dragon" => ("Heights", 3),
                "forge" => ("Beyond", 0),
                "abyss" => ("Beyond", 1),
                "desert" => ("Beyond", 2),
                "gate" => ("Beyond", 3),
                "inverted" => ("Mirrors", 0),
                "mirror" => ("Mirrors", 1),
                "king" => ("Mirrors", 2),
                "still" => ("Mirrors", 3),
                "pale" => ("Wanderers", 0),
                "child" => ("Wanderers", 1),
                "whale" => ("Wanderers", 2),
                "peddler" => ("Wanderers", 3),
                "veteran" => ("Legends", 0),
                "feast" => ("Legends", 1),
                "picker" => ("Legends", 2),
                "giant" => ("Legends", 3),
                "moons" => ("Dreams", 0),
                "sleep" => ("Dreams", 1),
                "future" => ("Dreams", 2),
                "sea" => ("Dreams", 3),
                "first" => ("Origins", 0),
                "root" => ("Origins", 1),
                "myth1" => ("Origins", 2),
                "myth2" => ("Origins", 3),
                _ => ("Beyond", 3),
            };
            return new EncounterScenery(sheet, cell);
        }
    }
}
