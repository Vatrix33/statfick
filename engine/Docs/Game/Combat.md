# The battle: its rules and its stage (GM5)

The game's fifth milestone (`Docs/Game-Plan.md`, GM5): turn-based battles between the party and its enemies, with the old
game's rules, the new element statuses and reactions (port task 12), the weather's part in a battle (port task 15), the
animated 3D stage, the classic cards, the rewards and the defeat.

Written on 2026-12-23 (docs only) from two surveys made that day: `Survey/combat-rules-a.md` and
`Survey/combat-rules-b.md`, the old battle rule by rule. This document decides; those describe. Paths are relative to
`engine/` unless they start with `old-game/`. A bare number is a line of `old-game/scripts/combat.js` at `63aeeeda`.

**What is certain and what isn't.** "Run" means seen happening in the old game's own code, in Node
(`Tools/OldGameOracle/shared/battle/`). "Read" means read in the code only. An *estimate* is arithmetic. A **draft**
isn't decided.

## Decisions

### The go (the user, 2026-12-23)

"Do A3, then we can start with GM5." GM5 starts beside GM3's and GM4's open work and in a cloud session, so its first
steps are the ones that need neither the PC's GPU, nor Blender, nor GM4's unfinished steps ("Steps", wave A).

### The user's decisions

None yet for GM5 itself: "Open questions".

### Earlier decisions that bind GM5

- **GP-1:** old classes and spells aren't ported; new ones come from the drafts (GM7, GM8). **GP-11:** the look of
  `Docs/Game/Style.md`. **GM1-5:** the random state is never saved.
- **SP14, SP16, SP20, SP30, SP32, SP46, SP60, SP61** (`Docs/Port-Tasks/12_Spell_Rework/Element-Statuses.md`): the
  twelve statuses, the twelve reactions and the 28 borrowed ones with their numbers; both ways; each spell its own chance
  and duration; spells never crit; bosses can't be killed outright by instant death.
- **WX2, WX4, WX12, WX15, WX16, WX17** (`Docs/Port-Tasks/15_Weather/weather-list.md`): a battle in the open takes the
  weather where it starts; every event's effects act on every fighter; the list's effects are examples, the real ones are
  designed here, asked and approved; Stormwake Hills always rains; indoors and underground there is none unless the place
  gives its own; bosses that touch the weather are GM13's and GM14's.
- **GM4-12:** mods can add kinds of weather or change one, so a kind's battle effects are data.
- **From GM2's clips:** `evade` has no movement of its own; the battle moves the figure back 0.85 m between the markers
  `leap` and `land` and brings it back; the five `hold-*` loops lie over the arms of whatever else plays (GM2-P21).

### The manager's decisions (GM5-P1–GM5-P16, 2026-12-23)

Internal: no player sees them, or an earlier decision already fixes what is seen.

- **GM5-P1 The rules are a library.** All of the battle's rules live in `Statventure.Game.Data/Battle/`, without a clock,
  a screen or a sound. The program draws what they report. The old `refresh()` did both at once, which is why the old
  checks needed a second copy of `combat.js`.
- **GM5-P2 The rules report events.** An action returns the list of what happened, in order (a blow, a miss, HP and Mana
  changed, a status set or ended, a reaction, a fall, a turn). The stage, the cards, the log and the sounds read that
  list. No text decides anything (the old game read log prefixes back).
- **GM5-P3 One generator for the rules, another for the show.** The old stage and effects drew from the same
  `Math.random` as the blows. The rules' draws come in a fixed order, so a scripted test can feed them.
- **GM5-P4 The draw order is the old one** (`combat-rules-a.md` 4.10 and 7.4) wherever a rule stays, with every roll
  drawn even at 0 or 100 %. That is what lets the port be compared draw by draw. Where a mended rule moves a draw, the
  comparison says so.
- **GM5-P5 A blow is computed, then rolled.** One function gives a blow's chances and amounts without drawing anything.
  A real blow rolls on them; the AI's forecast and the numbers shown before an attack take the expected value. The old
  game kept two copies by hand, and they had drifted apart in about a dozen places (fault 24).
