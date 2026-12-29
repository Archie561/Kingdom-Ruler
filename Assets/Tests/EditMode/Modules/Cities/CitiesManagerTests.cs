using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using KingdomRuler.Modules.Cities;
using KingdomRuler.Systems.Bonuses;
using KingdomRuler.Systems.Events;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Systems.Save;
using KingdomRuler.Tests.EditMode.Systems;

namespace KingdomRuler.Tests.EditMode.Modules.Cities
{
    /// <summary>
    /// The mechanic: building as one transaction, population, unlocking, demolishing, buying what is missing
    /// (quoted == charged), the region bonuses it reports, and a kingdom loaded into changed content.
    /// </summary>
    /// <remarks>
    /// The valley has two spots. Its cheap cities hold 60 each and its expensive ones 100, so a perfect valley is 200:
    /// one cheap city is 30%, two are 60%, and the mountains open at 50%. Both regions grant Economy income: the valley
    /// 4% and 2% more when perfect, the mountains 1% and 0.5%.
    /// </remarks>
    [TestFixture]
    public sealed class CitiesManagerTests
    {
        private const TradeResourceType  Wood     = TradeResourceType.Wood;
        private const CharacteristicType Medicine = CharacteristicType.Medicine;

        private readonly List<UnityEngine.Object> _assets = new();

        private FakeClock     _clock;
        private KingdomLedger _ledger;
        private ActiveBonuses _bonuses;
        private CitiesConfig  _config;
        private CitiesManager _manager;

        private RegionDefinition _valley, _mountains;
        private CityDefinition   _mill, _harbour, _palace, _abbey, _keep;

        [SetUp]
        public void SetUp()
        {
            _clock   = new FakeClock();
            _bonuses = new ActiveBonuses();
            _ledger  = new KingdomLedger(new EventBus());
            _ledger.ResetRegenBaseline(_clock.UtcNow);

            _mill    = City("mill",    CityTier.Cheap,     population: 60,  xp: 40, gold: 100, wood: 20, medicine: 1);
            _harbour = City("harbour", CityTier.Cheap,     population: 60,  xp: 40, gold: 100, wood: 20, medicine: 1);
            _palace  = City("palace",  CityTier.Expensive, population: 100, xp: 90, gold: 500, wood: 50, medicine: 3);
            _abbey   = City("abbey",   CityTier.Expensive, population: 100, xp: 90, gold: 500, wood: 50, medicine: 3);
            _keep    = City("keep",    CityTier.Expensive, population: 300, xp: 10, gold: 100, wood: 10, medicine: 1);

            _valley    = Region("valley", 2, _mill, _harbour, _palace, _abbey);
            _mountains = Region("mountains", 1, _keep);
            (_valley.GrowingBonus,    _valley.PerfectBonus)    = (400, 200);
            (_mountains.GrowingBonus, _mountains.PerfectBonus) = (100, 50);
            _config    = Config(_valley, _mountains);
            _manager   = new CitiesManager(_ledger, _clock, _bonuses, _config);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in _assets) UnityEngine.Object.DestroyImmediate(asset);
            _assets.Clear();
        }

        // ── Building ──────────────────────────────────────────────────────────────

        [Test]
        public void ANewKingdom_HasOnlyTheFirstRegionOpen_AndNobodyInIt()
        {
            Assert.IsTrue(_manager.IsUnlocked(_valley));
            Assert.IsFalse(_manager.IsUnlocked(_mountains));
            Assert.IsNull(_manager.CityOn(_valley, 0));
            Assert.AreEqual(0, _manager.PopulationPercentOf(_valley));
            Assert.AreEqual(0, _manager.TotalPopulation);
        }

        [Test]
        public void TryBuild_PaysTheWholeCost_AndTheCityStands()
        {
            GiveEverything();

            var result = _manager.TryBuild(_valley, 1, _mill);

            Assert.IsTrue(result.Built);
            Assert.AreSame(_mill, _manager.CityOn(_valley, 1));
            Assert.IsNull(_manager.CityOn(_valley, 0));
            Assert.IsTrue(_manager.IsStanding(_mill));
            Assert.AreEqual(9_900, _ledger.Gold);
            Assert.AreEqual(80, Stock(Wood));
            Assert.AreEqual(40, _ledger.Kingdom.Xp);
            Assert.AreEqual(60, _manager.PopulationOf(_valley));
            Assert.AreEqual(30, _manager.PopulationPercentOf(_valley));
            Assert.AreEqual(60, _manager.TotalPopulation);
        }

