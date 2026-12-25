using Farland.Core;
using UnityEngine.UIElements;

namespace Farland.Presentation
{
    internal sealed partial class RecruitGuide
    {
        static JobAbility Technique => JobAbility.StrongBlow;
        static string Skill => Technique.Name;
        bool CanLearn => bag.Needs(RecruitLesson.Learn) && bag.Stats.CanLearn(Technique);
        bool Practicing => bag.Needs(RecruitLesson.Practice) && bag.Stats.KnowsStrongBlow;
        bool RestNeeded =>
            bag.Needs(RecruitLesson.Rest)
            && (
                bag.CurrentHp <= bag.Stats.MaxHp / 2
                || (Practicing && bag.CurrentMp < bag.Stats.StrongBlowCost)
            )
            && (bag.CurrentHp < bag.Stats.MaxHp || bag.Gold > 0);
        static string MimicPrize =>
            $"{Opponent.MimicMinGold:N0}〜{Opponent.MimicMaxGold:N0} Gと{Opponent.Find(Species.Mimic).Experience} EXP";
        bool AtCareerLevel => bag.Stats.Level >= JobChange.MinimumLevel;
        bool Eligible => AtCareerLevel && bag.JobsUnlocked;

        bool PreparingCareer(TownLayout map) =>
            bag.Needs(RecruitLesson.CareerGoal)
            && map.HuntField
            && bag.Unlocked(map.HuntField)
            && !Eligible;

        bool ExplainFifty(VisualElement target, System.Action resume)
        {
            if (!AtCareerLevel || !bag.Needs(RecruitLesson.LevelFifty))
                return false;
            var title = bag.JobsUnlocked
                ? "Lv.50　転職できます"
                : "Lv.50　あと" + bag.ToJobUnlock + " PT";
            Tip(
                RecruitLesson.LevelFifty,
                target,
                title,
                $"Lv.{PlayerStats.LevelCap}まで育てると、転職後の能力は高くなりやすいですよ。でも序盤は、新しい職が解放されたらすぐに転職するのがおすすめです。",
                resume,
                mood: Mood.Celebration
            );
            return true;
        }

        bool usedSkill;
        bool retryRetreat;

        public void Plaza(VisualElement town, TownLayout map, FieldLayout unlocked = null)
        {
            Hide();
            if (unlocked && bag.HasTutorial)
            {
                // Explain this unlock once on return. Acknowledging it must not consume
                // the separate career goal or prevent going straight to the new field.
                string message = unlocked.routeId switch
                {
                    "sanctuary" => $"通常戦の報酬は {unlocked.Rewards}。\n10種を討伐したら図鑑から霊気の丹を2個受け取れますよ。",
                    "mine" => "敵が強いエリアほどEXPとGoldが増え、出会える特殊エリアの種類も増えます。\n「黄金の宮殿」では大金を、「古戦場跡」では貴重なジュエルを狙えますよ。",
                    _ => $"通常戦の報酬は {unlocked.Rewards}。\n特殊エリアで勝てば、貴重な報酬が手に入りますよ。",
                };
                Tip(
                    RecruitLesson.None,
                    town.Q("depart"),
                    $"{unlocked.title}を解放！",
                    message,
                    () => Plaza(town, map),
                    mood: Mood.Celebration
                );
                card?.AddToClassList("areaRewards");
                return;
            }
            ShowPlazaLesson(town, map);
            // Several milestones can become available on the same victory. Skipping
            // one should reveal the next one without another round trip to town.
            if (topic != RecruitLesson.None)
                afterClose ??= () => Plaza(town, map);
        }

