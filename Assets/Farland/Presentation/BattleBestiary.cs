using System;
using System.Linq;
using Farland.Core;
using Farland.Presentation;
using UnityEngine;
using UnityEngine.UIElements;
using static Farland.Presentation.JourneyUI;

namespace Farland.Presentation
{
    [Serializable]
    public sealed class Bestiary
    {
        [Serializable]
        public sealed class Entry
        {
            public int species,
                guise;
            public long defeats;
            public string place,
                site,
                lore;
            public FieldEnemy foe;
            public bool Known => defeats > 0 && foe != null;
        }

        [Serializable]
        public sealed class Section
        {
            public string id,
                tab,
                title,
                area,
                prize;
            public int total,
                defeated,
                power,
                quantity;
            public string Prize => $"{prize} ×{Math.Max(1, quantity)}";
            public bool claimed;
            public Entry[] entries;
            public bool Ready =>
                !string.IsNullOrEmpty(area) && total > 0 && defeated == total && !claimed;
        }

        public Section[] sections;
    }
}

public sealed partial class BattleScreen
{
    Action bestiaryBack;

    void ReadBestiary(Action back)
    {
        bestiaryBack = back;
        OpenPage("モンスター図鑑", bestiaryBack);
        StartCoroutine(
            ReadPage(
                "bestiary",
                json =>
                {
                    var book = JsonUtility.FromJson<Bestiary>(json);
                    if (
                        book?.sections == null
                        || book.sections.Length == 0
                        || book.sections.Any(s => s?.entries == null)
                    )
                    {
                        Notice("図鑑を開けませんでした。もう一度お試しください。");
                        return;
                    }
                    var ready = book.sections.FirstOrDefault(s => s.Ready);
                    inventory.BestiaryReady = ready != null;
                    BestiaryPage(book, ready ?? book.sections[0]);
                }
            )
        );
    }

    void BestiaryPage(Bestiary book, Bestiary.Section section, float offset = 0)
    {
        int count = book.sections.Sum(s => s.defeated),
            total = book.sections.Sum(s => s.total);
        OpenPage($"モンスター図鑑　{count} / {total}", bestiaryBack);
        var scroll = journal.Q<ScrollView>("journalScroll");
        var frame = scroll.parent;
        var tabs = Box(frame, "bookTabs");
        frame.Insert(frame.IndexOf(scroll), tabs);
        foreach (var page in book.sections)
        {
            var tab = ActionButton(
                tabs,
                "bookTab" + page.id,
                page.tab,
                () => BestiaryPage(book, page),
                "bookTab"
            );
            tab.EnableInClassList("chosen", page == section);
            if (page.Ready)
                Box(tab, "prizeMark");
        }
        var line = Box(journalPage, "bookHeading");
        Note(line, section.title, "bookField");
        Note(line, $"{section.defeated} / {section.total} 種", "bookCount");
        var track = Box(journalPage, "bookTrack");
        Box(track, "bookProgress").style.width = Length.Percent(
            100f * section.defeated / Math.Max(1, section.total)
        );
        track.EnableInClassList("complete", section.total == section.defeated);
        if (!string.IsNullOrEmpty(section.area))
            BestiaryPrize(book, section);
        else
            Note(journalPage, "フィールドの達成報酬には含まれません。", "bookHint");

        var grid = Box(journalPage, "bookGrid");
        foreach (var entry in section.entries)
        {
            var button = ActionButton(
                grid,
                "monster" + entry.species,
                "",
                () =>
                {
                    if (entry.Known)
                        MonsterDetail(book, section, entry, scroll.scrollOffset.y);
                },
                "bookCard"
            );
            button.SetEnabled(entry.Known);
            var icon = Box(button, "bookPortrait");
            Creature(icon, entry.guise, "bookIcon", silhouette: !entry.Known);
            var info = Box(button, "bookInfo");
            Note(info, entry.Known ? entry.foe.name : "？？？", "bookName");
            Note(info, entry.Known ? $"討伐 {entry.defeats:N0} 体" : "未討伐", "bookKills");
        }
        if (section.defeated < section.total)
            Note(journalPage, "討伐済みのモンスターをタップして詳細を確認", "bookHint");
        if (offset > 0)
            scroll.schedule.Execute(() => scroll.scrollOffset = new Vector2(0, offset));
    }

    void BestiaryPrize(Bestiary book, Bestiary.Section s)
    {
        var row = Box(journalPage, "bookPrize");
        row.EnableInClassList("ready", s.Ready);
        RecruitGuide.King(row, inventory.Allegiance);
        var info = Box(row, "bookInfo");
        Note(info, s.Prize, "bookPrizeName");
        Note(info, $"スタミナ +{s.power}{(s.quantity > 1 ? "／個" : "")}", "bookHint");
        if (s.Ready)
            ActionButton(
                row,
                "claimBestiary",
                "報酬を受け取る",
                () => ClaimBestiary(book, s),
                "bookClaim"
            );
        else
            Note(
                row,
                s.claimed ? "受取済み" : $"全{s.total}種で達成\nあと {s.total - s.defeated} 種",
                s.claimed ? "bookReceived" : "bookGoal"
            );
    }

