using System;
using System.Collections.Generic;
using System.Globalization;
using Cysharp.Threading.Tasks;
using KingdomRuler.Shared.Text;
using KingdomRuler.Systems.Audio;
using KingdomRuler.Systems.Bonuses;
using KingdomRuler.Systems.Haptics;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Systems.Localization;
using KingdomRuler.Systems.Popups;
using KingdomRuler.Systems.Popups.Confirm;
using UnityEngine;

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
            public const string RegionChange   = "sfx_cities_region_change";
            public const string Build          = "sfx_cities_build";
            public const string BuyMissing     = "sfx_cities_buy_missing";
            public const string Refused        = "sfx_cities_refused";
            public const string Demolish       = "sfx_cities_demolish";
            public const string KingdomLevel   = "sfx_cities_kingdom_level";
            public const string RegionUnlocked = "sfx_cities_region_unlocked";
            public const string RegionPerfect  = "sfx_cities_region_perfect";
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

        /// <summary>
        /// The city on this spot of the region on screen was demolished; its picture comes along, because the spot has
        /// none any more. Raised instead of <see cref="StateChanged"/>.
        /// </summary>
        public event Action<int, Sprite> CityDemolished;

        /// <summary>
        /// Something to celebrate, after <see cref="CityBuilt"/>. Its sound waits for <see cref="PlayAnnounced"/>.
        /// </summary>
        public event Action<AnnouncementViewData> Announced;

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

        /// <summary>The place on the map of the last region that is open.</summary>
        public int FurthestRegionIndex => _manager.FurthestRegionIndex;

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
        /// The bonus of the region on screen at a population of <paramref name="percent"/>, and what it can become. The
        /// screen passes the percentage it is drawing, so the bonus counts together with it.
        /// </summary>
        public string RegionBonusText(int percent)
        {
            var    region = ShownRegion;
            string kind   = _localization.Resolve(BonusText.StringTable, BonusText.NameKey(region.BonusType));
            string full   = BonusSize(region, 100);

            return !_manager.IsUnlocked(region) ? Resolve(CitiesUIText.BonusLocked, kind, full)
                 : percent >= 100               ? Resolve(CitiesUIText.BonusPerfect, kind, full)
                 :                                Resolve(CitiesUIText.Bonus, kind, BonusSize(region, percent), full);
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

        /// <summary>The player tapped a spot of the region on screen: the city on it, or what can be built there.</summary>
        public void OpenSpot(int spot)
        {
            if (_manager.CityOn(ShownRegion, spot) != null) OfferDemolish(spot, _popups.Create<CityPopup>()).Forget();
            else                                            OfferCities(spot, _popups.Create<CityListPopup>()).Forget();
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
                if (city.HasValue && await OfferCity(spot, city.Value)) list.Close();
            }
        }

        /// <summary>
        /// The window stays open while the player buys what is missing, until they build the city or tap outside. True
        /// when it was built.
        /// </summary>
        private async UniTask<bool> OfferCity(int spot, int city)
        {
            // Re-read while open: warehouses go on filling, so what is missing shrinks.
            var window = _popups.Create<CityPopup>();
            window.Show(() => GetCity(city));

            while (window.IsOpen)
            {
                CityPopupChoice? choice = await window.WaitForChoice();
                if (!choice.HasValue) continue;

                if (choice.Value.Action == CityPopupAction.BuyMissing)
                {
                    var item = choice.Value.Item;
                    if (await ConfirmPurchase(city, item)) window.PlayBought(item, BuyMissing(city, item));
                }
                else if (Build(spot, city))
                {
                    window.Close();
                    return true;
                }
            }
            return false;
        }

        private async UniTask<bool> ConfirmPurchase(int city, CostItem item)
        {
            var definition = ShownRegion.Cities[city];
            var choice = await _popups.Create<ConfirmPopup>().Ask(
                () => new ConfirmPopupData(Resolve(CitiesUIText.BuyTitle), DescribePurchase(definition, item),
                                           canConfirm: CanBuyMissing(definition, item)),
                closeWhen: () => PriceOfMissing(definition, item) == 0);   // the warehouse filled up meanwhile

            return choice == ConfirmPopupChoice.Confirm;
        }

        /// <summary>Buy the whole missing part of one line of a city's cost, at the price it has now.</summary>
        /// <returns>The gold, units or levels received; 0 when refused.</returns>
        public long BuyMissing(int city, CostItem item)
        {
            var definition = ShownRegion.Cities[city];

            long received;
            if (item.TradeResource is { } resource)
            {
                received = _manager.TryBuyMissingUnits(definition, resource);
            }
            else if (item.Characteristic is { } characteristic)
            {
                int before = _manager.LevelOf(characteristic);
                _manager.TryBuyMissingLevels(definition, characteristic);
                received = _manager.LevelOf(characteristic) - before;
            }
            else
            {
                received = _manager.TryBuyMissingGold(definition);
            }

            if (received == 0)
            {
                _audio.PlaySfx(Sfx.Refused);
                return 0;
            }

            _audio.PlaySfx(Sfx.BuyMissing);
            _haptics.TriggerLight();
            return received;
        }

        /// <summary>Build a city of the region on screen, by its place in the list. False when it was refused.</summary>
        public bool Build(int spot, int city)
        {
            // The manager checks the spot and the cost now, not what the window showed.
            var result = _manager.TryBuild(ShownRegion, spot, ShownRegion.Cities[city]);
            if (!result.Built)
            {
                _audio.PlaySfx(Sfx.Refused);
                return false;
            }

            CityBuilt?.Invoke(spot);
            _audio.PlaySfx(Sfx.Build);
            _haptics.TriggerLight();

            if (result.LeveledUp)
                Announce(AnnouncementKind.KingdomLevel, CitiesUIText.AnnounceLevel, _manager.Level.Number);
            if (result.UnlockedRegion != null)
                Announce(AnnouncementKind.RegionUnlocked, CitiesUIText.AnnounceUnlocked, NameOf(result.UnlockedRegion));
            if (result.PerfectedRegion)
                Announce(AnnouncementKind.RegionPerfect, CitiesUIText.AnnouncePerfect, NameOf(ShownRegion));
            return true;
        }

        /// <summary>
        /// The banner is on screen now, so its sound plays now and not with the build. Only a level-up has a haptic
        /// (GDD §3).
        /// </summary>
        public void PlayAnnounced(AnnouncementKind kind)
        {
            _audio.PlaySfx(kind switch
            {
                AnnouncementKind.KingdomLevel   => Sfx.KingdomLevel,
                AnnouncementKind.RegionUnlocked => Sfx.RegionUnlocked,
                _                               => Sfx.RegionPerfect
            });
            if (kind == AnnouncementKind.KingdomLevel) _haptics.TriggerLight();
        }

        // ── A standing city ───────────────────────────────────────────────────────

        private async UniTaskVoid OfferDemolish(int spot, CityPopup window)
        {
            window.Show(GetStandingCity(spot));

            // Demolish is the only button on a standing city, so any choice is that one.
            while (window.IsOpen)
                if ((await window.WaitForChoice()).HasValue && await ConfirmDemolish(spot) && Demolish(spot)) window.Close();
        }

        private async UniTask<bool> ConfirmDemolish(int spot)
        {
            var city   = _manager.CityOn(ShownRegion, spot);
            var choice = await _popups.Create<ConfirmPopup>().Ask(new ConfirmPopupData(
                Resolve(CitiesUIText.DemolishTitle),
                Resolve(CitiesUIText.DemolishBody, NameOf(city), Amount(city.Population))));
            return choice == ConfirmPopupChoice.Confirm;
        }

        /// <summary>Demolish the city on a spot of the region on screen. False when none stands there.</summary>
        public bool Demolish(int spot)
        {
            var city = _manager.CityOn(ShownRegion, spot);
            if (!_manager.TryDemolish(city)) return false;

            CityDemolished?.Invoke(spot, city.MapIcon);
            _audio.PlaySfx(Sfx.Demolish);
            return true;
        }

        /// <summary>The city on a spot of the region on screen, for its window.</summary>
        public CityPopupData GetStandingCity(int spot) =>
            DescribeWindow(_manager.CityOn(ShownRegion, spot), isStanding: true, Array.Empty<RequirementViewData>());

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
            return DescribeWindow(definition, isStanding: false, DescribeRequirements(definition));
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

        private void Announce(AnnouncementKind kind, string key, object argument) =>
            Announced?.Invoke(new AnnouncementViewData(kind, Resolve(key, argument)));

        private CityPopupData DescribeWindow(CityDefinition city, bool isStanding, IReadOnlyList<RequirementViewData> requirements) =>
            new CityPopupData(city.Illustration, city.Tier, NameOf(city),
                              _localization.Resolve(CityDefinition.StringTable, city.DescriptionKey),
                              Amount(city.Population), XpText(city), isStanding, requirements);

        private CityRowViewData DescribeCity(CityDefinition city) =>
            new CityRowViewData(city.Illustration, NameOf(city), city.Tier, Amount(city.Population), XpText(city),
                                _manager.IsStanding(city), DescribeRequirements(city).ConvertAll(r => r.Line));

        /// <summary>The whole cost, line by line, each with what the player still lacks of it.</summary>
        private List<RequirementViewData> DescribeRequirements(CityDefinition city)
        {
            var missing = _manager.MissingFor(city);
            var lines   = new List<RequirementViewData>
            {
                new(CostItem.Gold, new CostLineViewData(null, Resolve(CitiesUIText.CostGold, Amount(city.Cost.Gold))),
                    MissingText(missing.Gold), PriceText(city, CostItem.Gold))
            };

            foreach (var line in city.Cost.TradeResources)
            {
                var item = new CostItem(line.Type);
                lines.Add(new RequirementViewData(
                    item,
                    new CostLineViewData(_tradeResources.IconFor(line.Type),
                                         Resolve(CitiesUIText.CostUnits, NameOf(line.Type), Amount(line.Units))),
                    _manager.FitsWarehouse(city, line.Type)
                        ? MissingText(missing.UnitsOf(line.Type))
                        : Resolve(CitiesUIText.WarehouseTooSmall, InFull(_manager.WarehouseCapacity(line.Type))),
                    PriceText(city, item)));
            }

            foreach (var line in city.Cost.Levels)
            {
                var item = new CostItem(line.Type);
                lines.Add(new RequirementViewData(
                    item,
                    new CostLineViewData(_characteristics.IconFor(line.Type),
                                         Resolve(CitiesUIText.CostLevel, NameOf(line.Type), line.Level)),
                    missing.LevelOf(line.Type) > 0 ? Resolve(CitiesUIText.CurrentLevel, _manager.LevelOf(line.Type)) : null,
                    PriceText(city, item)));
            }

            return lines;
        }

        private string MissingText(long amount) => amount > 0 ? Resolve(CitiesUIText.Missing, Amount(amount)) : null;

        // ── Private: buying what is missing ───────────────────────────────────────

        private long PriceOfMissing(CityDefinition city, CostItem item) =>
            item.TradeResource is { } resource        ? _manager.MissingUnitsPrice(city, resource)
            : item.Characteristic is { } characteristic ? _manager.MissingLevelsPrice(city, characteristic)
            :                                             _manager.MissingGoldPrice(city);

        private bool CanBuyMissing(CityDefinition city, CostItem item) =>
            item.TradeResource is { } resource        ? _manager.CanBuyMissingUnits(city, resource)
            : item.Characteristic is { } characteristic ? _manager.CanBuyMissingLevels(city, characteristic)
            :                                             _manager.CanBuyMissingGold(city);

        /// <summary>Null when there is nothing to buy, or when the warehouse could not hold it.</summary>
        private string PriceText(CityDefinition city, CostItem item)
        {
            if (item.TradeResource is { } resource && !_manager.FitsWarehouse(city, resource)) return null;

            long price = PriceOfMissing(city, item);
            return price > 0 ? InFull(price) : null;
        }

        /// <summary>Every number in full: this is what the player agrees to.</summary>
        private string DescribePurchase(CityDefinition city, CostItem item)
        {
            string price   = InFull(PriceOfMissing(city, item));
            var    missing = _manager.MissingFor(city);

            string offer =
                item.TradeResource is { } resource
                    ? Resolve(CitiesUIText.BuyUnits, InFull(missing.UnitsOf(resource)), NameOf(resource), price)
                : item.Characteristic is { } characteristic
                    ? Resolve(CitiesUIText.BuyLevels, NameOf(characteristic), city.Cost.LevelOf(characteristic), price)
                    : Resolve(CitiesUIText.BuyGold, InFull(missing.Gold), price);

            return CanBuyMissing(city, item) ? offer : offer + "\n" + Resolve(CitiesUIText.NotEnoughCrystals);
        }

        // ── Private: texts ────────────────────────────────────────────────────────

        /// <summary>Every digit, grouped: "12,345".</summary>
        private static string InFull(long value) => value.ToString("N0", CultureInfo.CurrentCulture);

        private static string BonusSize(RegionDefinition region, int percent) =>
            BonusText.Amount(RegionBonus.At(region, percent), CultureInfo.CurrentCulture);

        private string XpText(CityDefinition city) => Resolve(CitiesUIText.CityXp, Amount(city.Xp));

        private string NameOf(CityDefinition city) => _localization.Resolve(CityDefinition.StringTable, city.NameKey);

        private string NameOf(TradeResourceType type) =>
            _localization.Resolve(TradeResourceDefinition.StringTable, _tradeResources.NameKeyFor(type));

        private string NameOf(CharacteristicType type) =>
            _localization.Resolve(CharacteristicDefinition.StringTable, _characteristics.NameKeyFor(type));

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
