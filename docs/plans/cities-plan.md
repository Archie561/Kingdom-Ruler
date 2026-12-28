# Cities — implementation plan

**Progress:** draft, waiting for the user's answers in §6. No step is started.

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

- Each missing line has its own price, button and confirmation. The order is free.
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
- **Population is calculated, never stored.** It follows from the cities standing and their assets, so retuned
  numbers reach existing saves. XP is stored, because a rebuilt city grants it again.
- **A region is one asset**, with its background, its spots' positions and its cities. One region prefab draws any
  of them, so a new region needs no prefab work. Positions are measured from the middle of the art: every phone
  shows the full width, and only the top and bottom are cropped.
- **The Ledger knows cities only by id.** Names, costs and population stay in the module's assets.
- **The mechanic does not know warehouse levels**, only how much a warehouse holds. So the message says "The
  warehouse holds 340, 500 needed", not which level is required.
- **Bought levels do not fly to the header.** Laws' buy-up does not either, and it would play the level-up sound twice.

No new package. One new assembly for the module, like the other modules have.

## 4. Steps

Every step ends with the project compiling without new warnings and all EditMode tests passing, both checked through
Unity MCP. Steps with something on screen are also checked in Play mode from Bootstrap, in both languages. Each step
corrects the doc lines it makes outdated. 🟡 marks what approving the step also approves.

### Step 1 — The kingdom in the Ledger 🟡
The standing cities, the furthest unlocked region, XP and the kingdom level, all saved and loaded safely. Nothing
uses them yet.

### Step 2 — One cost for everything 🟡
The Ledger can say what is missing from a cost and pay it all or nothing. It also prices several characteristic levels.

### Step 3 — Regions and cities as content 🟡
The asset types, two placeholder regions with all their cities, texts in both languages and simple placeholder art.
Content tests check the rules the design promises, for example that the cheapest cities always unlock the next region.

### Step 4 — The mechanic
Building, demolishing, population, unlocking and buying what is missing, all tested without a screen. Cities joins
the start of the game and the save.

### Step 5 — The Kingdom screen
One region on screen: the background, spots, built cities, the region's name and percentage, the kingdom level and the
total population. The tab becomes live and the game opens on it. The layout is chosen from sketches first.

### Step 6 — Moving around the map
The swipe between regions with snapping, and the fog over locked ones with what unlocks them.

### Step 7 — The city list
A tap on an empty spot opens the region's cities, cheapest first, each with its tier, cost, population and XP.

### Step 8 — Building a city
The city window with its full cost and what is missing, and the Build button. The city appears on its spot with
animation, sound and a haptic, and the numbers on the screen rise.

### Step 9 — Buying what is missing
A button on each missing line, with a confirmation. Too small warehouses say so instead.

### Step 10 — Living cities
A tap on a built city opens its window with Demolish. The moments of unlocking a region, reaching 100% and gaining a
kingdom level get their animation and sound.

### Step 11 — Balance of the first two regions
Costs, population and XP from the simulation used for Laws, Trade and Economy, extended with cities. It also checks
how far crystals go here.

### Step 12 — Full pass and documentation
All screens in both languages, `docs/modules/Cities.md`, GDD, ARCHITECTURE and roadmap. Pull request and merge.

---

## 5. Risks and what is left for later

- **The length of the game.** The target is about 80 hours: 240 days at 20 minutes a day. The last business comes
  around day 41 and the warehouses stop growing around day 30, but characteristics keep growing slowly, to about level
  17 on day 240. So the levels cities ask for are the main brake late in the game. This needs all regions to judge.
- **Art.** Spots must stay visible on the shortest phone, 16:9, below the header and above the tabs. Tablets are
  shorter than that and are not a target (GDD §3).
- **Cheap cities as an XP source.** Rebuilding is allowed by design. XP grows with a city's cost and each level needs
  more than the last, so rebuilding a first-region city late in the game gives almost nothing.
- **Retuning content.** A city removed from the game disappears from a save with a warning. City and region ids are
  save keys and must never be renamed.

## 6. Open questions

Each has the default this plan is built on. **The user's answers replace them.**

1. **A level several steps away.** Default: one button buys all missing levels, at the sum of the prices Laws would
   charge one by one. From 5 to 8: 24 + 29 + 36 = 89 crystals.
2. **What "one type" means.** Default: every line is bought on its own, so Wood and Stone are two purchases.
3. **The pace.** Default: the first city on day 1, region 1 full of cheap cities and region 2 unlocked around day 5,
   and region 1 at 100% in about three weeks.
4. **Placeholder content.** Default: two regions with 5 spots each, so 30 cities. Claude writes the names and
   descriptions and makes simple placeholder pictures.
5. **The look of the screen.** Default: 2–3 layout sketches to choose from before step 5, as with the resource header.

Smaller defaults, changed only if the user objects:
- all locked regions can be visited under the fog, not only the next one;
- a city that already stands stays in the list, marked "Built";
- after an unlock the map does not move on its own; the player swipes up;
- coming back to the tab shows the region the player left, and a new launch shows the furthest unlocked one.

## 7. Decided by the user

On 2026-12-28:
1. Missing resources are bought **one type at a time**.
2. **A city that asks for more than a warehouse holds waits for a warehouse upgrade.** Crystals never buy more than fits.
3. **Population and XP are two different things**, with separate numbers for each city.
4. The number of illustrations per region (15–21) is accepted.
