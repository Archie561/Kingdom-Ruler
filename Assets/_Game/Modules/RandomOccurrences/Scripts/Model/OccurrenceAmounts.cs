using System;
using System.Linq;
using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Modules.RandomOccurrences
{
    /// <summary>
    /// From the shares on an asset to whole gold, units and points for this player (GDD §10). Pure and static: it reads the
    /// Ledger and changes nothing.
    /// </summary>
    /// <remarks>
    /// Rounded to the nearest whole, and never to nothing: a cost of 0 would make an option free, and an effect of 0 would
    /// make a letter say something that did not happen. A minus stays a minus.
    /// </remarks>
    public static class OccurrenceAmounts
    {
        /// <summary>
        /// A share of one hour of income. A player with almost none is counted as owning one bakery, as for crystal prices
        /// (GDD §12).
        /// </summary>
        public static long Gold(int percent, KingdomLedger ledger) =>
            Share(Math.Max(ledger.GoldPerHour, CrystalPricing.MinGoldPerHour), percent);

        /// <summary>A share of what the warehouse holds when full.</summary>
        public static int Units(TradeResourceShare share, KingdomLedger ledger) =>
            (int)Share(ledger.GetTradeResource(share.Type).Capacity, share.Percent);

        /// <summary>A share of all the points the current level takes, however many are there already.</summary>
        public static int Points(CharacteristicShare share, KingdomLedger ledger) =>
            (int)Share(ledger.PointsRequiredForLevel(ledger.GetCharacteristic(share.Type).Level), share.Percent);

        /// <summary>What an option costs this player now, in the form the Ledger checks and takes as a whole.</summary>
        public static ResourceCost Cost(OccurrenceCost cost, KingdomLedger ledger) =>
            new(Gold(cost.GoldPercent, ledger),
                cost.TradeResources.Select(share => new TradeResourceUnits(share.Type, Units(share, ledger))).ToArray());

        private static long Share(long whole, int percent)
        {
            if (percent == 0) return 0;

            long amount = Math.Max(1L, (whole * Math.Abs((long)percent) + 50) / 100);
            return percent > 0 ? amount : -amount;
        }
    }
}
