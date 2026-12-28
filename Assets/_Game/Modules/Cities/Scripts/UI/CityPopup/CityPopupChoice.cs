namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>What was pressed in the city window: Build, or the price on one line of the cost.</summary>
    public readonly struct CityPopupChoice
    {
        public static readonly CityPopupChoice Build = default;

        /// <summary>The line whose missing part the player wants to buy; null for Build.</summary>
        public readonly CostItem? Buy;

        public CityPopupChoice(CostItem buy) => Buy = buy;
    }
}
