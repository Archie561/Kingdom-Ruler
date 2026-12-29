using System;
using UnityEngine;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Systems.Save;
using KingdomRuler.Modules.Laws;
using KingdomRuler.Modules.Trade;
using KingdomRuler.Modules.Economy;
using KingdomRuler.Modules.Cities;
using KingdomRuler.Modules.RandomOccurrences;

namespace KingdomRuler.Core
{
    /// <summary>
    /// Owns the game's save lifecycle: hydrating every system on startup, and writing
    /// state back out at the moments the player might not come back from.
    /// </summary>
    /// <remarks>
    /// In <c>Core</c> because it is the one class that legitimately knows every module
    /// (<c>ARCHITECTURE.md</c> §4.1). Each module maps its own state to and from its DTO; this
    /// only sequences those calls.
    /// </remarks>
    public sealed class GameStateCoordinator : IDisposable
    {
        private readonly ISaveService            _saveService;
        private readonly KingdomLedger           _ledger;
        private readonly LawsManager             _laws;
        private readonly TradeManager            _trade;
        private readonly EconomyManager          _economy;
        private readonly CitiesManager           _cities;
        private readonly OccurrencesManager      _occurrences;

        private bool _isHydrated;

        public GameStateCoordinator(
            ISaveService            saveService,
            KingdomLedger           ledger,
            LawsManager             laws,
            TradeManager            trade,
            EconomyManager          economy,
            CitiesManager           cities,
            OccurrencesManager      occurrences)
        {
            _saveService = saveService ?? throw new ArgumentNullException(nameof(saveService));
            _ledger      = ledger      ?? throw new ArgumentNullException(nameof(ledger));
            _laws        = laws        ?? throw new ArgumentNullException(nameof(laws));
            _trade       = trade       ?? throw new ArgumentNullException(nameof(trade));
            _economy     = economy     ?? throw new ArgumentNullException(nameof(economy));
            _cities      = cities      ?? throw new ArgumentNullException(nameof(cities));
            _occurrences = occurrences ?? throw new ArgumentNullException(nameof(occurrences));

            Application.focusChanged += OnFocusChanged;
            Application.quitting     += OnQuitting;
        }

        /// <summary>
        /// Bring every system up: from the save file if there is a readable one, otherwise
        /// from a fresh start. Call once, before any View exists.
        /// </summary>
        /// <remarks>Load and fresh-start are mutually exclusive by construction.</remarks>
        public void LoadOrInitialize()
        {
            if (_isHydrated)
            {
                Debug.LogWarning("[GameStateCoordinator] LoadOrInitialize called twice — ignoring.");
                return;
            }
            _isHydrated = true;

            var state = _saveService.Load();
            if (state == null)
            {
                StartNewGame();
                return;
            }

            _ledger.LoadFromDto(state.Ledger);

            // Cities has no section of its own: what it needs is in the Ledger's. It comes before the modules its
            // region bonuses help: Economy settles the time away inside its own load, so the bonuses must be complete by then.
            _cities.ReconcileLoadedKingdom();

            // Each module settles its own offline progress inside LoadFromDto. Warehouse regen is
            // deliberately not settled here: Trade does it in its own load, once capacities are final.
            if (state.Laws              != null) _laws.LoadFromDto(state.Laws);
            else                                 _laws.InitializeNewGame();
            if (state.Trade             != null) _trade.LoadFromDto(state.Trade);
            else                                 _trade.InitializeNewGame();

            // After the Ledger: a save from before Economy existed gets the starting gold added to
            // the balance it already has.
            if (state.Economy           != null) _economy.LoadFromDto(state.Economy);
            else                                 _economy.InitializeNewGame();
            if (state.Occurrences       != null) _occurrences.LoadFromDto(state.Occurrences);
            else                                 _occurrences.InitializeNewGame();
        }

        /// <summary>Write current state to disk. Safe to call at any time.</summary>
        public bool Save()
        {
            if (!_isHydrated)
            {
                // Saving before hydrating would overwrite a real save with a blank game.
                Debug.LogWarning("[GameStateCoordinator] Save requested before load — refusing.");
                return false;
            }

            return _saveService.Save(new GameStateDto
            {
                SchemaVersion     = GameStateDto.CurrentSchemaVersion,
                Ledger            = _ledger.ToDto(),
                Laws              = _laws.ToDto(),
                Trade             = _trade.ToDto(),
                Economy           = _economy.ToDto(),
                Occurrences       = _occurrences.ToDto()
            });
        }

        public void Dispose()
        {
            Application.focusChanged -= OnFocusChanged;
            Application.quitting     -= OnQuitting;
        }

        // ── Private ───────────────────────────────────────────────────────────────

        private void StartNewGame()
        {
            _laws.InitializeNewGame();
            // Seeds base warehouse capacities, the first batch of offers, and the regen baseline.
            _trade.InitializeNewGame();
            // Grants the starting gold: exactly the cheapest business's price (GDD §8).
            _economy.InitializeNewGame();
            // The first letter waits at once.
            _occurrences.InitializeNewGame();
        }

        private void OnFocusChanged(bool hasFocus)
        {
            // The last dependable moment to save: on mobile the OS may kill a backgrounded app
            // without any further callback.
            if (!hasFocus) Save();
        }

        private void OnQuitting() => Save();
    }
}
