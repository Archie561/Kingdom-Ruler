# Economy module — architecture

> Implements **GDD.md §8 — Economy**. The GDD says *what* the mechanic does; this document says
> *how it is built* and which decisions must survive future changes. Project-wide rules live in
> `ARCHITECTURE.md`.

---

## 1. The mechanic in one paragraph

Six gold-only business types are on sale from the start, and each further unit of a type costs more. Every
unit produces the type's base rate into **one storage per type**, which holds 24 hours of that
production and fills one whole coin at a time — while the app is closed too — then stops. The
player collects a type's storage into the gold balance by hand, from a **Collect** button on its
row or from its panel. Buying units is the core loop, so a buy the gold covers happens on the tap;
one it does not cover opens a confirmation offering to cover exactly the missing gold with
crystals. A new game starts with exactly the cheapest business's price.

---

## 2. Structure

```
Modules/Economy/
  Scripts/                              assembly KingdomRuler.Modules.Economy
    Data/
      BusinessDefinition.cs             one business type: id, artwork, rate, first price
      EconomyConfig.cs                  tunables + the business list (references)
    Model/                              the mechanic — plain C#
      EconomyManager.cs                 entry point: lifecycle, clock, every Ledger transaction
      BusinessHolding.cs                one type's units owned and its storage
      BusinessProduction.cs             the rate seam: gold per hour and storage capacity
      BusinessPricing.cs                the growing price of a unit, in gold
    UI/
      EconomyPresenter.cs               model ↔ view; buy, top-up and collect flows; feel hooks
      EconomyScreenView.cs              the screen root: polls the rows
      EconomyUIText.cs                  String Table keys for text built in code
      BusinessRow/                      BusinessRowView, BusinessRowViewData — one business on the screen
      BusinessPopup/                    BusinessPopup, …Data, …Choice — the business panel
  ScriptableObjects/
    Config/EconomyConfig.asset
    Businesses/                         one BusinessDefinition asset per business (six)
  Prefabs/                              EconomyScreen, BusinessRow, BusinessPopup
  Localization/                         EconomyUITable (chrome + code-built text),
                                        BusinessesTable (names and flavor, keyed by id)
  Images/                               BarFill.png — the sprite every fill bar uses (§6.10)
```

