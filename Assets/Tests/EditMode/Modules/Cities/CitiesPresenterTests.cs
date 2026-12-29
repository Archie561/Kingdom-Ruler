using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using KingdomRuler.Modules.Cities;
using KingdomRuler.Modules.Cities.UI;
using KingdomRuler.Shared.Text;
using KingdomRuler.Systems.Bonuses;
using KingdomRuler.Systems.Events;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Systems.Popups;
using KingdomRuler.Tests.EditMode.Systems;

namespace KingdomRuler.Tests.EditMode.Modules.Cities
{
    /// <summary>
    /// What the Kingdom screen shows. The valley has two spots; two cheap cities open the mountains, and a keep there
    /// opens the islands.
    /// </summary>
    [TestFixture]
    public sealed class CitiesPresenterTests
    {
        private readonly List<Object> _assets = new();

        private KingdomLedger           _ledger;
        private CitiesManager           _manager;
        private FakeAudioService        _audio;
        private FakeHapticService       _haptics;
        private FakeLocalizationService _localization;
        private PopupSystem             _popups;
        private CitiesPresenter         _presenter;
        private CultureInfo             _culture;

        private RegionDefinition _valley, _mountains, _islands, _forest;
        private CityDefinition   _mill, _harbour, _palace, _abbey, _keep, _port, _lodge;

        [SetUp]
        public void SetUp()
        {
            // Numbers are formatted in the current culture; pin it so "12.3K" reads the same on every machine.
            _culture = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");

            _mill    = City("mill",    CityTier.Cheap,     6_000);
            _harbour = City("harbour", CityTier.Cheap,     6_000);
            _palace  = City("palace",  CityTier.Expensive, 10_000);
            _abbey   = City("abbey",   CityTier.Expensive, 10_000);
            _keep    = City("keep",    CityTier.Expensive, 5_000);

            _port    = City("port",    CityTier.Expensive, 5_000);
            _lodge   = City("lodge",   CityTier.Expensive, 5_000);

            _valley    = Region("valley",    new[] { new Vector2(-100, 200), new Vector2(150, -50) }, _mill, _harbour, _palace, _abbey);
            _mountains = Region("mountains", new[] { new Vector2(0, 0) }, _keep);
            _islands   = Region("islands",   new[] { new Vector2(0, 0) }, _port);
            _forest    = Region("forest",    new[] { new Vector2(0, 0) }, _lodge);

            _ledger       = new KingdomLedger(new EventBus());
            _audio        = new FakeAudioService();
            _haptics      = new FakeHapticService();
            _localization = new FakeLocalizationService();
            _localization.Overrides[NumberSuffixes.StringTable + ":" + NumberSuffixes.ThousandKey] = "{0}K";

            var popupHost = new GameObject("popups");
            _assets.Add(popupHost);
            _popups = popupHost.AddComponent<PopupSystem>();

            CreatePresenter(_valley, _mountains, _islands, _forest);
        }

        [TearDown]
        public void TearDown()
        {
            _presenter.Dispose();
            foreach (var asset in _assets) Object.DestroyImmediate(asset);
            _assets.Clear();
            CultureInfo.CurrentCulture = _culture;
        }

        [Test]
        public void GetKingdom_ShowsTheLevelItsProgress_AndEveryone()
        {
            Build(_valley, 0, _mill, xp: 160);   // level 2 takes 100, and the next one 120
            Build(_mountains, 0, _keep, xp: 0);

            var kingdom = _presenter.GetKingdom();

            Assert.AreEqual(2.5, kingdom.LevelProgress, 1e-9, "Level 2, half way to the next.");
            Assert.AreEqual(11_000, kingdom.Population, "6,000 in one region and 5,000 in the other.");
            Assert.AreEqual("11K", _presenter.Amount(kingdom.Population));
        }

