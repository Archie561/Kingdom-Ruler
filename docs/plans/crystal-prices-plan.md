# Crystal prices — implementation plan

**Progress:** all 7 steps done.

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
- The Laws buy-up and Economy's top-up use it. So does the warehouse upgrade, which becomes one button:
  crystals only cover what is missing.
- Each further unit of the same business costs more than the last, and new production rates.

**Out of scope**
- Buying missing resources for a city. The price for trade resources is ready for it; the button comes with Cities.
- The price of a law refill and of a trade refresh. See §6.
- Real-money prices of crystals. That is the Shop.
- The real law cards. Only the rule for their points (§3) and new effects for the three placeholders.

## 2. The rules

| What | Price in crystals, rounded up, at least 1 |
|---|---|
| Characteristic points | `10 × (points ÷ 100)^0.7` |
| Trade resources | `5 × (units ÷ 100)^0.4` |
| Gold | `2 × (income ÷ 35)^0.25 × hours^0.7`, where `income` is the player's gold per hour and `hours = missing gold ÷ income` |
| Warehouse upgrade | the price of the missing units of the paired resource |

And in gold: **the next unit of a business costs `price × 1.12^owned`**.

- **Bigger amounts cost more, but slower than the amount grows.** Clash of Clans does this: 10 times more
  costs about 5 times more. That is the 0.7.
- **Gold is priced by time**, because business prices grow 400,000 times over the game. Idle games sell gold
  the same way, as hours of income. An hour costs more as the income grows, see §3.
- **A new player has no income.** The rate used is never below one bakery's.
- **The warehouse upgrade has no crystal price of its own.** With separate prices, buying the paired resource
  for a city and spending it on the upgrade would become far cheaper than the upgrade.

### What it means

| | Now | New |
|---|---|---|
| Finish characteristic level 1 / 5 / 10 / 15 / 20 | 10 / 33 / 149 / 668 / 2,995 | 10 / 24 / 67 / 190 / 542 |
| A full warehouse at level 1 / 5 / 10 / 15 / 20 | no price | 5 / 10 / 22 / 49 / 109 |
| Warehouse upgrade from level 1 / 5 / 10 / 15 / 19, with nothing in stock | 5 / 25 / 192 / 1,460 / 7,389 | 5 / 9 / 20 / 45 / 85 |
| All 19 upgrades of one warehouse, with nothing in stock | 22,156 | 552 |
| Tavern, owning 1 bakery | 15 | 28 |
| Market, owning 10 tailors | 2,500 | 48 |
| Bank, owning 10 jewellers | 400,000 | 252 |

(The last three with no gold saved, and with the new production rates.)

## 3. The same pace

**The measure:** on which day a typical player reaches a stage. The player opens the game four times a day,
and half of what they earn goes into cities.

| Day | Trade: warehouse level | Laws: characteristic level | Economy today | Economy new |
|---:|---:|---:|---|---|
| 2–3 | 2–3 | 3 | **Bank (the last)** | Tavern |
| 5 | 4 | 4–5 | | Tailor |
| 8 | 6 | 6 | | Market |
| 18 | 12 | 8 | | Jeweller |
| 30 | 20 (the last) | 10 | | |
| 41 | | 10–11 | | Bank (the last) |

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

**A law decision gives 25 points in total**, over one to three characteristics, losses included (`GDD.md` §6).
Tested with 60 random games of 32 cards a day:
- all six characteristics stay within about one level of each other, whether the player reads well or guesses;
- the number is forgiving: 15 or 40 points instead of 25 move the result by about a level and a half;
- losses almost never fall on empty progress, so they are felt as written.

**Rare strong laws** (`GDD.md` §6) fit in: about one card in twenty, +100 for the right decision and −75 for
the wrong one. By day 30 a player who always reads them right is at level 10, and one who always gets them
wrong at level 9. With one card in ten the difference doubles.

