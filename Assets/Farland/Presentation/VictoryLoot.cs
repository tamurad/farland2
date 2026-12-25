using Farland.Core;

namespace Farland.Presentation
{
    // Presentation only. Read the amounts unchanged and select the accompanying effects.
    public readonly struct VictoryLoot
    {
        public readonly int Gold,
            Jewels;
        public readonly bool Treasure;
        public readonly bool Jackpot,
            Blackout;

        public bool Burst => Treasure || Jewels > 0;
        public float Delay => Blackout ? .32f : 0;

        public VictoryLoot(Opponent foe, EncounterCard card)
            : this(
                foe.Gold,
                card?.jewels ?? 0,
                foe.Special && foe.Kind == Species.Mimic || card?.rush == "gold" && card.tier >= 2,
                card?.tier == 3
            ) { }

        public VictoryLoot(int gold, int jewels, bool treasure = false, bool blackout = false)
        {
            Gold = gold;
            Jewels = jewels;
            Treasure = Gold >= 100_000 || treasure;
            Blackout = blackout;
            Jackpot = Blackout || Gold >= 1_000_000 || Jewels >= 100;
        }
    }
}
