using System;
using UnityEngine;

namespace KingdomRuler.Modules.RandomOccurrences
{
    /// <summary>
    /// Tunable parameters for Random Occurrences (<c>GDD.md</c> §10), and the list of them. One asset in
    /// <c>ScriptableObjects/Config/</c>.
    /// </summary>
    [CreateAssetMenu(fileName = "OccurrencesConfig", menuName = "Kingdom Ruler/Random Occurrences/Occurrences Config")]
    public sealed class OccurrencesConfig : ScriptableObject
    {
        [Header("When the next one comes")]
        [Tooltip("The shortest and the longest time, in minutes, from dealing with one occurrence to the next. Each time is " +
                 "drawn at random in between.")]
        [Min(0.1f)]
        public float MinMinutesBetween = 5f;
        [Min(0.1f)]
        public float MaxMinutesBetween = 10f;

        [Header("The mix")]
        [Tooltip("How many of each kind are in one bag. The bag is shuffled and emptied before it is filled again, so the " +
                 "mix is exact and bad ones never pile up. Good ones have to outnumber bad ones, or players stop opening letters.")]
        [Min(0)] public int GoodIncidents = 4;
        [Min(0)] public int Decisions     = 3;
        [Min(0)] public int News          = 2;
        [Min(0)] public int BadIncidents  = 1;

        [Header("Content")]
        [Tooltip("Every occurrence in the game, in any order.")]
        public OccurrenceDefinition[] Occurrences = new OccurrenceDefinition[0];

        /// <summary>How many of a kind are in one bag.</summary>
        public int CountInBag(OccurrenceKind kind) => kind switch
        {
            OccurrenceKind.GoodIncident => GoodIncidents,
            OccurrenceKind.BadIncident  => BadIncidents,
            OccurrenceKind.News         => News,
            OccurrenceKind.Decision     => Decisions,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };
    }
}
