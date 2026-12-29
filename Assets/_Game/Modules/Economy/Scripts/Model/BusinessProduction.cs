using System;
using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Modules.Economy
{
    /// <summary>
    /// How much a business type produces and stores for a number of units owned and the income bonus (GDD §8). Pure
    /// and static.
    /// </summary>
    /// <remarks>
    /// <para><b>This is the one place a production rate is computed.</b> Storage capacity, the per-hour
    /// read-out and the accrual rate all derive from <see cref="GoldPerHour"/>, so the income bonus is applied
    /// there and nowhere else.</para>
    ///
    /// <para>The bonus is in hundredths of a percent, as <c>ActiveBonuses</c> adds it up: 250 is 2.5%.</para>
    ///
    /// <para>Every result saturates at <see cref="KingdomLedger.MaxGold"/> rather than overflowing, so
    /// a mistuned asset degrades to a full-but-capped storage instead of a negative one.
    /// <c>EconomyContentTests</c> keeps the real content inside the ceiling.</para>
    /// </remarks>
    public static class BusinessProduction
    {
        /// <summary>
        /// Whole gold per hour from <paramref name="unitsOwned"/> units: <i>n</i> × the base rate, and the bonus on all of
        /// it together, rounded down.
        /// </summary>
        public static long GoldPerHour(BusinessDefinition business, int unitsOwned, int incomeBonus)
        {
            if (business == null || unitsOwned <= 0) return 0;

            long rate = SaturatingMultiply(Math.Max(1L, business.GoldPerHour), unitsOwned);

            // decimal: exact, and the product leaves long near the gold ceiling. The cast drops the fraction.
            return (long)Math.Min(KingdomLedger.MaxGold, rate * (10_000m + incomeBonus) / 10_000m);
        }

        /// <summary>Gold the storage holds when full: <see cref="StorageHours"/> of production.</summary>
        public static long StorageCapacity(BusinessDefinition business, int unitsOwned, int incomeBonus, EconomyConfig config) =>
            SaturatingMultiply(GoldPerHour(business, unitsOwned, incomeBonus), StorageHours(config));

        /// <summary>The time an empty storage takes to fill, at any number of units — the accrual period.</summary>
        public static TimeSpan StoragePeriod(EconomyConfig config) => TimeSpan.FromHours(StorageHours(config));

        private static int StorageHours(EconomyConfig config) => Math.Max(1, config.StorageHours);

        /// <summary>a × b for non-negative values, capped at the gold ceiling.</summary>
        private static long SaturatingMultiply(long a, long b)
        {
            if (a <= 0 || b <= 0) return 0;
            return a > KingdomLedger.MaxGold / b ? KingdomLedger.MaxGold : a * b;
        }
    }
}
