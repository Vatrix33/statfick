# What the port already has for magic (GM7)

A snapshot of 2026-12-25, written for GM7's design by a read-only worker from the port at `f1263de7`. GM7's design wins where they differ, and its answers to the questions at the end.
It belongs to three other surveys, which it doesn't repeat: `magic-rules.md` (RULES: the old game's casting, effects, summons, AI), `magic-content.md` (CONTENT: the 549 new spells, their 116 kinds of effect,
a proposed record) and `magic-towers.md` (TOWERS: tower, Institute, spell book, Augmentation menu, the old Tier 10 scenes).

**How to read it.** `D/` = `engine/Game/Statventure.Game.Data/` (the rules and the records, no screen), `P/` = `engine/Game/Statventure.Game/` (the program), `T/` = `engine/Tests/Statventure.Game.Tests/`, all other paths under `engine/`.
A number after a file is its line. COMBAT, TOWNS, ARMS, HERO, WORLD, FOUNDATION, SCENE, AUDIO are the design docs in `Docs/Game/` and `Docs/`; GP = `Docs/Game-Plan.md`; AUG = `Docs/Port-Tasks/12_Spell_Rework/Spell-Augmentation.md`.

**Marks.** **[ran]** = counted or seen happening by this survey, **[read]** = read in the code or a doc. A section's mark holds for every line of it unless a line has its own. No test was run, nothing was built.

**How hard.** S = a part of a step, M = a step of its own, L = two or three steps, XL = more. A step is one of the size of GM5's (COMBAT, "Steps").

---

## 0. At a glance

| Part | In the port today | Missing for the 549 spells | How hard |
| --- | --- | --- | --- |
| A spell's hit, its status, its reaction | done: `StrikeWith`, `HelpWith`, 13 statuses, 12 reactions | calling them: nothing but tests and the balance study does | S |
| Casting: may it, what it costs, does it hit | nothing. `Attack` and `UseSkill` are the patterns | `WhyNotCast`, `Cast`, refusals, events, misses, several targets | M |
| A spell's numbers (power, Mana, AP) | nothing. All sums it needs are kept (race, artifacts, effects), read by nobody | three formulas, Augmentation, the worn weapon's and armour's part | M |
| The spells' effects | 46 lasting kinds in the battle; the data's `effect.applied` allows 67 kinds, 37 that last and 30 that act at once [ran] | of CONTENT's 116 kinds 21 are there, 48 in part, 47 not at all; amounts from the power, chances, conditions | XL |
| Summons | a creature comes, fights by itself, is saved, stands, is drawn as a mannequin, goes | creatures' data (none is there), growth by the power, how many a spell may have, their extras, arming | L |
| The others' choices | the ranking knows spells; every choice is tried by the real rules | one list more, and the worth of what blows don't show (summons, Mana, weather, spell power) | M |
| The screen of the battle | button, picker, log, stage, sounds, all by events | the rows, a beat "Cast", sentences, looks, sounds | M (code), L (looks and sounds) |
| Weather by a spell | in battle done; on the map the rule is done | the kinds' data and the clock are GM4's; choosing one; its picture on the stage GM10 | S now, rest waits |
| Hero, save, spell book | nothing but the disabled button; the inventory and the catalogue are the patterns | sheet version 3, the window, learning, unlearning, Dev Mode's list | M |
| Tower, Institute, runes, Augmentation | stock, prices, window frame, anvil's rules, rune prices and texts | two places, three panels, rune rules, two rooms | L |
| Tier 10 scenes | the engine's sequencer, whole and tested; no game code uses it | the first use in the game, 12 scenes, a view for them | L |
| A new kind of record, 549 files | the machinery finds a record by itself; editor, checks, packs follow | the record, a reader, lists in about ten tests | M |

**The largest single thing is not casting but the effects:** 95 of the 116 kinds need work in the rules. The seams GM5 left cover the way of a spell, not what it does.

**What nothing in the port has, and no other milestone gives before GM9:** a creature's data. `BattleRules.Creatures` (`D/Battles/Battle.cs` 19) is an empty list; every summon spell fails until somebody fills it (section 5).

---

## 1. The battle's rules [read]

`D/Battles/` is a library without a clock, a screen or a sound. A `Battle` holds the fighters; an action is a method that returns the list of `BattleEvent`s of what happened. Chance is drawn from one function given at the start, in a fixed order, so a test can count draws.
`Battle.Copy()` makes a second battle to try things on; the others' choices and every number shown before a blow use it.

### 1.1 The frame of an action

| Seam | Where | Today | For spells |
| --- | --- | --- | --- |
| Rules given to a battle | `D/Battles/Battle.cs` 8–34, `BattleRules(ItemRules, SheetContext)` | also `Creatures` (19), `Classes` (22), `World` (28), `Weather` (31), `Elements` (34), each a source set at its start, empty by default | one more: the spells by id. S |
| One action | `Battle.cs` 168 `Happened(Action, answering)` | runs an action, gathers its events, settles who fell, ends the battle | a cast is one `Happened`. Nothing to change |
| May I | `Battle.Blows.cs` 89 `WhyNotAct(cost, action)`, enum `Refusal` 9–70 | turn, answer first, Action Points, forbidden by a class (`ActionRestriction.Spell` exists), Mana (`TooLittleMana` 60), no target | new refusals: doesn't know the spell; race can't cast (Undead); muted or nulled; the summon is there already; nobody fallen; no room. The old words are in TOWERS 5.4. S |
| Pay | `Battle.Blows.cs` 110 `Pay(cost, why, what)`; `Battle.Health.cs` 97 `TakeMana` | takes the AP, or throws if the action isn't allowed | 6 spells also cost HP: `Lose` (`Battle.Health.cs` 112). S |
| Pattern 1 | `Battle.Blows.cs` 119–159 `WhyNotAttack`, `Attack`, `OutlookOf` | asks, pays, strikes; the outlook shows the numbers before | the same three for a spell |
| Pattern 2 | `Battle.Skills.cs` 17, 56, 68 `WhyNotUseSkill`, `ManaCostOf`, `UseSkill` | asks, pays AP, Mana, HP and more, tells `SkillUsed`, then gives what it does | the nearest: a cast tells `SpellCast` and does its parts |
| Roll | `Battle.cs` 192 `Roll(percent)` | one draw; on a try both ways are followed | a miss is one `Roll` a target |

### 1.2 The hit, its status and its reaction (GM5 step A6)

- **`StrikeWith(Hit hit, IReadOnlyList<Fighter> targets, SpellTouch touch)`** (`Battle.Reactions.cs` 52): strikes each target in turn. What each bears is noted before the first hit, so what a spell puts on doesn't set off its own reaction. Gives the damage dealt to each.
  For each target (63): the reactions its element sets off → the hit → what each reaction does → the spell's own statuses, **one draw each**. A hit of power 0 hurts nobody and sets off no trap, but puts its statuses on. A caster who falls on the way does nothing more (GM5-7).
- **`HelpWith(string element, double healing, caster, ally, SpellTouch touch, Cause cause)`** (189): ends what the element ends on allies, heals, then puts the statuses on, one draw each. Healing 0 for a spell that only brings a status.
- **`SpellTouch(statuses)`** (7) with `ReactionStrength` (1 by default): what a spell brings beside its hit. A status is a `StatusChance(Status, Chance, Turns)` (`Battle.Statuses.cs` 12) with `Stacks`, `SharePercent`, `Amount`, `Strength`, `Unpreventable`, `Incurable`: enough for every status line of the drafts.
- **`OutlookOf(hit, target, touch)`** (204): expected damage, reactions and statuses with their chances, without a draw. **The picker and the target's plate can show it at once.** No screen calls it.
- **`Hit(Power, Elements, Kind, By, Cause)`** (`Battle.Damage.cs` 26): `Kind = HitKind.Spell` ignores Armor and never crits as long as nobody sets `Critical` (SP20). Power is the finished [X].

Limits a design must know:

1. **All of it is internal and has no `Happened` of its own.** It is called from inside a cast's action (COMBAT 981).
2. **It pays nothing and rolls no miss.** The caster's own doing: targets that were missed are left out of the list, as the study does.
3. **Only the first element decides the reactions** (`hit.Elements[0]`), the least resisted decides the damage (121), the better one the weather. Where a class or a masterwork adds an element (`SpellAddElement`, `spell-add-elements`) the design must say which stands first. The 28 spells that borrow a status need nothing: the hit keeps its element, the touch names any status.
4. **Nothing lowers resistance for one hit.** `ResistanceTo` (121) has no place for the drafts' penetration and "ignores x % of resistance", nor for Augmentation's Resistance penetration. S: a field on `Hit`.
5. **"More damage if …"** (42 spells) has no field: the power is made larger before the hit, as `Strengthened` does for reactions, but for each target apart. So `StrikeWith` with one hit for all targets doesn't fit those 42; either a function that gives the power for each target, or one call a target (then the noted statuses must be handed in). M.
6. **`HelpWith` takes one ally,** `StrikeWith` many. "All allies" is a loop.
7. **Drains, Mana stolen or burnt, a barrier, a turn meter pushed** hang on the damage dealt, which `StrikeWith` gives back; `Heal`, `RestoreMana`, `TakeMana` (`Battle.Health.cs` 20, 85, 97), `Push` (`Battle.ClassTriggers.cs` 156) are there. S each.

`Tools/BattleStudy/Spell.cs` (68 lines) is the smallest working cast: it pays, reads the cost and miss effects, heals or strikes. The best thing to read before writing `Cast`.

### 1.3 What already acts on a spell's damage

Done, by `HitKind.Spell`, and to be left alone: resistance by element, the target's `DamageTaken…` and `SpellDamageTakenPercent` (for an element or for all), the caster's `SpellDamagePercent`, `DamagePercent`, elite and race bonuses, weather (`WeatherFactor`, `Battle.Weather.cs` 94), at least 1 if anything gets through (GM5-6), barriers,
Spell Rune Trap (`Battle.Traps.cs` 111–131), Frost Glyph (74), Hexbane Coat's reflection (`Battle.Damage.cs` 203), Sorcerer's Prism (`SplitLight` 234), Bloodmoon Chalice (`Drink` 223), Kugelblitz' mark (`Battle.Blows.cs` 466), Monk, Arcane Intake, Reflective Veil (`Battle.ClassHits.cs` 25–51, 71, 106–126), a partner stepping in (`Battle.Guards.cs` 40 `Redirected`, its `guarded` is for a spell too).
Class skills that strike with magic already go this way (`SkillDamage`, `Battle.ClassTriggers.cs` 75).

### 1.4 What is kept for spells and read by nobody

The numbers are summed or lie on a fighter; GM7 has to ask for them.

| What | Where | Meaning |
| --- | --- | --- |
| `BattleEffect.SpellCostPercent(Amount, Element?)` | `BattleEffect.cs` 252 | **positive = cheaper**, negative = dearer (Kugelblitz, Aurora, Mana Storm) |
| `BattleEffect.SpellPowerPercent(Amount, Element?)` | 244 | power up or down for some turns |
| `BattleEffect.SpellsMissPercent(Amount)` | 229 | chance that a spell cast at its bearer misses (Wraithstep Elixir, Mana Storm) |
| `ArtifactSheetTotals`: `SpellCostFlat`, `SpellCostPercent`, `SpellPowerFlat`, `SpellPowerPercent`, `SpellModifiers` | `Actors/SheetContext.cs` 88–101; `ArtifactFold.SpellModifier(totals, kind, element, tier)` 173 | the worn artifacts' |
| `RaceTotals`: `SpellCostPercent` 42, modifiers by element 45, `SpellcastingDisabled` 69 | `Effects/RaceTotals.cs` | the race's; the last is the Undead's |
| `spell-cost-percent`, `spell-power-percent` on staffs, wands, clothing | `Items/ItemRules.cs` 243–287 (`EffectsOf`, `ToCasterEffect`, `SpellEffectText`) | **no function sums a worn weapon's or garment's yet**; limits by element, highest tier, categories (GM3-P54 to P56) are in the records |
| `FreeSpellChance` (Echo Bell), `SpellChainPercent` (Forked), `AbsorbElementSpellChance` (Impshield), `ExtraTargetSpell` (Lament), `SummonEmpowerment` (Staff of the Guild), `AllStatsOnNonbasicSpellDamagePerTier` (Transformer), `SpellAddElement`, `GoldenApexChoice`, `PerRuneDamagePierce` | `Effects/EquipmentEffects.cs`, `Effects/ArtifactEffects.cs` | masterworks and artifacts whose whole point is a cast |
| the races' `SpellDamageManaBurnPercent`, `IncomingSpellMissChance` | `Effects/Effect.cs` 765, 774 | Siren, Harpy |

Reading them all: M, one test each; RULES 13 has the old meaning of each.

### 1.5 The numbers of a spell

`CombatRules.cs` (122 lines) has every formula of the battle but these. `NumbersOf` (`Battle.Values.cs` 140) gives a fighter's numbers without spell power, cost or AP. The old formulas (RULES 2) in short, to be written as functions of a sheet and usable outside a battle too (spell book, tower, Augmentation):

