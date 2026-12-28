using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using KingdomRuler.Modules.Cities;

namespace KingdomRuler.Tests.EditMode.Modules.Cities
{
    [TestFixture]
    public sealed class RegionPopulationTests
    {
        private readonly List<Object> _assets = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in _assets) Object.DestroyImmediate(asset);
            _assets.Clear();
        }

        [Test]
        public void Highest_IsEveryExpensiveCityTogether()
        {
            var region = Region(City(CityTier.Cheap, 60), City(CityTier.Medium, 90), City(CityTier.Expensive, 110),
                                City(CityTier.Expensive, 130));

            Assert.AreEqual(240, RegionPopulation.Highest(region));
        }

        [TestCase(0,   0)]
        [TestCase(100, 50)]
        [TestCase(199, 99)]    // almost perfect is not perfect
        [TestCase(200, 100)]
        [TestCase(500, 100)]
        public void Percent_IsAShareOfTheHighest_RoundedDown(long population, int expected)
        {
            Assert.AreEqual(expected, RegionPopulation.Percent(Region(City(CityTier.Expensive, 200)), population));
        }

        [Test]
        public void ARegionWithoutExpensiveCities_StaysAtZero()
        {
            Assert.AreEqual(0, RegionPopulation.Percent(Region(City(CityTier.Cheap, 60)), 60));
        }

        private RegionDefinition Region(params CityDefinition[] cities)
        {
            var region = ScriptableObject.CreateInstance<RegionDefinition>();
            region.Cities = cities;
            _assets.Add(region);
            return region;
        }

        private CityDefinition City(CityTier tier, int population)
        {
            var city = ScriptableObject.CreateInstance<CityDefinition>();
            city.Tier       = tier;
            city.Population = population;
            _assets.Add(city);
            return city;
        }
    }
}
