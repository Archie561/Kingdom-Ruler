# Random Occurrences — implementation plan

**Progress:** finished on 2026-12-29, all 7 steps. `docs/modules/RandomOccurrences.md` is the reference from here on.

> Implements **GDD §10 — Random Occurrences**, stage 5 of `docs/plans/roadmap.md`. One step per prompt, and only when the
> user asks for it. A finished step is marked **✔** here with a detailed note, the progress line is updated, and the step
> is committed on the branch `random-occurrences`. The pull request comes after the last step.
>
> Baseline: **952 EditMode tests**, all passing.

---

## 1. Summary

**Goal.** Every 5 to 10 minutes a letter waits on the Kingdom screen. Opening it tells a small story, and most of the time
the player is better off for it. This stage builds the **mechanism**; the final stories come later.

**In scope**
- The three types: news, incidents and decisions with 2–3 options.
- What comes next: a fixed mix, no repeats, and only what fits the player's cities.
- Letters tied to one city, and templates that name a random city of the player.
- The letter on the Kingdom screen, its window, and a badge on the Kingdom tab.
- About 20 placeholder occurrences and 3 placeholder characters, in both languages.

**Out of scope**
- Final stories, characters and art.
- Pacing that reacts to the player's progress, and letters that resolve themselves (GDD §10, "Later" and the fallback).
- Occurrences that act on one business, and a region bonus for more good ones.

## 2. How it works

**One letter at a time.** When its time comes, a letter waits as long as it takes. All letters look the same until they are
opened, and no countdown is shown.
- **News and incidents are a done deal.** They count the moment the letter is opened, and closing the window ends them.
- **A decision can be put aside.** A tap outside closes it, and the same decision waits until it is answered.
- **The next letter** comes 5 to 10 minutes later, at a random moment, also while the app is closed. The time runs from the
  opening of news or an incident, and from the answer to a decision.

**What comes next** is decided when the player opens the letter, in two draws:

1. **The kind, from a bag of ten.** The bag is shuffled and emptied before it is filled again, so every ten letters have
   exactly this mix:

   | Kind | Of ten | |
   |---|---:|---|
   | Good incident | 4 | something good has happened |
   | Decision | 3 | 2–3 options, one of them free |
   | News | 2 | a joke or a rumor, no effect |
   | Bad incident | 1 | a small loss |

2. **The occurrence of that kind.** Any that fits the player's cities, and none twice until all that fit have been seen.

Why a bag and not plain chance, over 130 letters, which is about three weeks:

| | Bag | Plain chance, same mix |
|---|---:|---:|
| Players who get three or more bad ones within ten | none | 83% |
| Players who get two bad ones in a row | 11% | 70% |

**Cities.** An occurrence is one of three:

| Tied to | Offered when | Example |
|---|---|---|
| Nothing | always | "The royal cat has gone missing." |
| One city | that city stands | "Millbrook's old mill grinds again." |
| Any city, a template | at least one city stands | "The people of **{city}** have baked the largest pie in the kingdom." |

- For a template, one of the standing cities is drawn when the letter is opened, and its name is put into the text.
- After a demolish the city no longer counts. A decision that was put aside and names a city that is gone is replaced.
- **Ukrainian needs no name in a different case**, because templates always write the name in quotes after the word
  "місто": "У місті «Золоте Поле» спекли найбільший пиріг у королівстві".

**What it gives and takes.** Every amount is a share, so it fits every stage of the game (GDD §10). To start with:

| | Good incident | Bad incident |
|---|---:|---:|
| Gold, in hours of income | ½–1 | ¼–½ |
| A trade resource, of its warehouse | 10% | 5% |
| A characteristic, of its level | 8% | 4% |

- A loss is about half of a gain and never takes more than there is. A characteristic never loses a level.
- With almost no income, gold counts as if the player owned one bakery, as crystal prices do.
- The amounts are small because letters come often. Four short visits a day bring about 5 to 8 letters, an hour of playing
  in one go about 8. Step 7 measures how much all of them together speed the game up.

**Decisions.** Each option shows its cost, and never what comes of it. One is always free. An option the player cannot fully
pay is switched off. After the choice the character says what came of it, and the resources move. **Paying does not always
pay off:** what an option leads to is fixed on its asset, good or bad. How often it goes wrong is a matter of balance and
content, not of the mechanism.

## 3. Structure

