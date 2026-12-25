using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Farland.Presentation
{
    // Zero follows the hero definition. Append portrait sheets to keep prior save IDs stable.
    internal readonly struct PlayerPortrait
    {
        static readonly string[] Sheets = { "Art/FacesDawn", "Art/FacesDusk" };
        public static int Count => 1 + Sheets.Length * 4;

        public static bool Exists(int id) => id >= 0 && id < Count;

        // A face is cheap to preview. Load its full action sheets only on departure.
        // The numeric suffix matches the stable icon ID in the existing save.
        public static CharacterDefinition Combatant(CharacterDefinition hero, int id)
        {
            if (id == 0 || !Exists(id))
                return hero;
            var selected = Resources.Load<CharacterDefinition>($"Heroes/Face{id}");
            if (selected && selected.Valid())
                return selected;
            Debug.LogWarning(
                $"顔アイコン {id} の戦闘用キャラが読み込めません。初期キャラを表示します。"
            );
            return hero;
        }

        public readonly Texture2D Texture;
        public readonly Rect Crop;

        public PlayerPortrait(CharacterDefinition hero, int id)
        {
            if (id > 0 && Exists(id))
            {
                int cell = (id - 1) % 4;
                Texture = Resources.Load<Texture2D>(Sheets[(id - 1) / 4]);
                if (Texture)
                {
                    Crop = new Rect((cell % 2) * .5f + .005f, (cell / 2) * .5f + .005f, .49f, .49f);
                    return;
                }
            }
            Texture = hero.portrait;
            Crop = hero.PortraitCrop();
        }

        public void Draw(MeshGenerationContext ctx) => TownArt.Portrait(ctx, Texture, Crop);
    }

    internal sealed class PortraitPicker : VisualElement
    {
        readonly Button[] choices = new Button[PlayerPortrait.Count];
        public int Selected { get; private set; }

        public PortraitPicker(CharacterDefinition hero, int current)
        {
            name = "portraitPicker";
            styleSheets.Add(Resources.Load<StyleSheet>("PortraitPicker"));
            for (int index = 0; index < choices.Length; index++)
            {
                int id = index;
                var icon = new PlayerPortrait(hero, id);
                var button = choices[id] = new Button(() => Select(id)) { name = "face" + id };
                button.AddToClassList("faceChoice");
                var image = new VisualElement
                {
                    name = "faceImage",
                    pickingMode = PickingMode.Ignore,
                };
                image.generateVisualContent += icon.Draw;
                button.Add(image);
                var mark = new VisualElement
                {
                    name = "selectedFace",
                    pickingMode = PickingMode.Ignore,
                };
                mark.generateVisualContent += DrawSelection;
                button.Add(mark);
                Add(button);
            }
            Select(current);
        }

        static void DrawSelection(MeshGenerationContext ctx)
        {
            var pen = ctx.painter2D;
            pen.fillColor = new Color32(255, 218, 120, 255);
            pen.BeginPath();
            pen.MoveTo(Vector2.zero);
            pen.LineTo(new Vector2(49, 0));
            pen.LineTo(new Vector2(0, 49));
            pen.ClosePath();
            pen.Fill();
            pen.lineWidth = 4;
            pen.strokeColor = new Color32(22, 38, 65, 255);
            pen.BeginPath();
            pen.MoveTo(new Vector2(7, 15));
            pen.LineTo(new Vector2(13, 21));
            pen.LineTo(new Vector2(25, 7));
            pen.Stroke();
        }

        void Select(int id)
        {
            Selected = id;
            for (int i = 0; i < choices.Length; i++)
                choices[i].EnableInClassList("chosenFace", i == id);
        }
    }
}
