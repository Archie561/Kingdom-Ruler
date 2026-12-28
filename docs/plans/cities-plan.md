# Cities — implementation plan

**Progress:** all 12 steps done. The module's reference is now `docs/modules/Cities.md`.

> Implements **GDD §9 — Cities**, stage 3 of `docs/plans/roadmap.md`. One step per prompt, and only when the
> user asks for it. A finished step is marked **✔** here with a detailed note of what was built and what turned
> out differently, the progress line is updated, and the step is committed on the branch `cities`. The pull
> request comes after the last step.
>
> Baseline: **762 EditMode tests**, all passing.

---

## 1. Summary

**Goal.** The Kingdom screen: a map of regions where the player spends everything the other three mechanics
produce. It is the reason to play them.

**In scope**
- The map: regions one above the other, a swipe between them, locked regions under fog.
- Building a city on an empty spot, and demolishing one.
- Buying what is missing with crystals, one type at a time.
- Region population, unlocking the next region, and the badge for 100%.
- Kingdom XP and level, and the total population.
- Two placeholder regions with all their cities, in both languages.
- The Kingdom tab becomes live, and the game opens on it.

**Out of scope**
- **Region bonuses.** Stage 4. The region header leaves room for the bonus but shows none.
- **The Random Occurrences button and the Settings button.** They come with their own stages. Their places on the
  screen are kept free.
- **A reward for each kingdom level**, and final art, names and balance of the whole game.

## 2. How it works

**Two numbers per city, for two different things.**

| | Population | XP |
|---|---|---|
| Belongs to | the city's region | the whole kingdom |
| Does | fills the region's percentage, which unlocks the next region | raises the kingdom level |
| After a demolish | goes away with the city | stays |

**What a city asks for, and how the player gets what is missing**

| Asked for | If the player has too little | With crystals |
|---|---|---|
| Gold | wait, or buy | exactly the missing gold, at Economy's price |
| A trade resource | wait, or buy | exactly the missing units, at Trade's price |
| A trade resource, more than its warehouse holds | upgrade that warehouse first | not for sale, as with warehouse pairs |
| A characteristic level | play Laws, or buy | the missing levels, at Laws' price |

- Each missing line has its own price, button and confirmation: Wood and Stone are two purchases. The order is free.
- All missing levels of a characteristic are one purchase, at the sum of the prices Laws would charge one by one.
  From level 5 to 8: 24 + 29 + 36 = 89 crystals.
- What was bought goes to the player's balance, so stopping halfway loses nothing.
- Building spends the gold and all trade resources at once, or nothing at all.

**From a tap to a city:** an empty spot → the region's city list → one city with its full cost → Build. That last
window is the confirmation the design asks for, so nothing else opens after it.

## 3. Structure

Cities is a **module** with the usual shape: `Data/`, `Model/`, `UI/`. What other mechanics will need goes into the
**Ledger**, because modules cannot call each other.

```
Systems/Ledger/Scripts/
  Kingdom/                  NEW 🟡  the cities standing now with their spots, the furthest unlocked region,
                                    kingdom XP, and the level formula. Only Cities writes; Occurrences will read
  Costs/                    NEW 🟡  one cost made of gold, trade resources and characteristic levels: what is
                                    missing, and paying it all or nothing. Decisions in Occurrences will use it
  Crystals/                 🟡      + the price of several characteristic levels
Systems/Save                🟡      + the kingdom section; save version 9 → 10, older saves still load
Systems/ResourceHeader              trade resources can fly to the header when the screen has no counter
Modules/Cities/
  Scripts/Data/                     CityDefinition, CityTier, RegionDefinition, CitiesConfig
  Scripts/Model/                    CitiesManager: every transaction, and unlocking;
                                    RegionPopulation: the percentage, pure
  Scripts/UI/                       CitiesPresenter, KingdomScreenView, CitiesUIText, and one folder each for
                                    the map, a region, a spot, the city list and the city window
  ScriptableObjects/                Config/, Regions/, Cities/ (one asset per city)
  Prefabs/  Images/  Localization/  CitiesUITable (screen), CitiesTable (names and descriptions)
```

**Decisions behind it**
- **A region always fits on one screen**, on every device, so the map moves by single swipes and the plate always
  describes the region in view.
- **Population is calculated, never stored.** It follows from the cities standing and their assets, so retuned
  numbers reach existing saves. XP is stored, because a rebuilt city grants it again.
