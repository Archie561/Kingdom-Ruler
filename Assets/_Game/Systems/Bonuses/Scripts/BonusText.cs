namespace KingdomRuler.Systems.Bonuses
{
    /// <summary>
    /// Where the name of each kind of bonus is. The first screen to show one is the region's plate on the Kingdom screen.
    /// </summary>
    /// <remarks>
    /// Shared, because a bonus is named where it is earned and where it acts. The key is derived from the enum member,
    /// as for characteristics, so it cannot be mistyped.
    /// </remarks>
    public static class BonusText
    {
        public const string StringTable = "SharedTable";

        public static string NameKey(BonusType type) => "bonus." + type.ToString().ToLowerInvariant();
    }
}