        [Test]
        public void TheRegion_ShowsItsSpots_WithTheCityThatStandsThere()
        {
            Build(_valley, 1, _mill);

            var region = Shown();

            Assert.AreEqual(Content("valley.name"), region.Name);
            Assert.AreEqual(30, region.Percent);
            Assert.AreEqual(2, region.Spots.Count);
            Assert.IsFalse(region.Spots[0].HasCity);
            Assert.IsNull(region.Spots[0].CityIcon);
            Assert.AreEqual(new Vector2(-100, 200), region.Spots[0].Position);
            Assert.IsTrue(region.Spots[1].HasCity);
            Assert.AreSame(_mill.MapIcon, region.Spots[1].CityIcon);
        }

        /// <summary>A city without a picture still takes its spot; it must not look empty.</summary>
        [Test]
        public void ACityWithoutAnIcon_StillTakesItsSpot()
        {
            _mill.MapIcon = null;
            Build(_valley, 0, _mill);

            Assert.IsTrue(Shown().Spots[0].HasCity);
        }

        // ── The goal under the bar ────────────────────────────────────────────────

        [Test]
        public void WhileTheNextRegionIsLocked_TheGoalIsToOpenIt_AndTheBarIsMarked()
        {
            var region = Shown();

            Assert.AreEqual(Text(CitiesUIText.NextRegion) + "(" + Content("mountains.name") + ",50)", region.GoalText);
            Assert.AreEqual(50, region.MarkPercent);
        }

        [Test]
        public void InTheLastRegion_TheGoalIsPerfection_ThenItIsReached()
        {
            CreatePresenter(_valley);
            Build(_valley, 0, _palace);

            Assert.AreEqual(Text(CitiesUIText.PerfectGoal), Shown().GoalText);
            Assert.AreEqual(0, Shown().MarkPercent, "Nothing is left to open.");

            Build(_valley, 1, _abbey);

            Assert.AreEqual(100, Shown().Percent);
            Assert.AreEqual(Text(CitiesUIText.Perfect), Shown().GoalText);
        }

        // ── Which region ──────────────────────────────────────────────────────────

        [Test]
        public void ANewLaunch_ShowsTheFurthestRegionUnlocked()
        {
            Assert.AreEqual(0, _presenter.ShownRegionIndex);

            _ledger.SetFurthestRegion("mountains");
            CreatePresenter(_valley, _mountains, _islands, _forest);

            Assert.AreEqual(1, _presenter.ShownRegionIndex);
            Assert.AreEqual(Content("mountains.name"), Shown().Name);
        }

        /// <summary>The presenter is created before the save is read, so it must not settle on a region by then.</summary>
        [Test]
        public void ASaveLoadedAfterThePresenterIsCreated_StillDecidesTheFirstRegion()
        {
            _ledger.SetFurthestRegion("mountains");

            Assert.AreEqual(Content("mountains.name"), Shown().Name);
        }

        [Test]
        public void TheMap_MovesOneRegionAtATime_ToBothEnds_AndNoFurther()
        {
            Assert.AreEqual(4, _presenter.RegionCount);
            Assert.IsNull(_presenter.GetRegion(-1), "Nothing is above the first region.");
            _presenter.Move(-1);
            Assert.AreEqual(0, _presenter.ShownRegionIndex);

            for (int expected = 1; expected <= 3; expected++)
            {
                _presenter.Move(1);
                Assert.AreEqual(expected, _presenter.ShownRegionIndex, "Locked regions can be visited too.");
            }

            Assert.IsNull(_presenter.GetRegion(1), "Nothing is below the last region.");
            _presenter.Move(1);
            Assert.AreEqual(3, _presenter.ShownRegionIndex);

            _presenter.Move(-1);
            Assert.AreEqual(2, _presenter.ShownRegionIndex);
        }

        [Test]
        public void TheNeighbours_AreTheRegionsBeforeAndAfterTheOneOnScreen()
        {
            _presenter.Move(1);

            Assert.AreEqual(Content("valley.name"),    _presenter.GetRegion(-1).Value.Name);
            Assert.AreEqual(Content("mountains.name"), Shown().Name);
            Assert.AreEqual(Content("islands.name"),   _presenter.GetRegion(1).Value.Name);
        }

