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

        // ── What a region grants, below that ──────────────────────────────────────

        /// <summary>{0} = the kind of bonus, {1} = its size now, {2} = its size at 100%.</summary>
        public const string Bonus = "ui.region.bonus";

        /// <summary>At 100%. {0} = the kind of bonus, {1} = its size.</summary>
        public const string BonusPerfect = "ui.region.bonus_perfect";

        /// <summary>What a locked region will bring. {0} = the kind of bonus, {1} = its size at 100%.</summary>
        public const string BonusLocked = "ui.region.bonus_locked";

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

        /// <summary>
        /// Instead of what is missing, when crystals cannot help: the warehouse has to be upgraded first. {0} = the units
        /// it holds.
        /// </summary>
        public const string WarehouseTooSmall = "ui.cost.warehouse_too_small";

        // ── Buying what is missing ────────────────────────────────────────────────

        public const string BuyTitle = "ui.buy.title";

        /// <summary>{0} = gold, {1} = crystals.</summary>
        public const string BuyGold = "ui.buy.gold";

        /// <summary>{0} = units, {1} = a trade resource, {2} = crystals.</summary>
        public const string BuyUnits = "ui.buy.units";

        /// <summary>{0} = a characteristic, {1} = the level reached, {2} = crystals.</summary>
        public const string BuyLevels = "ui.buy.levels";

        /// <summary>Added to a confirmation the player cannot afford; Confirm is inactive.</summary>
        public const string NotEnoughCrystals = "ui.not_enough_crystals";

        // ── Demolishing ───────────────────────────────────────────────────────────

        public const string DemolishTitle = "ui.demolish.title";

        /// <summary>{0} = the city, {1} = its population.</summary>
        public const string DemolishBody = "ui.demolish.body";

        // ── Banners ───────────────────────────────────────────────────────────────

        /// <summary>{0} = the level reached.</summary>
        public const string AnnounceLevel = "ui.announce.level";

        /// <summary>{0} = the region that opened.</summary>
        public const string AnnounceUnlocked = "ui.announce.unlocked";

        /// <summary>{0} = the region that reached 100%.</summary>
        public const string AnnouncePerfect = "ui.announce.perfect";

        /// <summary>Every key above, for <c>CitiesContentTests</c>. A new code-resolved key goes here too.</summary>
        public static readonly string[] AllKeys =
        {
            NextRegion, PerfectGoal, Perfect, Locked,
            Bonus, BonusPerfect, BonusLocked,
            CityXp, CostGold, CostUnits, CostLevel, Missing, CurrentLevel, WarehouseTooSmall,
            BuyTitle, BuyGold, BuyUnits, BuyLevels, NotEnoughCrystals,
            DemolishTitle, DemolishBody,
            AnnounceLevel, AnnounceUnlocked, AnnouncePerfect
        };
    }
}
