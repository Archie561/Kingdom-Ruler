# Game Design Document — Kingdom Ruler (working title)

> **Status:** v1.0 draft. This is the source of truth for what the finished game does.
> Any code that implements a mechanic differently from this document is a bug, unless this
> document is updated first. Sections marked **[ASSUMED — CONFIRM]** are defaults chosen to
> unblock development; revise the numbers freely, the *shape* of the system is the part
> that matters most.
>
> **Every number in this document is a placeholder until its mechanic is designed in detail.**
> Thresholds, rates, intervals and percentages written here — including ones not marked
> **[ASSUMED — CONFIRM]** — record the intended order of magnitude, not a tuned value. The real
> values are worked out when the mechanic is planned and balanced, and written back here then.

---

## 1. One-liner

A cozy, portrait-mode, pixel-art kingdom management sim for mobile. You rule by passing or
rejecting laws, trading with neighboring kingdoms, building an economy, and spending all of
it to expand your kingdom on a region map. ~80 hours to fully complete.

## 2. Pillars

1. **Cozy, not punishing.** No fail states, no timers that punish the player for closing the
   app, no aggressive monetization pressure. Idle systems should feel generous while the app
   is closed and satisfying when reopened.
2. **Every screen is a resource valve.** Laws, Trade, Economy each produce or consume one
   piece of the puzzle; the Map is where it all gets spent. The player should always be able
   to answer "why am I doing this mechanic right now" with "to afford the next city."
3. **Crisp, tactile feedback.** Every player action gets a visual + audio + haptic response.
   Nothing feels like it happened only because a number changed in a corner.
4. **Simple algorithms, not simulations.** Trade offers, random occurrences, and pricing use readable
   weighted-random and curve formulas — not emergent systems that are hard to balance or
   explain.

## 3. Platform & technical targets

- **Orientation:** Portrait only.
- **Screen shapes:** every screen works on **phones** (16:9 to 21:9 and taller), **tablets** (3:4) and
  **open foldables** (about 5:6). There is one layout for all of them. It is designed for a 16:9 phone; a taller
  phone shows more height, and a tablet or a foldable shows the whole phone layout a little smaller, with more
  width. Nothing is ever cut off, and there are no separate tablet layouts. See `ARCHITECTURE.md` §4.8.
- **Safe area** must be respected for notches and gesture bars. Concretely: a screen's
  **background is full-bleed** and its **UI is inset**, never both the same. Screen UI is also
  inset above the bottom nav bar. See `ARCHITECTURE.md` §4.6 for the structure every screen
  follows.
- **Art style:** Pixel art, cozy medieval-fantasy. Recommend a fixed base resolution (e.g.
  a 1x pixel grid at a defined PPU) with pixel-perfect camera — see `ARCHITECTURE.md`.
- **Performance budget:** Mid-tier phones from the last ~4 years, 60fps target, low battery
  draw (this is a game people leave installed and check a few times a day, not a
  twitch-reflex game — there is no excuse for it draining a battery).
- **Feel requirements (non-negotiable, apply everywhere):**
  - Animation on every state change (card swipe, number tick-up, screen transition).
  - Sound effect on every confirmed player action and every notable passive moment
    (level-up, business full, occurrence arrived). Background music plays under it; both
    have their own volume in Settings (§14).
  - Haptic feedback (light impact) on swipe-decision, purchase confirmation, and
    level-up; do not overuse haptics elsewhere or it becomes noise.

## 4. Core loop

**Session loop (2–5 minutes, several times a day):**
Open app → open the waiting random occurrence → collect gold from ready businesses → review
any waiting law cards → check trade offers, take good ones → see if a city is now
affordable → build it if so → close app, resources keep regenerating.

**Meta loop (weeks):** Characteristics slowly rise (gated by law decisions), trade resources
accumulate (gated by warehouse size and offer luck), gold accumulates (gated by how many
businesses the player owns), all three gate city building. Building cities raises a region's
population, which unlocks the next region and scales that region's passive bonus; building
the region's expensive cities is what takes its bonus all the way to 100%. Every city built
also earns kingdom XP toward a level with no cap.

## 5. Currencies & resources glossary

| Resource | Type | Source | Sink |
|---|---|---|---|
| **Crystals** | Premium (real-money eventually, see §12) | Shop (mock IAP for now), ads. **Never** from occurrences (§10). | Law refill, characteristic level buy-up (§6), instant trade refresh, covering a shortage in a warehouse upgrade (§7), covering a gold shortfall when buying a business (§8), covering whatever is missing when building a city: gold, trade resources or characteristic levels (§9) |
| **Gold** | Soft | Businesses (Economy screen), collected by hand; a new game starts with the cheapest business's price; crystals covering a shortfall (§8, §9); positive occurrences (§10) | Business purchases, city building, negative occurrences and decision options (§10) |
| **Characteristics (×6):** Medicine, Education, Army, Science, Infrastructure, Welfare | Soft, leveled stat | Law decisions, occurrences | City building requirements (never spent down, only gate checks); occurrences can reduce progress within a level |
| **Trade resources (×6):** Stone, Wood, Metal, Minerals, Leather, Clay | Soft, stored in whole units up to a warehouse capacity | Passive regen, trade offers, positive occurrences | Trade offers, warehouse upgrades (cross-resource cost), city building, negative occurrences and decision options |
| **Kingdom XP / level** | Progression stat, never spent | Every city built, rebuilds included (§9) | None. The level has no cap |
| **Region population** | Per-region stat, never spent | The cities currently standing in the region (§9) | Demolishing a city removes its population |

