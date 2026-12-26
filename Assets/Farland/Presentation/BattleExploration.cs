using System;
using System.Collections;
using System.Collections.Generic;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;
using static Farland.Presentation.JourneyUI;

public sealed partial class BattleScreen
{
    VisualElement skyLayer,
        roadPanel,
        expeditionPanel,
        explorationGauge,
        portraitFrame;
    Label roadTitle,
        roadDetail,
        explorationMeter,
        explorationMode,
        skyPity;
    Button skipRoad;
    VisualElement boostRibbon;
    Label boostTitle,
        boostOdds,
        boostRemaining;

    enum BoostMode
    {
        None,
        Normal,
        Super,
    }

    BoostMode boostMode;
    bool boostHeld;
    bool Boosting => boostMode != BoostMode.None && !boostHeld;
    bool SuperBoosting => boostMode == BoostMode.Super && !boostHeld;
    float boostTime;
    EncounterIntro intro;
    float roadTime,
        resultTime,
        roadLength;
    bool hasResult,
        choiceHandled,
        visitHandled,
        chestHandled,
        resultDone,
        largePrize,
        waitingVisit;

    // Let the sky and guide become visible even if an auto attack could end
    // this encounter in one hit. Manual attacks and repeat skips remain available.
    bool ShowingArrival =>
        !hasResult
        && card != null
        && InField
        && duel?.Foe.QuestId == null
        && (intro.Showing || roadTime < roadLength + (card.HasOmen ? 1.05f : 0));

    bool ExplorationBusy =>
        resolvingTurn || intro.Showing || journal != null || waitingVisit || (hasResult && !resultDone);

    void BindExploration()
    {
        JourneyOptions.Load();
        hud.styleSheets.Add(Resources.Load<StyleSheet>("Journey"));
        expeditionPanel = Box(vitals, "expeditionBar");
        explorationMeter = Note(expeditionPanel, "", "explorationMeter");
        explorationGauge = Box(Box(expeditionPanel, "explorationTrack"), "explorationFill");
        explorationMode = Note(expeditionPanel, "", "explorationMode");
        skyPity = Note(expeditionPanel, "", "nightLimit");
        boostRibbon = Box(vitals, "boostRibbon");
        boostRibbon.generateVisualContent += ctx =>
            JourneyArt.BoostBand(ctx, boostTime, SuperBoosting, Boosting);
        boostTitle = Note(boostRibbon, "", "boostTitle");
        boostOdds = Note(boostRibbon, "", "boostOdds");
        boostRemaining = Note(boostRibbon, "", "boostRemaining");
        portraitFrame = Box(hud.Q("heroImage"), "portraitFrame");
        portraitFrame.StretchToParentSize();
        portraitFrame.generateVisualContent += ctx =>
            JourneyArt.Frame(ctx, Trail?.frame, Trail?.merchant_design ?? 0);
        skyLayer = Box(hud, "skyLayer");
        hud.Insert(0, skyLayer);
        skyLayer.generateVisualContent += ctx =>
        {
            if (card != null)
                JourneyArt.Sky(
                    ctx,
                    card,
                    roadTime,
                    hasResult ? resultTime : -1,
                    duel?.Rival == 0,
                    Trail?.tint,
                    Boosting,
                    SuperBoosting,
                    boostTime
                );
        };
        roadPanel = Box(hud, "roadPanel");
        roadPanel.generateVisualContent += TownArt.Trim;
        roadTitle = Note(roadPanel, "", "roadTitle");
        roadDetail = Note(roadPanel, "", "roadDetail");
        intro = new EncounterIntro();
        intro.RegisterCallback<ClickEvent>(_ => SkipRoad());
        hud.Add(intro);
        skipRoad = ActionButton(hud, "skipRoad", "演出を省略", SkipRoad, "skipRoad");
        EndExploration();
    }

    void SkipRoad()
    {
        if (card?.seen != true)
            return;
        if (intro.Showing)
        {
            EndIntro();
            return;
        }
        if (hasResult)
        {
            resultTime = 12;
            if (arena.Reward.Burst)
                arena.RewardTime = 12;
        }
        else
            roadTime = 4;
    }

