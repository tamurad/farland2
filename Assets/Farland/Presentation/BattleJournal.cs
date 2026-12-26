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
    VisualElement journal,
        journalPage,
        journalActions;
    Label journalNotice;
    int pageNumber;
    bool journalBusy;
    Atlas atlas;
    Collection collection;
    RelicMarket market;
    JourneyState Trail => inventory?.Journey;

    static string MerchantGift(int design) =>
        design switch
        {
            1 => "夜色の羽",
            2 => "金の鈴",
            3 => "月の飾り",
            _ => "",
        };

    static string Q(string s) => CloudSession.Quote(s);

#if UNITY_EDITOR
    // Batch-mode fixtures use the same JSON projection as PostgREST, supplied
    // in memory by BattleCheck. No editor shortcut is compiled into the game.
    public void ReplayExplore(JourneyState state, Relic[] relics = null)
    {
        if (!Application.isBatchMode)
            return;
        inventory.Journey = state;
        inventory.Relics = relics ?? Array.Empty<Relic>();
        town?.RefreshJourney();
    }

    public EncounterCard ReplayCard { private get; set; }
    public string ReplayAtlas { private get; set; }
    public string ReplayCollection { private get; set; }
    public string ReplayMarket { private get; set; }
    public Func<string, string, string> ReplayRequest { private get; set; }
