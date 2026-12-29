using System.Globalization;

namespace KingdomRuler.Systems.Bonuses
{
    /// <summary>
    /// How a bonus is written: where the name of each kind is, and its size. The first screen to show a name is the
    /// region's plate on the Kingdom screen.
    /// </summary>
    /// <remarks>
    /// Shared, because a bonus is named where it is earned and where it acts. The key is derived from the enum member,
    /// as for characteristics, so it cannot be mistyped.
    /// </remarks>
    public static class BonusText
    {
        public const string StringTable = "SharedTable";

        public static string NameKey(BonusType type) => "bonus." + type.ToString().ToLowerInvariant();

        /// <summary>
        /// "+2.1%" for 216 hundredths: one decimal, dropped when it is zero, and never rounded up, as
        /// <c>NumberFormat</c> does with gold.
        /// </summary>
        public static string Amount(int hundredths, CultureInfo culture) =>
            "+" + (hundredths / 10 / 10m).ToString("0.#", culture) + "%";
    }
}