- **The Ledger knows cities only by id.** Names, costs and population stay in the module's assets.
- **The mechanic does not know warehouse levels**, only how much a warehouse holds. So the message says "The
  warehouse holds 340, 500 needed", not which level is required.
- **Bought levels do not fly to the header.** Laws' buy-up does not either, and it would play the level-up sound twice.

No new package. One new assembly for the module, like the other modules have.

### How regions and cities are set up

Three kinds of ScriptableObject, each pointing at the next:

| Asset | Holds |
|---|---|
| `CitiesConfig`, one | the regions in their order on the map, and the percentage that unlocks the next one |
| `RegionDefinition`, one per region | id, background, the positions of its spots, and its list of cities |
| `CityDefinition`, one per city | id, tier, illustration, map icon, population, XP and its cost |

- **Only the region lists its cities.** A city does not name its region, so the two can never disagree. A content test
  checks that every city is in exactly one region.
- **The cost is one block on the city**: gold, a list of trade resources with amounts, and a list of characteristics
  with levels. It is the Ledger's own cost type (step 2), so what is authored is exactly what is checked and paid.
- **What follows from the content is never typed in**: the number of spots, a region's maximum population, and the
  keys of the texts, which come from the ids as everywhere else.
- **One region prefab draws any region**, so a new region is one region asset, its city assets, texts and pictures,
  with no prefab or code. Spot positions are measured from the middle of the art, which every device shows.
- **City assets are grouped in a folder per region**, because the finished game will have over a hundred.
- **Not one big table**: with separate assets, two cities can be edited without touching the same file. If changing
  many numbers by hand becomes slow, a small Editor tool can be added then.

## 4. Steps

Every step ends with the project compiling without new warnings and all EditMode tests passing, both checked through
Unity MCP. Steps with something on screen are also checked in Play mode from Bootstrap, in both languages. Each step
corrects the doc lines it makes outdated. 🟡 marks what approving the step also approves.

### Step 1 — The kingdom in the Ledger 🟡 ✔
The standing cities, the furthest unlocked region, XP and the kingdom level, all saved and loaded safely. Nothing
uses them yet.

> **Done 2026-12-28.** 793 EditMode tests pass (762 + 31 new).
>
> **What was built**, in `Systems/Ledger/Scripts/Kingdom/`:
> - **`KingdomState`** holds the cities, the furthest region and the XP. Anyone reads it through
>   `KingdomLedger.Kingdom`; only the Ledger changes it.
> - **`StandingCity`** is one city: its id, its region's id and its spot, counted from 0.
> - **`KingdomLevelCurve`** turns XP into a level, with the same formula shape as characteristics: 100 XP for level 1,
>   and each level takes 1.2 times more. There is no highest level. The numbers are a start; step 11 checks them.
> - **Three calls on the Ledger**: `AddCity`, `RemoveCity` and `SetFurthestRegion`.
>
> **Rules it keeps**
> - A city never stands twice, and a spot never holds two cities. Such a call is refused and grants nothing.
> - `AddCity` places the city and grants its XP together, so neither can happen alone. Demolishing keeps the XP.
> - The Ledger does not check whether a city or region still exists in the game, nor which region is further. It
>   knows only ids. That is the mechanic's job, in step 4.
>
> **The save** is now version 10, with a `kingdom` section inside `ledger`. A save without it starts with an empty
> kingdom. A damaged city in the file is skipped and the rest loads. The level and the population are not saved.
>
> **Checked in Play mode:** the player's version 9 save loaded with everything in place, a test city was written to the
> file, and the next start read it back.

### Step 2 — One cost for everything 🟡 ✔
The Ledger can say what is missing from a cost and pay it all or nothing. It also prices several characteristic levels.

