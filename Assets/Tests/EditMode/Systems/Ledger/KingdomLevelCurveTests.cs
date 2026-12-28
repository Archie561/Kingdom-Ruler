using System;
using NUnit.Framework;
using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Tests.EditMode.Systems.Ledger
{
    [TestFixture]
    public sealed class KingdomLevelCurveTests
    {
        // GDD §9: required(N) = round(100 × 1.2^(N-1) / 10) × 10
        [TestCase(1,  100)]
        [TestCase(2,  120)]
        [TestCase(3,  140)]
        [TestCase(5,  210)]
        [TestCase(10, 520)]
        public void XpRequired_FollowsTheGddFormula(int level, long expected)
        {
            Assert.AreEqual(expected, KingdomLevelCurve.XpRequired(level));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void XpRequired_BelowLevelOne_Throws(int level)
        {
            Assert.Throws<ArgumentException>(() => KingdomLevelCurve.XpRequired(level));
        }

        /// <summary>LevelAt counts levels in a loop, which ends only because every level takes something.</summary>
        [Test]
        public void XpRequired_IsPositiveAndNeverFalls_AtAnyLevel()
        {
            long previous = 1;
            for (int level = 1; level <= 1_000; level++)
            {
                long required = KingdomLevelCurve.XpRequired(level);
                Assert.GreaterOrEqual(required, previous, $"Level {level}.");
                previous = required;
            }
        }

        [TestCase(0,   1, 0)]
        [TestCase(99,  1, 99)]
        [TestCase(100, 2, 0)]     // exactly enough is the next level
        [TestCase(219, 2, 119)]
        [TestCase(220, 3, 0)]
        [TestCase(-50, 1, 0)]
        public void LevelAt_CountsTheLevelsTheXpCovers(long xp, int level, long xpIntoLevel)
        {
            var result = KingdomLevelCurve.LevelAt(xp);

            Assert.AreEqual(level, result.Number);
            Assert.AreEqual(xpIntoLevel, result.XpIntoLevel);
            Assert.AreEqual(KingdomLevelCurve.XpRequired(level), result.XpRequired);
        }

        [Test]
        public void LevelAt_TheMostXp_IsStillInsideALevel()
        {
            var top = KingdomLevelCurve.LevelAt(KingdomState.MaxXp);

            Assert.Greater(top.Number, 100, "There is no cap in play.");
            Assert.Less(top.XpIntoLevel, top.XpRequired);
            Assert.AreEqual(top.Number, KingdomLevelCurve.LevelAt(long.MaxValue).Number, "Anything above counts as the most.");
        }
    }
}
