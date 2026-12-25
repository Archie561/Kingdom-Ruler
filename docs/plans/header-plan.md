# Resource header — implementation plan

**Progress:** all 8 steps done. How it works is in `docs/modules/ResourceHeader.md`.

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
    ResourceHeaderView             the object screens call: "fly this much of this, from here"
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

### Step 1 — Economy reports its gold per hour ✔

> **Done 2026-12-25.** 691 EditMode tests pass (683 + 8 new). Built as planned. No Play-mode check:
> nothing on screen uses the figure yet.

- The Ledger gets one new figure, total gold per hour. It stores what it is told and calculates nothing.
- Economy sets it when a new game starts, when a save loads, and after every purchase.
- It is the full production rate, whether or not some storages are full.
- **Tests:** the figure is right after a new game, a load, a purchase for gold and one with crystals.
- 🟡 Ledger API.

### Step 2 — What the header says ✔

> **Done 2026-12-25.** 704 EditMode tests pass (691 + 13 new). What turned out differently:
> - **The tooltips carry everything the approved mock shows**: a total beside the title, a progress bar
>   for each characteristic and warehouse, "full" on a full warehouse, and one line saying what gold and
>   crystals are for.
> - **Tooltip numbers are written in full**, except the income per hour, which is abbreviated as on the
>   Economy panel.
> - The object screens will call is named `ResourceHeaderView`; `ResourceHeader` is already the name of
>   the folder and its namespace.

- The presenter: four numbers, and the contents of each tooltip.
- Texts in English and Ukrainian. Resource and characteristic names come from the existing lists.
- Reading the number suffixes moves out of Economy into the shared place, so it is written once.
- Nothing is visible yet.
- **Tests:** totals, abbreviation, tooltip contents, language change, and all texts present in both
  languages.
- 🟡 new system.

### Step 3 — The bar on screen ✔

> **Done 2026-12-25.** 703 EditMode tests pass (704, minus the test of the removed gold total). Checked in
> Play mode from Bootstrap, in both languages. What turned out differently:
> - **Changes too small to see are not animated.** Large warehouses gain a unit several times a second, and
>   animating each one would keep an idle screen busy.
> - **The law card's text now starts right under its title.** On a short screen the shorter card made the
>   two overlap.
> - **Checked:** 9:16; 3:4, where the tallest popup keeps 30 units clear of the bar; and a device with a
>   notch, by its layout numbers, because the simulator gives no screenshot.
> - Economy's "Gold" text (`ui.gold`), the caption of the removed total, was deleted in step 4.

- The header prefab with placeholder icons, placed in Bootstrap. Its background also covers the notch.
- Laws, Trade and Economy move their content down by the bar's height, about 150 units.
- Numbers follow the Ledger and count smoothly up or down.
- Economy's temporary gold total is deleted and its business list moves up. That removes one script and
  one object inside a prefab, so approving this step approves the deletion.
- The header ignores taps while a popup is open.
- **Check:** a normal phone, a phone with a notch and a short 4:3 screen. Laws loses the most room, and
  the tallest popup (characteristics) must not run under the bar.

### Step 4 — Tooltips ✔

> **Done 2026-12-25.** 706 EditMode tests pass (703 + 3 new). Checked in Play mode from Bootstrap: all four
> tooltips in both languages on 9:16, 3:4 and a device with a notch, and every way to open, switch and
> close them through real raycasts. What turned out differently:
> - **A tap on the tooltip itself closes it too**, like a tap anywhere else.
> - **Switching to another item plays only the opening sound.**
> - **A stock and capacity too long for its column is written smaller.** In Ukrainian that starts at five
>   digits ("65 680 / 65 680 повний"); seven digits still fit.
> - Rows without an icon move their name into the empty place, since the icons have no art yet.

- A tap on an item opens its tooltip under it; its numbers stay live while it is open.
- One tooltip at a time. It closes on a second tap, a tap anywhere else, or when a popup opens. Tapping
  another item switches to that one.
- The tap that closes it does nothing else, so the player cannot swipe a law by accident.
- Appears and disappears with a short animation and a sound.
- **Look, from the approved design** (sizes in canvas units, approximate):
  - a light panel `#F0DDB4` with a `#1C140E` edge of 5, dark text `#2E2219`, muted text `#6A5440`, and a
    small arrow pointing up at the tapped item, whose own face turns `#6A4F39`;
  - the title on the left and the total on the right, on one line;
  - characteristics: about 1010 wide, two columns, each cell an icon, the name over a thin progress bar,
    and the level;
  - trade resources: about 1010 wide, three columns, each cell an icon and name, the stock and capacity,
    and a thin bar. A full warehouse is red: text `#8C321F`, bar `#A8442F`;
  - bars are `#4C7F3C` on `#D9C39A`;
  - gold and crystals: about 690 wide, on the right side of the screen. Gold has the income line, both have
    the muted hint.
