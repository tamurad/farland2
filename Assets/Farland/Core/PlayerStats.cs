using System;
using System.Collections.Generic;

namespace Farland.Core
{
    // IDs are persisted. Keep them stable when adding jobs.
    public enum Job
    {
        Apprentice = 0,
        Warrior = 1,
        Thief = 2,
        Mage = 3,
        Priest = 4,
    }

    // Base growth follows job and total XP. Learned passives apply on top.
    public readonly struct PlayerStats
    {
        public const int LevelCap = 100;
        public const int ExpPerLevel = 100;
        public const int ExpCap = (LevelCap - 1) * ExpPerLevel;

        public readonly Job Profession;
        public readonly int Experience;
        public readonly JobProgress Training;
        // The apprentice record while in an advanced job. Its techniques and abilities
        // stay usable after a job change. Empty for the apprentice itself.
        public readonly JobProgress Foundation;
        public readonly Element PersonalElement;
        public int Level => 1 + Experience / ExpPerLevel;
        public bool IsMaxLevel => Level == LevelCap;
        public int LevelExp => Experience % ExpPerLevel;
        public int ExpToNext => IsMaxLevel ? 0 : ExpPerLevel - LevelExp;
        public string JobName => Training.Name;

        public static string NameOf(Job job) => JobRank.All[0].NameOf(job);

        readonly UnitStats origin,
            caps;

        // The default struct and pre-career saves both use the original starter stats.
        public UnitStats LevelOne => origin.MaxHp > 0 ? origin : JobChange.Initial;

        // Raised by drills. They limit every stat, also while levelling.
        public UnitStats Caps => caps.MaxHp > 0 ? caps : JobChange.Limits;

        public PlayerStats(
            Job job,
            int experience,
            JobProgress training = default,
            Element personalElement = Element.Neutral,
            UnitStats levelOne = default,
            JobProgress foundation = default,
            UnitStats caps = default
        )
        {
            this.caps = caps;
            origin = levelOne;
            PersonalElement = personalElement is >= Element.Fire and <= Element.Dark
                ? personalElement
                : Element.Neutral;
            Profession = Enum.IsDefined(typeof(Job), job) ? job : Job.Apprentice;
            Training =
                training.Profession == Profession ? training : new JobProgress(Profession, 0, 0);
            Foundation =
                Profession != Job.Apprentice && foundation.Profession == Job.Apprentice
                    ? foundation
                    : default;
            Experience = Math.Min(ExpCap, Math.Max(0, experience));
        }

        // Advanced jobs keep the apprentice's techniques and abilities.
        public bool KnowsStrongBlow => Training.KnowsStrongBlow || Foundation.KnowsStrongBlow;
        public int ParryRate => Math.Max(Training.ParryRate, Foundation.ParryRate);

        public int Effect(JobAbility ability) =>
            Math.Max(Training.Effect(ability), Foundation.Effect(ability));

        public bool Knows(JobSkill skill) =>
            skill == JobSkill.StrongBlow ? KnowsStrongBlow : Training.Knows(skill);

        // Strong Blow first, then the current job's skills in catalog order.
        public IReadOnlyList<JobSkill> Techniques
        {
            get
            {
                var list = new List<JobSkill>();
                if (KnowsStrongBlow)
                    list.Add(JobSkill.StrongBlow);
                if (JobChange.For(Profession) is { } career)
                    foreach (var skill in career.Skills)
                        if (Training.Knows(skill))
                            list.Add(skill);
                return list;
            }
        }

        // An advanced job learns its skills and abilities only after Strong Blow, the
        // skill of the job below it. Without it, the job may buy its own Strong Blow.
        public bool Prerequisite(JobAbility ability) =>
            Profession == Job.Apprentice
            || (ability.Skill == JobSkill.StrongBlow ? !KnowsStrongBlow : KnowsStrongBlow);

        public bool CanLearn(JobAbility ability) =>
            Training.CanLearn(ability) && Prerequisite(ability);

        // Abilities this job can see. A bought-elsewhere Strong Blow hides the copy.
        public bool Offers(JobAbility ability) =>
            ability.Profession == Profession
            && (
                Profession == Job.Apprentice
                || ability.Skill != JobSkill.StrongBlow
                || Training.Has(ability)
                || !Foundation.KnowsStrongBlow
            );

        public PlayerStats WithTraining(JobProgress training) =>
            new(Profession, Experience, training, PersonalElement, origin, Foundation, caps);

        public PlayerStats Gain(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount));
            return new PlayerStats(
                Profession,
                Experience + Math.Min(amount, ExpCap - Experience),
                Training,
                PersonalElement,
                origin,
                Foundation,
                caps
            );
        }

        int Growth => Level - 1;
        public int MaxHp =>
            Math.Min(Caps.MaxHp, LevelOne.MaxHp + Growth * (Profession == Job.Warrior ? 8 : 6));
        public int MaxMp =>
            Math.Min(
                Caps.MaxMp,
                LevelOne.MaxMp + Growth * (Profession is Job.Mage or Job.Priest ? 5 : 3)
            );
        public int StrongBlowCost => JobSkill.StrongBlow.ManaCost(this);
        int RawAttack =>
            Math.Min(Caps.Attack, LevelOne.Attack + Growth * (Profession == Job.Warrior ? 2 : 1));
        int RawDefense =>
            Math.Min(
                Caps.Defense,
                LevelOne.Defense + (Growth + 1) / 2 + (Profession == Job.Warrior ? Growth / 2 : 0)
            );
        int RawIntelligence =>
            Math.Min(
                Caps.Intelligence,
                LevelOne.Intelligence + (Profession == Job.Mage ? Growth * 2 : Growth / 2)
            );
        int RawFaith =>
            Math.Min(
                Caps.Faith,
                LevelOne.Faith + (Profession == Job.Priest ? Growth * 2 : Growth / 2)
            );
        int RawMystery =>
            Math.Min(
                Caps.Mystery,
                LevelOne.Mystery + (Profession == Job.Thief ? Growth * 2 : (Growth + 1) / 2)
            );
        int RawSpeed =>
            Math.Min(Caps.Speed, LevelOne.Speed + (Growth * SpeedPer20Levels + 19) / 20);
        public UnitStats Natural =>
            new(
                MaxHp,
                MaxMp,
                RawAttack,
                RawDefense,
                RawSpeed,
                RawIntelligence,
                RawFaith,
                RawMystery
            );
        public int Attack => RawAttack;
        public int Defense => RawDefense;
        public int Intelligence => RawIntelligence + RawIntelligence * Training.PrayerRate / 100;
        public int Faith => RawFaith + RawFaith * Training.PrayerRate / 100;
        public int Mystery => RawMystery;
        public int Speed => RawSpeed;

        // The previous game's job growth rates, accumulated over 20 levels without random rolls.
        int SpeedPer20Levels =>
            Profession switch
            {
                Job.Thief => 13,
                Job.Mage => 10,
                Job.Priest => 6,
                _ => 8,
            };
    }
}