        [Test]
        public void TryBuild_WithSomethingMissing_ChangesNothing()
        {
            GiveEverything();   // Medicine stays at level 1, and the palace needs 3

            Assert.IsFalse(_manager.TryBuild(_valley, 0, _palace).Built);

            Assert.AreEqual(3, _manager.MissingFor(_palace).LevelOf(Medicine));
            AssertNothingHappened();
        }

        [Test]
        public void TryBuild_WhereTheCityMayNotStand_ChangesNothing()
        {
            GiveEverything();

            Assert.IsFalse(_manager.TryBuild(_mountains, 0, _keep).Built, "The region is locked.");
            Assert.IsFalse(_manager.TryBuild(_valley, 0, _keep).Built,    "The city belongs to another region.");
            Assert.IsFalse(_manager.TryBuild(_valley, 2, _mill).Built,    "There is no such spot.");
            Assert.IsFalse(_manager.TryBuild(_valley, -1, _mill).Built);
            Assert.IsFalse(_manager.TryBuild(_valley, 0, null).Built);
            Assert.IsFalse(_manager.TryBuild(null, 0, _mill).Built);

            AssertNothingHappened();
        }

        [Test]
        public void TryBuild_OnATakenSpot_OrTheSameCityTwice_IsRefused()
        {
            GiveEverything();
            _manager.TryBuild(_valley, 0, _mill);

            Assert.IsFalse(_manager.CanStandOn(_valley, 0, _harbour));
            Assert.IsFalse(_manager.TryBuild(_valley, 0, _harbour).Built);
            Assert.IsFalse(_manager.CanStandOn(_valley, 1, _mill));
            Assert.IsFalse(_manager.TryBuild(_valley, 1, _mill).Built);

            Assert.AreEqual(9_900, _ledger.Gold, "Paid once.");
        }

        /// <summary>The unit that lands between two clock ticks counts.</summary>
        [Test]
        public void TryBuild_SettlesTheWarehousesFirst()
        {
            _ledger.AddGold(100);
            _ledger.AddTradeResource(Wood, 19);
            _clock.Advance(TimeSpan.FromMinutes(15));   // 100 units a day: one every 14.4 minutes

            Assert.IsTrue(_manager.TryBuild(_valley, 0, _mill).Built);
            Assert.AreEqual(0, Stock(Wood));
        }

        [Test]
        public void TryBuild_TellsWhenTheKingdomLevelsUp()
        {
            GiveEverything();   // level 2 takes 100 XP

            Assert.IsFalse(_manager.TryBuild(_valley, 0, _mill).LeveledUp);
            RaiseTo(Medicine, 3);
            Assert.IsTrue(_manager.TryBuild(_valley, 1, _palace).LeveledUp);
            Assert.AreEqual(2, _manager.Level.Number);
        }

        // ── Unlocking and perfecting ──────────────────────────────────────────────

        [Test]
        public void ReachingTheThreshold_UnlocksTheNextRegion_Once()
        {
            GiveEverything();

            Assert.IsNull(_manager.TryBuild(_valley, 0, _mill).UnlockedRegion);
            Assert.AreSame(_mountains, _manager.TryBuild(_valley, 1, _harbour).UnlockedRegion);
            Assert.IsTrue(_manager.IsUnlocked(_mountains));

            Assert.IsNull(_manager.TryBuild(_mountains, 0, _keep).UnlockedRegion, "There is nothing after the last one.");
        }

        [Test]
        public void AnUnlock_OutlivesADemolish()
        {
            GiveEverything();
            _manager.TryBuild(_valley, 0, _mill);
            _manager.TryBuild(_valley, 1, _harbour);

            _manager.TryDemolish(_mill);
            _manager.TryDemolish(_harbour);

            Assert.AreEqual(0, _manager.PopulationPercentOf(_valley));
            Assert.IsTrue(_manager.IsUnlocked(_mountains));
            Assert.IsNull(_manager.TryBuild(_valley, 0, _mill).UnlockedRegion, "Not a second time.");
        }

