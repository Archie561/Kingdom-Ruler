using System.Collections.Generic;
using Newtonsoft.Json;

namespace KingdomRuler.Systems.Save
{
    /// <summary>Save data for the Random Occurrences module.</summary>
    /// <remarks>
    /// Kinds and occurrences are saved by name and id, so neither a reordered enum nor a reordered list can change what a
    /// save means.
    /// </remarks>
    public sealed class OccurrencesStateDto
    {
        /// <summary>
        /// ISO-8601 UTC time at which the next letter comes; null while one waits. A deadline rather than a remaining
        /// duration, so it stays correct across any absence.
        /// </summary>
        [JsonProperty("nextDueUtc")]
        public string NextDueUtc { get; set; }

        /// <summary>The kinds left in the bag, the next one first.</summary>
        [JsonProperty("bag")]
        public List<string> Bag { get; set; } = new();

        /// <summary>Ids of the occurrences that must not repeat yet, the most recent one last.</summary>
        [JsonProperty("seenIds")]
        public List<string> SeenIds { get; set; } = new();

        /// <summary>Id of the decision that was opened and not answered. Null if none.</summary>
        [JsonProperty("openDecisionId")]
        public string OpenDecisionId { get; set; }

        /// <summary>The city that decision is about. Null if none.</summary>
        [JsonProperty("openDecisionCityId")]
        public string OpenDecisionCityId { get; set; }
    }
}
