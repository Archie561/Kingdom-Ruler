namespace KingdomRuler.Systems.ResourceHeader
{
    /// <summary>
    /// The header's text, all of it built in code: one tooltip is filled for whichever item was tapped.
    /// Characteristic and trade resource names are not here; they come from their registries. Public so
    /// <c>ResourceHeaderTextTests</c> checks the String Table through these same constants.
    /// </summary>
    public static class ResourceHeaderUIText
    {
        public const string StringTable = "ResourceHeaderUITable";

        public const string Characteristics = "ui.characteristics";

        /// <summary>{0} = the sum of all six levels.</summary>
        public const string TotalLevel = "ui.total_level";

        public const string TradeResources = "ui.trade_resources";

        /// <summary>A full warehouse. {0} = stock, {1} = capacity.</summary>
        public const string StockFull = "ui.stock_full";

        public const string Gold = "ui.gold";

        /// <summary>{0} = gold per hour, abbreviated.</summary>
        public const string GoldPerHour = "ui.gold_per_hour";

        public const string GoldHint = "ui.gold_hint";

        public const string Crystals = "ui.crystals";
        public const string CrystalsHint = "ui.crystals_hint";

        /// <summary>Every key above, for <c>ResourceHeaderTextTests</c>. A new code-resolved key goes here too.</summary>
        public static readonly string[] AllKeys =
        {
            Characteristics, TotalLevel, TradeResources, StockFull,
            Gold, GoldPerHour, GoldHint, Crystals, CrystalsHint
        };
    }
}
