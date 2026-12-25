using System;
using System.Collections.Generic;
using System.Globalization;
using KingdomRuler.Shared.Text;
using KingdomRuler.Systems.Audio;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Systems.Localization;
using UnityEngine;

namespace KingdomRuler.Systems.ResourceHeader
{
    /// <summary>
    /// Turns the Ledger into what the resource header shows (GDD §13): four totals, and the contents of
    /// each item's tooltip. It also holds which tooltip is open and what is still flying, and plays the
    /// header's sounds. It only reads the Ledger; nothing in the header changes a resource.
    /// </summary>
    /// <remarks>
    /// The totals are polled rather than pushed, because warehouse regeneration publishes no event
    /// (<c>ARCHITECTURE.md</c> §4.5).
    ///
    /// The Ledger is always right; a flight only delays what the header shows. The total is therefore
    /// worked out each time as the balance minus what is in the air, never kept as a number of its own.
    /// </remarks>
    public sealed class ResourceHeaderPresenter : IDisposable
    {
        private static class Sfx
        {
            public const string TooltipOpen  = "sfx_ui_tooltip_open";
            public const string TooltipClose = "sfx_ui_tooltip_close";
            public const string FlightLand   = "sfx_ui_resource_land";
            public const string Loss         = "sfx_ui_resource_loss";
        }

        // Enum.GetValues allocates, and the totals are read every frame.
        private static readonly CharacteristicType[] CharacteristicTypes =
            (CharacteristicType[])Enum.GetValues(typeof(CharacteristicType));
        private static readonly TradeResourceType[] TradeResourceTypes =
            (TradeResourceType[])Enum.GetValues(typeof(TradeResourceType));

        private readonly KingdomLedger          _ledger;
        private readonly CharacteristicRegistry _characteristics;
        private readonly TradeResourceRegistry  _tradeResources;
        private readonly ILocalizationService   _localization;
        private readonly IAudioService          _audio;

        private readonly List<ResourceFlight> _flights = new();

        /// <summary>Resolved on first use and dropped on a language change, so formatting a number resolves nothing.</summary>
        private NumberSuffixes? _suffixes;

        /// <summary>The language changed: every text must be asked for again.</summary>
        public event Action TextsChanged;

        /// <summary>Points landed on a characteristic and its shown level went up.</summary>
        public event Action<CharacteristicType> LevelLanded;

        public ResourceHeaderPresenter(
            KingdomLedger          ledger,
            CharacteristicRegistry characteristics,
            TradeResourceRegistry  tradeResources,
            ILocalizationService   localization,
            IAudioService          audio)
        {
            _ledger       = ledger       ?? throw new ArgumentNullException(nameof(ledger));
            _localization = localization ?? throw new ArgumentNullException(nameof(localization));
            _audio        = audio        ?? throw new ArgumentNullException(nameof(audio));

            // UnityEngine.Objects: `??` bypasses Unity's null check and would let a destroyed object through.
            if (characteristics == null) throw new ArgumentNullException(nameof(characteristics));
            if (tradeResources  == null) throw new ArgumentNullException(nameof(tradeResources));
            _characteristics = characteristics;
            _tradeResources  = tradeResources;

            _localization.LocaleChanged += HandleLocaleChanged;
        }

        public void Dispose() => _localization.LocaleChanged -= HandleLocaleChanged;

        // ── The four items ────────────────────────────────────────────────────────

        /// <summary>
        /// The number under an item's icon: the balance without what is still flying to it. Read every frame,
        /// so it allocates nothing.
        /// </summary>
        public long GetTotal(HeaderItem item) => item switch
        {
            HeaderItem.Characteristics => TotalLevel(),
            HeaderItem.TradeResources  => TotalStock(),
            HeaderItem.Gold            => WithoutInAir(_ledger.Gold, HeaderItem.Gold),
            HeaderItem.Crystals        => WithoutInAir(_ledger.Crystals, HeaderItem.Crystals),
            _ => throw new ArgumentOutOfRangeException(nameof(item), item, null)
        };

        /// <summary>
        /// One trade resource's stock without what is still flying. Its warehouse tile shows this too, so the
        /// tile, the header's total and the tooltip always agree.
        /// </summary>
        public int GetStock(TradeResourceType type) =>
            (int)WithoutInAir(_ledger.GetTradeResource(type).Amount, HeaderItem.TradeResources, type);

