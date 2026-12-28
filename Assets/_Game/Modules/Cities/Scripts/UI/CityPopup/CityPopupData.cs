using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>What <see cref="CityPopup"/> draws: one city, what it gives and what it asks for, already localized.</summary>
    /// <remarks>
    /// Compared line by line: the list is rebuilt on every read, so the default comparison (by reference) would redraw
    /// the window several times a second.
    /// </remarks>
    public readonly struct CityPopupData : IEquatable<CityPopupData>
    {
        /// <summary>Null while art is outstanding.</summary>
        public readonly Sprite Illustration;

        public readonly CityTier Tier;
        public readonly string Name;
        public readonly string Description;
        public readonly string PopulationText;
        public readonly string XpText;

        /// <summary>The city is on the map already: it can be demolished and not built.</summary>
        public readonly bool IsStanding;

        /// <summary>Gold first, then trade resources, then characteristic levels. None for a standing city.</summary>
        public readonly IReadOnlyList<RequirementViewData> Requirements;

        /// <summary>Nothing is missing.</summary>
        public bool CanBuild => Requirements.All(r => r.IsMet);

        public CityPopupData(Sprite illustration, CityTier tier, string name, string description, string populationText,
                             string xpText, bool isStanding, IReadOnlyList<RequirementViewData> requirements)
        {
            Illustration   = illustration;
            Tier           = tier;
            Name           = name;
            Description    = description;
            PopulationText = populationText;
            XpText         = xpText;
            IsStanding     = isStanding;
            Requirements   = requirements;
        }

        public bool Equals(CityPopupData other) =>
            Illustration == other.Illustration && Tier == other.Tier && Name == other.Name
            && Description == other.Description && PopulationText == other.PopulationText && XpText == other.XpText
            && IsStanding == other.IsStanding && Requirements.SequenceEqual(other.Requirements);

        public override bool Equals(object obj) => obj is CityPopupData other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Name, Requirements.Count);
    }
}
