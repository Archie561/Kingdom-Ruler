using NUnit.Framework;
using KingdomRuler.Modules.Economy;
using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Tests.EditMode.Modules.Economy
{
    /// <summary>Growing prices, "Max", and the crystal top-up's ceil rule (GDD §8) — without overflow anywhere.</summary>
    [TestFixture]
    public sealed class BusinessPricingTests
    {
        private const float Growth = 1.12f;

        // ── One unit ──────────────────────────────────────────────────────────────

        [TestCase(100L,        0,  100L)]
        [TestCase(100L,        1,  112L)]
        [TestCase(100L,        2,  125L)]
        [TestCase(100L,        9,  277L)]
        [TestCase(100L,        19, 861L)]
        [TestCase(40_000_000L, 1,  44_800_000L)]
        public void UnitPrice_GrowsWithTheUnitsOwned(long firstPrice, int owned, long expected)
        {
            // A float coefficient is not exactly 1.12, which shows only in the last digits of a large price.
            Assert.AreEqual(expected, BusinessPricing.UnitPrice(firstPrice, Growth, owned), expected * 1e-6 + 0.5);
        }

        [Test]
        public void UnitPrice_NeverFalls_AndEndsAsUnbuyable()
        {
            long previous = 0;
            for (int owned = 0; owned < 1_000; owned++)
            {
                long price = BusinessPricing.UnitPrice(1, 1.01f, owned);
                Assert.GreaterOrEqual(price, previous, $"Unit {owned + 1}.");
                previous = price;
            }

            Assert.AreEqual(BusinessPricing.Unbuyable, BusinessPricing.UnitPrice(100, Growth, int.MaxValue));
        }

        // ── Several units ─────────────────────────────────────────────────────────

        /// <summary>No button may be a better deal than another, so ten cost what ten single ones do.</summary>
        [TestCase(0)]
        [TestCase(7)]
        [TestCase(120)]
        public void PriceOf_IsTheSumOfTheSingleUnits(int owned)
        {
            long singles = 0;
            for (int i = 0; i < 10; i++) singles += BusinessPricing.UnitPrice(1_500, Growth, owned + i);

            Assert.AreEqual(singles, BusinessPricing.PriceOf(1_500, Growth, owned, 10));
        }

        [Test]
        public void PriceOf_NothingCostsNothing_AndNeverOverflows()
        {
            Assert.AreEqual(0, BusinessPricing.PriceOf(100, Growth, 0, 0));
            Assert.AreEqual(0, BusinessPricing.PriceOf(100, Growth, 0, -5));
            Assert.AreEqual(BusinessPricing.Unbuyable, BusinessPricing.PriceOf(100, Growth, 0, 1_000_000), "It runs into an unbuyable unit.");
            Assert.AreEqual(BusinessPricing.Unbuyable, BusinessPricing.PriceOf(KingdomLedger.MaxGold, 1f, 0, 1_000_000));
        }

        [TestCase(99L,    0)]
        [TestCase(100L,   1)]
        [TestCase(211L,   1)]
        [TestCase(212L,   2)]    // 100 + 112
        [TestCase(10_000L, 22)]
        public void AffordableCount_IsWhatTheGoldPaysFor(long gold, int expected)
        {
            int count = BusinessPricing.AffordableCount(gold, 100, Growth, 0, 1_000);

            Assert.AreEqual(expected, count);
            Assert.LessOrEqual(BusinessPricing.PriceOf(100, Growth, 0, count), gold);
            Assert.Greater(BusinessPricing.PriceOf(100, Growth, 0, count + 1), gold, "Max leaves too little for one more.");
        }

        [TestCase(7,  7)]
        [TestCase(0,  0)]
        [TestCase(-1, 0)]
        public void AffordableCount_StaysWithinTheRoom(int room, int expected)
        {
            Assert.AreEqual(expected, BusinessPricing.AffordableCount(1_000_000, 100, Growth, 0, room));
        }

        // ── The end of a type ─────────────────────────────────────────────────────

        [TestCase(0)]
        [TestCase(100)]
        public void BuyableCount_EndsWhereAUnitCostsMoreThanAnyoneCanHold(int owned)
        {
            int count = BusinessPricing.BuyableCount(100, Growth, owned, 1_000_000);

            Assert.AreEqual(265, owned + count, "The 265th bakery is the last one under the gold ceiling.");
            Assert.LessOrEqual(BusinessPricing.UnitPrice(100, Growth, owned + count - 1), KingdomLedger.MaxGold);
            Assert.AreEqual(BusinessPricing.Unbuyable, BusinessPricing.UnitPrice(100, Growth, owned + count));
        }

        [Test]
        public void BuyableCount_StaysWithinTheRoom_AndIsZeroPastTheEnd()
        {
            Assert.AreEqual(5, BusinessPricing.BuyableCount(100, Growth, 0, 5));
            Assert.AreEqual(0, BusinessPricing.BuyableCount(100, Growth, 0, 0));
            Assert.AreEqual(0, BusinessPricing.BuyableCount(100, Growth, 581, 1_000));
        }

        // ── Crystals ──────────────────────────────────────────────────────────────

        [TestCase(360L, 4L)]    // GDD §8 / plan §5: ×10 bakeries (1,000) holding 640
        [TestCase(60L,  1L)]    // Max holding 40 offers one bakery
        [TestCase(200L, 2L)]    // an exact multiple rounds nowhere
        [TestCase(1L,   1L)]    // at least one crystal
        [TestCase(101L, 2L)]
        public void CrystalsToCover_IsCeilOfTheShortfall_AtLeastOne(long missing, long expected)
        {
            Assert.AreEqual(expected, BusinessPricing.CrystalsToCover(missing, 100));
        }

        [Test]
        public void CrystalsToCover_NothingMissing_IsZero_AndAHugeShortfallDoesNotOverflow()
        {
            Assert.AreEqual(0, BusinessPricing.CrystalsToCover(0, 100));
            Assert.AreEqual(0, BusinessPricing.CrystalsToCover(-50, 100));
            Assert.AreEqual(long.MaxValue / 100 + 1, BusinessPricing.CrystalsToCover(long.MaxValue, 100));
        }

        [Test]
        public void CrystalsToCover_ANonPositiveRate_CountsOneGoldPerCrystal()
        {
            Assert.AreEqual(250, BusinessPricing.CrystalsToCover(250, 0));
        }
    }
}
