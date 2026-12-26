using System;
using System.Collections.Generic;
using System.Linq;
using Farland.Core;
using UnityEngine;

namespace Farland.Presentation
{
    // The device's view of the player. It is built from public.load() and updated
    // optimistically, while each action is sent to the server as a command (see
    // TownCloud.cs). The server's state replaces it whenever the two disagree.
    // Nothing here is written to the device (CLAUDE.md).
    [Serializable]
    public sealed partial class TownInventory
    {
        // Prototype saves from before the cloud. They are deleted, never read or uploaded.
        static readonly string[] RetiredSaveKeys =
        {
            "Farland.Inventory.v3",
            "Farland.Inventory.v2",
            "Farland.Inventory.v1",
            "Farland.Haarlen.v1",
        };

        public static void DeleteRetiredSaves()
        {
            foreach (string key in RetiredSaveKeys)
                PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }

        [SerializeField]
        long gold = Countries.StartingGold;

        [SerializeField]
        List<TownLayout.Offer> holdings = new();

        [SerializeField]
        ItemId weapon = ItemId.ShortSword,
            armor = ItemId.None,
            accessory = ItemId.None;

        [SerializeField]
        Job profession;

        [SerializeField]
        int experience;

        [Serializable]
        sealed class JobRecord
        {
            public Job job;
            public int earned,
                learned,
                drilled;

            // Earlier records have no price information. Freeze their learned bits once
            // so that buying the other ability later always uses the current price.
            public bool recordedCosts;
            public int legacyPurchases;
            public JobProgress Progress =>
                new(job, earned, learned, recordedCosts ? legacyPurchases : learned, drilled);

            public void Store(JobProgress progress)
            {
                earned = progress.Earned;
                learned = progress.Learned;
                drilled = progress.Drilled;
                legacyPurchases = progress.LegacyPurchases;
                recordedCosts = true;
            }
        }

        [SerializeField]
        List<JobRecord> training = new();

        // Old saves have no deficits and start at full health and mana.
        [SerializeField]
        int missingHp,
            missingMp;

        [SerializeField]
        string currentTown;

        [SerializeField]
        string playerName;

        [SerializeField]
        Country allegiance;

        [SerializeField]
        Element personalElement;

        [SerializeField]
        int iconId;

        // Profiles predating the guide can receive the two new encounter tips only.
        // An explicit zero on a save means finished or skipped and stays zero.
        [SerializeField]
        RecruitLesson pendingLessons = RecruitLesson.EncounterTips;

        [SerializeField]
        int guideVersion;
        const int GuideVersion = 6;

        void UpgradeSkillGuide()
        {
            // Keep finished and explicitly skipped guides closed.
            if (guideVersion < 6 && HasTutorial)
                pendingLessons |= RecruitLesson.DoubleBlow;
            guideVersion = Math.Max(guideVersion, GuideVersion);
        }

        [SerializeField]
        string marketOrigin;
        internal string MarketOrigin =>
            Needs(RecruitLesson.MarketTour) && !Needs(RecruitLesson.Shop | RecruitLesson.Equip)
                ? marketOrigin
                : null;

        [SerializeField]
        ItemId newEquipment = ItemId.None;

        internal bool ReadyToShop =>
            Needs(RecruitLesson.Shop)
            && gold >= MarketCatalog.Shared.StandardPrice(ItemId.PetalSword);
        internal ItemId NewEquipment => Needs(RecruitLesson.Equip) ? newEquipment : ItemId.None;
        public bool HasTutorial => pendingLessons != RecruitLesson.None;

        internal bool Needs(RecruitLesson lesson) => (pendingLessons & lesson) != 0;

        internal void Complete(RecruitLesson lesson)
        {
            if (!Needs(lesson))
                return;
            if (lesson == RecruitLesson.Shop && Needs(RecruitLesson.MarketTour))
                marketOrigin ??= currentTown ?? TownLayout.Start;
            if ((lesson & RecruitLesson.LevelFifty) != 0 && JobsUnlocked)
                lesson |= RecruitLesson.JobUnlocked | RecruitLesson.CareerGoal;
            pendingLessons &= ~lesson;
            Save();
        }

