using System;
using System.Collections.Generic;
using UnityEngine;

namespace KingdomRuler.Systems.Ledger
{
    /// <summary>
    /// Everything one thing asks for at once: gold, trade resources and characteristic levels (GDD §9). Authored on
    /// a content asset, and checked and paid through <see cref="KingdomLedger.MissingFrom"/> and
    /// <see cref="KingdomLedger.TrySpend"/>.
    /// </summary>
    /// <remarks>
    /// <see cref="UnitsOf"/> and <see cref="LevelOf"/> are what decides, never a single line: an asset may name a
    /// resource twice, and two lines checked one by one could both pass on stock that covers only one of them.
    /// </remarks>
    [Serializable]
    public sealed class ResourceCost
    {
        [Tooltip("Whole gold. Spent.")]
        [SerializeField] private long _gold;

        [Tooltip("Whole units of each trade resource. Spent.")]
        [SerializeField] private TradeResourceUnits[] _tradeResources = Array.Empty<TradeResourceUnits>();

        [Tooltip("The lowest level of each characteristic. Only checked, never spent.")]
        [SerializeField] private RequiredLevel[] _levels = Array.Empty<RequiredLevel>();

        public ResourceCost(long gold, TradeResourceUnits[] tradeResources = null, RequiredLevel[] levels = null)
        {
            _gold           = gold;
            _tradeResources = tradeResources ?? Array.Empty<TradeResourceUnits>();
            _levels         = levels         ?? Array.Empty<RequiredLevel>();
        }

        public long Gold => Math.Max(0L, _gold);

        /// <summary>The lines as authored, for display in their order.</summary>
        public IReadOnlyList<TradeResourceUnits> TradeResources => _tradeResources;

        /// <summary>The lines as authored, for display in their order.</summary>
        public IReadOnlyList<RequiredLevel> Levels => _levels;

        /// <summary>No gold and no lines. Of what <see cref="KingdomLedger.MissingFrom"/> returns: nothing is missing.</summary>
        public bool IsEmpty => Gold == 0 && _tradeResources.Length == 0 && _levels.Length == 0;

        /// <summary>Units of <paramref name="type"/> in total; 0 when it is not asked for.</summary>
        public int UnitsOf(TradeResourceType type)
        {
            long total = 0;
            foreach (var line in _tradeResources)
                if (line.Type == type) total += Math.Max(0, line.Units);
            return (int)Math.Min(total, int.MaxValue);
        }

        /// <summary>The level <paramref name="type"/> must have reached; 0 when it is not asked for.</summary>
        public int LevelOf(CharacteristicType type)
        {
            int highest = 0;
            foreach (var line in _levels)
                if (line.Type == type) highest = Math.Max(highest, line.Level);
            return highest;
        }
    }
}