        [Test]
        public void AMove_RedrawsTheScreen_WithASound_AndAMoveThatGoesNowhereDoesNeither()
        {
            int changes = 0;
            _presenter.StateChanged += () => changes++;

            _presenter.Move(-1);
            Assert.AreEqual(0, changes);
            CollectionAssert.IsEmpty(_audio.PlayedSfxIds);

            _presenter.Move(1);
            Assert.AreEqual(1, changes);
            CollectionAssert.AreEqual(new[] { "sfx_cities_region_change" }, _audio.PlayedSfxIds);
        }

        [Test]
        public void AnUnlock_AndADemolish_LeaveTheMapWhereThePlayerLeftIt()
        {
            Assert.AreEqual(Content("valley.name"), Shown().Name);

            Build(_valley, 0, _mill);
            Build(_valley, 1, _harbour);
            _ledger.SetFurthestRegion("mountains");
            Assert.AreEqual(Content("valley.name"), Shown().Name);
            Assert.IsFalse(_presenter.GetRegion(1).Value.IsLocked, "The new region is open, one swipe away.");

            Assert.IsTrue(_manager.TryDemolish(_mill));
            Assert.AreEqual(Content("valley.name"), Shown().Name);
            Assert.IsFalse(_presenter.GetRegion(1).Value.IsLocked, "An unlock is permanent.");
        }

        // ── The city list ─────────────────────────────────────────────────────────

        [Test]
        public void TheCityList_HoldsEveryCityOfTheRegionOnScreen_InItsOrder()
        {
            CollectionAssert.AreEqual(
                new[] { Content("mill.name"), Content("harbour.name"), Content("palace.name"), Content("abbey.name") },
                _presenter.GetCityList().Cities.Select(c => c.Name));

            _ledger.SetFurthestRegion("mountains");
            _presenter.Move(1);

            CollectionAssert.AreEqual(new[] { Content("keep.name") }, _presenter.GetCityList().Cities.Select(c => c.Name));
        }

        [Test]
        public void ACityInTheList_ShowsWhatItGives_AndItsTier()
        {
            _palace.Xp = 12_000;

            var palace = _presenter.GetCityList().Cities[2];

            Assert.AreEqual(CityTier.Expensive, palace.Tier);
            Assert.AreEqual("10K", palace.PopulationText);
            Assert.AreEqual(Text(CitiesUIText.CityXp) + "(12K)", palace.XpText);
        }

        [Test]
        public void ACityInTheList_ShowsItsWholeCost_GoldThenResourcesThenLevels()
        {
            _mill.Cost = new ResourceCost(15_000,
                new[] { new TradeResourceUnits(TradeResourceType.Wood, 45), new TradeResourceUnits(TradeResourceType.Clay, 1_900) },
                new[] { new RequiredLevel(CharacteristicType.Medicine, 3) });

            CollectionAssert.AreEqual(new[]
            {
                Text(CitiesUIText.CostGold)  + "(15K)",
                Text(CitiesUIText.CostUnits) + "(" + Shared(TradeResourceDefinition.BuildNameKey(TradeResourceType.Wood)) + ",45)",
                Text(CitiesUIText.CostUnits) + "(" + Shared(TradeResourceDefinition.BuildNameKey(TradeResourceType.Clay)) + ",1,900)",
                Text(CitiesUIText.CostLevel) + "(" + Shared(CharacteristicDefinition.BuildNameKey(CharacteristicType.Medicine)) + ",3)",
            }, _presenter.GetCityList().Cities[0].Cost.Select(l => l.Text));
        }

        [Test]
        public void AStandingCity_StaysInTheList_MarkedAsBuilt_UntilItIsDemolished()
        {
            Build(_valley, 0, _harbour);
            CollectionAssert.AreEqual(new[] { false, true, false, false }, _presenter.GetCityList().Cities.Select(c => c.IsBuilt));

            _manager.TryDemolish(_harbour);
            Assert.IsFalse(_presenter.GetCityList().Cities.Any(c => c.IsBuilt));
        }

