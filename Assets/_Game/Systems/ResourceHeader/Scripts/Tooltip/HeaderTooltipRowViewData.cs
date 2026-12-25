using UnityEngine;

namespace KingdomRuler.Systems.ResourceHeader
{
    /// <summary>One characteristic or one trade resource in the tooltip.</summary>
    public readonly struct HeaderTooltipRowViewData
    {
        /// <summary>Null while art is outstanding; the row hides the slot.</summary>
        public readonly Sprite Icon;

        public readonly string Name;

        /// <summary>The level, or "86 / 150".</summary>
        public readonly string Value;

        /// <summary>Progress to the next level, or how full the warehouse is. 0..1.</summary>
        public readonly float Fill;

        /// <summary>A warehouse with no room left, drawn as a warning. Never set for a characteristic.</summary>
        public readonly bool IsFull;

        public HeaderTooltipRowViewData(Sprite icon, string name, string value, float fill, bool isFull = false)
        {
            Icon   = icon;
            Name   = name;
            Value  = value;
            Fill   = fill;
            IsFull = isFull;
        }
    }
}
