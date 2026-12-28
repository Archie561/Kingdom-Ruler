using System;
using System.Collections.Generic;
using System.Globalization;
using Cysharp.Threading.Tasks;
using KingdomRuler.Shared.Text;
using KingdomRuler.Systems.Audio;
using KingdomRuler.Systems.Haptics;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Systems.Localization;
using KingdomRuler.Systems.Popups;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>
    /// Mediates between <see cref="CitiesManager"/> and <see cref="KingdomScreenView"/>: turns the kingdom into
    /// localized view data, remembers which region the player is looking at, and runs the way from a tap on a
    /// spot to a new city. Plain C#, no Unity UI types.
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
            public const string Build        = "sfx_cities_build";
            public const string Refused      = "sfx_cities_refused";
        }

        private readonly CitiesManager          _manager;
        private readonly IAudioService          _audio;
        private readonly IHapticService         _haptics;
        private readonly ILocalizationService   _localization;
        private readonly CharacteristicRegistry _characteristics;
        private readonly TradeResourceRegistry  _tradeResources;
        private readonly PopupSystem            _popups;

        private int?            _shownRegionIndex;
        private NumberSuffixes? _suffixes;   // resolved once per language

        /// <summary>Something on the screen changed: read everything again.</summary>
        public event Action StateChanged;

        /// <summary>
        /// A city was built on this spot of the region on screen: read everything again, and show it. Raised instead of
        /// <see cref="StateChanged"/>.
        /// </summary>
        public event Action<int> CityBuilt;

        public CitiesPresenter(
            CitiesManager          manager,
            IAudioService          audio,
            IHapticService         haptics,
            ILocalizationService   localization,
            CharacteristicRegistry characteristics,
            TradeResourceRegistry  tradeResources,
            PopupSystem            popups)
        {
            _manager      = manager      ?? throw new ArgumentNullException(nameof(manager));
            _audio        = audio        ?? throw new ArgumentNullException(nameof(audio));
            _haptics      = haptics      ?? throw new ArgumentNullException(nameof(haptics));
            _localization = localization ?? throw new ArgumentNullException(nameof(localization));

            // UnityEngine.Objects: `??` bypasses Unity's null check and would let a destroyed object through.
            if (characteristics == null) throw new ArgumentNullException(nameof(characteristics));
            if (tradeResources == null)  throw new ArgumentNullException(nameof(tradeResources));
            if (popups == null)          throw new ArgumentNullException(nameof(popups));
            _characteristics = characteristics;
            _tradeResources  = tradeResources;
            _popups          = popups;

            _localization.LocaleChanged += HandleLocaleChanged;
        }

        public void Dispose() => _localization.LocaleChanged -= HandleLocaleChanged;

        public KingdomViewData GetKingdom()
        {
            var level = _manager.Level;
            return new KingdomViewData(level.Number + (double)level.XpIntoLevel / level.XpRequired, _manager.TotalPopulation);
        }

        /// <summary>A number as the player reads it: "9,999", "12.3K".</summary>
        public string Amount(long value) =>
            NumberFormat.Abbreviate(value, _suffixes ??= _localization.ResolveNumberSuffixes(), CultureInfo.CurrentCulture);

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
            StateChanged?.Invoke();
            _audio.PlaySfx(Sfx.RegionChange);
        }

        // ── From a tap on a spot to a new city ────────────────────────────────────

        /// <summary>The player tapped a spot of the region on screen. Only an empty one can be built on.</summary>
        public void OpenCityList(int spot)
        {
            if (_manager.CityOn(ShownRegion, spot) != null) return;

            OfferCities(spot, _popups.Create<CityListPopup>()).Forget();
        }

        /// <summary>
        /// The list stays open under the window of the city tapped, so closing that window leads back to it. Building
        /// closes both.
        /// </summary>
        private async UniTaskVoid OfferCities(int spot, CityListPopup list)
        {
            list.Show(GetCityList());
            while (list.IsOpen)
            {
                int? city = await list.WaitForChoice();
                if (!city.HasValue) continue;

                // Re-read while open: warehouses go on filling, so what is missing shrinks.
                var choice = await _popups.Create<CityPopup>().Ask(() => GetCity(city.Value));
                if (choice == CityPopupChoice.Build && Build(spot, city.Value)) list.Close();
            }
        }

        /// <summary>Build a city of the region on screen, by its place in the list. False when it was refused.</summary>
        public bool Build(int spot, int city)
        {
            // The manager checks the spot and the cost now, not what the window showed.
            if (!_manager.TryBuild(ShownRegion, spot, ShownRegion.Cities[city]).Built)
            {
                _audio.PlaySfx(Sfx.Refused);
                return false;
            }

            CityBuilt?.Invoke(spot);
            _audio.PlaySfx(Sfx.Build);
            _haptics.TriggerLight();
            return true;
        }

        /// <summary>
        /// Every city of the region on screen, cheapest first, which is their order on its asset. One that stands
        /// already stays in the list, marked as built.
        /// </summary>
        public CityListPopupData GetCityList()
        {
            var cities = ShownRegion.Cities;
            var rows   = new CityRowViewData[cities.Length];
            for (int i = 0; i < rows.Length; i++) rows[i] = DescribeCity(cities[i]);
            return new CityListPopupData(rows);
        }

        /// <summary>One city of the region on screen for its window, by its place in the list.</summary>
        public CityPopupData GetCity(int city)
        {
            var definition = ShownRegion.Cities[city];
            return new CityPopupData(definition.Illustration, definition.Tier, NameOf(definition),
                                     _localization.Resolve(CityDefinition.StringTable, definition.DescriptionKey),
                                     Amount(definition.Population), XpText(definition), DescribeRequirements(definition));
        }

        // ── Private ───────────────────────────────────────────────────────────────

        private RegionDefinition ShownRegion => _manager.Regions[ShownRegionIndex];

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
            new CityRowViewData(city.Illustration, NameOf(city), city.Tier, Amount(city.Population), XpText(city),
                                _manager.IsStanding(city), DescribeRequirements(city).ConvertAll(r => r.Line));

        /// <summary>The whole cost, line by line, each with what the player still lacks of it.</summary>
        private List<RequirementViewData> DescribeRequirements(CityDefinition city)
        {
            var missing = _manager.MissingFor(city);
            var lines   = new List<RequirementViewData>
            {
                new(new CostLineViewData(null, Resolve(CitiesUIText.CostGold, Amount(city.Cost.Gold))), MissingText(missing.Gold))
            };

            foreach (var line in city.Cost.TradeResources)
            {
                string name = _localization.Resolve(TradeResourceDefinition.StringTable, _tradeResources.NameKeyFor(line.Type));
                lines.Add(new RequirementViewData(
                    new CostLineViewData(_tradeResources.IconFor(line.Type),
                                         Resolve(CitiesUIText.CostUnits, name, Amount(line.Units))),
                    MissingText(missing.UnitsOf(line.Type))));
            }

            foreach (var line in city.Cost.Levels)
            {
                string name = _localization.Resolve(CharacteristicDefinition.StringTable, _characteristics.NameKeyFor(line.Type));
                lines.Add(new RequirementViewData(
                    new CostLineViewData(_characteristics.IconFor(line.Type), Resolve(CitiesUIText.CostLevel, name, line.Level)),
                    missing.LevelOf(line.Type) > 0 ? Resolve(CitiesUIText.CurrentLevel, _manager.LevelOf(line.Type)) : null));
            }

            return lines;
        }

        private string MissingText(long amount) => amount > 0 ? Resolve(CitiesUIText.Missing, Amount(amount)) : null;

        private string XpText(CityDefinition city) => Resolve(CitiesUIText.CityXp, Amount(city.Xp));

        private string NameOf(CityDefinition city) => _localization.Resolve(CityDefinition.StringTable, city.NameKey);

        private string NameOf(RegionDefinition region) => _localization.Resolve(CityDefinition.StringTable, region.NameKey);

        private void HandleLocaleChanged()
        {
            _suffixes = null;
            StateChanged?.Invoke();
        }

        private string Resolve(string key, params object[] args) =>
            args.Length == 0
                ? _localization.Resolve(CitiesUIText.StringTable, key)
                : _localization.Resolve(CitiesUIText.StringTable, key, args);
    }
}
