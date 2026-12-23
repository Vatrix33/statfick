# The old towns, part B: the Apothecary, brewing, ingredients, the consumables as data (GM6)

A snapshot of 2026-12-23, written for GM6's design by a read-only worker from the old game at its last commit `63aeeeda`;
`Docs/Game/Towns.md` is the design and wins where they differ, its answers to the questions at the end among them. Part
A (`towns-trade.md`) has the shops, money, stock, the anvil, resting and the rooms. "The other report" is that part.
The scripts, pictures and tables it names were the worker's scratch and aren't kept: the oracle's `town-*` modules (GM6
step A1) show the rules running.

Read at commit 458555d3. Marks: **[ran]** seen happening in the old code (Node with scripted draws, or the headless test
client where it says "client"), **[read]** read only, **[unsure]**. Short references: `alch` = `alchemy-engine.js`,
`data` = `alchemy-data.js`, `apo` = `apothecary.js`, `app` = `app.js`, `cb` = `combat.js`, `shop` = `shop.js`, `se` =
`shop-engine.js`, `map` = `map.js`, `guild` = `guild.js`, all in `old-game/scripts/`; `css` = `old-game/styles.css`;
`cons` = `old-game/objects/consumables.json`; `rules-b` = `engine/Docs/Game/Survey/combat-rules-b.md`. P1–P31 are task 9's
decisions (`engine/Docs/Engine-Plan.md` 2731–2807).

"One draw" is one `Math.random()`. The alchemy rules hold every draw to 0 … 1 − 2⁻⁵² and read a draw that isn't a number
as 0 (`unit`, alch:14, apo:35). "Pick from a list" is `list[floor(draw × length)]`.