        /// <summary>
        /// One characteristic's level and progress without points that are still flying. Its dial shows this
        /// too, so the dial, the header's total and the tooltip always agree.
        /// </summary>
        /// <remarks>
        /// All the points arrive with the first icon. A level-up is one animation of the dial; handing the
        /// points over icon by icon would restart it each time.
        /// </remarks>
        public CharacteristicProgress GetCharacteristic(CharacteristicType type)
        {
            foreach (var flight in _flights)
                if (flight.Characteristic == type && !flight.HasStartedLanding) return flight.Before;

            var state = _ledger.GetCharacteristic(type);
            return new CharacteristicProgress(state.Level, state.PointsIntoCurrentLevel);
        }

        /// <summary>
        /// A total as the header writes it, abbreviated from 10,000 (<see cref="NumberFormat"/>). The view
        /// asks again only when <see cref="NumberFormat.DisplayedValue"/> changes.
        /// </summary>
        public string Amount(long value) =>
            NumberFormat.Abbreviate(value, _suffixes ??= _localization.ResolveNumberSuffixes(), CultureInfo.CurrentCulture);

        // ── Flights ───────────────────────────────────────────────────────────────

        /// <summary>
        /// The player received gold or crystals, which the Ledger already holds. The item's total leaves them
        /// out until <see cref="LandNext"/> has been called for every icon.
        /// </summary>
        public ResourceFlight StartFlight(HeaderItem item, long amount) => Start(new ResourceFlight(item, amount));

        /// <summary>The same for a trade resource, held back from its own <see cref="GetStock"/>.</summary>
        public ResourceFlight StartFlight(TradeResourceType type, long amount) => Start(new ResourceFlight(type, amount));

        /// <summary>
        /// The same for a characteristic's points. Call it before anything else changes the characteristic: what
        /// it looked like before the points is worked out from what the Ledger holds now.
        /// </summary>
        public ResourceFlight StartFlight(CharacteristicType type, int points)
        {
            var state  = _ledger.GetCharacteristic(type);
            int level  = state.Level;
            int before = state.PointsIntoCurrentLevel - points;

            // Below zero the points crossed a level, so step back into the one before.
            while (before < 0 && level > 1) before += _ledger.PointsRequiredForLevel(--level);

            return Start(new ResourceFlight(type, points, new CharacteristicProgress(level, Math.Max(0, before))));
        }

        /// <summary>One icon of the flight arrived. The first one plays the flight's only sound.</summary>
        public void LandNext(ResourceFlight flight)
        {
            if (!flight.HasStartedLanding) _audio.PlaySfx(Sfx.FlightLand);

            int levelBefore = flight.Characteristic is { } waiting ? GetCharacteristic(waiting).Level : 0;

            flight.LandNext();
            if (flight.IsOver) _flights.Remove(flight);

            if (flight.Characteristic is { } landed && GetCharacteristic(landed).Level > levelBefore)
                LevelLanded?.Invoke(landed);
        }

        public void PlayLossSound() => _audio.PlaySfx(Sfx.Loss);

        /// <summary>"+12.3K".</summary>
        public string GainText(long amount) => "+" + Amount(amount);

        /// <summary>"−12.3K", with a real minus sign.</summary>
        public string LossText(long amount) => "\u2212" + Amount(amount);

        /// <summary>Null while its art is outstanding.</summary>
        public Sprite TradeResourceIcon(TradeResourceType type) => _tradeResources.IconFor(type);

        /// <summary>Null while its art is outstanding.</summary>
        public Sprite CharacteristicIcon(CharacteristicType type) => _characteristics.IconFor(type);

        // ── The tooltip ───────────────────────────────────────────────────────────

        /// <summary>The item whose tooltip is open, or null. At most one is open at a time.</summary>
        public HeaderItem? OpenItem { get; private set; }

        /// <summary>A tap on an item: open its tooltip, in place of any other, or close it if it is the open one.</summary>
        public void TapItem(HeaderItem item)
        {
            if (OpenItem == item)
            {
                CloseTooltip();
                return;
            }

            OpenItem = item;
            _audio.PlaySfx(Sfx.TooltipOpen);
        }

        /// <summary>Close the tooltip, if one is open.</summary>
        public void CloseTooltip()
        {
            if (OpenItem == null) return;

            OpenItem = null;
            _audio.PlaySfx(Sfx.TooltipClose);
        }

