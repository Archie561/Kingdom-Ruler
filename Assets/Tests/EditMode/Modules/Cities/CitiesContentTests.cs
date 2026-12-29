using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using KingdomRuler.Modules.Cities;
using KingdomRuler.Modules.Cities.UI;
using KingdomRuler.Modules.Trade;
using KingdomRuler.Systems.Bonuses;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Tests.EditMode.Systems;

namespace KingdomRuler.Tests.EditMode.Modules.Cities
{
    /// <summary>
    /// Checks the <b>real</b> regions, cities and their text in the project, rather than data a test builds for itself.
    /// </summary>
    /// <remarks>
    /// A wiring mistake or a broken rule of GDD §9 fails; unfinished content — an untranslated entry, missing art —
    /// only warns (<c>ARCHITECTURE.md</c> §8).
    /// </remarks>
    public sealed class CitiesContentTests
    {
        private static readonly CityTier[] Tiers = { CityTier.Cheap, CityTier.Medium, CityTier.Expensive };

        private static CitiesConfig Config => ProjectAssets.TheOnly<CitiesConfig>();

        // ── Wiring ────────────────────────────────────────────────────────────────

        [Test]
        public void TheConfig_ListsRegions_AndNoListHasAnEmptySlot()
        {
            var config = Config;

            Assert.IsNotEmpty(config.Regions, "CitiesConfig lists no region, so there is no map.");
            CollectionAssert.AllItemsAreNotNull(config.Regions, "CitiesConfig.Regions has an empty slot.");
            foreach (var region in config.Regions)
                CollectionAssert.AllItemsAreNotNull(region.Cities, $"{region.name} has an empty slot in its cities.");
        }

        /// <summary>
        /// A region or city asset nobody lists never appears in the game, and a city in two regions could stand
        /// only in one of them.
        /// </summary>
        [Test]
        public void EveryRegionAndCityAsset_IsListedExactlyOnce()
        {
            var problems = new List<string>();
            foreach (var region in ProjectAssets.All<RegionDefinition>())
            {
                int times = Config.Regions.Count(r => r == region);
                if (times != 1) problems.Add($"{region.name} is on CitiesConfig {times} times.");
            }
            foreach (var city in ProjectAssets.All<CityDefinition>())
            {
                int times = Config.Regions.Sum(r => r.Cities.Count(c => c == city));
                if (times != 1) problems.Add($"{city.name} is in {times} regions.");
            }

            AssertNone(problems);
        }

        /// <summary>The id is the save key and the localization key, so a shared one mixes up two cities.</summary>
        [Test]
        public void EveryId_IsSetAndUnique()
        {
            var ids = Config.Regions.Select(r => r.RegionId).Concat(AllCities().Select(c => c.CityId)).ToList();

            Assert.IsFalse(ids.Any(string.IsNullOrWhiteSpace), "A region or a city has no id.");
            CollectionAssert.AllItemsAreUnique(ids);
        }

        [Test]
        public void EveryName_AndDescription_ExistsInEveryLocale()
        {
            var text = new LocalizationCheck(CityDefinition.StringTable);
            foreach (var region in Config.Regions) text.Require(region.NameKey);
            foreach (var city in AllCities())
            {
                text.Require(city.NameKey);
                text.Require(city.DescriptionKey);
            }
            text.Report();
        }

        [Test]
        public void EveryCodeResolvedMessage_ExistsInEveryLocale()
        {
            var text = new LocalizationCheck(CitiesUIText.StringTable);
            foreach (var key in CitiesUIText.AllKeys) text.Require(key);
            text.Report();
        }

        // ── The rules of GDD §9 ───────────────────────────────────────────────────

