using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Modules.RandomOccurrences.UI
{
    /// <summary>One line of what a letter gave or took: "+6 Wood", or "4 Wood lost: the warehouse is full".</summary>
    public readonly struct ChangeLineViewData
    {
        public readonly string Text;

        /// <summary>
        /// What flies to the header (plus) or drops from it (minus). 0 for what did not fit: the player never had it.
        /// </summary>
        public readonly long Amount;

        /// <summary>Null when the line is not about a trade resource.</summary>
        public readonly TradeResourceType? TradeResource;

        /// <summary>Null when the line is not about a characteristic. Neither of the two: gold.</summary>
        public readonly CharacteristicType? Characteristic;

        public bool IsGain => Amount > 0;

        /// <summary>A line about gold.</summary>
        public ChangeLineViewData(string text, long gold) : this(text, gold, null, null) { }

        public ChangeLineViewData(string text, long amount, TradeResourceType type) : this(text, amount, type, null) { }

        public ChangeLineViewData(string text, long amount, CharacteristicType type) : this(text, amount, null, type) { }

        private ChangeLineViewData(string text, long amount, TradeResourceType? tradeResource, CharacteristicType? characteristic)
        {
            Text           = text;
            Amount         = amount;
            TradeResource  = tradeResource;
            Characteristic = characteristic;
        }
    }
}
