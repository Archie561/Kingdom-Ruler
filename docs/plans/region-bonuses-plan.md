# Region bonuses — implementation plan

**Progress:** accepted by the user on 2026-12-28. All five steps are done, 2026-12-29.

> Implements **GDD §9, "Region bonus"**, stage 4 of `docs/plans/roadmap.md`. One step per prompt, and only when the user
> asks for it. A finished step is marked **✔** here with a detailed note, the progress line is updated, and the step is
> committed on the branch `region-bonuses`. The pull request comes after the last step.
>
> Baseline: **897 EditMode tests**, all passing.

---

## 1. Summary

**Goal.** A region's population gives a passive bonus somewhere else in the game. Above all, this stage builds the
**mechanism**: afterwards, a new kind of bonus is one entry in a list, one text, and one place that reads it.

**In scope**
- The shared piece that holds all active bonuses.
- A bonus on each region that grows with its population and jumps at 100%.
- Two kinds: more income in Economy, and more received goods in Trade.
- Showing bonuses where they are earned and where they act.

**Out of scope**
- Every other kind of bonus. The ideas are collected in §7.
- Shop boosters. They will use the same piece in stage 7, and what they add (a bonus that runs out) is built then.
- A screen that lists all bonuses. With two regions the plates are enough.

## 2. How it works

**The size of a bonus** has two parts, both set on the region:

| | Example | When |
|---|---|---|
| **Growing part** | +4% | × the region's population percentage |
| **Perfect part** | +2% | on top, only at 100% |

| Region 1 is | Bonus in this example |
|---|---:|
| Empty | 0% |
| Full of its cheapest cities, 54% | +2.1% |
| Almost perfect, 95% | +3.8% |
| Perfect, 100% | **+6%** |

- **It follows the population at once**, in both directions. A demolish lowers it until the spot is rebuilt.
- **The same kind from several regions adds up**: 2% and 3% are 5%.
- **Calculated in whole hundredths of a percent**, so no rounding error can creep in. Shown with one decimal.
- **Not saved.** It follows from the cities standing, like the population, so retuned numbers reach existing saves and the
  save format does not change.

**Economy: more income.** Every business produces more, and its storage holds more, because a storage is always 24 hours of
production.
- Gold already produced counts at the old rate; the new one applies from the moment the city stands.
- A demolish never takes gold out of a storage. One that is over its new limit waits until the player collects.
- The higher income is also the income by which gold is priced in crystals, as for every other growth.

**Trade: more received goods.** Every accepted offer brings extra units on top.
- The offers on the list keep their terms. The bonus is added when an offer is accepted, at its size at that moment.
- It is worked out on the offer's whole received amount and then shared between the resources. Per resource, a small
  bonus would round to nothing early on: a line of 22 units with +2% is less than half a unit.
- The extra units are part of what is received: they appear in the confirmation, count for the warning about a full
  warehouse, and fly to the tiles.

## 3. Structure

Economy and Trade cannot ask Cities, because modules never call each other. So the active bonuses get a home of their own in
`Systems/`, as `ARCHITECTURE.md` and the notes on Economy's rate already expect.

```
Systems/Bonuses/               NEW 🟡
  BonusType                    the kinds: Economy income, Trade received
  ActiveBonuses                what is active now, by source and kind; the sum of one kind; tells when it changes
Modules/Cities/
  Data/RegionDefinition        + the kind, the growing part and the perfect part
  Model/RegionBonus            NEW: the size of a bonus for a population percentage; pure
  Model/CitiesManager          reports each region's bonus after a build, a demolish and a load
Modules/Economy/               the income bonus in BusinessProduction, the one place a rate is worked out
Modules/Trade/                 the extra units when an offer is evaluated and accepted
```

- **`ActiveBonuses` knows no region and no city**, only a source's id and its bonuses. A Shop booster can be a source too.
- **Economy keeps the bonus it is producing with.** When it hears of a change, it first settles its storages at the old
  one and then takes the new one. So the order of events can never credit past hours at a wrong rate.
- **On load, Cities comes before Economy and Trade already**, so time away is counted with the right bonus.