        [Test]
        public void EveryRegion_HasFiveToSevenSpots_AndAsManyCitiesOfEachTier()
        {
            var problems = new List<string>();
            foreach (var region in Config.Regions)
            {
                if (region.SpotCount < 5 || region.SpotCount > 7) problems.Add($"{region.name} has {region.SpotCount} spots.");
                foreach (var tier in Tiers)
                {
                    int count = region.Cities.Count(c => c.Tier == tier);
                    if (count != region.SpotCount) problems.Add($"{region.name}: {count} {tier} cities for {region.SpotCount} spots.");
                }
            }

            AssertNone(problems);
        }

        /// <summary>
        /// The guarantee: expensive cities are never needed to move on. Checked with the least populated cities, so a
        /// full region unlocks the next one whatever the player built in it.
        /// </summary>
        [Test]
        public void AnyFullRegion_UnlocksTheNextOne()
        {
            var config = Config;
            foreach (var region in config.Regions)
            {
                long smallest = region.Cities.Select(c => (long)c.Population).OrderBy(p => p).Take(region.SpotCount).Sum();
                int  percent  = RegionPopulation.Percent(region, smallest);

                Assert.GreaterOrEqual(percent, config.UnlockPercent, $"{region.name}, filled with its smallest cities.");
            }
        }

        [Test]
        public void EveryRegion_GrantsABonus_WithAPartForPerfection()
        {
            foreach (var region in Config.Regions)
            {
                Assert.IsTrue(Enum.IsDefined(typeof(BonusType), region.BonusType), $"{region.name}: no such kind of bonus.");
                Assert.Greater(region.GrowingBonus, 0, $"{region.name}: the growing part.");
                Assert.Greater(region.PerfectBonus, 0, $"{region.name}: the perfect part.");
            }
        }

        [Test]
        public void ADearerTier_CostsMore_AndGivesMore()
        {
            foreach (var region in Config.Regions)
            {
                for (int i = 1; i < Tiers.Length; i++)
                {
                    var lower  = region.Cities.Where(c => c.Tier == Tiers[i - 1]).ToList();
                    var higher = region.Cities.Where(c => c.Tier == Tiers[i]).ToList();
                    string where = $"{region.name}, {Tiers[i]} against {Tiers[i - 1]}: ";

                    Assert.Greater(higher.Min(c => c.Population), lower.Max(c => c.Population),   where + "population");
                    Assert.Greater(higher.Min(c => c.Xp),         lower.Max(c => c.Xp),           where + "XP");
                    Assert.Greater(higher.Min(c => c.Cost.Gold),  lower.Max(c => c.Cost.Gold),    where + "gold");
                    Assert.Greater(higher.Min(TotalUnits),        lower.Max(TotalUnits),          where + "trade resources");
                    Assert.GreaterOrEqual(higher.Min(TotalLevels), lower.Max(TotalLevels),        where + "levels");
                }
            }
        }

        [Test]
        public void Cities_AreListedCheapestFirst()
        {
            foreach (var region in Config.Regions)
                CollectionAssert.IsOrdered(region.Cities.Select(c => c.Cost.Gold), $"{region.name} is not in the order of its prices.");
        }

        /// <summary>
        /// A cost no player can ever pay would block a region for good. Crystals do not help: they never buy more than
        /// a warehouse holds.
        /// </summary>
        [Test]
        public void EveryCost_CanBePaid_AndFitsTheCityList()
        {
            var trade   = ProjectAssets.TheOnly<TradeConfig>();
            int largest = WarehouseCurve.Capacity(trade, WarehouseCurve.TopLevel(trade));

            var problems = new List<string>();
            foreach (var city in AllCities())
            {
                var cost = city.Cost;
                if (cost.Gold < 1 || cost.Gold > KingdomLedger.MaxGold) problems.Add($"{city.name}: {cost.Gold} gold.");
                if (cost.TradeResources.Count == 0) problems.Add($"{city.name} asks for no trade resource.");
                if (cost.Levels.Count == 0)         problems.Add($"{city.name} asks for no characteristic.");

                foreach (var line in cost.TradeResources)
                    if (line.Units < 1 || cost.UnitsOf(line.Type) > largest)
                        problems.Add($"{city.name}: {line.Units} {line.Type}, and the largest warehouse holds {largest}.");
                foreach (var line in cost.Levels)
                    if (line.Level < 1) problems.Add($"{city.name}: {line.Type} level {line.Level}.");

                int lines = 1 + cost.TradeResources.Count + cost.Levels.Count;
                if (lines > CityRowView.CostLineCount)
                    problems.Add($"{city.name} asks for {lines} things; the city list shows {CityRowView.CostLineCount}.");

                if (cost.TradeResources.Select(l => l.Type).Distinct().Count() != cost.TradeResources.Count
                    || cost.Levels.Select(l => l.Type).Distinct().Count() != cost.Levels.Count)
                    problems.Add($"{city.name} names something twice; the player would see two lines for it.");
            }

            AssertNone(problems);
        }

