using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using UnityEngine;
using KingdomRuler.Modules.Cities;
using KingdomRuler.Modules.Cities.UI;
using KingdomRuler.Shared.Text;
using KingdomRuler.Systems.Events;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Tests.EditMode.Systems;

namespace KingdomRuler.Tests.EditMode.Modules.Cities
{
    /// <summary>What the Kingdom screen shows. The valley has two spots; two cheap cities open the mountains.</summary>
    [TestFixture]
    public sealed class CitiesPresenterTests
    {
        private readonly List<Object> _assets = new();

        private KingdomLedger           _ledger;
        private CitiesManager           _manager;
        private FakeLocalizationService _localization;
        private CitiesPresenter         _presenter;
        private CultureInfo             _culture;

        private RegionDefinition _valley, _mountains;
        private CityDefinition   _mill, _harbour, _palace, _abbey, _keep;

        [SetUp]
        public void SetUp()
        {
            // Numbers are formatted in the current culture; pin it so "12.3K" reads the same on every machine.
            _culture = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");

            _mill    = City("mill",    CityTier.Cheap,     6_000);
            _harbour = City("harbour", CityTier.Cheap,     6_000);
            _palace  = City("palace",  CityTier.Expensive, 10_000);
            _abbey   = City("abbey",   CityTier.Expensive, 10_000);
            _keep    = City("keep",    CityTier.Expensive, 5_000);

            _valley    = Region("valley",    new[] { new Vector2(-100, 200), new Vector2(150, -50) }, _mill, _harbour, _palace, _abbey);
            _mountains = Region("mountains", new[] { new Vector2(0, 0) }, _keep);

            _ledger       = new KingdomLedger(new EventBus());
            _localization = new FakeLocalizationService();
            _localization.Overrides[NumberSuffixes.StringTable + ":" + NumberSuffixes.ThousandKey] = "{0}K";
            CreatePresenter(_valley, _mountains);
        }

        [TearDown]
        public void TearDown()
        {
            _presenter.Dispose();
            foreach (var asset in _assets) Object.DestroyImmediate(asset);
            _assets.Clear();
            CultureInfo.CurrentCulture = _culture;
        }

        [Test]
        public void GetKingdom_ShowsTheLevelItsProgress_AndEveryone()
        {
            Build(_valley, 0, _mill, xp: 160);   // level 2 takes 100, and the next one 120
            Build(_mountains, 0, _keep, xp: 0);

            var kingdom = _presenter.GetKingdom();

            Assert.AreEqual(2, kingdom.Level);
            Assert.AreEqual(0.5f, kingdom.LevelFill, 1e-4f);
            Assert.AreEqual("11K", kingdom.PopulationText, "6,000 in one region and 5,000 in the other.");
        }

        [Test]
        public void TheRegion_ShowsItsSpots_WithTheCityThatStandsThere()
        {
            Build(_valley, 1, _mill);

            var region = Shown();

            Assert.AreEqual(Content("valley.name"), region.Name);
            Assert.AreEqual(30, region.Percent);
            Assert.AreEqual(2, region.Spots.Count);
            Assert.IsFalse(region.Spots[0].HasCity);
            Assert.IsNull(region.Spots[0].CityIcon);
            Assert.AreEqual(new Vector2(-100, 200), region.Spots[0].Position);
            Assert.IsTrue(region.Spots[1].HasCity);
            Assert.AreSame(_mill.MapIcon, region.Spots[1].CityIcon);
        }

        /// <summary>A city without a picture still takes its spot; it must not look empty.</summary>
        [Test]
        public void ACityWithoutAnIcon_StillTakesItsSpot()
        {
            _mill.MapIcon = null;
            Build(_valley, 0, _mill);

            Assert.IsTrue(Shown().Spots[0].HasCity);
        }

        // ── The goal under the bar ────────────────────────────────────────────────

        [Test]
        public void WhileTheNextRegionIsLocked_TheGoalIsToOpenIt_AndTheBarIsMarked()
        {
            var region = Shown();

            Assert.AreEqual(Text(CitiesUIText.NextRegion) + "(" + Content("mountains.name") + ",50)", region.GoalText);
            Assert.AreEqual(50, region.MarkPercent);
        }

        [Test]
        public void InTheLastRegion_TheGoalIsPerfection_ThenItIsReached()
        {
            CreatePresenter(_valley);
            Build(_valley, 0, _palace);

            Assert.AreEqual(Text(CitiesUIText.PerfectGoal), Shown().GoalText);
            Assert.AreEqual(0, Shown().MarkPercent, "Nothing is left to open.");

            Build(_valley, 1, _abbey);

            Assert.AreEqual(100, Shown().Percent);
            Assert.AreEqual(Text(CitiesUIText.Perfect), Shown().GoalText);
        }

        // ── Which region ──────────────────────────────────────────────────────────

        [Test]
        public void TheScreen_ShowsTheFurthestRegionUnlocked()
        {
            Assert.AreEqual(Content("valley.name"), Shown().Name);

            _ledger.SetFurthestRegion("mountains");

            Assert.AreEqual(Content("mountains.name"), Shown().Name);
        }

        [Test]
        public void WithNoRegionsAtAll_ThereIsNothingToShow_AndNothingFails()
        {
            CreatePresenter();

            Assert.IsFalse(_presenter.TryGetRegion(out _));
            Assert.AreEqual(1, _presenter.GetKingdom().Level);
        }

        [Test]
        public void ALanguageChange_AsksTheScreenToReadAgain_UntilDisposed()
        {
            int changes = 0;
            _presenter.StateChanged += () => changes++;

            _localization.RaiseLocaleChanged();
            Assert.AreEqual(1, changes);

            _presenter.Dispose();
            _localization.RaiseLocaleChanged();
            Assert.AreEqual(1, changes);
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        private RegionViewData Shown()
        {
            Assert.IsTrue(_presenter.TryGetRegion(out var region));
            return region;
        }

        private static string Text(string key)    => CitiesUIText.StringTable + ":" + key;
        private static string Content(string key) => CityDefinition.StringTable + ":" + key;

        private void CreatePresenter(params RegionDefinition[] regions)
        {
            _presenter?.Dispose();
            var config = ScriptableObject.CreateInstance<CitiesConfig>();
            config.Regions = regions;
            _assets.Add(config);

            _manager   = new CitiesManager(_ledger, new FakeClock(), config);
            _presenter = new CitiesPresenter(_manager, _localization);
        }

        /// <summary>Straight through the Ledger: what a city costs is not what these tests are about.</summary>
        private void Build(RegionDefinition region, int spot, CityDefinition city, long xp = 0) =>
            Assert.IsTrue(_ledger.AddCity(new StandingCity(city.CityId, region.RegionId, spot), xp));

        private CityDefinition City(string id, CityTier tier, int population)
        {
            var texture = new Texture2D(1, 1);
            var city    = ScriptableObject.CreateInstance<CityDefinition>();
            city.CityId     = id;
            city.Tier       = tier;
            city.Population = population;
            city.MapIcon    = Sprite.Create(texture, new Rect(0, 0, 1, 1), Vector2.zero);
            _assets.Add(city.MapIcon);
            _assets.Add(texture);
            _assets.Add(city);
            return city;
        }

        private RegionDefinition Region(string id, Vector2[] spots, params CityDefinition[] cities)
        {
            var region = ScriptableObject.CreateInstance<RegionDefinition>();
            region.RegionId      = id;
            region.SpotPositions = spots;
            region.Cities        = cities;
            _assets.Add(region);
            return region;
        }
    }
}
