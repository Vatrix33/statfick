# GM5 step D1: lines for the documents

## Docs/Game/Combat.md, "How it works", after step C4 (and before "The night's questions" ends: the rows below)

### Step D1: the first looks (2026-12-24, waiting for the user's choice)

Four samples in two manners, on one page for the user: a blow (hit, critical, miss), a status (Burning), a reaction (Steam), a fall.
**A, `ink`:** a blow is a drawing: paper, ink lines, a few plain colours, three or four pictures and gone. **B, `light`:** glow, sparks, soft smoke, a shaken
stage. The page for the user is made from the game's own frames (`BattleLooksFilms`, a sample harness: `STATVENTURE_BATTLE_LOOKS=<folder>`). **Nothing of it is on in the game:** `StageEffects.Chosen` is null. Switched on by naming a manner there (`"ink"`); the other manner's folder is then deleted.

| Where | What it is |
| --- | --- |
| `Assets/Data/data/battle/stage-effects/<manner>/<name>` (`StageEffect`) | what is seen at one moment: parts, each from its own time on |
| `Assets/Data/data/battle/stage-drawings/<name>` (`StageDrawing`) | a drawing in a few pictures, each flat shapes as SVG paths; written by `Tools/Models/stage-drawings/draw.py`, or by hand |
| `Screens/Battle/StageEffects` | the one player: which entry belongs to which moment, and its parts on the stage's clock |
| `Screens/Battle/StageDrawings` | the drawings as flat models, lined with ink as the figures are |

**One more is a file more.** The player goes by the entry's name: `hit`, `critical`, `miss`, `fall`, `fades` (an enemy goes), `lies` (a hero lies there),
`status-<id>` (while it lasts; its `icon` stands over the fighter), `status-<id>-acts` (it hurts or heals), `reaction-<id>` (its name floats besides).
`hit-<attack>` (`hit-stab`, `hit-swing`: the clip's name) goes before `hit`, for critical ones as well. Without an entry nothing is seen.

**Parts:** *Drawn* (a drawing: size, place, turn, movement, growth, how long each picture is seen, how often around; ink line, glow, lying on the ground),
*Sparks* (the engine's particles, their two colours written as `#rrggbb`), *Tint* (the figure's colours lean toward one: `Actor.Tint`, with everything it wears), *Shake*
(the stage's camera, px), *Hold* (the stage's clock stands). What lasts goes through its parts again and again (`repeats`), after a beginning that is seen once
(`repeatsFrom`: a hero's colours leave when the body has landed; whoever lies there already has no beginning). Places are metres of an average man from the feet of whoever it happens to: X toward whoever did
it, Y up, Z toward the viewer; a larger body's are larger. What lasts hangs on the figure and goes with it; the rest stays where it happened.

**Without movement** (the setting, reduced motion) each shows its one moment `stillAt` for `stillFor`, a status's as long as it lasts; no shake, no hold. Sped up:
only what lasts.

**An entry that can't be shown** (a mod's, with a colour that isn't one; a file of another kind) is left out and said once in the log.

**For whoever draws the next ones:** what glows before a body and what glows behind it don't go together in one effect: the engine's halo belongs to the nearest
light, so patches of the far one would lie on the body. A drawing's thin tips need no care; an outline has no holes (a ring is two halves: `ring` in `draw.py`).

**Changed elsewhere:** `Actor.Tint`, `ModelInstance.CastsShadows`; `BattleMarkup.Statuses` takes the icons once a manner is chosen.

**Still to do when a manner is chosen:** `[Kind]` on `StageEffect` and `StageDrawing` for the editor's New entry; the other manner's folder, its rules in `battle.css`
(`manner-…`) and its drawings away.

**Cost** (Release, CPU Vulkan, 1440 × 950, 16 fighters who all burn beside nobody burning): the player 0.015 to 0.03 ms a frame and 0.7 KB of garbage; the scene
up to 0.5 ms more; drawing (1.9 s a frame there) 1 to 9 % more in A, 6 to 20 % in B. Not measured on a graphics card.

**Checked:** `StageEffectsTests` (14), `StageDrawingsTests` (2), `StageEffectRecordTests` (5), `SceneTintTests` (1), the records' layouts and fixtures; 120 mutations, all
noticed in the end (88 of the player, the drawings and the stage's hooks, 24 of the records' checks, 8 of the engine). The looks themselves are judged by eye.

## The step table: D1 "built, waits for the user's choice"
## "Seams" of step C4, the row D1–D4: `StageEffects` (step D1) is where they hang; D3 and D4 only add entries (`status-<id>`, `reaction-<id>`) and drawings.
D2 adds entries for blows (`hit-<attack>`), and a name in `Moments` with a line in `Cued` for each moment the player doesn't know yet: arrows and flasks in the air, Guard, Evade,
Meditate, fleeing, traps, the masterworks.
## Line 1146 and 1183 (step B1): the fades between clips can be watched in the films of D1's page (Slow helps), but the page doesn't ask about them.
**Still open:** the weapons the clip table doesn't name; every film has a sword.

## Design questions, built as recommended (next free GM5 numbers)

| Question | Built | Other choices | Where |
| --- | --- | --- | --- |
| The manner | A, drawn, recommended; neither is on | B, light; one for each sample ("1a 2b") | `StageEffects.Chosen` |
| A critical blow | A holds the whole stage for .12 s, no shake; B shakes for a third of a second | no hold; a short one for every blow | `stage-effects/<manner>/critical` |
| A status's icon | its own small picture on a disc, 21 px (the plain ▼ is 15) in the same place | the plain ▼ in the element's colour; the picture with the turns left | the entry's `icon`, `battle.css` |
| A reaction's name | over the number for 1.7 s; also when the battle is sped up | in the log only; as a number's plain word | `StageEffects.Cued`, `battle.css` |
| A fallen hero | the colours leave them once the body lies (A), or turn pale and blue (B) | as before; half seen through | `stage-effects/<manner>/lies` |
| Sped up | only what lasts, and the reaction's name | each blow's one still moment; nothing | `StageEffects.Cued` (`seen`) |
| The number over the target's ▼ | as step C4 has it: it covers the mark for a moment | it begins higher; the mark goes while a number stands there | `BattleStage.Float` |
| A Sparkling enemy's glow (GM5-93) | still open: nothing built | an entry `sparkling` that lasts, and a line in the player | `StageEffects` |

## Docs/Scene.md: `Actor.Tint` (the colours of a figure and its gear lean toward one, mixed in sRGB, what glows keeps its glow), `ModelInstance.CastsShadows`.
## Docs/Engine-Plan.md, the log: "GM5 step D1: the first looks as samples (…)"; the choice waits for the user.
