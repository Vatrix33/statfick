# The spells' content: the 549 learnable spells and the seven others (GM7)

A snapshot of 2026-12-25, written for GM7's design by a read-only worker from `old-game/objects/spells.json` and the 29
approved files of `engine/Docs/Port-Tasks/12_Spell_Rework/`. The design that follows wins where they differ. It says what the
spells need: which kinds of effects, how many spells use each, what the battle of GM5 already has for it, and where the drafts
contradict each other or leave a number out. How the old game casts is in `combat-rules-a.md` and `combat-rules-b.md`.

**Names of files.** B01 to B12 = `Batch-01-Basic.md` to `Batch-12-Blood.md`, N01 to N12 = `New-01-Basic.md` to
`New-12-Blood.md`; AUG = `Spell-Augmentation.md`; ES = `Element-Statuses.md`; SAMPLE = `Spell-Sample.md`; CLASSES =
`Classes.md`, all in the folder above. PLAN = `engine/Docs/Engine-Plan.md`; COMBAT = `engine/Docs/Game/Combat.md`; GP =
`engine/Docs/Game-Plan.md`. A number after a name is its line.

**Marks.** **[ran]** = computed by a script over all spells, or seen in the old game's own code in its headless client;
**[read]** = read only. A section's mark holds for its lines unless a line has its own. **[X]** is a spell's power, as in the
descriptions. **(D)** = the weakening effect of a Dragonbreath spell. "t" = turns.

