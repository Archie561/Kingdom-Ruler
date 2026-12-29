using System;

namespace KingdomRuler.Modules.RandomOccurrences
{
    /// <summary>One letter the player has opened: which occurrence it is, the city it is about, and what it did.</summary>
    public sealed class Occurrence
    {
        public OccurrenceDefinition Definition { get; }

        /// <summary>The city it is tied to, or the one drawn for a template. Null when it is about no city.</summary>
        public string CityId { get; }

        /// <summary>
        /// What an incident gave or took when it was opened. None for news, and for a decision, whose option brings its own.
        /// </summary>
        public OccurrenceChanges Changes { get; }

        public Occurrence(OccurrenceDefinition definition, string cityId, OccurrenceChanges changes = null)
        {
            Definition = definition != null ? definition : throw new ArgumentNullException(nameof(definition));
            CityId     = cityId;
            Changes    = changes ?? OccurrenceChanges.None;
        }
    }
}
