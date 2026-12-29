namespace KingdomRuler.Systems.Ledger
{
    /// <summary>Where the name of a city is, for whoever knows it only by its id.</summary>
    /// <remarks>
    /// The names are content of Cities, written in its table together with the descriptions. Occurrences name the player's
    /// cities too and cannot ask Cities, so the table and the key are here, beside <see cref="StandingCity"/>.
    /// </remarks>
    public static class CityText
    {
        public const string StringTable = "CitiesTable";

        public static string NameKey(string cityId) => cityId + ".name";
    }
}
