using System;
using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Modules.RandomOccurrences
{
    /// <summary>A share of one trade resource's warehouse capacity.</summary>
    [Serializable]
    public struct TradeResourceShare
    {
        public TradeResourceType Type;
        public int Percent;

        public TradeResourceShare(TradeResourceType type, int percent)
        {
            Type    = type;
            Percent = percent;
        }
    }
}
