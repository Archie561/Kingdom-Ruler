using System;

namespace KingdomRuler.Systems.Ledger
{
    /// <summary>
    /// How much XP each kingdom level takes (<c>GDD.md</c> §9):
    /// <c>required(N) = round(base × growth^(N-1) / roundTo) × roundTo</c>.
    /// </summary>
    /// <remarks>
    /// Constants rather than an asset, like <see cref="CharacteristicLevelingCurve"/>: they are rules of the
    /// Ledger. A formula rather than a table, because the level has no cap.
    /// </remarks>
    public static class KingdomLevelCurve
    {
        /// <summary>XP to clear level 1.</summary>
        public const int BaseXp = 100;

        /// <summary>
        /// Multiplier per level. Above 1, so the XP of a cheap city, which can be rebuilt any number of times
        /// (GDD §9), matters less and less.
        /// </summary>
        public const double GrowthFactor = 1.2;

        /// <summary>The result is rounded to the nearest multiple of this, for legible numbers.</summary>
        public const int RoundToNearest = 10;

        /// <summary>XP needed to advance from <paramref name="level"/> to the next one. Always positive.</summary>
        public static long XpRequired(int level)
        {
            if (level < 1) throw new ArgumentException("Level must be >= 1.", nameof(level));

            double raw     = BaseXp * Math.Pow(GrowthFactor, level - 1);
            double rounded = Math.Round(raw / RoundToNearest) * RoundToNearest;

            // No total ever reaches a level that takes this much, so the ceiling only guards the cast.
            return rounded >= KingdomState.MaxXp ? KingdomState.MaxXp : (long)rounded;
        }

        /// <summary>The level that <paramref name="xp"/> in total reaches.</summary>
        public static KingdomLevel LevelAt(long xp)
        {
            long remaining = Math.Clamp(xp, 0L, KingdomState.MaxXp);

            // Each level takes more than the last, so this ends after about 150 steps at the very most.
            int  level    = 1;
            long required = XpRequired(level);
            while (remaining >= required)
            {
                remaining -= required;
                required   = XpRequired(++level);
            }

            return new KingdomLevel(level, remaining, required);
        }
    }
}
