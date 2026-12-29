using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.Localization;
using UnityEngine;
using KingdomRuler.Modules.Cities;
using KingdomRuler.Modules.RandomOccurrences;
using KingdomRuler.Modules.RandomOccurrences.UI;
using KingdomRuler.Tests.EditMode.Systems;

namespace KingdomRuler.Tests.EditMode.Modules.RandomOccurrences
{
    /// <summary>
    /// Checks the <b>real</b> occurrences, characters and their texts in the project, rather than data a test builds for itself.
    /// </summary>
    /// <remarks>
    /// A wiring mistake or a broken rule of GDD §10 fails; unfinished content — an untranslated entry, missing art — only
    /// warns (<c>ARCHITECTURE.md</c> §8).
    /// </remarks>
    public sealed class OccurrencesContentTests
    {
        private static OccurrencesConfig Config => ProjectAssets.TheOnly<OccurrencesConfig>();

        private static IEnumerable<OccurrenceKind> Kinds => Enum.GetValues(typeof(OccurrenceKind)).Cast<OccurrenceKind>();

        // ── Wiring ────────────────────────────────────────────────────────────────

        [Test]
        public void EveryOccurrenceAsset_IsListedExactlyOnce()
        {
            var listed = Config.Occurrences;
            CollectionAssert.AllItemsAreNotNull(listed, "OccurrencesConfig has an empty slot.");

            AssertNone(ProjectAssets.All<OccurrenceDefinition>()
                .Where(asset => listed.Count(o => o == asset) != 1)
                .Select(asset => $"{asset.name} is on OccurrencesConfig {listed.Count(o => o == asset)} times."));
        }

        /// <summary>The id is the save key and the localization key, so a shared one mixes up two occurrences.</summary>
        [Test]
        public void EveryId_IsSetAndUnique()
        {
            var ids = Config.Occurrences.Select(o => o.OccurrenceId)
                .Concat(ProjectAssets.All<CharacterDefinition>().Select(c => c.CharacterId)).ToList();

            Assert.IsFalse(ids.Any(string.IsNullOrWhiteSpace), "An occurrence or a character has no id.");
            CollectionAssert.AllItemsAreUnique(ids);
        }

        [Test]
        public void EveryText_ExistsInEveryLocale()
        {
            var text = new LocalizationCheck(OccurrenceDefinition.StringTable);
            foreach (var occurrence in Config.Occurrences)
                foreach (var key in KeysOf(occurrence)) text.Require(key);
            foreach (var character in ProjectAssets.All<CharacterDefinition>()) text.Require(character.NameKey);
            text.Report();
        }

        [Test]
        public void EveryCodeResolvedMessage_ExistsInEveryLocale()
        {
            var text = new LocalizationCheck(OccurrencesUIText.StringTable);
            foreach (var key in OccurrencesUIText.AllKeys) text.Require(key);
            text.Report();
        }

        // ── Cities ────────────────────────────────────────────────────────────────

        /// <summary>
        /// An occurrence names its city by id, because modules cannot know each other's types. Nothing else would notice
        /// a mistyped one: the occurrence would simply never come.
        /// </summary>
        [Test]
        public void EveryCityTie_NamesACityOfTheGame_OrNone()
        {
            var cities = ProjectAssets.TheOnly<CitiesConfig>().Regions.SelectMany(r => r.Cities).Select(c => c.CityId).ToList();

            AssertNone(Config.Occurrences
                .Where(o => o.CityTie == CityTie.OneCity ? !cities.Contains(o.CityId) : !string.IsNullOrEmpty(o.CityId))
                .Select(o => $"{o.name}: tied to {o.CityTie}, with the city id '{o.CityId}'."));
        }