**The three crystal prices also stay close to each other.** One city's worth of shortfall, at three moments:

| Day | Half a warehouse of three resources | One characteristic level | Six hours of gold |
|---:|---:|---:|---:|
| 3 | 18 | 16 | 24 |
| 14 | 51 | 36 | 78 |
| 30 | 249 | 67 | 128 |

Half a warehouse of three resources is a quarter of what all six regenerate in a day, so it is compared with a
quarter of a day's gold.

This is why trade resources use 0.4 and not Clash's 0.7. A warehouse grows 2,200 times over the game, a
characteristic level about 15 times by day 30. With 0.7 the last row would read 2,031, 67 and 128.

**Crystals also go about equally far in each mechanic.** What a new player pays in crystals alone to reach the stage
of a given day:

| Day | Laws | Trade | Economy, every hour at one price | Economy |
|---:|---:|---:|---:|---:|
| 3 | 176 | 30 | 51 | 92 |
| 8 | 449 | 210 | 99 | 321 |
| 18 | 882 | 810 | 147 | 744 |
| 41 | 1,671 | 3,312 | 215 | 1,746 |

This is why an hour of income costs more as the income grows (the 0.25). Without it a day's gold costs 19 crystals
all game, while levels and warehouses get dearer. Economy's numbers are the cheapest route a search found; a slightly
cheaper one may exist. Two alternatives were tried:
- a higher price for every hour matches day 41 only at 8 times the price, and a first tavern would then cost 223;
- a price by amount, as for trade resources, asks 136 crystals for ten minutes of income on day 41. This formula asks 13.

**What the simulation assumes**, so the numbers can be checked again later:
- four visits a day, all storages collected, the best unit bought first;
- 8 law cards per visit;
- Trade grows only by regeneration and upgrades for the paired resource. Good offers make it faster.

**City costs decide the real pace**, because Laws spends nothing and the other two do:

| Kept for growth | Last warehouse level | Bank | Characteristics on the Bank's day |
|---:|---:|---:|---:|
| 70% | day 22 | day 24 | level 9 |
| 50% | day 30 | day 41 | level 10–11 |
| 35% | day 43 | day 70 | level 12 |

**What cities can take, if half goes to them.** A starting point for the Cities stage:

| Day | Gold a day | Units of each trade resource a day | Characteristic level reached |
|---:|---:|---:|---:|
| 2 | 10 thousand | 75 | 2–3 |
| 5 | 220 thousand | 170 | 4–5 |
| 8 | 1 million | 380 | 5–6 |
| 18 | 10 million | 4,300 | 8 |
| 30 | 46 million | 74,000 | 9–10 |
| 41 | 87 million | 111,000 | 10–11 |

## 4. Structure

```
Systems/Ledger/Scripts/Crystals/CrystalPricing.cs   NEW 🟡  the three formulas and their numbers; static,
                                                   like CharacteristicLevelingCurve
Systems/Ledger/Scripts/KingdomLedger.cs    🟡      CrystalPriceOfPoints, CrystalPriceOfTradeResources,
                                                   CrystalPriceOfGold (uses the gold per hour it holds)
Modules/Laws                                       the buy-up asks the Ledger; LawsConfig.PointsPerCrystal goes
Modules/Trade                                      one upgrade button and transaction, which asks the Ledger
                                                   for the missing units; WarehousePayment, the second
                                                   button and TradeConfig's two crystal price numbers go
Modules/Economy                                    a growing unit price, new rates; the top-up asks the
                                                   Ledger; EconomyConfig.GoldPerCrystal goes
```

No new package, no new assembly and **no change to the save**: units owned are already saved, and every price
follows from them.

## 5. Steps

Every step ends with the project compiling without new warnings and all EditMode tests passing, both checked
through Unity MCP. Each step corrects the doc lines it makes outdated.

### Step 1 — The prices in the Ledger ✔