        // ── The city window ───────────────────────────────────────────────────────

        [Test]
        public void TheCityWindow_DescribesTheCity()
        {
            var palace = _presenter.GetCity(2);

            Assert.AreEqual(Content("palace.name"), palace.Name);
            Assert.AreEqual(Content("palace.description"), palace.Description);
            Assert.AreEqual(CityTier.Expensive, palace.Tier);
            Assert.AreEqual("10K", palace.PopulationText);
        }

        [Test]
        public void TheCityWindow_SaysWhatIsMissing_LineByLine()
        {
            AskForEverything(_mill);
            _ledger.AddGold(40);
            _ledger.AddTradeResource(TradeResourceType.Wood, 30 - WoodAtStart);

            var mill = _presenter.GetCity(0);

            CollectionAssert.AreEqual(new[]
            {
                Text(CitiesUIText.Missing) + "(60)",
                null,
                Text(CitiesUIText.CurrentLevel) + "(1)",
            }, mill.Requirements.Select(r => r.MissingText));
            Assert.IsFalse(mill.CanBuild);
        }

        [Test]
        public void WithNothingMissing_TheCityCanBeBuilt()
        {
            AskForEverything(_mill);
            Afford();

            var mill = _presenter.GetCity(0);

            Assert.IsTrue(mill.Requirements.All(r => r.IsMet));
            Assert.IsTrue(mill.CanBuild);
        }

        /// <summary>The window is re-read several times a second and redrawn only when it differs.</summary>
        [Test]
        public void TheCityWindow_DiffersOnlyWhenSomethingOnItChanged()
        {
            AskForEverything(_mill);
            var before = _presenter.GetCity(0);
            Assert.AreEqual(before, _presenter.GetCity(0));

            _ledger.AddGold(1);
            Assert.AreNotEqual(before, _presenter.GetCity(0));
        }

        // ── Buying what is missing ────────────────────────────────────────────────

        [Test]
        public void EachMissingLine_HasItsOwnPrice_AndAMetOneHasNone()
        {
            AskForEverything(_mill);
            _ledger.AddGold(100);

            var lines = _presenter.GetCity(0).Requirements;

            Assert.IsNull(lines[0].PriceText, "The gold is there.");
            Assert.AreEqual(Price(_manager.MissingUnitsPrice(_mill, TradeResourceType.Wood)), lines[1].PriceText);
            Assert.AreEqual(Price(_manager.MissingLevelsPrice(_mill, CharacteristicType.Medicine)), lines[2].PriceText);
        }

        /// <summary>Crystals never buy more than a warehouse holds, so there is no price, only the reason.</summary>
        [Test]
        public void AWarehouseThatIsTooSmall_SaysSo_AndHasNoPrice()
        {
            int capacity = _manager.WarehouseCapacity(TradeResourceType.Wood);
            _mill.Cost = new ResourceCost(1, new[] { new TradeResourceUnits(TradeResourceType.Wood, capacity + 1) });

            var wood = _presenter.GetCity(0).Requirements[1];

            Assert.AreEqual(Text(CitiesUIText.WarehouseTooSmall) + "(" + capacity + ")", wood.MissingText);
            Assert.IsNull(wood.PriceText);
            Assert.IsFalse(wood.IsMet);

            _ledger.AddCrystals(1_000_000);
            Assert.AreEqual(0, _presenter.BuyMissing(0, new CostItem(TradeResourceType.Wood)));
            Assert.AreEqual(1_000_000, _ledger.Crystals);
        }

