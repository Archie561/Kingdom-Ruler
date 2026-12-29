# Cities module — architecture

> Implements **GDD.md §9 — Cities**, the Kingdom screen. The GDD says *what* the mechanic does; this document says
> *how it is built* and which decisions must survive future changes. Project-wide rules live in `ARCHITECTURE.md`.

---

## 1. The mechanic in one paragraph

The map is a column of regions, and the player swipes through them one at a time. Each region has 5 to 7 building spots
and three times as many cities, in three tiers. Any city can go on any empty spot of its region, once. It costs gold,
trade resources and characteristic levels, and whatever is missing can be bought with crystals, one line at a time. A
standing city adds **population** to its region and has given **XP** to the kingdom. At 50% population a region opens the
next one for good; 100% is a perfect region. A city can be demolished for nothing: its population goes, its XP stays.

---

## 2. Structure

```
Modules/Cities/
  Scripts/                              assembly KingdomRuler.Modules.Cities
    Data/
      CityDefinition.cs, CityTier.cs    one city: id, tier, pictures, population, XP, cost
      RegionDefinition.cs               one region: id, background, spot positions, its cities, its bonus
      CitiesConfig.cs                   the regions in map order, and the percentage that opens the next
    Model/                              the mechanic — plain C#
      CitiesManager.cs                  every transaction, unlocking, and lining a loaded save up with the content
      RegionPopulation.cs               a region's highest population, and a percentage of it
      RegionBonus.cs                    the size of a region's bonus at a percentage
      BuildResult.cs                    what one build led to
    UI/
      CitiesPresenter.cs                model ↔ view; which region is shown; the way from a spot to a city; feel hooks
      KingdomScreenView.cs              the screen root: panel, plate, counting numbers
      KingdomViewData.cs, CitiesUIText.cs
      Map/  Region/  BuildingSpot/      the map, one region on it, one spot
      RegionDots/                       the column of dots
      CityList/  CityPopup/             the two popups
      CityPortrait/  CostLine/          parts both popups share
      Announcement/                     the banner for the big moments
  ScriptableObjects/
    Config/CitiesConfig.asset
    Regions/                            one asset per region
    Cities/<Region>/                    one asset per city
  Prefabs/                              KingdomScreen, Region, BuildingSpot, CityListPopup, CityRow, CityPopup,
                                        Requirement, CityPortrait, CostLine
  Localization/                         CitiesUITable (the screen), CitiesTable (names and descriptions, by id)
  Images/                               placeholders, drawn by script
```

**Dependencies point one way:** `UI → Model → Data`, and everything may use `Systems/` and `Shared/`.

```
 UI      KingdomScreenView ──► CitiesPresenter ──► CitiesManager,
         ├─ MapView ─► RegionView ×2                PopupSystem, IAudioService, IHapticService,
         │             └─ BuildingSpotView          ILocalizationService, the two registries
         ├─ RegionDotsView, AnnouncementView
         └─ CityListPopup, CityPopup ──► ResourceHeaderView (what was bought flies)
                                                    │
 Model   CitiesManager ──► RegionPopulation,        │
            │              RegionBonus              │
            ├──► KingdomLedger (writes), IClock ◄───┘
            └──► ActiveBonuses (reports)
 Data    CitiesConfig ──► RegionDefinition ──► CityDefinition ──► ResourceCost (Ledger)
```

**What is not here.** The standing cities, the furthest region and the XP are the Ledger's (`KingdomState`), because
Random Occurrences reads them. So are the cost type (`ResourceCost`), paying it, and every crystal price
(`ARCHITECTURE.md` §4.3). What a bonus does is not here either: Cities reports its size to `ActiveBonuses`, and the
module it helps reads it there (`ARCHITECTURE.md` §4.9).

**Registration.** The composition root registers `CitiesConfig`, `CitiesManager` and `CitiesPresenter`, nothing else.

---

## 3. Classes

### Model

| Class | Responsibility |
|---|---|
| `CitiesManager` | The mechanic's entry point and **the only class in the module that touches the Ledger or the clock**. It keeps no state. Building, demolishing and the three purchases, each with its price and its check beside it; population, percentages, unlocking; reporting the region bonuses (§4.11); `ReconcileLoadedKingdom` (§4.5). |
| `RegionPopulation` | `Highest(region)`: the population of all its expensive cities, never typed in. `Percent`: rounded **down**, so 100 is only ever a perfect region. |
| `RegionBonus` | `At(region, percent)`: that share of the growing part, and at 100 the perfect part on top. In whole hundredths of a percent. |
| `BuildResult` | Whether something was built, and whether it raised the kingdom level, opened a region or made this one perfect. |

### UI

