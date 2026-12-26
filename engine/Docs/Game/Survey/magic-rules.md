# The old game's magic, the rules: a spell's numbers, casting, its effects, summons, weather, the AI (GM7)

A snapshot of 2026-12-25, written for GM7's design by a read-only worker from the old game at its last commit `63aeeeda` and the port at
`f1263de7`. GM7's design wins where they differ, and its answers to the questions at the end. The windows, the Magic Towers and the Tier 10
scenes are `magic-towers.md`'s; the 549 new spells, their effects and a record for them are `magic-content.md`'s. The probes this file names were the worker's scratch and aren't kept.

**How to read the line numbers.** A letter names the file in `old-game/scripts/`, the number is its line:
A = `app.js`, C = `combat.js`, AI = `combat-ai.js`, E = `combat-engine.js`, F = `forge-engine.js`, S = `shop.js`, SE = `shop-engine.js`, T = `magic-tower.js`,
CO = `companions.js`, CD = `companion-sheet-details.js`, CT = `church-of-talos.js`. "Port" lines are in `engine/Game/Statventure.Game.Data/`.
RULES-A and RULES-B = `combat-rules-a.md`, `combat-rules-b.md` beside this file; TOWERS = `magic-towers.md`, CONTENT = `magic-content.md`; COMBAT = `engine/Docs/Game/Combat.md`;
GP = `engine/Docs/Game-Plan.md`; AUG, STATUSES = `Spell-Augmentation.md`, `Element-Statuses.md` in `engine/Docs/Port-Tasks/12_Spell_Rework/`.

**Marks.** **[ran]** = seen happening in the unchanged old code; **[read]** = read only; **[unsure]**. A section's mark holds for every line of it unless a line has its own.
Decisions are quoted by number (SP = task 12, WX = task 15, M = task 5, GM5-n = COMBAT). "Fault n" is section 17's number, "GM5 fault n" COMBAT's.

**How it was checked.** The old scripts run unchanged in plain Node through `engine/Tools/OldGameOracle/shared/battle/` (`kit.cjs`: a hero, enemies, made-up spells, every random draw counted). Some 75 probes of one rule each, a second in all.
`faults.cjs` still shows 29 of 29 known faults. Counts over `objects/spells.json`, `enemies/`, `classes/`, `objects/races.json` come from the game's own loader or from Python.

---

## 0. The parts at a glance

| Part | Old code | In the port today |
| --- | --- | --- |
| Reading the spell file | A 2218–2322 | no spell record (`Shops/ShopGoods.cs` 24 has id and tier for the stock) |
| A spell's elements, power, Mana, AP | A 2323–2407 | nothing; the worn artifacts' sums wait in `Actors/SheetContext.cs` 88–101 |
| Casting | C 4262–4413 | nothing; the way after it is there: `StrikeWith`, `HelpWith` (`Battles/Battle.Reactions.cs` 52, 189) |
| What an effect does | C 4069–4255 | most lasting kinds (`Effects/AppliedEffect.cs`, `Battles/Battle.Applied.cs`) |
| A spell's damage | C 2110–2266, 1808–1910 | done, with GM5's repairs (`Battles/Battle.Damage.cs`) |
| Summoning | C 2896–2956 | the arrival (`Battles/Battle.Falls.cs` 84), without a spell's own numbers |
| Weather by spell | C 4058–4068 | `SetWeather` (`Battles/Battle.Weather.cs` 57), called by nothing |
| Classes, gear, races on spells | A 802–935, 1244–1300; many places in C | the damage side; what changes cost, power, AP, casts isn't |
| The AI's spells | C 5148–5383, AI | the ranking knows spells (`Battles/Mind/Ranking.cs`), no spell is offered to it |

What decision GP-1 means here: the old spells and classes are not carried over, but every **kind** of effect and every rule of casting the drafts still use is. Seven spells come over unchanged (SP4).

---

## 1. The spell file

### 1.1 The record (`parseSpellsFile`, A 2261–2321) [read]

A JSON array, else "The spell catalogue must be a JSON array". Every error begins "Spell `N`: ", N from 1, and stops the whole file.

| Field | Check | If missing |
| --- | --- | --- |
| `id`, `name`, `element`, `type` | nonempty strings ("`id` must be a nonempty string"), trimmed; "duplicate id `x`"; "unknown element" | error |
| `tier` | whole number ≥ 1; **no upper bound** | error |
| `manaCost` | number ≥ 0, may have decimals | error |
| `priceSilver` | whole number ≥ 0 | error |
| `description` | a string, may be empty | error |
| `basePower` | number ≥ 0 | 0 |
| `primary`, `secondary` | `null` or `{ stat, multiplier }`, the stat one of the eight, any finite multiplier | error (only `null` is "none") |
| `actionPoints` | none; `max(1, whole part)` | 3; a spell **named** "Spark" 2 |
| `effects` | none: anything that isn't a list becomes `[]` | `[]` |
| `catalogueAvailable`, `shopAvailable` | none; false only if `false`; `unique: true` makes `shopAvailable` false | true |
| `requiredCasterEnemyId` or `requiredCasterEnemyIds` | a string, or a nonempty list; not both | anybody may cast it |
| `seasonVariants` | an object, each `{ name, effects: nonempty list }` | none |

The name's first letter is made upper case. The elements, in their order (A 249): basic, fire, water, holy, lightning, blood, dark, ice, earth, wind, nature, death. `type` is any text; the data has "Damage" and "Support".
**Effects are not checked while loading.** A wrong one makes the spell useless at the moment of casting (`effectsUsable`, section 5.2). An older text form (records parted by `;`) is still read from a saved copy (A 2234). [read]

A spell that is known but no longer in the file is dropped from the hero, the companions and the offers for hire when the file loads (A 2751–2756). [read]

### 1.2 What the data holds [ran]

388 spells: 257 Damage, 131 Support (summons are Support). Tiers 1–10: 49, 50, 51, 50, 55, 37, 36, 24, 24, 12. All Mana costs are whole: tier 1 1–30, 2 0–27, 3 27–40, 4 32–56, 5 40–82, 6 50–104, 7 130–160, 8 170–190, 9 240–260, 10 350.
**Only 12 give `actionPoints`:** Quick Gust, Spark, Quick Drill, Sudden Spike, Thorns Shot, Eerie Shock, War Horn, Call the Storm 2; Thunderbolt of Talos 4; Vulcanic Charge 5; Stonecrust, Wheel of the Year 3. All others cost 3.

| Effect kind | How many | Recipients | Remarks |
| --- | --- | --- | --- |
| damage | 248 (+1 in a season variant) | 144 target, 104 all-enemies | lifeSteal 18, manaSiphonPercent 15, raceDamagePercent 13, armorPiercePercent 7, a growing repeat 1 (Lesser Cascade) |
| stat-percent | 98 | target 20, all-enemies 56, self 18, all-allies 4 | |
| defense-percent, defense-flat | 56, 23 | all sorts | |
| heal | 35 | friendly-target 19, all-allies 12, self 4 | 31 also give a share of the maximum (`maxPercent`) |
| stun-chance | 30 | target 25, all-enemies 5 | always 1 turn |
| summon-friendly | 29 | self | none has a duration |
| incoming-spell-damage-percent | 28 | mostly own side | 14 for one element |
| healing-received-percent | 21 | | |
| next-melee-attack, remove-random-debuff | 13, 13 | self; friendly-target 9, all-allies 3, random-ally 1 | |
| melee-retaliation | 11 | self | |
| instant-death-per-thousand, all-stats-percent | 7, 7 | target; mostly all-enemies | |
| incoming-weapon-damage-percent 4; incoming-spell-miss-chance, incoming-race-damage-percent 3; restore-mana, spell-power-percent 2 | | | |
| once each: stun (on the caster), stat-permanent-percent, defense-permanent-percent, incoming-ranged-armor-percent, incoming-ranged-hit-percent, incoming-spell-damage-from-target-percent, outgoing-attack-damage-percent, unarmed-bonus-damage, flee-disabled, weather-control, weapon-charge-all-enemies, seal-wound, storm-surge | | | |

Nine "Damage" spells have no damage effect: six are next-melee-attack (Knocked, Electrocute, Wounded Claw, Manastrike, 1000 Seagulls, Pierce In), Sudden Heart Attack kills outright, Vulcanic Charge strikes with the weapon, Wheel of the Year changes. No Support spell does direct damage.
Every effect names its recipient, and no spell has the same kind on the same thing twice. Lasting effects: 196 for 2 turns, 60 for 3, 31 for 1, 3 for 4, 2 for 5, 3 for 10 (each ends at the first hit), 15 (the weather).

**Not learnable (7, SP4):**

| Spell | Tier, AP, Mana | Who may cast it |
| --- | --- | --- |
| Summon - Imp Retinue | 3, 3 AP, 40 Mana | anybody who knows it (only enemies do); hidden from the shop and the catalogue |
| Vulcanic Charge | 6, 5 AP | the Vulcanic Ram |
| Thunderbolt of Talos | 4, 4 AP | Tankina, Gorthok |
| Wheel of the Year | 5, 3 AP | Juila; four variants by season |
| Stonecrust | 3, 3 AP | Nygheir |
| War Horn | 2, 2 AP, 0 Mana | Zik Lun |
| Call the Storm | 2, 2 AP | the Apostles of Talos, Tankina |

