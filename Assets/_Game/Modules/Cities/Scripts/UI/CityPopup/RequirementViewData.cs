using System;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>One thing a city asks for, and what the player still lacks of it.</summary>
    public readonly struct RequirementViewData : IEquatable<RequirementViewData>
    {
        public readonly CostLineViewData Line;

        /// <summary>"Missing: 30", or the player's level for a characteristic. Null when nothing is missing.</summary>
        public readonly string MissingText;

        public bool IsMet => MissingText == null;

        public RequirementViewData(CostLineViewData line, string missingText)
        {
            Line        = line;
            MissingText = missingText;
        }

        public bool Equals(RequirementViewData other) =>
            Line.Icon == other.Line.Icon && Line.Text == other.Line.Text && MissingText == other.MissingText;

        public override bool Equals(object obj) => obj is RequirementViewData other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Line.Text, MissingText);
    }
}
