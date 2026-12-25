namespace KingdomRuler.Systems.ResourceHeader
{
    /// <summary>The header's four items, in display order (GDD §13).</summary>
    public enum HeaderItem
    {
        /// <summary>The sum of all six characteristic levels.</summary>
        Characteristics,

        /// <summary>The total stock of all six trade resources.</summary>
        TradeResources,

        Gold,
        Crystals
    }
}
