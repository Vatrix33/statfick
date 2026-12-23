# The old battle's rules, part B: effects, items, the AI, the screen, start and save (GM5)

A snapshot of 2026-12-23, written for GM5's design by a read-only worker from the old game at its last commit
`63aeeeda`; `Docs/Game/Combat.md` is the design and wins where they differ. Part A (`combat-rules-a.md`) has the values,
turns, blows, falls and rewards. Its faults (part 8) are gathered with part A's in `Combat.md`, "Faults of the old game".

**Corrected since** (the manager, against the running code): fault 8's second trap is refused by the usual limit of one
(1.8, step 3); only with a raised limit does it replace the first and waste the item.

Source: `old-game/scripts/combat.js` 3917–7041 and `old-game/scripts/combat-ai.js` (read whole), plus the helpers
they need. "4090" alone means a line of `combat.js`; other files are named (`ai:33` = `combat-ai.js` line 33, `app:1839`
= `app.js`, `engine:81` = `combat-engine.js`, `stage:658` = `battle-stage.js`, `alch:154` = `alchemy-engine.js`,
`html:607` = `index.html`). Everything was read in the code; formulas marked **[ran]** were also run in Node.
"Not confirmed" marks what was not.

## 0. Words and conventions used everywhere below

- **roll(p)** = one draw `Math.random()`, success when `draw * 100 < clamp(p, 0, 100)` (engine:111). It draws **even when
  p is 0 or 100**. A scripted random must feed it. A "pick" from n things is `list[floor(draw * n)]`: one draw, also when
  n = 1. When the list is empty the code returns before drawing, unless said otherwise.
- `toNumber(v, f)` = `Number(v)`, or f if not finite; `toInteger` = floor of that (app:1618–1625). So
  `toInteger(-1.5)` is -2.
- `formatValue(v)`: rounded to one decimal, shown without ".0" (app:1627–1630).
- **Turns and durations.** `actor.turns` starts at 0 and rises by 1 at the start of that actor's own turn (938, in
  `expire`). A timed effect of duration N gets `expiresTurn = actor.turns + max(1, N)` from the **bearer's** counter
  (4523). It is removed at the start of the bearer's own turn where `expiresTurn <= turns` (1050). So for a bearer that is
  acting now, the current turn is the first of the N; for anyone else the next N-1 full turns plus the time before them.
  A stun is looked at before the removal (see the part A, `advance`), so a 1-turn stun costs one turn.
  "Never expires" is stored as `Number.MAX_SAFE_INTEGER`, never as `Infinity` (JSON and the restore need a finite number,
  6713).
- `log(message)` appends to `battle.log`, tells the stage, and keeps the last 200 (908–912).
- **Names in the log**, `actorLabel` (31): for team "enemy" it is `"Enemy " + id without its leading "enemy-"`
  ("Enemy 1", "Enemy 2"; an enemy's summon is "Enemy summon-3", its standard "Enemy standard-2"); for the party the
  actor's name (the player's is "You", 6590). Grammar is not adapted: "You restores 40 HP with Potion of Health."
- `values(actor)`: the actor's current stats and maximums; `hp`, `mana`: current. `living()` = hp > 0, in the order of
  `battle.actors` (36). `opponents(actor)` (79–89, part A) = living foes this actor may reach now.
- Amounts below are HP/Mana/percent numbers as in the JSON.

## 1. Effects, items, poisons, traps, ingredients, stances, Meditate, Run

### 1.1 Which effects are allowed: `supportedEffects`, `effectsUsable` (2792–2804, 2855–2879)

An item, a spell or a skill's inner effect list may be used only if the list is not empty and **every** effect passes:
- its type is in this set: `damage, weapon-charge-all-enemies, heal, restore-mana, stat-percent, all-stats-percent,
  defense-flat, defense-percent, stat-permanent-percent, defense-permanent-percent, delayed-hp-loss-percent, stun,
  stun-chance, summon-friendly, cast-archived-spell, next-melee-attack, remove-random-debuff, flee-disabled,
  healing-received-percent, root-ap, seal-wound, storm-surge, incoming-race-damage-percent, incoming-ranged-armor-percent,
  incoming-ranged-hit-percent, incoming-spell-damage-from-target-percent, incoming-spell-damage-percent,
  incoming-spell-miss-chance, incoming-weapon-damage-percent, instant-death-per-thousand, melee-retaliation,
  outgoing-attack-damage-percent, spell-power-percent, unarmed-bonus-damage, weather-control, trap-spring,
  trap-spell-rune, trap-sentry, trap-tripwire, trap-smoke, trap-frost-glyph, trap-weighted-net, trap-gravity-well,
  weapon-hit-percent, element-resistance-percent, crit-chance-percent, crit-damage-percent, armor-pierce-percent,
  elite-damage-percent, control-immune, debuff-immune, barrier-percent, turn-start-ap, rise-again-percent, undying, cure,
  poison-dot, turn-start-restore-percent, spell-cost-percent, weapon-poison, devour-ready`;
- `summon-friendly`: `enemyId` is a non-empty string; every other type: `amount` is `"power"` or finite;
- `flatAmount` absent or finite; `maxPercent` absent or finite and >= 0;
- summons: `durationTurns`, `maxActive`, `count` absent or whole and > 0; `summonMaxHpPercent` absent or finite and >= 0;
  `summonAttackDamagePercent` absent or finite;
- traps: `cap` absent or finite and >= 0; `trap-sentry` must have recipient `friendly-target`;
- `next-melee-attack`: `statDebuff` absent, or a known stat (`bonusDefinitions`), finite amount, whole duration > 0;
  `stunChance` and `lifeSteal` absent or finite and >= 0;
- `stat-percent`/`stat-permanent-percent`: `target` is a known stat; `defense-flat/-percent/-permanent-percent`: `target` is
  `armor` or `evasion` (`defenseBonusDefinitions`).

A spell without an effect list: type "damage" → `[{type:"damage", amount:"power"}]`, anything else → empty, so unusable
(2822–2826).

### 1.2 Who is hit: `recipientsFor` (4020–4034)

| recipient | who |
|---|---|
| `all-enemies` | `opponents(actor)`, copied before anything happens |
| `all-allies` | all living of the actor's team, itself and summons included |
| `all-combatants` | all living, both sides |
| `friendly-target`, `target` | the chosen target, or nobody when there is none. **Not checked for being alive**: a second effect still runs on a target the first one killed |
| `random-ally` | pick among the living of the actor's team, itself included: **one draw per effect** (each effect of a spell picks anew) |
| anything else, `self` or absent | the actor itself |

Afterwards, hostile recipients that absorbed the spell are left out (4022; Impshield, GM7).

