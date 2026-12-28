using System;

namespace KingdomRuler.Systems.Ledger
{
    /// <summary>A number of whole units of one trade resource: one line of a <see cref="ResourceCost"/>.</summary>
    [Serializable]
    public struct TradeResourceUnits
    {
        public TradeResourceType Type;
        public int Units;

        public TradeResourceUnits(TradeResourceType type, int units)
        {
            Type  = type;
            Units = units;
        }
    }
}
