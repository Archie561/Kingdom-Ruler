using Newtonsoft.Json;

namespace KingdomRuler.Systems.Save
{
    /// <summary>One city standing in the kingdom. Nested under <see cref="KingdomStateDto"/>.</summary>
    public sealed class StandingCityDto
    {
        [JsonProperty("cityId")]
        public string CityId { get; set; }

        [JsonProperty("regionId")]
        public string RegionId { get; set; }

        /// <summary>The spot's place in its region's list, from 0. −1, never a real spot, when the file does not say.</summary>
        [JsonProperty("spot")]
        [JsonConverter(typeof(WholeNumberJsonConverter))]
        public int Spot { get; set; } = -1;
    }
}
