# The old game's magic, places and windows: the Magic Tower, the Institute, the spell book, the Tier 10 scenes (GM7)

A snapshot of 2026-12-25, written for GM7's design by a read-only worker from the old game and the port at commit `f1263de7`. GM7's design wins
where they differ, and its answers to the questions at the end. The rules of casting, the spells' data and the summons are other
surveys' parts; here only where a window, a picture or a sound needs them. The scripts and pictures it names were the worker's scratch and aren't kept.

**How to read the line numbers.** A letter names the file in `old-game/scripts/`, the number is its line:
T = `magic-tower.js` (473 lines), S = `shop.js`, E = `shop-engine.js`, F = `forge-engine.js`, A = `app.js`, K = `companions.js`, KD =
`companion-sheet-details.js`, C = `combat.js`, V = `tier10-cinematics.js` (90), X = `battle-effects.js` (563), BS = `battle-stage.js`, B =
`scene-banners.js`, M = `map.js`, CSS = `old-game/styles.css`, HTML = `old-game/index.html`. PLAN = `engine/Docs/Engine-Plan.md`, GP =
`engine/Docs/Game-Plan.md`, TOWNS = `engine/Docs/Game/Towns.md`, COMBAT = `engine/Docs/Game/Combat.md`, TRADE = `towns-trade.md` beside this
file, AUG = `engine/Docs/Port-Tasks/12_Spell_Rework/Spell-Augmentation.md`.

**Marks.** **[ran]** = seen happening in the unchanged old code (its headless client); **[read]** = read only; **[unsure]**. A section's mark holds
for every line of it unless a line has its own. Decisions are quoted by number (R = task 3, SP = task 12, WX = task 15, GM6-n = TOWNS).

**How it was checked.** Four scripts in the old game's headless client (`engine/Tools/Scripts/chromium.sh old-game/test-client …`, Electron under
Xvfb): both venues with their stock, messages, fitting, removal and sales; the spell book and its Use; companions; the Tier 10 vignette in both battle
views; eleven pictures at 1440 × 950 and one at 820 × 620. Five of the old checks run as they stand (section 11). Prices and runes computed from the data in Node.

## 0. The parts at a glance

| Part | Old file | Opened by | In the port today |
| --- | --- | --- | --- |
| Magic Tower, five menus | T | the map's button, key W, in a castle city | its staffs, wands and spells are drawn (`StockMaker`) and nowhere shown |
| Institute of Magic, five menus, the same window | T | the map's button, key I, on its island | its anvil's rules (`ForgeAnvil.Institute`), the factor .85; nothing else |
| Spell book, with its Dev Mode catalogue | A, HTML 334–392 | the sheet's tools | a button that is off (`SheetMarkup.cs` 195) |
| Companions' spells: list, picker, details | K, KD | a companion's sheet, "Training & abilities" | nothing (companions: GM11) |
| Spell picker in battle | C 6280–6345 | "Spells" on the turn | the picker's frame, `FillPicker` with `_items` false (COMBAT 1640) |
| Tier 10 vignettes, 12 | V, CSS 1491–1545 | by themselves, only in the "classic" battle view | nothing |
| Spells on the battle stage | X, BS 526–538 | by themselves, in the "stage" view (the default) | nothing for spells; `StageEffects` can carry them |
| The tower's room | B 1113–1147 | behind the window | none; the function and script for later rooms exist (TOWNS 1348) |
| Spell Augmentation | none: only the port gets it (SP1, SP25) | | nothing; section 10 |
| Sounds of magic | none | | none; 12 reactions have theirs |

---

## 1. State

### 1.1 What is saved [read; the loads ran]

| Field | Meaning |
| --- | --- |
| `knownSpells` (A) | the hero's spell ids in the order learned; a companion's in `companions[i].character.knownSpells` |
| `shopState.locations[<settlement>].tower` | six staffs and wands, `{ id, quantity }`, quantity 1 or 0 |
| `shopState.locations[<settlement>].spells` | twelve spell ids. A learned one stays in the list and reads "Known" |
| `shopState.locations["institute-of-magic"]` | `{ tower: 6, clothing: 6 + Doctor's Orders, spells: 12 ids }` |
| `inventory` | runes are items (`rune-cinder`), one entry per copy; a fitted rune is part of the weapon's or armour's id (`…-s3hef`) |
| `favoriteItems` | a mark on an id, runes too |
| `pendingClassSpellChoice`, `completedClassChoices` | a class's free spells still to be chosen (GM8) |
| `summonSpellsUsed`, `summonSpellsUsedByElement`, `classProgress.summonCasts`, `boundFamiliar` | counters and state of classes (GM8) |

Not saved: the open window, the venue, the menu, the piece in the circle, runes placed but not fitted, the spell book's filter. Nothing of
Augmentation exists. A spell's id the game no longer knows is dropped at load (A 2747–2753). Each purchase, sale, fitting, removal and unlearning saves at once
(T 58–65, A `saveCharacter`).

### 1.2 What a load does [ran]

`normalizeCharacter` (A 1406–1421) keeps of each place only `blacksmith`, `general`, `tower`, `relics`, `spells`, `apothecary`. The settlement loses `tailor` and the
Institute `clothing`, so neither is valid any more and **both are drawn anew at the next look**: fault 2.

### 1.3 When a tower's goods are made anew

The window of 6 hours is the shops' (TRADE 3.1); the port has 12 (GM6-3). When it ends, all goods everywhere are dropped, the Institute's too (T 72: `Shop.normalize`).
`validStock` (S 193–221) checks the settlement's: twelve different spells, all still teachable at the hero's level, at most one of them "early". The
Institute's own check (T 73–77) looks at its six casters and seven clothes and **not** at its spells.

---

## 2. Places

### 2.1 Magic Tower [ran]

- One in every castle city (`kind === "Castle city"`), in no town. The old game has 11; the port 14 with the new regions' (GP, GM4-9b). It has no spot of its own on the map: it is a button
  of the settlement (M 609–611, HTML 760–780), between Tailor and Adventurers Guild.
- Shown when the hero stands in the castle city, the map isn't locked (battle, waiting encounter) and nobody travels. **HP isn't asked**: at 0 HP the button is there. (TRADE 4.1 says the Tower asks for HP; that is wrong.)
- Title: "Buy staffs, wands, spells and runes, and fit runes in `Lakespire`"; hidden and off elsewhere, "Magic Towers stand in castle cities".
- Nocturne Keep is a castle city: its tower is only for Vampires, like its shops, and may have Vampiric pieces (S 111).

### 2.2 Institute of Magic [ran]

- A site (`world-region-data.js` 218–228): id `institute-of-magic`, radius 46, an island in the middle of Mirrormere's lake, a bridge west to the ring road, safe from encounters (R10). Its map icon is a
  domed tower (M 376–379). The model of island and bridge is GM4's C6 (`World.md` 1332).