    void ClaimBestiary(Bestiary book, Bestiary.Section s)
    {
        void Granted(string json)
        {
            var receipt = JsonUtility.FromJson<CloudState>(json);
            if (receipt?.stamina == null)
            {
                Notice("受け取り状況を確認できませんでした。図鑑を開き直してください。");
                return;
            }
            // If the refresh failed after the grant, the receipt itself is still
            // authoritative. Never replace a newer inventory with an older receipt.
            if (Cloud?.State == null || Cloud.State.revision < receipt.revision)
            {
                inventory.SyncStamina(receipt.stamina);
                inventory.BestiaryReady = receipt.bestiary_ready;
            }
            s.claimed = true;
            Cue("Treasure");
            RoyalAward(book, s);
        }

        StartCoroutine(Transaction("claim_bestiary", $"\"field\":{Q(s.area)}", Granted));
    }

    void RoyalAward(Bestiary book, Bestiary.Section s)
    {
        void Back() => BestiaryPage(book, s);
        OpenPage("国王からの褒賞", Back);
        var message = Box(journalPage, "awardMessage");
        RecruitGuide.King(message, inventory.Allegiance);
        Note(message, $"{inventory.Allegiance.Name()}の国王", "bookPrizeName");
        Note(
            message,
            $"「{s.title}の全{s.total}種を討ち果たしたか。\n見事な働きだ。次の旅に役立ててくれ」",
            "awardSpeech"
        );
        var grant = Box(journalPage, "awardGrant");
        Note(grant, $"{s.Prize} を受け取りました", "awardName");
        Note(grant, $"街のスタミナ欄から使うと1個で {s.power} 回復します。", "bookHint");
        Footer("backToBook", "図鑑に戻る", Back).AddToClassList("quiet");
        Footer(
            "openRecovery",
            "スタミナ回復へ",
            () =>
            {
                CloseJournal();
                town.OpenStamina();
            }
        );
    }

    void MonsterDetail(Bestiary book, Bestiary.Section section, Bestiary.Entry entry, float offset)
    {
        OpenPage("モンスター詳細", () => BestiaryPage(book, section, offset));
        var foe = entry.foe;
        var scene = Box(journalPage, "bookScene");
        var field = town.Layout.FindField(foe.field);
        var scenery = EncounterScenery.Load(entry.site);
        if (
            field
            && string.IsNullOrEmpty(entry.site)
            && (Species)entry.guise is Species.Mimic or Species.StarStag
        )
            scenery = EncounterScenery.ForBattle(field, Opponent.Find((Species)entry.guise));
        var texture = scenery.Atlas ? scenery.Atlas : field?.scenery;
        if (texture)
            scene.generateVisualContent += ctx =>
            {
                Rect rect = scene.contentRect;
                if (rect.width <= 0 || rect.height <= 0)
                    return;
                float aspect = rect.width / rect.height;
                float crop = Mathf.Min(1, texture.width / (aspect * texture.height));
                var uv = scenery.Atlas
                    ? scenery.Crop(aspect, .6f)
                    : new Rect(0, (1 - crop) * .62f, 1, crop);
                PanelArt.Quad(ctx, rect, Color.white, new Color(.69f, .75f, .83f), texture, uv);
                PanelArt.Halo(
                    ctx,
                    new Vector2(rect.width * .235f, rect.height * .88f),
                    new Color(0, 0, .05f, .85f),
                    rect.width * .2f,
                    .15f
                );
            };
        Creature(scene, entry.guise, "bookCreature", animate: true);
        var caption = Box(scene, "bookCaption");
        Note(caption, foe.name, "monsterName");
        Note(caption, $"Lv. {foe.level}　{((Element)foe.element).Name()}属性", "monsterLevel");
        Note(caption, entry.place, "monsterSite");
        Note(caption, $"討伐 {entry.defeats:N0} 体", "monsterTotal");

        Note(journalPage, entry.lore, "monsterLore");
        Note(journalPage, "直近の討伐記録", "bookField");
        var stats = Box(journalPage, "monsterStats");
        void Stat(string name, int value)
        {
            var cell = Box(stats, "monsterStat");
            Note(cell, name, "statTitle");
            Note(cell, $"{value:N0}", "statResult");
        }
        Stat("HP", foe.hp);
        Stat("MP", foe.mp);
        Stat("攻撃", foe.attack);
        Stat("防御", foe.defense);
        Stat("速さ", foe.speed);
        Stat("知力", foe.intelligence);
        Stat("信仰", foe.faith);
        Stat("神秘", foe.mystery);
        var skill = Box(journalPage, "monsterSkill");
        Note(skill, "技", "statTitle");
        Note(skill, string.IsNullOrEmpty(foe.skill) ? "なし" : foe.skill, "statResult");
        string feature = Feature(foe.mechanic, foe.intensity);
        if (!string.IsNullOrEmpty(feature))
            Note(journalPage, feature, "bookHint");
        var payout = Box(journalPage, "monsterPayout");
        Note(payout, $"{foe.gold:N0} G", "payoutGold");
        Note(payout, $"{foe.xp:N0} EXP", "payoutXp");
        Note(payout, $"{foe.job_points:N0} ジョブPT", "payoutJob");
        if (foe.jewels > 0)
            Note(payout, $"ジュエル {foe.jewels:N0} 個", "payoutJewels");

        var known = section.entries.Where(e => e.Known).ToArray();
        if (known.Length < 2)
            return;
        int index = Array.IndexOf(known, entry);
        void Step(int delta) =>
            MonsterDetail(
                book,
                section,
                known[(index + known.Length + delta) % known.Length],
                offset
            );
        Footer("previousMonster", "‹　前の記録", () => Step(-1)).AddToClassList("quiet");
        Footer("nextMonster", "次の記録　›", () => Step(1)).AddToClassList("quiet");
    }
}
