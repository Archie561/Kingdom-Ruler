using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Modules.RandomOccurrences.UI
{
    /// <summary>One thing an option costs, already localized: "275" beside the gold icon, or "5 Leather".</summary>
    public readonly struct CostLineViewData
    {
        public readonly string Text;

        /// <summary>Null for gold.</summary>
        public readonly TradeResourceType? TradeResource;

        public CostLineViewData(string text, TradeResourceType? tradeResource)
        {
            Text          = text;
            TradeResource = tradeResource;
        }
    }
}
