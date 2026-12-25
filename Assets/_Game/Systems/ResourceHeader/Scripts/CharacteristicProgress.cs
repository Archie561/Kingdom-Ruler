namespace KingdomRuler.Systems.ResourceHeader
{
    /// <summary>A characteristic as the player sees it now: its level, and the points into it.</summary>
    public readonly struct CharacteristicProgress
    {
        public readonly int Level;
        public readonly int Points;

        public CharacteristicProgress(int level, int points)
        {
            Level  = level;
            Points = points;
        }
    }
}
