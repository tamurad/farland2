using System;
using System.Collections.Generic;

namespace Farland.Core
{
    public enum Move
    {
        Slash,
        Flee,
        StrongBlow,
        PowerAttack,
        ShieldBash,
        Guard,
        Focus,
        QuickAttack,
        WeakPoint,
        PoisonBlade,
        Heal,
        Fireball,
        Blizzard,
    }

    public enum DebuffResult
    {
        None,
        Applied,
        Resisted,
    }

    public enum Trigger
    {
        None,
        Counter,
        Dodge,
        Poison,
        Recovery,
        SecondHit,
        Flood,
        Deadline,
        Reinforcement,
        DoubleBlow,
        DoubleBlowFinish,
    }

    public readonly struct Strike
    {
        public readonly bool Enemy,
            Heavy,
            Critical,
            Parried;

        // Show the full roll on a finishing hit. Only remaining HP is clamped at zero.
        public readonly int Before,
            After,
            Damage;
        public readonly DebuffResult Debuff;
        public readonly JobSkill Skill;
        public readonly Trigger Trigger;
        public readonly int RestoreHp,
            RestoreMp;
        public bool IsDoubleBlow => Trigger is Trigger.DoubleBlow or Trigger.DoubleBlowFinish;

        // A pair always plays both impacts, including when the first is already lethal.
        public bool DefeatsTarget => After == 0 && Trigger != Trigger.DoubleBlow;
        public bool Self => Skill?.Support == true || Trigger == Trigger.Recovery;
        public bool Passive =>
            Trigger
                is Trigger.Poison
                    or Trigger.Recovery
                    or Trigger.Flood
                    or Trigger.Deadline
                    or Trigger.Reinforcement;

        public Strike(
            bool enemy,
            bool heavy,
            int hp,
            int damage,
            bool critical = false,
            DebuffResult debuff = DebuffResult.None,
            bool parried = false,
            JobSkill skill = null,
            Trigger trigger = Trigger.None,
            int restoreHp = 0,
            int restoreMp = 0
        )
        {
            Enemy = enemy;
            Heavy = heavy;
            Critical = critical;
            Parried = parried;
            Debuff = debuff;
            Before = hp;
            Damage = damage;
            Skill = skill;
            Trigger = trigger;
            RestoreHp = restoreHp;
            RestoreMp = restoreMp;
            After = Math.Max(0, hp - Damage + restoreHp);
        }
    }

    public sealed class Duel
    {
        public const int EnemySkillCost = 10;

        // Attacks needed to recharge a technique after use (the skill's CT).
        public const int StrongBlowCharges = 3;
        public const int WeakenDuration = 3;
        public Opponent Foe { get; }
        public PlayerStats Player { get; }
        public CombatStats Combat { get; private set; }
        public int Wave { get; private set; } = 1;
        public int Hero { get; private set; }
        public int Mana { get; private set; }
        public int Rival { get; private set; }
        public int RivalMana { get; private set; }
        public int Charge { get; private set; }
        public int HeroWeakenTurns { get; private set; }
        public int RivalWeakenTurns { get; private set; }
        public int GuardTurns { get; private set; }
        public int BreakTurns { get; private set; }
        public int PoisonTurns { get; private set; }
        public int GuardPercent { get; private set; } = CombatStats.GuardPercent;
        public int HeroDefense =>
            CombatStats.Shift(Combat.Hero.Defense, GuardTurns > 0 ? GuardPercent : 100);
        public int RivalDefense =>
            CombatStats.Shift(Combat.Rival.Defense, BreakTurns > 0 ? CombatStats.BreakPercent : 100);

#if UNITY_EDITOR
        // Older screen checks replay fixed seeds that predate the coin flip and the town's
        // element. BattleRulesCheck and the difficulty samples never set this.
        public static bool PlainReplay;
#endif

        // The opponent won the opening and has not made its first attack yet.
        public bool RivalOpens { get; private set; }

        // Actions the hero may still take before the opponent answers. Zero between turns.
        public int BonusActions { get; private set; }
        public JobChange Career { get; }

        // Learned techniques only: Strong Blow (own or inherited) and bought job skills.
        public IReadOnlyList<JobSkill> Skills { get; }
        public bool HasSkills => Skills.Count > 0;
        public int Turn { get; private set; } = 1;
        public bool Danger =>
            Foe.Mechanic != "still" && Turn % 3 == 0 && RivalMana >= EnemySkillCost;
        public bool Escaped { get; private set; }
        public bool Finished => Escaped || Hero == 0 || Rival == 0;
        bool settled,
            broken,
            spent;