## 6. Mechanic 1 — Law Enactment

**Screen:** Law tab. Shows the current law card (Tinder-style swipe: right = accept,
left = reject) plus a compact readout of all 6 characteristic dials/levels. Tapping anywhere on that
readout opens the **characteristics popup**: all six characteristics as large rows, each with its
level, its points as *current / needed for the next level*, and a buy-up button with its price.

- Player holds up to **8 law cards** at once. A card is **short flavor text and nothing else** —
  no readout of which characteristics it affects, and no numbers.
- **The player is not told what a law does before deciding.** Reading the writing and inferring
  the likely consequence *is* the mechanic; a printed summary would reduce every swipe to
  arithmetic. The player learns the actual outcome only once the law is enacted, from the
  characteristic bars moving.
  - This means **card copy carries the whole gameplay signal.** A law whose text gives no hint
    of its domain is a bad card, not a hard one. Writing it is a design task, not flavor.
  - **After** the decision, never before, each characteristic that changed shows it at its dial (§13):
    icons fly there from the card with the points gained, or drop from it with the points lost. The numbers
    are shown because the dials alone do not tell by how much a characteristic changed. A loss is what was
    really lost: progress stops at 0, and nothing drops when there was nothing to lose.
- **Draw order:** cards are drawn at random from the full card pool, with no repeats until
  every card has appeared once (a "shuffle bag") — then the pool reshuffles and the cycle
  continues. Plain sequential or fixed-order cycling is explicitly not the intended feel.
- Accepting or rejecting a law both apply *some* effect (this is the point — every law
  matters, there's no "safe" choice) to 1–3 of the 6 characteristics. One decision can raise some and
  lower others.
- **Every decision is worth the same in total: 25 points**, losses included **[ASSUMED — CONFIRM]**. So
  neither side of a card is simply better; they differ in *which* characteristics move. A player who
  reads well can steer toward the characteristic the next city needs.

  | Characteristics | Points, for example |
  |---|---|
  | 1 | +25 |
  | 2 | +15 +10, or +35 −10 |
  | 3 | +15 +5 +5, or +30 +10 −15 |

  About half of the decisions include a loss. The total is chosen so that Laws grows at the pace of Trade
  and Economy (`docs/plans/crystal-prices-plan.md` §3).
- **Rare strong laws test whether the player is reading.** One decision clearly helps, about +100, and the
  other clearly hurts, about −75 **[ASSUMED — CONFIRM]**. About one card in twenty is like this. Nothing on
  the card says so except its text, which has to make the right answer clear to a player who reads it.
- Characteristics level up via an accumulating point total. **Points are always whole numbers** —
  card effects, the total and each level's requirement. **Level floor is permanent** —
  once a characteristic reaches level *N*, no card can ever push it back below *N*'s
  threshold, only slow further gain or reduce progress *within* the current level.
- **Points required to reach level *N* is a formula, not a lookup table:**
  `required(N) = round(base × growth^(N-1) / roundTo) × roundTo`, with
  **[ASSUMED — CONFIRM]** `base = 100`, `growth = 1.35`, `roundTo = 10`. The three coefficients are
  constants in the Ledger's own code (`CharacteristicLevelingCurve`), so retuning the curve is a code
  change — a deliberate trade for having the rule live with the only thing that applies it. There is
  deliberately **no** per-level value array or `AnimationCurve` — a formula keeps every level
  defined, including ones no designer has reached yet. Per-characteristic coefficient overrides can
  be layered on later if the curve needs to differ per stat.
- **The curve is owned by the Ledger, not by Laws.** Every mechanic that awards characteristic
  points (Laws today, Random Occurrences per §10) must level a given characteristic at the same
  rate — see `ARCHITECTURE.md` §4.3.
- **Crystal buy-up:** player may spend crystals to instantly fill the remaining points needed
  for the next level. The price follows the rules in §12: a whole level 1 costs 10 crystals, a whole
  level 10 costs 67.
  - Every buy-up is confirmed first. The confirmation shows the price; if the player cannot
    afford it, it says so and the confirm button stays inactive. Confirming closes only the
    confirmation — the characteristics popup stays open at the new level.
- **Replenishment:** when a card is resolved, a new one begins queuing, taking **2 minutes**
  per card (this timer runs in real time, including while the app is closed — see offline
  accrual note in `ARCHITECTURE.md`). If all 8 slots are empty and none are queued, show a
  friendly "the council is preparing new decrees" waiting state instead of an empty card.
- **Instant refill:** if below the 8-card cap, player may spend **2 crystals per missing
  card** to refill to the cap immediately.

## 7. Mechanic 2 — Trading

**Screen:** Trade tab. Six **warehouse tiles** at the top, always visible, and below them the
**offer list**, which fills the rest of the screen down to the nav bar and scrolls.

- **The tiles.** Each tile shows one resource: its icon, its name, its warehouse level, and the
  stock as *amount / capacity* with a fill bar. They stay on screen because the player judges
  every offer against these numbers — they must never be one tap away. The six sit in a 3×2
  grid whose columns are the upgrade pairs (Stone over Wood, Metal over Minerals, Leather over
  Clay), so the paired upgrade below reads at a glance.
- **The warehouse popup.** Tapping anywhere on a tile opens that resource's own popup: its level,
  stock / capacity, how regeneration is going (progress toward the next unit, the rate per hour,
  and how long until the warehouse is full), and the upgrade with its price. It
  stays open after an upgrade and redraws at the new level.
- **The offer list's header** holds the countdown to the next refresh and the instant-refresh
  button.

The rules:

- **Whole numbers throughout.** Stock, capacity, offer amounts and every price are whole units.
- 6 resources, each with its own warehouse **capacity**. Resources **regenerate passively, one
  whole unit at a time**, at a rate that fills an *empty* warehouse to 100% in **24 hours**,
  scaled to that warehouse's current capacity (bigger warehouse = more resource per hour, same
  fill *time*). Regenerated units go straight into the warehouse — there is nothing to collect,
  which keeps Trade distinct from Economy's manual collection (§8). A full warehouse stops
  regenerating until something is spent.