        /// <summary>
        /// A template without the gap never names the city, and any other occurrence with one would show the player
        /// "{0}". Ukrainian quotes the name, so that it stands in its basic form after "місто".
        /// </summary>
        [Test]
        public void TheGapForACity_IsInTemplates_AndNowhereElse()
        {
            var problems = new List<string>();
            foreach (var occurrence in Config.Occurrences)
                foreach (var table in LocalizationEditorSettings.GetStringTableCollection(OccurrenceDefinition.StringTable).StringTables)
                {
                    string locale = table.LocaleIdentifier.Code;
                    var    texts  = KeysOf(occurrence).Select(key => table.GetEntry(key)?.Value ?? string.Empty).ToList();
                    bool   hasGap = texts.Any(t => t.Contains("{0}"));

                    if (hasGap != (occurrence.CityTie == CityTie.AnyCity))
                        problems.Add($"{occurrence.name} [{locale}]: tied to {occurrence.CityTie}, {(hasGap ? "with" : "without")} a gap for a city.");
                    if (locale == "uk" && texts.Any(t => t.Replace("«{0}»", string.Empty).Contains("{0}")))
                        problems.Add($"{occurrence.name} [uk]: the city has to be written as «{{0}}».");
                }

            AssertNone(problems);
        }

        // ── The mix ───────────────────────────────────────────────────────────────

        [Test]
        public void TheTimeBetweenTwo_IsARealRange()
        {
            Assert.Greater(Config.MinMinutesBetween, 0f);
            Assert.GreaterOrEqual(Config.MaxMinutesBetween, Config.MinMinutesBetween);
        }

        /// <summary>GDD §10: players who meet more bad letters than good ones stop opening them.</summary>
        [Test]
        public void GoodIncidents_OutnumberBadOnes()
        {
            Assert.Greater(Config.GoodIncidents, Config.BadIncidents);
        }

        /// <summary>A player without a single city must be able to get every kind in the bag, and not the same one each time.</summary>
        [Test]
        public void EveryKindInTheBag_HasTwoThatNeedNoCity()
        {
            AssertNone(Kinds
                .Where(kind => Config.CountInBag(kind) > 0)
                .Where(kind => Config.Occurrences.Count(o => o.Kind == kind && o.CityTie == CityTie.None) < 2)
                .Select(kind => $"{kind}: fewer than two without a city."));
        }

        // ── Effects ───────────────────────────────────────────────────────────────

        [Test]
        public void AGoodIncident_OnlyGives_AndABadOneOnlyTakes()
        {
            AssertNone(Config.Occurrences.OfType<IncidentDefinition>()
                .Where(i => !PercentsOf(i.Effects).Any() || PercentsOf(i.Effects).Any(p => p > 0 != i.IsGood))
                .Select(i => $"{i.name}: IsGood is {i.IsGood}, effects are {string.Join(", ", PercentsOf(i.Effects))}."));
        }

        [Test]
        public void EveryDecision_HasACharacter_TwoOrThreeOptions_AndAFreeOne()
        {
            var problems = new List<string>();
            foreach (var decision in Config.Occurrences.OfType<DecisionDefinition>())
            {
                if (decision.Character == null) problems.Add($"{decision.name}: no character.");
                if (decision.Options.Length < 2 || decision.Options.Length > 3) problems.Add($"{decision.name}: {decision.Options.Length} options.");
                if (!decision.Options.Any(o => o.Cost.IsFree)) problems.Add($"{decision.name}: a player with nothing could not answer.");
            }

            AssertNone(problems);
        }

