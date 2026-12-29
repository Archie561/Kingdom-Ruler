using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using KingdomRuler.Modules.RandomOccurrences;
using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Tests.EditMode.Modules.RandomOccurrences
{
    /// <summary>Which occurrence comes next: the mix, no repeats, and only what fits the player.</summary>
    [TestFixture]
    public sealed class OccurrencePickerTests
    {
        private static readonly StandingCity[] NoCities = Array.Empty<StandingCity>();

        private TestOccurrences _content;

        [SetUp]
        public void SetUp() => _content = new TestOccurrences();

        [TearDown]
        public void TearDown() => _content.Dispose();

        // ── The mix ───────────────────────────────────────────────────────────────

        [Test]
        public void EveryTenLetters_HaveExactlyTheMix_AndTheFirstOneIsGood()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var kinds = Draw(New(_content.Config(_content.TwoOfEach()), seed), 30).Select(o => o.Definition.Kind).ToList();

                Assert.AreEqual(OccurrenceKind.GoodIncident, kinds[0], "The first letter has to be worth opening.");
                for (int bag = 0; bag < 3; bag++)
                {
                    var ten = kinds.Skip(bag * 10).Take(10).ToList();
                    Assert.AreEqual(4, ten.Count(k => k == OccurrenceKind.GoodIncident));
                    Assert.AreEqual(3, ten.Count(k => k == OccurrenceKind.Decision));
                    Assert.AreEqual(2, ten.Count(k => k == OccurrenceKind.News));
                    Assert.AreEqual(1, ten.Count(k => k == OccurrenceKind.BadIncident));
                }
            }
        }

        [Test]
        public void TheOrderInABag_IsShuffled()
        {
            var config = _content.Config(_content.TwoOfEach());

            var orders = Enumerable.Range(0, 20)
                .Select(seed => string.Join(",", Draw(New(config, seed), 10).Select(o => o.Definition.Kind))).Distinct();

            Assert.Greater(orders.Count(), 10);
        }

        // ── No repeats ────────────────────────────────────────────────────────────

        [Test]
        public void NoneComesTwice_BeforeAllHaveBeenSeen_AndNeverTwiceInARow()
        {
            var news = Enumerable.Range(1, 5).Select(i => _content.News("news" + i)).ToArray();
            for (int seed = 0; seed < 50; seed++)
            {
                var ids = Draw(New(_content.ConfigOf(OccurrenceKind.News, news), seed), 20).Select(o => o.Definition.OccurrenceId).ToList();

                for (int round = 0; round < 4; round++) CollectionAssert.AllItemsAreUnique(ids.Skip(round * 5).Take(5));
                for (int i = 1; i < ids.Count; i++) Assert.AreNotEqual(ids[i - 1], ids[i]);
            }
        }

        [Test]
        public void ASingleOne_ComesAgainAndAgain()
        {
            var picker = New(_content.ConfigOf(OccurrenceKind.News, _content.News("only")));

            Assert.AreEqual(3, Draw(picker, 3).Count(o => o.Definition.OccurrenceId == "only"));
        }

        // ── Cities ────────────────────────────────────────────────────────────────

        [Test]
        public void WithoutCities_OnlyUntiedOnesCome()
        {
            var picker = New(_content.ConfigOf(OccurrenceKind.News, _content.News("free1"), _content.News("free2"),
                                               _content.News("mill", CityTie.OneCity, "city.mill"), _content.News("template", CityTie.AnyCity)));

            foreach (var occurrence in Draw(picker, 20))
            {
                Assert.AreEqual(CityTie.None, occurrence.Definition.CityTie);
                Assert.IsNull(occurrence.CityId);
            }
        }

        [Test]
        public void OneTiedToACity_ComesOnlyWhileThatCityStands()
        {
            var picker = New(_content.ConfigOf(OccurrenceKind.News, _content.News("free"), _content.News("mill", CityTie.OneCity, "city.mill")));

            Assert.IsFalse(Draw(picker, 10, Cities("city.harbour")).Any(o => o.Definition.OccurrenceId == "mill"));

            var withMill = Draw(picker, 10, Cities("city.harbour", "city.mill")).Where(o => o.Definition.OccurrenceId == "mill").ToList();
            Assert.IsNotEmpty(withMill);
            Assert.That(withMill.Select(o => o.CityId), Is.All.EqualTo("city.mill"));

            Assert.IsFalse(Draw(picker, 10, Cities("city.harbour")).Any(o => o.Definition.OccurrenceId == "mill"), "It was demolished.");
        }

        [Test]
        public void ATemplate_GetsAnyOfThePlayersCities()
        {
            var picker = New(_content.ConfigOf(OccurrenceKind.News, _content.News("template", CityTie.AnyCity)));
            var cities = Cities("city.a", "city.b", "city.c");

            var drawn = Draw(picker, 60, cities).Select(o => o.CityId).Distinct();

            CollectionAssert.AreEquivalent(cities.Select(c => c.CityId), drawn);
        }

        // ── Gold ──────────────────────────────────────────────────────────────────

        /// <summary>
        /// A new game has exactly the gold for the first business. A letter that took some of it would leave the player
        /// without any way to earn more.
        /// </summary>
        [Test]
        public void WithoutAnIncome_NothingThatTakesGoldComes()
        {
            var mice = _content.Incident("mice", isGood: false);
            mice.Effects.GoldPercent = -50;
            var paid = _content.Decision("paid");
            paid.Options[0].Cost.GoldPercent = 40;
            var fined = _content.Decision("fined");
            fined.Options[1].Effects.GoldPercent = -10;
            var picker = New(_content.Config(_content.Incident("gift", isGood: true), _content.Incident("rain", isGood: false),
                                             _content.Decision("free"), mice, paid, fined));

            var before = Draw(picker, 40, hasIncome: false).Select(o => o.Definition.OccurrenceId).Distinct();
            var after  = Draw(picker, 40).Select(o => o.Definition.OccurrenceId).Distinct();

            CollectionAssert.AreEquivalent(new[] { "gift", "rain", "free" }, before);
            CollectionAssert.AreEquivalent(new[] { "gift", "rain", "free", "mice", "paid", "fined" }, after);
        }

        // ── When little fits ──────────────────────────────────────────────────────

        /// <summary>A kind with nothing for this player must not leave the letter empty.</summary>
        [Test]
        public void AKindWithNothingThatFits_IsPassedOver()
        {
            var picker = New(_content.Config(_content.News("news"), _content.Incident("template", true, CityTie.AnyCity)));

            Assert.That(Draw(picker, 10).Select(o => o.Definition.OccurrenceId), Is.All.EqualTo("news"));
        }

        [Test]
        public void WhenNothingFitsAtAll_ThereIsNone()
        {
            var picker = New(_content.Config(_content.News("template", CityTie.AnyCity)));

            Assert.IsNull(picker.Pick(NoCities, hasIncome: true));
            Assert.IsNotNull(picker.Pick(Cities("city.a"), hasIncome: true), "It works again once a city stands.");
        }

        // ── Content mistakes ──────────────────────────────────────────────────────

        [Test]
        public void EmptySlots_AndRepeatedIds_AreSkippedWithAnError()
        {
            LogAssert.Expect(LogType.Error, new Regex("already used"));
            LogAssert.Expect(LogType.Error, new Regex("already used"));

            var picker = New(_content.ConfigOf(OccurrenceKind.News, _content.News("a"), null, _content.News("a")));

            Assert.IsTrue(picker.HasContent);
            Assert.AreEqual("a", picker.Pick(NoCities, hasIncome: true).Definition.OccurrenceId);
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        private static OccurrencePicker New(OccurrencesConfig config, int seed = 1)
        {
            var picker = new OccurrencePicker(config, new System.Random(seed));
            picker.StartNew();
            return picker;
        }

        private static List<Occurrence> Draw(OccurrencePicker picker, int count, IReadOnlyList<StandingCity> cities = null,
                                             bool hasIncome = true) =>
            Enumerable.Range(0, count).Select(_ => picker.Pick(cities ?? NoCities, hasIncome)).ToList();

        private static StandingCity[] Cities(params string[] ids) =>
            ids.Select((id, spot) => new StandingCity(id, "valley", spot)).ToArray();
    }
}