- Button "Institute of Magic", key I (R23), shown on the site; here HP over 0 **is** asked (M 614). Its tooltip is only "Institute of Magic · Shortcut: I", with no sentence of what is there.
- There is no settlement here: no shops, no rest, no tavern. `WorldRules.settlementAt` gives nothing, so whatever asks for a settlement (companions' learning: fault 19) finds none.

### 2.3 Open and close [ran]

`MagicTower.open("tower" | "institute")` (T 423): refused in battle, before a waiting encounter, on a journey; begins with Staffs & Wands, an empty circle, no message, focus on "×". `render()` closes it by itself when the
hero no longer stands there. "×", the dark surround and Escape close it; the focus goes back to the map's button.

---

## 3. Rules

### 3.1 The tower's goods [ran]

| Shelf | How many | How they are made |
| --- | --- | --- |
| Staffs and wands | 6 | `ForgeRules.generate({ level, source: "shop", casterShare: 1, allowVampiric })` at the hero's level, different ids and names (S 137) |
| Spells | 12 | below |
| Runes | all 24, without end | nothing is drawn |

All of a settlement's goods are made together at the first look at any of its shops (TRADE 3.2, draws in order: 3.6); the Tower's come last.

**The twelve spells** (S 128–135, E 57–92):
1. Which may be there: `catalogueAvailable` isn't false (381 of 388) and the hero's level is at least the tier's, max(1, (tier − 1) × 10): tier 1 from level 1, 2 from 10, 3 from 20 … 10 from 90.
2. Drawn without repeats by tier: a tier in the level's band weighs 30; below it 12 / (distance); above it 3 / 3^(distance − 1); tier 10 always 0.1. Bands: levels 1–15 tiers 1–2, 16–30 3–4, 31–60 5–6, 61–90 7–8,
   91–100 9–10. (So at level 34 most are tiers 3–4: 5 needs level 40.) A tier drawn, then one of its spells by equal chance.
3. With 10 % one **early** spell takes the **last** place: a tier whose level is above the hero's by at most 10; were it tier 10, only with another 3 %. Seen in 33 of 300 towers at level 34, always the twelfth. Nothing on it says that it is early,
   and once learned it can be cast at once: only the shelf asks for the level, never the cast.

The port draws exactly so (`StockMaker.DrawSpells`: `HigherSpellChance` 0.1, `TenthTierChance` 0.03). The early spell's chance and place are held by its tests.

### 3.2 The Institute's goods (T 70–89) [ran]

- 6 staffs and wands, 6 pieces of clothing (robe, coat, garb), each with an Institute main part (`maker: "institute-of-magic"`), at the hero's level; and **Doctor's Orders** as the seventh piece, a white
  robe masterwork forged at the hero's level when the stock is made (R11: "at the buyer's level when bought"). One of each.
- 12 spells drawn as above, **without** an early one (0 of 60 stocks).
- Drawn with `Math.random`, own entry in the save. No runes and no selling here (R9).

### 3.3 Prices

| What | Tower | Institute | Where |
| --- | --- | --- | --- |
| Staff, wand | its price | × 0.85, rounded | T 26–33 |
| Clothing | not sold | × 0.85, rounded | |
| Doctor's Orders | not sold | 30 Platinum, always | T 30, 90 |
| Spell | its price less the hero's class discounts, floored | that × 0.8, rounded | A 2409–2436, T 102 |
| Rune | 12,000 (rare), 18,000 (epic) | not sold | F 262, 771 |
| Fitting a rune | a quarter: 3,000 / 4,500 | × 0.8 of the sum: 2,400 / 3,600 | T 203, F 262–263, 772 |
| Removing runes | three times: 36,000 / 54,000 each | × 0.8 of the sum: 28,800 / 43,200 | T 204, F 264, 773 |
| Selling a rune | half its price (the shops' rule with its bonuses) | not bought | T 149–169 |
| Reforging a staff or wand | not here | full price, no discount | T 418 |

**Spell prices** in Silver (381 spells):

| Tier | Spells | Lowest | Middle | Highest |
| --- | --- | --- | --- | --- |
| 1 | 49 | 600 | 700 | 900 |
| 2 | 48 | 1,300 | 1,470 | 1,600 |
| 3 | 49 | 3,000 | 3,300 | 4,000 |
| 4 | 49 | 5,500 | 6,000 | 6,800 |
| 5 | 54 | 8,300 | 8,800 | 10,000 |
| 6 | 36 | 11,200 | 11,700 | 13,000 |
| 7 | 36 | 17,000 | 17,500 | 32,000 (Control Weather) |
| 8 | 24 | 23,000 | 25,000 | 27,000 |
| 9 | 24 | 33,000 | 35,000 | 37,000 |
| 10 | 12 | 65,000 | 65,000 | 65,000 |

The seven creatures' spells have price 0. The 168 new spells and the reworked ones take theirs from task 12's drafts.

### 3.4 Buying, learning, selling [ran]

Each act is refused quietly in battle, on a journey or elsewhere (`blocked`, `towerHere`). Buttons that can't be paid are off and read "Cannot afford", so the "not enough coin" messages are seen only when
money went in between.

| Act | Message (green when done, red when refused) |
| --- | --- |
| Buy a staff, wand, clothes | "`Name` purchased for `1 Platinum · 10 Gold`." / "You do not have enough coin for that purchase." |
| Learn a spell | "`Tidal Rupture` learned for `1 Platinum · 12 Gold`." / "You do not have enough coin to learn that spell." |
| Buy a rune | "`Rune of Muscle` bought for `1 Platinum · 20 Gold`. It waits in your pack until it is fitted." / "`Rune of Muscle` costs `…`." |
| Sell one rune | "Sold 1 rune for `…`." No question, a favourite too |
| Sell all copies of one | asks "[This rune is favorited. ]Sell all `3` copies of `Rune of Heft` for `…`?" → "Sold 3 runes for `…`." |
| "Sell all non-favorites · `price`" | asks "Sell all `N` non-favorited runes for `…`? Favorites are kept." |
| Nothing to sell | "Those runes cannot be sold." |

A learned spell stays in its row, faded, its button "Known". Only the hero learns here; companions learn on their own sheets (section 6).

### 3.5 Unlearning

Only from the spell book and a companion's sheet, for nothing, at any place, not in battle. It pays nothing back; learning again costs the full price. The port adds: ranks reset with half of what they cost paid back (SP13).

### 3.6 Runes [ran in Node]

| Runes | Rarity | On a weapon | On armour |
| --- | --- | --- | --- |
| Muscle, Heart, Brain, Reflex, Knowledge, Wit, Accel, Fortune | rare | Secondary scaling becomes Strength, Vitality, Mind, Dexterity, Intelligence, Wisdom, Speed, Luck | Armor scaling becomes the same |
| Tarot, Cinder, Humidity, Basalt, Breeze, Charge, Still | rare | 50 % of the weapon's damage is dealt as Basic, Fire, Water, Earth, Wind, Lightning, Ice damage | +25 % resistance to it |
| Day, Night, Gaia, Beyond, Crimson | epic | the same for Holy, Dark, Nature, Death, Blood | +25 % resistance to it |
| Heft | rare | +15 % armor pierce | +15 % armor |
| Precision | rare | +15 Accuracy | +15 Evasion |
| Vital Hit | rare | +8 Crit Rating | −8 Crit Rating for attacks against you |
| Empower | rare | +5 % final power | +5 % total armor |

- **Slots** (F 317–321, counted over 1,500 pieces a level): from level 40 one, 60 two, 85 three on weapons, armour two at the most; 4 % have one more, rarely two, so that a piece below level 40 can have one. **Staffs and wands never have a slot.** Cherubim has four.
- **What excludes what** (F 753, 933): on a weapon one rune of each group, and all twelve elements are one group; on armour different elements side by side, every other group once. Reasons in the code, never shown: "No empty rune slot", "A rune of this kind is already slotted", "This rune is already slotted".
- **Fixed runes** of masterworks take no slot, can't be taken out and count for the exclusion: Tidepiercer (Humidity), The First Comet (Basalt), Peace and Balance (Breeze), Kugelblitz (Charge), Avalanche (Still).
- Many runes change the piece's name, price and rarity look, since all three are worked out from its parts and runes.

### 3.7 Fitting and removing (T 173–259) [ran]

1. The middle of the circle opens the list of pieces: everything in the hero's pack with at least one slot, one row for each id ("×2"), worn ones marked "Equipped". Not what companions wear (the anvil takes that, R4).
2. A piece goes into the middle; its fitted runes and empty slots stand on the ring. Another piece can replace it at any time; runes placed are then only taken back.
3. An empty slot opens the list of the hero's runes that go with the fitted and the placed ones. Clicking a row or "Place" lays one there: "Rune of Cinder placed. Fit it to bind it to the longsword." A click on a placed rune takes it back.
4. "Fit rune · 30 Gold" or "Fit 2 runes · 60 Gold" pays, takes the runes from the pack, and the piece becomes another item: "2 runes fitted for 60 Gold. It is now the Radiant Piercing Steel Longsword." The circle is empty again.
   Refusals: "Those runes no longer fit.", "Fitting costs `…`."
5. "Remove all runes · 7 Platinum · 20 Gold" asks "Remove all 2 runes from the `…` for `…`? The runes return to your pack." and says "2 runes were removed for `…` and returned to your pack." The piece stays in the circle.
   One rune alone can't be removed.
6. The favourite's star goes to the new piece; a favourite rune is used without a question.
7. The new id replaces one copy in the pack. Are fewer old copies left than worn, **every** hand and the armour that wore the old id wear the new one: fault 3.

### 3.8 The Institute's anvil [ran]

The shops' anvil (TRADE 5) with kind "institute": only staffs and wands, the pack's and the companions'; the main part never changes; the handle as fine as the jewel's or gem's tier allows (R6: Lesser up to uncommon, Regular up to epic, Greater up to
legendary), any ink as inscription; three times the part's price; no discount. Refused elsewhere: "Staffs and wands are reforged at the Institute of Magic."; here: "The Institute reforges staffs and wands only." Clothing isn't reforged here but at a Tailor's.

---

## 4. The tower's window

### 4.1 Frame and texts [ran, pictured]

The shops' hall (TRADE 7.2): 1280 × 900 at 1440 × 950, the room as its background, header, a line of tabs, then the panels from y 377 (515 high), the message line. Ids `magic-tower-*` (HTML 850–880).

| | Magic Tower | Institute |
| --- | --- | --- |
| Eyebrow | "LAKESPIRE · MAGIC TOWER" | "MIRRORMERE LAKE · INSTITUTE OF MAGIC" |
| Title | "The Magic *Tower*" | "The Institute of *Magic*" |
| Tabs in order | Staffs & Wands, Spells, Runes, Rune Fitting, Sell Runes | Staffs & Wands, Spells, Rune Fitting, Robes & Clothing, Reforge |

| Tab | List title | The line beside the tabs |
| --- | --- | --- |
| Staffs & Wands | "Staffs and wands" | "Forged spell staffs and wands, made at your level." |
| Spells | "Spells" | "Spells the tower's masters can teach you." |
| Runes | "Runes" | "Every rune, carved to order. Runes go to your pack until they are fitted." |
| Rune Fitting | "Rune fitting" (or what is chosen, 4.4) | "Fitting costs a quarter of each rune's price. Removing a piece's runes costs three times their prices and returns them to your pack." |
| Sell Runes | "Your runes" | "The runecarvers buy runes back at half price." |
| Robes & Clothing | "Robes and clothing" | "The Institute's tailored robes, coats and garbs at 15% off, and Doctor's Orders, its healers' masterwork robe." |
| Reforge | "On the anvil" | "The Institute reforges staffs and wands: a new handle (as fine as the jewel's or gem's cut allows) or a new inscription." |

Under it, in Staffs & Wands and Spells only: "Stock refreshes at Day 1 · 12:00". In Sell Runes the bulk button stands at the right.
The purse stands in the header's middle ("Your purse", "4998 Platinum · 88 Gold"). The same sentences serve both venues, though the Institute has its own prices: fault 9.

### 4.2 Staffs & Wands, Robes & Clothing [ran]

Details left (584 wide), list right (630), rows 93 high. A row: picture, name in the rarity's colour, rarity tag, "Weapon · Spell Wand · Lv 85 · One available" (clothes "Clothing · Coat · …"), price, **Buy** / **Cannot afford** / **Sold out** (the row faded). Details: a note "Price `…`" above the
item's usual details (its own "Shop price" line again, in capitals). States: full, one bought, too poor, all sold.

### 4.3 Spells [ran]

A row: a ring with "✧" in the element's colour (the same sign for all), the name, "Water · Tier 6 · Damage" (tier 10 "Tier 10 · Mythical"), the price, **Learn** / **Cannot afford** / **Known** (faded). Details: the note "Price `…`" or "Already known", then the spell's details as in the spell book (5.2).

### 4.4 Rune Fitting [ran]

List left (540 wide), circle right (674 × 515, dark blue ground `#0d0b14`). The list has three contents:

| When | Title | Rows, or the sentence |
| --- | --- | --- |
| nothing chosen | "Rune fitting" | "Click the field in the middle of the circle to choose a weapon or armor piece." With a piece: "Click an empty slot on the ring to choose a rune, or the middle of the circle to change the piece." |
| the middle clicked | "Weapons and armor with rune slots" | picture, name, tag, "Longsword · Lv 85 · ×2 · **Equipped**", a small diamond for each slot (filled or not), **Choose**. None: "None of your forged weapons or armor has a rune slot. Pieces forged at level 40 and above carry them; rarely, lower ones do too." |
| an empty slot clicked | "Runes for this slot" | picture, name, tag, "Elemental rune · ×2 owned", its effect on this kind of piece, "Fit 30 Gold", **Place**. None: "You own no rune that fits this slot. Buy runes in the Runes menu." |

A piece's row shows a small window of its numbers beside the pointer (300 wide, T 323–338): maker and level, name, up to six values, each rune's effect, "Empty rune slot".

**The circle** (T 261–292, CSS 3962–3993): 380 px at most, 220 at least. An outer ring of two circles (radius 190 and 170 of 200) with 48 ticks, turning once in 80 s (still with "reduced motion"), light blue `#8fd6ff`; inside a hexagram (radius 128) and a circle (84), violet `#c8a0ff`,
both with a glow. In the middle a round button (40 %): "Choose a piece", dashed; with a piece its picture and a border in its rarity's colour. The slots (17 %) stand on 37 % of the radius from the top on, evenly, clockwise; two slots: top and bottom.
- Fitted: violet border, the rune's sign; tooltip "Rune of Heft · +15% armor pierce". Can't be pressed.
- Empty: dashed light blue, "+"; chosen: brighter.
- Placed, not fitted: golden border `#ffd47a`, the rune's sign.
- Above the circle "Remove all runes · `…`" (red, only with fitted runes), then the piece's name and "Longsword · Lv 85 · 1 of 3 rune slots fitted"; below "Fit rune · `…`" (light blue). Too poor: off, tooltip "Cannot afford".
There is no animation when a rune is fitted, and no sound. The user's first wish for a sound at all was "sound when a rune is slotted" (PLAN 1987, 2448; GP 2721 gives it to GM7).

### 4.5 Runes, Sell Runes, Reforge [ran]

- **Runes:** 24 rows in the order of 3.6; picture of a carved stone with its sign in its colour (`forge-art.js` 789–822, 24 signs), name, tag, "Elemental rune · ×1 owned", "Weapons: …", "Armor: …", price, **Buy** / **Cannot afford**. Details "Price `…` · ×1 in your pack", then
  "Tower price", "Sell price", "On weapons", "On armor", "Fitting fee", "Removal fee" and "A carved elemental rune, ready for a runecarver to fit into a forged weapon or piece of armor."
- **Sell Runes:** the shops' selling rows ("Sell one", "Sell all (3)", ★ Favorite). Details "Sells for `…` each · ×3 in your pack". Empty: "You carry no runes.", details "Nothing here yet.", the bulk button off.
- **Reforge:** the anvil's page as in the shops (TRADE 7.5), "Click the anvil's free slot to choose a piece."

### 4.6 Keyboard and behaviour [ran]

Opening puts the focus on "×". Each purchase writes the list anew, the pressed button is gone, the focus is on the page, and **Escape does nothing** any more: fault 1. No key for a tab. Choosing a tab empties the list's choice and the message but keeps the piece in the circle
and the placed runes; closing loses them. When the shops' goods change, an open tower is drawn with the new goods and says nothing: fault 17.

### 4.7 Small window [ran, pictured at 820 × 620]

Under 820 px list and circle stand one over the other. The circle needs 360 px and has 148: it is drawn over the panel's edge, **its top slot covers the button "Fit rune · 30 Gold"**, and its lower half lies below the window, reached only by scrolling the whole hall: fault 15.

---

## 5. The spell book

### 5.1 The window [ran, pictured]

Opened from the sheet's tools ("Spell book, Known spells & casting"). A leather header "ARCANE ARCHIVE", "Spell *book*", "Active Mana 17 / 17", "×"; below a line "388 spells loaded from spells.json" and "↻ Refresh file" (the browser's, not carried: GM3-P38);
two halves on parchment, 940 wide at most, 520 high: left "KNOWN SPELLS, Your *repertoire*", the filter **All · Damage · Support**, the list, a message line; right the details. In Dev Mode a "+" opens the catalogue (HTML 375–392: search, every spell not known with its price, **Add**).