In today's data all 388 spells have an effect list and every effect of theirs names its recipient; only one uses
`random-ally` (Soothing Rain's `remove-random-debuff`, which has its own pick rule below). An absent recipient on `damage`
would hit the actor itself, the default damage list of 2825 included (see Faults, latent).

`requiresEnemyTarget(effects)` (4041–4045): some effect has recipient `target`; or is `damage` with a recipient other than
`all-enemies` and `self`; or is `stun`, `stun-chance`, `instant-death-per-thousand` with a recipient other than `self`,
`all-enemies`, `all-allies`, `all-combatants`.

### 1.3 `applyEffects(actor, target, effects, power, element, source, spell, weatherChoiceId, apexChoice, sourceSpell)` (4069–4255)

Effects run in list order. For each: `amount = (effect.amount === "power" ? power : effect.amount) + (flatAmount or 0)`
(4074). Items pass power 0, their own element or "basic", `source` = the item's name (4445). If it is a spell with a
`damage` or `weapon-charge-all-enemies` effect and the actor has stored equipment charges not already captured for this
action, the whole call runs inside `withEquipmentCharge` (4070–4072; part A, 4.2).

Nothing stops the list when the battle is decided or the target has died in between: later effects still run and log
(only `root-ap`, `cure`, `poison-dot`, `barrier-percent`, traps check hp > 0).

**Draws, in order, per effect type** (all others draw nothing here):

| type | draws |
|---|---|
| `damage` | per recipient in order: for a spell effect with recipient `all-enemies`, 1 roll of the miss chance (always drawn); then, if not missed, what `hurt` draws (part A, 2110+), then what a fall draws |
| `stun-chance` | 1 roll per recipient, drawn before immunity is looked at |
| `cure` | 1 pick per effect removed |
| `remove-random-debuff` | not `all-allies`: 1 pick of the recipient (even from one candidate); then per recipient with a debuff 1 pick of the debuff |
| `instant-death-per-thousand` | 1 draw per recipient; on success, 1 roll more if the recipient's race has a death save |
| `heal`, `restore-mana`, any timed effect | none, except the `random-ally` pick |
| `summon-friendly` | what arming the summon draws (GM7; `armEnemy` 2926) and its natural armor for enemies (2929) |

#### Each type

1. **`damage`** (4116–4141). Per recipient:
   - a spell effect with recipient `all-enemies` rolls `spellMissChanceAgainst(actor, recipient, {element})` first; a miss
     logs `"<source> misses <X>."` and goes to the next recipient. Single-target spells rolled in `cast` instead.
     Items never miss. (There is no stage "miss" event for area misses, only the log line; the single-target path
     sends one, 4351.)
   - race bonus: `raceDamagePercent` if the recipient's race is in `raceIds`, else 0; apex factor 1.35 for "sweep", 2 for
     "focus", else 1 (GM7);
   - `damage = hurt(recipient, amount * apex * (1 + race/100), element, critical false, spell, actor, spell ? "spell" :
     "item", effect.armorPiercePercent, unreducible = spell and focus, spell tier or 0)`;
   - log `"<source> deals <damage> <element label> damage to <X>."` (always, also 0);
   - `lifeSteal` (a fraction, e.g. 0.5), actor not healing-disabled: `healHp(actor, max(0, floor(damage * lifeSteal)))`,
     log `"<A> drains <n> HP."` for the party, `"<A> drains HP."` for enemies;
   - `manaSiphonPercent`: `min(target's Mana, max(0, floor(damage * % / 100)))` leaves the target and is added to the actor
     up to its maximum; log `"<source> siphons <n> Mana from <X>."` (n is what the target lost);
   - for a spell, each race passive `spell-damage-mana-burn-percent` of the actor: burns `min(target's Mana, max(0,
     floor(damage * % / 100)))`; log `"<X> loses <n> Mana."` if n > 0.
2. **`heal`, `restore-mana`** (4157–4170). Per recipient, with `max` = its maximum HP or Mana:
   - `restored = max(0, floor(amount + max(0, max) * max(0, maxPercent) / 100))` (engine:81) **[ran]**;
   - heal only: percent bonus = sum of the recipient's `healing-received-percent` amounts − the largest `healingPenalty`
     among its `class-poison` effects + triage, where triage = the actor's `low-hp-healing-percent` passives, only if the
     recipient is someone else and the actor's HP < 50 % of its maximum;
   - `restoration = max(0, floor(restored * (1 + percent/100)))`;
   - heal only: `healingAmount(recipient, restoration, actor)` (510–514): `floor(restoration * healing factor * inverted
     mercy)`, and for an enemy (outside a phase change) `floor(that / 5)`;
   - `gain = clamp(that, 0, max − current)`; 0 for a heal on a healing-disabled recipient;
   - heal on a recipient that can be healed: for each `overheal-barrier-percent` passive **of the actor**: `barrierHp =
     min(floor(max * % / 100), barrierHp + (that − gain))`;
   - set directly by `setHp`/`setMana`, **not** through `healHp` (so no Connected Balancer sharing);
   - log: actor on the party's side `"<X> restores <gain> HP|Mana with <source>."`; actor an enemy `"<X> restores HP|Mana."`.
3. **`stun`** (4171–4180). Recipient `controlImmune` (181–184: debuff-immune race, `debuff-immune` or `control-immune`
   effect) or with the class flag `stunImmune`: log `"<X> resists the stun from <source>."`. Otherwise any stun is replaced
   by `{key "<source>:stun", name "Stunned", type "stun", amount 1, expiresTurn turns + max(1, durationTurns)}`; log
   `"<X> is stunned by <source>."`. A shorter new stun replaces a longer one.
4. **`stun-chance`** (4181–4188). Roll(amount); on success and not immune the same record but always **1** turn
   (`durationTurns` is ignored); log `"<source> stuns <X>."`. Failure and immunity are silent.
5. **`next-melee-attack`** (4189–4200). Always on the actor. Key `"<source>:next-melee-attack"`, the same source replaces;
   stores amount, element (the effect's, else the spell's), lifeSteal, stunChance, armorPiercePercent, stunDurationTurns
   (>= 1), statDebuff, `remainingHits` 1, never expires. Log `"<A> enchants their next melee attack with <source>."`.
6. **`cure`** (4201–4206, 3980–3992). Living recipients. Up to `max(1, int(amount))` times: list = removable debuffs (1.5)
   and every `class-poison`, in the order of `effects`; if `poisonFirst` and there are poisons, pick among those only;
   remove the pick. Log `"<source> removes <name>, <name> from <X>."` or `"<source> finds nothing to cure on <X>."`.
7. **`remove-random-debuff`** (4227–4239). `random-ally`: candidates are only allies **with** a removable debuff (none → no
   log, no draw). `all-allies`: everyone, each loses one. Otherwise the recipients of 1.2 and one is picked by a draw even
   if there is one. Poisons do not count. Logs `"<source> removes <name> from <X>."`, `"<source> finds no debuff to remove
   from <X>."`.
8. **`poison-dot`** (4207–4215). Living recipients. `debuffImmune` → log `"<X> shrugs off <source>."`. Else key
   `"<source>:poison"` replaces itself (refresh; different poisons add up): `{type "class-poison", itemPoison true, ownerId
   actor, amount max(0, amount), percentMaxHp max(0, …), healingPenalty 0, expiresTurn turns + max(1, dur)}`; log
   `"<source> poisons <X>."`. Ticks (1025–1032) at the start of the bearer's turns while `expiresTurn >= turns`, so exactly
   `dur` ticks: `raw = amount + floor(maxHp * percentMaxHp / 100)`; thrown poison `floor(raw * clamp(1 − nature
   resistance/100, 0, 2))`; if there is a percent part and the result is 0, 1; dealt by `directDamage(…, reducible false,
   "nature", owner)`, log `"<X> suffers <n> poison damage."`.
9. **`barrier-percent`** (4216–4226). Living recipients. Key `"<source>:barrier"`. If the same potion's effect is there,
   first `barrierHp −= min(barrierHp, its old amount)`. `added = max(1, floor(maxHp * amount / 100))`; `barrierHp += added`;
   effect `{type "potion-barrier", amount added, expiresTurn turns + max(1, dur)}`. Log `"<source> wraps <X> in a <added> HP
   barrier."`. When it ends (915–918) `barrierHp −= min(barrierHp, amount)`.
10. **traps** (4142–4156, types 2790–2791). Bearer: the target for `friendly-target`, else the actor; skipped silently if it
    is not of the actor's team or dead. Key `"trap:<type>"`: **one trap of each type per bearer**, a new one replaces the
    old. Stores amount, cap (0 = none), `damagePercent` and `armorPiercePercent` from the actor's class effects now,
    `remainingTriggers = 1 + max(0, floor(trapAdditionalTriggers))`, `durationTurns` (>= 1) if given; never expires. Log
    `"<A> places <source>."` or `"<A> places <source> around <X>."`. Springing is part A's (2030–2109).
11. **`root-ap`** (4090–4099). Living recipients. `controlImmune` → log `"<X> resists <source>'s binding."`. Else `rootedAp =
    max(old, max(1, int(amount)))` and one marker effect `{key "rooted", name "Binding Roots", type "rooted", amount
    −rootedAp, seasonFoe true, unremovable true, expiresTurn turns + 1}`; log `"<source> roots <X>: <n> AP lost on their next
    turn."`; stage status "Rooted" (debuff). Taken in `advance` 1278–1282 (`ap = max(0, ap − rootedAp)`, `"<X> struggles
    against the binding roots and loses <n> AP."`), or cancelled if control-immune by then (1274–1276).
12. **`instant-death-per-thousand`** (4240–4246). `draw * 1000 < max(0, amount)`: `setHp(recipient, 0)` (a phase floor can
    keep it alive, 474–478), then the race death save (1 roll, 1920–1932); if that fails or there is none, log `"<source>
    instantly defeats <X>."`; else (draw too high) `"<X> resists <source>."`. No barrier, no fall log, no kill credit, no
    collapse of the owner's standard (Faults). Only spells have it (7 of them).
13. **`weapon-charge-all-enemies`** (4100–4115). For each opponent (list copied first; stops if the actor dies):
    `redirectedGuardTarget(actor, foe, "melee", area true)` (1.6: taunt and intercept rolls still happen for every foe
    of the sweep), skip if dead; `strike(actor, recipient,
    primary weapon, focused multiplier)`; if it landed and the recipient lives, `hurt(recipient, weapon power * multiplier *
    amount/100, effect.element or "fire", …, "bonus")` and log `"<source> deals <n> additional <element> damage."`. Then
    one attack charge of attack skills is used, `firstStrikeUsed = true`, attack aftermath.
14. **`summon-friendly`** (4075): `max(1, count)` calls of `summonFriendly` (GM7). **`weather-control`** (4077, 4058–4068),
    GM7: choice by id or the first; every living actor loses all `weather` effects, then gets the choice's effects through
    1.4 with the control effect's duration, unpreventable and unremovable, key `weather:<id>`; `battle.weather = {id, name,
    sourceActorId}`; log `"<A> changes the weather to <name> with <source>."`. **`storm-surge`** does nothing here (counted
    in `cast` 4393). **`seal-wound`** (4081–4089): GM13.
15. **Everything else** (4247–4252) is a timed effect: each recipient gets it through 1.4 with key and name = `source`,
    healer = the actor, and `sourceActorId = target.id` for `incoming-spell-damage-from-target-percent`. If the bearer then
    has an effect of that name and type, log `"<X> gains <source> for <durationTurns or 1> turns."` (also for debuffs, also
    "1 turns").

### 1.4 Timed effects: `applyTimedEffects(actor, key, name, effects, healer)` (4492–4526)

For each effect of the list, in order:
- skipped silently if it has neither a finite `durationTurns` nor `durationHits`, or if none of `amount`, `hp`, `mana` is
  finite;
- skipped silently if it is not `unpreventable`, the bearer is `debuffImmune`, and `isDebuffDefinition` (1.5) holds;
- `effectKey = "<key>:<type>:<target or all>:<element or elements joined by + or excludedElements joined by ! or all>"`.
  An effect with this key is **replaced** (refreshed: no stacking, also when weaker or shorter). Different keys (another
  item, spell or skill) are both kept and **add up** wherever amounts are summed. No cap here.
- stored fields: key, name, type, target, amount, hp, mana, attackKinds (normalised), element, elements, excludedElements,
  raceIds, weaponType, sourceActorId; `healerId` only for `turn-start-restore-percent`; burnPercent + burnTurns (>= 1,
  default 2); aftermath (copied); healPercent; poisonId; unpreventable; unremovable; `remainingHits` = remainingHits or
  durationHits, at least 1, else undefined; `expiresTurn` = turns + max(1, durationTurns), or never if only hits are given.
- New effects go to the end of `actor.effects`, a refreshed one too.

What each type does is spread over the part A (`values`, `defense`, `hurt`, `strike`, `expire`). Effects that
do something when they end (915–929, called at 1049 before the removal, in the order of `effects`): `potion-barrier`
(above); `undying` with healPercent: `healHp(max(1, floor(maxHp * healPercent/100)))`, log `"<name> ends: <X> recovers <n>
HP."`; any effect with `aftermath`: it is taken off, its list applied through this function with key `"<name>:aftermath"`,
name `"<name> (toll)"`, unpreventable, log `"<name> fades and takes its toll on <X>."`.

### 1.5 The two debuff lists

- `isRemovableDebuff(effect)` (3993–3999), used by `cure`, `remove-random-debuff` and the AI: never if `unremovable`; always
  `stun, hunter-mark, delayed-hp-loss-percent, turn-start-max-hp-loss-percent, incoming-weapon-hit-always`; if amount < 0
  `stat-percent, all-stats-percent, defense-flat, defense-percent, stat-permanent-percent, defense-permanent-percent,
  weapon-hit-flat, weapon-hit-percent`; if amount > 0 `incoming-weapon-damage-percent, incoming-spell-damage-percent,
  incoming-attack-damage-percent, incoming-damage-percent`; else no. `cure` adds `class-poison`.
- `isDebuffDefinition(effect)` (4486–4491), used only by 1.4 for debuff immunity: always `stun, flee-disabled`; amount < 0:
  the same eight types; amount > 0: `incoming-weapon-, incoming-spell-, incoming-attack-, incoming-race-damage-percent`;
  `healing-received-percent` with **any** amount other than 0; else no.
- They differ (Faults 1 and 2): neither knows negative `spell-power-percent`, `outgoing-attack-damage-percent`,
  `element-resistance-percent`, `spell-cost-percent`, or `spell-miss-chance`.

### 1.6 Who really takes a targeted blow (2409–2442; used by `attack` 2752, `cast` 4281, sweeps 4105/4697, `useSkill` 4575)

`redirectedGuardTarget(actor, target, kind, area)`, for a hostile target only:
1. Taunt: taunters = `opponents(actor)` other than the target with a `taunt-chance` effect, highest armor first (stable
   order). If there is one: **1 roll** of its largest `taunt-chance`; success → it becomes the target, log `"<T> draws <A>'s
   attention."`.
2. Only for kinds melee, ranged, spell. Eligible = the living of the (new) target's team other than it that are also
   `opponents(actor)`. Phylactery guard (GM14, not for area). Then the target's `guardian-ward` (skill, GM8): its guardian if
   eligible takes the blow, no roll, log `"<G> blocks the attack meant for <X> with <ward>."`.
3. Then interceptors: eligible with the passive `intercept-ally-attack-chance` > 0; the best chance, ties by armor: **1
   roll**; success log `"<I> intercepts the attack meant for <X>."`.
`useSkill` with `target: "enemy"` uses step 1 only. Items and thrown poisons are **never** redirected.

These rolls and their log lines come **before** the checks that can refuse the action (AP, Mana), Fault 11.

### 1.7 Refusals in general

`action()` (4837–4853) is the only door for the player: it first drops a pending Lament; returns false (no text) if it is
not a controlled turn (a party actor that is not a summon, alive) or if a reaction prompt is open; picks the target
`battle.targetId`; runs the action. `"end"` ends the turn. If the action returned false the status line reads **"This
action is unavailable. Check your AP, Mana, Ki, target, and the selected ability."**, otherwise it is cleared and
`refresh()` runs (reactions, saving, next turn, AI; part A 1649–1675). The specific reasons are shown by the picker's
buttons (3.4), not by the rules. A refused action changes nothing except the redirection rolls above.