#endif

    void OpenPage(string title, Action back)
    {
        if (journal == null)
        {
            journal = new VisualElement { name = "journalShade" };
            journal.styleSheets.Add(Resources.Load<StyleSheet>("Journey"));
            journal.StretchToParentSize();
            root.Add(journal);
        }
        journal.BringToFront();
        journal.Clear();
        pageNumber++;
        int version = pageNumber;
        var frame = Box(journal, "journalWindow");
        frame.pickingMode = PickingMode.Position;
        frame.generateVisualContent += TownArt.Trim;
        var header = Box(frame, "journalHeader");
        Note(header, title, "journalTitle");
        if (back != null)
            ActionButton(
                header,
                "journalBack",
                back == CloseJournal ? "閉じる" : "戻る",
                () =>
                {
                    if (!journalBusy && pageNumber == version)
                        back();
                },
                "journalBack"
            );
        var scroll = new ScrollView(ScrollViewMode.Vertical)
        {
            name = "journalScroll",
            horizontalScrollerVisibility = ScrollerVisibility.Hidden,
        };
        frame.Add(scroll);
        journalPage = scroll.contentContainer;
        journalNotice = Note(frame, "", "journalNotice");
        journalNotice.style.display = DisplayStyle.None;
        journalActions = Box(frame, "journalButtons");
        journalActions.style.display = DisplayStyle.None;
        var area = Screen.safeArea;
        if (Screen.height > 0)
        {
            journal.style.paddingTop = Length.Percent(0);
            float factor = root.resolvedStyle.width / Mathf.Max(1, Screen.width);
            if (factor > 0)
            {
                journal.style.paddingTop = (Screen.height - area.yMax) * factor;
                journal.style.paddingBottom = area.yMin * factor;
            }
        }
    }

    void Notice(string text)
    {
        if (journal == null)
            return;
        journalNotice.style.display = string.IsNullOrEmpty(text)
            ? DisplayStyle.None
            : DisplayStyle.Flex;
        journalNotice.text = text;
    }

    void CloseJournal()
    {
        pageNumber++;
        journal?.RemoveFromHierarchy();
        journal = null;
        journalBusy = false;
        atlas = null;
        collection = null;
        market = null;
        bestiaryBack = null;
        if (inTown && town != null)
            town.RefreshJourney();
    }

    Button Footer(string id, string caption, Action pressed)
    {
        journalActions.style.display = DisplayStyle.Flex;
        return ActionButton(
            journalActions,
            id,
            caption,
            () =>
            {
                if (!journalBusy)
                    pressed();
            },
            "journalPrimary"
        );
    }

    void Ask(string title, string message, string button, Action ok, Action back)
    {
        OpenPage(title, back);
        Note(journalPage, message, "journalConfirm");
        Footer("confirmJourney", button, ok);
        Footer("cancelJourney", "やめる", back).AddToClassList("quiet");
    }

    void Busy(bool value)
    {
        journalBusy = value;
        journal?.SetEnabled(!value);
        Notice(value ? "記録を確認しています…" : "");
    }

    IEnumerator ReadPage(string rpc, Action<string> paint)
    {
        int version = pageNumber;
        Notice("読み込んでいます…");
        string json = null;
#if UNITY_EDITOR
        if (Application.isBatchMode && Cloud == null)
            json =
                rpc == "atlas" ? ReplayAtlas
                : rpc == "market" ? ReplayMarket
                : rpc == "bestiary" ? ReplayRequest?.Invoke(rpc, "")
                : ReplayCollection;
#endif
        if (Cloud != null)
            yield return Cloud.Read(rpc, s => json = s);
        if (version != pageNumber || journal == null)
            yield break;
        Notice("");
        if (string.IsNullOrEmpty(json))
            Notice("記録を読み込めませんでした。もう一度開いてください。");
        else
            paint(json);
    }

    IEnumerator Transaction(string rpc, string fields, Action<string> done)
    {
        if (journalBusy)
            yield break;
        Busy(true);
        string reply = null;
#if UNITY_EDITOR
        if (Application.isBatchMode && Cloud == null)
            reply = ReplayRequest?.Invoke(rpc, fields);
#endif
        if (Cloud != null)
            yield return Cloud.Transact(rpc, fields, s => reply = s);
        Busy(false);
        if (string.IsNullOrEmpty(reply))
        {
            PauseAuto();
            if (journal == null)
                OpenPage("探索記録", CloseJournal);
            Notice(
                rpc == "claim_bestiary"
                    ? "受け取りを確認できませんでした。図鑑を開き直してください。"
                    : "手続きが完了しませんでした。残高、所持品、利用条件をご確認ください。"
            );
            yield break;
        }
        if (rpc == "explore")
        {
            var result = JsonUtility.FromJson<ExplorationResult>(reply);
            if (result?.journey != null && Cloud == null)
                inventory.Journey = result.journey;
        }
        done(reply);
    }

    void Explore(string action, string choice, Action<ExplorationResult> done)
    {
        string fields = $"\"action\":{Q(action)},\"choice\":{Q(choice)}";
        StartCoroutine(
            Transaction("explore", fields, s => done(JsonUtility.FromJson<ExplorationResult>(s)))
        );
    }

    void ShowChoice(Action done)
    {
        var s = Trail;
        if (s == null || !s.Awaiting)
        {
            done?.Invoke();
            return;
        }
        bool tower = s.prompt == "tower";
        bool automatic =
            !inTown && autoEnabled && (tower ? JourneyOptions.Tower : JourneyOptions.Boxes);
        TowerFork fork = null;
        Label directions = null;
        Action complete = null;
        void Choose(string id)
        {
            if (journalBusy || complete != null)
                return;
            Explore(
                s.prompt,
                id,
                res =>
                {
                    string msg = res.prize switch
                    {
                        "climb" => $"階段を発見！　次は修行者の塔 {s.floor + 1}階へ。",
                        "miss" => "行き止まり。ここまでの成果を持ち帰った。",
                        "leave" => "塔を後にした。",
                        "gold" => $"{res.coins:N0} G を手に入れた。",
                        "jewels" => $"ジュエルを {res.jewels} 個手に入れた。",
                        "key" => $"女神像の鍵　次の行き先は{res.journey.next_name}。",
                        _ => "箱は空だった。",
                    };
                    void FinishChoice()
                    {
                        CloseJournal();
                        if (inTown)
                        {
                            done?.Invoke();
                            Notice(msg);
                        }
                        else
                        {
                            Label("info").text = msg;
                            if (!tower && res.prize is "gold" or "jewels")
                                ShowLoot(new VictoryLoot(res.coins, res.jewels));
                            if (automatic && autoEnabled)
                                SetAuto(AutoMode.Running);
                            done?.Invoke();
                        }
                    }
                    if (tower && res.prize is "climb" or "miss")
                    {
                        complete = FinishChoice;
                        journalActions.style.display = DisplayStyle.None;
                        fork.Resolve(id, res.prize == "climb");
                        directions.text = (id == "left" ? "左" : "右") + "へ進んだ。"
                            + (res.prize == "climb" ? $"次は{s.floor + 1}階！" : "道はここまで。");
                        Cue(res.prize == "climb" ? "Equip" : "miss");
                    }
                    else
                        FinishChoice();
                }
            );
        }
        if (!automatic)
            PauseAuto();
        OpenPage(tower ? $"修行者の塔   /   {s.floor}階" : "女神像の間", null);
        if (tower)
        {
            directions = Note(journalPage, string.IsNullOrEmpty(s.hint)
                ? "分かれ道　絵の左半分か右半分をタップ"
                : "階段から光が差している。光る側をタップ", "forkInstruction");
            fork = new TowerFork(s.floor, s.hint, Choose);
            journalPage.Add(fork);
            Footer("leaveTower", "ここで帰る", () => Choose("leave")).AddToClassList("quiet");

            IEnumerator Animate(int version)
            {
                float elapsed = 0;
                while (version == pageNumber)
                {
                    if (!lostFocus && !applicationPaused)
                    {
                        float dt = RevealDelta;
                        fork.Tick(dt);
                        elapsed += dt;
                        if (automatic && elapsed >= .82f && complete == null && !journalBusy && autoEnabled)
                        {
                            // Give the player time to see the fork. A failed request stays manual.
                            Choose(!string.IsNullOrEmpty(s.hint) ? s.hint
                                : UnityEngine.Random.value < .5f ? "left" : "right");
                        }
                        if (fork.Finished)
                        {
                            complete();
                            yield break;
                        }
                    }
                    yield return null;
                }
            }
            StartCoroutine(Animate(pageNumber));
        }
        else
        {
            Note(journalPage, "女神に捧げられた四つの箱", "journalHeading");
            Note(
                journalPage,
                $"{s.box_gold:N0} G、ジュエル {s.box_jewels} 個、次の行き先を決める鍵、空箱。開けられるのは一つです。"
            );
            for (int i = 1; i <= 4; i += 2)
            {
                var row = Box(journalPage, "journalPair");
                for (int j = i; j <= i + 1; j++)
                {
                    string id = j.ToString();
                    var b = ActionButton(
                        row,
                        "box" + id,
                        "宝箱  " + id,
                        () => Choose(id),
                        "journalDoor"
                    );
                    var icon = Box(b, "choiceChest", "chest" + id);
                    icon.generateVisualContent += ctx => JourneyArt.Chest(ctx, false);
                }
            }
        }
        if (automatic && !tower)
            Choose(UnityEngine.Random.Range(1, 5).ToString());
    }

    void ShowJournal()
    {
        OpenPage("探索録", CloseJournal);
        var s = Trail;
        if (s == null)
        {
            Note(journalPage, "探索記録を取得するには、クラウドに接続してください。");
            return;
        }
        var bestiary = ActionButton(
            journalPage,
            "openBestiary",
            inventory.BestiaryReady ? "モンスター図鑑　　国王の報酬あり　›" : "モンスター図鑑　›",
            () => ReadBestiary(ShowJournal),
            "journalEntry"
        );
        bestiary.EnableInClassList("prizeReady", inventory.BestiaryReady);
        var summary = Box(journalPage, "journeySummary");
        Note(summary, $"星降る夜空まで　あと {s.Remaining:N0} 戦", "journalHeading", "skyPity");
        Note(
            summary,
            $"探索 {s.gauge} / {s.gauge_max}　　 ジュエル {s.jewels:N0}　　 輝石 {s.stones}",
            "journalAccent"
        );
        if (s.boost > 0)
        {
            bool super = s.super_boost > 0;
            string name = super ? "超ブースト" : "探索ブースト";
            string pause = s.turns > 0 || s.tries > 0 ? "　休止中" : "";
            int remaining = super ? s.super_boost : s.boost;
            Note(
                summary,
                $"{name} ×{s.BoostFactor(super)}　残り {remaining} 戦{pause}",
                "journalHeading",
                "journalBoost"
            );
            if (super && s.boost > remaining)
                Note(summary, $"超ブースト後に通常ブースト {s.boost - remaining} 戦");
        }
        if (s.blessing > 0)
            Note(summary, $"妖精の祝福　次のラッシュ +{s.blessing * s.blessing_turns} 戦");
        if (s.tries > 0)
            Note(summary, $"{JourneyState.RushName(s.chance)}　残り {s.tries} 戦");
        if (s.turns > 0)
            Note(
                summary,
                $"{JourneyState.RushName(s.rush)}　残り {s.turns} 戦"
                    + (s.tries > 0 ? "　休止中" : "")
            );
        if (s.queue?.Length > 0)
            Note(summary, "待機中　" + string.Join(" → ", s.queue.Select(JourneyState.RushName)));
        if (!string.IsNullOrEmpty(s.next_name))
            Note(summary, "次の行き先　" + s.next_name);
        if (!string.IsNullOrEmpty(s.title))
            Note(summary, "称号　" + s.title);
        if (s.Awaiting)
            ActionButton(
                journalPage,
                "resumePrompt",
                s.prompt == "box" ? "女神像の箱を選ぶ" : "塔の分かれ道へ",
                () => ShowChoice(ShowJournal)
            );
        if (s.offers?.Length > 0)
            ActionButton(
                journalPage,
                "openWitch",
                $"魔女の店　{s.offers.Length} 件の特別価格",
                Witch
            );
        if (s.keys > 0)
            ActionButton(journalPage, "keyMenu", $"流星の鍵　{s.keys} 回分", ChooseRush);
        Ads();
        void Entry(string id, string label, Action open)
        {
            ActionButton(journalPage, id, label + "　›", open, "journalEntry");
        }
        Entry("openAtlas", "星図と通った道", () => ReadAtlas(StarMap));
        Entry("openPhantoms", "幻の遭遇", () => ReadAtlas(Phantoms));
        Entry(
            "openRelics",
            $"レア装備・強化　{inventory.Relics.Length} 個",
            () => ReadCollection(RelicBag)
        );
        Entry("openBook", "装備図鑑と交換", () => ReadCollection(() => Book()));
        Entry("openMarket", "フリマ", () => ReadCollection(Market));
        Entry("openNews", "街の掲示板", () => ReadAtlas(NewsPage));
        Entry("openOdds", "出現率と予兆", () => ReadAtlas(HelpPage));
        Entry("openPolicies", "オートと公開設定", Policies);
        Note(journalPage, "スタミナ上限の達成状況", "journalHeading");
        Note(
            journalPage,
            string.Join(
                "\n",
                new[]
                {
                    (inventory.HuntStatus("blackhorn") == HuntState.Cleared ? "達成　" : "未達　")
                        + "黒角獣の討伐",
                    (s.tower ? "達成　" : "未達　") + "修行者の塔を踏破",
                    (s.night ? "達成　" : "未達　") + "星降る夜空に到達",
                    (s.lake ? "達成　" : "未達　") + "湖チャンスで湖に到達",
                }
            )
        );
    }

    void Policies()
    {
        OpenPage("オートと公開設定", ShowJournal);
        void Option(string key, string label, string state, Action change)
        {
            Note(journalPage, label, "journalHeading");
            ActionButton(
                journalPage,
                key,
                state,
                () =>
                {
                    change();
                    JourneyOptions.Save();
                    Policies();
                }
            );
        }
        Option(
            "autoTower",
            "修行者の塔",
            JourneyOptions.Tower ? "光の側へ進む・光がなければ無作為" : "止まって選ぶ",
            () => JourneyOptions.Tower = !JourneyOptions.Tower
        );
        Option(
            "autoBoxes",
            "女神像の間",
            JourneyOptions.Boxes ? "自動で一つ選ぶ" : "止まって選ぶ",
            () => JourneyOptions.Boxes = !JourneyOptions.Boxes
        );
        Option(
            "autoOmen",
            "虹の空・確定演出・虹の変化・ラッシュ",
            JourneyOptions.Pause ? "オートを止める" : "オートを続ける",
            () => JourneyOptions.Pause = !JourneyOptions.Pause
        );
        Note(
            journalPage,
            "幻の遭遇時と特殊エリアの戦闘後は一時停止します。ミミックや霊鹿の後は連戦します。オートONのまま「戦闘を続ける」で再開できます。魔女の店は印だけが付きます。"
        );
        if (
            !string.IsNullOrEmpty(Trail.tint)
            || !string.IsNullOrEmpty(Trail.frame)
            || !string.IsNullOrEmpty(Trail.title)
        )
            ActionButton(
                journalPage,
                "removeAppearance",
                "称号・姿飾り・空の色を元に戻す",
                () => Artifact("plain", "")
            );
        Note(journalPage, "発見者名の公開", "journalHeading");
        Note(
            journalPage,
            "初発見の記録と今後の掲示板の知らせに冒険者名を表示します。過去の掲示は変更されません。"
        );
        ActionButton(
            journalPage,
            "announce",
            Trail.announce ? "名前を公開中　→　匿名にする" : "匿名　→　名前を公開する",
            () => Explore("announce", Trail.announce ? "no" : "yes", _ => Policies())
        );
    }

    void ChooseRush()
    {
        OpenPage("流星の鍵", ShowJournal);
        Note(journalPage, $"残り {Trail.keys} 回分", "journalHeading");
        Note(
            journalPage,
            "選んだラッシュを1回開始します。先に始まったラッシュがある場合はその後に続きます。各戦でスタミナを1使います。広告による延長はできません。"
        );
        foreach (string type in new[] { "gold", "crimson" })
            ActionButton(
                journalPage,
                "key_" + type,
                JourneyState.RushName(type),
                () =>
                    Ask(
                        "流星の鍵",
                        "鍵を1回分使って" + JourneyState.RushName(type) + "を開始します。",
                        "使う",
                        () => Explore("key", type, _ => ShowJournal()),
                        ChooseRush
                    )
            );
    }

    void Witch()
    {
        OpenPage("魔女の店", ShowJournal);
        Note(journalPage, $"所持金　{inventory.Gold:N0} G", "journalAccent");
        foreach (var offer in Trail.offers ?? Array.Empty<WitchOffer>())
        {
            int remain = offer.seconds - (int)(Time.realtimeSinceStartup - inventory.OffersAt);
            var model = Cloud?.State?.items?.FirstOrDefault(m => m.key == offer.item);
            var gear = model != null ? Gear.Find((ItemId)model.id) : null;
#if UNITY_EDITOR
            if (Application.isBatchMode && gear == null)
                gear = Gear.Find(ItemId.PetalSword);
#endif
            if (gear == null)
                continue;
            string price = $"{offer.price:N0} G";
            string detail =
                $"{gear.Name}　{price}\n"
                + (
                    remain <= 0 ? "期限切れ"
                    : inventory.Owns(gear.Id) ? "所持済み"
                    : $"あと {remain / 3600}時間 {remain / 60 % 60}分"
                );
            ActionButton(
                    journalPage,
                    "offer_" + offer.id,
                    detail,
                    () =>
                        Ask(
                            "特別価格で購入",
                            $"{gear.Name}\n{gear.Flavor}\n\n{price} で購入します。",
                            "購入",
                            () =>
                                Explore(
                                    "witch",
                                    offer.id,
                                    _ =>
                                    {
                                        ShowJournal();
                                        Notice(gear.Name + "を持ち物に追加しました。");
                                    }
                                ),
                            Witch
                        )
                )
                .SetEnabled(
                    !inventory.Owns(gear.Id) && inventory.Gold >= offer.price && remain > 0
                );
        }
    }

    void Ads()
    {
        if (Trail == null)
            return;
        void Redeem(string kind, string caption, bool verified)
        {
            if (!verified && RewardAds.Play == null)
                return;
            ActionButton(
                journalPage,
                "ad_" + kind,
                caption,
                () =>
                {
                    void Grant() => Explore("ad", kind, _ => ShowJournal());
                    if (verified)
                        Grant();
                    else
                    {
                        Busy(true);
                        RewardAds.Play(
                            kind,
                            completed =>
                            {
                                Busy(false);
                                if (completed)
                                    Grant();
                                else
                                    Notice("視聴を中止しました。");
                            }
                        );
                    }
                }
            );
        }
        if (inventory.Stamina == 0 && Trail.stamina_ads > 0)
            Redeem(
                "stamina",
                Trail.stamina_ready
                    ? $"視聴済み　スタミナ +{Trail.ad_stamina} を受け取る"
                    : $"動画でスタミナ +{Trail.ad_stamina}　残り {Trail.stamina_ads} 回",
                Trail.stamina_ready
            );
        if (!string.IsNullOrEmpty(Trail.extension) && Trail.extensions > 0)
            Redeem(
                "extend",
                JourneyState.RushName(Trail.extension)
                    + (Trail.extend_ready ? "　視聴済み　" : "を動画で ")
                    + $"{Trail.ad_turns} 戦延長",
                Trail.extend_ready
            );
    }
}

// An ad network adapter may ask the server to check an impression. Its client
// callback alone never pays: game.explore validates a one-use game.ad_event.
public static class RewardAds
{
    public static Action<string, Action<bool>> Play { get; set; }
}