        // The local prototype keeps world balances in the same atomic snapshot as the payment.
        // They survive starting a new character. The server model owns one row per country.
        [SerializeField]
        long[] treasuries = new long[3];

        public string CurrentTown => currentTown;
        public string PlayerName => Countries.ValidName(playerName) ? playerName : "蒼の剣士";
        public Country Allegiance => allegiance;
        public Element PersonalElement => personalElement;
        public int IconId => iconId;
        public bool Registered =>
            allegiance.IsNation()
            && personalElement is >= Element.Fire and <= Element.Dark
            && Countries.ValidName(playerName);

        public long Treasury(Country country) =>
            country.IsNation() ? treasuries[(int)country - 1] : 0;

        internal bool Register(string name, Country country, Element element, int icon)
        {
            name = name?.Trim();
            if (
                Registered
                || !country.IsNation()
                || !Countries.ValidName(name)
                || element is < Element.Fire or > Element.Dark
                || !PlayerPortrait.Exists(icon)
            )
                return false;
            playerName = name;
            allegiance = country;
            personalElement = element;
            iconId = icon;
            return true;
        }

        internal void ChangeIcon(int icon)
        {
            if (iconId == icon || !PlayerPortrait.Exists(icon))
                return;
            iconId = icon;
            Cloud?.Send("change_icon", $"\"portrait_id\":{icon}");
            Save();
        }

        bool PayTown(int price)
        {
            var owner =
                MarketCatalog.Shared.Find(currentTown ?? TownLayout.Start)?.owner ?? Country.None;
            if (
                !owner.IsNation()
                || price < 0
                || price > gold
                || Treasury(owner) > long.MaxValue - price
            )
                return false;
            gold -= price;
            treasuries[(int)owner - 1] += price;
            return true;
        }

        internal void Arrive(string town, bool save)
        {
            bool moved = currentTown != town;
            currentTown = town;
            if (save && moved)
                Cloud?.Send("travel", $"\"destination\":{CloudSession.Quote(town)}");
            if (save)
                Save();
        }

        public int CurrentHp => Stats.MaxHp - missingHp;
        public int CurrentMp => Stats.MaxMp - missingMp;

        public int InnCost(int development) => Inn.Cost(missingHp, missingMp, development);

        public long Gold => gold;

        [SerializeField]
        int subAbilityId;
        public JobAbility EquippedSub
        {
            get
            {
                var ability = JobAbility.Find(subAbilityId);
                return CanEquipSub(ability) ? ability : null;
            }
        }

        bool CanEquipSub(JobAbility ability) =>
            ability is { Technique: false }
            && ability.Root != JobAbility.MainOf(profession)
            && Training(ability.Profession).Has(ability);

        public bool TryEquipSub(int id)
        {
            if (Deployed || id == subAbilityId || (id != 0 && !CanEquipSub(JobAbility.Find(id))))
                return false;
            subAbilityId = id;
            Cloud?.Send("equip_sub", $"\"ability_id\":{id}");
            Save();
            return true;
        }

        public PlayerStats Stats =>
            new(
                profession,
                experience,
                Training(profession),
                personalElement,
                careerStart.Get(profession),
                Training(Job.Apprentice),
                Caps,
                EquippedSub
            );

        public JobProgress Training(Job job)
        {
            foreach (var record in training)
                if (record.job == job)
                    return record.Progress;
            return new JobProgress(job, 0, 0);
        }

        void SetTraining(JobProgress progress)
        {
            var record = training.Find(r => r.job == progress.Profession);
            if (record == null)
            {
                record = new JobRecord { job = progress.Profession };
                training.Add(record);
            }
            record.Store(progress);
        }