    void EndIntro()
    {
        if (intro == null || !intro.Showing)
            return;
        intro.Close();
        hud.RemoveFromClassList("revealing");
        skipRoad.style.display = DisplayStyle.None;
        skipRoad.RemoveFromClassList("introSkip");
        skipRoad.text = "演出を省略";
    }

    // Track two in Farland's battle settings. Keep a single playback cursor
    // across encounters. Its source is ~9 dB louder than the field tracks.
    const float SuperVolume = .14f;
    const float CrossfadeSeconds = .48f;
    AudioSource boostMusic;
    float musicBlend;

    void TickFieldMusic()
    {
        if (!InField || !music)
            return;
        // Rushes suspend the meter, never the soundtrack. Keep the same
        // playback cursor even during the reveal, silence and prize effects.
        bool useBattle2 = boostMode == BoostMode.Super;
        if (useBattle2 && !boostMusic)
        {
            boostMusic = gameObject.AddComponent<AudioSource>();
            boostMusic.playOnAwake = false;
            boostMusic.loop = true;
            boostMusic.volume = 0;
            boostMusic.clip = Resources.Load<AudioClip>("battle2");
        }
        bool play = useBattle2 && boostMusic && boostMusic.clip;
        if (play && musicBlend == 0)
            boostMusic.Play();
        musicBlend = Mathf.MoveTowards(musicBlend, play ? 1 : 0, RevealDelta / CrossfadeSeconds);
        float gain =
            boostMode != BoostMode.None ? 1
            : largePrize || paleSilence ? 0
            : intro.Showing ? .28f
            : 1;
        music.volume = activeField.volume * gain * Mathf.Sqrt(1 - musicBlend);
        if (!boostMusic)
            return;
        boostMusic.volume = SuperVolume * Mathf.Sqrt(musicBlend);
        if (musicBlend == 0 && boostMusic.isPlaying)
            boostMusic.Stop();
    }

    bool paleSilence;

    void Silence(bool silent)
    {
        if (silent == paleSilence)
            return;
        paleSilence = silent;
        if (sound)
            sound.mute = silent;
        if (resultSound)
            resultSound.mute = silent;
    }

    void EndExploration()
    {
        EndIntro();
        if (revealSound)
            revealSound.Stop();
        Silence(false);
        if (boostMusic)
        {
            boostMusic.Stop();
            boostMusic.volume = 0;
        }
        musicBlend = 0;
        StopSiteMusic();
        largePrize = false;
        hasResult = waitingVisit = false;
        if (skyLayer != null)
        {
            skyLayer.style.display =
                roadPanel.style.display =
                skipRoad.style.display =
                    DisplayStyle.None;
            expeditionPanel.style.display = boostRibbon.style.display = DisplayStyle.None;
            boostMode = BoostMode.None;
        }
        card = null;
    }

    void BeginExploration()
    {
        EndIntro();
        revealSound.Stop();
        Silence(duel.Foe.Mechanic == "white");
        roadTime = resultTime = 0;
        hasResult = resultDone = choiceHandled = visitHandled = chestHandled = largePrize = false;
        waitingVisit = duel.Foe.Visit || duel.Foe.Mechanic == "sleep" || card?.Phantom == true;
        vitals.Q("rivalVitals").style.display = duel.Foe.Visit
            ? DisplayStyle.None
            : DisplayStyle.Flex;
        roadPanel.style.display = skipRoad.style.display = DisplayStyle.None;
        roadPanel.RemoveFromClassList("outcome");
        bool fieldCard = card != null && InField && duel.Foe.QuestId == null;
        expeditionPanel.style.display = fieldCard ? DisplayStyle.Flex : DisplayStyle.None;
        skyLayer.style.display = fieldCard ? DisplayStyle.Flex : DisplayStyle.None;
        portraitFrame.MarkDirtyRepaint();
        if (!fieldCard)
        {
            boostRibbon.style.display = DisplayStyle.None;
            boostMode = BoostMode.None;
            return;
        }
        if (card.Phantom || card.BigMoment && JourneyOptions.Pause)
            PauseAuto();
        roadLength = 0;
        if (card.Special)
        {
            resultSound.Stop();
            intro.Begin(card, EncounterScenery.Load(card.site));
            hud.AddToClassList("revealing");
            skipRoad.AddToClassList("introSkip");
            skipRoad.text = "タップでスキップ";
            skipRoad.style.display = card.seen ? DisplayStyle.Flex : DisplayStyle.None;
        }
        else if (card.gilded)
        {
            roadLength = 1.05f;
            Banner(duel.Foe.Name, "黄金の輝きをまとっている", false);
        }
        else if (!string.IsNullOrEmpty(card.entrance) && !duel.Foe.Special)
        {
            Banner(SkyName(card.entrance) + "の気配", "", false);
            roadLength = .75f;
        }
        UpdateJourneyMeter(false);
    }

