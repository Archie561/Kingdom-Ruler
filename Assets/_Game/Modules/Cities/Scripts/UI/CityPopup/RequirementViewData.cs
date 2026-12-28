using System;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>One thing a city asks for, what the player still lacks of it, and what that costs in crystals.</summary>
    public readonly struct RequirementViewData : IEquatable<RequirementViewData>
    {
        public readonly CostItem         Item;
        public readonly CostLineViewData Line;

        /// <summary>
        /// "Missing: 30", the player's level for a characteristic, or that the warehouse is too small. Null when nothing
        /// is missing.
        /// </summary>
        public readonly string MissingText;

        /// <summary>Crystals for the missing part. Null when nothing is missing, or when it is not for sale.</summary>
        public readonly string PriceText;

        public bool IsMet => MissingText == null;

        public RequirementViewData(CostItem item, CostLineViewData line, string missingText, string priceText)
        {
            Item        = item;
            Line        = line;
            MissingText = missingText;
            PriceText   = priceText;
        }

        public bool Equals(RequirementViewData other) =>
            Line.Icon == other.Line.Icon && Line.Text == other.Line.Text && MissingText == other.MissingText
            && PriceText == other.PriceText;

        public override bool Equals(object obj) => obj is RequirementViewData other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Line.Text, MissingText, PriceText);
    }
}