        public bool TryLearn(int abilityId)
        {
            var stats = Stats;
            var ability = JobAbility.Find(abilityId);
            // The job below's skill gates every other purchase of an advanced job.
            if (
                Deployed
                || !stats.CanLearn(ability)
                || !stats.PurchaseRecord(ability).TryLearn(abilityId, out var next)
            )
                return false;
            SetTraining(next);
            // Fill a vacant slot with a new secondary passive. Keep the player's
            // choice when learning another line, and upgrade a worn line in place.
            if (
                !ability.Technique
                && ((!ability.IsMain && subAbilityId == 0) || ability.Previous?.Id == subAbilityId)
            )
                subAbilityId = ability.Id;
            Cloud?.Send("learn", $"\"ability_id\":{abilityId}");
            if (next.Profession == profession && next.KnowsStrongBlow)
                pendingLessons &= ~(RecruitLesson.Learn | RecruitLesson.Training);
            Save();
            return true;
        }

        public Loadout Equipment
        {
            get
            {
                var current = new Loadout(weapon, armor, accessory);
                foreach (var relic in Relics)
                    if (relic.worn)
                        current = current.With(relic.Gear);
                return current;
            }
        }

        [Serializable]
        sealed class Legacy
        {
            public List<ItemId> items;
            public int owned = 1;
            public WeaponKind equipped = WeaponKind.Sword;
        }

#if UNITY_EDITOR
        // Only enabled by the isolated resume checks. Never read or write the editor's prefs.
        public static string TestSnapshot { get; set; }
#endif

        // Batch checks play offline against an in-memory snapshot. The game itself
        // reads the player only from the server (CloudSession.Load).
        public static TownInventory LoadTestSnapshot()
        {
#if UNITY_EDITOR
            if (Application.isBatchMode && !string.IsNullOrEmpty(TestSnapshot))
                return Restore(TestSnapshot);
#endif
            return null;
        }

        internal static TownInventory Create(
            WeaponKind initial,
            Job startingJob,
            TownInventory previous,
            Country sponsor
        )
        {
            if (!sponsor.IsNation())
                throw new ArgumentOutOfRangeException(nameof(sponsor));
            var bag = new TownInventory
            {
                profession = startingJob,
                gold = Countries.StartingGold,
                guideVersion = GuideVersion,
                pendingLessons =
                    startingJob == Job.Apprentice
                        ? RecruitLesson.All & ~RecruitLesson.Equip
                        : RecruitLesson.All
                            & ~(
                                RecruitLesson.Learn
                                | RecruitLesson.Training
                                | RecruitLesson.Practice
                                | RecruitLesson.Career
                                | RecruitLesson.Equip
                            ),
            };
            if (previous != null)
                bag.treasuries = (long[])previous.treasuries.Clone();
            bag.AddAtStandardPrice(ItemId.ShortSword);
            if (Enum.IsDefined(typeof(WeaponKind), initial) && initial != WeaponKind.Sword)
            {
                bag.weapon = Gear.Starter(initial);
                bag.AddAtStandardPrice(bag.weapon);
            }
            return bag;
        }

        // V2 only stored item IDs. Freeze that catalog so a price increase cannot
        // turn a cheap old purchase into a windfall on the next visit to town.
        // csharpier-ignore
        static readonly int[] V2Prices =
        {
            50, 80, 180, 140, 160, 30, 250, 120, 100, 90, // 0–9
            80, 20, 200, 240, 200, 300, 260, 280, 540, 480, // 10–19
            640, 580, 600, 1200, 1120, 1380, 1240, 1320, 220, 380, // 20–29
            280, 720, 260, 860, 245, 1100, 230, 930, 220, 760, // 30–39
            190, 820, 240, 900, 260, 920, 195, 960, 280, 330, // 40–49
            185, 740, 220, 520, 170, 630, 250, 440, 175, 560, // 50–59
            235, 475, 210, 590, 290, 510, // 60–65
        };

