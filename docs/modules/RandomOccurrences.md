# Random Occurrences module — architecture

> Implements **GDD.md §10 — Random Occurrences**: the letters on the Kingdom screen. The GDD says *what* the mechanic does;
> this document says *how it is built* and which decisions must survive future changes. Project-wide rules live in
> `ARCHITECTURE.md`. Never call the mechanic "Random Events": an event is a message on the bus.

---

## 1. The mechanic in one paragraph

A letter waits on the Kingdom screen until the player opens it. It is **news** without any effect, an **incident** that gives or
takes at that moment, or a **decision** with 2–3 options, some of which cost something. The next letter comes 5 to 10 minutes
after this one is dealt with, also while the app is closed. What it brings is drawn when it is opened: first the kind, from a
bag of ten, then one of that kind that fits the player. Every amount is a share of something the player has built up, so one
story fits the whole game.

---

## 2. Structure

```
Modules/RandomOccurrences/
  Scripts/                              assembly KingdomRuler.Modules.RandomOccurrences
    Data/
      OccurrenceDefinition.cs           what every occurrence has: id, tie to a city, character; its text keys
      NewsDefinition.cs, IncidentDefinition.cs, DecisionDefinition.cs     the three types
      DecisionOption.cs, OccurrenceCost.cs, OccurrenceEffects.cs          what an option costs, what comes of it
      TradeResourceShare.cs, CharacteristicShare.cs                       one line of either, in percent
      CharacterDefinition.cs            who writes: id and portrait
      CityTie.cs, OccurrenceKind.cs
      OccurrencesConfig.cs              the list, the bag's mix, the time between two letters
    Model/                              the mechanic — plain C#
      OccurrencesManager.cs             waiting, opening, answering, giving and taking, the save
      OccurrencePicker.cs               which one comes next
      OccurrenceAmounts.cs              from shares to gold, units and points
      Occurrence.cs, OccurrenceChanges.cs    an opened letter, and what it really did
    UI/
      OccurrencesPresenter.cs           model ↔ view; the way from a tap to the outcome; sounds and haptics
      OccurrencesUIText.cs
      Letter/                           the letter on the Kingdom screen, and the badge on its tab
      OccurrencePopup/                  the opened letter
      DecisionOption/  CostLine/  ChangeLine/     its parts
  ScriptableObjects/
    Config/OccurrencesConfig.asset
    Occurrences/<Type>/                 one asset per story
    Characters/                         one asset per character
  Prefabs/                              WaitingLetter, LetterBadge, OccurrencePopup, DecisionOption, CostLine, ChangeLine
  Localization/                         OccurrencesUITable (the window), OccurrencesTable (stories and characters, by id)
  Images/                               placeholders, drawn by script
```

**Dependencies point one way:** `UI → Model → Data`, and everything may use `Systems/` and `Shared/`.

```
 UI      LetterView, LetterBadgeView ──► OccurrencesPresenter ──► OccurrencesManager, PopupSystem,
         OccurrencePopup ──► ResourceHeaderView                   IAudioService, IHapticService,
           (gains fly, losses drop)                               ILocalizationService, the two registries
                                                    │
 Model   OccurrencesManager ──► OccurrencePicker, OccurrenceAmounts
            └──► KingdomLedger (reads the cities and the income, writes), IClock
 Data    OccurrencesConfig ──► OccurrenceDefinition ──► CharacterDefinition
```

**What is not here.** The standing cities and the income are read from the Ledger, and so is where a city's name is
(`CityText`). Paying is the Ledger's `TrySpend`, and leveling its curve. No other module is known, and no bus event is used.

**Registration.** The composition root registers `OccurrencesConfig`, `OccurrencesManager` and `OccurrencesPresenter`. The
letter and the badge sit in the prefabs of Cities and Navigation, and are injected on their own (`ARCHITECTURE.md` §4.6).

---

## 3. Classes