- **Warehouse upgrade.** One button. It costs the *paired* resource: **80% of the current capacity of
  the warehouse being upgraded**, rounded up to a whole unit, paid from the paired resource's
  **stored amount**. **[ASSUMED — CONFIRM pairing]:** Stone↔Wood, Metal↔Minerals, Leather↔Clay.
  - Upgrading a 2,000-unit Wood warehouse therefore costs 1,600 Stone. (Pricing it off a stored amount
    instead would make it cheapest exactly when the player has least.)
  - **Not enough of the paired resource → cover it with crystals**, as with gold in Economy (§8): the
    confirmation offers to cover exactly the missing units (§12). It spends the crystals and the stock
    the player has, in one step.
  - **A pair grows in step, and crystals cannot change that.** The whole price must fit into the paired
    warehouse: Stone's capacity must be at least 80% of Wood's. With capacity growing ×1.5 a level, a
    warehouse can be at most **one level ahead of its pair**. If the paired warehouse is too small, the
    popup says that it has to be upgraded first, and offers nothing for crystals. This stops the player
    from growing a single resource, and keeps the amounts in trade offers easy to balance.
  - Each subsequent upgrade costs more than the last. Capacity is a **formula**, not a per-level table:
    `capacity(L) = round(base × growth^L / roundTo) × roundTo`, coefficients on `TradeConfig`, and
    the price follows from it.
    Same style as §6 and for the same reason §6 gives — a formula keeps every level defined,
    including ones no designer has reached. Per-resource coefficient overrides can be layered on
    later if a resource needs to differ.
  - Levels are shown counting from 1: a fresh warehouse is level 1. `L` in the formulas above
    counts upgrades, so it is one less than the level shown.
  - Upgrade levels are capped at **20**, as the player sees them — 19 upgrades
    (`TradeConfig.MaxWarehouseLevel`, which may be raised later). A warehouse at the cap shows
    *Fully upgraded*. A saved level above the cap is clamped to it on load.
- **Every purchase is confirmed** — accepting an offer, the instant refresh and the upgrade.
  The confirmation shows the price; if the player cannot pay, it says so and its confirm button
  stays inactive. Confirming closes only the confirmation; a popup underneath (the warehouse
  popup) stays open and redraws.
- **Trade offer list:** 10 offers at a time, refresh **every 20 minutes**, or instantly for
  crystals. Refreshing discards all unused offers.
- **Offer generation ratio (of the 10 offers):**
  - 30% profitable (player receives more total units than they give — 110–140% of what they give)
  - 45% neutral (roughly even — 95–105%) **[ASSUMED — CONFIRM exact split; brief said 40–50%]**
  - 25% unprofitable (player gives more than they receive — 60–90%)
  - All 6 resources are valued identically (1 unit = 1 unit) for this calculation.
  - **These are long-run averages, not a per-batch guarantee.** 45% of 10 is 4.5, so no integer
    split of a single batch reaches it. Each batch takes the floor (3 profitable / 4 neutral /
    2 unprofitable) and awards the two spare slots by weighted chance, so the expectation is
    exactly 30/45/25 and any one list is 3/5/2 or 3/4/3.
- **Offer size scales with warehouse capacity** **[ASSUMED — CONFIRM share = 20%]**. An offer
  moves a share of the warehouses it trades with, measured on the smaller side:
  `give total = max(10, round(0.20 × min(Σ give-side capacities, Σ receive-side capacities)))`, and
  the receive total is the give total times the offer's profitability multiplier. Each side is
  split across its resources in proportion to their capacities, with ±25% variation, every amount
  a whole number of at least 1. Capacity rather than stock, so an offer does not shrink right
  after the player trades stock away; the smaller side, so no amount ever exceeds about half of
  its own warehouse — an offer never asks for more than a warehouse holds, and only overflows a
  warehouse that is already about half full. Upgrading a warehouse makes every later offer that
  touches it bigger; offers already on the list keep their terms. The share is
  `TradeConfig.OfferCapacityShare`.
- Each offer gives 2–3 resource types and asks for 2–3 different types; **give and receive
  sets never overlap** within one offer.
- **Tapping an offer always opens its confirmation.** The row in the list shows only what is
  given and what is received; it is never disabled or marked. In the confirmation, a resource
  the player cannot pay is named with its shortfall and Accept is disabled; a received resource
  that will not fit is named with how many units will be lost, and Accept stays enabled. All
  applicable messages are listed at once, not just the first: an offer moves 2–3 types each way
  and several can be short together.
- **A full warehouse warns; it does not refuse.** The trade is refused **only** when the give
  side cannot be paid; the player may accept an overflowing offer and forfeit the excess. After
  an accept, a short receipt on the Trade screen lists what was received and, separately, what
  was lost to a full warehouse — so the loss is always visible: a choice, never a silent
  deletion.
