namespace KingdomRuler.Modules.Cities
{
    /// <summary>How grand a city is (GDD §9): what it costs, what it gives, and how it is presented.</summary>
    /// <remarks>Stored as a number on the city assets, so a value must never change its meaning.</remarks>
    public enum CityTier
    {
        Cheap     = 1,
        Medium    = 2,
        Expensive = 3
    }
}
