# The old towns, part A: shops, money, stock, the anvil, resting, the rooms (GM6)

A snapshot of 2026-12-23, written for GM6's design by a read-only worker from the old game at its last commit `63aeeeda`;
`Docs/Game/Towns.md` is the design and wins where they differ, its answers to the questions at the end among them. Part
B (`towns-alchemy.md`) has the Apothecary, brewing and the consumables, ingredients and recipes. "The other report" is that part.
The scripts, pictures and tables it names were the worker's scratch and aren't kept: the oracle's `town-*` modules (GM6
step A1) show the rules running.

What the old game does, for the design of GM6. The Apothecary, potions, ingredients and the consumables' data are the
other report's; here only where the two meet.

**How to read the line numbers.** A letter names the file in `old-game/scripts/`, the number is its line:
S = `shop.js` (562 lines), E = `shop-engine.js` (98), R = `reforge.js` (153), F = `forge-engine.js`, B = `scene-banners.js`
(1,418), M = `map.js`, W = `world-engine.js`, A = `app.js`, C = `companions.js`, T = `magic-tower.js`, CT =
`church-of-talos.js`, CSS = `old-game/styles.css`, HTML = `old-game/index.html`. PLAN = `engine/Docs/Engine-Plan.md`,
GP = `engine/Docs/Game-Plan.md`, WORLD = `engine/Docs/Game/World.md`, ARMS = `engine/Docs/Game/Arms.md`, CLASSES =
`engine/Docs/Port-Tasks/10_Class_Rework/Class-Rework-Features.md`.

**Marks.** **[ran]** = seen happening in the unchanged old code (the headless client, or a page it drew); **[read]** = read
only; **[unsure]**. A section's mark holds for every line of it unless a line has its own. Decisions of the user are quoted
by number (R1–R29 = task 3, PLAN 2511–2567; W = task 8; P = task 9; GM4-P2 = WORLD 107).

**How it was checked.** Twelve scripts run by `run.sh` in the old game's headless client, seeded with mulberry32, results in
`out/a1.json` … `out/a12.json`; pictures of the windows and of twelve rooms in `out/*.png`. The probes are in `probes/`.

---

## 1. State

### 1.1 What is stored [ran]

| Field | Where | Meaning |
|---|---|---|
| `shopState.version` | A 1332, 2146; S 10 | 26 (`STOCK_VERSION`). A new hero starts with version 4 and window −1, so the first look makes everything new |
| `shopState.refreshWindow` | S 69–75 | the 6-hour window all stored stock belongs to; one number for the whole world |
| `shopState.locations[id]` | S 138–144 | the stock of one settlement, by its id (`alderkeep`) |
| … `.blacksmith` `.tailor` `.general` `.tower` | | lists of `{ id, quantity }` in shelf order |
| … `.spells` | | list of spell ids (castle cities; an empty list in towns) |
| `shopState.locations["hearth-home"].hearth` | S 40 | Hearth Home's nine pieces |
| `shopState.locations["institute-of-magic"]` | T 73–90 | the Institute's own lists (GM7) |
| `shopState.locations["apothecary:<id>"].apothecary` | `apothecary.js` | potions, ingredients, recipes (the other report) |
| `currencies` | A 1405 | `{ silver, gold, platinum }`; a new hero has 5 Gold |
| `inventory` | | a flat list of item ids, one entry per copy, in the order gained |
| `equipment` | | slot → item id; an equipped item is **also** in `inventory` |
| `favoriteItems` | A 4233–4245 | item ids (a mark on the id, so on all its copies) |
| `itemsSold` | A 1345, 1517, 1587, 1918, 2161 | count of items ever sold; read by a class requirement (A 4833, 4951) |
| `worldState.carriage` | W 234–239 | `{ owned, active, parkedAt }` |
| `worldState.lastRestKm` | W 205 | `distanceTraveledKm` at the last rest or camp; read only by the Pilgrim's defence (`combat.js` 260) |

The Church's Storm Reliquary keeps its own entry in the same `locations` (key and shape: CT 105–150, GM13).
Not stored: the open window, its tab, the anvil's piece and chosen parts, the previewed row. [read]

There is **no** counter of items bought, of money spent or of items reforged. [read]

### 1.2 When state is corrected

- `normalizeState()` S 69–75 [ran]: not an object → `{}`; version not 26 **or** window different from the clock's window →
  `{ version: 26, refreshWindow, locations: {} }`. So a new window empties **every** settlement's stock at once, the
  Apothecary's, the Institute's and the Church's with it. It compares with "different", so turning the clock back also
  empties it [ran].
- Called by `generateStock`, `stockFor`, `hearthStock`, `onTimeChange`, `onCharacterApplied` and (as `Shop.normalize`) by the
  Tower and the Apothecary.
- `validStock()` S 193–221: run on **every** look at a settlement's stock (each `render`, each purchase). One bad part and
  the whole settlement is made anew, all shops together. The conditions are in 3.7.

### 1.3 What a load does [ran]

`normalizeCharacter` A 1406–1421 rebuilds each location with only `blacksmith`, `general` (or the older `items`), `tower`,
`relics`, `spells`, and `apothecary` if there. **`tailor`, `clothing` and `hearth` are dropped**, so `validStock` fails on
the next look and the whole settlement is rolled anew: Fault 1. The Apothecary's entry comes back with the same potions,
quantities, ingredients and recipes (only empty lists are added beside them).

### 1.4 Saving

`saveCharacter()` is called: after a settlement's stock is made (S 145; so **opening a shop for the first time in a window
saves the game**), after each purchase (S 398, 469), each sale (S 478), each reforge (S 527), when the window changes
(S 551), after rest and camp (M 990, 1032). [read]

Port: GM1-5 decided fresh randomness on each load, and the save's `world.state` is GM4's (WORLD 663–680), which already has
the carriage. GM6 adds the stock, the kilometres at the last rest and whatever counters are decided (part 13).

---

## 2. Money

All in E, pure. [ran]

| Rule | Line | Steps |
|---|---|---|
| Coins | 3–4 | 1 Gold = 100 Silver; 1 Platinum = 10,000 Silver |
| `walletValue(w)` | 7 | each coin: `Number(x) \|\| 0`, floor, not below 0; sum in Silver. `{250 s, 3.9 g, −2 p}` → 550 |
| `walletFromValue(v)` | 13 | floor, not below 0; as much Platinum as fits, then Gold, the rest Silver. 12,345 → 1 p 23 g 45 s |
| `spend(w, price)` | 21 | cost = floor, not below 0 (not a number → 0). Worth less than the cost → `null`. Else `walletFromValue(worth − cost)`: **the whole purse is changed into the largest coins**, also at a price of 0 (150 s → 1 g 50 s). 250 s + 3 g − 1 s → 5 g 49 s |
| `salePrice(p)` | 27 | floor(max(0, p) / 2). 0 and 1 → 0; 151 → 75 |
| `formatPrice(v)` | 31 | "N Platinum · N Gold · N Silver", a coin left out at 0; nothing left → "0 Silver". No separators in the numbers: "123 Platinum · 45 Gold · 67 Silver" |

**Being paid**: `walletFromValue(walletValue(purse) + total)` (S 304), so the purse is changed there too.

