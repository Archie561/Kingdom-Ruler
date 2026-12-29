using System;
using System.Collections.Generic;
using UnityEngine;
using KingdomRuler.Systems.Bonuses;
using KingdomRuler.Systems.Clock;
using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Modules.Cities
{
    /// <summary>
    /// The Cities mechanic's entry point (GDD §9): which cities stand where, what a region's population is, which
    /// regions are open, and every Ledger transaction — building, demolishing and buying what a city still lacks. The
    /// only class in the module that touches the Ledger or the clock.
    /// </summary>
    /// <remarks>
    /// <para><b>It keeps no state of its own.</b> The standing cities, the furthest region and the XP are the Ledger's,
    /// because occurrences read them too (<c>ARCHITECTURE.md</c> §4.3), so they are saved with it. This class gives
    /// their ids a meaning through the content.</para>
    ///
    /// <para><b>Prices sit beside the charge.</b> Each purchase has its price, its check and its <c>TryBuy…</c> side by
    /// side, and every <c>TryBuy…</c> re-reads the price at the moment it charges, so the price shown is the price
    /// taken.</para>
    ///
    /// <para><b>Whoever decides from a trade amount settles regeneration first</b> (<c>ARCHITECTURE.md</c> §4.5), so
    /// every transaction here starts with that.</para>
    ///
    /// <para><b>Whatever changes the standing cities reports the region bonuses last</b>, once the kingdom is settled:
    /// subscribers of <see cref="ActiveBonuses"/> run inside that call.</para>
    /// </remarks>
    public sealed class CitiesManager
    {
        private readonly KingdomLedger _ledger;
        private readonly IClock        _clock;
        private readonly ActiveBonuses _bonuses;
        private readonly CitiesConfig  _config;

        private readonly List<RegionDefinition> _regions = new();
        private readonly Dictionary<string, CityDefinition>   _cityById       = new();
        private readonly Dictionary<string, RegionDefinition> _regionByCityId = new();

        public CitiesManager(KingdomLedger ledger, IClock clock, ActiveBonuses bonuses, CitiesConfig config)
        {
            _ledger  = ledger  ?? throw new ArgumentNullException(nameof(ledger));
            _clock   = clock   ?? throw new ArgumentNullException(nameof(clock));
            _bonuses = bonuses ?? throw new ArgumentNullException(nameof(bonuses));
            if (config == null) throw new ArgumentNullException(nameof(config));   // a UnityEngine.Object: not `??`
            _config = config;

            IndexContent();
        }

        // ── Lifecycle ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Bring a kingdom that was just loaded in line with the regions and cities in the game now. Call after the
        /// Ledger has loaded; a new game needs nothing: no city stands, so no region grants a bonus yet.
        /// </summary>
        /// <remarks>
        /// A city that is gone from the game, or whose spot is, leaves the kingdom with a warning. Its XP stays, as
        /// after a demolish. Then every region the cities have earned is unlocked, so a lowered threshold reaches
        /// existing saves. The region bonuses are not saved, so they are worked out here.
        /// </remarks>
        public void ReconcileLoadedKingdom()
        {
            // No content at all is a wiring mistake. Taking it at its word would empty the player's kingdom for good.
            if (_regions.Count == 0) return;

            foreach (var standing in new List<StandingCity>(_ledger.Kingdom.Cities))
            {
                if (_regionByCityId.TryGetValue(standing.CityId, out var region)
                    && region.RegionId == standing.RegionId && standing.Spot < region.SpotCount)
                    continue;

                Debug.LogWarning($"[CitiesManager] The save holds city '{standing.CityId}' on spot {standing.Spot} of " +
                                 $"'{standing.RegionId}', which no longer exists; removed.");
                _ledger.RemoveCity(standing.CityId);
            }

            UnlockEarnedRegions();
            ReportBonuses();
        }

        // ── The map ───────────────────────────────────────────────────────────────

        /// <summary>Every region, in map order.</summary>
        public IReadOnlyList<RegionDefinition> Regions => _regions;

        /// <summary>The place in <see cref="Regions"/> of the furthest one unlocked. Everything up to it is open.</summary>
        /// <remarks>
        /// A region where a city stands counts as unlocked whatever the save says, so a renamed or removed region can
        /// never lock the player out of what they built.
        /// </remarks>
        public int FurthestRegionIndex
        {
            get
            {
                int furthest = Math.Max(0, _regions.FindIndex(r => r.RegionId == _ledger.Kingdom.FurthestRegionId));
                foreach (var standing in _ledger.Kingdom.Cities)
                    furthest = Math.Max(furthest, _regions.FindIndex(r => r.RegionId == standing.RegionId));
                return furthest;
            }
        }

        public bool IsUnlocked(RegionDefinition region)
        {
            int index = _regions.IndexOf(region);
            return index >= 0 && index <= FurthestRegionIndex;
        }

        /// <summary>The population, in percent, at which a region unlocks the next one.</summary>
        public int UnlockPercent => _config.UnlockPercent;

        /// <summary>The city on a spot, or null when it is empty.</summary>
        public CityDefinition CityOn(RegionDefinition region, int spot)
        {
            foreach (var standing in _ledger.Kingdom.Cities)
                if (standing.RegionId == region.RegionId && standing.Spot == spot) return Find(standing.CityId);
            return null;
        }

        public bool IsStanding(CityDefinition city) => _ledger.Kingdom.IsStanding(city.CityId);

        // ── Population and level ──────────────────────────────────────────────────

        public long PopulationOf(RegionDefinition region)
        {
            long total = 0;
            foreach (var standing in _ledger.Kingdom.Cities)
                if (standing.RegionId == region.RegionId) total += Find(standing.CityId)?.Population ?? 0;
            return total;
        }

        /// <summary>0 to 100. 100 is a perfect region: an expensive city on every spot.</summary>
        public int PopulationPercentOf(RegionDefinition region) => RegionPopulation.Percent(region, PopulationOf(region));

        /// <summary>Everyone in the kingdom.</summary>
        public long TotalPopulation
        {
            get
            {
                long total = 0;
                foreach (var region in _regions) total += PopulationOf(region);
                return total;
            }
        }

        public KingdomLevel Level => _ledger.Kingdom.Level;

        // ── Building and demolishing ──────────────────────────────────────────────

        /// <summary>
        /// Whether a city may be built on a spot, whatever it costs: its region is open, the spot is empty, and the
        /// city does not stand somewhere already.
        /// </summary>
        public bool CanStandOn(RegionDefinition region, int spot, CityDefinition city) =>
            region != null && city != null
            && IsUnlocked(region)
            && spot >= 0 && spot < region.SpotCount
            && RegionOf(city) == region
            && !IsStanding(city)
            && CityOn(region, spot) == null;

        /// <summary>What the player still lacks for a city. Empty when it can be paid.</summary>
        public ResourceCost MissingFor(CityDefinition city) => _ledger.MissingFrom(city.Cost);

        /// <summary>The level the player has in a characteristic.</summary>
        public int LevelOf(CharacteristicType type) => _ledger.GetCharacteristic(type).Level;

        /// <summary>
        /// Build a city: pay its whole cost and place it, which grants its XP and may unlock the next region. Refused,
        /// changing nothing, when anything is missing or it may not stand there.
        /// </summary>
        public BuildResult TryBuild(RegionDefinition region, int spot, CityDefinition city)
        {
            SettleRegeneration();
            if (!CanStandOn(region, spot, city) || !_ledger.TrySpend(city.Cost)) return default;

            int levelBefore    = Level.Number;
            int furthestBefore = FurthestRegionIndex;

            // Cannot fail: CanStandOn has checked the same things.
            _ledger.AddCity(new StandingCity(city.CityId, region.RegionId, spot), city.Xp);
            UnlockEarnedRegions();

            ReportBonuses();

            return new BuildResult(
                leveledUp:       Level.Number > levelBefore,
                perfectedRegion: PopulationPercentOf(region) == 100,
                unlockedRegion:  FurthestRegionIndex > furthestBefore ? _regions[FurthestRegionIndex] : null);
        }

        /// <summary>
        /// Demolish a city: its spot is free and its population gone, and the region's bonus drops with it, while its XP
        /// and every unlocked region stay. Free, and refunds nothing (GDD §9). False when it does not stand.
        /// </summary>
        public bool TryDemolish(CityDefinition city)
        {
            if (city == null || !_ledger.RemoveCity(city.CityId)) return false;

            ReportBonuses();
            return true;
        }

        // ── Buying the missing gold ───────────────────────────────────────────────

        /// <summary>Crystals for exactly the gold a city still lacks; 0 when none is missing.</summary>
        public long MissingGoldPrice(CityDefinition city) => _ledger.CrystalPriceOfGold(MissingFor(city).Gold);

        public bool CanBuyMissingGold(CityDefinition city) => CanPay(MissingGoldPrice(city));

        /// <returns>The gold added to the balance; 0 when refused.</returns>
        public long TryBuyMissingGold(CityDefinition city)
        {
            long gold = MissingFor(city).Gold;
            return TryPay(MissingGoldPrice(city)) ? _ledger.AddGold(gold) : 0;
        }

        // ── Buying missing units of a trade resource ──────────────────────────────

        /// <summary>
        /// Whether the warehouse can hold everything a city asks for of a resource. While it cannot, the warehouse has
        /// to be upgraded first, and crystals do not change that (GDD §9).
        /// </summary>
        public bool FitsWarehouse(CityDefinition city, TradeResourceType type) =>
            city.Cost.UnitsOf(type) <= WarehouseCapacity(type);

        /// <summary>How many units of a resource its warehouse holds at most.</summary>
        public int WarehouseCapacity(TradeResourceType type) => _ledger.GetTradeResource(type).Capacity;

        /// <summary>Crystals for exactly the units a city still lacks; 0 when none is missing.</summary>
        public long MissingUnitsPrice(CityDefinition city, TradeResourceType type) =>
            _ledger.CrystalPriceOfTradeResources(MissingFor(city).UnitsOf(type));

        public bool CanBuyMissingUnits(CityDefinition city, TradeResourceType type) =>
            FitsWarehouse(city, type) && CanPay(MissingUnitsPrice(city, type));

        /// <returns>The units added to the warehouse; 0 when refused.</returns>
        public int TryBuyMissingUnits(CityDefinition city, TradeResourceType type)
        {
            SettleRegeneration();
            if (!FitsWarehouse(city, type)) return 0;

            int units = MissingFor(city).UnitsOf(type);
            return TryPay(MissingUnitsPrice(city, type)) ? _ledger.AddTradeResource(type, units) : 0;
        }

        // ── Buying missing characteristic levels ──────────────────────────────────

        /// <summary>
        /// Crystals to bring a characteristic to the level a city asks for, all missing levels together; 0 when it is
        /// there already.
        /// </summary>
        public long MissingLevelsPrice(CityDefinition city, CharacteristicType type) =>
            _ledger.CrystalPriceOfLevel(type, city.Cost.LevelOf(type));

        public bool CanBuyMissingLevels(CityDefinition city, CharacteristicType type) => CanPay(MissingLevelsPrice(city, type));

        public bool TryBuyMissingLevels(CityDefinition city, CharacteristicType type)
        {
            if (!TryPay(MissingLevelsPrice(city, type))) return false;

            while (_ledger.GetCharacteristic(type).Level < city.Cost.LevelOf(type))
                _ledger.AddCharacteristicPoints(type, _ledger.PointsRemainingForNextLevel(type));
            return true;
        }

        // ── Private ───────────────────────────────────────────────────────────────

        private bool CanPay(long crystals) => crystals > 0 && crystals <= _ledger.Crystals;

        /// <summary>A price of 0 means nothing is missing, so there is nothing to sell.</summary>
        private bool TryPay(long crystals) => CanPay(crystals) && _ledger.SpendCrystals((int)crystals);

        private void SettleRegeneration() => _ledger.AccruePassiveResourceRegen(_clock.UtcNow);

        private CityDefinition Find(string cityId) => _cityById.TryGetValue(cityId, out var city) ? city : null;

        private RegionDefinition RegionOf(CityDefinition city) =>
            city.CityId != null && _regionByCityId.TryGetValue(city.CityId, out var region) ? region : null;

        /// <summary>Unlock as far as the population reaches, and record it: an unlock outlives a later demolish.</summary>
        private void UnlockEarnedRegions()
        {
            int furthest = FurthestRegionIndex;
            while (furthest + 1 < _regions.Count && PopulationPercentOf(_regions[furthest]) >= UnlockPercent) furthest++;

            if (furthest > 0) _ledger.SetFurthestRegion(_regions[furthest].RegionId);
        }

        /// <summary>Every region, although a build changes only one: an unchanged bonus is not announced.</summary>
        private void ReportBonuses()
        {
            foreach (var region in _regions)
                _bonuses.Set(region.RegionId, region.BonusType, RegionBonus.At(region, PopulationPercentOf(region)));
        }

        /// <summary>
        /// Empty slots and ids are skipped, and a repeated id keeps the first. All are content mistakes
        /// <c>CitiesContentTests</c> fails on, so here they only log.
        /// </summary>
        private void IndexContent()
        {
            foreach (var region in _config.Regions)
            {
                if (region == null || string.IsNullOrWhiteSpace(region.RegionId))
                {
                    Debug.LogError("[CitiesManager] CitiesConfig lists an empty region or one with no RegionId; skipped.");
                    continue;
                }

                _regions.Add(region);
                foreach (var city in region.Cities)
                {
                    if (city == null || string.IsNullOrWhiteSpace(city.CityId) || !_cityById.TryAdd(city.CityId, city))
                    {
                        Debug.LogError($"[CitiesManager] '{region.RegionId}' lists an empty city, or one whose CityId is missing or already used; skipped.");
                        continue;
                    }
                    _regionByCityId.Add(city.CityId, region);
                }
            }
        }
    }
}
