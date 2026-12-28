using System;

namespace KingdomRuler.Systems.Ledger
{
    /// <summary>One city standing in the kingdom, and the building spot it stands on.</summary>
    /// <remarks>
    /// Known by id only: a city's name, cost and population belong to Cities (<c>ARCHITECTURE.md</c> §4.3).
    /// The spot is kept because any city can be built on any spot of its region (GDD §9), so nothing else tells
    /// where it stands.
    /// </remarks>
    public sealed class StandingCity
    {
        public string CityId   { get; }
        public string RegionId { get; }

        /// <summary>The spot's place in its region's list, from 0.</summary>
        public int Spot { get; }

        public StandingCity(string cityId, string regionId, int spot)
        {
            if (string.IsNullOrWhiteSpace(cityId))   throw new ArgumentException("A city needs an id.", nameof(cityId));
            if (string.IsNullOrWhiteSpace(regionId)) throw new ArgumentException("A region needs an id.", nameof(regionId));
            if (spot < 0) throw new ArgumentOutOfRangeException(nameof(spot), spot, "Spots are counted from 0.");

            CityId   = cityId;
            RegionId = regionId;
            Spot     = spot;
        }
    }
}