`spend(actor, cost)` (1752): false unless the battle is active, it is this actor's turn, it is alive, and `battle.ap >=
cost`. `actionAllowed(actor, action)` (320–328): "end" always; "spell" not for a race with `spellcasting-disabled` (unless
`unlivingCaster`); "skill" not under `skills-sealed`; "run" not under `flee-disabled`; then every class `actionRestrictions`
list must contain the action's name. Names used: attack, spell, item, skill, guard, evade, meditate, run, end.

AP costs: attack 2, unarmed 1 (428); spell `calculateSpellActionPoints` (app:2391; JSON default 3, at least 1); item 1;
archived spell 1; ingredient 1, or 0 when devouring; skill its `actionPoints` (0 if absent); Guard 2; Evade 2; Meditate 4;
Run 1.

### 1.8 Items: `useItem` (4414–4448)

`consumablesOf(actor)` (457–460) = the distinct owned items of category "consumable" without `mapAction` and
`inventoryAction`. `ingredientsOf` (4462): the distinct owned ingredients, only for an actor with an Assimilator level.

Order of an ordinary item:
1. Archived spell (`archivedSpellId`): `cast` with cost 0 and 1 AP (needs both "spell" and "item" allowed); if it was cast,
   **1 roll** of `consumableRetentionChance`, after all of the spell's draws; no success → one copy is removed. No log for a
   retained one.
2. Ingredient → 1.10.
3. Refused (false) if: "item" not allowed; not owned; effects not usable; it has a `damage` effect and the target is not in
   `opponents(actor)`; it is a poison that needs an enemy target and the target is not in `opponents`; it has a
   `friendly-target` effect and the target is missing, of the other team, or dead; the trap limit would be passed; AP < 1.
4. `battle.actionSerial += 1`; `recordTurnAction(actor, "item")` (1704; Foretell answers here); stage "item".
5. **1 roll always**: traps → `trapRetentionChance`, everything else → `consumableRetentionChance` (both 0 without class
   passives, still drawn). Failure removes one copy.
6. Traps: the actor's `trapsUsed` += number of trap effects.
7. `party-consumable-power-percent` of all living allies, summed: `heal` and `restore-mana` effects get `amount * (1 +
   s/100)` and `maxPercent * (1 + s/100)`.
8. Poison → 1.9; else `applyEffects(actor, target, effects, 0, item.element or "basic", item.name)`.
9. If retained: `"<A> recovers <item> after placing it."` (also for potions, Fault 9).

Trap limit (2805–2821, app:1166): `limit = max(0, 1 + floor(artifact + class + race trapLimitFlat))` of the acting actor;
active = all trap effects on all living of the actor's **team**; refused if `active + placed > limit`, reason `"Trap limit
reached (<active>/<limit>)"`. It counts a trap that would only be replaced.

The potions that JSON names today: every potion effect is `friendly-target`, only Elixir of Kinship is `all-allies`;
poisons are `target`, Plague Bomb `all-enemies`; traps are `self`, Sentry Trap `friendly-target`. No consumable has a
`damage`, `stun` or `remove-random-debuff` effect.

### 1.9 Poisons: `throwPoison` (4451–4459), `AlchemyRules.halved` (alch:153–162)

Foes = for an `all-enemies` poison all `opponents(actor)` alive and not `inert`; else the target. Log `"<A> throws <item> at
<X>."` or `"<A> throws <item> among the enemies."`. Then per foe the **whole** effect list with recipient changed to
`target` through `applyEffects(…, 0, "nature", name)`: so with Plague Bomb all of the first foe's effects come before the
second foe's. No hit roll, no miss, no redirection.

A foe with `unique` (bosses) gets `halved(effects)` and the source name `"<item> (half strength)"` (another key than the full
one). `halved`: `half(v) = sign(v) * ceil(|v| / 2)` for a finite `amount` (not for `root-ap`), `percentMaxHp`, and
`durationTurns` (at least 1) **[ran]**: 35 → 18, −15 → −8, 3 turns → 2, 1 → 1. Fields `hp`, `mana`, `healPercent`, `aftermath`
are not halved (no poison has them).

### 1.10 Eating ingredients: `eatIngredient` (4467–4485), GM8 (Assimilator), GM6 owns the data

Refused if: no Assimilator level, "item" not allowed, not owned, nothing to gain (`assimilation` returns no effects), AP < 1
unless `devour-ready`. With `devour-ready`: 0 AP and the effect is used up. Then actionSerial, recordTurnAction "item", **1
roll** of `ingredientRetentionChance`, stage "item", log `"<A> eats|devours <I>[ and keeps some for later]."`, effects to self
under the name `"<I> (eaten)"`. `AlchemyRules.assimilation(id, level, getItem, {devour})` is pure (alch:184–221). The core
needs only the two timed effect types `devour-ready` and `weapon-poison` and this entry point.

### 1.11 Guard and Evade: `stance` (4806–4816)

2 AP; refused by class restrictions ("guard"/"evade") or AP. `recordTurnAction`; the counter `defensiveActionsUsed` +1 (the
player's, or the actor's character's). Replaces any stance; effect `{type "stance", name "Guard"|"Evade", expiresTurn
turns + 1}` (no key, no amount), so it ends at the start of the actor's next turn. Log `"<A> uses Guard until their next
turn."`. May be taken again (2 more AP for nothing) and swapped. What it does is in `defense` (129–139, part A): the
matching defense × (1.5 + stance bonus/100), the other × 0.5.

### 1.12 Meditate (4817–4824)

4 AP. `gain = min(maxMana − mana, max(0, floor(0.2 * maxMana + 0.5 * MND + 0.2 * LCK)))` (engine:109) **[ran]**. Log `"<A>
meditates and restores <n> Mana."`, enemies without the number. Allowed at full Mana (0 gained). No draw.

### 1.13 Run (4825–4835)

1 AP. `chance = max(5, clamp(50 + 0.5 * SPD + 0.2 * LCK − 0.4 * F, 0, 100))`, F = the highest speed among
`opponents(actor)`, at least 0 (engine:110) **[ran]**. **1 roll.** Success → `finish("Escaped — you fled the battle (<c>%
chance).")`; failure → `"<A> fails to escape (<c>% chance)."`. The runner is the actor whose turn it is (a companion's own
Speed and Luck). Fallen or not, the whole party escapes. Enemies never run (2.6).

### 1.14 Hooks 3917–3978

`randomAnimalCandidates`/`summonRandomAnimals` (3917–3936): GM7/GM8; draws 1 pick per animal, `count` times, then the
summon's own. `triggerLowHealthPassives(actor)` (3937–3961): called after damage; first `triggerLowHealthEquipment`, then
class passives `low-health-random-summon` (below a HP threshold, once per world day per passive; 1 pick). 
`triggerLowHealthEquipment` (3962–3978): artifacts with `low-hp-summon` when HP < threshold %, once per battle per item
(`actor.equipmentSummons[item.id]`, marked before summoning, unmarked if nothing came).

## 2. The AI

Who uses it: every actor whose turn is not a "controlled turn" (93): all enemies **and the party's own summons**
(`team === "player" && summoned`). Companions are played by the player.

### 2.1 The loop: `scheduleAI` (1675, part A), `enemyAction` (6059–6077), `runAiCandidate` (6045–6057)

- The timer runs only if the battle is active, the battle view is open (`view`), it is an AI actor's turn and no reaction of
  the player waits. Its delay: 2.9.
- `enemyAction`: nothing if one of those no longer holds. If the stage still plays, wait: `BattleStage.whenIdle(scheduleAI)`.
  No actor or a dead one → `endTurn()`. No reachable foe → `checkOutcome()`; if the battle goes on, log `"<X> has no one
  within reach."` and end the turn. Else `aiCandidates(actor)`, best first: **the first one that can be carried out is
  carried out**, then `refresh()` (saves, re-renders, and schedules the next action), and everything is planned anew. If none
  works: `endTurn()`. So one action per timer, until no candidate is left; there is no "end turn" candidate and AP may stay
  unspent.
- `runAiCandidate`: remembers the HP of all `hostiles(actor)`; runs useSkill(key, target, option) / cast(target, spell,
  weatherChoiceId, {apexChoice}) / attack / useItem / stance / meditate; if done, `actor.ai = remember(ai, candidate, {turn,
  phase: phaseIndex or 0}, total HP the hostiles lost)`. A failed try records nothing. (A failed cast or attack may already
  have rolled redirections, 1.6.)

The AI's candidates carry **no random number at all**; only carrying them out draws.

### 2.2 The rule that previews change nothing and draw nothing, and how it is kept

- `ai:1–2` states it. All scoring reads the live battle; random things are replaced by expectations (`forecastRecipients`
  4035–4040: `random-ally` = all living allies, each weighted 1/n; hit, crit, miss, taunt, intercept as probabilities).
- `aiCandidates` runs in one **calculation frame** (5825; 39–55): results are cached by (battle, actor, key) until the frame
  ends. Never kept across actions.
- Places that do write, and undo it in a `finally`: `withPreviewSkill` (5385–5403) puts a skill's state to active and adds its
  timed effects to copies of the recipients' `effects` lists, in a new frame; `withSuppressedAttackSkills` (4892–4902) sets
  active attack skills to inactive for the off hand; `defenseCandidate` (5751–5756) adds a stance to a copy of the list.
  `values()` writes `actor.maxHp/maxMana` (274–275), display copies of what it computed: harmless, but a write. In C# these
  should be parameters or copies.
- `onStage`/`stage` are silent while evaluating another actor (28–29); no forecast logs.
- The turn-order list (3.5) works on a `structuredClone` of the battle.
- Checked by the old suite: `test-client/tests/combat-performance.cjs` 87–108 compares hp, mana, stats, classes, skills,
  inventory, bonuses, current, ap and every actor's effects, hp, mana, skills, caps, turns, counter before and after
  `previewAiDecision`. It does not check that no random number is drawn; a scripted random that throws would.

### 2.3 What the AI knows

Everything, exactly: HP, Mana, barriers, all stats, known spells with real costs and power, active skills and effects,
turn counters, class levels, races, `lastActionKind`, `lastSpellId`, allies' and enemies' `ai.focusId`. No hidden
information, no error, **no difficulty or personality setting**. The only per-enemy differences are the boss `aiProfile`
(2.8), `aiSummonCondition` and the actor's own class/spell/skill set (its role, 2.7).

### 2.4 Forecasts

Helpers: `aiRatio(a, b)` = clamp(a / max(1, b), 0, 1) (4855); `aiLevel` = level >= 1 (4856); `aiAllies` = living of the own
team, itself included (4857); `effectAmount` = power or amount, plus flatAmount (5045).

**`estimatedDamage(target, power, element, critical, spell, attacker, attackKind, defenseOverride, armorPierceOverride,
unreducible)`** (4859–4890): 0 if power <= 0. `marked = power * charge multiplier (kinds melee, ranged, spell, bonus) * (1 +
phaseSpellDamagePercent/100 if spell) * (1 + hunter mark %/100) * (1 + tactical mark %/100) * (1 +
damagePercentAgainstTarget/100) * (1 + (outgoingDamagePercent + spellDamagePercent of matching elements + untouched bonus +
low-HP bonus + artifactDamagePercent)/100) * (1 + next-damage-overload %/100) * (1 + elite-damage-percent/100 against an
elite foe)`. Armor pierce = clamp(override + overload pierce + (melee/ranged: weapon pierce + pierce by type + timed
armor-pierce-percent), 0, 100). With "next damage unreducible" or `unreducible`: `floor(marked * crit multiplier)`; else
`rules.damage(marked, spell ? 0 : armor * (1 + incoming-ranged-armor-percent/100 if ranged) * (1 − pierce/100), resistance,
critical, critBonus) * incomingDamageFactor(...)`; for a spell also `* Π(1 − chance*reduction)` of the target's
`incoming-spell-extra-reduction-chance` and `* (1 − rune %/100)` under a Spell Rune Trap. Result `max(0, floor(...))`.
It is a hand-kept copy of `hurt` with expectations in place of rolls; where they differ: Fault 14. **In C# use one
damage function with a switch for "expected".**

**`estimatedWeaponStrike(actor, target, weapon, multiplier, offHand, defenseOverride)`** (4904–4957): the same inputs as
`strike`. hit chance as in the real strike (mark, weather, ranged and incoming modifiers, evasion) → `pHit` (1 if
guaranteed); `pCrit` = 1 if always, else `critChanceAfterMisses(critChance, actor.critMisses)/100`; normal and critical
damage from `estimatedDamage` + the unreduced "basic" bonus and the armor bonus. Then with `R` = the target's resources:
- `expectedDamage = pHit * ((1−pCrit) * normal + pCrit * critical)`
- `effectiveDamage = pHit * ((1−pCrit) * loss(normal) + pCrit * loss(critical))`, `loss(x)` below
- `onHitDamage` = the same with HP + Mana lost, without the two bonuses (for lifesteal)
- `killProbability = pHit * ((1−pCrit) * [dead after normal] + pCrit * [dead after critical])`
- `outcomes` = the up to three (probability, damage) cases.

**`forecastDamageResources(target, amount, from)`** (4962–4976): floor(amount); barrier first; then HP down to the phase
floor (`phaseDamageFloor`) if it has one; a lich with Mana (`lichManaBarrier`) loses HP to 1, then Mana, then the last HP
point. **`loss` = `forecastResourceLoss`** (4977–4981) = HP lost + 0.65 * Mana lost + 0.35 * barrier lost.

