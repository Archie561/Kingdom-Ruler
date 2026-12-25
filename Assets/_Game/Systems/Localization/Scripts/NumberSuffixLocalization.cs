using KingdomRuler.Shared.Text;

namespace KingdomRuler.Systems.Localization
{
    /// <summary>
    /// Reads the big-number suffixes in the player's language. <see cref="NumberSuffixes"/> owns the
    /// keys but sits in <c>Shared</c>, which cannot reach the localization service.
    /// </summary>
    public static class NumberSuffixLocalization
    {
        /// <summary>
        /// The four suffix formats in the active locale. Resolves four entries, so a caller that formats
        /// often keeps the result and drops it on <see cref="ILocalizationService.LocaleChanged"/>.
        /// </summary>
        public static NumberSuffixes ResolveNumberSuffixes(this ILocalizationService localization) =>
            new NumberSuffixes(
                localization.Resolve(NumberSuffixes.StringTable, NumberSuffixes.ThousandKey),
                localization.Resolve(NumberSuffixes.StringTable, NumberSuffixes.MillionKey),
                localization.Resolve(NumberSuffixes.StringTable, NumberSuffixes.BillionKey),
                localization.Resolve(NumberSuffixes.StringTable, NumberSuffixes.TrillionKey));
    }
}
