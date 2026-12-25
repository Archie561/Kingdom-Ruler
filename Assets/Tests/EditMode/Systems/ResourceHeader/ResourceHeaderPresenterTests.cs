using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using KingdomRuler.Shared.Text;
using KingdomRuler.Systems.Events;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Systems.ResourceHeader;
using KingdomRuler.Tests.EditMode.Systems.Ledger;

namespace KingdomRuler.Tests.EditMode.Systems.ResourceHeader
{
    /// <summary>The header's four totals, what a flight holds back, each tooltip's contents, which one is open, and the
    /// language switch.</summary>
    [TestFixture]
    public sealed class ResourceHeaderPresenterTests
    {
        private readonly List<UnityEngine.Object> _created = new();

        private KingdomLedger           _ledger;
        private FakeLocalizationService _localization;
        private FakeAudioService        _audio;
        private ResourceHeaderPresenter _presenter;
        private CultureInfo             _culture;

        [SetUp]
        public void SetUp()
        {
            // Numbers are formatted in the current culture; pin it so "12.3K" reads the same on every machine.
            _culture = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");

            _ledger       = new KingdomLedger(new EventBus());
            _localization = new FakeLocalizationService();
            _audio        = new FakeAudioService();
            UseSuffixes("{0}K", "{0}M", "{0}B", "{0}T");

            _presenter = new ResourceHeaderPresenter(_ledger, TestCharacteristics.Complete(_created),
                                                     TestTradeResources.Complete(_created), _localization, _audio);
        }

        [TearDown]
        public void TearDown()
        {
            _presenter.Dispose();
            foreach (var obj in _created)
                if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
            _created.Clear();
            CultureInfo.CurrentCulture = _culture;
        }

        // ── The four items ────────────────────────────────────────────────────────

        [Test]
        public void Characteristics_IsTheSumOfAllLevels()
        {
            Assert.AreEqual(6, _presenter.GetTotal(HeaderItem.Characteristics), "Six characteristics at level 1.");

            _ledger.AddCharacteristicPoints(CharacteristicType.Army, _ledger.PointsRequiredForLevel(1));

            Assert.AreEqual(7, _presenter.GetTotal(HeaderItem.Characteristics));
        }

        [Test]
        public void Characteristics_DoesNotMove_WhenOnlyPointsChange()
        {
            _ledger.AddCharacteristicPoints(CharacteristicType.Army, 30);
            Assert.AreEqual(6, _presenter.GetTotal(HeaderItem.Characteristics));

            _ledger.ReduceCharacteristicPoints(CharacteristicType.Army, 20);
            Assert.AreEqual(6, _presenter.GetTotal(HeaderItem.Characteristics));
        }

        [Test]
        public void TradeResources_IsTheTotalStock()
        {
            _ledger.AddTradeResource(TradeResourceType.Stone, 40);
            _ledger.AddTradeResource(TradeResourceType.Clay, 25);

            Assert.AreEqual(65, _presenter.GetTotal(HeaderItem.TradeResources));
        }

        [Test]
        public void GoldAndCrystals_AreTheBalances()
        {
            _ledger.AddGold(12_345);
            _ledger.AddCrystals(45);

            Assert.AreEqual(12_345, _presenter.GetTotal(HeaderItem.Gold));
            Assert.AreEqual(45, _presenter.GetTotal(HeaderItem.Crystals));
        }

        // ── Flights ───────────────────────────────────────────────────────────────

        [Test]
        public void AFlight_IsHeldBackFromItsTotal_AndArrivesIconByIcon()
        {
            _ledger.AddGold(100);
            var flight = Receive(50);

            Assert.AreEqual(100, _presenter.GetTotal(HeaderItem.Gold), "Nothing has landed yet.");
            Assert.AreEqual(0, _presenter.GetTotal(HeaderItem.Crystals), "Only its own item waits.");

            long last = 100;
            for (int i = 0; i < flight.IconCount; i++)
            {
                _presenter.LandNext(flight);
                Assert.Greater(_presenter.GetTotal(HeaderItem.Gold), last);
                last = _presenter.GetTotal(HeaderItem.Gold);
            }
            Assert.AreEqual(150, last);
        }

