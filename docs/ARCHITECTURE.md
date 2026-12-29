# Architecture — Kingdom Ruler (Unity)

> Companion to `GDD.md`. That document says *what* the game does; this one says *how* it's
> built. Read both before touching code. If a design change in the GDD implies an
> architecture change, update this document in the same change — don't let them drift.

---

## 1. Guiding principles

1. **Domain logic is plain C#, not MonoBehaviours.** Leveling math, offer generation, cost
   curves, save/load — none of it needs `GameObject`, none of it should require the Unity
   Editor to be open to unit test.
2. **One source of truth per piece of state.** The resource ledger (crystals, gold, 6
   characteristics, 6 trade resources) lives in exactly one place (`Systems/Ledger`, §4.3).
   Every module reads and writes it through that one API — nobody keeps a private duplicate
   of "how much wood the player has."
3. **Decoupling via events, not direct references.** The Trade module doesn't need a
   reference to the Laws module. Systems publish domain events on a lightweight event bus
   (`Systems/Events`); anyone who cares subscribes.
4. **Time is a seam, not `Time.time`.** Every timer in this game (law queue, trade refresh,
   resource regen, business storage) must survive the app being closed. Model these as
   "last-updated UTC timestamp + rate," compute elapsed progress on load/resume. Never use a
   countdown that only ticks while a MonoBehaviour's `Update()` is running.
5. **Feature-first folder structure.** The project is organized primarily by *module*
   (Laws, Trade, Economy, Cities, RandomOccurrences, Shop, Navigation), not by technical role,
   with the systems they all use (Ledger, popups, sound, save…) in `Systems/` and passive
   building blocks in `Shared/`. Changing Trade should mean working inside one folder, not
   hunting across scattered top-level role-based folders. This is what actually delivers
   "modifying one module shouldn't affect another" — see §3.
6. **DI via VContainer, MVP for UI.** One root `LifetimeScope`, created in the Bootstrap
   scene, registers every shared service and every module's Manager. UI follows
   Model–View–Presenter: **Manager** (plain C#, the Model — owns a module's behavior and
   talks to the Ledger) → **Presenter** (plain C#, mediates Manager ↔ View, unit-testable)
   → **View** (MonoBehaviour, dumb — renders and raises input events, owns DOTween
   animations). Keep to one root scope; only add a child `LifetimeScope` if a module has a
   concrete, demonstrated need for a different object lifetime — don't pre-slice scopes
   speculatively.
7. **Two abstraction seams built in from day one, even though both are simple today:**
   - **Save:** `ISaveService`, currently backed by a local JSON file (Newtonsoft.Json, see
     §5). No gameplay code should know or care that it's local.
   - **Purchasing:** `IPurchasingService`, currently a mock that instantly succeeds. Real
     store billing later is a second implementation of the same interface.
8. **No premature machinery beyond the above.** No ECS/DOTS, no Addressables, until the
   project's content size actually requires them. VContainer is the one piece of "framework"
   this project takes on, deliberately, in exchange for testability and clean composition —
   don't add a second DI mechanism or a deep tree of nested scopes alongside it.

## 2. Project setup & core packages

- **Unity version:** latest Unity 6 LTS (6000.3.x / "Unity 6.3 LTS" as of mid-2026) — confirm
  the current recommended LTS in Unity Hub when you create the project.
- **Render pipeline:** URP with the 2D Renderer (pixel-perfect camera support, room for 2D
  lighting later if the cozy art direction wants it).
- **Input:** the new Input System package — all interaction is touch (swipe-to-decide,
  tap), no need for the legacy Input Manager.
- **VContainer** — dependency injection. Lightweight and fast relative to older Unity DI
  containers (e.g. Zenject), which matters on mobile where startup time and GC pressure are
  real constraints. One root `LifetimeScope` in the Bootstrap scene. Plain C# classes
  (Managers, Presenters) get constructor injection; MonoBehaviours (Views) can't be
  constructor-injected in Unity, so they get method injection via `[Inject]`, registered
  with `RegisterComponentInHierarchy`/`RegisterComponentInNewPrefab` as appropriate.
- **Unity Localization** — every user-facing string goes through a String Table.
  **Status: live for Laws, Trade, Economy, Cities and the bottom nav bar** (locales `en` + `uk`); the
  other modules have no content or Views yet and adopt the same rules when they do.

  ### How it works, in short

  A String Table is a spreadsheet of `key → text`, one column per language. To show text you
  need two things: **which table**, and **which key**.

  `ILocalizationService.Resolve(table, key)` returns the text in the player's language.
  Missing entries come back as `[key]` — visible, never blank, never an exception. There is a
  `Resolve(table, key, args)` overload for text with numbers in it.

  **You never type a table name or a key at the call site.** Both come from the type that owns
  the text, so there is exactly one place to change and nothing can quietly disagree:

  | The text you need | Where its table + key come from | Example |
  |---|---|---|
  | Belongs to a data asset (a card, a characteristic) | that asset's `*Definition` type | `LawCardDefinition.StringTable` + `card.TitleKey` |
  | Fixed label on a screen, never changes at runtime | nowhere in code — a `LocalizeStringEvent` component on the prefab | the ACCEPT / REJECT stamps |
  | Built in code but has no data asset (a popup, a toast) | a small `<Module>UIText` class in that module | `LawsUIText.StringTable` + `LawsUIText.RefillConfirm` |

  **When the player changes language**, the `LocalizeStringEvent` components update themselves.
  Text built in code does **not** — a Presenter must subscribe to
  `ILocalizationService.LocaleChanged` and re-render. `LawsPresenter` does this in its
  constructor and unsubscribes in `Dispose`; every new Presenter that resolves text must do the
  same, or its labels will sit in the old language while the chrome around them switches.

  **Nothing renders before localization has loaded** — `GameEntryPoint` waits (see below).
  Do not remove that wait: neither path recovers from starting too early.

  The rest of this section is the reasoning behind those rules and the traps that produced them.

  ---

  **Keys are derived from data, never authored as fields.** A law card's text lives at
  `{CardId}.title` / `{CardId}.flavor`; a characteristic's name at
  `characteristic.{enumname}`. Content assets therefore carry *no* `TitleKey`-style fields —
  the id already is the key. Nothing to wire, nothing to mistype, nothing to drift. The cost
  is that a missing *table* entry only shows up at runtime, which is what the **content
  tests** exist to catch (§8): `LedgerDataTests` for anything Ledger-owned, `LawsContentTests`,
  `TradeTextTests`, `EconomyContentTests` and `CitiesContentTests` for each module's own keys, and
  `ResourceHeaderTextTests` for the header's.

  **A table name and its key derivation are owned by the type whose text they address** —
  together, on the same type, and never re-declared by the code that reads them.
  `LawCardDefinition` owns `StringTable` + `TitleKey`/`FlavorKey` +
  `BuildTitleKey`/`BuildFlavorKey`; `CharacteristicDefinition` owns `StringTable` + `NameKey`
  + `BuildNameKey`. Presenters and the content tests both resolve *through those members*.

  A **registry is an index, not an owner**: `CharacteristicRegistry` maps an enum to its
  definition and offers convenience lookups, but declares no table name of its own. Splitting
  the table onto the registry and the key onto the definition makes it ambiguous which type
  owns the convention — they are one fact and belong together.

  This matters more than it looks. A test that re-spells `id + ".title"` locally still
  passes while the game asks for something else — a green test and blank text on screen,
  which is the exact failure the test exists to prevent. Resolving through one definition
  makes that divergence impossible rather than merely unlikely.

  **Text with no data asset behind it** — a confirmation popup, an error toast, "Upgrade
  warehouse for {0} gold?" — has no `*Definition` to own it, but still needs resolving in code
  because it takes arguments or is chosen at runtime. It gets a small static **text-keys
  type** in the module that owns the screen, holding the table name and the key constants
  together:

  ```csharp
  public static class LawsUIText            // Modules/Laws/Scripts/UI/
  {
      public const string StringTable = "LawsUITable";
      public const string RefillTitle = "ui.refill.title";
  }
  ```

  **`public`, and a type of its own — not `internal`, and not nested inside the Presenter.**
  The content tests live in a *separate* assembly (`KingdomRuler.Tests.EditMode`), so an
  `internal` or privately-nested holder is invisible to them, and they would be forced back
  into re-typing the literals — which is the entire failure this rule prevents.

  Same rule, same shape as a `*Definition` — one declaration, imported by both the Presenter
  and the module's content test (`TradeTextTests` walks `TradeUIText.AllKeys` instead of
  repeating literals). Put it beside the Presenter that uses it; promote it out of the module
  only if the text itself becomes something a second module needs, by the usual ownership test.

  A string resolved **only** by a `LocalizeStringEvent` component on a prefab — a button
  caption, a tab label — has no code reference at all and is not checked: fixed chrome is on
  screen the moment its screen opens, so a gap there cannot go unnoticed. The moment a string
  is resolved from code, it goes on the module's keys type, and from there into its test.

  **Which table** — same ownership test as the leveling curve (§4.3): *would a second
  mechanic need the identical string?*

  | Table | Holds | Because |
  |---|---|---|
  | `Systems/Localization/Tables/SharedTable` | characteristic names, bonus names, cross-cutting words, the big-number suffixes (`{0}K`, `{0} тис.`) | Cities and Random Occurrences need the identical strings; every screen that shows gold needs the suffixes |
  | `Modules/<X>/Localization/<X>UITable` | that screen's fixed chrome | small, stable, changes with the screen |
  | `Modules/Trade/Localization/TradeUITable` | Trade's chrome **and** its arg-taking messages | messages built from arguments are resolved from code, so it owns a `TradeUIText` keys type — see below (Laws' table has `LawsUIText` for the same reason) |
  | `Modules/Cities/Localization/CitiesUITable`, `CitiesTable` | the Kingdom screen's messages (`CitiesUIText`); city names and descriptions, keyed by `CityId`, and region names, keyed by `RegionId` | the same split as Laws; regions and cities share one content table, because they are written and translated together. Random Occurrences shows city names too and finds them through `CityText` in the Ledger |
  | `Modules/RandomOccurrences/Localization/OccurrencesUITable`, `OccurrencesTable` | the letter window's messages (`OccurrencesUIText`); every occurrence's texts, keyed by `OccurrenceId`, and the characters' names, keyed by `CharacterId` | the same split as Laws |
  | `Modules/Economy/Localization/EconomyUITable`, `BusinessesTable` | Economy's chrome and code-built messages (`EconomyUIText`); business names and flavor, keyed by `BusinessId` | the same split as Laws: a UI table, and a content table that grows with the businesses |
  | `Modules/Navigation/Localization/NavigationUITable` | the bottom bar's tab labels | the middle row's pattern — Navigation is a module (§4.6). Nothing outside the nav bar draws the word "Laws", so these are chrome, not cross-cutting words. It is resolved only by `LocalizeStringEvent` components, so no code names it and no test checks it — the tabs are on screen from the first frame |
  | `Systems/ResourceHeader/Localization/ResourceHeaderUITable` | the header's tooltip texts (`ResourceHeaderUIText`) | only the header shows them; the resource names inside them come from `SharedTable` |
  | `Modules/<X>/Localization/<X>…Table` | that module's content, keyed by id | grows with authored content; what a translator is handed in bulk |

  **Who resolves it** — two paths, and the split is not stylistic:

  - **Static chrome** (fixed at author time, one GameObject: ACCEPT, REJECT, an empty-state
    line) → a `LocalizeStringEvent` component in the prefab. No code.
  - **Dynamic content** (derived from data, composed, or inflected: card title and flavor,
    characteristic name, anything with a count in it) → resolved in the **Presenter** via
    `ILocalizationService` and delivered through the view-data structs. It cannot use
    the component: the entry to fetch isn't known until runtime, a composed or pluralized
    string is not a single entry, and pointing a component at a card title would hand the
    View back the data reference the MVP split exists to remove.

  **Two hazards — see `docs/modules/Laws.md` §6.13:**
  1. Localization initialises **asynchronously**, and neither path recovers from rendering
     too early. `GameEntryPoint` therefore waits on `ILocalizationService.WhenReady` before
     loading a scene. Don't remove that gate on the theory that placeholders are a
     transient first-frame flash — they are permanent.
  2. Subscribe to `SelectedLocaleChanged` **after** initialisation completes. A handler
     attached before it is silently never invoked.
