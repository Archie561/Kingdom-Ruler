using System;
using System.Collections.Generic;

namespace KingdomRuler.Systems.Bonuses
{
    /// <summary>
    /// Every passive bonus the player has right now. Whoever grants a bonus reports it here, and whoever it helps reads
    /// the total of its kind, so neither has to know the other.
    /// </summary>
    /// <remarks>
    /// <para>Sizes are whole <b>hundredths of a percent</b> (250 is 2.5%), so adding them up never rounds.</para>
    ///
    /// <para>A source is only an id: a region today. Nothing here is saved. Each source reports its bonuses again when a
    /// save is loaded, and until then every total is 0.</para>
    /// </remarks>
    public sealed class ActiveBonuses
    {
        private readonly Dictionary<(string SourceId, BonusType Type), int> _bonuses = new();

        /// <summary>
        /// The total of this kind has just changed, and <see cref="TotalOf"/> gives the new one already. Its first
        /// subscriber is Economy, which must settle its storages at the total it has used so far, so it keeps that
        /// number itself.
        /// </summary>
        public event Action<BonusType> Changed;

        /// <summary>All bonuses of a kind added up, in hundredths of a percent. Economy income is the first to be read.</summary>
        public int TotalOf(BonusType type)
        {
            int total = 0;
            foreach (var bonus in _bonuses)
                if (bonus.Key.Type == type) total += bonus.Value;
            return total;
        }

        /// <summary>
        /// Report what a source grants of a kind now, in hundredths of a percent. It replaces what the same source
        /// granted before, and 0 ends it. Subscribers run inside this call, so finish your own change first.
        /// </summary>
        public void Set(string sourceId, BonusType type, int hundredths)
        {
            var key = (sourceId, type);
            _bonuses.TryGetValue(key, out int before);
            if (hundredths == before) return;

            _bonuses[key] = hundredths;
            Changed?.Invoke(type);
        }
    }
}
