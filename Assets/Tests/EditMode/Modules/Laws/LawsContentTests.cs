using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using KingdomRuler.Modules.Laws;
using KingdomRuler.Modules.Laws.UI;
using KingdomRuler.Tests.EditMode.Systems;

namespace KingdomRuler.Tests.EditMode.Modules.Laws
{
    /// <summary>
    /// Checks the <b>real</b> law cards and Laws text in the project, rather than data a test
    /// builds for itself.
    /// </summary>
    /// <remarks>
    /// A wiring mistake fails; an untranslated entry only warns (<c>ARCHITECTURE.md</c> §8). The
    /// screen's fixed labels (ACCEPT, REJECT, the waiting line) are not checked: they are on
    /// screen the moment the Laws tab opens, so a gap there cannot go unnoticed.
    /// </remarks>
    public sealed class LawsContentTests
    {
        /// <summary>
        /// A card's text keys are derived from its <c>CardId</c>, so an empty id has no text and
        /// two cards sharing an id would silently show the same text.
        /// </summary>
        [Test]
        public void EveryCard_HasAUniqueId()
        {
            var problems = new List<string>();
            var cardWithId = new Dictionary<string, LawCardDefinition>();

            foreach (var config in ProjectAssets.All<LawsConfig>())
            {
                if (config.AllCards == null) continue;

                foreach (var card in config.AllCards)
                {
                    if (card == null)
                        problems.Add($"{config.name}: AllCards has an empty slot.");
                    else if (string.IsNullOrWhiteSpace(card.CardId))
                        problems.Add($"{card.name}: CardId is empty, so its text cannot be keyed.");
                    else if (!cardWithId.TryGetValue(card.CardId, out var first))
                        cardWithId.Add(card.CardId, card);
                    else if (first != card)   // the same asset in two configs is fine
                        problems.Add($"{card.name} and {first.name} share the CardId '{card.CardId}'.");
                }
            }

            CollectionAssert.IsEmpty(problems, string.Join("\n", problems));
        }

        /// <summary>
        /// GDD §6: both decisions of a card are worth the same in total, so neither is simply better and Laws
        /// grows at the pace of Trade and Economy. The exception is a rare strong law, where one decision
        /// helps and the other hurts.
        /// </summary>
        [Test]
        public void EveryDecision_ChangesOneToThreeCharacteristics_ByTheAgreedTotal()
        {
            const int pointsPerDecision = 25;
            var problems = new List<string>();

            foreach (var card in ProjectAssets.All<LawsConfig>().SelectMany(c => c.AllCards).Where(c => c != null).Distinct())
            {
                foreach (var decision in new[] { LawDecision.Accept, LawDecision.Reject })
                {
                    var effects = card.EffectsOf(decision) ?? new LawCardEffect[0];
                    if (effects.Length < 1 || effects.Length > 3)
                        problems.Add($"{card.name}, {decision}: changes {effects.Length} characteristics; 1 to 3 are allowed.");
                    if (effects.Select(e => e.Characteristic).Distinct().Count() != effects.Length)
                        problems.Add($"{card.name}, {decision}: names a characteristic twice.");
                    if (effects.Any(e => e.Points == 0))
                        problems.Add($"{card.name}, {decision}: has an effect of 0 points.");
                }

                int accept = Total(card, LawDecision.Accept);
                int reject = Total(card, LawDecision.Reject);
                bool isRegular = accept == pointsPerDecision && reject == pointsPerDecision;
                bool isStrong  = (accept > pointsPerDecision && reject < 0) || (reject > pointsPerDecision && accept < 0);
                if (!isRegular && !isStrong)
                    problems.Add($"{card.name}: accepting is worth {accept} points and rejecting {reject}. Both must be " +
                                 $"{pointsPerDecision}, or one clearly more and the other a loss (a strong law).");
            }

            CollectionAssert.IsEmpty(problems, string.Join("\n", problems));
        }

        private static int Total(LawCardDefinition card, LawDecision decision) =>
            card.EffectsOf(decision)?.Sum(e => e.Points) ?? 0;

        [Test]
        public void EveryCard_HasItsTextInEveryLocale()
        {
            // card.TitleKey / card.FlavorKey — the same properties the Presenter resolves.
            var text = new LocalizationCheck(LawCardDefinition.StringTable);
            foreach (var config in ProjectAssets.All<LawsConfig>())
            {
                if (config.AllCards == null) continue;

                foreach (var card in config.AllCards)
                {
                    if (card == null || string.IsNullOrWhiteSpace(card.CardId)) continue;   // EveryCard_HasAUniqueId
                    text.Require(card.TitleKey);
                    text.Require(card.FlavorKey);
                }
            }
            text.Report();
        }

        /// <summary>Popup text only appears in particular states — easy never to see.</summary>
        [Test]
        public void EveryCodeResolvedMessage_ExistsInEveryLocale()
        {
            var text = new LocalizationCheck(LawsUIText.StringTable);
            foreach (var key in LawsUIText.AllKeys) text.Require(key);
            text.Report();
        }
    }
}
