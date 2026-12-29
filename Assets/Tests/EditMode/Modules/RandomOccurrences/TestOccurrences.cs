using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using KingdomRuler.Modules.RandomOccurrences;

namespace KingdomRuler.Tests.EditMode.Modules.RandomOccurrences
{
    /// <summary>Builds occurrences and a config for a test, and destroys them afterwards.</summary>
    public sealed class TestOccurrences : IDisposable
    {
        private readonly List<UnityEngine.Object> _created = new();

        public void Dispose()
        {
            foreach (var asset in _created) UnityEngine.Object.DestroyImmediate(asset);
            _created.Clear();
        }

        public NewsDefinition News(string id, CityTie tie = CityTie.None, string city = null) => Create<NewsDefinition>(id, tie, city);

        public IncidentDefinition Incident(string id, bool isGood, CityTie tie = CityTie.None, string city = null)
        {
            var incident = Create<IncidentDefinition>(id, tie, city);
            incident.IsGood = isGood;
            return incident;
        }

        /// <summary>With two free options that do nothing.</summary>
        public DecisionDefinition Decision(string id, CityTie tie = CityTie.None, string city = null)
        {
            var decision = Create<DecisionDefinition>(id, tie, city);
            decision.Options = new[] { new DecisionOption(), new DecisionOption() };
            return decision;
        }

        /// <summary>A character whose id is <paramref name="id"/>, with a portrait.</summary>
        public CharacterDefinition Character(string id)
        {
            var character = ScriptableObject.CreateInstance<CharacterDefinition>();
            character.CharacterId = id;
            character.Portrait    = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero);
            _created.Add(character);
            _created.Add(character.Portrait);
            return character;
        }

        /// <summary>The mix of the game, 4 good, 3 decisions, 2 news and 1 bad, and 5 to 10 minutes.</summary>
        public OccurrencesConfig Config(params OccurrenceDefinition[] occurrences)
        {
            var config = ScriptableObject.CreateInstance<OccurrencesConfig>();
            config.Occurrences = occurrences;
            _created.Add(config);
            return config;
        }

        /// <summary>Only one kind in the bag, for tests of what comes within it.</summary>
        public OccurrencesConfig ConfigOf(OccurrenceKind only, params OccurrenceDefinition[] occurrences)
        {
            var config = Config(occurrences);
            config.GoodIncidents = only == OccurrenceKind.GoodIncident ? 1 : 0;
            config.BadIncidents  = only == OccurrenceKind.BadIncident  ? 1 : 0;
            config.News          = only == OccurrenceKind.News         ? 1 : 0;
            config.Decisions     = only == OccurrenceKind.Decision     ? 1 : 0;
            return config;
        }

        /// <summary>Two of every kind, none tied to a city: enough for any player.</summary>
        public OccurrenceDefinition[] TwoOfEach() => new OccurrenceDefinition[]
        {
            Incident("good1", true), Incident("good2", true), Incident("bad1", false), Incident("bad2", false),
            News("news1"), News("news2"), Decision("decision1"), Decision("decision2")
        };

        private T Create<T>(string id, CityTie tie, string city) where T : OccurrenceDefinition
        {
            var occurrence = ScriptableObject.CreateInstance<T>();
            occurrence.name         = id;
            occurrence.OccurrenceId = id;
            occurrence.CityTie      = tie;
            occurrence.CityId       = city;
            _created.Add(occurrence);
            return occurrence;
        }
    }
}
