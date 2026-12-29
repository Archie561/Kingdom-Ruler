using System;
using UnityEngine;

namespace KingdomRuler.Modules.RandomOccurrences
{
    /// <summary>One answer to a decision: what it costs, which the player sees, and what comes of it, which they do not.</summary>
    [Serializable]
    public sealed class DecisionOption
    {
        [Tooltip("Paid before anything comes of it. Leave everything empty for a free option.")]
        public OccurrenceCost Cost = new();

        [Tooltip("What comes of it, good or bad. The cost is not repeated here.")]
        public OccurrenceEffects Effects = new();
    }
}