**`forecastRedirections(actor, target, kind)`** (4987–5009): a list of (recipient, probability): taunt chance to the
highest-armor taunter; for each of the two the phylactery guard or the ward takes all; else the best interceptor's chance.

**`estimatedAttack`** (4983–5043), cached per target: expectation over the redirections (the "outcome" fields such as
critChance come from the likeliest one). Off hand: a second strike at multiplier `0.25 * focus`, all outcome pairs, the
second only if the first did not kill.

**`estimatedSpellEffectOutcome`** (5074–5093): per redirection (area effects: the target itself): probability = (1 −
miss) * redirection; damage = estimatedDamage(effectAmount * apex(2 | 1.35 | 1) * race bonus …); resources after `damage *
repeats`; sums `expectedDamage` (one repetition), `effectiveDamage` = loss, `dealtDamage` = HP + Mana lost,
`killProbability`. `estimatedChargeDamage` (5050): the weapon's expected damage + the fire bonus * hit chance.
`estimatedSpellDamage` (5058): sum over the spell's damage effects * repeats.

**`combatantThreat(actor, target)`** (5095–5114), cached: 0 if dead. `best = max(weapon expectedDamage * max(1, floor(maxAP /
max(1, cost))), over damaging spells it can pay now: estimatedSpellDamage * max(1, min(3, floor(maxAP/ap), cost > 0 ?
floor(mana/cost) : maxAP)))`; result `best * clamp(SPD actor / max(1, SPD target), 0.65, 1.6) + level * 0.15`.

**`estimateIncomingPressure(actor)`** (5709–5740), cached: sum over `opponents(actor)`:
- skipped if its speed <= 0 and its counter < 1000;
- `weight(ally) = (enemy.focusId === ally ? 3 : 1) * (0.55 + (1 − hp ratio) * 1.5) * (1 + min(0.8, 100 / max(100, armor)))`;
  share = weight(actor) / max(1, Σ weights);
- `turnDamage = max(weapon expectedDamage * attacks * share, for each payable damaging spell: estimatedSpellDamage * casts *
  (area ? 1 : share))`, attacks and casts as in the threat; `* 0.2` if it is stunned;
- `wait(x) = max(0.1, (1000 − min(999, counter)) / max(1, SPD))`; `tempo = clamp(wait(actor)/wait(enemy), 0.2, 1.25)`;
- adds `turnDamage * tempo`.

### 2.5 Candidates and their base scores

`calculateAiCandidates` (6017–6043), in this order (it matters only for ties): skills, spells, attacks, items, stance,
meditate; kept if finite and > 0; then each with a target gets `targetActingSoon = counter > 750` and `healerTarget = it
knows a heal spell`. Under a warband's "Charge!" (GM9/GM13) damaging candidates on the prey `* 1.6`.

**Target priority** (5116–5129) for an attack on a target:
`min(14, threat(target→me) / max(1, my maxHP) * 12) + (1 − hp ratio) * 9 + killProbability * 36 + 4 if it knows a heal + 3
if exposed (incoming-weapon-hit-always, or incoming-weapon-damage-percent > 0) + 3 if it is my focus + 2 if another ally's
focus + min(3, counter/300) − min(8, my HP * 0.08) if it bears a Sentry Trap + Σ target-priority-flat (passives and effects;
only while it has a living non-summoned ally) − 3 if stunned`.

**Attack** (5131–5146): needs "attack" allowed and AP. One per `opponents`. `score = effectiveDamage * 4 / max(1, cost) +
priority + (collateral + rain + splash) * 4 / max(1, cost)`, where collateral = Σ over other opponents min(hp, expected *
unreducible-cleave%), splash (`cleave-percent`)
= Σ over other *hostiles* min(hp, estimatedDamage(expected * %, weapon element, kind bonus)), rain (bows) = Σ over other
opponents min(hp, floor(expected * splash% * incomingDamageFactor)). `tactics.damage` includes all three.

**Spells** (5148–5383). For each known castable spell: usable effects, AP <= available, summon condition, Mana (unless
ignored), summon limits. Targets: friendly-target → all allies; `requiresEnemyTarget` → all opponents; both → none;
otherwise the actor itself. Golden Apex: tried as focus and sweep; weather: every choice. `evaluateSpellForTarget`
(5233–5358): `utility` = sum over the effects:
- `damage`, each recipient: `effective * 4 + kill * 34 + (effective > 0 ? threat(recipient→me) * 0.25 : 0)`; lifesteal: `+ gain
  * 2`, gain = min(missing HP, healingAmount(dealt * lifeSteal));
- `weapon-charge-all-enemies`, each opponent: `min(hp, dmg) * 4 + 34 if dmg >= hp`;
- `heal`: `gain * (1.6 + (1 − hp ratio) * 2.6) + 18 if gain > 0 and ratio < 0.3`; `restore-mana`: `gain * (0.65 + (1 − mana
  ratio) * 1.2) * (recipient knows spells ? 1 : 0.35)`; gain capped at what is missing (random-ally / n);
- `stun`, `stun-chance`: `swing = threat(recipient→me) + maxAP * 1.5`; `± swing * probability * (already stunned ? 0.05 :
  1)`, + for a foe, − for an ally, 0 if debuff-immune or stunImmune;
- `summon-friendly`: `(18 + summon level * 4) * (0.55 + d * 0.45) * count * (1 + max(0, HP%)/200) * (1 + max(0, dmg%)/100) * (1 +
  gear HP/200) * (1 + gear Mana/400) * (1 + gear damage/100) / (1 + max(0, own living summons − 1) * 0.65)`, d = 1 or
  min(5, turns)/5 (GM7);
- `next-melee-attack` (melee weapon, not already enchanted by the same spell): `bonus damage on the first opponent * 3 +
  stunChance * 0.25 + |statDebuff| * 0.6 + healing of its lifesteal`;
- `remove-random-debuff`: per recipient with n removable: `14 + 5n + 16 if a stun is among them` (random-ally / n of allies);
- `instant-death-per-thousand` on foes not debuff-immune: `(hp − phase floor) * p * 3`;
- traps: `9 + min(18, max(cap, maxHP * amount/100))`, only within the trap limit;
- `weather-control`: `weatherUtility` (5205–5231), GM7;
- everything else: `timedEffectUtility` per recipient (below).
No useful part → no candidate. `score = utility / max(1, AP) − cost / max(1, maxMana) * 12 * (0.35 + (1 − mana ratio) *
0.75)`.
`tactics.hostileTarget` = the *target* is of the other team; an area spell's target is the caster, so area spells count as
**not** hostile in 2.7 (no focus, no kill bonus).

**`timedEffectUtility`** (5157–5203): duration N = the effect's turns; if the same source already put the same type and target
there, only the turns it would add (0 → worth nothing). 0 on a debuff-immune foe. `s` = −1 on a foe, +1 on an ally; a =
amount; value =
- all-stats-percent: `s*a*N*0.7`; stat-percent: `s*a*N*r`, r = 0.55 STR, DEX, INT, MND; 0.7 VIT, SPD; 0.4 WIS, LCK; Mind and
  Vitality 0 unless something scales with it (that test never succeeds, Fault 33); Speed 0 if the bearer's is <= 0 or a
  foe's < 30 % of mine;
- defense-flat/-percent: `s*a*N*(0.35 + min(0.45, threat of the bearer's first opponent / bearer's maxHP))`;
- weapon-hit-flat `s*a*N*0.32`; incoming-weapon-hit-percent `−s*a*N*0.22`; incoming-attack-/incoming-damage-percent
  `−s*a*N*0.3`; incoming-spell-damage-percent and -from-target `−s*a*N*0.4`; incoming-weapon-damage-percent `−s*a*N*0.55`;
- damage-over-time, bleed, poison, hp-loss-flat: foe `a*N*2`, ally `−a*N*2`; the percent forms on a foe `maxHP*a/100*N*2`;
- melee-retaliation `a*N*0.3`; barrier `min(pressure, a)*1.5`; spell-power-, weapon-power-percent `s*a*N*0.65`;
  spell-cost-percent `s*a*N*(mana ratio < 0.5 ? 0.8 : 0.3)`; healing-received-percent `s*a*N*(hp < 60 % ? 0.5 : 0.1)`;
  outgoing-attack-damage-percent `s*a*N*0.65`;
- incoming-spell-miss-chance `s*a*N*0.55` if an opponent of the bearer knows spells; incoming-ranged-hit/-armor-percent
  `−s*a*N*0.4` if one shoots; incoming-race-damage-percent `−s*a*N*0.5` if one is of the race;
- unarmed-bonus-damage `a*N*2` if unarmed; flee-disabled 8 on a foe whose last action was "run";
  delayed-hp-loss-percent `−a*maxHP/100*1.5`; **every other type 0** (Fault 12).

**Items** (5782–5808): needs 1 AP and "item"; each consumable and target as a spell of AP 1, cost 0, power 0, score `* 0.85`;
healing on someone above 80 % HP is dropped. Ingredients are never eaten by the AI.

**Stance** (5742–5768): needs 2 AP, no stance yet, Guard or Evade allowed. Pressure forecast with each stance; the lower one
wins, ties by name (Evade first). `reduction = base − it`. Only if urgent (pressure >= HP, or HP ratio < 0.62, or more
opponents than allies, or pressure > 22 % of max HP) and reduction >= 0.45. `score = reduction * 2 + (1 − hp ratio) * 12 + 24
if pressure >= HP`; `− 24` if AP is exactly 2 and the best attack kills with > 50 %; must be > 1.

**Meditate** (5770–5780): needs 4 AP, "meditate", a known spell, gain > 0, and that the best spell ignoring Mana is not
payable now but is after meditating. Not if HP ratio < 0.28 and pressure >= HP. `score = 12 + gain/maxMana * 30 + max(0, that
spell's score) * 0.35 − pressure/maxHP * 10`; must be > 1.

**Skills** (5412–5703): GM8. The core needs: skills evaluated against one shared baseline (best attack, best ranked spell,
pressure), a preview with the skill active, and the same `tactics` record. General ending: daily `−max(3, 9 − danger*12)` and
`−12` more when HP > 72 % and the own side is 1.45 times stronger; item skills −18; divided by max(1, AP); minus Mana cost *
(1.5 below 35 % Mana, else 0.45); minus AP * 1.5; must be > 1. Hard-coded skill keys: 5687–5691.

### 2.6 What the AI never does

Run; use Lament's second target; eat ingredients; end a turn early on purpose; plan more than the two steps of 2.7; hold
AP for later turns. Enemy use of stances, items, Meditate goes through the same rules and costs as the player's.

### 2.7 Memory, intent, ranking (`combat-ai.js`) **[ran]**

**Memory** `actor.ai` = `{version 3, focusId, planKey, history}`; history: the last 16 of `{key, kind, turn, phase, targetId,
damage}` (ai:10–17). `actionKey` = candidate key (skills), else spell id, item id, stance name, kind (ai:9). `remember`
(ai:18–27): appends; a candidate with a hostile target sets `focusId`; a set-up skill sets `planKey` to its follow-up's
key; otherwise the plan is cleared when it was carried out, or when a spell was cast and the plan is not "attack".

**Context** (`tacticalContext` 5810–5822): turn, phase, AP, max AP, HP, Mana, pressure, role, number of opponents, number of
spells, teamFocus (the opponent most often the focus of other allies), allyEmergency (some ally, itself included, below 35 %
HP and healable), memory. **Role**: "support" if it has heal spells and is priest or lifewarden or has more heals than
damage spells; "battlemage" if it has damage spells and a primary weapon that is not unarmed, a wand or a staff; "caster" if
it has damage spells; "protector" if guardian or bulwark; else "fighter".

**Intent** (ai:28–38), the first that fits: `survive` (HP < 35 %, pressure > half its HP, and a healing candidate) → `finish`
(a damaging candidate with kill chance >= 0.8) → `rescue` (allyEmergency and a healing candidate) → `survive` (pressure >=
85 % of its HP and HP < 60 %) → `recover` (Mana < 25 % and it knows spells) → `support` (role) → `pressure` (3+ opponents)
→ `focus`.