        public static TownInventory Restore(string json, bool legacy = false)
        {
            var bag = new TownInventory();
            JsonUtility.FromJsonOverwrite(json, bag);
            bag.pendingLessons &= RecruitLesson.All;
            if (!bag.Registered)
                bag.pendingLessons = RecruitLesson.None;
            else if (bag.HasTutorial)
            {
                if (bag.guideVersion < 1)
                    bag.pendingLessons |= RecruitLesson.EncounterTips;
                if (bag.guideVersion < 2)
                    bag.pendingLessons |= RecruitLesson.HuntTips;
                if (bag.guideVersion is >= 1 and < 4 && bag.profession == Job.Apprentice)
                    bag.pendingLessons |= RecruitLesson.Career;
                // Legacy profiles without onboarding flags keep their encounter tips.
                // Do not infer an earlier purchase from a missing Shop bit.
                if (bag.guideVersion is >= 1 and < 3)
                {
                    bag.pendingLessons |= RecruitLesson.MarketTour | RecruitLesson.WeaponStyles;
                    if (!bag.Needs(RecruitLesson.Shop))
                        bag.marketOrigin = bag.currentTown ?? TownLayout.Start;
                }
            }
            bag.RestoreHunts();
            // Earlier versions ended preparation at acceptance. Recover the
            // next useful hint for unfinished guides only, never after Skip All.
            if (
                bag.HasTutorial
                && bag.guideVersion < 5
                && (bag.Needs(RecruitLesson.Tavern) || bag.acceptedHunts.Count > 0)
            )
            {
                var map = TownLayout.Load(bag.CurrentTown ?? TownLayout.Start);
                if (
                    map
                    && map.HuntField
                    && !bag.Unlocked(map.HuntField)
                    && (
                        bag.Needs(RecruitLesson.Tavern)
                        || bag.HuntStatus(map.HuntField.requiredQuest) == HuntState.Accepted
                    )
                )
                    bag.pendingLessons |= RecruitLesson.HuntTips;
            }
            bag.UpgradeSkillGuide();
            if (bag.treasuries == null || bag.treasuries.Length != 3)
                Array.Resize(ref bag.treasuries, 3);
            for (int i = 0; i < bag.treasuries.Length; i++)
                bag.treasuries[i] = Math.Max(0, bag.treasuries[i]);
            if (!bag.allegiance.IsNation())
                bag.allegiance = Country.None;
            if (!PlayerPortrait.Exists(bag.iconId))
                bag.iconId = 0;
            if (bag.personalElement is < Element.Fire or > Element.Dark)
                bag.personalElement = Element.Neutral;
            bag.holdings ??= new();
            if (legacy || bag.holdings.Count == 0)
            {
                var old = new Legacy();
                JsonUtility.FromJsonOverwrite(json, old);
                bag.holdings.Clear();
                bag.AddAtStandardPrice(ItemId.ShortSword);
                if (legacy)
                {
                    foreach (WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))
                        if (kind != WeaponKind.Sword && (old.owned & (1 << (int)kind)) != 0)
                            bag.AddAtStandardPrice(Gear.Starter(kind));
                    bag.weapon = Enum.IsDefined(typeof(WeaponKind), old.equipped)
                        ? Gear.Starter(old.equipped)
                        : ItemId.ShortSword;
                    bag.armor = bag.accessory = ItemId.None;
                }
                else if (old.items != null)
                    foreach (var id in old.items)
                        if ((uint)id < V2Prices.Length && Gear.Find(id) != null && !bag.Owns(id))
                            bag.holdings.Add(
                                new TownLayout.Offer { item = id, price = V2Prices[(int)id] }
                            );
            }
            if (string.IsNullOrWhiteSpace(bag.currentTown))
                bag.currentTown = null;
            var unique = new HashSet<ItemId>();
            bag.holdings.RemoveAll(o =>
                Gear.Find(o.item) == null || o.price < 0 || !unique.Add(o.item)
            );
            if (!bag.Owns(bag.newEquipment) || Gear.Find(bag.newEquipment) == null)
                bag.pendingLessons &= ~RecruitLesson.Equip;
            if (!bag.CanEquip(EquipmentSlot.Weapon, bag.weapon))
            {
                bag.weapon = bag.SpareWeapon(ItemId.None);
                if (bag.weapon == ItemId.None)
                {
                    bag.weapon = ItemId.ShortSword;
                    bag.AddAtStandardPrice(bag.weapon);
                }
            }
            if (!bag.CanEquip(EquipmentSlot.Armor, bag.armor))
                bag.armor = ItemId.None;
            if (!bag.CanEquip(EquipmentSlot.Accessory, bag.accessory))
                bag.accessory = ItemId.None;
            bag.gold = Math.Max(0, bag.gold);
            var jobs = new HashSet<Job>();
            bag.training ??= new List<JobRecord>();
            bag.training.RemoveAll(r =>
                r == null || !Enum.IsDefined(typeof(Job), r.job) || !jobs.Add(r.job)
            );
            foreach (var record in bag.training)
                record.Store(record.Progress);
            bag.profession = bag.Stats.Profession;
            bag.experience = bag.Stats.Experience;
            bag.missingHp = Math.Clamp(bag.missingHp, 0, bag.Stats.MaxHp - 1);
            bag.missingMp = Math.Clamp(bag.missingMp, 0, bag.Stats.MaxMp);
            return bag;
        }