        bool ShowHuntAdvice(VisualElement town, TownLayout map)
        {
            if (
                !bag.GuidingHunt
                || !map.HuntField
                || bag.Unlocked(map.HuntField)
                || bag.NewEquipment != ItemId.None
            )
                return false;
            var quest = map.quests.Find(map.HuntField.requiredQuest);
            bool accepted = bag.HuntStatus(quest.id) == HuntState.Accepted;
            var plan = bag.PrepareHunt(map, quest);
            var foe = Opponent.Find(quest.target).Name;
            if (plan.Step == TownInventory.HuntStep.Equipment)
            {
                if (!bag.Needs(RecruitLesson.Outfit))
                    return false;
                var item = plan.Gear;
                bool owned = bag.Owns(item.Id);
                var slot = item.Slot.Name();
                Tip(
                    RecruitLesson.Outfit,
                    town.Q(owned ? "equipment" : "shop"),
                    owned ? $"討伐に備えて{slot}を装備" : $"討伐に備えて{slot}を新調",
                    owned
                            ? $"持ち物の「{item.Name}」が使えますよ。装備してから、{foe}に挑む準備を続けましょう。"
                        : item.Slot == EquipmentSlot.Weapon
                            ? $"今の武器では{foe}に苦戦しそうです。武具店の「{item.Name}」（{plan.Price:N0} G）に替えましょう。"
                        : $"まず武具店で「{item.Name}」（{plan.Price:N0} G）をそろえましょう。武器も忘れずに確かめましょうね。"
                );
                return true;
            }
            if (!bag.Needs(RecruitLesson.Tavern))
                return false;
            if (plan.Step == TownInventory.HuntStep.Rest)
            {
                int fee = bag.InnCost(map.development);
                Tip(
                    RecruitLesson.Tavern,
                    town.Q("innMenu"),
                    "討伐の前にひと休み",
                    fee > bag.Gold
                        ? "宿代が足りなくても、野宿でHPを全回復できます。体力を戻してから挑みましょうね。"
                        : $"{foe}は強敵です。宿屋で休んで、HPとMPを全回復しましょう。宿代は{fee:N0} Gです。"
                );
                return true;
            }
            if (CanLearn)
                return false;
            if (plan.Step == TownInventory.HuntStep.Training)
            {
                Tip(
                    RecruitLesson.Tavern,
                    town.Q("depart"),
                    $"{foe}はまだ強敵です",
                    $"{map.field.title}でもう少し鍛えましょう。武器と防具を整えて、準備ができたらまたお知らせしますね。",
                    mood: Mood.Concern
                );
                return true;
            }
            Tip(
                RecruitLesson.Tavern,
                town.Q("tavern"),
                accepted ? "酒場から討伐に再挑戦" : "酒場で討伐依頼を",
                accepted
                    ? $"「{quest.title}」は受注中です。準備が整いましたね。酒場からもう一度挑んでみましょう。"
                    : $"装備が整いましたね。酒場で「{quest.title}」を受けましょう。討伐すると{map.HuntField.title}へ進めますよ。"
            );
            return true;
        }