        [Test]
        public void BuyingEveryMissingLine_MakesTheCityBuildable_ForThePricesShown()
        {
            AskForEverything(_mill);
            _ledger.AddCrystals(100_000);
            var items = _presenter.GetCity(0).Requirements.Select(r => r.Item).ToList();
            var received = new List<long>();

            foreach (var item in items)
            {
                string shown  = _presenter.GetCity(0).Requirements.Single(r => r.Item.Equals(item)).PriceText;
                long   before = _ledger.Crystals;
                received.Add(_presenter.BuyMissing(0, item));
                Assert.AreEqual(shown, Price(before - _ledger.Crystals));
            }

            CollectionAssert.AreEqual(new long[] { 100, 30 - WoodAtNewGame, 1 }, received, "Gold, units and levels.");
            Assert.IsTrue(_presenter.GetCity(0).CanBuild);
            CollectionAssert.AreEqual(Enumerable.Repeat("sfx_cities_buy_missing", 3), _audio.PlayedSfxIds);
            Assert.AreEqual(3, _haptics.LightTriggerCount);
        }

        [Test]
        public void WithTooFewCrystals_NothingIsBought()
        {
            AskForEverything(_mill);

            Assert.AreEqual(0, _presenter.BuyMissing(0, CostItem.Gold));

            Assert.AreEqual(0, _ledger.Gold);
            CollectionAssert.AreEqual(new[] { "sfx_cities_refused" }, _audio.PlayedSfxIds);
            Assert.AreEqual(0, _haptics.LightTriggerCount);
        }

        // ── Building ──────────────────────────────────────────────────────────────

        [Test]
        public void Building_PutsTheCityOnItsSpot_AndIsHeardAndFelt()
        {
            AskForEverything(_mill);
            Afford();
            var builtOn = new List<int>();
            _presenter.CityBuilt += builtOn.Add;

            Assert.IsTrue(_presenter.Build(1, 0));

            CollectionAssert.AreEqual(new[] { 1 }, builtOn);
            Assert.AreSame(_mill, _manager.CityOn(_valley, 1));
            Assert.AreEqual(30, Shown().Percent);
            Assert.AreEqual(0, _ledger.Gold);
            CollectionAssert.AreEqual(new[] { "sfx_cities_build" }, _audio.PlayedSfxIds);
            Assert.AreEqual(1, _haptics.LightTriggerCount);
        }

        [Test]
        public void ARefusedBuild_ChangesNothing_AndOnlySoundsRefused()
        {
            AskForEverything(_mill);
            _presenter.CityBuilt += _ => Assert.Fail("Nothing was built.");

            Assert.IsFalse(_presenter.Build(0, 0));

            Assert.IsNull(_manager.CityOn(_valley, 0));
            CollectionAssert.AreEqual(new[] { "sfx_cities_refused" }, _audio.PlayedSfxIds);
            Assert.AreEqual(0, _haptics.LightTriggerCount);
        }

        // ── Moments to celebrate ──────────────────────────────────────────────────

        [Test]
        public void AnOrdinaryBuild_AnnouncesNothing()
        {
            CollectionAssert.IsEmpty(AnnouncedBy(() => _presenter.Build(0, 0)));
        }

        [Test]
        public void ABuildThatRaisesTheKingdomLevel_AnnouncesIt()
        {
            _mill.Xp = 100;

            CollectionAssert.AreEqual(new[] { Text(CitiesUIText.AnnounceLevel) + "(2)" },
                                      AnnouncedBy(() => _presenter.Build(0, 0)));
        }

        [Test]
        public void TheBuildThatOpensTheNextRegion_AnnouncesIt_Once()
        {
            Build(_valley, 0, _mill);

            CollectionAssert.AreEqual(new[] { Text(CitiesUIText.AnnounceUnlocked) + "(" + Content("mountains.name") + ")" },
                                      AnnouncedBy(() => _presenter.Build(1, 1)));
            Assert.AreEqual(1, _presenter.FurthestRegionIndex);

            _presenter.Demolish(1);
            CollectionAssert.IsEmpty(AnnouncedBy(() => _presenter.Build(1, 1)), "It is open already.");
        }

