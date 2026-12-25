using System;
using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Systems.ResourceHeader
{
    /// <summary>
    /// One received amount on its way to its counter, split over a few icons. The Ledger already holds all of
    /// it; <see cref="InAir"/> is the part the counter must not show yet.
    /// </summary>
    public sealed class ResourceFlight
    {
        private const int MaxIcons = 7;

        public HeaderItem Item { get; }

        /// <summary>Which trade resource flies; null for anything else.</summary>
        public TradeResourceType? TradeResource { get; }

        /// <summary>Which characteristic the points are for; null for anything else.</summary>
        public CharacteristicType? Characteristic { get; }

        /// <summary>The characteristic without these points, shown until the first icon lands.</summary>
        public CharacteristicProgress Before { get; }

        /// <summary>How many icons fly: one per unit for a small amount, <see cref="MaxIcons"/> at most.</summary>
        public int IconCount { get; }

        /// <summary>What the icons still flying carry.</summary>
        public long InAir { get; private set; }

        public bool HasStartedLanding => _iconsInAir < IconCount;
        public bool IsOver            => _iconsInAir == 0;

        private int _iconsInAir;

        public ResourceFlight(HeaderItem item, long amount)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount), amount, "Only a received amount flies.");

            Item        = item;
            InAir       = amount;
            IconCount   = (int)Math.Min(amount, MaxIcons);
            _iconsInAir = IconCount;
        }

        public ResourceFlight(TradeResourceType tradeResource, long amount) : this(HeaderItem.TradeResources, amount)
        {
            TradeResource = tradeResource;
        }

        public ResourceFlight(CharacteristicType characteristic, long points, CharacteristicProgress before)
            : this(HeaderItem.Characteristics, points)
        {
            Characteristic = characteristic;
            Before         = before;
        }

        /// <summary>One icon lands and delivers its share.</summary>
        /// <remarks>
        /// The share is an even part of what is left, not of the whole amount: the last icon then takes
        /// everything that remains, so rounding can neither lose a unit nor add one.
        /// </remarks>
        public void LandNext()
        {
            if (IsOver) throw new InvalidOperationException("Every icon of this flight has landed.");

            InAir -= InAir / _iconsInAir;
            _iconsInAir--;
        }
    }
}