| Class | Responsibility |
|---|---|
| `OccurrencesManager` | The entry point and **the only class in the module that touches the Ledger or the clock**. `IsWaiting`, `Open`; for the open decision `CostOf`, `CanAfford`, `Answer`; `WaitingChanged`. |
| `OccurrencePicker` | The bag, no repeats, and what fits: the cities, and an income for whatever takes gold. |
| `OccurrenceAmounts` | A share of an hour's income, of a warehouse or of a level, rounded to the nearest and never to nothing. |
| `OccurrenceChanges` | What was really gained and lost, and what did not fit. **The cost of an option is not in it.** |
| `OccurrencesPresenter` | Turns a letter into localized window data; runs the window; owns sound and haptics. |
| `LetterView`, `LetterBadgeView` | The letter arriving, shaking and leaving, on a Canvas of its own; the badge on every screen. |
| `OccurrencePopup` | The sheet of paper: news, an incident, a decision, or what came of one. Its choice is an option or Close. |
| `DecisionOptionView`, `CostLineView`, `ChangeLineView` | One option with its cost; one thing it costs; one line of what changed, which also flies or drops. |

---

## 4. Rules that must hold

### 4.1 Either a letter waits or the countdown runs
Never both, so the due time alone says which, and letters cannot pile up. A due time further away than the longest wait is
pulled back, because a clock moved back must not hold letters up (`ARCHITECTURE.md` §4.5).

### 4.2 Drawn when it is opened, not when it arrives
So it fits the cities and the income of that moment. An opened decision is kept, and saved with its city, until it is answered.
Putting it aside or closing the game never swaps it. Only a demolished city does.

### 4.3 A bag, not a chance for each letter
Every ten letters have exactly the mix on the config, and the very first one is a good incident. A kind with nothing for this
player is passed over. What has been seen is remembered, not what is left, because what fits keeps changing.

### 4.4 Nothing takes gold before the player earns any
A new game starts with exactly the price of the first business. A letter that took some of it would leave the player without
any way to earn more. `OccurrenceDefinition.TakesGold` covers a loss, a cost and a costly outcome, and such an occurrence
comes only once there is an income. It is not enough to protect the gold and show the letter all the same: an option would then
say "Not enough yet" to a player who sees 100 gold.

### 4.5 A loss takes at most what is there, a cost all or nothing
A loss never takes a level. A cost that cannot be paid in full is refused, with nothing paid and the decision still open. Paying
in part would make emptying a warehouse first the cheapest way to choose.

### 4.6 The window exists before the letter is opened
An incident counts the moment it is opened, so it must never do so unseen.

### 4.7 A decision is read again, its outcome is not
While it waits, the window reads it four times a second, because a warehouse can fill and make an option payable. The manager
forgets a decision with its answer, so the presenter keeps the outcome and the window shows that from then on.

### 4.8 Changes play in the frame they happen
`PlayChanges` and `PlayOutcome` are called right after `Open` and `Answer`. A frame later the header would already show the new
number. The flights start before the sheet turns over, because a folded sheet has all its lines in one place.

### 4.9 Ids are save keys and text keys
Never rename an `OccurrenceId`. An option's texts are found by its place in the list, so reordering options means moving them.

---

## 5. Flow: from a tap to the outcome

```
LetterView ─► OccurrencesPresenter.OpenLetter
                Create the window ─► OccurrencesManager.Open ─► Show ─► PlayChanges
                  news, an incident ─► Close
                  a decision ─┬─ a tap outside ─► it waits again
                              └─ an option ─► OccurrencesManager.Answer
                                                ├─ refused ─► the window stays
                                                └─ paid ─► PlayOutcome ─► Close or a tap outside
```

---

## 6. Feel

| Moment | Animation | Sound | Haptic |
|---|---|---|---|
| A letter arrives | it drops in, the badge appears | `sfx_occurrences_letter_arrived`, only on the Kingdom screen | — |
| It waits | it shakes every three seconds | — | — |
| It is opened | the letter shrinks away, the window opens | `sfx_occurrences_opened`, `_opened_good`, `_opened_bad` | — |
| Something is gained or lost | it flies to the header, or drops from it | the header's | — |
| An option is chosen | the sheet turns over | `sfx_occurrences_answered` | light |
| An option is refused after all | — | `sfx_occurrences_refused` | — |

Paying is no loss: the header only counts down (GDD §13).

---

## 7. How to extend

**Add a story** — no code:
1. *Create ▸ Kingdom Ruler ▸ Random Occurrences ▸ News, Incident or Decision*, in the folder of its type, with a new id.
2. Its texts in `OccurrencesTable`, in both languages: `<id>.title`, `<id>.text`, and for each option of a decision
   `<id>.option1` and `<id>.outcome1`, counted from 1.
