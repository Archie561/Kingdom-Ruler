namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>The kingdom's own numbers on the Kingdom screen. Numbers and not texts, so the screen can count up to them.</summary>
    public readonly struct KingdomViewData
    {
        /// <summary>The level and the progress to the next one in a single number: 3.25 is level 3 and a quarter.</summary>
        /// <remarks>So a gain of several levels is one count, and the bar fills and starts again on its way.</remarks>
        public readonly double LevelProgress;

        /// <summary>Everyone in the kingdom.</summary>
        public readonly long Population;

        public KingdomViewData(double levelProgress, long population)
        {
            LevelProgress = levelProgress;
            Population    = population;
        }
    }
}
