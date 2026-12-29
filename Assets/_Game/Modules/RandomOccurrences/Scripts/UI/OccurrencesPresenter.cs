using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Cysharp.Threading.Tasks;
using KingdomRuler.Shared.Text;
using KingdomRuler.Systems.Audio;
using KingdomRuler.Systems.Haptics;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Systems.Localization;
using KingdomRuler.Systems.Popups;
using UnityEngine;

namespace KingdomRuler.Modules.RandomOccurrences.UI
{
    /// <summary>
    /// Mediates between <see cref="OccurrencesManager"/> and what the player sees of it: the waiting letter on the Kingdom
    /// screen, the badge on its tab, and the window of an opened letter. Turns what a letter did into localized lines, and
    /// owns the sounds and haptics. Plain C#, no Unity UI types.
    /// </summary>
    public sealed class OccurrencesPresenter : IDisposable
    {
        private static class Sfx
        {
            public const string LetterArrived = "sfx_occurrences_letter_arrived";
            public const string Opened        = "sfx_occurrences_opened";
            public const string OpenedGood    = "sfx_occurrences_opened_good";
            public const string OpenedBad     = "sfx_occurrences_opened_bad";
            public const string Answered      = "sfx_occurrences_answered";
            public const string Refused       = "sfx_occurrences_refused";
        }

        private readonly OccurrencesManager     _manager;
        private readonly IAudioService          _audio;
        private readonly IHapticService         _haptics;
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

        /// <summary>
        /// The player tapped the letter: open it and show what is in it, until they close the window. A decision that is
        /// closed without an answer waits for them again.
        /// </summary>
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

            // Re-read while open: warehouses go on filling, so an option can become payable. The outcome of a decision is
            // kept here, because the manager forgets the decision with its answer.
            OccurrencePopupData? outcome = null;
            window.Show(() => outcome ?? Describe(letter));
            window.PlayChanges();

            while (window.IsOpen)
            {
                OccurrencePopupChoice? choice = await window.WaitForChoice();
                if (!choice.HasValue) continue;   // closed by a tap outside

                if (choice.Value.Option is not { } option)
                {
                    window.Close();
                }
                else if (Answer(letter, option) is { } answered)
                {
                    outcome = answered;
                    window.PlayOutcome();
                }
            }
        }

        /// <summary>An opened letter for its window, a decision with its options as they are now.</summary>
        public OccurrencePopupData Describe(Occurrence letter)
        {
            bool nothingTaken = letter.Definition.Kind == OccurrenceKind.BadIncident && letter.Changes.IsEmpty;

            return Describe(letter, letter.Definition.TextKey, DescribeOptions(letter), letter.Changes,
                            note: nothingTaken ? Resolve(OccurrencesUIText.NothingToLose) : null);
        }

        /// <summary>The player chose an option of the open decision.</summary>
        /// <returns>What came of it, for the window. Null when refused: nothing was paid and the decision is still open.</returns>
        public OccurrencePopupData? Answer(Occurrence letter, int option)
        {
            // The manager checks the cost now, not what the window showed.
            var changes = _manager.Answer(option);
            if (changes == null)
            {
                _audio.PlaySfx(Sfx.Refused);
                return null;
            }

            _audio.PlaySfx(Sfx.Answered);
            _haptics.TriggerLight();
            return Describe(letter, ((DecisionDefinition)letter.Definition).OutcomeKey(option),
                            Array.Empty<DecisionOptionViewData>(), changes, note: null);
        }

        // ── Private ───────────────────────────────────────────────────────────────

        private OccurrencePopupData Describe(Occurrence letter, string textKey, IReadOnlyList<DecisionOptionViewData> options,
                                             OccurrenceChanges changes, string note)
        {
            var    character = letter.Definition.Character;   // a UnityEngine.Object: not `?.`
            string sender    = null;
            Sprite portrait  = null;
            if (character != null)
            {
                sender   = Resolve(OccurrencesUIText.Sender, _localization.Resolve(OccurrenceDefinition.StringTable, character.NameKey));
                portrait = character.Portrait;
            }

            return new OccurrencePopupData(sender, portrait, StoryText(letter, letter.Definition.TitleKey), StoryText(letter, textKey),
                                           options, DescribeChanges(changes), note);
        }

        private IReadOnlyList<DecisionOptionViewData> DescribeOptions(Occurrence letter) =>
            letter.Definition is DecisionDefinition decision
                ? decision.Options.Select((_, i) => new DecisionOptionViewData(
                      StoryText(letter, decision.OptionKey(i)), DescribeCost(_manager.CostOf(i)), _manager.CanAfford(i))).ToList()
                : Array.Empty<DecisionOptionViewData>();

        /// <summary>Gold, then trade resources.</summary>
        private List<CostLineViewData> DescribeCost(ResourceCost cost)
        {
            var lines = new List<CostLineViewData>();
            if (cost.Gold > 0) lines.Add(new CostLineViewData(Amount(cost.Gold), null));
            foreach (var line in cost.TradeResources)
                lines.Add(new CostLineViewData(Resolve(OccurrencesUIText.CostUnits, Amount(line.Units), ResourceName(line.Type)), line.Type));
            return lines;
        }

        private string ResourceName(TradeResourceType type) =>
            _localization.Resolve(TradeResourceDefinition.StringTable, _tradeResources.NameKeyFor(type));

        /// <summary>In a template the city's name fills the gap.</summary>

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
                string name = ResourceName(change.Type);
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