**Ranking** (ai:39–127): only candidates with score > 0. lethal = kill chance >= 0.8; emergencyHeal = healing >= max(5, 3 % of
the recipient's max HP) and the recipient below 35 %; committed = key is the plan and intent is not "rescue"; history only of
the same phase; `thisTurn` = uses of the key this turn; `recent` = uses among the last 6 entries. In this order:
1. spell, not lethal, emergency or committed, and there is an alternative (another damaging key with >= 30 % of the strongest
   damaging score, or another supporting key with >= 45 % of this score), and (thisTurn >= 1 or recent >= 2): `* 1 / (1 +
   1.9*thisTurn + 0.45*max(0, recent − 1))`;
2. committed `* 1.35`;
3. attack by a battlemage that already attacked this turn while a damaging spell has >= 45 % of its score: `* 0.68`;
4. hostile target: `* 1.08` if it is the own or the team's focus; `* 1.08` if a healer; `* 1.06` if acting soon; `* 1.5` if
   lethal; `* 0.05` if it neither damages nor controls;
5. spell with Mana cost, not lethal/emergency: `* max(0.35, 1 − cost/max(1, mana) * (mana ratio < 0.35 ? 0.7 : 0.2))`;
6. meditate or Mana recovery: `* 1.55` in "recover", else `* 0.55`;
7. healing > 0: `* 1.65` in rescue, 1.6 in survive, else 1.4 if emergency, 0.35 if the recipient is above 80 %, else 1;
8. support in "support" `* 1.15`; fresh control `* 1.13`;
9. stance: `* 0.1` in "finish" against one opponent, `* 1.25` in "survive";
10. set-up with a follow-up key: 0 (dropped) if the follow-up can't be paid with the AP and Mana left, else `* 1.08`;
11. AP > 0: the best other candidate (by **base** score) that fits into the rest of AP and Mana (and is not aimed at the
    target this one kills) adds `min(20 % of the score, 16 % of the follow-up's base score)`; if there is none and exactly 1
    AP would be left of at least 4, and it is not lethal: `* 0.92`;
12. `− tactics.risk` (nothing sets it today).
Kept if > 0. Sort: score down; then kind skill 5 > item 4 > spell 3 > attack 2 > stance 1 > meditate 0; then
`localeCompare` of key + target id. **No randomness anywhere**: the same battle gives the same choice. `localeCompare` is the
host's language order; the port must fix one (ids are lower-case ASCII with `-` and digits, where ordinal and ICU order can
differ on "-": ties only; not confirmed that such a tie occurs).

### 2.8 Boss profiles (5827–6016), hooks for GM9, GM13, GM14, GM16

`aiProfileOf` (6008): enemies only, `definition.aiProfile`, or for a lich's summoned guards the phylactery's `guardAiProfile`.
A profile is `f(actor, scored candidates)` and returns one of:
- `null`: the usual ranking;
- `{candidates}`: this list instead, ranked as usual;
- `{order}`: exactly this order, no ranking; if nothing works the turn ends;
- `{order, then: true, candidates?}`: the order first, then the ranked rest **without summon spells**.
Candidates in an order may be made up: `{kind, spell|key, target, score 1, tactics {ap}}`. Profiles read memory
(`actor.ai.history`), turns, battle states of the mechanics. Names used by data: anatemis, ool, talos-apostle, saffron,
deep-sea-king, gaian, devil-servant, jiruan, juila-court, juila, nygheir, ornn, tankina, troll-guard, ur-mat, zik-lun (18
enemies; devil-servant has three); `grave-guard` only through Ool's `guardAiProfile`. An unknown name can't get here: the validator refuses it (6427, 6446).

### 2.9 Waits (1675–1690, stage:656–663, settings.js 35)

`firstAction` = the first action of that actor's turn. Stage view: 0 with "speed up"; without animations (setting, or the
system's reduced motion) the classic delay; else pace fast 420 ms first / 260 ms later, slow 1100 / 750. Classic view: 650
ms; slow 2400 / 1800. At least until a phase flash or a boss intro has ended, + 100 ms. The stage view also waits until its
animations are done. Leaving to the character sheet stops the timer: the battle pauses.

### 2.10 Cost

There are **no caps** on candidates: every spell * target * apex/weather choice is scored. The cost is held by the frame
cache, by sharing the baseline with all skills (6018–6022), by "Cheap two-step lookahead" instead of a search, and by one
decision per action. The old check: `combat-performance.cjs` with `--suite=enemies`: every enemy file against one level-equal
hero in up to 4 variants (opening; low resources 30 % HP, 0 Mana; Guard; charged off-hand if it can), 100 AP: 530 cases, each
decision **< 1000 ms** (combat-performance.cjs 55), and with `--compare` the cached decision and score equal to the uncached
ones. It is a check of time in Chromium, with the caches. Suite `combat`:
Anatemis in 4 states, and against 4 heroes who know all spells plus 2 summons, same limit (its lines 124, 144). The
lifecycle suite compares cached and uncached state hashes. The engine's plan (Game-Plan.md 1650) measures against these.

## 3. Rendering

Two views of one battle: **stage** ("Animated battlefield", default) and **classic** ("Classic log view"); setting
`battleUi` (settings.js 5–12; html 42–45). `styles.css` 3023–3037 decides what shows where.

| Element (html line) | stage | classic |
|---|---|---|
| Header: "Character sheet" button, "Field of battle", outcome (574) | yes | yes |
| Battlefield with sprites, floating numbers, log toasts and history, turn list, speed-up, banner, season and order badges (575–588) | yes | no |
| "NEXT 10 TURNS" strip (589) | no | yes |
| Turn status line (590) | yes | yes |
| Own side's cards (592) | yes, as a strip below the field | yes, "Your party" |
| "BATTLE LOG" panel (593) | no | yes |
| Enemy cards (594) | no (sprites instead) | yes, "Foes" |
| Controls: AP, weapon, Spells, Use an Item, actions, skills, action status (596–606) | yes | yes |
| "Combat rules" text (607) | yes | yes |
| Picker, reaction prompt, rewards, setup (561–573, 695–726) | yes | yes |

### 3.1 When it is rebuilt

- `render()` (6117) → `renderBattle` (6219–6271) in one calculation frame. **Everything is rebuilt each time** (innerHTML of
  cards, actions, skills, log); no diffing, except the stage's own `sync`.
- Called by `refresh()` (1671: after each successful action, AI action, turn change, sheet change), `switchView` (1689–1703),
  choosing a target (6770, 6960), turning animations off (6921).
- `refresh()` (1649–1674), guarded against re-entry: (1) drops equipment charges of items no longer worn; (2) equipment
  reactions (AI ones resolve themselves, the player's waits, 3.7); (3) clamps every non-player actor's HP and Mana to its
  maxima; (4) `checkOutcome()`; (5) `advance()` if nobody has the turn; (6) sheet, spells, skills, passives, companions
  re-render; (7) `render()`; (8) `saveCharacter()`; then `scheduleAI()`. So **refresh is also part of the rules** (outcome,
  next turn, clamping): the port should separate "settle" from "draw".
- Side effect in render: `battle.targetId` is set to the first enemy (roster order), else the player, when the target is not
  among the living (6227).
- `predict()` (1301–1321): the next 10 turns: `advance` 10 times on a structuredClone with the player's HP/Mana/skills
  copied in; anything with `state === battle` checks is skipped (boss mechanics, logs, rooted AP), but stuns, summon expiry,
  phases and effects' expiry are followed. Draws no random number (no roll found on the paths not guarded by `state ===
  battle`; not run).

### 3.2 Header, status, controls (6220–6246)

- "Return to combat" (html 66) enabled only while a battle is active; Dev Mode's "Combat" button disabled then (6220–6222).
  No battle at all: reaction hidden, stage cleared, nothing else changes (6223).
- Outcome: "Combat active" or the result text (6224).
- Turn status (6234): result when over; else `"Your turn · {ap} / {max} AP"` or `"{label}'s turn · …"`, plus `" · Paused on
  character sheet"` when the view is closed; or `"No participant has positive Speed. Change Speed on the character sheet to
  resume."`.
- The acting player-side actor (`isControlledTurn` 93: player or companion) is shown in the controls, otherwise the player.
- AP `"{ap} / {max}"` of the acting actor, also on an enemy's turn (6237); 0 when over. The weapon: name, or `"{primary} +
  {offhand} (off-hand)"` (6238). "Spells 2–3 AP" is a fixed text.
- Spells / Use an Item: disabled outside a controlled turn or when the class or race forbids (6239–6240). No reason is given.
- Actions (6241–6246), label and small text: `⚔ Attack "{cost} AP"`, `◈ Guard "2 AP"`, `≈ Evade "2 AP"`, `✺ Meditate "4
  AP"`, `↶ Run "1 AP"`, `» End turn "Finish acting"`. Disabled: not a controlled turn, too little AP, Attack without a
  reachable enemy target, or not `actionAllowed`. **No reason shown for a disabled action.** Meditate stays enabled at full
  Mana, Guard while already guarding (Fault 18).
- A refused action: `"This action is unavailable. Check your AP, Mana, Ki, target, and the selected ability."` (4850), cleared
  by the next success.
- Skills (6248–6262): headline "SKILLS"; per skill (without map-only ones) `"{name} · Active"`, `"· Choose ally"`, `"· Choose
  enemy"`, `"· Unavailable"`, or `"· Use · {ap} AP"` + `" · {n} Ki"`, checked in that order; tooltip on hover/focus with name
  and description ("No description provided."); "No skills unlocked."; with a predict-action skill: label "Foretell enemy
  action" and a list Attack, Spell, Skill, Guard or Evade (`defend`), Meditate, Item; keeps its choice across renders. The
  status for lacking AP is not named (the button is only grey).

### 3.3 Cards (6095–6116), classic view and the own side's strip

- **Enemy card** (button): portrait, name, HP bar without numbers. Label `"Target {name}"` or `"Protected by summon: {name}"`.
  Disabled when over, dead or protected. Marks: current, targeted, defeated, unique, sparkling, transforming, element colour.
  **Enemy HP numbers, Mana, stats and effects are never shown on the card.**
- **Own card**: portrait, name, `"{race} · Level {n}"` or "Summoned ally"; "Adventurer" without race; `HP a / b`, `Mana a /
  b` with bars; Armor, Evasion, Speed; line of effects: `"{item} · n/m charges · +p% next damage"`, `"{trap} · Armed"`,
  `"{name} · n hit(s)"`, name alone (season or >= 1e6 turns), `"{name} · n turn(s)"` (n = expiresTurn − turns), active
  skills, `"Sorcery Points · n"`, `"Ki · n / m"`; duplicates removed.
- Names: cards, sprites and the picker's title use the actor's name; **log lines, the turn status, the classic turn
  strip and the target in the picker use `actorLabel` (31): "Enemy {n}" for every enemy** ("Enemy summon-3" for theirs, Fault 16), the name for the
  own side ("You" for the player).
- Dead summons disappear from every list; other dead stay (6228, 6206).
- Clicking or Enter/Space on a card chooses the target (6955–6968), also of an own or dead ally (own cards are not disabled;
  a dead one is replaced at the next render by 6227).

### 3.4 Pickers (6273–6340, 6983–7018)

- Opens only on a controlled turn without a waiting reaction (6281); focus on its × button. Each entry: name, `"{mana} Mana ·
  {ap} AP"` or `"×{owned} owned · 1 AP"`, description, button.
- Titles: "Choose a spell", "Use an item", "Choose the weather", "Golden Apex · Choose a form". Resource line: `"{ap} AP
  remaining · {mana} Mana[ · Traps {a}/{max}] · {label} targeted"` or "No target".
- Disabled reason replaces the button's text, first that fits (6329): "No usable effect" → "Choose an enemy" → "Choose
  yourself or an ally" → summons "No defeated enemy" / "Summon already active" → `"Trap limit reached (a/b)"` (2820) → "Not
  enough AP" → "Not enough Mana". The Mana cost shown is the raw one (Fault 10).
- Button: "Cast"; items "Use", poisons "Throw", ingredients "Eat" or "Devour" (Assimilator, GM6/GM8), with description `"Eat
  it: {effects} for {n} turns."`.
- Empty: "No spells learned yet." / "No usable items in your inventory."
- Lament (6334–6337): second button `"Lament: +1 target (+{n}% Mana)"`, or its reason: the entry's, "No second target", "Not
  enough Mana". Click: picker closes, status `"Lament: choose a second target for {spell} (Escape cancels)."`; the next
  target click casts on both; Escape: "Lament cancelled."; any other action, opening a picker, or a new battle drops it.
- Weather: a second list; each choice's effects as `"{type words} +n%"` or "No combat modifiers.", button "Choose".
- Golden Apex: "Starlit Sweep": "Hostile effects target all enemies. Spell damage +35%."; "Unbound Zenith": "Spell damage
  +100%. Damage bypasses Armor, resistance, and other reductions." Also asked for archived-spell items and casts from the sheet.
- The picker closes after a success; if refused it stays open. When the turn ends it closes (6266), and re-renders at each
  render while open.
- `closePicker` always focuses the Spells or Item button by `pickerKind` (6276; Fault 26).

### 3.5 Turn order

Classic: ten chips with portrait, number 1–10, label, player / ally / enemy colour (6232). Stage: "Turn order", first the
acting actor "Now", then up to ten more with 1…10 (stage:265–276), by name (6210), while
the classic chips say "Enemy {n}".

### 3.6 Log

`battle.log` holds up to 200 lines (part A). Classic: the whole list, scrolled to the end, `aria-live`. Stage:
each line becomes a toast when its beat plays (at most 4, 9 s; stage:297–307), read out by the announcer; the history opens
on hover, focus or the pin button. Colour class by text (stage:287–296, regex on the message, first match): fall, turn, heal,
spell, miss, hit, result, note. **The kinds are derived from English text**; the port should give each line a kind.

### 3.7 Reaction prompt (850–907, html 703–711), Hellish Rebuke

Modal with "OPTIONAL REACTION · 0 AP", `"{item} · {actor}"`, `"{actor} took {n} damage. Return {power} {element} power to
{attacker}?"`, `"{cost} Mana · {mana} available · 0 AP"`, "Normal Fire resistance and Armor apply. Combat pauses until you
choose.", buttons `"Retaliate · {cost} Mana"`, "Decline". Only while the battle view is open; it stops the AI, all actions and
pickers. Escape, × and Decline decline (`"{actor} declines {item}."`); Tab stays inside. Reactions are a queue (max 32 on
load); summons' and enemies' ones resolve by a rule (881): expected damage > 0 and (it kills, or it is >= 10 % of the Mana cost
and at least 10 % of max Mana remains).

### 3.8 Stage view only (battle-stage.js)

- Combat resolves at once; `stage(type, detail)` events become **beats** (turn, strike, spell, item, stance, meditate, run,
  skill, phase, finish, interrupt; 378) with **impacts** (log, hp, mana, miss, status, equipment, stunned, summon, season,
  order). All events until the current synchronous action ends belong to the open beat (393–397). HP bars and log lines appear
  when the beat plays, not when the rule runs. AI turns wait for the queue (`whenIdle`).
- Sprites are buttons (target choice as in 3.3): label `"Target {name}[, a of b HP, c of d Mana][, fallen]"`; own side only
  for the numbers; HP bar for everyone, "low" at <= 30 %; Mana bar only for the own side; up to 6 status marks with tooltip
  `"{name} · n turn(s)"`, kinds guard, evade, stun, trap, mark, debuff, buff (6121–6129): **here enemies' effects are
  visible**, unlike the classic card.
- Floating text: `-n` as "n", critical style, `+n`, `+n MP` (hidden for enemies), "Miss", effect names, "Stunned". Enemy
  healing shows its number here, while the log leaves it out.
- Banners: "Your turn", "{name}'s turn", "Victory", "Defeat", "Escaped", season/order names.
- Badges: season / dream law / storm (6205) and boss order (6169–6205): GM13–GM16.
- "Speed up" (`battleSpeed` instant): no animations and no AI delay; title "Speed up: skip battle animations" / "Speed up is
  on: animations are skipped". Pace factor slow 1.5. Animations also off by the setting or the system's reduced motion.
- **`Math.random` is used by the view** (idle offset per sprite stage:51, spread of floating text stage:330; also
  battle-effects.js, music.js), at times that depend on timers. For scripted draws use the classic view or give the view its
  own source; in the port they must be separate generators.

### 3.9 Rewards (1419–1453, html 712–726)

After "Victory": modal "VICTORY · SPOILS / Battle rewards"; "Experience earned" `"{n} EXP"` (0 at the level cap), "Money
recovered"; "Experience and money have already been added. Choose whether to keep the items below."; per item name, `"{rarity}
· {category}"`, `×n`; or "The enemies carried no usable items."; "Discard items" / "Keep all items" (focus). All or nothing;
no close by Escape. Both choices end in: Field Notes' question (`window.prompt`, GM8), view → sheet, save. Defeat and escape
have no window: only outcome text and log.

### 3.10 Keyboard

Escape: Lament first, then picker, reaction (declines), setup, cutscene skip. Tab stays in picker and reaction. Enter/Space on
own cards; everything else is a button. There are **no hotkeys** for actions.

## 4. Loading and validating enemies

### 4.1 Loading (6496–6522)

- File list: the links of the folder listing `enemies/?v=<time>`, else `enemies/index.json`; only `*.json`, not index.json;
  sorted by `localeCompare`. All loaded in parallel; **a bad file is left out, the others stay**; errors joined with spaces
  ("Could not load <path>", or 4.3). Shown only in the Dev setup window. No enemy at all: throws the errors or "No enemies
  available".
- `ensureEnemiesLoaded` loads once per session (shared promise); at start only if a battle was restored (7037–7038). The
  definitions' order is that of the files; ids are looked up with `find` (first wins; doubles aren't refused).
