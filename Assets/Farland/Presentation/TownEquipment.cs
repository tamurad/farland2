using System;
using System.Collections.Generic;
using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Farland.Presentation
{
    internal static class EquipmentText
    {
        public static string Name(this Element element) =>
            element switch
            {
                Element.Fire => "火",
                Element.Water => "水",
                Element.Wind => "風",
                Element.Light => "光",
                Element.Dark => "闇",
                _ => "無",
            };

        public static string Name(this EquipmentSlot slot) =>
            slot switch
            {
                EquipmentSlot.Weapon => "武器",
                EquipmentSlot.Armor => "防具",
                EquipmentSlot.Accessory => "アクセサリ",
                _ => throw new ArgumentOutOfRangeException(nameof(slot)),
            };

        public static string Name(this WeaponKind kind) =>
            kind switch
            {
                WeaponKind.Sword => "剣",
                WeaponKind.Knife => "ナイフ",
                WeaponKind.Hammer => "槌",
                WeaponKind.Spear => "槍",
                WeaponKind.Staff => "杖",
                _ => throw new ArgumentOutOfRangeException(nameof(kind)),
            };

        public static string Effect(this Gear item, Element personal = Element.Neutral)
        {
            var power = item.PowerFor(personal);
            return item.Bonus switch
            {
                AccessoryEffect.Attack => $"攻撃 +{power}",
                AccessoryEffect.Faith => $"信仰 +{power}",
                AccessoryEffect.Accuracy => $"命中 +{power}%",
                AccessoryEffect.Defense => $"防御 +{power}",
                _ when item.Slot == EquipmentSlot.Armor => $"防御 +{power}",
                _ => $"威力 {power}",
            };
        }
    }

    internal sealed partial class TownScreen
    {
        // Shop and inventory share the same rows. Only the latter can modify a loadout.
        void EnterShop(TownLayout.Facility shop, bool fromStatus = false)
        {
            OpenGear(
                shop,
                fromStatus ? "ステータスに戻る" : "広場に戻る",
                fromStatus ? OpenStatus : () => Home(),
                guide.Suggestion(map, shop)
            );
        }

        void OpenGear(
            TownLayout.Facility shop,
            string backLabel,
            Action back,
            ItemId item = ItemId.None,
            bool fromShop = false
        )
        {
            Show(false);
            AddToClassList("viewGear");
            new GearBrowser(this, shop, backLabel, back, item, fromShop);
        }

        sealed class GearBrowser
        {
            readonly TownScreen page;
            readonly TownLayout.Facility shop;
            readonly MarketCatalog catalog = MarketCatalog.Shared;
            readonly MarketCatalog.Market market;
            readonly List<TownLayout.Offer> stock = new();
            readonly Dictionary<EquipmentSlot, Button> tabs = new();
            readonly VisualElement filters,
                headings,
                preview,
                actions;
            readonly Label funds,
                note;
            readonly string backLabel;
            readonly Action back;
            readonly bool fromShop;
            readonly ScrollView list;
            readonly string greeting;
            TownInventory Bag => page.bag;
            EquipmentSlot slot;
            Button selectedRow;
            ItemId selectedId;
            WeaponKind? weaponFilter;
            bool localOnly;

            public GearBrowser(
                TownScreen page,
                TownLayout.Facility shop,
                string backLabel,
                Action back,
                ItemId item,
                bool fromShop
            )
            {
                this.page = page;
                this.shop = shop;
                this.backLabel = backLabel;
                this.fromShop = fromShop;
                this.back = back;
                market = catalog.Find(page.Id);
                if (shop != null)
                    stock = catalog.Stock(page.map, shop);
                else
                    foreach (var gear in Gear.All)
                        if (Bag.Owns(gear.Id))
                            stock.Add(new TownLayout.Offer { item = gear.Id });

                var panel = page.options;
                var banner = Box(panel, "gearBanner");
                var face = Box(banner, "gearPortrait");
                face.generateVisualContent += ctx =>
                {
                    if (shop?.keeper)
                        TownArt.Portrait(ctx, shop.keeper, new Rect(0, 0, 1, 1));
                    else
                        page.DrawHero(ctx);
                };
                var heading = Box(banner, "gearHeading");
                var line = Box(heading, "gearTitleLine");
                Text(line, shop?.caption ?? "持ち物", "gearTitle");
                var purse = Box(line, "gearPurse");
                page.Icon(purse, 5, 39);
                funds = Text(purse, page.wallet.text, "gearWallet");
                string location =
                    market == null || shop == null || string.IsNullOrWhiteSpace(market.specialties)
                        ? page.Title
                        : $"{page.Title}　{market.element.Name()}属性　得意な武器　{market.specialties}";
                Text(
                    heading,
                    shop == null
                        ? $"{Bag.PlayerName}　Lv. {Bag.Stats.Level}　{Bag.Stats.JobName}"
                        : location,
                    "gearLocation"
                );
                greeting =
                    shop == null
                        ? "装備や売却をする品を選んでください。"
                        : shop.greetings.At(page.stage.Period, shop.greeting);
                note = Text(heading, greeting, "storeNote");

                var slots = Box(panel, "slots");
                foreach (EquipmentSlot tab in Enum.GetValues(typeof(EquipmentSlot)))
                {
                    var button = Choice(slots, "slot" + tab, "", () => ChangeSlot(tab));
                    string title = tab.Name();
                    if (shop != null)
                    {
                        int count = MarketCatalog.CountInSlot(stock, tab);
                        title += $" <size=24>{count}品</size>";
                    }
                    Text(button, title, "slotName");
                    Text(button, "", "wornName");
                    tabs.Add(tab, button);
                }

                var content = Box(panel, "gearContent");
                var table = Box(content, "gearTable");
                filters = Box(table, "gearFilters");
                headings = Box(table, "columnTitles");
                list = new ScrollView(ScrollViewMode.Vertical)
                {
                    name = "stockList",
                    horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                    verticalScrollerVisibility = ScrollerVisibility.Auto,
                    touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped,
                };
                list.verticalScroller.style.width = 12;
                table.Add(list);
                preview = Box(content, "gearPreview");
                actions = Box(panel, "gearActions");
                actions.EnableInClassList("inventory", shop == null);
                // A shop can list inexpensive accessories before weapons in the catalog.
                var initial = Gear.Find(item)?.Slot ?? EquipmentSlot.Weapon;
                if (stock.Count > 0 && !stock.Exists(o => Gear.Find(o.item).Slot == initial))
                    initial = Gear.Find(stock[0].item).Slot;
                ChangeSlot(initial, item);
                if (
                    shop != null
                    && initial == EquipmentSlot.Weapon
                    && Bag.Needs(RecruitLesson.WeaponStyles)
                )
                    CompareWeapons();
            }

            void UpdateTabs()
            {
                var current = Bag.Equipment;
                foreach (var pair in tabs)
                {
                    pair.Value.EnableInClassList("selected", pair.Key == slot);
                    pair.Value.Q<Label>("wornName").text = current.At(pair.Key)?.Name ?? "未装備";
                }
            }

            void CompareWeapons()
            {
                page.WeaponStyles(() =>
                {
                    int index = stock.FindIndex(o => o.item == selectedId);
                    if (index >= 0)
                        Select(stock[index]);
                });
            }

            void ChangeSlot(EquipmentSlot tab, ItemId prefer = ItemId.None)
            {
                slot = tab;
                weaponFilter = null;
                localOnly = false;
                UpdateTabs();
                headings.Clear();
                Text(headings, tab.Name() + "名", "columnName");
                if (tab == EquipmentSlot.Weapon)
                    Text(headings, "武器種", "columnKind");
                Text(headings, "属性", "columnElement");
                Text(
                        headings,
                        tab switch
                        {
                            EquipmentSlot.Weapon => "威力",
                            EquipmentSlot.Armor => "防御",
                            _ => "効果",
                        },
                        "columnPower"
                    )
                    .EnableInClassList("bonus", tab == EquipmentSlot.Accessory);
                Text(headings, "重さ", "columnWeight");
                Text(headings, shop == null ? "状態" : "価格", "columnPrice");
                Filter(prefer == ItemId.None ? Bag.Equipment.Get(tab) : prefer);
            }

            void Filter(ItemId prefer, WeaponKind? family = null, bool exclusive = false)
            {
                weaponFilter = family;
                localOnly = exclusive;
                var offers = stock.FindAll(o => Gear.Find(o.item).Slot == slot);
                filters.Clear();
                void FilterButton(
                    string id,
                    string label,
                    WeaponKind? kind,
                    bool local,
                    bool available
                )
                {
                    var button = Choice(filters, id, label, () => Filter(selectedId, kind, local));
                    button.EnableInClassList(
                        "selected",
                        local == localOnly && kind == weaponFilter
                    );
                    button.SetEnabled(available);
                }
                FilterButton("allGear", "すべて", null, false, true);
                FilterButton(
                    "localGear",
                    "限定",
                    null,
                    true,
                    offers.Exists(o => catalog.Origin(o.item) != null)
                );
                if (slot == EquipmentSlot.Weapon)
                    foreach (WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))
                        if (offers.Exists(o => Gear.Find(o.item).Kind == kind))
                            FilterButton("kind" + kind, kind.Name(), kind, false, true);
                if (shop != null && slot == EquipmentSlot.Weapon)
                    Choice(filters, "compareWeapons", "比較表", CompareWeapons);
                if (localOnly)
                    offers.RemoveAll(o => catalog.Origin(o.item) == null);
                if (weaponFilter.HasValue)
                    offers.RemoveAll(o => Gear.Find(o.item).Kind != weaponFilter.Value);

                offers.Sort(
                    (left, right) =>
                    {
                        int cmp =
                            shop != null
                                ? left.price.CompareTo(right.price)
                                : Gear.Find(left.item).Kind.CompareTo(Gear.Find(right.item).Kind);
                        if (cmp == 0)
                            cmp = Gear.Find(left.item).Power.CompareTo(Gear.Find(right.item).Power);
                        return cmp != 0 ? cmp : left.item.CompareTo(right.item);
                    }
                );
                list.Clear();
                list.scrollOffset = Vector2.zero;
                selectedRow = null;
                selectedId = ItemId.None;
                if (offers.Count == 0)
                {
                    Text(
                        list,
                        shop == null
                            ? $"{slot.Name()}をまだ持っていません。"
                            : $"この店では{slot.Name()}を扱っていません。",
                        "noGear"
                    );
                    preview.Clear();
                    preview.style.display = DisplayStyle.None;
                    actions.Clear();
                    Choice(actions, "back", backLabel, back);
                    note.text = greeting;
                    note.RemoveFromClassList("success");
                    return;
                }
                foreach (var offer in offers)
                    Row(offer);
                var selection = offers.FindIndex(o => o.item == prefer);
                Select(offers[Math.Max(0, selection)]);
            }

            static string RowId(ItemId id) => "item" + (int)id;

            void Row(TownLayout.Offer offer)
            {
                var item = Gear.Find(offer.item);
                var row = Choice(list, RowId(item.Id), "", () => Select(offer));
                row.AddToClassList("stock");
                row.EnableInClassList("alternate", list.childCount % 2 == 0);
                var name = Box(row, "columnName");
                page.ItemIcon(name, item, 46);
                Text(name, item.Name, "itemName")
                    .EnableInClassList("longName", item.Name.Length >= 7);
                if (catalog.Origin(item.Id) != null)
                    Text(name, "限定", "localTag");
                if (slot == EquipmentSlot.Weapon)
                    Text(row, item.Kind.Name(), "columnKind");
                Text(row, item.Element.Name(), "columnElement")
                    .AddToClassList("tone" + item.Element);
                bool bonus = slot == EquipmentSlot.Accessory;
                Text(row, bonus ? item.Effect() : item.Power.ToString(), "columnPower")
                    .EnableInClassList("bonus", bonus);
                Text(row, item.Weight.ToString(), "columnWeight");
                var price = Text(row, "", "price");
                price.AddToClassList("rowPrice");
                UpdatePrice(offer, price);
            }

            void UpdatePrice(TownLayout.Offer offer, Label price)
            {
                bool worn = Bag.Equipment.At(slot) == Gear.Find(offer.item);
                bool owned = Bag.Owns(offer.item);
                price.text =
                    worn ? "装備中"
                    : owned ? "所持"
                    : $"{offer.price:N0} G";
                price.EnableInClassList("largePrice", !owned && offer.price >= 1000000);
                price.EnableInClassList("unavailable", !owned && Bag.Gold < offer.price);
                price.EnableInClassList("worn", worn);
                price.EnableInClassList("owned", owned && !worn);
            }

            void Select(TownLayout.Offer offer, string message = null, bool starterEquipped = false)
            {
                var gear = Gear.Find(offer.item);
                selectedId = gear.Id;
                selectedRow?.RemoveFromClassList("selected");
                var row = selectedRow = list.Q<Button>(RowId(gear.Id));
                row.AddToClassList("selected");
                if (row.layout.height > 0)
                    list.ScrollTo(row);
                else if (list.contentContainer[0] != row)
                {
                    void ScrollAfterLayout(GeometryChangedEvent evt)
                    {
                        row.UnregisterCallback<GeometryChangedEvent>(ScrollAfterLayout);
                        row.schedule.Execute(() =>
                        {
                            if (selectedRow == row && list.scrollOffset.y <= 0)
                                list.ScrollTo(row);
                        });
                    }
                    row.RegisterCallback<GeometryChangedEvent>(ScrollAfterLayout);
                }

                var current = Bag.Equipment;
                bool worn = current.At(slot) == gear;
                bool remove = shop == null && worn && slot != EquipmentSlot.Weapon;
                bool owned = Bag.Owns(gear.Id);
                var next = current.With(slot, remove ? ItemId.None : gear.Id);
                note.text = message ?? (remove ? "外したときの変化を表示しています。" : greeting);
                note.EnableInClassList("success", message != null);
                preview.Clear();
                preview.style.display = DisplayStyle.Flex;
                page.Comparison(preview, gear, current, next, catalog.Origin(gear.Id));

                actions.Clear();
                if (starterEquipped && !Bag.Needs(RecruitLesson.StarterKit))
                    Choice(actions, "back", "広場に戻る", () => page.Home());
                else
                    Choice(actions, "back", backLabel, back);
                if (shop == null)
                {
                    int? price = Bag.SellPrice(gear.Id);
                    var sell = Choice(
                        actions,
                        "sell",
                        price >= 100000 ? $"売却\n<size=24>{price:N0} G</size>"
                            : price.HasValue ? $"売却　{price:N0} G"
                            : "売却不可",
                        () => ConfirmSale(offer, gear)
                    );
                    sell.SetEnabled(price.HasValue);
                    if (!price.HasValue && message == null)
                        note.text =
                            !worn
                                ? "レア装備を外すとこの品に戻ります。売るには先に別の品を装備してください。"
                            : slot == EquipmentSlot.Weapon
                                ? "装備中の武器は売却できません。別の武器に持ち替えてください。"
                            : "装備中の品は売却できません。外してから売却してください。";
                }
                if (shop != null && owned)
                {
                    Choice(
                        actions,
                        "toInventory",
                        "持ち物で見る",
                        () =>
                            page.OpenGear(
                                null,
                                "お店に戻る",
                                () =>
                                {
                                    var next =
                                        page.guide.StarterOffer(page.map, shop)?.item
                                        ?? page.guide.HuntUpgrade(page.map)?.Id
                                        ?? gear.Id;
                                    page.OpenGear(
                                        shop,
                                        backLabel,
                                        back,
                                        Bag.Owns(next) ? gear.Id : next
                                    );
                                },
                                gear.Id,
                                true
                            )
                    );
                    page.guide.GearSelection(actions, offer, true, page.map);
                    page.guide.LocalStock(page.options, page.Id, localOnly, gear);
                    return;
                }
                bool enough = Bag.Gold >= offer.price;
                string label =
                    shop != null ? (enough ? $"購入する　{offer.price:N0} G" : "所持金不足")
                    : remove ? "装備を外す"
                    : worn ? "装備中"
                    : "装備する";
                var action = Choice(
                    actions,
                    shop != null ? "buy" : "equip",
                    label,
                    () =>
                    {
                        bool guided =
                            shop == null
                            && !worn
                            && page.guide.StarterOffer(page.map, only: slot)?.item == gear.Id;
                        bool ok =
                            shop != null
                                ? Bag.TryBuy(page.map, shop.id, gear.Id)
                                : Bag.TryEquip(slot, remove ? ItemId.None : gear.Id);
                        if (!ok)
                            return;
                        if (shop != null)
                            page.cue("Purchase");
                        else if (!remove)
                            page.cue("Equip");
                        page.wallet.text = funds.text = $"{Bag.Gold:N0} G";
                        UpdateTabs();
                        foreach (var entry in stock)
                        {
                            var cell = list.Q<Button>(RowId(entry.item));
                            if (cell != null)
                                UpdatePrice(entry, cell.Q<Label>("price"));
                        }
                        Select(
                            offer,
                            gear.Name
                                + (
                                    shop != null
                                        ? $"を購入　{market.owner.Name()}の国庫 ＋{offer.price:N0} G"
                                    : remove ? "を外しました。"
                                    : "を装備しました。"
                                ),
                            guided
                        );
                    }
                );
                action.SetEnabled(shop != null ? enough : remove || !worn);
                if (
                    starterEquipped
                    && page.guide.StarterOffer(page.map) is { } nextStarter
                    && !Bag.Owns(nextStarter.item)
                    && fromShop
                )
                    page.guide.NextStarter(actions, nextStarter);
                else if (
                    fromShop
                    && worn
                    && page.guide.HuntUpgrade(page.map) is { } nextHunt
                    && !Bag.Owns(nextHunt.Id)
                )
                    page.guide.NextHuntItem(actions, nextHunt);
                else
                    page.guide.GearSelection(actions, offer, shop != null, page.map);
                if (shop != null)
                    page.guide.LocalStock(page.options, page.Id, localOnly, gear);
            }

            void ConfirmSale(TownLayout.Offer offer, Gear gear)
            {
                if (shop != null || Bag.SellPrice(gear.Id) is not int price)
                    return;
                preview.Clear();
                note.RemoveFromClassList("success");
                page.guide.Hide();
                note.text = "購入価格の半額で売却します。";
                var confirmation = Box(preview, "saleDetails");
                var line = Box(confirmation, "saleItem");
                page.ItemIcon(line, gear, 60);
                Text(line, gear.Name, "saleName");
                Text(confirmation, $"{price:N0} G で売却しますか？", "saleQuestion");
                Text(
                    confirmation,
                    $"所持金　{Bag.Gold:N0} G　→　{(long)Bag.Gold + price:N0} G",
                    "saleBalance"
                );
                Text(confirmation, "持ち物からなくなります。", "saleEffect");
                actions.Clear();
                Choice(actions, "cancelSale", "キャンセル", () => Select(offer));
                var confirm = Choice(
                    actions,
                    "confirmSale",
                    "売却する",
                    () =>
                    {
                        if (Bag.SellPrice(gear.Id) != price || !Bag.TrySell(gear.Id))
                        {
                            Select(offer);
                            note.text = "売却できませんでした。";
                            return;
                        }
                        page.wallet.text = funds.text = $"{Bag.Gold:N0} G";
                        stock.RemoveAll(o => o.item == gear.Id);
                        UpdateTabs();
                        bool keepFilter = stock.Exists(o =>
                            Gear.Find(o.item).Slot == slot
                            && (!localOnly || catalog.Origin(o.item) != null)
                            && (
                                !weaponFilter.HasValue
                                || Gear.Find(o.item).Kind == weaponFilter.Value
                            )
                        );
                        Filter(
                            Bag.Equipment.Get(slot),
                            keepFilter ? weaponFilter : null,
                            keepFilter && localOnly
                        );
                        note.text = $"{gear.Name}を売却　＋{price:N0} G";
                        note.AddToClassList("success");
                    }
                );
                if (Bag.Gold > int.MaxValue - price)
                {
                    note.text = "所持金の上限を超えるため売却できません。";
                    confirm.SetEnabled(false);
                }
            }
        }

        void ItemIcon(VisualElement parent, Gear item, int size = 61)
        {
            if (item.Slot == EquipmentSlot.Weapon)
                Icon(parent, (int)item.Kind, size);
            else if (item.Slot == EquipmentSlot.Armor)
                Icon(
                    parent,
                    item.Weight <= 2 ? 2
                        : item.Weight <= 7 ? 0
                        : 1,
                    size,
                    true
                );
            else if (item.Bonus == AccessoryEffect.Defense)
                DrawIcon(
                    parent,
                    size,
                    charms,
                    new Rect(item.Element == Element.Neutral ? 0 : .5f, 0, .5f, 1)
                );
            else
                Icon(
                    parent,
                    item.Bonus == AccessoryEffect.Attack ? 3
                        : item.Bonus == AccessoryEffect.Faith ? 4
                        : 5,
                    size,
                    true
                );
        }

        void Comparison(
            VisualElement options,
            Gear gear,
            Loadout current,
            Loadout preview,
            MarketCatalog.Market origin
        )
        {
            var before = map.Preview(bag.Stats, current);
            var after = map.Preview(bag.Stats, preview);
            var detail = Box(options, "itemDetail");
            Text(detail, gear.Name, "gearName");
            var kind = gear.Slot == EquipmentSlot.Weapon ? gear.Kind.Name() : gear.Slot.Name();
            Text(detail, $"{kind}・{gear.Element.Name()}属性", "gearElement")
                .AddToClassList("tone" + gear.Element);
            var personal = bag.PersonalElement;
            Text(detail, gear.Effect(personal), "gearEffect")
                .EnableInClassList("matchingElement", gear.Matches(personal));
            Text(detail, $"重さ {gear.Weight}", "gearWeight");

            var story = Box(options, "itemStory");
            Text(story, origin == null ? "共通品" : origin.title + "\n限定", "marketName")
                .EnableInClassList("local", origin != null);
            Text(story, gear.Flavor.Insert(gear.Flavor.IndexOf('。') + 1, "\n"), "flavor");
            var rates = Box(options, "rates");
            Stat(rates, "総重量", current.Weight, preview.Weight, lowerBetter: true);
            Stat(rates, "速さ", before.Speed, after.Speed);
            Stat(rates, "命中率", before.HitRate, after.HitRate, "%");
            Stat(rates, "自動回避率", before.DodgeRate, after.DodgeRate, "%");

            var attacks = Box(options, "attacks");
            Stat(attacks, "攻撃", before.Attack, after.Attack);
            Stat(attacks, "会心率", before.CriticalRate, after.CriticalRate, "%");
            Stat(attacks, "会心倍率", before.CriticalDamage, after.CriticalDamage, "%");
            Stat(
                attacks,
                "攻撃相性",
                CombatStats.Affinity(current.AttackElement, after.RivalElement),
                CombatStats.Affinity(preview.AttackElement, after.RivalElement),
                "%"
            );

            var results = Box(options, "results");
            Stat(results, "スキル倍率", before.SkillMultiplier, after.SkillMultiplier, "%");
            Stat(results, "防御", before.Defense, after.Defense);
            Stat(results, "信仰", before.Faith, after.Faith);
            Stat(
                results,
                "被弾倍率",
                CombatStats.Affinity(after.RivalElement, current.DefenseElement),
                CombatStats.Affinity(after.RivalElement, preview.DefenseElement),
                "%",
                lowerBetter: true
            );

            string info;
            if (gear.Slot == EquipmentSlot.Weapon)
            {
                string source = gear.Kind == WeaponKind.Staff ? "知力" : "基礎攻撃";
                string extra = after.AttackBonus == 0 ? "" : $" ＋ 補正 {after.AttackBonus}";
                info =
                    after.Terrain == 100
                        ? $"{source} {after.BaseAttack} ＋ 威力 {gear.PowerFor(personal)}{extra} ＝ {after.Attack}"
                        : $"（{source} {after.BaseAttack} ＋ 威力 {gear.PowerFor(personal)}{extra}）× 街 {after.Terrain}% ＝ {after.Attack}";
            }
            else if (
                gear.Slot == EquipmentSlot.Accessory
                && preview.Accessory != null
                && gear.Element != Element.Neutral
                && preview.Weapon.Element == Element.Neutral
            )
                info = $"{preview.Weapon.Name}に{preview.AttackElement.Name()}属性を付与";
            else
                info = $"基礎速さ {bag.Stats.Speed} − 総重量 {preview.Weight}（下限 {CombatStats.SpeedFloor}）";
            Text(
                options,
                gear.Matches(personal)
                    ? $"{personal.Name()}属性一致　{gear.Effect()} → {gear.Effect(personal)}　（{(gear.Slot == EquipmentSlot.Accessory ? "1.5" : "1.2")}倍）"
                    : $"{map.PreviewFoe.Name}・{after.RivalElement.Name()}属性・速さ {after.RivalSpeed}\n{info}",
                "gearHint"
            );
        }

        static void Stat(
            VisualElement parent,
            string title,
            int oldValue,
            int value,
            string suffix = "",
            bool lowerBetter = false
        )
        {
            string result = $"{value}{suffix}";
            if (value != oldValue)
            {
                string color = (value < oldValue) == lowerBetter ? "#79e7c8" : "#ff9584";
                result = $"{oldValue} → <color={color}>{result}</color>";
            }
            Metric(parent, title, result);
        }

        static void Metric(VisualElement parent, string title, string result, string id = "metric")
        {
            var column = Box(parent, id);
            column.AddToClassList("metric");
            Text(column, title, "metricTitle");
            Text(column, result, "metricValue");
        }
    }
}