    void UpdateJourneyMeter(bool completed)
    {
        if (card == null || !InField || duel.Foe.QuestId != null)
            return;
        bool won = duel.Rival == 0;
        int gauge =
            !completed ? card.gauge
            : won ? card.next_gauge
            : card.lost_gauge;
        int cap = Trail?.gauge_max > 0 ? Trail.gauge_max : 100;
        int left =
            !completed ? card.pity
            : won ? card.next_pity
            : card.lost_pity;
        int boost =
            !completed ? card.boost
            : won ? card.next_boost
            : card.lost_boost;
        int premium =
            !completed ? card.super_boost
            : won ? card.next_super_boost
            : card.lost_super_boost;
        string rush = card.tries > 0 ? card.chance : card.rush;
        int duration = card.tries > 0 ? card.tries : card.turns;
        if (completed)
        {
            string projected = won ? card.next_mode : card.lost_mode;
            if (projected != null)
            {
                rush = projected;
                duration = won ? card.next_duration : card.lost_duration;
            }
            else if (won && !string.IsNullOrEmpty(card.starts))
            {
                rush = card.starts;
                duration = 0;
            }
        }
        bool held = !string.IsNullOrEmpty(rush);
        string mode =
            held ? JourneyState.RushName(rush) + (duration > 0 ? $" {duration}" : "")
            : premium > 0 && boost > premium ? $"通常 +{boost - premium}戦"
            : card.blessing > 0 ? $"祝福 +{card.blessing * (Trail?.blessing_turns ?? 5)}"
            : "";
        ShowBoost(boost, premium, held);
        explorationMeter.text = $"探索 {gauge}";
        explorationGauge.style.width = Length.Percent(100f * gauge / cap);
        explorationMode.text = mode;
        skyPity.text = left > 0 ? $"夜空まで {left:N0} 戦" : "次は夜空";
    }

    void ShowBoost(int total, int premium, bool held)
    {
        bool active = total > 0 && !held;
        bool super = premium > 0;
        if (active != Boosting || (active && super != SuperBoosting))
        {
            boostTime = 0;
            skyLayer.MarkDirtyRepaint();
        }
        boostMode =
            super ? BoostMode.Super
            : total > 0 ? BoostMode.Normal
            : BoostMode.None;
        boostHeld = held;
        boostRibbon.style.display = total > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        if (total <= 0)
            return;
        boostRibbon.EnableInClassList("super", super);
        boostRibbon.EnableInClassList("held", held);
        float factor = Trail?.BoostFactor(super) ?? (super ? 2 : 1.5f);
        boostTitle.text = (super ? "超ブースト" : "ブースト") + (held ? "" : "中");
        boostOdds.text = held ? "一時休止中" : $"特殊エリア ×{factor}";
        boostRemaining.text = $"残り {(super ? premium : total)} 戦";
        boostRibbon.MarkDirtyRepaint();
    }

    void Banner(string title, string detail, bool hot = true)
    {
        roadPanel.style.display = DisplayStyle.Flex;
        roadPanel.EnableInClassList("hot", hot);
        roadTitle.text = title;
        roadDetail.text = detail;
        roadDetail.style.display = string.IsNullOrEmpty(detail)
            ? DisplayStyle.None
            : DisplayStyle.Flex;
    }