> **Done 2026-12-28.** 774 EditMode tests pass (746 + 28 new). Built as planned. No Play-mode check: nothing
> uses the prices yet.
> - The formulas are in the Ledger's `Crystals/` folder, where that resource's rules belong.

- The three formulas in one file, and the three questions on the Ledger.
- Nothing uses them yet, so the game does not change.
- **Tests:** the values in §2; a bigger amount never costs less; buying in two parts is never cheaper than at
  once; nothing missing costs nothing; the smallest amount costs 1; huge amounts do not overflow; a player
  without income.
- 🟡 Ledger API.

### Step 2 — Laws ✔

> **Done 2026-12-28.** 771 EditMode tests pass (774, minus the cases of the old rounding, plus the new ones).
> Checked in Play mode from Bootstrap with real taps and swipes, in both languages: all six prices, a
> purchase, one with too few crystals, and the effects of the cards.
> - **The three placeholder cards** show every shape of the 25-point rule, and over their six decisions each
>   characteristic gets the same 25 points, so a playtest does not favour one dial.

- The buy-up takes its price from the Ledger. Its old setting is removed.
- The three placeholder cards get effects that follow the 25-point rule.
- **Tests:** the price shown is the price charged at every level; every decision of every card changes one to
  three different characteristics and is worth 25 points in total, or is one side of a rare strong law.
- **Check in Play mode:** the popup shows and charges the new price.

### Step 3 — One warehouse upgrade in Trade ✔

> **Done 2026-12-28.** 769 EditMode tests pass (771, minus the tests of the removed price curve and second way
> to pay, plus the new ones). Checked in Play mode from Bootstrap with real taps: an upgrade from stock, one
> covered with crystals, one with too few crystals, a pair too small, and the level cap; in Ukrainian on 9:16
> and in English on 3:4.
> - **A too small pair is shown in the warehouse popup itself**, under the inactive button, so the player does
>   not have to tap to find out. The price stays visible, to show why.
> - **Older saves can hold a warehouse more than one level ahead of its pair.** It keeps its level and cannot be
>   upgraded until the pair catches up.

- The warehouse popup has one Upgrade button with the price in the paired resource.
- With enough in stock, the confirmation shows the price as today. With too little, it offers to cover exactly
  the missing units with crystals.
- If the paired warehouse is too small to hold the price, the upgrade is refused, with crystals too. The popup
  says which warehouse has to be upgraded first.
- The crystal button, its code, its texts and its two settings are removed, so approving this step approves
  that deletion.
- **Tests:** the price shown is the price charged, with a full, a partly filled and an empty paired warehouse;
  the crystals cover exactly the missing units; no way to get two levels ahead of the pair, with any number of
  crystals; too few crystals change nothing.
- **Check in Play mode:** both confirmations and the "upgrade the other warehouse first" message in both
  languages, and the popup's layout with one button.

### Step 4 — A growing unit price in Economy ✔

> **Done 2026-12-28.** 787 EditMode tests pass (769 + 18 new). Checked in Play mode from Bootstrap with real taps:
> a new game with ×1, ×10, Max and a crystal top-up, and an old save with 581 bakeries.
> - **The coefficient is one number on `EconomyConfig`** (`UnitPriceGrowth`), the same for every business.
> - **The last bakery that can be bought is the 265th**, the last bank the 151st. Nobody will get there: the price
>   ends the purchases much earlier.
> - A content test checks that a dearer business always takes longer to pay back.

- Each unit costs 1.12 times the one before, as a whole number of gold.
- ×10 and Max cost exactly the sum of the units one by one, so no button is a better deal.
- The new production rates.
- A unit that would cost more than the most gold a player can hold cannot be bought; the panel shows
  "Maximum owned", as it already does at the units limit.
- **Tests:** the first units' prices; ×10 and Max against single purchases; Max never leaves enough gold for
  one more; no overflow at any number of units.
- **Check in Play mode:** the panel after each purchase, and a save with hundreds of units.

