using Farland.Core;
using UnityEngine;

namespace Farland.Presentation
{
    // Titles, rules and rarity come from the server. A site id selects only its artwork.
    public readonly struct EncounterScenery
    {
        public readonly Texture2D Atlas;
        public readonly Rect Region;

        EncounterScenery(string image)
        {
            Atlas = Resources.Load<Texture2D>("Art/Encounter/" + image);
            Region = new Rect(0, 0, 1, 1);
        }

        EncounterScenery(string sheet, int cell)
        {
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
            float u = Mathf.Min(1, aspect);
            float v = Mathf.Min(1, 1 / aspect);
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
            if (foe.Site == "tower")
                return new EncounterScenery("TrainingHall");
            if (!foe.Special)
                return Load(foe.Site);
            int cell = (field.underground ? 2 : 0) + (foe.Kind == Species.StarStag ? 1 : 0);
            return new EncounterScenery("Apparitions", cell);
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
