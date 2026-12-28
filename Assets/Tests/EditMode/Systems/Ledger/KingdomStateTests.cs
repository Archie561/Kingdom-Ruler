using System;
using NUnit.Framework;
using KingdomRuler.Systems.Events;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Systems.Save;

namespace KingdomRuler.Tests.EditMode.Systems.Ledger
{
    /// <summary>The cities, regions and XP the Ledger holds for Cities (GDD §9), and their part of the save.</summary>
    [TestFixture]
    public sealed class KingdomStateTests
    {
        private KingdomLedger _ledger;

        [SetUp]
        public void SetUp() => _ledger = new KingdomLedger(new EventBus());

        [Test]
        public void ANewKingdom_IsEmpty_AtLevelOne()
        {
            Assert.IsEmpty(_ledger.Kingdom.Cities);
            Assert.AreEqual(0, _ledger.Kingdom.Xp);
            Assert.AreEqual(1, _ledger.Kingdom.Level.Number);
            Assert.IsNull(_ledger.Kingdom.FurthestRegionId);
        }

        // ── Building and demolishing ──────────────────────────────────────────────

        [Test]
        public void AddCity_StandsOnItsSpot_AndGrantsItsXp()
        {
            Assert.IsTrue(_ledger.AddCity(City("mill", spot: 3), 120));

            var city = _ledger.Kingdom.Cities[0];
            Assert.AreEqual("mill", city.CityId);
            Assert.AreEqual("valley", city.RegionId);
            Assert.AreEqual(3, city.Spot);
            Assert.IsTrue(_ledger.Kingdom.IsStanding("mill"));
            Assert.AreEqual(120, _ledger.Kingdom.Xp);
            Assert.AreEqual(2, _ledger.Kingdom.Level.Number);
        }

        [Test]
        public void AddCity_OnATakenSpot_IsRefused_AndGrantsNothing()
        {
            _ledger.AddCity(City("mill", spot: 0), 10);

            Assert.IsFalse(_ledger.AddCity(City("harbour", spot: 0), 10));

            Assert.IsFalse(_ledger.Kingdom.IsStanding("harbour"));
            Assert.AreEqual(10, _ledger.Kingdom.Xp);
        }

        [Test]
        public void AddCity_AlreadyStandingElsewhere_IsRefused_AndGrantsNothing()
        {
            _ledger.AddCity(City("mill", spot: 0), 10);

            Assert.IsFalse(_ledger.AddCity(City("mill", spot: 1), 10));

            Assert.AreEqual(1, _ledger.Kingdom.Cities.Count);
            Assert.AreEqual(10, _ledger.Kingdom.Xp);
        }

        [Test]
        public void TheSameSpotNumber_IsFreeInAnotherRegion()
        {
            _ledger.AddCity(City("mill", spot: 0), 10);

            Assert.IsTrue(_ledger.AddCity(new StandingCity("keep", "mountains", 0), 10));
        }

        [Test]
        public void RemoveCity_FreesTheSpot_AndKeepsTheXp()
        {
            _ledger.AddCity(City("mill", spot: 0), 10);

            Assert.IsTrue(_ledger.RemoveCity("mill"));

            Assert.IsFalse(_ledger.Kingdom.IsStanding("mill"));
            Assert.AreEqual(10, _ledger.Kingdom.Xp);
            Assert.IsFalse(_ledger.RemoveCity("mill"), "It is gone already.");
        }

        [Test]
        public void ARebuiltCity_GrantsItsXpAgain()
        {
            _ledger.AddCity(City("mill", spot: 0), 10);
            _ledger.RemoveCity("mill");

            Assert.IsTrue(_ledger.AddCity(City("mill", spot: 0), 10));
            Assert.AreEqual(20, _ledger.Kingdom.Xp);
        }

        [Test]
        public void Xp_StopsAtItsCeiling()
        {
            _ledger.AddCity(City("mill", spot: 0), KingdomState.MaxXp - 5);
            _ledger.AddCity(City("harbour", spot: 1), long.MaxValue);

            Assert.AreEqual(KingdomState.MaxXp, _ledger.Kingdom.Xp);
        }