        /// <summary>Everything an item's tooltip shows, as of now. Builds strings, so it is not for every frame.</summary>
        public HeaderTooltipViewData GetTooltip(HeaderItem item) => item switch
        {
            HeaderItem.Characteristics => new HeaderTooltipViewData(
                Resolve(ResourceHeaderUIText.Characteristics),
                Resolve(ResourceHeaderUIText.TotalLevel, InFull(TotalLevel())),
                CharacteristicRows()),

            HeaderItem.TradeResources => new HeaderTooltipViewData(
                Resolve(ResourceHeaderUIText.TradeResources),
                StockText(TotalStock(), TotalCapacity()),
                TradeResourceRows()),

            HeaderItem.Gold => new HeaderTooltipViewData(
                Resolve(ResourceHeaderUIText.Gold),
                InFull(GetTotal(HeaderItem.Gold)),
                income: Resolve(ResourceHeaderUIText.GoldPerHour, Amount(_ledger.GoldPerHour)),
                hint:   Resolve(ResourceHeaderUIText.GoldHint)),

            HeaderItem.Crystals => new HeaderTooltipViewData(
                Resolve(ResourceHeaderUIText.Crystals),
                InFull(GetTotal(HeaderItem.Crystals)),
                hint: Resolve(ResourceHeaderUIText.CrystalsHint)),

            _ => throw new ArgumentOutOfRangeException(nameof(item), item, null)
        };

        // ── Private ───────────────────────────────────────────────────────────────

        private ResourceFlight Start(ResourceFlight flight)
        {
            _flights.Add(flight);
            return flight;
        }

        private long WithoutInAir(long balance, HeaderItem item, TradeResourceType? tradeResource = null)
        {
            foreach (var flight in _flights)
                if (flight.Item == item && flight.TradeResource == tradeResource) balance -= flight.InAir;

            // The player can spend what is still in the air; the counter then waits at 0.
            return Math.Max(0, balance);
        }

        private IReadOnlyList<HeaderTooltipRowViewData> CharacteristicRows()
        {
            var rows = new HeaderTooltipRowViewData[CharacteristicTypes.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                var type  = CharacteristicTypes[i];
                var shown = GetCharacteristic(type);
                rows[i] = new HeaderTooltipRowViewData(
                    _characteristics.IconFor(type),
                    _localization.Resolve(CharacteristicDefinition.StringTable, _characteristics.NameKeyFor(type)),
                    InFull(shown.Level),
                    (float)shown.Points / _ledger.PointsRequiredForLevel(shown.Level));
            }
            return rows;
        }

        private IReadOnlyList<HeaderTooltipRowViewData> TradeResourceRows()
        {
            var rows = new HeaderTooltipRowViewData[TradeResourceTypes.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                var  type     = TradeResourceTypes[i];
                int  stock    = GetStock(type);
                int  capacity = _ledger.GetTradeResource(type).Capacity;
                bool isFull   = stock >= capacity;
                rows[i] = new HeaderTooltipRowViewData(
                    _tradeResources.IconFor(type),
                    _localization.Resolve(TradeResourceDefinition.StringTable, _tradeResources.NameKeyFor(type)),
                    isFull ? Resolve(ResourceHeaderUIText.StockFull, InFull(stock), InFull(capacity))
                           : StockText(stock, capacity),
                    (float)stock / capacity,   // the Ledger never holds a capacity below 1
                    isFull);
            }
            return rows;
        }

        private long TotalLevel()
        {
            long total = 0;
            foreach (var type in CharacteristicTypes) total += GetCharacteristic(type).Level;
            return total;
        }

        private long TotalStock()
        {
            long total = 0;
            foreach (var type in TradeResourceTypes) total += GetStock(type);
            return total;
        }

        private long TotalCapacity()
        {
            long total = 0;
            foreach (var type in TradeResourceTypes) total += _ledger.GetTradeResource(type).Capacity;
            return total;
        }

        private static string StockText(long stock, long capacity) => InFull(stock) + " / " + InFull(capacity);

        /// <summary>Every digit, grouped: the tooltip is where the exact amount is shown.</summary>
        private static string InFull(long value) => value.ToString("N0", CultureInfo.CurrentCulture);

        private void HandleLocaleChanged()
        {
            _suffixes = null;
            TextsChanged?.Invoke();
        }

        private string Resolve(string key, params object[] args) =>
            _localization.Resolve(ResourceHeaderUIText.StringTable, key, args);
    }
}
