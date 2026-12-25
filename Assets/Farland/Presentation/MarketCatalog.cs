using System;
using System.Collections.Generic;
using System.Linq;
using Farland.Core;
using UnityEngine;
using static Farland.Presentation.TownLayout;

namespace Farland.Presentation
{
    // Lightweight directory shared by the world map, every store, and owned-item details.
    // No scene, background, resident, or music references for the towns we haven't entered.
    public sealed class MarketCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Market
        {
            [TownId]
            public string town;
            public string title;
            public Element element;

            [Tooltip("宿代と装備の購入代金を受け取る支配国")]
            public Country owner = Country.Wind;

            [Tooltip("ワールドマップの位置。左上 (0, 0) から右下 (1, 1)")]
            public Vector2 location = new(.5f, .5f);

            [Range(0, 7)]
            public int landmark;
            public string specialties;
            public string description;
            public Offer[] exclusive = Array.Empty<Offer>();
        }

        [Serializable]
        public struct Road
        {
            [TownId]
            public string from;

            [TownId]
            public string to;

            [Range(-.15f, .15f)]
            public float bend;

            public string Other(string id) =>
                id == from ? to
                : id == to ? from
                : null;
        }

        [Tooltip("双方向の街道。両端の街を一組だけ登録します。")]
        public Road[] roads = Array.Empty<Road>();

        [Tooltip("どの街でもメニューの武具店に並びます。")]
        public Offer[] common = Array.Empty<Offer>();

        [Tooltip("ワールドマップと領地一覧に表示する街です。")]
        public Market[] towns = Array.Empty<Market>();
        static MarketCatalog shared;
        public static MarketCatalog Shared =>
            shared ? shared : shared = Resources.Load<MarketCatalog>("MarketCatalog");

        public Market Find(string townId) => Array.Find(towns, t => t.town == townId);

        public bool Adjacent(string origin, string destination) =>
            !string.IsNullOrEmpty(origin)
            && !string.IsNullOrEmpty(destination)
            && origin != destination
            && Array.Exists(roads, road => road.Other(origin) == destination);

        // For display only. Actual travel authorizes one edge at a time.
        public List<string> Route(string origin, string destination)
        {
            var path = new List<string>();
            if (origin == destination || Find(origin) == null || Find(destination) == null)
                return path;
            var prior = new Dictionary<string, string> { [origin] = null };
            var queue = new Queue<string>();
            queue.Enqueue(origin);
            while (queue.Count > 0)
            {
                string here = queue.Dequeue();
                foreach (var road in roads)
                {
                    string next = road.Other(here);
                    if (next == null || prior.ContainsKey(next))
                        continue;
                    prior[next] = here;
                    if (next == destination)
                    {
                        for (string p = next; p != origin; p = prior[p])
                            path.Add(p);
                        path.Reverse();
                        return path;
                    }
                    queue.Enqueue(next);
                }
            }
            return path;
        }

        // Starter gear and saves made before receipts use the base price in the catalog.
        public int StandardPrice(ItemId id)
        {
            foreach (var offer in common)
                if (offer.item == id)
                    return offer.price;
            foreach (var town in towns)
            foreach (var offer in town.exclusive)
                if (offer.item == id)
                    return offer.price;
            return 0;
        }

        public bool CanSell(string townId, ItemId id) =>
            Array.Exists(common, o => o.item == id)
            || (Origin(id) is Market origin && origin.town == townId);

        public Market Origin(ItemId item)
        {
            foreach (var town in towns)
            foreach (var offer in town.exclusive)
                if (offer.item == item)
                    return town;
            return null;
        }

        public string ValidationError()
        {
            var items = new HashSet<ItemId>();
            var ids = new HashSet<string>();
            bool Valid(Offer offer) =>
                offer.price >= 0 && Gear.Find(offer.item) != null && items.Add(offer.item);

            foreach (var offer in common)
                if (!Valid(offer))
                    return $"共通の品ぞろえに重複または無効な設定があります。{offer.item}";
            foreach (var town in towns)
            {
                if (
                    string.IsNullOrWhiteSpace(town.town)
                    || string.IsNullOrWhiteSpace(town.title)
                    || !ids.Add(town.town)
                    || !Enum.IsDefined(typeof(Element), town.element)
                    || !town.owner.IsNation()
                    || town.landmark is < 0 or > 7
                    || !float.IsFinite(town.location.x)
                    || !float.IsFinite(town.location.y)
                    || town.location.x is < 0 or > 1
                    || town.location.y is < 0 or > 1
                )
                    return $"販売する街の設定を確認してください。{town.town}";
                foreach (var offer in town.exclusive)
                    if (!Valid(offer))
                        return $"限定品に重複または無効な設定があります。{town.title}　{offer.item}";
            }
            var connections = new HashSet<(string, string)>();
            foreach (var road in roads)
            {
                if (
                    !float.IsFinite(road.bend)
                    || road.bend is < -.15f or > .15f
                    || !ids.Contains(road.from)
                    || !ids.Contains(road.to)
                    || road.from == road.to
                    || !connections.Add((road.from, road.to))
                    || !connections.Add((road.to, road.from))
                )
                    return $"街道の接続を確認してください。{road.from} ⇄ {road.to}";
            }
            return null;
        }

        public static int CountInSlot(IEnumerable<Offer> offers, EquipmentSlot slot) =>
            offers.Count(offer => Gear.Find(offer.item)?.Slot == slot);

        // The main shop always has the shared stock and this town's specialties.
        // An additional shop can offer an explicit subset. A price override cannot open a foreign market.
        public List<Offer> Stock(TownLayout town, Facility shop)
        {
            var offers = new List<Offer>();
            if (
                shop == null
                || shop.service != Service.Equipment
                || !Array.Exists(town.facilities, f => f == shop)
            )
                return offers;
            var main = Array.Find(town.facilities, f => f.service == Service.Equipment);
            if (shop == main || shop.stock.Length == 0)
            {
                offers.AddRange(common);
                var local = Find(town.name);
                if (local != null)
                    offers.AddRange(local.exclusive);
            }
            foreach (var offer in shop.stock)
            {
                if (!CanSell(town.name, offer.item))
                    continue;
                int row = offers.FindIndex(o => o.item == offer.item);
                if (row >= 0)
                    offers[row] = offer;
                else
                    offers.Add(offer);
            }
            return offers;
        }
    }
}
