using System;
using NUnit.Framework;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Systems.ResourceHeader;

namespace KingdomRuler.Tests.EditMode.Systems.ResourceHeader
{
    /// <summary>How a received amount is split over its icons.</summary>
    [TestFixture]
    public sealed class ResourceFlightTests
    {
        [TestCase(1, 1)]
        [TestCase(3, 3)]
        [TestCase(7, 7)]
        [TestCase(8, 7)]
        [TestCase(1_000_000, 7)]
        public void ASmallAmount_FliesOneIconPerUnit_AndNeverMoreThanSeven(long amount, int icons)
        {
            Assert.AreEqual(icons, new ResourceFlight(HeaderItem.Gold, amount).IconCount);
        }

        [TestCase(1)]
        [TestCase(5)]
        [TestCase(8)]
        [TestCase(13)]
        [TestCase(12_345)]
        [TestCase(KingdomLedger.MaxGold)]
        public void TheShares_AddUpToTheExactAmount_AndEachBringsSomething(long amount)
        {
            var flight = new ResourceFlight(HeaderItem.Gold, amount);
            Assert.AreEqual(amount, flight.InAir);

            long delivered = 0;
            for (int i = 0; i < flight.IconCount; i++)
            {
                Assert.IsFalse(flight.IsOver);
                long before = flight.InAir;
                flight.LandNext();

                long share = before - flight.InAir;
                Assert.Greater(share, 0);
                Assert.LessOrEqual(Math.Abs(share - amount / flight.IconCount), 1, "The shares are even.");
                delivered += share;
            }

            Assert.IsTrue(flight.IsOver);
            Assert.AreEqual(0, flight.InAir);
            Assert.AreEqual(amount, delivered);
        }

        [Test]
        public void NothingReceived_IsNotAFlight()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ResourceFlight(HeaderItem.Gold, 0));
        }
    }
}
