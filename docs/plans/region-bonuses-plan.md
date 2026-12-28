# Region bonuses — implementation plan

**Progress:** accepted by the user on 2026-12-28. Steps 0 of 5 done. Next: step 1.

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

### Step 1 — The mechanism 🟡
`Systems/Bonuses`, the bonus on the two regions, and Cities reporting it. Nothing reads it yet, so the game does not change.
Tests: growing, the jump at 100%, a demolish, several regions, loading; the content tests check that every region has a
bonus with a text.

### Step 2 — More income in Economy 🟡
The bonus acts on production and storages, and the business panel shows it beside the rate. It touches the timing of the
storages, so most tests are here: past hours at the old rate, time away, a demolish with a full storage, saving and loading.

### Step 3 — More received goods in Trade
The extra units in the confirmation, the warehouse warning, the receipt and the flights. Tests: rounding, sharing between
resources, small offers, a full warehouse.

### Step 4 — The bonus on the map
The region's plate shows the bonus now and what 100% would give. A locked region shows what it will bring. After a build
the bonus counts up with the other numbers.

### Step 5 — Balance and documentation
The simulation of the Cities stage, extended with both bonuses, checks the numbers in §5. Then the docs, a full pass, the pull
request and the merge.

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