        [Test]
        public void ExpensiveCitiesOnEverySpot_MakeARegionPerfect()
        {
            GiveEverything();
            RaiseTo(Medicine, 3);

            Assert.IsFalse(_manager.TryBuild(_valley, 0, _palace).PerfectedRegion);
            Assert.IsTrue(_manager.TryBuild(_valley, 1, _abbey).PerfectedRegion);
            Assert.AreEqual(100, _manager.PopulationPercentOf(_valley));
        }

        // ── Demolishing ───────────────────────────────────────────────────────────

        [Test]
        public void TryDemolish_FreesTheSpotForAnyCity_KeepsTheXp_AndRefundsNothing()
        {
            GiveEverything();
            _manager.TryBuild(_valley, 0, _mill);

            Assert.IsTrue(_manager.TryDemolish(_mill));

            Assert.IsNull(_manager.CityOn(_valley, 0));
            Assert.AreEqual(0, _manager.PopulationOf(_valley));
            Assert.AreEqual(40, _ledger.Kingdom.Xp);
            Assert.AreEqual(9_900, _ledger.Gold);
            Assert.AreEqual(80, Stock(Wood));
            Assert.IsTrue(_manager.CanStandOn(_valley, 0, _mill), "The same city may be built again.");
            Assert.IsTrue(_manager.CanStandOn(_valley, 0, _harbour));
            Assert.IsFalse(_manager.TryDemolish(_mill), "It is gone already.");
            Assert.IsFalse(_manager.TryDemolish(null));
        }

        // ── Region bonuses ────────────────────────────────────────────────────────

        [Test]
        public void ANewKingdom_GrantsNoBonus()
        {
            Assert.AreEqual(0, Income);
        }

        [Test]
        public void TheBonus_FollowsThePopulation_AndJumpsWhenTheRegionIsPerfect()
        {
            GiveEverything();
            RaiseTo(Medicine, 3);

            _manager.TryBuild(_valley, 0, _mill);
            Assert.AreEqual(120, Income, "30% of 4%.");

            _manager.TryDemolish(_mill);
            _ledger.AddTradeResource(Wood, 20);   // what the mill took; the next two ask for all 100
            _manager.TryBuild(_valley, 0, _palace);
            Assert.AreEqual(200, Income, "Half of 4%.");

            _manager.TryBuild(_valley, 1, _abbey);
            Assert.AreEqual(600, Income, "All of it, and the perfect part.");

            _manager.TryDemolish(_abbey);
            Assert.AreEqual(200, Income, "The perfect part goes at once.");

            _manager.TryDemolish(_palace);
            Assert.AreEqual(0, Income);
        }

        [Test]
        public void BonusesOfOneKind_AddUp_AcrossRegions()
        {
            GiveEverything();
            _manager.TryBuild(_valley, 0, _mill);
            _manager.TryBuild(_valley, 1, _harbour);

            _manager.TryBuild(_mountains, 0, _keep);

            Assert.AreEqual(240 + 150, Income, "The valley at 60%, and perfect mountains.");
        }

        [Test]
        public void ABonus_IsOfItsRegionsKind()
        {
            _valley.BonusType = BonusType.TradeReceived;
            GiveEverything();

            _manager.TryBuild(_valley, 0, _mill);

            Assert.AreEqual(120, _bonuses.TotalOf(BonusType.TradeReceived));
            Assert.AreEqual(0, Income);
        }

        /// <summary>Whoever hears of a change may read the kingdom, so it must not be half built.</summary>
        [Test]
        public void ABonus_IsAnnouncedOnce_WhenTheKingdomIsSettled()
        {
            GiveEverything();
            _manager.TryBuild(_valley, 0, _mill);
            int announced = 0;
            _bonuses.Changed += _ =>
            {
                announced++;
                Assert.IsTrue(_manager.IsStanding(_harbour));
                Assert.IsTrue(_manager.IsUnlocked(_mountains), "The harbour opens the mountains.");
            };

            _manager.TryBuild(_valley, 1, _harbour);

            Assert.AreEqual(1, announced);
        }

