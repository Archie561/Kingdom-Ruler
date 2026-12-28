using System;
using System.Collections.Generic;
using System.Globalization;
using KingdomRuler.Shared.Text;
using KingdomRuler.Systems.Audio;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Systems.Localization;
using KingdomRuler.Systems.Popups;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>
    /// Mediates between <see cref="CitiesManager"/> and <see cref="KingdomScreenView"/>: turns the kingdom into
    /// localized view data, remembers which region the player is looking at, and opens the city list. Plain C#, no
    /// Unity UI types.
    /// </summary>
    /// <remarks>
    /// <para><b>Pushed, not polled.</b> Unlike a storage or a warehouse, nothing here changes by itself: cities,
    /// population and XP move only when the player builds or demolishes.</para>
    ///
    /// <para><b>Only the player moves the map.</b> The region they left is there when they come back to the tab, and a
    /// region that unlocks waits for their swipe. It is not saved: a new launch starts at the furthest open one.</para>
    /// </remarks>
    public sealed class CitiesPresenter : IDisposable
    {
        private static class Sfx
        {
            public const string RegionChange = "sfx_cities_region_change";
        }

        private readonly CitiesManager          _manager;
        private readonly IAudioService          _audio;
        private readonly ILocalizationService   _localization;
        private readonly CharacteristicRegistry _characteristics;
        private readonly TradeResourceRegistry  _tradeResources;
        private readonly PopupSystem            _popups;

        private int? _shownRegionIndex;

        /// <summary>Something on the screen changed: read everything again.</summary>
        public event Action StateChanged;

        public CitiesPresenter(
            CitiesManager          manager,
            IAudioService          audio,
            ILocalizationService   localization,
            CharacteristicRegistry characteristics,
            TradeResourceRegistry  tradeResources,
            PopupSystem            popups)
        {
            _manager      = manager      ?? throw new ArgumentNullException(nameof(manager));
            _audio        = audio        ?? throw new ArgumentNullException(nameof(audio));
            _localization = localization ?? throw new ArgumentNullException(nameof(localization));

            // UnityEngine.Objects: `??` bypasses Unity's null check and would let a destroyed object through.
            if (characteristics == null) throw new ArgumentNullException(nameof(characteristics));
            if (tradeResources == null)  throw new ArgumentNullException(nameof(tradeResources));
            if (popups == null)          throw new ArgumentNullException(nameof(popups));
            _characteristics = characteristics;
            _tradeResources  = tradeResources;
            _popups          = popups;

            _localization.LocaleChanged += NotifyStateChanged;
        }

        public void Dispose() => _localization.LocaleChanged -= NotifyStateChanged;

        public KingdomViewData GetKingdom()
        {
            var level = _manager.Level;
            return new KingdomViewData(level.Number, (float)level.XpIntoLevel / level.XpRequired, Amount(_manager.TotalPopulation));
        }

        // ── The map ───────────────────────────────────────────────────────────────

        public int RegionCount => _manager.Regions.Count;

        /// <summary>The place on the map of the region on screen, counted from 0.</summary>
        /// <remarks>
        /// Settled by the first read and not in the constructor: only then is the save certainly loaded.
        /// </remarks>
        public int ShownRegionIndex => _shownRegionIndex ??= _manager.FurthestRegionIndex;

        /// <summary>
        /// The region on screen for 0, the next one for 1, the previous one for -1. Null when there is none: past either
        /// end of the map, or in a game with no regions at all, which is a wiring mistake.
        /// </summary>
        public RegionViewData? GetRegion(int step)
        {
            int index = ShownRegionIndex + step;
            return IsOnMap(index) ? Describe(index) : null;
        }

        /// <summary>
        /// The player swiped to the next region (1) or the previous one (-1). Locked ones can be visited too. Past
        /// either end nothing happens.
        /// </summary>
        public void Move(int step)
        {
            int index = ShownRegionIndex + step;
            if (!IsOnMap(index)) return;

            _shownRegionIndex = index;
            NotifyStateChanged();
            _audio.PlaySfx(Sfx.RegionChange);
        }

        // ── The city list ─────────────────────────────────────────────────────────

        /// <summary>The player tapped a spot of the region on screen. Only an empty one can be built on.</summary>
        public void OpenCityList(int spot)
        {
            if (_manager.CityOn(_manager.Regions[ShownRegionIndex], spot) != null) return;

            _popups.Create<CityListPopup>().Show(GetCityList());
        }

        /// <summary>
        /// Every city of the region on screen, cheapest first, which is their order on its asset. One that stands
        /// already stays in the list, marked as built.
        /// </summary>
        public CityListPopupData GetCityList()
        {
            var cities = _manager.Regions[ShownRegionIndex].Cities;
            var rows   = new CityRowViewData[cities.Length];
            for (int i = 0; i < rows.Length; i++) rows[i] = DescribeCity(cities[i]);
            return new CityListPopupData(rows);
        }

        // ── Private ───────────────────────────────────────────────────────────────

        private bool IsOnMap(int index) => index >= 0 && index < _manager.Regions.Count;

        private RegionViewData Describe(int index)
        {
            var region = _manager.Regions[index];
            return _manager.IsUnlocked(region) ? DescribeOpen(region, index) : DescribeLocked(region, index);
        }

        /// <summary>Each region opens the one after it, so what opens this one is the region before.</summary>
        private RegionViewData DescribeLocked(RegionDefinition region, int index) =>
            new RegionViewData(region.Background, isLocked: true, Array.Empty<BuildingSpotViewData>(), NameOf(region),
                               percent: 0, markPercent: 0,
                               Resolve(CitiesUIText.Locked, NameOf(_manager.Regions[index - 1]), _manager.UnlockPercent));

        private RegionViewData DescribeOpen(RegionDefinition region, int index)
        {
            int percent = _manager.PopulationPercentOf(region);

            var spots = new BuildingSpotViewData[region.SpotCount];
            for (int i = 0; i < spots.Length; i++)
            {
                var city = _manager.CityOn(region, i);
                spots[i] = new BuildingSpotViewData(region.SpotPositions[i], city != null, city != null ? city.MapIcon : null);
            }

            bool opensNext = index == _manager.FurthestRegionIndex && index + 1 < _manager.Regions.Count;
            string goal = opensNext      ? Resolve(CitiesUIText.NextRegion, NameOf(_manager.Regions[index + 1]), _manager.UnlockPercent)
                        : percent >= 100 ? Resolve(CitiesUIText.Perfect)
                        :                  Resolve(CitiesUIText.PerfectGoal);

            return new RegionViewData(region.Background, isLocked: false, spots, NameOf(region), percent,
                                      markPercent: opensNext ? _manager.UnlockPercent : 0, goal);
        }

        private CityRowViewData DescribeCity(CityDefinition city) =>
            new CityRowViewData(city.Illustration, _localization.Resolve(CityDefinition.StringTable, city.NameKey), city.Tier,
                                Amount(city.Population), Resolve(CitiesUIText.CityXp, Amount(city.Xp)),
                                _manager.IsStanding(city), DescribeCost(city.Cost));

        private List<CostLineViewData> DescribeCost(ResourceCost cost)
        {
            var lines = new List<CostLineViewData> { new(null, Resolve(CitiesUIText.CostGold, Amount(cost.Gold))) };

            foreach (var line in cost.TradeResources)
                lines.Add(new CostLineViewData(_tradeResources.IconFor(line.Type),
                    Resolve(CitiesUIText.CostUnits,
                            _localization.Resolve(TradeResourceDefinition.StringTable, _tradeResources.NameKeyFor(line.Type)),
                            Amount(line.Units))));

            foreach (var line in cost.Levels)
                lines.Add(new CostLineViewData(_characteristics.IconFor(line.Type),
                    Resolve(CitiesUIText.CostLevel,
                            _localization.Resolve(CharacteristicDefinition.StringTable, _characteristics.NameKeyFor(line.Type)),
                            line.Level)));

            return lines;
        }

        private string NameOf(RegionDefinition region) => _localization.Resolve(CityDefinition.StringTable, region.NameKey);

        private string Amount(long value) =>
            NumberFormat.Abbreviate(value, _localization.ResolveNumberSuffixes(), CultureInfo.CurrentCulture);

        private void NotifyStateChanged() => StateChanged?.Invoke();

        private string Resolve(string key, params object[] args) =>
            args.Length == 0
                ? _localization.Resolve(CitiesUIText.StringTable, key)
                : _localization.Resolve(CitiesUIText.StringTable, key, args);
    }
}