        [Test]
        public void MeaninglessArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => _ledger.AddCity(null, 10));
            Assert.Throws<ArgumentException>(() => _ledger.AddCity(City("mill", spot: 0), -1));
            Assert.Throws<ArgumentException>(() => _ledger.SetFurthestRegion(" "));
            Assert.Throws<ArgumentException>(() => new StandingCity("", "valley", 0));
            Assert.Throws<ArgumentException>(() => new StandingCity("mill", null, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StandingCity("mill", "valley", -1));
            Assert.IsEmpty(_ledger.Kingdom.Cities);
        }

        // ── Save / load ───────────────────────────────────────────────────────────

        [Test]
        public void RoundTrip_ThroughRealJson_KeepsCitiesRegionAndXp()
        {
            _ledger.AddCity(City("mill", spot: 4), 10);
            _ledger.AddCity(new StandingCity("keep", "mountains", 0), 300);
            _ledger.AddCity(City("harbour", spot: 1), 50);
            _ledger.RemoveCity("harbour");
            _ledger.SetFurthestRegion("mountains");

            var json     = Newtonsoft.Json.JsonConvert.SerializeObject(_ledger.ToDto());
            var restored = Load(json).Kingdom;

            Assert.AreEqual(2, restored.Cities.Count);
            Assert.AreEqual("mill", restored.Cities[0].CityId);
            Assert.AreEqual("valley", restored.Cities[0].RegionId);
            Assert.AreEqual(4, restored.Cities[0].Spot, "Or the cities would change places after a reload.");
            Assert.IsTrue(restored.IsStanding("keep"));
            Assert.AreEqual("mountains", restored.FurthestRegionId);
            Assert.AreEqual(360, restored.Xp, "The demolished city's XP is kept.");
        }

        /// <summary>Every save made before cities existed looks like this.</summary>
        [TestCase(@"{ ""gold"": 50 }")]
        [TestCase(@"{ ""gold"": 50, ""kingdom"": null }")]
        [TestCase(@"{ ""gold"": 50, ""kingdom"": { ""cities"": null } }")]
        public void Load_WithoutAKingdom_StartsAnEmptyOne_AndKeepsTheRest(string json)
        {
            var ledger = Load(json);

            Assert.AreEqual(50, ledger.Gold);
            Assert.IsEmpty(ledger.Kingdom.Cities);
            Assert.AreEqual(0, ledger.Kingdom.Xp);
            Assert.IsNull(ledger.Kingdom.FurthestRegionId);
        }

        [Test]
        public void Load_DamagedCities_AreSkipped_AndTheRestLoad()
        {
            var kingdom = Load(@"{ ""kingdom"": { ""xp"": 75.0, ""furthestRegionId"": "" "", ""cities"": [
                null,
                { ""regionId"": ""valley"", ""spot"": 0 },
                { ""cityId"": ""a"", ""spot"": 0 },
                { ""cityId"": ""b"", ""regionId"": ""valley"" },
                { ""cityId"": ""c"", ""regionId"": ""valley"", ""spot"": -2 },
                { ""cityId"": ""mill"",    ""regionId"": ""valley"", ""spot"": 2.0 },
                { ""cityId"": ""harbour"", ""regionId"": ""valley"", ""spot"": 2 },
                { ""cityId"": ""mill"",    ""regionId"": ""valley"", ""spot"": 3 } ] } }").Kingdom;

            Assert.AreEqual(1, kingdom.Cities.Count, "One city per spot, one spot per city.");
            Assert.AreEqual("mill", kingdom.Cities[0].CityId);
            Assert.AreEqual(2, kingdom.Cities[0].Spot);
            Assert.AreEqual(75, kingdom.Xp);
            Assert.IsNull(kingdom.FurthestRegionId);
        }

        [TestCase(-500, 0)]
        [TestCase(long.MaxValue, KingdomState.MaxXp)]
        public void Load_XpOutOfRange_IsClamped(long saved, long expected)
        {
            _ledger.LoadFromDto(new LedgerStateDto { Kingdom = new KingdomStateDto { Xp = saved } });

            Assert.AreEqual(expected, _ledger.Kingdom.Xp);
        }

        private static StandingCity City(string id, int spot) => new StandingCity(id, "valley", spot);

        private static KingdomLedger Load(string json)
        {
            var ledger = new KingdomLedger(new EventBus());
            ledger.LoadFromDto(Newtonsoft.Json.JsonConvert.DeserializeObject<LedgerStateDto>(json));
            return ledger;
        }
    }
}