```
Modules/RandomOccurrences/        NEW 🟡 the usual Data / Model / UI
  Scripts/Data/
    OccurrenceDefinition          what every occurrence has: id, its tie to a city, character
    NewsDefinition, IncidentDefinition, DecisionDefinition     the three types, each with only its own fields
    CharacterDefinition           one character: id and portrait
    OccurrencesConfig             the list, the bag's mix, the shortest and longest time between two letters
  Scripts/Model/
    OccurrencesManager            the entry point; the only class that touches the Ledger and the clock
    OccurrencePicker              the bag, no repeats, which ones fit the cities; pure
    OccurrenceAmounts             from shares to gold, units and points; pure
  Scripts/UI/                     presenter, the letter button, the tab badge, the window
  ScriptableObjects/              Config/, Occurrences/ and Characters/, one asset each
  Localization/                   OccurrencesUITable (the window), OccurrencesTable (stories, by id)
Systems/Save                      🟡 a new section; save version 10 → 11, older saves still load
Systems/ResourceHeader            gold and trade resources can drop from their counter, as characteristics do
Systems/Ledger/Kingdom            🟡 where the names of cities are found, now that two modules show them
```

### How an occurrence is set up

**One ScriptableObject per occurrence**, as for cities, law cards and businesses. The asset holds what a designer decides, and
no logic and no text:

| Field | News | Incident | Decision |
|---|:-:|:-:|:-:|
| Id, for example `occurrence.giant_pie` | ✔ | ✔ | ✔ |
| Tied to: nothing, one city (its id), or any city (a template) | ✔ | ✔ | ✔ |
| Character | optional | optional | ✔ |
| Good or bad | | ✔ | |
| Effects: shares of gold, trade resources and characteristics, plus or minus | | ✔ | per option |
| 2–3 options, each with a cost and its effects | | | ✔ |

- **Three asset types on a common base**, not one type with a switch. The Inspector then shows only the fields that count,
  and news with a price cannot even be made.
- **Texts are found by the id** in the String Table, in both languages: `<id>.title`, `<id>.text`, and for a decision
  `<id>.option1` and `<id>.outcome1`. In a template `{0}` is the city.
- **A new story** is one asset, its texts and an entry in the config, without code. The content tests report what was
  forgotten: a missing text, a city that does not exist, a decision without a free option, a template without `{0}`.
- **What changes while playing is never on an asset**: when the next letter is due, what has been seen, and a decision put
  aside are the manager's, and go into the save.

**Decisions behind it**
- **Cities are checked in the Ledger**, where the standing cities already are. Occurrences know a city by its id, and a
  content test checks that every id exists.
- **The Ledger needs no new operation.** A decision's cost is a `ResourceCost`, paid all or nothing. A loss is cut down to what
  is there before it is taken.
- **Saved:** when the next letter is due, what is left in the bag, what has been seen, and a decision that was opened and not
  answered, with its city. So closing the game cannot swap a letter for another one.
- **The badge on the tab is a small view of this module placed on the tab**, as the letter button is on the Kingdom screen.
  `ARCHITECTURE.md` §4.6 expected a presenter in Navigation and a new bus event instead. This needs neither.

## 4. Steps

Every step ends with the project compiling without new warnings and all EditMode tests passing. Steps with something on
screen are also checked in Play mode, in both languages and in the five shapes of `CLAUDE.md` §8. Each step corrects the
doc lines it makes outdated. 🟡 marks what approving the step also approves.

### Step 1 — Occurrences as content 🟡 ✔
The new module, its assets (§3), and the first placeholder stories: a few of every kind, with one-city letters and
templates among them. Content tests check ids, texts, cities, a free option in every decision, and that a good incident
is good and a bad one bad.