- Validation needs races, classes, spells and items loaded first (races, items, classes, spells: `synchronizeSourceFiles`).

### 4.2 Schema

Character part: goes through the hero's `normalizeCharacter` (app:1399–) with `startingPerkPointGranted: true`; missing stats
become 10, unknown keys vanish, level 1–100. Read by `validateEnemy` (6375–6495), defaults in brackets:

| Field | Rule |
|---|---|
| `name`, `stats`, `raceId` | required, race must exist |
| `id` [slug of the name] | not checked for doubles |
| `element` [null], `attackElement` [null] | a known spell element |
| `resistances` [{}] | taken as they are, unchecked |
| classLevels, inventory, equipment | every class and item must exist (knownSpells: not checked here) |
| `drops` [[]] | item exists and may drop; chance 0–100 [100]; minimum >= 1 [1]; maximum >= minimum; the two guarantee flags only `true`, only masterwork equipment, not both |
| added drops | goblin: Stunted Sword 5 % (replaces an own entry); class vampire: Blood Crystal 1 %; non-boss demon/devil: Noble Hero 1 %; non-boss undead/demon/devil that is no object: Hexbane Coat 1 %; every one but objects: Shadow Crystal 0.05 % (each unless already listed); order as here |
| `baseArmor` [null], `maxHpPercent` [0], `maxManaPercent` [0], `turnStartManaPercent` [0] | >= 0; the last 0–100. A negative baseArmor or maxManaPercent becomes 0 without an error |
| `aiProfile` [null] | a known profile |
| `aiSummonCondition` | maximumLiving 0–100, raceIds non-empty and known |
| `noDropItems` [[]] | each in the inventory |
| `startingSummons`, `startingAllies` [[]] | {enemyId, count 1–50 / 1–49}, total <= 50 / 49; whether the enemy exists is checked only at battle start |
| `initialSkillCharges` [{}] | unlocked skill, 1–100 |
| `phaseTransitions` or `phaseTransition` | not both; name; threshold > 0 and < 100, falling; heal 0–100; known spells; stat/defence keys; spellDamagePercent 0–500; activateSkill needs an initial charge; summons count 1–10; cinematic known |
| `naturalWeapon` [null] | in `ForgeRules.NATURAL_WEAPONS` |
| `experienceRewardMultiplier`, `moneyRewardMultiplier` [1] | negative → 0 |
| `unique`, `inert`, `unlivingCaster` [false] | only `true` counts |
| `formerNames` [[]] | non-empty strings |
| `introCinematic`, `oldWounds`, `storm`, `infernalSacrifice`, `starTrials`, `dreamLaws`, `phylactery`, `heartCores`, `reforge`, `royalDuel`, `warband`, `seasonCycle`, `spellPowerAura`, `livingAllyProtection` | boss parts, GM9–GM16: 6421–6461, 6478–6481 |

Unknown fields are ignored without a word.

### 4.3 Refusals

Without the name: "Enemy needs a name, stats and a valid race." All others `"{name}: …"`: "unknown spell element {x}" (6377),
"missing class {id}" (6379), "missing item {id}" (6380), "invalid drop {id|entry}" (6383), "guaranteed drops must be
masterwork equipment" (6386), "first-kill guarantees must name masterwork equipment and cannot also guarantee until claimed"
(6387), "Stunted Sword must be loaded for Goblin drops" (6392), "Blood Crystal must be loaded for Vampire drops" (6400),
"{item} must be loaded for its drops" (6410), "baseArmor / maxManaPercent / maxHpPercent must be a nonnegative number"
(6414–6418), "invalid turn-start Mana regeneration" (6420), "unknown intro cutscene {x}" (6422), "unknown phase cutscene {x}"
(6424), "unknown AI profile {x}" (6427), "invalid old wounds" (6429), "invalid storm" (6431), "invalid infernal sacrifice"
(6434), "invalid star trials" (6438), "invalid dream laws" (6441), "invalid phylactery" (6446), "invalid heart cores" (6449),
"invalid reforge" (6452), "invalid royal duel" (6454), "invalid warband" (6457), "invalid season cycle" (6461), "invalid AI
summon condition" (6463), "invalid non-droppable equipment" (6465), "invalid starting summons" (6467), "invalid starting
allies" (6469), "invalid initial skill charges" (6472), "invalid phase transitions" (6473), "invalid phase spell damage bonus"
(6475), "invalid phase transition" (6476), "invalid phase activation" (6477), "invalid spell-power aura" (6479), "invalid
living-ally protection" (6481), "unknown natural weapon {x}" (6483), "unknown attack element {x}" (6488).

Fields present in the 174 files: listed in Part 7 (GM9).

### 4.4 Consumables, key items, ingredients (6347–6374)

Consumable: id `consumable-…` unique, name, integer `priceSilver` >= 0, usable effects (a `mapAction: "camp"` item may have
none): else "Invalid consumable definition". Key item: id `key-item-…`, name, description, known rarity, price,
`shopAvailable: false`: else "Invalid key item definition". Also "Consumables must be an array", "Key items must be an array".
Any error keeps the old lists: `"{error}. Keeping the last loaded inventory catalogue."`. **One bad entry refuses all.**

## 5. Starting a battle

### 5.1 Entrances

- **Dev Mode** (html 240, 561–573; 6523–6536, 6661–6664): needs editing enabled; running battle → just shows it. "Loading
  enemies…"; then an enemy list and "How many?" 1–50; disabled at 0 HP with "Restore some HP before starting combat.", else the
  load errors. Error: `"{error}. Open the desktop shortcut to synchronize enemy files."`. Starts `count` copies of one enemy;
  a refused start says nothing (Fault 20).
- **`Combat.startEncounter(names, openingNote, guildObjective, sparkling)`** (6675): async, resolves `true` as soon as the
  battle has *started*, `false` if refused (battle active, 0 HP, no or > 50 names). Throws "An encounter references an
  unavailable enemy." Names resolve through `name`, then `formerNames`. Callers: map.js 797–814 (travel, guild; "Encounter
  failed to load: …", "Could not begin combat. …", "Combat could not start."), church-of-talos.js 95–104 ("At the Church of
  Talos, the thunder cult answers your challenge."), hearth-home.js 36–45 ("At Hearth Home, Ornn sets down his hammer and takes
  up your challenge.").
- **`Combat.attemptTravelEscape(names, bonus = 25, objective, sparkling)`** (6679–6693): the escape before the battle.
  `chance = clamp(escape(SPD, LCK, fastest enemy SPD) + bonus)`, then `Guild.escapeChance` (search and escort objectives are
  harder), one `roll`. Fastest SPD from the enemies' characters with Limitless, ×1.3 and ×1.4 applied, without forged weapons,
  summons or added allies (Fault 22). Result `{success, chance, fastestEnemySpeed}`. Failure → battle starts with
  `"Pre-combat escape failed ({n}% chance)."`.
