using System;
using UnityEngine;

namespace KingdomRuler.Modules.RandomOccurrences
{
    /// <summary>What an occurrence gives (plus) and takes (minus).</summary>
    /// <remarks>
    /// Shares and never amounts, so that one occurrence reads the same on the first day and on the hundredth (GDD §10).
    /// </remarks>
    [Serializable]
    public sealed class OccurrenceEffects
    {
        [Tooltip("Percent of one hour of the player's income: 100 is one hour, -50 takes half an hour.")]
        public int GoldPercent;

        [Tooltip("Percent of each resource's warehouse capacity.")]
        public TradeResourceShare[] TradeResources = Array.Empty<TradeResourceShare>();

        [Tooltip("Percent of the points each characteristic needs for its current level. A loss never costs a level.")]
        public CharacteristicShare[] Characteristics = Array.Empty<CharacteristicShare>();
    }
}
