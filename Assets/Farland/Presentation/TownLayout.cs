using System;
using System.Collections.Generic;
using Farland.Core;
using UnityEngine;
using UnityEngine.Serialization;

namespace Farland.Presentation
{
    // Store stable resource IDs on links. Direct scene/asset references here would load every
    // linked town's illustrations and audio when the first town is loaded.
    public sealed class TownIdAttribute : PropertyAttribute { }

    [CreateAssetMenu(menuName = "Farland/Town Layout")]
    public sealed class TownLayout : ScriptableObject
    {
        public const string Start = "Haarlen";
        public const string Directory = "Towns/";
        public string title,
            subtitle;

        [Serializable]
        public sealed class TownGuide
        {
            [TextArea(2, 6), Tooltip("背景")]
            public string background;

            [TextArea(2, 6), Tooltip("特徴")]
            public string features;

            [TextArea(2, 6), Tooltip("住民")]
            public string residents;

            [TextArea(2, 6), Tooltip("名物")]
            public string specialty;

            [TextArea(2, 6), Tooltip("特産品")]
            public string products;
        }

        public TownGuide guide = new();
        public string SizeLabel =>
            development >= 700 ? "都市"
            : development >= 300 ? "町"
            : "村";
        public Texture2D scenery;

        [Tooltip(
            "標準背景の時間帯。ほかの時間帯は Resources/Art/街IDTownMorning などから読み込みます。"
        )]
        public TownPeriod originalLight = TownPeriod.Day;

        public Texture2D SceneryAt(TownPeriod period)
        {
            if (period == TownPeriod.Auto)
                period = TownClock.AtHour(DateTime.Now.Hour);
            if (period == originalLight)
                return scenery;
            var alternate = Resources.Load<Texture2D>($"Art/{name}Town{period}");
            return alternate ? alternate : scenery;
        }

        public AudioClip music;

        [Range(0, 1)]
        public float volume = .42f;

        [Tooltip("街の発展度。宿泊料金に影響し、300以上で町、700以上で都市になります。")]
        [Range(0, 999)]
        public int development;

        [Tooltip("最初に案内する初期解放のフィールド。")]
        public FieldLayout field;

        [Tooltip("最初の出撃先に続けて表示するフィールド。")]
        public FieldLayout[] additionalFields = Array.Empty<FieldLayout>();

        public IEnumerable<FieldLayout> Fields
        {
            get
            {
                if (field)
                    yield return field;
                foreach (var extra in additionalFields)
                    yield return extra;
            }
        }

        public QuestCatalog quests;
        public bool HasTavern => quests && quests.hunts.Length > 0;

        public FieldLayout FindField(string routeId)
        {
            foreach (var site in Fields)
                if (site && site.routeId == routeId)
                    return site;
            return null;
        }

        public FieldLayout HuntField => Array.Find(additionalFields, f => f && f.RequiresQuest);

        public bool HasField(FieldLayout destination) =>
            destination
            && (field == destination || Array.IndexOf(additionalFields, destination) >= 0);

        // Shop and status share an opponent and compare the same gear in every town.
        // Battles and hunt simulations pass TerrainFor explicitly.
        public Opponent PreviewFoe => Opponent.Find(Species.Drake);

        public CombatStats Preview(PlayerStats player, Loadout equipment) =>
            new(player, equipment, PreviewFoe);

        // The town's own element, whichever country controls it.
        public Element Element => MarketCatalog.Shared.Find(name)?.element ?? Element.Neutral;

        public int TerrainFor(PlayerStats player) =>
            CombatStats.TerrainPercent(player.PersonalElement, Element);

        [Tooltip("縦画面の開始位置。0 は左端、0.5 は中央、1 は右端。")]
        [Range(0, 1)]
        public float initialPan = .5f;

        [Tooltip("噴水の水面の中心と半径。噴水がない街は半径を 0 にする。")]
        public Vector2 fountain;

        [Range(0, .25f)]
        public float fountainRadius;

