using System;
using UnityEngine;

namespace KingdomRuler.Modules.Economy.UI
{
    /// <summary>What one business's panel draws, already localized and abbreviated.</summary>
    /// <remarks>
    /// <see cref="IEquatable{T}"/> because the open panel re-reads it several times a second and
    /// redraws only on a change; the default struct comparison would box and reflect on every read.
    /// </remarks>
    public readonly struct BusinessPopupData : IEquatable<BusinessPopupData>
    {
        /// <summary>Null while art is outstanding; the panel hides the slot.</summary>
        public readonly Sprite Artwork;
        public readonly string Name;
        public readonly string Flavor;

        /// <summary>"12 owned".</summary>
        public readonly string OwnedText;

        /// <summary>"+720 per hour", and with a bonus "+735 per hour (+2.1% bonus)".</summary>
        public readonly string RateText;

        public readonly long   Stored;
        public readonly long   Capacity;
        public readonly string StoredText;
        public readonly string CapacityText;

        /// <summary>The storage holds gold: Collect is active.</summary>
        public readonly bool CanCollect;

        /// <summary>The price of the next unit; null when no more can be bought.</summary>
        public readonly string Price;

        /// <summary>The gold covers the price. When it does not, Buy stays tappable — it offers the crystal top-up — and the price is only drawn muted.</summary>
        public readonly bool Affords;

        /// <summary>"Maximum owned" when no more can be bought, shown instead of the Buy button; otherwise null.</summary>
        public readonly string MaxedText;

        public BusinessPopupData(
            Sprite artwork, string name, string flavor, string ownedText, string rateText,
            long stored, long capacity, string storedText, string capacityText, bool canCollect,
            string price, bool affords, string maxedText)
        {
            Artwork      = artwork;
            Name         = name;
            Flavor       = flavor;
            OwnedText    = ownedText;
            RateText     = rateText;
            Stored       = stored;
            Capacity     = capacity;
            StoredText   = storedText;
            CapacityText = capacityText;
            CanCollect   = canCollect;
            Price        = price;
            Affords      = affords;
            MaxedText    = maxedText;
        }

        /// <summary><see cref="Stored"/> / <see cref="Capacity"/>, 0..1.</summary>
        public float Fill => Capacity > 0 ? Mathf.Clamp01((float)((double)Stored / Capacity)) : 0f;

        public bool Equals(BusinessPopupData other) =>
            Artwork == other.Artwork && Name == other.Name && Flavor == other.Flavor
            && OwnedText == other.OwnedText && RateText == other.RateText
            && Stored == other.Stored && Capacity == other.Capacity
            && StoredText == other.StoredText && CapacityText == other.CapacityText
            && CanCollect == other.CanCollect
            && Price == other.Price && Affords == other.Affords && MaxedText == other.MaxedText;

        public override bool Equals(object obj) => obj is BusinessPopupData other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Name, Stored, Capacity, OwnedText, Price);
    }
}
