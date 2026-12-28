namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>
    /// Text of the Kingdom screen built in code with no data asset behind it. Public so <c>CitiesContentTests</c>
    /// checks the String Table through these same constants. The names of regions and cities are content, in
    /// <see cref="CityDefinition.StringTable"/>.
    /// </summary>
    public static class CitiesUIText
    {
        public const string StringTable = "CitiesUITable";

        // ── What a region is heading for, under its bar ───────────────────────────

        /// <summary>{0} = the region that opens next, {1} = the population it takes, in percent.</summary>
        public const string NextRegion = "ui.region.next";

        /// <summary>The next region is open already, or there is none: what is left is 100%.</summary>
        public const string PerfectGoal = "ui.region.perfect_goal";

        /// <summary>The region is at 100%.</summary>
        public const string Perfect = "ui.region.perfect";

        /// <summary>
        /// What opens a locked region. {0} = the region before it, {1} = the population it takes there, in percent.
        /// </summary>
        public const string Locked = "ui.region.locked";

        /// <summary>Every key above, for <c>CitiesContentTests</c>. A new code-resolved key goes here too.</summary>
        public static readonly string[] AllKeys = { NextRegion, PerfectGoal, Perfect, Locked };
    }
}
