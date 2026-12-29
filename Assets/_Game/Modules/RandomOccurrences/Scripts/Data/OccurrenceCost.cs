using System;
using UnityEngine;

namespace KingdomRuler.Modules.RandomOccurrences
{
    /// <summary>What an option of a decision costs, in shares like <see cref="OccurrenceEffects"/>.</summary>
    /// <remarks>No characteristics: they are levels the player has reached, not something to pay with.</remarks>
    [Serializable]
    public sealed class OccurrenceCost
    {
        [Tooltip("Percent of one hour of the player's income: 100 is one hour.")]
        [Min(0)]
        public int GoldPercent;

        [Tooltip("Percent of each resource's warehouse capacity.")]
        public TradeResourceShare[] TradeResources = Array.Empty<TradeResourceShare>();

        public bool IsFree => GoldPercent == 0 && TradeResources.Length == 0;
    }
}