- **DOTween** — UI animation. Lives in the **View** layer only. A Presenter tells a View
  "show accepted state"; the View decides *how*, including which DOTween sequence plays.
  Presenters and Managers should never construct a `Tween` directly — that's presentation
  detail leaking into logic.
- **UGUI + TextMeshPro** (no UI Toolkit). **One layout serves every screen shape: phones, tablets and open
  foldables. Every root canvas is scaled as in §4.8.** Split UI onto **separate Canvases by concern**:
  each of the 5 bottom-nav screens gets its own Canvas, and within a screen, anything that
  animates or updates frequently (a ticking currency counter, an animating law card) gets
  its own Canvas or nested sub-canvas so it doesn't force a rebuild of static sibling UI.
  A Canvas is the unit of *rebuild* — dirty one Graphic and every Graphic sharing that canvas
  re-batches — so the thing to isolate is whatever changes per frame. `Image.fillAmount` is
  the easy one to miss: it dirties vertices, so any tweened progress bar or ring re-batches
  its whole canvas every frame it animates.

  **A nested Canvas needs its own `GraphicRaycaster`.** Graphics register to the nearest
  Canvas, so the parent's raycaster cannot see them: split a panel onto its own Canvas and
  every button inside it goes dead, silently and with no error. Add the raycaster with the
  Canvas, and verify with an actual raycast rather than by invoking `onClick` — invoking the
  handler directly bypasses the raycaster and passes either way. `overrideSorting` is a
  separate concern: needed only when the sub-canvas must draw above its siblings, never for
  rebuild isolation.

  For the pixel-art look, prefer a bitmap-style font asset in TMP over a smooth vector font,
  to stay visually consistent with the art.
- **Newtonsoft.Json** — save serialization (see §5 for the IL2CPP caveat). Install via
  Unity's official package (`com.unity.nuget.newtonsoft-json`), not a manually vendored DLL.
- **Pixel-perfect camera:** URP's Pixel Perfect Camera component; fix a reference resolution
  and PPU up front and hold to it for all art.

## 3. Folder structure

`_Game/` has four top-level folders. Each has a one-line test, so a new piece of code has exactly
one place to go:

| Folder | Holds | The test |
|---|---|---|
| `Modules/` | one game mechanic or screen each — Laws, Trade, Navigation… | **nothing else may call it.** A module is a leaf. |
| `Systems/` | what any module may use — the Ledger, popups, sound, haptics, save… | **it does something:** it has state or behaviour, and you get it through injection |
| `Shared/` | passive building blocks — fonts, UI atoms, static helpers | **it is used directly:** referenced on a prefab or called statically, with no state of its own |
| `Core/` | the composition root (`Bootstrap/`) | the one place allowed to know every module, because it registers them (§4.1) |

**Dependencies run one way: `Core → Modules → Systems → Shared`.** One assembly per folder makes
the compiler enforce it — `KingdomRuler.Shared` references nothing of ours, `KingdomRuler.Systems`
references only Shared and packages, and each `KingdomRuler.Modules.<X>` references Systems and Shared but no
other module. A Shared helper that reached for the Ledger, or a system that reached for a module,
simply does not compile.

The test that settles the borderline cases: **if a module would need to call it, it cannot be a
module**, because modules never reference each other. Navigation is a module today because nothing
calls it; the first module that needs to switch screens itself (a "go to the Shop" button in a
popup, say) is the trigger to move it into `Systems/`.

A system keeps everything it owns together, even when part of it looks like something else:
`ConfirmPopup` stays in `Systems/Popups` although it is a UI component, and `SharedTable` stays in
`Systems/Localization/Tables` although it is data. Module-specific popups and string tables stay in
their module.

```
Assets/
  _Game/
    Core/
      Bootstrap/
        Scripts/            # Bootstrap scene entry point, root VContainer LifetimeScope and
                            # GameStateCoordinator — the classes that legitimately know every
                            # module (§4.1). Namespace KingdomRuler.Core.
    Systems/                # assembly KingdomRuler.Systems
      Events/               # EventBus — the pub/sub MECHANISM only, no message types (§4.2).
                            # Named Events, not EventBus: a namespace may not share its
                            # class's name, or C# resolves `EventBus` to the namespace.
      Ledger/
        Scripts/            # KingdomLedger (the one source of truth) and the shared
                            # DefinitionRegistry / IDefinition at the root, then one
                            # folder per game resource holding everything about it — type,
                            # state, definition, registry and its rules. All one namespace,
                            # KingdomRuler.Systems.Ledger: the folders organize, they do not
                            # split the namespace (every caller would gain a using for nothing).
          Characteristics/  # …incl. CharacteristicLevelingCurve (the points-required formula)
                            # and CharacteristicLeveledUpEvent
          TradeResources/   # …incl. TradeResourceChangedEvent
          Gold/             # GoldChangedEvent — the rest of gold still lives in KingdomLedger
          Crystals/         # CrystalsChangedEvent — likewise — and CrystalPricing, what missing
                            # resources cost in crystals
          Costs/            # ResourceCost: gold, trade resources and characteristic levels asked for
                            # at once, checked and paid as one (§4.3)
          Kingdom/          # KingdomState: the cities standing, the furthest region and the XP;
                            # KingdomLevelCurve. Written only by Cities, read by anyone (§4.3).
                            # CityText: where a city's name is, for whoever knows only its id
                            # Each resource's bus event lives in its folder (§4.2 tier 2).
        ScriptableObjects/  # mirrors Scripts/: one folder per resource
          Characteristics/  # the CharacteristicRegistry + one CharacteristicDefinition each
          TradeResources/   # the TradeResourceRegistry + one TradeResourceDefinition each
      Bonuses/              # the passive bonuses active now, by source and kind (§4.9)
        Scripts/            # ActiveBonuses, BonusType, BonusText (where the kinds' names are)
      Popups/               # the popup system — see §4.7
        Scripts/
          Core/             # the mechanism: PopupSystem, popup base classes, registry
          ConfirmPopup/     # one folder per kind of popup — see "Systems with variants"
        Prefabs/
        ScriptableObjects/  # PopupRegistry.asset
      Localization/
        Scripts/            # ILocalizationService, UnityLocalizationService
        Tables/             # SharedTable — strings more than one module needs (§2)
      ResourceHeader/       # the bar at the top of every screen (GDD §13). A system, because
                            # screens make resources fly to it
                            # (docs/modules/ResourceHeader.md)
        Scripts/            # ResourceHeaderView, ResourceHeaderPresenter, its text keys;
                            # Items/ — one of the four counters; Tooltip/ — the one tooltip
                            # they share, its rows and their data; Flights/ — resources
                            # flying to a counter or dropping from it, and the
                            # "+13" label
        Prefabs/            # ResourceHeader, placed in the Bootstrap scene, the
                            # tooltip's two kinds of row, and AmountLabel
        Images/             # placeholder icons
        Localization/       # ResourceHeaderUITable
      Save/
        Scripts/            # ISaveService, LocalJsonSaveService, versioned DTOs, link.xml
      Purchasing/
        Scripts/            # IPurchasingService, MockPurchasingService
      Audio/
        Scripts/
        ScriptableObjects/  # AudioConfig + sound-clip registry
      Haptics/
        Scripts/
      Clock/
        Scripts/            # IClock + GameClock — the time, and the 4 Hz tick every
                            # time-driven system subscribes to (§4.5)
      Settings/             # NOT BUILT YET — the settings panel (GDD §14): language, volumes,
                            # haptics. A system, not a module, because its values steer Audio,
                            # Haptics and Localization; stored apart from the save (§5)
    Shared/                 # assembly KingdomRuler.Shared
      Fonts/
      UI/                   # UI atoms: buttons, toasts, currency pips
        Scripts/            # SafeAreaFitter — notch/gesture-bar insets (§4.6);
                            # GridColumnFitter — grid columns that share the whole width (§4.8)
        Prefabs/
      Text/                 # TimeFormat, NumberFormat (big numbers: 9,999 · 12.3K · 1.23M,
                            # truncated, never rounded up) — static formatting helpers. The
                            # number suffixes' keys are owned by NumberSuffixes; a Presenter
                            # gets them from ILocalizationService.ResolveNumberSuffixes()
                            # and passes them in, since Shared cannot
      Accrual/              # WholeUnitAccrual — the whole-unit fill shared by warehouse regen and
                            # business storages (§4.5)
    Modules/
      Navigation/           # the bottom nav bar — see §4.6. 4 classes; it deals only in
        Scripts/            # ScreenId, and binds screens as plain GameObjects
        Prefabs/            # BottomNavBar.prefab
        Localization/       # NavigationUITable — the tab labels
      Laws/                 # the reference module shape — see "Inside a module" below
        Scripts/
          Data/             # what designers author: ScriptableObject types and the types
                            # serialized inside them (LawCardDefinition, LawsConfig…)
          Model/            # the mechanic, plain C#: LawsManager (entry point, the only
                            # class touching the Ledger and clock) + its pure helpers
          UI/               # LawsPresenter, LawsScreenView, LawsUIText at the root;
            Card/           # one folder per UI component, holding its View and the
            CharacteristicDial/  # view data it draws
        Localization/       # this module's String Tables: one for UI chrome, one per
                            # content type keyed by id (§2)
        ScriptableObjects/
          Config/           # LawsConfig.asset — queue cap, replenish time, crystal costs
          LawCards/         # one LawCardDefinition asset per card
        Prefabs/
        Images/             # sprites/textures for this mechanic (see note below)
      Trade/                # Laws' shape: Data/ (TradeConfig), Model/ (TradeManager + pure
                            # helpers), UI/ (one folder per component); Config/ only — offers
                            # are generated, not authored (docs/modules/Trade.md)
      Economy/              # Laws' shape: Data/ (BusinessDefinition, EconomyConfig), Model/
                            # (EconomyManager + BusinessHolding, BusinessProduction, BusinessPricing),
                            # UI/ (one folder per component); ScriptableObjects/Config/ and
                            # Businesses/ (one asset per business) (docs/modules/Economy.md)
      Cities/               # the Kingdom screen (GDD §9), docs/modules/Cities.md. Laws' shape:
                            # Data/ (CityDefinition, RegionDefinition, CitiesConfig), Model/
                            # (CitiesManager, which keeps no state: the kingdom is in the Ledger),
                            # UI/ (KingdomScreenView, one folder per component);
                            # ScriptableObjects/ Config/, Regions/, and Cities/ with a folder per region
      RandomOccurrences/    # the letters on the Kingdom screen (GDD §10), docs/modules/RandomOccurrences.md.
                            # Data/ (OccurrenceDefinition with a type each for news, incidents and decisions,
                            # CharacterDefinition, OccurrencesConfig), Model/ (OccurrencesManager +
                            # OccurrencePicker: which one comes next, OccurrenceAmounts: from shares to
                            # amounts), UI/ (OccurrencesPresenter; Letter/ — the letter on the Kingdom screen
                            # and the badge on its tab; OccurrencePopup/ — the opened letter; DecisionOption/ —
                            # one answer to a decision; CostLine/ — one thing it costs; ChangeLine/ — one line of
                            # what a letter gave or took); ScriptableObjects/ Config/,
                            # Characters/, and Occurrences/ with a folder per type
      Shop/                 # EMPTY until built (GDD §11)
    Scenes/
      Bootstrap.unity        # loads first: root LifetimeScope, services, then loads Main
      Main.unity              # the 5 screens live here as Views under their own Canvases,
                              # plus the BottomNavBar that toggles between them (§4.6)
  Tests/
    EditMode/
      Modules/               # mirrors Modules/ — one test folder per module
      Systems/               # mirrors Systems/ — Ledger/ plus the service tests and the
                             # shared test fakes (TestServiceFakes)
      Shared/                # mirrors Shared/ — Text/ (TimeFormat, NumberFormat), Accrual/ (WholeUnitAccrual)
    PlayMode/                 # sparse — only for things that need the Unity runtime
docs/
  GDD.md
  ARCHITECTURE.md
  modules/
    Laws.md              # per-module architecture — see note below
    Trade.md             # ditto, for the Trade mechanic
    Economy.md           # ditto, for the Economy mechanic
    Cities.md            # ditto, for the Cities mechanic
    RandomOccurrences.md # ditto, for the Random Occurrences mechanic
    Popups.md            # the popup system
    ResourceHeader.md    # the resource header, also a system
CLAUDE.md
```

