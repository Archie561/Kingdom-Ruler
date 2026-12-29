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
    /// <summary>When a letter waits, what opening and answering give and take, and a defensive save.</summary>
    /// <remarks>The next letter comes after 5 to 10 minutes, as in the game.</remarks>
    [TestFixture]
    public sealed class OccurrencesManagerTests
    {
        private const TradeResourceType  Wood     = TradeResourceType.Wood;
        private const CharacteristicType Medicine = CharacteristicType.Medicine;

        private TestOccurrences    _content;
        private FakeClock          _clock;
        private EventBus           _bus;
        private KingdomLedger      _ledger;
        private OccurrencesConfig  _config;
        private OccurrencesManager _manager;

        [SetUp]
        public void SetUp()
        {
            _content = new TestOccurrences();
            _clock   = new FakeClock();
            _bus     = new EventBus();
            _ledger  = new KingdomLedger(_bus);
            _ledger.SetGoldPerHour(35);   // one bakery: without an income nothing that takes gold comes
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

            Assert.IsNull(_manager.Answer(2), "It has two options.");
            Assert.IsNull(_manager.Answer(-1));
            Assert.IsNotNull(_manager.Answer(1));

            Assert.IsFalse(_manager.IsWaiting);
            Assert.IsNull(_manager.Answer(1), "It is answered already.");
            Elapse(TimeSpan.FromMinutes(4.99));
            Assert.IsFalse(_manager.IsWaiting, "The time runs from the answer, not from the opening.");
            Elapse(TimeSpan.FromMinutes(5.01));
            Assert.AreNotSame(first.Definition, _manager.Open().Definition);
        }

        [Test]
        public void Answer_WithoutAnOpenDecision_IsRefused()
        {
            Assert.IsNull(_manager.Answer(0), "The letter was not even opened.");
            _manager.Open();
            Assert.IsNull(_manager.Answer(0), "News has nothing to answer.");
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

        // ── Incidents give and take ───────────────────────────────────────────────

        [Test]
        public void AGoodIncident_GivesTheMomentItIsOpened()
        {
            _ledger.SetGoldPerHour(1_000);
            StartWithIncident(gold: 50, Units(Wood, 10), Points(Medicine, 8));

            var changes = _manager.Open().Changes;

            Assert.AreEqual(500, _ledger.Gold);
            Assert.AreEqual(10, Stock(Wood));
            Assert.AreEqual(8, _ledger.GetCharacteristic(Medicine).PointsIntoCurrentLevel);
            Assert.AreEqual(500, changes.Gold);
            Assert.AreEqual(10, changes.TradeResources.Single().Units);
            Assert.AreEqual(8, changes.Characteristics.Single().Points);
        }

        [Test]
        public void ABadIncident_TakesTheMomentItIsOpened()
        {
            _ledger.SetGoldPerHour(1_000);
            _ledger.AddGold(2_000);
            _ledger.AddTradeResource(Wood, 60);
            _ledger.AddCharacteristicPoints(Medicine, 50);
            StartWithIncident(gold: -50, Units(Wood, -5), Points(Medicine, -4));

            var changes = _manager.Open().Changes;

            Assert.AreEqual(1_500, _ledger.Gold);
            Assert.AreEqual(55, Stock(Wood));
            Assert.AreEqual(46, _ledger.GetCharacteristic(Medicine).PointsIntoCurrentLevel);
            Assert.AreEqual(-500, changes.Gold);
            Assert.AreEqual(-5, changes.TradeResources.Single().Units);
            Assert.AreEqual(-4, changes.Characteristics.Single().Points);
        }

        /// <summary>GDD §10: a player with too little loses all of it, and is told what was really lost.</summary>
        [Test]
        public void ALoss_TakesAtMostWhatIsThere_AndNeverALevel()
        {
            _ledger.SetGoldPerHour(1_000);
            _ledger.AddGold(120);
            _ledger.AddTradeResource(Wood, 3);
            _ledger.AddCharacteristicPoints(Medicine, 102);   // level 2, two points in
            StartWithIncident(gold: -50, Units(Wood, -5), Points(Medicine, -50));

            var changes = _manager.Open().Changes;

            Assert.AreEqual(0, _ledger.Gold);
            Assert.AreEqual(0, Stock(Wood));
            Assert.AreEqual(2, _ledger.GetCharacteristic(Medicine).Level);
            Assert.AreEqual(0, _ledger.GetCharacteristic(Medicine).PointsIntoCurrentLevel);
            Assert.AreEqual(-120, changes.Gold);
            Assert.AreEqual(-3, changes.TradeResources.Single().Units);
            Assert.AreEqual(-2, changes.Characteristics.Single().Points);
        }

        [Test]
        public void ALossWithNothingToLose_ChangesNothing_AndAnnouncesNothing()
        {
            int announced = 0;
            _bus.Subscribe<GoldChangedEvent>(_ => announced++);
            _bus.Subscribe<TradeResourceChangedEvent>(_ => announced++);
            StartWithIncident(gold: -50, Units(Wood, -5), Points(Medicine, -4));

            Assert.IsTrue(_manager.Open().Changes.IsEmpty);
            Assert.AreEqual(0, announced);
        }

        [Test]
        public void WhatDoesNotFitAFullWarehouse_IsLost_AndReported()
        {
            _ledger.AddTradeResource(Wood, 94);
            StartWithIncident(gold: 0, Units(Wood, 10), null);

            var wood = _manager.Open().Changes.TradeResources.Single();

            Assert.AreEqual(100, Stock(Wood));
            Assert.AreEqual(6, wood.Units);
            Assert.AreEqual(4, wood.Forfeited);
        }

        [Test]
        public void EnoughPoints_LevelACharacteristicUp()
        {
            _ledger.AddCharacteristicPoints(Medicine, 95);
            StartWithIncident(gold: 0, null, Points(Medicine, 8));

            Assert.AreEqual(8, _manager.Open().Changes.Characteristics.Single().Points);
            Assert.AreEqual(2, _ledger.GetCharacteristic(Medicine).Level);
            Assert.AreEqual(3, _ledger.GetCharacteristic(Medicine).PointsIntoCurrentLevel);
        }

        /// <summary>A loss decides from the stock, so the units that landed since the last tick count.</summary>
        [Test]
        public void ALoss_SettlesTheWarehousesFirst()
        {
            _ledger.ResetRegenBaseline(_clock.UtcNow);
            StartWithIncident(gold: 0, Units(Wood, -5), null);
            _clock.Advance(TimeSpan.FromHours(12));   // half a warehouse of 100, and no tick

            Assert.AreEqual(-5, _manager.Open().Changes.TradeResources.Single().Units);
            Assert.AreEqual(45, Stock(Wood));
        }

        [Test]
        public void News_ChangesNothing()
        {
            Assert.IsTrue(_manager.Open().Changes.IsEmpty);
        }

        // ── Options cost and pay back ─────────────────────────────────────────────

        [Test]
        public void AnOption_CostsWhatWasShown_ThenBringsItsEffects()
        {
            _ledger.SetGoldPerHour(1_000);
            _ledger.AddGold(5_000);
            _ledger.AddTradeResource(Wood, 60);
            StartWithDecision(Option(gold: 100, Units(Wood, 5), points: Points(Medicine, 16)), Option());

            var cost = _manager.CostOf(0);
            Assert.AreEqual(1_000, cost.Gold);
            Assert.AreEqual(5, cost.UnitsOf(Wood));
            Assert.IsTrue(_manager.CanAfford(0));

            var changes = _manager.Answer(0);

            Assert.AreEqual(4_000, _ledger.Gold);
            Assert.AreEqual(55, Stock(Wood));
            Assert.AreEqual(16, _ledger.GetCharacteristic(Medicine).PointsIntoCurrentLevel);
            Assert.AreEqual(16, changes.Characteristics.Single().Points);
            Assert.AreEqual(0, changes.Gold, "The cost is not a change to be shown twice.");
            Assert.IsEmpty(changes.TradeResources);
        }

        [Test]
        public void AnOptionShortOfAnything_IsRefused_AndTheDecisionStaysOpen()
        {
            _ledger.SetGoldPerHour(1_000);
            _ledger.AddGold(5_000);
            _ledger.AddTradeResource(Wood, 4);   // one short
            StartWithDecision(Option(gold: 100, Units(Wood, 5), points: Points(Medicine, 16)), Option());

            Assert.IsFalse(_manager.CanAfford(0));
            Assert.IsNull(_manager.Answer(0));

            Assert.AreEqual(5_000, _ledger.Gold);
            Assert.AreEqual(4, Stock(Wood));
            Assert.AreEqual(0, _ledger.GetCharacteristic(Medicine).PointsIntoCurrentLevel);
            Assert.IsTrue(_manager.IsWaiting);
            Assert.IsTrue(_manager.CanAfford(1), "The free one is always there.");
            Assert.IsTrue(_manager.Answer(1).IsEmpty);
        }

        [Test]
        public void PayingDoesNotAlwaysPayOff()
        {
            _ledger.AddGold(100);
            StartWithDecision(Option(gold: 100), Option());

            Assert.IsTrue(_manager.Answer(0).IsEmpty);
            Assert.AreEqual(65, _ledger.Gold, "35 for nothing: an hour of one bakery.");
            Assert.IsFalse(_manager.IsWaiting);
        }

        [Test]
        public void AFreeOption_CanStillCostSomethingAfterwards()
        {
            _ledger.AddCharacteristicPoints(Medicine, 50);
            StartWithDecision(Option(points: Points(Medicine, -4)), Option());

            Assert.IsTrue(_manager.CostOf(0).IsEmpty);
            Assert.AreEqual(-4, _manager.Answer(0).Characteristics.Single().Points);
        }

        [Test]
        public void TheCost_GrowsWithThePlayer_WhileADecisionIsPutAside()
        {
            _ledger.SetGoldPerHour(1_000);
            StartWithDecision(Option(gold: 100), Option());
            Assert.AreEqual(1_000, _manager.CostOf(0).Gold);

            _ledger.SetGoldPerHour(3_000);
            _ledger.AddGold(3_000);

            Assert.AreEqual(3_000, _manager.CostOf(0).Gold);
            _manager.Answer(0);
            Assert.AreEqual(0, _ledger.Gold);
        }

        [Test]
        public void WithoutAnOpenDecision_NothingHasACost()
        {
            Assert.IsNull(_manager.CostOf(0));
            Assert.IsFalse(_manager.CanAfford(0));
        }

        /// <summary>Whoever hears that the letter is gone may read the Ledger, so everything must be in place by then.</summary>
        [Test]
        public void WaitingChanged_ComesAfterTheChanges()
        {
            StartWithIncident(gold: 100, null, null);
            long goldThen = -1;
            _manager.WaitingChanged += () => goldThen = _ledger.Gold;

            _manager.Open();

            Assert.AreEqual(35, goldThen);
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

        /// <summary>The letter knows the player's income from the Ledger, at the moment it is opened.</summary>
        [Test]
        public void WhatTakesGold_WaitsForTheFirstBusiness()
        {
            var mice = _content.Incident("mice", isGood: false);
            mice.Effects.GoldPercent = -50;
            var config = _content.ConfigOf(OccurrenceKind.BadIncident, mice, _content.News("news"));
            config.News = 1;
            _ledger.SetGoldPerHour(0);
            _ledger.AddGold(100);
            Start(config);

            for (int i = 0; i < 10; i++)
            {
                Assert.AreEqual("news", _manager.Open().Definition.OccurrenceId);
                Elapse(TimeSpan.FromMinutes(10));
            }
            Assert.AreEqual(100, _ledger.Gold);

            _ledger.SetGoldPerHour(35);
            for (int i = 0; i < 2; i++)
            {
                _manager.Open();
                Elapse(TimeSpan.FromMinutes(10));
            }
            Assert.Less(_ledger.Gold, 100, "With a bakery it comes like any other.");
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

        /// <summary>A game whose first letter is an incident with these effects, in percent.</summary>
        private void StartWithIncident(int gold, TradeResourceShare? units, CharacteristicShare? points)
        {
            var incident = _content.Incident("incident", isGood: true);
            incident.Effects = Effects(gold, units, points);
            Start(_content.ConfigOf(OccurrenceKind.GoodIncident, incident));
        }

        /// <summary>A game whose first letter is a decision with these options, opened already.</summary>
        private void StartWithDecision(params DecisionOption[] options)
        {
            var decision = _content.Decision("decision");
            decision.Options = options;
            Start(_content.ConfigOf(OccurrenceKind.Decision, decision));
            _manager.Open();
        }

        /// <summary>What it costs in gold and units, and the points that come of it, all in percent.</summary>
        private static DecisionOption Option(int gold = 0, TradeResourceShare? units = null, CharacteristicShare? points = null) => new()
        {
            Cost    = new OccurrenceCost { GoldPercent = gold, TradeResources = Lines(units) },
            Effects = Effects(0, null, points)
        };

        private static OccurrenceEffects Effects(int gold, TradeResourceShare? units, CharacteristicShare? points) =>
            new() { GoldPercent = gold, TradeResources = Lines(units), Characteristics = Lines(points) };

        private static T[] Lines<T>(T? line) where T : struct => line.HasValue ? new[] { line.Value } : Array.Empty<T>();

        private static TradeResourceShare  Units(TradeResourceType type, int percent)   => new(type, percent);
        private static CharacteristicShare Points(CharacteristicType type, int percent) => new(type, percent);

        private int Stock(TradeResourceType type) => _ledger.GetTradeResource(type).Amount;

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