3. An entry in `OccurrencesConfig`.

The content tests report what was forgotten. Keep the number of stories of each kind close to the mix of the bag, or one kind
repeats sooner than the others.

**Tie it to a city** — *One City* with that city's id, or *Any City* for a template with `{0}` where the name belongs. In
Ukrainian always «{0}» after the word "місто", so that the name needs no other case.

**Choose amounts** — what the present ones are:

| | Gives | Takes or costs |
|---|---:|---:|
| Gold, in hours of income | 1; a toll ¼ | ½ for a loss; 0.4–½ for an option |
| A trade resource, of its warehouse | 10–12% | 5% for a loss; 5–10% for an option |
| A characteristic, of its level | 8%; a paid option 6–16% | 4% |

Then run the simulation (§9). Gold is the number to be careful with: what is not invested in businesses is missing many times
over later. At an hour of income for an option, a player who always paid had 12% less income on day 20.

**Add a character** — a `CharacterDefinition` with a portrait, and `<id>.name`. The portrait is a square, 16 pixels for now.

**Change the mix or the time** — `OccurrencesConfig`.

**More than six lines of changes, or three kinds of cost** — `OccurrencePopup.ChangeLineCount` and
`DecisionOptionView.CostLineCount`, with more slots in the prefabs. The window may be at most 1500 high.

---

## 8. Tests

`Assets/Tests/EditMode/Modules/RandomOccurrences/`

| File | Covers |
|---|---|
| `OccurrencesManagerTests` | waiting and the countdown; opening; gains, losses and what does not fit; options, costs and refusals; the save, also a damaged one; §4.4 |
| `OccurrencePickerTests` | the mix, no repeats, cities, templates, what takes gold |
| `OccurrenceAmountsTests` | shares and their rounding |
| `OccurrencesPresenterTests` | the letter and its sound; every line of the window; options, answers and refusals |
| `OccurrencesContentTests` | the real assets: ids, texts, cities, gaps, a free option, sensible shares, what fits the window |

**What EditMode cannot cover:** the window's loop, and everything MonoBehaviour and DOTween. **Play mode**, always from
`Bootstrap`, with every tap a real `EventSystem` raycast, verified:
- a new game: 13 letters without a business never touched the starting gold, and after the first business the others came;
- all 20 stories in both languages, with no text cut off; the highest is 1080;
- a letter arriving on the Kingdom screen and while another screen is open;
- gains, losses, a full warehouse, and a loss with nothing to lose;
- a decision: every option, too expensive, payable while the window is open, refused, put aside, and the same after a restart;
- the letter, the badge and the window in all five shapes of `CLAUDE.md` §8.

---

## 9. Balance

Measured with 160 simulated players of the Cities and region bonus stages, compared one by one with the same players without
letters. Four short visits a day bring about 5 letters.

| | Region 1 opens the next | Region 1 at 100% | Income on day 20 | Mean level on day 30 |
|---|---:|---:|---:|---:|
| No letters | day 5.4 | 9.5 | | 9.8 |
| Any option | 5.4 | 9.4 | +2% | 10.1 |
| Always pays | 5.4 | 9.5 | −5% | 10.5 |
| Always the free option | 5.4 | 9.4 | +5% | 9.8 |
| One hour in one go every day | 5.3 | 9.3 | +6% | 10.8 |
| Four more hours every day | 5.2 | 9.1 | +15% | 13.0 |

So letters are a small extra and not a second economy: they do not change the pace of the regions, and paying trades a little
gold for characteristics. Only characteristics add up for someone who plays for hours.

---

## 10. Known gaps

| Gap | Note |
|---|---|
| Placeholder content and art | 20 stories, 3 characters, pictures drawn by script. At 5 letters a day more than half of them have come within the last 20. The finished game needs a few hundred. |
| How much is missing is not shown | An option only says "Not enough yet". The manager would have to say what is missing. |
| Long sessions | Someone who plays for hours gains levels noticeably faster (§9). The time between letters is the first thing to change. |
| No icons for resources and characteristics | All of a kind borrow the header's icon. |
| Sounds and haptics are stubs | As everywhere, until stage 6. |
| Not run on a phone | Only the Editor and its device simulator. |
