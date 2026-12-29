using System;
using System.Collections.Generic;

namespace KingdomRuler.Modules.Trade
{
    /// <summary>The extra units a bonus adds to what an offer gives the player (GDD §7). Pure and static.</summary>
    public static class TradeBonus
    {
        /// <summary>
        /// <paramref name="offered"/> with the bonus added, in the same order. <paramref name="bonus"/> is in hundredths of a
        /// percent.
        /// </summary>
        /// <remarks>
        /// The extra units are worked out on the whole offer, halves up, and only then shared in proportion. Line by line,
        /// a small bonus on a small offer would always round to nothing.
        /// </remarks>
        public static IReadOnlyList<TradeAmount> Apply(IReadOnlyList<TradeAmount> offered, int bonus)
        {
            long total = 0;
            foreach (var amount in offered) total += amount.Units;

            int extra = (int)Math.Min(int.MaxValue, (total * bonus + 5_000) / 10_000);
            if (extra <= 0) return offered;

            var targets = new double[offered.Count];
            for (int i = 0; i < targets.Length; i++) targets[i] = (double)offered[i].Units * extra / total;
            var shares = TradeOfferAllocator.ApportionLargestRemainder(targets, extra);

            var result = new TradeAmount[offered.Count];
            for (int i = 0; i < result.Length; i++)
            {
                // A damaged save can hold an offer near the end of int, and the sum must not turn negative.
                long units = (long)offered[i].Units + shares[i];
                result[i] = new TradeAmount(offered[i].Resource, (int)Math.Min(int.MaxValue, units));
            }
            return result;
        }
    }
}
