using UnityEngine;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>One building spot on the map, empty or with its city.</summary>
    public readonly struct BuildingSpotViewData
    {
        /// <summary>From the middle of the region's background, in canvas units.</summary>
        public readonly Vector2 Position;

        public readonly bool HasCity;

        /// <summary>The city's map icon. Null on an empty spot, and while art is outstanding.</summary>
        public readonly Sprite CityIcon;

        public BuildingSpotViewData(Vector2 position, bool hasCity, Sprite cityIcon)
        {
            Position = position;
            HasCity  = hasCity;
            CityIcon = cityIcon;
        }
    }
}