        [Test]
        public void SpendingWhatIsInTheAir_NeverShowsANegative_AndEndsAtTheBalance()
        {
            _ledger.AddGold(100);
            var flight = Receive(50);

            Assert.IsTrue(_ledger.SpendGold(120), "The Ledger already holds the gold in the air.");
            Assert.AreEqual(0, _presenter.GetTotal(HeaderItem.Gold), "30 left, 50 still in the air.");

            for (int i = 0; i < flight.IconCount; i++)
            {
                _presenter.LandNext(flight);
                Assert.That(_presenter.GetTotal(HeaderItem.Gold), Is.InRange(0, 30));
            }
            Assert.AreEqual(30, _presenter.GetTotal(HeaderItem.Gold));
        }

        [Test]
        public void TwoFlightsAtOnce_AreHeldBackTogether_AndLandInAnyOrder()
        {
            var first  = Receive(70);
            var second = Receive(700);
            Assert.AreEqual(0, _presenter.GetTotal(HeaderItem.Gold));

            _presenter.LandNext(first);
            LandAll(second);
            Assert.AreEqual(710, _presenter.GetTotal(HeaderItem.Gold));

            LandAll(first);
            Assert.AreEqual(770, _presenter.GetTotal(HeaderItem.Gold));
        }

        [Test]
        public void AFlight_PlaysOneSound_WhenItsFirstIconLands()
        {
            var flight = Receive(50);
            Assert.IsEmpty(_audio.PlayedSfxIds);

            LandAll(flight);

            CollectionAssert.AreEqual(new[] { "sfx_ui_resource_land" }, _audio.PlayedSfxIds);
        }

        [Test]
        public void TheGoldTooltip_AgreesWithTheItem_WhileGoldIsInTheAir()
        {
            _ledger.AddGold(100);
            Receive(50);

            Assert.AreEqual("100", _presenter.GetTooltip(HeaderItem.Gold).Total);
        }

        [Test]
        public void AFlyingTradeResource_IsHeldBackFromItsOwnStock_AndFromTheTotal()
        {
            _ledger.AddTradeResource(TradeResourceType.Stone, 40);
            _ledger.AddTradeResource(TradeResourceType.Clay, 25);
            var flight = _presenter.StartFlight(TradeResourceType.Clay, 25);

            Assert.AreEqual(0, _presenter.GetStock(TradeResourceType.Clay));
            Assert.AreEqual(40, _presenter.GetStock(TradeResourceType.Stone), "Only its own stock waits.");
            Assert.AreEqual(40, _presenter.GetTotal(HeaderItem.TradeResources));

            for (int i = 0; i < flight.IconCount; i++)
            {
                int  stock = _presenter.GetStock(TradeResourceType.Clay);
                long total = _presenter.GetTotal(HeaderItem.TradeResources);
                _presenter.LandNext(flight);

                int landed = _presenter.GetStock(TradeResourceType.Clay) - stock;
                Assert.Greater(landed, 0);
                Assert.AreEqual(landed, _presenter.GetTotal(HeaderItem.TradeResources) - total, "Both move together.");
            }
            Assert.AreEqual(25, _presenter.GetStock(TradeResourceType.Clay));
        }

        [Test]
        public void SpendingATradeResourceInTheAir_DoesNotLowerTheOthersInTheTotal()
        {
            _ledger.AddTradeResource(TradeResourceType.Stone, 40);
            _ledger.AddTradeResource(TradeResourceType.Clay, 25);
            var flight = _presenter.StartFlight(TradeResourceType.Clay, 25);
            _ledger.SpendTradeResource(TradeResourceType.Clay, 20);

            Assert.AreEqual(0, _presenter.GetStock(TradeResourceType.Clay));
            Assert.AreEqual(40, _presenter.GetTotal(HeaderItem.TradeResources), "The missing clay is not taken out of the stone.");

            LandAll(flight);
            Assert.AreEqual(5, _presenter.GetStock(TradeResourceType.Clay));
            Assert.AreEqual(45, _presenter.GetTotal(HeaderItem.TradeResources));
        }