- **The trade bonus** (§9) adds extra units to every accepted offer. The offers on the list keep their terms, and the
  bonus counts at its size at the moment of the accept. It is worked out on everything the offer brings together, rounded to
  a whole unit, and shared between the resources. The confirmation shows what the player gets and how much of it comes from
  the bonus. The extra units need room in the warehouse like all others.
- **The current offers and the refresh deadline are saved.** Relaunching the app cannot reroll
  the list, which would otherwise be a free substitute for the crystal-priced instant refresh.

## 8. Mechanic 3 — Economy

**Screen:** Economy tab: the list of business types. The player's total gold is in the resource
header (§13).

**Businesses** are gold-only and gold-themed (e.g. bakery, tavern, tailor, market, jeweller,
bank — names and the content list grow during production). They produce gold and nothing else;
trade resources come only from Trade (§7).

The rules:

- **Whole gold throughout.** Production, storage, prices and the balance are whole coins.
- **Every business type is available from the start.** Nothing is locked; the expensive ones
  are simply out of reach early on.
- **Each type has a base rate and a price for its first unit**, authored on the business. Every unit
  of a type produces the same base rate, so *n* units produce *n* × the rate. **Each further unit of
  the same type costs more than the last:** `price × 1.12^owned` **[ASSUMED — CONFIRM]**, one
  coefficient for all types. Dearer types take longer to pay back, from about 3 hours for the first
  bakery to about a day for the first bank, so that Economy grows at the pace of Trade and Laws
  (`docs/plans/crystal-prices-plan.md` §3).
- **One storage per business type.** Gold accumulates in the type's own storage, not in the
  balance. Its capacity is **24 hours of that type's total production**, so 10 taverns earn ten
  times as much per hour and store ten times as much as one. A full storage stops filling until
  it is collected. Storages keep filling while the app is closed.
- **Buying another unit** raises the type's rate and storage capacity at once; gold already
  accumulating is kept, and the partial coin in progress carries over.
- **The income bonus** (§9) raises the rate of every business, and the storages with it. Gold already produced counts at
  the old rate. When the bonus falls, no gold is lost: a storage that holds more than its new limit waits, full, until it
  is collected.
- **Collecting** empties one type's storage into the player's gold balance. It is per business
  type — there is no "collect all" — and it is offered in two places: a **Collect** button on the
  business's row, shown while its storage holds gold, so a quick session needs no panel; and the
  same button in the business panel.
- **A new game starts with exactly the price of the cheapest business**, so the first purchase
  is the player's first action here. (A tutorial can explain it later; ads and real-money gold
  are later still.)
- **The business panel.** Tapping a business opens its panel: artwork, flavor text, the number
  owned, the production per hour with the income bonus beside it, the storage fill with **Collect** (active when it holds gold), and
  **Buy** with the price of the next unit. It stays open across purchases and collections and redraws.
- **One unit at a time.** There is no ×10 and no Max. Every unit raises the income that sets the crystal
  price (§12), so a bundle would cost a different number of crystals than the same units one by one. The
  growing price keeps the taps few: fewer than ten purchases in a visit.
- **Gold purchases are not confirmed.** Buying units is the core loop and frequent, so it
  happens on the tap, with sound, animation and a haptic. Crystal purchases are always confirmed.
- **Not enough gold → cover it with crystals.** If the player cannot afford the next unit, a popup
  offers to cover exactly the missing gold with crystals. The price is in **hours of the player's own
  income** (§12): 1,000 gold is a lot early on and pocket change later. City building (§9) uses the same price. Confirming spends the crystals, adds exactly the
  missing gold and completes the purchase in one step. With too few crystals it says so and Confirm stays inactive,
  like every crystal confirmation.
- **Big numbers are abbreviated** for display (1.2K, 3.4M, …, localized), and every amount has a
  hard ceiling far beyond play — the gold balance, units owned per type — so nothing can overflow.
- **A storage filling up** plays the "business full" sound (§3) when the Economy screen is open.

**Ideas kept for later, not v1:**
- Bonuses at ownership milestones (e.g. ×2 output at 10, 25, 50).
- "Collect all".
- Unlocking businesses through progression (kingdom level, cities bought).
- Random Occurrences that act on one business or its storage ("a fire empties the tavern"). In v1
  occurrences touch only the overall gold balance (§10).
- A badge on the Economy tab counting businesses ready to collect (`ARCHITECTURE.md` §4.6 names
  this as the trigger for a Navigation presenter).
- Shop boosters (§11) that raise production. They will use the same mechanism as the region bonuses
  (`ARCHITECTURE.md` §4.9).

## 9. Mechanic 4 — Cities (the spine of progression)

**Screen:** Kingdom tab, the **home screen**. The region map fills the screen; over it sit the
kingdom level with its XP bar, the total kingdom population, the Random Occurrences button
(§10) and the Settings button (§14). The map is the screen itself: no button is needed to
reach it, and it opens on the furthest region the player has unlocked.

The word is **region**, in code, docs and game text alike. It is not "zone".

### The map and its regions

- The map is a vertical sequence of **regions**, each with its own setting (green valleys,
  snowy mountains, seas and islands, forests… — final list TBD in the content pass). A region is
  **one continuous background** with **5–7 building spots** painted into it.
- **Moving between regions:** swipe up for the next region and down for the previous one. One swipe moves one
  region, never more, and the map follows the finger, so the neighbouring region comes into view during the
  swipe. A long drag or a quick flick changes the region; anything less springs back. At the first and the last
  region the map gives a little and springs back too. A region change has a sound and no haptic.