| Class | Responsibility |
|---|---|
| `CitiesPresenter` | Turns the kingdom into localized view data; remembers the region on screen and words its bonus; runs the popups; owns sound and haptics. Raises `StateChanged`, `CityBuilt(spot)`, `CityDemolished(spot, picture)` and `Announced`. |
| `KingdomScreenView` | The screen root. Redraws on `StateChanged`, and lets the numbers count after a build or a demolish. |
| `MapView` | The swipe, with two `RegionView`s for any number of regions (§4.2). |
| `RegionView` | One region: background, fog while it is locked, spots. One prefab draws any region. |
| `BuildingSpotView` | One spot: a button of 200 × 200, the city or the plus, and a city rising or sinking. |
| `RegionDotsView` | Where on the map the player is. Not a control. |
| `CityListPopup`, `CityRowView` | The region's cities. The choice is a city, by its place in the list. |
| `CityPopup`, `RequirementView` | One city: before it is built with its cost and Build, once it stands with Demolish. The choice is an action, and for a purchase the `CostItem` meant. |
| `CityPortraitView`, `CostLineView` | A city's picture with its tier; one line of a cost. |
| `AnnouncementView` | The banners, one after another. |

---

## 4. Rules that must hold

### 4.1 Pushed, not polled
Unlike a storage or a warehouse, nothing on this screen changes by itself, so it is redrawn only on an event and costs
nothing while idle. The city window is the exception: it is re-read while open, because warehouses keep filling.

### 4.2 Two regions, stacked by their pictures
- `MapView` shows one region and the neighbour the drag uncovers. They change places when a swipe is committed, and the
  neighbour is switched off at rest.
- Regions are **a picture's height apart, not a screen's**. The art is 2400 units high and higher than most screens, so
  regions one screen apart would overlap.
- The region changes the moment the finger lets go. The map only catches up.
- An invisible image on the map takes the drags. A drag that starts on a spot bubbles up to the map, and the EventSystem
  then does not count it as a tap.

### 4.3 Only the player moves the map
`CitiesPresenter` settles the region on screen at the **first read**, not in its constructor: it is created before the
save is loaded. After that only a swipe changes it. It is not saved.

### 4.4 The price shown is the price charged
Every purchase and every build reads its cost again at that moment, after settling warehouse regeneration. Crystals never
buy more units than the warehouse holds; such a line has no price and says why. Building takes the whole cost or nothing.

### 4.5 A loaded save is lined up with the content
`ReconcileLoadedKingdom` removes a city that no longer exists, moved to another region or lost its spot, with a warning;
its XP stays. It also opens every region the population has earned, so a lowered threshold reaches existing saves. **With
no regions at all it does nothing**: that can only be a missing config, and cleaning up would empty the kingdom for good.

### 4.6 Ids and places are save keys
`CityId`, `RegionId` and a spot's **place in `SpotPositions`** are saved. Never rename an id, and add new spots at the end.

### 4.7 Order on the assets is order on screen
Regions follow `CitiesConfig`, and cities follow their region's list. The list must be cheapest first; a content test
checks it.

### 4.8 Animations end in the truth
After a build or a demolish everything is drawn as it is, then the animation starts from what was there. A redraw, a
swipe or a tab switch ends it, and the last frame draws the exact numbers. The level and its progress are one number
(3.25), so a gain across levels is one count.

### 4.9 A moment is heard when it is seen
`Announced` carries no sound. `AnnouncementView` raises `Shown` when a banner appears, and only then does the presenter
play its sound, and the haptic for a new level.

### 4.10 Where a spot may be
From −430 to 390 across and from −460 to 480 up and down from the middle of the art, and 240 apart: clear of the header, the
kingdom panel, the dots, the plate, the waiting letter above it on the right and the tabs on every screen shape (`ARCHITECTURE.md` §4.8). A content test checks it.

### 4.11 The region bonuses are reported last
- `CitiesManager` reports every region's bonus after a build, after a demolish and at the end of
  `ReconcileLoadedKingdom`: once the cities stand as they will and the regions are unlocked, because subscribers run
  inside that call.
- The bonus follows the percentage the plate shows, so both change together. The plate asks
  `CitiesPresenter.RegionBonusText` for the percentage it is drawing at that moment, so after a build the bonus counts up
  with it and jumps when the count reaches 100.
- A new game reports nothing. No city stands, and every bonus starts at 0.
- On load this happens **before Economy loads**, because Economy settles the time away inside its own load
  (`GameStateCoordinator`).

---

## 5. Flow: from an empty spot to a city

```
BuildingSpotView.Pressed ─► RegionView ─► MapView.SpotPressed ─► CitiesPresenter.OpenSpot(spot)
  a city stands there ─► CityPopup ─► Demolish ─► ConfirmPopup ─► Demolish(spot) ─► CityDemolished
  empty ─► CityListPopup (stays open underneath)
             └─ a city ─► CityPopup, re-read while open
                  ├─ a price ─► ConfirmPopup ─► BuyMissing ─► PlayBought: it flies to the header
                  └─ Build ─► CitiesManager.TryBuild ─► CityBuilt ─► Announced ×0–3; both popups close
```

There is no confirmation after Build: the window with the full cost is the confirmation (GDD §9).