> **Done 2026-12-28.** 811 EditMode tests pass (793 + 18 new). No Play-mode check: nothing in the game uses it yet.
>
> **What was built**, in `Systems/Ledger/Scripts/Costs/` and on the Ledger:
> - **`ResourceCost`** is a whole cost: gold, lines of trade resources (`TradeResourceUnits`) and lines of characteristic
>   levels (`RequiredLevel`). It can be filled in on an asset, so a city's cost in step 3 is this very type.
> - **`MissingFrom(cost)`** answers what the player is short of, as another `ResourceCost`: the missing gold, the
>   missing units, and each level still to reach. Empty means the cost can be paid. The city window will show it.
> - **`TrySpend(cost)`** takes the gold and all the resources, or nothing. Levels are checked and never spent.
> - **`CrystalPriceOfLevel(type, level)`** is the price of all missing levels together: the sum of what Laws charges for
>   them one by one, less the progress already made.
>
> **Rules it keeps**
> - Everything is taken before anything is announced, so no counter on screen can catch a half-paid cost.
> - A resource written twice on an asset counts together. Checked line by line, both lines could pass on stock that
>   covers only one. Of a level written twice, the higher one counts.
> - A negative number on an asset counts as nothing, so paying can never give the player something.
> - The caller settles warehouse regeneration first, as everywhere else, because the Ledger holds no clock.

### Step 3 — Regions and cities as content 🟡 ✔
The asset types from §3, two placeholder regions with 5 spots and 15 cities each, texts in both languages and simple
placeholder pictures. Costs, population and XP get rough values that already follow the pace in §7.
Content tests check the rules the design promises, for example that the cheapest cities always unlock the next region.

> **Done 2026-12-28.** 829 EditMode tests pass (811 + 18 new). No Play-mode check: no screen shows the content yet.
>
> **What was built**, in `Modules/Cities/`:
> - **The three asset types** from §3, and `CityTier` (cheap, medium, expensive).
> - **`RegionPopulation`**: a region's highest population and a percentage of it, rounded down, so 100% is only ever a
>   perfect region. The content tests need it, so it is here and not in step 4.
> - **Two regions**: Green Valleys and Snowy Mountains, each with 5 spots and 15 cities, their names and one-line
>   descriptions in English and Ukrainian.
> - **Placeholder pictures**, drawn by a script: a background for each region, with a clearing at every spot, three map
>   icons (one per tier), and one illustration per region and tier. So cities of one tier share their pictures.
>
> **The numbers** follow the pace in §7 for a simulated player who puts half of everything into cities: region 1 is full
> of cheap cities on day 5–6 and at 100% on day 10–11, about nine and a half days after the start. Gold, trade
> resources and levels all hold the player back at some point, not only gold.
> - Filled with its five cheapest cities, a region reaches 54% (53% for the second). With four it is at 44%, so
>   **unlocking the next region takes all five spots**.
> - **The first city can ask for as little as 200 gold, 15 Wood and Welfare level 2**, to come on the first day or the
>   morning after.
> - Region 2 follows quickly: a player who saved up can fill it within a day or two after finishing region 1. Step 11
>   decides whether it should be dearer.
>
> **What the content tests check on the real assets**: every city is in exactly one region; ids are unique; as many
> cities of each tier as spots; any full region unlocks the next, whatever stands in it; a dearer tier costs and gives
> more; every cost can be paid, also by the largest warehouse; spots are visible on the shortest phone and apart from
> each other; all texts exist. Missing pictures only warn.

### Step 4 — The mechanic ✔
Building, demolishing, population, unlocking and buying what is missing, all tested without a screen. Cities joins
the start of the game and the save.

> **Done 2026-12-28.** 855 EditMode tests pass (829 + 26 new).
>
> **What was built**
> - **`CitiesManager`** is the whole mechanic and the only class in the module that touches the Ledger. It keeps no state
>   of its own: the cities, the regions and the XP are in the Ledger and saved with it.
> - **Building** (`TryBuild`) checks that the region is open, the spot empty and the city not standing already, then pays
>   the whole cost and places the city, or changes nothing. It returns a `BuildResult`: whether the kingdom levelled up,
>   the region became perfect or a new one opened, for the screens to celebrate.
> - **Demolishing** (`TryDemolish`) frees the spot. XP and unlocked regions stay.
> - **Buying what is missing**: gold, units of one trade resource, or all missing levels of one characteristic. Each has
>   its price, its check and its purchase side by side, and the price is read again when charging.
> - The manager is registered in the composition root, and its config is assigned in the Bootstrap scene.
>
> **When a save is loaded**, the kingdom is brought in line with the game's content (`ReconcileLoadedKingdom`):
> - A city that no longer exists, moved to another region or lost its spot is removed with a warning. Its XP stays.
> - A region that already has enough population is unlocked, so a lowered threshold reaches existing saves.
> - A region with a city in it counts as open, whatever the save says.
> - **With no regions at all, nothing is touched.** That can only be a missing config, and cleaning up would empty the
>   player's kingdom for good at the next save.
>
> **Checked in Play mode** with the real cities, through the running game's own manager, because there is no screen yet:
> five cities bought with crystals at exactly the quoted price and built; two of them refused until their warehouses
> were large enough; Snowy Mountains opened at 54%; a demolish brought the region to 43% and kept it open; and
> all of it was still there after a restart.
>
> **Seen on the way:** a new player's warehouse holds 100, and Clayhollow asks for 130 of two resources. So the fourth city
> needs a warehouse upgrade first. It fits the pace, and the city window will say so (step 9).