        [Test]
        public void TheTradeTooltip_AgreesWithTheItem_WhileAResourceIsInTheAir()
        {
            _ledger.AddTradeResource(TradeResourceType.Stone, 40);
            _ledger.AddTradeResource(TradeResourceType.Clay, 100);
            _presenter.StartFlight(TradeResourceType.Clay, 60);

            var tooltip = _presenter.GetTooltip(HeaderItem.TradeResources);
            var clay    = tooltip.Rows[(int)TradeResourceType.Clay];

            Assert.AreEqual("80 / 600", tooltip.Total);
            Assert.AreEqual("40 / 100", clay.Value);
            Assert.IsFalse(clay.IsFull, "It is full only once everything has landed.");
        }

        [Test]
        public void FlyingPoints_AreShownWithTheFirstLanding_AllAtOnce()
        {
            _ledger.AddCharacteristicPoints(CharacteristicType.Army, 40);
            var flight = GainPoints(30);

            AssertShown(level: 1, points: 40);
            _presenter.LandNext(flight);
            AssertShown(level: 1, points: 70);

            LandAll(flight);
            AssertShown(level: 1, points: 70);
        }

        /// <summary>Levels 1, 2 and 3 need 100, 140 and 180 points, so 300 points from 40 end 100 into level 3.</summary>
        [Test]
        public void FlyingPointsThatCrossLevels_ShowTheLevelBefore_AndAnnounceTheNewOneOnce()
        {
            _ledger.AddCharacteristicPoints(CharacteristicType.Army, 40);
            var landed = new List<CharacteristicType>();
            _presenter.LevelLanded += landed.Add;

            var flight = GainPoints(300);

            AssertShown(level: 1, points: 40);
            Assert.AreEqual(6, _presenter.GetTotal(HeaderItem.Characteristics));
            Assert.AreEqual("1", _presenter.GetTooltip(HeaderItem.Characteristics).Rows[(int)CharacteristicType.Army].Value);
            Assert.IsEmpty(landed);

            LandAll(flight);

            AssertShown(level: 3, points: 100);
            Assert.AreEqual(8, _presenter.GetTotal(HeaderItem.Characteristics));
            CollectionAssert.AreEqual(new[] { CharacteristicType.Army }, landed);
        }

        [Test]
        public void TwoFlightsToOneCharacteristic_EachShowTheirOwnPoints()
        {
            var first  = GainPoints(60);
            var second = GainPoints(60);   // 120: level 2, 20 into it
            AssertShown(level: 1, points: 0);

            LandAll(first);
            AssertShown(level: 1, points: 60);

            LandAll(second);
            AssertShown(level: 2, points: 20);
        }

        /// <summary>The loss is bigger than what was there before the gain, so subtracting would go below the level floor.</summary>
        [Test]
        public void ALossWhilePointsFly_NeverShowsALowerLevel_AndEndsRight()
        {
            _ledger.AddCharacteristicPoints(CharacteristicType.Army, 110);   // level 2, 10 into it
            var flight = GainPoints(30);
            Assert.AreEqual(35, _ledger.ReduceCharacteristicPoints(CharacteristicType.Army, 35));

            AssertShown(level: 2, points: 10);
            LandAll(flight);
            AssertShown(level: 2, points: 5);
        }

        [Test]
        public void ALoss_IsWrittenWithAMinusSign()
        {
            Assert.AreEqual("\u221212", _presenter.LossText(12));
            Assert.AreEqual("+30", _presenter.GainText(30));
        }

        // ── Tooltips ──────────────────────────────────────────────────────────────

