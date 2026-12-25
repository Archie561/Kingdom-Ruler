# Resource header — implementation plan

**Progress:** planned, nothing built yet. Next: step 1.

> Implements **GDD §13 — Resource header**, stage 1 of `docs/plans/roadmap.md`. One step per prompt,
> and only when the user asks for it. A finished step is marked **✔** here with a short note of what
> turned out differently, and the progress line is updated.
>
> The look was chosen on a design canvas: layout A, the icon with its number under it.
>
> Baseline: **683 EditMode tests**, all passing at the start of step 1.

---

## 1. Summary

**Goal.** One bar at the top of every screen that shows the player's four kinds of resources, explains
each on a tap, and makes every gain and loss visible.

**In scope**
- The bar with four equal items: characteristics, trade resources, gold, crystals.
- A tooltip for each item.
- Received resources flying to their counter, and lost ones dropping from it.
- The same effects on Economy, Trade and Laws, the three screens that exist.
- Economy telling the Ledger how much gold per hour it produces.
- Removing Economy's temporary gold total.

**Out of scope**
- The kingdom level and the Settings button. They go on the Kingdom screen.
- A "+" button that opens the Shop. The Shop does not exist yet.
- Final icons and sounds. Placeholders are used, as everywhere else.
- Losses from occurrences and crystals from the Shop. Those stages will call what is built here.

## 2. How it works

**The header is a system, not a module.** Screens call it to make resources fly, and nothing may call a
module. It lives in `Systems/ResourceHeader/` and its object sits in the Bootstrap scene, as the popup
system does. It stays hidden until the save is loaded and the texts are ready.

**The Ledger is always right; the header only delays what it shows.** A collect changes the balance at
once. While the coins are in the air, the header shows *balance − what is still flying*, never below 0.
It keeps no balance of its own, so it cannot drift from the real one or affect a save.

**Changes play at the most detailed counter on the screen**

| Screen | Where resources fly to, or drop from |
|---|---|
| Laws | that characteristic's own dial |
| Trade | that resource's own warehouse tile |
| Economy, and Kingdom later | the header's item |

On every screen the header's total changes when the icons land, so both counters move together.

**The characteristics item reacts to points, not only to levels.** Its number is a sum of levels, so it
grows only on a level-up and never falls. A change in points alone still plays an animation on the item,
positive or negative, on every screen. Where there is no dial, such as in a random occurrence, the icons
with their amounts also fly to this item or drop from it.

**Every gain and loss shows its amount**: green "+30", red "−12", next to the counter that changes. It is
the amount really gained or lost. Economy already shows its "+N" at the tapped button, so it is not shown
a second time in the header.

**Layers.** The header is drawn above popups, so it stays bright over the dimmed screen. While a popup is
open, taps pass through the header to the dimmer behind it, which closes the popup as usual. Flying
icons are drawn above everything.

## 3. Structure

```
Systems/ResourceHeader/            NEW 🟡
  Scripts/
    ResourceHeader                 the object screens call: "fly this much of this, from here"
    ResourceHeaderPresenter        values, texts and tooltip contents; plain C#, tested
    ResourceHeaderUIText           String Table keys
    Items and tooltip              the four counters, and the one tooltip they share
    Flights                        flying and dropping icons, and the count of what is still in the air
  Prefabs/  Images/  Localization/
Systems/Ledger                     + gold per hour; a loss reports how much was really lost 🟡
Systems/Popups                     + a way to ask whether any popup is open
Systems/Localization               + one shared way to read the number suffixes (12.3K / 12.3 тис.)
Modules/Economy, Trade, Laws       start the flights; make room for the bar at the top
```

No new package, no new assembly and **no change to the save**: gold per hour is worked out again on
every load.

---

## 4. Steps

Every step ends with the project compiling without new warnings and all EditMode tests passing, both
checked through Unity MCP. Steps 3–7 are also checked in Play mode from Bootstrap, in both languages.
Each step corrects the doc lines it makes outdated.

### Step 1 — Economy reports its gold per hour

- The Ledger gets one new figure, total gold per hour. It stores what it is told and calculates nothing.
- Economy sets it when a new game starts, when a save loads, and after every purchase.
- It is the full production rate, whether or not some storages are full.
- **Tests:** the figure is right after a new game, a load, a purchase for gold and one with crystals.
- 🟡 Ledger API.