---

## 2. A spell's numbers on its caster

All of these read "the actor now being asked" through globals; in a battle `withActor(actor, …)` swaps them (RULES-A 2). They are the same outside a battle. Order and rounding matter: **power is never rounded here, Mana is rounded down once at the end.**

### 2.1 Elements (`effectiveSpellElement`, `effectiveSpellElements`, A 2345–2360) [read; the Cultist's ran]

1. The spell's own element; a **summon spell** takes the class's (`summon-spells-treated-as-element`, last wins; Cultist 6: dark).
2. Each class modifier `spell-add-elements` whose `sourceElements` hold that element adds its elements (Avatar 3: any of six elements → all six).
3. A held weapon's `spell-add-element` adds one. **No item has it** (fault 25).
4. Doubles and unknown names fall away; the order stays, the own element first.

In a cast an attuned element (`actor.nextSpellElement`) replaces the whole list (section 12). Two or more elements: the target's **lowest** resistance counts (section 7.2), and every bonus "for element x" that fits any one of them counts once.

### 2.2 Power (`calculateSpellValue`, A 2323–2339) [ran]

```
base  = basePower + primary.multiplier × whole(stat) + secondary.multiplier × whole(stat)
power = (base + artifacts' flat + artifacts' flat for this element/tier + classes' flat)
      × (1 + (artifacts' % + artifacts' % for this element/tier + classes' % + classes' % for an element it has
              + held weapons' % + allies' aura %) / 100)
```

- The stats are `currentStats()`, not the battle's `values()`: they hold gear, classes and timed changes, but **not** auras, the party's bonuses, the Soldier's growth, a Lamia's envy (steps 4–9 of RULES-A 2.1). So a spell can be weaker than the Intelligence shown says (fault 11) [ran].
- No clamp: −100 % and worse make it 0 or negative; the cast holds it at 0 (section 5.4).
- Artifacts (A 554): an effect with an element counts for the spell's **own** element only, `maxTier` for the spell's tier. Weapons (A 1271–1300): `element`, `excludeElement`, `categories` (damage, support, summon), `maxTier`; also only the own element. Classes ask the effective elements.
- `spell-power-flat` of a class exists as a rule, no class has it.
- `alliedSpellPowerPercent` (C 6809) is an enemy's aura for one other enemy. No enemy file has one (fault 25).

### 2.3 Mana (`calculateSpellManaCost`, A 2362–2389) [ran]

```
cost = floor( (manaCost − artifacts' flat − artifacts' flat for element/tier)
            × (1 − (artifacts' % + classes' % + race's % + worn armour's % + held weapons' % + max(0, party's %)) / 100)
            × classes' multiplier ),  at least 0
```

