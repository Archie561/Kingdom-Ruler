# Random Occurrences — implementation plan

**Progress:** draft of 2026-12-29, waiting for the user's answers to §6. No step has been started.

> Implements **GDD §10 — Random Occurrences**, stage 5 of `docs/plans/roadmap.md`. One step per prompt, and only when the
> user asks for it. A finished step is marked **✔** here with a detailed note, the progress line is updated, and the step
> is committed on the branch `random-occurrences`. The pull request comes after the last step.
>
> Baseline: **952 EditMode tests**, all passing.

---

## 1. Summary

**Goal.** Every half hour or so a letter waits on the Kingdom screen. Opening it tells a small story, and most of the time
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

**One letter at a time.** When its time comes, a letter waits as long as it takes. The countdown to the next one starts when
the player has dealt with it.

**What comes next** is decided when the player opens the letter, in two draws:

1. **The kind, from a bag of ten.** The bag is shuffled and emptied before it is filled again, so every ten letters have
   exactly this mix:

   | Kind | Of ten | |
   |---|---:|---|
   | Good incident | 4 | something good has happened |
   | Decision | 3 | paying is worth it, and one option is free |
   | News | 2 | a joke or a rumor, no effect |
   | Bad incident | 1 | a small loss |

2. **The occurrence of that kind.** Any that fits the player's cities, and none twice until all that fit have been seen.

Why a bag and not plain chance, over a month of letters:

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

| | Good incident | Bad incident | A decision's paid option |
|---|---:|---:|---|
| Gold, in hours of income | 1–2 | ½–1 | gives back about twice what it costs |
| A trade resource, of its warehouse | 20% | 10% | the same |
| A characteristic, of its level | 15% | 8% | the same |

- A loss is about half of a gain and never takes more than there is. A characteristic never loses a level.
- With almost no income, gold counts as if the player owned one bakery, as crystal prices do.
- At four or five letters a day this adds about 2% to trade and 3 to 6% to gold. Step 7 checks that all letters together
  speed the game up by no more than about 5%.

**Decisions.** Each option shows its cost. One is always free. An option the player cannot fully pay is switched off. After
the choice the character says what came of it, and the resources move.

## 3. Structure

```
Modules/RandomOccurrences/        NEW 🟡 the usual Data / Model / UI
  Scripts/Data/
    OccurrenceDefinition          one occurrence: id, kind, its tie to a city, character, effects or options
    CharacterDefinition           one character: id and portrait
    OccurrencesConfig             the list, the bag's mix, the time between two letters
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

### Step 1 — Occurrences as content 🟡
The new module, the three kinds of asset, and the first placeholder stories: a few of every kind, with one-city letters and
templates among them. Content tests check ids, texts, cities, a free option in every decision, and that a good incident
is good and a bad one bad.

### Step 2 — What comes next, and when 🟡
The countdown, the bag, no repeats, the check for cities and the random city of a template. Saved and loaded, away time
included. Nothing on screen yet.

### Step 3 — Effects and decisions
Shares become amounts, incidents give and take, options are paid and pay back. All through the Ledger, tested without a
screen.

### Step 4 — A letter is waiting
The letter button on the Kingdom screen, with the time left while there is none, and the badge on the Kingdom tab. A sound
when a letter arrives.

### Step 5 — The window: news and incidents
The first letters that can be read. What was gained flies to the header, what was lost drops from it. **Before this step** the
user chooses the look from 2–3 sketches, for this window and the one of step 6.

### Step 6 — Decisions
The character, the options with their costs, the outcome, and putting a decision aside for later.

### Step 7 — Content, balance and documentation
The placeholder stories filled up to about 20, the pace checked with the simulation, `docs/modules/RandomOccurrences.md`, a
full pass, the pull request and the merge.

## 5. Smaller defaults

Easy to change, and built like this unless the user says otherwise:
- A new game, and a save from before this stage, has its first letter waiting at once, and that one is a good incident.
- "Owning a city" means that it stands now, not that it was built once.
- A letter is tied to at most one city.
- News and incidents may also have a character. A decision always has one.
- No haptic when a letter arrives. A light one when an option is chosen.

## 6. Questions for the user

1. **The mix.** Of ten letters: 4 good incidents, 3 decisions, 2 news, 1 bad incident?
2. **The look of a waiting letter.** *Recommended:* the same for all kinds. GDD §10 allows an icon per type, but a player who
   recognizes a bad one would leave it there, and it would block all later ones.
3. **Putting a decision aside.** *Recommended:* yes. A tap outside closes it, the same decision waits, and no new letter comes
   until it is answered. The player can then collect the gold for an option first.
4. **What a paid option brings.** *Recommended:* the player sees only the cost, and paying always gives back more than it took.
   The surprise is what comes and how much. The free option gives little or nothing, or costs a little. The other way is
   that some paid options fail, which is more exciting and teaches players not to pay.
5. **The time between letters.** *Recommended:* 30 minutes, shown on the button. That is about one letter per visit.

## 7. Risks

- **Too little content is noticed quickly.** 20 stories last about five days before they repeat. The mechanism does not
  care, the finished game needs many more.
- **Small shares early on.** With one bakery an hour of income is 35 gold. Resources and characteristics carry the first days.
- **Gold multiplies**, because players reinvest it (measured in the region bonuses stage). So gold rewards stay small.