        // A completed fight may be observed by both the normal and skip paths.
        public bool TryClaimResult()
        {
            if (!Finished)
                throw new InvalidOperationException("Cannot settle an unfinished duel");
            if (settled)
                return false;
            settled = true;
            return true;
        }

        public bool CanStrongBlow =>
            Player.KnowsStrongBlow
            && !Finished
            && Charge == StrongBlowCharges
            && Mana >= Player.StrongBlowCost;
        BattleRolls rolls,
            branchRolls;

        public Duel(
            PlayerStats player = default,
            Loadout equipment = null,
            Element rivalElement = Element.Fire,
            int seed = 16,
            int rivalSpeed = CombatStats.DefaultRivalSpeed,
            int rivalMystery = CombatStats.DefaultRivalMystery
        )
            : this(
                player,
                equipment,
                Opponent.Pursuer(rivalElement, rivalSpeed, rivalMystery),
                seed
            ) { }

        public Duel(
            PlayerStats player,
            Loadout equipment,
            Opponent foe,
            int seed,
            int? currentHp = null,
            int? currentMp = null,
            int terrain = 100
        )
        {
            if (seed <= 0 || seed == int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(seed));
#if UNITY_EDITOR
            if (PlainReplay)
                terrain = 100;
#endif
            rolls = new BattleRolls(seed);
            // Match game.replay. Branches never advance the hit, crit or debuff stream.
            branchRolls = new BattleRolls(seed ^ unchecked((int)0x9E3779B9));
            Player = player;
            Career = JobChange.For(player.Profession);
            Skills = player.Techniques;
            // Every job with a technique can use it on the first turn. Afterwards it
            // takes StrongBlowCharges full turns to recharge, whatever is done in them.
            Charge = HasSkills ? StrongBlowCharges : 0;
            Combat = new CombatStats(player, equipment ?? new Loadout(), foe, terrain: terrain);
            Foe = foe;
            Rival = Combat.Rival.MaxHp;
            RivalMana = Combat.Rival.MaxMp;
            Hero = currentHp ?? Combat.Hero.MaxHp;
            Mana = currentMp ?? Combat.Hero.MaxMp;
            if (Hero < 1 || Hero > Combat.Hero.MaxHp)
                throw new ArgumentOutOfRangeException(nameof(currentHp));
            if (Mana < 0 || Mana > Combat.Hero.MaxMp)
                throw new ArgumentOutOfRangeException(nameof(currentMp));
            // A sleeping or motionless opponent never moves first.
            RivalOpens =
                !foe.Visit
                && foe.Mechanic is not ("still" or "sleep")
                && !HeroOpens(seed, player.Effect(JobAbility.FirstStrike));
#if UNITY_EDITOR
            RivalOpens &= !PlainReplay;
#endif
        }

        // The opening is a coin flip, and an ability adds its points to the hero's half
        // (the previous game's order rule). It reads the seed itself instead of the shared
        // stream. The constants keep the recorded example battles opening with the hero.
        // game.hero_opens repeats this on the server.
        public static bool HeroOpens(int seed, int bonus) =>
            (unchecked((uint)seed * 826207203u + 2570781094u) >> 16) % 100 < 50 + bonus;

        // The opponent's opening turn: ordinary attacks only, before turn one. Its own
        // cycle of heavy attacks starts afterwards.
        public IReadOnlyList<Strike> Open()
        {
            if (!RivalOpens)
                throw new InvalidOperationException("The hero moves first");
            RivalOpens = false;
            var strikes = new List<Strike>(1);
            EnemyTurn(strikes, false);
            Reinforce(strikes);
            if (Finished)
            {
                ClearEffects();
                Turn++;
            }
            return strikes;
        }

        DebuffResult RollDebuff(int rate, int damage, int targetHp)
        {
            if (damage == 0 || damage >= targetHp)
                return DebuffResult.None;
            return rolls.Below(100) < rate ? DebuffResult.Applied : DebuffResult.Resisted;
        }

