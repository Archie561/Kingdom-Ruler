using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using KingdomRuler.Modules.RandomOccurrences;
using KingdomRuler.Modules.RandomOccurrences.UI;
using KingdomRuler.Systems.Events;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Systems.Popups;
using KingdomRuler.Tests.EditMode.Systems;
using KingdomRuler.Tests.EditMode.Systems.Ledger;

namespace KingdomRuler.Tests.EditMode.Modules.RandomOccurrences
{
    /// <summary>When the letter and its badge change, when a letter is heard, and what an opened one says.</summary>
    /// <remarks>
    /// The window itself, from the tap on an option to the outcome, waits on a popup, which EditMode cannot show; it is
    /// verified in Play mode (<c>ARCHITECTURE.md</c> §8).
    /// </remarks>
    [TestFixture]
    public sealed class OccurrencesPresenterTests
    {
        private readonly List<UnityEngine.Object> _created = new();

        private TestOccurrences         _content;
        private FakeClock               _clock;
        private FakeAudioService        _audio;
        private FakeHapticService       _haptics;
        private FakeLocalizationService _localization;
        private KingdomLedger           _ledger;
        private OccurrencesManager      _manager;
        private OccurrencesPresenter    _presenter;
        private CultureInfo             _culture;

        [SetUp]
        public void SetUp()
        {
            // Numbers are formatted in the current culture; pin it so "1,234" reads the same on every machine.
            _culture = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");

            _content      = new TestOccurrences();
            _clock        = new FakeClock();
            _audio        = new FakeAudioService();
            _haptics      = new FakeHapticService();
            _localization = new FakeLocalizationService();
            _ledger       = new KingdomLedger(new EventBus());
            _ledger.SetGoldPerHour(35);   // one bakery: without an income nothing that takes gold comes

            var config = _content.ConfigOf(OccurrenceKind.News, _content.News("a"), _content.News("b"));
            Start(config);
        }

        private void Start(OccurrencesConfig config)
        {
            _presenter?.Dispose();
            _manager = new OccurrencesManager(_ledger, _clock, config, new System.Random(1));
            _manager.InitializeNewGame();

            var popupHost = new GameObject("popups");
            _created.Add(popupHost);
            _presenter = new OccurrencesPresenter(_manager, _audio, _haptics, _localization, TestCharacteristics.Complete(_created),
                                                  TestTradeResources.Complete(_created), popupHost.AddComponent<PopupSystem>());
        }

        [TearDown]
        public void TearDown()
        {
            _presenter.Dispose();
            _presenter = null;
            _content.Dispose();
            foreach (var obj in _created) UnityEngine.Object.DestroyImmediate(obj);
            _created.Clear();
            CultureInfo.CurrentCulture = _culture;
        }

        [Test]
        public void TheLetter_IsThereWhileOneWaits_AndEveryChangeIsTold()
        {
            var seen = new List<bool>();
            _presenter.LetterChanged += () => seen.Add(_presenter.IsLetterWaiting);
            Assert.IsTrue(_presenter.IsLetterWaiting, "The first letter of a new game.");

            _manager.Open();
            LetNextArrive();

            CollectionAssert.AreEqual(new[] { false, true }, seen);
        }

        [Test]
        public void AnArrivingLetter_IsHeardOnce_OnTheKingdomScreen()
        {
            _presenter.SetScreenVisible(true);

            _manager.Open();
            Assert.IsEmpty(_audio.PlayedSfxIds, "A letter that leaves makes no sound of its own.");
            LetNextArrive();
            LetNextArrive();

            Assert.AreEqual(1, _audio.PlayedSfxIds.Count);
        }

        [Test]
        public void OnAnotherScreen_ALetterArrivesSilently_ButIsShown()
        {
            _presenter.SetScreenVisible(true);
            _presenter.SetScreenVisible(false);
            int changes = 0;
            _manager.Open();
            _presenter.LetterChanged += () => changes++;

            LetNextArrive();

            Assert.IsEmpty(_audio.PlayedSfxIds);
            Assert.AreEqual(1, changes, "The badge has to appear.");
        }

        [Test]
        public void Dispose_StopsListening()
        {
            _presenter.SetScreenVisible(true);
            _manager.Open();

            _presenter.Dispose();
            LetNextArrive();

            Assert.IsEmpty(_audio.PlayedSfxIds);
        }

        // ── The opened letter ─────────────────────────────────────────────────────

        [Test]
        public void News_HasItsStory_AndNothingElse()
        {
            var letter = _presenter.Describe(new Occurrence(_content.News("cat"), null));

            Assert.AreEqual(Story("cat.title"), letter.Title);
            Assert.AreEqual(Story("cat.text"), letter.Text);
            Assert.IsEmpty(letter.Options);
            Assert.IsEmpty(letter.Changes);
            Assert.IsNull(letter.Note);
        }

