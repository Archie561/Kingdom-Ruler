using System.Collections.Generic;

namespace KingdomRuler.Modules.RandomOccurrences.UI
{
    /// <summary>What <see cref="OccurrencePopup"/> draws: an opened letter, already localized.</summary>
    /// <remarks>Drawn once and never read again: what an incident did is over when its letter is open.</remarks>
    public readonly struct OccurrencePopupData
    {
        public readonly string Title;
        public readonly string Text;

        /// <summary>What was gained, lost, or did not fit. Empty for news.</summary>
        public readonly IReadOnlyList<ChangeLineViewData> Changes;

        /// <summary>Instead of the changes, when there was nothing to take. Null otherwise.</summary>
        public readonly string Note;

        public OccurrencePopupData(string title, string text, IReadOnlyList<ChangeLineViewData> changes, string note)
        {
            Title   = title;
            Text    = text;
            Changes = changes;
            Note    = note;
        }
    }
}
