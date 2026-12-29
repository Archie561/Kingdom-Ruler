namespace KingdomRuler.Systems.Bonuses
{
    /// <summary>What a passive bonus makes better (GDD §9, "Region bonus").</summary>
    /// <remarks>
    /// <para>Stored as a number on the region assets, so a value must never change its meaning.</para>
    ///
    /// <para>A new kind needs three things: a value here, its name in both languages (<see cref="BonusText"/>), and the
    /// place that reads its total from <see cref="ActiveBonuses"/>.</para>
    /// </remarks>
    public enum BonusType
    {
        /// <summary>Every business produces more gold.</summary>
        EconomyIncome = 1,

        /// <summary>Every accepted trade offer brings more units.</summary>
        TradeReceived = 2
    }
}
