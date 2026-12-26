using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Farland.Core;
using UnityEngine;

namespace Farland.Presentation
{
    // public.load() as JsonUtility reads it (supabase/migrations/*_cloud_load.sql).
    [Serializable]
    public sealed class CloudState
    {
        [Serializable]
        public sealed class Stats
        {
            public int hp,
                mp,
                attack,
                defense,
                speed,
                intelligence,
                faith,
                mystery;
            public UnitStats Value =>
                new(hp, mp, attack, defense, speed, intelligence, faith, mystery);
        }

        [Serializable]
        public sealed class Owned
        {
            public int id,
                paid;
        }

        [Serializable]
        public sealed class Training
        {
            public int job,
                earned,
                spent;
            public int[] learned;
        }

        [Serializable]
        public sealed class Hunt
        {
            public string id;
            public bool cleared;
        }

        [Serializable]
        public sealed class Run
        {
            public string id,
                area,
                hunt;
            public int[] seeds;
            public bool Open => !string.IsNullOrEmpty(id);
        }

        [Serializable]
        public sealed class Item
        {
            public int id;
            public string key;
        }

        [Serializable]
        public sealed class StaminaState
        {
            public int current,
                max,
                next,
                period,
                herbs,
                pills,
                pill_power,
                herb_power,
                herb_price,
                herb_step,
                item_left,
                reset;
        }

        public long revision;
        public bool registered,
            bestiary_ready;
        public string player_name;
        public int allegiance,
            personal_element,
            icon_id;
        public long gold;
        public string town;
        public int weapon,
            armor,
            accessory,
            job,
            sub_ability,
            xp,
            hp,
            mp;
        public Stats origin,
            caps;
        public Owned[] owned;
        public Training[] training;
        public Hunt[] hunts;
        public int pending_lessons,
            guide_version;
        public string market_origin;
        public int new_equipment;
        public bool hunt_budget_reached;
        public Run run;
        public long[] treasuries;
        public Item[] items;
        public StaminaState stamina;
        public JourneyState journey;
        public Relic[] relics;

        public string Key(ItemId id) =>
            id == ItemId.None ? null : items.FirstOrDefault(i => i.id == (int)id)?.key;
    }

    // Cloud-first: the inventory is built from the server's state and every change is
    // sent as a command. Nothing here is written to the device.
    public sealed partial class TownInventory
    {
        // Extras are refreshed only from the authoritative snapshot. These are
        // deliberately outside Unity's serializable inventory / test snapshot.
        public bool BestiaryReady { get; internal set; }
        public JourneyState Journey { get; internal set; }
        public Relic[] Relics { get; internal set; } = Array.Empty<Relic>();
        internal float OffersAt { get; private set; }

        internal void SyncExtras(CloudState s)
        {
            BestiaryReady = s.bestiary_ready;
            Journey = s.journey;
            Relics = s.relics ?? Array.Empty<Relic>();
            OffersAt = Time.realtimeSinceStartup;
            SyncStamina(s.stamina);
        }

        public static TownInventory FromCloud(CloudState s)
        {
            var bag = new TownInventory
            {
                gold = Math.Max(s.gold, 0L),
                weapon = (ItemId)s.weapon,
                armor = (ItemId)s.armor,
                accessory = (ItemId)s.accessory,
                profession = (Job)s.job,
                subAbilityId = s.sub_ability,
                experience = s.xp,
                currentTown = string.IsNullOrEmpty(s.town) ? null : s.town,
                playerName = s.registered ? s.player_name : null,
                allegiance = s.registered ? (Country)s.allegiance : Country.None,
                personalElement = (Element)s.personal_element,
                iconId = s.icon_id,
                guideVersion = s.guide_version,
                marketOrigin = string.IsNullOrEmpty(s.market_origin) ? null : s.market_origin,
                newEquipment = (ItemId)s.new_equipment,
                reachedHuntBudget = s.hunt_budget_reached,
                treasuries = (s.treasuries ?? Array.Empty<long>())
                    .Concat(new long[3])
                    .Take(3)
                    .ToArray(),
            };
            bag.holdings = (s.owned ?? Array.Empty<CloudState.Owned>())
                .OrderBy(o => o.id)
                .Select(o => new TownLayout.Offer { item = (ItemId)o.id, price = o.paid })
                .ToList();
            bag.training = new List<JobRecord>();
            foreach (
                var t in (s.training ?? Array.Empty<CloudState.Training>()).OrderBy(t => t.job)
            )
            {
                var job = (Job)t.job;
                int learned = JobAbility.MaskOf(job, t.learned ?? Array.Empty<int>());
                bag.training.Add(
                    new JobRecord
                    {
                        job = job,
                        earned = t.earned,
                        learned = learned,
                        // What the abilities did not cost was paid for drills.
                        drilled = Math.Max(
                            0,
                            t.spent - new JobProgress(job, t.earned, learned).Spent
                        ),
                        recordedCosts = true,
                    }
                );
            }
            foreach (var h in s.hunts ?? Array.Empty<CloudState.Hunt>())
                (h.cleared ? bag.clearedHunts : bag.acceptedHunts).Add(h.id);
            if (s.origin != null)
                bag.careerStart = new StartingValues(s.origin.Value);
            if (s.caps is { hp: > 0 })
                bag.caps = new StartingValues(s.caps.Value);
            var stats = bag.Stats;
            bag.missingHp = Math.Clamp(stats.MaxHp - s.hp, 0, stats.MaxHp - 1);
            bag.missingMp = Math.Clamp(stats.MaxMp - s.mp, 0, stats.MaxMp);
            // -1: the device never reported the guide. Start it as a new recruit would.
            bag.pendingLessons =
                !bag.Registered ? RecruitLesson.None
                : s.pending_lessons < 0 ? NewRecruitLessons(bag.profession)
                : (RecruitLesson)s.pending_lessons & RecruitLesson.All;
            bag.SyncExtras(s);
            bag.synced = bag.GuideState();
            bag.UpgradeSkillGuide();
            return bag;
        }