> **Done 2026-12-29.** 964 EditMode tests pass (952 + 12 new). Nothing uses the content yet, so the game plays as before.
>
> **What was built**, in the new module `Modules/RandomOccurrences`:
> - **`OccurrenceDefinition`** is the common base: id, tie to a city, character. `NewsDefinition`, `IncidentDefinition` and
>   `DecisionDefinition` add only their own fields. Each has an entry in the Create menu.
> - **`OccurrenceEffects`** and **`OccurrenceCost`** hold shares: percent of an hour of income, of a warehouse, of a level. A cost
>   has no characteristics, because those are not something to pay with.
> - **`CityTie`** says which city is needed: none, one certain city by its id, or any.
> - **`OccurrencesConfig`** has the list, the bag's mix and the 5 to 10 minutes.
> - **Texts** are in `OccurrencesTable`, found by the id. Options count from 1: `<id>.option1` and `<id>.outcome1`.
>
> **The placeholder content**: 3 characters without portraits, and 12 occurrences.
>
> | | No city | One city | Any city |
> |---|---:|---:|---:|
> | Good incidents | 2 | 1 | 1 |
> | Bad incidents | 2 | | |
> | News | 2 | | 1 |
> | Decisions | 2 | | 1 |
>
> One paid option leads to nothing (the map of the old mine), and one free option costs a little (the city guard).
>
> **What the content tests check on the real assets**: every asset is listed once; ids are unique; all texts exist; every named
> city is a city of the game; the gap for a city is in templates and nowhere else, in Ukrainian always as «{0}»; good
> incidents outnumber bad ones and only give, bad ones only take; every kind has at least two that need no city; every
> decision has a character, 2–3 options and a free one; no cost is more than a warehouse holds. Eleven mistakes were made on
> purpose, and each was caught.
>
> **Left for later steps:** the place for the names of cities that two modules share (§3) comes with the window, which is the
> first to show one, and the portraits with it.

### Step 2 — What comes next, and when 🟡 ✔
The random time between letters, the bag, no repeats, the check for cities and the random city of a template. Saved and loaded, away time
included. Nothing on screen yet.

> **Done 2026-12-29.** 994 EditMode tests pass (964 + 30 new). The mechanic runs in the game now, but nothing shows it yet.
>
> **What was built**
> - **`OccurrencePicker`** draws the kind from the bag and then an occurrence of that kind that fits the player's cities. It
>   remembers which ones were seen, not a shuffled list of what is left, because what fits changes with every city.
> - **`OccurrencesManager`** knows whether a letter waits, opens it, and counts down to the next one. News and incidents are
>   dealt with when they are opened, a decision when it is answered.
> - **`Occurrence`** is an opened letter: which one it is, and its city.
> - **The save** is version 11, with an `occurrences` section: when the next letter comes, what is left in the bag, what was
>   seen, and an open decision with its city. An older save loads and starts with a waiting letter, a good one.
>
> **Rules it keeps**
> - Either a letter waits or the countdown runs, never both. So letters do not pile up, however long the player is away.
> - A letter's content is drawn when it is opened, not when it arrives, so it fits the cities of that moment.
> - A decision put aside stays the same, also after a restart. It is replaced only when its city was demolished.
> - A kind that has nothing for the player is passed over, so a letter is never empty.
> - A device clock moved back delays the next letter by ten minutes at most.
> - A letter that came while the app was closed is not announced at the start.
>
> **Checked in Play mode** on the player's own save, from before this stage: 26 letters in a row had exactly the mix in every
> ten, no letter came before five minutes or after ten, and Millbrook's name was filled in. A decision put aside was there
> after a restart, and after a demolish another letter came and nothing tied to a city any more.
>
> **For step 3:** choosing an option (`OccurrencesManager.Answer`) only ends the decision so far. It costs and brings nothing yet.

### Step 3 — Effects and decisions ✔
Shares become amounts, incidents give and take, options are paid and pay back. All through the Ledger, tested without a
screen.

> **Done 2026-12-29.** 1,025 EditMode tests pass (994 + 31 new). The whole mechanic works; only the screen is missing.
>
> **What was built**
> - **`OccurrenceAmounts`** turns shares into whole gold, units and points for this player. Rounded to the nearest, and never to
>   nothing. An hour of income counts as at least one bakery's.
> - **`OccurrencesManager.Open`** gives or takes what an incident brings, at that moment.
> - **`CostOf`, `CanAfford` and `Answer`** are a decision's options: the cost, whether it can be paid in full, and choosing it.
>   `Answer` pays the whole cost or nothing, then applies what comes of it.
> - **`OccurrenceChanges`** records what really changed, for the window: gold, units with what did not fit, and points.
>
> **Rules it keeps**
> - A loss takes at most what is there, and never a level. The record says what was really lost.
> - What does not fit a full warehouse is lost, and the record says how much.
> - An option that cannot be paid in full is refused. Nothing is paid, and the decision stays open.
> - The cost is read again when the option is chosen. For a decision put aside it follows the player's income.
> - A cost is not part of the record: the player has seen it on the option.
>
> The Ledger needed no change, as §3 expected.
>
> **Checked in Play mode** on the player's own save with the real stories: 30 letters, every option taken in turn. After each
> one, what the Ledger had really done was the same as the record and the cost. Seen among them: "Wood 3, lost 7" at a full
> warehouse, and an Army loss of 4 points that took only the one point there was.