- **Only the player moves the map.** Coming back to the tab shows the region they left, and a region that unlocks
  waits for their swipe. A new launch shows the furthest region unlocked.
- **A column of dots** at the right edge, one per region, shows where on the map the player is.
- **Locked regions are visible but fogged**, showing what unlocks them ("Reach 50% population
  in Green Valleys"). All of them can be visited, not only the next one, and each names the region right before it.
  Their building spots are not marked. Seeing what comes next is part of the motivation.
- **Region header:** each region shows its name, its population as a percentage, and its bonus: what it grants now, and
  what it would grant at 100%. It is a plate at the bottom of the screen, where the map is seen best. It also
  says what the region is heading for: the percentage that opens the next region, marked on its bar, and
  after that 100%. On a locked region it shows the name, a lock, what unlocks it
  and the largest bonus it can bring.
- **Art constraint.** The background is full-bleed and every device crops it differently (§3). It is painted
  **2400 units high and at least 1680 wide**: a phone shows only the middle 1080 of the width, a tablet or an
  open foldable almost all of it. Spots must be painted inside the middle part that every device shows, and
  clear of the screen's own UI and the nav bar.

### Cities and tiers

- **Each region has one shared list of cities**, in **three tiers** (1: cheap, 2: medium,
  3: expensive). Each tier has as many cities as the region has spots, so a region with 5 spots
  has 15 cities, 5 of each tier.
- **Any city on the list can be built on any empty spot** of its region, but **never twice at the
  same time**: a city already standing in the region is not available for another spot.
- A higher tier grants more **population** (to its region) and more **XP** (to the kingdom). These are two
  separate numbers on each city: population leaves with a demolished city, XP never does.
- At most a third of the cities stand at any moment, so some art goes unseen; that is accepted.
- Costs and rewards are **authored per city**, not generated by a formula. City data (name,
  description, illustration, map icon, region, tier, cost, population, XP) is content, so it
  lives in designer-facing data assets (`ARCHITECTURE.md` §7). The overall cost curve across
  all regions is tuned toward the **~80-hour completion target** once enough content exists to
  simulate it.
- **Presentation follows tier:** an expensive city's illustration gets a richer frame and
  styling than a cheap one's, and its map icon is grander.

### Building a city

- **Tap an empty spot** to open the region's city list, cheapest first. Each city shows its picture, tier, cost,
  population and XP. The tier is shown as one to three stars and by the color of the picture's frame. A city that
  stands already stays in the list, dimmed and marked "Built".
- **Cost:**
  1. a minimum **level** in one or more characteristics: a gate check, never spent;
  2. an amount of one or more **trade resources**: spent;
  3. an amount of **gold**: spent.
- **Dearer cities ask for more in total**: more trade resources, higher characteristic levels and more
  gold. All six trade resources are worth the same, and so are all six characteristics, so a city is
  balanced by these totals. How many *kinds* it asks for is a separate choice, made later: the first
  cities ask for one of each, dearer ones may ask for several.
- **Every build is confirmed.** It is rare, large and lasting. A tap on a city in the list opens its window with the
  picture, the description, what it gives and the full cost, and that window is the confirmation: nothing else
  opens after **Build**. Each line of the cost shows a check mark or how much is missing (for a characteristic, the
  level the player has now). Build is off while anything is missing. Closing the window leads back to the list.
- **Anything missing can be bought with crystals**: gold, trade resources and characteristic
  levels. Each missing line of the cost in the city's window has a button with its price.
  - **The same thing costs the same everywhere.** Gold costs what it costs in Economy (§8), and a
    characteristic level what the Laws buy-up charges (§6). All three prices follow the rules in §12.
  - **One type at a time**, each with its own price, so it is always clear what the crystals pay for. Every
    trade resource is its own purchase. All missing levels of a characteristic are one purchase, at the sum
    of the prices Laws would charge for them one by one.
    Stopping halfway loses nothing: whatever was bought stays the player's.
  - **Never more of a trade resource than its warehouse holds.** A city that asks for more waits until the
    player upgrades that warehouse, and crystals do not change that (the same rule as for warehouse
    pairs, §7). Its line then says how much the warehouse holds, and has no price.
  - Each is a crystal purchase, so each is confirmed, and with too few crystals Confirm stays
    inactive.
- On confirm, the chosen city's icon appears on the spot, with the build animation, sound and
  haptic (§3). The region's population and the kingdom's XP rise, and their numbers and bars count up.
- **Tap a built city** to open its info: the illustration, the description, its tier,
  population and XP, and a **Demolish** button.

- **Three moments are celebrated** with a banner over the map and a sound: a new kingdom level (with a haptic, §3), a
  region that opens, and a region that becomes perfect. One city can bring several, and then they follow one another.

### Demolishing

- A built city can be demolished, which frees its spot for **any** available city on the region's
  list, including the same one again.
- Demolishing is **confirmed**, **free** and **instant**, and **refunds nothing**: the player
  already received the city's XP.
- It removes the city's population from the region, so the region's percentage and its bonus
  drop until the spot is rebuilt. The **kingdom XP stays**.
- Swapping cheap cities for expensive ones costs more in total than building expensive ones
  straight away. That is the intended trade-off between rushing ahead and building carefully.

### Region population and unlocking

- Each region has a **population percentage**: the population of the cities standing in it,
  divided by the region's maximum. **100% means every spot holds a tier-3 city**.
  The maximum is derived from the content, never typed in
  separately.
- **The next region unlocks when the current one reaches a population threshold**, roughly
  50% **[ASSUMED — CONFIRM]**. The first region is unlocked from the start.
  - **Guarantee:** filling every spot of a region with its cheapest cities always reaches the
    threshold. Expensive cities are never required to progress, only rewarded. A content test
    enforces this for every region.
  - **Consequence for tuning:** with a 50% threshold, the cheapest fill must be at least half
    the tier-3 fill, so tier-3 cities average at most about twice the cheap ones' population. A
    lower threshold allows a wider spread between tiers. The threshold and the tier values are
    tuned together.
  - **An unlock is permanent.** Demolishing back below the threshold never re-locks a region.
- **Regions earlier in the chain stay buildable** after the next one unlocks, so the player can
  return for a better percentage.

### Region bonus

- Each region grants **one passive bonus** of its own, for example "+3% to Economy income".
  Bonus types per region are designed later (§16).
- **The bonus scales linearly with the region's current population percentage:** at 50%, a
  region whose full bonus is +3% grants +1.5%. It follows the percentage live, so demolishing
  lowers it until the spot is rebuilt.
- **A perfect region gets an extra bonus on top.** At 100% the bonus jumps, for example from +2% to +3%, so that the
  last expensive cities are worth building.
- **The first two kinds** are more income in Economy (§8) and more received goods in Trade (§7). Green Valleys gives +4%
  income as it grows and +2% on top at 100%, Snowy Mountains +2% and +1% received goods **[ASSUMED — CONFIRM]**.
- **An income bonus is worth more than it says**, because the extra gold is reinvested: +6% leads to about 25 to 35% more
  income after some weeks. The regions of the finished game have to share a small total (§16).
- **Ideas for later kinds:** a higher chance of good offers in Trade, more frequent positive occurrences (§10), cheaper
  businesses in Economy, more points for characteristics in Laws.
- **100% earns the region a badge**, a medal on its plate beside the percentage. It is there while the region is
  perfect, so a demolish takes it away until the spot is rebuilt.
- This, together with tier-styled art and larger XP, is what motivates building expensive
  cities: the cheapest fill progresses the game, but only tier 3 completes a region.

### Kingdom level

- **Every city built grants its XP to the kingdom**, including a city rebuilt on a spot after a
  demolish. XP is never lost. Repeated rebuilding is a legitimate way to keep levelling, not an
  exploit.
- XP raises the **kingdom level**, which has **no cap**. Players stay motivated after every
  region is complete, and it leaves room for a possible future leaderboard (§15).
- The level gates **nothing** in v1. It is a number to be proud of, shown on the Kingdom screen.
  *Later:* a random resource box for each level reached.
- Levelling is a formula over XP, like characteristics (§6), so every level is defined however
  high it goes: `required(N) = round(base × growth^(N-1) / roundTo) × roundTo`, with
  **[ASSUMED — CONFIRM]** `base = 100`, `growth = 1.2`, `roundTo = 10`. The kingdom starts at level 1.

### Kingdom population

The **total kingdom population**, the sum of every region's current population, is shown on
the Kingdom screen.

## 10. Mechanic 5 — Random Occurrences

> **Naming.** This mechanic is called *Random Occurrences*, not "Random Events", throughout the
> codebase and these docs. "Event" is reserved for messages on the `Systems/Events` pub/sub
> (`CharacteristicLeveledUpEvent`, `GoldChangedEvent`, …) — see `ARCHITECTURE.md` §4.2 — so the
> mechanic gets a distinct word.

### Delivery

- **One occurrence at a time.** There is no queue. An occurrence waits, however long it takes,
  until the player opens it.
- **The next occurrence comes 5 to 10 minutes after the current one is dealt with**, at a random moment. For news and
  incidents that is when they are opened, for a decision when it is answered. The time runs while the app is closed too
  (`ARCHITECTURE.md` §4.5) and is not shown. An unopened occurrence holds back every later one.
- **A letter on the Kingdom screen** (§9) is there while an occurrence is waiting, and a tap opens it. Every waiting
  occurrence looks the same, so that nobody leaves a bad one unopened.
- **A badge on the Kingdom tab** in the nav bar shows a waiting occurrence while the player is
  on another screen (§13).

### The three types

1. **News.** Interesting or humorous information, with no effect on resources. It adds variety
   and lore. News can be about a specific city and is then offered only while the player owns
   it.
2. **Incident.** Something has already happened, and the player sees the consequence as a
   resource change, good or bad. For example: *"A drought ruined the harvest: −20% of stored
   Wood."*
3. **Decision.** A character describes a problem, and **2–3 options** appear at the bottom. Each
   option shows what it costs before it is chosen. Once one is picked, the character
   immediately reports the consequence, in text and as an actual resource change. The outcome
   of each option is fixed, not rolled, and **paying does not always pay off**. A decision can be put
   aside: the same one waits until it is answered. News and incidents cannot; they are done once opened.

Any type can be tied to a city the player owns, in one of two ways:
- **to one certain city**, and then it is offered only while that city stands;
- **as a template for any city**: a general text with a gap for a name. One of the player's own cities, drawn at random,
  fills it, so that the story happens in their kingdom.

Occurrences are both positive and negative, and **positive ones come clearly more often**. Otherwise players would stop
opening them.

### Effects

- **Effects apply when the player opens the occurrence**, worked out at that moment, so the
  player sees the change happen. For a Decision, they apply when the option is chosen.
- Occurrences touch **only** the gold balance, trade-resource stock and characteristics.
- They **never** touch:
  - crystals (§5);
  - business storages (§8);
  - region population;
  - kingdom XP or level.
- **Every amount is a percentage of a maximum, never a fixed number**, so one occurrence reads
  the same at every stage of the game:

  | Resource | Percentage of |
  |---|---|
  | Trade resource | that resource's warehouse **capacity** |
  | Characteristic | the points **required for its current level** |
  | Gold | the kingdom's total **gold per hour** from businesses (§8), at least one unit of the cheapest one's |

- **An Incident's loss takes at most what is there.** A player with too little simply loses all of
  it; no occurrence is skipped for that reason. A characteristic loss never crosses the permanent level
  floor (§6).
- **A Decision option the player cannot fully pay is shown disabled**, and every Decision has at
  least one option that is always available. Costs are percentages of a *maximum*, not of what the
  player holds, so an option can be out of reach; letting it through for whatever is left would make
  emptying a warehouse first the cheapest way to choose.
- **A gain that does not fit a full warehouse** is lost, and the outcome says how much, the
  same rule as Trade (§7): a loss is always visible.
- Because occurrences reach into other mechanics' state, they go through the shared Ledger,
  never through another module's Manager (`ARCHITECTURE.md` §4.2, §4.3). In particular, an
  occurrence that awards characteristic points levels that characteristic at exactly the same
  rate Laws does: the curve is Ledger-owned (§6).

### Selection

- **v1: weighted random**, with **no repeats until every eligible occurrence has appeared once**,
  the same kind of shuffle bag as the law deck (§6). A repeated joke kills news.
- **Eligibility:** an occurrence tied to a city is offered only while the player owns that city, and a template only
  while they own any.
  There is no "has enough of this resource" check (see Effects), with one exception: **nothing that can take gold is offered
  before the player has an income.** A new game starts with exactly the price of the first business (§8), and without that
  gold there would be no way to earn any.
- **The mix**, of every ten: 4 good incidents, 3 decisions, 2 news, 1 bad incident. Accepted for now, tuned later.

### Making the button worth tapping

Nothing forces the player to open an occurrence, and a cautious player could leave a bad one
unopened forever. Four things make opening it worthwhile:

1. **A tuning rule:** *on average, opening an occurrence is better for the player than leaving
   it.* Losses are real, but more value comes in than goes out. A Decision usually has one
   option that turns out well if the player pays for it.
2. **Characteristic points as rewards.** They are the slowest resource, gated by Laws, so an
   occurrence that grants them is worth chasing.
3. **Awareness:** the badges on the button and on the Kingdom tab.
4. **News about the player's own cities** makes the kingdom feel alive.

*Fallback, only if playtesting shows players avoiding occurrences:* a waiting occurrence
resolves itself when the next would be due. An Incident applies, and a Decision takes a default
option. That needs a "while you were away" report so no loss is silent, so it is not built
speculatively.

### Characters

Decisions are presented by a character. Until the cast is decided, a few placeholders stand in.

### Later

- **v2 (optional): dynamic pacing.** Track the player's progress rate (e.g. population growth
  against an expected curve) and bias the table toward slowdown-flavoured occurrences when the
  player is ahead of pace, boost-flavoured ones when behind. Do not build this until v1 has
  shipped and there is real data on player pacing; building it earlier is guessing at a curve
  nobody has measured.