---

## 6. Feel

| Moment | Animation | Sound | Haptic |
|---|---|---|---|
| Another region | the map snaps | `sfx_cities_region_change` | — |
| A purchase | gold and resources fly to the header | `sfx_cities_buy_missing` | light |
| A city is built | it rises, the numbers count up | `sfx_cities_build` | light |
| A city is demolished | it sinks, the plus appears, the numbers count down | `sfx_cities_demolish` | — |
| A new kingdom level | the badge swells, a banner | `sfx_cities_kingdom_level` | light |
| A region opens | a banner, its dot pulses | `sfx_cities_region_unlocked` | — |
| A perfect region | a banner, the medal swells | `sfx_cities_region_perfect` | — |
| Something is refused after all | — | `sfx_cities_refused` | — |

Bought characteristic levels do not fly: they are not points on their way.

---

## 7. How to extend

**Add a city** — a `CityDefinition` in its region's folder, an entry in the region's list at the right price, and
`{CityId}.name` and `.description` in `CitiesTable`. A region needs exactly as many cities of each tier as it has spots.

**Add a region** — a `RegionDefinition` with its background and spots, its cities, `{RegionId}.name`, and an entry at the
end of `CitiesConfig`, and its bonus: the kind, the growing part and the perfect part, in hundredths of a percent (400 is 4%).
No prefab and no code. The art is 2400 units high and at least 1680 wide.

**Change costs** — edit the assets, run the content tests, and measure the pace with the simulation (results in
`docs/plans/cities-plan.md`, step 11). Keep resource amounts just inside a warehouse size: 100, 150, 220, 340, 510, 760,
1,140, 1,710, 2,560, 3,840.

**Ask for more than six things** — `CityRowView.CostLineCount`, and the slots on `CityRow` and `CityPopup`.

**Add a kind of bonus** — `ARCHITECTURE.md` §4.9. The plate shows any kind by its name in `SharedTable`, at most about 25
letters long.

**The waiting letter and the Settings button** are placed on `KingdomScreen` by their own systems (`ARCHITECTURE.md` §4.6).
The letter is in the corner above the plate on the right, which spots keep clear (§4.10); the Settings button will be in
the top right corner.

---

## 8. Tests

`Assets/Tests/EditMode/Modules/Cities/`

| File | Covers |
|---|---|
| `CitiesManagerTests` | building, all or nothing; demolishing; population and unlocking; the three purchases at the quoted price; the warehouse limit; the region bonuses (§4.11); every case of §4.5 |
| `CitiesPresenterTests` | the kingdom's numbers; every kind of region; moving to both ends; the region staying after an unlock and a demolish; the list and the window; buying line by line; building; the banners and their sounds; demolishing; the bonus of an open, a perfect and a locked region; the language |
| `RegionPopulationTests` | the percentage and its rounding |
| `RegionBonusTests` | the growing part, the jump at 100%, rounding |
| `CitiesContentTests` | the real assets: ids, texts, tiers, order and prices, any full region opening the next, payable costs, places of the spots, art size, a bonus on every region |

`KingdomStateTests`, `KingdomLevelCurveTests` and the cost tests are the Ledger's, and `ActiveBonusesTests` belongs to
`Systems/Bonuses`.

**What EditMode cannot cover:** the popup loops, and everything MonoBehaviour and DOTween. **Play mode**, always from
`Bootstrap`, with touches sent through the Input System, verified:
- a new game: the first city without crystals, then bought line by line, built, and still there after a restart;
- every swipe: long, short, flick, sideways, from a spot, past both ends, a second one before the first has settled, and
  a second finger, which is ignored; the regions never overlap or leave a gap;
- the list, the window with three and with six lines, too few crystals, a warehouse that is too small, resources arriving
  while the window is open, and a question that closes by itself when its warehouse fills up;
- demolishing and cancelling it; all three banners from one build; a tab switch and a swipe during every animation;
- every screen of the game in all five shapes of `CLAUDE.md` §8 and in both languages, with no text cut off.

---

## 9. Known gaps

| Gap | Note |
|---|---|
| **Gold costs less here than in Economy** | Bigger amounts cost less per coin (`GDD.md` §12). This window sells all the missing gold at once, Economy one unit at a time, and bought gold is free to spend anywhere. So gold bought here is about 30% cheaper than the same businesses bought one by one. **To be settled: gold must cost the same everywhere** (`docs/plans/roadmap.md`, "To settle"). |
| Placeholder content and art | Two regions of the finished game, names and costs that will be tuned, pictures drawn by a script. Cities of one tier share theirs. |
| No icons for resources and characteristics | The cost names them instead. An icon set in their registries appears by itself; that layout has not been seen yet. |
| Sounds and haptics are stubs | As everywhere, until stage 6. |
| Not run on a phone | The feel of the swipe distances and speeds is still open. They are fields on `MapView`. |
| Decimal separator follows the device | As in `docs/modules/Economy.md` §9. |
