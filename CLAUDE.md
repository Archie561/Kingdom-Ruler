# CLAUDE.md — Working rules for Agents on this project

This is a Unity 2D mobile game (portrait, pixel-art kingdom sim). Before doing anything
else in a new session, read:

- `docs/GDD.md` — what the game is and how each mechanic is supposed to work.
- `docs/ARCHITECTURE.md` — how the codebase is organized and why.

Treat both as living references, not one-time context. If a task seems to require a
mechanic or a system not described in either document, stop and flag it rather than
inventing one — see §3.

> **⚠ Anything on screen must work on every screen shape: phones, tablets and open foldables.**
> Read §8 before you add or change a screen, a popup, a canvas or a full-screen picture. A screen that was only
> checked on a phone shape is not done.

## 1. What this project cares about, in priority order

1. **Correctness of the resource ledger.** Gold, crystals, characteristics, and trade
   resources all move through one source of truth (`KingdomLedger`, see `ARCHITECTURE.md`
   §4.3). A bug here is a save-corrupting or economy-breaking bug, not a cosmetic one.
   In particular: never let a caller supply the leveling curve. Every mechanic that awards
   characteristic points must level a characteristic at the identical rate — the curve is
   Ledger-owned, and an API that takes it as a parameter will drift.
2. **Save integrity.** Nothing should ship that can silently corrupt or lose a player's
   save. When in doubt, write the defensive check.
3. **Feel.** Every player action needs its animation/sound/haptic hook (see `GDD.md` §3). A
   feature isn't "done" if it's functionally correct but silent and static — see the
   definition of done in §5.
4. **Simplicity.** This game has six interlocking systems already; don't add a seventh
   abstraction layer to solve a problem that hasn't shown up yet. If you notice yourself
   reaching for a design pattern "in case we need it later," don't — flag it as a
   suggestion instead and let the human decide.

## 2. Autonomy tiers

The human has asked for a **mixed** working style: move fast on the routine stuff, slow down
and check in on anything load-bearing. Concretely:

### 🟢 Proceed autonomously (build it, then summarize what you did)
- UI layout and styling within an existing screen.
- New content entries that follow an existing data schema (a new law card, a new business,
  a new city) — as long as the schema itself isn't changing.
- Bug fixes with a clear, reproducible cause.
- Writing or extending tests.
- Refactors that don't change any public API or file layout described in
  `ARCHITECTURE.md`.
- Boilerplate: a new MonoBehaviour view for an existing manager, a new UI prefab wiring.

### 🟡 Propose a short plan first, then implement after a go-ahead
- Adding a new manager/system, or a new ScriptableObject data type.
- Any change to the `KingdomLedger` public API or to how any of the 6 characteristics/6
  trade resources/gold/crystals are read or written.
- Changes to the save DTO shape (even additive ones — bump `schemaVersion` and say so).
- Folder structure changes beyond what `ARCHITECTURE.md` §3 already describes.
- Adding a new VContainer `LifetimeScope` (child scopes beyond the single root scope) or
  changing how something is registered/resolved.
- Anything that touches offline/idle-accrual timing math (§4.5 in `ARCHITECTURE.md`) — this
  is easy to get subtly wrong and hard to notice until a player reports a bug.

### 🔴 Stop and ask explicitly — do not proceed without a direct answer
- Anything touching `IPurchasingService` or the eventual real-money IAP wiring, even in its
  current mock form. Monetization code gets a human's eyes before it merges, always.
- Deleting or bulk-overwriting scenes, prefabs, or ScriptableObject assets.
- Changing the save file format in a way that would break existing local saves without a
  migration path.
- Rewriting git history, force-pushing, or anything that discards work.
- Adding a new third-party package/dependency.
- Changing Unity version, render pipeline, or other project-wide settings.

If a task spans tiers (e.g. "add a new city" is 🟢 content but touches the region-completion
bonus which might be 🟡), do the 🟢 part and flag the 🟡 part separately rather than
blocking the whole task.

## 3. When the GDD or Architecture doc doesn't cover something

Say so explicitly, propose the smallest addition that would cover it, and ask whether to
add it to the relevant doc before or after implementing. Don't quietly improvise a new
mechanic, currency, or sink/source and let it exist only in code.

**Placement check for anything that is not a module:** `ARCHITECTURE.md` §3 splits the project
into `Modules/` (nothing may call it), `Systems/` (has state or behaviour, reached through
injection — any module may use it) and `Shared/` (a passive building block used directly — a
font, a prefab atom, a static helper). Dependencies run `Modules → Systems → Shared` and the
asmdefs enforce it. If a module would need to call the thing you are adding, it is not a module.

