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

        // ── The city list and the city window ─────────────────────────────────────────────────────────

        /// <summary>{0} = the XP a city grants.</summary>
        public const string CityXp = "ui.city.xp";

        /// <summary>{0} = an amount of gold.</summary>
        public const string CostGold = "ui.cost.gold";

        /// <summary>{0} = a trade resource, {1} = how many units of it.</summary>
        public const string CostUnits = "ui.cost.units";

        /// <summary>{0} = a characteristic, {1} = the level it must have reached.</summary>
        public const string CostLevel = "ui.cost.level";

        /// <summary>{0} = how much gold, or how many units, the player still lacks.</summary>
        public const string Missing = "ui.cost.missing";

        /// <summary>Beside a level that is not reached yet. {0} = the level the player has.</summary>
        public const string CurrentLevel = "ui.cost.current_level";

        /// <summary>Every key above, for <c>CitiesContentTests</c>. A new code-resolved key goes here too.</summary>
        public static readonly string[] AllKeys =
        {
            NextRegion, PerfectGoal, Perfect, Locked,
            CityXp, CostGold, CostUnits, CostLevel, Missing, CurrentLevel
        };
    }
}