**Group by type within whatever folder you're in.** Inside a module: `Scripts/`, `ScriptableObjects/`
(split into `Config/` and one folder per content type), `Prefabs/`, `Localization/`. Inside a
system: `Scripts/`, plus `Prefabs/` or `ScriptableObjects/` only if it has any. **Each module and
system holds what it actually contains** — the folders are not stamped out identically, and an
empty one is not created for symmetry. Namespaces mirror the folders: `KingdomRuler.Systems.Ledger`,
`KingdomRuler.Modules.Navigation`, `KingdomRuler.Shared.UI` (exceptions in §10).

**This tree is the recommended shape, not an exhaustive whitelist.** A module may add asset folders
the tree doesn't list — `Images/` for that mechanic's sprites and textures, `Audio/`, `Fonts/` —
whenever it keeps the mechanic's assets next to the mechanic. What the tree *is* strict about is the
`Scripts/` split below and the `Config/` vs. content split (§7), because those carry real
architectural meaning. Adding a sprite folder does not need a doc update; adding a new **script
folder role** or a new top-level folder under `_Game/` does.

### Inside a module: `Data/`, `Model/`, `UI/`

A mechanic module's `Scripts/` has three folders, one per layer, and dependencies run
**`UI → Model → Data`**:

| Folder | Holds | Namespace |
|---|---|---|
| `Data/` | What designers author: ScriptableObject types and the plain types serialized inside them (an effect struct, an enum). No behaviour beyond small derivations (a localization key, picking an effect array). | `KingdomRuler.Modules.<X>` |
| `Model/` | The mechanic, plain C#. The **Manager** is its entry point and **the only class that touches the Ledger or the clock**; every transaction lives there, each price beside the method that charges it. Everything else in `Model/` is pure: handed the time, returns results, directly unit-tested. | `KingdomRuler.Modules.<X>` |
| `UI/` | The Presenter, the screen View, the module's `<X>UIText` keys, and **one subfolder per UI component** holding its View and the view-data struct it draws (`Card/LawCardView` + `Card/LawCardViewData`). | `KingdomRuler.Modules.<X>.UI` |

`Data/` and `Model/` share the module namespace because the composition root, the save coordinator,
the Presenter and the tests all use both; splitting them would only add `using` lines. `UI` gets its
own because it marks the one rule that matters — **the model never references the UI** — and a
`using …<X>.UI` in a model file is easy to spot.

A module-local bus event, when one is ever needed, goes in `Scripts/Events/` (§4.2 tier 3).
`docs/modules/Laws.md` is the worked example of this shape.

### Systems with variants: split `Scripts/` into Core plus one folder per variant

Group by type at the top level as everywhere else — `Scripts/`, `Prefabs/`,
`ScriptableObjects/`. But when a system is made of **several variants of the same thing** —
kinds of popup, kinds of offer — split `Scripts/` further, by variant:

```
Systems/Popups/
  Scripts/
    Core/            the mechanism itself: base classes, the registry, PopupSystem
    ConfirmPopup/    everything code-side for one variant
    <Variant>Popup/  the next one, laid out the same way
  Prefabs/
  ScriptableObjects/
```

Without this, a variant's view, model and result type scatter across role folders and nothing
shows which files belong together.

The test for where a file goes: **delete a variant's script folder, and `Core/` must still
compile.** If it would not, something variant-specific has leaked into the core. Namespaces
follow the folders (`…Popups` for the core, `…Popups.Confirm` for the variant).

### Naming

- **A name says what the thing is responsible for** — not how it is implemented, not where it
  happened to be written first.
- **Call sites should read as a sentence.** `if (choice == ConfirmPopupChoice.Confirm)`
  reads; `if (result.Or(No) == Yes)` has to be decoded. When a call site needs a comment to be
  understood, rename before commenting.
- **Members of one family share a prefix**, so they sort together and nobody has to guess the
  odd one out: `ConfirmPopup`, `ConfirmPopupData`, `ConfirmPopupChoice`.
- **Paired operations get paired names** that make the difference obvious:
  `Choose(choice)` / `Close()`, `Show(data)` / `Ask(data)`.
- **One word, one meaning, project-wide.** "Manager" is a plain-C# module Model; "Event" is a
  message on the bus. Where something must break a convention, say so in its doc comment.
- **An object owns itself, not its surroundings.** A view is responsible for its own content,
  animation and lifecycle; where it sits relative to its siblings, or on a canvas it did not
  create, belongs to whatever owns that canvas. If a method on a child only makes sense in
  terms of the parent's layout, it belongs on the parent.
- **No unused public API.** Delete it. The exception is a deliberate hook with a known first
  caller, which says so in its doc comment — otherwise the next reader has to work out whether
  it matters.

### Per-module architecture docs (`docs/modules/`)

This document covers rules that apply to *every* module. Once a module grows past a handful of
classes, it gets its own file under `docs/modules/` describing its layers, its state model, its data
flows, and — most importantly — the decisions inside it that look arbitrary from the outside and
would otherwise be undone by accident. A **system** (`Systems/`) that grows past a handful of classes
gets one too — `Popups.md` and `ResourceHeader.md` — even though it is not a module; the folder is
"per-system architecture", not "per-module" in the §3 sense.
`docs/modules/Laws.md` is the worked example and the template
to follow; write the equivalent for a module when someone other than its author needs to extend it.

## 4. Core systems

### 4.1 Composition root (`Core/Bootstrap`)

The Bootstrap scene holds the root `LifetimeScope`. It registers, in order: shared services
(Clock, Save, Purchasing, Audio, Haptics, Localization), the Ledger, then each module's
Manager. This is the only place that constructs top-level services — everything downstream
receives what it needs through injection, it doesn't look anything up itself.

`GameEntryPoint` then runs, in this order, and the order is load-bearing:

1. **Hydrate** state from the save (`GameStateCoordinator.LoadOrInitialize`). Views render
   whatever they find on `Start`, so a module initialised after its View has already
   rendered shows a blank screen until the next change.
2. **Wait** for localization (`ILocalizationService.WhenReady`). Without it the chrome keeps
   its authored English and every Presenter-built string stays on a `[key]` placeholder —
   permanently. Neither path self-heals.
