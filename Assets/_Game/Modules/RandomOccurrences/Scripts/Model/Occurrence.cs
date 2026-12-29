using System;

namespace KingdomRuler.Modules.RandomOccurrences
{
    /// <summary>One letter the player has opened: which occurrence it is, and the city it is about.</summary>
    public sealed class Occurrence
    {
        public OccurrenceDefinition Definition { get; }

        /// <summary>The city it is tied to, or the one drawn for a template. Null when it is about no city.</summary>
        public string CityId { get; }

        public Occurrence(OccurrenceDefinition definition, string cityId)
        {
            Definition = definition != null ? definition : throw new ArgumentNullException(nameof(definition));
            CityId     = cityId;
        }
    }
}