        [Tooltip("泉に花送りの白花を浮かべます。")]
        public bool floatingFlowers;

        [Tooltip("広場のかがり火の中心（左上基準）。火がなければ (0,0)。")]
        public Vector2 brazier;
        public Facility[] facilities = Array.Empty<Facility>();
        public Resident[] residents = Array.Empty<Resident>();

        public static TownLayout Load(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id.Contains('/') || id.Contains('\\'))
                return null;
            return Resources.Load<TownLayout>(Directory + id);
        }

        public enum Service
        {
            Reserved,
            Equipment,
            Travel,
            Inn,
        }

        // The existing first line doubles as the midday greeting and a fallback for authors.
        [Serializable]
        public struct Greetings
        {
            public string morning,
                evening,
                night;

            public string At(TownPeriod period, string standard)
            {
                var line = period switch
                {
                    TownPeriod.Morning => morning,
                    TownPeriod.Evening => evening,
                    TownPeriod.Night => night,
                    _ => null,
                };
                return string.IsNullOrWhiteSpace(line) ? standard : line;
            }
        }

        [Serializable]
        public sealed class Facility
        {
            public string id,
                caption;
            public Service service;

            [Tooltip("街全体の左上を原点、右下を (1, 1) とするタップ範囲")]
            public Rect area;
            public Texture2D keeper;
            public string greeting;
            public Greetings greetings;

            [Tooltip(
                "主店では共通品と街の限定品を自動で入荷します。ここでは価格を変更し、2店目以降は商品を絞り込めます。"
            )]
            public Offer[] stock = Array.Empty<Offer>();

            [TownId]
            public string destination;
        }

        [Serializable]
        public struct Offer
        {
            [FormerlySerializedAs("weapon")]
            public ItemId item;

            [Min(0)]
            public int price;
        }

        [Serializable]
        public sealed class Resident
        {
            public string caption;
            public Texture2D portrait,
                poses;

            [Tooltip("全景の左上を原点とする足元の位置")]
            public Vector2 feet;

            [Range(.04f, .22f)]
            public float height = .1f;

            [Tooltip("3列それぞれの中央のX座標（元画像のピクセル）")]
            public Vector3 columnX;

            [Tooltip("3行それぞれの足元のY座標（元画像のピクセル）")]
            public Vector3 rowY;

            [Min(1)]
            public int frameSize = 404;
            public string[] dialogue = Array.Empty<string>();

            [Tooltip("時間帯ごとの最初の台詞。昼と空欄のときは Dialogue の先頭を使用します。")]
            public Greetings greetings;

            public string Line(int index, TownPeriod period) =>
                index == 0 ? greetings.At(period, dialogue[0]) : dialogue[index];

            [Tooltip("足元を 0 とした腰の高さ。上半身の動きの支点。")]
            [Range(.05f, .74f)]
            public float waist = .51f;

            [Range(1.5f, 7)]
            public float breathSeconds = 3.6f;

            [Tooltip("待機コマの両目の座標。左上原点、元画像のピクセル。使わない場合は 0。")]
            public Vector2 eyeA,
                eyeB;

            [Tooltip("広場に入ってから最初の仕草までの秒数。住民ごとにずらす。")]
            [Min(0)]
            public float initialDelay;
            public Gesture[] gestures = Array.Empty<Gesture>();

            public Rect FrameUV(int index)
            {
                float x = columnX[index % 3],
                    bottom = rowY[index / 3];
                float size = frameSize;
                return new Rect(
                    (x - size / 2) / poses.width,
                    1 - bottom / poses.height,
                    size / poses.width,
                    size / poses.height
                );
            }
        }

        [Serializable]
        public struct Gesture
        {
            public string name;
            public Key[] sequence;
        }

        [Serializable]
        public struct Key
        {
            [Range(0, 8)]
            public int frame;

            [Min(.05f)]
            public float seconds;
        }