        /// <summary>One city can bring everything at once: the level comes first, the perfect region last.</summary>
        [Test]
        public void SeveralMoments_AreAnnouncedInOrder()
        {
            CreatePresenter(_mountains, _islands);
            _keep.Xp = 100;

            CollectionAssert.AreEqual(new[]
            {
                Text(CitiesUIText.AnnounceLevel)    + "(2)",
                Text(CitiesUIText.AnnounceUnlocked) + "(" + Content("islands.name") + ")",
                Text(CitiesUIText.AnnouncePerfect)  + "(" + Content("mountains.name") + ")",
            }, AnnouncedBy(() => _presenter.Build(0, 0)));
            Assert.IsTrue(Shown().IsPerfect);
        }

        /// <summary>The banners wait for each other, so their sounds must not play with the build.</summary>
        [Test]
        public void AMoment_IsHeardWhenItsBannerAppears_AndOnlyALevelIsFelt()
        {
            _mill.Xp = 100;
            AnnouncedBy(() => _presenter.Build(0, 0));
            CollectionAssert.AreEqual(new[] { "sfx_cities_build" }, _audio.PlayedSfxIds);
            _haptics.LightTriggerCount = 0;

            _presenter.PlayAnnounced(AnnouncementKind.RegionUnlocked);
            _presenter.PlayAnnounced(AnnouncementKind.RegionPerfect);
            Assert.AreEqual(0, _haptics.LightTriggerCount);

            _presenter.PlayAnnounced(AnnouncementKind.KingdomLevel);
            Assert.AreEqual(1, _haptics.LightTriggerCount);
            CollectionAssert.AreEqual(
                new[] { "sfx_cities_build", "sfx_cities_region_unlocked", "sfx_cities_region_perfect", "sfx_cities_kingdom_level" },
                _audio.PlayedSfxIds);
        }

        // ── A standing city ───────────────────────────────────────────────────────

        [Test]
        public void AStandingCity_HasAWindowWithoutACost()
        {
            Build(_valley, 1, _harbour);

            var harbour = _presenter.GetStandingCity(1);

            Assert.IsTrue(harbour.IsStanding);
            Assert.AreEqual(Content("harbour.name"), harbour.Name);
            Assert.AreEqual(Content("harbour.description"), harbour.Description);
            Assert.AreEqual("6,000", harbour.PopulationText);
            CollectionAssert.IsEmpty(harbour.Requirements);
            Assert.IsFalse(_presenter.GetCity(0).IsStanding);
        }

        [Test]
        public void Demolishing_FreesTheSpot_KeepsTheLevel_AndHandsOverThePictureForTheAnimation()
        {
            Build(_valley, 1, _harbour, xp: 100);
            var demolished = new List<(int, Sprite)>();
            _presenter.CityDemolished += (spot, city) => demolished.Add((spot, city));

            Assert.IsTrue(_presenter.Demolish(1));

            CollectionAssert.AreEqual(new[] { (1, _harbour.MapIcon) }, demolished);
            Assert.IsFalse(Shown().Spots[1].HasCity);
            Assert.AreEqual(0, Shown().Percent);
            Assert.AreEqual(2, _presenter.GetKingdom().LevelProgress);
            Assert.AreEqual(0, _presenter.GetKingdom().Population);
            CollectionAssert.AreEqual(new[] { "sfx_cities_demolish" }, _audio.PlayedSfxIds);
            Assert.AreEqual(0, _haptics.LightTriggerCount, "GDD §3 keeps haptics for other actions.");
        }

        [Test]
        public void AnEmptySpot_CannotBeDemolished()
        {
            _presenter.CityDemolished += (_, _) => Assert.Fail("Nothing stands there.");

            Assert.IsFalse(_presenter.Demolish(0));
            CollectionAssert.IsEmpty(_audio.PlayedSfxIds);
        }

        // ── The region's bonus ────────────────────────────────────────────────────