**Adding a kind of bonus later** takes: a `BonusType`, a text in both languages, and the place that reads it. Then any region
can have it, with no further code.

## 4. Steps

Every step ends with the project compiling without new warnings and all EditMode tests passing. Steps with something on
screen are also checked in Play mode, in both languages and in the five shapes of `CLAUDE.md` §8. Each step corrects the doc
lines it makes outdated. 🟡 marks what approving the step also approves.

### Step 1 — The mechanism 🟡 ✔
`Systems/Bonuses`, the bonus on the two regions, and Cities reporting it. Nothing reads it yet, so the game does not change.
Tests: growing, the jump at 100%, a demolish, several regions, loading; the content tests check that every region has a
bonus with a text.

> **Done 2026-12-29.** 917 EditMode tests pass (897 + 20 new). Nothing reads the bonuses yet, so the game plays as before.
>
> **What was built**
> - **`ActiveBonuses`** in `Systems/Bonuses/` holds what is active now. `Set` reports what one source grants of one kind,
>   `TotalOf` adds up a kind, and `Changed` tells which kind has a new total. Sizes are whole hundredths of a percent.
> - **`BonusType`**: Economy income and Trade received, with fixed numbers, because the region assets store them.
> - **`BonusText`** derives the key of a kind's name. The names are in `SharedTable`: "Economy income" (Дохід економіки)
>   and "Goods from trade" (Товари від торгівлі).
> - **`RegionDefinition`** has the kind, the growing part and the perfect part, filled in with the numbers of §5.
> - **`RegionBonus.At`** works out the size at a percentage.
> - **`CitiesManager`** reports every region after a build, after a demolish and after loading.
>
> **Rules it keeps**
> - Cities reports last, when the city stands and the next region is open, so nobody hears of a half-built kingdom.
> - A change is announced once, with the new total already in place, and not at all when the value is the same. Economy
>   therefore has to keep the total it is producing with, as §3 says.
> - A new game needs no call: no city stands, and every total starts at 0. With no regions in the game nothing is reported.
> - On load, Cities comes before Economy. The reason is now written in `GameStateCoordinator`.
>
> **Checked in Play mode** on the player's save, through the running game's own objects: Green Valleys at 10% gives 0.40%.
> A second city brought it to 20% and 0.80%, its demolish back to 0.40%, each announced once. A refused build announced
> nothing, and the gold per hour stayed the same.
>
> **Different from the plan:** `BonusText` is an extra small class. Economy, Trade and Cities will all name a bonus, and
> the key needs one place.

### Step 2 — More income in Economy 🟡 ✔
The bonus acts on production and storages, and the business panel shows it beside the rate. It touches the timing of the
storages, so most tests are here: past hours at the old rate, time away, a demolish with a full storage, saving and loading.

> **Done 2026-12-29.** 935 EditMode tests pass (917 + 18 new).
>
> **What was built**
> - **The rate**: `BusinessProduction.GoldPerHour` applies the bonus to all units of a type together and rounds down. The
>   storage stays exactly 24 hours of that rate.
> - **The timing**: each `BusinessHolding` keeps the bonus it is producing with. When `EconomyManager` hears of a change, every
>   storage settles with the old one and then takes the new one.
> - **The income** reported to the Ledger has the bonus in it, so the header shows it and gold is priced by it.
> - **The panel** shows the bonus beside the rate: "+742 per hour (+6% bonus)". Without a bonus, or with no units, the line
>   is as before. `BonusText.Amount` writes the percentage, for the next steps too.
>
> **Rules it keeps**
> - A demolish takes no gold. A storage over its new limit shows "17.8K / 17.3K", counts as full and waits for a collect.
> - A storage that was full gets nothing for that time when the bonus grows. It goes on filling from that moment.
>
> **Different from the plan:** loading a save used to cut every storage down to its size, which would have taken the gold of
> an over-full one. Now only the most gold a player can hold limits it, as for the balance. The save format is the same.
>
> **Checked in Play mode**, on a test copy of the player's save with Green Valleys at 100%:
> - Ten hours away gave a tavern row 10 × 3,498 gold, the rate with +6%.
> - Demolishing Sunspire brought the region to 78% and the bonus to 3.12%. A full bakery kept 17,808 gold over a limit of
>   17,304, also after a restart, and a collect paid out all of it. Building Appleford raised the bonus to 3.52%.
> - The panel in all five shapes, and in both languages on a phone: nothing cut off.
>
> **Seen on the way:** the first percents are hardly visible. One bakery makes 35 gold an hour, and +0.4% of that is less than
> one gold, so its rate stays 35 while the panel already names the bonus.