        public string ValidationError()
        {
            if (originalLight < TownPeriod.Morning || originalLight > TownPeriod.Night)
                return "標準背景の時間帯に朝・昼・夕方・夜のいずれかを選んでください。";
            if (development < 0 || development > 999)
                return "発展度は 0 から 999 の範囲で指定してください。";
            if (!field)
                return "最初の出撃先を指定してください。";
            if (field.RequiresQuest)
                return "最初の出撃先は初期解放のフィールドにしてください。";
            var destinations = new HashSet<string>();
            foreach (var destination in Fields)
            {
                if (!destination || !destinations.Add(destination.routeId))
                    return "出撃先の未設定または識別子の重複を確認してください。";
                if (destination.ValidationError() is string fieldError)
                    return fieldError;
                if (
                    destination.RequiresQuest
                    && (
                        !quests
                        || quests.Find(destination.requiredQuest)?.routeId != destination.routeId
                    )
                )
                    return $"出撃先を解放する依頼を確認してください。{destination.title}";
            }
            if (quests && quests.ValidationError(this) is string questError)
                return questError;
            if (!scenery || string.IsNullOrWhiteSpace(title))
                return "背景と街の名前を指定してください。";
            var ids = new HashSet<string>();
            foreach (var site in facilities)
            {
                if (string.IsNullOrWhiteSpace(site.id) || !ids.Add(site.id))
                    return "各施設に重複しない ID を設定してください。";
                if (site.service != Service.Reserved && string.IsNullOrWhiteSpace(site.caption))
                    return site.id + " の看板に表示する名前を指定してください。";
                if (
                    site.area.width <= 0
                    || site.area.height <= 0
                    || site.area.x < 0
                    || site.area.y < 0
                    || site.area.xMax > 1.001f
                    || site.area.yMax > 1.001f
                )
                    return site.id + " のタップ範囲が全景の外です。";
                if (site.service == Service.Travel && string.IsNullOrEmpty(site.destination))
                    return site.id + " の行き先を指定してください。";
                if (site.service != Service.Equipment)
                    continue;
                if (!MarketCatalog.Shared)
                    return "MarketCatalog を指定してください。";
                if (MarketCatalog.Shared.ValidationError() is string stockError)
                    return stockError;
                if (MarketCatalog.Shared.Stock(this, site).Count == 0)
                    return site.id + " の商品を指定してください。";
                var items = new HashSet<ItemId>();
                foreach (var offer in site.stock)
                    if (
                        !items.Add(offer.item)
                        || offer.price < 0
                        || !MarketCatalog.Shared.CanSell(name, offer.item)
                    )
                        return site.id + " の商品と価格を確認してください。";
            }
            foreach (var npc in residents)
            {
                if (
                    string.IsNullOrWhiteSpace(npc.caption)
                    || !npc.poses
                    || !npc.portrait
                    || npc.dialogue.Length == 0
                    || Array.Exists(npc.dialogue, string.IsNullOrWhiteSpace)
                    || npc.feet.x < 0
                    || npc.feet.x > 1
                    || npc.feet.y < npc.height
                    || npc.feet.y > 1
                )
                    return "住民「"
                        + npc.caption
                        + "」の名前、画像、立ち位置、会話を確認してください。";
                for (int i = 0; i < 9; i++)
                {
                    Rect cell = npc.FrameUV(i);
                    if (
                        cell.x < -.001f
                        || cell.y < -.001f
                        || cell.xMax > 1.001f
                        || cell.yMax > 1.001f
                    )
                        return npc.caption + " のポーズ範囲が画像の外です。";
                }
                foreach (var gesture in npc.gestures)
                    if (
                        gesture.sequence == null
                        || gesture.sequence.Length == 0
                        || Array.Exists(
                            gesture.sequence,
                            k => k.frame < 0 || k.frame > 8 || k.seconds <= 0
                        )
                    )
                        return npc.caption + " の仕草のコマと秒数を確認してください。";
            }
            return null;
        }
    }
}
