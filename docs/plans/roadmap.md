# Roadmap

**Progress:** Laws, Trade, Economy, Navigation, Popups, the resource header (stage 1), crystal prices
(stage 2), Cities (stage 3), region bonuses (stage 4) and Random Occurrences (stage 5) are built. Next: stage 6, audio,
haptics and Settings. The device build check is on hold.

**To settle: gold must cost the same everywhere.** Decided by the user on 2026-12-28, the way is open. Bigger amounts cost
less per coin, so the missing gold for a city, bought at once, is about 30% cheaper than the same businesses bought one
by one in Economy, and bought gold can be spent on anything. It has to be solved **before the Shop** (stage 7) sells
crystals. Measured in `docs/plans/cities-plan.md`, step 11.

The order in which the rest of the game gets built, and why. It stays high-level: each stage gets
its own plan file in `docs/plans/` when it starts, built one step per prompt. `GDD.md` says what each
mechanic does; this file only orders the work. When a stage is finished, mark it **✔** and update the
progress line.

| # | Stage | Kind | Needs |
|---|---|---|---|
| 1 | Resource header ✔ | new system | — |
| 2 | Crystal prices ✔ | Ledger change | — |
| 3 | Cities ✔ | new module + Ledger state | 1, 2 |
| 4 | Region bonuses ✔ | new shared piece | 3 |
| 5 | Random Occurrences ✔ | new module | 2, 3 |
| 6 | Audio, haptics and Settings | systems | sound assets |
| 7 | Shop | new module | 1, 4 for boosters |
| 8 | Content, balance and release | — | all |
| — | Device build check | verification | a phone; on hold |

## 1. Resource header ✔

Done 2026-12-25: `docs/modules/ResourceHeader.md`, plan in `docs/plans/header-plan.md`.

An always-visible bar at the top (`Systems/`) with four items: characteristics, trade resources, gold
and crystals. All four are shown so that gold does not look more important than the rest. Tapping an
item explains it. Received resources of every kind fly to their counter. The kingdom level and the
Settings button are not here; they sit on the Kingdom screen.

- **Why first:** three screens spend crystals, and the balance has to be visible somewhere. The bar also
  takes space at the top of every screen, so building it before the Kingdom screen means that screen is
  laid out once.
- Replaces the gold total on the Economy screen.
- Includes Economy reporting its gold per hour to the Ledger, which the gold item shows. Occurrences
  need the same figure later.

## 2. Crystal prices ✔

Done 2026-12-28: `GDD.md` §12, plan in `docs/plans/crystal-prices-plan.md`.

One place in the Ledger for what crystals buy.

- **Why here:** Cities sells gold and characteristic levels for crystals. Modules cannot call
  each other, so those prices sit in the Ledger, where Cities can reach them (`ARCHITECTURE.md` §4.3).
- Covers gold, trade resources and characteristic points (`GDD.md` §12). The warehouse upgrade becomes one
  button, where crystals cover only what is missing.
- Also makes each further unit of a business cost more, so that Laws, Trade and Economy grow at about the
  same pace.

## 3. Cities ✔

Done 2026-12-28: `docs/modules/Cities.md`, plan in `docs/plans/cities-plan.md`.

The Kingdom screen, the region map, building and demolishing, region population, the kingdom level.
The largest stage, and the one that gives every other mechanic its purpose.

- Built with one or two placeholder regions. The rest is content (stage 8).
- The app then launches on Kingdom instead of Laws.
- **To settle:** how many regions the finished game has.

## 4. Region bonuses ✔

Done 2026-12-29: `ARCHITECTURE.md` §4.9, plan in `docs/plans/region-bonuses-plan.md`.

What each region grants, and the shared piece that lets one module's bonus change another's rate.

- **Why right after Cities:** the bonus is the main reason to build expensive cities, so Cities cannot
  be balanced without it. Shop boosters will use the same piece.
- Builds the mechanism with two kinds of bonus, Economy income and received goods in Trade. More kinds follow later.
- **To settle:** the bonus of each further region, and a limit for all income bonuses together (`GDD.md` §16).

## 5. Random Occurrences ✔

Done 2026-12-29: `docs/modules/RandomOccurrences.md`, plan in `docs/plans/random-occurrences-plan.md`.

News, incidents and decisions, one at a time, opened from the Kingdom screen.

- **Why after Cities:** its button lives on the Kingdom screen, and some occurrences depend on which
  cities the player owns. Its gold amounts use the income from stage 1.
- Brings the first nav-bar badge.
- Built with placeholder stories and characters. The rest is content (stage 8).
- **To settle:** the cast of characters, later.

## 6. Audio, haptics and Settings

Real sound, music and vibration behind the existing stubs, and the settings panel.

- **Why together:** volume sliders and a haptics switch have nothing to control until the stubs are
  replaced.
- **Can move earlier** at any point: nothing before it blocks it except having the sound files. The
  language switch works without them and could be built on its own.

## 7. Shop

Crystal packs through the existing mock, rewarded ads, bundles and boosters.

- Touches `IPurchasingService`, so every step needs explicit approval (`CLAUDE.md` §2).
- **To settle:** what is sold, and which timers an ad can finish.

## 8. Content, balance and release

The remaining regions, cities, law cards and occurrences; final art; a tutorial; a balance pass over
the whole game against the ~80-hour target. Real store billing and the save-security question
(`GDD.md` §12) belong here too. Every screen is checked once more in all shapes of `CLAUDE.md` §8.

## Device build check

A build on a real phone that saves, closes and loads. The save code has only ever run in the Editor,
and it can fail on a device alone (`ARCHITECTURE.md` §5). Small, independent of every stage, and
cheapest to do before Cities adds more to the save.
