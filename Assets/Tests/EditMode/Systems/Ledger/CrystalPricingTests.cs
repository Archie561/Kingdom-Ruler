using System;
using NUnit.Framework;
using KingdomRuler.Systems.Events;
using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Tests.EditMode.Systems.Ledger
{
    /// <summary>The GDD §12 prices, and what must hold for any numbers in them.</summary>
    [TestFixture]
    public sealed class CrystalPricingTests
    {
        // ── The prices ────────────────────────────────────────────────────────────

        // What finishing a whole level costs, at levels 1, 5, 10, 15 and 20.
        [TestCase(100,    10)]
        [TestCase(330,    24)]
        [TestCase(1_490,  67)]
        [TestCase(6_680,  190)]
        [TestCase(29_950, 542)]
        [TestCase(1, 1)]
        public void Points_FollowTheGddPrice(int points, int crystals)
        {
            Assert.AreEqual(crystals, CrystalPricing.Points(points));
        }

        // A full warehouse at levels 1, 5, 10, 15 and 20.
        [TestCase(100,     5)]
        [TestCase(510,     10)]
        [TestCase(3_840,   22)]
        [TestCase(29_190,  49)]
        [TestCase(221_680, 109)]
        [TestCase(1, 1)]
        public void TradeResources_FollowTheGddPrice(int units, int crystals)
        {
            Assert.AreEqual(crystals, CrystalPricing.TradeResources(units));
        }

        [TestCase(1_000,      1_000,     5)]    // one hour
        [TestCase(24_000,     1_000,     43)]   // a day
        [TestCase(1_500,      35,        28)]   // a tavern, owning one bakery
        [TestCase(250_000,    30_000,    48)]   // a market, owning ten tailors
        [TestCase(40_000_000, 2_000_000, 252)]  // a bank, owning ten jewellers
        [TestCase(1,          2_000_000, 1)]
        public void Gold_IsPricedByTheHoursItTakesToEarn(long gold, long goldPerHour, long crystals)
        {
            Assert.AreEqual(crystals, CrystalPricing.Gold(gold, goldPerHour));
        }

        [Test]
        public void Gold_WithLittleOrNoIncome_IsPricedByTheLowestOne()
        {
            long expected = CrystalPricing.Gold(1_500, CrystalPricing.MinGoldPerHour);

            Assert.AreEqual(expected, CrystalPricing.Gold(1_500, 0));
            Assert.AreEqual(expected, CrystalPricing.Gold(1_500, 1));
        }

        /// <summary>A day of income must not cost the same all game, or crystals go too far in Economy. The same gold still gets cheaper.</summary>
        [Test]
        public void Gold_AsTheIncomeGrows_ADayOfItCostsMore_AndTheSameAmountNeverDoes()
        {
            for (long income = CrystalPricing.MinGoldPerHour; income < 100_000_000; income *= 2)
            {
                Assert.Greater(CrystalPricing.Gold(income * 2 * 24, income * 2), CrystalPricing.Gold(income * 24, income), $"A day at {income * 2}.");
                Assert.LessOrEqual(CrystalPricing.Gold(1_000_000, income * 2), CrystalPricing.Gold(1_000_000, income), $"A million at {income * 2}.");
            }
        }

        /// <summary>100,000^0.4 is exactly 100, but comes out of the power a hair above it.</summary>
        [Test]
        public void AWholePrice_IsNotRoundedUpAnother()
        {
            Assert.AreEqual(500, CrystalPricing.TradeResources(10_000_000));
        }

        // ── What must always hold ─────────────────────────────────────────────────

        [TestCase(0)]
        [TestCase(-5)]
        public void NothingMissing_CostsNothing(int amount)
        {
            Assert.AreEqual(0, CrystalPricing.Points(amount));
            Assert.AreEqual(0, CrystalPricing.TradeResources(amount));
            Assert.AreEqual(0, CrystalPricing.Gold(amount, 1_000));
        }

        [Test]
        public void ABiggerAmount_NeverCostsLess()
        {
            AssertForEveryPrice((price, name) =>
            {
                for (int amount = 1; amount < 5_000; amount++)
                    Assert.GreaterOrEqual(price(amount + 1), price(amount), $"{name}: {amount} + 1");
            });
        }

        [Test]
        public void BuyingInTwoParts_IsNeverCheaperThanAtOnce()
        {
            AssertForEveryPrice((price, name) =>
            {
                for (int total = 2; total < 100_000; total = total * 3 / 2 + 1)
                    for (int part = 1; part < total; part += Math.Max(1, total / 20))
                        Assert.GreaterOrEqual(price(part) + price(total - part), price(total), $"{name}: {part} of {total}");
            });
        }

        [Test]
        public void TheLargestAmounts_DoNotOverflow()
        {
            Assert.Greater(CrystalPricing.Points(int.MaxValue), CrystalPricing.Points(int.MaxValue / 2));
            Assert.Greater(CrystalPricing.TradeResources(int.MaxValue), CrystalPricing.TradeResources(int.MaxValue / 2));
            Assert.Greater(CrystalPricing.Gold(long.MaxValue, 0), CrystalPricing.Gold(long.MaxValue / 2, 0));
        }

        // ── Asking the Ledger ─────────────────────────────────────────────────────

        [Test]
        public void TheLedger_PricesPointsAndTradeResources()
        {
            var ledger = new KingdomLedger(new EventBus());

            Assert.AreEqual(67, ledger.CrystalPriceOfPoints(1_490));
            Assert.AreEqual(22, ledger.CrystalPriceOfTradeResources(3_840));
        }

        [Test]
        public void TheLedger_PricesGoldByTheIncomeItHolds()
        {
            var ledger = new KingdomLedger(new EventBus());
            long asANewPlayer = ledger.CrystalPriceOfGold(24_000);

            ledger.SetGoldPerHour(1_000);

            Assert.AreEqual(43, ledger.CrystalPriceOfGold(24_000));
            Assert.Greater(asANewPlayer, 43, "The same gold is worth more to a player who earns less.");
        }

        /// <summary>Asking for a price is a question; it must not move anything.</summary>
        [Test]
        public void AskingForAPrice_ChangesNothing()
        {
            var ledger = new KingdomLedger(new EventBus());
            ledger.AddCrystals(50);
            ledger.AddGold(10);

            ledger.CrystalPriceOfGold(1_000);
            ledger.CrystalPriceOfPoints(100);
            ledger.CrystalPriceOfTradeResources(100);

            Assert.AreEqual(50, ledger.Crystals);
            Assert.AreEqual(10, ledger.Gold);
        }

        private static void AssertForEveryPrice(Action<Func<int, long>, string> check)
        {
            check(amount => CrystalPricing.Points(amount),         "points");
            check(amount => CrystalPricing.TradeResources(amount), "trade resources");
            check(amount => CrystalPricing.Gold(amount, 100),      "gold");
        }
    }
}