    void FinishExploration()
    {
        if (card == null || !InField || duel.Foe.QuestId != null)
            return;
        if (duel.Finished)
        {
            hasResult = true;
            roadPanel.AddToClassList("outcome");
            resultTime = 0;
            UpdateJourneyMeter(true);
            bool win = duel.Rival == 0;
            bool special = card.Special || card.promoted || card.tier >= 2 || card.ruin;
            resultDone = !special && !resolvingTurn;
            roadLength =
                !special ? 0
                : !win ? .8f
                : card.reversal ? 2.65f
                : card.tier == 3 ? 2.35f
                : card.HasOmen ? 1.85f
                : 1.35f;
            roadPanel.style.display = DisplayStyle.None;
            if (card.witch)
                Label("info").text = "魔女の店から案内が届いた。街の探索録へ";
            if (win && card.tier == 3)
            {
                largePrize = true;
                if (!CharacterPromoted && !JobPromoted)
                    resultSound.Stop();
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
                Handheld.Vibrate();
#endif
            }
            return;
        }
        if (duel.Foe.Mechanic == "orbit")
            Label("rivalName").text =
                duel.Foe.Name + ElementMark(duel.Combat.RivalElement);
        if (duel.Foe.Mechanic == "waves")
            Label("info").text = $"古戦場の亡霊　{duel.Wave} / {duel.Foe.Intensity} 体目";
        if (duel.Foe.Mechanic == "deadline")
            Label("info").text =
                $"宝物庫の扉が閉まるまで {duel.Foe.Intensity - duel.Turn + 1} ターン";
        if (duel.Foe.Mechanic == "flood")
            Label("info").text = Feature("flood", duel.Foe.Intensity);
    }

    // The reveal and its sound run at the same speed, including during double-speed battles.
    static float RevealDelta => Time.captureDeltaTime > 0
        ? Time.captureDeltaTime
        : Mathf.Min(Time.unscaledDeltaTime, .06f);

    void TickExploration(float dt)
    {
        arena.Storm = default;
        if (card == null || !InField || duel.Foe.QuestId != null)
            return;
        float header = SceneTop;
        if (float.IsNaN(header))
            return;
        skyLayer.style.top = vitals.layout.yMax;
        var footer = hud.Q("footer");
        float fieldHeight = Mathf.Max(0, footer.layout.yMin - vitals.layout.yMax);
        skyLayer.style.height = fieldHeight;
        if (SuperBoosting && fieldHeight > 0 && arena.layout.height > 0 && arena.layout.width > 0)
            arena.Storm = new Vector4(
                boostTime,
                (hud.layout.y + vitals.layout.yMax) / arena.layout.height,
                fieldHeight / arena.layout.height,
                fieldHeight / arena.layout.width
            );
        // The charge bar is vacant at the end of a fight. Keep the route message between
        // Auto and Speed, clear of prize drops, promotions, and the two result commands.
        if (hasResult)
        {
            roadPanel.style.top = StyleKeyword.Auto;
            roadPanel.style.bottom = hud.layout.height - footer.layout.yMin - footer.Q("gaugeRow").layout.yMax;
        }
        else
        {
            roadPanel.style.bottom = StyleKeyword.Auto;
            roadPanel.style.top = header + 6;
        }
        if (journal != null)
            return;
        if (intro.Showing)
        {
            skipRoad.style.top = hud.contentRect.height - 66;
            if (!applicationPaused && !lostFocus)
            {
                if (intro.Advance(RevealDelta))
                    PlayReveal();
                if (intro.Fading)
                    hud.RemoveFromClassList("revealing");
                if (intro.Finished)
                    EndIntro();
            }
            return;
        }
        skipRoad.style.top = header + (hasResult ? 6 : 100);
        roadTime += dt;
        if (Boosting)
        {
            boostTime += RevealDelta;
            boostRibbon.MarkDirtyRepaint();
        }
        bool show =
            card.Special
            || card.gilded
            || card.turns > 0
            || card.tries > 0
            || Boosting
            || roadTime < 1;
        if (show)
            skyLayer.MarkDirtyRepaint();
        bool maySkip =
            card.seen
            && (hasResult ? !resultDone && resultTime < roadLength : roadTime < roadLength);
        skipRoad.style.display = maySkip ? DisplayStyle.Flex : DisplayStyle.None;
        if (!hasResult)
        {
            if (!visitHandled && waitingVisit && roadTime >= roadLength)
            {
                visitHandled = true;
                Visit();
                return;
            }
            if (roadTime >= roadLength)
            {
                if (card.HasOmen && sequence == null)
                {
                    bool guideOut = roadTime >= roadLength + .85f || duel.Turn >= 2;
                    string detail = guideOut ? card.confirmed : "";
                    Banner(
                        SkyCaption(card.sky)
                            + (guideOut ? "　　 " + GuideName(card.guide) : ""),
                        detail,
                        card.sky is "rainbow" or "gold"
                    );
                }
                else
                    roadPanel.style.display = DisplayStyle.None;
            }
            return;
        }
        if (resultDone)
            return;
        resultTime += arena.Reward.Burst ? RevealDelta : dt;
        if (largePrize && resultTime > .32f)
            largePrize = false;
        if (resultTime < roadLength)
            ShowOutcome();
        else if (!resolvingTurn)
        {
            roadPanel.style.display = DisplayStyle.None;
            // Present the choice or chest after the lesson, never over its controls.
            if (!choiceHandled && Trail?.Awaiting == true)
            {
                if (guide.ShowingTip)
                    return;
                choiceHandled = true;
                ShowChoice(() => resultDone = true);
                return;
            }
            if (!chestHandled && settlement?.drops?.Length > 0)
            {
                if (guide.ShowingTip)
                    return;
                chestHandled = true;
                RevealChest(settlement.drops[0]);
                return;
            }
            if (
                card.turns == 1
                && !string.IsNullOrEmpty(Trail?.extension)
                && Trail.extensions > 0
                && (Trail.extend_ready || RewardAds.Play != null)
            )
                Label("info").text = $"ラッシュ終了　街の探索録で {Trail.ad_turns} 戦延長できます";
            resultDone = true;
        }
    }

