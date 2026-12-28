using System.Collections.Generic;
using UnityEngine;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>One region as the Kingdom screen draws it: the map, and the plate with its name and population.</summary>
    public readonly struct RegionViewData
    {
        /// <summary>Null while art is outstanding.</summary>
        public readonly Sprite Background;

        public readonly IReadOnlyList<BuildingSpotViewData> Spots;

        public readonly string Name;

        /// <summary>Population, 0..100.</summary>
        public readonly int Percent;

        /// <summary>Where the mark on the bar stands: the percentage that opens the next region. 0 for no mark.</summary>
        public readonly int MarkPercent;

        /// <summary>What the region is heading for: opening the next one, or 100%.</summary>
        public readonly string GoalText;

        public RegionViewData(Sprite background, IReadOnlyList<BuildingSpotViewData> spots, string name,
                              int percent, int markPercent, string goalText)
        {
            Background  = background;
            Spots       = spots;
            Name        = name;
            Percent     = percent;
            MarkPercent = markPercent;
            GoalText    = goalText;
        }
    }
}
