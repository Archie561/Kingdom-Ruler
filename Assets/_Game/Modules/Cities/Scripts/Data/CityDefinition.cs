using UnityEngine;
using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Modules.Cities
{
    /// <summary>
    /// One city the player can build (GDD §9). One asset per city in <c>ScriptableObjects/Cities/&lt;Region&gt;/</c>,
    /// listed on its <see cref="RegionDefinition"/>.
    /// </summary>
    /// <remarks>
    /// <para>Holds no text: <see cref="CityId"/> is its localization key. The key derivation lives only here, so the
    /// Presenter and the content tests cannot disagree about it.</para>
    ///
    /// <para>It does not name its region. The region lists its cities, and a second fact on the city could only
    /// disagree with that list.</para>
    /// </remarks>
    [CreateAssetMenu(fileName = "City_New", menuName = "Kingdom Ruler/Cities/City Definition")]
    public sealed class CityDefinition : ScriptableObject
    {
        /// <summary>String Table holding every city's name and description, and every region's name.</summary>
        public const string StringTable = "CitiesTable";

        [Tooltip("Unique id, used in save data and as the localization key: the text lives at \"<CityId>.name\" and " +
                 "\"<CityId>.description\" in CitiesTable. Renaming it removes the city from every player's kingdom.")]
        public string CityId;

        [Tooltip("A region has as many cities of each tier as it has building spots.")]
        public CityTier Tier = CityTier.Cheap;

        [Header("Pictures")]
        [Tooltip("Shown in the city's window and in the list. Empty while art is outstanding.")]
        public Sprite Illustration;

        [Tooltip("Shown on the map, on the spot the city stands on. Empty while art is outstanding.")]
        public Sprite MapIcon;

        [Header("What it gives")]
        [Tooltip("Added to its region while the city stands. Gone after a demolish.")]
        [Min(1)]
        public int Population = 1;

        [Tooltip("Granted to the kingdom each time the city is built. Never lost.")]
        [Min(1)]
        public int Xp = 1;

        [Header("What it asks for")]
        [Tooltip("Gold, at least one trade resource and at least one characteristic level. No trade resource may ask " +
                 "for more than the largest warehouse holds.")]
        public ResourceCost Cost = new ResourceCost(1);

        public string NameKey        => BuildNameKey(CityId);
        public string DescriptionKey => BuildDescriptionKey(CityId);

        public static string BuildNameKey(string cityId)        => cityId + ".name";
        public static string BuildDescriptionKey(string cityId) => cityId + ".description";
    }
}