        [Test]
        public void ALetter_SaysWhoWrites_OnlyWhenItHasACharacter()
        {
            var signed = _content.News("cat");
            signed.Character = _content.Character("captain");

            var withSender = _presenter.Describe(new Occurrence(signed, null));
            var without    = _presenter.Describe(new Occurrence(_content.News("race"), null));

            Assert.AreEqual(Text(OccurrencesUIText.Sender) + "(" + Story("captain.name") + ")", withSender.Sender);
            Assert.AreSame(signed.Character.Portrait, withSender.Portrait);
            Assert.IsNull(without.Sender);
            Assert.IsNull(without.Portrait);
        }

        [Test]
        public void ATemplate_NamesTheCity_AndOneTiedToACityDoesNotNeedTo()
        {
            string name = CityText.StringTable + ":" + CityText.NameKey("city.mill");

            var template = _presenter.Describe(new Occurrence(_content.News("pie", CityTie.AnyCity), "city.mill"));
            var tied     = _presenter.Describe(new Occurrence(_content.News("mill", CityTie.OneCity, "city.mill"), "city.mill"));

            Assert.AreEqual(Story("pie.title") + "(" + name + ")", template.Title);
            Assert.AreEqual(Story("pie.text") + "(" + name + ")", template.Text);
            Assert.AreEqual(Story("mill.text"), tied.Text);
        }

        [Test]
        public void Changes_AreListedOneByOne_WithWhatDidNotFitUnderItsResource()
        {
            var changes = new OccurrenceChanges(1_234,
                new[] { new TradeResourceChange(TradeResourceType.Wood, 6, forfeited: 4), new TradeResourceChange(TradeResourceType.Clay, -5) },
                new[] { new CharacteristicChange(CharacteristicType.Medicine, 8), new CharacteristicChange(CharacteristicType.Army, -3) });

            var lines = _presenter.Describe(new Occurrence(_content.Incident("caravan", isGood: true), null, changes)).Changes;

            string wood = Name(TradeResourceDefinition.BuildNameKey(TradeResourceType.Wood));
            CollectionAssert.AreEqual(new[]
            {
                Text(OccurrencesUIText.GoldGained) + "(1,234)",
                Text(OccurrencesUIText.Gained) + "(6," + wood + ")",
                Text(OccurrencesUIText.Forfeited) + "(4," + wood + ")",
                Text(OccurrencesUIText.Lost) + "(5," + Name(TradeResourceDefinition.BuildNameKey(TradeResourceType.Clay)) + ")",
                Text(OccurrencesUIText.Gained) + "(8," + Name(CharacteristicDefinition.BuildNameKey(CharacteristicType.Medicine)) + ")",
                Text(OccurrencesUIText.Lost) + "(3," + Name(CharacteristicDefinition.BuildNameKey(CharacteristicType.Army)) + ")"
            }, lines.Select(l => l.Text));
            CollectionAssert.AreEqual(new long[] { 1_234, 6, 0, -5, 8, -3 }, lines.Select(l => l.Amount), "What did not fit does not fly.");
            Assert.AreEqual(TradeResourceType.Wood, lines[2].TradeResource);
            Assert.AreEqual(CharacteristicType.Army, lines[5].Characteristic);
        }

        [Test]
        public void ABadIncident_ThatFoundNothingToTake_SaysSo()
        {
            var bad = _presenter.Describe(new Occurrence(_content.Incident("mice", isGood: false), null));

            Assert.IsEmpty(bad.Changes);
            Assert.AreEqual(Text(OccurrencesUIText.NothingToLose), bad.Note);
        }

        // ── A decision ────────────────────────────────────────────────────────────

        [Test]
        public void AnOption_HasItsText_AndEverythingItCosts()
        {
            var letter = OpenDecision(Costing(gold: 0), Costing(gold: 100, wood: 10));

            var options = _presenter.Describe(letter).Options;

            CollectionAssert.AreEqual(new[] { Story("map.option1"), Story("map.option2") }, options.Select(o => o.Text));
            Assert.IsEmpty(options[0].Costs, "Free.");
            Assert.IsTrue(options[0].CanAfford);

            var cost = _manager.CostOf(1);
            CollectionAssert.AreEqual(new[]
            {
                cost.Gold.ToString(),
                Text(OccurrencesUIText.CostUnits) + "(" + cost.UnitsOf(TradeResourceType.Wood) + ","
                    + Name(TradeResourceDefinition.BuildNameKey(TradeResourceType.Wood)) + ")"
            }, options[1].Costs.Select(c => c.Text));
            CollectionAssert.AreEqual(new TradeResourceType?[] { null, TradeResourceType.Wood }, options[1].Costs.Select(c => c.TradeResource));
        }

