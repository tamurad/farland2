using System.Collections.Generic;
using Farland.Core;
using UnityEngine;

namespace Farland.Presentation
{
    public enum HuntState
    {
        Offered,
        Accepted,
        Cleared,
    }

    // Quests follow the player, not the town. A boss is never in a random pool.
    public sealed partial class TownInventory
    {
        public const int HuntBudget = 20_000;

        [SerializeField]
        List<string> acceptedHunts = new();

        [SerializeField]
        List<string> clearedHunts = new();

        [SerializeField]
        bool reachedHuntBudget;
        internal bool GuidingHunt =>
            (reachedHuntBudget || acceptedHunts.Count > 0) && Needs(RecruitLesson.HuntTips);

        void CheckHuntBudget() => reachedHuntBudget |= gold >= HuntBudget;

        void RestoreHunts()
        {
            CheckHuntBudget();
            clearedHunts ??= new();
            acceptedHunts ??= new();
            var seen = new HashSet<string>();
            bool Invalid(string key) => string.IsNullOrWhiteSpace(key) || !seen.Add(key);
            clearedHunts.RemoveAll(Invalid);
            acceptedHunts.RemoveAll(Invalid);
        }

        public HuntState HuntStatus(string id) =>
            clearedHunts.Contains(id) ? HuntState.Cleared
            : acceptedHunts.Contains(id) ? HuntState.Accepted
            : HuntState.Offered;

        public bool Unlocked(FieldLayout field) =>
            field && (!field.RequiresQuest || HuntStatus(field.requiredQuest) == HuntState.Cleared);

        public string MissingHunt(FieldLayout field, QuestCatalog.Hunt hunt)
        {
            if (!string.IsNullOrEmpty(hunt.prerequisite) && HuntStatus(hunt.prerequisite) != HuntState.Cleared)
                return hunt.prerequisite;
            return !Unlocked(field) && field.requiredQuest != hunt.id ? field.requiredQuest : null;
        }

        public bool CanHunt(FieldLayout field, QuestCatalog.Hunt hunt) =>
            field && hunt != null && field.routeId == hunt.routeId && MissingHunt(field, hunt) == null;

        public bool TryAcceptHunt(string id)
        {
            var town = TownLayout.Load(CurrentTown ?? TownLayout.Start);
            var hunt = town && town.quests ? town.quests.Find(id) : null;
            if (
                hunt == null
                || HuntStatus(id) != HuntState.Offered
                || !CanHunt(town.FindField(hunt.routeId), hunt)
            )
                return false;
            acceptedHunts.Add(id);
            Cloud?.Send("accept_hunt", $"\"quest\":{CloudSession.Quote(id)}");
            Save();
            return true;
        }

        QuestCatalog.Hunt AcceptedTarget(Opponent foe)
        {
            if (foe.QuestId == null || HuntStatus(foe.QuestId) != HuntState.Accepted)
                return null;
            var town = TownLayout.Load(CurrentTown ?? TownLayout.Start);
            var hunt = town && town.quests ? town.quests.Find(foe.QuestId) : null;
            return
                hunt != null
                && hunt.target == foe.Kind
                && hunt.gold == foe.Gold
                && CanHunt(town.FindField(hunt.routeId), hunt)
                ? hunt
                : null;
        }

        // A suggestion never spends money or changes the live battle's seed.
        // Consider the real loadout on every return, including after a sale, a
        // defeat, or a purchase that has not yet been equipped.
        public enum HuntStep
        {
            Ready,
            Equipment,
            Rest,
            Training,
        }

        public readonly struct HuntPlan
        {
            public readonly HuntStep Step;
            public readonly ItemId Item;
            public readonly int Price;
            public Gear Gear => Gear.Find(Item);

            public HuntPlan(HuntStep step, ItemId item = ItemId.None, int price = 0)
            {
                Step = step;
                Item = item;
                Price = price;
            }
        }