### Step 2 — What the header says

- The presenter: four numbers, and the contents of each tooltip.
- Texts in English and Ukrainian. Resource and characteristic names come from the existing lists.
- Reading the number suffixes moves out of Economy into the shared place, so it is written once.
- Nothing is visible yet.
- **Tests:** totals, abbreviation, tooltip contents, language change, and all texts present in both
  languages.
- 🟡 new system.

### Step 3 — The bar on screen

- The header prefab with placeholder icons, placed in Bootstrap. Its background also covers the notch.
- Laws, Trade and Economy move their content down by the bar's height, about 150 units.
- Numbers follow the Ledger and count smoothly up or down.
- Economy's temporary gold total is deleted and its business list moves up. That removes one script and
  one object inside a prefab, so approving this step approves the deletion.
- The header ignores taps while a popup is open.
- **Check:** a normal phone, a phone with a notch and a short 4:3 screen. Laws loses the most room, and
  the tallest popup (characteristics) must not run under the bar.

### Step 4 — Tooltips

- A tap on an item opens its tooltip under it; its numbers stay live while it is open.
- One tooltip at a time. It closes on a second tap, a tap anywhere else, or when a popup opens. Tapping
  another item switches to that one.
- The tap that closes it does nothing else, so the player cannot swipe a law by accident.
- Appears and disappears with a short animation and a sound.
- **Check:** the two outer tooltips stay inside the screen, and long Ukrainian texts fit.

### Step 5 — Flying resources, and gold on Economy

- The flight itself: up to 7 icons leave the source, land one after another, and each adds its share to
  the number. The item gives a small bounce, with one soft sound per flight.
- The amount label ("+13") that a counter shows when a flight lands.
- Small amounts use fewer icons: 3 units are 3 icons.
- Economy uses it for Collect, both from a business's row and from its panel. The icons start from the
  button that was tapped. The existing "+N" label stays.
- **Tests:** the shares always add up to the exact amount; spending gold while coins are in the air never
  shows a negative or wrong final number; two flights at once.
- **Check:** quick collects from several businesses, and switching tabs in mid-flight.

### Step 6 — Trade

- After a trade, each received resource flies from the accepted offer to its own warehouse tile. The tile
  counts up as it lands and shows the amount, "+13".
- Given resources only count down. That is spending, not a loss.
- Units that did not fit in the warehouse do not fly. The receipt already lists them.
- **Tests:** what flies is exactly what the warehouse received.

### Step 7 — Laws

- After a decision, icons fly from the card to each characteristic that went up. When they land, its dial
  fills and shows the points gained, "+30". This is the feedback GDD §6 lists as planned.
- For each one that went down, a red number with its icon drops from the dial and fades.
- The header's characteristics item plays its positive or negative animation as well, even when no level
  changed. A law that raises one characteristic and lowers another plays both, one after the other.
- The number is what was **really** lost. Progress stops at 0, so a law that takes 20 from a
  characteristic with 5 shows −5, and nothing drops if there was nothing to lose. The Ledger has to report
  this; it does not today.
- The card itself still shows no numbers before the decision.
- Both effects also work on the header's characteristics item directly, for Random Occurrences.
- **Tests:** the reported changes for a gain, a loss, a partly stopped loss, a level-up and a mixed card.
- 🟡 Ledger API.

### Step 8 — Full check and documentation

- One full pass in Play mode over all three screens, both languages and the three screen shapes,
  including a check that an idle screen does no needless redrawing.
- `docs/modules/ResourceHeader.md` is written. `GDD.md`, `ARCHITECTURE.md`, the module docs and the
  roadmap are brought up to date.

---

## 5. Risks

- **Room on Laws.** The card shrinks by the height of the bar. If it feels cramped on short screens, the
  dials row is the first thing to tighten.
- **A number stuck too low.** If a flight is cut off, its amount must still be counted. Every flight ends
  by clearing what it held back, including when its screen closes.
- **Startup.** The header exists before the texts are loaded. Shown too early, it would keep placeholder
  text, so it is switched on only together with the main screens.

## 6. Decisions made in this plan

The user accepted these on 2026-12-25:

1. The tap that closes a tooltip does nothing else (step 4).
2. Income per hour is the full rate, even when storages are full (step 1).
3. The buy-up in the characteristics popup keeps its current animation. Nothing flies there, because the
   popup's own rows already show the change.
