using System;
using System.Collections.Generic;
using NUnit.Framework;
using KingdomRuler.Modules.RandomOccurrences;
using KingdomRuler.Modules.RandomOccurrences.UI;
using KingdomRuler.Systems.Events;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Tests.EditMode.Systems;

namespace KingdomRuler.Tests.EditMode.Modules.RandomOccurrences
{
    /// <summary>When the letter and its badge change, and when a letter is heard.</summary>
    [TestFixture]
    public sealed class OccurrencesPresenterTests
    {
        private TestOccurrences      _content;
        private FakeClock            _clock;
        private FakeAudioService     _audio;
        private OccurrencesManager   _manager;
        private OccurrencesPresenter _presenter;

        [SetUp]
        public void SetUp()
        {
            _content = new TestOccurrences();
            _clock   = new FakeClock();
            _audio   = new FakeAudioService();

            var config = _content.ConfigOf(OccurrenceKind.News, _content.News("a"), _content.News("b"));
            _manager = new OccurrencesManager(new KingdomLedger(new EventBus()), _clock, config, new System.Random(1));
            _manager.InitializeNewGame();
            _presenter = new OccurrencesPresenter(_manager, _audio);
        }

        [TearDown]
        public void TearDown()
        {
            _presenter.Dispose();
            _content.Dispose();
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

        private void LetNextArrive()
        {
            _clock.Advance(TimeSpan.FromMinutes(10));
            _clock.Tick();
        }
    }
}
