# Crystal prices — implementation plan

**Progress:** planned, nothing built. Next: step 1.

> Stage 2 of `docs/plans/roadmap.md`. It changes prices in **GDD §6, §7 and §8** and prepares the ones
> Cities needs (§9). One step per prompt, and only when the user asks for it. A finished step is marked
> **✔** here with a short note of what turned out differently, committed, and the progress line is updated.
> The pull request comes after the last step.
>
> Baseline: **746 EditMode tests**, all passing.

---

## 1. Summary

**Goal.** Crystals cost a fair amount at every stage of the game, the same thing costs the same on every
screen, and Laws, Trade and Economy grow at about the same pace.

**In scope**
- One place in the Ledger that prices points, trade resources and gold in crystals.
- The Laws buy-up, the warehouse upgrade and Economy's top-up use it.
- Each further unit of the same business costs more than the last, and new production rates.

**Out of scope**
- Buying missing resources for a city. The price for trade resources is ready for it; the button comes with Cities.
- The price of a law refill and of a trade refresh. See §6.
- Real-money prices of crystals. That is the Shop.
- The effects of law cards. The three cards are placeholders.

## 2. The rules

| What | Price in crystals, rounded up, at least 1 |
|---|---|
| Characteristic points | `10 × (points ÷ 100)^0.7` |
| Trade resources | `5 × (units ÷ 100)^0.4` |
| Gold | `2 × hours^0.7`, where `hours = missing gold ÷ the player's gold per hour` |
| Warehouse upgrade | the price of the trade resources the paired payment would take |

And in gold: **the next unit of a business costs `price × 1.12^owned`**.

- **Bigger amounts cost more, but slower than the amount grows.** Clash of Clans does this: 10 times more
  costs about 5 times more. That is the 0.7.
- **Gold is priced by time**, because business prices grow 400,000 times over the game. Idle games sell gold
  the same way, as hours of income.
- **A new player has no income.** The rate used is never below one bakery's.
- **The warehouse upgrade has no price of its own.** Both ways to pay are then always worth about the same.
  With separate prices, buying the paired resource for a city and spending it on the upgrade would become far
  cheaper than the upgrade.

### What it means

| | Now | New |
|---|---|---|
| Finish characteristic level 1 / 5 / 10 / 15 / 20 | 10 / 33 / 149 / 668 / 2,995 | 10 / 24 / 67 / 190 / 542 |
| A full warehouse at level 1 / 5 / 10 / 15 / 20 | no price | 5 / 10 / 22 / 49 / 109 |
| Warehouse upgrade from level 1 / 5 / 10 / 15 / 19 | 5 / 25 / 192 / 1,460 / 7,389 | 5 / 9 / 20 / 45 / 85 |
| All 19 upgrades of one warehouse | 22,156 | 552 |
| Tavern, owning 1 bakery | 15 | 28 |
| Market, owning 10 tailors | 2,500 | 9 |
| Bank, owning 10 jewellers | 400,000 | 17 |

(The last three with no gold saved, and with the new production rates.)

## 3. The same pace

**The measure:** on which day a typical player reaches a stage. The player opens the game four times a day,
and half of what they earn goes into cities.

| Day | Trade: warehouse level | Laws: characteristic level | Economy today | Economy new |
|---:|---:|---:|---|---|
| 2–3 | 2–3 | 3 | **Bank (the last)** | Tavern |
| 5 | 4 | 5 | | Tailor |
| 8 | 6 | 6 | | Market |
| 18 | 12 | 8 | | Jeweller |
| 30 | 20 (the last) | 10 | | |
| 41 | | 11 | | Bank (the last) |

**The coefficient alone is not enough.** With any value from 1.05 to 1.20 the player still reaches the Bank on
day 3, because the first unit of every business pays for itself in 1 to 1.7 hours. The coefficient only stops
the endless growth after that. So the production rates go down as well, and dearer businesses take longer to
pay back. Prices stay as they are.

| Business | Price of the first | Gold per hour now | New | Pays back in |
|---|---:|---:|---:|---:|
| Bakery | 100 | 60 | 35 | 2.9 h |
| Tavern | 1,500 | 1,000 | 330 | 4.5 h |
| Tailor | 20,000 | 15,000 | 3,000 | 6.7 h |
| Market | 250,000 | 210,000 | 25,000 | 10 h |
| Jeweller | 3,000,000 | 2,800,000 | 200,000 | 15 h |
| Bank | 40,000,000 | 40,000,000 | 1,750,000 | 23 h |

With 1.12, bakeries 1, 2, 10 and 20 cost 100, 112, 277 and 861 gold.

**The three crystal prices also stay close to each other.** One city's worth of shortfall, at three moments:

