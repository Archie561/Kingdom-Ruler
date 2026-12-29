using UnityEngine;

namespace KingdomRuler.Modules.RandomOccurrences
{
    /// <summary>Something that has already happened: its effects count the moment the letter is opened (GDD §10).</summary>
    [CreateAssetMenu(fileName = "Incident_New", menuName = "Kingdom Ruler/Random Occurrences/Incident")]
    public sealed class IncidentDefinition : OccurrenceDefinition
    {
        [Header("What happened")]
        [Tooltip("Good incidents come more often than bad ones. A good one only gives, a bad one only takes.")]
        public bool IsGood = true;

        public OccurrenceEffects Effects = new();

        public override OccurrenceKind Kind => IsGood ? OccurrenceKind.GoodIncident : OccurrenceKind.BadIncident;

        public override bool TakesGold => Effects.GoldPercent < 0;
    }
}
