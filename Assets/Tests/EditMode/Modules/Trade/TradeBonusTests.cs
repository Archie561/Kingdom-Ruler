using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using KingdomRuler.Modules.Trade;
using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Tests.EditMode.Modules.Trade
{
    /// <summary>Bonuses are in hundredths of a percent: 200 is 2%.</summary>
    [TestFixture]
    public sealed class TradeBonusTests
    {
        [TestCase(200,   new[] { 30, 14 },     new[] { 31, 14 })]       // 0.88 of a unit: one, for the larger line
        [TestCase(200,   new[] { 15, 10 },     new[] { 16, 10 })]       // exactly half a unit counts as one
        [TestCase(200,   new[] { 14, 10 },     new[] { 14, 10 })]       // 0.48: nothing
        [TestCase(300,   new[] { 40, 30, 30 }, new[] { 41, 31, 31 })]
        [TestCase(300,   new[] { 700, 300 },   new[] { 721, 309 })]
        [TestCase(1_000, new[] { 25, 24, 1 },  new[] { 28, 26, 1 })]    // 5 units: 2.5, 2.4 and 0.1
        [TestCase(0,     new[] { 700, 300 },   new[] { 700, 300 })]
        public void TheExtraUnits_AreAShareOfTheWholeOffer_SharedInProportion(int bonus, int[] offered, int[] expected)
        {
            var result = TradeBonus.Apply(Amounts(offered), bonus);

            CollectionAssert.AreEqual(expected, result.Select(a => a.Units));
            CollectionAssert.AreEqual(Amounts(offered).Select(a => a.Resource), result.Select(a => a.Resource), "The order stays.");
        }

        [Test]
        public void EveryExtraUnit_IsGivenOut_AndNoLineShrinks()
        {
            var rng = new System.Random(42);
            for (int i = 0; i < 2_000; i++)
            {
                var offered = Enumerable.Range(0, rng.Next(1, 4)).Select(_ => rng.Next(1, 100_000)).ToArray();
                int bonus   = rng.Next(0, 5_000);
                var result  = TradeBonus.Apply(Amounts(offered), bonus).Select(a => a.Units).ToArray();

                Assert.AreEqual((offered.Sum(u => (long)u) * bonus + 5_000) / 10_000, result.Sum(u => (long)u) - offered.Sum(u => (long)u));
                for (int line = 0; line < offered.Length; line++) Assert.GreaterOrEqual(result[line], offered[line]);
            }
        }

        [Test]
        public void ADamagedOffer_NearTheEndOfInt_StaysPositive()
        {
            var result = TradeBonus.Apply(Amounts(int.MaxValue, int.MaxValue), 300);

            Assert.That(result.Select(a => a.Units), Is.All.EqualTo(int.MaxValue));
        }

        private static List<TradeAmount> Amounts(params int[] units) =>
            units.Select((u, i) => new TradeAmount((TradeResourceType)i, u)).ToList();
    }
}
