# The old battle's rules, part A: values, turns, blows, falls, rewards (GM5)

A snapshot of 2026-12-23, written for GM5's design by a read-only worker from the old game at its last commit
`63aeeeda`; `Docs/Game/Combat.md` is the design and wins where they differ. Part B (`combat-rules-b.md`) has the effects,
items, the AI, the screen, loading, the battle's start and its saving. Its faults (F1–F34) are gathered with part B's in
`Combat.md`, "Faults of the old game"; `node Tools/OldGameOracle/shared/battle/faults.cjs` shows 29 of both parts' happening.

Source: `old-game/scripts/combat-engine.js` (whole) and `old-game/scripts/combat.js` lines 1–2956, with the helpers they
need. **A bare number is a line of `combat.js`**; `engine:66` = `combat-engine.js`, `app:1298` = `app.js`,
`forge:1725` = `forge-engine.js`, `alch:99` = `alchemy-engine.js`, `lim:90` = `limitless-engine.js`, `shop:49` =
`shop-engine.js`. Part B (`combat-rules-b.md`) has 3917–7041 and `combat-ai.js`; 2957–3916 (boss mechanics) belongs to later
milestones and is only named here.

**How it was checked.** All of it was read in the code. Then the old game's own scripts were loaded unchanged in Node
behind a stub DOM (kept since as `Tools/OldGameOracle/shared/battle/load.cjs` and `kit.cjs`) and
the rules run:
- **[ran]** marks a rule or fault seen happening in that run.
- The weapon strike (4.3–4.5) was written a second time from this document's formulas and compared with the game on 250
  random strikes (weapon, level, stats, enemy) and 389 random strikes with classes, artifacts, stances and timed
  effects: **0 differences** in hit chance, crit, damage. The second set left out classes that always hit and classes with
  action restrictions; the Joker's and Brawler's random damage was run on its own with set draws.
- `values()` (2.1–2.4: the eight attributes, Armor, Evasion) was compared the same way on 500 random heroes (race, three
  classes, two artifacts, armor, shield, timed effects, stances): **0 differences**. Hostile `targetEffects`, both auras,
  `party-stat-percent` and shared relics were run one by one. Only read: journey and quest defense, Winged Hussar's Evasion.
- "Not confirmed" marks what was neither run nor certain from reading. Everything without a mark was read only.

Conventions:
- `floor` = `Math.floor`, `round` = `Math.round` (half up, also for negatives), all numbers are doubles.
- `toNumber(v, f)` = `Number(v)` or f when not finite; `toInteger` = floor of it (app:1618–1625).
- **roll(p)** = one draw, success when `draw * 100 < clamp(p, 0, 100)` (engine:4, 111). **It draws even when p is 0 or 100.**
- **pick(list)** = `list[floor(draw * length)]`, one draw, also for one element.
- "summed" percents add up inside one bracket; "×" means its own factor. The order of factors matters only for the last bit
  of a double, but keep it: the floors come right after.
- The hero is the actor with id `"player"`; his sheet lives in globals, everyone else's in `actor.character` (143–173).
- "live" = the real battle (`state === battle`); the ten-turn forecast runs the same turn code on a copy (1301–1321).

## 1. State

### 1.1 Saved or not
`serialize()` returns a deep copy of the whole `battle` object (6775), so **every field on `battle` and on its actors is in
the save**, also those only written "in passing" (`maxHp`, `lastActionKind`, …). `restore` (6694–6758) then cleans it:
- accepted only with `version === 1` and 2–100 actors (6705), string ids that are unique, string names (6709), an actor
  `player` and a known `current` (6728). Any exception → no battle at all (6753).
- renamed enemies get their new names (6710); `counter` ≥ 0, `turns` whole ≥ 0 (6711); `phaseFlashUntil` = 0 (6712);
  effects without a finite `expiresTurn` are dropped (6713); `skillExpiry` defaults to `{}` (6714); `ai` memory is
  normalized (6715); `equipmentCharges` and `equipmentSummons` must be plain objects (6716–6717).
- other actors' characters are normalized with the level cap 200 (6720); a companion's character object becomes the shared
  one again (6721–6725; a missing companion → no battle).
- `ap` clamped to 0..100 (6729), then to the current actor's `actionPointMaximum` (6752) (fault F10);
  `experienceEarned`, `moneyEarned` whole ≥ 0 (6730–6731); `lootItems` filtered to droppable ids (6732); booleans
  strict (6733–6734); log = strings, last 200 (6735); `reactions` valid, at most 32 (6736).
- `resourceMax` floored, ≥ 0 (6741); a save without it freezes the last known `maxHp`/`maxMana` (6743–6749).
- A finished, unresolved victory reopens its loot window (6757).

