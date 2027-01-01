# The battle: its rules and its stage (GM5)

The game's fifth milestone (`Docs/Game-Plan.md`, GM5): turn-based battles between the party and its enemies, with the old
game's rules, the new element statuses and reactions (port task 12), the weather's part in a battle (port task 15), the
animated 3D stage, the rewards and the defeat.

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

### The user's decisions (2026-12-23, the question tool)

The plan's four:

- **GM5-1 Battle views, not the recommendation: "3D stage only".** The old game's classic view of cards isn't ported, nor
  its setting (`battleUi`). The written history stays, as the stage's log that can be opened and pinned. (Not both.)
- **GM5-2 A battle on save or close: "Saved and resumed (Recommended)".** You carry on exactly where you left off; a
  boss's intro doesn't play again. (Not put back to before the battle.)
- **GM5-3 Statuses and reactions: "On the figure + icons (Recommended)".** Each status on the figure in its element's
  colours and as an icon, each reaction its own burst and sound; the looks approved from renders first. (Not icons and
  log lines only.)
- **GM5-4 Sounds: "The full set (Recommended)".** Hits by kind of weapon, misses, criticals, Guard and Evade, deaths,
  potions, traps, steps, the turn banner; approved by ear. (Not hits, criticals and deaths only.)

The detail round, on the old battle's faults ("Faults of the old game"):

- **GM5-5 Does a battle bonus reach a held weapon? "Yes, every bonus (Recommended)".** The Strength you see is the
  Strength that strikes, for enemies too; auras and allies' bonuses are worth more than in the old game. (Not as today,
  where only timed effects reach it.)
- **GM5-6 Effects that do less than their text: "Make all true to text (Recommended)".** Faults 1, 8, 9, 10, 13, 25, 26,
  27, 28 and 29. (Not kept; not one by one.)
- **GM5-7 Death: "One rule for all (Recommended)".** Below, "What GM5-7's one rule means". (Not each way of dying its own.)
- **GM5-8 Stuns and barriers: "The longer and the bigger (Recommended)".** A new effect never makes the one already there
  worse; a skill's own stun lasts exactly as long as its text says. (Not the newest wins.)
- **GM5-9 Splash damage: "Once (Recommended)".** A splash is its stated share of the blow, then lowered by the other
  enemy's own Armor; the attacker's bonuses aren't applied again. (Not twice.)
- **GM5-10 Actions that do nothing, not the recommendation: "Allowed, as in the old game".** Meditate at full Mana, Guard
  while guarding, a healing potion at full HP: the AP and the item are spent. (Not greyed out with the reason.)
- **GM5-11 Changing equipment, not the recommendation: "Not during a battle".** You fight with what you wore at the start,
  the party and every slot alike. (Not free on your own turn; not free at any time, as today; not 1 AP a piece.)
- **GM5-12 The enemies' judgement: "Repaired (Recommended)".** They decide with the real numbers; some fights get harder.
  (Not their old blind spots.)
- **GM5-13 The weather in battle: "As drafted (Recommended)".** The table below, tested in simulated fights before GM5
  ends (E1). (Not half as strong; not with special rules besides.)
- **GM5-14 The log's English: "Correct sentences (Recommended)".** "You attack Enemy 1" (since GM5-97 "You attack Bandit Captain"), "for 1 turn"; the content stays.
  (Not word for word.)
- **GM5-15 Attribute points during a battle (it followed from GM5-11): "Yes, locked too (Recommended)".** The sheet can be
  read during a battle, but nothing on it changed. (Not spent at any time, as today.)

Two that step A3 raised, asked with GM6's questions the same day:

- **GM5-16 How turns are counted: "Full turns, as the text says (Recommended)".** "3 turns" are three whole turns of whoever
  bears the effect, for poisons, potions, spells and skills alike, on both sides. In the old game most effects from
  somebody else ended as the third turn began, so they worked in two. (Not the old count with truer texts.)
- **GM5-17 The list of the next turns: "Show what is certain (Recommended)".** Whoever will surely fall as their turn starts
  isn't in it, whoever will act in spite of a stun is. Chance is never foretold. (Not Speed, stuns and durations only.)

Four that steps A4 and C1 raised, asked the same day:

- **GM5-18 The Bloodmoon Chalice: "All your damage heals (Recommended)".** Splash, second strike, arrows that rain and echoes
  count, as its text says; thorns are neither weapon nor spell. (Not the main hit alone, with a truer text.)
- **GM5-19 Greyed-out actions: "Reason in a tooltip (Recommended)".** Pointing at one says why ("You need 2 AP, you have 1").
  (Not only grey, as in the old game; not under the bar on a press.)
- **GM5-20 Greater Hellish Rebuke's question: "Like the other pickers (Recommended)".** Their frame, spacing and buttons. (Not the
  old window's plain browser buttons and the text at its edge.)
- **GM5-21 A victory without loot: "One 'Continue' (Recommended)".** With loot the two old buttons, without it a single one. (Not
  "Discard items" and "Keep all items" for nothing.)

Seven that steps A5 and A9 raised, asked the same day:

- **GM5-22 Cures and Action Points that wait to be taken off: "Only what removes all (Recommended)".** Panacea, Purging Elixir and
  the like give them back too; an Antidote and a Clarity Draught don't. (Not any cure; not none, as in the old game.)
- **GM5-23 A second trap of the same kind on one bearer, not the recommendation: "Both wait".** Two of a kind lie there and go off
  one after the other. (Not refused; not the second in the first one's place, as in the old game.)
- **GM5-24 Immunity against Tripwire and Gravity Well: "Immune to them too (Recommended)".** Whoever nothing harmful can hold loses
  no Action Points to them. (Not as in the old game, which let them through.)
- **GM5-25 Purging Elixir handed to an ally: "Through their next turn (Recommended)".** One turn, as every other effect of one; the text
  says so now ("Removes every negative effect, and none can take hold. The protection lasts 1 turn."). (Not only until it begins.)
- **GM5-26 When a battle ends: "When the last enemy falls (Recommended)".** Won at once; nothing more hurts anybody. In the old game
  the next turn still began, and its burn or poison could lose the battle.
- **GM5-27 The EXP shown after a battle: "What each hero got (Recommended)".** The true number, one's own bonus (Studious Quill) in it.
  (Not the same number for all.)
- **GM5-28 Drops certain at the first kill: "When you take the loot (Recommended)".** Left behind or lost, such a drop comes again at the
  next kill. (Not at the kill itself.) For GM13.

Sixteen from step A6, the elements' statuses and reactions, asked the same day. Each is the recommended option but GM5-41:

- **GM5-29, a helpful status and a resistance of 100**: it is never kept off, so an ally can bless whoever resists Holy wholly. A ward
  that names it still counts.
- **GM5-30, a Rooted hero**: only their own try to flee is refused; another hero can try for all.
- **GM5-31, stacks of different strength**: the strongest counts for all of them.
- **GM5-32, "the hit", "the damage"** of a share: the HP the hit really cost, after resistance and barriers. Burning isn't resisted again.
- **GM5-33, Shocked and a turn lost to a stun**: it waits for the turn after, as roots do.
- **GM5-34, the third Chill on one who can't be stunned**: it stays Chilled with 3 stacks.
- **GM5-35, after Frozen**: no Chill through the next turn the thawed one can act in; the turn it loses doesn't count.
- **GM5-36, Resonance**: every different status on the target counts, Exposed and Blessed too.
- **GM5-37, Purify on one both Hexed and Withered**: 30 % more once, and both end.
- **GM5-38, Devour**: the stacks it uses up still count for that very hit, then they end.
- **GM5-39, Electrocute**: everybody struck is Shocked, the first target too; Soaked stays.
- **GM5-40, Overgrowth by a spell that roots nobody itself**: Rooted for 1 turn.
- **GM5-41, Exsanguinate**: nobody is healed by the bleeding dealt at once (not the recommendation, which was the one who made it
  bleed). The kill is the Death caster's; a turn's bleeding still heals who caused it by half.
- **GM5-42, a hit that fells its target**: its reactions still happen, all of them.
- **GM5-43, Water or Holy on an ally**: the statuses end first, then it heals, so Withered doesn't lower that healing.
- **GM5-44, the respite after Frozen** is called "Thawed".

Ten from step C2, the battle's screen (the same day), all but two the recommended option:

- **GM5-45 Why an action can't be done, in its tooltip: "Keep them (Recommended)".** "You need 4 AP, you have 3", "Choose an enemy", "It isn't your
  turn", "Answer the question first", "The battle is over", "You can't flee while Rooted". (Not with the hero's name.)
- **GM5-46 What a battle locks: "On every control (Recommended)".** Each is grey with "Locked during a battle", and the sheet's status line says it.
- **GM5-47 The hero is "You" (Recommended)** on the battle's screen, as in the old game. (Not the character's name.)
- **GM5-48 The EXP of several heroes: "A line for each (Recommended)".**
- **GM5-49 After an escape or a defeat: "A window", not the recommendation** (the page would have stayed until "Character sheet"): the result and
  "Continue", like after a victory.
- **GM5-50 Escape in the rewards: "Nothing with loot (Recommended)";** without loot it continues.
- **GM5-51 The enemies while the sheet or a window is open: "They go on", not the recommendation** (they would have waited): as far as the
  battle needs the player. **GM5-53 Then "A sign, then you return (Recommended)":** "Return to combat" says "Your turn", the question or the end, and
  pulses; the question's and the result's windows open once the player is back. (No screen comes to the front by itself.)
- **GM5-52 "Retaliate?": "Retaliate focused (Recommended)",** on the right; "Decline" on the left.
- **GM5-54 The text "Combat rules": "Corrected (Recommended)":** the old one, with the sentences that aren't true any more rewritten.

Two asked before the night of 2026-12-23, for the stage (step C4) and the Chalice:

- **GM5-55 A fallen enemy on the stage: "Falls, lies, fades out (Recommended)".** It falls with its clip, lies there for a moment and fades away; heroes
  stay lying, since they can be raised. (Not lying to the battle's end; not gone in a flash, as in the old game.)
- **GM5-56 The Bloodmoon Chalice and Exsanguinate: "Yes, it heals (Recommended)".** It drinks from all damage its bearer's spells do, the bleeding dealt
  at once included, as built (GM5-P17). (The question described the bleeding as one of later turns; the user was told what it is right after.)

**The questions of the night of 2026-12-24, answered the same day.** In the night each was built as the first option ("Use my pick for now"); then the user went through a page with
all of them: "All as built, except: …", and for the pages with the looks and the sounds "take recommended". The last column has the answer. What is "changed" was built the same day,
but for what is still open in "What the answers change", below the table:

| | Question (step) | Built in the night | The others | Where | The user, 2026-12-24 |
| --- | --- | --- | --- | --- | --- |
| GM5-57 | Class data: an effect that reaches others or holds only sometimes (A8) | one effect with "whom it reaches", "of which races", "while what holds" around it | a kind for each combination, as the old game | `Classes/StandingEffect.cs`, `EffectCondition.cs` | as built |
| GM5-58 | What a class's data looks like (A8) | passives and skills as records of their own; GM8 decides the files | one record for a whole class | `Classes/ClassPassive.cs`, `ClassSkill.cs` | as built |
| GM5-59 | A skill that needs days of rest (A8) | once in a battle, then it rests; the days are counted on the save (GM8) | a number of battles; once a battle, no days | `ClassSkill.RestDays`, `Battle.Skills.cs` | as built |
| GM5-60 | Bonuses for "every weapon" and bare hands (A8) | power in percent and Crit Rating count, the rest only if it names them (old) | all count; none does | `ClassFold.For` | as built |
| GM5-61 | World Saver's shield (A8) | on each ally who stands then, for its turns | it ends when its hero falls | the kind is there (`ClassSkill.EndsWithUser`), GM8 sets it | **changed:** it ends when its hero falls (built with the class itself, GM8) |
| GM5-62 | Stopping a running skill by hand (A8) | no: it runs its turns | free; for 1 AP | `Battle.SkillEnds.cs` | **changed:** yes, free |
| GM5-63 | An enemy that restores itself fully (A8) | a fifth of its maximum HP, as every healing of an enemy is a fifth | a fifth of what it lacks (old); truly full | `Battle.Health.cs`, `Heal` | as built |
| GM5-64 | A skill's own damage (A8) | like a spell for resistances and what lowers spells; it can't miss like one, sets off no reaction | wholly a spell; not at all | `Battle.ClassTriggers.cs`, `SkillDamage` | as built |
| GM5-65 | Dispel and Contagion on Burning, Chilled and the like (A8) | they leave them alone | they take or spread them too | `Battle.ClassTriggers.cs`, `Spread` | as built; since GM7-106 (2027-01-01) a Dispel ends every buff a spell can (`IsBuff`), still no status |
| GM5-66 | "Can't be chosen while its summon stands", which the drafts drop (A8) | the kind stays, for mods and bosses | it goes | `Battle.Guards.cs`, `IsHidden` | as built |
| GM5-67 | Animals called by chance (A8) | by level from all the game's creatures (GM9) | the skill names them | `Battle.ClassTriggers.cs`, `CallAnimals` | as built |
| GM5-68 | Ki and Blood Supplies between battles (A8) | Ki is full at each battle's start, Blood Supplies are kept | both are kept | `Battles/ClassState.cs` | as built |
| GM5-69 | The sheet's button at a companion's turn (C2) | "Your turn", as at the hero's | the companion's name: "Mira's turn" | `BattleTexts.Call` | **changed:** "Mira's turn" |
| GM5-70 | The window after an escape or a defeat (C2) | title "Battle over", the small line over it says "Escaped" or "Defeat" | the result itself is the title | `BattleMarkup.ResultWindow` | as built |
| GM5-71 | The rules' text about pausing, which GM5-51 made untrue (C2) | "Enemies go on while you are on your character sheet or in a window." | other words | `BattleMarkup.View` | as built |
| GM5-72 | The sheet's button pulses (C2) | only while the battle waits for the player | during the whole battle (old) | `SheetScreen.Render` | as built |
| GM5-73 | The keyboard's focus on a button of the bar that greys out as the turn passes (C2) | the button has it again when it can be pressed next and no window is open | it stays lost (old, as Chromium does) | `BattleScreen.GiveFocusBack` | as built |
| GM5-74 | What a grey button says when a class forbids the action (A8, C2) | "A class or a skill forbids it" | the class or skill by name | `BattleTexts.Why` | **changed:** the class or skill by name |
| GM5-75 | Do enemies know the player's traps? (The old ones minded only a Sentry Trap.) | yes, all of them, with what each does | no; only bosses do | `Judgement.Try`: take the other side's traps off the copies | as built |
| GM5-76 | Whoever would hurt itself more than its enemy (spikes, traps) | still strikes if nothing better is there, a quarter as gladly | ends its turn, a battle can then stand still | `Mind.LeastShare` | as built |
| GM5-77 | Do enemies use a rare item for a small gain? | yes, as in the old game, when it is worth more than 1 | only for a real gain (above 10; a good blow is worth 60 and more) | `Mind.Least` | as built |
| GM5-78 | Do enemies without spells drink Mana potions? | with little Mana and nothing better to do, as in the old game | never | `Judgement` | **changed:** never |
| GM5-79 | "Reads an intent" (a class skill) | says what the target would do first in its next turn, as it will start; nothing if it loses it | from how it stands now (old) | `Battle.Minds.cs`, `IntentOf` | as built |
| GM5-80 | When does the next enemy act, now that the last action takes time to be seen? (GM5-51: 650 ms after it, whatever is open) | once it was seen, after the old game's .42 s (a turn's first action) or .26 s; behind the sheet or without animations .65 s after the last | a fixed .65 s, the beats cut short by the next · .65 s after the last was seen | `StagePace.Pause`, `BattleScreen.GoOn` | as built |
| GM5-81 | How long a blow takes | as long as its approved clip: seen after .58 s, the next after .88 s (the old game: .7 s in all) | the clips played a quarter faster on the stage | `BeatTimes`, `StagePace.Rate` | as built |
| GM5-82 | When the question, the rewards and "Battle over" open | once all was seen; the end of a battle takes 1.2 s after the last fall | at once, over the stage still playing · after .4 s | `BeatTimes.Finish`, `BattleScreen.AskThePlayer` | as built |
| GM5-83 | The others' places when an enemy has fallen | they keep them, as in the old game's capture; a summon's place closes | they close up each time | `BattleStage.HasPlace` | as built |
| GM5-84 | The camera | it never moves | it draws a little nearer at a critical blow and at the end · it leans toward whoever has the turn | `BattleView.Camera` | as built |
| GM5-85 | How long a fallen enemy lies and fades (GM5-55) | .9 s and .6 s | twice as long · until the next enemy's turn | `BeatTimes.Lies`, `Fades` | as built |
| GM5-86 | How far the figures are turned to the viewer | 24° | not at all (a pure side view) · 45° | `StageFigure.Rests` | **changed:** not at all, a pure side view |
| GM5-87 | The names in a crowd (more than about 12 a side) lie over each other, as in the old game | left so | only the pointed-at, targeted and acting fighter's plate shows its name · bars without names | `battle.css`, `BattlePlaces.RoomOf` | **changed:** only the pointed-at, the targeted and the acting fighter show a name |
| GM5-88 | The ink of small figures (a small window, a crowd): 3.5 px as everywhere, heavy at that size | left so | thinner with the figure, down to 2 px | `StageFigures.Open` (the view's style) | as built |
| GM5-89 | Two blows in one attack (two weapons) | struck one after the other at the foe | home between them, as in the old game | `BeatTimes.Attack` | as built |
| GM5-90 | Whoever drinks a potion | drinks, whatever the potion | drinks only Health and Mana potions, as in the old game; others: the item's pose | `BattleBeats`, `Drunk` | as built |
| GM5-91 | "Victory" and "Defeat" on the stage | 2.4 s, as the old style sheet has them (its script took them away after 1.4 s) | 1.4 s | `BeatTimes.Banner` | **changed:** 1.4 s |
| GM5-92 | A fighter raised | stands at once | a clip of its own (new: Blender) · it fades in standing | `StageFigure.Rise` | **changed:** a clip of its own (keyed 2026-12-25: GM5-180); until it is in, at once |
| GM5-93 | A Sparkling enemy | the old motes and golden name; no glow | a golden glow or ring as well (with D1's sample) | `game.css`, `StageFigures` | **changed:** a golden glow as well (built 2026-12-24, step D2: GM5-143) |
| GM5-94 | The enemies' figures until GM9 | presets of the nearest race | mannequins, so that nobody takes a wolf for a person · plates alone | `StageLooks.Of` | **changed:** mannequins |
| GM5-95 | The faces in the turn list and the cards | all look the same way as the sheet's portrait | the enemies the other way | `StageFaces.LightOf` | **changed:** the enemies the other way; since GM5-124 both sides swapped |
| GM5-96 | The wait as a large battle begins (see "What it costs") | everything in one frame, to be measured on the PC first | the plates at once, the figures one a frame · a short curtain | `BattleStage.Render`, `StageFigures.Add` | as built |
| GM5-97 | Who an enemy is in the log. (GM5-14's example says "Enemy 1", as the old log did; its plate, the turn list and the window say "Bandit Captain".) | "Enemy 1", as decided. **Recommended now that the names stand beside it:** the plate's name | both, "Bandit Captain (Enemy 1)" | `BattleStory.Named` | **changed:** its name, "Bandit Captain" (this replaces GM5-14's "Enemy 1") |
| GM5-98 | What a barrier keeps off | told: "5 damage (8 absorbed)" | only what got through, as before | `BattleStory.Notes` | as built |
| GM5-99 | The words of the events the old log had no line for (the rows with "—" in `Combat-Log.md`), e.g. "Enemy 1 is Burning for 3 turns.", "You set off Melt on Enemy 1 (Chilled): +40% damage." | as they stand | the user marks what to change · shorter, without turns and percentages | `BattleStory` | as built |
| GM5-100 | A line's colour | by what happened, so the victory's line is gold | by the words in it, as in the old log | `BattleStory`, `LineKind` | as built |
| GM5-101 | What happens while the player is on the character sheet | is in the history when they come back | the last four lines come up as toasts too | `BattleLog.Take` | as built |
| GM5-102 | HP an enemy gets back, gives or burns off | without a number everywhere (the old log had it now and then) | with numbers everywhere · as the old log, case by case | `BattleStory.Hp` | **changed:** with numbers |
| GM5-103 | What a class's passive puts on somebody, and effects that run out | not told: the icon shows it | the ends told too · both told | `BattleStory.OfClass`, `Line` | as built |
| GM5-104 | A foretelling | "You correctly foretold Enemy 1's defense", "Enemy 1 incorrectly foretold what you would do" | "… Enemy 1's guard action" for both, as in the old log | `BattleStory.Foretold` | as built |
| GM5-105 | How a battle looks: four samples in two manners, on a page to look at ("Step D1") | neither is on | **A, drawn** (paper, ink, a few pictures: recommended) · B, light (glow, sparks, a shaken stage) · one for each sample | `StageEffects.Chosen` | **A, drawn,** in all four samples |
| GM5-106 | A critical blow | A holds the whole stage for .12 s and doesn't shake; B shakes it for a third of a second | no hold · a short one for every blow | `stage-effects/<manner>/critical` | as built |
| GM5-107 | A status's icon | its own small picture on a disc, 21 px (the plain ▼ is 15) | the plain ▼ in the element's colour · the picture with the turns left | the entry's `icon`, `battle.css` | as built |
| GM5-108 | A reaction's name | over the number for 1.7 s, sped up too | in the log only · a plain word like the numbers | `StageEffects.Cued`, `battle.css` | as built |
| GM5-109 | A fallen hero | the colours leave them once the body lies (A), or turn pale and blue (B) | as before · half seen through | `stage-effects/<manner>/lies` | as built |
| GM5-110 | What is seen when sped up | only what lasts, and a reaction's name | each blow's one still moment · nothing | `StageEffects.Cued` | as built |
| GM5-111 | The number over the target's ▼ | covers it for a moment | it begins higher · ▼ goes while a number stands there | `BattleStage.Float` | as built |
| GM5-112 | The battle's 33 sounds, chosen by ear on a page | silent until chosen | **A everywhere** (recommended) · other letters · none for some | `SoundNames.Battle` | **A everywhere** |
| GM5-113 | The twelve reactions' sounds (heard from GM7 on) | each its own | six pairs · left until GM7 | the patches | as built |
| GM5-114 | A critical hit's sound | a layer over the weapon's own hit | a sound in its place | `BattleSounds.Of` | as built |
| GM5-115 | Steps as somebody dashes in and lands back | both, very soft | the dash alone · none | `BattleSounds.Of` | as built |
| GM5-116 | A blow on somebody who guards | sounds as any other | a shield's knock under it (the rules must say that the guard took something) | `BattleSounds.Of` | **changed:** a shield's knock under it (a new sound, by ear) |
| GM5-117 | The traps' sounds | one for all eight | by kind (jaw, rune, smoke …) | `BattleSounds.Of` | **changed:** by kind (new sounds, by ear) |
| GM5-118 | Sounds when sped up or without combat animations | only what came of it, thinned | silent · only falls, victory and defeat | `BattleSounds` | as built |
| GM5-119 | Healing, a summon, somebody raised | silent until GM7's and GM8's sounds | a soft sound for healing now | `BattleSounds.Of` | as built |
| GM5-120 | Left and right | everything from the middle, as the interface | a little to the side where it happens | `BattleSounds` | as built |
| GM5-121 | Victory's and Defeat's sound | .3 s after the banner, once the last one is down | with the banner | `BattleSounds` | as built |

Two more, asked with the page of the seven new sounds (2026-12-24, "Take all recommended"; so candidate `a` for each: a guard's hollow knock, a cord that snaps, a rune that glows up and discharges, a pop of smoke):

- **GM5-122 The traps' groups: "Gravity Well with the runes (Recommended)".** Iron jaw (`trap-sprung`): Spring Trap, Sentry Trap and any kind added later. Cord: Tripwire, Weighted Net. Rune: Spell Rune
  Trap, Frost Glyph, Gravity Well. Smoke: Smoke Trap. (Not a low pull of its own for Gravity Well; not the iron jaw.)
- **GM5-123 A guarded blow is a little louder than another, by its knock: "Leave it so (Recommended)",** as the critical's layer is. (Not the weapon's own hit half as loud under it.)

**Fifteen that came up while the answers were built (asked and answered 2026-12-24, on a page; twelve here).** The user: "All as built, except: GM5-124 b; GM5-133 b; GM6-74 b; GM6-75 b." The third column is what was built before the answer:

| | Question | Built now | The others | Where | The user |
| --- | --- | --- | --- | --- | --- |
| GM5-124 | Which way the faces look in the turn list | Enemies to the right, your heroes to the left | Swap both sides: heroes to the right, enemies to the left, as they stand on the stage | `StageFaces.LightOf` | **changed:** both sides swapped, as they stand on the stage |
| GM5-125 | The button on the character sheet when a companion has their turn | "Mira Fenwick's turn", the full name, as the banner says it | "Mira's turn", only the first name | `BattleTexts.Call` | as built |
| GM5-126 | Where names in a crowd begin to hide | When the name plates have no room beside each other: from 13 a side in a window 1280 wide, from 15 in a wide one, from 9 in a small one | Always above 12 a side | `BattlePlaces.RoomOf` | as built |
| GM5-127 | When many of a crowd have fallen | The names stay hidden to the end of the battle | The names come back once there is room | `BattleStage.Render` | as built |
| GM5-128 | Where a name in a crowd shows up | Under the bars | Above the bars | `battle.css` | as built |
| GM5-129 | The bars in a very large crowd | As narrow as their room (11 to 17 px at 50 enemies) | All one width, lying over each other | `battle.css` | as built |
| GM5-130 | Striking somebody who stands further back | The fighter turns toward them, as before | The fighter stays exactly sideways and strikes past them | `StageFigure` | as built |
| GM5-131 | The mannequins' faces in the turn list, until GM9 | All alike; only the names tell them apart | A colour for each kind of enemy | `StageFaces` | as built |
| GM5-132 | What a hero summons, until GM9 | Mannequins, like the enemies | People, as before | `StageLooks.Of` | as built |
| GM5-133 | Two fighters with the same name, for example a summoned Grey Wolf and one that was there already | Both are "Grey Wolf" | **recommended:** Number everybody with the same name: "Grey Wolf 1", "Grey Wolf 2" · Number each side for itself | `Battle.Join` | **changed:** everybody of one name is numbered |
| GM5-134 | When you stop a running skill yourself | It ends as if it had run out, with everything that comes at its end | It just ends, and nothing more happens · Everything comes, even what only a blow would set off | `Battle.SkillEnds.cs` | as built |
| GM5-135 | A guarded blow that a barrier soaks up completely | The shield knocks all the same | It knocks only when HP are lost | `Battle.Blows.cs` (`StrikeLanded.Guarded`) | as built |

**Three that came up with the statuses and the reactions (2026-12-24).** The user, after the page with all twenty-four (`statuses-reactions.html`): "All good & recommended".

| | Question | Built now | The others | Where | The user |
| --- | --- | --- | --- | --- | --- |
| GM5-136 | How a status shows its stacks | each adds to the drawing: a ring, a crack, an eye, higher ice | a small number on the icon as well · the number alone | `status-<id>-<n>` | as built |
| GM5-137 | Fire and lightning that reach others (Wildfire, Electrocute) | fly to both sides from the one it happens to | a stroke from them to each one reached: a new kind of part, "to another fighter" (small) | `StagePart` | as built |
| GM5-138 | A frozen fighter | goes on breathing in the ice | stands still until it breaks: a part that holds a figure (small) | `StagePart` | as built |

**The questions that had gathered until the morning of 2026-12-25, answered the same day,** together with the towns' (`Towns.md`), on one page: "All as recommended, except: GM5-177 b; GM5-153 b; GM5-155 b; GM5-147 'The last 20 lines';
GM5-150 b" (and those of GM6). No look of step D2 was named, so all are approved. "As built": it had been built so already. What had to be built after the answer is in "What the answers change", 9 to 13.

*What else a battle shows* (step D2, and the clips keyed for it):

| | Question | Recommended | The others | Where | The user, 2026-12-25 |
| --- | --- | --- | --- | --- | --- |
| GM5-139 | When a masterwork's own look is seen | at every hit with it, over the blow | only when its power counts, as in the old game · never at a common hit, only what it does by itself | `StageEffects.Cued`, `StrikeLanded` | as built |
| GM5-140 | A trap that waits | lies before its bearer's feet as long as it waits | seen for a moment as it is laid, as in the old game, then only its icon · the icon alone | `trap-<kind>`'s `repeats` | as built |
| GM5-141 | A thrown poison | flies .16 to .38 s before it works, so such a turn takes as much longer | works at once, as before | `BattleBeat.Thrown` | as built |
| GM5-142 | What flies from one to another | a small rule of the player, no new field of the data; GM7's spells can use it | shots and flasks that only leave and land | `StageEffects.Way` | as built |
| GM5-143 | A Sparkling enemy's light | a rim round the body | the whole space behind the body filled with light | `sparkling` | as built |
| GM5-180 | How whoever is raised gets up | the clip as shown: over the right hand and the left foot into the stance, 1.1 s | slower and heavier, 1.5 s · quicker, .8 s · no clip, as now | `rise` | as recommended; 11 |
| GM5-181 | A golden light on whoever is raised | as shown: a shaft of light, a golden body for a moment, motes that rise | only the motes · none | the look `rises` | as recommended; 12 |
| GM5-182 | A spear or a lance in both hands (this was GM5-144) | thrusts, together with the real weapon models; the sword now in every hand is too short for it | at once, with the sword too · a spear alone · both swung, as now | `thrust-two-handed`, `BattleStage.ReachOf` | as recommended; 11 |
| GM5-183 | Whoever the Phoenix Tonic saves in the moment of the deadly blow | flinches and stays standing: a second blow often follows at once | falls and gets up | `BattleBeats` | as built |
| GM5-184 | While somebody gets up | the next turn waits until they stand | begins at once | `BattleShow.Rising` | as built |
| GM5-185 | Somebody fell while stepping aside from a blow, and is raised | gets up where they lie, then comes back to their place | gets up at their place at once | `BattleFigure.Rise` | as built |

*Numbers, claws, the fallen and the weather's place:*

| | Question | Recommended | The others | Where | The user, 2026-12-25 |
| --- | --- | --- | --- | --- | --- |
| GM5-173 | Where a number floats when a trap or an answering blow hurts whoever struck | over their body, wherever it is just then | over their empty place, as in the old game | `BattleStage.Float` | as built |
| GM5-174 | A Half-Beast's bare hands, called "Claws" | look and sound like claws; the damage is the same | look like claws, sound like a fist · a fist, as before | `effect.unarmed-name` | as built |
| GM5-175 | A Lizardman's | look and sound like claws, still called "Unarmed" | called "Claws" as well · a fist, as before | the same | as built |
| GM5-176 | Somebody felled while beside their foe, by a trap for example | falls and lies there; raised, gets up and goes home | flies back to their place while falling, as before · goes home first and falls there | `StageFigures.LieAt`, `BattlePlaces.SpotOf` | as built |
| GM5-188 | A summon called later makes its side stand closer, and somebody may stand on a hero who lies there (about one body in seven after an enemy's call for help) | leave it: it is rare, and they stand over the fallen | the fallen moves aside · goes to their own place | `BattlePlaces` | as built |
| GM5-178 | A floating number as the fighter moves on | stays where it began | goes along | `BattleStage.Float` | as built |
| GM5-179 | Plate, bars and status icons while a fighter strikes beside the foe | stay at the fighter's own place | go along | `BattleStage` | as built |
| GM5-154 | Where the battle shows its weather | beside the header, as on the map: "Dusk · Light Rain"; pointed at, it says what it does | an icon at the turn list · the log's first line | `#battle-weather` | as built |
| GM5-177 | What that says of a weather a spell made (from GM7 on) | what it does, who made it and for how long | what it does and for how long · only what it does | `BattleTexts.Weather` | **changed:** what it does and for how long |

*What weather, statuses and reactions are worth* (in brackets: HP points for the party, out of step E1's simulated fights):

| | Question | Recommended | The others | Where | The user, 2026-12-25 |
| --- | --- | --- | --- | --- | --- |
| GM5-156 | Shocked and Topple: one lost AP takes nothing from an enemy, and from a hero the potion | both take 2 AP (+8.9 on enemies, −13.9 on heroes) | attacks cost 1 AP more in the next turn (+7.0, −13.6) · as it was (0, −9.4) | `statuses/shocked`, `reactions/topple` | as recommended |
| GM5-157 | Steam harms whoever sets it off (−3.6) | what the fire still had to do is dealt at once (+0.6) | the fire burns on (+0.3) · Accuracy −30 % for 2 turns (−3.4) · as it was | `reactions/steam` | as recommended |
| GM5-158 | A Mana Storm is worth nothing (+0.4) | every spell +30 %, and one in twenty fails (+4.0) | +30 % alone (+2.2) · 5 % fail alone (+2.0) · +40 % (+4.8) · as it was | GM5-13's table | as recommended |
| GM5-159 | Weathers that change healing touch almost only the player | they stay as they are (+4.4, −5.3) | 10 % instead of 15 (+3.3, −3.3) · enemies feel them five times as much | the same | as recommended: nothing changes |
| GM5-170 | Torrential Rain and Blizzard are common somewhere, yet as strong as the rare ones | the Blizzard's Speed and Dexterity −5 %; the rain waits for GM7's real spells | that, and Torrential Rain ±15 · both as they are until GM7 | the same | as recommended |
| GM5-171 | With Shocked at 2 AP, Electrocute is the strongest reaction (+5.8; the next, Topple, +3.8) | as it is, looked at again with the real spells | leaps with 25 % instead of 50 (+5.5) · shocks nobody (+0.5) | `reactions/electrocute` | as recommended: nothing changes until GM7 |
| GM5-172 | Devour, Exsanguinate, Blood Harvest and Flash Freeze are hardly worth setting off (−0.1 to +0.4) | as they are until the real spells are in, then played again | a little stronger now · they may stay so for good | `reactions/*` | as recommended: nothing changes until GM7 |
| GM5-153 | A weather somebody called up, as they fall | ends with them | lasts for the turns it has left · stays to the battle's end | `Battle.HandOnWeather` | **changed:** lasts for the turns it has left (whose turns count then: GM5-192, below) |
| GM5-155 | Does the log tell its end? | no, as with everything that runs out (GM5-103) | "The Heavy Rain passes." | `BattleStory` | **changed:** "The Heavy Rain passes." ("The Clear Weather passes." for "Clear", which is no thing) |

All of these are built: "After the answers" in step E1 has what they are worth now, "Step A7" how the weather works.

*A battle in the save* (step A11; the save holds it since 2027-01-01, GM6-202):

| | Question | Recommended | The others | Where | The user, 2026-12-25 |
| --- | --- | --- | --- | --- | --- |
| GM5-145 | The hero's sheet of a saved battle | only once, in the save itself | in the battle's record too | `Battle.ToState` | as built |
| GM5-146 | A mod changed since the battle was saved | its new rules count at once | the battle goes on with the old ones | `Battle.Open` | as built |
| GM5-147 | How much of the log is saved | the last 200 lines | a few lines · none | `battle.page` | **changed:** the last 20 lines |
| GM5-148 | A game opened that was saved in a battle | the battle is on the screen at once | the character sheet first, with "Return to combat", as in the old game | `BattleScreen.Reopen` | as built |
| GM5-149 | The chosen target | saved with the next action and on leaving | at every choice, as in the old game · never | `battle.page` | as built |
| GM5-152 | When a battle is saved | after every action, as rewards are taken or left, on leaving and closing | at every choice of a target too | `GameSession.SaveBattle` | as built |
| GM5-150 | Loot and items of a mod that is gone | stay and do nothing until the mod is back | are taken away | `BattleState.Corrected` | **changed:** taken away |
| GM5-151 | A battle that can't go on, for example because the mod with its enemies is gone | is gone without a word, and you are back on the map, as in the old game | the same, and the game tells why | `BattleScreen.Reopen` | as built |
| GM5-160 | A saved battle's weather of a mod that is gone | none from then on | kept, does nothing until the mod is back | `BattleState.Corrected` | as built |

*Enemies, windows, and how we work:*

| | Question | Recommended | The others | Where | The user, 2026-12-25 |
| --- | --- | --- | --- | --- | --- |
| GM5-186 | Five of the six enemies of Dev Mode's combat test did no damage | they get real weapons and armour for their level as the test begins | a fixed strength for their weapons · left until GM9 | `TestEnemies.Fighters` | as built |
| GM5-161 | How long an enemy may think (a crowd of ten on each side with two rare elixirs in the packs: .75 s of standstill) | no limit; measured again when GM9 gives enemies items to use | during the pause before they act · fewer possibilities in very big fights | `Mind` | as built |
| GM5-192 | Whose turns count a called-up weather once who called it has fallen | the first of their side who still stands counts on, one turn a round; if that one falls too, the next | the fallen one's own turns, as if they still had some · a round of everybody counts as one turn | `Battle.HandOnWeather` | as built |
| GM5-193 | Tripwire and Paralytic Toxin took 1 AP, which takes no attack from an enemy with weapons (as Shocked's one did, GM5-156) | 2 AP both, one attack less, and their descriptions say so | 1 AP until the new spells are in (GM7) | the two items | as recommended |
| GM5-190 | The rewards window where not everything has room | it scrolls, and its two buttons stay in sight | it scrolls, the buttons at the end | `battle.css` | as built |
| GM5-189 | A double click on a button that closes or opens a window | the second press does nothing | presses what lies there then, as in the old game | `GameUi.IsStray` | as built |
| GM5-187 | How the end-to-end run checks looks that later steps bring (statuses, reactions, weather, companions) | each step adds its line as it brings them | a check command that opens a battle from a file, now | `end_to_end.py`, `battle_shown` | as recommended |
| GM5-191 | The lighter bodies for battles with many fighters (step B3, some 70 % fewer triangles) | made by the session on the user's PC, with its reworked bodies | made in a cloud session from today's bodies, and again after the rework | step B3 | as recommended |

| | Question | Recommended | The others | Where | The user, 2026-12-26 |
| --- | --- | --- | --- | --- | --- |
| GM5-194 | Does a boss lose both AP to a Paralytic Toxin (GM5-193)? Its text says "Bosses take it at half strength", which holds for the stun's chance alone | both AP, as with Shocked and Topple, and the text says that only the stun is halved | both AP, the text as it is · 1 AP, which takes no attack from a boss with weapons | the item | as recommended |
| GM5-195 | Somebody evades or flees while they still walk back from their own blow: sound, dust and the dashed outline come at once, the leap or the run up to some 0.37 s later | they wait until the leap or the run begins | leave it · the way back is cut short | `BattleStage` | as recommended |
| GM5-196 | A stunned ally (a summoned creature; companions from GM11 on) as the party flees: it slides off in the dazed pose | it runs like the others | slides off, as now · stays behind | `StageFigures` | as recommended |
| GM5-197 | The same gap is left elsewhere (by the clips' lengths, not filmed): an evade or a flight right after a critical hit (up to 0.31 s) or a failed escape's stumble (up to 0.39 s), and a guard right after one's own blow (0.2 s) | all of them wait too | only the evade and the flight, the guard stays · all stay as they are | `BattleShow`, `StageFigures` | as recommended |
| GM5-198 | The party flees while one of them is on the way back from a blow | all run together, those who stand ready wait for the last one (0.37 s at most; as built with GM5-195) | each as soon as they are ready | `StageFigures` | as recommended |
| GM5-199 | The line under Paralytic Toxin's picture said "half strength on bosses", which isn't so | nothing about bosses there; the description says that the stun's chance is halved (as built with GM5-194) | the line says it too | `ItemRules.ConsumableUsage` | as recommended |
| GM5-200 | Whoever is stunned in the middle of their own turn (a Weighted Net springs as they strike) may act until it ends, but their figure is dazed at once: an evade or a guard is heard and nobody moves | the daze is seen only once that turn is over, until then they move as ever | "Dazed after the turn (Recommended)" |
| GM5-201 | Somebody takes a stance they already have (2 AP): an evade pressed again plays its sound, outline and dust at the empty place while the figure stands still behind it; a guard pressed again its sound and shield with the guard up | nothing is heard or seen of it on the stage, only the log's line comes: nobody moves | they step forward and leap anew, a guard is lowered and raised anew · as it is | `BattleStage`, the sounds | as recommended (2027-01-01) |
| GM5-202 | Where do the numbers stand that a weather has in a battle ("The weather in battle"), now that it can follow the hero into one (GM6-202)? | a file of its own for each weather's battle | in the weather's own file: one place for all a weather does, and `world.weather` gets a field and its next version | `world.weather` | **changed:** "In the weather's file" (2027-01-01) |

**What the answers change**, in the order it is built; each gets its own test:

1. **Done (2026-12-24). Looks and sounds on:** the drawn manner, the light one's data gone (GM5-105); the 33 sounds, candidate `a` each (GM5-112).
2. **Done (2026-12-24). The log:** the enemy's name (GM5-97), numbers for every HP it gets back, gives or burns off (GM5-102). `Combat-Log.md` has the sentences.
3. **Done (2026-12-24). The stage:** a pure side view (GM5-86), names in a crowd (GM5-87), the banner's 1.4 s (GM5-91), mannequins for enemies until GM9 (GM5-94), the enemies' faces the other way (GM5-95; since GM5-124 both sides').
4. **Done (2026-12-24). Words:** "Mira's turn" on the sheet's button (GM5-69), the class or skill by name on a grey button (GM5-74).
5. **Done (2026-12-24). Rules:** enemies without spells never drink Mana (GM5-78); a running skill can be stopped, free (GM5-62). The kind of skill World Saver needs (GM5-61) is there; GM8 sets it.
6. **Done (2026-12-24).** A guard's knock (GM5-116, GM5-123), the traps by kind (GM5-117, GM5-122), a Sparkling enemy's golden light (GM5-93; step D2).
7. **On the PC:** the clip of somebody raised (GM5-92): 11 has it.
8. **Done (2026-12-24). Of the fifteen:** the faces in the turn list as both sides stand on the stage (GM5-124), everybody of one name numbered (GM5-133): "Everybody's name and face".
9. **Done (2026-12-25). The save:** the log's last 20 lines (GM5-147), what a mod that is gone had given is taken away (GM5-150): "Step A11".
10. **Done (2026-12-25). The weather and the numbers** (GM5-153, GM5-155 to GM5-158, GM5-170, GM5-177): "Step A7", and "After the answers" in step E1. Asked from it and answered the same night: GM5-192 (as built), GM5-193 (2 AP for Tripwire and Paralytic Toxin; 13).
11. **On the PC:** the clips `rise` (GM5-180) and `thrust-two-handed` (GM5-182) go into the clips' file: "The moves that waited for Blender" says how. The first is switched on then, the second once the stage's hands hold the
    real weapons. The lighter bodies there too (GM5-191, step B3).
12. **Done (2026-12-25). The golden light on whoever is raised** (GM5-181): "The moves that waited for Blender".
13. **Done (2026-12-26).** 2 AP for Tripwire and Paralytic Toxin, their descriptions too (GM5-193). Both on one enemy take 4 of its 5 AP, which leaves it no attack in that turn. Asked from it: GM5-194 (15).
14. **With later milestones:** Torrential Rain, Electrocute and the four weak reactions played again with the real spells (GM5-170 to GM5-172, GM7); how long enemies think, measured with items in their packs (GM5-161, GM9); a line in
    the end-to-end run from each step that brings a look (GM5-187).
15. **Done (2026-12-26):** the toxin's words for bosses (GM5-194), sound, dust and outline wait for the leap or the run (GM5-195), a stunned ally runs as the party flees (GM5-196): "The way home first …". Whatever else holds a figure up is waited for too (GM5-197), and a stun in one's own turn dazes after it (GM5-200): "Whatever holds a figure up is over first".

**What GM5-7's one rule means.** Whoever reaches 0 HP by anything, a blow, a burn, a poison, a delayed loss or an instant
death, first gets what is meant to save them (the Undead's save, a Phoenix, a phase of a boss), and else falls once: one line,
one kill credited to whoever caused it, then nothing more happens to them or through them. Instant death goes past barriers
and the saves against damage, as today.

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

- **GM5-P1 The rules are a library.** All of the battle's rules live in `Statventure.Game.Data/Battles/`, without a clock,
  a screen or a sound. The program draws what they report. The old `refresh()` did both at once, which is why the old
  checks needed a second copy of `combat.js`.
- **GM5-P2 The rules report events.** An action returns the list of what happened, in order (a blow, a miss, HP and Mana
  changed, a status set or ended, a reaction, a fall, a turn). The stage, the log and the sounds read that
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
  battle's part of `world.weather`. What each kind of effect does stays code.
- **GM5-P12 The interpreter knows every effect the old battle reads,** as the plan says, also those only the old classes
  carried: the new classes' drafts use them. Of the old data's effects 126 kinds are records today; the consumables and
  spells need about 40 more and the classes about 116 (counted by script from the data and `combat.js`).
- **GM5-P13 Where a list order decided, one order is written down.** The AI breaks ties by score, then kind, then the
  name in ordinal order (the old `localeCompare` depends on the language). The Golden Apex picks three elements without
  repeats, three draws (its old shuffle took 24 to 27, depending on the browser).
- **GM5-P14 A battle is a part of the save** (`battle` in `save.game`), one step, after GM4's B3, which makes version 3.
- **GM5-P15 Stand-ins until their milestone:** a plain stage (GM10 brings the regions'), enemies and summons as
  mannequins without classes (GM9; GM5-94), one made-up test spell per element (GM7), flasks and traps as drawings (step D2).
- **GM5-P16 The old code runs beside the port's tests.** `Tools/OldGameOracle/shared/battle/` loads the old scripts
  unchanged in Node, about a second a start. The oracle's battle modules use it, so a cloud session can make and check
  them. Only screens, waits and real saves still need the headless client.
- **GM5-P17 Statuses and reactions, from the approved list's words and the repo's form:** of two Burnings the larger replaces the smaller with its own turns,
  a smaller one does nothing; Flash Freeze only when the spell's own Chill takes hold; the folders `data/battle/statuses|reactions` and
  the kinds "Status" and "Reaction".
  A Bloodmoon Chalice drinks from the bleeding Exsanguinate deals, as from all its bearer's spells do (GM5-18; the user confirmed it, GM5-56).

### Told, not asked

- The rules text in the game says "Spells always hit". They don't have to (Mana Storm, cloaks and the like). The sentence
  is corrected.
- A battle opened again keeps its extra AP and its unclaimed rewards (faults 17 and 21), as GM5-2 says.
- What GM5-11 and GM5-15 lock says so where you try it, on the sheet and in the inventory. An effect that takes a weapon
  away (a skill's theft on a critical) still does.

## Open questions

GM5-1 to GM5-202 are answered ("Decisions", the last on 2027-01-01; GM5-162 to GM5-169 were never given out). None is open.

What a step finds is asked then and added above.

### The weather in battle (GM5-13, approved 2026-12-23)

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
| Blizzard | Ice +25 | Fire −15 | Speed and Dexterity −5 % |
| Drought | Fire +15, Earth +10 | Ice −15, Water −15 | |
| Sandstorm | Earth +15, Wind +10 | | all weapons −15 |
| Hail | Ice +10, Earth +10 | | ranged −10 |
| Frost | Ice +10 | Water −10 | |
| Ashfall | Fire +10, Earth +5 | Water −5, Nature −10 | |
| Heavy Ash | Fire +20, Earth +15 | Water −15, Nature −20 | |
| Abyssal Gloom | Dark, Death, Blood +10 | Holy −10 | |
| Spore Bloom | Nature +15 | | healing +15 % |
| Marsh Miasma | Death +15, Nature +10 | | healing −15 % |
| Mana Storm | every spell +30 | | spells cost 20 % less, 5 % of them miss |
| Aurora | Holy +15, Ice +10 | | spells cost 10 % less |
| Blood Moon | Blood +20, Dark +15 | Holy −15 | |
| Starfall | every spell +10 | | |

Against the old Control Weather these are far milder. Its Torrential Rain took 80 % off Fire damage and 70 % off
ranged hits, which was fair for a spell someone paid for but not for the sky over a whole region. How strong the cast
version is stays GM7's question.

Played in simulated fights on 2026-12-25 ("Step E1, first half"). By the user's answers a Blizzard takes 5 % (it was 10), a Mana Storm gives +30 and lets 5 % fail (+20 and 10 %); the two healing weathers and the Torrential Rain stay
(GM5-158, GM5-159, GM5-170).

## What exists (checked against the code, 2026-12-23)

### The old battle

`Survey/combat-rules-a.md` and `combat-rules-b.md` have it in full. The bosses' mechanics (2957–3916) are in neither.

### Faults of the old game

"Run": `node Tools/OldGameOracle/shared/battle/faults.cjs` shows it happening, under this number (29 of the 32). A and B
are the surveys' own numbers. The last column is the decision on it.

| | What happens | A, B | Seen | Decision |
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
| 16 | Meditate at full Mana and a second Guard are paid for | B18 | run | kept (GM5-10) |
| 17 | Loading a battle takes the Hourglass's extra AP | F10, B39 | run | told |
| 18 | A refused attack has already rolled who draws it, and says so in the log | F9, B11 | run | below |
| 19 | With everybody stunned nobody gets the turn, and the log blames Speed | F11 | run | GM5-8 |
| 20 | The dead are struck again: "falls" twice, and an Undead rolls its save anew | F4 | run | GM5-7 |
| 21 | Rewards left open when the game closes lose their potions and key items | B21 | read | told |
| 22 | The AI counts changes to Mind and Vitality as nothing | B33 | run | GM5-12 |
| 23 | The AI stuns those who can't be stunned, and values many effects at nothing | B12, B13 | read | GM5-12 |
| 24 | The AI's forecast leaves out a dozen things (a Spell Rune Trap among them) the real blow counts, and plans others' turns with the wrong AP | B14, B15 | read | GM5-12, GM5-P5 |
| 25 | Kugelblitz's dearer spells end before the marked enemy's next turn | F2 | run | GM5-6 |
| 26 | Vampiric armor heals an Undead, whom nothing else heals | F5 | run | GM5-6 |
| 27 | Potions and heal spells go around the Connected Balancer | B3 | run | GM5-6 |
| 28 | Peace and Balance ("their Speed can't be lowered") doesn't stop the Demon Lord's aura: Speed 49 → 44 | F34 | run | GM5-6 |
| 29 | The picker greys out spells by the wrong Mana cost: 10 Mana checked where the cast takes 5 | B10 | run | GM5-6 |
| 30 | A skill's own stun lasts a turn longer than it says (the Joker's 3 turns cost 4) | F17 | run | GM5-8 |
| 31 | A splash counts the attacker's bonuses twice: Kugelblitz at +50 % strikes 119 → 178, its splash 17 → 40 | F12 | run | GM5-9 |
| 32 | Equipment can be changed on the sheet at any time in a battle, also on an enemy's turn | B34 | run | GM5-11 |

18 is mended: a refused action does nothing at all. The surveys list more that stay as they are, because no
player would call them wrong or they belong to a later milestone: the hero earns EXP at 0 HP, a defeat beats a
simultaneous victory, an artifact's order against the Lich's Mana (F20, F21), unarmed blows without the weapons' artifacts
(F26). A step that meets one of those keeps the old rule and has a test that says so.

### The port and the engine

- **The sheet's side is there:** 126 kinds of effects as records, `SheetContext` with the seam `IBattleSheet` (empty
  outside a battle), `GameRandom` and the tests' `ScriptedRandom`, the forge, masterworks and artifacts, natural weapons.
- **The figures are there:** the bodies, 34 clips with their markers (`hit`, `shoot`, `cast`, `leap`, `land`, `fall` …),
  weapons, shields and heavy armour on the figure, spring bones.
- **The weather's rules are there** since GM4's A3, and since its B10 which weather lies over a place.
- **`IGameRandom` lives in the program,** `Statventure.Game/Random`; the rules' library can't see it. The forge takes a
  `Func<double>`, and the battle does the same.

### What the engine lacks for the battle

1. A clip laid over another through a bone mask (GM2-P21). **Done** (step B1).
2. Skinning once per mesh instead of once per part. **Done** (step B2).
3. Many figures in the sun's shadow maps: sixteen take 1.99 ms without a stage and 5.60 ms with one. **Done as far as it goes
   without changing a picture** (step B2): a third of the draws, but the same triangles, which seem to be the GPU's cost.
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
| Way out | rewards, defeat; the way to the nearest settlement (needs GM4's B1 and C1) | |

## How the parts fit together

**`Statventure.Game.Data/Battles/`, the rules** (not `Battle/`: a namespace can't share its class's name)**:**

- `CombatRules`: the pure formulas (hit, crit and its momentum, damage, traps, runes, Meditate, escape).
- `Battle` and `Fighter`: the state. A fighter has its sheet, its side, its place in the turn order, what is on it, and its
  counters; the battle has its fighters, whose turn it is, the AP, the weather, the log's events.
- `Battle.Values.cs`: attributes, Armor, Evasion, resistances, AP and weapon numbers of one fighter in one battle, and its
  `IBattleSheet`.
- `TurnOrder`: the meter, the next turn, the forecast of the next ten.
- `TurnStart` and `TimedEffects`: what happens at a turn's start and in which order; durations.
- `Blows`: the chances and amounts (computed), then the roll, then the order in which a loss of HP is dealt with.
- `Falls` and `Rewards`: one place where a fighter dies (GM5-7), then EXP, silver and loot; `Bounty`, `BattleSpoils`.
- `Battle.Applied.cs`: the data's effects turned into the battle's, for items, spells and skills alike; `Battle.Items.cs`,
  `Battle.Traps.cs`, `Battle.Actions.cs` (Guard, Evade, Meditate, Run).
- `Battle.Statuses.cs` and `Battle.Reactions.cs`: the elements' statuses and reactions, read from their records
  (`BattleStatus`, `BattleReaction`; `BattleElements` holds the game's).
- `Weather`: what the battle's weather changes, read from the kind's record.
- `Mind/`: the AI: what it may know, its candidates, their scores, its memory.
- `BattleSave`: the battle as a versioned record.

**An action** is asked for by name (`Attack(target)`, `Use(item, target)`, `Guard()` …). The rules first say whether it may
happen and, if not, why, in a value the screen turns into a sentence. Only then is anything rolled or paid. The answer is
the list of events.

**`Statventure.Game/Screens/Battle/`, the show:** the screen's document with its controls; the stage, which plays the events
as beats one after another at the chosen pace and says when it is idle; the log. The rules are always ahead of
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
- **The screen:** against Chromium captures of the old battle's stage view, the 3D part masked.
- **The figures and effects:** scenes against Blender; what moves in the effects isn't checked against Blender.
- **By the user:** the looks and sounds listed below, and how a fight feels.

## Steps

Sizes for one worker: **S** under a day, **M** two to three days, **L** more. "Cloud" marks what a cloud session can do in full
but for the GPU run.

### Wave A: the rules

| Step | What | Size | Needs | Cloud |
| --- | --- | --- | --- | --- |
| **A1** | **Done 2026-12-23.** The oracle's battle modules: formulas, values, turns, blows, effects and items, rewards, the AI, with scripted draws; every function of the old battle checks read and given to a step | M | | yes |
| **A2** | **Done 2026-12-23.** `CombatRules`; `Battle`, `Fighter` and the numbers a fighter fights with | M | A1 | yes |
| **A3** | **Done 2026-12-23.** The turn: meter, forecast, turn start, durations, stuns | M | A2 | yes |
| **A4** | **Done 2026-12-23.** Blows: strike, damage, what saves a life, falls; artifacts' and masterworks' battle side | L | A3 | yes |
| **A5** | **Done 2026-12-23.** Effects and items: potions, poisons, traps, stances, Meditate, Run | L | A4 | yes |
| **A6** | **Done 2026-12-23.** The twelve statuses and twelve reactions, as records | M | A5 | yes |
| **A7** | **The rules: done 2026-12-24.** The weather in battle, as records; **the kinds' numbers as data: done 2027-01-01** (GM5-202), in `world.weather` | S | A5; the kinds' files are GM4's (A5) | yes |
| **A8** | **Done 2026-12-24.** The classes' old effect kinds, as records: passives, skills, guards, duels | L | A5 | yes |
| **A9** | **Done 2026-12-23.** Rewards, defeat, escape | M | A4 | yes |
| A10 | The AI: **done 2026-12-24** | L | A5, A6 | yes |
| **A11** | **The record and the page: done 2026-12-24.** The battle in the save; **the save's own field: done 2027-01-01** (GM6-202) | M | A5, GM4's B3 | yes |

### Wave B: the engine

| Step | What | Size | Needs | Cloud |
| --- | --- | --- | --- | --- |
| **B1** | **Done 2026-12-23.** Bone masks; the battle's state machine; `evade`'s leap | M | | yes |
| B2 | Skinning once per mesh; figures in the shadow maps. Done but for its times on the PC | M | | in part: its times need the PC |
| B3 | The bodies' "battle" detail level (GM2-P20), by the session on the user's PC with its reworked bodies (GM5-191) | M | | no: Blender on the PC |

### Wave C: the screen

| Step | What | Size | Needs | Cloud |
| --- | --- | --- | --- | --- |
| **C1** | **Done 2026-12-23.** Captures of the old battle's stage view in 40 states | S | | yes |
| **C2** | **Done 2026-12-24.** The screen, its controls and pickers, the reaction prompt, the rewards; Dev Mode's combat test; the sheet and the inventory locked | L | A9, C1 | yes |
| **C3** | **Done 2026-12-24.** The log: its sentences, toasts, the history that opens and pins | S | C2 | yes |
| **C4** | **Done 2026-12-24.** The stage: formations, camera, beats, floating numbers, turn list, banners | L | B1, C2 | yes |
| **C5** | **Done 2026-12-24.** The battle's settings: pace, speed, animations | S | C3, C4 | yes |

### Wave D: looks and sounds (each a sample first, approved, then the rest)

| Step | What | Size | Needs | Cloud |
| --- | --- | --- | --- | --- |
| **D1** | **Built 2026-12-24; chosen the same day: A, drawn (GM5-105), and on.** Samples: one blow, one status, one reaction, a fall, on the plain stage | M | C4 | yes; the user judges |
| **D2** | **Done 2026-12-24, approved 2026-12-25.** Hits, criticals, misses, arrows and flasks, Guard, Evade, Meditate, fleeing, traps, the masterworks (five wait for GM7 and GM9); numbers over the body, claws, the fallen where they fell | L | D1 | yes; two clips and the look of the raised are open ("What the answers change", 11 and 12) |
| **D3** | **Done 2026-12-24, approved the same day.** The twelve statuses on the figures and their icons | L | D1 | yes |
| **D4** | **Done 2026-12-24, approved the same day.** The twelve reactions | L | D1 | yes |
| **D5** | **Made and wired 2026-12-24: 87 candidates for 33 sounds, chosen the same day: `a` everywhere (GM5-112), and in the game; four more the same day (GM5-116, GM5-117), 37** | L | C4 | made here, approved by ear on a real device |

### Wave E: the end

E1 the weather's and the statuses' numbers played through in many simulated fights (**first half done 2026-12-25**, with made-up spells; again with GM7's); E2 the costs, on the PC and a weak
card; E3 the end-to-end run with a battle in it (two battles since C5, the looks and sounds of wave D since 2026-12-25; statuses, reactions, the weather and the raised companion with the steps that
bring them, GM5-187); E4 the close.

**At once:** A3, B1. **The longest chain:** A1 → A2 → A3 → A4 → A5 → A9 → C2 → C4 → D1 → D2 to D4 → E.

### Files that take turns

`save.game` (GM4's B3 before A11); `data.pak` (one step at a time runs `make-data-pack.sh`); `Renderer3D.cs`, the skinning and
its shaders (B2, with GM4's B6); `world.weather` (whoever brings the battle's numbers; A7's part is a type of its own).

### What the user approves, beside the questions

The samples (D1), then the statuses, reactions and effects in batches; the sounds; the battle screen.

## The old checks

`old-game/test-client/tests/` has 52 files; 47 of them touch the battle. Step A1 read the ones with GM5's rules function by
function (by the functions' names and the messages of their checks) and gave each to a step. A step that has built its
rules ticks (✓) its functions here, where they stand for it. A check a decision overrules says so.

| File | Function | For |
| --- | --- | --- |
| `potion-rework` | `checkPotionsInBattle` (36 checks), `checkPoisons` (14) | A5 ✓; barrier and debuffs by GM5-6, GM5-8 |
| | `checkIngredientDrops` | A9 ✓ |
| | `checkAssimilator`, `checkAlchemyClasses` | GM8 (their effect kinds A8, done) |
| | `checkAlchemySaves`: the active buff in a saved battle | A11 ✓ (`BattleStatePlayTests`), in the save ✓ (`GameSessionBattleTests`); the rest GM6 |
| | `checkAlchemyContent`, `checkApothecaryShop`, `checkRecipeOffers`, `checkBrewing`, `checkForaging`, `checkCollectQuests` | GM6, GM11 |
| `trap` | the whole file | A5 ✓ (what classes add: GM8); the picker's trap count C2 |
| `shop-rework` | `checkNewTraps`, `checkDoctorsOrdersHealing` | A5 ✓, A4 |
| | the other seven | GM6 |
| `enemy-healing` | enemies healed at a fifth, rounding, items, artifacts, life-steal, regeneration | A4, A5, A10 ✓ |
| | class skills | A8, GM8; phases: GM9 |
| `small-changes` | `runTargetHighlightChecks` | C4 ✓ (marker, ring and plate); its checks of the classic view fell away (GM5-1) |
| | `runDragonbloodDropChecks` | GM9; the others done in GM1 to GM3 |
| `bloody-mary` | the combat part (crits against a kind of foe, the Blood ward) | A4, A10 ✓; the shop GM6 |
| `new-masterworks` | `checkSparklingEnemies`, `checkSparklingRewards`, `checkTreasureSeeker` (battle silver) | A9 ✓; the mark on the figure C4 ✓ (the old motes and the golden name); the golden light: D2 ✓ |
| | `checkMoneyshot`, `checkNobleHero`, `checkHexbaneCoat` | A4; a spell's reflection with GM7 |
| | `checkSparklingChance`, `checkSparklingEncounterScreen` | GM4, GM9 |
| | `checkLament`, `checkShadowCrystal` | GM7, GM9 |
| `artifact-rework` | `checkArtifactWeaponHits`, `checkArtifactDamageAndDefense`, `checkArtifactStrikes`, `checkMasterworkArtifacts` (the golem) | A4 |
| | `checkArtifactTurnsAndBattleStart` | A3 |
| | `checkArtifactFallsAndRewards`, `checkArtifactDrops` | A4 (falls, by GM5-7), A9 ✓ |
| | `checkArtifactSpellsAndHealing` | A4 (healing); spells GM7 |
| | the other four | done in GM3 |
| `masterwork-elementals` | `runTidepiercerChecks`, `runFirstCometChecks`, `runPeaceAndBalanceChecks`, `runKugelblitzChecks`, `runAvalancheChecks` | A4; the turn meter A3 |
| | items, runes; drops | done in GM3; GM9 |
| `party-loot` | `lootTrial`, `strikeDamage` | A9 ✓, A4; the two classes that double drops GM8 |
| `new-races` | `checkNaturalClaws` | A4; the rest done in GM2 |
| `adventure-improvements` | `runCombatRewardChecks` | A9 ✓ (rewards paid once), A5 ✓ (the 5 % floor of an escape), C2 |
| `settings-companions` | the pace's times, animations off, boss phases without animations | C5 ✓; GM9; the rest done in GM2, GM3 |
| `companions` | a companion in a battle, its HP and Mana after it, the save | A9 ✓, A11 ✓ (in the battle's record); the rest GM11 |
| `combat-lifecycle` | the forecast changes nothing; death and expiry in it | A3; its cache checks fall away (no such cache) |
| | a battle saved and opened again | A11 ✓ (`BattleStatePlayTests`, `BattleReopenTests`), in the save ✓ (`GameSessionBattleTests`, `battle_runs`) |
| `combat-performance` | every enemy acts, no preview changes anything, each choice under a second | A10, again in GM9 with the enemies |
| `critical` | the whole file | none: it tests rules the old game replaced |
| `masterwork-rarity` | the whole file | done in GM3 |

| Files not read by function, whole for a later milestone | For |
| --- | --- |
| `companion-class-features`, `class-revisions`, `newc` | GM8 (their effect kinds A8, done) |
| `talos-edge` | GM8, GM13 |
| `shop` | GM6 |
| `map`, `map-rework`, `map-speed`, `new-areas` | GM4, GM10 |
| `guild`, `guild-rework`, `guild-rematches`, `guild-information`, `regional-guild` | GM11, GM14 |
| `cinder-bosses`, `cinder-cinematic`, `coast-lich-bosses`, `saffron-boss`, `gaian-boss`, `talos-boss`, `talos-cinematic`, `juila`, `zik-lun`, `nygheir`, `jiruan-rework`, `anatemis`, `anatemis-drops` | GM13, GM14 |
| `limitless` | GM16 |
| `music` | GM4 |

## Not verified by anyone

- The faults marked "read" in the table (21, 23, 24).
- The old checks' table is by function names and messages: a step reads the functions it takes.
- The scenes of step A1 run the old scripts in Node, not in the old game's Chromium.
- The weather's and the statuses' numbers against real spells (GM7), classes (GM8) and enemies (GM9).
- The sizes of the steps.

## How it works

Each step adds its part here.

### Step A1: the oracle's battle modules (2026-12-23)

Eight modules of the old game's oracle (`Tools/OldGameOracle/modules/battle-*.cjs`), all in plain Node, no Electron, their
results in `Tests/Statventure.Game.Tests/Reference/old-game/battle-*.json`:
`Tools/Scripts/make-old-game-references.sh battle-values …`, all eight in about 40 seconds.

| Module | Cases | What | For |
| --- | --- | --- | --- |
| `battle-formulas` | 1,247 | every formula of `combat-engine.js` over grids and random numbers; the turn meter with rosters | A2, A3 |
| `battle-values` | 400 | battles of random fighters: attributes, Armor, Evasion, maxima, AP, resistances, each weapon's numbers | A2 |
| `battle-turns` | 142 | scenes in which turns only pass: effects that run out, stuns, burns, the forecast before each turn; since A3 also 80 with a turn's start of everything at once | A3 |
| `battle-blows` | 270 | each weapon, armour, shield, race, stance, artifact and masterwork in a scene of its own; 60 random fights | A4 |
| `battle-items` | 216 | each consumable used, used twice on another, thrown at a boss; pairs of traps; stances, Meditate, Run; what is refused | A5 |
| `battle-rewards` | 140 | experience, silver, loot, ingredients, artifacts, Sparkling and Empowered enemies, a lost battle | A9 |
| `battle-ai-ranking` | 401 | `combat-ai.js`: what a fighter is after, the order of its choices, what it remembers | A10 |
| `battle-ai-fights` | 60 | whole fights the old judgement plays on both sides, each choice with its score | A10 |

**A scene** (`shared/battle/scene.cjs`, its form in its head comment) is a party, enemies, a seed and a list of actions, all
plain data. Its result has for each action whether it was allowed, **the draws it took**, whose turn it is and the AP left,
the log's lines, and of each fighter only the fields that changed. The port plays the same scene, is fed the same draws
one after another and must take as many. The draws are thousandths, so a file can be read by eye.

- **One thing per scene**, so a mended rule moves only its own scenes. A step that builds a mended rule names in its test the
  scenes that differ, the fault's number and the new numbers.
- **No classes and no spells** in any scene: those are A8's and GM7's own modules. The enemies are made up, not the old
  game's files (GM9).
- **What a scene leaves out:** the page isn't drawn after each action. The results are the same with it, byte for byte
  (checked on three modules), eight times as slow.
- **Checked:** two runs give the same bytes; the scenes played in the opposite order give the same results, so none leaks
  into the next. `OldGameReferenceTests` fails when an old file they read changes. The rules' own tests come with A2 to A10.
- `load.cjs` runs the old scripts in a context with a plain global object where Node has it (22.8 on), four times as fast.

### Step A2: the formulas and a fighter's numbers (2026-12-23)

In `Game/Statventure.Game.Data/Battles/`, a library of plain functions and state: nothing drawn, no clock, no screen.

- `CombatRules`: the old `combat-engine.js`'s formulas, and an enemy's hide by its level. The Crit Rating's curve and a
  critical hit's factor were already in `CritRules` (the shop shows them), the levels in `Levelling`. The crit momentum's
  steps are found by the old forty halvings, each kept once found.
- `Fighter`: an id, a name, a side, the sheet (its HP and Mana are the battle's), a stance, `FighterTraits` for what an
  enemy's file says beside the sheet (own resistances, own Armor, a natural weapon, larger maxima), and `TimedTotals`.
  A fighter is made of values, so `Battle.Copy()` gives a battle to try something on, apart from the real one (GM5-P6).
- `TimedTotals`: what the timed effects on a fighter add up to, as `RaceTotals` is for a race. The effects themselves, their
  durations and where they come from are A3's and A5's, which fill it.
- `Battle`: who fights. Starting one gives enemies without armour their hide, then fixes everybody's maximum HP and Mana,
  one after another in the old order, and fills the enemies.
- `Battle.ValuesOf(fighter)`: attributes, Armor, Evasion and maxima, computed when asked. The sheet's own rules
  (`ActorRules`) do the first steps through their seam for a battle (`IBattleSheet`, one for each fighter, GM5-P7); then come
  the Lamia's envy, the gear, the percentages, the stance, the flat amounts and the caps. `ResistanceOf`, `ActionPointsOf`,
  `LoadoutOf` (what it strikes with) and `NumbersOf` (a weapon's Accuracy, crit and power in its hand) go with it.
- **GM5-5:** `NumbersOf` starts from the fighter's numbers in the battle for every weapon. The old game took a held or natural
  weapon's from the sheet. Until the classes' auras come (A8), only the Lamia's envy shows the difference.

**Left out, each where it belongs:** auras, party and enemy passives, class totals (A8); the potions' wards by element (A5); a
blow's several elements and a rune's share (A4); what stuns, roots and traps take off the AP, the Rallying Banner Pin's
and the Banner of Kings' start (A3).

**Checked** (`CombatRulesTests`, `FighterValuesTests`): every formula on the old module's cases; every number of the 1,469 fighters
in the old game's 400 battles, to the last bit. Where a held weapon now counts more than the old one's, the test takes
the sheet's attributes to show that nothing else differs. By hand: what those battles don't reach. 105 broken rules tried,
100 noticed; the other five can't change a result (chances are whole numbers, no item lowers Evasion by a flat amount).

### Step A3: the turn (2026-12-23)

In the same folder. A battle now goes from turn to turn by itself; what a fighter does in its turn comes with A4 and A5.

- **`Battle.Start()`, `EndTurn()`** each return the list of what happened (`BattleEvent`, GM5-P2): turns begun, lost and
  ended, HP and Mana restored or lost and by what (`Cause`: an item, an effect, a race, nature), barriers, effects begun,
  ended and cured, falls, summons that go home. The log's sentences are made from it (C2).
- **`TurnMeter`**: who is next, the old way: the meters fill by Speed, the first at 1,000 acts, 1,000 come off.
  `PushMeter` moves one forward or back, never past the next turn.
- **A turn's start, in the old order:** cover ends, Second Wind, the race's own healing, effects that begin now, poison,
  burns, delayed losses, regeneration, the artifacts' healing, a Cleansing Bead's draw, what is over ends, then the AP
  and what roots, a stagger, a spell or traps take off them, all of it together (GM7-98). Falling anywhere in it is the end of it (GM5-7).
- **`TimedEffect`**: a key (the same key replaces), a name, what it does (`BattleEffect`, a closed list in code) and the
  number of the bearer's own turn at whose start it ends. The data's effects are turned into these where they are applied
  (A5, GM7, GM8).
- **How long it lasts (GM5-16): `Battle.EndsAfter`,** the one place that counts. A turn in which it is put on the bearer counts
  as the first. What strikes, heals, stuns or gives AP as a turn starts does it that many times. Nothing ends more than 1,000 turns
  from now (`Battle.TurnIn`, as in a save; a skill's and a set weather's turns too), whatever a mod writes.
- **`Put`** refuses what immunity refuses, keeps a longer stun, and asks one question for "is this harmful?" (fault 9).
- **`Heal`, `RestoreMana`, `Lose`** are the only ways to change HP and Mana. Every healing takes the bonuses and penalties (fault
  10), nobody fallen is healed (3), whatever kills is the same fall (5). Each barrier has its own end, and the one that ends
  first is used up first (11, 12).
- **`Forecast(10)`** (GM5-17) plays the coming turns on a copy with the real rules, every chance held at "no".
- **A battle can't stand still** (fault 19): if nobody who could act has any Speed, all count as equally quick.

**Left out, each where it belongs:** an Undead's save when it falls, which artifacts count when a blow lands (A4); how an
effect is made from an item (A5); the weather's end (A7); auras and the classes' turn starts (A8); what a fall earns,
victory and defeat (A9).

**Checked** (`OldTurnsTests`): the old game's 142 battles in which turns only pass, played again with the same draws, more than
1,500 turns: after each, every fighter's HP, Mana, meter, effects and barriers, the AP, the number of draws, and the old
log's lines, rebuilt from the events. Where the port differs on purpose the test names the reason. The old forecast isn't
the measure: the port's is held to the turns that then really came, which the old one missed in more than 30 cases.
By hand (`BattleTurnsTests`): each mended rule and the edges. 147 broken rules
tried, 145 noticed; the other two change no result (a list emptied to save memory, and how an empty forecast is given).

### Step A4: the blows (2026-12-23)

In the same folder. The one whose turn it is can now attack, and everything a blow sets off happens with it.

- **`Battle.WhyNotAttack(target)`** says why an attack can't be done (a `Refusal`: not its turn, an answer is waited for, no
  target, too few AP) or nothing. **`Attack(target)`** does it: a strike with the first weapon, then one with the off hand's
  at a quarter if both stand. A refused one throws and has drawn and changed nothing (fault 18).
- **`OutlookOf(attacker, target)`**: each strike's chances and its damage, critical or not. It is computed by the same
  functions as the blow (GM5-P5), so the numbers shown and the AI's are what comes.
- **A hit** (`Hit`, `Battle.Damage.cs`): its power, elements, kind and striker. `AmountOf` turns it into damage: the
  striker's bonuses, Armor and resistance, then what makes the target take more or less, at least 1 if anything gets
  through (fault 13). A rune's element does its share against its own resistance. A splash, an echo and Arrowtip Rain are
  shares of the blow, with the attacker's bonuses in them once (GM5-9).
- **`Soak`** (`Battle.Health.cs`) is where all damage arrives: a Connected Balancer's allies take their part, a Warding
  Cord softens an enemy's first, barriers soak, then what saves a life (Second Chance Locket, Tough-Out, Undying Draught,
  Phoenix Tonic, in this order), then HP, then what is worn answers. All healing is shared by a Balancer too (fault 27).
- **`Settle`** (`Battle.Falls.cs`) is the one rule for a fall (GM5-7): an Undead's save, the fall once, the enemies' Battle Hymn
  Chime and Soulharvest Sickle, a Phoenix Plume. Nothing strikes the fallen, and they strike nobody (faults 7, 20). Who
  falls in their own turn loses it at once: the next one's begins.
- **What worn things do by themselves** (`Battle.Gear.cs`): Warden's Bell, Royal Trident, Avalanche, the Seventh Cycle's
  charges, Titanfall's golem, Rootbark's seasons (none turns for a fallen wearer), and the Greater Hellish Rebuke. A hero's Rebuke asks first:
  `ReactionOffered` is told, `Battle.Waiting` holds the question, and until `Answer(use)` nobody can act. Others decide by
  the old rule.
- **`FighterTally`**: what a fighter counts from blow to blow, immutable, so a copy of the battle has its own.
- **A marked enemy pays more through its whole next turn** (Kugelblitz, fault 25), and no armour heals an Undead (26).

**Seams for later steps:** `BattleRules.Creature` (who comes when a creature is called: the enemy files are GM9's; until then
Titanfall's golem doesn't come and isn't used up) and `BattleRules.Classes` (Bloody Mary against monsters asks the fighter's
kit; step A8, the classes themselves are GM8's).

**Left out, each where it belongs:** traps and potions (A5), classes and guards who step between (A8), what a fall earns,
victory and defeat (A9), spells (GM7: `SpellPowerPercent` and `SpellCostPercent` are there for them), the bosses' rules
(GM13), counting attacks for class unlocks (GM8), an exotic item's glow (C2).

**Checked** (`OldBlowsTests`): the old game's 270 fights of the module `battle-blows` with the old draws, about 6,900 actions
compared one by one: HP, Mana, meter, turns, barriers, damage taken and its elements, the counters, the effects, the AP, the number
of draws, and the log's lines as far as they are the blows'. 258 fights agree to their end. 12 part from the old game on
purpose, and the test counts them by reason: GM5-5 (2), GM5-16 (4), a fallen one's spikes (5), the golem (1). In the same fights
over 3,000 blows did what `OutlookOf` had said just before.
By hand (`BattleBlowsTests`): each mended rule, and what those fights never show. 127 broken rules
tried, 124 noticed. The other three can't show yet: a hit on somebody already down and one on the hitter's own side come only
with GM7's spells, and no fighter can have two wards against spells at once.

**The Bloodmoon Chalice** (GM5-18, built the same day): `Battle.Drink` after every hit of its bearer's on an enemy, a splash, a second
strike, an Arrowtip Rain's share and Keening's echo among them, each its own sip, rounded down. The old scenes don't mix it with any
of these, so none parts from the port by it. By hand: `AChaliceDrinksWhateverItsBearerDoes`; six broken rules tried, all noticed.

### Step A5: items, traps, stances (2026-12-23)

In the same folder. The one whose turn it is can now also use what it carries, guard, evade, meditate and try to run.

- **`Battle.WhyNotUse(item, target)`, `Use(item, target)`** (`Battle.Items.cs`): an item by its id, for 1 AP; one copy is used
  up. New reasons in `Refusal`: not carried, not for a battle (camping supplies, a weapon, an ingredient), too many traps. The
  first reason in this order is told: an answer is waited for, not its turn, not carried, not for a battle, no target, too many
  traps, too few AP. A refused one throws and has drawn and changed nothing (fault 18).
- **`Battle.Applied.cs` turns the data's effects into the battle's** (`BattleEffect`), for whoever each is for, and nowhere
  else: spells (GM7), class skills (A8) and the Assimilator (GM8) take the same way with their own `Source` (the key, the name
  shown, whether it does half). What lasts is keyed `item:<id>`, so the same potion again starts its turns anew and another one adds up.
- **A poison** strikes one enemy, or every one who can act if any part of it is for all. A boss (`FighterTraits.Boss`) gets
  half of every number, rounded up away from 0, for half the turns, 1 at the least; the AP a toxin takes stay 2 (GM5-193). (The old game left a few
  numbers whole that no shipped poison has: a share of healing, of regeneration, what follows an effect. Here all are halved.)
- **What harms is one question** (`BattleEffect.Harmful`): a cure, an immunity and Panacea ask it (faults 8, 9). Whoever can't have
  an effect says so (`EffectRefused`, `LossRefused`), Tripwire's and Gravity Well's loss too (GM5-24). What takes everything away
  (`Cure.Everything`) also gives back the Action Points that wait to be taken off (GM5-22, `LossesLifted`).
- **Durations are whole turns of the bearer (GM5-16):** a potion handed to an ally, or a poison on an enemy, no longer ends as the
  last of its turns begins. A Draught of Haste gives its AP three times, not twice.
- **Traps** (`Battle.Traps.cs`) wait on their bearer as an effect no turn ends. A side has as many as the one who lays one may
  (`TrapLimitOf`: 1, and what artifacts and races add), two of the same kind on one bearer too (GM5-23: `trap:<kind>`,
  `trap:<kind>:2`). They go off after a strike, hit or miss, each once and one of a kind at a time:

| Trap | Set off by | Does |
| --- | --- | --- |
| Spring | melee on anyone of the side (the target's own first) | damage through Armor |
| Sentry | any attack or spell on its bearer | damage through Armor |
| Tripwire | melee on its bearer | 2 AP off the attacker's next turn (GM5-193; 1 before) |
| Weighted Net | melee on its bearer | a stun of one turn |
| Smoke | any attack or spell on its bearer | +20 % Evasion for the side until the bearer's next turn |
| Gravity Well | any attack or spell on its bearer | 2 AP off every enemy's next turn |
| Frost Glyph | a spell on its bearer, one a barrier soaks too | −25 % Speed for two turns |
| Spell Rune | a shot or a spell that hurts its bearer, before it lands | a tenth goes back, the rest lands |

- **The fallen's traps stay still** (GM5-7): in the old game a Spring and a Sentry Trap bit for a bearer the blow had just
  felled. A trap whose attacker has just fallen is used up and does nothing more to them.
- **`OutlookOf` knows a Spell Rune Trap** (fault 24): the number shown is what lands.
- **`Guard()`, `Evade()`** (2 AP), **`Meditate()`** (4 AP), **`Run()`** (1 AP), each with its `WhyNot…` (`Battle.Actions.cs`).
  They may do nothing, and so may a potion (GM5-10). `Run` is one draw against `EscapeChanceOf`, by the quickest living foe;
  if it succeeds the battle is over, escaped (step A9).

**Seams for later steps:** `WhyNotAct` and `Pay` (`Battle.Blows.cs`) are where every action asks and pays: what a class or a
spell forbids goes there (A8, GM7). An item kept by chance is `Roll(0)` in `Use`, drawn already (GM8). `WhyNotUse` says "not for a
battle" to an ingredient until the Assimilator can eat it (GM8). `SpellsMissPercent`, `SpellPowerPercent` and
`SpellCostPercent` are read by GM7. What classes add to traps (damage, Armor Pierce, going off twice, one more) is GM8's.
`FighterTraits.Empowered` and `Boss` are set by whoever makes enemies (GM9).

**Checked** (`OldItemsTests`): the old game's 216 fights of the module `battle-items` with the old draws: 4,120 actions, 245 items,
47 refusals, and 216 looks at a fighter's numbers with what it drank or suffered. Compared are the pack, HP, Mana, meter, turns, barriers, what
waits to be taken off, every effect with its end, the AP, the number of draws and the log's lines. 193 fights agree to their end. 23
part from the old game on purpose and are counted by reason: an effect that lasts its whole turns (21), a healing bonus that counts
for all healing (2).
By hand (`BattleItemsTests`): each mended rule with the old answer beside it, every trap by blow, shot, miss and spell, every
kind of effect an item can have, those only a mod brews too. 237 broken rules tried, 234 noticed. The other three can't show
yet: a trap that would go off for its own side, which nobody can strike before GM7's spells.

**The old checks this covers:** `potion-rework` `checkPotionsInBattle` (its part in battle; outside battle it is GM6's) and
`checkPoisons`; `trap` whole (what classes add is GM8's, the picker's count C2's); `shop-rework` `checkNewTraps` (prices and stock are
GM6's); `enemy-healing`: items.

### Step A6: statuses and reactions (2026-12-23)

In the same folder. New for the port, so no old answer beside it; `Docs/Port-Tasks/12_Spell_Rework/Element-Statuses.md` is the
rule. No spell brings them yet (GM7): the tests call what a cast will call.

- **Two kinds of record**, each entry's name its id, for mods to change or add as every other: `battle.status`
  (`data/battle/statuses`, 13: the twelve and Frozen) and `battle.reaction` (`data/battle/reactions`, 12). A record says which
  of the things the rules know it does, and how much: a status's percentages per stack are the data's own effects (`Effect`; only the
  19 kinds that do nothing but change a number, `BattleStatus.Kinds`), beside them HP each turn, Action Points, a stun, being held
  fast, what it becomes, its respite. What each of these means is code. **`BattleElements`** holds both by id, in their order:
  `Load` refuses an entry that names a status there isn't, `Read` leaves out only that one and what names it.
  `BattleRules.Elements` hands them to a battle; without them it has none.
- **A status is one lasting effect** (`BattleEffect.Status`: id, stacks, strength, the HP it takes or gives a turn), so
  immunity, cures, durations and the forecast hold for it as for every other. What it changes is in its `Parts`, which every rule reads
  as if they were on the fighter itself (`BattleEffect.Of<T>`). One of a kind per fighter, whoever put it on: `status:<id>`.
- **What the spell says** (`StatusChance`): chance, turns, stacks, strength (SP14's Effect strength, a factor on every number), its
  share of the hit or the healing. Frozen lasts 1 turn and Shocked until it is paid, unless the spell names turns of its own (Frozen Tomb's 2; GM7's step A8).
- **Two of the same** (`Joined`, the one place): stacks add up to the most there can be, the strongest counts for all, and the later
  end stays. Of what doesn't stack the larger replaces the smaller, with its own turns; of two alike the longer one stays (GM5-8).
- **Who can't have one** (`Withstands`): whoever resists its element by 100 or more, by race, gear, artifacts or elixir (Exposed
  doesn't open that), but a status that does good comes all the same (Blessed, GM5-29); whoever nothing harmful holds on; for
  Shocked and Frozen whoever stands fast; whoever a `StatusWard` that names it guards. They say so (`EffectRefused`). On one who stands fast the third Chill stays a Chill of three stacks.
- **A turn's start** (`SufferStatuses`), after burns and poisons and before the healing that lasts: Burning and Bleeding in the order
  they came, then Blessed. What they take meets barriers but no resistance: the hit has met it (GM5-9); what its bearer always takes less or more of any damage counts (GM7-77). The kill is its caster's
  (GM5-7), and the caster drinks half of what Bleeding took. Shocked goes with the Action Points it costs (`EndShocks`), so
  it waits through a turn that is lost, as roots do.
- **Frozen** comes as the third Chill does and takes the Chill's place. The bearer loses its next turn; as that starts, Frozen ends and "Thawed"
  keeps Chill off through the next turn it can act in (GM5-35): a turn it loses, to another stun too, moves the respite's end on by
  one (`StretchRespites`, `StatusWard.LostTurnsDontCount`; the event of its coming still has the end before that). Cured or melted before that, it has its turn and no respite.
- **Rooted**: `WhyNotRun` says `Refusal.HeldFast`. Only the one who is Rooted can't try; another of the side can, for all.
- **A spell strikes** (`StrikeWith(hit, targets, touch)`), one target after another:
  1. the reactions of the spell's element with what the target bore **as the spell began** (so a gust doesn't meet the fire it has
     just spread), each told (`ElementsReacted`);
  2. the hit, its power larger by their percentages, against the target as it still is; a spell without power hits nobody and sets off
     no trap;
  3. what each reaction does, in the reactions' order (`Follow`): the rest is dealt (Exsanguinate the Bleeding's, Steam the Burning's, GM5-157; it heals nobody by half, GM5-41; a Bloodmoon
     Chalice drinks of it, GM5-18), the statuses spread, then end; Action Points, what
     it leaves, the certain status, the others struck, the caster healed;
  4. the spell's own statuses in the order it names them. Flash Freeze comes here, with the Chill that takes hold.

  A caster who falls by their own spell does nothing more.
- **Draws (GM5-P4):** one for each status the spell names, on each target that still stands, after its hit and reactions, also at 0
  and 100 % and where it can't take hold; none by a reaction, and none at a turn's start.
- **"The hit", "the damage", "the damage dealt"** are the HP it cost, as for a splash and a life-steal. All a reaction does is the doing of whoever set
  it off, the kills too. An arc of Electrocute is a spell's hit on whom it strikes: their resistance counts, the caster's bonuses not
  again, their traps go off; it sets off no reaction. Neither do blows, what statuses take, or what worn things cast.
- **A spell helps** (`HelpWith`): it ends what its element ends on allies (Water Burning, Holy Hexed and Withered), then heals, then
  brings its statuses, one draw each. Blessed's share is of the healing's size, not of what was missing.
- **`OutlookOf(hit, target, touch)`** (`SpellOutlook`): the damage with its reactions and without what a Spell Rune turns back, the reactions,
  and each status's chance (0 where the target can't have it), by the same functions, without a draw or a change.

**Seams for later steps:** GM7's casting pays, rolls whether it hits, then calls `StrikeWith` or `HelpWith` from inside its own action
(`Happened`) and needs a `CauseKind` of its own. `SpellTouch.ReactionStrength` is the factor on what a caster's reactions do (the
Catalyst's, a doubled Resonance). A ward against single statuses is `BattleEffect.StatusWard`; "certain, and nothing keeps it off" is
`StatusChance.Unpreventable`. What renews, moves or copies statuses isn't there. Counters read `ElementsReacted` (GM8). A11 saves a
status as id, stacks, strength, amount, end and who put it on, its `Parts` are made again from the record; a `StatusWard` with
`LostTurnsDontCount`. C2 hands
`BattleElements.Load(files)` to `BattleRules`. The records have no words for a tooltip yet (C2, C4). The AI (A10) asks `OutlookOf`.

**Checked** by hand, a hero on an enemy and an enemy on a hero (`BattleStatusesTests`, `BattleReactionsTests`): every number of the list,
every pair of element and status (156), who can't have what, the order at a turn's start, the draws. `BattleElementsRecordTests` holds the
25 records to the approved list, line by line. 218 broken rules tried, all noticed. The old scenes answer as before.
The folder `data/battle` gives the editor's list a row: `list-marks` is 1100 px tall now, and seven more pictures were captured again.

### Step A7: the weather in battle (2026-12-24)

Rules only, in `Battles/`. A battle can have a weather: everybody in it feels it, and what it does is data.

- **`WeatherInBattle`** (record `battle.weather`, version 1, a part without a folder of its own): `spellDamage` (element → percent), `everySpellDamage` (percent for all),
  `effects` (the same effect records a status has: they only change numbers). A check refuses an unknown element, less than −100 % and an effect that does more than change a number.
- **`BattleWeather(Id, Name, Does)`**, with `By` and `Ends` if somebody set it. `new Battle(rules, fighters, random, weather)`; without one there is none (a cave, a house: WX17).
  `Battle.Weather` is what somebody set, else the place's own.
- **It belongs to the battle, not to the fighters** (GM5-P9): whoever's numbers are asked for gets the weather's part with them. So a summon that comes later has it (fault 14), nothing is
  left behind when it ends, no immunity keeps it off, no cure takes it away. Its percentages add to the others of their sort (Accuracy, Speed, Dexterity, healing, spells' cost and failing), as the
  old Control Weather's did. The maxima of HP and Mana are fixed without it, for a summon too.
- **A spell's damage** gets a factor of its own, after every other bonus and what the target takes (GM5-P10): 1 + percent / 100; with two elements the better one counts. It is in it once: a status's damage, a share that
  spreads (Electrocute) and a spell the Hexbane Coat sends back are not raised again. Rounded as all else (GM5-P8): 100 with +15 % is 114, since the product is 114.99999999999999. Damage nothing can lower is raised, never lowered.
- **What counts as a spell:** whatever strikes as one today: a class skill's spell damage, the Starfall Orb's star, Rootbark's autumn. Not a weapon with an element, nor what answers a blow (Greater Hellish Rebuke).
- **Set by somebody** (`Battle.SetWeather`, for GM7's Control Weather): for so many of the setter's own whole turns (GM5-16), over the place's own; then the place's own is back.
- **It outlives its setter** (GM5-153, `Battle.HandOnWeather`): as they fall or go home, the first of their side who stands (one who can act before a thing that can't) counts on, for as many whole turns as were left; so what is shown doesn't jump. If that one
  falls too, the next does. `By` is therefore whoever's turns count, not who made it. One raised later doesn't take it back; one whose last turn is just over ends at once; with nobody left on that side the battle is over. No rule covered it (a lasting effect is counted by its
  *bearer*, whom the caster's fall doesn't touch; a weather has none); the nearest is a poison that goes on to another "for the turns it had left" (`Spread`). GM5-192 asks.
- **How long it lasts** is `Battle.WeatherTurnsLeft`, whole turns; `null` for the place's own.
- **The log:** "You change the weather to Heavy Rain with Control Weather."; as its turns are over "The Heavy Rain passes." (GM5-155). The form suits 22 of the 23 names, all things that can pass; "Clear" isn't one: `BattleWeather.Called` says "the Clear Weather", so "The Clear Weather passes." A name
  with its own article or somebody's name keeps it ("The Long Night passes."). Not told: the end where the place's own weather is the same and goes on; one that another takes the place of ("You change the weather to Hail …" says it); the place's own at the start.
- **The words beside the header** say for how long, as their last line, if somebody made it (GM5-177): "2 turns left", "1 turn left", "Less than 1 turn left" (it is over as the next one begins); not who, and not whose turns.
- **How the others choose** (A10) counts it by itself, as it tries the real rules: in a Gale a shot is worth less, in an all-weapons Sandstorm every blow is.

**The 23 kinds' numbers** (GM5-13's table) are in the kinds' files (`Assets/World/world/weather/`, field `inBattle`) since 2027-01-01; `TestWeatherInBattle.cs` reads them.

**Seams for later steps:**

| For | What |
| --- | --- |
| The numbers as data | done 2027-01-01 (GM5-202): "The weather's numbers as data" |
| A11 | done: `battle.weather-state` keeps the place's kind by id, and if somebody set one, its kind, `By` and `Ends`; what a kind does is asked of `BattleRules.Weathers` |
| GM7 | a spell's damage has the weather by itself (`HitKind.Spell`); its cost: `Total<BattleEffect.SpellCostPercent>(caster)`, its failing: `Total<BattleEffect.SpellsMissPercent>(target)`, both hold the weather's part; whether a helpful spell can fail in a Mana Storm is GM7's to ask. Control Weather calls `SetWeather`. `Judgement.Change` compares only what fighters bear, so changing the weather is worth nothing to an enemy until GM7 says what. A lost blow is judged already: 2 AP gone is one attack of two (`NextTurn` plays the real turn's start) |

**Checked.** `BattleWeatherTests` (35): each of the 23 kinds' numbers by hand, both ways (hero on enemy, enemy on hero), a summon that comes later, the maxima, two weathers one after the other, the setter's fall, a copy of the battle, the
enemies' choice. `WeatherInBattleRecordTests` (3), the record's layout and fixtures. 77 broken rules tried: one fell away with code that did nothing, 75 noticed; one changes no answer (a barrier's percent
where nobody bears it: a weather can't have one).

**The user's answers built (2026-12-25).** `BattleWeatherTests` with who counts on, to the turn (four ways to go, two falls in a row, an inert thing beside, the setter's last turn just over); `BattleStoryTests.EveryWeatherPassesInAWord` with all 23 sentences; `BattleWeatherScreenTests` with the last
line, in every size of window. 25 rules broken in the library: 21 noticed, the other 4 by tests made stricter; 12 more by hand in the page's texts, the log and the three records: all noticed.

**Looked at a second time (2026-12-25).** The rules hold (the 23 kinds one by one against GM5-13's table, GM5-P8 to P10, GM5-16, fault 14, WX17); no library code changed. The tests had holes: of 16 more rules broken 13 went
unnoticed; nine tests more notice all 16. A Mana Storm's +30 % already acts; that one in twenty of the spells fails, and any weather's change of a spell's cost, is read by nothing until GM7 casts spells.

### Step A8: what classes are made of (2026-12-24)

In the same folder and in `Classes/` and `Effects/`. The old classes aren't ported (GP-1); every effect kind one of them has in a
battle is, as records, with the battle's side of each. GM8 writes its classes as data out of these. Rules only: no window, no
class file, no text.

**What a class consists of** (`Classes/`, all records with help texts for the editor):

- **A passive** (`ClassPassive`, `class.passive`): what stands as long as its bearer has it (`StandingEffect`s) and what it does
  at a moment (`ClassTrigger`s).
- **A standing effect** (`class.standing`) is an effect with three things around it: *whom it reaches* (the bearer, its whole
  side, its side without it, all enemies, enemies of a lower level, its side's summons), *of which races*, and *while what holds*
  (`EffectCondition`, `class.condition`: worn armour, held weapon, a fencer's hands, an enemy's race, how many enemies, alone, low
  HP, a stance, artifacts worn, a place or a time). About 40 old kinds are such a wrapper around another one
  (`party-…`, `allied-…`, `conditional-…`, `fencer-…`, `daylight-…`), so they have no kind of their own here.
- **A trigger** (`class.trigger`): when (used, a hit, a critical hit, an attack is over, the end; the battle's start, a kill, any
  enemy's fall, a summon's fall, HP below a share), and which effects on whom, as an item's are written (`AppliedEffect`).
- **A skill** (`ClassSkill`, `class.skill`; version 2: whether what it put on others ends with its user): whom the user picks, its costs (AP, a share of Mana or HP, Ki, silver, an item),
  what it needs (Blood Supplies, the target's race, a condition), how often (a battle, a turn, days of rest), a die that must
  show its highest number, how long it runs (turns, more of them by an attribute, or attacks with a weapon of a type), what
  stands while it runs and what it does at its moments. It is not mixed up with the figures' `ClassSkill` of an editor list.
- **`ClassKit`** (no record) is what one fighter has of all that: levels, passives, skills, Blood Supplies, what rests. The
  battle asks for it once as it takes a fighter in (`BattleRules.Classes`, a function GM8 gives; empty until then).
- **The effect union is version 4** with 89 new kinds: `Effects/ClassEffects.cs` (154–220, what stands) and `SkillEffects.cs`
  (221–242, what acts once or is put on somebody for some turns); step A10 added two more, 243 and 244 (`MindEffects.cs`). The data files carry the new version,
  nothing else in them changed.

**What the battle does with it:**

- **One place asks** (`ClassEffects<T>` and `ClassTotal<T>`, Battle.Classes.cs): all effects of a kind that reach a fighter now: its
  own passives' and running skills', those of others who stand, in the battle's order, then what is held on it
  (`BattleEffect.Held`). Conditions are asked at that moment; an aura ends with its bearer's fall.
- **Numbers:** `ClassFold` makes the totals the sheet reads (`SheetContext.Classes`), `Battle.Values.cs` adds what only counts in a
  battle; a blow's share is in Battle.ClassHits.cs. GM5-5 holds: a bonus counts for each held weapon it fits (`WeaponFit`).
- **Who can be chosen** (`OpponentsOf`, Battle.Guards.cs): not one its summon hides; in a duel only the partner, whom nobody else can
  choose. **Who is struck** (`Redirected`): a taunt first, then whoever guards the one meant, then somebody who steps in by chance. The
  draws come only when the attack surely happens (fault 18). `SteppedIn` tells of it.
- **Skills** (Battle.Skills.cs): `WhyNotUseSkill(id, target, foretelling)`, `UseSkill(…)`, `ManaCostOf`, `TurnsOf`. A refused skill
  draws and costs nothing. One that runs goes on for full turns (GM5-16) and can't be used again meanwhile (its user can stop it: `StopSkill`, GM5-62). `SkillUsed`, `DieRolled`,
  `SkillEnded` tell of it. What it does goes through `Battle.Applied.cs` with the skill as `Cause`; its strikes are blows like any
  other (critical hits, spikes, guards, charges).
- **What a class forbids** (`ActionRestriction`) is asked in `WhyNotAct` and `WhyNotUse`; `ForbiddenBy` says who.
- **Foretelling** (`PredictAction`): `Battle.Foretellable` lists what can be foretold (attack, spell, skill, defend, meditate, item), the
  user names one with the skill, and what the enemy does first in its next turn settles it (`ForetellingTold`).
- **Creatures:** `RaiseStandard` and `SummonAnimals`/`SummonCreature` add summons through A5's way; the animals of a level come from
  `BattleRules.Creatures`, a function (the oracle's scenes give the old list; GM9 the enemies' files). The standard is a fighter with a
  passive of its own, never acts and falls with its owner. It has base 10 in everything but Speed.
- **`ClassState`** (a value on the fighter, so `Copy` and the forecast need nothing more): Ki, Blood Supplies, skills' states, who was
  struck this turn and the last, echoes and ripostes of a turn, what rests.
- **The elements' statuses (A6):** a class immune to stuns (`StunImmunity`) can't be Frozen, its third Chill stays a Chill, but it can be
  Shocked (`CannotBeStunned`); a class's resistances count toward the 100 that keep a status off, but what makes spells hurt somebody
  more by a running skill or an enemy's class opens no way for one (`OpenedTo`), as Exposed doesn't. Of "forbidden" and "held
  fast" Run says the first. Only a cast spell reacts: a skill's damage sets no reaction off, though it counts as a spell's hit
  for resistances and runes.
- **Data nobody checked can't stop a battle** (GM6-38). The records' checks refuse, and the battle passes over: a standing effect that
  would ask for itself without end (hiding, or claws of its own, while so many can be fought or such a weapon is held:
  `StandingEffect.AsksForItself`); an effect on a target at a moment that has none (`ClassTrigger.WithTarget` names those that have one),
  or on a picked friend at any moment but a skill's use (`RecipientsOf` gives nobody); a strike set off by a hit, which would set itself
  off (`EchoWeaponHit` is the way to strike again). What low HP sets off is marked as done before it acts, so its own damage can't
  call it again.
- **An item a skill uses up** (`UseUp`) goes as any last copy does, with its star; of what is worn no more stays than there are
  copies, the first slots first.
- **New events** beside those: `KiRestored`, `BloodSuppliesChanged`, `MeterPushed`, `EffectDispelled`, `SkillsRefreshed`,
  `WeaponStolen`, `TurnForfeited`; `CauseKind.Class` names the passive or skill, not only the class.

**What it mends** (GM5-6, true to text; each named and counted by the scenes): a mark counts though its skill is over at once
(Hexbrand, Drake's Tell); a timed "takes less damage" counts (Pontifical Decree, Sanctuary); Lullaby stuns its target, not its user;
scaling "for bows" finds forged bows; an enemy sees Your race, not its own, where a skill asks for the enemy's; Call of the Ancient Pack
keeps to its levels; asking the race of a Battle Standard no longer breaks the battle off; over-healing wards wherever the healing
comes from and never lowers a bigger barrier (fault 11).

**How it is checked.** Two oracle modules: `battle-classes` (every old class at its ranks, on the hero, a companion and an enemy, in
blows; 327 cases) and `battle-skills` (every old skill, used by a hero and by an enemy, refusals too; 307), over `shared/battle/classes.cjs`.
`OldClasses` (tests) translates each old class into the port's records and throws at a kind it doesn't know, so it proves that every
kind has its place or its milestone. `OldClassesTests` plays the scenes with the old draws: 529 to their end, 18,020 steps, no
unexplained difference; 104 stop at a named intended one. By hand: `BattleClassValuesTests`, `BattleClassHitsTests`,
`BattleClassTriggersTests`, `BattleGuardsTests`, `BattleSkillsTests`, `BattleClassElementsTests`,
`BattleClassFaultsTests` (unchecked data), `ClassRecordTests`; `ClassScenes`/`ClassTable` hold the
fighters.

**Left out, each where it belongs:** what strengthens spells and what a spell sets off (GM7; a class's "spells do x % more" that the
old game gave some skills too is with it, and so is whether a skill may miss as a spell can: here none does); what a class does outside a
battle (GM8); a choice by the computer that knows skills (A10: it uses none yet); bosses' laws (GM13); the Assimilator's Devour (GM8);
undead thralls and golems come as the plain creature until GM9 has their files; days of rest and Blood Supplies on the save (GM8).

**Seams:**

- `BattleRules.Classes(sheet)`: the kit (in place of A4's `BattleRules.HasClass`: a kit knows its classes and their levels). GM8 folds upgrades of a passive or a skill (`passive-upgrade`, `skill-upgrade`,
  `prediction-upgrade`) into its numbers before the battle, as `OldClasses.Improve` shows.
- `BattleRules.World(condition)`: whether a place or time holds (river, forest, journey, a travelling quest, day, night); GM4 and
  GM10 give it; no by default.
- `BattleRules.Creatures`: the creatures a random summon can choose from.
- `ClassState.BloodSupplies` and `Resting` are what stays after a battle (GM8 takes them); a skill with `RestDays` counts as once a battle
  and is then in `Resting`.
- A spell asks the same places: `Redirected(…, guarded: true)` for whom it strikes, `ClassEffects<T>` for what lowers it.
- A boss's law or a stance of a draft is another condition or kind in the union, not another list.

**The old classes' 217 effect kinds:** 49 were there as records (for races, items and potions), 105 became the 89 new ones
(`OldClasses` in the tests has each beside its old name), and 63 aren't built here:

**Of a later milestone (55), and why** (`OldClasses.Later` is the same list as code):

- **GM7** (they change what a spell costs, does or sets off; there are no spells yet), 27: additional-summon-count, archive-enemy-spells,
  attune-last-hit-element, cast-random-spell, combat-start-random-summon-spell, copy-enemy-spell, daylight-spell-cost-percent,
  daylight-spell-power-percent, guard-spell-interrupt-percent, incoming-spell-damage-percent-per-sorcery-points, mute-next-spell-percent,
  null-next-spell-percent, party-spell-cost-percent, persistent-summon, repeat-spell, single-spell-turn-mana-refund-percent,
  sorcery-point-on-spell, spell-action-points-flat, spell-action-points-set, spell-add-elements, spell-cost-multiplier, spell-cost-percent,
  spell-damage-percent, spell-power-percent, storm-alternation-charge, stormburst, summon-spells-treated-as-element.
- **GM8** (outside a battle: the road, camps, shops, the guild, learning), 27: camping-supply-retention-chance, choose-random-spells,
  class-requirement-bypass, devour-ready, encounter-chance-percent, enemy-money-percent, experience-reward-multiplier, forage-extra-one,
  forage-find-percent, grant-camping-supplies, guild-quest-choice-flat, ingredient-lore, ingredient-retention-chance, keen-harvest,
  map-track-enemies, masterwork-drop-chance-flat, party-spell-learning-cost-percent, quest-money-percent, quest-reputation-percent,
  raw-assimilation, river-speed-flat, sale-price-percent, salvage-supply-chance, spell-learning-cost-percent, surveyors-eye, track-quarry,
  travel-speed-flat.
- **GM10**: damage-percent-vs-quest-target (needs the Guild's quest). (read-intent and target-priority-flat came with step A10.)
- **No kinds at all:** apply-skill-effects (a trigger's effects), passive-upgrade, skill-upgrade, prediction-upgrade (folded into the kit).
- Bosses' own (skills sealed, no flight, healing that hurts …) are no class's: GM13.

**What the drafts of tasks 10 and 13 still need in a battle.** They mark 284 mechanics "(new)"; read through, about 200 of them are of
a battle. They fall into these families; GM8 builds them with the classes that have them (nothing of them is built here):

1. *Counters that grow* (per spell cast, hit, dodge, turn, kill, full cycle; with a cap, some lost by a miss or an idle turn): Hierophant, Aeromancer,
   Blade Dancer, Acrobat, Bruiser, Cycle, Skald, Skirmisher, Twinblade, Reaper's souls, Conqueror's streak.
2. *The next blow or spell is stronger* once something happened (a spell taken, a stance changed, a switch, a miss): Monk, Martial Artist, Ranger, Seeker,
   Warcaster, Stormcaller, Hedge Witch. `NextDamageOverload` is the only one of that sort now.
3. *Scaling with another number* (own maximum HP, own Armor, the target's missing or larger HP, runes worn, empty slots, classes finished): Bruiser,
   Juggernaut, Giantslayer, Rune Knight, Ascetic, Awakened, Paragon, Daredevil.
4. *More conditions*: own HP or Mana above a share, first turns of a battle, few companions, by water or on an element's land, target
   without buffs, with a status, cast a spell last turn, not attacking you, hurt an ally: Sage, Vanguard, Hermit, Corsair, Nullblade, Avenger, Shadow.
5. *Statuses by class* (Bleed, Burning, Slowed, Frozen, Rooted, Hexed, Exposed, Withered) and reactions set off by weapons: step A6 has the statuses,
   Bleeding too, but no effect kind puts one on somebody by a skill or a blow yet (it would hand a `StatusChance` to `Lay`): Cutthroat, Cinderblade, Harrier, Frostwarden, Prism Archer, Catalyst, Transmuter.
6. *Things that stand* (totems, turrets, decoys, glyphs, golems, spirits, images): a Battle Standard is the first of them: Shaman, Tinkerer, Glyphmage,
   Golemancer, Illusionist, Flagbearer.
7. *Changing sides or shapes* (tame, charm, copy a skill, take a form): Beast Tamer, Beguiler, Mimic, Doppelganger, Lycanthrope, Spellthief.
8. *Answers outside one's turn* (strike first, bash back, carry on to the next target, ricochet, shoot at a stunned one): Sentinel, Shieldmaster, Lancer,
   Rearguard, Opportunist, Arbalest, Trickshot. `Riposte` and `EchoWeaponHit` are the pattern.
9. *Away or sealed*: sent into a rift, skills sealed, a turn lost, turn meters filled at the start: Riftmage, Warden, Trickster, Ambusher, Traveler.
10. *Not falling*: keep 1 HP, raise the fallen, undo damage: Fateweaver, Surgeon, Soul Shepherd, Unreality, Limitbreaker.
11. *Enchanted weapons, wards against an element, damage shared by the party*: Enchanter, Artificer, Abjurer, Soulbinder.
12. *AP that is kept or lost, free actions, throwing several things*: Schemer, Hotshot, Field Medic, Throwing Specialist.

### Step A9: rewards, defeat, escape (2026-12-23)

In the same folder. A battle now ends, and what the fallen are worth reaches the heroes. Rules only: no window and no text.

- **A kill** (`Battle.Credit`, called at the one place where a fighter falls): one for each fall, to whoever caused it, however it
  came; a summon's goes to who called it. A fallen summon gives none, nor does a fall by nobody's or one's own side's doing.
  Who rises and falls again counts once. `FighterTally.Kills` counts them, `KillCredited` tells of each. In the old game the
  kill of a burn, a poison or a delayed loss was nobody's (fault 5).
- **What a fall pays** (`Battle.Pay`, Battle.Rewards.cs): after every action each fallen enemy pays once, in the order of the
  list, with the old draws in the old order (GM5-P4): its gear (40 % for a weapon, armour or artifact; everything else and
  masterworks for certain), its ingredients, its drop table, a Sparkling one's masterworks, then EXP and silver, at last the
  1 % artifact. EXP and silver are on the sheets at once: every hero gets all of the EXP and their own Quill's part, the first
  one (the player's) even at 0 HP, companions only standing, nobody at the level cap. `Paid` tells of it. Levels are taken on
  the sheet, as before.
- **`FighterTraits.Bounty`** is what an enemy's file adds: factors on EXP and silver, the drop table, what it never leaves, its
  ingredients (a boss's are certain). `Bounty.OfKind` adds what every goblin, vampire, demon, devil, undead or willed enemy
  may leave. `FighterTraits.Boss` says whose ingredients are certain, `Empowered` whose EXP is a fifth more.
- **The end** (`Battle.Outcome`): no hero standing is a defeat, else no enemy standing (summons and things too) a victory; a
  defeat beats a victory at the same moment and a Phoenix Plume that waits, as in the old game. It is over with the fall itself,
  also one at a turn's start: nobody else's turn begins, so nothing more hurts anybody (GM5-26). Then nothing can be asked
  of the battle any more and nobody is next. `BattleEnded` is the last event; before it a victory tells who won alone
  (`WonAlone`) and who without having lost HP (`WonUnhurt`; a burn counts, which the old game forgot).
- **What is cleared:** effects, barriers, waiting AP losses, charges and banners, from everybody. Nobody is healed. HP and Mana
  stay, but at most the sheet's own maxima, as the old game cut them as soon as the sheet was shown. What was counted
  (kills, damage) can still be read.
- **A defeat** costs nothing: EXP, silver, items stay; only the loot isn't offered. **An escape** ends the same way.
- **The rewards wait** (`Battle.Spoils`, GM5-2): the silver and the EXP to be shown, all of the fallen's and what each hero got of it
  (`Learned`, GM5-27: their own bonus in it, nobody who got none), and the loot, each piece with the enemy that left it. `Take(hero)` puts all of it at the end of the pack; leaving it is letting the value go. It holds ids and asks no data
  for them, so nothing is lost if an item isn't known (fault 21).
- **A copy pays nobody** and draws nothing (GM5-P6); the forecast stops where the battle surely ends.

**Seams for later steps:**

| For | What |
| --- | --- |
| A11 | Done ("Step A11"): `Outcome`, `Spoils` and the tally's `Kills`, `credited` and `paid` are in the record. A battle made by `Copy` never pays, so an opened one isn't one |
| C2 | the window: `Spoils`, `Take`; it opens after every victory, also without loot; each hero sees their own EXP (GM5-27), one at the level cap 0 |
| GM4 | after `Defeat`: the way to the nearest settlement (old `returnDefeatedPartyToTown`, 1322) |
| GM8 | classes: more EXP or silver, Scavenger's supplies, doubled loot, likelier masterworks, a familiar's growth; the unlock counters from `KillCredited` (its third in a battle), `WonAlone`, `WonUnhurt`, and `Loot.From` for the enemies looted |
| GM9 | fills `Bounty` from the files and calls `OfKind` |
| GM11 | a quest's loot and its end; after an escape its place is avoided |
| GM13 | drops certain at the first kill (only Ornn's file has one; done with when the loot is taken, GM5-28), a lich's phylactery |
| GM16 | Limitless: doubled chances, the Exotics' own finds. In a drop table an Exotic is found only with it on |

**Checked** (`OldRewardsTests`): the old game's 140 battles of the module `battle-rewards` with the old draws, 597 actions, 442
falls, 275 pieces of loot, 139 victories and a defeat: after each action HP, Mana, meter, kills, damage and effects of everybody, that
every draw was taken and none besides, and the log's reward lines, rebuilt from the events, in order; at the end the loot id
by id, EXP, silver, purse and each hero's EXP. All agree. The scenes of A3 and A4 now go through the rewards too: all their
draws, the kills and the reward lines are compared. They differ in fault 5 (a burn's kill, and a hero hurt only by an effect) and in
GM5-26 (counted: a battle that ends sooner than the old one).
By hand (`BattleRewardsTests`, 16): each mended rule with the old answer beside it, and the edges of every chance.
165 broken rules tried, all noticed by the tests by hand alone, and 11 more for GM5-22, GM5-23, GM5-26 and GM5-27.

### Step A10: how the others choose (2026-12-24)

In `Battles/Mind/`. Enemies, summons and whoever else no player leads now choose what they do. Rules only: no window, no clock.

- **`Mind.Act(battle)`**: the one whose turn it is does what it holds best, through the same methods as a player (`Attack`, `Use`,
  `Guard`, `Evade`), or ends its turn if nothing is worth doing; gives what happened. `Mind.Leads(fighter)`: everybody but heroes and
  companions. `Mind.Choices(battle)`: all it thought of, the best first, each with its worth and the reason (`Choice`); asking changes
  nothing and draws nothing. As in the old game it never runs, never saves AP for later, and Meditates only with spells to cast (GM7).
- **Nothing is described twice.** What an action does is tried on copies by the real rules, every way it can go
  (`Battle.WaysOf`): at each draw every result is followed with its chance, until a way is less likely than 1 in 64. So an effect is
  worth what it changes, and one that can't take hold or is there already nothing (faults 22 to 24). A new effect kind needs no line
  in here.
- **What a change is worth** (`Judgement`, the old measure): HP an enemy loses at once 4 each (its Mana 0.65 and its barriers 0.35 of that),
  by the points the action costs; an enemy's fall 34; own HP 1.6 to 4.2 each, more the worse the wounds, and 18 more for healing below 30 %;
  a trap 9 and its damage up to 18; whom to strike first by danger, wounds, the chance to fell it, whom it and its side are after.
- **What lasts** is worth 2 for each HP it wins or saves in its bearer's next five turns (`ProspectOf`): each turn starts by the real rules
  (poison, healing, lost AP, stuns), its blows count until it falls or its enemies do, and between turns it takes what its
  enemies are expected to do. Only what blows and turns show counts: more spell power is worth nothing to one without spells.
- **What it knows:** everything that stands on the field, the player's traps too, HP, gear and Armor. Not the draws to come, and not what
  is in anybody else's pack. Others' next turns are guessed by their attacks alone.
- **The order** (`Ranking`, the old `combat-ai.js`): what it is after (survive, finish, rescue, recover, support, pressure, focus) moves the
  scores; a deed done again and again counts less. Of two as good the kind decides, then the name (GM5-P13).
- **`Fighter.Memory`** (`MindMemory`): whom it is after, what it prepares, its last 16 deeds. A value: copies have their own.
- **Two class kinds** (`Effects/MindEffects.cs`, effect union 243 and 244, still version 4): `TargetPriorityFlat` (draws less or more attention;
  nothing if nobody but summons stands beside its bearer) and `ReadIntent` (`IntentRead` tells what the target would do first in its next turn).
- **Kept from the old game:** an attack never falls below a quarter of its worth by what it costs the one who strikes
  (`Mind.LeastShare`), so a battle can't stand still; a stance or an item needs a worth above 1.
- **Quickness:** what makes a fighter quicker is worth the turns it gains in the same time, by the turn meter's own speed (`MeterSpeedOf`).
- `EnemyStandIn` of step C2 is gone: the screen calls `Mind.Act` for whoever isn't a hero.

**Seams for later steps:**

| For | What |
| --- | --- |
| A11 | Done ("Step A11"): `Fighter.Memory` is in the record |
| GM7 | spells are one more list in `Mind.Candidates`, tried the same way (`ChoiceKind.Spell`, `Tactics.Mana`, `TargetHeals`, `Situation.Spells`); Meditate (`ChoiceKind.Meditate`) comes with them; `Judgement.Threat` and `Pressure` count attacks only; own Mana is worth nothing without a spell (GM5-78): GM7 gives whoever knows one a measure (the old one was 0.65 + 1.2 × the share that is missing a point), and with it Mana potions come back into their choices |
| GM8 | skills likewise (`WhyNotUseSkill`, `UseSkill`); taunts, guards and somebody stepping in are in what is tried, not in the guess of others' turns; roles (`Situation.Role`: support, battlemage) and plans (`Tactics.Prepares`, `FollowUp`) wait for the classes that have them; skills that cost Mana raise the same question as spells do (GM5-78); stopping a skill isn't among what is tried |
| GM9, GM13 | a boss's own rules come between `Candidates` and `Ranking.Order`; `Situation.Phase` and `Deed.Phase` are 0 until then |

**Checked.** `RankingTests`: the oracle's 401 situations, order, scores, reasons and memory. `OldMindTests`: the 60 old fights choice by choice.
The old judgement written over the port's battle (`OldJudgement`, tests only) chooses what the old game did all 1,414 times; the new one does 1,318
times. The 96 others by reason: what an item really does 86 (poisons, haste, sharper blows and the Undying Draught, all worth a fixed
sum before), what a blow does 5, what the others will do 2, both together 3. And that asking changes nothing in the battle's whole
state. By hand `MindTests` (34 tests) and `JudgementTests` (19), each worth counted once more from what really happens.
274 broken rules tried: 266 noticed, 8 change no answer (they only spare work, or stand before a rule that refuses the same). The screen: an enemy
does what `Mind.Choices` says, one action after the other, then ends its turn (`BattleScreenTests`).

**Do the enemies play better?** Each of the 60 fights played 20 times by each pair of judgements (1,200 fights each; for GM9 and GM17):

| Party / enemies | Enemies win | Turns | Actions | Enemies' HP left | Party's HP left | Items a fight |
| --- | --- | --- | --- | --- | --- | --- |
| old / old | 55.5 % | 7.8 | 24.3 | 34.3 % | 24.0 % | 1.08 |
| old / new | 57.8 % | 7.7 | 24.1 | 35.3 % | 23.6 % | 1.21 |
| new / old | 54.3 % | 7.9 | 24.8 | 33.4 % | 24.4 % | 1.19 |
| new / new | 57.4 % | 7.8 | 24.5 | 34.6 % | 23.8 % | 1.33 |

A little better on either side. 47 of the 60 always end the same way, by the numbers of who fights; in the 13 open ones the enemies win 56 %
(old/old), 67 % (old/new), 51 % (new/old) and 65 % (new/new). No fight stood still.

**Time for a choice** (Release build, cloud machine shared with other work, 2026-12-25): ten on each side without items take 7 ms a choice, with Health, Titan's Draught and Toxic Vial 33 (most 76), five on each side 5 (14),
three 1 (4). The old suite's bound was a second; `MindTests.TwentyFightersChooseInTime` holds only 10 s. The picture stands still for as long as a choice takes (`BattleScreen.GoOn` asks the mind on the program's own thread).

- **What takes everything away goes one way** where ways are tried (`Battle.CureUpTo`): a Purging Elixir and a Panacea take every harm away, each by a draw, and the mind followed every order of the draws (336 for eight harms, all
  ending alike): 0.3 to 1.2 s a choice. A real battle still draws the order, as the log tells it. The same choices as before in all 31,345 moments of the 60 fights and of the old scenes played on (100,444 choices); 343 worths
  differ in the last digit. An effect to come that takes everything away by draws should go one way too (`WaysOf`).

  | | Before | After |
  | --- | --- | --- |
  | those moments: mean | 3.6 ms | 2.5 ms |
  | over 50 ms / over 100 / the longest | 140 / 86 / 497 ms | 18 / 0 / 98 ms |
  | fights with Jesters, Gladiators, Summoners (150 choices): mean / the longest | 182 / 1,188 ms | 20 / 121 ms |

- **What still grows** is an item that makes immune: each enemy's blow is tried against each of its allies, with it and without. Ten on each side take 350 ms for one of the two, 750 for both. None of the old game's 175 enemies carries
  anything to use, and they come in groups of 1 to 4; GM9 measures with the packs it gives (GM5-161).
- Tried and left out: keeping what a ward keeps off for each bearer (750 → 615 ms in that crowd, nothing elsewhere), `CombatRules.MomentumStep` without its lock (no difference).

### Step A11: the battle in the save, the part without the save (2026-12-24)

What a battle is as a record, written and opened again; the save's own field waits for GM4's B3 ("What is left" below).

**The record** is `battle.state` (`Battles/State/BattleState.cs`; its parts are the battle's own values: `TimedEffect`, `BattleEffect`
with its 46 kinds, `FighterTally`, `ClassState`, `MindMemory`, `Reaction`, `BattleSpoils` …, each `[NotAPackKind]`). It holds:

| What | Where |
|---|---|
| everybody in the order they came, the fallen and those gone home too | `Fighters` (`battle.fighter`) |
| each one's plain name and number, side, traits, who called it and as what, sheet, fixed maxima, hide, meter, turns, effects, barrier, waiting losses, classes' state, tally, memory, damage taken | `FighterState` |
| whose turn it is, its Action Points (more than a turn starts with stay, fault 17) | `Current`, `ActionPoints` |
| banners, Phoenix Plumes, answers not decided yet, the counters behind ids | `Banners`, `Plumes`, `Answers`, `Summoned`, `ArmorBreaks` |
| how it ended and what it brought (loot not taken stays, fault 21) | `Outcome`, `Spoils` |
| the weather (A7): the kind the place had as the battle began, and the one somebody set over it with who and until which of their turns, both by the kind's id | `Weather` (`battle.weather-state`) |
| the target chosen, the last escape's chance, the log's last 20 lines as they were told (GM5-147; the page itself holds 200), those still to be shown too, whose turn a finished battle ended in (the turn order still shows it) | `Page` (`battle.page`) |

Not in it, on purpose: the draws (every opening draws afresh, GM1-5: `Battle.Open` is handed its random numbers); what the data says (a status is
kept as id, stacks, strength and amount, what a kind of weather does is asked of `BattleRules.Weathers`, the classes' kit of the sheet again), so a changed mod counts at once; what holds only within an action.
A Battle Standard has no classes to ask, so its passive is kept. `BattleWhole.Passing` (tests) names each field that isn't in it with its reason.

**Written and opened**: `Battle.ToState(elsewhere, page)` between two actions, without the sheets of those named in `elsewhere` (the hero's is the
save's); `Battle.Open(rules, state, sheets, random)` puts right what is broken and goes on where it was: nobody is filled up, no number is counted anew, nothing
starts a second time, and it pays. None if there is no going on.

**Broken, or no longer there** (`BattleState.Corrected`, silently, as the old `restore`, `combat.js` 6694–6758; what is sound comes out as it went in):

- *No battle*: no hero or no enemy, more than 100, an id twice or empty, no name, no sheet, called by somebody who isn't there, nobody's turn though it has begun, the turn of one who
  fell (unless a hero is being asked about it), of a stranger or of what never acts, a number that is none or beyond 10^15.
- *Put right*: Action Points 0 to 100, meters 0 to 1,001, turns 0 to a million, what lasts at most 1,000 turns more; counters at least 0; the others' sheets by `SheetCorrection` (cap 200, as old), HP and Mana no
  more than the battle's maxima, a race the data hasn't none, what is worn but not carried off; a maximum that can't be worked out anew, and HP and Mana then no more than it; the last 30 damages, 16 deeds, 20 lines, 32 answers.
- *Gone*: statuses and weathers the data hasn't, a weather whose counter isn't in the battle, or has fallen while another of their side stands (then that one would be counting, GM5-153: the place's own is back; one whose counter fell as the last of its side stays, the battle is over), a class's effect or a Standard's passive with a word a save's
  checks refuse (they would refuse the whole character), a stun without an end, a status without one unless it waits for the turn that pays for it (its kind may have changed: GM5-146), what was used up, plumes and answers of nobody, answers at the front no hero can give, a target that isn't there, loot of a battle not won, items the data hasn't (GM5-150): among the loot, and worn or carried by those whose sheets the battle keeps; with an armour its season (at its wearer's next turn), and an unknown ingredient isn't found on whoever falls later.
- *Kept though unknown*: creatures, skills: they do nothing, and their mod may come back. The hero's sheet is the save's: an item of a mod that is gone stays in the pack as "Unavailable" (Q11 of `Arms.md`).

**The page**: `GameSession.SaveBattle` makes its state, `BattleScreen.Reopen(state)` opens it on the open character (the page calls it itself as one is opened): the battle's page comes at once, the log has its lines without toasts, the target is the one
chosen, bars, icons and the fallen stand as they stood; an enemy's turn goes on, a question is asked again, rewards not taken are offered again, a result is shown again. A battle that can't go on leaves the sheet, and a line in the
program's log. `GameSession.BattlePage` is the page as last saved (`SaveBattle(page)`, now after the log has the lines). `GameSession.LeaveBattle(takes)` takes the loot in the same change that
ends the battle, so no save ever has both.

**Size and time** (cloud machine, Debug build, 16 fighters with 10 effects and 30 damages each, 200 lines): 44 KB binary (28 KB without the log), 176 KB as JSON; 0.9 ms to write, 1.3 ms to read, 0.4 ms for a save's checks.

**Mended on the way**: what never acts (a crystal) passes at most a thousand turns for each one somebody has (`NextFighter`): with a Speed of a million, from a broken save or a mod, opening it and one forecast took 8 seconds. First Light Pin's first blow lasted into the next action when a spell struck it (`Happened` ends every action now, not only attacks and skills); an enemy with a potion against stuns broke the
program when somebody couldn't strike at it (a duel, a hidden Summoner, a forbidden attack: `Judgement.Warded`).

**What was left for the save** is built: "The battle in the save" below; still to come are GM11's companions (their sheets stay in the battle's record until the save has them) and GM8's `BattleRules.Classes`.

**Tests**: `BattleStatePlayTests` (seeded battles of the old scenes, `SeededPlay`: written and read before every action, the same draws, every event and everything either battle holds compared: `BattleWhole`; and once more under
each of the 21 kinds of weather that change something, with others set over them), `BattleStateTests` (the guard for a field somebody adds, every kind of effect, what isn't in it), `BattleStateCorrectedTests` (each broken rule, and random
damage to played states), `BattleReopenTests` (the page, its silence), two in `GameSessionBattleTests`, one in `BattleTurnsTests`, the layouts and the fixture `battle.state/every-part`. 54 new tests. 209 rules broken one at a time by the
builder (all noticed but one that can't show: the log's list is also cut when it is over 200 lines; what is saved is cut anyway), 38 others by the check: all noticed, three of them only since the check's tests, but one that changes nothing (a
status made for another bearer: no status goes by its bearer). The check also replaced every kind of field of 239 played states by odd values (2,032 places): none throws, stands still or is refused by a save's checks.
Not run: a graphics card, Windows, the user's PC, whole test projects.

### The battle in the save (GM6-202, 2027-01-01)

A character left in a battle is in it when they are opened again, as they left it: whose turn it is, what lasts on whom, the log's last 20 lines, the target chosen, a question that waits, rewards not taken yet.

- **Where.** `save.game` version 4, field 5 `battle` (`battle.state?`), none by default. Version 3 is frozen (`SaveGame.V3`) and upgrades with none. `BattleState` is compared by what is in it (its binary form), so that two saves are.
- **When it is written.** `GameSession.SaveBattle(page)` writes the hero and the battle in one `Change`, after everything the rules did (`BattleScreen.Went`). `LeaveBattle(takes)` sets the field to none in the `Change` that gives the spoils, also where nothing is taken: no save has
  both the spoils taken and still to be taken. A target chosen is only remembered (`KeepPage`) and written with the next action, as the character is left (`Leave`, which closing the program calls) and in a character file (`Export`).
- **The sheet after a battle.** Once a battle is over the sheet can be changed while its result still waits. So leaving and exporting write the battle and the page, not the battle's hero again: the save's hero has been the battle's since the last action, and may be more by now.
- **The rules** of a battle are the session's (`GameSession.RulesOfBattles()`, made once of `GearRules` and `BattleElements.Read`); the screen asks it. `BattleRules.Weather` is set there.
- **Opening.** `GameSession.Corrected` (a slot, a backup and a character file all go through it) corrects the battle with these rules, for the save's own hero, and takes the hero's sheet out of it again. A battle that can't go on, whose hero isn't there, is an enemy or was called by somebody, or that
  the record's checks refuse is dropped; the log says `… : the battle can't go on, it is dropped`, of one that was put right `… : the battle corrected as the old game did`. The character opens all the same, and the file keeps what it had until the next save.
  Where the data can't be read there are no rules: the battle stays in the save as it is, through changes and leaving, and the character opens without it.
- **A character file** whose battle names what the data doesn't know (a spell that waits and would put on a status whose mod is gone) opens: what is unknown does nothing in the battle. The hero's look is held to the data as before.
- **A battle no save takes** is fought all the same: if its record's checks find something (only data nobody checked can bring it in), every action saves the hero alone and the log warns (`the battle can't be saved: …`). Opened again, the hero is in no battle, as the last action left them.
- **HP and Mana** are held to the sheet's maximum only out of a battle: a battle's own may be higher.
- **The page.** `BattleScreen` listens to `Session.Opened` and calls `Reopen(save.Battle)`. Should that fail where there are rules, the field is cleared by `LeaveBattle()`. A hero without a race or a look (only a file written by hand has one in a battle) is finished first; the battle waits for the next opening.

**From now on `battle.state` and every record in it are a part of saves.** Until this is on `main` nobody has a save of version 4, and their version 1 can still be recorded anew. From then on a new field or a new kind of what lasts on somebody raises the version of its record, the old one frozen with its
`Upgrade()` (GM7-P12's "one version 2 agreed for all of them" for the rest of GM7). A layout recorded anew at the same version would leave players with files that say one layout and hold another; where a field was renamed or has another type, the whole file of a character who is in a battle couldn't be read, not only the battle. The same holds for `town.state` and what is in it (GM8's and GM10's counts are version 2).

**What a player sees changed:**
- Closing the game, leaving to the start screen or opening another character in the middle of a battle no longer ends it: the character opens in it again (GM5-2). A character file (Save character …) holds the battle too.
- The shops open in Dev Mode only, as before. Their goods, the recipes learned and the counts are still there after a restart.
- The General Store sells the Horse Carriage (5 Platinum), where it said "Not sold yet" (GM6-202). It can't be driven before the map has its switch (D1).
- **Dev Mode's shops have the same goods at every start now.** They were drawn anew each time; now they are the save's, and until the clock runs (D1) it is 08:00 of day 1 at every opening, so their twelve hours never end.

**What was found:**
- **The sheet after a battle would have gone back.** Written plainly ("leave = write the battle and its hero"), leaving would have undone what was changed on the sheet between the battle's end and its result being closed. Leaving writes the battle only.
- **The goods and the line above them.** Saving drawn goods redrew the shop's window, and its line "New goods …" went in the same instant; the windows now leave out the redraw where only the goods they show were saved.
- **Two equal battles weren't equal.** Records with lists compare them by reference, so every opening would have said "corrected"; `BattleState` compares by content.
- **The log said "numbers out of range" for a correction of anything in the save.** Each part (hero, towns, battle, world) has its own line now and compares only itself.
- **A character file was refused for its battle** when a spell waiting in it named a status whose mod is gone: the whole character, with "That file is not a valid character save". Only what the hero is made of is held to the data now.
- **One thing in a battle that no save takes would have stopped the game** at every action, the hero unsaved (`Change` refuses the whole): the hero is saved without it.
- **The last character's hour** stayed for one opened after them who has no world.
- **One file of the items' data that can't be read stopped the game as a character was opened**, where that character (worn) or a shop's shelf had a piece of its type: a staff or a wand whose type's file is broken or gone (`ForgeRules.DecodeCaster` looked it up
  and threw). It was so before for what is worn; the shelves in the save made it likelier. `ItemRules.Get` gives none now, as for any other id nobody knows: theirs stay in the pack as "Unavailable", the shelves go without them (`GameSessionTests.ACharacterOpensWhereATypeOfItemsCantBeRead`).
- **The end-to-end run's battle that is shown** left one that isn't over, and its second part went on with that one (5 of 55 checks of `battle_runs` failed). It puts the save back to what it was before now.

**What holds it:**
- **Of the save's format:** `LibraryRecordLayoutTests` (the layouts of `save.game` 4 and `world.state` 2; the fixture `save.game/ser-alrik-fighting` in both forms, Ser Alrik on a journey, in a battle, with shops looked into; the fixtures of versions 1 to 3 are
  byte for byte what they were and open with everything kept), `SaveGameTests` (version 3's upgrade, what makes two saves equal, the towns corrected), `WorldStateTests` (version 1's upgrade, the bounds of `lastRestKm`, `Rested`), `OldRestTests` (the oracle's `restedAt`),
  `WorldStateOracleTests` (an old save's `lastRestKm` read as the old game reads it).
- **Of the battle in it:** `GameSessionBattleTests` (every action is in the file with its hero, in one save; the target chosen last; the sheet after a battle; the spoils in one save with the end; five battles that can't go on, each dropped with nothing else; one put right; a file that names what is
  gone; one no save takes; a hero not finished; data that can't be read, twice; a page that can't open it; a world made later), `BattleReopenTests` (the page as it was, now through the character's own file in another run of the game).
- **Of the towns:** `TownShopsTests` (goods only looked at are there again, each thing a shop does is one save of hero and towns, every character has towns of their own, the hour, the window isn't written twice, where the hero stands), `ShopScreenTests.TheCarriageIsBoughtOnce`,
  `GameSessionTests` (version 3's file from beginning to end, the towns corrected with a line of their own, a type of items that can't be read).
- **The random player** leaves and opens the character by the session now, as the game does, and by whatever way it comes to it: whoever was left in a battle must be in the same one again (`PlayRules`, "end"). It no longer puts the hero back by hand. Ten minutes of it (158 games, 9,303 steps, 21 battles opened again and 10 left) found nothing.
- **The real program** (`end_to_end.py`, a build of this tree, not a package): `town_runs` 71 of 71 checks (the goods of the smith and the tailor are the same piece for piece in the next start's save; the hero is back in the battle the shop was shut by, and no shop opens), `battle_runs` 60 of 60 (two goblins,
  one felled, the game closed; opened again, one blow more wins against both). Two pictures of a battle left and opened again were compared by eye: the same figures with the same weapons in the same places, the same bars, turn order, target and Action Points.
- **Broken on purpose:** 79 rules one at a time (the two changed records, the save's upgrades and corrections, the session, the battle's page, the towns, the carriage, the place, the item whose type is gone): all noticed. Three weren't at first and have a test since: a battle the page can't open
  stays in the save, a new world costs the towns, goods saved twice. The random player's rule about a battle opened again was given another battle and noticed it.
- **Run:** the tests this touches, on the cloud's lavapipe: 2,260 of 2,261 of the game's (the one is `PickerScreenTests.ASaveThatCantBeWrittenSaysSo`, which can't pass as root), 40 of 40 of the editor's on the game's library.
  The editor's 4 `GamePartTests` weren't run: they copy the packs four times, 6.3 GB at once, and the cloud's disk had 7 GB for everybody (a first run of all the editor's classes together filled it). Not run either: the whole suites, a GPU, Windows, a real package, `game_runs`, `hero_runs` and `gear_runs` of `end_to_end.py`.
- **What a save in a battle costs:** 1,500 bytes against one enemy and 23,000 against fifty; writing it after an action takes the processor 5 to 8 ms (Debug, on the cloud's busy computer), about what the hero alone takes.

### The weather's numbers as data (GM5-202), and a stance taken again (GM5-201), 2027-01-01

- **Where.** `world.weather` is at version 2: field 13 `inBattle` (`battle.weather?`) is what the kind does in a battle; none: nothing. Version 1 is frozen and upgrades with none. The 23 kinds have GM5-13's numbers as GM5-158, GM5-159 and GM5-170 changed them; Clear and Overcast do nothing. The approved table stands
  written out in `BattleWeatherDataTests` and is held against the files.
- **`BattleWeathers`** (from `WorldTables`) has every kind, a mod's with the game's, in the weathers' order. The continent says which one is the clear sky: that one is "the Clear Weather" (GM5-155), and a battle in the open has none under it (`InTheOpen`). `BattleRules.Weathers` holds them; `GameSession.RulesOfBattles()` sets it, so a saved
  battle finds its weather again. One that a mod took away is none from then on (GM5-160).
- **For GM10:** `GameSession.WeatherForABattle()` is the weather a battle on the map starts in, by where the hero stands and the minute of the world. Who starts one hands it to `new Battle(…)`; indoors and underground it isn't asked (WX17). Nothing calls it yet.
- **Dev Mode:** the Combat tool has the choice "Weather", "None" first, then every kind but the clear sky.
- **A stance taken again** in the same turn (`StanceTaken.Again`) has no sound, no outline, no dust and no shield; only the log's line comes. It costs its 2 AP as before.
- **Not done:** no second agent has read this step, and its rules weren't broken one at a time to see the tests notice. Its tests ran for the first time as the work was joined on 2027-01-01: two of them were wrong themselves and are mended, and they found one fault (`WorldTables.Read` threw where there is no world, mended).

### Step B2: skinning once per mesh, and the shadow maps (2026-12-23)

How it works and what it costs: `Docs/Renderer-3D.md`, "GPU skinning, how it's done", "Shadows, how they're made" and
"Skinned meshes and shadow maps, what they cost".

- **Skinning:** a mesh in a pose is skinned once a frame, whatever draws it in that frame: its parts (primitives), the shadow
  maps, another view of the same figure. Sixteen geared figures: 160 dispatches instead of 528. The vertices are as many as
  before: nothing was skinned twice within a view, only in many small pieces.
- **Shadow maps:** each of the sun's 16 maps draws a mesh once, not once for each of its materials (sixteen figures on a plain
  ground: 2,112 draws instead of 6,080), and leaves out what can't fall into it. With the whole field in view that is
  nothing; close on two figures it is about 30 %.
- **The cost lies elsewhere than items 2 and 3 above think.** GM2's times say the GPU's shadow time follows the triangles, and
  those in view can't be left out without changing the picture. The battle level (B3: 29 % of the triangles) is what brings it
  down; this step saves mostly the CPU's time.
- **No picture changed:** the engine's tests' 344 pictures are the same before and after, byte for byte (lavapipe). The
  game's own figure pictures weren't compared yet. No shader and no limit was touched.
- **Owed:** the times on the PC, `Tools/Scripts/figure-benchmark.sh`; how to time the code before this step stands with the
  counts.

**Checked** (`FigureWorkTests`): the counts for one, four and sixteen figures; pictures with and without what the maps leave out;
a mesh's parts drawn as if each were a mesh of its own. Once, in a scratch copy, the shadow maps themselves read back: the
same with and without what is left out, texel for texel.
All 47 broken rules listed were tried (15 on 2026-12-23, the rest the night after): 32 were noticed at once. For the other fifteen
the tests were made stricter, and now all are: what each map draws is counted exactly under a sun straight overhead, where it can be
told by hand (`AMapDrawsExactlyWhatFallsThere`, `AMapDrawsWhatIsWithinATexelOfIt`), and the primitives drawn as one mesh have normals of
their own. One of the 47, no place for a rigid part among the fans, ends the test run itself on lavapipe (it reads past a buffer).

### Step B1: the figures' battle machine (2026-12-23)

**The mask** is the engine's (`Docs/Animation.md`, "Bone masks"): a layer that plays on the bones it names and what is under
them. The holds key the arms alone, so today they would lie right without it; the mask makes that a rule.

**The machine,** `Assets/Models/humanoid/machines/battle.json` (`models/humanoid/machines/battle` in `models.pak`), beside the
figures' `figure`, on the same clips. Three layers, each replacing what is below:

| Layer | Bones | States |
| --- | --- | --- |
| `base` | all | `idle`, `stunned`, `flee`, `guard` → `guard-hold`, `evade` → `evade-hold`, `evade-return`; once each: `advance`, `return`, `hurt`, `critical-hurt`, `stumble` |
| `stance` | the shoulders and all under them | `none` (one-handed, dazed), `hold-two-handed`, `hold-staff`, `hold-unarmed`, `hold-bow`, `hold-crossbow` |
| `action` | all | `none`; the seven blows, `bow`, `crossbow`, `cast`, `skill`, `item`, `drink`, `meditate`, `victory`; `death` |

- **Parameters:** `stance` (0 to 5, in the table's order); `guard`, `evade`, `away`, `stunned`, `flee`, `dead` (true as long as
  it is so); a trigger for each clip played once, by its name; `stop`, which ends an action.
- **A state is named as its clip,** but `evade-return`, which plays `advance`. To try another way forward, change that one clip.
- **A hold runs on under an action,** so the arms go straight back into it. With only two layers they would dip through the
  idle's one-handed arms at the end of each blow.
- **After a clip played once** the figure is again what it is told to be: dazed, else fleeing, else evading, else on its way
  back (`away`), else guarding, else idle. A guard is held then, not taken up from its beginning, and so is an evade that has
  leapt (`away`); one that hasn't leaps then, and one taken anew in a later turn comes forward first (GM5-197).
- **Whoever is told to flee runs at once,** out of a guard and an evade too, and an action still going on ends (since 2026-12-26).
- **Dazed, the arms are the clip's own:** GM2-P21's list of what a hold lies over doesn't have `stunned`.
- **The fades:** 0.05 s into a reaction, 0.1 s into an action, 0.15 s out of either, 0.2 s between ways of standing.
  Nobody has approved them; they are to be looked at with step D1's sample.

**`BattleFigure`** (`Game/Statventure.Game/Figures/`) is what the stage (C4) talks to:

- `new BattleFigure(BattleFigure.AnimatorOf(stack, machine, clips, itemSize), node, weapon)`. `node` hangs under the one the stage
  places and turns; its own place belongs to the class. The actor takes the same animator (as `LiveFigure.Use` does).
- `Play(move, marker)`: the marker's name at each marker of the clip, and a task that completes when the clip has ended or
  another move has taken its place. `Attack` is the weapon's own blow, `OffHandAttack` that of the weapon in the left hand.
- `Take(stance, marker)` for Guard, Evade and neither. The task completes when the figure holds it, or is back. Wait for it
  before an `Advance`: a move told on the way forward breaks it off, and the figure goes on to its place afterwards.
- `Stunned`, `Fleeing`, `Fall(marker)` (done at `down`; nothing plays after it), `Weapon`, `Busy`, `Back`.
- The lunge, the way back and a flight move the stage's node: those clips have no movement of their own, and only `evade`'s
  is decided.

**The leap:** 0.85 m straight back, evenly between `leap` (frame 6) and `land` (15), as in the approved pictures
(`Tools/Models/humanoid/clips/kit/moving.py`, `travel`); forward evenly from the start of `evade-return` to its clip's last
marker (`step2`, frame 18). It is worked out from the clip's own time in the frame that is drawn (`Animator.Advanced`), not
from the markers' events, which come after it, so frames of any length give the same way.

**A weapon's moves** (`WeaponMoves`) follow Hero.md's clip table. It doesn't name these, which go by likeness until the user
says otherwise: quarterstaff as a staff; lance, great hammer and zweihander as the greatsword; flail and greatclub (one-handed
in the data) as the mace; horns and antlers as claws (`punch`); any other weapon by the hands it takes. A spear is
swung in both hands while the off hand is empty, as its bonus has it, and else thrust. Plasma Blade, a wand that attacks as a
longsword, is held and swung as one.

**Checked** without Blender or a picture (`BoneMaskTests`, `BattleMachineTests`, `BattleFigureTests`): on both bodies, at every
frame of every clip a hold lies over, and of the fades between them, the arms are the hold's alone and every other bone is
what the same figure shows without a hold, to the bit; each action is its clip's alone while it is fully in; each move's
markers and end at their frames; the leap at even, uneven and very long frames; what breaks into what. Not checked: how any
of it looks (the fades, a hold over a guard, a flight's turn). Since 2026-12-25 two scenes hold a masked layer to Blender (`nla-mask`, `nla-mask-transition`; `Docs/Animation.md`, "Bone masks").
Broken rules tried: 41 of the figure's and the weapons' (all noticed but one that could change nothing, whose line is gone), 11 of
the masks' (10; a fade's sides blended without the mask can't show, the mix after it is masked), and each of the 48 transitions of
`battle.json` left out (all noticed, three of them by tests written for them: an evade that ends goes straight into the way
forward, a weapon's hold goes with the weapon).

**For later steps.** *C4:* a figure told a stance in the middle of something else takes it when that is over (a guard is held at once
then, an evade leaps: since 2026-12-26, until then it stood in its place in the evade's pose); `flee` turns the figure about by itself (160° at the
hips); figures made in the same frame idle in step until their clocks are set apart. *D1:* the fades, and the weapons the clip
table doesn't name.

### Step C1: captures of the old stage view (2026-12-23)

`Tools/Scripts/make-battle-references.sh` plays the old game, unchanged, in Chromium and captures its battle screen in
40 states at the scales 1 and 1.65: `Golden/battle-ui[@1.65].json.gz` (every state) and `Golden/battle-<state>[@1.65].png`,
14.4 MB together. At 1.65 only 28 states have their picture, to stay under 15 MB: the others show no part of their own there
(`only_at_1` in the script). `Reference/battle-capture.js` makes the hero, starts the battle and presses the screen's own
buttons; each state is a line in its `STATES`. With a folder, and state names if wanted, the script writes there instead, all
of them at both scales, and also the pictures as a player saw them (`battle-<state>-whole.png`), which aren't committed.

- **The same every run:** `setTimeout`, `requestAnimationFrame`, `Date.now` and `Element.animate` run on the script's clock,
  which moves only when a state asks; an enemy's pause waits until the state lets it act. `Math.random` is seeded for each
  state. CSS animations and transitions are off.
- **The reference PC's fonts:** the script gives Chromium a font configuration of its own: only `Data/SystemFonts`, the PC's
  answers and its order for symbols, subpixel antialiasing with slight hinting. So a capture made in the cloud has the text
  the tests expect. (With a cloud container's own fonts ⚙ was 15.25 px wide instead of 10.2.)
- **Transforms stay on**, unlike in the captures of step 1b: bars, plates and figures are placed by them. (The older
  `game-combat` capture is this stage view too, not the classic one, and torn apart by the freeze: the switch it sets isn't
  the one the stage reads.) `elements` and `texts` are measured with transforms off, as in every other capture, so the same
  comparison reads them; `moved` has the drawn box of each element whose box differs with them on.
- **The 3D part is left out of the committed pictures:** scenery, the seasons' drift, figures with their shadows and
  rings, effects, portraits. What lies over the stage stands on the stage's own flat blue. The page's parchment and its grain
  are left out too, and a window stands on plain brown instead of the blurred page (other captures check both; with them the
  set would be several times as large). The style that does it is in the file (`flat`): C2 adds it to the port's page
  before it compares.
- **The markup is only what shows:** hidden windows, the sheet and the insides of the drawings (SVG) are taken out, and the
  script checks that nothing moves by it. Texts that come to lie side by side are written as one, as the markup reads.
- `focus` is the focused element and whether it shows the ring: a press with the pointer, so none. A skill's description
  shows by it (`:focus-within`), so a test sets it before it compares.

`BattleReferenceTests` checks that both scales have every state, that each picture the file names is there, that the
captured files of the old game are today's, and that the engine lays out each state as Chromium did. Since 2026-12-26 those files are 57 (they were
five): also the rules, the spells and goods, and the classes and enemies of the captured fights, whose words and numbers the
screen shows. Their hashes were added without a new capture, as none of them has changed since before the first one.

**The states.** In every one the 3D part is masked as said above; the numbers and names come from the old rules and items,
so the port's differ where a mended rule or GM7's and GM9's new content does. The pickers and the log say "Enemy 1" where the
plate says "Bandit Captain"; the sentences follow GM5-14.

| State | What it shows | What the port changes |
| --- | --- | --- |
| `turn`, `turn-dark` | the hero's turn at rest against two bandits; the same in the dark theme | |
| `small-window` | the same at 820 × 600, the port's smallest window | |
| `party` | hero and two companions against four, seven skills, Foretell's choice of action | old classes' skills aren't ported (GP-1); so in every state with skills |
| `low-ap` | 1 AP left: what costs more is grey without a reason; a skill that is "Active", one that says "Choose ally"; Evade's status and pose | "You uses Guard" (GM5-14) |
| `forbidden` | Rage lets you only attack or run: the rest is grey at 5 AP, also without a reason | |
| `refused` | an action the rules refuse: "This action is unavailable. …" under the bar | |
| `skill-tooltip` | a skill's description under the pointer | |
| `target` | another enemy chosen: ring, plate, marker; a Sparkling one | |
| `target-ally` | a companion chosen: green ring, plate and card; Attack grey, "Choose enemy" on skills | |
| `spells`, `spells-end` | the spells, the list at its top and at its end, with "Choose yourself or an ally", "Not enough Mana", "No defeated enemy" | the picker's Mana costs (GM5-6, fault 29) |
| `spells-empty`, `items-empty` | the sentences for nothing to choose from | |
| `items` | the items: "Throw", "Choose yourself or an ally", a trap already set | |
| `weather` | Control Weather's list | the weathers are GM5-13's |
| `lament`, `lament-target` | Lament's second button beside "Cast"; then "choose a second target" under the bar | |
| `companion-turn` | a companion's turn: their card, weapon and AP | |
| `enemy-turn` | an enemy's turn: everything grey | |
| `reaction` | "Greater Hellish Rebuke": Retaliate or Decline; two unstyled buttons, text to the edge | |
| `statuses` | buff, guard, mark, poison, debuffs, stun as icons over the figures; "Barkskin Tonic · 3 turn(s) · Guard …" cut off on the card; a companion fallen | statuses on the figure too, new ones (GM5-3); "for 1 turn" (GM5-14) |
| `boss` | Juila: her season's badge, a sprite she called, two rows of icons | GM13 to GM16 bring the bosses; "Enemy summon-1 gains …" (GM5-14) |
| `field` | four of the party and a summoned Water Spirit against eight | |
| `fallen` | a companion down, a slain enemy gone, the others at their places | |
| `crowd` | fifty goblins in four rows, plates over each other | the formation is C4's |
| `toasts` | on an enemy's turn: a single line left, the red edge of a blow | |
| `log-open`, `log-pinned` | the history under the pointer; pinned | the sentences (GM5-14; `Combat-Log.md`), and what a barrier kept off |
| `banner` | "Your turn" across the stage | |
| `numbers` | healing and a critical hit as numbers over the figures | their rise is C4's |
| `fast` | "Speed up" switched on | |
| `rules` | "Combat rules" unfolded (a window 1,400 high) | the text follows the mended rules; "Spells always hit" is wrong |
| `victory`, `victory-empty` | the rewards: experience, silver, loot; without loot | |
| `defeat` | the party fallen, "You were returned to …" | |
| `escaped` | fled | |
| `paused` | the sheet opened during a battle: "Return to combat" | equipment and attribute points locked, and it says so (GM5-11, GM5-15) |
| `setup`, `setup-fallen` | Dev Mode's battle setup; the same at 0 HP | |

**What the old game doesn't have, though the step named it:** a picker for the weapon attack (Attack strikes with the weapon
in hand), a picker for skills (they stand in the bar, each with its description) and a forecast of a blow on the chosen target
(only the turns are forecast). Reasons stand only on the pickers' entries and the skills; an action that can't be done is grey.

**Left out:** the classic view (GM5-1); the bosses' intros and the badges of the others (GM13 to GM16); the stages of other
places (GM10); Golden Apex's choice of a form (no item has it any more, the code is left over); the icons' tooltips (the
system draws them; their text is in the markup's `title`); what moves (beats, poses, effects: C4, D).

**What the engine laid out differently**, mended the same day after Blink's source, each with a layout fixture measured in Chromium
at 1, 1.65 and a page zoom (`ellipsis-narrow`, `grid-content-size`, `grid-spans` and `line-end` in `LayoutFixtures.cs`, and two of drawn
lots, `grid-drawn` with 120 grids and `flex-drawn` with 160 flex boxes, whose sizes, minimums, limits and texts are drawn from a fixed seed):

- *A turn list with a name too long for it* became as wide as the name (170 px instead of 138 with "…"). The grid's track sizing now
  goes through Blink's own passes (`GridLayout.Accommodate`; `ResolveIntrinsicTrackSizes`): each group of items finds the tracks as
  they were before it, minimums, content minimums and the two kinds of limits apart. So items over several tracks, `fit-content()`,
  `minmax(auto, min-content)` and flexible tracks come out as in Chromium too, which they didn't.
- *A centred name cut by "…"* stood half a pixel too far right: Blink aligns the whole line before it cuts it, so one too long starts
  at the edge.
- *In a box too narrow for anything* the first letter stays before the "…", and with no width there is no "…" at all (Blink's
  `LineTruncator`).
- *A wrapped line's last letter* kept its kerning with the space that is gone. Where the end shows (centred, right-aligned or
  justified text, a background, a border, a decoration) it now has its own width (`InlineLayout.EndAt`): up to 0.6 px.
- *A line 1/64 px too long* still fits (`AvailableWidthToFit`).
- The drawn grids showed that *an item stretched to its cell* ignored its own `min-width`, `max-width`, `min-height`, `max-height` and
  its padding where the cell is smaller: it keeps to them now, and stands past its cell as in Chromium.
- The drawn flex boxes showed three more: in a column *a stretched item* ignored its own limits of width when its height was found; an
  item's size *before it grows or shrinks* was held to its limits too early; and *`align-items: baseline` in a column* was taken for the
  start, where Blink lines up the left edges past the margins.

50 broken layout rules tried, 47 noticed. Of the other three no example shows a difference: which tracks may grow past their limits in the
pass for `max-content` minimums, a flexible share 1/64 px larger, and shaping the whole text instead of its last word.

One difference stays, which nobody sees: a text hidden behind an ellipsis has no lines in the engine, in Chromium it has.

**Checked:** I looked at every picture at both scales. `turn` and `setup` made alone, in the other order, are the
same pictures byte for byte as in the full set. `BattleReferenceTests`, 152 tests, all pass. Six
things broken on purpose (a state missing at 1.65, a picture missing from the list, one missing from the folder, one of
another size, a changed source, a box moved by 3 px) were each noticed. Not run: the rest of the tests, Windows, the
user's PC.

### Step C2: the battle's screen (2026-12-24)

`Game/Statventure.Game/Screens/Battle/`, its style `Assets/UI/styles/battle.css` (little: the old rules in `game.css` do the rest).
A battle can be played from start to end; without figures (C4), log (C3) and sound (D5).

**Who holds the battle:** `GameSession.Battle` (`Session/GameSession.Battle.cs`). `EnterBattle(battle)` starts one for the open
character, whose fighter is `player`; the screen shows itself, begins it, and saves the hero after every action (`SaveBattle(page)`, after the log has the lines; the
favourites stay the save's own, for they can be set during a battle). `LeaveBattle` ends it. `InBattle` is true while it is
undecided, and locks. Closing or deleting the character ends it too.

**The screen** (`BattleScreen`) decides nothing: it asks `Battle` what can be done, does what is pressed and shows what came of it. The
order after every action: the rules, the log, the hero and the page saved, `Happened` told, the page written. So the page may be left, closed or skipped
at any moment.

- **The page** is the old one: header, stage, party's cards, turn line, bar, rules. Elements are kept from one writing to the next (`Keep`,
  `Write`), so focus, hover and movement go on. A fallen enemy is gone, a companion stays where they fell.
- **The target:** a press on a fighter or a card, Enter or Space on a card; else the first enemy that stands.
- **What can't be done is grey and says why** in its tooltip (GM5-19, `BattleTexts.Why` from the rules' `Refusal`): "You need 4 AP, you
  have 3", "Choose an enemy", "It isn't your turn", "Answer the question first", "The battle is over", "A class or a skill
  forbids it" (A8's `Refusal.Forbidden`, GM5-74), and for Run "You can't flee while
  Rooted" (A6's `Refusal.HeldFast`; the name is the status's own, so a mod's status that holds fast is named too).
- **The pickers** (`BattleScreen.Windows.cs`): items with copies, price, text and a button that says why not; Camping Supplies aren't
  listed. Spells: the frame and "No spells learned yet." A picker that is open when the turn is over stays and is written anew: its line
  and its buttons say "It isn't your turn", and the focus stays in it (on the × when its button can't have it any more).
- **The focus of a button that greys out** goes, as in Chromium; the button has it again as soon as it can be pressed and no window is open, unless something
  else has it by then (GM5-73, `GiveFocusBack`).
- **The question after damage** (GM5-20): the pickers' frame, "Decline" and "Retaliate · 50 Mana"; × and Escape decline.
- **The rewards** (GM5-21, GM5-27): after every victory. Loot: "Discard items" and "Keep all items", and Escape does nothing. No loot:
  "Continue", which Escape does too. Each hero's EXP in a line of its own; a hero alone has the old single number.
- **After an escape or a defeat** (GM5-49): a window in the rewards' frame, "Battle over", with the page's own sentence and "Continue", which Enter
  and Escape do too: the battle is left, the sheet shows. The page behind keeps the sentence.
- **Who the player doesn't move** acts 650 ms after the last action (`Pause`), whatever the player looks at (GM5-51): the battle's page, the
  sheet, any window; up to the next moment that needs the player (a hero's or companion's turn, the question, the end).
- **Called back** (GM5-53): then the sheet's button says "Your turn", at a companion's "Mira Fenwick's turn" (GM5-69), "Retaliate?" or "Battle over" (`BattleTexts.Call`) and pulses, with
  the old `is-active` of `game.css` (its reduced-motion form and `combat-animations-off` come with it); while the battle goes on
  by itself it says "Return to combat" and is still. The question's, the rewards' and the result's windows open only over the battle's
  page with no other window open (`AskThePlayer`: on coming back, and when the last window closes). Nothing else opens or closes by itself.

**Locked during a battle** (GM5-11, GM5-15): every control of the sheet, the seal, the doll's slots, the inventory's equip buttons and Use, the
catalogue's rows: grey, with the tooltip "Locked during a battle". The races' screen doesn't open. A slot can still be read: it says "Locked"
instead of "Remove", and pressed it gives the refusal's sound and the sentence. Whatever a control shows, `SheetScreen.Refused` stops the
change itself. Favourites, tabs and searches stay open. The locks end as the battle is decided, also under the player's eyes: the sheet, the
inventory and the catalogue look again at every save (`Session.Saved`), and write their lists only when they would say something else, so
that the pointer and the focus keep what they are on while the enemies act; what is written anew under the focus gives it back
(`Ui/FocusKept.cs`). No shop can be used in a battle: `StatFickGame` gives `TownShops.Busy` the session's `InBattle`.

**Dev Mode's combat test** (`open-battle-setup`, the rail's Combat tool): the old window. Six enemies with the old files' attributes and
gear as far as the port's data has them (`TestEnemies`), 1 to 50; their gear is forged as the battle begins (GM5-186, "The combat test's enemies are armed").

**Seams:**

| For | What |
| --- | --- |
| C3, C4, D5 | `BattleScreen.Happened(battle, events)`: everything the rules report, in order, before the page shows it |
| C4 | Done ("Step C4"); it took: `BattlePlaces` (where the old stage put a human's figure; the old one sorts enemies by size), the empty `.battle-actor-body` of each fighter, `BattleMarkup.Portrait` (initials until a figure is drawn there), `BattleScreen.Pause` |
| A10 | Done: `Mind.Act` decides for them (`EnemyStandIn` is gone) |
| A11 | nothing is left of it: a battle is in the save ("The battle in the save") |
| GM4 | between the end and "Continue" the hero is free (`InBattle` is false, `Battle` still there): what must wait until the result was seen asks `Session.Battle`. After `Defeat`: the way to a settlement, and the sentence's end "You were returned to …" (`BattleTexts.Result`); starting a battle: `EnterBattle` |
| GM7, D | a status's stacks aren't shown (only its name and turns: "Chilled · 2 turns"), and each harmful one has the plain debuff icon, a stunning one (Frozen) the stun's; their own icons are GM5-3's (`BattleMarkup.Kind`, `BattleTexts.Effect`). The screen gives the rules the game's statuses and reactions (`BattleElements.Read`: a mod's bad entry costs itself only); nothing puts one on before spells exist |
| GM7 | `FillPicker` with `_items` false: the spells. A foe behind its summon ("Protected by summon", old `protectedByOwnedSummon`) isn't in the rules yet; as a `Refusal` it shows by itself |
| GM8 | the skills' row (`#combat-skills`: "No skills unlocked.") |
| GM9 | replaces `TestEnemies` by the bestiary in `OpenSetup`, and arms its enemies by `ItemRules.Armed`, with a vampire's parts and the marks of what is never left behind |

**Changed in the engine**, each after Blink's source and held to Chromium by a fixture of its own:

- *Borders:* a side with a transparent colour keeps its width, so the others end on the corners' diagonals. The target's marker, a triangle
  made of borders, was a rectangle (`box_border_painter.cc`; paint fixture `border-transparent-sides`).
- *Transitions:* none starts to or from a keyword (`auto`, `none`): the value is there at once. A fighter just placed stood in the
  corner for 210 ms (`CSSAnimations::CalculateTransitionUpdateForPropertyHandle`; animation fixture `transitions-keywords`).

**Checked:**

- `BattleOldScreenTests`: the port's page beside C1's captures, element by element to 1/20 px, in `turn`, `small-window`, `items-empty`,
  `spells-empty`, `defeat`, `escaped`, `victory-empty`, `setup` and `setup-fallen`. What differs on purpose is named in the test: the 3D
  stage and what lies over it, the log, initials, the enemies' places, another weapon's name, GM5-21, GM5-27, GM5-49. The states with skills,
  spells, weather or bosses can't be compared before those exist.
- Twelve fixtures `battle-*` against Chromium at 1 and 1.65 (24 pictures, 32 MB): `turn`, `small-window`, `party`, `refused`, `statuses`, `items`,
  `reaction`, `victory-party`, `escaped`, `setup`, `paused`, `paused-inventory`. Without a picture, held only by the layout test above:
  `items-empty`, `spells-empty`, `victory-empty`, `defeat`, `setup-fallen` (`BattleScreenFixtures.WithoutPicture`). Pictures of the turn in the
  dark theme, few Action Points, an ally as target, an enemy's turn, the question in the light theme, the open rules and a victory of the
  hero alone were cut: the behaviour tests read those.
- Behaviour (`BattleScreenTests`, `BattleLockTests`, `BattleTextsTests`, `GameSessionBattleTests`, `FocusKeptTests`): clicks, keys, focus, Escape,
  every action, both pickers, the question, the rewards, the result, enemies going on behind the sheet and windows, the call back, the locks and
  their end. The shops' lock: `StartSequenceTests.NoShopCanBeUsedInABattle`, on the game's own composition.
- Run on d3fd47bc with this step, all passed: 112 cases of the battle's screen; 385 of the sheet, inventory, catalogue, doll, menu, races, maker,
  start, settings, slots, shops, the program and the mods' check; 184 pictures of the game's screens against Chromium (24 battle, 36 sheet
  and page, 98 inventory and catalogue, 26 doll); in the engine 554 (borders, painting, animations, transitions, C1's layout) and 258 (canvas, layout).
- Rules broken on purpose: 217 of the screen, the session, the locks, the shops' lock and `FocusKept`, after the user's answers. Two stay unnoticed
  and can't matter: the picker and the catalogue aren't written while they are closed (it only saves work; opening writes them). Six
  were noticed only after a test was filled in; checks that could never matter came out of the code. The 12 of `GatheredBy` and the two
  engine mends ran before the rebase and weren't repeated.

Not run: Windows, the user's PC, the whole suite.

### Step C3: the battle's log (2026-12-24)

`Game/Statventure.Game/Screens/Battle/BattleStory.cs` (the sentences) and `BattleLog.cs` (the stage's log). No style of its own: the old rules in
`game.css` do it all. Every sentence beside the old line it comes from: `Combat-Log.md`.

**The sentences.** `BattleStory.Tell(battle, events)` makes the lines of what one action reported, each with the event it belongs to and its kind
(`LineKind`: note, turn, hit, miss, heal, spell, fall, result), which is the event's own and never read from the text (the old log did, by
search words). It is asked while the battle is as those events left it.

- Several events can make one line: a strike and the damage it did; a trap and what it does to whoever set it off; a sacrifice and what it
  gave; one effect on several fighters; two effects of one thing on one fighter.
- The hero is "You" (GM5-47), everybody else has the name on their plate (GM5-97; `Named`, the one place that says so).
- Every HP has its number, an enemy's too (GM5-102).
- What a barrier kept off is told: "5 damage (8 absorbed)".
- Lines that say nothing are gone ("You restores 0 HP"); an item that did nothing says so.
- Every event has a sentence or a reason why not, and a test fails for a new one that has neither: `AttackBegan` (its strikes are told),
  `EffectEnded`, `Charged` (icons), `ReactionOffered` (a window asks), `SkillEnded` (`SkillStopped` has one).
- Two events tell more than before: `EffectBegan.Turns` (how many of the bearer's turns it lasts, counted as it began) and
  `Saved.Chance` (the chance it came true at).

**The log** follows what is shown, not the rules: `Take(battle, events)` makes the lines and lets them wait; `Show(events)` brings those of the
events that are seen now, and of all that was reported before them; `ShowAll()` brings the rest. With the stage (step C4): `BattleShow.Cued` at
`CueKind.Shows` shows the part's lines, so a blow's line comes as it lands. (A turn's end has nothing to be seen: its line comes with what is shown next.)

- New lines are toasts over the stage: four at most, gone after 5.2 s, or after 9 s without animations. All that comes at once is read out as one.
- The history opens at its end under the pointer or the keyboard's focus, and stays open by the pin. It holds 200 lines, stays at its end
  while it is there, and else stays with the line that is read when the oldest go.
- While the page is hidden the lines go to the history at once, without a toast.
- Keyboard: Tab to the pin opens it, Enter pins; Tab again to the lines, where arrows, Page Down, Home and End scroll; Tab further closes it unless pinned.
- Unlike the old page: a click on the pin leaves the focus there, which kept the log open until another click; now only the keyboard's focus does.

**Checked:**

- `BattleStoryTests`: the table, letter by letter, and with it that every event has a sentence or a reason.
- `OldStoryTests`: every battle recorded of the old game is told beside its old log, grammar aside. 52,201 of 53,095 lines are the same; the test counts every
  other one by its reason. No line of theirs has an id, "You attacks", "1 turns" or "a 80" in it.
- `BattleLogTests`: what comes when, toasts, history, pin, keyboard, no work in a frame where nothing comes; and the log beside
  C1's captures (`toasts`, `log-open`, `log-pinned`, `small-window`) with the old lines put in: every element within 0.05 px.
- The battle's pictures against Chromium, captured again with the log in them, and a new one, `battle-log-dark` (the history, a line of every kind but the result's).
- With the stage: `ABlowsLineComesAsItLands` (the line with the number, skipping, leaving the page in the middle of a blow).
- Run with this step, all passed: 169 cases of the log and the battle's screen (story, old log, log, screen, texts, locks, blows, events), 26 pictures of the battle, 347 of the rules;
  together with step C4: 651 of the battle's rules, screen, stage, log and figures, and all 329 pictures of the game's screens.
- Rules broken on purpose: 229, all noticed, some only after the table or a test was filled in; what could never matter came out of the code.

Not run: Windows, the user's PC, the whole suite.

### Step C4: the battle's stage (2026-12-24)

`Game/Statventure.Game/Screens/Battle/` (its style: `Assets/UI/styles/battle.css` over the old rules of `game.css`). The screen (step C2) tells the
stage what the rules reported; the stage plays it. Nothing here changes a battle.

| File | What it is |
| --- | --- |
| `BattlePlaces` | where everybody stands, px of the stage: the old formations for 1 to 8 a side, two staggered rows up to fifty |
| `BattleView` | the camera, and the ground behind those px |
| `BattleBeats` | the rules' events as beats |
| `BeatTimes`, with `StagePace` | when everything happens, and how fast: **the only place with times** |
| `BattleShow` | the queue of beats on a clock of its own |
| `StageSign` | what floats up for an event |
| `BattleStage` | the plates, bars, numbers and banners; who came and who is gone |
| `StageFigures`, `StageFigure` | the 3D scene; one fighter's figure in it |
| `StageGround`, `StageLooks`, `StageFaces` | the plain ground and the rings; whose figure looks how; the faces of the turn list and the cards |

**The camera never moves**, as the old stage's never did (and as Docs/Renderer-3D.md has battles): orthographic, from the side, 16° down. So the old
stage's ground (from 47 % to 90 % of its height) is a real one, and a place in px is one point on it. A human's body is as high as the old
drawn one, everybody else's as large as it is beside it (Q83): a figure's size is its body's height over the average man's, and the places go by it.
A stage of another size shows the same height of the world; a wider one more at its sides.

**Beats.** An action and everything that came of it is one beat: a turn's beginning, an attack with its blows, an item, a drink, a skill, a stance,
meditation, a flight or a failed one, the end; what nobody did (poison, a trap) is a loose one. Whoever is raised in the breath they fell in begins one anew, once the clip `rise` is on (`BattleBeat.Of`'s `rises`): they are seen to fall first. An answer to a blow is an attack of its own. A beat has *cues*
(`CueKind`): it begins, a blow is struck, a shot or a flask flies, what came of it is seen, the fighter goes home. The clips' own markers say when
(read from the library; `BeatTimes.Frames` are the game's), and what the old stage waited afterwards follows.

- An attack from near: the dash (18 frames), the blow, .3 s; the way back goes on under the next beat. Two blows of one attack are struck without
  going home between them. From afar: the shot's flight as in the old stage (.16 to .38 s by the way); a thrown poison flies as long after the clip's `use` (GM5-141).
- The bars, the numbers, who fell and who came follow the beats; everything else on the page is written at once. When nothing is left
  (`Idle`, `Rested`), the stage is what the battle is.
- **At any moment** the rest may be shown at once (`BattleShow.Skip`) or dropped (`Clear`: the page is hidden). Speed up, no animations and the system's reduced
  motion skip every beat: the numbers still float. Without animations and with reduced motion the figures stand quite still.
- **Hidden, nothing is played** (GM5-51: the enemies go on behind the sheet). When the page opens again, everybody is where the battle has them, past every clip (`BattleFigure.Finish`: three steps of the machine, which hears of the end of an evade's way back only a step later); so it is sped up and without animations.
- **Who the player doesn't move** acts once everything before was seen, 420 ms after its turn began and 260 ms from one action to the next, as in the old
  game; unseen or without animations 650 ms after the last (`StagePace.Pause`). The question, the rewards and the result also wait for the stage.

**The figures** are `BattleFigure`s (step B1) of the fighter's look and gear. Until GM9 has enemies' own, `StageLooks` gives them
mannequins as large as their race (GM5-94; "The answers for the stage" below). They stand along the stage (GM5-86), turn to their foe, stop where their
weapon reaches it (`BattleStage.ReachOf`: a hand .75 m, a stab 1 m, a swing 1.35 m) even if they had leapt back before (`StageFigure.Leapt`: a body is as far behind its place as its leap took it, but beside a foe it went to; it goes over from one to the other on the way), step aside from a miss, are dazed while stunned. Each breathes at a
time of its own. **A fallen enemy** (GM5-55) falls with its clip, lies .9 s and fades in .6 s; heroes stay; one who is raised stands again (gets up, once the clip `rise` is in: GM5-180).
A summon that goes home fades at once.

- *Fading:* a figure can't be drawn half through. While somebody fades, the stage is drawn twice: without them, and over it with them, that picture fading.
  All who are due fade together; whoever is due meanwhile, after them.
- *What can't be shown costs only itself:* gear that doesn't fit, a look that is refused, data without figures: a line in the log, and
  the fighter stands as its plate, the faces as initials.
- *Faces:* stills, each looking as its fighter stands on the stage, the enemies' to the left as the sheet's portrait (GM5-124), six a frame, one for each figure, given back with the battle.

**Seams:**

| For | What |
| --- | --- |
| C3 | done: the log shows each part's lines at `CueKind.Shows` |
| C5 | done: `BattleStage.Pace` (`Slow`, `Still`: "Combat animations" off, `Fast`: "Speed up") is the settings' |
| D2–D4 | done: `StageEffects` (step D1) is where they hang. A status's, a reaction's, a blow's, a trap's or a masterwork's look is a file more; a moment of another kind a name in `Moments` and a line in `Cued` |
| GM7, GM8 | a spell's or a skill's sound, healing, a summon: a line in `BattleSounds.Of` (step D5) |
| GM9 | the enemies' looks: `StageLooks.Of`. A figure of another skeleton needs its own machine beside `battle.json` |
| GM10 | the regions' stages: `StageGround` (now one plain green) and `.battle-scenery`'s sky in `battle.css` |

**Changed elsewhere:** `HeroFigure.Build` can rent its models from a `ModelShelf`, and all figures of one body and one set of clothes on a shelf share a
`Skeleton` (`ModelShelf.SkeletonOf`), so that a clip is fitted to them once.

**What it costs** (the cloud's CPU, with other work beside it; no GPU): the stage's own part of a frame .001 to .009 ms and no garbage, for any number of fighters.
`SceneView.Advance` (animators, chains, skins: the engine's) makes about 49 KB of garbage a figure and frame, and takes 2 to 13 ms for 6 to 16
figures in a release build. **A battle takes a moment to begin, in one frame:** 0.3 s for 2 fighters, 1 s for 6, 1.7 s for 16, 2.5 s for 50 (release build;
the first battle of a run a second or two more): each new look's models, and the first clips fitted to each new body and clothes. The first time a figure plays a clip costs
another 10 to 25 ms. The user's PC wasn't measured; if it is felt there, the clips can be fitted on another thread (the skeleton's cache allows it) and
the figures can come one a frame.

**Checked:**

- **Against the old module, as numbers:** `BattleStageNumbersTests` on `Reference/old-game/battle-stage.json` (175 cases from `Tools/OldGameOracle/modules/battle-stage.cjs`;
  `Tools/Scripts/make-old-game-references.sh battle-stage`): every place for 1 to 50 fighters in four sizes of the stage, what follows an action, the pauses at both
  paces, what floats over whom; and that a figure on the ground is seen where its plate stands.
- **Against C1's captures:** `BattleOldStageTests`: plates, markers, status icons and the turn list of ten states within half a px and every text, the banner, the numbers.
  The old stage put the enemies in order by their drawing's width as well as their size; the port by their size.
- **By itself:** `BattleShowTests` (the queue), `BattleStageTests` (bars, numbers, falls, newcomers, banners, closing, pace), `StageFiguresTests` (the figures on
  the test's GPU: places, ways, poses, fades, faces, everything given back, no garbage). `BattleStageStills` draws pictures to look at when it is told a folder.
- Run on this step's last code, all passed: 167 cases of the battle's screen, stage, locks and texts; 45 with a display (the 24 `battle-*` pictures against Chromium, the start's sequence,
  the program's live views, the documents). On the step's figures' code, before the last small edits elsewhere: 102 of the figures, live views and item pictures.
- In the real program under Xvfb: one goblin (an attack, a victory, the rewards), a wolf (a defeat), five goblins (an attack, the sheet and back, a guard, the enemies' turns).
- Rules broken on purpose: 151. 26 weren't noticed at first; 24 are now, by tests written or narrowed for them, and two lines that could never matter are gone.

Not run: Windows, the user's PC, a GPU, the whole suite. Nobody has seen it move: the stills are single frames.

### The answers for the stage (2026-12-24)

**A pure side view** (GM5-86). `StageFigure.Rests` is 90° to the right or left: a fighter stands exactly along the stage. It still turns to its foe while it
strikes or shoots (at 720° a second), as before: a foe who stands further back is struck there, not past. That way every blow is seen as it was, for a
striker looked straight at its foe before too; the reach (`BattleStage.ReachOf`) is unchanged.

**Mannequins** (GM5-94). Whoever is no hero (`Fighter.IsHero`: the open character and the companions) is a mannequin until GM9: the enemies, and what a hero summons
(Game-Plan.md, GM5: a summon shows as a stand-in too). They are the armour pictures' six (`ItemPictures.MannequinFolder`, `models-mannequins.pak`, Arms.md step 2), in turn by the
fighter's number: the sex of the preset that stood there before, slender, average, strong. They have the humanoids' skeleton, so every clip and socket of the battle fits.

- `StageLooks.Of` gives a `StageLook`: whose look, and the mannequin instead of it. `HeroFigure.Mannequin` builds one with gear as a look's figure is built.
- *Size:* as before. The look that stood there before says how large (a goblin as a hobbit .51, a wolf as a half-beast .95, else a human);
  the mannequin, which has its head on it, is drawn so high that it is that share of the average man with his hair (`BattleView.Man`, 1.84 m).
  What it holds grows and shrinks with it.
- *Colours:* the pictures' warm grey, with the newer models' lines and shadows. What it holds keeps its own colours and lines.
- Gear shows as on everybody: the sword and the shield that stand in for every weapon and shield (`WornGear`); armour doesn't show.

**The faces** (GM5-95, GM5-124). `StageFaces.LightOf`: the enemies' as the sheet's portrait, the party's turned to the other side, lit by the sun from there
(`PortraitLight.SunMirrored`; in the sun as it is their faces would lie in the shade). Turned, not mirrored. A mannequin's is its own head (from .87 of its height on).

**The names in a crowd** (GM5-87). `BattlePlaces.RoomOf` says how much room a plate has beside its neighbour's in the two rows more than eight stand in. Under
`BattlePlaces.Plate` (74 px, the narrowest plate) that side is a crowd:

| The stage is wide | A window of | A crowd from |
| --- | --- | --- |
| 1416 px and more | 1440 and more | 15 a side |
| 1256 px | 1280 | 13 |
| about 1100 px | 1120 | 11 |
| 940 px and less | 960 | 9 |

Each side counts for itself, by its places (the fallen keep theirs, GM5-83, so nobody's name comes back in the middle of a fight). In a crowd (`is-crowded`, `--plate-room`; `battle.css`)
the plates are the bars alone, no wider than their room. Whoever is pointed at, has the keyboard's focus, is the target or has the turn shows its name under its bars, in one
box over the others. The name lies out of the flow: nothing moves when it comes and goes. Up to eight, and up to these numbers, all is as it was.

**"Victory" and "Defeat"** stand for 1.4 s (GM5-91) like every banner: `BeatTimes.Banner`, and `battle.css` for the fading (the old sheet had 2.4 s, its script took them away after 1.4). Nothing hangs
on it: the result opens 1.2 s after the last fall (GM5-82, `BeatTimes.Finish`), the sound comes .3 s after the banner began (GM5-121).

**Found on the way:** gear that isn't forged yet (the test enemies' placeholders, `ForgePlaceholderItem`) was held and swung as bare hands: a bandit with a sword punched. `WeaponMoves` now
takes the first kind it may become.

**What is worse to see than at 24°** (the user has the pictures):

- *At rest* a hero's shield stands edge-on in front of the chest, half behind the sword arm; an enemy's sword is behind its body and its shield. The far arm is hidden on both sides.
- *The bow's draw* is clearer from the side (the arm lies along the stage), but the sword that stands in for the bow points away from the viewer and is hardly seen until the bows are shown (`WornGear`).
- *Faces:* a profile; of somebody who looks right, away from the sun, little is lit.
- *Falls, the dash, being struck, guarding, drinking, meditating, being dazed, fleeing* read as well as before, or better: they move along the stage. The striker looked straight at its
  foe before, too, so a fist still goes a forearm past the chest it strikes (.75 m, step C4's number).
- Nothing had to be mended for the side view but the numbers in the tests.

**The drawn looks** (`StageEffects`, the manner `ink`) all fit: a drawing faces the viewer and hangs on the fighter's place, not on the figure. One says less: the pale flash of a
blow hardly shows on a mannequin, which is as pale; the star, the cut and the number tell it. That ends with GM9.

**What it costs** (the cloud's CPU, a debug build, a busy machine, 1440 × 950, 8 against 8): the scene's own part of a frame 4 to 8 ms instead of 15 to 21 (a mannequin is one model, not a body
with face, hair and clothes: 194 things drawn instead of 306); drawing 4.2 to 5.4 s instead of 3.5 to 4.4 on the processor, for a mannequin has some 100 000 triangles and shadows on itself. Not measured on a
graphics card; fifty mannequins are 5 million triangles.

**Checked** (the cloud, CPU Vulkan): 600 tests in parts, every one green in its last run, neither project whole: the stage, its places, figures and faces, the drawn looks, the sounds, the pace, the screens against the
old page and against Chromium (the battle's pictures of `GameScreenTests`), hero figures, weapon moves, the armour pictures. The battles' part of the end-to-end run (`battle_runs`) on a plain build of this step, not a package: all ok.
47 rules broken one at a time (37 in the code, 10 in `battle.css` with the pack made anew), all noticed. "Always a crowd" is noticed by `BattleStageTests` only: the old page's scenes have no side between nine
and the edge. By eye alone: the drawn looks in the side view, the gold ring and the paddings of a crowd's names. Not run: a graphics card, Windows, the packaged game.

`BattleOldStageTests` "crowd" parts from the old page on purpose: there the plates lay over each other with all their names; the test names the answer, leaves the insides of a crowd's plates out and still
asks that each hangs where the old one did.

### Step C5: the battle's settings (2026-12-24)

As the old game had them (`scripts/settings.js`, `battle-stage.js` 25–40 and 644), without "Battle interface" (GM5-1); nothing here was left to decide.

- **In `settings.json`,** under the old names: `battlePace` (`fast`, `slow`), `combatAnimations`, `battleSpeed` (`normal`, `instant`); a first start is fast, animated, normal.
- **In the settings window,** after the volumes as in the old one: "Battle pace" and "Combat animations", with the old words.
- **On the stage:** the "Speed up" button at the top right. It stays as the player left it, for the next battle and the next start too.
- `BattleScreen.ApplyPace` puts them on `BattleStage.Pace`, on the button, and on the page (`combat-animations-off` on the body, which stops the style sheet's animations). They may
  change at any moment, from the settings window during a battle too. An enemy that waits to act begins its wait again at the new pace, so
  "Speed up" is felt at once (in the old game the wait that ran was still waited out).
- The log's line of the settings window (`ShownLines`, read by `end-to-end.sh`) says both.

**Checked:** `BattlePaceTests` (a battle begun with each setting, the button, changes in the middle, a waiting enemy, no battle); `GameSettingsTests`, `SettingsScreenTests`,
`ScreenLinesTests` with the new values; `BattleOldScreenTests` with C1's `fast`, and the button in every other state; the pictures of the battle (26) and of the settings window (16)
captured again in Chromium. 651 tests together, all passed. Rules broken on purpose: 21, all noticed.

**Two battles, end to end** (the first part of step E3): `end-to-end.sh` has `battle_runs`, four starts of the game on a per-user folder of its own. A hero made so strong and quick in Dev Mode that
chance has no say fells a goblin with one blow and keeps the rewards; opened again ("Speed up" still on), it runs from four goblins; opened a third time, it has the EXP
and money of the first battle and nothing of the second. It was played here on the repo's build under Xvfb, every check held, and with it the flow's first part (`game_runs`: the start, the settings
window's new line, About, the crashes, a second start). There one old check failed that had never run under Xvfb: About's window leaves 49.97 % of the 1440 × 950 picture dark
where more than half was asked; 45 % is asked now.

**A battle shown, end to end** (step E3's part for the looks, 2026-12-25): `battle_runs` has a third part, `battle_shown`: two more starts of the game on the battles' hero, now weak (Strength, Dexterity, Vitality 1) and with Speed 25,
with a bow, two Spring Traps, a Toxic Vial and a Phoenix Tonic from Dev Mode's catalogue, against four Adult Wolves, at the battle's own pace ("Speed up" off).

1. *A trap laid, then Guard:* the picture is judged (the stage's grass; before the hero's feet over .15 of the patch are the trap's iron: .42 with it, .04 to .08 without). It waits for Guard's line in the battle's log, since the trap comes
   .38 s after the click and falls for .22 s, and the next thing is shown only then. Until 2026-12-26 it was taken two frames after the click: too early on a GPU, whose two frames took .23 s (0 of 20 right there; 10 of 10 since).
2. *All of a battle:* tonic, trap, flask at a wolf, an arrow, "End turn"; a wolf's blow springs the trap, the tonic raises the hero once, a later blow fells them; the result's window, the sheet. By the rules it goes so in 19,999 of 20,000
   battles (in one all eight blows missed); three blows are enough in 70 %, eight are the most. From "End turn" to the result 3.5 to 10 s pass on the game's clock, whether a frame takes 1/30 s or 1 s (280 battles); a click waits up to
   15 s, so a slow machine doesn't fail it. The lines: the looks in order (trap, flask, its breaking, arrow, the trap's springing and catching), "rises again" once before "falls" once and the hero lying, eight sounds, the battle's own
   words, no warning.

*What it reads* is in the game's log, category `[Stage]`: `seen: <stage effect>` and `heard: <sound>`, each the first time only, and `falls: <name>`, `rises again: <name>` each time (`WhatIsSeenAndHeardIsInTheLogTheFirstTime`). *Each line
can fail:* a build with the trap drawn too small, no arrow, no rise and a silent fall failed the picture, the order, the rise and the sounds, and nothing else. *Not in it, since nothing in the game brings it yet* (each of these steps adds
its line, GM5-187): an element's status and a reaction (only spells set them, GM7), the weather (GM4 B10), a companion who falls beside a foe and is raised (GM11).

Not run: the packaged game (`end-to-end.sh` whole), Windows, the user's PC, a GPU.

### Step D1: the first looks (2026-12-24; chosen the same day: A, drawn)

Four samples: a blow (hit, critical, miss), a status (Burning), a reaction (Steam), a fall. The user saw each in two manners on a page made from the game's own frames and chose **A, drawn**
(GM5-105): a blow is a drawing, paper, ink lines, a few plain colours, three or four pictures and gone. (Not B, light: glow, sparks, soft smoke, a shaken stage; its data are gone, in the history at
`d786b3ae`.) `BattleLooksFilms` makes such pages (`STATVENTURE_BATTLE_LOOKS=<folder>`), for the looks still to come.

| Where | What it is |
| --- | --- |
| `Assets/Data/data/battle/stage-effects/<name>` (`StageEffect`) | what is seen at one moment: parts, each from its own time on |
| `Assets/Data/data/battle/stage-drawings/<name>` (`StageDrawing`) | a drawing in a few pictures, each flat shapes as SVG paths; written by `Tools/Models/stage-drawings/draw.py`, or by hand |
| `Screens/Battle/StageEffects` | the one player: which entry belongs to which moment, and its parts on the stage's clock |
| `Screens/Battle/StageDrawings` | the drawings as flat models, lined with ink as the figures are |

**One more is a file more.** The player goes by the entry's name: `hit`, `critical`, `miss`, `fall`, `fades` (an enemy goes), `lies` (a hero lies there),
`status-<id>` (while it lasts; its `icon` stands over the fighter), `status-<id>-acts` (it hurts, heals, or goes with what it cost), `status-<id>-<n>` (what the n-th stack adds), `reaction-<id>` (its name floats besides).
`hit-<weapon kind>` and `hit-<what it strikes like>` go before `hit`, and so with `critical-…` and `miss-…` (step D2 has the table). Without an entry nothing is seen.

**Parts:** *Drawn* (a drawing: size, place, turn, movement, growth, how long each picture is seen, how often around; ink line, glow, lying on the ground),
*Sparks* (the engine's particles, their two colours written as `#rrggbb`), *Tint* (the figure's colours lean toward one: `Actor.Tint`, with everything it wears), *Shake*
(the stage's camera, px), *Hold* (the stage's clock stands), *Light* (sky and ground turn toward a colour and back, a strong spell's: `Magic.md`, "Step D2"). What lasts goes through its parts again and again (`repeats`), after a beginning that is seen once
(`repeatsFrom`: a hero's colours leave when the body has landed; whoever lies there already has no beginning). What was seen before it and goes on after it must be at the same place in its pictures at both ends, everything else is over by then, and `stillAt` lies after it: `StageEffectRecordTests.WhatRepeatsGoesOnWithoutAJumpAndItsBeginningIsSeenOnce` holds every entry to that. Places are metres of an average man from the feet of whoever it happens to: X toward whoever did
it, Y up, Z toward the viewer; a larger body's are larger. What lasts hangs on the figure and goes with it; the rest stays where it happened (but for
what a trap or a masterwork does to whoever struck: step D2).

**Without movement** (the setting, reduced motion) each shows its one moment `stillAt` for `stillFor`, a status's as long as it lasts; no shake, no hold. Sped up,
with or without movement: only what lasts. When the page is left, what is seen once is over; what lasts is there when it opens again.

**An entry that can't be shown** (a mod's, with a colour that isn't one, a drawing's name no file can have, an outline that can't be read; a file of another kind) is left out and
said once in the log. One without parts shows nothing: so a mod silences a moment. A status's without `repeats` is seen once, as it begins.

**For whoever draws the next ones:** what glows before a body and what glows behind it don't go together in one effect: the engine's halo belongs to the nearest
light, so patches of the far one would lie on the body. A drawing's thin tips need no care; an outline has no holes (a ring is two halves: `ring` in `draw.py`).

**Changed elsewhere:** `Actor.Tint` (its metal's hard highlights lean with it), `ModelInstance.CastsShadows`, `SceneEmitter.EndStream` (a status that is over gives off nothing more), SVG path
data with numbers after a `Z` or an arc cut off is refused (it hung, or ended in an index error); `BattleMarkup.Statuses` takes a status's own icon.

Both are kinds of the editor's ("Stage effect", "Stage drawing" in New entry).

**Cost** (Release, CPU Vulkan, 1440 × 950, 16 fighters who all burn beside nobody burning): the player 0.015 to 0.03 ms a frame and 0.7 KB of garbage; the scene
up to 0.5 ms more; drawing (1.9 s a frame there) 1 to 9 % more. Not measured on a graphics card.

**Checked:** `StageEffectsTests` (17), `StageDrawingsTests` (2), `StageEffectRecordTests` (5), `SceneTintTests` (1), the records' layouts and fixtures; 120 mutations, all
noticed in the end (88 of the player, the drawings and the stage's hooks, 24 of the records' checks, 8 of the engine). The looks themselves are judged by eye.
**Read again by two others the same night** (D1, D5 and C5): twelve faults, all mended with a test each: three of them could end or freeze the game on a mod's entry; the rest were
effects that went on or came again when they shouldn't, the light manner's name on top of its number, and the sounds' three (a first turn announced twice, a fallen attacker's landing,
warnings for patches nobody has chosen yet). Of 35 rules broken for them 34 were noticed (two only after their tests were made stricter); that a battle asks for every sound with a patch couldn't show before there was one; its test came with the sounds.

### Step D2: what else a battle shows (2026-12-24, approved 2026-12-25)

Blows by weapon, shots and flasks, stances, meditation, a flight, the eight traps, the masterworks' own looks and a Sparkling enemy's golden light, all in the manner chosen (GM5-105, drawn). The user saw them all as films
from the game and named none to be made again (GM5-139 to GM5-143). A change is a change of a file: 69 entries and 54 drawings (`acts()` in `Tools/Models/stage-drawings/draw.py`).

**Which entry a moment goes by** (`StageEffects.Moments`). Of several names the first there is an entry for is seen:

| Moment | Entries, the most particular first |
| --- | --- |
| A blow that hits, a critical one, a miss | `hit-<weapon kind>` (`hit-mace`), `hit-<what it strikes like>` (`blunt`, `point`, `claws`, `shot`, `fist`, `blade`), `hit`; so also `critical-…`, `miss-…` |
| A shot on its way, a thrown flask | `flies-<weapon kind>`, `flies-shot`; `flies-<item id>`, `flies-flask` |
| The flask breaks, on everyone it strikes | `breaks-<item id>`, `breaks` |
| What a weapon does to another one beside its foe | `cleaved` |
| Guard, a blow it took; Evade, a miss it made; Meditate; Run, and its failing | `guard`, `guarded`, `evade`, `evaded`, `meditates`, `flees` (everyone of the side who stands), `stumbles` |
| A trap: as long as it waits; going off; on each it does something to; the net while it holds (sprung in its bearer's own turn, once that is over: GM5-200) | `trap-<kind>`, `-springs`, `-catches`, `-holds` (the kind in small letters: `trap-spell-rune`) |
| A masterwork: each blow with it that hits, over the blow's own | `masterwork-<key>`, `masterwork` |
| A masterwork: a blow its wearer took; what it does by itself or lays on somebody; a charge gathered; all of them let go | `masterwork-<key>-struck`, `-acts`, `-gathers`, `-lets-go` |
| A Sparkling enemy, from the moment it comes until it falls | `sparkling` |
| Whoever is raised | `rises` (GM5-181) |

**What a weapon strikes like** (`Blows.Of(weapon)`) is one list for the eye and the ear (`BattleSounds.HitOf`): the clip's name says too little, a mace swings as a sword does. A mod's kind nobody knows cuts, or is a shot if it is a
bow. Gear that isn't forged yet (`ForgePlaceholderItem`) strikes as the first kind it may become, as it is held (`WeaponMoves`).

**What the player does besides** (`StageEffects`; no field of the data is new):

- *Something flies from one to another* (`Way`): an entry named `flies-…` moves from the hand of whoever shoots or throws to right before its foe, for as long as the cue `Flies` lasts, never past it however long a frame takes, and is
  gone in the frame in which the blow is seen. An arrow points along its way as it is seen, and sticks as it flew; a flask flies in an arc; it is as large as whoever stands that far away. So the parts' places are read from what
  flies. Sped up nothing flies.
- *A poison is thrown* (`BattleBeat.Thrown`, `BeatTimes.Throw`): the hand lets go at the clip's `use`, it flies as long as a shot, then it works. One for all enemies flies to the middle one (`BattleBeat.Aim`) and breaks on each, and
  on whom it was thrown at though it does nothing to them (a mod's, whose every chance may fail). It is heard as it breaks.
- *What is done to whoever struck goes home with them* (`Along`: `trap-…-catches`, `masterwork-…-acts`): the bolt of the Sentry Trap, Hellish Rebuke's fire; so does the dust of a fall with the body. Everything else that is seen once
  stays where it happened.
- *A body that has leapt back* (Evade) is not at its place: what strikes it and what lasts on it is seen on the body (`StageFigure.Body`; a small one's leap is as much shorter), which turns where it stands; a trap, a miss and the empty outline stay at the place (`Stays`). A trap stays there also while its bearer
  dashes to a foe, steps aside or flees: it hangs on the figure's place (`StageFigure.Home`), not on the figure.

**Shape first, colour second.** *Point* a narrow stroke straight in; *blunt* a dent with cracks and dust; *fist* short strokes, a small star; *claws* four cuts; *arrow* and *bolt* stick for a moment. *Traps* lie before their
bearer's feet while they wait: jaws, a rune in a circle, a bow on a stand, a cord with a bell, a pot with a fuse, a flake, a net with stones, a whirl. *A Sparkling enemy* has a rim of light round the whole body, behind it, and stars
that come and go; Blessed has a sun behind the head and lights that rise.

**With a status on the same body** a Sparkling enemy who is Blessed has the sun over the rim's top, the rim down both sides, and both kinds of stars, those with ink the blessing's; one who is Frozen has the rim above the ice. A guard's
shield stands before the flames of whoever burns, a blow it took over both. The net over somebody Frozen shows the ice through its slanting, thin cords.

**The masterworks.** With their own look of the old game, drawn: Anvil Hammer, Giantslayer, Stunted Sword, Keening, Sunder, Jackhammer, Heartless Enricher, Bloody Mary, Golden Apex at each hit; Claw of Beowulf's mark, Royal Trident's
and Hellish Rebuke's answer, Seventh Cycle's gathering and release, Godforged Plate's ring. The others share `masterwork`, a golden star. **They wait:** Staff of the Guild, Transformer, Soulbound Barrier, Stormhide Cuirass (spells,
GM7), Impshield (GM9).

**Nothing to see yet** (the design doesn't ask for it): healing that no status gives, a potion, Mana that comes back but by Meditate, a barrier, a summon (its clip alone), a level gained, a skill (GM8), a spell (GM7), bites (no weapon
of the data bites; `Blows` has a line for them when GM9 brings one).

**Limits:** every weapon in a figure's hand is still the stand-in sword (`WornGear`), so an arrow leaves a sword. What flies goes past whoever stands between, before the figures.

**For whoever draws the next ones:** the ink is as thick on a small drawing as on a large one, so thin or small shapes (stars, drops, cords, runes) go without (`ink: false`) with a dark edge of their own.

**Cost** (Release, CPU Vulkan, 1440 × 950, 16 fighters: a trap before each of the eight heroes' side, gold round each of the eight enemies, beside nobody with anything): the player .02 ms a frame and .4 to .5 KB of garbage; the scene
no more than its noise; drawing up to 3 % more. The worst moment that can be made up (16 fighters with four statuses and all eight traps each, a bomb breaking on eight): 208 effects, 1,400 draw items against 782 and 5,241 scene nodes
against 1,513 without the traps and the bomb; the player .28 to .31 ms a frame against .08 to .12, the scene 4.6 against 4.3 ms, 3.5 MB more memory (Debug). Nothing of it stays: 40 battles of up to 60 actions left no effect, node or
drawing held. Not measured on a graphics card.

**Checked:** `StageEffectsTests` (11 new), its file `StageEffectsTests.Together.cs` (what the looks do beside one another, and when what they hang on moves or is gone), `StageEffectRecordTests` (which entries there must be),
`BattleStageNumbersTests`, `BattleSoundsTests`. 119 rules broken: 118 noticed, 16 of them only after the tests were made stricter; the last couldn't show and is gone with its rule. Every film was looked at in single frames, twenty a
second. `BattleLooksFilms.Acts` takes them again (`STATVENTURE_BATTLE_LOOKS=<folder>`, `STATVENTURE_BATTLE_LOOKS_ONLY=<pattern>`): `h-`, `k-`, `m-<weapon>` (hit, critical, miss), `f-` (flasks), `a-` (stances, flight), `t-<trap>`,
`w-<masterwork>`, `g-` (gold), `x-` (with a status). Not on a graphics card, Windows or the user's PC.

### Step D2, second part: the number, the claws, the fallen, the weather's place (2026-12-25)

**A number floats over the body** (GM5-173; on the old stage over the place): `BattleStage.Float` begins a number, a word ("Miss", "Risen", "Stunned") and a reaction's name over the head where the body is seen just then
(`StageFigure.Feet`: at its foe, on the way, aside from a miss, behind its place after a leap, but not beside a foe it strikes after one). It stays where it began (GM5-178). Skipped (sped up, no animations), over the place, where the body is in the next frame. *At the place
stay* (GM5-179) the plate with the bars and the name, the statuses' icons, the ring and the arrow over the target: there a fighter is clicked and comes back to, and plates that went along would slide over a foe's. Without figures all
is as before.

**What bare hands strike like** (GM5-174, GM5-175): `effect.unarmed-name` version 2 has `strikes` (`claws`, `blunt`, `point`, `blade`; empty: fists; the last one named counts; a choice in the editor's form). Its `name` may be empty: then
the hands keep being called "Unarmed". It goes `RaceTotals.UnarmedStrikes` → `Weapon.Strikes` → `Blows.Of`, so the blow is seen and heard by it; no rule reads it. Version 1 reads as fists.

| Who, with nothing in hand | Strikes like |
| --- | --- |
| Half-Beast | claws, called "Claws" |
| Lizardman (claws and a tail in its look) | claws, still "Unarmed" |
| The other 26 races | fists, "Unarmed" |
| Whoever has the class Beast (`natural-weapon` "beast-claws") | claws, as a weapon of 2 AP |
| 56 of the old game's 174 enemies, by their `naturalWeapon`: 55 "beast-claws" (dragons, wolves, bears, griffons, harpies, treants, trolls, demons …), Anatemis "stardragon-claws" | claws |
| Sunhorn Stag "sunhorn-antlers", Vulcanic Ram "vulcanic-ram-horns" | a point; something blunt |
| 28 enemies with nothing in hand and no natural weapon: 17 elementals and spirits, 4 dryads, 4 undead, Tide Siren, Abyss Witch, Ur-Mat | fists; for GM9, with each one's figure and moves |

Nothing bites or strikes with its tail in the data. Claws sound as blades (`SoundNames.BladeHits`), a wolf's too.

**Whoever falls beside its foe lies there** (GM5-176; the old stage: thrown back to its place while falling). A trap or an answer fells it more than half a metre from its place (`StageFigure.Away`): it lies down beside the foe
(`LieAt`), dead or, a hero, lying; the body itself, also of one who had leapt back before. Where: `BattlePlaces.SpotOf` tries spots .6 to 2.4 m up and down the stage from where it was struck, or 2.2 m further back, and takes the nearest that keeps .8 m from the bodies and .5 m from every
pair of feet: the others' places, the foe's, and where each of its side that still stands would come to strike that foe. The spot is kept as a share of the stage, so a resize or places formed anew don't move the body.

- *At the place stay* the plate (`is-fallen`, not to be clicked), the bars, the ring, a trap that waits: the plate says who, the body lies elsewhere.
- *Raised* (`Raise`): it gets up where it lies (until the clip is in: stands there), then goes home with the way back's move (`ComeHome`); the next beat waits for both (`ReadyIn`). Without a sound of its step.
- *An enemy or a summon* fades where it lies. *A victory:* the living cheer, the fallen lie on.
- *The page hidden, "Speed up" pressed:* in mid-fall it lies at its spot, while it goes home it is home. *A battle left and entered again, or opened from a save:* it lies at its own place, since the battle doesn't know where it fell.
- *Measured* over all formations of 2 to 8 against 1 to 8, each foe, three sizes of the stage: of the first three to fall at one foe (648) nobody lies in another or under somebody's feet, three lie 2.2 m further back; from the fourth
  on (360) at most one touches another. Six in the smallest window are crowded but side by side.
- *Left so* (GM5-188): a summon that comes later forms the places of its side anew. Measured over parties of 2 to 6 against 1 to 7, the first two to fall at each foe, three sizes of the stage (252 bodies each): an enemy's summon brings
  somebody's feet to within .3 m of 14 to 16 % of the bodies (within .15 m, so into it: 8 to 10 %), a party's summon to none. It looks like standing over the fallen, the feet beside or behind the body, the plate over it. Whoever
  strikes the *next* foe comes that near to 4 to 6 %, an enemy on its way to a hero to 5 to 13 %, each for the second of its blow.

**The weather beside the header** (GM5-154): `#battle-weather`, left of "Combat active", as the map's header has "Dusk · Light Rain"; the light's word comes with GM4's time of day. There only while `Battle.Weather` is one
(`BattleScreen.RenderWeather`, with everything else the page writes): nothing in a cave, the new one as somebody changes it, the place's own again as that ends. Pointed at or with the focus (it is the next after the header's button; the
focus goes back there if the weather ends under it) it says "For everyone in the battle" and a line for each thing it does, from the kind's numbers (`BattleTexts.Weather`):

- the elements' spells, those with the same on one line, the best first: "Dark, Death and Blood spells deal 10% more damage"; what every spell has is added to each, and the rest are "All other spells";
- what else it changes, in the words consumables have (`EffectWords`): "−20% Accuracy with ranged weapons", "+15% healing received", "Spells cost 20% less Mana"; in its own words "Spells miss 10% of the time" (a potion says "spells
  aimed at you") and a damage for every attack; "Changes nothing in battle" for a kind that has nothing (Overcast).

`EffectWords` learned what only weathers have: a kind of weapon or attack, one element's power, cost or damage taken, a cost that rises, the permanent percentages. No consumable's words changed. In a window up to 650 wide it stands in
the first line, and what it says hangs under the title from the window's edge. A window over the battle (to choose an item, what was won, the settings) covers it and its words, as it does the whole page: `z-index` 30, over the stage's 0
and under the windows' 40.

**Checked.** `BattleWeatherScreenTests` (every one of the 23 kinds' lines, a mod's kind with every effect a weather may hold, five window sizes in both themes, pointer and keyboard, a window over it),
`StageFiguresTests.WhatFloatsIsOverTheBodyWhereverItIs`, `.WhoeverFallsBesideItsFoeLiesThereAndGoesHomeOnceRaised`, `StageEffectsTests.BareHandsAreSeenAndHeardAsWhatTheirRaceStrikesWith`, `RaceRecordTests`, `RaceTotalsTests`,
`BattleShowTests`. 44 rules broken one by one, all noticed. *A second look* the same day: up to 45 made-up actions in each of eight battles of up to 14 (falls at foes, risings, summons of both sides, the pace, the page and the window's
size changed in the middle): at rest everybody who lives stood at their place, every fallen hero lay on the stage, nobody struck while lying. 19 further rules broken: 13 noticed, 5 of them only by tests added for it; of the other six
five change nothing in a battle, and one has no test: from half a man's metre on, not half its own, a small fighter counts as away from its place.

### The moves that waited for Blender (2026-12-25)

**Whoever is raised gets up** (GM5-92, GM5-180); **a spear or a lance in both hands thrusts** (GM5-182). Both clips are keyed and approved; they aren't in the pack, and both moves are off, until the PC has done its part (below).

- *The clips* are samples of the keying kit (`Tools/Models/humanoid/clips/kit/`): `rise` (`rising.py`, 78 frames, marker `stands` at 64) from `death`'s last pose over the right hand, the left foot planted, the right leg drawn through under
  the hips, the right knee and up into the ready stance; `thrust-two-handed` (`melee.py`, 46 frames, `step` 14, `hit` 16): the left hand lets go as the haft is drawn back, takes it .44 m ahead of the right and lets it slide through to
  .13 m while the right arm drives it home. A clip in a module's `samples()` can be written, baked, measured and shown by its name; `list`, `check` and `keyed.json` don't know it.
- *The machine* (`battle.json`, in the pack): `death` → `rise` once it isn't `dead` and the fall is over (exit 1, .1 s), `rise` → `none` from .83 (`stands`) in .25 s, so that the arms ease into the weapon's hold; `thrust-two-handed`, a
  trigger as `swing-two-handed`. A state's clip is looked up when it is entered, so a library without the two is as good as before.
- *The switch:* `StageFigures.Newer`, empty. `BattleFigure.GetsUp` and `WeaponMoves.BothHandsThrust` in it turn a move on, played only if the library has its clip (`Plays`). Off: whoever is raised stands at once in a new body, a spear in
  both hands swings while its blow is drawn as a thrust.
- *Raised* (`BattleFigure.Rise`): as soon as they lie there (raised in the middle of the fall they fall on first), where they lie; nothing they were before is left but the place an evade had taken them to (GM5-185). What comes next on the
  stage waits until they stand (GM5-184; `BattleShow.Rising`, `StageFigures.RisesIn`: what is left of the fall, and `stands`, 1.07 s). Raised in the breath they fell in (a Phoenix Plume as a turn starts), they fall and get up in two beats; also if the machine never saw the fall between (`Rise` lets it begin first, `Falls` counts all of it). While the clip is off they just stand, as before. A foe raised while it fades is whole again. Sped up, still, or the page opened again, they stand at once.
  Whoever is saved in the moment of the blow (the Phoenix Tonic) never fell: they flinch (GM5-183).
- *The thrust's reach* (`BattleStage.ReachOf`): 2.1 m, a spear's point at the hit; a sword's 1.35. A lance's is .5 m farther (its point comes out behind the foe), the stand-in sword's .8 m nearer: it is to come from the weapon's model once
  the stage's hands hold them.
- *Where the moves and the looks meet:* a trap the rules keep for whoever is raised is gone while they lie and waits at their place again once they stand; a blow at whoever is getting up waits until they stand, and sets the trap off then.
- *The look of whoever is raised* (GM5-181, in since 2026-12-25): a shaft of light, a golden body for .7 s, motes that rise, light dust as they stand. The moment is `Moments.Rises`, the drawings `shaft`, `motes`, `dust`, the entry
  `Assets/Data/data/battle/stage-effects/rises.json`. Until the move is packed it is seen on whoever stands there at once:

  | Part | From | Values |
  | --- | --- | --- |
  | `drawn`, `shaft` | 0 | `every` .14, `size` 3, `place` −.5, 1.5, −1.15; `gold` `#e9b52f`, `light` `#fff3c4` |
  | `tint` | 0 | `lasts` .7, `colour` `#ffe9a0`, `share` .7, `eases` .45 |
  | `drawn`, `motes` | .12 | `every` .14, `size` 1.5, `place` −.45, .75, .95; `light` `#fff3c4` |
  | `drawn`, `dust` | .5 | `every` .08, `size` 1, `place` −.3, .36, .5; `dust` `#fbf3df` |

- *Found on the way:* `bake.py`'s `solve_leg` turns a thigh over by 180° when the foot comes nearer than about .19 m to the hip; neither the kit's measure nor the committed clips' tests see it (`rising.py` refuses such a pose itself).
- *Tests' stand-ins:* `NewerClips` (game tests) gives the library with both clips, as long and with the same markers, until they are in the committed one; `HumanoidClipList.Awaited` (engine tests) names them for the machine's tests.
- *Checked:* the sources are what the kit writes now, the get-up begins where `death` ends (.03° at most), the thrust begins and ends within 1.3° of its hold; films made anew are those the user saw.

**On the PC:**

1. `melee.py`, `rising.py`: both clips from `samples()` to `sources()`; `make-humanoid.sh keys rise thrust-two-handed`; `make-humanoid.sh measure --record`.
2. `HumanoidClipTests.cs`: `HumanoidClipList.Awaited`'s entries into `All` (34 → 36, in `TheLibraryHoldsEveryClipOfTheList` too); `SecondHandGripTests`' `Held`: `thrust-two-handed`.
3. `make-humanoid.sh build clips` (all clips are one file, `Assets/Models/humanoid/clips.glb`; made on a cloud machine 28 of the 34 others come out up to .001° apart, one .07°, so it wasn't), `make-models-pack.sh`, the clips' scenes for
   Blender (`make-blender-references.sh`), the two test projects.
4. `StageFigures.Newer`: `BattleFigure.GetsUp`. `WeaponMoves.BothHandsThrust` only with the real weapon models in the stage's hands (GM5-182).

### The way home first, the run out of a daze, the toxin's words (GM5-194 to GM5-196, 2026-12-26)

The cloud session, on lavapipe; not run on a graphics card, Windows or the user's PC.

- **GM5-194, the toxin's text.** "… Lasts 1 turn. Bosses are only half as likely to be stunned." (`consumable-paralytic-toxin.json`; the rules are as they were: 18 % for 35, both AP, 1 turn.) Two other places said
  otherwise and go with it. The line under its picture in the inventory and the shops, "Poison · thrown at an enemy · 1 AP in battle · half strength on bosses", ends after "1 AP in battle" for a poison that takes AP
  (`ItemRules.ConsumableUsage`). The log said "Paralytic Toxin (half strength) roots …: 2 AP lost" and names it without the bracket now (`Battle.Throw`: what takes AP is told as of the whole poison). The other eleven poisons'
  sentences are true, their numbers and turns are halved; the traps' texts don't speak of bosses.
- **GM5-195, the way back first.** A beat may wait (`BattleShow.Waits`): an evade until its fighter is home from its own blow, a flight until the last of the party who still stands is (how long, the figure says;
  since GM5-197 for whatever holds it up: `StageFigures.MakeReady`). The beat as a whole waits, up to 0.37 s: the sound, the dust and the dashed outline begin with the leap or the run, in the same frame (the sound is heard in the next, as every one of the stage) and at the very end of the clip; the line in the log, the banner
  "Escaped" and whatever comes next follow it as far behind as ever. No word floats up for an evade or a flight. What the page writes at the click (AP, buttons, the plate's icon) it writes at the click, as before.
  - *At any speed:* asked anew each frame, on the stage's clock, so "Slow", a long frame and a page that stands still change nothing. With "Reduce motion", without combat animations and with "Speed up" nothing waits: all of it is
    shown at once, also from the middle of a wait. A page closed meanwhile drops it. Whatever was reported after it (a blow, a fall) stays behind it; shown at once, whoever fell lies there.
  - *As before:* an evade or a flight without a blow, somebody else's evade during the way back, a guard. A party runs together, so those who stood ready wait for the one who comes home.
- **GM5-196, stunned and running.** Whoever is stunned stands up from the daze and runs, from the same frame and as far as the others (`StageFigure.Flee`). The net over it and what is seen of a status that stuns (Frozen's ice and tint, a
  mod's further stacks) go with the pose (`StageEffects.EndDaze`); a Burning runs along. There are no stars on the stage. The icon on the plate goes as the battle ends, as every status's did and does: the rules take all of them then.
  *Enemies never flee:* only the hero's side can (`Battle.Run`), and no enemy's judgement knows it. The stage would show it the same way.
- **Films** (`BattleLooksFilms.Acts.cs`: `a-evade-after-blow`, `a-flees-after-blow`, `a-flees-net`, `a-flees-frozen`), looked at picture by picture. Before: the outline and the dust halfway to the foe, the leap 21 frames later; the netted
  ally slides off bent over, net and all. After: the outline where the hero stands, who leaps out of it; both turn in the same picture and the dust rises behind them; the net and the ice are gone as she straightens up to turn. (The earlier film of the
  frozen one shows the ice running along, not the pose: its made-up status didn't stun yet.)
- **Held by** `BattleShowTests.ABeatWaitsUntilItMayBegin`, `BattleFigureTests.ItSaysWhenItIsBack`, `StageFiguresTests` (home first, the evade and the flight each in a battle of its own, at 60, 37, 10, 2.5 and 1.7
  frames a second and slowed; only whoever is on the way back; the last of the party; shown at once, dropped, fallen; the stunned one's run), `StageEffectsTests.WhatDazesSomebodyIsntSeenAsTheyRun`, `ItemDataTests`, `ConsumableTextsTests`, `BattleItemsTests`; the old log's one line that differs is counted in
  `OldStoryTests`. 27 rules broken one at a time, all noticed
  (a flight that waits for nobody fails at all six settings).
- **Where the gap is left** (every pair of what came before and an evade, a flight or a guard, reported in one go, 60 frames a second; nothing changed). The sound comes before the figure moves, after: a critical hit (evade and flight 19
  frames, guard 10), a failed escape's stumble (23 and 14), one's own blow (guard 12): these are GM5-197, answered "all of them wait too". And after the step forward from one's last evade as the new turn begins (evade and flight 20 frames, 0.33 s,
  guard 11), which the question didn't name and the answer covers ("Sound, dust and movement always start together"): whoever evades turn after turn and is quick saw it. All of them are closed since: the next part. No gap after an ordinary hit, a drink, a throw, Meditate or a guard. A bow's shot wasn't measured.

### Whatever holds a figure up is over first (GM5-197, GM5-200, 2026-12-26 and 27)

The cloud session, on lavapipe; not run on a graphics card, Windows or the user's PC.

- **What it does.** An evade, a guard and a flight wait until nothing holds the figure up any more, by the wait GM5-195 built (`BattleShow.Waits`). The stage asks the figure's state machine, not a list of cases: `StateMachine.AnswersIn` goes
  through what a layer does next twice, as it does anyway and as if it were told now, clip after clip, up to the first transition it takes only when told; that is how long the beat waits. So a mod's or a later clip is covered with its own length.
  `BattleFigure.TakesIn` (a stance) and `RunsIn` (a flight) ask it, `StageFigures.MakeReady` (was `HomeIn`) hands the answer to the show; `BattleFigure.Returns` is gone.
  - *Never longer than the gap was:* the beat begins at the very moment the clip begins, within the frame. *Never endless:* the wait ends with the clips; a machine that goes round in circles, or can't do what it is told, holds nothing up. On a stage without
    a size (a mod's sheet hides it) no clip goes on, so nothing is waited for: since GM5-195 the battle would have stood still for good. *A flight* waits for the last of the party who stands (GM5-198), now also for an ally's stagger.
- **Beside it, by the same "always".** *Whoever guards in the turn they evaded in* stood behind their place, sound and shield 28 frames before the guard: they step forward first. *Whoever evaded last turn, is hurt or struck critically before their new turn and evades
  again* never leapt: the clip that ended left them in the evade, while sound, outline and dust played alone at the empty place (2 of 37 evades in played battles). They come forward first too and leap from there, as if one had pressed a moment later (`TakesIn`).
- **A stun in the middle of one's own turn** (GM5-200, "Dazed after the turn"; a net as one strikes its bearer). `BattleBeat.TurnOver` marks the first beat after a turn's end; `StageFigures` keeps whose turn is shown and what stuns them in it, and only as that beat begins are
  they dazed, with the net or the ice on them (`DazesLater`, `EndTurn`; `StageEffects.Bear`). Until then nothing of it is seen on the body, also at rest and after the page was closed; not at all if it is over by then or they fell. The net still springs as they strike; the plate's
  sign and the log tell of the stun at once, as before. So nobody is shown dazed in a turn of their own, also not who acts in spite of an older stun (Steadfast) or has the turn after a lost one in the same report. Outside of one's own turn: dazed at once, as before.
- **Measured** (46 things before × evade, guard, flight, in one report, 60 frames a second). Frames from the beat to the clip before; after, 0 for all 138, and every evade leaps from its place to 0.85 m
  behind it, but the five of somebody who has the stance already (GM5-201). The first measurement took the state `evade-hold` for the movement and so didn't see the two evades above that nobody leapt.
  One's own blow, miss, fists, two blows: guard 22. A critical hit: 20, an arrow's 25, without a turn begun after it 27. A stumble: 24. The step forward from the last evade: 21; struck on that way, the guard 36 (poison) or 48 (critical).
  Not known before: poison's hurt as the turn begins 8, an arrow's 4 (11 without the turn), an ordinary hurt without a turn after it 6. Guard after evade and blow in one turn: 50; beside a foe felled and raised: 9. A net's stun in one's own turn: evade 32, guard 22.
  A turn lost and the next in the same report: evade 31, guard 21. *No gap, nothing waited for, before and after:* the bow's and the crossbow's shot, every throw, a trap laid, a drink, a skill, Meditate, a miss, an ordinary hit before the turn, a guard before.
- **Played** by the rules through the page, somebody pressing at random. 12 battles: 87 stances and flights, each in its clip's frame or held already, the longest wait 29 frames; with the waits off, 9 come too early. 12 more with poison, nets, "Speed up",
  pace, animations and page switched at random: of 86, 70 in the beat's frame, 12 held already, 4 a frame later (three as the page opens again, their sound with the clip; one as a heavy blow's hold ends). At rest everybody is as the battle has them.
- **Films** (`BattleLooksFilms.Acts.cs`: `a-guard-after-blow`, `a-evade-after-critical`, `a-evade-again-after-critical`, `a-net-in-ones-turn`), looked at in single pictures. Before: the shield is up while the hero walks back; outline and dust are gone
  when the leap comes. After: the shield as the hero stands in place, the outline and the dust with the leap; with the net's stun the hero strikes, walks home, leaps, and the net falls on them as the foe's turn begins.
- **Held by** `StateMachineTests.ALayerSaysWhenItWouldAnswer`; `BattleFigureTests.ItSaysHowLongItIsHeldUp`, `WhatHoldsItUpIsWhatHasToEndFirst`; `StageFiguresTests`: `WhateverHoldsSomebodyUpIsOverFirst` (was `WhoeverEvadesOrFleesAfterTheirOwnBlowIsHomeFirst`; an evade counts only as a
  leap), `OnlyWhatHoldsThemUpIsWaitedFor` (was `OnlyWhoeverIsOnTheirOwnWayBackIsWaitedFor`), `APartyRunsOnceTheLastOfItIsReady`, `WhoeverGuardsAfterTheirEvadeComesForwardFirst`, `WhatWaitsIsShownAtOnceOrDropped`, `AStageWithoutASizeWaitsForNobody`, `ADazeThatIsOverHoldsNobodyUp`; the
  daze by four tests that begin `WhoeverIsStunned…InTheir…Turn` or `WhoHadATurn…`, `ANetHoldsWhoeverStruckOnceTheirTurnIsOver` (the rules' own) and, over a whole battle, `OfAWholeBattleOnlyWhatTheBattleHasIsLeftAfterEachAction`.
  67 breaks, each noticed: 33 of the wait, 34 of the leap and the daze. Six went unnoticed until their tests had cases more.
- **Run:** on the last commit's code 575 of the game's tests (figures, stage, effects, sounds, pace, log, screens), all pass. The engine's 539 on animation ran before the leap and the daze, which touch none of its code: 538 pass, `SpringReferenceTests.TheScenesAreWhatTheTestsMake`
  fails here without this step too. The first 12 battles and the two first films are of the code before the leap and the daze, all else of the final game code. The whole suites didn't run. No data file changed.

### Steps D3 and D4: the statuses and the reactions (2026-12-24, approved the same day)

Every status and every reaction of the game has its look, all in the manner chosen (GM5-105, drawn). They are on; the user has seen them all on a page (`statuses-reactions.html`, numbered 1 to 24:
the statuses in the game's order without Burning, then the reactions in theirs). One proposal each: "All good & recommended". A change is a change of a file.

**Data only, but for three rules of the player** (`StageEffects`):

| Rule | Why |
| --- | --- |
| `status-<id>-2`, `status-<id>-3`: what each further stack adds, seen beside the first | Exposed, Cracked, Chilled and Hexed have stacks. No new field: a file more. A stack without a file adds nothing |
| `status-<id>-acts` also when a status goes with what it cost: the Action Point of a shock (`ActionPointLoss.Shock`), the turn of a stun (`TurnLost`) | Shocked and Frozen do nothing else at a turn. Whoever stands fast loses neither, and nothing is seen |
| Whoever drinks of what a status took from another shows nothing | Bleeding heals whoever caused it, with the same cause: they would have bled as well |

And a mend: what lasts could be gone for one frame between its end and its beginning (the time added up came out a hair short).

**The statuses.** Shape first, colour second. Each has a place of its own on the body, so that three or four fit on one fighter:

| Where | Which |
| --- | --- |
| at the feet, on the ground | Soaked's puddle, Chilled's ice (stack 2 higher, behind), Rooted, Frozen's crystals (before and behind) |
| round the legs | Off-Balance's wind |
| on the body | Cracked (one crack a stack: chest, thigh, hip), Bleeding's three cuts at the hip, close together (a body from the side is no wider) |
| behind the body | Burning, Blessed's sun (at the head), Frozen |
| beside the head | Hexed's eyes (one a stack) |
| in a ring round the body | Exposed's wedges (one ring a stack), Shocked's strokes (large ones for a moment, a small spark in between) |
| falling past it | Soaked's drops, Chilled's flakes, Withered's leaves; Blessed's lights rise: only what is good goes up |

**What gives way:** the figure's colour is the strongest tint alone: Frozen .8, Withered .5, Chilled .3 to .6, Soaked and Shocked .3, Hexed .28, Cracked .22, Exposed .16, Bleeding .15, Blessed .12.
What stands in front (z .9) covers what lies on the body.

**The icons:** harm on paper, the good one gold on dark green. Read at 21 and 34.65 px.

**The reactions** are over in 0.6 to 1.1 s (a test holds them under 1.5). Those that reach others (Wildfire, Electrocute) throw their fire and sparks to both sides on the one it happens to; the
others are seen to get the status, or their number. Blood Harvest's drops fly toward whoever struck (X), as far as 2.6 m; not to their very place.

**For whoever draws the next ones:** a shape's own lines mustn't cross (its triangles come out as a tangle: the flakes did). The ink is as thick on a small drawing as on a large one:
below a third of a metre it eats the shape. What lies on the body like a crack goes without ink (`ink: false`) with its own dark line and one light edge.

**Limits:** a part hangs on the figure's place, not on a bone: cracks and cuts stay upright while the body leans into a blow. A frozen figure still breathes. Nothing is drawn between two fighters.

**Cost** (`BattleLooksFilms.Costs`: sixteen fighters, on the processor's Vulkan of a cloud machine under load): all of them burning costs the player's own work 0.03 ms a frame and 0.7 KB; four statuses each
(64 lasting effects, 899 items instead of 306) 0.05 to 0.07 ms and 2.1 KB. The scene's own preparation stays at 1.3 to 2.1 ms with or without them. What the GPU needs wasn't measured on a real one.

**Checked:** `StageEffectRecordTests` holds the list to the game's own statuses and reactions (a look and an icon for each status, a file for each further stack and none above the most, `-acts` just where a
status hurts, heals or costs something, a reaction over in under 1.5 s, no drawing unused); 19 broken entries, all noticed. `StageEffectsTests`: three new facts (stacks, what acts, no empty frame in what
lasts); 18 mutations of the player, all noticed. Every film was looked at in single frames (the reactions' twenty a second, the statuses' five to ten), by day; the walls of many fighters by day and by night, and stills in the pure side view.
`BattleLooksFilms.Elements` takes the films again: `STATVENTURE_BATTLE_LOOKS=<folder>` and `STATVENTURE_BATTLE_LOOKS_ONLY=<pattern>` with `s-<status>`, `r-<reaction>`, `c-<several>`, `w-<wall>`, `icons`;
`costs` measures. With the final stage (side view, mannequins) of the same day: 600 tests on lavapipe, all passed.

### Step D5: the battle's sounds (2026-12-24; chosen the same day: `a` everywhere)

**The list.** One sound for each thing that happens on the stage, as few as say it; none for what has one (the buttons `ui-press`, the windows `ui-open` and `ui-close`, a refusal
`ui-refused`):

| Moment | Sound | When, and why |
| --- | --- | --- |
| A blow or a shot hits | `hit-blade`, `hit-blunt`, `hit-point`, `hit-fist` | As its number shows. What strikes decides, whoever strikes: 23 weapon types and the beasts' four in four groups the ear can tell apart |
| It is critical | `critical-hit` | Laid **over** the hit, in the same moment: four hits and one layer instead of eight sounds |
| Whoever is hit guards, and the guard took something | `blow-guarded` | Laid **over** the hit (and the critical's layer), in the same moment: a shield's knock (GM5-116). So a guarded blow is about 2 (sword, arrow) to 4 dB (mace, fist) louder than another; the user wants it so (GM5-123) |
| It misses | `miss` | In place of the hit: the weapon cuts the air. One for all weapons |
| A bow or crossbow lets go | `bow-release` | The arrow is on its way for .16 to .38 s; without it the hit would come out of nowhere |
| Guard, Evade | `guard`, `evade` | Guard as the arm is up (.15 s), Evade from the leap on, its landing in the sound |
| Somebody falls | `fall` | .43 s after it is seen, as the clip's body reaches the ground |
| A potion drunk or handed to an ally | `potion-drunk` | |
| A poison, flask or powder on an enemy | `flask-broken` | As it breaks, after its flight (step D2) |
| A trap laid; it goes off | `trap-laid`; `trap-sprung`, `trap-sprung-cord`, `trap-sprung-rune`, `trap-sprung-smoke` | It goes off .12 s after the blow that set it off, so that both are heard. By what it is made of (GM5-117, GM5-122): iron jaws for Spring Trap, Sentry Trap and any kind added later; a cord for Tripwire and Weighted Net; a rune for Spell Rune Trap, Frost Glyph and Gravity Well; smoke for Smoke Trap |
| An attack from near | `step`, twice | The dash's last step, which carries the blow, and the landing back (softer). Also the stumble of a failed flight. Whoever fell of its own blow (a trap, spikes) doesn't land. Very soft (−39.5 dB); "none" is a good answer |
| Meditate | `meditate` | As the kneel begins; the Mana comes at .7 s |
| A turn of the player's heroes | `hero-turn` | With the banner: the player is needed now. The enemies' turns are silent |
| The battle begins | `battle-begun` | It stands for the first turn too: where a hero has it, no `hero-turn` with it, however much the turn's start brings between the two |
| The party flees | `flight` | As they run. "Escaped" itself is silent |
| Victory, Defeat | `victory`, `defeat` | .3 s after the banner, once the last one is down |
| An elemental reaction | `reaction-<id>`, twelve | GM5-3 has each with a burst and a sound of its own. A mod's reaction brings its own patch by its name. Not heard before GM7: only spells set them off |

**Silent on purpose:** the swing itself (the hit or the miss says it), HP and Mana that come back, lifesteal, a barrier, a status that takes hold or ends (its icon; GM7), a skill
(GM8), a summon, a rise, a turn lost.

**Nothing sounds twice:** all of it comes from the show alone (`BattleShow.Cued`), nothing from a figure. The clips' markers are where the show has its times from (`BeatTimes`), so the
sounds fall on the figures' moves; an `Actor`'s own sound table (`Actor.Sounds`, the clips' effect marks) stays empty for the battle's figures. So it also sounds without figures, and at any pace.

**The wiring** (`Screens/Battle/BattleSounds.cs`, one line in `BattleScreen.Attach`): `BattleSounds.Of(beat, cue, skipped, …)` gives a moment's sounds, `HitOf(weapon)` the group of a weapon by `Blows.Of` (step D2), which the looks go by too (a
mod's unknown one cuts, or pierces if it is a bow), `SprungOf(kind)` a trap's (a mod's trap has the effect of one of the eight and sounds as that one), the rest is when and how loud. `SoundNames.Battle` lists the thirty-seven in the page's order, the four of the second page beside those they go with; `SoundNames.BattleSilent` those the user
wants none of. `GameUi.SoundNow(name, volume)` plays at once, past `GameSounds`' "one sound for each action": what happens on the stage isn't what the player did. A sound of `Battle` without a patch in
`All` is left out without a word in the log (`SoundNames.BattleUnheard`): none today. `BeatTimes` knows two markers more (`death`'s `fall`, `stumble`'s `step`).

**What the guard took** the rules say: `StrikeLanded.Guarded` is true when the one struck stands in Guard **and** loses less by it, before barriers. The blow is reckoned twice, as it is and as if its target took no
stance (`Hit.PastStance`, `Battle.WorkOut(fighter, stance)`; nothing is drawn, nothing changes); so there is no knock where the guard's Armor did nothing: a blow that pierces all Armor or that nothing lessens, one that does
nothing or only its 1 damage, a fighter without Armor, a miss, a spell. What a class gives "while guarding" counts in both; only the stance's own share of Armor decides. The Noble Hero's second strike (`StruckAgain`) has no
sound of its own, so no knock either. A skill of GM8 that strikes goes through `Strike` and needs nothing.

**Thinning**, all in `BattleSounds` as named numbers:

- In one moment each sound is heard once: ×1.2 for two, ×1.4 (3 dB) at most for three and more.
- At most four different ones, those that say most (`Weight`: begin and end, then critical and fall, reactions and traps, hits, the rest (a guard's knock among them, so it is left out before its blow is), a turn, steps); three or four are each a little
  softer (×.82, ×.71), so that they don't add up to a crash.
- The same sound not again within 120 ms; from then on half as loud, as loud as ever after 400 ms.
- **"Speed up", no combat animations, reduced motion:** only what came of it, no steps and no shot leaving; what falls into the same 120 ms is heard as one moment. So a sped-up fight is at most
  eight soft moments a second, not a rattle.
- The page hidden: silent, also what was on its way.

**How loud.** Levelled as GM1's to GM3's sounds (`Docs/Audio.md`, "The game's sound effects": the mean of the K- and A-weighted loudness over the loudest 100 ms, at the first start's
effects 60 %). The interface is at −31.5 dB, what is heard often at −34.5. Here: **hits, critical hits, reactions, a trap that goes off, beginning and end −28.5 dB, 3 dB over the
interface** (a blow has weight; it still lies under the music); flask −29.5; fall −30; guard, evade, shot, potion, trap laid −31.5; miss, meditate and a turn −33.5; steps −39.5. No patch peaks above −12 dBFS,
so some short or low ones stay a little under their mark (the table): the mix has no limiter. A critical hit at its loudest
peaks at −7.4 dBFS, −2.9 with effects at 100 %; only four at once at "Speed up", each many times over, at 100 % could touch the top. Hits vary by chance by ±5 % in pitch and ±10 % in loudness, a miss ±8 %, steps ±10 % and ±20 %, the others ±3 to 6 %.
Most are over within .3 s; evade, fall, potion, flask, reactions, the beginning, the flight, meditate and the ends take longer, at most 1.2 s (the table).

**The patches** are the first of two or three candidates each, 87 in all, heard on a page (GM5-112), and four times three on a second one; what each is, its level and its measures: `Docs/Audio.md`, "The game's sound effects". The others are in the
history (`Docs/Game/Battle-Sounds.md` at `d786b3ae`; their files on the branch `claude/eloquent-planck-snimdz-wip`, `wip-d5-sounds/`).

**Checked.** The user heard them on the page, nobody in a battle yet. Rendered by the engine's own graph and in Chromium's OfflineAudioContext: all 87 the same within Chromium's summing order (at most 1.2e-7). Spectrograms of all
looked at. By octave bands and envelope (the towns' measure) the recommended ones are at least as far apart as the nearest two of today's twenty (6.1); of all 87 the nearest pair of two different sounds is `hit-blunt-c` and `step-c` (5.3: wood on wood, 11 dB apart in loudness).
`BattleSoundsTests` (17): each moment's sound and frame, what is silent, what is left when skipped, every weapon type of the data, a fight as heard, a refusal, the thinning, "Speed up", no animations, the hidden
page, a battle without patches; a guarded blow told by a real fight, each kind of trap, what goes first of too much at once; `SoundNamesTests`: the thirty-seven, the last twelve the data's reactions. A sound asked for now has its volume and isn't weighed with the player's action (`GameSoundsTests`). Broken on purpose: 91 places, all noticed in the end (four first
showed a missing test, two rules that did nothing were taken out). The page: all buttons play and end in Chromium (Electron); looked at at a phone's 390 and 340 px, light and dark.

For the knock and the traps 44 more places, all noticed but two that change nothing (whether the one struck guards is asked first only to spare the second reckoning; the rule: `BattleBlowsTests.ABlowTellsWhetherAGuardTookSomeOfIt`).

**Seams:** a skill's or a spell's sound (GM7, GM8) is a line in `Of`; so are healing, a summon, a rise. An effect (D1–D4) needs none of its own. A longer sound than its beat goes on under the next one.

### The answers in the log, the words and the rules (2026-12-24)

**In the log** (`BattleStory.cs`; every sentence: `Combat-Log.md`):

- **Names** (GM5-97): an enemy has the name that stands on its plate, in the turn list and in the window: "You attack Bandit Captain with Longsword: 23 damage."
  `Named` says it for everybody but the hero, who stays "You". Several alike have numbers, which the battle gives them (GM5-133,
  "Everybody's name and face"), and "Combat begins against Bandit ×3." folds them.
- **Grammar:** names stand without an article, as on the plates (none of the bestiary's 174 begins with one). The possessive is always "'s", after an s too
  ("Goblin Boss's turn"), as the game writes elsewhere. A name with a comma in it (six in the bestiary) is closed by one inside a sentence: "Gaian, Avatar of the Land,
  attacks you", but "You attack …, Avatar of the Land: 5 damage", "…, Avatar of the Land's turn". `Named` marks such a name, `Closed` sets the comma or leaves it.
- **Numbers** (GM5-102): the HP an enemy gets back, gives or loses to a thing that burns it are told as everybody's: "Bandit Captain restores 20 HP.",
  "… loses 5 HP to Burning Brand (3 absorbed)." What an enemy drank and what it strikes with stay unsaid, as before.

**Words** (`BattleTexts.cs`):

- The sheet's button says whose turn calls the player (GM5-69): "Your turn", at a companion's "Mira Fenwick's turn", the banner's own words (`Banner`).
- A grey button names what forbids the action (GM5-74): "Pacifist forbids it" (`Battle.ForbiddenBy`). Of several the first that forbids this very action: the
  fighter's own passives, its running skills, others' auras, what was put on it. One without a name: "A class or a skill forbids it", as before.

**Rules:**

- **Nobody without spells drinks for Mana** (GM5-78): `Judgement` counts its own side's Mana for nothing, whether it comes back at once or over turns. It holds for
  whoever chooses for themselves, summons of the player's side too. What gives HP as well is drunk for those. Until GM7 nobody has a spell.
- **A running skill can be stopped** (GM5-62): `Battle.SkillEnds.cs`, `StopSkill(id)` and `WhyNotStopSkill(id)`, in its user's own turn, for nothing, no action to
  foretell, and no class can forbid it (a skill that forbids everything could else never be stopped). It is as if it had run out: what comes at its end comes, it was used and
  rests as long, what it has put on somebody keeps its time. One that waits for a blow (World Saver: no turns, no attacks, `NextDamageUnreducible` or
  `NextDamageOverload`) gives nothing when stopped: what its end brings is that blow's. Told: `SkillStopped` ("You stop Rally the Line."), then `SkillEnded`.
  The button waits for GM8's bar; others don't consider it.
- **What ends with its user** (GM5-61): no such kind existed (an aura ends with its bearer, an effect put on somebody lasted its time). `ClassSkill.EndsWithUser` is one: what
  the skill has put on others ends as its user falls or goes home (`TakeAlong`), told after the fall. `class.skill` is version 2 for it; version 1 reads as "lasts its time". GM8
  sets it on World Saver.

**Checked:**

- `BattleStoryTests` letter by letter, with a boss whose name ends in s and one with a comma in its name in every kind of place.
- `OldStoryTests`: "Enemy N" of the old log is that very fighter's name now, so the names are compared too. 52,201 of 53,095 old lines are the same (51,355 before, when
  a summon's name and an enemy's hidden HP were reasons of their own); 230 more are the same but for the number they now have, named and counted (GM5-102), and only a line that hid its
  HP may differ so. The other 664 by their reasons ("the first of one name has its number too", GM5-133, four of them), the four lines that the hidden HP had covered under their own.
- `OldMindTests`: the same 1,318 of 1,414 choices as before, as nobody lacks Mana in a recorded fight; a scene by hand shows the difference and its reason (GM5-78).
- `BattleSkillEndsTests` (stopping, the fall, going home), `BattleSkillsTests.WhoForbidsIt`, `MindTests`, `JudgementTests`, `ClassRecordTests` (the version), `BattleTextsTests`, `BattleScreenTests`.
- The battle's pictures against Chromium: the three whose log lines changed captured again (`battle-log-dark`, `battle-reaction-dark`, `battle-statuses-light`).
- Rules broken on purpose: 58, all noticed, one after a test was filled in (a poison has a key of its own beside its skill's), one was code that never mattered and came out.
- Run with this step: 1,002 of the battle's rules, screen, stage and log and of the game's pictures; 556 of the records, packs, mods and rules.

Not run: Windows, the user's PC, the whole suite.

### Everybody's name and face (2026-12-24)

**One name, several fighters** (GM5-133; `Battle.Names.cs`, `Fighter`). Everybody joins a battle through `Battle.Join`: who begins it (the constructor), who is called
(`Summon`), a Battle Standard (`Raise`). Nobody else numbers: whoever makes an encounter gives plain names (`TestEnemies`, GM9, GM10).

- Those of one plain name are counted, on either side together, in the order they came: "Grey Wolf 1", "Grey Wolf 2". Alone, none has a number.
- A second one comes later: the first is "Grey Wolf 1" from then on. That is the only time a name changes; a number never does.
- The fallen and those who went home keep theirs and are counted, so none is given twice: after 1, 2 and 3 comes 4, whoever still stands.
- Heroes and companions (`IsHero`) keep the player's names and are counted for nobody: a companion "Grey Wolf" and one wolf "Grey Wolf" have no number.
- "Sparkling Bandit" and "Bandit" are two names.
- `Fighter.PlainName` is the name it was made with, `Number` what the battle gave it, `Name` both together: what every screen shows. Two of a kind are compared by `PlainName`
  or `CalledAs`, never by `Name`.
- A copy of a battle numbers its own copies: a mind that tries a call names nobody (`BattleNamesTests`).

**Where it shows.** Page, plates and log take the number as soon as the action has happened, so all of them agree: the plate (`BattleStage.Render` writes its name and tooltip again when
the name has changed, its `aria-label` in each `Render`), the turn list, the cards with their `aria-label`, the initials ("Grey Wolf 2" is "G2"), "… targeted", the question after damage, the log. The newcomer's plate appears with its
beat, as before. Lines of the log told before stay as they were told. An action's lines are written when all of it has happened, so those of the blow that brings the second one
have the number already: "Grey Wolf 1 attacks you: 9 damage.", "You summon Grey Wolf 2 with Titanfall."
"Combat begins against Bandit ×3." counts plain names (`BattleStory.Roster`), so a wolf of theirs is "Grey Wolf" there, whoever has come since.
A Battle Standard's number stands in its two sentences: "Mira Fenwick's Battle Standard 2 collapses."

**The faces** (GM5-124). `StageFaces.LightOf`: the party's (summons with it) look to the right, the enemies' to the left, as they stand on the stage. The enemies' are turned as the sheet's
portrait (`Portraits.Light`), the party's to the other side, lit by the sun from there (`PortraitLight.SunMirrored`). The sheet's own portraits are unchanged.

**Beside the old game:** it numbered the enemies who began together by their kind ("Bandit 1", "Sparkling Bandit 2"; `combat.js` 6595–6608), the called of one creature and side apart from them and only
from the second on ("Adult Bear", "Adult Bear 2"; 2905–2909), and standards never. In the recorded battles only the called show it (its log says "Enemy 1" for an enemy): `OldStoryTests` counts those four lines
under their own reason. 52,201 of 53,095 old lines are the same.

**Checked:** `BattleNamesTests` (each rule), `BattleStoryTests.ANumberIsPartOfTheName`, `BattleScreenTests.WhoeverStoodThereAloneHasANumberOnceAnotherOfItsNameComes` (Titanfall calls a golem where one stands already, on either side: every place
above, before and after), `StageFiguresTests.TheFacesOfBothSidesLookAtEachOther` (each face looks where its figure looks on the stage). Rules broken on purpose: 37, all noticed.

**Seams:**

| Step | What |
|---|---|
| A11 | Done ("Step A11"): the record keeps each fighter's `PlainName` and `Number` and puts them back |
| GM8 | whatever calls or raises somebody goes through `Join`, never `_fighters.Add` |
| GM9, GM10 | encounters give plain names |

### Step E1, first half: the weather's and the statuses' numbers played (2026-12-25)

More than 300,000 whole fights by the real rules, both sides led by A10's judgement. The tables are of the numbers as they were then; five have changed since by the user's answers ("After the answers", below). The study is in the repo ("The balance study", below).

**How it was played.** Parties as the rules make them: 10 in each attribute, +1 to each and 5 free points a level, forged gear of their level, two healing potions each, no classes (GM8), Levels 3 to 88 (eleven of
them): a hero with sword and shield, one with a two-handed weapon, an archer, two archers, three together, and one or two casters beside them. Against the old game's own encounter groups with their
real enemies (attributes, gear, claws, natural Armor, resistances; without classes and spells). Of 1,554 pairs of a party and a group the 160 nearest to even were kept, since lopsided ones always end the same way (A10 found
47 of 60); beside them each party of fighters against the group of its own level ("as met": 82 % won). The same fights, with the same seeds, with and without the thing measured.
**Made up, as spells don't exist:** a caster in mail with a shield casts one bolt a turn at the weakest enemy (3 AP, the approved curve's power and Mana of the best tier it can pay, no criticals), and a status comes with it. Fights are short: a caster lands 1.2
bolts a fight, two of them 2.5.
*Odds:* percentage points of fights won. *HP:* what the party has left of its HP less what the enemies have, in points: the finer measure. ±: one standard error.

**The weather, parties of fighters** (2,000 even fights each, 42.0 % won, 9.6 turns in clear weather):

| Weather | Odds | HP | Archers' HP | Melee's HP | Length |
| --- | --- | --- | --- | --- | --- |
| Hail (ranged −10) | −0.5 ±0.3 | −0.9 ±0.3 | | | +0.1 % |
| Thunderstorm (ranged −15) | −1.1 ±0.4 | −1.5 ±0.3 | | | +0.3 % |
| Fog, Gale (ranged −20; the same) | −1.6 ±0.4 | −2.0 ±0.4 | −4.7 | +0.2 | +0.4 % |
| Blizzard (Speed, Dexterity −10 %) | −0.9 ±0.8 | −1.2 ±0.7 | −8.9 | +4.1 | +0.6 % |
| Sandstorm (all weapons −15) | +1.9 ±0.7 | +2.6 ±0.7 | +5.7 | +0.7 | +4.4 % |
| Spore Bloom (healing +15 %) | +3.5 ±0.5 | +4.4 ±0.4 | +4.2 | +4.0 | +0.3 % |
| Marsh Miasma (healing −15 %) | −3.5 ±0.7 | −5.3 ±0.5 | −4.8 | −5.1 | −2.0 % |

The other 15 kinds do nothing to a fight without spells. As met (550 fights each) no weather moves the odds by more than 0.9.

**The weather, with one caster in the party** (720 even fights each) casting the element named; HP, against the same fight in clear weather:

| Weather | With its best element | With its worst |
| --- | --- | --- |
| Light Rain | Water +5: +1.0 | Fire −5: −1.1 |
| Heavy Rain | Water +10: +2.1 | Fire −10: −2.1 |
| Torrential Rain | Water +20: +4.0 | Fire −20: −5.8 |
| Thunderstorm | Lightning +20: +4.3 | |
| Fog | Dark +10: +2.2 | |
| Gale | Wind +15: +3.4 | |
| Snowfall | Ice +10: +2.1 | Fire −5: −1.1 |
| Blizzard | Ice +25: +8.7 | Fire −15: −1.9 |
| Drought | Fire +15: +3.0 | Water −15: −2.6 |
| Sandstorm | Earth +15: +3.4 | |
| Hail | Ice +10: +2.4 | |
| Frost | Ice +10: +2.1 | Water −10: −1.2 |
| Ashfall | Fire +10: +2.2 | Nature −10: −2.0 |
| Heavy Ash | Fire +20: +4.4 | Nature −20: −4.9 |
| Abyssal Gloom | Dark +10: +1.6 | Holy −10: −2.4 |
| Spore Bloom | Nature +15: +8.5 (healing too) | |
| Marsh Miasma | Death +15: −1.1 (healing too) | |
| Mana Storm | +0.9 | |
| Aurora | Holy +15: +5.6 (cheaper too) | |
| Blood Moon | Blood +20: +4.2 | Holy −15: −3.5 |
| Starfall | +2.0 | |

(± 0.3 to 0.7; Blizzard 1.4, Spore Bloom, Marsh Miasma, Mana Storm 1.0.) So 10 % on a caster's element is worth about 2 points, and the scale is even: no kind stands out by its percent.

**What stands out in the weather:**
- **The two healing weathers are one-sided and the strongest for a party without spells.** An enemy's healing is a fifth of a hero's (the old rule, kept), so "for everybody" means for the player: the Miasma costs 5.3, the Bloom gives 4.4, more than twice a Gale. Gloamfen has
  the Miasma 12 % of the time.
- **Mana Storm, the rare one that should be strongest, is weaker than Starfall:** +20 % with 10 % failing is +8 % on average, Starfall +10 %. What is left to it is the 20 % off the cost, which matters only in fights longer than these.
- **Strong ones that are common somewhere:** Torrential Rain (Stormwake 22 to 30 % of the time) and Blizzard (Summit 20 %) move a caster as much as Blood Moon and Heavy Ash, which come once in weeks. GM5-13 says what is common somewhere is mild. How much it matters shows when spells are real.
- **Sandstorm** makes fights 4 % longer and helps archers, whose Accuracy has room to spare, against enemies who have none. **Blizzard** hits archers by their Dexterity harder than any "ranged −20" does.
- Fog and Gale are the same to a weapon; Fog's Dark +10 is less than Gale's Wind +15, and Fog is the more common one: in order.

**The statuses** put on by every bolt that hits ("certain") and by one in five (a plain damage spell's own chance), for the turns their simplest spell gives, on enemies; HP (odds in brackets):

| Status | One caster, certain | One caster, 20 % | Two casters, certain |
| --- | --- | --- | --- |
| Frozen, put on directly | | | +19.2 (+14.0) |
| Bleeding (3 turns) | +7.7 (+9.2) | +1.9 | +11.3 (+9.6) |
| Burning (2 turns, 15 % of the hit) | +6.0 (+6.4) | +1.6 | +8.9 (+6.7) |
| Rooted (2) | +4.9 (+5.3) | +1.0 | +6.1 (+6.2) |
| Chilled (2), with Frozen at the third | +4.3 (+5.6) | +0.5 | +9.2 (+6.0) |
| the same, never freezing | +3.9 (+5.1) | | +7.8 (+5.2) |
| Soaked (2) | +4.3 (+5.1) | +0.8 | +5.7 (+3.3) |
| Hexed (3) | +2.2 (+2.2) | +0.5 | +3.1 (+2.1) |
| Off-Balance (2) | +1.2 (+1.4) | +0.4 | +0.8 (+0.4) |
| Cracked (3) | +1.1 (+2.1) | +0.1 | +1.3 (+0.6) |
| Blessed (2 turns, 20 % of the healing; on allies) | +0.9 (+0.3) | +0.3 (at 25 %) | |
| Exposed (2) | +0.1 (0) | 0 | +1.1 (+1.2) |
| **Shocked** | **0.0 (0)** | **0.0** | **0.0 (0)** |
| Withered (2) | 0.0 (0) | 0.0 | |

(± 0.3 to 0.8 with one caster, 720 fights each; 0.3 to 1.4 with two, 480 each, Frozen 1.9.) No status changes a fight's length by more than 4 %.

- **Shocked does nothing to an enemy:** all 1,920 fights with it went exactly as without, HP for HP and action for action. A turn has 5 Action Points and an attack costs 2, so with 4 there are still two attacks. It only
  takes the fifth point: a hero's potion, or a caster's stance beside a 3 AP spell. The same goes for Topple's lost AP and Electrocute's shock.
- **Withered** does nothing to enemies either: none heals before GM7 and GM9. When they do, 30 % is taken off a fifth.
- **Exposed and Cracked** live from the next hits of others; with two casters and short fights there are few. They are for longer fights and larger parties (GM7).
- **Bleeding** is the strongest of the plain ones at low levels (+15 at Levels 3 to 18, +3.7 above 60). All statuses are worth less at high levels: a caster gets 1.7 bolts off in a fight up to
  Level 18 and 0.7 from Level 62 on, since those fights turn on fewer, larger blows. Speed −10 % is what makes Soaked and Chilled good: turns are what counts.

**The same statuses on heroes**, put on by every bolt of an enemy caster of the party's level (parties of fighters, 1,110 even fights each; HP, odds in brackets): Burning −13.3 (−15.1), Chilled −11.0 (−10.3), **Withered −10.3 (−9.9)**, **Shocked −9.4 (−8.0)**,
Soaked −8.5 (−7.8), Bleeding −7.4 (−8.2), Rooted −5.2 (−5.0), Hexed −3.9 (−3.2), Off-Balance −3.0 (−3.6), Cracked −2.6 (−2.7), Exposed −1.8 (−2.1), Blessed on their own −0.6 (± 0.2 to 0.8). So Shocked and Withered, which do nothing to an enemy, are among the strongest on a hero: both take
the potion. A lone hero feels Shocked most (sword and shield −21), three together hardly (−3).

**The reactions:** one caster puts the status on for certain, the other casts the reacting element; the same fights with that reaction taken out of the rules (768 each; one comes in about 0.4 of the fights):

| Reaction | HP | Odds |
| --- | --- | --- |
| Resonance, one status / three | +2.9 ±0.6 / +2.9 ±0.5 | +2.6 / +3.3 |
| Purify | +2.4 ±0.5 | +2.0 |
| Topple | +2.3 ±0.7 | +1.7 |
| Overgrowth | +2.3 ±0.4 | +2.2 |
| Melt | +1.8 ±0.7 | +1.7 |
| Wildfire | +1.2 ±0.3 | +1.0 |
| Electrocute | +0.5 ±0.4 | +0.4 |
| Blood Harvest | +0.4 ±0.2 | +0.5 |
| Exsanguinate | +0.2 ±0.3 | +0.4 |
| Devour | −0.1 ±0.5 | −0.3 |
| Flash Freeze | −0.2 ±0.2 | −0.3 |
| **Steam** | **−3.6 ±0.6** | **−3.6** |

- **Steam harms whoever sets it off:** it ends the fire that would have burnt on and gives one turn of Accuracy −30 % for it. All others are worth something or nothing.
- **Devour, Exsanguinate and Flash Freeze** come out even: they use up what they need (Exposed's stacks, the Bleeding, Soaked's Speed) for about its worth. Flash Freeze's second stack seldom reaches Frozen in so few turns.

**Do fights end?** Every fight against real enemies did, the longest after 232 actions. In 7,744 more between two like parties, both with healing casters, 69 were cut off at 600 actions. All 69 were between parties with two casters, 65 of them at Level 88: once the Mana is gone each blow of a wand on mail takes 4 of 780 HP.
Neither a weather nor a status does it, and HP keep falling, so it would end, after hundreds of turns. GM7's Meditate brings Mana back; whoever gives enemies healing and wands (GM9) should try such a pair again. A choice took 2.4 ms on average.

**What can't be judged before GM7:** how strong real spells are beside weapons, so how much a weather's element or a status is worth to a party; what Mana costs mean (Mana Storm, Aurora); the real chances and turns; spells on all enemies; enemies who cast and heal; whether helpful spells fail; Control
Weather as a deed. Classes (GM8) add healing and statuses of their own. Then the study should be played again.

**The proposals tried** (2026-12-25; the same fights and seeds as above; HP against the fights without the thing, odds in brackets):

| What | As it is | Tried |
| --- | --- | --- |
| Shocked on enemies, one caster, certain (720) | 0.0 | 2 AP: **+8.9 ±1.0 (+9.3)**; at 20 % +2.2 ±0.5; two casters +8.7 ±1.4 (+8.1). "Its attacks cost 1 AP more in its next turn": +7.0 ±0.9 (+7.6), two casters +8.7. "Its next attack costs 1 AP more": +1.0 ±0.4, two casters −0.2 ±0.6: nothing, 3 + 2 are 5 |
| Shocked on heroes, an enemy caster, certain (760) | −9.4 ±1.0 (−7.5) | 2 AP: **−13.9 ±1.0 (−10.4)**; at 20 % −2.5 ±0.4; attacks 1 AP dearer −13.6 ±1.0. In the same fights Burning −16.0, Bleeding −7.9, Frozen put on directly −42.0 |
| Two enemy casters against two or three heroes (280) | −2.5 ±0.9 | 2 AP: −6.8 ±1.2 (−1.4); with Topple at 2 as a chain −5.8 ±1.1 (−1.4); Burning −13.1, Frozen −26.0 |
| Topple (768) | +2.3 ±0.7 | 2 AP: +3.8 ±0.7 (+3.1). Its 1 AP is worth exactly nothing: with 0 the same fights |
| Electrocute (768) | +0.5 ±0.4 | Shocked at 2 AP: **+6.2 ±0.7 (+4.2)**, the strongest reaction by far. With a leap of 25 % still +5.5; without the shock +0.5 |
| A chain: one shocks and unbalances with every bolt, the other topples (480) | 0.0 | both at 2 AP: +9.7 ±1.2 (+6.0), fights 2 % longer. Half of Frozen put on directly (+19.2), as much as Chilled: with 1 AP left nobody attacks, but it needs both casters' whole turns |
| Steam (768) | −3.6 ±0.6 (−3.6) | the Burning's rest at once: **+0.6 ±0.4 (+0.3)**; the Burning stays: +0.3 ±0.2; Accuracy −30 % for 2 turns: −3.4 ±0.6, no help at all; the hit +30 %: −0.8 ±0.5 |
| Mana Storm, one caster (1,720) | +0.4 ±0.7 | +30 %: +2.2 ±0.7; 5 % failing: +2.0 ±0.7; **both: +4.0 ±0.7**; +40 %: +4.8 ±0.7. Starfall in the same fights: +1.2 ±0.3 |
| Torrential Rain, one caster (720) | Water +4.0 ±0.5, Fire −5.8 ±0.7 | ±15: +2.7 ±0.5, −3.5 ±0.5 |
| Blizzard, one Ice caster (860) | +9.0 ±1.3 | Ice +20: +7.6 ±1.3; **Speed and Dexterity −5 %: +5.6 ±1.0**; both: +4.4 ±1.0 |
| Blizzard, archers without spells | −7.4 ±1.0 | Speed and Dexterity −5 %: **−3.1 ±0.8**; Speed alone −10 %: −1.3 ±0.8 |
| Spore Bloom, Marsh Miasma, fighters (2,000) | +4.4, −5.3 | ±10 %: +3.3 ±0.4, −3.3 ±0.4; enemies' part five times as large: no less one-sided (+5.0, −5.3), as hardly an enemy heals yet |
| Weak reactions (800) | Devour +0.4, Blood Harvest +0.3, Exsanguinate +0.1, Flash Freeze −0.1 | the hit +20 %: Devour +1.1, Blood Harvest +3.0, Exsanguinate −0.3 ±0.3 (+50 %: +0.5, +100 %: +2.0); Flash Freeze with 2 more stacks +1.0 |

**What of the recommendations holds:** Shocked and Topple at 2 AP: yes, as strong as Burning on both sides. Steam: yes. Healing weathers as they are: yes. **Mana Storm at +30 %: no, too little;** with 5 % failing as well it is worth what Blood Moon and Heavy Ash are. **Blizzard at Ice +20: no, that was the
wrong number;** what makes it strong is Dexterity and Speed −10 %. New: Electrocute if Shocked takes 2 AP (GM5-171), the four reactions that are worth nothing (GM5-172).

**After the answers** (2026-12-25; GM5-156 to GM5-158, GM5-170). Shocked and Topple take 2 AP, Steam deals the Burning's rest, a Mana Storm gives every spell +30 % and lets 5 % fail, a Blizzard takes 5 % of Speed and Dexterity. Played again as the game now is, by `battle-study.sh`
with its own fights ("Before" is the first study's, so a difference is good to about a point); HP, odds in brackets:

| What | Before | Now | Fights |
| --- | --- | --- | --- |
| Shocked on enemies, one caster, certain | 0.0 | **+8.2 ±0.9 (+8.8 ±1.2)** | 900 |
| the same at 20 % | 0.0 | +2.0 ±0.4 | 900 |
| the same, two casters | 0.0 | +8.8 ±1.3 (+7.8 ±1.7) | 500 |
| Shocked on heroes, an enemy caster, certain | −9.4 ±1.0 | **−14.9 ±0.6 (−13.5 ±0.8)** | 2,220 |
| Topple | +2.3 ±0.7 | **+3.7 ±0.6 (+3.3 ±0.8)**, 0.39 a fight | 1,000 |
| Electrocute (its record unchanged) | +0.5 ±0.4 | **+5.6 ±0.6 (+3.5 ±0.7)**, 0.58 a fight | 1,000 |
| Steam | −3.6 ±0.6 | **+0.2 ±0.3 (−0.1 ±0.4)**, 0.35 a fight | 1,000 |
| Mana Storm, one caster | +0.4 ±0.7 | **+4.4 ±0.9**; without spells nothing | 900 |
| Blizzard, one Ice caster | +9.0 ±1.3 | **+4.6 ±1.0** | 900 |
| Blizzard, one Fire caster | −1.9 ±1.4 | −3.9 ±1.0 | 900 |
| Blizzard, fighters without spells | −1.2 ±0.7 | +0.8 ±0.5 (+0.3 ±0.6), fights 0.9 % longer | 2,660 |

So Steam costs nobody anything any more, and is worth nothing either: it is the way to put a fire out. Shocked is about as strong as Bleeding on an enemy and, with Burning, the hardest to bear for a hero. Mana Storm is where Blood Moon (+4.2)
and Heavy Ash (+4.4) are; so is Blizzard still for an Ice caster, at half of what it was, and it no longer costs a party of fighters anything. Electrocute leads the reactions by 2 points.

*For GM7:* whatever else takes **1 AP** has the fault Shocked and Topple had: nothing taken from an enemy with weapons (5 AP, two attacks of 2). The two items that took 1, Tripwire and Paralytic Toxin, take 2 as well (GM5-193). Designs: Undertow Spear, Avalanche, Seismic Cathedral, Drowning Depths, Mudslide,
Earthquake, Spore Cloud, Stampede, the classes' Chokehold. A Static Cage Shocks twice, so it now takes 2 AP of each of two turns.

### The balance study

`Tools/Scripts/battle-study.sh [weathers|statuses|reactions ...] [name ...] [--seeds N] [--threads N] [--with <folder>]` (`Tools/BattleStudy`, a program of its own, not a test: it takes minutes and has no right answer) plays the same fights with and without each weather, status and reaction by the game's rules, both sides led by
the AI, and prints a table of each kind. Everything is 85,000 fights, half an hour on two threads; `steam shocked` plays only those two rows in a few minutes. It is there to be played again whenever spells (GM7), classes (GM8) or enemies (GM9) change what a number is worth, and to try a number before it is proposed:

    mkdir -p /tmp/try/data/battle/statuses && cp Assets/Data/data/battle/statuses/shocked.json /tmp/try/data/battle/statuses/   # and change it
    Tools/Scripts/battle-study.sh shocked electrocute --with /tmp/try

prints each row twice, as the game is and with the changed entries over it (as a mod's; a new entry gets a row of its own).

- **What a number means.** *HP*: what the party has left of its HP less what the enemies have, in points of 100, on average over the fights with the thing, less the same without it. A win with 40 % left is +40, a loss to enemies with 40 % left −40. *Won*: the same for fights won, in points of 100 (a fight cut off counts half).
  HP is the finer of the two; +5 HP is about +4 fights won. *±* is one standard error: what is smaller than twice that may be luck, and what is under 1 nobody feels. It says how sure the number is for these fights, not for all there could be. *Fights unchanged*: those that went exactly alike.
- **Which fights.** `cases.cjs` makes 2,442 of the old game's encounter groups (its real enemies with their gear) and parties by the levelling rules with forged gear of their level, always the same ones: fighters alone, in twos and threes; with one caster; with two; and fighters against enemies with a caster. The study plays each five
  times and keeps up to three a party and level that can go either way, about 310: the others end the same whatever is changed. The luck of a fight comes from its seed, so with and without a thing it is the same as long as the fights are.
- **What is made up until GM7:** `Spell.cs`, the casters' bolt (3 AP, the approved curve's power and Mana, one status), and `Study.ChanceOf`, how long a status lasts. GM7 puts its spells there. The weathers' numbers are the tests' (`TestWeatherInBattle.cs`) until records hold them: then `StudyRules` reads them from the data, and `--with`
  works for them too. New statuses and reactions of the data have their rows by themselves: a reaction's pair of spells is made from its record.
- **Checked** (`BattleStudyTests`, 26): what the casters do (tier, Mana, targets, healing, failing), that a seed is a fight, that each reaction's pair sets it off, what is compared with what, the errors, the choice of even fights, a folder of changes. 47 broken rules tried: 46 noticed (nine only after a test more), one is no change at whole Action
  Points. Held against the first study fight by fight: 3,801 of 3,822 the same to the last HP; the other 21 are of the two enemies whose loot draws differently. The whole study by the tool (85,640 fights, 10 seeds) finds the same: Shocked 0.0 on enemies, Steam −3.8, Miasma −4.4, Bloom +3.7.
- For it the rules open two things to it alone (`InternalsVisibleTo("BattleStudy")`): `Battle.Pay` is internal instead of private, `BattleElements.Without(reaction)` is new.

### The combat test's enemies are armed (GM5-186, 2026-12-25)

Until then five of the six did no damage and had no armour: their gear is `ForgePlaceholderItem` (power 0), and nothing forged it. Now `BattleScreen.StartTest` gives each enemy its own as the battle begins:
`TestEnemies.Fighters(enemy, count, items, random)` → `ItemRules.Armed(sheet, random)` → the ported `ForgeRules.ArmCharacter` at the enemy's level. The draws come from the game's chance, which the battle goes on drawing from, so the same
chance makes the same test. What a mod's forge can't make stays the placeholder, and the battle begins.

- *As the old game's test battle* (`armEnemy`, 1386), the same as in every other battle: weapon, shield and armour, each of a kind its placeholder names, from one level below to three above the enemy's, as loot (runes in 30 % of the slots),
  then HP and Mana filled with the gear on.
- *Not as there yet:* no classes (GM8), so no vampiric parts; no spells (GM7); no drop table (GM9; of the six only the wolf has one, 2 % for a masterwork) and no marks of what is never left behind (none of the six has any); nothing scaled for
  Limitless. What a player summons isn't armed (the old game does: GM7 and GM9 call `Armed` for them).
- *Goes with it, as in the old game:* a forged piece can be left behind (40 % each), a placeholder couldn't. Dev Mode's test gives real loot now.
- *The picture* is what it was (`WornGear`: the stand-in sword and shield for all of them); only the move and the look of a blow follow the kind.

**Checked:** `TheTestsEnemiesComeWithForgedGear`, `TheCombatTestCanBeRepeated`, `EveryTestEnemyIsMadeOfWhatTheDataHas`, `ModFaultTests.AnEnemyWhoseWeaponNobodyMakesKeepsItsPlaceholder`; 10 of 10 mutations noticed.

**What a fight is like** (for GM9; 100 fights each, both sides led by `Mind`; a number is right to about 10). Fights won of 100 by a lone hero of Level 1 / 5 / 10 / 20. "Geared": a shop's sword, axe or mace, kite shield and full plate of
the hero's level and two potions; "bare": as a new hero begins. An enemy brought to another level keeps its file's way of spending points.

*Geared, enemies of the hero's level:*

| Enemy | One | Two | Three | Four |
| --- | --- | --- | --- | --- |
| Goblin | 100 / 100 / 100 / 100 | 100 / 100 / 100 / 99 | 100 / 100 / 92 / 75 | 100 / 87 / 23 / 8 |
| Highway Bandit | 100 / 100 / 100 / 100 | 68 / 65 / 43 / 31 | 1 / 0 / 2 / 0 | 0 |
| Bandit Archer | 100 / 100 / 99 / 98 | 88 / 70 / 57 / 18 | 12 / 1 / 0 / 0 | 0 |
| Bandit | 99 / 98 / 100 / 100 | 26 / 23 / 27 / 27 | 0 | 0 |
| Bandit Captain | 99 / 98 / 100 / 97 | 44 / 14 / 19 / 11 | 0 | 0 |
| Adult Wolf | 100 / 100 / 100 / 100 | 100 / 99 / 95 / 79 | 100 / 16 / 21 / 0 | 99 / 0 / 0 / 0 |

*Geared, enemies at their own level, as the combat test gives them* (Goblin 1, Bandits and Archer 4, Wolf 5, Highway Bandit 10, Captain 15):

| Enemy | One | Two | Three | Four |
| --- | --- | --- | --- | --- |
| Goblin | 100 | 100 | 100 | 100 |
| Highway Bandit | 0 / 3 / 99 / 100 | 0 / 0 / 35 / 100 | 0 / 0 / 0 / 100 | 0 / 0 / 0 / 99 |
| Bandit Archer | 38 / 100 / 100 / 100 | 0 / 93 / 100 / 100 | 0 / 43 / 100 / 100 | 0 / 0 / 100 / 100 |
| Bandit | 2 / 100 / 100 / 100 | 0 / 79 / 100 / 100 | 0 / 3 / 100 / 100 | 0 / 0 / 100 / 100 |
| Bandit Captain | 0 / 0 / 11 / 100 | 0 / 0 / 0 / 99 | 0 / 0 / 0 / 36 | 0 |
| Adult Wolf | 56 / 100 / 100 / 100 | 0 / 99 / 100 / 100 | 0 / 16 / 100 / 100 | 0 / 0 / 100 / 100 |

*Bare, enemies of the hero's level:* one Goblin 99 / 20 / 3 / 0, two 20 / 0 / 0 / 0, one Adult Wolf 25 / 0 / 0 / 0; everything else 0.

- *A crowd decides, not the enemy:* against one of any kind a hero in gear of their level wins, against three of any but the Goblin next to never from Level 5 on. Groups of three and four of the hero's level are for a party (GM11), or for enemies
  some levels below.
- *It gets harder with the levels* against two that spend a good part on Dexterity and Speed (Highway Bandits, Archers, Wolves); the Bandit, almost all on Strength and Vitality, stays at 23 to 27.
- *Dead before the first turn:* against four Wolves or Archers at Level 20 a geared hero has 0.6 to 0.8 turns on average; a bare one from Level 5 on next to none.
- *A new hero has bare hands:* the first fights must be single Goblins, or come after a first weapon.
- *The Goblin is far below the rest* at the same level: its race takes 4 to 9 from every attribute and its club is weak (power 7 where a longsword has 10).

### The random player (GM5 and GM6, 2026-12-25)

`Tests/Statventure.Game.Tests/RandomPlay/`. `PlaySetup.Of(seed)` gives a beginning (hero, race,
pack, purse, window, zoom, theme, settings, place, sides), `PlayWorld` attaches the real screens as the game does (sheet, pack, catalogue, shops,
Apothecary, battle; not the race carousel and the maker) and does one `PlayStep` at a time with real input events on the simulation's clock:
clicks (once, twice in a frame, followed by a key in the same frame), keys, the pointer, wheel and drag, the settings, the window's size, the clock, the place, another
battle, a battle closed and opened again from its state. `PlayRules` looks on after every step, each fault under the word of its rule:

| rule | what must hold |
|---|---|
| quiet | nothing red or yellow in the log, nothing thrown |
| bounds | HP, Mana, AP, stacks, turns and coins within their limits |
| alive | whoever's turn it is acts, a question, the rewards and the result come within 5 s of an idle stage, a hero can end their turn, a page shows |
| focus | on something that can have it, in the topmost window, in sight after Tab; a key pressed doesn't lose it |
| escape | the topmost window closes (the rewards with loot don't), without one the menu opens |
| fits | no text runs out of its box, no button lies outside the window or under another |
| accounts | coins and items add up by the prices the rules give; what is worn or starred is owned |
| truth | the sheet, the bars, the turn list, the badges, the counts and the prices say what the rules say |
| off | a button that looks off changes nothing and says why |
| end | what the battle left is what the save has; opened again from its state a battle is the same |
| closed | no effects, sounds, windows, lines, timers or frame clients of a page that is closed |
| figures | one figure for each fighter on the stage, none after the battle (only the run with figures) |

Every other player means to win the battle, every third goes for a reforge or a brew.

`RandomPlayer.Smallest` plays a found fault again with steps left out and a plainer beginning; it prints `new("click", …)` lines that `RandomPlayer.Again` plays.
In the suite: four short games and `EveryRuleNoticesWhatItStandsFor`. The long run:
`STATVENTURE_RANDOM_PLAY="1000,60,150,9,battle" STATVENTURE_RANDOM_PLAY_OUT=/tmp/found.txt dotnet test … --filter RandomPlayTests.PlaysForLong`
(first seed, games, steps, minutes, what is opened first: battle, blacksmith, tailor, general, apothecary, pack; then `,mod` for a damaged mod over the data);
with the battle's figures `STATVENTURE_RANDOM_PLAY_FIGURES` and `RandomPlayWithFiguresTests` (a display and a GPU or lavapipe).

**What it found, mended** (each with a test that fails without the mend):

- Tab and Shift+Tab bring what they reach into view, as Chromium's sequential focus does (`UiInput.MoveFocus`; in a window `GameWindows.Tab`): the focus went to
  controls nobody saw. `UiDocument.RevealFocused` aligns as `Element::UpdateSelectionOnFocus` (152's source; nine cases tried in Chromium 159): in the middle when it
  was out of sight, only as far as needed when a part of it showed, and then not sideways (`ScrollAlign.CenterIfNeeded`, `CenterIfHidden`). The shops use it also for the
  focus they move themselves. A script's `Focus()` still leaves the page where it is, unlike Chromium's, except on a text field.
- A text field that gets the focus, by Tab or from a script, goes to the middle too when it was out of sight (`SelectionReveal.Focus`): an input whole and then its caret, of a textarea only the caret; to a selected range neither goes.
  Until then only the caret came into view, at the edge, and an input's selected text scrolled to its end. 30 cases with Chromium's numbers (`ATextFieldThatGetsTheFocusShows`).
- Tab in a window from what is no control of it (its backdrop, pressed and let go elsewhere; a list at its end) stays in it (`GameWindows.IsLast`).
- A star goes with the last copy of an item also when a battle used it up (`GameSession.SaveBattle`; fault T 12 only had the shops and the pack).
- HP and Mana are held to their maxima when a piece that gave some is taken off or on (`SheetScreen.Gear`) and when a worn one is reforged without the part that gave them
  (`TownShops.Keep`), as the old `updateDerivedValues` did: the save had 259 of 240 HP, and taking off and putting on again gave HP back.
- The battle's log with a line or two shut and opened again with every frame while the pointer rested on its lower part (`battle.css`: open, it is at least as high as closed).
- GM5-73's focus that a grey button of the bar gets back waits until no window is open (`BattleScreen.GiveFocusBack`): it went behind the open one, where Enter pressed it unseen.
- "Reset", "−" and "+" of the settings' UI scale hand the keyboard's focus on when they go off by being pressed (`SettingsScreen.ShowZoom`).
- Up to 1240 px a shop's row has its price and buttons under its name where the whole name has no room beside them (`shop.css`, `.shop-row-end`; GM6-140): a price of
  three coins ran over the words. (Built first as always under it, which showed three rows instead of four at 1200 px.)
- In a window of up to 820 px the two panels of a shop kept 240 px and the window scrolled (`shop.css`; GM6-141): with a UI scale of 120 % at 820 × 600 the list was 20 px high. With the rooms GM6-155 has taken its place
  (`Towns.md`, "Step C2").
- **The pack in a small window** (`inventory.css`; GM6-142): the item pictures (Q6) and two buttons left the names of a pack at 820 × 600 no room at all, so no item could be told from another, and with a
  UI scale of 144 % the list was 0 px high. Up to 1120 px the buttons go under the name where it has no room beside them; with less than 560 px of height the list keeps a row's words and the window
  scrolls; up to 650 px of width, where list and details stand one under the other, the list is 150 px high. (Found by chance: the checker took a box without width for one meant for screen readers.
  It looks for words without room now.) The rules of the pack's and the shops' rows broken on purpose: 14, four unnoticed at first, none now.
- A double click counts in the window or page it began in (`GameUi.IsStray`; GM5-189): the second press on the rewards' "Keep" levelled the hero up on the sheet below, one on "Shop" could buy what then lay
  under the pointer. Held for every window: a press of a series (0.4 s, 5 px) does nothing and sounds nothing once a window opened or closed since its first, or in another child of the body than that
  (`Foundation.md`, "A double click"). A reading by fresh eyes the same day found three gaps in the first form: presses on a greyed "Attack" through an enemy's turn were held to the window closed before them, a slider and
  the file picker's rows took the second press, and a double click on "Decline" answered the next question too.
- HP and Mana above the sheet's maximum are held to it as a character is opened (`GameSession.Corrected`; the old game did it whenever it showed the sheet): a battle's maximum may be higher than the sheet's, and the game left in the
  middle of one had saved 924 of 907 HP, with which the next battle began.
- The battle's stage scrolls by nothing (`battle.css`, `overflow: clip`): the window made smaller and the Tab key pressed at once, the focus went to a fighter still on the way to their new place, beyond the stage's edge, and pushed the
  stage aside with the log on it, for half a second. The engine took a box that clips for one that can scroll (`UiDocument.LayoutMaxScroll`, `ScrollRectIntoView`; now as Chromium).
- The rewards in a low window (`battle.css`, `.combat-loot-dialog`; GM5-190): four heroes' experience pushed the two buttons below the window's edge at 820 × 600 with a UI scale of 120 %, nothing scrolled, and Escape doesn't
  close this window. Up to 640 px of height the loot keeps the room of a row, the window scrolls and the buttons stay in sight.
- A mod's word longer than its line goes on in the next, on the battle's page and in every window (`battle.css`, `overflow-wrap`), widens no shop's row, no box of the
  cauldron and not the one column of a narrow window (`shop.css`), and is cut off in the pot's field as in a row, where it covered Brew (`apothecary.css`).

**What the checker took for faults and is none** (`RandomPlayTests.NoRuleIsTooStrict`): a sheet changed by hand while a battle that is over still shows; the time in which what was done before is still shown
(slow play with figures: 5 s); a UI scale that leaves the smallest window less than 320 px.

**Seen, left as it is**: the sheet's rail at a UI scale of 110 % has "Platinum" 5 px wider than its box (the old layout, GM2); the file picker's date column is 2 px too narrow for
"25 December 2026, 04:04" (GM1).

The comparisons with the old shops put the old rows back for what the port has otherwise (`ShopReferenceTests.OldNarrowRows`, `OldOptions`).

**Checked.** (Then again on a trial copy with the battle's looks and the shops' things: 11 runs, 393 games, about 48,000 steps, which found the pack's names, the double click and three mistakes of the checker; and with the rooms, 355 games, about 43,000 steps: HP above the maximum, the stage pushed aside, the rewards' buttons.) 1,026 random games with about 132,000 steps in all, those of the battle, the pack and the Apothecary also with a damaged mod (the other shops not); 13 rules broken on purpose, all noticed, and 12 of the focus's (a shop's own and a text field's only after a test more for each). The tests around the mends together on lavapipe:
792 of the engine's and 1,540 of the game's; again for the text fields' focus, 2,524 and 1,057. In each round two failed, all of them this machine's known ones. Not run on a GPU or on Windows.

## Checks by hand on Linux

Each step that shows or sounds something adds its part here.

- **A battle left and gone on with:** Dev Mode on, a character, the Combat tool: three goblins, Guard. Close the window in the middle of it; start again, Continue: the same battle, the same target, Action Points and turn order, the log's lines in its history. Win it, close the game before
  the rewards are taken, start again: they are offered once more. Take them, start again: the sheet, and the items there once.
- **C2:** Dev Mode on, open a character, the sheet's Combat tool: three goblins. Attack, guard, use an item, point at what is grey;
  "Character sheet", try to change a weapon there; end your turn, go to the sheet at once and wait: "Return to combat" becomes "Your
  turn" and pulses; win and take the loot; once more, and run: a window says so. Dark and light, and at your screen's scale.
- **C3:** in a battle point at ☰ at the top left of the stage: the whole story opens; click it and point elsewhere: it stays. Are these the sentences you
  want? By keyboard: Tab to ☰, Tab again, arrows, Home, End. Let an enemy act while you look at the sheet, and come back: its lines are in the history.
- **D5, the sounds:** a fight with a sword, a mace and a bow among the enemies: each hit falls on its number, the critical one has more weight, the body's fall on the ground. Several enemies at once and "Speed up":
  no rattle, nothing distorted. A refusal still sounds as a refusal. The music stays above it; effects at 100 %: no crackle. Attack somebody who guards (or guard and be hit): a wooden knock with the blow, none when
  nobody guards. Lay a Tripwire, a rune trap and a Smoke Trap and let yourself be attacked: each goes off with its own sound just after the blow.
- **C5:** the same tool: "Speed up" at the top right in the middle of a blow, and again; in the settings "Slower · time to read", then "Combat animations" off. Is each what you expect? And `Tools/Scripts/end-to-end.sh --publish --version <v>` once: the lines from "the battles' hero: made" on say "ok".
- **C4:** the same tool, three goblins. Attack, guard, evade, drink a potion; watch a goblin fall, lie and fade; press the sheet's button in the middle of a blow and come back; make the
  window small and large; run. Once more with 16 and with 50 enemies: does it begin quickly enough, does it run smoothly?
- **Names and faces:** the Combat tool, three goblins: "Goblin 1" to "Goblin 3" on plates, turn list and log, the log's first line "Goblin ×3". In the turn list and on the cards your side
  looks to the right, theirs to the left.
- **D2, what else a battle shows:** the same tool with a mace, a bow, bare hands and a masterwork (Dev Mode's catalogue): each blow looks like what strikes, the arrow flies and sticks. Throw a Toxic Vial; lay a trap: it lies before your
  feet until somebody springs it. Let yourself be felled beside a goblin by its trap or with a Phoenix Tonic: you lie where you fell, and go home once raised.
- **The armed enemies:** one Bandit at Level 5: it hurts now, and may leave its weapon behind.

## Status

- **2026-12-23, A0 done (docs only, a cloud session, the branch `claude/eloquent-planck-snimdz`):** the two surveys, the
  old battle running in Node with 29 of its faults shown, this design. GM5-1 to GM5-15 answered the same day (GM5-1,
  GM5-10 and GM5-11 not the recommendation). **A1 done** the same day.
- **2026-12-23, A2 done** (the same cloud session; not run on Windows or the user's PC): the formulas and a fighter's
  numbers.
- **2026-12-23, A3 done** (the same cloud session; not run on Windows or the user's PC): the turn. GM5-16 and GM5-17 answered.
- **2026-12-23, A4 done** (the same cloud session; not run on Windows or the user's PC): the blows.
- **2026-12-23, A5 and A9 done** (the same cloud session; not run on Windows or the user's PC): items, traps, stances, Meditate, Run;
  rewards, defeat, escape. GM5-22 to GM5-28 answered.
- **2026-12-23, A6 done** (the same cloud session; not run on Windows or the user's PC): the statuses and reactions, as records.
  GM5-29 to GM5-44 answered.
- **2026-12-24, A8 done** (the same cloud session; not run on Windows or the user's PC): the classes' effect kinds as records, and the
  battle's side of each: guards, duels, skills, foretelling. GM5-57 to GM5-68 built for now.
- **2026-12-24, C2 done** (the same cloud session; not run on Windows or the user's PC): the battle's screen, playable from start to end
  without figures, log and sound. Two engine mends with it ("Step C2"). GM5-69 to GM5-74 built for now.
- **2026-12-24, A10 done** (the same cloud session; not run on Windows or the user's PC): enemies, summons and whoever else no player leads choose for
  themselves, by trying each action on copies. GM5-75 to GM5-79 built for now.
- **2026-12-24, C4 done** (the same cloud session; not run on Windows or the user's PC): the battle is seen: figures, beats, numbers, banners. GM5-80 to GM5-96 built for
  now.
- **2026-12-24, C3 done** (the same cloud session; not run on Windows or the user's PC): the log, joined to the stage. GM5-97 to GM5-104 built for now. Next: D1 and D5
  (begun), C5; A7 and A11 wait for GM4 (their rules and records were done on their own later that day).
- **2026-12-24, C5 done** (the same cloud session; not run on Windows or the user's PC): the battle's settings, "Speed up". With it wave C is done.
- **2026-12-24, D1 and D5 made, not chosen** (the same cloud session; not heard on a real device, not run on a graphics card, Windows or the user's PC): the first looks in two manners and the one player
  for all of them; 33 sounds in 87 candidates and their wiring. Both are off until the user has chosen (GM5-105 to GM5-121). Next, after the choice: D2 to D4. A7 and A11 wait for GM4 (their rules and records were done on their own later that day).
- **2026-12-24, the night's questions answered** (docs only): GM5-57 to GM5-121, sixteen of them changed, the drawn looks and the sounds `a`. "What the answers change" ("Decisions") is
  what comes next, then D2 to D4.
- **2026-12-24, the chosen looks and sounds are on** (the same cloud session): a battle shows a blow, Burning, Steam and a fall drawn on paper and has its 33 sounds. A critical blow holds the stage for .12 s now.
  Tests on lavapipe only, at `035db03f`: the classes the change touches and those around them (Statventure.Tests: the packs, the editor's game views, all of the audio, 1,192; Statventure.Game.Tests: battle screen, shops, settings, catalogue and
  sounds, 503), all passed. Broken on purpose: 6 rules, all noticed. Then both whole suites (11,810 and 3,845): six
  failed, all known ones of that machine. The parts of `end-to-end.sh` with the battles and the town, on a build of its own: 114 of 114. Not run: the GPU, Windows, a package.
- **2026-12-24, a guard's knock and the traps by kind** (the same cloud session; not heard in a battle on a real device, not run on Windows or the user's PC): the battle has 37 sounds.
- **2026-12-24, the answers in the log, the words and the rules** (the same cloud session; not run on Windows or the user's PC): GM5-61, 62, 69, 74, 78, 97, 102.
- **2026-12-24, the answers for the stage** (the same cloud session; not run on a graphics card, Windows or the user's PC): GM5-86, 87, 91, 94, 95. A battle needs `models-mannequins.pak` until GM9.
- **2026-12-23, B2 built, two things owed** (the same cloud session, on lavapipe; not run on Windows or the user's PC):
  skinning once per mesh, fewer draws in the shadow maps. Owed: `figure-benchmark.sh` on the PC, before and
  after; 37 broken rules to try ("Step B2").
- **2026-12-24, B2's broken rules all tried** (the same cloud session, on lavapipe): only its times on the PC are owed.
- **2026-12-23, B1 done** (the same cloud session; not run on Windows or the user's PC): bone masks, the figures' battle
  machine, `evade`'s leap. The Blender reference of a masked layer came on 2026-12-25 (`Docs/Animation.md`, "Bone masks").
- **2026-12-23, C1 done** (the same cloud session): the old battle screen captured in 40 states.
  Three places where the engine laid text out differently mended with it ("Step C1"). 
- **2026-12-24, names and faces, the statuses' and the reactions' looks** (the same cloud session; not run on a graphics card, Windows or the user's PC): GM5-124, GM5-133, D3, D4.
- **2026-12-24, A7 and A11 but for GM4's part** (the same cloud session, at night; not run on a graphics card, Windows or the user's PC): the weather in battle as rules, a battle as a save holds it with its weather in it. GM5-145 to GM5-160 asked, answered on 2026-12-25.
- **2026-12-25, E1's first half done** (the same cloud session, at night; not run on Windows or the user's PC): weathers, statuses and reactions measured in simulated fights, `battle-study.sh` to play them again. No number changed; GM5-154, 156 to 159, 170 to 172 asked, answered the same day.
- **2026-12-24, D2 made** (the same cloud session, at night; not run on a graphics card, Windows or the user's PC): what else a battle shows. GM5-139 to GM5-143 built for now, answered the next day as built.
- **2026-12-25, D2's second part, the clips of the raised and of the thrust, the combat test's armed enemies, a battle shown end to end** (the same cloud session; not run on a graphics card, Windows or the user's PC).
- **2026-12-25, everything open answered** (GM5-139 to GM5-191, on one page with the towns'): GM5-147, 150, 153, 155 and 177 not the recommendation. D2 is approved. What is left of GM5: "What the answers change", 10 to 13; B2's times and B3 on the
  user's PC; what waits for GM4 (the save's field, B3; the weather's kinds, B10); E1 again with GM7's spells, E2, E4.
- **2026-12-25, the answers to it and to the weather's questions built** (the same cloud session; not run on a graphics card, Windows or the user's PC): GM5-153 to GM5-159, GM5-170 to GM5-172, GM5-177. GM5-192 and GM5-193 asked.
- **2026-12-25, the stage read once more** (the same cloud session; not run on a graphics card, Windows or the user's PC): five faults, all mended. A guard, an evade's way back, a daze or a fall was still under way
  when a page reopened or a battle was sped up; six trap effects jumped where they repeat; whoever had leapt back struck beside the foe; a fall and a raising in one breath were one beat (seen only with the clip `rise`).
- **2026-12-26, four older faults of the battle mended** (the same cloud session; not run on a graphics card, Windows or the user's PC): an evade taken right after one's own blow, or a foe's, was never leapt; whoever fled out of a guard, an evade
  or a drink slid away in that pose; Rootbark's season turned for its fallen wearer; what a mod gave the most turns ended at once. `battle.json` has nine ways more, and one goes elsewhere. Looked at on film: the leap after one's own blow and after a foe's, the flight out of a guard and out of an evade (GM5-195 came of it).
- **2026-12-26, Tripwire and Paralytic Toxin take 2 AP** (GM5-193; the same cloud session; not run on a graphics card, Windows or the user's PC): their records and texts. A boss loses both points to a toxin too, as to a shock; its text says "Bosses take
  it at half strength", which holds for the stun's chance alone (GM5-194: the text says so since the same day). The old game's 1 is kept in the tests (`OldItemFiles.Losses`), which play its scenes with it.
- **2026-12-26, GM5-194 to GM5-196 built** (the same cloud session; not run on a graphics card, Windows or the user's PC): an evade or a flight begins, sound and dust and all, when its figure is home from its own blow; a stunned ally runs with the others;
  of a boss only the toxin's stun is said to be halved. Read by somebody else, who found a hole in a test and nothing in the game. GM5-197 to GM5-199 came of it and are answered.
- **2026-12-27, GM5-197 and GM5-200 built** (the same cloud session, at night; not run on a graphics card, Windows or the user's PC): an evade, a guard and a flight wait for whatever still holds their figure up, so sound, dust and movement always start together; a stun in one's own turn dazes after it.