        /// <summary>
        /// GDD §9: spots stay on the part of the art every phone shows, clear of each other and of the screen's own
        /// parts: the header and the kingdom's level above, the region's plate and the tabs below, the waiting letter in
        /// the corner above the plate, and the column of dots on the right. The canvas is never less than 1080 × 1920 units (<c>ARCHITECTURE.md</c> §4.8).
        /// </summary>
        [Test]
        public void EverySpot_IsVisibleOnEveryScreen_AndApartFromTheOthers()
        {
            const float left = -430f, right = 390f, bottom = -460f, top = 480f, apart = 240f;

            var problems = new List<string>();
            foreach (var region in Config.Regions)
            {
                var spots = region.SpotPositions;
                for (int i = 0; i < spots.Length; i++)
                {
                    if (spots[i].x < left || spots[i].x > right || spots[i].y < bottom || spots[i].y > top)
                        problems.Add($"{region.name}: spot {i} at {spots[i]} is too close to an edge.");
                    if (spots[i].x > 285f && spots[i].y < -340f)
                        problems.Add($"{region.name}: spot {i} at {spots[i]} is under the waiting letter.");
                    for (int j = 0; j < i; j++)
                        if (Vector2.Distance(spots[i], spots[j]) < apart) problems.Add($"{region.name}: spots {j} and {i} overlap.");
                }
            }

            AssertNone(problems);
        }

        /// <summary>
        /// The canvas of a tablet or an open foldable is up to about 1680 wide (<c>ARCHITECTURE.md</c> §4.8). Narrower art
        /// would have to grow to cover it, and push the outer spots off the screen.
        /// </summary>
        [Test]
        public void EveryBackground_IsWideEnoughForATablet()
        {
            foreach (var region in Config.Regions.Where(r => r.Background != null))
            {
                var size = region.Background.rect.size;
                Assert.GreaterOrEqual(size.x / size.y, 1680f / 2400f, $"{region.name}'s background is {size.x} × {size.y}.");
            }
        }

        /// <summary>Missing art is normal mid-project: one grouped warning, never a failure.</summary>
        [Test]
        public void MissingArt_IsReportedNotFailed()
        {
            var missing = Config.Regions.Where(r => r.Background == null).Select(r => r.name)
                .Concat(AllCities().Where(c => c.Illustration == null || c.MapIcon == null).Select(c => c.name)).ToList();

            if (missing.Count > 0) Debug.LogWarning($"Cities: {missing.Count} without a picture — " + string.Join(", ", missing));
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        private static List<CityDefinition> AllCities() => Config.Regions.SelectMany(r => r.Cities).ToList();

        private static int TotalUnits(CityDefinition city)  => city.Cost.TradeResources.Sum(l => l.Units);
        private static int TotalLevels(CityDefinition city) => city.Cost.Levels.Sum(l => l.Level);

        private static void AssertNone(List<string> problems) => CollectionAssert.IsEmpty(problems, string.Join("\n", problems));
    }
}