        public HuntPlan PrepareHunt(TownLayout town, QuestCatalog.Hunt quest = null)
        {
            quest ??= town.quests.Find(town.HuntField.requiredQuest);
            var foe = quest.Encounter();
            var field = town.FindField(quest.routeId);
            var hero = Stats;
            var kit = Equipment;
            int terrain = town.TerrainFor(hero);
            int rest = InnCost(town.development);
            bool canRecover = rest > 0 && (Gold >= rest || CurrentHp < hero.MaxHp);
            if (canRecover && CurrentHp == 1)
                return new HuntPlan(HuntStep.Rest);
            long afterRest = Gold >= rest ? Gold - rest : Gold;
            int restedMp = Gold >= rest ? hero.MaxMp : CurrentMp;
            // The field's example is the entry-tier loadout for the guardian.
            // At the documented starter level, the initial sword itself may suffice.
            bool starter = quest.starterLevel > hero.Level && field.requiredQuest == quest.id;
            bool weakBlade =
                starter
                && Gear.Find(field.exampleWeapon) is { } example
                && kit.Weapon.Power <= example.Power;
            bool safe = HuntReady(hero, kit, foe, hero.MaxHp, restedMp, terrain);
            if (!safe || weakBlade)
            {
                var shop = System.Array.Find(
                    town.facilities,
                    f => f.service == TownLayout.Service.Equipment
                );
                var stock = MarketCatalog.Shared.Stock(town, shop);
                var guard = Gear.Find(field.exampleArmor);
                // A chest piece with the recommended protection leaves funds for a
                // weapon. Do not spend the entire purse on an expensive alternative.
                int defenseTarget = guard?.PowerFor(personalElement) ?? int.MaxValue;
                int protection = kit.Armor?.PowerFor(personalElement) ?? 0;
                if (protection < defenseTarget)
                {
                    var armorPlan = FindUpgrade(EquipmentSlot.Armor);
                    if (armorPlan.Step == HuntStep.Equipment)
                        return armorPlan;
                }
                var weaponPlan = FindUpgrade(EquipmentSlot.Weapon);
                if (weaponPlan.Step == HuntStep.Equipment)
                    return weaponPlan;
                if (!safe && protection >= defenseTarget)
                {
                    var armorPlan = FindUpgrade(EquipmentSlot.Armor);
                    if (armorPlan.Step == HuntStep.Equipment)
                        return armorPlan;
                }

                HuntPlan FindUpgrade(EquipmentSlot slot)
                {
                    // Compare each weapon against this opponent, including the
                    // character's element, staff scaling, weight, accuracy and crits.
                    int Value(Gear gear)
                    {
                        if (slot == EquipmentSlot.Armor)
                        {
                            int power = gear?.PowerFor(personalElement) ?? 0;
                            return protection < defenseTarget
                                ? System.Math.Min(power, defenseTarget)
                                : power;
                        }
                        var stats = new CombatStats(
                            hero,
                            kit.With(slot, gear.Id),
                            foe,
                            terrain: terrain
                        );
                        int impact = System.Math.Max(
                            1,
                            stats.Attack - foe.Stats.Defense - foe.Stats.Faith / 4
                        );
                        float crit = 1 + stats.CriticalRate * (stats.CriticalDamage - 100) / 10000f;
                        return Mathf.RoundToInt(
                            impact
                                * stats.HitRate
                                * crit
                                * CombatStats.Affinity(stats.Equipment.AttackElement, foe.Element)
                                / 100
                        );
                    }
                    var plan = new HuntPlan(HuntStep.Training);
                    int best = Value(slot == EquipmentSlot.Weapon ? kit.Weapon : kit.Armor);
                    void Consider(TownLayout.Offer offer, bool owned)
                    {
                        var gear = Gear.Find(offer.item);
                        if (
                            gear?.Slot != slot
                            || (!owned && (offer.price > afterRest || Owns(offer.item)))
                        )
                            return;
                        int score = Value(gear);
                        int cost = owned ? 0 : offer.price;
                        if (score < best || (score == best && cost >= plan.Price))
                            return;
                        best = score;
                        plan = new HuntPlan(HuntStep.Equipment, gear.Id, cost);
                    }
                    foreach (var offer in holdings)
                        Consider(offer, true);
                    if (plan.Step == HuntStep.Equipment)
                    {
                        var withOwned = kit.With(slot, plan.Item);
                        if (
                            (slot == EquipmentSlot.Armor && best >= defenseTarget)
                            || HuntReady(hero, withOwned, foe, hero.MaxHp, restedMp, terrain)
                        )
                            return plan;
                    }
                    foreach (var offer in stock)
                        Consider(offer, false);
                    return plan;
                }
            }
            if (
                canRecover
                && (
                    CurrentHp <= hero.MaxHp / 2
                    || (
                        safe
                        && (CurrentHp < hero.MaxHp || CurrentMp < restedMp)
                        && !HuntReady(hero, kit, foe, CurrentHp, CurrentMp, terrain)
                    )
                )
            )
                return new HuntPlan(HuntStep.Rest);
            return new HuntPlan(safe ? HuntStep.Ready : HuntStep.Training);
        }

        // Only point a recruit toward the quest when the usual attack pattern
        // wins at least 95 of 100 independent, reproducible sample battles.
        static bool HuntReady(
            PlayerStats hero,
            Loadout kit,
            Opponent foe,
            int hp,
            int mp,
            int terrain
        )
        {
            const int samples = 100,
                required = 95;
            int wins = 0;
            var rolls = new System.Random(48212);
            for (int i = 0; i < samples; i++)
            {
                var trial = new Duel(
                    hero,
                    kit,
                    foe,
                    rolls.Next(1, FieldLayout.SeedCount + 1),
                    hp,
                    mp,
                    terrain
                );
                while (!trial.Finished && trial.Turn <= 40)
                    trial.Resolve(trial.CanStrongBlow ? Move.StrongBlow : Move.Slash);
                if (trial.Rival == 0 && ++wins >= required)
                    return true;
                if (wins + samples - i - 1 < required)
                    return false;
            }
            return false;
        }
    }
}
