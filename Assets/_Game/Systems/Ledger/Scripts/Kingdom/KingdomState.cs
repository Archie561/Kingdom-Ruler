using System;
using System.Collections.Generic;

namespace KingdomRuler.Systems.Ledger
{
    /// <summary>
    /// What the player has built: the cities standing now, the furthest region unlocked and the kingdom's XP
    /// (GDD §9). Read-only outside <c>KingdomRuler.Systems</c>: every change goes through
    /// <see cref="KingdomLedger"/>.
    /// </summary>
    /// <remarks>
    /// <para>Here and not in Cities, because occurrences depend on which cities the player owns, and modules
    /// cannot ask each other (<c>ARCHITECTURE.md</c> §4.3). Cities is the only one that changes it.</para>
    ///
    /// <para><b>XP is stored, the level is not.</b> A rebuilt city grants its XP again, so the cities standing now
    /// cannot tell how much was earned. The level follows from the XP.</para>
    /// </remarks>
    public sealed class KingdomState
    {
        /// <summary>The most XP the kingdom can hold: far beyond play, and no longer to write than the most gold.</summary>
        public const long MaxXp = 999_999_999_999_999;

        private readonly List<StandingCity> _cities = new();

        public IReadOnlyList<StandingCity> Cities => _cities;

        /// <summary>Total XP earned. Never falls.</summary>
        public long Xp { get; private set; }

        public KingdomLevel Level => KingdomLevelCurve.LevelAt(Xp);

        /// <summary>
        /// The furthest region the player has unlocked, or null when it is still only the first one. Stored
        /// because an unlock outlives a demolish that drops the population again.
        /// </summary>
        public string FurthestRegionId { get; internal set; }

        public bool IsStanding(string cityId) => _cities.Exists(city => city.CityId == cityId);

        /// <summary>False, changing nothing, when the city already stands somewhere or its spot is taken.</summary>
        internal bool TryAdd(StandingCity city)
        {
            if (_cities.Exists(other => other.CityId == city.CityId
                                        || (other.RegionId == city.RegionId && other.Spot == city.Spot)))
                return false;

            _cities.Add(city);
            return true;
        }

        internal bool Remove(string cityId) => _cities.RemoveAll(city => city.CityId == cityId) > 0;

        internal void AddXp(long amount) => Xp += Math.Clamp(amount, 0L, MaxXp - Xp);
    }
}
