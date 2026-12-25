using System;
using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static Farland.Presentation.PanelArt;

namespace Farland.Presentation
{
    internal sealed partial class TownScreen
    {
        void OpenTownGuide(float scrollY = 0)
        {
            Show(false);
            AddToClassList("viewGuide");
            var market = MarketCatalog.Shared.Find(Id);
            var body = Box(options, "guideBody");
            var banner = Box(body, "guideBanner");
            banner.generateVisualContent += DrawGuideBanner;
            var caption = Box(banner, "guideCaption");
            Text(caption, TownSubtitle, "guideSubtitle");
            var title = Box(caption, "guideHeading");
            Text(title, map.title, "guideName");
            Text(title, map.SizeLabel, "guideSize");
            if (market != null)
                Text(title, market.element.Name() + "属性", "guideAffinity")
                    .AddToClassList("tone" + market.element);

            var scroll = new ScrollView(ScrollViewMode.Vertical)
            {
                name = "guideScroll",
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped,
            };
            body.Add(scroll);
            var content = Box(scroll, "guideText");
            void Section(string id, string heading, string copy)
            {
                if (string.IsNullOrWhiteSpace(copy))
                    return;
                var section = Box(content, id);
                section.AddToClassList("guideSection");
                var label = Box(section, "guideLabel");
                Text(label, heading, "guideTopic");
                Box(label, "guideRule");
                Text(section, copy, "guideCopy");
            }
            Section("guideBackground", "背景", map.guide?.background);
            if (market != null)
                Section(
                    "guideOwner",
                    "支配国",
                    $"{market.owner.Title()} {market.owner.Name()}"
                        + (bag.Treasury(market.owner) >= 1_000_000_000 ? "\n" : "　")
                        + $"国庫 {bag.Treasury(market.owner):N0} G"
                );
            Section("guideFeatures", "特徴", map.guide?.features);
            Section("guidePeople", "住民", map.guide?.residents);
            Section("guideSpecialty", "名物", map.guide?.specialty);
            Section("guideProducts", "特産品", map.guide?.products);
            if (content.childCount == 0)
                Section("guideSummary", "街の紹介", market?.description ?? map.subtitle);
            if (market != null && market.exclusive.Length > 0)
                Section("guideLocal", "限定装備の一例", Specialties(market));

            if (scrollY > 0)
            {
                // The scroll range depends on text wrapping and is unknown before the first layout.
                void Restore(GeometryChangedEvent evt)
                {
                    content.UnregisterCallback<GeometryChangedEvent>(Restore);
                    scroll.schedule.Execute(() => scroll.scrollOffset = new Vector2(0, scrollY));
                }
                content.RegisterCallback<GeometryChangedEvent>(Restore);
            }
            var actions = Box(options, "guideActions");
            Choice(actions, "back", "広場に戻る", () => Home());
            var shop = Array.Find(map.facilities, f => f.service == TownLayout.Service.Equipment);
            if (shop != null)
                Choice(
                    actions,
                    "guideShop",
                    shop.caption + "を見る",
                    () =>
                    {
                        float previous = scroll.scrollOffset.y;
                        OpenGear(shop, "街の詳細に戻る", () => OpenTownGuide(previous));
                    }
                );
        }

        void DrawGuideBanner(MeshGenerationContext ctx)
        {
            var view = ctx.visualElement.contentRect;
            if (view.width <= 0 || view.height <= 0)
                return;
            // Show the landmark and rooftops at their original aspect, even in landscape.
            var scenery = stage.Scenery;
            float ratio = view.width * scenery.height / (view.height * scenery.width);
            float width = Mathf.Min(1, ratio),
                height = Mathf.Min(1, 1 / ratio);
            var uv = new Rect((1 - width) * .5f, Mathf.Max(0, .21f - height * .5f), width, height);
            Quad(ctx, view, Color.white, Color.white, scenery, uv);
            var edge = new Color(.025f, .06f, .13f, .98f);
            var clear = new Color(edge.r, edge.g, edge.b, 0);
            float band = Mathf.Min(view.height, 207);
            Quad(ctx, new Rect(0, view.height - band, view.width, band), clear, edge);
        }
    }
}
