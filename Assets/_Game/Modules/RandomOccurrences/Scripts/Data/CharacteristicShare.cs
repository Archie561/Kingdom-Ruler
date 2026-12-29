using System;
using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Modules.RandomOccurrences
{
    /// <summary>A share of the points one characteristic needs for its current level.</summary>
    [Serializable]
    public struct CharacteristicShare
    {
        public CharacteristicType Type;
        public int Percent;

        public CharacteristicShare(CharacteristicType type, int percent)
        {
            Type    = type;
            Percent = percent;
        }
    }
}