## 11. Mechanic 6 — Shop

**Screen:** Shop tab. Sells crystals (mock IAP for now, see §12), may sell direct resource
bundles, rewarded-ad placements ("watch an ad for N crystals" / "watch an ad to instantly
finish this timer"), and boosters (content TBD, e.g. temporary production multipliers).

## 12. Monetization posture (current phase)

- **IAP is stubbed.** All crystal purchases in the Shop currently route through a mock
  purchasing service that instantly "succeeds" and credits crystals — see
  `ARCHITECTURE.md` §IAP Abstraction. No store integration, no receipt validation yet.
  This is intentional: build and balance the crystal economy first, wire real payment
  later without touching gameplay code.
- **Save is local-only for now**, by explicit decision — no server-authoritative economy,
  no anti-cheat validation of currency yet. Acceptable while there's no real money in the
  loop. **Revisit this before real IAP ships** — a local save that can be edited to spawn
  crystals is a non-issue today and a real problem the day crystals cost money.
- Crystal *sinks* already defined by the brief: law refill, instant trade refresh, covering a
  shortage in a warehouse upgrade, level buy-up, covering a gold shortfall when buying a business, covering
  missing gold, trade resources or characteristic levels when building a city. Crystal *sources* today: Shop (mock)
  and rewarded ads. Occurrences never grant crystals (§10). Keep sinks and sources
  roughly matched as content grows — this is a balance concern for playtesting, not
  something to solve up front.

### What crystals cost

One set of rules for every screen, owned by the Ledger. Every price is rounded up and is at least 1
crystal. **[ASSUMED — CONFIRM numbers]**

| What | Price in crystals |
|---|---|
| Characteristic points | `10 × (points ÷ 100)^0.7` |
| Trade resources | `5 × (units ÷ 100)^0.4` |
| Gold | `2 × (income ÷ 35)^0.25 × hours^0.7`, where `income` is the player's gold per hour and `hours = missing gold ÷ income` |

- **Bigger amounts cost more, but slower than the amount grows**, so prices rise over the game without
  becoming steep.
- **Gold is priced by time**, because amounts of gold grow far more than anything else. A player with
  almost no income is counted as owning one bakery, which earns 35 an hour.
- **An hour of income costs more as the income grows.** Bought gold buys businesses, which raise the income and
  shorten the next wait. At one price for every hour, crystals would go several times further in Economy than
  in Laws or Trade.
- **The same thing must cost the same everywhere.** For gold this is not true yet, see §16.
- **Prices never depend on the kingdom level**: it does not say how much the player has.
- **Laws, Trade and Economy are meant to grow at about the same pace**, and the three prices to stay close
  for what one city needs. The reasoning and the numbers are in `docs/plans/crystal-prices-plan.md`.

## 13. Screens & navigation

Bottom navigation, 5 tabs:

1. **Laws** (§6)
2. **Trade** (§7)
3. **Economy** (§8)
4. **Kingdom** (home: the region map, kingdom level, population, the Random Occurrences
   button and the Settings button) (§9, §10, §14)
5. **Shop** (§11)

**Kingdom tab badge.** While a random occurrence is waiting, the Kingdom tab shows a badge, so
the player notices it from any screen (§10). It also stays while the Kingdom screen is open.

Tapping a tab shows that screen and hides the others; there is no back stack and no nested
navigation. Switching tabs never pauses a mechanic — every timer runs off the game clock and a
stored timestamp (`ARCHITECTURE.md` §4.5), so the screen the player returns to is already
correct. A screen the player is not looking at stays silent, though: passive sounds are gated on
visibility, so a law card arriving on another tab updates the queue without making a noise.

**Resource header.** A bar at the top of every screen, always visible, with four items of equal weight,
so that gold does not look more important than the rest:

1. **Characteristics**: the sum of all six levels.
2. **Trade resources**: the total stock of all six.
3. **Gold**.
4. **Crystals**.

Each item is its icon with the number under it. Beside the icon, long Ukrainian numbers ("9.99 млрд")
would not fit.

Tapping an item opens a **tooltip** under it: every characteristic with its level, every trade resource
with its stock and capacity, the exact gold balance with the income per hour, or the exact crystal
balance. Its numbers stay live. One is open at a time: tapping another item switches to it, and a second
tap, a tap anywhere else or an opening popup closes it. The tap that closes it does nothing else. While a popup is open the header stays bright, so the player sees their crystals when
confirming a purchase, but it cannot be tapped.

Resources the player receives through an action, of every kind, **fly to their counter**, and its number
counts up as they land. When a resource is **lost** (a law lowers a characteristic, an occurrence takes
something), its icon drops down from its counter and fades. **Both show the amount**: a gain as a green
"+30", a loss as a red "−12", always what was really gained or lost. Spending is not a loss: the number
only counts down.

The counter is the most detailed one on the screen: the characteristic's own dial on Laws, the resource's
own warehouse tile on Trade, and the header's item everywhere else. The header's total changes at the same
moment on every screen.

The characteristics item shows a sum of levels, so a change in points alone does not move its number. The
item still **plays a positive or negative animation on every change of points**, so the player always sees
that something happened, for example when an occurrence changes a characteristic.

**Transition.** Screens currently cut instantly rather than animating between tabs — a known
exception to the §3 rule that every state change is animated. The tab button itself still
animates on selection. See `ARCHITECTURE.md` §4.6; re-adding a screen transition is a small,
isolated change if it turns out to be missed.

**Build status.** The bar is built and all five tabs are drawn. Laws is the only complete screen;
Trade, Economy and Kingdom are complete but have placeholder art, and Kingdom still gets the Settings button. Shop is
rendered dimmed and is not tappable until its screen exists. The app launches on **Kingdom**.

## 14. Settings

A standard settings panel, opened from the Settings button on the Kingdom screen (§9).

- **Language**: switches at runtime.
- **Music volume** and **sound-effects volume**, each with **mute**. The game has background
  music as well as sound effects (§3).
- **Haptics** on/off.
- A few other minor options, listed when the panel is designed.

Settings are **device preferences, not game state.** They are stored apart from the save, so a
damaged or reset save never changes the player's volume or language, and changing a setting
never touches the save.

## 15. Explicit non-goals (v1)

- No real-time multiplayer or player-to-player trading — "other kingdoms" in Trade are
  generated offers, not live players.
- No PvP and no leaderboards in v1. A leaderboard on kingdom level is a possible later
  addition. The uncapped level (§9) leaves room for one, but nothing is built for it.
- No procedurally generated map layout — regions and city placements are authored content.
- No server backend yet (see §12) — do not build cloud save speculatively.

## 16. Open questions for you to resolve during production

- Final list and count of businesses, cities, and regions (content, not architecture — can grow
  after the code framework exists).
- The bonus of each region after the first two (§9), and how much all income bonuses may add up to. Measured with two
  regions, +18% in total doubles the income by day 20 (`docs/plans/region-bonuses-plan.md`, step 5).
- Whether "watch an ad" actions exist at launch or are a fast-follow, and which timers an ad
  can finish (decided with the Shop, §11).
- Whether random occurrences need the DDA layer (§10) or ship as pure RNG indefinitely.

- **Gold has to cost the same everywhere** (§12). Today it does not: bigger amounts cost less per coin, a city's window
  sells all the missing gold at once, and Economy sells one unit of a business at a time. Gold bought for a city can be
  spent on businesses, and is then about 30% cheaper than in Economy.

### Revisit later

- **A reward for each kingdom level** (a random resource box) (§9).
- **Occurrence characters:** one narrator or a small cast (§10).
- **Every number in this document** (see the note at the top).