**How it was made.** Scripts parsed every spell's rule line, its table row, its description, its augments and its values by
level into one file, `spells.json` (556 records: the 549 and the 7 unchanged ones), at
`/tmp/claude-0/s/554588943032/scratchpad/work-magic/content/spells.json`, with the scripts beside it (`parse1.py`,
`parse2.py`, `auto.py`, `hand*.txt`, `build.py`). It is a worker's scratch and isn't kept: whoever writes the spell records
should start from it while it is there, or from the drafts. 556 spells were parsed; none is left out. What the scripts could
not read (every effect that isn't a status, a summon, a barrier, a heal, a stun or a plain percentage) was written by hand
from the rule lines and then checked: every number of every rule line is in a record, except in remarks. [ran] Numbers in
words weren't in that check: a second search found two things lost (the Juvenile Wolf's "up to two at once", the bear's early end), both mended here. [ran]

---

## 1. In short

- **549 learnable spells:** 381 reworked (33, 31, 32, 31, 32, 31, 31, 32, 32, 32, 32, 32 by element) and 168 new (14 per
  element). No spell changed its name, its tier or its element. No two have the same name or id. [ran]
- **By kind:** 348 damage, 169 support, 32 summon. 340 of them strike at once with a hit of their own; 8 of the damage kind
  don't (charges for weapons, Sudden Heart Attack, Ball Lightning). 452 have a power, 97 have none.
- **116 kinds of effects** (6). The battle has 21 of them, parts of 48, and nothing for 47. **383 of the 549 spells need nothing
  that is wholly missing**, 237 only the hit and what is there already. 166 need at least one missing kind. Of the missing ones
  a few carry most spells: more damage under a condition (42 spells), a summon that grows (34), a charged weapon (16), the end
  of named statuses (15), something while a summon stands (11). 70 kinds belong to one or two spells (54 to a single one).
- **All 904 values by level in the drafts are right** (9), but only with the drafts' caster and rounded to the nearest. The
  old game rounds down: 458 of them would show one less.
- **Where a number is missing** in the drafts: fourteen spells (10.1). Where two readings are possible: 10.2.
- **1 AP lost at the next turn** is in eight spells, and takes nothing from an enemy that fights with weapons (12).

---

## 2. The old `spells.json` [ran]

388 records, a list. Every one has `id`, `name`, `element`, `tier`, `type`, `manaCost`, `priceSilver`, `basePower`, `description`,
`effects`; the rest:

| Field | Records | What it is |
|---|---|---|
| `id` | 388 | the name in small letters with hyphens, the element, the kind: `fire-bolt-fire-damage`, `summon-fire-spirit-fire-summon`. Used by saves, by enemies' `knownSpells`, by the shops' stock (so by the port's captured `town-stock.json`, `town-trade.json`, `town-brewing.json` in `engine/Tests/Statventure.Game.Tests/Reference/old-game/`). No record of the engine's data names a spell yet |
| `type` | 388 | `Damage` 257, `Support` 131. A summon is Support; its id ends in `-summon` |
| `primary`, `secondary` | 332, 322 | `{stat, multiplier}`, else null |
| `actionPoints` | 12 | only where it isn't 3 |
| `catalogueAvailable`, `shopAvailable` | 7 | false for the seven of section 3 |
| `unique` | 6 | six of the seven (not Imp Retinue) |
| `requiredCasterEnemyId`, `requiredCasterEnemyIds` | 4, 2 | who alone may cast it |
| `seasonVariants` | 1 | Wheel of the Year |

[X] in the description is `calculateSpellValue` (app.js 2323): (base + primary × stat + secondary × stat + flat bonuses) ×
(1 + percent bonuses / 100), shown rounded down. AP 3 unless said (2391); Mana 2362.

**Effect types: 36**, not 38 as GP 1857 says: 32 at the top level and 4 that stand only inside Control Weather's choices and Wheel
of the Year's seasons. "Records" counts effects; a spell can have two of one type.

| Type | Records (spells) | Keys beside type and recipient | Shortest example |
|---|---|---|---|
| `damage` | 248 | amount (a number, or "power" = [X]); manaSiphonPercent 15, lifeSteal 18, armorPiercePercent 7, raceDamagePercent + raceIds 13, successiveCastDamagePercent + successiveCastManaPercent 1 | Spell Bolt: amount power, target |
| `stat-percent` | 98 (96) | target (attribute), amount, durationTurns | Touch Grass: mind +5, 3 turns, self |
| `defense-percent` | 56 | target (armor, evasion), amount, durationTurns | Rock Body: armor +20, 2 turns, self |
| `heal` | 35 | amount; maxPercent 31 | Touch Grass: power, self |
| `stun-chance` | 30 | amount, durationTurns | Dragonbreath - Frost Form: 15, 1 turn, target |
| `summon-friendly` | 29 | enemyId, maxActive; summonMaxHpPercent 10, summonAttackDamagePercent 7, count 2, requiresDefeatedEnemy 1, consumeDefeatedEnemy 1 | Summon - Hemoghost: hemoghost-level-11, 1 at a time |
| `incoming-spell-damage-percent` | 28 (23) | amount, durationTurns; element 14, remainingHits 1 | Death Ward: −20, 3 turns, self |
| `defense-flat` | 23 | target, amount (power), durationTurns | Magic Shield: armor + power, 2 turns, self |
| `healing-received-percent` | 21 | amount, durationTurns | Crimson Shroud: +15, 2 turns, self |
| `next-melee-attack` | 13 | amount (power), element; lifeSteal 5, armorPiercePercent 2, stunChance + stunDurationTurns 1, statDebuff 1 | Aerial Riposte: power, wind, self |
| `remove-random-debuff` | 13 | amount | Tideborn Refuge: 1, all allies |
| `melee-retaliation` | 11 | amount (power), element, durationTurns | Burning Cloak: power, fire, 2 turns, self |
| `instant-death-per-thousand` | 7 | amount | Soul Extinction: 10, target |
| `all-stats-percent` | 7 | amount, durationTurns | Curse of Frailty: −10, 2 turns, target |
| `incoming-weapon-damage-percent` | 4 | amount, durationTurns; remainingHits 1 | Mountain Shelter: −15, 2 turns, all allies |
| `incoming-spell-miss-chance` | 3 | amount, durationTurns | Forecast: 5, 3 turns, self |
| `incoming-race-damage-percent` | 3 | raceIds, amount, durationTurns | Minor Ward: −20 from devils, demons, undead, 3 turns |
| `spell-power-percent` | 2 | elements, amount, durationTurns | Flame Rebirth: fire +15, 2 turns, self |
| `restore-mana` | 2 | amount, maxPercent | Ocean Without Shores: 10 % of maximum, all allies |
| `stun` | 1 | amount, durationTurns | Overcharge Cannon: the caster loses a turn |
| `defense-permanent-percent`, `stat-permanent-percent` | 1, 1 | target, amount, durationTurns | Minor Fortify: armor +10, 5 turns; Minor Boost: speed +5, 5 turns |
| `incoming-ranged-armor-percent` | 1 | amount, remainingHits, durationTurns | Ice Shield: 50, 1 hit, 10 turns |
| `incoming-ranged-hit-percent` | 1 | amount, durationTurns | Deflect Missiles: −30, 2 turns, all allies |
| `incoming-spell-damage-from-target-percent` | 1 | amount, durationTurns | Contempt: −5, 2 turns, self |
| `outgoing-attack-damage-percent` | 1 | attackKinds, amount, durationTurns | Hellstride: melee and ranged +10, 2 turns, self |
| `unarmed-bonus-damage` | 1 | amount (power), element, durationTurns | Rock Body: power, earth, 2 turns, self |
| `flee-disabled` | 1 | amount, durationTurns | Deadly Glare: 4 turns, target |
| `weather-control` | 1 | durationTurns 15, choices (5 weathers, each with effects) | Control Weather |
| `weapon-charge-all-enemies` | 1 | amount 50, element fire | Vulcanic Charge |
| `seal-wound` | 1 | amount 5 | Stonecrust |
| `storm-surge` | 1 | amount 1 | Call the Storm |
| inside other effects only: `spell-cost-percent` (3), `weapon-hit-percent` (1), `spell-miss-chance` (1), `root-ap` (1) | | elements, amount, excludedElements, weaponType | Control Weather, Wheel of the Year |

What the rework does away with: flat Armor from [X] (`defense-flat`, now barriers or percentages), Armor pierced by a spell (spells
ignore Armor anyway), Mana siphons that take nothing from the target (of the 15 spells
with one, 5 still give the caster Mana, 3 now really steal it, 7 have none).

**Who uses the ids:** the 180 `knownSpells` lists of the old enemies (93 aren't empty) name 276 spells; all are among the 556 under the same id. None
of the new spells is known by an enemy yet, nor is any of the eight of section 12.

## 3. The seven unchanged spells (SP4) [ran]

They keep the old record exactly; the port must reproduce them against the old game. All cost 0 silver, are in no shop and in no
catalogue.

| Spell | Element, tier | Mana, AP | Power | What it does | Who casts it |
|---|---|---|---|---|---|
| Summon - Imp Retinue | Dark 3 | 40, 3 | – | 3 × `void-imp-monster-level-12`, at most 4, HP +100 %, damage +30 % | anybody who knows it (the Black Dragon does) |
| Vulcanic Charge | Fire 6 | 50, 5 | – | `weapon-charge-all-enemies` 50, Fire | `vulcanic-ram-level-50` |
| Thunderbolt of Talos | Lightning 4 | 32, 4 | 58 + Int × .8 + Wis × .5 | damage | Tankina (Level 44), Gorthok (Level 40) |
| Wheel of the Year | Nature 5 | 40, 3 | 6 + Wis × .3 + Mind × .15 | by season: Bloom heals all allies and ends one debuff of each, Blaze damages all enemies, Harvest all attributes −10 % for 2 turns, Hoarfrost takes 1 AP (`root-ap`) from all enemies | Juila (Level 22) |
| Stonecrust | Earth 3 | 30, 3 | – | `seal-wound` 5 | Nygheir (Level 23) |
| War Horn | Basic 2 | 0, 2 | – | summons `hill-troll-level-14`, at most 2 | Zik Lun (Level 24) |
| Call the Storm | Lightning 2 | 0, 2 | – | `storm-surge` 1 | the Apostle (Level 38), Tankina (Level 44) |

`seal-wound`, `storm-surge`, `weapon-charge-all-enemies` and the seasons belong to one boss each. `Season` is a battle effect
already, `root-ap` a data kind.

---

## 4. The 549 in numbers [ran]

| Element | Damage | Support | Summon | Dragonbreath | Scales with (spells) |
|---|---|---|---|---|---|
| Basic 47 | 30 | 16 | 1 | 1 | Int + Wis 29, Mind + Wis 5 (barriers, Mana), Int + Str 2, Int + Mind 1 |
| Fire 45 | 31 | 11 | 3 | 5 | Int + Wis 37, Wis + Int 4, Int + Str 1 |
| Water 46 | 22 | 21 | 3 | 2 | Wis + Int 40 |
| Earth 45 | 31 | 11 | 3 | 1 | Int + Str 36, Int + Wis 1, Str + Vit 1 |
| Wind 46 | 29 | 15 | 2 | 2 | Wis + Speed 33 |
| Lightning 45 | 33 | 10 | 2 | 3 | Int + Speed 38 |
| Ice 45 | 30 | 14 | 1 | 3 | Int + Mind 34, Int + Str 1 |
| Holy 46 | 22 | 22 | 2 | 1 | Wis + Int 35, Wis + Str 1 |
| Dark 46 | 30 | 13 | 3 | 1 | Int + Mind 33, Int + Str 1 |
| Nature 46 | 25 | 15 | 6 | 1 | Wis + Mind 41 |
| Death 46 | 34 | 7 | 5 | 2 | Wis + Mind 39 |
| Blood 46 | 31 | 14 | 1 | 1 | Int + Vit 37, Vit + Int 2 |

- **Tiers 1 to 10:** 73, 72, 73, 73, 78, 48, 48, 36, 36, 12. Every element has six in each of Tiers 1–5, four in 6 and 7, three in 8 and 9,
  one in 10; one more have Basic in 1 and 5, Blood in 3, Dark in 4, and Water, Wind, Holy, Nature and Death in 5.
- **AP:** 3 AP 485, 2 AP 48, 4 AP 11, 5 AP 5, 1 AP none. The 5 AP ones: Overcharge Cannon (T1), Arcane Overload (T7), Starburst and Wrath
  Bolt (T8), Storm Front (T9). The 2 AP spells follow the curve's "65 % of the power for 70 % of the Mana".
- **Mana** at 3 AP lies close around the curve's (5.1). Far from it: Sudden Heart Attack 1, Soul Bargain 0, and the blood prices (11, 22, 50 and 6 Mana with HP).
- **Silver:** the reworked ones keep the old prices (T1 600–900, T2 1,300–1,600, T3 3,000–4,000, T4 5,500–6,800, T5 8,300–10,000, T6
  11,200–13,000, T7 17,000–32,000, T8 23,000–27,000, T9 33,000–37,000, T10 65,000). The new ones have one price per tier: 700,
  1,450, 3,300, 6,000, 8,800, 11,700, 17,500, 25,000, 35,000.
- **The marks:** "(new)" stands 140 times in the folder, the number GP gives; but fifteen of these only explain the
  mark, and it misses those written "(new; was …)". In the rule lines there are 183 marks on 179 spells, and "(new spell)" in 168 headings.

---

## 5. What holds for every spell [read]

### 5.1 Power and the curve (AUG 104–149)

[X] = base + primary × attribute + secondary × attribute. Each spell has a stated percentage of its tier's **reference spell**, and its
three numbers are the reference's times that percentage, rounded to 0 and 2 places. All 452 agree with their percentage. [ran]

| Tier | Learnable from | Mana | Base | Primary | Secondary | [X] at that Level | at Level 100 | All enemies, 75 % |
|---|---|---|---|---|---|---|---|---|
| 1 | 1 | 12 | 6 | .35 | .10 | 10 | 154 | 116 |
| 2 | 10 | 22 | 9 | .54 | .16 | 37 | 239 | 179 |
| 3 | 20 | 35 | 13 | .77 | .22 | 84 | 339 | 255 |
| 4 | 30 | 50 | 16 | .94 | .27 | 142 | 416 | 312 |
| 5 | 40 | 75 | 21 | 1.22 | .35 | 235 | 540 | 405 |
| 6 | 50 | 100 | 25 | 1.47 | .42 | 343 | 648 | 486 |
| 7 | 60 | 140 | 31 | 1.82 | .52 | 500 | 802 | 602 |
| 8 | 70 | 180 | 36 | 2.10 | .60 | 664 | 925 | 694 |
| 9 | 80 | 250 | 45 | 2.62 | .75 | 939 | 1,157 | 868 |
| 10 | 90 | 350 | 69 | 4.02 | 1.15 | 1,607 | 1,774 | 1,330 |

Rules: all enemies 75 % (SP18); 2 AP about 65 % for 70 % of the Mana; 4 AP 130 % for 120 %; 5 AP 160 % for 140 %; 1 AP 30 % for 40 %;
a spell with a strong lasting effect has less. Spells never crit (SP20). AP is part of the design and can't be augmented (SP7).

### 5.2 Augmentation (AUG 47–102)

Up to 5 ranks for each attribute of a spell, at most 10 for the spell. The k-th rank bought costs k × 10 % of the spell's tower price; a
reset pays half back; unlearning resets.

| Attribute | Each rank | Applies to |
|---|---|---|
| Power | [X] +6 % | whatever [X] drives |
| Resistance penetration | the target's resistance counts 10 points lower, never below 0 | damaging spells |
| Effect strength | +10 % of an effect's amount (−20 % becomes −22 %) | lasting effects, not of summons |
| Effect duration | +1 turn, at most 3 ranks | lasting effects, not stuns, not Shocked or Frozen |
| Effect chance | +20 % of the chance (10 % becomes 12 %) | chances, also of instant defeat |
| Mana cost | −5 % | every spell |
| Summon Vitality, Might, Speed | maximum HP, damage, Speed +10 % | summons |

Every shown number is the augmented one, in the description too (AUG 45): so the description has to be made from the record's values. A
Spellweaver also weaves: another element (100 % of the price), another scaling attribute (50 % each), one tier higher (200 %), outside the 10
ranks; woven spells have 10 % more power (GM8). Which attributes a spell offers is written with each spell (13).

### 5.3 Statuses and reactions (ES 14–57)

Built in GM5 step A6: 12 statuses and Frozen (`battle/statuses`), 12 reactions (`battle/reactions`). A spell says the status, its chance and its
turns; the share of the hit for Burning, of the heal for Blessed. A creature that resists an element by 100 or more can't get its status. A
reaction follows the **spell's** element, a borrowed status keeps its **own** element (SP60). Only a cast spell reacts; a status's toll, a
splash or an answer doesn't (`Battle.Reactions.cs`). What a cast has to do: pay, choose the targets, roll whether it hits, then call
`StrikeWith` or `HelpWith` with a `SpellTouch` (COMBAT 981).

### 5.4 Dragonbreath and summons

23 spells are Dragonbreath spells; 21 of them weaken their targets, each in one way (17 a percentage, 4 a chance to stun). The Dragonkin's "Dragon's Breath" makes that weakening last longer: a
record needs to name it (the mark (D) in 6.4, or a stun). Dragonbreath - Dawnfire and Dragonbreath - Crimson Deluge have no weakening of their own.
Every element has at least one summon and one Dragonbreath spell (SP33).

---

## 6. The vocabulary of effects

116 kinds, named here with names of this survey (not the engine's). "Engine" says what the battle's rules in
`engine/Game/Statventure.Game.Data` have:
**yes** = a battle effect or a call that does just this (sometimes a kind for the data file is still missing), **part** = something near it,
with what is missing, **no** = nothing. [read] The judgement is this survey's; the counts are [ran].

Three things most kinds need and no data kind has yet:
1. **An amount from [X]**: a share of the power, not a number of its own (`skill-damage`, `skill-heal` carry a whole power each).
2. **A chance** around any effect (only statuses and `stun-chance` have one).
3. **A condition**: the target has a status, had none, is below a share of its HP, is of a race.

### 6.1 The table

#### A. The hit and its size

| Kind | Spells | What it means | Engine | Which |
|---|---|---|---|---|
| `damage` | 340 | The hit: its size is 100 % of [X], of the spell's element. Nine spells strike more than once, each strike with the whole [X] (the power is small to fit). | **part.** `Hit` (kind `Spell`) through `Battle.StrikeWith`; in data the shape is `effect.skill-damage` {power, elements}. Missing: more strikes, a new random target for each, one draw to hit for each target. | by target: 6.2 |
| `damage-more` | 42 | The hit is larger by a percentage, if something is so or for each of something, up to a cap. | **no.** Nothing for a spell of its own. The number goes into `Hit.Power` before the strike, as a reaction's part does (`Strengthened`). Worn kinds with the same test: `damage-percent-vs-race`, `damage-percent-vs-low-hp`. | 6.5 |
| `damage-again` | 1 | Whoever is so is struck once more. | **no.** A second `Hit`. Is it a cast hit that reacts again? The draft doesn't say: GM7-23. | Flame Spiral (40 % of [X], if target already has burning, on each one struck) |
| `splash` | 8 | Others than the target are struck for a share of [X]. | **part.** A second `Hit` on the others. Worn models: `spell-chain-percent` (one random other), `cleave-percent`. GM5's rule (`Battle.Reactions.cs` 24) says that a share that spreads sets off no reaction; but SAMPLE has Chain Resonance's arcs set off Electrocute, so the rule can't hold for a spell's own shares as it stands: GM7-23. | Inferno Orb (30 % of [X], on every other enemy); Starfire Spear (60 % of [X], 1, on one other enemy at random); Meteor Spire (25 % of [X], on every other enemy); Chain Lightning (70 % of [X], 1, on one other enemy at random / 50 % of [X], 1, on one other enemy at random); Chain Resonance (70 % of [X], on every other enemy); Fireball (40 % of [X], on every other enemy); Inferno Strike (50 % of [X], on every other enemy); Tidal Lash (40 % of [X], if that enemy has soaked, on every other enemy) |
| `damage-later` | 12 | Damage of a share of [X] at the start of a later turn, of the target or of the caster, once or several times. | **part.** On the target: `BattleEffect.Burn` is a share of maximum HP, `Poison` an amount without armour or with resistance to Nature only. Missing: an amount from [X], in the spell's element, with resistance. On the caster's turns: missing. | Arcane Cataclysm (50 % of [X], start of caster's next turn, 1 ×, on every enemy); Null Star (55 % of [X], start of each of caster's next turns, 2 ×, on every enemy); Volt Pike (40 % of [X], start of target's next turn, 1 ×); Thorn Tyrant (20 % of [X], start of each of target's next turns, 3 ×); Suffocate (60 % of [X], start of each of target's next turns, 2 ×); Ball Lightning (100 % of [X], start of each of caster's next turns, 3 ×, on a random enemy); Frozen Tomb (50 % of [X], when it thaws, 1 ×); Thorn Prick (25 % of [X], start of each of target's next turns, 2 ×); Strangling Vines (25 % of [X], start of each of target's next turns, 3 ×); Swarm (20 % of [X], start of each of target's next turns, 3 ×, on each one struck); Wrath of the Wilds (20 % of [X], start of each of target's next turns, 3 ×, on each one struck); Rot (60 % of [X], start of each of target's next turns, 3 ×) |
| `resistance-lower` | 3 | The target's resistance counts so many points lower for this hit. | **no.** `ResistanceTo(hit, …)` is the one place. The Augmentation "Resistance penetration" needs the same number, never below 0. Add one field to `Hit`. | Arcane Lance (40 points); Solar Lance (30 points); Piercing Blood (30 points) |
| `resistance-ignored` | 1 | Resistance counts as 0 for this hit. | **no.** The same field, or a flag. | Absolute Aether |
| `barriers-ignored` | 2 | The hit goes past barriers to HP. | **no.** `Hurt` spends barriers first. Needs a flag on `Hit`. | Absolute Aether; Verdict of Light |
| `element-least-resisted` | 1 | The hit takes the element the target resists least. | **part.** `Hit.Elements` with several elements already takes the least resisted (`ResistanceTo`). The spell counts as that element for reactions too, and `StrikeOne` reads them from `Elements[0]`: so the element must be picked before the strike. | Prismatic Bolt |
| `reaction-changed` | 4 | Resonance is stronger for this spell. (Two more spells only repeat the ordinary reaction in their text; nothing to build.) | **part.** `SpellTouch.ReactionStrength` scales the whole reaction, but the cap differs from the reaction's own (20 % each up to 60, 30 % each up to 90): a factor of 2 and of 3 gives exactly that, as Resonance is 10 % each up to 30. Fits. | Aether Verdict (resonance, +20 % for each status, at most 60 %); Greater Heal (purify); Grand Resonance (resonance, +30 % for each status, at most 90 %); Tsunami (steam) |
| `cost-more` | 1 | The next cast of the same spell in a row costs more. | **no.** Needs a count of casts of one spell in a row, for each caster. The same count drives its `damage-more`. | Lesser Cascade (10 % for each cast of this spell in a row before this one, by this caster) |

#### B. The elements' statuses

| Kind | Spells | What it means | Engine | Which |
|---|---|---|---|---|
| `status` | 300 | A chance to put a status on somebody. The whole list by status is in 6.3. | **yes.** `StatusChance` in `SpellTouch`. The special cases are in 6.3. | 6.3 |
| `second-stack` | 2 | A chance for one stack more of the status just laid. | **part.** A second `StatusChance` with its own draw does the same, if the first always comes (it does in both). | Seismic Crown (Cracked, 40 %, on each one struck); Glacial Eclipse (Chilled, 40 %, on each one struck) |
| `status-ward` | 10 | The bearer can't get these statuses for some turns. | **yes.** `BattleEffect.StatusWard(statuses)`. It has no data kind yet that `effect.applied` takes. | Phoenix Mantle (burning, chilled, frozen, 3 turns, on an ally or the caster); Radiant Seal (hexed, 3 turns, on every ally); Death Ward (withered, 3 turns, on the caster); Necropolis Aegis (withered, 3 turns, on every ally); Coagulate (bleeding, 2 turns, on the caster); Cauterize (bleeding, 2 turns, on an ally or the caster); Eternal Spring (burning, 3 turns, on every ally); Calm Within (off-balance, 3 turns, on an ally or the caster); Grounding (shocked, 3 turns, on every ally); Winter's Embrace (chilled, 3 turns, on every ally) |
| `end-statuses` | 15 | Ends the named statuses. | **no.** No kind for named statuses. Reactions end them (`ends`), `Cure` draws among all debuffs. | Phoenix Mantle (chilled, frozen, on an ally or the caster); Soothing Rain (burning, on every ally); Tidal Sanctuary (burning, on an ally or the caster); Reservoir Blessing (burning, on every ally); Abyssal Compression (soaked); Shatterstorm (frozen, if target is frozen); Frozen Mercy (burning, on an ally or the caster); Glacial Lance (frozen, if target is frozen); Divine Restoration (hexed, withered, on an ally or the caster); Rootbreaker (rooted); Coagulate (bleeding, on the caster); Veinward (bleeding, on every ally); Cauterize (bleeding, on an ally or the caster); Fresh Breeze (soaked, chilled, on every ally); Rime Spike (frozen, if target is frozen) |
| `status-longer` | 3 | A status that is there lasts longer. | **no.** "What renews, moves or copies statuses isn't there" (Combat.md). Frozen has a fixed time (`fixedTurns`), which this must pass. | Permafrost Torrent (Chilled, 2 turns, on every enemy); Everfrost Spike (Frozen, 1 turn, if target is frozen); Hemalock (Bleeding, 2 turns) |
| `status-renewed` | 1 | A Burning that is there gets its full turns again. | **no.** As above. | Searing Ray (Burning, if target already has burning) |
| `status-spent` | 1 | The Burning's remaining damage is dealt at once, half as large again, and it ends. | **part.** The reaction Exsanguinate and Steam do it (`DealsRest`), without a factor. Here the spell does it. | Combustion (150 % of its remaining damage, Burning) |
| `status-faster` | 1 | "Bleeds twice as fast for the rest of its Bleeding." | **no.** Two readings: each toll left is doubled, or two tolls a turn and half the turns. See 10.2. | Hemorrhage Halo (Bleeding, 2 ×, if target already has bleeding, on each one struck) |
| `status-incurable` | 1 | No cure takes the status away. | **yes.** `StatusChance.Incurable`. Here it is laid on a Bleeding that may be there already: a flag set on it. | Hemalock (Bleeding) |
| `status-spreads` | 1 | While the target is Withered, the Wither goes to one more enemy at each of its turns. | **no.** Model: Wildfire spreads once (`Spreads`), `spread-affliction` once. | Plague (Withered, 2 turns, start of each of target's turns while withered, on one other enemy at random) |
| `status-turns-into` | 1 | A Shocked target is stunned instead. | **part.** End the status, then `BattleEffect.Stun`. The same as `BattleStatus.Becomes`, but by a spell. | Storm Dominion (from shocked, 1 turn, on each one struck) |

#### C. Numbers of a fighter, for some turns

| Kind | Spells | What it means | Engine | Which |
|---|---|---|---|---|
| `stat-percent` | 97 | An attribute or a defence rises or falls by a percentage. The list is in 6.4. | **yes.** `AttributePercent`, `DefensePercent`, `AccuracyPercent`, `HealingPercent`; data `stat-percent`, `all-stats-percent`, `defense-percent`, `weapon-hit-percent`, `healing-received-percent`. Missing: maximum HP for some turns (2 spells), Accuracy only against some targets (3), a percentage that grows with the fallen (1). | 6.4 |
| `spell-damage-taken` | 20 | Takes less or more damage from spells, or from one element. | **part.** `SpellDamageTakenPercent(amount, element)`; data `incoming-spell-damage-percent`. Nine of them say "Fire damage" and the like, not "Fire spells": weapon charges, statuses and weapons of that element count too. Missing for those nine. `element` is one, "all but Basic" isn't there. | Elemental Screen (−20 %, all-but-basic, 3 turns, on an ally or the caster); Mana Bastion (−25 %, all, 3 turns, on every ally); Phoenix Mantle (−40 %, fire, 3 turns, on an ally or the caster); Tidal Sanctuary (−20 %, all, 2 turns, on an ally or the caster); Tideborn Refuge (−15 %, all, 2 turns, on every ally); Worldheart Bastion (−20 %, all, 3 turns, on every ally); Thunderbrand (+20 %, lightning, 3 turns); Icebound Aegis (−25 %, fire, 3 turns, on the caster); Frozen Sanctuary (−40 %, fire, 3 turns, on an ally or the caster); Crystal Bulwark (−30 %, fire, 3 turns, on every ally); Frozen Mercy (−35 %, fire, 2 turns, on an ally or the caster); Radiant Seal (−15 %, all, 3 turns, on every ally); Dawn's Shelter (−20 %, all, 3 turns, on every ally); Night Mantle (−30 %, dark, 2 turns, on the caster); Black Sanctuary (−30 %, all, 3 turns, on an ally or the caster); Shroud of Silence (−20 %, all, 2 turns, on the caster); Death Ward (−20 %, all, 3 turns, on the caster); Grave Aegis (−30 %, holy, 3 turns, on an ally or the caster); Grounding (−30 %, lightning, 3 turns, on every ally); Winter's Embrace (−20 %, fire, 3 turns, on every ally) |
| `weapon-damage-taken` | 9 | Takes less or more damage from weapons. | **part.** `WeaponDamageTakenPercent`; for a number of hits `Held(incoming-attack-damage-percent {attackKinds, hits})`. | Mana Bastion (−10 %, 3 turns, on every ally); Mountain Shelter (−25 %, 3 turns, on every ally); Ice Shield (−30 %, 2 times, 3 turns, on the caster); Whiteout Veil (−15 %, 3 turns, on an ally or the caster); Holy Target (+20 %, 2 times); Necropolis Aegis (−20 %, 3 turns, on every ally); Stoneskin (−15 %, 3 turns, on an ally or the caster); Earthen Wall (−30 %, 3 turns, only ranged, on every ally); Magnetize (+10 %, 2 turns) |
| `damage-taken` | 7 | Takes less or more damage of every kind. | **yes.** `DamageTakenPercent`; for one hit `Held(incoming-attack-damage-percent, hits)`. "While held", "while asleep": tie it to the hold. | Tomb Ward (−15 %, 2 turns, on every ally); Water Prison (−50 %, 1 turn, while held); Taunting Stone (−15 %, 2 turns, on an ally or the caster); Hallowed Refuge (−25 %, 3 turns, on every ally); Cursed Mark (+10 %, 3 turns); Dark Slumber (+30 %, once, while asleep); Crimson Fury (+10 %, 3 turns, on an ally or the caster) |
| `race-damage-taken` | 2 | Takes less damage from enemies of some races. | **yes.** `RaceDamageTakenPercent`; data `incoming-race-damage-percent`. | Minor Ward (−25 %, devil, demon, undead, 3 turns, on every ally); Consecrated Ward (−25 %, devil, demon, undead, 3 turns, on every ally) |
| `damage-dealt` | 3 | Deals less or more damage. | **part.** `DamagePercent`. Contempt: only against the caster. Reprimand: only the next attack or spell. Both missing. | Contempt (−15 %, 2 turns, against the caster); Reprimand (−30 %, once, its next attack or spell against your side); Crimson Fury (+20 %, 3 turns, on an ally or the caster) |
| `weapon-damage-dealt` | 1 | Deals more damage with weapons. | **yes.** `WeaponDamagePercent`; data `outgoing-attack-damage-percent`. | Hellstride (+15 %, 3 turns, on the caster) |
| `spell-damage-dealt` | 1 | Deals less damage with spells. | **yes.** `SpellDamagePercent`; data the same with `attackKinds: [spell]`. | Void Crown (−25 %, 2 turns, on every enemy) |
| `spell-power` | 4 | Its spells (of some elements) have more power. | **part.** `SpellPowerPercent(amount, element)`: kept by the battle, read by nobody until GM7. | Lightning Form (+10 %, lightning, 2 turns, on the caster); Time of the Month (+15 %, blood, 3 turns, on the caster); Arcane Empowerment (+15 %, 3 turns, all, on every ally); Immolate (+20 %, 3 turns, all, on the caster) |
| `spell-cost` | 2 | Its spells cost less or more Mana. | **part.** `SpellCostPercent`, above 0 = cheaper: kept, read by nobody until GM7. | Lightning Form (−20 %, lightning, 2 turns, on the caster); Oblivion Needle (+30 %, all, 2 turns) |
| `spells-miss` | 4 | A chance that an enemy's spell misses the bearer. | **part.** `SpellsMissPercent`: kept, read by nobody until GM7 (`miss` of the old game, combat.js 2842–2850). | Tempest Veil (20 %, 2 turns, on every ally); Forecast (15 %, 3 turns, on the caster); Eclipse Mantle (25 %, 2 turns, on the caster); Umbral Veil (15 %, 2 turns, on every ally) |
| `ranged-attacks-miss` | 1 | A chance that a ranged attack misses, beside Accuracy and Evasion. | **no.** Nothing has a chance of its own beside Accuracy. | Tempest Veil (20 %, 2 turns, on every ally) |
| `speed-loss-ward` | 2 | Nothing can lower its Speed. | **no.** `Steadfast` refuses loss of AP and the turn meter, not Speed. Read as: no effect that lowers Speed takes hold; what does more (Chilled, Soaked) stays without its Speed part. Asked: GM7-24. | Eye of the Gale (3 turns, on every ally); Calm Within (3 turns, on an ally or the caster) |
| `end-speed-loss` | 1 | Ends what lowers its Speed. | **no.** A cure with a test: every lasting effect of the bearer's with less Speed ends. | Fresh Breeze (on every ally) |

#### D. Turns, Action Points and who acts on whom

| Kind | Spells | What it means | Engine | Which |
|---|---|---|---|---|
| `stun` | 20 | A chance that the target loses its next turn. "Stun" is the word for it. | **yes.** `Stun`; data `stun-chance`. On `weapon-target` it comes with the charged blow. | Knocked (10 %, 1 turn, on whom the blow hits); Quake Hammer (20 %, 1 turn); Obsidian Spire (25 %, 1 turn); Meteor Spire (20 %, 1 turn); World's Weight (20 %, 1 turn); Dragonbreath - Razor Gale (10 %, 1 turn, on each one struck); Skyglass Spear (20 %, 1 turn); Conduit Pulse (15 %, 1 turn); Dragonbreath - Thunder Maw (30 %, 1 turn); Storm Burst (10 %, 1 turn, on each one struck); Thunder Judgment (25 %, 1 turn); Thunderhead Verdict (25 %, 1 turn); Judgment of the Storm King (35 %, 1 turn, on each one struck); Dragonbreath - Frost Form (15 %, 1 turn); Dragonbreath - Rimefang (25 %, 1 turn); Glacial Spear (20 %, 1 turn); Absolute Spear (30 %, 1 turn); Celestial Judgment (25 %, 1 turn, devil, demon, undead); Thunderclap (15 %, 1 turn, on each one struck); Wrath Bolt (50 %, 1 turn) |
| `hold` | 6 | The target loses its next turn in another way, with rules of its own. | **part.** `Stun` for the lost turn. Missing: a boss that resists half the time, "can't be petrified again for 3 turns", broken by the first hit, "no attack or spell, all else allowed" (Dread Gaze). | Water Prison (1 turn, held); Turn to Stone (1 turn, petrified, a boss resists 50 %, not the same target for 3 turns); Ice Block (1 turn, ice, on the caster); Cryostasis (1 turn, ice, on an ally, not the caster); Dread Gaze (1 turn, cowers, 50 %, a boss resists 50 %); Dark Slumber (1 turn, sleep, a boss resists 50 %, broken by the first hit) |
| `lose-ap` | 8 | Fewer Action Points at the next turn. All are 1 AP in the drafts: see 12. | **yes.** `Root` (data `root-ap`); of several the largest counts, and it adds to what Shocked takes. A chance and a condition must be laid around it. | Undertow Spear (1, its next turn, if target has soaked, always); Avalanche (1, its next turn, 25 %, on each one struck); Seismic Cathedral (1, its next turn, always, on each one struck); Drowning Depths (1, its next turn, if target has soaked, always, on each one struck); Mudslide (1, its next turn, 30 %, certain if target has soaked, on each one struck); Earthquake (1, its next turn, 50 %, on each one struck); Spore Cloud (1, its next turn, 30 %, on each one struck); Stampede (1, its next turn, 40 %, on each one struck) |
| `gain-ap` | 1 | The caster gets Action Points at once. | **part.** `gambit-miss-refund-ap` is the only like thing. A plain number, in this turn, past the maximum? See 10.2. | Zephyr Execution (2, if it defeats its target, on the caster) |
| `turn-gauge` | 12 | The turn meter moves on or back by so much of a whole turn. | **yes.** `shift-turn-meter`: a turn comes at 1000, so 40 % is 400; never past 999. | Backwind (+40 %, on an ally or the caster); Gale Step (+25 %, on the caster); Tempest (−20 %, on each one struck); Skyward Rush (+30 %, on the caster); Pressure Vortex (−40 %); Skyfall Chorus (+20 %, on every ally); Crown of the Open Sky (+50 %, on every ally); Gale Rush (+25 %, on every ally); Whirlwind (−15 %, on each one struck); Windwalk (+20 %, on the caster); Gale Spear (−20 %); Storm Front (−30 %, on each one struck) |
| `no-flee` | 4 | It can't flee. | **part.** Rooted holds fast (`HoldsFast`). A lasting effect of its own is missing. Does nothing while enemies don't flee; for enemies' spells against heroes it does. | Pressure Vortex (2 turns); Static Cage (2 turns); Deadly Glare (4 turns); Swirling Eddy (2 turns, on each one struck) |
| `no-spells` | 2 | It can't cast spells. | **part.** `spellcasting-disabled` (worn or a race's). As a lasting effect with a chance: missing. | Aether Severance (50 %, 1 turn); Bear's Form (always, 3 turns, on the caster) |
| `taunt` | 1 | A chance that single-target attacks on others strike the bearer. | **yes.** `Held(taunt-chance)`: "An enemy that chose one of its allies sometimes strikes it instead." | Taunting Stone (50 %, 2 turns, single-target attacks, on an ally or the caster) |
| `untargetable` | 1 | No single-target attack or spell can choose it. | **no.** `untargetable-while-own-summon-alive` tests the same in one place; `Duel` hides others. As a lasting effect: missing. | Shadow Step (1 turn, single-target attacks and spells, on the caster) |
| `decoy` | 1 | A chance that an attack or spell strikes an image instead; each caught one shatters one image. | **no.** `evade-next-attack-percent` is the nearest (it falls away with the next attack). | Ice Mirror (2 times, 50 %, 3 turns, single-target attacks and spells, on the caster) |
| `draw-spells` | 1 | Enemy spells of an element aimed at the side strike the bearer instead, weaker, and give it Mana. | **no.** `Guarded` moves attacks. Models: `absorb-element-spell-chance`, `mana-from-elemental-spell-damage`. | Lightning Rod (lightning, 3 turns, −50 %, 20 % of the damage back as Mana, on an ally or the caster) |
| `fights-for-you` | 1 | An enemy acts for your side for some turns; broken as your side hurts it. | **no.** A fighter's side never changes in the engine. | Dominate (2 turns, broken by damage from your side) |
| `strikes-own-side` | 1 | An enemy's next turn is one attack on an ally of its own. | **no.** A forced action: missing. | Puppet Strings (1 attack, its next turn; "bosses and unique enemies resist") |

#### E. Healing, barriers, life and Mana

| Kind | Spells | What it means | Engine | Which |
|---|---|---|---|---|
| `heal` | 43 | Healing of [X] and a share of maximum HP. | **part.** `HelpWith`; data `effect.skill-heal` {power}, `effect.heal` {maxPercent}. Missing: both at once, a share of the damage, split among all struck. | 6.5 |
| `heal-more` | 1 | The healing is larger if the target is badly hurt. | **no.** As `damage-more`. | Surging Cure (+50 %, if target below 30% HP) |
| `overflow-heal` | 1 | What the healing gives past maximum HP goes to another. | **no.** `overheal-barrier-percent` knows the amount. | Mending Spring (100 % of healing past maximum HP, on the most wounded other ally) |
| `overheal-barrier` | 1 | What the healing gives past maximum HP becomes a barrier. | **part.** `overheal-barrier-percent`, a class's, capped by a share of maximum HP. As a spell's part: missing. | Ocean's Embrace (100 % of it, 3 turns, on an ally or the caster) |
| `barrier` | 12 | A barrier of [X] (or of a share of the damage) for some turns. | **yes.** `TimedBarrier(amount)`, a barrier with an end of its own (GM5-8). The data kind `barrier-percent` is a share of maximum HP: a kind with an amount from [X] is missing. | Magic Shield (100 % of [X], 2 turns, on the caster); Mana Ward (100 % of [X], 3 turns, on an ally or the caster); Grand Mana Ward (100 % of [X], 3 turns, on every ally); Prism Aegis (100 % of [X], 3 turns, on an ally or the caster); Obsidian Pillar (30 % of the damage, 2 turns, on the caster); Frozen Sanctuary (100 % of [X], 3 turns, on an ally or the caster); Grave Aegis (100 % of [X], 3 turns, on an ally or the caster); Bubble Shield (100 % of [X], 3 turns, on an ally or the caster); Granite Bulwark (100 % of [X], 3 turns, on every ally); Ward of Light (100 % of [X], 3 turns, on an ally or the caster); Void Grasp (50 % of the damage, 2 turns, on the caster); Sanguine Shell (100 % of [X], 3 turns, + 2 × the HP paid, on the caster) |
| `while-barrier` | 3 | Something holds as long as the barrier does. | **no.** Nothing ends with a barrier. | Prism Aegis (−30 %, spell-damage-taken); Bubble Shield (status-ward, burning); Ward of Light (blessed, 2 % of max. HP) |
| `barrier-ends-burst` | 1 | The barrier bursts as it breaks or fades. | **no.** `EffectAftermath` follows an end, but not damage to others. | Prism Aegis (50 % of [X], basic, on every enemy) |
| `restore-over-turns` | 2 | HP and Mana back at the start of each turn. | **yes.** `Regeneration(hp %, mana %)`; data `turn-start-restore-percent`. | Eternal Spring (8 % of max. HP, 4 % of max. Mana, 3 turns, start of each of their turns, on every ally); Photosynthesis (4 % of max. HP, 2 % of max. Mana, 3 turns, start of each of their turns, on an ally or the caster) |
| `heal-when-hurt` | 1 | The next time the bearer takes damage within the turns it is healed for [X], once. | **no.** No trigger "is hurt". Models: `ally-low-hp-barrier`, the class trigger `low-hp`. | Mending Vow (100 % of [X], once, 3 turns, on an ally, not the caster) |
| `no-healing` | 1 | It can't be healed. | **part.** `HealingPercent(−100)`, or `healing-disabled` (a race's). | Solar Condemnation (2 turns) |
| `healing-from-drains` | 1 | What the bearer drains heals it more. | **no.** A field's part (Blood Moon). | Blood Moon (+50 %, 3 turns, on field, on every ally) |
| `drain-life` | 17 | The caster heals for a share of the damage dealt. | **part.** `damage-lifesteal-percent` (worn), Blood Harvest does it in a reaction. As a spell's part: missing. Death's Withered and "healing received" count on the caster, not on the target (6.3). | Night Drain (25 % of the damage); Nightspike (30 % of the damage); Drain (40 % of the damage); Hemorrhage Lance (15 % of the damage); Scarlet Surge (10 % of the damage); Dragonbreath - Crimson Deluge (10 % of the damage); Heartpiercer (20 % of the damage); Crimson Nova (15 % of the damage); Sanguine Lance (30 % of the damage); Scarlet Execution (35 % of the damage); Sanguine Deluge (15 % of the damage); Crimson Harvest (30 % of the damage, if target has bleeding / 15 % of the damage, if target hasn't bleeding); Arterial Ruin (35 % of the damage); Blood Sun Apotheosis (60 % of the damage); Crimson Rain (10 % of the damage); Crimson Tide (15 % of the damage); Vein Spike (25 % of the damage) |
| `lifesteal` | 2 | The bearer heals for a share of all its damage for some turns. | **part.** `damage-lifesteal-percent` (worn); as `Held`: missing. | Crimson Fury (10 % of the damage, 3 turns, on an ally or the caster); Blood Moon (10 % of the damage, 3 turns, on field, on every ally) |
| `weapon-lifesteal` | 3 | The bearer heals for a share of its weapon damage for some turns. | **part.** `weapon-lifesteal-percent` (worn); as `Held`: missing. | Bloodbrand (15 % of the damage, 2 turns, on the caster); Crimson Pact (20 % of the damage, 3 turns, on an ally or the caster); Sanguine Aura (10 % of the damage, 3 turns, on every ally) |
| `mana-gain` | 5 | The caster gains Mana for a share of the damage. Nobody loses any. | **part.** `spell-hit-mana-percent` (worn). As a spell's part: missing. | Mana Needle (25 % of the damage); Arcane Shrapnel (10 % of the damage); Abyssal Pressure (20 % of the damage); Voltage Spike (20 % of the damage); Soul Leech (30 % of the damage, if target has withered) |
| `mana-restore` | 5 | Mana back, by [X], a share of the maximum, or as something happens. | **yes.** `restore-mana` {maxPercent}, `skill-mana` {power}. Capacitor needs a trigger ("your side Shocks an enemy"). | Mana Spring (100 % of [X], 5 % of max. Mana, on an ally, not the caster); Ocean Without Shores (10 % of max. Mana, on every ally); Mana Tide (5 % of max. Mana, on every ally but the caster); Capacitor (3 % of max. Mana, its side Shocks an enemy, 3 turns, on the caster); Soul Bargain (25 % of max. Mana, on the caster) |
| `mana-refund` | 1 | A share of the spell's cost comes back if it fells its target. | **part.** Model: `single-spell-turn-mana-refund-percent`, left to GM7. | Phoenix Spear (50 % of its cost, if it defeats its target) |
| `mana-steal` | 4 | The target loses Mana and the caster gains it, for a share of the damage. The old key `manaSiphonPercent` (15 spells) gave the caster Mana and took nothing; 3 of those steal now, and Shadow Spike is new. | **no.** `party-mana-drain-on-hit-percent` (worn) is the model. | Dark Siphon (25 % of the damage); Nightpiercer (30 % of the damage); Eventide Absolute (20 % of the damage, on each one struck); Shadow Spike (20 % of the damage) |
| `mana-burn` | 2 | The target loses Mana for a share of the damage; nobody gains it. | **no.** `spell-damage-mana-burn-percent` (a race's) is the model. | Mana Fracture (50 % of the damage); Aether Cascade (30 % of the damage, on each one struck) |
| `mana-give` | 1 | The caster gives up to [X] of its Mana, the ally gets 20 % more than that. | **no.** New. | Mana Transfer (100 % of [X], the ally gets 120 % of that, on an ally, not the caster) |
| `mana-for-healing` | 1 | Whoever heals gets Mana for a share of the healing given. | **no.** New: "ally heals" as a trigger. | Wellspring (10 % of healing given, 3 turns, on every ally) |
| `hp-price` | 7 | The caster pays HP: at the cast, or at the start of its turns. | **part.** Class skills have it: `ClassSkill.HpPercent` ("The last HP is never paid; with only that left it can't be used"). The same rule would fit; the drafts say nothing of the last HP. Immolate: at each turn's start for 3 turns. | Piercing Blood (5 % of max. HP, when cast); Crimson Renewal (5 % of max. HP, when cast); Sanguine Pact (10 % of max. HP, when cast); Vessel Covenant (15 % of max. HP, when cast); Immolate (3 % of max. HP, start of each of caster's turns, 3 turns); Soul Bargain (15 % of max. HP, when cast); Sanguine Shell (8 % of max. HP, when cast) |

#### F. Guards

| Kind | Spells | What it means | Engine | Which |
|---|---|---|---|---|
| `next-enemy-spell` | 2 | The next enemy spell that hits the bearer does half its damage. | **part.** `Held(incoming-attack-damage-percent {spell}, hits 1)`: counts any hit by a spell. For "all allies" once for each ally? See 10.2. | Arcane Intercept (−50 %, once, 3 turns, on an ally or the caster); Spellward Dome (−50 %, once, 3 turns, on every ally) |
| `next-enemy-spell-reflected` | 1 | The next enemy spell aimed at the bearer is turned back on its caster with 60 % of its power. It doesn't touch the bearer. | **part.** `reflect-spell-damage-percent` (class) sends a share back but the bearer is hit too. The old law of Ur-Mat, "Rebounding Words", is the model. | Arcane Reversal (60 % of it, once, 3 turns, on the caster) |
| `next-enemy-spell-swallowed` | 1 | The next enemy spell on the bearer does nothing, and gives it the Mana it cost. | **part.** `absorb-element-spell-chance` (worn): the same with a chance. For one spell: missing. | Spellstop (once, 3 turns, mana equal to its cost, on the caster) |
| `next-big-hit-nothing` | 1 | The next hit of more than 20 % of maximum HP does nothing. | **no.** New. | Aegis of Faith (over 20 % of max. HP, once, 3 turns, on an ally or the caster) |
| `no-damage` | 2 | It takes no damage. | **part.** `DamageTakenPercent(−100)`. Does a status's toll count? See 10.2. | Ice Block (1 turn, on the caster); Cryostasis (1 turn, on an ally, not the caster) |
| `debuffs-wait` | 1 | Its debuffs don't count down meanwhile. | **no.** `Ends` is a turn number: all would have to move on by one. `LostTurnsDontCount` is a model. | Ice Block (on the caster) |
| `when-it-ends` | 1 | Something follows as the ice ends. | **part.** `EffectAftermath` is for lasting effects only; a heal and a cure at the end: missing. | Cryostasis (heal, 25 % of max. HP, on an ally, not the caster / end-debuffs, all, on an ally, not the caster) |
| `debuff-ward` | 1 | The next debuff doesn't take hold. | **no.** `DebuffImmune` holds for turns, not for one. | Tide Ward (once, 3 turns, on an ally or the caster) |
| `debuff-immune` | 1 | No debuff takes hold. | **yes.** `DebuffImmune`; data `debuff-immune`. | Mercy of the Sun (2 turns, on an ally or the caster) |
| `saved-at-1-hp` | 1 | The first deadly hit leaves 1 HP, then it is healed for [X]. | **part.** `Undying(healPercent)`, `lethal-survive-chance`, `death-save` are models. Heal of [X] and "once": missing. | Dawn Shelter (once, 2 turns, healed for 100 %, of [X], on an ally or the caster) |
| `hp-not-below-1` | 1 | HP can't fall below 1. | **yes.** `Undying(0)`. | Last Grace (2 turns, on every ally) |
| `defeat-ward` | 1 | No spell of instant defeat works on it. | **no.** Nothing defeats outright yet. | Death Ward (3 turns, on the caster) |
| `damage-moved` | 1 | Half of the damage the ally takes goes to the caster instead. | **part.** `shared-burden` (worn) is the model. | Sanguine Bond (50 % of it, 3 turns, on an ally, not the caster) |
| `damage-shared` | 3 | A share of the damage one takes strikes others too. | **no.** Sunfire Brand: Fire damage to the branded one strikes the others. Superconductor: Lightning damage to a linked one strikes the other linked ones. Blood Link: the caster's damage strikes the target. No reactions, no spreading of what was spread (or it never ends): builder's rule. | Sunfire Brand (30 % of it, when target takes fire damage, 3 turns, fire, on every other enemy); Superconductor (30 % of it, when a linked enemy takes lightning damage, 3 turns, lightning, on the other linked ones); Blood Link (30 % of it, when the caster takes damage, 3 turns, all) |
| `retaliation` | 4 | Whoever strikes the bearer with a melee weapon takes [X]. | **part.** `MeleeRetaliation(percent of the damage, element)`: here the damage is an amount from [X]. | Burning Cloak (100 % of [X], melee, fire, 2 turns, on the caster); Phoenix Ward (100 % of [X], melee, fire, 2 turns, on every ally); Static Veil (100 % of [X], melee, lightning, 2 turns, on the caster); Crimson Shroud (100 % of [X], melee, blood, 2 turns, heals 50 %, on the caster) |
| `answer-to-a-miss` | 1 | Whoever misses the bearer takes [X]. | **part.** `riposte` is a blow with a weapon, once until its next turn. Here a spell's hit; does it answer every miss? See 10.2. | Aerial Riposte (100 % of [X], wind, 2 turns, on the attacker) |

#### G. Ending and stealing effects

| Kind | Spells | What it means | Engine | Which |
|---|---|---|---|---|
| `end-debuffs` | 17 | Ends one, two or all debuffs. "One" without a word is a random one, as the old `remove-random-debuff`. | **part.** `Cure {amount, poisonFirst}`: random. Missing: "the newest", "Burning first", "Hexed or Withered first". | Phoenix Renewal (all, if the target lives, on an ally or the caster); Tide Ward (1, burning first, on an ally or the caster); Soothing Rain (1, on every ally); Restoration Tide (2, on an ally or the caster); Ocean's Mercy (1, on every ally); Tideborn Refuge (all, on every ally); Ocean Without Shores (all, on every ally); Lesser Restoration (1, hexed or withered first, else the newest, on an ally or the caster); Divine Restoration (1, on an ally or the caster); Mercy of the Sun (1, on an ally or the caster); Touch Grass (1, on the caster); Regrowth (1, on an ally or the caster); Greater Regrowth (1, on an ally or the caster); Worldseed Miracle (all, on every ally); Dispel Magic (1, newest, if aimed at an ally or oneself, on an ally or the caster); Purifying Spring (1, on every ally); Gaia's Embrace (all, on every ally) |
| `end-debuffs-over-turns` | 1 | Ends one at the start of each turn. | **part.** `turn-start-cleanse-chance` (worn) is the model. | Life Current (1, start of each of their turns, 3 turns, on an ally or the caster) |
| `end-buffs` | 6 | Ends one buff (the newest) or all. | **part.** `Dispel {amount}` takes the oldest first and leaves element statuses alone (GM5-65). Missing: the newest. | Spellbreaker Lance (1, newest); Arcane Sundering (1, newest, on each one struck); Fracture the Law (all, on each one struck); Verdict of Light (1, newest); Oblivion Needle (1, newest); Dispel Magic (1, newest, if aimed at an enemy) |
| `steal-buffs` | 2 | Takes one buff (the newest) or all for the caster. | **no.** New. The turns left go along (as `Spread`). | Umbral Hook (1, newest); Sovereign's Nightlance (all) |
| `steal-stats` | 1 | The target's Intelligence and Wisdom −10 %, the caster's own +10 %. | **yes.** Two `AttributePercent` with two recipients. Percent of each one's own, by the rule line. | Void Lance (intelligence, wisdom, +10 %, 3 turns) |

#### H. The next blow and the next spell

| Kind | Spells | What it means | Engine | Which |
|---|---|---|---|---|
| `weapon-charge` | 16 | The next weapon attacks (or all within some turns) deal [X] more, as the element. | **no.** The old `next-melee-attack` and `unarmed-bonus-damage`. `weapon-power-flat` isn't it: an extra hit of an element with resistance. The statuses, drains and stuns that come with it need the same carrier. | Manastrike (100 % of [X], 1 attack, basic, on the caster); Arcane Infusion (100 % of [X], 2 attacks, basic, on the caster); Knocked (100 % of [X], 1 attack, earth, on the caster); Rock Body (100 % of [X], 3 turns, earth, only unarmed, on the caster); Electrocute (100 % of [X], 1 attack, lightning, on the caster); 1000 Seagulls (100 % of [X], 3 attacks, lightning, on the caster); Static Surge (100 % of [X], 2 turns, lightning, on an ally or the caster); Shroud of Silence (100 % of [X], 1 attack, dark, on the caster); Wounded Claw (100 % of [X], 1 attack, blood, heals 25 %, on the caster); Pierce In (100 % of [X], 1 attack, blood, armor pierce 35, on the caster); Sanguine Pact (100 % of [X], 2 attacks, blood, heals 50 %, on the caster); Vessel Covenant (100 % of [X], 3 turns, blood, heals 30 %, on the caster); Flame Blade (100 % of [X], 2 turns, fire, on an ally or the caster); Seismic Charge (100 % of [X], 3 turns, earth, on an ally or the caster); Frost Weapon (100 % of [X], 2 turns, ice, on an ally or the caster); Bless Weapon (100 % of [X], 2 turns, holy, on an ally or the caster) |
| `next-spell` | 5 | The next spell is stronger, cheaper, dearer or cast twice. | **no.** `SpellPowerPercent` for one spell. Recursion casts the last (the next) spell once more at 60 %. | Power Shot (+15 % power, once, 2 turns, on the caster); Mana Focus (−30 % Mana cost, once, 2 turns, on the caster); Recursion (cast once more, at 60 % of its power, at no cost, once, 2 turns, on the caster); Static Charge (+25 % power, lightning, once, 2 turns, on the caster); Supercharge (+40 % power, +30 % Mana cost, once, 2 turns, on an ally or the caster) |

#### I. Falling and rising

| Kind | Spells | What it means | Engine | Which |
|---|---|---|---|---|
| `defeat-chance` | 7 | A chance in 1000 that the target falls at once. Never bosses. | **no.** The old `instant-death-per-thousand`. Effect chance raises it. | Sudden Heart Attack (a tenth of the caster's Luck in 1000); Soul Extinction (20 in 1000, 40 if Withered); Sepulcher Verdict (30 in 1000); Last Requiem (40 in 1000, 80 if Withered); Gravesong (30 in 1000, if target has withered, on each one struck); Silence at the End (80 in 1000); Reaper's Scythe (20 in 1000, 40 if Withered) |
| `defeat-below` | 2 | The target falls if its HP is below a share, after the hit or at its next turn. Never bosses. | **no.** New. | Axiom Lance (below 15 % of max. HP, after the hit); Grave Sentence (below 20 % of max. HP, start of target's next turn) |
| `defeat-chances` | 1 | All of a target's chances of instant defeat are 3 times as high. | **no.** New. | Requiem Mark (3 ×, 3 turns) |
| `revive` | 3 | A fallen ally stands up with some HP. | **part.** The Phoenix plume raises (`party-revive`, `rise-again`): a fallen hero can be raised. By a cast on a fallen one: missing (nobody can choose a fallen ally yet). | Phoenix Renewal (100 % of [X], 20 % of max. HP, on a fallen ally); Genesis Dawn (20 % of max. HP, on every fallen ally); Resurrection (100 % of [X], 10 % of max. HP, on a fallen ally) |
| `rise-again` | 2 | The next time the bearer falls it stands up with [X] HP. | **yes.** `RiseAgain(percent of max HP)`; an amount from [X] is missing. | Flame Rebirth (100 % of [X], once, 3 turns, on an ally or the caster); Wings of the Phoenix (100 % of [X], once, 3 turns, on every ally) |
| `when-target-dies` | 2 | If the target dies within some turns, something happens. | **no.** Class trigger `enemy-falls` is the model. | Pallbearer's Touch (heal, 10 % of max. HP, 3 turns, on every ally); Silence at the End (status, Withered, 3 turns, on every other enemy) |
| `restore-on-death` | 1 | Each enemy that dies restores the caster. | **part.** `kill-restore-percent` (worn): 10 % HP and Mana is exactly its shape. For some turns: missing. | Harvest of Souls (10 % of max. HP, 10 % of max. Mana, 3 turns, when an enemy dies, on the caster) |
| `uses-up-fallen-enemy` | 4 | Uses the body of a fallen enemy. | **no.** The old `requiresDefeatedEnemy`/`consumeDefeatedEnemy`; bodies: combat.js 2851–2879. The mind must know whether a body lies there. | Summon - Call of the Dead (1); Corpse Burst (1); Raise Dead (2); Danse Macabre (all) |

#### J. The field and the weather

| Kind | Spells | What it means | Engine | Which |
|---|---|---|---|---|
| `field` | 5 | Something lies on the whole battle for some turns: each enemy at its turn, or as it does something, is harmed. | **no.** New. Not a fighter's effect: it belongs to the battle and to its caster, and ends with its turns. (Endless Night and Blood Moon are two more, made of effects from C and E on everybody.) Like the weather, it needs somebody whose turns count (GM5-192). | Hallowed Ground (100 % of [X], 3 turns, start of each of their turns, damage, holy, devil, demon, undead, on every enemy); Thorn Dominion (30 % of [X], 2 turns, when an enemy makes a weapon attack, damage, nature, on every enemy); Burning Ground (100 % of [X], 3 turns, start of each of their turns, damage, fire, on every enemy); Static Field (100 % of [X], 3 turns, when an enemy casts a spell, damage, lightning, on every enemy); Frozen Ground (3 turns, start of each of their turns, status, on every enemy) |
| `weather` | 1 | The caster picks one of the 23 weathers for 15 turns, over the natural one. Also on the map, for a few game hours. | **part.** `Battle.SetWeather` exists; the 23 kinds are in the tests until GM4 B10. On the map: GM4 (WX10, WX15). | Control Weather (events the shared set of 23, 15 turns, castable on map) |

#### K. Summons

| Kind | Spells | What it means | Engine | Which |
|---|---|---|---|---|
| `summon` | 34 | A creature fights beside the caster. Level and HP as the enemy file. | **part.** `summon-creature` {creature, count, mostActive, statsPercent}. A summon of a spell also grows (next line). | 7 |
| `summon-grows` | 34 | Its maximum HP rises by 200 % of [X], each of its attacks by 25 % of [X] (SP29). | **no.** New: a number added to HP and to each hit; the Augmentation's Vitality and Might multiply the creature. | all of 7 |
| `summon-has` | 5 | It has something for good: more Evasion, less weapon damage taken. | **part.** A lasting effect without an end on the summon. | Summon - Void Stalker (evasion, +30 %); Summon - High Griffon (evasion, +30 %); Summon - Undead Hulk (weapon damage taken −20 %); Summon - Storm Roc (evasion, +30 %); Summon - Wraith (weapon damage taken −30 %) |
| `while-summon-stands` | 11 | Something holds as long as it stands: for the party, for an enemy, or at each of its turns. | **no.** Nothing is tied to a fighter's standing. Kinds in it: 5 of C, 2 of E, 1 end of debuffs, 1 answer to spells, 1 "Frozen at 2 stacks", 1 guard ("intercept", as `intercept-ally-attack-chance`). | Summon - Fire Elemental (spell-power, fire, +10 %, on every ally); Summon - Water Elemental (end-debuffs, 1, start of the summon's turns, on the ally with the most debuffs); Summon - Greater Earth Spirit (intercepts-weapon-attacks, 25 %, on the caster); Summon - Earth Elemental (stat-percent, armor, +10 %, on every ally); Summon - Wind Elemental (stat-percent, speed, +10 %, on every ally); Summon - Storm Elemental (25 % of [X], damage, lightning, its side casts a Lightning spell, on a random enemy); Summon - Ice Elemental (frozen-at-stacks, stacks 2, on every enemy); Summon - Golden Dragon (healing-given, +15 %, on every ally); Summon - Black Dragon (spell-damage-dealt, −10 %, on every enemy); Summon - Elder Treant (15 % of [X], heal, start of each of the summon's turns, on the most wounded ally); Summon - Pale Monarch (defeat-chances, 2 ×, on every ally) |
| `when-summon-falls` | 3 | Something happens as it falls. | **part.** Class trigger `summon-falls`. | Summon - Greater Fire Spirit (50 % of [X], damage, fire, on every enemy); Summon - Greater Water Spirit (50 % of [X], heal, on every ally); Summon - Mana Golem (mana, +10 %, of golem's maximum HP, on the caster) |
| `summon-strikes-second` | 2 | Its attack strikes a second enemy. | **part.** `extra-target-spell`, `cleave-percent` on a natural weapon. | Summon - Lightning Elemental (50 % of the damage, when each attack, on one other enemy at random); Summon - High Griffon (100 % of the damage, its first attack each turn, on one other enemy at random) |
| `summon-below-half-hp` | 1 | Below half its HP it deals more damage. | **yes.** `low-hp-fury` on it. | Summon - Adult Bear (weapon-damage-dealt, +30 %) |
| `summon-drains` | 1 | The summoner heals for a quarter of its damage. | **no.** Drain to another. | Summon - Hemoghost (25 % of the damage it deals, on the caster) |
| `summon-hit-turn-gauge` | 1 | Each of its hits pushes the target's turn back. | **part.** `shift-turn-meter` as its hit's effect. | Summon - Storm Roc (−15 %) |
| `summon-casts` | 1 | It knows spells and casts them. | **yes.** An enemy file's `knownSpells`; "calls no beasts": leave two out. | Summon - Dryad (Leaf Bolt, Thorns Shot, Return to Form, Touch Grass, Touch Grass heals the most wounded ally, calls no beasts) |
| `shadow-clone` | 1 | A copy of the caster acts after it with half its attributes and its weapon. | **no.** A summon made from a sheet, not from a file. | Shadow Clone (2 turns, stats percent 50, vanishes at hit max hp 20, on the caster) |
| `shapeshift` | 1 | The caster is a bear for 3 turns: Strength and Vitality +25 %, Armor +20 %, no spells. | **part.** `natural-weapon`, `AttributePercent`, `DefensePercent`, `spellcasting-disabled`: all there, not together. "You can end it early as a free action": missing, an action of 0 AP on one's own turn. The weapon: see 10.2. | Bear's Form (form bear, 3 turns, on the caster) |

### 6.2 Who is struck, and how often

- Of the 340 hits: 204 strike one target, 132 every enemy, 4 random enemies.
- Nine strike several times with the whole [X] each time: Arcane Barrage (5 strikes, a random enemy each); Razor Squall (2 strikes, every enemy each time); Frost Shard (2 strikes, the target); Hail Curtain (3 strikes, every enemy each time); Arcane Missiles (3 strikes, the target); Crystal Shards (4 strikes, a random enemy each); Twister (3 strikes, the target); Tornado (4 strikes, a random enemy each); Icicle Volley (3 strikes, a random enemy each).
- The four with random enemies draw one for each strike. That the same one can be struck twice is the plain reading; no draft says it. [read]
- Recipients the records need: a chosen enemy; every enemy; random enemies; the caster; an ally or the caster; an ally but not the
  caster (Cryostasis, Mana Spring, Mana Transfer, Mending Vow, Sanguine Bond); every ally; every ally but the caster (Mana Tide); a
  fallen ally (Phoenix Renewal, Resurrection; every fallen one: Genesis Dawn); a chosen enemy **or** ally (Dispel Magic); the whole field; both sides in one
  spell (Soothing Rain, Ocean Without Shores, Genesis Dawn, Hallowed Ground and others). `effect.applied` has self, friendly-target, target,
  all-allies, all-enemies, summons.

### 6.3 The statuses, spell by spell

300 spells put a status on somebody (318 records). Percentage = the chance ("always" = 100 %), then stacks if more than one, the turns, and
for Burning and Blessed the share each turn (of the hit unless said). Shocked has no turns.

- **Exposed**: 18 spells
  - *the target* (6): Spell Bolt 15 %, 2 t; Arcane Lance 30 %, 2 t; Aether Rupture always, 2 stacks, 3 t; Mana Dart 20 %, 2 t; Glyph of Exposure always, start of each of target's next turns, 3 times; Arcane Overload 50 %, 2 t
  - *whom the charged blow hits* (2): Manastrike 50 %, 2 t; Arcane Infusion 50 %, 2 t
  - *each single strike* (2): Arcane Barrage 20 %, 2 t; Arcane Missiles 25 %, 2 t
  - *each one struck (every target of an all-enemies spell)* (7): Arcane Shrapnel 15 %, 2 t; Dragonbreath - Aether Storm 25 %, 2 t; Aether Nova always, 2 t; Null Star always, 2 t, as damage-later; Fracture the Law always, 3 stacks, 2 t; Axiom Unbound always, 3 stacks, 3 t; Mana Scatter 20 %, 2 t
  - *whom the summon hits* (1): Summon - Mana Golem 40 %, 2 t
- **Burning**: 35 spells
  - *the target* (17): Fire Bolt 20 %, 2 t, 15 %; Dragonbreath - Minor Ignition 20 %, 2 t, 15 %; Ember Brand 50 %, 3 t, 10 %; Fire Whip 25 %, 2 t, 15 %; Inferno Orb 30 %, 2 t, 15 %; Solar Lance 50 %, 2 t, 15 %; Solar Pike always, 3 t, 25 %; Meteor Spire 30 %, 2 t, 15 %, borrowed; Cinder Flick 30 %, 2 t, 15 %; Searing Ray 30 %, 2 t, 15 %, if target didn't have burning; Fireball 30 %, 2 t; Inferno Strike 40 %, 3 t, 15 %; Hellfire Pillar always, 2 t, 20 %; Sunfire Brand always, 3 t, 15 %; Sacred Flame always, 3 t, 45 %, borrowed, twice the share on Devils, Demons and Undead; Dawnbringer 40 %, 2 t, 15 %, borrowed; Boiling Blood always, 2 t, 25 %, borrowed
  - *each one struck (every target of an all-enemies spell)* (12): Minor Firewall 80 %, 2 t, 15 %; Dragonbreath - Cinderstorm 25 %, 2 t, 15 %; Hellfire Wave 40 %, 3 t, 20 %; Dragonbreath - Starfire 25 %, 2 t, 15 %; Burning Horizon 50 %, 2 t, 15 %, if target didn't have burning; Dragonbreath - Crown of Embers 30 %, 2 t, 15 %; Cinder Flood 70 %, 3 t, 15 %; Dragonbreath - Worldfire 35 %, 2 t, 15 %; Ashfall Crown always, 3 t, 20 %; The First Flame always, 3 t, 25 %, even on the immune; Burning Ground 30 %, 2 t, as field; Starburst always, 2 t, 15 %
  - *whom the summon hits* (3): Summon - Fire Spirit 30 %, 2 t, 15 %; Summon - Greater Fire Spirit 50 %, 2 t; Summon - Fire Elemental 40 %, 2 t
  - *who attacks the bearer* (2): Burning Cloak 50 %, 2 t, 15 % of [X]; Phoenix Ward 30 %, 2 t
  - *whom the charged blow hits* (1): Flame Blade 20 %, 2 t
- **Soaked**: 25 spells
  - *the target* (10): Water Bolt 20 %, 2 t; Seablade 30 %, 2 t; Lesser Cascade 25 %, 2 t; Tidal Spear 50 %, 2 t; Abyssal Pressure 40 %, 2 t; Deepcurrent Spear always, 3 t; Abyssal Spear 40 %, 2 t; Splash 30 %, 2 t; Riptide always, 2 t; Water Prison always, 3 t
  - *whom the summon hits* (3): Summon - Water Spirit 30 %, 2 t; Summon - Greater Water Spirit 40 %, 2 t; Summon - Water Elemental 40 %, 2 t
  - *every enemy* (2): Soothing Rain 40 %, 2 t; Ocean Without Shores always, 3 t
  - *each one struck (every target of an all-enemies spell)* (10): Deluge 60 %, 2 t; Abyssal Torrent always, 2 t; Dragonbreath - Drowning Torrent 25 %, 2 t; Dragonbreath - Tidal Maw 30 %, 2 t; Freezing Spray 30 %, 2 t, borrowed; Swirling Eddy always, 2 t; Tsunami always, 2 t; Mudslide 30 %, 2 t, borrowed; Raging Storm 30 %, 2 t, borrowed; Crimson Rain 25 %, 2 t, borrowed
- **Cracked**: 27 spells
  - *the target* (12): Rock Bolt 20 %, 3 t; Quick Drill 25 %, 3 t; Stone Spike always, 3 t; Petrifying Grasp 30 %, 3 t; Fault Breaker always, 2 stacks, 3 t; Mountain Crusher always, 2 stacks, 3 t, after the damage; Quake Hammer 30 %, 3 t; Mantlebreaker always, 3 stacks, 3 t; Pebble Shot 25 %, 3 t; Boulder 30 %, 3 t; Turn to Stone always, 2 stacks, 3 t, when it wakes; Tectonic Spike always, 2 stacks, 3 t
  - *whom the charged blow hits* (3): Knocked 40 %, 3 t; Rock Body 30 %, 3 t; Seismic Charge 50 %, 3 t
  - *each one struck (every target of an all-enemies spell)* (8): Pebble Spray 25 %, 2 t; Faultline 40 %, 3 t; Sundering Rift always, 3 t; Seismic Crown always, 3 t; Continental Break always, 2 stacks, 3 t; Sandblast 30 %, 3 t; Earthquake always, 3 t; Shattered Earth always, 3 stacks, 3 t
  - *whom the summon hits* (3): Summon - Greater Earth Spirit 40 %, 3 t; Summon - Earth Elemental 40 %, 3 t; Summon - Stone Giant 40 %, 3 t
  - *each single strike* (1): Crystal Shards 30 %, 3 t
- **Off-Balance**: 26 spells
  - *each one struck (every target of an all-enemies spell)* (13): Ashfall 40 %, 2 t, borrowed; Allgust 25 %, 2 t; Crosswind 50 %, 2 t; Sky Scythe 50 %, 2 t; Dragonbreath - Razor Gale 25 %, 2 t; Hurricane Choir always, 2 t; Dragonbreath - Sky Rupture 30 %, 2 t; Tsunami 30 %, 2 t, borrowed; Sandblast 25 %, 2 t, borrowed; Whistling Wind 30 %, 2 t; Whirlwind always, 2 t; Storm Front always, 2 t; Thunderclap 25 %, 2 t, borrowed
  - *the target* (8): Wind Bolt 20 %, 2 t; Quick Gust 25 %, 2 t; Wind Shear always, 2 t; Skyglass Spear always, 3 t; Umbral Hook 30 %, 2 t, borrowed; Riptide 30 %, 2 t, borrowed; Boulder 40 %, 2 t, borrowed; Gale Spear always, 2 t
  - *each single strike* (3): Razor Squall 20 %, 2 t; Twister 20 %, 2 t; Tornado 25 %, 2 t
  - *whom the summon hits* (2): Summon - Wind Elemental 40 %, 2 t; Summon - Storm Roc 40 %, 2 t
- **Shocked**: 26 spells
  - *the target* (8): Lightning Bolt 25 %; Spark 20 %; Static Jolt 40 %; Static Cage always, start of each of target's next turns, 2 times; Dragonbreath - Thunder Maw 25 %; Voltage Spike 25 %; Thunderhead Verdict always; Arc Flash 30 %
  - *whom the charged blow hits* (3): Electrocute 40 %; 1000 Seagulls 15 %; Static Surge 30 %
  - *each one struck (every target of an all-enemies spell)* (10): Chain Lightning 20 %; Stormchain 30 %; Storm Burst 20 %; Chain Resonance 25 %; Tempest Circuit always; Dragonbreath - Thunder Crown 30 %; Dragonbreath - Storm of Ages 35 %; Judgment of the Storm King always; Crackle 15 %; Raging Storm always
  - *who attacks the bearer* (1): Static Veil 50 %
  - *whom the summon hits* (2): Summon - Lightning Elemental 40 %; Summon - Storm Elemental 40 %
  - *each single strike* (1): Ball Lightning 20 %
  - *an enemy that casts* (1): Static Field 50 %
- **Chilled**: 37 spells
  - *each one struck (every target of an all-enemies spell)* (12): Avalanche 30 %, 2 t, borrowed; Minor Cold 30 %, 2 t; Icy Burst 25 %, 2 t; Freezing Spray 50 %, 2 t; Absolute Zero always, 3 t; Dragonbreath - Winter Dominion 25 %, 2 t; Glacial Eclipse always, 2 t; Permafrost Torrent always; Zero Horizon always, 2 stacks, 2 t; Grave Chill 30 %, 2 t, borrowed; Pale Requiem 30 %, 2 t, borrowed; Frost Nova always, 2 t
  - *each single strike* (3): Frost Shard 25 %, 2 t; Hail Curtain 15 %, 2 t; Icicle Volley 20 %, 2 t
  - *the target* (16): Ice Bolt 20 %, 2 t; Dragonbreath - Frost Form 25 %, 2 t; Sudden Spike 30 %, 2 t; Dragonbreath - Rimefang 25 %, 2 t; Glacial Prison always, 2 stacks, 3 t; Glacial Spear 50 %, 2 stacks, 2 t; Frost Prison always, 2 stacks, 2 t, if target didn't have chilled; Absolute Spear 30 %, 2 t; Glacial Lance 40 %, 2 t, if target isn't frozen; Everfrost Spike always, 3 t, if target isn't frozen; Winter's Needle always, 2 t, after the damage; Frost Nip 30 %, 2 t; Numbing Frost always, 3 t; Glacier Crash always, 2 stacks, 2 t; Rime Spike always, 2 t; Frozen Tomb always, 2 stacks, if a boss resisted
  - *who attacks the bearer* (3): Ice Shield 50 %, 2 t, melee only; Icebound Aegis 40 %, 2 t, melee only; Frost Armor 40 %, 2 t, melee only
  - *whom the summon hits* (1): Summon - Ice Elemental 40 %, 2 t
  - *whom the charged blow hits* (1): Frost Weapon 25 %, 2 t
  - *each enemy, at its turn* (1): Frozen Ground 40 %, 2 t, as field
- **Frozen**: 4 spells
  - *the target* (2): Frost Prison always, if target already has chilled; Frozen Tomb always, 2 t, a boss resists 50 %
  - *each one struck (every target of an all-enemies spell)* (2): Glacial Silence always, if target already has chilled; The Unending Winter always, even on one just thawed
- **Blessed**: 13 spells
  - *the caster* (2): Holy Bolt 20 %, 2 t, 15 %; Dragonbreath - Dawnfire 30 %, 2 t, 10 % of the damage
  - *an ally or the caster* (3): Lesser Heal 30 %, 2 t, 20 % of [X]; Greater Heal always, 2 t, 20 % of [X]; Divine Restoration always, 2 t, 15 % of [X]
  - *every ally* (7): Blessing of Dawn always, 3 t, 3 % of max. HP; Hallowed Ground always, 3 t, 4 % of max. HP, as field; Seraphic Lance always, 2 t, 10 % of the damage; Sanctuary Hymn always, 3 t, 100 % of [X]; Seraphic Shelter always, 3 t, 15 % of [X]; Devoted Aura always, 4 t, 2 % of max. HP; Hallowed Refuge always, 3 t, 5 % of max. HP
  - *whom the summon heals* (1): Summon - Radiant Sentinel always, 2 t, 20 % of the heal
- **Hexed**: 23 spells
  - *each one struck (every target of an all-enemies spell)* (9): Hellfire Wave 30 %, 3 t, borrowed; Dragonbreath - Intimidate 30 %, 3 t; Void Maw always, 3 t; Nightfall Surge 30 %, 3 t; Abyssal Wake 40 %, 2 stacks, 3 t; Blackened Horizon always, 2 stacks, 3 t; Eventide Absolute always, 3 stacks, 3 t; Creeping Darkness 25 %, 3 t; Umbral Tide always, 2 stacks, 3 t
  - *whom the summon hits* (3): Summon - Lesser Imp 30 %, 3 t; Summon - Void Stalker 40 %, 3 t; Summon - Black Dragon 40 %, 3 t
  - *the target* (8): Dark Bolt 20 %, 3 t; Shade Needle 40 %, 3 t; Curse of Frailty always, 3 t; Shadow Rend 50 %, 2 stacks, 3 t; Nightpiercer 30 %, 3 t; Eclipse Verdict always, 3 t, 2 stacks if Hexed already; Shadow Flick 30 %, 3 t; Shadow Spike always, 3 t
  - *who attacks the bearer* (2): Black Sanctuary always, 3 t, within 3 turns, once; Eclipse Mantle 50 %, 3 t, melee only, within 2 turns
  - *whom the charged blow hits* (1): Shroud of Silence always, 3 t
- **Rooted**: 25 spells
  - *whom the summon hits* (6): Summon - Juvenile Wolf 25 %, 2 t; Summon - Juvenile Bear 30 %, 2 t; Summon - Adult Bear 40 %, 2 t; Summon - Elder Treant 50 %, 2 t; Summon - High Griffon 30 %; Summon - Dryad 40 %, 2 t
  - *the target* (11): Leaf Bolt 20 %, 2 t; Thorns Shot 25 %, 2 t; Bramble Bind 50 %, 2 t; Vine Whip 40 %, 2 t; Rooting Lance always, 2 t; Heartwood Spear 40 %, 2 t; Ancestor Root always, 3 t; Thorn Tyrant always, 3 t; Seed Shot 25 %, 2 t; Strangling Vines always, 3 t; Nature's Wrath always, 2 t
  - *who attacks the bearer* (2): Sapling Guard 50 %, 2 t, melee only, within 2 turns, once; Wildgrowth 40 %, 2 t, within 3 turns
  - *each one struck (every target of an all-enemies spell)* (6): Briar Volley 25 %, 2 t; Verdant Eruption 50 %, 2 t; Briarstorm always, 2 t; Dragonbreath - Blight Bloom 25 %, 2 t; Grasping Weeds 30 %, 2 t; Wrath of the Wilds always, 3 t
- **Withered**: 28 spells
  - *the target* (10): Dimming Touch 40 %, 2 t; Deadly Glare 30 %, 2 t; Death Bolt 20 %, 3 t; Health Grasp always, 3 t; Eerie Shock 25 %, 2 t; Grave Lance 30 %, 2 t; Silence at the End always, 3 t; Grave Touch 30 %, 2 t; Rot always, 3 t; Plague always, 3 t
  - *whom the summon hits* (6): Summon - Call of the Dead 30 %, 2 t; Summon - Undead Hulk 40 %, 2 t; Sepulcher Verdict 30 %, 2 t; Summon - Pale Monarch 40 %, 2 t; Raise Dead 30 %; Summon - Wraith 40 %, 2 t
  - *each one struck (every target of an all-enemies spell)* (12): Grave Chill 30 %, 2 t; Deathwave always, 2 t; Withering Choir 50 %, 3 t; Dragonbreath - Sepulchral Miasma 25 %, 2 t; Dragonbreath - Grave Tempest 30 %, 2 t; Ossuary Storm 30 %, 2 t; Gravesong 50 %, 3 t; Spore Cloud 30 %, 2 t, borrowed; Wail 25 %, 2 t; Corpse Burst 30 %, 2 t; Necrotic Wave always, 3 t; Danse Macabre always, 3 t
- **Bleeding**: 30 spells
  - *each single strike* (3): Razor Squall 15 %, 3 t, borrowed; Crystal Shards 15 %, 3 t, borrowed; Icicle Volley 15 %, 3 t, borrowed
  - *each one struck (every target of an all-enemies spell)* (10): Sky Scythe 25 %, 3 t, borrowed; Briar Volley 25 %, 3 t, borrowed; Scarlet Surge 25 %, 3 t; Dragonbreath - Crimson Deluge 25 %, 3 t; Crimson Nova 30 %, 3 t; Hematic Storm 50 %, 3 t; Sanguine Deluge always, 3 t; Crimson Rain 40 %, 3 t; Crimson Tide always, 3 t; Bloodbath always, 3 t, 2 times
  - *the target* (12): Shadow Rend 30 %, 3 t, borrowed; Thorn Tyrant 40 %, 3 t, borrowed; Blood Bolt 20 %, 3 t; Crimson Pinprick 40 %, 3 t; Hemorrhage Lance always, 3 t; Sanguine Lance 30 %, 3 t; Hemalock always, 3 t; Arterial Ruin always, 3 t, 2 times; Blood Sun Apotheosis always, 3 t; Crimson Dart 25 %, 3 t; Open Veins always, 3 t; Vein Spike always, 3 t
  - *whom the charged blow hits* (3): Wounded Claw 40 %, 3 t; Pierce In 50 %, 3 t; Bloodbrand 30 %, within 2 turns
  - *whom the summon hits* (1): Summon - Hemoghost 40 %, 3 t
  - *who attacks the bearer* (1): Crimson Shroud 50 %, 3 t
- **The status of the element it strikes as**: 1 spells
  - *the target* (1): Prismatic Bolt 30 %, 2 t, borrowed

**Beyond a plain chance** (each works for `StatusChance` only with a condition or a loop around it): the condition on a status the target
has or hasn't; a status put on whoever strikes the bearer (Black Sanctuary, Eclipse Mantle, Sapling Guard, Wildgrowth and the retaliations); one laid again at
each later turn (Static Cage, Glyph of Exposure); one drawn at each strike; Blessed with a share of **maximum HP** (Blessing of Dawn, Hallowed Ground, Devoted Aura,
Hallowed Refuge, Ward of Light), an amount worked out at the cast; Frozen for 2 turns or one longer (Frozen Tomb, Everfrost Spike) though its time is fixed;
a status put on somebody the target's own immunity keeps off (The First Flame: `Unpreventable`; The Unending Winter: past the respite "Thawed").

### 6.4 The percentages, by what they change

`all` = all eight attributes. Healing received, maximum HP, Armor, Evasion and Accuracy are no attributes.

| What | Records | Which |
|---|---|---|
| evasion | 22 | *each one struck:* Dragonbreath - Aether Storm −15 %, 2 t (D); Tidal Rupture −20 %, 2 t; Dragonbreath - Sky Rupture −30 %, 2 t (D); Crown of the Open Sky −40 %, 2 t; Judgment of Noon −20 %, 2 t <br> *every ally:* Rainveil +15 %, 3 t; Fortress of Stone −10 %, 3 t; Cyclone Guard +20 %, 3 t; Endless Night +10 %, 3 t <br> *the target:* Abyssal Spear −30 %, 2 t; Magnetize −20 %, 2 t <br> *an ally or the caster:* Stone Bastion −10 %, 3 t; Whiteout Veil +25 %, 3 t <br> *the caster:* Gale Step +30 %, 2 t; Aerial Riposte +20 %, 2 t; Forecast +15 %, 3 t; Thunderstep +15 %, 2 t; Static Veil +15 %, 2 t; Night Mantle +25 %, 2 t; Shroud of Silence +25 %, 2 t; Windwalk +50 %, 2 t; Cloak of Dusk +15 %, 2 t |
| armor | 21 | *the target:* Sunforge Lance −20 %, 2 t; Dragonbreath - Erode −30 %, 3 t (D); Heartwood Spear −25 %, 2 t <br> *the caster:* Minor Fortify +15 %, 4 t; Rock Body +20 %, 3 t; Icebound Aegis +30 %, 3 t; Bear's Form +20 %, 3 t <br> *an ally or the caster:* Stone Bastion +40 %, 3 t; Sapling Guard +20 %, 2 t; Ancient Bark +25 %, 3 t; Frost Armor +20 %, 3 t; Bone Armor +25 %, 3 t, +5 for each enemy defeated this battle, at most +25 <br> *every ally:* Fortress of Stone +25 %, 3 t; Worldheart Bastion +50 %, 3 t; Crystal Bulwark +20 %, 3 t; Consecrated Ward +15 %, 3 t; Dawn's Shelter +10 %, 3 t; Seraphic Shelter +15 %, 2 t; Veinward +20 %, 2 t; Granite Bulwark +20 %, 3 t; Devoted Aura +10 %, 4 t |
| speed | 15 | *each one struck:* Dragonbreath - Tidal Maw −20 %, 2 t (D); Crown of the Open Sky −25 %, 2 t; Dragonbreath - Winter Dominion −20 %, 2 t (D); The Unending Winter −40 %, 3 t <br> *the target:* Petrifying Grasp −15 %, 3 t; Tempest Needle −25 %, 2 t; Tempest Lancer −30 %, 2 t; Boiling Blood −10 %, 2 t <br> *the caster:* Minor Boost +10 %, 3 t; Sky Cutter +10 %, 2 t; Lightning Form +20 %, 2 t <br> *every ally:* Tailwind +10 %, 2 t; Eye of the Gale +15 %, 3 t; Fresh Breeze +5 %, 2 t <br> *an ally or the caster:* Zephyr Touch +10 %, 2 t |
| healing-received | 9 | *each one struck:* Dragonbreath - Crown of Embers −25 %, 3 t (D); Dragonbreath - Worldfire −30 %, 2 t (D); The First Flame −50 %, 3 t; Dragonbreath - Sepulchral Miasma −20 %, 2 t (D) <br> *an ally or the caster:* Regrowth +20 %, 3 t; Greater Regrowth +25 %, 3 t; Ancient Bark +25 %, 3 t <br> *every ally:* Worldroot Balm +20 %, 3 t; Worldbloom +20 %, 3 t |
| accuracy | 9 | *every enemy:* Deflect Missiles −30 %, 3 t, ranged attacks against your side; Smoke Screen −15 %, 2 t, weapon attacks against your side; Calm Within −30 %, 3 t, attacks against the target; Endless Night −20 %, 3 t <br> *the target:* Radiant Spear −25 %, 2 t; Numbing Frost −10 %, 2 t; Dawnbringer −25 %, 2 t; Piercing Radiance −30 %, 2 t <br> *each one struck:* Swarm −15 %, 3 t |
| all | 6 | *every enemy:* Axiom Unbound −15 %, 3 t; Event Horizon −10 %, 2 t; Nightfall Surge −12 %, 2 t <br> *the target:* Curse of Frailty −10 %, 3 t <br> *each one struck:* Dragonbreath - Blight Bloom −5 %, 2 t (D) <br> *every ally:* Worldseed Miracle +10 %, 3 t |
| strength | 5 | *every enemy:* Pale Requiem −10 %, 2 t; Ossuary Storm −25 %, 2 t <br> *each one struck:* Dragonbreath - Grave Tempest −20 %, 3 t (D) <br> *the caster:* Bloodbrand +10 %, 2 t; Sanguine Pact +15 %, 2 t |
| vitality | 4 | *the target:* Dragonbreath - Minor Ignition −5 %, 4 t (D); Grave Lance −10 %, 2 t <br> *each one struck:* Dragonbreath - Cinderstorm −8 %, 2 t (D); Dragonbreath - Starfire −10 %, 2 t (D) |
| mind | 3 | *each one struck:* Dragonbreath - Thunder Crown −20 %, 2 t (D); Dragonbreath - Storm of Ages −20 %, 2 t (D); Judgment of the Storm King −25 %, 2 t |
| strength, dexterity | 2 | *an ally or the caster:* Reinforce +8 %, 3 t <br> *every enemy:* Dragonbreath - Intimidate −5 %, 3 t (D) |
| max-hp | 2 | *an ally or the caster:* Verdant Renewal +10 %, 3 t <br> *every ally:* Elderwood Renewal +15 %, 3 t |
| wisdom | 1 | *each one struck:* Dragonbreath - Drowning Torrent −10 %, 2 t (D) |
| speed, luck | 1 | *the caster:* Hellstride +15 %, 3 t |
| dexterity | 1 | *each one struck:* Thorn Tempest −20 %, 2 t |
| intelligence | 1 | *the caster:* Blood Sun Apotheosis +30 %, 3 t |
| strength, vitality | 1 | *the caster:* Bear's Form +25 %, 3 t |

"Maximum HP" for some turns is Verdant Renewal and Elderwood Renewal; what happens to HP above the maximum as it ends isn't said. Accuracy against one side only: Deflect Missiles (ranged attacks), Smoke Screen (weapons), Calm Within (one bearer). They
are written as less Accuracy of the attackers; in the engine it is simpler as the bearers' Evasion or as a percentage of the attack against them.

### 6.5 More damage, and the heals

**`damage-more`:** Spellbreaker Lance: +20 %, if target had no buff; Ember Lance: +30 %, if target has burning; Burning Horizon: +30 %, if target already has burning; Lesser Cascade: 15 % for each cast of this spell in a row before this one, by this caster; Pressure Wave: +25 %, if target has soaked; Abyssal Compression: +50 %, if target has soaked; Mountain Crusher: 15 % for each cracked stack, at most 45 %; Faultline Burst: 10 % for each cracked stack, at most 30 %; World's Weight: 1 % for each 2 Armor of the target, at most 50 %; Gale Lance: 1 % for each point of Speed of the caster over the target's, at most 40 %; Lightning Spear: +30 %, if target has shocked; Thunderbolt Ascendant: 10 % for each Lightning spell the caster has cast this battle, at most 50 %; Shatterstorm: +50 %, if target is frozen; Shatterstorm: 10 % for each chilled stack; Glacial Lance: +50 %, if target is frozen; Winter's Needle: 15 % for each chilled stack, at most 45 %; Radiant Judgment: devil, demon, undead, +80 %; Luminous Verdict: devil, demon, undead, +30 %; Solar Verdict: devil, demon, undead, +50 %; Dawn's Edict: devil, demon, undead, +50 %; Judgment of Noon: devil, demon, undead, +55 %; Consecrated Wave: devil, demon, undead, +30 %; Verdict of Light: devil, demon, undead, +50 %; Celestial Judgment: devil, demon, undead, +80 %; Solar Condemnation: devil, demon, undead, +40 %; Genesis Dawn: devil, demon, undead, +100 %; Abyssal Bolt: 15 % for each hexed stack, at most 45 %; Return to Form: undead, +70 %; Verdant Tempest: +25 %, if target has rooted; Rootbreaker: +40 %, if target has rooted; Soul Rend: +30 %, if target has withered; Mourning Bell: +25 %, if target has withered; Grave Chorus: 10 % for each enemy defeated this battle, at most 50 %; Heartpiercer: +30 %, if target has bleeding; Scarlet Execution: +50 %, if target below 30% HP; Sanguine Pike: 1 % for each 2% of the caster's HP missing, at most 40 %; Air Blade: +30 %, if target has off-balance; Rime Spike: +50 %, if target is frozen; Hallowed Strike: devil, demon, undead, +30 %; Bless Weapon: devil, demon, undead, +50 %, on weapon-charge; Dawnbringer: devil, demon, undead, +50 %; Piercing Radiance: devil, demon, undead, +50 %; Grim Toll: +30 %, if target below 50% HP.

Whether several of these add up or multiply, with each other and with a reaction's percentage, no draft says. The reactions add up among
themselves (`Strengthened`). Overlaps are rare: Holy against a Hexed or Withered undead (Purify +30 % beside +50 %).

**`heal`:** Phoenix Renewal: 100 % of [X], if the target lives, on an ally or the caster; Mending Spring: 100 % of [X], on an ally or the caster; Mending Current: 100 % of [X], 5 % of max. HP, on an ally or the caster; Mending Current: 40 % of [X], on the most wounded other ally; Surging Cure: 100 % of [X], 5 % of max. HP, on an ally or the caster; Restoration Tide: 100 % of [X], 10 % of max. HP, on an ally or the caster; Life Current: 100 % of [X], 10 % of max. HP, on an ally or the caster; Tidal Sanctuary: 100 % of [X], 10 % of max. HP, on an ally or the caster; Reservoir Blessing: 100 % of [X], 5 % of max. HP, on every ally; Ocean's Mercy: 100 % of [X], 10 % of max. HP, on every ally; Tideborn Refuge: 100 % of [X], 10 % of max. HP, on every ally; Ocean Without Shores: 100 % of [X], 25 % of max. HP, on every ally; Worldheart Bastion: 100 % of [X], 10 % of max. HP, on every ally; Frozen Mercy: 100 % of [X], 10 % of max. HP, on an ally or the caster; Lesser Heal: 100 % of [X], on an ally or the caster; Greater Heal: 100 % of [X], 5 % of max. HP, on an ally or the caster; Solar Verdict: 30 % of the damage, on the most wounded ally; Divine Restoration: 100 % of [X], 10 % of max. HP, on an ally or the caster; Mercy of the Sun: 100 % of [X], 15 % of max. HP, on an ally or the caster; Dragonbreath - Dawnfire: +20 HP, 5 % of max. HP, on the caster; Consecrated Wave: 25 % of the damage, split, on every ally; Seraphic Shelter: 100 % of [X], 10 % of max. HP, on every ally; Genesis Dawn: 10 % of max. HP, on every ally; Touch Grass: 100 % of [X], on the caster; Regrowth: 100 % of [X], 10 % of max. HP, on an ally or the caster; Greater Regrowth: 100 % of [X], 15 % of max. HP, on an ally or the caster; Verdant Renewal: 100 % of [X], 15 % of max. HP, on an ally or the caster; Worldroot Balm: 100 % of [X], 10 % of max. HP, on every ally; Worldbloom: 100 % of [X], 20 % of max. HP, on every ally; Elderwood Renewal: 100 % of [X], 10 % of max. HP, on every ally; Worldseed Miracle: 100 % of [X], 25 % of max. HP, on every ally; Coagulate: 100 % of [X], 5 % of max. HP, on the caster; Crimson Renewal: 100 % of [X], 10 % of max. HP, + 2 × the HP paid, on an ally, not the caster; Veinward: 100 % of [X], 10 % of max. HP, on every ally; Heartbreaker: 15 % of the damage, on every ally; Cauterize: 100 % of [X], 5 % of max. HP, on an ally or the caster; Healing Mist: 100 % of [X], on every ally; Purifying Spring: 100 % of [X], on every ally; Ocean's Embrace: 100 % of [X], 30 % of max. HP, on an ally or the caster; Zephyr Touch: 100 % of [X], on an ally or the caster; Winter's Embrace: 100 % of [X], on every ally; Radiant Burst: 80 % of [X], on every ally; Wildgrowth: 100 % of [X], on every ally; Gaia's Embrace: 100 % of [X], on every ally.

---

## 7. The summons

A summon stands for the battle, one at a time of a spell (the Juvenile Wolf and Raise Dead two, Danse Macabre four), takes its turns by itself, keeps its creature's level and grows with
[X] of the cast: maximum HP + 200 % of [X], each hit + 25 % of [X] (SP29). SAMPLE's Stone Giant shows it: 1,518 + 2 × [X].
HP and level agree with the old enemy files in the old game's own code for every existing creature (the Earth Elemental has 300, or 322 when its random gear is a
shield). [ran] A part of these HP comes from the creatures' **old classes**, which don't come over: without them the Stone Giant has 675, not 1,518, and only the Fire Spirit,
the Water Spirit and the Lesser Imp keep theirs. [ran] GM7-25

| Spell | T | AP | Mana | Creature today | HP today | Its hits put on | Growth on | Extra, new | Falls away (today's bonus) |
|---|---|---|---|---|---|---|---|---|---|
| Summon - Fire Spirit | 2 | 3 | 25 | Fire Spirit, Level 8 | 68 | Burning 30 %, 2 t, 15 % of the hit | attacks and spells | – | – |
| Summon - Greater Fire Spirit | 3 | 3 | 40 | Greater Fire Spirit, no level named | not named | Burning 50 %, 2 t, no share named | attacks and spells | `when-summon-falls` 50 % of [X], damage, fire, on every enemy | +50 % HP and +25 % damage |
| Summon - Fire Elemental | 5 | 3 | 82 | Fire Elemental, Level 25 | 225 | Burning 40 %, 2 t, no share named | attacks and spells | `while-summon-stands` spell-power, fire, +10 %, on every ally | – |
| Summon - Water Spirit | 1 | 3 | 17 | Water Spirit, Level 3 | 50 | Soaked 30 %, 2 t | attacks and spells | – | – |
| Summon - Greater Water Spirit | 4 | 3 | 55 | Greater Water Spirit, Level 13 | 133 | Soaked 40 %, 2 t | attacks and spells | `when-summon-falls` 50 % of [X], heal, on every ally | +40 % HP and +25 % damage |
| Summon - Water Elemental | 6 | 3 | 100 | Water Elemental, Level 25 | 228 | Soaked 40 %, 2 t | attacks and spells | `while-summon-stands` end-debuffs, 1, start of the summon's turns, on the ally with the most debuffs | +25 % HP (the draft is silent) |
| Summon - Greater Earth Spirit | 4 | 3 | 56 | Greater Earth Spirit, Level 18 | 195 | Cracked 40 %, 3 t | attacks | `while-summon-stands` intercepts-weapon-attacks, 25 %, on the caster | +30 % HP and +20 % damage |
| Summon - Earth Elemental | 6 | 3 | 100 | Earth Elemental, Level 25 | 300 | Cracked 40 %, 3 t | attacks | `while-summon-stands` stat-percent, armor, +10 %, on every ally | +30 % HP |
| Summon - Stone Giant | 7 | 3 | 140 | Stone Giant, Level 48 | 1518 | Cracked 40 %, 3 t | attacks | – | – |
| Summon - Wind Elemental | 5 | 3 | 82 | Wind Elemental, Level 25 | 190 | Off-Balance 40 %, 2 t | attacks | `while-summon-stands` stat-percent, speed, +10 %, on every ally | – |
| Summon - Lightning Elemental | 6 | 3 | 100 | Lightning Elemental, Level 25 | 207 | Shocked 40 % | attacks | `summon-strikes-second` 50 % of the damage, when each attack, on one other enemy at random | +20 % damage |
| Summon - Storm Elemental | 7 | 3 | 140 | Storm Elemental, Level 50 | 409 | Shocked 40 % | attacks | `while-summon-stands` 25 % of [X], damage, lightning, its side casts a Lightning spell, on a random enemy | +10 % damage |
| Summon - Ice Elemental | 5 | 3 | 82 | Ice Elemental, Level 25 | 273 | Chilled 40 %, 2 t | attacks | `while-summon-stands` frozen-at-stacks, stacks 2, on every enemy | – |
| Summon - Radiant Sentinel | 4 | 3 | 56 | Radiant Sentinel, Level 18 | 215 | Blessed 100 %, 2 t, 20 % of the heal | attacks and spells | – | – |
| Summon - Golden Dragon | 8 | 3 | 180 | Golden Dragon, Level 60 | 1716 | – | attacks and spells | `while-summon-stands` healing-given, +15 %, on every ally | – |
| Summon - Lesser Imp | 1 | 3 | 14 | Lesser Imp, Level 1 | 11 | Hexed 30 %, 3 t | attacks and spells | – | – |
| Summon - Void Stalker | 4 | 3 | 50 | Void Stalker, Level 16 | 129 | Hexed 40 %, 3 t | attacks and spells | `summon-has` evasion, +30 % | – |
| Summon - Black Dragon | 8 | 3 | 180 | Black Dragon, Level 60 | 1639 | Hexed 40 %, 3 t | attacks and spells | `while-summon-stands` spell-damage-dealt, −10 %, on every enemy | – |
| Summon - Juvenile Wolf | 1 | 3 | 16 | Juvenile Wolf, Level 2, at most 2 | 16 | Rooted 25 %, 2 t | attacks | – | – |
| Summon - Juvenile Bear | 2 | 3 | 27 | Juvenile Bear, Level 3 | 37 | Rooted 30 %, 2 t | attacks | – | – |
| Summon - Adult Bear | 3 | 3 | 39 | Adult Bear, Level 8 | 93 | Rooted 40 %, 2 t | attacks | `summon-below-half-hp` weapon-damage-dealt, +30 % | +25 % HP and +20 % damage |
| Summon - Elder Treant | 5 | 3 | 82 | Elder Treant, Level 20 | 378 | Rooted 50 %, 2 t | attacks | `while-summon-stands` 15 % of [X], heal, start of each of the summon's turns, on the most wounded ally | +20 % HP |
| Summon - High Griffon | 7 | 3 | 140 | High Griffon, Level 52 | 603 | Rooted 30 %, no turns named | attacks | `summon-has` evasion, +30 %; `summon-strikes-second` 100 % of the damage, its first attack each turn, on one other enemy at random | +10 % HP |
| Summon - Call of the Dead | 2 | 3 | 18 | Undead Thrall, Level 10 | 94 | Withered 30 %, 2 t | attacks | – | – |
| Summon - Undead Hulk | 5 | 3 | 82 | Undead Hulk, Level 23 | 297 | Withered 40 %, 2 t | attacks | `summon-has` weapon damage taken −20 % | – |
| Sepulcher Verdict | 6 | 3 | 104 | Undead Thrall, Level 10 | 94 | Withered 30 %, 2 t (implied: 10.1) | attacks | – | – |
| Summon - Pale Monarch | 9 | 3 | 250 | Pale Monarch, Level 80 | 730 | Withered 40 %, 2 t | attacks | `while-summon-stands` defeat-chances, 2 ×, on every ally | – |
| Summon - Hemoghost | 3 | 3 | 35 | Hemoghost, Level 11 | 143 | Bleeding 40 %, 3 t | attacks | `summon-drains` 25 % of the damage it deals, on the caster | – |
| Summon - Mana Golem | 4 | 3 | 56 | Mana Golem, Level 18 | 200 | Exposed 40 %, 2 t | attacks | `when-summon-falls` mana, +10 %, of golem's maximum HP, on the caster | – |
| Summon - Storm Roc | 7 | 3 | 140 | Storm Roc, Level 50 | 600 | Off-Balance 40 %, 2 t | attacks | `summon-has` evasion, +30 %; `summon-hit-turn-gauge` −15 % | – |
| Summon - Dryad | 4 | 3 | 56 | Dryad, Level 18 | 181 | Rooted 40 %, 2 t | attacks and spells | `summon-casts` Leaf Bolt, Thorns Shot, Return to Form, Touch Grass, Touch Grass heals the most wounded ally, calls no beasts | – |
| Raise Dead | 5 | 3 | 75 | Undead Thrall, Level 10, 2 at once, at most 2 | 94 | Withered 30 %, no turns named | attacks | – | – |
| Summon - Wraith | 7 | 3 | 140 | Wraith, Level 69 | 451 | Withered 40 %, 2 t | attacks | `summon-has` weapon damage taken −30 % | – |
| Danse Macabre | 9 | 3 | 250 | Undead Thrall, Level 10, at most 4 | 94 | not said: 10.1 | attacks | – | – |

- **New creatures:** Mana Golem and Storm Roc, and the Greater Fire Spirit, which has no file (stats, look and spells for GM9; stand-ins until then). War Horn and Imp Retinue, two of the seven, call
  a Hill Troll and Void Imps beside these 31. **On existing enemies:** the Dryad (Dryad
  Matriarch, 181 HP), the Wraith (Duskpine Wraith, 451 HP). 31 creatures in all, 28 of them with an old file.
- **"Attacks" or "attacks and spells":** 12 summons grow with both, 22 with "every attack". Greater Earth Spirit, the Earth, Wind,
  Lightning, Storm and Ice Elementals, Hemoghost, Pale Monarch and Wraith know spells in the old game and say "attack" only (question 6).
- **Summons that summon:** the Fire Elemental, Water Elemental, Black Dragon (Imp Retinue), Pale Monarch and Wraith know summon spells
  themselves. The old game allows it up to 100 fighters. Only the Dryad's draft says "calls no beasts".
- **Undead Thralls** also rise from Danse Macabre (every fallen enemy, at most 4 at a time) and Sepulcher Verdict (from the one it defeats).

---

## 8. A proposed record

How the engine writes things today [read]: one JSON file for each entry, its file name is its id, `$types` with the versions first; parts as lists of
subtypes with `$type` (`item.consumable`'s `effects` are `effect.applied` {effect, recipient, durationTurns, aftermath}); a masterwork's
or an artifact's effects without recipient; an artifact's description with places for its numbers (`{strength}`, Titanfall); a class
skill's `effects` (what stands) and `triggers` (what happens when). The nearest shape to a spell's power is `effect.skill-power` {base, primary,
primaryRatio, secondary, secondaryRatio}. Nothing has a description built from its effects.

**`spell`**, one file each in `engine/Assets/Data/data/spells/<id>.json`. The id stays the old one (`<name>-<element>-<kind>`): old saves, enemies'
`knownSpells` and the captured stock of the towns use it, and the new spells follow it (`shadow-clone-dark-support`; the drafts give no ids, these are
`spells.json`'s).

| Field | What | Spells |
|---|---|---|
| `name`, `element`, `tier`, `order` | as said | 556 |
| `kind` | damage, support, summon: the symbol on the circle, the filter, the sound and effect (per element and kind) | 556 |
| `target` | whom the caster picks: nobody, an enemy, an ally (with or without the caster), a fallen ally, an enemy or an ally | 556 |
| `actionPoints`, `mana`, `priceSilver` | whole numbers | 556 |
| `hpPercent` | the blood price, paid at the cast | 6 (Immolate's, at each turn, is an effect) |
| `power` | {base, primary, primaryRatio, secondary, secondaryRatio}, the shape of `effect.skill-power`; not set: no [X] | 452 + 2 |
| `effects` | the parts below, in the order they happen | 556 |
| `dragonbreath` | the word for the Dragonkin; a part says which is the weakening | 23 |
| `augments` | the list the spell offers; from the drafts, not worked out (13) | 549 |
| `description` | text with places: `{power}`, `{chance}`, `{turns}`, `{percent}` … | 556 |
| `casters` | enemy ids; not set: everybody | 6 |
| `inShops`, `inCatalogue` | both false for the seven | 556 |
| `seasons` | Wheel of the Year's four lists of parts | 1 |

**A part** has `$type`, `to` (recipient), `when` (a condition, not set: always), `chance` (not set: always), `turns`, and its own fields. An amount
is a number with `ofPower: true` where it is a percentage of [X]. Three sorts are enough for the kinds of section 6:

- `spell.damage` {percent, strikes, penetration, ignores, more: [{percent, when | per, most}], drain, manaGain, manaSteal, manaBurn}: one hit with what
  hangs on it (kinds of A, and the drains of E); `spell.heal` {percent, maxHpPercent, more, overflow}; `spell.barrier`; `spell.status` {status, stacks, sharePercent,
  maxHpPercent, incurable, evenImmune}, `spell.summon` {creature, count, mostActive, hitsGrow, extras}.
- `spell.lasting`: an `effect.applied` with `to`, `chance` and `when` around it: every kind that is only a number of a fighter (C, most of D, F).
- one subtype each for what is wholly new and happens once (dispel by the newest, steal, defeat, revive, turn meter, field).

`check` rules worth having: every status id exists; a chance is above 0 and at most 100; a part that isn't at once has turns; a [X] in the text or a part `ofPower` needs a
power; every place in the text is one the parts fill. Not "the augments fit the parts": the drafts' lists don't (13).

Fire Bolt:

```json
{
  "$types": { "spell": 1, "spell.power": 1, "spell.damage": 1, "spell.status": 1 },
  "name": "Fire Bolt",
  "element": "fire",
  "tier": 1,
  "kind": "damage",
  "target": "enemy",
  "actionPoints": 3,
  "mana": 12,
  "priceSilver": 650,
  "power": { "base": 6, "primary": "intelligence", "primaryRatio": 0.33, "secondary": "wisdom", "secondaryRatio": 0.1 },
  "effects": [
    { "$type": "spell.damage", "to": "target", "percent": 100 },
    { "$type": "spell.status", "to": "target", "status": "burning", "chance": 20, "turns": 2, "sharePercent": 15 }
  ],
  "augments": ["power", "penetration", "strength", "duration", "chance", "mana"],
  "description": "Hurl a bolt of fire at one enemy for {power} Fire damage, with a {chance} chance to set it Burning: it takes {share} of that again at the start of each of its next {turns} turns.",
  "order": 3130
}
```

Summon - Mana Golem, only what differs:

```json
  "effects": [
    { "$type": "spell.summon", "creature": "mana-golem-level-18", "count": 1, "mostActive": 1, "maxHpOfPower": 200, "hitsOfPower": 25, "hitsGrow": ["attack"],
      "hitStatus": { "status": "exposed", "chance": 40, "stacks": 1, "turns": 2 },
      "asItFalls": [{ "$type": "spell.mana", "to": "caster", "ofSummonsHpPercent": 10 }] }
  ],
  "augments": ["mana", "vitality", "might", "speed"]
```

Two class drafts for comparison: `Classes.md` 7–70 writes a class as a list by level with plain sentences; a skill's record (`class.skill`, 25 fields)
has costs, limits, `effects` and `triggers`. A spell has one moment (the cast), so it needs no triggers except for "as its target dies", "as the
barrier ends", "as the summon falls"; those fit as parts with a `when` of a moment.

---

## 9. The numbers checked [ran]

- **All 904 values by level agree** (452 spells, two levels each: the Level their tier is learned at, and 100). The caster of the drafts: every
  attribute 10 at Level 1, +1 a Level; of 5 points a Level half into the first attribute, a quarter each into Mind and the other of Intelligence and Wisdom;
  each attribute rounded half up. The first attribute is Intelligence, but **Wisdom** for Water, Wind, Holy, Nature, Death and for two Fire
  spells, Cauterize and Wings of the Phoenix (N02 doesn't say so).
  At Level 100: first 357, the two others 233, every other 109. Level 10: 42, 30, 19. 50: 182, 120, 59. 90: 322, 210, 99.
- **Rounding:** the drafts round to the nearest, and 28 values lie just half-way and are rounded to the even number (10.5 is written 10);
  rounding halves up would give one more than written for 14 of them [ran]. The old game shows a
  power rounded **down**: 458 of the 904 would be one less. `spells.json` holds the exact value beside the written one.
- **No real hero has these numbers.** AUG calls the caster "a Human", but the Human's own modifiers (Str +2, Vit +1, Mind −3, Dex −1, Int +1, Speed −1, Luck +1)
  aren't in them, except in "525 Mana" (AUG 142). With them 471 of the 904 change, by 6 at the most. A test must give its caster the attributes themselves.
- The "now" values beside them are rounded down in B03 to B12 and to the nearest in B01 and B02. Only for comparison.
- Every coefficient is its stated percentage of the reference: no disagreement. The tables at the head of each file agree with the rule
  lines in tier, AP, Mana, kind and numbers. The descriptions contradict no rule line; they leave some numbers out (10.3).
- SAMPLE's tables follow the same rule (Greater Heal there with an Intelligence-first caster, 246 at Level 100; in B08 308 with Wisdom first).

---

## 10. Contradictions and unclear lines in the drafts [read; the counts ran]

### 10.1 A number is missing

| Where | What isn't said | What fits |
|---|---|---|
| Summon - Greater Fire Spirit (B02 151), Summon - Fire Elemental (B02 231), Phoenix Ward (B02 267), Flame Blade (N02 53), Fireball (N02 76), Burning Ground (N02 100) | the share Burning takes each turn | 15 % of the hit, the usual; for a ward or a field 15 % of [X], as Burning Cloak |
| Summon - High Griffon (B10 284) | the turns of its Root | 2, as the other summons of Nature |
| Bloodbrand (B12 159) | the turns of its Bleeding | 3, as all others |
| Raise Dead (N11 106) | the turns of its thralls' Wither | 2, as Call of the Dead |
| Permafrost Torrent (B07 273) | the turns of its own Chill ("lasts 2 turns longer") | 2, and then 2 longer for every enemy's |
| Glyph of Exposure (N01 81) | how long each Exposed lasts | 2; or until the glyph ends |
| Frozen Tomb (N07 142) | the turns of the Chill a boss gets instead | 2 |
| Summon - Greater Fire Spirit (B02 151) | its level and HP. Today it is the same Level 8 Fire Spirit as Tier 2's, with HP +50 % and damage +25 % | question 5 |
| Danse Macabre (N11 146), Sepulcher Verdict (B11 270) | whether their thralls' hits Wither, as Call of the Dead's; how many of Sepulcher's may stand | as Call of the Dead's (30 %, 2 turns); at most 1 |

### 10.2 Two readings

| Where | The question |
|---|---|
| Hemorrhage Halo (B12 283) | "bleeds twice as fast": every toll left doubled, or the same total in half the turns. The first: Arterial Ruin (B12 340) and Bloodbath (N12 149) say "twice as fast (6% of its maximum HP a turn) for 3 turns" |
| Hemalock (B12 247) | "Bleed for 3 turns; its Bleeding lasts 2 turns longer": 5 turns together, or 3 and only an older Bleeding 2 longer. The description says the same |
| Everfrost Spike (B07 308), Frozen Tomb (N07 142) | longer than ES's "Frozen always 1 turn" (ES 22, 32). Taken as the two exceptions; Effect duration doesn't touch them |
| Prismatic Bolt (N01 120) | whether the element is picked before Exposed and others count, and what happens with equal resistances (Basic first?) |
| Zephyr Execution (B05 261) | 2 AP back "at once": beyond the turn's maximum? The class kind (`gambit-miss-refund-ap`) stops at it. The spell costs 3 AP, so 2 back never pass it |
| Spellward Dome (N01 128), Arcane Intercept (B01 172) | does an all-enemies spell "target" each ally (then it ends every ward at once)? By "that targets each ally": yes |
| Aerial Riposte (B05 270) | every attack that misses is answered, or one a turn as `riposte` |
| Ice Block (N07 74), Cryostasis (N07 103) | "no damage" also from Burning and Bleeding at the turn's start? By the words: yes. Ice Block: debuffs don't count down |
| Bear's Form (N10 85) | the worn weapon still strikes? Nothing says claws. "You can end it early as a free action": the only spell with an action of its own |
| Fields: Hallowed Ground (B08 192), Thorn Dominion (B10 257), Burning Ground (N02 100), Static Field (N06 107), Frozen Ground (N07 96), Endless Night (N09 128), Blood Moon (N12 132) | may several lie at once, of both sides? A second cast of the same one? They look independent of each other; each its own turns |
| "newest" buff or debuff: Spellbreaker Lance (B01 225), Arcane Sundering (B01 286), Verdict of Light (B08 290), Oblivion Needle (B09 261), Umbral Hook (B09 129), Dispel Magic (N01 74), Lesser Restoration (B08 89) | the engine's `Dispel` ends the **oldest** (a class's), `Cure` a random one. Both must stay for classes and potions. "Newest" needs the order of laying: `Fighter.Effects` keeps it |
| the same spells and Fracture the Law (B01 331), Sovereign's Nightlance (B09 332) | is Blessed a buff they end or steal? GM5-65 leaves element statuses alone for Dispel and Contagion; the drafts don't say. The other way round ES 37 is clear: what removes debuffs removes statuses |
| Bosses | "a boss resists half the time" (Turn to Stone, Dark Slumber, Dread Gaze, Frozen Tomb) against "bosses can't" (Dominate, all defeats). The first is a second draw. Only Puppet Strings and Dominate name "unique enemies" too. Puppet Strings says "resist" in its rule line and its description, not "can't": never, or half the time? GM7-20 |
| Dread Gaze (N09 59) | "it may still move, defend or use items": nobody moves in a battle |
| Lightning Rod (N06 122) | does an all-enemies Lightning spell strike the rod once, or once for each ally? |
| Control Weather (B05 279) | the rule line (five weathers, "kept as it is") is overruled by the note under it (B05 286–292: the 23 of port task 15). Only AP and Mana stand |

### 10.3 Words against numbers

- Descriptions say "half again", "a quarter", "twice", "a fifth", "an even chance" where Augmentation changes the number, and leave out the share of a
  burn, some turns and "up to". They can't be used as they stand once a spell is augmented (question 7).
- "Deflect Missiles": its old text says "hit chance" (`objects/spells.json` 1846), its new one "30% less chance to hit"; the rule is Accuracy.
  By GM6-64 the text says Accuracy.
- Sanguine Aura: "attacks" in the description, "weapon attacks" in the rule. Shadow Clone: "half your strength", the rule "half your stats".
  Sudden Heart Attack: "[X] in 1000", where [X] is a tenth of Luck and no power.
- AUG 88 prices Fire Bolt 600; the spell, the sample and the old game 650.
- Phoenix Mantle, Icebound Aegis, Frozen Sanctuary, Crystal Bulwark, Frozen Mercy, Grounding, Winter's Embrace, Grave Aegis and Night Mantle
  cut "Fire damage" and the like, not "damage from Fire spells". The engine's kind cuts spell damage only.
- **Names used twice:** Dawn Shelter (T8) and Dawn's Shelter (T5) (SP43 keeps both), Mountain Shelter and the Peakwarden's skill Mountain's Shelter (SP38), Electrocute (spell and
  reaction, SP40). Not decided: **Gale Step, Tailwind, Static Charge and Open Veins** are also class features or skills
  (`Class-Rework-Features.md` 1213, 1211, 3761, 3177), **Avalanche** a masterwork, and **Blood Moon** one of the 23 weathers: both
  can be in one battle, one in the header and one as a field. A log line must say which.
- 28 spells borrow another element's status (ES 76–105); the drafts' count is right. [ran]

---

## 11. Later decisions that changed a number or a meaning [read]

| Decision | What it changes in the drafts |
|---|---|
| GM5-156 | Shocked and Topple take **2 AP** (ES 21 and 49 say so now). Static Cage 2 on each of two turns. Not changed: the eight spells of section 12 |
| GM5-157 | Steam deals the Burning's remaining turns at once (ES 48) |
| GM5-158 | Mana Storm: every spell +30 %, 5 % of all spells fail. Whether a helpful spell can fail is GM7's (COMBAT 1018–1036; question 8) |
| GM5-170 | Blizzard's Speed and Dexterity −5 %; Torrential Rain is looked at again with GM7's real spells |
| GM5-171, GM5-172 | Electrocute (the strongest reaction now), Devour, Exsanguinate, Blood Harvest and Flash Freeze are played again with real spells |
| GM5-16 | "for N turns" = N whole turns of the bearer |
| GM5-29 | resistance doesn't keep a helpful status off (Blessed) |
| GM5-31, GM5-33 to GM5-36, GM5-44 | the strongest Effect strength counts for all stacks; Shocked waits through a lost turn; Frozen's respite "Thawed"; Resonance counts every status |
| GM5-37 to GM5-43 | Purify once a hit; Devour counts the stacks, then ends them; Electrocute shocks all struck; Overgrowth without a Root of the spell's lasts 1 turn; Exsanguinate heals nobody; reactions happen on a hit that kills; Water and Holy end statuses before they heal |
| GM5-63 | an enemy healed by its own side gets a fifth (enemies' heals, and enemies' Blessed) |
| GM5-65 | Dispel and Contagion leave element statuses alone (10.2) |
| GM5-78 | whoever knows a spell counts Mana when choosing |
| GM5-113, GM5-119 | the sounds of the reactions, of healing, summoning and rising are heard from GM7 |
| GM5-153, GM5-155, GM5-177 | a called-up weather outlasts its caster; the log tells its end; the header says how long. For the drafts: Control Weather's 15 turns. **Open: GM5-192**, whose turns count then |
| GM6-64 | texts say "Accuracy" |
| WX4, WX6, WX10, WX12, WX15 (PLAN 3087–3145) | Control Weather: all 23 weathers, 15 turns over the natural weather, also on the map for a few game hours, over Stormwake's rain too; its description rewritten |
| SP61 | fourteen more borrowed statuses, in the batches already |
| SP46 | bosses are never defeated outright, all seven spells and the two "below N %" |

Not touched by anything later: every Mana cost, price, power and AP cost of the drafts.

---

## 12. The spells that take 1 AP (COMBAT 2477, "For GM7")

An attack costs 2 of a turn's 5 AP, so a fighter with weapons strikes twice with 4 as with 5: 1 AP less takes nothing from it (GM5-156 measured it for Shocked and
Topple, and made both 2). Eight spells take 1 AP at the target's next turn:

| Spell | Tier, AP, Mana | Who | Chance |
|---|---|---|---|
| Undertow Spear (B03 226) | 5, 3, 71 | the target if Soaked | always |
| Avalanche (B04 237) | 5, 3, 77 | each enemy | 25 % |
| Seismic Cathedral (B04 318) | 9, 3, 240 | each enemy | always |
| Drowning Depths (N03 139) | 8, 3, 180 | each Soaked enemy | always |
| Mudslide (N04 88) | 4, 3, 50 | each enemy | 30 %, a Soaked one always |
| Earthquake (N04 120) | 6, 4, 120 | each enemy | 50 % |
| Spore Cloud (N10 77) | 3, 3, 35 | each enemy | 30 % |
| Stampede (N10 116) | 5, 4, 90 | each enemy | 40 % |

Their power was lowered for it ("less the AP loss"). Static Cage Shocks twice and is 2 AP each already. The same question is asked of Tripwire and Paralytic
Toxin (GM5-193, open) and holds for the class skill Chokehold. Wheel of the Year's Hoarfrost takes 1 AP too, but is one of the unchanged seven. In the engine: `Root`, of several
the largest counts, and what Shocked takes comes on top.

---

## 13. The attributes the drafts offer [ran]

Mana cost 548, Power 420, Effect duration 391, Resistance penetration 355, Effect strength 237, Effect chance 195, Summon Vitality, Might and Speed 32 each (all
32 summons, with Mana cost and nothing else). The lists are written by hand and uneven:

- **Effect strength on a status:** offered or not though the status is there: Burning 31 / 1, Blessed 11 / 1, Hexed 14 / 6, Cracked 11 / 13, Chilled
  12 / 24, Off-Balance 7 / 17, Withered 6 / 17, Bleeding 6 / 23, Rooted 4 / 15, Exposed 4 / 13, Shocked 4 / 20, Soaked 3 / 19. ES 33 says it "raises a status's numbers".
  So a spell without it can't raise them. Read as meant: most offer it only where the status is certain.
- **Effect chance** isn't offered by Tempest Veil, Forecast, Umbral Veil, Taunting Stone and Ice Mirror: their chance is an amount, for Effect strength
  (Ice Mirror has neither). Dark Slumber offers it and has no chance but a boss's.
- **Resistance penetration** isn't offered by Prismatic Bolt, nor by Prism Aegis's burst, Burning Cloak, Phoenix Ward, Rock Body, Aerial Riposte, Static Veil, Hallowed
  Ground, Shroud of Silence and Crimson Shroud, but by 16 of the same sort (other charges, Burning Ground, Static Field).
- Mudslide Soaks for 2 turns and offers no Effect duration; Water Prison's −50 % no Effect strength; Soul Bargain no Mana cost, as it has none.

A check "the augments fit the effects" would refuse these: it needs the drafts' lists as the truth, with this list of exceptions.

---

## 14. The two classes that belong to it [read]

`Classes.md` (approved, SP69): the **Spellweaver** (7 levels: Spellweaving at 2: augments and resets its own spells anywhere for 20 % less, weaves; Weave in Battle
at 7: once a battle, 1 AP, the next spell takes any element) and the **Ritual Caster** (5 levels: any spell waits 1, 2 or 3 turns for 30, 60 or 90 % less Mana and 10 %
power a turn waited; one at a time; it goes off at the start of the turn at no AP; if the target has fallen, at another random one; a stun breaks it; Grand Rite). Built in
GM8. For GM7: a cast needs an element of its own for that one cast, a Mana cost lowered by a percentage, and a cast that starts without paying.

---

## 15. What a test can hold

- For all 549: name, element, tier, kind, AP, Mana, price, percentage of the reference, augments, against a table made from the drafts. The
  drafts' folder is in the repo, so a test can read the rule lines itself.
- 904 values by level: the exact value, or the drafts' caster and rounding (9).
- Each status id, chance and turns (318 records); each kind's list above.
- The seven unchanged: the old game's records field by field, and their effects in the headless client.
- Descriptions: that every number of the record is in the text.
- Not checkable against the old game: everything in 6 marked "no".

## 16. Questions for the user

What neither a draft nor a decision nor the old game settles, as this survey sees it.


1. **The eight spells that take 1 AP** (12): 2 AP all, as Shocked and Topple (recommended) · as they are · 2 AP, with half the chance.
2. **A power's value on the sheet** (9): rounded to the nearest, as every table the user approved (recommended) · rounded down, as the old game.
3. **The missing numbers** (10.1): as in the third column (recommended) · each one asked.
4. **Effects that say "newest", and Blessed** (10.2): the newest buff, Blessed left alone as GM5-65 (recommended) · Blessed counts as a buff.
5. **The Greater Fire Spirit** (T3): a creature of its own, a Fire Spirit of about Level 13, as the Greater Water Spirit is (recommended) · the same Level 8 spirit as Tier 2's, growing with [X] alone · the
   same with the old +50 % HP and +25 % damage.
   And the other eight's old bonuses (7, last column; the Water Elemental's +25 % HP too, which its draft doesn't mention): they fall away, the growth takes their place: settled by SAMPLE's Stone Giant (1,745 HP today, 1,518 + 2 × [X] reworked; SP31).
6. **Do a summon's spells grow too** (7) where the draft says "every attack"? Yes, each hit and spell of every summon (recommended) · as written: only its weapon.
7. **Numbers in the descriptions** (10.3): always digits, so an augmented spell reads right (recommended) · words while unaugmented, digits after.
8. **Can a helpful spell fail in a Mana Storm?** No, only one meant to harm (recommended) · every spell, 1 in 20.
9. **Which attributes a spell offers** (13): as each spell's own list, with the clear slips mended: Mudslide's duration, Dark Slumber's chance (recommended) · everything its effects allow.

---

## Appendix: the 549 spells

\* = new. "o:" offensive, "d:" defensive. Power: base + first attribute + second. "At its Level / at 100": the drafts' values (9). "Kinds" = section
6's names, statuses with their chance (none: always); the plain hit isn't named. Source: file and line of the spell's heading.

### Basic (47)

| T | Spell | On | AP | Mana | Silver | Power | At its Level / at 100 | Kinds beside the damage | Source |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Spell Bolt | o: one target | 3 | 10 | 600 | 6 + Int × 0.33 + Wis × 0.1 | 10 / 147 | Exposed 15 % | B01:66 |
| 1 | Magic Shield | d: yourself | 3 | 12 | 700 | 5 + Mind × 0.32 + Wis × 0.09 | 9 / 101 | barrier | B01:75 |
| 1 | Reinforce | d: yourself or an ally | 3 | 12 | 600 | – | – | stat-percent | B01:84 |
| 1 | Overcharge Cannon | o: one target | 5 | 17 | 900 | 10 + Int × 0.56 + Wis × 0.16 | 17 / 247 | – | B01:92 |
| 1 | Mana Needle | o: one target | 3 | 11 | 680 | 5 + Int × 0.32 + Wis × 0.09 | 9 / 140 | mana-gain | B01:101 |
| 1 | Mana Dart * | o: one target | 2 | 8 | 700 | 4 + Int × 0.23 + Wis × 0.07 | 7 / 102 | Exposed 20 % | N01:51 |
| 1 | Mana Focus * | d: yourself | 2 | 6 | 700 | – | – | next-spell | N01:59 |
| 2 | Power Shot | o: one target | 3 | 20 | 1350 | 8 + Int × 0.49 + Wis × 0.14 | 33 / 216 | next-spell | B01:110 |
| 2 | Manastrike | o: yourself (your next weapon attack) | 2 | 15 | 1375 | 6 + Int × 0.35 + Str × 0.1 | 23 / 142 | Exposed 50 %, weapon-charge (no hit of its own) | B01:119 |
| 2 | Elemental Screen | d: yourself or an ally | 3 | 20 | 1300 | – | – | spell-damage-taken | B01:128 |
| 2 | Mana Fracture | o: one target | 3 | 22 | 1450 | 8 + Int × 0.49 + Wis × 0.14 | 33 / 216 | mana-burn | B01:136 |
| 2 | Mana Scatter * | o: all enemies | 3 | 22 | 1450 | 6 + Int × 0.38 + Wis × 0.11 | 25 / 167 | Exposed 20 % | N01:66 |
| 2 | Dispel Magic * | an enemy or an ally | 2 | 16 | 1450 | – | – | end-buffs, end-debuffs | N01:74 |
| 3 | Arcane Lance | o: one target | 3 | 34 | 3100 | 12 + Int × 0.73 + Wis × 0.21 | 79 / 322 | Exposed 30 %, resistance-lower | B01:145 |
| 3 | Mana Ward | d: yourself or an ally | 3 | 36 | 3200 | 12 + Mind × 0.69 + Wis × 0.2 | 59 / 219 | barrier | B01:154 |
| 3 | Arcane Infusion | o: yourself (your next two weapon attacks) | 3 | 35 | 3150 | 8 + Int × 0.46 + Str × 0.13 | 47 / 186 | Exposed 50 %, weapon-charge | B01:163 |
| 3 | Arcane Intercept | d: yourself or an ally | 2 | 25 | 3250 | – | – | next-enemy-spell | B01:172 |
| 3 | Glyph of Exposure * | o: one target | 3 | 34 | 3300 | 8 + Int × 0.46 + Wis × 0.13 | 50 / 203 | Exposed | N01:81 |
| 3 | Mana Transfer * | d: an ally (not yourself) | 3 | 10 | 3300 | 8 + Mind × 0.46 + Wis × 0.13 | 39 / 145 | mana-give | N01:89 |
| 4 | Arcane Barrage | o: random enemies | 3 | 48 | 5500 | 4 + Int × 0.21 + Wis × 0.06 | 32 / 93 | Exposed 20 % | B01:180 |
| 4 | Grand Mana Ward | d: all allies | 3 | 50 | 5600 | 10 + Mind × 0.61 + Wis × 0.18 | 69 / 194 | barrier | B01:189 |
| 4 | Aether Rupture | o: one target | 3 | 52 | 5900 | 13 + Int × 0.75 + Wis × 0.22 | 114 / 332 | Exposed | B01:198 |
| 4 | Arcane Shrapnel | o: all enemies | 3 | 52 | 6140 | 10 + Int × 0.61 + Wis × 0.18 | 92 / 270 | Exposed 15 %, mana-gain | B01:207 |
| 4 | Summon - Mana Golem * | summon | 3 | 56 | 6000 | 16 + Int × 0.94 + Mind × 0.27 | 142 / 414 | summon, Exposed 40 %, summon-grows, when-summon-falls | N01:97 |
| 4 | Arcane Missiles * | o: one target | 3 | 50 | 6000 | 5 + Int × 0.31 + Wis × 0.09 | 46 / 137 | Exposed 25 % | N01:105 |
| 5 | Aether Cascade | o: all enemies | 3 | 74 | 8400 | 15 + Int × 0.85 + Wis × 0.24 | 163 / 374 | mana-burn | B01:216 |
| 5 | Spellbreaker Lance | o: one target | 3 | 74 | 8600 | 19 + Int × 1.1 + Wis × 0.32 | 212 / 486 | end-buffs, damage-more | B01:225 |
| 5 | Mana Bastion | d: all allies | 3 | 72 | 8500 | – | – | spell-damage-taken, weapon-damage-taken | B01:234 |
| 5 | Dragonbreath - Aether Storm | o: all enemies (Dragonbreath) | 3 | 75 | 8600 | 15 + Int × 0.85 + Wis × 0.24 | 163 / 374 | stat-percent, Exposed 25 % | B01:242 |
| 5 | Aether Nova | o: all enemies | 3 | 76 | 8880 | 14 + Int × 0.79 + Wis × 0.23 | 153 / 350 | Exposed | B01:251 |
| 5 | Arcane Empowerment * | d: all allies | 3 | 75 | 8800 | – | – | spell-power | N01:113 |
| 5 | Prismatic Bolt * | o: one target | 3 | 75 | 8800 | 19 + Int × 1.1 + Wis × 0.32 | 212 / 486 | element-least-resisted, Of-its-element 30 % | N01:120 |
| 6 | Arcane Cataclysm | o: all enemies | 3 | 96 | 11200 | 15 + Int × 0.88 + Wis × 0.25 | 205 / 387 | damage-later | B01:260 |
| 6 | Aether Severance | o: one target | 3 | 104 | 11700 | 21 + Int × 1.25 + Wis × 0.36 | 292 / 551 | no-spells | B01:269 |
| 6 | Arcane Reversal | d: yourself | 3 | 100 | 11500 | – | – | next-enemy-spell-reflected | B01:278 |
| 6 | Spellward Dome * | d: all allies | 3 | 100 | 11700 | – | – | next-enemy-spell | N01:128 |
| 7 | Arcane Sundering | o: all enemies | 3 | 134 | 17000 | 20 + Int × 1.18 + Wis × 0.34 | 325 / 520 | end-buffs | B01:286 |
| 7 | Aether Verdict | o: one target | 3 | 146 | 18000 | 26 + Int × 1.55 + Wis × 0.44 | 425 / 682 | reaction-changed | B01:295 |
| 7 | Prism Aegis | d: yourself or an ally | 3 | 140 | 17500 | 31 + Mind × 1.82 + Wis × 0.52 | 366 / 576 | barrier, while-barrier, barrier-ends-burst | B01:304 |
| 7 | Arcane Overload * | o: one target | 5 | 196 | 17500 | 50 + Int × 2.91 + Wis × 0.83 | 800 / 1282 | Exposed 50 % | N01:135 |
| 8 | Null Star | o: all enemies | 3 | 170 | 23000 | 16 + Int × 0.95 + Wis × 0.27 | 300 / 418 | damage-later, Exposed | B01:313 |
| 8 | Absolute Aether | o: one target | 3 | 190 | 25000 | 34 + Int × 1.99 + Wis × 0.57 | 630 / 877 | resistance-ignored, barriers-ignored | B01:322 |
| 8 | Recursion * | d: yourself | 2 | 126 | 25000 | – | – | next-spell | N01:143 |
| 9 | Fracture the Law | o: all enemies | 3 | 240 | 33000 | 27 + Int × 1.57 + Wis × 0.45 | 562 / 692 | Exposed, end-buffs | B01:331 |
| 9 | Axiom Lance | o: one target | 3 | 260 | 37000 | 45 + Int × 2.62 + Wis × 0.75 | 938 / 1155 | defeat-below | B01:340 |
| 9 | Grand Resonance * | o: all enemies | 3 | 250 | 35000 | 25 + Int × 1.44 + Wis × 0.41 | 515 / 635 | reaction-changed | N01:150 |
| 10 | Axiom Unbound | o: all enemies | 3 | 350 | 65000 | 48 + Int × 2.81 + Wis × 0.8 | 1121 / 1238 | Exposed, stat-percent | B01:349 |

### Fire (45)

| T | Spell | On | AP | Mana | Silver | Power | At its Level / at 100 | Kinds beside the damage | Source |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Fire Bolt | o: one target | 3 | 12 | 650 | 6 + Int × 0.33 + Wis × 0.1 | 10 / 147 | Burning 20 % | B02:70 |
| 1 | Minor Firewall | o: all enemies | 3 | 16 | 750 | 4 + Int × 0.21 + Wis × 0.06 | 7 / 93 | Burning 80 % | B02:79 |
| 1 | Dragonbreath - Minor Ignition | o: one target (Dragonbreath) | 3 | 14 | 750 | 5 + Int × 0.3 + Wis × 0.09 | 9 / 133 | stat-percent, Burning 20 % | B02:88 |
| 1 | Ember Brand | o: one target | 3 | 14 | 740 | 5 + Int × 0.3 + Wis × 0.09 | 9 / 133 | Burning 50 % | B02:97 |
| 1 | Cinder Flick * | o: one target | 2 | 8 | 700 | 4 + Int × 0.23 + Wis × 0.07 | 7 / 102 | Burning 30 % | N02:45 |
| 1 | Flame Blade * | o: yourself or an ally | 3 | 12 | 700 | 2 + Int × 0.1 + Str × 0.03 | 3 / 41 | Burning 20 %, weapon-charge | N02:53 |
| 2 | Fire Whip | o: one target | 2 | 15 | 1500 | 6 + Int × 0.35 + Wis × 0.1 | 24 / 154 | Burning 25 % | B02:106 |
| 2 | Summon - Fire Spirit | summon | 3 | 25 | 1600 | 9 + Int × 0.54 + Wis × 0.16 | 36 / 239 | summon, Burning 30 %, summon-grows | B02:115 |
| 2 | Burning Cloak | d: yourself | 3 | 20 | 1400 | 4 + Int × 0.27 + Wis × 0.08 | 18 / 119 | Burning 50 %, retaliation | B02:124 |
| 2 | Ashfall | o: all enemies | 3 | 26 | 1510 | 6 + Int × 0.38 + Wis × 0.11 | 25 / 167 | Off-Balance 40 % | B02:133 |
| 2 | Searing Ray * | o: one target | 3 | 22 | 1450 | 8 + Int × 0.46 + Wis × 0.14 | 32 / 205 | status-renewed, Burning 30 % | N02:61 |
| 2 | Smoke Screen * | d: all allies | 3 | 20 | 1450 | – | – | stat-percent | N02:69 |
| 3 | Dragonbreath - Cinderstorm | o: all enemies (Dragonbreath) | 3 | 38 | 3500 | 8 + Int × 0.5 + Wis × 0.14 | 54 / 219 | stat-percent, Burning 25 % | B02:142 |
| 3 | Summon - Greater Fire Spirit | summon | 3 | 40 | 3900 | 13 + Int × 0.77 + Wis × 0.22 | 84 / 339 | summon, Burning 50 %, summon-grows, when-summon-falls | B02:151 |
| 3 | Phoenix Mantle | d: yourself or an ally | 3 | 27 | 3000 | – | – | spell-damage-taken, status-ward, end-statuses | B02:160 |
| 3 | Flame Spiral | o: all enemies | 3 | 37 | 3380 | 8 + Int × 0.5 + Wis × 0.14 | 54 / 219 | damage-again | B02:168 |
| 3 | Fireball * | o: one target and the others | 3 | 36 | 3300 | 10 + Int × 0.58 + Wis × 0.17 | 64 / 257 | Burning 30 %, splash | N02:76 |
| 3 | Cauterize * | d: yourself or an ally | 3 | 34 | 3300 | 10 + Wis × 0.62 + Int × 0.18 | 67 / 273 | heal, end-statuses, status-ward | N02:84 |
| 4 | Inferno Orb | o: one target | 3 | 52 | 5900 | 14 + Int × 0.8 + Wis × 0.23 | 121 / 353 | Burning 30 %, splash | B02:177 |
| 4 | Hellfire Wave | o: all enemies | 3 | 55 | 6000 | 10 + Int × 0.56 + Wis × 0.16 | 85 / 247 | Burning 40 %, Hexed 30 % | B02:186 |
| 4 | Flame Rebirth | d: yourself or an ally | 3 | 43 | 5500 | 19 + Wis × 1.13 + Int × 0.32 | 140 / 397 | rise-again | B02:195 |
| 4 | Ember Lance | o: one target | 3 | 50 | 6000 | 14 + Int × 0.85 + Wis × 0.24 | 127 / 373 | damage-more | B02:204 |
| 4 | Combustion * | o: one target | 3 | 50 | 6000 | 11 + Int × 0.66 + Wis × 0.19 | 99 / 291 | status-spent | N02:92 |
| 4 | Burning Ground * | o: the whole field | 3 | 50 | 6000 | 4 + Int × 0.23 + Wis × 0.07 | 35 / 102 | Burning 30 %, field | N02:100 |
| 5 | Dragonbreath - Starfire | o: all enemies (Dragonbreath) | 3 | 79 | 9400 | 14 + Int × 0.79 + Wis × 0.23 | 153 / 350 | stat-percent, Burning 25 % | B02:213 |
| 5 | Solar Lance | o: one target | 3 | 76 | 8800 | 20 + Int × 1.16 + Wis × 0.33 | 223 / 511 | Burning 50 %, resistance-lower | B02:222 |
| 5 | Summon - Fire Elemental | summon | 3 | 82 | 9800 | 21 + Int × 1.22 + Wis × 0.35 | 235 / 538 | summon, Burning 40 %, summon-grows, while-summon-stands | B02:231 |
| 5 | Burning Horizon | o: all enemies | 3 | 78 | 9040 | 14 + Int × 0.79 + Wis × 0.23 | 153 / 350 | damage-more, Burning 50 % | B02:240 |
| 5 | Immolate * | o: yourself | 2 | 50 | 8800 | – | – | spell-power, hp-price | N02:108 |
| 5 | Inferno Strike * | o: one target and the others | 4 | 90 | 8800 | 27 + Int × 1.59 + Wis × 0.45 | 305 / 699 | Burning 40 %, splash | N02:115 |
| 6 | Dragonbreath - Crown of Embers | o: all enemies (Dragonbreath) | 3 | 96 | 12300 | 16 + Int × 0.96 + Wis × 0.27 | 223 / 422 | stat-percent, Burning 30 % | B02:249 |
| 6 | Phoenix Spear | o: one target | 3 | 104 | 11800 | 24 + Int × 1.4 + Wis × 0.4 | 327 / 617 | mana-refund | B02:258 |
| 6 | Phoenix Ward | d: all allies | 3 | 100 | 11600 | 10 + Int × 0.59 + Wis × 0.17 | 138 / 260 | Burning 30 %, retaliation | B02:267 |
| 6 | Wings of the Phoenix * | d: all allies | 3 | 100 | 11700 | 15 + Wis × 0.88 + Int × 0.25 | 205 / 387 | rise-again | N02:123 |
| 7 | Cinder Flood | o: all enemies | 3 | 134 | 17000 | 19 + Int × 1.09 + Wis × 0.31 | 300 / 480 | Burning 70 % | B02:276 |
| 7 | Sunforge Lance | o: one target | 3 | 146 | 18000 | 26 + Int × 1.55 + Wis × 0.44 | 425 / 682 | stat-percent | B02:285 |
| 7 | Phoenix Renewal | d: yourself or an ally, fallen or not | 3 | 140 | 17500 | 31 + Wis × 1.82 + Int × 0.52 | 404 / 641 | revive, heal, end-debuffs | B02:294 |
| 7 | Hellfire Pillar * | o: one target | 2 | 98 | 17500 | 20 + Int × 1.18 + Wis × 0.34 | 325 / 520 | Burning | N02:131 |
| 8 | Dragonbreath - Worldfire | o: all enemies (Dragonbreath) | 3 | 170 | 23000 | 23 + Int × 1.37 + Wis × 0.39 | 433 / 603 | stat-percent, Burning 35 % | B02:303 |
| 8 | Starfire Spear | o: one target | 3 | 190 | 25000 | 36 + Int × 2.1 + Wis × 0.6 | 664 / 926 | splash | B02:312 |
| 8 | Starburst * | o: all enemies | 5 | 252 | 25000 | 43 + Int × 2.52 + Wis × 0.72 | 797 / 1110 | Burning | N02:139 |
| 9 | Ashfall Crown | o: all enemies | 3 | 240 | 33000 | 27 + Int × 1.57 + Wis × 0.45 | 562 / 692 | Burning | B02:321 |
| 9 | Solar Pike | o: one target | 3 | 260 | 37000 | 36 + Int × 2.1 + Wis × 0.6 | 752 / 926 | Burning | B02:330 |
| 9 | Sunfire Brand * | o: one target | 3 | 250 | 35000 | 38 + Int × 2.23 + Wis × 0.64 | 798 / 983 | Burning, damage-shared | N02:147 |
| 10 | The First Flame | o: all enemies | 3 | 350 | 65000 | 45 + Int × 2.61 + Wis × 0.75 | 1043 / 1152 | Burning, stat-percent | B02:339 |

### Water (46)

| T | Spell | On | AP | Mana | Silver | Power | At its Level / at 100 | Kinds beside the damage | Source |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Water Bolt | o: one target | 3 | 11 | 600 | 6 + Wis × 0.33 + Int × 0.1 | 10 / 147 | Soaked 20 % | B03:67 |
| 1 | Mending Spring | d: yourself or an ally | 3 | 10 | 650 | 6 + Wis × 0.35 + Int × 0.1 | 10 / 154 | heal, overflow-heal | B03:76 |
| 1 | Summon - Water Spirit | summon | 3 | 17 | 850 | 6 + Wis × 0.35 + Int × 0.1 | 10 / 154 | summon, Soaked 30 %, summon-grows | B03:85 |
| 1 | Tide Ward | d: yourself or an ally | 3 | 12 | 670 | – | – | end-debuffs, debuff-ward | B03:94 |
| 1 | Splash * | o: one target | 2 | 8 | 700 | 4 + Wis × 0.23 + Int × 0.07 | 7 / 102 | Soaked 30 % | N03:45 |
| 1 | Healing Mist * | d: all allies | 3 | 14 | 700 | 3 + Wis × 0.16 + Int × 0.05 | 5 / 72 | heal | N03:53 |
| 2 | Seablade | o: one target | 2 | 17 | 1450 | 6 + Wis × 0.35 + Int × 0.1 | 24 / 154 | Soaked 30 % | B03:102 |
| 2 | Soothing Rain | defensive and o: the whole field | 3 | 25 | 1500 | – | – | Soaked 40 %, end-statuses, end-debuffs | B03:111 |
| 2 | Lesser Cascade | o: one target | 3 | 20 | 1400 | 8 + Wis × 0.46 + Int × 0.14 | 32 / 205 | Soaked 25 %, damage-more, cost-more | B03:119 |
| 2 | Rainveil | d: all allies | 3 | 24 | 1420 | – | – | stat-percent | B03:128 |
| 2 | Bubble Shield * | d: yourself or an ally | 3 | 22 | 1450 | 8 + Wis × 0.46 + Int × 0.14 | 32 / 205 | barrier, while-barrier | N03:61 |
| 2 | Riptide * | o: one target | 3 | 22 | 1450 | 7 + Wis × 0.41 + Int × 0.12 | 28 / 181 | Off-Balance 30 %, Soaked | N03:69 |
| 3 | Tidal Spear | o: one target | 3 | 34 | 3150 | 12 + Wis × 0.69 + Int × 0.2 | 76 / 305 | Soaked 50 % | B03:136 |
| 3 | Mending Current | d: yourself or an ally | 3 | 36 | 3400 | 11 + Wis × 0.65 + Int × 0.19 | 71 / 287 | heal | B03:145 |
| 3 | Mana Spring | d: an ally (not yourself) | 3 | 34 | 3250 | 6 + Wis × 0.39 + Int × 0.11 | 42 / 171 | mana-restore | B03:154 |
| 3 | Surging Cure | d: yourself or an ally | 3 | 36 | 3290 | 11 + Wis × 0.65 + Int × 0.19 | 71 / 287 | heal, heal-more | B03:163 |
| 3 | Purifying Spring * | d: all allies | 3 | 35 | 3300 | 4 + Wis × 0.23 + Int × 0.07 | 25 / 102 | end-debuffs, heal | N03:77 |
| 3 | Tidal Lash * | o: one target and every Soaked enemy | 3 | 35 | 3300 | 10 + Wis × 0.62 + Int × 0.18 | 67 / 273 | splash | N03:85 |
| 4 | Summon - Greater Water Spirit | summon | 3 | 55 | 6500 | 16 + Wis × 0.94 + Int × 0.27 | 142 / 414 | summon, Soaked 40 %, summon-grows, when-summon-falls | B03:172 |
| 4 | Deluge | o: all enemies | 3 | 50 | 5800 | 10 + Wis × 0.61 + Int × 0.18 | 92 / 270 | Soaked 60 % | B03:181 |
| 4 | Restoration Tide | d: yourself or an ally | 3 | 45 | 5900 | 14 + Wis × 0.8 + Int × 0.23 | 121 / 353 | heal, end-debuffs | B03:190 |
| 4 | Pressure Wave | o: all enemies | 3 | 52 | 6140 | 11 + Wis × 0.66 + Int × 0.19 | 99 / 291 | damage-more | B03:199 |
| 4 | Mana Tide * | d: all allies but you | 3 | 50 | 6000 | – | – | mana-restore | N03:93 |
| 4 | Swirling Eddy * | o: all enemies | 3 | 50 | 6000 | 10 + Wis × 0.56 + Int × 0.16 | 85 / 247 | Soaked, no-flee | N03:100 |
| 5 | Abyssal Torrent | o: all enemies | 3 | 76 | 8700 | 13 + Wis × 0.73 + Int × 0.21 | 141 / 323 | Soaked | B03:208 |
| 5 | Life Current | d: yourself or an ally | 3 | 74 | 8700 | 18 + Wis × 1.04 + Int × 0.3 | 200 / 459 | heal, end-debuffs-over-turns | B03:217 |
| 5 | Undertow Spear | o: one target | 3 | 71 | 8400 | 19 + Wis × 1.1 + Int × 0.32 | 212 / 486 | lose-ap | B03:226 |
| 5 | Dragonbreath - Drowning Torrent | o: all enemies (Dragonbreath) | 3 | 76 | 8700 | 14 + Wis × 0.79 + Int × 0.23 | 153 / 350 | stat-percent, Soaked 25 % | B03:235 |
| 5 | Tidal Sanctuary | d: yourself or an ally | 3 | 76 | 8830 | 17 + Wis × 0.98 + Int × 0.28 | 188 / 432 | heal, end-statuses, spell-damage-taken | B03:244 |
| 5 | Water Prison * | o: one target | 3 | 75 | 8800 | 15 + Wis × 0.85 + Int × 0.24 | 163 / 374 | hold, damage-taken, Soaked | N03:108 |
| 5 | Wellspring * | d: all allies | 3 | 75 | 8800 | – | – | mana-for-healing | N03:116 |
| 6 | Summon - Water Elemental | summon | 3 | 100 | 13000 | 25 + Wis × 1.47 + Int × 0.42 | 343 / 648 | summon, Soaked 40 %, summon-grows, while-summon-stands | B03:253 |
| 6 | Tidal Rupture | o: all enemies | 3 | 96 | 11200 | 18 + Wis × 1.03 + Int × 0.29 | 240 / 453 | stat-percent | B03:262 |
| 6 | Abyssal Pressure | o: one target | 3 | 104 | 11800 | 22 + Wis × 1.32 + Int × 0.38 | 308 / 582 | Soaked 40 %, mana-gain | B03:271 |
| 6 | Tsunami * | o: all enemies | 4 | 120 | 11700 | 22 + Wis × 1.32 + Int × 0.38 | 308 / 582 | Off-Balance 30 %, Soaked, reaction-changed | N03:123 |
| 7 | Dragonbreath - Tidal Maw | o: all enemies (Dragonbreath) | 3 | 134 | 17000 | 20 + Wis × 1.18 + Int × 0.34 | 325 / 520 | stat-percent, Soaked 30 % | B03:280 |
| 7 | Deepcurrent Spear | o: one target | 3 | 146 | 18000 | 26 + Wis × 1.55 + Int × 0.44 | 425 / 682 | Soaked | B03:289 |
| 7 | Reservoir Blessing | d: all allies | 3 | 140 | 17500 | 20 + Wis × 1.18 + Int × 0.34 | 325 / 520 | heal, end-statuses | B03:298 |
| 7 | Ocean's Embrace * | d: yourself or an ally | 3 | 140 | 17500 | 26 + Wis × 1.55 + Int × 0.44 | 425 / 682 | heal, overheal-barrier | N03:131 |
| 8 | Ocean's Mercy | d: all allies | 3 | 170 | 23000 | 25 + Wis × 1.47 + Int × 0.42 | 465 / 648 | heal, end-debuffs | B03:307 |
| 8 | Abyssal Spear | o: one target | 3 | 190 | 25000 | 34 + Wis × 1.99 + Int × 0.57 | 630 / 877 | Soaked 40 %, stat-percent | B03:316 |
| 8 | Drowning Depths * | o: all enemies | 3 | 180 | 25000 | 22 + Wis × 1.26 + Int × 0.36 | 399 / 556 | lose-ap | N03:139 |
| 9 | Tideborn Refuge | d: all allies | 3 | 240 | 33000 | 29 + Wis × 1.7 + Int × 0.49 | 609 / 750 | heal, end-debuffs, spell-damage-taken | B03:325 |
| 9 | Abyssal Compression | o: one target | 3 | 260 | 37000 | 43 + Wis × 2.49 + Int × 0.71 | 891 / 1097 | damage-more, end-statuses | B03:334 |
| 9 | Eternal Spring * | d: all allies | 3 | 250 | 35000 | – | – | restore-over-turns, status-ward | N03:147 |
| 10 | Ocean Without Shores | d: all allies; o: all enemies | 3 | 350 | 65000 | 55 + Wis × 3.22 + Int × 0.92 | 1285 / 1419 | heal, Soaked, mana-restore, end-debuffs | B03:343 |

### Earth (45)

| T | Spell | On | AP | Mana | Silver | Power | At its Level / at 100 | Kinds beside the damage | Source |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Minor Fortify | d: yourself | 3 | 9 | 650 | – | – | stat-percent | B04:70 |
| 1 | Rock Bolt | o: one target | 3 | 13 | 700 | 6 + Int × 0.33 + Str × 0.1 | 10 / 135 | Cracked 20 % | B04:78 |
| 1 | Knocked | o: yourself (your next weapon attack) | 2 | 10 | 725 | 4 + Int × 0.23 + Str × 0.07 | 7 / 94 | Cracked 40 %, weapon-charge, stun (no hit of its own) | B04:87 |
| 1 | Pebble Spray | o: all enemies | 3 | 16 | 780 | 4 + Int × 0.23 + Str × 0.07 | 7 / 94 | Cracked 25 % | B04:96 |
| 1 | Pebble Shot * | o: one target | 2 | 8 | 700 | 4 + Int × 0.23 + Str × 0.07 | 7 / 94 | Cracked 25 % | N04:43 |
| 1 | Stoneskin * | d: yourself or an ally | 3 | 12 | 700 | – | – | weapon-damage-taken | N04:51 |
| 2 | Rock Body | defensive and o: yourself | 3 | 24 | 1450 | 4 + Str × 0.27 + Vit × 0.08 | 11 / 42 | Cracked 30 %, stat-percent, weapon-charge | B04:105 |
| 2 | Dragonbreath - Erode | o: one target (Dragonbreath) | 3 | 25 | 1500 | 7 + Int × 0.43 + Str × 0.13 | 28 / 175 | stat-percent | B04:114 |
| 2 | Quick Drill | o: one target | 2 | 16 | 1425 | 6 + Int × 0.35 + Str × 0.1 | 23 / 142 | Cracked 25 % | B04:123 |
| 2 | Stone Spike | o: one target | 3 | 24 | 1470 | 8 + Int × 0.46 + Str × 0.14 | 30 / 187 | Cracked | B04:132 |
| 2 | Sandblast * | o: all enemies | 3 | 22 | 1450 | 5 + Int × 0.32 + Str × 0.1 | 20 / 130 | Cracked 30 %, Off-Balance 25 % | N04:58 |
| 2 | Earthen Wall * | d: all allies | 3 | 22 | 1450 | – | – | weapon-damage-taken | N04:66 |
| 3 | Faultline | o: all enemies | 3 | 36 | 3300 | 8 + Int × 0.5 + Str × 0.14 | 51 / 202 | Cracked 40 % | B04:141 |
| 3 | Stone Bastion | d: yourself or an ally | 3 | 35 | 3250 | – | – | stat-percent | B04:150 |
| 3 | Petrifying Grasp | o: one target | 3 | 34 | 3200 | 11 + Int × 0.65 + Str × 0.19 | 67 / 264 | Cracked 30 %, stat-percent | B04:158 |
| 3 | Fault Breaker | o: one target | 3 | 36 | 3340 | 10 + Int × 0.62 + Str × 0.18 | 63 / 251 | Cracked | B04:167 |
| 3 | Taunting Stone * | d: yourself or an ally | 3 | 34 | 3300 | – | – | taunt, damage-taken | N04:73 |
| 3 | Boulder * | o: one target | 3 | 35 | 3300 | 11 + Int × 0.65 + Str × 0.19 | 67 / 264 | Off-Balance 40 %, Cracked 30 % | N04:80 |
| 4 | Summon - Greater Earth Spirit | summon | 3 | 56 | 6700 | 16 + Int × 0.94 + Str × 0.27 | 132 / 381 | summon, Cracked 40 %, summon-grows, while-summon-stands | B04:176 |
| 4 | Mountain Crusher | o: one target | 3 | 52 | 6100 | 13 + Int × 0.75 + Str × 0.22 | 106 / 305 | damage-more, Cracked | B04:185 |
| 4 | Fortress of Stone | d: all allies | 3 | 42 | 5600 | – | – | stat-percent | B04:194 |
| 4 | Quake Hammer | o: one target | 3 | 51 | 6070 | 14 + Int × 0.8 + Str × 0.23 | 113 / 325 | Cracked 30 %, stun | B04:202 |
| 4 | Mudslide * | o: all enemies | 3 | 50 | 6000 | 9 + Int × 0.52 + Str × 0.15 | 73 / 211 | Soaked 30 %, lose-ap | N04:88 |
| 4 | Crystal Shards * | o: random enemies | 3 | 50 | 6000 | 4 + Int × 0.24 + Str × 0.07 | 34 / 97 | Cracked 30 %, Bleeding 15 % | N04:96 |
| 5 | Sundering Rift | o: all enemies | 3 | 75 | 8700 | 13 + Int × 0.73 + Str × 0.21 | 131 / 296 | Cracked | B04:211 |
| 5 | Obsidian Spire | o: one target | 3 | 76 | 8900 | 19 + Int × 1.1 + Str × 0.32 | 196 / 447 | stun | B04:220 |
| 5 | Mountain Shelter | d: all allies | 3 | 71 | 8500 | – | – | weapon-damage-taken | B04:229 |
| 5 | Avalanche | o: all enemies | 3 | 77 | 8960 | 13 + Int × 0.73 + Str × 0.21 | 131 / 296 | Chilled 30 %, lose-ap | B04:237 |
| 5 | Turn to Stone * | o: one target | 3 | 75 | 8800 | 12 + Int × 0.67 + Str × 0.19 | 120 / 272 | hold, Cracked | N04:104 |
| 5 | Seismic Charge * | o: yourself or an ally | 3 | 75 | 8800 | 7 + Int × 0.43 + Str × 0.12 | 76 / 174 | Cracked 50 %, weapon-charge | N04:112 |
| 6 | Summon - Earth Elemental | summon | 3 | 100 | 13000 | 25 + Int × 1.47 + Str × 0.42 | 317 / 596 | summon, Cracked 40 %, summon-grows, while-summon-stands | B04:246 |
| 6 | Seismic Crown | o: all enemies | 3 | 96 | 11300 | 15 + Int × 0.88 + Str × 0.25 | 190 / 356 | Cracked, second-stack | B04:255 |
| 6 | Meteor Spire | o: one target | 3 | 104 | 11900 | 20 + Int × 1.18 + Str × 0.34 | 255 / 478 | Burning 30 %, stun, splash | B04:264 |
| 6 | Earthquake * | o: all enemies | 4 | 120 | 11700 | 24 + Int × 1.4 + Str × 0.4 | 302 / 567 | Cracked, lose-ap | N04:120 |
| 7 | Summon - Stone Giant | summon | 3 | 140 | 19000 | 31 + Int × 1.82 + Wis × 0.52 | 500 / 802 | Cracked 40 %, summon-grows, summon | B04:273 |
| 7 | Faultline Burst | o: all enemies | 3 | 134 | 17000 | 20 + Int × 1.18 + Str × 0.34 | 300 / 478 | damage-more | B04:282 |
| 7 | Obsidian Pillar | o: one target | 3 | 146 | 18000 | 26 + Int × 1.55 + Str × 0.44 | 393 / 627 | barrier | B04:291 |
| 7 | Granite Bulwark * | d: all allies | 3 | 140 | 17500 | 17 + Int × 1.0 + Str × 0.29 | 254 / 406 | barrier, stat-percent | N04:128 |
| 8 | Continental Break | o: all enemies | 3 | 170 | 23000 | 22 + Int × 1.26 + Str × 0.36 | 368 / 511 | Cracked | B04:300 |
| 8 | World's Weight | o: one target | 3 | 190 | 25000 | 32 + Int × 1.89 + Str × 0.54 | 551 / 766 | stun, damage-more | B04:309 |
| 8 | Tectonic Spike * | o: one target | 2 | 126 | 25000 | 23 + Int × 1.37 + Str × 0.39 | 399 / 555 | Cracked | N04:136 |
| 9 | Seismic Cathedral | o: all enemies | 3 | 240 | 33000 | 27 + Int × 1.57 + Str × 0.45 | 518 / 637 | lose-ap | B04:318 |
| 9 | Mantlebreaker | o: one target | 3 | 260 | 37000 | 38 + Int × 2.23 + Str × 0.64 | 735 / 904 | Cracked | B04:327 |
| 9 | Shattered Earth * | o: all enemies | 3 | 250 | 35000 | 25 + Int × 1.44 + Str × 0.41 | 475 / 584 | Cracked | N04:144 |
| 10 | Worldheart Bastion | d: all allies | 3 | 350 | 65000 | 41 + Int × 2.41 + Str × 0.69 | 885 / 977 | heal, stat-percent, spell-damage-taken | B04:336 |

### Wind (46)

| T | Spell | On | AP | Mana | Silver | Power | At its Level / at 100 | Kinds beside the damage | Source |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Wind Bolt | o: one target | 3 | 12 | 650 | 6 + Wis × 0.33 + Spd × 0.1 | 10 / 135 | Off-Balance 20 % | B05:70 |
| 1 | Minor Boost | d: yourself | 3 | 10 | 650 | – | – | stat-percent | B05:79 |
| 1 | Quick Gust | o: one target | 2 | 8 | 600 | 4 + Wis × 0.23 + Spd × 0.07 | 7 / 94 | Off-Balance 25 % | B05:87 |
| 1 | Tailwind | d: all allies | 3 | 14 | 690 | – | – | stat-percent | B05:96 |
| 1 | Zephyr Touch * | d: yourself or an ally | 3 | 12 | 700 | 5 + Wis × 0.28 + Spd × 0.08 | 9 / 114 | heal, stat-percent | N05:43 |
| 1 | Whistling Wind * | o: all enemies (no damage) | 3 | 6 | 700 | – | – | Off-Balance 30 % | N05:51 |
| 2 | Backwind | d: yourself or an ally | 3 | 22 | 1500 | – | – | turn-gauge | B05:104 |
| 2 | Allgust | o: all enemies | 3 | 25 | 1475 | 6 + Wis × 0.38 + Spd × 0.11 | 24 / 154 | Off-Balance 25 % | B05:112 |
| 2 | Deflect Missiles | d: all allies | 3 | 27 | 1500 | – | – | stat-percent | B05:121 |
| 2 | Crosswind | o: all enemies | 3 | 25 | 1490 | 6 + Wis × 0.35 + Spd × 0.1 | 23 / 142 | Off-Balance 50 % | B05:129 |
| 2 | Fresh Breeze * | d: all allies | 3 | 22 | 1450 | – | – | end-statuses, end-speed-loss, stat-percent | N05:58 |
| 2 | Air Blade * | o: one target | 3 | 22 | 1450 | 8 + Wis × 0.46 + Spd × 0.14 | 30 / 187 | damage-more | N05:65 |
| 3 | Razor Squall | o: all enemies | 3 | 38 | 3450 | 4 + Wis × 0.25 + Spd × 0.07 | 25 / 101 | Off-Balance 20 %, Bleeding 15 % | B05:138 |
| 3 | Gale Step | d: yourself | 3 | 34 | 3150 | – | – | stat-percent, turn-gauge | B05:147 |
| 3 | Sky Cutter | o: one target | 3 | 33 | 3100 | 12 + Wis × 0.69 + Spd × 0.2 | 71 / 280 | stat-percent | B05:155 |
| 3 | Wind Shear | o: one target | 3 | 35 | 3300 | 11 + Wis × 0.65 + Spd × 0.19 | 67 / 264 | Off-Balance | B05:164 |
| 3 | Twister * | o: one target | 3 | 35 | 3300 | 4 + Wis × 0.23 + Spd × 0.07 | 24 / 94 | Off-Balance 20 % | N05:73 |
| 3 | Suffocate * | o: one target | 3 | 35 | 3300 | 6 + Wis × 0.39 + Spd × 0.11 | 39 / 157 | damage-later | N05:81 |
| 4 | Tempest | o: all enemies | 3 | 54 | 6000 | 10 + Wis × 0.61 + Spd × 0.18 | 85 / 247 | turn-gauge | B05:173 |
| 4 | Skyward Rush | o: one target | 3 | 49 | 5800 | 14 + Wis × 0.8 + Spd × 0.23 | 113 / 325 | turn-gauge | B05:182 |
| 4 | Cyclone Guard | d: all allies | 3 | 47 | 5700 | – | – | stat-percent | B05:191 |
| 4 | Eye of the Gale | d: all allies | 3 | 52 | 6090 | – | – | stat-percent, speed-loss-ward | B05:199 |
| 4 | Gale Rush * | d: all allies | 3 | 50 | 6000 | – | – | turn-gauge | N05:89 |
| 4 | Tornado * | o: random enemies | 3 | 50 | 6000 | 4 + Wis × 0.26 + Spd × 0.08 | 36 / 106 | Off-Balance 25 % | N05:96 |
| 5 | Sky Scythe | o: all enemies | 3 | 74 | 8600 | 13 + Wis × 0.73 + Spd × 0.21 | 131 / 296 | Off-Balance 50 %, Bleeding 25 % | B05:207 |
| 5 | Pressure Vortex | o: one target | 3 | 74 | 8800 | 18 + Wis × 1.04 + Spd × 0.3 | 186 / 422 | turn-gauge, no-flee | B05:216 |
| 5 | Gale Lance | o: one target | 3 | 72 | 8500 | 19 + Wis × 1.1 + Spd × 0.32 | 196 / 447 | damage-more | B05:225 |
| 5 | Dragonbreath - Razor Gale | o: all enemies (Dragonbreath) | 3 | 77 | 8700 | 14 + Wis × 0.79 + Spd × 0.23 | 141 / 321 | Off-Balance 25 %, stun | B05:234 |
| 5 | Summon - Wind Elemental | summon | 3 | 82 | 9800 | 21 + Wis × 1.22 + Spd × 0.35 | 217 / 495 | summon, Off-Balance 40 %, summon-grows, while-summon-stands | B05:243 |
| 5 | Whirlwind * | o: all enemies | 3 | 75 | 8800 | 12 + Wis × 0.67 + Spd × 0.19 | 120 / 272 | Off-Balance, turn-gauge | N05:104 |
| 5 | Windwalk * | d: yourself | 2 | 52 | 8800 | – | – | stat-percent, turn-gauge | N05:112 |
| 6 | Hurricane Choir | o: all enemies | 3 | 96 | 11200 | 15 + Wis × 0.88 + Spd × 0.25 | 190 / 356 | Off-Balance | B05:252 |
| 6 | Zephyr Execution | o: one target | 3 | 104 | 11800 | 22 + Wis × 1.32 + Spd × 0.38 | 285 / 535 | gain-ap | B05:261 |
| 6 | Aerial Riposte | defensive and o: yourself | 3 | 100 | 11600 | 15 + Wis × 0.88 + Spd × 0.25 | 190 / 356 | stat-percent, answer-to-a-miss | B05:270 |
| 6 | Calm Within * | d: yourself or an ally | 3 | 100 | 11700 | – | – | stat-percent, status-ward, speed-loss-ward | N05:119 |
| 7 | Control Weather | the whole field | 3 | 160 | 32000 | – | – | weather | B05:279 |
| 7 | Skyfall Chorus | o: all enemies | 3 | 130 | 17000 | 20 + Wis × 1.18 + Spd × 0.34 | 300 / 478 | turn-gauge | B05:294 |
| 7 | Tempest Needle | o: one target | 2 | 98 | 18000 | 20 + Wis × 1.18 + Spd × 0.34 | 300 / 478 | stat-percent | B05:303 |
| 7 | Summon - Storm Roc * | summon | 3 | 140 | 17500 | 31 + Wis × 1.82 + Spd × 0.52 | 462 / 737 | summon, Off-Balance 40 %, summon-grows, summon-has, summon-hit-turn-gauge | N05:126 |
| 8 | Dragonbreath - Sky Rupture | o: all enemies (Dragonbreath) | 3 | 170 | 23000 | 23 + Wis × 1.37 + Spd × 0.39 | 399 / 555 | stat-percent, Off-Balance 30 % | B05:312 |
| 8 | Tempest Lancer | o: one target | 3 | 190 | 25000 | 32 + Wis × 1.89 + Spd × 0.54 | 551 / 766 | stat-percent | B05:321 |
| 8 | Gale Spear * | o: one target | 2 | 126 | 25000 | 23 + Wis × 1.37 + Spd × 0.39 | 399 / 555 | Off-Balance, turn-gauge | N05:134 |
| 9 | Tempest Veil | o: all enemies; d: all allies | 3 | 240 | 33000 | 27 + Wis × 1.57 + Spd × 0.45 | 518 / 637 | spells-miss, ranged-attacks-miss | B05:330 |
| 9 | Skyglass Spear | o: one target | 3 | 260 | 37000 | 43 + Wis × 2.49 + Spd × 0.71 | 821 / 1009 | Off-Balance, stun | B05:339 |
| 9 | Storm Front * | o: all enemies | 5 | 350 | 35000 | 54 + Wis × 3.14 + Spd × 0.9 | 1035 / 1273 | Off-Balance, turn-gauge | N05:142 |
| 10 | Crown of the Open Sky | o: all enemies | 3 | 350 | 65000 | 41 + Wis × 2.41 + Spd × 0.69 | 885 / 977 | stat-percent, turn-gauge | B05:348 |

### Lightning (45)

| T | Spell | On | AP | Mana | Silver | Power | At its Level / at 100 | Kinds beside the damage | Source |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Lightning Bolt | o: one target | 3 | 19 | 800 | 8 + Int × 0.47 + Spd × 0.14 | 14 / 191 | Shocked 25 % | B06:70 |
| 1 | Spark | o: one target | 2 | 8 | 625 | 4 + Int × 0.23 + Spd × 0.07 | 7 / 94 | Shocked 20 % | B06:79 |
| 1 | Electrocute | o: yourself (your next weapon attack) | 2 | 10 | 725 | 4 + Int × 0.23 + Spd × 0.07 | 7 / 94 | Shocked 40 %, weapon-charge (no hit of its own) | B06:88 |
| 1 | Static Jolt | o: one target | 3 | 13 | 720 | 5 + Int × 0.3 + Spd × 0.09 | 9 / 122 | Shocked 40 % | B06:97 |
| 1 | Static Charge * | o: yourself | 2 | 6 | 700 | – | – | next-spell | N06:46 |
| 1 | Crackle * | o: all enemies | 3 | 14 | 700 | 4 + Int × 0.21 + Spd × 0.06 | 7 / 86 | Shocked 15 % | N06:53 |
| 2 | Forecast | d: yourself | 3 | 20 | 1400 | – | – | stat-percent, spells-miss | B06:106 |
| 2 | Lightning Spear | o: one target | 3 | 23 | 1450 | 8 + Int × 0.49 + Spd × 0.14 | 31 / 198 | damage-more | B06:114 |
| 2 | 1000 Seagulls | o: yourself (your next three weapon attacks) | 3 | 22 | 1425 | 3 + Int × 0.19 + Spd × 0.06 | 12 / 77 | Shocked 15 %, weapon-charge (no hit of its own) | B06:123 |
| 2 | Conduit Pulse | o: one target | 3 | 24 | 1470 | 8 + Int × 0.49 + Spd × 0.14 | 31 / 198 | stun | B06:132 |
| 2 | Grounding * | d: all allies | 3 | 22 | 1450 | – | – | spell-damage-taken, status-ward | N06:61 |
| 2 | Ball Lightning * | o: random enemies over 3 turns | 3 | 22 | 1450 | 4 + Int × 0.22 + Spd × 0.06 | 14 / 89 | Shocked 20 %, damage-later (no hit of its own) | N06:68 |
| 3 | Chain Lightning | o: up to three enemies | 3 | 38 | 3450 | 11 + Int × 0.65 + Spd × 0.19 | 67 / 264 | Shocked 20 %, splash | B06:141 |
| 3 | Thunderstep | o: one target | 3 | 34 | 3200 | 12 + Int × 0.69 + Spd × 0.2 | 71 / 280 | stat-percent | B06:150 |
| 3 | Static Veil | d: yourself | 3 | 33 | 3150 | 6 + Int × 0.39 + Spd × 0.11 | 39 / 157 | Shocked 50 %, stat-percent, retaliation | B06:159 |
| 3 | Static Cage | o: one target | 3 | 37 | 3380 | 10 + Int × 0.58 + Spd × 0.17 | 60 / 236 | no-flee, Shocked | B06:168 |
| 3 | Magnetize * | o: one target | 3 | 35 | 3300 | 10 + Int × 0.62 + Spd × 0.18 | 63 / 251 | stat-percent, weapon-damage-taken | N06:76 |
| 3 | Arc Flash * | o: one target | 2 | 25 | 3300 | 8 + Int × 0.5 + Spd × 0.14 | 51 / 202 | Shocked 30 % | N06:84 |
| 4 | Dragonbreath - Thunder Maw | o: one target (Dragonbreath) | 3 | 53 | 6200 | 13 + Int × 0.75 + Spd × 0.22 | 106 / 305 | stun, Shocked 25 % | B06:177 |
| 4 | Stormchain | o: all enemies | 3 | 55 | 6100 | 10 + Int × 0.61 + Spd × 0.18 | 85 / 247 | Shocked 30 % | B06:186 |
| 4 | Lightning Form | d: yourself | 3 | 42 | 5700 | – | – | stat-percent, spell-cost, spell-power | B06:195 |
| 4 | Storm Burst | o: all enemies | 3 | 52 | 6140 | 10 + Int × 0.61 + Spd × 0.18 | 85 / 247 | Shocked 20 %, stun | B06:203 |
| 4 | Thunderclap * | o: all enemies | 3 | 50 | 6000 | 8 + Int × 0.47 + Spd × 0.14 | 66 / 191 | stun, Off-Balance 25 % | N06:92 |
| 4 | Capacitor * | d: yourself | 2 | 35 | 6000 | – | – | mana-restore | N06:100 |
| 5 | Thunder Judgment | o: one target | 3 | 78 | 8800 | 19 + Int × 1.1 + Spd × 0.32 | 196 / 447 | stun | B06:212 |
| 5 | Chain Resonance | o: all enemies (arcing) | 3 | 75 | 8700 | 21 + Int × 1.22 + Spd × 0.35 | 217 / 495 | Shocked 25 %, splash | B06:221 |
| 5 | Static Surge | defensive and o: yourself or an ally | 3 | 70 | 8300 | 8 + Int × 0.49 + Spd × 0.14 | 87 / 198 | Shocked 30 %, weapon-charge | B06:230 |
| 5 | Voltage Spike | o: one target | 3 | 77 | 8960 | 19 + Int × 1.1 + Spd × 0.32 | 196 / 447 | Shocked 25 %, mana-gain | B06:239 |
| 5 | Static Field * | o: the whole field | 3 | 75 | 8800 | 8 + Int × 0.49 + Spd × 0.14 | 87 / 198 | Shocked 50 %, field | N06:107 |
| 5 | Supercharge * | o: yourself or an ally | 2 | 52 | 8800 | – | – | next-spell | N06:115 |
| 6 | Summon - Lightning Elemental | summon | 3 | 100 | 13000 | 25 + Int × 1.47 + Spd × 0.42 | 317 / 596 | summon, Shocked 40 %, summon-grows, summon-strikes-second | B06:248 |
| 6 | Tempest Circuit | o: all enemies | 3 | 96 | 11200 | 14 + Int × 0.81 + Spd × 0.23 | 175 / 328 | Shocked | B06:257 |
| 6 | Thunderbrand | o: one target | 3 | 104 | 11900 | 21 + Int × 1.25 + Spd × 0.36 | 270 / 506 | spell-damage-taken | B06:266 |
| 6 | Lightning Rod * | d: yourself or an ally | 3 | 100 | 11700 | – | – | draw-spells | N06:122 |
| 7 | Summon - Storm Elemental | summon | 3 | 140 | 19000 | 31 + Int × 1.82 + Spd × 0.52 | 462 / 737 | summon, Shocked 40 %, summon-grows, while-summon-stands | B06:275 |
| 7 | Dragonbreath - Thunder Crown | o: all enemies (Dragonbreath) | 3 | 134 | 17000 | 20 + Int × 1.18 + Spd × 0.34 | 300 / 478 | stat-percent, Shocked 30 % | B06:284 |
| 7 | Volt Pike | o: one target | 3 | 146 | 18000 | 26 + Int × 1.55 + Spd × 0.44 | 393 / 627 | damage-later | B06:293 |
| 7 | Raging Storm * | o: all enemies | 4 | 168 | 17500 | 28 + Int × 1.64 + Spd × 0.47 | 416 / 665 | Soaked 30 %, Shocked | N06:129 |
| 8 | Storm Dominion | o: all enemies | 3 | 170 | 23000 | 22 + Int × 1.26 + Spd × 0.36 | 368 / 511 | status-turns-into | B06:302 |
| 8 | Thunderbolt Ascendant | o: one target | 3 | 190 | 25000 | 32 + Int × 1.89 + Spd × 0.54 | 551 / 766 | damage-more | B06:311 |
| 8 | Wrath Bolt * | o: one target | 5 | 252 | 25000 | 58 + Int × 3.36 + Spd × 0.96 | 981 / 1362 | stun | N06:137 |
| 9 | Dragonbreath - Storm of Ages | o: all enemies (Dragonbreath) | 3 | 240 | 33000 | 29 + Int × 1.7 + Spd × 0.49 | 561 / 689 | stat-percent, Shocked 35 % | B06:320 |
| 9 | Thunderhead Verdict | o: one target | 3 | 260 | 37000 | 40 + Int × 2.36 + Spd × 0.68 | 778 / 957 | Shocked, stun | B06:329 |
| 9 | Superconductor * | o: all enemies | 3 | 250 | 35000 | 25 + Int × 1.44 + Spd × 0.41 | 475 / 584 | damage-shared | N06:145 |
| 10 | Judgment of the Storm King | o: all enemies | 3 | 350 | 65000 | 41 + Int × 2.41 + Spd × 0.69 | 885 / 977 | Shocked, stun, stat-percent | B06:338 |

### Ice (45)

| T | Spell | On | AP | Mana | Silver | Power | At its Level / at 100 | Kinds beside the damage | Source |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Frost Shard | o: one target | 3 | 13 | 720 | 3 + Int × 0.16 + Mind × 0.05 | 5 / 72 | Chilled 25 % | B07:70 |
| 1 | Ice Bolt | o: one target | 3 | 12 | 675 | 6 + Int × 0.33 + Mind × 0.1 | 10 / 147 | Chilled 20 % | B07:79 |
| 1 | Minor Cold | o: all enemies (no damage) | 3 | 6 | 600 | – | – | Chilled 30 % | B07:88 |
| 1 | Ice Shield | d: yourself | 3 | 14 | 725 | – | – | Chilled 50 %, weapon-damage-taken | B07:96 |
| 1 | Frost Nip * | o: one target | 2 | 8 | 700 | 4 + Int × 0.23 + Mind × 0.07 | 7 / 102 | Chilled 30 % | N07:43 |
| 1 | Frost Weapon * | o: yourself or an ally | 3 | 12 | 700 | 2 + Int × 0.1 + Str × 0.03 | 3 / 41 | Chilled 25 %, weapon-charge | N07:51 |
| 2 | Icy Burst | o: all enemies | 3 | 25 | 1475 | 6 + Int × 0.38 + Mind × 0.11 | 25 / 167 | Chilled 25 % | B07:104 |
| 2 | Dragonbreath - Frost Form | o: one target (Dragonbreath) | 3 | 27 | 1525 | 7 + Int × 0.43 + Mind × 0.13 | 29 / 191 | stun, Chilled 25 % | B07:113 |
| 2 | Sudden Spike | o: one target | 2 | 15 | 1300 | 6 + Int × 0.35 + Mind × 0.1 | 24 / 154 | Chilled 30 % | B07:122 |
| 2 | Freezing Spray | o: all enemies | 3 | 26 | 1510 | 5 + Int × 0.3 + Mind × 0.09 | 20 / 133 | Chilled 50 %, Soaked 30 % | B07:131 |
| 2 | Icicle Volley * | o: random enemies | 3 | 22 | 1450 | 3 + Int × 0.15 + Mind × 0.04 | 10 / 66 | Chilled 20 %, Bleeding 15 % | N07:59 |
| 2 | Frost Armor * | d: yourself or an ally | 3 | 22 | 1450 | – | – | Chilled 40 %, stat-percent | N07:67 |
| 3 | Dragonbreath - Rimefang | o: one target (Dragonbreath) | 3 | 38 | 3500 | 10 + Int × 0.62 + Mind × 0.18 | 67 / 273 | stun, Chilled 25 % | B07:140 |
| 3 | Glacial Prison | o: one target | 3 | 35 | 3300 | 10 + Int × 0.58 + Mind × 0.17 | 64 / 257 | Chilled | B07:149 |
| 3 | Icebound Aegis | d: yourself | 3 | 32 | 3100 | – | – | Chilled 40 %, stat-percent, spell-damage-taken | B07:158 |
| 3 | Hail Curtain | o: all enemies | 3 | 38 | 3420 | 3 + Int × 0.19 + Mind × 0.06 | 21 / 85 | Chilled 15 % | B07:166 |
| 3 | Ice Block * | d: yourself | 2 | 25 | 3300 | – | – | no-damage, hold, debuffs-wait | N07:74 |
| 3 | Numbing Frost * | o: one target | 3 | 35 | 3300 | 10 + Int × 0.62 + Mind × 0.18 | 67 / 273 | Chilled, stat-percent | N07:81 |
| 4 | Absolute Zero | o: all enemies | 3 | 54 | 6000 | 10 + Int × 0.56 + Mind × 0.16 | 85 / 247 | Chilled | B07:175 |
| 4 | Glacial Spear | o: one target | 3 | 51 | 6000 | 14 + Int × 0.8 + Mind × 0.23 | 121 / 353 | Chilled 50 %, stun | B07:184 |
| 4 | Frozen Sanctuary | d: yourself or an ally | 3 | 45 | 5700 | 13 + Int × 0.75 + Mind × 0.22 | 114 / 332 | barrier, spell-damage-taken | B07:193 |
| 4 | Shatterstorm | o: all enemies | 3 | 52 | 6140 | 10 + Int × 0.56 + Mind × 0.16 | 85 / 247 | damage-more, end-statuses | B07:202 |
| 4 | Ice Mirror * | d: yourself | 3 | 50 | 6000 | – | – | decoy | N07:89 |
| 4 | Frozen Ground * | o: the whole field | 3 | 50 | 6000 | – | – | Chilled 40 %, field | N07:96 |
| 5 | Dragonbreath - Winter Dominion | o: all enemies (Dragonbreath) | 3 | 77 | 9300 | 14 + Int × 0.79 + Mind × 0.23 | 153 / 350 | stat-percent, Chilled 25 % | B07:211 |
| 5 | Frost Prison | o: one target | 3 | 78 | 8900 | 17 + Int × 0.98 + Mind × 0.28 | 188 / 432 | Frozen, Chilled | B07:220 |
| 5 | Crystal Bulwark | d: all allies | 3 | 70 | 8400 | – | – | stat-percent, spell-damage-taken | B07:229 |
| 5 | Summon - Ice Elemental | summon | 3 | 82 | 9800 | 21 + Int × 1.22 + Mind × 0.35 | 235 / 538 | summon, Chilled 40 %, summon-grows, while-summon-stands | B07:237 |
| 5 | Cryostasis * | d: an ally | 3 | 75 | 8800 | – | – | no-damage, hold, when-it-ends | N07:103 |
| 5 | Glacier Crash * | o: one target | 4 | 90 | 8800 | 27 + Int × 1.59 + Mind × 0.45 | 305 / 699 | Chilled | N07:110 |
| 6 | Glacial Eclipse | o: all enemies | 3 | 96 | 11200 | 15 + Int × 0.88 + Mind × 0.25 | 205 / 387 | Chilled, second-stack | B07:246 |
| 6 | Absolute Spear | o: one target | 3 | 104 | 11900 | 21 + Int × 1.25 + Mind × 0.36 | 292 / 551 | Chilled 30 %, stun | B07:255 |
| 6 | Frozen Mercy | d: yourself or an ally | 3 | 100 | 11600 | 21 + Int × 1.25 + Mind × 0.36 | 292 / 551 | heal, end-statuses, spell-damage-taken | B07:264 |
| 6 | Winter's Embrace * | d: all allies | 3 | 100 | 11700 | 14 + Int × 0.81 + Mind × 0.23 | 189 / 357 | heal, status-ward, spell-damage-taken | N07:118 |
| 7 | Permafrost Torrent | o: all enemies | 3 | 134 | 17000 | 19 + Int × 1.09 + Mind × 0.31 | 300 / 480 | Chilled, status-longer | B07:273 |
| 7 | Glacial Lance | o: one target | 3 | 146 | 18000 | 28 + Int × 1.64 + Mind × 0.47 | 451 / 723 | Chilled 40 %, damage-more, end-statuses | B07:282 |
| 7 | Whiteout Veil | d: yourself or an ally | 3 | 140 | 17500 | – | – | stat-percent, weapon-damage-taken | B07:291 |
| 7 | Frost Nova * | o: all enemies | 3 | 140 | 17500 | 17 + Int × 1.0 + Mind × 0.29 | 275 / 442 | Chilled | N07:126 |
| 8 | Zero Horizon | o: all enemies | 3 | 170 | 23000 | 22 + Int × 1.26 + Mind × 0.36 | 399 / 556 | Chilled | B07:299 |
| 8 | Everfrost Spike | o: one target | 3 | 190 | 25000 | 34 + Int × 1.99 + Mind × 0.57 | 630 / 877 | Chilled, status-longer | B07:308 |
| 8 | Rime Spike * | o: one target | 2 | 126 | 25000 | 23 + Int × 1.37 + Mind × 0.39 | 433 / 603 | Chilled, damage-more, end-statuses | N07:134 |
| 9 | Glacial Silence | o: all enemies | 3 | 240 | 33000 | 27 + Int × 1.57 + Mind × 0.45 | 562 / 692 | Frozen | B07:317 |
| 9 | Winter's Needle | o: one target | 3 | 260 | 37000 | 43 + Int × 2.49 + Mind × 0.71 | 891 / 1097 | damage-more, Chilled | B07:326 |
| 9 | Frozen Tomb * | o: one target | 3 | 250 | 35000 | 31 + Int × 1.83 + Mind × 0.52 | 654 / 805 | Frozen, damage-later, Chilled | N07:142 |
| 10 | The Unending Winter | o: all enemies | 3 | 350 | 65000 | 38 + Int × 2.21 + Mind × 0.63 | 882 / 974 | Frozen, stat-percent | B07:335 |

### Holy (46)

| T | Spell | On | AP | Mana | Silver | Power | At its Level / at 100 | Kinds beside the damage | Source |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Holy Bolt | o: one target | 3 | 10 | 625 | 6 + Wis × 0.33 + Int × 0.1 | 10 / 147 | Blessed 20 % | B08:71 |
| 1 | Lesser Heal | d: yourself or an ally | 3 | 12 | 700 | 6 + Wis × 0.35 + Int × 0.1 | 10 / 154 | heal, Blessed 30 % | B08:80 |
| 1 | Lesser Restoration | d: yourself or an ally | 2 | 7 | 650 | – | – | end-debuffs | B08:89 |
| 1 | Blessing of Dawn | d: all allies | 3 | 14 | 690 | – | – | Blessed | B08:97 |
| 1 | Hallowed Strike * | o: one target | 2 | 8 | 700 | 4 + Wis × 0.23 + Int × 0.07 | 7 / 102 | damage-more | N08:46 |
| 1 | Bless Weapon * | o: yourself or an ally | 3 | 12 | 700 | 2 + Wis × 0.1 + Str × 0.03 | 3 / 41 | weapon-charge, damage-more | N08:54 |
| 2 | Minor Ward | d: all allies | 3 | 22 | 1475 | – | – | race-damage-taken | B08:105 |
| 2 | Contempt | o: one target | 3 | 21 | 1400 | 8 + Wis × 0.46 + Int × 0.14 | 32 / 205 | damage-dealt | B08:113 |
| 2 | Holy Target | o: one target | 3 | 22 | 1475 | 8 + Wis × 0.46 + Int × 0.14 | 32 / 205 | weapon-damage-taken | B08:122 |
| 2 | Radiant Seal | d: all allies | 3 | 24 | 1420 | – | – | spell-damage-taken, status-ward | B08:131 |
| 2 | Ward of Light * | d: yourself or an ally | 3 | 22 | 1450 | 7 + Wis × 0.43 + Int × 0.13 | 29 / 191 | barrier, while-barrier | N08:62 |
| 2 | Reprimand * | o: one target | 3 | 22 | 1450 | 8 + Wis × 0.46 + Int × 0.14 | 32 / 205 | damage-dealt | N08:70 |
| 3 | Radiant Judgment | o: one target | 3 | 36 | 3350 | 12 + Wis × 0.69 + Int × 0.2 | 76 / 305 | damage-more | B08:139 |
| 3 | Greater Heal | d: yourself or an ally | 3 | 35 | 3300 | 12 + Wis × 0.7 + Int × 0.2 | 76 / 308 | Blessed, heal, reaction-changed | B08:148 |
| 3 | Consecrated Ward | d: all allies | 3 | 35 | 3500 | – | – | stat-percent, race-damage-taken | B08:157 |
| 3 | Luminous Verdict | o: all enemies | 3 | 38 | 3420 | 9 + Wis × 0.54 + Int × 0.15 | 59 / 237 | damage-more | B08:165 |
| 3 | Sacred Flame * | o: one target | 3 | 35 | 3300 | 7 + Wis × 0.42 + Int × 0.12 | 46 / 185 | Burning | N08:78 |
| 3 | Mending Vow * | d: an ally | 3 | 35 | 3300 | 13 + Wis × 0.77 + Int × 0.22 | 84 / 339 | heal-when-hurt | N08:86 |
| 4 | Solar Verdict | o: one target | 3 | 50 | 6000 | 14 + Wis × 0.8 + Int × 0.23 | 121 / 353 | damage-more, heal | B08:174 |
| 4 | Divine Restoration | d: yourself or an ally | 3 | 52 | 6100 | 14 + Wis × 0.8 + Int × 0.23 | 121 / 353 | heal, end-statuses, end-debuffs, Blessed | B08:183 |
| 4 | Hallowed Ground | defensive and o: the whole field | 3 | 48 | 5900 | 5 + Wis × 0.28 + Int × 0.08 | 42 / 124 | Blessed, field | B08:192 |
| 4 | Summon - Radiant Sentinel | summon | 3 | 56 | 6700 | 16 + Wis × 0.94 + Int × 0.27 | 142 / 414 | summon, summon-grows, Blessed | B08:201 |
| 4 | Devoted Aura * | d: all allies | 3 | 50 | 6000 | – | – | stat-percent, Blessed | N08:94 |
| 4 | Radiant Burst * | o: all enemies; d: all allies | 3 | 50 | 6000 | 8 + Wis × 0.47 + Int × 0.14 | 71 / 208 | heal | N08:101 |
| 5 | Dawn's Edict | o: all enemies | 3 | 77 | 8900 | 15 + Wis × 0.85 + Int × 0.24 | 163 / 374 | damage-more | B08:210 |
| 5 | Mercy of the Sun | d: yourself or an ally | 3 | 76 | 8800 | 18 + Wis × 1.04 + Int × 0.3 | 200 / 459 | heal, end-debuffs, debuff-immune | B08:219 |
| 5 | Radiant Spear | o: one target | 3 | 72 | 8700 | 19 + Wis × 1.1 + Int × 0.32 | 212 / 486 | stat-percent | B08:228 |
| 5 | Dragonbreath - Dawnfire | o: all enemies (Dragonbreath) | 3 | 80 | 9000 | 15 + Wis × 0.85 + Int × 0.24 | 163 / 374 | Blessed 30 %, heal | B08:237 |
| 5 | Dawn's Shelter | d: all allies | 3 | 76 | 8830 | – | – | spell-damage-taken, stat-percent | B08:246 |
| 5 | Resurrection * | d: a fallen ally | 4 | 90 | 8800 | 21 + Wis × 1.22 + Int × 0.35 | 235 / 538 | revive | N08:109 |
| 5 | Aegis of Faith * | d: yourself or an ally | 2 | 52 | 8800 | – | – | next-big-hit-nothing | N08:117 |
| 6 | Judgment of Noon | o: all enemies | 3 | 96 | 11400 | 16 + Wis × 0.96 + Int × 0.27 | 223 / 422 | damage-more, stat-percent | B08:254 |
| 6 | Seraphic Lance | o: one target | 3 | 104 | 11900 | 21 + Wis × 1.25 + Int × 0.36 | 292 / 551 | Blessed | B08:263 |
| 6 | Sanctuary Hymn | d: all allies | 3 | 100 | 11700 | 6 + Wis × 0.37 + Int × 0.1 | 85 / 161 | Blessed | B08:272 |
| 6 | Dawnbringer * | o: one target | 4 | 120 | 11700 | 31 + Wis × 1.84 + Int × 0.53 | 429 / 811 | Burning 40 %, damage-more, stat-percent | N08:124 |
| 7 | Consecrated Wave | o: all enemies | 3 | 134 | 17000 | 20 + Wis × 1.18 + Int × 0.34 | 325 / 520 | damage-more, heal | B08:281 |
| 7 | Verdict of Light | o: one target | 3 | 146 | 18000 | 28 + Wis × 1.64 + Int × 0.47 | 451 / 723 | damage-more, barriers-ignored, end-buffs | B08:290 |
| 7 | Dawn Shelter | d: yourself or an ally | 3 | 140 | 17500 | 25 + Wis × 1.46 + Int × 0.42 | 402 / 644 | saved-at-1-hp | B08:299 |
| 7 | Hallowed Refuge * | d: all allies | 3 | 140 | 17500 | – | – | damage-taken, Blessed | N08:132 |
| 8 | Summon - Golden Dragon | summon | 3 | 180 | 27000 | 36 + Wis × 2.1 + Int × 0.6 | 664 / 926 | summon, summon-grows, while-summon-stands | B08:308 |
| 8 | Celestial Judgment | o: one target | 3 | 190 | 25000 | 34 + Wis × 1.99 + Int × 0.57 | 630 / 877 | damage-more, stun | B08:317 |
| 8 | Piercing Radiance * | o: one target | 2 | 126 | 25000 | 23 + Wis × 1.37 + Int × 0.39 | 433 / 603 | damage-more, stat-percent | N08:139 |
| 9 | Seraphic Shelter | d: all allies | 3 | 240 | 33000 | 29 + Wis × 1.7 + Int × 0.49 | 609 / 750 | heal, Blessed, stat-percent | B08:326 |
| 9 | Solar Condemnation | o: one target | 3 | 260 | 37000 | 43 + Wis × 2.49 + Int × 0.71 | 891 / 1097 | damage-more, no-healing | B08:335 |
| 9 | Last Grace * | d: all allies | 3 | 250 | 35000 | – | – | hp-not-below-1 | N08:147 |
| 10 | Genesis Dawn | o: all enemies; d: all allies | 3 | 350 | 65000 | 41 + Wis × 2.41 + Int × 0.69 | 962 / 1062 | damage-more, heal, revive | B08:344 |

### Dark (46)

| T | Spell | On | AP | Mana | Silver | Power | At its Level / at 100 | Kinds beside the damage | Source |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Summon - Lesser Imp | summon | 3 | 14 | 850 | 6 + Int × 0.35 + Mind × 0.1 | 10 / 154 | summon, Hexed 30 %, summon-grows | B09:69 |
| 1 | Dark Bolt | o: one target | 3 | 10 | 650 | 6 + Int × 0.33 + Mind × 0.1 | 10 / 147 | Hexed 20 % | B09:78 |
| 1 | Dragonbreath - Intimidate | o: all enemies (Dragonbreath, no damage) | 3 | 16 | 750 | – | – | Hexed 30 %, stat-percent | B09:87 |
| 1 | Shade Needle | o: one target | 3 | 12 | 700 | 5 + Int × 0.3 + Mind × 0.09 | 9 / 133 | Hexed 40 % | B09:95 |
| 1 | Shadow Flick * | o: one target | 2 | 8 | 700 | 4 + Int × 0.23 + Mind × 0.07 | 7 / 102 | Hexed 30 % | N09:44 |
| 1 | Cloak of Dusk * | d: yourself | 3 | 10 | 700 | – | – | stat-percent | N09:52 |
| 2 | Dark Siphon | o: one target | 3 | 27 | 1525 | 8 + Int × 0.46 + Mind × 0.14 | 32 / 205 | mana-steal | B09:104 |
| 2 | Spellstop | d: yourself | 3 | 25 | 1475 | – | – | next-enemy-spell-swallowed | B09:113 |
| 2 | Hellstride | defensive and o: yourself | 3 | 19 | 1375 | – | – | stat-percent, weapon-damage-dealt | B09:121 |
| 2 | Umbral Hook | o: one target | 3 | 23 | 1450 | 7 + Int × 0.43 + Mind × 0.13 | 29 / 191 | Off-Balance 30 %, steal-buffs | B09:129 |
| 2 | Dread Gaze * | o: one target | 3 | 22 | 1450 | 6 + Int × 0.38 + Mind × 0.11 | 25 / 167 | hold | N09:59 |
| 2 | Creeping Darkness * | o: all enemies | 3 | 22 | 1450 | 6 + Int × 0.35 + Mind × 0.1 | 24 / 154 | Hexed 25 % | N09:67 |
| 3 | Abyssal Bolt | o: one target | 3 | 36 | 3350 | 12 + Int × 0.69 + Mind × 0.2 | 76 / 305 | damage-more | B09:138 |
| 3 | Night Mantle | d: yourself | 3 | 34 | 3200 | – | – | stat-percent, spell-damage-taken | B09:147 |
| 3 | Curse of Frailty | o: one target | 3 | 35 | 3300 | 10 + Int × 0.58 + Mind × 0.17 | 64 / 257 | Hexed, stat-percent | B09:155 |
| 3 | Night Drain | o: one target | 3 | 36 | 3340 | 11 + Int × 0.65 + Mind × 0.19 | 71 / 287 | drain-life | B09:164 |
| 3 | Shadow Step * | d: yourself | 2 | 25 | 3300 | – | – | untargetable | N09:75 |
| 3 | Cursed Mark * | o: one target | 3 | 35 | 3300 | 10 + Int × 0.58 + Mind × 0.17 | 64 / 257 | damage-taken | N09:82 |
| 4 | Event Horizon | o: all enemies | 3 | 54 | 6000 | 10 + Int × 0.56 + Mind × 0.16 | 85 / 247 | stat-percent | B09:173 |
| 4 | Void Lance | o: one target | 3 | 50 | 5900 | 14 + Int × 0.8 + Mind × 0.23 | 121 / 353 | steal-stats | B09:182 |
| 4 | Black Sanctuary | d: yourself or an ally | 3 | 46 | 5700 | – | – | Hexed, spell-damage-taken | B09:191 |
| 4 | Summon - Void Stalker | summon | 3 | 50 | 6800 | 16 + Int × 0.94 + Mind × 0.27 | 142 / 414 | summon, Hexed 40 %, summon-grows, summon-has | B09:199 |
| 4 | Shadow Rend | o: one target | 3 | 51 | 6070 | 13 + Int × 0.75 + Mind × 0.22 | 114 / 332 | Hexed 50 %, Bleeding 30 % | B09:208 |
| 4 | Shadow Clone * | summon-like, yourself | 3 | 50 | 6000 | – | – | shadow-clone | N09:90 |
| 4 | Void Grasp * | o: one target | 3 | 50 | 6000 | 14 + Int × 0.8 + Mind × 0.23 | 121 / 353 | barrier | N09:97 |
| 5 | Void Maw | o: all enemies | 3 | 75 | 8700 | 13 + Int × 0.73 + Mind × 0.21 | 141 / 323 | Hexed | B09:217 |
| 5 | Nightpiercer | o: one target | 3 | 76 | 8800 | 19 + Int × 1.1 + Mind × 0.32 | 212 / 486 | Hexed 30 %, mana-steal | B09:226 |
| 5 | Eclipse Mantle | d: yourself | 3 | 70 | 8400 | – | – | Hexed 50 %, spells-miss | B09:235 |
| 5 | Eclipse Verdict | o: one target | 3 | 77 | 8960 | 18 + Int × 1.04 + Mind × 0.3 | 200 / 459 | Hexed | B09:243 |
| 5 | Dark Slumber * | o: one target | 3 | 75 | 8800 | 13 + Int × 0.73 + Mind × 0.21 | 141 / 323 | hold, damage-taken | N09:105 |
| 5 | Soul Bargain * | d: yourself | 2 | 0 | 8800 | – | – | hp-price, mana-restore | N09:113 |
| 6 | Nightfall Surge | o: all enemies | 3 | 96 | 11300 | 14 + Int × 0.81 + Mind × 0.23 | 189 / 357 | Hexed 30 %, stat-percent | B09:252 |
| 6 | Oblivion Needle | o: one target | 3 | 104 | 11900 | 21 + Int × 1.25 + Mind × 0.36 | 292 / 551 | end-buffs, spell-cost | B09:261 |
| 6 | Umbral Veil | d: all allies | 3 | 100 | 11700 | – | – | spells-miss | B09:270 |
| 6 | Umbral Tide * | o: all enemies | 4 | 120 | 11700 | 24 + Int × 1.4 + Mind × 0.4 | 327 / 617 | Hexed | N09:120 |
| 7 | Abyssal Wake | o: all enemies | 3 | 134 | 17000 | 19 + Int × 1.09 + Mind × 0.31 | 300 / 480 | Hexed 40 % | B09:278 |
| 7 | Nightspike | o: one target | 3 | 146 | 18000 | 28 + Int × 1.64 + Mind × 0.47 | 451 / 723 | drain-life | B09:287 |
| 7 | Shroud of Silence | defensive and o: yourself | 3 | 140 | 17500 | 19 + Int × 1.09 + Str × 0.31 | 277 / 442 | Hexed, stat-percent, spell-damage-taken, weapon-charge | B09:296 |
| 7 | Endless Night * | the whole field | 3 | 140 | 17500 | – | – | stat-percent | N09:128 |
| 8 | Summon - Black Dragon | summon | 3 | 180 | 27000 | 36 + Int × 2.1 + Mind × 0.6 | 664 / 926 | summon, Hexed 40 %, summon-grows, while-summon-stands | B09:305 |
| 8 | Void Crown | o: all enemies | 3 | 170 | 23000 | 22 + Int × 1.26 + Mind × 0.36 | 399 / 556 | spell-damage-dealt | B09:314 |
| 8 | Shadow Spike * | o: one target | 2 | 126 | 25000 | 23 + Int × 1.37 + Mind × 0.39 | 433 / 603 | Hexed, mana-steal | N09:135 |
| 9 | Blackened Horizon | o: all enemies | 3 | 240 | 33000 | 25 + Int × 1.44 + Mind × 0.41 | 515 / 635 | Hexed | B09:323 |
| 9 | Sovereign's Nightlance | o: one target | 3 | 260 | 37000 | 40 + Int × 2.36 + Mind × 0.68 | 845 / 1041 | steal-buffs | B09:332 |
| 9 | Dominate * | o: one target | 3 | 250 | 35000 | 22 + Int × 1.31 + Mind × 0.38 | 469 / 578 | fights-for-you | N09:143 |
| 10 | Eventide Absolute | o: all enemies | 3 | 350 | 65000 | 38 + Int × 2.21 + Mind × 0.63 | 882 / 974 | Hexed, mana-steal | B09:341 |

### Nature (46)

| T | Spell | On | AP | Mana | Silver | Power | At its Level / at 100 | Kinds beside the damage | Source |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Summon - Juvenile Wolf | summon | 3 | 16 | 850 | 6 + Wis × 0.35 + Mind × 0.1 | 10 / 154 | summon, Rooted 25 %, summon-grows | B10:70 |
| 1 | Leaf Bolt | o: one target | 3 | 14 | 700 | 6 + Wis × 0.33 + Mind × 0.1 | 10 / 147 | Rooted 20 % | B10:79 |
| 1 | Touch Grass | d: yourself | 3 | 13 | 725 | 5 + Wis × 0.32 + Mind × 0.09 | 9 / 140 | heal, end-debuffs | B10:88 |
| 1 | Sapling Guard | d: yourself or an ally | 3 | 14 | 690 | – | – | Rooted 50 %, stat-percent | B10:97 |
| 1 | Seed Shot * | o: one target | 2 | 8 | 700 | 4 + Wis × 0.23 + Mind × 0.07 | 7 / 102 | Rooted 25 % | N10:47 |
| 1 | Thorn Prick * | o: one target | 3 | 12 | 700 | 4 + Wis × 0.24 + Mind × 0.07 | 7 / 106 | damage-later | N10:55 |
| 2 | Summon - Juvenile Bear | summon | 3 | 27 | 1600 | 9 + Wis × 0.54 + Mind × 0.16 | 36 / 239 | summon, Rooted 30 %, summon-grows | B10:105 |
| 2 | Return to Form | o: one target | 3 | 22 | 1425 | 8 + Wis × 0.49 + Mind × 0.14 | 33 / 216 | damage-more | B10:114 |
| 2 | Thorns Shot | o: one target | 2 | 15 | 1375 | 6 + Wis × 0.35 + Mind × 0.1 | 24 / 154 | Rooted 25 % | B10:123 |
| 2 | Bramble Bind | o: one target | 3 | 24 | 1470 | 8 + Wis × 0.46 + Mind × 0.14 | 32 / 205 | Rooted 50 % | B10:132 |
| 2 | Grasping Weeds * | o: all enemies (no damage) | 3 | 14 | 1450 | – | – | Rooted 30 % | N10:63 |
| 2 | Photosynthesis * | d: yourself or an ally | 3 | 22 | 1450 | – | – | restore-over-turns | N10:70 |
| 3 | Summon - Adult Bear | summon | 3 | 39 | 3900 | 13 + Wis × 0.77 + Mind × 0.22 | 84 / 339 | summon, Rooted 40 %, summon-grows, summon-below-half-hp | B10:141 |
| 3 | Briar Volley | o: all enemies | 3 | 36 | 3300 | 8 + Wis × 0.5 + Mind × 0.14 | 54 / 219 | Rooted 25 %, Bleeding 25 % | B10:150 |
| 3 | Regrowth | d: yourself or an ally | 3 | 30 | 3200 | 11 + Wis × 0.65 + Mind × 0.19 | 71 / 287 | heal, end-debuffs, stat-percent | B10:159 |
| 3 | Vine Whip | o: one target | 3 | 35 | 3300 | 11 + Wis × 0.65 + Mind × 0.19 | 71 / 287 | Rooted 40 % | B10:168 |
| 3 | Spore Cloud * | o: all enemies | 3 | 35 | 3300 | 6 + Wis × 0.39 + Mind × 0.11 | 42 / 171 | Withered 30 %, lose-ap | N10:77 |
| 3 | Bear's Form * | defensive and o: yourself | 3 | 35 | 3300 | – | – | shapeshift, stat-percent, no-spells | N10:85 |
| 4 | Verdant Eruption | o: all enemies | 3 | 55 | 6100 | 10 + Wis × 0.56 + Mind × 0.16 | 85 / 247 | Rooted 50 % | B10:177 |
| 4 | Greater Regrowth | d: yourself or an ally | 3 | 50 | 6100 | 14 + Wis × 0.8 + Mind × 0.23 | 121 / 353 | heal, end-debuffs, stat-percent | B10:186 |
| 4 | Ancient Bark | d: yourself or an ally | 3 | 45 | 5700 | – | – | stat-percent | B10:195 |
| 4 | Rooting Lance | o: one target | 3 | 51 | 6070 | 13 + Wis × 0.75 + Mind × 0.22 | 114 / 332 | Rooted | B10:203 |
| 4 | Summon - Dryad * | summon | 3 | 56 | 6000 | 16 + Wis × 0.94 + Mind × 0.27 | 142 / 414 | summon, Rooted 40 %, summon-grows, summon-casts | N10:92 |
| 4 | Strangling Vines * | o: one target | 3 | 50 | 6000 | 11 + Wis × 0.66 + Mind × 0.19 | 99 / 291 | Rooted, damage-later | N10:100 |
| 5 | Summon - Elder Treant | summon | 3 | 82 | 9900 | 21 + Wis × 1.22 + Mind × 0.35 | 235 / 538 | summon, Rooted 50 %, summon-grows, while-summon-stands | B10:212 |
| 5 | Briarstorm | o: all enemies | 3 | 75 | 8700 | 12 + Wis × 0.67 + Mind × 0.19 | 129 / 295 | Rooted | B10:221 |
| 5 | Verdant Renewal | d: yourself or an ally | 3 | 74 | 8800 | 18 + Wis × 1.04 + Mind × 0.3 | 200 / 459 | heal, stat-percent | B10:230 |
| 5 | Dragonbreath - Blight Bloom | o: all enemies (Dragonbreath) | 3 | 79 | 8900 | 14 + Wis × 0.79 + Mind × 0.23 | 153 / 350 | Rooted 25 %, stat-percent | B10:239 |
| 5 | Verdant Tempest | o: all enemies | 3 | 77 | 8960 | 14 + Wis × 0.79 + Mind × 0.23 | 153 / 350 | damage-more | B10:248 |
| 5 | Wildgrowth * | d: all allies | 3 | 75 | 8800 | 10 + Wis × 0.61 + Mind × 0.17 | 116 / 267 | heal, Rooted 40 % | N10:108 |
| 5 | Stampede * | o: all enemies | 4 | 90 | 8800 | 20 + Wis × 1.16 + Mind × 0.33 | 223 / 511 | lose-ap | N10:116 |
| 6 | Thorn Dominion | o: all enemies | 3 | 96 | 11300 | 14 + Wis × 0.81 + Mind × 0.23 | 189 / 357 | field | B10:257 |
| 6 | Rootbreaker | o: one target | 3 | 104 | 11800 | 22 + Wis × 1.32 + Mind × 0.38 | 308 / 582 | damage-more, end-statuses | B10:266 |
| 6 | Worldroot Balm | d: all allies | 3 | 100 | 11700 | 15 + Wis × 0.88 + Mind × 0.25 | 205 / 387 | heal, stat-percent | B10:275 |
| 6 | Nature's Wrath * | o: one target | 2 | 70 | 11700 | 16 + Wis × 0.96 + Mind × 0.27 | 223 / 422 | Rooted | N10:124 |
| 7 | Summon - High Griffon | summon | 3 | 140 | 19000 | 31 + Wis × 1.82 + Mind × 0.52 | 500 / 802 | summon, Rooted 30 %, summon-grows, summon-has, summon-strikes-second | B10:284 |
| 7 | Thorn Tempest | o: all enemies | 3 | 134 | 17000 | 20 + Wis × 1.18 + Mind × 0.34 | 325 / 520 | stat-percent | B10:293 |
| 7 | Heartwood Spear | o: one target | 3 | 146 | 18000 | 26 + Wis × 1.55 + Mind × 0.44 | 425 / 682 | Rooted 40 %, stat-percent | B10:302 |
| 7 | Gaia's Embrace * | d: all allies | 3 | 140 | 17500 | 19 + Wis × 1.09 + Mind × 0.31 | 300 / 480 | heal, end-debuffs | N10:132 |
| 8 | Worldbloom | d: all allies | 3 | 170 | 23000 | 25 + Wis × 1.47 + Mind × 0.42 | 465 / 648 | heal, stat-percent | B10:311 |
| 8 | Ancestor Root | o: one target | 3 | 190 | 25000 | 32 + Wis × 1.89 + Mind × 0.54 | 597 / 833 | Rooted | B10:320 |
| 8 | Swarm * | o: all enemies | 3 | 180 | 25000 | 20 + Wis × 1.16 + Mind × 0.33 | 367 / 511 | stat-percent, damage-later | N10:140 |
| 9 | Elderwood Renewal | d: all allies | 3 | 240 | 33000 | 29 + Wis × 1.7 + Mind × 0.49 | 609 / 750 | heal, stat-percent | B10:329 |
| 9 | Thorn Tyrant | o: one target | 3 | 260 | 37000 | 36 + Wis × 2.1 + Mind × 0.6 | 752 / 926 | Bleeding 40 %, Rooted, damage-later | B10:338 |
| 9 | Wrath of the Wilds * | o: all enemies | 3 | 250 | 35000 | 22 + Wis × 1.31 + Mind × 0.38 | 469 / 578 | Rooted, damage-later | N10:148 |
| 10 | Worldseed Miracle | d: all allies | 3 | 350 | 65000 | 48 + Wis × 2.81 + Mind × 0.8 | 1121 / 1238 | heal, stat-percent, end-debuffs | B10:347 |

### Death (46)

| T | Spell | On | AP | Mana | Silver | Power | At its Level / at 100 | Kinds beside the damage | Source |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Dimming Touch | o: one target | 3 | 14 | 740 | 5 + Wis × 0.3 + Mind × 0.09 | 9 / 133 | Withered 40 % | B11:74 |
| 1 | Sudden Heart Attack | o: one target | 3 | 1 | 800 | – | – | defeat-chance (no hit of its own) | B11:83 |
| 1 | Deadly Glare | o: one target | 3 | 12 | 700 | 5 + Wis × 0.3 + Mind × 0.09 | 9 / 133 | Withered 30 %, no-flee | B11:91 |
| 1 | Death Bolt | o: one target | 3 | 14 | 750 | 6 + Wis × 0.33 + Mind × 0.1 | 10 / 147 | Withered 20 % | B11:100 |
| 1 | Grave Touch * | o: one target | 2 | 8 | 700 | 4 + Wis × 0.23 + Mind × 0.07 | 7 / 102 | Withered 30 % | N11:45 |
| 1 | Wail * | o: all enemies (no damage) | 3 | 8 | 700 | – | – | Withered 25 % | N11:53 |
| 2 | Summon - Call of the Dead | summon (needs a fallen enemy) | 3 | 18 | 1550 | 9 + Wis × 0.54 + Mind × 0.16 | 36 / 239 | summon, Withered 30 %, summon-grows, uses-up-fallen-enemy | B11:109 |
| 2 | Health Grasp | o: one target | 3 | 24 | 1475 | 7 + Wis × 0.43 + Mind × 0.13 | 29 / 191 | Withered | B11:118 |
| 2 | Eerie Shock | o: one target | 2 | 15 | 1425 | 6 + Wis × 0.35 + Mind × 0.1 | 24 / 154 | Withered 25 % | B11:127 |
| 2 | Soul Leech | o: one target | 3 | 25 | 1490 | 8 + Wis × 0.46 + Mind × 0.14 | 32 / 205 | mana-gain | B11:136 |
| 2 | Rot * | o: one target | 3 | 22 | 1450 | 4 + Wis × 0.27 + Mind × 0.08 | 18 / 119 | damage-later, Withered | N11:60 |
| 2 | Bone Armor * | d: yourself or an ally | 3 | 22 | 1450 | – | – | stat-percent | N11:68 |
| 3 | Soul Rend | o: one target | 3 | 36 | 3400 | 12 + Wis × 0.69 + Mind × 0.2 | 76 / 305 | damage-more | B11:145 |
| 3 | Grave Chill | o: all enemies | 3 | 37 | 3400 | 8 + Wis × 0.5 + Mind × 0.14 | 54 / 219 | Withered 30 %, Chilled 30 % | B11:154 |
| 3 | Death Ward | d: yourself | 3 | 32 | 3150 | – | – | spell-damage-taken, status-ward, defeat-ward | B11:163 |
| 3 | Pale Requiem | o: all enemies | 3 | 38 | 3420 | 8 + Wis × 0.5 + Mind × 0.14 | 54 / 219 | Chilled 30 %, stat-percent | B11:171 |
| 3 | Corpse Burst * | o: all enemies (needs a fallen enemy) | 3 | 35 | 3300 | 10 + Wis × 0.62 + Mind × 0.18 | 67 / 273 | Withered 30 %, uses-up-fallen-enemy | N11:75 |
| 3 | Plague * | o: one target, spreading | 3 | 35 | 3300 | 9 + Wis × 0.54 + Mind × 0.15 | 59 / 237 | Withered, status-spreads | N11:83 |
| 4 | Deathwave | o: all enemies | 3 | 55 | 6200 | 10 + Wis × 0.56 + Mind × 0.16 | 85 / 247 | Withered | B11:180 |
| 4 | Soul Extinction | o: one target | 3 | 50 | 6000 | 14 + Wis × 0.8 + Mind × 0.23 | 121 / 353 | defeat-chance | B11:189 |
| 4 | Grave Aegis | d: yourself or an ally | 3 | 45 | 5700 | 13 + Wis × 0.75 + Mind × 0.22 | 114 / 332 | barrier, spell-damage-taken | B11:198 |
| 4 | Grave Lance | o: one target | 3 | 52 | 6140 | 14 + Wis × 0.8 + Mind × 0.23 | 121 / 353 | Withered 30 %, stat-percent | B11:207 |
| 4 | Harvest of Souls * | d: yourself | 2 | 35 | 6000 | – | – | restore-on-death | N11:91 |
| 4 | Grim Toll * | o: all enemies | 3 | 50 | 6000 | 10 + Wis × 0.56 + Mind × 0.16 | 85 / 247 | damage-more | N11:98 |
| 5 | Summon - Undead Hulk | summon | 3 | 82 | 10000 | 21 + Wis × 1.22 + Mind × 0.35 | 235 / 538 | summon, Withered 40 %, summon-grows, summon-has | B11:216 |
| 5 | Withering Choir | o: all enemies | 3 | 76 | 8800 | 13 + Wis × 0.73 + Mind × 0.21 | 141 / 323 | Withered 50 % | B11:225 |
| 5 | Grave Sentence | o: one target | 3 | 75 | 9100 | 19 + Wis × 1.1 + Mind × 0.32 | 212 / 486 | defeat-below | B11:234 |
| 5 | Dragonbreath - Sepulchral Miasma | o: all enemies (Dragonbreath) | 3 | 78 | 8900 | 14 + Wis × 0.79 + Mind × 0.23 | 153 / 350 | stat-percent, Withered 25 % | B11:243 |
| 5 | Mourning Bell | o: all enemies | 3 | 77 | 8960 | 14 + Wis × 0.79 + Mind × 0.23 | 153 / 350 | damage-more | B11:252 |
| 5 | Raise Dead * | summon (needs fallen enemies) | 3 | 75 | 8800 | 21 + Wis × 1.22 + Mind × 0.35 | 235 / 538 | Withered 30 %, uses-up-fallen-enemy, summon, summon-grows | N11:106 |
| 5 | Requiem Mark * | o: one target | 3 | 75 | 8800 | 16 + Wis × 0.92 + Mind × 0.26 | 177 / 405 | defeat-chances | N11:114 |
| 6 | Dragonbreath - Grave Tempest | o: all enemies (Dragonbreath) | 3 | 96 | 12300 | 16 + Wis × 0.96 + Mind × 0.27 | 223 / 422 | stat-percent, Withered 30 % | B11:261 |
| 6 | Sepulcher Verdict | o: one target | 3 | 104 | 12000 | 22 + Wis × 1.32 + Mind × 0.38 | 308 / 582 | defeat-chance, summon, summon-grows, Withered 30 % | B11:270 |
| 6 | Necropolis Aegis | d: all allies | 3 | 100 | 11700 | – | – | weapon-damage-taken, status-ward | B11:279 |
| 6 | Necrotic Wave * | o: all enemies | 4 | 120 | 11700 | 24 + Wis × 1.4 + Mind × 0.4 | 327 / 617 | Withered | N11:122 |
| 7 | Grave Chorus | o: all enemies | 3 | 134 | 17000 | 19 + Wis × 1.09 + Mind × 0.31 | 300 / 480 | damage-more | B11:287 |
| 7 | Pallbearer's Touch | o: one target | 3 | 146 | 18000 | 29 + Wis × 1.73 + Mind × 0.49 | 474 / 761 | when-target-dies | B11:296 |
| 7 | Tomb Ward | d: all allies | 3 | 140 | 17500 | – | – | damage-taken | B11:305 |
| 7 | Summon - Wraith * | summon | 3 | 140 | 17500 | 31 + Wis × 1.82 + Mind × 0.52 | 500 / 802 | summon, Withered 40 %, summon-grows, summon-has | N11:130 |
| 8 | Ossuary Storm | o: all enemies | 3 | 170 | 23000 | 22 + Wis × 1.26 + Mind × 0.36 | 399 / 556 | Withered 30 %, stat-percent | B11:313 |
| 8 | Last Requiem | o: one target | 3 | 190 | 25000 | 36 + Wis × 2.1 + Mind × 0.6 | 664 / 926 | defeat-chance | B11:322 |
| 8 | Reaper's Scythe * | o: one target | 2 | 126 | 25000 | 23 + Wis × 1.37 + Mind × 0.39 | 433 / 603 | defeat-chance | N11:138 |
| 9 | Gravesong | o: all enemies | 3 | 250 | 35000 | 25 + Wis × 1.44 + Mind × 0.41 | 515 / 635 | Withered 50 %, defeat-chance | B11:331 |
| 9 | Summon - Pale Monarch | summon | 3 | 250 | 35000 | 45 + Wis × 2.62 + Mind × 0.75 | 938 / 1155 | summon, Withered 40 %, summon-grows, while-summon-stands | B11:340 |
| 9 | Danse Macabre * | o: all enemies | 3 | 250 | 35000 | 22 + Wis × 1.31 + Mind × 0.38 | 469 / 578 | Withered, uses-up-fallen-enemy, summon, summon-grows | N11:146 |
| 10 | Silence at the End | o: one target | 3 | 350 | 65000 | 62 + Wis × 3.62 + Mind × 1.03 | 1444 / 1594 | Withered, defeat-chance, when-target-dies | B11:349 |

### Blood (46)

| T | Spell | On | AP | Mana | Silver | Power | At its Level / at 100 | Kinds beside the damage | Source |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Drain | o: one target | 3 | 15 | 750 | 6 + Vit × 0.33 + Int × 0.1 | 10 / 78 | drain-life | B12:70 |
| 1 | Blood Bolt | o: one target | 3 | 14 | 700 | 6 + Int × 0.33 + Vit × 0.1 | 10 / 135 | Bleeding 20 % | B12:79 |
| 1 | Wounded Claw | o: yourself (your next weapon attack) | 2 | 12 | 775 | 4 + Int × 0.23 + Vit × 0.07 | 7 / 94 | Bleeding 40 %, weapon-charge (no hit of its own) | B12:88 |
| 1 | Crimson Pinprick | o: one target | 3 | 14 | 740 | 5 + Int × 0.3 + Vit × 0.09 | 9 / 122 | Bleeding 40 % | B12:97 |
| 1 | Crimson Dart * | o: one target | 2 | 8 | 700 | 4 + Int × 0.23 + Vit × 0.07 | 7 / 94 | Bleeding 25 % | N12:47 |
| 1 | Sanguine Shell * | d: yourself | 3 | 6 | 700 | 5 + Vit × 0.32 + Int × 0.09 | 9 / 72 | hp-price, barrier | N12:55 |
| 2 | Piercing Blood | o: one target | 3 | 11 | 1500 | 9 + Int × 0.54 + Vit × 0.16 | 35 / 219 | hp-price, resistance-lower | B12:106 |
| 2 | Time of the Month | d: yourself | 3 | 20 | 1400 | – | – | spell-power | B12:115 |
| 2 | Pierce In | o: yourself (your next weapon attack) | 3 | 23 | 1450 | 8 + Int × 0.46 + Vit × 0.14 | 30 / 187 | Bleeding 50 %, weapon-charge (no hit of its own) | B12:123 |
| 2 | Coagulate | d: yourself | 3 | 23 | 1400 | 8 + Int × 0.49 + Vit × 0.14 | 31 / 198 | heal, end-statuses, status-ward | B12:132 |
| 2 | Open Veins * | o: one target | 3 | 22 | 1450 | 7 + Int × 0.43 + Vit × 0.13 | 28 / 175 | Bleeding | N12:63 |
| 2 | Sanguine Aura * | o: all allies | 3 | 22 | 1450 | – | – | weapon-lifesteal | N12:71 |
| 3 | Hemorrhage Lance | o: one target | 3 | 36 | 3400 | 11 + Int × 0.65 + Vit × 0.19 | 67 / 264 | Bleeding, drain-life | B12:141 |
| 3 | Crimson Renewal | d: an ally (not yourself) | 3 | 30 | 3300 | 11 + Int × 0.65 + Vit × 0.19 | 67 / 264 | hp-price, heal | B12:150 |
| 3 | Bloodbrand | o: yourself | 3 | 35 | 3350 | – | – | Bleeding 30 %, weapon-lifesteal, stat-percent | B12:159 |
| 3 | Summon - Hemoghost | summon | 3 | 35 | 4000 | 13 + Int × 0.77 + Vit × 0.22 | 79 / 312 | summon, Bleeding 40 %, summon-grows, summon-drains | B12:167 |
| 3 | Scarlet Surge | o: all enemies | 3 | 38 | 3420 | 8 + Int × 0.5 + Vit × 0.14 | 51 / 202 | Bleeding 25 %, drain-life | B12:176 |
| 3 | Blood Link * | o: one target | 3 | 35 | 3300 | 8 + Int × 0.46 + Vit × 0.13 | 47 / 186 | damage-shared | N12:78 |
| 3 | Boiling Blood * | o: one target | 3 | 35 | 3300 | 9 + Int × 0.54 + Vit × 0.15 | 55 / 218 | Burning, stat-percent | N12:86 |
| 4 | Dragonbreath - Crimson Deluge | o: all enemies (Dragonbreath) | 3 | 54 | 6100 | 10 + Int × 0.61 + Vit × 0.18 | 85 / 247 | Bleeding 25 %, drain-life | B12:185 |
| 4 | Heartpiercer | o: one target | 3 | 52 | 6200 | 14 + Int × 0.85 + Vit × 0.24 | 119 / 344 | damage-more, drain-life | B12:194 |
| 4 | Sanguine Pact | o: yourself (your next two weapon attacks) | 3 | 22 | 5800 | 10 + Int × 0.56 + Vit × 0.16 | 79 / 227 | hp-price, weapon-charge, stat-percent | B12:203 |
| 4 | Crimson Shroud | d: yourself | 3 | 51 | 6020 | 8 + Int × 0.47 + Vit × 0.14 | 66 / 191 | Bleeding 50 %, retaliation | B12:212 |
| 4 | Crimson Fury * | o: yourself or an ally | 3 | 50 | 6000 | – | – | damage-dealt, lifesteal, damage-taken | N12:94 |
| 4 | Crimson Rain * | o: all enemies | 3 | 50 | 6000 | 9 + Int × 0.52 + Vit × 0.15 | 73 / 211 | Bleeding 40 %, Soaked 25 %, drain-life | N12:101 |
| 5 | Crimson Nova | o: all enemies | 3 | 76 | 8900 | 13 + Int × 0.73 + Vit × 0.21 | 131 / 296 | Bleeding 30 %, drain-life | B12:221 |
| 5 | Sanguine Lance | o: one target | 3 | 76 | 8900 | 19 + Int × 1.1 + Vit × 0.32 | 196 / 447 | Bleeding 30 %, drain-life | B12:230 |
| 5 | Crimson Pact | o: yourself or an ally | 3 | 70 | 8500 | – | – | weapon-lifesteal | B12:239 |
| 5 | Hemalock | o: one target | 3 | 77 | 8960 | 17 + Int × 0.98 + Vit × 0.28 | 175 / 397 | Bleeding, status-longer, status-incurable | B12:247 |
| 5 | Puppet Strings * | o: one target | 3 | 75 | 8800 | 12 + Int × 0.67 + Vit × 0.19 | 120 / 272 | strikes-own-side | N12:109 |
| 5 | Sanguine Bond * | d: an ally (not yourself) | 3 | 75 | 8800 | – | – | damage-moved | N12:117 |
| 6 | Hematic Storm | o: all enemies | 3 | 96 | 11400 | 15 + Int × 0.88 + Vit × 0.25 | 190 / 356 | Bleeding 50 % | B12:256 |
| 6 | Scarlet Execution | o: one target | 3 | 104 | 11900 | 22 + Int × 1.32 + Vit × 0.38 | 285 / 535 | drain-life, damage-more | B12:265 |
| 6 | Vessel Covenant | o: yourself | 3 | 50 | 11700 | 12 + Int × 0.73 + Vit × 0.21 | 157 / 296 | hp-price, weapon-charge | B12:274 |
| 6 | Crimson Tide * | o: all enemies | 4 | 120 | 11700 | 24 + Int × 1.4 + Vit × 0.4 | 302 / 567 | Bleeding, drain-life | N12:124 |
| 7 | Hemorrhage Halo | o: all enemies | 3 | 134 | 17000 | 19 + Int × 1.09 + Vit × 0.31 | 277 / 442 | status-faster | B12:283 |
| 7 | Sanguine Pike | o: one target | 3 | 146 | 18000 | 28 + Int × 1.64 + Vit × 0.47 | 416 / 665 | damage-more | B12:292 |
| 7 | Veinward | d: all allies | 3 | 140 | 17500 | 20 + Int × 1.18 + Vit × 0.34 | 300 / 478 | heal, end-statuses, stat-percent | B12:301 |
| 7 | Blood Moon * | the whole field | 3 | 140 | 17500 | – | – | healing-from-drains, lifesteal | N12:132 |
| 8 | Sanguine Deluge | o: all enemies | 3 | 170 | 23000 | 20 + Int × 1.16 + Vit × 0.33 | 338 / 470 | Bleeding, drain-life | B12:310 |
| 8 | Heartbreaker | o: one target | 3 | 190 | 25000 | 34 + Int × 1.99 + Vit × 0.57 | 581 / 807 | heal | B12:319 |
| 8 | Vein Spike * | o: one target | 2 | 126 | 25000 | 23 + Int × 1.37 + Vit × 0.39 | 399 / 555 | Bleeding, drain-life | N12:139 |
| 9 | Crimson Harvest | o: all enemies | 3 | 240 | 33000 | 27 + Int × 1.57 + Vit × 0.45 | 518 / 637 | drain-life | B12:328 |
| 9 | Arterial Ruin | o: one target | 3 | 260 | 37000 | 43 + Int × 2.49 + Vit × 0.71 | 821 / 1009 | Bleeding, drain-life | B12:337 |
| 9 | Bloodbath * | o: all enemies | 3 | 250 | 35000 | 25 + Int × 1.44 + Vit × 0.41 | 475 / 584 | Bleeding | N12:147 |
| 10 | Blood Sun Apotheosis | o: one target | 3 | 350 | 65000 | 62 + Int × 3.62 + Vit × 1.03 | 1330 / 1467 | Bleeding, drain-life, stat-percent | B12:346 |
