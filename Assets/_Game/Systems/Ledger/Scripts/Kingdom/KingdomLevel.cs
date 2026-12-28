namespace KingdomRuler.Systems.Ledger
{
    /// <summary>A kingdom level and the progress toward the next one, as <see cref="KingdomLevelCurve"/> works it out.</summary>
    public readonly struct KingdomLevel
    {
        /// <summary>The level the player sees, from 1. There is no highest one (GDD §9).</summary>
        public readonly int Number;

        public readonly long XpIntoLevel;

        /// <summary>What this whole level takes, always more than <see cref="XpIntoLevel"/>.</summary>
        public readonly long XpRequired;

        public KingdomLevel(int number, long xpIntoLevel, long xpRequired)
        {
            Number      = number;
            XpIntoLevel = xpIntoLevel;
            XpRequired  = xpRequired;
        }
    }
}
