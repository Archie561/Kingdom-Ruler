using System;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using KingdomRuler.Systems.Bonuses;

namespace KingdomRuler.Tests.EditMode.Systems.Bonuses
{
    [TestFixture]
    public sealed class ActiveBonusesTests
    {
        private const BonusType Income = BonusType.EconomyIncome;
        private const BonusType Trade  = BonusType.TradeReceived;

        private ActiveBonuses   _bonuses;
        private List<BonusType> _announced;

        [SetUp]
        public void SetUp()
        {
            _bonuses   = new ActiveBonuses();
            _announced = new List<BonusType>();
            _bonuses.Changed += _announced.Add;
        }

        [Test]
        public void WithNothingReported_EveryTotalIsZero()
        {
            foreach (BonusType type in Enum.GetValues(typeof(BonusType))) Assert.AreEqual(0, _bonuses.TotalOf(type));
        }

        [Test]
        public void TheSameKind_AddsUpAcrossSources_AndKindsStayApart()
        {
            _bonuses.Set("valley", Income, 200);
            _bonuses.Set("islands", Income, 300);
            _bonuses.Set("mountains", Trade, 50);

            Assert.AreEqual(500, _bonuses.TotalOf(Income));
            Assert.AreEqual(50, _bonuses.TotalOf(Trade));
        }

        [Test]
        public void ASource_ReplacesItsOwnBonus_AndZeroEndsIt()
        {
            _bonuses.Set("valley", Income, 200);
            _bonuses.Set("islands", Income, 300);

            _bonuses.Set("valley", Income, 120);
            Assert.AreEqual(420, _bonuses.TotalOf(Income));

            _bonuses.Set("valley", Income, 0);
            Assert.AreEqual(300, _bonuses.TotalOf(Income));
        }

        [Test]
        public void AChange_IsAnnouncedOnce_WithTheNewTotalInPlace()
        {
            int seen = 0;
            _bonuses.Changed += type => seen = _bonuses.TotalOf(type);

            _bonuses.Set("mountains", Trade, 50);

            CollectionAssert.AreEqual(new[] { Trade }, _announced);
            Assert.AreEqual(50, seen);
        }

        [Test]
        public void TheSameValueAgain_IsNotAnnounced()
        {
            _bonuses.Set("valley", Income, 0);
            Assert.IsEmpty(_announced, "There was no bonus before either.");

            _bonuses.Set("valley", Income, 200);
            _bonuses.Set("valley", Income, 200);
            Assert.AreEqual(1, _announced.Count);
        }

        [TestCase(40,  "+0.4%")]
        [TestCase(216, "+2.1%")]
        [TestCase(396, "+3.9%")]   // never rounded up
        [TestCase(600, "+6%")]
        public void AnAmount_IsWrittenWithOneDecimal(int hundredths, string expected)
        {
            Assert.AreEqual(expected, BonusText.Amount(hundredths, CultureInfo.InvariantCulture));
        }

        /// <summary>The real table: a kind without a name would show the player a <c>[key]</c>.</summary>
        [Test]
        public void EveryKind_HasANameInEveryLocale()
        {
            var names = new LocalizationCheck(BonusText.StringTable);
            foreach (BonusType type in Enum.GetValues(typeof(BonusType))) names.Require(BonusText.NameKey(type));
            names.Report();
        }
    }
}