- power = (base + primary attribute × its share + secondary × its share + flat) × (1 + sum of the percentages); Mana = floor((cost − flat) × (1 − sum of the percentages) × the class's factor); AP = the spell's, changed by classes, at least 1.
- Augmentation's ranks come into power, Mana, chance, turns, strength, penetration (AUG 5), so **every number of a spell must be asked of one place** that knows the caster and the ranks: battle, book, picker, tower and circle show the same.
- In battle the attributes are those the battle shows, with its effects (GM5-5): `AttributesOf` (`Battle.Values.cs` 17). No question is left there.

M, with an oracle module for the parts the rework keeps.

### 1.6 Effects that last, and what gives them

Three layers exist; a spell can use the lower two and needs one of its own on top.

| Layer | Where | What it is |
| --- | --- | --- |
| `BattleEffect` | `BattleEffect.cs`, a closed union of 46 kinds | what a fighter bears: attribute, defence, accuracy, crit, damage, taken damage, resistance, healing by percent; stun, regeneration, burn, poison, delayed loss, undying, rising again, timed barrier, duel, guard, mark, trap, status, immunity, ward |
| `TimedEffect` | `TimedEffect.cs` | the effect with a key, name, when it ends (**in whole turns of its bearer**, GM5-16), who gave it, incurable, unpreventable, and an aftermath. Two with the same key: the later replaces the earlier |
| `AppliedEffect` | `Effects/AppliedEffect.cs`, record `effect.applied` | the data form for items and skills: an `Effect`, a recipient, turns. 30 kinds act at once, 37 last (`Kinds` 41–64) [ran]; most of the 30 are the classes'. Given by `Battle.Apply(user, target, applied, source)` (`Battle.Applied.cs` 32) |

What `effect.applied` can't say and most spells need (CONTENT 6): **an amount from the power,** **a chance,** **a condition.** Recipients (17–27) are self, friendly target, target, all allies, all enemies, summons; missing are a random enemy or ally, the most wounded ally, the other enemies, a fallen ally, everybody.
CONTENT 8 proposes parts of its own (`spell.damage`, `spell.status`, `spell.lasting` with an `effect.applied` inside, …) rather than a wider `effect.applied`. That fits the code: `Apply` keeps its form for items and skills, and `spell.lasting` hands over to `Give` (49) with the amount worked out.

**Kinds by state** (CONTENT 6.1; counted there [ran]): 21 there, 48 in part, 47 not. The 47, grouped by what they need:

- *A field or a line at an existing place (18):* damage more (42 spells) or again, resistance lower or ignored, barriers ignored, a cost that grows, ending named statuses (15), statuses made longer, renewed, faster, spread, lost Speed ended, heal more, healing over the full HP, Mana stolen, burnt, given, buffs stolen. S each.
- *A new `BattleEffect` and one place that asks it (17):* a charge on the weapon (16 spells), the next spell (5), damage shared, while a barrier stands, a barrier's burst, ranged attacks miss, a ward against lost Speed, one debuff or one defeat, debuffs wait, untargetable, decoy, draws spells, healed as it is hurt or by drains, Mana for healing, the next great hit does nothing. S to M each.
- *Rules of their own (12):* all that hangs on a summon (it grows: 34 spells; while it stands: 11; it drains), defeat by chance (7), below a share, or the chances doubled, fields that belong to the battle (5), a fallen enemy used up (4), what happens as the target dies, somebody fights for you or strikes their own side (`Mind` must lead another's fighter for a turn), a shadow clone (a summon made from a sheet, not from a file). M to L each.

**Every new `BattleEffect`** costs: the record with its number (never reuse one), a fixture of the saved battle (`T/Battles/BattleStateTests.cs`; delete the layout and fixture and record anew with `STATVENTURE_RECORD_FIXTURES=1` as long as no save holds a battle, COMBAT "Step A11"; after GM4's B3 it is a new version),
words in `P/Screens/Battle/BattleTexts.cs` (`Effect`), a line in `BattleStory`, and for the choosers nothing if it shows in blows, else a line in `Judgement`.
**Every new `Effect`** makes the union `effect` version 5: it stands at 4 with 244 kinds, next number 245 (`Effects/Effect.cs` 31); one new version for the milestone, not one a step.

### 1.7 Statuses' upkeep

There: laying, stacks, Chilled becoming Frozen, tolls at the turn's start, ends, immunity, what a wash removes (`Battle.Statuses.cs`, `Battle.Effects.cs` 14–107), moving one harm to another (`Spread`, `Battle.ClassTriggers.cs` 213), curing by number (`CureUpTo`, `Battle.Applied.cs` 145), taking a buff away (`Dispel`, 93).
**Not there (COMBAT 960–995 says so): what renews, lengthens, hastens, copies or moves an elemental status.** Six spells lengthen, renew, hasten or spread one, and 15 end statuses by name, for which only the reactions have a rule. M together.

### 1.8 Healing, Mana, barriers

`Heal` (`Battle.Health.cs` 20) heals an enemy's side by a fifth (28), raised and lowered by its bearer's effects. `RestoreMana` 85. `TimedBarrier` and `BarrierRaised`. A spell's healing takes `HealingGivenPercent` (`ItemRules.Values.cs` 63). Missing: healing over the full HP that becomes a barrier, and a barrier with an end of its own. S.
Withered does nothing to enemies as none heals; with enemy healers it takes 30 % of a fifth (COMBAT 2401): to be judged at the end.

### 1.9 Weather (GM5 step A7)

- `SetWeather(by, weather, turns, cause)` (`Battle.Weather.cs` 57): for so many **of the setter's own whole turns**; over the place's own weather, which comes back. If the setter falls, the first of their side counts on (GM5-153). `WeatherTurnsLeft` 87. Events `WeatherSet`, `WeatherOver`, their sentences and the header's words exist (GM5-154, 155, 177).
- What a weather does is `WeatherInBattle` (record `battle.weather`), one number each for damage by element, healing, costs, misses, attributes.
- **The 23 kinds with their numbers are only in a test** (`T/Battles/TestWeatherInBattle.cs`). GM4's step B10 shipped the kinds as `world.weather`, without these numbers (`Combat.md`, step A7's seams). So Control Weather can be written and tested now, with the test's kinds, but offers nothing in the game until then.
- Missing: the choice (one spell, 23 answers: a list in the picker as the old game's, and `Cast` needs a parameter for it), whether the called version is stronger than the sky's ("stays GM7's question", COMBAT 454–456; WX4 says one shared set, so the same numbers are the settled reading), its worth to the choosers (1.10).
- **On the map:** the rule is written. `WeatherOverride(Kind, Place, FromMinute, ToMinute)` (`D/World/Weather/WeatherWorld.cs` 26) goes into `WeatherRules.WeatherAt(…, overrides)` (`WeatherRules.cs` 55), before fronts and climates, tested (`T/World/WeatherPlacesTests.cs` 577). Its place in the save is a nullable field of `world.state` (WORLD 671, "a Control Weather's overrides GM7").
  Reach and length: asked in RULES 21, question 5.

### 1.10 How the others choose (GM5 step A10)

`D/Battles/Mind/`. `Mind.Act(battle)` does the best of `Mind.Choices(battle)`. **Every choice is played on copies by the real rules**, both ways of each draw, until a way is less likely than 1 in 64; so a spell needs no description for the choosers: what it does to HP, Mana, barriers and to the next turns' blows is counted by itself.

| Seam | Where | What to do | How hard |
| --- | --- | --- | --- |
| The list of deeds | `Mind.cs` 83 `Candidates`: attacks, items, stances | spells as one more list; `Items`/`UseOf` (108, 127) is the pattern: for each spell each sensible target | S |
| Doing it | `Mind.cs` 53 `Do`: throws for `ChoiceKind.Spell` | a line; a weather choice must fit into `Choice` (its `Name` is one text) | S |
| The order | `Ranking.cs`: spells are in it (finisher, support, "conserve Mana", variety), held to the old game by 401 situations | fill `Situation.Spells` (`SituationOf` 182), `Tactics.Mana`, `TargetHeals` | S |
| Meditate | `ChoiceKind.Meditate`, `Battle.Meditate` | becomes a choice as soon as one knows a spell | S |
| Own Mana | `Judgement.cs` 185: worth nothing (GM5-78) | the old measure for whoever knows a spell: 0.65 + 1.2 × the missing share, a point; Mana potions follow by themselves | S |
| How dangerous another is | `Threat` 82, `Pressure` 105, `Priority` 142: by attacks alone | by its best spell too; whoever heals first | M |
| What isn't seen in blows | `Change`, `MattersToBlows` 311 | spell power, cost, miss chance are worth nothing today, right as long as nobody casts | M |
| A summon | `Try` 164 pairs the fighters before and after (172): **one who is new is worth nothing** | count newcomers of either side. Old: a flat sum by HP and damage | S |
| The weather | the same: only what fighters bear is compared | what it does to the next turns' blows and spells of both sides | M |
| A hero's fighter led by another | `Leads` 31: everybody but heroes and companions | "fights for you", confusion | M |

**Time.** A choice takes 1 to 7 ms with attacks alone, 33 ms at ten a side with items (COMBAT "Step A10"), on the program's own thread, the picture standing still. The old enemies who cast know 8 spells on average, at most 33 (RULES 14). Each spell at up to five targets, each with a miss and one or two chances of a status, multiplies that. The bound is by hand: measure early, with six casters a side.
GM5's cure is at hand: what ends alike goes one way (`WaysOf`). M, a risk.

### 1.11 Events

`BattleEvent.cs`. A spell's results already have events: `HpLost`, `HpRestored`, `ManaLost`, `ManaRestored`, `EffectBegan`, `EffectRefused`, `EffectCured`, `EffectDispelled`, `BarrierRaised`, `ElementsReacted`, `Summoned`, `WentHome`, `RoseAgain`, `MeterPushed`, `LossAwaits`, `WeatherSet`. **Missing:** the cast itself, a miss, a spell drunk by an Impshield, sent on by Forked, free by Echo Bell, muted.
`SkillUsed(Fighter, Target, Skill, ActionPoints)` (239) is the pattern for `SpellCast`; it needs also the element, the kind and the tier (or the spell's id and a look at the record), since stage, sound and log go by them.
**`CauseKind`** (6–25: Item, Effect, Race, Nature, Reaction, Class) **has no Spell.** It is in the saved battle, so its number is for good; the study writes "Item" in its place. S.

A new event without a case in `BattleStory` fails a test (every event has a sentence or a reason, COMBAT "Step C3"); one without a case in `BattleBeats.Of` falls silently into the beat before it.

---

## 2. The class pieces (GM5 step A8) [read]

`D/Classes/`, `D/Battles/Battle.Skills.cs`, `Battle.ClassTriggers.cs`. No class exists in the game (GM8); the machinery is whole and held to the old game by its own modules.

- **`class.skill`** v2: 25 fields of cost, limits, turns; `effects` that stand while it runs, `triggers` for what happens when. **`class.trigger`** v1: `when` is use, hit, critical-hit, after-attack, end, battle-start, kill, enemy-falls, summon-falls, low-hp. **There is no "a spell was cast"**: class drafts use it, and so do spells ("after your next spell"). S here, and a new version of the record.
- **What a trigger gives** (`GiveOfClass`, `Battle.ClassTriggers.cs` 51) is the nearest thing to a spell's parts that exists: magic damage without statuses (75), healing (78), Mana (81, 84), the turn meter (90), dispel (93), an affliction passed on (112), a creature called (127), animals (132). `PowerOf` (141) is base + shares of attributes, the shape of a spell's power (`SkillPower`, `Effects/SkillEffects.cs` 43).
  A cast can use the functions below it (`Push`, `Spread`, `Raise`, `Heal`), not `GiveOfClass` itself: it asks the skill.
- **`Raise`** (246) brings a fallen ally back; a spell that does needs it, and a fallen target to be chosen, which no screen offers.
- **27 old kinds are left for GM7** (COMBAT 1140–1145; the list is also a test's, `T/Classes/OldClasses.cs` 65): additional-summon-count, archive-enemy-spells, attune-last-hit-element, cast-random-spell, combat-start-random-summon-spell, copy-enemy-spell, daylight-spell-cost-percent, daylight-spell-power-percent, guard-spell-interrupt-percent,
  incoming-spell-damage-percent-per-sorcery-points, mute-next-spell-percent, null-next-spell-percent, party-spell-cost-percent, persistent-summon, repeat-spell, single-spell-turn-mana-refund-percent, sorcery-point-on-spell, spell-action-points-flat, spell-action-points-set, spell-add-elements, spell-cost-multiplier, spell-cost-percent, spell-damage-percent, spell-power-percent, storm-alternation-charge, stormburst, summon-spells-treated-as-element.
  They belong to classes that aren't carried over (GP-1). Those the new class drafts still use are needed by GM8 at the latest; the plan wants them here, so that GM8 adds only its own. L together; CONTENT 14 and RULES 12, 13 say which.
- **`Foretellable`** (397) and `ActionRestriction.Spell` already name the spell as an action.
- Old class skills "strengthen spells of an element" also for skills' magic (`T/Battles/OldClassesTests.cs` 302 marks the difference as GM7's).

---

## 3. The battle's screen [read]

`P/Screens/Battle/`. The page draws what the rules say; a new thing is a line at a known place.

### 3.1 The bar and the picker

- **The action bar shows no single spell.** `BattleMarkup.cs` 38: a button "Spells" with "2–3 AP" (wrong with the new spells: 2 to 5), which opens the picker, as in the old game; beside it "Use an Item". The buttons are grey only when it isn't the hero's turn (`BattleScreen.cs` 426).
- **The picker** (`BattleScreen.Windows.cs` 68–110): `OpenPicker(items)`, `FillPicker(battle, user)`; with `items` false it writes `BattleMarkup.NoSpells`, "No spells learned yet." (95). The rows are `BattleMarkup.Item(…)` (212): name, picture, text, AP, a button or the reason why not. **A click on a row always calls `Use(item)`** (37, 105): it needs a branch.
- **The target** is chosen first, by a click on a plate or figure, friend or foe (`BattleScreen.cs` 338 `Target`; none chosen: the first enemy). The picker's head names it. So a spell on an ally works as an item handed to an ally does today. **Only one who stands can be chosen** (341), so a spell that raises a fallen ally needs a way of its own.
- **A foe behind its summon** can't be chosen by the rules already (`IsHidden`, `Battle.Guards.cs` 21; COMBAT 1640 is older); the old words "Protected by summon" want a `Refusal` of their own. S.
- Missing: rows for spells with the expected damage from `OutlookOf`; the list of weathers; an order and filters: a hero may know a hundred spells and more, the old list had none of either. M with TOWERS 5.4's texts.

### 3.2 The log

`BattleStory.cs` (685 lines): one method an event, "You …" and names (GM5-14, GM5-133). There: `Summoned` (277, 625–629: "summon X for N turns with Y"), all effects, reactions, weather. `LineKind.Spell`, a colour of its own, is there (reactions and summons have it). Needed: sentences for the new events, and `Docs/Game/Combat-Log.md` has a row for each. S.
Records have no words for a tooltip: the picker's and book's text comes from the spell's description with its places filled (CONTENT 8). An `effect.applied` can't describe itself; nothing in the port writes a sentence from an effect. M: the places' filling, by the function of 1.5.

### 3.3 The beats: what is shown when

`BattleBeats.cs` cuts the events of one action into beats, `BeatTimes.cs` says when each thing of a beat is seen.

| Place | Today | For a cast |
| --- | --- | --- |
| `BeatKind` (11) | Loose, Turn, Attack, Item, Drink, Skill, Stance, Meditate, Stumble, Flight, Finish | `Cast` |
| `BattleBeats.Of` (100), the switch 130–141 | which event opens a beat | `SpellCast` opens it, all until the next such event belongs to it |
| `BeatTimes.Frames` (57) | the frame of each clip's marker | **`("cast", "cast")` isn't there;** the clip is: 54 frames, 0.9 s, marker at 24 (HERO 4263) |
| `BeatTimes.Of` (87) | `Skill`: begins, shows .4 s later | the same, or `Throw` (115): leaves the hand, flies .16 to .38 s, shows |
| `CueKind` (7) | Begins, Strikes, Flies, Shows, Returns | a spell that strikes several times, or its targets one after another as in the old game (70 ms apart), needs parts like an attack's |
| `BattleBeat.StruckBy` (79), `Aim` (76) | the middle one of those **harmed** | helped ones too, for a heal's look |
| `BattleMove.Cast` (`P/Figures/BattleFigure.cs` 15, 152) | plays the clip on a hero and a mannequin | `StageFigures.Begins` (338) has no case for it: nobody calls it |

S to M. The old times are in TOWERS 8.2.

### 3.4 Effects on the stage

- **They are data.** Record `battle.stage-effect` (`D/Battles/StageEffect.cs`), one file each in `Assets/Data/data/battle/stage-effects/`: parts that are drawings (from 111 drawing files), sparks (the engine's particles), a tint of the figure, a shake of the stage, a hold. A drawing's strokes are coloured in the effect, so **one drawing serves twelve elements.** A drawing may lie on the ground (`Lies`), grow, move, glow, have ink around it. 114 effects and 111 drawings are there [ran].
- **The manner is decided: A, "ink"** (GM5-105): drawn pictures with an ink line, shown one after another. The other manner is gone from the data (in the history at `d786b3ae`). GM7's looks are drawn the same way, by `Tools/Models/stage-drawings/draw.py` (Python with Pillow, no Blender, no GPU).
- **The player** is `StageEffects.cs`: `Cued(beat, cue, stage, skipped)` (121) asks for a list of names, the particular first, and `Play` (359) shows the first that exists. So `cast-fire-offensive-high`, `cast-fire-offensive`, `cast-offensive` works without code, and a mod's new element falls back to the plain one. A name without a file shows nothing. Each first showing is logged (`seen: …`), for the end-to-end run.
- **What flies** is `Way` (393): straight and turned along its way, or thrown in an arc, from hand to body, as large as the place it comes to. "GM7's spells can use it" (GM5-142).
- **Missing:** cases in `Cued` for a cast, a spell's hit, a heal, a barrier, a summon, a weather set; names in `Moments` (30–70). S to M.
- **Limits** (COMBAT D1 to D5): nothing can be drawn *between* two fighters but what flies (GM5-137: a chain of lightning would need a new stage part "to another fighter"); parts hang on the fighter's place, not on a bone, so a glow in the hand is a fixed point; ink is heavy on small shapes; a filled shape has no holes; nothing covers the whole stage (the old Tier 10 looks tinted it).
- **"Speed up"** shows only what lasts (GM5-110); "Slow" stretches all; reduced motion shows each effect's still moment (`StillAt`, `StillFor`).
- **Icons:** a status has its own, others a plain one; stacks aren't shown but in words; at most six over a fighter (`BattleMarkup.cs` 147). Spells bring far more lasting effects at once than items did. S.
- **The amount** (GM7-1): 12 elements × 3 kinds = 36 designs, each with a cast (circle or glow at the caster), a flight where it has one, a hit or an arrival; two or three sizes by tier; one or many targets. From TOWERS 8.3 about 60 to 80 new drawings and 110 to 150 effect files. L. The user sees them on a page first, as GM5's.
- **Waiting for GM7 by name** (COMBAT 1998): the looks of Staff of the Guild, Transformer, Soulbound Barrier, Stormhide Cuirass (the anvil's and cuirass' place in the shops: section 7).

### 3.5 Sounds

- `BattleSounds.Of` (94) maps an event at its moment to a name; `ElementsReacted` → `reaction-<id>` (125) shows how a name is made from data. A cast → `cast-<element>-<kind>`, its result → `impact-<element>-<kind>`, with a variant by tier.
- **`SoundNames.Battle`** (`P/Sounds/SoundNames.cs` 155) is a fixed list, and a test asks for a patch for each name; a mod's reaction brings its own patch by its name, a mod's element should do the same; without one it is silent.
- **A sound is a patch:** a record `audio.effect` in `Assets/Audio/effects/<name>.json`, layers of tones and noise, made here without a recording; 65 are there [ran]. 32 voices at once in all; a moment plays at most 4, softer from 3 on (`AtOnce`, `Full` 30). A spell on five enemies is one moment with the same impact: heard once.
- GM7-3 gives 12 × 3 × 2 = 72 patches, more with a tier variant as a patch of its own; pitch and level as fields of the call would spare them. The user chooses by ear on a page (`Tools/Scripts/play-sounds.sh --candidates`), which nobody has done for so many at once. L.
- **To be heard for the first time:** the twelve reactions (GM5-113, patches there). **Still silent, "until GM7's sounds":** healing, a summon, somebody raised (GM5-119), a barrier. With a spell the impact is their sound; GM5-119 has them "silent until GM7's and GM8's sounds", so a potion's healing may get the plain one too.

### 3.6 Weather on the page

The header's words are done. How rain looks on the stage is GM10's.

---

## 4. Setting: "Combat animations" [read]

`P/Screens/Settings/SettingsScreen.cs` 359: "Turn off spell cinematics, boss transitions and battle UI animations". So the setting that must stop the Tier 10 scenes is there with its words; nothing reads it for them yet. "Speed up" and the pace are `StagePace` (`BeatTimes.cs` 158).

---

## 5. Summoned creatures [read]

### 5.1 What works

`Battle.Summon(summoner, creature, strengthPercent, cause, attributesPercent)` (`D/Battles/Battle.Falls.cs` 85–104). The creature is looked up in `Rules.Creatures`; a `Creature` (9) is an id, a name, an `ActorSheet` (level, race, attributes, gear) and `FighterTraits`.
The new fighter is on the summoner's side, `SummonedBy` set, last in the order with an empty turn meter, HP and Mana full. `strengthPercent` scales maximum HP and gives a lasting damage bonus. The summoner's `SummonBaseStatsPercent` is added. False, and nothing happens, for an unknown creature or in a crowd of 100 (109).
Titanfall, the class kinds `summon-creature` and `call-animals` use it. A summon plays by `Mind`, isn't a hero (`Fighter.IsHero`), brings no loss when it falls, is saved with the battle (`battle.fighter`), goes home after `Traits.StaysTurns` turns (`WentHome`).

`FighterTraits` (`Fighter.cs` 34–78) already holds what creatures need: base armour, natural weapon, the element of its attacks, resistances, HP percent, inert (doesn't act), turns it stays, Mana each turn.

### 5.2 What is missing

| What | Why | How hard |
| --- | --- | --- |
| **The creatures.** `Rules.Creatures` is empty; the game has no kind of record for an enemy or a creature (GM9 brings it) | 34 spells call 31 creatures (CONTENT 7): 28 exist as old enemy files; Mana Golem, Storm Roc and the Greater Fire Spirit are new and have no numbers yet. Only 6 made-up test enemies are in the code (`P/Screens/Battle/TestEnemies.cs`) | M; question 1 |
| Growth: maximum HP + 200 % of [X], each hit + 25 % of [X] (SP29) | `Summon` takes shares, not amounts | S for HP; the hits need a flat bonus on each hit of either kind, which no effect gives. M |
| Augmentation's Vitality, Might, Speed (+10 % a rank) | shares: fit `strengthPercent` only if HP and damage are given apart | S |
| A status on the creature's hits, with chance and turns | a weapon's hit has no status today (GM8's drafts want it too) | M |
| "While it stands" (11 spells), "as it falls" (3), "strikes a second" (2), its own evasion or less damage taken (5), drains, casts, pushes the turn meter, grows fierce below half its HP (1 each) | nothing hangs on a standing summon but `UntargetableWhileOwnSummonAlive`. `SummonFalls` is a class trigger's moment | M to L |
| How many: one of a spell at a time; Raise Dead at most 2, Danse Macabre 4 | a count of the living creatures of that kind on the side, whoever called them (the old rule, RULES 9), and a refusal before paying ("Summon already active") | S |
| Turns it stays, given by the spell | only the creature's traits have it | S, if a draft needs it: none does (they stand for the battle) |
| Its gear | the old game armed a summon with random gear at each cast; `ItemRules.Armed(sheet, random)` (`Items/ItemRules.cs` 101) does it, `Summon` doesn't call it (COMBAT 2509) | S |
| Its spells | 21 of the 34 summons have a creature that knows spells (CONTENT 7): an `ActorSheet` with known spells. An Undead one can't cast (RULES 21, question 4) | with section 6's field |
| Summon spells of summons | allowed, up to 100 fighters | the hundred is no bound for the page: 5.3 |

### 5.3 On the stage

- **Any summon can stand there today,** as a mannequin (GM5-132, decided until GM9): `StageLooks.Of` (`P/Screens/Battle/StageLooks.cs`), as large as its race's (goblin → hobbit, wolf → half-beast, others human). A dragon would be as large as a human: the creature's data has no size. S: a size in the creature.
- **Places** (`BattlePlaces.cs`): up to 8 a side have laid-out places (39–49), more stand in two staggered rows (137–143). Names on the plates lie over each other from 13 a side at 1280 px. A fallen summon's place closes (GM5-83); one that comes later moves its side together (GM5-188).
- **Its coming:** `StageFigures.Seen` (382) → `Appear` .52 s; without a look or a sound: those of GM7-1's "summon" kind.
- **A card** at the page's side ("Summoned ally", `BattleMarkup.cs` 190); one that fell or went home has none.
- **Faces** in the turn list are the mannequins', all alike (GM5-131).

---

## 6. The hero, their save, companions, inventory [read]

| Part | Where | Today | For GM7 | How hard |
| --- | --- | --- | --- | --- |
| The character | `D/Actors/ActorSheet.cs`, record `actor.sheet` v2, 12 fields | no known spells ("spells GM7", 12) | version 3 with the list of known spells, each with its ranks by attribute and what was paid (a reset gives half back, AUG 10); `V2` frozen beside it with an `Upgrade`, as `V1` is | S |
| The save | `D/Saves/SaveGame.cs`, `save.game` v2 (Name, Hero, Look) | upgrades by itself with the sheet; `Corrected` (55) mends what a mod's going leaves | **a spell whose mod is gone stays in the file and is passed over,** as an item is: a field marked `[References]` would refuse the whole file on import (`P/Session/GameSession.cs`, `Import`) | S |
| Correction | the same | – | ranks held to 5, 3 for duration, 10 a spell; a tier above the level stays (it may be taught early) | S |
| Mana | `D/Actors/ActorRules.cs` 115–124 | maximum Mana done, set by hand on the sheet too | nothing | – |
| The sheet's page | `P/Screens/Sheet/SheetMarkup.cs` 195 | the button "Spell book · Known spells & casting", disabled, in the field tools | enable it, a command `open-spellbook` as `open-inventory` is (`SheetScreen.cs` 51, 118) | S |
| The spell book | nothing of its own; **its stylesheet classes are in use by the inventory** (`InventoryMarkup.cs` 60–109: `spellbook-dialog`, `known-spells-panel`, `spell-filter`, `spell-entry`, `spell-detail`) | the look exists | a screen as `InventoryScreen`: list, filters, details, focus kept over a new list (`FocusKept`). References at both scales: `game-spellbook` | M |
| Use outside a battle | `InventoryScreen.Drink` (289), `D/Items/PotionRules.cs` (`WhyNot` 62, `Drink` 107) | the pattern: rules that give a new sheet, a refusal in words, a sound | what may be used is asked (TOWERS 14, question 1) | S to M |
| Dev Mode's list | `P/Screens/Catalogue/CatalogueScreen.cs`, `CatalogueMarkup.cs` 52–73, 166–186 | all items by filter; the rows are already called `available-spell` | the "+" of the spell book; Dev Mode's help already promises "adding spells and items" (FOUNDATION 3821) | S |
| Races | HERO 984–1009, 2830–2840 | an Undead's "can't cast", power and cost by element are summed (1.4) | the sheet doesn't show them | S |
| Companions | GM11 | nowhere | rules take any `ActorSheet` as caster and learner, so nothing waits. `PotionRules` takes a list of `Drinker` and the anvil an `ICompanionGear` (`TownShops.cs` 41): the same seam for whose spells the circle shows | S |

**Saving in the middle of a battle:** the battle has its own form (`D/Battles/State/`, `battle.state` v1), complete, but no save holds it until GM4's B3. What a cast leaves (streaks, "the next spell costs nothing", a summon's cause) must be in `battle.fighter`; while no save holds one, its version 1 may still change.

---

## 7. The towns: tower, Institute, runes, Augmentation [read]

TOWERS 10 lists what GM6 gives and what a design needs. In short, with what this survey adds:

- **The stock is drawn already.** `StockMaker` (`D/Shops/StockMaker.cs` 24, 98) gives a castle city's shelf six casters and twelve spells, 10 % of them early, up to ten levels, Tier 10 then at 3 %; in the old order of draws, held by `T/Shops/OldStockTests.cs` **against the old game's 388 spells.** The spells it draws from come from `ShopGoods.Spells` (51), which `ShopGoods.Of(catalogue)` (57) leaves empty.
  With the new spells the same draws give other names: the old comparison keeps its own list of spells, the game takes the records. S.
- **The cycle:** new goods every 12 hours of the game's clock (GM6-3; `StockRules`), all shelves of a settlement at once, by the hero's level at that moment; the window counts down to them.
- **Paying:** `TradeRules.PriceOf(item, bonuses, factor)` (66) with `InstituteFactor` .85 (52), `Buy` (187) for things of the pack. Learning a spell needs its sister: price from the record, .8 at the Institute, the classes' discounts (GM8) as a parameter, the spell into the sheet and off the shelf. S.
- **`ShopSpell(Id, Tier)`** is all the stock needs. The price comes from the record; the Tower's prices by tier are TOWERS 3.3's.
- **A shelf keeps an unknown spell** (`ShopStocks.Corrected` 49): with spells known it must drop it, as an item. S.
- **`ShopKind`** (`TradeRules.cs` 8) has no Tower and no Institute; `TownButtons.Shown` (28–45) no buttons for them (old keys and texts: TOWERS 2); `ShopRooms.RoomOf` (38) throws for them. S each.
- **The Institute has no state:** it isn't a settlement, `SettlementStock` has no shelf for its clothing, and `Corrected` would take Doctor's Orders and the Stormhide Cuirass from a shelf, since both have a place they are sold at but no offer. M; a new field and version of `shop.settlement`.
- **The anvil is ready for it:** `ForgeAnvil.Institute` in the rules (`D/Forge/ForgeRules.Reforge.cs` 17–110: handles by tier, every ink for every maker) and the panel (`AnvilTab.Kind` 68); the tests open one already. Set `Kind`, empty it on opening. S.
- **Runes.** There: the 24 records with prices, texts, icons, glow by element; what a rune costs, its fitting (a quarter), its removal (three times); rune items in the pack. **Not there, though the forge looks complete** (ARMS GM3-P33 leaves it to GM7): which rune may go beside which (`runeConflict`, `forge-engine.js` 753; the armour's exists but is private, `ForgeRules.Generate.cs` 152), a piece with a rune more and with none (`withRune` 761, `withoutRune` 766), which runes fit a piece, paying, buying and selling runes (`TradeRules.Takes` 112: nobody).
  The tooltip of an empty slot already says "Runes are slotted at a Magic Tower" (`InventoryMarkup.cs` 415). Casters have no slots. M, with an oracle module: the old functions run in Node.
- **The window:** `ShopFrame` with tabs of their own layout. The rune circle and the Augmentation circle are panels like `CauldronPanel` (121 lines). M for the runes, L for Augmentation (nothing of the old game; TOWERS 10.4).
- **Rooms:** pictures painted once from a Blender scene by `Tools/Scripts/make-room.sh`, four hours of the day each (GM6-164). A settlement's four are loaded on arriving (GM6-153): the tower's is a fifth, the Institute's a sixth place. Without a picture the window has its plain background, so the code waits for nothing. `rooms.pak` isn't in the repo yet, for any shop. L (art).
- **A town's state isn't in the save** (GM4's B3): shelves last as long as the character is open. No clock runs (GM4's C1), no place is on the map (D1): in Dev Mode the hero shops in "Nowhere", a made-up castle city (`TownShops.cs` 76), whose tower can be opened and tested now.
- **Two sales with a spell's tome** in the old trades wait for GM7 (TOWNS 675, `T/Shops/OldTradeTests.cs` 147). The old game still makes an item "tome" for each spell, sells none, and takes them out of a loaded pack (`old-game/scripts/app.js` 1440). The ids are unknown items here (`ItemRules.cs` 16) and nobody buys them: nothing to build, only the test's exception to word as final.
- **A saving is seen first on a staff** (GM6-52): built, seen at the Institute's anvil.

---

## 8. GM3's casters [read]

- Staffs, wands and clothing are forged, shown, worn; their models are in packs (`models-casters.pak`, `ItemFigures.Caster`), so a figure can hold one; on the battle's stage every weapon is still the stand-in sword (COMBAT "Limits", D2).
- A caster's effects are `spell-cost-percent` and `spell-power-percent` with limits by element, tier and category (GM3-P54 to P56); `ItemRules.Texts.cs` 270 has their words. ARMS 1937 leaves to GM7 "the weapon and armour spell modifiers when casting": 1.4.
- The attack with a staff or a wand is GM5's.
- Still running: GM3's step 18 (clothing), 19 (glyphs of the runes on pieces, masterworks' models), 20 (live pictures in the screens). GM7 needs none of them; the tower shows what is there.

---

## 9. The twelve Tier 10 scenes [read]

- **The engine has the whole tool** (SCENE; `Engine/Statventure/Scene/`): a record `scene.sequence` (kind "Cutscene", folder `world/cutscenes`), tracks for clips, movement, visibility, materials, palettes, camera, lights, particles, sound, page and events; stages as models (`models/stages/<name>`); `Skippable` and `Blocking` as fields (549, 552: "Leave it off for a short scene that plays beside the battle"); a shorter version for reduced motion (`Reduced`); `SequencePlayer` with `Rate`, `Finish`, `Finished`.
  Decided for vignettes in M10: not blocking, no skip, a scene, off with "Combat animations".
- **Nothing in the game plays a sequence yet.** The one that exists, Ji'ruan's intro, is the engine's proof in its tests. There is no `world.pak`. GM7 is the first: the pack, loading ahead (a stage model must be there when the spell is cast), a view, stopping it when the battle is left or over, or the setting goes off. M, before the first scene.
- **Where it is drawn.** A sequence needs a `SceneView`. The battle's own is the stage's (`StageFigures.Scene` 87); its camera is a side view whose places the plates and effects are measured by, so moving it is out. A second view in a `<surface>` over the stage is how the inventory and the faces do it (`P/Figures/LiveViews.cs` 473–499, `StageFaces.cs` 84). A card or the whole stage, transparent or with its own background: the design's, shown to the user as pictures.
- **When.** The old card covered the page for 1.9 s while the battle went on under it, and showed only in the "classic" view; the stage had looks of its own instead, its numbers coming at .6 to .9 s (TOWERS 7, 8.4). In the port the show is a line of beats, and a beat's effects would be hidden under the scene. Question 2.
- **"Speed up".** GM5-110 ("only what lasts") reads as: no scene when sped up, as for all looks. No decision says it of the scenes by name; the design should state it.
- **Cost.** A second view with a stage model, glow and particles beside the battle's, for 2 s: to be measured on the user's PC and a weak one; here only on the CPU's Vulkan, which draws but says nothing about time.
- **Art.** Twelve small stages in Blender with clips of their own, by a script each, as Ji'ruan's stage; compared with Blender by `make-cutscene-references.sh`'s way. L to XL.
- **Blender is not only on the user's PC any more:** `Tools/Scripts/cloud-setup.sh` 37 installs Blender 5.2.0 as a Python module for every new cloud session (CLOUD-1). The container of this survey was made before: it has none [ran].

---

## 10. A new kind of record [read, counts ran]

**Declaring it.** `[Kind("Spell", "data/spells")] [Record("spell", 1)]` on a class in `D/`; each field `[Field(n)]` with `[Help]`, `[Unit]`, `[Limits]`, `[Choices]`; rules between fields as `[Check]` methods; names of other entries as `[References]`. `GameMods.GameKinds` (`P/Mods/GameMods.cs` 48) finds every such class by itself: mods, the mod check, the editor's forms and its "New entry" follow. `effect.skill-power`, `effect.applied` can be fields as they are.

**Reading it.** `BattleElements` (`D/Battles/BattleElements.cs` 14–60) is the pattern: `Load` for the game's own data (an error stops it), `Read` for the screens (a bad entry keeps out only itself and what names it), order by the field `order`, unknown statuses noticed. S.

**The files.** One a spell, as every kind: `Assets/Data/data/spells/<id>.json`, 556 of them (549 and the 7 unlearnable). Today 1,138 files are there [ran], so half as many again; `data.pak` is 530 KB. They should be written by a script from the drafts' tables, checked against them, and never by hand; CONTENT 9 and its appendix hold the numbers.
After any change of a pack `Tools/Scripts/make-data-pack.sh` runs the whole mod check over it and writes `data/mods/game-results.json` (4.7 MB today).

**What has a list of kinds or folders and must be told:**

| Test or file | What |
| --- | --- |
| `T/Saves/LibraryRecordLayoutTests.cs` 46–69 | the record types; "244 effects", "46 lasting"; a fixture of each version in both forms |
| `T/Looks/LookDataTests.cs` 225–244, `T/Races/RaceDataTests.cs` 200–224 | the folders allowed in `Assets/Data` and `data.pak` |
| `T/Mods/GameCheckResultsTests.cs` | at most a quarter of all entries may ask the data for more: 1,449 of 12,105 today [ran], 549 more fit |
| `T/RandomPlay/DamagedMod.cs` 18 | the folders a broken mod is made of |
| `Tests/Statventure.Tests/Editor/Game/ItemKindTests.cs` 75–109 | the kinds in "New entry" and their number |
| `Tests/Statventure.Tests/Editor/Opening/EntryListTests.cs` 67, 103, 112, 407 | the editor's list of folders; **its picture** (`list-marks`) grows by a row and is taken anew |
| `T/Battles/StageEffectRecordTests.cs` | every look is one a moment can ask for |
| `T/Battles/BattleStatePlayTests.cs` 65 | played battles with every kind of effect |
| `T/Battles/OldClassesTests.cs`, `T/Classes/OldClasses.cs` 65 | the kinds "GM7, spells" leave the list as they are built |
| `T/Shops/OldTradeTests.cs` 147, `TownStateTests.cs` 331 | what they skip "until GM7" |

**In the editor** nothing more is needed: the form of a record comes from its fields. A union of parts (`spell.damage`, …) is shown as items' effects are. 549 rows in one folder: the list has a search. S.

M in all.

---

## 11. The tools and references [read]

| Tool | Today | For GM7 |
| --- | --- | --- |
| The old game beside the port (`Tools/OldGameOracle`) | `shared/battle/` runs the old scripts in Node: `kit.cjs` can make a hero with spells and cast; `faults.cjs` does so | **no module casts.** One `battle-spells` as `battle-skills`: the 7 unchanged spells exactly, casting, refusals, summons, misses; one for the numbers (power, Mana, AP over old spells, races, artifacts); one for the runes; the tower's stock is there. M |
| The others' old choices | `battle-ai-fights.cjs` plays 60 fights without spells; `battle-ai-ranking.cjs` has spells as candidates | fights with casters, if the design wants the old judgement compared once more |
| The balance study (`Tools/BattleStudy`, `battle-study.sh`) | made-up bolts of the approved curve (`Spell.cs`), all weathers, statuses, reactions; half an hour for all | takes the real spells at the milestone's end (GP 349), and judges what waits: Torrential Rain, Electrocute, the four weak reactions (GM5-170 to 172), Withered, Exposed, Cracked, Mana Storm, the 69 fights of 7,744 between casters that didn't end within 600 actions (Meditate) |
| Captures of the old page | `Tests/Statventure.Tests/Reference/battle-capture.js`: states `battle-spells`, `-end`, `-empty`; `game-spellbook`; at both scales. `town-capture.js` for shops | the tower and the Institute: to be added (GP 1896); Electron runs under Xvfb here |
| The program end to end (`Tools/Packaging/end_to_end.py` 1536) | a battle shown, with trap, flask, bow, fall | each step adds its line (GM5-187): **a status, a reaction, a cast, a summon** are GM7's |
| Dev Mode's combat test | six enemies without spells (`TestEnemies.cs`) | one or two casters among them, or the player meets no enemy who casts until GM9. S |
| Fault finding | `Tools/Scripts/mutate.py` | as ever |

---

## 12. What GM5, GM6 and the plan hand over: a checklist [read]

**From COMBAT.**
1. Whatever takes **1 AP** takes nothing from an enemy with weapons (5 AP, two blows of 2): Undertow Spear, Avalanche, Seismic Cathedral, Drowning Depths, Mudslide, Earthquake, Spore Cloud, Stampede (2477). Asked in CONTENT 16, question 1. GM5-193 asks the same of Tripwire and Paralytic Toxin and is open.
2. Whether a helpful spell can fail in a Mana Storm (1026): CONTENT 16, question 8.
3. How strong the called weather is (454): 1.9.
4. A `CauseKind` of its own; statuses that are renewed, moved, copied (981 and before): 1.7, 1.11.
5. The choosers' Mana (GM5-78), threat, healers (1267): 1.10.
6. The reactions' sounds are heard (GM5-113); healing, summon, raising get theirs (GM5-119).
7. Statuses' stacks shown (1639); the words "Protected by summon" (1640).
8. Looks of four masterworks (1998); the end-to-end line (1904).
9. A summon is armed (2509).
10. The study again (333, 2433): section 11.
11. Old checks left for GM7: 660–701, and RULES 20, TOWERS 11.
12. Text: one old spell says "hit chance" where it changes Accuracy; new texts say Accuracy (GM6-64).
13. GM5-192, still open: what of a weather whose setter falls. Built: it goes on.

**From TOWNS.** The window (GM6-P11), stock and prices, both anvils' rules, 12 hours (GM6-3), the staff's saving (GM6-52), two sales with a tome (675), the Institute's own goods (1379), rooms (1272, 1348): section 7.

**From ARMS.** Runes at the tower (1430, 1937); spell modifiers of weapons and clothing when casting (1937).

**From HERO and FOUNDATION.** The sheet's new version (1319), the button (956), Dev Mode's "+" (940), companions taught any spell in Dev Mode (331, 486: GM11), the prompt of the notes (3536).

**From WORLD.** The list of weather overrides (671, 704, 1046); a Magic Tower in the new regions' castle cities (1001), the Institute's button on the island (1332).

**In the code** `GM7` stands in 56 lines of `Game/`, `Tests/` and `Tools/` [ran]. The milestone's end is a good moment to look that none is left.

---

## 13. What can be done now, and what waits

**How the other milestones stand** (`Docs/Engine-Plan.md`, "How to continue"): GM3 goes on (steps 18 to 21); GM4 has its weather rules (A3) and the three new regions' designs (A6), nothing else, GM4-19 to GM4-47 are open; GM5 and GM6 are done but for GM4's part (B3 the save, B10 the weather's kinds, C1 the clock, D1 the map) and some work on the user's PC (two clips, lighter bodies, B2's times); GM6's 14 room scenes are being painted.

### 13.1 Now: without GM4's open steps, without the user's PC, without a GPU

A cloud session has .NET, Vulkan on the CPU (all picture tests pass on it), Electron under Xvfb, Node, Python; a new one Blender. In an order that lets each lean on the one before:

1. **The spell record, its parts, its reader;** the 556 files by script from the drafts, checked number by number. Needs CONTENT 16's answers for the missing numbers.
2. **A spell's numbers** (power, Mana, AP, chances, turns with ranks), over sheet, race, artifacts, weapon, clothing.
3. **Casting:** refusals, payment, misses, targets, events, `CauseKind.Spell`; the seven unchanged spells against the old game.
4. **The kinds of effect,** in groups (1.6), each with its words; the masterworks and artifacts that wait for a cast.
5. **Summons** in the rules, with creatures by question 1; growth, limits, extras.
6. **The others' choices,** and their time.
7. **The hero's part:** sheet version 3, the save's upgrade, ranks, correction.
8. **The battle's page:** picker, log, the beat "Cast", outlook. After 3.
9. **The spell book,** Dev Mode's list, use outside a battle.
10. **The runes' rules;** then the Tower's and the Institute's windows in Dev Mode's made-up city, the rune circle, the Institute's anvil and goods. Only 1 is needed for the spells' tab.
11. **Augmentation,** rules after 2, the menu after 10. The 12 circles are drawings, no 3D.
12. **Looks:** stage drawings by script and their effect files; a page of films for the user (films are made on the CPU, as GM5's).
13. **Sounds:** the patches and the page to listen to.
14. **Tier 10:** the player in the game (view, pack, setting) with one made-up scene; then the scenes in a session that has Blender. Drawn on the CPU for the comparison and for the user's look.
15. **The rooms** of the tower and the Institute, in a session with Blender, the user seeing every picture.
16. **The 27 class kinds** that the new classes use, and "a spell was cast" as a moment.
17. **Control Weather in battle,** with the kinds from the test file, and its rule on the map: both without data of their own.
18. **The balance study** with the real spells, for heroes and made-up enemies; the end-to-end lines.

Once 1 is settled, 2, 7, the rules of 10, 12, 13 and 15 touch different files and can run beside each other. 3, 4, 5, 16 and 6 all change `D/Battles/`: one after another, or the files divided with care.

### 13.2 What waits, and for what

| What | Waits for |
| --- | --- |
| Control Weather offers the 23 kinds in the game | their records are there since GM4's **B10**; their numbers in battle: nobody's step yet |
| Control Weather on the map, its end, its place in the save | GM4 **B3** (`world.state`), **B10**, **C1** (the clock), **D1** (the map to cast it on) |
| A battle left in the middle of its spells, kept in the save | GM4 **B3** |
| The Tower's shelves kept in the save, new goods by the clock | GM4 **B3**, **C1** |
| The Tower's button in a castle city, the Institute on its island, towers in the new regions' castle cities | GM4 **D1**, its regions (B1 and after) |
| Spells known by enemies, their ranks (SP16), who drops what; enemies who can't be told from a mannequin | **GM9** |
| The summons' true models, sizes, faces; Mana Golem's and Storm Roc's numbers approved | **GM9** (until then mannequins, GM5-132) |
| Class spells' choice, skills that change spells, the Spellweaver's weaving, rituals | **GM8** |
| Companions who learn and cast; their column in the menus | **GM11** |
| Rain on the stage; the regions' stages under the looks | **GM10** |
| Augmentation at the Storm Reliquary; a quarter off everything there | **GM13** |
| Rune glyphs glowing on a piece | GM3 step 19 |
| The true weapon in a caster's hand on the stage | the stand-in sword's end (COMBAT D2, "Limits") |
| Times: twelve scenes beside the battle, many sparks | **the user's PC**, a weak machine |
| Which look, which sound, which picture | **the user's eye and ear**; nothing goes into the packs before |
| How strong spells are beside enemies' real numbers | GM9, GM17 |

As GM5 and GM6 did, GM7 can be finished "but for GM4's part": nothing of 13.1 is in vain if GM4 comes later.

---

## 14. Contradictions and faults found

1. **GP 1911–1919, 3052–3054 and 3088 still list GM7-1 to GM7-3 as open.** All three are answered (2026-12-25, as recommended). To be entered with their date.
2. **The bar's words "Spells 2–3 AP"** (`BattleMarkup.cs` 38, the old game's) are wrong with the drafts: 485 spells cost 3 AP, 48 cost 2, 11 cost 4 and 5 cost 5 (CONTENT 4).
3. **GP 1916 calls short scenes "faithful in timing"** to the twelve old ones: a player of the old game with its default setting has never seen them (TOWERS 7.1). What was seen are the stage's own looks (TOWERS 8.4).
4. **GP 1889 speaks of "particle records"** for the spells' looks: since GM5-105 looks are drawn pictures with ink, sparks only a part of them.
5. **GP 1888 speaks of "the nine old summon creatures"** and two new ones as stand-ins. CONTENT 7 counts 31 creatures, 28 of them old enemies.
6. **GP 1881 wants a save version of this milestone** for the map's Control Weather; WORLD 671 has it as a nullable field of `world.state`, which isn't built. The same thing once B3 is there.
7. **The plan says GM7 gives weapons' runes their fitting; ARMS reads as if the forge were complete.** The conflict rule between runes, and a piece with one more or none, aren't ported (section 7).
8. **COMBAT 540 puts Limitless in GM16,** ARMS and HERO 1319 in GM15. COMBAT 1999 leaves Impshield to GM9 though it drinks spells: GM7's.
9. **WX4 gives Control Weather "15 turns" and doesn't say whose.** GM5-16 and GM5-153 settle it: the caster's own whole turns, counted on by their side if they fall.
10. **COMBAT 1640 says a foe behind its summon "isn't in the rules yet".** Step A8 brought it: `IsHidden` (`Battle.Guards.cs` 21), for whoever has the class kind `untargetable-while-own-summon-alive`; `OpponentsOf` leaves them out. The page says "Choose an enemy" for it, not "Protected by summon". RULES 9 repeats the old note.
11. **An attack of a summon can't be told what it adds:** SP29's "+ 25 % of [X] a hit" has no kind of effect, though COMBAT counts summons as done but for the creatures.
12. **`BattleStudy` and the tests name a spell's cause "Item"** for want of a kind; the log would say "with Spell".
13. **Nothing tells a designer that a new event is missing in `BattleBeats`:** it joins the beat before it and is shown at that beat's moment. The story has a test for it, the beats have none.

---

## 15. Questions for the user

Only what no draft, decision or old behaviour settles, and what the other three surveys don't ask already. The recommended answer first.

1. **What the summoned creatures are until GM9.** 34 spells call 31 creatures; the game has no creature's data, and GM9 redesigns the enemies. (a) The spells' creatures come now with their old numbers, level, HP, attacks and spells, in a small kind of data that GM9 takes over and changes; Mana Golem and Storm Roc get numbers made
   like their neighbours', shown to you before; all look like mannequins, as decided. (b) The summon spells are learnable only from GM9 on. (c) One plain creature for each level stands for all.
2. **A Tier 10 scene and the blow it belongs to.** The scene lies over the battle for 2 s and holds nothing up. (a) The hit comes at the scene's own strike, about 1.2 s in, and the numbers show as it fades; the battle goes on after that. (b) As the old card: the battle goes on underneath at once, the numbers may be gone before the scene is.
   (c) The scene plays small, in a frame at the top, and the battle's stage stays in sight.
3. **Many known spells in the battle's list.** A hero can know a hundred; the old list had them as they were learned. (a) What can be cast now stands first, then by element and tier, with the spell book's filters and its search above. (b) The spell book's order and filters. (c) As learned, without filters.