        void ShowPlazaLesson(VisualElement town, TownLayout map)
        {
            if (!bag.HasTutorial)
                return;
            var field = map.field.title;
            if (bag.Needs(RecruitLesson.Letter))
            {
                Letter(field, () => Plaza(town, map));
                return;
            }
            if (ExplainFifty(town.Q("heroPortrait"), () => Plaza(town, map)))
                return;
            if (Eligible && bag.Needs(RecruitLesson.JobChange))
            {
                Tip(
                    RecruitLesson.JobChange,
                    town.Q("heroPortrait"),
                    "転職の準備が整いました",
                    "剣士・シーフ・僧侶・魔術師を選べますよ。左下の顔を押し、「転職」で見比べてみましょう。",
                    mood: Mood.Celebration
                );
                return;
            }
            if (PreparingCareer(map))
            {
                Tip(
                    RecruitLesson.CareerGoal,
                    town.Q("depart"),
                    AtCareerLevel ? "次はジョブLv.2へ" : "次の目標　キャラLv.50",
                    AtCareerLevel
                            ? $"見習い戦士のジョブLv.2まであと{bag.ToJobUnlock} PT。{map.HuntField.title}で戦いを重ねましょうね。"
                        : bag.JobsUnlocked
                            ? $"4つの職が解放されましたね。{map.HuntField.title}で戦いを重ねて、転職できるLv.50を目指しましょう。"
                        : $"{map.HuntField.title}で戦いを重ねましょう。キャラLv.50と見習い戦士のジョブLv.2で、4つの職に転職できますよ。",
                    mood: Mood.Welcome
                );
                return;
            }
            if (ExplainLevel(town.Q("heroPortrait"), () => Plaza(town, map)))
                return;
            if (StarterOffer(map) is { } offer)
            {
                var gear = Gear.Find(offer.item);
                bool owned = bag.Owns(gear.Id);
                bool first = bag.Equipment.Armor == null && bag.Equipment.Accessory == null;
                Tip(
                    RecruitLesson.StarterKit,
                    town.Q(owned ? "equipment" : "shop"),
                    owned ? gear.Name + "を装備しましょう"
                        : first ? $"支度金で初めての装備を　{bag.Gold:N0} G"
                        : $"あと一つ　{gear.Name}",
                    owned
                            ? $"「持ち物」に{gear.Name}がありますよ。出撃の前に「装備する」を押しましょう。"
                        : first
                        && StarterOffer(map, only: EquipmentSlot.Accessory) is { } ring
                        && gear.Slot == EquipmentSlot.Armor
                        && offer.price + ring.price <= bag.Gold
                            ? $"防具とアクセサリが空いていますね。武具店で{gear.Name}（{offer.price} G）と{Gear.Find(ring.item).Name}（{ring.price} G）をそろえましょう。"
                        : $"武具店で一番安い{gear.Slot.Name()}は「{gear.Name}」（{offer.price} G）です。身につけてから出撃しましょうね。",
                    mood: Mood.Welcome
                );
                return;
            }
            if (bag.Needs(RecruitLesson.Field))
            {
                Tip(
                    RecruitLesson.Field,
                    town.Q("depart"),
                    "初めての出撃",
                    $"さあ、「出撃」から{field}へ。\nまずは一緒に腕を磨きましょうね。",
                    mood: Mood.Welcome
                );
                return;
            }
            if (RestNeeded)
            {
                bool camp = bag.InnCost(map.development) > bag.Gold;
                if (!camp || bag.CurrentHp < bag.Stats.MaxHp)
                {
                    Tip(
                        RecruitLesson.Rest,
                        town.Q("innMenu"),
                        camp ? "野宿で体力を回復" : "次の出撃に備えて",
                        camp
                            ? "宿代が足りなくても大丈夫。野宿でHPを全回復できますよ。MPは戻らないので気をつけてね。"
                            : $"宿屋でひと休みしませんか？　今なら{bag.InnCost(map.development):N0} GでHPもMPも全回復しますよ。"
                    );
                    return;
                }
            }
            if (ShowHuntAdvice(town, map))
                return;
            if (CanLearn)
            {
                Tip(
                    RecruitLesson.Learn,
                    town.Q("heroPortrait"),
                    $"ジョブPT　{bag.Stats.Training.Available} PT",
                    $"「{Skill}」を覚えられますよ。左下の顔アイコンを押して、ステータスを開いてくださいね。"
                );
                return;
            }
            if (bag.Needs(RecruitLesson.Equip))
            {
                Tip(
                    RecruitLesson.Equip,
                    town.Q("equipment"),
                    "新しい装備を身につけて",
                    $"「持ち物」で{Gear.Find(bag.NewEquipment).Name}を選んで、「装備する」を押してくださいね。"
                );
                return;
            }
            if (bag.ReadyToShop && town.Q("shop") != null)
            {
                var shop = System.Array.Find(
                    map.facilities,
                    f => f.service == TownLayout.Service.Equipment
                );
                var item = Gear.Find(Suggestion(map, shop));
                Tip(
                    RecruitLesson.Shop,
                    town.Q("shop"),
                    $"装備を整えるなら　{bag.Gold:N0} G",
                    item == null
                        ? "武具店をのぞいてみませんか？　重い装備ほど速さが下がるので、よく見比べてくださいね。"
                        : $"武具店の「{item.Name}」はいかがですか？　今の装備と性能や重さを見比べてみましょう。"
                );
                return;
            }
            if (!Practicing && bag.MarketOrigin != null && MarketNeighbor(map.name) != null)
            {
                if (map.name == bag.MarketOrigin)
                    Tip(
                        RecruitLesson.MarketTour,
                        town.Q("travel"),
                        "街ごとに違う品ぞろえ",
                        "街の特色や属性で、得意な武器種や装備の属性も変わるんですよ。ワールドマップで隣の街を見てみましょう。"
                    );
                else
                    Tip(
                        RecruitLesson.MarketTour,
                        town.Q("shop"),
                        $"{map.title}の武具店へ",
                        "武具店には、どこでも買える共通品と、その街だけの限定品がありますよ。ちょっとのぞいてみませんか？"
                    );
                return;
            }
            if (Practicing)
                Tip(
                    RecruitLesson.Practice,
                    town.Q("depart"),
                    $"「{Skill}」の実戦練習",
                    $"{field}へ戻りましょう。「{Skill}」は戦闘開始時から使えます。使った後は{Duel.StrongBlowCharges}ターンたつと、また使えますよ。"
                );
        }

        // The suggested neighbor comes from the current road graph. Any adjacent
        // destination qualifies, even if the player chooses a different town.
        static MarketCatalog.Market MarketNeighbor(string here)
        {
            var catalog = MarketCatalog.Shared;
            return System.Array.Find(
                catalog.towns,
                m => catalog.Adjacent(here, m.town) && m.exclusive.Length > 0
            );
        }

        public void InspectMarket(VisualElement panel, string here, MarketCatalog.Market selected)
        {
            Hide();
            if (bag.MarketOrigin != here)
                return;
            var catalog = MarketCatalog.Shared;
            if (catalog.Adjacent(here, selected.town))
            {
                Tip(
                    RecruitLesson.MarketTour,
                    panel.Q("moveTown"),
                    $"{selected.title}へ出発",
                    $"{selected.element.Name()}の街は{selected.specialties}が得意です。街道でつながる隣の街へは無料で行けますよ。"
                );
                return;
            }
            var from = catalog.Find(here);
            var next = MarketNeighbor(here);
            if (next == null)
                return;
            Tip(
                RecruitLesson.MarketTour,
                panel.Q("visit" + next.town),
                "隣の街を選びましょう",
                $"{from.element.Name()}の{from.title}は{from.specialties}が中心ですね。{next.element.Name()}の{next.title}を選んで、得意な武器を比べてみましょう。"
            );
        }

