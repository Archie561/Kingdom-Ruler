using System.Collections.Generic;
using UnityEngine;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>One city of the region's list, already localized.</summary>
    public readonly struct CityRowViewData
    {
        /// <summary>Null while art is outstanding.</summary>
        public readonly Sprite Illustration;

        public readonly string Name;
        public readonly CityTier Tier;
        public readonly string PopulationText;
        public readonly string XpText;

        /// <summary>It stands in the region already, so it cannot be built a second time.</summary>
        public readonly bool IsBuilt;

        /// <summary>Gold first, then trade resources, then characteristic levels.</summary>
        public readonly IReadOnlyList<CostLineViewData> Cost;

        public CityRowViewData(Sprite illustration, string name, CityTier tier, string populationText, string xpText,
                               bool isBuilt, IReadOnlyList<CostLineViewData> cost)
        {
            Illustration   = illustration;
            Name           = name;
            Tier           = tier;
            PopulationText = populationText;
            XpText         = xpText;
            IsBuilt        = isBuilt;
            Cost           = cost;
        }
    }
}
