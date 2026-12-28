namespace KingdomRuler.Modules.Cities
{
    /// <summary>What building a city led to, so the screen can celebrate it. Everything is false when nothing was built.</summary>
    public readonly struct BuildResult
    {
        /// <summary>False when the build was refused; then nothing was paid either.</summary>
        public readonly bool Built;

        /// <summary>The city's XP raised the kingdom level, by one or more.</summary>
        public readonly bool LeveledUp;

        /// <summary>The city made its region perfect: 100% of its population.</summary>
        public readonly bool PerfectedRegion;

        /// <summary>The region this city unlocked, or null.</summary>
        public readonly RegionDefinition UnlockedRegion;

        public BuildResult(bool leveledUp, bool perfectedRegion, RegionDefinition unlockedRegion)
        {
            Built           = true;
            LeveledUp       = leveledUp;
            PerfectedRegion = perfectedRegion;
            UnlockedRegion  = unlockedRegion;
        }
    }
}