    void ShowOutcome()
    {
        if (duel.Rival != 0)
        {
            Banner(
                !string.IsNullOrEmpty(card.chest) ? "夜空への道は残っている" : "ここで道が途切れた",
                !string.IsNullOrEmpty(card.chest) ? "次の出撃でもう一度挑めます" : "",
                false
            );
            return;
        }
        if (card.HasOmen && card.routes?.Length > 0 && resultTime < .64f)
        {
            int slot = (int)(resultTime * 13) % card.routes.Length;
            Banner(card.routes[slot].name, "星の行き先", false);
        }
        else if (card.reversal && resultTime < 1.36f)
            Banner("道が途切れた…", "", false);
        else if (card.tier >= 2 && resultTime < 1.45f)
        {
            int shown = Mathf.RoundToInt(
                card.amount * Mathf.SmoothStep(0, 1, Mathf.Clamp01((resultTime - .25f) / .7f))
            );
            Banner(
                card.tier == 3 ? "超大量！" : "大量！",
                card.rush == "gold" ? $"+{shown:N0} G" : $"ジュエル +{shown:N0}"
            );
        }
        else if (card.ruin || card.target == "forge")
            Banner("砂嵐の向こうに…", "輝石の廃都への道が開いた");
        else if (!string.IsNullOrEmpty(card.starts))
            Banner(
                (card.promoted ? "昇格　" : "") + JourneyState.RushName(card.starts),
                card.turns > 1 && card.starts is "gold" or "crimson"
                    ? "今のラッシュ終了後に開始"
                    : "次の戦闘から開始"
            );
        else if (!string.IsNullOrEmpty(card.target))
            Banner(
                (card.reversal ? "逆転！　" : "") + card.target_name + "へ",
                card.next_shift > 1 ? $"ジュエル ×{card.next_shift}" : "次の行き先が決まった"
            );
        else if (card.site == "fairy")
            Banner("妖精の祝福", "次のラッシュが延びる");
        else if (card.site == "tower")
            Banner(card.floor + "階 踏破", $"ジョブPT +{duel.Foe.JobPoints}");
        else if (card.site == "falls")
            Banner(
                card.maxed ? "上限に到達済み" : "鍛錬の力を得た",
                card.maxed ? $"ジュエル +{card.jewels}" : "今の職業の上限が上がった"
            );
        else if (card.Phantom)
            Banner("称号を獲得", card.honor);
        else if (!string.IsNullOrEmpty(card.chest))
            Banner("星の宝箱", card.site == "sky" ? "金の宝箱" : "虹の宝箱");
        else if (card.site == "forge")
            Banner("神鍛の輝石", "SR・URを一段階強化できる");
        else if (card.HasOmen)
            Banner("道の終わり", "", false);
    }

