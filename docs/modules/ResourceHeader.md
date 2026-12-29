# Resource header — architecture

> Implements **GDD.md §13 — Resource header**. A system (`Systems/ResourceHeader`), not a module: screens
> make resources fly to it, and nothing may call a module (`ARCHITECTURE.md` §3). Project-wide rules are in
> `ARCHITECTURE.md`; §4.6 there describes the layers and the space every screen leaves for the bar.

---

## 1. What it does

A bar at the top of every screen with four items of equal weight: the sum of all characteristic levels, the
total stock of trade resources, gold and crystals. A tap on an item opens a tooltip that explains it.
Resources the player receives fly to their counter, and lost ones drop from it, always with the amount
really gained or lost.

---

## 2. How a screen uses it

A View is given `ResourceHeaderView` in its `Construct` and calls it **in the same frame the Ledger changed**.

```csharp
// Gold or crystals, to the header's item. showAmount: false when the source already shows "+N".
_header.Fly(HeaderItem.Gold, _presenter.Collect(id), row.CollectButton, showAmount: false);

// A trade resource, to its own counter on the screen. Without one: the header's own item.
_header.FlyTradeResource(type, received.Units, row.ReceiveLine(i), tile);

// Characteristic points, to and from their dial. Without a dial: the header's own item.
_header.FlyCharacteristic(type, points, cardRect, dial);
_header.DropCharacteristic(type, lost, dial);
```

- **Pass what really happened**, not what was asked for: what the Ledger returned. An amount of 0 does nothing.
- **`from`** is the rect the icons leave, starting at its middle.
- **A counter on the screen implements `IResourceCounter`**: where icons arrive, a bounce, and the "+13" label
  (`AmountLabel.prefab`, placed on the counter).
- **That counter must show the header's numbers**, not the Ledger's: `ResourceHeaderPresenter.GetStock` or
  `GetCharacteristic`, polled every frame. Otherwise it changes before the icons arrive.
- **Anything that decides something reads the Ledger**: prices, popups, whether the player can afford it.

| Screen | Flies to, or drops from | Starts from |
|---|---|---|
| Economy | the header's gold | the Collect button, on the row or in the panel |
| Trade | the resource's warehouse tile | its line on the accepted offer |
| Laws | the characteristic's dial | the card |
| Kingdom | the header's gold and trade resources | the price button in the city window |
| Kingdom, an opened letter | the header's gold, trade resources and characteristics | its line in the letter window |

---

## 3. Structure

```
Systems/ResourceHeader/
  Scripts/
    ResourceHeaderView.cs         the object screens call; polls the totals, opens the tooltip
    ResourceHeaderPresenter.cs    what every number and tooltip shows, what is in the air, the sounds
    ResourceHeaderUIText.cs       String Table keys
    HeaderItem.cs                 the four items
    CharacteristicProgress.cs     a level and the points into it, as shown now
    Items/HeaderItemView.cs       one item: icon, number, its animations
    Tooltip/                      the one tooltip the items share, its rows, and their data
    Flights/
      ResourceFlight.cs           one received amount split over its icons
      ResourceFlightsView.cs      the layer on which icons fly and drop
      LossDropView.cs             one dropping "−12"
      AmountLabelView.cs          the "+13" label
      IResourceCounter.cs         what a counter must be able to do
  Prefabs/                        ResourceHeader (in the Bootstrap scene), AmountLabel, the two tooltip rows
  Images/  Localization/          placeholder icons; ResourceHeaderUITable
```

```
 screens' Views ──► ResourceHeaderView ──► ResourceHeaderPresenter ──► KingdomLedger (reads only)
                      ├─ HeaderItemView ×4        ▲                    CharacteristicRegistry, TradeResourceRegistry
                      ├─ HeaderTooltipView        │                    ILocalizationService, IAudioService
                      └─ ResourceFlightsView      │
 TradePresenter, LawsPresenter ───────────────────┘  GetStock, GetCharacteristic, LevelLanded
```

---

## 4. Rules that must hold

### 4.1 The Ledger is always right; the header only delays what it shows
The header keeps no balance of its own. Every number is worked out each time as *the Ledger's value without
what is still in the air*, so it cannot drift, and nothing here touches the save. Each landing icon hands over
an even part of what is left and the last one takes the rest, so rounding never loses a unit.

The player can spend what is still in the air. The number then waits at 0 and ends at the real balance.

### 4.2 One number per resource, shown everywhere
The trade total is the sum of the six `GetStock` values, and the characteristics total is the sum of the six
levels from `GetCharacteristic`. The tooltip rows, the warehouse tiles and the dials read the same methods. They
agree at every moment, also in mid-flight.

### 4.3 Points land all at once
Gold and trade resources arrive icon by icon. Characteristic points all arrive with the **first** icon: a
level-up is one animation of the dial, and handing the points over in parts would restart it. Until then
`GetCharacteristic` returns the state from before the points, stored when the flight started. Subtracting
them later instead would show a level that never was, if a loss came in between.

