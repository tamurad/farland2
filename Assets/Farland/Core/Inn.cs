using System;

namespace Farland.Core
{
    public static class Inn
    {
        // Match Farland's CalcInnCost, including single-precision rounding and the
        // flat fee for a small deficit even in a developed town.
        public static int Cost(int missingHp, int missingMp, int development)
        {
            if (missingHp < 0)
                throw new ArgumentOutOfRangeException(nameof(missingHp));
            if (missingMp < 0)
                throw new ArgumentOutOfRangeException(nameof(missingMp));
            if (development < 0 || development > 999)
                throw new ArgumentOutOfRangeException(nameof(development));
            int missing = checked(missingHp + missingMp);
            if (missing == 0)
                return 0;
            const int minimum = 5;
            if (missing <= 100)
                return minimum;
            float baseCost = (missing - 100) * .25f;
            // Round the whole factor once. Splitting the division and addition can
            // round twice on some runtimes at half-gold boundaries.
            float factor = (1000 + development) / 1000f;
            int price = Math.Max(
                minimum,
                (int)MathF.Round(baseCost * factor, MidpointRounding.ToEven)
            );
            int multiplier =
                development >= 700 ? 6
                : development >= 300 ? 3
                : 1;
            return checked(price * multiplier);
        }
    }
}
