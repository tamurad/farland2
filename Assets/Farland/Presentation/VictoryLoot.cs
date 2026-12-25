using Farland.Core;

namespace Farland.Presentation
{
    // Presentation only. The inventory and settlement always use the unrounded rewards.
    public readonly struct VictoryLoot
    {
        public readonly int Gold,
            Jewels;
        public readonly bool Treasure;
        public readonly bool Jackpot,
            Blackout;

        public bool Burst => Treasure || Jewels > 0;
        public float Delay => Blackout ? .32f : 0;
        public bool Empty => Gold == 0 && Jewels == 0;

        public VictoryLoot(Opponent foe, EncounterCard card)
        {
            Gold = foe.Gold;
            Jewels = card?.jewels ?? 0;
            Treasure =
                Gold >= 100_000
                || foe.Special && foe.Kind == Species.Mimic
                || card?.rush == "gold" && card.tier >= 2;
            Blackout = card?.tier == 3;
            Jackpot = Blackout || Gold >= 1_000_000 || Jewels >= 100;
        }

        // Keep one or two significant figures. Never print the server's exact roll as a receipt.
        public static string GoldEstimate(int amount)
        {
            if (amount < 10)
                return "10 G未満";
            int unit = amount < 100 ? 5 : 10;
            while (amount / unit >= 100)
                unit *= 10;
            long rough = ((long)amount + unit / 2) / unit * unit;
            return rough >= 10_000 ? $"約{rough / 10000d:0.#}万 G" : $"約{rough:N0} G";
        }

        public static string JewelEstimate(int count)
        {
            if (count < 5)
                return "ジュエル 1〜4個";
            int step =
                count < 20 ? 5
                : count < 200 ? 10
                : 50;
            return $"ジュエル 約{((long)count + step / 2) / step * step:N0}個";
        }
    }
}
