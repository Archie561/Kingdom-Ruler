using UnityEngine;

namespace KingdomRuler.Modules.RandomOccurrences
{
    /// <summary>
    /// What every random occurrence has (GDD §10). One asset per occurrence in <c>ScriptableObjects/Occurrences/</c>, listed on
    /// <see cref="OccurrencesConfig"/>.
    /// </summary>
    /// <remarks>
    /// <para>A type for each of news, incidents and decisions, rather than one with a switch: the Inspector shows only the
    /// fields that count, and news with a price cannot be authored.</para>
    ///
    /// <para>Holds no text: <see cref="OccurrenceId"/> is its localization key. The key derivation lives only here, so the
    /// Presenter and the content tests cannot disagree about it.</para>
    /// </remarks>
    public abstract class OccurrenceDefinition : ScriptableObject
    {
        /// <summary>String Table holding every occurrence's texts and every character's name.</summary>
        public const string StringTable = "OccurrencesTable";

        [Tooltip("Unique id, used in save data and as the localization key: the texts live at \"<OccurrenceId>.title\" and " +
                 "\"<OccurrenceId>.text\" in OccurrencesTable. Renaming it orphans them.")]
        public string OccurrenceId;

        [Tooltip("Which city it needs. Any City makes it a template: write the city's name as {0} in its texts. In " +
                 "Ukrainian always in quotes after the word for city, «{0}», so that the name needs no other case.")]
        public CityTie CityTie = CityTie.None;

        [Tooltip("Only for One City: that city's CityId. An id and not a reference, because modules do not know each other's " +
                 "types. OccurrencesContentTests checks that it exists.")]
        public string CityId;

        [Tooltip("Who brings the letter. A decision needs one, news and incidents may do without.")]
        public CharacterDefinition Character;

        public abstract OccurrenceKind Kind { get; }

        /// <summary>
        /// Whether the player can lose or spend gold on it. Such a one comes only to a player with an income: a new game starts
        /// with exactly the price of the first business, and without that gold there is no way to earn any.
        /// </summary>
        public abstract bool TakesGold { get; }

        public string TitleKey => BuildTitleKey(OccurrenceId);
        public string TextKey  => BuildTextKey(OccurrenceId);

        public static string BuildTitleKey(string occurrenceId) => occurrenceId + ".title";
        public static string BuildTextKey(string occurrenceId)  => occurrenceId + ".text";
    }
}
