using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;
using static Farland.Presentation.JourneyUI;

public sealed partial class BattleScreen
{
    void ReadCollection(Action open)
    {
        if (collection != null)
        {
            open();
            return;
        }
        OpenPage("レア装備", ShowJournal);
        StartCoroutine(
            ReadPage(
                "collection",
                json =>
                {
                    collection = JsonUtility.FromJson<Collection>(json);
                    open();
                }
            )
        );
    }

    void Artifact(string action, string choice, IEnumerable<Relic> materials = null)
    {
        string list = materials == null ? "" : string.Join(",", materials.Select(m => Q(m.id)));
        string fields = $"\"action\":{Q(action)},\"choice\":{Q(choice)},\"materials\":[{list}]";
        StartCoroutine(
            Transaction(
                "artifact",
                fields,
                _ =>
                {
                    collection = null;
                    ReadCollection(() =>
                    {
                        RelicBag();
                        Notice(
                            action switch
                            {
                                "exchange" => "新しい品を受け取りました。",
                                "melt" =>
                                    $"流星の鍵を {collection.rules.keys} 回分受け取りました。",
                                "donate" => "図鑑に奉納しました。図鑑から装飾を選べます。",
                                "stone" or "upgrade" => "装備を一段階強化しました。",
                                "plain" => "装飾を外しました。",
                                "cosmetic" => "称号・飾り・ラッシュの空の色を変更しました。",
                                _ => "持ち物を更新しました。",
                            }
                        );
                    });
                }
            )
        );
    }

    static string StatsLine(Relic item)
    {
        var g = item.Gear;
        var slot =
            g.Slot == EquipmentSlot.Weapon
                ? g.Kind switch
                {
                    WeaponKind.Hammer => "槌",
                    WeaponKind.Staff => "杖",
                    WeaponKind.Knife => "ナイフ",
                    WeaponKind.Spear => "槍",
                    _ => "剣",
                }
            : g.Slot == EquipmentSlot.Armor ? "防具"
            : "アクセサリ";
        return $"{slot}　{g.Element.Name()}属性　威力 {item.power}　重さ {item.weight}";
    }

    void RelicBag()
    {
        OpenPage("レア装備と強化", ShowJournal);
        Note(
            journalPage,
            $"{inventory.Gold:N0} G　　神鍛の輝石 {Trail.stones} 個",
            "journalAccent"
        );
        if (inventory.Relics.Length == 0)
            Note(journalPage, "星降る夜空に勝つとR、十六夜の滝ではSR以上の装備を入手できます。");
        foreach (
            var item in inventory
                .Relics.OrderByDescending(i => i.worn)
                .ThenBy(i => i.slot)
                .ThenByDescending(i => i.value)
        )
        {
            string status =
                (item.worn ? "　装備中" : "")
                + (item.locked ? "　保護" : "")
                + (item.traded ? "　取引済" : "");
            var b = ActionButton(
                journalPage,
                "relic_" + item.id,
                item.Caption + status + "\n" + StatsLine(item),
                () => RelicPage(item),
                "journalEntry"
            );
            b.EnableInClassList("isEquipped", item.worn);
        }
        Footer("bagBook", "装備図鑑と交換", () => Book());
    }