- **A row** (A 2549): a left edge in the element's colour; name; "Fire · Tier 1 · Damage · 10 MANA"; **Use** (off without enough Mana, no reason given), **Unlearn**.
- **Order:** as learned. No sorting, no search, no element filter. Every summon stands under Support, since the data knows only Damage and Support.
- **Empty:** "No spells learned yet. Visit the Magic Tower of a castle city to learn one."; with a filter "No damage spells known."; in Dev Mode "No spells learned yet. Use + to add one from the catalogue."
- **Unlearn** asks "Unlearn `Fire Bolt`? You will need to learn or purchase it again." → "`Fire Bolt` unlearned".
- The details show on pointing or focusing a row; at first "✧ Hover over a spell to reveal its details."
- Escape closes it (A 5922).

### 5.2 A spell's details (A 2503–2533) [ran]

"SPELL DETAIL", the name, a pill with the tier; badges for element and type; **Mana cost**; **Shop price** (with the hero's discounts); Base power, Primary stat, Secondary stat, **Power**; the description with its numbers put in. The parchment takes the element's colour (CSS 1141–1231).
**Not there:** Action points, chance, how many turns, whom it hits, what it costs to raise. The picker in battle shows Mana and AP; a companion's page shows AP too.

Element colours, light and dark mode (CSS 1242–1253, 1307–1318): Basic `abc5d6` / `b9d5e6`, Fire `cb554c` / `e47a70`, Water `4c75a5` / `79a2d1`, Holy `c59b3c` / `e0bd5c`, Lightning `8fd3ff` / `9cddff`, Blood `dc143c` / `f0445f`, Dark `000000` / `f5f5f5`, Ice `ffffff` / `ffffff`,
Earth `8b4513` / `b87945`, Wind `2e8b57` / `68c18b`, Nature `1f5d36` / `3f7d4d`, Death `75617f` / `b18bc2`. They differ from the stage's palettes (8.1).

### 5.3 Use outside a battle (`useSpell`, A 2615–2649) [ran]

- In battle: cast through the battle, only on the hero's turn, else "Spells can only be cast during your combat turn".
- Outside: spells of a creature ("… can only be cast by its designated creature"); all with an effect for a battle only (stat changes, stuns, summons, Mana gifts, cleansing) and all aimed at "all enemies" or "a friendly target" → "`Lesser Heal` can only be cast during combat".
  Every healing spell is among these. Not enough Mana: "Not enough Mana to use `…`".
- What is left, **199 of 381** spells (all 143 of the Damage spells aimed at one, 56 Support), spends its Mana and does nothing else: "`Fire Bolt` used · 12 Mana spent". Control Weather takes 160 Mana and changes no weather.
  So GP's "Use outside battle for healing and the like" was never true: fault 5.

### 5.4 What a battle's picker adds (C 6280–6345) [read]

"Choose a spell", "`5` AP remaining · `120` Mana · `Goblin` targeted"; rows "`36` Mana · 3 AP", the description, **Cast** or a reason: "Choose an enemy", "Choose yourself or an ally", "Summon already active", "No defeated enemy", "Not enough AP", "Not enough Mana", "No usable effect".
A second button with Lament ("Lament: +1 target (+50% Mana)"). Golden Apex asks for "Starlit Sweep" or "Unbound Zenith", Control Weather "Choose the weather" with each weather's numbers. Empty: "No spells learned yet."

---

## 6. Companions' spells

In "Training & abilities" of a companion's sheet (K 262–300, KD), part "SPELLS, Known repertoire", "1 known", **Open spell book**. Each spell: name, "Fire · Tier 1", description, "Power 12 · Mana 11 · 3 AP", **Full spell details**, **Unlearn** ("Unlearn `Fire Bolt` for `Mira Fenwick`?").

**Learning:** "Learn at a castle city's Magic Tower", a selection with "`Prism Aegis · 1 Platinum · 75 Gold`" for each spell of the Tower where the party stands (the Tower's goods, not the picker's own), **Browse available spells** (a dialog with search, sorted by name), **Learn spell**. Dev Mode: every spell of the game, "Teach · Dev Mode",
free, the seven creatures' ones too, "· 0 Silver". Messages: "That spell is not taught at this Magic Tower.", "Not enough coin to learn that spell."; learned: no message.
The price has the **companion's** class discounts and the party's (K 135–142). The hero's purse pays.

Two dialogs of their own (KD 68–115): "Learn a spell" and "Spell book" (search, details, "No eligible entries match your search"), both with a focus trap and Escape that work.

**Seen** (hero level 34, companion level 5) [ran]: the companion is offered every tier the hero may learn, up to tier 9 with a level 90 hero, and can learn it; the hero couldn't at level 5. The description shows "[X]" where the number belongs. At the Institute the list is empty and
**Learn spell** is off, "Visit the Magic Tower of a castle city".

In the port companions come with GM11, but the Augmentation menu shows their spells beside the hero's (SP25): section 10.

---

## 7. The Tier 10 vignettes

### 7.1 When and how [ran unless marked]

- Twelve, one for each element's tier 10 spell (`tier10-cinematics.js`). Called from casting, from a random cast and from copying an enemy's spell (C 4343, 4549, 4736), **before** the numbers are worked out; the battle goes on under it.
- **Only in the "classic" battle view** (C 2827: `if (BattleStage.enabled()) return`). The stage is the default, so a player who never changed the setting has never seen one; the stage draws its own (8.4). Ran in both: classic shown, stage not.
- Off with "Combat animations" off; dismissed at once when that is switched off. A second one replaces the first. It takes no click and covers no button (`pointer-events: none`), there is no skip.
- **1.9 s**; with "reduced motion" 0.65 s without movement.

### 7.2 Look

The whole page darkened (`#080b17a6`), in its middle a card of 610 px with a border in the spell's colour, black bars of 12 px above and below; a drawing of 198 px in outlines with a glow and an aura growing behind it; below "MYTHICAL SORCERY · TIER X", the spell's name (up to 40 px), "`Ser Alrik` · `The first fire remembers its name.`"; at the lower edge a line that runs full in 1.9 s.
Curtain in until 11 %, out from 78 %. Card from 88 % size to full by 22 %.

### 7.3 The twelve

| Spell (id) | Colour | Caption | Picture | Movement |
| --- | --- | --- | --- | --- |
| Axiom Unbound (basic) | `#c4b2ff` | "The laws of creation come apart." | a circle with a hexagon of lines and a star of diagonals | turns in from −90° and small, bursts outward turned to 52° and 1.65 × |
| The First Flame (fire) | `#ff9958` | "The first fire remembers its name." | a flame with a smaller one inside, sparks | rises from below, grows, leaves upward; the sparks rise |
| Ocean Without Shores (water) | `#72d9e9` | "Every river returns to its source." | three long lines of waves, a drop in two rings | slides in from the left, out to the right; the rings turn |
| Worldheart Bastion (earth) | `#d9b985` | "The world itself becomes a shield." | a six-sided shield with stones beside it | comes up heavily from below |
| Crown of the Open Sky (wind) | `#96e7be` | "No horizon can hold the wind." | swirling lines round a small crown | turns in from −150°, out to 110° |
| The Unending Winter (ice) | `#bbebff` | "The last snowfall never melts." | a snowflake with a hexagon | grows from almost nothing, turning |
| Judgment of the Storm King (lightning) | `#e7d37a` | "The sky passes judgment." | a great bolt, two smaller ones, lines of the ground | drops at 17–22 %, flickers at 29 % |
| Genesis Dawn (holy) | `#ffe8a6` | "The first dawn rises again." | half a sun over the horizon, rays, a cross | rises |
| Eventide Absolute (dark) | `#bd9bdf` | "The final night closes over the stars." | a disc that becomes a crescent, two stars | moves from left to right; a dotted ring turns |
| Worldseed Miracle (nature) | `#98d88b` | "A forest begins in a single breath." | a sprouting tree on a hill | grows from a flat seed |
| Blood Sun Apotheosis (blood) | `#f26c7e` | "The crimson sun drinks the world." | a red sun with veins, drops | turns in from −65°; the drops rise |
| Silence at the End (death) | `#c7b9d0` | "Even time forgets its final name." | an hourglass | turns in from −180°, out to 180° |

The port remakes them as short 3D scenes over the battle, about 2 s, not blocking, no skip (GM7-2, SP47). Settled by it: length, one per element's spell, the setting. What a design still has to decide: whether the caption and the caster's name stay (question 12) and what the stage's own signs (8.4) become.

---

## 8. Spells on the battle stage

### 8.1 Palettes (X 9–23) [read]

Main, light, dark: Basic `c3b2ff` `f4efff` `6a58c8`; Fire `ff7a2e` `ffd86b` `c22a14`; Water `4fa8e8` `dcf3ff` `1f5fa8`; Holy `ffe08a` `fffbea` `d0a23a`; Lightning `ffe66b` `ffffff` `b89a20`; Blood `d8284a` `ff8a9a` `6e0f20`; Dark `8a5ad0` `dcc6ff` `24123a`; Ice `9fe0ff` `ffffff` `4f9fd0`;
Earth `b8864f` `ecd09a` `6a4a28`; Wind `a8f0d0` `f2fff8` `4fa888`; Nature `6fcf5a` `dcffb4` `2f7a2a`; Death `8fe0a0` `e4ffea` `24382c`; physical white and grey. Sizes in units of max(0.8, stage height / 300) px.

### 8.2 A cast in time (BS 526–538, X 190–278) [read]

1. The caster's pose, 620 ms; a rune ring on the ground under it, 780 ms, size 100 (**130 from tier 7**), and an orb in the hand (520 ms).
2. After 300 ms the effect by kind. The record (C 4308) says the element (the first of a spell with two), the tier, the kind (summon; else **offensive** if it needs an enemy, is Damage or strikes all enemies; else **support**), whom.
3. At the **first** hit all numbers, falls and summons of all targets show together; then the beat ends.

"Speed up", no combat animations or reduced motion: nothing of it, only the numbers. "Slow" stretches all by 1.5.

| Kind | Course |
| --- | --- |
| **Offensive** | targets one after another 70 ms apart; for most elements something flies from the hand: size 34 (**44 from tier 6**), 220 ms + 0.35 ms a px, at most 560; others come from above or the ground (table) |
| **Support** | each receiver 60 ms apart: a circle on the ground (900 ms), nine rising pieces of the element; Holy a halo, Water a swirl, Earth five rocks; the numbers at 380 ms, done 340 ms later. The tier changes nothing |
| **Summon** | per creature 90 ms apart: a larger circle (1.1 s), a pillar of light (0.9 s), eight pieces; Dark and Death a dark portal, Lightning a bolt; numbers at 480 ms, done 300 ms later. The tier changes nothing |

### 8.3 Offensive effects by element (X 143–156) [read]

| Element | On the way | On the target |
| --- | --- | --- |
| Basic | glowing orb with a turning ring | rune ring, 6 sparkles |
| Fire | flame | burst of ten points, 8 flames |
| Water | orb | two rings, 10 drops |
| Holy | beam from the sky (560 ms) | ring, burst, 5 rising crosses |
| Lightning | bolt from the sky with a flash, hits after 140 ms | burst, 7 sparkles |
| Blood | crescent, nearly flat | burst, 10 drops |
| Dark | dark orb with a swirl | dark disc, 7 tendrils |
| Ice | shard | 4 spikes from the ground, 6 snowflakes |
| Earth | from the ground, hits after 200 ms | rocks break up, 6 fly |
| Wind | crescent, nearly flat | a swirl (620 ms), 6 leaves |
| Nature | from the ground, 200 ms | vines rise, 9 leaves |
| Death | skull | dark disc, a skull (640 ms), 8 wisps |

### 8.4 Tier 10 on the stage (X 296–425) [read]

Instead of the usual effect: the whole stage tinted 1.5–1.9 s, one great sign, a flash, then the numbers. Damage falls at 780 ms (Axiom: a great rune ring over the enemies), 820 (First Flame: a falling sun), 640 (Ocean: a wave from the left, circles under the party), 600 (Bastion: a shield before the party, rocks),
760 (Crown of the Open Sky: a turning wreath of crescents, whirls), 760 (Winter: 30 snowflakes across the stage, a growing one, ice crystals round the enemies), 620 (Storm King: a crown, bolts on all, two flashes), 700 (Genesis: a sun, beams on the enemies, crosses on the party), 820 (Eventide: a sun eclipsed, dark discs), 760 (Worldseed: a tree and blossom),
900 (Blood Sun: a red sun shoots shards, blood flies back to the caster), 820 (Silence: colours leave the stage, a scythe, a skull). In all 1.3–1.9 s.

### 8.5 Sounds [read]

None. A search over T, V, X, BS, C and A finds only the music. In the port the battle has 37 sounds, the reactions' twelve among them, heard first when spells set them off; healing and summons are silent until GM7 (GM5-119). GM7-3 has settled a sound for the cast and one for the hit, by element and kind, varied by tier.

---

## 9. The tower's room (`towerSanctum`, B 1113–1147) [ran, pictured]

1280 × 900, seen as the shops' halls are, floor from y 440. A dark tower of stone; a tall pointed window with leaded panes in the middle and a rose over it; bookcases of eight shelves up both walls, a gallery with rail at y 150 and a mage on each side, reading and reaching; two pillars; an orrery hanging at the upper right. Flagstones with a blue magic circle
(640, 600; 420 × 66) and a violet one behind it. Left a bench with six rune stones, the bearded runecarver at work; right a rack with six staffs, their tops glowing in the elements' colours; in the middle the archmage with a wide hat and long white beard at a lectern. Two crystal balls on stands (violet, green), two floating books, twelve candles in the air.
Before them four visitors: hooded with an orb, a traveller with a pack who points, a witch with a staff, a hooded one with a sword. Blue motes.

- The panels cover all below y ≈ 350, so window, shelves, mages, candles and the upper half of the people are seen, the floor's circle only through the gap between the panels.
- **The Institute** is the same drawing with another seed; marked placeholder: the port makes its own (R1, `Port-Tasks/README.md`).
- The light is always "Daylight" (`lightLabel`, B 1387, the shops' fault). Region materials change stone, wood and cloth (TRADE 8.1).
- In the port rooms are painted in Blender (family `interiors`): a scene for day, dusk and night each (GM6-164), 1920 × 1350 (GM6-112), four families of regions for the shops (GM6-111), things that glow and burn move, people don't (GM6-115). Castle cities by family [unsure: from the regions' list in TOWNS 270–274; the new regions' ones follow GM4]:
  green lands most of them; Saffron's one desert; the Stoneveil regions' mountains; Cinder Isle, Crimson Divide, Bloodstone Coast, Duskpine and Nocturne Keep dark lands. The Institute stands in one place, so it needs three pictures.

---

## 10. What the port has, and what GM7 needs of its own

### 10.1 What GM6 gives

| For | In the port | Note |
| --- | --- | --- |
| The window | `Statventure.Game/Screens/Shops/ShopFrame.cs` (`new(ui, rooms, prefix, closeLabel, tabsLabel, tabs)`; `ShowHead`, `ShowTab`, `ShowList`, `ShowDetail`, `ShowPart`, `Say`, `ShowNextGoods`, `BeforeEscape`, `Hall`, `Toolbar`, `Workspace`) | fault 1 can't happen: focus stays in the window. A tab may have a layout of its own (`ShopTab(Key, Text, Layout)`): the circle's |
| Rows, details, words | `ShopMarkup.cs`; styles `Assets/UI/styles/shop.css`, `shop-rooms.css` | the anvil's words are `AnvilMarkup`'s |
| A panel that isn't a list | `CauldronPanel.cs`: own markup, own events, a `surface` for a 3D thing | the pattern for the rune circle and the Augmentation circle |
| The anvil | `AnvilTab.cs`, `AnvilMarkup.cs`; rules `Shops/Anvil.cs`, `Forge/ForgeRules.Reforge.cs` with `ForgeAnvil.Institute` | set its `Kind`; empty it when the window opens and when a tab is chosen, as `ShopScreen` does |
| The goods | `Statventure.Game.Data/Shops/StockMaker.cs` draws the Tower's six casters and twelve spells already; `SettlementStock` fields 5 `Tower`, 6 `Spells` | `ShopGoods.Of` leaves the spells out: they come from GM7's records |
| Prices | `TradeRules.PriceOf(item, bonuses, factor)`, `InstituteFactor` 0.85, `CheapestPriceOf`, `SalePriceOf` | the 0.8 for spells, fitting and removal is new |
| Where, when | `TownShops` (`Place`, `Minutes`, `Busy`, `Keep`), `TownButtons.Shown`, `ShopKind` | none knows the Tower or the Institute; the Institute isn't a settlement |
| Rooms | `ShopRooms`, `TownRooms`, `RoomScene`, `Tools/Scripts/make-room.sh`; `masonry.py`, `arms.py`, the round chamber of `laboratory.py` | GM6-153 loads a settlement's four rooms on arriving: the Tower's is a fifth |
| Runes | records `forge.rune` (`Forge/ForgeRunes.cs`); `ForgeRules`: `RuneIds`, `RunePriceOf`, `RuneFitPrice`, `RuneRemovalPrice` (`Totals.cs` 216–220), `RuneText`, `ArmorRuneText`, `FixedRunes`, `BuildRuneItem`; `InventoryMarkup.RuneIcon`, `Runes`, `Rune` | details, icons and the catalogue's "Runes" filter are there (GM3-P33) |
| Sounds | `coins`, `item-sold`, `shop-door`, `ui-refused` (`SoundNames.Towns`) | |

**Missing of the runes:** which rune may go into a weapon (the armour's `ArmorRuneConflict` is private, the weapon's isn't written), `WithRune`, `WithoutRune`, the fitting and removing with payment, buying and selling runes (no shop takes them, `TradeRules`), and **which copy** is meant when two are alike
(GM6-10, GM6-19 show worn and spare copies as entries of their own: the circle's list should too).

**Missing of the Institute:** a place for its goods in the state. `SettlementStock` has no clothing shelf for it and `Corrected` would take Doctor's Orders off, since it has no shop's offer (TOWNS 1379–1381). It has one hero's level at creation, as every shelf.

### 10.2 GM6's decisions that already settle the tower's windows

Goods every 12 hours (GM6-3), "New goods in 3 hours" and "New goods have arrived." (GM6-25, 26, 67); resale never above the hero's own price, masterworks up to the full one (GM6-5, 30); a question before a favourite is sold and before "Sell all" with something rare or better (GM6-7, 27); details start with the first entry (GM6-33);
the real sale price in the details (GM6-29); a button that can't be pressed says why (GM6-43 on the button, GM6-47, 62 faint and pressable); savings shown (GM6-20, 52); the door's sound on entering and leaving (GM6-69, 73), coins, a sale's sound (GM6-70); the text over the room on a dark strip (GM6-114); the panels' sizes in large, low and small windows (GM6-113, 154, 45, 155).

### 10.3 The spell book in the port

Nothing exists but the button. The item catalogue in Dev Mode (`CatalogueScreen`) is the pattern for the spell catalogue behind "+". `game-spellbook.png` (1 and 1.65) and its entry in `game-ui.json.gz` are the reference: the shape and texts of one known spell, Spell Bolt.

### 10.4 The Augmentation menu (AUG section 3, SP9–SP27, SP68)

Nothing of the old game. What it needs beyond the frame:

1. **An empty circle with one open slot,** a panel of its own as `CauldronPanel`; beside it **two lists**, the hero's spells and the companions' (whose each is). Companions come in GM11: until then the second list is empty or missing; it must take them without a change (a seam like `ICompanionGear`).
2. **A lit circle per element,** 12, with a sign for offensive, summon and other support spells in each: 36 looks from 12 circles and 3 signs. SP25 calls the third kind "defensive", AUG "other Support", GM7-1 "support": the same three kinds. A small animation and a fitting sound as it lights; none with "Reduce motion" or, by the user's answer, a setting (question 9).
3. **Spots,** one for each attribute that applies. From AUG 5: Mana cost always; Power where power drives something; Resistance penetration for damaging spells; Effect strength, duration, chance for lasting effects of non-summons; Vitality, Might, Speed for summons. So one to about six spots, and the arrangement must look right with each number.
   A click shows the ranks held (of 5, duration 3), what the next adds ("Power 84 → 89"), its price, and the **upgrade button**. The total "4 of 10 ranks" always.
4. **Ranks shown on the spots:** each of up to five reinforces its spot visibly (more signs, more connections, or an outline).
5. **Price:** the k-th rank of the spell k × 10 % of its **Tower price before discounts** (3.3's column): so each spell record needs that price even where the Tower doesn't teach it, and the seven creatures' spells (price 0) can't be learned anyway. 25 % off at the Institute, the Spellweaver's 20 % anywhere (SP68, adding up to 50 %), the
   Church's GM13. What is really paid must be kept, since a reset gives back half **of that** (SP13).
6. **Reset** with a question that names the sum paid back. SP13 says "at any Magic Tower"; AUG 3 puts the menu, reset with it, at the Institute and the Reliquary too.
7. **Unlearning** resets the same way, from the spell book and the companions' sheets, so its question names the money.
8. **Faint buttons that say why** (GM6-47, 62): "This spell holds 10 ranks.", "Power is at its highest rank.", "This rank costs 6 Gold."
9. **Every number shown elsewhere** is the augmented one: spell book, details, shops, the battle's picker and the summons' values. What a spell costs in the Tower stays its price.
10. **Data:** ranks per attribute and what was paid, per spell, per hero and companion, in the character's file and the save (AUG 10); room for the Spellweaver's weavings (element, scaling, tier: outside the 10 ranks, SP63).
11. **Keyboard, small window (820 × 600), UI scale, dark mode,** a file of texts, and the tab's place among the Tower's.
12. **Its art and sounds** are the user's to approve; none can be compared with the old game.

---

## 11. The old checks, function by function

Run on 2026-12-25 where marked [ran].

| Function | Holds | Belongs to |
| --- | --- | --- |
| `shop-rework-browser.js` `checkInstituteOfMagic` — **passes** [ran] | the site, its island, bridge (30–45 km west), water; on it only the Institute's button; key I; five menus; 6 Institute staffs and wands, 7 clothes; Doctor's Orders at the hero's level for 30 Platinum; factors .85, .85, .8, .8, .8; a rounded price; the anvil "institute"; Lakespire keeps its Tower with five menus and factor 1 | place GM4; the rest GM7 |
| … `checkReforgeRules` — **passes** [ran] | which anvil takes what; handles by the jewel's or gem's tier, any ink; costs | GM6 (held); GM7 shows it |
| … `checkShopsAndTailor` — **passes** [ran] | placeholder art for the Institute's room (line 369) | GM7: its own room |
| … `checkDoctorsOrdersHealing`, `checkDoctorsOrdersSources` | the robe's healing bonuses | GM5 (held) |
| `masterwork-elementals-browser.js` `runMasterworkElementalRuneChecks` — **passes** [ran] | fixed runes stay, count in conflicts, give armour 25 % resistance; fitting beside them | GM7: the port's `WithRune` |
| `limitless-browser.js` `checkExoticForging`, `checkCompanionGear` | Cherubim's four slots, its bonus for each rune, several elements on it | GM3 (held), GM7 |
| `shop-browser.js` `runShopChecks` — **fails** at its first assertion (stale, TRADE 11) | still true of the Tower: a spell takes the exact coin and is known; a question before unlearning, declined and accepted, gone from character and backup; the catalogue's "+" hidden outside Dev Mode. Stale: 74 spells, ten in a castle, seven in a town, `map-spell-shop`, spell tomes | GM7 |
| … | staffs' and wands' effect on Mana cost and power (90–126), elemental artifacts' (35–39) | GM7's casting |
| `settings-companions-browser.js` `runSettingsCompanionChecks` — **fails** [ran] ("Equipped weapons show complete calculated stats"; the known failure of the regression) | its first part: no vignette with "Combat animations" off, one with them on, dismissed when switched off | GM7 |
| `companions-browser.js` | the Mage's choice of five spells; imported spells aren't learned by themselves | GM8, GM11 |
| `adventure-improvements-browser.js` 156–183 | known spells kept with the character | GM7 |
| `new-masterworks-browser.js`, `trap-browser.js`, `newc-browser.js`, `class-revisions-browser.js` | Lament, Shadow Crystal; Spell Rune Trap; Bound Familiar; Field Notes' Archived spell | GM5, GM7, GM8, GM9 |

**No old check covers:** the circle (fitting, removing, which rune excludes which, the message texts), buying and selling runes, the early spell, what an equal worn copy does, the companions' learning rules, what Use does outside battle, the twelve vignettes' content, any effect on the stage, the tower's room.

---

## 12. Faults of the old windows

Each with a scenario. [ran] unless marked. How the port should do it is not said where a decision of the user or a draft doesn't say it.

1. **Escape stops working after a purchase.** Learn a spell in the Tower, press Escape: the window stays (the focus is on the page). The port's `ShopFrame` mends it (T 7).
2. **New goods with every load.** See a spell in Lakespire's Tower, save, load, go in again: other spells and staffs; at the Institute the same (1.2). Mended once GM7's goods are in the port's `town.state`.
3. **One rune fits both hands.** Two equal longswords worn, one Rune of Cinder: one is paid and one used, both hands then hold a burning sword; the pack has one with and one without. Needs a choice of the copy, as GM6-10 gives the shops.
4. **Profit at the Institute.** With a Treasure Seeker worn (+100 %; the port's at Level 80), buy a wand for 8 Gold 16 Silver (of 9 Gold 60) and sell it to a Blacksmith for 9 Gold 60. GM6-5 forbids it; the rule must know the Institute's factor (`TradeRules.CheapestPriceOf` has it for staffs, wands and clothing).
5. **Use outside battle takes Mana and does nothing.** Control Weather: 160 Mana for nothing. Healing, which GP names as what Use is for, is refused: "can only be cast during combat".
6. **The Tier 10 vignettes are never seen** by whoever keeps the default battle view (7.1).
7. **"Fit 45 Gold" and "Fit rune · 36 Gold"** for the same Rune of Day at the Institute: the list ignores its 20 % off.
8. **Two prices side by side** at the Institute: "Price 44 Gold" over "Shop price 55 Gold" in a spell's details, "6 Gold · 80 Silver" and "8 Gold" for a wand. Doctor's Orders' details say "Price 30 Platinum" and "Shop price 4 Platinum · 2 Gold · 20 Silver", and it sells for 2 Platinum · 1 Gold · 10 Silver.
9. **The Institute's texts are the Tower's.** "Fitting costs a quarter … three times" (it is a fifth and 2.4 times), "the tower's masters"; without a rune "Buy runes in the Runes menu.", which the Institute hasn't.
10. **"Robes & Clothing" doesn't say when it refreshes,** though it does (staffs and spells say it).
11. **A favourite rune is fitted without a question,** gone, and its star stays on an id the hero has no more. Selling one asks nothing either (GM6-27 settles that).
12. **A placed rune can be sold under the circle.** Place a Rune of Heft, sell it in "Sell Runes", go back: the circle still shows it and "Fit rune · 30 Gold"; only the press says "Those runes no longer fit."
13. **The circle doesn't show fixed runes,** and nothing says why a rune isn't offered. Tidepiercer in the middle reads "0 of 3 rune slots fitted" and only Heft is offered though the hero has Cinder and Still: its fixed Rune of Humidity already counts as its element. With any weapon, once an element is placed all the others vanish from the list.
14. **A rune placed in the second slot** moves to the first when it is fitted, since fitted runes fill the slots in order [read].
15. **In a small window the circle covers its own button** (4.7).
16. **Names in the rarity's colour on the dark ground** of the circle: an epic piece's dark violet is hard to read [pictured]. The words over the light window of the room too, which GM6-114 mended for the shops.
17. **Goods change under an open window** without a word (GM6-25 mends).
18. **0 HP:** the Tower may be entered, the Institute not (2.1, 2.2).
19. **Companions at the Institute can't learn** ("Visit the Magic Tower of a castle city"), and at a Tower they may learn spells far above their own level (6). A description on their sheet shows "[X]" instead of the number; learning says nothing; in Dev Mode the creatures' spells are offered for "0 Silver".
20. **The spell book's details are old** after a level-up or new gear until the pointer comes over the row again.
21. **What matters for choosing a spell is missing** in its details: AP, chance, turns, whom it hits (5.2).
22. **Element colours that can't be seen:** Ice's edge white on light parchment, Dark's black in light mode [read].
23. **Lower level, stale Institute:** the Institute's spells are never checked again; after the level goes down (Dev Mode only) a row can be pressed and nothing happens [read].
24. **The room is always in daylight** (B 1387); GM6-164 has the hours.
25. **On the stage every target's number shows at the first hit,** and a tier 9 blessing looks like a tier 1 one (8.2) [read].
26. **Small ones** [read]: "Remove all 1 runes from the …"; one ✧ for every spell of every element; the Institute's button has no tooltip that says what is there.

---

## 13. What a capture of each state needs

As GM6's step B1 (`town-capture.js`, run by `make-town-references.sh`; TOWNS, "Step B1"): the old game unchanged, `Math.random` seeded anew for each state (mulberry32), the clock at 10:00 on day 1, `window.confirm` written down and answered, animations stopped (the circle's turning too), the anvils bound only in the state that opened them, each state in its own page and a second time with the
room and drawings taken out (FLAT); 1440 × 950, some at 820 × 600 and 900 × 700, some dark, some at 1.65. For a script of its own (GP names `game-capture.js`; `town-capture.js` is the fitting pattern):

- **Hero:** `hero({ at, pack, purse, worn, favorites })` works; new are `knownSpells` and rune items (`"rune-cinder"`), pieces with slots (`forged("longsword", seed, 85)` has three) and `at` for a **site**: `WorldRules.getRegion("mirrormere-basin").sites` (the helper `place` finds settlements only). Lakespire is `["mirrormere-basin", "lakespire"]`.
- **Opening:** press `#map-magic-tower` or `#map-institute` as the map does, or `MagicTower.open("institute")`.
- **Sources to hash beside the shops':** `magic-tower.js`, `companions.js`, `companion-sheet-details.js`, `tier10-cinematics.js`, `forge-art.js`, `objects/spells.json`.

| State | How it is reached | Shows |
| --- | --- | --- |
| `tower-casters`, `-poor`, `-bought`, `-dark`, `-small` | first tab; purse of 5 Silver; one bought | rows, note, sold out, "Cannot afford" |
| `tower-spells`, `-learned`, `-end`, `-poor`, `-scale` | second tab; learn one; scroll to the last row | element rings, "Known" faded; tier 10 "Mythical" with a hero of level 90 |
| `tower-runes`, `-bought` | third tab | 24 rows, "×1 owned" |
| `fitting-empty` | fourth tab | the dashed middle, the hint |
| `fitting-pieces` | middle clicked, pointer over a row | rows with diamonds, "Equipped", the small window |
| `fitting-none` | middle clicked, a hero of level 30 with plain pieces | the "None of your …" sentence |
| `fitting-piece` | a sword of level 85 with one rune fitted | one violet slot, two empty, "Remove all runes" |
| `fitting-runes`, `-norune` | an empty slot clicked, with and without fitting runes | the rows, or the sentence |
| `fitting-placed`, `-poor` | two runes placed; purse too small | golden slots, "Fit 2 runes", faint |
| `fitting-fitted`, `-removed` | pressed; confirmed | the messages, the empty circle or the piece still there |
| `fitting-small` | the same at 820 × 600 | what the port must do better (fault 15) |
| `tower-sell`, `-empty`, `-sold`, `-question` | fifth tab; runes, a favourite among them | the shops' selling rows, the bulk button, `asked` |
| `institute-casters`, `-clothing`, `-spells`, `-fitting` | `at` the island | 15 % and 20 % off, Doctor's Orders, no Runes tab |
| `institute-anvil`, `-options`, `-reforged` | a staff in the pack | the shops' anvil with a staff; a cheaper handle |
| `book-empty`, `-one`, `-list`, `-damage`, `-details`, `-unlearned`, `-dark`, `-dev`, `-catalogue` | the sheet's tools; known spells of several elements and kinds; Dev Mode on | today's `game-spellbook` has only one Basic spell |
| `companion-spells`, `-learn`, `-book` | a companion's sheet, part "Training & abilities" | for GM11's comparison |
| `vignette-<key>` × 12 | `TierTenCinematics.play(spell, "Ser Alrik")`, taken at 45 % (.86 s) with animation left on | for the 3D scenes: what each has to say |
| `stage-tier10-<key>` × 12 [unsure whether worth it] | a battle on the stage with a level 100 hero | the great signs of 8.4, moving, so a film |

Without a reference: Augmentation, the port's rooms, the 3D scenes, effects and sounds. They need the user's eye and ear, and tests of the rules.

**Corrected by step C1 (2026-12-26, `Magic.md`):** the list of sources to hash was too short (also `forge-engine.js`, `shop-engine.js`, `world-engine.js`, `combat.js`, `races.json`, `Warrior.json`), and 7.3 is wrong about Eventide Absolute: its disc never becomes a crescent, the cover that was meant to do it covers nothing.

---

## 14. Questions for the user

Only what no draft, decision or old behaviour settles. The recommended one first.

1. **Use a spell outside battle.** (a) Healing, cleansing and Mana spells work from the spell book on oneself or a companion, by the battle's rules, as GM6-13 has it for potions; Control Weather on the map (WX10); everything else has no Use button. (b) Only Control Weather; heals only in battle. (c) Every spell keeps a Use button that spends Mana, as the old game.
2. **Removing runes.** (a) One rune alone too, at three times its own price. (b) Only all at once, as in the old game.
3. **Companions' worn gear at the rune circle.** (a) As at the anvil: also what companions wear, listed after the hero's (R4). (b) Only the hero's pack, as the old game.
4. **Two equal pieces.** (a) Each worn copy a row of its own ("Main hand", "Off hand"), only the chosen one gets the rune. (b) One row; the pack's spare copy first, then the main hand.
5. **Favourite runes.** (a) A question before a favourite is fitted ("This rune is favorited. Fit it into …?"). (b) No question: fitting isn't losing it.
6. **An early spell** (up to 10 levels above the hero; it can be cast at once, as in the old game). (a) Its row says so: "Taught early · usually from level 40". (b) Nothing is said, as in the old game.
7. **At which level a companion may learn.** (a) By the companion's own level, like the hero, with the reason on the button. (b) By the hero's level, as the old game. Both also at the Institute, 20 % off.
8. **The spell book's list.** (a) Filters All, Damage, Support, Summon, a second row for the elements, order by tier then name, a search with many spells. (b) The old three filters, order as learned.
9. **What stops the circles' movement** (the rune circle's turning, the lighting-up). (a) "Reduce motion" and "Shop animations" (GM6-165). (b) "Reduce motion" only.
10. **Where Augmentation stands** in the Tower: (a) a tab of its own, "Augmentation", after Spells; the Tower then has six. (b) A button beside a known spell in the Spells tab.
11. **The Institute's own room.** (a) A bright hall on the lake with tall windows to the water, a lecture desk, students and healers in white robes. (b) The Tower's sanctum in lighter stone. (c) A great library in rings with the lake below.
12. **The Tier 10 scenes' words.** (a) Only the spell's name, small at the lower edge, for the 2 s. (b) As the old card: "Mythical sorcery · Tier X", the name and "Ser Alrik · The first fire remembers its name." (c) No words.
13. **HP to enter the Institute.** (a) Like the Tower and the shops: not asked. (b) Over 0, as today.

---

## 15. How to test what

- **Rules, against the old game:** fitting, removal, prices, stock and conflicts through an oracle module as `Tools/OldGameOracle/modules` has for the shops (`town-*.cjs`, with `shared/town/`), with the same piece and runes; the exact copy (fault 3) and the fixed runes by hand; the early spell's chance and place are held already (`StockMakerTests`).
- **Windows:** the states of section 13 against the port's, boxes within half a pixel and every text, as `ShopReferenceTests`; behaviour (Escape, focus, faint buttons, new goods, a rune sold while placed) as `ShopScreenTests`.
- **The whole program:** runs like `town_runs` in `Tools/Packaging/end_to_end.py` that buys, learns, fits and saves, closes and opens again.
- **Augmentation:** every price of AUG 6's table, both limits, a reset after two different discounts, unlearning, a spell with each number of spots; pictures of every circle for the user.
- **Rooms, scenes, sounds:** by the user, on a page as GM6's; the vignettes' films in order, each one's moment against the numbers.
