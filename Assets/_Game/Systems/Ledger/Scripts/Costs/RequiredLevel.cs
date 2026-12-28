using System;

namespace KingdomRuler.Systems.Ledger
{
    /// <summary>
    /// The level one characteristic must have reached: one line of a <see cref="ResourceCost"/>. A gate check, never
    /// spent (GDD §9).
    /// </summary>
    [Serializable]
    public struct RequiredLevel
    {
        public CharacteristicType Type;
        public int Level;

        public RequiredLevel(CharacteristicType type, int level)
        {
            Type  = type;
            Level = level;
        }
    }
}
