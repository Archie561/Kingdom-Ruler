using System;

namespace KingdomRuler.Modules.Cities
{
    /// <summary>A region's population as a percentage (GDD §9). Pure and static.</summary>
    public static class RegionPopulation
    {
        /// <summary>
        /// The population of a perfect region: an expensive city on every spot. A region has exactly as many
        /// expensive cities as spots, so this is all of them together.
        /// </summary>
        public static long Highest(RegionDefinition region)
        {
            long total = 0;
            foreach (var city in region.Cities)
                if (city != null && city.Tier == CityTier.Expensive) total += city.Population;
            return total;
        }

        /// <summary>
        /// <paramref name="population"/> as a share of <see cref="Highest"/>, 0 to 100. Rounded down, so 100 means a
        /// perfect region and never almost one.
        /// </summary>
        public static int Percent(RegionDefinition region, long population)
        {
            long highest = Highest(region);
            return highest <= 0 ? 0 : (int)Math.Clamp(population * 100 / highest, 0, 100);
        }
    }
}
