using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KingdomRuler.Modules.RandomOccurrences.UI
{
    /// <summary>
    /// What <see cref="OccurrencePopup"/> draws, already localized: an opened letter, or what came of a decision.
    /// </summary>
    /// <remarks>
    /// Compared line by line: a decision is read again while it is open, because its costs and what the player can pay
    /// change. The default comparison (lists by reference) would redraw the window several times a second.
    /// </remarks>
    public readonly struct OccurrencePopupData : IEquatable<OccurrencePopupData>
    {
        /// <summary>"The Old Advisor writes:". Null when nobody in particular does.</summary>
        public readonly string Sender;

        /// <summary>Null without a sender, and while art is outstanding.</summary>
        public readonly Sprite Portrait;

        public readonly string Title;

        /// <summary>The story, or what the character says after the choice.</summary>
        public readonly string Text;

        /// <summary>What the player chooses from. Empty unless this is a decision that waits for an answer.</summary>
        public readonly IReadOnlyList<DecisionOptionViewData> Options;

        /// <summary>What was gained, lost, or did not fit. Empty when nothing changed.</summary>
        public readonly IReadOnlyList<ChangeLineViewData> Changes;

        /// <summary>Instead of the changes, when there was nothing to take. Null otherwise.</summary>
        public readonly string Note;

        public OccurrencePopupData(string sender, Sprite portrait, string title, string text,
                                   IReadOnlyList<DecisionOptionViewData> options, IReadOnlyList<ChangeLineViewData> changes,
                                   string note)
        {
            Sender   = sender;
            Portrait = portrait;
            Title    = title;
            Text     = text;
            Options  = options;
            Changes  = changes;
            Note     = note;
        }

        public bool Equals(OccurrencePopupData other) =>
            Sender == other.Sender && Portrait == other.Portrait && Title == other.Title && Text == other.Text
            && Note == other.Note && Options.SequenceEqual(other.Options) && Changes.SequenceEqual(other.Changes);

        public override bool Equals(object obj) => obj is OccurrencePopupData other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Title, Text, Options.Count, Changes.Count);
    }
}
