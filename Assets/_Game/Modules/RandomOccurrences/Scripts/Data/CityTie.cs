namespace KingdomRuler.Modules.RandomOccurrences
{
    /// <summary>Which of the player's cities an occurrence needs before it can come (GDD §10).</summary>
    /// <remarks>Stored as a number on the occurrence assets, so a value must never change its meaning.</remarks>
    public enum CityTie
    {
        /// <summary>None: it can always come.</summary>
        None = 0,

        /// <summary>One certain city, while it stands.</summary>
        OneCity = 1,

        /// <summary>A template: any standing city, drawn at random, whose name fills the gap in the text.</summary>
        AnyCity = 2
    }
}
