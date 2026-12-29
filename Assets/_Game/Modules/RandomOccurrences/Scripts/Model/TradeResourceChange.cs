using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Modules.RandomOccurrences
{
    /// <summary>What an occurrence did to one trade resource.</summary>
    public readonly struct TradeResourceChange
    {
        public readonly TradeResourceType Type;

        /// <summary>What went into the warehouse, or with a minus what was taken from it.</summary>
        public readonly int Units;

        /// <summary>What did not fit into a full warehouse and is lost. The player has to be told (GDD §10).</summary>
        public readonly int Forfeited;

        public TradeResourceChange(TradeResourceType type, int units, int forfeited = 0)
        {
            Type      = type;
            Units     = units;
            Forfeited = forfeited;
        }
    }
}
