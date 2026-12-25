using System;

namespace Farland.Core
{
    // Effective attributes for either side. Current HP and MP belong to the duel.
    public readonly struct UnitStats
    {
        public readonly int MaxHp,
            MaxMp,
            Attack,
            Defense,
            Speed,
            Intelligence,
            Faith,
            Mystery;

        public UnitStats(
            int hp,
            int mp,
            int attack,
            int defense,
            int speed,
            int intelligence,
            int faith,
            int mystery
        )
        {
            if (hp < 1 || mp < 0 || attack < 0 || defense < 0 || intelligence < 0 || faith < 0)
                throw new ArgumentOutOfRangeException(nameof(UnitStats));
            if (speed < 1)
                throw new ArgumentOutOfRangeException(nameof(speed));
            if (mystery < 0)
                throw new ArgumentOutOfRangeException(nameof(mystery));
            MaxHp = hp;
            MaxMp = mp;
            Attack = attack;
            Defense = defense;
            Speed = speed;
            Intelligence = intelligence;
            Faith = faith;
            Mystery = mystery;
        }
    }

    public readonly struct CombatStats
    {
        public const int DefaultRivalSpeed = 12;
        public const int DefaultRivalMystery = 10;
        public const int StrikeBasePercent = 130;
        internal const int SpellPercent = 190;
        public const int WeakenBaseRate = 30;
        public const int WeakenPercent = 20;
        public const int GuardPercent = 120;
        public const int BreakPercent = 80;

        // However heavy the equipment, speed never drops below this.
        public const int SpeedFloor = 10;
        public const int SpeedPerAction = 80;
        public readonly Loadout Equipment;
        public readonly Element RivalElement;
        public readonly WeaponProfile Profile;
        public readonly UnitStats Hero,
            Rival;
        public int Attack => Hero.Attack;
        public int Defense => Hero.Defense;
        public int Faith => Hero.Faith;
        public int Speed => Hero.Speed;
        public int RivalSpeed => Rival.Speed;
        public int RivalMystery => Rival.Mystery;
        public readonly int BaseAttack,
            AttackBonus,
            StrongBlowDebuffRate,
            HeavyDebuffRate;
        internal readonly float HeroMiss,
            RivalMiss,
            Outgoing,
            Incoming;
        internal readonly float HeroSkillPower,
            RivalSkillPower;
        public readonly bool RivalCasts;

        // The percentage the town's element applies to the hero's attack and defense.
        public readonly int Terrain;

        // The most times the hero may act in one turn.
        public int MostActions => 1 + Hero.Speed / SpeedPerAction;
        public int HitRate => (int)MathF.Round((1 - HeroMiss) * 100);
        public int DodgeRate => (int)MathF.Round(RivalMiss * 100);
        public readonly int CriticalRate;
        public int CriticalDamage => Profile.CriticalDamage;
        public int SkillMultiplier => Profile.SkillMultiplier;
        public float StrikePercent => StrikeBasePercent * Profile.SkillMultiplier / 100f;

        public CombatStats(
            PlayerStats player,
            Loadout equipment,
            Element rivalElement,
            int rivalSpeed = DefaultRivalSpeed,
            int rivalMystery = DefaultRivalMystery
        )
            : this(player, equipment, Opponent.Pursuer(rivalElement, rivalSpeed, rivalMystery)) { }

        public CombatStats(
            PlayerStats player,
            Loadout equipment,
            Opponent foe,
            Element? currentElement = null,
            int terrain = 100
        )
        {
            if (foe == null)
                throw new ArgumentNullException(nameof(foe));
            Equipment = equipment;
            Terrain = terrain;
            RivalElement = currentElement ?? foe.Element;
            Rival = foe.Stats;
            var weapon = equipment.Weapon;
            var charm = equipment.Accessory;
            int Bonus(AccessoryEffect effect) =>
                charm?.Bonus == effect ? charm.PowerFor(player.PersonalElement) : 0;
            Profile = WeaponProfile.For(weapon.Kind);
            CriticalRate = Math.Min(
                100,
                Profile.CriticalRate + (foe.Mechanic == "critical" ? foe.Intensity : 0)
            );
            BaseAttack = weapon.Kind == WeaponKind.Staff ? player.Intelligence : player.Attack;
            AttackBonus = Bonus(AccessoryEffect.Attack);
            Hero = new UnitStats(
                player.MaxHp,
                player.MaxMp,
                OnTerrain(
                    BaseAttack + weapon.PowerFor(player.PersonalElement) + AttackBonus
                ),
                OnTerrain(
                    player.Defense
                        + (equipment.Armor?.PowerFor(player.PersonalElement) ?? 0)
                        + Bonus(AccessoryEffect.Defense)
                ),
                Math.Max(SpeedFloor, player.Speed - equipment.Weight),
                player.Intelligence,
                player.Faith + Bonus(AccessoryEffect.Faith),
                player.Mystery
            );
            int OnTerrain(int value) =>
                (int)MathF.Round(value * (terrain / 100f), MidpointRounding.ToEven);
            int lead = Hero.Speed - Rival.Speed;
            HeroMiss = MissChance(lead, Profile.HitRate - 90 + Bonus(AccessoryEffect.Accuracy));
            RivalMiss = MissChance(-lead, 0);
            Outgoing = Affinity(equipment.AttackElement, RivalElement) / 100f;
            Incoming = Affinity(RivalElement, equipment.DefenseElement) / 100f;
            // Strong Blow is a physical technique for all five weapon families.
            HeroSkillPower = StrikeBasePercent * Profile.SkillMultiplier / 10000f;
            RivalCasts = foe.Casts;
            RivalSkillPower =
                foe.Casts ? SpellPercent / 100f
                : foe.Kind == Species.Pursuer ? 1.8f
                : 1.5f;
            StrongBlowDebuffRate = DebuffRate(WeakenBaseRate, Hero.Mystery, Rival.Mystery);
            HeavyDebuffRate = DebuffRate(WeakenBaseRate, Rival.Mystery, Hero.Mystery);
        }

        // Farland's asymmetric speed curve. Equipment modifies the result in percentage points.
        static float MissChance(int lead, int accuracy)
        {
            float scale = lead > 0 ? .07f : .20f;
            double width = lead > 0 ? 120 : 180;
            float miss = Math.Clamp(.10f - scale * (float)Math.Tanh(lead / width), .05f, .30f);
            return Math.Clamp(miss - accuracy / 100f, .05f, .40f);
        }

        // The same rule applies in both directions. One point of Mystery offsets one point on the other side.
        public static int DebuffRate(int baseRate, int attackerMystery, int defenderMystery) =>
            (int)Math.Clamp((long)baseRate + attackerMystery - defenderMystery, 0, 90);

        public static int ApplyWeaken(int damage, int turns) =>
            turns > 0 && damage > 0 ? Scale(damage, 100 - WeakenPercent) : damage;

        // A defense change is truncated before it is added, so 17 lowered by 20% is 14.
        public static int Shift(int defense, int percent) =>
            defense + defense * (percent - 100) / 100;

        // Fighting where your own element is at home gives +5% attack and defense. A place
        // whose element beats yours costs 10%.
        public static int TerrainPercent(Element personal, Element land) =>
            personal == Element.Neutral || land == Element.Neutral ? 100
            : personal == land ? 105
            : Affinity(land, personal) > 100 ? 90
            : 100;

        static int Scale(int value, int percent) => Math.Max(1, (value * percent + 50) / 100);

        // Percentages match Farland's AttributeRoster.
        public static int Affinity(Element attack, Element defense) =>
            (attack, defense) switch
            {
                (Element.Water, Element.Fire) => 120,
                (Element.Fire, Element.Wind) => 120,
                (Element.Wind, Element.Water) => 120,
                (Element.Dark, Element.Light) => 120,
                (Element.Light, Element.Dark) => 120,
                (Element.Fire, Element.Water) => 80,
                (Element.Wind, Element.Fire) => 80,
                (Element.Water, Element.Wind) => 80,
                _ => 100,
            };
    }
}
