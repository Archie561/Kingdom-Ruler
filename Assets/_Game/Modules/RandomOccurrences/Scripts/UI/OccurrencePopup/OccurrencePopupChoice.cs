namespace KingdomRuler.Modules.RandomOccurrences.UI
{
    /// <summary>What was pressed in <see cref="OccurrencePopup"/>: an option of a decision, or Close.</summary>
    public readonly struct OccurrencePopupChoice
    {
        public static OccurrencePopupChoice Close => default;

        /// <summary>The option's place in the list, from 0. Null for <see cref="Close"/>.</summary>
        public readonly int? Option;

        public OccurrencePopupChoice(int option) => Option = option;
    }
}