3. **Load** `Main` additively.
4. **Inject** each root of the loaded scene. The root scope lives in Bootstrap and
   VContainer only wires MonoBehaviours it can see in its own scene, so Views in an
   additively-loaded scene are invisible to it without this step. Doing it here — rather
   than giving `Main` a child scope — keeps the single-root-scope rule in §1.6 intact.
5. **Show** the resource header. It waits in Bootstrap, invisible, until there is something to show.

A service that needs asynchronous startup hooks into step 2 rather than inventing its own
gate. If a second one ever appears, that is the point to generalize `WhenReady` into a list
of awaited services — not before.

### 4.2 Event bus (`Systems/Events`) and where event types live

A minimal typed pub/sub, registered as a singleton in the root scope so anyone can inject it.
Presenters subscribe to update Views without polling.

**"Event" always means a message on this bus.** The news/incident/decision mechanic in `GDD.md` §10 is called
*Random Occurrences* precisely so the word stays unambiguous — don't reintroduce "event" as a name
for that mechanic.

Event *types* live in one of three places, by who is allowed to subscribe:

**Tier 1 — `Systems/Events/`: the mechanism only.** `EventBus.cs` and nothing else. No message types
live here.

**Tier 2 — in the Ledger, next to the resource each one describes: cross-module ledger events.**

| Event | Folder (`Systems/Ledger/Scripts/…`) |
|---|---|
| `CharacteristicLeveledUpEvent` | `Characteristics/` |
| `TradeResourceChangedEvent` | `TradeResources/` |
| `GoldChangedEvent` | `Gold/` |
| `CrystalsChangedEvent` | `Crystals/` |

These describe changes to the one shared source of truth, so any module may subscribe — this is the
tier the Random Occurrences mechanic reaches across modules through. Each sits with its resource
because it is *about* that resource: whoever changes how a characteristic levels finds the event
that announces it in the same folder (§3, "one folder per resource"). The bus and the Ledger share
the `KingdomRuler.Systems` assembly, so this is a choice of folder, not an assembly constraint —
which is exactly why tier 1's "mechanism only" rule has to be stated rather than enforced.

**Every bus message type ends in `Event`.** Beside definitions, states and registries in a resource
folder, the name is the only thing that marks a type as a message on the bus — and it reinforces
that "event" means exactly that here. Call sites still read as a sentence:
`Subscribe<CharacteristicLeveledUpEvent>(…)`. (A plain C# `event Action` on a class is not a bus
message and keeps a plain name, like `LawsManager.QueueChanged`.)

**A cross-module bus event that is not about a Ledger resource has no home yet**, deliberately: no such
event has a publisher and a subscriber today. (`ActiveBonuses.Changed` is a plain event: whoever listens
holds that object anyway, §4.9.) Modules cannot reference each other, so the first real
one has to live in `Systems/`; it decides where then, rather than a folder existing for it now. Check first whether a
small view will do: the badge on the Kingdom tab for a waiting letter is a view of Random Occurrences placed on the
tab, so nothing has to cross from one module to the other (§4.6).

Not every cross-module need is an event. Random Occurrences needs to know which cities the player
owns. That is **state**, so it lives in the Ledger and is read there (§4.3), rather than being
announced by Cities and mirrored by each listener.

**Tier 3 — `Modules/<X>/Scripts/Events/`: module-local events.** Namespace
`KingdomRuler.Modules.<X>`. Published and subscribed entirely inside one module. If something outside
the module needs to subscribe, that's the signal it belongs in tier 2, not a reason to reach into the
module's namespace. **No module has one today**, so the folder is created when a module first earns
it — see the next paragraph for why.

**Before adding a tier-3 event, check you need the bus at all.** When the only subscriber already
holds a direct reference to the publisher (a Presenter and its own Manager, say), a plain
`event Action` on the publisher is simpler, typed, and doesn't need an unsubscribe on the bus. Reach
for the bus when the publisher shouldn't have to know who's listening.

Worked example: `LawsManager.QueueChanged` is a plain event. Its only subscriber is `LawsPresenter`,
which is constructed with that manager, so `LawsManager` needs no `EventBus` at all. The trigger to
promote it to tier 2 would be a subscriber outside Laws, such as a bottom-nav badge showing how many
cards are waiting.

### 4.3 The Ledger (`Systems/Ledger`)

One class, `KingdomLedger`, owns:
- Gold and Crystals (simple amounts). Gold is a `long` capped at `KingdomLedger.MaxGold`
  (999,999,999,999,999 — far beyond play, and just under 10¹⁵ so a display needs no suffix past
  "T"). `AddGold` stops at the ceiling and returns how much fitted, so whoever adds keeps what did
  not — a collect leaves it in the storage. The load clamps to it, and `SetGold` refuses above it.
- 6 `TradeResourceState` (whole-unit amount and capacity, and when the unit in progress started)
- 6 `CharacteristicState` (level, points-into-current-level, permanent level floor)
- **Kingdom progression**, one `KingdomState` (`GDD.md` §9). It holds a list of the cities standing now,
  each with the spot it stands on. Any city can go on any spot of its region, so without the spot the
  cities would change places after a reload. The furthest unlocked region is saved too, because an
  unlock outlives a demolish that drops the population again. Next to them is the kingdom's XP (a
  `long`, never decreasing). Cities is the only writer. Anyone may read: Random Occurrences checks city
  ownership here (`GDD.md` §10). The level is calculated from XP by `KingdomLevelCurve`. XP itself is
  **stored, not calculated**, because rebuilding a city grants XP again, so no list of standing cities
  can reproduce it. `AddCity` places a city and grants its XP in one call, so neither can happen alone.
  The Ledger knows cities and regions **only by id**: whether an id still exists, and which region is
  further, is Cities' content.

It also owns the **leveling math** — the points-required-per-level curve — even though today only
Laws exercises it. Anything that mutates a characteristic (Laws now, Random Occurrences later per
the GDD) calls into this one implementation rather than each module reimplementing or duplicating
it. What points cost in crystals is Ledger-owned for the same reason (below). **Characteristic points are
integers** throughout — the curve, the state, the API and card effects — and a level's requirement
is capped (`MaxPointsRequired`, far beyond play) so arithmetic on it can never overflow.

**The curve is a formula, not a table, and the Ledger holds it — callers do not pass it in.**
Concretely:

- `CharacteristicLevelingCurve` (`Systems/Ledger/Scripts/Characteristics/`) is a **static class**:
  three constants (`BasePoints`, `GrowthFactor`, `RoundToNearest`) and the `GDD.md` §6 formula,
  `PointsRequired(level)`. These are rules of the Ledger, so they live in its code — nothing is
  wired, injected or configured, and retuning is a code change (`GDD.md` §6 says so).
- `PointsRequired` is **always strictly positive** — load-bearing, because the Ledger's level-up
  loop would otherwise never terminate. With fixed positive constants that holds by construction,
  and a test checks it across 200 levels so an edit to the constants cannot break it unnoticed.
- Only `KingdomLedger` calls it. Callers ask the Ledger (`PointsRequiredForLevel`,
  `PointsRemainingForNextLevel`), and `AddCharacteristicPoints` / `ReduceCharacteristicPoints` take
  `(type, points)` only — no caller can supply a curve of its own. A reduction stops at zero progress and
  returns the points really lost, which is the number a player is shown.

The curve is constants rather than a config asset because only the Ledger reads it: an asset would
need a bootstrapper field, wiring and runtime validation for no reader but the Ledger.

**Never let a caller supply the curve.** An API that takes it as a parameter lets each mechanic pass
its own, and **the same characteristic then levels at different rates depending on which mechanic
touched it.**

**Note on the permanent level floor.** `GDD.md` §6 guarantees a characteristic never drops below a
level it has reached. That is satisfied by clamping points at 0 within the current level — the floor
is always exactly the current level, so it is not tracked as a separate field. If a future mechanic
needs a floor that genuinely diverges from the current level, that's a real design change: update
the GDD first.

**Notify only once the mutation has settled.** The event bus is synchronous, so a subscriber runs
*inside* the call that changed the state. Finish mutating, then publish — never publish from inside
a loop that is still applying changes, or a Presenter can render a half-applied state.

**A throwing subscriber never reaches the publisher.** `EventBus` logs it and carries on delivering,
the same policy as `GameClock` (§4.5). The Ledger publishes mid-transaction — a level-up inside a
card's effects — so a rethrow would abandon the rest of that transaction.

**Ledger state is read-only outside `KingdomRuler.Systems`.** `GetCharacteristic` and
`GetTradeResource` return state objects with `internal` setters, so a module can read them but every
change goes through a `KingdomLedger` method — and through its validation and events.

**Trade amounts are integers, like characteristic points.** Stock, capacity and every amount the
API moves are whole units — one number per resource, the one on screen, with no rounding for two
mechanics to disagree on. Regeneration keeps no fraction either: a warehouse gains **one unit every
`TicksPerDay / capacity`** (an empty one is full in exactly 24 h at any size), and
`LastUpdatedUtc` is the moment the unit now in progress started, so the partial unit lives in the
timestamp. The algorithm is `Shared/Accrual/WholeUnitAccrual` (§4.5), exact at any capacity;
`TradeResourceState` only fixes its period at one day. `KingdomLedger.MaxWarehouseCapacity`
(10,000,000) is a sanity ceiling on tuning, not an arithmetic limit: `SetWarehouseCapacity` and
`LoadFromDto` clamp to it and log. Regen's read-outs — `TimePerUnit`, `NextUnitProgress(now)`,
`TimeUntilFull(now)` — are on `TradeResourceState`, because they are regen's rules; they take `now`
because the Ledger holds no clock. The save reads every whole-number field through
`WholeNumberJsonConverter` (`int`) or `WholeNumberLongJsonConverter` (`long`: gold), so a file
holding `25.0` or `87.34` still loads; a number beyond `long` saturates and the field's own load
clamps it.

#### Where new math goes — the ownership test

Every mechanic brings its own calculations (warehouse upgrade costs, business profit, offer
valuation). Almost none of them belong in `Systems/Ledger`. Ask one question:

> **If a second mechanic performed this same operation, would the result have to match?**