        [Test]
        public void TheCharacteristicsTooltip_ListsEveryCharacteristic_WithItsLevelAndProgress()
        {
            int required = _ledger.PointsRequiredForLevel(2);
            _ledger.AddCharacteristicPoints(CharacteristicType.Army, _ledger.PointsRequiredForLevel(1) + required / 2);

            var tooltip = _presenter.GetTooltip(HeaderItem.Characteristics);

            Assert.AreEqual(Text(ResourceHeaderUIText.Characteristics), tooltip.Title);
            Assert.AreEqual(Text(ResourceHeaderUIText.TotalLevel) + "(7)", tooltip.Total);
            CollectionAssert.AreEqual(
                Enum.GetValues(typeof(CharacteristicType)).Cast<CharacteristicType>()
                    .Select(t => CharacteristicDefinition.StringTable + ":" + CharacteristicDefinition.BuildNameKey(t)),
                tooltip.Rows.Select(r => r.Name));

            var army = tooltip.Rows[(int)CharacteristicType.Army];
            Assert.AreEqual("2", army.Value);
            Assert.AreEqual((float)(required / 2) / required, army.Fill, 1e-6f);
            Assert.IsFalse(army.IsFull);

            Assert.AreEqual("1", tooltip.Rows[(int)CharacteristicType.Medicine].Value);
            Assert.AreEqual(0f, tooltip.Rows[(int)CharacteristicType.Medicine].Fill);
        }

        [Test]
        public void TheTradeTooltip_ListsEveryResource_WithItsStockAndCapacity()
        {
            _ledger.SetWarehouseCapacity(TradeResourceType.Stone, 12_000);
            _ledger.AddTradeResource(TradeResourceType.Stone, 3_000);

            var tooltip = _presenter.GetTooltip(HeaderItem.TradeResources);

            Assert.AreEqual(Text(ResourceHeaderUIText.TradeResources), tooltip.Title);
            Assert.AreEqual("3,000 / 12,500", tooltip.Total, "One warehouse of 12,000 and five of 100, in full.");
            CollectionAssert.AreEqual(
                Enum.GetValues(typeof(TradeResourceType)).Cast<TradeResourceType>()
                    .Select(t => TradeResourceDefinition.StringTable + ":" + TradeResourceDefinition.BuildNameKey(t)),
                tooltip.Rows.Select(r => r.Name));

            var stone = tooltip.Rows[(int)TradeResourceType.Stone];
            Assert.AreEqual("3,000 / 12,000", stone.Value);
            Assert.AreEqual(0.25f, stone.Fill, 1e-6f);
            Assert.IsFalse(stone.IsFull);
        }

        [Test]
        public void TheTradeTooltip_SaysWhenAWarehouseIsFull()
        {
            _ledger.AddTradeResource(TradeResourceType.Wood, 100);

            var wood = _presenter.GetTooltip(HeaderItem.TradeResources).Rows[(int)TradeResourceType.Wood];

            Assert.IsTrue(wood.IsFull);
            Assert.AreEqual(1f, wood.Fill);
            Assert.AreEqual(Text(ResourceHeaderUIText.StockFull) + "(100,100)", wood.Value);
        }

        [Test]
        public void TheGoldTooltip_ShowsTheExactBalance_AndTheIncome()
        {
            _ledger.AddGold(1_234_567);
            _ledger.SetGoldPerHour(12_345);

            var tooltip = _presenter.GetTooltip(HeaderItem.Gold);

            Assert.AreEqual(Text(ResourceHeaderUIText.Gold), tooltip.Title);
            Assert.AreEqual("1,234,567", tooltip.Total);
            Assert.AreEqual(Text(ResourceHeaderUIText.GoldPerHour) + "(12.3K)", tooltip.Income);
            Assert.AreEqual(Text(ResourceHeaderUIText.GoldHint), tooltip.Hint);
            Assert.IsEmpty(tooltip.Rows);
        }

        [Test]
        public void TheCrystalsTooltip_ShowsTheExactBalance_AndNoIncome()
        {
            _ledger.AddCrystals(12_345);

            var tooltip = _presenter.GetTooltip(HeaderItem.Crystals);

            Assert.AreEqual(Text(ResourceHeaderUIText.Crystals), tooltip.Title);
            Assert.AreEqual("12,345", tooltip.Total);
            Assert.AreEqual(Text(ResourceHeaderUIText.CrystalsHint), tooltip.Hint);
            Assert.IsNull(tooltip.Income);
            Assert.IsEmpty(tooltip.Rows);
        }

        // ── Which tooltip is open ─────────────────────────────────────────────────

