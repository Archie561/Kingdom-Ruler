using UnityEngine;

namespace KingdomRuler.Modules.Cities
{
    /// <summary>
    /// Tunable parameters for Cities (<c>GDD.md</c> §9), and the list of regions. One asset in
    /// <c>ScriptableObjects/Config/</c>.
    /// </summary>
    [CreateAssetMenu(fileName = "CitiesConfig", menuName = "Kingdom Ruler/Cities/Cities Config")]
    public sealed class CitiesConfig : ScriptableObject
    {
        [Tooltip("The population, in percent, at which a region unlocks the next one. Filling a region with its cheapest " +
                 "cities must always reach it, which CitiesContentTests checks for every region.")]
        [Range(1, 100)]
        public int UnlockPercent = 50;

        [Tooltip("Every region, in map order. The first is open from the start, and each one unlocks the next.")]
        public RegionDefinition[] Regions = new RegionDefinition[0];
    }
}