        JobSkill LearnedSkill(Move move)
        {
            // Strong Blow has its own damage and branch logic.
            if (move is Move.Slash or Move.Flee or Move.StrongBlow)
                return null;
            for (int i = 0; i < Skills.Count; i++)
                if (Skills[i].Move == move)
                    return Skills[i];
            return null;
        }

        public int EffectRate(Move move) =>
            CombatStats.DebuffRate(
                move == Move.WeakPoint ? 100 : LearnedSkill(move)?.PoisonRate ?? 30,
                Combat.Hero.Mystery,
                Combat.Rival.Mystery
            );

        public bool CanUse(Move move)
        {
            if (Finished)
                return false;
            if (move is Move.Slash or Move.Flee)
                return true;
            if (move == Move.StrongBlow)
                return CanStrongBlow;
            var skill = LearnedSkill(move);
            return skill != null
                && Charge == StrongBlowCharges
                && Mana >= skill.ManaCost(Player)
                && (move != Move.Heal || Hero < Player.MaxHp)
                && (move != Move.Focus || Mana < Player.MaxMp);
        }

        // Auto only chooses legal commands. Preserve MP if no attack technique
        // is available and never flee or spend a turn charging a support skill.
        public Move AutoMove()
        {
            if (Finished)
                throw new InvalidOperationException("Battle already ended");
            if (!Career.HasJobSkills)
                return CanStrongBlow ? Move.StrongBlow : Move.Slash;
            if (Charge < StrongBlowCharges)
                return Move.Slash;
            if (Hero <= Player.MaxHp / 2 && CanUse(Move.Heal))
                return Move.Heal;
            // The strongest usable attack. An inherited Strong Blow competes on power.
            var choice = Move.Slash;
            int best = 0;
            foreach (var skill in Skills)
            {
                if (skill.Support || !CanUse(skill.Move))
                    continue;
                int score =
                    skill.Power
                    * (skill.Magic ? CombatStats.Affinity(skill.Element, Foe.Element) : 100);
                if (score <= best)
                    continue;
                best = score;
                choice = skill.Move;
            }
            return choice;
        }

        public bool SkillReady
        {
            get
            {
                for (int i = 0; i < Skills.Count; i++)
                    if (CanUse(Skills[i].Move))
                        return true;
                return false;
            }
        }

        public void Observe(bool leave = false)
        {
            if (Finished || (leave ? Foe.Mechanic != "sleep" : !Foe.Visit))
                throw new InvalidOperationException("Unavailable encounter choice");
            if (leave)
                Escaped = true;
            else
                Rival = 0;
        }

        public IReadOnlyList<Strike> Resolve(Move move)
        {
            if ((uint)move > (uint)Move.Blizzard)
                throw new ArgumentOutOfRangeException(nameof(move));
            if (!CanUse(move))
                throw new InvalidOperationException("Unavailable command");
            var strikes = new List<Strike>(2);
            // The screen plays the opening on its own. A simulation may go straight on.
            if (RivalOpens)
            {
                strikes.AddRange(Open());
                if (Finished || !CanUse(move))
                    return strikes;
            }
            // Speed decides how many actions fit in this turn before any of them is made.
            if (BonusActions == 0)
            {
                BonusActions = rolls.Actions(Combat.Hero.Speed);
                broken = spent = false;
            }
            BonusActions--;
            if (move == Move.Flee && rolls.Below(2) == 0)
            {
                Escaped = true;
                BonusActions = 0;
                ClearEffects();
                Turn++;
                return strikes;
            }
            if (move != Move.Flee)
            {
                var skill = LearnedSkill(move);
                if (skill != null)
                    Mana -= skill.ManaCost(Player);
                if (move == Move.StrongBlow)
                    Mana -= Player.StrongBlowCost;
                if (skill?.Support == true)
                    Support(strikes, skill);
                else
                    Attack(strikes, move, skill);
                if (move != Move.Slash)
                {
                    Charge = 0;
                    spent = true;
                }
            }
            if (
                move == Move.WeakPoint
                && strikes[strikes.Count - 1].Debuff == DebuffResult.Applied
            )
                broken = true;
            // Another action of the same turn. Nothing else advances until the last one.
            if (Rival > 0 && BonusActions > 0)
                return strikes;
            BonusActions = 0;
            // Extra actions do not speed this up, and the turn a technique is used never counts.
            if (HasSkills && !spent)
                Charge = Math.Min(StrongBlowCharges, Charge + 1);
            // The opponent's next three turns are not the same as the player's
            // next three attacks. Count this defense debuff on player turns only.
            if (HeroWeakenTurns > 0)
                HeroWeakenTurns--;
            if (BreakTurns > 0 && !broken)
                BreakTurns--;
            if (Rival > 0 && Foe.Mechanic != "still")
                EnemyTurn(strikes, Danger);
            if (GuardTurns > 0)
                GuardTurns--;
            if (!Finished && PoisonTurns > 0)
            {
                AddDamage(
                    strikes,
                    Math.Max(1, Foe.MaxHp * 5 / 100),
                    false,
                    false,
                    trigger: Trigger.Poison
                );
                PoisonTurns--;
            }
            Reinforce(strikes);
            if (
                !Finished
                && (
                    Foe.Mechanic == "flood" || (Foe.Mechanic == "deadline" && Turn >= Foe.Intensity)
                )
            )
            {
                bool flood = Foe.Mechanic == "flood";
                int damage = flood ? Math.Max(1, Player.MaxHp * Foe.Intensity / 100) : Hero;
                var strike = new Strike(
                    true,
                    false,
                    Hero,
                    damage,
                    trigger: flood ? Trigger.Flood : Trigger.Deadline
                );
                Hero = strike.After;
                strikes.Add(strike);
            }
            if (!Finished && Foe.Mechanic == "orbit")
                Combat = new CombatStats(
                    Player,
                    Combat.Equipment,
                    Foe,
                    (Element)(1 + (int)Combat.RivalElement % 5),
                    Combat.Terrain
                );
            if (!Finished)
                Recover(strikes);
            if (Finished)
                ClearEffects();
            Turn++;
            return strikes;
        }