### Step 3 — More received goods in Trade ✔
The extra units in the confirmation, the warehouse warning, the receipt and the flights. Tests: rounding, sharing between
resources, small offers, a full warehouse.

> **Done 2026-12-29.** 950 EditMode tests pass (935 + 15 new).
>
> **What was built**
> - **`TradeBonus.Apply`** works out the extra units on the whole offer, halves up, and shares them in proportion.
> - **`TradeManager.ReceivedFrom`** is what an offer brings right now, with the bonus. The confirmation, the warning about a full
>   warehouse and the accept all use it, so they always agree.
> - **The confirmation** shows the full amounts, and under them the part from the bonus: "With bonus: +12 (+3%)". The line is
>   hidden when the bonus adds no unit to that offer.
>
> **Rules it keeps**
> - The offers on the list and in the save never change. The bonus counts at its size at the moment of the accept.
> - Extra units need room like all others: they are warned of, lost, listed in the receipt and flown to the tiles the same way.
>
> **Different from Economy:** the rate there is rounded down, the units here to the nearest one. An early offer moves 40 to 60
> units, and rounding down would give nothing at all for a long time.
>
> **Checked in Play mode** with real taps, on a test copy of the player's save with Snowy Mountains at 100%:
> - 300 Clay and 100 Metal became 309 and 103 in the confirmation, the warehouses, the receipt and the flights.
> - The largest offers there can be, 45,666 of three resources, with two full warehouses: what was warned of was lost.
> - An offer of 16 units showed no bonus.
> - The confirmation in all five shapes, and in both languages on a phone: nothing cut off.
>
> **Seen on the way:** with +3%, an offer needs at least 17 units to get one more, and with +1% at least 50.

### Step 4 — The bonus on the map ✔
The region's plate shows the bonus now and what 100% would give. A locked region shows what it will bring. After a build
the bonus counts up with the other numbers.

> **Done 2026-12-29.** 952 EditMode tests pass (950 + 2 new).
>
> **What was built**
> - **A line on the region's plate**, under the goal: "Economy income: +0.4% (at 100%: +6%)". A perfect region shows only what
>   it grants, "Economy income: +6%", and a locked one what it will bring, "Goods from trade: up to +3%".
> - **`CitiesPresenter.RegionBonusText`** words it for any percentage. The screen asks with the percentage it is drawing, so the
>   bonus needs no animation of its own: it counts with the population and jumps at 100.
> - **The plate is a little taller** (220 instead of 206) with tighter rows, because the goal fills its whole width. Building
>   spots may therefore be at most 460 below the middle of the art, not 480. Both regions already were.
>
> **Checked in Play mode**
> - The player's own save, with an open and a locked region, in four shapes and both languages, and the notch in Ukrainian:
>   nothing cut off, and no spot under the plate.
> - The last expensive city: 78% and +3.1% counted up to 99% and +3.9%, then 100% and +6%. A demolish counted it back.
> - Swiping away in the middle of a count shows the other region's own bonus, and coming back shows the exact number. What the
>   plate shows is what is active.

### Step 5 — Balance and documentation ✔
The simulation of the Cities stage, extended with both bonuses, checks the numbers in §5. Then the docs, a full pass, the pull
request and the merge.