### Step 5 — The Kingdom screen ✔
One region on screen: the background, spots, built cities, the region's name and percentage, the kingdom level and the
total population. The tab becomes live and the game opens on it. **Before this step** the user chooses the layout from
2–3 sketches.

> **Done 2026-12-28.** 864 EditMode tests pass (855 + 9 new). The user chose **"the map first"**: the map fills the
> screen, the kingdom's level and population are a small panel in the top left corner, and the region has a plate at the
> bottom.
>
> **What was built**
> - **The map**: the region's background over the whole screen, with a spot for each position in its asset. A spot shows
>   its city's icon, or a plus when it is empty. Tapping comes in step 7.
> - **The kingdom panel**: the level, a bar with the progress to the next one, and everyone in the kingdom.
> - **The region plate**: name, percentage and bar. Under it the goal: "Next region at 50%: Snowy Mountains", with a yellow
>   mark on the bar at that percentage. Once there is nothing left to open the goal is 100%, and then "A perfect region!".
> - **Code**: `CitiesPresenter` prepares everything the screen shows and `KingdomScreenView` draws it. `RegionView` and
>   `BuildingSpotView` are the map's parts, each with its own prefab, so any region is drawn by the same one.
> - The Kingdom tab is live and **the game opens on Kingdom** instead of Laws.
>
> **How it behaves**
> - The screen opens on the furthest region unlocked. Step 6 added the swipes to the others.
> - It is redrawn only when something changes. Nothing on it moves by itself, so it costs nothing while idle.
> - The art is 1080 × 2400 units and centred. A shorter screen crops the top and bottom; on a taller one the art and its
>   spots grow together, so a city never leaves its clearing.
> - Spots have to stay clear of the panel and the plate, so the content test's lower limit moved up.
>
> **Checked in Play mode** from Bootstrap, in both languages: an empty kingdom, four cities at 45%, the second region, and
> switching tabs; on 9:16, a very tall 22:9 and a phone with a notch.

### Before step 6 — Every screen fits every device ✔
Tablets and open foldables lost part of every screen: on the Kingdom screen most spots were out of reach. Decided by the
user on 2026-12-28: the whole interface gets smaller there instead of being cut off, in the whole game.

> **Done 2026-12-28.** 867 EditMode tests pass (864 + 3 new).
> - **Seven canvases** got the same scaling: the four screens, the nav bar, the header and the popups. On a phone nothing
>   changed. The rule is in `CLAUDE.md` §8, the reasoning in `ARCHITECTURE.md` §4.8.
> - **`ScreenShapeTests`** checks every canvas in the game's prefabs and scenes, so a new screen cannot miss it.
> - **The region pictures are wider**, 1680 × 2400 units instead of 1080 × 2400. The middle, which phones show, is the same.
> - **Trade's warehouse tiles** share the whole width, through the new `GridColumnFitter`.
> - **The header's tooltips** stay under their item. On a wide canvas the characteristics one had ended up far to the
>   right of it.
>
> **Checked in Play mode in all five shapes**: every screen, the characteristics and warehouse popups with their
> buttons, all four tooltips, and gold flying to the header.

### Step 6 — Moving around the map ✔
The swipe between regions with snapping, and the fog over locked ones with what unlocks them.

