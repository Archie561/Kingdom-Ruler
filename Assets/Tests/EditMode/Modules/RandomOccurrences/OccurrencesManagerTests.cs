using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using KingdomRuler.Modules.RandomOccurrences;
using KingdomRuler.Systems.Events;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Systems.Save;
using KingdomRuler.Tests.EditMode.Systems;

namespace KingdomRuler.Tests.EditMode.Modules.RandomOccurrences
{
    /// <summary>When a letter waits, what opening and answering do, and a defensive save.</summary>
    /// <remarks>The next letter comes after 5 to 10 minutes, as in the game.</remarks>
    [TestFixture]
    public sealed class OccurrencesManagerTests
    {
        private TestOccurrences    _content;
        private FakeClock          _clock;
        private KingdomLedger      _ledger;
        private OccurrencesConfig  _config;
        private OccurrencesManager _manager;

        [SetUp]
        public void SetUp()
        {
            _content = new TestOccurrences();
            _clock   = new FakeClock();
            _ledger  = new KingdomLedger(new EventBus());
            Start(_content.ConfigOf(OccurrenceKind.News, _content.News("a"), _content.News("b"), _content.News("c")));
        }

        [TearDown]
        public void TearDown() => _content.Dispose();

        // ── Waiting and the countdown ─────────────────────────────────────────────

        [Test]
        public void ANewGame_StartsWithAWaitingLetter()
        {
            Assert.IsTrue(_manager.IsWaiting);
        }

        [Test]
        public void AWaitingLetter_WaitsAsLongAsItTakes_WithoutCollectingMore()
        {
            Elapse(TimeSpan.FromDays(3));

            Assert.IsTrue(_manager.IsWaiting);
            Assert.IsNotNull(_manager.Open());
            Assert.IsFalse(_manager.IsWaiting, "One at a time: nothing piled up.");
            Assert.IsNull(_manager.Open());
        }

        [Test]
        public void OpeningNews_StartsTheCountdown_AndTheNextComesInTime()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                Start(_config, seed);
                _manager.Open();