        void Reinforce(List<Strike> strikes)
        {
            if (Hero == 0 || Rival > 0 || Foe.Mechanic != "waves" || Wave >= Foe.Intensity)
                return;
            Wave++;
            Rival = Foe.MaxHp;
            RivalMana = Foe.Stats.MaxMp;
            RivalWeakenTurns = BreakTurns = PoisonTurns = 0;
            strikes.Add(
                new Strike(false, false, 0, 0, trigger: Trigger.Reinforcement, restoreHp: Rival)
            );
        }

        bool Proc(JobAbility ability)
        {
            int chance = Player.Effect(ability);
            return chance > 0 && rolls.Below(100) < chance;
        }

        void AddDamage(
            List<Strike> strikes,
            int damage,
            bool heavy,
            bool critical,
            JobSkill skill = null,
            DebuffResult debuff = DebuffResult.None,
            Trigger trigger = Trigger.None
        )
        {
            var hit = new Strike(
                false,
                heavy,
                Rival,
                damage,
                critical,
                debuff,
                skill: skill,
                trigger: trigger
            );
            strikes.Add(hit);
            Rival = hit.After;
        }

        void Attack(List<Strike> strikes, Move move, JobSkill skill, Trigger trigger = Trigger.None)
        {
            bool heavy = move != Move.Slash;
            int damage = rolls.Damage(
                Combat,
                false,
                heavy,
                out bool critical,
                skill,
                BreakTurns > 0 ? CombatStats.BreakPercent : 100
            );
            if (trigger == Trigger.Counter)
                damage = damage * Player.Active(JobAbility.Counter).CounterPower / 100;
            damage = CombatStats.ApplyWeaken(damage, HeroWeakenTurns);
            var debuff = DebuffResult.None;
            if (move == Move.StrongBlow)
            {
                bool twice = damage > 0 && branchRolls.Below(100) < JobSkill.DoubleBlowRate;
                debuff = RollDebuff(
                    Combat.StrongBlowDebuffRate,
                    twice ? damage * 2 : damage,
                    Rival
                );
                if (debuff == DebuffResult.Applied)
                    RivalWeakenTurns = WeakenDuration;
                if (twice)
                {
                    AddDamage(strikes, damage, true, critical, trigger: Trigger.DoubleBlow);
                    AddDamage(
                        strikes,
                        damage,
                        false,
                        critical,
                        debuff: debuff,
                        trigger: Trigger.DoubleBlowFinish
                    );
                    return;
                }
            }
            else if (move == Move.ShieldBash)
            {
                if (GuardTurns == 0)
                    GuardPercent = CombatStats.GuardPercent;
                GuardTurns = Math.Max(1, GuardTurns);
            }
            else if (move is Move.WeakPoint or Move.PoisonBlade)
            {
                debuff = RollDebuff(EffectRate(move), damage, Rival);
                if (debuff == DebuffResult.Applied)
                {
                    if (move == Move.WeakPoint)
                        BreakTurns = 3;
                    else
                        PoisonTurns = 5;
                }
            }
            if (move == Move.QuickAttack && damage > 1 && Rival > 1)
            {
                // One accuracy and critical roll for the pair. Keep a finishing
                // blow on the second cut so the full damage can be displayed.
                int first = Math.Min(Rival - 1, damage / 2);
                AddDamage(strikes, first, true, critical, skill);
                AddDamage(
                    strikes,
                    damage - first,
                    false,
                    critical,
                    skill,
                    trigger: Trigger.SecondHit
                );
            }
            else
                AddDamage(strikes, damage, heavy, critical, skill, debuff, trigger);
        }

