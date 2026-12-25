using System;
using System.Linq;
using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static Farland.Presentation.PanelArt;

namespace Farland.Presentation
{
    internal sealed partial class TownScreen
    {
        Texture2D tavernScene;

        void TavernButton(VisualElement commands)
        {
            var button = Choice(commands, "tavern", "", OpenBoard);
            button.generateVisualContent += TownArt.Trim;
            Box(button, "tavernIcon").generateVisualContent += TownArt.Tankard;
            var column = Box(button, "tavernInfo");
            Text(column, "酒場", "commandTitle");
            Text(column, "", "tavernState");
        }

        void RefreshTavern()
        {
            var label = menu.Q<Label>("tavernState");
            int accepted = 0,
                open = 0;
            foreach (var quest in map.quests.hunts)
            {
                if (bag.HuntStatus(quest.id) == HuntState.Accepted)
                    accepted++;
                else if (
                    bag.HuntStatus(quest.id) == HuntState.Offered
                    && bag.CanHunt(map.FindField(quest.routeId), quest)
                )
                    open++;
            }
            label.text =
                accepted > 0 ? "受注中"
                : open > 0 ? "討伐依頼"
                : "";
            label.style.display = label.text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void TavernBackdrop(MeshGenerationContext ctx)
        {
            if (!tavernScene)
                return;
            var r = ctx.visualElement.contentRect;
            if (r.width <= 0 || r.height <= 0)
                return;
            float aspect = r.width / r.height * tavernScene.height / tavernScene.width;
            float w = Mathf.Min(1, aspect);
            float h = Mathf.Min(1, 1 / aspect);
            Quad(
                ctx,
                r,
                Color.white,
                Color.white,
                tavernScene,
                new Rect(.91f * (1 - w), .5f * (1 - h), w, h)
            );
            Quad(
                ctx,
                new Rect(0, 0, r.width, 238),
                new Color(.06f, .03f, .04f, .93f),
                new Color(.06f, .03f, .04f, 0)
            );
        }

        void TavernPanel()
        {
            Show(false);
            if (!tavernScene)
                tavernScene = Resources.Load<Texture2D>("Art/HuntTavern");
            AddToClassList("viewTavern");
        }

        string HuntLabel(QuestCatalog.Hunt quest) =>
            !bag.CanHunt(map.FindField(quest.routeId), quest)
                ? "未解放"
                : bag.HuntStatus(quest.id) switch
                {
                    HuntState.Accepted => "受注中",
                    HuntState.Cleared => "達成済み",
                    _ => "募集中",
                };

        // New contracts appear on the board when their preceding hunt is complete.
        // The locked route still lets the player read the next contract and find its prerequisite.
        bool Posted(QuestCatalog.Hunt quest) =>
            string.IsNullOrEmpty(quest.prerequisite) || bag.HuntStatus(quest.prerequisite) == HuntState.Cleared;

        void OpenBoard()
        {
            var hunts = Array.FindAll(map.quests.hunts, Posted);
            if (hunts.Length == 1)
            {
                OpenTavern(hunts[0]);
                return;
            }
            TavernPanel();
            Text(options, "酒場　依頼一覧", "panelTitle");
            var list = new ScrollView(ScrollViewMode.Vertical) { name = "huntBoard" };
            options.Add(list);
            foreach (var quest in hunts)
            {
                var row = Choice(list, "hunt-" + quest.id, "", () => OpenTavern(quest));
                row.AddToClassList("huntEntry");
                var meta = Box(row, "entrySummary");
                Text(meta, quest.title, "entryTitle");
                Text(
                    meta,
                    $"Lv. {Opponent.Find(quest.target).Level}　{map.FindField(quest.routeId).title}　報酬　{quest.Rewards}",
                    "entryReward"
                );
                Text(row, HuntLabel(quest), "questSeal")
                    .EnableInClassList("done", bag.HuntStatus(quest.id) == HuntState.Cleared);
            }
            Choice(options, "back", "広場に戻る", () => Home());
        }

        void OpenTavern(QuestCatalog.Hunt quest)
        {
            var site = map.FindField(quest.routeId);
            TavernPanel();
            var foe = quest.Encounter();
            var status = bag.HuntStatus(quest.id);
            var prerequisite = map.quests.Find(bag.MissingHunt(site, quest));
            string practice = map.HuntField && bag.Unlocked(map.HuntField) ? "坑道" : "草原";
            bool unlocks = site.requiredQuest == quest.id;
            bool done = status == HuntState.Cleared;
            bool taken = status == HuntState.Accepted;

            var heading = Box(options, "tavernHeading");
            Text(heading, "酒場　討伐依頼", "panelTitle");
            var state = Text(heading, HuntLabel(quest), "questSeal");
            state.EnableInClassList("done", done);
            var notice = Box(options, "questNotice");
            var beast = Box(notice, "questMonster");
            var art = MonsterArt.Load(foe.Kind);
            beast.generateVisualContent += ctx =>
            {
                var r = beast.contentRect;
                var uv = art.Frame(0);
                var size = art.Size(0);
                size *= Mathf.Min(r.width / size.x, r.height / size.y);
                Quad(
                    ctx,
                    new Rect(r.center - size / 2, size),
                    Color.white,
                    Color.white,
                    art.Atlas,
                    uv
                );
            };
            var dossier = Box(notice, "questDetails");
            Text(dossier, quest.title, "huntTitle");
            Text(
                dossier,
                $"Lv.{foe.Level} {foe.Element.Name()}　HP {foe.MaxHp}　攻撃 {foe.Stats.Attack}　防御 {foe.Stats.Defense}",
                "questStats"
            );
            Text(dossier, done ? quest.completed : quest.brief, "huntStory");
            var reward = Box(options, "huntReward");
            Text(
                reward,
                $"{(unlocks ? (done ? "解放済み" : "討伐で解放") : "討伐場所")}　{site.title}",
                "huntAccess"
            );
            Text(reward, $"{(done ? "獲得済み" : "報酬")}　{quest.Rewards}", "huntPay");

            if (!done && quest.starterLevel > 0)
            {
                string hint = $"初期装備 Lv. {quest.starterLevel}〜";
                if (unlocks && site.equippedLevel > 0)
                    hint += $"　{site.EquipmentHint}";
                Text(options, hint, "huntLevel");
            }
            var shop = Array.Find(map.facilities, f => f.service == TownLayout.Service.Equipment);
            var plan = done || prerequisite != null
                ? new TownInventory.HuntPlan(TownInventory.HuntStep.Ready)
                : bag.PrepareHunt(map, quest);
            var upgrade = plan.Gear;
            bool owned = upgrade != null && bag.Owns(upgrade.Id);
            string condition =
                $"HP {bag.CurrentHp}/{bag.Stats.MaxHp}　{bag.Equipment.Weapon.Name}　{bag.Equipment.Armor?.Name ?? "防具なし"}";
            int fee = bag.InnCost(map.development);
            bool camp = bag.Gold < fee;
            string preparation = plan.Step switch
            {
                TownInventory.HuntStep.Equipment => owned
                    ? $"持ち物の「{upgrade.Name}」を装備しよう。"
                    : $"{upgrade.Slot.Name()}を新調しよう　{upgrade.Name}（{plan.Price:N0} G）",
                TownInventory.HuntStep.Rest => camp
                    ? "野宿でHPを回復してから挑もう。"
                    : "宿屋でHPとMPを回復してから挑もう。",
                TownInventory.HuntStep.Training => $"今の装備では苦戦しそうだ。{practice}で鍛えよう。",
                _ => "討伐に挑む準備が整った。",
            };
            bool advised = plan.Step != TownInventory.HuntStep.Ready;
            if (done)
                Text(
                    options,
                    unlocks
                        ? $"「出撃」からも{site.title}へ向かえます。"
                        : "この依頼は達成済みです。",
                    "huntHint"
                );
            else if (prerequisite != null)
                Text(
                    options,
                    $"先に「{prerequisite.title}」を達成しよう。",
                    "huntHint"
                );
            else
                Text(options, condition + "\n" + preparation, "huntHint")
                    .EnableInClassList("caution", advised);
            var actions = Box(options, "huntActions");
            if (!done && prerequisite == null)
            {
                if (plan.Step == TownInventory.HuntStep.Rest)
                    Choice(
                        actions,
                        "prepareHunt",
                        camp ? "野宿する" : $"宿泊　{fee:N0} G",
                        () =>
                        {
                            Home();
                            Rest();
                            OpenTavern(quest);
                        }
                    );
                else if (plan.Step == TownInventory.HuntStep.Training)
                    Choice(actions, "prepareHunt", $"{practice}で鍛える", Destinations);
                else
                    Choice(
                        actions,
                        "prepareHunt",
                        upgrade == null ? "装備を確認"
                            : owned ? "持ち物で装備"
                            : upgrade.Slot.Name() + "を見る",
                        () =>
                            OpenGear(
                                owned || upgrade == null ? null : shop,
                                "酒場に戻る",
                                () => OpenTavern(quest),
                                upgrade?.Id ?? bag.Equipment.Weapon.Id
                            )
                    );
            }
            if (done)
            {
                if (quest.Item != null && bag.Owns(quest.rewardItem))
                    Choice(
                        actions,
                        "seeReward",
                        "報酬品を見る",
                        () =>
                            OpenGear(null, "酒場に戻る", () => OpenTavern(quest), quest.rewardItem)
                    );
                Choice(actions, "enterField", site.title + "へ", () => depart(site, null));
            }
            else if (prerequisite != null)
                Choice(
                    actions,
                    "requiredHunt",
                    "前の依頼を見る",
                    () => OpenTavern(prerequisite)
                );
            else if (taken)
                Choice(
                    actions,
                    "startHunt",
                    advised ? "強敵に挑む" : "討伐に出る",
                    () => depart(site, quest.id)
                );
            else
                Choice(
                    actions,
                    "acceptHunt",
                    "依頼を受ける",
                    () =>
                    {
                        if (bag.TryAcceptHunt(quest.id))
                            OpenTavern(quest);
                    }
                );
            if (map.quests.hunts.Count(Posted) > 1)
                Choice(options, "back", "依頼一覧に戻る", OpenBoard);
            else
                Choice(options, "back", "広場に戻る", () => Home());
        }
    }
}