    void RelicPage(Relic r)
    {
        OpenPage(r.Caption, RelicBag);
        Note(journalPage, StatsLine(r), "journalHeading");
        Note(journalPage, r.flavor);
        ActionButton(
            journalPage,
            "relicWear",
            r.worn ? "装備を外して元の装備に戻す" : "装備する",
            () => Artifact(r.worn ? "remove" : "wear", r.id)
        );
        ActionButton(
            journalPage,
            "relicLock",
            r.locked ? "保護を解除" : "素材・出品から保護",
            () => Artifact(r.locked ? "unlock" : "lock", r.id)
        );
        if (r.Protected)
        {
            Note(journalPage, "装備中・保護中の品は強化、奉納、素材、交換、出品の対象外です。");
            return;
        }
        Action back = () => RelicPage(r);
        if (r.stage < 4)
        {
            string benefit = $"{r.name} +{r.stage + 1}　威力 {r.next_power}　重さ {r.next_weight}";
            Note(journalPage, benefit, "journalHeading");
            ActionButton(
                    journalPage,
                    "relicUpgrade",
                    $"素材 R {r.units} 個分 ＋ {r.cost:N0} G で強化",
                    () => Materials(r, false, back)
                )
                .SetEnabled(inventory.Gold >= r.cost);
            if (r.rank != "R")
                ActionButton(
                        journalPage,
                        "useStone",
                        "神鍛の輝石で強化",
                        () =>
                            Ask(
                                "輝石で強化",
                                "神鍛の輝石 1 個を消費します。\n→ " + benefit,
                                "強化する",
                                () => Artifact("stone", r.id),
                                back
                            )
                    )
                    .SetEnabled(Trail.stones > 0);
        }
        var type = collection.types.First(t => t.code == r.code);
        if (!type.donated)
            ActionButton(
                journalPage,
                "donate",
                "装備図鑑に奉納",
                () =>
                    Ask(
                        "装備図鑑に奉納",
                        $"{r.Caption} を手放し、称号「{r.name}の継承者」と枠、空の色を解放します。戦闘能力は変わりません。",
                        "奉納する",
                        () => Artifact("donate", r.id),
                        back
                    )
            );
        if (r.rank == "R")
            ActionButton(
                journalPage,
                "melt",
                "流星の鍵に変える",
                () =>
                    Ask(
                        "流星の鍵",
                        $"{r.Caption} を消費して、流星の鍵 {collection.rules.keys} 回分を入手します。",
                        "変換する",
                        () => Artifact("melt", r.id),
                        back
                    )
            );
        if (r.stage == 0 && !r.traded)
            ActionButton(journalPage, "offerRelic", "フリマに出品", () => Market(() => Sale(r)));
    }

    void Book(string rank = "R")
    {
        OpenPage("装備図鑑", ShowJournal);
        var types = collection.types.Where(t => t.rank == rank).ToArray();
        var tabs = Box(journalPage, "journalPair");
        foreach (string key in new[] { "R", "SR", "UR" })
            ActionButton(tabs, "rank" + key, key, () => Book(key))
                .EnableInClassList("isEquipped", rank == key);
        Note(
            journalPage,
            $"奉納　{types.Count(t => t.donated)} / {types.Length}",
            "journalHeading"
        );
        if (rank == "R")
            Note(
                journalPage,
                $"希望する品を選び、手持ちの R {collection.rules.exchange} 個と交換できます。"
            );
        foreach (var item in types)
            ActionButton(
                journalPage,
                "book_" + item.code,
                item.Caption + (item.donated ? "　奉納済" : "") + "\n" + StatsLine(item),
                () =>
                {
                    OpenPage(item.Caption, () => Book(rank));
                    Note(journalPage, StatsLine(item), "journalHeading");
                    Note(journalPage, item.flavor);
                    if (item.donated)
                        ActionButton(
                            journalPage,
                            "useCosmetic",
                            "称号・枠・空の色を使う",
                            () => Artifact("cosmetic", item.code)
                        );
                    if (rank == "R")
                        ActionButton(
                            journalPage,
                            "exchange",
                            "この品と交換",
                            () => Materials(item, true, () => Book(rank))
                        );
                },
                "journalEntry"
            );
    }