        public void LocalStock(VisualElement panel, string townId, bool localOnly, Gear gear)
        {
            if (bag.MarketOrigin == null || bag.MarketOrigin == townId || bag.GuidingHunt)
                return;
            var local = panel.Q<Button>("localGear");
            if (local == null || !local.enabledSelf)
                return;
            if (!localOnly)
            {
                Tip(
                    RecruitLesson.MarketTour,
                    local,
                    "「限定」で絞り込み",
                    "この街ならではの品を探してみましょう。防具やアクセサリにも限定品があるんですよ。",
                    atTop: true
                );
                return;
            }
            var origin = MarketCatalog.Shared.Origin(gear.Id);
            if (origin?.town != townId)
                return;
            bag.Complete(RecruitLesson.MarketTour);
            Tip(
                RecruitLesson.None,
                panel.Q("back"),
                "限定品を見つけましたね",
                $"{gear.Element.Name()}属性の「{gear.Name}」は{origin.title}限定ですよ。今は見るだけでも大丈夫。ほかの街も楽しみですね。",
                Hide,
                atTop: true,
                mood: Mood.Celebration
            );
        }

        public void Destination(VisualElement panel, TownLayout map)
        {
            if (PreparingCareer(map))
            {
                var mine = map.HuntField;
                string progress = bag.JobsUnlocked
                    ? $"転職できるキャラLv.{JobChange.MinimumLevel}まであと{bag.ToJobLevel:N0} EXPです。"
                    : $"見習い戦士のジョブLv.2まであと{JobProgress.WinsFor(bag.ToJobUnlock, mine.jobPoints)}勝。"
                        + (
                            AtCareerLevel
                                ? "達成したら転職できますよ。"
                                : $"転職にはキャラLv.{JobChange.MinimumLevel}も必要です。"
                        );
                Tip(
                    RecruitLesson.CareerGoal,
                    panel.Q(mine.routeId),
                    "坑道で腕を磨きましょう",
                    $"通常戦は1勝で{mine.jobPoints}ジョブPT。{progress}",
                    atTop: true
                );
            }
            else if (bag.Needs(RecruitLesson.Field))
                Tip(
                    RecruitLesson.Field,
                    panel.Q("grassland"),
                    "草原の出会い",
                    "草原で出会える珍しい魔物です。",
                    encounters: true,
                    mood: Mood.Welcome
                );
            else if (Practicing)
                Tip(
                    RecruitLesson.Practice,
                    panel.Q("grassland"),
                    $"草原で「{Skill}」を試しましょう",
                    "練習には体力のある魔物がぴったり。先に倒しても、次の相手で試せますからね。"
                );
        }

        public void Status(VisualElement panel)
        {
            if (Eligible && bag.Needs(RecruitLesson.JobChange))
            {
                bag.Complete(RecruitLesson.LevelFifty);
                Tip(
                    RecruitLesson.JobChange,
                    panel.Q("changeJob"),
                    "新たな道を選ぶ",
                    "「転職」から4つの職と能力の引き継ぎを確認できますよ。決める前に、ゆっくり見比べてくださいね。"
                );
            }
            else if (CanLearn)
                Tip(
                    RecruitLesson.Learn,
                    panel.Q("abilities"),
                    "アビリティの習得",
                    $"ジョブPTがたまりましたね。「アビリティ」で{Technique.Cost} PTを使って「{Skill}」を覚えましょう。"
                );
            else if (Practicing)
                Tip(
                    RecruitLesson.Practice,
                    panel.Q("back"),
                    "実戦に向けて",
                    $"広場に戻って出撃しましょう。「{Skill}」にはMPが{bag.Stats.StrongBlowCost}必要ですよ。"
                );
        }

        public void Abilities(VisualElement panel, JobAbility selected)
        {
            Hide();
            if (CanLearn)
            {
                if (selected == Technique)
                    Tip(
                        RecruitLesson.Learn,
                        panel.Q("learn"),
                        $"「{Skill}」を覚えましょう",
                        $"「{Technique.Cost} PTで習得」を押してみて。累計PTとジョブLvは下がりませんよ。",
                        atTop: true
                    );
                else
                    Tip(
                        RecruitLesson.Learn,
                        panel.Q("ability" + Technique.Id),
                        "最初の戦技",
                        $"まずは一覧から「{Skill}」を選んでくださいね。"
                    );
            }
            else if (Practicing && selected == Technique)
                Tip(
                    RecruitLesson.Practice,
                    panel.Q("back"),
                    $"「{Skill}」を習得！",
                    "覚えましたね！　ステータスから広場へ戻って、草原でさっそく試してみましょう。",
                    atTop: true,
                    mood: Mood.Celebration
                );
        }