Outside the module, Economy uses three building blocks it shares with others:
`Shared/Accrual/WholeUnitAccrual` (the storage fill, also Trade's warehouse regen),
`Shared/Text/NumberFormat` + `NumberSuffixes` (big numbers, suffixes in `SharedTable`, read
through `ILocalizationService.ResolveNumberSuffixes()`), and
`KingdomLedger.MaxGold` (the gold ceiling).

**Namespaces.** `Data/` and `Model/` share `KingdomRuler.Modules.Economy`; `UI/` is
`KingdomRuler.Modules.Economy.UI`, so a model file reaching for the UI is easy to spot.

**Dependencies point one way:** `UI → Model → Data`, and everything may use `Systems/` and `Shared/`.

```
 UI      EconomyScreenView ──► EconomyPresenter ──► EconomyManager,
         ├─ BusinessRowView ×6                     PopupSystem, IAudioService, IHapticService,
         └─ BusinessPopup, ConfirmPopup            ILocalizationService, NumberFormat
            (via PopupSystem)
                                                   │
 Model   EconomyManager ──► BusinessHolding ──► WholeUnitAccrual (Shared)
            │          └──► BusinessProduction, BusinessPricing
            └──► KingdomLedger (writes), IClock
                                                   │
 Data    EconomyConfig ──► BusinessDefinition
```

**Registration.** The composition root registers `EconomyConfig`, `EconomyManager` and
`EconomyPresenter` — nothing else. `EconomyManager` builds one `BusinessHolding` per listed business.

---

## 3. Classes

### Data

| Class | Responsibility |
|---|---|
| `BusinessDefinition` | One business type: `BusinessId`, `Artwork`, `GoldPerHour` (per unit), `UnitPrice` (the first unit's). Holds no text — `{BusinessId}.name` / `.flavor` in `BusinessesTable`, derived by `NameKey`/`FlavorKey` (§6.12). `BusinessId` is also the save key. Rate and price are `long`, clamped to ≥ 1 in `OnValidate` (`[Min]` does not apply to `long`). |
| `EconomyConfig` | `StorageHours` (24), `UnitPriceGrowth` (1.12), and `Businesses` — the business assets in display order, cheapest first. `MaxUnitsPerType` (1,000,000) is a constant here: a safety ceiling, not a tunable, kept beside the numbers it bounds (§6.7). |

### Model

| Class | Responsibility |
|---|---|
| `EconomyManager` | The mechanic's entry point and **the only class in the module that touches the Ledger or the clock** (§6.1). Lifecycle (`InitializeNewGame`, `LoadFromDto`, `ToDto`), the clock subscription, and every transaction — buying for gold, the crystal top-up, collecting — each price beside the method that charges it. Addresses businesses by `BusinessId`; an unknown id reads as zero and every `Try…` refuses. |
| `BusinessHolding` | One type's `UnitsOwned`, `Stored` gold, the `IncomeBonus` it produces with and `StartedUtc` (when the coin in progress started). Settles inside every mutation (`AddUnit`, `SetIncomeBonus`, `TakeStored`). `Restore` clamps a saved state to sane numbers. Pure — handed `now`. |
| `BusinessProduction` | **The rate seam** (§6.6): `GoldPerHour(business, units, incomeBonus)`, `StorageCapacity(…)` = rate × `StorageHours`, `StoragePeriod(config)`. Saturates at `MaxGold` rather than overflowing. |
| `BusinessPricing` | `UnitPrice(…)` = first price × growth^owned, or `Unbuyable` once that is more than `MaxGold`. Gold only: the crystal price of a shortfall is the Ledger's (§6.3). |

```csharp
// EconomyManager
void InitializeNewGame();   void LoadFromDto(EconomyStateDto);   EconomyStateDto ToDto();
void AdvanceTo(DateTime now);                                     // subscribed to IClock.Ticked
event Action StoragesFilled;                                      // at most once per tick
IReadOnlyList<BusinessDefinition> Businesses;   long StartingGold;

int UnitsOwned(id);  long GoldPerHour(id), StorageCapacity(id), Stored(id);  bool IsStorageFull(id);
int IncomeBonus;                                                  // hundredths of a percent

bool CanBuyMore(id);
long PriceOf(id);           bool CanAfford(id);                 bool TryBuy(id);                   // one unit
long GoldShortfall(id);     long CrystalTopUpCost(id);
bool CanAffordCrystalTopUp(id);                                 bool TryBuyWithCrystalTopUp(id);
long Collect(id);
```

### UI

| Class | Responsibility |
|---|---|
| `EconomyPresenter` | Turns model state into abbreviated, localized view data; runs the panel (`OpenBusiness`), the buy-on-tap and top-up flows, and collect; owns sound and haptics; gates the passive sound on visibility; caches the number suffixes and drops them on `LocaleChanged`. Plain C#, no Unity UI types. |
| `EconomyScreenView` | The screen root. Polls every row every frame and writes only what changed; asks for text only when its `NumberFormat.DisplayedValue` moves. Binds rows by id and logs a missing, unknown or doubled row. Forwards row taps and Collect taps, and makes the gold a row collected fly to the resource header. |
| `BusinessRowView` | One business: artwork, name, owned, storage bar and text, "Full" marker, and a Collect button shown while the storage holds gold, drawn over the row's own button (§6.9). Plays the collect float, the bought punch and the full pop. Declares its own `BusinessId`. |
| `BusinessPopup` | `Popup<BusinessPopupData, BusinessPopupChoice>`: artwork, name, owned, rate, flavor, storage with Collect, Buy with the next unit's price. Its choice is the button pressed. `PlayCollected` / `PlayBought` are called by the Presenter that opened it; `PlayCollected` also makes the gold fly to the resource header. |
| `BusinessRowViewData` | What a row draws, read every frame: **no strings** (a test pins it). |
| `BusinessPopupData` | What the panel draws, already localized and abbreviated; `IEquatable`, field by field, because the panel re-reads it at 4 Hz. |
| `BusinessPopupChoice` | Collect / Buy. |

```csharp
// EconomyPresenter
event Action StateChanged;   event Action<string, long> Collected;   event Action<string> BusinessBought;

IReadOnlyList<string> BusinessIds;   BusinessRowViewData GetRow(id);
string Amount(long);   string BusinessName(id);   string UnitsOwnedText(int);
BusinessPopupData GetBusiness(id);

UniTaskVoid OpenBusiness(id);   UniTask Buy(id);   void SetScreenVisible(bool);
long Collect(id);                                                 // the gold moved, 0 if none
```

**When a UI element gets its own View class:** when it repeats (the row ×6) or has behaviour of its
own (the panel). Labels and buttons inside them are serialized fields.

---

## 4. The storage model

### Whole coins, one shared algorithm

A storage is the same thing as a Trade warehouse: a store that fills from empty to full over a fixed
period, one whole unit at a time, with the partial unit kept in a timestamp. Both run on
`Shared/Accrual/WholeUnitAccrual` (`ARCHITECTURE.md` §4.5), so they cannot drift apart. Here the
period is `StorageHours`:

```
GoldPerHour  = ⌊units × business.GoldPerHour × (1 + bonus)⌋      (BusinessProduction — the seam)
capacity     = GoldPerHour × StorageHours                      an empty storage is full in exactly StorageHours
one coin     = every StorageHours ÷ capacity                   at any number of units and any bonus
StartedUtc   = when the coin now accruing started              the partial coin lives here, not in a fraction
```

- **Buying settles first**, at the old rate, then raises rate and capacity together; the time already
  spent toward the coin in progress carries over (tested).
- **A change of the income bonus is the same case**: every storage settles at the old rate first (§6.6).
- **A full storage banks nothing**: its start follows the clock, so it does not burst-refill after a
  collect.
- **A type with no units has capacity 0**: it produces nothing and is never "full".
- **Exact at any capacity.** Products that would leave `long` go through the helper's 128-bit
  multiply-divide. Its start is floored to a whole tick, so rounding favours the player: a storage
  settled at 4 Hz runs ahead of one settled once by under one tick of production per settle — under
  one part in 2.5 million, visible only near the gold ceiling, where a tick holds whole coins.

### The storages are module state

Gold sits in the storage, not the balance (GDD §8), and only Economy has storages, so by the
ownership test (`ARCHITECTURE.md` §4.3) they are Economy's. Only the balance is the Ledger's.

### The numbers

Placeholders, accepted for playtest (GDD §8 keeps them **[ASSUMED — CONFIRM]**):

| `BusinessId` | First price | Gold / hour per unit | Payback | Storage, 1 unit |
|---|---:|---:|---:|---:|
| `business.bakery`   | 100        | 35         | 2.9 h  | 840 |
| `business.tavern`   | 1,500      | 330        | 4.5 h  | 7,920 |
| `business.tailor`   | 20,000     | 3,000      | 6.7 h  | 72,000 |
| `business.market`   | 250,000    | 25,000     | 10 h   | 600,000 |
| `business.jeweller` | 3,000,000  | 200,000    | 15 h   | 4,800,000 |
| `business.bank`     | 40,000,000 | 1,750,000  | 22.9 h | 42,000,000 |

`StorageHours` 24, `UnitPriceGrowth` 1.12. Price and payback are the first unit's; bakeries
1, 2, 10 and 20 cost 100, 112, 277 and 861.

**The two levers do different things.** The payback times set how fast the early game goes: if every business paid
back in an hour, the player would reach the bank in three days whatever the growth. The growth slows each type
down, so that income does not grow without end and a dearer business becomes worth its longer payback. Both were
chosen together, so that Economy keeps the pace of Trade and Laws (`docs/plans/crystal-prices-plan.md` §3).

---

## 5. Data flow

### Startup
```
GameStateCoordinator.LoadOrInitialize()
  ├─ KingdomLedger.LoadFromDto(state.Ledger)                       gold clamped to MaxGold
  ├─ CitiesManager.ReconcileLoadedKingdom()                        reports the region bonuses
  ├─ save has Economy → EconomyManager.LoadFromDto(dto)
  │                       1. each holding: Restore(units, stored, timestamp) — clamped to sane numbers
  │                       2. unknown ids → warning, skipped; unmentioned businesses own nothing
  │                       3. each holding: Settle(now)               ← offline accrual, once; raises nothing
  │                       4. total gold per hour → KingdomLedger.SetGoldPerHour
  └─ otherwise         → EconomyManager.InitializeNewGame()         nothing owned, 0 gold per hour reported, + StartingGold
                         (a new game, or a save from before Economy existed)
```

### A tick (4 Hz)
```
GameClock.Ticked(now)
  └─ EconomyManager.AdvanceTo(now) → every holding settles → any crossed to full? → StoragesFilled (once)
       └─ Presenter: "business full" sound, if the screen is visible

EconomyScreenView.Update()       (every frame, independently)
  └─ each row: GetRow(id) → Render (bar, Collect shown, Full marker); owned / storage text on change
```

### A region bonus changes
```
Cities builds or demolishes → ActiveBonuses.Set → Changed(EconomyIncome)
  └─ EconomyManager: each holding settles at its old bonus, then takes the new total
       └─ the new total gold per hour goes to the Ledger
```

### Opening a business and buying
```
Row tapped → EconomyPresenter.OpenBusiness(id)
  └─ BusinessPopup.Show(() => GetBusiness(id))             stays open, re-reads at 4 Hz
       loop: WaitForChoice()
         Collect      → Collect(id)                         see below
         Buy          → await Buy(id)                       no more can be bought: nothing
              gold covers it → TryBuy: settle, spend, units + 1         ← on the tap, unconfirmed
                               → the new total gold per hour goes to the Ledger (the top-up does the same)
                               → buy sound + haptic → BusinessBought (row and panel punch)
              otherwise      → ConfirmPopup.Ask(shortfall, crystal price, canConfirm,
                                                closeWhen: shortfall gone)
                   Confirm → TryBuyWithCrystalTopUp: re-reads both prices, spends the crystals and
                             the whole gold balance, units + 1
                             → buy-with-crystals sound + haptic → BusinessBought
       tap outside → closes the top popup only: the confirmation first, then the panel
```

### Collecting
```
Row's Collect button, or the panel's → EconomyPresenter.Collect(id)
  └─ EconomyManager.Collect: settle → take up to (MaxGold − balance) → AddGold
       └─ > 0: collect sound (no haptic) → Collected(id, amount) → "+1.23K" float on the row (and the panel)
              → coins fly from the tapped Collect button to the header's gold (`ResourceHeaderView.Fly`)
```

### Save / load

`GameStateCoordinator` calls `ToDto()` / `LoadFromDto()`. `EconomyStateDto` (`Systems/Save/Scripts/Dto/`)
maps `BusinessId` → `BusinessStateDto`:

| Field | Restores |
|---|---|
| `unitsOwned` | units owned — capacity and rate are **derived** from it through the current content, so a retuned rate reaches existing saves |
| `stored` | gold in the storage, uncollected; more than the capacity after a bonus fell |
| `lastUpdatedUtc` | when the coin in progress started — offline accrual depends on it |

Load is defensive, because the save is plain JSON on the device:
- units are clamped to `0..MaxUnitsPerType` and stored gold to `0..MaxGold`. **Not to the capacity:** a storage over its
  capacity is a normal state after a demolish (§6.6), and the save does not say how large it was. Cutting it down would
  take the player's gold;
- whole numbers read through `WholeNumberJsonConverter` / `WholeNumberLongJsonConverter`: `12.0` loads,
  a number beyond its type saturates, and the clamp above does the rest — one bad number never sets
  the whole save aside;
- a missing or unreadable timestamp becomes now: at most the coin in progress is lost, never gold granted;
- a future timestamp resynchronises to now instead of stalling;
- a save with no `economy` section starts Economy fresh, adding the starting gold to its balance.

---

## 6. Rules that must hold

### 6.1 Only `EconomyManager` touches the Ledger and the clock
Every Ledger write Economy makes is in one file. `BusinessHolding`, `BusinessProduction` and
`BusinessPricing` are pure. A new transaction goes on the manager.

### 6.2 Gold purchases are not confirmed; crystal purchases always are
Buying units is the core loop (GDD §8), so a buy the gold covers is charged on the tap. Only a
shortfall opens a confirmation, and that one is a crystal purchase. This is the project rule
(`ARCHITECTURE.md` §4.7) — Trade, where every purchase is confirmed, is the other case of it. It is
easy to "fix" by accident by adding a confirmation to the gold path; don't.

### 6.3 The price quoted is the price charged — and the top-up is one transaction
Every price and its check sit on the manager beside the `Try…` that charges it; the presenter only
reads them, and each `Try…` re-reads the price when it charges. Tests assert **quoted == charged**
for a gold purchase and for the top-up.

**A purchase is one unit** (GDD §8). The crystal price follows the income, and every unit raises the income, so a
bundle would cost a different number of crystals than the same units one by one. That is why no method takes a
count: do not add a ×10 without a rule for its crystal price.

**The crystal price of the missing gold is the Ledger's** (`KingdomLedger.CrystalPriceOfGold`, GDD §12): hours of
the player's income, counted as at least one bakery's, and an hour costs more as the income grows. So the module has
no crystal number of its own. Every
purchase raises the income, so the price of the same shortfall falls after each one. That is why the open
confirmation re-reads it.

The top-up **spends the crystals, then the player's whole gold balance**. That is exactly "add the
missing gold, then pay the price", but as one gold change: no subscriber sees the topped-up balance,
and nothing can meet the gold ceiling on the way. Crystals go first because they are the part that can
be refused; a refused top-up changes nothing. With a balance of 0 the gold spend is skipped, so no
empty gold change is published.

### 6.4 Settle first, and every tick
Whoever decides from a storage, or changes a rate, settles it first (`ARCHITECTURE.md` §4.5):
`BusinessHolding` settles inside every mutation. The clock also settles every storage on every tick,
like warehouse regen — simple, and it resynchronises a device clock moved back mid-session.

### 6.5 The storages are Economy's; the algorithm is shared
State in the module, math in `Shared/Accrual` (§4). Do not move storages into the Ledger, and do not
fork the fill math into the module.

### 6.6 The rate seam
`BusinessProduction.GoldPerHour` is **the only place a production rate is computed**; capacity, the
per-hour read-out and accrual all derive from it. The income bonus is applied there: the total of
`BonusType.EconomyIncome` in `ActiveBonuses` (`ARCHITECTURE.md` §4.9), whoever grants it.

- **Each holding keeps the bonus it is producing with.** When a change is announced the new total is already there, so
  reading it at that moment would credit past hours at the new rate. `SetIncomeBonus` settles first, then takes it.
- **A falling bonus takes no gold.** The capacity shrinks and the gold stays: "2,160 / 1,440", a full bar, nothing more
  produced until a collect. It also survives saving and loading.
- **A growing bonus makes room** in a full storage, which fills on from that moment and gets nothing for the time it
  was full.
- **The rate is rounded down per business type**, so the storage is exactly `StorageHours` of the rate shown. At most
  one gold an hour per type is lost.

### 6.7 Ceilings
- **Gold**: `KingdomLedger.MaxGold` (999,999,999,999,999). A collect takes only what fits; the rest
  stays in the storage — nothing is silently lost.
- **Units that can be bought**: until one costs more than `MaxGold`, which nobody could ever pay — 265 bakeries,
  151 banks. After that `CanBuyMore` is false: a purchase is refused, with crystals too, and the panel shows
  "Maximum owned" instead of the Buy button.
- **Units a save may hold**: `EconomyConfig.MaxUnitsPerType` (1,000,000), a safety ceiling. A save with more units
  than can be bought keeps them.
- **Content**: `EconomyContentTests` fails any business whose storage at the units ceiling would exceed
  `MaxGold`, or whose price would. Production and pricing saturate rather than overflow regardless.

### 6.8 Polled, not pushed
Storages fill continuously and publish nothing, so the rows and an open panel re-read.
`BusinessRowViewData` carries no strings, and text is asked for only when its displayed value changes,
so steady polling formats and allocates nothing. The one push is `StoragesFilled` — a plain event
(its only subscriber holds the manager, `ARCHITECTURE.md` §4.2), raised **at most once per tick**, so
storages that filled together while the app was away make one sound on resume, and never raised at
load, so nothing sounds at startup.

### 6.9 Rows are keyed by id; one row, two tap targets
Each `BusinessRowView` declares its `BusinessId`; the screen binds by it and logs a missing, unknown or
doubled row — reordering the rows is harmless. The row's Collect button is a child drawn **over** the
row's own button, so a tap on it reaches only Collect (the click handler is the nearest one above the
graphic hit) and never opens the panel. Verified with real raycasts.

### 6.10 Canvases, bars and layout
| Canvas | Why it is separate |
|---|---|
| `EconomyScreen` (root) | the static rest |
| `BusinessList` (+ `GraphicRaycaster`) | the bars change constantly (`fillAmount` dirties vertices) and the `ScrollRect` re-lays out on drag |

- **Every fill bar has a sprite** (`Images/BarFill.png`): a UGUI `Image` with none ignores `Filled`.
  A coin landing sets the fill; a collect or purchase (a jump of 2 % or more) tweens it.
- **A missing artwork hides its slot**: an `Image` with no sprite draws a white box.
- **Layout**: the list fills the safe area, whose padding keeps it clear of the resource header (150) and
  the nav bar (160). The balance is not on this screen: the header shows it (GDD §13). Verified at `KR 3:4`, `KR 9:16`, `KR 9:20`.

### 6.11 One haptic per action
| Action | Sound | Haptic |
|---|---|---|
| Buy for gold | `sfx_economy_buy` | 1 |
| Crystal top-up confirmed | `sfx_economy_buy_crystals` — one sound | 1 |
| Refused at the charge (a race) | `sfx_economy_refused` | — |
| Collect, from the row or the panel | `sfx_economy_collect` | — |
| A storage fills, screen visible | `sfx_economy_business_full`, once per tick | — |
| A storage fills, screen hidden | — | — |
| Opening or closing a popup | `PopupSystem`'s | — |

Animation: bars tween on jumps; "+1.23K" floats up from the bar on a collect (row and panel) while up to 7 coins fly to the header's gold; the owned
count punches on a purchase; the "Full" marker pops in. Every tween runs on unscaled time and is killed in `OnDisable`/`OnDestroy`.

### 6.12 Localization
- **Data-derived**: business names and flavor at `{BusinessId}.name` / `.flavor` in `BusinessesTable`,
  through `BusinessDefinition.NameKey`/`FlavorKey` — the presenter and the content test use the same
  members.
- **Built in code**: `EconomyUIText` (owned, rate with and without a bonus, maxed, the top-up's title, body and notice),
  every key in `AllKeys`, checked in every locale by `EconomyContentTests`.
- **Fixed chrome**: `LocalizeStringEvent` on the prefabs — Collect, Buy, Full.
- **Numbers**: every number on screen — amounts, counts, prices — goes through
  `EconomyPresenter.Amount` (`NumberFormat`, truncated, suffixes from `SharedTable`). The income bonus is written by
  `BonusText.Amount` ("+2.1%"), beside the rate in the panel and only where something is produced. The presenter
  caches the four suffixes and drops them on `LocaleChanged`, which the localization service also
  raises once when it finishes starting up, so placeholders read before then do not stick (tested).
- The Ukrainian top-up line avoids a number before a plural noun, and starts with the business's name so that the
  name needs no case ending (`ui.topup.body`).

### 6.13 The starting gold
A new game starts with exactly `StartingGold` — the cheapest listed business's price, derived from the
content, never a second number that could drift. `InitializeNewGame` adds it to the balance, so a save
from before Economy existed keeps its gold and gains the start.

---

## 7. How to extend

**Add a business** — create a `BusinessDefinition` in `ScriptableObjects/Businesses/` with a new
`BusinessId`, rate and price; add it to `EconomyConfig.Businesses` in price order; add
`{BusinessId}.name` and `.flavor` to `BusinessesTable` in every locale; add a `BusinessRow` instance to
`EconomyScreen.prefab` with that id in its `_businessId`. `EconomyContentTests` checks the id, the text,
the order, the payback and the ceiling; `EconomyScreenView` logs a missing row. **Never rename a `BusinessId`**: it
is the save key — renaming it loses every player's units of that business.

**Retune** — rates and first prices on the business assets; `UnitPriceGrowth` and `StorageHours` on
`EconomyConfig`. The cheapest business's rate is also `CrystalPricing.MinGoldPerHour`; `EconomyContentTests` fails
if only one of them changes. Check the pace again as in `docs/plans/crystal-prices-plan.md` §3. A retuned rate reaches existing saves (capacity is derived), and a smaller one
leaves the gold already stored.

**Add something that raises production** — another source of `BonusType.EconomyIncome` in `ActiveBonuses` needs no change
here (§6.6). A multiplier of another kind goes into `BusinessProduction.GoldPerHour` only, and its change has to settle
every storage first.

**Add a purchase** — a price, an affordability check and a `Try…` side by side on `EconomyManager`
(§6.3); the flow in the presenter; one sound and one haptic.

**Show something more on a row or the panel** — a field on its view data, filled in the presenter,
drawn by the view. A row's data stays string-free; the panel's keeps its field-by-field equality.

**Add displayed text** — fixed chrome: a `LocalizeStringEvent` pointing at a new `EconomyUITable`
entry. Built in code: a constant on `EconomyUIText`, added to `AllKeys`.

**Give a business its art** — drop a sprite on its `BusinessDefinition.Artwork`. No code; the row and
the panel pick it up, and `EconomyContentTests` stops listing it.

---

## 8. Tests

`Assets/Tests/EditMode/Modules/Economy/`

| File | Covers |
|---|---|
| `EconomyManagerTests` (64) | The starting gold (cheapest, added to an existing balance, none without businesses); prices that rise with each unit, **quoted == charged**; a save with more units than can be bought; settle-before-buy and the coin in progress carrying over; filling in exactly 24 h and stopping; the clock alone settling; `StoragesFilled` once per crossing, once per tick, never at load; collect (settle first, one gold change, at the gold ceiling); the top-up (priced by income, with and without one, lower after a purchase, minimum 1, exact charge, one change to each currency, short of crystals, nothing missing, a price beyond `int`); the total gold per hour reported to the Ledger (new game, both kinds of purchase, a refused one, load, a full storage); the income bonus (rate, capacity and reported income; past hours at the old rate in both directions; the coin in progress; a full storage when it grows and when it falls; another kind ignored; time away; a storage over its limit through a save); save/load through real JSON and every defensive case in §5 |
| `EconomyPresenterTests` (23) | Rows (numbers, no strings, Collect shown, Full); suffixes (shared, per language, resolved once, not stuck from startup); the panel's data (every field, the bonus beside the rate, the price when the gold is short, "Maximum owned", field-by-field equality); reading spends nothing; collect (sound, no haptic, silent when empty); buy on the tap (one sound, one haptic, exact charge; nothing when no more can be bought); the full sound gated on visibility and once for a burst; visibility; `Dispose` |
| `BusinessPricingTests` (8), `BusinessProductionTests` (12) | The growing price, the last unit that can be bought, no overflow; linear rate, the bonus rounded down, `StorageHours` of capacity, saturation at `MaxGold` |
| `EconomyContentTests` (12) | The real assets: one config, no empty slots, unique ids, every business listed, name and flavor in every locale, positive rate and price, every storage under `MaxGold` at the units ceiling, cheapest first, a dearer business paying back slower, a price that grows, the lowest income gold is priced by being one unit of the cheapest business, every `EconomyUIText` key in every locale; missing artwork warns |

Also `Shared/Accrual/WholeUnitAccrualTests` (the fill, up to the top of `long`),
`Shared/Text/NumberFormatTests` (the scheme and the real suffixes),
`Systems/Save/WholeNumberLongJsonConverterTests`, `Systems/Ledger/KingdomLedgerTests` and
`KingdomLedgerSaveTests` (the gold ceiling).

**What EditMode cannot cover:** the top-up's confirmed path (it waits on a popup answer), the panel
loop, and everything MonoBehaviour + DOTween. **Play mode**, always from `Bootstrap`, with every tap a
real `EventSystem` raycast, verified:
- an existing schema-8 save loads and gains exactly the starting gold, once; the file is written as
  schema 9 with an `economy` section;
- the Economy tab is live; the screen shows six rows in Ukrainian and English;
- a row tap opens the panel; Buy charges on the tap with one sound and one haptic, and the panel
  stays open and redraws;
- with no gold, Buy opens the top-up with the right shortfall and crystal price; opening it spends
  nothing; Confirm charges exactly that, buys the unit and closes only the confirmation; short of
  crystals the notice shows and Confirm is inactive and does nothing; a tap outside closes only the
  confirmation, a second tap closes the panel;
- the top-up early (28 crystals for a tavern owning one bakery) and late (252 for
  a bank owning ten jewellers), in both languages; the price follows the income while the confirmation is open,
  and the price shown last is the one charged;
- with 300 bakeries, "Maximum owned" stands in place of the Buy button;
- Collect in the panel settles to the moment, floats the amount and sends coins to the header; the
  row's Collect does the same without opening the panel; neither triggers a haptic;
- a storage filling plays the full sound and shows the marker while the screen is visible, and is
  silent on another tab;
- the language switches at runtime — chrome, code-built text and suffixes together;
- layout at 3:4, 9:16 and 9:20;
- no errors or warnings; the sound and haptic log matches §6.11;
- the tick: `EconomyManager.AdvanceTo` ~0.6 µs with a 10,000-unit storage landing coins every call,
  nothing allocated (`ARCHITECTURE.md` §4.5).

A trap when driving it from MCP: a popup is not raycastable in the frame it opens, so a tap sent in
that frame falls through to whatever is beneath. Wait a frame between opening a popup and tapping it.

---

## 9. Known gaps

| Gap | Status |
|---|---|
| Decimal separator follows the device | `NumberFormat` is given `CultureInfo.CurrentCulture`, the device's culture, not the selected language — the English UI shows "14,4M" on a Ukrainian device. Shared with Trade's `N0` numbers. The fix is to take the culture from the selected locale (a small addition to `ILocalizationService`), which Trade would use too. **Deliberately not fixed yet.** |
| "0 / 0" on an unowned business | A business with no units shows its empty storage as "0 / 0". Hiding the bar and its text until the first unit would read better. **Deliberately not changed yet.** |
| Disabled Collect looks enabled | In the panel, Collect is inactive while the storage is empty, but the default tint barely dims it. Greybox styling; the art pass replaces it. **Deliberately not changed yet.** |
| No business artwork | Everything is wired; the six `BusinessDefinition`s have no sprite, so every slot is hidden. |
| Ukrainian plurals | Entries are plain `{0}` formats, not Smart Strings; the Economy lines are worded to avoid a number before a plural noun. |
| SFX ids are strings in `EconomyPresenter` | Blocked on the audio system; `StubAudioService` logs them. |
| Prefabs are greybox | Functional and re-styleable; no pixel art yet. |
| `link.xml` unverified | Only a real IL2CPP device build proves the `EconomyStateDto` round trip and `WholeNumberLongJsonConverter`. |
| No PlayMode tests | The panel loop and the top-up confirmation would benefit. |