    void Materials(Relic target, bool exchange, Action back)
    {
        int units = exchange ? collection.rules.exchange : target.units;
        var materials = inventory
            .Relics.Where(r =>
                r.id != target.id
                && !r.Protected
                && (
                    exchange
                        ? r.rank == "R"
                        : target.rank != "R" || r.slot == target.slot && r.rank == "R"
                )
            )
            .ToList();
        var selected = new HashSet<Relic>();
        void Show()
        {
            OpenPage(exchange ? "交換素材を選択" : "強化素材を選択", back);
            string prize = exchange
                ? target.Caption
                : $"{target.name} +{target.stage + 1}　威力 {target.next_power}　重さ {target.next_weight}";
            Note(journalPage, "入手　" + prize, "journalHeading");
            Note(
                journalPage,
                exchange ? "選んだRを消費します。"
                    : target.rank == "R" ? "同じ部位のRを選んでください。"
                    : "SRはR 5個分、URはR 20個分です。"
            );
            var status = Note(journalPage, "", "journalAccent");
            var apply = Footer(
                "reviewMaterials",
                "内容を確認",
                () =>
                {
                    string names = string.Join("\n", selected.Select(m => "・" + m.Caption));
                    Ask(
                        "最終確認",
                        "失う品\n"
                            + names
                            + (exchange ? "" : $"\n{target.cost:N0} G")
                            + "\n\n入手\n"
                            + prize,
                        exchange ? "交換する" : "強化する",
                        () =>
                            Artifact(
                                exchange ? "exchange" : "upgrade",
                                exchange ? target.code : target.id,
                                selected
                            ),
                        Show
                    );
                }
            );
            void UpdateCount()
            {
                int total = selected.Sum(i => i.value);
                status.text =
                    $"素材　{total} / {units}" + (exchange ? "" : $"　　 {target.cost:N0} G");
                apply.SetEnabled(total == units);
            }
            foreach (var candidate in materials)
            {
                Button b = null;
                b = ActionButton(
                    journalPage,
                    "material_" + candidate.id,
                    candidate.Caption + $"　　 R {candidate.value} 個分",
                    () =>
                    {
                        if (!selected.Remove(candidate))
                            selected.Add(candidate);
                        b.EnableInClassList("isEquipped", selected.Contains(candidate));
                        UpdateCount();
                    },
                    "journalEntry"
                );
                b.EnableInClassList("isEquipped", selected.Contains(candidate));
            }
            if (materials.Count == 0)
                Note(journalPage, "選べる素材がありません。装備中・保護中の品は使用できません。");
            UpdateCount();
        }
        Show();
    }

    void Market() => Market(null);

    void Market(Action whenLoaded)
    {
        OpenPage("フリマ", ShowJournal);
        StartCoroutine(
            ReadPage(
                "market",
                json =>
                {
                    market = JsonUtility.FromJson<RelicMarket>(json);
                    if (whenLoaded != null && market.linked)
                    {
                        whenLoaded();
                        return;
                    }
                    var rules = market.rules;
                    Note(
                        journalPage,
                        $"所持金　{inventory.Gold:N0} G　　購入枠　{market.quota} / {rules.purchases}",
                        "journalAccent"
                    );
                    Note(
                        journalPage,
                        $"購入は直近 {rules.rolling_days} 日で {rules.purchases} 個まで。取引した品と強化済みの品は出品できません。同じIPアドレスでの購入はできません。"
                    );
                    if (!market.linked)
                    {
                        Note(
                            journalPage,
                            "出品と購入にはメール認証済みのアカウントと有効な接続情報が必要です。"
                        );
                        ActionButton(journalPage, "linkAccount", "メール連携", LinkAccount);
                    }
                    foreach (var listing in market.listings)
                    {
                        var t = collection.types.FirstOrDefault(x => x.code == listing.code);
                        if (t == null)
                            continue;
                        string action =
                            listing.proceeds > 0 ? "collect"
                            : listing.own ? "return"
                            : "buy";
                        string price = $"{listing.price:N0} G";
                        string status =
                            action == "collect" ? $"売上 {listing.proceeds:N0} G"
                            : listing.seconds <= 0 ? "期限切れ"
                            : $"{price}　あと {(listing.seconds + 3599) / 3600} 時間";
                        string button = action switch
                        {
                            "collect" => "売上を受け取る",
                            "return" => "品を引き取る",
                            _ => "購入する",
                        };
                        string message = action switch
                        {
                            "collect" => $"手数料を引いた {listing.proceeds:N0} G を受け取ります。",
                            "return" => "出品を終了し、持ち物に戻します。",
                            _ => $"{StatsLine(t)}\n\n{price} で購入します。再出品はできません。",
                        };
                        ActionButton(
                                journalPage,
                                "listing_" + listing.id,
                                (listing.own ? "自分の出品　" : "") + t.Caption + "\n" + status,
                                () =>
                                    Ask(
                                        t.Caption,
                                        message,
                                        button,
                                        () => Trade(action, listing.id),
                                        Market
                                    ),
                                "journalEntry"
                            )
                            .SetEnabled(
                                listing.own
                                    || market.linked
                                        && market.quota > 0
                                        && inventory.Gold >= listing.price
                            );
                    }
                    if (market.listings.Length == 0)
                        Note(
                            journalPage,
                            "現在、出品されている装備はありません。",
                            "journalHeading"
                        );
                    Footer("listingsRefresh", "更新", Market).AddToClassList("quiet");
                    Footer("newListing", "出品する", Sellable).SetEnabled(market.linked);
                }
            )
        );
    }