        [Test]
        public void TheBonus_IsShownForNow_AndForAPerfectRegion()
        {
            (_valley.GrowingBonus, _valley.PerfectBonus) = (400, 200);
            string income = BonusName(BonusType.EconomyIncome);

            Assert.AreEqual(Text(CitiesUIText.Bonus) + "(" + income + ",+0%,+6%)",   _presenter.RegionBonusText(0));
            Assert.AreEqual(Text(CitiesUIText.Bonus) + "(" + income + ",+1.2%,+6%)", _presenter.RegionBonusText(30));
            Assert.AreEqual(Text(CitiesUIText.Bonus) + "(" + income + ",+3.9%,+6%)", _presenter.RegionBonusText(99));
            Assert.AreEqual(Text(CitiesUIText.BonusPerfect) + "(" + income + ",+6%)", _presenter.RegionBonusText(100));
        }

        [Test]
        public void ALockedRegion_ShowsTheBonusItWillBring()
        {
            _mountains.BonusType = BonusType.TradeReceived;
            (_mountains.GrowingBonus, _mountains.PerfectBonus) = (200, 100);

            _presenter.Move(1);

            Assert.IsTrue(Shown().IsLocked);
            Assert.AreEqual(Text(CitiesUIText.BonusLocked) + "(" + BonusName(BonusType.TradeReceived) + ",+3%)", _presenter.RegionBonusText(0));
        }

        // ── Locked and open regions ───────────────────────────────────────────────

        [Test]
        public void ALockedRegion_ShowsWhatOpensIt_AndNoSpots()
        {
            _presenter.Move(1);
            var region = Shown();

            Assert.IsTrue(region.IsLocked);
            Assert.AreEqual(Content("mountains.name"), region.Name);
            Assert.AreEqual(Text(CitiesUIText.Locked) + "(" + Content("valley.name") + ",50)", region.GoalText);
            CollectionAssert.IsEmpty(region.Spots);
            Assert.AreEqual(0, region.MarkPercent);
        }

        [Test]
        public void ALockedRegionFurtherAway_NamesTheRegionRightBeforeIt()
        {
            _presenter.Move(1);
            _presenter.Move(1);

            Assert.IsTrue(Shown().IsLocked);
            Assert.AreEqual(Text(CitiesUIText.Locked) + "(" + Content("mountains.name") + ",50)", Shown().GoalText);
        }

        /// <summary>The next region is open already, so an earlier one has only its own 100% left.</summary>
        [Test]
        public void AnOpenRegionBeforeTheFurthest_HeadsForPerfection_WithoutAMark()
        {
            Build(_valley, 0, _palace);
            _ledger.SetFurthestRegion("mountains");
            Assert.AreEqual(50, Shown().MarkPercent, "The furthest region still has one to open.");

            _presenter.Move(-1);

            Assert.IsFalse(Shown().IsLocked);
            Assert.AreEqual(50, Shown().Percent);
            Assert.AreEqual(2, Shown().Spots.Count);
            Assert.AreEqual(0, Shown().MarkPercent);
            Assert.AreEqual(Text(CitiesUIText.PerfectGoal), Shown().GoalText);

            Build(_valley, 1, _abbey);
            Assert.AreEqual(Text(CitiesUIText.Perfect), Shown().GoalText);
        }

        [Test]
        public void WithNoRegionsAtAll_ThereIsNothingToShow_AndNothingFails()
        {
            CreatePresenter();

            Assert.AreEqual(0, _presenter.RegionCount);
            Assert.IsNull(_presenter.GetRegion(0));
            _presenter.Move(1);
            Assert.AreEqual(1, _presenter.GetKingdom().LevelProgress);
        }

