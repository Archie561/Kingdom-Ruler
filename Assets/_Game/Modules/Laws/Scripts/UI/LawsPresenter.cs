using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using KingdomRuler.Shared.Text;
using KingdomRuler.Systems.Audio;
using KingdomRuler.Systems.Haptics;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Systems.Localization;
using KingdomRuler.Systems.Popups;
using KingdomRuler.Systems.Popups.Confirm;
using KingdomRuler.Systems.ResourceHeader;

namespace KingdomRuler.Modules.Laws.UI
{
    /// <summary>
    /// Mediates between <see cref="LawsManager"/> and <see cref="LawsScreenView"/>: turns model
    /// state into localized view data, carries player actions back, and owns the feel hooks
    /// (sound, haptics). Plain C#, no Unity UI types.
    /// </summary>
    public sealed class LawsPresenter : IDisposable
    {
        private static class Sfx
        {
            public const string CardAccept   = "sfx_laws_card_accept";
            public const string CardReject   = "sfx_laws_card_reject";
            public const string CardArrive   = "sfx_laws_card_arrive";
            public const string LevelUp      = "sfx_laws_level_up";
            public const string CrystalSpend = "sfx_laws_crystal_spend";
        }

        private readonly LawsManager             _manager;
        private readonly KingdomLedger           _ledger;
        private readonly IAudioService           _audio;
        private readonly IHapticService          _haptics;
        private readonly ILocalizationService    _localization;
        private readonly CharacteristicRegistry  _characteristics;
        private readonly PopupSystem             _popups;
        private readonly ResourceHeaderPresenter _header;

        private bool _hadActiveCard;
        private bool _isScreenVisible;

        /// <summary>Anything on screen but the dials may have changed; re-render. The dials are polled.</summary>
        public event Action StateChanged;

        /// <summary>A card is now shown where none was, however it got there.</summary>
        public event Action CardArrived;

        public LawsPresenter(
            LawsManager             manager,
            KingdomLedger           ledger,
            IAudioService           audio,
            IHapticService          haptics,
            ILocalizationService    localization,
            CharacteristicRegistry  characteristics,
            PopupSystem             popups,
            ResourceHeaderPresenter header)
        {
            _manager      = manager      ?? throw new ArgumentNullException(nameof(manager));
            _ledger       = ledger       ?? throw new ArgumentNullException(nameof(ledger));
            _audio        = audio        ?? throw new ArgumentNullException(nameof(audio));
            _haptics      = haptics      ?? throw new ArgumentNullException(nameof(haptics));
            _localization = localization ?? throw new ArgumentNullException(nameof(localization));
            _header       = header       ?? throw new ArgumentNullException(nameof(header));

            // UnityEngine.Objects: `??` bypasses Unity's null check and would let a destroyed object through.
            if (characteristics == null) throw new ArgumentNullException(nameof(characteristics));
            if (popups == null)          throw new ArgumentNullException(nameof(popups));
            _characteristics = characteristics;
            _popups          = popups;

            _hadActiveCard = HasActiveCard;

            _manager.QueueChanged       += HandleQueueChanged;
            _header.LevelLanded         += CelebrateLevelUp;
            _localization.LocaleChanged += NotifyStateChanged;
        }

        public void Dispose()
        {
            _manager.QueueChanged       -= HandleQueueChanged;
            _header.LevelLanded         -= CelebrateLevelUp;
            _localization.LocaleChanged -= NotifyStateChanged;
        }

        // ── State the view reads ──────────────────────────────────────────────────

        public bool  HasActiveCard        => _manager.ActiveCard != null;
        public int   HeldCardCount        => _manager.HeldCardCount;
        public int   MaxCardCount         => _manager.MaxCardCount;
        public bool  IsReplenishing       => _manager.ReplenishingCardCount > 0;
        public float SecondsUntilNextCard => _manager.SecondsUntilNextCard;
        public int   RefillCost           => _manager.RefillCost;
        public bool  CanAffordRefill      => _manager.CanAffordRefill;

        /// <summary>No card shown and none on the way: the "council is preparing decrees" state.</summary>
        public bool IsWaiting => !HasActiveCard && !IsReplenishing;

        public bool TryGetActiveCard(out LawCardViewData card)
        {
            var definition = _manager.ActiveCard;
            if (definition == null)
            {
                card = default;
                return false;
            }

            card = new LawCardViewData(
                _localization.Resolve(LawCardDefinition.StringTable, definition.TitleKey),
                _localization.Resolve(LawCardDefinition.StringTable, definition.FlavorKey));
            return true;
        }

        /// <summary>
        /// Read every frame. The level and progress are the header's, which leave out points still flying to
        /// the dial. The characteristics popup uses the Ledger's own, because its prices do.
        /// </summary>
        public CharacteristicDialViewData GetDial(CharacteristicType type)
        {
            var shown = _header.GetCharacteristic(type);
            return new CharacteristicDialViewData(type, _characteristics.IconFor(type), shown.Level,
                                                  ProgressOf(shown.Level, shown.Points));
        }

        /// <summary>One row per characteristic, for the characteristics popup.</summary>
        public CharacteristicsPopupData GetCharacteristics()
        {
            var rows = new CharacteristicRowViewData[AllCharacteristics.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                var type  = AllCharacteristics[i];
                var state = _ledger.GetCharacteristic(type);

                rows[i] = new CharacteristicRowViewData(
                    type,
                    _characteristics.IconFor(type),
                    ResolveCharacteristicName(type),
                    _localization.Resolve(LawsUIText.StringTable, LawsUIText.CharacteristicLevel, state.Level),
                    state.Level,
                    state.PointsIntoCurrentLevel,
                    _ledger.PointsRequiredForLevel(state.Level),
                    ProgressOf(state.Level, state.PointsIntoCurrentLevel),
                    _manager.BuyUpCost(type));
            }
            return new CharacteristicsPopupData(rows);
        }

