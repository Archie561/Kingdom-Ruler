using UnityEngine;

namespace KingdomRuler.Modules.RandomOccurrences
{
    /// <summary>A joke or a rumor, with no effect on anything (GDD §10).</summary>
    [CreateAssetMenu(fileName = "News_New", menuName = "Kingdom Ruler/Random Occurrences/News")]
    public sealed class NewsDefinition : OccurrenceDefinition
    {
        public override OccurrenceKind Kind => OccurrenceKind.News;

        public override bool TakesGold => false;
    }
}