- **`Combat.rollSparkling(names)`** (1558–1564): when the encounter appears (map.js 771), kept in `worldState.pendingEncounter`
  so the result can't be re-rolled: none if any enemy is a boss or unknown; else per name in order one `roll(chance)` (objects
  excluded, and not rolled); chance = 0.1 %, 2 % for the Cull's target, × min(2, 1 + LCK/500).

**Nobody gets the result as a return value.** Results go out through callbacks in `finish` (1347–1383), in this order:
Victory: `ChurchOfTalos.onVictory(battle)`, `HearthHome.onVictory(battle)`, `Limitless.onVictory(battle)`; then
`Limitless.render()`; Escaped: `Guild.avoidObjective(objective, rematchId)`; the log line; effects, charges and active skills of
everyone cleared; Defeat: party moved to the nearest town (1322–1346), `" You were returned to {town}."` added to the result
and logged; `Guild.onBattleFinished(result, objective)`; `Music.sync()`. Per kill: `Guild.onEnemyDefeated(actor)` (1521, other
reader). The port: one result event with outcome, objective, killed enemies.

Texts of results: `"Victory — all enemies defeated.[ {n} EXP earned.][ {money} found.]"`, `"Defeat — your party has fallen."`,
`"Escaped — you fled the battle ({n}% chance)."` (1635, 1644, 4832). Code all over checks `startsWith("Victory")` etc.: use
an enum in the port.

### 5.2 `startRoster(definitions, openingNote, guildObjective, sparkling)` (6568–6660), in order

1. Refuse (`false`) if a battle is active, player HP <= 0, or not 1–50 enemies.
2. `startingAllies` of all enemies: sum per id; add the missing ones behind the roster (existing ones of that id count);
   refuse if unknown or more than 50 in all.
3. Stop cutscenes, reset the stage, drop Lament, reaction and equipment-charge state.
4. New battle: `version 1, active, current null, ap 0, result "", experienceEarned 0, moneyEarned 0, lootItems [],
   observedSpells [], reactions [], lootResolved false, soloVictoryRecorded false, log []`. Actors: **player** (id "player",
   name "You"), **companions** in party order (own id and name, `companion: true`, sharing the character object), then enemies.
   Each: counter 0, turns 0, no effects, `combatKills 0`. No HP check for companions: one at 0 HP takes part as fallen.
