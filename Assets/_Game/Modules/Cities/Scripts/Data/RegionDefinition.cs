using UnityEngine;

namespace KingdomRuler.Modules.Cities
{
    /// <summary>
    /// One region of the map (GDD §9): its background, its building spots and the cities that can stand on them. One
    /// asset per region in <c>ScriptableObjects/Regions/</c>, listed on <see cref="CitiesConfig.Regions"/>.
    /// </summary>
    /// <remarks>
    /// Everything a region is lives here, so one prefab can draw any of them and a new region needs no code. What
    /// follows from it is worked out, never typed in: how many spots it has, and its highest population
    /// (<see cref="RegionPopulation"/>).
    /// </remarks>
    [CreateAssetMenu(fileName = "Region_New", menuName = "Kingdom Ruler/Cities/Region Definition")]
    public sealed class RegionDefinition : ScriptableObject
    {
        [Tooltip("Unique id, used in save data and as the localization key: the name lives at \"<RegionId>.name\" in " +
                 "CitiesTable. Renaming it loses every city the player has built in this region.")]
        public string RegionId;

        [Tooltip("Fills the whole screen. A phone shows its full width; the top and bottom are cropped on shorter ones.")]
        public Sprite Background;

        [Tooltip("Where each building spot is, from the middle of the background, in canvas units: the screen is 1080 " +
                 "wide. A city is saved with its spot's place in this list, so add new spots at the end.")]
        public Vector2[] SpotPositions = new Vector2[0];

        [Tooltip("Every city that can be built here, in the order the player sees them: cheapest first.")]
        public CityDefinition[] Cities = new CityDefinition[0];

        public int SpotCount => SpotPositions.Length;

        public string NameKey => BuildNameKey(RegionId);

        /// <summary>In <see cref="CityDefinition.StringTable"/>, beside the names of its cities.</summary>
        public static string BuildNameKey(string regionId) => regionId + ".name";
    }
}