**What the shop pays for one copy** (`salePrice`, S 269–274) [ran]:
1. base = floor(price / 2);
2. p = max(0, floor(base × (1 + bonus / 100))), bonus = max(0, the classes' `salePricePercent`) (today only the
   Salesman's +20);
3. Treasure Seeker worn by the hero or a companion (`treasureMoneyPercent`, A 487: the best copy only, artifact slots only):
   min(floor(item's price), floor(p × (1 + treasure / 100))). Without it there is **no** upper limit (S 273).
   A total is quantity × the price of one, summed (S 275–279).

Example, a piece of price 220: plain 110; Salesman 132; Treasure Seeker at Level 80 (+100 %) 220. The artifact gives 15 %
at Level 1, 67.7 % at 50, 100 % at 80, 121.5 % at 100. [ran]

**Prices**
- An item: its `priceSilver`, the same in every settlement; no haggling, no regional prices. [read]
- Forged weapon: F 533–544 (ported): (main part + 0.2 × each other part) × (1 + 0.01 × (level − 1)) × 1.2 if two-handed ×
  (1 + 0.12 × slots) + 0.4 × the runes' prices, × (1 + price % / 100, held to −75…100), to the nearest 10, at least 10.
  Rarity prices: 120 / 600 / 2,400 / 6,000 / 12,000 / 24,000. Casters F 718, armour F 1058.
- Hearth Home: round(price × 0.9) (S 31). Institute of Magic: T, 0.85 staffs, wands, clothing; 0.8 spells, fitting,
  removal (R9). Doctor's Orders 30 Platinum (R11), Stormhide Cuirass 20 Platinum (CT 110).
- A spell [read]: A 2428–2436: floor(price × (1 − discounts / 100)), not below 0.
- Discounts on buying items: none exists today except the places' own. The approved classes bring them (part 10).

Port has: `Items/ShopRules.cs` (`WalletValue`, `WalletFromValue`, `SalePrice`, `FormatPrice`), held to the `item-helpers`
oracle. **Missing: `spend`** (GM4 step D brings it, WORLD 471, 555), bands, weights, the sampler, the window, the bonus rule.

---

## 3. Stock

### 3.1 The window [ran]

`refreshWindow(minutes)` = floor(max(0, minutes) / 360) (E 94): new stock at 00:00, 06:00, 12:00, 18:00, the same moment
everywhere. The text under the header: "Stock refreshes at Day `N` · `HH:MM`" for the next window's start (S 350–351).

`Shop.onTimeChange()` (S 551) runs on every change of the clock (A 5564). When the window changed: the stock is dropped, an
open shop is drawn again with **new** stock at once, the Tower too, and the game is saved.

### 3.2 When stock is made [ran]

On the first look at a settlement in a window: opening any of its shops, opening its Magic Tower, or a companion's spell
picker there (C 265, 481–493 use `Shop.stockFor(settlement).spells`). All shops of the settlement are made together, in one
go; later looks draw nothing (opening a second time: 0 draws).

- **Level**: the hero's level at that moment. A level gained later changes nothing until the next window (`levelUpKeeps`:
  true) — unless `validStock` fails (3.7).
- **A new day** is just the 00:00 window.
- **A load**: 1.3.

### 3.3 Counts

| Shop | Castle city | Town | Line |
|---|---|---|---|
| Blacksmith | 9 pieces: 5 weapons, 4 armour | 6: 3 and 3 | S 14, R8 |
| Tailor | 6 | 4 | S 15, R7 |
| General Store | 8 kinds, 3–6 of each | 5 kinds, 2–4 of each | S 16, 136 |
| Magic Tower (GM7) | 6 staffs and wands, 12 spells | none | S 18 |
| Hearth Home (GM13) | 5 weapons, 4 armour | | S 28 |

Forged pieces: 1 of each. A regional masterwork takes one of the **armour** places (S 84–86): Ravenwatch has Bloody Mary, 5
weapons and 3 armour pieces. The kinds are "Castle city" and "Town" (`settlement.kind`, S 53).

The 11 castle cities and 16 towns [ran]: Alderkeep, Crownspire, Greenwatch, Westport, Stormhold, Mirewatch, Canopyhold,
Lakespire, Miragehold, Nocturne Keep, Ravenwatch; Millhaven, Willowford, Briarfield, Southwatch, Stonefoot, Cairnrest,
Heartgrove, Dunehaven, Seabridge, Emberhaven, Rainford, Brackenrise, Reedcross, Dunecross, Lastlight, Amberpost. None in
Stoneveil Summit and the Ancient Battlefield. GM4's three new regions bring Deepgarden, Ironfall and Ebbgate (castle
cities) and Skywell, Rimwatch and Saltstair (towns) (WORLD 1017), so 14 and 19 in the port.

### 3.4 Level bands and weights [ran]

`levelBand(level)` E 40–47, level floored, held to 1–100:

| Level | Rarity | Spell tiers |
|---|---|---|
| 1–15 | common | 1–2 |
| 16–30 | uncommon | 3–4 |
| 31–60 | rare | 5–6 |
| 61–90 | epic | 7–8 |
| 91–100 | legendary | 9–10 |

`rarityWeight(rarity, level)` E 49–55, over common, uncommon, rare, epic, legendary, masterwork, exotic: the band's rarity
60; below it 18 / distance (18, 9, 6, 4.5); above it 4 / 4^(distance − 1) (4, 1, 0.25, 0.0625 …). An unknown rarity counts as
common.

`tierWeight(tier, level)` E 57–65: tier 10 always 0.1; in the band 30 each; below 12 / (low − tier); above 3 / 3^(tier − high − 1).

These weigh the General Store's goods, the spells and the Apothecary's potions and recipes. **Forged pieces do not use them**:
their rarity comes from the forge's own odds (F 283–304, ported as `ForgeRules.RarityOdds`).

`weightedGroupSample` E 67–90, the sampler (also used by the Apothecary, the Institute and the Church):
1. group the entries by rarity (or tier), groups in the order their first entry appears in the list;
2. while fewer than wanted and groups remain: **draw 1** × the sum of the remaining groups' weights; go through the groups,
   subtracting; the first with the rest ≤ 0 is chosen (the last if none); **draw 2** picks the entry: floor(draw × size);
3. take it out; an emptied group is gone. So never two of a kind, and fewer than wanted when the pool runs out.

Note the "≤ 0" here against "< 0" in the forge's `weightedIndex` (F 308): a draw of exactly 0 picks the first in both.

### 3.5 What the General Store can hold [ran]

`purchasableItem` S 154–157: not an artifact, rune, potion, poison or ingredient; in the catalogue or forged; not
`shopAvailable: false`; has a price; a regional offer only in its place. Of all catalogue items nine pass:

Camping Supplies (common, 80), Spring Trap (common, 150), Sentry Trap (common, 200), Tripwire (common, 250), Spell Rune Trap
(uncommon, 800), Smoke Trap (uncommon, 900), Frost Glyph (rare, 2,800), Weighted Net (epic, 6,500), Gravity Well
(legendary, 16,000). (R17–R22.) The order in the list the sampler sees: Camping Supplies, Spring, Spell Rune, Sentry, Tripwire,
Smoke, Frost Glyph, Weighted Net, Gravity Well.

So a castle city lacks exactly one kind each window and a town four. In how many of 400 town stocks each was found:

| | Level 1 | Level 50 | Level 100 |
|---|---|---|---|
| Camping Supplies | 394 | 175 | 89 |
| Tripwire | 392 | 155 | 101 |
| Smoke Trap | 168 | 350 | 231 |
| Frost Glyph | 77 | 398 | 339 |
| Weighted Net | 14 | 217 | 387 |
| Gravity Well | 8 | 51 | 399 |

In 300 castle stocks Camping Supplies were in 300 at Level 1 and 224 at Level 100.

**The horse carriage** (W9; S 383–399): not stock. Every General Store always shows it as the first row of the Buy tab, 50,000
Silver, bought once.

### 3.6 Making a settlement's stock: the draws in order [ran]

`generateStock` S 102–146. The forge and the shop's own draws go through `unitRandom` (S 49–52: held to 0 … 1 − ε); the
samplers use `Math.random` itself. The same draws come in the same order:

1. **Regional masterworks** (`masterworkOffers` S 88–94: a masterwork whose `shopOffer` names this region and settlement),
   `ForgeRules.generateMasterwork({ key, level })`: Bloody Mary 7 draws in the seen case (F 1401: fixed main maker; for each other
   part 1 draw < 0.25 → Mythilium and 1 maker draw, else 3 draws; then the slots).
2. **Weapons**, 5 or 3: `generate({ level, source: "shop", casterShare: 0, allowVampiric })`, by `forgeDistinct` (below).
3. **Armour without clothing**, 4 or 3 less the regional offers: `generateArmor({ level, source: "shop", types })`, types in
   the order full-plate, splint-mail, chainmail, scale-armor, brigandine, leather-armor, buckler, kite-shield, tower-shield.
4. **Clothing**, 6 or 4: the same with robe, coat, garb.
5. The Blacksmith's catalogue leftovers: `itemStock` with 0 wanted: **no draw** (no catalogue weapons or armour exist now).
6. **General Store**: `itemStock(pool, 8 or 5)`: 2 draws per kind, 16 or 10.
7. Castle cities: **spells**, `spellStock(…, 12)`: 24 draws. Then, if there are spells and higher ones within 10 levels: 1 draw;
   under 0.1 → `spellStock(higher, 1)` 2 draws; is it tier 10, 1 more draw must be under 0.03; it replaces the **last**
   spell. (GM7's; but its draws lie between GM6's.)
8. Castle cities: **staffs and wands**, 6: `generate({ casterShare: 1 })`. (GM7's.)
9. **Quantities**, in the order Blacksmith, Tailor, General Store, Tower: a draw only for consumables: castle 3 + floor(d × 4),
   town 2 + floor(d × 3). So 8 or 5 draws, all the General Store's.

The order of evaluation matters at the end: step 8 runs before step 9 (S 137 before 138).

**One forged weapon** (F 367–391): with `casterShare` 0 still **one draw** for "is it a caster?" (F 372), then the type (1), for each
part rarity, maker, material (3 each; the main maker weighs 1.5 for the others), then the slots (F 317–322: 1 draw, < 0.04 →
one early slot and 1 more draw if still under 3; no draw from Level 85). 12 draws in all, 9 for a quarterstaff (two parts).
**One armour piece** (F 943): type, 3 × 3, slots: 11 draws; 10 from Level 60 (slots full: `RollArmorSlots`).
**One staff or wand**: caster draw, type, maker, stone, tier, handle rarity, handle maker, handle material, inscription maker,
ink: 10. No slots.
**With a fixed maker** (Hearth Home) there is no caster draw: 11, 8 for a quarterstaff.

`forgeDistinct(count, make)` S 112–120: makes a piece; keeps it only if neither its id **nor its name** is there already; until
the count is reached or count × 10 + 10 attempts are done. A refused piece has spent its draws. (Seen: 7 clothing pieces made
for 6 places.) Fewer than the count is possible in theory; then `validStock` fails and every look rolls anew. [read]

Totals seen: castle Level 1 279 draws, town Level 1 128, Ravenwatch Level 60 276, Nocturne Keep Level 60 269, Hearth Home 96.

**Shelf order**: masterworks, weapons, armour, as made; nothing is sorted. The General Store in the order drawn.

**Who gets Vampiric pieces**: only a settlement with `requiresClass: "vampire"` (Nocturne Keep; S 111) passes `allowVampiric`; it
reaches armour, clothing and casters (weapons have no Vampiric maker). Outlaw parts never (source "shop").

**How rare the forged pieces are** (300 castle stocks, 2,700 pieces): Level 1: common 50 %, uncommon 26 %, rare 15 %, epic 7 %,
legendary 3 %; Level 100: 4, 11, 21, 39, 25 %.

### 3.7 When stored stock is refused (and the settlement made anew) [read, but for the two marked]

`validStock` S 193–221, all must hold:
- `blacksmith`: exactly the expected count; ids distinct; quantity a whole number 0 … 1 (0 … 6 castle, 4 town for
  consumables); every item still purchasable; weapon or armour, not caster, not clothing; each masterwork offered here is
  there; forged weapons and armour in the expected numbers;
- `tailor`: the count, clothing, forged, no masterwork;
- `general`: min(8 or 5, the pool's size), neither weapon nor armour;
- `tower`, `spells`: the counts; every spell learnable at the hero's **present** level or within 10 levels above, at most one
  above.

The last depends on the level: a level gained keeps the stock [ran]; a level lowered (Dev Mode) can refuse it, and then the
Blacksmith's racks change too [ran].

### 3.8 Regional offers [ran]

Bloody Mary (F 1111): Duskpine Forest, Ravenwatch, always on the rack (quantity 1), first in the list, forged at the hero's
level, for **5 × Blood Crystal** (`key-item-blood-crystal`), no money. Bought, it stays "Sold out" until the next window. It
resells for half its money price (Level 60: 47,790 → 23,895).

Other masterworks sold somewhere: Doctor's Orders (F 1229, the Institute, GM7), Stormhide Cuirass (F 1234, the Storm
Reliquary, GM13). The port has `forge.masterwork` `shop-offer` and `item.artifact` `shop-offer` with the same fields; ARMS
1531–1533 and 3255 leave it to GM6 to fold them into one.

---

## 4. Buying and selling

### 4.1 Opening [ran]

`Shop.open(kind)` S 502–512: nothing while `busy()`: a pending encounter, a battle, or travelling (S 458). An unknown kind
opens the General Store. Not in a settlement (Hearth Home: not at the site or Ornn not beaten, S 30) → nothing. Else: tab Buy,
no preview, the anvils cleared, the status empty, drawn, focus on the close button. A hero at **0 HP can shop** (the
buttons at M 591 don't ask; the Tower, guild and church do).

Each `render()` closes the window if the hero is no longer in that settlement (S 343).

### 4.2 Which shop takes what [ran]

`itemBelongsHere` S 322–327. Runes nowhere here (the Tower's).

| Shop | Sells | Buys |
|---|---|---|
| Blacksmith | weapons, armour, shields; no staffs, wands (they are the Tower's stock) | every weapon incl. **staffs and wands**, armour, shields; no clothing (R8) |
| Tailor | clothing | clothing (R7) |
| General Store | consumables but potions and poisons, the carriage | those and **artifacts**; no potions, poisons, ingredients (P28) |
| Hearth Home | its nine | nothing (no Sell tab) |

Never sellable: `playerSellable: false` = the five key items: Gem of False Dreams, Vial of Dragonblood, Blood Crystal, Shadow
Crystal, Phylactery Core. Masterworks sell like any weapon.

### 4.3 Buying one [ran unless marked]

`buyItem` S 460–470, in this order; the first that fails ends it:
1. window open, tab Buy, still in the same settlement, not `busy()`: else nothing at all happens, no text [read];
2. the stock is looked up (and so possibly made anew, 3.7);
3. the entry exists, its quantity > 0, `purchasableItem`, `itemBelongsHere(…, "buy")`, and it can be paid:
   - a regional offer (S 447–457): unequipped copies of the asked item ≥ the asked count; the first copies in pack order go; if
     none is left its favourite mark goes too;
   - else `spend(purse, price)`;
   - any failure: "This purchase requires `5 × Blood Crystal`." for a regional offer, else "You do not have enough coin for that
     purchase." (also when sold out; the button is disabled then, so neither shows in normal play) [read];
4. quantity − 1, the id appended to the pack, status "`Name` purchased for `price`." (green), saved, everything redrawn.

One click buys one; there is no quantity to choose and no question. Buying never equips.

**The carriage** (S 392–399): the same first checks and not owned; "You do not have enough coin for the carriage." (red) or
"Horse Carriage purchased for 5 Platinum. Its switch is at the top right of the map." State `{ owned: true, active: false,
parkedAt: null }`, also when bought on Cinder Isle [read].

### 4.4 Selling [ran unless marked]

`sellableEntries` S 281–289: the pack grouped by id in pack order; quantity = copies − copies needed by the **hero's** equipment
(`requiredEquipmentCounts` A 4070: a two-handed weapon in both hands counts once); only > 0; the shop takes it; a price.
Companions' gear is never listed (it lies in the companion's own pack).

- **Sell one** (S 481): at once, no question, favourites too.
- **Sell all (N)** (S 485): asks: "[This item is favorited. ]Sell all `N` unequipped copies of `Name` for `price`? Equipped copies
  will be kept."
- **Sell all non-favorites** (S 494): asks: "Sell all `N` non-favorited items to the `Blacksmith` for `price`? Favorites,
  equipped copies, and items this shop cannot buy will be kept." Nothing to sell: the button is disabled.
- `completeSale` S 472–479: window open, tab Sell, same settlement, no battle, not travelling (a pending encounter is not
  asked: Fault 11); quantities held to what is there; nothing left → "Those items cannot be sold here." (red); else the first
  copies in pack order go, the money comes, `itemsSold` + count, status "Sold 1 item for `price`." / "Sold `N` items for
  `price`.", saved, redrawn.
- What is sold is gone: it doesn't join the shop's stock, there is no buying back [read].
- The favourite mark **stays** when the last copy is sold (kept through a load): Fault 12.

### 4.5 Shared by the other windows

`window.ShopLayout` (S 549): `row`, `bindPreview`, `markPreview`, `itemArt`, `itemDetail`, `itemTypeMetadata`, `salePrice`,
`saleTotals`, `sellableEntries`, `sellFromPack`, `sellRowFor`. Used by the Magic Tower and Institute (T 42–438), the Church's
store (CT 193–257), the Apothecary and the anvil. `window.Shop` (S 550–561) also gives them `stockFor`, `purchasableItem`,
`purchasableSpell`, `spellPrice`, `normalize`.

---

## 5. Reforging

Decisions R2–R6, R16. The rules are F 1787–1873, the window R 1–153. [ran] throughout unless marked.

### 5.1 What an anvil takes

`reforgeReason(spec, anvil)` F 1806–1814, in this order (the first that applies):

| Case | Text |
|---|---|
| not a forged piece (artifact, catalogue item) | "This piece can't be reforged." |
| anvil not smith, tailor, institute, hearth | "No anvil here." |
| masterwork (Exotics count too: `spec.masterwork`) | at Hearth Home yes; else "Only Hearth Home reforges masterworks." |
| a weapon only one maker makes (the Outlaw **club**), anywhere | "No smith makes parts for this weapon." |
| Tailor: anything but clothing | "The Tailor reforges clothing only." |
| Institute: anything but staffs and wands | "The Institute reforges staffs and wands only." |
| Blacksmith, Hearth Home: clothing | "Clothing is reforged at a Tailor." |
| Blacksmith, Hearth Home: staff, wand | "Staffs and wands are reforged at the Institute of Magic." |

A masterwork staff or clothing piece (Doctor's Orders) is therefore reforged at Hearth Home. [read] None of these texts can be
seen in the old game: the list shows only what fits.

**From where** (R4; `pieces` R 16–31): the hero's pack, one entry per id with its count, "Your pack" or "Your pack · equipped",
" · ×`N`" from 2; and what each companion **wears** in main hand, off hand and armour, "`Name` · worn", one entry per id. Not
what lies in a companion's pack.

### 5.2 The parts on offer

`reforgeOptions(spec, index)` F 1816–1842, index 1 or 2; the current part is among them; an absent part (quarterstaff's third)
gives none.

- **Weapon**: every natural (maker, material) pair that can make this shape, by rarity from common up to min(legendary, the main
  part's rarity), no Outlaw. Order: rarity, then the materials' table order, then the material's makers.
- **Masterwork weapon**: that, then its unique material (Mythilium; an Exotic's own) by each masterwork maker of the shape.
- **Armour, shield, clothing**: the same with the armour tables, no Outlaw, no Vampiric; masterwork: Mythilium too.
- **Staff, wand**: part 1 the handle: natural handles up to the stone's tier's limit: Lesser uncommon, Regular epic, Greater
  legendary (R6), by each handle maker that isn't Vampiric; a masterwork also the non-natural handles. Part 2 the
  inscription: all 12 inks × the 5 makers = 60.

Counts seen: longsword crossguard / handle by its main part: common 19 / 7, uncommon 38 / 15, rare 66 / 29, epic 87 / 36,
legendary 102 / 45. Epic armour 60–108 and 80–120. Staff handles 8 / 26 / 31 by tier.

### 5.3 The cost

`reforgeCost(spec, parts)` F 1845–1855: for each of the two parts that differs from the piece's (by maker or material): 3 × the
rarity's part price: common 360, uncommon 1,800, rare 7,200, epic 18,000, legendary 36,000, masterwork 72,000. Neither level nor
slots nor runes count. A changed **inscription** costs by the rarity of the handle **after** the change (R16): a new ink alone on an
oakwood staff 360; ink and a Lifetree handle 72,000.

At Hearth Home: round(cost × 0.85) on the whole (R 57). The price in an option's row (R 99): round(discount × (cost with this
option − cost with this part unchanged)), so for the handle of a staff whose ink is already changed it includes the ink's
dearer price.

### 5.4 The new piece

`reforge(id, parts, anvil)` F 1868–1873: a refusal (5.1) or "That part can't go on this piece."; else `{ id, cost, changed }`. The
main part, level, slots and runes stay, a different main part is ignored; the id is the ordinary forged id of the new parts
(`weapon-forged-longsword-40-rtbla-hmlum-rtrei-s1` → `…-rtbla-hfiro-rtrei-s1`), so name, rarity, price and effects follow from it.
No draws.

GM16's DG26, DG29–DG32 (PLAN 3253–3281) add: a carried material makes its part 75 % cheaper, one copy used per changed part, marked
in the list; materials as items. The option's price rule must leave room for it.

### 5.5 The window's steps

`create` R 59–151. States: no piece → piece → a part being chosen → chosen part(s).

1. Empty: the slot "Place a piece on the anvil"; list: "Click the anvil's free slot to choose a piece."
2. Slot clicked: it reads "Choose a piece from the list on the left"; the list shows the pieces, each with **Place**, or "Nothing
   you or your companions carry can be reforged here."
3. Placed: the piece's name, its three parts ("Main part · Rare", "Part 2 · Rare", "Part 3 · Uncommon": material, maker); list:
   "Click part 2 or part 3 on the anvil to see every part that can take its place."
4. Part 2 or 3 clicked (again: back): every option with **Choose** and its price; the current one is marked and reads **Keep**,
   "Chosen" in place of a price.
5. Chosen: the part marked as changed, "Becomes `[Rare]` `New Name`", the cost; both parts can be changed before paying.
6. **Reforge** (disabled, with the reason as text and title: "Choose a new part first." or "You can't afford it."):
   `commit` R 124–137: not `available()` → nothing, silently [read]; rules again; `spend` or "You can't afford the reforge." [read]; swap or
   "That piece is no longer there." (anvil cleared, **nothing paid**); then the money goes, "`Old` was reforged into `New` for
   `price`." The new piece stays on the anvil, its parts unchanged. Saved.
7. "Take it off the anvil" empties it. Changing the tab, closing or reopening the shop empties it too.

### 5.6 Where the piece is replaced

`replacePiece` R 35–56:
- **Hero**: the first copy in the pack becomes the new id **in its place**. Equipped slots follow only if fewer old copies are
  left than are worn: with one worn and one spare the **spare** is reforged and the worn one stays. Then **every** slot with
  the old id changes: two equal swords worn, one reforged → both hands hold the new one, but the pack has one new, one old:
  Fault 6.
- A favourite: the new id becomes a favourite, the old one's mark goes when no copy is left.
- **Companion**: all worn slots with the old id change; one copy in the companion's pack changes (the same fault).

The hero's HP and Mana aren't adjusted here; the derived values are redrawn. [read]

---

## 6. Rest and camp

GM4-P2 gives both to GM6, and with them the arrival's second sentence.

### 6.1 Rest [ran]

`rest()` M 976–992. Where: any settlement. Refused silently while travelling, during an encounter's prompt or a region
prompt, in battle, or when too poor.

1. Price 25 Silver in a castle city, else 15; `spend`.
2. The destination and route are cleared.
3. The clock moves 600 minutes (`advanceWorldTime`, 6.3).
4. `lastRestKm` = the kilometres travelled.
5. HP to the maximum (artifacts counted) unless the race can't be healed (only the Undead, not playable); Mana to the
   maximum. From 0 HP too.
6. Companions: all to full HP and Mana (`restoreAll` C 499–505).
7. Saved; "Rested 10 hours in `Alderkeep` for `25 Silver`. HP and Mana fully restored."

No draws; no encounter risk; no confirmation. R13: Doctor's Orders doesn't touch it (it is full anyway).

### 6.2 Camp [ran]

`camp()` M 1019–1034. Anywhere the hero stands, in a settlement too; the same silent refusals; needs one
`consumable-camping-supplies` in the pack.

1. **One draw, always**, also at a chance of 0: kept when `random × 100 < chance`, chance = the classes'
   `campingSupplyRetentionChance` held to 0–100. (At 50 %: 0.49 kept, 0.5 used.)
2. Not kept: the first copy goes.
3. Destination cleared, **480 minutes**, `lastRestKm`, HP, Mana and companions as at rest.
4. "Camped for 8 hours. Camping Supplies recovered; HP and Mana fully restored." or "Camped for 8 hours. One set of Camping
   Supplies consumed; HP and Mana fully restored."

No encounter risk by night. Camping Supplies have no "Use" in the pack: only the map's button uses them [read].

### 6.3 What the time does (`advanceWorldTime`, A 5541–5568) [ran]

In this order [the order read]: minutes added; a new day → daily skills reset, for the companions too, with "New day started. Daily skill uses
restored and active skill effects ended." (GM8); each full hour crossed: +max(1, floor(5 % of the maximum)) HP and Mana for hero
and companions (hidden by the full restore, but the companions' part ignores "can't be healed"); the clock drawn; the shop's
window (3.1). The guild's deadlines read the clock themselves [read].

### 6.4 The buttons [ran]

| Button | Shown | Text | Title |
|---|---|---|---|
| Rest (R) | in a settlement, not travelling, no lock, **and the money is there** | "Rest · 10 hours · 25 Silver" | "Rest in `Alderkeep` and fully restore HP and Mana" |
| Camp (C) | at least one supply, not travelling, no lock | "Camp · 8 hours · ×`N`" | "Consume Camping Supplies and fully restore HP and Mana" |

Hidden and disabled go together, so the other titles ("Reach a settlement to rest", "Camping Supplies required") can't be seen.
Each title gets " · Shortcut: R".
At 0 HP: "You cannot travel at 0 HP. Rest here if you are in a settlement." (M 657), also when the button is hidden for want of
money: Fault 9. Arrival: "Arrived in `Alderkeep`. You can rest here." (M 891).

Dungeons (GM16, DG10–DG12) use Camping Supplies differently: 20 % between stages, once.

---

## 7. The windows

### 7.1 The buttons on the map [ran]

M 591–601: Blacksmith (B), General Store (G), Tailor (U, R23), Apothecary (O, P26), shown in a settlement when nothing locks the
map and the hero isn't travelling. Order in the bar: Camp, Rest, Forage, Blacksmith, General Store, Apothecary, Tailor, Magic
Tower, Adventurers Guild … (HTML 760–780). Titles: "Browse weapons and armor at the blacksmith in `X`", "Browse the general
store in `X`", "Buy, sell and reforge clothing at the tailor in `X`".

Nocturne Keep's buttons are hidden from everyone but Vampires (its place counts as "Hostile to non-Vampires").

### 7.2 One window for all four shops

HTML 825–848: a dialog 1,280 × 900 (at most the window less 32 px), centred, its whole background the room; over it, from the
top: header, toolbar, (free room), the two panels (58 % of the height), the status line. Seen at 1,440 × 1,000 (x, y, w, h):
dialog 80, 25, 1280, 900; header 110 high; toolbar 47.5 (73 when its text wraps); panels from y 377, 515 high; status 26.

- **Header**: eyebrow "`ALDERKEEP` · `BLACKSMITH`" (Hearth Home: "CINDER ISLE · HEARTH HOME"); title "Arms and *armor*", "Cloth and
  *thread*", "Goods for the *road*", "The forge of *Hearthforge*"; in the middle a box "Your purse" with the amount; "×" ("Close
  shop").
- **Toolbar**: **Buy · Sell · Reforge** (the last hidden in the General Store, Sell hidden in Hearth Home), then the description and
  the refresh text, then at the right, in Sell only, the bulk button.
- **Buy**: details left, list right (1 : 1.08). **Sell**: list left, details right (1.08 : 1). **Reforge**: list left, anvil right
  (1 : 1.25).

Descriptions (S 333–338) [ran]:

| Shop | Text |
|---|---|
| Blacksmith, castle | "9 weapons and armor pieces are on the racks. Staffs and wands are sold at the Magic Tower. Clothing is the Tailor's." |
| Blacksmith, town | "6 weapons and armor pieces are on the racks. Clothing is the Tailor's." |
| Tailor | "6 pieces of clothing hang on the rails." (4) |
| General Store | "8 wares for the road are on the shelves." (5) |
| Hearth Home | "9 Hearthforge weapons and armor pieces at 10% off. Its anvil reforges at 15% off and is the only one that takes masterworks." |

They stay the same in every tab and don't count what is sold out.

List titles: "On the racks", "On the rails", "On the shelves" (also Hearth Home), "Your pack", "On the anvil".

### 7.3 Rows

A row (S 245): picture 66 × 42, name in the rarity's colour (one line, cut with …), below it the rarity tag and "WEAPON ·
LONGSWORD · LV 20 · ONE AVAILABLE", the price, the button(s); a 4 px left edge in the rarity's colour. Sold out: 55 % opacity,
greyed.

- **Buy**: consumables " · ×`N` available" (also ×0), others " · One available" or nothing when sold out. Button: **Sold out**
  (disabled), **Cannot afford** (disabled), **Buy**. The price of Bloody Mary: "5 × Blood Crystal".
- **Carriage**, first row of the General Store's Buy tab: "Horse Carriage", "Transport · bought once · twice as fast on roads,
  half again as fast on open land", "5 Platinum", **Buy** / **Cannot afford** / **Owned**. It has no entry in the details panel.
- **Sell**: " · **★ Favorite**" when marked, " · ×`N` sellable", "`price` each"; **Sell one**, **Sell all (`N`)** on a line of their own.
- **Bulk button**: "Sell all non-favorites · `price`", title "Sell `N` non-favorited items for `price`. Equipped copies and items
  this shop cannot buy are kept."; disabled "Sell all non-favorites", "No eligible non-favorited items to sell here."
- Empty: "You have nothing this shop will buy." / "No stock is available."

### 7.4 The details panel

Follows the pointer: hovering or focusing a row shows it (S 252–259); at first the first row. A note on top, then the item's
ordinary details (the inventory's: `itemDetailMarkup` A 4490, ported in GM3), general goods with a drawing of their own.

- Buy: "Price `price`" + " · ×`N` in stock" for consumables, or "Sold out".
- Sell: "Sells for `price` each · ×`N` in your pack".
- Empty: "Nothing to sell here." / "Nothing on offer." ("Hover over an entry to see it in full." can't occur [read]).

### 7.5 The anvil

Left the list, right the stage: the anvil's drawing in the middle, the piece's name with tag and place, the main part's card over
the two others, and at the right "Cost", the amount, "15% off here" (Hearth), **Reforge**, the reason, "Take it off the anvil".
Hovering or focusing a part opens a card: material, "`Crossguard` by `Hellmade` · Rare", its effects; on the main one "The main part: it
never changes." An option's row: material, rarity, maker, effects, price, Choose.
The note while empty: "Reforging keeps the main part, level, rune slots and runes, and replaces the two other parts. Each changed part
costs three times its rarity's part price." (Hearth: "…part price, 15% off here.")

### 7.6 Keyboard and closing [ran]

- Opening puts the focus on "×"; Tab goes through header, tabs, bulk button, rows (each row is a stop) and buttons.
- Escape closes only while the focus is **inside** the window (S 547). Every purchase, sale and choice rebuilds the list, the
  focused button is gone, the focus is on the page, and Escape does nothing: Fault 7.
- "×" and the dark surround close it too; the focus goes back to the map's button. No focus trap [read].
- It closes itself when the hero is no longer there, or another character is loaded. Not at a stock change.
- No shortcuts within the window; the map's keys are off while it is open (M 1392).
- The clock **runs on** while a shop is open (M 1419–1435; GM4-5 keeps this).

### 7.7 Narrow windows [read]

Under 820 px the panels stand one over the other (CSS 3945–3957, 4136). Desktop only in the port.

---

## 8. The rooms

All 1,280 × 900 drawings (SVG), used as the whole window's background, placeholder art for the Tailor and both apothecaries
(B 1370; R1, P2). GP's GM6-1 (open) asks how the port shows them. [ran] = drawn and looked at (`out/room-01…12.png`).

### 8.1 How a room is made

- **Which** (B 1371–1377): Blacksmith and General Store by castle city or not; the Tailor one room everywhere; the Apothecary by
  castle city; Hearth Home = the castle smithy; the Institute = the Tower's.
- **Seed** (B 1394, 97): the text `variant|place id|region id|light label`. One stream, drawn in the order the room is built. The
  same key gives the same room each visit; the last 25 are kept.
- **What the seed decides**: each stone's and board's width and tint, cracks, what stands on the shelves (kinds, sizes, colours), the
  weapons on the board (sword 3 in 5, axe, mace), the bows' lengths and woods, bolts and garments' colours, flames' shapes, straw
  and stains, and for a person without fixed ones skin, hair and clothes' colours.
- **What it doesn't**: where anything stands, who is there, their poses, their number. Two castle smithies in one region differ in
  such details only; a region changes stone, wood and cloth.
- **Region materials** (B 24–40), each a set of stone, mortar, wood, beam, plaster, floor, cloth, trim: granite (the three Stoneveil
  regions), moss (Gloamfen, Verdigris, Duskpine), sandstone (Saffron, Deep Desert), redrock (Crimson Divide), limestone
  (Sunward), bloodstone, basalt (Cinder Isle), pale (Mirrormere), oak (all others: Alder Vale, Verdant Reach, Stormwake). The three
  new regions have none yet (GP-9).
- **Light by the time of day** (B 41–46): Daylight 6–18, Dusk 18–20, Dawn 5–6, Night (W 1071–1080) change the window glass, the
  view through the smithy's door, and whether daylight falls in; at Night a moon, no shaft. **In play it is always Daylight**:
  Fault 2.
- **Layers** (B 122–153), bottom to top: the scene; darkness over all (56–62 %) with soft holes where the lights are; hatching in
  the dark; the lights' warmth; fires and daylit openings on top of the dark; a vignette. Above it a second picture added to it
  (screen): glows, flames, sparks, steam. Over both, CSS darkens the top 220 px and the bottom.
- **Motion** (CSS 3792–3816): flames flicker (1.9 s), glows breathe (2.7 s), sparks (0.9 s), steam rises (5 s). **People don't move.**
  "Reduced motion" stops all.
- **The layout rule** (B 901–904; `old-game/Docs/Notes.md` ~124): the panels cover the part below y ≈ 350; faces, counters, racks
  and lights stand at y 130–360; nearer figures and the floor show faintly through the panels. Fire is drawn over everything, so
  nothing may stand before it.
- A room that fails to draw is hidden; the shop works on (B 1412–1415).

### 8.2 The seven rooms (x, y in the 1,280 × 900 picture; the floor starts at y 430–440)

**Castle city's Blacksmith**, `armsHall` B 975–1016, also Hearth Home. A stone hall. Four pointed recesses (x 128, 378, 902, 1152): crossed
swords behind a shield and two round shields; a board with four rows of weapons; five bows; crossed axes and shields. In the middle a
great pointed arch into the forge room: brick forge with fire, an anvil, a bald bearded smith hammering, sparks. A rose window over
it, four pillars, two banners (swords, anvil) in the region's cloth, two chandeliers of eight candles. Flagstones, two weapon
racks, two suits of armour. A long counter (x 330–950, y 350) with ledger, coins, a sword and a candle; behind it a bearded clerk
looking along a sword and a bald one. Eight visitors: a hooded one with a pack pointing, a long-haired one seen from behind, an old wizard with
staff and wide hat, an armoured one with a red beard, a knight trying a sword, a dark hooded one, a traveller with cloak and pack, a
porter with a box. Barrel, crate.

**Town's Blacksmith**, `countrySmithy` B 1018–1049. Timber and plaster over rough stone, ceiling beams. An open door (x 940–1150) with
hills, a tree and a fence outside, its light falling across the floor; a horseshoe over it. A wide brick forge with hood
(x 330), great bellows, a rail of tongs and hammers, two shields, herbs, scythe and fork. Earth floor. A steaming water barrel, an
apprentice at the forge, a big anvil with sparks, the bald bearded smith with raised hammer, a sleeping dog, a farmer with a basket. A
log pile, a chopping block with an axe.

**Castle city's General Store**, `grandEmporium` B 1051–1088. Board walls, a round-topped window, shelves to the rafters on both sides, two
lower ones, one with glowing potions, a ladder. A beam hung with herbs, lanterns, ropes, pots, sausages; a chandelier. Plank floor. A
counter (x 400–900) with scales, ledger, coins, candle, jars; the merchant with cap and beard, a clerk wiping. Seven people: a shop boy
reaching up, a hooded customer from behind, a woman with a basket, a pointing adventurer, a reader, an armoured one with folded arms, a
porter. Sacks, barrel, crates.

**Town's General Store**, `countryStore` B 1090–1111. Boards, a window, herbs, sausages, a pot; one shelf of five boards; two lanterns; an iron
stove with fire and pipe. An old keeper with a long beard; a counter (x 520–980) with a black cat, jar, candle, scales, coins. Two
barrels, two sacks, a customer with a basket, a pointing traveller, a dog.

**Tailor**, `tailorShop` B 1234–1249 (placeholder). Plaster, a window, four shelves of cloth bolts, a rail of nine garments, two lanterns,
planks, two dress forms (white, red), the tailor behind a counter (x 620–1000) with cloth and a candle. No customers.

**Castle city's Apothecary**, `apothecaryHall` B 1260–1273 (placeholder). Stone, a round-topped window, four shelves of glowing bottles, a row
of hanging herbs, flagstones, a great cauldron in the middle (x 640, radius 70) with green brew, fire and steam; the apothecary behind a
counter (x 780–1080) with two candles. No customers.

**Town's Apothecary**, `apothecaryShop` B 1274–1287 (placeholder). Plaster, a window, one shelf of bottles, the herbs, a lantern, planks, a small
cauldron (x 560, radius 44), the apothecary at a counter with a candle.

Later milestones' rooms in the same file: `towerSanctum` 1113 (Tower, Institute; GM7), `stormChapel` 1153 (GM13), `guildHall` 1308 and `guildTown` 1341 with
clickable objects (GM11).

---

## 9. What the port has already

At `458555d3`; GM5's session has more uncommitted.

| Old | In the port | Left out |
|---|---|---|
| E money | `Game.Data/Items/ShopRules.cs` | `spend`, bands, weights, sampler, window |
| the forge's making | `Game.Data/Forge/ForgeRules*.cs`: `Generate`, `GenerateCaster`, `GenerateArmor`, `GenerateMasterwork` (each with `Func<double> random`), part options, odds, ids, names, prices; oracle `forge-generate` | **reforging** (ARMS 1678, 1936, 3130) |
| `priceSilver`, sellable, offers | `Items/GameItem.cs`, `ItemRules*.cs` (`PurchasePriceLabel`, the availability texts); `item.*` and `forge.masterwork` `shop-offer`, `SoldAt` | what a shop sells and buys; the settlements' names in the texts (a seam of `ItemRules`, null until the world is there) |
| the pack, equipment, favourites, required copies | `Actors/ActorGear`, `ItemRules` | selling, `itemsSold` in use, replacing a copy |
| the item's details | `Game/Screens/Inventory/InventoryMarkup.cs` ("Sell price" line 397) | the note, the shop's rows |
| Consumables, Ingredients tabs | there, empty | no consumable record exists; GM5 and GM6 bring them; no "Use" button |
| Purse | the sheet's coins | |
| pictures of forged pieces | GM3's icons and models | traps, Camping Supplies, carriage, anvil |

**GM4's seams for GM6** (WORLD 1044): the clock's 6-hour event, `spend`, the carriage's state, the buttons' places in the map window, the
settlements with their kinds. **None exists in code today**: of GM4 only the weather (`Game.Data/World/Weather/`) is built. No regions,
settlements, clock, map window; no companions, no classes.

---

## 10. Hooks for later milestones

| Who | Needs from GM6 | Where |
|---|---|---|
| GM7 Tower, Institute | the window's layout, rows, note, details; the sampler for spells; the stock's place for `tower` and `spells`; the anvil with "institute"; discounts per place; runes in the Sell tab | T 30–419; S 126–137 |
| GM8 | counts: items sold (Salesman, old), **items reforged** (Smith 5: CLASSES 2366; Mastersmith 25: 2382), **bows and crossbows reforged** (Fletcher 3: 3083) | |
| GM8 | sale bonus: Salesman +20 %, Caravanist +10 % (2320), Con Artist +10 % (3210); buying: Caravanist −5 %, Con Artist −10 %, Financier −10 % for 7 days in one town (3553) | S 31, 269 |
| GM8 | reforging: Smith −20 % (2371) and once a day anywhere (2375), Mastersmith one rarity above the main part (2387) and one more rune slot (2389), Artificer −20 % keeping the enchantment (3711) | R 57, F 1816 |
| GM8 | Camping Supplies kept: Traveler 50 % (1779), Cartographer 20, Pilgrim 25 (1823), Camp Cook 20 (2763): 115 → 100; meals at camp (2762); Pilgrim after 60 km (1824) | M 1023, 986 |
| GM8 | the Blacksmith binds a weapon for a fee (2936) | a further service of the Blacksmith |
| GM8 | Nocturne Keep opens to Vampires, with Vampiric pieces | S 111 |
| GM9 | loot sold here; key items' `playerSellable` | |
| GM11 | companions: full at rest, hourly recovery, worn gear on the anvil; Treasure Seeker worn by one; their spell picker reads the settlement's stock | C 265, 499; R 23; A 487 |
| GM13 | Hearth Home = the shop window with kind "hearth" (stock S 32–43, −10 %, anvil −15 %, masterworks, no Sell); the Church's store on the same rows | S 25–43; CT 105–257 |
| GM15 | Exotics on Hearth Home's anvil: their unique material | F 1833 |
| GM16 | materials as items; −75 % per carried material (DG29–DG32); never sold at Blacksmith and Tailor; Camping Supplies in dungeons (DG10–DG12) | |

---

## 11. The old checks, function by function

Run as they stand on 2026-12-23 [ran].

| Function | Holds | Belongs to |
|---|---|---|
| `shop-browser.js` `runShopChecks` — **fails** at once ("Every catalogue item and generated Archived spell has a price"; it expects the catalogue before tasks 3–9) | still true: 5 Gold at the start; rest = 600 minutes and 25 Silver; stock kept within a window and new after 6 hours; quantities 3–6 and 2–4; half price; the equipped copy kept; a purchase refused without money | GM6 |
| | stale: counts 8 / 8 / 10 and 5 / 5 / 7, versions, 219 items, damascus ids, `map-spell-shop`, guaranteed potions (P3 moved them) | not carried over |
| | armour progression, artifacts' effects, caster weapons | GM3 (done) |
| | buying spells | GM7 |
| `bloody-mary-browser.js` `runBloodyMaryChecks` — **fails** (its old id) | always in Ravenwatch within the count; 5 crystals, refused with 4, money untouched; sold out until the next window; back after 6 hours; sold for half; nowhere else; false stock refused. It also expects "sold out" to survive a load: Fault 1 breaks that | GM6 |
| | ×1.5 against monsters and vampires, blood spells −15 %, the 40 % crit limit (removed) | GM5 |
| `shop-rework-browser.js` `checkReforgeRules` — passes | costs, options by rarity, no Outlaw or Vampiric, anvils, club refused, masterworks, tiers' handle limits, inks; fixed makers | GM6 (casters' use GM7) |
| … `checkShopsAndTailor` — passes | Crownspire 9 / 5 / 6 and Stonefoot 6 / 3 / 4; no clothing at the smith; who buys what; no anvil in the General Store; anvil lists pack and companions; paying and swapping an equipped and a companion's piece | GM6; the companion part GM11 |
| … `checkNewTraps` — passes | the five traps in battle; that they are for sale and `rarityWeight` favours rarer ones at higher levels | GM5; the sale GM6 |
| … `checkDoctorsOrdersHealing`, `checkDoctorsOrdersSources` | healing in battle | GM5 |
| … `checkInstituteOfMagic` — passes | the site GM4; window, stock, prices | GM7 |
| … `checkHearthHome` — passes | the site GM4; lock, stock 5 + 4 at 10 %, anvil 15 % | GM13, on GM6's window |
| … `checkOrnnInOldSaves` — passes | old saves | not ported |
| … `checkOrnnInGuildInformation` — passes | the guild's list | GM11, GM13 |

Each function runs in a fresh page with one anvil, so none can see Fault 3.

---

## 12. Faults

**1. Every load rolls all stock anew [ran].** `normalizeCharacter` (A 1412–1420) doesn't know the Tailor's list (task 3's) nor Hearth
Home's, so the stock is refused and made again. See it: open a shop, reload, open it: other goods; a bought masterwork is back; three
reloads gave three racks. A fault: the stock is saved to last six hours, and one can reload until a legendary piece lies there.

**2. The rooms are always lit by day [ran].** `lightLabel` (B 1390) reads `window.worldState`, which doesn't exist (`let` in `app.js`): at 3:00,
5:30, 19:00 and 23:00 the key says "Daylight". GP's GM6 text and GM6-1's reason ("the old rooms change with the time of day") rest on what the
code meant, not on what players saw.

**3. Anvils add up [ran].** Each kind of anvil is made once and listens on the same list and stage for ever (S 519–528, R 148–149), and all
of them work while any Reforge tab is open. After one visit to the Reforge tab of two of Blacksmith, Tailor and Hearth Home, until restart:
- the Blacksmith's list shows only the **Tailor's** pieces (the one made last draws last): metal gear can't be reforged there;
- after Hearth Home's, a Blacksmith reforges **masterworks** at **15 % off**;
- one click pays **twice** and reforges **two** copies (666 instead of 360 or 306); with one copy the first pays and the second
  says "That piece is no longer there." though it worked;
- at Hearth Home the window can show the full price without the discount.
Which one draws last is the one made last; every open anvil that takes the piece pays. Seen in both orders.

**4. Money from nothing with Treasure Seeker [ran].** From Level 80 (+100 %) a sale pays the full shop price; Hearth Home sells at 90 %, the
Institute at 85 %. Nine pieces bought at Hearth Home for 99,045 sold in Emberhaven beside it for 110,050: +11,005, every six hours (with Fault 1
at every load). The limit (M13) forgot the discounted shops. The approved classes' bonuses reach the same without the artifact: −25 %
buying and +40 % selling at Hearth Home, 0.675 against 0.7.

**5. The options of the anvil are squeezed [ran].** They have no picture, so their text falls into the picture's 66 px column with 310 px empty
beside it: rows 154 px high, three to a screen, of up to 102.

**6. Two equal weapons, one reforged [ran].** Both hands take the new id, the pack has one new and one old. The hero (or companion) fights with
two reforged swords for one price, and the old one can be sold. It survives a load.

**7. Escape stops working after a purchase [ran].** See 7.6. The same after selling and in the anvil's list. Nor does it close the map behind.

**8. Two prices for one thing [ran].** Hearth Home: note "Price 9 Gold · 54 Silver", below it "Shop price 10 Gold · 60 Silver". Selling with a
bonus: "Sells for 18 Gold · 84 Silver each", below "Sell price 15 Gold · 70 Silver" (A 4533 ignores the bonuses).

**9. Too poor to rest, no word of it [ran].** The button vanishes; at 0 HP the map says "Rest here if you are in a settlement." with no way
to. Not a dead end: the clock gives 5 % an hour, and shops still open.

**10. The room's seed holds the light [ran].** Were Fault 2 mended alone, a town's room would change with the hour: of 1,091 pieces of a General
Store drawn by day and by night 514 are the same.

**11. Selling doesn't ask for a pending encounter [ran]**; buying does (S 474 against 462). Hardly reachable: the shop can't be opened then.

**12. The favourite mark outlives the last copy sold [ran].** Buying with crystals and reforging clear it (S 455, R 43), selling doesn't; a later
equal piece is a favourite already. "Looks odd."

**13. "Sell one" sells a favourite without a question [ran]**, while "Sell all" warns. The text on marking says "All copies are protected from Sell all
non-favorites." "Looks odd."

**14. Stock changes under the open window [ran].** At 06:00 and so on the racks change while one reads, with no word; a click meant for one piece can
meet another. "Looks odd."

**15. The refresh text can't be read [ran].** `#shop-refresh` keeps its paper colour, dark brown on the dark room (CSS 2350 beats 3906).

**16. Texts that don't fit.** Resting says "HP … fully restored" to a race that can't be healed, and restores such a companion [ran; the Undead can't be
played]. The sold-out refusal speaks of coin [read]. Hearth Home's list is titled "On the shelves" [ran]. The descriptions count what is sold
out [ran].

**17. Camping Supplies grow rare with the level [ran].** 22 % of town stocks at Level 100 (3.5). "Looks odd": the only goods of the road every hero
needs, pushed out by legendary traps.

**18. A piece whose stock can't be filled** (`forgeDistinct` giving up) would be rolled anew at every look [read; not seen].

---

## 13. Questions for the user

GM6-1 (rooms live or as pictures) and GM6-2 (sounds) are in GP already. GM6-1's recommendation says "the old rooms change with the
time of day": they were meant to, but no player ever saw it (Fault 2). The user should know that when answering.
Whether stock lasts through a load is answered by GP ("made … when first opened in a 6-game-hour window and saved"): the old game's reroll
(Fault 1) is not to be carried over.

1. **Buying cheap at Hearth Home or the Institute and selling dearer** (Fault 4; with the approved classes' bonuses also without the
   artifact): (a) a sale never pays more than the hero would now pay for such a piece at the cheapest place, all discounts counted
   **[recommended: never a gain, and every bonus still counts up to there]**; (b) a fixed limit, no sale above 60 % of the shop's price (this
   also closes it for the coming classes, but takes most of Treasure Seeker's sale bonus); (c) leave it.
2. **When new stock comes while a shop is open:** (a) the open shop keeps its goods until it is closed **[recommended: nothing changes
   while one reads or clicks]**; (b) it changes at once with a message; (c) it changes silently, as today.
3. **Too poor to rest:** (a) the button stays, disabled, with the reason "You need 25 Silver to rest here." **[recommended]**; (b) hidden, as
   today.
4. **Camping Supplies in the General Store:** (a) always there, beside the drawn kinds **[recommended: every hero needs them, and the
   approved classes and dungeons build on them]**; (b) drawn like the rest, rare in towns at high levels, as today.
5. **"Sell one" on a favourite:** (a) asks first, as "Sell all" does **[recommended]**; (b) sells at once, as today; (c) favourites can't be sold
   until unmarked.
6. **Two equal pieces, one worn, on the anvil:** (a) two entries, the worn one and the spare, and exactly the chosen one is reforged
   **[recommended: it also mends Fault 6]**; (b) one entry, the spare first, as today.
7. **What counts as "an item reforged"** for the approved Smith (5), Mastersmith (25) and Fletcher (3 bows): (a) each paid reforge, companions'
   gear included **[recommended: simple to follow]**; (b) each piece once, so changing one piece five times counts once.

---

## 14. How to test what

| Part | How |
|---|---|
| Purse, bands, weights, sampler, window (E) | plain Node; an oracle module beside `item-helpers.cjs` |
| Reforge rules (F 1787–1873) | plain Node, the module's own exports; beside `forge-generate.cjs` |
| Stock with its draws (S 102–146) | `shop.js` needs the page (its elements at load, S 8); the client with a seeded `Math.random`, as `probes/a2.js`; the order of draws can be logged. `where: "client"` in `oracle.cjs` |
| Sale price with bonuses, sellable copies | client; the pure steps in Node once written out |
| Buying, selling, replacing, rest, camp | client: set the hero, click, compare purse, pack, texts |
| The window | `game-shop` (Blacksmith, castle, Buy) exists; add Sell, Reforge with an option list, General Store, Tailor to `Reference/game-capture.js`; the rooms masked; the clock and the seed fixed as there (0x5eed) |
| The rooms | no reference; by eye, against Blender's render of the stage |

**In a cloud session now** (no GPU, no approvals, GM4's towns and clock not there): `spend`, bands, weights, sampler, window; reforging in full with its
oracle; the stock's making and checking for a given settlement kind, level, region and random source; sale rules; the save's record of the stock; the
window itself (buy, sell, reforge) opened by a test on a made-up settlement, with a plain dark background; the General Store's nine records once GM5's
consumable record exists.
**Has to wait**: the map's buttons, rest, camp, the clock's window, the carriage (GM4 B, D); the rooms, the anvil, traps, goods (Blender and the user's eye);
companions' gear and Treasure Seeker on them (GM11).
