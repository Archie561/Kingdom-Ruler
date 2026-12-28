namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>The kingdom's own numbers on the Kingdom screen: its level and everyone in it.</summary>
    public readonly struct KingdomViewData
    {
        public readonly int Level;

        /// <summary>Progress to the next level, 0..1.</summary>
        public readonly float LevelFill;

        /// <summary>Everyone in the kingdom, abbreviated.</summary>
        public readonly string PopulationText;

        public KingdomViewData(int level, float levelFill, string populationText)
        {
            Level          = level;
            LevelFill      = levelFill;
            PopulationText = populationText;
        }
    }
}