Not saved, module variables: `evaluating`, `evaluationBattle`, `playerContext` (whose sheet is swapped in, 6, 143–173);
`calculationFrame` (cache, 7, 39–55); `phaseHealingDepth` (7, 1093–1108); `equipmentActionDamage` (13, the running
action's Seventh Cycle multiplier); `resolvingEquipmentReaction` (14, 866–870); `reflectingSpell` (24, 2180);
`stageHit`, `stageQuiet` (27); `chainStrikeDepth` (496, Forked Lightning); `sharingBurden` (529); `artifactEffectCache` (556);
`elementShareContext`, `activeWeaponCritDamage` (1782); `mercyDepth`, `reboundDepth` (3596); `absorbedSpellRecipients` (4003);
`timer`, `refreshing`, `pendingRefresh` (8); `view` (6); `pendingLament` (22), `pickerKind`, `weatherSpellId`, `pendingApex` (20). All are
empty between actions except the UI ones. A save made between two actions therefore loses nothing of the rules except
the AP of F10.

### 1.2 `battle`
Created in `startRoster` (6586). "Set" = where it changes.

| Field | Meaning, unit, range | Set / cleared |
|---|---|---|
| `version` | 1 | 6586 |
| `active` | battle running | 6586; false in `finish` 1351 |
| `current` | id whose turn it is, or null | 1273; null 1238, 1299 |
| `ap` | the current actor's Action Points, whole ≥ 0 | 1273–1295; spent 1754; Gambit refund 2779; 0 in 1238, 1299, 1351 |
| `result` | "" or the end line | 1351, town added 1375 |
| `experienceEarned`, `moneyEarned` | EXP (before Studious Quill) and silver of the fallen, whole | 1484–1485 |
| `lootItems` | item ids found | 1415–1416 |
| `lootResolved` | loot kept or left | 1447 |
| `observedSpells` | ids of enemy spells seen by an Archivist | 4317–4318; read 1457 |
| `reactions` | queue of Hellish Rebuke reactions `{actorId, attackerId, itemId, damage}`, ≤ 32 | pushed 808–809; shifted 877, 902; cleared 1352 |
| `soloVictoryRecorded`, `flawlessVictoryRecorded` | once-per-battle counters done | 1608, 1615 |
| `log` | last 200 lines | 908–912 |
| `actors` | in order: hero, companions, enemies, then summons as they come | 6586–6630, 2937; a consumed corpse leaves the list 2902 |
| `actionSerial` | number of the current damaging action (First Light) | attack 2755; spells and skills in part B |
| `armorBreaks` | serial for Fletcher's stacking keys | 2464 |
| `kingsBanner` | `{team: {damage, armor}}` percents of Banner of Kings, whole battle | 673–678 |
| `phoenix` | `{wearerId: {fallenId, percent, pending, itemName}}`, one per wearer per battle | 609–617; used 623 |
| `summonSequence` | number for `summon-N` ids | 2905 |
| `targetId` | the player's chosen target | 6770; read 4836 |
| `season`, `warband`, `royalDuel`, `storm`, `reforge`, `heartCores`, `sacrifice`, `phylactery`, `dream`, `star` | boss mechanics' own states; made on the first turn of any battle [ran] | 1251–1264 |
| `weather` | Control Weather's state (GM7) | 4066 (part B) |

### 1.3 Actor: base fields
From `makeActor` (6583) unless noted.

| Field | Meaning | Set / cleared |
|---|---|---|
| `id` | `player`, a companion's id, `enemy-N` (N = place in the roster), `summon-N` | 6586, 6588, 6608, 2908 |
| `name` | "You", or the name; equal enemies get " 1", " 2"; "Empowered ", "Sparkling " in front; a phase renames | 6595–6608, 2909, 1080 |
| `team` | `player` or `enemy` | |
| `companion`, `summoned` | kind of ally; a "hero" for artifacts is `player` or `companion`, never summoned (568) | 6588, 2916 |
| `character` | the sheet (not for the hero) | 6588, 6609, 2926 |
| `counter` | turn meter, 0 to about 1000 | see 3.1 |
| `turns` | own turns started, 0 before the first | 938 |
| `effects` | timed effects (part 6) | `[]` in `finish` 1365 |
| `skillExpiry` | `{skillKey: turn}` when an active skill ends | read 1052–1071; `{}` 1369 |
| `alive` | in the turn order: hp > 0, or a fallen Phoenix Plume wearer waiting | 1233, 626, 1244–1253 |
| `resourceMax` | **the fixed maximum HP and Mana of the battle** `{hp, mana}` | 6636, 2945; read 98, 249, 270 |
| `maxHp`, `maxMana` | last calculated maxima (display, and `healthBelowPercent` 6895) | 274–275 |
| `combatKills`, `multiKillCombatRecorded` | kills credited; "3 in one combat" counted | 1937, 1955 |

HP and Mana themselves are `currentHp`/`currentMana` (globals) for the hero, `character.currentHp`/`currentMana` for others
(34–35); in the forecast the hero uses `predictedHp`/`predictedMana` (1310–1311) and `skillSnapshot` (1312, 164, 329).

Enemy fields (6609–6612): `experienceAwarded`, `resistances` ({element: percent}), `dropTable`, `noDropItems`, `baseArmor`,
`naturalArmor`, `naturalWeapon`, `attackElement`, `maxHpPercent`, `maxManaPercent`, `turnStartManaPercent`, `element`, `unique` (a
boss), `experienceRewardMultiplier`, `moneyRewardMultiplier`, `enemyDefinitionId`, `phaseTransition(s)`, `phaseIndex`, `spellPowerAura`,
`livingAllyProtection`; `guildObjective`, `guildRematchId` (6613–6615), `empowered` (6617), `sparkling` (6623), `inert` (6626),
`unlivingCaster` (6627). Summons have `summonerId`, `summonDefinitionId`, `summonDurationTurns` (own turns, null = forever) and
**not** `enemyDefinitionId`, `unique`, `attackElement`, `spellPowerAura`, `livingAllyProtection`, drops (2907–2928).

### 1.4 Actor: fields written during the battle

| Field | Meaning, range | Set / cleared |
|---|---|---|
| `barrierHp` | damage soaked before HP, whole ≥ 0 | 666, 712, 780, 918; potions and overheal in part B |
| `firstHitGuarded` | Warding Cord spent | 704, once a battle |
| `deathSaveUsed` | Second Chance Locket spent | 719, once a battle |
| `fallNoted` | this fall was already handled by `noteFall` | 600; false again only in `risePhoenix` 626 |
| `wardensBellRung` | the Bell rang for this hero | 779, once a battle |
| `raceState.deathSaveChance` | Undead chance left, percent | 1925–1929 |
| `equipmentCharges` | Seventh Cycle `{itemId: 0..7}` | 801; released 843; dropped when unworn 1653–1655; `{}` 1366 |
| `avalancheCounters` | Avalanche `{itemId: 0..6}` | 815–817 |
| `equipmentSummons` | Titanfall already called `{itemId: true}` | 3967–3974; `{}` 1367 |
| `ki` | Ki, 0..`kiMaximum`; missing = full | 955; skills in part B |
| `damageTaken` | HP damage taken this battle (Eminence, "flawless") | 1984, 2217 |
| `damageHistory` | last 30 `{element, turn}` (own turn number) | 1986–1988, 2235–2237; read 981 |
| `lastDamageElement` | element of the last enemy hit | 2210; read 371 |
| `defeatCredited` | the kill was counted | 1935 |
| `critMisses` | landed hits since the last crit, crit momentum | 2654 |
| `critChain` | Quasar Jet's run of crits, 0..10 | 2658 |
| `fifthAttackCount` | Moneyshot attacks made | 2622 |
| `firstStrikeUsed` | the first weapon attack was made | 2772; read 2636 |
| `phantomStepBonus` | percent for the next weapon attack | 2731 (max, not summed); 0 at 2769 |
| `riposteTurn`, `echoTurn`, `gambitMissRefundTurn` | own turn number of the last use (once per own turn) | 2734, 2386, 2778 |
| `firstLightSpent`, `firstLightAction` | First Light Pin used, and in which action | 2167; read 583 |
| `forkHits` | Map of a cast's hits, only during a cast | 4347, 4374; filled 2193 |
| `currentTurnAttackTargetIds`, `previousTurnAttackTargetIds` | whom it attacked this and last own turn | 936–937, 2783–2784; read 2646 |
| `turnActionCount`, `turnSpellCount`, `turnSpellManaSpent` | this turn's actions, spells, Mana | 1720–1723; 0 at 1737–1739 |
| `lastActionKind`, `predictions` | Diviner's Foretell | 1705–1718 |
| `rootedAp`, `staggerAp` + `staggerReason`, `trapApLoss` | AP to lose at its next turn | 4094 / boss code / 2069; cleared 1276–1291 |
| `lastStunnedTurn` | own turn number lost to a stun | 1268; read 2132 |
| `summonLossRecorded`, `corpseConsumed`, `boundFamiliar`, `standardAura`, `lootAvailable` | summon bookkeeping, loot count | 1963, 2901, 6550, part B, 1524 |
| `phaseSpellDamagePercent`, `phaseFlashUntil`, `openWounds`, `woundsBurst`, `wearerSeasonIndex` | bosses, Rootbark | 1090, 1103, 3846–3857, 3874 |
| `stormCharges`, `lastStormElement`, `sorceryPoints`, `lastSpellId`, `spellCastStreak`, `nextSpellElement`, `skillTurnUses`, `ai` | GM7, GM8, AI | part B |

### 1.5 The sheet's fields a battle changes for good
`currentHp`, `currentMana`; `exp` (1515, 1518); `currencies` (1516); `inventory` (1440, 2346, 1465); `classProgress`: `oneHandedAttacks` (2760),
`firstKillDrops` (1500), `claimedGuaranteedDrops` (1443), `lootEnemiesCollected` (1445), `boundFamiliar` (6544, 1628); `unarmedAttacks`
(2764–2765); `defensiveActionsUsed` (4809–4810); `classKills`, `raceKills` (1939–1945); `multiKillCombats` (1956), `soloSurvivorVictories`
(1606), `flawlessVictories` (1617); `bloodSupplies` (1004, 2330); a stolen weapon leaves the victim's equipment and
inventory (2341–2346); `activeSkills` (1368, 1773); `worldState` after a defeat (1334–1341).

## 2. Derived values

`values(actor)` (187–278) gives strength … luck, `armor`, `evasion`, `maxHp`, `maxMana`. It runs with the actor's sheet swapped in
(195) and is cached only inside one synchronous calculation (39–55, 190). All of 2.1–2.4 is **[ran]** as said above.

### 2.1 The eight attributes, in this order
1. **Base** = sheet value + race modifier (app:1093; races also give `all-stats-flat-per-level-up` × (level − 1), app:1084–1090)
   + artifact flat bonus (app:1202).
2. **Permanent percent**, one sum P: the sheet's permanent bonus + artifact `stat-percent` + artifact `stat-permanent-percent` +
   class permanent percent (this includes active skills' own `effects`, app:1044–1046) + race percent + timed
   `stat-permanent-percent` (116–119, app:1205). Value = `floor(base × (1 + P/100))` (app:440–445, 1208).
3. **Timed percent**, one sum T of the timed `stat-percent` on this attribute and `all-stats-percent` (113–115):
   T = 0 → unchanged; else `max(0, T > 0 ? ceil(v × (1 + T/100)) : floor(…))` (123–128).
4. Hostile passives' `targetEffects`: each `stat-percent` in turn, `max(0, floor(v × (1 + a/100)))`, only from a living enemy of a
   **higher level** than this actor (197–206).
5. `party-stat-percent` of every living team member (itself included), each effect in turn, ceil when positive, floor
   otherwise (207–215). Several add up as rounded steps, not as a sum.
6. Relic Warden's `share-artifact-stats-percent` from each living ally: `+ floor((relicFlat + v × (relic% + relicPermanent%)/100) × 25/100)`,
   where v already holds earlier shares (216–221).
7. Auras: one sum over all living others of `allied-base-stats-percent` (own team) and `enemy-base-stats-percent` (other team);
   ceil when positive, floor when negative (222–230).
8. Soldier's `combat-all-stats-percent-per-turn`: `min(turns, maximumTurns) × amount`, ceil (231–238).
9. Lamia's envy: if any living enemy's maximum HP is higher, ceil(v × 1.15) on its targets (239–246).

**Rounding on doubles:** compute exactly `v * (1 + p / 100)` and then ceil or floor. Binary noise is part of the result: 50 with +10% gives
55.00000000000001 and so **56**, not 55 [ran] (F32).

Peace and Balance (`turn-and-speed-lock`, app:1192) drops every negative amount for Speed in steps 1–5 (108, app:1201), not in
steps 7–8 (no data makes step 8 negative; Demon Lord's −10% aura in step 7 does lower the "locked" Speed, 49 → 44 [ran]: F34).

The hero's sheet functions called outside `values()` (`currentStats()`) stop after step 3. This matters in 2.6.

### 2.2 Maximum HP and Mana
- HP: `floor((1.5·Vit + Str/2 + Mind/2) × 1.25)` (app:428) + artifact flat + race flat, then `floor(× (1 + (artifact% + class% + race%
  + worn armor's hpPercent)/100))` (app:1219–1221).
- Mana: `floor(Mind + Int/2 + Wis/2)` (app:432) + race flat + artifact flat, then `floor(× (1 + (class% + artifact%)/100))` (app:1228–1229).
- Enemies before the lock: HP `floor(× (1 + maxHpPercent/100) × (sparkling ? 2 : 1))` (249–251), Mana `floor(× (1 + maxManaPercent/100))`
  (270–272).
- **Locked for the whole battle** once the full roster stands (6634–6641): `resourceMax` answers every later question
  (94–100, app:1214, 1225). So no buff, aura, debuff or gear change moves maximum HP or Mana in battle. Enemies start full;
  heroes keep what they have. A summon's maxima lock as it appears, × (1 + summonMaxHpPercent/100) × (1 + staff HP%/100) ×
  strength share, at least 1 HP (2943–2947).
- After every action each non-hero actor's HP and Mana are cut to the maxima (1660–1665).

### 2.3 Armor and Evasion, in this order
1. **Equipment armor** (app:1298–1310): for each worn armor and shield
   `floor((armorValue + floor(scaling)) × (1 + armorPercent/100) × (1 + (class all% + class type%)/100))`; the sum + artifact flat;
   `floor(× (1 + (artifact armor% + all pieces' armorTotalPercent)/100))`. "scaling" = `calculateItemPower` for armor: base power
   + (ratio × attribute) of its two components + Soulbound Barrier's `floor(maxHp × 25/100)` (app:3611–3620).
2. **Base armor** = 5, or the enemy file's `baseArmor` (254, app:3), + `naturalArmor` (enemies only, 294) + equipment armor.
   Natural armor is fixed when the enemy appears: 0 when it wears armor or a shield, else
   `round(20 + 40 × max(0, 1 − |max(1, level) − 8| / 10))` (284–293): 60 at level 8, 20 from level 18.
3. **Base Evasion** = `floor((10 + 1.5·Dex + 0.5·Luck + 0.5·Wis) / 2)` (app:436) − armor's Evasion penalty + flat bonuses, then
   `max(0, floor(× (1 + percent/100)))` (255). The penalty is `max(0, round(Σ evasionDebuff × (heavy ? 1 − reduction/100 : 1)) − class
   flat reduction if heavy armor is worn)` (app:1311–1314); percent = artifacts + armor pieces (a heavy piece's negative
   percent also shrinks by the reduction) + held weapons' (Winged Hussar +15) (app:1318–1324).
4. **Permanent percent** and class/race flat: `floor(base × (1 + (sheet% + class% + race% + timed defense-permanent-percent +
   journey/quest%)/100)) + class flat + race flat` (265). The class sum counts a class's `defense-percent` only while the actor
   has at least two living `hostiles` (app:827–829; `enemyCount` is set per actor by `withActor`).
5. **Timed** (129–139): percent sum = timed `defense-percent` + Banner of Kings (Armor); `ceil` when the sum is > 0, else `floor`.
   Then × stance factor, `floor`, then + flat (timed `defense-flat` + Tide-turner Compass's +10 Evasion below 50% HP), at least 0.
   - **Guard**: Armor × (1.5 + bonus/100), Evasion × 0.5. **Evade**: Evasion × (1.5 + bonus/100), Armor × 0.5 (134–136).
     bonus = own passive `stance-bonus-percent` + class total + every living ally's passive `party-stance-bonus-percent` (own
     included). Data today has the first only as plain class effects, so nothing counts twice.
   - The flat part is added after the stance, so a stance doesn't scale it.
6. Hostile `targetEffects` on the defense (`floor(× (1 + p/100)) + flat`, summed) + Pilgrim's journey and Courier's quest flat,
   at least 0 (263–267).
7. **Caps** (268): the smallest of the worn items' `defense-cap` (Godforged Plate: Evasion 0), the class cap (Madman 0/0) and
   the race cap (Elemental: Evasion 0). There is no other upper cap.

### 2.4 Speed and Action Points
- Speed is the attribute; the turn meter fills at `speed × (1 + Σ turn-meter-gain-percent/100)` (Chronomancer +8) (1237).
- AP at a turn's start = `max(0, 5 + floor(class action-points-flat) + floor(Σ timed turn-start-ap))` (319), then the losses and the
  Hourglass (3.3).

### 2.5 Resistances, percent per element (1808–1836)
Sum of: the actor's own table (`resistances`) + worn armor (1802) + held weapons' `element-resistance` (1795; each distinct item
once) + artifacts (`element-resistance-percent` of that element, 1811) + timed `element-resistance-percent` (no elements = all, 1813) + class
(1814). For a **spell** (`spell` true) also: − race `incoming-spell-damage-percent` (that element, "all" or none) − class per element −
class general − timed `incoming-spell-damage-percent` that matches (1815–1827), so "+20% spell damage taken" is −20 resistance.
- A hit with several elements uses the **lowest** of them (1835). A rune-split weapon strike uses the weighted mean instead:
  `base × (1 − share) + rune × share` (1831–1834), only while that weapon strikes (1786–1791) and only for exactly those two elements.
- Clamped to −100..100 in the damage formula (engine:67), not before. Nothing makes a resistance "immune" beyond 100.
- An empty element list gives 0.

### 2.6 Weapon numbers (`weaponAttackValues`, 2279–2307)
**A held or natural weapon** uses `currentStats()`, i.e. steps 1–3 of 2.1 (fault F1); Jackhammer alone uses `values()` (2288).
- **Accuracy** (app:3654–3671): always-hit class effect → 100. Else `a = max(70, 30 + primary + secondary attribute + artifact flat +
  class flat [+ unarmed flat for a quarterstaff])`; `max(0, floor(a × (1 + (artifact% + class% [+ unarmed%])/100))) + weapon hitBonus`; +
  timed `weapon-hit-flat` (2285). The attributes count whole, not by the ratio; a component marked `none` counts 0.
- **Crit Rating** (app:3675–3686): `critBase` (default 5) + 0.15·Luck + 0.1·Luck if a component is Luck + class + artifacts + weapon
  `critBonus` [+ class unarmed crit for a quarterstaff]; chance = `clamp(round(100 × (1 − e^(−rating/100))), 0, 99)` (engine:21), 0 when a class effect disables crits.
- **Power** (app:3611–3642): `(basePower + (r1 + spear bonus) × A1 + r2 × A2 + Jackhammer's armor × 20/100 + Σ class scaling × attribute +
  artifact flat + class flat [+ unarmed flat and scaling]) × (1 + (artifact% + class% [+ unarmed%])/100) × class multiplier ×
  (1 + finalPowerPercent/100)`, then `floor` (2288). The spear bonus applies with an empty off hand (app:3607).
- Class bonuses for a weapon (`classWeaponBonus`, app:671–683) = general + its type (`melee`, `ranged`) + that very item + `bow` + `ranged` for a
  bow + `one-handed` + `one-handed-or-bow`.

**Unarmed** (no weapon, no natural weapon; 2293–2306) uses `values()`:
- Accuracy = `floor(max(70, 30 + Str + class unarmed flat + timed weapon-hit-flat) × (1 + unarmed%/100))`, or 100.
- Crit Rating = 5 + 0.15·Luck + class crit (general + melee + unarmed) + artifact crit.
- Power = `max(1, floor((1 + class unarmed flat + race flat + 0.3·Str + Σ class unarmed scaling) × (1 + (unarmed% + class weapon% + class
  melee%)/100) × class multiplier × 0.5))`.
- Artifact weapon power and Accuracy, and class Accuracy bonuses for weapons, are not in it [ran] (F26).

Human, level 30, Str 52, Luck 21, nothing else: Accuracy 82, crit 8, power 8 [ran].

### 2.7 Healing (501–523)
- `amount × factor`, floored, ≥ 0. factor = robe × Triage Pouch (recipient, each ×1.1) × Mender's Thimble (healer, ×1.08).
  robe (Doctor's Orders): recipient 1.25, healer 1.5; healing oneself takes the larger, else the product (503–505).
- Under Inverted Mercy the factor gets another × (1 + amount/100) (511–512), and part of the heal wounds (480–487).
- **An enemy's healing is then divided by 5 and floored again**, except inside a phase change (513). This holds for every heal of a
  team `enemy` actor: drains, regeneration, potions.
- Cut to the missing HP (519). Connected Balancer first takes half off and shares it (517–521).
- Undead (`healing-disabled`) get nothing where the caller asks; the callers that don't are fault F5.

### 2.8 Numbers from `combat-engine.js` [ran]
| Function | Rule | Examples |
|---|---|---|
| `weaponHitChance(A, E)` 7–11 | both ≤ 0 → 100; `clamp(round(100·A/(A+E)), 1, 100)` | (70,30)=70, (85,37)=70, (0,50)=1, (10,5000)=1 |
| `critChanceFromRating` 21 | see 2.6 | 5→5, 10→10, 20→18, 50→39, 100→63, 200→86, 460→99 |
| `momentumStep` 28–48 | chance rounded to whole percent; 40 bisections until the long-run rate equals it | |
| `critChanceAfterMisses(c, m)` 50 | c ≤ 0 → 0, ≥ 100 → 100, else `min(100, step(c) × (m + 1) × 100)` | m = 0: 5→0.3802, 10→1.4746, 25→8.4744, 50→30.2103, 75→66.6667, 99→98.9899 |
| `critRoll` 51 | always one draw, `draw × 100 < that` | |
| `criticalMultiplier` 52 | `clamp(1.25 + bonus/100, 1, 1.75)`; 1 without a crit | +30 → 1.55, +80 → 1.75, −60 → 1 |
| `nextTurn` 53–65 | 3.1 | |
| `damage(p, armor, res, crit, bonus)` 66–70 | `r = max(0,p) × crit × (1 − clamp(res)/100)`; r ≤ 0 → 0; `max(1, floor(r × 100/(100 + 2·max(0,armor))))` | (100,0)=100, (100,50)=50, (100,100)=33, (37.9,33,20,crit,10)=24, (100,50,−50)=75, (100,50,150)=0, (0.4,500)=1 |
| `trapDamage(maxHp, cap, %)` 71–75 | `min(cap, max(1, floor(maxHp × %/100)))`; 0 for no HP | (100,20)=10, (500,20)=20, (5,20)=1 |
| `runeReduction(d, %)` 76–80 | damage `floor(d × (1 − %/100))`, prevented = the rest | 55 → 49 + 6, 9 → 8 + 1 |
| `resourceRestore(flat, max, %)` 81–83 | `floor(flat + max × %/100)` | (25,133,10)=38 |
| `meditate(maxMana, mind, luck)` 109 | `floor(0.2·max + 0.5·mind + 0.2·luck)` | (120,30,20)=43 |
| `escape(speed, luck, enemySpeed)` 110 | `max(5, clamp(50 + 0.5·speed + 0.2·luck − 0.4·enemySpeed))` | (50,20,60)=55 |
| `enemyExperience(level)` 104–108 | `ceil((level + 1) × 100 / s)`, s = 5 (level 1), 6 (level 2), else `min(12, 8 + floor((level − 3)/10))` | 1→40, 5→75, 8→113, 20→234, 60→509, 100→842 |
| `sameLevelVictories` 96–101 | 3,3,4,4,4,5,5,5,6,6,6 for levels 1–11, then `round(7 + 17 × min(1, (level − 12)/87)^1.5)` | 20→7, 50→12, 99→24 |
| `experienceRequired` 89–91 | product of the two | 1→120, 10→828, 50→5100, 99→20016 |
| `trapLimit` 84–87 | exported, not used by the battle (it uses app:1166) | |

## 3. Turn order and phases

### 3.1 The meter (engine:53–65, 1231–1240) [ran]
- Every actor with `alive !== false` counts, inert ones too. Wait = 0 if `counter ≥ 1000 − 1e-7`; else `(1000 − counter)/speed`; Infinity at
  speed 0. The shortest wait wins; a later actor must be shorter by more than 1e-7, so **ties go to the earlier in
  `battle.actors`** (hero, companions, enemies, summons).
- Then every living meter rises by `speed × wait` and the winner loses 1000 (≥ 0). Others keep more than 1000 if they have it
  and go next with wait 0.
- Speeds are read fresh for every step, so a slow or haste works from the next step on; the meter filled so far stays.
- All meters start at 0. A summon enters with 0 (2911). Nobody can move (all speed 0) → no current actor (1238).
- Direct shifts: `shiftTurnMeter` (109–112) clamps to 0..999 and ignores losses under Peace and Balance; Reaver's kill +200
  clamps to 0..999 (1946–1947); Focus Fire adds to each ally, ≤ 999 (2231). So a shift never gives a turn by itself,
  but a counter above 999 (left over) is cut down by it: looks odd, tiny.

### 3.2 `advance()`, one step (1231–1300)
Repeated up to `actors.length + 1` times until someone acts:
1. `alive` for all = hp > 0, or a fallen Phoenix Plume wearer who raises himself (1233, 619; live only).
2. `nextTurn` (1237); none → `current = null`, `ap = 0`, return null (1238).
3. A waiting Plume wearer rises (1239, 620–628): HP `max(1, floor(maxHp × 30/100))`, no healing rules.
4. Boss phase check (1240, GM13).
5. Note whether a stun is running **before** expiry (1241).
6. `expire(next)`: 3.3 (1242).
7. `stunned` = noted before, or a stun is there now; live, a `control-immune` effect cancels it (1243).
8. Dead after its turn start → next step (1244). Its turn number has already risen.
9. A summon with a duration whose `turns > duration` goes home: HP 0, `notifySummonLost`, log, next step (1245–1250). So
   "for 3 turns" = three own turns.
10. Boss hooks in this order: season (then the hp check again), wearer's season (Rootbark, for anyone), warband, royal duel,
    storm, reforge, heart cores, sacrifice, phylactery, dream, star (1251–1264). A death here other than by the season is not
    checked: the turn begins with a dead actor, and the AI timer ends it (6063).
11. Inert actors never act (1266).
12. Stunned: `lastStunnedTurn = turns`, log, next step (1267–1272). **The turn is lost whole; AP losses waiting on it stay for the
    next turn taken.**
13. `current` and AP (1273). A `control-immune` actor drops all waiting AP losses (1274–1277). Then roots, stagger and trap losses
    are taken off in that order, each `max(0, …)` (1278–1292). Then Hourglass of Haste +1 on own turn 1 (1294–1295), after the
    losses and above the usual maximum.
14. Event "turn"; return (1296–1297).

If every step was skipped, null (1299); the caller logs a wrong reason and the next `refresh` tries again (F11).

### 3.3 `expire(actor)`: the start of an own turn, in exact order (930–1073)
"live" = not in the forecast.
1. Smoke Trap cover owned by this actor lifts from everyone; cover whose owner is dead lifts from this actor (933–935).
2. `previousTurnAttackTargetIds` = this turn's list, new list empty (936–937); **`turns += 1`** (938).
3. Second Wind, if HP > 0 and healing allowed: per artifact, when HP < maxHp × 25/100, heal `max(1, floor(maxHp × 9/100))` (939–952; also in
   the forecast).
4. live: Ki regeneration: own turn > 1, `turns % N == 0`, below the maximum: + amount (953–958).
5. live: `turnStartManaPercent` of an enemy: `min(missing, floor(maxMana × p/100))` (960–964).
6. live: Hero class team restore: HP percent = Σ over living owners `hp × healingFactor(actor, owner)`; heal `max(1, floor(maxHp × p/100))`
   with bonuses already applied, but the enemy ÷5 still holds; Mana `max(1, floor(…))` (965–977).
7. live: race restore (Troll) unless damaged by its forbidden element in the last N own turns (978–988). It logs also when 0
   was restored [ran] (F22).
8. live: class passives in catalogue order: `turn-start-restore-percent`; `blood-supply-turn-restore` (spends 1 Blood Supply even at full
   HP and Mana; upgrades add) (989–1009).
9. live: class ranks' direct `turn-start-restore-percent` (1010–1018).
10. live: **burns** `turn-start-max-hp-loss-percent` with `turns ≥ startsTurn`: `max(1, floor(maxHp × a/100))` through `applyCombatDamage` (4.7) with
    no attacker; log; if down, `noteFall` (1019–1024) (F7).
11. live: **poisons** `class-poison` with `expiresTurn ≥ turns`, while HP > 0: `amount + floor(maxHp × percentMaxHp/100)`; a thrown poison
    × clamp(1 − Nature resistance/100, 0, 2), floored; a percentage poison deals at least 1; `directDamage(…, not reducible, "nature", owner)`
    (1025–1032). The filter runs once before the loop, so a second poison still ticks on an actor the first one felled
    (its `directDamage` then deals 0, but see F4).
12. live: timed `turn-start-restore-percent` (heal over time): HP with the caster's healing bonuses, Mana (1033–1038). **No check
    that the actor still lives** (F3).
13. live: `delayed-hp-loss-percent` whose time has come: `max(1, floor(currentHp × a/100))` via `applyCombatDamage`, `noteFall` (1039–1044).
14. live: this actor's Phoenix Plume raises its fallen friend (1046).
15. live: artifacts, if HP > 0 (629–656): Morning Dew and Worldtree (summed, `max(1, floor)`) → Mana Drip (`min(missing, max(1, floor))`) →
    Cleansing Bead (per artifact: only with a removable debuff: roll 20, then a pick; stops after the first success) → Starfall
    Orb (pick a living, non-inert enemy; `hurt(max(1, floor(maxMana × 15/100)), holy, spell)`).
16. live: endings of potions (915–929): Bulwark's barrier, Undying's closing heal, Ascendance's toll (applied as unpreventable).
17. **Effects with `expiresTurn ≤ turns` are removed** (1050).
18. Skills whose `skillExpiry ≤ turns` end: `onExpireEffects` (HP/Mana set; a stun of N turns, F17), `active = false` (1051–1072).

So burns and poisons tick **before** their own removal: a burn of duration 2 put on in someone else's turn ticks at the
bearer's next two turn starts. A stat change of duration 2 counts from now until the start of the bearer's second next turn.

### 3.4 Within a turn
- `spend(actor, cost)` (1752–1755): battle active, it is the current actor, HP > 0, `ap ≥ cost`; subtracts.
- Costs in this half: attack 2, unarmed 1 (428); Guard/Evade 2 (4807); Meditate 4 (4818); Run 1 (4826). A natural weapon costs 2.
- `actionAllowed(actor, action)` (320–328): `end` always; `spell` not for a race that can't cast unless `unlivingCaster`; `skill` not while
  `skills-sealed`; `run` not while `flee-disabled` (both need `expiresTurn > turns`); class `action-restriction` lists must all contain it.
- Order inside every action: allowed? → target legal? → `spend` → `recordTurnAction` → work. `recordTurnAction` settles a Diviner's
  prediction on the first action (1704–1719), then counts.
- After each action the caller runs `refresh()` (1649–1674): unworn charges dropped → reactions of AI actors decided (872–883) → HP and
  Mana cut to maxima → `checkOutcome()` → if nobody is current, `advance()` → drawing, save, AI timer.
- The end is therefore checked **after** the action, not inside it: everything an attack triggers still runs when the last
  enemy fell.

### 3.5 End of a turn (`endTurn`, 1741–1751)
Pure Spells refund if the turn held exactly one action and it was a spell: `min(missing, floor(spent × p/100))` (1728–1736); counters 0;
Royal Duel and Reforge end hooks; log "ends their turn"; `advance()`; log the next turn with its AP; `refresh()`. There are
no effect ticks at a turn's end. AP don't carry over.

### 3.6 Reactions (Hellish Rebuke, 785–907)
- Queued when a holder of a weapon with `mana-retaliation` takes damage from an enemy, both live, no reaction is resolving, Mana ≥ 50, fewer
  than 32 waiting (805–810).
- Valid at its turn (850–856): both alive, still enemies, still holding the item, Mana ≥ cost. Power = damage × 20/100 (not rounded),
  `hurt(attacker, power, fire, no crit, spell, "reaction")`.
- The party's (non-summoned) reaction opens a question and **blocks every action and the AI** until answered (858–861, 1677,
  4839, 6060). Others decide at once: use it when predicted damage > 0 and it kills, or predicted ≥ 5 (a tenth of the
  cost) and Mana after it ≥ 10% of the maximum (879–881). It costs no AP and can happen in anyone's turn.
- A reaction's damage never starts another (805, 866).

### 3.7 Waits
`scheduleAI` (1675–1683): the AI acts after `max(stage or setting delay (else 650 ms), phase flash rest + 100, boss intro rest + 100)`; the first
action of a turn has its own delay. Only while the battle view is open. `enemyAction` (6059–6077): stage busy → try later; dead current
actor → `endTurn`; nobody in reach → outcome check, else "has no one within reach" and `endTurn`.

### 3.8 Who can be reached (71–89)
`hostiles` = living of other teams. `opponents` = hostiles that aren't hidden by their own living summon (Summoner), then: a king in a royal
duel sees only his champion; an actor in a mutual `duel-lock` sees only his partner; everybody else doesn't see an actor who is locked
in a duel with another. Attack, Run, the enemy count and most area effects use `opponents`; Kugelblitz, Keening, Moneyshot's echo
and victory use `hostiles`.

### 3.9 The forecast (1301–1321)
A deep copy, ten `advance` steps; no regeneration, damage, potions' endings, boss hooks, AP losses. It does take Second Wind's heal, effect
expiry, skill expiry, stuns and summon durations. Differences from the real order: F28.

## 4. Actions

### 4.1 What one attacks with (391–429)
- Slots: primary and off hand, weapons only (410–418). `primary = primary hand || off hand || natural weapon || unarmed`. There is an
  **off-hand strike** only when both slots hold one-handed weapons (427); a two-handed weapon fills both slots but strikes once.
- Natural weapon: the enemy file's `naturalWeapon`, or `beast-claws` for anyone with the Beast class (395); numbers from
  `ForgeRules.naturalWeapon(kind, level)` (405). A Half-Beast's claws are only a name for unarmed (396–400).
- Cost 2 AP, unarmed 1 (428). One attack = 2 AP also with two weapons.
- **Families.** The battle knows two attack kinds only: `ranged` and `melee` (`normalizeWeaponType`, app:662; "melee" also for wands and
  staffs). Everything else that tells a dagger from a greataxe is numbers on the item from `ForgeRules` (GM3): base power, two scaling
  attributes with ratios, `critBase`, `critBonus`, `critDamage`, `armorPierce`, `hitBonus`, `finalPowerPercent`, `handed`, `isBow`, spear's
  `twoHandedPrimaryBonus`, quarterstaff's `unarmedBonuses`, a rune's `elementShare`.
- **Ranged**: the target's Evasion counts half (1793); Spell Rune answers it, melee traps, thorns and retaliation don't; extra: `incoming-ranged-hit-percent`,
  `incoming-ranged-armor-percent`, Arrowtip Rain. **There is no ammunition, reach, or rows.**

### 4.2 `attack(actor, target)` (2750–2788)
1. **Redirect** (2752, 2409–2442), may draw, before any check (F9):
   a. *Taunt*: other reachable enemies with a `taunt-chance`; the one with the highest Armor (ties: list order); one roll of its highest
      chance → becomes the target (2409–2418).
   b. *Phylactery guard* (GM13): no draw, single target only (2423).
   c. *Guardian ward*: the target's `guardian-ward` guardian, if alive and reachable: takes the blow, no draw (2428–2433).
   d. *Interceptor*: living, reachable teammates of the target with `intercept-ally-attack-chance` > 0 (Guardian 35); highest chance, then
      highest Armor; **one roll** (2434–2441).
   b–d look at the target after a taunt.
2. `actionAllowed("attack")`, target exists and is in `opponents` (2753); `spend` (2754); `actionSerial + 1` (2755).
3. **Seventh Cycle** (837–849): all charges of the attacker are released for the whole action: factor 1 + Σ percent/100, 10 per
   charge, 200 at 7. Charges gained during the action stay for the next.
4. Count the action (2757); one-handed (2758–2761) and unarmed (2763–2766) counters.
5. Phantom Step's bonus is spent, hit or miss (2768–2769). Multiplier M = `(1 + Σ active skills' offensePowerPercent/100) × (1 + phantom/100)`
   (1760–1764, 2770).
6. **Main strike** with M (2771). `firstStrikeUsed` (2772). `consumeSkill("durationAttacks")` (2773): active attack skills matching the
   weapon lose a use and end at 0 (1765–1776). So a one-attack skill doesn't cover the off hand.
7. **Off-hand strike** with `0.25 × M` if the (same) target still has HP (2774) — even if the attacker fell (F18).
8. Gambit's Second Chance: both missed, once per own turn: `ap = min(maximum, ap + refund)` (2775–2782).
9. Remember the target (2783–2784). `afterAttackEffects` of the skills that were active **before** the strike become timed effects on the
   attacker (2762, 2785, 2747).

### 4.3 `strike`: the hit roll (2612–2651) [ran]
- `A = (Accuracy + mark.hitFlat) × (1 + (Σ timed weapon-hit-percent for this kind + mark.hitPercent + hitPercent argument)/100) × (1 + incoming/100)`,
  incoming = the target's class `incoming-weapon-hit-percent` (all + kind) + for ranged its timed `incoming-ranged-hit-percent` (2626–2631).
- `E = Evasion × (ranged ? 0.5 : 1)` (stances, smoke and so on are already in Evasion).
- `hit% = clamp(round(100·A/(A + E)), 1, 100)` (engine:7–11).
- Guaranteed (`always-hit` weapon, class always-hit, or `incoming-weapon-hit-always` on the target): **no draw** (2634, 2650). Otherwise one roll; at
  100% it still draws.
- Moneyshot counts the attack before the roll, main hand only (2621–2623).

### 4.4 The critical roll (2632, 2652–2659, 2604–2611) [ran]
- chance c = weapon crit chance; with crit defense D on the target's armor and c > 0: `critChanceFromRating(rating − D)`; then
  `floor(c × (1 + class bonus/100))` (no carrier today) + Bloody Mary's +30 points against its targets if c > 0; clamp 0..100; + timed
  `crit-chance-percent` if the weapon could crit at all; ≤ 100.
- **Always crit** (True Shot, Execute, 6-sided Luck, Mad Revelation, unless crits are disabled): no draw, momentum untouched.
- Otherwise **one draw always, even at c = 0**: crit if `draw × 100 < critChanceAfterMisses(c, critMisses)` (2.8). If c > 0: crit → `critMisses` 0,
  else + 1. The counter is per actor, shared by both hands and all targets, and survives changes of c.
- Quasar Jet: bonus = `min(300, critChain × 30)` percent from the chain **before** this hit; then a crit raises the chain (≤ 10), a
  non-crit resets it (2656–2659). A miss leaves it.

### 4.5 Strike power and `hurt` (2660–2671, 2110–2270) [ran]
```
strikePower = (power + brawler) × M × (1 + S/100)
S = timed incoming-weapon-damage% on the target
  + "before its first turn" (target.turns == 0) + "first attack" (own turn 1, not used, main hand)
  + active attack skills' power% (vs race, vs class, by untouched) + repeated target%
  + weapon: vs race, vs wounded, vs larger max HP, chain, per Evasion
boost  = (fifth attack ? 1 + (crit ? 200 : 50)/100 : 1) × (Noble Hero ? 0.75 : 1)
pierce = weapon armorPierce + larger-HP pierce + Heartless Enricher's 100 in the off hand
hurt(target, strikePower × boost, element, crit, not a spell, actor, kind, pierce)
```
- brawler (melee, Tavern Brawler): roll 30, then `2 + floor(draw × 9)` (2661–2666).
- vs larger max HP (Giantslayer, 2443–2455): L = `max(0, (targetMax/max(1, ownMax) − 1) × 100)`; steps = `floor(L/20 + 1e-9)`; + `min(60, 10·steps)`% and
  20 pierce when steps ≥ 1.
- vs wounded (Stunted Sword, 1849): at or below 30% HP: 25%, goblins 50%. Winged Hussar: `floor(own Evasion / 4)`% (1856).
- untouched (Eminence, 1843–1846): `maxAmount × max(0, 1 − damageTaken / max(1, maxHp × 50/100))`.
- element = the enemy's `attackElement`, else the weapon's (with a rune: both, weighted) (1783–1785).

`hurt`, in order:
1. Lookups; **Joker's random damage draws first**: per effect roll `Luck × 0.2`; on success a second draw: `Luck × 0.1 + draw × (Luck × 0.4 − Luck × 0.1)`
   percent (2118–2124). It happens in **every** `hurt` by that attacker (echoes, thorn-like spells too), not in `directDamage`.
2. Power (2139):
   ```
   P = power × charge × (1 + (spell ? phaseSpellDamage : 0)/100) × (1 + hunterMark/100) × (1 + tacticalMark/100)
       × (1 + (class vs class + class vs race)/100)
       × (1 + (class outgoing + spell damage% + random + eminence + low-HP + reaver + stunned/quest + standards + artifacts)/100)
       × (1 + World Ender/100) × (target is elite ? 1 + Giantsbane/100 : 1)
   ```
   charge = Seventh Cycle's factor, 1 for reactions (2134). artifacts = `artifactDamagePercent` (570–579: Banner of Kings, vs race, Executioner's, Giantslayer Torc, Tide-turner) + First Light (581–585).
   A Forked Lightning strike takes the power as it is (2139). `eliteFoe` = boss, Empowered or Sparkling (186).
   - low-HP (Demon Lord): target below 50%; Reaver: below 35%, hard-coded (2130–2131); Executioner's Mark: below 30% (574).
3. Pierce (2140) = `clamp(argument + World Ender + (weapon kinds only: class pierce, general and by kind + Piercing Draught), 0, 100)`.
4. Armor (2141–2142) = target Armor × (1 + ranged-armor%/100 for ranged). **A spell ignores Armor.**
5. Crit bonus (2143) = class crit damage + (weapon kinds: weapon `critDamage` + Bloody Mary 25 + Duelist's Draught) + Dragonheart Ember.
   So a crit is ×1.25 to ×1.75.
6. Amount (2150) =
   `floor(damage(P, spell ? 0 : Armor × (1 − pierce/100), resistance(target, element, spell), crit, bonus) × incomingDamageFactor)`;
   "unreducible" (World Saver, or the flag): `floor(max(0, P) × critMultiplier)`, no armor, no resistance, no factor.
   Golden Apex's prism (single element "basic", 2146–2149): shuffles the 11 other elements with a random comparator (**24–27 draws
   seen, engine-dependent**, F23), takes 3, and adds four quarter hits, each with its own resistance, minimum 1 and floor.
7. Spell only: Monk's extra reduction: roll 10 each; `floor(amount × 0.8)` (2151–2155).
8. **Spell Rune trap** of the target, for an enemy's ranged or spell hit with amount > 0: `runeReduction(amount, rune %)`; the prevented part
   strikes back as trap damage (4.8) (2156–2164). This runs before the hit itself lands.
9. `applyCombatDamage` (4.7) → the real `amount`, which everything after uses (2166).
10. amount > 0: First Light spent (2167). From an enemy: Stormcatcher Mana (2170–2174) → Hexbane reflection: `hurt(attacker, amount × 25/100, element,
    spell)`, never again reflected (2177–2185) → Bloodmoon Chalice heals `floor(amount × 10/100)` (2187–2191) → fork memory (2193).
11. Elemental-armor Mana (no carrier) (2196); Transformer: + `10 × tier`% all stats for 3 turns after a non-basic tiered spell, never less than what
    runs (2197–2207); `lastDamageElement` (2208–2211); Element Siphon Mana, Mirror Mage reflection by `directDamage` (2212–2216).
12. `damageTaken += amount` (2217). amount > 0: World Saver ends: −35% team damage taken for 4 turns; World Ender ends and burns Mana
    (2219–2229); Focus Fire (2230–2233); effects counted in hits lose one (2234, 1910–1919); history (2235–2237); Heavy Knight's Ramping
    Defense +2% Armor, ≤ 100, for ever (2238–2246).
13. HP ≤ 0 and no Undead save: `logFall` (→ `noteFall`), standards, `notifySummonLost`, `recordCombatKill` (2248–2252). Else low-health triggers (2253).
14. Spell from an enemy: Sentry trap, then control traps, even when a barrier soaked all (2254–2256).
15. Boss mirror (2257), dream rebound (2259–2266), enemy count, Hunter's Mark refresh on a kill (2268).

**`incomingDamageFactor`** (1867–1909) = `max(0, 1 + X/100) × cores × ward`. X sums: class incoming (all, by kind, by the attacker's classes and race)
+ stance passives while in that stance + spell: drakeslayer, worn wards (**only the strongest**, the minimum), artifacts, held weapons,
− Sorcery Points steps + own beasts' passive for wolf, bear, griffon summons + Impshield (attacker impid or demon −15) + timed
`incoming-attack-damage-percent` (kind), `incoming-race-damage-percent`, `incoming-spell-damage-from-target-percent` + every living teammate's
`team-incoming-damage-percent` + **the attacker's timed `outgoing-attack-damage-percent`** (kind) + royal duel. cores = `max(0, 1 − living cores × amount/100)`.
ward (Soulbound Barrier, spells) = 1 − max(0, 50 − missing HP%/2)/100. **`directDamage` asks it with no attacker, kind or element (1980)**, so only what holds for
every hit counts there: general class percent, stance, beasts, timed entries without a kind list, team, cores.

### 4.6 After a landed strike, in order (2672–2726)
1. Log. 2. Fifth attack: 5% echo to every other hostile by `hurt(…, "bonus")` (2673–2680; F12).
3. `applyArmorHitEffects` if amount > 0 (2534–2597): melee: the target's armor `thorns`% back by `directDamage(reducible, physical)` → Vampiric armor heals
   `amount × lifesteal/100` (F5) → Thornknot 8% back → Leech Hook/Vampire's Fang → if the target lives: Burning Brand (roll 20; no
   draw against a debuff-immune), Frostbite (roll 15, same), Shatter Stone (−5% Armor, ≤ 3 stacks, 2 turns), Thunderhead (**roll 15 also against
   immune**), Venomglass (4% max HP, 3 turns, refreshed).
4. Critical on a boss with old wounds: `tearOldWound` (2682).
5. `applyUniqueWeaponHitEffects` (2456–2532): Fletcher (−20% Armor, −40% on a crit, each its own entry, "1 turn"; not vs debuff-immune; also at 0
   damage) → Wraithguard (melee: 10 × (rarity rank 1..7), ≤ 100, percent less damage until the next own turn) → Arrowtip Rain (ranged:
   25% to every other opponent, `directDamage`, reducible) → the weapon's own effects in item order: Claw of Beowulf's mark (**roll 35 if the target lives,
   also at 0 damage**), Anvil Hammer (`hurt(own Armor × 15/100 × M, physical, "bonus")`), Keening (40% to all other hostiles, exact and not
   reducible), Jackhammer and Kugelblitz splash (10%/15%, `hurt "bonus"`), First Comet (roll 25, needs damage and a living target), Kugelblitz' cost mark on every living enemy
   it or its splash damaged, Sunder (10% of the target's current Mana, floored, also at 0 damage; shared by the living, non-summoned party: equal
   parts, the remainder one each from the front; what is over a maximum is lost).
6. Active skills' on-hit effects (2320–2351): drain, −stats, Blood Supplies, bonus damage from max Mana (`hurt "bonus"`), stun or stun-chance (rolled before the
   immunity check), weapon theft on a crit.
7. Class weapon effects if the target lives (2352–2390): eaten poison → own poison (one per attacker, refreshed) → Hexblade → Nullblade's dispel (first positive
   timed buff) → null next spell → Echo Knight (`hurt(amount × (echo% + skill%)/100, kind)`; the passive once per own turn).
8. **Noble Hero**: `directDamage(target, amount, not reducible, element, actor, exact)`, then steps 3, 5, 6, 7 again without a crit (2697–2706).
9. Spells on the next melee attack, then unarmed bonuses (2707–2708, 2391–2408): `hurt(amount, spell = true, kind "melee")` (ignores Armor;
   Stormcatcher and Hexbane treat it as a spell, Spell Rune and the spell traps don't), drain, stat debuff, stun roll if chance and target alive (rolled before the immunity check).
10. Melee and attacker alive: the target's `melee-retaliation` (`hurt(actor, amount, fire, spell, kind "spell")`), also from a target
    this blow felled (2709–2712). It is a full enemy spell hit on the striker: his Spell Rune, Stormcatcher, Hexbane and spell
    traps answer it, and it spends the retaliator's World Saver/Ender (F31).
11. Ornn's Molten Edge (2714–2721), Rootbark's share of the blow back (`max(1, round(amount × p/100))`) (2723–2726).

A **miss** (2727–2739): Phantom Step arms +25%; a Fencer with one free sword ripostes once per own turn:
`hurt(actor, floor(weapon power) × 35/100, weapon element, kind "melee", weapon pierce)`, always hits, never crits.

Hit or miss: next-melee effects are used up (2740); **traps** (2741). Then `strike` returns whether it landed.

### 4.7 `applyCombatDamage(target, amount, attacker)` in order (686–771)
1. `floor`, ≥ 0; nothing if 0 or the target has no HP (687–689).
2. **Connected Balancer** (692–698): half (`floor`) off; each other living, non-inert ally (summons too) takes `floor(removed/allies)` by
   `directDamage` (every rule, attacker credited), before the wearer's own part goes on; nobody there → it is simply lost; a share is never shared again (529).
3. **Warding Cord** (700–709): the first hit from an enemy or without a source: −25%, floor.
4. **Barrier** (710–715). 5. **Second Chance Locket** if the rest would kill: 1 HP left, once (716–723).
6. **Tough-Out**: still lethal: roll 25 → 1 HP left, every time (726–734).
7. **Undying Draught** → 1 HP; else **Phoenix Tonic**: consumed, HP = `max(1, floor(maxHp × p/100))`, returns the HP lost and **skips 9 and 10** (736–750).
   5–7 don't apply at an unskippable boss phase (465–472).
8. HP falls, not below a phase's floor (752–753). 9. **Warden's Bell** (773–784): another living hero's Bell when HP is now below 30% (and
   above 0): barrier to at least `floor(maxHp × 15/100)`, once per hero.
10. **Damage-taken equipment** if still alive (785–811): Royal Trident (+5% all stats per stack, ≤ 3, 2 turns), Avalanche (every 7th: all opponents
    −30% Speed, 3 turns), Seventh Cycle +1 (≤ 7), Titanfall, Hellish Rebuke's reaction.
11. Boss credits (756–758). Returns the HP lost.
- **Lich** (no phylactery, Mana > 0), instead of 8–11: HP down to 1 first, the rest from Mana 1:1, and only what Mana can't cover takes the last HP; the
  returned number counts HP and Mana (761–770).
- Overkill is not counted: `amount` is at most the HP there was. So drains, thorns and echoes of a killing blow are small.

`directDamage(target, amount, reducible, element, attacker, bypassBarriers, exact)` (1979–1999): `floor(amount × (reducible ? incomingDamageFactor(target) : 1) ×
(exact ? 1 : 1 + artifactDamagePercent/100))`; **no Armor, no resistance, no crit**; then 4.7 (or straight HP loss with `bypassBarriers`), `damageTaken`, history, fall. It
doesn't touch First Light, momentum, traps.

### 4.8 Traps answered in this half (2030–2109, 2156)
- One trap of a type is used per trigger; `remainingTriggers − 1`, gone at 0 (2030–2037).
- Trap damage to a foe (2038–2050): `raw = trapDamage(foe.maxHp, cap, %)`; `floor(raw × (1 + trap%/100))`; `rules.damage(that, Armor × (1 − trap pierce/100))`;
  then `directDamage(reducible, physical, attacker = trap's bearer)`.
- After every weapon strike, hit or miss (2741): **melee**: a Spring Trap on the target, else on the first of its team in list order (2054);
  then the target's Sentry (any weapon); then control traps if the bearer lives, in this order: melee: Tripwire (AP loss), Weighted Net
  (stun 1 turn); any: Smoke (+20% Evasion to the whole side until the owner's next turn), Gravity Well (every living non-inert enemy loses AP).
  A trap set off by a miss is meant (notes, "hit or miss").
- After every enemy **spell** hit (2254–2256): Sentry, then Frost Glyph (−25% Speed, 2 turns), Smoke, Gravity Well.
- An off-hand strike triggers traps of its own.

### 4.9 Guard, Evade, Meditate, Run (4806–4835) [ran]
- **Guard / Evade**: 2 AP; replaces the other stance; `{type: "stance", name, expiresTurn: turns + 1}`, so until the next own turn starts; counts a
  defensive action. Can be switched in the same turn at full cost. Effect in 2.3.
- **Meditate**: 4 AP; `min(missing, floor(0.2·maxMana + 0.5·Mind + 0.2·Luck))`.
- **Run**: 1 AP; one roll of `escape(speed, luck, fastest opponent)`, 5–100%; a success ends the battle "Escaped" for the whole party. Any
  controlled hero can try, as often as AP allow.

### 4.10 The order of random draws in one weapon attack
A port that feeds a scripted `Math.random` must draw exactly here:
1. taunt roll — if a taunter other than the target is in reach
2. interceptor roll — if a teammate of the (new) target has a chance and no guard or ward took the blow
3. hit roll — unless guaranteed. On a miss go to 14.
4. crit roll — unless always-crit
5. per Tavern Brawler effect: roll, on success the amount
6. `hurt`: per Joker effect: roll, on success the size; prism shuffle
7. Spell Rune's counter (its victim's 8–9)
8. `applyCombatDamage`: Balancer shares first (each ally's own 8–9), then Tough-Out
9. on 0 HP: Undead save roll (only if the element isn't holy, nature, blood); a low-HP summon arms itself (Titanfall in 4.7; Druid's
   beast: pick, then arming)
10. Moneyshot's echoes: 6–9 for each
11. thorns → Thornknot (8–9 of the attacker) → Burning Brand, Frostbite, Thunderhead
12. weapon effects in item order (mark roll, stun roll, 6–9 of each splash), then skills (stun-chance), echo (6–9)
13. Noble Hero: 8–9, then 11–12 again; next-melee effects: 6–9, stun roll; retaliation, molten
14. traps: Spring, Sentry (8–9 of the attacker)
15. the off hand: again from 3

A plain human hero hitting a plain enemy: two draws (hit, crit), one when he misses [ran].

## 5. Effect types the battle reads in this half

Carriers: **C** class (rank effect, passive, or an active skill's `effects`), **R** race, **S** spell, **P** consumable, **A** artifact, **W** held masterwork
weapon, **D** worn masterwork armor or shield (`effects` of the item), **T** timed effect on an actor (part 6), **E** enemy file. Amounts are today's data
(artifacts and masterworks at their full level; some grow with it). "Σ" = several add up, "max" = the best counts, "each" = applied one after the
other. Class effects that only feed `calculateClassEffects` totals are in 5.6.

### 5.1 Reading the sheet, reach and turn order
| Type | What it does | Line | Stacking, cap | Carriers |
|---|---|---|---|---|
| `stat-percent`, `all-stats-percent` | attribute % | 114 | Σ | T |
| `stat-permanent-percent` | attribute %, joins the permanent sum | 118 | Σ | T; also C, A, R by app:1205 |
| `defense-percent` (target armor/evasion) | 2.3 step 5 | 132 | Σ | T |
| `defense-flat` | after the stance | 133 | Σ | T |
| `defense-permanent-percent` | 2.3 step 4 | 121 | Σ | T, C, R |
| `stance` | Guard/Evade | 134, 1872 | one | T |
| `stance-bonus-percent` / `party-stance-bonus-percent` | stronger stance, own / whole side | 135 | Σ | C enlightened, diviner, bulwark, spellbreaker / strategist, general |
| `stat-percent`, `defense-percent`, `defense-flat` in a passive's `targetEffects` | on enemies of lower level | 203, 264 | each / Σ | C great-beast 7 (Strength −5, Evasion −20) |
| `party-stat-percent` | side's attributes | 210 | each | C reveler, strategist, general, flagbearer |
| `share-artifact-stats-percent` | 25% of relic attributes to allies | 217 | each | C relic-warden 3 |
| `allied-base-stats-percent` / `enemy-base-stats-percent` | aura +10 / −10 | 224 | Σ in one | C hero 2 / demon-lord 2 |
| `combat-all-stats-percent-per-turn` | +3% per own turn, ≤ 5 turns | 231 | each | C soldier 4 |
| `conditional-stats-percent-vs-higher-max-hp` | +15% | 239 | first | R lamia |
| `turn-and-speed-lock` | no Speed loss, no meter loss | 108, 110 | flag | W Peace and Balance |
| `turn-meter-gain-percent` | meter speed | 1237 | Σ | C chronomancer 3 (+8) |
| `turn-start-ap` | AP maximum | 319 | Σ, floor | T Draught of Haste |
| `first-turn-ap` | +1 AP on own turn 1 | 1294 | Σ | A Hourglass of Haste |
| `untargetable-while-own-summon-alive` | hidden | 69 | flag | C summoner 3 |
| `duel-lock` | mutual reach | 73–76 | first | T (GM8) |
| `skills-sealed`, `flee-disabled` | no skills / no running | 324–325 | flag | T |
| `spellcasting-disabled` | no spells | 323 | flag | R undead |
| `control-immune` | no lost turns, no AP loss | 184, 1243, 1274 | flag | T Potion of Steadfastness |
| `debuff-immunity` / `debuff-immune` | debuffs refused (6.4) | 180 | flag | R satyr / T |
| `next-spell-penalty`, `storm-alternation-charge`, `spell-cost-percent`, `spell-power-percent`, `spell-miss-chance`, `incoming-spell-miss-chance` | spell numbers (GM7) | 442–451, 2843–2846 | | T, C, R |
| `ki-pool-percent-level`, `ki-regen-turns` | Ki pool = `max(1, floor(level × p/100))`; + n every N own turns | 333, 953 | Σ / each | C ki-warrior |

### 5.2 Turn start
| Type | What it does | Line | Stacking | Carriers |
|---|---|---|---|---|
| `low-hp-turn-start-heal-percent` | 9% below 25% HP | 941 | each | A Second Wind |
| `team-turn-start-restore-percent` | 5% HP, 5% Mana to the side | 968 | Σ | C hero 2 |
| `turn-start-restore-percent` | heal/Mana % | 978 R, 995 C passive, 1013 C rank, 1033 T | each | R troll; C dragonkin, energist, sylvan; T |
| `blood-supply-turn-restore` | 10%/5% for one supply | 1000 | each | C vampire 2 |
| `turn-start-max-hp-loss-percent` | burn | 1019 | each entry | T: A Burning Brand, molten burn, skills |
| `class-poison` | poison: amount + % of max HP | 1025 | one per owner/key, each ticks | T |
| `delayed-hp-loss-percent` | % of **current** HP when it ends | 1039 | each | T |
| `turn-start-heal-percent` / `turn-start-mana-percent` | 2–3% / 2% | 632, 637 | Σ | A Morning Dew Vial, Worldtree Acorn / Mana Drip Stone |
| `turn-start-cleanse-chance` | 20% to lose a random debuff | 640 | until one works | A Cleansing Bead |
| `turn-start-star` | Holy spell hit, 15% of max Mana | 649 | each | A Starfall Orb |
| `potion-barrier`, `undying` (ending) | 3.3 step 16 | 915–922 | each | T |
| `set-resources-flat`, `stun` in `onExpireEffects` | when a skill ends | 1056, 1064 | each | C vampire-lord, joker |

### 5.3 Attacking: weapon and attacker
| Type | What it does | Line | Stacking | Carriers |
|---|---|---|---|---|
| `weapon-hit-flat` / `weapon-hit-percent` | Accuracy | 2283, 2297 / 2628 | Σ | T |
| `incoming-ranged-hit-percent`, `incoming-weapon-hit-always` | on the target | 2629, 2634 | Σ, flag | T |
| `always-hit` | no roll | 2290 | flag | W Quasar Jet |
| `weapon-crit-always` | no crit roll | 2282 | flag | C sharpshooter, assassin, jester, madman (skills) |
| `crit-chance-percent`, `crit-damage-percent` | points of chance / damage | 2632, 2143 | Σ | T; A Dragonheart Ember (damage +40, also spells' flag, no crits there) |
| `crit-vs-targets` | +30 chance, +25 damage vs Monster class, undead | 1853 | Σ | W Bloody Mary |
| `weapon-crit-percent-vs-class` | × chance | 2607 | Σ | none |
| `critical-chain-damage-percent` | +30% per crit in a row, ≤ 300 | 2656 | first | W Quasar Jet |
| `fifth-attack-boost` | +50%/+200%, echo 5% | 2621 | first | W Moneyshot |
| `second-strike` | −25%, twice | 2625 | first | W Noble Hero |
| `weapon-power-from-armor-percent` | 20% of Armor as power | 2288, app:3621 | Σ | W Jackhammer |
| `damage-percent-vs-wounded`, `damage-per-evasion`, `damage-and-pierce-vs-larger-max-hp` | 4.5 | 1850, 1856, 2447 | Σ | W Stunted Sword, Winged Hussar, Giantslayer |
| `damage-percent-vs-race`, `damage-percent-vs-slower`, `bonus-basic-attack-percent` on a weapon | | 1859, 2647, 2649 | Σ | none |
| `offhand-armor-pierce-percent` | 100 in the off hand | 2602 | Σ | W Heartless Enricher |
| `prism-basic-damage` | Basic damage in four elements | 2146 | flag | W Golden Apex |
| `armor-break-on-hit` | Fletcher | 2460 | each hit its own | W Fletcher |
| `mark-on-hit`, `bonus-damage-from-armor-percent`, `unreducible-cleave-percent`, `cleave-percent`, `stun-on-hit-chance`, `spell-cost-mark-on-damage`, `party-mana-drain-on-hit-percent` | 4.6 step 5 | 2488–2520 | item order | W Claw of Beowulf, Anvil Hammer, Keening, Jackhammer + Kugelblitz, First Comet, Kugelblitz, Sunder |
| `mana-retaliation` | 3.6 | 806, 853 | first | W Hellish Rebuke |
| `all-stats-on-damage` | +5% per hit taken, ≤ 3 | 790 | stacks | W Royal Trident |
| `summon-empowerment` | summons +40% HP, +40% Mana, +30% damage | 2894 | Σ | W Staff of the Guild |
| `damage-percent-vs-low-hp` | Demon Lord 50% below 50; Reaver 10% below 35; Executioner 20% below 30 | 2130, 2131, 574 | Σ | C, A |
| `damage-percent-vs-race` (artifact) | | 573 | Σ | A |
| `damage-percent-vs-larger-max-hp`, `low-hp-fury`, `first-strike-damage-percent` | +15%; +20% and +10 Evasion below 50%; +20% first hit | 575, 577/591, 584 | Σ | A Giantslayer Torc, Tide-turner Compass, First Light Pin |
| `party-damage-armor-percent` | +12% damage and Armor for the side | 673 | Σ over wearers | A Banner of Kings |
| `battle-start-weapon-power-percent`, `battle-start-party-stats-percent`, `battle-start-barrier-percent` | start of battle | 659, 669, 664 | timed / timed / max | A Warcry Horn, Rallying Banner Pin, Ironskin Phial |
| `evade-next-attack-percent` | after a dodge +25% | 2730 | max | A Phantom Step Pin |
| `ranged-splash-percent` | 25% to other opponents | 2599 | Σ | A Arrowtip Rain |
| `weapon-lifesteal-percent` / `damage-lifesteal-percent` | drains | 2557 / 2187 | Σ | A Leech Hook 3, Vampire's Fang 6 / Bloodmoon Chalice 10 |
| `on-hit-burn`, `-slow`, `-armor-shred`, `-stun-chance`, `-poison` | 4.6 step 3 | 2564–2590 | one entry per wearer | A Burning Brand, Frostbite Charm, Shatter Stone, Thunderhead Crown, Venomglass Vial |
| `repeat-target-damage-percent`, `first-attack-damage-percent`, `weapon-damage-before-first-turn-percent`, `melee-random-bonus-damage`, `random-damage-percent`, `damage-percent-by-untouched`, `damage-percent-vs-stunned`, `damage-percent-vs-quest-target` | 4.5 | 2646, 2636, 2636, 2661, 2118, 2126, 2132, 2132 | Σ | C barbarian, ambusher, hunter + assassin, brawler, joker, eminence, dreamweaver, bounty-broker |
| `weapon-power-percent-vs-race`, `-vs-class`, `-by-untouched` (active skill) | 4.5 | 2641–2643 | Σ | C paladin, demon-hunter, monster-hunter, eminence |
| `next-damage-unreducible`, `next-damage-overload` | World Saver, World Ender | 2128–2129 | first | C hero 3, demon-lord 3 |
| `next-melee-attack`, `unarmed-bonus-damage` | 4.6 step 9 | 2638–2639 | each | T |
| `lifesteal-percent`, `target-all-stats-percent`, `blood-supplies-flat`, `bonus-damage-max-mana-percent`, `stun`, `stun-chance`, `steal-equipped-weapon-on-crit` | skills' on-hit effects | 2323–2338 | each | C |
| `poison-on-hit`, `enhanced-poison-on-hit`, `weapon-poison`, `hex-on-hit`, `dispel-on-hit`, `null-next-spell-percent`, `echo-next-attack-percent` | 4.6 step 7 | 2355–2384 | one per attacker | C poisoner, hexblade, nullblade, echo-knight; T |
| `gambit-miss-refund-ap` | | 2776 | Σ | C gambit 3 |
| `elite-damage-percent`, `armor-pierce-percent` | Giantsbane; Piercing Draught | 2139, 2140 | Σ | T |
| `outgoing-attack-damage-percent` | read on the attacker, in the target's factor | 1899 | Σ | T |
| `molten-strike` | | 2714 | each | T (GM13) |

### 5.4 Being hit
| Type | What it does | Line | Stacking | Carriers |
|---|---|---|---|---|
| `element-resistance`, `element-resistance-percent` | 2.5 | 1798, 1811, 1813 | Σ | W Bloody Mary; A Ashen Ward, Thunderstone Earring; T; C assimilator |
| `incoming-weapon-damage-percent` | in the strike's S | 2635 | Σ | T |
| `incoming-spell-damage-percent` | race, class, timed: part of the resistance; D, A, W: in the factor (4.5) | 1816–1826; 1879–1884 | Σ; D only the strongest | R, C, T; D, A, W |
| `incoming-attack-damage-percent`, `incoming-race-damage-percent`, `incoming-spell-damage-from-target-percent`, `team-incoming-damage-percent` | 4.5 factor | 1893, 1876 + 1894, 1895, 1897 | Σ | T; D Impshield |
| `incoming-spell-damage-percent-vs-race`, `-per-sorcery-points`, `animal-summon-incoming-damage-percent`, `stance-incoming-damage-percent` | same | 1874, 1887, 1875, 1873 | Σ | C drakeslayer, sorcerer, wildwarden, enlightened + bulwark |
| `incoming-spell-extra-reduction-chance` | roll 10 → −20% | 2152 | each | C monk 8 |
| `incoming-ranged-armor-percent` | Armor against ranged | 2141 | Σ | T |
| `missing-hp-spell-ward` | 4.5 ward | 1906 | max | D Soulbound Barrier |
| `defense-cap` | 2.3 step 7 | app:1240 | min | D Godforged Plate; C madman; R elemental |
| `shared-burden`, `first-hit-guard-percent`, `death-save`, `lethal-survive-chance`, `undying`, `rise-again-percent`, `lich-mana-barrier`, `ally-low-hp-barrier` | 4.7 | 532, 702, 717, 727, 737, 738, 685, 777 | first | D Connected Balancer; A Warding Cord, Second Chance Locket; D Tough-Out; T; T; C lich; A Warden's Bell |
| `damage-charge`, `avalanche-counters` | 4.7 step 10 | 799, 798 | per item | D Seventh Cycle, Avalanche |
| `melee-thorns-percent`, `melee-hit-guard-per-rarity` | | 2551, 2470 | each / max | A Thornknot Brooch, Wraithguard |
| `spell-hit-mana-percent`, `spell-reflect-percent`, `all-stats-on-nonbasic-spell-damage-per-tier` | 4.5 | 2170, 2178, 2199 | Σ / max / each | A Stormcatcher Coil; D Hexbane Coat, Transformer |
| `restore-mana-on-elemental-hit-percent` | | 2019 | strongest | none |
| `mana-from-elemental-spell-damage`, `reflect-spell-damage-percent` | | 2214, 2215 | each | C element-siphon, mirror-mage |
| `armor-percent-on-weapon-hit` | Ramping Defense | 2239 | grows ≤ 100 | C heavy-knight 5 |
| `melee-retaliation`, `melee-retaliation-percent`, `fencer-riposte` | | 2709, 2723, 2732 | each / each / first | T, T (Rootbark), C fencer 3 |
| `taunt-chance`, `guardian-ward`, `intercept-ally-attack-chance` | 4.2 | 2411, 2428, 2436 | max | T, T, C guardian 3 |
| `hunter-mark`, `tactical-mark` | the target's marks | 2111, 2125 | first | T (GM8) |
| `trap-*` | 4.8 | 2030–2109, 2157 | team limit | T |
| `inverted-mercy`, `spell-rebound-percent` | dream laws | 481, 2259 | | T (GM13) |
| `healing-disabled`, `healing-received-percent`, `healing-given-percent` | 2.7 | 178, 503–507 | D: Σ, A: product | R undead; D Doctor's Orders; A Triage Pouch, Mender's Thimble |
| `death-save-decay` | 80%, −20 each time it works; not vs holy, nature, blood | 1923 | first | R undead |

### 5.5 Falls and rewards
| Type | What it does | Line | Stacking | Carriers |
|---|---|---|---|---|
| `kill-restore-percent` | every living wearer of the other side | 601 | each | A Battle Hymn Chime 5/5, Soulharvest Sickle 15/0 |
| `party-revive` | 7.2 | 612 | one per wearer | A Phoenix Plume |
| `kill-turn-advance` | meter +200 | 1946 | Σ, ≤ 999 | C reaver 3 |
| `spread-affliction-on-kill` | the first matching affliction to another enemy | 1948 | each owner | C plaguebinder 3 |
| `summon-death-resource-percent` | 5%/5% to the owner | 1966 | each | C soul-shepherd 3 |
| `money-percent`, `all-money-percent`, `exp-percent` | 7.4 | 1481, app:490, 1515 | Σ, max, Σ | A Bandit's Coin, Treasure Seeker, Studious Quill |
| `salvage-supply-chance` | camping supplies | 1488 | max | C scavenger 3 |
| `archive-enemy-spells`, `persistent-summon` | 7.6 | 1455, 1624 | flag | C archivist, pactkeeper |
| `single-spell-turn-mana-refund-percent` | 3.5 | 1728 | Σ | C spellcaster 7 |
| `prediction-upgrade` | Foretell | 1711 | first | C diviner 7 |

### 5.6 Class effects read as totals
`addClassEffect` (app:686–935) turns every rank effect, passive effect and **active skill's `effects`** into sums. The battle reads from them:
`incoming-damage-percent` (app:744), `incoming-attack-damage-percent` (746), `outgoing-damage-percent` (751), `damage-percent-vs-class`/`-race` (753–762),
`incoming-damage-percent-vs-class`/`-race` (763–773), `outgoing-damage-percent-per-enemy` (774), `weapon-armor-pierce-percent` (778),
`critical-damage-percent` (783), `equipment-armor-percent` (784), `stun-immunity` (788), `action-restriction` (789), `experience-reward-multiplier` (792),
`action-points-flat` (793), `stance-bonus-percent` (794), `enemy-money-percent` (798), `summon-base-stats-percent` (800), `masterwork-drop-chance-flat` (803),
`unarmed-*` (806–810), `incoming-weapon-hit-percent` (811), `defense-*` (818–840), `weapon-hit/power/crit-*` (841–855), `weapon-power-multiplier` (856),
`weapon-scaling` (857), `weapon-crit-disabled` (864), `weapon-hit-always` (866), `spell-*` (878–934), `element-resistance-percent` (692), `trap-*` (717–721),
`poison-on-hit` (729), `echo-weapon-hit` (734), `fencer-*` (737–742). **The same type string on a timed effect is another thing: only the types in 5.1–5.4
marked T are read there** (F29).

## 6. Timed effects

### 6.1 Storage
An entry of `actor.effects`: `key, name, type, target, amount, hp, mana, attackKinds, element, elements, excludedElements, raceIds, weaponType,
sourceActorId, healerId?, burnPercent?, burnTurns?, aftermath?, healPercent?, poisonId?, unpreventable, unremovable, remainingHits, expiresTurn` (4499–4524),
plus fields of special entries pushed by hand (`ownerId`, `percentMaxHp`, `itemPoison`, `stacks`, `smokeOwnerId`, `remainingTriggers`, `cap`, …). The array order is the order of
application; it decides which mark, buff or poison is found first.

`applyTimedEffects(actor, key, name, effects, healer)` (4492–4526), each effect in turn:
1. skipped without a finite `durationTurns` or `durationHits`, or without a finite amount, hp or mana (4494);
2. skipped if the actor is debuff-immune, it is a debuff by 6.4 and not `unpreventable` (4495);
3. full key = `key:type:target|"all":element|elements joined "+"|excluded joined "!"|"all"` (4496–4497);
4. **an entry with the same full key is replaced** (4498): refreshed, never stacked; it moves to the end of the list;
5. `expiresTurn = actor.turns + max(1, N)`; hits only: `Number.MAX_SAFE_INTEGER` (4523).

### 6.2 Stacking
- Same source (key) and type: refresh. Different sources: they add up as summed percents in one bracket.
- Real stacks: Royal Trident (amount × stacks under one key, 791–794), Shatter Stone (`stacks`, 2577–2580), Fletcher (a new key per hit, 2464),
  Ramping Defense (one entry whose amount grows, 2241–2244), Nullblade's penalty (F25).
- One of a kind on an actor: `stance` (4811), `stun` (all existing stuns are removed first), one poison per attacker (2369), one artifact burn, slow,
  shred, poison per wearer (2566, 2572, 2577, 2593).
- A stun replaces a longer one by a shorter one (F8).

### 6.3 Time
- The unit is the **bearer's own turns**. Removal at its turn start when `expiresTurn ≤ turns` (1050), after the ticks (3.3).
- Put on in someone else's turn, N = until the start of the bearer's Nth next turn: burns, poisons, regeneration tick N times; a debuff
  covers N − 1 full own turns and the time between. **N = 1 on an enemy covers only what happens before its next turn** (Fletcher's
  "1 turn", F2).
- Put on oneself in one's own turn, N counts the current turn as the first.
- Battle-start artifacts add 1 so that "2 turns" means two own turns (661, 670); active skills carried into a battle too (6648).
- A stun is noticed before removal (1241), so N turns cost N turns.
- `remainingHits` falls by 1 per damaging hit of a matching kind and the entry goes at 0 (1910–1919); matching: `incoming-attack-damage-percent` (kind),
  `incoming-spell-damage-percent` (spell), `incoming-ranged-armor-percent` (ranged), `incoming-weapon-damage-percent` (melee, ranged).
- Everything ends with the battle (1365).

### 6.4 Buff or debuff: two lists that differ (F15, F16) [ran]
| | "can be refused" `isDebuffDefinition` 4486–4491 | "can be cured" `isRemovableDebuff` 3993–3999 |
|---|---|---|
| used by | debuff immunity in `applyTimedEffects` | Cleansing Bead 641, cures, random-debuff spells |
| `stun` | yes | yes |
| `flee-disabled` | yes | no |
| `stat-`, `all-stats-`, `defense-`, `weapon-hit-` percent/flat, permanent ones | amount < 0 | amount < 0 |
| `incoming-weapon-`, `-spell-`, `-attack-damage-percent` | amount > 0 | amount > 0 |
| `incoming-damage-percent` | no | amount > 0 |
| `incoming-race-damage-percent` | amount > 0 | no |
| `healing-received-percent` | **any amount but 0** | no |
| `hunter-mark`, `delayed-hp-loss-percent`, `turn-start-max-hp-loss-percent`, `incoming-weapon-hit-always` | no | yes |
| `class-poison` | checked where it is applied | only by `cure` (3983) |
| `spell-power-percent`, `outgoing-attack-damage-percent`, `element-resistance-percent`, `spell-cost-percent` below 0, `root-ap`, `next-spell-penalty` | no | no |

`unremovable` entries can't be cured (3994). Effects pushed by hand check `debuffImmune` themselves (2335, 2366, 2402, 2461, 2510, 2563, 2716, 1064).
Nullblade's dispel takes the first entry with amount > 0 of: stat, all-stats, defense flat/percent, spell-power, weapon-power, incoming-damage (2378); with
that sign rule it would also strip a harmful positive `incoming-damage-percent`, which nothing applies.

### 6.5 Immunities
- `debuffImmune` = Satyr or a timed `debuff-immune`. `controlImmune` = that or `control-immune` (180, 184).
- Class `stun-immunity` (Stonebreaker) stops stuns only.
- Stuns from weapon hits, skills' hits and the Weighted Net ask `debuffImmune` + class, **not** `control-immune` (2075, 2335, 2402, 2510, 2585); the stun
  is then listed on a drinker of Steadfastness but costs no turn (1243). Spells and items ask `controlImmune` (4173, 4183).

## 7. Defeat, victory, loot, EXP

### 7.1 A fighter falls
Through `hurt` (2248–2252) or `directDamage` (1990–1996), on HP ≤ 0:
1. Undead save (1920–1932): not for inert, not when one of the hit's elements is holy, nature or blood; `roll(chance)`, chance starts at 80 and
   drops by 20 with each success; 1 HP.
2. `logFall` (3467–3477): lich and star cases, else log and `noteFall`.
3. `dropStandards` (1972–1978): the owner's Battle Standards collapse.
4. `notifySummonLost` (1961–1971): once per summon; a living owner with Soul Shepherd gets 5% HP and 5% Mana.
5. `recordCombatKill(attacker, target)` (1933–1960): not for summons, not own side, once per target (`defeatCredited`). A summon's kill goes to its
   owner. + 1 `combatKills`; + 1 per class of the victim in `classKills`; + 1 in `raceKills`; Reaver's meter; Plaguebinder's spread (the first
   poison, negative defense or spell penalty of the victim, to the first other enemy, remaining turns kept, ≥ 1); at 3 kills
   in a battle `multiKillCombats + 1`, once.

Burns, delayed losses (3.3) and summons going home don't come this way (F7): only `noteFall`, or `notifySummonLost`.

`noteFall(target)` (598–618), once per fall: every living wearer of the **other** side restores by Battle Hymn Chime/Soulharvest Sickle (HP
`max(1, floor)`, healing rules; Mana floor), also for fallen summons; then, if a hero fell, the Phoenix Plume.

### 7.2 Phoenix Plume (598–628, 1046, 1233, 1239)
- The first hero of the side in list order (the fallen one included, also a dead one) that wears a Plume not used this battle is marked
  `pending` for this fallen. One pending rise per fallen.
- The rise: at the wearer's next turn start, if he lives (after regeneration and burns), or, for himself, when his own turn comes:
  he keeps his place and meter. HP `max(1, floor(maxHp × 30/100))`. The entry is used up even if the friend already lives.
- It doesn't hold off defeat: nobody else standing → the battle is lost at once (F21).

### 7.3 `checkOutcome` (1632–1647), after each action
1. Rewards of all newly fallen enemies (7.4). 2. No living, non-summoned party member → **Defeat**. 3. Else no `hostiles` of the hero left (summons
count, inert objects count while they have HP) → solo survivor counter, flawless counter (living party heroes with `damageTaken` 0),
bound familiar's growth (≤ 10), **Victory**, loot window.
Both sides down → Defeat, but the EXP and silver of step 1 stay.

### 7.4 Rewards per fallen enemy, and the order of draws (1472–1527) [ran]
For each enemy, in list order: not a summon, not yet awarded, HP ≤ 0, not a lich held by his phylactery.
1. EXP = `floor(enemyExperience(level) × class multiplier × (empowered 1.2) × (sparkling 11) × file multiplier)`. The class multiplier is the
   **enemy's own** (`raid-boss` ×3) (1478–1479).
2. Silver = `max(1, ceil(max(1, level) × 3 × (1 + (hero's class enemyMoney% + Σ Bandit's Coins of the party)/100) × (1 + best Treasure Seeker%/100) ×
   file multiplier))` (1481–1483). Treasure Seeker counts from all companions' sheets, also fallen ones (app:487).
3. Both are added to the battle's totals (1484–1485).
4. **Gear** (1487, 1396–1400): the enemy's inventory without `noDropItems`, `droppable: false`, `automaticDrop: false`, in order. One draw per weapon,
   armor or artifact that is not masterwork/exotic: roll 40. Masterworks, exotics and consumables drop without a draw.
5. **Salvage** (1488–1489): a living Scavenger: roll 15 → camping supplies.
6. **Ingredients** (1491, alch:99–111): a boss: pick of its two, then `draw × 100 < 35` for the other. Others: 1 try at 25% (Empowered or
   Sparkling: 2 tries at 50%); each success draws once more for the weighted pick right away. No list → no draw.
7. **Drop table** (1492–1509), each entry in order:
   - an Exotic without Limitless: skipped, no draw (1495);
   - guaranteed = first kill not yet recorded, or `guaranteedUntilClaimed` not claimed and not already in this loot (1497);
   - the first kill is recorded now, dropped or not (1498–1501; F21);
   - forbidden items: no draw; guaranteed: no roll; else roll(`chance × (Limitless and masterwork ? 2 : 1) + luck bonus`), luck bonus only for
     masterwork and exotic = `max(0, Luck) × 0.05 + class flat` of the **hero** (1496, 1503, 1565);
   - **one draw for the quantity, always**, `min + floor(draw × (max − min + 1))` (1507).
8. Sparkling (1510, 1580–1585): both rolls first (70 and 5, + luck bonus, ×2 in Limitless), then a weighted pick for each success: all masterworks,
   weight 1, Moneyshot and Treasure Seeker 5.
9. Exotic extras, Limitless only (1511, 1590–1600): Sparkling or Empowered: roll 4 + luck bonus → Connected Balancer. Anatemis at level 200: a pick
   of the five, then roll 1 for another pick.
10. EXP to the hero if below the cap (100; 200 in Limitless): `floor(reward × (1 + Studious Quill%/100))`, **alive or not**; silver to the hero's
    purse; EXP to each companion **with HP** and below the cap, with their own Quill (1515–1518). Nothing is shared out: everybody gets the full amount.
    No level-up here (the sheet does it).
11. Guild loot (`Guild.onEnemyDefeated`) (1521).
12. **The 1% artifact** (1522, 1528–1542): not for bosses and inert: roll 1; then rarity by weight (uncommon to legendary, `rarityWeight` with
    bands ≤ 15 common, ≤ 30 uncommon, ≤ 60 rare, ≤ 90 epic, above legendary: 60 on the band, 18/distance below, 4/4^(distance − 1) above;
    shop:39–55), then a pick of that rarity.
13. `lootAvailable` = this enemy added loot (1524).

`addEnemyLoot(ids, chanced)` (1409–1418), called at once by each step: a masterwork or exotic is **forged at the hero's level** (its draws come here:
`generateMasterwork`, forge:1401–1437; none for artifacts, which take the hero's level); if `chanced` and the party has a Heavy Knight and
a Jester, one roll 20 per item for a second copy. Chanced are: salvage, table entries below 100% that weren't guaranteed, steps 8 and 9.

Example [ran]: a level 8 Forest Orc: 113 EXP, 24 silver, 5 draws (2 gear, 1 ingredient, 1 table entry, 1 artifact); a wolf 4.

### 7.5 `finish(result)` (1347–1383)
`active` false, `result`, `ap` 0, reactions and charges gone. Victory: Church, Hearth, Limitless hooks. Escape: the guild objective is avoided. Then for
**every** actor: effects, charges and equipment summons cleared, all skills inactive, `skillExpiry` empty (cooldowns in `activeSkills` stay).
Nobody is healed. HP and Mana stay as they are, also 0 HP. Barriers, `ki`, `counter`, `critMisses` die with the battle object.

**Defeat** costs nothing but the way: no item, silver or EXP is lost, nobody is healed (1322–1346, 1371–1377). The party is put into the nearest
settlement of its region, else along `safeRetreatRegionId`; destination, route, pending encounter, pending region change and encounter clock
cleared. No settlement → stays. A hero with 0 HP can't start a battle (6569). Loot found so far is not offered (1420).
**Escape**: EXP and silver of the fallen stay; loot is not offered.

### 7.6 The loot window (1419–1468)
Opens after **every** victory, also without loot ("The enemies carried no usable items.", 1430), and shows silver and EXP (0 EXP for a hero at
the cap, 1426–1427). Keep all or leave all (`resolveLoot`, 1436–1453): keeping adds the droppable items to the hero's inventory, claims
`guaranteedUntilClaimed` entries and counts `lootEnemiesCollected`. EXP and silver were already paid (7.4). Then an Archivist may keep one observed spell of a tier
≤ his highest (1454–1468).

### 7.7 Arming the enemies: draws before the first turn (1386–1394, forge:1725–1773) [ran]
At `startRoster`, enemy by enemy in list order (summons when they appear). Only catalogue items with `forgedAs` are replaced, in the order
main hand, off hand (or the twin of a one-handed pair), armor, shield. Each piece draws: level = `enemyLevel − 1 + floor(draw × 5)`, type by weight (first 3,
others 1; one draw even for one type), then the draws of `generate`/`generateArmor` (GM3). A Forest Orc takes 24 draws, a wolf 0.

## 8. Hooks for later milestones

Places where the core calls out. For each the core needs at least a seam (a call that does nothing yet).

### 8.1 GM7: spells and summons
- Spell numbers: who may cast 430–437, cost 438–444, power 445–453, elements 454–456, miss 2842–2850; effect matching 2832–2838; tier X animation 2827–2831.
- `hurt` with `spell`: resistance branch 1815–1827, phase spell damage, class spell damage 2113–2117, Monk 2151, Spell Rune 2156, Stormcatcher 2170, Hexbane
  2177, fork memory 2193, Transformer 2197, elemental Mana and reflection 2212–2216, Sentry and control traps 2254–2256, dream rebound 2259.
- `recordTurnAction("spell", mana)` 1704–1725, `finalizeTurn` 1726–1740; `next-spell-penalty` 2382; spell-cost mark 2515; next-melee effects 2391.
- Corpses 2851–2879 (a fallen, non-summoned enemy, not consumed; never a hero of the party); `summonFriendly` 2896–2956 (≤ 100 actors; `maxActive`); `startingSummons` 6642–6645;
  combat-start summons 6537–6567; low-HP summons 3962–3978, called from 1998 and 2253; duration 1245–1250; loss 1961–1971; Staff of the Guild 2893–2895;
  AI's summon condition 2884–2891.
- Weather: `weather` 4066; its marks are ordinary timed effects (2628).
- `unlivingCaster`, `spellcasting-disabled` 323.

### 8.2 GM8: skills and classes
- `calculateClassEffects` (app:686–1056) is read on 27 lines of this half. Enemies use the same class rules as heroes: 173 of the 174 enemy files have
  class levels (all but the Phylactery), so their totals are needed as soon as they fight.
- Restrictions 317–328; Ki 330–345; skill state 158–169, 329, 368–390; focus skills 1760–1764; attack skills 1765–1776, 2637–2643, 2744–2749; charged skills
  (World Saver, World Ender) 1838–1842, 2128–2129, 2219–2229; on-hit effects 2320–2350; class weapon effects 2352–2390; skill expiry 1051–1072.
- Marks: Hunter 2111, 2268–2277, 2626; tactical 2125, 2230; Foretell 1704–1719; duel-lock 71–79; Guardian 2428–2441; standards 1972, 2133.
- Turn start: Ki 953, Hero 965, passives 989, ranks 1010. Turn meter 1237, 1946.
- Bound familiar 1621–1631.

### 8.3 GM9: party, items, sheet
- Companions as actors 6587–6591; sheet swap 143–173; `controlled` = party and not summoned (1296). Sheet changes in battle → `refresh` in a microtask (1684–1688):
  changing equipment in battle costs nothing and works at once; unworn charges are dropped 1653–1655.
- Potions and item effects read here: `potion-barrier`, `undying`, `rise-again-percent`, `control-immune`, `debuff-immune`, `elite-damage-percent`, `armor-pierce-percent`,
  `crit-*`, `turn-start-ap` (5.1–5.4), endings 915–929. Artifact hooks: battle start 657–681, turn start 629–656, fall 598–628, weapon hit 2550–2597,
  damage taken 773–836.
- Traps 2030–2109; loot window 1419–1453.

### 8.4 GM13 (and GM14): bosses
- **Phases**: `phaseDamageFloor` 465–472 (damage can't go below a phase's threshold; an unskippable phase also switches off the death saves, 716–736),
  `setHp` → `startNextPhase` 473–489, `advance` 1240, `startNextPhase` 1074–1110 (new name, stats for good, spells, heal without the ÷5, skill without
  cost, summons, cutscene), cutscenes 1112–1230.
- Turn hooks 1251–1264: season, wearer's season (**Rootbark is a player's masterwork, so this one belongs to GM5 or GM9**), warband, royal duel, storm, reforge,
  heart cores, sacrifice, phylactery, dream, star. End of turn 1744–1745.
- Damage: burden 692, royal duel and reforge and star credits 756–758, 768, 1982; royal duel's percent 1901; heart cores 1902–1904; mirror 2257;
  molten 2714; old wounds 2682; dream laws: healing 481 and 511, rebound 2259.
- Targets: royal duel 81, phylactery guard 2423, `opponents` 79–89. Fall: 3467–3477. Rewards: phylactery 1476.
- `inert` actors: no turn 1266, no save 1922, no artifact 1529, no star target 650, no poison from wells 2094 (trap), healing 498.

### 8.5 GM16: Limitless
`scaleEnemy` for the roster 6605 and enemy summons 2926; cap 1425, 1514; Exotic drops 1495; doubled chances 1503, 1584; extras 1590–1600; `onVictory` 1356;
notice 1448; `render` 1357, 6657.

### 8.6 World and guild
Encounter's list and Sparkling indexes come in at 6568, 6599 (rolled by the map, 1553–1564); guild objective 6613–6620; journey and quest defense 257–262, quest
target damage 2132; `Guild.onEnemyDefeated` 1521, `avoidObjective` 1360, `onBattleFinished` 1381, `onRegionChange` 1343; way back after a defeat 1322–1346; Church and
Hearth 1356; music 1106, 1382, 6658.

### 8.7 The stage (GM6 or whichever draws the battle)
`stage(name, data)` calls in this half, the port's event list: `hp` 488, `mana` 683, `strike` 2616, `miss` 2728, `turn` 1296, `stunned` 1269, `phase` 1082,
`status` 747, `summon` 2938, `finish` 1348, `equipment` 30. They draw nothing random and decide nothing.

## 9. Faults

"Fault" = the result contradicts the game's own texts, notes or an evident intent. "Looks odd" = it may be meant. **[ran]** = seen in the old game's
own code running in Node. None was fixed; the user decides which the port keeps.

### 9.1 With an effect in ordinary play
- **F29 [ran] Four team shields do nothing.** `applyTimedEffects` stores `incoming-damage-percent` on the allies, but `incomingDamageFactor` (1867–1909) reads no timed
  effect of that type, only class totals. Priest's Sanctuary (−15%), Relic Warden's Relic Shelter (−15%), Templar's Aegis (−20%), Cardinal
  Priest's Pontifical Decree (−25%) reduce no damage. See: cast Sanctuary; the same 181 damage before and after, factor 1. (Sanctuary and Relic Shelter ran; the
  other two carry the same type.)
- **F1 [ran] Held and natural weapons don't get the side's attribute bonuses.** `weaponAttackValues` uses `currentStats()` (2288; app:3611, 3654, 3675), so a party
  bonus, Hero's and Demon Lord's auras, Soldier's +3% per turn, Lamia's envy, the Relic Warden's share and hostile `targetEffects` change neither
  Power, Accuracy nor crit of a weapon, though the sheet shows the raised attribute and unarmed, HP rules, Speed and Evasion do use it.
  See: Soldier 4 in turn 10: Strength 52 → 60, weapon power 118 both times, unarmed 9 → 10.
- **F2 [ran] Kugelblitz' cost mark (1 turn) never acts on the marked enemy's next spell**: it is removed at the start of that enemy's next turn (2515–2519,
  1050, 4523). It could only matter for spells cast outside one's turn, of which there are none. Its text (app:3844) and a comment (2516) say
  "until the end of their next turn".
- **F3 [ran] A fighter killed at his turn start stands up again**: after burns and poisons, a timed heal over time runs without a look at HP (1033–1038).
  He plays on; `fallNoted` and `defeatCredited` stay true, so his second fall triggers no artifact, no kill credit.
- **F4 [ran] The dead are processed again.** `directDamage` and `hurt` on an actor at 0 HP deal 0 but run the fall block again (1990, 2248): "falls" twice in
  the log, and an **Undead rolls his save again** and may stand up at 1 HP. See: Spring Trap kills the attacker, then the Sentry fires.
- **F5 [ran] Vampiric armor heals an Undead wearer** (2541–2545); every other drain asks `healing-disabled` first (2558, 2187, 2396).
- **F7 [ran] Burns and delayed losses are half a damage** (1019–1024, 1039–1044): they go past `directDamage`, so no "falls" line, no kill credit, no Undead
  save, not in `damageTaken` (a burnt hero still wins "flawless"), and the log names the planned loss, not what a barrier or guard let through.
- **F8 [ran] A new stun can shorten one**: every stun first removes the old (2077, 2336, 2403, 2512, 2586, 4177, 4184). A 1-turn stun on a 3-turn stun leaves 1.
- **F11 [ran] The whole field stunned** (`actors.length + 1` skips in one `advance`): nobody acts, the log says "No counters can advance. Increase a participant's
  Speed…" (1234, 1299, 1749); the next `refresh` carries on (1668). Rare with a big field; with few actors several stunned turns suffice.
- **F13 [ran] "At least 1 damage" isn't final**: `rules.damage` gives ≥ 1, then × factor and floor makes it 0 with any reduction (2150). Half a point of power against −10%: 0.
- **F15 Two lists of what a debuff is** (table in 6.4) [ran]: weaker spells, weaker attacks, lower resistances, dearer spells and AP loss get through debuff
  immunity and can't be cured; `flee-disabled` and more damage from a race are refused but not curable.
- **F16 [ran] Debuff immunity refuses a good healing bonus**: `healing-received-percent` counts as a debuff with any sign (4489): Bloodroot Tonic after an Elixir of the
  Unbroken does nothing.
- **F17 [ran] A skill's backlash stun lasts a turn too long**: it is set inside `expire`, so it costs the current turn and N more (1064–1067, 1241–1243). Joker: 3 turns
  cost 4.
- **F18 [ran] A dead attacker fights on**: only the target's HP is asked before the off-hand strike (2774), so someone felled by thorns or a trap in the first strike
  strikes again.
- **F19 [ran] Healing penalties reach one kind of heal only**: timed `healing-received-percent` and the poisons' `healingPenalty` are read by the direct heal effect (4163), not by
  `healHp`. At −50%: a heal spell 20, a drain, regeneration or artifact of the same size 40.
- **F24 [ran] A Bulwark Potion's end takes other barriers with it**: it removes its full amount from whatever barrier is left (918). Phial 14 + potion 27, 20 absorbed:
  21 left, at the end 0.
- **F10 [ran] Loading a save cuts AP above the maximum** (6752): the Hourglass turn has 6 AP, after a reload 5.
- **F9 [ran] The taunt or guard roll comes before the checks** (2752–2754): an attack without enough AP still draws, and logs "draws … attention". Matters
  only for scripted draws and the log; the UI normally blocks the click.

### 9.2 Looks odd, may be meant
- **F12 [ran]** Splashes and echoes take finished damage through all damage rules again (2387, 2505, 2677): the attacker's percent bonuses count twice (+50%: Kugelblitz' splash 12 → 29)
  and the target's side pays Armor once for each. The unreducible and `directDamage` splashes don't.
- **F20 [ran]** Lich with a Second Chance Locket: the Locket acts first (1 HP, all Mana kept), although his Mana would have carried the blow (716 before 761).
  A Phoenix Tonic's rise skips the Bell and damage-taken gear (743–748).
- **F21** Hero gets EXP at 0 HP, companions don't (1515–1518). Defeat beats a simultaneous victory and a waiting Phoenix Plume (1635). Only the hero's classes
  raise the silver (1481). The first-kill guarantee is used up at the kill even if the loot is left or the battle lost (1498–1501), unlike `guaranteedUntilClaimed`.
- **F22 [ran]** Troll: "restores 0 HP" every turn at full HP (986).
- **F23 [ran]** The prism's shuffle by random comparator (2147) is biased and its number of draws (24–27) depends on the engine's sort. The port can't copy it draw by draw in C#
  without V8's sort; three picks without replacement would be the clean form.
- **F26 [ran]** Unarmed gets no general weapon Accuracy, no artifact power or Accuracy (2296–2303): Whetstone Ring changes nothing. The crit bonus of the same artifacts does count.
- **F27 [ran]** Starfall Orb's star (a spell of `hurt` at the turn start) uses up First Light Pin if the wearer is still `current` from his last turn, i.e. took two turns in a row
  (582, 653).
- **F28 [ran]** The forecast isn't the battle: it ignores Steadfastness (skips a stunned drinker, 1243) and waiting Plume wearers (619), and knows no burns, poisons or AP.
- **F14** Hexbane reflects even if its wearer died of the spell (2177), Stormcatcher doesn't (2171). The Reaver's 35% (2131) and the Relic Warden's ×1.1 (app:536) are in the code, not read from the data
  (same value today). `ringWardensBell` tests `wearer === target`, which can't be (781).

- **F32 [ran]** Percent bonuses are rounded up on binary noise: 50 + 10% = 56, 100 + 10% = 111, 200 + 10% = 221 (123–128, 207–238), while 40 + 10% = 44. The port gets the same
  only with the same expression in doubles.
- **F33 [ran]** Shared Relics says allies inherit a quarter of the "flat stat bonuses", but the code also shares the percent ones, counted on the ally's own attribute (216–221); no artifact
  has a flat attribute bonus today, so percents are all it shares.
- **F34 [ran]** Peace and Balance ("their Speed can't be lowered") doesn't stop Demon Lord's −10% aura (222–230; app:1192–1206).

### 9.3 By reading only, no effect with today's data found
- **F6** Inside `withActor` a few places read the other actor's or the hero's globals (`playerLevel` 194, `values()` nested in 1907 and 2288, Impshield's `actorRace(attacker)` 1876). No wrong number was
  found with today's data; in the port every function should take its actor.
- **F25** Nullblade's `next-spell-penalty` is pushed without removing the last (2382) and never expires: several hits leave several entries; each spell
  uses the first found.
- **F30** `summonFriendly` doesn't copy `attackElement`, `spellPowerAura`, `livingAllyProtection` (2907–2928); only Corrupted Mire Stalker and Gaian have the first and last, and nothing summons them.
- **F31** Everything called with kind "melee"/"spell" spends World Saver and World Ender (2127–2129, 2219–2229), so also a riposte, a flame shield's retaliation and
  Hexbane's reflection of the hero who holds them.

### 9.4 A rule to know, not a fault
Maximum HP and Mana are locked at the start (2.2). A Vitality bonus in battle raises nothing but what scales with Vitality directly. The notes call it
deliberate (6632–6633).

## 10. What can be tested how

### 10.1 Pure, `require`-able or loadable as is
- `combat-engine.js`: all of 2.8. Puts `CombatRules` on the global object; needs nothing.
- `forge-engine.js` (`ForgeRules`), `alchemy-engine.js` with `alchemy-data.js` (`AlchemyRules.enemyDrops(id, options, random)`), `shop-engine.js` (`ShopRules.rarityWeight`,
  `levelBand`, wallet), `limitless-engine.js` (`LimitlessRules`): pure, take `random` as an argument where they draw.

### 10.2 The whole battle in Node, without Electron
All rules of parts 2–7 live in `combat.js` and `app.js`, closures over globals and the page. They run unchanged in a Node
`vm` context with a stub page: `Tools/OldGameOracle/shared/battle/load.cjs` loads the scripts in the page's order
(`run(code)` = global scope, `inBattle(code)` = inside `combat.js`'s closure) and `kit.cjs` has the helpers (`ready`, `hero`,
`start`, `turn`, `weapon`, `armor`, `next(...draws)` = scripted `Math.random`, `draws()` = what was drawn, `log()`). About a second per
script. What it gives:
- numbers: `values(actor)`, `weaponAttackValues(actor, weapon)`, `resistance`, `incomingDamageFactor`, `actionPointMaximum`, `attackLoadout`,
  `calculateItemPower`;
- a battle step by step: `startRoster`, `advance`, `attack`, `stance`, `meditate`, `run`, `endTurn`, `checkOutcome`, with each draw set.
It can't show: drawing, sound, cutscenes, the timing of the AI, clicks.

### 10.3 Through the test client (Electron)
The game's own page: `window.Combat` (6760 on) exposes state and actions; scripted `Math.random` works there as well. Needed for: the battle screen, loot and reaction windows,
waits (3.7), save and load through the real file (1.1; `Combat.serialize`/`restore` themselves also run in Node).

### 10.4 What a port test should pin
| Rule | How |
|---|---|
| hit, crit, damage | table of `CombatRules` results (2.8), then whole strikes with scripted draws and the number of draws taken |
| draw order | 4.10 and 7.4: record the list of draws of the old game per scenario, feed the same list to the port, compare result **and** count |
| turn order | speeds → ten next actors, ties, counters after each step |
| turn start | an actor with burn, poison, regeneration, low HP, artifact: HP after each stage |
| attributes, Armor, Evasion | random actors (level, race, three classes, two artifacts, armor, shield, timed effects, stances); rounding differs only if the order of 2.1 and 2.3 is broken |
| faults | one test per fault that the user decides on, either way |

`draw * 100 < p` with doubles: 0.8 at 80% misses, 0.7999 hits [ran].

### 10.5 Not confirmed, not covered
- `values()`: journey and quest defense (step 6 of 2.3) and Winged Hussar's Evasion are from reading.
- Boss hooks, spells, skills: only the place of the call is stated.
- `generate`'s and `generateMasterwork`'s own draws: GM3's port has them.
- Amounts in part 5 are read from the data files by a script, not from the texts.
