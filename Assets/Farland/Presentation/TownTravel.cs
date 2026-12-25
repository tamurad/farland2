using System;
using System.Collections.Generic;
using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static Farland.Presentation.PanelArt;

namespace Farland.Presentation
{
    internal sealed partial class TownScreen
    {
        void OpenTravel(Func<string, bool> travel)
        {
            Show(false);
            AddToClassList("viewTravel");
            var catalog = MarketCatalog.Shared;
            var selected = catalog.Find(Id);
            var head = Box(options, "worldHead");
            Box(head, "compass").generateVisualContent += TownArt.Compass;
            Text(head, "ワールドマップ", "atlasTitle");
            var player = Box(head, "mapPlayer");
            Heraldry.Crest(player, bag.Allegiance, "countryCrest");
            Text(player, $"所属　{bag.Allegiance.Name()}", "mapAffiliation");

            var body = Box(options, "mapLayout");
            var paper = Box(body, "mapPaper");
            var image = Resources.Load<Texture2D>("Art/World");
            var landmarks = Resources.Load<Texture2D>("Art/Landmarks");
            paper.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                paper.EnableInClassList(
                    "smallAtlas",
                    evt.newRect.height < 685 || evt.newRect.width < 670
                );
            });
            paper.generateVisualContent += ctx =>
            {
                var area = paper.contentRect;
                if (area.width <= 0 || area.height <= 0)
                    return;
                Quad(ctx, area, Color.white, Color.white, image, new Rect(0, 0, 1, 1));
                DrawRoads(ctx, area, catalog, selected.town);
            };

            var details = Box(body, "mapDetails");
            var info = Box(details, "region");
            var row = Box(info, "regionTitle");
            var place = Text(row, "", "routePlace");
            var ownership = Text(row, "", "mapOwner");
            var weapons = Text(row, "", "routeWeapons");
            var description = Text(info, "", "routeDescription");
            var products = Text(info, "", "routeStock");
            var hint = Text(info, "", "travelGuide");

            var treasury = Box(details, "treasuries");
            Text(treasury, "国庫", "treasuryTitle");
            foreach (var nation in Countries.All)
            {
                var line = Box(treasury, "kingdom");
                Heraldry.Crest(line, nation, "countryCrest");
                var report = Box(line, "balance");
                Text(report, nation.Name(), "nationName");
                Text(report, Heraldry.Towns(nation), "territory");
                var funds = Text(report, $"{bag.Treasury(nation):N0} G", "treasury" + nation);
                funds.AddToClassList("funds");
                long amount = bag.Treasury(nation);
                funds.EnableInClassList("largeFunds", amount >= 10_000_000);
                if (amount >= 100_000_000)
                    treasury.AddToClassList("ledger");
            }

            var actions = Box(details, "mapActions");
            Choice(actions, "back", "広場に戻る", () => Home());
            var move = Choice(
                actions,
                "moveTown",
                "",
                () =>
                {
                    if (catalog.Adjacent(Id, selected.town) && !travel(selected.town))
                        hint.text = "街道が閉ざされています。";
                }
            );
            var pins = new Dictionary<string, Button>();
            void Inspect(MarketCatalog.Market destination)
            {
                selected = destination;
                bool here = Id == selected.town;
                bool direct = catalog.Adjacent(Id, selected.town);
                foreach (var pin in pins)
                    pin.Value.EnableInClassList("selected", selected.town == pin.Key);
                paper.MarkDirtyRepaint();
                place.text = selected.title;
                ownership.text = selected.owner.Name() + "領";
                weapons.text = $"{selected.element.Name()}属性　{selected.specialties}";
                description.text = selected.description;
                products.text = "限定　" + Specialties(selected);
                var route = catalog.Route(Id, selected.town);
                hint.text =
                    here ? "金色の街道でつながる街へ移動できます。"
                    : direct ? $"{Title}  →  {selected.title}　移動は無料です。"
                    : route.Count == 0 ? "この街へ続く街道はありません。"
                    : $"経由　{string.Join(" → ", route.GetRange(0, route.Count - 1).ConvertAll(id => catalog.Find(id).title))}";
                move.SetEnabled(direct);
                move.text =
                    here ? "現在地"
                    : direct ? selected.title + "へ移動"
                    : "隣接していません";
                guide.InspectMarket(options, Id, selected);
            }

            foreach (var destination in catalog.towns)
            {
                var pin = Choice(paper, "visit" + destination.town, "", () => Inspect(destination));
                pins.Add(destination.town, pin);
                pin.AddToClassList("mapPin");
                pin.AddToClassList(destination.owner.ToString());
                pin.style.left = Length.Percent(destination.location.x * 100);
                pin.style.top = Length.Percent(destination.location.y * 100);
                var icon = Box(pin, "landmark");
                int index = destination.landmark;
                var uv = new Rect((index % 4) / 4f + .002f, (index / 4) / 2f + .002f, .246f, .492f);
                icon.generateVisualContent += ctx =>
                    Quad(ctx, icon.contentRect, Color.white, Color.white, landmarks, uv);
                var badge = Box(pin, "mapBadge");
                Heraldry.Crest(badge, destination.owner, "pinCrest");
                Text(badge, destination.title, "mapTown");
                if (destination.town == Id)
                {
                    pin.AddToClassList("here");
                    Text(pin, "現在地", "locationFlag");
                }
            }
            Inspect(selected);
        }

        void DrawRoads(MeshGenerationContext ctx, Rect area, MarketCatalog catalog, string selected)
        {
            var pen = ctx.painter2D;
            Vector2 Point(string id) =>
                area.position + Vector2.Scale(area.size, catalog.Find(id).location);
            foreach (var edge in catalog.roads)
            {
                Vector2 a = Point(edge.from),
                    b = Point(edge.to);
                var normal = Vector2.Perpendicular(b - a).normalized;
                var bend = normal * (edge.bend * area.width);
                Vector2 c1 = Vector2.Lerp(a, b, .33f) + bend;
                Vector2 c2 = Vector2.Lerp(a, b, .67f) + bend;
                var other = edge.Other(Id);
                bool direct = other != null;
                bool active = other == selected;
                void Stroke(float width, Color color)
                {
                    pen.lineWidth = width;
                    pen.strokeColor = color;
                    pen.BeginPath();
                    pen.MoveTo(a);
                    pen.BezierCurveTo(c1, c2, b);
                    pen.Stroke();
                }
                Stroke(
                    active ? 11
                        : direct ? 8
                        : 6,
                    new Color32(40, 22, 21, 194)
                );
                if (direct)
                    Stroke(active ? 8 : 5, new Color32(241, 153, 44, 255));
                Stroke(
                    active ? 5
                        : direct ? 3
                        : 2,
                    active ? Color.white
                        : direct ? new Color32(255, 244, 147, 255)
                        : new Color32(236, 212, 171, 234)
                );
            }
        }

        // A sample per slot is always drawn from the destination's actual offers.
        static string Specialties(MarketCatalog.Market destination)
        {
            var items = new List<string>();
            foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
            {
                Gear example = null;
                foreach (var offer in destination.exclusive)
                {
                    var item = Gear.Find(offer.item);
                    if (item.Slot != slot)
                        continue;
                    example ??= item;
                    if (item.Element == destination.element)
                    {
                        example = item;
                        break;
                    }
                }
                if (example != null)
                    items.Add(example.Name);
            }
            return string.Join("・", items);
        }
    }
}