        [Test]
        public void ATap_OpensTheTooltip_AndASecondTapClosesIt()
        {
            Assert.IsNull(_presenter.OpenItem);

            _presenter.TapItem(HeaderItem.Gold);
            Assert.AreEqual(HeaderItem.Gold, _presenter.OpenItem);
            CollectionAssert.AreEqual(new[] { "sfx_ui_tooltip_open" }, _audio.PlayedSfxIds);

            _presenter.TapItem(HeaderItem.Gold);
            Assert.IsNull(_presenter.OpenItem);
            CollectionAssert.AreEqual(new[] { "sfx_ui_tooltip_open", "sfx_ui_tooltip_close" }, _audio.PlayedSfxIds);
        }

        [Test]
        public void ATapOnAnotherItem_SwitchesToIt()
        {
            _presenter.TapItem(HeaderItem.Characteristics);
            _presenter.TapItem(HeaderItem.Crystals);

            Assert.AreEqual(HeaderItem.Crystals, _presenter.OpenItem);
            CollectionAssert.AreEqual(new[] { "sfx_ui_tooltip_open", "sfx_ui_tooltip_open" }, _audio.PlayedSfxIds,
                                      "A switch sounds like opening; nothing closes.");
        }

        [Test]
        public void CloseTooltip_ClosesTheOpenOne_AndIsSilentWhenNoneIs()
        {
            _presenter.CloseTooltip();
            Assert.IsEmpty(_audio.PlayedSfxIds, "The header asks for this every frame a popup is open.");

            _presenter.TapItem(HeaderItem.TradeResources);
            _presenter.CloseTooltip();

            Assert.IsNull(_presenter.OpenItem);
            CollectionAssert.AreEqual(new[] { "sfx_ui_tooltip_open", "sfx_ui_tooltip_close" }, _audio.PlayedSfxIds);
        }

        // ── Text ──────────────────────────────────────────────────────────────────

        [Test]
        public void Amount_IsAbbreviated_AndFollowsTheLanguage()
        {
            Assert.AreEqual("9,999", _presenter.Amount(9_999));
            Assert.AreEqual("12.3K", _presenter.Amount(12_345));

            int changes = 0;
            _presenter.TextsChanged += () => changes++;
            UseSuffixes("{0} тис.", "{0} млн", "{0} млрд", "{0} трлн");
            _localization.RaiseLocaleChanged();

            Assert.AreEqual(1, changes);
            Assert.AreEqual("12.3 тис.", _presenter.Amount(12_345));
        }

        [Test]
        public void Amount_ResolvesTheSuffixesOnce_NotPerNumber()
        {
            _presenter.Amount(12_345);
            int resolved = _localization.Requested.Count;

            for (int i = 0; i < 10; i++) _presenter.Amount(12_345 + i * 1_000);

            Assert.AreEqual(resolved, _localization.Requested.Count);
        }

        [Test]
        public void Dispose_StopsFollowingTheLanguage()
        {
            int changes = 0;
            _presenter.TextsChanged += () => changes++;

            _presenter.Dispose();
            _localization.RaiseLocaleChanged();

            Assert.AreEqual(0, changes);
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        private ResourceFlight Receive(long gold)
        {
            _ledger.AddGold(gold);
            return _presenter.StartFlight(HeaderItem.Gold, gold);
        }

        private ResourceFlight GainPoints(int points)
        {
            _ledger.AddCharacteristicPoints(CharacteristicType.Army, points);
            return _presenter.StartFlight(CharacteristicType.Army, points);
        }

        private void AssertShown(int level, int points)
        {
            var shown = _presenter.GetCharacteristic(CharacteristicType.Army);
            Assert.AreEqual(level, shown.Level);
            Assert.AreEqual(points, shown.Points);
        }

        private void LandAll(ResourceFlight flight)
        {
            while (!flight.IsOver) _presenter.LandNext(flight);
        }

        private static string Text(string key) => ResourceHeaderUIText.StringTable + ":" + key;

        private void UseSuffixes(params string[] formats)
        {
            for (int i = 0; i < NumberSuffixes.AllKeys.Length; i++)
                _localization.Overrides[NumberSuffixes.StringTable + ":" + NumberSuffixes.AllKeys[i]] = formats[i];
        }
    }
}
