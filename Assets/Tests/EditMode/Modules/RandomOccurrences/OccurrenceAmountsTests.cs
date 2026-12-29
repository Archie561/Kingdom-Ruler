using NUnit.Framework;
using KingdomRuler.Modules.RandomOccurrences;
using KingdomRuler.Systems.Events;
using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Tests.EditMode.Modules.RandomOccurrences
{
    /// <summary>From shares to amounts: one occurrence has to fit the first day and the hundredth.</summary>
    [TestFixture]
    public sealed class OccurrenceAmountsTests
    {
        private const TradeResourceType  Wood     = TradeResourceType.Wood;
        private const CharacteristicType Medicine = CharacteristicType.Medicine;

        private KingdomLedger _ledger;

        [SetUp]
        public void SetUp() => _ledger = new KingdomLedger(new EventBus());

        [TestCase(0L,         100, 35L)]    // no income counts as one bakery
        [TestCase(34L,        100, 35L)]
        [TestCase(1_000L,     100, 1_000L)]
        [TestCase(1_000L,     -50, -500L)]
        [TestCase(1_000_000L, 25,  250_000L)]
        [TestCase(0L,         50,  18L)]    // 17.5
        [TestCase(0L,         1,   1L)]     // 0.35: never nothing
        [TestCase(0L,         -1,  -1L)]
        [TestCase(1_000L,     0,   0L)]
        public void Gold_IsAShareOfAnHourOfIncome(long goldPerHour, int percent, long expected)
        {
            _ledger.SetGoldPerHour(goldPerHour);

            Assert.AreEqual(expected, OccurrenceAmounts.Gold(percent, _ledger));
        }

        [Test]
        public void Gold_AtTheHighestIncome_DoesNotOverflow()
        {
            _ledger.SetGoldPerHour(KingdomLedger.MaxGold);

            Assert.AreEqual(KingdomLedger.MaxGold, OccurrenceAmounts.Gold(100, _ledger));
        }

        [TestCase(100,     10, 10)]
        [TestCase(150,     5,  8)]      // 7.5
        [TestCase(221_680, 10, 22_168)]
        [TestCase(100,     -5, -5)]
        public void Units_AreAShareOfTheWarehouse_HoweverFullItIs(int capacity, int percent, int expected)
        {
            _ledger.SetWarehouseCapacity(Wood, capacity);
            _ledger.AddTradeResource(Wood, 37);

            Assert.AreEqual(expected, OccurrenceAmounts.Units(new TradeResourceShare(Wood, percent), _ledger));
        }

        [Test]
        public void Points_AreAShareOfTheCurrentLevel()
        {
            Assert.AreEqual(8, OccurrenceAmounts.Points(new CharacteristicShare(Medicine, 8), _ledger), "Level 1 takes 100.");

            while (_ledger.GetCharacteristic(Medicine).Level < 5)
                _ledger.AddCharacteristicPoints(Medicine, _ledger.PointsRemainingForNextLevel(Medicine));
            _ledger.AddCharacteristicPoints(Medicine, 100);

            Assert.AreEqual(330, _ledger.PointsRequiredForLevel(5));
            Assert.AreEqual(26, OccurrenceAmounts.Points(new CharacteristicShare(Medicine, 8), _ledger), "26.4 of 330.");
        }

        [Test]
        public void ACost_HasEveryLine_AndAFreeOneIsEmpty()
        {
            var cost = OccurrenceAmounts.Cost(new OccurrenceCost
            {
                GoldPercent = 200, TradeResources = new[] { new TradeResourceShare(Wood, 10), new TradeResourceShare(TradeResourceType.Clay, 5) }
            }, _ledger);

            Assert.AreEqual(70, cost.Gold);
            Assert.AreEqual(10, cost.UnitsOf(Wood));
            Assert.AreEqual(5, cost.UnitsOf(TradeResourceType.Clay));
            Assert.IsTrue(OccurrenceAmounts.Cost(new OccurrenceCost(), _ledger).IsEmpty);
        }
    }
}