        void AddAtStandardPrice(ItemId id) =>
            holdings.Add(
                new TownLayout.Offer { item = id, price = MarketCatalog.Shared.StandardPrice(id) }
            );

        public bool Owns(ItemId id) => holdings.Exists(o => o.item == id);

        // Keep one usable weapon. Prefer the short sword, then the lowest remaining ID.
        ItemId SpareWeapon(ItemId skip)
        {
            ItemId choice = ItemId.None;
            foreach (var offer in holdings)
                if (
                    offer.item != skip
                    && Gear.Find(offer.item).Slot == EquipmentSlot.Weapon
                    && (choice == ItemId.None || (int)offer.item < (int)choice)
                )
                    choice = offer.item;
            return choice;
        }

        public bool Wears(ItemId id) =>
            id != ItemId.None && (weapon == id || armor == id || accessory == id);

        // Equipped items cannot be sold. Take them off, or change weapons, first.
        public int? SellPrice(ItemId id)
        {
            int index = holdings.FindIndex(o => o.item == id);
            if (index < 0 || Wears(id))
                return null;
            return holdings[index].price / 2;
        }

        public bool TrySell(ItemId id)
        {
            int? proceeds = SellPrice(id);
            if (!proceeds.HasValue || gold > long.MaxValue - proceeds.Value)
                return false;
            if (NewEquipment == id)
                pendingLessons &= ~RecruitLesson.Equip;
            Cloud?.Send("sell", $"\"item_id\":{Key(id)}");
            holdings.RemoveAll(o => o.item == id);
            gold += proceeds.Value;
            CheckHuntBudget();
            Save();
            return true;
        }

        bool CanEquip(EquipmentSlot slot, ItemId id) =>
            id == ItemId.None
                ? slot is EquipmentSlot.Armor or EquipmentSlot.Accessory
                : Owns(id) && Gear.Find(id)?.Slot == slot;

        public bool TryBuy(TownLayout town, string shopId, ItemId id)
        {
            if (
                !town
                || town.name != (CurrentTown ?? TownLayout.Start)
                || Owns(id)
                || Gear.Find(id) == null
            )
                return false;
            var shop = Array.Find(town.facilities, f => f.id == shopId);
            var offers = MarketCatalog.Shared.Stock(town, shop);
            int index = offers.FindIndex(offer => offer.item == id);
            bool upgrading =
                GuidingHunt
                && Needs(RecruitLesson.Outfit)
                && Gear.Find(id).Slot is EquipmentSlot.Weapon or EquipmentSlot.Armor;
            bool guidePurchase = ReadyToShop || upgrading;
            if (index < 0 || !PayTown(offers[index].price))
                return false;
            holdings.Add(offers[index]);
            Cloud?.Send("buy", $"\"shop_id\":\"storefront\",\"item_id\":{Key(id)}");
            if (guidePurchase)
            {
                if (Needs(RecruitLesson.MarketTour) && string.IsNullOrEmpty(marketOrigin))
                    marketOrigin = town.name;
                newEquipment = id;
                pendingLessons = (pendingLessons & ~RecruitLesson.Shop) | RecruitLesson.Equip;
            }
            Save();
            return true;
        }

