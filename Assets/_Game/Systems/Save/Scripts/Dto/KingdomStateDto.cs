using System.Collections.Generic;
using Newtonsoft.Json;

namespace KingdomRuler.Systems.Save
{
    /// <summary>The kingdom's cities, unlocked regions and XP. Nested under <see cref="LedgerStateDto"/>.</summary>
    /// <remarks>
    /// The level and every region's population are <b>not</b> saved: they follow from the XP and from the cities
    /// through the current content, so retuned numbers reach existing saves.
    /// </remarks>
    public sealed class KingdomStateDto
    {
        [JsonProperty("cities")]
        public List<StandingCityDto> Cities { get; set; } = new();

        /// <summary>Null while only the first region is unlocked.</summary>
        [JsonProperty("furthestRegionId")]
        public string FurthestRegionId { get; set; }

        [JsonProperty("xp")]
        [JsonConverter(typeof(WholeNumberLongJsonConverter))]
        public long Xp { get; set; }
    }
}