> **Done 2026-12-28.** 875 EditMode tests pass (867 + 8 new).
>
> **What was built**
> - **`MapView`** is the swipe: it follows the finger, decides whether the region changes, and animates the rest of the
>   way. It uses two `RegionView`s for any number of regions, the one shown and the neighbour the drag uncovers, and they
>   change places after a swipe.
> - **`CitiesPresenter`** remembers which region is shown and describes it and its two neighbours (`GetRegion`, `Move`).
> - **A locked region** has fog over its picture and no plus signs. The plate shows its name, a lock and "Reach 50%
>   population in Green Valleys", without the percentage and the bar.
> - **`RegionDotsView`** is the column of dots at the right edge. The dots only show the position; they are not buttons.
> - Placeholder pictures for the dots and the lock, and one new text in both languages. The Ukrainian one puts the
>   region's name in quotes after "в регіоні", so no name needs a case ending.
>
> **How it behaves**
> - A drag of a fifth of the screen's height changes the region however slow it is. A shorter one does it when it is a
>   quick flick. Anything less springs back. The numbers are on the `MapView` in the Kingdom screen's prefab.
> - The region changes the moment the finger lets go: the plate, the dots and the sound do not wait for the map.
> - At both ends the map follows 15% of the drag and springs back.
> - The next swipe can start while the map is still arriving. A second finger is ignored.
> - Leaving the tab in the middle of a swipe ends it: the player comes back to a region at rest.
> - At rest the second region is switched off and nothing is animated, so an idle map still costs nothing.
>
> **What turned out differently**
> - **Regions are a picture's height apart, not a screen's.** The art is 2400 units high and most screens are lower, so
>   regions one screen apart would overlap. On a short screen a swipe therefore passes the part of the art that is
>   cropped at rest.
> - The dots need room, so the content test's right limit for spots moved from 430 to 390. All spots were inside it.
>
> **For step 7:** a spot that becomes a button needs nothing extra. A drag that starts on it moves the map and is not
> counted as a tap. This was checked with a temporary button on a spot.
>
> **Checked in Play mode** from Bootstrap, with touches sent through the Input System:
> - A tap, a long drag, a short one that springs back, flicks, both ends, a sideways drag, a drag from a spot, a second
>   swipe before the first had settled, and switching tabs with the finger down and while the map was settling.
> - An open and a locked region in all five shapes of `CLAUDE.md` §8, and the first region at 54% and at 100% after the
>   second had opened. Both languages were seen, though not each in every shape.
> - On every frame of the swipes the regions covered the screen and touched without overlapping. This was measured in
>   the four shapes without a notch.
>
> **Not checked:** a finger on a real phone, so the feel of the distances and speeds is still open; two fingers at once;
> and pulling past an end on a tall phone, where a narrow strip of the dark background should show under the header.

### Step 7 — The city list ✔
A tap on an empty spot opens the region's cities, cheapest first, each with its tier, cost, population and XP.

> **Done 2026-12-28.** 880 EditMode tests pass (875 + 5 new).
>
> **What was built**
> - **`CityListPopup`**: a window with a scrolling list of the region's cities, titled "What shall we build?". A tap
>   outside closes it, as with every popup.
> - **`CityRowView`** is one city: its picture, name, population, XP and whole cost. The tier is one to three stars and
>   the color of the frame: bronze, silver, gold. A standing city is dimmed and marked "Built".
> - **`CostLineView`** is one line of a cost, with its own prefab, so the city window can show the same lines.
> - **Every spot is a button** of 200 × 200 units, larger than the plus on it. The tap goes from the spot through the
>   region and the map to `CitiesPresenter.OpenCityList`, which ignores a spot with a city on it.
> - Six new texts in both languages, and a placeholder picture of a star.
>
> **How it behaves**
> - The list is read once, when it opens: nothing in it can change while it covers the screen.
> - The cost is written with names, "Wood: 45" and "Medicine: level 3", because trade resources and characteristics have
>   no icons yet. An icon assigned in their registries appears in front of the name by itself. "Name: amount" needs no
>   Ukrainian case ending.
> - A city may ask for six things at most, which is what a row has room for. The content test checks it.
>
> **Left for step 8:** tapping a city in the list. Nothing in the list shows what the player can afford; that belongs to
> the city window.
>
> **Checked in Play mode** from Bootstrap, with real touches: a drag that starts on a spot moves the map and opens nothing,
> a tap opens the list, scrolling, a tap outside, a tap on a built city, two built cities in the list, and the list of the
> second region. In all five shapes of `CLAUDE.md` §8 in Ukrainian, and on a 16:9 phone in English. No text is cut off.
> **Not checked:** how a row looks with icons, because there are none.

### Step 8 — Building a city ✔
The city window with its full cost and what is missing, and the Build button. The city appears on its spot with
animation, sound and a haptic, and the numbers on the screen rise.