        // A purchase and equipping it are separate saves. Recompute the next step
        // from the actual slots and receipts, including a purchase in the other order.
        public TownLayout.Offer? StarterOffer(
            TownLayout town,
            TownLayout.Facility shop = null,
            EquipmentSlot? only = null
        )
        {
            if (!bag.Needs(RecruitLesson.StarterKit))
                return null;
            shop ??= System.Array.Find(
                town.facilities,
                f => f.service == TownLayout.Service.Equipment
            );
            var offers = MarketCatalog.Shared.Stock(town, shop);
            TownLayout.Offer? choice = null;
            foreach (var item in offers)
            {
                var slot = Gear.Find(item.item).Slot;
                if (
                    (only.HasValue && slot != only)
                    || slot == EquipmentSlot.Weapon
                    || bag.Equipment.Get(slot) != ItemId.None
                )
                    continue;
                if (bag.Owns(item.item))
                    return item;
                if (item.price > bag.Gold)
                    continue;
                if (choice is { } prev)
                {
                    var previousSlot = Gear.Find(prev.item).Slot;
                    if (
                        slot == previousSlot
                            ? item.price >= prev.price
                            : previousSlot == EquipmentSlot.Armor
                    )
                        continue;
                }
                choice = item;
            }
            return choice;
        }

        public void NextStarter(VisualElement actions, TownLayout.Offer? next)
        {
            Tip(
                RecruitLesson.StarterKit,
                actions.Q("back"),
                "防具とアクセサリをそろえましょう",
                next is { } offer
                    ? $"装備できましたね。お店に戻って「{Gear.Find(offer.item).Name}」（{offer.price} G）も買いましょう。"
                    : "広場に戻って出撃しましょう。",
                atTop: true
            );
        }

        public void NextHuntItem(VisualElement actions, Gear next)
        {
            Tip(
                RecruitLesson.Outfit,
                actions.Q("back"),
                $"次は{next.Slot.Name()}を新調",
                $"お店に戻って「{next.Name}」もそろえましょう。購入したら持ち物で装備してくださいね。",
                atTop: true
            );
        }

        public Gear HuntUpgrade(TownLayout town) =>
            bag.GuidingHunt
            && bag.Needs(RecruitLesson.Outfit)
            && town.HuntField
            && !bag.Unlocked(town.HuntField)
                ? bag.PrepareHunt(town).Gear
                : null;

        // Only recommend an affordable item from this shop, and let the player decide.
        public ItemId Suggestion(TownLayout town, TownLayout.Facility shop)
        {
            if (StarterOffer(town, shop) is { } starter && (shop != null || bag.Owns(starter.item)))
                return starter.item;
            if (shop == null && bag.NewEquipment != ItemId.None)
                return bag.NewEquipment;
            if (HuntUpgrade(town) is { } item)
            {
                if (
                    (shop == null) == bag.Owns(item.Id)
                    && (
                        shop == null
                        || MarketCatalog.Shared.Stock(town, shop).Exists(o => o.item == item.Id)
                    )
                )
                    return item.Id;
                return ItemId.None;
            }
            if (shop == null)
                return ItemId.None;
            if (!bag.ReadyToShop)
                return ItemId.None;
            var offers = MarketCatalog.Shared.Stock(town, shop);
            foreach (var id in new[] { ItemId.PetalSword, ItemId.ScaleVest, ItemId.WoodRing })
            {
                if (bag.Owns(id) || !offers.Exists(o => o.item == id && o.price <= bag.Gold))
                    continue;
                var candidate = Gear.Find(id);
                var current = bag.Equipment.At(candidate.Slot);
                if (
                    current == null
                    || (
                        candidate.Bonus == current.Bonus
                        && candidate.PowerFor(bag.PersonalElement)
                            > current.PowerFor(bag.PersonalElement)
                    )
                )
                    return id;
            }
            return ItemId.None;
        }