        [Test]
        public void ARefusedBuildOrDemolish_AnnouncesNothing()
        {
            _bonuses.Changed += _ => Assert.Fail("No bonus changed.");

            _manager.TryBuild(_valley, 0, _mill);   // there is nothing to pay with
            _manager.TryDemolish(_mill);
        }

        // ── Buying what is missing ────────────────────────────────────────────────

        [Test]
        public void TryBuyMissingGold_AddsExactlyTheMissingGold_ForTheQuotedPrice()
        {
            _ledger.AddGold(140);
            _ledger.AddCrystals(100);
            long quoted = _manager.MissingGoldPrice(_palace);

            Assert.AreEqual(11, quoted, "360 gold with no income, as in Economy.");
            Assert.IsTrue(_manager.CanBuyMissingGold(_palace));
            Assert.AreEqual(360, _manager.TryBuyMissingGold(_palace));

            Assert.AreEqual(500, _ledger.Gold);
            Assert.AreEqual(100 - quoted, _ledger.Crystals);
        }

        [Test]
        public void TryBuyMissingUnits_AddsExactlyTheMissingUnits_ForTheQuotedPrice()
        {
            _ledger.AddTradeResource(Wood, 10);
            _ledger.AddCrystals(100);
            long quoted = _manager.MissingUnitsPrice(_palace, Wood);

            Assert.IsTrue(_manager.CanBuyMissingUnits(_palace, Wood));
            Assert.AreEqual(40, _manager.TryBuyMissingUnits(_palace, Wood));

            Assert.AreEqual(50, Stock(Wood));
            Assert.AreEqual(_ledger.CrystalPriceOfTradeResources(40), quoted, "The same as anywhere else.");
            Assert.AreEqual(100 - quoted, _ledger.Crystals);
        }

        /// <summary>GDD §9: a city that asks for more than the warehouse holds waits for an upgrade, crystals or not.</summary>
        [Test]
        public void AWarehouseTooSmallForTheCost_BlocksThePurchase()
        {
            _ledger.SetWarehouseCapacity(Wood, 49);   // the palace asks for 50
            _ledger.AddCrystals(1_000);

            Assert.IsFalse(_manager.FitsWarehouse(_palace, Wood));
            Assert.IsFalse(_manager.CanBuyMissingUnits(_palace, Wood));
            Assert.AreEqual(0, _manager.TryBuyMissingUnits(_palace, Wood));
            Assert.AreEqual(1_000, _ledger.Crystals);
            Assert.AreEqual(0, Stock(Wood));

            _ledger.SetWarehouseCapacity(Wood, 50);
            Assert.AreEqual(50, _manager.TryBuyMissingUnits(_palace, Wood), "Exactly large enough is enough.");
        }

        [Test]
        public void TryBuyMissingLevels_RaisesToTheLevelAskedFor_ForTheQuotedPrice()
        {
            _ledger.AddCharacteristicPoints(Medicine, 30);
            _ledger.AddCrystals(100);
            long quoted = _manager.MissingLevelsPrice(_palace, Medicine);

            Assert.IsTrue(_manager.CanBuyMissingLevels(_palace, Medicine));
            Assert.IsTrue(_manager.TryBuyMissingLevels(_palace, Medicine));

            Assert.AreEqual(3, _ledger.GetCharacteristic(Medicine).Level);
            Assert.AreEqual(0, _ledger.GetCharacteristic(Medicine).PointsIntoCurrentLevel);
            Assert.AreEqual(_ledger.CrystalPriceOfPoints(70) + _ledger.CrystalPriceOfPoints(140), quoted);
            Assert.AreEqual(100 - quoted, _ledger.Crystals);
        }

        [Test]
        public void EveryPurchase_ShortOfCrystals_ChangesNothing()
        {
            _ledger.AddCrystals(1);

            Assert.IsFalse(_manager.CanBuyMissingGold(_palace) || _manager.CanBuyMissingUnits(_palace, Wood)
                                                               || _manager.CanBuyMissingLevels(_palace, Medicine));
            Assert.AreEqual(0, _manager.TryBuyMissingGold(_palace));
            Assert.AreEqual(0, _manager.TryBuyMissingUnits(_palace, Wood));
            Assert.IsFalse(_manager.TryBuyMissingLevels(_palace, Medicine));

            Assert.AreEqual(1, _ledger.Crystals);
            Assert.AreEqual(0, _ledger.Gold);
            Assert.AreEqual(0, Stock(Wood));
            Assert.AreEqual(1, _ledger.GetCharacteristic(Medicine).Level);
        }