        // Replace the whole view in place: the town screens keep this instance.
        internal void Overwrite(CloudState s)
        {
            bool deployed = Deployed;
            var oldGuide = (
                pendingLessons,
                guideVersion,
                marketOrigin,
                newEquipment,
                reachedHuntBudget
            );
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(FromCloud(s)), this);
            SyncExtras(s);
            synced = GuideState();
            if (deployed)
            {
                bool reached = reachedHuntBudget;
                (pendingLessons, guideVersion, marketOrigin, newEquipment, reachedHuntBudget) =
                    oldGuide;
                reachedHuntBudget |= reached;
            }
            Deployed = deployed;
        }

        static RecruitLesson NewRecruitLessons(Job job) =>
            job == Job.Apprentice
                ? RecruitLesson.All & ~RecruitLesson.Equip
                : RecruitLesson.All
                    & ~(
                        RecruitLesson.Learn
                        | RecruitLesson.Training
                        | RecruitLesson.Practice
                        | RecruitLesson.Career
                        | RecruitLesson.Equip
                    );

        // A fresh recruit's guide. The server owns everything else about the new character.
        internal void StartGuide(Job job)
        {
            pendingLessons = NewRecruitLessons(job);
            guideVersion = GuideVersion;
        }

        // Everything the server decides about this player, in a stable order. The guide
        // is reported by the device, and other players move the treasuries, so neither
        // is compared.
        public string Fingerprint()
        {
            var text = new StringBuilder();
            text.Append(
                $"{playerName}|{(int)allegiance}|{(int)personalElement}|{iconId}|{gold}|{currentTown ?? TownLayout.Start}|"
            );
            text.Append(
                $"{(int)weapon}|{(int)armor}|{(int)accessory}|{(int)profession}|{subAbilityId}|{experience}|{CurrentHp}|{CurrentMp}|"
            );
            text.Append(
                string.Join(
                    ",",
                    holdings.OrderBy(o => o.item).Select(o => $"{(int)o.item}:{o.price}")
                )
            );
            text.Append('|');
            text.Append(
                string.Join(
                    ",",
                    training
                        .Where(r => r.earned > 0 || r.learned != 0)
                        .OrderBy(r => r.job)
                        .Select(r => $"{(int)r.job}:{r.earned}:{r.learned}:{r.drilled}")
                )
            );
            text.Append('|');
            text.Append(string.Join(",", acceptedHunts.OrderBy(h => h, StringComparer.Ordinal)));
            text.Append('|');
            text.Append(string.Join(",", clearedHunts.OrderBy(h => h, StringComparer.Ordinal)));
            text.Append('|');
            text.Append(JsonUtility.ToJson(new StartingValues(Stats.LevelOne)));
            text.Append('|');
            text.Append(JsonUtility.ToJson(new StartingValues(Caps)));
            return text.ToString();
        }

        string synced;

        string GuideState() =>
            $"{(int)pendingLessons}|{guideVersion}|{marketOrigin}|{(int)newEquipment}|{reachedHuntBudget}";

        static CloudSession Cloud => CloudSession.Active;

        static string Key(ItemId id) => CloudSession.Quote(Cloud.State?.Key(id));

        // Sends the guide's progress when it changed. Called wherever the old code saved.
        void SyncGuide()
        {
            // A guide report would change the revision of an open run, so wait for the return.
            if (Cloud == null || !Registered || Deployed)
                return;
            string state = GuideState();
            if (state == synced)
                return;
            synced = state;
            string fields =
                $"\"pending\":{(int)pendingLessons},\"version\":{guideVersion},"
                + $"\"origin_town\":{CloudSession.Quote(marketOrigin)},"
                + $"\"item_id\":{(newEquipment == ItemId.None || !Owns(newEquipment) ? "null" : ((int)newEquipment).ToString())},"
                + $"\"budget\":{(reachedHuntBudget ? "true" : "false")}";
            Cloud.Send("set_guide", fields);
        }
    }
}
