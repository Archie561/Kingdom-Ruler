using System;
using NUnit.Framework;
using UnityEngine;
using KingdomRuler.Systems.Events;
using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Tests.EditMode.Systems.Ledger
{
    /// <summary>One cost made of gold, trade resources and levels: what is missing, paying it, and the price of levels.</summary>
    [TestFixture]
    public sealed class ResourceCostTests
    {
        private const TradeResourceType  Wood     = TradeResourceType.Wood;
        private const TradeResourceType  Stone    = TradeResourceType.Stone;
        private const CharacteristicType Medicine = CharacteristicType.Medicine;
        private const CharacteristicType Army     = CharacteristicType.Army;

        private EventBus      _bus;
        private KingdomLedger _ledger;

        [SetUp]
        public void SetUp()
        {
            _bus    = new EventBus();
            _ledger = new KingdomLedger(_bus);
        }

        // ── What is missing ───────────────────────────────────────────────────────

        [Test]
        public void MissingFrom_ListsExactlyWhatThePlayerIsShortOf()
        {
            Give(gold: 300, wood: 50, stone: 10);
            RaiseTo(Medicine, 3);

            var missing = _ledger.MissingFrom(new ResourceCost(1_000,
                new[] { Units(Wood, 80), Units(Stone, 10) },
                new[] { new RequiredLevel(Medicine, 5), new RequiredLevel(Army, 1) }));

            Assert.AreEqual(700, missing.Gold);
            Assert.AreEqual(30, missing.UnitsOf(Wood));
            Assert.AreEqual(1, missing.TradeResources.Count, "There is enough stone.");
            Assert.AreEqual(5, missing.LevelOf(Medicine), "The level to reach, not how many are missing.");
            Assert.AreEqual(1, missing.Levels.Count, "Every characteristic starts at level 1.");
            Assert.IsFalse(missing.IsEmpty);
        }

        [Test]
        public void MissingFrom_IsEmpty_WhenThePlayerHasExactlyEnough()
        {
            Give(gold: 1_000, wood: 80, stone: 0);
            RaiseTo(Medicine, 2);

            Assert.IsTrue(_ledger.MissingFrom(Cost(1_000, wood: 80, medicine: 2)).IsEmpty);
        }

        [Test]
        public void MissingFrom_ChangesNothing()
        {
            Give(gold: 300, wood: 50, stone: 0);

            _ledger.MissingFrom(Cost(1_000, wood: 80, medicine: 4));

            Assert.AreEqual(300, _ledger.Gold);
            Assert.AreEqual(50, Stock(Wood));
            Assert.AreEqual(1, _ledger.GetCharacteristic(Medicine).Level);
        }

        // ── Paying ────────────────────────────────────────────────────────────────

        [Test]
        public void TrySpend_TakesTheGoldAndEveryResource_AndKeepsTheLevels()
        {
            Give(gold: 1_500, wood: 90, stone: 40);
            RaiseTo(Medicine, 3);

            Assert.IsTrue(_ledger.TrySpend(new ResourceCost(1_000,
                new[] { Units(Wood, 80), Units(Stone, 40) }, new[] { new RequiredLevel(Medicine, 3) })));

            Assert.AreEqual(500, _ledger.Gold);
            Assert.AreEqual(10, Stock(Wood));
            Assert.AreEqual(0, Stock(Stone));
            Assert.AreEqual(3, _ledger.GetCharacteristic(Medicine).Level);
        }

        [TestCase(999,   80, 2)]   // gold
        [TestCase(1_000, 79, 2)]   // wood
        [TestCase(1_000, 80, 1)]   // the level
        public void TrySpend_WithAnyPartMissing_TakesNothing(long gold, int wood, int medicine)
        {
            Give(gold, wood, stone: 0);
            RaiseTo(Medicine, medicine);
            Func<int> changes = CountChanges();

            Assert.IsFalse(_ledger.TrySpend(Cost(1_000, wood: 80, medicine: 2)));

            Assert.AreEqual(gold, _ledger.Gold);
            Assert.AreEqual(wood, Stock(Wood));
            Assert.AreEqual(0, changes(), "Nothing is announced either.");
        }

        /// <summary>The bus is synchronous: whoever hears that the gold is gone must find the resources gone too.</summary>
        [Test]
        public void TrySpend_AnnouncesOnlyOnceEverythingIsTaken()
        {
            Give(gold: 1_000, wood: 80, stone: 40);
            int woodSeen = -1, stoneSeen = -1, goldDelta = 0, resourceChanges = 0;
            _bus.Subscribe<GoldChangedEvent>(e =>
            {
                goldDelta = (int)e.Delta;
                woodSeen  = Stock(Wood);
                stoneSeen = Stock(Stone);
            });
            _bus.Subscribe<TradeResourceChangedEvent>(_ => resourceChanges++);

            _ledger.TrySpend(new ResourceCost(1_000, new[] { Units(Wood, 80), Units(Stone, 30) }));

            Assert.AreEqual(-1_000, goldDelta);
            Assert.AreEqual(0, woodSeen);
            Assert.AreEqual(10, stoneSeen);
            Assert.AreEqual(2, resourceChanges, "One for each resource really spent.");
        }

        [Test]
        public void TrySpend_ACostOfNothing_SucceedsSilently()
        {
            Func<int> changes = CountChanges();

            Assert.IsTrue(_ledger.TrySpend(new ResourceCost(0)));
            Assert.AreEqual(0, changes());
        }

        [Test]
        public void ANullCost_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _ledger.MissingFrom(null));
            Assert.Throws<ArgumentNullException>(() => _ledger.TrySpend(null));
        }

        // ── What an asset may hold ────────────────────────────────────────────────

        /// <summary>Checked line by line, both would pass on 60 wood, and the second could not be paid.</summary>
        [Test]
        public void AResourceNamedTwice_CountsTogether()
        {
            Give(gold: 0, wood: 60, stone: 0);
            var cost = new ResourceCost(0, new[] { Units(Wood, 50), Units(Wood, 30) },
                                        new[] { new RequiredLevel(Army, 4), new RequiredLevel(Army, 2) });

            Assert.AreEqual(80, cost.UnitsOf(Wood));
            Assert.AreEqual(4, cost.LevelOf(Army), "The higher level covers the lower one.");
            Assert.AreEqual(20, _ledger.MissingFrom(cost).UnitsOf(Wood));
            Assert.IsFalse(_ledger.TrySpend(cost));
            Assert.AreEqual(60, Stock(Wood));
        }

        /// <summary>A negative number in an asset must never give the player something for paying.</summary>
        [Test]
        public void NegativeAmounts_CountAsNothing()
        {
            Give(gold: 10, wood: 10, stone: 0);

            Assert.IsTrue(_ledger.TrySpend(new ResourceCost(-500, new[] { Units(Wood, -50) })));

            Assert.AreEqual(10, _ledger.Gold);
            Assert.AreEqual(10, Stock(Wood));
        }

        [Test]
        public void UnitsBeyondInt_Saturate()
        {
            var cost = new ResourceCost(0, new[] { Units(Wood, int.MaxValue), Units(Wood, int.MaxValue) });

            Assert.AreEqual(int.MaxValue, cost.UnitsOf(Wood));
        }

        /// <summary>It is authored on assets, so Unity has to be able to store every part of it.</summary>
        [Test]
        public void ACost_SurvivesUnitySerialization()
        {
            var copy = JsonUtility.FromJson<ResourceCost>(JsonUtility.ToJson(Cost(5_000_000_000, wood: 80, medicine: 7)));

            Assert.AreEqual(5_000_000_000, copy.Gold);
            Assert.AreEqual(80, copy.UnitsOf(Wood));
            Assert.AreEqual(7, copy.LevelOf(Medicine));
        }

        // ── The price of several levels ───────────────────────────────────────────

        [Test]
        public void CrystalPriceOfLevel_IsTheSumOfTheSingleLevels()
        {
            RaiseTo(Medicine, 5);

            Assert.AreEqual(24, _ledger.CrystalPriceOfLevel(Medicine, 6));
            Assert.AreEqual(24 + 29 + 36, _ledger.CrystalPriceOfLevel(Medicine, 8));
        }

        /// <summary>What Laws charges for one level at a time, all the way up, with progress already made.</summary>
        [Test]
        public void CrystalPriceOfLevel_IsWhatBuyingThemOneByOneCosts()
        {
            RaiseTo(Medicine, 3);
            _ledger.AddCharacteristicPoints(Medicine, 70);
            long together = _ledger.CrystalPriceOfLevel(Medicine, 9);

            long oneByOne = 0;
            while (_ledger.GetCharacteristic(Medicine).Level < 9)
            {
                int points = _ledger.PointsRemainingForNextLevel(Medicine);
                oneByOne += _ledger.CrystalPriceOfPoints(points);
                _ledger.AddCharacteristicPoints(Medicine, points);
            }

            Assert.AreEqual(oneByOne, together);
        }

        [TestCase(1)]
        [TestCase(4)]
        public void CrystalPriceOfLevel_AlreadyReached_IsZero(int level)
        {
            RaiseTo(Medicine, 4);

            Assert.AreEqual(0, _ledger.CrystalPriceOfLevel(Medicine, level));
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        /// <summary>Counts the changes announced from now on.</summary>
        private Func<int> CountChanges()
        {
            int changes = 0;
            _bus.Subscribe<GoldChangedEvent>(_ => changes++);
            _bus.Subscribe<TradeResourceChangedEvent>(_ => changes++);
            return () => changes;
        }

        private void Give(long gold, int wood, int stone)
        {
            _ledger.AddGold(gold);
            _ledger.AddTradeResource(Wood, wood);
            _ledger.AddTradeResource(Stone, stone);
        }

        private void RaiseTo(CharacteristicType type, int level)
        {
            while (_ledger.GetCharacteristic(type).Level < level)
                _ledger.AddCharacteristicPoints(type, _ledger.PointsRemainingForNextLevel(type));
        }

        private int Stock(TradeResourceType type) => _ledger.GetTradeResource(type).Amount;

        private static TradeResourceUnits Units(TradeResourceType type, int units) => new TradeResourceUnits(type, units);

        private static ResourceCost Cost(long gold, int wood, int medicine) =>
            new ResourceCost(gold, new[] { Units(Wood, wood) }, new[] { new RequiredLevel(Medicine, medicine) });
    }
}
