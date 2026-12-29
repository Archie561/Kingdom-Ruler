using System;
using System.Collections.Generic;
using System.Linq;

namespace KingdomRuler.Modules.RandomOccurrences.UI
{
    /// <summary>One answer to a decision: what its button says and what it costs, already localized.</summary>
    /// <remarks>What comes of it is not here: the player learns it only after choosing (GDD §10).</remarks>
    public readonly struct DecisionOptionViewData : IEquatable<DecisionOptionViewData>
    {
        public readonly string Text;

        /// <summary>Gold first, then trade resources. Empty for a free option.</summary>
        public readonly IReadOnlyList<CostLineViewData> Costs;

        /// <summary>The player has all of <see cref="Costs"/>.</summary>
        public readonly bool CanAfford;

        public DecisionOptionViewData(string text, IReadOnlyList<CostLineViewData> costs, bool canAfford)
        {
            Text      = text;
            Costs     = costs;
            CanAfford = canAfford;
        }

        public bool Equals(DecisionOptionViewData other) =>
            Text == other.Text && CanAfford == other.CanAfford && Costs.SequenceEqual(other.Costs);

        public override bool Equals(object obj) => obj is DecisionOptionViewData other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Text, CanAfford, Costs.Count);
    }
}