5. Skills with cooldown "combat": companions' and the player's states deleted (ready again).
6. Enemies `enemy-1 …` in roster order. Per enemy: name + `" n"` if several share the definition's name; prefix "Empowered "
   (first enemy, objective "hunt" or "artifact"), then "Sparkling ". Character = deep copy; **Limitless** on:
   `LimitlessRules.scaleEnemy(copy, player level, definition)` (limitless-engine 90–101). **`armEnemy`** (1386): catalogue
   weapons, off-hands and armor become forged ones (forge-engine 1725–1776: per piece **draws**: 1 for its level, 1 for the
   type, then the generator's own). `naturalArmor` 20-ish if no armor or shield is worn (290). First enemy with an objective:
   `guildObjective`; Empowered: every stat `floor(x * 1.3)`. Sparkling (index list; none if any enemy of the full roster is a
   boss, none for objects or added allies): every stat `floor(x * 1.4)`, max HP doubled in `values()`. `activeSkills = {}`
   plus the initial charges.
7. When all exist: each actor's `resourceMax` = its max HP and Mana **now, fixed for the battle**; enemies are filled up; the
   party keeps its current HP and Mana.
8. `startingSummons` of the enemies, one by one (GM7/GM9).
9. For each actor (roster order, summons included): combat-start passives (persistent summon, random animals with **1 draw
   per animal**, a random summon spell **1 draw**), then low-health equipment. Then for each actor the artifacts' battle start
   (657–679).
10. The player's duration skills already active get `skillExpiry = durationTurns + 1` (player only, Fault 23).
11. Log: the opening note; `"Combat begins against {Empowered }{name[ ×n], …}."` (Sparkling isn't named).
12. `advance()`: the first turn: all counters start at 0, so the fastest acts first; equal Speed → earlier in the roster
    (player, companions, enemies). Log `"Your turn — {n} AP."` / `"{label}'s turn — {n} AP."`.
13. Battle view opens, boss intro plays, `refresh()` (which saves), Limitless and music are told.

Order of draws at a start: (Sparkling rolls when the encounter appears) → [escape roll] → armEnemy per enemy → starting
summons, each armed the same way (`summonFriendly` 2926: every summon draws like an enemy) → combat-start passives per actor → the first turn's start effects.

## 6. Saving and restoring

### 6.1 When and where

- `Combat.serialize()` = a deep copy of the whole `battle`, or null (6775). `saveCharacter()` (app:1839) writes it as
  `combatState` into the character's record in local storage (key `emberfall-character-stats`); errors are swallowed. The file
  export has the same field (app:1857, format version 22).
- Saved: after every successful action, every AI action, every turn change (1671), every target choice (6770, 6960), after
  the rewards (1452), at window close (desktop main), and by everything on the sheet. Never in the middle of an action by the
  battle itself. A save also happens *between* AI actions, so a battle can be continued at any action.
- The AI timer and beats aren't saved.

### 6.2 Shape

`battle`: `version 1, active, current (actor id), ap, result, targetId, log, actors, experienceEarned, moneyEarned, lootItems,
observedSpells, reactions, lootResolved, soloVictoryRecorded, actionSerial`, and per mechanic `weather, phoenix, kingsBanner,
season, warband, royalDuel, storm, reforge, heartCores, sacrifice, phylactery, dream, star` (GM7–GM16). Actor: 5.2 plus
`maxHp, maxMana` (cache), `ai`, `barrierHp, critMisses, ki, sorceryPoints, stormCharges, openWounds, summon… fields,
equipmentCharges, equipmentSummons, damageHistory, last…` fields. **Enemy, companion and summon characters are saved whole
inside the actor**; the player's HP, Mana, skills, inventory are not in the battle but in the character record itself.

Not saved: pending Lament, open picker, the chosen Foretell action, the running reaction multiplier, cutscenes.

### 6.3 `restore(saved)` (6694–6758)

1. Always: stops timers, cutscenes, stage, closes rewards and reaction, `battle = null`.
2. Accepts `version === 1` with 2–100 actors; else there is no battle.
3. On a copy; any error → **the battle is gone without a message** (6753): an actor without string id/name or with a double
   id; a companion who is no longer in the party ("Missing companion"); no "player"; a `current` that isn't an actor.
4. Repairs: renamed enemies (name or name + " …"); counter >= 0; turns >= 0; no phase flash; effects without a finite
   `expiresTurn` dropped; AI memory cleaned (`CombatAI.memory`); charges/summon maps default {}; non-player characters through
   `normalizeCharacter` with level cap 200; companions **re-linked**: the party member takes the actor's character; ap 0–100;
   EXP and money integers >= 0; loot only items that still exist and may drop; log: strings, last 200; reactions: valid
   ones, first 32.
5. Active battle: `resourceMax` kept (floored); old saves without it use the saved `maxHp/maxMana`, else computed.
6. `ap = min(ap, actionPointMaximum)` of the acting actor (6752; Fault 39).
7. Always opens on the **character sheet** (`switchView(false)`): the battle is paused until "Return to combat". An unresolved
   Victory opens the rewards again.
`enemyDefinitions` are loaded afterwards (7038); then `refresh()` runs the outcome check and, if nobody has the turn, the next
turn. Derived values (armor, speed, cards) are computed anew, so changed data files change a running battle, except the
fixed HP/Mana caps.

### 6.4 What happens to a running battle

- **Start of the game**: restored (7034), but before consumables and key items are loaded (Fault 21).
- **Loading a character file** (the only "character switch"): `applyCharacter` (app:1901–1971) → `restore(file's combatState)`:
  the running battle is replaced by the file's one, or ended without result if it has none; no question about the battle
  (Fault 35).
- **New character** (app:2141–2209): two confirmations, neither names the battle; `restore(null)`.
- While a battle is active: time doesn't pass (app:5542), training, shops, rest and travel are blocked by `Combat.active()`;
  equipment and the sheet's stats stay editable where Dev Mode or the sheet allows it, and act at once (`onSheetChange`
  1684–1688 → refresh).
- A pending encounter is cleared if a battle is active at load (map.js 1459).

## 7. Hooks for later milestones

What the core (GM5) must offer; the rules themselves aren't described here.

**GM6 (ingredients, alchemy, forge)**: `consumablesOf`/`ingredientsOf` in the picker (6318–6321); `eatIngredient` (4467–4485):
an "item" action for 1 AP whose effects come from `AlchemyRules.assimilation`; keep-the-item chances (Part 1.6); `armEnemy`
(1386) at battle start and for every summon (2926) with its draws; loot from forged items (6732 checks each id still exists).

**GM7 (spells, summons, weather)**
- `cast` (4262–4413): one action with options `{extraTargetId (Lament), apexChoice, weatherChoiceId}`; the core gives target
  redirection (2419–), AP/Mana payment, `actionSerial` (4295), `applyEffects` with power, element and the spell itself, the
  action record (1704) with the Mana spent, and an "interrupted while cast" way out (4323–4333) that still costs.
- Pieces around it: absorption 4004, Lament 4046–4052, Golden Apex 4053–4057 and 6289–6305, weather 4058–4070, spell miss
  2842–2849 and 4118/4350, spell effects default 2822–2826, `spellPowerAura`/`party-spell-cost` queries (6809–6824).
- `summonFriendly` (2896–2962): adding an actor mid-battle (id `summon-<sequence>`, counter 0, own caps, max 100 actors,
  limits, lifetime in turns, owner), removing one (lifetime 1245, death: `notifySummonLost`), a dead enemy consumed (2900);
  bodies `defeatedEnemyFor` 2852; `aiSummonAllowed` 2884. AI: summon score 5299–5310, weather 5205–5231.
- Actors join `battle.actors` while others iterate over copies: keep that.

**GM8 (classes, skills)**
- `useSkill(actor, key, target, option, phaseActivation)` (4572–4805) and `skillReady` (368); `skillEffectPower` 4562,
  `castRandomSkillSpell` 4527. Needs: per-actor skill states with charges, uses per battle/turn, expiry in own turns
  (`skillExpiry`), "active until next attack/spell" states consumed by attack and cast (`consumeSkill`), other costs (Ki,
  Sorcery Points, blood supplies, money, HP, an item).
- Action record for predictions and "last action" (`recordTurnAction` 1704), called by every action **after** paying and
  before its effects (e.g. 4808, 4819, 4827), and Foretell's list of kinds (6261).
- Low-health triggers 3937–3978 after any damage (2253); stance and Meditate counters on the character (4809–4810); combat-start
  passives 6537–6567; `actionPointsFlat`, action restrictions 319–328; victory records 1641–1643; `lootEnemiesCollected` 1445;
  Field Notes 1454–1468 (`observedSpells`).
- AI: `skillCandidate` 5412–5703 with the special keys 5687–5691, `withPreviewSkill` 5385–5403 (the 11 timed types), role by
  class 5817; read-intent 4636–4638 asks the AI of another actor.

**GM9 (enemies)**
- Enemy fields to carry on the actor (6607–6627): resistances, dropTable, noDropItems, baseArmor, naturalArmor, naturalWeapon,
  attackElement, maxHp/maxManaPercent, turnStartManaPercent, element, unique, inert, unlivingCaster, reward multipliers,
  phases, living-ally protection. Census of the 174 files: every file has format, version, id, name, level, raceId,
  classLevels, stats, inventory, equipment, knownSpells; often drops 70, naturalWeapon 58, element and resistances 55,
  perkPoints 46, availablePoints and permanentDefenseBonuses 38, permanentBonuses and activeSkills 36, manualAllocations 29,
  currentHp/currentMana 28, baseArmor and maxHpPercent 20, aiProfile 18, unique and introCinematic 12, noDropItems 6,
  phaseTransitions 4, startingAllies, experienceRewardMultiplier, maxManaPercent 3, moneyRewardMultiplier,
  turnStartManaPercent 2; 1 each: attackElement, dreamLaws, formerNames, heartCores, inert, infernalSacrifice,
  initialSkillCharges, livingAllyProtection, oldWounds, phaseTransition, phylactery, reforge, royalDuel, seasonCycle, starTrials,
  startingSummons, storm, unlivingCaster, warband. **No file uses `aiSummonCondition` or `spellPowerAura`** though both are
  validated and read. No enemy carries a consumable today.
- AI profile hook (2.8). Phase change on HP loss or at turn start (473–478, 1074); `phaseDamageFloor` in forecasts.
- Objects (`inert`) take turns that do nothing (1266).

**GM13–GM16 (bosses)**: what my range calls of lines 2957–3916: `seasonState` (4258, 4315: seasonal spell variants and the
wheel), `feedStorm` (4393: lightning spells cast), `lawAmount` (4386: spell echo; 2259 rebound), `oldWoundsOf`/`setOpenWounds`
(4083–4085: Stonecrust), `phylacteryGuardFor` (5000, single-target redirection), `phylacteryOf`/`phylacteryHolds` (6013,
4977 via `lichManaBarrier`), `royalDuelPartner` (5932; and `opponents()` leaves out those outside a duel, hence "has no one
within reach"), `warbandPreyFor` (6037, × 1.6), the AI profiles 5850–6007, turn hooks in `advance` 1251–1264, `stageLook` and
badges 6135–6205, music themes 6781–6808, boss intro 1172 and phase cutscenes, the AI's wait for them (1681).

**Queries other parts ask of the battle** (6760–6913): `active`, stat/defence/caps of the evaluated actor in battle,
`healthBelowPercent`, `fightingRace`, `livingOpponentCount`, `hasLivingPartyAlly`, `canUseSkill`, sheet previews of companions
(`previewValues`, `previewDefenseBreakdown`, `previewClassEffects`, `previewSheetDetails`, `previewClassOptions`: "Training is
unavailable during combat"), `enemyDropSources`, `enemyIdsNamed`, `castFromSheet` ("Spells can only be cast during your
combat turn"), `skillFromSheet` ("Skills can only be used during your combat turn"; Foretell: "Choose the enemy's predicted
action, then use Foretell."). Sheet casts and skills work only on the *player's* turn, not a companion's (6817, 6902–6904).

## 8. Faults

"C" = confirmed by reading the code paths, not run. "Odd" = may be intended. The port follows the old rules, so each needs a
decision: keep or mend.

1. **Debuff immunity also blocks better healing** (C, 4489, 4495): `healing-received-percent` counts as a debuff with any
   sign other than 0. See: a debuff-immune race, or anyone within 2 turns of a Panacea, drinks Bloodroot Tonic (+20 %): the
   item is spent, no effect. Elixir of Renewal loses its +15 % likewise.
2. **"Debuff" has two different lists** (C, 3993–3999 removable, 4486–4491 blockable). Weaker healing isn't removable;
   `incoming-damage-percent` is removable but not blocked; negative spell power, outgoing damage, resistance, dearer spells are
   neither. So Panacea ("removes every negative effect, and none can take hold") does neither for Enfeebling and Hexing vials.
3. **Potions and heal spells go around the Connected Balancer** (C, 4168, 4674, 4771 call `setHp`, not `healHp`), against the
   comment 524–528 ("damage and healing its wearer receives in battle is cut").
4. **Healing-received effects count only for `heal` effects** (C, 4163): regeneration, lifesteal, skills and artifacts ignore
   both the bonus and the poison's penalty (`healingPenalty`); the AI's heal forecast ignores them too (5277).
5. **Overheal barrier can shrink a bigger barrier** (C, 4167, 4675): `min(cap, barrier + excess)`, also with 0 excess: someone
   with a 200 HP barrier healed by a caster with cap 100 has 100 left.
6. `stun-chance` ignores `durationTurns` (always 1 turn) and says nothing on a failed or resisted stun (no data affected). Odd.
7. **Instant death isn't a normal death** (C, 4242–4245): "instantly defeats" is logged even if an unskippable phase keeps the
   boss alive (475); no "falls." line, no kill credit (`recordCombatKill`: kill bonuses, artifacts), no `notifySummonLost`,
   `dropStandards` or Phoenix note; ignores barriers.
8. **A second trap of a kind on the same bearer replaces the first** (C, 4146–4147) though the limit counts traps: the item is
   spent for nothing.
9. Item kept by chance: "recovers {item} after placing it" also for drunk potions and thrown poisons (4446). Text.
10. **The picker checks the wrong Mana cost** (C, 6323 against 4288): timed cost effects and streak discounts are left out;
    a payable spell can be greyed out, or an enabled one refused with "This action is unavailable…".
11. **Refused attacks and casts have already rolled** taunt and intercept, with log lines (C, 2752 and 4281 before the checks). A
    refused click costs nothing but writes "… intercepts" and uses random numbers. For the scripted comparison: copy or mend
    on both sides.
12. **The AI gives 0 to many effect types** (C, 5202): cure, poison-dot, barrier-percent, turn-start-restore, weapon-hit-percent,
    element resistance, crit, undying, immunities. Latent: no enemy carries consumables. Also a repeated same item buff isn't
    seen as one (5800 passes no name, so 5160 finds nothing).
13. The AI's stun value tests debuff immunity, not control immunity (5293; skills 5601): it may stun someone who can't be.
14. **Forecast and real damage are two hand-kept copies** (4859 against 2100–2166). Not in the forecast: random damage percent,
    reaver, against stunned / quest target, Battle Standard, First Light, the prism, second strikes and repeats of weapons,
    gambit's hit percent; the rune trap is applied to spells only, really also to ranged hits (2156); Inverted Mercy.
15. Read-intent (4637) and `previewAiDecision(other)` plan the other actor with the **current** actor's AP (`battle.ap`). C.
16. Enemy summons and standards are called "Enemy summon-3" (31). Text.
17. Enemies' spells: "Enemy 1 casts a spell", but the next damage line names it. Odd.
18. Wasted actions aren't refused: Meditate at full Mana (4 AP, "restores 0 Mana"), Guard while guarding (2 AP), a potion for
    someone who can't be healed ("restores 0 HP"). C (4817–4823, 4806, 4166).
19. `battle.weather` isn't cleared when the weather ends, and later arrivals don't get the weather (4058–4068). C.
20. **Silent refusals at the start**: the Dev window's Start does nothing visible when `startRoster` returns false (6946,
    6661–6664): count + required allies > 50, or an unknown ally id. C.
21. **Loot of an unanswered victory is lost on restart** (C): at app start `restore` (7034) runs before consumables, key items
    and ingredients are loaded (7036; they aren't cached), so 6732 throws them out of `lootItems`. See: win, close the game
    with the rewards open, start again: potions, key items and ingredients are missing for good; perhaps "The enemies carried
    no usable items.". Also: a finished battle without a `result` text crashes at 6757, outside the `try`.
22. The travel escape's enemy speed differs from the battle's (6682–6687): added allies are missing, Sparkling counts even with a
    boss present (only if data gave such an index; `rollSparkling` never does). Odd.
23. Duration skills active at the start get their expiry for the player only (6648), not for companions. C; effect on
    companions not confirmed.
24. A weapon's poison replaces the thrower's own item poison on the target (2369: all `class-poison` of the owner). C.
25. `foes.sort` in `skillCandidate` (5453) reorders the frame's cached `opponents` list: later loops, and ties, see another order.
    To give the same decisions the port must copy this or show it never matters.
26. After an item's Golden Apex choice the focus goes to the Spells button (6276, `pickerKind` is "apex"). C.
27. Durations count the current turn: "for 3 turns" on oneself is this turn and two more. Odd, a convention of the whole game.
28. Texts: "gains {source} for 1 turns.", "You restores", "You gains"; the same "gains" for harmful effects (4252). C.
29. **Effects after a spell's damage still hit the dead** (C, 4247–4253, 4171): "Enemy 2 falls." then "Enemy 2 gains Ember
    Brand for 3 turns.". 82 spells have a later effect on the target.
30. Sweeps roll taunt and intercept per foe, so one taunter can take every blow of a sweep (4105, 4697). Odd.
31. **A regeneration effect can undo a death at turn start** (C, 1033–1038 has no `hp > 0` check, unlike 995 and 1013): poison kills
    ("falls.", kill counted), then `turn-start-restore-percent` lifts the actor above 0 and it plays on (1244).
    See: Elixir of Renewal, then die of poison at the start of the turn. (`healHp` was read as not refusing the dead.)
32. A `damage` effect without a recipient, the default for a damage spell without effects (2825), would hit the caster. Latent.
33. **The AI never values Mind or Vitality changes** (C, 5170–5172): looks for `.primary.stat`, but spells (app:2281) and items
    (app:3362) use `.key`. So 17 spells' Mind/Vitality parts count 0, against the comment 5168.
34. "Deactivate" on the sheet works during a battle, also on an enemy's turn (app:5685). Likewise equipment can be changed on
    the sheet at any time in a battle for 0 AP (app:4092–4115 has no battle check). Odd; decide.
35. Loading a character file or New character drops a running battle without saying so (app:1949, 2141–2148). C.
36. The rules text says "Spells always hit" (html 607), but miss chances exist (2842). C.
37. Area spells never get the AI's focus, kill (× 1.5) and "acting soon" bonuses, as their target is the caster (5154, 5235). Odd.
38. An item-cooldown skill can fail after AP and Mana are paid (4603–4608). Latent (`skillReady` guards).
39. **Extra AP is lost on reload** (C, 6752 against 1294–1295): the Hourglass of Haste lifts AP above the maximum on the first
    turn; restoring caps it. See: Hourglass, first turn, close and start: AP back at the maximum.
40. **Weather spells cast from the sheet don't ask** (C, 6902, 4059): the first weather of the list is taken. The battle's
    picker asks.
41. Load failures of a saved battle are silent (6753): e.g. a dismissed companion ends the battle with no word. C.
42. One wrong consumable or key item throws away the whole new catalogue (6352–6365, 6373), while a wrong enemy only itself. Odd.

## 9. What can be tested how

- **Pure, in Node** (`require` of the file, puts itself on the global object): `combat-engine.js` (`CombatRules`; part A),
  `combat-ai.js` (`CombatAI`: `memory, remember, intent(context, candidates), rank(candidates, context), actionKey`),
  `alchemy-engine.js` (needs `globalThis.window = globalThis` and `alchemy-data.js` first), `limitless-engine.js`
  (`scaleEnemy`: level 10, STR 10, SPD 7 at hero level 50 → 62, 58 **[ran]**), `forge-engine.js` (`armCharacter`, random
  injectable). Good for table tests: write inputs and the old outputs into fixtures.
- **Test client only** (needs page, catalogue, character globals): everything in `combat.js`: forecasts, candidates, effects,
  start, restore, rendering, enemy validation. The old checks load a **second copy of combat.js with a hook**: the text
  `"  window.Combat = {"` is replaced so that inner functions (`attack, cast, useItem, hurt, values, setHp, getBattle` …) come
  out, with `BattleStage.enabled = () => false` and `GameSettings.enemyDelay = () => 1e9`
  (`test-client/tests/artifact-rework-browser.js` 11–24). That is the way to compare rule by rule with a scripted
  `Math.random`: log the calls' count and results too.
- With the scripted random: classic view or stage off (3.8), music off; `localeCompare` fixed; `Date.now` matters only for
  delays. Compare after each action: actors' HP, Mana, effects (key, amount, expiresTurn), counters, AP, `targetId`, log lines,
  number of draws.
- `Combat.serialize()` → JSON is the natural state fixture; `Combat.restore` sets one up (minus Fault 21 and 39).
- AI: `Combat.previewAiDecision(id)` gives kind, target, spell, skill, stance, intent, reason, score, damage, kill chance;
  compare for the 530 cases of `combat-performance.cjs` and the states of `combat-lifecycle-fixture.json`; the same runs measure
  speed (limit < 1000 ms).
- Rendering: texts and disabled reasons from `#combat-actions`, `#combat-ability-list`, `#combat-turn-status`, `#combat-log`.

Not run by me: any of `combat.js` (reading only), any test suite.
