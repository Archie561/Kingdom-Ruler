using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using VContainer;
using KingdomRuler.Systems.Clock;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Systems.Save;

namespace KingdomRuler.Modules.Laws
{
    /// <summary>
    /// The Laws mechanic's entry point: its lifecycle, its clock, and every Ledger transaction it
    /// makes. The only class in the module that touches the Ledger or the clock.
    /// </summary>
    public sealed class LawsManager
    {
        private readonly KingdomLedger _ledger;
        private readonly IClock        _clock;
        private readonly LawsConfig    _config;
        private readonly LawQueue      _queue;

        /// <summary>Raised whenever the queue changes: a card resolved, matured or was refilled.</summary>
        public event Action QueueChanged;

        [Inject]
        public LawsManager(KingdomLedger ledger, IClock clock, LawsConfig config)
            : this(ledger, clock, config, new System.Random()) { }

        /// <summary>Takes a seeded RNG so tests can pin the draw order.</summary>
        public LawsManager(KingdomLedger ledger, IClock clock, LawsConfig config, System.Random rng)
        {
            _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            _clock  = clock  ?? throw new ArgumentNullException(nameof(clock));
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _queue  = new LawQueue(config, rng);

            // The manager and the clock are root-scope singletons, so this is never unsubscribed.
            _clock.Ticked += AdvanceTo;
        }

        // ── Queue ─────────────────────────────────────────────────────────────────

        public LawCardDefinition ActiveCard   => _queue.ActiveCard;
        public int HeldCardCount              => _queue.HeldCount;
        public int ReplenishingCardCount      => _queue.ReplenishingCount;
        public int MaxCardCount               => _queue.MaxCount;
        public float SecondsUntilNextCard     => _queue.SecondsUntilNextCard(_clock.UtcNow);
        public float SecondsUntilQueueFull    => _queue.SecondsUntilFull(_clock.UtcNow);

        /// <summary>Settle replenishment up to <paramref name="now"/>. Runs on every clock tick.</summary>
        public void AdvanceTo(DateTime now)
        {
            if (_queue.Advance(now)) QueueChanged?.Invoke();
        }

        // ── Lifecycle ─────────────────────────────────────────────────────────────

        public void InitializeNewGame()
        {
            WarnIfNoCards();
            _queue.StartEmpty(_clock.UtcNow);
        }

        /// <summary>Restore a save, then settle the time the app was closed.</summary>
        public void LoadFromDto(LawsStateDto dto)
        {
            if (dto == null)
            {
                InitializeNewGame();
                return;
            }

            WarnIfNoCards();
            var now = _clock.UtcNow;

            // A missing or unreadable deadline restarts the countdown rather than dropping the queue.
            var nextDue = DateTime.TryParse(dto.NextReplenishDueUtc, null,
                                            DateTimeStyles.RoundtripKind, out var parsed)
                ? parsed
                : now.AddSeconds(_config.CardReplenishTimeSeconds);

            _queue.Restore(dto.ActiveCardId, dto.RemainingDeckCardIds, dto.LastDrawnCardId,
                           dto.CardsReplenishing, nextDue);
            AdvanceTo(now);
        }

        public LawsStateDto ToDto() => new LawsStateDto
        {
            ActiveCardId         = _queue.ActiveCard != null ? _queue.ActiveCard.CardId : null,
            LastDrawnCardId      = _queue.LastDrawnCardId,
            RemainingDeckCardIds = _queue.RemainingDeckCardIds(),
            CardsReplenishing    = _queue.ReplenishingCount,
            NextReplenishDueUtc  = _queue.NextReplenishDueUtc?.ToString("O")
        };

        // ── Card decisions ────────────────────────────────────────────────────────

        /// <summary>Apply the shown card's effects for this decision and move the queue on.</summary>
        /// <returns>
        /// What really changed, one entry per characteristic. A loss stops at zero progress, so it can be smaller
        /// than the card says; a characteristic that did not change is left out. Empty when no card is shown.
        /// </returns>
        public IReadOnlyList<LawCardEffect> ResolveActiveCard(LawDecision decision)
        {
            var card = _queue.TakeActiveCard(_clock.UtcNow);
            if (card == null) return Array.Empty<LawCardEffect>();

            var changes = ApplyEffects(card.EffectsOf(decision));
            QueueChanged?.Invoke();
            return changes;
        }