        public void GearSelection(
            VisualElement actions,
            TownLayout.Offer offer,
            bool buying,
            TownLayout town
        )
        {
            Hide();
            var gear = Gear.Find(offer.item);
            if (StarterOffer(town, only: gear.Slot) is { } starter && starter.item == gear.Id)
            {
                bool owned = bag.Owns(gear.Id);
                if (!owned && buying && offer.price <= bag.Gold)
                    Tip(
                        RecruitLesson.StarterKit,
                        actions.Q("buy"),
                        $"{gear.Name}　{offer.price} G",
                        $"一番安い{gear.Slot.Name()}です。装備すると{gear.Effect(bag.PersonalElement)}。まずは「購入する」を押しましょう。",
                        atTop: true
                    );
                else if (owned)
                    Tip(
                        RecruitLesson.StarterKit,
                        actions.Q(buying ? "toInventory" : "equip"),
                        buying ? "持ち物に追加しました" : gear.Name + "を身につけて",
                        buying
                            ? $"「持ち物で見る」を押して、買った{gear.Name}を装備しましょう。"
                            : "「装備する」を押すと、次の戦闘から効果が出ますよ。",
                        atTop: true
                    );
            }
            else if (bag.NewEquipment == gear.Id)
            {
                if (buying)
                    Tip(
                        RecruitLesson.Equip,
                        actions.Q("toInventory"),
                        "持ち物に追加しました",
                        "装備の切り替えも忘れずに。「持ち物で見る」を押してくださいね。",
                        atTop: true
                    );
                else
                    Tip(
                        RecruitLesson.Equip,
                        actions.Q("equip"),
                        "装備を切り替えましょう",
                        $"「装備する」を押せば、次の戦闘から{gear.Name}を使えますよ。",
                        atTop: true
                    );
            }
            else if (
                HuntUpgrade(town)?.Id == gear.Id
                && (buying ? !bag.Owns(gear.Id) && offer.price <= bag.Gold : bag.Owns(gear.Id))
            )
                Tip(
                    RecruitLesson.Outfit,
                    actions.Q(buying ? "buy" : "equip"),
                    buying ? $"{gear.Name}　{offer.price:N0} G" : $"{gear.Slot.Name()}の切り替え",
                    buying
                        ? gear.Slot == EquipmentSlot.Weapon
                            ? "黒角獣に備えて武器を新調しましょう。購入後に「持ち物で見る」から装備してくださいね。"
                            : "強敵に備えて防具を新調しましょう。購入してから、持ち物で装備してくださいね。"
                        : $"「装備する」で{gear.Name}に替えましょう。装備したら、次の準備を確認しましょうね。",
                    atTop: true
                );
            else if (buying && bag.ReadyToShop && !bag.Owns(gear.Id) && offer.price <= bag.Gold)
                Tip(
                    RecruitLesson.Shop,
                    actions.Q("buy"),
                    $"{gear.Name}　{offer.price:N0} G",
                    $"今は{bag.Gold:N0} Gありますね。性能と重さを見比べて、気に入ったら「購入する」をどうぞ。",
                    atTop: true
                );
        }

        bool ExplainLevel(VisualElement aim, System.Action next)
        {
            if (!bag.Needs(RecruitLesson.Level) || bag.Stats.Level <= 1)
                return false;
            Tip(
                RecruitLesson.Level,
                aim,
                $"レベルアップ　Lv. {bag.Stats.Level}",
                $"おめでとうございます！　{PlayerStats.ExpPerLevel} EXPごとに能力が上がります。増えたHPとMPは宿屋で満たせますよ。",
                next,
                mood: Mood.Celebration
            );
            return true;
        }

        // Called after a real command was accepted, including when the animation is skipped.
        public void Played(Move move)
        {
            retryRetreat = topic == RecruitLesson.Retreat && move == Move.Flee;
            if (
                topic is RecruitLesson.Mimic or RecruitLesson.StarStag
                || (topic == RecruitLesson.Retreat && !retryRetreat)
            )
                bag.Complete(topic);
            if (move == Move.Slash)
                bag.Complete(RecruitLesson.Attack);
            usedSkill = move == Move.StrongBlow && bag.Needs(RecruitLesson.Practice);
            if (usedSkill)
                bag.Complete(RecruitLesson.Practice);
            Hide();
        }

        public void LeaveResult()
        {
            if (
                topic
                is RecruitLesson.Level
                    or RecruitLesson.Training
                    or RecruitLesson.LevelFifty
                    or RecruitLesson.JobUnlocked
            )
                bag.Complete(topic);
            usedSkill = false;
            Hide();
        }

        // Estimate a new encounter from the current loadout and remaining HP/MP.
        // Independent seeds let the advice reflect strength without looking ahead at
        // the actual encounter or advancing either of the game's random streams.
        static bool Outmatched(Duel battle)
        {
            const int trials = 40,
                safeWins = 16;
            int wins = 0;
            for (int i = 1; i <= trials; i++)
            {
                var trial = new Duel(
                    battle.Player,
                    battle.Combat.Equipment,
                    battle.Foe,
                    1 + i * 104729,
                    battle.Hero,
                    battle.Mana,
                    battle.Combat.Terrain
                );
                while (!trial.Finished && trial.Turn <= 30)
                    trial.Resolve(trial.CanStrongBlow ? Move.StrongBlow : Move.Slash);
                if (trial.Rival == 0 && ++wins >= safeWins)
                    return false;
                if (wins + trials - i < safeWins)
                    return true;
            }
            return wins < safeWins;
        }