        public bool TryEquip(EquipmentSlot slot, ItemId id)
        {
            if (!CanEquip(slot, id))
                return false;
            string slotId = slot switch
            {
                EquipmentSlot.Weapon => "weapon",
                EquipmentSlot.Armor => "armor",
                _ => "accessory",
            };
            Cloud?.Send("equip", $"\"slot_id\":\"{slotId}\",\"item_id\":{Key(id)}");
            foreach (var relic in Relics)
                if (relic.worn && relic.slot == slotId)
                    relic.worn = false;
            switch (slot)
            {
                case EquipmentSlot.Weapon:
                    weapon = id;
                    break;
                case EquipmentSlot.Armor:
                    armor = id;
                    break;
                case EquipmentSlot.Accessory:
                    accessory = id;
                    break;
            }
            if (armor != ItemId.None && accessory != ItemId.None)
                pendingLessons &= ~RecruitLesson.StarterKit;
            if (
                GuidingHunt
                && id != ItemId.None
                && slot is EquipmentSlot.Weapon or EquipmentSlot.Armor
            )
                pendingLessons &= ~RecruitLesson.Shop;
            if (id != ItemId.None && NewEquipment == id)
                pendingLessons &= ~RecruitLesson.Equip;
            Save();
            return true;
        }

        public void RecordResult(Duel battle)
        {
            var hunt = AcceptedTarget(battle.Foe);
            if (hunt == null && (battle.Foe.QuestId != null || battle.Foe.HuntOnly))
                return;
            if (!battle.TryClaimResult())
                return;
            if (battle.Rival == 0)
            {
                var progress = Training(battle.Player.Profession);
                if (battle.Foe.JobPoints > 0)
                    progress = progress.Win(battle.Foe.JobPoints);
                SetTraining(progress);
                if (progress.Available >= JobAbility.StrongBlow.Cost)
                    pendingLessons &= ~RecruitLesson.Training;
                gold = checked(gold + battle.Foe.Gold);
                experience = battle
                    .Player.Gain(battle.Player.BattleExperience(battle.Foe.Experience))
                    .Experience;
                CheckHuntBudget();
                if (hunt != null)
                {
                    acceptedHunts.Remove(hunt.id);
                    clearedHunts.Add(hunt.id);
                    var town = TownLayout.Load(CurrentTown ?? TownLayout.Start);
                    if (town && town.HuntField && town.HuntField.requiredQuest == hunt.id)
                        pendingLessons &= ~RecruitLesson.HuntTips;
                    if (hunt.Item != null && !Owns(hunt.rewardItem))
                        AddAtStandardPrice(hunt.rewardItem);
                }
            }
            // A level-up raises the maxima. Keep the remaining HP and MP unchanged.
            var stats = Stats;
            missingHp = stats.MaxHp - Math.Max(1, battle.Hero);
            missingMp = stats.MaxMp - battle.Mana;
            Save();
        }

        public int Rest()
        {
            var town = TownLayout.Load(CurrentTown ?? TownLayout.Start);
            if (!town)
                return -1;
            int cost = InnCost(town.development);
            if (cost == 0)
                return 0;
            if (gold < cost)
                cost = 0; // Camping restores only HP.
            else
            {
                if (!PayTown(cost))
                    return -1;
                missingMp = 0;
            }
            missingHp = 0;
            Cloud?.Send("rest");
            pendingLessons &= ~RecruitLesson.Rest;
            Save();
            return cost;
        }

        // Reports the guide's progress to the server. Batch checks keep an in-memory
        // snapshot instead. Nothing is written to the device.
        internal void Save()
        {
#if UNITY_EDITOR
            if (Application.isBatchMode && TestSnapshot != null)
                TestSnapshot = JsonUtility.ToJson(this);
#endif
            SyncGuide();
        }
    }
}
