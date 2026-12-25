using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Farland.Presentation
{
    internal static class Heraldry
    {
        public static VisualElement Crest(VisualElement parent, Country country, string id)
        {
            var crest = new VisualElement { name = id, pickingMode = PickingMode.Ignore };
            parent.Add(crest);
            if (!country.IsNation())
            {
                crest.style.display = DisplayStyle.None;
                return crest;
            }
            var texture = Resources.Load<Texture2D>("Art/Crests");
            var uv = new Rect(((int)country - 1) / 3f, 0, 1f / 3f, 1);
            crest.generateVisualContent += ctx =>
                PanelArt.Quad(ctx, crest.contentRect, Color.white, Color.white, texture, uv);
            return crest;
        }

        public static string Towns(Country country) =>
            string.Join(
                "・",
                System.Array.ConvertAll(
                    System.Array.FindAll(MarketCatalog.Shared.towns, t => t.owner == country),
                    t => t.title
                )
            );
    }
}
