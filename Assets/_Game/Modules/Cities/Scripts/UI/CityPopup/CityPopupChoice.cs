namespace KingdomRuler.Modules.Cities.UI
{
    public enum CityPopupAction
    {
        Build,

        /// <summary>The price on one line of the cost was pressed.</summary>
        BuyMissing,

        Demolish
    }

    /// <summary>What was pressed in the city window.</summary>
    public readonly struct CityPopupChoice
    {
        public readonly CityPopupAction Action;

        /// <summary>The line whose missing part the player wants to buy. Only for <see cref="CityPopupAction.BuyMissing"/>.</summary>
        public readonly CostItem Item;

        public CityPopupChoice(CityPopupAction action, CostItem item = default)
        {
            Action = action;
            Item   = item;
        }
    }
}
