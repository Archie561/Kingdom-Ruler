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
    /// Opening the window itself waits on a popup, which EditMode cannot show; it is verified in Play mode
    /// (<c>ARCHITECTURE.md</c> §8).
    /// </remarks>
    [TestFixture]
    public sealed class OccurrencesPresenterTests
    {
        private readonly List<UnityEngine.Object> _created = new();

        private TestOccurrences         _content;
        private FakeClock               _clock;
        private FakeAudioService        _audio;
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
            _localization = new FakeLocalizationService();
            _ledger       = new KingdomLedger(new EventBus());

            var config = _content.ConfigOf(OccurrenceKind.News, _content.News("a"), _content.News("b"));
            _manager = new OccurrencesManager(_ledger, _clock, config, new System.Random(1));
            _manager.InitializeNewGame();

            var popupHost = new GameObject("popups");
            _created.Add(popupHost);
            _presenter = new OccurrencesPresenter(_manager, _audio, _localization, TestCharacteristics.Complete(_created),
                                                  TestTradeResources.Complete(_created), popupHost.AddComponent<PopupSystem>());
        }

        [TearDown]
        public void TearDown()
        {
            _presenter.Dispose();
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
            Assert.IsEmpty(letter.Changes);
            Assert.IsNull(letter.Note);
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

        private void LetNextArrive()
        {
            _clock.Advance(TimeSpan.FromMinutes(10));
            _clock.Tick();
        }
    }
}
