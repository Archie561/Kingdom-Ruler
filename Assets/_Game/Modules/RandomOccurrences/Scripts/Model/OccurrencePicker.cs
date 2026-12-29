using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Modules.RandomOccurrences
{
    /// <summary>
    /// Which occurrence comes next (GDD §10): first its kind, from a bag, then one of that kind that fits the player.
    /// Pure: handed the cities and whether there is an income, never reading the Ledger.
    /// </summary>
    /// <remarks>
    /// <para><b>A bag, not a chance for each letter.</b> The bag is emptied before it is filled again, so the mix is exact and
    /// bad incidents cannot pile up.</para>
    ///
    /// <para><b>None comes twice before all of its kind that fit have been seen.</b> The seen ones are remembered and not a
    /// shuffled list of what is left, because which ones fit changes whenever a city is built or demolished, and with the first business.</para>
    /// </remarks>
    public sealed class OccurrencePicker
    {
        private readonly OccurrencesConfig _config;
        private readonly System.Random     _rng;

        private readonly List<OccurrenceDefinition> _all  = new();
        private readonly List<OccurrenceKind>       _bag  = new();   // the next one first
        private readonly List<string>               _seen = new();   // the most recent one last

        public OccurrencePicker(OccurrencesConfig config, System.Random rng)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));   // a UnityEngine.Object: not `??`
            _config = config;
            _rng    = rng ?? throw new ArgumentNullException(nameof(rng));

            IndexContent();
        }

        /// <summary>False only when the config lists nothing, which is a wiring mistake.</summary>
        public bool HasContent => _all.Count > 0;

        /// <summary>The kinds left in the bag, the next one first. For the save.</summary>
        public IReadOnlyList<OccurrenceKind> Bag => _bag;

        /// <summary>The occurrences that will not come again yet, the most recent one last. For the save.</summary>
        public IReadOnlyList<string> SeenIds => _seen;

        /// <summary>Nothing seen yet, and a full bag whose first one is a good incident: the first letter has to be worth opening.</summary>
        public void StartNew()
        {
            _seen.Clear();
            FillBag();

            int good = _bag.IndexOf(OccurrenceKind.GoodIncident);
            if (good > 0) (_bag[0], _bag[good]) = (_bag[good], _bag[0]);
        }

        /// <summary>Go on where a save left off. Occurrences that are gone from the game are skipped.</summary>
        public void Restore(IEnumerable<OccurrenceKind> bag, IEnumerable<string> seenIds)
        {
            _bag.Clear();
            _bag.AddRange(bag);
            _seen.Clear();
            _seen.AddRange(seenIds.Where(id => Find(id) != null).Distinct());
        }

        /// <summary>Draw the next one. Null only when nothing at all fits, which <c>OccurrencesContentTests</c> rules out.</summary>
        /// <param name="hasIncome">False for a player without a single business: nothing that <see cref="OccurrenceDefinition.TakesGold"/>.</param>
        public Occurrence Pick(IReadOnlyList<StandingCity> cities, bool hasIncome)
        {
            // A kind that has nothing for this player is passed over. What is left of this bag and one full bag hold every
            // kind there is, so looking further would find nothing new.
            for (int bags = 0; bags < 2; bags++)
            {
                if (_bag.Count == 0) FillBag();
                while (_bag.Count > 0)
                {
                    var kind = _bag[0];
                    _bag.RemoveAt(0);

                    var definition = PickOfKind(kind, cities, hasIncome);
                    if (definition != null) return new Occurrence(definition, CityFor(definition, cities));
                }
            }
            return null;
        }

        /// <summary>Whether an occurrence drawn earlier still makes sense: the city it is about may have been demolished.</summary>
        public static bool StillFits(Occurrence occurrence, IReadOnlyList<StandingCity> cities) =>
            occurrence.CityId == null || cities.Any(city => city.CityId == occurrence.CityId);

        /// <summary>Null for an id that is not in the game.</summary>
        public OccurrenceDefinition Find(string occurrenceId) => _all.Find(o => o.OccurrenceId == occurrenceId);

        // ── Private ───────────────────────────────────────────────────────────────

        private OccurrenceDefinition PickOfKind(OccurrenceKind kind, IReadOnlyList<StandingCity> cities, bool hasIncome)
        {
            var fitting = _all.FindAll(o => o.Kind == kind && FitsCities(o, cities) && (hasIncome || !o.TakesGold));
            if (fitting.Count == 0) return null;

            var candidates = fitting.FindAll(o => !_seen.Contains(o.OccurrenceId));
            if (candidates.Count == 0)
            {
                // All of them have been seen: start over, but not with the one that came last.
                string last = _seen.FindLast(id => Find(id).Kind == kind);
                _seen.RemoveAll(id => Find(id).Kind == kind);
                candidates = fitting.Count > 1 ? fitting.FindAll(o => o.OccurrenceId != last) : fitting;
            }

            var picked = candidates[_rng.Next(candidates.Count)];
            _seen.Add(picked.OccurrenceId);
            return picked;
        }

        private static bool FitsCities(OccurrenceDefinition occurrence, IReadOnlyList<StandingCity> cities) => occurrence.CityTie switch
        {
            CityTie.None    => true,
            CityTie.AnyCity => cities.Count > 0,
            _               => cities.Any(city => city.CityId == occurrence.CityId)
        };

        private string CityFor(OccurrenceDefinition occurrence, IReadOnlyList<StandingCity> cities) => occurrence.CityTie switch
        {
            CityTie.None    => null,
            CityTie.AnyCity => cities[_rng.Next(cities.Count)].CityId,
            _               => occurrence.CityId
        };

        private void FillBag()
        {
            _bag.Clear();
            foreach (OccurrenceKind kind in Enum.GetValues(typeof(OccurrenceKind)))
                _bag.AddRange(Enumerable.Repeat(kind, _config.CountInBag(kind)));

            // Fisher–Yates.
            for (int i = _bag.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                (_bag[i], _bag[j]) = (_bag[j], _bag[i]);
            }
        }

        /// <summary>
        /// Empty slots and ids are skipped, and a repeated id keeps the first. All are content mistakes
        /// <c>OccurrencesContentTests</c> fails on, so here they only log.
        /// </summary>
        private void IndexContent()
        {
            foreach (var occurrence in _config.Occurrences)
            {
                if (occurrence == null || string.IsNullOrWhiteSpace(occurrence.OccurrenceId) || Find(occurrence.OccurrenceId) != null)
                {
                    Debug.LogError("[OccurrencePicker] OccurrencesConfig lists an empty occurrence, or one whose OccurrenceId is missing or already used; skipped.");
                    continue;
                }
                _all.Add(occurrence);
            }
        }
    }
}
