using UnityEngine;

namespace KingdomRuler.Modules.RandomOccurrences
{
    /// <summary>Someone who brings letters to the player. One asset per character in <c>ScriptableObjects/Characters/</c>.</summary>
    [CreateAssetMenu(fileName = "Character_New", menuName = "Kingdom Ruler/Random Occurrences/Character")]
    public sealed class CharacterDefinition : ScriptableObject
    {
        [Tooltip("Unique id and localization key: the name lives at \"<CharacterId>.name\" in OccurrencesTable.")]
        public string CharacterId;

        [Tooltip("Empty while art is outstanding.")]
        public Sprite Portrait;

        /// <summary>In <see cref="OccurrenceDefinition.StringTable"/>, beside the occurrences.</summary>
        public string NameKey => CharacterId + ".name";
    }
}