**Placement check for anything that touches Ledger-owned state:** before putting new logic
inside a module's `Model/`, check the GDD for other mechanics that touch the same
characteristic/resource/currency. If more than one module will need it (e.g. any math for
mutating a characteristic — Laws today, Random Occurrences later), it belongs in `Systems/Ledger`,
not inside whichever module needed it first. Flag it rather than guessing if it's unclear
which side of that line something falls on.

**Placement check for a new event type:** `ARCHITECTURE.md` §4.2 defines three tiers —
`Systems/Events/` is the mechanism only (no message types), cross-module ledger events live in the
Ledger next to the resource they describe (`Systems/Ledger/Scripts/Characteristics/`, `…/Gold/`, …),
and `Modules/<X>/Scripts/Events/` holds module-local ones. Pick the tier by who is allowed to
subscribe. Every bus message type is named `…Event` (`CharacteristicLeveledUpEvent`). Before adding a module-local event at all, check whether the only
subscriber already holds a direct reference to the publisher — if so, a plain `event Action` is
simpler than a bus round-trip.

**Naming:** the mailbox mechanic in `GDD.md` §10 is **Random Occurrences**, never "Random Events".
"Event" means a message on the event bus. Don't use `Event`-prefixed names for that module.

## 4. Unity MCP Server (live Editor access) & Unity-specific hazards

This project uses **MCP for Unity** (github.com/CoplayDev/unity-mcp), which gives you direct
control of the running Unity Editor — creating scenes and GameObjects, editing scripts,
managing assets, running tests, and building — not just writing files to disk. Use it
deliberately:

- **Creating new script files via normal text edits is fine** — Unity auto-generates the
  `.meta` on its next asset import. **Moving, renaming, or deleting an existing asset is the
  risky operation** — anything already referenced by a scene, prefab, or ScriptableObject
  carries a GUID in its `.meta` that breaks silently if the file moves without it. Do those
  operations through MCP's asset tools, not raw `mv`/`rm`, so the Editor's own AssetDatabase
  keeps the GUID bookkeeping intact.
- **Use MCP to verify, not just to build.** After a change, use it to check the console for
  compile errors and to actually run EditMode (and PlayMode where relevant) tests, rather
  than asserting they'd pass. The "compiles clean" and "tests pass" items in the Definition
  of Done (§5) mean *confirmed via MCP this session*, not assumed.
- **Scenes and prefabs are still YAML underneath**, still diff-hostile, still not something
  to hand-edit directly — but the fallback is now "use MCP's scene/GameObject/prefab tools,"
  not "ask a human." A raw YAML edit should be rare and called out explicitly when it
  happens.
- **One agent/person per scene at a time, still true regardless of MCP.** MCP doesn't
  resolve a real-time conflict if a human has the same scene open — coordinate before
  touching a scene someone else is actively working in.
- **Don't assume the Editor is closed** when working outside MCP (e.g. plain bash/file
  tools). Unity locks some files while running; if a build or test command fails
  mysteriously, check whether that's the cause before debugging the actual code.
- **Newtonsoft.Json + IL2CPP.** Save/load can work perfectly in the Editor and silently fail
  on a real device build, because IL2CPP's code stripping can remove reflection members
  Newtonsoft needs. If you touch save code, check a `link.xml` is protecting the
  Newtonsoft.Json assembly, and flag that on-device testing (not just Editor testing) is
  needed before this is considered verified.
- **Canvases are split on purpose** (one per screen, plus separate canvases for anything
  that animates frequently — see `ARCHITECTURE.md` §2/§9). Don't merge UI back onto a single
  Canvas "to simplify" — that undoes a deliberate mobile-performance decision.
- **One agent/person per scene at a time in practice** — scene merge conflicts aren't
  meaningfully resolvable by a text-based merge tool. If a task would touch a scene another
  change is also touching, flag the collision instead of proceeding blind.

## 5. Definition of done

A task isn't complete until:

- [ ] It compiles with no new warnings introduced — confirmed via Unity MCP's console check,
      not assumed from reading the code.
- [ ] Relevant EditMode tests exist and were actually run via Unity MCP, and pass (domain
      logic changes should come with tests, per `ARCHITECTURE.md` §8). **Testability does not
      outrank design**: if a class would have to be made worse to test it — an interface
      invented for a fake, a dependency loosened to `null` — write the better class, verify it
      in Play mode, and record what was verified in the module's doc.
- [ ] New code lives in the right place per `ARCHITECTURE.md` §3 — inside its module
      (`Modules/<X>/Scripts/{Data,Model,UI}`, "Inside a module") or, if it's
      cross-cutting, under `Systems/` (it has behaviour and is injected) or `Shared/` (a passive
      building block), not invented as a new top-level folder. `Core/` is the composition root
      only.
