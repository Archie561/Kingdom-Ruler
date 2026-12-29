using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using KingdomRuler.Systems.Clock;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Systems.Save;
using VContainer;

namespace KingdomRuler.Modules.RandomOccurrences
{
    /// <summary>
    /// The Random Occurrences mechanic's entry point (GDD §10): when a letter waits, what is in it, and when the next one
    /// comes. The only class in the module that touches the Ledger or the clock.
    /// </summary>
    /// <remarks>
    /// <para><b>One at a time.</b> Either a letter waits or a countdown to the next one runs, never both, so the due time alone
    /// says which. The countdown starts when a letter is dealt with: news and incidents when they are opened, a decision when
    /// it is answered.</para>
    ///
    /// <para><b>What is in a letter is drawn when it is opened</b>, not when it arrives. So it always fits the cities the player
    /// has at that moment.</para>
    ///
    /// <para><b>An opened decision is kept until it is answered</b>, and saved, so putting it aside or closing the game never
    /// swaps it for another one.</para>
    /// </remarks>
    public sealed class OccurrencesManager
    {
        private readonly KingdomLedger     _ledger;
        private readonly IClock            _clock;
        private readonly OccurrencesConfig _config;
        private readonly System.Random     _rng;
        private readonly OccurrencePicker  _picker;

        /// <summary>When the next letter comes. Null while one waits.</summary>
        private DateTime? _nextDueUtc;

        /// <summary>The decision the player has opened and not answered.</summary>
        private Occurrence _openDecision;

        /// <summary>
        /// <see cref="IsWaiting"/> changed: a letter has arrived, or was dealt with. Not raised by a load, so that a letter
        /// that came while the app was closed makes no sound at startup. Its first subscriber is the letter on the Kingdom
        /// screen.
        /// </summary>
        public event Action WaitingChanged;

        [Inject]
        public OccurrencesManager(KingdomLedger ledger, IClock clock, OccurrencesConfig config)
            : this(ledger, clock, config, new System.Random()) { }

        /// <summary>Takes a seeded RNG so tests can reproduce what comes.</summary>
        public OccurrencesManager(KingdomLedger ledger, IClock clock, OccurrencesConfig config, System.Random rng)
        {
            _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            _clock  = clock  ?? throw new ArgumentNullException(nameof(clock));
            if (config == null) throw new ArgumentNullException(nameof(config));   // a UnityEngine.Object: not `??`
            _config = config;
            _rng    = rng ?? throw new ArgumentNullException(nameof(rng));
            _picker = new OccurrencePicker(config, rng);

            // The manager and the clock are root-scope singletons, so this is never unsubscribed.
            _clock.Ticked += AdvanceTo;
        }

        // ── Lifecycle ─────────────────────────────────────────────────────────────

        /// <summary>The first letter waits at once, and it is a good one. Also how a save from before this mechanic starts.</summary>
        public void InitializeNewGame()
        {
            _picker.StartNew();
            _nextDueUtc   = null;
            _openDecision = null;
        }

        /// <summary>Restore a save; a letter that came due meanwhile waits. Null starts afresh.</summary>
        /// <remarks>
        /// Defensive, because the save is plain JSON on the device: a kind or an occurrence that is not in the game is skipped,
        /// and a missing or unreadable due time means that a letter waits.
        /// </remarks>
        public void LoadFromDto(OccurrencesStateDto dto)
        {
            if (dto == null)
            {
                InitializeNewGame();
                return;
            }

            _picker.Restore(ParseKinds(dto.Bag), dto.SeenIds ?? new List<string>());
            _openDecision = _picker.Find(dto.OpenDecisionId) is DecisionDefinition decision
                ? new Occurrence(decision, dto.OpenDecisionCityId)
                : null;

            _nextDueUtc = _openDecision == null ? ParseUtc(dto.NextDueUtc) : null;
            Settle(_clock.UtcNow);
        }

        public OccurrencesStateDto ToDto() => new()
        {
            NextDueUtc         = _nextDueUtc?.ToString("O"),
            Bag                = _picker.Bag.Select(kind => kind.ToString()).ToList(),
            SeenIds            = _picker.SeenIds.ToList(),
            OpenDecisionId     = _openDecision?.Definition.OccurrenceId,
            OpenDecisionCityId = _openDecision?.CityId
        };

        /// <summary>Let a letter arrive once its time has come. Runs on every clock tick; cheap when nothing is due.</summary>
        public void AdvanceTo(DateTime now)
        {
            if (Settle(now)) WaitingChanged?.Invoke();
        }

        // ── The letter ────────────────────────────────────────────────────────────

        /// <summary>A letter is there to be opened, or a decision to be answered.</summary>
        public bool IsWaiting => !_nextDueUtc.HasValue && _picker.HasContent;

        /// <summary>
        /// Open the waiting letter. News and incidents are dealt with by that. A decision stays, the same one however often it
        /// is opened, until <see cref="Answer"/>. Null when none waits.
        /// </summary>
        public Occurrence Open()
        {
            if (!IsWaiting) return null;

            var cities = _ledger.Kingdom.Cities;
            if (_openDecision != null && OccurrencePicker.StillFits(_openDecision, cities)) return _openDecision;

            var occurrence = _picker.Pick(cities);
            if (occurrence == null)
                Debug.LogError("[OccurrencesManager] No occurrence fits this player; the next one is tried later.");

            _openDecision = occurrence?.Definition is DecisionDefinition ? occurrence : null;
            if (_openDecision == null) StartCountdown();
            return occurrence;
        }

        /// <summary>
        /// Choose an option of the open decision, by its place in the list. False when no decision is open or it has no such
        /// option. What the option costs and brings is not applied yet.
        /// </summary>
        public bool Answer(int option)
        {
            if (_openDecision?.Definition is not DecisionDefinition decision) return false;
            if (option < 0 || option >= decision.Options.Length) return false;

            _openDecision = null;
            StartCountdown();
            return true;
        }

        // ── Private ───────────────────────────────────────────────────────────────

        private void StartCountdown()
        {
            double shortest = Math.Max(0d, _config.MinMinutesBetween);
            double minutes  = shortest + _rng.NextDouble() * (LongestMinutes - shortest);
            _nextDueUtc = _clock.UtcNow.AddMinutes(minutes);
            WaitingChanged?.Invoke();
        }

        private double LongestMinutes => Math.Max(_config.MinMinutesBetween, _config.MaxMinutesBetween);

        /// <summary>True when a letter has just arrived.</summary>
        private bool Settle(DateTime now)
        {
            if (!_nextDueUtc.HasValue) return false;

            // Never further away than the longest wait: a clock moved back must not hold letters up (ARCHITECTURE.md §4.5).
            var latest = now.AddMinutes(LongestMinutes);
            if (_nextDueUtc.Value > latest) _nextDueUtc = latest;

            if (now < _nextDueUtc.Value) return false;
            _nextDueUtc = null;
            return true;
        }

        /// <summary>By member name only: <c>Enum.TryParse</c> alone also accepts "3" or "99".</summary>
        private static IEnumerable<OccurrenceKind> ParseKinds(List<string> names)
        {
            foreach (var name in names ?? new List<string>())
                if (Enum.TryParse(name, out OccurrenceKind kind) && kind.ToString() == name) yield return kind;
        }

        private static DateTime? ParseUtc(string iso) =>
            DateTime.TryParse(iso, null, DateTimeStyles.RoundtripKind, out var parsed) ? parsed : null;
    }
}
