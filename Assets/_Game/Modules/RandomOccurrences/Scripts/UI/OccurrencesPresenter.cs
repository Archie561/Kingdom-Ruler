using System;
using System.Collections.Generic;
using System.Globalization;
using Cysharp.Threading.Tasks;
using KingdomRuler.Shared.Text;
using KingdomRuler.Systems.Audio;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Systems.Localization;
using KingdomRuler.Systems.Popups;

namespace KingdomRuler.Modules.RandomOccurrences.UI
{
    /// <summary>
    /// Mediates between <see cref="OccurrencesManager"/> and what the player sees of it: the waiting letter on the Kingdom
    /// screen, the badge on its tab, and the window of an opened letter. Turns what a letter did into localized lines, and
    /// owns the sounds. Plain C#, no Unity UI types.
    /// </summary>
    public sealed class OccurrencesPresenter : IDisposable
    {
        private static class Sfx
        {
            public const string LetterArrived = "sfx_occurrences_letter_arrived";
            public const string Opened        = "sfx_occurrences_opened";
            public const string OpenedGood    = "sfx_occurrences_opened_good";
            public const string OpenedBad     = "sfx_occurrences_opened_bad";
        }

        private readonly OccurrencesManager     _manager;
        private readonly IAudioService          _audio;
        private readonly ILocalizationService   _localization;
        private readonly CharacteristicRegistry _characteristics;
        private readonly TradeResourceRegistry  _tradeResources;
        private readonly PopupSystem            _popups;

        private bool _isScreenVisible;

        /// <summary><see cref="IsLetterWaiting"/> changed while the game runs: show it, with an animation.</summary>
        public event Action LetterChanged;

        public OccurrencesPresenter(
            OccurrencesManager     manager,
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

            _manager.WaitingChanged += HandleWaitingChanged;
        }

        public void Dispose() => _manager.WaitingChanged -= HandleWaitingChanged;

        public bool IsLetterWaiting => _manager.IsWaiting;

        /// <summary>
        /// Whether the player is on the Kingdom screen. Only the sound depends on it: elsewhere a letter arrives silently,
        /// like a law card on a hidden screen (GDD §13), and the badge tells of it.
        /// </summary>
        public void SetScreenVisible(bool visible) => _isScreenVisible = visible;

        // ── The opened letter ─────────────────────────────────────────────────────

        /// <summary>The player tapped the letter: open it and show what is in it, until they close the window.</summary>
        public async UniTaskVoid OpenLetter()
        {
            // The window first: an incident gives and takes the moment it is opened, and must never do so unseen.
            var window = _popups.Create<OccurrencePopup>();
            var letter = _manager.Open();
            if (letter == null)
            {
                window.Close();
                return;
            }

            _audio.PlaySfx(letter.Definition.Kind switch
            {
                OccurrenceKind.GoodIncident => Sfx.OpenedGood,
                OccurrenceKind.BadIncident  => Sfx.OpenedBad,
                _                           => Sfx.Opened
            });

            window.Show(Describe(letter));
            window.PlayChanges();
            await window.WaitForChoice();   // Close is the only button
            window.Close();
        }

        /// <summary>An opened letter for its window. In a template the city's name fills the gap.</summary>
        public OccurrencePopupData Describe(Occurrence letter)
        {
            var  changes      = DescribeChanges(letter.Changes);
            bool nothingTaken = letter.Definition.Kind == OccurrenceKind.BadIncident && changes.Count == 0;

            return new OccurrencePopupData(StoryText(letter, letter.Definition.TitleKey), StoryText(letter, letter.Definition.TextKey),
                                           changes, note: nothingTaken ? Resolve(OccurrencesUIText.NothingToLose) : null);
        }

        // ── Private ───────────────────────────────────────────────────────────────

        private string StoryText(Occurrence letter, string key) =>
            letter.Definition.CityTie == CityTie.AnyCity
                ? _localization.Resolve(OccurrenceDefinition.StringTable, key,
                                        _localization.Resolve(CityText.StringTable, CityText.NameKey(letter.CityId)))
                : _localization.Resolve(OccurrenceDefinition.StringTable, key);

        /// <summary>Gold, then trade resources, each with what did not fit under it, then characteristics.</summary>
        private List<ChangeLineViewData> DescribeChanges(OccurrenceChanges changes)
        {
            var lines = new List<ChangeLineViewData>();

            if (changes.Gold != 0)
                lines.Add(new ChangeLineViewData(
                    Resolve(changes.Gold > 0 ? OccurrencesUIText.GoldGained : OccurrencesUIText.GoldLost, Amount(changes.Gold)), changes.Gold));

            foreach (var change in changes.TradeResources)
            {
                string name = _localization.Resolve(TradeResourceDefinition.StringTable, _tradeResources.NameKeyFor(change.Type));
                if (change.Units != 0)
                    lines.Add(new ChangeLineViewData(ChangeText(change.Units, name), change.Units, change.Type));
                if (change.Forfeited > 0)
                    lines.Add(new ChangeLineViewData(Resolve(OccurrencesUIText.Forfeited, Amount(change.Forfeited), name), 0, change.Type));
            }

            foreach (var change in changes.Characteristics)
            {
                string name = _localization.Resolve(CharacteristicDefinition.StringTable, _characteristics.NameKeyFor(change.Type));
                lines.Add(new ChangeLineViewData(ChangeText(change.Points, name), change.Points, change.Type));
            }

            return lines;
        }

        private string ChangeText(long amount, string name) =>
            Resolve(amount > 0 ? OccurrencesUIText.Gained : OccurrencesUIText.Lost, Amount(amount), name);

        /// <summary>Without its sign, which is part of the text: "9,999", "12.3K".</summary>
        private string Amount(long value) =>
            NumberFormat.Abbreviate(Math.Abs(value), _localization.ResolveNumberSuffixes(), CultureInfo.CurrentCulture);

        private string Resolve(string key, params object[] args) =>
            args.Length == 0
                ? _localization.Resolve(OccurrencesUIText.StringTable, key)
                : _localization.Resolve(OccurrencesUIText.StringTable, key, args);

        private void HandleWaitingChanged()
        {
            if (IsLetterWaiting && _isScreenVisible) _audio.PlaySfx(Sfx.LetterArrived);
            LetterChanged?.Invoke();
        }
    }
}