        // ── Player actions ────────────────────────────────────────────────────────

        /// <returns>What the law really changed, for the view to show. The level-up sound waits for the points to land.</returns>
        public IReadOnlyList<LawCardEffect> ResolveCard(LawDecision decision)
        {
            if (!HasActiveCard) return Array.Empty<LawCardEffect>();

            var changes = _manager.ResolveActiveCard(decision);
            _audio.PlaySfx(decision == LawDecision.Accept ? Sfx.CardAccept : Sfx.CardReject);
            _haptics.TriggerLight();
            return changes;
        }

        /// <summary>Ask the player to confirm the refill; charge only if they do.</summary>
        public async UniTaskVoid RequestRefill()
        {
            if (!CanAffordRefill) return;

            // The popup re-reads its data while open, so the price and countdown stay live.
            var choice = await _popups.Create<ConfirmPopup>().Ask(
                () => new ConfirmPopupData(
                    _localization.Resolve(LawsUIText.StringTable, LawsUIText.RefillTitle),
                    DescribeRefill(),
                    canConfirm: CanAffordRefill),
                closeWhen: () => RefillCost <= 0);

            // The price is re-read by the manager now, not taken from what the popup showed.
            if (choice != ConfirmPopupChoice.Confirm || !_manager.TryRefill()) return;

            _audio.PlaySfx(Sfx.CrystalSpend);
            _haptics.TriggerLight();
        }

        /// <summary>
        /// Open the characteristics popup and keep it open until the player taps outside it. Each
        /// buy-up press asks for confirmation on top; confirming closes only the confirmation.
        /// </summary>
        public async UniTaskVoid OpenCharacteristics()
        {
            var popup = _popups.Create<CharacteristicsPopup>().Show(GetCharacteristics);

            while (popup.IsOpen)
            {
                CharacteristicType? chosen = await popup.WaitForChoice();
                if (chosen.HasValue) await ConfirmBuyUp(chosen.Value);
            }
        }

        /// <summary>Only sound depends on this: a card arriving on a hidden screen stays silent.</summary>
        public void SetScreenVisible(bool visible)
        {
            if (_isScreenVisible == visible) return;
            _isScreenVisible = visible;

            if (visible) NotifyStateChanged();
        }

        // ── Private ───────────────────────────────────────────────────────────────

        private static readonly CharacteristicType[] AllCharacteristics =
            (CharacteristicType[])Enum.GetValues(typeof(CharacteristicType));

        private async UniTask ConfirmBuyUp(CharacteristicType type)
        {
            var choice = await _popups.Create<ConfirmPopup>().Ask(
                () => new ConfirmPopupData(
                    _localization.Resolve(LawsUIText.StringTable, LawsUIText.BuyUpTitle),
                    DescribeBuyUp(type),
                    canConfirm: _manager.CanAffordBuyUp(type)));

            // The price is re-read by the manager now, not taken from what the popup showed.
            if (choice != ConfirmPopupChoice.Confirm || !_manager.TryBuyUp(type)) return;

            // Nothing flies for a buy-up, so its level-up is celebrated at once. That plays the only haptic.
            _audio.PlaySfx(Sfx.CrystalSpend);
            CelebrateLevelUp(type);

            // The crystals spent may have been the ones for a refill.
            NotifyStateChanged();
        }

        private string DescribeBuyUp(CharacteristicType type)
        {
            string offer = _localization.Resolve(LawsUIText.StringTable, LawsUIText.BuyUpBody,
                _manager.BuyUpCost(type),
                ResolveCharacteristicName(type),
                _ledger.GetCharacteristic(type).Level + 1);

            return _manager.CanAffordBuyUp(type)
                ? offer
                : offer + "\n" + _localization.Resolve(LawsUIText.StringTable, LawsUIText.NotEnoughCrystals);
        }

        private float ProgressOf(int level, int points) =>
            Mathf.Clamp01((float)points / _ledger.PointsRequiredForLevel(level));

        private string ResolveCharacteristicName(CharacteristicType type) =>
            _localization.Resolve(CharacteristicDefinition.StringTable, _characteristics.NameKeyFor(type));

        private string DescribeRefill() =>
            _localization.Resolve(LawsUIText.StringTable, LawsUIText.RefillBody,
                RefillCost,
                TimeFormat.MinutesSeconds((int)Math.Ceiling(_manager.SecondsUntilQueueFull)));

        private void HandleQueueChanged()
        {
            bool hasCard     = HasActiveCard;
            bool cardArrived = hasCard && !_hadActiveCard;
            _hadActiveCard   = hasCard;

            if (cardArrived && _isScreenVisible) _audio.PlaySfx(Sfx.CardArrive);

            NotifyStateChanged();

            // After the refresh, so the view already shows the card it animates.
            if (cardArrived) CardArrived?.Invoke();
        }

        private void CelebrateLevelUp(CharacteristicType type)
        {
            _audio.PlaySfx(Sfx.LevelUp);
            _haptics.TriggerLight();
        }

        private void NotifyStateChanged() => StateChanged?.Invoke();
    }
}