> **Done 2026-12-28.** 886 EditMode tests pass (880 + 6 new).
>
> **What was built**
> - **`CityPopup`**, the city window: the picture, description, population and XP, the whole cost and Build. It is as high
>   as the cost needs, from three lines to six.
> - **`RequirementView`** is one line of that cost: a check mark when it is met, otherwise "Missing: 30" in red, or "Now:
>   level 1" for a characteristic. Step 9 puts its buttons here.
> - **`CityPortraitView`**: the picture with its tier frame and stars, one prefab for the list and the window.
> - **The way from a spot to a city** is `CitiesPresenter.OfferCities`. The list stays open under the window, so closing the
>   window leads back to it. Building closes both.
> - **`KingdomScreenView` counts up** the kingdom's level bar and population and the region's percentage. The level and its
>   progress are one number (3.25), so a gain across a level fills the bar and starts it again.
> - `CitiesManager.LevelOf`, three new texts in both languages, and a placeholder check mark.
>
> **How it behaves**
> - The window reads its data again while it is open, so a warehouse that fills up meanwhile turns Build on.
> - The cost is checked once more on the tap. If it cannot be paid after all, nothing is taken and a sound says so.
> - The city rises and the numbers move a quarter of a second after Build, when both windows have closed.
> - A swipe or a tab switch during the animation ends it, and the true numbers are shown at once.
> - A city that stands already cannot be tapped in the list.
>
> **Left for later:** a new kingdom level, an unlocked region and a perfect region are drawn but not celebrated yet (step
> 10). The missing gold is shortened like every number, "798K"; the crystal price in step 9 is for the exact amount.
>
> **Checked in Play mode** from Bootstrap, with real touches: the first city from an empty spot to the map; Build while
> something is missing; resources arriving while the window is open; closing the window and the list. The numbers were
> read frame by frame, also across a kingdom level. A tab switch and a move to another region while they counted, and the
> fifth city unlocking Snowy Mountains. Only the first city was built by touch, the other four through the presenter.
> The largest window in four shapes and the smallest on a 16:9 phone, in English on the tablet and in Ukrainian on the
> others. The five cities were in the save file afterwards.

### Step 9 — Buying what is missing ✔
A button on each missing line, with a confirmation. Too small warehouses say so instead.

> **Done 2026-12-28.** 890 EditMode tests pass (886 + 4 new).
>
> **What was built**
> - **A price button on each missing line** of the city window (`RequirementView`). What is missing moved under the line's
>   name to make room for it.
> - **`CitiesPresenter.OfferCity`**: the window stays open while the player buys line by line, then builds.
>   `BuyMissing` buys one line and says how much really came.
> - **`CostItem`** names a line of a cost: the gold, one trade resource or one characteristic. The window's choice is either
>   Build or such a line.
> - **`ResourceHeaderView.FlyTradeResource`** flies to the header's own item when the screen has no counter for it.
> - Six new texts in both languages, and `CitiesManager.WarehouseCapacity`.
>
> **How it behaves**
> - A price opens a confirmation with the exact amount and price, both in full. With too few crystals it says so, and
>   Confirm is off. The button itself always works, so the player can see the price against their balance.
> - The price is read again on Confirm. If the warehouse fills up while the question is open, the question closes itself.
> - Gold and trade resources fly from the button to the header. Levels do not (§3); the header counts them at once.
> - A line whose warehouse is too small says "The warehouse holds only 100. Upgrade it first." and has no price. That is
>   a little more than §3 planned: it also tells the player what to do.
>
> **What turned out differently:** the confirmations read "Get 199 gold for crystals (3)?" and not "Spend 3 crystals…".
> Prices are often small here, and in Ukrainian the word for crystals changes with the number.
>
> **For step 11:** trade resources are very cheap in crystals next to gold. For Sunspire, 416 Stone cost 9 crystals and
> 800,000 gold cost 784.
>
> **Checked in Play mode** from Bootstrap, with real touches: all three kinds of purchase for the first city and then Build,
> each charged exactly the price shown; cancelling; both flights, with the header ending on the right number; a warehouse
> that is too small; too few crystals. The largest window in the four other shapes of `CLAUDE.md` §8, each with a
> confirmation, in English on the tablet and in Ukrainian on the others. **Not checked on screen:** a question that closes
> by itself because the warehouse filled up.