- **Yes → `Systems/Ledger`.** The math governs how shared state changes, and divergence would be a
  bug. This set is small and mostly closed: the characteristic leveling curve (Laws and Random
  Occurrences both award points) and the trade-resource regen rate derived from warehouse capacity.
- **No → the module's own `Model/`.** The math produces a number *that module* then asks the Ledger
  to move. The Ledger neither knows nor cares how it was derived, and nothing else computes it.
  Trade's `WarehouseCurve` is this kind
  today, as are Economy's unit prices and production rate (`BusinessPricing`, `BusinessProduction`),
  and Cities' region population percentage and region bonus (`RegionPopulation`, `RegionBonus`). The storage *fill* is shared instead: business storages and
  warehouses must fill identically, so the algorithm lives in `Shared/Accrual/WholeUnitAccrual`,
  which the Ledger and Economy both call — while each keeps its own state (§4.5).

Worked example: the leveling curve is Ledger-owned because two mechanics award characteristic points
and a stat must level at one rate.

**What missing resources cost in crystals is Ledger-owned too** (`GDD.md` §12). Several screens sell the
same thing, and it must cost the same on each of them. The static `CrystalPricing`
(`Systems/Ledger/Scripts/Crystals/`) holds the formulas and their constants, as `CharacteristicLevelingCurve`
does, and callers ask the Ledger: `CrystalPriceOfPoints`, `CrystalPriceOfLevel` for several levels at once,
`CrystalPriceOfTradeResources` and `CrystalPriceOfGold`, which uses the gold per hour the Ledger holds. They only answer; the caller spends the
crystals in the same transaction as what they pay for.

**Do not inject module calculators into the Ledger.** Two reasons. Structurally, `KingdomRuler.Systems`
is referenced *by* the modules; for the Ledger to hold a Trade calculator, `Systems` would need a
reference back to `Modules.Trade` — an assembly-definition cycle Unity rejects. Semantically, letting
one module supply the policy for shared state makes every other mechanic depend on that module's
rules, which is the drift the Ledger exists to prevent. Modules compute a number and hand it to the
Ledger; they never hand the Ledger a way to compute.

Every module's Manager queries and mutates state through this one object — nobody holds a
private copy.

**Affordability is the Ledger's.** A city's cost combines gold, several trade
resources and minimum characteristic levels (`GDD.md` §9), and a Decision option can cost
several resources at once (§10). Each module could check those against the Ledger one resource at
a time, but then each would also have to spend them one at a time, and two mechanics could
disagree on what "affordable" means. Instead the Ledger takes a whole `ResourceCost`, which is also the block a
designer fills in on the asset:
- `MissingFrom` reports, per resource, what is missing;
- `TrySpend` spends the whole cost **all or nothing**, and announces it only once everything is taken.

The caller settles warehouse regen first (§4.5), because the Ledger holds no clock. Which cities a player may build, and how much a city is
worth to its region, stay in Cities: only Cities asks those questions.

**Economy reports its total gold per hour to the Ledger** (`SetGoldPerHour`). The header's gold tooltip shows it
(`GDD.md` §13) and occurrences scale with it (§10), and only Economy can calculate it. This
follows the warehouse precedent exactly: Trade owns the levels and hands the Ledger a capacity;
Economy owns the units and hands the Ledger a rate, on a new game, on every load, after every
purchase and when the income bonus changes. The Ledger stores the figure as reported and never calculates it. It is not in the save,
because it follows from the units owned and the bonus.

#### Shared *display* data: the registry pattern

The same ownership test decides where a thing's **presentation** lives, not just its math.
`CharacteristicRegistry` + `CharacteristicDefinition` (`Systems/Ledger/`) hold the icon and
name key for each of the 6 characteristics, because Laws draws them on its bars, Cities needs
them for purchase requirements, and Random Occurrences for outcome text. A module injects the
registry and asks; it does not re-derive.

**This is the pattern to copy** for any per-thing metadata more than one module displays —
trade resources were the obvious next one, and `TradeResourceRegistry` +
`TradeResourceDefinition` now follow it exactly (`resource.stone` … `resource.clay`, in
`SharedTable` beside the characteristic names). Three rules make it work:

1. **Name it for what it is, not for whoever needed it first.** `CharacteristicRegistry`, not
   `LawCharacteristicRegistry`. The name is what grants the next person permission to reach
   for it.
2. **Localization keys are computed, never serialized.** `CharacteristicDefinition.NameKey`
   derives from the enum member. A hand-typed `nameKey` field can be mistyped and can drift
   from the asset that declares it — the same reason `LawCardDefinition` has no `TitleKey`
   (§2). Only what genuinely cannot be derived — a sprite reference — is authored.
3. **A registry of separate assets, not one asset with inline blocks** (`CLAUDE.md` §7), and
   it is checked: a missing or duplicate type fails `LedgerDataTests`, and unassigned art is
   reported there as a warning (§8). A half-wired registry degrades rather than breaking —
   `NameKeyFor` falls back to the derivation, so text keeps working and only the icon is
   absent.

**Both registries share one implementation**, `DefinitionRegistry<TType, TDefinition>`
(`Systems/Ledger/Scripts/`), over definitions implementing `IDefinition<TType>` (type, icon, name
key). A new kind of registered thing is a definition asset type implementing that interface plus a
sealed registry subclass that supplies its key derivation — a few lines each.

Presenters read the registry and pass the resolved sprite out on their view-data struct; Views
never hold the registry themselves, for the same reason they never hold a content asset.

### 4.4 Per-module Managers, Presenters, Views (`Modules/*`)

Each module's Manager — `LawsManager`, `TradeManager`, `EconomyManager` and `CitiesManager` today; Random
Occurrences and Shop get theirs when they are built — owns the behavior specific to its mechanic — card
queueing, offer generation, business accrual — and calls into `KingdomLedger` to actually
move resources. Modules don't call each other directly; coordination happens through the
event bus, except for reads that legitimately need the shared Ledger (e.g. Cities checking
characteristics — that's reading the one shared source of truth, not module-to-module
coupling).

Each screen follows MVP: **View** (MonoBehaviour — layout, DOTween, forwards taps/swipes as
plain events) → **Presenter** (plain C#, injected with the module's Manager, subscribes to
its changes, decides what the View should show) → **Manager** (the Model). Presenters are
unit-testable without ever instantiating a View. The folder layout is in §3, "Inside a module".

**What the composition root registers per module:** its config, its Manager and its Presenter —
nothing else. The Manager constructs its own helpers (Laws' `LawQueue`, `LawDeck`,
`ReplenishmentTimer`), so the bootstrapper reads as a list of mechanics, not of their internals.

**One Presenter per screen, and it holds no Unity UI types.** It turns model state into view-data
structs, carries player actions back to the Manager, and raises sound and haptics.

**The View holds the Presenter; the Presenter never references the View.** The View is injected with
its Presenter, subscribes to its events, reads its state and calls its commands. The Presenter only
exposes state, events and commands, and never references the View, so it is tested without a fake
View and outlives scene reloads. (Pattern literature calls this a *Presentation Model*. It keeps the
name Presenter here because it also runs UI flow — opening popups, playing sounds — which a pure
binding ViewModel would not.)

