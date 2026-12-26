using System;
using Farland.Core;
using UnityEngine;

namespace Farland.Presentation
{
    public sealed partial class TownInventory
    {
        [Serializable]
        struct StartingValues
        {
            public int hp,
                mp,
                attack,
                defense,
                speed,
                intelligence,
                faith,
                mystery;

            public StartingValues(UnitStats stats)
            {
                hp = stats.MaxHp;
                mp = stats.MaxMp;
                attack = stats.Attack;
                defense = stats.Defense;
                speed = stats.Speed;
                intelligence = stats.Intelligence;
                faith = stats.Faith;
                mystery = stats.Mystery;
            }

            // Caps are stored in the same shape. Unset ones are the starting caps.
            public UnitStats AsCaps =>
                hp <= 0
                    ? JobChange.Limits
                    : new UnitStats(hp, mp, attack, defense, speed, intelligence, faith, mystery);

            public UnitStats Get(Job job)
            {
                // The original recruit starts at 90 HP and 14 attack, below
                // the minimum of every transfer. Returning apprentices have
                // a rolled origin just like any other job.
                if (hp <= 0 || (job == Job.Apprentice && hp == JobChange.Initial.MaxHp))
                    return default;
                var limit = Drill.Highest;
                return new UnitStats(
                    Math.Clamp(hp, 100, limit.MaxHp),
                    Math.Clamp(mp, 50, limit.MaxMp),
                    Math.Clamp(attack, 20, limit.Attack),
                    Math.Clamp(defense, 10, limit.Defense),
                    Math.Clamp(speed, 12, limit.Speed),
                    Math.Clamp(intelligence, 15, limit.Intelligence),
                    Math.Clamp(faith, 10, limit.Faith),
                    Math.Clamp(mystery, 10, limit.Mystery)
                );
            }
        }

        [SerializeField]
        StartingValues careerStart;
        internal bool Deployed { get; set; }
        public bool JobsUnlocked => JobChange.Unlocked(Training(Job.Apprentice));
        public bool CanChangeJob =>
            !Deployed && experience >= JobChange.RequiredExperience && JobsUnlocked;
        public int ToJobUnlock =>
            Math.Max(0, JobChange.RequiredPoints - Training(Job.Apprentice).Earned);
        public int ToJobLevel => Math.Max(0, JobChange.RequiredExperience - experience);

        [Serializable]
        sealed class CareerReply
        {
            public int[] inheritance_rates;
            public int job_level;
        }

        // No draw on opening, previewing or cancelling. The server draws the eight
        // inheritance rates; the device applies the same rates to show the result.
        internal void ChangeJob(Job target, Action<JobChange.Transfer> done)
        {
            if (Cloud == null)
            {
                done(TryChangeJob(target, out var offline) ? offline : null);
                return;
            }
            var choice = JobChange.For(target);
            if (!CanChangeJob || choice == null || Cloud.Busy)
            {
                done(null);
                return;
            }
            var previous = Stats;
            Cloud.Send(
                "change_job",
                $"\"target\":{(int)target}",
                reply =>
                {
                    var receipt = reply == null ? null : JsonUtility.FromJson<CareerReply>(reply);
                    var rates = receipt?.inheritance_rates;
                    if (
                        rates == null
                        || rates.Length != 8
                        || receipt.job_level != Training(target).Level
                    )
                    {
                        done(null);
                        return;
                    }
                    int next = 0;
                    var transfer = choice.Roll(
                        previous,
                        receipt.job_level,
                        (lo, hi) => rates[next++]
                    );
                    Apply(target, transfer);
                    done(transfer);
                }
            );
        }

        // The batch checks play offline, with a local draw.
        public bool TryChangeJob(Job target) => TryChangeJob(target, out _);

        internal bool TryChangeJob(Job target, out JobChange.Transfer transfer)
        {
            transfer = null;
            var choice = JobChange.For(target);
            if (Cloud != null || !CanChangeJob || choice == null)
                return false;
            transfer = choice.Roll(
                Stats,
                Training(target).Level,
                (lo, hi) => UnityEngine.Random.Range(lo, hi + 1)
            );
            Apply(target, transfer);
            return true;
        }

        void Apply(Job target, JobChange.Transfer transfer)
        {
            careerStart = new StartingValues(transfer.LevelOne);
            profession = target;
            if (EquippedSub == null)
                subAbilityId = 0;
            experience = missingHp = missingMp = 0;
            pendingLessons &= ~(
                RecruitLesson.Career
                | RecruitLesson.Learn
                | RecruitLesson.Training
                | RecruitLesson.Practice
            );
            Save();
        }
    }
}