        [Test]
        public void ALanguageChange_AsksTheScreenToReadAgain_UntilDisposed()
        {
            int changes = 0;
            _presenter.StateChanged += () => changes++;

            _presenter.Move(1);
            changes = 0;

            _localization.RaiseLocaleChanged();
            Assert.AreEqual(1, changes);
            Assert.AreEqual(1, _presenter.ShownRegionIndex, "The map stays where it was.");

            _presenter.Dispose();
            _localization.RaiseLocaleChanged();
            Assert.AreEqual(1, changes);
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        private RegionViewData Shown()
        {
            var region = _presenter.GetRegion(0);
            Assert.IsNotNull(region);
            return region.Value;
        }

        private static string Text(string key)    => CitiesUIText.StringTable + ":" + key;
        private static string Shared(string key)  => TradeResourceDefinition.StringTable + ":" + key;
        private static string BonusName(BonusType type) => BonusText.StringTable + ":" + BonusText.NameKey(type);
        private static string Content(string key) => CityDefinition.StringTable + ":" + key;

        private void CreatePresenter(params RegionDefinition[] regions)
        {
            _presenter?.Dispose();
            var config = ScriptableObject.CreateInstance<CitiesConfig>();
            config.Regions = regions;
            _assets.Add(config);

            _manager   = new CitiesManager(_ledger, new FakeClock(), new ActiveBonuses(), config);
            _presenter = new CitiesPresenter(_manager, _audio, _haptics, _localization, Asset<CharacteristicRegistry>(),
                                             Asset<TradeResourceRegistry>(), _popups);
        }

        /// <summary>The texts announced while <paramref name="build"/> runs. The gold for it is there.</summary>
        private List<string> AnnouncedBy(System.Func<bool> build)
        {
            _ledger.AddGold(100);
            var announced = new List<string>();
            void Remember(AnnouncementViewData data) => announced.Add(data.Text);

            _presenter.Announced += Remember;
            Assert.IsTrue(build());
            _presenter.Announced -= Remember;
            return announced;
        }

        private static string Price(long crystals) => crystals.ToString("N0");

        private static int WoodAtNewGame => new KingdomLedger(new EventBus()).GetTradeResource(TradeResourceType.Wood).Amount;

        private int WoodAtStart => _ledger.GetTradeResource(TradeResourceType.Wood).Amount;

        /// <summary>100 gold, 30 Wood and level 2 in Medicine.</summary>
        private static void AskForEverything(CityDefinition city) =>
            city.Cost = new ResourceCost(100, new[] { new TradeResourceUnits(TradeResourceType.Wood, 30) },
                                         new[] { new RequiredLevel(CharacteristicType.Medicine, 2) });

        /// <summary>Exactly what <see cref="AskForEverything"/> asks for.</summary>
        private void Afford()
        {
            _ledger.AddGold(100);
            _ledger.AddTradeResource(TradeResourceType.Wood, 30 - WoodAtStart);
            _ledger.AddCharacteristicPoints(CharacteristicType.Medicine,
                                            _ledger.PointsRemainingForNextLevel(CharacteristicType.Medicine));
        }

        private T Asset<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _assets.Add(asset);
            return asset;
        }

        /// <summary>Straight through the Ledger: what a city costs is not what these tests are about.</summary>
        private void Build(RegionDefinition region, int spot, CityDefinition city, long xp = 0) =>
            Assert.IsTrue(_ledger.AddCity(new StandingCity(city.CityId, region.RegionId, spot), xp));

        private CityDefinition City(string id, CityTier tier, int population)
        {
            var texture = new Texture2D(1, 1);
            var city    = ScriptableObject.CreateInstance<CityDefinition>();
            city.CityId     = id;
            city.Tier       = tier;
            city.Population = population;
            city.MapIcon    = Sprite.Create(texture, new Rect(0, 0, 1, 1), Vector2.zero);
            _assets.Add(city.MapIcon);
            _assets.Add(texture);
            _assets.Add(city);
            return city;
        }

        private RegionDefinition Region(string id, Vector2[] spots, params CityDefinition[] cities)
        {
            var region = ScriptableObject.CreateInstance<RegionDefinition>();
            region.RegionId      = id;
            region.SpotPositions = spots;
            region.Cities        = cities;
            _assets.Add(region);
            return region;
        }
    }
}