> **Done 2026-12-29.** 952 EditMode tests pass, with no new ones. **The numbers in §5 stay**, and no code changed.
>
> **The simulation** now has both bonuses, read from the assets, and a player who also accepts every offer worth taking. It
> compares 160 different players with and without the bonuses, each with own visiting hours and habits. One player alone
> proves nothing: buying a single large business one visit earlier shifts everything after it.
>
> | Reached on day, region 1 finished first | Goal | No bonus | As built | Three times as much |
> |---|---|---:|---:|---:|
> | First city | 1 | 1.6 | 1.6 | 1.6 |
> | Region 2 opens | about 5 | 5.4 | 5.4 | 5.3 |
> | Region 1 at 100% | 7–10 | 9.6 | 9.5 | 9.4 |
> | Region 2 at 100% | — | 19.7 | 18.8 | 17.6 |
>
> **What it shows**
> - **The pace hardly changes**: everything after region 1 comes about 5% sooner.
> - **A perfect region 1 pays off.** Its expensive cities cost 1.84 million gold, and the extra income against a region full
>   of cheap ones brings that back about 3.5 days later. After 60 days that player has earned 19% more gold.
> - **An income bonus multiplies itself**, because players reinvest the extra gold. +6% leads to 35% more income on day 20 and
>   28% on day 60. Three times the bonuses would be +125% on day 20. So five regions with +6% income each, as in §5, would be
>   far too much. All income bonuses of the finished game together need a limit (`GDD.md` §16).
> - **The Trade bonus is weak in these two regions.** It makes Trade grow almost 5% faster, but reaches +3% only around day
>   19, when gold and not resources holds the player back. It pays off in later regions, and can be judged only then.
> - **On the first days the bonus is almost nothing**: about 20 gold an hour on day 3, 280 on day 5, 13,000 on day 10.
>
> **The full pass**
> - A new game: "+0%" at the start, a first city built with real taps, "+0.4%" and the income in the header with it, and all of
>   it there after a restart.
> - All four screens in five shapes and both languages: 2,310 texts, none cut off or missing.
> - Still open: a real phone.

## 5. Numbers to start with

Placeholders, checked in step 5:

| Region | Bonus | Growing | Perfect | Together |
|---|---|---:|---:|---:|
| Green Valleys | Economy income | +4% | +2% | +6% |
| Snowy Mountains | Trade received | +2% | +1% | +3% |

**Why Trade gets half.** The same percentage is worth more there. Extra units also turn even offers into good ones, so more
of the list is worth accepting. For a player who looks at four lists a day:

| Received goods | Offers of 10 worth taking | All Trade growth |
|---:|---:|---:|
| no bonus | 5.3 | — |
| +2% | 6.1 | +3.4% |
| +3% | 6.6 | +5.3% |
| +10% | 7.5 | +20.1% |

So +3% in Trade is about as strong as +5 to 6% in Economy.

**Whether it motivates.** The five expensive cities of region 1 cost 1.84 million gold. With +4% and +2%, the extra income
compared with the cheap cities pays that back in about 5 days, with +2% and +1% in about 8. An old region stays worth
finishing, because income keeps growing and the bonus with it. Rough numbers: resources, levels and the growth that the
extra gold buys are not in them.

**With many regions the bonuses add up.** If five regions gave +6% income each, that would be +30%. The finished game needs
this in its balance pass.

## 6. Decided by the user

On 2026-12-28:
1. **The numbers in §5 are good for this stage**: Economy +4% and +2%, Trade +2% and +1%. They are adjusted later if needed.
2. **A locked region shows its bonus under the fog.** It is one more reason to get there.
3. **The first region gives Economy income, the second one Trade.** At the time of the first region offers are so small that
   a Trade bonus would round to a unit or nothing.
4. **A perfect region gets the extra part on top** (GDD §9), and the mechanism has to be general: more kinds of bonus follow.

## 7. Ideas for later bonuses

From the user, on 2026-12-28. None of them is built in this stage:

| Idea | Where it would act | To think about |
|---|---|---|
| A higher chance of good offers | Trade, when a list is made | acts only on the next list, not on the one shown |
| More frequent positive occurrences | Random Occurrences | needs that module first (stage 5) |
| Cheaper businesses | Economy, the unit price | speeds up the pace directly, so it needs a small number |
| A bonus to characteristics | Laws, the points of a decision | points are whole numbers and small: +5% of 25 is one point |

## 8. Risks

- **Storage timing** is the one delicate part: a mistake there gives or takes gold for hours the player was away. That is why
  it has a step of its own.
- **Small numbers early on.** With the first city standing, the bonus is a fraction of a percent. The plate has to make it
  clear that it grows.
