using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>Which line of a city's cost is meant: a trade resource, a characteristic, or, with neither set, the gold.</summary>
    public readonly struct CostItem
    {
        public static readonly CostItem Gold = default;

        public readonly TradeResourceType?  TradeResource;
        public readonly CharacteristicType? Characteristic;

        public CostItem(TradeResourceType tradeResource)
        {
            TradeResource  = tradeResource;
            Characteristic = null;
        }

        public CostItem(CharacteristicType characteristic)
        {
            TradeResource  = null;
            Characteristic = characteristic;
        }
    }
}
