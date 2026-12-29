namespace KingdomRuler.Modules.RandomOccurrences
{
    /// <summary>What a waiting letter turns out to be. How often each comes is on <see cref="OccurrencesConfig"/> (GDD §10).</summary>
    /// <remarks>Good and bad incidents are kinds of their own, because good ones have to come more often.</remarks>
    public enum OccurrenceKind
    {
        GoodIncident,
        BadIncident,
        News,
        Decision
    }
}