        [Test]
        public void WithNothingMissing_NothingIsForSale()
        {
            GiveEverything();
            RaiseTo(Medicine, 3);

            Assert.IsTrue(_manager.MissingFor(_palace).IsEmpty);
            Assert.AreEqual(0, _manager.TryBuyMissingGold(_palace));
            Assert.AreEqual(0, _manager.TryBuyMissingUnits(_palace, Wood));
            Assert.AreEqual(0, _manager.TryBuyMissingUnits(_palace, TradeResourceType.Clay), "It does not ask for clay.");
            Assert.IsFalse(_manager.TryBuyMissingLevels(_palace, Medicine));
            Assert.IsFalse(_manager.TryBuyMissingLevels(_palace, CharacteristicType.Army));
            Assert.AreEqual(1_000, _ledger.Crystals);
        }

        [Test]
        public void BuyingEverythingMissing_MakesTheCityPayable()
        {
            _ledger.AddCrystals(1_000);

            _manager.TryBuyMissingLevels(_palace, Medicine);
            _manager.TryBuyMissingGold(_palace);
            _manager.TryBuyMissingUnits(_palace, Wood);

            Assert.IsTrue(_manager.TryBuild(_valley, 0, _palace).Built);
            Assert.AreEqual(0, _ledger.Gold);
            Assert.AreEqual(0, Stock(Wood));
        }

        // ── A loaded kingdom ──────────────────────────────────────────────────────

        [Test]
        public void ASavedKingdom_ComesBackAsItWas()
        {
            GiveEverything();
            _manager.TryBuild(_valley, 0, _harbour);
            _manager.TryBuild(_valley, 1, _mill);
            _manager.TryDemolish(_harbour);

            var loaded = Load(_ledger.ToDto(), _config);

            Assert.AreSame(_mill, loaded.CityOn(_valley, 1));
            Assert.IsNull(loaded.CityOn(_valley, 0));
            Assert.IsTrue(loaded.IsUnlocked(_mountains));
            Assert.AreEqual(30, loaded.PopulationPercentOf(_valley));
        }

        [Test]
        public void ALoadedKingdom_GrantsItsBonuses_WithoutTheCitiesThatWereRemoved()
        {
            var dto = Kingdom(xp: 0, ("mill", "valley", 0), ("ruins", "valley", 1), ("keep", "mountains", 0));

            LogAssert.Expect(LogType.Warning, new Regex("ruins"));
            Load(dto, _config);

            Assert.AreEqual(120 + 150, Income, "The valley at 30%, and perfect mountains.");
        }

        [TestCase("ruins", "valley",    0)]   // the city is gone from the game
        [TestCase("mill",  "mountains", 0)]   // it has moved to another region
        [TestCase("mill",  "valley",    2)]   // its spot is gone
        public void ALoadedCity_ThatNoLongerFitsTheGame_IsRemovedWithAWarning(string city, string region, int spot)
        {
            var dto = Kingdom(xp: 70, (city, region, spot), ("harbour", "valley", 1));

            LogAssert.Expect(LogType.Warning, new Regex(city));
            var loaded = Load(dto, _config, out var ledger);

            Assert.AreEqual(1, ledger.Kingdom.Cities.Count);
            Assert.IsTrue(loaded.IsStanding(_harbour));
            Assert.AreEqual(70, ledger.Kingdom.Xp, "As after a demolish.");
        }

        /// <summary>An unassigned config must not empty the player's kingdom, which the next save would make final.</summary>
        [Test]
        public void ALoadedKingdom_WithNoRegionsInTheGame_IsLeftAlone()
        {
            Load(Kingdom(xp: 70, ("mill", "valley", 0)), Config(), out var ledger);

            Assert.AreEqual(1, ledger.Kingdom.Cities.Count);
            Assert.AreEqual(0, Income, "No region is there to grant one.");
        }