`LevelLanded` is raised at that moment. `LawsPresenter` plays the level-up sound and haptic on it.

### 4.4 A flight cannot be cut off
Icons live on the header's own layer, in the Bootstrap scene. Switching a tab or closing the popup they came
from does not stop them. An amount held back by a flight that never lands would leave the number too low.

### 4.5 The characteristics item reacts to points
Its number is a sum of levels, so points alone would not show on it. It bounces with the first landing of
every gain and shakes red on every loss, also when the icons fly to a dial. A loss needs no flight, so when a
law does both, the loss plays first.

### 4.6 Layers and taps
| Sorting order | What |
|---|---|
| 100 | the nav bar |
| 200 | popups |
| 210 | the header, so it stays bright over the dimmer |
| 220 | flying and dropping icons |

- While a popup is open the header lets taps through to the dimmer, which closes the popup.
- While a tooltip is open, an invisible catcher behind the bar takes every tap that is not on an item. It
  closes the tooltip and does nothing else, so that tap cannot swipe a law.

### 4.7 An idle header does nothing
Totals are polled, because warehouse regeneration publishes no event (`ARCHITECTURE.md` §4.5). Text is built
only when the **abbreviated** number changes, and a change too small to see in it starts no animation: a large
warehouse gains a unit several times a second.

### 4.8 It appears together with the screens
The Bootstrap scene exists before the save and the texts are loaded. `GameEntryPoint` calls `Show()` last.

### 4.9 Missing art
A resource without an icon flies as its header item's icon, because an `Image` without a sprite is a white
box. Setting the sprite on its definition is all that is needed.

---

## 5. Feel

| Moment | Animation | Sound |
|---|---|---|
| Resources land | counter bounces per icon; "+13" | `sfx_ui_resource_land`, once per flight |
| Points are lost | "−12" pops up, falls and fades; the item shakes red | `sfx_ui_resource_loss` |
| Tooltip opens / closes | scales and fades | `sfx_ui_tooltip_open` / `sfx_ui_tooltip_close` |

There is no haptic here: the action that caused the change plays its own, and haptics must not stack (GDD §3).
At most 7 icons fly, one per unit for smaller amounts.

---

## 6. How to extend

**Make something new fly from a screen** — inject `ResourceHeaderView` and call the method for that resource with
what the Ledger returned.

**Give a screen its own counter** — implement `IResourceCounter` on its view, put `AmountLabel.prefab` on it, and
read the header's number for it (§2).

**Drop something that was lost** — `Drop` for gold, `DropTradeResource` and `DropCharacteristic`, with what was really lost.
Not for spending, which is no loss (GDD §13).

**Show the same icon beside a text** — `IconOf` gives the icon that flies, also while a resource has none of its own.

**Add text** — a constant on `ResourceHeaderUIText`, also in `AllKeys`, and an entry in both languages.

**Change the bar's height** — also change the top padding of every screen's `SafeArea` (`ARCHITECTURE.md` §4.6).

---

## 7. Tests

`Assets/Tests/EditMode/Systems/ResourceHeader/`

| File | Covers |
|---|---|
| `ResourceFlightTests` | icons per amount; even shares that add up exactly |
| `ResourceHeaderPresenterTests` | totals; what a flight holds back, for every resource; spending or losing in mid-air; two flights at once; level-ups; one sound per flight; every tooltip; which tooltip is open; the language switch |
| `ResourceHeaderTextTests` | every text exists in both languages |

What flies is checked where it starts: `EconomyPresenterTests`, `TradePresenterTests`, `LawsManagerTests`.

**Play mode**, always from `Bootstrap`, with every tap a real `EventSystem` raycast, verified:
- all three screens in both languages on 9:16, 3:4 and a notch: the content starts exactly under the bar;
- every kind of flight and drop, from every source, also across a tab switch, with the source popup closed, with
  two flights at once, and while spending or losing in mid-air: the shown number never exceeds the Ledger's
  and always ends equal to it;
- the four tooltips open, switch and close in every way, and agree with the counters in mid-flight;
- each tooltip stays on the screen and under its item in all five shapes of `CLAUDE.md` §8;
- a tap on the header while a popup is open closes the popup and opens nothing;
- **an idle screen redraws only numbers that really change**: over 5 seconds the header redrew nothing on any
  screen, and Laws redrew nothing at all.

---

## 8. Known gaps

| Gap | Note |
|---|---|
| Placeholder art | The four icons are stand-ins. Characteristics and trade resources have none, so all of a kind fly as one icon. |
| Several landing sounds at once | A trade of three resources plays three at almost the same moment. Judge it with real audio. |
| Not run on a phone | Only the Editor and its device simulator. |