    void LinkAccount()
    {
        OpenPage("メール連携", Market);
        Note(
            journalPage,
            "この冒険者にメールアドレスを連携します。届いたメールのリンクで確認した後、フリマを開き直してください。"
        );
        var text = new TextField
        {
            name = "linkEmail",
            maxLength = 254,
            keyboardType = TouchScreenKeyboardType.EmailAddress,
        };
        journalPage.Add(text);
        Footer(
            "requestLink",
            "確認メールを送る",
            () =>
            {
                var email = text.value?.Trim();
                if (string.IsNullOrWhiteSpace(email) || !email.Contains("@") || Cloud == null)
                {
                    Notice("メールアドレスと接続状態をご確認ください。");
                    return;
                }
                Busy(true);
                StartCoroutine(
                    Cloud.LinkEmail(
                        email,
                        ok =>
                        {
                            Busy(false);
                            text.value = "";
                            Notice(
                                ok
                                    ? "確認メールを送信しました。"
                                    : "送信に失敗しました。メールアドレスと接続状態をご確認ください。"
                            );
                        }
                    )
                );
            }
        );
    }

    void Sellable()
    {
        OpenPage("出品する品を選択", Market);
        var r = market.rules;
        Note(
            journalPage,
            $"同時に {r.concurrent} 件、{r.listing_hours} 時間に1回。販売期間は {r.lifetime_days} 日、手数料は {r.fee_percent}% です。"
        );
        if (market.wait_seconds > 0)
        {
            Notice($"次の出品まで {(market.wait_seconds + 59) / 60} 分");
            return;
        }
        var items = inventory.Relics.Where(i => !i.Protected && !i.traded && i.stage == 0).ToList();
        if (items.Count == 0)
            Note(journalPage, "出品できる装備がありません。");
        foreach (var item in items)
            ActionButton(
                journalPage,
                "sale_" + item.id,
                item.Caption + "\n" + StatsLine(item),
                () => Sale(item),
                "journalEntry"
            );
    }

    void Sale(Relic item)
    {
        OpenPage("出品価格", Sellable);
        Note(journalPage, item.Caption, "journalHeading");
        Note(journalPage, $"{item.min_price:N0} 〜 {item.max_price:N0} G");
        var price = new TextField
        {
            name = "listingPrice",
            value = item.min_price.ToString(),
            maxLength = 10,
            keyboardType = TouchScreenKeyboardType.NumberPad,
        };
        journalPage.Add(price);
        Footer(
            "checkPrice",
            "取引内容を確認",
            () =>
            {
                if (
                    !int.TryParse(price.value, out int amount)
                    || amount < item.min_price
                    || amount > item.max_price
                )
                {
                    Notice("範囲内の整数で指定してください。");
                    return;
                }
                var r = market.rules;
                long net = amount * (100L - r.fee_percent) / 100;
                Ask(
                    "出品内容の確認",
                    $"{item.Caption}\n出品額　{amount:N0} G\n手数料　{r.fee_percent}%\n受取額　{net:N0} G\n\n{r.lifetime_days} 日間または取り下げるまで持ち物から預けます。",
                    "出品する",
                    () => Trade("list", item.id, amount),
                    () => Sale(item)
                );
            }
        );
    }

    void Trade(string action, string id, int price = 0)
    {
        string fields = $"\"action\":{Q(action)},\"choice\":{Q(id)},\"price\":{price}";
        StartCoroutine(Transaction("trade", fields, _ => Market()));
    }
}