        void Support(List<Strike> strikes, JobSkill skill)
        {
            int hp = 0,
                mp = 0;
            if (skill.Move == Move.Guard)
            {
                GuardTurns = 3;
                GuardPercent = 100 + skill.Power;
            }
            if (skill.Move == Move.Heal)
                hp = Math.Min(Player.MaxHp - Hero, Math.Max(1, Combat.Faith * skill.Power / 100));
            if (skill.Move == Move.Focus)
                mp = Math.Min(Player.MaxMp - Mana, Math.Max(1, Player.MaxMp * skill.Power / 100));
            strikes.Add(
                new Strike(false, true, Hero, 0, skill: skill, restoreHp: hp, restoreMp: mp)
            );
            Hero += hp;
            Mana += mp;
        }

        void EnemyTurn(List<Strike> strikes, bool heavy)
        {
            // Speed gives the opponent extra ordinary attacks. Only the first can be heavy.
            int count = rolls.Actions(Combat.Rival.Speed);
            for (int i = 0; i < count && Hero > 0 && Rival > 0; i++)
                EnemyAttack(strikes, heavy && i == 0);
            if (RivalWeakenTurns > 0)
                RivalWeakenTurns--;
        }

        void EnemyAttack(List<Strike> strikes, bool heavy)
        {
            int damage = rolls.Damage(
                Combat,
                true,
                heavy,
                out bool critical,
                defensePercent: GuardTurns > 0 ? GuardPercent : 100
            );
            damage = CombatStats.ApplyWeaken(damage, RivalWeakenTurns);
            bool parried = damage > 0 && Proc(JobAbility.Parry);
            bool dodged = damage > 0 && !parried && Proc(JobAbility.Dodge);
            if (parried || dodged)
            {
                damage = 0;
                critical = false;
            }
            var debuff = heavy
                ? RollDebuff(Combat.HeavyDebuffRate, damage, Hero)
                : DebuffResult.None;
            if (debuff == DebuffResult.Applied)
                HeroWeakenTurns = WeakenDuration;
            var counter = new Strike(
                true,
                heavy,
                Hero,
                damage,
                critical,
                debuff,
                parried,
                trigger: dodged ? Trigger.Dodge : Trigger.None
            );
            if (counter.Heavy)
                RivalMana -= EnemySkillCost;
            Hero = counter.After;
            strikes.Add(counter);
            if (Hero > 0 && damage > 0 && Proc(JobAbility.Counter))
                Attack(strikes, Move.Slash, null, Trigger.Counter);
        }

        void Recover(List<Strike> strikes)
        {
            int Gain(int missing, int max, int rate) =>
                missing > 0 && rate > 0 ? Math.Min(missing, rolls.Below(max * rate / 100 + 1)) : 0;
            int hp = Gain(Player.MaxHp - Hero, Player.MaxHp, Player.Effect(JobAbility.Regen));
            int mp = Gain(Player.MaxMp - Mana, Player.MaxMp, Player.PrayerRate);
            if (hp + mp == 0)
                return;
            strikes.Add(
                new Strike(
                    false,
                    false,
                    Hero,
                    0,
                    trigger: Trigger.Recovery,
                    restoreHp: hp,
                    restoreMp: mp
                )
            );
            Hero += hp;
            Mana += mp;
        }

        void ClearEffects()
        {
            HeroWeakenTurns = RivalWeakenTurns = GuardTurns = BreakTurns = PoisonTurns = 0;
        }
    }
}
