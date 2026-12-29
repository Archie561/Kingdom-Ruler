namespace KingdomRuler.Modules.Cities
{
    /// <summary>How large a region's bonus is (GDD §9). Pure and static.</summary>
    public static class RegionBonus
    {
        /// <summary>
        /// The bonus at a population of <paramref name="percent"/>, in hundredths of a percent: that share of the growing
        /// part, rounded down, and at 100 the perfect part on top.
        /// </summary>
        public static int At(RegionDefinition region, int percent) =>
            region.GrowingBonus * percent / 100 + (percent == 100 ? region.PerfectBonus : 0);
    }
}