- [ ] Anything on screen was **checked in all five screen shapes** of §8, not only on a phone.
- [ ] Any new user-facing text goes through a String Table, never a hardcoded display string:
      fixed chrome via a `LocalizeStringEvent` on the prefab, text built in code via the module's
      `<X>UIText` keys, data-derived text via a key **derived** from the data (no key fields on
      assets) — `ARCHITECTURE.md` §2. A content asset holding literal English is a bug.
- [ ] Any player-facing action has its feel hooks — animation, sound, haptic where the GDD
      calls for one — at least stubbed, even if final art/audio lands later.
- [ ] `GDD.md` / `ARCHITECTURE.md` are updated if the task changed what they describe.
- [ ] A short summary of what changed and why is given at the end — don't just say "done."

## 6. Communication style

- State assumptions explicitly and proceed for 🟢-tier ambiguity (e.g. "I'll place this in
  `Modules/Economy/Scripts/Model/` since it's pure cost-curve math, following the pattern in
  `ARCHITECTURE.md` §3").
- For 🟡/🔴-tier ambiguity, ask — don't guess and hope. A wrong guess in the ledger or save
  system is expensive to unwind later.
- If something in `GDD.md` looks internally inconsistent or unbuildable as written, say so
  and propose a fix rather than silently picking an interpretation.

## 7. Explicit "never do" list

- Never write real store billing code without being asked — the current `IPurchasingService`
  mock is intentional (see `ARCHITECTURE.md` §6, `GDD.md` §12).
- Never introduce a new currency, sink, or source not described in `GDD.md` without flagging
  it as a proposal first.
- Never commit `Library/`, `Temp/`, or other generated Unity folders (see `.gitignore` in
  `ARCHITECTURE.md` §11).
- Never add ECS/DOTS or Addressables speculatively — `ARCHITECTURE.md` §1.8 explains why, and
  when those would become worth reconsidering. (VContainer is the one DI framework this
  project uses, deliberately — don't add a second one, and don't nest child `LifetimeScope`s
  beyond the root scope without a concrete need, see §2 above.)
- Never use UI Toolkit for gameplay UI — this project is UGUI + TextMeshPro only, by
  explicit decision.
- Never add a root canvas whose `CanvasScaler` is not set as in §8, and never build a separate layout
  for tablets.
- Never construct a `Tween` or animation directly inside a Manager or Presenter — DOTween
  usage belongs in the View layer only (`ARCHITECTURE.md` §2, §4.4).
- Never use `JsonUtility` for save data — this project standardizes on Newtonsoft.Json (see
  the IL2CPP hazard note above).
- Never cram a module's content list (all its cities, businesses, cards, or occurrences) into one
  big Config SO — content items are one-asset-each under that module's `ScriptableObjects/<Content>/` folder;
  `Config/` is for tunable parameters only (`ARCHITECTURE.md` §7).
- Never report "compiles" or "tests pass" without having actually checked the console and run
  the tests through Unity MCP — see §4.
- Never write comments or docs that record how things used to be. Comments explain the *why* (and
  the *how* of non-obvious logic) of the code as it is now — see `ARCHITECTURE.md` §10, "Comments
  and documentation".

## 8. Screen shapes — read before touching anything on screen

**One layout for every device.** The canvas is never smaller than **1080 × 1920** units, whatever the device. A
phone is exactly 1080 wide and gets extra height. A tablet or an open foldable is exactly 1920 high and gets extra
**width**, so everything looks a little smaller there and nothing is cut off. The reasoning is in
`ARCHITECTURE.md` §4.8.

**When you build or change something on screen:**
- **Every root canvas** has a `CanvasScaler` with *Scale With Screen Size*, 1080 × 1920 and *Expand*. That includes
  a new screen, and any canvas placed directly in a scene. `ScreenShapeTests` fails otherwise.
- **Everything has to fit into 1080 × 1920**, minus the header (150) and the nav bar (160). A popup is at most 1080
  wide and 1500 high, or it scrolls.
- **Never assume the canvas is 1080 wide.** It can be up to about 1680. Stretch with anchors. Something that belongs to
  another element (a tooltip, an arrow) is placed from that element, not from the edge of the screen. Popups stay a fixed
  size in the middle. A `GridLayoutGroup` that should fill the width needs a `GridColumnFitter` (`Shared/UI`).
- **A full-screen picture is at least 1680 × 2400 units**, with everything important in its middle 1080 × 1920.

**Check every screen or popup you touch in Play mode, in all five shapes:**

| Shape | Game view | What goes wrong there |
|---|---|---|
| Phone, 16:9 | 1080 × 1920 | the least height a phone has |
| Tall phone, 20:9 | 1080 × 2400 | gaps, art too short |
| Phone with a notch | the Device Simulator | content under the notch or the gesture bar |
| Tablet, 3:4 | 1080 × 1440 | narrow blocks in the middle, art too narrow |
| Open foldable, 5:6 | 1080 × 1296 | the same, stronger |