    void Visit()
    {
        if (autoEnabled && duel.Foe.Visit && !card.Phantom)
        {
            Observe("V");
            return;
        }
        OpenPage(card.title, null);
        var scene = Box(journalPage, "memory");
        var s = new Site
        {
            id = card.site,
            stars = card.stars,
            guise = card.foe.guise,
            pos = card.foe.species,
        };
        JourneyArt.BindMemory(scene, s, heroCharacter, rivalCharacter, inventory.IconId);
        Note(journalPage, card.Phantom ? card.story : Feature(card.foe.mechanic), "journalConfirm");
        if (card.Phantom)
            Note(journalPage, "限定称号　" + card.honor, "journalAccent");
        void Fight()
        {
            CloseJournal();
            waitingVisit = false;
            root.Q("commands").style.display = duel.RivalOpens
                ? DisplayStyle.None
                : DisplayStyle.Flex;
            autoToggle.SetEnabled(true);
            roadPanel.style.display = DisplayStyle.None;
        }
        if (card.site == "sleep")
        {
            Footer("wake", "起こす", Fight);
            Footer("leaveDragon", "立ち去る", () => Observe("L"));
        }
        else if (card.site == "peddler")
        {
            Note(journalPage, "行商人から飾りを一つ受け取れます。");
            for (int i = 1; i <= 3; i++)
            {
                string id = "V" + i;
                Footer("take" + id, MerchantGift(i), () => Observe(id));
            }
        }
        else if (duel.Foe.Visit)
        {
            string button = card.site switch
            {
                "child" => "親のもとへ送る",
                "whale" => "背に乗る",
                "feast" => "宴に加わる",
                "picker" => "星を集める",
                "fairy" => "踊りを見届ける",
                "goddess" => "宝箱の前へ",
                "future" => "街を歩く",
                "root" => "扉をたどる",
                _ => "見届ける",
            };
            Footer("observe", button, () => Observe("V"));
        }
        else
            Footer("facePhantom", "戦いに挑む", Fight);
    }

    void Observe(string act)
    {
        CloseJournal();
        waitingVisit = false;
        duel.Observe(act == "L");
        if (runId != null)
            runActs.Add(act);
        inventory.RecordResult(duel);
        if (duel.Rival == 0)
            wins++;
        CloseBatch();
        Finish();
    }

    void RevealChest(Relic item)
    {
        OpenPage(card.title, null);
        bool rainbow = item.rank != "R";
        var chest = Box(journalPage, "nightChest");
        chest.generateVisualContent += ctx => JourneyArt.Chest(ctx, rainbow);
        Note(journalPage, rainbow ? "虹の宝箱" : "金の宝箱", "journalHeading");
        void Reveal()
        {
            OpenPage("星の贈り物", null);
            var crest = Box(journalPage, "nightChest");
            crest.generateVisualContent += ctx => JourneyArt.Chest(ctx, rainbow, true);
            Note(journalPage, item.Caption, "journalHeading");
            Note(journalPage, StatsLine(item), "journalAccent");
            Note(journalPage, item.flavor, "journalConfirm");
            Cue("Treasure");
            void End()
            {
                CloseJournal();
                resultDone = true;
            }
            Footer("keepDrop", "受け取る", End);
            if (autoEnabled)
                crest.schedule.Execute(End).ExecuteLater(2000);
        }
        Footer("openChest", "開ける", Reveal);
        if (autoEnabled)
            chest.schedule.Execute(Reveal).ExecuteLater(750);
    }
}
