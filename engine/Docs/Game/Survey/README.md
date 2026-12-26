# The survey behind the game plan (2026-11-12)

Four files describing the repo as it stood on 2026-11-12 at `29d110d` (`main`, M12 done, 3720 tests), written that day
by four read-only workers, one per file, for the planning that wrote `Docs/Game-Plan.md` (GM1–GM18); nothing in the
repo was changed for them. The plan was built on them, its facts checked against the repo the same day. They were
kept outside the repo, in `~/.cache/stat-fick-build/claude-work/port-plan/` on the user's PC, and were copied here
unchanged on 2026-11-12 so that every machine, the cloud's sessions too, can read them (nothing in them needed fixing
for the move: they hold no links and no path naming their own folder).

**A snapshot, not kept current.** Nothing here is updated after 2026-11-12. Where a file differs from the repo or from
`Docs/Game-Plan.md`, the repo and the plan win. The line numbers they give into other files ("EP 1446", `app.js`
17–149) are those of `29d110d`. Paths are relative to the repo's root unless a file says otherwise
(`old-game-systems.md`'s are relative to `old-game/`); where a file names the root as an absolute path,
`/run/media/system/M.2_2TB/Stat Fick Repo/`, that is the repo's place on the user's PC.

## The files

**`old-game-systems.md`** (1119 lines; its worker read `old-game/`, counting from the scripts and JSON themselves and
marking what comes only from `old-game/Docs/Notes.md` "(Notes)"): the old game system by system. An overview (at a
glance, how it starts, how the code is organised, its state and save format, screens, rendering, time and randomness,
the test client as the reference harness, what the engine already has); then 31 systems, each with its files, rules,
data and port notes (the character sheet, races, classes, spells, items, the forge and reforge, combat rules,
enemies, their AI and the bosses' mechanics, loot, the battle's presentation, cutscenes, shops and towns, interiors,
alchemy, the Adventurers Guild, world rules, encounters, the map, companions, the Church of Talos, Hearth Home,
Limitless, music, sprites, settings, the interface shell, saves and data loading, the desktop shell and test client);
every screen in a numbered table (§3, the numbers the plan cites); the dependency graph, what must exist before what
(§4, which the plan's grouping follows); sizes; and the questions a planner would ask that the code can't answer.

**`engine-for-the-port.md`** (1508 lines; its worker read `engine/CLAUDE.md`, the repo's `CLAUDE.md` and every
`engine/Docs/*.md` but `Port-Tasks/`, the four largest design docs, `Editor.md`, `Scene.md`, `Packaging.md` and
`Assets.md`, each by a reader of its own, the source tree only to confirm names): what Statventure gives the port and
how a milestone runs. How the project runs a milestone (the milestone list as it was, how one starts, the design doc's
shape, "How each step is finished" verbatim, the asking rule, the manager and the workers, where the work happens);
what each engine milestone, M0–M12, provides, and the sandbox; what is left for the port (the standing rules, "At port
time", "What M7 … M11 leave for the port", M12 and the stand-in data library); the reference method (the harnesses,
what is compared and to what limit, the fonts, compositing, the player's folders, what can't be checked against
Chromium); the open engine items (the small tasks, M12's findings, "Windows check", the accepted differences); and the
conventions (docs, decision ids, branches, test infrastructure, folders, the mod format, pack paths, programs).

**`port-tasks-state.md`** (714 lines; its worker read `Docs/Port-Tasks/` (the README, every task's text, the drafts'
structure with spot checks), `Docs/Engine-Plan.md`'s "How to continue", "At port time" and decision sections for
tasks 2–14, and the old game's notes on tasks 1–12): the fourteen port tasks. A table (each task's state, dates,
decision ids and record); per task, what was built and where, and what the port carries over, rebuilds or remakes as
art; the general task, every enemy revamped with classes and spells; the dependencies and ordering constraints across
tasks; sizes; and the questions the docs leave to the port or the user. It opens with the warning on the reused
decision prefixes (G, P, M).

**`content-inventory.md`** (591 lines; its worker read `old-game/` and the engine docs, counting from the files, JSON
parsed and JavaScript tables read as text, naming the doc where a number comes from one): the content and assets the
content milestones are sized from, with no milestone recommendations. Content counts, the old game beside what the
approved drafts add (classes, spells, enemies, items, consumables, races, regions, music, sound …); the data schemas;
where each content table lives (file and lines); the art (how it is made today, by hand or generated, what counts as
placeholder, the engine's new look, every kind of visual the port must produce); audio; saves; open questions; and an
appendix on the other files (`objects/`, `music/`, `index.html`, `desktop/`, the test client).

## Added for GM5: the old battle's rules (2026-12-23)

Two files written the same way, by two read-only workers side by side, for GM5's design (`Docs/Game/Combat.md`): the
old battle rule by rule, with formulas, the order in which things happen, every random draw, the lines they stand on in
the old game at `63aeeeda`, and its faults. A snapshot like the four above, on its own date; the design wins where they
differ.

**`combat-rules-a.md`** (`combat-engine.js` and `combat.js` 1–2956): the battle's state and what a save keeps, the
fighters' values, turn order and a turn's start, a blow from its choice to its last effect, every effect type read
there, timed effects, falls, rewards, defeat and victory, the places later milestones hook into, faults F1–F34. Its
reader ran the old game's code: 639 random strikes and 500 random heroes against the written formulas, no difference.

**`combat-rules-b.md`** (`combat.js` 3917–7041 and `combat-ai.js`): the effect interpreter, items, poisons, ingredients,
stances, Meditate and Run, the AI's forecasts, candidates, scores and plan, the screen's content, the enemy files'
checks, the battle's setup and start, saving and restoring, 42 faults. From reading, its formulas run where marked.

Not covered by either: the bosses' mechanics (`combat.js` 2957–3916; GM13, GM14, GM16).

**Running the old battle.** `Tools/OldGameOracle/shared/battle/` loads the old game's own scripts, unchanged, in plain
Node behind a stub page (no Electron; about a second): `load.cjs`, `kit.cjs` (a hero, a battle, scripted draws, the log)
and `faults.cjs`, which shows 29 of the faults happening (`node Tools/OldGameOracle/shared/battle/faults.cjs`). Drawing,
sound, waits, clicks and real saves still need the test client.

## Added for GM6: the old towns (2026-12-23)

Two files written the same way for GM6's design (`Docs/Game/Towns.md`), a snapshot of that day; the design wins where they
differ.

**`towns-trade.md`**: what the save keeps, money, stock with its draws in order, buying and selling, the reforge anvil,
resting and camping, the shops' window and texts, the rooms, what the port has, hooks for later milestones, the old
checks, 18 faults, the questions asked.

**`towns-alchemy.md`**: the Apothecary's stock and window, brewing, recipes, potions outside battle, where ingredients come
from, every consumable's effect kinds, the records proposed, the old checks, 31 faults, the questions asked.

## Added for GM7: the old magic and the new spells (2026-12-25)

Four files written the same way for GM7's design (`Docs/Game/Magic.md`), a snapshot of that day; the design wins where they
differ.

**`magic-rules.md`**: a spell's numbers, casting in its order with its draws, the 36 old kinds of effect, summons, Control
Weather, what classes, races and gear change, how the others choose spells, learning, the old checks, 30 faults.

**`magic-content.md`**: the approved drafts read by script: 549 spells and the seven unchanged ones, their 116 kinds of
effect against what the battle has, the summoned creatures, a proposed record, gaps and double readings, a table of all spells.

**`magic-towers.md`**: the Magic Tower, the Institute of Magic, the rune circle, the spell book, the twelve Tier 10 scenes,
the old effects on the stage, what the Augmentation menu needs, states to capture, the old checks, 26 faults.

**`magic-port.md`**: what the port has for magic and what it lacks, place by place, the lists a new record kind must join,
what other milestones handed over, what can be built without them, contradictions between the papers.

## Corrections

`Docs/Game-Plan.md`, "Cross-cutting", "Corrections to the survey", records what was found against the repo on
2026-11-12 (the plan uses the repo's figures); in one line each:
1. `old-game/classes/newc/` holds 15 `.txt` drafts, a template and an `IGNORE/` folder of 6 files (not 14 drafts, an
   IGNORE file and a template).
2. The old game's `styles.css` is 4184 lines (4080 elsewhere is a count from `a32c5cb`).
3. The old checks failing on the old code too are 12 entries and 2 intermittent ones (2026-11-11), not 11.
4. The class files hold 260 distinct `type` strings, 139 of them inside `effects` lists (the survey's 131 counted
   differently).
5. `ARTIFACT_SHAPES` draws 49 objects, while the artifact records name 50 shapes and 76 glyphs.
6. `Docs/Assets.md` counted 129 class files and 169 enemy files (2026-11-02); the repo has 130 and 174 (settled
   2026-11-12 in `Docs/Assets.md`).
7. Nygheir's file has no `phaseTransitions` entry (one file listed him among the bosses with a phase transition).

The survey also found three contradictions in the engine docs, settled on 2026-11-12 (`Docs/Notes.md`): M9's milestone
line named a JSON class loader M9 didn't build (`old-game-systems.md`, §2.30, repeats it; the class record and its
loader come with the port, `Docs/Assets.md`, Q27); `Docs/Editor.md`'s Status still had G3 open after M12-9 answered
it; and correction 6.