        /// <summary>The window redraws only when its data differs, and is read several times a second.</summary>
        [Test]
        public void AnOpenDecision_IsTheSameUntilAnOptionBecomesPayable()
        {
            var letter = OpenDecision(Costing(gold: 0), Costing(gold: 100));
            var before = _presenter.Describe(letter);
            Assert.IsFalse(before.Options[1].CanAfford, "Nothing to pay with yet.");
            Assert.AreEqual(before, _presenter.Describe(letter));

            _ledger.AddGold(_manager.CostOf(1).Gold);

            var after = _presenter.Describe(letter);
            Assert.IsTrue(after.Options[1].CanAfford);
            Assert.AreNotEqual(before, after);
        }

        [Test]
        public void AnAnswer_SaysWhatCameOfIt_AndIsHeardAndFelt()
        {
            var letter = OpenDecision(Costing(gold: 0), Costing(gold: 0));
            ((DecisionDefinition)letter.Definition).Options[1].Effects.GoldPercent = 100;

            var outcome = _presenter.Answer(letter, 1);

            Assert.IsTrue(outcome.HasValue);
            Assert.AreEqual(Story("map.title"), outcome.Value.Title);
            Assert.AreEqual(Story("map.outcome2"), outcome.Value.Text);
            Assert.IsEmpty(outcome.Value.Options, "It is answered.");
            CollectionAssert.AreEqual(new[] { _ledger.Gold }, outcome.Value.Changes.Select(c => c.Amount));
            Assert.AreEqual(1, _audio.PlayedSfxIds.Count);
            Assert.AreEqual(1, _haptics.LightTriggerCount);
            Assert.IsFalse(_presenter.IsLetterWaiting);
        }

        /// <summary>Paying does not always pay off, and the cost is no change: the player saw it on the option.</summary>
        [Test]
        public void APaidOption_ThatBringsNothing_HasOnlyItsText()
        {
            var letter = OpenDecision(Costing(gold: 100), Costing(gold: 0));
            _ledger.AddGold(_manager.CostOf(0).Gold);

            var outcome = _presenter.Answer(letter, 0);

            Assert.IsTrue(outcome.HasValue);
            Assert.AreEqual(0, _ledger.Gold);
            Assert.AreEqual(Story("map.outcome1"), outcome.Value.Text);
            Assert.IsEmpty(outcome.Value.Changes);
            Assert.IsNull(outcome.Value.Note);
        }

        [Test]
        public void ARefusedAnswer_LeavesTheDecisionOpen()
        {
            var letter = OpenDecision(Costing(gold: 100), Costing(gold: 0));

            Assert.IsNull(_presenter.Answer(letter, 0));

            Assert.AreSame(letter, _manager.Open());
            Assert.AreEqual(1, _audio.PlayedSfxIds.Count, "The refusal is heard.");
            Assert.AreEqual(0, _haptics.LightTriggerCount);
        }

        [Test]
        public void ATemplateDecision_NamesTheCity_InItsOptionsAndItsOutcome()
        {
            _ledger.AddCity(new StandingCity("city.mill", "region", 0), 0);
            var letter = OpenDecision(_content.Decision("map", CityTie.AnyCity));
            string name = "(" + CityText.StringTable + ":" + CityText.NameKey("city.mill") + ")";

            Assert.AreEqual(Story("map.option1") + name, _presenter.Describe(letter).Options[0].Text);
            Assert.AreEqual(Story("map.outcome1") + name, _presenter.Answer(letter, 0).Value.Text);
        }

        // ── Without a window ──────────────────────────────────────────────────────

        /// <summary>An incident counts when it is opened, so without a window it must stay closed.</summary>
        [Test]
        public void WithoutAWindow_TheLetterIsNotOpened()
        {
            LogAssert.Expect(LogType.Exception, new Regex("No popup registry"));

            _presenter.OpenLetter().Forget();

            Assert.IsTrue(_presenter.IsLetterWaiting);
            Assert.IsEmpty(_audio.PlayedSfxIds);
        }

        private static string Story(string key) => OccurrenceDefinition.StringTable + ":" + key;
        private static string Text(string key)  => OccurrencesUIText.StringTable + ":" + key;
        private static string Name(string key)  => TradeResourceDefinition.StringTable + ":" + key;

        private static DecisionOption Costing(int gold, int wood = 0)
        {
            var option = new DecisionOption();
            option.Cost.GoldPercent = gold;
            if (wood > 0) option.Cost.TradeResources = new[] { new TradeResourceShare(TradeResourceType.Wood, wood) };
            return option;
        }

        private Occurrence OpenDecision(params DecisionOption[] options)
        {
            var decision = _content.Decision("map");
            decision.Options = options;
            return OpenDecision(decision);
        }

        private Occurrence OpenDecision(DecisionDefinition decision)
        {
            Start(_content.ConfigOf(OccurrenceKind.Decision, decision));
            return _manager.Open();
        }

        private void LetNextArrive()
        {
            _clock.Advance(TimeSpan.FromMinutes(10));
            _clock.Tick();
        }
    }
}
