using System.Collections.Generic;

namespace KingdomRuler.Modules.RandomOccurrences
{
    /// <summary>
    /// What an occurrence really gave and took, for the player to see. Less than its effects say when a warehouse was full or
    /// there was not enough to take. The cost of an option is not in it.
    /// </summary>
    public sealed class OccurrenceChanges
    {
        public static readonly OccurrenceChanges None =
            new(0, new List<TradeResourceChange>(), new List<CharacteristicChange>());

        /// <summary>Plus for a gain, minus for a loss, 0 for no change.</summary>
        public long Gold { get; }

        /// <summary>Only resources that changed, or of which something did not fit.</summary>
        public IReadOnlyList<TradeResourceChange> TradeResources { get; }

        /// <summary>Only characteristics that changed.</summary>
        public IReadOnlyList<CharacteristicChange> Characteristics { get; }

        public OccurrenceChanges(long gold, IReadOnlyList<TradeResourceChange> tradeResources,
                                 IReadOnlyList<CharacteristicChange> characteristics)
        {
            Gold            = gold;
            TradeResources  = tradeResources;
            Characteristics = characteristics;
        }

        /// <summary>Nothing happened at all: news, an option without effects, or a loss with nothing to lose.</summary>
        public bool IsEmpty => Gold == 0 && TradeResources.Count == 0 && Characteristics.Count == 0;
    }
}
