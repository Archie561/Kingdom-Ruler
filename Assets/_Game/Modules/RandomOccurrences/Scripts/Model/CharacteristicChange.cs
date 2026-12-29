using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Modules.RandomOccurrences
{
    /// <summary>What an occurrence did to one characteristic: points gained, or with a minus lost.</summary>
    public readonly struct CharacteristicChange
    {
        public readonly CharacteristicType Type;
        public readonly int Points;

        public CharacteristicChange(CharacteristicType type, int points)
        {
            Type   = type;
            Points = points;
        }
    }
}
