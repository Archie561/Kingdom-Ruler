using System;
using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Modules.Economy
{
    /// <summary>
    /// What units cost in gold, and how many the player can afford (GDD §8). Pure and static;
    /// <see cref="EconomyManager"/> charges what these return.
    /// </summary>
    /// <remarks>
    /// <para><b>Each further unit costs more</b>: <c>first price × growth^owned</c>, rounded to whole gold.
    /// Several units cost exactly the sum of the single ones, so no button is a better deal than another.</para>
    ///
    /// <para><b>A unit dearer than the most gold a player can hold cannot be bought</b>, because nobody could
    /// ever pay for it. That is what ends the purchases of a type, long before the units ceiling, and it keeps
    /// every price far inside <c>long</c>.</para>
    /// </remarks>
    public static class BusinessPricing
    {
        /// <summary>The price of a unit that cannot be bought: more than anyone can hold.</summary>
        public const long Unbuyable = long.MaxValue;

        /// <summary>The price of the next unit when <paramref name="owned"/> are owned already.</summary>
        public static long UnitPrice(long firstPrice, float growth, int owned)
        {
            double price = Math.Max(1L, firstPrice) * Math.Pow(Math.Max(1f, growth), Math.Max(0, owned));
            return price > KingdomLedger.MaxGold ? Unbuyable : (long)Math.Round(price);
        }

        /// <summary>The next <paramref name="count"/> units together. <see cref="Unbuyable"/> when one of them is.</summary>
        public static long PriceOf(long firstPrice, float growth, int owned, int count)
        {
            long total = 0;
            for (int i = 0; i < count; i++)
            {
                long price = UnitPrice(firstPrice, growth, owned + i);
                if (price > Unbuyable - total) return Unbuyable;
                total += price;
            }
            return total;
        }

        /// <summary>How many of the next units <paramref name="gold"/> pays for, at most <paramref name="room"/>.</summary>
        public static int AffordableCount(long gold, long firstPrice, float growth, int owned, int room)
        {
            int count = 0;
            while (count < room)
            {
                long price = UnitPrice(firstPrice, growth, owned + count);
                if (price > gold) break;
                gold -= price;
                count++;
            }
            return count;
        }

        /// <summary>How many more units have a price at all, at most <paramref name="room"/>.</summary>
        public static int BuyableCount(long firstPrice, float growth, int owned, int room)
        {
            // Prices only rise, so the first unbuyable unit can be searched for by halves.
            int low = 0, high = Math.Max(0, room);
            while (low < high)
            {
                int middle = low + (high - low) / 2;
                if (UnitPrice(firstPrice, growth, owned + middle) == Unbuyable) high = middle;
                else                                                           low  = middle + 1;
            }
            return low;
        }
    }
}