### Step 4 — A letter is waiting ✔
The letter on the Kingdom screen, which is there only while one waits, and the badge on the Kingdom tab. An animation and a
sound when a letter arrives.

> **Done 2026-12-29.** 1,029 EditMode tests pass (1,025 + 4 new). The mechanic is on screen for the first time. A tap on the
> letter does nothing yet: opening it without a window would give and take without telling the player.
>
> **What was built**
> - **`LetterView`**, the letter in the corner above the region's plate. It drops in when it arrives, shakes a little every
>   three seconds, and shrinks away when it is dealt with. It has its own Canvas, so its shaking redraws nothing else.
> - **`LetterBadgeView`**, the red badge on the Kingdom tab while a letter waits, on every screen.
> - **`OccurrencesPresenter`** tells both, and plays the sound of an arriving letter (`sfx_occurrences_letter_arrived`).
> - Placeholder pictures for both, drawn by script.
>
> **Rules it keeps**
> - A letter is heard only on the Kingdom screen. Elsewhere it arrives silently and the badge appears, as with law cards.
> - Both views belong to this module and are only placed in the prefabs of Cities and Navigation. No code there knows them,
>   and no event crosses between modules, as planned in §3.
> - Building spots stay clear of the letter's corner. The content test for the regions checks it.
>
> **Checked in Play mode** on the player's own save: arriving, shaking, leaving, a letter that arrives while Trade is open, and
> coming back. The letter and the badge in all five screen shapes. A screenshot showed the letter hanging half off the edge
> although its frame was in place; the picture now moves from the middle of its frame.

### Step 5 — The window: news and incidents ✔
The first letters that can be read. What was gained flies to the header, what was lost drops from it. **Before this step** the
user chooses the look from 2–3 sketches, for this window and the one of step 6.