**When a UI element gets its own View class:** when it **repeats** (a characteristic dial ×6) or has **behaviour of its own** (the law card's drag gesture and reveal). Everything
else — a label, a counter, a button — is a serialized field on the screen View, which forwards its
clicks to the Presenter. A component View owns its own content, animation and timing; the screen
View tells it *what* to show, never *when* to animate.

### 4.5 Offline/idle accrual

Every timer-driven system (law queue, trade offer refresh, resource regen, business
storage) stores a `lastUpdatedUtc` timestamp (or a deadline) and a rate. A whole-unit accrual
keeps its partial progress in that timestamp rather than in a fractional amount, and every one uses
the same implementation, `Shared/Accrual/WholeUnitAccrual`: a store that fills from empty to full
over a fixed period, one whole unit at a time. It is pure — the caller owns the amount, capacity and
timestamp — and exact at any capacity, because products that would leave `long` go through a
128-bit multiply-divide (not `double`, which is inexact; not `BigInteger`, which allocates on every
tick). Its start is floored to a whole tick, so rounding favours the player: a store settled often
runs ahead of one settled once by under one tick of production per settle. Warehouse regen (§4.3)
is its first user. On app resume and on load, each
system computes `elapsed = now - lastUpdatedUtc` **once** and fast-forwards state
accordingly (capped where a cap applies). This must not be simulated tick-by-tick — a
player who was away 10 hours shouldn't cause 10 hours of simulated frames.

**A stored deadline is never further away than one period.** When a timer settles, it pulls any
deadline beyond `now + period` back to that point. Moving the device clock forward cannot be
prevented with a local save (`GDD.md` §12), but moving it back must not then stall a timer for as
long as the clock moved — that would punish the player, against `GDD.md` §2. Laws does this in
`ReplenishmentTimer.Advance`, Trade in `OfferRefreshTimer.Advance` and Random Occurrences in `OccurrencesManager`; every
new timer must do the same.

**The Manager owns its timer and its schedule; the View only displays it.** A timer must never be
advanced from a View's `Update()` — that couples the mechanic's progress to a UI object being alive
and to which tab the player happens to be on. Persist the timestamp so the timer survives the app
closing. A Presenter may read remaining time to render a countdown; it must not be what makes the
countdown advance. A UI *sound* tied to a timer firing (a law card arriving, say) should only play
when that screen is open; the state change itself happens either way.

**The game clock ticks; time-driven systems subscribe.** `GameClock` (`Systems/Clock`) is the
`IClock` every manager already receives. Four times a second, on unscaled time, it raises
`Ticked(now)`, and each time-driven system settles itself to that `now`:

| Subscriber | Subscribed by | Settles |
|---|---|---|
| `LawsManager.AdvanceTo` | its own constructor | the replenishment slots |
| `TradeManager.AdvanceTo` | its own constructor | the offer refresh |
| `EconomyManager.AdvanceTo` | its own constructor | every business storage; raises `StoragesFilled` at most once per tick |
| `OccurrencesManager.AdvanceTo` | its own constructor | the countdown to the next letter; raises `WaitingChanged` when it arrives |
| `KingdomLedger.AccruePassiveResourceRegen` | `GameBootstrapper` — the Ledger deliberately holds no clock | warehouse regen |

**Adding a time-driven module is one line in its own constructor**, `_clock.Ticked += AdvanceTo;`.
The clock knows none of its subscribers, so no central list can forget a module.

**Order between subscribers does not matter, and that is a rule rather than luck.** No tick reads
another system's result: the offer refresh does not read amounts, and neither does law
replenishment or a business storage. **Whoever decides from an accruing amount, or changes a rate,
settles that accrual itself first** — `AcceptOffer`, the warehouse upgrade,
`TradeManager.LoadFromDto` (the first moment capacities are final at load), building a city or buying
its missing units, and an occurrence that gives, takes or is paid for, for warehouse regen;
buying units, the crystal top-up, a change of the income bonus, collecting and `EconomyManager.LoadFromDto` for business storages,
where `BusinessHolding` settles inside every mutation. Correctness therefore never depends on
whether a tick happened to land first.

**A failing subscriber does not stop the others.** `GameClock` calls each one separately and logs
an exception rather than letting it skip everyone after it — verified in Play mode with a
deliberately throwing subscriber.

**Subscribers never unsubscribe.** The managers and the clock are root-scope singletons with the
same lifetime. A manager starts ticking once it is constructed; all of them are, at startup,
because `GameStateCoordinator` needs them to load the save.

**One rate, 4 Hz, for everything.** These are minute-scale timers, so per-frame work would be
wasted battery (`GDD.md` §3). A subscriber that wanted less could count ticks; nothing does. UI in
particular does not use the clock: a View polls its Presenter and redraws only when the displayed
value changes, and popups refresh themselves (`docs/modules/Popups.md`). A slower "once a second"
event was considered and rejected — its phase is arbitrary against a deadline, so a countdown
driven by it would step unevenly and up to a second late. The tick rate also only decides how soon
a change is *noticed*: every amount settles from its stored timestamp, so a slower tick (the Editor
throttles unfocused) changes no result.

**What it costs: nothing measurable.** Every system is ticked whether or not its screen is open,
because GDD §13 says no mechanic pauses on another tab; each tick is a timestamp comparison until
something is due. Measured in Play mode: a full tick takes ~1.3 µs through `GameClock` in the
Editor's Mono runtime with every subscriber but Economy's (≈5 µs per second, against a 16 ms frame).
`EconomyManager.AdvanceTo` adds ~0.6 µs, measured by calling it directly with six storages, one of
them 10,000 units landing coins on every call; the module subscribers together, called directly,
take ~0.95 µs. **Nothing allocates** — no
subscriber allocates in steady state, and `GameClock` keeps its subscribers in an array copied on
subscribe rather than calling `GetInvocationList()` (~70 bytes) on every tick. While the app is in
the background Unity runs no player loop, so there are no ticks at all; the first one after resume
settles the absence. (Unity's Mono does not implement `GC.GetAllocatedBytesForCurrentThread` — it
reports 0 for anything — so measure allocation by heap growth with the GC count held constant.)

**No application focus/resume hook is needed, and its absence is deliberate.** Every system
derives elapsed time from a stored UTC timestamp, so the first tick after the app returns settles
the entire absence in one step. The save on focus loss writes each amount together with its own
matching timestamp, so a tick that last ran a fraction of a second earlier persists a slightly
stale pair that the next accrual covers exactly — no drift, no double-count.

**Continuous drift is polled; discrete changes go on the bus.** `KingdomLedger.
AccruePassiveResourceRegen` deliberately publishes **no** `TradeResourceChangedEvent`. Regen credits
whole units, and a large warehouse gains one every fraction of a second, so at 4 Hz across six
resources that would be up to ~24 messages a second, forever, on every screen, each announcing a
single unit — precisely the idle battery drain `GDD.md` §3 forbids. Trade's resource tiles poll the
Ledger every frame and redraw only when a unit has landed, the same way the Laws countdown is
rendered; open popups re-read at their own 4 Hz. Accepting an offer, upgrading a warehouse
and a Cities purchase all still publish normally. **"This mutation doesn't publish an event"
reads like a bug and is not** — see the doc block on that method.

### 4.6 Screen navigation (`Modules/Navigation`)

The bottom tab bar from `GDD.md` §13. It is a **module** — `Modules/Navigation`, assembly
`KingdomRuler.Modules.Navigation` — because nothing calls it: only the composition root registers
it, and it reaches the screens through serialized references rather than code (below). It is not
`Shared/UI/` either, because that is for passive UI atoms (buttons, toasts, `SafeAreaFitter`) while
this has a Model, Views and its own String Table.

**The trigger to move it into `Systems/`** is the first module that needs to switch screens in
code — a "Not enough crystals — go to the Shop?" button in a popup, say. A module cannot call
another module, so at that point Navigation stops being one (§3).

**Four classes, and that is the whole system:**

```
ScreenNavigator (plain C#, root scope)   Model: Current + Show() + CurrentChanged, + SFX/haptic
   ▲
BottomNavBarView (MonoBehaviour)         drives the tabs AND toggles the screens
   │                                     holds ONE array and ONE lookup: the tabs
NavTabButton ×5                          a ScreenId, the screen it opens, its own select tween

ScreenId                                 the shared vocabulary
```

**A tab carries the screen it opens, and availability is derived from that.** There is no
separate "is available" flag and no second list pairing ids to GameObjects — a tab is tappable
**iff** it has a screen assigned. That is the same reasoning `docs/modules/Laws.md` §4 applies to
the queue counts: two facts that must agree are two chances to disagree, so store one and derive
the other. "Marked available but nothing bound" cannot be authored. Making a tab live is one
action — drag its screen in.

A tab that should be disabled while its screen *does* exist (a progression lock) is a genuinely
different concept and gets its own `IsUnlocked` rather than being folded into this one.

What is deliberately **not** here:

- **No marker component on screens.** The serialized reference on each tab already says which
  screen it opens. Add one only if something needs to ask a GameObject *which screen it is* at
  runtime; nothing does.
- **No separate screen-switcher View.** `BottomNavBarView` does the `SetActive` loop, so the nav-bar
  prefab carries a screens array overridden per scene — fine while `Main` is the only scene with a
  bar. A second scene that needs one is the trigger to split it out.
- **No text-keys class.** Tab labels are fixed chrome resolved by `LocalizeStringEvent`, so no code
  names them (§2).

**Navigation cannot reference another module.** Modules never reference each other (§3), so the
nav bar cannot hold a `LawsScreenView`. Screens are bound as plain `GameObject`s tagged with a
`ScreenId`, and a screen needs no knowledge of navigation at all.

**Switching is `SetActive`, not a Canvas toggle.** That is what makes a screen's own
`OnEnable`/`OnDisable` fire, which is how `LawsScreenView` tells its Presenter to gate audio —
a card arriving while the player is on another tab updates the queue silently. Disabling only
the Canvas would keep those callbacks from running and leave each View's `Update()` ticking on a
screen nobody can see. The mechanic itself is unaffected either way: timers belong to tick
drivers, not Views (§4.5).

**Screens are authored *active* in `Main` and switched off in `BottomNavBarView.Start()`.** The
alternative — authoring them inactive — depends on whether VContainer's `InjectGameObject` walks
inactive children, and a boot sequence that silently leaves a View uninjected is a bad thing to
build on a maybe.

**The screen switch is a hard cut, and this is a known deviation from `GDD.md` §3**, which lists
"screen transition" among the animations required on every state change. The tab
button still animates on selection, so the tap is not without feedback, but the screens
themselves cut instantly. Re-adding it means a `CanvasGroup` on each screen root and one tween in
`ApplyScreens` — deliberately cheap to reverse. Decide before the mechanic is judged on feel.

**The nav bar's Canvas must sort above every screen.** Laws nests a `CardCanvas` at sorting order
10 with `Override Sorting`, so a nav bar left at the default 0 is drawn *underneath* the law
card. The prefab ships at 100.

**Safe area: the buttons are inset, the background is not.** `BottomNavBar.prefab` is structured
so those two are separate, because insetting both leaves the device's gesture-bar strip showing
the screen behind it as a mismatched band:

```
BottomNavBar (Canvas, sortingOrder 100)
└── SafeArea      SafeAreaFitter — vertical only, so the bar stays full-width
    ├── Background  Image, rect overshoots 500px BELOW the safe area  ← reaches the screen edge
    └── Bar          HorizontalLayoutGroup + the 5 tabs               ← sits on the safe floor
```

The overshoot is deliberate, not a mistake to tidy up: UGUI does not clip to the canvas, so the
excess falls off-screen, and 500 reference px comfortably exceeds any real bottom inset (~80px
in these 1080×1920 units). The invariant to preserve is that `Background`'s **top edge aligns
with `Bar`'s top** while its **bottom sits below the safe-area floor** — verified in Play mode on
a profile with a genuine 102px inset. `SafeAreaFitter` has `_applyHorizontal` off here for the
same reason: a full-bleed background must not be pulled in from the screen edges.

**Every screen follows the same split, plus one extra inset, and the same canvas scaling (§4.8).** Background full-bleed, UI inset —
and because the nav bar sits on top of every screen, screen UI must also clear the bar or it ends
up underneath it:

```
<X>Screen (Canvas)
├── Background     Image, full stretch — covers the notch and the gesture bar
└── SafeArea       SafeAreaFitter, padding.top = 150 (the resource header's height),
    │              padding.bottom = 160 (the nav bar's)
    └── …all the screen's UI…
```

`SafeAreaFitter._padding` is a generic extra inset, in **canvas units**, applied on top of the
safe area. The component deliberately knows nothing about the bars — the 150 and 160 are authored per
screen and visible in the Inspector. Units matter here: the safe area is applied as *anchors*
(resolution-independent fractions) while the padding is applied as *offsets* (canvas units), so
the padding scales with the CanvasScaler exactly as the bar's own height does. Expressing the
padding in screen pixels instead would make the two drift apart on every device.

**Author every `SafeArea` rect at anchors (0,0)–(1,1).** `SafeAreaFitter` is `[ExecuteAlways]`: it
rewrites its rect's anchors in `OnEnable`, which in the Editor means whenever a scene or prefab
holding it is opened, using the Editor's full-screen safe area — (0,0)–(1,1) for every fitter here.
A prefab saved with any other anchors turns that write into an instance override in every scene
using it, and opening the scene keeps re-creating it. At runtime the authored value never matters;
the fitter replaces it on its first frame.

**If a bar's height changes, update that padding on every screen.** That duplication is the
accepted cost of keeping `SafeAreaFitter` a reusable UI atom rather than one that imports the
navigation module or the header.

**The resource header** (`Systems/ResourceHeader`, `GDD.md` §13, full detail in
`docs/modules/ResourceHeader.md`) mirrors the nav bar at the top: the items
sit inside the safe area and the background overshoots 500 above it, covering the notch. Two things differ:
- **It sorts at 210, above the popups' 200,** so it stays bright over the dimmer. While a popup is open
  its `CanvasGroup` stops blocking raycasts, so a tap on it reaches the dimmer and closes the popup.
- **It lives in the Bootstrap scene,** so the screens in `Main` can be given it. It exists before the save
  and the texts are loaded, so `GameEntryPoint` shows it only after the screens are injected (§4.1).

While a tooltip is open, an invisible full-screen Button behind the bar (`OutsideTapCatcher`) takes every
tap that is not on an item. It closes the tooltip and keeps that tap from the law card and the nav bar.

**A screen makes resources fly with `ResourceHeaderView.Fly(item, amount, from, showAmount)`**, called in the
same frame the Ledger got the amount. The Ledger is always right; the header only delays what it shows:
its number is the balance minus what is still in the air, never below zero. Each landing icon hands over
its share, and the last one takes the remainder. The icons are drawn by the header itself, on a nested Canvas
at 220, so a tab switch or a closing popup cannot cut a flight.

**A more detailed counter on the screen implements `IResourceCounter`**, and the resource flies to it instead of
the header's item: `FlyTradeResource(type, amount, from, to)` flies to a warehouse tile. The tile reads its
stock from `ResourceHeaderPresenter.GetStock`, and the header's total is the sum of the same six numbers, so
the two always move together. Without such a counter, as on the Kingdom screen, the resource flies to the header's
item. Anything that decides something, such as a price or a popup, reads the Ledger.

**Characteristics work the same way**, through `FlyCharacteristic` and `DropCharacteristic` with the points really
gained or lost. Without a counter of its own on the screen, the effect plays on the header's item. A dial reads
`ResourceHeaderPresenter.GetCharacteristic`, which shows the state from before the points until the first icon
lands, then all of them at once: a level-up is one animation. `LevelLanded` is raised at that moment, so a
level-up is heard when it is seen.

**Tabs and screens are both keyed by `ScreenId`, never by array index** — the same rule as the
Laws characteristic dials (`docs/modules/Laws.md` §6.9). Index binding survives a reorder and then
quietly shows the wrong screen.

**There is deliberately no Presenter.** It would mediate nothing: tab labels resolve through
`LocalizeStringEvent` components with no code (§2), a tab's availability is authored on its
button, and selection state is exactly `ScreenNavigator.Current`. Adding a pass-through layer
now is the speculative abstraction `CLAUDE.md` §1.4 warns against. **Add one** the moment a tab
needs derived state — a card-count badge, or availability driven by progression — because that
is where a View would otherwise start computing. Note that a card-count badge is also the
trigger named in §4.2 for promoting `LawsManager.QueueChanged` to a tier-2 bus event; the two
changes arrive together. **The badge for a waiting letter needs neither.** `LetterBadgeView` is a view of Random
Occurrences on the Kingdom tab, with that module's own Presenter. A tab, like a screen, may carry a view from another
module, and that is the simplest way whenever the badge belongs to one module alone.

**A screen may host Views from more than one module.** The Kingdom screen belongs to Cities, but
its waiting letter is a Random Occurrences View (`LetterView`) with that module's own Presenter, and its
Settings button opens the Settings system. Each View is placed in the screen's prefab and injected
on its own, so no code in Cities refers to either. This is the same reason a screen needs no
knowledge of the nav bar: a prefab can hold components from any assembly, while code cannot.

**Sound and haptics are raised by `ScreenNavigator`, not the Views**, matching `LawsPresenter`:
the plain-C# layer owns feel hooks, the View owns only DOTween (§2, §4.4). It also puts them
behind the same early-out that gates the event, so "tapping the tab you are already on is
silent" is covered by an EditMode test rather than by a guard each View could forget.

`ScreenId` carries all five screens from `GDD.md` §13 while the Shop is not built yet: its
tab simply has no screen assigned, which dims it and switches its Button off,
so the bar can never be asked for a screen that isn't there. **Active tab is
not persisted** — no save DTO involvement, no `schemaVersion` bump. The launch screen is a const
on `ScreenNavigator`: `Kingdom`, the home screen.

### 4.7 Popups (`Systems/Popups`)

A system every mechanic uses. Full detail: `docs/modules/Popups.md`.

A caller creates a popup by its type, gives it data, and awaits the button the player pressed;
the popup being open is a pause in the middle of one method:

```csharp
var choice = await _popups.Create<ConfirmPopup>().Ask(new ConfirmPopupData(title, body));
if (choice == ConfirmPopupChoice.Confirm) DoTheThing();
```

`Create` only builds the popup, hidden and without data. `Ask` (one question: show, wait for one
choice, close) or `Show` (a panel that stays open) is what fills it and puts it on screen.

`PopupSystem` lives in the Bootstrap scene so anything built at startup can use it. It owns the
stack and a single backdrop kept behind the topmost popup. Every kind of popup derives from
`Popup<TData, TChoice>` and differs only in the data it shows and the buttons it has.

Rules that reach beyond this system:

- **Live data is re-read, not pushed.** Pass a function instead of a value and the popup
  re-reads it a few times a second while open, redrawing only when the result changes. The
  function must only read, and the caller forwards no events and runs no timer of its own — see
  `docs/modules/Popups.md` §6.
- **Closing without a choice gives `null`** — the backdrop, `closeWhen`, a destroyed popup. It
  never equals a real choice, so it can never be mistaken for one.
- **A confirmed purchase spends nothing until Confirm.** Crystal purchases are always confirmed,
  and so is every Trade purchase; each is charged only after Confirm, at the price re-read at that
  moment rather than taken from what the popup displayed. **Gold purchases of businesses are not
  confirmed** (GDD §8): buying units is the core loop, so it is charged on the tap. Only when the gold
  falls short does a confirmation appear, and that one is a crystal purchase.
- **`UniTaskVoid` + `.Forget()`, never `async void`**, whose exceptions are unobservable. An
  awaited object that can be destroyed must release its awaiter when it is.

### 4.8 Screen shapes: one layout for every device

The game runs on phones, tablets and open foldables, all with **the same layout** (`GDD.md` §3). The rules for daily
work and the list of shapes to check are in `CLAUDE.md` §8; this is how and why it works.

**Every root canvas has a `CanvasScaler` with *Scale With Screen Size*, 1080 × 1920 and *Expand*.** Expand picks the
scale at which 1080 × 1920 fits completely, and gives the canvas whatever is left over:

| Device | Canvas, in units | What is extra |
|---|---|---|
| Phone, 16:9 | 1080 × 1920 | nothing |
| Phone, 20:9 | 1080 × 2400 | height |
| Tablet, 3:4 | 1440 × 1920 | width |
| Open foldable, 5:6 | 1600 × 1920 | width |

So **the canvas is never smaller than 1080 × 1920**, and a screen that fits there fits everywhere. All canvases must
agree: the header, the nav bar and the popups lie on top of the screens, and with another scale on one of them they
would no longer line up. `ScreenShapeTests` checks all of them, in the prefabs and in the scenes.

**Why not the other ways:**
- **Matching the width** (*Match Width Or Height* at 0) is the same on every phone, but a short screen loses its
  height: popups run under the header, and parts of the map cannot be reached.
- **Scrolling** helps only the screen that scrolls.
- **A separate layout for tablets** means designing, testing and maintaining every screen twice.

**What it asks of a screen:**
- **Width is not fixed.** It is 1080 on every phone and up to about 1680 elsewhere. Lists, bars and plates stretch with
  their anchors; popups keep their size in the middle. No code may take 1080 for the width of the canvas: read the
  rect.
- **A `GridLayoutGroup` has cells of a fixed size** and would stay a narrow block in the middle. `GridColumnFitter`
  (`Shared/UI`) makes its columns share the width, as on Trade's warehouse tiles.
- **Full-screen art is at least 1680 × 2400 units.** `RegionView` is the worked example: the art is centred, never
  shrunk, and grows only on a screen larger than itself, together with everything placed on it. `MapView` stacks such
  pictures by their own height, not the screen's, so two regions never overlap or leave a gap during a swipe.

### 4.9 Passive bonuses (`Systems/Bonuses`)

A region's population makes something better in another module (`GDD.md` §9), and modules cannot call each other.
`ActiveBonuses` is where they meet: whoever grants a bonus reports it, and whoever it helps reads the total of its kind.

- **It knows sources only by id.** Cities reports one bonus per region, under the region's id. How large it is stays
  Cities' own math (`RegionBonus`).
- **Bonuses of one kind add up**, in whole hundredths of a percent (250 is 2.5%), so no rounding creeps in.
- **Nothing is saved.** The bonuses follow from the standing cities, so Cities reports them on load, and retuned
  numbers reach existing saves. `GameStateCoordinator` therefore loads Cities before the modules a bonus helps.
- **`Changed` is raised only when a value really changed, with the new total already in place.** Subscribers run inside
  the call that changed it, so whoever reports does so last, once its own state is settled. A module whose accrual
  depends on a bonus keeps the total it is producing with: on `Changed` it settles at that one, then takes the new one
  (§4.5). Economy does (`BusinessHolding.SetIncomeBonus`). One that needs the bonus only at a single moment, as Trade does
  at an accept, just reads the total then.

**A new kind of bonus** takes a `BonusType`, its name in `SharedTable` under the derived key (`BonusText.NameKey`), and
the place that reads it. Any region can then have it.

## 5. Save system

- `ISaveService` with `Save(GameStateDto)` / `Load() -> GameStateDto?`.
- **Current implementation:** local JSON file (Newtonsoft.Json) in
  `Application.persistentDataPath`.
- **⚠ IL2CPP caveat:** Newtonsoft.Json relies on reflection that IL2CPP's code stripping can
  remove on device builds, even though everything works fine in the Editor (which runs
  Mono/CoreCLR, not IL2CPP). Ship a `link.xml` preserving the Newtonsoft.Json assembly, and
  test save/load on an actual device build early — don't discover this the week before
  submission.
- **DTOs are versioned** (`{ "schemaVersion": N, ... }`). Bump it on every shape change, even an
  additive one.
- **Migration is deliberately deferred.** Until the first external build every save is a
  developer's, so an unreadable save is set aside and a fresh one started rather than migrated, and
  no schema history is kept. From that build on, `GameStateDto` records each bump — what changed and
  how an older save reads — and the first migration is written from that record **before** any
  change that would break a player's save.
- **An unreadable save is kept, never deleted.** `LocalJsonSaveService` moves it to
  `<save>.corrupt` (the latest one only): the failure may be ours rather than the file's — IL2CPP
  stripping can break deserialization of a good save on device only — and a kept file can still be
  recovered.
- **Settings are not in the save** (`GDD.md` §14). They are device preferences: language, volumes
  and haptics live apart from `GameStateDto`, so a save set aside as corrupt never resets them,
  and changing one needs no `schemaVersion` bump.
- Domain objects are not serialized directly — map to/from plain DTOs at the save boundary,
  so `Model/` classes stay free to evolve without fighting a serializer.
- Cloud save later (per the GDD, intentionally deferred) is a second `ISaveService`
  implementation plus a conflict-resolution policy — gameplay code doesn't change.

## 6. Purchasing / IAP abstraction

- `IPurchasingService` with `PurchaseCrystalPack(string packId) -> UniTask<PurchaseResult>`.
- **Current implementation:** `MockPurchasingService` — instantly returns success, caller
  credits crystals via `KingdomLedger`. No store SDK, no receipts.
- Real store billing later is a second implementation behind the same call sites — this is
  the seam that lets the whole crystal economy be built and balanced today without wiring
  App Store/Play billing yet.
- The Shop View/Presenter and no Manager should ever call a store SDK directly — always
  through `IPurchasingService`.

## 7. Config SO vs. content assets

Per module, two distinct kinds of ScriptableObject asset, kept separate on purpose (their *types*
live in `Scripts/Data/`, §3):

- **`ScriptableObjects/Config/`** — one small asset holding *tunable parameters*: queue
  caps, timer durations, cost-curve coefficients, crystal-cost formulas. This is what
  changes when someone is balancing the game.
- **`ScriptableObjects/<Content>/`**, named for what it holds (`LawCards/`, `Cities/`) — one asset
  **per content item** (one city, one business, one law card, one random occurrence). This is
  what changes when someone is adding content.

Keeping these separate means adding a city doesn't touch the same file another city's edit
touched (git-friendly, parallel-editing-friendly), and tuning a curve doesn't require
scrolling past 40 content entries to find the one number that matters.

## 8. Testing strategy

**Testability never outranks design.** If making a class testable would make it worse — an
interface invented for a fake, a dependency loosened to `null`, logic pulled out of the place
it belongs — don't. Write the better class and verify it in Play mode instead, and say so in
the module's doc so the gap is deliberate rather than an oversight. This is a standing
decision by the project owner, not a per-case judgement call.

What that does *not* license: skipping tests for plain-C# domain logic that is already
testable. `KingdomLedger`, the leveling curve, the shuffle bag, timer arithmetic and Presenter
state are all testable without distortion, and stay tested. The exemption is for code that
would have to be bent to fit — mostly MonoBehaviour and DOTween.

Where the exemption has been used, the module doc lists what was verified in Play mode
instead; `docs/modules/Popups.md` §7 is the worked example.

- **EditMode tests are the default and the bulk of coverage**, mirroring `Modules/` under
  `Tests/EditMode/Modules/`. Cover: leveling math (including that every mechanic awarding
  characteristic points levels at the same rate, and that points clamp at 0 within a level rather
  than dropping it — §4.3), offer
  generation ratio (statistically, across many generated batches), cost curves, offline
  accrual math, city afford-checks. Presenters are plain C# and testable directly; VContainer's
  constructor injection makes it easy to hand a Presenter a fake Manager or fake Ledger in a
  test instead of the real one.
- **PlayMode tests are the exception** — only for things that genuinely need the Unity
  runtime (a scene loads and wires up without null refs).
- **Content tests check what is authored**, not data a test builds for itself:
  `LedgerDataTests` (the registries and the names in `SharedTable`), `LawsContentTests` (every
  card's id and text, the refill messages), `TradeTextTests` (every message in
  `TradeUIText.AllKeys`) and `EconomyContentTests` (every business's id, text, numbers against the
  gold ceiling, and the price order). They load the project's real assets and String Tables, so they run
  with every test pass — there is no menu item to remember.

  **A wiring mistake fails; unfinished content warns.** A key the game asks for that exists in
  no locale, a missing string table, a type with no registry definition, two cards sharing a
  `CardId` — these are never a normal state, so the test fails. An untranslated entry or a
  missing icon is normal mid-project, so the test logs **one grouped warning** and passes.
  (Unity's NUnit is 3.5, which has no `Assert.Warn`; the Test Framework fails only on logged
  errors, so a logged warning shows in the console and the test output without failing.)
  `LocalizationCheck` in `Tests/EditMode/Systems/` implements that split for String Tables.

  Every module with authored content or code-resolved text gets one.
  `CitiesContentTests` also checks the balance guarantees `GDD.md` §9 states as rules:
  - a region filled with its least populated cities reaches the unlock threshold;
  - every region lists as many cities of each tier as it has spots, and no city is in two regions;
  - a dearer tier costs and gives more, and no city asks for more than the largest warehouse holds;
  - every region grants a bonus, with a part that grows and one for 100%;
  - every spot is visible on every screen, clear of the screen's own parts and the other spots, and every
    background is wide enough for a tablet (§4.8);
  - no city asks for more things than its line in the city list has room for.

  `ScreenShapeTests` checks the scaling of every canvas in the real prefabs and scenes (§4.8).

  `OccurrencesContentTests` checks that every city id an occurrence names exists. It names a city
  by **id string**, not by asset reference, because the two modules cannot reference each
  other's types. It also checks the rules of `GDD.md` §10: good incidents outnumber bad ones, every decision has a free
  option, and only templates have a gap for a city's name. Fixed chrome on a prefab is not checked: it is on screen the
  moment its screen opens.
- **Not worth testing:** exact pixel layout, DOTween easing feel, art. Polish is verified by
  playing the game.

## 9. Mobile performance notes

- Object-pool anything spawned repeatedly (law cards, floating "+resource" popups, particle
  bursts).
- Split Canvases by concern (§2) — this is the single highest-leverage UGUI performance
  practice for a UI-heavy mobile game like this one; an animating element on its own Canvas
  doesn't force a rebuild of everything else.
- Batch sprites into atlases per screen.
- Idle accrual math runs on resume/load, not every frame — keep it that way, don't let it
  drift into `Update()`.
- No physics needed for the card-swipe UI — a UI drag gesture plus a DOTween tween, not
  `Rigidbody2D`.

## 10. Coding conventions

- Namespaces mirror the folder structure: `KingdomRuler.Core` (the composition root),
  `KingdomRuler.Systems.Audio`, `KingdomRuler.Systems.Ledger`, `KingdomRuler.Shared.UI`,
  `KingdomRuler.Modules.Laws`, etc. A folder must not share its main class's name
  (`Systems/Events/EventBus.cs`, not `Systems/EventBus/EventBus.cs`): C# would resolve the
  class name to the namespace inside every sibling namespace. Two deliberate exceptions: the
  Ledger's per-resource folders (`Characteristics/`, `TradeResources/`) all share
  `KingdomRuler.Systems.Ledger`, and a module's `Data/` and `Model/` share its module namespace
  while `UI/` and its component subfolders share `….UI` (§3).
- PascalCase for types and public members, camelCase for locals/parameters, `_camelCase` for
  private fields.
- One public type per file, file name matches type name.
- Constructor injection for plain C# (Managers, Presenters); `[Inject]` method injection for
  MonoBehaviours (Views) — never try to constructor-inject a MonoBehaviour, Unity won't call
  that constructor.
- A class with a second, test-only constructor (one taking a seeded `System.Random`, say) marks
  its production constructor `[Inject]`. VContainer otherwise picks the constructor with the most
  parameters and fails to resolve the test-only one at startup.
- Prefer small interfaces (`ISaveService`, `IPurchasingService`, `IClock`) over base classes.
- **Async code uses UniTask, never `System.Threading.Tasks.Task`** — it allocates less, runs its
  continuations on Unity's main thread, and is what the popups already await (§4.7). Tests of async
  code use `[UnityTest]` with `UniTask.ToCoroutine`.
- No `static` mutable game state outside what the composition root owns — no
  singletons-by-convention scattered through the codebase.

### Comments and documentation

- **Describe the code as it is now — never a past state.** No "this used to…", "replaced X",
  "was renamed", "removed in schema v3". History lives in git. If an old fact still matters (a
  save key kept for compatibility, say), state it as a current rule.
- **A comment explains *why*, or *how* where the logic is not obvious.** It earns its place by
  preventing a mistake: a trap (Unity's overloaded `== null`, a synchronous event running inside
  the caller), a constraint the code cannot show (a load-bearing order, an invariant), or why the
  simpler-looking alternative is wrong. It never restates what the code says — if the code needs a
  comment to be read, rename first (§3, "Naming").
- **XML doc comments on public members when the name does not say everything** — what null or
  zero means, units, side effects, what throws. A member whose name says it all gets none.
- **Short.** A sentence or two; a `<remarks>` paragraph only for a real design rule. Long
  reasoning belongs in the module's doc under `docs/modules/`, not in the file.
- **A rejected alternative** is worth recording only when someone would otherwise try it, and then
  as a present-tense rule ("not X, because Y"), not as a story.
- **The docs follow the same rules.** `GDD.md`, this file and the module docs describe the current
  design and its rules. Verification records (what was checked in Play mode) are current facts and
  stay.
- **A wrong comment is worse than none.** When behaviour changes, its comments change in the same
  edit.

## 11. Suggested `.gitignore` additions (Unity-specific)

```
[Ll]ibrary/
[Tt]emp/
[Oo]bj/
[Bb]uild/
[Bb]uilds/
[Ll]ogs/
[Mm]emoryCaptures/
*.csproj
*.sln
.vs/
.vsconfig
```

Never commit `Library/`. Do commit `.meta` files for everything that has one.
