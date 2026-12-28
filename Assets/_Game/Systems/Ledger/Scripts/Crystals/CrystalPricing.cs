using System;

namespace KingdomRuler.Systems.Ledger
{
    /// <summary>
    /// What missing resources cost in crystals (<c>GDD.md</c> §12). Every price is rounded up and is at
    /// least 1; nothing missing costs nothing.
    /// </summary>
    /// <remarks>
    /// <para><b>Only <see cref="KingdomLedger"/> reads it.</b> Several screens sell the same thing, and it
    /// must cost the same on each of them (<c>ARCHITECTURE.md</c> §4.3).</para>
    ///
    /// <para><b>Each price is a power below 1</b>, so it rises with the amount, but slower than the amount
    /// does: late prices stay reasonable, and buying in parts is never cheaper than buying at once. The two
    /// powers differ because a warehouse grows far more over the game than a characteristic level. The
    /// reasoning and the simulation behind the numbers are in <c>docs/plans/crystal-prices-plan.md</c>.</para>
    ///
    /// <para>Constants rather than an asset, like <see cref="CharacteristicLevelingCurve"/>: they are rules
    /// of the Ledger, so retuning is a code change.</para>
    /// </remarks>
    public static class CrystalPricing
    {
        /// <summary>Crystals for 100 characteristic points, which is the whole first level.</summary>
        public const double PointsBase  = 10;
        public const double PointsPower = 0.7;

        /// <summary>Crystals for 100 units of a trade resource, which is a full warehouse at the start.</summary>
        public const double TradeResourcesBase  = 5;
        public const double TradeResourcesPower = 0.4;

        /// <summary>Crystals for one hour of the lowest income, <see cref="MinGoldPerHour"/>.</summary>
        public const double GoldBase  = 2;
        public const double GoldPower = 0.7;

        /// <summary>
        /// How much dearer an hour gets as the income grows. Bought gold buys businesses, which raise the income
        /// and shorten the next wait. At one price for every hour, crystals would go several times further in
        /// Economy than in Laws or Trade.
        /// </summary>
        public const double GoldIncomePower = 0.25;

        /// <summary>
        /// The lowest income gold is priced by: one unit of the cheapest business, which
        /// <c>EconomyContentTests</c> checks. A new player earns nothing, and their gold would otherwise have no
        /// price at all.
        /// </summary>
        public const long MinGoldPerHour = 35;

        public static int Points(int points) => (int)Price(PointsBase, points / 100.0, PointsPower);

        public static int TradeResources(int units) => (int)Price(TradeResourcesBase, units / 100.0, TradeResourcesPower);

        /// <summary>
        /// Gold is priced by the hours it takes to earn, not by its amount: priced by amount, a small shortage
        /// late in the game would cost a fortune. An hour costs more at a higher income, but the same gold still
        /// gets cheaper as the income grows.
        /// </summary>
        /// <returns>A <c>long</c>: a large amount at a low income can cost more crystals than an <c>int</c> holds.</returns>
        public static long Gold(long gold, long goldPerHour)
        {
            double income   = Math.Max(goldPerHour, MinGoldPerHour);
            double hourBase = GoldBase * Math.Pow(income / MinGoldPerHour, GoldIncomePower);
            return Price(hourBase, gold / income, GoldPower);
        }

        private static long Price(double basePrice, double amount, double power)
        {
            if (amount <= 0) return 0;

            // Math.Pow can land a hair above a whole number (100,000^0.4 gives 100.00000000000003), and
            // rounding that up would charge one crystal too many.
            double price = basePrice * Math.Pow(amount, power) * (1 - 1e-12);
            return Math.Max(1L, (long)Math.Ceiling(price));
        }
    }
}