                Elapse(TimeSpan.FromMinutes(4.99));
                Assert.IsFalse(_manager.IsWaiting, "Never before five minutes.");
                Elapse(TimeSpan.FromMinutes(5.01));
                Assert.IsTrue(_manager.IsWaiting, "Never later than ten.");
            }
        }

        [Test]
        public void TheTimeBetweenLetters_IsDifferentEachTime()
        {
            var waits = new List<double>();
            for (int i = 0; i < 20; i++)
            {
                _manager.Open();
                var from = _clock.UtcNow;
                while (!_manager.IsWaiting) Elapse(TimeSpan.FromSeconds(5));
                waits.Add((_clock.UtcNow - from).TotalMinutes);
            }

            Assert.Less(waits.Min(), 6.5);
            Assert.Greater(waits.Max(), 8.5);
        }

        [Test]
        public void WaitingChanged_IsRaisedOnce_WhenALetterArrivesAndWhenItIsDealtWith()
        {
            var seen = new List<bool>();
            _manager.WaitingChanged += () => seen.Add(_manager.IsWaiting);

            _manager.Open();
            Elapse(TimeSpan.FromMinutes(10));
            Elapse(TimeSpan.FromMinutes(10));

            CollectionAssert.AreEqual(new[] { false, true }, seen);
        }

        /// <summary>ARCHITECTURE.md §4.5: a clock moved back must not hold the next letter up for that long.</summary>
        [Test]
        public void AClockMovedBack_DelaysTheNextLetterByOneWaitAtMost()
        {
            _manager.Open();
            _clock.UtcNow -= TimeSpan.FromDays(30);
            _clock.Tick();

            Elapse(TimeSpan.FromMinutes(10));

            Assert.IsTrue(_manager.IsWaiting);
        }

        // ── Decisions ─────────────────────────────────────────────────────────────

        [Test]
        public void ADecisionPutAside_StaysTheSame_AndHoldsBackTheNextLetter()
        {
            Start(_content.ConfigOf(OccurrenceKind.Decision, _content.Decision("a"), _content.Decision("b"), _content.Decision("c")));
            var decision = _manager.Open();

            Elapse(TimeSpan.FromHours(5));

            Assert.IsTrue(_manager.IsWaiting, "It is still there to be answered.");
            for (int i = 0; i < 5; i++) Assert.AreSame(decision, _manager.Open());
        }

        [Test]
        public void AnsweringADecision_StartsTheCountdown()
        {
            Start(_content.ConfigOf(OccurrenceKind.Decision, _content.Decision("a"), _content.Decision("b")));
            var first = _manager.Open();
            Elapse(TimeSpan.FromHours(1));

            Assert.IsFalse(_manager.Answer(2), "It has two options.");
            Assert.IsFalse(_manager.Answer(-1));
            Assert.IsTrue(_manager.Answer(1));

            Assert.IsFalse(_manager.IsWaiting);
            Assert.IsFalse(_manager.Answer(1), "It is answered already.");
            Elapse(TimeSpan.FromMinutes(4.99));
            Assert.IsFalse(_manager.IsWaiting, "The time runs from the answer, not from the opening.");
            Elapse(TimeSpan.FromMinutes(5.01));
            Assert.AreNotSame(first.Definition, _manager.Open().Definition);
        }

        [Test]
        public void Answer_WithoutAnOpenDecision_IsRefused()
        {
            Assert.IsFalse(_manager.Answer(0), "The letter was not even opened.");
            _manager.Open();
            Assert.IsFalse(_manager.Answer(0), "News has nothing to answer.");
        }

        [Test]
        public void ADecisionPutAside_IsReplaced_WhenItsCityIsGone()
        {
            Start(_content.ConfigOf(OccurrenceKind.Decision, _content.Decision("template", CityTie.AnyCity), _content.Decision("free")));
            Build("city.mill");
            var decision = OpenUntil("template");
            Assert.AreEqual("city.mill", decision.CityId);

            _ledger.RemoveCity("city.mill");

            Assert.AreEqual("free", _manager.Open().Definition.OccurrenceId);
        }

        // ── Cities ────────────────────────────────────────────────────────────────

        /// <summary>Drawn when it is opened and not when it arrives, so it fits the cities there are now.</summary>
        [Test]
        public void ACityBuiltWhileTheLetterWaits_AlreadyCounts()
        {
            Start(_content.ConfigOf(OccurrenceKind.News, _content.News("template", CityTie.AnyCity)));
            Build("city.mill");

            Assert.AreEqual("city.mill", _manager.Open().CityId);
        }

        [Test]
        public void WhenNothingFits_TheNextLetterIsTriedLater()
        {
            Start(_content.ConfigOf(OccurrenceKind.News, _content.News("template", CityTie.AnyCity)));

            LogAssert.Expect(LogType.Error, new Regex("No occurrence fits"));
            Assert.IsNull(_manager.Open());

            Assert.IsFalse(_manager.IsWaiting);
            Elapse(TimeSpan.FromMinutes(10));
            Assert.IsTrue(_manager.IsWaiting);
        }

        [Test]
        public void WithoutContent_NoLetterEverWaits()
        {
            Start(_content.Config());

            Assert.IsFalse(_manager.IsWaiting);
            Assert.IsNull(_manager.Open());
        }

        // ── Save and load ─────────────────────────────────────────────────────────

        [Test]
        public void TheCountdown_GoesOnWhileTheAppIsClosed()
        {
            _manager.Open();
            var dto = _manager.ToDto();

            _clock.Advance(TimeSpan.FromMinutes(4.9));
            Assert.IsFalse(Reload(dto).IsWaiting);
            _clock.Advance(TimeSpan.FromMinutes(5.1));
            Assert.IsTrue(Reload(dto).IsWaiting);
        }

        [Test]
        public void ALetterThatCameWhileTheAppWasClosed_IsNotAnnounced()
        {
            _manager.Open();
            var dto = _manager.ToDto();
            _clock.Advance(TimeSpan.FromHours(8));
            var restored  = new OccurrencesManager(_ledger, _clock, _config, new System.Random(1));
            int announced = 0;
            restored.WaitingChanged += () => announced++;

            restored.LoadFromDto(dto);
            _clock.Tick();

            Assert.IsTrue(restored.IsWaiting);
            Assert.AreEqual(0, announced);
        }

        /// <summary>Closing the game must not swap an unpleasant decision for another one.</summary>
        [Test]
        public void ADecisionPutAside_SurvivesARestart_WithItsCity()
        {
            Start(_content.ConfigOf(OccurrenceKind.Decision, Enumerable.Range(0, 10).Select(i => _content.Decision("d" + i, CityTie.AnyCity)).ToArray()));
            foreach (var id in new[] { "city.a", "city.b", "city.c", "city.d" }) Build(id);
            var decision = _manager.Open();

            for (int seed = 0; seed < 10; seed++)
            {
                var again = Reload(_manager.ToDto(), seed).Open();
                Assert.AreSame(decision.Definition, again.Definition);
                Assert.AreEqual(decision.CityId, again.CityId);
            }
        }

        [Test]
        public void TheBag_AndWhatHasBeenSeen_SurviveARestart()
        {
            Start(_content.Config(_content.TwoOfEach()));
            var kinds = new List<OccurrenceKind>();
            var ids   = new List<string>();

            // A restart after every single letter.
            for (int i = 0; i < 20; i++)
            {
                var occurrence = _manager.Open();
                kinds.Add(occurrence.Definition.Kind);
                ids.Add(occurrence.Definition.OccurrenceId);
                if (occurrence.Definition is DecisionDefinition) _manager.Answer(0);
                _clock.Advance(TimeSpan.FromMinutes(10));
                _manager = Reload(_manager.ToDto(), seed: i);
            }

            foreach (var ten in new[] { kinds.Take(10), kinds.Skip(10) })
            {
                Assert.AreEqual(4, ten.Count(k => k == OccurrenceKind.GoodIncident));
                Assert.AreEqual(1, ten.Count(k => k == OccurrenceKind.BadIncident));
            }
            Assert.AreEqual(2, ids.Where(id => id.StartsWith("bad")).Distinct().Count(), "The two bad ones took turns.");
        }

        [Test]
        public void ASaveFromBeforeThisMechanic_StartsLikeANewGame()
        {
            _manager.Open();

            _manager.LoadFromDto(null);

            Assert.IsTrue(_manager.IsWaiting);
        }

        [Test]
        public void ADamagedSave_StillLoads()
        {
            var json = @"{ ""nextDueUtc"": ""not a date"", ""bag"": [""News"", ""Surprise"", ""2"", null], ""seenIds"": [""a"", ""a"", ""gone"", null],
                           ""openDecisionId"": ""gone"", ""openDecisionCityId"": ""city.gone"" }";

            _manager.LoadFromDto(JsonConvert.DeserializeObject<OccurrencesStateDto>(json));

            Assert.IsTrue(_manager.IsWaiting);
            CollectionAssert.AreEqual(new[] { "News" }, _manager.ToDto().Bag);
            CollectionAssert.AreEqual(new[] { "a" }, _manager.ToDto().SeenIds);
            Assert.AreNotEqual("a", _manager.Open().Definition.OccurrenceId, "What is left of the save still counts.");
        }

        [Test]
        public void AnEmptySection_StillLoads()
        {
            _manager.LoadFromDto(JsonConvert.DeserializeObject<OccurrencesStateDto>(@"{ ""bag"": null, ""seenIds"": null }"));

            Assert.IsTrue(_manager.IsWaiting);
            Assert.IsNotNull(_manager.Open());
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        private void Start(OccurrencesConfig config, int seed = 1)
        {
            _config  = config;
            _manager = new OccurrencesManager(_ledger, _clock, config, new System.Random(seed));
            _manager.InitializeNewGame();
        }

        /// <summary>A second manager on the same Ledger and clock, loaded through real JSON.</summary>
        private OccurrencesManager Reload(OccurrencesStateDto dto, int seed = 1)
        {
            var restored = new OccurrencesManager(_ledger, _clock, _config, new System.Random(seed));
            restored.LoadFromDto(JsonConvert.DeserializeObject<OccurrencesStateDto>(JsonConvert.SerializeObject(dto)));
            return restored;
        }

        private void Elapse(TimeSpan duration)
        {
            _clock.Advance(duration);
            _clock.Tick();
        }

        private void Build(string cityId) =>
            Assert.IsTrue(_ledger.AddCity(new StandingCity(cityId, "valley", _ledger.Kingdom.Cities.Count), 0));

        /// <summary>Answer decisions until this one is open.</summary>
        private Occurrence OpenUntil(string id)
        {
            for (int i = 0; i < 10; i++)
            {
                var occurrence = _manager.Open();
                if (occurrence.Definition.OccurrenceId == id) return occurrence;
                _manager.Answer(0);
                Elapse(TimeSpan.FromMinutes(10));
            }
            throw new AssertionException($"'{id}' never came.");
        }
    }
}