> **Done 2026-12-29.** 1,036 EditMode tests pass (1,029 + 7 new). The user chose **sketch A, the opened letter**, for now
> (https://claude.ai/artifact/1TSNXWE1dej1rfxTAusSZx, together with B "a visitor speaks" and C "a picture tells it").
>
> **What was built**
> - **A tap on the letter opens it** as a sheet of paper with a broken seal: the title, the story, and a line for everything it
>   gave or took. The sheet is as high as what is written on it.
> - **What was gained flies to the header** out of its line, and what was lost drops from it. For that the header can now drop
>   gold and trade resources too, not only characteristics.
> - **What did not fit a full warehouse** has a red line of its own and does not fly. A bad incident that finds nothing to take
>   says so.
> - **Templates name the city.** `CityText` in the Ledger says where a city's name is, so both modules use the same one (§3).
> - Three sounds: a good incident, a bad one, and any other letter. The placeholder seal is drawn by script.
>
> **Rules it keeps**
> - The window is created before the letter is opened. An incident counts at that moment, so it must never do so unseen.
> - The header does not jump ahead: a gain is held back until its first icon lands.
> - Close and a tap outside mean the same. The effects have already happened.
> - No effect may have more than six lines. A content test checks it.
>
> **Until step 6** a decision opens in the same window without its options. It can be closed and waits again, but not answered,
> so no other letter comes after it.
>
> **Checked in Play mode** with real taps: a gain with a full warehouse, a loss, a loss with nothing to lose, news with a city's
> name, a resource that did not fit at all, and a decision put aside and opened again. Both languages, and all five screen
> shapes: nothing cut off.

### Step 6 — Decisions ✔
The character, the options with their costs, the outcome, and putting a decision aside for later.

> **Done 2026-12-29.** 1,044 EditMode tests pass (1,036 + 8 new). The whole mechanic can be played.
>
> **What was built**, in the look of sketch A:
> - **Who writes**: a small portrait beside "The Old Advisor writes:" and the title. News and incidents with a character show it
>   too; without one the title stands in the middle. The three placeholder portraits are drawn by script.
> - **`DecisionOptionView`**, one wide button per option: its text, and its cost or "Free". An option the player cannot fully pay
>   is switched off, with the cost in red and "Not enough yet" under its text.
> - **The outcome in the same window**: the sheet turns over and shows what the character says, the changes and Close.
> - Two sounds, for a choice and for a refused one, and a light haptic for a choice.
>
> **Rules it keeps**
> - A decision is read again four times a second while it is open, so an option becomes payable when a warehouse fills. The
>   window redraws only when something differs.
> - The outcome is drawn in the frame of the answer and then stays as it is. For that a popup can now read its data at once
>   (`Popup.Refresh`), not only at the next refresh.
> - A cost is not a loss: the header counts down and nothing drops.
> - A tap outside puts an open decision aside, and closes the window after the answer. There is no Close button before it.
> - A refused option leaves the window open, with nothing paid.
> - An option asks for at most three different things. A content test checks it.
>
> **Checked in Play mode** with real taps: every option of the old map, among them a paid one that brings nothing; an option too
> expensive, and one that became payable while the window was open, by gold and by a filling warehouse; a gain, a loss, and a
> refusal; putting aside and opening again, also after a restart; the next letter after an answer; news and an incident as
> before. Both languages, all five screen shapes.
>
> **What turned out differently:** an invented letter with long Ukrainian texts and two options of three costs each was 1,567
> high, over the limit of 1,500. The options are more compact now, and it is 1,365. The real decisions are about 1,080.
>
> **Not shown:** how much is missing. The manager says only whether an option can be paid.

### Step 7 — Content, balance and documentation ✔
The placeholder stories filled up to about 20, the pace checked with the simulation, `docs/modules/RandomOccurrences.md`, a
full pass, the pull request and the merge.

> **Done 2026-12-29.** 1,046 EditMode tests pass (1,044 + 2 new).
>
> **The content**: 20 stories, 8 of them new, in both languages. There are as many of each kind as the bag asks for, twice over,
> so none repeats sooner than the others. Every trade resource and every characteristic is in at least one.
>
> | | No city | One city | Any city |
> |---|---:|---:|---:|
> | Good incidents | 4 | 2 | 2 |
> | Bad incidents | 2 | | |
> | News | 2 | 1 | 1 |
> | Decisions | 4 | | 2 |
>
> Of 11 paid options 2 lead to nothing, and one free option brings gold and costs Welfare.
>
> **What the simulation found**, with 160 players compared one by one with the same players without letters:
> - **A new player could lose the gold for their first business** and then had no way to earn more. Now nothing that can take
>   gold comes before there is an income (`GDD.md` §10).
> - **Gold for an option was too dear.** At ¾ to 1 hour of income, a player who always paid had 12 to 15% less income on days 10
>   to 20. It is 0.4 to ½ hour now, and that player reaches every region at the usual time, with levels 0.7 higher on day 30.
> - **Letters do not change the pace.** With four short visits a day every milestone stays within 0.3 days. An hour in one
>   go every day brings 6% more income on day 20, four more hours a day 15%, and characteristics three levels higher on day 30.
>
> **Checked in Play mode** with real taps: a new game with 13 letters before the first business and 12 after it, and all 20
> stories in both languages. The highest window is 1,080 of the 1,500 there are.
>
> **Left open:** the time between letters for someone who plays for hours, and how much is missing for an option.

## 5. Smaller defaults

Easy to change, and built like this unless the user says otherwise:
- A new game, and a save from before this stage, has its first letter waiting at once, and that one is a good incident.
- "Owning a city" means that it stands now, not that it was built once.
- A letter is tied to at most one city.
- News and incidents may also have a character. A decision always has one.
- No haptic when a letter arrives. A light one when an option is chosen.

## 6. Decided by the user

On 2026-12-29:
1. **The mix works for now**: of ten letters 4 good incidents, 3 decisions, 2 news, 1 bad incident.
2. **All waiting letters look the same.** A player who recognized a bad one would leave it there.
3. **Only decisions can be put aside.** News and incidents, also bad ones, are a done deal.
4. **Paying in a decision does not always pay off.** The balance of it comes later; now the mechanism is enough.
5. **5 to 10 minutes between letters, and no timer on screen** for now.
6. **Characters and stories are placeholders**; the mechanism comes first.

## 7. Risks

- **Too little content is noticed quickly.** At 5 to 8 letters a day, 20 stories repeat after 3 or 4 days, and much sooner for
  someone who plays longer. The mechanism does not care, but the finished game needs a few hundred.
- **Long sessions bring many letters.** Someone who plays for hours gets far more than someone with four short visits. If that
  is too much, the times in the config are the first thing to change.
- **Small shares early on.** With one bakery an hour of income is 35 gold. Resources and characteristics carry the first days.
- **Gold multiplies**, because players reinvest it (measured in the region bonuses stage). So gold rewards stay small.