- **GM5-P6 A preview works on a copy.** Nothing the AI or a tooltip asks can change the battle or draw. A test compares
  the whole state before and after every preview.
- **GM5-P7 Every function takes its fighter.** The old code swapped the page's globals (`withActor`), and some places read
  the wrong one. `IBattleSheet` is filled per fighter.
- **GM5-P8 Doubles, and the old expressions.** Percentages are `value * (1 + percent / 100)`, rounded up for a bonus and
  down for a loss after each step, as today: 50 + 10 % is 56, because the product is 55.00000000000001. GM2's sheet
  already does so, and the same Strength must show in both places.
- **GM5-P9 The weather belongs to the battle,** not to each fighter's effects: its kind, and who set it until when. Every
  rule reads it there. So a summon that arrives later has it too, as WX4 says (fault 14), and nothing is left behind when
  it ends.
- **GM5-P10 The weather's factor stands alone:** a spell's damage × (1 + the weather's percent / 100), after all other
  bonuses, so "+10 %" on the screen is 10 % of the blow.
- **GM5-P11 Records, not tables in code,** for what a mod may want to change: `battle.status`, `battle.reaction`, and the
  battle's part of `world.weather-kind`. What each kind of effect does stays code.
- **GM5-P12 The interpreter knows every effect the old battle reads,** as the plan says, also those only the old classes
  carried: the new classes' drafts use them. Of the old data's effects 126 kinds are records today; the consumables and
  spells need about 40 more and the classes about 116 (counted by script from the data and `combat.js`).
- **GM5-P13 Where a list order decided, one order is written down.** The AI breaks ties by score, then kind, then the
  name in ordinal order (the old `localeCompare` depends on the language). The Golden Apex picks three elements without
  repeats, three draws (its old shuffle took 24 to 27, depending on the browser).
- **GM5-P14 A battle is a part of the save** (`battle` in `save.game`), one step, after GM4's B3, which makes version 3.
- **GM5-P15 Stand-ins until their milestone:** a plain stage (GM10 brings the regions'), enemies built from the humanoid
  bodies without classes (GM9), one made-up test spell per element (GM7), flasks and traps as plain shapes (GM6).
- **GM5-P16 The old code runs beside the port's tests.** `Tools/OldGameOracle/shared/battle/` loads the old scripts
  unchanged in Node, about a second a start. The oracle's battle modules use it, so a cloud session can make and check
  them. Only screens, waits and real saves still need the headless client.

### Told, not asked

- The rules text in the game says "Spells always hit". They don't have to (Mana Storm, cloaks and the like). The sentence
  is corrected.
- A battle opened again keeps its extra AP and its unclaimed rewards (faults 17 and 21), if GM5-2 keeps battles at all.

## Open questions

**The plan's four** (`Docs/Game-Plan.md`, GM5):

| | Question | Recommended, then the others |
| --- | --- | --- |
| GM5-1 | The battle's views | **Both**, the 3D stage by default and the classic cards; or the 3D stage only |
| GM5-2 | A battle when the game is saved or closed | **Saved and resumed**; or not kept |
| GM5-3 | How statuses and reactions show | **On the figure, as icons, each reaction its own burst with a sound**, shown as renders first; or icons and log lines only |
| GM5-4 | The battle's sounds | **The full set** (hits by weapon family, misses, criticals, Guard, Evade, deaths, potions, traps, steps, the turn banner); or hits, criticals and deaths |

**The detail round.** The old battle's faults, grouped by what a player would notice, and the weather's effects. "Faults
of the old game" has each one's number.

| | Question | Recommended, then the others |
| --- | --- | --- |
| GM5-5 | **Does a battle bonus to Strength reach a held weapon?** Today a potion's does, but an ally's, an aura's or the Lamia's doesn't, though the sheet shows it (fault 2) | **Yes, every bonus**: the number on the sheet is the number that strikes; allies' bonuses and auras get stronger than in the old game. Or as today |
| GM5-6 | **Effects that do less than their text says** (faults 1, 8, 9, 10, 13, 25 to 29) | **All made true to their text**; or as today; or one by one |
| GM5-7 | **Death** (faults 3, 5, 6, 7, 15, 20) | **One rule for every death**: burns, poison and instant death count as kills, the dead do nothing and get nothing, and nobody rises by a leftover effect; what is meant to save a life still does. Or as today |
| GM5-8 | **Stuns and barriers** (faults 4, 11, 12, 19, 30) | **The longer stun and the bigger barrier stay**; or the newest always wins, as today |
| GM5-9 | **Splash damage** counts the attacker's bonuses twice (fault 31): at +50 % Kugelblitz's blow goes from 119 to 178, its splash from 17 to 40 | **Once**: a splash is its share of the blow. Or as today |
| GM5-10 | **Actions that do nothing** (Meditate at full Mana, Guard while guarding, a potion at full HP; fault 16) | **Greyed out, with the reason**; or allowed and paid for, as today |
| GM5-11 | **Changing equipment during a battle** costs nothing today, at any time (fault 32) | **Free on your own turn only**; or free at any time, as today; or 1 AP a piece; or not at all |
| GM5-12 | **The enemies' judgement** has blind spots (faults 22 to 24): they ignore changes to Mind and Vitality, stun the immune, and misjudge some blows | **Mended**: they decide with the real numbers, so some fights get harder. Or as today |
| GM5-13 | **The weather in battle**: the table below | **The table as drafted**; or half as strong; or the table plus one special rule for each strong kind |
| GM5-14 | **The log's English** ("You attacks", "for 1 turns") | **Correct sentences**; or word for word as today |

**What GM5-7's one rule means.** Whoever reaches 0 HP by anything, a blow, a burn, a poison, a delayed loss or an instant
death, first gets what is meant to save them (the Undead's save, a Phoenix, a phase of a boss), and else falls once: one line,
one kill credited to whoever caused it, then nothing more happens to them or through them. Instant death goes past barriers
and the saves against damage, as today.

### The weather in battle (draft, GM5-13)

Every number acts on every fighter, friend and enemy alike. "Fire +10" means Fire spells do 10 % more damage. "Ranged
−10" means ranged attacks have 10 % less Accuracy. Weather that is common somewhere is mild: it always rains in
Stormwake, and the Rift always lies in Abyssal Gloom. The rare kinds are the strong ones. Every kind keeps the direction of
the approved list.

| Weather | Stronger | Weaker | Else |
| --- | --- | --- | --- |
| Clear, Overcast | | | nothing |
| Light Rain | Water +5 | Fire −5 | |
| Heavy Rain | Water +10 | Fire −10 | |
| Torrential Rain | Water +20 | Fire −20 | |
| Thunderstorm | Lightning +20, Water +10 | | ranged −15 |
| Fog | Dark +10 | | ranged −20 |
| Gale | Wind +15 | | ranged −20 |
| Snowfall | Ice +10 | Fire −5 | |
| Blizzard | Ice +25 | Fire −15 | Speed and Dexterity −10 % |
| Drought | Fire +15, Earth +10 | Ice −15, Water −15 | |
| Sandstorm | Earth +15, Wind +10 | | all weapons −15 |
| Hail | Ice +10, Earth +10 | | ranged −10 |
| Frost | Ice +10 | Water −10 | |
| Ashfall | Fire +10, Earth +5 | Water −5, Nature −10 | |
| Heavy Ash | Fire +20, Earth +15 | Water −15, Nature −20 | |
| Abyssal Gloom | Dark, Death, Blood +10 | Holy −10 | |
| Spore Bloom | Nature +15 | | healing +15 % |
| Marsh Miasma | Death +15, Nature +10 | | healing −15 % |
| Mana Storm | every spell +20 | | spells cost 20 % less, 10 % of them miss |
| Aurora | Holy +15, Ice +10 | | spells cost 10 % less |
| Blood Moon | Blood +20, Dark +15 | Holy −15 | |
| Starfall | every spell +10 | | |

Against the old Control Weather these are far milder. Its Torrential Rain took 80 % off Fire damage and 70 % off
ranged hits, which was fair for a spell someone paid for but not for the sky over a whole region. How strong the cast
version is stays GM7's question.

The special rules of the third choice, one each: Torrential Rain ends Burning a turn sooner; Thunderstorm makes Shocked
10 points likelier; Fog makes running away 15 points likelier; Blizzard and Frost make Chilled last a turn longer; Heavy
Ash gives ranged −10.

## What exists (checked against the code, 2026-12-23)

### The old battle

`Survey/combat-rules-a.md` and `combat-rules-b.md` have it in full. The bosses' mechanics (2957–3916) are in neither.

### Faults of the old game

"Run": `node Tools/OldGameOracle/shared/battle/faults.cjs` shows it happening, under this number (29 of the 32). A and B
are the surveys' own numbers. The last column is the question that decides it.

| | What happens | A, B | Seen | Decides |
| --- | --- | --- | --- | --- |
| 1 | A side's shield (Sanctuary, Relic Shelter, Aegis, Pontifical Decree) lowers no damage: 90 HP lost with and without | F29 | run | GM5-6 |
| 2 | A held or natural weapon ignores bonuses from allies, auras, the Soldier's rise and the Lamia's envy: Strength 52 → 60, sword 118 → 118 | F1 | run | GM5-5 |
| 3 | Someone killed by poison at their turn's start stands up again through a heal over time | F3, B31 | run | GM5-7 |
| 4 | A new one-turn stun ends a three-turn one early | F8 | run | GM5-8 |
| 5 | A burn's or delayed loss's kill gives no credit, no "falls" and no undead save | F7 | run | GM5-7 |
| 6 | An instant death gives no credit and no "falls", and says "defeats" even when a boss's phase saves it | B7 | run | GM5-7 |
| 7 | An attacker felled by thorns strikes on with the off hand | F18 | run | GM5-7 |
| 8 | Immunity to debuffs refuses better healing: Bloodroot Tonic is drunk for nothing | F16, B1 | run | GM5-6 |
| 9 | Panacea, which "removes every negative effect", leaves weaker blows and spells: there are two lists of what a debuff is | F15, B2 | run | GM5-6 |
| 10 | A healing penalty or bonus touches heals only, not regeneration, drains or artifacts | F19, B4 | run | GM5-6 |
| 11 | A small overheal shrinks a bigger barrier: 100 → 19 | B5 | run | GM5-8 |
| 12 | A Bulwark Potion's end takes other barriers with it | F24 | run | GM5-8 |
| 13 | "At least 1 damage" can be 0 | F13 | run | GM5-6 |
| 14 | A summon that arrives later has none of the weather | B19 | run | GM5-P9 |
| 15 | A spell's later effects land on someone it has just killed | B29 | run | GM5-7 |
| 16 | Meditate at full Mana and a second Guard are paid for | B18 | run | GM5-10 |
| 17 | Loading a battle takes the Hourglass's extra AP | F10, B39 | run | told |
| 18 | A refused attack has already rolled who draws it, and says so in the log | F9, B11 | run | below |
| 19 | With everybody stunned nobody gets the turn, and the log blames Speed | F11 | run | GM5-8 |
| 20 | The dead are struck again: "falls" twice, and an Undead rolls its save anew | F4 | run | GM5-7 |
| 21 | Rewards left open when the game closes lose their potions and key items | B21 | read | told |
| 22 | The AI counts changes to Mind and Vitality as nothing | B33 | run | GM5-12 |
| 23 | The AI stuns those who can't be stunned, and values many effects at nothing | B12, B13 | read | GM5-12 |
| 24 | The AI's forecast leaves out a dozen things the real blow counts, and plans others' turns with the wrong AP | B14, B15 | read | GM5-12, GM5-P5 |
| 25 | Kugelblitz's dearer spells end before the marked enemy's next turn | F2 | run | GM5-6 |
| 26 | Vampiric armor heals an Undead, whom nothing else heals | F5 | run | GM5-6 |
| 27 | Potions and heal spells go around the Connected Balancer | B3 | run | GM5-6 |
| 28 | Peace and Balance ("their Speed can't be lowered") doesn't stop the Demon Lord's aura: Speed 49 → 44 | F34 | run | GM5-6 |
| 29 | The picker greys out spells by the wrong Mana cost: 10 Mana checked where the cast takes 5 | B10 | run | GM5-6 |
| 30 | A skill's own stun lasts a turn longer than it says (the Joker's 3 turns cost 4) | F17 | run | GM5-8 |
| 31 | A splash counts the attacker's bonuses twice: Kugelblitz at +50 % strikes 119 → 178, its splash 17 → 40 | F12 | run | GM5-9 |
| 32 | Equipment can be changed on the sheet at any time in a battle, also on an enemy's turn | B34 | run | GM5-11 |

18 is mended either way: a refused action does nothing at all. The surveys list more that stay as they are, because no
player would call them wrong or they belong to a later milestone: the hero earns EXP at 0 HP, a defeat beats a
simultaneous victory, an artifact's order against the Lich's Mana (F20, F21), unarmed blows without the weapons' artifacts
(F26). A step that meets one of those keeps the old rule and has a test that says so.

### The port and the engine

- **The sheet's side is there:** 126 kinds of effects as records, `SheetContext` with the seam `IBattleSheet` (empty
  outside a battle), `GameRandom` and the tests' `ScriptedRandom`, the forge, masterworks and artifacts, natural weapons.
- **The figures are there:** the bodies, 34 clips with their markers (`hit`, `shoot`, `cast`, `leap`, `land`, `fall` …),
  weapons, shields and heavy armour on the figure, spring bones.
- **The weather's rules are there** since GM4's A3; which weather lies over a place needs GM4's B10.
- **`IGameRandom` lives in the program,** `Statventure.Game/Random`; the rules' library can't see it. The forge takes a
  `Func<double>`, and the battle does the same.

### What the engine lacks for the battle

1. A clip laid over another through a bone mask (GM2-P21).
2. Skinning once per mesh instead of once per part.
3. Many figures in the sun's shadow maps: sixteen take 1.99 ms without a stage and 5.60 ms with one.
4. A measurement on a real card of 2016's class. It needs such a card; none is at hand so far.

### Where the plan was wrong or has moved

- The effects are 126 kinds by now, not 96.
- "The rest of the rules through the test client": Node is enough (GM5-P16).
- `critical-browser.js` in the old checks tests rules the old game itself has replaced. It is no reference.

## The boundary

| | GM5 | Later |
| --- | --- | --- |
| Rules | everything in the surveys but the right column | casting, summons and spell costs GM7; skills and class state GM8; enemies' files and tables GM9; encounters GM10; companions GM11; bosses GM13 and GM14; Limitless GM16 |
| Effects | the interpreter for every old kind; the statuses and reactions | kinds the drafts mark "(new)" GM7 and GM8 |
| Items | what a potion, poison or trap does in a battle | the items, their records and shops GM6 |
| Weather | the natural weather's effects | Control Weather GM7; how rain and snow look on the stage GM10 |
| Stage | formations, figures, camera, effects; a plain ground | the regions' stages GM10 |
| Way in | Dev Mode's combat test | travel's encounters GM10, guild GM11 |
| Way out | rewards, defeat to the nearest settlement (needs GM4's B1 and C1) | |

## How the parts fit together

**`Statventure.Game.Data/Battle/`, the rules:**

- `CombatRules`: the pure formulas (hit, crit and its momentum, damage, traps, runes, Meditate, escape).
- `Battle` and `Fighter`: the state. A fighter has its sheet, its side, its place in the turn order, what is on it, and its
  counters; the battle has its fighters, whose turn it is, the AP, the weather, the log's events.
- `FighterValues`: attributes, Armor, Evasion, resistances, AP of one fighter in one battle, and its `IBattleSheet`.
- `TurnOrder`: the meter, the next turn, the forecast of the next ten.
- `TurnStart` and `TimedEffects`: what happens at a turn's start and in which order; durations.
- `Blows`: the chances and amounts (computed), then the roll, then the order in which a loss of HP is dealt with.
- `Falls` and `Rewards`: one place where a fighter dies (GM5-7), then EXP, silver and loot.
- `Effects/`: one small class for each family of effect kinds; items, poisons, traps, stances, Meditate, Run.
- `Statuses` and `Reactions`: read from their records.
- `Weather`: what the battle's weather changes, read from the kind's record.
- `Mind/`: the AI: what it may know, its candidates, their scores, its memory.
- `BattleSave`: the battle as a versioned record.

**An action** is asked for by name (`Attack(target)`, `Use(item, target)`, `Guard()` …). The rules first say whether it may
happen and, if not, why, in a value the screen turns into a sentence. Only then is anything rolled or paid. The answer is
the list of events.

**`Statventure.Game/Screens/Battle/`, the show:** the screen's document with its controls; the stage, which plays the events
as beats one after another at the chosen pace and says when it is idle; the cards; the log. The rules are always ahead of
the show: a beat never changes the battle, so skipping, speeding up or closing at any moment is safe.

## How it is checked

- **The formulas and the AI's ranking:** tables from the old modules in Node.
- **Values:** random heroes with races, artifacts, armour, effects and stances: the same attributes, Armor and Evasion as
  the old game.
- **Blows, turns, items, rewards:** whole scenes with scripted draws, the same list fed to both games; compared are what
  happened, every fighter's state **and the number of draws**.
- **Mended rules:** a scene where the old game shows the fault (`faults.cjs`), the port's answer beside it, and the old
  answer named in the test. So nobody takes the difference for a mistake later.
- **Statuses, reactions, weather:** new, so by tests of each written rule, both ways (hero on enemy, enemy on hero).
- **Previews:** the state before and after is equal and no draw is used, for every kind of action.
- **The AI's cost:** the old suite's 530 cases, each under a second there; measured without a bound here.
- **The save:** a battle saved at every point of a scene and opened again plays on to the same end with the same draws.
- **The screen:** against Chromium captures of the old battle in both views, the 3D part masked.
- **The figures and effects:** scenes against Blender; what moves in the effects isn't checked against Blender.
- **By the user:** the looks and sounds listed below, and how a fight feels.

## Steps

Sizes for one worker: **S** under a day, **M** two to three days, **L** more. "Cloud" marks what a cloud session can do in full
but for the GPU run.

### Wave A: the rules (waits for nothing but the questions named)

| Step | What | Size | Needs | Cloud |
| --- | --- | --- | --- | --- |
| A1 | The oracle's battle modules: formulas, values, turns, blows, effects and items, rewards, the AI, with scripted draws; every function of the old battle checks read and given to a step | M | | yes |
| A2 | `CombatRules`; `Battle`, `Fighter`, `FighterValues` | M | A1, GM5-5 | yes |
| A3 | The turn: meter, forecast, turn start, durations, stuns | M | A2, GM5-7, GM5-8 | yes |
| A4 | Blows: strike, damage, what saves a life, falls; artifacts' and masterworks' battle side | L | A3, GM5-6, GM5-7, GM5-9 | yes |
| A5 | Effects and items: potions, poisons, traps, ingredients, stances, Meditate, Run | L | A4, GM5-6, GM5-8, GM5-10 | yes |
| A6 | The twelve statuses and twelve reactions, as records | M | A5 | yes |
| A7 | The weather in battle, as records | S | A5, GM5-13; the kinds' file is GM4's B10, whichever comes first makes it | yes |
| A8 | The classes' old effect kinds (about 116) | L | A5 | yes |
| A9 | Rewards, defeat, escape | M | A4 | yes |
| A10 | The AI | L | A5, A6, GM5-12 | yes |
| A11 | The battle in the save | M | A5, GM5-2, GM4's B3 | yes |

### Wave B: the engine

| Step | What | Size | Needs | Cloud |
| --- | --- | --- | --- | --- |
| B1 | Bone masks; the battle's state machine; `evade`'s leap | M | | yes |
| B2 | Skinning once per mesh; figures in the shadow maps | M | | in part: its times need the PC |
| B3 | The bodies' "battle" detail level (GM2-P20) | M | | no: Blender on the PC |

### Wave C: the screen

| Step | What | Size | Needs | Cloud |
| --- | --- | --- | --- | --- |
| C1 | Captures of the old battle in both views | S | GM5-1 | yes |
| C2 | The screen, its controls and pickers, the reaction prompt, the rewards; Dev Mode's combat test | L | A9, C1, GM5-10, GM5-14 | yes |
| C3 | The classic cards and the log | M | C2, GM5-1 | yes |
| C4 | The stage: formations, camera, beats, floating numbers, turn list, banners | L | B1, C2 | yes |
| C5 | The battle's settings: pace, speed, animations, view | S | C3, C4 | yes |

### Wave D: looks and sounds (each a sample first, approved, then the rest)

| Step | What | Size | Needs | Cloud |
| --- | --- | --- | --- | --- |
| D1 | Samples: one blow, one status, one reaction, on the plain stage | M | C4, GM5-3 | stills yes; the user judges |
| D2 | Hits, criticals, misses, arrows and flasks, Guard, Evade, Meditate, fleeing, traps, 22 masterworks | L | D1 | yes |
| D3 | The twelve statuses on the figures and their icons | L | D1 | yes |
| D4 | The twelve reactions | L | D1 | yes |
| D5 | The sounds | L | GM5-4 | made here, approved by ear on a real device |

### Wave E: the end

E1 the weather's and the statuses' numbers played through in many simulated fights; E2 the costs, on the PC and a weak
card; E3 the end-to-end run with a battle in it; E4 the close.

**At once after the answers:** A1, B1. **The longest chain:** A1 → A2 → A3 → A4 → A5 → A9 → C2 → C4 → D1 → D2 to D4 → E.

### Files that take turns

`save.game` (GM4's B3 before A11); `data.pak` (one step at a time runs `make-data-pack.sh`); `Renderer3D.cs`, the skinning and
its shaders (B2, with GM4's B6); `world.weather-kind` (A7 with GM4's B10).

### What the user approves, beside the questions

The samples (D1), then the statuses, reactions and effects in batches; the sounds; the battle screen in both views.

## The old checks

`old-game/test-client/tests/` has 52 files; 47 of them touch the battle (counted by name: `startRoster`, `Combat.`,
`CombatRules`, `CombatAI`, `battle.`). By file, most first; A1 reads them function by function and completes this table.

| Files | For |
| --- | --- |
| `potion-rework`, `trap`, `enemy-healing`, `combat-performance.cjs`, `combat-lifecycle`, `small-changes`, `bloody-mary`, `talos-edge` | GM5 |
| `new-masterworks`, `artifact-rework`, `masterwork-elementals`, `masterwork-rarity`, `party-loot`, `new-races` | GM5 their battle side; the rest done in GM2 and GM3 |
| `critical` | none: it tests rules the old game replaced |
| `adventure-improvements`, `settings-companions`, `companions`, `companion-class-features` | GM5 in part, GM8, GM11 |
| `class-revisions`, `newc` | GM8 |
| `shop`, `shop-rework` | GM6 |
| `map`, `map-rework`, `map-speed`, `new-areas` | GM4, GM10 |
| `guild`, `guild-rework`, `guild-rematches`, `guild-information`, `regional-guild` | GM11, GM14 |
| `cinder-bosses`, `cinder-cinematic`, `coast-lich-bosses`, `saffron-boss`, `gaian-boss`, `talos-boss`, `talos-cinematic`, `juila`, `zik-lun`, `nygheir`, `jiruan-rework`, `anatemis`, `anatemis-drops` | GM13, GM14 |
| `limitless` | GM16 |
| `music` | GM4 |

## Not verified by anyone

- The faults marked "read" in the table (21, 23, 24); which old checks hold which rule (A1).
- The weather's numbers: a draft by judgement, not played.
- The sizes of the steps.

## How it works

Each step adds its part here.

## Checks by hand on Linux

Each step that shows or sounds something adds its part here.

## Status

- **2026-12-23, A0 done (docs only, a cloud session, the branch `claude/eloquent-planck-snimdz`):** the two surveys, the
  old battle running in Node with 29 of its faults shown, this design. Its questions are open; nothing of GM5 is built.