        public bool ExplainDoubleBlow(VisualElement hud, Duel battle, System.Action resume)
        {
            if (!bag.Needs(RecruitLesson.DoubleBlow))
                return false;
            // If this was also the first use, cover the recharge here instead of
            // showing a second card announcing the basic skill.
            string recharge = usedSkill ? $"再使用は{Duel.StrongBlowCharges}ターン後です。" : "";
            usedSkill = false;
            Tip(
                RecruitLesson.DoubleBlow,
                hud.Q(battle.Finished ? "next" : "slash"),
                $"「{JobSkill.DoubleBlowName}」に派生！",
                $"「{Skill}」が命中すると{JobSkill.DoubleBlowRate}%の確率で派生し、追加のMPなしで同じダメージをもう一度与えますよ。{recharge}",
                resume,
                mood: Mood.Celebration
            );
            // Non-modal tips may also be closed by immediately taking the next action.
            if (ShowingTip)
                bag.Complete(RecruitLesson.DoubleBlow);
            return ShowingTip;
        }

        public void Battle(VisualElement hud, Duel battle, bool inField)
        {
            Hide();
            if (retryRetreat && battle.Finished)
            {
                bag.Complete(RecruitLesson.Retreat);
                retryRetreat = false;
            }
            if (!bag.HasTutorial && !usedSkill)
                return;
            void Resume() => Battle(hud, battle, inField);
            var slash = hud.Q("slash");
            var back = hud.Q("next");
            bool victory = battle.Rival == 0;
            if (battle.Finished && victory && ExplainFifty(back, Resume))
                return;
            if (
                battle.Finished
                && victory
                && bag.JobsUnlocked
                && bag.Needs(RecruitLesson.JobUnlocked)
                && battle.Player.Profession == Job.Apprentice
                && !JobChange.Unlocked(battle.Player.Training)
            )
            {
                bool more = inField && !AtCareerLevel;
                Tip(
                    RecruitLesson.JobUnlocked,
                    more ? hud.Q("continue") : back,
                    "4つの職業を解放！",
                    AtCareerLevel
                        ? "転職できますよ！　街に戻って、ステータスの「転職」から新しい職を選びましょう。"
                        : "剣士・シーフ・僧侶・魔術師が解放されましたよ。転職できるキャラLv.50まで、もうひと頑張りしましょう。",
                    Resume,
                    mood: Mood.Celebration
                );
                return;
            }
            if (battle.Finished && ExplainLevel(back, Resume))
                return;
            if (usedSkill)
            {
                usedSkill = false;
                Tip(
                    RecruitLesson.None,
                    battle.Finished ? back : slash,
                    $"「{Skill}」を発動！",
                    $"初めてなのに、お見事です！　{Duel.StrongBlowCharges}ターンたてば、もう一度使えますよ。",
                    Resume,
                    mood: Mood.Celebration
                );
                return;
            }
            if (battle.Finished)
            {
                if (bag.Needs(RecruitLesson.Rest) && battle.Hero == 0)
                    Tip(
                        RecruitLesson.Rest,
                        back,
                        "倒れてもやり直せます",
                        "大丈夫ですか？　これまでの報酬や経験値は残っています。街でゆっくり休みましょうね。",
                        mood: Mood.Concern
                    );
                else if (
                    victory
                    && bag.GuidingHunt
                    && bag.Needs(RecruitLesson.Outfit)
                    && bag.Gold >= TownInventory.HuntBudget
                    && bag.Gold - battle.Foe.Gold < TownInventory.HuntBudget
                )
                    Tip(
                        RecruitLesson.Outfit,
                        back,
                        $"討伐の準備　{bag.Gold:N0} G",
                        "これなら武器も防具も新調できますね。街に戻って、強敵との戦いに備えましょう。",
                        mood: Mood.Celebration
                    );
                else if (CanLearn)
                    Tip(
                        RecruitLesson.Learn,
                        back,
                        $"「{Skill}」を習得できます",
                        $"ジョブPTが{bag.Stats.Training.Available} PTたまりましたね。「街に戻る」を押して、戦技を覚えましょう。"
                    );
                else if (bag.ReadyToShop)
                    Tip(
                        RecruitLesson.Shop,
                        back,
                        $"所持金　{bag.Gold:N0} G",
                        "そろそろ装備を新調できそうですね。街に戻って、武具店をのぞいてみませんか？"
                    );
                else if (RestNeeded)
                    Tip(
                        RecruitLesson.Rest,
                        back,
                        "そろそろ休憩しませんか？",
                        "無理はしないでくださいね。街の宿屋でHPとMPを回復してから、また挑みましょう。"
                    );
                else if (victory && inField && bag.Needs(RecruitLesson.Training))
                    Tip(
                        RecruitLesson.Training,
                        hud.Q("continue"),
                        $"「{Skill}」まであと{JobProgress.WinsFor(Technique.Cost - bag.Stats.Training.Available, battle.Foe.JobPoints)}勝",
                        $"1勝でジョブPT＋{battle.Foe.JobPoints}。{Technique.Cost} PTで「{Skill}」を習得できます。「オート」なら通常戦は勝利の{BattleScreen.AutoContinueDelay}秒後に次の戦いへ。特殊戦の後や案内が出た時はオートが止まり、ゴングが鳴ります。",
                        Resume
                    );
                else if (Practicing && victory && inField)
                    Tip(
                        RecruitLesson.Practice,
                        hud.Q("continue"),
                        "次の相手で試しましょう",
                        $"チャージは戦闘ごとに満タンに戻ります。次の相手でも、最初から「{Skill}」を使えますよ。"
                    );
                if (topic != RecruitLesson.None)
                    afterClose ??= Resume;
                return;
            }
            if (
                inField
                && battle.Foe.Kind == Species.Drake
                && bag.Needs(RecruitLesson.Retreat)
                && (retryRetreat || (battle.Turn == 1 && Outmatched(battle)))
            )
            {
                Tip(
                    RecruitLesson.Retreat,
                    hud.Q("flee"),
                    retryRetreat ? "もう一度逃げましょう" : "若葉竜は強敵です！",
                    retryRetreat
                        ? "落ち着いて、もう一度「逃げる」を選んでみて。成功率は毎回50%ですよ。"
                        : "今は「逃げる」のがおすすめです。\n成功率は50%。失敗すると反撃されるので気をつけてね。",
                    mood: Mood.Concern
                );
                return;
            }
            if (inField && battle.Foe.Kind == Species.StarStag && bag.Needs(RecruitLesson.StarStag))
            {
                Tip(
                    RecruitLesson.StarStag,
                    slash,
                    "星冠の霊鹿を発見！",
                    $"まあ、出現率2%のレアモンスターです！\n倒せば一気に{battle.Foe.Experience:N0} EXPと{battle.Foe.Gold:N0} Gですよ。",
                    Resume,
                    mood: Mood.Welcome
                );
                return;
            }
            if (battle.Foe.Kind == Species.Mimic && bag.Needs(RecruitLesson.Mimic))
            {
                Tip(
                    RecruitLesson.Mimic,
                    slash,
                    "宝箱の正体はミミック！",
                    $"遭遇率は4%。倒すと{MimicPrize}ですよ。残りHPにも気をつけてね。",
                    Resume
                );
                return;
            }
            if (Practicing)
            {
                if (battle.CanStrongBlow)
                    Tip(
                        RecruitLesson.Practice,
                        hud.Q("strongBlow"),
                        battle.Turn == 1 ? $"「{Skill}」を使えます！" : "チャージ完了！",
                        battle.Danger
                            ? $"「{battle.Foe.Skill}」が来ます！　光る「{Skill}」で先に攻めましょう。消費MPは{bag.Stats.StrongBlowCost}です。"
                        : battle.Turn == 1
                            ? $"戦闘開始時はチャージが満タン。光る「{Skill}」を押してみて。MPを{bag.Stats.StrongBlowCost}使って、強力な一撃を放ちますよ。"
                        : $"さあ、光る「{Skill}」を押してみて。MPを{bag.Stats.StrongBlowCost}使って、強力な一撃を放ちますよ。"
                    );
                else if (battle.Mana < bag.Stats.StrongBlowCost)
                    Tip(
                        RecruitLesson.Practice,
                        slash,
                        "MPが足りません",
                        $"「{Skill}」には{bag.Stats.StrongBlowCost} MPが必要です。戦いが終わったら、街で休みましょうね。"
                    );
                else
                    Tip(
                        RecruitLesson.Practice,
                        slash,
                        $"ターンでチャージ　{battle.Charge} / {Duel.StrongBlowCharges}",
                        $"あと{Duel.StrongBlowCharges - battle.Charge}ターンで「{Skill}」が光って使えます。それまでは「攻撃」で戦いましょう。"
                    );
                return;
            }
            if (inField && bag.Needs(RecruitLesson.Attack))
                Tip(
                    RecruitLesson.Attack,
                    slash,
                    "最初の一太刀",
                    "まずは「攻撃」で敵のHPを減らしましょう。勝てば経験値とGold、ジョブPTが手に入りますよ。"
                );
        }
    }
}