- **Check:** the two outer tooltips stay inside the screen, and long Ukrainian texts fit.

### Step 5 — Flying resources, and gold on Economy ✔

> **Done 2026-12-25.** 723 EditMode tests pass (706 + 17 new). Checked in Play mode from Bootstrap through
> real raycasts: three quick collects with a tab switch while the coins were in the air, a collect from the
> panel with the panel closed in mid-flight, spending gold in mid-flight, and three crystals as three icons.
> What turned out differently:
> - **The flying icons belong to the header, not to the screen**, so a tab switch or a closing panel cannot
>   cut a flight, and they are drawn above an open popup.
> - **The item bounces for every icon that lands**; the sound plays once, with the first one.
> - **The gold and crystals tooltips wait for flying resources too**, so they always agree with the item.
> - **Economy does not use the header's own amount label**, because its "+N" is already at the button. The
>   label is built and tested; the first mechanic that needs it asks for it with `showAmount`.

- The flight itself: up to 7 icons leave the source, land one after another, and each adds its share to
  the number. The item gives a small bounce, with one soft sound per flight.
- The amount label ("+13") that a counter shows when a flight lands.
- Small amounts use fewer icons: 3 units are 3 icons.
- Economy uses it for Collect, both from a business's row and from its panel. The icons start from the
  button that was tapped. The existing "+N" label stays.
- **Tests:** the shares always add up to the exact amount; spending gold while coins are in the air never
  shows a negative or wrong final number; two flights at once.
- **Check:** quick collects from several businesses, and switching tabs in mid-flight.

### Step 6 — Trade ✔

> **Done 2026-12-25.** 730 EditMode tests pass (723 + 7 new). Checked in Play mode from Bootstrap through
> real raycasts: a trade of 12,345, 64 and 3 units, a tab switch in mid-flight, two trades in the air at
> once, and a trade that overfills two warehouses; on 9:16 and a notch in Ukrainian, and on 3:4 in English.
> What turned out differently:
> - **Each resource leaves from its own line of the offer**, not from the middle of the row.
> - **The icons land on the tile's stock number**, because the tile's icon slot is hidden until the
>   resources have art. Until then the flying icon is the header's crate for every resource.
> - **The trade resources tooltip waits for flying units too**, row by row, so it always agrees with the
>   tiles and the total. Popups show the real stock.

- After a trade, each received resource flies from the accepted offer to its own warehouse tile. The tile
  counts up as it lands and shows the amount, "+13".
- Given resources only count down. That is spending, not a loss.
- Units that did not fit in the warehouse do not fly. The receipt already lists them.
- **Tests:** what flies is exactly what the warehouse received.

### Step 7 — Laws ✔

> **Done 2026-12-25.** 746 EditMode tests pass (730 + 16 new). Checked in Play mode from Bootstrap with real
> drags and raycasts: a level-up, a card that raises one characteristic and takes more than another has, a
> loss while points are still flying, a tab switch in mid-flight, the tooltip open in mid-flight, a buy-up,
> and both effects on the header's item directly; on 9:16 and a notch in Ukrainian, and on 3:4 in English.
> - **Ledger:** `ReduceCharacteristicPoints` returns the points really lost.
>
> What turned out differently:
> - **All points land with the first icon**, and the dial fills once. A level-up is one animation, and handing
>   the points over icon by icon would restart it each time.
> - **The level-up sound and haptic wait for the landing**, so they come with the dial's animation.
> - **The loss comes first, the gain second**, because a loss needs no flight.
> - **The header's number follows at once**: its counting rounds, so a step of 1 no longer waits for the end.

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

### Step 8 — Full check and documentation ✔

> **Done 2026-12-25.** 746 EditMode tests pass. The full pass in Play mode found nothing wrong with the header:
> 18 views (three screens, both languages, 9:16, 3:4 and a notch), every action on every screen, and four
> header numbers equal to the Ledger after each. Over 5 idle seconds per screen the header redrew nothing.
> - **Fixed:** the Laws screen's prefab had been saved with wrong safe-area anchors. The game corrected them
>   when running, but the Editor would have kept marking the scene as changed.
> - **Noticed, not part of the header:** the Ukrainian "ПРИЙНЯТИ" and "ВІДХИЛИТИ" stamps on the law card wrap
>   onto a second line.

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
