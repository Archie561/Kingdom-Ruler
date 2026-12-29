using System.Linq;
using UnityEngine;

namespace KingdomRuler.Modules.RandomOccurrences
{
    /// <summary>A character asks the player to choose one of 2–3 options (GDD §10).</summary>
    [CreateAssetMenu(fileName = "Decision_New", menuName = "Kingdom Ruler/Random Occurrences/Decision")]
    public sealed class DecisionDefinition : OccurrenceDefinition
    {
        [Tooltip("Two or three, in the order the player sees them. At least one must be free, so that the player can always " +
                 "answer. The texts are found by the place in this list, so reordering means moving the texts too.")]
        public DecisionOption[] Options = new DecisionOption[0];

        public override OccurrenceKind Kind => OccurrenceKind.Decision;

        public override bool TakesGold => Options.Any(option => option.Cost.GoldPercent > 0 || option.Effects.GoldPercent < 0);

        /// <summary>What the button of an option says.</summary>
        /// <param name="option">Its place in <see cref="Options"/>, from 0. The keys count from 1.</param>
        public string OptionKey(int option) => OccurrenceId + ".option" + (option + 1);

        /// <summary>What the character says after that option was chosen.</summary>
        /// <param name="option">As for <see cref="OptionKey"/>.</param>
        public string OutcomeKey(int option) => OccurrenceId + ".outcome" + (option + 1);
    }
}
