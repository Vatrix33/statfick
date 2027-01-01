# Magic: spells, the spell book, Augmentation and the Magic Towers (GM7)

The game's seventh milestone (`Docs/Game-Plan.md`, GM7): 556 spells, casting in battle, summoned creatures, the spell book, the
Magic Tower and the Institute of Magic with runes and Spell Augmentation, Control Weather, the spells' looks and sounds, and
the twelve Tier 10 scenes.

Written on 2026-12-25 (docs only) from four surveys made that day: `Survey/magic-rules.md` (numbers, casting, effects, summons),
`Survey/magic-content.md` (the approved drafts, spell by spell), `Survey/magic-towers.md` (tower, Institute, spell book, Tier 10)
and `Survey/magic-port.md` (what the port has). This document decides; those describe. Paths are relative to `engine/`; D is
`Game/Statventure.Game.Data`, P is `Game/Statventure.Game`, T is `Tests/Statventure.Game.Tests`. "R 4" is fault 4 of the rules survey,
"W 4" of the towers survey. "The drafts" are `Docs/Port-Tasks/12_Spell_Rework/`, "AUG" its `Spell-Augmentation.md`, "ES" its
`Element-Statuses.md`. Run for this document: counts over the survey's data, and the old summons in the old game with and without
their classes (B3). What the surveys ran is marked there.

## Decisions

### The go (the user, 2026-12-25, the question tool)

"GM5 (combat) and GM6 (towns) are nearly finished here; what's left waits for GM4, your PC, or your answers on the shop scenes page. May I
start GM7 (spells, spell book, Magic Towers) tonight?" **"Yes, start GM7 (Recommended)".** GM7 starts beside GM3's and GM4's open work
and in a cloud session, so the steps that need no answer and no other milestone come first.

### The user's decisions (2026-12-25, the question tool)

- **GM7-1 The spells' looks: "One per element and kind (Recommended)".** Twelve elements, each with an offensive, a support and a summon
  design, varied by tier and by how many are struck. (Not a look for each of the 549 spells.)
- **GM7-2 The Tier 10 animations: "Short 3D scenes (Recommended)".** About 2 seconds over the battle; the battle isn't held up, there is no
  skip. One for each element's Tier 10 spell. (Not cutscenes with bars that can be skipped.)
- **GM7-3 The spells' sounds: "Per element and kind (Recommended)".** A cast and an impact for each, varied by tier. (Not a sound a spell.)

### The user's answers (2026-12-25, before the night's work; the question tool)

What this design asked. Four are not the recommendation: GM7-7, GM7-10, GM7-12, GM7-13. What each is about, and tables N and L, stand below it.

| | Question | Recommended · the others | The user, 2026-12-25 | For |
| --- | --- | --- | --- | --- |
| GM7-4 | A spell misses somebody: what is lost? | **only what it does to whoever is missed** · as the old game | as recommended: "Only what that enemy would suffer" | B1 |
| GM7-5 | A target falls before a spell's last strike: where do the rest go? | **to another enemy, drawn, as a ritual's** · they are lost | as recommended: "To another enemy" | B1 |
| GM7-6 | A bonus for some turns from a spell cast twice at once | **counts twice** · the second only renews the first | as recommended: "The bonus counts twice" | B1 |
| GM7-7 | Eight spells take 1 AP, which takes nothing from most enemies | **2 AP, as Shocked** · 1 AP, as drafted · 2 AP at half the chance | **changed**: "1 AP, as drafted" | B2 |
| GM7-8 | Numbers the drafts leave out: table N | **as proposed there** · single rows changed | as recommended: "As proposed", the whole table | B2, B3 |
| GM7-9 | Lines with two readings: table L | **as proposed there** · single rows changed | as recommended: "As proposed", the whole table | B2, B3 |
| GM7-10 | What are the summoned creatures until GM9? | **the old ones, in data GM9 takes over** · no summon spells until GM9 · one plain creature a level | **changed**: "No summon spells until GM9": they exist but can't be learned or cast yet | B3 |
| GM7-12 | Can a helpful spell fail in a Mana Storm? | **no, only one meant to harm** · every spell, one in twenty | **changed**: "Yes, every spell": one in twenty heals fails too | B1 |
| GM7-13 | Control Weather on the map: how long, how far? | **6 hours, 45 km around that place** · 6 hours, 30 km around the hero, moving along · 3 hours, the whole region | **changed**: "4 hours, 30km Radius around the place it was cast" | B4 |
| GM7-14 | What can be used from the spell book outside a battle? | **heals, cures, Mana spells; Control Weather on the map** · only Control Weather · as the old game | as recommended: "Heal, cure, Mana, weather" | B4 |
| GM7-15 | Many known spells, in the book and in battle | **filters, search, by tier; castable ones first in battle** · the same order in both · as learned | as recommended: "Filters and search" | C2, C3 |
| GM7-16 | When does a Tier 10 spell's hit show? | **at its scene's own strike** · at once, under the scene · the scene small at the top | as recommended: "When the scene strikes" | D6 |
| GM7-17 | Words of a Tier 10 scene | **only the spell's name** · the old card's words · none | as recommended: "Only the spell's name" | D6 |
| GM7-18 | The rooms of the Magic Tower and the Institute | **the old sanctum; a bright hall on the lake** · the Tower in lighter stone for both · a round library | as recommended: "Sanctum and bright hall" | D8 |
| GM7-19 | How strong is a weather Control Weather calls? | **as the natural one** · stronger, by a factor to be named | as recommended: "As strong as the natural one" | A21 |
| GM7-20 | Puppet Strings on bosses and unique enemies | **never works on them, they still take the damage** · they resist half the time | as recommended: "Never works on them"; they still take the damage | A13 |
| GM7-21 | Prismatic Bolt, two elements resisted equally little | **one of them, drawn** · Basic first, then the elements' order | as recommended: "One of them at random" | A9 |
| GM7-22 | Six more names that two things share | **both keep them** · the spells get new ones | as recommended: "Keep the names" | A5, A6 |

**What follows from the four that changed:**

- *GM7-7:* the eight spells keep 1 AP and their lowered power. (Tripwire and Paralytic Toxin take 2 AP all the same: GM5-193, asked by itself.) E1 looks at what the eight are worth.
- *GM7-10:* the 34 summon spells have their records and descriptions. While the game has no file for a spell's creature, no tower offers the spell, it can't be learned, and a cast is refused with a reason. They come on
  by themselves with GM9's creatures. The summons' rules (A14) are built and tested with made-up creatures. B3, the summons' rows of tables N and L (answered, used then), GM7-11 and GM7-25 are GM9's.
- *GM7-12:* the Mana Storm's draw is one a spell, whoever it is meant for.
- *GM7-13:* a circle of 30 km around the place where it was cast; it doesn't move along.

- **GM7-4.** The old game has two rules. A spell at one enemy that misses does nothing at all, not even what it does for its caster. A spell at all enemies that misses one of them loses only its
  damage there; a weakness or a stun lands on the missed one all the same (R 2, R 3). Misses get more common: Tempest Veil 20 %, Eclipse Mantle 25 %, Umbral Veil and Forecast 15 %.
- **GM7-5.** Arcane Missiles, Twister, Frost Shard, and any spell cast twice. In the old game a second strike hits the one who lies there already, "deals 0" (R 10). A ritual whose
  target has fallen strikes another random enemy, a helpful one another ally (SP66).
- **GM7-6.** Recursion, and GM8's Doubled Spell. "+20 % Armor for 3 turns" becomes +40 %, as the old game does by accident (R 28); or the doubling does nothing for such a spell. What is measured in [X], such as
  healing and damage, comes twice either way: with the doubled spell in full, with Recursion the second time at 60 % of the power.
- **GM7-7.** Undertow Spear, Avalanche, Seismic Cathedral, Drowning Depths, Mudslide, Earthquake, Spore Cloud, Stampede. An enemy with weapons has 5 AP and strikes for 2, so it strikes twice with 4 as with 5: Shocked
  and Topple take 2 for that reason (GM5-156). Their power is already lowered for the loss. (GM5-193 asked for Tripwire and Paralytic Toxin.)
- **GM7-10.** 34 spells call 31 creatures: 28 of the old game's enemies; Mana Golem, Storm Roc and the Greater Fire Spirit (N9) are new. Two of the seven unchanged spells call two more: War Horn (Zik Lun's) the
  Hill Troll, Imp Retinue (Ji'ruan's and the Black Dragon's) the Void Imp. The first answer brings all 33 with their old level, HP, attacks and spells, as mannequins (GM5-132). The three new ones get numbers made like
  their neighbours'; the user sees them first. With the second answer B3, GM7-11 and GM7-25 move to GM9, and the 34 spells are there but can't be learned or cast.
- **GM7-13.** On a road one goes 7 km an hour, so 42 km are what one walks in 6 hours, 28 in 4. A region is about 168 × 105 km; a natural front reaches 90 to 240 km and lives a day or more.
- **GM7-14.** In the old game Use takes the Mana and does nothing (R 4, W 5). The first answer follows the battle's rules, on oneself or a companion, as potions do (GM6-13); all other spells have no Use.
- **GM7-15.** A hero can know a hundred spells. The old lists had them as learned, with All, Damage and Support. The first answer: All, Damage, Support and Summon, a row of the elements, a search; by tier, then
  by name.
- **GM7-16.** The scene lies over the battle for 2 s and holds nothing up (GM7-2). The first answer moves only this hit's own beat: it shows about 1.2 s in, its numbers stay until the scene has faded, and nothing waits
  for the scene's end. With the second the numbers may be gone before the scene is.
- **GM7-17.** The first answer: small, at the lower edge. The old card: "Mythical sorcery · Tier X", the name, "Ser Alrik · The first fire remembers its name."
- **GM7-19.** The sky's numbers are far milder than the old spell's: its Torrential Rain took 80 % off Fire damage, which is fair for a spell but not for a sky over a whole region (`Combat.md` 454). WX4 has one shared
  set; a stronger called weather needs a factor over all 23 kinds.
- **GM7-20.** Its rule line says "Bosses and unique enemies resist", its description "Bosses resist". Four other spells say "resists half the time" and mean a draw; Dominate says "can't".
- **GM7-22.** Gale Step, Tailwind, Static Charge and Open Veins are new class skills as well, Avalanche a masterwork, Blood Moon a weather. With the first answer the log says which it is where both can happen in one
  battle ("The Blood Moon passes." is the weather's line).

**Table N (GM7-8): what a draft doesn't say**

| | Spell | Missing | Proposed |
| --- | --- | --- | --- |
| N1 | Greater Fire Spirit, Fire Elemental, Flame Blade, Fireball | the share their Burning takes each turn | 15 % of the hit, as in most Fire spells |
| N2 | Phoenix Ward, Burning Ground | the same; they have no hit | 15 % of [X], as Burning Cloak |
| N3 | High Griffon | how long its Root holds | 2 turns, as the other beasts' |
| N4 | Bloodbrand | how long its Bleeding lasts | 3 turns, as all others |
| N5 | Raise Dead, Danse Macabre, Sepulcher Verdict | their thralls' Wither; how many of the last may stand | as Call of the Dead's: 30 %, 2 turns; at most 1 |
| N6 | Permafrost Torrent | how long its own Chill lasts, before every Chill gets 2 turns more | 2 turns |
| N7 | Glyph of Exposure | how long each Exposed lasts | 2 turns; the next renews it, so three stand together |
| N8 | Frozen Tomb | how long the Chill lasts that a boss gets instead | 2 turns |
| N9 | Greater Fire Spirit | its creature; today the Tier 2 spell's Level 8 spirit with more HP and damage | one of its own, about Level 13, as the Greater Water Spirit is |
| N10 | Mudslide, Dark Slumber | one Soaks for 2 turns without offering "Effect duration"; the other offers "Effect chance" and has none | the first gets it, the second loses it (SP14) |

**Table L (GM7-9): two readings.** L1 and L8 are no questions any more: approved drafts settle both ("Told, not asked", Hemorrhage Halo and the nine summons).

| | Spell | The question | Proposed · the other |
| --- | --- | --- | --- |
| L2 | Hemalock | "Bleed for 3 turns; its Bleeding lasts 2 turns longer" | 5 turns together, an older Bleeding gets the 2 as well · only an older one |
| L3 | Spellward Dome, Arcane Intercept | does an enemy's spell at everybody use up each ally's ward? | yes · no, only a spell at one ally |
| L4 | Dispel Magic, Umbral Hook, Fracture the Law and five more | is Blessed a buff they end or steal? | no, as GM5-65 · yes |
| L5 | Bear's Form | what does the bear strike with? | claws, as strong as one's own weapon · the weapon in hand |
| L6 | Lightning Rod | an enemy's Lightning spell at the whole party | strikes the rod alone, once, for half · strikes the rod once for each ally |
| L7 | 22 summons whose drafts say "every attack" | do their spells grow too? SP29 says "its HP and damage" | yes, every hit and spell · only their weapon |
| L9 | four spells call the same Undead Thrall | "one at a time", "at most 4": of all thralls or of the spell's own? | the spell's own · all together |

**The scenes proposed for GM7-18.** The house folk are the same persons at all hours; the user sees every picture before it goes into the game (as GM6-164). The Tower stands in castle cities of all
four families of regions (GM6-111), so it needs 12 pictures, the Institute 3.

| Room | Day | Dusk | Night |
| --- | --- | --- | --- |
| The Tower's sanctum | the archmage reads to two visitors, the runecarver cuts a stone | he lights the floating candles, a witch tries a staff | he charts the stars, the runecarver sleeps over his stones |
| The Institute's hall | a teacher shows students a glowing sign, a healer fits a white robe | a healer binds a fisher's arm, a student carries books back | one student reads by a lamp, the moon on the lake |

The sanctum: a round chamber of dark stone, books up to the ceiling, an orrery, a blue circle on the floor. The hall: white stone, tall windows on the water, a desk, a cabinet of robes.

### The user's answers (2026-12-26, one page with GM5's and GM6's)

"All as recommended, except: GM6-188 c; GM7-35 b; GM7-41 b; GM7-26 c." The recommended answer stands first, the others after "·"; what some of them are about stands under the table.

| | Question | Recommended · the others | The user, 2026-12-26 | For |
| --- | --- | --- | --- | --- |
| GM7-11 | Do Undead creatures cast the spells they know? | **yes, by a mark in their file; an Undead hero still can't** · no, as in the old game | as recommended | B3 |
| GM7-23 | Do a spell's own shares on others and its later strikes set off reactions? | **yes, every strike of the spell's own** · only its first strike, and Chain Resonance's arcs | as recommended | A9 |
| GM7-24 | "Nothing can slow them": Chilled and Soaked lower Speed and do something else | **they take hold without the loss of Speed** · they don't take hold at all | as recommended | A11 |
| GM7-25 | The old summons owe a part of their strength to old classes, which don't come over | **HP and attributes as they came out in the old game** · HP as approved, weaker blows and spells | as recommended | B3 |
| GM7-26 | The words before a favourite rune is sold at the Tower | **"This rune is favorited." for one and for all its copies** · one: "This item is favorited.", as in every shop (GM6-27), all: "This rune is favorited.", as at the old Tower (built so) · "This item is favorited." in both | **changed:** "This item is favorited." for both, as in every other shop | C5 |
| GM7-27 | Basic's and Death's colours (circles, then the spells' looks) | **steel blue; mauve with bone, as their statuses and texts** · violet; bone and green, as their spells in the old game's battles · violet; mauve · steel blue; bone and green | as recommended | C7, D1, D2 |
| GM7-28 | How the circles are drawn | **ink and flat tones, as everything a battle shows** · lines of light only | as recommended | C7 |
| GM7-29 | The twelve | **all as drawn** · all but named ones · Death without its skulls | as recommended | C7 |
| GM7-30 | How a spot shows its ranks | **a filled gem and a bead a rank, a rim that grows** · gems only · beads only · a thicker outline only | as recommended | C7 |
| GM7-31 | What moves | **slow turning, breathing light, sparks, a flicker of the bolts** · only the light · nothing after the lighting up | as recommended | C7 |
| GM7-32 | The lighting up | **about a second: light, ring, crown, the spots one after another** · a plain fade of a third of a second | as recommended | C7, D3 |
| GM7-33 | How a spot says what it raises | **a small sign, its name beside the circle and under the pointer** · its name beside every spot too | as recommended | C7 |
| GM7-34 | The empty circle | **the twelve elements' signs on its ring** · a plain ring | as recommended | C7 |
| GM7-35 | The two lists | **one under the other at every size** · two tabs in a small window · always two tabs | **changed:** "Two tabs in a small window" | C7 |
| GM7-36 | A list's row in a small window | **without the element's word, which the seal and the edge show** · with it, on a second line | as recommended | C7 |
| GM7-37 | Sides | **lists left, circle right, as in Rune Fitting** · the circle left | as recommended | C7 |
| GM7-38 | A symbol deeper than its line stands up to 1.5 px lower than in Chromium (Engine-Plan.md, "a `line-height: normal` line …", found in GM1 step 7) | **mend the engine now, before windows with symbols in their lines are built** · with the companions' milestone, whose sheet is the only captured window that meets it · leave it, named in the test | as recommended | C2, C5, C6 |
| GM7-39 | The disc of Eventide Absolute's scene | **darkness closes over it until a crescent is left, as the old drawing meant** · it stays full, as the old game showed it · it is covered wholly, only its rim is left | as recommended | D7 |
| GM7-40 | The Tower's sanctum and the Institute's hall by day, with their films | **as shown; dusk and night in the same way** · with changes the user names · another direction for one of them | as recommended | D8, C5, C8 |
| GM7-41 | In a small window (820 × 600) the line of text lay over the archmage's face | **lectern, readers and staffs stand further to the right, his face is free (shown)** · he stays, as in the shops (GM6-185) · the line is shortened there | **changed:** "He stays where he was" | D8 |
| GM7-42 | The books and candles in the air of the sanctum | **they stand still; flames, lights and sparks move (shown)** · they bob slowly, which needs a second picture of what lies behind them | as recommended | D8 |
| GM7-43 | The Institute's hall | **looks the same whatever the land, as the Institute stands in one place (shown)** · it takes the land's stone, wood and cloth, as the Tower does | as recommended | D8 |

**What follows from the three that changed:**

- *GM7-26:* one question for a favourite, "This item is favorited.", at the old Tower too, for one rune and for all its copies.
- *GM7-35:* at the sizes where the window is small ("your spells" and "your companions' spells") two tabs; else one list under the other.
- *GM7-41:* lectern, readers and staffs go back to where they stood before the sample was changed for it; the shop's line lies over the archmage's face at 820 × 600, as over others in the shops (GM6-185, GM6-188). All else in the picture stays as shown (GM7-40).

- **GM7-40.** What the pictures decide with it, if they stay: the archmage reads to a young woman from the road and a boy; by day only the three candles over his book burn; the circle bears the twelve elements'
  signs; the teacher draws Holy's sign; the hall has a floor of pale and blue tiles with a star, one banner, and in front a basket of bandages, a crate of robes and the pupils' books. The scripts of the
  rooms are in the repo with the shops' rooms.
- **GM7-11.** Fifteen kinds of enemy, vampires and wraiths among them, know spells and never cast, since no Undead can (R 21). The Pale Monarch, the dearest summon (250 Mana), knows 20.
- **GM7-23.** The shares: Inferno Orb, Starfire Spear, Meteor Spire, Chain Lightning, Fireball, Inferno Strike, Tidal Lash; Flame Spiral's second strike; later strikes: Ball Lightning (it has no other), Arcane
  Cataclysm, Null Star, Prism Aegis's burst. By the first answer a Fireball's flames set off a reaction on every enemy that bears a fitting status. It can't go on without an end: what a reaction spreads never
  reacts (GM7-P9). What nine spells take from a target at its own turns (Thorn Prick, Rot, Suffocate and others) is a toll like Burning's and doesn't react either way.
- **GM7-24.** Eye of the Gale ("no Speed loss") and Calm Within ("nothing can slow them"). Chilled also counts towards Frozen, Soaked lowers Evasion too and lets
  Lightning and Ice react; by the first answer all that stays.
- **GM7-25.** The Stone Giant has 1,518 HP and 381 Strength with its old classes, 675 and 231 without; its HP are approved (SP31). The first answer writes the numbers that came out into its sheet; the classes'
  skills and passives fall away either way, until GM9 gives enemies the new classes.

### The user's answers (2026-12-26, the question tool, on what step A4 found)

| | Question | Recommended · the others | The user, 2026-12-26 | For |
| --- | --- | --- | --- | --- |
| GM7-44 | 16 new spells are "offensive" in their drafts and deal nothing when cast: Flame Blade, Burning Ground, Immolate, Seismic Charge, Whistling Wind, Static Charge, Static Field, Supercharge, Frost Weapon, Frozen Ground, Bless Weapon, Grasping Weeds, Wail, Sanguine Aura, Crimson Fury and Ball Lightning. Damage or support (filter, symbol, id)? | **the first 15 support, Ball Lightning damage, since its orb strikes enemies itself (built so)** · all 16 support · all 16 damage · each one decided | as recommended | A17, C2 |
| GM7-45 | What do ranks do in an attribute the spell no longer offers, since a mod or a new version changed it? | **they stay and do nothing until the spell offers it again** · they still work · they are taken off, half of what they cost comes back | **changed:** "Removed, no refund" | A7, A17 |
| GM7-46 | What does Burning take when Prismatic Bolt strikes as Fire? The draft doesn't say | **15 % of the hit each turn, as N1 gives the Fire spells** · 15 % of the spell's power each turn · a share of the target's maximum HP | as recommended | A5 |
| GM7-47 | Eight reworked spells that don't cost 3 AP don't say so in their text, as all others do: Manastrike, Arcane Intercept, Fire Whip, Seablade, Knocked, Electrocute, Wounded Claw (2 each), Overcharge Cannon (5) | **the sentence comes in ("This spell costs 2 AP.")** · the texts stay as they are | as recommended | A5, A6 |

*GM7-45:* the ranks go as the character opens, and with them their part of the money paid (GM7-P15), so that unlearning later gives nothing back for them either. A spell whose mod is gone altogether keeps its ranks (GM7-P14): it
comes back with the mod.

### The user's answers (2026-12-26, the question tool, on what steps A5 and A7 found)

| | Question | Recommended · the others | The user, 2026-12-26 | For |
| --- | --- | --- | --- | --- |
| GM7-48 | Prismatic Bolt leaves the status of the element it strikes with (30 %). As Holy that is Blessed, which would heal the enemy | **no status as Holy** · Exposed instead · it blesses the enemy, as the draft says | **changed:** "Exposed instead" | A5, A9 |
| GM7-49 | Number words in the approved texts ("five bolts", "half of the damage") | **words stay where no rank changes the number, digits where one can** · digits everywhere, about 120 of the 549 texts | as recommended | A5, A6 |
| GM7-50 | Does what a spell does to its own caster for the worse grow too with ranks in "Effect strength" (Fortress of Stone, Stone Bastion, Crimson Fury, Immolate, Supercharge)? | **yes, the whole effect** · only the good part grows | **changed:** "Only the good part grows" | A7 |
| GM7-51 | How does a spell's file say that its [X] rounds down (the seven kept spells)? | **by `inCatalogue: false`; a mod's hidden spell rounds down too** · a field of its own · the seven round to the nearest too, up to 1 more than in the old game | as recommended | A7 |
| GM7-52 | The old game's Mana costs are 1 too low where the machine's binary fractions fall a hair short (a Dragon pays 4 for Erode, exactly 5; six of its spells) | **the exact number, as with the shops' prices (GM6-31)** · the old numbers | as recommended ("Use exact Mana costs") | A7, A8 |

### The user's answers (2026-12-26, a page with 23 films, on the looks of Fire's spells)

"All as recommended, except: GM7-56 b; GM7-58 “Tier 5 onward”."

| | Question | Recommended · the others | The user, 2026-12-26 | For |
| --- | --- | --- | --- | --- |
| GM7-53 | Fire's spells as a whole, the pattern for the other eleven elements | **good** · change something | as recommended | D1, D2 |
| GM7-54 | The ground round the caster | **weak spells a ring, strong ones flames standing on it** · standing flames at every tier · the ring alone | as recommended | D1, D2 |
| GM7-55 | How strong spells differ from weak ones | **a shape of their own (a sun, a column of fire)** · the same shape, larger | as recommended | D1, D2 |
| GM7-56 | Does the light change with the strongest spells? | **no** · sky and ground turn warm while the spell lasts; the figures and the fire keep their colours (a new part in the stage's player) | **changed:** "b", they turn warm | D1, D2, C4 |
| GM7-57 | The caster's pose for help and summoning | **the hand or weapon raised overhead** · the throw of an attack | as recommended | D1, C4 |
| GM7-58 | From which tier a spell looks strong (tier 10 has its own scene) | **6** · 7 · 4 | **changed:** "Tier 5 onward" | D1, D2, C4 |
| GM7-59 | The other elements | **the next four (Basic, Water, Earth, Wind) drawn from the table in "Step D1" and shown as films** · the table gone through with the user first | as recommended | D2 |

### The user's answers (2026-12-26 in the evening, the question tool, on what reading the Fire and Water spells brought up)

| | Question | Recommended · the others | The user, 2026-12-26 | For |
| --- | --- | --- | --- | --- |
| GM7-60 | Combustion: what does a rank in "Effect strength" raise? | **only the extra 50 %, at most to 75 %** · the whole 150 %, up to 225 % | as recommended | A5, A7 |
| GM7-61 | Phoenix Mantle's "no Burning": does a burn end that is there already? | **yes, as Chill and Freeze** · only new ones are kept off | as recommended | A5 |
| GM7-62 | Sunfire Brand: do the other enemies take 30 % of its own first hit too? | **no, only of the Fire damage after it** · yes | as recommended | A5, A9 |
| GM7-63 | The First Flame: for how much does somebody burn whom the hit costs nothing (they resist Fire wholly)? | **25 % of what it would have cost without the resistance** · of the real hit, so nothing · of the spell's power | as recommended | A9 |
| GM7-64 | Flame Blade: 15 % of what does its Burning take? | **the whole attack** · only the added Fire damage | as recommended | A10 |
| GM7-65 | Immolate: can the 3 % of maximum HP at each turn's start defeat its caster? | **yes, as every other loss at a turn's start** · no, the last HP stays, and the text says so | **changed:** "No, 1 HP stays" | A5 |
| GM7-66 | Tide Ward on an ally who burns and has another debuff | **the Burning is the one it takes** · the Burning goes as with any Water spell, and one more | as recommended | A9 |
| GM7-67 | Wellspring: which healing gives Mana? | **the HP that came back by a spell, a skill or an item** · what was too much as well · only healing spells · everything, drains and HP each turn too | as recommended | A9 |
| GM7-68 | From which tier do sky and ground change their light (GM7-56)? | **5, with the strong look; other elements tint the scene in their own colour** · 8 | as recommended | D1, D2, C4 |
| GM7-69 | Superconductor links all enemies: what if a later Lightning spell strikes them all? | **the 30 % once a spell** · every hit spreads, with 4 enemies 90 % more, with 8 210 % · only spells at one enemy spread | **changed:** "Every hit spreads" | A5, A9 |
| GM7-70 | Static Field: when does it strike an enemy that casts? | **after the spell** · before it, so whoever falls doesn't cast | as recommended | A13 |
| GM7-71 | Turn to Stone: what becomes of a boss that resists? | **damage, and Cracked with 2 stacks at once** · only the damage | as recommended | A5, A13 |

### The user's answers (2027-01-01, one page with all 36 open questions of GM5, GM6 and GM7)

"All as recommended, except: GM7-73 c; GM7-76 b; GM7-74 b; GM7-90 b; GM7-93 b; GM7-94 b; GM7-98 c; GM7-103 b; GM7-72 c." The first of the options, in bold, is the recommended one.

| | Question | Recommended · the others | The user, 2027-01-01 | For |
| --- | --- | --- | --- | --- |
| GM7-72 | May a rank in "Effect chance" still be bought when the chance is at 100 % already? Every chance of 56 % and more gets there before its fifth rank | **no, with the reason "Effect chance is at 100% already."** · yes, and the circle shows "100%" before and after · yes, and the window warns before it is bought | **c:** yes, with a warning | A17 |
| GM7-73 | Lament, when a taunt draws both of its targets to the same enemy | **one strike, and only the normal price** · one strike, and the extra Mana is lost · two strikes on the same enemy, as in the old game | **c:** two strikes | A8 (built so), A15 |
| GM7-74 | Turn to Stone on an enemy that can't be petrified again yet | **only the damage: nobody wakes, so nobody is Cracked** · the damage, and Cracked with 2 stacks for 3 turns at once, as a boss that resists (GM7-71) | **b:** Cracked too | A13 |
| GM7-75 | Turn to Stone: from when do the 3 turns count in which the same enemy can't be petrified again? | **from turning to stone: it loses one turn in three at most** · from its waking: one in four, as Frozen counts its own | as recommended | A13 |
| GM7-76 | Immolate beside an ally's Connected Balancer, who takes half of what the fire costs each turn: may the ally fall by that? | **no, the fire takes nobody's last HP** · yes, a share is damage like any other the Balancer hands on · the Balancer doesn't share the spell's price | **b:** they can fall | A9 |
| GM7-77 | "Takes 15% less damage" without a limit (Taunting Stone, Water Prison, Tomb Ward, Hallowed Refuge; the other way round Cursed Mark, Crimson Fury): also of what a Burning, a Bleeding or a poison takes at a turn's start? | **yes, of all damage, for spells, classes and gear; a Burning laid by a lowered hit is lowered once more** · yes for spells, classes and gear stay · no, of attacks alone, and the texts get other words | as recommended | A9 |
| GM7-78 | The looks of Basic (the page with 34 films and pictures, 2026-12-27) | **as shown** · with changes · another idea | as recommended | D2 |
| GM7-79 | The looks of Water | **as shown** · with changes · another idea | as recommended | D2 |
| GM7-80 | Aerial Riposte, "every attack that misses you is answered": also an enemy's spell that misses? | **yes, as the text says** · a weapon's attacks alone, and the text gets a word for it | as recommended | A10 (built so) |
| GM7-81 | What is a buff that a spell can end or steal (Oblivion Needle, Umbral Hook, Dispel Magic)? | **everything helpful put on for some turns: barriers, HP each turn, life-steal, less damage taken and wards too; no stance, season, trap, duel or Blessed** · only what a class's Dispel takes (GM5-65) · as the first, without barriers | as recommended | A9 |
| GM7-82 | Lament carries a spell to a second target: what the caster or another ally gets by the damage, the fall or the surplus and isn't a drain (Obsidian Pillar's barrier, Phoenix Spear's Mana, Mending Spring's surplus) | **counts for both targets together, once** · goes by the first target alone | as recommended | A9 |
| GM7-83 | Hemorrhage Halo cast twice on the same Bleeding | **doubled once at most** · doubled each time | as recommended | A9 |
| GM7-84 | Mana Transfer to an ally with less room than is given | **only as much is given as the ally can take** · all of it, and the rest is lost | as recommended | A9 |
| GM7-85 | A Battle Standard: a part of a healing that is shared out, and "your most wounded ally"? | **neither, as a Connected Balancer passes by it** · both, like any ally · its part, but never the most wounded | as recommended | A9 |
| GM7-86 | Summon - Storm Elemental: may the bolt it is called with Shock too? | **no, the text gives the 40 % to its own attacks alone** · yes | as recommended | A14 |
| GM7-87 | The eleven changed texts ("Step A5", "Changed texts") | **good as they are** · some otherwise | as recommended | A5 |
| GM7-88 | What a falling star of Basic comes apart into | **its own dark pieces and two panes with signs, which nobody takes for ice** · bright white shards | as recommended | D2 |
| GM7-89 | The light strong Basic and Water spells throw: both elements are blue | **Basic a silver grey, Water a deep teal** · each in the exact blue of its drawings | as recommended | D2 |
| GM7-90 | A weapon charged by a spell strikes somebody with a status the element reacts with (Static Surge on somebody Soaked) | **no reaction: what is added is a part of the blow** · the added damage reacts as a spell's hit does | **b:** it reacts | A10 |
| GM7-91 | A charged attack misses | **the charge is kept** · it is gone, as in the old game | as recommended | A10 (built so) |
| GM7-92 | One attack strikes several with a charge for so many attacks | **each takes the added damage, one attack is used** · only the first takes it · each one struck uses one | as recommended | A10 (built so) |
| GM7-93 | A second weapon in the off hand | **only the first hand's blow is charged, as in the old game** · the off hand's too, for its share, with one attack used for both | **b:** the off hand's too | A10 |
| GM7-94 | What strikes a random or another enemy (a spell's bolt, the Starfall Orb's star; the Forked Lightning Rod's second strike): does it reach somebody in a Shadow Step? | **no, it takes one of the others** · yes: nobody aims it · it can take them and is lost then · a bolt can't, a star can | **b:** yes | A24, A15 |
| GM7-95 | Is a turn meter pushed back a harm that the immune are spared? | **yes: whoever is immune to harmful effects, or Steadfast, isn't pushed back, and it is told as refused** · no, everybody is pushed · the immune aren't, the Steadfast are | as recommended | A24 |
| GM7-96 | Do weapons that never miss miss somebody with a chance to be missed (Tempest Veil)? | **no** · yes, the chance is a draw of its own | as recommended | A24 (built so) |
| GM7-97 | What is "its next attack or spell" (Reprimand)? | **the next one that would do damage, hit or miss** · the next thing cast or struck, a healing too · the next one that hits | as recommended | A24 (built so) |
| GM7-98 | Do Action Points that several spells take from the same next turn add up? | **no: the most counts, together with roots** · spells' add up among themselves · everything adds up, roots too | **c:** everything adds up | A24 |
| GM7-99 | A blow at whoever "takes 15% less damage" from the striker (Contempt) also spreads: how much do the others take? | **the stated share of what the blow did, so less too (GM5-9)** · as much as without Contempt | as recommended | A24 (built so) |
| GM7-100 | What heals somebody by their weapon attacks' damage (Bloodbrand, Crimson Pact, classes, armour, artifacts), with a charge on the weapon | **by the whole attack, what the charge added with it, whatever heals** · only what spells give goes by the whole attack · by the blow alone | as recommended | A10 |
| GM7-101 | Aerial Riposte and an attack with two weapons | **one answer, if neither hand hit** · one for each hand that misses | as recommended | A10 (built so) |
| GM7-102 | Arcane Reversal turns a spell back "with 60% of its power": what comes back? | **everything it would have done: the damage at 60 %, a Burning of the smaller damage, a slow or a stun in full** · only the damage · the damage, and a debuff with a 60 % chance | as recommended | A11 |
| GM7-103 | Aegis of Faith stops the next great hit: what of the Burning or the stun that comes with it? | **it still takes hold, only the damage is stopped** · nothing of the hit takes hold (one of the spell's two sentences gets clearer words) | **b:** nothing of it takes hold | A11 |
| GM7-104 | Which strikes that creatures make on their own set off reactions: the Greater Fire Spirit's burst as it falls, the Storm Elemental's bolt at a Lightning spell, the Lightning Elemental's arc? | **only the burst: the other two are answers, and answers never react** · none · all three | as recommended | A14 |
| GM7-105 | What stands over the head of a creature that a spell called? Six icons have room, its spell can give it seven effects | **one icon with the spell's name for all of them** · none, only its card says it | as recommended | A14 |
| GM7-106 | Does the Nullblade's Unraveling Edge ("weapon hits remove one magical buff") take the same buffs as a spell (GM7-81)? | **yes, one meaning of "buff"; still the oldest first, one a hit** · the same without barriers · as in the old game: raised attributes, defences and damage only | as recommended | A9 |
| GM7-107 | Table L7 lets every hit and spell of a called creature grow with the power of the spell that called it. Also what hurts later without a strike of its own: the answer of its Burning Cloak, damage at an enemy's turns (Volt Pike, Suffocate), what a weapon charge adds to its blow? | **no, only its strikes** · the answers and the damage at an enemy's turns, no charge · all of them | as recommended | A14 |
| GM7-108 | A Lightning spell meant for somebody else leaps by Electrocute to one with a guard against spells (Spellstop, Arcane Reversal). What does the guard do? | **it waits for a spell that is meant for them, and the leap strikes** · it keeps the leap off or turns it back, and is used up (where the spell was meant for both, it does so anyway) | as recommended | A11 |
| GM7-109 | Dawn Shelter: "the first blow that would defeat them leaves them at 1 HP instead and heals them". What is such a blow? | **any damage, a Burning or a poison too** · only an attack or a spell | as recommended | A11 |
| GM7-110 | While the Ice Elemental stands, enemies freeze at two stacks of Chill. One has two already as it is summoned? | **freezes at once** · only at their next Chill | as recommended | A14 |
| GM7-111 | Rime Spike "always Chills the target, and a Frozen target shatters". Is one who has just been shattered Chilled too? | **no, as with Glacial Lance: nobody Frozen takes a Chill** · yes, one stack, as the ice is gone by then | as recommended | A6 |
| GM7-112 | The looks of Earth (the page with 34 films and pictures, 2027-01-01) | **as shown** · with changes | as recommended | D2 |
| GM7-113 | The looks of Wind, drawn lighter than the other four on purpose | **as shown** · with changes | as recommended | D2 |
| GM7-114 | How the last seven elements go on | **drawn from the table in "Step D1" and shown as films: Lightning, Ice and Holy first, then Dark, Nature, Death and Blood** · their shapes gone through with the user first, then drawn | as recommended | D2 |

### Earlier decisions that bind GM7

From the plan (`Docs/Game-Plan.md`):

- **GP-1:** the reworks are built in; no old class and no old spell but the seven of SP4 comes over. **GP-3, GP-4:** the art comes with the
  milestone, by scripts. **GP-9, GM4-9b:** the new regions' castle cities have a Magic Tower. **GP-10:** Control Weather is GM7's part of the
  weather. **GP-11:** the anime look. **GM1-5:** the random state is never saved.

The spells (SP1 to SP69, `Docs/Engine-Plan.md` 3622 to 3840; all 29 drafts are approved):

- **What is there:** 381 reworked and 168 new spells, twelve elements with Basic among them (SP3); every element has a summon and a
  Dragonbreath (SP33); four new summons (SP34, SP48). Seven spells stay as they are (SP4): War Horn, Call the Storm, Thunderbolt of Talos,
  Stonecrust, Wheel of the Year, Vulcanic Charge, Summon Imp Retinue.
- **Power:** the approved curve (SP19, SP22), all enemies at 75 % (SP18), Mana scarce (SP17), no critical hits (SP20). AP belong to a spell's
  design: 3 for most, 2, 4 and 5 for some (SP7).
- **Statuses and reactions** (SP30 to SP32): chance and turns are the spell's. 28 spells borrow another element's status: it keeps its own
  element, reactions follow the spell's (SP60, SP61). Bosses can't be defeated outright (SP46).
- **Summons** keep their level; their HP and damage grow with the spell's power (SP29).
- **Augmentation:** up to 5 ranks an attribute (duration 3), 10 a spell (SP10); one common list that shows only what applies (SP14); summons have
  Vitality, Might and Speed instead of the effects' three (SP26). The k-th rank costs k × 10 % of the spell's tower price (SP27).
  Half of what was paid comes back at a reset, and unlearning resets (SP13). The Institute takes 25 % off (SP12), the Church of Talos 10 %, 40 % for
  Lightning and Wind (SP24, GM13). Each hero and companion has ranks of their own (SP13); enemies' ranks are GM9's (SP16).
- **Its menu** (SP25): an empty circle with one open slot, two lists (the player's spells, the companions'), a lit circle for each element with a small
  animation and a sound, a sign for offensive, summon and defensive spells, a spot for each attribute, an upgraded spot visibly reinforced.
- **Weaving and rituals** (SP11, SP63 to SP69) are the Spellweaver's and the Ritual Caster's: GM8. The **Tier 10 animations** are reworked (SP47: GM7-2).
- **Names used twice:** three pairs are decided and stay: Mountain Shelter (SP38), Electrocute (SP40), Dawn's Shelter and Dawn Shelter (SP43). Six more were
  found since: GM7-22.

The weather (WX, `Docs/Engine-Plan.md` 3078 to 3168): one shared set of 23 kinds; Control Weather puts any of them over the natural weather for
15 turns (WX4, WX6); it can be cast on the map too, for a few game hours around the hero, its reach and length approved with GM7 (WX10); it
overrides Stormwake's rain (WX15) and works in a battle indoors (WX17). The numbers are GM5-13's (WX12), for a called weather too (GM7-19).

GM5 (`Combat.md`):

- What is shown is what strikes (GM5-5); effects do what their text says (GM5-6); one rule of death, nothing happens to or through the fallen
  (GM5-7); the longer stun and the bigger barrier stay (GM5-8); N turns are N whole turns of the bearer (GM5-16).
- What would do nothing is allowed all the same (GM5-10, not the recommendation then): a heal at full HP costs its Mana and AP. What can't be done is grey and
  says why in a tooltip (GM5-19).
- Enemies are healed by a fifth (GM5-63). Dispel and Contagion leave the elements' statuses alone (GM5-65). Whoever knows a spell counts Mana (GM5-78).
- Looks in manner A, drawn with ink (GM5-105); sped up, only what lasts is seen (GM5-110); what flies has a rule GM7 may use (GM5-142). Summons are mannequins until
  GM9 (GM5-94, GM5-132). The reactions' sounds are heard from GM7 on, and healing, a summon and a rise get theirs (GM5-113, GM5-119).
- A called weather outlasts who called it, the log tells its end, the header what it does and for how long (GM5-153, GM5-155, GM5-177).
- Shocked and Topple take 2 AP (GM5-156). In a Mana Storm every spell is 30 % stronger and one in twenty fails (GM5-158). Torrential Rain, Electrocute and four
  weak reactions are looked at again with GM7's spells (GM5-170 to GM5-172). Each step that brings a look adds its line to the end-to-end run (GM5-187).

GM6 (`Towns.md`), for the two new windows:

- Goods change every 12 hours, an open window says so (GM6-3, GM6-25, GM6-26). A shop never pays more than one's own cheapest price (GM6-5). A question before a
  favourite is sold (GM6-7, GM6-27). Equal pieces are entries of their own, the chosen one is changed (GM6-10, GM6-19).
- Savings are shown with the total (GM6-20, GM6-52); buttons that are off are faint and say why (GM6-43, GM6-47, GM6-62); texts say Accuracy (GM6-64). The door,
  the coins and a sale have their sounds (GM6-69, GM6-70, GM6-73). Potions outside a battle follow the battle's rules (GM6-13).
- Rooms: pictures of 1920 × 1350 (GM6-112), four families of regions (GM6-111), a scene of its own for day, dusk and night (GM6-164), what glows moves
  (GM6-115). The box "Shop animations" stops what moves in a shop (GM6-165).

From task 3 (R1 to R29, `Docs/Engine-Plan.md` 2579 on): the Institute has a room of its own (R1); its anvil takes staffs and wands, the companions' too (R4, R6); it sells no runes
and buys nothing (R9); Doctor's Orders is forged at the buyer's level (R11).

### The session's decisions (GM7-P1 to P20, 2026-12-25)

Internal: no player, modder or save can notice them, or an earlier decision already fixes what is seen.

- **GM7-P1** The rules of spells, learning, ranks, runes and towers are a library without a screen, in `D/Magic/`, `D/Battles/` and `D/Shops/`. *As GM5 and GM6: tests and
  the balance study call them without a window.*
- **GM7-P2** One record `spell` a spell, one file each, the old game's ids kept, new ids in the same pattern (`shadow-clone-dark-support`). *Enemies' lists, the towns'
  captured stock and imported saves name spells by these ids.*
- **GM7-P3** The files are written by a script that reads the drafts and stays in the repo (`Tools/Spells/`). A test reads the drafts' rule lines a second time, in C#, and
  compares. *A number copied by hand 556 times goes wrong; a script alone would check itself.*
- **GM7-P4** What a spell does is a list of parts of their own (`spell.part`), not a wider `effect.applied`. *Three things most spells need are missing there (an amount from the
  power, a chance, a condition), and items and skills don't need them.*
- **GM7-P5** One function gives all of a spell's numbers for a caster and their ranks. Battle, picker, book, tower, circle and the others' choices ask it. *Two would drift apart.*
- **GM7-P6** Whether a cast is possible is asked before anything is drawn or paid, then all draws come in one fixed order ("A cast, in order"). A chance of 0 or 100 % draws too. *As GM5's.*
- **GM7-P7** The first element of a spell decides its reactions. Gear, races and classes ask the same elements as the hit. *The old game asked a different list in each place (R 14).*
- **GM7-P8** Percentages of "more damage if …" add with the reaction's and are in the hit before resistance. *One place, the same as `Strengthened`. The
  percentage is each target's own, so `StrikeWith` and `OutlookOf` take a function of the target, not one number (A8).*
- **GM7-P9** What a reaction itself spreads, a status's toll and any other loss at the target's own turns, an answer to a blow and what a worn thing casts set off no reaction. *GM5's rule (the comment in
  `Battle.Reactions.cs`, 24); otherwise they never end.* Each strike of a spell that strikes several times reacts (the drafts of Razor Squall and Tornado), and so do Chain Resonance's arcs (its approved sample).
  The other spells' shares and later strikes do too (GM7-23).
- **GM7-P10** "Newest" is the order of laying, which `Fighter.Effects` keeps. *No new field.*
- **GM7-P11** The strikes of a spell at random enemies are drawn one by one, and one may be struck twice. *The plain reading of "random".*
- **GM7-P12** `effect` becomes version 5 once for the whole milestone, `actor.sheet` version 3 once. `battle.effect`, `battle.fighter` and `battle.state` stay at 1 as long as no save holds a
  battle. GM4's B3 puts it into the save, so the order is settled with that session: B3 after GM7's last step that touches them, or one version 2 agreed for all of them. *Fewer upgrades to keep.*
  *Since 2027-01-01 a save holds a battle (GM6-202). Until that is on `main`, a layout of version 1 may still be recorded anew (A11 and A13 did); from then on what GM7 still adds to these records is one version 2 for all of it, the old layouts frozen with their `Upgrade()`.*
- **GM7-P13** Which attributes a spell offers is stored with it, from its draft, and not worked out. *The approved lists follow no rule a check could hold ("magic-content" 13).*
- **GM7-P14** A spell whose mod is gone stays in the hero's file with its ranks and is passed over. *As items are; the file must not be refused.*
- **GM7-P15** What was paid for a spell's ranks is kept as one sum of Silver. *SP13 gives back half of what was paid; discounts differ from rank to rank.*
- **GM7-P16** The Institute's shelves are a record of their own (`shop.institute`, a field of `town.state`), not a made-up settlement. *It has clothing and Doctor's Orders, which a
  settlement's `Corrected` would take away.*
- **GM7-P17** The comparison with the old stock keeps the old list of 388 spells; the game draws the same way from the new one. *The draws are what is compared.*
- **GM7-P18** Looks and sounds are found by name, the particular first: `cast-fire-offensive-high`, `cast-fire-offensive`, `cast-offensive`. *A mod's element then has a look without
  code (GM5's player does it already).*
- **GM7-P19** A Tier 10 scene is drawn in a view of its own over the stage. *The battle's camera measures the plates' places and can't move.*
- **GM7-P20** Numbers of the closed lists are given out here, before the steps begin ("Files that take turns"). *Three workers side by side would take the same ones.*

### Told, not asked

Each is settled by a decision, an approved draft or the old game's own rule. They stand here so that the user can object.

| | In the port | Settled by |
| --- | --- | --- |
| A power's size | to the nearest whole, a half to the even number, shown and struck alike (the old game rounded down; the seven unchanged spells still do) | the approved tables ("magic-content" 9) |
| Numbers in a description | digits, with the caster's ranks in them, wherever a rank can change the number; where none can, the draft's words stay, its number words too (GM7-49) | AUG 3; 10.3 |
| The price in HP of six spells | the last HP is never paid; with too little the spell is off and says why | the rule of class skills |
| Everfrost Spike, Frozen Tomb | Frozen for 2 turns, the only two; "Effect duration" doesn't lengthen it | their drafts, ES |
| "No damage" of Ice Block and Cryostasis | none, Burning and Bleeding included | the draft's words, GM5-6 |
| Fields on the battle (Hallowed Ground, Thorn Dominion and others) | different ones lie side by side; of the same one cast again the longer turns and the greater share hold | GM5-8 |
| "A boss resists half the time" (Turn to Stone, Dark Slumber, Dread Gaze, Frozen Tomb) | a draw of its own after the spell's; "can't be dominated" (Dominate) is never | the drafts; Puppet Strings: GM7-20 |
| "Bleeds twice as fast" (Hemorrhage Halo) | each loss still to come is doubled, the turns stay | Arterial Ruin and Bloodbath: "twice as fast (6 % of its maximum HP a turn) for 3 turns" |
| The old bonus of nine summons (HP +10 to +40 %, damage +10 to +25 %) | falls away, the new growth takes its place | the approved sample: the Stone Giant's 1,745 HP become 1,518 + 2 × [X] (SP31) |
| Zephyr Execution's 2 AP back | at once, up to what a turn starts with; the spell costs 3, so nothing is lost by it | the old rule (Second Chance) |
| Aerial Riposte | answers every attack that misses, not one a turn | its draft |
| Prismatic Bolt's element | picked before the strike, by the resistances the battle shows then; Exposed raises all alike and changes nothing | GM5-5, its draft; equal ones: GM7-21 |
| "Fire damage" against "Fire spells" | the first counts weapons, charges and statuses of that element too, the second only spells | the drafts' words, GM5-6 |
| A summon at its limit | asked before paying: "Summon already active"; the count is the side's, whoever called | the old rule (R 26) |
| A summon whose caller falls | stays | the old rule |
| A spell learned early (up to 10 levels) | can be cast at once; its row says nothing of it | the old rule |
| Removing runes | all of a piece at once, with a question; three times their price | the old rule |
| A favourite rune | is fitted without a question: fitting isn't losing it | the old rule |
| At 0 HP | the Magic Tower is open, the Institute closed | the old rules |
| Augmentation's place | a tab of its own after Spells, at the tower and the Institute | AUG 3, "beside its others" |
| The circles' movement | stops with "Shop animations" off and with the system's "Reduce motion" | GM6-165 |
| A Tier 10 scene | plays whoever casts; none with "Combat animations" off or sped up; with the system's "Reduce motion" one still moment | the setting's words, GM5-110, the old card |
| The bar's "Spells 2–3 AP" | "2–5 AP" | the drafts |
| Golden Apex's "choice", Starlit Sweep and Unbound Zenith | not ported: no item has it | dead code (R 25) |

## Open questions

GM7-1 to GM7-114 are answered ("Decisions", the last on 2027-01-01). What a step finds is asked then and added here. Four are open, found as the steps were joined on 2027-01-01 and not asked yet (the first answer is the recommendation):

- **GM7-115, a charge on a weapon whose blow Aegis of Faith turns aside:** it stays for the next blow that hits (as built) · it is used up and adds nothing · what it adds strikes all the same.
- **GM7-116, is a blow that Aegis of Faith turns aside answered (Burning Cloak)?** Yes, it has struck (as built) · no · as a miss is.
- **GM7-117, Prism Aegis's icons:** one icon with the spell's name for all of it, as GM7-105 (the recommendation, **not built**) · one for each of its effects (as built).
- **GM7-118, Hallowed Ground and the caster's own Undead** (an Undead Thrall they called): it takes no damage, only enemies do (as built) · it does too.

## What exists (checked against the code, 2026-12-25)

### The old game

`Survey/magic-rules.md` and `Survey/magic-towers.md` have it in full: `app.js` 2218 to 2812 (a spell's numbers, the spell book), `combat.js` 4041 to 4422 (casting, effects), 2896 to 2956
(summons), 4058 to 4068 (weather), `magic-tower.js` (473 lines), `tier10-cinematics.js` (90), 388 records in `objects/spells.json` with 36 kinds of effect. The bosses' own magic is in neither (GM13, GM14).

### Faults of the old game, and what the port does

"Run" and "read" as in the surveys. The last column names the step that mends it, or the decision.

**The rules (R)**

| | What happens | In the port | By |
| --- | --- | --- | --- |
| R 1 | a spell at everybody forgets its elements when it asks whether it misses (run) | asked for each target with the spell's own elements | A8 |
| R 2, 3 | what a miss stops depends on whether one or all are struck (run) | one rule | GM7-4, B1 |
| R 4 | Use outside a battle takes Mana for nothing (run) | only what does something has a Use | GM7-14, B4 |
| R 5 | Control Weather from the book is always Torrential Rain (run) | the weather is always chosen | A21, B4 |
| R 6, 7 | Pure Spells pays back, and the Impshield gives, Mana that nobody paid (run) | both count the Mana really paid | A15, A22 |
| R 8 | an instant death fells a boss, and gives no credit (run) | never on bosses (SP46); a fall like any other (GM5-7) | A12 |
| R 9 | "ignores 30 to 80 % of Armor" on seven spells does nothing (run) | gone: Arcane Lance passes 40 points of resistance, Piercing Blood 30, the other five do something else | A9 |
| R 10 | a second strike hits the fallen (run) | never the fallen (GM5-7); where it goes instead: asked | GM7-5, B1 |
| R 11 | a spell's power leaves out allies' and auras' bonuses (run) | the attributes the battle shows (GM5-5) | A7 |
| R 12 | a refused cast has drawn already and says so (run) | refusals come first (GM7-P6) | A8 |
| R 13, 30 | effects land on whom the spell has killed; a caster felled by a reflection heals up again (run) | nothing happens to or through the fallen (GM5-7) | A8 |
| R 14 | a Cultist's summon costs as Dark but gets its own element's power (run) | one list of elements for all (GM7-P7) | A7 |
| R 15 | the picker greys out by another cost than the cast's (GM5) | one function for both (GM7-P5) | A7, C3 |
| R 16 | a short stun ends a long one (GM5) | done (GM5-8) | – |
| R 17, 18 | damage without a recipient hits the caster; one wrong effect makes a spell uncastable, silently (run) | the record's checks refuse both, the mod check says so | A3 |
| R 19 | a copied spell at one enemy can't miss (run) | it asks as every cast | A22 |
| R 20 | Field Notes makes items of bosses' spells that nobody can use (run) | such spells aren't offered | GM8 |
| R 21 | Undead creatures know spells and never cast (run) | asked | GM7-11, B3 |
| R 22 | a guard that ends at the first spell is told as lasting 10 turns (read) | the words say both | A11 |
| R 23 | Stormburst, Sunflare and Mute Sigil don't say what they did (run) | every hit has its line | A22 |
| R 24 | a called weather never ends in the battle's record (read) | done (GM5-153) | – |
| R 25 | dead code (run) | not ported, but a flat power bonus, which the classes need | A7 |
| R 26 | a summon's limit counts the side, not the caller (read) | kept | A14 |
| R 27 | the Storm Reliquary's early Tier 10 (read) | | GM13 |
| R 28 | a repeated spell's bonus adds to itself (run) | asked | GM7-6, B1 |
| R 29 | a second demon never comes at a limit of 1 (run) | a rule that calls one more raises the limit too | A20 |

**The windows (W)**

| | What happens | In the port | By |
| --- | --- | --- | --- |
| W 1 | Escape stops working after a purchase (run) | can't happen in `ShopFrame` | C5 |
| W 2, 23 | new goods with every load; the Institute's never checked again (run) | goods stay for their 12 hours, in `town.state` | A19; in the save since 2027-01-01 |
| W 3 | one rune fits both hands' equal weapons (run) | the chosen copy only (GM6-10, GM6-19) | A18 |
| W 4 | bought at the Institute, sold dearer elsewhere (run) | GM6-5; the rule knows the 15 % already | A19 |
| W 5 | see R 4 | | B4 |
| W 6 | the Tier 10 scenes are never seen in the default view (run) | GM7-2 | D5 |
| W 7, 8 | two prices for one thing at the Institute (run) | one price, the one paid, everywhere (T 8 of the shops) | C5, C6, C8 |
| W 9, 10 | the Institute's texts are the Tower's; its clothing doesn't say when it changes (run) | texts of its own; every shelf counts down | C8 |
| W 11 | a favourite rune is fitted without a question (run) | kept; its star goes with it; selling one or all asks in every shop's words (GM6-27, GM7-26) | C5, C6 |
| W 12 | a rune placed in the circle can be sold underneath it (run) | it counts as used, as in the cauldron (A 17 of the towns) | C6 |
| W 13 | fixed runes aren't shown, and nothing says why a rune isn't offered (run) | they stand on the ring, marked fixed; runes that can't go are there, faint, with the reason | C6 |
| W 14 | a rune placed in the second slot moves to the first when fitted (read) | they are placed in order from the first | C6 |
| W 15 | in a small window the circle covers its own button (run) | the panel scrolls, the button stays in reach | C6 |
| W 16, 22 | names and element colours that can't be read on their ground (pictured) | inks that can (GM1's palette) | C2, C5, C6 |
| W 17 | goods change under an open window without a word (run) | GM6-25 | C5 |
| W 18 | 0 HP: the Tower open, the Institute closed | kept, the button says why | C5, C8 |
| W 19 | companions' spells: "[X]" unfilled, no word on learning, none at the Institute (run) | the same functions as the hero's | GM11 |
| W 20, 21 | the book's details are old after a level; AP, chance, turns and targets are missing (run) | drawn anew with every change; all of it is there | C2 |
| W 24 | the room is always by day (read) | GM6-164 | D8 |
| W 25 | all targets' numbers at the first hit; a Tier 9 blessing looks like a Tier 1 one (read) | each at its own hit; varied by tier (GM7-1) | C4, D2 |
| W 26 | small words: "all 1 runes", one sign for all spells, a button without a tooltip (read) | mended | C5, C6 |

### The port

- **A spell's hit is whole** since GM5: resistance, what target and striker add, weather, barriers, traps, answers, statuses, reactions (`StrikeWith`, `HelpWith`, `OutlookOf`; `Battles/Battle.Reactions.cs`).
  Nobody calls it but tests and `Tools/BattleStudy/Spell.cs`, the smallest cast there is and the best thing to read first.
- **Kept for spells and read by nobody:** the race's and artifacts' spell numbers, `SpellCostPercent`, `SpellPowerPercent`, `SpellsMissPercent`, Echo Bell, the Forked Rod, Impshield, Lament, Staff of the
  Guild, Transformer, the Siren's and Harpy's traits. No function adds up a worn weapon's or garment's percentages.
- **Of the 116 kinds of effect the 549 spells use, 21 are there, 48 in part, 47 not** ("magic-content" 6). Most used among the missing: more damage if … (42 spells), a summon's growth (34), a charge on the
  weapon (16), ending named statuses (15), while a summon stands (11), fewer AP (8, there but without a chance).
- **Creatures can be summoned** (`Battle.Falls.cs`), but `BattleRules.Creatures` is empty, and `Battle.Summon` says no to one it doesn't know. The others choose by trying the real rules, so spells need a list,
  not a description; Mana, Meditate, newcomers and weather have no worth yet.
- **The sheet** (`actor.sheet` v2) has no spells; the spell book is a disabled button; the battle's picker says "No spells learned yet."
- **Towers:** the Tower's stock is drawn already, but from an empty list; runes have records and prices, no rules of fitting; the Institute's anvil works in the rules, the Institute has no shelves and no window.
- **The engine** plays sequences (`Docs/Scene.md`), but nothing in the game does yet: GM7's scenes are the first.
- The survey of the content left the drafts' numbers parsed, 556 spells with their effects, in its scratch folder. That isn't in the repo and goes with the session: A4 takes the scripts over.

### Where papers disagree, and what holds

| | Says | Holds |
| --- | --- | --- |
| `Game-Plan.md` 1908 to 1919, 3052 to 3054, 3088 | GM7-1 to GM7-3 are open | answered on 2026-12-25 (entered there since) |
| `Game-Plan.md` 1857 | 38 kinds of old effect | 36 |
| `Game-Plan.md`, "What the player gets" | "Use outside battle for healing", as if old | it never healed anybody (R 4): GM7-14 |
| `Game-Plan.md` 1888, 1889 | nine old summon creatures; effects are "particle records" | 31 creatures; drawn looks since GM5-105 |
| `Game-Plan.md` 1896 | captures go into `game-capture.js` | `town-capture.js` is the pattern, `Tests/Statventure.Tests/Reference/` |
| `Batch-05-Wind.md`, Control Weather's rule line | five weathers, "kept as it is" | the note under it, WX4, WX6, WX10; only AP and Mana stand |
| AUG 6 | Fire Bolt costs 600 | 650, as the sample and the old game |
| SP25, AUG 3, GM7-1 | the third kind is "defensive", "other Support", "support" | the same three kinds; the record says damage, support, summon |
| SP13, "at any Magic Tower" | where a spell is reset | AUG 3 is later: in every Augmentation menu |
| Puppet Strings | its rule names "bosses and unique enemies", its description only bosses; "resist" may mean never or half the time | GM7-20; the description then says it |
| `Combat.md` 1640 | a foe behind its summon "isn't in the rules yet" | it is (`IsHidden`, step A8); only the words "Protected by summon" are missing |
| `Combat.md` 1999 | the Impshield waits for GM9 | its rule is GM7's; who wears one comes with GM9 |

## The boundary

| | GM7 | Later |
| --- | --- | --- |
| Spells | all 556; learning, unlearning, ranks for the hero | weaving, rituals, the class's choice of spells, scrolls from Field Notes: GM8 |
| Classes | the kinds of effect a cast reads or sets off (27 old ones) | the classes themselves: GM8 |
| Enemies | two casters in Dev Mode's combat test; the others' choices with spells | enemies' lists and ranks, their models: GM9; bosses' own magic, the Church's 10 and 40 %: GM13, GM14 |
| Summons | their rules, with made-up creatures; the 34 spells' records (GM7-10) | the creatures' files, the spells in play, models, faces, sizes, loot: GM9 |
| Weather | Control Weather in battle; its rule on the map | the kinds are records since GM4's B10 (`world.weather`), without their numbers in battle (nobody's step yet: `Combat.md`, step A7's seams); clock and map (GM4's C1, D1); rain on the stage: GM10 |
| Towers | Tower and Institute, opened in Dev Mode's made-up city | their buttons on the map (GM4's D1, its new regions); the Storm Reliquary: GM13 |
| Companions | every rule takes any sheet; the second list of the circle is there, empty | learning, casting, their runes at the circle: GM11 |
| Save | known spells and ranks on the hero; shelves in `town.state` | the battle, the shelves and the map's weather in the file: GM4's B3 |
| Numbers | the balance study with real spells | the whole game's balance: GM17 |

## How the parts fit together

### The records

- **`spell`** (new, kind "Spell", `Assets/Data/data/spells/<id>.json`, 556 files; `D/Magic/Spell.cs`): name, element, tier, order; `kind` (damage, support, summon); `target` (nobody, an enemy, an ally with or
  without the caster, a fallen ally, an enemy or an ally); Action Points, Mana, price in Silver, a price in HP; `power` in the shape of `effect.skill-power`, or none; `parts`; the weakening a Dragonbreath names;
  the attributes it offers; the description with places (`{power}`, `{chance}`, `{turns}`); casters, if not everybody; whether a tower teaches it and the catalogue shows it; the four variants of a season's spell.
- **`spell.part`** (new, a union as `effect`): what happens, in order. Each part has `to` (whom), and may have `when` (a condition) and `chance`; an amount is a number or a share of the power.
  `spell.damage`, `spell.heal`, `spell.barrier`, `spell.status`, `spell.summon`, `spell.lasting` (an `effect.applied` inside, for all that is only a number of a fighter for some turns), and one small part each for what
  is wholly new. "magic-content" 8 has the fields and an example; the 116 kinds of its section 6 are the list to cover.
- **Checks** refuse: an unknown status or element; a chance of 0 or over 100; a part that lasts without turns; damage without `to`; a share of the power without a power; a place in the text that no part fills. An
  unknown creature is refused from B3 on; until then a test holds the list of the 33 that are missing. `casters` names enemies (Vulcanic Ram, Tankina, Gorthok, Juila, Nygheir, Zik Lun, the Apostle) that come with
  GM9 and GM13: an unknown one there is no error, the spell only has nobody to cast it.
- **`creature`** (new, small, `Assets/Data/data/creatures/`; its files come with GM9, GM7-10; until then only the tests have some): name, level, race, attributes, gear, size, spells known, "casts though Undead", and what `FighterTraits` holds beside the sheet: own Armor
  (Elder Treant 25, Undead Hulk and Pale Monarch 18), resistances, HP in percent (worked out so that the old HP come out without the old classes: GM7-25), natural weapon, element of its attacks. GM9 takes it
  over.
- **`SpellCatalogue`** reads them as `BattleElements` does: `Load` stops at an error, `Read` leaves only the bad entry out.

### One function for a spell's numbers

`SpellNumbers.Of(spell, caster, ranks)` (`D/Magic/`) gives power, Mana, AP, and each part's chance, turns, share and amount. The caster is a sheet with its gear, race and artifacts (book, tower, circle),
or a fighter with what the battle adds (picker, cast, the others' choices).

1. **Power** = (base + first attribute × its share + second × its share + flat) × (1 + sum of percentages), × (1 + 6 % a rank), × what the battle adds (potions, spells, class charges). Rounded once, at
   the end: to the nearest, a half to the even number. 28 of the 904 approved values lie exactly half-way, and rounding halves up would miss 14 of them. The seven unchanged spells round down, as the old game.
2. **Mana** = ⌊(cost − flat) × (1 − sum of percentages) × the class's factor × (1 − 5 % a rank)⌋, then what the battle adds, never below 0. **AP**: the spell's, what classes change, at least 1.
3. **Ranks** also raise chance (+20 % of it), amount (+10 %), turns (+1), penetration (10 points), and a summon's HP, damage and Speed (+10 % each).
4. `SpellText` fills a description's places from the same numbers, so book, tower, circle and picker can't differ.

The order in which old modifiers round is held to the old game by A1's module; where a rank or a new percentage joins, the order above holds.

### A cast, in order

`Battle.WhyNotCast(spell, target, second, weather)` and `Battle.Cast(…)` in `D/Battles/Battle.Casting.cs`; one `Happened`. "Each time" below: a spell may be cast more than once at one price (Recursion, GM8's skills).

| | Step | Draws |
| --- | --- | --- |
| 1 | May it happen? The turn, a class's or an Undead's ban, known, its casters, the target, a body, the creature (there, under its limit), AP, Mana, HP | none |
| 2 | Whom does it strike? Taunts, guards, whoever steps in, a rod that draws lightning | as for a blow, for each target |
| 3 | `SpellCast` is told: spell, target, what is paid | none |
| 4 | AP and HP are paid; if the Mana cost is above 0, the Echo Bells one after another until one rings; else the Mana | one for each bell asked |
| 5 | A class that interrupts (GM8's; the seam is A22) | one if somebody can |
| 6 | Impshield, once for the whole cast: each one it would strike who wears one may drink it, and is passed over every time | one for each wearer |
| 7 | Each time: who else is passed over, for all targets before the first part: swallowed, turned back, caught by an image, missed. Prismatic Bolt's element is picked here, by its target | one each where it is asked |
| 8 | Each time: the parts in the record's order, each over all its recipients before the next begins | one where a part has a chance |
| 9 | Inside a hit: one `StrikeWith` with all its targets (it looks at what each bears before the first is struck): reactions, hit, what they do, statuses | one a status |
| 10 | Lament's second target: steps 6 to 9 for it alone; then the Forked Rod | their own |
| 11 | What stays: the streak, charges used, counts for classes, "a spell was cast" | none |

- The fallen are passed over in every step (GM5-7). A caster who falls on the way does nothing more.
- **A hit and its statuses go together.** A `spell.damage` or `spell.heal` takes the `spell.status` parts for the same recipients with it, in one `SpellTouch`: a reaction makes a status certain or feeds it, and
  Burning is a share of the hit. Only a status without a hit is a call of its own. `spell.lasting` parts come after, in their order.
- **"More damage if"** (42 spells) is asked for each target: `StrikeWith` and `OutlookOf` take a function that gives a target's percentage, added where `Strengthened` adds the reactions'.
- A new `CauseKind.Spell`, and events for the cast, a miss, a spell stopped (by what), a body used up, a field that begins and ends. What GM5 has keeps its events; a step that needs one more brings it with its
  sentence (C4).
- What has to be remembered (streak, the next spell's bonus, a field, whose summon) is in `battle.fighter` or `battle.state`, so a saved battle goes on alike.

### Effects

- **At an existing place:** more or repeated damage, penetration, barriers passed, drains, Mana stolen or burnt, named statuses ended, lengthened or renewed (`Battle.SpellHits.cs`, `Battle.SpellHelp.cs`).
- **New lasting effects** (`BattleEffect.Magic.cs`), each with one place that asks it: a charge on the weapon, the next spell, a guard for one spell, one debuff or one great hit, damage shared, tied to a barrier.
- **Numbers of a fighter, turns and AP, who may act on whom:** 97 spells change an attribute or a defence, which is there; what is missing beside it (element damage of every kind, damage against one alone,
  maximum HP for some turns, no fleeing, no spells, not to be chosen, AP back) is a step of its own (A24, `Battle.SpellEffects.cs`).
- **Rules of their own:** defeat by chance or below a share, rising again, bodies used up (`Battle.SpellFalls.cs`); fields, which belong to the battle and count their caster's turns by the same function as a
  called weather (`Battle.Fields.cs`; whose turns count once the caster has fallen is GM5-192: as built, the first of their side who still stands); somebody who fights for you, a bear, a clone
  (`Battle.Shapes.cs`).
- **Changed sides** (Dominate, Puppet Strings). `Fighter.Side` never changes: 54 places ask it, and the battle's end, the pay and the kills must go on counting the enemy as one. A lasting effect `Turned` is asked
  in three places instead: `FoesOf` (its own side's others are its foes; all others see it as before, so its hold can be broken by a hit), `Mind.Leads` (a turned hero acts by itself for those turns) and one new
  question `Hostile(by, target)`, which takes the place of the comparisons of `Side` where a hit is made (damage, traps, guards, answers). Whom a turned one fells is its caster's kill (GM5-7).
- **Summons** (`Battle.Summons.cs`): HP + 200 % and every hit + 25 % of the power of that cast, then Vitality, Might and Speed; its hits' statuses; what holds while it stands, what happens as it falls; armed with
  gear of its level as the old game does; the Staff of the Guild on top.
- **The others' choices** need no description of a spell: they try it. New are the list, the worth of one's Mana, of a newcomer, of a weather, and Meditate (`Battles/Mind/`).

### Learning, ranks and the towers

- **`actor.sheet` v3** gets `Spells`: each an id, ranks by attribute, and the Silver paid for them; room for GM8's weavings is a later field. `V2` is frozen beside it. It comes early (A23), since `WhyNotCast`
  asks whether a spell is known and `SpellNumbers` takes its ranks.
- **`SpellLearning`** (`D/Magic/`): may this one learn it (level, known), the price with its discounts, learning, unlearning with half the ranks' money. **`Augmentation`**: which attributes, what the next
  rank adds and costs, why not, buying, resetting.
- **`RuneRules`** (`D/Forge/ForgeRules.Runes.cs`) says what goes beside what; `RuneTrade` (`D/Shops/`) buys, sells, fits and takes out, always naming the copy.
- **`MagicShops`** (`D/Shops/`): the Tower's and the Institute's prices; `shop.institute` for its shelves. The Tower's stay in `shop.settlement`.

### The windows

- **`SpellbookScreen`** (`P/Screens/Spellbook/`) as `InventoryScreen`: list, filters, details, Use, Unlearn; Dev Mode's "+" lists every spell as the item catalogue does.
- **The battle's picker** gets a file of its own (`P/Screens/Battle/SpellPicker.cs`): rows with AP, Mana, the expected damage from the real rules, the reason why not; a list of the 23 weathers; a choice among the
  fallen; Lament's second target.
- **`MagicTowerScreen`** (`P/Screens/Shops/`) in `ShopFrame`: Staffs & Wands, Spells, Augmentation, Runes, Rune Fitting, Sell Runes. At the Institute: Staffs & Wands, Spells, Augmentation, Rune Fitting, Robes &
  Clothing, Reforge. `RunePanel` and `AugmentPanel` are panels of their own, as `CauldronPanel` is.
- **`AugmentPanel`**: the empty circle, the two lists, then the element's lit circle with the kind's sign and one to six spots. A spot shows its ranks, what the next adds ("Power 84 → 89"), its price, its button;
  "4 of 10 ranks" always; Reset asks and names the sum.

### Looks, sounds and scenes

- **Looks** are `battle.stage-effect` files and drawings from a script of their own (`Tools/Models/stage-drawings/spells.py`): for each element a cast, what flies or falls, and an arrival, for each kind;
  `-high` for upper tiers, `-many` where all are struck. In code: a beat `Cast` in `BattleBeats`, its frame in `BeatTimes`, names in `StageEffects.Spells.cs`.
- **Sounds** are patches: `cast-<element>-<kind>`, `impact-<element>-<kind>`; the tier changes pitch and strength of the same patch.
- **Scenes** are `scene.sequence` files, one a Tier 10 spell, not blocking, not skippable, with one still moment for reduced motion. `P/Screens/Battle/SpellScenes.cs` loads
  a scene as a battle begins in which somebody knows the spell, plays it in a `surface` over the stage, and stops it with the battle or the setting.

### Saves

| What | Where | When |
| --- | --- | --- |
| known spells, ranks, money paid | `actor.sheet` v3, in `save.game` | A23 |
| the battle's new effects, fields, streaks | `battle.effect`, `battle.fighter`, `battle.state`, all still version 1 (GM7-P12) | as each step brings them; in the save since 2027-01-01 |
| the Institute's shelves | `shop.institute` in `town.state` | A19; in the save since 2027-01-01 |
| Control Weather's cast on the map | a nullable field of `world.state` (`World.md` 671) | with GM4's B3 and D1 |

## How it is checked

- **The numbers against the old game:** A1's module, over the 388 old records, races, artifacts and gear, where the rework keeps the formula. **Against the drafts:** 904 powers of the approved tables,
  every rule line read by a test.
- **Casting against the old game:** whole scenes with scripted draws, refusals too; the seven unchanged spells exactly, field by field, and in battle as far as GM7 goes (Stonecrust's
  wound and Call the Storm's surge are their bosses': GM13). Where a decision changes a rule, the test names it and
  has the old answer beside it.
- **New effects** by hand, from the draft's sentence: hero on enemy and enemy on hero, a target who can't have it, one who falls in the middle, both ways of a chance.
- **All 549 spells played** (B5): each cast once by a hero and once by an enemy in a small battle; nothing throws, every part did something or said why not, and the battle saved and read again goes on alike.
- **Texts:** every number of a record is in its description, with no ranks and with all.
- **Runes, shelves, prices** against A2's modules; **the windows** against captures of the old tower, Institute and book (C1); without a reference, Augmentation, the rooms, looks, scenes and sounds: the
  user's eye and ear.
- **The program end to end:** a line for each new look (GM5-187); learn, fit, augment, save, close, open again.
- As always, every rule is broken once (`Tools/Scripts/mutate.py`), and a test that doesn't notice is made stricter.

## Steps

Every step ends with its tests, the whole suite, the docs, and shown able to fail. One worker takes one step. **S**: one place in the code with its tests. **M**: several files of one part with their tests; nothing is
larger, what would be is cut in two. "Here" is this cloud session; "Blender" a new cloud session, whose set-up installs it; "PC" the user's. At most three work at once.

### Wave A: the rules and the data (no other milestone needed)

No step waits for an answer any more (GM7-23 for A9 and GM7-24 for A11 came on 2026-12-26). What a new question touches is left out by name, not built on a guess.

| Step | What | Size | Needs | Where |
| --- | --- | --- | --- | --- |
| A0 | the four surveys, this design | M | | done |
| A1 | the old game's results: a spell's numbers; casting | M | | done 2026-12-26 |
| A2 | the old game's results: runes; Tower and Institute | M | | done 2026-12-26 |
| A3 | the `spell` record, its parts, the reader, the seven unchanged spells | M | | done 2026-12-26 |
| A4 | the script that reads the drafts; the 549 spells' heads, without their parts | M | A3 | done 2026-12-26 |
| A5 | parts and descriptions: Basic, Fire, Water (done 2026-12-26); then Earth, Wind, Lightning (done 2026-12-27) | M each | A4 | done |
| A6 | parts and descriptions: Ice (done 2027-01-01), Holy (written, **unfinished**), Dark; then Nature, Death, Blood | M each | A4 | here: `Docs/Status-2027-01-01.md` |
| A7 | a spell's numbers and its text | M | A1, A3, A4 | done 2026-12-26 |
| A8 | casting: asking, paying, targets, the hit, the events | M | A3, A7, A23 | done 2026-12-27 |
| A9 | effects 1: more damage, drains, healing, barriers, statuses ended, lengthened, renewed; what is taken or stolen; Vulcanic Charge | M | A8; GM7-23 for a part | done 2026-12-27 |
| A10 | effects 2: charges on the weapon, the next spell, answers to a blow or a miss | M | A8 | done 2026-12-27 |
| A11 | effects 3: guards and wards | M | A8; GM7-24 for two spells | done 2027-01-01 |
| A12 | effects 4: falling and rising: defeats, revival, bodies, what a death brings | M | A9 | here |
| A13 | effects 5: fields, sleep and stone, what holds itself still (built, **unfinished**); changed sides, the bear, the clone (not begun) | M | A9 | here: `Docs/Status-2027-01-01.md` |
| A14 | summons: growth, limits, their hits, while they stand, as they fall; the Staff of the Guild | M | A8 | done 2027-01-01 |
| A15 | what is worn and waits for a cast: masterworks, artifacts, races, casters' percentages | M | A8 | here |
| A16 | the others' choices with spells, and their time | M | A9, A14, A21, A24 | here |
| A17 | learning, unlearning; Augmentation's rules | M | A7, A23 | done 2026-12-27 |
| A18 | the runes' rules: what fits, fitting, taking out, buying, selling | M | A2 | done 2026-12-26 |
| A19 | the Tower's and the Institute's goods and prices | M | A2, A17 | done 2026-12-27 |
| A20 | the 16 class kinds that change a cast: cost, power, elements, AP, the next spell, how many summons | M | A8, A14 | here |
| A21 | Control Weather in a battle, with the tests' 23 kinds | S | A8 | here |
| A22 | the 11 class kinds a cast sets off: repeated, copied, interrupted, paid back, points; "a spell was cast" as a trigger | M | A9, A20 | here |
| A23 | the known spells on the sheet, with ranks and money paid | S | A3 | done 2026-12-26 |
| A24 | effects 6: numbers of a fighter for some turns, turns and Action Points, who may act on whom | M | A8 | done 2026-12-27 |

- **A1.** `Tools/OldGameOracle/modules/magic-numbers.cjs` and `magic-casting.cjs`, over `shared/battle/kit.cjs`: power, Mana, AP and elements of the 388 old spells on heroes with races, artifacts and
  gear; every old kind of effect cast by a hero and by an enemy with scripted draws, refusals, misses, streaks, summons, Lament, the fork, Echo Bell, the Impshield; the seven unchanged spells whole.
  *Checked:* two runs, the second backwards, give the same bytes; faults R 1 to R 30 are findable by the case's name.
- **A2.** `magic-runes.cjs` (which rune beside which, on weapons, armour, masterworks; the new id, name and price; the exact copy) and `magic-tower.cjs` (visits: goods, prices, learning, runes bought and
  sold, both places). *Checked:* as A1.
- **A3.** `D/Magic/Spell.cs`, `SpellPart.cs` and its families, `SpellCatalogue.cs`; the seven files; every list that names kinds and folders ("magic-port" 10 has the ten). Two lists in the tests, so nothing is
  forgotten: the part kinds no rule knows yet, each with its step; the creatures that are missing, 33 with those of War Horn and Imp Retinue, which B3 empties. *Checked:* the seven against the old records field
  by field; each check of the record by a spell that breaks it; form and layout fixtures.
- **A4.** `Tools/Spells/` (Python): the drafts' rule lines into name, element, tier, kind, AP, Mana, price, power, offered attributes, order, ids; `Tools/Scripts/make-spells.sh`. It stops at a line with a
  number it didn't use. *Checked:* a C# test reads the 24 drafts itself and compares all 549; the 904 powers by the formula alone (halves to the even number).
- **A5, A6.** A table of parts per element (`Tools/Spells/parts/<element>.py`) beside the lines a pattern covers; the approved descriptions with places for their numbers. What the answers settle (GM7-7 to GM7-9, GM7-20 to
  GM7-22) is written as answered, each row by its number; the rows of GM7-23 and GM7-24 (answered since) and the summons' rows of tables N and L stand marked in the table. *Checked:* every number of a rule line is in the record and in the text; status, chance and turns against the survey's 318.
- **A7.** `D/Magic/SpellNumbers.cs`, `SpellCaster.cs`, `SpellText.cs`; the worn weapon's and garment's percentages. *Checked:* A1's numbers; the 904 powers through the
  whole function, over A4's files; each rank's worth from AUG's table.
- **A8.** `Battle.Casting.cs`, `Battle.SpellTargets.cs`; events, `CauseKind.Spell`, refusals with their sentences; recipients the drafts need (random enemies, the others, the most wounded, a fallen ally);
  repeated strikes on one who stands; a miss by the old rule for one target; percentages for each target in `StrikeWith` and `OutlookOf`; Wheel of the Year (a boss's season, else its first variant). A summon
  spell whose creature isn't there is refused with a reason. *Checked:* A1's scenes draw by draw as far as their rules are there, the others by name in a list that A9, A14, A15, A20 and A22 empty; a refused cast
  changes and draws nothing.
- **A9.** `Battle.SpellHits.cs`, `Battle.SpellHelp.cs`: about 35 kinds of "magic-content" A, B, E and G; Vulcanic Charge, a weapon attack on every enemy with 50 % more as Fire. *Checked:* by hand from each
  draft's sentence, and A1's for life-steal, heals and cures.
- **A10.** `Battle.SpellCharges.cs`, its kinds in `BattleEffect.Magic.cs`: the 16 weapon charges with their statuses and drains, the five of the next spell, retaliation by an amount, Aerial Riposte.
  *Checked:* as A9; a charge is used by a hit and kept by a miss, as the old `next-melee-attack`.
- **A11.** `Battle.SpellGuards.cs`: one spell halved, swallowed or turned back, one debuff, one great hit, "can't fall below 1", images, the rod, shared and moved damage, Speed that can't be lowered, what
  ends with a barrier. *Checked:* as A9; no two guards call each other without an end.
- **A12.** `Battle.SpellFalls.cs`: chances of defeat, below a share, doubled chances and the ward; bosses never; a chosen fallen ally; bodies; what happens as a target dies. *Checked:* GM5-7's scenes with
  every new way to fall.
- **A13.** `Battle.Fields.cs`, `Battle.Shapes.cs`: five fields and the two made of effects; Dominate and Puppet Strings ("Changed sides" above: `Turned`, `Hostile`, in `Fighter.cs`, `Battle.cs`, `Mind.cs`);
  sleep, stone, tomb; the bear, and its end as an action of 0 AP on one's own turn (`EndShape`, with a `WhyNot`); Shadow Clone. *Checked:* as A9; a field ends with its turns though its caster has fallen
  (GM5-192); the last enemy standing is dominated and the battle goes on; the bear ended early casts in the same turn; a battle saved in each of them goes on alike.
- **A14.** `Battle.Summons.cs`, `Mind` untouched: with creatures made up in the tests; the Staff of the Guild's bonus on top. *Checked:* HP and hits by hand for ranks 0 and 5; the limits: one at a time, the
  Juvenile Wolf and Raise Dead two, Danse Macabre four; A1's summons where no growth is; a hundred fighters.
- **A15.** `Battle.WornMagic.cs`: Echo Bell, Forked Rod, Impshield, Lament (never the same target twice), Transformer, Siren, Harpy, and the rest of "magic-port" 1.4. *Checked:* A1's
  scenes; `checkLament`'s twenty points.
- **A16.** `Battles/Mind/`: the spell list, Mana's worth (GM5-78), Meditate, a newcomer's worth, weather, healers first. *Checked:* `RankingTests`' 401 situations with their spells; asking changes
  nothing; one choice measured with six casters a side, before anything is built on it.
- **A17.** `D/Magic/SpellLearning.cs`, `Augmentation.cs`. *Checked:* AUG 6's price table whole, both limits, a reset after two different discounts.
- **A18.** `D/Forge/ForgeRules.Runes.cs`, `D/Shops/RuneTrade.cs`. *Checked:* A2's; the chosen copy of two alike; fixed runes; a rune's price never above GM6-5's.
- **A19.** `D/Shops/MagicShops.cs`, `ShopGoods.Of` with the spells, `shop.institute`. *Checked:* A2's visits; the old stock with the old list of spells (GM7-P17); Doctor's Orders forged at the buyer's
  level as it is bought.
- **A20, A22.** `Battle.ClassSpells.cs`, `Battle.ClassCasts.cs` and their kinds in `Effects/`. *Checked:* `OldClassesTests` plays the scenes it now leaves out; `OldClasses.Later` loses first 16, then 11 of its 27.
- **A21.** `Battle.Cast` with a weather; its log lines are there. *Checked:* `BattleWeatherTests` with a real cast, for each of the 23.
- **A23.** `actor.sheet` v3, `D/Magic/KnownSpell.cs`: id, ranks by attribute, Silver paid; how ranks above the limit and a spell whose mod is gone are read. *Checked:* a v2 file opened; form and layout fixtures;
  a spell whose mod is gone stays in the file and is passed over; ranks above the limit are held to it.
- **A24.** `Battle.SpellEffects.cs`, its kinds in `BattleEffect.Magic.cs`: what "magic-content" C and D have beside A9 to A13. Damage of an element of every kind, not from spells alone, and "all but Basic";
  damage against the caster alone or for the next blow alone; maximum HP for some turns; a miss for ranged attacks or against one bearer; Speed losses ended; no fleeing; no spells by a chance; not to be chosen
  for a turn; AP back at once; AP lost and the turn meter pushed by a chance or under a condition. *Checked:* as A9; HP above a maximum that falls back, which the two drafts leave open, are treated as today when
  a lowered Vitality lowers it.

**At once, three beside each other:** (1) A1, then A7, A8, A9, A12, A13; (2) A3, A23, A4, A5, A6; (3) A2, A18, C1, D4, then A17 and A19 once A7 is in. A7 waits for A4, which is lane 2's third. Once A8 is in,
A10, A11, A14 and A24 can run beside A9, each mostly in files of its own; what they share stands in "Files that take turns". A21, A15, A20, A22 and B1 all change `Battle.Casting.cs` and come one after another, in this
order; A16 once A9, A14, A21 and A24 are in. **The longest chain:** A3 → A4 → A7 → A8 → A9 → A16 → C4 → D1 → D2 → E2.

### Wave B: the rules that waited for an answer

| Step | What | Size | Needs | Where |
| --- | --- | --- | --- | --- |
| B1 | misses, strikes left, doubled help, the Mana Storm's failures | S | A9, A10 | here |
| B2 | the spells of tables N and L that aren't summons, the eight that take AP, those of GM7-20 to 24: every row held by hand | S | A5, A6, A9 to A13, A24; GM7-23, 24 | here |
| B3 | the creatures' files, the 34 summon spells with them, War Horn and Imp Retinue; the summons' rows of tables N and L; Undead who cast | M | A14, A23; GM7-11, 25 | **GM9** (GM7-10) |
| B4 | Use outside a battle; Control Weather's rule on the map | S | A7, A21 | here |
| B5 | every spell played: each of the 549 cast once by a hero and once by an enemy | M | A15, A16, A24, B1, B2; for the 34 summon spells GM9 | here |

- **B1.** In `Battle.Casting.cs`. *Checked:* one target and many, each part that helps the caster, a fall at every strike.
- **B2.** `Tools/Spells/settled.py`: each row of the tables by its number and answer; the texts of the eight. *Checked:* no spell but the summons is marked open any more; every row by hand.
- **B3.** `Assets/Data/data/creatures/`, 33 files, by a script from 30 old enemy files (28 for the 34 spells, the Hill Troll, the Void Imp), without their classes (GP-1), with GM7-25's numbers in the sheet and an
  HP percentage the script works out; the three new ones as shown to the user. A3's check of a creature begins here. *Checked:* level and HP of the 30 against the old game ("magic-content" 7 has 28, the Hill
  Troll has 200, the Void Imp 64); own Armor of the three; no spell is marked open any more; a Juvenile Wolf's second one stands, a third is refused.
- **B4.** `D/Magic/SpellUse.cs` beside `PotionRules`; a `WeatherOverride` from a cast. The cast itself on the map waits for GM4. *Checked:* as `PotionRules`; the override's edge, its end, Stormwake.
- **B5.** One test over all records, in a battle of three against three, saved and read again after each cast. *Checked:* nothing throws; every part did something or said why not; a list, by name, of the spells
  left out, which is empty but for the summons until B3 is in.

### Wave C: the windows

| Step | What | Size | Needs | Where |
| --- | --- | --- | --- | --- |
| C1 | captures of the old spell book, Tower, Institute and vignettes | M | | done 2026-12-26 |
| C2 | the spell book; Dev Mode's list | M | A17, B4, C1; GM7-14, 15 | here |
| C3 | the battle's picker | M | A8, A12, A13, A15, A21, A23, C1; GM7-15 | here |
| C4 | the battle's beats and the outlook; two casters in the combat test | M | A8, A16 | here |
| C5 | the Magic Tower's window: staffs and wands, spells, runes bought and sold | M | A18, A19, C1 | here |
| C6 | the rune circle | M | C5 | here |
| C7 | the Augmentation circle | M | A17, C5, D4 | here |
| C8 | the Institute of Magic's window: its own texts, robes and clothing, the anvil | S | C5, C6, C7 | here |

- **C1.** `Reference/magic-capture.js` with "magic-towers" 13's states, at 1440 × 950 and 820 × 600. *Checked:* a second run gives the same bytes but where the old page draws anew.
- **C2.** `P/Screens/Spellbook/`, the sheet's button. *Checked:* against C1 where the list is the old one; every text with ranks; the focus after unlearning.
- **C3.** `SpellPicker.cs`: AP, Mana, damage, chance, turns, whom; 23 weathers; the fallen; Lament's second target; "Protected by summon"; the button that ends the bear's form. *Checked:* what is grey is what
  `WhyNotCast` says; the shown Mana is what is paid.
- **C4.** `BattleBeats`, `BeatTimes`, the outlook, `TestEnemies`. The log's sentences are there already: `BattleStoryTests.EveryEventHasASentenceOrAReasonWhyNot` fails without them, so each step of waves A and B
  writes the sentence and the effect's words for its own events. *Checked:* a beat for every new event; each target's number at its own hit; the sentences read once as a whole.
- **C5.** `MagicTowerScreen`, `ShopKind`, `TownButtons`; opened in Dev Mode's city. *Checked:* against C1, the decided differences named; GM6's tests of behaviour for the new tabs.
- **C6.** `RunePanel.cs`. *Checked:* each message of "magic-towers" 3.7, both hands, a rune sold while placed, 820 × 600, keyboard.
- **C7.** `AugmentPanel.cs`. *Checked:* a spell with one to six spots; each "why not"; the numbers shown are the next cast's; a picture of all 36 circles for the user.
- **C8.** The same screen with the Institute's tabs, `AnvilTab` as it is. *Checked:* against C1; staffs and wands only at the anvil, the reason for the rest; prices as paid.

### Wave D: looks, sounds, scenes, rooms (each a sample first, approved, then the rest)

| Step | What | Size | Needs | Where |
| --- | --- | --- | --- | --- |
| D1 | sample looks: Fire's three kinds, low and high, one and all | M | C4 | here; then the user |
| D2 | the other eleven elements, in parts of two and two, then of three and four (Basic and Water drawn 2026-12-27, approved 2027-01-01; Earth and Wind drawn and approved 2027-01-01; then Lightning, Ice and Holy, then Dark, Nature, Death and Blood: GM7-114) | M each | D1 approved | here; then the user |
| D3 | the sounds: Fire's six first, then the others in two parts; healing, a summon, a rise | M each | D1's times | here; then the user's ear |
| D4 | the twelve circles, the three signs, the reinforced spots | M | | done and approved 2026-12-26 (GM7-27 to 37); they come into the game with C7 |
| D5 | a sequence played in the game, with a made-up scene | M | C4 | here; its time on the PC |
| D6 | one Tier 10 scene: The First Flame | M | D5; GM7-16, 17 | Blender; then the user |
| D7 | the other eleven scenes | S each | D6 approved | Blender; then the user |
| D8 | the Tower's room and the Institute's, one hour first | M each | GM7-18 | Blender; then the user |
| D9 | looks that waited: Staff of the Guild, Transformer, Soulbound Barrier, Stormhide Cuirass, Impshield; a weather called | S | A14, A15, D1 | here; then the user |

- **D1, D2.** `Tools/Models/stage-drawings/spells.py`, the effect files, `StageEffects.Spells.cs`; "magic-towers" 8.3 has what the old effects showed. *Checked:* `StageEffectRecordTests`; films on the CPU
  for the user's page; the line in the end-to-end run.
- **D3.** Patches in `Assets/Audio/effects/`, a page to listen to with candidates. *Checked:* each name has a patch; the reactions' twelve are heard now.
- **D5.** `SpellScenes.cs`, `world.pak`. *Checked:* it holds nothing up, takes no click, stops with the setting, the battle, a second scene; "Reduce motion" shows one moment.
- **D6, D7.** `Tools/Models/tier10/<spell>.py`, `world/cutscenes/`. "magic-towers" 7.3 has the twelve old pictures and captions. *Checked:* three moments of each against Blender, as `make-cutscene-references.sh` does.
- **D8.** `Tools/Models/rooms/sanctum.py`, `hall.py`. *Checked:* `ShopRoomsTests`; the user sees each picture first.

### Wave E: the end

| Step | What | Size | Needs | Where |
| --- | --- | --- | --- | --- |
| E1 | the balance study with real spells: weathers, statuses, reactions, fights without an end | M | A16, B5; the summons with B3 | here |
| E2 | times: choices with casters, sparks, a scene beside a battle | S | D2, D6 | PC |
| E3 | the program end to end: learn, fit, augment, cast, summon, save | S | C2 to C8; the summon with B3 | here |
| E4 | the old checks rule by rule; no "GM7" left in the code; the docs | S | all | here |

E1 answers what GM5 left: Torrential Rain (GM5-170), Electrocute (GM5-171), Devour, Exsanguinate, Blood Harvest and Flash Freeze (GM5-172), Withered, Exposed, Cracked, the Mana Storm, and whether
two parties of casters still fight without an end now that they can Meditate. What it finds is asked, not changed.

### What waits for others

| What | For |
| --- | --- |
| Control Weather's 23 kinds in the game | done 2027-01-01: their numbers in battle are in `world.weather` (GM5-202) |
| Control Weather cast on the map, its end by the clock, its place in the save (a nullable field of `world.state`, version 3) | GM4's B10, C1, D1 |
| the Tower's and Institute's buttons on the map; Towers in the new regions' castle cities | GM4's D1 and its regions |
| shelves, and a battle in the middle of a spell, in the save | done 2027-01-01 (GM6-202) |
| by GM7-10: the creatures, the 34 summon spells in play, Undead who cast (B3), the Greater Fire Spirit and the summons' rows of N and L | GM9 |
| glyphs of fitted runes on the pieces | GM3's step 19 |
| the true weapon in a caster's hand on the stage | GM5's stand-in sword's end |

### Files that take turns

Another session works on GM3 and GM4 at the same time; three workers of this one share the rest. One at a time:

| File | Who | Rule |
| --- | --- | --- |
| `data.pak`, `data/mods/game-results.json` | every step that changes any pack: A3 to A6, B2, B3, D1 to D9; GM3, GM4, GM6's rooms | made anew by `make-data-pack.sh` at the end of a step, never merged by hand |
| `world.pak` (new; the scenes) | D5 to D7; GM4's map | whoever is first makes it and its script; made anew, never merged |
| `rooms.pak` | D8; GM6's rooms | `make-rooms-pack.sh`, one at a time |
| `actor.sheet`, `save.game`, `town.state`, `world.state` | A23, A19; GM4's B3 | A23 before B3 if it can be; else version 3 is agreed with it first |
| `battle.effect`, `battle.fighter`, `battle.state` (all version 1) | A8 to A15, A20, A22, A24, B1; GM4's B3 | B3 after the last of them, or one version 2 agreed with that session before B3 (GM7-P12) |
| `Forge/ForgeRules*.cs`, `Items/ItemRules*.cs`, `InventoryMarkup.cs` | A7, A18; GM3's steps 18 to 20 | new files beside them; `ArmorRuneConflict` is moved in one small commit |
| `SheetContext.cs`, `RaceTotals.cs`, `ArtifactFold.cs` | A7, A15 | A7 first |
| `Battle.Casting.cs` (new in A8) | A8, A21, A15, A20, A22, B1 | one after another, in this order |
| `Battle.Damage.cs`, `Battle.Blows.cs`, `Battle.Health.cs`, `Battle.Falls.cs`, `BattleEvent.cs`, `TimedTotals.cs` | A8 to A15, A20, A22, A24, B1 | a line each; whoever is second takes the first's in before the tests |
| `Battle.Reactions.cs`, `Battle.Statuses.cs` (`FixedTurns` wins over a spell's turns today; Frozen for 2 needs the other way) | A8, A9, A13 | in this order |
| `Fighter.cs`, `Battle.cs` (its copy must copy each new field), `Mind/Mind.cs`, `D/Battles/State/` | A8, A10 to A14, A16, A20, A22, A24 | the field, its copy, its saved form and its test in one commit |
| `BattleEffect.cs`, `BattleEffect.Magic.cs`, `Effect.cs`, `SpellPart.cs` | the same | numbers given out below |
| `BattleStory.cs`, `BattleTexts.cs`, `T/Screens/BattleStoryTests.cs` | every step that adds an event or an effect | the sentence and the words with the event, in the same step |
| `T/Battles/BattleStateTests.cs`, `T/Battles/BattleStatePlayTests.cs`, `T/Saves/LibraryRecordLayoutTests.cs` and their fixtures | all that add a kind | recorded anew, one at a time; each new effect played or named |
| the editor's list tests and its picture `list-marks` | A3, B3; GM4 | A3 adds both folders' rows at once |
| `SoundNames.cs`, `StageEffects.cs`, `BattleBeats.cs`, `BeatTimes.cs` | C4, D1 to D3, D9 | C4 first |
| `ShopFrame.cs`, `ShopMarkup.cs`, `shop.css`, `TownShops.cs`, `TownButtons.cs` | C5 to C8; GM6's rooms, GM4's D1 | additions only |
| `Game-Plan.md`, `Engine-Plan.md`, `Combat.md`, `Towns.md` | every session | short, in a commit of their own |

**Numbers given out** (GM7-P20). A step that needs more takes them from the end of the list, `battle.effect` from 131, `effect` from 305, and writes it here.

| | `battle.effect` (next free 47) | `effect` (version 5, next free 245) |
| --- | --- | --- |
| A3 | | 245 to 259 |
| A10 | 47 to 56 | |
| A11 | 57 to 72, of them 57 to 63 are used; `battle.timed-effect` 11 | |
| A12 | 73 to 78 | |
| A13 | 79 to 88 | |
| A14 | 89 to 95 | 260 to 264 |
| A15 | 96 to 98 | |
| A20 | 99 to 103 | 265 to 282 |
| A22 | 104 to 108 | 283 to 294 |
| A9 | 109 to 118 | |
| A24 | 119 to 130 | 295 to 304 |

`spell.part`'s numbers are all A3's.

### What the user approves, beside the questions

- The numbers of Mana Golem, Storm Roc and the Greater Fire Spirit (B3); the descriptions whose words had to change (A5, A6: digits for "half again", Accuracy for "hit chance", Control Weather's new text, Puppet
  Strings'), as one list.
- The looks: Fire's sample, then each third (D1, D2, D9); the twelve circles (D4); the sample scene, then the eleven (D6, D7); every picture of the two rooms (D8). The sounds by ear (D3).
- What the balance study finds (E1), before any number changes.

## The old checks

`old-game/test-client/tests/` has 52 files; all were searched for spells, towers and runes ("magic-rules" 20, "magic-towers" 11). "Held": GM3, GM5 or GM6 did it already.

| File | Function | For |
| --- | --- | --- |
| `artifact-rework` | `checkArtifactSpellsAndHealing` | Echo Bell and the fork: A15; the Chalice, Stormcatcher: held, played again by a cast |
| `new-masterworks` | `checkLament` (about 20) | the rule A15; its button and second target C3 |
| | `checkHexbaneCoat` | held; with a real cast A9 |
| | `checkShadowCrystal` | GM9 (a drop) |
| `shop-rework` | `checkInstituteOfMagic` | goods, prices A19; window C8; the island, bridge and key GM4 |
| | `checkReforgeRules`, `checkShopsAndTailor` | held; the Institute's anvil shown C8, its room D8 |
| | `checkDoctorsOrdersHealing`, `checkDoctorsOrdersSources` | held; a spell's heal and drain A9 |
| | `checkNewTraps` | held |
| `masterwork-elementals` | `runMasterworkElementalRuneChecks` | A18 |
| | `runKugelblitzChecks` | the marked one's dearer spells A7; the Plasma Blade casts as a wand A15 |
| `shop` | `runShopChecks` (fails, outdated) | what is still true, by hand: a spell takes the exact coin A17; the question before unlearning C2; what a staff does to cost and power A7 |
| `class-revisions` | `runClassRevisionChecks` | an attuned element used once, Storm Rhythm's 20 charges A22; Field Notes GM8 |
| `settings-companions` | first part (the file fails on something else) | no scene with "Combat animations" off, one with them, gone as they are switched off D5 |
| | a companion's own spells for requirements | GM8, GM11 |
| `enemy-healing` | | an enemy's drain by a spell, a fifth, rounded: A9; the choosers count it so A16 |
| `trap` | | the Spell Rune Trap: held |
| `bloody-mary` | | held |
| `talos-boss`, `talos-edge` | | the Transformer A15; Call the Storm, the Thunderbolt: the spells A3 and A8, the bosses GM13 |
| `coast-lich-bosses` | | the Staff of the Guild A14; the lich who casts though Undead B3, GM13 |
| `cinder-bosses`, `saffron-boss`, `juila`, `nygheir`, `zik-lun` | | the spells of SP4: A3, A8, Vulcanic Charge A9, War Horn B3; one charge for all struck by an area spell A15; the rest, Stonecrust's wound too, GM13 |
| `jiruan-rework` | | the Impshield A15; the rest GM13 |
| `gaian-boss` | | Soulbound Barrier: held; the rest GM14 |
| `anatemis`, `anatemis-drops` | | the prism: held; the rest GM14 |
| `new-areas` | `checkRiftEnemies` | GM9 |
| `combat-performance` | | everybody with all spells: A16 |
| `adventure-improvements` | | known spells survive a save read again: A23 |
| `companions`, `newc` | | GM8, GM11 |
| `combat-lifecycle` | | falls away: there are no archived items (GM8 makes scrolls) |

Nothing there checks the rune circle, buying and selling runes, the early spell, Use outside a battle, what the twelve vignettes show, or any look on the stage.

## Not verified by anyone

- Which of the drafts' parts fit `spell.part` as sketched: the survey sorted the 116 kinds by reading, no record was written. A3 finds out.
- The faults marked "read" or "pictured"; everything new, that is most of GM7, has no reference but the drafts.
- How long the others think with spells (A16) and what a scene costs beside a battle (E2). Both may ask for a change of the design.
- The numbers of the 168 new spells in play: approved on paper, not fought with. E1 is the first look.
- How far the drawn looks bear 36 designs without two looking alike: D1 shows one element, not twelve side by side.

## How it works

Each step adds its part here.

### Step A1: the oracle's magic modules (2026-12-26)

Seven modules of the old game's oracle (`Tools/OldGameOracle/modules/magic-*.cjs`), all in plain Node, no Electron, their
results in `Tests/Statventure.Game.Tests/Reference/old-game/magic-*.json` (4.6 MB, the largest 1.7):
`Tools/Scripts/make-old-game-references.sh magic-numbers …`, all seven in about a minute.

| Module | Cases | What | For |
| --- | --- | --- | --- |
| `magic-numbers` | 121 | power, Mana, Action Points and elements of all 388 old spells: for the hero on the sheet (each race, artifact, forged piece, masterwork, class and skill that changes them; 40 random heroes) and for a fighter in a battle (lasting effects, a streak, charges, a penalty, companions, an enemy) | A7 |
| `magic-casting` | 250 | 51 spells that show every form an effect has in the old catalogue, each cast by the hero and by an enemy; refusals, costs, misses, damage, gear, instant death, healing, cures, weather, Lament, Echo Bell, the Impshield, the fork, archived spells (kept, a companion's, an enemy's), a General's mark, "Use" outside a battle with and without a skill that waits for a spell | A8, A10 to A13 |
| `magic-casting-uniques` | 41 | the seven spells that stay (SP4) as their own creatures cast them, refused to everybody else; seven whole fights by the old judgement, in which each creature chooses its own spell | A8, A24, GM13 |
| `magic-casting-summons` | 63 | each creature the spells call, its numbers and its first turn; the limit, the fallen it needs, what makes it stronger, what becomes of it | A9, A14 |
| `magic-casting-classes` | 118 | repeated, copied, interrupted and random spells, Sorcery Points, storm charges, the sun, skills that wait for a spell, wards, Field Notes | A9, A22 |
| `magic-casting-fights` | 50 | 30 fights in which everybody casts by number, 20 the old judgement plays on both sides, each choice with its score; no classes | A8, A9, A16 |
| `magic-reliquary` | 8 | the last spell on the shelves of a Magic Tower and of the Storm Reliquary with the same draws | GM13 |

**A scene** is the battle modules' (`shared/battle/scene.cjs`, its form in its head comment) with `"magic": true`: fighters
know spells, and there are actions for a cast, the spell book's button, what the spell window says, the Field Notes and
"turns pass until it is X's". Each step has more to say then:

- **`asked`** beside `draws`: what each draw was for, in order (`miss`, `stun`, `death`, `echo bell`, `impshield`, `fork`, `which debuff`
  …; `shared/battle/asked.cjs` reads the line of `combat.js` that asked; for one it doesn't know it writes "? " and the function's name, which the test refuses).
- **`applied`**: each time a spell's effects were applied, with the spell's name (a repeat's own), its power, elements, target and caster.
- **`battle`**: what changed of the weather, the season, the storm and the spells the enemies were seen to cast; and of each
  fighter the fields only spells write.

Notes for the steps that read them:

- **A caster is the same in most scenes**, the enemies are sturdy and stand still, one thing is tried at a time. Draws that matter are scripted
  (`next`), the rest are thousandths from the case's name.
- **A creature from the old game's files** (`"creature"`) has its own sheet and phases. What it holds is forged with every draw a half, and those
  draws aren't listed: the port's creatures come with their records (B3).
- **`light`** (Golden Apex) is the old game's shuffle by a sort that draws as often as the sort compares; the port's three draws (GM5-P13) are another way
  to the same thing, so those scenes are for their amounts.
- **A step's scripted draws** (`next`) are all taken in that step; a test holds it, so a scene can't miss what it is named for because its cast was refused.
- **Not all fights are of use to A16**: the old judgement didn't see what `magic-rules.md` 16 lists.
- **Left out:** what the port has already in the other modules (blows, items, stances); the dreams' echo (GM14); the Magic Tower's window, prices
  and runes (A2); the Storm Reliquary's shelves with real draws (GM13); the limit of 100 fighters, which no roster of the oracle reaches; the dead code of fault R 25 but for
  the summon that stays some turns; what only potions, poisons and traps do in the same function (`battle-items` has it); the guards of a phylactery, who step before a blow (a creature's own rule).
- **Checked:** two runs, the second with the modules in the opposite order, give the same bytes; each module's cases played backwards give the same
  results; the 21 `battle-*` and `town-*` files, made again over the same shared scripts, are unchanged. `MagicReferenceTests` holds the files to what
  the later steps need: all 388 spells in every list, every kind of effect cast from both sides and never refused, every creature called, the seven cast,
  each of the seven creatures that know a spell of their own choosing it by the old judgement in a whole fight, every fault found by its number, a reason for every draw, every scripted draw taken, no refused cast in a scene of what a spell
  does, twenty rules by the words of their scene's log, and the old file of every creature and class a result rests on among its sources. `OldGameReferenceTests` fails when one of those files changes.
  Broken in the files: 18 things when the modules were made, 45 more after they were read again (several at a time, each for another test): each noticed. With the
  results from before that reading 26 of the 35 tests fail.
- **Not checked:** the results against the game in a window (the page isn't drawn, as in GM5's A1); nothing of the port's rules.

**Where the old faults show** (R 1 to R 30, `Survey/magic-rules.md` 17): each case's name has the number, `r-8-an-instant-death-on-a-boss`.
R 1 to R 5, R 7 to R 9, R 12, R 13, R 15 to R 18, R 21, R 22, R 24 and R 30 are in `magic-casting`; R 6, R 10, R 19, R 20, R 23 and R 28 in `magic-casting-classes`;
R 14, R 25, R 26, R 29 and the Pale Monarch of R 21 in `magic-casting-summons`; R 11 and R 14's costs in `magic-numbers`; R 27 in `magic-reliquary`.
All show what the survey says. R 18, R 22, R 24, R 26 and R 27 had only been read; they have now been seen. R 14's other half can't be seen: an old summon spell
has no power.

**What the scenes showed beside the survey** (the old code is right where they differ):

- **War Horn's limit counts only trolls a spell has called** ("magic-rules" 9.1 says those of that kind on the side): trolls who came with Zik Lun don't count. So it is
  with every summon.
- Stonecrust when no wound is open, or after they burst, and Call the Storm without Tankina are cast for nothing: paid, nothing happens. After Tankina's fall the storm
  goes on.
- One who casts the Wheel of the Year and whose seasons aren't the battle's (a second Juila) always gets Bloom.
- **Nobody ever pays for the Kugelblitz's mark**: it lasts one turn and is gone when the marked one's turn begins (`cost-the-kugelblitzs-mark-ends-too-early`). The survey says "50 % more for a turn", and
  the old test looks at the forecast right after the blow only. The port counts whole turns (GM5-16), so there the mark stands through the marked one's next turn and will cost them, as its text says: a difference A7 meets.
- Tankina may cast Call the Storm, but her file doesn't give it to her: only an Apostle ever does.
- The old judgement chooses Vulcanic Charge against four heroes and not against two. Gorthok strikes; he throws his Thunderbolt only at heroes whose Armor stops his blows.
- When the Ram falls by the thorns of the one it strikes, that one still gets the additional Fire damage; nobody further is struck. One who steps before another takes both blows, and
  a fallen one is passed over.
- An instant death at a phase's floor (Nygheir, a quarter of his HP) starts the phase; he heals and stands, and the log says "instantly defeats". The second one is his death.
- Death is drawn for one whom the spell's own damage has just killed; "resists" or "instantly defeats" is said of the fallen (R 13).
- A charged blow's stun (Knocked) replaces a longer one and is drawn on those it can't stun, as R 16's.
- A General's Focus Fire sends the others ahead by 100 but never past 999: one whose turn is already due (1000) is set back by one.
- "Use" outside a battle ends every active skill that waits for such a spell and says so; a refused spell leaves them. With Wild Thesis a Sorcerer gets a point though the spell misses.
- An interrupted spell uses up the skill that waits for a spell and gives no Sorcery Point, but can be copied and stands in the Field Notes. A missed one gives its point.
- A repeating skill also doubles an archived spell, and without its 2 AP more: it costs 1 as ever, and the skill is used up. A repeated Lament says "(Lament)" for every repeat, not "(repeat)".
- A taunt can turn Lament's second target into the first: it is struck twice.
- Silence at the End on an Undead: the damage asks for its save from death first, then death is drawn.
- An enemy's Call of the Dead raises a creature the hero had called, never a hero.
- The hero's fall ends the battle though a creature they called still stands.
- The spell window offers "Cast" to an Undead, whose casts are all refused.

### Step A2: the oracle's runes, Magic Tower and Institute (2026-12-26)

Two modules of the old game's oracle in plain Node, no Electron, their results in
`Tests/Statventure.Game.Tests/Reference/old-game/` (1.3 and 1.5 MB). Made anew with
`Tools/Scripts/make-old-game-references.sh magic-runes magic-tower`, in a few seconds.

| Module | Cases | What | For |
| --- | --- | --- | --- |
| `magic-runes`, "beside: …" | 187 | which of the 24 runes go into a piece, and why the others don't: every weapon, armour, staff, masterwork and exotic with its slots empty; a longsword, a full plate, a robe and a tower shield with each rune in them; full pieces; fixed runes | A18 |
| `magic-runes`, "fit: …", "taken out: …" | 188 | runes fitted one after another and taken out again: the new id, name, rarity and price each time, the piece's numbers, what both cost by the forge's rules; the numbers of a bare piece with a fixed rune; every order of three; what takes none | A18 |
| `magic-runes`, visits | 139 | the magic circle at both places: slots, the list, refusals, exact coins, which of several equal pieces changes, hands, favourites; runes bought and sold; nothing done while the hero is busy; 48 circles and 16 trades at random | A18, C6 |
| `magic-tower`, "goods: …", "saved shelves: …" | 75 | the Institute's shelves at every band's ends, a spell learned early at the Tower, Nocturne Keep with two Vampiric staffs; which saved shelves are kept at each, and what the Institute's odd ones show and sell | A19 |
| `magic-tower`, "prices: …" | 61 | every spell's price at the Tower, at the Institute and for a companion; each of the 23 classes that lower it, a level before and at the level where it does; several classes; a teacher in the party | A17, A19 |
| `magic-tower`, visits | 119 | learning, unlearning, staffs, wands, robes, Doctor's Orders, the Institute's anvil, new goods, Use, the map's buttons, both places shut while the hero is busy, companions' spells, how each window reads; 40 at random, at four hours of the day | A17, A19, B4, C2, C5, C8 |

**A visit** is one of `shared/town/visit.cjs` (step A1 of Towns.md), with what `shared/town/tower.cjs` adds: the windows of the
Magic Tower and the Institute, the spell book and a companion's sheet. Its head comment has the form.

- **New actions:** `learn`, `unlearn`, `teach`, `use-spell`, `buy-rune`, `choose` (the circle's middle), `slot`, `place`, `fit`,
  `remove`, `point` (at a row, for its details), `busy` (an encounter waits, a battle is fought, a journey is on, or nothing of it
  any more) and `look` at the book, the map or a companion. New in a result: the known spells, and the Institute's clothing among
  the stock.
- **Anything else in a visit or a person is refused:** `visit.cjs` stops at a word it doesn't know (an hour written into the hero,
  say), for the `town-*` modules too. So no case says what the old game isn't told.
- **`load`, the game shut and opened again, reads the spells' file after the save,** as the old start does. A known spell that
  `spells.json` doesn't have is then gone, the hero's and the companions'. The `town-*` results don't change by it.
- **The Dev Mode is off** unless a visit has `"dev": true`. The old game starts with it on, and then a companion gets every spell
  for nothing. The `town-*` visits still run with it on, as before.
- **The draws of the Tower** are one part of a castle city's, as in `town-stock`: after the smith's, the tailor's and the general
  goods come twelve spells, the one learned early (`"early"` in a visit sets its draws), then six staffs and wands, then the
  quantities of the general goods. The Institute's: six staffs and wands, six pieces of clothing, Doctor's Orders, twelve spells.
  A look at a companion's sheet makes a town's stock too, and its draws stand with that look.
- **`town-*` and `magic-*` visits can't be played in one process:** `tower.cjs` adds two buttons to what a look at the map tells.
  The oracle starts each module by itself, so its results aren't touched.

**What the old code does beyond the survey, or against it:**

- **W 14, more than read:** fitted runes stand in the order of the runes' list, since the id holds them so, not in the order they
  were fitted. Empower fitted, then Muscle: Muscle is first and Empower moves to the second slot. The port's ids do the same
  already (`ForgeRules.Normalize`), so "in order from the first" (C6) means the order of the runes' list.
- **W 4 needs a strong Treasure Seeker:** at level 1 (15 % more) the Institute's wand still sells at a loss; at base and at level
  100 it sells for 8 Gold after 6 Gold 80.
- **W 23, the other half:** at a lower level the Tower draws its spells anew; only the Institute keeps the old ones. A spell too
  far above the level is on the shelf there, and learning it does nothing and says nothing.
- **The Institute checks a saved shelf less than the Tower does:** six staffs and seven pieces of clothing, each id known, each
  quantity 0 or 1. Which pieces they are isn't asked, so one staff twice or a sword is kept; and its spells aren't checked at all:
  none, eleven, one twice, a creature's and one nobody knows are kept. With none its menu says "Nothing is on offer right now.". A
  spell nobody knows is left out of the list; a creature's, or one twenty levels early, stands there and can't be learned, and
  nothing is said. A sword or a staff among the clothes is sold like the rest. Of one staff twice the second can't be bought.
- **Doctor's Orders** has the level the hero had when the shelves were filled, not the buyer's now. A19 changes that.
- **W 18:** at 0 HP the Institute's button is missing. Its window itself would open.
- **W 19:** at the Institute, and out in the country, the click on a companion's spell does nothing and says nothing; in a town it
  says "That spell is not taught at this Magic Tower."
- **W 13, more than read:** the small window beside the circle's list doesn't name the fixed rune either. It shows only in what
  the list leaves out: with Humidity fixed, no other element is offered, also after every other rune was taken out.
- **While an encounter waits, in a battle and on a journey** the map has neither button, neither window opens, and under an open
  one nothing is bought, learned, fitted, taken out, sold or reforged, and nothing is said. Runes can still be placed. Selling all
  runes still asks its question first. A companion's learning asks only for a battle, so it goes on in the other two; so does
  unlearning from the spell book, in all three.
- **W 5:** outside a battle 199 of the 388 spells take their Mana and do nothing, 183 "can only be cast during combat", 6 belong
  to a creature.

**Where the old faults show**, by a case's name (`grep '"W 3:'`): W 3, 7, 9, 11, 12, 13, 14 and 26 in `magic-runes`; W 2, 4, 5, 8,
10, 17, 18, 19, 20, 21 and 23 in `magic-tower`. W 1 (Escape after a purchase), 6 (the Tier 10 scenes), 15 and 16 (a small window,
unreadable names), 22 (element colours), 24 (the room by day) and 25 (numbers and looks on the stage) are pictures, focus or the
stage and show in no result here; C1's captures have the windows among them.

- **Checked:** two runs give the same bytes; every case played backwards, the modules in the other order, gives the same results;
  the ten `town-*` files, made again over the changed `visit.cjs`, `kit.cjs` and `goods.cjs`, are unchanged. For the nine cases
  with `load` the old scripts were also started anew over the same save, and knew the same afterwards. 89 rules of the old scripts
  (prices, discounts, draws, what a shelf is held to, which copy changes, favourites, refusals, the busy hero) were broken one at
  a time in a copy, and the results moved for 87. The other two never decide anything in the old game: a placed rune is counted
  off the pack, but no rune goes into a piece twice; and the circle lets go of a piece that left the pack, which can't happen
  while the window is open. Making the results fails when Nocturne Keep's case has no Vampiric staff, when the unknown spell
  outlives the start, when `busy` doesn't shut the places, and at a word a visit doesn't know; each was tried.
  `OldGameReferenceTests` fails when an old file they read changes. The rules' own tests come with the steps that build them.
- **Left out:** each rune's numbers on every type (`forge-items-*`); the twenty-seven settlements' shelves (`town-stock`); every
  rule of the anvils (`town-reforge`); a spell's own numbers in a battle (A1); the circle's picture and movement, the rooms,
  sounds, focus, Escape.

### Step A18: the runes' rules (2026-12-26)

Which rune goes beside which, runes bought and sold, fitted into a piece and taken out of it. Rules only: a hero in, the hero
after it out. The window is C5 and C6.

- **`ForgeRules.Runes.cs`** (`D/Forge/`; the design's `RuneRules` is no class of its own, it is this part of `ForgeRules`):
  - `RuneConflict(spec, rune)` says why a rune can't go in, or "": "Unknown rune", "No empty rune slot", "This rune is already
    slotted", "A rune of this kind is already slotted". A weapon takes one rune of a kind; armour too, but its element runes
    only have to be different ones. A masterwork's fixed runes count and take no slot. `ArmorRuneConflict` moved here in a
    commit of its own.
  - `CanBeInAnId(rune)`: whether an id can hold it. Its code is three small letters and means this rune, not another. All of the
    game's can; a mod's may not (below). `RuneConflict` calls one that can't "Unknown rune", so no piece loses its id.
  - `WithRune(id, rune)` and `WithoutRune(id, rune)` give the new piece's id, or none. An id lists its runes in the runes'
    order, so a rune placed in the third slot stands in the first when it is fitted (W 14).
- **`RuneTrade`** (`D/Shops/`), made for a place: `MagicPlace.Tower` or `MagicPlace.Institute`. Runes are named by their items
  (`rune-cinder`), pieces by their copy.
  - **Buying and selling, at the Tower only (R9):** `ForSale` (all 24, without end, and a mod's if a piece can keep it; at the
    Institute none), `Buy`, `Sellable`, `Unstarred`, `Sell`, `QuestionBefore`. What a rune costs and brings is
    `TradeRules.PriceOf` and `SalePriceOf`, so GM6-5 holds. When a sale is asked about is every shop's rule (GM6-7, GM6-27).
  - **The circle:** `Pieces` (the pack's pieces with a slot; what companions wear isn't there, as before), `Choices` (each rune
    the hero has, how many are left, what fitting one costs here, and the reason why it can't go in), `FitPrice`, `Fit`,
    `RemovalPrice`, `QuestionBeforeTakingOut`, `TakeOut`. A quarter of each rune's price for fitting, three times its price for
    taking out; four fifths of that at the Institute.
  - `Fit` and `TakeOut` change exactly the chosen copy (W 3): the one in either hand, both hands for a two-handed weapon, or a
    spare one. They give a `RuneWork`: the hero, the piece as it is now (for the circle after taking out), how many runes went
    in or out, what is said, and whether it was done. When it wasn't, the hero is the very same.
  - What was placed in the circle is given to `Sellable`, `Sell` and `Choices` as `placed` and counts as used (W 12).
  - Whether anything may be done now (no battle, no encounter waiting, not on the way, the right settlement) is the caller's, as
    with `TradeRules`.
- **`PieceCopies`** (`D/Shops/`): what names a copy and changes exactly that one, out of `Anvil`, for both. The anvil does what
  it did. `TradeRules` has three inner parts for any buyer now (`Sellable`, `Sold`, `AsksBefore`), its own rules unchanged.

**Otherwise than in the old game**, each named in `OldRuneTests`:

| | Old | Now |
| --- | --- | --- |
| W 3, GM6-10, GM6-19 | one rune and one price changed the equal weapons in both hands | the chosen copy only |
| W 7 | the Institute's list had the Tower's price | its own |
| W 12 | a placed rune could be sold under the circle | it is in use |
| W 13 | a rune that can't go in was left out without a word | it is listed with the reason |
| T 12, W 11 | a rune's star stayed when its last copy was sold or fitted | it goes with it; back from a piece the rune has none |
| GM6-27 | one favourite was sold unasked | "This item is favorited. Sell Rune of Heft for 60 Gold?" |
| W 26 | "Remove all 1 runes …", "Sell all 1 …", "Removing these runes costs …" of one | "Remove 1 rune from the … for …? The rune returns to your pack.", "Sell 1 non-favorited rune for …?", "Sell Rune of Day for …?", "Removing this rune costs …" |
| GM6-31 | 15 % more than 60 Gold were 68 Gold 99 Silver | 69 Gold |

**A mod's runes:**

- One whose mod is gone: the rune in the pack and a piece that holds it are things the game doesn't know. They stay in the pack
  and in the hand, with their stars; nobody buys them, and they can't be fitted, taken out or put into the circle. Everything
  else goes on.
- **Found and mended:** a masterwork whose fixed rune was gone stopped the game wherever it was read, also in the pack's
  details. `ForgeRules.FixedRunes` leaves such a rune out now, and the details ask it (one line each in `ForgeRules.Totals.cs`
  and `InventoryMarkup.cs`, two files of GM3's). The checks still tell the modder.
- **A rune no piece can keep** isn't sold, stands in the circle's list as "Unknown rune" and can't be fitted, for nothing. Who
  has one can sell it. It comes about in two ways. Two mods, each fine by itself, bring one code: an id can mean only one of
  the two runes. Or a code isn't three small letters: the mod check leaves such a mod out, so only data mounted without it
  can have one, the development folder's for example. Fitted, the first would become the other mod's rune, and the second would
  make the piece an id nobody can read.
- A mod's rune of another rarity than Rare, Epic or Legendary has no price: it costs nothing, brings nothing and is fitted for
  nothing, as in the old game.

- **Checked:**
  - `RuneRulesTests`: A2's 187 cases of what goes beside what, its 184 pieces fitted rune by rune and emptied again (314 runes;
    the new piece's id, name, rarity and price each time, its numbers, what both cost) and the 4 taken out. All as the old
    forge's, no exception. And the old check `runMasterworkElementalRuneChecks` but for its last look at the window.
  - `OldRuneTests`: the 139 visits click for click; after each click the purse, the pack, the stars, what is worn, how much was
    sold, the question, the status line and whether there was such a button; at each `look` the lists with their prices. Fifteen
    visits differ, each named with the decision, what the old game did, the place, and what the port has or says there: another
    wrong answer at such a place fails too. Three differences come so often that the test takes them out and counts them: 44
    sentences of one rune, 7 favourites asked about, 32 stars gone. W 13's runes with a reason are counted as well (18 at the
    looks into an open slot); what the reasons say is held by `RuneRulesTests` and `RuneTradeTests`.
  - `RuneTradeTests`: which copy changes (either hand, two hands, a spare one, in the pack's order), fixed runes, placed runes,
    the questions, the Institute, refusals that change nothing and the order they come in (that runes don't fit is said before
    the price), and that no rune ever brings more than it costs the same party, at eight sets of bonuses. `ModFaultTests`: a
    mod's rune that is gone, a fixed one that is gone, two with one code, and seven codes no id can hold.
  - 64 rules were broken one at a time (what goes beside what, prices, discounts, refusals, which copy, stars, placed runes,
    questions, the Institute, runes that are gone or that no id can hold), and the tests noticed all 64. Four breaks that change
    what the port says at the fifteen visits' places were tried on the visits alone, which noticed all four.
- **Left out:** the window with its circle, sounds and movement, what a row says of a rune's effects, a placed rune's words (C5,
  C6); the goods and hours of both places (A19); that nothing goes on in a battle, on the way or with an encounter waiting (the
  caller's); companions' gear (GM11). A discount of the classes on fitting is GM8's: `FitPrice` and `RemovalPrice` know only the
  place's.
- **For the Rune Knight's "fit 10 runes"** (GM8) `RuneWork.Runes` says how many went in; the save has no count of it yet (A19,
  B3).

### Step A3: the `spell` record and the seven old spells (2026-12-26)

A spell is a record of the game's data, written so that all 549 learnable spells fit into it; the seven spells SP4 keeps are the first
seven files. Nothing casts them yet (A8). In `Game/Statventure.Game.Data/Magic/`:

- **`spell`** (`Spell.cs`; `data/spells/<id>`): name, element, tier, kind (damage, support, summon), whom the caster picks (`target`: nobody, an
  enemy, an ally with or without the caster, a fallen ally, any of these three, an enemy or an ally), Action Points, Mana, a price in HP, silver, the
  power (`effect.skill-power`), the parts, a season's four variants (`spell.season`), whether it is a Dragonbreath, what the Augmentation Circle offers
  for it, the text, who alone can cast it, whether a tower teaches it and the catalogue shows it, its place in the order. Two fields are one spell's
  each: `repeatManaPercent` (Lesser Cascade is dearer with each cast in a row) and `usesFallen` (Corpse Burst uses up a fallen enemy without a summon).
- **`spell.part`** (`SpellPart.cs` and four files beside it): 40 kinds, one after another. Each says whom it is for (`to`, 17 words), and may say when
  (`spell.condition`) and how likely (`chance`). **`percent` alone is always a share of the power**; every other share says in its name of
  what it is (`damagePercent`, `maxHpPercent`, `paidPercent`). What grows by something is `spell.more`: a percentage, once, for each stack,
  enemy defeated, cast in a row and so on, or if a condition holds.
- **Parts lie inside parts.** A barrier, a hold, a field, a shape and a summon hold others *while* they stand; those need no turns of their own. A trigger
  and a weapon charge do theirs (`then`) at each of their moments, thirteen in all. There `bearer` is whoever has the part around, `other` the
  other one of the moment; a field and a summon have no bearer. A status holds others too (`while`): Plague spreads while its bearer is Withered, and whoever thaws out of
  Frozen Tomb takes its last damage then. What happens once is never held: it needs a trigger that says when. So Bloodbrand and Static Field need no kind of their own.
- **What a part goes by.** A share of a hit (`damagePercent`, a drain) means the hits before it in the same list; without one inside a part that waits for a blow it means
  that blow. A condition asks each one the part is for, as they were before the spell, inside a trigger as they are then. Two ask what the spell has just done, whoever the part is
  for: `defeated` and `resisted` ask the one it struck. `attackKinds` asks what kind of attack it was (Ice Shield chills only after a melee attack).
- **`spell.lasting`** is a number, a ban or an immunity for some turns: a bare `effect` and how long. Besides the kinds a potion can put on somebody
  it takes 25: 10 that only races, classes and things worn had, and the 15 new ones. One that has a number needs one that changes something, and its words must be known (elements,
  types of weapon, races). What an older kind says is refused in a new one, so a spell can be written in one way only.
- **The `effect` union is version 5** with those 15 (245 to 259, `Effects/SpellEffects.cs`): only what lasts on a fighter and no kind had. Version
  4 is frozen beside it. No race, item or class can use the new ones. 239 files that name the union's version were
  written again with 5; nothing else in them changed. The recorded fixtures of version 4 stay and read as 5.
- **`effect.intercept-ally-attack-chance` is version 2**: only against some kinds of attack, and only for whoever summoned its bearer (the Greater Earth Spirit). The battle
  knows both. Version 1 reads as before: against everything, for every ally.
- **The text has places** (`SpellPlaces.cs`): `{power}`, and any number of the parts by its field's name without "Percent": `{turns}` is the first part's that
  has one, `{2.turns}` the second part's, `{2.1.turns}` that of the first inside the second, `{autumn.turns}` a season's; `{more}`, `{most}`, `{hpBelow}`,
  and the spell's own `{mana}`, `{actionPoints}`, `{hp}`. A percentage brings its "%", a loss goes without its sign (the words say it).
- **`SpellCatalogue`** reads them in their order: `Load` stops at an error, `Read` leaves out only the bad one. An unknown status is an error, an unknown
  creature or caster isn't.
- **The order** is ten times the old file's place (Imp Retinue 1300, the others 3830 to 3880), so the new spells find room between the old 388.

**The checks** (`SpellRules.cs` and each part's own) refuse, each in a sentence: an unknown element, status, race or attribute; a chance of 0 or over 100;
what lasts without turns (a status with a time of its own needs none: Frozen, Shocked); what happens once and is held; a part for nobody, or for somebody the caster doesn't pick; one
the caster may pick and no part is for; a share of a power, of HP paid, of a hit or of a healing where there is none; `defeated`, `resisted` or `attackKinds` where nothing could have
done it; Burning or Blessed without its amount, any other status with one, one spent that takes no HP; a part or an effect that does nothing; a place in the text
that nothing fills; a season left out or there twice. The catalogue asks the same of the parts, the statuses and the races, so such a spell never gets into the game.

**The shape follows from the drafts.** Every parsed draft was written in it (`draft.py`, not in the repo): all 549, with the seven, pass every check, the ones added
after the critic too, and are taken by the catalogue. `kinds.md` has for each of the 116 kinds the part that says it. One needs nothing here: what a summoned creature casts is in the
creature's file (GM9). A spell's file is 1 KB on the average.

**What that trial does not show.** It shows that every kind has a part. The first time its numbers were not compared with the drafts, and for some spells the records said something else than
the draft: Frozen Ground (its 40 %), Static Field (Shocked at 50 %), Frozen Tomb (half of the power), Grand Resonance (three times), Hallowed Ground (Blessed on allies), Endless Night (10 % Evasion on
allies), Frost Armor (on its bearer for 3 turns), Chain Lightning (only the one struck), Ball Lightning and Null Star (their statuses at each strike), Phoenix Ward and Burning
Cloak (on the attacker), what Burning takes by the answers N1 and N2, the second stack of Glacial Eclipse (2 turns). These are right in `draft.py` now. Four the record could not say at all: Ice Shield (only after a melee attack),
Plague (while Withered), the Greater Earth Spirit (only for its summoner), Calm Within (weapons aimed at its bearer miss more often). It can now.
`compare.py` puts the numbers of each record beside those of its draft. 39 of the 556 have a number on one side only, and each has its reason: a share split between two attributes; a reaction's strength
(2 for "20 % for each status"); 15 % from N1 and N2; turns the draft left out (Bloodbrand 3, Raise Dead, High Griffon, Permafrost Torrent, Glyph and Frozen Tomb 2 each); "every 2" of World's Weight and
Sanguine Pike; 200 % for "plus twice what was paid"; a field's turns, said once. **It compares numbers, not what they are of. A4, A5 and A6 must hold each file they write against its draft's row by eye as well.**

**The seven** are written by a converter in the tests (`OldSpells`, `STATVENTURE_SPELL_DATA=write`; it never touches other files there), from
`old-game/objects/spells.json`, which the tests read for this. The numbers in their texts became places; the texts read as before.

**Two lists in the tests** (`SpellKindsTests`): every kind of part, and each of the 25 effects, that no battle rule puts on somebody yet, each with its step (A8 to A14, A21, A24; ten of the 25 are
old kinds whose rule only asks what somebody is, has learned or wears; a test puts every one on a fighter and sees which last; Nygheir's
sealed wound and the storm of Talos are GM13's); and the 33 creatures that are missing, 28 by the old spells' ids, two old enemies for the Dryad and
the Wraith, three new ones by name.

**Checked** (`SpellDataTests`, `SpellRecordTests`, `SpellKindsTests`): each of the seven, written back in its old form by code of its own, is its
old record field by field, its text with the numbers filled in the old text; Imp Retinue leaves its Action Points out in the old file, 3 to the old
reader. Every check refuses a spell made to break it and takes one that doesn't. Every kind of part and every new effect has a fixture with every
field set, in both forms. With the first building 104 broken rules were tried (several to a build, each in a test
method of its own): 101 noticed at once; the other three (a part's own number before those inside it, a season without the spell's own Mana, a summon
two parts deep) now have their case and are noticed. The editor's list of folders has a row more: eight of its screens were captured anew in
Chromium at both scales (`list-marks` is 1140 px tall), as the tree behind them moved down.

**Changed against the design:** `spell.lasting` holds an `effect`, not an `effect.applied`: whom and how long are the part's own and would have stood there
twice. `data/creatures` isn't in any list yet: the editor shows a folder only when a kind or an entry is in it (A14 or B3 brings the record). The list of parts is `parts`,
as "The records" says, where the survey's example had `effects`.

**After the critic** (17 points, all of them right): the checks from "what happens once" to "one spent" above, the condition `attackKinds`, the status's `while`, the guard's version 2, `incoming-weapon-hit-percent`
as a 25th effect. The moment `status-ends` is gone: no draft uses it, and a trigger at `ends` inside the status says it. One fault more came out of the tests: a status or a race that isn't there ended the whole
check with an error instead of being named. 72 broken rules were tried in the tests of these points, and each is noticed
by its own test; those that shared a build with another that the same test could have noticed were tried again alone.

**Left to the steps that build the rules:**

- What the battle puts on somebody for some turns today passes over a few fields (`Battle.Applied`): of `spell-power-percent` and `spell-cost-percent` the tiers, categories, the beginning of the name, "summons only"
  and the element left out (**done in A7**); of `turn-start-restore-percent` "unless damaged by"; and `weapon-hit-percent` only tells ranged weapons from others, so the check takes no other type. A7 and A24 bring them.
- Frozen for 2 turns (Frozen Tomb) needs `FixedTurns` to give way to a spell's turns (A8, A9, A13).
- Prismatic Bolt's draft doesn't say what Burning takes when it strikes as Fire. The record must say it: 15 % of the hit each turn (GM7-46).

**Not checked, and for later steps:** nothing does what a part says. Whether a text's words fit its numbers is A5's and A6's to see. Sudden Heart Attack's
"[X] in 1000" is a tenth of the caster's Luck: `{perThousand}` can only show it once A7 works the numbers out for a caster, as it does
the power. The seven round their power down (A7 has to know which they are).

### Step A23: the known spells on the sheet (2026-12-26)

- **`actor.sheet` is version 3** with one field more, `spells` (13): the spells known, in the order they were learned. Version 2 is frozen beside it as `ActorSheet.V2`, as version 1 is; each says what it
  becomes, so a character from GM2 or GM3 opens as before and knows none.
- **`actor.known-spell`** (`Magic/KnownSpell.cs`, version 1) is one of them: `id`; `ranks`, a number for each thing that was raised, by the nine words the `spell` record offers (`power`, `penetration`, `strength`,
  `duration`, `chance`, `mana`, `vitality`, `might`, `speed`), what isn't named has none; `paidSilver`, one sum for all ranks (GM7-P15). GM8's weavings come into it as its version 2, without a new version of the sheet.
- **Not set means none**, as for the gear (GM3 step 12): a new hero's sheet writes no key, so `save.game` stays at version 2 with the same layout. A hero with spells is in it all the same.
- **A spell whose mod is gone** (GM7-P14) stays with its ranks and what was paid. Its id is not marked as a reference: a character file would be refused for it. `SpellCatalogue.KnownBy(sheet)` gives the spells
  somebody knows, each with its record, and passes over what the data doesn't have; it is what the book, the picker and `WhyNotCast` are to ask. With the mod back the spell is there as it was. (The old game dropped it for good.)
- **As a character opens** (`SheetCorrection`, silently, for a battle's sheets too): each spell once, the first of two; an empty id goes; no attribute above 5 ranks, the duration 3; ten together. Where there are more, those at the end
  of the list above go first (an edited file only: the game can't make it). None below 1, none in a word that isn't one of the nine; what was paid isn't below 0, and stays when ranks go.
- **`ActorSheet` compares its fields itself**, since two lists are only equal when they are the same one: without it every opening of a character with spells would count as a correction. A test goes through all 13 fields, so one that
  is added later and forgotten there is found.

**Checked** (`KnownSpellTests`, `ActorSheetTests`, `LibraryRecordLayoutTests`, `BattleStateTests`): the version 1 and version 2 files kept from GM2 and GM3 open with everything they had and no spells; the new version in both forms, in the save and in a
saved battle, with fixtures and layouts (`learned`, `ser-alrik-learned`; `battle.state`'s `every-part` recorded anew with spells, as nothing saves a battle yet); each limit at it, one above and far above; a character file with a lost mod's spell loaded, saved
and opened twice through the real session, then with the mod back (the old check "known spells survive a save read again" too). 41 rules broken on purpose (one of them the editor's count of the record kinds), each noticed by the
test that holds it; two of them (how two spells are compared) only after the test was made sharper.

**Made anew:** the fixtures and layouts by the recorder, as every record's (`STATVENTURE_RECORD_FIXTURES=1`: it writes only what is missing). No pack holds a sheet: made anew, they came out the same byte for byte.

**Not checked:** an enemy's or companion's ranks in a battle's own sheets are held by the same correction, but no test of the battle asks for it.

**Settled since** (GM7-45): ranks in something the spell no longer offers, because a mod or a new version of the game changed its `augments`, are taken off as the character opens, without a refund (A17). Until then they do nothing (A7).

**Not there:** learning, prices and buying (A17), who asks for a spell's ranks (A7).

### Step A4: the 549 spells' numbers from the drafts (2026-12-26)

- **`Tools/Spells/`** (Python, nothing but its standard library; its `README.md`) reads the 24 approved drafts and writes what the records take from them: `drafts.py` reads, `settled.py` has what the
  user's answers changed in the numbers (so far N10: Mudslide offers a duration, Dark Slumber no chance), `make.py` writes. `Tools/Scripts/make-spells.sh` runs it; `--check` says which committed file isn't what it
  writes; `--self-test` breaks a copy of the drafts in one place at a time.
- **A head** is a spell's whole record without its parts and its text: name, element, tier, kind, target, Action Points, Mana, the price in HP, the Mana of a cast in a row, the fallen enemy it uses, silver, power,
  Dragonbreath, attributes, order. With it stand the draft's words the record doesn't have yet: the bracket behind the power, the rest of the rule line, the text, what a Dragonbreath weakens (21 of the 23), and
  a later decision that stands under a spell in its draft (`changed`: Control Weather's note of port task 15, the only one in the 24 files).
- **The heads wait in `Tools/Spells/heads/<element>.json`**, by id, in the game's order, not in the game's data: a spell without parts does nothing, and the checks refuse it. A5 and A6 write a spell with its parts into
  `Assets/Data/data/spells/` and take it out of its element's file. A test holds that each of the 549 is in one of the two places, and that the game's folder has only whole spells.
- **It stops** with the file, the line and what is wrong. A heading, a table line and the attributes are used up to the last word, a rule line as far as the bracket of its power: a number nothing uses, or a word it doesn't
  know, stops it there. So do two places that don't say the same (the table and the spell below it, a Dragonbreath's weakening by its words and its number, the Action Points and the Mana wherever they are named
  again), and a power that isn't the stated share of its tier's reference. **Behind the power's bracket** the numbers are the parts' and are not understood yet: a number too many there stops nothing. They are kept
  word for word, and A5 has to use each up. Only what else belongs to the head is looked for there (a price in HP, casts in a row, a fallen enemy that is used up); a share of the caster's maximum HP or casts in a row
  in words it doesn't know stop it, so none gets lost without a word.
- **The kind of a new spell**, which is part of its id: a summon by its heading; damage if the heading calls it offensive and names enemies as those it is for ("one target", "all enemies", "random enemies"),
  without "(no damage)"; support otherwise. Whether anything is dealt as it is cast is not looked at (see "Found").
- **Two more sources** beside the drafts: the old game's `spells.json` for the ids, kinds, prices and places of the 381, and `Spell-Augmentation.md` for the reference spells.
- **Ids** (GM7-P2): a reworked spell keeps its old one; a new one is its name, its element and its kind, an apostrophe left out (`oceans-embrace-water-support`), as four of the seven old names with one have it.
- **Order**: ten times its place in the old game's list; the new ones stand after the last old one of their element and tier, in their draft's order (51, 52 between 50 and 60).

**Checked** (`SpellDraftTests`, ten tests; `SpellDrafts` reads the drafts by code of its own): each of the 549 spell by spell. The beginning of its rule line is written again from the record and is the draft's to the letter, and
what waits is the rest of it, and the later decision with it; table, text, element, tier, target, attributes, HP price, Dragonbreath and weakening (what, and by how much) are the draft's; kind, price and id of the 381 old ones are the old game's; the new ones' ids and places; the
counts by element, kind, tier and Action Points as the survey found them with other scripts. The **904 values of [X]** in the approved tables follow from the power alone, a half going to the even number: 28 lie just half-way, and
rounding them up would miss 14. A head is as the engine writes a record. 42 places in the written heads broken one at a time, each noticed by the test meant for it; the script's own 37 stops and 9 of its rules broken one at a
time, each noticed by its self-test (60 cases), one of them by `--check`. After the critic: 10 more broken copies of the heads and the drafts, each noticed. The state in which A5 and A6 end was tried on copies too, no head left
and all 556 spells whole: the ten tests pass there, and one that comes in without its parts, or Control Weather with the text that no longer holds, is noticed.

**Made anew:** `Tools/Scripts/make-spells.sh`, after any change in the drafts or in `Tools/Spells/`. No pack holds a head: made anew after this step, all came out the same byte for byte.

**Not checked:** `--check` and `--self-test` run by hand; nothing in `test.sh` starts Python for them. The tests hold the committed heads to the drafts all the same.

**Changed against the design:** it says 549 files' heads; they are 12 files, one an element, outside the game's data, until the parts are there. It says too that the script stops at a line with a number it didn't use: that holds for
what a head has; for the numbers of the parts A5 brings it.

**Found:**
- **The kind of 16 new spells** the drafts call "offensive" though they deal nothing when cast: 15 support, Ball Lightning damage (GM7-44: as built).
- **Control Weather's rule line and text no longer hold** (WX4, WX10): five weathers there, 23 now, on the map too. Only its Action Points and Mana stand. The head says so in `changed`, and a test refuses the old text in the game's folder.
- "An ally" in a draft is never the caster: where it may be, the drafts say "yourself or an ally".
- Every one of the 452 powers is the share of its tier's reference its draft names, rounded as Python's `round` does with binary numbers (exact halves to the even number miss 59, halves up 43).

**For A5 and A6:** Control Weather's part and text come from its `changed`, not from `rule` and `description`, with what was answered since (GM7-13: on the map 4 hours, 30 km around the place; GM7-19: as strong as the
natural one); its new text is on the list the user approves. Seven reworked spells of 2 Action Points and Overcharge Cannon (5) don't name the cost in their text, as all others that don't cost 3 do ("This spell costs 2 AP."): Manastrike, Arcane
Intercept, Fire Whip, Seablade, Knocked, Electrocute, Wounded Claw. The parts go beside the heads (for instance `parts/<element>.py`) and are joined in `make.py`, `files`; every number of `reference`, `rule` and `weakening` is to be used up by a part or named as left out. Numbers
written as words ("half", "twice", "two enemies") no script finds: look at them by eye.

### Step A5: the spells' parts and texts, Basic, Fire, Water, Earth, Wind and Lightning (2026-12-26 and 12-27)

- **`Tools/Spells/parts/<element>.py`** makes a head a whole spell. Each entry has three things side by side: the draft's rule line quoted to the letter with a name for each number, the parts made of those
  numbers, and the approved text with places. So no number is copied by hand; it goes from the draft through its name into the part. `words.py` has what the entries are written with (`hit`, `lasting`, `trigger` …),
  `patterns.py` the phrases many rule lines share: a status with its chance, stacks, turns and share (`{status}`), a summon's growth (`{grows}`). To whom a status goes stands in the parts, never in the phrase.
- **`whole.py`** joins them, **`records.py`** writes a record as the engine does (field order, usual values, `$types`), from the layouts the engine's tests keep. `make.py` writes the whole spells into
  `Assets/Data/data/spells/`, takes them out of the heads, and removes a spell of its own that lost its parts. A file there that is nobody's it only names.
- **Nothing gets lost, nothing is added.** It stops with file and line when
  - the quoted rule, the bracket behind the power or the text isn't the draft's to the letter (left out only: "(was …)", "(new)", "(kept)");
  - a number of the rule or the bracket, in digits or as a word (half, a quarter, twice, three …), gets into no part and neither follows from others (`follows`, worked out) nor is left out with a reason (`left_out`);
  - a number of a part is from nowhere: it must be the rule's, or be said in words of the draft ("your next attack" is one), or be an answer's with its row;
  - a number of the text stands where the part has another; or a word like "half" would stay where a rank the spell offers raises it.
  "One" and "second" are not counted among the number words: they say whom and which.
- **Basic is whole:** 47 spells; `heads/basic.json` is gone, 502 wait. The Mana Golem is called `mana-golem-level-18`, in the pattern of the old ids (nobody sees it); its HP and Level are GM9's.
- **Left out** in Basic, each with its reason in the file: "never below 0" (Arcane Lance: so it is with every penetration), "about 200 HP" (the golem's own).
- **Number words** stay in the texts ("five bolts", "twice over", "half of [X]") where no rank changes them (GM7-49): 11 of the 47. Two had to become digits ("Changed texts", below).
- **From answers:** Glyph of Exposure's Exposed lasts 2 turns (N7); Prismatic Bolt's Burning takes 15% of the hit (GM7-46); "This spell costs … AP." stands at the end of Overcharge Cannon, Manastrike and Arcane Intercept
  (GM7-47; `added` in the parts file).
- **Prismatic Bolt as Holy** leaves Exposed (GM7-48), since Holy's own status would heal the enemy. `ofElement` means that: `SpellPart.PutStatus.StatusOfElement` has the status of each of the twelve elements, for A9 to use, and its text says
  "(Exposed for Holy)". `AHitOfEachElementLeavesAStatusThatHarms` holds it.

**What a part means** no script can see: a wave that strikes one enemy instead of all has the same numbers. A critic broke 15 of the 47 so, and only the comparison with `data.pak` failed. So the tests now hold it against the survey of the
drafts (`Survey/magic-content.md`, 6.1 to 6.5 and 7), which other scripts and hands made:
- `SpellSurvey` reads the tables whole (968 lines for the 549 spells, counted as the tables count themselves), `SpellFindings` says what a record does in the same words: "damage-later: 50 % of [X], start of caster's next turn,
  1 ×, on every enemy". `ItDoesWhatTheSurveyFound` compares them line by line and names every line that is only on one side. Two lines differ by later answers (Glyph's 2 turns, Burning's 15%) and are named in the test.
- What a part has and its line doesn't tell stands behind the line by the field's name; a part without words, or a known one in a new place, says "nobody here knows". `NothingInARecordGoesUnseen` changes each field of each part, set or
  not, leaves out each part, puts the hit behind the rest (1,334 changes for the 47 spells) and fails if the words stay the same.

**Checked** (`SpellPartsTests`, 11 tests, with a reading of the drafts of their own): each number of a rule line is one of the record's, each its own, and in the text, there too each its own; each number of a record is in the rule line; what isn't so stands in
three short lists with reasons, and the lists are exact. The text filled for the drafts' caster at both levels is the approved text with the approved values, or one of the changed ones. A cost other than 3 AP is told, always in
the same words and by its own place. A place whose number the spell has elsewhere too (a weakening's 2 turns, a Burning's 2 turns) leads to what its words are about: `APlaceLeadsToWhatItsWordsAreAbout` names the 36 such places by
their clause and what they lead to, since the text would read right with the other one as well, until a rank or Dragon's Breath raises one of the two. The first part is for whom the heading names. What each part does, to whom, when, how likely, for how long, of which element, against which attacks and on which condition is the survey's.
Shown able to fail: the critic's 15 spells and 12 more (a buff stolen instead of ended, a trigger at another moment, a status before its hit, a guard against arrows …), each lot written with `make-spells.sh`, which found nothing wrong,
and one line of the survey: every one is named by `ItDoesWhatTheSurveyFound`, and no other spell is. Four rules of the comparison itself (what a stolen Mana is called, the hit's place, one entry of the survey, one field that isn't
tried): each noticed by the test for it. Earlier, 16 single breaks of numbers, words, costs and marks.
The breaks of the 37 stops of `whole.py`, `make.py` and `records.py` and of 9 of their rules, and of the list of what is asked, are noticed too (`--self-test`: 114 cases).

**Not checked:** no rule plays these parts yet (A8 to A16), so nothing shows how they feel or whether a rule reads them as meant. Where the survey itself misread a draft, the tests would hold the record to the mistake; I read each of the
47 records against its draft by hand and found none. Of the order of the parts only that the hit comes first. `make-spells.sh --check` and `--self-test` are run by hand, nothing in `test.sh` starts Python. The packs aren't made anew (once, at
the end of the last element): until then `TheGameHasTheSpellsFromDataPak` and `DataPakIsWhatThePackerMakesOfAssetsData` fail, as expected.

**Fire is whole too:** its 45 drafts (31 and 14); `heads/fire.json` is gone, 457 spells wait. Vulcanic Charge is one of the seven kept as they were and had its record already.
- **How some are written:**
  - Phoenix Renewal heals and cures the ally first and raises the fallen one last, so whoever has just risen isn't healed as well.
  - Sunfire Brand's link comes after its hit, as a spell's statuses do (Combat.md, "A spell strikes"), so the others take nothing of that one, but do of its Burning (GM7-62).
  - Phoenix Mantle ends a Burning they have already, beside the Chill and the Freeze: its rule line only says "can't be set Burning", its text "no Burning" (GM7-61).
  - Smoke Screen lies on the party (enemy weapons hit each ally 15% less often), not on the enemies: whoever comes later is no more accurate.
  - Phoenix Mantle's 40% is of all Fire damage (spells, weapons, Burning), as its text says; the survey had it among the damage of spells and names it with eight more of that kind in 10.3. `SpellSurvey` reads that list.
  - Burning Cloak and Phoenix Ward burn whoever strikes the bearer in melee.
  - Combustion's record says what it adds to the rest of the burn, 50% (`morePercent` of `spell.spend-status`, which had 150 as a whole until now; the record is in no release, so its first version changed in place, layout and fixture made anew).
    So a rank raises just that, and the text keeps the approved words but for "half".
  - In the record and not in the approved text: Hellfire Pillar's 20%, for how long Hellfire Wave's Hex lasts, and for how long the Burning of Flame Blade, Fireball, Burning Ground, Searing Ray, Inferno Strike and the three summons.
    The exact list in `ATextHasTheNumbersOfItsRule` names every such number. It counts them off one by one now, so a number that stands twice in the rule line must be there twice in the text.
- **From answers:** what Burning takes is 15% of the hit for the Greater Fire Spirit, the Fire Elemental, Flame Blade and Fireball (N1), 15% of [X] for Phoenix Ward and Burning Ground (N2); the Greater Fire Spirit is a creature
  of its own, `greater-fire-spirit-level-13` (N9); Fire Whip says its 2 AP (GM7-47).
- **Changed texts:** Combustion, The First Flame and Immolate ("Changed texts", below).
- **New in the scripts:** "halved"; a last sentence "Was …." is what the old game had (Flame Rebirth); a status without its stars or with "borrowed" and stacks in one bracket; a share the rule leaves open is given in the parts,
  `status.on("other", sharePercent=…)`. The scripts no longer ask about number words (GM7-49).
- **New in the tests:** words for what Fire does for the first time (retaliation, fields, links, splashes, second hits, rising, reviving, refunds, wards, renewed and spent statuses …), each from the survey's row. The three exact
  lists tell every line that is only on one side.
- **Answered** (2026-12-26): GM7-60 Combustion (a rank raises the extra 50% alone), GM7-61 Phoenix Mantle (it ends a Burning they have), GM7-62 Sunfire Brand (its own first hit isn't shared): as built.
  GM7-63 The First Flame (whoever resists Fire wholly burns for 25% of what the hit would have cost without it: A9), GM7-64 Flame Blade (its Burning takes 15% of the whole attack: A10).
- **Immolate leaves its caster 1 HP** (GM7-65, 2026-12-27; a commit of its own):
  - `effect.turn-start-max-hp-loss-percent` is version 2 with `leavesLastHp`. Version 1 becomes one without it, so whoever's race or class costs them HP can still fall by it, as before.
  - The battle's rule stands where the loss is taken (`Battle.ClassTriggers`, `ClassesTurnStart`; the limit is in `Battle.Health`, `Soak`): a barrier is spent first, as before; the HP go down to 1 and no further. So nothing has
    to save a life for it: a Second Chance Locket or a Phoenix Tonic isn't used up, and a Lich's Mana takes none of it.
  - It defeats no ally either: one who takes a share of it for a Connected Balancer's wearer keeps the last HP too. At 1 HP without a barrier it costs nobody anything: no share is taken, a Warding Cord isn't used up, and nothing is
    told. (A critic found both: until then an ally could fall by the share, also when the bearer itself lost nothing.)
  - An ally who takes a share of it for a Connected Balancer's wearer can fall by it (GM7-76): only the wearer keeps the last HP.
  - Its text says "at the start of each of your turns, never your last HP" ("Changed texts", below). No rank raises the 3% (GM7-50).
  - The battle knows it only from races and classes so far; that a spell puts it on somebody for some turns is A9's (`LaterSteps`).
  - Held by `BattleClassTriggersTests.WhatCostsHpEveryTurnMayLeaveTheLast` (with and without the field, barriers, a locket, a Lich) and `WhatLeavesTheLastHpLeavesItToThoseWhoShareItToo` (a Balancer, a Warding Cord), `SpellRecordTests.AVersion1LossAtEachTurnTakesTheLastHp`, the layouts, and
    `SpellPartsTests` (the survey's words, the changed text). Shown able to fail: nine breaks (the field not handed on, version 1
    leaving the last HP, a record or a text without it, the last HP kept for everybody, the limit before the barrier, a loss of nothing told, a life saved for it): each noticed.
    Of the allies and of a loss of nothing, seven more: the share without its limit, with it for every loss, taken though the bearer loses nothing (three ways), the barrier forgotten, the Warding Cord used up for nothing: each noticed.
- **Shown able to fail:** 29 spells with another meaning and the same numbers (a cloak against arrows instead of blades, a link onto the caster, a splash on one instead of all, a cure of the wrong status …). `make-spells.sh` finds nothing wrong
  with them; `ItDoesWhatTheSurveyFound` names all 29 and no other. (A Flame Blade for its caster alone is refused by the record's own check: the caster picks an ally, and no part is for one.) One number changed in each of the 45 records, twice with other numbers: all 45 named
  each time, no other. After the critic: 14 Fire spells and 2 of Basic with a place led to another number that is as large (the Dragonbreaths' turns swapped, a Cinder Flick that "costs {turns} AP" …):
  `make-spells.sh` finds nothing wrong, `APlaceLeadsToWhatItsWordsAreAbout` names 15 and `AnUnusualCostIsInTheText` the sixteenth, no other spell, and no other test fails. Sunfire Brand's link before its hit, a Combustion that
  spends a Bleeding, a Mantle that leaves the Burning: `ItDoesWhatTheSurveyFound` names each. The counting off named six spells
  whose lines the old test had let pass: Hellfire Wave, Flame Blade, Sunfire Brand, the Greater Fire Spirit, Null Star and Axiom Unbound.
  Seven rules of the tests and the engine (Holy leaves Blessed, a share nobody says, the list of 10.3 not read, "Was …" not read, an entry less in a list, a changed text not named, the creature's id): each noticed by
  a test. In the scripts: a "Was …" sentence that says more, "halved" left in the text, what is asked and that nothing is.
- **Run** (2026-12-26, CPU Vulkan, Debug), after the critic's points: the spells' five classes, the records' layouts, the known spells, the races' data, the battle's elements: 88 tests, 86 pass, the two that compare `data.pak` don't.
  `make-spells.sh --check` finds nothing, `--self-test`: 117 of 117. Not run: anything else of `test.sh`.
- **Not checked:** as for Basic: no rule plays the parts yet. I read each of the 45 records against its draft by hand and found none wrong; a critic then found the Mantle's Burning. The order of the parts is held only for the hit (first); Phoenix Renewal's order isn't. That "a" and "an" are right
  before a number a rank has raised (A7, below) is held by nothing yet.

**Water is whole too:** its 46 drafts (32 and 14); `heads/water.json` is gone, 411 spells wait, 138 are whole.
- **How some are written:**
  - Any Water spell ends an ally's Burning by itself (the element's reaction Steam, Element-Statuses.md). A spell has a part for it only where its rule line names it (Soothing Rain, Tidal Sanctuary, Reservoir Blessing).
    Tsunami's "Burning ones are Steamed (the reaction)" is the ordinary reaction: no part, and the test names it (`ordinary`).
  - Mending Spring heals, then the most wounded other ally gets all of what was too much (`surplusPercent`); Ocean's Embrace makes a barrier of that.
  - The order of the parts is the rule line's: Purifying Spring cures, then heals; Ocean's Mercy the other way round.
  - Water Prison: the hit, then `spell.hold` "held" for one turn with 50% less damage inside (of all damage: GM7-77), then Soaked for 3 turns.
  - Lesser Cascade: 15% more damage for each cast in a row before (`per: casts-in-a-row`); the 10% Mana were in its head already.
  - Tidal Lash strikes the target and every other enemy that is Soaked. That is asked as it was before the spell, as for Undertow Spear, Drowning Depths, Pressure Wave and Abyssal Compression.
  - In the record and not in the approved text: for how long Lesser Cascade, Abyssal Spear, Tsunami and the three summons Soak, and for how long Riptide and Tsunami put Off-Balance.
- **From answers:** Seablade says its 2 AP (GM7-47); Undertow Spear and Drowning Depths take 1 AP (GM7-7).
- **Changed text:** Wellspring, "10%" for "a tenth" ("Changed texts", below).
- **New in the engine and the scripts:** the place `{hpBelow}` also finds what the condition of a part's first "more" asks of the HP (Surging Cure: "if they are below 30% HP"), after the part's own condition (`SpellPlaces`, `whole.py`).
  `ThePlacesInTheTextAreNumbersOfTheParts` holds it.
- **New in the tests:** words for what Water does for the first time (holds, lost Action Points, no fleeing, healing that flows on, Mana, wards against debuffs, cures at each turn's start, casts in a row …), each from the survey's row.
  `AnUnusualCostIsInTheText` now also refuses `{actionPoints}` anywhere else: "for {actionPoints} turns" read right in Splash (2 AP, 2 turns), and no test saw it.
- **Answered** (2026-12-26; rules for A9, the records stay): GM7-66 Tide Ward (the Burning is the one debuff it takes), GM7-67 Wellspring (Mana for the HP that came back by a spell, a skill or an item; nothing for what was too much,
  for drains or for HP regained each turn).
- **Shown able to fail:** 46 spells with another meaning and the same numbers (one each: another target, moment, order, status, element …). `make-spells.sh` finds nothing wrong with them; `ItDoesWhatTheSurveyFound` names all 46 and no other.
  One number changed in each of the 46, twice with other numbers, and Lesser Cascade's 10% Mana: all named each time, no other. Seven places led to another number that is as large: `APlaceLeadsToWhatItsWordsAreAbout` names six, `AnUnusualCostIsInTheText` the seventh
  (Splash; not seen before the test was widened). `{hpBelow}` not found in a "more": `ThePlacesInTheTextAreNumbersOfTheParts` and the catalogue notice it. Twelve rules of the tests: eleven are noticed. The twelfth, a hold told as "held" whatever its record says,
  isn't, since the line of what lies inside the hold says the same word again. In the scripts: another limit of HP in the rule than in the text.
- **Run** (2026-12-26, CPU Vulkan, Debug, built at the commit of the packs): the spells' five classes, the known spells, the magic reference, the records' layouts and rules, the races' data, the battle's elements, the check of input and of
  mods' faults: 255 tests, all pass, those that compare `data.pak` too. And 34 more, all pass, over the committed packs: `GameCheckResultsTests` and `GameModsTests`.
  `make-spells.sh --check` finds nothing, `--self-test`: 118 of 118. Not run: anything else of `test.sh`, the engine's own tests.
- **Packs** made anew at the end: `data.pak` has all 138 spells beside the seven old ones, `game-results.json` goes with it. No other pack changed.
- **Not checked:** as for Basic and Fire: no rule plays the parts yet. I read each of the 46 records against its draft by hand and found none wrong. The order of the parts is held only for the hit (first).
- **A critic read Water:** the list had one point, in these notes only, none on a record or a text: the Water Elemental's old +25% HP does stand in its draft, in the "Now" line (mended below, "GM9, B3"). No data changed, so the packs are those
  of the commit before. Run after it (2026-12-26, CPU Vulkan, Debug): the spells' five classes, the known spells and `GameCheckResultsTests`: 65 tests, all pass; `make-spells.sh --check` finds nothing.

**Earth is whole too:** its 45 drafts (31 and 14); `heads/earth.json` is gone, 366 spells wait, 183 are whole. Stonecrust is one of the seven kept as they were.
- **How some are written:**
  - The order is the hit, its statuses, then stuns, lost Action Points and what lasts. The places in the texts lead across it (`{3.chance}`).
  - Mudslide: who is Soaked loses 1 AP for certain, who isn't by 30%; both ask how it was before the spell, so its own Soaked (last) makes nobody's loss certain. Two parts, one with `without`, one with `status`.
  - Seismic Crown: a sure Cracked, then a second one with a draw of its own (40%). "Crack it twice" says the sum of the two.
  - Turn to Stone: the hit, then `spell.hold` "stone" for one turn; as that ends, Cracked with 2 stacks for 3 turns (a trigger inside the hold). A boss resists 50%; if it does, a second part Cracks it at once (GM7-71, `resisted`).
  - The Greater Earth Spirit steps in for its summoner alone, only before weapons (`intercept-ally-attack-chance`, `onlySummoner`). The Earth Elemental's Armor is for its whole side, itself too.
  - Earthen Wall lies on the party (ranged attacks on each ally deal 30% less), not on the enemies, like Smoke Screen.
  - Taunting Stone's 15% is of every attack, a weapon's or a spell's, and of what spreads from one or comes back, and of what a status takes at a turn's start (GM7-77). Stoneskin's and Mountain Shelter's
    are of weapons' only.
  - Obsidian Pillar's barrier is 30% of the damage dealt; Granite Bulwark's Armor stays its 3 turns whether the barrier breaks or not.
  - Mountain Crusher's 15% a stack goes by the Cracks before the spell. The survey says "after the damage" of its own Cracks: all statuses come there.
  - In the record and not in the approved text: how much more Mountain Crusher (45%) and Faultline Burst (30%) can deal at most, World's Weight's "1% for every 2 Armor" (only "half again"), that the stuns of Quake Hammer, Meteor Spire
    and World's Weight last one turn (Knocked's too, whose rule line doesn't say it either; only Obsidian Spire's text does), that Meteor Spire's Burning takes 15% of the hit, and for how long 15 spells Crack, Chill, Soak, make Bleed or
    put Off-Balance (the exact list in `ATextHasTheNumbersOfItsRule`).
- **From answers:** Knocked says its 2 AP (GM7-47); Mudslide offers a duration (N10); the AP of Avalanche, Seismic Cathedral, Mudslide and Earthquake stay at 1 (GM7-7); Turn to Stone's boss (GM7-71).
- **Changed text:** Taunting Stone, "50%" for "half" ("Changed texts", below).
- **New in the scripts:** `stun(…)`; a number word may stand for the sum of several places, `<twice|2.stacks+3.stacks>`, where a status without stacks counts one (`whole.py`, `worded`); "task 10" is a name, no number; a summon's growth
  is read without its "(SP29 …)" too (the Stone Giant's row).
- **New in the tests:** words for stuns, stone, a second stack, a taunt, a charge for one kind of weapon, a barrier of the damage, what a summon does while it stands, more damage for each stack or for Armor, a loss of AP that is certain for some;
  each from the survey's row. The boss that is Cracked at once is the one line only the record has, and the test names it.
- **Asked** (marked in the parts files; the records are the same with each answer; Q1 and Q2 are rules for A13, Q4 one for A9, Q3 is Immolate's, above):
  - *GM7-74, Turn to Stone* on an enemy that can't be turned to stone again yet: the damage, and Cracked with 2 stacks for 3 turns at once, as a boss that resists (the user, 2027-01-01; only the damage was recommended). A13 builds it; its record needs the
    second case beside `resisted`.
  - *GM7-75, Turn to Stone:* the 3 turns in which it can't be petrified again count from the moment it is turned to stone, so the turn it loses is the first of them: one turn in three at most.
  - *GM7-77, "less damage" without a limit* (Taunting Stone, Water Prison; later Tomb Ward and Hallowed Refuge; more damage: Cursed Mark, Crimson Fury): of all damage, a Burning, a Bleeding and a poison at a turn's start too, for spells, classes and gear
    alike. Built on 2027-01-01 ("The answers of 2027-01-01, built").
- **Shown able to fail:** 45 spells with another meaning and the same numbers (one each: another target, moment, status, kind of attack, condition …). `make-spells.sh` finds nothing wrong with them; `ItDoesWhatTheSurveyFound` names all 45 and
  no other. One number changed in each of the 45, three times with other numbers: all named each time, no other. Ten places led to another number that is as large (Mudslide's two 30%, Turn to Stone's two 3 turns …): `APlaceLeadsToWhatItsWordsAreAbout`
  names all ten, and no other test fails. 21 rules of the tests, 20 noticed; the last one, that a stone Cracks "when it wakes" and at no other moment, is held by a second place that says for whom, so breaking the one alone changes nothing that is
  seen. Seven rules of the scripts: each stops the script or fails a case of `--self-test`, which has four more (122).
- **Run** (2026-12-27, CPU Vulkan, Debug). Over the new packs: the spells' classes, casting, augmentation, learning, the magic shops, the known spells, the magic reference, the records' layouts, races, items, the battle's elements and class
  triggers, the check of input and of mods' faults, `GameModsTests` (334 tests), and `GameCheckResultsTests` with the spells' parts in the battle (61): all pass. Before the packs, for Immolate's rule, every class with "Battle", "Spell",
  "Record" or "Old" in its name was begun: 1,614 passed and the one that compares `data.pak` didn't; I stopped it there (the rest were screens). `OldClassesTests` ran after that and pass. `make-spells.sh --check` finds nothing, `--self-test`: 122 of 122.
  `CommittedPackTests` of the engine (3) pass. Not run: the whole `test.sh`, anything on a GPU.
- **Packs** made anew at the end, in a commit of their own: `data.pak` has 183 spells beside the seven old ones, `game-results.json` goes with it. No other pack changed.
- **In the battle:** 29 of the 45 are cast whole already (step A8's rules; `GameSpellsCastTests` casts each, and only asks that something came of it). 16 wait and are refused: Obsidian Pillar (A9), Knocked, Rock Body and Seismic Charge
  (A10), Quake Hammer, Obsidian Spire, Meteor Spire, World's Weight and Turn to Stone (A13), the three summons (A14), Avalanche, Seismic Cathedral, Mudslide and Earthquake (A24).
- **Not checked:** what each of the 29 does in the battle was not compared with its text one by one (B2), nor how it feels. I read each of the 45 records against its draft by hand, twice, and found none wrong. Of the order of the parts only
  that the hit comes first is held.
- **A critic read Earth and Immolate's rule:** three points, all held. A Connected Balancer could let an ally fall by Immolate's loss, and share it when the bearer lost nothing: mended in the battle's rule, with a test (Fire, above). "Less
  damage of every kind" in the notes on Taunting Stone and Water Prison said more than the battle does: they said it as it was, and it was asked: since GM7-77 the battle does it. The list of what is in the record and not in the text lacked World's Weight's one
  turn and Meteor Spire's 15%; it lacked Knocked's one turn too. No record and no text changed, so the packs are those of the commit before.
- **Run after it** (2026-12-27, CPU Vulkan, Debug): the battle's classes, blows, items, weather, statuses, reactions, turns, skills, guards and minds, the old game's scenes, casting, all of the spells' classes, augmentation, the known spells and
  `DataPakIsWhatThePackerMakesOfAssetsData`: 646 tests, all pass. `make-spells.sh --check` finds nothing wrong and lists the open questions, `--self-test`: 122 of 122. Not run: the rest of `test.sh`, anything on a GPU.

**Wind is whole too:** its 46 drafts (32 and 14); `heads/wind.json` is gone, 320 spells wait, 229 are whole.
- **How some are written:**
  - The turn gauge is `spell.turn-meter`: a share of the whole gauge, up for "sooner", down for "later" (Backwind +40, Tempest −20). It comes after the hit and its statuses.
  - Deflect Missiles lies on the party (ranged attacks on each ally with 30% less Accuracy), not on the enemies, like Smoke Screen.
  - Razor Squall and Twister are one hit part with `strikes`; each strike draws the chance of their statuses anew. Tornado's four pick their enemy one by one.
  - Eye of the Gale and Calm Within let nothing lower the Speed (`speed-loss-immune`); Soaked and Chilled take hold without it (GM7-24). Calm Within also keeps Off-Balance out (`status-immune`), and ends none that is there already: its text
    says "nothing can unbalance", not "no Off-Balance" (compare Phoenix Mantle, GM7-61).
  - Fresh Breeze ends Soaked and Chilled, then everything that lowers the Speed (`cure` with `lowers`), then raises it.
  - Razor Gale's weakening is its stun (`hold` with `weakening`), Sky Rupture's its Evasion −30%.
  - Aerial Riposte answers each miss, not one a turn (Magic.md, "Told, not asked"), of whatever kind of attack (GM7-80).
  - The Storm Roc's "it flies" (Evasion +30%) is a part of the spell, as is what its hits do, so GM9 must not give them to the creature again.
  - In the record and not in the approved text: how much the Storm Roc evades (30%) and pushes back (15%), and for how long Sky Rupture, Twister, Tornado, Whirlwind, Gale Spear, Storm Front and
    the two summons put Off-Balance, Sky Scythe makes Bleed, Razor Squall does both, and Skyglass Spear stuns (the exact list in `ATextHasTheNumbersOfItsRule`).
- **Control Weather:** the note under it in its draft (WX4, WX10) overrules its rule line and its text. Its entry quotes that whole note in `later`, in the rule's place, with a name for each number; the text is new. The part is
  `spell.weather` with 15 turns; which weather the caster picks is no field, and all there are can be picked. The 4 hours and 30 km (GM7-13) stand in the text as numbers with their answer (`answers`), since no field has them.
- **From answers:** GM7-13 (above), GM7-24, GM7-10 (the two summons can't be learned before GM9). None of the eight spells of GM7-47 is Wind's; Quick Gust, Tempest Needle, Windwalk, Gale Spear and Storm Front say their cost in the approved text.
- **Changed texts:** Deflect Missiles, Control Weather ("Changed texts", below).
- **New in the scripts:** `later` and `answers` in `words.py`, read in `whole.py`. It stops when a spell with a later decision doesn't quote it to the letter, or also has a rule, `changed` or `added`; when one without has `later` or `answers`; when a number of
  the decision or of the new text is from nowhere, a place of the text fills nothing, or an answer isn't used. A stop names the decision's line in the draft. The name of a file between backticks is no number.
- **New in the tests:** words for the turn gauge, Accuracy, misses of spells and arrows, answers to a miss, a stun that is a breath's weakening ("(D)" in the survey), a summon's Evasion, no Speed loss, the weather …, each from the survey's row.
  `GameSpellsCastTests` draws 0 throughout, so whatever may happen does: Whistling Wind is nothing but a 30% chance, and the seed of before let it do nothing.
- **Asked and answered as built:** *GM7-80, Aerial Riposte* answers an enemy's spell that misses its caster too: "every attack that misses you" (a spell misses only through what makes spells miss, as Tempest Veil).
- **A number of the draft that doesn't fit:** Razor Squall's bracket says "33% per gust; two gusts, 70% in all"; twice 33 is 66. The power is the 33%, as approved; the 70 is left out with that reason.
- **Shown able to fail:** 46 spells with another meaning and the same numbers (one each: another target, moment, attribute, kind of attack, condition, sooner for later, a stun that isn't the weakening …). `make-spells.sh` finds nothing wrong with them;
  `ItDoesWhatTheSurveyFound` names all 46 and no other. One number changed in each of the 46, three times with other numbers: all named each time, no other. Six places led to another number that is as large: `APlaceLeadsToWhatItsWordsAreAbout`
  names all six, no other test fails. 26 rules of the tests broken in two lots (15 of the new words that no longer tell all, 11 others: the survey's "(D)", the headings, the lists, the creature's id, the draws of 0): each is noticed. Twelve rules of the
  scripts, one at a time: each fails a case of `--self-test` or stops it (136 cases now, all pass unbroken).
- **In the battle:** 22 of the 46 are cast whole already (step A8's rules). 24 wait and are refused: Suffocate and Aerial Riposte (A10), Eye of the Gale (A11), Calm Within (A11, A24), Razor Gale and Skyglass Spear (A13), the two summons (A14; what
  their hits do A10, the Storm Roc's push A24), Control Weather (A21), and for A24 Backwind, Deflect Missiles, Gale Step, Tempest, Skyward Rush, Pressure Vortex, Zephyr Execution, Skyfall Chorus, Tempest Veil, Crown of the Open Sky, Gale Rush,
  Whirlwind, Windwalk, Gale Spear and Storm Front.
- **Run** (2026-12-27, CPU Vulkan, Debug, over the new packs): the spells' classes, casting, augmentation, learning, the magic shops, the known spells, the magic reference, the records' layouts, races, items, the stock, the battle's elements, statuses, reactions,
  weather and class triggers, the check of input and of mods' faults, `GameModsTests` and `GameCheckResultsTests`: 540 tests, all pass, those that compare `data.pak` too. `make-spells.sh --check` finds nothing wrong and lists the open
  questions, `--self-test`: 136 of 136. `CommittedPackTests` of the engine (3) pass. Not run: the whole `test.sh`, anything on a GPU.
- **Packs** made anew at the end, in a commit of their own: `data.pak` has 229 spells beside the seven old ones, `game-results.json` goes with it. No other pack changed.
- **Not checked:** what each of the 22 does in the battle was not compared with its text one by one (B2), nor how it feels. I read each of the 46 records against its draft by hand, twice, and found none wrong. Of the order of the parts only that the
  hit comes first is held. That Control Weather's text agrees with what the map does can only be held once the map's cast is there (B4).
- **A critic read Wind:** one point, held. The comment on `speed-loss-immune` (`SpellEffects.cs`) still called GM7-24 a question to be asked. It says now what was answered: a status that lowers the Speed takes hold all the same, without the
  loss of Speed. No other comment that names a question of GM7 in the game, its tests or the scripts calls an answered one open. A comment has no test; the rule gets its test with the rule (A11). No record and no text changed, so the packs are those of the commit before.
  In `Docs/Game/Magic.md` three lines are older than the answers to GM7-23 and GM7-24: "Whether the other spells' shares and later strikes do too is GM7-23" (GM7-P9), "what GM7-23 and GM7-24 leave open" (A5, A6 in the steps' text) and the
  status line of 2026-12-25 and 26, "are still to be asked" (a record of that day; the line of 2026-12-26, "everything open answered", stands below it).
- **Run after it** (2026-12-27, CPU Vulkan, Debug): the spells' records, parts (also in the battle), kinds and drafts, each spell cast, and `DataPakIsWhatThePackerMakesOfAssetsData`: 89 tests, all pass. Nothing else was run again, since only a comment changed.

**Lightning is whole too:** its 45 drafts (31 and 14); `heads/lightning.json` is gone, 275 spells wait, 274 are whole. Call the Storm and Thunderbolt of Talos are two of the seven kept as they were.
- **How some are written:**
  - Shocked has no turns: it takes 2 Action Points of its bearer's next turn and ends with that (`battle/statuses/shocked.json`), so no part says how long.
  - Chain Lightning is three hits: on the target, then twice on one the spell hasn't struck yet (`another-enemy`, 70% and 50%), each with a Shocked of its own right behind it for whomever that hit struck. Chain Resonance is two: the target, then all others.
  - Static Cage lays Shocked on its bearer at the start of each of its next 2 turns. The 2 AP in its text are no number of the spell: they are read out of Shocked's own record (`status_record`), and the script stops when the two differ.
  - Storm Dominion stuns whoever was Shocked before the spell and ends that Shock; both parts ask the same. A Shock that its own hit has just caused (the reaction Electrocute) stays.
  - Capacitor waits on its caster alone, for the caster's turns, whoever of the side does the Shocking. That moment is new (`side-puts-status`, below).
  - Lightning Form's "20% less Mana" is +20 in the record (`spell-cost-percent` counts what is taken off).
  - Superconductor's link comes after its hit, which isn't shared (GM7-62); Static Field strikes after the enemy's spell (GM7-70): both are the order of the parts and the moment `casts`.
  - Grounding keeps a new Shock out and ends none that is there: "no Shock can take hold" (as Calm Within; compare Phoenix Mantle, GM7-61).
  - The Lightning Elemental's arc goes with every hit, of its spells too, as L7 (GM7-9) reads "every attack" for all summons; "each enemy it strikes" may be Shocked, so the second one too.
  - Thunder Maw's weakening is its stun (`hold` with `weakening`), Thunder Crown's and Storm of Ages' the Mind −20%.
  - In the record and not in the approved text: for how long Thunder Maw, Storm Burst, Thunder Judgment, Thunderclap, Thunderhead Verdict, the Storm King and Wrath Bolt stun (one turn), Thunderclap puts Off-Balance and Raging Storm Soaks (2 turns).
- **New in the engine:** the moment `side-puts-status` of `spell.trigger`: "its bearer or an ally of its, whoever that is by then, puts a status on somebody". With `puts-status` on every ally the Capacitor would lie on all of them, count each one's turns, and miss whoever is
  summoned later. It asks for a status, has an `other`, and goes by that status's good or harm for the ranks, all as `puts-status`. The record is in no release, so its first version changed in place. No rule plays it yet (A10). Thirteen moments now.
- **New in the scripts:** `status_record(…)` in `words.py`, a status as the game has it, beside `reaction(…)`. No rule of theirs changed.
- **New in the tests:** words for chains, Shocks turned into stuns, a field that answers spells, spells drawn, linked enemies, what a side's spells or Shocks set off, the cost of one element's spells, more damage for each spell of the element …, each from the survey's row.
  The survey has two things in one line three times ("70 % … / 50 % …"); `SpellSurvey` reads them as two.
- **From answers:** Electrocute says its 2 AP (GM7-47); GM7-62, GM7-69, GM7-70, L6 and L7 as above.
- **Changed text:** Lightning Rod, "50% less damage" and "20% of it" ("Changed texts", below).
- **Asked and answered as built:** *GM7-86, the Storm Elemental:* the bolt it is called for Shocks nobody; the approved text gives the 40% to its own attacks.
- **Shown able to fail:** 45 spells with another meaning and the same numbers (one each: another target, moment, attribute, kind of attack, condition, element, less for more, a stun that isn't the weakening …). `make-spells.sh` finds nothing wrong with them;
  `ItDoesWhatTheSurveyFound` names all 45 and no other. Two of the 45 had to be broken another way than first tried: Static Surge for all allies is refused by the engine itself, and the Storm Elemental's bolt was drawn onto all enemies.
  One number changed in each of the 45, three times with other numbers: all named each time, no other. Nine places led to another number of the spell: `APlaceLeadsToWhatItsWordsAreAbout` names eight, `AnUnusualCostIsInTheText` the ninth (Supercharge).
  31 rules broken in an overlay (14 of the new words that no longer tell all, 14 other rules of the tests, three of the engine for `side-puts-status`): each is noticed. Shocked with 3 AP: `make-spells.sh` stops at Static Cage.
- **In the battle:** 19 of the 45 are cast whole already (step A8's rules). 26 wait and are refused: Voltage Spike (A9), Capacitor (A9, A10), Electrocute, 1000 Seagulls, Static Veil, Static Surge, Volt Pike, Static Charge, Ball Lightning and Supercharge (A10), Static Cage (A10,
  A24), Static Field (A10, A13), Superconductor and Lightning Rod (A11), Grounding (A11, A24), Conduit Pulse, Thunder Maw, Storm Burst, Thunder Judgment, Storm Dominion, Thunderhead Verdict, the Storm King, Thunderclap and Wrath Bolt (A13), the two summons (A14; what
  their hits do A10).
- **Not checked:** what each of the 19 does in the battle was not compared with its text one by one (B2), nor how it feels. I read each of the 45 records against its draft by hand, twice, and found none wrong. Of the order of the parts only that the hit comes first is held.
- **Run** (2026-12-27, CPU Vulkan, Debug, over the new packs): the same classes as for Wind: 540 tests, all pass, those that compare `data.pak` and `OverTheCommittedPacks…` too. `make-spells.sh --check` finds nothing wrong and lists the open questions (GM7-74 to GM7-86), `--self-test`:
  136 of 136. `CommittedPackTests` of the engine (3) pass. Not run: the whole `test.sh`, anything on a GPU.
- **Packs** made anew at the end, in a commit of their own: `data.pak` has 274 spells beside the seven old ones, `game-results.json` goes with it. No other pack changed.
- **A critic read Lightning:** two small points, both held. No record and no text changed, so the packs are those of the commit before.
  - *Digits that hang on the game's data.* The "2 AP" in Static Cage's text are Shocked's own and no place follows them; only `make-spells.sh`, run by hand, held the two together. Two Basic spells have such digits too: Aether Verdict's 20% and 60% and
    Grand Resonance's 30% and 90% are Resonance's, times the spell's own factor. Those a change of Resonance did show already, by way of the survey, but no test said that the text is wrong then. Now one holds all three texts to the records (`SpellPartsTests.DigitsThatNoPlaceFillsAreTheGamesOwn`), so `test.sh` notices. It names every whole spell whose text has digits
    outside its places: the three and Control Weather (4 hours, 30 km, B4's). The README and the head of `make-spells.sh` name `battle/statuses/` beside `battle/reactions/`, and say to run `--check` after a change there too.
    Thunderbolt of Talos ("4 AP and 32 Mana") needs no line: as one of the seven it is held to the old game's record, text and numbers.
  - *`another-enemy` inside a summon's hits.* Its comment (`SpellPart.cs`) only spoke of whom "this cast" has struck; the Lightning Elemental's arc could have been drawn onto the one it had just hit. It says now: inside a part that waits for its bearer's hits, neither
    the one just struck (`other`) nor one that the parts in there have struck since. A comment has no test; the rule gets its test with the rule (A14). No other spell uses the word inside a part that waits (Plague will, at a turn's start).
  - *Shown able to fail* (in overlays, `SpellPartsTests`' 43 tests alone): Shocked with 3 AP fails only the new test, at Static Cage; Resonance with 12% or at most 40%, and Grand Resonance with the factor 4, fail it at just the spells they are about (and older tests of the class); four texts with digits of their own (Static Cage 1 AP, Spark
    "2 AP" for its place, Stormchain "at 50%", Control Weather 5 hours) are named all four.
  - *Run* (2026-12-27, CPU Vulkan, Debug): the spells' classes, each spell cast, the battle's elements, the records' layouts and `DataPakIsWhatThePackerMakesOfAssetsData`: 123 tests, all pass. `make-spells.sh --check` finds nothing wrong, `--self-test`: 136 of 136. Nothing else was run again, since beside
    the test only comments and the README changed.

**Changed texts** (asked as one list and approved, GM7-87). The approved words stay but where they would be untrue: seven by GM7-49 (digits where a rank changes the number), one each by GM7-48, GM7-65, GM6-64 and GM7-13 with GM7-19, seven by GM7-47.

| Spell | Approved | Now |
| --- | --- | --- |
| Mana Fracture | "it loses Mana equal to half of the damage" | "… 50% of the damage" |
| Spellward Dome | "the next enemy spell aimed at each of them deals half damage" | "… deals 50% less damage" |
| Prismatic Bolt | "a 30% chance to leave that element's status" | "… that element's status (Exposed for Holy)" |
| Combustion | "the rest of its burn is dealt at once, half again as much" | "… 50% again as much" |
| The First Flame | "their healing received is halved" | "… reduced by 50%" |
| Wellspring | "returns a tenth of its healing" | "returns 10% of its healing" |
| Taunting Stone | "drawn to them half of the time" | "… 50% of the time" |
| Lightning Rod | "for half damage, and a fifth of it returns as Mana" | "for 50% less damage, and 20% of it returns as Mana" |
| Immolate | "takes 3% of your maximum HP at the start of each of your turns" | "… of each of your turns, never your last HP" |
| Deflect Missiles | "enemy ranged attacks have 30% less chance to hit" | "… 30% less Accuracy" |
| Control Weather | "Choose Torrential Rain, Blizzard, Drought, Sunny Day, or Thunderstorm. The chosen weather lasts 15 turns or until replaced." | "Choose any weather. In battle it lasts 15 turns or until replaced; on the map it holds for 4 hours, 30 km around the place where you cast it." |
| Overcharge Cannon; Manastrike, Arcane Intercept, Fire Whip, Seablade, Knocked, Electrocute | | at the end: "This spell costs 5 AP."; "This spell costs 2 AP." |

**As the step was joined with A7:** Combustion's ranks raise only what it adds (`SpellRanks`, GM7-60), and "a" or "an" right before a place goes by the number that stands there, as "turn" and "turns" do (`SpellPlaces.Fill`): Cinder Flood reads "a 70% chance" and with a
rank "an 84% chance", Minor Firewall "an 80% chance" and "a 96% chance". 56 of the 138 texts have such a word. `AnArticleGoesByTheNumberBehindIt` holds it.

**Run** on the joined state with A9 (2026-12-27, CPU Vulkan, Debug; before the last mend, which changed a test, a comment and the README): the classes of battle, magic, saves, mods, items, forge, sessions, characters, classes and records' layouts, 1,283 tests, all pass. The last mend in the step's own tree: 123 of 123.

**For later steps**

- A11: `hits: 1` on `incoming-attack-damage-percent` (Arcane Intercept, Spellward Dome) means the whole next enemy spell; three missiles are one spell.
- A12: bosses can't be unmade (Axiom Lance): the record has no field for it.
- GM9, B3: the golem's Level 18 and about 200 HP; the Fire Spirit's Level 8 and 68 HP, the Fire Elemental's 25 and 225, the Greater Fire Spirit's Level (about 13) and HP; the Water Spirit's 3 and 50, the Greater Water
  Spirit's 13 and 133, the Water Elemental's 25 and 228. These HP are without what the old game's spells gave on top, and that falls away (Magic.md, "Told, not asked"): the Greater Water Spirit's +40% HP and +25% damage, and the Water Elemental's +25% HP,
  which stands only in its draft's "Now" line; the reworked line doesn't mention it.
- A9: whatever else hands on or shares a loss that leaves the last HP must hand on `leaves` with it, as `Soak` does for a Connected Balancer.
- A9: Tomb Ward and Hallowed Refuge need no mark: "less damage" without a limit is of all damage (GM7-77).
- A13: Water Prison's hold ends with the turn it takes, and the 50% with it. No rank lengthens it (Effect duration: "not stuns"), only its Soaked.
- A13: Turn to Stone's Cracked for a boss that resisted (`resisted`) comes after the hold in the list and asks for its draw. Today a status that follows a hit on the same target comes with that hit (`Battle.SpellParts.cs`), before any hold: the
  rule for `resisted` must take it out of that. `LaterSteps` holds the spell back until then. Its text doesn't tell that such a boss is Cracked.
- A24: Mudslide has two parts that take the AP, one for who was Soaked and one for who wasn't; only one of them can come for the same enemy.
- GM9, B3: the Greater Earth Spirit's Level 18 and 195 HP, the Earth Elemental's 25 and 300, the Stone Giant's 48 (its HP and Strength: GM7-25). The old +30% HP of the first two and the first one's +20% damage fall away.
- A10: Aerial Riposte's trigger (`missed`) has no `attackKinds`, so whatever misses counts (GM7-80). Every miss is answered, not one a turn.
- A11: `speed-loss-immune` keeps the Speed's loss away and lets the status itself take hold (GM7-24). A slow that lies there already when Eye of the Gale or Calm Within is cast must count for nothing while they last ("nothing can slow them").
  Three statuses lower the Speed: Chilled, Soaked and Frozen (−30%), which GM7-24 doesn't name. By the same rule Frozen stuns and Thaws as ever, without its loss of Speed. A test for A11: each of the three with the effect, laid before and after it.
- A13: Razor Gale's stun has `weakening`: what makes a Dragonkin's breath last longer counts for it, as for the lasting ones.
- A21: Control Weather's record says only its 15 turns. Which weather is the caster's pick, all of `world.weather`, as strong as the natural one (GM7-19).
- A24: the turn gauge's shares are of the whole gauge; Tempest, Whirlwind and Storm Front lower those the hit struck. Zephyr Execution's 2 AP come at once, up to what a turn starts with (Magic.md, "Told, not asked"). Tempest Veil has two parts, for spells and for ranged
  attacks, with one number in the text: ranks in Effect strength raise both alike.
- B4: the 4 hours and 30 km of Control Weather stand as digits in its text, not as places (GM7-13). The map's rule must hold to them (a test that compares the two), or give `spell.weather` two fields and the text two places.
- GM9, B3: the Wind Elemental's Level 25 and 190 HP, the Storm Roc's Level 50 and about 600 HP. The Roc's Evasion +30% and the push of its hits are parts of the spell: the creature must not have them again.
- A10 (Lightning): a Shock that Static Cage lays at a turn's start must take that same turn's 2 AP; one that is there already isn't added (one stack). Ball Lightning's strikes react like any hit (GM7-23); whether it strikes at the start of a turn the caster loses is that step's to look at.
  `side-puts-status` counts each enemy on whom Shocked takes hold, by whomever of the side and by the reaction Electrocute; not one who is Shocked already or immune. Allies who come later count.
- A11: a Lightning spell at all enemies strikes a Lightning Rod once, for half (L6). Superconductor: GM7-62, GM7-69.
- A13: Static Field after the spell (GM7-70). Thunder Maw's stun has `weakening`. Storm Dominion's stun and the end of the Shock both go by the Shock from before the spell; one that the reaction Electrocute lays with its hit stays. Who can't be stunned should keep the Shock, as with
  `Becomes` (nobody in the data is immune to stuns today; the record can't say it).
- A14: inside a summon's `hits`, `another-enemy` is neither the one just struck (`other`) nor one that the same parts have struck since (`SpellPart.AnotherEnemy`), its status goes to whom the arc struck, and an arc sets off no further arc. To test: with two enemies the arc always
  strikes the other one, with one enemy nobody. This line belongs into `Docs/Game/Magic.md` with the step. The Storm Elemental's bolt comes from it; the spell that summons it calls none, its own Lightning spells do. GM7-86: the bolt Shocks nobody.
- A24: Static Cage's no flight, Grounding's less Lightning damage.
- GM9, B3: the Lightning Elemental's Level 25 and 207 HP, the Storm Elemental's 50 and 409. The old +20% and +10% damage fall away.
- Magic.md counts twelve moments; they are thirteen with `side-puts-status`.
- The next elements: a spell whose rule a later decision overrules quotes that in `later` (Control Weather; no other draft has one today). New headings go into the lists of `SpellPartsTests`, and so does each place whose number the spell has twice (read its clause and what it leads to first).
  A kind of part that Basic and Fire don't have (holds, stuns, images …) needs its words in `SpellFindings`: take them from the survey's row, not from the record, or the test holds nothing. Creatures with old ids
  ("fire-spirit-mage-level-8") need their names there. The `{status}`
  phrase already reads 287 of the 288 status clauses of all drafts; Mudslide's "a Soaked one for certain" isn't one.

**Run after the critic's points** (2026-12-26, on the CPU Vulkan, Debug): the spells' five classes, the known spells, the races' data and the battle's elements: 78 tests, 76 pass, the two that compare `data.pak` don't.
**Run before them:** the spells' tests, the known spells, the magic reference, races, looks, mods, stock, towns, gear saves, minds, actor sheets: all pass but the two that compare `data.pak`. Not run: the whole
`test.sh`, the engine's own tests, and `GameCheckResultsTests.OverTheCommittedPacks…`, stopped after 13 minutes to free the machine (it reads only the committed packs, which A5 doesn't touch).

### Step A6: the spells' parts and texts, Ice (2027-01-01)

**Ice is whole:** its 45 drafts (31 and 14) are spells in the game's data; `heads/ice.json` is gone, 230 spells wait. The parts are in `Tools/Spells/parts/ice.py`, written by hand from each draft's rule line, read against it again word by word.
- **How some are written:**
  - *Frozen and Chilled are asked as before the spell* (Combat.md). Glacial Lance and Shatterstorm do 50% more to a Frozen one, then end its Frozen with `end-statuses` behind the hit. So it has its turn and no respite ("Thawed"): it was not thawed by time.
  - Glacial Eclipse has two parts for its Chill, one always and one at 40%, as Seismic Crown has for Cracked. Its second stack lasts 2 turns like the first.
  - Frost Nova's "one more stack" is one stack, which joins what is there: the third one freezes (the status's own rule).
  - Frost Prison and Glacial Silence lay Frozen on whoever was Chilled before the spell; The Unending Winter on everybody. It needs no `ignores` for the Thawed: their respite keeps off Chilled only (`BattleSpellHitsTests` holds it).
  - Frozen without turns has its status's own one turn; Frozen Tomb says 2. What it takes as it thaws is a trigger at the status's end, inside it.
  - Everfrost Spike: a Frozen target gets no Chill and one turn more. "A turn longer" stays words: no rank raises it.
  - Ice Shield is two parts for the same two attacks: 30% less damage, and a Chill for the melee ones among them (`when.attackKinds`).
  - Ice Mirror is `spell.images` with one image that two attacks or spells can strike, half the time each.
  - Ice Block and Cryostasis are holds (`ice`) with what lasts as long as they do inside; Cryostasis heals as the hold ends, then cures: the rule line's order, so a Withered ally gets 30% less of it (17.5% of their maximum HP, not 25%).
  - Frost Weapon is a charge for 2 turns, not for a number of attacks. Frozen Ground is a field whose Chill is drawn at the start of each enemy's turn.
- **From answers:** the Chill of Permafrost Torrent (N6) and that of the boss who resists Frozen Tomb (N8) last 2 turns (GM7-8). Who has two stacks already as the Ice Elemental comes freezes at once (GM7-110, built on the branch, 96cde8e2: a rule of the battle, the record is the same).
  Rime Spike doesn't Chill a Frozen one that it shatters (GM7-111): as built.
- **Changed texts:** none (`changed-texts.md`).
- **Left out**, with the reason in the file: the Ice Elemental's 273 HP (GM9), the old stun chance of The Unending Winter, Icicle Volley's "90% in all" (three times 28% is 84%; the power is the 28%, as approved).
- **New in the scripts:** the place `{more2}` (and `{most2}`, `{hpBelow2}`) is what a part's second "more" adds. Shatterstorm alone needs it: 50% more for the Frozen, 10% more for each stack of Chill, both of one hit. The game reads it in
  `SpellPlaces.InMore`, the script in `whole.in_part`. And `{status}` knows "a 40% chance to be **Chilled** (1 stack, 2 turns)".
- **New in the tests:** words in `SpellFindings` for what Ice does first (a longer status, one that is ended on a condition, a guard for so many blows, images, what comes as a hold ends, a field that only lays a status, stacks that freeze sooner, a boss who
  resists half the time), each from the survey's row. What only one side says stands in the exact lists with its reason. `TheFrozenShatter` and `TheUnendingWinterFreezesTheThawed` cast Ice's own records in a battle.
- **After the merge with A14** (the same day): the Ice Elemental by its own record stands in A14's lists (`BattleSpellSummonsTests`: 17 spells call somebody, its hits Chill at 40 % for 2 turns, its HP and hits grow), and `TheIceElementalsEnemiesFreezeAtTwo` plays what it holds:
  its own hit is the first stack, a friend's spell the second, and that one freezes; once it has fallen it takes three again; no second one while it stands. Ice's records and texts needed no change, by the answers of 2027-01-01 neither.

**Checked** (`SpellPartsTests`, as for the other elements): each number of a rule line is in the record and the text, no number of a record is from elsewhere; each record does what the survey's rows for Ice say; each text reads as approved; 19 places
with a number the spell has twice lead to what their words are about. What isn't so stands in the exact lists with its reason.
Shown able to fail, each break in the written records (`make-spells.sh` knows nothing of them): another one struck (41 spells), another status, element or number lowered (42), a condition left out, the hit behind the rest or another moment (33), each time
`ItDoesWhatTheSurveyFound` names every broken spell and no other. One number changed by one in 44 spells: all named. A shattered one left Frozen (three spells), 10% for 15% in Winter's Needle, three stacks of Chill in place of The Unending Winter's Frozen: the two
battle tests notice. Four places led to another number, two words changed, `{more2}` read as `{more}` in the game: noticed. In the scripts: `{more2}` read as the first, the first as the second, a missing second as the first, the new phrase's pattern: noticed
(`--self-test`: 139 of 139, three cases new).
After the merge: six breaks of the Ice Elemental's record and of the rule behind it, one by one (three stacks, its own side, 39 %, three turns, another status, the fallen still hold): each is noticed by `TheIceElementalsEnemiesFreezeAtTwo` or by A14's test of what a hit brings.

**Run** (the merged tree, Debug, CPU Vulkan, the model packs beside the data; not the whole suite): everything of spells, the battles' tests but those that draw the stage, the old games' battles, minds, `GameSession*`, shops of magic, records: 1,155 tests, 1,153 pass. Two fail because the packs aren't made here:
`SpellDataTests.TheGameHasTheSpellsFromDataPak`, `RaceDataTests.DataPakIsWhatThePackerMakesOfAssetsData`. `make-spells.sh --check` is clean, `--self-test` 139 of 139.

**A critic read Ice** (the same day): six points, one of a test and five of these notes; all held, no record and no text changed.
- *The order of a healing and a cure* was held by no test, here nor in the elements before. `SpellPartsTests.WhereTheOrderCountsItIsTheRules` names now, for every whole spell, each pair of parts whose order changes what comes of them: a healing and the cure beside it (Ocean's Mercy, Ocean Without
  Shores, Phoenix Renewal, Restoration Tide, Tideborn Refuge, Cryostasis: heals first; Purifying Spring: cures first), a Chill and a Soaked (Freezing Spray). An element to come with such a pair needs its line there, read from its rule line.
  `BattleSpellHelpTests.ACureBehindTheHealingComesTooLateForIt` plays both orders for a Withered one, with Purifying Spring's record and with the two parts of Cryostasis' (its hold is A13's). `BattleSpellHitsTests.WhatComesBehindTheChillMeetsIt` casts Freezing Spray at a Soaked one
  (two stacks, and Soaked anew) and Permafrost Torrent (its own Chill lasts 4 turns).
- Shown able to fail: two neighbours the other way round in every list of every Ice spell (not the hit), then the eight spells of the new list. The new test names all eight and no other spell; each of the two battle tests notices its own (Cryostasis, Purifying Spring, Freezing Spray; Permafrost Torrent with one
  turn longer in place of two). The loader itself refuses Frozen Tomb and Turn to Stone the other way round ("no part before it says how likely a boss resists it").
- `TheIceElementalsEnemiesFreezeAtTwo` stands one test further down now, so that it joins with the branch's `WhoeverHasTwoStacksFreezesAsItComes` (96cde8e2) without a conflict.

- Run after it (Debug, CPU Vulkan): everything of spells, the battle's statuses, reactions, elements and texts, the old games' casting, summons and turns, random play, the session's battles, records, races: 614 tests, 612 pass; the two of `data.pak` fail as above. `make-spells.sh --check` is clean and lists no open
  question, `--self-test` 139 of 139. (The wider run of 1,158 before it filled the machine's disk, which several sessions share: 13 failed, and those with a message but the two of `data.pak` say "No space left on device". The 614 were run again when there was room; `LookDataTests`, which Ice doesn't touch, was not.)

**Not checked:**
- *Where the order of two parts makes no difference* no test need see it, and for 11 spells none does: Everfrost Spike, Frost Prison and Glacial Lance (each part asks for the opposite of the other), Permafrost Torrent and Rime Spike (a spell's statuses come with its hit, wherever they stand in the list), Frozen Mercy
  (Burning lowers no healing), The Unending Winter, Winter's Embrace, and what lasts inside Ice Block, Cryostasis and beside the Ice Elemental. In the others the text's places or their words notice it.
- The Chill before the stun (Absolute Spear, Glacial Spear, Frost Form, Rimefang) is how every element has it (the hit, its statuses, then stuns). Whether that order counts is known when A13 plays stuns.
- How the 10 waiting spells play. The record of each draft was read twice by who wrote it, and once more against the drafts after the merge: nothing found.

**Taken from answers given for other elements, not asked again**
- Ice Shield: an attack with two weapons is one of its two attacks, both blows 30% less (GM7-93, GM7-101: two hands are one attack). Today the battle counts each blow that hits (`Held.Hits`, the `struck` trigger's `uses`): a rule for A11, the record is the same.
- Winter's Embrace: an ally who is Chilled already stays so; only a new Chill is kept off. This is the builder's reading, no answer of the user: its rule line and its text say "can't be Chilled", as Grounding's table says "can't be Shocked" and its text
  "no Shock can take hold", and Calm Within's "nothing can unbalance". These two end nothing that is there. Phoenix Mantle does, since its text says "no Burning" (GM7-61). The table of `New-07-Ice.md` says "no Chill" for this spell, in short. If it shall end a
  Chill that is there, its record gets an `end-statuses` more, and the text a word.

**Questions:** none open. A6-Q1 and A6-Q2 are answered (GM7-110, GM7-111).

**In the battle today:** the rules play 35 of the 45, the Ice Elemental among them since A14 (in the game it is refused all the same until B3 and GM9 bring its creature). Eight wait for A13 (Absolute Spear, Frost Form, Rimefang and Glacial Spear for their stun, Cryostasis, Frozen Ground, Frozen Tomb, Ice Block), two for A11 (Ice Mirror,
Winter's Embrace). `LaterSteps.cs` needed no change.

**For later steps**
- A13: *a Frozen that a spell lays itself must take the place of the Chilled beside it.* Today only the third stack does that (`Becomes`); after Frost Prison, Glacial Silence and The Unending Winter, which can be cast today, and after Frozen Tomb both stand side by side. Element-Statuses.md
  ("then its Chill ends") and Combat.md ("takes the Chill's place") settle it. An `end-statuses` in the records would be wrong: it would take the Chill off one who can't be frozen, too (GM5-34).
- A13: Frozen Tomb's last damage comes whenever its Frozen ends, also when it is shattered, melted or cured before its time: that is what the moment `ends` means. The boss's Chill (`resisted`) must not come with the hit before
  the draw is known (as with Turn to Stone).
- A13: Ice Block and Cryostasis need `hold` with `damage-immune` and `debuffs-wait` inside and a trigger at the hold's end: Cryostasis heals first, then cures, which a Withered ally notices (`ACureBehindTheHealingComesTooLateForIt` plays the two parts without the hold; play the whole spell there then).
- A11: Ice Mirror: an attack or a spell that strikes the mirror does nothing of itself to its bearer. The draft's words settle it ("a 50% chance to strike the mirror *instead*"); the nearest answer is GM7-103 (of a hit that is stopped nothing takes hold). GM7-102 is about
  what Arcane Reversal turns back and says nothing of images. Winter's Embrace's `status-immune`.
- GM9, B3: the Ice Elemental's Level 25 and 273 HP. The creature is `ice-elemental-level-25`.
- None of the numbers kept in "Numbers given out" was taken: Ice needed no new field and no new kind of part.
### Step A6: Holy (2027-01-01, unfinished)

Holy's 44 drafts that no other step has are written as spells: `Tools/Spells/parts/holy.py` (each from its draft's rule line), their files in the game's data, `heads/holy.json` gone; 184 spells wait (Dark, Nature, Death, Blood). `make-spells.sh --check` says nothing but its one open question, GM7-118. `BattleSpellHolyTests` casts a part of them.
**Not done:** the second reading of every record against its draft, the reading by somebody else, the breaks that show the tests notice, and the tests that fail (by name in `Docs/Status-2027-01-01.md`). Changed texts: none noted.

### Step A13: holds and fields (2027-01-01, unfinished)

- **Built, `Battle.Holds.cs`:** who can't act or can't strike (stun, water, stone, ice, fear, sleep), the turns they can't be held so again (`battle.effect.rest`), a boss who resists, what holds as long as a hold, a status or a barrier lasts and what happens as it ends, whom no damage reaches and whose debuffs wait
  (Ice Block, Cryostasis, Frozen Tomb, Water Prison, Turn to Stone, sleep and the gaze that makes one cower, `battle.effect.cowering`).
- **Built, `Battle.Fields.cs`:** a field lies over the whole battle (`battle.field`, in `battle.state`) for so many of its caster's turns. Nobody bears it, whoever comes later has it too, it outlasts its caster (another of that side counts it down), different ones lie side by side, and of the same one the longer turns and the greater
  numbers hold (GM5-8).
- **Not begun:** changed sides (Dominate, Puppet Strings), the bear's shape, the Shadow Clone. `LaterSteps` still refuses a cast of these, so no battle does a half of them.
- **Not done for what is built:** the reading by somebody else, the breaks, saves in the middle of every state, random play that casts these parts, how long it all takes with sixteen fighters. What a player sees and hears of a field and of a hold beyond its status is C4's and D2's.

### Step A7: a spell's numbers and its text (2026-12-26)

One function works out what a spell costs and does for whoever casts it, and one fills its text from the same numbers. Nothing asks for them yet: the cast (A8), the book, the tower, the
circle and the picker will. In `Game/Statventure.Game.Data/Magic/`:

- **`SpellNumbers.Of(spell, caster, known)`** gives the power, the Mana, the Action Points and the spell as this caster casts it: the same record, each part's chance, turns, share and amount raised by the ranks
  bought (`known`, A23's `KnownSpell`; none: without any). So whoever reads a part reads the raised one. The order is the one above ("One function for a spell's numbers"). Beside the parts stand the four numbers no part has a
  field for: what ranks add to a summon's HP, damage and Speed (A14 takes them), and the penetration of a charged weapon's added damage (A10).
- **`SpellCaster`** is whoever casts, as far as numbers go by it: the attributes, what race, worn things and artifacts make of spells, and what a battle adds. `SpellCaster.Of(sheet, context, items)` makes it from a sheet;
  `Battle.CasterOf(fighter)` (`Battles/Battle.Spells.cs`) is the same with the attributes the battle shows (R 11), with what lasts on the fighter and the weather, and with a focus. The artifacts' and the race's sums are the ones that were there
  (`ArtifactFold`, `RaceTotals`); new is what armour and weapons give (`ItemRules.Spells.cs`).
- **`SpellScope`** says which spells a percentage is for: element, element left out, the beginning of the name, tiers, kinds, summons only. A race, a worn thing, an artifact, a draught, a status and the weather all ask it, so one spell is the same spell to
  all of them (GM7-P7; R 14). An element is the same word there in any case.
- **`SpellText.Of(numbers)`** fills a description's places from the numbers.
- **`SpellRanks`** (two files) is what a rank is worth. Not public: only the numbers ask it.

**What a rank raises** (Spell-Augmentation.md, 5; read off the 549 approved offers, so that each word a spell offers raises something of it):

- Power, Mana and a summon's three are factors. **Chance**: every part's `chance` and the chance in 1000 of a sudden defeat, at most all. **Penetration**: each hit's, those without any too, at most 100.
- **Duration**: a turn more for everything that says its turns, inside another part too. Not a lost turn (`spell.hold`, "not stuns"), not the respite after it, not the turns a spell adds to a status that is there.
- **Strength**: the numbers of a lasting effect and what is added to them; a status's strength; the next spell's percentages; what is burned, moved, reflected, drawn, spent; a barrier from the damage; Mana by the maximum; a charge's bonus; and
  what comes again and again: healing by the maximum and a share of [X] at the start of each turn, what comes back at whoever struck. Not: a share of [X] otherwise (that is the power's), healing by the maximum at once, a drain, more damage
  on a condition, anything counted (stacks, uses, Action Points), a status's strength in a reaction.
- A number is raised without rounding (15 % by one rank: 16.5 %) and held to its field's limits. **Ranks in what a spell doesn't offer do nothing.** The user's answer GM7-45 has them taken off as the character opens, without a refund.
  A17 does that: with them goes their part of what was paid, each rank standing for the same part of it (`PaidSilver` is one sum, GM7-P15).

**The text.** "turn" or "turns" right behind a place goes by the number ("for 1 turn", with a rank "for 2 turns"), whatever the file says. What a status takes or heals each turn is shown times its strength. Sudden Heart Attack's
`{perThousand}` is a tenth of the caster's Luck with its ranks, a whole number as [X] was.

**Changed in what was there:**

- `BattleEffect.SpellPowerPercent` and `SpellCostPercent` have the limits of the effects they come from (A3 had found them passed over), and only two with the same limits take each other's place. Both stay at version 1 (GM7-P12): their layouts and
  the fixture `every-part` of `battle.state` were recorded anew.
- `RaceTotals` reads a race's `spell-power-percent` (below), and all limits of its `spell-cost-percent` (before: the name's beginning and the element; a mod's race with another limit had it for every spell).
- **A worn artifact's limits hold, all of them.** `ArtifactLoading` dropped five as the old loader did (the name's beginning, the lowest tier, "summons only", the kinds, the element left out), and `ArtifactFold` asked for the element and the highest
  tier only. So a mod's artifact with "summons only" gave its percentage to every spell, against its own field's help text; no artifact of the game has such a limit. Now the loading keeps them and the fold asks them. The old cases with such a limit
  (one crafted artifact in the fold, two of the loader's 127) are compared without them. A lowest tier that isn't 1 to 10, or a word that is no element for the one left out, is refused, as the highest tier and the element are.
- The old test's cases of a spell of tier 3.5 are left out: a spell's tier is a whole number.
- A draught, a status or a weather that writes an element with a capital letter ("Fire") meant no spell at all in a battle, though a race and an artifact that wrote it so worked; the same went for the spell damage somebody takes. Now one word means one element
  (only a mod's data could show it). "All" is every element in any case, and a name that begins with "all" is a name.
- `SkillPower.With(attributes)` is the base and the shares of two attributes, for a class's skill and a spell alike.

**Different from the old game, on purpose:**

- **A Dryad's Nature spells are 20 % stronger**, as its passive says. The old game never read it: found in GM2 (`Hero.md`, "Which side reads what"), which left it to the battle; settled here by the passive's own text.
- **Whoever is marked by the Kugelblitz pays**: its next turn's spells cost 50 % more, all through that turn. The old mark was gone as the turn began, so nobody ever paid. This follows from whole turns (GM5-16), and has a test of its own.
- The limits are asked of armour too, and an armour's power would count (R 14): no old item shows the difference.
- A power below 0 is 0 (one spell of a hero with next to nothing: −0.3, shown as −1).
- [X] is rounded to the nearest, but for the seven kept spells. **Those are told by `inCatalogue`: false**, there and in the old file.

**As in the old game, though it looks like a fault:** the Mana has no guard against the machine's binary fractions, as the power has. 25 Mana with 80 % off are a hair less than 5 there, so a Dragon pays 4 for Erode. For a Dragon it is six spells, each 1 Mana cheaper than the exact
number: Erode, Aether Storm, Dawnfire, Sky Rupture, Worldfire and Storm of Ages, the same six as in the old game's reference. The old numbers are kept because the formula is. Some percentages from 30 % on do it, and some that make a spell dearer; ranks alone never do (every Mana from 0 to 300 with every rank is a test).

**Checked** (`SpellNumbersTests`, `SpellRanksTests`, `SpellTextTests`; `RaceTotalsTests`, `BattleItemsTests` and the records' layouts):

- **The old game's 388 spells for 120 casters** (A1's `magic-numbers.json`: races, artifacts, forged and masterwork gear, two wands, one staff, 40 drawn at random; 21 are in battles). Each old spell is read by code of the test's own. 81 casters: every power and every Mana the old
  number. 39 are on a list with their reason and how many of the 388 are others, and the test fails if one of these counts changes: 30 have a class (A20; its attributes GM8), 3 are Dryads, 3 the attributes the battle shows (R 11), one each the streak (A8), the next
  spell's penalty (A10) and the power below 0. So a step that brings one of those rules takes its cases off the list. In all battles the caster's attributes are the old battle's.
- **The 904 approved values of [X]**, read from the tables in `Docs/Port-Tasks/12_Spell_Rework/` with the caster the tables state. (A4's test holds them to its drafts by the formula alone; once its files are there `SpellNumbers` can go over them.)
- **One person outside and in a battle with nothing on it**: 99 people, the 388 spells, with ranks and without: the same power and Mana. (The foe has few HP: a Lamia is stronger against one who has more than she does.)
- **Ranks**: each word's changes in a spell with every kind of part, as a list; all 62 kinds of lasting effect with each number 10 (45 are raised, what stays is listed); parts inside each kind that holds some and in Seasonal Magic's seasons; the ends (100, 1000, all of the
  Mana); ranks not offered change nothing.
- **Text**: the seven kept spells for 72 people read as in the old game, to the letter (501 texts); ranks shown; "turn" and "turns". Thunderbolt of Talos costs "4 AP and 32 Mana before modifiers": those two are digits in its text, for a place would name
  what the caster pays (64 of the 501 pay something else).
- **A worn artifact's limits**, through its file, the loading and the sheet: eleven effects, each with one limit and an amount of its own, for four spells.
- By hand: the order of the percentages, rounding, no number below 0 or past its end, each limit of a percentage, draught, mark, weather and focus, the Kugelblitz.
- **Run**, with the model packs beside the data: 1,973 tests of the game (spells, battles and their screens, races, items, artifacts, sheets, saves, record layouts, the mods and the mod check's shipped side): 1,972 passed. The one that didn't, `PickerScreenTests.ASaveThatCantBeWrittenSaysSo`, locks
  a folder and can't as root, which is who runs in the cloud. 111 rules broken one at a time (85 of the step, 26 of what was mended after): each is noticed. The figures and stills left out of that filter, `Statventure.Tests` but for the 50 that read the game's kinds, and any GPU: not run.

**Not checked:** that the 549 texts show what a rank raises. A5 and A6 write the places. Tried on the 54 spell files of A5's branch (the seven and the Basic ones, 177 offers; the trial isn't in the repo): each offer changes a number of its spell and each place is
filled. **For A5 and A6:**

- **Bloodbath and Arterial Ruin** say "6% of its maximum HP" in digits, and both offer Effect strength. That is Bleeding's own 3 % times the part's strength of 2: no part has the number, so `{maxHp}` finds none. With a rank the battle takes 6.6 % and the text would go on saying 6 %. They are the only two
  among the drafts. What holds with ranks today is `{strength}` ("bleeds {strength} times as fast"); the other way is a new place for a status's own share times its strength. Either changes an approved text or what a text may name, so it goes on the list of changed texts the user sees.
- Three Basic spells don't name what a rank raises: Aether Rupture and Aether Nova the amount of Exposed (strength), Arcane Overload its turns (duration). A rank there works, and its text stays the same. Where a text says a number in words ("a fifth of that") it is the same.

**Left to later steps:** the streak, Lament and who pays with HP (A8); the penalty on the next spell and what the next spell gets (A10); the classes' percentages, factor, elements and Action Points, companions' discounts, the storm's charges (A20): `CostFactor` waits for one of them. Frozen
Tomb's 2 turns still give way to Frozen's own (A3's note). `EffectWords` says only the element of a spell percentage: a mod's draught with another limit works by it but doesn't say so.

**Answered since:** ranks in "Effect strength" leave what harms the spell's own caster or side as it is (GM7-50) and Mana is exact (GM7-52), both against what is built here: mended at the start of A8; the seven kept spells are told by `inCatalogue: false` (GM7-51).
Bloodbath's and Arterial Ruin's "6%" gets a place of its own in A6, a status's own share times its strength: the approved words stay, the number follows the ranks (as GM7-49 has it).

### GM7-50: only what is good grows (2026-12-26)

"Effect strength" raises a number only if that is good for the caster's side: what helps on its own side, what harms on an enemy. What a spell takes from its own caster or their allies stays as its record says, and so does what it would give an
enemy. `SpellRanks.Strength.cs` goes by what a part does and for whom it is, number by number, never by a spell's name: `Battle.Harms(effect)` (`Battle.Applied.cs`) says whether an effect harms its bearer (what the battle itself says of it where it
puts it on somebody, a short list for the kinds that have no rule yet), `BattleStatus.Helps` whether a status does good, and `SpellPart` whose side a part's recipients are on, inside a trigger too.

- **Of the 549 approved drafts five offer "Effect strength" and take something from their own side:** Fortress of Stone, Stone Bastion, Crimson Fury, Immolate, Supercharge. Beside them Sanguine Bond's share grows: it is what the ally is spared, though the caster
  bears it. A test holds these.
- A caster has to know the statuses (`SpellCaster.Statuses`), or one that harms its own side would be taken for one that helps. `Battle.CasterOf` hands them over. **Whoever asks for a spell's numbers outside a battle (the book, the Tower, the circle: A17,
  C1, C2) must hand `BattleElements.Statuses` over too.**

### GM7-52: exact Mana costs (2026-12-26)

The machine's binary fractions made some of the old game's costs 1 too low (a Dragon paid 4 for Erode and pays 5 now). `SpellNumbers` rounds down only after nine places are kept (`Down`, `Exact`), the battle's share of a cost too, and everything a
cast works out goes by the same (powers, shares, "more damage if"). A healing is one sum, its share of the power, its HP, its share of the maximum and what it does more, rounded down once at the end. The 28 casters of the old cases where a cost differs stand by name in `SpellNumbersTests`, each with how many of the 388 old spells differ; each by 1 Mana.

### Step A8: casting (2026-12-26)

A fighter casts a spell it knows. In the game's own screens nobody can yet: the spells are handed to its battles with the picker (C3); until then `BattleRules.Spells` is empty there. In `Game/Statventure.Game.Data/Battles/`:

- **`Battle.Casting.cs`**: `WhyNotCast(spell, target, second)`, `Cast(…)` in the order of "A cast, in order", and `NumbersFor(fighter, spell)`, which is what the picker shows, what the refusals go by and what a cast pays and does.
- **`Battle.SpellTargets.cs`**: whom a caster can pick, whom each part reaches, whether a condition holds, what "more if" counts. New beside what skills had: random enemies (one draw for each strike), another enemy, the others, the most wounded (by their
  share of HP; of several alike the first), the most afflicted, a fallen ally or all of them.
- **`Battle.SpellParts.cs`**: hits, healing, barriers, statuses, their end, cures and lasting effects. A hit and its statuses go together in one `SpellTouch`, as the design says, for each target its own (`StrikeEach`).
- **`Magic/LaterSteps.cs` is the one place that says what is missing.** It lists each kind of part, each effect of a `spell.lasting` and each field or condition that no rule knows yet, with the step that brings it (A9 to A14, A21, A24; GM13 for two bosses' own parts). A cast passes such a
  part over, and `WhyNotCast` refuses a spell that has one (`SpellUnfinished`), so nobody can cast half a spell for the whole. Only the tests can (`BattleRules.PlaysUnfinishedSpells`, internal). A step that brings a rule takes its lines off; with the last line the
  file, the refusal and the switch go. `SpellKindsTests` holds that every kind is either played or listed.

**The refusals**, in this order; the first that holds counts, and nothing is drawn, paid or changed: the turn and a class's ban; the race's (Undead); not known; only for others; the target; the second target; no fallen enemy to use; no file for the creature
it calls (GM7-10); as many of that creature as may stand (the side's, whoever called them); unfinished; AP; Mana; HP. `BattleTexts.Cast` has a sentence for each.

**How a cast goes, where the table left it open:**

- **Misses** (the old rule: GM7-4 is B1's). First the one it is meant for: missed, nothing at all happens. Then everybody a hit for all or for the other enemies would reach, one draw each, before the first part. A strike at random draws its miss anew. Whoever is missed gets nothing else of the
  spell. One for many that does no damage asks nobody; one that is meant for one enemy asks for that one whatever it does.
- **Conditions and counts** are as they were before the spell (all of one spell's parts see the same battle); only "if it defeats" is asked as it is now.
- **A status** comes with the last hit or healing before it that is for the same one; several without a hit come together with the first, so they set off reactions once. A status for the caster after a hit is a share of all the damage so far.
- **"More damage if" adds up with the reactions'** (GM7-P8), also in the outlook (`SpellTouch.DamagePercent`), which knows too when a status is a share of an earlier hit (`ShareOf`).
- **Whatever a spell does for an ally**, its element does to them what it does (any Water spell puts out their fire).
- **What lasts** goes by the spell (`spell:<id>`), so the same spell cast again takes its own place and no more, and one that is less (another caster's, or with fewer ranks) leaves what is there (GM5-8). `IsWorse` (`Battle.Applied.cs`) decides it: of two the larger, with its own
  turns, also where the other would last longer; of two alike the longer. Every number of the effect counts, whatever it is called (the HP and the Mana of each turn, a chance to taunt, the share an Undying one heals), and the hits it has left count as its turns do. Of several numbers it is
  less if one is and none is more; with one more and the other less the newer one comes (ranks raise both, so only a mod's spell can do that). A duel and a guard keep the rule they have from GM5: the newest holds.
- **HP as a price**: refused at 1 HP, else at most down to 1. It is no hit: no barrier pays it.
- **Lament**: what is for the one target goes to the second too, with a miss of its own. What the caster gets from the spell itself comes once.
- **The row** (Lesser Cascade) goes on over attacks and turns; only another spell ends it. A missed cast counts.
- **Wheel of the Year** is cast in its first season, as in the old game, until a boss turns them (GM13).

**What is told:** `SpellCast` ("You cast Fire Bolt (12 Mana, 3 AP)."; an enemy "casts a spell."), `SpellMissed`, `SpellCarried` ("Lament carries Fire Bolt to …"), `SeasonTurned` for the Wheel. The stage plays a cast as a skill until C4.

**Changed against the design:** `SpellCast` is told before its price (steps 3 and 4 the other way round), as a skill's use is, so the story has cast and price in one sentence. `WhyNotCast` asks for no weather yet (A21). Barriers and named statuses ended came from A9 to here.

**Changed in what was there:**

- **Frozen Tomb's two turns win over Frozen's own one:** a spell that says its turns has them, also for a status with `fixedTurns`; without any the status's own hold (reactions, the third Chilled).
- `CureUpTo` can take the newest first, some statuses before others, or only what lowers an attribute.
- `FighterTraits.CastsDespiteRace` (the old "unliving caster") and the file an enemy is made from (`calledAs`, until now a summon's only) are there for spells that only some cast.
- **A saved battle with somebody who knows a spell could not be opened** (A23's): the check of the numbers of a saved battle didn't know the kind of number of the Silver paid. Found by the test of a row in a saved battle, mended.
- **Numbers given out:** `battle.traits` 14, `battle.tally` 10, 11 and 12. None in `battle.effect` (next free 47), `battle.fighter` (24) and `battle.state` (13). All stay at version 1 (GM7-P12); four layouts and the fixture `every-part` were recorded anew.

**Of the old mistakes** these are mended: R 1 (no miss goes by a spell's element), R 2 (whoever is missed gets nothing of it), R 12, R 13, R 16, R 17, R 30.

**Checked:**

- **The 250 old scenes of A1 (`magic-casting`), draw by draw** (`OldCastingTests`): refusals, prices, misses, damage, healing, cures, what lasts, the row, Lament, turns and the numbers of everybody after each step. **113 go to their end, 790 steps, 335 casts, 33 refusals.** The other 137 are followed to where
  the port parts from them and stand by name and step in the test, by why: A9 (20), A10 (13), A11 (7), A12 (7), A14 (2), A15 (14), A16 (1), A20 (7), A21 (12), A24 (4), B4 (7), C2 (2), GM9 (2); mended on purpose 11 (R 1, R 2, R 16, R 17, GM5-16, GM7-P8); and 28 with what no spell of the port does any more. A step that brings a rule has to take its lines out, or the test fails.
- `BattleCastingTests`, `BattleSpellPartsTests`: every rule above by itself with small spells made for it; a refused cast leaves the battle the same in every field and takes no draw.
- **What lasts** (`NothingASpellPutsOnSomebodyIsMadeWorseByTheSameSpell`): each kind of effect that has a rule, by each of its numbers and both signs, 61 in all: the weaker after the stronger, the stronger but shorter after the weaker, the shorter after the longer. A kind a later step
  brings is tried by itself as its line leaves `LaterSteps`; one without a number has to be named there.
- **The game's own spells** (`GameSpellsCastTests`): of the seven kept only Thunderbolt of Talos and Wheel of the Year are whole today; Vulcanic Charge waits for A9, War Horn and Imp Retinue for A14 (Imp Retinue for A24 too), Call the Storm and Stonecrust for GM13. Every spell of the catalogue, also one that is added, is cast whole or refused with
  the step it waits for. What waits is passed over as if it weren't there: every spell, with its own such parts and with six others put before and behind each of its parts, tells the same events as the rest of it alone.
- **A5's spells tried** (145 files as they stood, copied, nothing kept of it): both tests of `GameSpellsCastTests` hold for all 144 that can be read. 79 are whole and were cast and read beside their texts; the 65 others wait for A9 (24), A10 (21), A14 (9), A11 (8), A24 (8), A12 (4), A13 (2) and GM13 (2), some for two or three
  of them. One can't be read here yet (Combustion: a new field of A5's).
- `magic-casting-uniques` (41 cases) isn't followed: its casters are made from the old enemies' files, which are GM9's. That only those a spell names can cast it is held by `BattleCastingTests`.
- A battle saved in the middle of a row goes on alike (`ARowGoesOnInABattleThatWasSaved`), and the random play of the battle's rules (`BattleStatePlayTests`) casts six spells with every part that has a rule, saved and opened before every action, under every weather too.
- **166 rules were broken one at a time** (26 of the ranks and the costs, 140 of casting): 165 are noticed. The one that isn't can't be (see below). Most were built once behind a switch and tried in one run, which took 7 s where a
  build for each took a minute.
- **A critic's four findings** are mended and in the texts above: a weaker cast made HP and Mana each turn, the damage taken from attacks and a taunt weaker, and a stronger but shorter one did nothing; a healing with "so much more if" was rounded down twice; the outlook didn't know
  a status that is a share of an earlier hit; and the test of what waits couldn't fail.
- **Run:** `Statventure.Game.Tests` in parts, with the model packs beside the data. On the final code: every test of the battle, the classes, the spells, the items, the old scenes and the random play (1,470), the 28 classes that a restart of the machine had cut
  off (775) and `GarmentReferenceTests` (138): all passed but two pixels of its `shield-buckler-roundtable`, known on this machine. The others on the code before the critic's mending, which they don't touch: one failed,
  `PickerScreenTests.ASaveThatCantBeWrittenSaysSo`, known too (it makes a folder that can't be written to, which doesn't hold for root).

**Not checked, not there:**

- `Statventure.Tests` (no file of `Engine/` has changed), a GPU and Windows.
- Nobody has cast a spell in the game's own window (C3), so how a cast looks and sounds is C4's. The tests' random player of the screens presses what is there and can't cast before C3; the random play of the rules does.
- **Lament and a taunt:** when both targets are drawn to the same enemy, it is struck twice, as in the old game. A15's "never the same target twice" changes that; what becomes of the Mana paid for the second is open there.
- **For A9:** any Water spell ends an ally's Burning already, also where only a barrier or a lasting part lies on them (`Battle.SpellParts.cs`, `Play`). Tide Ward's cure doesn't count that Burning as its one debuff yet (GM7-66): the element ends it first, then
  the cure takes another. Nobody can cast it before A11.
- `SpendStatus` has `MorePercent` since the merge with A5, and only what is added grows (GM7-60).
- `SpellRanks.Amounts` asks for a second number of an effect apart from its first; no effect there is gives another answer for the two, so no test can tell (one mutation for that survives).
- What makes a Dragonkin's breath last longer (`weakening`) is a class's (GM8): a Dragonbreath weakens for the turns its record says.
- Echo Bell, Impshield, the Forked Rod, Siren, Transformer and Golden Apex on spells are A15's (Lament and the Harpy's luck are in); interrupts A22's; use outside a battle B4's.

### Step A9: what goes by the damage, healing and what is taken (2026-12-27)

Every kind of part and every effect that waited for A9 has its rule. In `Game/Statventure.Game.Data/Battles/`:

- **`Battle.SpellHits.cs`**: what a hit has beyond its size and what comes of it. The element its target resists least; statuses of the hit's element; drains; Mana burnt or stolen; a status that lasts longer, starts its turns again or is stronger; a status
  spent; good effects ended or stolen; an attack with the weapon in hand (Vulcanic Charge).
- **`Battle.SpellHelp.cs`**: what a spell gives. Healing, barriers and Mana by its power, by a maximum, by the damage it did, by the HP its caster paid and by what a healing had too much; Mana handed on; what a cure counts as done (Tide Ward); the Mana
  healing brings back (Wellspring).
- **What lasts** (`HealingManaPercent`, `HealingDisabled`, `DamageLifestealPercent`, `WeaponLifestealPercent`, `TurnStartMaxHpLossPercent`) is a `BattleEffect.Held` as A8's other ones and is asked where a class's or an artifact's own is (`ClassEffects<T>`).
- **A status remembers the turns it came with** (`BattleEffect.Status.Turns`), so that Quick Spark's and the others' "starts again" knows them. Of two joined those of the longer count.

**How it goes, where the drafts left it open:**

- **Everything of a spell goes by the hits before it in its list**, all of them, on everybody: a healing of a share, a barrier, a drain, a hit that is a share of a hit. A drain's condition and burnt Mana ask each one struck for what they themselves lost. What barriers
  took is no damage done, as everywhere.
- **A share of nothing is nothing**: no healing, no barrier, no hit, and the element does nothing to them either (a hit that missed washes nobody). A barrier by the spell's power is 1 at the least.
- **A hit that is a share of a hit** has the caster's bonuses in it already, so it gets none again (GM5-9); the target's resistance and what it takes more or less still count.
- **The least resisted element** is found once for each target as the first hit asks for it, among the twelve, one draw always (also when only one is the least). All of the spell that goes by the hit's element uses the same: the hit, its reaction, its status.
- **A status of the hit's element** is the one the element is known by (Holy: Exposed, GM7-48); of an element without one, none.
- **The First Flame's Burning** on somebody who resists Fire wholly is a quarter of what the hit would have done without that resistance, everything else of it as it is (GM7-63).
- **"Ignores barriers"** passes by them for that one hit; they stay as they are. What saves a life and what spreads damage counts as before.
- **A drain** heals as any healing does: an enemy regains a fifth, what lessens healing lessens it (GM5-6). One sum for all it struck, rounded down once. The caster's element does nothing to the caster by it.
- **Vulcanic Charge**: one attack on every enemy, each with its own draw for hit and critical hit and its own guard who steps in, as a skill's sweep; whom it hits also takes half of the weapon's power as Fire, through Armor and resistance. A drain in such a spell would count
  the Fire alone (no spell has both).
- **A spent Burning** takes all the HP it had left to take, half as much more (GM7-60), with no resistance between, as a reaction that does so; barriers soak it, as they do a burn's. It heals nobody but the bearer of a Bloodmoon Chalice (GM5-18).
- **A lengthened or doubled status** is the same status: whoever put it there stays its owner. "Starts again" never makes one shorter; one that nothing would change isn't told.
- **A buff that a spell ends or steals** is what a class's skill can take today (GM5-65), the newest first (GM7-P10). Stolen, the caster has it for as many turns as were left, what comes after it goes along (an elixir's hangover), and it never makes a better one worse (GM5-8).
  Since GM7-81 a spell takes everything helpful ("The answers of 2027-01-01, built").
- **What a healing had too much** (Mending Spring) goes on by its own size, before anything made it larger or smaller for the first one, so that the second one's own bonuses count once: 1000 on somebody who needs 300 and takes twice of any healing leaves 850. A barrier of the
  surplus (Ocean's Embrace) takes what really was too much.
- **Wellspring** counts the HP that came back by a spell, a skill or an item (GM7-67), also those a Connected Balancer handed on. Not: what was too much, drains and life-steal, Blessed, HP of each turn, and what a class's passive heals by itself.
- **Tide Ward** (GM7-66): the Burning its Water puts out is the one debuff it takes, if there was one; else another goes. A cure that doesn't name the Burning first takes its own beside it.
- **A cure says that it found no debuff** only of somebody the same spell hasn't rid of one already: not under Purifying Spring of an ally whose Burning the water has just put out, nor after a part that ends named statuses (Fresh Breeze).
- **Who can't be healed "for 2 turns"** isn't for two whole turns of theirs, and what heals them as a turn starts comes before anything ends: the start of the third gives them no HP yet.
- **A Battle Standard** takes no part of a healing that is shared out and is never the most wounded ally (GM7-85), as a Connected Balancer passes over it. What heals every ally heals it too.
- **Immolate**: the HP go at the start of the caster's next three turns, and the debuff can be cured; the spell's power stays. That it never takes the last HP is commit 22af89b5's, and both merge without a conflict.
- **Lament** carries what was carried before: the hits and what they put on the target, and since GM7-82 what the caster or another ally gets by it, once for both targets together.

**What is told:** new is `NothingToDispel` ("Oblivion Needle finds no buff to end on Bandit Captain."), only where no hit went with it. Burnt Mana: "Mana Burn burns 40 Mana from Bandit Captain."; stolen: "Dark Siphon siphons 12 Mana from Bandit Captain.", with ", of which you gain 5"
where the caster had no room for all; handed on: "You give 39 Mana to Mira Fenwick, who gains 46."; who can't be healed: "Bandit Captain can't be healed for 2 turns."; a buff ended: "Oblivion Needle unravels Bandit Captain's Battle Cry.";
one stolen: "Umbral Hook steals Bandit Captain's Battle Cry: you have it for 2 turns.", or "… you have it now." where no number of turns ends it. The event is `EffectDispelled` with `StolenBy`, and the story takes the thief's `EffectBegan` right after it into the
same sentence, so that what the effect's first source says (a Rallying Banner Pin's "… and every ally gain …") isn't said of the thief, and a source that says nothing (a smoke trap's, a weapon's) is told too. Several effects of one source are one sentence, stolen or ended. A
thief who has a better one already is told nothing of having it: "Umbral Hook unravels …".

Their rows are in `Combat-Log.md`, "Spells".

**Changed against the design:** barriers and `EndStatuses` were A8's already. The table "Files that take turns" needs nothing more: no field of `battle.fighter`, `battle.state`, `battle.traits` or `battle.tally` was needed.

**Changed in what was there:**

- `Heal` is `Healed` with what came of it (what came back, what the Balancer's allies got, what was too much); `HealAs` is the way of a spell, a skill and an item, on which Wellspring counts.
- `BleedFor` gives what was paid. `HelpWith` gives what came of the healing.
- `CureUpTo` can be told that something is gone already (`relieved`), and an `EffectDispelled` whose doing takes it for itself (`StolenBy`).
- `EndsAfter` of HP lost each turn: they go at the start of each of the turns it says, as a burn's.
- `OldScenes` reads an old guard's owner and spikes.
- The oracle's scenes can give a creature other classes (`scene.cjs`).

**Numbers given out:** `battle.effect.status` 5 (`turns`), the layout and the fixture `every-part` recorded anew, version 1. Of A9's numbers in `battle.fighter` (24 to 27), `battle.state` (13), `battle.traits` (15, 16) and `battle.tally` (13, 14) **none is used**: they are free.

**Checked:**

- `BattleSpellHitsTests` and `BattleSpellHelpTests`: by hand from each draft's sentence, the spells of Basic, Fire and Water by their own records with a power of 1000, a sentence of another element's draft (Scarlet Surge, Permafrost Torrent, Hemorrhage Halo, Hemalock,
  Crimson Renewal, Eventide Absolute...) by a spell made in the test.
- `OldVulcanicChargeTests`: the old game's Vulcanic Charge draw by draw, 7 scenes, 26 steps, 10 casts, by a new module of the oracle, `magic-casting-charge` (reference `magic-casting-charge.json`). It is magic-casting-uniques' seven scenes with the Ram as a Soldier and a Great Beast of
  a level without Battle-Hardened and Beast Claws: the first goes by another rule in the port (GM5-5), the second isn't in the tests' translation of the old classes. One scene, in which the Ram falls on the way, parts there: a caster who falls does nothing more (GM5-7, R 30).
- `OldCastingTests`: 131 scenes go to their end (113 before), 870 steps, 373 casts. The old life-steal, healing and cure scenes that waited for A9 are among them, or part for a reason that has a name.
- `BattleStatePlayTests`: the random play casts five more spells, which have every part of A9, saved and opened before every action.
- Every spell of the game with a part of A9's was cast once and what the story tells read beside its text.
- 132 rules broken, each noticed (111 as the step was built, 21 as a critic's points were mended). 26 of the first 111 weren't at first: the tests for them were written then (a weapon's attack as an attack like any other, a caster who falls on the way, whom it struck, an element that hurts more, a joined status's turns, Lament with a price in HP and others).
  Two lines that nothing could notice were dead and went.
- The tree merges with `22af89b5` and with `1e7165ff` (the Earth and Wind spells) without a conflict, builds, and passes these tests but the one that compares `data.pak` with the records, whose pack isn't made anew yet. The mends after that merge with `d97f2b70` (Lightning's spells too) without a conflict; that wasn't built.

**Run:** all test classes of `Battles/` and `Magic/` with `BattleStoryTests`, `MagicReferenceTests`, `OldGameReferenceTests` and `LibraryRecordLayoutTests`, on the CPU Vulkan, Debug: 888 of 888; with the figures' packs `StageEffectsTests`, `BattleLogTests`, `BattleTextsTests` and `BattleShowTests`: 97 of 97. Not `Statventure.Tests` nor the rest of the suite.

**Asked and answered on 2027-01-01:** GM7-81 to GM7-85, built then ("The answers of 2027-01-01, built").

**Not checked:** on a GPU, on Windows, in the battle's screen but for the story's sentences; how the numbers balance; Link's share of a hit (A11's; GM7-62 needs nothing of A9).

**For later steps:**

- A10: what goes by the damage reads `Casting.Dealt` and `DealtTo`, what goes by a price `Casting.Paid`: a charge or an answer that plays parts gives them a `Casting` of its own.
- A11: Tide Ward's cure is whole; its ward against the next debuffs isn't.
- A14: `Mana` by the bearer's maximum HP (`BearerMaxHpPercent`) waits for summons, now said in `LaterSteps`.
- A24: Crimson Fury's 20 % more damage; its drink works.

**What Basic, Fire and Water still wait for** (100 of 140 are whole):

| Step | Spells |
|---|---|
| A10 (12) | Mana Focus, Flame Blade, Power Shot, Manastrike, Burning Cloak, Arcane Infusion, Glyph of Exposure, Life Current, Arcane Cataclysm, Phoenix Ward, Null Star, Recursion |
| A10 and A11 | Prism Aegis |
| A10 and A13 | Burning Ground |
| A10 and A14 (7) | the summons: Water, Fire, Greater Fire and Greater Water Spirit, Mana Golem, Fire and Water Elemental |
| A11 (6) | Tide Ward, Bubble Shield, Cauterize, Arcane Reversal, Sunfire Brand, Eternal Spring |
| A11 and A24 | Phoenix Mantle |
| A12 (4) | Flame Rebirth, Wings of the Phoenix, Phoenix Renewal, Axiom Lance |
| A13 | Water Prison |
| A14 | War Horn |
| A24 (6) | Elemental Screen, Smoke Screen, Swirling Eddy, Undertow Spear, Aether Severance, Drowning Depths |

### Step A10: what waits for a blow, a turn or a spell (2026-12-27)

A spell can leave three things waiting now: a charge on a weapon, what the next spell gets, and parts that wait for a moment. All kinds that waited for A10 have their rule. In `Game/Statventure.Game.Data/Battles/`:

- **`Battle.SpellCharges.cs`**: all of it. What waited plays its parts by the same way a cast does (`Battle.SpellParts.cs`), with a `Casting` of its own that knows its `Moment`: whom it waited on, the other one, the kind of blow, whose spell it was.
- **`BattleEffect.Magic.cs`**: the three kinds `Trigger`, `Charge` and `NextSpell`. Each has the spell's own part, its numbers raised by the ranks, and the numbers of the cast (`battle.cast`: element, power, Mana, penetration), so that what comes later goes by the cast and not by what became of its caster.
- **The moments** (`AtMoment`), each called at one place: a turn's start (`Battle.Turns.cs`), an attack or a spell that strikes (`Answer`: the striker's hit, then the answer of the one struck), an attack or a spell that misses, HP lost (`Battle.Health.cs`), a status put on somebody (one's own, and one of the
  whole side; `Battle.Statuses.cs`), a spell cast, somebody healed, an attack made. That somebody falls is A12's, and refused with that name.

**How it goes, where the drafts left it open:**

- **A charge** is with each attack of the bearer's that hits, the off hand's for its share (GM7-93), for the weapons it names ("unarmed" is a quarterstaff too, as with all that is for the unarmed). What it adds is a spell's damage of the spell's element, resisted as that and not stopped by Armor, never critical; the
  "ignores 35 % of the Armor" is the blow's. It reacts as a spell's hit does (GM7-90), but sets off no trap, and nothing that waits for a hit answers it: it is a part of the blow. What the one struck wears against spells does what it does, as in the old game: a Hexbane Coat sends a quarter of it back, a Stormcatcher Coil feeds on it.
- **What is meant for one hit is the blow's alone** (told, not asked: the old game's way, where the blow had used it up by then): World Ender's and World Saver's next attack, a Spell Rune Trap on a shot, "half of the next hit" and any ward for so many hits. What the charge adds neither gets nor uses it. So what is shown before an attack is what strikes.
- **A hit uses it, a miss keeps it.** An attack on several is one attack: each of them takes what it adds, and it is used once. A blow that fells its target has used it. Attacks a skill makes count like any other, whether it makes them as it is used or as it ends.
- **"Of the attack"**: a status's share is of the blow and what was added (Flame Blade, GM7-64). A drain in a charge goes by what the charge added (Wounded Claw's "a quarter of it"). What heals by "their weapon attacks' damage" (Bloodbrand, Crimson Pact, a class, armour, a Vampire's Fang) goes by the whole attack (GM7-100).
- **An answer** is given by whoever was struck, in their name, also when its caster has fallen: a ward on the whole party is everybody's own. What heals or feeds somebody at a moment is its caster's doing, its bearer's own once that one has fallen. What lies on an enemy is its caster's always.
- **An answer always arrives**: it has no miss and no reaction, and nothing that waits for a hit answers it (GM7-23, GM7-P9). To the attacker it is an enemy's spell that strikes them, as in the old game (and as Rootbark's autumn): the traps they have laid go off, their Hexbane Coat sends a quarter back, their Stormcatcher Coil feeds on it. A toll
  is a loss and sets off none of that. None sets itself off again while it plays, so two who both answer end after one round each.
- **A miss is answered once for an attack**, after both hands: only if neither hit (Aerial Riposte's "every enemy attack that misses you"; GM7-101). In a sweep whoever was missed answers. (The Fencer's own riposte is as before: at each blow that misses, once a turn.)
- **Who falls by an answer to a miss** does nothing more (GM5-7): a spell on several draws and tells no miss for those after, neither as it begins nor at a later strike.
- **A later strike of the spell's own** (Arcane Cataclysm, Null Star, Ball Lightning: at the start of the caster's turns) is a strike as the cast's: it can miss, sets off reactions and is answered.
- **At an enemy's turns** (Suffocate, Volt Pike) it is a toll as Burning's: as large as the spell's hit would be by then, resisted, soaked by barriers, no strike, and it goes on when its caster has fallen (GM5-7). A cure takes it.
- **A status already there** as strong and as long isn't put on somebody once more, so a Capacitor gets nothing of it.
- **"So many times"**: of all (`uses`) or in one of the bearer's turns (`usesEachTurn`).
- **The next spell** is the next one its bearer casts, also one that misses or is for nobody; one for an element waits for a spell of that. Its better power and price are in what the caster is shown. Several that wait all go with it.
- **Recursion** casts the spell a second time at once: for the same one, for nothing, with draws of its own, asking how everybody is anew; for all that counts casts it is one cast with the first. Nobody casts it who fell by the first. Whom the first felled the second doesn't miss, and where nobody is left for it to do anything to (the others, somebody drawn, the caster, whom Lament carried it on to) it isn't cast and nothing is told; what waited is gone all the same.
  A share of the damage of a cast that strikes nobody is nothing, so a drain or a splash alone is no reason for it. That it then strikes another enemy is B1's (GM7-5).
- **The same spell again** renews what waits and never makes it worse (GM5-8): what is less in a number and more in none, its own numbers or those of a part inside it, stays off, whatever time, attacks or times it would bring; of two alike the one that lasts longer stays. (On the caster itself what the next spell gets is gone with the second cast already.)
- **How long** is counted as everywhere (GM5-16): cast in one's own turn, that turn is the first. "Your next spell within 2 turns" is this turn and the next.

**What is told:** new is `SpellRepeated`. A charge's damage is told as before ("additional"), what an answer does as any spell's.

The card and the icons say how many attacks a charge still has: "Arcane Infusion · 2 attacks" (`BattleTexts.Effect`). That a charge is used up is said by nothing but its last blow.
What comes at a moment says nothing of having found no debuff or no buff to take (Life Current would say it each turn).

**Changed against the design:**

- **"As the old next-melee-attack" isn't so for a miss.** The step says a charge is used by a hit and kept by a miss, as the old one. The old game uses it up with a miss too (`combat.js` 2740: it is taken off after a hit and a miss alike). It is built as the step says, and the user wants it so (GM7-91).
- Of the numbers kept for A10 only `battle.effect` 47 to 49 are used. What a trigger has done is a part of its own effect (`Left`, `LastIn`, `TimesThen`), so no field of a fighter, the battle, the traits or the tally was needed.
- Retaliation by an amount isn't a kind of its own: it is a trigger with a hit in it.

**Changed in what was there:**

- **A look ahead draws nothing** (`Index`, `Draw`, the split light): the order of turns that is shown, and the minds' look at the next turn, now play what comes at a turn's start. Whom a random part takes isn't foretold; where a draw decides anything else, the first or the middle one is taken.
- **What is worse** (`IsWorse`, GM5-8) compared the numbers of an effect with those that weren't given left out, so one number could be compared with another. Now each meets its own. No effect before A10 showed the difference.
- **A battle isn't opened with a charge or an answer that is used up**: it is left out, as an effect that is broken.
- **`Strike` no longer tells the moment of a miss itself**: whoever makes the attack does once it is over (`Missed`: `Attack`, `StrikeBySkill`, `AttackWith`), since only they know whether another hand hit.
- **`Fire`** (`Battle.ClassTriggers.cs`): a sweep over all enemies at another moment than a skill's use is an attack made (`AttackMade`). It is still none of those a running skill waits for (`SpendAttack`), as before; no class has one (the Berserker's is at its use).
- `OverloadOf`, `UnreducibleBy`, `RuneAgainst` and the wards for so many hits (`IsWardFor`) pass over what a charge adds (`Hit.Charged`).
- `Casting.GoesOn` takes the place of `Caster.Alive` where a part or a strike goes on: a toll does after its caster's fall.

**Numbers given out:** `battle.effect` 47 (`Trigger`), 48 (`Charge`), 49 (`NextSpell`), and the new record `battle.cast` with the fields 1 to 5, all in version 1 (GM7-P12). The layouts and the fixture `battle.state/every-part` are recorded anew. 50 to 56 are free, and so are A10's in `battle.fighter` (28 to 31), `battle.state` (14), `battle.traits` (17, 18) and `battle.tally` (15, 16).

**Checked:**

- `BattleSpellChargesTests`: by hand from each draft's sentence, the spells of all six elements by their own records with a power of 1000 (the nine with a charge, the five of the next spell, the thirteen that wait for a moment), and what no record says yet by a spell made in the test (a charge that pierces Armor or does more to some, an answer so many times a turn,
  whoever puts a status, somebody healed, two who answer each other, a charge in an answer, a Golden Apex's split light later).
- `OldCastingTests`: 141 scenes go to their end (131 before), 976 steps, 410 casts. Each of the 13 that waited for A10 goes on; three of them part later for a reason that has a name: a knock that would end a longer stun (GM5-8, R 16), and Electrocute's slowness, which lasts whole turns (GM5-16).
- `BattleStatePlayTests`: the random play casts five more spells with every part of A10, saved and opened before every action.
- Every spell of the game with a part of A10's that can be cast was cast once and what the story tells read beside its text. All as the texts say.
- 182 rules broken, each noticed, and the unbroken code passes the same tests. 24 of the first 134 weren't noticed at first. The tests for 23 were written then: a part inside another beside one outside, the ranks of a charge's penetration, what the armour gathered, a Noble Hero's second strike, who acts once a caster has fallen, a status that turns into another, a Golden Apex's light and others. The 24th was a line that nothing could notice; it went. Of the 49 for what a second look changed one wasn't: that an answer to a miss is for the kinds of attack it names; its test is written.
- A second look at the finished step found nine things, each checked by a scene that failed before it was mended or read in the text: what was meant for one hit, Recursion on a felled target, a caster felled by an answer, a trap that went off twice for one shot, two answers to one attack, a sweep at a skill's end; and three places where the words weren't what is built (an answer and traps, "worse", what weapon
  attacks heal).

**Run:** on the final code (`30c9b856`), CPU Vulkan, Debug: all test classes of `Battles/` and `Magic/` with `BattleStoryTests`, `BattleTextsTests`, `BattleLogTests`, `BattleShowTests`, `StageEffectsTests`, `BattleReopenTests`, `MagicReferenceTests`, `OldGameReferenceTests` and `LibraryRecordLayoutTests`: 1,077 of 1,077. Not `Statventure.Tests` nor the rest of the suite.

**Asked and answered on 2027-01-01:** GM7-80, GM7-90 to GM7-93, GM7-100 and GM7-101. As built: GM7-80, 91, 92 and 101; the others are built since ("The answers of 2027-01-01, built"). A charge, what waits for the next spell and an answer are buffs a spell can end or steal (GM7-81).

**Not checked:** on a GPU, on Windows, in the battle's screen but for the story's sentences and the icon's words; how the numbers balance; the enemies' and companions' use of these spells (A22).

**For later steps:**

- A12: `Falls` and `EnemyFalls` have their moment in the records and no call yet: `AtMoment(…)` where somebody falls, and the line in `LaterSteps`. The fallen do nothing at any other moment, so the one who falls needs an exception.
- A13: Turn to Stone's "as it ends" is one more moment (`ends`), which a barrier has since A11.
- A14: a summon's `hits`, `casts` and `turn-start` are played as anybody's once it bears them; whose doing they are is decided in `AtMoment` (`Harms`, the bearer or the owner).
- A15: a Siren's or a Golden Apex's later strikes go by the caster's weapon of that moment, not by that of the cast.
- A22: a mind counts a charge as if each blow of its time had it, whatever attacks are left; it gives an answer and what waits for the next spell no worth.
- B1, for Recursion: its second cast strikes another enemy, drawn, where the first felled the target (GM7-5: `Cast`, where `Finds` leaves it out now), and a spell that leaves something counts twice (GM7-6: today Flame Blade or Burning Cloak cast twice gets nothing of the second, which is weaker and so stays off, and its line stands alone).
- `Tools/Spells` and the records need nothing: no fault was found in a record.

**Joined with A24 (2026-12-27):** what the two decided together, held by `BattleSpellsTogetherTests` (6 tests; each of seven rules broken was noticed):

- "The next attack" (GM7-97) is the blow and what a charge adds to it, both less or more, and one attack is used; what is shown before the attack has both in it. What counts against one alone (Contempt) counts for a charge's damage to that one too.
- Recursion's second cast belongs to the same next spell as the first and uses no second one.
- What lies on an enemy and takes HP whenever it is struck is a toll: never "the next spell", also when it comes in its caster's own action.
- An answer arrives through a chance to miss spells (Tempest Veil's kind); a later strike of the spell's own can miss by it, as the cast.
- A Battle Standard is left out of lost Action Points by what waits as well.
- `SpendNext` was called `TakeNext` before, which is A24's name for the points off the next turn.
- The random play has the Hunter's mark among its rare scenes now: with nine more spells to cast none of the others came by one.

**What the six elements still wait for** (with A11 and A14, 2027-01-01): 252 of their 279 spells are whole.

| Step | Spells |
|---|---|
| A12 (4) | Basic: Axiom Lance; Fire: Flame Rebirth, Phoenix Renewal, Wings of the Phoenix |
| A13 (20) | Fire: Burning Ground; Water: Water Prison; Earth: Knocked, Meteor Spire, Obsidian Spire, Quake Hammer, Turn to Stone, World's Weight; Wind: Dragonbreath - Razor Gale, Skyglass Spear; Lightning: Conduit Pulse, Dragonbreath - Thunder Maw, Judgment of the Storm King, Static Field, Storm Burst, Storm Dominion, Thunder Judgment, Thunderclap, Thunderhead Verdict, Wrath Bolt |
| A21 (1) | Wind: Control Weather |
| GM13 (2) | Earth: Stonecrust; Lightning: Call the Storm |

### Step A24: turns and Action Points, damage of an element, misses, who may act on whom (2026-12-27)

Every kind of part and every effect that waited for A24 has its rule. In `Game/Statventure.Game.Data/Battles/`:

- **`Battle.SpellEffects.cs`** has them all in one place, with one function for each question, which the older files ask where such a thing is asked already: Action Points at once or off somebody's next turn; damage of an element taken; damage dealt to one alone, or
  by the next attacks and spells; a chance to miss; a maximum of HP that changes for a while; who can't flee, who can't cast, who can't be chosen.
- **What lasts is a `BattleEffect.Held`**, the data's own effect as it is (`FleeDisabled`, `IncomingElementDamagePercent`, `IncomingAttackMissChance`, `DamageDealtPercent`, `Untargetable`, `MaxHpPercent`, `SpellcastingDisabled`, `IncomingWeaponHitPercent`), as A8's and A9's are. So a race's or a class's
  own would count as well where such an effect may stand there, a save needs nothing new for them, and `BattleEffect.Magic.cs` wasn't needed.
- **A maximum of HP** is the battle's fixed one (`Fighter.FixedMaxHp`, what is saved) and what lasts on the fighter (`TimedTotals.MaxHpPercent`); everything that asks `Fighter.MaxHp` gets both.
- **`LaterSteps`** has no line of A24 any more.

**How it goes, where the drafts left it open:**

- **Lost Action Points** go off the next turn, as those roots take do, and all that is taken from the same turn adds up, whatever takes it (GM7-98). Whoever can't get harmful effects or is Steadfast loses none (as with roots); one who becomes Steadfast before its turn neither; a
  cure of everything gives them back (GM5-22). `TakeNext` (`Battle.Applied.cs`) is the one place for the three: roots, an imbalance, a spell; each keeps its own field and its own words.
- **A Battle Standard** never has a turn: a spell takes no Action Points off its next one and doesn't push its turn meter, says nothing of it and draws no chance for it, as a thrown poison and the Gravity Well leave it out. (That an imbalance, a class's roots or a class's push reach one, and that one "can't flee" or
  is stunned, is as it was.)
- **"You regain 2 AP"** (Zephyr Execution): at once, up to what the turn started with. Nothing is told if there was no room.
- **The turn meter's shares** are of the whole meter. Pushed back it can't fall below 0, and whoever wears what locks Speed isn't pushed back, as with a class's push. Whoever is immune to harmful effects, or Steadfast, isn't pushed back either, and it is told (GM7-95).
- **Damage of an element** counts for whatever it comes from if the effect names no kind of attack: a spell, a blow (each of its two elements for its share, as with resistances), a burn, a poison, a status, the rest of one that a reaction or a spell deals at once, thorns, a trap, what is thrown back. If it names kinds, for hits of these
  kinds alone. It is no resistance: penetration doesn't touch it, and it adds up with the other shares of the damage taken. Of a spell's two elements the one that is lowered least counts. What isn't a hit keeps 1 at the least, unless all of it is held off.
- **"Less damage to you"** (Contempt) is for whoever put it there; two casters' stand side by side. It goes by who is struck, so it isn't in a blow at somebody else: what reaches its caster as a share of one (a cleave, a splash, an Arrowtip Rain, a spell's share for the others, Electrocute's for the other Soaked ones) is lessened, and so is what
  comes back to them (thorns, a trap, a spell thrown back). A share on somebody the hit itself struck (an echo) has it in it and isn't lessened twice. A blow at the caster is smaller, so what spreads from it to the others is a share of less, as when the caster's Armor or a barrier holds some of it off (GM5-9, GM7-99). A Keening's
  cleave, which nothing lowers, isn't lowered; a burn or a poison is as large as it was laid.
- **"Its next attack or spell"** (Reprimand) is one action whole, however many it strikes and however often, off hand and splash too. One that misses was the next one all the same; one that does no damage isn't; nor what answers somebody else's (a riposte, thorns, a bomb). What a spell puts on its own caster is for the next one. What the
  battle foretells (the numbers beside an attack, the enemies' choice) knows it.
- **Less Accuracy against somebody** (Deflect Missiles, Smoke Screen) is asked where a class's own is, by the kind of weapon.
- **A chance to miss** (Tempest Veil) is a second draw, only for a blow that would hit. A spell has one draw with the chances it had already added up. It counts for the kinds it names; one that names none is for attacks, not for spells. A weapon that never misses isn't asked (GM7-96).
- **Maximum HP:** the HP don't grow with it. What is above it as it falls back is lost; that is no damage, so nothing keeps it off, nothing answers it and nobody has struck. A maximum can fall for a while as well (nothing of the game does it yet), to 1 at the least. After the battle nobody has more than their own.
- **Who can't flee** can't try; another one of the party still can for all. **Who can't cast** can do everything else.
- **Who can't be chosen** (Shadow Step): no attack, no spell for one, no taunt that draws them, no step before an ally, and the enemies' choice doesn't see them. What strikes everybody strikes them too: a spell or a skill for all, "every other enemy", a splash, a bomb. They still count for whoever faces them and for who flees. A bolt that
  strikes "a random enemy" or "another enemy" can take them too, and so can a Starfall Orb's star: nobody aims it (GM7-94). Their own side can help them.
- **HP each turn "unless damaged by an element"** put on somebody for some turns stops now (the note of step A3); until now that half of the effect was passed over.
- **Speed losses ended** (Fresh Breeze) are A8's cure of what lowers one attribute; nothing was missing.

**What is told:** `LossAwaits` and `ActionPointsLost` have a cause of their own, `ActionPointLoss.Spell`: "Avalanche staggers Bandit Captain: 1 AP lost on their next turn.", then "Bandit Captain still reels from a spell and loses 1 AP." Refused: "You shrug off Earthquake.". "You recover 2 AP with Zephyr Execution."; "Gale Spear brings
Bandit Captain's next turn further away."; "Bandit Captain can't flee for 2 turns."; "Bandit Captain can't cast spells for 1 turn."; "No single-target attack or spell can reach you for 1 turn."; "You lose 100 HP as Verdant Renewal ends."; a lowered maximum "Bandit Captain loses 40 HP to …". The rest as every effect: "You gain
Elemental Screen for 3 turns.". On the buttons: "Pressure Vortex keeps you from fleeing", "Aether Severance forbids it". No event is new.

**Changed against the design:**

- No number of `battle.effect` (119 to 130) or `effect` (295 to 304) is used, nor of `battle.fighter` (32 to 35), `battle.state` (15), `battle.traits` (19, 20) and `battle.tally` (17, 18): they are free. **One number is new: `battle.waiting-losses` 4 (`spells`)**, version 1; its layout, that of `battle.fighter`, and the fixture
  `every-part` were recorded anew.
- `BattleEffect.Magic.cs` isn't there.

**Changed in what was there:**

- `Battle.OpponentsOf` is who can be chosen; who is reached is `WithinReachOf` (its old body), for whatever strikes all.
- `Hit.Foreseen` says that a hit is only looked at. `Hit.Struck` whom the hit struck that a share is of. `ShareOf` (thorns, traps, what is handed on) knows the damage's element, whose it is, and whether that one's bonuses are in it (`settled`; before: nobody's name); Burning, poisons and statuses go through `OfElements`.
- `HeldFast` is `HeldBy`: the effect that keeps somebody from fleeing, for its name on the button.
- `Battle.Harms` lost the lines that stood in for the rules of A24.
- `Root` and `Stagger` are `TakeNext`.
- `CallStars` (the Starfall Orb) passes by who can't be chosen.

**Checked:**

- `BattleSpellEffectsTests` (36 tests), by hand from the drafts' sentences with a spell's power of 1000: a test for each different sentence, the game's own records where they are there (Seismic Cathedral, Avalanche, Earthquake, Mudslide, Undertow Spear, Drowning Depths, Zephyr Execution, Gale Spear, Pressure Vortex, Aether Severance, Deflect Missiles,
  Tempest Veil, Elemental Screen, Phoenix Mantle ...), a spell made in the test for those of elements still to come (Contempt, Reprimand, Verdant Renewal, Shadow Step). `BattleStoryTests` has every new sentence.
- `OldCastingTests`: 135 scenes to their end (131 before), 906 steps, 385 spells cast; no scene waits for A24 any more. The four are the old game's fleeing under "flee-disabled" and its misses of ranged attacks; `OldScenes` reads both.
- `BattleStatePlayTests`: the random play casts four more spells with every part of A24, saved and opened before every action, under every weather too. It found that an enemy could leave a battle with HP above its own maximum; mended.
- `GameSpellsCastTests`, `SpellKindsTests`: 25 spells more are whole and are cast.
- **121 rules broken one at a time, each noticed**: 119 of them built once behind switches, two by `mutate.py`. 19 of the first 114 weren't noticed at first; the tests for them were written then (the shares of two elements, a riposte and a skill
  beside "the next attack", what a splash, a bomb, a skill for all, a class's condition and an escape do with somebody who can't be chosen, two effects of one spell side by side, a stronger reaction's, an enemy's maximum at the battle's end, the points in a saved battle). One line that nothing could notice was dead and went.
- **A critic's six points** were mended after it: Contempt in what is a share of a blow at somebody else and in what comes back; a Battle Standard and its turns; the Starfall Orb's star; one place for the points off the next turn; the comment above `WhyNotAct`; Calm Within, which a test named and didn't cast. 39 rules more were broken behind
  switches, each noticed; five weren't at first (a smaller root after a larger one, an effect on all somebody's damage and its thorns, whose artifacts count in thorns and in a spell thrown back, a star and a Standard), and the tests hold them now.
- **Each of the 25 spells that are whole by this step was cast once and what the story tells read beside its text**, with two rounds of turns after it: no difference.
- The enemies' choice isn't changed (`Mind`); that it never picks somebody who can't be chosen is held by a test.

**Run:** on the CPU Vulkan, Debug: 937 of 937: every class of `Battles/` and `Magic/` of the battle's rules (`BattleStatePlayTests` too), the old scenes, `MindTests`, `JudgementTests`, `BattleStoryTests`, `BattleTextsTests`, `BattleScreenTests`, `BattleShowTests`, `BattleLogTests` and `LibraryRecordLayoutTests`. After it, with the last tests in, 268 of 268: `BattleSpellEffectsTests`, the reactions, items and blows once more, and `OldClassesTests`, the old screens of the battle, sounds, learning, ranks and drafts.

**Asked and answered on 2027-01-01:** GM7-94 to GM7-99. As built: GM7-96, 97 and 99; the others are built since ("The answers of 2027-01-01, built").

**Not checked:** a GPU and Windows; `Statventure.Tests` (no file of `Engine/` has changed) and the rest of the suite; the battle's screen but for the story's sentences and the buttons' words; how the numbers balance; Lightning's and the later elements' spells beyond those that are there.

**For later steps:**

- A10: a glyph, an answer or a charge that does damage in somebody else's action isn't "the next attack or spell" (`_acting` is the other's). In `Battle.SpellParts.cs` its `cast.GoesOn` and `cast.At is null ? LetGo(…) : 1` stand in the same lines as the Standard's exception and `Struck`: both stay.
- A11: a share of a hit that is taken for somebody else (GM7-62) meets a ward against its element only if it goes through `ShareOf` or `OfNoHit` (until 2027-01-01: `OfElements`).
- GM7-77: a Burning that comes from a hit a ward has lowered is lowered once more as it burns, if the ward names no kind of attack.
- `weapon-hit-percent` still only tells ranged weapons from others: the check takes no other type and no spell needs one.

**What waits for others yet** among the spells with a part of A24's: Calm Within, Grounding and Phoenix Mantle (A11), Static Cage (A10), Imp Retinue and the Storm Roc (A14), Wheel of the Year's winter (GM13).

### Step A11: guards and wards (2027-01-01)

What stands between somebody and harm for a while has its rule now: all kinds and effects that waited for A11. In `Game/Statventure.Game.Data/Battles/`:

- **`Battle.SpellGuards.cs`**: all of it. **`BattleEffect.Guards.cs`**: the seven kinds that wait on their bearer (`battle.effect` 57 to 63: `SpellGuard`, `HitGuard`, `DebuffGuard`, `DeathGuard`, `Images`, `DrawSpells`, `Link`). A `StatusImmune` is a `StatusWard`, a `SpeedLossImmune` a `Held`, as what else lasts.
- **A cast comes to whom it is for** (`Comes`, before `Happens`): first the rod, before the price is told (step 2), then each one's guard and images, in the battle's order and for all of them before the first part (step 7), then what is left of the spell. What counts once for a whole spell is in `WholeSpell`: whose guards were asked, whom it does nothing to by that, and whom it hurt. The cast, Lament's second half and all that comes back share one, and a ward against so many spells meets it once, as the spell is over (`IsOver`).
- **What goes with a barrier** is laid like all else of the spell's and marked with the barrier it goes with: `TimedEffect.With` (`battle.timed-effect` 11), the bearer's id and the barrier's key. The barrier's last point or its time ends it on whoever has it (`EndCompany`). A dispel or a theft can't take it by itself: it goes where the barrier goes (GM7-81).
- **What happens as a barrier ends** (`at: "ends"` inside it, Prism Aegis) waits like any other such part, with the barrier, and plays once all that is part of that end is done (`PlayLast`).

**How it goes, where the drafts left it open:**

- **A guard stops what is for its bearer**, and only that: of a spell at everybody the others get theirs, and what the spell gives its own caster it gives ("it has no effect on you"; GM7-4). It is like one the spell missed, but no miss is drawn. A guard is asked once in a spell: every later part of it passes too, and Lament's second half where a taunt draws both to one. A strike that is drawn asks the guard of the one it finds, when it finds them, also of one in a Shadow Step (GM7-94). So does a part that is for somebody only since something has happened ("if it dies, every other enemy is Withered", or the one its caster duelled has fallen), as it plays (`AskLate`).
- **Only a cast is asked about.** What waits for a moment and plays then (an answer, a later strike, a burst, what a summon does), and what a charge adds to a weapon, is no spell that is cast at somebody: no guard, image or rod meets it, nor does it count as the "next spell" but for each of its hits, as a coat's. What its reactions carry to others reaches them, also in the midst of a spell a guard keeps off them.
- **Recursion's second cast** is a spell of its own to a guard, an image, a ward against so many and a rod: the first uses one up, the second strikes or meets another. The rod is looked for anew: if the first has felled it, a spell at everybody goes to the others.
- **What its reactions do to others** is the spell's as well: Electrocute's share and what Wildfire spreads reach nobody a guard or an image keeps the spell from, and beside a rod nobody (L6). A ward against the next spell halves Electrocute's share too and is used once for all of it (L3). One whom the spell wasn't meant for, and whom Electrocute reaches, is struck, and their guard waits (GM7-108). A link's share isn't the spell's: a Sunfire Brand passes it on to one whose guard has swallowed the spell.
- **Of two guards** one is used, the older; an image is asked only where no guard stopped the spell.
- **A spell turned back** is the guard's bearer's: what it would have done to them it does to its caster, with the share of its power: the hits, their statuses, the slows and all else of its parts for the one struck, what waits too (GM7-102). Its conditions and what it does more are those of the one it was for: a Tidal Lash comes back from one who is Soaked, a Flame Spiral harder from one who burns, whatever its caster is. The element that is least resisted is found for whom it strikes now. A status's share is of the hit that came back. It always arrives, sets off no reaction (GM7-P9), and meets no guard, no image, no rod and no coat, so two who both have one end after one turning. Of a spell at everybody it comes back before the others are struck, and a caster who falls by it does nothing more (GM5-7). The weapon a spell strikes with (Vulcanic Charge) stays in its hand: only the spell's own parts come back.
- **With Lament** what the caster gets by the damage to both (GM7-82) goes by the one whom no guard kept the spell from, and comes unless the spell missed both. What of it is for those a guard kept it from ("every enemy burns for a share") passes them.
- **An image** is asked for an attack or a spell at one alone (a skill's too), by one draw, and is one fewer whether it was struck or not. An attack that strikes one is over with both hands, and nobody answers it, neither as a hit nor as a miss. It is made all the same, as one that misses is: the "next attack or spell" of a Reprimand is used up (GM7-97), a weapon that counts its attacks has one more, and what the armour has gathered for it is gone; a charge stays on the weapon. A sweep and a spell at everybody leave them. What is shown before an attack doesn't reckon with them.
- **The rod** draws every spell of its elements that does anything to an enemy, for whoever it was; without a target it is drawn as well. One that picks an ally, or one who has fallen, and does nothing to the other enemies is none such. The one it is aimed at is the rod if they are one, else the first who stands in the battle's order; one who can't be chosen draws nothing. A taunt goes first, a rod after it. All that is for enemies strikes the rod, once each part ("the other enemies" are nobody then); strikes that find somebody find the rod, each of them. The 50 % less and the 20 % as Mana are also for a spell aimed at the rod itself. A second target (Lament's) that is an enemy is none then.
- **The next enemy spell, halved** (L3): a ward with `hits` for spells alone holds for all hits of the cast and is used by one that did damage, to HP or a barrier; one that missed leaves it. So Spellward Dome's is used up on each by a spell at everybody.
- **"The next great hit"** (Aegis of Faith) is what the hit would take of the bearer's own HP against their maximum: after Armor, resistance, what a Connected Balancer's allies take, a Warding Cord, barriers and what a bond moves to an ally, in the order in which they count (`OwnLoss`); exactly the share isn't more than it. An enemy's hit alone, no toll and no share. None of these is spent by a hit that is stopped.
- **A hit that it stops brings nothing** (GM7-103): it goes on as if it had missed, but it has landed: whoever was struck at answers it as a blow (Burning Cloak), and nobody answers it as a miss (JOIN-Q2 asks).
  Of a weapon's blow that is all that comes by a hit: what the weapon does and adds, what its bearer wears and has by class, drinks by the damage, a second strike that a hit gives, and the charge, which is added to no blow and waits for the next that hits (JOIN-Q1 asks). The other hand's is a blow of its own. A skill's own strike does none of what its hit brings; what the skill does besides, it does.
  Of a spell's hit it is the status that comes with it, the reaction (the status it would have met stays, and its share reaches nobody) and every part of the spell for the same one after that hit, until another hit of the same spell strikes them: the guard is used up, and the second of three strikes is a hit like any. What came before the hit has taken hold, and the others have all that is for them. A share that Electrocute carries is a hit of its own: turned aside it Shocks nobody, and the spell does what else it does.
- **"The next debuff"**: whatever is harmful and a cure could take (a stun, a slow, a mark, a link too), also what no immunity keeps off; washing is a cure, and nobody has put that status on them then. What nothing cures takes hold and leaves the ward. What an immunity refuses doesn't use it. Action Points and a push of the turn meter are no debuff here.
- **"Can't fall below 1"** (Dawn Shelter): any damage, a toll too (GM7-109), after a Second Chance Locket, a class's own and an Undying Draught, before a Phoenix Tonic. The healing is its caster's.
- **Links**: a share is of the HP that were lost (what a barrier takes isn't), of a weapon's two elements the part that is of the link's. What is **dealt to others as well** meets their Armor or resistance and what lowers all they take, without the striker's bonuses once more (GM5-9), and is its caster's doing. What is **moved** is taken off before HP are lost, so it may save a life, and arrives from whoever struck as a loss like any other: what they take less of everything counts, nothing else (GM7-77). Anybody can fall by a share (GM7-76). No share goes further: not over another link, nor over a Connected Balancer, nor does a Balancer's share go over a link (GM7-69). To the fallen nothing goes. On several enemies at once it ties them to each other; one that came later or lost it is none of them.
- **Speed that can't be lowered** (GM7-24): no lasting effect, class or status takes Speed, whenever it was laid; the Speed one has besides stays raised. Losing Speed that is there already counts for nothing while it lasts and counts again after it. Whom that keeps from being pushed back is GM7-95's.
- **What a barrier brings** is a part like any other, with its condition and its chance. It has the barrier's turns, or its own if it says some, and never outlasts the barrier. Who falls behind one that still stands keeps it, as all else that lies on them; what it gave others lasts its turns. A second barrier of the same spell that is worse than the one there brings nothing.
- **A barrier's end.** It ends by the last of its points, by its time, and by a dispel, a spell's or the Nullblade's. Prism Aegis "breaks or fades" each time and bursts on every enemy:
  broken, after the HP the hit took were lost, also where it took none; by its time, as its bearer's turn starts, after all else that ends then; dispelled, after all that was dispelled is gone. The burst is the caster's, or its bearer's own once the caster has fallen. It is a strike of the spell's own, only later (GM7-23, GM7-104): it may miss, sets off reactions and is answered, and no guard meets it.
  Three times it doesn't burst: stolen, it hasn't ended: what waited goes with it and bursts for the thief, as it ends there (a thief who keeps a better one of their own has ended it); cast anew on the same one, it is there again, and bursts once; and the fallen do nothing (GM5-7), neither as the hit that breaks the barrier fells its bearer, though they rise again or an Undead's gift leaves them at 1 HP (they answer that hit with nothing else either), nor while they lie there. With the battle it is over without a word.
- **A ward against a status** ends none that is there; the parts that end one stand in the records.

**Told:** new are `SpellStopped`, `SpellDrawn`, `ImageStruck` and `HitStopped`; the lines are in `Combat-Log.md`. A share says itself that it is one (`HpLost.Shared`), so the sentence is the same where it ends the battle and the link is gone with it. The card and the icons say how many images there are: "Ice Mirror · 2 images · 3 turns" (`BattleTexts.Effect`). Each thing a barrier brings has its own icon over the head, as with every spell that gives several: a Prism Aegis has three of the six, its barrier, the 30 % less and the burst that waits (JOIN-Q3 asks). A `StatusWard` of a spell's is "gains" with the spell's name; the respite's keeps "is Thawed". A burst reads as the spell's damage does.

**Asked and answered on 2027-01-01:** GM7-102 (what comes back with a spell), GM7-103 (a great hit that is stopped), GM7-108 (Electrocute and a guard) and GM7-109 (what Dawn Shelter keeps off).

**Changed against the design:**

- Of the numbers kept for A11 only `battle.effect` 57 to 63 are used. What a guard has left is in the effect itself (`Images.Left`, `Held.Hits`), so no field of a fighter, the battle, the traits or the tally was needed. `battle.timed-effect` 11 (`With`) is new and wasn't on the list: a barrier's company needs to know its barrier.
- "`HitGuard` with what barriers take counted first" (the hit as it arrives, less the barriers): the guard is asked before the barriers are spent, so they are as they were.
- A spell that is turned back plays before the rest of the cast, not after it: whoever falls by it does nothing more.

**Changed in what was there:**

- **A ward for so many hits against spells alone** counts casts for a cast's hits, and hits for a spell's hit that no cast makes (a coat's, a class's).
- **What a spell raised of a maximum HP** (A24) goes with the battle for heroes too, down to the battle's own maximum: an envious Lamia's is lower in a battle than outside, and she kept what was between. The random play found it.
- **An attack that an image takes** is counted by `StrikeMade`, which `Strike` uses too; a Warding Cord's reckoning is `SoftenedBy`, for the damage itself and for the guard that looks ahead.
- `Hurt` knows which hit lands (`_landing`), so a share of its damage can be split by a weapon's two elements, and says whether it was stopped; `SpellTouch.Landed` tells a spell so of each of its hits (`Casting.Stopped`).
- `Happens` takes the running spell, the barrier and the sharing off the battle while something plays at a moment of its own, and puts them back.
- `IsBuff` (what a dispel, a steal and "no buff on it" mean, GM7-81) passes over what goes with a barrier. All seven kinds are buffs, but for a link that takes from its bearer.
- The editor's count of the library's record kinds (`GameTesting.LibraryKinds`) has the seven new ones.
- **A state is put right** without images that stand for nothing and without the company of a barrier that is gone.
- The minds' judgement of a blow takes the guards for nothing it has to reckon with. Whether to cast at somebody with one is A16's.

**Numbers given out:** `battle.effect` 57 (`SpellGuard`), 58 (`HitGuard`), 59 (`DebuffGuard`), 60 (`DeathGuard`), 61 (`Images`), 62 (`DrawSpells`), 63 (`Link`); `battle.timed-effect` 11 (`With`), all in version 1 (GM7-P12). The layouts and the fixture `battle.state/every-part` are recorded anew. A11's in `battle.fighter` (36 to 39), `battle.state` (16), `battle.traits` (21, 22) and `battle.tally` (19, 20) are free, and `battle.effect` 64 to 72.

**The records that had waited:** Arcane Intercept, Arcane Reversal, Spellward Dome, Prism Aegis, Bubble Shield, Cauterize, Eternal Spring, Phoenix Mantle, Sunfire Brand, Tide Ward, Calm Within, Eye of the Gale, Grounding, Lightning Rod and Superconductor do all they say. Each of the fifteen is cast in the tests by its own record. Spellstop, Aegis of Faith, Dawn Shelter, Ward of Light, Ice Mirror, Blood Link and Sanguine Bond have no record here yet: the tests play their drafts' sentences as parts, under their names. No data file was changed.

**The old scenes:** the seven that waited for A11 go to their end: 154 of them now, with 1,074 steps and 446 casts, 33 refused, 85 looks at the numbers and 49 effects that last a turn longer (GM5-16). The old game showed a ward against so many spells as a resistance to spells; here it lowers their damage beside the resistances, as a skill's does (GM5's way). Those looks are compared with that in mind.

**Shown able to fail:** 186 rules broken one at a time behind a switch, in one build, before the join; 184 were noticed, and the two that weren't changed nothing until then (a line in `LaterSteps`, and a question only an answer asks). In the joined state 64 rules of the join and of the two steps built on it were broken the same way, and once more the 183 of the 186 that still have a place there. Eleven of them nobody saw at first; the tests see them now. One is left that changes nothing: `OthersOf` asks the running cast only for its own caster's reactions, and whatever another does in the midst of a cast is no part of it any more (`Happens`).

**A critic's ten points** were mended after the first build; all ten held:

1. Electrocute's share in the middle of a spell at everybody used the ward against the next spell up, and the spell's own hit came whole after it. The share is the spell's now.
2. Electrocute and Wildfire reached those a guard or a rod keeps the spell from.
3. Aegis of Faith went off for a hit that a bond or a Warding Cord would have made small enough.
4. Each drawn strike that came back counted as a spell of its own for its caster's ward.
5. An attack that an image took left the "next attack or spell" waiting, and no weapon counted it. (What the armour gathers stayed with a skill at an image as well.)
6. A spell was told as turned back where nothing came back, as its conditions were asked of its caster.
7. What is for the others only once the target has fallen passed their guards.
8. Lament's two halves, drawn by a taunt to one who bears a guard, were two spells.
9. A share that ended the battle read as "You lose 6 HP to Sanguine Bond".
10. Some tests quoted drafts that say something else (Dawn Shelter's turns), and Ward of Light was played by nobody.

**Joined with A10, A14, A24 and the answers of 2027-01-01.** What they decide together stands in the rules above, and 17 tests in `BattleSpellGuardsTests` hold it. Beyond the marked places the join had to see to this:

- What a charge adds to the weapon a spell strikes with counted as that spell's, so what its reaction carries on passed by those whom a guard had kept the spell from.
- A spell that leaves something waiting laid it, as it came back, in the place of what it leaves on its own caster.
- Recursion's second cast asked no guard, and had the rod of the first, also one that had fallen by it.
- A rod drew a spell that may be for an enemy or an ally, where it was cast at an ally.
- What Lament's caster gets by both targets (GM7-82) didn't come where a guard had kept the spell from one of them.
- An attack that an image took was answered as a miss (Aerial Riposte), and a status that is washed away at once set off what waits for somebody to put one on an enemy.
- What plays at a moment in the midst of a spell, of a share or of a barrier that is being given belonged to those.
- Several parts that wait in one barrier had one place, so the second took the first's.

**Run** on the joined state (2027-01-01, CPU Vulkan, Debug): all classes of the battle, the spells, the old game's scenes, classes, minds, mods, saves, records, augmentation, the seeded and the random play, the session and the stage's effects, 1,766 tests: 1,757 passed. The disk was full for a moment: eight of the nine others were the random play's, which could make no folder, and the log lost the ninth's name with the lines of some 50 tests. The random play and every class with a line missing were run again and pass whole (10 and 355 tests). `GameLookupTests` of `Statventure.Tests` (the editor's count): 12 of 12. `BattleSpellGuardsTests` has 111 tests, 135 cases. Not run: the rest of both suites, a GPU, Windows.

**Found, and not changed:**

- **A status that comes with a defeat and has a hit before it for the same ones never comes** (A8's rule of what brings a status, `BringerOf`): in "strike the others, strike the target, if it dies the others are Withered" the first strike is the one that brings the status, and then nobody has died yet. No record and no draft is made so; Silence at the End strikes its target alone. It is one line in `BringerOf` once a spell needs it.
- One whom the spell missed by its draw is still struck by Electrocute's share from somebody else (A8's, as it was).
- Mana, Action Points and a push of the turn meter are no "debuff" in the rules, so a Tide Ward and an immunity to debuffs don't meet them. For the push that is GM7-95, which asks the immune alone.
- A ward against the next spell (Arcane Intercept) isn't in the resistances shown, as a skill's "less damage" isn't. The old game showed it there. That is for the screens' step.
- The stage has no sign or sound for `ImageStruck`, `SpellStopped`, `HitStopped` and `SpellDrawn`; the log tells them (C4).
- A stolen Sanguine Bond moves the thief's damage to the one it was bound to, who is their enemy: GM7-81 as it is written.

**Not checked:** the join by somebody else who reads it; how a mind plays with guards (A16; it gives a barrier that bursts no more worth than another), the look on the stage, the drafts of Holy, Ice, Blood and Dark by records (their sentences are played as parts made in the test, with their names, word for word as the drafts have them: Spellstop, Aegis of Faith, Dawn Shelter, Ward of Light with its ranks, Ice Mirror, Blood Link, Sanguine Bond and the last sentence of Silence at the End).

**For later steps:**

- *A12:* a part that defeats at once asks no guard yet; one for the target alone is kept off by a spell's guard and an image, as `RecipientsOf` leaves out whom the cast missed and whom a stopped hit was for. Whether a guard against defeat stops one is that step's.
- *A13:* what holds while a status or a hold lasts can be laid as a barrier's company is (`GiveBarrier`, `TimedEffect.With`): `TieOf` takes any effect's key. A part at "ends" in it waits and plays as a barrier's does (`EndCompany`, `PlayLast`); only its line in `LaterSteps` is missing.
- *A15:* a Hexbane Coat, an Imp Shield and the Echo Bell come after the guards: a swallowed spell strikes nobody, so none of them has anything to do. A Lament's second one, if an enemy, is asked for its guard like the first.
- *A16:* `Judgement` passes the seven kinds over for a blow. `BattleEffect.SpellGuard`, `Images` and `DrawSpells` on a foe are what a mind has to look at before it casts.

### Step A14: summons (2027-01-01)

Whom a spell calls fights with its power now: the kind `Summon` and the four effects that waited for it. In `Game/Statventure.Game.Data/Battles/`:

- **`Battle.Summons.cs`**: all of it, with what GM5 had of summons in `Battle.Falls.cs`. **`BattleEffect.Summons.cs`**: the two kinds only such a creature bears (`battle.effect` 89 `Stands`, what it holds for others; 90 `EachHitFlat`, its growth of each hit).
- **Growth** is given once, as it comes: its maximum HP are its own + twice the power of that cast, all of it larger by Vitality's ranks, then by the staff; each hit and each healing of its own has a quarter of the power more (any share the record says), all it does is larger by Might's ranks, its Speed by Speed's. Its caster's later power changes nothing. Nothing takes it (no cure, no dispel, no turn).
- **What a creature has by its spell** lies on it as effects with one key, `summon:<spell>`, so that nothing the same spell lays on somebody takes its place. What waits on itself is a `Trigger` as any (A10). What it holds **for others** (`Stands`) lies on nobody but it: `HeldFor` is asked where effects are asked for (`Lasting`, `TimedOf`, `ClassEffects`), as the weather's are (GM5-P9). So whoever comes later has it too, no immunity keeps it off, no dispel takes it, and it is gone the moment the creature falls.
- **Which spell called it** is in `battle.fighter` 44 (`CalledWith`): the limit asks it.

**How it goes, where the drafts left it open:**

- **Every hit and every healing of its own** (table L7): blows with any weapon and share, skills' and spells' hits, each strike of several, healing of its power. A spell of its own that strikes or heals at the start of its later turns (Ball Lightning, Null Star, Arcane Cataclysm) does so as the cast does (GM7-23), each time. Not what is only a share of a hit (a drain, an arc), nor a barrier, nor what the spell that called it says it does
  at a moment (a burst, a bolt, a healing at its turn's start), which has its own share of that spell's power. Nor, by GM7-107, what else its own spells do later: an answer (Burning Cloak), a toll at an enemy's turns (Volt Pike), what a charge adds to a blow.
  A blow's growth is part of the blow: a critical one strikes more with it, and whoever takes less of weapons takes less of it; only what the weapon itself adds by race, wounds and the like goes by the weapon's part alone.
- **The limit** counts those of this spell and this creature that stand on the caster's side, whoever called them (R 26, L9): another spell's wolf doesn't count. At it the cast is refused before anything is paid. Of several that come at once as many come as there is room for. In a battle of a hundred nobody comes, and the cast is paid all the same (the old rule); a chance to come is drawn for nobody then.
- **The same spell cast twice at once** (Recursion) calls a second one only where there is room, of the spell's own and in the battle, and is not told where there is none.
- **As it falls**, what it does then is the last of its fall. A burst is a toll: it always arrives, and nothing answers it. It sets off reactions as the burst of Prism Aegis does, with all they do beside the damage, though whoever burst has fallen (a chill ends, Electrocute's share goes on as a toll too; `Follow`, `Battle.Reactions.cs`); the Storm Elemental's bolt and the Lightning Elemental's arc don't, for they answer somebody's spell or blow (GM7-104; `TouchOf`, `Battle.SpellParts.cs`). It is as large as a hit of that power would be: what raises all the damage of the fallen raises it too (Might's ranks, the staff, a class of its own), their growth of each hit doesn't.
  It may win the battle. One whose turns are over and who goes home hasn't fallen, and does nothing.
- **"Self" in what a creature does** is whoever called it: the Mana Golem's Mana and a Hemoghost's healing are theirs, and nobody's once they have fallen. The creature itself is "the summon". Whose doing it is: always the creature's.
- **The Storm Elemental** answers every Lightning spell of its side, its own too, but not the cast that called it. Its bolt Shocks nobody (GM7-86).
- **The arc of a blow** (Lightning Elemental): "another enemy" is neither the one just struck nor one the same parts have struck since; its status goes to whom the arc struck; an arc sets off no further arc. With two enemies it is always the other one, with one enemy nobody (noted by A5).
- **The Greater Earth Spirit** steps in by A8's rule for classes' guards, for its caller alone and before weapons alone.
- **The Staff of the Guild** counts for whatever its holder calls: 40 % more HP and Mana on all of them, 30 % more damage of all. It is given as the creature comes and stays, whatever the holder holds later.
- **Armed**: everybody who is called in has gear of its level forged as it comes, as the old game's `summonFriendly` does; that draws as an enemy's gear does.
- **The four effects on anybody else**: `HealingGivenPercent` on top of what is worn, `LowHpFury` as the Tide-turner Compass and added to it, `InterceptAllyAttackChance` as a class's, `StatusFullAt` turns the status at the smaller of its number and the status's own.

**Told:** nothing new: `Summoned`, `SteppedIn`, `HpLost`, `HpRestored`, `ManaRestored`, `EffectCured`, `MeterPushed` and the statuses' events were there, each with the spell's name as its cause. What holds while a creature stands is told by nobody, as the weather's is not; the card names the spell among what the creature has. Over the creature's head all that its spell gave it is **one icon** of the six (`BattleMarkup.Statuses`): it may be seven, and would hide every status (GM7-105).

**Left to other steps, each named in `LaterSteps`:** a creature out of a fallen enemy (`FromFallen`: Raise Dead, Call of the Dead, Danse Macabre) and "whenever an enemy falls" are A12's; of the moment "falls" the creature's own is here, anybody else's is A12's. Casting of its own accord is A16's, what classes do with their summons A20's. What a creature would have to lay on others to hold it (an immunity, a barrier, a maximum HP, a stun) waits for the step that has a creature with it ("GM9"), and so does what somebody only lays on somebody else, also on the creature itself (a duel, a guard, a class's poison); `Battle.CanHold` says what can be held. What
  waits for a step of its own is named by that step alone. None of the 16 summoning spells there are needs any of that: all are cast whole. What the drafts say of the creatures of Ice, Holy, Nature and Dark was tried with made-up ones and can be held too, where it is no matter of A12. The Undead who cast by a mark (GM7-11) have the mark since A7.

**Found:** no fault in the 16 records. The draft's table for the Stone Giant reckons with a power of 500.5 in its first line (2,519 HP); a cast's power is whole (`SpellNumbers.PowerOf`), so there are 2,518.

**Asked and answered on 2027-01-01:** GM7-104, GM7-105 and GM7-107 ("Decisions").

**Changed against the design:**

- Of the numbers kept for A14 only `battle.effect` 89 and 90 and `battle.fighter` 44 are used. What a creature holds needs no record of its own (`effect` 260 to 264 are free): it is the spell's own part, kept with the numbers of its cast (`Stands`).
- The limit no longer counts every creature of the same kind on the side (the old rule, which A1's kind quoted) but those this spell called (table L9). One scene of the old game parts from it by that.
- A creature falls **before** what it does then: its fall is told and reckoned first, then it bursts or heals. In the old game no summon did anything as it fell.

**Changed in what was there:**

- `Battle.Summon` and what belongs to it moved from `Battle.Falls.cs` to `Battle.Summons.cs`. Whoever is called is **armed** now, whatever calls it, Titanfall and the classes' own summons too: so these draw as they come (GM5 left it out; the old game did it).
- `HealingOf` adds what the healer's hits and healings are larger by; `BlowOf`, the spells' strikes and the classes' skills the same.
- `AtMoment` goes on to what the others hold for its bearer, and plays "falls" for one that has fallen.
- `HealingFactor` takes what lasts on the healer (`HealingGivenPercent`) beside what they wear.
- A status turns into the next at the smallest number of stacks anything on its bearer says (`StatusFullAt`). Whoever has as many already as the creature comes, or as such an effect is laid on them, turns at once, by whoever brought it (GM7-110; `FillUp`, `Battle.Statuses.cs`).

**Numbers given out:** `battle.effect` 89 (`Stands`), 90 (`EachHitFlat`), `battle.fighter` 44 (`CalledWith`), all in version 1 (GM7-P12). The layouts of `battle.effect`, `battle.fighter` and the two new kinds and the fixture `battle.state/every-part` are recorded anew. The rest of A14's are free: `battle.effect` 91 to 95, `effect` 260 to 264, `battle.fighter` 45 to 47, `battle.state` 18, `battle.traits` 25 and 26, `battle.tally` 23 and 24.

**Checked by:**

- `BattleSpellSummonsTests`, with creatures made up there: growth by hand for ranks 0 and 5, each rank by itself, the Stone Giant of SP29's table at its three powers; every kind of hit and healing, and what is none; the limits by spell, by creature, by side and for several at once; a hundred fighters; Recursion; each status of the spells' creatures at its chance, its turns and its amount; each spell's own rule on the creature, for its side, for its caller and as it falls; the staff; the gear; that nothing takes the growth; the foretold blow; a battle saved as JSON and as bytes that goes on alike; the four effects on anybody; what can be held, each kind of effect there is asked for (the creature has it, those it is held for have it, or it is refused by the right step); one that goes home; that each spell of the game that calls somebody is cast whole.
- `OldSummonsTests`: the 63 scenes of `magic-casting-summons.json` with the old game's own creatures, armed: 127 steps and 52 casts alike, 12 scenes to their end. 31 more are followed until a creature has a turn of its own, where the old one chose a spell (A16). 20 don't get so far: 13 need what classes add (A20), 3 the fallen (A12), 1 an enemy's file (GM9), 3 part by a decision (the limit, no summon for some turns, no archived item). Each stands in the test's list by its reason.
- The random play of the rules (`SeededPlay`, `BattleStatePlayTests`) casts three spells that call: a pack of three with a limit, an elemental that holds and bursts, and one with the four effects; the battle is written and opened at every action.
- `OldCastingTests`, `SpellKindsTests`, `GameSpellsCastTests`, `BattleTextsTests` (the one icon).
- **91 rules broken one by one** (`work-gm7-a14/m.py`, all behind a switch in one build): 80 were noticed at once, 11 only after tests were added for them (that a dispel takes neither what its spell says of it nor the staff's gift; "other allies"; that nobody answers one who has fallen; that one answer may bring another; what of the four effects is harmful, and that two of a kind lie side by side). Now every one is noticed.
- **A second look** at the finished step found eight things, each checked and mended: a creature's own spell didn't grow where it strikes later; Recursion repeated a spell that calls somebody, and a chance to come was drawn, where a hundred stood already; a duel, a guard or a class's poison "on the summon" was
  passed over without a word; a barrier of its own was a share of the HP of its file; the test for one who goes home couldn't fail; this text said that nothing of the fallen adds to a burst, and its classes do; what the Pale Monarch holds was refused as GM9's, not A12's alone. 18 rules more broken for it (`m2.py`), each noticed.
- **Run** (Debug, CPU Vulkan, with the model packs beside the data, GM7's other steps as of A10; not the whole suite): every `Battle*` test, `Spell*`, `GameSpells*`, `OldSummons`, `OldCasting`, `OldClasses`, `OldTurns`, `OldVulcanicCharge`, `StageEffects`, `Judgement`, `MagicReference`, `OldGameReference`, `LibraryRecordLayout`: 1,400 tests, all pass.
  After the last tests were added: these of the spells and of the battle's state again with every other test class that has to do with a battle (`Mind`, `OldMind`, `OldBlows`, `OldRewards`, `RandomPlay`, `GameSession*` and others): 615 tests, 614 pass; `PickerScreenTests.ASaveThatCantBeWrittenSaysSo` fails, as known, where the tests run as root.
  After the second look (`9a5c5f67`): every `Battle*`, `Spell*` and `Old*` test class, `GameSpellsCast`, `StageEffects`, `Judgement`, `Mind`, `RandomPlay`, `MagicReference`, `LibraryRecordLayout`: 1,507 tests, all pass.
- **Joined with the answers of 2027-01-01**, and GM7-104 built: two tests of a burst that reacts (`ABurstReacts`, `WhatABurstSetsOffFollows`), and that the arc and the bolt don't, in theirs. The first of them found that a reaction's rest was left out where whoever struck had fallen.
  Five rules broken one by one, each noticed. Run again (Debug, CPU Vulkan): every `Battle*` class but those that draw the stage, and everything of spells, the old games' battles, classes, minds, mods, saves and records: 1,454 tests, all pass.

**Not checked:** how it looks on the screen (nobody looked at a picture; the card's and the icons' words are tested as text). The creatures of the game aren't there (GM9): what 16 spells' creatures do was played with one creature made up for all. No battle was timed: what is held is asked for with every number of every fighter while somebody who was called stands (nothing is asked where nobody was).

**For later steps:**

- *A11* is in: a cast of a creature that waits on a moment goes through `Happens`, not `Comes`: like every answer it meets no guard. `status-immune` and `speed-loss-immune` a creature holds for itself alone.
- *A12*: `SpellPart.Summon { FromFallen: true }` is refused with its name; `CallIn` has one place where a body has to be taken. `Falls` is called for everybody who falls (`Fell`, last), so only its line in `LaterSteps` is missing for anybody else; `EnemyFalls` has no call. Three old scenes of `summon-friendly` go on then.
  The Pale Monarch ("every chance its side has to defeat an enemy outright is doubled") holds `DefeatChanceTimes` for all allies: it is refused as "A12". As A12 takes that effect off `LaterSteps` it has to let a creature hold it too (`Battle.CanHold`, the list for others; `LastingIn`) and ask for it with `ClassEffects` where the chance is rolled; else the spell would be refused as "GM9"
  (`BattleSpellSummonsTests.WhatWaitsForItsStepIsNamedByThatAlone` fails then, and says so).
- *A15*: no dispel takes what a creature has by its spell: all of it is `Incurable`.
- *A16*: the minds of those who were called, and 31 old scenes that end where the old one casts.
- *A20*: what classes add to spells' summons and how many they let stand (`IsCrowded` is the one place); thirteen old scenes wait for it.
- *B3 and GM9*: a creature's hits have the spell's status by `while`, its own file mustn't say it again. Whatever a file makes a creature hold that `CanHold` doesn't know stays refused as "GM9".

### The answers of 2027-01-01, built (GM7-72, 76, 77, 81 to 85, 90, 93 to 95, 98, 100, 106)

What the user's answers to the 36 open questions changed in the rules. (GM7-103 and GM7-104 are in the steps A11 and A14, GM7-105 and GM7-107 in A14; GM7-73 comes with A15, GM7-74 and GM7-75 with A13. The rest was built as answered.)

- **"Less damage" without a limit** (GM7-77) is of all damage: `OfNoHit` (`Battle.SpellEffects.cs`) lowers what is no hit, a burn, a poison, a status's toll, the rest of one that a reaction or a spell deals at once, by the bearer's wards against its element and by what they always take less
  (`DamageTakenPercent`, and `IncomingAttackDamagePercent` that names no kind of attack and no number of hits), for spells, classes and gear. HP given as a price, and those above a maximum that falls, are no damage.
- **A Connected Balancer's part** of a loss can defeat the ally who takes it, also of Immolate's fire, which leaves its caster the last HP (GM7-76). It is a loss like any other to them: what they take less of counts on their part.
- **What a spell can end or steal** (GM7-81; `IsBuff`, `Battle.SpellHits.cs`): everything helpful that was put on somebody: barriers, HP each turn, life-steal, less damage taken, wards, charges on the weapon, what the next spell gets and what waits for a blow. Not: what nothing takes away, a status (Blessed),
  what somebody does or is (a stance, a guard over another, a season, a trap, a duel, a foretelling) and a taunt. "If the target has no buff" asks the same. A stolen maximum takes the HP above the old one with it (`LoseSurplus`). A class's skill (the Nullblade's Unraveling Edge) ends the same ones since GM7-106, the oldest first.
- **Lament** (GM7-82): what the caster or another ally gets by the damage, by the target's fall or by a healing's surplus (`IsGain`, `Battle.SpellTargets.cs`) comes once, after both targets, and goes by both together; "your most wounded other ally" is neither of the two. Missed at one it goes by the other; missed
  at both there is nothing of it, also not of a part beside the share ("5 % of the power and 30 % of the damage"). A drain is carried with each hit, as before.
- **Hemorrhage Halo** (GM7-83) doubles the same Bleeding once at most: a status remembers it (`BattleEffect.Status.Strengthened`, in the save field 6 of its record).
- **Mana Transfer** (GM7-84) gives no more than the ally has room for. **A Battle Standard** (GM7-85) gets no part of a healing that is shared out and is nobody's "most wounded ally".
- **A charge reacts** (GM7-90): what it adds to a blow meets what the one struck bore before the attack as a spell's hit does, with the reaction's damage, statuses and Action Points; what the same attack has put there is met by none of its own charges, whichever hand or target. What somebody wears or has
  laid against hits still answers the blow alone, once. The numbers shown before an attack have the reactions in them.
- **The off hand** (GM7-93): its blow is charged for its share, a quarter of the power, by which all that goes by the power is a quarter too; a status comes by its whole chance, and Armor is passed by for both hands. One attack is used for both, also where only the off hand hits.
- **What heals by a weapon's damage** (GM7-100), a spell, a class, an armour or an artifact, goes by the whole attack: the blow's share as ever, and with each charge as much more as makes the whole right.
- **Nobody aims it** (GM7-94): a bolt at "a random enemy" or "another enemy", a later strike of that kind and the Starfall Orb's star can take somebody in a Shadow Step.
- **A turn meter isn't pushed back** on whoever is immune to harmful effects or Steadfast (GM7-95), by a spell or a class; new is the event `PushRefused`: "Bandit Captain shrugs off Gale Spear."
- **Action Points taken from the same next turn add up** (GM7-98), roots and imbalances too: two Paralytic Toxins on the same enemy take 4. In the old game the larger counted; the comparison with its battles names the one scene where that shows.
- **The Augmentation Circle** (GM7-72): `QuestionBeforeRaise` gives the window's question before a rank in a chance that is at 100 % already: "Effect chance is at 100% already: this rank changes nothing. Buy it for … all the same?"

**Checked:** each rule has a test that breaks with it: 49 rules broken one by one in one build, by a switch. 42 were noticed at once, six only after tests were added for them (a later bolt at one in a Shadow Step, both targets' surplus, the second target left out of "your most wounded other ally", an answer to a charge, the blow's rest in a healing, stacks that come to
a doubled status); the last, a question before a rank that does change a chance at 100 %, can't come up. The layout of `battle.effect.status` and the fixture `battle.state/every-part` are recorded anew, version 1 (GM7-P12).

**Run** (Debug, CPU Vulkan; not the whole suite): every `Battle*` class but those that draw the stage, and everything of spells, the old games' battles, Augmentation, classes, minds, mods, saves and records: 1,215 tests, all pass. **Not checked:** how any of it looks on the stage; nobody else has read it yet.

### Steps A17 and A19: learning, the Augmentation Circle, the shops of the Tower and the Institute (2026-12-26)

Rules only: a hero in, the hero after it out. The windows are C5 to C8. In `Game/Statventure.Game.Data/`:

- **`Magic/SpellLearning.cs`.** A `Learner` is whoever learns: the hero, or the hero and a companion. The spells and the level are the learner's own (SP13), the money is
  always the hero's.
  - `WhyNot`, `Learn`, `QuestionBeforeUnlearning`, `Unlearn`. Refused, in this order: no tower teaches it, its creature isn't there yet (GM7-10), known already, the level, the
    coins. Who is refused gets the very same sheets back.
  - A tier's spells are meant for level 1, 10, 20, … 90 and can be learned up to ten levels early, as before (`LevelOf`, `EarlyLevels`; the stock's draws ask the same two now). Who is too young
    even for that is told the first level at which it goes: a spell of tier 4 "is learned from level 20".
  - The price is the spell's own less the classes' percents, which are added up and handed in (GM8), a part of a Silver dropped. A tenth off 650 is 585; a whole Silver isn't
    lost to a double's rounding any more (GM6-31).
  - Unlearning gives nothing back for the spell and half of what its ranks cost. The question says so when there are ranks.
- **`Magic/Augmentation.cs`**, made for a place (`MagicPlace`, as `RuneTrade`).
  - `Spots(spell, who, caster)` is the circle's list: each thing the spell offers in the approved order, its ranks and their most, what the next rank changes, what it costs, why it
    can't be bought. `WhyNot`, `Raise`, `QuestionBeforeReset`, `Reset`.
  - **What a rank changes comes from `SpellNumbers`**, with the ranks as they are and with one more: the power, the Mana, a summon's three percentages, else each place of the spell's
    text whose number changes ("2" → "3", "10%" → "12%"; GM7-49). So menu, book and cast can't differ.
  - **Where the text has no number for it** (Fireball says neither its Burning's 15 % nor its turns), the numbers come from the spell's parts, as a text would show them (`SpellPlaces.Numbers.cs`):
    the draft wants every spot to say what the next rank adds (3.3). A status that takes or heals what the spell says has that times its strength ("15%" → "16.5%"); one whose numbers are its
    own (Exposed) has the share of them ("100%" → "110%"). How the window words that is C7's.
  - **Where a rank adds nothing, before and after are the same:** a small number that is rounded (9 Mana, a power of 8), and a chance that is at 100 % already ("100%" → "100%"). Such a rank
    is still on sale, at its full price; before one in a chance that is at 100 % already the window asks (GM7-72: `Augmentation.QuestionBeforeRaise`, which C7's window shows as it does the question before a reset).
  - **The price:** the k-th rank of a *spell* costs k tenths of its price at the Tower, whatever it raises (AUG 6). At the Institute a quarter less. To the nearest Silver, a half up,
    as the Institute's other prices. The approved table comes out whole (a price of 600: 60, 600, 3,300 and, at the Institute, 2,475). For a spell of 650: 65 … 650, together 3,575; at the Institute 2,683, as each
    rank is rounded by itself.
  - `DiscountOf` is the one place where a discount of the circle is said. The Church of Talos (10 %, 40 % for Lightning and Wind; GM13) and the Spellweaver (GM8) come in there;
    nothing of them is built.
- **Ranks in what a spell no longer offers** (GM7-45): `KnownSpell.OnlyOffered(spell)`, called by `SheetCorrection.Correct` after the limits when it is given the spells, as
  `SaveGame.Corrected(…, spells)` and `GameSession` do. A line in the log says it happened.
  - **Their part of the money:** which rank was bought when, and at which discount, isn't kept (one sum, GM7-P15). So each rank stands for the same part of the sum: with 2 of 5 ranks two
    fifths go, a part of a Silver with them. It is fair on the whole, not to the Silver: the first ranks of a spell are its cheapest.
  - The limits come first: ranks above them take no money along, as in A23. A spell the data doesn't have stays as it is (GM7-P14). Without the game's data no rank goes.
- **`Shops/MagicShops.cs`**, for a Tower (with its settlement) or the Institute: `Goods`, `PriceOf` (a piece, a spell), `Buy`, `WhyNotLearn`, `Learn`.
  - The Institute takes 85 % for staffs, wands and clothing (`TradeRules.InstituteFactor`, as before) and 80 % for spells, both to the nearest Silver. Runes stay
    `RuneTrade`'s, selling stays `TradeRules`'.
  - **Doctor's Orders is forged at the buyer's level** (R11): shown and sold at it, with the parts and slots of the one on the shelf. 30 Platinum at every level; the
    classes' discount is taken off as off every price.
  - A spell whose mod is gone isn't on the list. It stays on the saved shelf.
- **`shop.institute`** (`Shops/InstituteStock.cs`, version 1; GM7-P16): window, staffs and wands, clothing with Doctor's Orders at its end, spells. `StockMaker.StockUpInstitute` makes it, for twelve
  hours as every shop's (GM6-3), draw for draw as the old one. `Corrected` keeps what can lie there and Doctor's Orders alone of all masterworks (W 23: the old Institute sold what it found).
  - It is **field 7 of `town.state`, which stays at version 1**: nothing stored a `town.state` then. Since 2027-01-01 `save.game` does (GM6-202; Towns.md: a new field is a new version once saves
    have it). Its layout and its fixture were recorded anew. Keen Harvest's count (GM8) is field 8 (`Towns.md`).
- **`ShopGoods.Of(items, spells)`**: the spells for sale are the catalogue's that a tower teaches and whose creatures are there (`SpellCatalogue.HasCreaturesOf`, GM7-10: a creature is there when
  `data/creatures/<id>` is a record). When GM9 brings the files the summons come on by themselves. The 32 of the 549 aren't offered until then. The
  game itself teaches the spells whose files are there: A5's, then A6's.

**Otherwise than in the old game**, each named in `OldMagicShopTests` with its place and what the port says there:

| | Old | Now |
| --- | --- | --- |
| W 2 | every loading made the goods anew | they stay for their window |
| W 23 | an opened Institute kept a sword among the staffs, a staff or a seventh robe among the clothes; a Tower's shelf with one odd thing was made anew whole | what can't lie there goes, the rest stays |
| W 23 | a spell far too high, or a creature's, had a "Learn" button that did nothing | the reason |
| R11 | Doctor's Orders had the level the hero had as the shelves were filled | the buyer's |
| W 4, GM6-5 | bought at the Institute, sold dearer elsewhere by a Treasure Seeker | no shop pays more than it costs there |
| GM6-31 | a third or an eighth off could lose a whole Silver | it doesn't (166 of 7,048 prices are a Silver dearer) |
| W 19 | a companion learned a spell of any level, at a Tower only | as the hero, by the companion's own level; the rules teach one at the Institute too (whether its window does is GM11's) |
| GM7-P14 | a spell whose mod was gone was dropped at the next start; the question before was "Unlearn Nothing?" | it stays and isn't shown |
| | an open Tower's window went on teaching its spells in another city | who goes away leaves it |

**New sentences** (the old ones stay as they were): "That spell is no longer on offer.", "Summon - Wolf can't be learned yet: what it calls isn't there.", "Fire Bolt is known already.", "Comet is learned from
level 20.", "That spell isn't known.", "… Its 3 ranks are undone, and half of what they cost comes back: 1 Gold · 95 Silver." (of one: "Its rank is undone, and half of what it cost …"), "Fire Bolt unlearned.
1 Gold · 95 Silver paid back for its ranks.", "This spell holds 10 ranks.", "Power is at its highest rank.", "This rank costs 65 Silver.", "Fire Bolt has no Summon Might to raise.", "Fire Bolt: Power raised to rank 1
for 65 Silver.", "Reset Fire Bolt? Its 3 ranks …", "Fire Bolt has no ranks.", "Fire Bolt reset. … paid back for its ranks."

- **Checked:**
  - `OldMagicShopTests`: A2's 61 price lists (7,048 prices: all 388 old spells and every class that lowers them, at the Tower, the Institute and for a companion) and its 193 visits,
    with the old 388 spells (GM7-P17) and goods for six hours: goods draw by draw, after each click the purse, the pack, the spells, the shelves, the question and the status line, at each look the list with its
    prices and buttons. 52 visits differ, each named with the reason and the port's exact words: another wrong answer at such a place fails too. The anvil's clicks are taken over from the old results (GM6 holds it), the
    circle's are `OldRuneTests`'; "Use" (B4), the book's and the map's words (C2, C4, C8) aren't compared here.
  - `AugmentationTests`: the approved price table whole; all ten ranks of all 549 spells at both places; both limits; a reset after two different discounts; a full purse; each new spell's spots beside
    `SpellNumbers` with the rank bought. What the circle says where the text has no number (a status that takes something, one that doesn't, two numbers in one part), and where a rank adds nothing any more
    (a chance of 80 %: "80% → 96%", "96% → 100%", then three times "100% → 100%"). **No spot is silent:** each kind of part and each of the 62 lasting effects alone, as a season's too, with ranks in strength, duration
    and chance: whenever a rank changes the spell, the circle says a number that changes, and only then (`NoPartIsPassedOver`). `NoSpotOfTheGamesSpellsIsSilent` asks the same of every spell in `data/spells/`, so A5's and A6's
    are held to it as they are merged.
    `SpellLearningTests`: each of the 517 learned at a Tower at the first level it is offered from and with exactly its price, a level less (with the level it named) and a Silver less refused; the 32 with
    creatures; what both places draw at levels 1 to 100 can be learned there; unlearned and learned again; a summon with none, one and all of its creatures. `MagicShopsTests`: the Institute's goods at every level, their window, a save, Doctor's Orders at five levels,
    no piece sold dearer than it costs there (480 pieces, both classes' bonuses), and 4,800 clicks at random in which the money is right to the Silver, never below 0 nor above the most.
    `KnownSpellTests`: GM7-45 by hand and through the real session, with a mod, without the mod, without data. `OldStockTests` still draws from the old 388.
  - 87 rules were broken one at a time (levels, prices, discounts, both limits, whose coins and whose level, the money back, GM7-45's share, what lies on the Institute's shelves, its hours and draws, Doctor's Orders, the summons, how two states
    are compared). The tests noticed 84 at once; the other three (one creature of two is enough, the creatures' files aren't asked, any file of that name will do) have a test of their own now (`ASummonComesWithItsCreatures`)
    and are noticed. For what the circle says of effects, a rank at its end and the refusal's level another 28: 26 were noticed at once, the other two
    (a part inside another, the parts' numbers beside the text's) after a line more in the tests.
- **Run**, with the model packs beside the data: 3,846 tests of the game passed, in three runs of one build, since the machine was started anew twice. One didn't, `PickerScreenTests.ASaveThatCantBeWrittenSaysSo`: it locks
  a folder, which root can open all the same. Not run to their end: the tests that draw figures, pictures and live views (`ItemPicturesTests`, `GarmentReferenceTests`, `LiveViewsTests` and their like).
  After the mends (what the circle says, the refusal's level) the 287 tests round spells, stocks, shops, saves and mods passed again.
  Of `Statventure.Tests` the classes that load the game's library, the end-to-end tests, the packs' and the records' (597): all pass with the model packs beside them but three of `EntryListTests`, which don't know the
  shops' pictures in this step's older base and were mended in the joined state already (e9546e45). The rest of that project was not run. No asset, data file or pack was changed, so no pack was made anew.
- **Not checked:** the packs' game with spells to learn: there are none in its data yet, so the shops' own draws were tried with the drafts' 549. An effect's strength, duration and chance in the
  circle were tried on parts made for the tests and on A5's first 138 spells, in a copy joined with A5's first half and A8 (280 tests round spells and the magic shops:
  all of this step's passed). Once they are merged, `NoSpotOfTheGamesSpellsIsSilent` asks each new file by itself.
- **Left out:** the windows with their notes, circle and sounds; that nothing goes on in a battle, on the way or with an encounter waiting (the caller's); the discounts of the classes
  (GM8 hands them in), of the Church and its place (GM13); what a companion's window says (GM11).

`Battles/State/FighterState.cs` corrects a battle's sheets without the spells, as before: a hero comes there corrected, and a rank in what isn't offered does nothing there (A7).

### Step C1: captures of the old windows of magic (2026-12-26)

`Tools/Scripts/make-magic-references.sh` plays the old game, unchanged, in Chromium and captures the Magic Tower with its
rune circle, the Institute of Magic with its anvil, the spell book with Dev Mode's catalogue, a companion's spells and the
twelve Tier 10 scenes in 76 states at the scales 1 and 1.65: `Golden/magic-ui[@1.65].json.gz` (every state) and
`Golden/magic-<state>[@1.65].png`, 13.3 MB together (the towns' 62 states: 11.0 MB). At 1.65 only four states have their
picture (`LARGE` in the script): `tower-spells-learned` (a faded row, a message), `fitting-narrow` (the circle with a golden
slot), `book-details`, `book-small`.
`Reference/magic-capture.js` makes the hero, puts them in Alderkeep or on the Institute's island, opens the window as its
button does and presses the window's own buttons; each state is a line in its `STATES` and checks that it got where it says.
With a folder, and state names if wanted, the script writes there instead, all pictures at both scales, and also the pictures
as a player saw them (`magic-<state>-whole.png`), which aren't committed.

- **Shared with the towns' captures** (Towns.md, "Step B1", whose rules hold here too): what both need is in
  `Reference/window-capture.js` (the seeded draws, the clock at 10:00 on day 1, the question answered and written down, the
  hero, taking and measuring a window) and `Tools/Scripts/capture-windows.sh` (Chromium, the fonts, the files).
  `town-capture.js` and `make-town-references.sh` keep only what is the towns'. Made anew with them, the 69 pictures of
  the towns are byte for byte as they were, and so are their two data files but for the hashes added (next point).
- **The hashed files of the old game** (`SOURCES` in each script) are those that make a window and those that write its words
  and numbers: beside the window's own script the forge's and the shops' rules (`forge-engine.js`: every rune's and piece's
  name, effect and price; `shop-engine.js`), `world-engine.js` (the places' names), and for the companion's sheet
  `combat.js`, `races.json` and `Warrior.json`. The towns' list lacked such files too. It has gained `shop-engine.js`,
  `forge-engine.js`, `alchemy-data.js`, `alchemy-engine.js`, `world-engine.js`, `world-region-data.js`, `consumables.json` and
  `artifacts.json`. A sentence changed in one of them fails `TheCapturesAreOfTheOldGameAsItIsNow`.
- **The same every run:** every state starts its own draws, so it doesn't depend on those before it. A second run gave every
  committed file byte for byte, and the 76 states played backwards gave the same states and pictures at both scales. One
  thing in the old page is drawn anew, by the order in which its class files arrive: the companion's sheet shows the first
  class of that order (once in six runs the Archer instead of the Warrior). `magic-capture.js` puts the classes in the order
  the game lists their files; with the files arriving the other way round every state is the same.
- **What the states stand on:** Ser Alrik, a human of Level 30, with 1 Platinum 40 Gold 75 Silver. For the rune circle he is
  of Level 85 with 12 Platinum, a longsword with three slots (a Rune of Cinder in the first) and a full plate with two empty
  ones worn; in the pack two bows alike with two slots, a greataxe and a robe whose slots are full, a dagger and a staff
  without any, and six kinds of rune. For `tower-spells-mythical-dark` he is of Level 90, and the draws are those of seed
  163: about one shelf in seventy has a spell of tier 10. The book holds 14 spells of all twelve elements, a summon among
  them; 40 of 94 Mana.
- **Masked in the committed pictures:** the room, the anvil, every drawing of goods and the parchment's grain, as in the
  towns'. The rune circle with its signs and the runes in its slots, the slots' small marks in a list and the Tier 10
  drawings stay, since they are what C6, D6 and D7 build. In the markup their insides are out too.
- **A Tier 10 scene** stands at 45 % of its 1.9 s (0.855 s), its six animations paused there; the timer that ends it is left
  out. It is played over the character sheet, by the game's own `TierTenCinematics.play`. In the flat picture its ground is
  `#080b17` without the page behind, which the old one lets through by a third.
- **Not in the captures:** what only `:hover` shows. A row pointed at has its details and its small window, not the colour
  under the pointer (as in the towns'). `book-refused` shows that colour, since a pressed button inside a row gives it too.
  The circle's turning is stopped at its beginning. Spells on the battle's stage are left out (the survey marks them as
  unsure).
- **What they found in the engine, mended after Blink's source** (`length_utils.cc`, `absolute_utils.cc`, `block_node.cc`): a
  box with an `aspect-ratio` keeps to the limits of its other side too. The rune circle (`height: 100%; max-height: 380px;
  aspect-ratio: 1`) was as wide as its height before the limit, 383 px instead of 380. And a box whose size comes from the
  ratio isn't smaller than its content, also where it is positioned: a slot of the circle with its rune is 0.53 px taller
  than wide. The new layout fixture `aspect-limits` (71 boxes, measured in Chromium at 1, 1.65 and a page zoom) holds this;
  every other layout fixture and capture is as it was.
- **One known difference:** symbols of the companion's sheet in `companion-spells`. ▣ and ◈ stand up to 1.5 px lower than
  Chromium's, and the box round the ▣ of a tab is 1 px less tall (2.4 px at 1.65). At 1.65 the box round ♟ is 0.6 px, one
  pixel of the screen, taller and that round ✦ 0.6 px less tall. It is the gap "a `line-height: normal` line takes a
  fallback run's ascent but not its descent or line gap" (Engine-Plan.md, found in GM1 step 7, waits for the user's go),
  and the first captured line that meets it. The test names each of these nine boxes and lines with how far it is off, to a
  tenth of a pixel (`KnownDifference`): one more, one less or one off by another amount fails it.

`MagicWindowReferenceTests` (in `Statventure.Tests`) checks, as `TownReferenceTests` does (both through `WindowCaptures`),
that both scales have every state, that the pictures are the ones the files name and have the state's size, that the captured
files of the old game are today's, and that the engine lays out each state as Chromium did (but for the symbols named above).

**The states.** What changes in every one of them isn't repeated: the room (GM7's own pictures), the message that pushes the
panels up by 9.5 px, the focus lost after a press (survey, fault 1), the next goods as a time and not a countdown, the words
over the bright window (fault 16).

| State | What it shows | What the port does otherwise, or fault |
| --- | --- | --- |
| `tower-casters`, `-dark`, `-poor`, `-bought`, `-small` | six staffs and wands, one too dear; the same in the dark, opened with the key (the ring on "×"), the third pointed at; 5 Silver: "Cannot afford" on each; the first bought: "Sold out", the message; at 820 × 600 | |
| `tower-spells`, `-end`, `-poor`, `-learned`, `-narrow` | twelve spells with their rings, a summon's details with four faded boxes; the list's end; 5 Silver; one learnt: "Known", "Already known"; at 900 × 700, names cut by "…" | what matters for choosing is missing (fault 21) |
| `tower-spells-mythical-dark` | the survey's `-scale`: Worldheart Bastion, "Tier 10 · Mythical", 6 Platinum 50 Gold | |
| `tower-runes`, `-details`, `-bought` | 24 runes, "×1 owned" and "×2 owned"; the details of the Rune of Crimson scrolled to their end, a rune too dear; one bought | |
| `fitting-empty`, `fitting-none` | the empty circle and its hint; "None of your forged weapons or armor has a rune slot." | |
| `fitting-pieces`, `fitting-pieces-dark` | five pieces with their slots' marks, "Equipped", "×2"; the small window of the sword and, in the dark, of the robe | |
| `fitting-piece` | the sword in the middle, one rune and two empty slots, "Remove all runes" | an epic name in dark violet on dark blue (fault 16) |
| `fitting-runes`, `fitting-runes-armor-dark`, `fitting-norune` | an empty slot chosen: the four kinds that fit the sword; the six that fit the armour; none | nothing says why a rune is missing (fault 13) |
| `fitting-placed`, `fitting-placed-one`, `fitting-poor` | two runes placed, "Fit 2 runes · 60 Gold"; one placed and another slot chosen; 10 Silver: both buttons faint | |
| `fitting-fitted`, `fitting-removed` | fitted: the message, the circle empty again; both runes removed, asked "Remove all 2 runes from the …": the piece stays | |
| `fitting-small`, `fitting-narrow` | one rune placed at 820 × 600: the circle covers "Fit rune", its lower half is below the window; at 900 × 700 all of it is there | fault 15 |
| `tower-sell`, `-empty`, `-small` | four kinds, a favourite's ★, "Sell all non-favorites · 3 Platinum · 30 Gold"; none; at 820 × 600 | |
| `tower-sold`, `tower-sold-copies`, `tower-sold-rest` | the survey's `-sold` and `-question`: one sold, without a question; both copies of a favourite, asked; all but favourites, asked | |
| `institute-casters`, `institute-spells` | the Institute's five tabs, 15 % and 20 % off | "Price 1 Gold · 62 Silver" over "Shop price 1 Gold · 90 Silver" (fault 8); "the tower's masters" (fault 9) |
| `institute-clothing`, `institute-clothing-end-dark` | seven pieces; the last one, Doctor's Orders, 30 Platinum, too dear | no word of when they change (fault 10) |
| `institute-fitting` | one rune placed, another slot chosen | "Fit 30 Gold" in the list, "Fit rune · 24 Gold" on the button (fault 7) |
| `institute-anvil`, `-pieces`, `-options`, `-chosen`, `institute-reforged` | the free slot; a staff, two wands alike and a companion's worn one; 26 handles; a handle and an ink changed; reforged: a new name | as the shops' anvil (Towns.md) |
| `book-empty`, `book-one`, `book-list`, `book-details`, `book-end` | no spell; one; fourteen; a spell's details; the list's end with a spell of tier 10, "Use" faint for want of Mana | |
| `book-damage`, `book-none` | the filter Damage: seven; "No damage spells known." | |
| `book-used`, `book-refused`, `book-unlearned` | Fire Bolt used: 12 Mana gone for nothing; Lesser Heal refused, "can only be cast during combat", both with the pressed spell's details, since "Use" can't be reached without them; Fire Bolt unlearnt, asked: its details are gone | fault 5 |
| `book-dark`, `book-small`, `book-narrow` | in the dark, a spell without power (faded boxes); at 820 × 600; at 900 × 700 | |
| `book-dev`, `book-catalogue`, `book-catalogue-search-dark` | Dev Mode: the "+"; the 380 spells not yet known; those with "bolt" in their name, in the dark | |
| `companion-spells`, `companion-learn`, `companion-book` | Mira Fenwick's part "Training & abilities" at its end: three spells and "Browse available spells"; what the Tower teaches her; her book | "[X]" instead of the number (fault 19) |
| `vignette-axiom`, `-flame`, `-ocean`, `-bastion`, `-sky`, `-winter`, `-storm`, `-dawn`, `-eclipse`, `-worldseed`, `-bloodsun`, `-silence` | the twelve scenes, for D6 and D7 | only in the classic battle view (fault 6); the aura stands beside the drawing (below) |

**Found here, in no survey:**
- The aura behind a Tier 10 drawing isn't round it. It grows from the picture's upper left corner, since its rule has no
  `transform-box` (the drawing's own has one), so at this moment it stands about 33 px to the right and 13 px below.
  Nothing for the port to keep: the scenes are new.
- Eventide Absolute's disc never becomes a crescent, though the survey (7.3) says so. The drawing has a dark cover for it,
  but the cover's second arc has a radius of 64 for a chord of 148. An arc too small for its chord is scaled up, here to 74,
  so it runs back along the first one and covers nothing: the old disc stays full. Whether the new scene shows the crescent
  that was meant is a question for D7.

### Step D1, first part: Fire's spells in battle, samples (2026-12-26; approved the same day: GM7-53 to GM7-59)

How Fire's spells look on the stage: the pattern for the other eleven elements. **The user's two changes** come with the next part: a spell looks strong from tier 5 on ("high" below), and then sky and ground turn warm while it lasts (GM7-56, GM7-58).
**Samples only:** nothing is in the game's data or in a pack, and the battle has no spells to show yet.
`Tools/Models/stage-drawings/spells.py` draws them beside `draw.py`, with its pen, and writes them into `samples/` beside itself (its README says how). That folder is laid out as the game's data is. The films lay it over the
data exactly as a mod's folder is laid over it, so the game's own player shows it. A later step only moves the files. `BattleLooksFilms.Spells` takes the films, with a made-up cast.

**A moment has a name:** `<moment>-<element>-<kind>[-many][-high]`. The moments are `cast`, `flies`, `falls`, `impact` (the sounds' word), `miss`. The particular name is looked for first, then the plainer ones:
`impact-fire-support-many-high`, `-many`, `-high`, `impact-fire-support`. 24 entries and 27 drawings; five more entries show the other way for the questions. Harm has four forms (one or all, low or high) and can miss; help and calls have two (low or high),
so help for the whole party is the same light on each.

| Moment | Low tiers | High tiers |
| --- | --- | --- |
| the caster, harm | a ring of flames on the ground; flames are drawn in before the fist and grow to a small sun | the ring is larger, candles of flame stand on it, sparks rise; the sun is larger |
| the caster, harm to all | the ball is thrown down before the feet and breaks there; the fire runs from that spot | the sun is thrown up and out of the picture |
| the caster, help | the ring in gold; a small light before the breast, which goes up with the hand and opens over it: an upright flame in a halo | larger; lights rise beside the body |
| the caster, a call | the ring; the same light becomes a hoop of fire that turns over the hand | larger, with the candles |
| to one enemy | a narrow dart of flame, held by its tip: it begins at the hand and ends at the chest | a turning sun with a crown and a long tail, which grows on its way |
| at one enemy | a flash at the chest; behind the body flames sweep on, away from the caster, and fly apart | the sun breaks over the body; behind it a column of fire in storeys shoots up, a ring of fire runs out over the ground, flames stand at the feet, the stage shakes a little |
| at all | fire runs along the ground to each and shoots up round its legs | a sun falls on each: it breaks, a smaller column, the ring, flames at the feet |
| a miss | the dart passes behind the neck, shrinks and goes out in a puff of smoke; the running fire passes behind the feet and dies there, with low smoke on the ground | the sun passes in the same way; the fallen one strikes the ground beside its target, a few flames, smoke |
| help arrives | small upright flames light up in a round about the feet, rise and go out; a few lights beside the body | the same, and wings of golden fire open behind the body |
| a call arrives | a dark gate with a rim of flames opens in the ground; flames stand up round it; the newcomer rises out of it; the gate shuts as it stands | the gate is larger, five tall flames close behind the newcomer |

**What will miss is aimed beside its target from the first** (0.9 to 1.6 m on the stage). In the first films it flew to the body like a hit, and only the word said that it hadn't struck. The entry of the miss takes the drawing over
where it is, in the same size.

**What keeps it apart** (set beside each other in one picture). *Burning* hugs the body with upright tongues and stays. *Wildfire, Melt* have one great smooth flame. *Hellish Rebuke* has a star of straight spikes round the chest. A Fire spell's harm has a direction and no spikes to all sides:
the dart's flames sweep back like a mane in the wind, all others stand up from the ground. (The first low hit was a blossom of flames round the chest; as small as on a phone it was the Rebuke.) There is no *Fire Bomb* in the game's data; the flasks' burst is glass. Fire's help is gold and cream, with no red and nothing jagged, and all of it goes upward; Blessed is a
nimbus and a risen hero a shaft of light. Whoever stands in harmful fire leans toward a dark red-brown, so the body stands dark before the flames; whoever is helped leans toward cream.

**Faces and numbers stay free:** what is before a body stays below the chest, or is gone within a seventh of a second. (The great sun hides its target's face for 0.1 s, as it arrives and as it breaks.) The column is red where the numbers float, and orange only below.

**Times,** seconds at the full pace. The way is the films': 322 px to one enemy.

| | leaves the hand | the number | the next beat | the fire is seen until | longest number / next beat |
| --- | --- | --- | --- | --- | --- |
| a one-handed blow | | 0.58 | 0.88 | | |
| a flask | 0.38 | 0.64 | 0.86 | | 0.76 / 0.98 |
| a crossbow | 0.43 | 0.69 | 0.91 | | 0.81 / 1.03 |
| a bow | 0.60 | 0.86 | 1.08 | | 0.98 / 1.20 |
| **low, one enemy** | 0.40 | 0.66 | 0.88 | 1.02 | 0.78 / 1.00 |
| **high, one enemy** | 0.40 | 0.72 | 1.02 | 1.21 | 0.86 / 1.16 |
| **low, all** (four) | 0.40 | 0.63 to 0.81 | 1.03 | 1.16 | 1.02 / 1.24 (eight) |
| **high, all** (four) | 0.40 | 0.74 to 0.92 | 1.22 | 1.38 | 1.04 / 1.34 (eight) |
| **help** (one; three) | 0.28 | 0.38; 0.38 to 0.50 | 0.62; 0.74 | 0.96; 1.08 | 0.56 / 0.80 (eight) |
| **a call** | 0.28 | the newcomer from 0.52 to 0.88 | 1.00 | 1.00 | |

- **The last of the fire is still seen as the next beat begins:** 0.13 to 0.19 s after harm, 0.34 s after help. What is left by then are the pieces that fly apart. The next beat doesn't wait for them. Only the gate must be shut: the
  next beat may be the newcomer's own.

- The bolt flies as an arrow does. The great sun is slower (0.20 s and 0.38 ms for each px, at most 0.46). It is to be seen coming, and it is still over sooner than a bow shot.
- At one enemy every cast is over sooner than a bow shot over the same way.
- At all, low: the ball is on the ground 0.07 s after the throw and the fire runs on from there. It arrives when an arrow would have.
- At all: 60 ms from one to the next, but 0.24 s (low), 0.30 s (high) and 0.18 s (help) from the first to the last at most, so eight take hardly longer than five. The nearest is struck first. This is slower than a bow
  shot: at the longest by 0.04 s (low) and 0.14 s (high). It shows up to eight numbers where the bow shows one.
- A help's number comes 0.10 s after its light. The old game took 0.38 s.
- What a spell lays takes hold 0.22 s after its hit. In the first films Burning began in the same moment, and both were one heap of flames.
- The old game's cast lasted 0.62 s in its pose, and its effect came after 0.30 s.
- `CastTimes` in `BattleLooksFilms.Spells.cs` holds them for C4.

**The clip.** What is thrown at foes uses `cast` with a staff, a wand, a free hand and any other weapon: it was made for all of them, and what gathers does so before the fist, never on the staff's head, since an entry
doesn't know what is held. Help and calls use `skill` in the samples, the weapon or hand raised overhead: nothing is thrown at the foe, and it lets go 0.12 s sooner. So it stays (GM7-57).

**What C4 needs (found with the made-up cast).**
- A `Shows` cue stops everything that flies. Where fire runs to each enemy, each hit must stop only its own.
- What will miss must be known when it is let go: its way ends beside its target (`CastTimes.FliesPast`, `RunsPast`, `FallsBeside`). A miss's entry begins there.
- The fire that runs begins 0.07 s after the throw, and not at the hand.
- What falls must be as large as whoever cast it, as what flies is. The stage gives it the target's size: on a goblin a small sun appeared in the middle of the sky. (`AsLargeAsCast` in the films.)
- What flies is turned as its way leads down or up. What runs along the ground must stay upright.
- `Appear` lets a newcomer grow. To rise out of the ground its figure has to begin 2.1 m below its place and come up in 0.36 s, from 0.24 s after the gate opens; the ground hides the rest. The films move it so.
- The marker `cast` (frame 24) isn't among the frames `BeatTimes` knows.
- The caster's entries know the clip's times by themselves: the ball leaves the hand at 0.40 s, the light goes up with it from 0.21 to 0.27 s. If the clips change, `THROWN` and `lit()` in `spells.py` must follow.
- An entry whose name begins with `miss` stays where it happened while the figure leaps back: the spells' names keep to that.

**What carries over to the other elements.** All times, places and sizes; the caster's ring; what is drawn in before the fist; the ring on the ground at a high arrival; the gate; the halo, the hoop; the round of small lights; the
dark or bright lean of the body; the last picture that flies apart. They need only a table for each element: three or four colours for harm, three for help, and the element's *tooth* (on every ring) and *bit* (what is drawn
in, what flies apart, what stands round the feet). So `fire_moments()` can become one function for all.

**What each must bring of its own,** nine drawings: the bolt, the great one and how it breaks, what runs along the ground, the arrival low (which has a direction) and high, what stands up from the ground at each, what stands round a
gate, the high help. The shape that tells it apart (a proposal, to be judged as
samples again; harm opens or strikes in its own way in each; spikes or petals to all sides round the chest are the Rebuke's, so every low hit has a direction):

| Element | Its tooth and bit | Harm, low / high | At all, low / high | Help, high | Not to be taken for |
| --- | --- | --- | --- | --- | --- |
| Basic | a cut gem | a star of seven points that breaks and flies on / a lance of runes that bursts into shards | runes light up along the ground / stars fall | a dome of flat panes | Exposed's wedges |
| Water | a breaker's crest | a jet with a curled head, a splash that is thrown on past the body / a wave that breaks over the body | a wave runs through / a column of water falls on each | a bell of clear water | Soaked's puddle, Steam |
| Earth | a square block | a thrown rock that breaks / a slab that tilts up out of the ground | slabs tilt up in turn / boulders fall | a low wall rises round the feet | Cracked's cracks, Topple |
| Wind | an open curl, never filled | a thin crescent / a whirl that narrows upward | long lines run through / a whirl goes over each | feathers that circle | Off balance's gust, a miss's swish |
| Lightning | a zigzag | a zigzag from the hand / one from the sky | it leaps from one to the next / one from the sky on each | a cage of thin sparks that stands still | Shocked, Electrocute |
| Ice | a six-sided crystal | an icicle, long splinters thrown on past the body / spikes grow from the ground and shatter | spikes run along the ground / hail of icicles | a great flake as a shield | Chilled's crystals, Flash Freeze |
| Holy | a ray | a beam from above, a ring of rays / a pillar with a rose window | rays fan out over the ground / a beam on each | an arch of light; it comes **down**, Fire's goes up | Blessed's nimbus, `rises` |
| Dark | a crescent | a crescent with a trail / a black sun that **closes** round the body | shadows creep along the ground / night falls on each | a cloak that closes | Hexed's eye |
| Nature | a leaf | a thorn, a burst of leaves / vines shoot up and blossom | roots run along the ground / a storm of blossoms | a wreath of leaves | Rooted's roots, Overgrowth |
| Death | a pale wisp | a wisp with a skull / a scythe's blade that sweeps through | mist runs along the ground / skulls sink on each | a pale lantern | Withered's leaves, Devour |
| Blood | a heavy drop, a thorn | a long drop, a crown of drops / a crescent of drops with thorns | thorns run along the ground / red rain | drops that come back in a round | Bleeding's wound, Exsanguinate |

Fire opens, Dark closes, Holy comes down, Lightning is there at once, Wind has only lines: so four at once can be told apart before their colours are seen. Lightning, Holy, Earth and Nature had no flight in the old game but came from the
sky or the ground after 0.14 to 0.20 s; they need no `flies`, and are quicker for it.

**Checked.** `spells.py --check` holds the files to the script and says what couldn't be seen well (README). Its first version missed a moment that wasn't there, flames the ground cut off, what stood too long before a face, and a flight that went through the body; it has a rule for each now. Broken in
30 ways on a copy, it noticed each. `SpellSampleRecordTests` reads every sample with the game's own records, and holds: each form of a spell finds a look of its own, the gate is shut as the newcomer stands, a miss goes on where its flight passed. It
failed for each of 16 samples broken on purpose. These tests, the films' and those of the stage's effects and drawings pass on the CPU Vulkan (78). The whole test run was not made for this step: nothing of the engine or the game changed, only tools, samples and tests.
The films (CPU Vulkan, the interface at its usual size, 720 px high): every moment at both tiers is in one of them, the three that the first films left out among them. All were looked at in single pictures, twenty a second (`22-light-warm` ten a second); a second reader went over the first films, and
what he found was mended. What was wrong and is mended: the great sun flew through its target and the hit was the weakest picture; flames behind a body stood on a cut edge; the low hit was the Rebuke's star; a miss flew into the body; the bolt jumped back as it was thrown; at all enemies nothing left the hand;
the lamp hung in the air before the hand was up; the gate was still open in the next beat; the smallest pictures were knots of ink; two hits were critical, which a spell's never is (SP20); smoke was a dark stone; the smoke of the fire that missed stood close behind a crouching body; a small sun hung in the sky where one fell on a goblin.
For the first 0.3 s of the great hit there is more flame in each picture than in the last one of the sun's flight (counted in the film).

**A known fault, left as it is:** what breaks on a small body has the body's size, as every entry of the stage has. On a goblin the burst is therefore smaller than the sun that struck it.

**Not done:** Tier 10's arrival after its scene (D6). Spells on oneself, on the fallen, over several turns, "one and the others" (splash): they have no look of their own yet. The sounds (D3).
**Not checked:** a graphics card and Windows; the interface's other scales; larger and smaller bodies than a man's as the target of one spell (the sixteen have a hobbit and a goblin); a fight on narrower screens; "Reduce motion" (each entry says at which moment it stands; the test holds that something is drawn then, nobody has looked at
it); what sixteen fighters cost a frame with a spell at all.

### Step D2, first part: a strong spell's light, the pattern as functions, Basic (2026-12-27; shown to the user: GM7-78, GM7-88, GM7-89)

**The light** (GM7-56, GM7-68). While a strong spell lasts, sky and ground turn toward its element's colour and back. The figures, the drawings, the names, bars and numbers keep theirs.

- It is a sixth kind of part of a stage effect, `StagePart.Light` (record `battle.stage-part.light`; the parts' union is of version 2 with it): when it begins, how long it lasts, its colour (high above, and the ground's), the colour of the
  sky where it meets the ground, how far the sky turns, how long it takes to come and to go. A mod uses it like any other part.
- **It can't flash:** neither its coming nor its going can be set shorter than 0.2 s, both are soft at their ends, and it must last as long as the two together.
- **Several at once are one light** (`StageLight.Together`), no stronger than one, and it comes and goes no quicker: there is one level for the whole stage. It rises while any light is there that hasn't let go, falls when the last one has, and is dark when that one is gone. So a spell
  at eight looks as one at one does, only longer, and where one light goes while the next comes it stays. Between two colours it goes over from one to the other.
- **A light that is cut off** (a status that ends, whoever bore it gone, a flight that arrives) still goes softly, in its own time. One in an effect that repeats goes on without a gap. With the page left or the battle over it is gone at once.
- **"Reduce motion": there is none.** The whole sky would leap to it and back. If movement is allowed again in the middle, it doesn't come in late. What is skipped shows none either.
- The sky is the page's own background, so a sheet in the light's colours lies over it, under the figures' picture, and is there only while there is a light. The ground is a model and leans itself (`ModelInstance.Tint`, as a figure's), its shadows with it: 0.8 as far as the
  sky, so whoever stands on it is seen as before.
- **By night** the light's colours are as much darker as the stage is (`StageLight.Daylight`). The plain stage is always by day; the regions' own set it (GM10). The films set it for theirs.
- Every strong entry has one (`-high`: tiers 5 to 9), of the caster and of what arrives, but not the flight. The caster's stays until the longest flight ends, an arrival's until that of a next spell right behind it begins to come. So one spell is one light, and
  two spells in a row are one light too.

**The pattern** is `pattern.py`: the drawings made of an element's tooth and bit, and all 24 entries with Fire's times. An element is a file of its own (`fire.py`, `basic.py`, `water.py`): its three letters (tooth, bit, a round of teeth), its nine own drawings, its table. Fire's 56 files are byte
for byte what they were, but for the light in its ten strong entries. The README beside the scripts says how to draw the next.

**Basic,** in steel blue (GM7-27). Nothing of it is bent: cut gems, flat panes, and in them signs of stones joined by lines, as constellations are. Its light is silver grey.

| Moment | Weak | Strong |
| --- | --- | --- |
| the caster | a ring with the points of cut stones; stones are drawn in to one that grows, seen from above | larger, with gems that stand on the ring; the day turns silver grey |
| to one enemy | a star of seven points that turns, three straight streaks behind it | a lance, long and level, in its shaft a row of joined stones that light up one after another toward the head |
| at one enemy | the star breaks on the chest; its points fly on past the body as shards | the lance bursts; behind the body dark shards of unlike length and its three signs, each on a pane of its own, stand up to the far side and fly apart |
| at all | runes on dark panes run along the ground, the foremost lit; at each a great one rears up on the near side, falls on the body and breaks: its pieces, the sign in pieces with them, fly on past it | a star with a broad straight trail falls on each, cracks, and comes apart into its own dark points and two panes with signs, up and to both sides |
| help | small stones light up round the feet, rise and go out | the same, and a dome of flat three-cornered panes that stands on the ground behind the body, then parts and rises |
| a call | a gate with a rim of points; slabs with slanting heads stand up round it | larger, and a doorway of straight beams with a stone in its peak behind the newcomer |

- **Its three signs are made up.** Strokes alone always were a letter of somebody's: of the first four, three were nearly signs of Unicode's (Old Hungarian, Old South Arabian, a Canadian syllable), and before them there had been a 7 beside whoever was struck, which looked like the damage. So they are small
  stones joined by lines. The panes that run and those a star throws up are too small for them (nothing but ink lines): three stones in one outline stand there. The signs were laid beside every sign GNU Unifont draws (Unicode's basic plane but for Korea's syllables, and much of the rest), both ways round: none has the shape of one (the nearest 0.83 to 0.90 alike, the old ones 0.92 to 0.97). None turns like a hook or is a rune that was made a badge of hatred.
- **What differs from Fire's sizes** (all times are Fire's): the star is broader than the dart, so it is less long and held by its middle. The lance grows out of the hand to nearly four times its length and is held by its tip; its end is never nearer than 0.7 m to the middle of the caster. Where it misses it goes on faster, for its head is farther ahead. The falling star is a third larger.
- **Two drawings more than the nine:** the falling star (`falls`; Fire's sun falls as it flies) and how it breaks (`fallen`). Five shared ones are drawn anew: what gathers, the chips before the legs, the frame over the hand of a call, the gate, the doorway.

**What keeps it apart** (set beside each other in one picture, also as small as on a phone, red-green blind and without colour). *Exposed* is wedges that point at the body from all sides; Basic's shards point away from it. A barrier (*Guard*) is one plate before the body; the dome
stands behind it and is of many panes. *Hellish Rebuke* has its spikes all round the chest: the weak star breaks to the far side only. *Chilled* and *Frozen* are the nearest: crystals that stand in the ground, white and pale blue. So nothing of Basic's stands in it at whoever is struck (gems stand on the ring of a strong caster only), what breaks is dark outside and lies anyhow, and
a sign is in every strong hit. What is left of a strong miss at all is a ring without an ink line and a few small stones. **For Ice this means** six-sided crystals that grow out of the ground, in *Frozen*'s paler, greener blue.

**What was wrong and is mended.** The strong hit was a flower, then ice. The frame over a call's hand was a cogwheel. The dome's white panes made a help's number hard to read: behind the head none is white. It hung half a metre above the ground: now it stands there, its rounds higher in the middle, as they are seen from above. What a fallen star throws up was twelve narrow shards with dark rims, at
sixteen fighters a black bush, then white shards with three more before the legs: ice again, at every size. The great rune at each stood whole behind the body, a shield that guarded it. The lance lay over the caster as it was thrown. White lay behind the number, a shard's face and a sign: what is over the head now is dull. What is left of a miss was
a knot of ink, then *Chilled*'s ring of spikes.

**No flash** (counted in the films' pictures, thirty a second, as the web's rules for flashing light do: a point's brightness goes up and down again by a tenth). A strong spell turns the whole sky once to its colour and once back, whatever happens meanwhile and at however many. More than three times in one second only the
points change that an outline or a sign passes over: 5 % of the picture at most (Fire's approved films of step D1: 6 %; the rules' limit is a quarter of what one looks at).

**Checked.** The light: tests of the sky's and the ground's colour through it, of one, two and eight lights, cut off, by night, without movement and with the page left; fifteen breaks of it noticed. The samples: `spells.py --check` is clean, and noticed 33 breaks of the pattern, of Basic and of the light on a copy; of the faults above it now names the lance over the caster, the white behind the number, the knots of ink and two elements' lights that are alike; a shield, ice or a flower only the eye sees. `SpellSampleRecordTests` go through every
element, and failed for each of six files broken on purpose. Fire's 56 files compared with the approved ones: 46 byte for byte the same, ten differ by their light alone. The affected tests (stage, effects, light, drawings, figures, numbers, looks, records; 226) and `SceneTintTests` pass.
The films (CPU Vulkan, thirty pictures a second), looked at in single pictures (fifteen to thirty of each second around what happens): Basic weak and strong at one enemy, at all, a miss of each, help and a call weak and strong, a strong one by night, weak and strong at all among sixteen; Fire's strong ones at one and at all with
their light.

**Not made as films** (the entries are there, and the films' names): Basic's strong help for the whole party, its strong ones at all and its help by night, two strong ones in a row (a test holds that their light is one).
**Not checked:** a graphics card and Windows; the whole test run; the light over a region's own scene (there is none yet, GM10: whatever stands there must lean as the ground does, or it keeps its colours); two lights of different elements at once have been tested, not looked at; and what "Not checked" of step D1 says.

### Step D2, second part: Water (2026-12-27; shown to the user: GM7-79, GM7-89)

Everything of it is a breaker: a back that rises, a crest that curls over, and white foam on its **outer** edge. Fire has its dark there and its light within. Its blue is the circles', a little fuller; help is clear water, toward green, with no dark in it. A strong spell's light is a deep teal. The file is `water.py`.

| Moment | Weak | Strong |
| --- | --- | --- |
| the caster | a ring with small crests that all run one way; water is drawn in from all sides to a ball that rolls | larger, with breakers that stand on the ring and run round it; the day turns a deep teal |
| to one enemy | a jet: a long stream whose head curls over | a wave as high as it is long, its crest curled over what is before it |
| at one enemy | the jet bursts on the chest; three crests of unlike length are thrown on past the body and fall as drops | the wave stands up on the side it came from, comes over the body in a high bow, strikes the ground behind it and is thrown up from there |
| at all | a low wave runs along the ground to each, rises behind it as it goes through, and runs out | a column of water falls slanting on each, its head all foam; it breaks at the feet, and two crests go up, one to each side |
| help | bubbles light up round the feet, rise and burst | the same, and a bell of clear water, a pale sheet within a dark edge, that springs up behind the body, curls over and runs down to the ground with a white hem; it falls into bubbles all at once |
| a call | over the hand a whirl; a whirlpool opens in the ground and breakers stand up round it | larger, and two great breakers behind the newcomer, one much higher than the other, that close over it and fall away |

- **What differs from Fire's sizes** (all times are Fire's): the jet is shorter than the dart and grows by more than twice on its way, for a long one lay over the caster's arm. The column is held near its middle, for its foam is broad. What is left of a miss is drops, and has no ink line.
- **Its own drawings** are all but the seal's ring: a breaker's back and face are two lines, and no other element has such a shape.
- **What keeps it apart** (one picture, `apart.png`: Fire, Basic and Water beside each other and beside what they must not be taken for; also as small as on a phone, red-green blind and without colour). *Soaked* is a flat puddle and drops that hang on the body: Water never lies still, and its foam is white. *Steam* throws up a
crown of smooth, pale fingers under a cloud: a fallen column throws up two crests with foam, dark blue. *Chilled*, *Frozen* and *Flash Freeze* are straight edges and points: Water has none. Basic's blue is grey and its shapes are cut.
- **For Ice, Earth and Wind this means:** no curled crests with white lumps on them; Wind's curl needs another sign (thin lines, open, nothing filled).

**What was wrong and is mended.** The first splash was thin arms with a drop on each: they looked like tadpoles. Crests thrown out evenly were a peacock's tail, evenly round a flower, and curling inward an artichoke. A whirl with crests all round was a cogwheel, the whirlpool's three arms a badge: both are one long turn now. The two breakers of the great gate, as high as each other, were a heart. The column had a point at its top and was a crystal. The drops of a miss, all of one size in two rows, were a sign for rain. A dark body
before the dark wave was hard to see: the wave has two broad light streams behind it. Whoever was struck turned so dark a blue that by night one hardly saw them: a middle, greyer blue now. The bell had a streak behind the head, where the number is read; then its dark body with five white streams was a gate hung with icicles. The drops flew tail first: thrown, the round end goes ahead, and falling too. What washes about the feet, and what a miss leaves, was black hooks: they are larger, and what is left of a miss has no ink line.
Its light and Basic's were the same blue, for whoever doesn't tell red from green most of all: hers is a deep teal now, Basic's a silver grey (at least 8 apart in Lab for everybody, on the ground and in the sky).

**No flash** (counted as for Basic). More than three times in one second only the points change that a moving outline passes over: 8 % of the picture at most, where the great wave with its light streams flies past. A strong spell turns the sky once and back.

**Checked.** `spells.py --check` is clean, and noticed 20 breaks of Water on a copy. `SpellSampleRecordTests` failed for each of six files of Water's broken on purpose, and pass with all put back. Fire's files are untouched.
The films (CPU Vulkan, thirty pictures a second), looked at in single pictures (fifteen to thirty of each second around what happens): weak and strong at one enemy, at all, a miss of each, help and a call weak and strong, a strong one by night, the strong help for the whole party, weak and strong at all among sixteen, two strong ones in a row (their light is one). At eight enemies the sky takes as long to its colour and back as at one (measured in the pictures of Basic and of Water: 0.25 s and 0.45 s, once).

**Not made as films** (the entries are there, and the films' names): the strong one at all and the help by night. **Not checked:** a graphics card and Windows; the whole test run; and what the first part's "Not checked" says.

### Step D2, third part: Earth (2026-12-27, mended and approved 2027-01-01: GM7-112)

All of it is hewn stone, thick and heavy, no two alike: a lit edge above, a dark one below, a corner broken off. What is thrown falls down, what falls lands, and dust goes out along the ground from there. Its brown is the circles', a little brighter; help is sandstone in the sun. A strong spell's light is a dark brown under a dusty sky, darker where it meets the ground than Fire's. The file is `earth.py`.

| Moment | Weak | Strong |
| --- | --- | --- |
| the caster | flat stones are laid in a round, one after another; small ones are drawn in from all sides to a rock that grows | larger, with squared stones that stand on the round; the day turns brown |
| to one enemy | the rock is thrown: it turns over and over, dust behind it | the rock is thrown to the ground, and a slab as high as a man breaks out there and comes on along the ground, leaning over what is before it |
| at one enemy | it breaks on the chest; three great pieces are thrown on past the body, fall, lie and sink | the slab falls over the body behind it, cracks from edge to edge as it lands, breaks in three, the pieces jump, lie and sink, clods go up and come down |
| at all | slabs tilt up one after another along the ground to each; there two short ones break out, no higher than the hip, lean away, fall flat and sink | a boulder falls on each and breaks in two: its halves stand beside the body as high as the chest, lean away, break on the ground, lie and sink |
| help | small squared stones come up in a round about the feet, stand, and sink; others are lifted past the body | the same, and a low wall behind the legs from one side to the other: three courses, gaps in the uppermost |
| a call | over the hand a round of flat stones turns; in the ground a square shaft opens, kerbstones about it, and squared stones pile up round it | larger, and two standing stones behind the newcomer, the one toward the enemy lower, across which a third comes down and lands aslant; as the newcomer stands it breaks in the middle, and its halves go down with the two |
| a miss | the rock goes on behind the target, falls, lands, breaks there, its dust at that moment, lies and sinks | the slab goes on past the heels, falls over behind the target and breaks; a boulder at all breaks beside it |

- **What differs from Fire's pattern.** A moment is seen as long as Fire's, but its pictures change faster where something falls: every 0.04 to 0.06 s in the place of 0.06 to 0.08, and there are more of them, so that what falls moves in every picture and what lies has the time to sink. The great one is the first that comes **along the ground**: `stands` in an element's table. It grows from its foot, whoever casts it throws to the ground first (as at all), and it must stay upright: **C4 must not tilt it to its way**
  (the stage tilts all that flies; the films set it right for this one as they do for what runs at all). The rock grows by nearly three times on its way, held at its middle. **What misses** has drawings of its own (`bolt-past`, `great-past`, `run-past`): what flew is taken over after 0.04 s, as large and where it was, and all of its way on is in the pictures; no smoke of the pattern's comes with it (`dust: None`).
- **Its own drawings** are all of them, the caster's round too. It has a fourth colour, its dust. Its light turns sky and ground a little farther than the others' do (.74 of the way, theirs .62): blue sky and brown earth halfway between each other are grey, which is Basic's.
- **What keeps it apart** (one picture, `apart.png`: all five elements beside what they must not be taken for; also as small as on a phone, red-green blind and without colour). *Cracked* is lines on the body and *Topple* small reddish rubble before it: Earth's stones are large, square and lit, and stand behind the body or lie at its feet. *Guard* is one plate before the body: a slab never stands still and whole behind somebody: in the hit's second picture it falls,
  and one that misses leans and moves on. The help's wall is of courses and reaches the hips. Basic's gems and panes are blue, thin and pointed; *Frozen*'s crystals stand upright: Earth's slabs are thick and lean. *Turn to Stone* has no look yet: whoever draws it has grey for it.
- **For Wind this means:** no lumps of dust that lie on the ground; what it lifts may fly, for it is light.

**What was wrong and is mended.** The gate was a square frame; it is a shaft now, with uneven kerbstones. Dust was a loaf of bread; it is lumps of unlike size. A puff with chips in it was a face: no dust where the rock breaks on the chest. A slab with both corners off was a coffin. The small stones' lit edges were notched: they have two clean faces. The last pieces of a hit went out in the air: they are heavier now, land first and lie, and the heap sinks
instead of ending at once. The help's wall was as high as a rampart, of small bricks: it is lower, of fewer, larger stones. The great gate's third stone lay level, just before the caster's head: it lies aslant. Whoever was struck turned nearly black. The strong spells' day was a grey umber; it is brown and gold now.

**Read by a critic, and mended.** Strong at all was no stronger than weak at all (1.1 times as much of the picture at its largest; Fire's 2.3): the weak slabs are fewer and lower, the boulder's halves larger; now it is 2.8 times as much (Wind's 2.5). A jagged crack stood in the middle of the slab and the boulder as they came, the sign for high voltage and Lightning's: a stone is whole until it breaks, and then the crack runs from edge to edge.
Stones were gone as they stood (the great gate's third one was a bench over the newcomer's hips): every one sinks until nearly nothing is left, the struck slab's pieces in three pictures. What missed shrank in the air and burst against nothing. The stones round the weak gate stayed as its kerb drew together: both go down at once. Its light was Fire's where sky and ground meet (8 apart in Lab, 7.3 for whoever doesn't see green; 14.4 now), and by night wherever one looked (3.9; 6.3 now).

**No flash** (counted as for Basic). More than three times in one second only the points change that a moving stone passes over: 6.6 % of the picture at most (the strong one at all; two strong ones in a row 5.6, a strong call 5.1, a strong one at one enemy 4.9). A strong spell turns the sky once and back, two in a row once together.

**Checked.** `spells.py --check` is clean, and noticed 33 breaks of Earth, of its files and of what the pattern learned for it, on a copy. New in it: a stone that is gone while it still stands or much of it lies there, that shrinks on its way, hangs in the air or has a crack that begins at none of its edges; what missed and doesn't go on where the flight ends; a strong one at all that covers no more than the weak one; lights that are alike where sky and ground meet or by night.
`SpellSampleRecordTests` failed for each of eight breaks of Earth's files and four of Wind's, and pass with all put back; the affected tests (stage, effects, drawings, figures, numbers, looks, records; 236) and `SceneTintTests` pass. Fire's, Basic's and Water's files are untouched.
The films (CPU Vulkan, thirty pictures a second), all seventeen made anew and looked at in single pictures (every one around what happens, every second one of the two among sixteen): weak and strong at one enemy, at all, a miss of each, help and a call weak and strong, a strong one by night, the strong help for the whole party, weak and strong at all among sixteen, two strong ones in a row (their light is one).

**Not made as films** (the entries are there, and the films' names): the strong one at all and the help by night. **Not checked:** a graphics card and Windows; the whole test run; Earth beside Turn to Stone, which has no look yet; and what the first part's "Not checked" says.

### Step D2, fourth part: Wind (2027-01-01; approved the same day: GM7-113)

All of it is lines: long, thin, open, nearly level; nothing is filled, and no ink line goes round them. Each is a light line on a dark one that is broader below, so it is seen before a bright sky, on the grass and by night. Its green is the circles', the dark one darker; help is paler, down in the morning sun. A strong spell's light is a dark green under a pale, yellowish sky. The file is `wind.py`.

| Moment | Weak | Strong |
| --- | --- | --- |
| the caster | gusts run round the feet and leave the round; before the hand long ones are drawn in and wind themselves up, empty within | larger, and gusts lift off the ground as they run round; the day turns green |
| to one enemy | a thin crescent, its belly ahead, two level lines drawn out behind it, longer than it is high | a line with a wound head is thrown to the ground, and a whirl as high as a man rises there and comes on along the ground |
| at one enemy | the crescent parts as it reaches the body, its halves go on above and below and grow; its lines run on past it, two of them with heads that turn up | the whirl stands round the body and turns, wide at the feet; over the chest it bends away from whoever sent it, as a storm's does, so face and number stay free; then it lets go of the ground and winds itself off upward |
| at all | long level lines run along the ground to each, and through them, and on | a whirl comes down aslant on each, its wide end ahead, stands over it, turns, and lifts again |
| help | feathers come up about the feet one after another, go round, and rise; others drift up past the body | three great feathers, slim, climb round the body on two long gusts from the ankles to the belt |
| a call | over the hand gusts turn about an empty middle; in the ground the eye of a storm opens, a dark hole into which long gusts run, and others stand round it | larger, and behind the newcomer a whirl that opens upward, as a storm's does, bends away from the enemy, and winds itself off from the ground up |
| a miss | the crescent goes past, and its lines run on, shorter and shorter | the whirl comes apart as it passes, and its rounds run on behind the target as level lines |

- **What differs from Fire's pattern.** All times are Fire's, but the weak hit has nine pictures of 0.04 s in the place of six of 0.06, so that the crescent grows before one's eyes. It has no ink line (`ink=False` in an element's table) and throws no sparks (`glints=None`). The great one comes **along the ground** as Earth's does, and like it must stay upright: **C4 must not tilt it to its way**. The strong help has no small feathers beside the great ones. What is thrown to the ground is a drawing of its own (`thrown`), and so is the whirl that missed (`great-past`, as Earth's).
  Nothing bursts before the chest, at one enemy or at all, no smoke comes with a miss, and before the legs run lines instead of what stands there with Fire.
- **Its lines run from behind the body to before it.** So a round is two drawings that lie in the same place, as large and at the same time (`…-before`, and `joined` for the caster's round and the gate's). In the strong hit only the rounds no higher than the hips pass before the body.
- **Its own drawings** are all of them; it has none of the three letters the others are made of.
- **What keeps it apart** (one picture, `apart.png`: all five elements beside what they must not be taken for; also as small as on a phone, red-green blind and without colour). *Off balance*'s gust is the nearest: two or three short bands with an ink line that stay about the legs. Wind's whirl reaches over the head, and sky and ground are green with it; its weak lines go through the body and never round it. A miss's swish is two arcs as high as a man, a weapon's cut a broad filled one on the body: Wind's crescent is slim and trails lines longer than it is high.
  *Wildfire*'s two rings are closed and belong to flames: none of Wind's closes, and a whirl's rounds climb. Water is filled and has round ends; its foam's white lies on blue.
- **For Dark this means:** its crescent with a trail must be filled and dark: a thin light one with level lines behind it is Wind's.

**What was wrong and is mended.** The weak crescent had horns as long as the lines behind it and was a magnet; it is slim, its horns are short, and the lines are longer than it is high. The whirl's rounds lay level over each other, thin, and over the head they were loose clips: they are broader, climb as they run, and each begins where another ends. The lines at all were as thin as a hair on a phone. What was thrown to the ground, two lines behind a ring, was a
hare's ears; it is one line with a wound head. The strong help's feathers went round on one level and heaped up on either side; they climb. A feather light to its tip was a leaf; it has a bare quill and a dark tip. The near half of the caster's round and of the gate's hung lower than the far half, so each line broke off at the side; and before the struck one's legs turned rounds of another size than behind: both go on now where the other half ends. The whirl stood straight, and green, slim above and with a yellow arrow over it, it was a fir hung with garlands, by night most of all: its middle sways, and now it bends over as well. At all, what was left at the end was a hook with a dot under it, a question mark: the dot is gone.

**Read by a critic, and mended.** The strong help's feathers lay behind its green number, before the arm and the chest: three are left, slimmer, and below the belt's height. The whirl's near rounds crossed face and throat as it came and struck, and white bands lay behind the number: it bends away above the chest, its slim end trails on the way, and what closed round the chest is gone. The call's uppermost round lay about the caster's head: the whirl is lower and hangs to the other side.
What missed at one enemy looked like the hit for five pictures: it comes apart as it passes. The crescent was twice as high in one picture, one arc as high as a man, like a miss's swish: it is parted from the first one and grows over three. The whirl's first pictures were still a fir: it leans, its rounds are of unlike width, and one is fewer above the head. Left as it is: at all, where one stands behind another, the rounds about the hips of the one behind lie behind the other's number for about five thirtieths of a second, as Water's foam and Earth's stones do there; the number has its dark edge and can be read. By night Wind's ground was too near Fire's for whoever doesn't see red (4.4; 5.3 now). By night all lights are nearer each other than by day, for the night is dark: the check asks for 8 by day and 5 by night (the nearest two are 10.1 and 5.3 apart; the nearest helps, held to ground and sky by day, 8 at least).

**The game filled three outlines otherwise than they are drawn.** In the strong hit as the whirl winds itself off, and in the strong call, a dark triangle stood within a round for two pictures. Where a round is cut into its near and its far half, the strip's edge went a hair past the cut and straight back, and the game's filling stuck there. 281 of Wind's 1,796 outlines had such a corner, three were filled wrongly; none of the
other four elements' has one. They are gone (`onward()` in `wind.py`). `spells.py --check` names such a corner, and `StageDrawingsTests` holds the samples of all five elements, not only the game's own drawings, to being filled as they are drawn.

**No flash** (counted as for Basic). More than three times in one second only the points change that a moving line passes over: 4.9 % of the picture at most (the strong one at all; two in a row 4.5, a strong one at one enemy 4.3, a strong call 4.2).

**Checked.** `spells.py --check` is clean, and noticed 31 breaks of Wind and of what the pattern learned for it, on a copy. New in it: something bright with nothing dark of its own round it, a round torn in two, a line before the face, a weak one that is at once much higher than it came, something as bright as the number behind it (a help's green one too), a corner the game would fill otherwise. The tests are Earth's; `StageDrawingsTests` failed with the three outlines as they were. The films are the same seventeen as Earth's, made anew after the last change and looked at in the same way.

**Not made as films** (the entries are there, and the films' names): the strong one at all and the help by night. **Not checked:** a graphics card and Windows; the whole test run; Wind beside Dark, whose crescent isn't drawn yet; and what the first part's "Not checked" says.

### Step D4: the Augmentation circles, samples (2026-12-26; approved the same day: GM7-27 to GM7-37)

A lit circle for each of the twelve elements, a sign for each of the three kinds, the spots in every state, the empty circle with its slot. **Samples only:** nothing is in a pack, no program loads
them. `Tools/Models/magic-circles/` draws them by script as the stage's drawings are (its README says how), and makes six sheets, five mock-ups of the menu in the game's own stylesheets and three films:
`samples.py --out <folder>`.

| Element | The crown outside of the ring | On the ring | In the heart |
| --- | --- | --- | --- |
| Basic | gems and fine ticks | runes | a star of seven points |
| Fire | flames, sparks | marks like flames | a triangle, four flames |
| Water | breakers with foam | a wave line | ripples |
| Earth | blocks of stone | a meander | two squares, one turned |
| Wind | long gusts | curls | three arms that curl up |
| Lightning | bolts on a jagged ring | a zigzag | a jagged star |
| Ice | clusters of crystals | flakes | a snowflake |
| Holy | the sun's rays over scallops | stars and dots | a rose window |
| Dark | the moon's phases before smoke | eyes, crescents | an eclipse, stars |
| Nature | a vine, leaves, five blossoms | leaves | a rosette of leaves |
| Death | skulls and ribs | tallies, hourglasses | three scythe blades |
| Blood | hanging drops between thorns | drops, thorns | three heavy drops |

**Shape before colour:** Fire and Blood, Dark and Death, Water and Ice, Holy and Lightning can be told apart in a picture without colours (looked at). The tones are near those of the battle's statuses
(steps D3 and D4 of `Combat.md`). **Basic and Death are asked,** since the sources disagree: their statuses (Exposed, Withered) and the elements' colours in the texts are steel blue and mauve, their old
spells on the battle's stage were violet and green. The sheets show steel blue, and mauve with bone; `circles-two-tones.png` shows both ways (`STAGE_TONES` has the other).

**The signs** lie on a disc in the middle: a sword on a burst (damage), a shield with a heart (support), a paw that comes through a gate (summon).

**The spots** lie on the ring, evenly, the first at the top. Each shows a small sign of what it raises (nine of them: the list of AUG 5) and:

| State | What is seen |
| --- | --- |
| empty | a broken rim, five hollow gems along the lower edge (three for the duration) |
| open: its next rank can be bought | a light round it and a small gold plus |
| reinforced | a gem is filled for each rank, the rim closes and grows a little, a round bead a rank lies on the line to the middle |
| all ranks | the rim closes in points; no plus |
| chosen | a cream ring with four small arrows |
| not to be had | dull, no light, no plus |

The five beads end before the ring round a chosen spot, so they can be counted there too. The hollow gems, the rim and the sign stand at least 3 to 1 from their ground in every element, and 2.2 to 1 where a rank
isn't to be had: Where an element's own tone is too dark for that (Dark and Blood above all), it is mixed with the next brighter one (`parts.lines`).

**The lists in a small window** (820 × 600): the ranks stand beside the name ("3/10"), and the element's word is left out, since the seal and the edge show it. The line below stays one line.

**The panel is dark in both themes,** as the rune circle's and the cauldron's are: the circles stand on one ground only.

**How the interface should draw them (recommended).** Each circle is six to eight drawings that lie over each other, each with one motion for the whole of it. The engine can draw them in three ways. Measured
with its own painter (Release, CPU Vulkan, a busy cloud machine; two runs; a circle of 434 px; four elements; the processor's work a frame, without the drawing):

| Way | standing | moving, scale 1 | moving, scale 1.65 | garbage a frame, moving |
| --- | --- | --- | --- | --- |
| inline SVG | 0.4 to 0.7 ms | 3 to 16 ms | 11 to 54 ms | 2.6 to 34 MB |
| each drawing painted once into a texture of its exact size | 0.2 to 0.5 ms | 0.3 to 0.6 ms | 0.4 to 0.6 ms | 0.13 to 0.17 MB |
| a fragment shader | not built | | | |

- **Recommended: the second.** SVG files, one a drawing, which a mod can replace; a small new kind of `ISurfacePicture` paints each once with the canvas at the surface's device size, `surface` elements show them,
  CSS turns, scales and fades them. Sharp at every scale, since it is painted anew when the size changes. It costs 4 to 6 MB of textures at scale 1, 12 to 16 MB at 1.65, and 60 to 770 ms once
  here for all the drawings of a circle (with a copy back to the processor that the real one doesn't need). It should be painted before the circle lights up, or a drawing a frame.
- *Inline SVG* is right for what stands still (the spots, the seals in the lists). What turns is cut into its pixels anew every frame, each path: `CanvasPaths` keeps a path by its transform.
- *A shader* would move for nothing, but twelve circles of shapes would be written as formulas, no mod could change one, and it needs a pass of its own. Not worth it here.
- **All twelve in the engine's painter:** drawn inline at 434 px with six spots, they look as in Chromium. 2.2 to 3.4 % of the pixels differ by more than 32 of 255. In Dark's picture, looked at closely, they all lie along edges, most of them at the spots, whose
  boxes lie on parts of a pixel (Chromium moves them to whole ones). The costs above were measured on the first drawings, before their last changes.
- **For whoever builds it (C7):** the canvas gives premultiplied colours, `DrawImage` for a surface expects straight ones: the new kind has to turn them back, as the measurement did, or say so to the painter. The
  drawing's document needs `BaseBackground` transparent. A layer drawn as a texture differed from the inline one by 2 of 255 at most.

**What moves:** the crown turns once in one to five minutes (Wind's in 46 s), or sways or breathes a little; the ring goes round in two and a half to five; the light breathes in 6 s; Fire's sparks rise, the bolts
flicker once in 5 s, the drops beat like a heart.
**Lighting up** (about a second, once): the empty circle fades, the light comes, the ring turns in, the crown opens, the spots light one after another. With "Shop animations" off (a class at the circle) or "Reduce
motion" every part stands as it is drawn, and the circle is there at once: in the engine's painter, for all twelve, 0 of 188,356 pixels differed after 0.7 and 2.3 s, against 40,000 to 102,000 while it moves.
**The films** last 6 s, one breath of the light. The parts turn too slowly to come round in that time, so a film's end fades into its beginning; that fade is the film's, not the menu's.

**What the drawings may hold:** paths, circles, groups, round gradients, dashes, an opacity as an attribute. No filter, mask, clip, pattern or text: the painter leaves them out. A glow is a gradient or three wide faint lines.
`samples.py --check` holds all 252 drawings to that and to their boxes, and also the contrast of a spot's lines in every element, the beads' number and places, and the spells of the mock-ups, whose tier, kind and
attributes must be those of their approved drafts. The camera stops if a mock-up's circle isn't as wide as the sheets say or a row's line breaks, and `samples.py` ends with a fault if a film jumps when it starts
over. Broken in 21 ways on a copy, each was noticed.

**A fault of the old game found on the way** (read in its drawing and seen in the samples' first pictures, not looked up in the old game itself): the sign of the Night rune fills nothing. Its crescent's inner arc has a
radius of 7 for a chord of 18, so SVG widens it until it covers the outer one (`old-game/scripts/forge-art.js`, `night`); only a hair of an outline is left. The samples have a crescent of their own; the rune's picture will need one here.

**Not done:** the sound of the lighting up (D3); the small changes when a rank is bought; the 36 circles of all elements and kinds side by side (C7); the tower's room behind the panels, which has no picture yet, so the mock-ups
show a dark ground there. Not measured on a graphics card.

### Step D8, first part: the Tower's sanctum and the Institute's hall, by day (2026-12-26; approved the same day: GM7-40 to GM7-43)

The two rooms of GM7-18, each by day with its people. Nothing is in a pack yet, no window shows them (C5, C8). They are built and painted as the shops' rooms are (`Towns.md`, "Steps C1 and C2:
how the rooms are made"; `Tools/Models/rooms/README.md`): the same camera, size, light and line, by `make-room.sh sanctum` and `make-room.sh hall`.

| Room | What stands in it | By day |
| --- | --- | --- |
| `sanctum` | a round chamber of dark stone; bookcases on two storeys with a gallery and a ladder; a tall pointed window with leaded panes and a rose of twelve panes in the elements' colours; a brass orrery; the blue circle on the floor with the twelve elements' signs; the bench with rune stones; an open crate of blank stones beside it; a rack of six staffs whose stones glow, clear of the gallery; a lectern; twelve candles and two open books in the air; a globe | the archmage (wide hat, long white beard) reads at the lectern to a young woman from the road and a boy; the runecarver cuts the sign of Wind into a stone |
| `hall` | white ashlar; three tall windows on the lake with sails, a wood and hills; a desk with a lamp; a cabinet with three white and four coloured robes; a slate on a stand with the sign of Holy in light; a banner with the Institute's crest; a star laid into the floor; a bench; in front, clear of the star, a basket of bandages and herbs, a crate of folded robes, the pupils' books with a satchel | the teacher draws the sign with a wand for two pupils, the girl holds up her hand, the boy tries a small sign over the palm he holds out between them; the healer kneels and ties the girdle of a new boy's white robe, which he wears over his clothes |

**What the game's data settles in the pictures** (`magic.py`): the twelve signs are those of the elements' runes (Tarot for Basic, Cinder for Fire and so on; Dark has a crescent of its own, since the old Night
rune's fills nothing: step D4). The six staffs are the game's own parts, each a stone, an element and a maker that `Assets/Data/data/forge/stones/` allows: ruby for Fire, sapphire for Lightning, jade for Nature,
obsidian for Dark, lapis lazuli for Ice, topaz for Holy. The light in their stones is drawn bolder than such small stones would show it.

**The four families** (the sanctum only): stone, floor, wood, brass and the land behind the window come from the family's rows (`tones.REGIONS`), the stone and the floor drawn toward the shadows' violet until they are dark
enough (`sanctum.dimmed`). Basalt has its bloodstones, as in the castle city's rooms. Magic's light, the books and the people are the same everywhere. The Institute stands in one place, so the hall has its own white stone and
is made with `--region oak` alone.

**What moves:** the candles' flames, the light of circle, candles and orrery (it breathes), motes over the circle and round the books in the air, dust of light at the chisel; in the hall the motes at the sign and over the
boy's palm, the steam of a cup, a faint breath of both signs' light. Magic's light is in the painter's group `fire`, with its colour from the room's own facts, so `moves.py` and the game need nothing new. The books and candles
in the air **stand still** (GM7-42): a book that bobs would need what lies behind it painted, a second picture.

**Dusk and night** exist as coarse drafts without people: the light alone gives them. From dusk on all twelve candles burn, in the hall the desk's lamp, at dusk also the two lights on the pillars; by night the moon stands over the lake.
The house folk (`archmage`, `runecarver`, `teacher`, `healer`) are functions of their own that take a face and how the hands are, so the other hours can dress the same persons.

**Behind the panels** (the General Store's window, since the towers have none yet): at 1440 × 900 every person is seen above the panels, in both themes, and the window's words read well over the white hall. At 820 × 600
all faces of the hall are free; in the sanctum the shop's line lay over the archmage's face, so that only his hat and beard were seen. For the shops that was left (GM6-185); here it is the main person, so the sample shows lectern, readers and
rack further to the right, where the line ends before his face. The user wants him where he stood (GM7-41): they go back with the next pictures; the rack stays clear of the gallery.

**The sun on the floor** falls by day so that windows with their bars can be made out on it: in the hall one on the free tiles before the class and the round top of another on the star, in the sanctum faintly the rose window over the circle's right rim. The directions were found by
casting rays from the floor for a grid of them. White stone and white cloth take the sun as a warm tone below white (`beam`, `floor` and the sun's own colour in the hall's `facts`): of the floor between y 690 and 1000 of the
finished picture 0.002 % is white, before it was 1.4 %. Both suns are small (0.2 degrees), or the bars would melt.

**New in the shared files**, each with a default that leaves the shops' rooms as they are: `Person.along_arm(edge=...)` colours the last of a wide sleeve as its trim (a ring of its own sank into the cloth); `Actor.step` puts a
foot a little forward, so that its tip shows under a long hem; `clothes.garment(cuff=...)` widens the cuffs of the hanging robes; the fact `fine` draws the ink thinner round a child's hand (`paint.py`).

**Looked at:** both finished pictures (1920 × 1350) whole and enlarged in parts, eight pictures behind the panels, four frames of each film (the game's own painter, 4 s), dusk and night of both and the sanctum's other three families small
and coarse. A first round was looked at by a critic and mended in fifteen points: hands and arms (the boy at the lectern, the runecarver's bent wrist, his mallet that wasn't on the chisel's line, the girl's raised finger, now an
open hand), a knot that wasn't on the girdle, shoes that were missing under two hems, staffs cut by the gallery's edge, cloth that came through its trim, a sleeve without its line before the window (the lake was put without ink:
what stands before such a thing loses its line too), sunlight burnt white, a small sign that read as a badge, an empty foreground, a crate that was a closed block, a banner hidden by the cabinet. Mended before that: two staffs had
a stone of another element (aquamarine for Ice, emerald for Nature), Basic had the star of the Rune of Vital Hit, the banner's sign now is the Institute's own crest from the old game, stars that turned their back, a cloak torn open
by an arm. `faces.py` has nine new faces; the 37 others are the same to the byte. `test.sh` was not run: no code or data of the game changed. The shops' rooms stay as they are: Tailor, Emporium, store by night and laboratory were built
with the old and the new scripts, with the same points, faces and materials to the byte (the painter's only change reads `fine`, which they don't give).

**Seen in step D4, not changed:** the circles' samples show Basic with the star of the Rune of Vital Hit too (`Tools/Models/magic-circles/elements.py`); Basic's rune is Tarot, a star of four points too, a little smaller, so it hardly shows.

**Not done:** the people of dusk and night (four scenes); the sanctum's other three families at full size; the packs, the windows (C5, C8) and `ShopRoomsTests`' list. The Tower's and the Institute's windows don't exist yet, so the check
pictures show the rooms behind the General Store's window with its words: whether the panels cover the same part there is for C5 and C8 to hold.

## Checks by hand on Linux

Each step that shows or sounds something adds its part here.

## Status

- **2026-12-25 and 26, A0 done (docs only, a cloud session):** the go, GM7-1 to GM7-3, four surveys (`Survey/magic-*.md`), this design, read by two others and mended (steps A23, A24 and B5 are new, GM7-19 to 25
  came of it). GM7-4 to GM7-22 are answered (GM7-11 goes to GM9). GM7-23 and GM7-24 are still to be asked.
- **2026-12-26, A1, A2 and A18 done** (a cloud session at night; not run on a graphics card, on Windows or on the user's PC): the old game's results for a spell's numbers, casting, runes and both magic places, and the runes' rules, each read by somebody else and
  mended (30 points, all held). Joined with GM5's and GM6's state and tested there: 1,191 tests of the runes, shops, forge, magic, inventory and looks, 1,190 passed; the other is this machine's known one, two pixels of `shield-buckler-roundtable`.
  The whole suites have not been run again on this state. GM7-26 is asked.
- **2026-12-26, D4's samples done:** the twelve circles, signs, spots, mock-ups and films, nothing in the game. GM7-27 to GM7-37 are asked.
- **2026-12-26, C1 done** (the same session): the old windows of magic in 76 states at two scales, read by somebody else and mended (6 points, all held). It brought a mend of the engine's layout (a box with an `aspect-ratio`) and a longer list
  of hashed files for the towns' captures too. GM7-38 and GM7-39 came of it.
- **2026-12-26, A3 and A23 done** (the same session): the `spell` record with its 40 kinds of parts, the seven old spells, the `effect` union's version 5, the known spells on `actor.sheet` version 3. A3 was read by somebody else and
  mended (17 points, all held); A23 is still to be read, with A4. D8's first samples are painted: both rooms by day (15 points of a second reader, all held and mended); GM7-40 to GM7-43 are asked. Being built: A4, A7, D1's samples.
- **2026-12-26, everything open answered** (GM7-11, GM7-23 to GM7-43): three not the recommendation, GM7-26, GM7-35, GM7-41. The circles are approved, the two rooms by day too.
- **2026-12-26, A4 done** (the same session): the 549 spells' numbers, read from the 24 drafts and held to them spell by spell; read by somebody else with A23 (6 points, all of A4, all held and mended; none against A23). GM7-44 to GM7-47 came of it and are answered the same day.
  **A7 done:** a spell's numbers and its text, read by somebody else (8 points, all held and mended). GM7-48 to GM7-51 came of A5 and A7 and are answered.
  **GM7-26 and GM7-38 built:** a favourite rune is asked about in every shop's words; the engine's lines with symbols are laid out as Chromium's (`Engine-Plan.md`, "User decisions" and the known gaps). Being built: A5 (Basic and Fire are done, Water), A8, A17 with A19.
- **2026-12-26, D1's samples of Fire are drawn and approved** (GM7-53 to GM7-59) with two changes: strong from tier 5 on, and a warm light then. Being drawn next, as samples: that light, Basic, Water, Earth and Wind.
- **2026-12-26, A5's first half done** (the same session): the Basic, Fire and Water spells are whole, 138 of the 549, each element read against its drafts by somebody else (2, 7 and 1 points, all held and mended). GM7-60 to GM7-68 came of it and of D1, and are answered the same day.
- **2026-12-27, A9 done** (the same session, at night): what goes by the damage, healing, and what is taken or stolen; 100 of the 140 spells of Basic, Fire and Water can be cast whole. Read by somebody else (6 points: five held and mended, the sixth is a question). GM7-80 to GM7-85 are asked.
  **A5's second half done:** the Earth, Wind and Lightning spells are whole, 274 of the 549 now, each element read against its drafts by somebody else (all points held and mended). GM7-86 and GM7-87 are asked.
  **D2's first two elements are drawn as samples:** the light of strong spells (in the game's player, GM7-56), Basic and Water; judged by somebody else (11 points, all held and mended). GM7-78, 79, 88 and 89 are asked.
  **A24 done:** Action Points and the turn meter by spells, damage of an element, misses, maximum HP for some turns, who can't flee, cast or be chosen; 25 spells more are whole. Read by somebody else (6 points, all held and mended). GM7-94 to GM7-99 are asked.
  **A10 done:** charges on the weapon, what the next spell gets, and parts that wait for a turn, a blow, a miss or a spell (answers, wards that strike back, Recursion); 26 spells more are whole, 224 of the six elements' 279. Read by somebody else (9 points, all held and mended). GM7-90 to GM7-93, GM7-100 and GM7-101 are asked.
- **2027-01-01, the 36 open questions are answered** (GM7-72 to GM7-105; nine not the recommendation), and GM7-106 and GM7-107 asked and answered after them. What they change in the rules that stand is built ("The answers of 2027-01-01, built"; the same session). Basic's and Water's looks are approved.
  **A14 done:** whom a spell calls fights with its power: growth, limits, what holds while they stand and what they do as they fall, gear of their level, the Staff of the Guild; all 16 summoning spells of six elements can be cast whole, with creatures made up in the tests (the real ones are GM9's). Read by somebody else (8 points, all held and mended).
  **A11 done:** guards against a spell, a great hit, a debuff and a defeat, images, the rod, damage that goes to others, what goes with a barrier and what happens as it ends; all 15 spells of the six elements that waited for it can be cast whole, 252 of the 279 by now. Read by somebody else (10 points, all held and mended), then joined with A10, A14, A24 and the answers.
  **D2, Earth and Wind** are drawn as samples in the same way; judged by somebody else (12 points, all held and mended); the user approved them the same day, and the last seven elements are drawn next in two parts (GM7-112 to GM7-114).
  **A6, Ice done:** its 45 spells are whole, read by somebody else (6 points, all held and mended).
  **Stopped the same evening on the user's word.** Unfinished in the branch: Holy's spells (A6) and A13's holds and fields; what is done, left, failing and open stands in `Docs/Status-2027-01-01.md`.
