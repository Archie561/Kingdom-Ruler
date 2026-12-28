using NUnit.Framework;
using KingdomRuler.Modules.Economy;
using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Tests.EditMode.Modules.Economy
{
    /// <summary>The growing price of a unit (GDD §8), and where it ends.</summary>
    [TestFixture]
    public sealed class BusinessPricingTests
    {
        private const float Growth = 1.12f;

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

        [Test]
        public void UnitPrice_EndsWhereAUnitCostsMoreThanAnyoneCanHold()
        {
            Assert.LessOrEqual(BusinessPricing.UnitPrice(100, Growth, 264), KingdomLedger.MaxGold, "The 265th bakery is the last one.");
            Assert.AreEqual(BusinessPricing.Unbuyable, BusinessPricing.UnitPrice(100, Growth, 265));
        }
    }
}