### Step 5 — Gold for crystals in Economy ✔

> **Done 2026-12-28.** 785 EditMode tests pass (787, minus the 7 cases of the old rate, plus 5 new). Checked in
> Play mode from Bootstrap with real taps, in both languages: a new game and one with ten jewellers, too few
> crystals, and an income that changes while the confirmation is open.
> - **Buying units one by one with crystals could be cheaper than ×10**, because each unit raises the income. Step 6
>   removed ×10.

- The top-up costs hours of income, from the Ledger. The old setting is removed.
- **Tests:** the examples in §2; a new player; a content test that the lowest income used is one bakery's.
- **Check in Play mode:** a top-up early and late in the game; the price shown is the price charged.

### Step 6 — Balance check and documentation ✔

> **Done 2026-12-28.** 761 EditMode tests pass (785, minus the 24 cases of buying several units at once). Checked in
> Play mode from Bootstrap with real taps and a swipe: a purchase on each of the three screens, in both languages.
> - **Economy sells one unit at a time.** The user removed ×10 and Max, because with crystals ten units at once and
>   ten single units had different prices. The simulated player buys at most 5 units in a visit and 14 in a day. What
>   step 4 says about ×10 and Max no longer applies.
> - **The tables in §2 and §3 were worked out again from the game's assets and code.** No balance number changed. One
>   cell in §3 was wrong: a characteristic level on day 14 costs 36 crystals, not 44.
> - **Crystals went furthest in Economy.** Step 7 fixes it.

- The table in §3 is worked out again from the numbers in the game's assets.
- One full pass in Play mode over the three screens, in both languages.
- The module docs, `GDD.md`, `ARCHITECTURE.md` and the roadmap are brought up to date. Pull request and merge.

### Step 7 — An hour of income costs more as the income grows ✔

> **Done 2026-12-28.** 762 EditMode tests pass (761 + 1 new). Checked in Play mode from Bootstrap with real taps, in
> both languages: a bank owning ten jewellers (252), the next one with too few crystals (206), and a tavern owning one
> bakery (28).

- One more number in the Ledger's price of gold, so that crystals go about as far in Economy as in Laws and Trade (§3).
  Early prices stay the same.
- **Tests:** the examples in §2; a day of income costs more at a higher income; the same gold never does.

---

## 6. Risks and what is left for later

- **Existing test saves.** A save with 581 bakeries stays valid, but the next one is out of reach. Such a save
  is no longer useful for judging balance; a new game is.
- **The law refill gets worse with time.** It costs 2 crystals a card at every stage, about 12 points per
  crystal, while a buy-up gives 10 points per crystal at level 1 and 22 at level 10. It can be judged only
  with real cards.
- **Laws and Trade still differ from each other** in how far crystals go: Trade is cheaper early and about twice as dear
  by day 41 (§3). Looked at once cities have costs.
- **One card moves a high-level dial very little.** 25 points are a quarter of level 1 but under 2% of level 10.
  If this feels weak in playtests, a card's points could be multiplied by a number that grows with the
  characteristic's level. Decided after playtests.
- **The growth phase is short compared with the whole game.** At about 5 minutes a visit, day 41 is about 14
  hours of play, and the game should last about 80. Cities have to fill the rest or slow the growth down.
  The first question of the Cities stage.

## 7. Decisions made in this plan

The user accepted these on 2026-12-28:

1. **Trade resources use 0.4, not Clash's 0.7** (§3). Characteristic points keep 0.7.
2. **The warehouse upgrade has one button.** Crystals only cover the missing units of the paired resource,
   and never let a warehouse get more than one level ahead of its pair.
3. **The production rates go down**, as in §3. The coefficient alone does not slow the start.
4. **Every price is rounded up.**
5. **One unit of a business at a time**, no ×10 and no Max.
6. **All numbers are free to change** through simulation and playtests. This stage builds a clear and solid
   base, not perfect values.