        // ── Crystal purchases ─────────────────────────────────────────────────────
        // Each price sits next to the transaction that charges it, so the price shown is the price taken.

        /// <summary>Crystals to mature every replenishing card now. 0 when nothing is replenishing.</summary>
        public int RefillCost => _queue.ReplenishingCount * _config.CrystalCostPerRefill;

        public bool CanAffordRefill => RefillCost > 0 && _ledger.Crystals >= RefillCost;

        public bool TryRefill()
        {
            if (RefillCost <= 0 || !_ledger.SpendCrystals(RefillCost)) return false;

            _queue.CompleteReplenishment();
            QueueChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Crystals to finish this characteristic's current level: points remaining ÷
        /// <c>PointsPerCrystal</c>, rounded to the nearest crystal (halves up), minimum 1. 0 when
        /// nothing remains.
        /// </summary>
        /// <remarks>
        /// Rounding is set explicitly: C#'s default rounds halves to even, which would price 25
        /// points at 2 crystals but 35 at 4. The result always fits an int, because the curve caps
        /// a level's requirement.
        /// </remarks>
        public int BuyUpCost(CharacteristicType type)
        {
            if (_config.PointsPerCrystal <= 0)
                throw new InvalidOperationException("LawsConfig.PointsPerCrystal must be greater than 0.");

            int remaining = _ledger.PointsRemainingForNextLevel(type);
            if (remaining <= 0) return 0;

            double crystals = Math.Round((double)remaining / _config.PointsPerCrystal, MidpointRounding.AwayFromZero);
            return Math.Max(1, (int)crystals);
        }

        public bool CanAffordBuyUp(CharacteristicType type)
        {
            int cost = BuyUpCost(type);
            return cost > 0 && _ledger.Crystals >= cost;
        }

        public bool TryBuyUp(CharacteristicType type)
        {
            int cost = BuyUpCost(type);
            if (cost <= 0)
            {
                // The Ledger levels a characteristic up the moment it has enough points, so there is
                // always something left to buy. Refuse rather than charge for nothing.
                Debug.LogError($"[LawsManager] Nothing left to buy for {type} — refusing to charge crystals.");
                return false;
            }

            if (!_ledger.SpendCrystals(cost)) return false;

            _ledger.AddCharacteristicPoints(type, _ledger.PointsRemainingForNextLevel(type));
            return true;
        }

        // ── Private ───────────────────────────────────────────────────────────────

        private IReadOnlyList<LawCardEffect> ApplyEffects(LawCardEffect[] effects)
        {
            var changes = new List<LawCardEffect>();
            if (effects == null) return changes;

            foreach (var effect in effects)
            {
                int change = Apply(effect);

                // A card may name a characteristic twice; the player sees one change.
                int index = changes.FindIndex(c => c.Characteristic == effect.Characteristic);
                if (index < 0) changes.Add(new LawCardEffect(effect.Characteristic, change));
                else           changes[index] = new LawCardEffect(effect.Characteristic, changes[index].Points + change);
            }

            changes.RemoveAll(c => c.Points == 0);
            return changes;
        }

        /// <summary>Returns the signed points the characteristic really changed by.</summary>
        private int Apply(LawCardEffect effect)
        {
            // Cards author one signed number; the Ledger takes gains and losses through separate methods.
            if (effect.Points < 0)
                return -_ledger.ReduceCharacteristicPoints(effect.Characteristic, -effect.Points);

            _ledger.AddCharacteristicPoints(effect.Characteristic, effect.Points);
            return effect.Points;
        }

        private void WarnIfNoCards()
        {
            if (_config.AllCards == null || _config.AllCards.Length == 0)
                Debug.LogWarning("[LawsManager] LawsConfig has no cards — the Laws screen will stay in its waiting state.");
        }
    }
}
