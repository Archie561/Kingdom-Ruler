using NUnit.Framework;
using UnityEngine;
using KingdomRuler.Modules.Cities;

namespace KingdomRuler.Tests.EditMode.Modules.Cities
{
    /// <summary>Sizes are in hundredths of a percent: 400 is 4%.</summary>
    [TestFixture]
    public sealed class RegionBonusTests
    {
        private RegionDefinition _region;

        [SetUp]
        public void SetUp()
        {
            _region = ScriptableObject.CreateInstance<RegionDefinition>();
            _region.GrowingBonus = 400;
            _region.PerfectBonus = 200;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_region);

        [TestCase(0,   0)]
        [TestCase(50,  200)]
        [TestCase(54,  216)]
        [TestCase(99,  396)]    // almost perfect gets nothing extra
        [TestCase(100, 600)]
        public void TheBonus_GrowsWithThePopulation_AndJumpsAt100(int percent, int expected)
        {
            Assert.AreEqual(expected, RegionBonus.At(_region, percent));
        }

        [Test]
        public void APartOfAHundredth_IsRoundedDown()
        {
            _region.GrowingBonus = 250;

            Assert.AreEqual(2, RegionBonus.At(_region, 1), "2.5 hundredths.");
        }
    }
}