### Step 10 — Living cities ✔
A tap on a built city opens its window with Demolish. The moments of unlocking a region, reaching 100% and gaining a
kingdom level get their animation and sound.

> **Done 2026-12-28.** 897 EditMode tests pass (890 + 7 new).
>
> **What was built**
> - **A tap on a standing city** opens the same `CityPopup` with Demolish instead of the cost and Build
>   (`CitiesPresenter.OpenSpot`). Demolish asks for confirmation and says what goes and what stays.
> - **`AnnouncementView`** is the banner over the map: a new kingdom level, a region that opened, a perfect region. It is on
>   its own canvas and takes no taps.
> - **The badge for 100%**: a medal on the region's plate. It was in the plan's scope (§1), but in no step.
> - Six new texts in both languages, and placeholder pictures of a medal and an open padlock.
>
> **How it behaves**
> - The demolished city sinks into the ground, the plus appears, and the population and percentage count down. There is a
>   sound and no haptic, as GDD §3 keeps haptics for other actions.
> - The first banner appears a second after the build, when the city stands and the numbers have counted. Several banners
>   follow one another: the level, then the open region, then the perfect one. Each sound plays with its banner.
> - The level badge swells when the number passes the new level, the medal with its banner, and the dot of a region that
>   opened pulses. The map does not move on its own.
> - Several levels at once are one banner with the level reached.
> - Leaving the tab drops the banners still waiting. A demolish that brings a region below 100% and a rebuild celebrate
>   the perfect region again.
>
> **Checked in Play mode** from Bootstrap, with real touches: the window of a standing city, cancelling, demolishing, and a
> tap on the map while a banner is up. One build that brought all three banners was made through the presenter. A tab
> switch during a banner, and leaving a region while a city sinks. The banner, the medal and the window in all five
> shapes of `CLAUDE.md` §8, in English on the tablet and in Ukrainian on the others.

### Step 11 — Balance of the first two regions ✔
The simulation used for Laws, Trade and Economy, extended with cities, checks the pace in §7 and how far crystals go
here. Approximate values are enough: exact ones come with playtests.

> **Done 2026-12-28.** 897 EditMode tests pass, with no new ones: the content tests already check the rules. Only the costs
> of the cities changed, no code and no crystal price.
>
> **The simulation** reads the numbers from the assets and plays 25 to 60 random games: four visits a day, 8 law cards each,
> half of the gold and resources kept for growth, cities bought cheapest first and then the expensive ones.
>
> | Reached on day | Goal | Before | Now |
> |---|---|---:|---:|
> | First city | 1 | 1.6 | 1.6 (the first evening) |
> | Region 2 opens | about 5 | 6.0 | 5.4 |
> | Region 1 at 100%, finishing it first | 7–10 | 11.2 | 10.0 |
> | Region 1 at 100%, moving on at once | later | 12.2 | 12.6 |
> | Region 2 full of cheap cities, moving on at once | — | 10.6 | 11.6 |
> | Region 2 at 100% | — | 21.6 | 20.6 |
> | Region 1 at 100% with half as many laws | — | 20.0 | 16.6 |
> | Region 2 at 100% with half as many laws | — | 42.2 | 32.2 |
>
> **What changed**
> - **Region 1 is a little cheaper**, from 3,000 gold for Appleford to 550,000 for Sunspire, which had cost 800,000.
> - **Region 2 asks for more gold and resources and lower levels.** Its expensive cities used to wait more than 8 days for
>   levels and almost none for gold. Now it is about 4 days for gold, 3 for resources and 1.5 for levels. No city asks for
>   more than level 8.
> - **Amounts stay just inside a warehouse size** (150, 220, 340 and so on), so nobody upgrades a warehouse for 10 units.
> - Population and XP are as before. The kingdom is at level 8 when region 1 is perfect and at 14 after region 2.
>
> **How far crystals go**
>
> | Crystals spent a day | First city | Region 2 opens | Region 1 at 100% | Region 2 at 100% |
> |---:|---:|---:|---:|---:|
> | 0 | 1.6 | 5.4 | 10.0 | 20.6 |
> | 25 | 1.0 | 5.0 | 9.0 | 20.0 |
> | 100 | 1.0 | 3.2 | 7.2 | 17.0 |
> | 200 | 1.0 | 3.0 | 6.0 | 16.0 |
>
> They help and do not skip the game, because warehouses still have to grow first.
>
> **The crystal prices stay as they are.** Step 9 noted 9 crystals for 416 Stone against 784 for 800,000 gold. That save
> owned one bakery, and gold is priced by income. For a player at the usual stage the gap is much smaller, but real. What
> skipping one day of waiting costs:
>
> | Day | Gold | Three trade resources | Two characteristics |
> |---:|---:|---:|---:|
> | 4 | 39 | 18 | 30 |
> | 10 | 94 | 27 | 30 |
> | 18 | 132 | 60 | 30 |
> | 30 | 205 | 180 | 30 |
>
> A resource price that closed this gap would make growing warehouses with crystals far too dear, and by day 41 that is
> already the dearest path (`crystal-prices-plan.md` §3). Raising it from 5 to 8 moves the 27 only to 36.
>
> **Left open:** gold bought through a city window can be spent on businesses. One large purchase is about 30% cheaper than
> buying the same businesses one by one in Economy, because bigger amounts cost less per coin. The user decided on
> 2026-12-28 to leave it for now, and that gold must cost the same everywhere in the end (`roadmap.md`).
>
> **Not checked:** real play. The pace depends on how often the player opens the game, and the simulated player decides
> well. No Play-mode check: only numbers on the assets changed.