| Day | Half a warehouse of three resources | One characteristic level | A day's gold |
|---:|---:|---:|---:|
| 3 | 18 | 16 | 19 |
| 14 | 51 | 44 | 19 |
| 30 | 249 | 67 | 19 |

This is why trade resources use 0.4 and not Clash's 0.7. A warehouse grows 2,200 times over the game, a
characteristic level about 15 times by day 30. With 0.7 the last row would read 2,031, 67 and 19.

**What the simulation assumes**, so the numbers can be checked again later:
- four visits a day, all storages collected, the best unit bought first;
- 8 law cards per visit, and each card gives 25 points in total. This is a guess: the real cards do not exist;
- Trade grows only by regeneration and upgrades for the paired resource. Good offers make it faster.

The weakest number is the half spent on cities. If the player spends nothing on them, the Bank comes on
day 10. Cities will settle the real share.

## 4. Structure

```
Systems/Ledger/Scripts/CrystalPricing.cs   NEW 🟡  the three formulas and their numbers; static, like
                                                   CharacteristicLevelingCurve
Systems/Ledger/Scripts/KingdomLedger.cs    🟡      CrystalPriceOfPoints, CrystalPriceOfTradeResources,
                                                   CrystalPriceOfGold (uses the gold per hour it holds)
Modules/Laws                                       the buy-up asks the Ledger; LawsConfig.PointsPerCrystal goes
Modules/Trade                                      the upgrade asks the Ledger; TradeConfig's two crystal
                                                   price numbers go
Modules/Economy                                    a growing unit price, new rates; the top-up asks the
                                                   Ledger; EconomyConfig.GoldPerCrystal goes
```

No new package, no new assembly and **no change to the save**: units owned are already saved, and every price
follows from them.

## 5. Steps

Every step ends with the project compiling without new warnings and all EditMode tests passing, both checked
through Unity MCP. Each step corrects the doc lines it makes outdated.

### Step 1 — The prices in the Ledger

- The three formulas in one file, and the three questions on the Ledger.
- Nothing uses them yet, so the game does not change.
- **Tests:** the values in §2; a bigger amount never costs less; buying in two parts is never cheaper than at
  once; nothing missing costs nothing; the smallest amount costs 1; huge amounts do not overflow; a player
  without income.
- 🟡 Ledger API.

### Step 2 — Laws and Trade

- The buy-up and the warehouse upgrade take their price from the Ledger. Their old settings are removed.
- **Tests:** the price shown is the price charged at every level; the upgrade costs what its paired payment is
  worth, and more at each level.
- **Check in Play mode:** both popups show and charge the new prices.

### Step 3 — A growing unit price in Economy

- Each unit costs 1.12 times the one before, as a whole number of gold.
- ×10 and Max cost exactly the sum of the units one by one, so no button is a better deal.
- The new production rates.
- A unit that would cost more than the most gold a player can hold cannot be bought; the panel shows
  "Maximum owned", as it already does at the units limit.
- **Tests:** the first units' prices; ×10 and Max against single purchases; Max never leaves enough gold for
  one more; no overflow at any number of units.
- **Check in Play mode:** the panel after each purchase, and a save with hundreds of units.

### Step 4 — Gold for crystals in Economy

- The top-up costs hours of income, from the Ledger. The old setting is removed.
- **Tests:** the examples in §2; a new player; a content test that the lowest income used is one bakery's.
- **Check in Play mode:** a top-up early and late in the game; the price shown is the price charged.

### Step 5 — Balance check and documentation

- The table in §3 is worked out again from the numbers in the game's assets.
- One full pass in Play mode over the three screens, in both languages.
- The module docs, `GDD.md`, `ARCHITECTURE.md` and the roadmap are brought up to date. Pull request and merge.

---

## 6. Risks and what is left for later

- **Existing test saves.** A save with 581 bakeries stays valid, but the next one is out of reach. Such a save
  is no longer useful for judging balance; a new game is.
- **The law refill gets worse with time.** It costs 2 crystals a card at every stage, about 12 points per
  crystal, while a buy-up gives 10 points per crystal at level 1 and 22 at level 10. It can be judged only
  with real cards.
- **Laws slow down on their own.** Levels get dearer and cards always give the same points. When the cards are
  written, their points have to be chosen with §3 in mind.
- **City costs** have to follow the same pace. §3 is the starting point for them.

## 7. Decisions made in this plan

To confirm before step 1:

1. **Trade resources use 0.4, not Clash's 0.7** (§3). Characteristic points keep 0.7.
2. **The warehouse upgrade has no settings of its own**: it costs what its paired payment is worth.
3. **The production rates go down**, as in §3. The coefficient alone does not slow the start.
4. **Every price is rounded up.** The buy-up now rounds to the nearest crystal.