        [Test]
        public void ALoweredThreshold_UnlocksInExistingSaves()
        {
            _config.UnlockPercent = 30;

            var loaded = Load(Kingdom(xp: 0, ("mill", "valley", 0)), _config, out var ledger);

            Assert.IsTrue(loaded.IsUnlocked(_mountains));
            Assert.AreEqual("mountains", ledger.Kingdom.FurthestRegionId);
        }

        [Test]
        public void ARegionWithACityInIt_IsOpen_WhateverTheSaveSays()
        {
            var dto = Kingdom(xp: 0, ("keep", "mountains", 0));
            dto.Kingdom.FurthestRegionId = "region.renamed";

            Assert.IsTrue(Load(dto, _config).IsUnlocked(_mountains));
        }

        [Test]
        public void ContentMistakes_AreSkippedWithAnError()
        {
            LogAssert.Expect(LogType.Error, new Regex("empty region"));
            LogAssert.Expect(LogType.Error, new Regex("already used"));

            var manager = new CitiesManager(_ledger, _clock, _bonuses, Config(null, _valley, Region("copy", 1, _mill)));

            Assert.AreEqual(2, manager.Regions.Count);
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        /// <summary>10,000 gold, 100 wood and 1,000 crystals. Every characteristic stays at level 1.</summary>
        private void GiveEverything()
        {
            _ledger.AddGold(10_000);
            _ledger.AddTradeResource(Wood, 100);
            _ledger.AddCrystals(1_000);
        }

        private void AssertNothingHappened()
        {
            Assert.AreEqual(10_000, _ledger.Gold);
            Assert.AreEqual(100, Stock(Wood));
            Assert.AreEqual(1_000, _ledger.Crystals);
            Assert.IsEmpty(_ledger.Kingdom.Cities);
            Assert.AreEqual(0, _ledger.Kingdom.Xp);
        }

        /// <summary>In hundredths of a percent.</summary>
        private int Income => _bonuses.TotalOf(BonusType.EconomyIncome);

        private int Stock(TradeResourceType type) => _ledger.GetTradeResource(type).Amount;

        private void RaiseTo(CharacteristicType type, int level)
        {
            while (_ledger.GetCharacteristic(type).Level < level)
                _ledger.AddCharacteristicPoints(type, _ledger.PointsRemainingForNextLevel(type));
        }

        private CitiesManager Load(LedgerStateDto dto, CitiesConfig config) => Load(dto, config, out _);

        private CitiesManager Load(LedgerStateDto dto, CitiesConfig config, out KingdomLedger ledger)
        {
            ledger = new KingdomLedger(new EventBus());
            ledger.LoadFromDto(dto);
            var manager = new CitiesManager(ledger, _clock, _bonuses, config);
            manager.ReconcileLoadedKingdom();
            return manager;
        }

        private static LedgerStateDto Kingdom(long xp, params (string city, string region, int spot)[] cities)
        {
            var kingdom = new KingdomStateDto { Xp = xp };
            foreach (var (city, region, spot) in cities)
                kingdom.Cities.Add(new StandingCityDto { CityId = city, RegionId = region, Spot = spot });
            return new LedgerStateDto { Kingdom = kingdom };
        }

        private CityDefinition City(string id, CityTier tier, int population, int xp, long gold, int wood, int medicine)
        {
            var city = ScriptableObject.CreateInstance<CityDefinition>();
            city.CityId     = id;
            city.Tier       = tier;
            city.Population = population;
            city.Xp         = xp;
            city.Cost       = new ResourceCost(gold, new[] { new TradeResourceUnits(Wood, wood) },
                                                     new[] { new RequiredLevel(Medicine, medicine) });
            _assets.Add(city);
            return city;
        }

        private RegionDefinition Region(string id, int spots, params CityDefinition[] cities)
        {
            var region = ScriptableObject.CreateInstance<RegionDefinition>();
            region.RegionId      = id;
            region.SpotPositions = new Vector2[spots];
            region.Cities        = cities;
            _assets.Add(region);
            return region;
        }

        private CitiesConfig Config(params RegionDefinition[] regions)
        {
            var config = ScriptableObject.CreateInstance<CitiesConfig>();
            config.Regions = regions;
            _assets.Add(config);
            return config;
        }
    }
}
