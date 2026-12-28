using System;
using System.Globalization;
using KingdomRuler.Shared.Text;
using KingdomRuler.Systems.Localization;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>
    /// Mediates between <see cref="CitiesManager"/> and <see cref="KingdomScreenView"/>: turns the kingdom into
    /// localized view data. Plain C#, no Unity UI types.
    /// </summary>
    /// <remarks>
    /// <b>Pushed, not polled.</b> Unlike a storage or a warehouse, nothing here changes by itself: cities, population
    /// and XP move only when the player builds or demolishes.
    /// </remarks>
    public sealed class CitiesPresenter : IDisposable
    {
        private readonly CitiesManager        _manager;
        private readonly ILocalizationService _localization;

        /// <summary>Something on the screen changed: read everything again.</summary>
        public event Action StateChanged;

        public CitiesPresenter(CitiesManager manager, ILocalizationService localization)
        {
            _manager      = manager      ?? throw new ArgumentNullException(nameof(manager));
            _localization = localization ?? throw new ArgumentNullException(nameof(localization));

            _localization.LocaleChanged += NotifyStateChanged;
        }

        public void Dispose() => _localization.LocaleChanged -= NotifyStateChanged;

        public KingdomViewData GetKingdom()
        {
            var level = _manager.Level;
            return new KingdomViewData(level.Number, (float)level.XpIntoLevel / level.XpRequired, Amount(_manager.TotalPopulation));
        }

        /// <summary>
        /// The region on screen: the furthest one unlocked (GDD §9). False when the game has no region at all, which
        /// is a wiring mistake.
        /// </summary>
        public bool TryGetRegion(out RegionViewData data)
        {
            data = default;
            if (_manager.Regions.Count == 0) return false;

            data = Describe(_manager.FurthestRegionIndex);
            return true;
        }

        // ── Private ───────────────────────────────────────────────────────────────

        private RegionViewData Describe(int index)
        {
            var region  = _manager.Regions[index];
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

            return new RegionViewData(region.Background, spots, NameOf(region), percent,
                                      markPercent: opensNext ? _manager.UnlockPercent : 0, goal);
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
