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
    void ReadAtlas(Action open)
    {
        if (atlas != null)
        {
            open();
            return;
        }
        OpenPage("探索録", ShowJournal);
        StartCoroutine(
            ReadPage(
                "atlas",
                json =>
                {
                    atlas = JsonUtility.FromJson<Atlas>(json);
                    open();
                }
            )
        );
    }

    string SiteName(string id) =>
        string.IsNullOrEmpty(id)
            ? "道の終わり"
            : atlas?.places.FirstOrDefault(p => p.id == id)?.name ?? "道の終わり";

    void StarMap()
    {
        OpenPage("星図と通った道", ShowJournal);
        var sites = atlas.places.Where(s => s.stars < 7).ToArray();
        int n = sites.Count(s => s.visits > 0);
        Note(
            journalPage,
            $"踏破  {n} / {sites.Length}　　 通った道  {atlas.paths.Length} 本",
            "journalAccent"
        );
        var map = Box(journalPage, "constellation");
        map.generateVisualContent += ctx => JourneyArt.Map(ctx, sites, atlas.paths);
        foreach (var site in sites)
        {
            var pos = JourneyArt.Location(site.pos);
            var dot = ActionButton(
                map,
                "node" + site.pos,
                site.visits > 0 ? site.pos.ToString() : "?",
                () => SiteDetails(site),
                "mapNode"
            );
            dot.style.left = Length.Percent(pos.x);
            dot.style.top = Length.Percent(pos.y);
            dot.EnableInClassList("visited", site.visits > 0);
        }
        Note(journalPage, "星をタップして、足跡と予兆を確認できます。");
        foreach (var site in sites)
        {
            string caption =
                $"{site.pos:00}　{Star(site.stars)}　"
                + (site.visits > 0 ? $"{site.name}　{site.visits:N0} 回" : "未踏の地");
            ActionButton(
                journalPage,
                "place" + site.pos,
                caption,
                () => SiteDetails(site),
                "journalEntry"
            );
        }
    }

    void SiteDetails(Site s)
    {
        OpenPage(s.visits > 0 ? s.name : "未踏の地", StarMap);
        Note(journalPage, $"{Star(s.stars)}　　訪問 {s.visits:N0} 回", "journalAccent");
        if (s.visits > 0)
        {
            Creature(journalPage, s.guise);
            string text = Feature(s.mechanic);
            if (!string.IsNullOrEmpty(text))
                Note(journalPage, text, "journalHeading");
            if (s.high > 0)
                Note(
                    journalPage,
                    s.low == s.high ? $"{s.low:N0} G" : $"{s.low:N0} 〜 {s.high:N0} G"
                );
            if (s.jewels > 0)
                Note(
                    journalPage,
                    $"基礎ジュエル {s.jewels} 個" + (s.shift ? "　金・虹への変化あり" : "")
                );
            if (!string.IsNullOrEmpty(s.rush))
                Note(journalPage, JourneyState.RushName(s.rush));
            if (!string.IsNullOrEmpty(s.sign))
                Note(journalPage, "発見した確定演出\n" + s.sign, "journalAccent");
        }
        var trails = atlas.paths.Where(p => p.source == s.id).ToArray();
        if (trails.Length > 0)
            Note(journalPage, "通った道", "journalHeading");
        foreach (var path in trails)
            Note(journalPage, "→　" + SiteName(path.target));
        if (s.visits > 0)
            ActionButton(
                journalPage,
                "readOdds",
                "この場所の移動確率・予兆",
                () => SiteOdds(s, () => SiteDetails(s))
            );
    }

    void Phantoms()
    {
        OpenPage("幻の遭遇", ShowJournal);
        var sites = atlas.places.Where(s => s.stars == 7).ToArray();
        Note(
            journalPage,
            $"発見　{sites.Count(s => s.visits > 0)} / {sites.Length}",
            "journalHeading"
        );
        Note(
            journalPage,
            "見つけた景色は何度でも見返せます。敗北や逃走でも発見の記録と称号は残ります。"
        );
        int num = 0;
        foreach (var group in sites.GroupBy(s => s.one_in))
        {
            Note(journalPage, $"★7　{Tier(group.Key)}　　各 {EntryRate(group.First())}", "journalAccent");
            foreach (var site in group)
            {
                var button = ActionButton(
                    journalPage,
                    "phantom" + (++num),
                    $"{num:00}　" + (site.visits > 0 ? site.name : "???"),
                    () => PhantomStory(site),
                    "journalEntry"
                );
                button.SetEnabled(site.visits > 0);
            }
        }
    }

    static string Tier(int denominator) =>
        denominator >= 4000000 ? "神話"
        : denominator >= 900000 ? "伝説"
        : "幻";

    void PhantomStory(Site s)
    {
        OpenPage(s.name, Phantoms);
        var scene = Box(journalPage, "memory");
        JourneyArt.BindMemory(scene, s, heroCharacter, rivalCharacter, inventory.IconId);
        Note(journalPage, s.story, "journalConfirm");
        Note(journalPage, $"この遭遇を見た冒険者は {s.people:N0} 人", "journalHeading");
        if (!string.IsNullOrWhiteSpace(s.first))
            Note(journalPage, "最初の発見者　" + s.first);
        else if (s.founder)
            Note(journalPage, "あなたが最初の発見者です。名前の表示は公開設定で変更できます。");
        bool titled = Trail.title == s.honor;
        ActionButton(
            journalPage,
            "chooseTitle",
            titled ? "称号を外す" : "称号「" + s.honor + "」を付ける",
            () => Explore("title", titled ? "" : s.id, _ => PhantomStory(s))
        );
        if (s.id == "peddler" && Trail.merchant_design > 0)
            Note(
                journalPage,
                "行商人の贈り物　" + MerchantGift(Trail.merchant_design),
                "journalAccent"
            );
        bool worn = Trail.frame == s.id;
        ActionButton(
            journalPage,
            "chooseFrame",
            worn ? "姿飾りを外す" : "この遭遇の姿飾りを付ける",
            () => Explore("frame", worn ? "" : s.id, _ => PhantomStory(s))
        );
    }

    void NewsPage()
    {
        OpenPage("街の掲示板", ShowJournal);
        if (atlas.news.Length == 0)
            Note(journalPage, "まだ冒険者からの知らせはありません。");
        foreach (var notice in atlas.news)
        {
            Note(
                journalPage,
                $"{notice.stamp}　{(string.IsNullOrEmpty(notice.author) ? "名もなき冒険者" : notice.author)}",
                "journalAccent"
            );
            Note(journalPage, notice.subject);
        }
    }

    // The server normalizes capped draws per field. Do not multiply a
    // displayed denominator here: the grassland has fewer eligible sites.
    bool AdjustedEntries =>
        atlas.settings?.battle_multiplier > 0 && atlas.settings.special_encounter_multiplier != 1;

    string EntryRate(Site s)
    {
        if (!AdjustedEntries)
            return $"1/{s.one_in:N0}";
        string Percent(float value) => value is > 0 and < .000001f ? "0.000001%未満" : $"{value:0.######}%";
        if (!s.grass)
            return $"坑道・神殿 {Percent(s.mine_percent)}";
        return s.grass_percent == s.mine_percent
            ? $"共通 {Percent(s.grass_percent)}"
            : $"草原 {Percent(s.grass_percent)}　坑道・神殿 {Percent(s.mine_percent)}";
    }

    void HelpPage()
    {
        OpenPage("出現率と予兆", ShowJournal);
        var r = atlas.rules;
        if (atlas.settings is { battle_multiplier: > 0, Adjusted: true } settings)
            Note(
                journalPage,
                $"戦闘 ×{settings.battle_multiplier}　特殊エリア ×{settings.special_encounter_multiplier:0.###}　連鎖 ×{settings.chain_multiplier:0.###}",
                "journalAccent",
                "activeMultipliers"
            );
        if (atlas.settings is { battle_multiplier: > 1 } boosted)
            Note(
                journalPage,
                $"勝利時の探索ゲージも{boosted.battle_multiplier}倍。ブーストの残りは1戦ずつ減ります。"
            );
        Note(journalPage, "入口の気配", "journalHeading");
        Note(
            journalPage,
            AdjustedEntries
                ? "以下の空の期待度は通常倍率での目安です。変更後の入口確率は「場所と移動の抽選」で確認できます。"
                : "空の色は入口に着く期待度を表します。色の出る回数は地域とブーストで変わります。幻の遭遇は予兆なしで突然始まります。"
        );
        foreach (var sky in atlas.skies)
            Note(
                journalPage,
                $"{(sky.color == "white" ? "気配なし" : SkyName(sky.color))}　{sky.entrance_trust * 100:0.##}%"
            );
        Note(
            journalPage,
            $"探索ゲージが {r.gauge_max} たまるごとに抽選。通常ブーストは {r.boost_turns} 戦、対象の特殊エリアの出現率が {r.boost_factor} 倍になります。"
        );
        if (r.super_boost_in > 0)
            Note(
                journalPage,
                $"1/{r.super_boost_in} で超ブーストに突入！　{r.super_boost_turns} 戦の間、対象の出現率が {r.super_boost_factor} 倍。残った通常ブーストはその後に再開します。",
                "journalAccent",
                "superBoostRule"
            );
        Note(
            journalPage,
            $"ラッシュ中と塔の2階以降は残り戦数を消費しません。ブースト最後の1戦に勝つと 1/{r.promote_in} でラッシュに昇格します。"
        );
        Note(
            journalPage,
            $"森は {r.forest_limit} 戦で確定。夜空に届かず {r.sky_limit:N0} 戦が過ぎると次の1戦で夜空に到達します。"
        );
        Note(
            journalPage,
            $"金色の個体は通常敵の 1/{r.gilded_in}、Gold {r.gilded_factor} 倍。魔女の店は 1/{r.witch_in}、{r.witch_hours} 時間限定で定価の {r.witch_percent}% です。"
        );
        Note(journalPage, "場所と移動の抽選", "journalHeading");
        Note(
            journalPage,
            "ブースト前の入口確率です。場所をタップすると、行き先と空・導き手の組み合わせごとの期待度を確認できます。"
        );
        foreach (var s in atlas.places.Where(x => x.stars < 7))
        {
            string rate =
                s.one_in == 0
                    ? "道の途中"
                    : AdjustedEntries ? EntryRate(s)
                    : $"{(s.grass ? "全フィールド" : "坑道・神殿")}　{EntryRate(s)}";
            ActionButton(
                journalPage,
                "odds" + s.pos,
                s.name + "　" + rate,
                () => SiteOdds(s, HelpPage),
                "journalEntry"
            );
        }
        Note(journalPage, "★7　幻の遭遇", "journalHeading");
        foreach (var group in atlas.places.Where(x => x.stars == 7).GroupBy(x => x.one_in))
            Note(journalPage, $"{Tier(group.Key)}　{group.Count()} 種　各 {EntryRate(group.First())}");
        Note(journalPage, "変化とラッシュ", "journalHeading");
        Note(
            journalPage,
            $"金は 1/{r.gold_shift_in} でジュエル {r.gold_factor} 倍、虹は 1/{r.rainbow_shift_in} で {r.rainbow_factor} 倍。草原では基本の半分（端数切り上げ）です。ラッシュの報酬には変化が掛かりません。"
        );
        foreach (var group in atlas.prizes.GroupBy(p => p.rush))
        {
            Note(journalPage, JourneyState.RushName(group.Key), "journalAccent");
            int total = group.Sum(x => x.weight);
            foreach (var p in group)
                Note(
                    journalPage,
                    $"{p.weight * 100f / total:0.##}%　{p.low:N0} 〜 {p.high:N0} {(p.rush == "gold" ? "G" : "個")}"
                );
        }
    }

    void SiteOdds(Site site, Action back)
    {
        OpenPage(site.name, back);
        if (site.one_in > 0)
            Note(
                journalPage,
                $"入口　{EntryRate(site)}　{(site.boostable ? "ブースト対象" : "ブースト対象外")}",
                "journalAccent"
            );
        foreach (var r in atlas.routes.Where(r => r.source == site.id))
        {
            string type = r.kind switch
            {
                "chance" => "毎戦",
                "miss" => "終了時",
                "upgrade" => "到達時",
                _ => site.id == "tower" ? "最上階" : "勝利後",
            };
            float rate = atlas.settings?.battle_multiplier > 0
                ? r.percent
                : r.numerator * 100f / r.denominator;
            Note(journalPage, $"{type}　→　{SiteName(r.target)}　{rate:0.#####}%");
        }
        var options = atlas.odds.Where(o => o.source == site.id).GroupBy(x => (x.color, x.icon));
        if (options.Any())
            Note(journalPage, "空と導き手を見た後の期待度", "journalHeading");
        foreach (var group in options)
        {
            Note(
                journalPage,
                SkyCaption(group.Key.color) + "　" + GuideName(group.Key.icon),
                "journalAccent"
            );
            Note(
                journalPage,
                string.Join("　", group.Select(x => $"{SiteName(x.target)} {x.percent:0.#}%"))
            );
        }
    }
}
