using System;
using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Modules.Economy
{
    /// <summary>
    /// What a unit costs in gold (GDD §8). Pure and static; <see cref="EconomyManager"/> charges what this returns.
    /// </summary>
    /// <remarks>
    /// <para><b>Each further unit costs more</b>: <c>first price × growth^owned</c>, rounded to whole gold.</para>
    ///
    /// <para><b>A unit dearer than the most gold a player can hold cannot be bought</b>, because nobody could
    /// ever pay for it. That is what ends the purchases of a type.</para>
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
    }
}