The scripts, all in this folder: `check-data.cjs` (counts and references), `recipes-table.cjs`, `run-shop.cjs`, `run-use.cjs`,
`run-battle.cjs`, `run-ticks.cjs` (Node, over `kit-b.cjs`, which adds the companions, the shop and the Apothecary to the
repo's battle kit), `client-part.js`, `client-part2.js` with `run-client.sh` (the client); their output beside them as
`.out`, `.out.json`, `tables/`, pictures in `shots/`.

Where this part meets the other report: the wallet, sale price, bands and weights (`se`), the restock window and the rows,
detail panel and selling helpers (`ShopLayout`), the rooms behind the window (`scene-banners.js`), Camping Supplies and
traps in the General Store, resting. Here they are named only as far as the Apothecary uses them.

## 1. State

**The character's record** `alchemy` (app:1331, 1389–1396), saved with the character (app:1843) and in its file (1862):

| Field | Meaning | What loading makes of it (`normalizeAlchemy`) [ran] |
|---|---|---|
| `known` | ids of the products whose recipes are known | the two starting ones always first, then the saved ones in order; unknown ids and doubles fall out (alch:50–54) |
| `brewed` | potions brewed, ever (the Alchemist's requirement, app:4834) | whole, at least 0: `"3"` → 3, 2.9 → 2, −4 → 0 |
| `foraged` | ingredients found by foraging, counted by copies (map:1007; the Assimilator's, app:4835) | the same |
| `keenHarvestReady` | Keen Harvest is waiting for the next forage (app:5667, map:1002–1003) | only `true` counts; `1` is false |

There is no version of its own: a save without `alchemy` (or with `null`, `[]`) gets the two starting recipes and zeros
[ran]. The character file's version is 22 (app:1857–1862). Companions have no alchemy record.

**The stock** is `shopState.locations["apothecary:<settlement id>"].apothecary` = `{ potions: [{id, quantity}], ingredients:
[{id, quantity}], recipes: [product id] }` (apo:131, 142–161). Loading keeps entries with a text id, makes quantities whole
and at least 0, and keeps text ids of recipes (app:1406–1421). At use `validStock` (apo:137–141) throws the whole stock away
and makes a new one when an id is unknown, a quantity is negative or not whole, a potion isn't one of the 52 (`alchemy`), a
recipe has no product or there is no potion at all; it does not check rarities, how many kinds there are, or an upper
quantity (900 stays) [ran]. All shops' stock goes when `shopState.version` isn't 26 or the 6-hour window has changed
(shop:10, 69–75).

**Only in memory, never saved** (apo:25–27): the settlement whose window is open, the menu, the entry shown, the three boxes,
**the finished potion waiting on the cauldron**, the animation's timer. Opening starts at Potions with empty boxes (342);
closing collects a waiting potion first and empties the boxes (347–353).

**In the pack**: potions, poisons, traps, Camping Supplies and ingredients are ids in `inventory`, one per copy. A saved
Supreme Health or Mana Potion becomes the Ultimate one (app:1441, 1444) [read].

## 2. The data

Checked by `check-data.cjs`: 56 ingredients, 62 recipes, 71 consumables, all ids and names unique, every reference between
them answered; every potion and poison has exactly one recipe; no two recipes share their three ingredients; no recipe
repeats an ingredient; every ingredient is in 1 to 10 recipes; every ingredient can be foraged or drops from an ordinary
enemy [ran].

### 2.1 What the fields mean

**An ingredient** (`data` 8–65; made an item with `category` and `type` `ingredient` when the consumables load, cb:6369):
`id` (`ingredient-` + the name's slug), `name`, `rarity` (15 common, 18 uncommon, 13 rare, 6 epic, 4 legendary),
`priceSilver` (40–60, 180–250, 600–900, 2,000–2,500, 7,000–8,000), `description`.

**A recipe** (`data` 67–130): `id` (its product's id), `ingredients` (three ingredient ids). `STARTING_RECIPES` (132): Lesser
Health and Lesser Mana (P4).

**A consumable** (`cons`):

| Field | On | Meaning |
|---|---|---|
| `id` | 71 | `consumable-` + the name's slug |
| `name`, `description`, `rarity`, `priceSilver` | 71 | as shown; there is no tier field: "tier" is the rarity's place, and the ten Health and Mana Potions' names (Lesser, none, Greater, Superior, Ultimate) |
| `effects` | 71 | list of effects; empty only for Camping Supplies |
| `mapAction` | 1 | `"camp"`: used on the map (map:1019–1034), refused in a battle |
| `potion` | 50 | drunk, or handed to an ally |
| `potionResource` | 10 | `"health"` or `"mana"`: one of the ten always on the shelf (P3); also the drink's colour (forge-art.js 845) and the battle stage's |
| `outsideBattle` | 14 | can be used from the pack: the ten, Panacea, and the three cures (which never can, part 13) |
| `alchemy` | 52 | in the Apothecary's random stock; exactly the potions without `potionResource` and the poisons [ran] |
| `poison` | 12 | thrown at an enemy |
| `element` | 12 | `"nature"` on every poison; not read: a poison is always thrown as Nature (cb:4457) [read] |

A trap has none of the marks: it is what is left (8). An effect's fields: `type`, `amount`, `recipient` (`friendly-target`
61, `target` 17, `self` 7 (the traps), `all-allies` 2 (Elixir of Kinship), `all-enemies` 2 (Plague Bomb)), `durationTurns`
(64), `maxPercent` (13: heals), `target` (12: an attribute, armor or evasion), `elements` (4), `percentMaxHp` (5: poison
damage), `cap` (2: traps), `hp` (2), `mana` (1), `poisonFirst` (1: Antidote), `attackKinds` (1: Berserker's Brew),
`healPercent` (1: Undying Draught), `aftermath` (1: Elixir of Ascendance).

**What the loader refuses** (cb:6347–6374) [ran]: an id that doesn't start `consumable-` or comes twice, a name that isn't
text, a price that isn't whole or is below 0, no effects or an unknown effect type (Camping Supplies' `mapAction` aside).
One bad entry keeps the whole old list, with "Invalid consumable definition. Keeping the last loaded inventory catalogue.".
Rarity isn't checked for consumables, only for key items [read]. Ingredients and recipes aren't checked at all.

### 2.2 The 56 ingredients

R = rarity (C, U, R, E, L); silver = the Apothecary's price, half of it when sold; Recipes = how many use it. Lamia Venom
and Abyssal Thorn are the only ones found in poisons alone.

| # | Id (`ingredient-` …) | Name | R | Silver | Foraged at | Dropped by | Boss | Recipes |
|---|---|---|---|---|---|---|---|---|
| 1 | `meadowmint` | Meadowmint | C | 40 | alder-vale: Plains; stoneveil-foothills: Plains, Hill-Plains; verdant-reach: Plains; sunward-coast: Coastal Plains, Windswept Plains; stormwake-hills: Rainwashed Downs | Bandit Captain, Highway Bandit Archer, Highway Bandit, Bandit Archer, Bandit | – | 5 |
| 2 | `redcap-berry` | Redcap Berry | C | 40 | alder-vale: Forest; verdant-reach: Outer Forest, Forest | Adult Bear, Bandit Archer, Juvenile Bear | – | 5 |
| 3 | `riverreed` | Riverreed | C | 40 | every river; mirrormere-basin: Lake Shore, Reed Marsh; gloamfen-marsh: Reedwater | Water Spirit | – | 4 |
| 4 | `clearwater-moss` | Clearwater Moss | C | 50 | every river; mirrormere-basin: Lake Shore; saffron-expanse: Oasis Grove | Greater Water Spirit, Water Spirit | – | 8 |
| 5 | `spirit-dew` | Spirit Dew | C | 60 | alder-vale: Deep Forest; verdant-reach: Deep Forest | Fire Spirit, Harvest Wisp, Nature Spirit | – | 4 |
| 6 | `wolf-fang` | Wolf Fang | C | 50 | – | Adult Wolf, Corrupted Wolf, Dire Wolf, Highland Wolf, Juvenile Wolf | – | 3 |
| 7 | `bear-fat` | Bear Fat | C | 50 | – | Adult Bear, Corrupted Bear, Juvenile Bear, Mountain Bear | – | 3 |
| 8 | `griffon-down` | Griffon Down | C | 60 | stoneveil-foothills: Hill-Plains; high-stoneveil: Lower Slopes | Adult Griffon, Corrupted Griffon, Highland Griffon, Juvenile Griffon | – | 4 |
| 9 | `harpy-feather` | Harpy Feather | C | 60 | mirrormere-basin: Windcut Bluffs; high-stoneveil: Cliffside | Harpy Huntress, Harpy Matriarch, Harpy Skirmisher | – | 5 |
| 10 | `stonebloom-lichen` | Stonebloom Lichen | C | 50 | stoneveil-foothills: Mountainfoot; gloamfen-marsh: Rocky Rise; high-stoneveil: Lower Slopes; bloodstone-coast: Western Crags | Earth Spirit, Greater Earth Spirit | – | 6 |
| 11 | `mire-bulb` | Mire Bulb | C | 40 | sunward-coast: Salt Marsh; stormwake-hills: Floodplain; gloamfen-marsh: Reedwater, Open Mire | Goblin Raider | – | 5 |
| 12 | `saltcrust` | Saltcrust | C | 40 | sunward-coast: Salt Marsh, Beach; saffron-expanse: Salt Pans; cinder-isle: Black Sand Shore | Coastal Corsair | – | 9 |
| 13 | `dune-thistle` | Dune Thistle | C | 50 | sunward-coast: Dunes; mirrormere-basin: Dry Steppe, Desert Fringe; saffron-expanse: Sunburnt Flats; crimson-divide: Caravan Dunes; deep-desert: Outer Wastes | Caravan Bandit, Dune Raider | – | 3 |
| 14 | `grubroot` | Grubroot | C | 40 | alder-vale: Plains; stoneveil-foothills: Plains | Forest Orc, Goblin Archer, Goblin Boss, Goblin Warlord, Goblin, Goblin Warrior, Highland Goblin, Orc | – | 2 |
| 15 | `oakbark` | Oakbark | C | 50 | alder-vale: Forest, Deep Forest; verdant-reach: Forest | Dryad Warden, Young Treant | – | 2 |
| 16 | `dryad-sap` | Dryad Sap | U | 200 | verdant-reach: Deep Forest | Blossom Sprite, Dryad Matriarch, Dryad Warden, Grove Matriarch | Juila the Grand Forest Matriarch | 4 |
| 17 | `troll-blood` | Troll Blood | U | 250 | – | Bog Troll, Crag Troll, Elder Troll, Hill Troll, Thunder Troll, Troll Shieldbearer, Troll War-drummer | Zik Lun, the armored Hulk | 8 |
| 18 | `treant-heartwood` | Treant Heartwood | U | 220 | alder-vale: Deep Forest; verdant-reach: Deep Forest | Elder Treant, Jungle Treant, Young Treant | – | 3 |
| 19 | `elemental-essence` | Elemental Essence | U | 250 | – | Earth Elemental, Fire Elemental, Greater Earth Spirit, Greater Nature Spirit, Greater Water Spirit, Hemoghost, Ice Elemental, Lightning Elemental, Radiant Sentinel, Raging Water Spirit, Sunhorn Stag, Water Elemental, Wind Elemental | – | 10 |
| 20 | `stormcap` | Stormcap | U | 200 | stormwake-hills: Rainwashed Downs, Thunder Hills, Stormcrest | Lightning Elemental, Rainbound Marauder, Storm Harpy | – | 1 |
| 21 | `merfolk-scale` | Merfolk Scale | U | 220 | sunward-coast: Beach; bloodstone-coast: Blood Coast | Merfolk Reef Guard, Merfolk Spearfisher, Merfolk Steamcaller, Merfolk Tidecaller, Reed Merfolk | Deep Sea King | 1 |
| 22 | `warpaint-clay` | Warpaint Clay | U | 180 | stormwake-hills: Floodplain | Apostle of Talos, Orc Berserker, Orc Chieftain | Tankina, Disciple of Talos | 3 |
| 23 | `satyrs-laurel` | Satyr's Laurel | U | 180 | verdant-reach: Forest | Satyr Grovekeeper, Satyr Scout, Satyr Warrior | – | 2 |
| 24 | `bogbean` | Bogbean | U | 180 | mirrormere-basin: Reed Marsh; gloamfen-marsh: Deep Mire; duskpine-forest: Frostbound Bog | Bog Troll, Mire Stalker | – | 4 |
| 25 | `glowcap` | Glowcap | U | 220 | gloamfen-marsh: Deep Mire; duskpine-forest: Shadowroot Hollow; verdigris-jungle: Dense Jungle | Canopy Stalker, Fen Spirit | – | 5 |
| 26 | `jungle-orchid` | Jungle Orchid | U | 200 | verdigris-jungle: Jungle Verge, Outer Jungle, High Canopy | Canopy Stalker | – | 2 |
| 27 | `nightshade` | Nightshade | U | 200 | alder-vale: Deep Forest; duskpine-forest: Blackpine Woods; ancient-battlefield: Mass Graves | Undead Thrall, Void Imp | – | 5 |
| 28 | `sunfruit` | Sunfruit | U | 200 | saffron-expanse: Oasis Grove, Sunburnt Flats | Oasis Guardian | – | 3 |
| 29 | `glass-sand` | Glass Sand | U | 200 | saffron-expanse: Glass Dunes, Shifting Dunes; deep-desert: Howling Dunes | Sand Giant, Sirocco Harpy | – | 3 |
| 30 | `frostpine-needle` | Frostpine Needle | U | 220 | high-stoneveil: Frozen Heights; duskpine-forest: Blackpine Woods, Frostpine Fringe | Duskpine Wolf, Ice Elemental, Rime Wolf | – | 2 |
| 31 | `ember-moss` | Ember Moss | U | 220 | cinder-isle: Black Sand Shore, Ember Scrub, Ashen Slope | Ash Harpy, Fire Elemental, Fire Spirit, Lava Stalker | – | 3 |
| 32 | `bone-dust` | Bone Dust | U | 180 | deep-desert: Buried Necropolis; ancient-battlefield: Bone Pits, Scavenger Verge | Battlefield Scavenger, Gravebound Legionnaire, Undead Hulk, Undead Thrall | – | 3 |
| 33 | `imp-horn` | Imp Horn | U | 220 | gloamfen-marsh: Abyssal Rift | Abyssal Imp, Lesser Imp, Void Imp, Void Stalker | Great Imp Ji'ruan | 3 |
| 34 | `wyrm-scale` | Wyrm Scale | R | 800 | high-stoneveil: Dragonspine | Canopy Wyrm, Cliff Wyrm, Ember Drake, Mountain Wyrm, Shore Wyrm | Nygheir the Wounded | 3 |
| 35 | `giant-marrow` | Giant Marrow | R | 700 | bloodstone-coast: Giant Rock Spires | Peak Giant, Sand Giant, Stone Giant, Young Giant | Zik Lun, the armored Hulk | 3 |
| 36 | `lamia-venom` | Lamia Venom | R | 700 | crimson-divide: Sunscorched Escarpment | Corrupted Mossback Lamia, Mossback Lamia, Mountain Lamia, Sunscale Lamia | – | 3 |
| 37 | `obsidian-flake` | Obsidian Flake | R | 600 | cinder-isle: Lava Fields; deep-desert: Obsidian Flats | Magma Elemental, Steelguard Golem, Vulcanic Ram | Ornn, God of the Forge | 2 |
| 38 | `siren-pearl` | Siren Pearl | R | 900 | sunward-coast: Beach; bloodstone-coast: Blood Coast | Merfolk Tidecaller, Tide Siren | Deep Sea King | 3 |
| 39 | `rime-lotus` | Rime Lotus | R | 800 | high-stoneveil: Frozen Heights; duskpine-forest: Frostbound Bog; stoneveil-summit: Windcut Ascent | Boreal Direwolf, Frost Elemental | – | 1 |
| 40 | `thunderglass` | Thunderglass | R | 800 | stormwake-hills: Stormcrest; saffron-expanse: Glass Dunes | Lightning Elemental, Storm Elemental, Thunder Boar Gorthok, Thunder Troll | Tankina, Disciple of Talos | 2 |
| 41 | `tomb-myrrh` | Tomb Myrrh | R | 700 | deep-desert: Buried Necropolis, Pyramid Sanctum | Dust Revenant, Pyramid Sentinel, Sand Wraith, Tomb Guardian | – | 2 |
| 42 | `old-growth-amber` | Old-Growth Amber | R | 800 | verdigris-jungle: High Canopy, Old Growth | Canopy Stalker, Jungle Core, Jungle Treant | Juila the Grand Forest Matriarch, Gaian, Avatar of the Land | 3 |
| 43 | `vampire-ash` | Vampire Ash | R | 800 | duskpine-forest: Shadowroot Hollow | Blood Exile, Bloodsand Vampire, Crimson Vampire Knight, Nightwood Vampire, Vampire Hexer, Vampire Stalker | – | 3 |
| 44 | `abyssal-thorn` | Abyssal Thorn | R | 700 | gloamfen-marsh: Abyssal Rift | Abyss Witch, Corrupted Bog Troll, Corrupted Mire Stalker, Rift Fiend | – | 2 |
| 45 | `blood-glass` | Blood Glass | R | 800 | bloodstone-coast: Sanguine Wastes; crimson-divide: Bloodglass Flats, Crimson Dunes | Bloodrock Sentinel, Bloodstone Reaver, Sanguine Oracle | – | 1 |
| 46 | `stormfeather` | Stormfeather | R | 700 | mirrormere-basin: Windcut Bluffs; high-stoneveil: High Pass | Great Griffon, Harpy Sentinel, High Griffon, Wind Elemental | Great Imp Ji'ruan | 2 |
| 47 | `dragon-blood` | Dragon Blood | E | 2500 | stoneveil-summit: Dragon Eyries | Black Dragon, Blue Dragon, Bronze Dragon, Crimson Dragon, Emerald Dragon, Golden Dragon, Green Dragon, Red Dragon, Silver Dragon, Violet Dragon, White Dragon, Yellow Dragon | Nygheir the Wounded, Anatemis, the White Star | 3 |
| 48 | `phoenix-ash` | Phoenix Ash | E | 2500 | cinder-isle: Caldera (seldom); crimson-divide: Heart of the Red Waste | Magma Elemental | Ornn, God of the Forge | 4 |
| 49 | `cloudbreak-edelweiss` | Cloudbreak Edelweiss | E | 2200 | high-stoneveil: High Pass (seldom); stoneveil-summit: Windcut Ascent, Cloudbreak Ridge, Giant Steps | Glacier Giant, Peak Giant, Stormforged Giant | – | 4 |
| 50 | `brimstone-heart` | Brimstone Heart | E | 2500 | crimson-divide: Heart of the Red Waste | Great Devil Servant - Archer, Great Devil Servant - Protector, Great Devil Servant - Reaver | Archdevil Saffron | 1 |
| 51 | `gravecrown-moss` | Gravecrown Moss | E | 2000 | duskpine-forest: Shadowroot Hollow (seldom); ancient-battlefield: Mass Graves, Silent Westfield, Bloodied Trenches | Duskpine Wraith, Gravebound Legionnaire, Nocturne Castellan | Ancient Lich Ool | 3 |
| 52 | `moonshade-lily` | Moonshade Lily | E | 2200 | duskpine-forest: Shadowroot Hollow, Deep Boreal | Nightwood Vampire, Pale Monarch, Rogue Vampire Hunter | Ur-Mat, the False Dreamer | 2 |
| 53 | `starfall-dust` | Starfall Dust | L | 8000 | high-stoneveil: Dragonspine (seldom); stoneveil-summit: Dragon Eyries, Frozen Crown | Ancient Frost Dragon, Crownfire Dragon, Tempest Dragon | Anatemis, the White Star | 2 |
| 54 | `heartseed` | Heartseed | L | 7000 | verdigris-jungle: Old Growth (seldom) | – | Gaian, Avatar of the Land | 2 |
| 55 | `soulglass-shard` | Soulglass Shard | L | 7000 | duskpine-forest: Shadowroot Hollow (seldom); ancient-battlefield: Silent Westfield | Pale Monarch | Ancient Lich Ool, Ur-Mat, the False Dreamer | 1 |
| 56 | `sunheart-ember` | Sunheart Ember | L | 7500 | crimson-divide: Heart of the Red Waste (seldom) | Crownfire Dragon | Archdevil Saffron | 1 |

Their texts:

- Meadowmint: "A cool, sweet mint that grows thick in open meadows."
- Redcap Berry: "A tart red berry from forest edges; bears gorge on them."
- Riverreed: "A hollow reed from riverbanks and lake shallows, bitter and clean."
- Clearwater Moss: "Soft green moss that only grows where the water runs clear."
- Spirit Dew: "Dew gathered at dawn in old forests, faintly glowing; spirits leave it behind."
- Wolf Fang: "A wolf's fang, ground into tonics for strength."
- Bear Fat: "Rendered bear fat, the base of many salves and draughts."
- Griffon Down: "Feather-light down from a griffon's breast."
- Harpy Feather: "A stiff flight feather; harpies shed them on cliffs and ledges."
- Stonebloom Lichen: "A grey lichen that crusts the rocks of the mountains' feet."
- Mire Bulb: "A swollen marsh bulb with a sour, stinging sap."
- Saltcrust: "A crust of coarse salt scraped from salt flats and shores."
- Dune Thistle: "A tough desert thistle with a cooling milk in its stem."
- Grubroot: "A knobbly root goblins chew; it sharpens the mind more than the teeth."
- Oakbark: "Thick bark from old oaks, slow to rot and hard to break."
- Dryad Sap: "Golden sap from the heartwood of a dryad's grove; it closes wounds."
- Troll Blood: "Thick, dark troll blood that still tries to heal whatever it touches."
- Treant Heartwood: "A splinter of a treant's living core, hard as iron."
- Elemental Essence: "The bright residue a spirit or elemental leaves when it falls."
- Stormcap: "A mushroom that only fruits after thunderstorms; it tingles in the hand."
- Merfolk Scale: "A pearly scale from merfolk, cold and slick."
- Warpaint Clay: "The red clay orcs paint themselves with before battle."
- Satyr's Laurel: "A laurel sprig from the satyrs' groves, said to ward off curses."
- Bogbean: "A fat bean of the deep bogs; it slows whatever eats it."
- Glowcap: "A pale mushroom that glows in damp darkness."
- Jungle Orchid: "A brilliant orchid of the jungle's edge with a heady scent."
- Nightshade: "A dark-berried plant of shadowed woods and graves. Handle with care."
- Sunfruit: "A golden oasis fruit whose juice cleanses the blood."
- Glass Sand: "Sand fused into tiny glass beads by the desert sun."
- Frostpine Needle: "A needle of the frostpines, bitter and cold to the tongue."
- Ember Moss: "A moss that grows warm on volcanic rock and never quite cools."
- Bone Dust: "Fine dust from old bones, gathered where the dead lie thick."
- Imp Horn: "A small curled imp horn that smells of brimstone."
- Wyrm Scale: "A wyrm's scale, hard and slightly warm."
- Giant Marrow: "Marrow from a giant's bones, rich with their great strength."
- Lamia Venom: "A vial's worth of lamia venom; a drop numbs a hand."
- Obsidian Flake: "A razor-sharp flake of volcanic glass."
- Siren Pearl: "A pearl that hums faintly, as a siren's song."
- Rime Lotus: "A white lotus that blooms under ice and keeps the cold in its petals."
- Thunderglass: "Sand fused by lightning into twisting glass, still crackling."
- Tomb Myrrh: "Embalmers' myrrh from the desert tombs; it keeps corruption away."
- Old-Growth Amber: "Amber from the jungle's oldest trees, holding something still alive."
- Vampire Ash: "Grey ash from a slain vampire; it drinks the light around it."
- Abyssal Thorn: "A black thorn from the Abyssal Rift that festers in whatever it pricks."
- Blood Glass: "Red glass from the Crimson Divide's sands, said to be old blood made stone."
- Stormfeather: "A great flight feather from high griffons and wind-born things, stiff as a blade."
- Dragon Blood: "Dragon blood, smoking and red-gold; a little goes a long way."
- Phoenix Ash: "Warm ash that glows when stirred, from the hottest fires of the world."
- Cloudbreak Edelweiss: "A small white star of a flower from above the clouds."
- Brimstone Heart: "A smouldering lump of brimstone from a devil's chest."
- Gravecrown Moss: "A pale moss that grows only on the graves of the battle-slain."
- Moonshade Lily: "A lily that opens only under the moon in the darkest forests."
- Starfall Dust: "Dust of fallen stars from the highest peaks; it shines in the dark."
- Heartseed: "A seed from the heart of the oldest jungle, warm and beating faintly."
- Soulglass Shard: "A shard of glass that holds a cold, faint light like a captured soul."
- Sunheart Ember: "An ember from the heart of the Red Waste that never goes out."

**What eating one does** (Assimilator, in battle; rules in rules-b 1.10 and alch:164–221; GM8 owns the class). The buff is
computed from the potions the ingredient goes into: the two kinds of effect from the rarest potions, a third as strong at
Assimilator Level 1, half at 4, two-thirds at 6 with the special effects; 2 turns common, 3 uncommon and rare, 4 epic and
legendary, one more from Level 4, doubled by Devour. The words are the old game's own; where both HP and Mana stand here,
only the Mana arrives (part 13, fault 1).

| Ingredient | Turns (Level 1 / 4) | Eaten at Assimilator Level 1 (a third) | Level 6 (two-thirds, special effects) |
|---|---|---|---|
| Meadowmint | 2 / 3 | heals 3% of max HP each turn; +3% Strength | heals 4% of max HP each turn; +7% Strength |
| Redcap Berry | 2 / 3 | heals 3% of max HP each turn; +7% healing received | heals 3% of max HP each turn; +13% healing received |
| Riverreed | 2 / 3 | heals 2% of max HP each turn; restores 1% of max Mana each turn | removes 2 negative effects; heals 2% of max HP each turn |
| Clearwater Moss | 2 / 3 | restores 3% of max Mana each turn; +8% Water and Ice resistance | restores 4% of max Mana each turn; +17% Water and Ice resistance |
| Spirit Dew | 2 / 3 | +7% spell power; restores 2% of max Mana each turn | +13% spell power; restores 2% of max Mana each turn |
| Wolf Fang | 2 / 3 | +7% Strength; +3% critical hit chance | +13% Strength; +7% critical hit chance |
| Bear Fat | 2 / 3 | −5% weapon damage taken; +5% Armor | −10% weapon damage taken; +10% Armor |
| Griffon Down | 2 / 3 | +8% Evasion; spells aimed at you miss 5% of the time | +17% Evasion; spells aimed at you miss 10% of the time |
| Harpy Feather | 2 / 3 | +10% critical damage; +3% critical hit chance | +20% critical damage; +7% critical hit chance |
| Stonebloom Lichen | 2 / 3 | a barrier of 5% of max HP; +8% Lightning and Wind resistance | a barrier of 10% of max HP; immune to stuns and AP loss |
| Mire Bulb | 2 / 3 | weapon hits carry Plague Bomb at 33% strength | removes 1 negative effect |
| Saltcrust | 2 / 3 | +8% Dark and Death resistance; −5% spell damage taken | removes every negative effect; immune to negative effects |
| Dune Thistle | 2 / 3 | +7% Fire resistance | +13% Fire resistance |
| Grubroot | 2 / 3 | +3% spell power | +7% spell power |
| Oakbark | 2 / 3 | heals 3% of max HP each turn; +5% Armor | heals 4% of max HP each turn; +10% Armor |
| Dryad Sap | 3 / 4 | heals 4% of max HP each turn; restores 4% of max Mana each turn | removes every negative effect; heals 7% of max HP each turn |
| Troll Blood | 3 / 4 | heals 3% of max HP each turn; +7% to every attribute | heals 5% of max HP each turn; can't fall below 1 HP |
| Treant Heartwood | 3 / 4 | a barrier of 5% of max HP; −5% weapon damage taken | a barrier of 10% of max HP; immune to stuns and AP loss |
| Elemental Essence | 3 / 4 | restores 2% of max Mana each turn; +10% spell power | restores 3% of max Mana each turn; +20% spell power |
| Stormcap | 3 / 4 | +8% Lightning and Wind resistance | +17% Lightning and Wind resistance |
| Merfolk Scale | 3 / 4 | +8% Water and Ice resistance | +17% Water and Ice resistance |
| Warpaint Clay | 3 / 4 | +8% weapon damage dealt; weapon attacks ignore 7% of Armor | +17% weapon damage dealt; weapon attacks ignore 13% of Armor |
| Satyr's Laurel | 3 / 4 | +8% Dark and Death resistance; −5% spell damage taken | +17% Dark and Death resistance; −10% spell damage taken |
| Bogbean | 3 / 4 | +7% healing received | +13% healing received |
| Glowcap | 3 / 4 | +10% spell power | +20% spell power |
| Jungle Orchid | 3 / 4 | restores 2% of max Mana each turn; +5% Evasion | restores 3% of max Mana each turn; +10% Evasion |
| Nightshade | 3 / 4 | +8% Evasion; spells aimed at you miss 5% of the time | +17% Evasion; spells aimed at you miss 10% of the time |
| Sunfruit | 3 / 4 |  | rises again once with 20% of max HP after falling; removes every negative effect |
| Glass Sand | 3 / 4 | +10% critical damage; weapon attacks ignore 7% of Armor | +20% critical damage; weapon attacks ignore 13% of Armor |
| Frostpine Needle | 3 / 4 | +8% Water and Ice resistance | +17% Water and Ice resistance |
| Ember Moss | 3 / 4 | +7% every element's resistance | rises again once with 20% of max HP after falling; +13% every element's resistance |
| Bone Dust | 3 / 4 | +8% Dark and Death resistance | +17% Dark and Death resistance |
| Imp Horn | 3 / 4 | +8% weapon damage dealt | +17% weapon damage dealt |
| Wyrm Scale | 3 / 4 | +10% damage to bosses, Empowered and Sparkling enemies; weapon attacks ignore 7% of Armor | +20% damage to bosses, Empowered and Sparkling enemies; weapon attacks ignore 13% of Armor |
| Giant Marrow | 3 / 4 | +12% to every attribute; +5% weapon damage dealt | +23% to every attribute; +10% weapon damage dealt |
| Lamia Venom | 3 / 4 | weapon hits carry Deathcap Essence at 33% strength | weapon hits carry Deathcap Essence at 67% strength |
| Obsidian Flake | 3 / 4 | a barrier of 5% of max HP | immune to negative effects; a barrier of 10% of max HP |
| Siren Pearl | 3 / 4 | +10% spell power; spells cost 8% less Mana | +20% spell power; spells cost 17% less Mana |
| Rime Lotus | 3 / 4 | +7% every element's resistance | +13% every element's resistance |
| Thunderglass | 3 / 4 | +10% spell power | +1 AP each turn; +20% spell power |
| Tomb Myrrh | 3 / 4 |  | immune to negative effects; removes every negative effect |
| Old-Growth Amber | 3 / 4 | heals 3% of max HP each turn; +5% healing received | heals 5% of max HP each turn; +10% healing received |
| Vampire Ash | 3 / 4 | +8% Evasion; spells aimed at you miss 5% of the time | +17% Evasion; spells aimed at you miss 10% of the time |
| Abyssal Thorn | 3 / 4 | weapon hits carry Plague Bomb at 33% strength | weapon hits carry Plague Bomb at 67% strength |
| Blood Glass | 3 / 4 | +10% damage to bosses, Empowered and Sparkling enemies | +20% damage to bosses, Empowered and Sparkling enemies |
| Stormfeather | 3 / 4 | +10% critical damage; +2% critical hit chance | +1 AP each turn; +20% critical damage |
| Dragon Blood | 4 / 5 | +12% to every attribute; heals 2% of max HP each turn | +23% to every attribute; heals 3% of max HP each turn |
| Phoenix Ash | 4 / 5 | heals 2% of max HP each turn | heals 3% of max HP each turn; can't fall below 1 HP |
| Cloudbreak Edelweiss | 4 / 5 | heals 2% of max HP each turn; restores 2% of max Mana each turn | heals 3% of max HP each turn; restores 3% of max Mana each turn |
| Brimstone Heart | 4 / 5 | +10% damage to bosses, Empowered and Sparkling enemies | +20% damage to bosses, Empowered and Sparkling enemies |
| Gravecrown Moss | 4 / 5 | weapon hits carry Plague Bomb at 33% strength | immune to negative effects |
| Moonshade Lily | 4 / 5 | heals 3% of max HP each turn; restores 3% of max Mana each turn | removes every negative effect; heals 5% of max HP each turn |
| Starfall Dust | 4 / 5 | heals 2% of max HP each turn; restores 2% of max Mana each turn | heals 3% of max HP each turn; restores 3% of max Mana each turn |
| Heartseed | 4 / 5 | heals 3% of max HP each turn; restores 3% of max Mana each turn | removes every negative effect; heals 5% of max HP each turn |
| Soulglass Shard | 4 / 5 |  | can't fall below 1 HP |
| Sunheart Ember | 4 / 5 | +12% to every attribute; +5% weapon damage dealt | +23% to every attribute; +10% weapon damage dealt |

### 2.3 The 71 consumables

| # | Id (`consumable-` …) | Name | Kind | R | Silver | Recipe (ingredients) | Text |
|---|---|---|---|---|---|---|---|
| 1 | `camping-supplies` | Camping Supplies | camping | C | 80 | – | Allows you to camp anywhere. |
| 2 | `spring-trap` | Spring Trap | trap | C | 150 | – | Triggers when an enemy uses a melee attack, dealing either 20 damage or 10% of that enemy's maximum HP, whichever is lower. |
| 3 | `spell-rune-trap` | Spell Rune Trap | trap | U | 800 | – | Triggers when an enemy damages you with a ranged attack or spell, reducing that damage by 10% and dealing the prevented damage to the attacker. |
| 4 | `sentry-trap` | Sentry Trap | trap | C | 200 | – | Place around yourself or an ally. When an enemy attacks them, deal either 25 damage or 10% of that enemy's maximum HP, whichever is lower. |
| 5 | `tripwire` | Tripwire | trap | C | 250 | – | Triggers when an enemy uses a melee attack on you: it loses 1 AP on its next turn. |
| 6 | `smoke-trap` | Smoke Trap | trap | U | 900 | – | Triggers when an enemy attacks you: you and your allies gain +20% Evasion until your next turn. |
| 7 | `frost-glyph` | Frost Glyph | trap | R | 2800 | – | Triggers when an enemy damages you with a spell: its Speed drops by 25% for 2 turns. |
| 8 | `weighted-net` | Weighted Net | trap | E | 6500 | – | Triggers when an enemy uses a melee attack on you: it is stunned for 1 turn. |
| 9 | `gravity-well` | Gravity Well | trap | L | 16000 | – | Triggers when an enemy attacks you: every enemy loses 2 AP on its next turn. |
| 10 | `potion-of-lesser-health` | Potion of Lesser Health | health/mana (hp), **outside** | C | 450 | Meadowmint + Redcap Berry + Riverreed | Heals 25 HP plus 10% of the target's maximum HP. |
| 11 | `potion-of-health` | Potion of Health | health/mana (hp), **outside** | U | 1200 | Meadowmint + Redcap Berry + Dryad Sap | Heals 50 HP plus 15% of the target's maximum HP. |
| 12 | `potion-of-lesser-mana` | Potion of Lesser Mana | health/mana (mana), **outside** | C | 400 | Spirit Dew + Clearwater Moss + Riverreed | Restores 10 Mana plus 5% of the target's maximum Mana. |
| 13 | `potion-of-mana` | Potion of Mana | health/mana (mana), **outside** | U | 1000 | Spirit Dew + Clearwater Moss + Elemental Essence | Restores 20 Mana plus 10% of the target's maximum Mana. |
| 14 | `potion-of-greater-health` | Potion of Greater Health | health/mana (hp), **outside** | R | 3500 | Redcap Berry + Troll Blood + Old-Growth Amber | Heals 75 HP plus 15% of the target's maximum HP. |
| 15 | `potion-of-greater-mana` | Potion of Greater Mana | health/mana (mana), **outside** | R | 3000 | Clearwater Moss + Elemental Essence + Siren Pearl | Restores 30 Mana plus 15% of the target's maximum Mana. |
| 16 | `potion-of-superior-health` | Potion of Superior Health | health/mana (hp), **outside** | E | 8000 | Troll Blood + Old-Growth Amber + Phoenix Ash | Heals 100 HP plus 20% of the target's maximum HP. |
| 17 | `potion-of-superior-mana` | Potion of Superior Mana | health/mana (mana), **outside** | E | 7000 | Elemental Essence + Siren Pearl + Cloudbreak Edelweiss | Restores 40 Mana plus 20% of the target's maximum Mana. |
| 18 | `potion-of-ultimate-health` | Potion of Ultimate Health | health/mana (hp), **outside** | L | 18000 | Troll Blood + Phoenix Ash + Heartseed | Heals 200 HP plus 25% of the target's maximum HP. |
| 19 | `potion-of-ultimate-mana` | Potion of Ultimate Mana | health/mana (mana), **outside** | L | 16000 | Elemental Essence + Cloudbreak Edelweiss + Starfall Dust | Restores 50 Mana plus 20% of the target's maximum Mana. |
| 20 | `draught-of-vigor` | Draught of Vigor | potion | C | 350 | Wolf Fang + Bear Fat + Meadowmint | +10% Strength. Lasts 3 turns. |
| 21 | `mindspark-tonic` | Mindspark Tonic | potion | C | 400 | Spirit Dew + Clearwater Moss + Grubroot | +10% spell power. Lasts 3 turns. |
| 22 | `barkskin-tonic` | Barkskin Tonic | potion | C | 350 | Oakbark + Stonebloom Lichen + Bear Fat | +15% Armor. Lasts 3 turns. |
| 23 | `swiftwind-draught` | Swiftwind Draught | potion | C | 400 | Griffon Down + Harpy Feather + Meadowmint | +10% Speed (your turns come sooner). Lasts 3 turns. |
| 24 | `hawkeye-drops` | Hawkeye Drops | potion | C | 350 | Harpy Feather + Saltcrust + Redcap Berry | +10% hit chance with weapons. Lasts 3 turns. |
| 25 | `antidote` | Antidote | potion, **outside** | C | 300 | Riverreed + Saltcrust + Mire Bulb | Removes one negative effect (a poison first, if any). |
| 26 | `mending-draught` | Mending Draught | potion | C | 450 | Meadowmint + Oakbark + Clearwater Moss | Heals 4% of max HP at the start of each of your turns. Lasts 4 turns. |
| 27 | `emberward-tonic` | Emberward Tonic | potion | C | 400 | Saltcrust + Dune Thistle + Clearwater Moss | +20% Fire resistance. Lasts 4 turns. |
| 28 | `elixir-of-might` | Elixir of Might | potion | U | 1100 | Wolf Fang + Troll Blood + Warpaint Clay | +20% Strength. Lasts 3 turns. |
| 29 | `arcane-draught` | Arcane Draught | potion | U | 1200 | Spirit Dew + Elemental Essence + Glowcap | +20% spell power. Lasts 3 turns. |
| 30 | `stoneskin-potion` | Stoneskin Potion | potion | U | 1200 | Stonebloom Lichen + Treant Heartwood + Bear Fat | -15% weapon damage taken. Lasts 3 turns. |
| 31 | `spellward-potion` | Spellward Potion | potion | U | 1200 | Elemental Essence + Saltcrust + Satyr's Laurel | -15% spell damage taken. Lasts 3 turns. |
| 32 | `catseye-potion` | Catseye Potion | potion | U | 1000 | Griffon Down + Harpy Feather + Jungle Orchid | +15% Evasion. Lasts 3 turns. |
| 33 | `potion-of-precision` | Potion of Precision | potion | U | 1300 | Harpy Feather + Glass Sand + Wolf Fang | +10% critical hit chance. Lasts 3 turns. |
| 34 | `tidal-ward` | Tidal Ward | potion | U | 1000 | Merfolk Scale + Frostpine Needle + Clearwater Moss | +25% Water and Ice resistance. Lasts 4 turns. |
| 35 | `storm-ward` | Storm Ward | potion | U | 1000 | Stormcap + Griffon Down + Stonebloom Lichen | +25% Lightning and Wind resistance. Lasts 4 turns. |
| 36 | `grave-ward` | Grave Ward | potion | U | 1100 | Bone Dust + Saltcrust + Satyr's Laurel | +25% Dark and Death resistance. Lasts 4 turns. |
| 37 | `clarity-draught` | Clarity Draught | potion, **outside** | U | 900 | Riverreed + Saltcrust + Sunfruit | Removes up to two negative effects. |
| 38 | `manaflow-tonic` | Manaflow Tonic | potion | U | 1100 | Clearwater Moss + Elemental Essence + Jungle Orchid | Restores 5% of max Mana at the start of each of your turns. Lasts 4 turns. |
| 39 | `bloodroot-tonic` | Bloodroot Tonic | potion | U | 1000 | Redcap Berry + Dryad Sap + Bogbean | +20% healing received. Lasts 4 turns. |
| 40 | `berserkers-brew` | Berserker's Brew | potion | R | 3000 | Troll Blood + Warpaint Clay + Imp Horn | +25% weapon damage dealt, but -10% Armor. Lasts 3 turns. |
| 41 | `sorcerers-philtre` | Sorcerer's Philtre | potion | R | 3500 | Elemental Essence + Glowcap + Thunderglass | +30% spell power. Lasts 3 turns. |
| 42 | `potion-of-steadfastness` | Potion of Steadfastness | potion | R | 3000 | Stonebloom Lichen + Treant Heartwood + Giant Marrow | Immune to stuns and AP loss. Lasts 4 turns. |
| 43 | `duelists-draught` | Duelist's Draught | potion | R | 3500 | Harpy Feather + Glass Sand + Stormfeather | +30% critical damage and +5% critical hit chance. Lasts 3 turns. |
| 44 | `wraithstep-elixir` | Wraithstep Elixir | potion | R | 3500 | Nightshade + Vampire Ash + Griffon Down | +25% Evasion, and spells aimed at you miss 15% of the time. Lasts 3 turns. |
| 45 | `bulwark-potion` | Bulwark Potion | potion | R | 3000 | Treant Heartwood + Obsidian Flake + Stonebloom Lichen | A barrier of 15% of max HP that takes damage first. Lasts 3 turns (what's left then fades). |
| 46 | `elixir-of-renewal` | Elixir of Renewal | potion | R | 3500 | Dryad Sap + Troll Blood + Old-Growth Amber | Heals 7% of max HP at the start of each of your turns, and +15% healing received. Lasts 4 turns. |
| 47 | `prismatic-ward` | Prismatic Ward | potion | R | 4000 | Elemental Essence + Ember Moss + Rime Lotus | +20% resistance to every element. Lasts 3 turns. |
| 48 | `piercing-draught` | Piercing Draught | potion | R | 3000 | Wyrm Scale + Glass Sand + Warpaint Clay | Weapon attacks ignore 20% of the target's Armor. Lasts 3 turns. |
| 49 | `purging-elixir` | Purging Elixir | potion, **outside** | R | 2800 | Saltcrust + Sunfruit + Tomb Myrrh | Removes every negative effect; none can take hold until your next turn. The protection lasts until your next turn. |
| 50 | `titans-draught` | Titan's Draught | potion | E | 9000 | Giant Marrow + Troll Blood + Dragon Blood | +20% to every attribute. Lasts 3 turns. |
| 51 | `elixir-of-the-unbroken` | Elixir of the Unbroken | potion | E | 8000 | Tomb Myrrh + Obsidian Flake + Gravecrown Moss | Immune to every negative effect (those you have stay). Lasts 3 turns. |
| 52 | `draught-of-haste` | Draught of Haste | potion | E | 9000 | Stormfeather + Thunderglass + Cloudbreak Edelweiss | +1 AP at the start of each of your turns. Lasts 3 turns. |
| 53 | `giantsbane-draught` | Giantsbane Draught | potion | E | 8500 | Wyrm Scale + Blood Glass + Brimstone Heart | +30% damage dealt to bosses and Empowered or Sparkling enemies. Lasts 4 turns. |
| 54 | `phoenix-tonic` | Phoenix Tonic | potion | E | 9500 | Phoenix Ash + Ember Moss + Sunfruit | If you fall, you rise again once with 30% of max HP. Lasts 4 turns. |
| 55 | `archmages-elixir` | Archmage's Elixir | potion | E | 9000 | Elemental Essence + Siren Pearl + Moonshade Lily | +30% spell power, and spells cost 25% less Mana. Lasts 3 turns. |
| 56 | `elixir-of-ascendance` | Elixir of Ascendance | potion | L | 24000 | Dragon Blood + Giant Marrow + Sunheart Ember | +35% to every attribute and +15% damage dealt; afterwards -15% to every attribute for 2 turns. Lasts 3 turns. |
| 57 | `undying-draught` | Undying Draught | potion | L | 22000 | Phoenix Ash + Troll Blood + Soulglass Shard | You can't fall below 1 HP; when it ends you heal 20% of max HP. Lasts 2 turns. |
| 58 | `panacea` | Panacea | potion, **outside** | L | 20000 | Heartseed + Dryad Sap + Moonshade Lily | Heals 40% of max HP and Mana, removes every negative effect, and none can take hold. The immunity lasts 2 turns. |
| 59 | `elixir-of-kinship` | Elixir of Kinship | potion | L | 25000 | Starfall Dust + Cloudbreak Edelweiss + Dragon Blood | Every ally heals 25% of max HP and gains +15% to every attribute. Lasts 3 turns. |
| 60 | `toxic-vial` | Toxic Vial | poison | C | 350 | Mire Bulb + Grubroot + Dune Thistle | Thrown at an enemy: nature damage of 6 plus 2% of its max HP at the start of each of its turns. Lasts 3 turns. Bosses take it at half strength. |
| 61 | `blinding-powder` | Blinding Powder | poison | C | 300 | Saltcrust + Dune Thistle + Stonebloom Lichen | Thrown at an enemy: -15% hit chance. Lasts 2 turns. Bosses take it at half strength. |
| 62 | `corrosive-flask` | Corrosive Flask | poison | U | 1000 | Mire Bulb + Saltcrust + Ember Moss | Thrown at an enemy: -20% Armor. Lasts 3 turns. Bosses take it at half strength. |
| 63 | `enfeebling-vial` | Enfeebling Vial | poison | U | 1100 | Nightshade + Bogbean + Bone Dust | Thrown at an enemy: -15% damage dealt (attacks and spells). Lasts 3 turns. Bosses take it at half strength. |
| 64 | `viper-flask` | Viper Flask | poison | U | 1300 | Nightshade + Mire Bulb + Bogbean | Thrown at an enemy: nature damage of 12 plus 3% of its max HP each turn, and -25% healing received. Lasts 3 turns. Bosses take it at half strength. |
| 65 | `sluggards-dust` | Sluggard's Dust | poison | U | 1000 | Bogbean + Glowcap + Frostpine Needle | Thrown at an enemy: -20% Speed. Lasts 3 turns. Bosses take it at half strength. |
| 66 | `paralytic-toxin` | Paralytic Toxin | poison | R | 3500 | Lamia Venom + Glowcap + Imp Horn | Thrown at an enemy: 35% chance to stun it for 1 turn, and it loses 1 AP on its next turn. Lasts 1 turn. Bosses take it at half strength. |
| 67 | `hexing-vial` | Hexing Vial | poison | R | 3200 | Abyssal Thorn + Imp Horn + Bone Dust | Thrown at an enemy: -20% resistance to every element. Lasts 3 turns. Bosses take it at half strength. |
| 68 | `wyrmbane-venom` | Wyrmbane Venom | poison | R | 3800 | Lamia Venom + Nightshade + Wyrm Scale | Thrown at an enemy: nature damage of 20 plus 4% of its max HP each turn. Lasts 4 turns. Bosses take it at half strength. |
| 69 | `mindrot-toxin` | Mindrot Toxin | poison | R | 3000 | Vampire Ash + Glowcap + Nightshade | Thrown at an enemy: -20% Intelligence and Wisdom (its spells weaken). Lasts 3 turns. Bosses take it at half strength. |
| 70 | `plague-bomb` | Plague Bomb | poison | E | 8500 | Abyssal Thorn + Gravecrown Moss + Mire Bulb | Thrown at every enemy: nature damage of 15 plus 2% of max HP each turn, and -15% Armor. Lasts 3 turns. Bosses take it at half strength. |
| 71 | `deathcap-essence` | Deathcap Essence | poison | E | 9000 | Lamia Venom + Vampire Ash + Gravecrown Moss | Thrown at an enemy: nature damage of 35 plus 5% of its max HP each turn, -50% healing received, -15% to every attribute. Lasts 3 turns. Bosses take it at half strength. |

Their effects as data, and the words `describeEffects` (apo:65–102) has for them (used only for eaten ingredients today):

| Name | Effects in the data | The old game's words for them (`describeEffects`) |
|---|---|---|
| Camping Supplies | none | – |
| Spring Trap | trap-spring{amount:10, cap:20, recipient:self} | trap-spring |
| Spell Rune Trap | trap-spell-rune{amount:10, recipient:self} | trap-spell-rune |
| Sentry Trap | trap-sentry{amount:10, cap:25, recipient:friendly-target} | trap-sentry |
| Tripwire | trap-tripwire{amount:1, recipient:self} | trap-tripwire |
| Smoke Trap | trap-smoke{amount:20, recipient:self} | trap-smoke |
| Frost Glyph | trap-frost-glyph{amount:25, durationTurns:2, recipient:self} | trap-frost-glyph |
| Weighted Net | trap-weighted-net{amount:1, recipient:self} | trap-weighted-net |
| Gravity Well | trap-gravity-well{amount:2, recipient:self} | trap-gravity-well |
| Potion of Lesser Health | heal{amount:25, maxPercent:10, recipient:friendly-target} | heals 10% of max HP |
| Potion of Health | heal{amount:50, maxPercent:15, recipient:friendly-target} | heals 15% of max HP |
| Potion of Lesser Mana | restore-mana{amount:10, maxPercent:5, recipient:friendly-target} | restores 5% of max Mana |
| Potion of Mana | restore-mana{amount:20, maxPercent:10, recipient:friendly-target} | restores 10% of max Mana |
| Potion of Greater Health | heal{amount:75, maxPercent:15, recipient:friendly-target} | heals 15% of max HP |
| Potion of Greater Mana | restore-mana{amount:30, maxPercent:15, recipient:friendly-target} | restores 15% of max Mana |
| Potion of Superior Health | heal{amount:100, maxPercent:20, recipient:friendly-target} | heals 20% of max HP |
| Potion of Superior Mana | restore-mana{amount:40, maxPercent:20, recipient:friendly-target} | restores 20% of max Mana |
| Potion of Ultimate Health | heal{amount:200, maxPercent:25, recipient:friendly-target} | heals 25% of max HP |
| Potion of Ultimate Mana | restore-mana{amount:50, maxPercent:20, recipient:friendly-target} | restores 20% of max Mana |
| Draught of Vigor | stat-percent{amount:10, durationTurns:3, recipient:friendly-target, target:strength} | +10% Strength |
| Mindspark Tonic | spell-power-percent{amount:10, durationTurns:3, recipient:friendly-target} | +10% spell power |
| Barkskin Tonic | defense-percent{amount:15, durationTurns:3, recipient:friendly-target, target:armor} | +15% Armor |
| Swiftwind Draught | stat-percent{amount:10, durationTurns:3, recipient:friendly-target, target:speed} | +10% Speed |
| Hawkeye Drops | weapon-hit-percent{amount:10, durationTurns:3, recipient:friendly-target} | +10% hit chance |
| Antidote | cure{amount:1, poisonFirst:true, recipient:friendly-target} | removes 1 negative effect |
| Mending Draught | turn-start-restore-percent{amount:0, hp:4, durationTurns:4, recipient:friendly-target} | heals 4% of max HP each turn |
| Emberward Tonic | element-resistance-percent{amount:20, durationTurns:4, recipient:friendly-target, elements:[fire]} | +20% Fire resistance |
| Elixir of Might | stat-percent{amount:20, durationTurns:3, recipient:friendly-target, target:strength} | +20% Strength |
| Arcane Draught | spell-power-percent{amount:20, durationTurns:3, recipient:friendly-target} | +20% spell power |
| Stoneskin Potion | incoming-weapon-damage-percent{amount:-15, durationTurns:3, recipient:friendly-target} | −15% weapon damage taken |
| Spellward Potion | incoming-spell-damage-percent{amount:-15, durationTurns:3, recipient:friendly-target} | −15% spell damage taken |
| Catseye Potion | defense-percent{amount:15, durationTurns:3, recipient:friendly-target, target:evasion} | +15% Evasion |
| Potion of Precision | crit-chance-percent{amount:10, durationTurns:3, recipient:friendly-target} | +10% critical hit chance |
| Tidal Ward | element-resistance-percent{amount:25, durationTurns:4, recipient:friendly-target, elements:[water,ice]} | +25% Water and Ice resistance |
| Storm Ward | element-resistance-percent{amount:25, durationTurns:4, recipient:friendly-target, elements:[lightning,wind]} | +25% Lightning and Wind resistance |
| Grave Ward | element-resistance-percent{amount:25, durationTurns:4, recipient:friendly-target, elements:[dark,death]} | +25% Dark and Death resistance |
| Clarity Draught | cure{amount:2, recipient:friendly-target} | removes 2 negative effects |
| Manaflow Tonic | turn-start-restore-percent{amount:0, mana:5, durationTurns:4, recipient:friendly-target} | restores 5% of max Mana each turn |
| Bloodroot Tonic | healing-received-percent{amount:20, durationTurns:4, recipient:friendly-target} | +20% healing received |
| Berserker's Brew | outgoing-attack-damage-percent{amount:25, durationTurns:3, recipient:friendly-target, attackKinds:[melee,ranged]}; defense-percent{amount:-10, durationTurns:3, recipient:friendly-target, target:armor} | +25% weapon damage dealt, −10% Armor |
| Sorcerer's Philtre | spell-power-percent{amount:30, durationTurns:3, recipient:friendly-target} | +30% spell power |
| Potion of Steadfastness | control-immune{amount:1, durationTurns:4, recipient:friendly-target} | immune to stuns and AP loss |
| Duelist's Draught | crit-damage-percent{amount:30, durationTurns:3, recipient:friendly-target}; crit-chance-percent{amount:5, durationTurns:3, recipient:friendly-target} | +30% critical damage, +5% critical hit chance |
| Wraithstep Elixir | defense-percent{amount:25, durationTurns:3, recipient:friendly-target, target:evasion}; incoming-spell-miss-chance{amount:15, durationTurns:3, recipient:friendly-target} | +25% Evasion, spells aimed at you miss 15% of the time |
| Bulwark Potion | barrier-percent{amount:15, durationTurns:3, recipient:friendly-target} | a barrier of 15% of max HP |
| Elixir of Renewal | turn-start-restore-percent{amount:0, hp:7, durationTurns:4, recipient:friendly-target}; healing-received-percent{amount:15, durationTurns:4, recipient:friendly-target} | heals 7% of max HP each turn, +15% healing received |
| Prismatic Ward | element-resistance-percent{amount:20, durationTurns:3, recipient:friendly-target} | +20% every element's resistance |
| Piercing Draught | armor-pierce-percent{amount:20, durationTurns:3, recipient:friendly-target} | weapon attacks ignore 20% of Armor |
| Purging Elixir | cure{amount:99, recipient:friendly-target}; debuff-immune{amount:1, durationTurns:1, recipient:friendly-target} | removes every negative effect, immune to negative effects |
| Titan's Draught | all-stats-percent{amount:20, durationTurns:3, recipient:friendly-target} | +20% to every attribute |
| Elixir of the Unbroken | debuff-immune{amount:1, durationTurns:3, recipient:friendly-target} | immune to negative effects |
| Draught of Haste | turn-start-ap{amount:1, durationTurns:3, recipient:friendly-target} | +1 AP each turn |
| Giantsbane Draught | elite-damage-percent{amount:30, durationTurns:4, recipient:friendly-target} | +30% damage to bosses, Empowered and Sparkling enemies |
| Phoenix Tonic | rise-again-percent{amount:30, durationTurns:4, recipient:friendly-target} | rises again once with 30% of max HP after falling |
| Archmage's Elixir | spell-power-percent{amount:30, durationTurns:3, recipient:friendly-target}; spell-cost-percent{amount:25, durationTurns:3, recipient:friendly-target} | +30% spell power, spells cost 25% less Mana |
| Elixir of Ascendance | all-stats-percent{amount:35, durationTurns:3, recipient:friendly-target, aftermath:[all-stats-percent{amount:-15, durationTurns:2}]}; outgoing-attack-damage-percent{amount:15, durationTurns:3, recipient:friendly-target}; spell-power-percent{amount:15, durationTurns:3, recipient:friendly-target} | +35% to every attribute, +15% weapon damage dealt, +15% spell power |
| Undying Draught | undying{amount:1, durationTurns:2, recipient:friendly-target, healPercent:20} | can't fall below 1 HP |
| Panacea | heal{amount:0, maxPercent:40, recipient:friendly-target}; restore-mana{amount:0, maxPercent:40, recipient:friendly-target}; cure{amount:99, recipient:friendly-target}; debuff-immune{amount:1, durationTurns:2, recipient:friendly-target} | heals 40% of max HP, restores 40% of max Mana, removes every negative effect, immune to negative effects |
| Elixir of Kinship | heal{amount:0, maxPercent:25, recipient:all-allies}; all-stats-percent{amount:15, durationTurns:3, recipient:all-allies} | heals 25% of max HP, +15% to every attribute |
| Toxic Vial | poison-dot{amount:6, durationTurns:3, recipient:target, percentMaxHp:2} | 6 plus 2% of max HP Nature damage each turn |
| Blinding Powder | weapon-hit-percent{amount:-15, durationTurns:2, recipient:target} | −15% hit chance |
| Corrosive Flask | defense-percent{amount:-20, durationTurns:3, recipient:target, target:armor} | −20% Armor |
| Enfeebling Vial | outgoing-attack-damage-percent{amount:-15, durationTurns:3, recipient:target}; spell-power-percent{amount:-15, durationTurns:3, recipient:target} | −15% weapon damage dealt, −15% spell power |
| Viper Flask | poison-dot{amount:12, durationTurns:3, recipient:target, percentMaxHp:3}; healing-received-percent{amount:-25, durationTurns:3, recipient:target} | 12 plus 3% of max HP Nature damage each turn, −25% healing received |
| Sluggard's Dust | stat-percent{amount:-20, durationTurns:3, recipient:target, target:speed} | −20% Speed |
| Paralytic Toxin | stun-chance{amount:35, durationTurns:1, recipient:target}; root-ap{amount:1, recipient:target} | 35% chance to stun, −1 AP next turn |
| Hexing Vial | element-resistance-percent{amount:-20, durationTurns:3, recipient:target} | −20% every element's resistance |
| Wyrmbane Venom | poison-dot{amount:20, durationTurns:4, recipient:target, percentMaxHp:4} | 20 plus 4% of max HP Nature damage each turn |
| Mindrot Toxin | stat-percent{amount:-20, durationTurns:3, recipient:target, target:intelligence}; stat-percent{amount:-20, durationTurns:3, recipient:target, target:wisdom} | −20% Intelligence, −20% Wisdom |
| Plague Bomb | poison-dot{amount:15, durationTurns:3, recipient:all-enemies, percentMaxHp:2}; defense-percent{amount:-15, durationTurns:3, recipient:all-enemies, target:armor} | 15 plus 2% of max HP Nature damage each turn, −15% Armor |
| Deathcap Essence | poison-dot{amount:35, durationTurns:3, recipient:target, percentMaxHp:5}; healing-received-percent{amount:-50, durationTurns:3, recipient:target}; all-stats-percent{amount:-15, durationTurns:3, recipient:target} | 35 plus 5% of max HP Nature damage each turn, −50% healing received, −15% to every attribute |

### 2.4 The 62 recipes

Silver throughout. "They cost" is buying all three at the Apothecary; "it sells for" is half the product's price without a
class.

| # | Makes | R | Ingredients | They cost | It sells for | Gain | Recipe's price |
|---|---|---|---|---|---|---|---|
| 1 | Potion of Lesser Health (known from the start) | C | Meadowmint (C), Redcap Berry (C), Riverreed (C) | 120 | 225 | +105 | 4500 |
| 2 | Potion of Health | U | Meadowmint (C), Redcap Berry (C), Dryad Sap (U) | 280 | 600 | +320 | 12000 |
| 3 | Potion of Greater Health | R | Redcap Berry (C), Troll Blood (U), Old-Growth Amber (R) | 1090 | 1750 | +660 | 35000 |
| 4 | Potion of Superior Health | E | Troll Blood (U), Old-Growth Amber (R), Phoenix Ash (E) | 3550 | 4000 | +450 | 80000 |
| 5 | Potion of Ultimate Health | L | Troll Blood (U), Phoenix Ash (E), Heartseed (L) | 9750 | 9000 | -750 | 180000 |
| 6 | Potion of Lesser Mana (known from the start) | C | Spirit Dew (C), Clearwater Moss (C), Riverreed (C) | 150 | 200 | +50 | 4000 |
| 7 | Potion of Mana | U | Spirit Dew (C), Clearwater Moss (C), Elemental Essence (U) | 360 | 500 | +140 | 10000 |
| 8 | Potion of Greater Mana | R | Clearwater Moss (C), Elemental Essence (U), Siren Pearl (R) | 1200 | 1500 | +300 | 30000 |
| 9 | Potion of Superior Mana | E | Elemental Essence (U), Siren Pearl (R), Cloudbreak Edelweiss (E) | 3350 | 3500 | +150 | 70000 |
| 10 | Potion of Ultimate Mana | L | Elemental Essence (U), Cloudbreak Edelweiss (E), Starfall Dust (L) | 10450 | 8000 | -2450 | 160000 |
| 11 | Draught of Vigor | C | Wolf Fang (C), Bear Fat (C), Meadowmint (C) | 140 | 175 | +35 | 3500 |
| 12 | Mindspark Tonic | C | Spirit Dew (C), Clearwater Moss (C), Grubroot (C) | 150 | 200 | +50 | 4000 |
| 13 | Barkskin Tonic | C | Oakbark (C), Stonebloom Lichen (C), Bear Fat (C) | 150 | 175 | +25 | 3500 |
| 14 | Swiftwind Draught | C | Griffon Down (C), Harpy Feather (C), Meadowmint (C) | 160 | 200 | +40 | 4000 |
| 15 | Hawkeye Drops | C | Harpy Feather (C), Saltcrust (C), Redcap Berry (C) | 140 | 175 | +35 | 3500 |
| 16 | Antidote | C | Riverreed (C), Saltcrust (C), Mire Bulb (C) | 120 | 150 | +30 | 3000 |
| 17 | Mending Draught | C | Meadowmint (C), Oakbark (C), Clearwater Moss (C) | 140 | 225 | +85 | 4500 |
| 18 | Emberward Tonic | C | Saltcrust (C), Dune Thistle (C), Clearwater Moss (C) | 140 | 200 | +60 | 4000 |
| 19 | Elixir of Might | U | Wolf Fang (C), Troll Blood (U), Warpaint Clay (U) | 480 | 550 | +70 | 11000 |
| 20 | Arcane Draught | U | Spirit Dew (C), Elemental Essence (U), Glowcap (U) | 530 | 600 | +70 | 12000 |
| 21 | Stoneskin Potion | U | Stonebloom Lichen (C), Treant Heartwood (U), Bear Fat (C) | 320 | 600 | +280 | 12000 |
| 22 | Spellward Potion | U | Elemental Essence (U), Saltcrust (C), Satyr's Laurel (U) | 470 | 600 | +130 | 12000 |
| 23 | Catseye Potion | U | Griffon Down (C), Harpy Feather (C), Jungle Orchid (U) | 320 | 500 | +180 | 10000 |
| 24 | Potion of Precision | U | Harpy Feather (C), Glass Sand (U), Wolf Fang (C) | 310 | 650 | +340 | 13000 |
| 25 | Tidal Ward | U | Merfolk Scale (U), Frostpine Needle (U), Clearwater Moss (C) | 490 | 500 | +10 | 10000 |
| 26 | Storm Ward | U | Stormcap (U), Griffon Down (C), Stonebloom Lichen (C) | 310 | 500 | +190 | 10000 |
| 27 | Grave Ward | U | Bone Dust (U), Saltcrust (C), Satyr's Laurel (U) | 400 | 550 | +150 | 11000 |
| 28 | Clarity Draught | U | Riverreed (C), Saltcrust (C), Sunfruit (U) | 280 | 450 | +170 | 9000 |
| 29 | Manaflow Tonic | U | Clearwater Moss (C), Elemental Essence (U), Jungle Orchid (U) | 500 | 550 | +50 | 11000 |
| 30 | Bloodroot Tonic | U | Redcap Berry (C), Dryad Sap (U), Bogbean (U) | 420 | 500 | +80 | 10000 |
| 31 | Berserker's Brew | R | Troll Blood (U), Warpaint Clay (U), Imp Horn (U) | 650 | 1500 | +850 | 30000 |
| 32 | Sorcerer's Philtre | R | Elemental Essence (U), Glowcap (U), Thunderglass (R) | 1270 | 1750 | +480 | 35000 |
| 33 | Potion of Steadfastness | R | Stonebloom Lichen (C), Treant Heartwood (U), Giant Marrow (R) | 970 | 1500 | +530 | 30000 |
| 34 | Duelist's Draught | R | Harpy Feather (C), Glass Sand (U), Stormfeather (R) | 960 | 1750 | +790 | 35000 |
| 35 | Wraithstep Elixir | R | Nightshade (U), Vampire Ash (R), Griffon Down (C) | 1060 | 1750 | +690 | 35000 |
| 36 | Bulwark Potion | R | Treant Heartwood (U), Obsidian Flake (R), Stonebloom Lichen (C) | 870 | 1500 | +630 | 30000 |
| 37 | Elixir of Renewal | R | Dryad Sap (U), Troll Blood (U), Old-Growth Amber (R) | 1250 | 1750 | +500 | 35000 |
| 38 | Prismatic Ward | R | Elemental Essence (U), Ember Moss (U), Rime Lotus (R) | 1270 | 2000 | +730 | 40000 |
| 39 | Piercing Draught | R | Wyrm Scale (R), Glass Sand (U), Warpaint Clay (U) | 1180 | 1500 | +320 | 30000 |
| 40 | Purging Elixir | R | Saltcrust (C), Sunfruit (U), Tomb Myrrh (R) | 940 | 1400 | +460 | 28000 |
| 41 | Titan's Draught | E | Giant Marrow (R), Troll Blood (U), Dragon Blood (E) | 3450 | 4500 | +1050 | 90000 |
| 42 | Elixir of the Unbroken | E | Tomb Myrrh (R), Obsidian Flake (R), Gravecrown Moss (E) | 3300 | 4000 | +700 | 80000 |
| 43 | Draught of Haste | E | Stormfeather (R), Thunderglass (R), Cloudbreak Edelweiss (E) | 3700 | 4500 | +800 | 90000 |
| 44 | Giantsbane Draught | E | Wyrm Scale (R), Blood Glass (R), Brimstone Heart (E) | 4100 | 4250 | +150 | 85000 |
| 45 | Phoenix Tonic | E | Phoenix Ash (E), Ember Moss (U), Sunfruit (U) | 2920 | 4750 | +1830 | 95000 |
| 46 | Archmage's Elixir | E | Elemental Essence (U), Siren Pearl (R), Moonshade Lily (E) | 3350 | 4500 | +1150 | 90000 |
| 47 | Elixir of Ascendance | L | Dragon Blood (E), Giant Marrow (R), Sunheart Ember (L) | 10700 | 12000 | +1300 | 240000 |
| 48 | Undying Draught | L | Phoenix Ash (E), Troll Blood (U), Soulglass Shard (L) | 9750 | 11000 | +1250 | 220000 |
| 49 | Panacea | L | Heartseed (L), Dryad Sap (U), Moonshade Lily (E) | 9400 | 10000 | +600 | 200000 |
| 50 | Elixir of Kinship | L | Starfall Dust (L), Cloudbreak Edelweiss (E), Dragon Blood (E) | 12700 | 12500 | -200 | 250000 |
| 51 | Toxic Vial | C | Mire Bulb (C), Grubroot (C), Dune Thistle (C) | 130 | 175 | +45 | 3500 |
| 52 | Blinding Powder | C | Saltcrust (C), Dune Thistle (C), Stonebloom Lichen (C) | 140 | 150 | +10 | 3000 |
| 53 | Corrosive Flask | U | Mire Bulb (C), Saltcrust (C), Ember Moss (U) | 300 | 500 | +200 | 10000 |
| 54 | Enfeebling Vial | U | Nightshade (U), Bogbean (U), Bone Dust (U) | 560 | 550 | -10 | 11000 |
| 55 | Viper Flask | U | Nightshade (U), Mire Bulb (C), Bogbean (U) | 420 | 650 | +230 | 13000 |
| 56 | Sluggard's Dust | U | Bogbean (U), Glowcap (U), Frostpine Needle (U) | 620 | 500 | -120 | 10000 |
| 57 | Paralytic Toxin | R | Lamia Venom (R), Glowcap (U), Imp Horn (U) | 1140 | 1750 | +610 | 35000 |
| 58 | Hexing Vial | R | Abyssal Thorn (R), Imp Horn (U), Bone Dust (U) | 1100 | 1600 | +500 | 32000 |
| 59 | Wyrmbane Venom | R | Lamia Venom (R), Nightshade (U), Wyrm Scale (R) | 1700 | 1900 | +200 | 38000 |
| 60 | Mindrot Toxin | R | Vampire Ash (R), Glowcap (U), Nightshade (U) | 1220 | 1500 | +280 | 30000 |
| 61 | Plague Bomb | E | Abyssal Thorn (R), Gravecrown Moss (E), Mire Bulb (C) | 2740 | 4250 | +1510 | 85000 |
| 62 | Deathcap Essence | E | Lamia Venom (R), Vampire Ash (R), Gravecrown Moss (E) | 3500 | 4500 | +1000 | 90000 |

## 3. Stock

**Where**: every settlement; "castle" is a place of kind `Castle city`, everything else a town (apo:32). Each settlement has
its own stock, made the first time its Apothecary is opened in a 6-hour window (`floor(minutes / 360)`, se:94) and the same
until the next (P15). It follows the hero's level at that moment; a level gained later in the window changes the always-
available potions at once, not the random ones.

**Always there, without a number** (P3; apo:134): the Health and Mana Potions of the band's rarity and every lower one,
lowest first, Health before Mana. Bands (se:40–47): up to Level 15 common, 30 uncommon, 60 rare, 90 epic, then legendary: 2,
4, 6, 8, 10 potions [ran].

**Made with draws, in this order** (`generate`, apo:142–152) [ran: every draw numbered]:

1. **Potions and poisons**: 8 kinds in a castle, 5 in a town, from the 52, without repeats. Two draws each (`itemStock`,
   se:67–92): the rarity group by weight (groups in the order they come in the data; `roll = draw × total`, less each weight
   in turn, the first at ≤ 0), then a pick from that group's remaining entries. A group's weight counts however many it holds.
2. They are sorted: by rarity, potions before poisons, else as drawn.
3. **Their quantities**, one draw each in the sorted order: castle 3–6, town 2–4 (`low + floor(draw × (high − low + 1))`).
4. **Ingredients**: the 15 common ones, 10 of each, no draw. Then the region's own rarer ones: 5 in a castle, 3 in a town, or
   all when there are fewer; one draw each, a pick without repeats, every one equally likely.
5. These are sorted by rarity, then name; **their quantities**, one draw each in that order: uncommon and rare 2–5, epic 1–2,
   legendary 1.
6. **Recipes**: three of those not known (fewer when fewer are left), two draws each as in 1, over the products' rarities.

So Alder Vale's castle at Level 20 takes 36 draws (its region has only 3 rarer ingredients), a town there 27, Mirrormere's
castle 40; a second look takes none [ran].

**Rarity weights** (se:49–55): the band's own rarity 60; k steps below it 18/k; one step above 4, then a quarter of that for
each further step. Levels above 100 count as 100. The share of a first draw:

| Hero's level | Common | Uncommon | Rare | Epic | Legendary |
|---|---|---|---|---|---|
| 1–15 | 91.87 % | 6.12 % | 1.53 % | 0.38 % | 0.10 % |
| 16–30 | 21.62 % | 72.07 % | 4.80 % | 1.20 % | 0.30 % |
| 31–60 | 9.78 % | 19.57 % | 65.22 % | 4.35 % | 1.09 % |
| 61–90 | 6.19 % | 9.28 % | 18.56 % | 61.86 % | 4.12 % |
| 91 and up | 4.62 % | 6.15 % | 9.23 % | 18.46 % | 61.54 % |

(computed from the weights; 20,000 stocks drawn in the old code came within 0.4 points of each [ran])

**The region's own** (alch:116–121, apo:122–128): every ingredient foraged anywhere in the region, then every one dropped by
the enemies in its encounter tables (by name, so a name with several levels brings them all), less the common ones. Bosses'
pairs don't count. An uncharted region has none. Rarer ingredients per region, all enemies counted | by foraging alone:
Alder Vale 3 | 2, Stoneveil Foothills 5 | 0, Verdant Reach 5 | 3, Sunward Coast 6 | 2, Stormwake Hills 7 | 3, Mirrormere
11 | 2, Gloamfen 7 | 4, Saffron Expanse 9 | 3, High Stoneveil 11 | 6, Bloodstone Coast 6 | 4, Cinder Isle 7 | 3, Crimson
Divide 9 | 5, Deep Desert 6 | 4, Duskpine 11 | 9, Verdigris Jungle 8 | 4 (Ancient Battlefield 7 | 4 and Stoneveil Summit
5 | 4 have no settlement). Their names are in `check-data.out`.

**The second column is what a player gets until the first battle after starting the game**: the enemies are only loaded then,
or when the guild is asked for an item's sources (cb:6517, 6530, 6668, 6777), and the stock made before stays for its window [ran, client: 0 enemies known six seconds after
the page opened, no rarer ingredient at Stoneveil's castle under "5 of this region's rarer ones"; 20 known after a battle].

**Buying** (apo:262–273) takes 1 from the entry (never from the always-available ones); at 0 the row stays as "Sold out". A
bought recipe stays in the stock's list and is filtered out of the menu (163).

## 4. Brewing

Only in the Brewing menu, in any settlement; free but for the ingredients (P31).

- **Boxes**: three. A click on an ingredient below puts one copy into the first empty box (apo:212–219); a click on a filled
  box empties it (369–371); Clear empties all. The copies stay in the pack until Brew; the number beside each ingredient is
  copies less those in the boxes.
- **A recipe is recognised** when the three ids, sorted, equal a recipe's, sorted (alch:44–48): the order doesn't matter. A
  combination that is a recipe you don't know looks the same as one that is nothing (200–201): no recipe can be found by
  trying.
- **Pick a known recipe** (220–231): fills all three boxes, whatever they held, when the pack has the ingredients; else only a
  message.
- **Brew** (233–250), checks in this order: nothing blocks (no battle, no waiting encounter, not travelling), the window is
  open on Brewing, no potion is waiting (all silent); three boxes filled; the copies still in the pack; a known recipe. Then
  the three copies leave the pack, the boxes empty, one potion waits, `brewed` +1, the pot bubbles for 1.2 s, the game is
  saved. No draw, no time passes, no chance to fail.
- **Collect** (251–259) puts it into the pack. Closing the window (×, the backdrop, Escape) collects too [ran, client]; so
  does leaving the settlement while the window is open (307) [read]. Switching menus leaves it waiting [ran].
- One potion at a time: there are no batches, and while one waits no box can be filled.
- **Nothing changes brewing**: no class, artifact or race effect [read: no such effect kind in `classes/`, `objects/`,
  `races`]. The Alchemist changes foraging and the details (Ingredient Lore); the Quartermaster, using.

Texts: part 8.

## 5. Recipes

Known from the start: Lesser Health, Lesser Mana. The other 60 only by buying: 10 × the product's price (P14; alch:139,
`round(price) × 10`), 3,000 (Blinding Powder) to 250,000 silver; no discount exists. Buying (apo:274–281) checks that the
recipe is still offered and unknown, takes the money, adds the id to `known`, saves. It is never offered again. An offer
stands until the restock even when the hero's level changes. With 60 known, 2 are offered; with all 62, none [ran].

## 6. Using a potion outside battle

From the pack's Consumables tab only (app:4174–4235); not from the hotbar, the map or a companion's sheet. **0 draws.**

The row shows **Use** for the 14 marked `outsideBattle`, and before it, when there are companions, a list "You, <names>"
(label "Who drinks <item>"). Without companions the button is off when there is a reason, with the reason as its tooltip
("Use it now, outside battle" else). With companions it is always on, and its tooltip gives the reason for **you**
(4221–4226).

**Refused** (`potionOutsideReason`, 4189–4201), in this order, shown as "<reason>." [ran]:

| Reason | When |
|---|---|
| Only in battle | not one of the 14 |
| In battle, use it from the battle's item menu | a battle is on [read] |
| Not in your pack | no copy |
| No such companion | the target is gone |
| Nothing to cure outside battle | no heal or Mana does anything, and every effect is a cure (Antidote, Clarity Draught) |
| Already at full strength | nothing does anything, otherwise: also an undead hero with a Health Potion, and always Purging Elixir |

**What it gives** (4202–4219): for each heal `floor(amount + maxHp × maxPercent / 100)` (`CombatRules.resourceRestore`), the
same for Mana, added up, held to the maximum. Then one copy goes, and the favourite mark with the last one; saved. Said:
"You drink <item>: +N HP." / "+N Mana." / "+N HP, +N Mana." / "Mira drinks <item>: +N HP." with the true gain. A hero of 182
HP and 72 Mana gains 43, 77, … from Lesser Health (25 + 10 %), Health (50 + 15 %) [ran].

**Unlike in battle** [ran]: Quartermaster Level 3 changes nothing outside (+77 and the potion gone; in battle +81 and, at 15 %,
kept); healing-received bonuses don't count; an **undead companion is healed** (`healingDisabled: false` is written in,
4187) while an undead hero isn't; undead heroes still get Mana from Panacea.

Camping Supplies: the map's Camp button (map:602–605, 1019–1034): one draw against the summed retention chance (Traveler 2:
50, Pilgrim 2: 25, Cartographer 4: 20), then 8 hours, everything full; the other report's part.

## 7. Where ingredients come from

**Drops** (alch:99–111; tables `data` 251–428; called at cb:1491 for every defeated enemy, in the order they are rewarded):

- An ordinary enemy: one draw, a drop when `draw × 100 < 25`; then one draw to pick by weight (common 10, uncommon 5, rare 2,
  epic 1, legendary 0.5; "seldom" halves it), **also when only one is possible**. Always one copy.
- Empowered or Sparkling: that twice, at 50 %.
- A boss (12, by id): one draw picks one of its two (`floor(draw × 2)`), one draw adds the other when `draw × 100 < 35`. Being
  Empowered changes nothing.
- An enemy without a table: no draw. Only the Phylactery of Ool.

In the reward's order they come after the enemy's silver, carried items and Salvage Sense and before its own table and the
artifact's draw (rules-b's reward part; the port's step A9) [ran: Adult Bear 4 draws: 2 ingredient, 1 table, 1 artifact].
The Heavy Knight's and Jester's doubling and the bonuses to drop chances don't touch them. They land in the loot to claim,
not in the pack.

161 tables: 134 with one ingredient, 25 with two, 2 with three (190 entries); one seldom (the Level 36 Magma Elemental's
Phoenix Ash).

| Enemy | Level | Ingredients |
|---|---|---|
| Abyss Witch | 54 | Abyssal Thorn |
| Abyssal Imp | 46 | Imp Horn |
| Adult Bear | 8 | Redcap Berry, Bear Fat |
| Adult Griffon | 9 | Griffon Down |
| Adult Wolf | 5 | Wolf Fang |
| Ancient Frost Dragon | 88 | Starfall Dust |
| Apostle of Talos | 38 | Warpaint Clay |
| Ash Harpy | 28 | Ember Moss |
| Bandit Captain | 15 | Meadowmint |
| Battlefield Scavenger | 65 | Bone Dust |
| Black Dragon | 60 | Dragon Blood |
| Blood Exile | 73 | Vampire Ash |
| Bloodrock Sentinel | 66 | Blood Glass |
| Bloodsand Vampire | 47 | Vampire Ash |
| Bloodstone Reaver | 58 | Blood Glass |
| Blossom Sprite | 20 | Dryad Sap |
| Blue Dragon | 60 | Dragon Blood |
| Bog Troll | 36 | Troll Blood, Bogbean |
| Boreal Direwolf | 63 | Rime Lotus |
| Bronze Dragon | 60 | Dragon Blood |
| Canopy Stalker | 45 | Glowcap, Jungle Orchid, Old-Growth Amber |
| Canopy Wyrm | 65 | Wyrm Scale |
| Caravan Bandit | 44 | Dune Thistle |
| Cliff Wyrm | 57 | Wyrm Scale |
| Coastal Corsair | 20 | Saltcrust |
| Corrupted Bear | 10 | Bear Fat |
| Corrupted Bog Troll | 47 | Abyssal Thorn |
| Corrupted Griffon | 13 | Griffon Down |
| Corrupted Mire Stalker | 50 | Abyssal Thorn |
| Corrupted Mossback Lamia | 53 | Lamia Venom |
| Corrupted Wolf | 7 | Wolf Fang |
| Crag Troll | 45 | Troll Blood |
| Crimson Dragon | 60 | Dragon Blood |
| Crimson Vampire Knight | 55 | Vampire Ash |
| Crownfire Dragon | 95 | Starfall Dust, Sunheart Ember |
| Dire Wolf | 16 | Wolf Fang |
| Dryad Matriarch | 18 | Dryad Sap |
| Dryad Warden | 11 | Oakbark, Dryad Sap |
| Dune Raider | 36 | Dune Thistle |
| Duskpine Wolf | 60 | Frostpine Needle |
| Duskpine Wraith | 69 | Gravecrown Moss |
| Dust Revenant | 52 | Tomb Myrrh |
| Earth Elemental | 25 | Elemental Essence |
| Earth Spirit | 14 | Stonebloom Lichen |
| Elder Treant | 20 | Treant Heartwood |
| Elder Troll | 19 | Troll Blood |
| Ember Drake | 40 | Wyrm Scale |
| Emerald Dragon | 60 | Dragon Blood |
| Fen Spirit | 43 | Glowcap |
| Fire Elemental | 25 | Elemental Essence, Ember Moss |
| Fire Spirit | 8 | Spirit Dew, Ember Moss |
| Forest Orc | 8 | Grubroot |
| Frost Elemental | 55 | Rime Lotus |
| Glacier Giant | 85 | Cloudbreak Edelweiss |
| Goblin Archer | 3 | Grubroot |
| Goblin Boss | 7 | Grubroot |
| Goblin Raider | 13 | Mire Bulb |
| Goblin Warlord | 17 | Grubroot |
| Goblin | 1 | Grubroot |
| Goblin Warrior | 4 | Grubroot |
| Golden Dragon | 60 | Dragon Blood |
| Gravebound Legionnaire | 68 | Bone Dust, Gravecrown Moss |
| Great Devil Servant - Archer | 56 | Brimstone Heart |
| Great Devil Servant - Protector | 56 | Brimstone Heart |
| Great Devil Servant - Reaver | 56 | Brimstone Heart |
| Great Griffon | 18 | Stormfeather |
| Greater Earth Spirit | 18 | Stonebloom Lichen, Elemental Essence |
| Greater Nature Spirit | 20 | Elemental Essence |
| Greater Water Spirit | 13 | Clearwater Moss, Elemental Essence |
| Green Dragon | 60 | Dragon Blood |
| Grove Matriarch | 20 | Dryad Sap |
| Harpy Huntress | 15 | Harpy Feather |
| Harpy Matriarch | 19 | Harpy Feather |
| Harpy Sentinel | 46 | Stormfeather |
| Harpy Skirmisher | 12 | Harpy Feather |
| Harvest Wisp | 20 | Spirit Dew |
| Hemoghost | 11 | Elemental Essence |
| High Griffon | 52 | Stormfeather |
| Highland Goblin | 10 | Grubroot |
| Highland Griffon | 13 | Griffon Down |
| Highland Wolf | 11 | Wolf Fang |
| Highway Bandit Archer | 10 | Meadowmint |
| Highway Bandit | 10 | Meadowmint |
| Hill Troll | 14 | Troll Blood |
| Bandit Archer | 4 | Meadowmint, Redcap Berry |
| Bandit | 4 | Meadowmint |
| Ice Elemental | 25 | Elemental Essence, Frostpine Needle |
| Jungle Core | 50 | Old-Growth Amber |
| Jungle Treant | 56 | Treant Heartwood, Old-Growth Amber |
| Juvenile Bear | 3 | Redcap Berry, Bear Fat |
| Juvenile Griffon | 6 | Griffon Down |
| Juvenile Wolf | 2 | Wolf Fang |
| Lava Stalker | 33 | Ember Moss |
| Lesser Imp | 1 | Imp Horn |
| Lightning Elemental | 25 | Elemental Essence, Stormcap, Thunderglass |
| Magma Elemental | 36 | Obsidian Flake, Phoenix Ash (seldom) |
| Merfolk Reef Guard | 27 | Merfolk Scale |
| Merfolk Spearfisher | 18 | Merfolk Scale |
| Merfolk Steamcaller | 29 | Merfolk Scale |
| Merfolk Tidecaller | 27 | Merfolk Scale, Siren Pearl |
| Mire Stalker | 39 | Bogbean |
| Mossback Lamia | 48 | Lamia Venom |
| Mountain Bear | 15 | Bear Fat |
| Mountain Lamia | 54 | Lamia Venom |
| Mountain Wyrm | 20 | Wyrm Scale |
| Nature Spirit | 15 | Spirit Dew |
| Nightwood Vampire | 72 | Vampire Ash, Moonshade Lily |
| Nocturne Castellan | 70 | Gravecrown Moss |
| Oasis Guardian | 38 | Sunfruit |
| Orc Berserker | 14 | Warpaint Clay |
| Orc Chieftain | 19 | Warpaint Clay |
| Orc | 3 | Grubroot |
| Pale Monarch | 80 | Moonshade Lily, Soulglass Shard |
| Peak Giant | 56 | Giant Marrow, Cloudbreak Edelweiss |
| Pyramid Sentinel | 55 | Tomb Myrrh |
| Radiant Sentinel | 18 | Elemental Essence |
| Raging Water Spirit | 17 | Elemental Essence |
| Rainbound Marauder | 21 | Stormcap |
| Red Dragon | 60 | Dragon Blood |
| Reed Merfolk | 26 | Merfolk Scale |
| Rift Fiend | 50 | Abyssal Thorn |
| Rime Wolf | 20 | Frostpine Needle |
| Rogue Vampire Hunter | 71 | Moonshade Lily |
| Sand Giant | 40 | Glass Sand, Giant Marrow |
| Sand Wraith | 47 | Tomb Myrrh |
| Sanguine Oracle | 62 | Blood Glass |
| Satyr Grovekeeper | 16 | Satyr's Laurel |
| Satyr Scout | 7 | Satyr's Laurel |
| Satyr Warrior | 12 | Satyr's Laurel |
| Shore Wyrm | 30 | Wyrm Scale |
| Silver Dragon | 60 | Dragon Blood |
| Sirocco Harpy | 42 | Glass Sand |
| Steelguard Golem | 35 | Obsidian Flake |
| Stone Giant | 48 | Giant Marrow |
| Storm Elemental | 50 | Thunderglass |
| Storm Harpy | 29 | Stormcap |
| Stormforged Giant | 90 | Cloudbreak Edelweiss |
| Sunhorn Stag | 20 | Elemental Essence |
| Sunscale Lamia | 45 | Lamia Venom |
| Tempest Dragon | 92 | Starfall Dust |
| Thunder Boar Gorthok | 40 | Thunderglass |
| Thunder Troll | 35 | Troll Blood, Thunderglass |
| Tide Siren | 24 | Siren Pearl |
| Tomb Guardian | 50 | Tomb Myrrh |
| Troll Shieldbearer | 20 | Troll Blood |
| Troll War-drummer | 20 | Troll Blood |
| Undead Hulk | 23 | Bone Dust |
| Undead Thrall | 10 | Nightshade, Bone Dust |
| Vampire Hexer | 52 | Vampire Ash |
| Vampire Stalker | 49 | Vampire Ash |
| Violet Dragon | 60 | Dragon Blood |
| Void Imp | 12 | Nightshade, Imp Horn |
| Void Stalker | 16 | Imp Horn |
| Vulcanic Ram | 50 | Obsidian Flake |
| Water Elemental | 25 | Elemental Essence |
| Water Spirit | 3 | Riverreed, Clearwater Moss |
| White Dragon | 60 | Dragon Blood |
| Wind Elemental | 25 | Elemental Essence, Stormfeather |
| Yellow Dragon | 60 | Dragon Blood |
| Young Giant | 17 | Giant Marrow |
| Young Treant | 10 | Oakbark, Treant Heartwood |

**Foraging** (GM10's): `FORAGE[region id][zone] = [{id, seldom?}]`, 17 regions, 78 zones, 125 entries, 7 seldom (`data`
134–247); `RIVER` (249): Riverreed and Clearwater Moss, added beside a river. Of the encounter tables' zones these have no
forage of their own: Redwind Dunes and Vampire Citadel (Bloodstone Coast), Open Desert (Crimson Divide), Shattered Causeway
(Ancient Battlefield); "… - near Town" zones use the zone itself. The ingredients' table above names the zones.

**Bought**: part 3. **Collect quests** take them away: `guild` 461–467, 586–589 (GM11). Nothing else gives or takes any.

## 8. The windows

### 8.1 The window

Opened from the map in a settlement: button **Apothecary** (key O; tooltip "Potions, ingredients, brewing and recipes at the
apothecary in <place> · Shortcut: O"), beside the General Store and the Tailor (index.html 775–780, map:591–592). Not while
a battle or an encounter waits or while travelling. It is the shops' `shop-hall` window (css 3893–3956): at 1280 × 900 the
window is 1232 × 868 at (24, 24), 1px border; from top to bottom (measured, client):

| Part | x, y, width, height | |
|---|---|---|
| header | 25, 25, 1230, 110 | eyebrow "<PLACE> · APOTHECARY"; title "Potions and *poisons*"; "Your purse" with the money; × (label "Close the Apothecary") at 1193, 62, 36 × 36 |
| five tabs | 49, 135, 475, 35.5 | Potions, Ingredients, Brewing, Recipes, Sell; `aria-pressed`, the active one gold |
| description and refresh line | 540, 143, 691, 19.5 | wraps to two lines (43 high, from 135) in Potions and Brewing, moving the tabs down 3.75 |
| the room shows through | to y 363 | |
| detail panel, left | 49, 363, 561, 496 | "Hover over an entry to see it in full." until then |
| list panel, right | 626, 363, 605, 496 | title bar 34; rows at 637, 407, 573 wide, 77 or 60 high, 6 apart (scrolling; 583 without a scrollbar) |
| Sell: the list left, details right | 49 … 654 and 670 … 1231 | rows 102 high: the buttons on a second line |
| Brewing: cauldron left, recipes right | 49, 363, 636 and 701, 363, 530 | |
| status line | 25, 865, 1230, 26 | `role="status"`; green on success, red on an error; with a message 35.5 high, from 855.5, and everything from the panels down to it 9.5 higher (measured) |

Below 820px the panels stack, the list first and the details under it; below 720px Brewing is one column (`shots/potions-small.png`,
`brew-small.png`). Pictures of every menu: `shots/empty-*.png` (nothing hovered) and `menu-*.png` (the first entry hovered).

A **row**: 66 × 42 picture, name, rarity tag and words, price, button; a 4px left edge in the rarity's colour. Hovering or
focusing a row (every row can be focused) shows it in the detail panel with a note on top; the details are the inventory's own
(`itemDetailMarkup`).

### 8.2 Every text

| Menu | List title | Description | Refresh line | Empty |
|---|---|---|---|---|
| Potions | On the shelves | Health and Mana Potions are always in stock. 8 (town: 5) other potions and poisons, restocked every 6 hours. | Stock refreshes at Day D · HH:MM | Nothing on the shelves. |
| Ingredients | Ingredients | Every common ingredient, and 5 (town: 3) of this region's rarer ones. | the same | No ingredients today. |
| Brewing | Your recipes | Place three ingredients in the boxes and brew. Brewing costs nothing but the ingredients; their order doesn't matter. | Known recipes: N of 62 | You know no recipes yet. (never: two are always known) |
| Recipes | Recipes for sale | Three recipes you don't know yet. A recipe is yours for good once bought. | as Potions | You know every recipe on offer here. |
| Sell | Your pack | The apothecary buys potions, poisons and ingredients at half price. | as Potions | You carry no potions, poisons or ingredients. |

| Where | Text | When |
|---|---|---|
| Row, Potions and Ingredients | <rarity> Potion / Poison / Ingredient · always in stock (or · ×N available) · ×N owned | |
| its button | Buy; Cannot afford (off); Sold out (off, before Cannot afford) | |
| its note | Price P | |
| Row, Recipes | Recipe: <name>; <rarity> Potion recipe / Poison recipe; Buy, or Cannot afford (off) | |
| its note | Recipe price P · teaches you to brew it from A, B, C | |
| Row, Brewing | <rarity> A ×n · B ×0 · C ×n (green when owned, red ×0); button Use when all are owned, else View | sorted by rarity, name |
| Row, Sell | Consumable or Ingredient · ★ Favorite · ×N sellable; P each; Sell one, Sell all (N) | the shops' own row |
| its note | Sells for P each | with Salesman and Treasure Seeker |
| Status | <item> purchased for P. / You do not have enough coin for <item>. / That is not on the shelves. | |
| | You learn to brew <item>. It is in your recipe list. / You do not have enough coin for that recipe. | |
| | Sold 1 item for P. / Sold N items for P. / That cannot be sold here. | |
| Boxes | Box N; filled: picture and name; labels "Box N: empty", "Remove <name> from box N" | |
| The field on the pot | Three ingredients; Add 2 more; Add 1 more | 0, 1, 2 boxes filled |
| | <potion>, These make <potion> | a known recipe |
| | No known recipe, These three make nothing you know | else |
| | <potion>, Ready to collect | waiting |
| Buttons | Brew (off until three boxes are filled, off while one waits); Collect (only while one waits); Clear (off with empty boxes or while one waits) | |
| Your ingredients | <name> ×(copies not in a box), by rarity and name; off at 0 or while one waits; "You carry no ingredients." | |
| Status, brewing | <name> placed in box N. / <name> placed. These make <potion>. / You have no more <name>. | |
| | The boxes hold the ingredients for <potion>. / You lack A, B for <potion>. | Use, View |
| | <name> taken out of box N. / The boxes are empty. | |
| | Fill all three boxes first. / You don't have enough A, B. / These ingredients don't match a recipe you know. Nothing was used. | Brew refused |
| | The cauldron bubbles: <potion> is ready to collect. / <potion> goes into your pack. | Brew, Collect |

**An item's details** (app:4463–4510): consumables: eyebrow POTION, POISON or CONSUMABLE; name; rarity and kind tags; one line
of use ("Potion · drink it or hand it to an ally · 1 AP in battle", with " · also outside battle, from your pack" on the 14;
"Poison · thrown at an enemy (every enemy) · 1 AP in battle · half strength on bosses"; "Consumable · 1 AP in combat"; "Travel
consumable · Used from the regional map"); "Shop price", "Sell price" (always half, whatever the classes); the description.
Ingredients: eyebrow INGREDIENT; "Apothecary price", "Sell price"; for an Assimilator "Eaten (Assimilator N)" with the words ·
"N turns", left out when it gives nothing; description; "Foraged in <region>: <zone>; …." (rivers first as "every river") or
"Not foraged anywhere."; " Dropped by N kind(s) of enemy."; " Bosses drop it too."; with Ingredient Lore a list "Ingredient
Lore" of what it goes into: rarity, name, " · with A and B" or " · *recipe unknown*".

### 8.3 Keyboard and focus

Opening puts the focus on ×; closing, on the map's button. Tab goes through everything in order; there is **no focus trap**
(the map's buttons are behind it) [read; not pressed]. Escape closes only while the focus is inside the window:
every purchase, sale, pick or box redraws the list, the clicked button is gone, the focus falls to the page, and **Escape then
does nothing** until something in the window is focused again [ran, client]. No keys of its own; the map's letters are off
while it is open.

### 8.4 The cauldron

The panel: boxes 133 × 76, 10 apart, at y 374; the pot's drawing 360 × 210 (its picture 200 × 150: a bowl, a rim, the brew an
ellipse 60 × 9 at (100, 47), two legs); the field at 46 % of the pot's height; buttons at y 725, 40 high (all 9.5 higher with a message); the ingredients
below as pills 48 high.

**The animation** [ran, client]: at Brew the panel gets `is-brewing` for 1,200 ms. The brew's colour goes from #4a8a4a to
#8af06a; the brew moves up 3px and back, 0.4 s each way, ease-in-out, over and over. The colour change up shows at once,
because Brew redraws the pot with the class already on; back down it fades over 0.4 s (at 1,250 ms still bright, 1,400
halfway, by 1,700 green). The potion is ready from the first moment: Collect can be clicked before the bubbling ends, and
redrawing starts the movement anew [read]. The room's own cauldron behind the window glows all the time and has nothing to do with it.
There is no sound.

## 9. Effect kinds

37 kinds in the consumables' 89 effects (plus the toll inside Ascendance's). **All 37 are described in rules-b**; none is
missing there [ran: searched by script]. "Record" = the port's `effect` union (version 2, 126 kinds) has that kind today: 10
have, 27 haven't, and most of the 10 miss a field these items need (below). GM5-P12 (`engine/Docs/Game/Combat.md` 113–115)
says the interpreter will know "every effect the old battle reads" and counts "about 40 more" for consumables and spells, so
**all 27 are inside GM5's plan as rules**; which record holds them is GM6's.

| Kind | Effects | On | Fields | Record |
|---|---|---|---|---|
| `heal` | 7 | 5 health/mana, 2 potion: Potion of Lesser Health, Potion of Health, Potion of Greater Health, Potion of Superior Health, Potion of Ultimate Health, Panacea, … | amount, maxPercent, recipient | **no** |
| `defense-percent` | 6 | 4 potion, 2 poison: Barkskin Tonic, Catseye Potion, Berserker's Brew, Wraithstep Elixir, Corrosive Flask, Plague Bomb | amount, durationTurns, recipient, target | **no** |
| `element-resistance-percent` | 6 | 5 potion, 1 poison: Emberward Tonic, Tidal Ward, Storm Ward, Grave Ward, Prismatic Ward, Hexing Vial | amount, durationTurns, recipient, elements | yes |
| `restore-mana` | 6 | 5 health/mana, 1 potion: Potion of Lesser Mana, Potion of Mana, Potion of Greater Mana, Potion of Superior Mana, Potion of Ultimate Mana, Panacea | amount, maxPercent, recipient | **no** |
| `spell-power-percent` | 6 | 5 potion, 1 poison: Mindspark Tonic, Arcane Draught, Sorcerer's Philtre, Archmage's Elixir, Elixir of Ascendance, Enfeebling Vial | amount, durationTurns, recipient | yes |
| `stat-percent` | 6 | 3 potion, 3 poison: Draught of Vigor, Swiftwind Draught, Elixir of Might, Sluggard's Dust, Mindrot Toxin | amount, durationTurns, recipient, target | yes |
| `all-stats-percent` | 5 | 4 potion, 1 poison: Titan's Draught, Elixir of Ascendance, Elixir of Kinship, Deathcap Essence; the fifth is Ascendance's toll (`aftermath`) | amount, durationTurns, recipient, aftermath | **no** |
| `poison-dot` | 5 | 5 poison: Toxic Vial, Viper Flask, Wyrmbane Venom, Plague Bomb, Deathcap Essence | amount, durationTurns, recipient, percentMaxHp | **no** |
| `cure` | 4 | 4 potion: Antidote, Clarity Draught, Purging Elixir, Panacea | amount, poisonFirst, recipient | **no** |
| `healing-received-percent` | 4 | 2 potion, 2 poison: Bloodroot Tonic, Elixir of Renewal, Viper Flask, Deathcap Essence | amount, durationTurns, recipient | yes |
| `debuff-immune` | 3 | 3 potion: Purging Elixir, Elixir of the Unbroken, Panacea | amount, durationTurns, recipient | **no** |
| `outgoing-attack-damage-percent` | 3 | 2 potion, 1 poison: Berserker's Brew, Elixir of Ascendance, Enfeebling Vial | amount, durationTurns, recipient, attackKinds | **no** |
| `turn-start-restore-percent` | 3 | 3 potion: Mending Draught, Manaflow Tonic, Elixir of Renewal | amount, hp, durationTurns, recipient, mana | yes |
| `crit-chance-percent` | 2 | 2 potion: Potion of Precision, Duelist's Draught | amount, durationTurns, recipient | **no** |
| `weapon-hit-percent` | 2 | 1 potion, 1 poison: Hawkeye Drops, Blinding Powder | amount, durationTurns, recipient | yes |
| `armor-pierce-percent` | 1 | 1 potion: Piercing Draught | amount, durationTurns, recipient | **no** |
| `barrier-percent` | 1 | 1 potion: Bulwark Potion | amount, durationTurns, recipient | **no** |
| `control-immune` | 1 | 1 potion: Potion of Steadfastness | amount, durationTurns, recipient | **no** |
| `crit-damage-percent` | 1 | 1 potion: Duelist's Draught | amount, durationTurns, recipient | yes |
| `elite-damage-percent` | 1 | 1 potion: Giantsbane Draught | amount, durationTurns, recipient | **no** |
| `incoming-spell-damage-percent` | 1 | 1 potion: Spellward Potion | amount, durationTurns, recipient | yes |
| `incoming-spell-miss-chance` | 1 | 1 potion: Wraithstep Elixir | amount, durationTurns, recipient | yes |
| `incoming-weapon-damage-percent` | 1 | 1 potion: Stoneskin Potion | amount, durationTurns, recipient | **no** |
| `rise-again-percent` | 1 | 1 potion: Phoenix Tonic | amount, durationTurns, recipient | **no** |
| `root-ap` | 1 | 1 poison: Paralytic Toxin | amount, recipient | **no** |
| `spell-cost-percent` | 1 | 1 potion: Archmage's Elixir | amount, durationTurns, recipient | yes |
| `stun-chance` | 1 | 1 poison: Paralytic Toxin | amount, durationTurns, recipient | **no** |
| `trap-frost-glyph` | 1 | 1 trap: Frost Glyph | amount, durationTurns, recipient | **no** |
| `trap-gravity-well` | 1 | 1 trap: Gravity Well | amount, recipient | **no** |
| `trap-sentry` | 1 | 1 trap: Sentry Trap | amount, cap, recipient | **no** |
| `trap-smoke` | 1 | 1 trap: Smoke Trap | amount, recipient | **no** |
| `trap-spell-rune` | 1 | 1 trap: Spell Rune Trap | amount, recipient | **no** |
| `trap-spring` | 1 | 1 trap: Spring Trap | amount, cap, recipient | **no** |
| `trap-tripwire` | 1 | 1 trap: Tripwire | amount, recipient | **no** |
| `trap-weighted-net` | 1 | 1 trap: Weighted Net | amount, recipient | **no** |
| `turn-start-ap` | 1 | 1 potion: Draught of Haste | amount, durationTurns, recipient | **no** |
| `undying` | 1 | 1 potion: Undying Draught | amount, durationTurns, recipient, healPercent | **no** |

- **Outside a battle only `heal` and `restore-mana` act.** `cure` never does; nothing else is asked.
- **Eating adds** `weapon-poison` (amount 0.333 to 0.667, `poisonId`) and the skill Devour `devour-ready`; made in code from
  the potions, not in the ingredients' data.
- **Fields the 10 existing kinds lack**: `turn-start-restore-percent` has HP but no Mana; `element-resistance-percent` one
  element, not a list; all lack who receives it and for how long.
- The battle's own list that the other session is writing now (`Battles/BattleEffect.cs`) is a list in code, not records:
  "the data's effects are turned into these where they are applied". The records below fit that.

## 10. What the port has already, and the records it needs

**There already**: money, `SalePrice`, `FormatPrice` (`Statventure.Game.Data/Items/ShopRules.cs`: "stock, buying and selling
are GM6's"); the item catalogue of artifacts and key items (`ItemCatalogue.cs`, `GameItem.cs`, `ItemNames.cs`,
`ItemChecks.cs`); the category names Consumable and Ingredient (`ItemRules.Texts.cs` 54–55); the inventory's and the
catalogue's Consumables and Ingredients tabs, empty (`Screens/Inventory/InventoryMarkup.cs` 72–73, its Use branch marked
GM6's at 147; `Screens/Catalogue/CatalogueMarkup.cs` 70); the effect union (`Effects/Effect.cs`); the converter that writes
`Assets/Data/data/items/` from the old files (`Tests/Statventure.Game.Tests/Items/OldItemFiles.cs`, `ItemDataTests.cs`,
`STATVENTURE_ITEM_DATA=write`); the old battle's results for every consumable (`Tools/OldGameOracle/modules/battle-items.cjs`).

**Missing**: consumables, ingredients and recipes as records or items (a saved one is an "unavailable item", `ItemRules.cs`
119–122); stock, the Apothecary, brewing; `alchemy` and `shopState` in the save; using a potion; ingredient drops; effect
records for 27 kinds; the oracle's module for all this.

**Proposal**, in the shape of `item.key-item` (a `[Kind]` with a folder and a name rule, `Order` 10, 20, … in the old order,
values as written, checks = what the old loader refused):

| Record | Folder, name | Fields | Checks |
|---|---|---|---|
| `item.consumable` 1 | `data/items/consumables`, `consumable-…` | Name, Rarity, Description, PriceSilver, **Use** (potion, poison, trap, camp), **Resource** (none, health, mana), OutsideBattle, **Effects** (list of the record below), Order | a name; a whole price ≥ 0; effects unless `camp`, none with `camp`; poisons only to `target` or `all-enemies`; Resource and OutsideBattle only on potions |
| `effect.applied` 1 (no kind, a part) | inside it (and GM7's spells) | **Effect** (the `effect` union), **Recipient** (self, friendly-target, target, all-allies, all-enemies), **DurationTurns**, **Aftermath** (list of effect and turns) | a duration ≥ 1 where the kind lasts, none where it acts at once |
| `item.ingredient` 1 | `data/items/ingredients`, `ingredient-…` | Name, Rarity, Description, PriceSilver, Order | as above |
| `alchemy.recipe` 1 | `data/alchemy/recipes`, the product's id | Product, Ingredients (three `[References]`), KnownFromStart, Order | three known ingredients; a known product; no two recipes with the same three (over all entries, so when the catalogue loads) |
| `effect` version 3 | | 27 new kinds; Mana on `turn-start-restore-percent`; a list on `element-resistance-percent` | |

Left out, because it follows: `alchemy` (a poison, or a potion without a Resource; true of all 52), `element` (poisons are
always Nature), `type`. The wrapper `effect.applied` keeps the 126 permanent kinds as they are. Drop tables: a field of GM9's
enemy record; until then GM5's step A9 needs them by the old enemy ids. Forage tables: GM10's. The rules' numbers (8 and 5
kinds, 10 of each common one, ×10, 25 % …) stay code or become one `shop.apothecary` record with the other report's shop
sizes; the plan's list for GM6 is "shop sizes, consumables, ingredients, recipes" (Game-Plan 2544).

The archived spell tomes (`consumable-archived-<spell>`, app:3576–3597, rare, 1,500 + 250 × tier) are made in code from the
spells: GM7's.

## 11. Hooks for later milestones

| Milestone | Hook |
|---|---|
| **GM5** (now) | step A9 needs the drop tables; A5 the poisons' halving (alch:152–162) and faults 6–10 below; C2 the item menu's texts |
| **GM7** | archived tomes; the same `effect.applied` for spells |
| **GM8** | `brewed` ≥ 10 opens the Alchemist, `foraged` ≥ 25 the Assimilator (app:4834–4835, texts 4952–4953); Ingredient Lore (apo:104–110); forage +10/+10 %, one more of common and uncommon finds; Keen Harvest (app:5667); eating, Devour (alch:164–231, cb:4460–4485); Quartermaster's 15 % kept and +5 %; Salvage Sense and Field Scrounge (Camping Supplies); Trap Layer and Master; Salesman's +20 %. The redrafted classes ask for more: a count of potions drunk in battle (30, Drunken Master), Wagon Stores (one consumable on every ally), a random consumable by caravan, a potion handed over for 0 AP, meals from 2 ingredients when camping "a third as strong" (`10_Class_Rework/Class-Rework-Features.md` 2321–2322, 2699, 2762, 3862–3872): all need potions, recipes and `assimilation` callable outside the Apothecary |
| **GM9** | ingredient drops on the enemy record; the region's rarer ingredients read the enemies |
| **GM10** | `FORAGE`, `RIVER`, `forage` (alch:56–88, map:993–1018); the encounter tables decide the region's ingredients |
| **GM11** | Collect quests: `collectPick` (alch:143–148), counts 6/4/3/2/1 and factors 1/1.1/1.2/1.35/1.35 (30–33), guild:258, 461–467, 555–589, 723–752; they use the region **and its neighbours**. Companions drink from the hero's pack outside battle, from their own in battle |
| **GM13** | the bosses' pairs (`data` 415–428; the Great Hunts' bosses are GM14's); the Reliquary and Hearth Home reuse the shop window |
| **GM15** | Limitless: bands stop at Level 100, so nothing changes above it |
| **GM16** | eleven consumables for the General Store (DG39, DG41), thrown ones a new Use beside potion, poison, trap, camp; Camping Supplies between stages (20 % to all, DG11); the Throwing Specialist |

## 12. The old check

`old-game/test-client/tests/potion-rework-browser.js`, 758 lines, 12 functions (asserts counted in the text; loops run some
many times). None was run here: each rule was run on its own.

| Function | Asserts | What it holds | Belongs to |
|---|---|---|---|
| `checkAlchemyContent` (60) | 17 | 40 potions, 12 poisons, 56 ingredients, 62 recipes, rarities, prices, every reference, the two starting recipes; every enemy has a table | GM6 (records); tables of enemies A9/GM9, zones GM10 |
| `checkApothecaryShop` (107) | 16 | O in every settlement, castle and town, always-available potions by band, random stock and its counts, ingredients, half price, the General Store without potions | GM6 |
| `checkRecipeOffers` (173) | 8 | three unknown, ×10, the same until the restock, learnt for good, fewer when fewer remain | GM6 |
| `checkBrewing` (211) | 14 | three boxes, any order, nothing used by a wrong try, the potion waits, a pick fills the boxes, `brewed` | GM6 |
| `checkPotionsInBattle` (267) | 37 | every potion kind in battle; its end: Health, Mana and cures **outside** battle | GM5 A5; the outside part GM6 |
| `checkPoisons` (413) | 14 | throwing, Nature damage, refreshing, half on bosses | GM5 A5 |
| `checkAssimilator` (475) | 19 | eating at 1, 4, 6; stacking; 25 % kept; Devour; weapon poison; the menu | GM5 A8, GM8 |
| `checkForaging` (536) | 14 | an hour and its encounter roll, 45 %, zones, Keen Harvest | GM10 (Alchemist GM8) |
| `checkIngredientDrops` (593) | 5 | 25 %, twice 50 %, the bosses' pairs | GM5 A9 |
| `checkAlchemyClasses` (620) | 10 | both classes, Ingredient Lore, requirements | GM8 |
| `checkCollectQuests` (655) | 18 | the ingredient, the count, the pay, handing in | GM11 |
| `checkAlchemySaves` (734) | 8 | saving and loading `alchemy` and the stock, old saves; the active buff in a saved battle | GM6; the buff GM5 A11 |

`Combat.md` 379–386 counts 36 for `checkPotionsInBattle`; the text has 37 `assert(`.

## 13. Faults

**What does less, or other, than it says**

1. **[ran] Eating something that should give HP and Mana each turn gives only the Mana.** Both effects are held under the same
   key, `<name> (eaten):turn-start-restore-percent:all:all` (cb:4492–4526), so the second replaces the first. Riverreed (Levels
   1–5), Dryad Sap (1–5), Cloudbreak Edelweiss, Moonshade Lily (1–5), Starfall Dust, Heartseed (1–5). See: `run-use` 8b.
2. **[ran] Sunfruit, Tomb Myrrh and Soulglass Shard give nothing below Assimilator Level 6.** The battle's menu lists them as
   "Eat it:  for 3 turns." with "No usable effect"; Raw Assimilation promises "a buff made from the potions it goes into".
3. **[ran] Level 6 makes some ingredients worse**: Mire Bulb goes from Plague Bomb on your weapon hits to "removes 1 negative
   effect", Gravecrown Moss from the same to an immunity, Riverreed from Mana to a cure. And both of the first two poison
   weapons though they aren't "only in poisons", as the text says. Looks odd.
4. **[ran] The three cure potions can never be used outside battle**, though their text says "also outside battle, from your
   pack" and P6 promises it "when there is something to cure": negative effects exist only in battle. Purging Elixir even answers
   "Already at full strength." to a hurt hero.
5. **[ran] An undead hero at 100 of 182 HP hears "Already at full strength."** of a Health Potion.
6. **[ran] Blinding Powder does nothing to a boss.** Halved, its 2 turns are 1, and that ends as the boss's next turn starts;
   the text says "at half strength". Not in rules-b.
7. **[ran] A poison's reductions work one turn less than they say**: "Lasts 3 turns" is two turns of the enemy (one on a boss),
   while the damage beside it falls three times (two on a boss); Blinding Powder's 2 turns are one. The same for a potion handed
   to an ally [read: the same count of the bearer's turns] and, for the Draught of Haste, for yourself: "+1 AP at the start of each of your turns. Lasts 3 turns." gives 1 AP
   twice, and costs 1.
8. **[ran] "+10% hit chance" and "−15% hit chance" are of Accuracy**: a sword's 79 % becomes 81 %, a griffon's 70 % becomes 66 %.
   Blinding Powder doesn't say that spells are untouched (Hawkeye Drops does).
9. **[ran] Enfeebling Vial and Elixir of Ascendance count twice on spells**: "−15% damage dealt" lowers the spell's power and its
   damage: 20.7 → 14.3, −31 %; "+15%" gives +32 %. On weapons once.
10. **[ran] Paralytic Toxin on a boss is only half halved**: 18 instead of 35 %, but still 1 turn and 1 AP; "at half strength" is
    said of all.
11. **[ran] Three rarer ingredients where "5 of this region's rarer ones" is promised** (Alder Vale has only 3; and part 3: none
    or two before the session's first battle). "Three recipes you don't know yet" with two left or none.
12. **[read] `describeEffects` leaves out a heal's fixed part**: "heals 10% of max HP" for 25 HP + 10 %. Only eaten ingredients use
    the words today, which have none; it matters if the port reuses them.
13. **[read] An item kept by the Quartermaster is "recovered … after placing it."**, also a potion drunk (cb:4446).

**The Apothecary**

14. **[ran] A brewed potion waiting on the cauldron isn't in the save.** Brew saves the pack without the ingredients and `brewed`
    +1; closing the game before Collect loses the potion.
15. **[ran, client] The region's enemies aren't known before the first battle of a session**, so the stock (and Collect quests)
    miss every ingredient that only drops: none at Stoneveil's castle.
16. **[ran, client] The open window doesn't notice the restock.** The clock runs on; at 12:00 the stock is gone, the list and
    "Stock refreshes at Day 1 · 12:00" stay; a click buys from the unseen new stock or says "That is not on the shelves.".
17. **[ran] What lies in the boxes can be sold** in the Sell menu: then "Meadowmint ×-1" and "You don't have enough Meadowmint.".
18. **[ran, client] "Sell all" asks nothing**, also for favourites and legendaries (the General Store and the Magic Tower always ask,
    shop:490, magic-tower.js 161), and **selling or
    brewing the last copy leaves its favourite mark** in the save, so a later one is a favourite at once; using and handing in
    clear it.
19. **[ran, client] Escape stops working after any click that redraws the list** (part 8.3).
20. **[ran, client] The potion's name on the cauldron can't be read**: dark grey (66, 66, 60) on black for a common one; its ink is
    meant for parchment. The recipes' green ×N on parchment is hardly readable either (138, 216, 154 on 213, 195, 155). Brew,
    Collect and Clear have the browser's plain grey buttons.
21. **[ran] View only says what is missing** and, while a potion waits, Use, View, the ingredients and a fourth ingredient do
    nothing without a word (the buttons Use and View stay on).
22. **[ran, client] Every first message moves the panels up 9.5 px** and an empty one back down, so the button under the pointer
    jumps after a menu is opened and something is clicked.
23. **[read] Dead code**: Brewing's detail note (apo:299) and "You know no recipes yet.".

**Outside battle**

24. **[ran] An undead companion is healed by a Health Potion**; an undead hero isn't, nor is the companion in battle
    (`healingDisabled` by race there) [read].
25. **[ran] The Quartermaster's 15 % kept and +5 % count only in battle.** The class's text doesn't say so. Healing-
    received bonuses the same [read].
26. **[ran, client] The list of who drinks jumps back to "You" after every use**, so three potions for Mira need three choices; and
    with companions the button is on with the reason for you as its tooltip.

**Data and economy (all "looks odd")**

27. **[ran] 57 of the 62 recipes earn money from bought ingredients**, at half price without any class: 120 → 225 silver from the
    first minute, 10 to 1,830 a potion; Salesman adds a fifth. The five that lose: Ultimate Mana, Ultimate Health, Elixir of
    Kinship, Sluggard's Dust, Enfeebling Vial. Only the ingredients' numbers on the shelf limit it.
28. **[read] The Ultimate Mana Potion** (50 + 20 %) is hardly better than the Superior (40 + 20 %) at 2.3 times the price;
    Greater Health's 15 % equals Health's.
29. **[read] Three zones have no forage** though P11 says every wild zone: Redwind Dunes, Open Desert, Shattered Causeway.
30. **[ran] One bad consumable keeps all 71 out**; a wrong rarity isn't noticed [read]. The port's checks per record settle it.
31. **[read] The placeholder pictures** mistake some by name: Redcap Berry a mushroom, Treant Heartwood a drop of blood, Bone Dust
    and Ember Moss crystals; Meadowmint and Riverreed are the same leaf; four traps (Tripwire, Frost Glyph, Weighted
    Net, Gravity Well) are trinkets. All are made new (P2).

Known already from GM5 and not repeated: immunity refusing better healing, the two lists of debuffs, unclaimed loot lost on a
restart, the Bulwark's end.

## 14. Questions for the user

1. **The three cure potions outside battle** (4). (a) The text and the button say "only in battle" [recommended: negative effects
   exist nowhere else]; (b) keep the button, always off, with "Nothing to cure outside battle".
2. **A finished potion on the cauldron** (14). (a) It is saved, and lies there when you come back, collected when you leave
   [recommended: nothing is lost, the scene stays]; (b) Brew puts it straight into the pack.
3. **Eating for HP and Mana** (1). (a) Both arrive, as the text says [recommended; GM5-6 said "make all true to text"]; (b) only
   the stronger one, and the text says so.
4. **The three ingredients that do nothing below Assimilator Level 6** (2). (a) The details and the menu say "Nothing before
   Assimilator Level 6" [recommended: P30's levels stay]; (b) they give a weak form from Level 1 (one negative effect removed;
   Soulglass Shard 1 turn).
5. **Potions outside battle** (24, 25). (a) The same rules as in battle: the Quartermaster and healing bonuses count, undead
   companions aren't healed [recommended: one rule]; (b) as today.
6. **Fewer rarer ingredients than promised** (11). (a) The line gives the true number [recommended]; (b) neighbouring regions fill
   up to 5 and 3.
7. **The restock while a shop is open** (16; every shop's, one answer with the other report). (a) The shelves change at once and the
   status line says so [recommended]; (b) what you see stays until you leave.
8. **"Sell all" at the Apothecary** (18). (a) Asks for favourites and for rare things and better [recommended: no question for six
   berries]; (b) always asks, as the General Store does; (c) never.
9. **How long a thrown poison's reduction lasts** (6, 7). (a) As many of the enemy's turns as the text says, like its damage
   [recommended: Blinding Powder then works on bosses for one turn]; (b) as today, with the texts lowered by one, and Blinding
   Powder at least one turn. It touches GM5's durations for spells and skills: to be asked together with them.
10. **Earning by brewing** (27). (a) Stays: it is limited by the shelves and P28 and P31 approved the prices [recommended]; (b)
    potions you can brew sell for a quarter; (c) ingredients in the shop cost half as much again.

Settled already, so not asked: rooms and sounds (GM6-1, GM6-2), prices, stock sizes, bands (P3, P13–P16, P28), the pictures (P2),
effects true to their text (GM5-6; it covers faults 8–10 and 13).

## 15. How to test what

| Part | How | In a cloud session now? |
|---|---|---|
| The data as records; counts and references | converter test over `cons` and `data` (a JS file: read it through Node, as the oracle does); `check-data.cjs`'s checks as `[Check]`s and tests | yes |
| Bands, weights, sampling, recipe matching, offers, regional lists, quantities | Node: `se` alone, `alch` + `data` with `globalThis`, scripted draws | yes |
| Whole stocks draw by draw, buying, brewing, selling, saving, texts | Node through the kit (`kit-b.cjs`): the page's own functions with stub elements; an oracle module `apothecary.cjs` | yes |
| Using a potion outside battle | the same | yes; companions as targets when GM11 has them |
| Drops | Node; GM5's step A9 | yes |
| What the items do in battle | GM5's oracle: `battle-items.cjs`, every consumable | yes (GM5) |
| The restock with a running clock, enemies loaded late, focus, Escape, the list of who drinks | only in the client (`client-part.js`: 20 s) | yes |
| The window's look | a capture `game-apothecary-<menu>` in `Reference/game-capture.js`, five menus, empty and with an entry shown, three states of the cauldron, the room masked, seeded as `game-shop` | yes (Xvfb), the user's PC for the references the repo keeps |
| The cauldron's motion | the values at 0, 200, 400, 1,200, 1,600 ms | yes |

**Can be built now without a GPU, Blender approval or GM4's towns**: the records and their converter, the catalogue and the filled
tabs, details, the pack's Use, stock, recipes and brewing as rules, their save parts, the window on a plain background opened
from a test place. **Has to wait**: a real settlement, its kind and region and the clock's windows (GM4); the region's rarer
ingredients from enemies (GM9's and GM10's tables: until then from the old tables as data); the two rooms, the cauldron, the 118
pictures of flasks and ingredients (Blender and the user's approval); ingredients from fights (GM5 A9 and GM9).

**Not confirmed**: the keyboard's Tab leaving the window (no trap in the code; not pressed); the class drafts' hooks beyond
the lines named; the wide layouts above 1440 (`shots/potions-1440.png` is the widest looked at).