        /// <summary>A cost of more than a whole warehouse could never be paid, and a line of 0% or a repeated one is a mistake.</summary>
        [Test]
        public void EveryShare_MakesSense()
        {
            var problems = new List<string>();
            foreach (var occurrence in Config.Occurrences)
            {
                var options = (occurrence as DecisionDefinition)?.Options ?? Array.Empty<DecisionOption>();
                foreach (var cost in options.Select(o => o.Cost))
                {
                    if (cost.GoldPercent < 0 || cost.TradeResources.Any(r => r.Percent < 1 || r.Percent > 100))
                        problems.Add($"{occurrence.name}: a cost outside 1 to 100%.");
                    if (HasRepeats(cost.TradeResources.Select(r => r.Type))) problems.Add($"{occurrence.name}: a cost names something twice.");
                }

                var effects = options.Select(o => o.Effects).ToList();
                if (occurrence is IncidentDefinition incident) effects.Add(incident.Effects);
                foreach (var effect in effects)
                {
                    var shares = effect.TradeResources.Select(r => r.Percent).Concat(effect.Characteristics.Select(c => c.Percent));
                    if (shares.Any(p => p == 0 || Math.Abs(p) > 100)) problems.Add($"{occurrence.name}: an effect of 0% or of more than 100%.");
                    if (HasRepeats(effect.TradeResources.Select(r => r.Type)) || HasRepeats(effect.Characteristics.Select(c => c.Type)))
                        problems.Add($"{occurrence.name}: an effect names something twice.");
                }
            }

            AssertNone(problems);
        }

        /// <summary>At worst every trade resource takes two lines: what fitted, and what did not.</summary>
        [Test]
        public void EveryEffect_FitsTheWindow()
        {
            AssertNone(Config.Occurrences
                .SelectMany(o => o is DecisionDefinition d ? d.Options.Select(option => (o.name, option.Effects))
                               : o is IncidentDefinition i ? new[] { (o.name, i.Effects) }
                               : Array.Empty<(string, OccurrenceEffects)>())
                .Where(e => (e.Item2.GoldPercent != 0 ? 1 : 0) + e.Item2.TradeResources.Length * 2 + e.Item2.Characteristics.Length
                            > OccurrencePopup.ChangeLineCount)
                .Select(e => $"{e.Item1}: an effect with more than {OccurrencePopup.ChangeLineCount} lines."));
        }

        [Test]
        public void EveryCost_FitsItsOption()
        {
            AssertNone(Config.Occurrences.OfType<DecisionDefinition>()
                .SelectMany(d => d.Options.Select(option => (d.name, option.Cost)))
                .Where(o => (o.Cost.GoldPercent != 0 ? 1 : 0) + o.Cost.TradeResources.Length > DecisionOptionView.CostLineCount)
                .Select(o => $"{o.name}: an option that costs more than {DecisionOptionView.CostLineCount} different things."));
        }

        /// <summary>Missing art is normal mid-project: one grouped warning, never a failure.</summary>
        [Test]
        public void MissingPortraits_AreReportedNotFailed()
        {
            var missing = ProjectAssets.All<CharacterDefinition>().Where(c => c.Portrait == null).Select(c => c.name).ToList();

            if (missing.Count > 0) Debug.LogWarning($"Characters: {missing.Count} without a portrait — " + string.Join(", ", missing));
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        /// <summary>Every text of an occurrence, through the same derivation the game resolves with.</summary>
        private static IEnumerable<string> KeysOf(OccurrenceDefinition occurrence)
        {
            yield return occurrence.TitleKey;
            yield return occurrence.TextKey;
            if (occurrence is not DecisionDefinition decision) yield break;

            for (int i = 0; i < decision.Options.Length; i++)
            {
                yield return decision.OptionKey(i);
                yield return decision.OutcomeKey(i);
            }
        }

        /// <summary>Every share an effect gives or takes; none when it does nothing.</summary>
        private static IEnumerable<int> PercentsOf(OccurrenceEffects effects) =>
            new[] { effects.GoldPercent }.Where(p => p != 0)
                .Concat(effects.TradeResources.Select(r => r.Percent))
                .Concat(effects.Characteristics.Select(c => c.Percent));

        private static bool HasRepeats<T>(IEnumerable<T> items) => items.GroupBy(i => i).Any(group => group.Count() > 1);

        private static void AssertNone(IEnumerable<string> problems) => CollectionAssert.IsEmpty(problems, string.Join("\n", problems));
    }
}