### Step 12 — Full pass and documentation ✔
All screens in both languages, `docs/modules/Cities.md`, GDD, ARCHITECTURE and roadmap. Pull request and merge.

> **Done 2026-12-28.** 897 EditMode tests pass. No code changed: the full pass found nothing to fix in Cities.
> - **A new game** played from the first tap: the first city without crystals, then bought line by line, built, and still
>   there after a restart.
> - **What earlier steps had left unchecked:** a second finger does not move the map; pulling past an end of the map on a
>   tall phone shows a narrow strip under the header and springs back; a question closes by itself when its warehouse
>   fills up.
> - **All four screens in five shapes and both languages:** 2,160 texts, none cut off or missing.
> - **Still open:** a real phone, and how costs look with icons.
>
> **Seen on the way:** a new game starts without a single law card, so Laws is empty for the first two minutes. That is how
> Laws was built, and the simulation of step 11 assumes 8 cards on the first visit.

---

## 5. Risks and what is left for later

- **The length of the game.** The target is about 80 hours: 240 days at 20 minutes a day. The last business comes
  around day 41 and the warehouses stop growing around day 30, but characteristics keep growing slowly, to about level
  17 on day 240. So the levels cities ask for are the main brake late in the game. This needs all regions to judge.
- **Regions 1 and 2 compete for the same income from day 5 to 10.** Region 1 at 100% in 7 to 10 days is the pace of a
  player who finishes it first. One who moves on at once will finish it later. Step 11 checks both.
- **Art.** A region's background is 2400 units high and at least 1680 wide, with the spots in the middle 1080, so that
  it also fills a tablet and an open foldable (`ARCHITECTURE.md` §4.8).
- **Cheap cities as an XP source.** Rebuilding is allowed by design. XP grows with a city's cost and each level needs
  more than the last, so rebuilding a first-region city late in the game gives almost nothing.
- **Retuning content.** A city removed from the game disappears from a save with a warning. City and region ids are
  save keys and must never be renamed.

## 6. Smaller defaults

Not discussed with the user in detail, and easy to change:
- all locked regions can be visited under the fog, not only the next one;
- a city that already stands stays in the list, marked "Built";
- after an unlock the map does not move on its own; the player swipes up;
- coming back to the tab shows the region the player left, and a new launch shows the furthest unlocked one.

## 7. Decided by the user

On 2026-12-28:
1. Missing resources are bought **one type at a time**, and each trade resource is its own purchase.
2. **All missing levels of a characteristic are bought with one button.**
3. **A city that asks for more than a warehouse holds waits for a warehouse upgrade.** Crystals never buy more than fits.
4. **Population and XP are two different things**, with separate numbers for each city.
5. **The pace of the first region:** the first city on day 1, region 2 unlocked around day 5, and region 1 at 100% after
   7 to 10 days. Approximate for now; exact balance comes later.
6. **Placeholders** for names, texts and art. Regions and cities are ScriptableObjects.
7. The layout of the Kingdom screen is chosen from sketches before step 5.
8. The number of illustrations per region (15–21) is accepted.