- Everything is a **saving**: +10 is cheaper, −50 dearer. Above 100 % the spell is free. Ran: 100 Mana with the Inkwell Charm (6 %) 94; an Elf (3 %) with the Charm and the Arcane Engine (10 %) 81: percentages add up, they don't multiply. No item takes flat Mana off today. An Elf's 1-Mana spell costs 0.
- Classes: element (any effective one), `maxTier`, `summonOnly`. Race: "all", an element (the one changed for summons), a name's beginning (the Dragon's "Dragonbreath", 80 %). Weapons: as for power, with `minTier`, `summonOnly`. **Worn armour: tiers and `summonOnly`, but not its element or category** (A 1244; latent, no armour has one).
- Party (C 6818): `party-spell-cost-percent` of every living one of the side, oneself too, summed: two Wise Men make 20 %.
- The multiplier (`spell-cost-multiplier`): Mana Overload 2, Lucid Change 0.5; several multiply.
- The cost sees the **changed** element of a summon spell, power sees the own one (artifacts, weapons). Only the Cultist notices: ran, a Fire summon of 100 Mana costs 70 (Dark's 20 with 10 for all) (fault 14).

### 2.4 Action Points (`calculateSpellActionPoints`, A 2391–2407) [read]

1. Start: the spell's own, 3 by default.
2. "Set" effects that fit (element, `summonOnly`): if any is `exact`, the last of those (Grand Demon Summoning: 5, more than before, and the skill itself costs 5); else the smallest of the start and all of them (Double Summon: 2).
3. Add all "flat" ones that fit (Quickened Spell −1, Weightless Casting −1 for Wind, Doubled Spell and Arcane Chorus +2, Magnum Opus −1, Great Mage −1 …). At least 1.

There is no upper bound; a turn has 5 AP plus what classes give.

### 2.5 Words [read]

- Description (A 2438): `[n + X]`, `[X]` and a lone `X` become ⌊n + power⌋ and ⌊power⌋ with ⌊power⌋ of the sheet, not of the cast (no streak, focus, timed bonus).
- Labels: "Fire", "Fire + Water" (all effective elements), "Tier 3", "Tier 10 · Mythical", "Tier unknown"; a stat's name or "None".
- The spell book and the details: TOWERS 5. The picker: TOWERS 5.4; it shows the sheet's cost, not the cast's (GM5 fault 29).

---

## 3. Learning [read; prices and stock ran in TOWERS]

- **Level:** max(1, (tier − 1) × 10) (S 159, T 83, CT 120). It is asked by the shops alone. **Casting never asks** level or tier: a spell taught early, chosen by a class or kept after a level loss is cast at once.
- A Magic Tower teaches 12; one time in ten the last is one from up to 10 levels above, a tier 10 only with a further 3 % (S 128–134). The Institute: 12, never above. The Storm Reliquary: 8 Lightning spells, one in ten above, **without** the 3 % for tier 10 (CT 134; fault 27).
- Price: ⌊silver × (1 − (fitting class discounts + the party's teacher) / 100)⌋, at least 0 (A 2428). The teacher (`party-spell-learning-cost-percent`, Wizard 7: 50) counts only if **another** of the party knows the spell; the largest, not the sum. It works on the spell's own element.
- Class choice (Mage 1, A 5312–5440): 5 random spells of tier 1, not Dark, Blood or Nature, not known; exactly 2 are taken. The companions' copy (CO 449–455) forgets `catalogueAvailable`; none of the hidden ones is tier 1, so nobody saw it.
- Known spells are a list of ids in the order learned, on the hero and on every companion and enemy. Unlearning gives nothing back.
- An **archived spell** (A 3575–3582): one item per spell, "Archived: `Fire Bolt`", rare, not in shops, 1,500 + tier × 250 silver, "Consume to cast … for 1 AP without spending Mana." Section 11.2.

---

## 4. Outside a battle (`useSpell`, A 2615–2649) [ran]

In a battle it goes to the battle (section 5.1). Outside:

1. A creature's spell: "`X` can only be cast by its designated creature".
2. Any effect of these kinds, or for these recipients: "`X` can only be cast during combat": stat-permanent-percent, defense-permanent-percent, summon-friendly, stun, next-melee-attack, remove-random-debuff; all-enemies, friendly-target.
3. Not enough Mana: "Not enough Mana to use `X`".
4. The Mana goes, active skills that last for so many spells end (with `durationSummonSpells` only for a summon spell), "`X` used · `N` Mana spent[ · `Skill` consumed]". **Nothing else happens.**

199 spells pass, 143 of them aimed at an enemy. Among the rest are eleven that heal (Touch Grass, Coagulate, Flame Rebirth on oneself; Reservoir Blessing, Veinward, Ocean's Mercy, Worldbloom, Seraphic Shelter, Elderwood Renewal, Worldheart Bastion, Worldseed Miracle on all allies) and Control Weather.
Ran: Seraphic Shelter took 240 Mana, HP stayed at 10; Control Weather 160 Mana, no weather. An Undead hero may do it too; in battle not. No turn, no time passes. (TOWERS 5.3 says every healing spell is refused: only those for a chosen ally are.)

---

## 5. Casting (`cast(actor, target, spell, weatherChoiceId, options)`, C 4262–4413) [ran]

Only read, not run: a boss's own parts (steps 8, 17, 18), an interceptor or a lich's guard in the redirection, the stage beats.

### 5.1 Who calls it

| From | How |
| --- | --- |
| The picker and the Lament button | `action("spell", id, choice)` (C 4837): only on a controlled turn (the hero's or a companion's; never a summon's, C 93), no open Hellish Rebuke question; the target is the marked one |
| The spell book | `castFromSheet` (C 6902): only on the **hero's** turn, else "Spells can only be cast during your combat turn"; no weather choice, no Lament |
| An archived spell | `useItem` (C 4414): cast with `archivedItem` |
| The AI | `runAiCandidate` (C 6045) with its own weather and Apex choice |
| Not through it | random, copied and started-with spells (section 12), a boss's echoes |

If it gives "no": "This action is unavailable. Check your AP, Mana, Ki, target, and the selected ability."

### 5.2 What is asked first, in this order

1. A spell with seasons becomes its variant of the battle's season, or the first one if the caster has none (C 4257). Its name is "Wheel of the Year: Summer".
2. "spell" is allowed (`actionAllowed`, C 320: not an Undead unless `unlivingCaster`; not under a class's restriction), an archived one also needs "item"; the creature fits (`casterAllowed`); the spell is known (not asked for an archived one).
3. An enemy's own limit on summons (`aiSummonCondition`; unused).
4. Golden Apex's form (dead, section 11.3).
5. Lament's second target (section 11.1).
6. **The target is redirected** if the spell needs an enemy (`redirectedGuardTarget`, C 2419; RULES-B 1.6): the taunter with most Armor by its chance, one draw; then a lich's guard, then a sworn guardian (certain), then the likeliest interceptor, one draw. Then the same for the second target. These draw and write into the log.
7. The effects are usable (`effectsUsable`, C 2855: a known kind, a finite amount or "power", an existing stat, whole durations for summons …; **one bad effect refuses the whole spell**, an empty list too); the target is a possible opponent; a friendly target lives and is of one's side; each summon's creature is known, under its limit, and a body is there if one is needed.
8. Mana for the cost, then Action Points.

"Needs an enemy" (`requiresEnemyTarget`, C 4041): any effect for `target`; damage for anything but all-enemies and self; a stun, a stun's chance or an instant death not for self or a whole side.
Refused at 7 or 8 the redirection has already drawn and spoken: with no Mana "Enemy 2 draws You's attention." (GM5 fault 18; the port refuses first).

### 5.3 The streak

`actor.lastSpellId` and `spellCastStreak`. If the last spell cast in this battle was the same, the streak counts, else 0. `successiveCastDamagePercent` and `successiveCastManaPercent` of the spell's effects (the largest) times the streak. Ran with +30 % and +50 %: Mana 20, 30, 40, damage 100, 130, 160.
Attacks, items and turns between don't break it; another spell does, also an archived or random one. A cast stopped by Countercast sets the last spell but not the streak.
The draft keeps it: "Each cast in a row (yours, without another spell between)" (`Batch-03-Water.md` 122).

### 5.4 The cost and the power of this cast

```
cost  = floor( sheet cost × (1 − lasting spell-cost % / 100) × (1 + streak × mana% / 100) × (1.5 with Lament) ),  ≥ 0;  archived: 0
AP    = the sheet's (2.4);  archived: 1
power = floor( sheet power × (1 + (lasting spell-power % + storm charges × their %) / 100) × (1 + streak × damage% / 100)
             × focus × (1 − first "next spell weaker" / 100) ),  ≥ 0
```

- "Lasting" (`timedSpellPercent`, C 2838): effects on the caster, potions, spells, weather, whose elements fit (`effectMatchesElement`, C 2832: at least one of the named, none of the excluded). They multiply with the sheet's sum, they aren't added to it.
- Rounded down twice for the cost: 17 on the sheet, with Lament 25.
- Focus (C 1760): 1 + the `offensePowerPercent` of every active skill; for blows and spells alike.
- "Next spell weaker" (`next-spell-penalty`): Null Strike 25, Mute Sigil 40. The **first** one on the caster counts and is used up, by any spell, also one without power. Several wait their turn.
- A power bonus the spell itself gives counts from the next cast on.

### 5.5 What happens, in order

| | Step | Draws | Log |
| --- | --- | --- | --- |
| 1 | AP are paid, `actionSerial` + 1 | | |
| 2 | A damaging spell lets the Seventh Cycle's charges go: one factor for the whole action, every target and repetition | | "You releases `Seventh Cycle`: +`40`% damage (`4` charges)." |
| 3 | Echo Bell, if the cost is over 0 and it isn't archived; else the Mana is paid | 1 per bell | "`Echo Bell` rings: `Fire Bolt` costs no Mana." |
| 4 | The attuned element and the "weaker" mark are used up | | |
| 5 | The turn's record (`recordTurnAction`, C 1704): last action "spell" (archived: "item"), count, Mana spent = **the cost**, also if the bell rang; a Diviner's guess is settled | | the guess's line |
| 6 | The stage hears of it: category summon, offensive or support; area; elements; tier | | |
| 7 | | | own side: "You casts `Fire Bolt` (`12` Mana, `3` AP)." or "You uses `Archived: …` to cast …"; an enemy: "`Enemy 1` casts a spell." |
| 8 | A season's spell turns the season | | "`Juila` turns the `Wheel of the Year: Summer`!" |
| 9 | An enemy's spell is noted if somebody living of the party has Field Notes | | |
| 10 | **Countercast** (Spellbreaker 3): the target of a spell that needs an enemy, guarding, once per its own turn: 25 % that the spell ends here. Cost stays paid | 1 | "`Enemy 1` interrupts You's spell while Guarding." |
| 11 | How often: 1 + the `repeat-spell` of active skills that fit the spell. How many summons more | | |
| 12 | The Tier 10 scene (classic view only) | | |
| 13 | **Impshield:** every hostile who would be struck rolls once per cast, the first of its items that fits an element. Whoever drinks the spell gets nothing of it, also no repetition, and as much Mana as it **cost** | 1 each who wears one | "`Impshield` absorbs `Dark Bolt` and restores `26` Mana to …" |
| 14 | For each repetition: one roll whether it **misses the single target** (section 6). A miss skips every effect of that repetition, also those on the caster. Else all effects (section 6), under the name "`X` (repeat)" from the second on: so a **lasting bonus counts twice** (fault 28) | 1 per repetition | "`Fire Bolt` misses Enemy 1." ("(repeat)" from the second) |
| 15 | Lament's second target (11.1) | | "Lament carries `Fire Bolt` to Enemy 2." |
| 16 | **Forked Lightning Rod:** if damage was done, one random living enemy (not an object) that the spell didn't strike takes ⌊the largest damage × 25 %⌋ as a spell hit of its elements, only lowered by its own defences | 1 | "`Forked Lightning Rod`: the spell forks to Enemy 1 for 25 damage." |
| 17 | A boss's dream law may echo the damage at part of the power (GM13) | | "`X` echoes through the dream." |
| 18 | The last spell is noted; a Lightning spell feeds a boss's storm by 1, + the spell's `storm-surge` | | |
| 19 | **Storm Rhythm** (Stormcaller 3): a Wind or Lightning spell (own element) after the other one: +1 charge, at most 20; after the same: 0. Each charge 5 % spell power, from the next cast on | | |
| 20 | The streak + 1 | | |
| 21 | A summon spell: the count of summon spells (all, by element, by spell) goes up by the repetitions; skills "for so many summon spells" are used up by 1 | | |
| 22 | **Sorcery Point** (Sorcerer 3): + the repetitions | | "You gains 1 Sorcery Point (3)." |
| 23 | Skills "for so many spells" that fit are used up by 1 | | |

The draws of a plain spell at one enemy: taunt, interception (if somebody can), Echo Bell (if worn), the miss, then what the effects draw. Not wearing or having something draws nothing. A chance of 0 % or 100 % still draws where it is asked, so the miss roll is always one draw. (`rules.roll`: `random() × 100 < chance`.)

At the turn's end **Pure Spells** (Spellcaster 7, C 1726) gives back ⌊25 % of the Mana of the turn's spells⌋ if the turn had exactly one action and it was a spell.

---

## 6. What the effects do (`applyEffects`, C 4069–4255) [ran unless marked]

The effects run in the order of the data, each over all its recipients. `amount` is the cast's power if it says "power", else its number, + `flatAmount`. RULES-B 1.1–1.5 has this function for items as well; here what matters to spells.

**Recipients** (C 4024): `target`, `friendly-target` = the chosen one; `all-enemies` = who can be chosen now (`opponents`: without those behind their living summon, or outside a duel); `all-allies` = the living of one's side with summons; `all-combatants`; `random-ally` = a new draw for **each effect**; anything else, also none = **the caster**.
So a damage effect without a recipient, the default of a "Damage" spell without effects (C 2822) too, strikes the caster [ran]. No data has it (fault 17).

**Missing** (`spellMissChanceAgainst`, C 2842) = clamp(sum of: lasting `spell-miss-chance` on the caster that fits the element [the Thunderstorm's 10] + the target's race (Harpy 5) + `incoming-spell-miss-chance` on the target, 0–100). Asked only against enemies:

| | One target | All enemies |
| --- | --- | --- |
| When | once per repetition, before anything | each enemy anew, for **each damage effect** |
| What a miss stops | everything the spell does, also for the caster and allies | only that damage |
| Lowered stats, stuns | gone with the miss | **land also on whoever was missed** (faults 2, 3) |
| A chance bound to an element | right | wrong: the elements get lost, so the Thunderstorm's 10 % also hits Lightning (fault 1) |

Ran, two enemies, damage + a weakness + a stun's chance: draws miss 1, miss 2, stun 1, stun 2. Accuracy and Evasion never matter, there is no critical (SP20 keeps it).

| Kind | What exactly |
| --- | --- |
| **damage** | section 7 with `amount × (1 + raceDamagePercent / 100 if the target is of a named race)`. Then: life-steal ⌊damage × share⌋ through all healing rules (an enemy's a fifth), not for an Undead; Mana siphon: min(the target's Mana, ⌊damage × %⌋) from it to the caster; the Siren's 20 % burns Mana. "Damage" is what was left after barriers. `armorPiercePercent` is handed on and **does nothing**, for spells ignore Armor (fault 9) |
| **heal**, **restore-mana** | ⌊amount + maximum × maxPercent / 100⌋ × (1 + the target's healing received, less the worst poison's penalty, + Red Triage if the healer is below half and it is another), then healing rules (an enemy gets a **fifth**; Mana whole). Over-healing wards with Overflow Ward |
| **stun** | certain, on all recipients: replaces any stun; "resists" if immune |
| **stun-chance** | draws first, asks immunity after; 1 turn always, whatever `durationTurns` says |
| **stat-, all-stats-, defense-…, incoming-…, outgoing-…, spell-power-, healing-received-percent** | `applyTimedEffects` (C 4492): key = source + kind + target + elements, so the same spell renews and never adds (but its repetition, which has another name, does: +50 % Speed cast doubled gave +100 %, 49 → 98); refused by an immunity if it harms; ends as the bearer's own turn `now + duration` begins (the port counts whole turns: GM5-16). "`Enemy 1` gains `X` for 2 turns." |
| **remove-random-debuff** | all-allies: each one; else one of the recipients drawn (random-ally: only among those who have one), then one of its harmful effects drawn (`isRemovableDebuff`, C 3993: shorter than the other list, GM5 fault 9). A line also if there is none |
| **next-melee-attack** | on the caster until the next melee hit lands: more damage of its element (resisted, never critical, **a spell's for resistance**, a melee hit's for the rest), life-steal, a lowered stat, a stun's chance with its own turns (C 2391). The same spell twice is one; two different ones both act |
| **melee-retaliation** | 2–3 turns: whoever's melee hit lands takes the power in that element |
| **instant-death-per-thousand** | `random × 1000 < amount`: HP 0; an Undead may still save itself; asks **no** immunity and no boss (fault 8). "`X` instantly defeats …" or "… resists `X`." |
| **summon-friendly**, **weather-control** | sections 9, 10 |
| **weapon-charge-all-enemies** | a real weapon attack on every enemy, each guarded anew, with weapon triggers, + ⌊weapon power × amount %⌋ of the element on those hit and alive. Ends "for so many attacks" skills |
| **seal-wound**, **storm-surge**, **root-ap** | bosses' (GM13); root-ap: so many AP less at the next turn, the largest |
| **traps, cure, poison-dot, barrier-percent** | items' (GM5 done); no old spell |

**Effects on the fallen.** Damage first, then a weakness or a stun: they are put on the enemy the damage has just killed, with a line (GM5 fault 15; GM5-7 ends it). "`Enemy 1` falls" stands before "deals 100 fire damage" [ran].
**A caster who falls** by a reflection in the middle goes on with the rest, and the spell's own heal raises them again: ran, 1 HP, the Hexbane Coat turned damage back, "You falls.", "You restores 50 HP", 50 HP (GM5-7 ends that too).
**A repetition on the fallen** says "`Enemy 1` falls." a second time and "(repeat) deals 0"; the kill is credited once (`defeatCredited`, C 1934).

---

## 7. How large a spell's damage is (`hurt`, C 2110–2266) [read; 7.2's numbers, race bonus, prism, Stormcatcher, Hexbane, the fork ran]

RULES-A 4.5 has the function whole. For a spell:

### 7.1 The power against this target

`power × race bonus × charges × (1 + the phase's spell damage %) × (1 + a hunter's mark %) × (1 + a tactical mark %) × (1 + % against its class or race) × (1 + S / 100) × (1 + World Ender %) × (1 + elite potions % if it is elite)`, where S is the **sum** of:
all outgoing damage of classes; `spell-damage-percent` of classes that fits any of its elements; Joker's luck (a draw); "untouched" bonuses; against a foe low on HP; against a stunned or hunted one; Battle Standards; artifacts' damage; First Light Pin (first damaging action, all its targets).

### 7.2 Resistance (`resistance`, C 1808–1836)

For each element: own + worn armour + held weapons + artifacts + lasting ward potions + classes, **and for spells minus** what race, classes and lasting effects say of "spell damage taken" (Demon Holy +80, Dark −100; Elemental −50 for all …). Then the lowest of the elements. `floor(power × (1 − clamp(R, −100, 100) / 100))`, at least 1 if any power is left. Armor plays no part.
Power 101 against R: 0 → 101, 50 → 50, 100 or 150 → 0, −50 → 151, −100 or −200 → 202. Two elements with 80 and −4: −4 counts.

### 7.3 What the target makes of it (`incomingDamageFactor`, C 1870–1910)

`max(0, 1 + P / 100) × (1 − missing-HP ward / 100)` (× a core's protection), rounded down once more, so 1 can become 0 (GM5 fault 13). P sums:

- classes' damage taken, by class and race of the attacker; stance bonuses; armour against the attacker's race; lasting "damage taken"; the caster's own lasting "damage dealt"; the team's shields (they never worked: GM5 fault 1);
- for spells: of worn armour's "spell damage taken" only the **lowest**, artifacts' and weapons' all added; Sorcery Points −1 % for every 2 (C 1887, no limit).
- The Soulbound Barrier: 50 % less at full HP, one point less for every 2 % missing.

Then Discipline Training (Monk 8): one draw, 10 % that 20 % less comes through.

### 7.4 What follows, in order

Spell Rune Trap (turns part back) → barrier, first-hit guard, death saves → First Light spent → **Stormcatcher Coil** 4 % of maximum Mana → **Hexbane Coat** 25 % back as a spell of the same elements against the caster's defences, never twice → **Bloodmoon Chalice** 10 % heals the caster → the fork's note → **Transformer**: by a spell of a tier, not only Basic: all stats +10 % × tier for 3 turns, the larger stays →
the last element that hurt the target (for attuning) → Arcane Intake 20 % as Mana (Fire, Water, Lightning, Ice, Earth, Wind only) → Reflective Veil 15 % back, past resistances → World Saver, World Ender → tactical mark → effects "for one hit" used up → the fall → Sentry Trap → control traps, also if a barrier took all → mirror scales and rebounds of bosses.

**Golden Apex** (`prism-basic-damage`): Basic damage alone is split in four quarters, one Basic, three of random other elements, each resisted and rounded by itself.

---

## 8. Around a spell: runes, casters, the weapon [read]

**A spell never reads a rune.** Staffs and wands have no rune slots at all (F 420, 448); a sword's elemental rune changes neither a spell's element nor its power. Nothing of a weapon's power, Accuracy, critical chance or Armor Pierce reaches a spell, except in next-melee-attack and weapon-charge.
What a held weapon gives is a list of "cost" and "power" effects with element, exception and category, forged from its parts (F 667–710). Two one-handed ones both count, a two-handed one once.

| Part | Numbers (percent; "off." = Damage spells) |
| --- | --- |
| Base | staff power 7, wand 3 |
| Maker (F 37–66) | Institute cost 10; Church power 5; Dwarven off. cost 15; Elven support cost 15; Hellmade off. power 5, cost 8; Abyss summon cost 20; Vampiric off. power 8, cost −8 (dearer) but for Blood +8; Hearthforge cost 5, power 3 |
| Handle (F ≈ 123–140) | Oakwood cost 1 … Star Metal cost 10, power 15; Lifetree cost 30; Mythilium cost 15, power 15; Foundationbark summon cost 20, off. power 3; Moonstone support and summon cost 7 |
| Jewel (staff), gem (wand) (F ≈ 141–157) | cost, or power, of its element 5, 10, 20 by grade |
| Ink (staff) | cost of its element 15 |
| Weapon materials (F 650) | cost: Manic Oak 2, Lumium, Hellstone, Elven Greatwood, Woven Mana 3, Star Metal 4, Lifetree 6; the main part twice |
| Armour materials (F 1072) | cost: Lumium, Velvet 2, Magithread 3, Institute, Woven Mana 5; the main part twice |

GM3 has all of it as items; no rule reads it for a spell yet (section 18).

---

## 9. Summoning (`summonFriendly`, C 2896–2956) [ran unless marked]

1. No, if: the creature is unknown (id or name), 100 fighters are there, `maxActive` living ones of that kind stand on the **side** (whoever called them), or a body is needed and none lies there.
2. A body (C 2852): the first fallen of the other side not used, not the hero, a companion or an object. It leaves the battle: "`Call of the Dead` consumes `Enemy 1`."
3. Id `summon-N`; "Bear", "Bear 2"; turn meter 0, turn 0, no effects (so no weather, GM5 fault 14). It is **armed** like any enemy (draws of the forge). An enemy's summon also grows hide and Limitless scaling.
4. Every stat ⌊× (1 + (classes' + the spell's `summonBaseStatsPercent`) / 100)⌋.
5. Max HP = ⌊HP × (1 + summonMaxHpPercent / 100) × (1 + Staff of the Guild 40 %) × strength⌋, at least 1; max Mana ⌊× (1 + 40 %)⌋; both full. **Fixed from then on:** a later Vitality change doesn't alter them.
6. Damage: Staff of the Guild +30 %, `summonAttackDamagePercent` (weapon attacks only), both endless.
7. "You summons Bear[ for N turns] with `Summon - Bear`."

- **The spell's power changes nothing** of a summon in the old game. In the port HP and damage grow with it (SP29).
- Its skills start inactive; its own passives work; it may cast the spells it knows. A few numbers of the enemy file aren't carried over: its own attack element, its auras, a core's protection.
- **Who plays it:** the AI, on the hero's side too. It is a full fighter: turns, targets, falls (no EXP, no loot).
- **Lifetime** (C 1245): with `durationTurns` N it acts on its turns 1 to N and leaves as N + 1 begins: "`Bear` returns from where it was summoned." Counted as a loss for "when a summon falls" passives. No old spell sets it.
- When its caller falls it stays [read]. A second cast at the limit is refused before paying ("Summon already active").
- Classes: `additional-summon-count` +1 (Grand Demon Summoning) doesn't pass `maxActive`: each arrival asks the limit again. Ran: limit 1, one bear for 5 AP and no word why; limit 2, two. All but two summon spells have 1, so the skill does nothing for them (fault 29).
- A summoned **Undead can't cast** what its file knows: the Pale Monarch, the dearest summon (tier 9, 250 Mana), has 20 spells and never casts one (ran; fault 21).
- Skills that summon (Lich 5, Necromancer 3 and 9) use the same function. A summoner of Summoner 3 can't be chosen while a summon of theirs lives (`untargetable-while-own-summon-alive`, C 68); the port has no such rule yet (COMBAT 1640).

29 spells: `maxActive` 1 but for the Imp Retinue (3 at once, 4 at most) and War Horn (2); extra HP on 10, extra damage on 7.

---

## 10. Weather by a spell (`applyWeather`, C 4058–4068) [ran]

- The choice by id; none or an unknown one: **the first** (Torrential Rain). So Control Weather from the spell book, from an archived item or at random never asks (fault 5).
- All weather effects go from everybody, the new one's are put on each living fighter for 15 of its **own** turns, unpreventable, unremovable. `battle.weather` = id, name, who; it is never cleared as the turns end. "You changes the weather to Blizzard with Control Weather."
- The five: Torrential Rain: Fire spells −80 on resistance terms, ranged hit chance −70, Water and Wind spells **60 % cheaper**. Blizzard: all but Ice 50 % dearer, melee hit chance −50 %, Dexterity and Speed −50 %. Drought: Armor and Evasion −40 %, Earth and Fire power +20, Water and Ice −30. Sunny Day: nothing. Thunderstorm: Lightning power +10, 15 % cheaper; 10 % of all others miss.
- The picker lists them with raw kind names ("spell cost percent +60%"), "No combat modifiers." for Sunny Day.

All of it is replaced: every event of the shared list, as `BattleWeather`, its own turns, on the map too (WX4, WX6, WX10; COMBAT step A7).

---

## 11. Special ways to cast

### 11.1 Lament's second target (C 4046–4052, 4276–4282, 4353–4366; M19, M20) [ran]

- The wand's effect `extra-target-spell` 50. A spell is **eligible** if it has an effect for `target` or `friendly-target` (or damage without a recipient) and none for a whole side or a random ally: 175 old spells.
- The second: another one, living, that could be chosen too (enemy) or is of one's side. Not with an archived spell. The first can be oneself.
- Mana × 1.5, rounded down after everything else. AP the same.
- After all repetitions on the first: "Lament carries `X` to Enemy 2.", its own Impshield roll, its own miss per repetition ("`X` (Lament) misses Enemy 2."), and **only the effects aimed at a target**: what the spell does for the caster comes once. If the first was missed, the second is still tried.
- The fork counts both as struck. Feeding a storm, streak, points, used-up skills: once.
- **The AI never uses it**, for any side (RULES-B 2.6).
- The way: the button "Lament: +1 target (+50% Mana)" → "Lament: choose a second target for `X` (Escape cancels)." → a click casts; Escape: "Lament cancelled."; greyed: "No second target". Any other action forgets it.

### 11.2 Archived spells (C 4414–4422, 1454–1471) [ran]

- 1 AP as an **item**, no Mana, no knowledge needed; full power by the user's own numbers. It counts as "item" for the turn (Pure Spells no, Diviner "item"), yet as a spell for streak, Sorcery Points, used-up skills, Field Notes of the other side, traps, the summon count.
- Cannot ring the Echo Bell, take Lament or choose the weather. An Undead can't use it. Clear Preparation and the like may keep the item (one draw).
- **Field Notes** (Archivist 3): after a victory a list of the enemies' spells seen, up to the best tier one knows, in a plain `prompt`; one item is made. It also offers spells only a boss may cast: that item can never be used (fault 20). "Seen" is each enemy cast, also an interrupted one.
- The new Archivist makes scrolls of them (GM8, `Class-Rework-Features.md` 1056–1066).

### 11.3 Golden Apex's choice: dead code [read]

`golden-apex-choice` (Starlit Sweep: all enemies, +35 %; Unbound Zenith: ×2, nothing lowers it) is asked in 14 places and **no item has it**: the staff has `prism-basic-damage` now. Not to be ported.

---

## 12. Class skills that are spells or change the next one [read, what ran is marked]

| Rule | Old class | Exactly |
| --- | --- | --- |
| `repeat-spell` | Doubled Spell (+2 AP, once more), Arcane Chorus (+2 AP, −40 % power, twice more), Sovereign Tide (Water +25 %, once), Arcane Echo (Basic +20 %, twice) | one payment, one Impshield roll, a miss roll each time; the repeats go to the same target; a fallen one is struck on [ran] |
| `cast-random-spell` | Wild Thesis, once a battle, 0 AP (C 4527) | one of **all** spells up to the highest tier known that is usable and whose creature fits, hidden ones too; no Mana; friendly → oneself, hostile → the marked one or the first, redirected; power without lasting bonuses, focus, streak; one miss roll; the first weather; no Impshield, no fork, no Echo Bell, no storm; becomes the last spell with streak 1; +1 point, +1 summon spell [ran] |
| `copy-enemy-spell` | Open Ledger 70 %, Spell Mirror 75 % | the target's last spell with one's own numbers × %; needs that there is one; works for a boss's own spell; hostile at that enemy, friendly on oneself; **a single-target copy can't miss** (100 % miss chance: it hit), an area one rolls; the spell's own element; the last spell isn't changed [ran] |
| `attune-last-hit-element` | Siphon Charge | the next spell takes the element that last hurt one, instead of all its own; used up by any cast. For cost and power the spell keeps its own. Ran: a Water spell attuned to Ice did 0 to somebody proof against Ice, the next one Water again. Refused if nothing has hurt one yet |
| `mute-next-spell-percent`, `null-next-spell-percent` | Mute Sigil 40, Null Strike 25 | section 5.4 |
| `stormburst` | Stormburst | 10 damage per charge of Wind/Lightning, the lower resistance, to every enemy, as a spell; every ally's meter +60 per charge; charges 0. No line says the damage [ran] |
| Sorcery skills | Sorcerer | `requiredSorceryPoints`; all points → 5 damage each as a spell of the skill's element at the target. Ran: Sorcery Blast, 30 points, 150 Basic |
| `sunflare` | Sunflare | 30 Holy by day (6 to 18), 15 by night, to every enemy, as a spell; no line says the damage [ran] |
| `persistent-summon` | Bound Familiar (C 6538) | at the battle's start the bound (or most cast) summon comes, for 5 % of maximum HP as Dark damage (ran: 356 → 339, no line says it), all its stats + 2 % per victory up to 20; before "Combat begins" |
| `combat-start-random-summon-spell` | Void Tear | one random known Dark summon spell up to tier 3, free; by the spell's own element, not the one the Cultist gives it [ran] |
| `single-spell-turn-mana-refund-percent` | Pure Spells | section 5.5 |
| `guard-spell-interrupt-percent` | Countercast | section 5.5; never against an area spell |

Skills "for so many spells" (`durationSpells`; `requiredSpellElement(s)`) are used up by a fitting cast, by a miss and by an interruption too, not by a refused cast.

---

## 13. Everything that changes a spell

**Races.** Elf, Dark Elf: 3 % cheaper. Dragon: "Dragonbreath" spells 80 % cheaper, spells −30 %. Dryad: Nature power +20 %, Nature taken −50. Siren: burns 20 % of its spell damage as Mana. Harpy: spells miss it 5 %. **Undead: no spells, no healing**, a save from death that Holy, Nature and Blood ignore.
Taken: Impid Holy +50; Demon Holy +80, Dark −100; Devil Holy +60; Elemental all −50; Treant Nature −50, Fire +50; Merfolk Water −20, Fire +10.

**Artifacts** (all percentages). Cheaper: Inkwell Charm 6, Moonwell Pendant 4 (maximum Mana +20), Arcane Engine 10 (power 8), Crown of the Archmagus 15 (power 25, maximum Mana +20). Power: Spark Coil 6, Archmage's Lodestone 16 (Intelligence +10). Echo Bell 10 % free. Forked Rod 25 %. Stormcatcher 4 %. Chalice 10 %. First Light Pin 20 %. Spellward Mirror, Aegis Medallion −10 % taken. Starfall Orb 15 Holy.
Titanfall calls its golem below half HP. A relic set's +10 % reaches stats only, not these.

**Masterworks.** Hellish Rebuke: Fire 20 % cheaper, 20 % Fire back for 50 Mana. Golden Apex: the prism. Staff of the Guild: summons 10 % cheaper, stronger (section 9). Lament. Plasma Blade: a wand and a blade. Kugelblitz: the struck one's spells cost 50 % more for a turn. Impshield 5 % (Dark). Rootbark: summer power +10, winter spells −15 taken. Stormhide Cuirass: Lightning −50. Hexbane Coat: −10, 25 % back. Soulbound Barrier. Transformer. Seventh Cycle. Doctor's Orders: healing.

**Consumables.** Mindspark, Arcane, Sorcerer's, Archmage's potion: spell power +10, 20, 30, 30 (the last 25 % cheaper) for 3 turns. Spellward −15 taken, Wraithstep 15 % miss, Enfeebling Vial −15 power, Mana potions, ward potions (resistance), Spell Rune Trap, Frost Glyph.

**Classes.** All kinds and their numbers of today, for scale. The classes themselves are remade (GM8); the kinds are what GM7 must offer.

| Kind | Ranks that have it | Range |
| --- | --- | --- |
| spell-cost-percent | 55 | 5–20 lasting, 30 and 50 for one element or summons; 15–50 in skills, 80 Joker, 100 the two summon skills; −20 Voltaic Overcharge; 37 by element, 9 for summons only, 1 by tier |
| spell-power-percent | 66 | 5–25 lasting; 20–60 in skills; 100 Mana Overload; −40 Arcane Chorus; 56 by element |
| spell-damage-percent | 17 | 5–20; −65 Joker; 15 by element |
| spell-action-points-flat, -set | 10, 2 | −1, +2; 2, exactly 5 |
| spell-cost-multiplier | 2 | 2, 0.5 |
| party-spell-cost-percent | 2 | 10 |
| daylight-spell-cost-, -power-percent | 1, 1 (Holy) | 10 by day, 5 by night; 15 and 5 |
| incoming-spell-damage-percent | 19 | −5 to −30; +10 and +20 as a price |
| spell-learning-cost-percent, party-…, choose-random-spells | 25, 1, 1 | 5–50; GM8, but the towers need the price |
| summon-base-stats-percent | 9 | 10–20 |
| repeat-spell | 4 | once or twice more |
| additional-summon-count, summon-spells-treated-as-element, spell-add-elements, storm-alternation-charge, sorcery-point-on-spell, single-spell-turn-mana-refund-percent, guard-spell-interrupt-percent, archive-enemy-spells, copy-enemy-spell (2), cast-random-spell, mute-, null-next-spell-percent, mana-from-elemental-spell-damage, reflect-spell-damage-percent, incoming-spell-extra-reduction-chance, incoming-spell-damage-percent-per-sorcery-points | 1 each | section 12, 7 |
| requirements: known-spells (21), known-spell-count (5, one with a highest), known-summon-spells (2), forbidden-known-spells (2), summon-spells-used (3), same-summon-casts (1) | | GM8; they need the known spells and the counts of section 5.5, step 21 |

**Bosses.** Tankina's phase: spell damage +30 %. Phases can teach spells. A lich's phylactery: spell power −20 % (the drafts of GM13).

---

## 14. The AI and spells (C 5045–5383, `combat-ai.js`) [read; the ranking ran in RULES-B 2.7]

RULES-B 2.3–2.10 has every formula. In short:

1. **Candidates** (C 5360): every known spell that is allowed, usable, payable in AP and Mana, under its summon limits; × every possible target; × every weather. Area, self and support-for-all spells have the caster as target. A spell that needs an enemy **and** a friend is never tried.
2. **Worth** = the sum over the effects: damage that lands × 4 + chance to kill × 34 + the target's threat × 0.25; healing × (1.6 … 4.2, more when low) + 18 below 30 %; Mana × (0.65 … 1.85) × (0.35 for one without spells); a stun: threat + 1.5 × its AP, × chance; a summon: (18 + 4 × level) × count × its bonuses / (1 + 0.65 × (own summons − 1)); lasting effects: amount × turns (at most 5) × a weight; instant death: HP × p × 3; weather: the change for all, own side less the other.
3. **Score** = worth / AP − cost / max Mana × 12 × (0.35 … 1.1, more when low).
4. **Ranking** (`combat-ai.js` 39): the intention (survive, finish, rescue, recover, support, pressure, focus); a repeated spell is worth less if there is something else; dear spells less; a kill × 1.5; a look at what fits into the rest of the turn. No randomness.

What it doesn't see, for GM7 to mend by GM5-12 ("They decide with the real numbers"): area spells never count as aimed at anybody, so no focus, no × 1.5 for a kill (RULES-B fault 37); a change of Mind or Vitality worth 0 (GM5 fault 22; 17 old spells); seal-wound, storm-surge, root-ap 0; Lament never; an archived Control Weather 0.
The AI meditates only if it knows a spell that this would make payable.

**Cost.** Every spell × target × choice is scored, without a cap; an enemy knows 8 spells on average, at most 33. The old check asked for under a second a choice (`combat-performance.cjs`). The port tries the real rules on a copy instead (COMBAT A10), 2.4 ms a choice so far without spells: this will be GM7's main cost.

---

## 15. Companions, enemies, summons as casters

- **Companions** [read]: the same rules in full, played by the player on their turns; their own classes, gear, streak, points. The spell book's cast is for the hero alone. They learn at the tower where the party stands, from the hero's purse with their own discounts (CO 135, 481); level isn't asked (TOWERS 6).
- **Summons** [read]: cast by the AI what their file knows, with their own Mana (full at arrival).
- **Enemies** [ran]: 174 files, 92 know spells, 1 to 33, 7.9 on average, 275 different ones; 506 times Damage, 38 summons, 179 other. 22 are above the level a hero would need. Their log line hides the spell's name, the next line tells it.
- An enemy's healing, life-steal too, gives **a fifth**; to an enemy's allies as well. A heal of 18 gives 3.
- **Undead enemies can't cast.** 16 know spells; only the Ancient Lich Ool has `unlivingCaster`. The others never use one: blood-exile 12 spells, bloodrock-sentinel 11, bloodsand-vampire 5, bloodstone-reaver 2, crimson-vampire-knight 11, duskpine-wraith 11, dust-revenant 5, gravebound-legionnaire 10, nightwood-vampire 17, nocturne-castellan 12, pale-monarch 20, sand-wraith 4, sanguine-oracle 11, vampire-hexer 10, vampire-stalker 5 (fault 21). The same holds for a summoned Pale Monarch.
- Only Ool begins with summons (3 legionnaires, by the same function, without a cast). Ji'ruan's four Void Imps come by his spells.

---

## 16. Words of the battle [read; TOWERS 5 has the windows]

Picker: "Choose a spell"; "`5` AP remaining · `120` Mana · `Goblin` targeted" or "No target"; "`36` Mana · `3` AP"; **Cast**; why not: "No usable effect", "Choose an enemy", "Choose yourself or an ally", "No defeated enemy", "Summon already active", "Not enough AP", "Not enough Mana" (this order, the first that fits); empty "No spells learned yet."
The rules text in the battle (HTML 607) says "Spells always hit": wrong already, and to be corrected (COMBAT 407).
Log lines: "You casts", "Enemy 1 gains … for 1 turns", are mended by GM5-14.

---

## 17. Faults

New here unless a GM5 number stands beside it. "Settled" = a decision already covers it.

| | What happens | Scenario | Seen | Settled by |
| --- | --- | --- | --- | --- |
| 1 | An area spell loses its elements when it asks whether it misses | Thunderstorm: 10 % of "all but Lightning" miss; a Lightning spell at one enemy never, one at all enemies does (C 4118 passes a list inside a list) | ran | the old weather goes; the port asks per spell |
| 2 | An area spell that misses an enemy still weakens and stuns it | "`X` misses Enemy 1.", then "Enemy 1 gains `X` for 2 turns." | ran | in part: a status comes by `StrikeOne` after a hit. Other effects: question 1 |
| 3 | A miss of a single-target spell also takes what it does for the caster and allies; an area spell's doesn't | strike and "+20 % Armor on you": missed, no Armor | ran | question 1 |
| 4 | "Use" outside a battle takes Mana for nothing | Seraphic Shelter: 240 Mana, HP 10 → 10 | ran | TOWERS question 1 |
| 5 | Control Weather from the spell book or an archived item is always Torrential Rain | nobody is asked | ran | the port has one picker |
| 6 | Pure Spells pays back Mana that Echo Bell saved | 40 Mana spell, bell rings: 0 paid, 10 back; the log still says "(40 Mana, 3 AP)" | ran | |
| 7 | The Impshield gives Mana nobody paid | the caster's bell rings: 0 paid, the wearer still gets the cost. (An archived spell costs 0 and gives 0) | ran | |
| 8 | An instant death kills a boss outright | Ji'ruan with 431 HP; no "falls", no credit; at a phase's floor the log says "instantly defeats" though he stands | ran | SP46, GM5-7, GM5 fault 6 |
| 9 | "Ignores N % of Armor" on seven spells does nothing | Lightning Spear 50, Piercing Blood 70, Arcane Lance 30, Hemorrhage Lance 70, Mountain Crusher 60, Void Lance 35, Heartpiercer 80 | ran | the drafts have Resistance penetration |
| 10 | A repeated spell strikes on after the target has fallen | Doubled Spell: the first kills, then "Enemy 1 falls." again and "(repeat) deals 0"; the other enemy stands unhurt | ran | GM5-7 (nothing happens to the fallen); where the rest goes: question 2 |
| 11 | A spell's power doesn't count bonuses from allies, auras, the Soldier's growth | Soldier at turn 5, Intelligence 41 → 48 shown: power stays 41. A potion's +50 % counts | ran | GM5-5 mended it for weapons and gives the principle: what you see is what strikes. For spells it means the battle's attributes (`ValuesOf`) |
| 12 | A refused cast draws and says who drew it | no Mana: "Enemy 2 draws You's attention." | ran | GM5 fault 18 |
| 13 | The effects of a spell land on whom it has just killed | weakness and stun after "falls" | ran | GM5-7 |
| 14 | A Cultist's summon spells cost as Dark but have the power of their own element from gear | a Fire summon costs 70 as Dark; a staff's "Fire power" still counts for it | cost ran, power read | power of a summon spell comes only now (SP29); one element for both |
| 15 | The picker greys out by the sheet's cost, not the cast's | cost 5 by a potion, 10 asked | GM5 | GM5 fault 29 |
| 16 | A stun of 1 turn ends a longer one; a stun's chance is drawn on the immune | | GM5 | GM5-8 |
| 17 | A damage effect without a recipient strikes its caster, and nothing absorbs it | the default for a Damage spell without effects | ran | the record must name the recipient |
| 18 | One wrong effect makes a spell uncastable without a word | "No usable effect" | read | the record's checks |
| 19 | A copy of a single-target spell can't miss | 100 % miss chance: 70 damage | ran | |
| 20 | Field Notes makes items of a boss's own spell that nobody can use | "Archived: War Horn" | ran | GM8's scrolls: don't offer them |
| 21 | 15 Undead enemies know spells and never cast; the summoned Pale Monarch too | a Sanguine Oracle with 11 spells only strikes; 250 Mana for a caster who can't | ran | question 4 |
| 22 | An effect that ends at the first hit is told by its turns only | Spellstop: "gains … for 10 turns.", gone at the first spell | read | the port's words |
| 23 | Stormburst, Sunflare and Mute Sigil say nothing of what they did | only "activates … (0 AP)" | ran | the port tells each hit |
| 24 | Changing the weather never ends in the battle's record | the AI holds "Blizzard" for current after its 15 turns | read | `BattleWeather` ends |
| 25 | Dead code: `golden-apex-choice`, `spell-add-element`, `spellPowerAura`, `aiSummonCondition`, a class's `spell-power-flat`, a summon's duration | no data uses them | ran | don't port the first; the last SP drafts need |
| 26 | `maxActive` counts the side, not the caller | two companions with the same summon spell: one bear | read | nothing: the old rule stands for spells. The port's skills count the caller's (`Battle.ClassTriggers.cs` 129), the drafts say only "one may be active at a time" |
| 27 | The Storm Reliquary offers a tier 10 without the 3 % | | read | GM13 |
| 28 | A repeated spell's lasting bonus adds to itself, though casting the spell twice only renews it | Doubled Spell on +50 % Speed: 49 → 98; two casts: +50 % | ran | question 3 |
| 29 | Grand Demon Summoning's second demon never comes for spells with a limit of 1 | 5 + 5 AP, one bear | ran | the class is remade (GM8); a skill that adds one must raise the limit |
| 30 | A caster killed by a reflection is healed back up by the same spell | section 6 | ran | GM5-7 |

---

## 18. What GM5 has, and what is left for GM7

### 18.1 There, and how it differs

| Old rule | Port | Differs by |
| --- | --- | --- |
| A spell's hit; Armor doesn't matter | `Battle.Damage.cs` `HitKind.Spell` 11, `Magic` 57, `AmountOf` 106 | GM5-6: at least 1 if anything gets through |
| Resistance, the lowest element | `ResistanceTo` 121, `Battle.Values.cs` `ResistanceOf` 93, `Battle.Classes.cs` 146 | |
| What the target makes of it | `TakenFactor` 133–160 (wards, artifacts, weapons, Soulbound Barrier) | without Sorcery Points (GM7) |
| What the striker adds | `PowerAgainst` 94, `Battle.ClassHits.cs` 25–51; First Light 89 | without `spell-damage-percent` of classes (GM7) |
| The weather's factor | `Battle.Weather.cs` 94 | new (GM5-P10) |
| Prism | `SplitLight` 234 | three draws (GM5-P13) |
| Answers: Stormcatcher, Hexbane, Chalice; Arcane Intake, Reflective Veil, Monk | `AnswerHit` 203, `Drink` 223; `Battle.ClassHits.cs` 106–126 | |
| Spell Rune, Sentry and control traps | `Battle.Traps.cs` 111–124, `Hurt` 196 | |
| Redirection: taunt, guard, step in | `Battle.Guards.cs` `Redirected` 40 (`guarded: true` for a spell) | asked after the refusals |
| Lasting effects, cures, heal, Mana, poison, barrier, stun | `Battle.Applied.cs`, `Effects/AppliedEffect.cs`, `Battle.Health.cs` 20, 85 | whole turns (GM5-16), the longer and larger stays (GM5-8) |
| Statuses and reactions; a spell strikes or helps with them | `Battle.Reactions.cs` `StrikeWith` 52, `StrikeOne` 63, `HelpWith` 189, `OutlookOf` 204; `Battle.Statuses.cs` | new (STATUSES). Reactions go by the **first** element of the hit |
| Lasting spell power, cost, miss on a fighter | `BattleEffect.cs` 229, 244, 252 | read by nothing yet; they name one element or all, no list and no exception |
| Kugelblitz's mark | `Battle.Blows.cs` 466 | the mark is laid, nothing pays it |
| Summoning | `Battle.Falls.cs` `Summon` 84: strength, stats %, 100 fighters; `Fighter.cs` 78 how long it stays (`Battle.Turns.cs` 96) | not armed for a player (COMBAT 2509); no HP %, damage %, body, limit by side |
| Weather set | `Battle.Weather.cs` 57, 75, 87 | the setter's turns, handed on |
| Meditate | `Battle.Actions.cs` 46 | the AI doesn't until it has spells |
| The AI's places | `Mind/Choice.cs` 13, `Mind/Ranking.cs` 50, 84, 117, 129, 145, `Mind/MindMemory.cs` 48, `Mind/Judgement.cs` 185, 313 | |

### 18.2 Left for GM7

1. **The spell record** and its checks; `known spells` on `actor.sheet` (a comment in `Actors/ActorSheet.cs` says GM7), with ranks (AUG); the seven unchanged spells.
2. **The numbers** of section 2 as functions of a sheet. Records waiting, read by no rule: `SpellCostFlat`, `SpellPowerFlat`, `SpellCostPercent`, `SpellPowerPercent` on items and artifacts (`SheetContext.cs` 88–101), the race's in `Effects/RaceTotals.cs` 42–45. Resistance penetration (AUG) into `ResistanceTo`.
3. **Casting:** refusals (a new one for "no such spell for you", an Undead's `SpellcastingDisabled`, with `unlivingCaster`), payment, streak, miss, Echo Bell (`FreeSpellChance`), Impshield (`AbsorbElementSpellChance`), Lament (`ExtraTargetSpell`), the fork (`SpellChainPercent`), Transformer (`AllStatsOnNonbasicSpellDamagePerTier`), Staff of the Guild (`SummonEmpowerment`), Siren (`SpellDamageManaBurnPercent`), Harpy (the race's `IncomingSpellMissChance`). Each is a record today, read by nothing in `Battles/`.
4. **The 27 kinds of classes** COMBAT 1140 lists, and the skills of section 12 that the new classes still have (GM8 brings the classes).
5. **Kinds of effect `AppliedEffect` lacks:** damage of a spell, next-melee-attack, melee-retaliation, instant death, defence by a flat number for a while, more damage unarmed, ranged hits and Armor against arrows, "can't flee", less damage from one's target, weather, a weapon charge; recipients all-combatants and random-ally. For the summons: a spell's `SummonCreature` needs HP %, damage %, a body, turns, its strength by spell power (SP29).
6. **The AI's list of spells**, its own Mana's worth (GM5-78), Meditate, the weather's worth.
7. **Events, words, log, stage beats and sounds** of a cast, a miss, a summon, a heal (COMBAT 1639, 1777, 2001).
8. **Outside a battle:** what "Use" does (TOWERS question 1), Control Weather on the map (WX10).

The oracle: `battle-spells` could be a module like `battle-skills`: each old spell cast by a hero and by an enemy, refusals too, with `kit.cjs`; the comparison for the rules that stay, the seven unchanged spells (SP4) exactly.

---

## 19. What the drafts change, and where papers disagree

| | Says | Against |
| --- | --- | --- |
| Element statuses, reactions, Augmentation, summons by spell power, no critical, no outright kill of bosses, all-enemies at 75 % | SP7, SP18, SP20, SP29, SP30, SP46 | the old rules above |
| "Use outside battle for healing and the like" (GP 1838) as if it were there | the old "Use" heals nobody | section 4 |
| GM7's three questions still stand open in GP 1908–1916 | answered 2026-12-25 with the recommendation | |
| "Impshield (GM9)" (COMBAT 1999), its look | the Impshield drinks spells: its rule is GM7's | COMBAT 1998 lists its kin under GM7 |
| Control Weather "Kept as it is: choose …" (`Batch-05-Wind.md`) | the note under it and WX4, WX6 | the note wins; its text for 23 kinds is GM7's |
| `BattleEffect.SpellCostPercent` and the other two know one element or all | Water and Wind cheaper, "all but Ice" were the old weather's; a draft's spell may need two | a list of elements |
| "The Strength you see is the Strength that strikes" (GM5-5) | the old spell power leaves out allies' and auras' bonuses | fault 11; the principle carries over, but the decision's words name weapons: the design should write it down for spells |
| GP 1846 calls spells' values "a primary and a secondary stat times their ratios, then modifiers" | right; but gear asks the own element, classes the effective ones | section 2: one rule to choose (told, not asked) |

---

## 20. The old checks

`old-game/test-client/tests/` has 52 files; all were searched for spells, these have checks of them. "For": GM7, or whose they are. What the port already holds has ✓.

| File | Function | Checks about spells (their messages, shortened) | For |
| --- | --- | --- | --- |
| `artifact-rework` | `checkArtifactSpellsAndHealing` | Echo Bell can miss; "The bell makes the spell free", "costs no Mana" in the log | GM7 |
| | | Stormcatcher restores 4 % from an enemy's spell, nothing from a weapon | ✓ |
| | | "A single-target spell forks once to another enemy"; "A spell that hit every enemy has no one left to fork to" | GM7 |
| | | Chalice heals 10 % of spell damage; healing × for Triage, Thimble, Doctor's Orders | ✓ (GM5-18); a spell's heal GM7 |
| `new-masterworks` | `checkLament` (about 20) | an Elven wand, a Greater water gem, 2 % from the Tide Siren | done (GM3), GM9 |
| | | "It costs 50% more Mana"; "Both targets are struck, the third is not"; "The second target rolls on its own"; "… can be missed on its own roll" | GM7 |
| | | refused: "Not the same target twice", "Not an ally for a spell at an enemy", "Not a fallen enemy", "Not an area spell", "Not without Lament", "Not a fallen ally" | GM7 |
| | | heals two allies; "Lament's lines are all about the second target"; "self effect comes once" | GM7 |
| | | picker: the button's text; "It waits for the second target"; a click casts on both; "The chosen target stays the first one"; no button without it | GM7 (the picker) |
| | `checkHexbaneCoat` | 10 % less spell damage, weapons as before; 25 % back through the caster's defences and resistance; a log line; not for weapons, never back again, not an ally's spell | ✓ the rule; a real cast GM7 |
| | `checkShadowCrystal` | nothing of spells (a drop) | GM9 |
| `shop-rework` | `checkDoctorsOrdersHealing` | a spell's life-steal × 1.5 | GM7 (the wand's rule ✓) |
| | `checkNewTraps` | an enemy's damaging spell sets off Smoke, Frost Glyph (−25 % Speed, 2 turns), Gravity Well, also when a barrier takes it | ✓ |
| | `checkInstituteOfMagic` | menus, 6 casters, 6 clothes, factors .85, .8; the key I | GM7 (TOWERS 11) |
| `shop` | the whole file | outdated: expects 74 spells and shops that teach 10 or 7. Of its checks still true: an artifact's elemental bonus only on its element; Manasteel 10 % cheaper per weapon, a two-handed one once; wands and staffs trade cost for power; every spell has a priced Archived item; buying teaches and takes coin; declining Unlearn keeps, confirming returns it to the catalogue | GM7, by hand |
| `class-revisions` | `runClassRevisionChecks` | Archived Fire Bolt is rare and in no shop; Field Notes gives the item, doesn't teach; it is used up without Mana and casts; Siphon Charge keeps the last element, the next spell uses it exactly once; Storm Rhythm reaches 20 charges | the rules GM7, the classes GM8 |
| `newc` | | Bound Familiar comes at the battle's start; it is remembered | GM8 |
| `companions` | | the Mage's choice of five spells; a brought-in hero's spells aren't learned by themselves | GM8, GM11 |
| `settings-companions` | | the Tier 10 animation is left out when off, gone at once when switched off; a preview changes nothing; a companion's requirements use its own spells | GM7 (TOWERS 11), GM11 |
| `enemy-healing` | | an enemy's life-steal by a spell and by an enchanted blow a fifth, rounded; allied summons heal whole, enemies' a fifth; the AI counts it so | rule ✓; by a spell GM7 |
| `trap` | | the Spell Rune Trap arms, turns back exactly what it kept off, is used up | ✓ |
| `masterwork-elementals` | `runKugelblitzChecks` | the marked one's spell costs 50 % more; the Plasma Blade casts as a wand | GM7 |
| `bloody-mary` | | −15 % Blood spells, once, no other element, gone with the weapon | ✓ |
| `new-areas` | `checkRiftEnemies` | the drafted spell lists, all Dark; Demons' resistances | GM9 |
| `combat-lifecycle` | | Archived items are renamed with the catalogue | falls away |
| `combat-performance` | | everybody with all spells and summons: under 1,000 ms a choice | GM7 |
| `adventure-improvements` | | known spells survive an import; the key S opens the spell shop | GM7 (saves); the key fell away |
| `limitless` | | a summon counts as an ally | GM16 |
| `talos-edge` | | the Thunderbolt by its creature: 4 AP, 32 Mana; a phase's +30 % | GM7, GM13 |
| `talos-boss` | | a creature's spell refused to the player; Stormhide halves Lightning ✓; Basic sets off no Transformer, a tier 3 gives +30 % for 3 turns, no stacking, the stronger stays; Lightning feeds the storm by 1, Call the Storm by 2; the Church's 8 spells | GM7 (Transformer, the caster's rule), GM13 |
| `coast-lich-bosses` | | Staff of the Guild: cheaper for summons only; 40 % HP and Mana, 30 % damage on every summon, multiplied with the spell's own; the maxima survive a save; Ool casts though Undead; his phylactery's −20 % | GM7, GM13 |
| `cinder-bosses` | | Vulcanic Charge: its creature only, 5 AP, tier 6, hits all, adds Fire; the Ram foresees it; laws: Rebounding Words, Echoing Spells, Sealed Names forbids skills, not spells; Dreamer's Ward −30 | GM7 the spell, GM13 |
| `saffron-boss` | | Hellish Rebuke makes only Fire cheaper; "Support spells do not consume damage charges"; one charge for all targets of an area spell; a spell refused for Mana spends no charge; the forecast equals the damage; +15 % spell power | GM7, GM13 |
| `gaian-boss` | | Soulbound Barrier 50, 25, 12.5 % against spells, not blows ✓; Titanfall ✓ | |
| `anatemis`, `anatemis-drops` | | knows all elements; Mirror Scales 25 %; Golden Apex splits a Basic spell in four | GM14; the prism ✓ |
| `jiruan-rework` | | only Dark spells; the first turn four Void Imps; the Impshield drinks Dark Bolt and gives its Mana (5 %) | GM13; Impshield GM7 |
| `juila` | | Nature only; the Wheel's four variants; at most one damaging spell a turn | GM13; the Wheel GM7 |
| `nygheir` | | Stonecrust seals a wound, only she casts it; earth magic from phase two | GM13; the spell GM7 |
| `zik-lun` | | War Horn calls Hill Trolls, two at most, on his second turn | GM13; the spell GM7 |
| the other files | | none about spells | |

---

## 21. Questions for the user

Only what no draft, decision or old behaviour settles, the recommended answer first. Asked elsewhere: "Use" outside a battle and the windows (TOWERS 14); whether a helpful
spell can fail in a Mana Storm (CONTENT 16, question 8).

1. **When a spell misses.** More common now: Tempest Veil 20 %, Eclipse Mantle 25 %, Umbral Veil and Forecast 15 %. A spell may strike and also strengthen its caster, or weaken every enemy it strikes. (a) Whoever is missed is
   spared everything, damage, status and weakness; what the spell does for the caster and the allies happens all the same. (b) As the old game: a spell at one enemy that misses does nothing at all, and one at all enemies loses only
   its damage, the weakness lands on the missed too.
2. **A spell that strikes several times, or is cast twice, and its target falls early** (Arcane Missiles, Twister, Frost Shard, Doubled Spell, Recursion). (a) The strikes left go to another enemy, drawn, as a ritual's do (`Classes.md` 56). (b) They
   are lost, as in the old game.
3. **A helpful spell cast twice** (Doubled Spell, Recursion's 60 %) that gives a bonus for some turns. (a) Both count: +20 % becomes +40 %, as the old game does, if by accident. (b) The second only renews the first: such a doubling does nothing for a bonus.
4. **Undead creatures who know spells** (15 kinds of enemy, vampires and wraiths, and the summoned Pale Monarch). (a) They cast; a mark in their file, as the Ancient Lich has it; an Undead hero still can't. (b) They don't, as in the old game. The enemies come
   with GM9, the rule and the summon now.
5. **How long and how far Control Weather reaches on the map.** WX10 says "a few game hours" around the hero and leaves the rest to GM7's draft. The port's `WeatherOverride` (`World/Weather/WeatherWorld.cs` 26) holds a kind, a fixed place and two times. A road
   goes 7 km an hour, a region is 168 × 105 km, a natural front is 90 to 240 km in radius and lives a day or more. (a) 6 hours, 45 km around the place where it was cast: about as far as one walks in that time (42 km). (b) 6 hours, 30 km around the hero, moving with them (the
   record then needs whom it follows). (c) 3 hours, the whole region.
