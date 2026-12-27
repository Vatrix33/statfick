# Stat Fick on Statventure: the game's milestone plan

The engine is finished to M12 (`Docs/Engine-Plan.md`, "Milestones"; 3720 tests on `main` at `29d110d`). This file is
the plan for the port of the game itself (`../old-game/`) onto it: the game's milestones GM1–GM18, what each one gives
the player, what it starts from in the old game and the engine, what it adds from the approved port tasks, the art it
must close with, how it is checked, what it needs and what needs it, its weight, and the questions to ask the user
before it starts. Written on 2026-11-12 from a survey of the whole repo (four survey files, in the repo since the same
day in `Docs/Game/Survey/`, its README first: `old-game-systems.md`, `engine-for-the-port.md`, `port-tasks-state.md`,
`content-inventory.md`; a snapshot of `29d110d`, not kept current); every pointer below was checked against the repo the
same day, and where a survey and the repo disagree the repo's figure is given (listed in "Cross-cutting", "Corrections
to the survey").

Paths are relative to `engine/` unless they start with `../old-game/` or `old-game/`. "The old game" is `../old-game/`
as it is on `main`; "the drafts" are the approved port-task files in `Docs/Port-Tasks/`.

## How to use this plan (read this first)

**What it inherits.** Everything the engine's milestones run by stays in force, and this file points to it rather than
copying it:
- The asking rule: `Docs/Engine-Plan.md`, "Ask the user about design choices — at once, never improvise." (the M11
  exception ended with M11) and the root `../CLAUDE.md`. Every design choice is asked with the question tool (2–4
  options, the recommended one first with its reason) as soon as it comes up and recorded with its date; never carried
  on with an assumed answer.
- Stopping at the end of each milestone and waiting for the user's go: `Docs/Engine-Plan.md`, "Stop at the end of each
  milestone".
- Keeping the docs current after every step: `Docs/Engine-Plan.md`, "Keep the notes current".
- The machines, git and pushing: `../CLAUDE.md`, "Where this is worked on" and "Git"; workers in worktrees with a
  merge worker (`Docs/Engine-Plan.md`, "Merging (user decision 2026-11-02)"); at most six workers (the user,
  2026-12-22, when GM4 started beside GM3; four before), one full run or mutation run at a time under the shared lock
  (`Docs/Editor.md`, "Steps"; `Docs/Packaging.md`, "Steps").
- Headless work: no window on the user's screen (full runs inside `cage` on wlroots' headless backend; the engine's test
  windows hidden), audio from a session only at volume 0, the player's real folders never written
  (`Docs/Engine-Plan.md`, "How each step is finished", items 1 and 2; "Decision on test runs and the player's folders").
  The game program, once it exists (GM1), is run from scripts only with a scratch per-user folder, as the sandbox and
  the editor are (`XDG_DATA_HOME`, `--player-folder`).
- The method (references first, the rule ported, a test against the reference): `Docs/Engine-Plan.md`, "Method", and
  for 3D `Docs/Renderer-3D.md`, "Method".

**How a game milestone runs** (the order M9–M12 followed, `Docs/Engine-Plan.md`, "Starting M9", applied to the game):
1. `git pull`; read this plan's section for the milestone, the port-task files and decisions it names, and the
   design docs of the engine areas it uses.
2. Check the section's facts against the code (the old game and the engine) and note any that moved since 2026-11-12.
3. Ask its questions (GMn-1, GMn-2 …) at its start (GP-6), all at once with the question tool, four per call; record
   the answers with their dates in this file under "Decisions for GMn" (opened in the milestone's own section), with a
   pointer line in `Docs/Engine-Plan.md`'s index of decisions ("Open questions for later milestones"; GP-7).
4. Where the milestone's content is not approved yet (the enemy revamp, task 14's drafts, the three new regions, new
   music themes, the sound list, task 15's weather drafts: the climates, the battle effects, the travel amounts, which
   events move and how they ease, Control Weather's reach and length on the map, each dungeon's and site's weather, WX9,
   WX10, WX12, WX13, WX17; the three weather classes, GM8-4), write the drafts and have them approved first, as task 14's DG2 and "At port time" lay
   down ("Where an answer leaves a draft to port time, that draft is written and approved then"): a sample first, then
   batches, each approved, as tasks 10, 12 and 13 were.
5. Write the milestone's design doc, `Docs/Game/<Aspect>.md` (decisions; what exists, checked against the code of both
   the old game and the engine; method; design; steps with **Owns:**, **Must not touch:** and **Finished:**; how it
   works; status), split the milestone into steps run in waves as `Docs/Packaging.md` did, and run each step as below.
6. At the end: tick it under "Milestones" here, update the notes, report what was done and what wasn't checked, and
   stop until the user's go.

**How each step is finished** (the engine's rule, `Docs/Engine-Plan.md`, "How each step is finished", with what the
game adds):
1. `Tools/Scripts/test.sh` passes in full on the GPU and on lavapipe, under the shared lock and inside the headless
   compositor, nothing held unless recorded as held. A number the user chose, or a tolerance, isn't the step's to
   change; a flaky test gets its cause found.
2. New tests can fail: every rule they cover broken one at a time (`Tools/Scripts/mutate.py`), every survivor accounted
   for, the count reported, and no mutation writing to the player's real folders.
3. **Rules against the old game.** Where a rule is the old game's (not changed by a rework), the reference is the old
   game itself:
   - the pure rules modules, which load in Node (`module.exports`): `CombatRules` (`combat-engine.js`), `CombatAI`,
     `ForgeRules`, `WorldRules`, `WorldRegionData`, `ContinentRules`, `ContinentShape`, `EncounterRules`,
     `GuildQuestRules`, `GuildInformationRules`, `ShopRules`, `LimitlessRules`; their results for every input the test
     names are generated once and committed (as `Reference/*-results.json` are), so the tests run where there is no
     Node. (The PC's shell has no `node` on its PATH, checked 2026-11-12; how the generator runs Node, Electron's own
     or an install, is the first step's to settle.)
   - the rules inside `app.js`, `combat.js` and the window-only `AlchemyRules`/`AlchemyData`: through the old game's
     test client in Chromium (`Tools/Scripts/chromium.sh old-game/test-client --script=<file> --call=<function>`), with
     randomness stubbed as the old checks stub `Math.random`, and the measured values brought out through the test
     preload's save hook (`Docs/Notes.md`, 2026-11-11/12, "getting data out of the old game's headless test client").
   - the old game's own checks (`old-game/test-client/tests/`, 49 `*-browser.js` files and the suites): every rule one
     of them checks has a port test with the same expectation, named after it.
   Where a rework changes a rule (tasks 10, 12, 13, 14, 15, the enemy revamp, the three new regions), the approved draft and
   its decision ids are the reference, and the test says so.
4. **Screens against Chromium.** A screen the old game still has unchanged is compared with Chromium captures of the
   old game (`Tools/Scripts/make-game-references.sh`, `make-scaled-game-references.sh`, `make-layer-references.sh`;
   `GamePaintTests`' 24 levels / 3 %, the layout box for box, compositing layer for layer, at 1 and 1.65, 3D views and
   inline SVG art masked). A screen that is new or changed is shown to the user as captures for approval first, then
   tested against Chromium rendering the port's own markup, as the editor's screens are (PaintReference, 12 levels /
   0.2 %).
5. **3D against Blender.** Every model, stage, clip and cutscene against Blender 5.2's renders and evaluations
   (`Tools/Scripts/make-blender-references.sh`; `ReferenceLimits.M6`, `ReferenceLimits.DetailedStage` for detailed
   stages; clips within Animation.md's limits), after the user approved them through Blender renders: the first model of
   each rig family (Decisions for M7, "Model approval"), every boss model and cutscene (M10's bar, `Docs/Scene.md`, "The
   bar for the port's cutscenes"). **Every model is regenerable from its script** (GP-4): the step that makes or changes
   a model rebuilds it from its Blender script on the PC and checks the result equals the committed `.glb` and renders;
   the cloud, without Blender, tests against what is committed.
6. **Sound by ear and offline renders.** Effect patches as fixtures against Chromium's OfflineAudioContext (the engine's
   nodes render each patch's graph as Chromium does), their offline renders committed, and each sound approved by the
   user's ear in a real terminal (a session plays only at volume 0); new music themes rendered by the old composer in
   Chromium (`make-theme-references.sh`, `test-themes.sh`) and approved by ear.
7. Docs: this file's Status and the milestone's section, its design doc, `Docs/Engine-Plan.md`'s "Current task",
   `Docs/Notes.md`, and on the PC Claude's memory file `stat-fick-port.md`.
8. Commit and push as `../CLAUDE.md` says (a cloud session pushes its branch and opens a pull request).
9. At the end of a milestone: tick it, report, stop.

**Where each kind of work runs.** Blender (models, stages, clips, cutscenes, regenerating a model) only on the user's
PC; the old game's test client and Chromium captures on the PC or under Xvfb in the cloud (Electron 44.5.0's download
gotcha: `Docs/Notes.md`, 2026-11-11); everything else anywhere; the Windows PC builds and tests only
(`Docs/Engine-Plan.md`, "Windows check").

## Decisions for the plan

**The user's decisions (2026-11-12, asked through the manager with the question tool).**
- GP-1 **Reworks built in while porting:** each system's milestone ports the rules once and fills them with the
  approved content directly (task 10's 256 classes, task 12's 381 reworked + 168 new spells with statuses and
  reactions, task 13's classes inside 10's drafts, task 14's 12 dungeons built during the port); the old game stays
  the reference for everything the reworks don't change. (Not "faithful port first"; not "faithful rules, new
  content".) This answers the question left open since 2026-11-05 ("whether the approved port tasks 10, 12, 13 and 14
  are built while porting or after the faithful port", `Docs/Engine-Plan.md`, "Current task" and "At port time").
- GP-2 **Milestones cut by aspect, ordered for implementation:** one milestone per game aspect. (Not "by playable
  slice"; not "by layer".) As asked, the option read "Milestones cut by aspect, playable early: … ordered so a playable
  loop (a character, one region, combat, a town) exists after the first few"; the "playable early" part was the
  manager's wording, and the user dropped it with GP-5 (2026-11-12): the order serves implementation only.
- GP-3 **Each milestone includes its art:** a milestone closes only with its final 3D art for its aspect (no stand-in
  visuals shipped, no separate art milestones). (Not "art milestones after gameplay"; not "all art last".)
- GP-4 **Workers make the models by Blender scripts:** Blender Python that builds the models procedurally (rigs from
  parts, palette slots, equipment layers), as the old SVG sprites were built in code; every model reproducible from the
  repo, checked against Blender renders; the user reviews renders and may hand-model any piece. (Not "the user by
  hand"; not "mixed".) The engine's test models are already made this way (`Tools/BlenderReference/make_models.py`,
  "the script is their source", `Docs/Renderer-3D.md`, "Reference harness").
- GP-5 **No early playable loop; the order made for implementation, not the recommendation** (the user, 2026-11-12, the
  question tool, none of the three options taken): "I dont need an early playable loop. Create a Milestone order that
  makes it best to implement". The question had been: GP-2 asked for a loop after the first few milestones, but under
  GP-1 a region's enemies are the revamped ones, which need the reworked classes and spells first (C2, SP16), so the
  first order reached enemies on the map only after its GM10. (Not the first order as planned, the walkable world and a
  town early, the recommendation; not classes, spells and the bestiary ahead of the continent and the towns; not the
  old game's enemies, classes and spells as interim content.) The milestones were reordered the same day for
  implementation ("Why this grouping and this order").
- GP-6 **Each milestone's questions are asked at its start** (the user, 2026-11-12): GM1's are asked now, before it
  starts; each later milestone's when it begins, as M11's and M12's were (`Docs/Engine-Plan.md`, "Starting M9").
- GP-7 **Where the answers are recorded** (the user, 2026-11-12, confirming the plan's proposal): in this file, under
  "Decisions for GMn" in the milestone's own section (dated, who decided, "**…, not the recommendation:**" where the
  user chose otherwise, the options not taken as "(Not …; not ….)", Engine-Plan's style), with a pointer line in
  `Docs/Engine-Plan.md`'s index of decisions ("Open questions for later milestones").
- GP-8 **Effort on the 3D models** (the user, 2026-11-15, said to the manager right after GM2's eight answers, "Decisions
  for GM2"; a standing word, recorded as said, for every milestone with 3D art, GP-3): "I want you to note that i want
  to assign a lot of effort into the 3D Models. I really want them to look very good". How a milestone plans for it is
  its design doc's to say (GM2's: `Docs/Game/Hero.md`, "Design", "Meeting GP-8"), and what "very good" means is asked
  of the user there, not assumed.

- GP-9 **GM12 dissolved: the three new regions built with the systems that hold them** (the user, 2026-11-20, a cloud
  session, the question tool, the recommended option; the user asked: "I have noticed that GM4 is the continent port and
  GM12 are the 3 new regions. Cant both of them be done at once? Would that not make it easier to do at once?"). Not
  everything of GM12 can move into GM4: their enemies, encounters, forage, stages, shops and quests need systems built
  after GM4 (GM6, GM9, GM10, GM11), and GM4 must stay early (GM5 and GM6 need the map and the towns). So: **GM4 designs
  and builds the three regions whole as far as the map goes** (names, identity, level bands, terrain, roads and
  connections, the settlements' places and their map models, the region themes and battle arrangements, GM4-10), and
  **each later milestone fills them in while it builds its system for every region**: GM6 their settlements' shops and
  Apothecaries, GM7 the Magic Tower of any castle city among them (GM4-9b), GM9 their enemy types (drafted with the
  revamp), GM10 their encounter tables, forage tables and battle stages (and wires their battle arrangements with the
  other regions'), GM11 their guild services and quests. No milestone comes back to them afterwards. GM12 is
  removed; the milestones keep their numbers (17 milestones, GM12 marked dissolved). This answers GM4-4 (its (a),
  widened); GM12-1 and GM12-3 move to GM4 (GM4-9, GM4-10), GM12-2 to GM9 (GM9-6). (Not GM4-4's (a) as written, the land
  in GM4 and GM12 a smaller milestone after GM11 adding the rest in one go; not GM4-4's (b), GM12 whole with the three
  shown as plain uncharted land until then.)

- GP-10 **Port task 15, Weather, built across the milestones** (the user, 2026-11-20, the question tool, WX1 in
  `Docs/Engine-Plan.md`, "Decisions for task 15, Weather"; the task `Docs/Port-Tasks/15_Weather.txt`, its 23 approved
  events `15_Weather/weather-list.md`): GM4 builds the world's weather (each region's climate as weather fronts that
  drift with a prevailing wind and ease as they go, WX2, WX8, WX9), its looks on the map (rain and fog in looks only, WX3)
  and its travel effects (snow, sand and heavy rain slowing travel, WX5); GM5 starts a battle in the weather where it
  starts and applies the events' battle effects (WX4); GM7 gives Control Weather the shared set, retuned (WX4, WX6);
  GM10's stages show every event; GM17 balances its numbers. (Not a milestone of its own; not after the port.) Added
  the same day: Control Weather castable on the map too (WX10, GM7 with GM4's fronts), and three weather classes,
  Forecast, Cloudstrider and Natural Disaster, designed at GM8's start and built there (WX11, GM8-4). The list's battle
  effects and locations are examples only: each event's buffs and debuffs (GM5) and each region's climate (GM4) are
  designed properly, asked and approved when the weather is built (WX12, WX13). Heavy Rain added between Light and
  Torrential Rain, slowing travel a little off the roads (WX14). Stormwake Hills always rains, at least Light Rain, one
  level heavier at night up to Thunderstorm, Control Weather overriding it for its hours (WX15). Bosses whose mechanics
  do or could touch the weather (Tankina's storm, Juila's seasons, and others GM13, GM14 and GM16 find) are integrated
  with it when ported, each asked then (WX16). Only battles in the open take the weather; indoors and underground none
  unless the place gives its own (WX17).

- GP-11 **Every model after GM2 in the anime style of the look study** (the user, 2026-12-02, said to the manager after
  seeing the look study the manager had made on the user's request, an elf woman and a human man; recorded as said, as
  GP-8): "Now that the anime models are done, i like them way more that the current player models. For now, finish GM2
  as planned, then i want you to make a note: All future models will have this anime style the test models have, same
  applies for the weapons, armors and everything else not mentioned. The current models that are still in the old style
  will be reworked when the game is fully ported". And in a second message the same day: "These old models can be used
  as reference for when the new models will be made. To test-fit the new-style weapons and armors, create a single model
  for each body-style".
  **The manager's reading (not the user's words):** GM2 is finished as planned, its approved models, parts, emblems and
  looks unchanged. From GM3 on every new model (figures, weapons, armour, everything else) is made in the style of the
  two test models: the look study of 2026-12-02, an elf woman and a human man, in the repo since the same day (the style
  as built, what the user said while it was made and the open questions: `Docs/Game/Style.md`; its sheets
  `Docs/Game/Style/`; its scripts `Tools/Models/anime-study/`). The models still in the old style are reworked when the
  game is fully ported (after the last game milestone), not before, the old-style models (GM2's bodies, parts and looks)
  the reference for what each new one is to show; the plan has no milestone for that rework yet. The new style gets fit
  models, one per body style, on which new-style weapons and armour are test-fitted before the old bodies are reworked.
  What the style asks of the engine and of the data is not decided by this: the answers below settle part of it, the
  rest is asked in GM3's detail round (`Docs/Game/Style.md`, "Open questions for GM3's detail round").
  **GP-11's answers (the user, 2026-12-02, the question tool, asked by the manager the same day; decisions for GM3's art
  and engine work, not GM2's):**
  - GP-11a **Which bodies get a fit model: "Six: both sexes, three builds (Recommended)"**: a man and a woman in each of
    slender, average and strong, with human proportions; the other races are fitted later through their size ratios.
  - GP-11b **When they are made, not the recommendation: "Now, beside GM2"**: the manager builds them itself (Blender
    work) while GM2's steps go on unchanged. (Not "At GM3's start", the recommendation.)
  - GP-11c **What a fit model is: "On the game's skeleton, plain clothes (Recommended)"**: weighted to the skeleton the
    34 clips play on, in plain close-fitting underclothes, so gear attaches as in the game and can be checked standing,
    walking and swinging.
  - GP-11d **Proportions: "As the test models (Recommended)"**: about 7.5 heads (the woman 1.72 m, the man 1.81 m),
    which is GM2's Q1; slender and strong differ in girth and muscle, not in height or head size. (The question's text
    gave "about 7.5 heads … the man 1.81 m" for both; the user's answer was "As the test models", and the models as
    built are the reference: measured to the top of the hair the woman is 7.5 heads and 1.72 m, the man 7.1 heads and
    1.80 m, `Docs/Game/Style.md`, "Proportions"; the manager tells the user the man's measure.)
  - GP-11e **Skeleton, not the recommendation: "Add hair and cloth bones now"**: the new-style models carry extra bones
    so long hair, skirts and capes can swing. (Not the game's bones as they are, the recommendation.)
  - GP-11f **Hands: "Separate fingers, moving together (Recommended)"**: five fingers modelled, the four moving as one
    block and the thumb on its own (no finger bones, as GM2's Q2).
  - GP-11g **How the extra bones move: "Simulated by the engine (Recommended)"**: spring bones, hair and cloth swinging
    from the body's own movement in every clip, no keying; a new engine part (springs, simple collision with the body),
    tested by its rules rather than against Blender. (M7's rule had secondary motion keyed in each clip, no simulation
    and no spring bones: `Docs/Engine-Plan.md`, "Decisions for M7"; `Docs/Animation.md`.)
  - GP-11h **What swings, not the recommendation: "Hair, cloth and soft body"**: long hair, skirts, capes and capelets,
    wide sleeves, scarf ends and similar hanging pieces, and a little soft movement of the bust on female bodies. (Not
    hair and cloth, the recommendation.)
  - GP-11i **When the engine part is built: "First thing in GM3 (Recommended)"**: the fit models are made now with the
    extra bones already in them (they play the 34 clips, hair and cloth still stiff); the engine part is planned and
    asked about in GM3's detail round and built first there.
  - GP-11j **The fit bodies approved: "Yes, all six (Recommended)"** (the user, 2026-12-02, the question tool, asked by the
    manager with the six shown: "Are these six bodies right as the basis for test-fitting new-style weapons and
    armour?"; recorded by GM2 step 9d): the six new-style fit models the manager built, a woman and a man in each of the
    slender, average and strong builds, in plain underclothes, on the game's skeleton with the extra hair and bust bones.
    They stay in the manager's scratch (builders and `.blend` files) until a step of GM3 brings them into the repo. The
    rough points known and kept for GM3: plain shoulders on the men, the hair stiff until it is simulated, the left hand
    touching the bust in the ready stance, no "contacts kept" data for these bodies yet.

**Earlier decisions that bind the plan** (each where it is recorded):
- **Old saves are never imported.** "Saves start fresh" (`Docs/Engine-Plan.md`, "User decisions (2026-10-16)",
  Data); "old saves aren't imported, decided 2026-10-16" (Decisions for M9, "Character export and import";
  `Docs/Assets.md`, Decisions, "The old game's saves aren't imported (2026-10-16)"); C12 "Saved characters are ignored"
  (Decisions for task 10). The old-save rules the tasks built in the old game (G33, R15, A11, L17, W15 and their kin)
  concern the old game only; DG33 applies R15's way to "the port's own saves".
- **C32, the three duties for the classes** (the user, 2026-11-11; "At port time"): (1) the classes are unchanged in
  the old game and during the port the classes in the drafts are added; (2) during porting every class is inspected for
  errors and inconsistencies (in the drafts and against the game's rules, before or while it is built); (3) after the
  port every class feature is tested so that it works as intended (every level of all 256 classes, 259 with task 15's, passives and skills
  included). Task 13's classes come under them too (NC1, NC19).
- **DG1 and DG2:** task 14 is built during the port itself; its rules and main choices are answered (DG1–DG74), its
  content (dungeon enemies and stages, bosses, items, numbers) is drafted at port time and approved by the user then
  (the list: `Docs/Engine-Plan.md`, "Where task 14 stands (2026-11-12)").
- **W27:** the three new regions (the rocky highlands, the steppe, the west-coast delta) are made in the port: "their
  names, identity, terrain, enemies, level bands, towns and connections are made in the port" (Decisions for task 8;
  `Docs/Port-Tasks/8_Map_Rework/README.md`), draft 6 the reference for the map (W26).
- **The general enemy revamp** (the user, 2026-11-11; "At port time"; `Docs/Port-Tasks/README.md`): "all enemies are
  revamped during the port, because their classes have changed (task 10) and an upcoming task will change the spell
  system as well"; every enemy, with C2 (the enemies using the old classes reworked once the port has built task 10's
  classes) and SP16 (enemies' spells may carry augmentations, chosen per enemy in the revamp) part of it.
- **The asking rule** (above) and the order of the tasks (`Docs/Port-Tasks/README.md`, "The order": each builds only on
  earlier ones; "They are added to the game during the port, in that order", Decision on the user's tasks for the port).
- **The look** (User decisions 2026-10-16; Decisions for M6, M7, M10): characters, enemies and items are real-time 3D
  Blender models with cel shading, ink lines and full animation sets; battles keep the fixed orthographic side view on a
  3D stage; the map is 3D terrain seen from above; banners and cutscenes are remade in Blender; the UI is the engine's
  own; classes stay `.json`, everything else goes into packs; Linux and Windows. The user's requirement of 2026-11-05:
  **the boss and enemy models are as detailed and high-quality as the cutscene scenes** ("At port time"). The first
  model of each rig family is approved before the rest of that rig is made (Decisions for M7, "Model approval").
  **Since GP-11 (the user, 2026-12-02):** every model from GM3 on is made in the anime style of the look study
  (`Docs/Game/Style.md`); GM2's models stay as approved until the old-style models are reworked after the port.
- **Sound effects** (the user, 2026-11-03, Decisions for M8): the finished port has proper sound effects; the old game
  has none; which ones is asked at port time (the first asked for: slotting a rune).
- **The data library** (M12-9, closing G3): the port's record kinds live in `Statventure.Game.Data`, which the game
  links and the editor loads from the game's folder.

**Chosen by the plan itself** (internal, doc and tooling matters the manager left to this plan; none changes the game):
- The milestones are `GM1`…`GM18`, the plan's decisions `GP-n`, a milestone's questions `GMn-k`. Checked free on
  2026-11-12 in `engine/Docs/` (with `Port-Tasks/`) and `old-game/Docs/`: neither `GM` nor `GP` followed by a number
  appears. The identifiers already in use there: `M` (the engine's milestones, `M10-2`, and task 5's M1–M26), `Q`
  (detail rounds, `Q1`…, `Q-A`…), `S` (questions during steps: `S3-1`, `S5-Q1`, `S6-A`, `S7-14`, `S9-D`), `P` (task 9's
  P1–P31 and the editor's P1–P38), `G` (task 2's G1–G34 and the editor's G1–G6), `SP`, `DG`, `C`, `W`, `NC`, `L`, `A`,
  `T`, `R`, `N`.
- Each milestone's design doc is `Docs/Game/<Aspect>.md`; its worker branches are `gm<n>-design`, `gm<n>-step<k>`.
- The plan's reading of GP-3: a milestone closes with the final art of its own aspect; what belongs to a later
  milestone's aspect (an enemy's model during combat core, a summoned creature during the spells) shows as the engine's
  stand-in test figure in development builds until that milestone, and the release (GM18) checks that no stand-in is
  left. Each section names what it shows as a stand-in meanwhile.

## Milestones

Each milestone is finished only when its tests pass and its art is final for its aspect (GP-3); the next one starts on
the user's go, its questions asked first (GP-6).

- [x] **GM1 Foundation: the game program, its data library, saves and settings** (done 2026-11-15; 4695 tests,
  4130 + 565, on the GPU and on lavapipe; `57a88f7`):
  - The game's own program replaces the sandbox (`stat-fick`, `Stat Fick.exe`); the real `Statventure.Game.Data` library
    replaces the stand-in, with the save and settings records.
    - Save slots, autosave, character files, the start screen, the in-game menu (Save/Load Character, Open game folder,
    Quit, zoom, fullscreen, About and credits), the settings screen with Dev Mode's switch and the mod list; the
    interface sounds.
  - The game's stylesheet in `ui.pak`; the game-screen references recaptured (GM1-1); the symbols outside the fonts.
- [x] **GM2 The hero: the character sheet, races and looks** (done 2026-12-04, ticked on the user's word; 11892 tests,
  10517 + 1375, on the GPU and on lavapipe; `3c477eef`):
  - The sheet (attributes, levelling and EXP, HP, Mana, Armor, Evasion, the purse) with a live 3D figure of the hero
    (GM2-2), the actor record every combatant shares, the race carousel and the character maker (GM2-1, GM2-6, GM2-7),
    the 28 races' records and the nine playable races' passives.
  - The game's new look (GM2-3, GM2-8), the humanoid rig family with its clip set and the maker's parts (the 72 old
    looks as presets), the nine race seals as 3D emblems (GM2-5).
- [ ] **GM3 Arms and armour: the forge, artifacts and the inventory:**
  - Every forged weapon, armour piece, caster and rune; the 37 masterworks and Exotics; natural weapons; the 85
    artifacts and their level ramp; the 5 key items; the inventory and equipment screens.
  - The item models (parts per maker and material, garments on the bodies, unique designs) and the item pictures.
  - Since GP-11 (2026-12-02): every model in the look study's anime style; GM3 begins with the engine part that swings
    hair, cloth and soft body (spring bones, GP-11g–GP-11i), and the races' tails with it (GM2's Q85).
  - Started 2026-12-04 on the user's go: its five questions and GM3-6 answered early (2026-11-20), GM3-7 and its detail
    round Q1–Q16 on 2026-12-04 ("Decisions for GM3"); its design doc `Docs/Game/Arms.md` (23 steps in five waves, the
    springs first); its three picture questions (O1–O3) answered the same day.
- [ ] **GM4 The continent and travel:**
  - The 3D map of the continent (draft 6), travel along routes, the real-time clock, day and night, weather, unentered
    regions as blank parchment, the mountain's fog and clouds, the boat, caravans and the carriage's rules.
  - The region music with the 4-second crossfade (in the engine since step A2); settlements and sites as places on the map.
  - The three new regions (W27) designed and built as far as the map goes (GP-9): names, identity, level bands, terrain,
    roads and connections, their settlements on the map (castle cities allowed, GM4-9b), their region themes and battle
    arrangements (GM4-10; GM10 wires the arrangements).
  - Port task 15's world weather (GP-10): the regions' climates as drifting, easing weather fronts, shown on the map,
    snow, sand and heavy rain slowing travel.
  - Started 2026-12-22 on the user's go, while GM3 is being finished: its ten questions answered early (2026-11-20),
    GM4-11 to GM4-18 on 2026-12-22 ("Decisions for GM4"), the detail round and what it raised by 2026-12-23; none is
    open; its design doc `Docs/Game/World.md` (44 steps in five waves, the old world's oracle and the records first).
- [ ] **GM5 Combat core: the battle, its rules and its stage:**
  - The turn meter, 5 AP, every action, damage, hit and crit, reactions, the old timed effects and task 12's 12
    statuses and 12 reactions, items in battle, loot, EXP and defeat, the ordinary AI, a battle saved and resumed;
    port task 15's weather in battle (GP-10): a battle starts in the weather where it starts, with its effects.
  - Started 2026-12-23 on the user's go, in a cloud session: its design doc `Docs/Game/Combat.md` (the rules first, which
    wait for neither GM3 nor GM4), GM5-1 to GM5-191 answered by 2026-12-25 ("Decisions for GM5"); what is done and what is left: there, "Steps".
  - The battle screen (the 3D stage view; no classic view, GM5-1), formations, the humanoid clips at work, the battle's
    effects, status looks, the battle settings, Dev Mode's combat setup.
- [ ] **GM6 Towns: the shops, the Apothecary and resting:**
  - Started 2026-12-23 on the user's go, beside GM5: `Docs/Game/Towns.md`; GM6-1 to GM6-165 answered by 2026-12-25
    ("Decisions for GM6"); what is done and what is left: there, "Steps".
  - Blacksmith, Tailor, General Store and Apothecary in every settlement, stock windows, selling, the reforge anvil,
    brewing and recipes, resting and camping; the 71 consumables, 56 ingredients and 62 recipes; the new regions'
    towns' shops with the rest (GP-9). The shops' stock lines name the day of the season (GM4-63): "Stock refreshes at
    Summer 13 · 06:00".
  - Seven interiors (Blacksmith and General Store, castle and town; the Tailor; the Apothecary, castle and town), the
    anvil, the cauldron, the potion, poison, ingredient, trap and carriage models.
- [ ] **GM7 Spells and magic: the spell book, Spell Augmentation and the Magic Towers:**
  - Task 12's 549 learnable spells and the 7 enemy-only ones, casting, summons, the spell book; Spell Augmentation and
    its menu; the Magic Tower and the Institute of Magic with their interiors; Control Weather offering port task 15's
    shared set, retuned, and castable on the map (GP-10, WX10). The Tower's and the Institute's stock lines name the day of
    the season (GM4-63).
  - The spells' effects per element, the 12 Tier 10 animations reworked (SP47), the Augmentation menu's 12 circles.
  - At its end the balance study once more with the real spells (GM5 step E1; again with GM8's classes and GM9's enemies).
- [ ] **GM8 Classes: the 256:**
  - Task 10's drafts (with tasks 11–14's classes at their end): every class's requirements, levels, passives and
    skills; the new counts, requirement kinds and the Moonfang; the class files in `classes/`.
  - The Classes, Skills, Passives and class spell choice windows; the red rarity; C32's duties (1) and (2).
  - Port task 15's three weather classes, Forecast, Cloudstrider and Natural Disaster, designed at its start (GM8-4).
- [ ] **GM9 The bestiary: every enemy revamped and modelled:**
  - The general enemy revamp drafted, approved and built for the 146 non-boss enemy files and the two new summoned
    creatures; Empowered and Sparkling enemies.
  - Every other regular enemy kind drafted with it: task 14's dungeon-only types (DG9) and the three new regions' new
    types (GP-9, GM9-6).
  - The creature rig families and every enemy's model, the Sparkling shine, task 6's Rift enemies remade.
- [ ] **GM10 Regions in battle: encounters, foraging and battle stages:**
  - The 89 zone tables and 567 groups, travel encounters and the encounter prompt, foraging, the regional battle themes.
  - The 33 battle biomes as 3D stages with time of day and weather (every event of port task 15, GP-10).
  - The three new regions' encounter and forage tables and battle stages, and GM4's battle arrangements for them wired
    (GP-9, GM4-10).
- [ ] **GM11 Companions and the Adventurers Guild:**
  - Up to three companions with full sheets, recruits and imports; the 15 guild halls, the seven quest types, the
    board, counter, tavern, hooded man (NC7), artifacts and trophies, the Quests card.
  - The two guild interiors as the detailed, clickable rooms task 2 asks for.
  - The three new regions' guild services and quests with the rest (GP-9). An artifact's "Available again on" names the
    day of the season (GM4-63).
- **GM12, dissolved (GP-9, the user, 2026-11-20):** the three new regions are built by GM4 (the land, the towns on the
  map, the region themes) and filled in by GM6, GM9, GM10 and GM11 with their systems; the number is kept.
- [ ] **GM13 The Church of Talos and Hearth Home, and the boss machinery:**
  - The boss machinery (phases, badges, boss music, intros held by the AI, the game's cutscene path, the boss
    simulator), built on the two site bosses: Tankina and Ornn with their mechanics, AI, retinues and four cutscenes.
  - Respecs, the Storm Reliquary (with Augmentation), Hearth Home's forge; the storm chapel and Hearth Home's own room.
    The Reliquary's and the forge's stock lines name the day of the season (GM4-63).
  - Port task 15 (WX16): every boss whose mechanic does or could touch the weather looked at and integrated with it,
    asked first (here Tankina's gathering storm, Ornn's eruption); the same in GM14 and GM16.
- [ ] **GM14 Bosses and Great Hunts:**
  - The eight Great Hunt bosses on GM13's machinery, with their seven mechanics and ten AI profiles, revamped and
    balanced by simulation; offered on the guild's boards, with trophies and rematches.
  - Their models at the cutscene bar, their phase looks and retinues (the core rig family's first model), their 12
    cutscenes (8 intros, 4 phase scenes).
  - Port task 15 (WX16): the bosses whose mechanics do or could touch the weather (Juila's seasons; the Deep Sea King,
    Gaian and Anatemis's Sunfall to look at) integrated with it, asked first.
- [ ] **GM15 Limitless and the endgame:**
  - Task 7's Limitless: Levels to 200, enemy scaling, keep-aside, doubled masterwork drops, Exotic drops, the Level-200
    reward.
  - The bosses' Level-100 class sets (drafted with them in GM13 and GM14) applied; the Limitless button and notice.
- [ ] **GM16 Dungeons:**
  - Task 14 whole, from its port-time drafts: the twelve dungeons with their 3D overviews, stages and their pools of
    GM9's enemies, warning, penalties, Delve and Nocturne Keep's quest.
  - Eleven new bosses and Saffron and Ool moved in, with their intros and themes; the dungeon themes.
  - The three masterworks, the Exotic, the eleven consumables and the smithing materials.
  - Port task 15 (WX16): the dungeon bosses whose mechanics do or could touch the weather integrated with it, asked
    first.
- [ ] **GM17 Balance and the class tests:**
  - C32's duty (3): every level, passive and skill of the 259 classes (with task 15's) exercised in play.
  - The balance pass by simulation (bosses, zones, races, classes, items, port task 15's weather); the user's playtest.
- [ ] **GM18 The release:**
  - The real game in both downloads (the data library with every kind, `packs/`, `classes/`), icons, the editor knowing
    the game's kinds.
  - The end-to-end check extended to play, the Windows check, the first release on the user's word.

### Why this grouping and this order

**The grouping** follows GP-2's aspects and the old game's own dependency graph (`Docs/Game/Survey/old-game-systems.md`,
§4: pure rules → catalogue data → the character record → the sheet → enemies → combat → AI and bosses → art →
presentation → loot → world → interiors → shops → companions → guild → sites → Limitless → music). Aspects too large
for one team were split where the code splits them: the world into the continent and travel (GM4: `world-engine.js`,
the continent, the map view) and the regions in battle (GM10: `encounter-engine.js`, `battle-scenery.js`, foraging);
combat into its core (GM5) and the bosses (GM13, GM14, GM16: `combat.js` 2957–3916 and the AI profiles 5850–6007); the
character into the hero (GM2) and the classes (GM8). Enemies are their own aspect (GM9) because the revamp is one body
of content and the creature rigs are one body of art. The bosses are grouped by where the player meets them: the two
site bosses with their sites (GM13), the eight that stay Great Hunts (GM14), Saffron and Ool with the dungeons they move
to (GM16, DG33).
The Institute of Magic sits with the Magic Towers in GM7, because in the code it is the tower window's second venue
(`magic-tower.js`, venues `tower` and `institute`). Companions go with the guild (GM11) because the tavern is where they
are hired (the only other way in is a character file) and recruits are one of the guild's own rules (`GuildQuestRules`'
`RECRUITS`). Music needs no milestone of its own: the soundtrack is already the engine's (M8), and each milestone wires
the themes its aspect plays (GM4 regions, GM5 battle, GM13 and GM14 bosses) or makes the new ones it needs (GM4
for the three new regions, GP-9; GM16). Sound effects are made by each milestone for its own aspect (GM1-6).

**The order is made for implementation** (GP-5): each milestone needs only what the ones before it built; nothing is
built twice, or built on a stand-in rule a later milestone has to replace; the reworked content comes before what
consumes it (GP-1: spells and classes before the enemies that use them); and each shared art family comes before its
users (the humanoid rig before every humanoid model, the creature families before the bosses on them, the room kit
before every interior). What each milestone needs from the ones before it:
- **GM1** needs only the engine (M9–M12): every later kind lives in its data library, every later state in its save.
- **GM2** needs GM1. It makes the actor record every later combatant is (the old game evaluates every actor through the
  sheet's own rules, `withActor`, `combat.js` line 143) and the humanoid rig, the shared family of every humanoid model
  after it: companions, recruits, the people in the rooms, humanoid enemies and bosses.
- **GM3** needs GM2: garments are skinned per body type (Decisions for M7, "Gear in detail") and weapons hang on GM2's
  sockets, so the gear follows the bodies while the humanoid family is open.
- **GM4** needs GM1 and GM2 (the clock's regeneration acts on actors) and nothing from GM3 or the battle. It comes
  before combat because a defeat carries the party to the nearest settlement, so GM5 builds its defeat on real places,
  and before the towns because a shop belongs to a settlement (castle city or town, region materials, stock windows on
  the clock). Its feature models (trees, rocks, ruins) are there for the battle stages (GM10) to reuse.
- **GM5** needs GM2 (actors, clips), GM3 (weapons, armour, artifacts, `armCharacter`) and GM4 (settlements for a
  defeat). It ports the effect interpreter for every effect type the old battle reads, so GM7 and GM8 add only the
  types their drafts mark "(new)".
- **GM6** needs GM3 (stock, reforging), GM4 (settlements, the clock) and GM5 (the battle rules its consumables fill).
- **GM7** needs GM3 (casters, runes), GM5 (casting, the statuses) and GM6 (the shop window the tower and the Institute
  are venues of).
- **GM8** needs GM7 (class spell choices; Augmentation for the Spellweaver, rituals for the Ritual Caster), GM5 (skills
  and passives in battle), and GM4, GM6 and GM7 for the counts their requirements read (caravan trips, regions entered,
  items reforged, potions brewed, runes fitted), so only the counts of later systems (Sparkling, the guild, Great
  Hunts, Limitless, dungeons) wait for their milestones.
- **GM9** needs GM7 and GM8 (the revamp gives enemies the reworked spells and classes, C2, SP16), GM3 (their gear) and
  GM2 (the humanoid rig every humanoid enemy is built on). It drafts every regular enemy kind at once, the existing
  ones, task 14's dungeon-only types (DG9: "drafted at port time with the general enemy revamp") and the new regions'
  types on GM4's identities (GP-9), so each creature family is opened once.
- **GM10** needs GM9 (the tables name enemies), GM4 (zones, travel) and GM6 (foraging finds ingredients).
- **GM11** needs GM8 (companions' classes, the hooded man's class information), GM10 (the Hunt, Cull, Search and
  Escort fights) and GM6 (Collect). It comes before every boss because boss balance is simulated with parties (the old
  simulators play parties, `../old-game/Docs/Notes.md`).
- **GM12** is dissolved (GP-9, 2026-11-20): the three new regions are made by GM4 and filled in by GM6, GM9, GM10 and
  GM11, so after GM11 the world is whole, before the bosses and the dungeons placed in it (the harpy dungeon in the rocky
  highlands, DG65).
- **GM13** builds the boss machinery on the two site bosses, each with one mechanic and one phase scene and neither
  needing the guild; it needs GM6 (the shop window, reforging), GM7 (Augmentation at the Reliquary), GM8 (respecs), GM9
  (Gorthok and the Vulcanic Ram are quadrupeds, the Apostles humanoid) and GM11 (parties for the simulations).
- **GM14** needs GM13 (the machinery, the simulator, the cutscene path) and GM11 (the boards that offer Great Hunts,
  the trophies).
- **GM15** needs GM14 (Anatemis's first defeat unlocks it), the bosses' Level-100 class sets drafted with them in GM13
  and GM14, and the systems it scales (GM2, GM3, GM5, GM8, GM11).
- **GM16** needs everything before it: task 14 builds on tasks 2, 3, 5, 7, 8, 9, 10 and 13 and on the revamp; its
  enemies are GM9's and scale through Limitless (GM15), its Exotic drops only under Limitless (DG36), its harpy dungeon
  lies in the rocky highlands (GM4's land, GM10's stages; GP-9), its bosses run on GM13's machinery.
- **GM17** is C32's "after the port"; **GM18** ships what is done.

What this order changed from the first one (written the same day, before GP-5, for a loop after the first few
milestones): the continent moved ahead of combat (GM4, GM5); the three new regions moved up to follow the guild
(GM12; dissolved on 2026-11-20 by GP-9, the regions now made with GM4 and filled in by GM6, GM9, GM10 and GM11); the Church of Talos and Hearth Home moved ahead of the Great Hunts and took the boss machinery with them (GM13,
GM14), with the two questions that apply to every boss (GM13-1, GM13-2); and the dungeon-only enemy types moved into
the bestiary, as DG9 has them drafted. The count stays 18: no merge or split was clearly better. (17 since GP-9, 2026-11-20: GM12 dissolved, the numbers
kept.)

## GM1 Foundation: the game program, its data library, saves and settings

**What the player gets.** Starting `stat-fick` / `Stat Fick.exe` shows the BRUTAL splash (2 s, skippable after 1 s, M12)
and then a start screen in the game's look (GM1-2): Continue (the last character; greyed while there is none, Q16b), New
character (its name asked first, Q2), Load (the slots, with "Load Character…" for a file, Q24), Settings, Quit and About
(Q16), then the character's page: in
GM1 the top bar over an empty page (Q5). A character is saved to its named slot after every change, as the old game's
`saveCharacter` is called after every change (92 call sites), and on quit; Save Character and Load Character write and
read the save's readable JSON in the Documents folder through an in-game file picker, a loaded file becoming a new slot
(Q9). The old Electron menu (File › Save Character Ctrl+S, Load Character Ctrl+O, Open game folder, Quit; View › reload,
zoom, fullscreen; Help › About) becomes an in-game menu (Decisions for M5: no native menu bar, no OS dialogs), opened by a
Menu button in the top bar and by Escape (Q7), without Reload (Q18) and with Settings and "Start screen" added (Q8),
About showing the credits with BRUTAL's copyright (M12 Q11) in the game's look (Q20). The Settings screen holds the
volumes (music, and the master and effects volumes M8 added; effects at 60 % on a first start, Q22), zoom, fullscreen,
the theme (both kept, dark by default, GM1-4; set only there, Q6), Dev Mode's switch (off by default and turned on there
when wanted, GM1-12; kept in `settings.json`, the same for every character, as the theme is, GM1-13) and the mod list
(each mod named from its `mod/info`, every mod checked at start, a broken one named and left out, GM1-10; an on/off
switch each, Q3; changes take effect at the next start, Q18); the battle settings join it in GM5. Buttons and windows
opening and closing sound softly (GM1-11, the eight sounds of Q13). No music plays in GM1 (Q15). There is nothing to play
yet: the sheet comes with GM2. The detail round: "Decisions for GM1", "GM1's detail round"; the design:
`Docs/Game/Foundation.md`.

**What the old game has.**
- The desktop shell (`desktop/`, Electron 44.5.0): `main.cjs` (94 lines: the `statfick://game/` protocol, the check that
  `index.html`, `styles.css`, `scripts/app.js`, `objects/artifacts.json`, `classes` and `enemies` exist, one window
  1440×950 with a minimum of 820×600 and a single instance, the menu, saving on close), `assets.cjs` (85),
  `preload.cjs` (6: `window.statFickDesktop.saveCharacter(json)` and `loadCharacter()`, native dialogs, a 10 MB limit).
- The save: `saveCharacter()` (`app.js` 1839–1850) writes the whole state as one JSON object to
  `localStorage["emberfall-character-stats"]` (its fields: "Cross-cutting", "The save and what goes in it"); the backup
  file `stat-fick-character.json` is `{ format: "emberfall-stat-block", version: 22, exportedAt, character }`
  (`backupPayload`, `app.js` 1857). Loading is migration (`normalizeCharacter`, `app.js` 1399–1564;
  `WorldRules.normalize`, `world-engine.js` 64–351), which the port does not carry ("What the port never does").
- Settings: `settings.js` (41 lines; `{ battlePace: "fast", combatAnimations: true, battleUi: "stage", battleSpeed:
  "normal" }` in `localStorage["stat-fick-game-settings"]`), the music volume in `stat-fick-sound-volume` (`music.js`).
  The theme and Dev Mode are saved with the character: `editingEnabled: true` and `darkMode: false` for a new character
  (`app.js` 1354–1355); recruits come with Dev Mode off.
- Dev Mode unlocks: editing the attributes, permanent bonuses, Armor and Evasion bonuses and the purse; the EXP form;
  "Restore to full"; adding spells and items from the catalogues (screens 6 and 8 in
  `Docs/Game/Survey/old-game-systems.md`, §3); the Combat test screen (16); levelling without EXP; choosing another
  race once one is chosen and the enemy-only races; the appearance step skipped; companions taught any spell; companion
  dev tools. (Corrected 2026-11-13, `Docs/Game/Foundation.md`: Force encounter isn't Dev Mode's, `map.js` 582–584.)
- The markup: `index.html` (1004 lines, 24 `.modal-layer` dialogs; the sheet's top bar with ✦, the name, the world
  clock, the autosave dot, the theme toggle, Save/Load/New Character and "Return to combat" in lines 65–86, the sheet
  page `main.shell` 64–300, the ⚙ Settings button outside it at the window's bottom right, 23–25);
  `styles.css` 4184 lines (245 `@keyframes`).

**What the engine provides.**
- `Core/Application.cs`: `ApplicationOptions` (`GameFolder`, `DevelopmentFolder`, `LogName`, `Splash`, `GamePacksOnly`),
  `Application.Data` (the virtual file system: the area packs in `packs/`, then `classes/`, then the player's `mods/`,
  then the development folder), `Application.Storage`, `Application.Audio`, `ReloadData()`, `ConfirmClose()`;
  `Core/Log.cs`, `LogFiles.cs`, `CrashWindow.cs`, `ProgramInfo.cs`; `UI/Splash.cs` and `UI/Credits.cs`, which "the
  port's start sequence and credits screen take over" (M12 Q11).
- `Storage/`: `SaveSlots.cs` (named slots, `saves/<name>.dat` and `.dat.bak`, the 48-byte `SVSV` header, written by
  `BackgroundWriter.cs`, a damaged slot kept aside and reported; `Docs/Assets.md` Q15–Q17, Q38–Q43), `Settings.cs`
  (`settings.json` with a version, unknown keys kept, `settings.broken.json`), `CharacterFile.cs`, `DocumentsFolder.cs`,
  `FolderListing.cs`, `FileBrowser.cs` (the model for the in-game picker, M11-9), `GameStorage.cs`
  (`OpenInFileManager`).
- `Records/` (`[Record]`, `[Field]`, `[Subtype]`, `RecordSerializer`, frozen past versions with `Upgrade()`, committed
  layout signatures and fixtures) and the marks the editor reads (`[Kind]`, `[Help]`, `[Unit]`, `[Limits]`,
  `[Choices]`, `[Colour]`, `[Bulk]`, `[References]`, `[Check]`; the game's loaders run the same checks, G4 and G5);
  `Packs/ModInfo.cs`.
- The UI (M4, M5): every property of the old stylesheet, styleable tooltips, select lists and validation bubbles
  (Decisions for M5), page zoom (`UiHost.PageZoom`, `SetZoom`), the event loop and Web Animations that let the port
  mirror the old JavaScript (`Docs/Scripting.md`), `visibilitychange` and `pagehide` (the game side is the port's).
- What GM1 replaces: `Samples/Statventure.Sandbox` (published as the game: `Tools/Packaging/Publish.cs` lines 157–158),
  the stand-in data library `Samples/Statventure.Game.Data` (one kind, `StandInItem.cs`, `stand-in.item`), and
  `GameLibrary.RepoProject` (`Tools/Editor/Game/GameLibrary.cs` line 40, "one constant the port changes").

**What is new.**
- The game's program and the real data library (its name, its being one file beside the executable and its version
  matching the editor's are fixed by M12-9, Q18 and `Docs/Packaging.md`, step 6; where the two projects sit in the repo
  is the design doc's to settle, and asked if it changes what ships; settled: `Game/Statventure.Game/` and
  `Game/Statventure.Game.Data/`, GM1-P1 in `Docs/Game/Foundation.md`).
- The save record (version 1 holds what GM1 needs, the character's name; GM2's part comes as version 2, and each later
  milestone adds its part as a new version, M9's rule); character files as the save's JSON form (Decisions for M9);
  `settings.json`'s keys (not a record: M9's `Settings`). One record kind in GM1, `save.game`.
- The screens the old game hasn't: the start screen (GM1-2), the slot list with the player's own names (Q15 of M9; the
  name kept in the save and the file named from it, Q1 of GM1's detail round), the damaged-save question ("use the backup,
  start new", Q17 of M9, with "Back"), the file picker (Q19 of M9), the in-game menu, About with the credits, the mod list,
  the confirm and prompt dialogs in place of the old `window.confirm` and `window.prompt`: built from the old game's panels,
  buttons and dialogs and shown as captures before their tests (GM1-8). The top bar changes too: the theme toggle and
  Save/Load/New Character leave it, a Menu button joins it (Q6, Q7).
- Dev Mode moved into the settings screen, the sheet's ✦ button disabled (GM1-3): it stays as the brand mark, always lit,
  no tooltip (Q11); off by default (GM1-12) and kept in `settings.json`, the same for every character (GM1-13), so the
  save doesn't hold it.
- The mod list and the check of every mod at start (GM1-10, which answers M11's G2): a broken mod is named and left
  out instead of stopping the game when its part is used.
- The port's own stylesheet in `ui.pak` ("What M9 leaves for the port"), started from the old game's current
  `styles.css`; the game-screen references recaptured once at GM1's start, the tests' stylesheet copy brought up to
  the old game's (GM1-1). Engine work comes first: today's `styles.css` doesn't compile in the engine (`@property`,
  `-webkit-text-fill-color`; `background-clip: text` ignored), and the capture script needs changes for today's old game
  (`Shop.open` needs a settlement). The old game was frozen for the recapture from 2026-11-13 (the user) until the
  manager's ok of 2026-11-15 (the recapture on `main` since 2026-11-14).
- The symbols the fonts lack (⚙ ✦ ⚔ ♟ …; the tests emulate Chromium with "a table of the fonts Chromium picked for the
  game's 20 symbols", `Docs/Engine-Plan.md`, Progress, M4) become vector icons drawn by the engine in the game's ink
  (GM1-7). None exists yet: ♜ ♡ ◈ ▣ ◌ ◫ ◆ were decided as icons on 2026-10-16 (`Docs/Notes.md`, "User decisions") but never
  built. 28 icons: the 29 characters neither Lato nor STIX has and ◌, less ☾ and ＋, whose only uses left the top bar
  (Q6); ↓ is in Lato. (Corrected 2026-11-13, `Docs/Game/Foundation.md`.)
- The randomness service every rule draws from, fresh draws on every load as the old game's (GM1-5; "Cross-cutting",
  "Randomness and seeding").
- The interface sounds (GM1-11) and the game-event sounds of GM1's own screens (GM1-6), as effect patches approved by
  ear. Everything stays in English (GM1-9).

**The art.** No 3D. The new screens in the Gothic ink theme, the symbols as vector icons, the theme's two modes
(GM1-4). No Blender script family starts here. Its sounds: the interface's (GM1-11).

**How it is checked.** The save and settings records by round trips, damaged files and committed old-version fixtures,
as M9's are. The new screens, and the settings screen and the top bar, which both change (Q6, Q11; corrected 2026-11-13:
they are no longer compared with `game-settings` and `game-sheet`), through the user's approval of captures, then
Chromium renders of the port's markup. The program end to end (`Tools/Scripts/end-to-end.sh`, which relies on the
stand-in's `--capture`, `--about`, `--crash`, `--crash-thread`, its `[Data] mod …` log lines and its "parchment" page: the
game offers the same or the check changes with it; `Docs/Packaging.md`, "How it works", step 8). Nothing here can be
checked against the old game's behaviour: its save and dialogs are browser- and Electron-specific; its texts, keys and
dialog behaviour are ported from its code.

**Depends on / needed by.** Depends on M9–M12. Needed by every later milestone: each adds its kinds to the data library
and its part to the save.

**Weight: M.** About 1,100 old lines (the shell 185, `settings.js` 41, the save, backup and apply code of `app.js` about
900); six new screens (the mod list among them); no art. Its risk is the save's shape, which every later milestone
extends.

**Decisions for GM1 (the user, 2026-11-12, the question tool, asked by the manager before the milestone; GP-6):**
every answer was the recommended option except Dev Mode (GM1-3, the user's own answer), the mod list (GM1-10) and the
interface sounds (GM1-11). GM1-12 and GM1-13, which GM1-3's answer left open, were asked after the eleven the same day
and answered as recommended.
- GM1-1 **The game-screen references:** captured again once at GM1's start, all 11 states at 1 and 1.65 from today's
  old game, the tests' stylesheet copy brought up to it. (Not screen by screen as each milestone reaches its screen.)
- GM1-2 **After the splash:** a start screen in the game's look with Continue (the last character), New character, Load
  (the slots) and Settings, then the sheet. (Not straight onto the last character's sheet with the slots behind its
  Load button; not a title screen with a 3D scene.)
- GM1-3 **Dev Mode, the user's own answer, none of the options:** "Toggleable from the settings, old button disabled".
  Dev Mode is switched on and off in the settings screen; the old ✦ button beside the game's name on the sheet is
  disabled. Whether the disabled button stays (present but inert) or goes is left to the step that builds the top bar,
  and asked if it would show the player something different. Its default for a new character and where its state is
  kept were not stated; asked afterwards as GM1-12 and GM1-13. (Not the ✦ switch kept and off for a new character, the
  recommendation; not kept and on, as the old game; not development builds only; not moved into the editor.)
- GM1-4 **The theme:** a game setting in `settings.json`, both themes kept, dark by default. (Not per character and
  light by default, as the old game; not dark only.)
- GM1-5 **Randomness and reloading:** as the old game, every load draws fresh randomness; the random state is not saved.
  (Not the random state saved, so loading a save repeats the same outcomes.)
- GM1-6 **Sound effects:** each milestone makes its own aspect's sounds, their list asked with its other questions and
  approved by ear. The sound questions of the later milestones are therefore asked with them. (Not one list for the
  whole game decided now; not one sound milestone before the release.)
- GM1-7 **Symbols outside Lato and STIX:** vector icons drawn by the engine in the game's ink, as ♜ ♡ ◈ ▣ ◌ ◫ ◆ are.
  (Not a symbol font shipped in `ui.pak`; not the system's fonts.)
- GM1-8 **Screens the old game doesn't have:** built from the old game's panels, buttons and dialogs in its Gothic ink
  theme, each shown to the user as captures before its tests. (Not described or sketched with the user first.)
- GM1-9 **Languages:** English only, the text in the screens and the data as the old game. (Not a string table.)
- GM1-10 **Mods, not the recommendation:** a mod list in the settings, each mod named from its `mod/info`; every mod
  checked at start, a broken one named and left out. This answers G2, kept from M11 for the port ("to ask where mods and
  the game's mod list are asked"; `Docs/Editor.md`, "The game's questions"). (Not as today, no list and an error naming
  the mod and the part only when that part is used, the recommendation then and now; not as today plus a warning in the
  log at start.)
- GM1-11 **Interface sounds, not the recommendation:** soft sounds for buttons and for windows opening and closing,
  besides the game-event sounds. (Not game events only, the recommendation.)
- GM1-12 **Dev Mode's default** (the user, 2026-11-12, the question tool, asked by the manager after the eleven; GM1-3
  hadn't stated it): off by default for a new character; it is turned on in the settings when wanted. (Not on by
  default, as the old game for a new character.)
- GM1-13 **Where Dev Mode's state is kept** (the user, 2026-11-12, asked with GM1-12; "toggleable from the settings"
  hadn't said): in `settings.json`, the same for every character, switched in the settings screen like the theme
  (GM1-4). (Not with each character, as the old game did, the settings screen showing the current character's.)

**GM1's detail round (the user, 2026-11-13, the question tool, asked by the manager in six rounds of four after the
design doc's first version; in full with each question's facts and options in `Docs/Game/Foundation.md`, "The detail
round" and "The questions as asked"; Q24, raised by the answers, asked after the six rounds the same day; Q25 and Q26,
raised by step 5, the same day; Q27 and Q28, raised by step 6, on 2026-11-14; Q29–Q31, raised by step 8, the same
day; Q32 and Q33, raised by step 9, the same day; Q34, raised by step 9 too, the same day):** every answer the recommended option except Q6, Q11, Q15, Q16 (and Q16b), Q18, Q22, Q23 and Q25. Nothing of GM1
is open.
- Q1 A character's name: any name up to 80 characters, kept in the save, the slot's file named from it.
- Q2 The name asked before the sheet, "Character <n>" filled in.
- Q3 The mod list: an on/off switch per mod, kept in `settings.json`; the order the files' name order.
- Q4 A broken mod: what the editor refuses, checked at start alone over the game's packs, the whole mod left out; the
  start time measured, the user asked again if noticeable.
- Q5 In a character in GM1: the top bar over an empty parchment page, the ⚙ button.
- **Q6, not the recommendation: "Name and status only".** The theme toggle and Save, Load and New Character leave the top
  bar (the theme in Settings, Save and Load Character in the menu, New character on the start screen); the top bar holds
  "Return to combat", the ✦, "Stat Fick", the clock, the autosave status and the Menu button, a changed screen. (Not all
  kept and working; not the theme toggle alone dropped.)
- Q7 The menu: a Menu button at the top bar's right end, and Escape when no window is open.
- Q8 The menu adds Settings and "Start screen".
- Q9 Load Character makes a new slot.
- Q10 A line on the start screen names the mods left out.
- **Q11, not the recommendation: "Inert, always lit".** The ✦ is the brand mark only: always lit, not clickable, no
  tooltip, nothing to do with Dev Mode. (Not inert and showing Dev Mode; not removed.)
- Q12 The icons in the text's colour, inked shapes, approved as a sheet of captures.
- Q13 The eight interface sounds. Q14 Paper and ink.
- **Q15, not the recommendation: "No music until GM4".** Nothing plays in GM1; the music volume stays a setting, applied
  from GM4. (Not `alder-vale` throughout; not a silent start screen with `alder-vale` in a character.)
- **Q16, not the recommendation: "Add Quit and About".** The start screen: Continue, New character, Load, Settings, Quit,
  About. **Q16b (the manager's follow-up), not the recommendation:** Continue shown greyed while there is nothing to
  continue, never left out. (Not the four plus Quit with Continue left out; not the four with Continue greyed.)
- Q17 The slot list: Open and Delete.
- **Q18, not the recommendation: "No Reload".** Data and mods read at start only, no Reload item or Ctrl+R; a mod
  change takes effect at the next start, which the mod list says. (Not Reload with Dev Mode on; not Reload for everyone.)
- Q19 The window as the player left it. Q20 About as a parchment dialog with the engine's credits text. Q21 The
  damaged-save question: backup, new, or back.
- **Q22, not the recommendation: "Effects lower".** Effects 60 %, master and music 100 % on a first start. (Not all at
  100 %.)
- **Q23, not the recommendation: the general message** for an old game's character file, as for any wrong file. (Not a
  message of its own.)
- Also the user (2026-11-13, in the chat): **the old game was frozen** for the recapture, "Old game wont be touched
  until you give the ok, except if you need something"; the manager gives the ok once the recapture is on `main`. The
  user also said on 2026-11-13: "I dont plan to open the game until finished" (recorded on 2026-11-15, as said). **The
  ok** (the manager, 2026-11-15, with GM1's closing report): the recapture is on `main` since 2026-11-14 (`cde21a4`), so
  the old game was frozen from 2026-11-13 until the manager's ok of 2026-11-15. A later change to the old game makes the
  game-screen references stale again (they would be captured again as step 1b did), and later milestones check against
  the old game as it is then (`Docs/Game/Foundation.md`, "Decisions").
- Q24 (raised by Q6 and Q16), Load Character from the start screen: "Load Character…" in the slot list, loading a
  character file into a new slot; the menu's Load Character and Ctrl+O stay as well. (Not a seventh start-screen button;
  not Escape and Ctrl+O only.)
- **Q25 (raised by step 5), not the recommendation: "The file's name".** "Start new" on a slot whose save and backup both
  can't be read calls the new character by the slot's file name ("ser-alrik"), with no prompt; when the backup reads, its
  name is kept. (Not the name prompt with the file's name filled in, the recommendation; not the next free "Character
  <n>".)
- Q26 (raised by step 5), the editor's New entry and the save: not offered; `save.game` is marked as not a pack kind
  (`[NotAPackKind]`). (Not offered like any kind.)
- Q27 (2026-11-14, raised by step 6's measurement), the mod check's start time: keep the full check (+73 ms with one
  small mod, +232 ms with five, +111 ms with one of 2,056 entries, before the window opens). (Not a lighter check of the
  files and kinds only.) **Asked again** (2026-11-14, after steps 6b and 6c: +259 ms, +303 ms, +296 ms; +501, +1,669 and
  +527 ms before the two jobs): **"Accept it"**, the recommended option, the check as it is. (Not a cache of the game's
  side in the player's folder; not the lighter check.) Left for later: ready-to-run publishing at GM18, the game sharing
  the check's reading of its stylesheet.
- Q28 (2026-11-14, raised by step 6), the editor's Import and a character file: Import refuses a record of a kind marked
  as not a pack kind (the save), so nothing in the editor makes a save entry; the mod check unchanged. (Not Import left
  as it was.)
- Q29 (2026-11-14, raised by step 8's captures), the confirm dialog's focus: the action button, so Enter confirms and
  Escape cancels, as the old native box. (Not Cancel focused.)
- Q30 (2026-11-14, raised by step 8), Zoom In's key: both Electron's Ctrl+Plus (Ctrl+Shift+=) and plain Ctrl+=. (Not
  Ctrl+Plus only, as the old game.)
- Q31 (2026-11-14, raised by step 8's screen fixtures), the tooltip's grayscale text: fixed now as an engine task of its
  own, the tooltip's comparison held until it lands. (Not held and fixed later with the other three LCD findings.) The
  task found the engine right the same day: in a main frame, as the game's page is, Chromium draws that text grayscale
  too; only the harness's srcdoc iframe drew it in LCD. So the game's screens are captured as the main frame (the
  manager) and no hold remained.
- Q32 (2026-11-14, raised by step 9's captures), the room for GM2's Field tools rail: not kept in GM1; the page's frame
  centred, as the start screen and the windows are; GM2 brings the rail and its room together. (Not kept at the old
  place.)
- Q33 (2026-11-14, raised by step 9's captures), the top bar's Menu button: "☰ Menu" (the ☰ icon before the word). (Not
  the word alone.)
- Q34 (2026-11-14, raised by step 9's start screen), the layout a hair off Chromium's at 1.65 (the start dialog at
  263.9969 device px against 264.0, the buttons' borders a device column away): "Fix it now", as an engine task of its
  own, GM1 ticked only after it lands. (Not held and fixed later.) The task (`gm1-layout-scale`) ported Blink's layout
  units and lifted the holds of steps 9 and 10 (`Docs/Game/Foundation.md`, "How it works", "The engine task of Q34").

## GM2 The hero: the character sheet, races and looks

**What the player gets.** The character sheet, the game's hub: the eight attributes (Strength, Vitality, Mind,
Dexterity, Intelligence, Wisdom, Speed, Luck; 10 each at the start) raised with 5 free points a level and +1 to each a
level; the level-up button once EXP reaches the target; HP, Mana, Armor and Evasion with their formulas shown; the purse
(silver, gold, platinum: 100 silver a gold, 10,000 silver a platinum; 5 gold for a new hero); the five equipment slots
(filled from GM3); the respec of free points; the whole Field tools rail, each tool disabled until its milestone, and
its drawer under 840 px (Q34); the hero's name as the page's heading (Q30); **a live 3D figure of the hero wearing the
equipped gear** (GM2-2): a paper doll, the figure in a framed portrait panel with a dark backdrop in the middle of the
equipment section, idling in a fixed three-quarter view, the hands' slots at its sides, armour and artifacts below (Q29,
Q31, Q32). A new hero, after its name (GM1), picks one of nine races in a carousel, one race at a time with a large
figure and its emblem (Human, Elf, Dark Elf, Dwarf, Hobbit, Lizardman, Half-Beast, Goliath, Merfolk; **the nine seals as
3D emblems on nine new motifs**, GM2-5, Q28, Q35–Q37), then **builds its look in a character maker** (GM2-1): sex, one of
three builds, one of about six faces, hair, beard, crest, the Half-Beast's ears and tail, optional marks, head pieces, the
one outfit's colours, swatches of the race (Q13–Q24, Q40), starting from the race's eight old looks as presets in a list
or a random roll of everything (GM2-6, Q21); the sheet opens only with a race and a look, and the look is chosen only when
the hero is made (GM2-7, Q26). Every figure heroic in proportion with stylised faces and mitten hands (Q1, Q2), in **the
game's new look** (colours, light, line widths and hatching chosen anew from a mood board and three candidates, GM2-3,
GM2-8, Q4–Q7, Q12). The design: `Docs/Game/Hero.md`.

**What the old game has.**
- `app.js` lines 1–427 (constants, DOM references; the 130 class paths go with GM8), 428–1326 (the derived values: the
  formulas at 428–447, the race effect accumulator, equipment defence; the class effects at 562–1057 go with GM8, the
  artifacts with GM3), 1327–2217 (the record, saving, applying, level-up, reset, the sheet's rendering), 2926–3221
  (`normalizeRaceDefinition`, `renderRaces`, `raceDisallowsItem`, the appearance step, `raceAccent`); `interface.js`
  (66, the drawer).
- Formulas: max HP ⌊(1.5 VIT + STR/2 + MND/2) × 1.25⌋; max Mana MND + INT/2 + WIS/2; Evasion (10 + 1.5 DEX + 0.5 LCK +
  0.5 WIS)/2; base Armor 5; EXP to level = an enemy of that level's EXP × `sameLevelVictories` (3–6 to Level 12, rising
  to 24 at 99; 1,265 same-level victories to Level 100); enemy EXP ⌈(level + 1) × 100 / share⌉; cap 100 (200 with
  Limitless, GM15). Numbers are JavaScript doubles with `Math.floor` at set points.
- `objects/races.json`: 28 races (9 playable, 19 enemy-only), each `{ id, name, playable, icon, statModifiers, passive
  }` with 22 effect types (`calculateRaceEffectsUncached`, `app.js` 1101); nine seals `objects/race-*.svg` (Half-Beast,
  Goliath and Merfolk placeholders).
- The looks: `sprite-catalog.js` `RACES` (lines 12–152: 9 races × 4 male and 4 female = 72) on the humanoid rig of
  `sprite-humanoid.js` (1,128 lines: proportions read as ratios of the old chibi rig, skins and 15 body materials, about
  76 part styles, ears including `beast` and `beast-round`, lower bodies, wing-arms, tails) and `sprite-kit.js` (299:
  the muted palette `tone`, ink shadows, hatching, 32 metal palettes `MATERIALS` at 139–172). (Counted again on
  2026-11-15, `Docs/Game/Hero.md`, "What exists": 17 body materials, not 15; the rig draws 154 part styles and the 72
  looks use 55.)
- Screens 1 (the sheet), 2 (the drawer), 4 (the race picker and appearance step); captures `game-sheet` at 1 and 1.65.

**What the engine provides.** The UI for the screens; `Render3D` (`Palette` slots such as `skin`, `cloth`,
`metal.base`; `View3D` and `surface` views for the race picker's figures), `Animation` (`Skeleton`, clips shared by bone
names, `StateMachine`, `Gear`: `socket.<slot>` bones and skinned garments), `Scene` (`Actor`, `SceneView`); the clip set
per rig family (`Docs/Animation.md`, "Clip set"); the records.

**What is new.**
- The actor record (the old game's character record is "effectively the game's actor schema": the hero, companions and
  every enemy share it) and its calculations as an object instead of `app.js`'s 65 top-level variables and `withActor`'s
  swap (`combat.js` line 143): the design doc's main subject, with the effect interpreter's shape (the old one checks
  216 `type` values in `app.js` and 176 in `combat.js`).
- Task 11's three races are in the old game already (T1); their looks and seals are placeholders to remake (T5): 24
  looks (Half-Beasts that clearly show their beast, wolf, fox, bear or lynx, T14; Merfolk recognisably sea-folk on land,
  legs and fin ears, T3; Goliaths visibly giant-blooded, stone-grey skin and rune-like markings, T4) and three seals
  "that sit with the six older ones". Their racial classes come with GM8. Since GM2-1 and GM2-5 (2026-11-15) the 24 are
  remade as the maker's parts and presets of those races, and all nine seals as 3D emblems.
- The Goliath and Human at low levels (`../old-game/Docs/Notes.md`, "New Races": at Level 40 with the default allotted
  stats a human has 48 HP, a Goliath 40) is "a balance point for the port's race review": GM17's (GM2-4).
- New with the answers (2026-11-15): the character maker in place of the old appearance step, the race's eight old
  looks as its presets and a random button (GM2-1, GM2-6, GM2-7); the live figure on the sheet and the sheet's changed
  layout (GM2-2); the game's new look, colours, light, line widths and hatching all chosen anew on the first humanoid
  (GM2-3, GM2-8); the nine emblems (GM2-5). The look a hero has is stored as its choices (a parameter set) and built
  into a figure at run time.

**The art.** The game's new look first: candidates shown on the first humanoid, the chosen one then every model's
(GM2-3, GM2-8; since GP-11, 2026-12-02, GM2's models only: every model after GM2 is in the anime style of the look
study, `Docs/Game/Style.md`); the engine's earlier models (Ji'ruan's stage) follow it later.
The humanoid rig family: one skeleton
with the `socket.<slot>` bones, bodies for the nine playable races, both sexes and three builds (Q14, Q15), the maker's
parts on them (faces, hair, beards, brows, eyes, crests, tails, markings, clothes, small head
pieces; colours in palette slots), each race's eight old looks rebuilt as presets, and its clip set: about 28 clips
(`Docs/Animation.md`, "Clip set": idle and stunned; advance, return, flee; seven attacks, the one-handed and two-handed
swings, thrust, dagger stab, staff or wand strike, unarmed punch, off-hand swing; bow and crossbow; cast, skill, item,
drink, meditate; guard and evade, entered and held; hurt, critical hurt, stumble; death, victory). The nine race emblems
as 3D models, shown as pictures or live views (GM2-5). Per Decisions for M7 the first humanoid is approved "with gear and
its full clip set, shown as renders and a playing view" before the rest: GM2 makes a sample weapon and armour piece for
that approval. GP-8 (the user's word on the 3D models) sets the effort: several candidates and approval rounds,
turnarounds and close-ups, detail to the bar the detail round sets (`Docs/Game/Hero.md`, "Meeting GP-8"). Blender script
family: `humanoid` (rig, bodies, parts, presets as parameter sets, clips keyed by script, the emblems); the enemies'
parts (goat legs, tails, wings, elemental bodies) are added to it in GM9. Checked against Blender: every model's renders
(`ReferenceLimits.M6`), the clips against Blender's evaluation, the looks the engine builds at run time against the same
looks assembled in Blender, the playing view by the user's eye.

**How it is checked.** The formulas and EXP curves against the old game (`CombatRules` in Node for the EXP and level
curves it holds; the sheet's formulas through the test client); the race passives against the old game's race checks
(`new-races-browser.js`, 22 rules each shown able to fail) where they act on the sheet (their battle side in GM5). The
sheet, the race carousel and the maker are changed or new screens (GM2-1, GM2-2, GM2-5): shown to the user as captures
first, then tested against Chromium rendering the port's own markup, the 3D views masked and tested on their own (not
against `game-sheet` or a capture of the old picker; corrected 2026-11-15). Not checkable against the old game: the
figures, the maker's parts and the emblems (Blender and the user only).

**Depends on / needed by.** Depends on GM1. Needed by everything: combat evaluates every actor through these rules;
companions (GM11) and enemies (GM9) are actor records; the humanoid rig carries every humanoid enemy and boss.

**Weight: XL, grown by the answers** (2026-11-15). About 1,700 old lines for the sheet and races, 1,560 for the humanoid
and its kit; three new or changed screens (the sheet with its paper doll, the race carousel, the maker); the game's new
look from a mood board and three candidates; one rig family with about 28 clips; 54 bodies (9 races × 2 sexes × 3 builds,
Q15), about 108 faces (Q40), about 16–24 hair styles per sex fitted to eight races' skulls (about 40 designs, about 320
fitted), about 12 beards, the crests, the Half-Beast's ears and tails, marks and head pieces at about twice the old
counts (Q19), 18 outfits fitted to 54 bodies (Q18), 72 presets, 9 emblems on nine new motifs, a sword, a shield and a
chain shirt (Q9); about 35 approval stops, each repeated as the user asks (Q6, GP-8). The art is most of the weight and
the manager's own; the rules side runs beside it (`Docs/Game/Hero.md`, "What GM2 makes" and "Steps").

**Decisions for GM2 (the user, 2026-11-15, the question tool, asked by the manager on the user's go for GM2; GP-6):**
the five questions this section held (GM2-1–GM2-5), then three follow-ups their answers raised (GM2-6–GM2-8), asked at
once the same day. Two answers are the recommended option (GM2-4, GM2-7); six are not (GM2-1, GM2-2, GM2-3, GM2-5,
GM2-6, GM2-8). The design doc is `Docs/Game/Hero.md`; its detail round (Q1–Q42) is recorded there ("The questions as asked")
and below ("GM2's detail round").
- GM2-1 **The 72 looks in 3D, not the recommendation: (c) a character maker.** The player builds a look from parts
  (hair, face, skin, build) instead of picking one of eight. (Not (a) each old look remade as its 3D counterpart, its
  hair, beard, skin, ears and build as the catalogue gives them, more detailed, the first humanoid approved and then
  each race's eight, the recommendation: faithful, the catalogue already defines them; not (b) new looks designed per
  race, eight each, proposed as renders.)
- GM2-2 **The hero on the sheet, not the recommendation: (b) a live 3D figure on the sheet**, beside the equipment
  slots, wearing the equipped gear; the sheet's layout changes to make room and is shown as captures first. (Not (a) as
  the old game, no figure on the sheet, the race seal by the name and the figure in the race picker and in battle, the
  recommendation: faithful.)
- GM2-3 **The game's palettes, light, line widths and hatching, not the recommendation: (b) a new palette**, proposed
  together with the first humanoid. (Not (a) the engine's approved look, Decisions for M6 and Ji'ruan's stage of M10,
  with the palettes taken from the old game's, `sprite-kit.js` `MATERIALS`, `forge-art.js` `PALETTES` and the skins per
  species, shown on the first humanoid for approval, the recommendation.) GM2-8 says what the new look opens.
- GM2-4 **The Goliath and the Human at low levels:** (a) kept as the old game, reviewed in GM17's balance pass (the
  recommendation: one balance pass with the reworked classes in). (Not (b) reviewed now, before the looks.)
- GM2-5 **The race seals, not the recommendation: (b) all nine seals remade as renders of 3D emblems**, the six older
  ones too, shown for approval. (Not (a) the three new seals as SVG in the style of the six older ones, shown as
  captures, the recommendation.)
- GM2-6 **The old game's 72 looks in the maker** (a follow-up of GM2-1), **not the recommendation: (c) presets and a
  random button**: each race's eight old looks as starting points the player can then change, plus a button that rolls
  a random look from the race's parts. (Not (a) kept as presets, the recommendation; not (b) no presets.)
- GM2-7 **When the look can be changed** (a follow-up of GM2-1): (a) only when the hero is made, the recommendation.
  (Not (b) any time from the sheet; not (c) later in towns for a price.)
- GM2-8 **What the new look changes** (a follow-up of GM2-3), **not the recommendation: (c) everything**: colours,
  light, line widths and hatching are all open again; candidates are shown on the first humanoid; the engine's earlier
  models (Ji'ruan's stage) follow the new look later. (Not (a) colours only, the recommendation; not (b) colours and
  light.)
- Said by the user right after the eight (2026-11-15), recorded as GP-8 ("Decisions for the plan") since it holds for
  every milestone with 3D art: "I want you to note that i want to assign a lot of effort into the 3D Models. I really
  want them to look very good".

**GM2's detail round (the user, 2026-11-15, the question tool, asked by the manager in ten rounds of four after the
design doc's first version, the options as `Docs/Game/Hero.md` prepared them, then Q40, the manager's follow-up, then Q41 and Q42, which the answers opened, and Q43 and Q44, which step 1 raised, and Q45, asked for step 6, and Q46–Q50, step 7's, Q51–Q53, asked on step 8, and Q54 and Q55, asked for step 4a, and Q58 and Q60, asked with the ink task; in full
with each question's facts and options in `Docs/Game/Hero.md`, "The questions as asked" and "Questions from the steps"):** every answer the recommended
option (a) except Q1, Q2, Q9, Q18, Q19, Q21, Q22, Q23, Q28, Q31, Q32 and Q37. The manager's decisions on the proposals
(GM2-P1–GM2-P16, all as proposed, with notes on P7, P10 and P16; GM2-P17 on step 12's sounds, GM2-P18 on step 6's
models, GM2-P19 and GM2-P20 on step 4a's figures, 2026-11-16) are in `Docs/Game/Hero.md`, "Decisions". Nothing of GM2's
design is open.
- **Q1, not the recommendation: "Heroic, realistic":** about 7.5 heads, smaller heads, longer limbs; the races differ by
  the same ratios. (Not the old six-head proportions, the recommendation; not big heads, four to five.)
- **Q2, not the recommendation: "Stylised":** simple eye shapes, no face bones, mitten hands (a thumb and one block).
  (Not modelled faces with face bones and fingers, the recommendation; not modelled faces with mitten hands.)
- Q3 Sculpted masses: hair as modelled locks; clothes with modelled folds, seams, hems, belts, buckles. (Not hair cards;
  not smooth and simple.)
- Q4 A mood board first: about six small renders on a rough figure, one or two picked, then full candidates. (Not the
  user's references first; not three candidates straight away.)
- Q5 A full sheet per model (turnaround, close-ups, beside the old sprite, clips as strips and videos, the playing
  view). Q6 Three candidates for the look and the first humanoid, two for later families, as many rounds as wanted.
- Q7 Today's renderer rules, any numbers; a new rule only when the user asks for one. (Not new rules from the start; not
  the light alone reopened.) Q8 A human man and woman together, first.
- **Q9, not the recommendation: "A sword and shield with a chain shirt"** as the first humanoid's sample gear. (Not a
  sword and light armour, the recommendation; not a staff and a robe.)
- Q10 The clips in four batches. Q11 The earlier models take the new look when used (Ji'ruan's stage at GM14). (Not right
  after GM2; not within GM2.) Q12 The look in the game's data, a record a mod can restyle. (Not constants.)
- Q13 The race fixes its body and defining traits; the player chooses the rest. Q14 Male and female, each its own body
  per race. Q15 A few modelled builds per race and sex (slender, average, strong). (Not sliders; not one body.) Q16 A list
  of modelled faces (asked with the note that Q2 left face bones out, so sliders would have brought them back).
- Q17 Swatches per race. **Q18, not the recommendation: "One plain outfit per race and sex, colours only".** (Not a few
  garments as choices, the recommendation; not none.) **Q19, not the recommendation: "A large set, about twice (a)".**
  (Not every old part plus a few new, the recommendation; not only the old parts.) Q20 Each option named; the presets keep
  the old labels.
- **Q21, not the recommendation: "Presets as a list; random rolls everything; no locks".** (Not a row of presets with a
  lock per category, the recommendation.) **Q22, not the recommendation: the Half-Beast's ears, tail and fur chosen
  freely, no beast choice.** (Not the beast as the first choice, the recommendation.) **Q23, not the recommendation: the
  Merfolk's and the Goliath's marks optional, "none" among the patterns.** (Not always present, the recommendation.) Q24
  Small head pieces as choices, hidden under a helmet.
- Q25 Name, race, maker, sheet. Q26 The sheet opens only with a race and a look. Q27 Dev Mode's old powers. **Q28, not
  the recommendation: "A carousel": one race at a time with a large figure.** (Not the old dialog with the emblems and a
  figure, the recommendation; not the old dialog with the emblems only.)
- Q29 A paper doll (asked with a small layout sketch: the figure in the middle of the equipment section, the two hands'
  slots at its sides, armour and the two artifacts below it). Q30 The name as the heading, race and level under it.
  **Q31, not the recommendation: the figure idles in a fixed three-quarter view, nothing else.** (Not idling, turned by
  the mouse, with a victory on level up, the recommendation; not a still pose.) **Q32, not the recommendation: "A framed
  portrait panel with a dark backdrop".** (Not a stone plinth taking its shadow, the recommendation; not floating.)
- Q33 The figure in its own clothes before GM3; the slots inert. Q34 The whole rail, each tool disabled until its
  milestone. Q35 A medallion in relief. Q36 Pictures where small; a live, slowly turning emblem only for the race being
  chosen.
- **Q37, not the recommendation: "Nine new motifs", each proposed as a sketch first.** (Not the six older motifs kept with
  three new, the recommendation; not the placeholders refined.) Q38 A small new set of sounds, approved by ear. Q39 Parts
  and presets are data a mod can add to.
- Q40 (the manager's follow-up, as Q16's "about six faces" met Q19's "about twice"): about six faces per race and sex, 108
  in all, the large set doubling the other parts (hair about 16–24 styles per sex, about 12 beards, more crests, tails,
  marks and head pieces). (Not about twelve, 216; not about nine, 162.)
- Q41 (opened by Q28 and Q31, asked the same day): the carousel's and the maker's figures as the sheet's, each idling in
  a fixed three-quarter view. (Not the maker's turnable by the mouse; not both turning slowly.)
- Q42 (opened by Q23 with T3 and T4, asked the same day): the Goliath's and the Merfolk's presets wear marks, a rune
  pattern on each Goliath preset and a scale pattern on each Merfolk preset; any hero can still choose "none". (Not the
  presets without marks.)
- Q43 (raised by step 1, the `race` kind's fields; asked by the manager the same day, 2026-11-15): the races' order as an
  `order` number on each race, the old game's order written as 10, 20, … 280, the same number by id, so a mod's race can
  sit anywhere among them and the order is data. (Not a separate list entry naming the ids; not the order in the game's
  code.)
- Q44 (raised by step 1, asked the same day): the race's emblem as `emblem`, a name ("human", "dark-elf" …; none: no
  emblem, the ✦), step 10 placing its pictures and model by that name. (Not no field until step 10; not a path to a
  picture in `ui.pak`.)
- Q45 (left open by step 2, asked by the manager for step 6 on 2026-11-16): a save or a character file whose numbers are
  out of range opens with them corrected silently, as the old game's `normalizeCharacter` (the level into 1 to the cap,
  points, coins and HP to 0 or more), with no message and without refusing the file; the look stays as designed (its
  checks refuse what the maker couldn't make, G4). (Not "correct and say so"; not "refuse the file".)
- Q46–Q49 (the user's verdict on GM2 step 7's sheet captures, asked by the manager on 2026-11-16, each the recommended
  option): the sheet approved as captured (Q46); under the hero's name its race and level, the old copy line dropped
  (Q47; not the old line, not both); the seal outside Dev Mode in full colour (Q48; not dimmed as the old game's); the
  paper doll as shown, three equal columns, the 480 px dark leather portrait panel in the middle on the Ember look's dark
  brown, the same in both themes (Q49; not a larger panel).
- Q50 (raised by step 7's comparisons, asked the same day): the race seal is left out of the sheet's picture comparisons,
  its box masked; its emblem compared on its own against Blender (step 10), its tilt the canvas's known slanted-box
  difference (`box-slant`). (Not those pictures at 12 levels / 1 %; not an engine port of Skia's tilted-box coverage.)
- Q51 and Q52 (asked by the manager on step 8's approval stop, 2026-11-16): the race carousel and the character maker
  approved as captured.
- Q53 (raised by step 8, asked the same day): a playable race with no looks in the data (no body: the shipped data until
  steps 4a and 9, or a mod's race) is shown in the carousel but not choosable, its button disabled with "No looks for the
  <race> yet"; Dev Mode's enemy-only races stay taken at once (Q27). (Not the old game's "taken at once without a look";
  not the maker opening with Begin disabled.)
- Q54 (asked by the manager for step 4a on 2026-11-16, on its cost study: about 152,000 triangles and 100 primitives a
  geared figure): **the lighter figures, "Yes, use the lighter ones"**, the same sculpted forms remade lighter (named to
  the user as differing on purpose: the hairline a clean arc, the collars and hems smooth); with the manager's GM2-P19
  (one primitive per material and ink flag) and GM2-P20 (a "full" level, shipped, and a "battle" level for GM5, from one
  sculpt): a geared figure about 58,000 triangles in 23 primitives.
- Q55 (asked by the manager for step 4a on 2026-11-16, with its measurement and pictures): **the limits for detailed
  figures, "Approve limits now, refine the lines after"** (not "approve the limits, leave the lines"; not "fix the
  lines first"): `ReferenceLimits.DetailedFigure` from that day's measurement plus about a twentieth, as S7-13's; an
  engine task then brings the game's ink nearer Blender's (a line hidden under another piece stays hidden) and the limits
  are measured again and tightened ("Engine items the port will meet").
- Q58 (asked by the manager on 2026-11-18 with GM2's ink task's measurement, Q55's "refine the lines after" done):
  **"Tighten as proposed (Recommended)"**: the detailed figures' extra lines 8 → 3.3 % and unlike ink 13.5 → 9.4 % (the
  worst measured 3.00 % and 8.51 %, from 7.68 % and 12.71 %), missed lines and the coverage difference back to M6's 2 %
  and 0.12 (measured 0.09 % and 0.103, from 2.50 % and 0.134); the shading's stray pixels as before. Replaced by Q60
  for the extra lines and the unlike ink.
- Q60 (asked by the manager on 2026-11-18 on the ink task's final rule, measured over the 14 scenes and step 5's six
  assembled looks on both drivers): **"Tighten as proposed"**, by the rule put to the user (a limit stays widened only
  where a scene measures past M6's, at the worst plus about a tenth): unlike ink 8.3 % (the worst 7.56 %), extra lines
  back to M6's 3 % (the worst 1.82 %), missed lines and the coverage difference M6's (0.09 % and 0.093), the shading's
  stray pixels as before.
- Q56, Q57 and Q59 came with the first humanoid's clips (asked by the manager with the question tool, 2026-11-16 to 18;
  recorded by step 4b; in full in `Docs/Game/Hero.md`, "Questions from the steps", with the user's manner for every clip
  and the clips' approvals). Q56 (2026-11-16): **a ready stance per weapon kind** ("A stance per weapon kind"); the six
  approved on 2026-11-17 ("Yes, all six"): one-handed, two-handed, staff or wand, unarmed, bow, crossbow. Q57
  (2026-11-16): **the sheet's, the maker's and the carousel's figure stands relaxed, at ease** ("Relaxed, at ease"); the
  stand approved on 2026-11-17 ("Yes, as shown"). The user's manner for every clip (2026-11-17, for every later clip of any
  rig): not stiff, not like a drill: ready to fight, the whole body moving, nothing held still. **Q59 (2026-11-18),
  changing Q10 (a): the clips on the smallest and largest bodies are checked "In step 9, on the real bodies"** (not now
  on rough blockouts), once the engine scales the hips' place by the legs' length (GM2-P22).
- Q61–Q65 came with step 9a's art, the shared sets and the human (asked by the manager with the question tool, 2026-11-18
  to 20; recorded by step 9a; in full in `Docs/Game/Hero.md`, "Questions from the steps", with the approvals). Q61
  (2026-11-18): **the shared sets' lists, each "Yes" as proposed**: men's hair 20, women's hair 20, beards 12, head pieces
  8, marks 6, each list with "None". Q62 (2026-11-19): **the woman's Side braid hangs before the right shoulder** ("Mirror
  it to the right"). Q63 (2026-11-20): **the human's swatches**, "Yes, all four lists" (skin 8, hair 10, eyes 8, lips 4),
  "Yes, all of them" (cloth 10, trim 5, trousers 6, leather 3, buckle 2), "Yes, both" (hair tie 6, marking 5). Q64
  (2026-11-20): **a tied style's tie has a colour chosen on its own** (not the hair's colour). Q65 (2026-11-20): **a mark is
  made for each face** ("A model per face"; a mod that adds a face supplies marks for it, or that face offers none).
- Q73 (2026-11-21, asked by the manager with the question tool on step 9a's report): **a colour row with a single swatch is
  hidden** ("Hide the row"): a colour row is shown only when its slot has two or more swatches (the human's brows and eye
  whites disappear from the maker; a race or a mod that gives them more swatches gets the row); the look still holds the
  swatch.
- Q75 (2026-11-21, asked by the manager with the question tool with the other races' art; recorded at GM2's close,
  2026-12-04): **the lizardman's front, "Paler plates, own colour"**: the throat, the chest and the belly a second colour
  of their own, chosen from a list: a colour row only lizardmen have (the slot `skin.belly`, its title "Belly", Q84;
  eight belly swatches in the race's data and a belly colour in each of its presets), shown to the user on the sheet
  `lizardman-belly.png` before the answer; built by step 9d (`Docs/Game/Hero.md`, "Questions from the steps").
- Q67–Q69 came with step 11's live views (asked by the manager with the question tool, 2026-11-20; in full in
  `Docs/Game/Hero.md`, "Questions from the steps"). **Q67: the carousel's live emblem rocks from side to side** ("Rock from
  side to side": about 35° to each side and back, the motif always readable, its back never seen; it changes Q36's
  "slowly turning"; the period, 8 s, the user's Q78 below). **Q68, not the
  recommendation: "Turned to the left"**: in the sheet, the carousel and the maker the figure's front is turned to the
  screen's left under the game's own sun, so its face is lit; Q31's and Q41's fixed three-quarter view is this facing
  (the hero shows its left side there, one-sided parts on the far side). (Not as planned, the front to the right with the
  face in shadow; not the sun mirrored for the portraits only.) **Q69: "An empty panel"** for Dev
  Mode's enemy-only races and an enemy-only hero until their real models exist, no stand-in shipped (replacing Q27's
  "shown as the engine's stand-in figure until GM9").
- Q78 and step 11's approval came with step 11's videos on the shipped data (asked by the manager with the question
  tool, 2026-11-22; in full in `Docs/Game/Hero.md`, "Questions from the steps"). **The live figures: "Yes, all three
  screens"** (the sheet, the carousel, the maker as in the videos). **Q78: the live emblem's sway, "8 seconds"** a whole
  sway, right, left and back (step 11's proposal; seen on the stand-in shapes; not 12 s, not 5 s). **Q79: the live
  emblem "Lit from the front"** (2026-11-22, on step 11's finding that step 10's emblems fell into the shade band turning
  right under the game's sun): its view's own light from the front and above, the face lit through the whole sway, the
  game's sun the figures' (built as 25° left and 30° up, measured: `Docs/Game/Hero.md`, "How it works", step 11). **The
  live emblem so: "Yes, it is right"** (2026-11-22, shown the video and a still at 0° and ±35°). **Q80: the live emblem
  seen by "The pictures' camera"** (2026-11-22: step 10's picture camera, about 5° up, so at rest it shows its relief as
  the picture beside it; the level camera had put the relief's horizontal faces exactly edge-on). **Q81: its limits
  "Accept for now, as before"** (2026-11-22: `ReferenceLimits.LiveEmblem`, the emblems' with missed lines 3.6 % and inside
  pixels one in 3,100, joining Q70's engine item; "Engine items the port will meet"). **Q89: the carousel's figures'
  limits "Own limit for carousel figures"** (2026-12-03, with Q83's true sizes: `ReferenceLimits.CarouselFigure`, the
  detailed figures' with the edges' mean 4.8, the hobbit drawn small; `Docs/Game/Hero.md`, "Questions from the steps").
- The other questions from the steps, not repeated here: Q66 and Q70–Q72 with step 10's emblems (2026-11-20 and 21),
  Q74 and Q76 with the other races' art (2026-11-21), Q77 (2026-11-22), and Q82–Q88 and Q90 (2026-12-02 to 04), each in
  full in `Docs/Game/Hero.md`, "Questions from the steps", and in Status below on its date.

## GM3 Arms and armour: the forge, artifacts and the inventory

**What the player gets.** The inventory window (tabs for weapons, armour, artifacts, consumables, ingredients, runes;
favourites; item details with stats, parts, runes and effects), equipping into the primary hand, the off-hand, the
armour slot and two artifact slots (two-handed weapons take both hands; race restrictions), rarity tags and colours
(common, uncommon, rare, epic, legendary, masterwork, exotic, the Exotic's moving wave). Every weapon and armour piece
is forged: a main part and two secondary parts by makers from materials at a level, which set power, scaling, hit, crit,
pierce, Mana cost and price; up to 3 rune slots on weapons by level (0 below 40, 3 from 85, then a 4 % chance of one
more and a further 15 % of a second, so a Level 1 weapon can have 2; Cherubim always 4) and up to 2 on armour (1 from
Level 40, 2 from 60, with the 4 % chance); staffs and wands with a stone or jewel, a handle and an inscription; named
masterworks with fixed main makers and Mythilium; Exotics, the three weapons in Exium and the two armour pieces in
Mythilium (worn above Level 100 from GM15); a matching bonus when every part is one maker's; the 85 artifacts with their
effects, the masterwork artifacts fixed at the level they were found (Levels 1–200); the 5 key items. Every item a 3D
model; weapons and shields in the figure's hands; armour shown as its own picture and worn on the figure once the bodies
are reworked after the port (GM3's Q1, 2026-12-04; `Docs/Game/Arms.md`).

**What the old game has.**
- `forge-engine.js` (1,884 lines, pure, `ForgeRules`): 8 weapon makers (Roundtable, Dwarven, Elven, Boreal Bolt, Abyss,
  Hellmade, Hearthforge, Outlaw; `MAKERS` 19–36, which holds 11 entries: 45–52 add the Institute of Magic, the Church of
  Talos and Vampiric, makers of casters and armour only), 39 weapon materials (9 common, 7 uncommon, 8 rare, 7 epic, 6
  legendary, Mythilium, Exium; `MATERIAL_ROWS` 76–118), 12 caster handles, 12 stones in 3 tiers and 12 inks (124–164),
  23 weapon types (21, staff, wand; `WEAPONS` 196–221), 24 runes (228–253), 12 armour types (3 heavy, 3 light, 3
  clothing, 3 shields; `ARMORS` 800–813), 11 armour makers (adding the Institute of Magic, the Church of Talos and
  Vampiric), 48 armour materials (841–890), `MASTERWORKS` 37 entries (32 masterworks, 22 weapons and 10 armour pieces,
  and 5 Exotics; 1101–1383), 4 natural weapons (Beast Claws, Sunhorn Antlers, Vulcanic Ram Horns, Stardragon Claws;
  1524–1529), tier odds by level, `MAX_LEVEL` 200, prices, names, every id format, `armCharacter` (an enemy's gear,
  used by GM5 and GM9); the reforge rules (1787–1873) go with GM6, `LEGACY_ITEMS` (1575–1645, with `RETIRED_ITEMS` and
  `migrateLegacyItems` to 1720) is not ported.
- `forge-art.js` (1,046): every part per maker style and material palette (`PALETTES` 50: 39 at 17–57 and 11 cloths and
  leathers at 573–585, for the 50 distinct materials), maker logos (`LOGOS` 11), `MASTERWORK_LAYOUT`, armour portraits, rune glyphs (`RUNE_GLYPHS` 24), artifact looks (`ARTIFACT_STYLE`
  per rarity; `ARTIFACT_SHAPES` draws 49 objects, while the 85 records name 50 shapes and 76 glyphs in their `look`;
  `MASTERWORK_ARTIFACTS` 5); `sprite-equipment.js` (492: weapons in 17 sprite shapes, masterwork weapon and shield
  designs, `armorLayers` for the rig).
- `app.js` 3222–4737: parsing, masterwork artifact levels (`masterworkArtifactAt`, a straight line through Levels 1 and
  80), item power, hit and crit chance, labels (`artifactEffectLabel` for 110 kinds, 96 of them in GM3's data, 89 new
  to the port; with the 14 more it names that no data uses, 103 new subtypes, 126 in all: GM3-P55), equip rules, the inventory and catalogue windows, item details, `getItem(id)` (catalogue ids, forged ids,
  masterwork templates, levelled artifacts, runes, ingredients); and outside those lines 252–311, 451–560, 662–690, 1192,
  1213–1325, 1439–1457, 3019–3036 and 5726–5855, the key items in `combat.js` 6349–6368 (`Docs/Game/Arms.md`, "What
  exists").
- `objects/artifacts.json`: 85 (32 uncommon, 24 rare, 16 epic, 8 legendary, 5 masterwork: Second Wind, Wraithguard,
  Arrowtip Rain, Titanfall, Treasure Seeker; all `placeholderArt: true`); `objects/key-items.json`: 5 (Gem of False
  Dreams, Vial of Dragonblood, Blood Crystal, Shadow Crystal, Phylactery Core).
- Screens 7 (inventory), 8 (item catalogue, Dev); capture `game-inventory`. Checks: `masterwork-elementals-browser.js`
  (22 mutations), `artifact-rework-browser.js` (12 entries, 85 mutations), `new-masterworks-browser.js` (10 entries,
  103 mutations), the forge parts of `limitless-browser.js`, and `masterwork-rarity-browser.js` (32 lines; not named
  here until GM3's design).

**What the engine provides.** `Animation/Gear.cs` (`ActorItem` on `socket.<slot>` bones; `ActorGarment` skinned to the
wearer, garments "made per body type", Decisions for M7, "Gear in detail"), `Render3D/Palette.cs` (one sword model in
every metal, one robe in every cloth; one palette a figure today, so each item gets its own, GM3-P11), glow from emission
(runes, Exotic parts), `surface` views for item pictures (stills from one renderer, a live view in the details,
GM3-P19), the UI's long lists (with the painter's limit, "Engine items the port will meet", which GM3 removes, Q12).

**What is new.** The placeholder art of tasks 1, 3, 4, 5 and 7 remade as proper art (`Docs/Port-Tasks/README.md`,
"Placeholder art the port remakes fully"): task 1's six masterworks (the Plasma Blade's red laser beam from its gem,
Tidepiercer a trident-shaped lance with a crossguard; First Comet, Peace and Balance, Kugelblitz and Avalanche without a
design hint yet); task 3's Doctor's Orders (the forged robe in white); task 4's every artifact ("artifacts of a rarity
similar with a few details off, masterworks each completely their own") and the four masterwork artifacts (Second Wind a
glass lung with wind, Wraithguard a pale gauntlet trailing mist, Arrowtip Rain a quiver with falling arrowheads,
Titanfall a cracked stone fist); task 5's Treasure Seeker (a gilded compass over coins), Moneyshot, Lament, Noble Hero
and the Hexbane Coat ("each masterwork its own"); task 7's five Exotics ("each Exotic its own, Winged Hussar's wings its
defining feature"). The Exotic colour and wave are real and kept. Task 14's three masterworks, Exotic and smithing
materials come with GM16. The Transformer's two looks (GM3-4).

**The art.** Weapon parts for 23 types in 8 makers' styles (main, guard, third part), caster parts (12 stones in 3
tiers, 12 handles, 12 inscriptions), armour for 12 types in 11 makers' styles with the makers' helmets, fitted to the
six fit bodies (GM3-3 read by GM3's Q1: the 54 bodies with their rework), shields; materials as tones of their own (50
materials: 39 weapon and 48 armour, sharing 37 ids; each item its own palette, GM3-P11, GM3-P14); 37 unique masterwork
and Exotic designs; 4 natural weapons and the Half-Beast's claws; 24 rune glyphs glowing on the parts (Q4); 85 artifacts
(80 from the shapes in four rarity styles, 5 masterwork designs); 5 key items; the maker logos kept as the old 11 SVG
marks (Q14). The item pictures in the UI (GM3-2). Blender script families: `weapon-parts`, `caster-parts`, `garments`,
`shields`, `masterworks` (one script per design), `artifacts`, `key-items`. The Blender reference checks each part and
design rendered alone and worn, armour by the fit bodies, weapons and shields by GM2's figures and the fit bodies
(`ReferenceLimits.M6`), and gear on sockets against Blender's evaluation (`Docs/Animation.md`, "Rendered gear").
**A requirement from GM2's clips (the manager, 2026-11-18; `Docs/Game/Hero.md`, "Decisions"):** a real bow's string runs
from the limbs' tips to the drawing hand's socket while the hand holds it (in the bow's stance `hold-bow` and in `bow` up
to the marker `shoot`), straight between the tips otherwise, and an arrow lies on it until `shoot` (the user: "The bow
string does not move"). The weapons the GM2 clips were shown with as stand-ins (a dagger, a staff, a greatsword, a bow, a
crossbow, a flask in the left hand, a dagger as an off-hand weapon) are GM3's to make.
**Since GP-11 (the user, 2026-12-02; "Decisions for the plan"):** GM3's models are made in the anime style of the look
study (`Docs/Game/Style.md`), not in GM2's. GM3 begins with the swinging bones' engine part (spring bones swinging hair,
cloth and a little soft body from the figure's own movement, with simple collision with the body; GP-11g, GP-11h),
planned and asked about in its detail round and built first (GP-11i), with what `Docs/Game/Style.md` leaves open ("Open
questions for GM3's detail round"). The races' tails join it (GM2's Q85, the user, 2026-12-03, `Docs/Game/Hero.md`,
"Questions from the steps"): GM2 ships them rigid as approved, and each gets a chain of bones the same simulation swings
and bends, resting on the ground, before any battle (in GM2's `death` clip the lizardman's rigid tail passed up to 58 cm
through the ground). The six fit models (a man and a woman in each of three builds, on the game's
skeleton with the extra hair and cloth bones, in plain underclothes; GP-11a–GP-11f), on which new-style weapons and
armour are test-fitted, exist from the manager's work beside GM2 (GP-11b), in the manager's scratch until a step brings
them into the repo (`Docs/Game/Style.md`, "What GP-11's answers settle"; GM3's step 2 brings them as six mannequins,
GM3-P22).

**How it is checked.** `ForgeRules` in Node, each part once (every combination can't be: about 5.2 million weapon part
combinations a level; GM3-P29): every id format encoded and decoded, generation by level, tier odds, prices, names,
`armCharacter`; the item rules of `app.js` (power, hit and crit chance, equip rules, the masterwork ramp, `getItem`)
through the test client; the five task checks above rule by rule; the inventory, the details, the paper doll's slots
and the catalogue as captures for approval, then Chromium on the port's markup (GM3-2's pictures, Q6 and Q15 change
them, so not against `game-inventory`). The masterworks' and artifacts' battle effects are checked in GM5. Not checkable
against the old game: the models (Blender and the user's approval only); the spring bones by their rules and three-vrm
(GP-11g, GM3-P2).

**Depends on / needed by.** Depends on GM2 (the bodies the garments fit, the sockets). Needed by GM5 (weapon attacks,
armour, artifact effects), GM6 (every shop's stock, reforging), GM7 (casters, runes at the tower), GM9 (enemies' gear),
GM15 (Exotics, gear above Level 100), GM16 (task 14's items).

**Weight: XL.** About 4,900 old lines; the largest item art set: 23 × 8 weapon part sets, 60 armour designs on the six
fit bodies (about 414 garments with the masterworks'), 37 unique designs, 85 artifacts; the spring bones.

**Open questions for the user.**
- GM3-1 **How detailed the item models are** ("the level of detail of the item models", "At port time"): (a) made for
  close-up: an item's details and the shops show it large, so each part is modelled for that size, and the same model
  is small in a hand in battle [recommended]; (b) made for battle size, the item pictures kept small; (c) two models
  per part, a close-up one and a battle one.
- GM3-2 **Item pictures in the inventory, the shops and the details:** (a) live 3D views of the item's own model in its
  materials and runes [recommended: forged items are combinations of makers, materials and parts too many to draw or
  render one by one]; (b) 2D icons per item kind drawn in code, as the old game, with 3D only in the details pane; (c)
  pictures rendered from the models when the game is built, per part and material.
- GM3-3 **Armour on the different bodies** (garments are made per body type, Decisions for M7): (a) each piece fitted
  to each playable body (9 races × 2 sexes) and to each humanoid enemy body that wears forged armour [recommended: a
  close fit on every figure]; (b) a few shared builds (small, medium, large) that every body maps onto (fewer models,
  a looser fit). (Since GM2-1 and GM2's detail round, 2026-11-15: the playable bodies are the maker's 54, 9 races × 2
  sexes × 3 builds (Q14, Q15), each a modelled body; under (a) each piece is fitted per build and per sex, 54 times. This
  question is asked on that fact, nothing decided for it.)
- GM3-4 **The Transformer** (`Docs/Notes.md`, "Game inconsistency": the old battle sprite draws a round copper shield,
  the item and its icon a kite shield): (a) the kite shield everywhere [recommended: the item's own design]; (b) the
  round copper shield.
- GM3-5 **Masterworks and Exotics without a design hint** (First Comet, Peace and Balance, Kugelblitz, Avalanche,
  Moneyshot, Lament, Noble Hero, the Hexbane Coat, four of the five Exotics): (a) designed by the port from each one's
  name, effect and maker, shown as renders a few at a time for approval [recommended]; (b) each described by the user
  first.

**Decisions for GM3 (the user, 2026-11-20, the question tool, a cloud session; asked before GM3 starts at the user's
request, "ask me all five questions", ahead of GP-6's "at its start"):** the five questions above, four the
recommended option, GM3-4 not; and the user's word on the rarities, said with the request (GM3-6). GM3's detail round
comes with its design doc when GM3 starts.
- GM3-1 **How detailed the item models are:** (a) made for close-up: each part modelled for the item details and the
  shops, the same model small in a hand in battle. (Not (b) made for battle size with the pictures kept small; not (c)
  two models per part.)
- GM3-2 **Item pictures in the inventory, the shops and the details:** (a) live 3D views of the item's own model in its
  materials and runes. (Not (b) 2D icons per kind drawn in code with 3D only in the details; not (c) pictures rendered
  when the game is built.)
- GM3-3 **Armour on the different bodies:** (a) each piece fitted to each playable body (the maker's 54, per race, sex
  and build) and to each humanoid enemy body that wears forged armour. (Not (b) a few shared builds.)
- GM3-4 **The Transformer, not the recommendation: (b) the round copper shield**, the old battle sprite's look
  (`sprite-equipment.js` `MASTERWORK_SHIELDS.transformer`), everywhere: the model, the item's live picture (GM3-2) and
  battle; the kite shield of the forged item's old icon is not kept. (Not (a) the kite shield everywhere, the
  recommendation: the item's own design.)
- GM3-5 **Masterworks and Exotics without a design hint:** (a) designed by the port from each one's name, effect and
  maker, shown as renders a few at a time for approval (redone as the user asks, GP-8). (Not (b) each described by the
  user first.)
- GM3-6 **The higher the rarity, the more fantasy the look** (the user's word, 2026-11-20, said unasked with the request
  for the five; for every item the port models, GM3's and later milestones' alike): "The higher rarity an item is, the
  more fantasy-style i want them to look. For example, common and uncommon armors may look realistic, but rare or higher
  armors get a more fantasy-style look." So common and uncommon items look realistic; rare, epic, legendary, masterwork
  and Exotic items look more fantastic the higher they go. How this meets the makers' styles, the
  materials and the artifacts' four rarity styles is for GM3's design doc and its detail round to propose and ask.
  (Changed by GM3-7, 2026-12-04: every item in the anime style, common and uncommon plain and grounded rather than
  realistic.)

**GM3 started on 2026-12-04 on the user's go ("Go ahead", the question tool, after GM2's tick the same day).** With it:
- GM3-7 **Armour and items in the anime style too** (the user, 2026-12-04, in the user's own words to the manager): "One
  change for the style of armors and items: They should also get a fitting style for the anime models". Asked with the
  question tool how that fits GM3-6, the user chose **"Rarity ladder stays, all anime (Recommended)"**: every armour piece
  and item in the anime style of the test models (clean shapes, two-tone shading, ink lines); common and uncommon plain,
  grounded designs in that style, rare and above more fantastic, as GM3-6 says. (Not "Fantasy-anime at every rarity",
  which has no plain end.)
- **GM3's detail round** (Q1–Q16, the user, 2026-12-04, the question tool; Q15 not the recommendation, the doll's slots
  compact), **its picture round** (O1–O3, the user, 2026-12-04, the question tool, asked by the manager with the sample
  pictures he made; all as recommended) and **the manager's GM3-P1–GM3-P38** with GM3-P46, GM3-P49, GM3-P50 and GM3-P51
  (his decisions now run to GM3-P73, the rest on the steps' work): `Docs/Game/Arms.md`, "Decisions". The picture
  round: new-style items in the study's look everywhere, also in an old-style hero's hand
  (bright tones with each material's own shadow tone, no hatching, warm brown ink, lines where materials meet; O1);
  new-style figures casting shadows on themselves on every view (O2); one shape per part and maker, each rarity adding
  finish and pieces, every part shaped by the item's rarity and coloured by its own material (O3); the mannequin a warm
  light grey (GM3-P46). In short: armour fitted to the six fit bodies now and to the 54
  bodies at their rework, the hero's figure keeping its plain outfit with weapons and shields in its hands (Q1); weapons
  and shields scaled to the race (Q2); the tails keeping their shape (Q3); runes as glowing glyphs (Q4); the Dev catalogue
  making everything GM3 makes (Q5); pictures in the rows, the details and the doll's slots, only the details' turning
  (Q6, Q7), armour's large picture on a plain mannequin (Q8); the forge's tables as records with the formulas fixed (Q9),
  checked only as the ids need (Q10); missing items kept as unavailable (Q11); the painter's long lists fixed in the
  engine (Q12); five sounds (Q13); the old logos (Q14); the swinging pieces colliding with the body and the ground (Q16).
- **GM3's questions from the steps** (Q17–Q343 and Q383, the user, 2026-12-05 to 23, the question tool, asked by the
  manager with step 9's batches, Q20 when he built the hands Q17 chose, Q24 with step 2's comparison sheets, Q25–Q28 and
  Q30 from step 6's reports, Q31, Q40–Q44, Q70 and Q71 with step 5's films, Q72 and Q73 from step 12's report (its
  Status entry below), Q64–Q69 and Q74–Q81 with step 13's armour, Q82–Q84 from step 11's report, Q89–Q95, Q105 and Q106
  with step 15's captures and report, Q102–Q104 from step 22's report, and Q96–Q101, Q108–Q111, Q119–Q121 and Q129 from
  step 16's reports, Q133–Q137, Q149 and Q150 from step 17's reports and Q151–Q155 by ear with its sound candidates,
  Q140–Q147 at step 14's approval stop and Q158–Q160 from its report, Q138, Q139, Q148, Q156 and Q157 from step 18's,
  Q85–Q88, Q107, Q112–Q118, Q122–Q128, Q130–Q132 and Q161 with step 13's last heavy makers (recorded with step 18's
  batch 2a) and Q190–Q196 and Q210 from its reports, and Q162–Q189 and Q197–Q209 with step 13's light armour and
  clothing; Q17, Q34, Q35, Q47, Q58, Q60, Q61, Q66, Q67, Q75, Q79, Q84, Q86, Q88, Q107, Q112, Q115, Q117, Q123, Q127,
  Q128, Q175, Q179, Q183, Q205 and Q206 not the recommendation, Q113 the recommendation with two more picked, Q130 a
  rejection in the user's words, Q201, Q202 and Q204 the user's own answers; Q211–Q343 and Q383 summed up at this
  entry's end): `Docs/Game/Arms.md`, "Questions from the steps". Batch 2a's
  (2026-12-14): the armour's pieces shared per maker and body in git, each pack file under 50 MB (Q190); step 13's tones
  for the ten cloths, the leathers, silk and velvet (Q191); a magic thread worn unlit (Q192); the fit woman's `bust`
  preset in the game's data at step 5's variant B for the packed mannequins, until the user picks a variant per kind
  (Q193); the editor listing the game's own packs' files unread at an open (Q194, its premise wrong: the models are
  records), then every game record listed by its kind and read only when used (Q195); the mod check's game side made by
  the build and shipped in `data.pak`, a start reading only the game records a mod touches (Q196); the garments' and the
  shields' sheets each held to a limit set of their own, measured (Q210).
  The fit bodies' hands modelled closed round a
  grip as GM2's mitten hands, no engine work (Q17; not finger joints, the recommendation); the flail's chain and ball
  swinging by the springs (Q18); Roundtable's 20 weapon types at five rarities approved as the pattern for the other
  seven makers' weapons (Q19); the closed fingers and thumbs weighted to the hand bone, so the animations no longer turn
  them and the hand is the same fist in every clip (Q20, "B: fingers stay put"); Dwarven's 16 weapon types at five
  rarities approved (Q21, 2026-12-06); Elven's 20 weapon types at five rarities approved, Elven making every part of its
  weapons, the limbs, the stock and the strings too (Q22, 2026-12-06); Boreal Bolt's parts on the 20 weapon types at
  five rarities approved, the hunters' maker making the crossguard, the butt spike, the quarterstaff's caps and every
  part of a bow and of a crossbow (Q23, 2026-12-06); step 2's six mannequins match the six approved fit models, the
  armour of steps 10 and 11 fitted on them as they are (Q24, "They match", 2026-12-06). From step 6 (2026-12-06): the
  new-style ink `#43282a` for every new-style model, old-style models keeping the view's (Q25); old-style (GM2) figures
  unchanged, no shadows of their own (Q26); a new-style item in an old-style hand shadowed by every caster of the hero's
  group (Q27); a new-style glow in the engine by step 9's rule, screened over everything and held out only by what lies
  in front of the glowing part, its spread set per kind of view as the ink's widths (Q28; built in step 6 as 6c, the
  manager's GM3-P60). Abyss's parts on its weapon types at five rarities approved (Q29, "Approved", 2026-12-07); the
  new-style glow's spread in the game's views 14 px as step 9's sheets, 4.7 times the view's outline in every view that
  shows new-style items (Q30, "14 px, as the sheets", 2026-12-07).
  From step 5: every garment chain hinged, swinging out from the body and back, never round it, the test cape and the
  one-piece skirt hung from the waist the form and the rule for the armour batches' garments, the skirt's other forms
  dropped (Q31, 2026-12-07, "Hinged, one-piece skirt"; it costs the sideways sway and the wrapping round the hips); the
  test skirt's 13 front chains on a softer, heavier preset of their own, every skirt chain's hit radius 4 cm and the
  cloth 4.5 cm out, so a lifted thigh is covered and no panel stands up off the knee (Q40, 2026-12-11, "Soft front, 4.5
  cm"); the cape's hit radius 3 cm, and the garments' rule "nothing pushed more than 10 mm at rest" with each garment's
  own hit radius, a test limit changed on the user's word (Q41, "Hit 3 cm, reword rule"); a spring step split into parts
  only when a chain's colliders move fast, so a swinging limb no longer passes through the chains between two steps, the
  same bit for bit otherwise (Q42, "Split steps when fast"; replaced by Q43 the same day: the split changed the chains'
  path with the frame rate); every 1/60 s step taken in two parts, the chains moving as at 120 Hz with their drag and
  pull the same per second, the frame-rate rule kept (Q43, 2026-12-11, "Every step in 2"); each chain's links kept
  within their rest distance and a small slack of the neighbouring chain's at the same index, neighbours declared per
  garment, so a knee lifts the cloth instead of parting it (Q44, "Tie neighbouring chains"); the hair, bust, skirt and
  tail films made again with both approved (Q70, 2026-12-11); the skirt and the cape both tied, one round, the slack
  0.15, the cape's hip showing past its edge for 3 frames of the strike accepted (Q71, 2026-12-11, "Tie both garments,
  as now").
  From step 9 (2026-12-11): Hellmade's weapon parts approved (Q32); Hearthforge's rejected as first drawn, in the user's
  words "Hearthforge is supposed to be a master weaponsmith and these weapons dont look the part" (Q33), made heavier in
  perfect proportions with temper colours (Q34, "Heavier, perfect proportions" and "Temper colours", not the
  recommendation) and straight double-edged blades in place of the old single-edged, gently bent ones (Q35, "Straight
  double-edged blades", not the recommendation), then approved once the temper colours were taken out of every weapon,
  in the user's words "Remove the colors at the base of the swords blade (or whereever they are in other weapons), then
  its perfect" (Q36); Outlaw's weapons in lashed scrap with nails, trophies, finery and a charm up its ladder, approved
  (Q37–Q39): all eight makers' weapon parts approved. The casters: the Institute of Magic's plain scholar's silver, the
  Church of Talos's storm gold with lightning prongs, the Vampiric's thorns and roses (Q47, not the recommendation:
  black-iron thorns and roses round the stone, red glass), a glowing script cut in, each maker's ladder, a cut per
  stone, the inscription's ladder longer, framed and on two sides, the stone held face to the viewer, and the parts
  approved (Q45–Q55). The club a knotted cudgel of about 60 cm on Outlaw's ladder (Q56, Q57); the arrow in the bow
  maker's style (Q58, not the recommendation), the maker of the bow's limbs, six arrow makers (Q59), the crossbow's
  plain bolt kept (Q60, not the recommendation), one arrow per maker at every rarity (Q61, not the recommendation); the
  club and the arrows approved (Q62); eight one-handed weapons in GM2 heroes' hands approved on the hobbit and the
  Goliath (Q63).
  From step 13 (2026-12-11 to 14): Roundtable first, then one maker a batch (Q64); the whole outfit with each armour
  (Q65); a helmet with every heavy armour by its maker as the old game, the hair hidden (Q66, "As the old game", not the
  recommendation); a short blue surcoat with the gold lily over Roundtable's heavy armour from rare up (Q67, "Blue
  tabard from rare", not the recommendation); Roundtable's three armours approved, confirming GM3-P46's mannequin tone
  (Q68), and its three shields (Q69); Dwarven's first batch rejected, in the user's words "Dwarven armor needs to look
  heavier and bulkier. Also, there is little difference to Roundtable Shields. They need to be more unique and
  different" (Q74), made bulkier with the mail skirt kept (Q75, "Bulkier, keep the mail skirt", not the recommendation)
  and its shields angular like a hold's gate (Q76), then approved (Q77, 2026-12-12); the Church of Talos's armour a
  storm templar with a cape (Q78), its cloth the Apostles' blood red with gold hems (Q79, "Blood red, as the Apostles",
  not the recommendation), a gold metal bolt for its helmet's crest (Q80) and jagged storm shapes for its shields (Q81),
  2026-12-12, then approved (Q85). Abyss's a creature's carapace (Q86, "Creature carapace", not the recommendation),
  bare metal with no cloth (Q87), its helmet one ridge of spikes (Q88, not the recommendation); made more monstrous
  twice (Q107 and Q112, neither the recommendation), with mandibles, bigger shoulders and horns (Q113, the
  recommendation with two more picked), then approved (Q114); it makes no shields. On 2026-12-13: Hearthforge's plain
  perfect plate (Q115, not the recommendation) on its weapons' ladder (Q116), a hearth-red surcoat from rare (Q117, not
  the recommendation) and arched, fluted metal shields (Q118), approved (Q122); Hellmade's infernal ornate (Q123, not
  the recommendation) on its weapons' ladder (Q124), a pleated crimson skirt from rare (Q125), a crown of spikes on its
  helmet (Q126), its shields' rims cut as flames (Q127, not the recommendation) and crimson at every rarity (Q128, not
  the recommendation); rejected in the user's words "The armors do not look "royal" enough to be hellmade" (Q130), to be
  made royal with a crown helm, gilded plate and a royal cape (Q131), the shapes at every rarity and the gold, the
  crimson and the gems by the ladder (Q132). On 2026-12-14: Hellmade's heavy armour, reworked royal (a crowned helm,
  broad gold borders and scrollwork, a royal cape at every rarity), approved with its shields (Q161): the heavy armour
  approved for all six makers that make it. The light armour, a scale armour, a brigandine and a leather armour by each
  of seven makers: Hearthforge first, setting the shared frame (Q162); each a fitted vest over a quilted tunic as the
  old game cuts them (Q163), the head bare (Q164), trousers and tall boots (Q165), on the sheets the leather armour's
  shell in leathers, the others' in the heavy metals and the linings cloth (Q166), the brigandine a cover in the maker's
  cloth over its plates (Q167); Hearthforge's approved with the frame (Q168); Abyss's a beast's hide with a black-violet
  leather cover (Q169, Q170), approved (Q171); Hellmade's royal as its heavy armour, with its cape and a cover as the
  cape (Q172–Q174), approved (Q185); Elven's smooth and flowing (Q175, not the recommendation) on its weapons' ladder
  (Q176), in white and silver (Q179, not the recommendation), approved (Q189); Boreal Bolt's a hunter's with a grey
  wolf-fur collar and a blue-grey cover on its weapons' ladder (Q177, Q178, Q180), approved with the side lacing the
  manager moved forward and widened (Q198); Outlaw's lashed scrap on its weapons' ladder (Q181, Q182), approved (Q197);
  the Vampiric's thorns and roses with a cape (Q183, not the recommendation) on its casters' ladder (Q184), black iron
  to uncommon and crimson-black leather to rare, the cape gold-edged from epic (Q186–Q188), approved (Q209): all seven
  makers' light armour approved. The clothing frame (the robe, the coat and the garb): the Institute of Magic first
  (Q199), the shapes as the old game's (Q200), a hood in the user's words "Hood down, but can be toggled to up" (Q201),
  switched per hero beside the worn clothing on the equipment screen and saved with the hero, step 20's to do (Q203);
  below the coat and the garb "Trousers and boots for males and skirt with long boots for females" (Q202), the women's
  "Short skirt, with boots up to knees" (Q204), both in the user's words; soft shoes under the robe (Q205, not the
  recommendation); the Institute's clothing a scholar's gown with a stole (Q206, not the recommendation) on its casters'
  ladder (Q207), a metal trim drawn as metal-thread braid (Q208).
  Since 2026-12-15 (Q211–Q343, Q383): the clothing of all seven makers approved (Q211, Q224, Q229, Q248, Q269, Q281,
  Q303 and Q319): the Church of Talos's a storm priest's, Elven's with a long silk sash, Boreal Bolt's of pelt and
  leather for a cold country, Outlaw's a ragged road bandit's, Hellmade's an infernal court dress, the Vampiric's gothic
  lace and roses; the women's legwear each maker's own; the women's bust 4 cm higher (Q275). Outlaw's three shields,
  stolen and defaced (Q255, Q270). The armour of step 13 made anew in the same step (Q234 and the user's word of
  2026-12-17), each maker told apart by its outline alone (Q278): Hearthforge's kettle bulk and apron vest, Roundtable's
  crusader, the Church's templar coat of plates to the knee, Dwarven's stepped and angular, Abyss's tail-skirt and its
  carapace with claws, Hellmade's throne knight and duelist, Elven's leaf tails, Outlaw's scavenger, Boreal Bolt's fur
  half-cloak, the Vampiric's corset and collar (Q282–Q302), all approved (Q322–Q338, Q343, Q383). In the repo: each
  shape on a body stored once, whoever wears it (Q276), about 1,400 MB accepted with the light armour and the clothing a
  pack per maker and body (Q321, Q339), only Hearthforge's light armour hiding a part of the body (Q341), four limits
  widened for the remakes and Outlaw's buckler (Q342) and the item pictures' one narrowed back (Q330).
  From step 11 (2026-12-12): the item's size in the hand an optional `itemSize` on `race` (v3), the builders' numbers in
  the nine playable races, women and men alike (Q82, "A field on the race"); the arrow on a drawn bow with its nock on the
  string's nock, aimed at a rest on the bow's grip, drawn while the string follows the hand (Q83, "Nock on string, aimed
  at grip"); the rune glyphs glowing at 0.6 of step 9's runes' strength, so a glyph never outshines a legendary part's
  own glow (Q84, "Softer"; not the recommendation, 1.0). With them the manager's GM3-P68: the tones as optional fields on
  `forge.material`, `forge.maker` and `forge.rune` v2.
  Step 15's (2026-12-12): the inventory's look approved as captured (Q89); a key item's details with a picture box like
  an artifact's, dark until the models come (Q90); the status line empty at first (Q91); the empty list's words as wide
  as the old's through the stylesheet, the engine's `ch` left open (Q92); the SVG painter's stylesheet fill and stroke
  and its `stroke-dasharray` (Q93), the scrollbar's arrows in an unused gutter (Q94), and the empty rune slot's text in
  an opacity group and its dashes per side (Q105) for an engine step of their own, step 24; step 12's two texts left for
  later (Q95); the inventory's fixtures masking the empty rune slot until step 24, which removes the mask (Q106).
  From step 22 (2026-12-12): on a body other than the man the bow was keyed on, the string hand takes the keyed place
  while the string is at rest and, while drawing, keeps the place across and along the bow as keyed and the body's own
  distance behind the grip, its own anchor at the cheek (Q102, "Own anchor while drawing"); after the shot the second
  hand's grip lets go over 0.1 s (Q103, "Fade over 0.1 s"); the second arm lying against the body (the Goliath's forearm
  across his belly holding a crossbow) left for now, no pole target and no limits, measured again at the races' sizes on
  2026-12-13 and left (Q104, "Leave it for now"); all three the recommendation.
  From step 16 (2026-12-12, all as recommended): the compact slots approved (Q96); an id the data doesn't know shown as
  "Unavailable" and kept (Q97); the tall forged tooltip scrolling as the old one (Q98); the narrow doll's 48 px picture
  and two columns of numbers (Q99); the figure keeping `stand` with its gear until steps 18 and 22 (Q100); the equip
  messages on the inventory's status line only, as the old game (Q101); the 19 px the engine's grid added taken out by a
  rule in `sheet.css` until the engine's grid is fixed (Q108); an unavailable slot with no hover (Q109); Q99's layout
  whenever a slot is too narrow for three columns, by the slot's own width, with or without the Field tools rail
  (Q110); rounded dashed borders to the engine's step 24, the empty slots' borders masked in GM2's three empty-doll
  fixtures until then (Q111). On 2026-12-13, as recommended: one column of numbers where the Field tools rail leaves a
  slot too narrow for two, from 842 to 1000 px (Q119); the narrow doll's fixtures masked at the page's horizontal
  scrollbar, under whose track the engine paints the page, until the engine's step 24 takes that clip (Q120); with the
  rail beside the page, the picture above the name and the meta line wherever the column beside it is too narrow for
  them, from 842 to 1059 px, the two lines then the slot's whole width (Q121); there, from 841 to 879 px, where the
  slot itself is narrower than a rarity tag, its padding 4 px instead of 12 (Q129).
  From step 17 (2026-12-13, all as recommended): Dev Mode's item catalogue lists each armour type as a forge row as the
  weapon types', its category (Heavy, Light, Clothing, Shield) in the place of Melee or Ranged (Q133); the masterworks
  and Exotics as items, with their rarity's accent and tag, "Weapon · Spear · Level 30" and Forge (Q134), under the
  masterwork's own name as the old templates name it (Q150); the runes in the inventory's words, "Rune · Empowering rune
  · Not sold by shops" (Q135), under a sixth filter, Runes, and under All and in the search (Q136); each forge row's
  picture a fixed sample of the type, every draw 0.5 at the row's level, a masterwork's row showing itself made so
  (Q137); the catalogue's captures approved (Q149). The five sounds picked by ear (Q151–Q155): `weapon-equipped` b (a
  blade drawn slowly from leather), `armor-equipped` b (a buckle snapped shut), `artifact-equipped` c (a ring slipped
  on), `item-unequipped` a (a buckle undone, the piece set down), `item-forged` a (one hammer strike). The forged items' part models in a
  pack per family beside `models.pak`, `models-weapons.pak` and `models-casters.pak` (Q138), the repo holding their
  Blender sources and the packs only, no `.glb` (Q139); the six magic strings glowing in their old glow colour, at 0.8
  (Q148); the flail's chain approved as filmed, a preset per maker (Q156); the parts alone held to Blender under a
  limit set of their own, M6's widened to the worst measured plus about a tenth (Q157). The item pictures (step 14, all
  as recommended): the details' picture rocking 30° each way about the front every 8 s (Q140), the bow lying across
  there (Q141), an armour piece's still from the front (Q142) and its details framing the piece (Q143), the stills'
  poses and margins as shown (Q144), thin ink in the stills and the study's in the details (Q145), the study's light
  (Q146), the boxes' own CSS ground (Q147); their limits against Blender as measured (Q158), the bow's string left
  undrawn in the stills (Q159), the bow's details box 420 × 112 for step 20 (Q160). Their words: `Docs/Game/Arms.md`,
  "Questions from the steps".

## GM4 The continent and travel

Its design doc is `Docs/Game/World.md` (2026-12-22): every decision with its reason, the open questions with their
options, what exists with the measured numbers, how the parts fit together, the steps, the table of the old checks, and
"Where the plan was wrong or has moved", by which this section was corrected the same day.

**What the player gets.** The map window over the sheet: one continent of 20 regions in 3D seen straight down (zoom from
the whole continent to 10× a region's fit, 121.5 times in all; pan, Fit and Follow), regions blank parchment until first
entered (W12, GM4-6), travel by clicking a place or a numbered destination along the fastest route (roads fastest;
rivers, marsh, sand and volcanic slopes slow; off the roads only through entered regions, W30), the clock running while
travelling (36 game minutes a real second at 1×, buttons for 0.5×, 1.5× and 2×) and idling (0.5), day, dusk and night
with lanterns in windows, moving weather with Stormwake's standing rain and lightning (port task 15), fog and clouds as
the Stoneveil rises (W32), the boat between Seabridge and Emberhaven (12.6 hours, W11; a trip of about 5 seconds on the
map itself, W14, W31), caravans between unlocked castle cities (2 silver a km, 21 km/h of road; a castle's caravan opens
on the first visit; W16), the carriage's rules (twice as fast on roads, 1.5× on open ground, not on the mountain roads,
rivers, Cinder Isle or rough zones; W10, W33; bought in GM6), the header (region, levels, the Alder Vale's too (W23),
day, clock, light, weather, time speed), the zone readout, the actions bar (each service's button arriving with its
milestone), 31 keyboard shortcuts, 13 of them with a button in GM4. Each region plays its theme, crossfading over 4
seconds at a border (W14); W28 and W29 (the empty regions' last theme and lettering) end with the three new regions'
content.

**What the old game has.**
- `world-engine.js` (1,128, pure, `WorldRules`: the Alder Vale's data, the region registry, zones (`zoneAt`, 436–568),
  speeds, the carriage's ground, the road graph, routes (`continentRoute`, Dijkstra over every region's roads;
  `landPath`, A* on a 32 C grid), caravan trips, stepping, lighting, exits); `world-region-data.js` (414: the other 16
  charted regions and the 3 empty ones: settlements, roads and rivers as Bézier point lists, zone ellipses, exits,
  sites, the boat, level ranges, weather, guild services); `continent-engine.js` (277, `ContinentRules`: draft 6's
  origins, `regionAt`, `landAt`, the borders); `continent-shape.js` (11 lines, 255 KB: the land on a 1150 × 1069 grid of
  16 C cells, baked by `Docs/Port-Tasks/8_Map_Rework/bake.py`). A region is 1600 × 1000 local units (120 × 75 km),
  enlarged 1.4× on the continent; `UNITS_PER_KM` 40/3; an encounter roll every 126 travel minutes (GM10).
- The view: `map.js` (1,469: the camera, overlays, altitude effects, lanterns, markers, the clock, travel, the boat, the
  caravan, the carriage, the keyboard, ambient time), `map-terrain.js` (893: a field grid of 14 channels per region, 41
  feature kinds, canvas tiles), `map-regions.js` (1,062: 17 region specs, field functions), `map-continent.js` (170),
  `map-ink.js` (350); the map blocks of `styles.css`.
- The clock: `advanceAmbientTime` (`map.js`, every 250 ms), `advanceWorldTime` (`app.js` 5541: 5 % of max HP and Mana a
  game hour, daily skills reset on a new day, shops restocking in 6-hour windows (12 in the port, GM6-3); GM4 raises the new day and the windows
  as events, the skills are GM8's and the stock GM6's), `WorldRules.lighting`.
- The zones' level bands, which the zone readout shows, sit in `encounter-engine.js`'s tables (128 profiles): the levels
  move into GM4's zone records, the chances and tables stay GM10's.
- `music.js`'s `desiredTheme` and the 4-second crossfade (`CROSSFADE`).
- The 20 regions: Alder Vale (the start; zones 1–15), Verdant Reach 5–20, Stoneveil Foothills 10–20, Sunward Coast
  15–30, Stormwake Hills 15–35, Mirrormere Basin 20–40, Cinder Isle 25–40, Gloamfen Marsh 35–55 (with the Abyssal Rift),
  Saffron Expanse 35–50, Crimson Divide 40–55, Deep Desert 45–55, Verdigris Jungle 45–65, High Stoneveil 45–60,
  Bloodstone Coast 55–70, Duskpine Forest 60–75, Ancient Battlefield 65–75, Stoneveil Summit 85–95, and the three
  uncharted ones; 27 settlements (11 castle cities, 16 towns) and 3 sites (the Church of Talos, the Institute of Magic,
  Hearth Home).
- Screens 25–27 (the map, the caravan panel, the boat and caravan trips; 29, the region transition prompt, is legacy);
  capture `game-map`. Checks: `map-rework-browser.js` (9 entries, 44 mutations), `map-browser.js`, `map-speed` (a known
  flaky timing check) and parts of `coast-island`, `adventure-improvements`, `new-areas`, `shop-rework`, `music` and
  others: every one by its function in `Docs/Game/World.md`, "The old checks".

**What the engine provides.** `Render3D/Terrain.cs`, `TerrainData`, `TerrainImporter` (`.terrain.json`), `PlacedTerrain`
("the map is a scene"), the orthographic camera, water with two wave trains, placed models, picking (`View3D.Pick`);
the soundtrack (`Soundtrack.Play`, which still switches themes as `music.js` did before task 8: `Docs/Audio.md`,
"Decisions", "Theme API"); image cursors with hotspots (Decisions for M5). What it lacks for a map of this size
(instanced draws, culling, a ground in tiles and levels, ribbons, a layer for fog and fronts, held sounds …) is listed
with its step and test in `Docs/Game/World.md`, "What the engine lacks for the map".

**What is new.** The 3D map (W1: every 2D look of the continent is placeholder), draft 6 its reference
(`Docs/Port-Tasks/8_Map_Rework/continent-draft-6.png`, W26); task 8's placeholders remade (the continent's painting,
the fog, the boat and its waves, the caravan's wagon and route line, the carriage's switch, the mountain's fog and
clouds); task 3's Mirrormere island and bridge and the site icons (`SITE_ICONS`, `map.js` 377–381: the Church's spired chapel, the Institute's domed tower, Hearth
Home's forge with a flame);
task 6's Rift on Gloamfen's map ("a dark violet scar with a red-glowing heart"); the three new regions (W27), designed and built whole as far as the map goes (GP-9: names, identity, level bands, terrain,
roads and connections, their settlements' places and map models (castle cities allowed, GM4-9b; a castle city's
caravan stop here), their region themes and battle arrangements (GM4-10; GM10 wires the arrangements); the facts in
GM12's kept section, "What the player gets" and "What the old game has"; within what decisions fix: the harpy
dungeon in the rocky highlands at Levels 50–56 whatever band the region gets, DG65; the carriage may cross them
by the ground, with an open way through each, W33, GM4-18);
the region crossfade in the engine's soundtrack (an engine change, tested against `music.js` in Chromium; the small task
"Music switch during a fade-in" touches the same code; both done, steps A2 and A8).

**Port task 15, Weather (GP-10).** The world's weather is built here: each region's climate (its events and how often,
drafted and approved, WX13) as weather fronts that form, drift with a prevailing wind and ease (WX2, WX8, WX9: which
events move and how they ease drafted and approved), changed by mountains; Stormwake's rule (always rain, at least Light
Rain, one level heavier at night, never past Thunderstorm; a Control Weather cast on the map overrides it for its hours;
WX15); the fronts and every event on the 3D map, with rain and fog changing only the looks (WX3); the header showing the
weather; snow, sand and heavy rain slowing travel by drafted amounts (WX5, WX14); the weather's seed in the save (the
fronts are calculated from it and the clock); the three new regions' climates with their drafts (GP-9). GM4-6's blank
parchment over unentered regions is the map's unexplored land, not task 15's Fog. GM4-8's map sounds take in the
weather's. The 23 events: `Docs/Port-Tasks/15_Weather/weather-list.md`.

**The art.** Terrain for 20 regions (a 16-bit height image and a cover image each; "first versions can be generated from
today's field functions", Decisions for M6) as sources, from which a bake makes one ground in tiles (territories wander
past the rectangles and neighbours' heights don't meet, so the images can't be drawn as they are); the coast, the two
inland waters, lakes, rivers, roads; the 41 feature kinds of `map-terrain.js` (trees by kind, rocks, ruins, farms,
windmills, towers, wrecks, pyramids …), 430,588 of them, as a scatter of instanced models but for five that are ground
or air; 27 settlements and 3 sites (GM4-2; Nocturne Keep, the "Vampire Citadel" of anyone who can't enter, on the castle
cities' model); the Abyssal Rift; the boat and the caravan wagon (the carriage's model is GM6's, GM4 makes its switch's
icon; today's map draws no exits or waymarkers); lanterns, rain, lightning, the mountain's fog and clouds, the blank
parchment of unentered regions (GM4-6); task 15's weather on the map: the fronts and the 23 events' looks (rain of four
strengths, thunder, fog, gale, snow and blizzard, sand, hail, frost, ash, spores, miasma, the Rift's gloom, the Mana
Storm, aurora, Blood Moon, starfall); the labels and the map's finish (GM4-1); the hero's place (GM4-3); the grabbing
cursor (GM4-7). The old ground is exported by a Node script; Blender script families: `map-trees`, `map-ground`,
`map-rocks`, `map-relics`, `map-buildings`, `settlements`, `sites`, `vehicles`, about 100 models. Checked against
Blender's terrain renders (Render3D's terrain scenes) and by the user against draft 6.

**How it is checked.** `WorldRules`, `WorldRegionData`, `ContinentRules` and `ContinentShape` in Node, exhaustively over
what the tests name (routes, `zoneAt`, speeds, the carriage's ground, caravan fares and times, lighting, `regionAt`,
`landAt`), on the old 20 regions frozen as test data, since the new regions' roads change the answers; every old check
that touches the map, travel or the clock, rule by rule (`Docs/Game/World.md`, "The old checks"); the crossfade against
`music.js` rendered in Chromium (as M8's fixtures are); the map's header, actions and destinations against `game-map`
(which masks everything over the map, so it checks the frame round it only) and against new captures of the caravan's
list, a trip, night and a narrow window, with a second set where a flat box stands in for the 3D view. Task 15's weather
(new, against its approved drafts): the fronts the same from the same seed and after a reload, their drift and easing,
Stormwake's rule at every hour, the travel slowdowns on the routes, the header's weather. Not checkable against the old
game: the 3D map's look.

**Depends on / needed by.** Depends on GM1 and GM2 (the clock's regeneration acts on actors); nothing from GM3 or the
battle. Needed by GM5 (a defeat carries the party to the nearest settlement; the weather a battle starts in), GM6 (settlements, the clock's stock
windows), GM7 (the fronts and the map Control Weather is cast on), GM8 (the counts of caravan trips, boat trips and
regions entered; the weather Forecast predicts), GM9 (the new regions' identities their enemy
types are drafted on, GP-9), GM10 (encounters, foraging; the feature models reused on the battle stages; the weather the stages show), GM11 (markers,
quests), GM13 (sites), GM16 (dungeon entrances, DG5, DG72).

**Weight: XL.** About 5,800 old lines; terrain for 20 regions, 41 feature kinds, 30 places, the vehicles.

**Open questions for the user.** GM4-1 to GM4-18 and GM4-48 to GM4-53 are answered ("Decisions for GM4" below), and
so are the detail round, GM4-19 to GM4-47, and what it raised, up to GM4-74 (2026-12-22 and 23): **none is open.** The
answers are in `Docs/Game/World.md`, each recorded by the step that carries it out.
- GM4-1 **The map's finish:** (a) the 3D terrain in the cel, ink and hatching look, with the old map's parchment frame,
  compass, scale bar and inked labels [recommended: keeps the old map's character]; (b) the 3D terrain with its labels
  only.
- GM4-2 **Settlements and sites on the map:** (a) each castle city and town its own small 3D model from a kit, seeded
  per settlement as the old interiors are, castles larger [recommended]; (b) one castle-city model and one town model
  shared by all.
- GM4-3 **The hero on the map:** (a) a marker, as the old game [recommended: faithful]; (b) a small 3D figure of the
  hero walking the route.
- GM4-4 **The three new regions' land** (W27; **answered by GP-9, 2026-11-20: (a), widened**, GM12 dissolved): (a) designed here (names, identity, terrain, level bands, roads, the
  towns' places: drafted by the port, approved by the user) and built with the map; their enemy types drafted with the
  revamp in GM9, their encounters, services, forage and music in GM12 [recommended: the map closes whole, GP-3, and
  each creature family is opened once]; (b) all in GM12, the map showing them as plain uncharted land until then.
- GM4-5 **The clock:** (a) as the old game: time passes on the sheet and in windows (0.5 game minutes a second) and
  while travelling (36), battles stop it, a minimized window stops it [recommended: faithful]; (b) time passes only
  while travelling, resting and camping.
- GM4-6 **The fog over unentered regions** (W12; its look a placeholder): (a) drifting cloud over unentered land in the
  3D look, lifting when the region is entered [recommended]; (b) unentered regions drawn as blank parchment.
- GM4-7 **The grabbing cursor** (a game-styled image, Decisions for M5; its design open): (a) an inked gauntlet, open
  over the map and closed while dragging [recommended]; (b) an inked bare hand; (c) the system's cursor.
- GM4-8 **Map sounds** (GM1-6): (a) a small set: steps or hooves while travelling, waves on the boat,
  wagon wheels, rain and thunder over Stormwake [recommended]; (b) none, the music only.
- GM4-9 (was GM12-1, moved by GP-9) **How the three new regions are made:** (a) drafted by the port region by region
  (name, identity, terrain, band, towns, roads; and the outline of their enemies, encounters, forage and music, which
  the later milestones fill in) and approved, as task 14's content is (DG2) [recommended]; (b) the user gives the names
  and identities first, the port drafts the rest.
- GM4-10 (was GM12-3, moved by GP-9) **Their music:** (a) a region theme and a battle arrangement each, written in the
  composer's notation and approved by ear, the battle arrangements wired by GM10 [recommended: every region has its
  own]; (b) the neighbours' themes reused.
- GM4-11 (raised 2026-12-22 by the user's question whether map expansions will be easy after the port; **answered the
  same day: (a)**) **How the regions are built, for later map expansions:** (a) as data: every region (its place, roads,
  zones, settlements, exits, levels, climate, terrain) is records and images in `world.pak`, no region named in code,
  and the continent's land, borders and map frame are rebuilt by script, so the continent can also grow past today's
  coast; an expansion is then content work [recommended; more work in GM4]; (b) as data too, but the continent keeps
  draft 6's size: new regions only on land that is already there; (c) as the old game: regions partly in code (the Alder
  Vale's data in `world-engine.js`, the terrain functions in `map-regions.js`), so every new region needs code.

**Decisions for GM4 (the user, 2026-11-20, the question tool, a cloud session; asked before GM4 starts at the user's
request, "Can i already answer GM4s questions?", ahead of GP-6's "at its start"):** GM4-4 answered by GP-9 (above,
"Decisions for the plan"); the other nine and one follow-up asked at once. Seven are the recommended option; GM4-2 and
GM4-6 are not. GM4's detail round comes with its design doc when GM4 starts.
- GM4-1 **The map's finish:** (a) the 3D terrain in the game's look ("Ember, hearth", GM2) with the old map's parchment
  frame, compass, scale bar and inked labels. (Not (b) the terrain with its labels only.)
- GM4-2 **Settlements on the map, not the recommendation: (b) two shared models**, one castle-city model for the 11
  castle cities and one town model for the 16 towns (the three new regions' settlements each on the model of its kind, GP-9, GM4-9b). (Not (a) each its own
  small model from a kit, seeded per settlement, the recommendation.)
- GM4-2b (a follow-up of GM4-2) **The three sites** (the Church of Talos, the Institute of Magic, Hearth Home): (a) each
  its own small model, after the old map's own site icons (`SITE_ICONS`: a spired chapel, a domed tower, a forge with a flame). (Not (b)
  the shared town model or one shared site model.)
- GM4-3 **The hero on the map:** (a) a marker, as the old game. (Not (b) a small 3D figure of the hero walking the
  route.)
- GM4-5 **The clock:** (a) as the old game: 0.5 game minutes a second on the sheet and in windows, 36 while
  travelling, stopped by battles and a minimized window. (Not (b) only while travelling, resting and camping.)
- GM4-6 **The fog over unentered regions, not the recommendation: (b) blank parchment**: an unentered region is drawn
  as blank parchment until it is first entered. (Not (a) drifting cloud in the 3D look lifting on entry, the
  recommendation.)
- GM4-7 **The grabbing cursor:** (a) an inked gauntlet, open over the map and closed while dragging. (Not (b) an inked
  bare hand; not (c) the system's cursor.)
- GM4-8 **Map sounds:** (a) a small set: steps or hooves while travelling, waves on the boat, wagon wheels, rain and
  thunder over Stormwake (the list asked in GM4's detail round, GM1-6). (Not (b) none.)
- GM4-9 **How the three new regions are made:** (a) drafted by the port region by region (name, identity, terrain,
  band, towns, roads, and the outline of their enemies, encounters, forage and music) and approved, as task 14's content
  is (DG2). (Not (b) the user giving the names and identities first.)
- GM4-10 **Their music:** (a) a region theme and a battle arrangement each, written in the composer's notation and
  approved by ear, the battle arrangements wired by GM10. (Not (b) the neighbours' themes reused.)
- GM4-9b (a follow-up of GM4-9, raised by the review of 2026-11-20) **The new regions' settlements:** (a) castle cities
  allowed beside towns, as each region's identity needs; each on the shared model of its kind (GM4-2); a castle city's
  caravan stop made in GM4 and its Magic Tower in GM7, so GM7 joins the milestones that fill the regions in (GP-9).
  (Not (b) towns only.)

**The same, 2026-12-22 (the user, the question tool, at GM4's start).** All eight are the recommended option:
- GM4-11 **How the regions are built:** "All data, can grow": every region (place, roads, zones, settlements, exits,
  levels, climate, terrain) is records and images in the game's data, no region named in code; the land, borders and map
  frame rebuilt by a script, so the continent can grow past today's coast; an expansion is content work only. (Not data
  with draft 6's size kept; not partly in code, as the old game.)
- GM4-12 **Weather in mods:** "Yes, like everything else": mods can add kinds of weather of their own or change one of
  the 23. (Not only the regions' climates.)
- GM4-13 **The rocky highlands:** "The Hollow Tors", a grey stone tableland full of great round sinkholes with gardens
  in them, a castle city down the walls of the largest. (Not the Unhewn Kings; not the Kitewind Cliffs.)
- GM4-14 **The steppe:** "The Starpit Plain", grassland pocked by fallen stars, with iron miners in the pits; Starfall
  comes more often there than elsewhere. (Not the Greatherd; not the Drumgrass.)
- GM4-15 **The west-coast delta:** "The Low City", the drowned capital of an older realm, its streets under clear
  shallow water, its bells still ringing. (Not the Thousand Mouths; not the Kiln Flats.)
- GM4-16 **The delta's levels:** 75–85, the gap between Duskpine and the Summit; the highlands keep 15–30, the steppe
  20–35. (Not 50–65, as on the approved map; not 65–80.)
- GM4-17 **The new regions' roads:** "Where the new towns need them": highlands to the Sunward Coast and the steppe,
  steppe to the Alder Vale, delta to Canopyhold and Ravenwatch. (Not the same without Ravenwatch; not to every
  neighbour.)
- GM4-18 **The carriage in the new regions:** "By the ground, with a way through": not over rock, marsh or water, but
  every new region has an open way through besides its roads. (Not everywhere; not on roads only.)
- GM4-24 **When night begins for Stormwake's heavier rain:** "20:00 to 05:00", not the recommendation: only while the
  map's header says "Night". (Not 18:00 to 06:00, as the old game.)
- GM4-25 **Thunder in Stormwake at night:** "A third of the hours", by day about one hour in twelve. (Not most of them.)
- GM4-27 **The planned route and the weather:** "Only the arrival time": the way is the fastest in clear weather, the
  arrival time counts the weather as it stands now. (Not both; not neither.)

**The three new regions' drafts (the user, 2026-12-22, the question tool; step A6).** All six are the recommended
option; the documents and their data are in `Docs/Game/New-Regions/`:
- GM4-48 **The Hollow Tors** (Level 15–30; Deepgarden, Skywell): approved as drafted, the harpy dungeon's place at
  Featherfall Head included.
- GM4-49 **The Starpit Plain** (Level 20–35; Ironfall, Rimwatch): approved as drafted.
- GM4-50 **The Low City** (Level 75–85; Ebbgate, Saltstair): approved as drafted, with its road making 10 of the 55
  caravan trips between the old castle cities shorter and cheaper.
- GM4-51 **Starfall over the Starpit Plain:** one night in 6; elsewhere it stays about one in 30.
- GM4-52 **The Starpit Plain's south:** the Iron Barrens (Level 28–33) fill it, and the carriage may drive there.
- GM4-19 **The engine's sound:** both repairs: the music always fades, also when it changes inside a fade-in or fade-out,
  and a started sound can be held, faded and stopped (step A8).
- GM4-28 **The old window's small faults:** all six repaired: the button "Whole map", the bar to 500 km, the arrow keys
  always, Space nothing there, a trip finished at quitting and only to be skipped.
- GM4-29 **The weather in the header:** beside the light's word, "Dusk · Light Rain"; in clear weather only "Dusk".
- GM4-30 **The map's sounds:** eleven: steps, hooves, the boat's waves, the caravan's wheels, rain, thunder, wind, hail, a
  destination set, an arrival, a region entered for the first time; each approved by ear.
- GM4-31 **Where the weather is heard:** only on the open map.
- GM4-53 **The route planner:** always the fastest way, on foot and by carriage, over any distance, never over ground the
  carriage can't drive. Some old journeys get quicker, none slower than the old planner's way over the same land.

**The seasons (the user, 2026-12-22, the question tool; step A5's records):**
- GM4-55 **Seasons:** four, not the recommendation: more snow and frost in winter, more thunder in summer, more fog in
  autumn, and a calendar with seasons.
- GM4-57 **A season's length:** 30 days, a year of 120; every new hero begins in spring.
- GM4-63 **How the date is shown:** the day of the season, "Summer 12 · 08:00", from the second year on "Summer 12, Year 2
  · 08:00"; shops "Stock refreshes at Summer 13 · 06:00". The count of all days goes. GM4 shows it in the map's header and
  on the sheet (step D1); every other line with a day in it follows in its own milestone, noted there: GM6, GM7, GM11, GM13.

**The weather and what goes with it (the user, 2026-12-22, the question tool; step A3).** In full in `Docs/Game/World.md`:
- GM4-20 **Which weather moves:** as drafted, but fog drifts too, off the coast, the lakes and the marsh (not the
  recommendation).
- GM4-21, GM4-54, GM4-62 **How often each comes:** realistic; every region's shares of time by season taken from a real
  place like it, the table approved. The magical weather and Stormwake's rain stay as drafted.
- GM4-22, GM4-56 **How long one lasts:** random, by kind, mostly near its usual length, seldom extreme.
- GM4-23 **Slowdowns:** as drafted. GM4-26 **Heavy Ash:** 400 km (not the recommendation, 500).
- GM4-39 **The towns' colours:** their region's stone and tile.
- GM4-45, GM4-59 **The start screen's music:** a title theme of its own (not the recommendation), calm, then grand; the user
  chooses from two or three drafts.
- GM4-46 **Dev Mode's map tools:** yes. GM4-47 **The weather on the sheet:** yes, beside the time.
- GM4-58, GM4-60 **The land by season:** its own colours and winter snow, approved from pictures.

**The save (the user, 2026-12-24, the question tool; from step B3's report):**
- GM4-90 **An older character's file:** kept once, "Keep it once (Recommended)". When a later version of the game writes
  a character for the first time, the file as it was stays beside the new one under a name of its own and is never
  overwritten; to go back to the earlier version the player renames it by hand. It holds for every later change to the
  save too (GM5, GM6 and on).

## GM5 Combat core: the battle, its rules and its stage

**What the player gets.** Turn-based battles between the party (the hero, up to three companions from GM11, their
summons) and up to 50 enemies (normally 1–4; the stage lays out up to 8 a side). Turn order by Speed on a turn meter;
5 AP a turn (plus class and potion bonuses) for a weapon attack (2 AP, unarmed 1, off-hand attacks with two one-handed
weapons), a spell (GM7), an item (a potion 1 AP, a poison thrown, a trap placed, an ingredient eaten by an Assimilator),
a skill (GM8), Guard or Evade (2 AP: ×1.5 Armor or Evasion and ×0.5 the other until the next turn), Meditate (4 AP),
Run (1 AP) or End turn; optional 0-AP reactions. Task 12's twelve statuses and twelve reactions work both ways. Victory
opens the rewards window (EXP, silver, items); defeat carries the party to the nearest settlement (from GM4). A battle
in progress is saved and resumed (GM5-2). The battle screen: the animated 3D stage (figures in formation, the clips,
projectiles, effects, floating numbers, status icons, the turn-order column, log toasts with a pinnable history, turn
and outcome banners, a Speed-up button; no classic card view, GM5-1), the action bar, the battle settings (pace, speed,
animations), Dev Mode's combat setup.

**What the old game has.**
- `combat-engine.js` (114 lines, pure, `CombatRules`): `nextTurn` (counters fill by Speed to 1,000), damage = power ×
  crit × (1 − resistance %) × 100 / (100 + 2 × Armor), at least 1 (spells ignore Armor); hit chance Accuracy /
  (Accuracy + Evasion), ranged attacks against half Evasion; crit chance 100 × (1 − e^(−rating/100)) at most 99 %, with
  momentum (`critMisses`); the crit multiplier 1.25 + bonus, at most 1.75; trap damage, rune reduction, resources, the
  trap limit, EXP curves, Meditate (20 % of max Mana + 0.5 MND + 0.2 LCK) and escape (50 + 0.5 SPD + 0.2 LCK − 0.4 × the
  fastest enemy's SPD, at least 5 %).
- `combat.js` (7,041 lines) without the parts other milestones take: actor values (1–480: `withActor`, `values`,
  `defense`, natural armour, AP, restrictions, Ki, loadouts, `setHp`); healing, artifact effects in battle (553–680),
  `applyCombatDamage` (barriers, death saves, Second Chance, Tough-Out), equipment reactions, timed effects (490–1073);
  the turn loop, defeat, `finish`, loot and EXP (1231–1700; loot 1386–1600); actions and damage (1700–2956:
  resistances, traps, `hurt` 2110–2270, on-hit effects, `strike` 2612–2743, the unique weapons' hits 2456–2533);
  effects, items, poisons, ingredients, stances, Meditate, Run (3917–4860 less `cast` and `useSkill`); the AI's
  forecasts and candidates (4859–6078 less the profiles); rendering (6079–6341); loading, `validateEnemy` (6375–6496),
  the Dev setup, `startRoster` with Empowered, Sparkling and Limitless scaling (6342–6693); `restore` (6694–6759). GM7
  takes `cast` and the summons, GM8 `useSkill`, GM13 the phases and cutscene hooks (1074–1230), GM13, GM14 and GM16 the
  boss mechanics (2957–3916) and the AI profiles (5850–6007).
- `combat-ai.js` (130, pure, `CombatAI`: bounded memory, `intent`, `rank`); "previews never spend resources, change
  state, or roll RNG".
- `battle-stage.js` (666: `FORMATIONS` for 1–8 a side, depth, the queue of beats, `whenIdle`), the generic parts of
  `battle-effects.js` (563: projectiles, hit sparks, items and potions, stances, Meditate, skills, masterwork
  activations; the element palettes go with GM7), `settings.js`'s battle settings, the "Animated battlefield" and
  "Combat cards" blocks of `styles.css` (3022–3506).
- Screens 16–21 (combat setup, the stage view, the classic view, the action picker, the reaction prompt, the rewards);
  capture `game-combat`. Checks: the combat, enemies and lifecycle suites (`combat-performance.cjs`, 530 AI cases;
  `combat-lifecycle-performance.cjs` and its fixture) and the battle checks, run with the stage off
  (`BattleStage.enabled = () => false`) and a second copy of `combat.js` with its internals exposed.

**What the engine provides.** `Scene` (`SceneView` with `Rate` as the battle pace, `Actor`s on nodes), `Animation`
(state machines, clip events as awaitable markers: a hit landing, a bow's release), `Render3D` (`Particles`, particle
effect records at `models/effects/<name>`), `Audio` (`SoundEffects`, `Actor.Sounds`), the UI's Web Animations and event
loop for the banners, toasts and the AI's waits (`Docs/Scripting.md`).

**What is new.** Task 12's element statuses and reactions (`Docs/Port-Tasks/12_Spell_Rework/Element-Statuses.md`):
Exposed, Burning, Soaked, Cracked, Off-Balance, Shocked, Chilled/Frozen, Blessed, Hexed, Rooted, Withered, Bleeding;
Resonance, Melt, Steam, Topple, Wildfire, Electrocute, Flash Freeze, Purify, Devour, Overgrowth, Exsanguinate, Blood
Harvest; each spell's own chance and duration (from GM7), working both ways; "how each looks and sounds in battle is
made in the port". Spells never crit (SP20); bosses can't be defeated outright by instant death (SP46). The effect
interpreter is built here for every effect type the old game's battle reads, so GM7 and GM8 add only the types their
drafts mark "(new)".

**Port task 15, Weather (GP-10).** A battle in the open starts in the weather where it starts (indoors and underground
none, unless the place gives its own, WX17), and every event's battle effects apply to every combatant (WX4), designed properly here, asked and approved (the list's are examples only, WX12); a saved
battle keeps its weather. Control Weather's override in battle is GM7's.

**A requirement from GM2's clips (the manager, 2026-11-18; `Docs/Game/Hero.md`, "Decisions"):** `evade` has no root
motion; the battle moves the figure back between the markers `leap` and `land` (0.85 m in the pictures the user approved:
"i want the character to fully jump back") and brings it back afterwards. With it the stance loops laid over the arms
(GM2-P21, a bone mask: "Engine items the port will meet") and a figure placed with its soles on the ground, its clips'
hips scaled by its legs (GM2-P22, done before GM2 step 11).
**The art.** The battle camera (the fixed orthographic side view) and formations in 3D; the humanoid clips at work
through a battle state machine (the lunge without root motion, hurt, death); particle effects for hits, criticals,
misses, projectiles (arrows, bolts, thrown flasks), Guard and Evade, Meditate, fleeing, drinking, traps set and sprung,
masterwork activations; the twelve statuses on the figures and their icons, the twelve reaction bursts (GM5-3); the
floating numbers, target marker, banners and turn list in the UI. What isn't combat's aspect shows as stand-ins until
its milestone: the regional stages (GM10; a plain test stage meanwhile), enemies (GM9), the potion and trap models
(GM6). No new rig family; the effects are particle records, their positions checked against Blender (their motion "not
checked against Blender", `Docs/Scene.md`, Status, step 5) and their look by the user's eye.

**How it is checked.** `CombatRules` and `CombatAI` in Node; the rest of the rules through the test client with
`Math.random` stubbed, every rule of the old battle checks mirrored, on actors that exist in both games (without
classes, or with effect types both share), since the old classes and spells are not ported (GP-1). The AI: its forecasts
never change state or roll (a rule with its own test), its cost per decision measured against the old suites' 530 cases.
The battle screen's UI against `game-combat` (3D masked). Not checkable against the
old game: the statuses' looks (new) and the 3D stage (Blender and the user).

**Depends on / needed by.** Depends on GM2 (actors, clips), GM3 (weapons, armour, artifacts, `armCharacter`) and GM4
(the settlement a defeat carries the party to; the weather a battle starts in, task 15). Needed by GM6 (its consumables' battle rules) and every milestone with
a fight: GM7–GM16.

**Weight: XL.** About 5,000 of `combat.js`'s lines, `combat-engine.js` 114, `combat-ai.js` 130, `battle-stage.js` 666
and part of `battle-effects.js`; 24 new status and reaction rules; the battle's effects.

**Design doc:** `Docs/Game/Combat.md` (2026-12-23). It corrects this section: there is no classic view (GM5-1); the effects are 126 kinds as records by now, not 96, and the rest of `combat.js`'s rules can be run in Node.

**Decisions for GM5 (the user, 2026-12-23, the question tool, a cloud session, on the user's go for GM5; GP-6).** The four
questions of this plan and a detail round on the old battle's faults and the weather. In full, with the options not taken,
in `Docs/Game/Combat.md`, "Decisions". Forty-nine of the fifty-six are the recommended option (GM5-16 to GM5-56 came
from the steps, the same day).
- GM5-1 **The battle views, not the recommendation: the 3D stage only.** The classic card view and its setting aren't
  ported; the written history stays as the stage's log.
- GM5-2 **A battle on save or close:** saved and resumed.
- GM5-3 **Statuses and reactions:** on the figure and as icons, each reaction its own burst and sound, approved from
  renders first.
- GM5-4 **Battle sounds:** the full set.
- GM5-5 **Battle bonuses reach held weapons too.**
- GM5-6 **Effects that did less than their text are made true to it.**
- GM5-7 **One rule for every death.**
- GM5-8 **The longer stun and the bigger barrier stay.**
- GM5-9 **Splash damage counts the attacker's bonuses once.**
- GM5-10 **Actions that do nothing, not the recommendation: allowed,** as in the old game.
- GM5-11 **Changing equipment, not the recommendation: not during a battle.**
- GM5-12 **The enemies' judgement is repaired.**
- GM5-13 **The weather in battle:** as drafted.
- GM5-14 **The log in correct English.**
- GM5-15 **Attribute points can't be spent during a battle** either.
- GM5-16 **"3 turns" are three whole turns** of whoever bears the effect, for poisons, potions, spells and skills alike.
- GM5-17 **The list of the next turns knows what is certain** (a fall, a stun defied), never what chance may do.
- GM5-18 **The Bloodmoon Chalice drinks from all its bearer's weapon and spell damage,** splashes and second strikes too.
- GM5-19 **A greyed-out action says why in a tooltip.** GM5-20 **Greater Hellish Rebuke's question looks like the other pickers.**
  GM5-21 **A victory without loot has one "Continue".**
- GM5-22 **Only what cures everything gives waiting Action Points back** (Panacea, Purging Elixir). GM5-23 **Two traps of the same kind on
  one bearer, not the recommendation: both wait** and go off one after the other. GM5-24 **Immunity holds against Tripwire and
  Gravity Well too.** GM5-25 **A Purging Elixir given to an ally** protects through their next turn; its text says so.
- GM5-26 **A battle is won the moment the last enemy falls:** no burn or poison takes effect after it. GM5-27 **Afterwards each hero's true EXP
  is shown,** their own bonus in it. GM5-28 **A drop certain at the first kill** counts as had when you take the loot.
- GM5-29 to GM5-44 **The elements' statuses and reactions, sixteen edges of the approved list:** blessings are never kept off by a resistance; one Rooted
  hero doesn't hold the party; a thawed one can't be Chilled through its next real turn; shares count the HP a hit really cost; a felled
  target's reaction still happens; the bleeding Exsanguinate deals heals nobody (not the recommendation).
- GM5-45 to GM5-54 **The battle's screen:** short reasons on grey buttons, "Locked during a battle" on every control, the hero is "You", a line of EXP each;
  after an escape or defeat a window with "Continue" and enemies who go on while the sheet is open, up to the player's turn (both not the
  recommendation); then "Return to combat" pulses and says "Your turn".
- GM5-55, GM5-56 A fallen enemy falls, lies there for a moment and fades out, heroes stay lying; the Bloodmoon Chalice drinks from Exsanguinate too.

- GM5-57 to GM5-121 **The questions of the night, answered on 2026-12-24** (a page with all of them): as built, except sixteen. An enemy goes by its name in the log, not "Enemy 1"
  (GM5-97, replaces GM5-14's example), and its healing has numbers (GM5-102); mannequins until GM9 (GM5-94); a pure side view (GM5-86); in a crowd only the names that matter (GM5-87);
  "Victory" for 1.4 s (GM5-91); a clip for somebody raised (GM5-92); a Sparkling enemy glows (GM5-93); the enemies' faces the other way (GM5-95; since GM5-124 both sides'); "Mira's turn" (GM5-69); a grey button names
  the class or skill (GM5-74); enemies without spells never drink Mana (GM5-78); World Saver's shield ends with its hero (GM5-61); a running skill can be stopped, free (GM5-62); a guard's
  knock (GM5-116) and the traps by kind (GM5-117) are heard.
- GM5-105 **A battle's looks: A, drawn.** GM5-112 **Its 33 sounds: the recommended one each.**
- GM5-122 to GM5-138 **From what the answers changed and the statuses' looks (2026-12-24):** as built, except that both sides' faces in the turn list look as they stand on the stage (GM5-124) and everybody of one name is numbered (GM5-133).
- GM5-139 to GM5-191 **Everything still open, answered on 2026-12-25:** all looks of blows, shots, traps and masterworks as shown; who is raised gets up with a clip and a golden light, a spear in both hands thrusts once the real weapons are in the hands;
  Shocked and Topple take 2 Action Points (GM5-156), Steam deals the fire's rest at once (GM5-157), a Mana Storm +30 % with one spell in twenty failing (GM5-158), a Blizzard 5 % of Speed and Dexterity (GM5-170). Not the recommendation: called-up
  weather lasts for the turns it has left when its caller falls (GM5-153), and the log tells its end (GM5-155); the save keeps the log's last 20 lines (GM5-147); what a gone mod had given is taken away (GM5-150); the weather's tooltip says for how
  long, not who (GM5-177).

**Open questions for the user.** None. What the answers change: `Docs/Game/Combat.md`, "Decisions".

## GM6 Towns: the shops, the Apothecary and resting

**What the player gets.** In every settlement (11 castle cities, 16 towns, and the three new regions' towns that GM4
makes, GP-9): the **Blacksmith** (forged weapons and
non-clothing armour at the hero's level, castle 9 pieces with 5 weapons, town 6 with 3; regional masterwork offers such
as Bloody Mary in Ravenwatch for 5 Blood Crystals; buying weapons and armour; Reforge), the **Tailor** (clothing, castle
6, town 4; Reforge), the **General Store** (consumables, traps and Camping Supplies, castle 8 kinds, town 5, 3–6 or 2–4
of each; the horse carriage once, 50,000 silver) and the **Apothecary** (Potions: the Health and Mana pairs of the
hero's band and below always, plus random potions and poisons, castle 8, town 5; Ingredients: every common one and 5 or
3 of the region's rarer ones; Brewing in a cauldron with three ingredient boxes, known recipes only, free but for the
ingredients; Recipes: three unknown ones at 10× the potion's price; Sell). Selling pays half the price, never more than
the shop's own; "sell all copies" and "sell all non-favourites". Stock is made per settlement when first opened in a
12-game-hour window (GM6-3; the old game's 6) and saved. Reforging: a piece's two secondary parts replaced by any shop-made part up to the main
part's rarity, 3 × the rarity price per changed part, from the pack, equipped or on a companion. Resting in a
settlement (10 hours; 25 silver in a castle city, 15 in a town) and camping (8 hours, Camping Supplies). Each shop is a
full-window room lit by its fires, lamps and windows by day, dusk or night, the same room every visit to a settlement
(as finished pictures, GM6-1; in the old game the light never changed, by a fault).

**What the old game has.** `shop.js` (562: `Shop`, `ShopLayout`; the shop sizes `SMITH`, `TAILOR`, `GENERAL`, `TOWER`,
`SHOPS`, `HEARTH` at 11–30; `STOCK_VERSION` 26; `CARRIAGE_ART`), `shop-engine.js` (98, pure, `ShopRules`: the wallet,
the sale price, level bands (≤15 common and tiers 1–2, ≤30 uncommon and 3–4, ≤60 rare and 5–6, ≤90 epic and 7–8, else
legendary and 9–10, Tier 10 weighted 0.1), rarity and tier weights, the refresh window), `reforge.js` (153: the anvil)
and `forge-engine.js`'s reforge rules (1787–1873), `apothecary.js` (383: `Apothecary`, `Alchemy`, the cauldron),
`alchemy-data.js` (429: 56 ingredients at 8–65, 15 common, 18 uncommon, 13 rare, 6 epic, 4 legendary; 62 recipes at
67–130, 10 Health and Mana, 40 potions, 12 poisons, three ingredients each; 2 starting recipes; the forage tables at
134–249 go with GM10; ingredient drops per enemy at 251–413 and the bosses' at 415–428), `alchemy-engine.js` (240,
`AlchemyRules`, pure but window-only), `objects/consumables.json` (71: 50 potions, 12 poisons, 8 traps, Camping
Supplies), and the seven interiors of `scene-banners.js` (`armsHall`, `countrySmithy`, `grandEmporium`,
`countryStore`, `tailorShop`, `apothecaryHall`, `apothecaryShop`; full window 1280 × 900, region materials, seeded per
settlement, three stacked layers). Screens 31 and 33; capture `game-shop` (its stock seeded with mulberry32 `0x5eed` in
`Reference/game-capture.js`). Checks: `shop-rework-browser.js` (9 entries, 121 mutations), `potion-rework-browser.js`
(12 entries, 97 mutations); `shop` and `trap` fail on the old code too ("Cross-cutting", "The old game's checks: the
known failures …"). The rooms' layout rule: faces and counters in y ≈ 130–360 above the panels, emitted fire and
light drawn over everything (`../old-game/Docs/Notes.md`).

**What the engine provides.** The UI; `surface` views and scenes for the rooms (one white sun per view; light sources
"as layered glowing shells with their halo as geometry", as M10's stage made them; glow from emission); the GM2 figures
for the people in the rooms; the long-list limit ("Engine items the port will meet").

**What is new.** Task 3's Tailor's shop, the reforge anvil and the five newer traps' looks (Tripwire, Smoke Trap, Frost
Glyph, Weighted Net, Gravity Well); task 9's two Apothecary rooms ("sharing an apothecary look, grand and modest"), the
cauldron and its animation, and the icons of the 40 potions, 12 poisons and 56 ingredients ("each potion, poison and
ingredient its own"); task 8's carriage drawing. All placeholder in the old game, all made new here.

**The art.** Seven interiors (Blacksmith castle and town, General Store castle and town, the Tailor, the Apothecary
castle and town) in region materials (oak, granite, moss, sandstone, redrock, limestone), seeded per settlement, lit by
the time of day, with their people; the anvil; the cauldron; 50 potions and 12 poisons; 56 ingredients; 8 traps;
Camping Supplies; the carriage; the General Store's goods. Blender script families: `interiors` (a room kit: masonry,
timber, floors, furniture, fires, lamps, the people's places), `flasks` (potions and poisons by tier shape and effect
colour, as the old `potionArt`), `ingredients` (by kind: cap, mineral, fang, feather, scale, liquid, seed or berry,
bark, clay, flower, leaf, as the old `ingredientArt`), `goods`, `traps`, and `vehicles` from GM4. Each room checked
against Blender's render of the same stage (`ReferenceLimits.DetailedStage`) and approved by the user.

**How it is checked.** `ShopRules` in Node; stock, recipes and brewing through the test client (`AlchemyRules` is
window-only) with seeded draws; the two task checks rule by rule; the shop window against `game-shop`, the Apothecary
against a capture added to `Reference/game-capture.js`, the rooms masked. Potions, poisons and traps in battle use
GM5's rules with this content. Not checkable against the old game: the rooms and items in 3D.

**Depends on / needed by.** Depends on GM3 (stock, reforging), GM4 (settlements, the clock's windows), GM5 (consumables
in battle). Needed by GM7 (the tower's window reuses the shop's layout), GM8 (the counts of items reforged and potions
brewed), GM10 (foraging's ingredients), GM11 (Collect quests), GM13 (the Storm Reliquary and Hearth Home's forge reuse
the shop window), GM16 (the materials' reforge discount).

**Weight: XL.** About 2,300 old lines and the shared room kit of `scene-banners.js` (1,418); seven interiors; about 130
item models from a few script families.

**Decisions for GM6 (the user, 2026-12-23, the question tool, a cloud session, on the user's go for GM6: "Take 2 more agents
and start with GM6 while GM5 works").** This plan's two questions and a detail round on the old towns' faults. In full, with
the options not taken, in `Docs/Game/Towns.md`, "Decisions". Of the forty-four all but four are the recommended option (GM6-16 to GM6-45
came from the steps and a review, the same day).
- GM6-1 **The rooms, not the recommendation: finished pictures** per room and time of day, without motion (since GM6-115 fire, steam and light are to move).
- GM6-2 **Town sounds:** the full set (coins, anvil, cauldron, door).
- GM6-3 **New goods, the user's own answer: every 12 hours, not 6, and an open shop changes at once with a message.**
- GM6-4 **A brewed potion, not the recommendation: straight into the pack.**
- GM6-5 **A shop never pays more than you would pay** for such a piece at the cheapest place.
- GM6-6 **Earning by brewing stays.**
- GM6-7 **One rule for questions before a sale:** a favourite, and "Sell all" with something rare or better in it.
- GM6-8 **Camping Supplies are always in the General Store.**
- GM6-9 **Too poor to rest:** the button stays, off, with the reason.
- GM6-10 **Equal pieces on the anvil:** the worn one and the spare apart.
- GM6-11 **Every paid reforge counts** as an item reforged.
- GM6-12 **The three cure potions say "only in battle".**
- GM6-13 **Potions outside battle follow the battle's rules.**
- GM6-14 **The Apothecary says the true number** of the region's rarer ingredients.
- GM6-16 **Whom nothing can heal isn't healed by rest or camp either,** hero and companion alike.
- GM6-17 **An artifact a settlement offers** (a mod's) lies on the Blacksmith's rack. GM6-18 **Camping Supplies stand last.**
- GM6-19 **Two alike worn at once are told apart by the hand** on the anvil. GM6-20 **A cheaper part shows the saving and the whole
  price.** GM6-21 **Worn pieces come first.**
- GM6-22 **The Apothecary's new texts** as step A6 wrote them. GM6-23 **The Triage Pouch: "Healing you receive +10%",** without "in battle".
  GM6-24 **The Apothecary says the true number of recipes** she has that the hero doesn't know.
- GM6-25 to GM6-27 **The shop window's texts:** "New goods have arrived."; the header counts down in whole hours (not the
  recommendation: the old line with the time); the question before a single favourite.
- GM6-28 **The General Store has 7 of the 8 traps in a castle city, 4 in a town.** GM6-29 **The pack shows what a sale really pays.**
- GM6-30 **A masterwork sells for up to its full price.** GM6-31 **A percent loses no Silver.** GM6-37 **Shop discounts count for recipes.**
- GM6-32 to GM6-36 **Faults of the old windows:** an artifact's picture once, the Apothecary's details move on, a part's card whole, a
  reforge names the changed parts, the cauldron keeps its room.
- GM6-38 to GM6-41 **Mods:** a second recipe of the same ingredients is refused, `lootOnly` works, a potion for the party heals all of it
  outside a battle too, an offer needs an amount. GM6-42 **An eaten ingredient's words name all it heals.**
- GM6-43 **"Sell all non-favorites" says on the button why it is off.** GM6-44 **The shops' lines for one or no goods left.** GM6-45 **The room above
  a shop in a tiny window** is decided with its pictures.
- GM6-46 to GM6-67 **The questions of the night, answered on 2026-12-24** (a page with all of them): as built, except nine. The texts say "Accuracy", not "hit chance" (GM6-64); "Consumable ·
  Potion" (GM6-65); a button that turns off under a still pointer shows its reason only after it has moved (GM6-66); no capitals in the countdown (GM6-67); a brewed potion appears over the pot
  (GM6-48); "Total 7 Gold · 20 Silver" (GM6-52); a piece that keeps its name shows its changed parts (GM6-55); a Use that would do nothing is faint and says why (GM6-62); drinking from the pack
  has a cork and a gulp (GM6-63).
- GM6-68 to GM6-73 **The towns' sounds:** the recommended ones; the door on entering and leaving; two sounds for buying and selling; the forge's sound for a reforge; a page for a recipe learnt
  (the last four not the recommendation).
- GM6-74 to GM6-79 **Words in rows and details (2026-12-24):** a word is said once (GM6-74), "Trap" and "Supplies" (GM6-75), the same words in the shops as in the pack.
- GM6-15, GM6-45, GM6-80 to GM6-165 **Everything still open, answered on 2026-12-25:** all flasks, ingredients and traps as shown; three pictures of each room (GM6-15) in four families of materials (GM6-111; which region has which: GM6-157); list and details
  side by side in the smallest window (GM6-45); fire, sparks, steam and lanterns move (GM6-115). Not the recommendation: **each time of day has a scene of its own in every room** (GM6-110, GM6-116 to GM6-118, GM6-130 to GM6-133; the scenes: GM6-164); the
  cauldron simmers all the time (GM6-122), armour stands on a stand beside the anvil (GM6-125), "Shop animations" is a setting of its own (GM6-123, GM6-165); a rest always says "HP and Mana fully restored." (GM6-95), the arrival nothing of the
  price (GM6-97); a mod's picture has at most 16 million pixels (GM6-160).

**Open questions for the user.** None. What the answers change: `Docs/Game/Towns.md`, "Decisions".

## GM7 Spells and magic: the spell book, Spell Augmentation and the Magic Towers

**What the player gets.** The spell book (known spells, filtered by Damage and Support, details, Use outside battle for
healing and the like); casting in battle (3 AP unless the spell or a class says otherwise; spells ignore Armor and never
crit, SP20); summoned creatures fighting beside the party; a spell's tier needing character level (tier − 1) × 10; the
Tier 10 spells' animations. In each castle city a **Magic Tower** (6 forged staffs and wands, 12 spells with a 10 %
chance of one up to 10 levels early, all 24 runes, rune fitting at 25 % of the rune's price in a magic circle, removal
of all runes at 3 × their price with the runes returned, selling), and on Mirrormere's island the **Institute of Magic**
(Institute staffs, wands and clothing at 15 % off, Doctor's Orders for 30 Platinum, 12 spells at 20 % off, fitting and
removal at 20 % off, a caster anvil, no runes). **Spell Augmentation** at both (full price at a tower, 25 % off at the
Institute; the Storm Reliquary's in GM13 and the Spellweaver's from the spell book in GM8): a hero raises a spell's
attributes in ranks on the element's magic circle.

**What the old game has.** `app.js` 2218–2812 (parsing, values: `calculateSpellValue` at 2323, base power plus a primary
and a secondary stat times their ratios, then modifiers from classes, artifacts, the weapon and allies; costs:
`calculateSpellManaCost`, `calculateSpellActionPoints`; labels; the spell book; loading); `combat.js` `cast`
(4262–4413), `applyEffects` (4069–4256), `summonFriendly` (2896–2956), weather control, Lament's second target;
`magic-tower.js` (473: venues `tower` and `institute`, seven menus between them, the rune circle);
`tier10-cinematics.js` (90: 12 vignettes, one per element's Tier 10 spell, 1.9 s, not blocking, no skip); the element
parts of `battle-effects.js` (its 13 palettes, element colours at 9–23); the tower's room (`towerSanctum`, which the
Institute borrows as a placeholder). `objects/spells.json`: 388 spells (Basic 34; Lightning, Dark, Nature 33; Fire,
Water, Earth, Wind, Holy, Blood, Death 32; Ice 31; tiers 1–10: 49/50/51/50/55/37/36/24/24/12; 257 Damage, 131 Support;
29 summon spells; 38 effect types; `requiredCasterEnemyId`, `seasonVariants`). Screens 5, 6, 23 and 32; capture
`game-spellbook`.

**What the engine provides.** `Scene` sequences (a vignette is a sequence marked non-blocking, M10-3), particles, glow,
`SoundEffects`, the UI; the game binds the vignette's play and its suppression under the combat-animations setting
(M10-3).

**What is new.** Task 12 whole but its classes (`Docs/Port-Tasks/12_Spell_Rework/`, 29 files, all approved, SP1–SP69):
the 381 reworked learnable spells (`Batch-01-Basic.md` to `Batch-12-Blood.md`: 33, 31, 32, 31, 32, 31, 31, 32, 32, 32,
32, 32 by element), the 168 new ones (`New-01-Basic.md` to `New-12-Blood.md`, 14 per element, Basic included), the 7
boss and enemy-only spells unchanged (SP4: War Horn, Call the Storm, Thunderbolt of Talos, Stonecrust, Wheel of the
Year, Vulcanic Charge, Summon Imp Retinue): 556 spell records; the four new summons (Basic's Mana Golem and Wind's Storm
Roc, new creatures; Nature's Dryad and Death's Wraith on existing ones; SP34, SP48); every element keeping a summon and
a Dragonbreath spell (SP33); the 28 spells borrowing another element's status (SP60, SP61); Spell Augmentation
(`Spell-Augmentation.md`: up to 5 ranks per attribute and 10 per spell, SP10; one common attribute list, SP14; summons'
own Vitality, Might and Speed, SP26; the k-th rank costs k × 10 % of the spell's tower price, a reset refunds half,
SP13; the ranks saved per hero and per companion, the enemies' in their definitions, §10); the power curve every spell
follows (SP17–SP22); the 140 "(new)" marks across the folder. The Augmentation menu's look as SP25 gives it. The Tier 10
animations reworked (SP47, the form GM7-2). The Institute's own room (task 3, R1).

**Port task 15, Weather (GP-10).** Control Weather offers every event of the shared set, retuned to GM5's weather
effects, overriding the natural weather for its 15 turns (WX4, WX6), and is castable on the map, setting the weather
around the hero for a few game hours (its reach and length drafted and approved), Stormwake's rain included (WX10, WX15;
`12_Spell_Rework/Batch-05-Wind.md`'s note, which also has its description rewritten for the 23 events and the map
cast). The map cast and its end are saved, a save version of this milestone. A Magic Tower in each of the new regions'
castle cities (GM4-9b).

**The art.** The spells' effects for 12 elements (GM7-1); the 12 Tier 10 animations; the Augmentation menu (SP25: an
empty circle with one open slot, two lists, the player's spells and the companions'; a lit-up magic circle per element
with a small animation and a sound, a symbol for offensive, summon and defensive spells, a spot per attribute, an
upgraded spot visibly reinforced): 12 circles; the rune fitting circle; the tower's sanctum and the Institute's room
(script family `interiors`). The summoned creatures' models are GM9's (the nine old summon creatures and the two new
ones show as stand-ins until then). Effects are particle records; the Tier 10 animations and rooms are checked against
Blender and approved by the user.

**How it is checked.** The 7 unchanged spells exactly against the old game; the value, cost and AP formulas against the
old game's on the old records, where the rework keeps the formula, with the drafts' numbers as the reference for each
reworked and new spell; casting and summoning through the test client for the rules the rework keeps; the spell book
against `game-spellbook` (its list differing by content), the tower against a capture added to
`Reference/game-capture.js`. Not checkable against the old game: Augmentation, the new spells and the 28 borrowings
(drafts only), the effects and the Tier 10 animations (Blender and the user).

**Depends on / needed by.** Depends on GM3 (casters, runes), GM4 (the map and the weather fronts the map cast
overrides; the new regions' castle cities, GM4-9b), GM5 (casting rules, statuses, the weather in battle), GM6 (the shop
window, the towns). Needed by GM8 (class spell choices, the Spellweaver and the Ritual Caster), GM9 (enemies' spells and their
augmentations, SP16), GM11 (companions learn spells at a tower), GM13 (the Storm Reliquary).

**Weight: XL.** About 2,000 old lines; 556 spell records from 25 draft files; the Augmentation system; 140 "(new)"
marks; effects for 12 elements, 12 Tier 10 animations, 12 circles, 2 rooms.

**To keep in mind (GM5 and GM6, 2026-12-24).** Whoever knows a spell counts Mana again when they choose, Mana potions with it (GM5-78; the old measure is in `Docs/Game/Combat.md`, "Step A10", seams).
One old spell text says "hit chance" where it changes Accuracy (`objects/spells.json` line 1846): by GM6-64 it says Accuracy if its rule is one of Accuracy. A staff's cheaper parts show a saving, seen for the first time then (GM6-52).

**Questions for the user, all answered (2026-12-25): the recommendation each time.**
- GM7-1 **The spells' effects:** (a) one effect design per element and kind (offensive, support, summon), varied by
  tier and by target count, as the old game's element templates [recommended]; (b) each of the 549 spells an effect of
  its own.
- GM7-2 **The Tier 10 animations** (SP47, "the port reworks the Tier 10 spell animations"): (a) short 3D vignettes over
  the battle (about 2 s, not blocking, no skip), one per element's Tier 10 spell, as the old game's [recommended:
  faithful in timing, remade in 3D]; (b) full cutscenes, letterboxed and skippable, like the boss intros.
- GM7-3 **Spell sounds** (GM1-6): (a) a cast and an impact sound per element and kind, varied by tier
  [recommended]; (b) a sound per spell.

## GM8 Classes: the 256

**What the player gets.** A class point each level up to 100 (none under Limitless); the Classes window (the classes
whose requirements are met and the hero's own, their details, the class information tab for classes the hooded man told
of, GM11); buying a class level when its requirements are met (character level, other classes' levels and an "other"
condition: known spells, kills of a race, distance travelled, items sold, traps used, flawless victories, potions
brewed …); each level's permanent effects, passive or skill; skills used from the Skills window or in battle, limited
per combat or per day (reset at a new game day); class spell choices and bound familiars; the Passives window; rarity
colours, none, blue, purple, gold and the new red. Respecs at the Church of Talos come with GM13.

**What the old game has.** `app.js` 562–1057 (`addClassEffect` at 686–937 folding class effects,
`calculateClassEffects`), 2813–2925 (loading the 130 files listed in `CLASS_FILES`, 17–149), 4738–5516 (requirements,
`otherClassRequirementMet` with 41 kinds, descriptions, the class spell choice, `applyClassLevelRewards`,
`changeClassLevel`), 5517–5750 (daily abilities, the skills and passives windows); `combat.js` `useSkill` (4572–4805)
and the passives' triggers throughout. `classes/*.json`: 130 files, 738 class levels, 142 skills (cooldowns: combat 82,
daily 54, none 4, item 2), 127 passives, maximum levels 1–10, 260 distinct `type` strings (139 of them inside `effects`
lists); they stay as they are (C32 (1), C23) and are the reference for every feature task 10 keeps ("the old beside the
remade" in the features file). Screens 9–12; captures `game-classes`, `game-skills`, `game-passives`.

**What GM5 made for it (step A8, 2026-12-24).** The effect kinds are records in `Statventure.Game.Data/Classes/` and `Effects/`:
passives, skills, triggers, conditions, with the battle's side of each; `OldClasses.cs` in the game's tests shows every old class written
in them, and `Docs/Game/Combat.md`, "Step A8", lists what of a battle the drafts still need (twelve families) and what GM8 hands over.

**What the engine provides.** The `classes/` mount (above the packs, below the mods; Q2); loose records (a `.json` whose
object starts with `"$types"`, `Packs/LooseRecord.cs`; the old files don't); M9's Q27 ("the class record and loader
come at port time"), Q31 (the files renamed under the path rule, `Black Knight.json` → `black-knight.json`) and Q29 (an
old name would fail the mount); `Publish.cs` to copy `classes/` beside the game with the listings and a `cover` line in
`licenses.txt` (`Docs/Packaging.md`, "No `classes/`"). The engine's own `LooseRecordTests` keep reading the old game's
`classes/Black Knight.json`.

**What is new.** Task 10's drafts in `Docs/Port-Tasks/10_Class_Rework/` (`Class-Rework-Draft.md`, 1,831 lines: identity,
levels, requirements, rarity; `Class-Rework-Features.md`, 4,388 lines: the features level by level), holding **256
classes** (259 with port task 15's three, designed at this milestone's start, GM8-4): task 10's 170 (the 130 current, each reviewed, and 40 new), task 11's 3 (Wildheart, Deepcaller, Peakwarden),
task 12's 2 (Spellweaver, Ritual Caster), task 13's 79, task 14's 2 (Dungeon Delver, Throwing Specialist); 252 for
players (Raid Boss, Beast, Great Beast and Monster are enemy-only); rarity 164 without a colour, 66 blue, 18 purple, 6
gold, 2 red (Unreality, Limitbreaker). Their rules: one passive and one skill per class with the listed exceptions (C21,
C24–C27), the passive or skill at the last level, requirements and skills within a turn's 5 AP (C28). The 282 "(new)"
marks (about 133 in task 10's part, 4 in task 12's, 136 in task 13's, 9 in task 14's). The new counts: task 10's (days
in a row without entering a town, caravan trips, regions entered, items reforged, runes fitted, information bought,
Search quests …), task 13's 22 counts, 3 requirement kinds (stats within a quarter of the lowest, no artifacts equipped,
the outlaws group) and the Moonfang key item (a 1 % drop from a wolf defeated at night, used up on acquisition, NC17),
task 14's 2 counts (different dungeons finished, throwing items thrown). C32's duties (1), every class added, and (2),
every class inspected (its findings asked as they come); duty (3) is GM17's. A requirement or feature that needs a later
system is built with that system and listed there: Sparkling defeats and the Moonfang (GM9), the guild's counts and
class information (GM11), Great Hunts completed (GM14), the Limitbreaker (GM15), the dungeons' classes (GM16).

**Port task 15, Weather (GP-10).** Three more classes, named with their identities by the user (WX11): Forecast,
Cloudstrider and Natural Disaster (Cloudstrider at its top level and Botanomancer levels); their levels, requirements,
rarity and features asked at this milestone's start (GM8-4), so the drafts hold 259 classes, 255 for players
(`10_Class_Rework/Class-Rework-Draft.md`, its last section).

**The art.** The red rarity's look (GM8-2); the skills' battle effects (the `skill` clip with an effect per kind, as
the old `battle-effects.js`'s skills); the creatures classes call up are GM9's models.

**How it is checked.** Requirement kinds and effect types the old classes share through the test client, the old class
files as fixtures (a level's effect on the sheet, a skill's in battle); every feature of the 256 (259 with task 15's) against its draft's
text, a test per feature; the class windows against `game-classes`, `game-skills` and `game-passives` (the rows
differing by content). Not checkable against the old game: the 126 new classes (129 with task 15's) and every changed feature (drafts only).

**Depends on / needed by.** Depends on GM2, GM5, GM7 (spell choices, Augmentation for the Spellweaver, rituals), GM4 and
GM6 (the counts of caravans, regions, reforging, potions). Needed by GM9 (enemies' class levels, C2), GM11 (companions'
classes, the hooded man), GM13 (respecs), GM15 (Limitless class rules), GM17.

**Weight: XL.** About 1,900 old lines of class code; 256 classes from 6,219 lines of drafts (259 with task 15's); 282 new mechanics; the
counts and kinds.

**Open questions for the user.**
- GM8-1 **The class files' format** (classes stay `.json`, 2026-10-16; the record comes at port time, Q27): (a) the
  engine's record JSON (`$types`, camelCase), one file per class in `classes/` named by the path rule (Q31), editable in
  the editor and by hand [recommended: one format for every record, checked at load as the editor checks it]; (b) the
  old game's file shape, read by a loader of its own.
- GM8-2 **The red rarity's look** (C16, "still to ask"; Unreality and the Limitbreaker): (a) a still red gem tag and red
  name, like the blue, purple and gold [recommended: consistent]; (b) red with a moving wave, like the Exotic rarity;
  (c) a few designs shown as captures to choose from.
- GM8-3 **The drafts' numbers** ("proposals to tune when built", `10_Class_Rework/README.md`): (a) built as drafted and
  tuned in GM17 by simulation, each change approved [recommended: one balance pass with every system in]; (b) tuned per
  class while it is built, each change approved.
- GM8-4 **Port task 15's three weather classes** (WX11, the user, 2026-11-20: named with their identities, designed at
  GM8's start): Forecast's, Cloudstrider's and Natural Disaster's levels, requirements (Natural Disaster's: Cloudstrider
  at its top level and how many Botanomancer levels) and rarity, then their features level by level, drafted under
  task 10's rules and approved, as task 14's two were (DG75–DG78).

## GM9 The bestiary: every enemy revamped and modelled

**What the player gets.** Every enemy kind met in the regions (136), the summoned creatures (9 old, 2 new) and the
Earth Spirit if kept (GM9-3), revamped for the reworked classes and spells, each with its own 3D model in its family,
with every enemy kind the later milestones place: task 14's dungeon-only types and the three new regions' new types
(GP-9, GM9-6);
Empowered enemies (guild targets, artifact guardians: ×1.3 attributes) and Sparkling ones (0.1 % each, 2 % for a Cull
target; ×1.4 attributes, double HP, 11× EXP, masterwork rolls of 70 % and 5 %) that visibly shine; enemies' gear forged
when they spawn (one level below to three above theirs), dropping at 40 % (not uniques); their ingredient drops.

**What the old game has.** `enemies/*.json` (174 files and `index.json`, each a character record `{ format:
"stat-fick-enemy", version: 1, id, name, level, raceId, classLevels, stats, inventory, equipment, knownSpells, … }`;
optional `drops` (70 files), `naturalWeapon` (58), `element` and `resistances` (55), `activeSkills`, `permanentBonuses`,
`maxHpPercent`, `baseArmor`, `aiProfile` (18) …; ids made from names, `<slug>-level-<n>`, with `formerNames`); by race:
elemental 28, dragon 22, undead 20, human 11, demon 9, troll 8, wolf, orc, harpy, giant and goblin 7 each, merfolk 6,
griffon and dryad 5, impid and devil 4, bear, lizardman, treant, lamia and satyr 3, siren and dark elf 1. `combat.js`
`loadEnemies`, `validateEnemy` (6375–6496: checks, and shared drops: Noble Hero and the Hexbane Coat for non-boss
demons, devils and undead, the Shadow Crystal for all, the Vial of Dragonblood for dragons), `armEnemy` with
`ForgeRules.armCharacter`, `startRoster`. `sprite-catalog.js` `ENEMIES` (199–507, one entry per file from helper
presets), `sprite-creatures.js` (648: `K.quadruped`, `K.griffon`, `K.dragon`, `K.wisp`, `K.core`) and the enemy parts of
`sprite-humanoid.js`: of the 174 sprites 116 are on the humanoid rig and 58 on creature rigs (dragon 22, wisp 13, wolf
8, griffon 6, bear 4, other quadrupeds 3, core 2). `alchemy-data.js`'s ingredient drops per enemy. Checks: the enemies
suite (every enemy spawned), `new-areas-browser.js` (7 entries, 64 mutations), the Sparkling rules of
`new-masterworks-browser.js`. GM9 takes 146 of the 174 files: the 28 that come with their bosses (12 bosses, 12
retinue files, Juila's 4 season spirits) are GM13's, GM14's and GM16's.

**What the engine provides.** The humanoid rig family (GM2); the clip sets per family (`Docs/Animation.md`, "Clip set":
quadrupeds idle, bite or pounce, horn charge, hurt, stumble, stunned, death, victory; griffon and dragon the same and a
wing attack; wisp and core idle, attack pulse, hurt, death); the rule that the first model of each rig family is
approved first (Decisions for M7).

**What is new.** The general enemy revamp, drafted and approved here (GM9-1, GM9-2): every enemy's classes (C2; the 73
classes the old enemies name all exist reworked, C11), spells and their augmentations (SP16: "stronger and later enemies
more"; weavings if the revamp gives an enemy the Spellweaver), stats and gear. Task 6's six Rift enemies remade
(Corrupted Bog Troll 47, Corrupted Mire Stalker 50, Corrupted Mossback Lamia 53, Abyssal Imp 46, Rift Fiend 50, Abyss
Witch 54: "the corrupted creatures recognisably their marsh kin, corrupted as Alder Vale's are, and the demons and the
rift their own", N4). Task 5's Sparkling look ("Sparkling enemies that visibly shine": the gold text on the encounter
screen, the glow and motes over the figure, the gold name and card). Task 12's Mana Golem (Level 18, about 200 HP) and
Storm Roc (Level 50, about 600 HP), "made by the port with its look and stats". Task 14's dungeon-only enemy types,
"drafted at port time with the general enemy revamp" (DG9): types of their own for each dungeon's theme (goblins up to
Level 46 where today's stop at 17, water and earth elementals, demons and impids, devils, undead, harpies above Level 46
(DG57), vampires, dragons), drafted here with the rest and placed in the stages' pools by GM16. The three new regions'
new types on GM4's identities (GP-9, GM9-6). The bar: as detailed as the cutscene scenes.

**The art.** The creature rig families quadruped, griffon, dragon and wisp (the core family with GM14), each's first
model approved by the user before the rest; the humanoid rig extended for the enemy races (goblin, orc, troll, giant,
devil, impid, undead, satyr, dryad, lamia, harpy, treant, the elementals in their body materials, humans, lizardmen,
merfolk, sirens): lower bodies (goat legs, bird legs, fish and snake tails, floating robes, roots), wing-arms, branches,
tails, wings; every enemy's model and variants (GM9-4), the dungeon-only and new regions' types included, so each
family is made in one pass; the Sparkling shine; their gear from GM3. (Since GM2's detail round, 2026-11-15: the
humanoid family's figures are heroic in proportion with stylised faces and mitten hands, Q1, Q2, and a look is a parameter
set of parts, `Docs/Game/Hero.md`; whether the humanoid enemies' looks are built from the same parts and sets is GM9's to
ask.) Script families: `humanoid` (extended),
`quadruped`, `griffon`, `dragon`, `wisp`. About 146 enemies and 2 creatures, and the new types their drafts give,
checked against Blender and approved per family.

**How it is checked.** The fields the revamp keeps against the old files exactly; spawning (`startRoster`; `armEnemy`
through `ForgeRules.armCharacter` in Node); `validateEnemy`'s checks as the enemy kind's `[Check]` (G4, G5); the AI's
cost per decision with the real enemies against the old enemies suite; each enemy's difficulty by simulation (GM9-2).
Not checkable against the old game: the revamped content (drafts) and the models (Blender and the user).

**Depends on / needed by.** Depends on GM2 (the humanoid rig), GM3 (gear), GM4 (the new regions' identities,
GP-9), GM5, GM7 and GM8 (C2, SP16). Needed by GM10 (the tables name them), GM11 (hunts, artifact guardians),
GM13 and GM14 (retinues on its families; the bosses revamped by its rules), GM16 (the
dungeon-only types in the stages' pools).

**Weight: XL.** About 1,300 old lines (loading and validation 350, `sprite-creatures.js` 648, the catalogue's 309) but
the largest content and art body: about 148 enemies drafted, approved, built and modelled, with the dungeon-only and
new regions' types (their count set by the drafts); four new rig families.

**Open questions for the user.**
- GM9-1 **How the revamp is drafted:** (a) by family (race), a sample of a few enemies first, then batches, each
  approved, every enemy keeping its name, level, place and identity [recommended: as tasks 10, 12 and 13 were drafted];
  (b) region by region; (c) all at once.
- GM9-2 **The revamp's difficulty target:** (a) each enemy about as hard against a hero of its level as in the old game,
  measured by simulation (as SP8 measured every enemy against plain heroes for the spells) [recommended]; (b) set freely
  by the drafts and checked in GM17.
- GM9-3 **The Earth Spirit** (Level 14; in `enemyLevels` but in no table and no summon, so never met): (a) left out
  [recommended: unused in the old game]; (b) placed in a zone's table by the revamp.
- GM9-4 **Enemy variants** (juvenile and adult, corrupted, the elemental dragons' colours): (a) shared models per kind
  with their own parts and palettes, as the old catalogue's presets [recommended]; (b) each enemy a model of its own.
- GM9-5 **Creature sounds** (GM1-6): (a) a voice per family (growl, screech, hiss, rattle) on attack,
  hurt and death [recommended]; (b) none.
- GM9-6 (was GM12-2, moved by GP-9) **New enemy types for the three new regions:** (a) where a region's identity (GM4's
  approved drafts) needs them, drafted by the revamp's rules (task 8 section 3 allows "new enemy types if needed")
  [recommended]; (b) existing enemy types only.

## GM10 Regions in battle: encounters, foraging and battle stages

**What the player gets.** While travelling, an encounter roll every 126 travel minutes at the zone's chance (0 in towns
and on roads; 15–62 % elsewhere), less when the hero is 10 or 20 levels above the zone (70 % or 40 %); a prompt showing
the enemies (Sparkling ones marked) with Fight or Run (a pre-fight escape with +25 %); the group's level near the hero's
within the zone's range (weights 72/14/2 by distance); Force encounter (not Dev Mode's: shown in an encounter area or
for a rematch, `map.js` 582–584; corrected 2026-11-13). Foraging on the map (an hour, 45 % to
find something from the zone's table, rivers adding two, then the zone's encounter roll; not in towns, on roads or at
sites, P11; the old game's "Forage off" in the uncharted regions is replaced by the new regions' tables, GP-9). Each battle on its region's and zone's stage, by day, dusk or night, with its
weather, and the region's battle theme (`combat@<region>`). From here a new hero meets revamped enemies on the map.

**What the old game has.** `encounter-engine.js` (1,023, pure, `EncounterRules`: 1–904 data, `enemyLevels`,
`dragonElements`, `animalFamilies` and the 17 regions' chances, profiles and tables; 905–1023 rules, `select`,
`generate`, `generateIncluding`, `encounterChance`, `roll`, `enemiesForZone`): 89 zone tables and 567 groups, empty rule
sets for the three uncharted regions; the flow in `map.js` (`presentTravelEncounter`, `renderEncounterPrompt`,
`startPendingEncounter`, `runFromPendingEncounter`, `forage`); `alchemy-data.js`'s forage tables (`FORAGE` 134–247,
`RIVER` 249); `battle-scenery.js` (303: 33 biomes `BIOMES` 12–46, a biome per region `REGION_BASE` 48–53 and per zone
`ZONES` 54–71, 1600 × 600 layered scenes, seeded, time of day, clouds, rain, snow, embers, fireflies; "still the bright
original scenery", never ink-restyled, `../old-game/Docs/Notes.md`). Screen 28 (the encounter prompt).

**What the engine provides.** Stages from glTF (`model` 2, cameras and one sun; `export_stage`), particles for weather,
the soundtrack's 17 regional battle arrangements in `audio.pak`.

**What is new.** The 33 biome stages in 3D (the 2026-10-16 decision: battles on a 3D stage built in Blender), and the
three new regions' stages, encounter tables and forage tables, their count set by GM4's drafts (GP-9).

**Port task 15, Weather (GP-10).** Every stage shows the weather the battle starts in, each of the 23 events with its
particles and light, instead of the old biomes' fixed rain, snow, sand and embers; if GM10-2 is answered (a), its
ambience takes in the weather's.

**The art.** 33 battle stages (and the three new regions', GP-9) with their town and road variants, seeded per region and zone, by day, dusk and night,
with ambient weather as particles. Script family `battle-stages` (a kit per biome: ground, middle, far hills, sky,
foreground). Each stage against Blender's render (`ReferenceLimits.DetailedStage`) and approved by the user.

**How it is checked.** `EncounterRules` in Node, exhaustively over the tables with seeded draws; foraging through the
test client (`AlchemyRules` is window-only); the encounter prompt against a capture added to
`Reference/game-capture.js`. Not checkable against the old game: the stages.

**Depends on / needed by.** Depends on GM4, GM5, GM6 (ingredients), GM9. Needed by GM11 (Cull, Search, Escort fights
and Collect). The three new regions' encounter and forage tables and battle stages are made here with the rest, and
their battle arrangements (written in GM4, GM4-10) wired (GP-9; the tables on GM4's drafts and GM9's types, the old game's empty rule sets and P11's "Forage off"
replaced).

**Weight: L.** About 1,650 old lines; 33 stages and the new regions'.

**Open questions for the user.**
- GM10-1 **The stages' colours:** (a) the ink look with the stages' colours muted as the figures' are (the old
  `K.tone`), since the old backgrounds were never restyled [recommended: one look for figures and stages]; (b) the old
  scenery's bright colours kept. (Since GM2-3 and GM2-8, 2026-11-15: the figures don't take the old `K.tone` but the
  game's new look, its colours, light, lines and hatching chosen in GM2; (a) is to be asked as "the stages in the
  figures' new look".)
- GM10-2 **Ambient sound on the stages** (GM1-6): (a) a quiet ambience per biome (wind, rain, birds,
  surf, embers) [recommended]; (b) none, the battle theme only.
- **To keep in mind (GM5-133, 2026-12-24):** whoever makes an encounter gives its enemies their plain names, several of one name too: the battle numbers them itself ("Bandit 1", "Bandit 2"), with whoever is
  called later. With numbers of its own they would be different names: no "×3" in the log's first line, and one called later would be "Bandit" beside "Bandit 1".

## GM11 Companions and the Adventurers Guild

**What the player gets.** Up to three companions, hired at a guild's tavern for Reputation (they arrive at the region's
level with one melee forged weapon and one body armour, every point unspent and no class) or made from a character file
(at most 10 MB, renamed on import); each with a full sheet in the Companions window (attributes, resources, classes,
passives, skills, spells learned at a Magic Tower for coin, class spell choices, equipment taken from and returned to
the hero's pack); commanded by the player in battle; levelling with the battle's EXP, regenerating with the clock,
resting with the hero, following the hero's Limitless switch; dismissing one returns its gear. The guild in 15 halls
(the 11 castle cities and Cairnrest, Lastlight, Amberpost and Emberhaven): the room is the menu. The **bulletin board**
(a daily board of castle 4 and town 3 standard quests, +1 with the Bounty Broker, and a Great Hunt when one is eligible,
GM14), the **counter** (hand in finished quests for silver and Reputation; Deliver letters), the **tavern** (recruits:
castle 5, town 2; 30 + 2 × level + 25 per companion already hired, in Reputation), the **hooded man** in castle guilds
(a class's requirements or an item's sources for 65 Reputation each; no red class while the hero is Level 99 or lower,
NC7), **artifacts** (70 Reputation to have an Empowered enemy guard a chosen artifact in the region, once per 7 days),
**trophies** (completed Great Hunts, rematch markers). One standard quest and one Great Hunt at a time; the Quests card
on the map (J) shows both and lets you give up. Quest types and their reward factors: Hunt 1.8, Cull 1.55, Deliver 1.35,
Search 1.2, Escort 1.1 (planned ambushes 80/10/10 for 0/1/2), Travel 1.0, Collect (paid like one of the lower four by
the ingredient's rarity); the quest's level is the hero's held to the guild region's range.

**What the old game has.** `companions.js` (508: the roster and sheet, import, `makeOffer(s)` with name lists for 9
races at 74–121, `allowedSlots`, `spellPriceFor`, `restoreAll`), `companion-sheet-details.js` (252); `guild.js` (1,069:
`regionalZones` 44–145, the Great Hunt list 148–225 for GM14, boards, accept, give up, hand in, objectives on the map,
Cull areas, `adjustEncounter`, `onBattleFinished`, `onTravel` for Escort, the room's spots, the docked panels, the
Quests card, `classInformation`), `guild-quest-engine.js` (194, pure: `TYPES`, `FACTORS`, `OFFERS`, `RECRUITS`, `CULL`,
`SEARCH`, `AMBUSH`, `AMBUSH_GROUPS`, adjacency over roads and boats, trip minutes), `guild-information-engine.js` (96,
pure: offered classes and items, enemy locations, drop chances); the rooms `guildHall` and `guildTown` in
`scene-banners.js` (placeholders); the state in `worldState.guild`. Screens 13, 14, 30, 37; capture `game-companions`.
Checks: `guild-rework-browser.js` (17 entries, 94 mutations, the 94th unable to differ); `settings-companions` (stale:
it looks for "Hit chance", now "Accuracy"), `runCompanionImportChecks` (flaky), `adventure-improvements` (two entries
fail, one intermittent: "Cross-cutting"). Not covered by an old check: Run keeping its normal chance in Search and
Escort fights, the reward note's fade (`../old-game/Docs/Notes.md`).

**What the engine provides.** The actor record and sheet (GM2, GM8) for the companion sheet; character files
(`CharacterFile.Import<T>`, the save's JSON form, M9); the map's overlay for markers and areas (GM4); picking on a
`surface` for the room's clickable objects (`View3D.Pick`, `SurfaceViews.Pick`).

**What is new.** Task 2's two rooms remade "fully as the detailed illustrations the task asks for" (`2_Guild.txt`
sections 10, 17, 18: a large, elaborate castle-city hall and a modest, compact town guild that visibly differ), keeping
G21 (the guild on the left, the bulletin board beside the counter and its clerk; the tavern on the right with a hearth,
a table of adventurers and, in castle cities only, the hooded man alone at a corner table; trophies on the back wall),
G22 (the room above a panel docked along the bottom) and G23 (every object clickable, a candle-gold outline glow and its
name on hover or keyboard focus). NC7. The hooded man's class information for 256 classes (259 with task 15's) (the old rule leaving out
classes above Level 100, `playerClasses`, except the Limitbreaker from Level 100, NC7). The class requirements counted
here (information bought, Search quests, Escort quests and the like, GM8). The companions' Augmentation ranks (task 12).

**The art.** The two guild rooms (script family `interiors`, with clickable objects named as nodes), the recruits as
GM2's figures (since GM2-1, GM2-6 and GM2's detail round, 2026-11-15, a look is the maker's parameter set from its parts,
not one of four; how a recruit's look is made from the same parts, a roll, a preset or another rule in place of the old
random look, `companions.js` 161–162, is GM11's to ask), the quest markers, Cull circle, Search spots and Escort ambushes on the map, the reward note.

**How it is checked.** `GuildQuestRules` and `GuildInformationRules` in Node; the guild's flows through the test client
and `guild-rework-browser.js` rule by rule; the Companions window against `game-companions`, the guild's panels against
captures added to `Reference/game-capture.js` (the room masked); the room against Blender and the user's approval.

**Depends on / needed by.** Depends on GM4 (routes, markers), GM6 (Collect), GM8 (classes, information), GM9 and GM10
(hunts, Cull, Search, Escort fights). The three new regions' guild services and quests are made here with
the rest (GP-9). Needed by GM13 and GM14 (parties for the
bosses' simulations; Great Hunts offered and their trophies), GM15 (companions under Limitless), GM16 (Delve,
Ravenwatch's quest, Collect counting dungeon finds, DG71).

**Weight: L.** About 2,100 old lines; two detailed interiors.

**Open questions for the user.**
- GM11-1 **Commanding companions:** (a) the player commands every companion, as the old game [recommended: faithful];
  (b) also an option to let the AI command a companion.
- GM11-2 **A companion from a character file:** (a) kept, with the port's own character files (the new format; old
  files are not read) [recommended: the feature stays as M9 kept character files]; (b) dropped.

## GM12 The three new regions (dissolved)

**Dissolved by GP-9 (the user, 2026-11-20).** The three regions are designed and built as far as the map goes by GM4,
and filled in by GM6 (their towns' shops), GM9 (their enemy types), GM10 (their encounters, forage, stages and battle
arrangements) and GM11 (their guild services and quests). Its questions moved: GM12-1 to GM4-9, GM12-3 to GM4-10,
GM12-2 to GM9-6. The facts below are kept for those milestones.

**What the player gets.** Three regions where the old game has empty, walkable "Uncharted land": the rocky highlands
(`uncharted-highlands`, origin (2484, −56) in continent units: east of the Alder Vale, south of the Sunward Coast; the
continent's one rocky region, W20; draft 6's label band 15–30), the steppe (`uncharted-steppe`, (672, 1644): south of
the Alder Vale, east of Stormwake; 20–35) and the west-coast delta (`uncharted-delta`, (−4296, 5422): below the
Verdigris Jungle, above Duskpine, west of the Saffron Expanse; 50–65); each with a name, an identity, terrain, a level
band, towns, roads and connections, enemies, encounters, forage, music and battle stages, "fully implemented rather than
serving as empty filler" (task 8, section 3). The bands are only the draft's proposals (`8_Map_Rework/README.md`).

**What the old game has.** The three as ground only (`uncharted: true`; no settlements, roads, exits, sites or
encounters; the header "Uncharted land"; the last region's music kept, W28; Forage off, P11); their places in
`continent-engine.js`'s `ORIGINS` and the baked land.

**What the engine provides.** Everything GM4, GM6, GM9, GM10 and GM11 built.

**What is new.** Everything (W27), within what decisions already fix: task 14's harpy dungeon is in the rocky highlands
at Levels 50–56 "whatever band the region is given" (DG65); the carriage may cross the uncharted land (W33); forage
tables needed (P11).

**The art.** (Superseded by GP-9: written when GM4-4 was open; now GM4 makes their terrain, settlements on the map and
two themes each, GM9 their new enemy types' models, GM6 and GM7 their rooms, GM10 their battle stages.) Their terrain if
GM4-4 left it here; their towns (map models and rooms from the kits); their new enemy types' models (made in GM9 when
GM4-4 is (a), here otherwise; GM12-2); their battle stages; two themes each (GM12-3).

**How it is checked.** Their rules are the ported ones (GM4, GM10, GM11), checked with this content; the content
against its approved drafts; models and stages against Blender; music against Chromium renders of the composer and by
ear.

**Depends on / needed by.** Depends on GM4, GM6, GM9, GM10, GM11. Needed by GM16 (the harpy dungeon).

**Weight: L.** No old code; three regions' drafts and their art (the size follows the drafts).

**Its questions, moved by GP-9** (as they were written; asked now as GM4-9, GM9-6 and GM4-10).
- GM12-1 **How the regions are made:** (a) drafted by the port region by region (name, identity, terrain, band, towns,
  roads, enemies, encounters, forage, music) and approved, as task 14's content is (DG2) [recommended]; (b) the user
  gives the names and identities first, the port drafts the rest.
- GM12-2 **New enemy types** (asked with GM9's questions instead if GM4-4 is (a), since GM9 drafts them then): (a)
  where a region's identity needs them, drafted by the revamp's rules (task 8 section 3 allows "new enemy types if
  needed") [recommended]; (b) existing enemy types only.
- GM12-3 **Their music:** (a) a region theme and a battle arrangement each, written in the composer's notation and
  approved by ear [recommended: every region has its own]; (b) the neighbours' themes reused.

## GM13 The Church of Talos and Hearth Home, and the boss machinery

**What the player gets.** The **Church of Talos** in the Stormwake Hills: challenge Tankina, Disciple of Talos (Level
44, with two Apostles of Talos; Gorthok the Thunder Boar joins in her second phase; her gathering storm fed by lightning
spells); once she has fallen, Respec Classes and Respec Stats (12,000 silver each; fulfilled "other" requirements stay
fulfilled) and the **Storm Reliquary** (6 Church of Talos lightning staffs and wands, 8 lightning spells with a 10 %
chance of one over-tier, the Stormhide Cuirass always on offer for 20 Platinum; Spell Augmentation at 10 % off, 40 % on
Lightning and Wind, SP24). **Hearth Home** on Cinder Isle's volcano: challenge Ornn, God of the Forge (Level 48, with
his Vulcanic Ram at the anvil; his reforging tempers spoiled by damage); once he has fallen, the forge: Hearthforge
weapons (5) and armour (4) at 10 % off, buying nothing, and the only anvil that reforges masterworks (15 % off). Both
can be fought again. With them comes the frame of every boss fight after: a badge and an overlay over the field for the
boss's rule; phases at HP thresholds that change names, stats, looks and music and play a scene; an intro once when the
battle starts (never when a saved battle resumes; Skip and Escape end it; none with combat animations off; a still card
under reduced motion), the AI waiting until it ends; the boss's theme.

**What the old game has.** `church-of-talos.js` (294: its window, made by the script, the challenge, the respecs, the
store `#church-store-modal` with two menus), `hearth-home.js` (64), `shop.js`'s `HEARTH`; `combat.js`'s `stormState`
and `reforgeState`; the profiles `tankina`, `talos-apostle`, `ornn`; the scenes `tankina`, `tankina-phase`, `ornn`,
`ornn-phase`; the themes Tankina, Tankina Chosen, Ornn, Forge Erupts; the rooms `stormChapel` (`church`) and Hearth
Home's, which borrows the arms hall (`hearth`, a placeholder); `worldState.defeatedSiteBosses`. Screens 34–36. The
machinery every boss shares: `combat.js` 1074–1230 (phases, `startNextPhase` 1074–1111, `playPhaseIntro`, the cutscene
hooks), the mechanics' turn-start hooks in `advance`, `stageLook` (6130–6163) and the snapshot's badge slots;
`boss-intros.js`'s player and shared scene helpers (`talosScene`, `forgeScene` among them) with the timelines in
`styles.css` 1623–2310; `Combat.musicTheme` (the boss's theme and its phase switches). Balance: each old boss was tuned
with a simulator (`jr-sim.js`, `ju-sim.js`, `ny-sim.js` and others, run by `rt-launch.sh`) kept only on the user's PC in
`~/.cache/stat-fick-build/claude-work/`, with the targets in `../old-game/Docs/Notes.md` (for example Juila prepared at
Level 25 about 47 % wins).

**What the engine provides.** `Docs/Scene.md`'s sequencer (`Sequence` records at `world/cutscenes/<name>`,
`SequencePlayer` with `Skip`, `Blocking`, cues and the reduced variant), the bar for the port's cutscenes
(`Docs/Scene.md`, "How it works", step 7), M10-3 (the game binds skipping and the combat-animations setting), Q20
(`Blocking`, for the game's AI hold); GM6's shop window and anvil; GM7's Augmentation.

**What is new.** The boss machinery and the game's cutscene path, built here first on two bosses with one mechanic and
one phase scene each, so GM14 and GM16 only add bosses; the port's own boss simulator on the engine's rules, running
parties (GM11) against a boss with the old targets (GM13-1). Task 3's Hearth Home room and window (placeholders: "a
plain panel like the Church's"); the two bosses and their retinues revamped by GM9's rules, their Level-100 class sets
drafted with them (applied by GM15); bosses immune to instant death (SP46); Augmentation at the Reliquary (SP24); the
boss clips (their rig's set plus phase change, transform, an intro entrance and their specials, "asked per boss at port
time", Decisions for M7).

**Port task 15, Weather (WX16).** Before Tankina's and Ornn's mechanics are built, each is looked at for the weather
(Tankina's gathering storm fed by lightning spells; Ornn's eruption, beside Heavy Ash and Ashfall) and its integration
asked and approved; whether the Church of Talos's and Hearth Home's fights are in the open, taking the weather (Stormwake's
rain, WX15), or indoors without it is listed and approved here (WX17: outdoors only). The machinery lets a boss's rule read and set
the battle's weather.

**The art.** Tankina (and her chosen look), the Apostles, Gorthok (quadruped), Ornn (and his erupting look), the
Vulcanic Ram (quadruped); the badges and overlays (the storm, the tempers); 4 cutscenes to Ji'ruan's bar (a detailed
stage composed like the old SVG scene, acting clips per cutscene, particles, the card, sound per GM13-2), each approved
through renders before its tests; the storm chapel and Hearth Home's own room; the two site windows (GM13-3). Script
families from GM9, `interiors`, and `cutscene-stages`, which starts here. Checked under `ReferenceLimits.DetailedStage`.

**How it is checked.** The mechanics' rules and the phases against the old game's boss checks (with the revamped numbers
as the reference where they differ); the profiles' rules through the test client on comparable states; the cards against
Chromium captures of the old cards (`make-cutscene-references.sh`, as `JiruanCardTests`); stages, clips and models
against Blender; win rates by simulation (GM13-1); the respecs, the Reliquary and the forge through the test client and
`shop-rework-browser.js`'s Hearth Home rules; the windows against captures added to `Reference/game-capture.js`. Not
checkable against the old game: the 3D scenes, and the balance after the revamp.

**Depends on / needed by.** Depends on GM5, GM6 (the shop window, reforging), GM7 (Augmentation at the Reliquary), GM8
(respecs), GM9 (the retinues' families, the revamp's rules) and GM11 (parties for the simulations). Needed by GM14
(the machinery, the cutscene path, the simulator), GM15 (the class sets) and GM16 (all three, and the reforge of
masterworks with the smithing materials, DG26).

**Weight: XL.** About 360 old lines of the sites, about 300 of their mechanics and profiles and about 250 of the shared
phases, intros and boss music; two bosses, three retinue models, four cutscenes, two rooms; the simulator.

**Open questions for the user.**
- GM13-1 **The bosses' difficulty after the revamp:** (a) the old targets per boss (`../old-game/Docs/Notes.md`),
  measured again by simulation with the revamped classes, spells and bosses [recommended]; (b) new targets set by the
  user per boss.
- GM13-2 **Sound in the cutscenes** (the old ones have none of their own; the proof has three first-guess sounds):
  (a) every cutscene with its own sounds on its events and a music cue, as the proof [recommended]; (b) silent as the
  old game's, the boss's theme only.
- GM13-3 **The site windows** (both plain panels in the old game; Hearth Home's a placeholder): (a) each with an
  illustrated scene of the site above its buttons, in the rooms' look [recommended]; (b) plain panels for both,
  restyled.

## GM14 Bosses and Great Hunts

**What the player gets.** The eight bosses that stay Great Hunts (with Saffron and Ool moving to dungeons, DG33, and
Ornn to Hearth Home since task 3): Great Imp Ji'ruan (Level 18), Juila the Grand Forest Matriarch (22), Nygheir the
Wounded (23), Zik Lun, the armored Hulk (24), the Deep Sea King (32), Gaian, Avatar of the Land (53), Ur-Mat, the False
Dreamer (90), Anatemis, the White Star (100); each offered on a guild's board in its region and fought at a zone marker,
paying 2.4 × and 3 × the Reputation, with rematches from the trophies. Each fight has its rule, shown as a badge and an
overlay: Juila's cycle of seasons and her seasonal spirits; Nygheir's old wounds torn open by criticals; Zik Lun's
warband orders (Charge, Hold the Line, Regroup), war drummer and war horn; the Deep Sea King's royal duel; Gaian's
regrowing heart cores and the Severed state; Ur-Mat's seven dream laws; Anatemis's star trials (Mirror Scales, Sunfall,
Supernova) over three forms. Phases, intros and themes run on GM13's machinery.

**What the old game has.** `combat.js` 2957–3916 (the mechanics' states and turns: `seasonState`, `warbandState`,
`royalDuelState`, `heartCoreState`, `dreamState`, `starState`, `setOpenWounds`/`tearOldWound`; hooks in `advance`,
`endTurn`, `hurt`, `applyCombatDamage`, `logFall`), `AI_PROFILES` (5850–6007; here `jiruan`, `juila`, `juila-court`,
`nygheir`, `deep-sea-king`, `gaian`, `ur-mat`, `anatemis`, `troll-guard`, `zik-lun`: 10 of the 17); the enemy files'
blocks `seasonCycle`, `oldWounds`, `warband`, `royalDuel`, `heartCores` (with Gaian's ally Jungle Core),
`dreamLaws`, `starTrials`; `guild.js` `greatHunts` (148–225: id, enemy, level, region, zone, roster, description);
`boss-intros.js` (716; 12 of its 19 scenes: the intros `jiruan`, `juila`, `nygheir`, `zik-lun`, `deep-sea-king`,
`gaian`, `ur-mat`, `anatemis` and the scenes `nygheir-phase`, `ur-mat-lucid`, `anatemis-golden`, `anatemis-zenith`;
timelines in `styles.css` 1623–2310); the boss themes in `audio.pak` (Ji'ruan; Juila; Nygheir and Nygheir the Scarred;
Zik Lun; Deep Sea King; Gaian and Gaian Severed; Ur-Mat and Lucid Change; Anatemis White, Golden and Zenith). Checks: a
check file per boss among the 49; their balance targets in `../old-game/Docs/Notes.md` (GM13).

**What the engine provides.** GM13's boss machinery, cutscene path and simulator on the engine's sequencer; the proof
(Ji'ruan's intro, test data only: its stage, its clips, the card against Chromium in `JiruanCardTests`).

**What is new.** The eight bosses and their retinues revamped with the general task by GM9's rules (DG33 says it of
Saffron and Ool: "revamped with every enemy in the port"), their Level-100 class sets drafted with them (applied by
GM15); bosses immune to instant death (SP46); the boss clips: "their rig's set plus phase change, transform, an intro
entrance and their specials (asked per boss at port time)" (Decisions for M7), asked as each boss's model is made; the
models at the user's bar (2026-11-05).

**Port task 15, Weather (WX16).** Juila's cycle of seasons is integrated with the weather, asked and approved first;
the Deep Sea King, Gaian and Anatemis's Sunfall are looked at the same way, and any boss whose mechanic could touch the
weather.

**The art.** Eight boss models and their looks (Juila's four seasons, Nygheir scarred, Gaian severed, Ur-Mat lucid,
Anatemis's three forms), their retinues and spirits from the rosters (Jungle Core, the first model of the core family;
Juila's Rime Wolf, Sunhorn Stag, Blossom Sprite and Harvest Wisp …), the mechanic overlays and badges (seasons, orders,
dream laws, star trials), 12 cutscenes to Ji'ruan's bar (a detailed stage composed like the old SVG scene, acting clips
per cutscene, particles, the card, sound per GM13-2), each stage and its clips approved through renders before its
tests. Script families: GM9's rig families, the core family (new here) and GM13's `cutscene-stages`. Checked under
`ReferenceLimits.DetailedStage`.

**How it is checked.** The mechanics' rules against the old game's boss checks (with the revamped numbers as the
reference where they differ); the profiles' rules through the test client on comparable states; the cards against
Chromium captures of the old cards (`make-cutscene-references.sh`, as `JiruanCardTests`); stages, clips and models
against Blender; win rates by GM13's simulator with the targets of GM13-1. Not checkable against the old game: the 3D
scenes, and the balance after the revamp.

**Depends on / needed by.** Depends on GM13 (the machinery, the cutscene path, the simulator), GM11 (the boards that
offer Great Hunts, the trophies, parties), GM9 (the retinues' families, the revamp's rules), GM5, GM7 and GM8. Needed by
GM15 (Anatemis unlocks Limitless) and GM16 (the core family for Ool's Phylactery).

**Weight: XL.** About 600 old lines of mechanics and profiles and 450 of intros; 8 bosses and about 10 retinue models
at the bar, 12 cutscenes.

**Open questions for the user.**
- GM14-1 **Ji'ruan's proof stage** (approved 2026-11-05 with the stand-in figure): (a) reused with the real models
  swapped in and approved again [recommended]; (b) remade from scratch with the others. (Since GM2-8 and GM2's Q11,
  2026-11-15: whichever is chosen, the stage takes the game's new look here, when GM14 uses it; its colours bake today's
  look, `make_models.py` `jr_lit`, so it is exported again in the new one and approved again.)

## GM15 Limitless and the endgame

**What the player gets.** After Anatemis's first defeat a notice announces Limitless and a button appears under the
hero's name. On: Levels to 200 (5 points and +1 to each attribute a level, no class points); enemies below the hero's
level rise to it and every enemy gets +25 % attributes; bosses also gain the class levels of a Level-100 character;
masterwork drops doubled; gear above Level 100 can be worn; the Exotic rarity drops (Fletcher, Tough-Out, Winged Hussar,
Cherubim, Connected Balancer, made with Exium). Off: the hero and the companions are their Level-100 selves (everything
above kept aside), gear above 100 goes into the pack. The sheet's numbers glow in the Exotic wave while it is on. An
Exotic reward for beating Anatemis at Level 200.

**What the old game has.** `limitless-engine.js` (108, pure, `LimitlessRules`: the record `{ unlocked, active, kept,
spent }`, `cap`, `keepAside`/`restore`, `noteSpent`, `scaleEnemy`, `BOSS_CLASSES` at 77–89 for 11 bosses at exactly 100
class levels, L29, `wearable`), `limitless.js` (87); spread: `forge-engine.js` (`MAX_LEVEL` 200, `levelCurve`, Exium,
`EXOTIC_IDS`), `combat.js` (scaling at spawn, doubled drops, `rollExoticExtras`, the Exotics' effects, no EXP at the
cap), `app.js` (caps, level-up, `needs-limitless` borders), `guild-information-engine.js` (odds), `styles.css`
(`.item-rarity-exotic`, `body.is-limitless`, the wave). Screen 15. Check: `limitless-browser.js` (14 entries, 100
mutations).

**What the engine provides.** Nothing special: the rules sit on GM2, GM3, GM5, GM8, GM9 and GM14.

**What is new.** `BOSS_CLASSES` reworked for the new classes (C2: "the bosses' `BOSS_CLASSES` of task 7, L29"): the
sets drafted with each boss's revamp in GM13 and GM14 applied here (Saffron's, Ool's and the new bosses' come with them
in GM16, "drafted with them"); task
13's Limitbreaker (+25 % to all stats while Limitless is on, NC18; red; offered by the hooded man from Level 100, NC7);
the Limitless button and notice, placeholders (L1). Task 14's dungeon enemies scale through the same `scaleEnemy`, and
its Exotic drops like the five (DG36): GM16.

**The art.** The button and the notice (GM15-2); the Exotics' models are GM3's; the wave and the sheet's look while on
are real and kept.

**How it is checked.** `LimitlessRules` in Node; `limitless-browser.js` rule by rule; the reworked `BOSS_CLASSES`
against the sets approved with their bosses.

**Depends on / needed by.** Depends on GM2, GM3, GM5, GM8, GM11, GM13 and GM14 (the class sets; Anatemis). Needed
by GM16.

**Weight: M.** About 200 old lines and their spread; the bosses' class sets redrafted; two UI pieces.

**Open questions for the user.**
- GM15-1 **The moment Limitless unlocks:** (a) the notice, as the old game [recommended: faithful]; (b) a short
  cutscene after Anatemis's first defeat, then the notice.
- GM15-2 **The Limitless button and notice** (placeholders, L1): (a) designed in the game's UI with the Exotic wave as
  their accent, shown as captures for approval [recommended]; (b) the user describes them first.

## GM16 Dungeons

**What the player gets.** Task 14 (`Docs/Port-Tasks/14_Dungeons.txt`, 966 lines; DG1–DG78): twelve dungeons at fixed
places, each an entrance site with a safe radius and an Enter button (DG72), a mandatory warning before entry naming the
case that applies (DG6, DG70), a 3D overview of the dungeon (DG69) with the party moving from stage to stage,
multi-stage battles from designed pools of groups with Empowered elites in later stages and levels rising to the range's
top (DG7, DG8), Camping Supplies between stages (20 % to all, the fallen included, at most one after each cleared stage,
DG11), Run even from the boss with the stage refought (DG13), defeat penalties (without a Delve −75 % money and −50 % of
eligible items, waking at the dungeon at 1 % HP and 0 % Mana; with a Delve −35 % and −10 %, the nearest town;
DG14–DG16), the boss hidden as a silhouette and "???" until met (DG68), unlimited replays (DG17), the Delve quest
(DG18–DG21), Waylight and the Emergency Rope (DG22, DG23), Nocturne Keep's quest from Ravenwatch opening the keep to
non-vampires (DG52, DG55, DG56, DG59, DG60, DG62–DG64, DG66, DG73, DG74), the smithing materials as items that cut a
reforge to them by 75 % (DG26, DG29–DG32), three masterworks and an Exotic, eleven throwing and other consumables in the
General Store (DG39, DG41), a music theme per dungeon (DG34). The dungeons:

| Dungeon | Levels | Stages | Enemies | Boss | Place |
| --- | --- | --- | --- | --- | --- |
| Goblin Cave | 4–8 | 4 | Goblins | Hobgoblin Leader | Alder Vale, Forest |
| River Portal | 10–14 | 5 | Water elementals | Deep Sea Apparition | Stoneveil Foothills, River |
| Abandoned City | 20–24 | 6 | Demons and impids | Imp Lord Ru'manon | Mirrormere Basin, Lake Shore |
| Ruined Castle | 25–30 | 8 | Goblins | Goblin Paladin | Stormwake Hills, Thunder Hills |
| Mountain Portal | 38–40 | 5 | Earth elementals | Great Mountain Mole | Cinder Isle, Lava Fields |
| Ancient Prison Ruin | 42–46 | 9 | Goblins | Goblin King and 2 Goblin Champions | Crimson Divide, Sunscorched Escarpment |
| Great Void Rift | 62–68 | 6 | Demons | Void Lord Firadialin | Bloodstone Coast, Giant Rock Spires |
| Ancient Pyramid | 65–70 | 10 | Devils | Saffron (moved, DG33) | Deep Desert, Pyramid Sanctum |
| Shattered Castle | 74–78 | 8 | Undead | Ool (moved, DG33) | Ancient Battlefield, Silent Westfield |
| the harpy dungeon (named in its draft) | 50–56 | in its draft | Harpies (DG53) | in its draft | the rocky highlands (DG65) |
| Nocturne Keep | 66–70 | in its draft | Vampires (DG52) | a vampire lord (DG58) | Nocturne Keep, Bloodstone Coast |
| the dragon lair (named in its draft) | 85–92 | in its draft | Dragons (DG52) | in its draft | Stoneveil Summit, Cloudbreak Ridge (DG61) |

**What the old game has.** Nothing of the task (DG1); for it: Saffron (Level 66; his infernal sacrifice of his three
Great Devil Servants, protector, reaver and archer; the profiles `saffron` and `devil-servant`; his intro `saffron`) and
Ool (Level 78; his phylactery, he turns to dust and re-forms until it is broken; the Phylactery of Ool and the
Gravebound Legionnaire with him; the profiles `ool` and `grave-guard`; the scenes `ool` and `ool-phylactery`; the themes
Saffron, Ool, Ool Mortal), both Great Hunts until now; what the old game has and lacks for the task (no staged battles,
a defeat costing nothing, Camping Supplies on the map only, the stun rules, the General Store's random stock, goblins
only up to Level 17): `Docs/Engine-Plan.md`, "Decisions for task 14, Dungeons", its opening facts.

**What the engine provides.** Everything built before: the battle (GM5) extended to stages, the 3D renderer for the
overview (DG69), the map's sites (GM4), the dungeon-only enemy types (GM9, DG9), the guild's quest slots (GM11), the
boss machinery, cutscene path and simulator (GM13), the core family (GM14), Limitless (GM15), the reforge (GM6,
GM13).

**What is new.** The whole task, after its port-time drafts are written and approved (DG2; the list in
`Docs/Engine-Plan.md`, "Where task 14 stands (2026-11-12)"): the stages of the nine (61: 4 + 5 + 6 + 8 + 5 + 9 + 6 + 10
+ 8) and of the three extra dungeons, each stage's pool of groups (DG7) from GM9's dungeon-only types and the existing
ones whose level fits (DG9); the three extra dungeons' names and identities; the exact spots on the 3D map (DG5); the
eleven new bosses (the eight the task names counting the Goblin Champion, the keep's vampire lord, the harpy and dragon
bosses: mechanics, intros, themes, models, DG27, DG28, DG58; balanced by simulation on the Great Hunts' curve, DG27;
their drops, DG35; their Level-100 class sets for Limitless); the three masterworks (Great Mountain Mole, Void Lord
Firadialin, Goblin King; their kinds per boss, DG37) and the Exotic (a kind none of the five is, DG38); the eleven
throwing items' numbers (DG43) and the four extra ones (DG39); the smithing materials (which drop where, their Forage
odds and prices, DG29–DG32; the reforge menu's mark for a carried material, DG26); the numbers left open (the Delve
chance per board, DG18; the time a stage and a camp take, DG12; Ravenwatch's quest text and reward, DG55). Saffron and
Ool moved "unchanged" (DG33) and revamped with every enemy; an active Saffron or Ool hunt in the port's own saves
withdrawn with a note. The Dungeon Delver's and Throwing Specialist's two counts (GM8's classes).

**Port task 15, Weather (WX16, WX17).** The dungeon bosses whose mechanics do or could touch the weather are integrated
with it, asked first. Each dungeon's stages are listed as open (taking the weather) or indoors and underground (none,
unless the dungeon gives its own) and approved (WX17: outdoors only). The masterworks and the Exotic follow GM3-6 (the higher the rarity, the more fantasy the look).

**The art.** Twelve 3D overviews (GM16-3); the dungeons' battle stages (GM16-2); eleven new boss models at the bar with
their intros; Saffron, his three servants, Ool, the Phylactery (the core family) and their three scenes; the three
masterworks, the Exotic, the eleven consumables and the material items; the entrances on the map; 23 new themes (12
dungeons, 11 bosses). The dungeon-only enemy types' models are GM9's. Script families from GM3, GM4, GM6, GM9, GM13
(`cutscene-stages`), GM14 (core) and `overviews`.

**How it is checked.** Every DG rule a test with its id; the drafts' content as approved; the new bosses' win rates by
GM13's simulator on the Great Hunts' curve (DG27); models, stages, overviews and cutscenes against Blender after the
user's approval; the themes against Chromium renders of the composer and by ear. Nothing here has an old-game reference
but Saffron's and Ool's rules.

**Depends on / needed by.** Depends on everything before it (GM1–GM15): the task builds on tasks 2, 3, 5, 7, 8, 9, 10
and 13 and on the enemy revamp (`Docs/Port-Tasks/README.md`, "The order"; DG4, DG9, DG26, DG36, DG40, DG65, DG69).
Needed by GM17.

**Weight: XL.** No old code but Saffron's and Ool's; the largest drafted content: 12 dungeons, at least 61 stages, 11
bosses with 14 cutscenes in all (11 intros and Saffron's and Ool's three), 23 themes, about 20 new items and the
materials.

**Open questions for the user.**
- GM16-1 **The order of the work:** (a) one dungeon at a time from draft to art, the Goblin Cave first [recommended: the
  first dungeon shows every system working before the next draft]; (b) every dungeon's draft first, then the building.
- GM16-2 **The dungeons' battle stages:** (a) each dungeon its own stage set, varied from stage to stage
  [recommended]; (b) shared sets by kind (cave, ruin, portal, keep, lair).
- GM16-3 **The overview** (DG69: a 3D scene, the party moving from stage to stage, the task's information over it): (a)
  a diorama of the dungeon's stages seen from above at an angle, the party's marker moving along, the boss's stage dark
  with its silhouette until met [recommended]; (b) a top view like the map's.

## GM17 Balance and the class tests

**What the player gets.** A game whose numbers hold together after the reworks: classes, spells, enemies, bosses, races
and items measured together, and every class feature shown to work.

**What the old game has.** The balance method: simulators of the bosses (on the user's PC, `claude-work/`), the
measurement behind task 12's curve (every enemy spawned against plain heroes of Levels 1–100, SP8), the old suites'
regressions (`../old-game/Docs/Notes.md`, the "Regression" entries).

**What the engine provides.** Headless battles on the port's own rules (GM5 on), which the simulations run on.

**What is new.** C32's duty (3): "after the port, every class feature is tested so that it works as intended (every
level of all 256 classes, passives and skills included)" (259 with task 15's three): each class level taken by a test hero and each passive and
skill exercised in a battle set up for it, a report per class. The balance pass: the class numbers ("proposals to tune
when built"), the race review (GM2-4), zone difficulty by level, the bosses' and dungeons' win rates, item and spell
power on task 12's curve. The user's playtest.

**Port task 15, Weather (GP-10).** The weather's numbers are part of the balance pass: its battle effects, Control
Weather, the weather classes, the travel slowdowns and the climates' frequencies, by simulation, each change approved.

**The art.** None of its own.

**How it is checked.** The simulations and the class tests are themselves checks; each change they lead to goes to the
user (GM17-1) and its milestone's tests.

**Depends on / needed by.** Depends on everything before. Needed by GM18.

**Weight: XL.** 259 classes' levels (from 4,388 lines of features and task 15's three) exercised; the whole game simulated.

**Open questions for the user.**
- GM17-1 **How balance changes are approved:** (a) the simulations report each imbalance with a proposed change, the
  user approving them in batches [recommended]; (b) the user playtests first and names what to change.
- GM17-2 **The playtest build:** (a) the packaged game for Linux and Windows at the start of GM17 [recommended: the
  user plays what will ship]; (b) from the repo on the PC only.

## GM18 The release

**What the player gets.** Stat Fick on Statventure in its downloads: `stat-fick-<v>-linux.tar.gz` and
`stat-fick-<v>-windows.zip` with the game's program, `Statventure.Game.Data.dll` holding every kind, `packs/` (`audio`,
`ui`, `models`, `world`, `data`), `classes/`, `NOTICE.txt` and `licenses/`; the editor's download knowing the game's
kinds; icons for both programs.

**What the old game has.** Its executables (`Stat Fick.AppImage`, `Stat Fick.exe`, not in git); the icon
`objects/stat-fick-icon.svg` and `desktop/icons/`.

**What the engine provides.** M12's pipeline (`Tools/Scripts/publish.sh`, `check-packages.sh`, `end-to-end.sh`,
`release.sh`), the editor (M11) loading the game's data library (M12-9), the version scheme (Q1).

**What is new.** The stand-in removed everywhere (the sandbox as the published game, its `Data/` folder, the stand-in
library); `classes/` in `Publish.cs` and the two listings with its `cover` line (`Docs/Packaging.md`); `models.pak`,
`world.pak` and `data.pak` committed (`Docs/Assets.md`, "Content still to come"); the editor's previews for the game's
kinds; `end-to-end.sh` extended to play (a new hero, a battle, a save and a load, a mod of the game's kinds made in the
editor and loaded in the game); icons with a Windows build or resource step (M12-5); the check that no stand-in visual
is left (GP-3); the Windows check (`Docs/Engine-Plan.md`, "Windows check", items 1–9); the first release on the user's
word (`release.sh`).

**The art.** The two icons (GM18-1).

**How it is checked.** `check-packages.sh` and its self-test, `end-to-end.sh` as extended, the full suite on both
drivers and on Windows.

**Depends on / needed by.** Depends on everything.

**Weight: M.** Scripts and checks; two icons; the Windows run.

**Open questions for the user.**
- GM18-1 **The icons** (M12-5: none until the port's art pass): (a) new icons for the game and the editor made from the
  game's art, shown for approval [recommended]; (b) the old game's icon for the game and a new one for the editor.
- GM18-2 **The editor and the game's kinds:** (a) the generic form for every kind, as M11 built it [recommended: no
  editor code per kind, M11-2]; (b) special views for the largest kinds (classes, enemies, dungeons).

## Cross-cutting

### The data library and the editor

`Statventure.Game.Data` (M12-9, closing G3) holds the game's record kinds and their rules; the game links it, the editor
loads it from the game's folder into its own load context once per run, and the packer references its project by name,
so `pack`, `update`, `extract`, `dump` and git's diff driver know the game's kinds. It ships as one file beside the
game's executable in the game's download only (the editor's download has no copy; a folder counts as a game when it
holds `packs/` and the library), and its version must equal the editor's (`dev` matches `dev`; Q18). GM1 makes it from
the stand-in and changes `GameLibrary.RepoProject`.

Every kind follows "What M11 leaves for the port": a record (`[Record]`, `[Field]`, `[Subtype]`) named as the engine's
kinds are (dotted, lowercase, area first), marked for the editor (`[Kind(display name, folder)]`, `[Help]`, `[Unit]`,
`[Limits]` only for limits the game's own check enforces, a new limit being a question for the user (G4), `[Choices]`,
`[Colour]`, `[Bulk]`, `[References]`), its rules as `[Check]` methods that the game's loaders run too (G4, G5): the old
game's `validateEnemy` and the class checks become `[Check]`s. The kinds arrive with their milestones: GM1 the save
(`save.game`; the character file is its JSON form and `settings.json` isn't a record, corrected 2026-11-13); GM2 races
and the actor record; GM3 the forge's tables (makers, materials, weapon and armour types, caster parts, runes,
masterworks, natural weapons), artifacts, key items; GM4 regions (places, roads, zones, sites), the links between them,
the continent and its land, climates and kinds of weather (GM4-11, GM4-12); GM5 the statuses and reactions; GM6 shop
sizes, consumables, ingredients, recipes; GM7 spells and the Augmentation attributes; GM8 the classes (loose JSON in
`classes/`, GM8-1); GM9 enemies; GM10 encounter and forage tables, battle biomes; GM11 quest types, rewards, recruit
names; GM13 the bosses' phases and mechanics' parameters; GM14 Great Hunts; GM16 dungeons, stages, materials. Which of
the old game's in-script tables become records and which stay code (the AI profiles are code in the old game) is decided
in each milestone's design doc, and asked where it changes what a modder can edit (the asking rule's "data formats").

The packs (Decisions for M9): `data.pak` for the tables, `world.pak` for terrain, map data and cutscenes (GM4: the
regions' records and the land; the baked ground in a pack of its own, `Docs/Game/World.md`, GM4-P14), `models.pak`
for models, clips, state machines, stages and particle effects, `audio.pak` and `ui.pak` as now, `classes/` loose.
Data from the old game is read from it as the music is (`make-music-data.sh` reads the old scripts in Chromium), or from
the pure modules in Node, by a script per kind whose output is committed; content from the drafts is written from the
drafts. The repo's script-made packs switch to `packer update` once an editor-made entry is committed into them (P30).
The editor's views for the game's kinds: GM18-2.

### The save and what goes in it

The old save (`app.js` line 1843) holds: `worldState` (the clock, time speed, region and position, the destination and
route, distances, the caravans opened, a pending encounter, visited regions, defeated site bosses, the guild's
reputation, completed counts, standard quest, Great Hunt, boards, notice, artifact offers and challenge, completed and
avoided hunts, rematches, information bought; the carriage), `shopState` (each visited settlement's stock,
`apothecary:<id>`, `church-of-talos`, `hearth-home`, `institute-of-magic`), `combatState` (a deep copy of a running
battle, every actor's full record), the race, appearance, level, EXP, points, `limitless`, `alchemy` (`known`, `brewed`,
`foraged`, `keenHarvestReady`), the requirement counters (`trapsUsed`, `unarmedAttacks`, `summonSpellsUsed`,
`summonSpellsUsedByElement`, `bloodSupplies`, `itemsSold`, `soloSurvivorVictories`, `multiKillCombats`, `classKills`,
`raceKills`, `classProgress`, `defensiveActionsUsed`, `flawlessVictories`, `enemyCount`), `editingEnabled`, `darkMode`,
HP, Mana, allocations, currencies, permanent bonuses, the inventory (ids, repeated for quantity), favourites, equipment,
known spells, class levels, skill states, up to three companions (each a full record), recruit offers, pending class
spell choices, the stats.

The port's save adds: Spell Augmentation's ranks and weavings per hero and companion (task 12, `Spell-Augmentation.md`
§10); tasks 10, 13 and 14's new counts and the Moonfang; the smithing materials; the dungeon state (the dungeon, its
stage, the stages cleared, bomb stuns used, Waylight, bosses met; the battle and stage resumed on load: "Decisions for
task 14", "Following from the answers"); the weather (task 15, GM4: the weather's seed, from which and the clock the
fronts are calculated, so a reload changes nothing, WX2, GM4's; GM4 also adds the counts of caravan and boat trips; a
Control Weather cast on the map with its end, WX10, GM7's; a battle's weather and its override with the battle, GM5's
and GM7's). It doesn't hold Dev Mode's state or the theme, which are game settings in `settings.json` (GM1-13, GM1-4),
nor the random state (GM1-5). Its form is M9's: a binary versioned record behind the `SVSV` header, named slots with a
`.bak`, a damaged slot set aside and the player asked, written on every request by the background writer. Each milestone
adds its part as a new version with its `Upgrade()` and committed fixtures, so a save made in GM2 loads in GM18 (the
port's own saves are upgraded; the old game's never). No old save's size was ever measured; GM5 measures the save with a
battle in it.

### Dev Mode

The old game turns it on for a new character and saves it with the character; it unlocks editing the attributes,
bonuses and the purse, the EXP form, "Restore to full", the spell and item catalogues, the Combat test screen, levelling
without EXP, another race once one is chosen and the enemy-only races, the appearance step skipped, companions taught any
spell and companion dev tools (Force encounter isn't Dev Mode's; corrected 2026-11-13, `Docs/Game/Foundation.md`). In the
port it is switched in the settings screen and the old ✦ button is disabled (GM1-3), staying as the brand mark, always
lit (Q11 of GM1's detail round); it is off by default and turned on in the settings when wanted (GM1-12), and its state is
kept in `settings.json`, the same for every character, as the theme's is (GM1-13, GM1-4). The tests reach the same
powers through the game's API, not its screens.

### Randomness and seeding

The old game draws gameplay randomness from unseeded `Math.random` (combat rolls, loot, encounters, stock, recruits,
boards); its checks stub `Math.random`. Its art randomness is seeded (interiors per settlement, map noise,
`stableLookVariant`), its music uses mulberry32 (ported in M8), the capture harness seeds the shop's stock with
mulberry32 `0x5eed`. The port draws every gameplay roll from one random service (GM1), seeded per run, its state not
saved (fresh draws on every load, GM1-5); a test seeds it or hands it the exact draws the old check's stub gives, so a
battle can be replayed against the old game's result draw for draw; art keeps its per-object seeds; sound effects vary
from `SoundEffects.Seed` (M8). Nothing reproduces `Math.random` itself. The weather (task 15) is the exception to fresh
draws on load: its fronts come from a weather seed kept in the save, so a reload changes nothing (WX2); GM4 keeps that
seed apart from the random service (`Docs/Game/World.md`, GM4-P8 and GM4-P10). The random service's generator (the
manager, 2026-11-13, GM1-P11): `xoshiro256**` seeded through SplitMix64 from one 64-bit seed, a draw's top 53 bits as a
double in [0, 1).

### The real-time clock

The old clock: `advanceAmbientTime` every 250 ms, 0.5 game minutes a real second idle, 36 travelling at 1× (0.5× to 2×),
stopped by battles and by a hidden page (`map.js` pauses travel on `visibilitychange` and `pagehide`);
`advanceWorldTime` regenerates 5 % of HP and Mana a game hour, resets daily skills and restocks shops. GM4 ports the
clock and the recovery and raises the new day and the 12-hour windows (GM6-3) as events (the skills are GM8's, the stock GM6's),
on the engine's event loop (`SetInterval` with DOMTimer's clamp, `Docs/Scripting.md`), the game listening to the
`visibilitychange` the engine sends for a minimized window (a hidden document is throttled as Chromium throttles it);
GM4-5 asks whether time keeps passing off the map (answered: as the old game). Task 15's weather fronts move and ease on
this clock (GM4), and Stormwake's night rain follows its hours (20:00–05:00, GM4-24). Tests drive the
clock by hand, never by real time (as the script fixtures use 0 ms timers).

### Sound

The music is the engine's already (M8: 55 themes, 34 instruments, 21 percussion voices, 7 rooms in `audio.pak`, approved
by ear on 2026-11-02); the game ports `desiredTheme` (region theme, else `alder-vale`; in battle `combat@<region>` if it
exists, else `combat`; a boss's theme, else `combat`) in GM4 and GM5, and the crossfade in GM4. New themes: two per new
region (GM4-10, was GM12-3) and 23 for the dungeons and their bosses (GM16), written in the composer's notation, checked
against Chromium renders of the old composer (which plays any score) and approved by ear. Task 15's weather gets its
sounds with the map's (GM4-8: rain and thunder for every rain event, wind, sand, hail …, its list GM4-30's) and,
if GM10-2 gives them ambience, the stages' (GM10-2). Sound effects: none in the old game; the port adds them
(2026-11-03); the engine's `SoundEffects` (patches as data at `audio/effects/<name>`, `Actor.Sounds` for clip events,
seeded variation, voice limits of 4 per patch and 32 in all; held, faded and stopped since GM4's step A8).
When and which (GM1-6): each milestone makes its own aspect's sounds, their list asked with its questions and approved
by ear (GM4-8, GM5-4, GM6-2, GM7-3, GM9-5, GM10-2, GM13-2); GM1's own are the interface's, buttons and windows opening
and closing as well as game events (GM1-11): eight, in paper and ink (Q13, Q14 of GM1's detail round), the effects
volume at 60 % on a first start (Q22); no music plays in GM1 (Q15); the first sound the user asked for, a rune slotted,
belongs to GM7's tower. The proof cutscene's three sounds still wait for the user's ear (small task), GM13-2.

### The old game's checks: the known failures and how the test client is reused

The latest regression (`../old-game/Docs/Notes.md`, 2026-11-11: 162 runs, 148 passing): 12 fail on the code before task
11 too, the known ones: `adventure-improvements`' `runMapImprovementChecks` and `runAdventureImprovementsChecks`,
`bloody-mary`, `combat-lifecycle`'s two entries outside its suite, `music`, `newc`, `settings-companions`, `shop`,
`talos-edge`, `trap`, and the combat suite, which stops at `talos-edge`'s legacy bonus-choice assertion; 2 are
intermittent: `adventure-improvements`' `runGreatHuntRewardChecks` (a "reading 'reputation'" error, 3 runs in 4 on the
old code too) and `map-speed` (timing). The causes recorded ("Regression baseline"): `bloody-mary` asserts the removed
40 % crit cap; `settings-companions` looks for "Hit chance", now "Accuracy"; `adventure-improvements` presses S for the
removed Spell Shop; `music`, `newc` and `shop` assert stale UI; `talos-edge` and the combat suite are the Barbarian
failure (level 7 now grants both Strength and Vitality +5 %, so the Church's prompt for older saves that never recorded
the choice is unreachable); `trap` fails too, its cause not recorded; `combat-lifecycle` works only inside its suite;
`coast-lich-bosses`' Ool checks fail about 1 run in 12.

How the port treats them: the old game's code is the reference, not a stale check, so a stale expectation is not
mirrored; the Barbarian's legacy choice concerns old saves, which the port never reads, and the Barbarian is reworked by
task 10; `trap` and the intermittent ones are looked into by the milestone that ports their rules (GM4 for travel speed,
its step C1, GM5 and GM6 for traps, GM11 for the hunt reward), and where the code itself looks wrong the case is asked,
not fixed in silence. The old game is not changed for the port (`../old-game/CLAUDE.md`). The test client is reused as
the port's oracle ("How each step is finished", item 3): one entry at a time with `--script` and `--call`, the stage
off, a second copy of `combat.js` with its internals exposed, the results brought out through the save hook, on the PC
or under Xvfb.

### The game-screen references

The engine's game-screen tests compare with 22 captures (11 states at 1 and 1.65: the sheet, classes, combat,
companions, inventory, map, passives, settings, shop, skills, spell book: `Golden/game-*.png`, `game-ui.json.gz`,
`game-ui@1.65.json.gz`, `Reference/scaled/game-layers@1.json` and `@1.65.json`) and keep their own copy of the
stylesheet (`Tests/Statventure.Tests/Data/Game/styles.css`, 3915 lines), all from the repo's first commit `f45ca7a`. The
old game's `styles.css` is 4184 lines on `main` (`Docs/Engine-Plan.md`'s "At port time" gives 4080, measured on
`a32c5cb` on 2026-11-06, before tasks 7–9 added the rest), and its markup and scripts changed with tasks 2–11. They are
captured again once at GM1's start, the stylesheet copy with them (GM1-1; `make-game-references.sh`, which also copies
the stylesheet, `make-scaled-game-references.sh`, `make-layer-references.sh`; on the PC or under Xvfb). Found on
2026-11-13 (`Docs/Game/Foundation.md`): today's stylesheet doesn't compile in the engine (`@property` at `styles.css` 3726
and `-webkit-text-fill-color` refused, `background-clip: text` ignored), so GM1's step 1a ports those first, and the
capture script needs changes for today's old game (step 1b; `Shop.open` needs a settlement); the old game was frozen
from 2026-11-13 (the user) until the manager's ok of 2026-11-15, the recapture (step 1b) on `main` since 2026-11-14; a
later change to the old game makes these references stale again (captured again as step 1b did). Screens the 11
states don't cover (the race picker, the tower, the Apothecary, the guild's panels, the
encounter prompt, the Church, the Companions picker …) are added to `Reference/game-capture.js` by the milestone that
ports them; `Docs/Compositing-Port.md`, "Next", asks to come back to it when new screens are captured.

### Engine items the port will meet

Each is recorded in `Docs/Engine-Plan.md`, "Small tasks left from earlier milestones", or `Docs/Packaging.md`, Status,
and waits for the user's go, asked when its milestone reaches it:
- "The painter paints every row of a scroll container" (2,021 rows took 109 ms a frame): the inventory (GM3), the shops
  (GM6), the spell book (GM7), the classes (GM8). The user's go: GM3's Q12 (2026-12-04, "Fix it in the engine"), built by
  GM3's step 10 (`Docs/Game/Arms.md`). **Done by GM3 step 10** (2026-12-12; `Docs/Compositing-Port.md`, "What the
  painter paints"): a scroller's contents painted within Blink's cull rect; 2,021 rows 4.14 ms a frame on the GPU.
- "Music switch during a fade-in": the region crossfade (GM4). Checked by GM4's step A2 (2026-12-22): the old game cuts
  too, at about 1 in 14 quanta, and the port at the same ones. **Done by step A8** (2026-12-22, GM4-19): the port always
  fades.
- "A stop for sound effects": GM1-6's sounds (GM1's own don't need it: each ends by itself, `Docs/Game/Foundation.md`).
  **Done by GM4's step A8** (2026-12-22; `Docs/Audio.md`, "Held sounds").
- The CSS today's old stylesheet uses and the engine lacks (`@property`, `-webkit-text-fill-color`, `background-clip:
  text`): GM1's step 1a, before the recapture (found 2026-11-13). Done by step 1a (2026-11-13).
- The 1.65 findings in UI the game uses (control labels a device pixel low, text grayscale in a composited box, beside a
  tall scroller or under a stacking context, a select's padding, a textarea's `line-height`, a positioned box with a
  z-index inside a scroller): the first milestone whose screen meets one (GM1 on). Control labels a device pixel low:
  closed by GM1's engine task of Q34 (2026-11-15, `Docs/Compositing-Port.md`, "Layout units"); the others stay open.
- `flex: 1` with a 0 % basis in a column flexbox of indefinite height (`Docs/Packaging.md`, Status, step 6). Done by
  GM1's step 1b (2026-11-14): a zero percentage stays a percentage.
- "publish fails when the repo is reached through a symlink": GM1's step 2, which owns the build and publish scripts
  (moved from GM18 by the manager, 2026-11-13). Fixed by step 2 (2026-11-13, `Docs/Game/Foundation.md`, Status, step
  2). The "Windows check", items 1–10: GM18 (GM1's step 11 rewrote the items
  the game changed and added item 10, GM1's own).
- The proof's sounds by ear: GM13 (GM13-2); the by-hand checks (a)–(e): GM18 at the latest.
- Found by GM2 step 4a (2026-11-16; `Docs/Game/Hero.md`, Status), for the manager to bring to the user:
  - **The ink's depth allowance** (Q55: the detailed figures' limits approved now, the lines refined after): the ink
    draws a feature edge lying under a covering surface by up to half a pixel (two pixels when the cover is seen nearly
    edge-on) plus 1e-4 of the depth (`ink_edges.frag`, the feature edges' visibility test), about 1.5 to 9 mm at the
    humanoid scenes' scale, where Freestyle hides it. What shows because of it: the hairline's crease, the jaw's
    underside against the neck, lines along the hair's locks, the mail sleeve's seam at the shoulder, more lines on the
    sword, the shield's rim seen edge-on. When it is done, the humanoid scenes are measured again and
    `ReferenceLimits.DetailedFigure` tightened. Before GM5's battle figures at the latest. **Done 2026-11-18** (a worker on
    the branch `gm2-ink-cover`; `Docs/Game/Hero.md`, "How it works", "The ink's cover"; `Docs/Renderer-3D.md`, "Feature
    edges, how they're drawn"): most of those lines were in fact the per-pixel crease rule meeting two pieces of one part
    (a model joined per ink flag; the garments' nodes numbered as the body's), the allowance only the gear's; now each
    sample knows its piece (sheet), an edge under another piece is hidden as Freestyle hides it (within only the cover's
    normal's precision), the crease is drawn only within a piece, and the meshes' silhouettes draw a piece's contour
    lying on another. The limits tightened by the user's Q58 and Q60 (unlike ink 8.3 %; extra lines, missed lines and the
    coverage difference M6's). **What remains:** lines Freestyle judges by a long edge's middle where the engine sees them
    pixel by pixel (the sword's and the shield's from the side: unlike ink 7.6 %; `pose-side`'s fin); another surface
    seen nearly edge-on within about a pixel's depth of an edge (the one case the rule can't hide, `Docs/Renderer-3D.md`);
    and MSAA's edges on the small forms (the shading's stray pixels, unchanged).
  - **Figures in the shadow pass:** with scenery in view every figure is drawn into the sun's 16 maps (sixteen geared
    figures 1.99 ms without a stage, 5.60 ms with one; the first, heavier figures 8.8 ms more): GM5's battle. *GM5 step B2
    (2026-12-23): a third of the draws; the triangles in view stay, so the battle level is what lowers it.*
  - **Skinning once per mesh** instead of once per primitive (the compute passes and the CPU's draw items follow the
    primitives): GM5. *Done by GM5 step B2 (2026-12-23; `Docs/Renderer-3D.md`, "Skinned meshes and shadow maps, what they
    cost").*
  - **A measurement on a real 2016-class card** (the PC's GPU and lavapipe only so far; Decisions for M6's target): GM5.
- Found by GM2 step 5 (2026-11-18; `Docs/Game/Hero.md`, "How it works", step 5), for the manager:
  - **The shadow atlas only where something receives shadows:** a view with no scenery (the sheet's, the carousel's and
    the maker's figure) runs no shadow pass, but every view's render target allocates the 4096² atlas (64 MiB) all the
    same (`RenderTarget3D`): 64 of a portrait view's 76 MiB at 240 × 440. GM2 step 11's live views (GM2-P16's memory).
    *Done by GM2 step 11 (the manager's GM2-P33, 2026-11-20): the atlas made at a view's first shadow pass, and a view's
    renderer disposed with it (its skinning arenas, about 3.7 MiB a figure, had been kept by every view let go).*
  - **`surface` in the engine and in Chromium:** the engine lays it out as a replaced element (a 300 × 150 natural size, its
    children never drawn), Chromium as an unknown inline element; a view's box is sized fully (`display: block`, a width
    and a height) until the two agree. Known, not changed.
- Found by GM2 step 8 (2026-11-17; `Docs/Game/Hero.md`, "How it works", step 8, "Tests", (3) and (4)):
  - **Round 1 px borders on small circles** (the race strip's 28 medallions; Dev Mode's light fixture at 1 was 2,949
    pixels past 12 levels, 0.229 %, against its limit of 2,579). **Done** on 2026-11-18 by GM2's engine task (the branch `gm2-round-borders`;
    `Docs/Compositing-Port.md`, "Thin rounded borders"): Skia's hairline for a ring one device pixel wide, the background
    shrunk under a rounded border, an opaque box's shadow cut a pixel inside it, the radii constrained to the snapped box.
    The strip on the engine's page, light at 1: 2,715 pixels past 12 levels → 11 (step 8's band was 2,746); step 8's own
    comparisons on it (2026-11-19): `races-dev-mode-light` at 1 2,949 → 160, every one of its 30 under the limit. Found beside it, known and not fixed (same section, "Left as they were"): Skia's curve fills
    (the shown medallion's ring of shadow), a translucent border over a fill, a hairline under a 2D scale, SVG strokes under
    a pixel (the corner brackets), focus rings, and **the theme ignoring `color-scheme: dark`** (the game's dark settings and
    dialogs draw their checkboxes light where Chromium draws them dark: about 500 pixels of `settings-mods-dark` at 1).
    **The last done** on 2026-11-22 by GM2's engine task (the branch `gm2-color-scheme`; `Docs/Compositing-Port.md`,
    "Colour schemes"): `color-scheme` honoured as Chromium 152 does, the system colours, `light-dark()`, the user agent's
    colours, the native controls, scrollbars, focus rings and the canvas in the used scheme.
  - **The root scrollbar's thumb** (listed, not fixed): with the page scrolling (the carousel and the maker at 820 × 600, the page 974 px high
    in both, laid out alike) the engine's thumb is about 15 px shorter than Chromium's (`maker-smallest-window-light`:
    3,854 pixels past 12 levels at 1, 0.78 %; 12,784 at 1.65, 0.95 %; all in the scrollbar's column). The step's
    smallest-window fixtures are 1000 px high meanwhile, so the page doesn't scroll.
- Found or set by GM2 step 4b (2026-11-18; `Docs/Game/Hero.md`, "How it works", step 4b, and the manager's GM2-P21,
  GM2-P22), for the manager:
  - **The figure's ground (GM2-P22, widened):** a clip's hips' place is metres keyed on the human man and must be scaled by
    a body's legs' length (a shorter body sinks, a longer one floats: the woman's standing frames sit about 4 mm under her
    soles' rest level already); and a figure is placed with its soles on the ground, not its origin: the human bodies'
    boots' soles reach 24.0 mm under the plane of their origin at rest (the bare feet stand on it). One engine task, before
    GM2 step 11's live figures (then the clips are shown on the hobbit's and the Goliath's bodies in step 9, Q59).
    **Done** on 2026-11-20 (a worker, the branch `gm2-figure-ground`; `Docs/Game/Hero.md`, "How it works", "The figure's
    ground"; `Docs/Animation.md`): a clip's bone places scaled by the playing body's measure over the keyed body's (the
    family's clips measured by the left leg, thigh and shin; `model.animation` version 2's `measure`; exactly 1 on the
    man, his references the same), Blender's side alike; an actor drawn standing by its soles (`Actor.Ground`, the lowest
    point at rest of its body and garments), set by the game's figure builder and the figure mode, Blender's renders and
    assemblies alike. The woman's lowest point now at most 2.43 mm under her ground in any clip (was 24.11).
    **Contacts kept (GM2-P37), done** on 2026-11-22 (a worker, the branch `gm2-contact`; `Docs/Game/Hero.md`, "How it
    works", "Contacts kept"): what touches the ground on the man touches it on every body (a long foot toe-down, a kneeling
    knee, a heavy thigh lying), worked out when a clip is bound to a body and what it wears; every human body and the
    races' scratch bodies within the man's bounds. For GM3: boots are worn on a new skeleton (a new figure), whose clips bind
    again.
  - **A bone mask for the stance loops (GM2-P21):** the five `hold-*` loops key the arms alone, and the battle lays its
    weapon kind's over the arms of whatever else plays (idle, moving, reactions, guard, evade), its own time running, and
    not over the weapon's own attack: laying one over another clip by a bone mask is the battle's, GM5. What exists: the
    engine's NLA layering (a Replace layer changes only the channels its clip keys) lays a stance over the idle with no
    engine code, as GM2 step 4b's figure mode shows (`--play idle+hold-bow`, held to the two clips bone by bone).
    **Done** by GM5 step B1 (2026-12-23; `Docs/Animation.md`, "Bone masks"; `Docs/Game/Combat.md`, "How it works", step B1).
  - **A posed mesh's normals the whole object's (GM2-P24, the manager, 2026-11-18):** as Blender's evaluated mesh has
    them, across its primitives (the engine's `normals.comp` recomputes them per primitive). Two posed samples of step 4b,
    the geared man and woman at the swing's hit, pass `DetailedFigure` in every measure but the edge pixels' (178 / 179
    and 160 / 155 on the GPU / lavapipe, the limit 157; the same after the ink's task), on the chain shirt's skirt in the
    lunge; the cause is suspected, not proven. A task of its own right after step 4b's merge: it proves the cause, then
    adds the two back under the user's limits (`claude-work/gm2/step4b/pending-samples/`), or comes back with numbers for the user.
    **Done 2026-12-02** (the normals task, `Docs/Game/Hero.md`, "How it works", "The posed normals"): the cause was the
    rule, not the borders: Blender keeps the file's normals as custom normals in each fan's space and turns them with it;
    ported (`Docs/Renderer-3D.md`, "GPU skinning, how it's done"); both samples back (edge pixels the man's 179 → 83 / 85 on the GPU /
    lavapipe, the woman's 166 / 169 → 64 / 68; the limit 157).
  - **The hair locks' seams up close (GM2-P35, the manager, 2026-11-21; found by GM2 step 9a):** two assembled close-ups
    (320 × 320) pass `DetailedFigure` in every measure but the shading's inside pixels: step 5's woman with the Ranger's
    long hair 31 / 39 on the GPU / lavapipe and the slender woman with the twin braids 26 / 22, the limit 24; faint seams 3
    to 28 levels darker along where two hair locks meet on lit hair, which Blender draws flat (suspected: the shading normals
    where two locks of one joined model cross; not proven). A task of its own finds the cause and brings both back under the
    user's limits before GM2 is ticked (`claude-work/gm2/step9a-repo/pending-samples/`, its README; `Docs/Game/Hero.md`,
    "Decisions", GM2-P35). **Done 2026-12-02** (the normals task): the band's ramp shaded the sides of locks seen nearly
    edge-on partly in shadow; a triangle lit at its three corners is lit now (`Docs/Renderer-3D.md`, "Cel shading, the
    band's ramp"); both close-ups back (inside pixels the red one's 31 / 39 → 6 / 6, the twin braids' 26 / 22 → 10 / 9;
    the limit 24).
- Found by GM2 step 10 (2026-11-21; `Docs/Game/Hero.md`, "How it works", step 10; the user's Q70, "Accept for now, fix the
  engine later"):
  - **A line where one surface rises from another, seen nearly edge-on** (`Docs/Renderer-3D.md`, "Ink comparison": the
    engine "can't tell two surfaces crossing from a silhouette", known since M6; now with a user): the race emblems'
    raised outlines stand on their field in one model with no mesh edge where they meet; from the pictures' 5° up the side
    of each is a sliver under a pixel, and the engine draws a line along the top of every outline where Freestyle draws
    none (extra lines 5.5–13.0 % of the engine's, total ink up to 17 % over Freestyle's, the coverage difference up to
    0.140; every Freestyle line drawn). Meanwhile the emblems are held to `ReferenceLimits.Emblem` (the detailed figures'
    with extra lines 14.3 %, total ink 18.6 %, coverage 0.154); when the engine stops that line, they are measured again
    and tightened. It shows on the live emblem (GM2 step 11), not on the pictures (Blender's). Not a way: joining the
    raised shapes into the field in the model (the manager's exact union in Blender, 2026-11-21: two emblems the same to
    the eye, the elf's killed Blender).
  - **Smaller model records, for GM3's armour (GM2-P46, the manager, 2026-11-22; measured by GM2's races' worker):** not
    now; when GM3 fits armour to every body and the models packs grow again. A model record (`model.primitive`) stores
    each vertex as 48 bytes (positions and normals as floats, four 16-bit joints, four float weights) and its indices as 32
    bits; Brotli in the pack keeps about 40 % of it. Measured on 276 of the races' models at the pack's settings: 16-bit
    indices and 8-bit joints save 1 % (Brotli takes their zeros already); the float arrays stored as byte planes and the
    indices as deltas, lossless, 14 %; 16-bit positions (0.03 mm steps over a 2 m figure), normals and weights 37 %, as
    byte planes 44 % (a picture then differs by sub-pixel amounts: the Blender comparisons measured again, no longer
    `GltfImport`'s bit for bit). Every part also carries the whole skeleton (32 nodes, 30 inverse bind matrices), about
    3 KB a model stored, about half of a mark's. The numbers: `claude-work/gm2/races-repo/size/variants-table.txt`
    (`Docs/Game/Hero.md`, "Decisions", GM2-P46; "How it works", "The race packs"). Since GM3's Q1 (2026-12-04: armour
    on the six fit bodies only until the rework, about 62 MB before the ladder) still not now: measured again when GM3's
    first armour batch is packed (GM3-P23, `Docs/Game/Arms.md`).
  - **Joined by GM2 step 11 (the user's Q81, 2026-11-22, "Accept for now, as before"): the live emblem turned.** In the
    carousel's live emblem's comparison (640 × 640, step 10's pictures' camera, Q80, its own light from the front, Q79,
    the pose 1 s into the sway, 24.7° to the right) two more part the engine from Blender: **the contour Freestyle draws
    where a raised inner wall or the edge of a lit crescent is seen nearly edge-on** (the dark elf's eclipse crescent:
    missed lines 3.28 % on both drivers, the engine draws none there), and **the rim's beads' single pixels at the light
    band's edge** (inside pixels up to 120 at 640 px on lavapipe, 97 on the GPU). Meanwhile the live emblems are held to
    `ReferenceLimits.LiveEmblem` (the emblems' with missed lines 3.6 % and inside pixels one in 3,100); with the line on
    raised relief, these are measured again and tightened.
- **Where a scroller ends** (found by GM3 step 1, 2026-12-05: three-vrm's credits row moved the game's About scrolled to
  its end at 1× by 1 px against Chromium; GM3-P53, GM3-P57). **Met and fixed by GM3 step 23** (2026-12-06;
  `Docs/Compositing-Port.md`, "Where a scroller ends"; `Docs/Game/Arms.md`, "How it works", step 23): a scroller stops
  at Chromium's largest offset, its contents and its visible size each a whole number of device pixels before the
  difference (`PaintLayerScrollableArea::MaximumScrollOffsetInt`), not the difference of the unrounded sizes rounded.
  No other comparison of the engine's, the editor's or the game's moved. Found beside it and left (layout's, not the
  scroller's end; for the manager): an `overflow: auto` box overflowing by under a pixel, whose rounded sizes are equal,
  gets a scrollbar in the engine where Chromium gives it none (`PaintLayerScrollableArea::HasVerticalOverflow`), and a
  hidden scroller whose range is a pixel or none draws its text LCD in the engine where Chromium's is grayscale.
- **The inventory's and the paper doll's gaps against Chromium** (found by GM3 steps 15 and 16, 2026-12-12 and 13: the
  user's Q93, Q94, Q105, Q111 and Q120; the manager's GM3-P69, an engine step of their own). **Met and fixed by GM3 step
  24** (2026-12-13; `Docs/Compositing-Port.md`, "SVG colours and dashes, faded text, dashed sides, the empty gutter, the
  view's clip"; `Docs/Game/Arms.md`, "How it works", step 24): the SVG painter's fill, stroke and their kin from the
  cascade (an epic rune's icon purple by the game's rule) and its dashes as Skia's (the empty rune slot's diamond); the
  faded rune slot's text grayscale as Chromium's (the rounded clip of the bleed avoidance ends the opaque analysis); a
  dashed border painted side by side as Blink's, each side by its own width, rounded sides round the centreline; an
  unused stable gutter left empty (no arrows); the page's content clipped to the view less its scrollbars, a filter's
  input not (the clip expander), so a transparent scrollbar track shows the page's background. Found beside it and left
  (for the manager): the svg root not snapped to whole device pixels; CSS `opacity` and `color` on SVG children; the
  SVG painting properties' transitions discrete; dotted borders, dashed outlines and borders mixing dashed with other
  styles on the canvas's shader; a square-capped zero-length dash not drawn; the horizontal thumb a device pixel long at
  1.65 for some sizes; a page 0.15 px over the view overflowing at 1.65 (the known "overflowing by under a pixel");
  Chromium's dark row under an own-layer box ending a fraction into a device pixel at 1.65.

### The three decision-id collisions

Three prefixes mean two things in `Docs/Engine-Plan.md`: `G` (task 2's G1–G34 and the editor's G1–G6 of M11), `P` (task
9's P1–P31 and the editor's P1–P38), `M` (task 5's M1–M26, the milestones M0–M12 and their questions such as M10-2). The
docs always cite them with their source ("task 9's P11", "G2 of M11"), and so does this plan. `GP-n` and `GMn-k` are
free (checked 2026-11-12; "Decisions for the plan"). Task 15's are `WX1`–`WX17` (2026-11-20), apart from task 8's
`W1`–`W35`.

### What the port never does

- Import the old game's saves or character files (2026-10-16; Decisions for M9; C12): the old normalizers and their
  migrations (`normalizeCharacter`, `WorldRules.normalize`, `ForgeRules.migrateLegacyItems`, `LEGACY_ITEMS`,
  `RETIRED_ARTIFACT_IDS`, `RENAMED_ENEMIES`, `mapScale`, `continentVersion`, retired quest kinds, Ornn's hunt note, a
  save standing in water moved to land) and the tasks' old-save rules (G33, R15, A11, L17, W15) stay in the old game.
- Carry the browser-only parts: localStorage and its caches of the data files; the "Refresh file" and "Choose …json"
  buttons and the File System Access API handles kept in IndexedDB; the cache-busting query on `styles.css`; the
  `statfick://` protocol, Electron's menu and native dialogs (in-game UI instead, Decisions for M5); audio waiting for
  the first pointer press (a browser autoplay rule); `withActor`'s swapping of global variables; the 43 MP3 exports in
  `music/`; `music.js`'s 24 original scores (dropped in M8).
- Carry the dead parts: `#anatemis-cinematic`, `#boss-special-cinematic` and its three themes (storm-talos,
  false-dreamer, forge-god), which no enemy file reaches (`Docs/Scene.md`, "The old game's cutscenes (facts)"); the
  region transition prompt (never shown since task 8); `MapInk.finish`; the weapon and armour record parsers and the
  empty `itemCatalog.weapons/armor`; `classes/newc/` (drafts, never loaded); `RACE_FALLBACKS`.
- Ship the old 130 classes and 388 spells as content (GP-1): they stay in the old game as the reference for the rules
  the reworks keep.
- Change the old game (`../old-game/CLAUDE.md`: "Change it only when the user asks").

### Corrections to the survey

Found against the repo on 2026-11-12; the repo's figures are the ones used above.
1. `old-game/classes/newc/` holds 15 `.txt` drafts, a template and an `IGNORE/` folder of 6 files (one survey said "14
   drafts, an IGNORE file and a template").
2. The old game's `styles.css` is 4184 lines (the brief and `Docs/Engine-Plan.md`'s "At port time" give 4080, a count
   from `a32c5cb`; `Docs/Port-Tasks/README.md` gives 4184).
3. The old checks failing on the old code too are 12 entries (11 check entries in 9 files and the combat suite) and 2
   intermittent ones, by the latest regression (2026-11-11), not 11.
4. The class files hold 260 distinct `type` strings, 139 of them inside `effects` lists (the surveys gave 260 and 131,
   counting differently).
5. `ARTIFACT_SHAPES` draws 49 objects while the artifact records name 50 shapes and 76 glyphs (the surveys gave one
   figure each).
6. `Docs/Assets.md` still counts 129 class files and 169 enemy files (2026-11-02); the repo has 130 and 174. (Settled
   2026-11-12: Assets.md, "What exists", now adds today's counts beside its dated ones.)
7. Nygheir's file has no `phaseTransitions` entry (one survey listed him among the bosses with a phase transition); how
   his scene `nygheir-phase` is reached is GM14's to read in `combat.js`.

## What this plan leaves open

Every question below is about the game. Each milestone's are asked with the question tool when it begins (GP-6) and
answered in its section (GP-7); GM1's thirteen were all answered on 2026-11-12 ("Decisions for GM1": the eleven, then
GM1-12 and GM1-13, which came out of GM1-3's answer), and GM1's detail round (Q1–Q26 and Q16b on 2026-11-13, Q27–Q34 on
2026-11-14; "GM1's detail round"), so none of GM1's is left; GM1 is done (2026-11-15). GM2's five were answered on
2026-11-15 with three follow-ups their answers raised (GM2-6–GM2-8), all eight in "Decisions for GM2"; GM2's detail
round, Q1–Q42, was answered the same day ("GM2's detail round"); GM2 is done (2026-12-04). GM3's five were answered
early, on 2026-11-20 at the user's request, with the user's word GM3-6 on the rarities ("Decisions for GM3"); GM3
started on 2026-12-04, its GM3-7, detail round (Q1–Q16) and three picture questions (O1–O3) answered that day
(`Docs/Game/Arms.md`); GM4's the same day (GM4-4 by GP-9, the rest with a follow-up, GM4-2b; "Decisions for GM4"); they
stay in the list below, marked. GM4 started on 2026-12-22: GM4-11, raised that day, and GM4-12 to GM4-18 were answered
the same day, and so were GM4-48 to GM4-53, with the three new regions' drafts; GM4-19 to GM4-47
and what they raised were answered by 2026-12-23 (`Docs/Game/World.md`). The sound questions are asked with
their milestones (GM1-6).

- GM3-1 Item models' detail: close-up / battle size / two models. Answered: close-up.
- GM3-2 Item pictures: live 3D / 2D icons / pre-rendered pictures. Answered: live 3D.
- GM3-3 Armour on bodies: fitted per body / a few shared builds. Answered: fitted per body.
- GM3-4 The Transformer: kite shield / round copper shield. Answered: round copper shield.
- GM3-5 Masterworks and Exotics without a hint: designed by the port and approved / described by the user. Answered:
  designed by the port and approved.
- GM3 (raised by GM2's Q59 showing, 2026-11-22): weapons and shields sized per race or one size for every race.
  Answered 2026-12-04 by GM3's Q2: one model, scaled to the race (`Docs/Game/Arms.md`, "Decisions").
- GM3 (raised by GP-11, 2026-12-02): what the anime style asks of the engine and the data beyond GP-11's answers (the
  swinging bones' design, the painted face, the look's tones, the ink, gear on the old bodies, the maker, the references,
  the sizes). Answered, decided or deferred on 2026-12-04 by GM3's detail round and the manager's GM3-P
  (`Docs/Game/Style.md`, "Open questions for GM3's detail round", marked); the three picture questions O1–O3 answered
  the same day (`Docs/Game/Arms.md`, "The picture round").
- GM4-1 The map's finish: with parchment frame, compass, scale, inked labels / labels only. Answered: with the frame.
- GM4-2 Settlements on the map: each its own from a kit / two shared models. Answered: two shared models (the three
  sites each their own, GM4-2b).
- GM4-3 The hero on the map: a marker / a 3D figure. Answered: a marker.
- GM4-4 The new regions' land: designed in GM4 / all in GM12. Answered by GP-9: GM12 dissolved, the regions built
  by GM4 and filled in by GM6, GM9, GM10 and GM11.
- GM4-5 The clock: as the old game / only while travelling, resting, camping. Answered: as the old game.
- GM4-6 Fog over unentered regions: drifting cloud / blank parchment. Answered: blank parchment.
- GM4-7 The grabbing cursor: an inked gauntlet / an inked hand / the system's. Answered: an inked gauntlet.
- GM4-8 Map sounds: a small set / none. Answered: a small set.
- GM4-9 (was GM12-1) The new regions: drafted by the port and approved / the user names them first. Answered: drafted
  and approved.
- GM4-10 (was GM12-3) Their music: two new themes each / neighbours' themes. Answered: two new themes each.
- GM4-11 Regions for later map expansions: as data, the continent able to grow / as data, draft 6's size kept / partly
  in code, as the old game. Answered: as data, able to grow.
- GM4-12 Kinds of weather added by mods: yes / only climates. Answered: yes.
- GM4-13 The rocky highlands: the Hollow Tors / the Unhewn Kings / the Kitewind Cliffs. Answered: the Hollow Tors.
- GM4-14 The steppe: the Starpit Plain / the Greatherd / the Drumgrass. Answered: the Starpit Plain.
- GM4-15 The west-coast delta: the Low City / the Thousand Mouths / the Kiln Flats. Answered: the Low City.
- GM4-16 The delta's levels: 75–85 / 50–65 / 65–80. Answered: 75–85.
- GM4-17 The new regions' roads: where the new towns need them / the same without Ravenwatch / to every neighbour.
  Answered: where the new towns need them.
- GM4-18 The carriage there: by the ground, with a way through / everywhere / only on roads. Answered: by the ground.
- GM4-48 to GM4-50 The drafts of the Hollow Tors, the Starpit Plain and the Low City. Answered: approved as drafted.
- GM4-51 Starfall over the Starpit Plain: how often. Answered: one night in 6.
- GM4-52 The Starpit Plain's south: what covers it, and whether the carriage may drive there. Answered: the Iron Barrens,
  yes.
- GM4-53 How the route planner looks for a way. Answered: always the fastest way.
- GM4-55 Whether the weather follows seasons. Answered: yes, four.
- GM4-57 How long a season lasts. Answered: 30 days, the first one spring.
- GM4-63 How the date is shown. Answered: the day of the season, with the year from the second one on.
- GM4-90 Whether the file of a character from an earlier version is kept when a later one first writes it. Answered:
  kept once.
- GM4-19 The engine's sound: both repairs / only the sounds / only the music. Answered: both.
- GM4-28 The old window's six small faults repaired: all six / four / none. Answered: all six.
- GM4-29 The weather in the header: both words / in place of the light's word. Answered: both.
- GM4-30 The map's sounds: eleven / eight / fifteen. Answered: eleven.
- GM4-31 Where the weather is heard: only on the open map / also on the sheet. Answered: only on the open map.
- GM4-20 to GM4-23, GM4-26, GM4-54, GM4-56 and GM4-62 The weather: what moves, how often, how long, how it slows, the ash.
  Answered: fog drifts too; real climates by season; real lengths by kind; as drafted; 400 km.
- GM4-39 The towns' colours. Answered: their region's.
- GM4-45 and GM4-59 The start screen's music. Answered: a title theme of its own, calm, then grand.
- GM4-46 Dev Mode's map tools. Answered: yes. GM4-47 The weather on the sheet. Answered: yes, beside the time.
- GM4-58 and GM4-60 The land's look by season. Answered: yes, colours and snow.
- GM4-73 and GM4-74 Two places where the climate table can't be met. Answered: the Summit's clear nights stay the
  Aurora's, and the Saffron Expanse keeps the Gale round its sandstorms.
- GM4-32 to GM4-47, the rest of GM4's detail round. Answered by 2026-12-23 and recorded by their steps:
  `Docs/Game/World.md`.
- GM5-1 Battle views. Answered: the 3D stage only.
- GM5-2 A battle on save or quit. Answered: resumed.
- GM5-3 Statuses and reactions. Answered: on the figure, icons and bursts.
- GM5-4 Battle sounds. Answered: the full set.
- GM5-5 to GM5-191 GM5's detail round and the steps' questions, answered: "Decisions for GM5".
- GM6-1 The rooms. Answered: finished pictures per room and time of day.
- GM6-2 Town sounds. Answered: coins, anvil, cauldron, door.
- GM6-3 to GM6-165 GM6's detail round and the steps' questions, answered: "Decisions for GM6".
- GM7-1 Spell effects: per element and kind / per spell.
- GM7-2 Tier 10 animations: short 3D vignettes / full cutscenes.
- GM7-3 Spell sounds: per element and kind / per spell.
- GM8-1 Class files: the engine's record JSON / the old shape.
- GM8-2 The red rarity: still red like the others / a moving wave / designs to choose from.
- GM8-3 The drafts' numbers: tuned in GM17 / tuned while built.
- GM8-4 Task 15's three weather classes: their levels, requirements, rarity and features, drafted and approved.
- GM9-1 The revamp's drafts: by family, sample then batches / by region / all at once.
- GM9-2 The revamp's difficulty: as the old game by simulation / free, checked in GM17.
- GM9-3 The Earth Spirit: left out / placed in a table.
- GM9-4 Enemy variants: shared models with parts and palettes / a model each.
- GM9-5 Creature sounds: a voice per family / none.
- GM9-6 (was GM12-2) New enemy types in the new regions: where needed / existing only.
- GM10-1 Stage colours: muted like the figures / the old bright colours.
- GM10-2 Stage ambience: per biome / none.
- GM11-1 Companions: commanded by the player / an AI option too.
- GM11-2 Companions from character files: kept / dropped.
- GM12's three moved by GP-9 (GM12 dissolved): GM12-1 to GM4-9, GM12-2 to GM9-6, GM12-3 to GM4-10.
- GM13-1 Boss difficulty: the old targets re-measured / new targets from the user.
- GM13-2 Cutscene sound: their own sounds / silent with the theme.
- GM13-3 The site windows: illustrated / plain panels.
- GM14-1 Ji'ruan's proof stage: reused and re-approved / remade.
- GM15-1 Limitless unlocking: the notice / a cutscene and the notice.
- GM15-2 The Limitless button and notice: designed with the Exotic wave, approved / described by the user.
- GM16-1 The dungeons' order: one at a time from draft to art / all drafts first.
- GM16-2 Dungeon stages: one set per dungeon / shared by kind.
- GM16-3 The overview: a diorama at an angle / a top view.
- GM17-1 Balance changes: proposed by the simulations, approved in batches / from the user's playtest.
- GM17-2 The playtest build: packaged for Linux and Windows / from the repo.
- GM18-1 The icons: new ones from the game's art / the old icon for the game.
- GM18-2 The editor for the game's kinds: the generic form / special views.

Questions per milestone still open: GM1 0, GM2 0 (5 answered, 3 follow-ups and the detail round Q1–Q42, 2026-11-15), GM3
0 (5 answered 2026-11-20 before GM3 starts, with the user's GM3-6; GM3-7 and the detail round Q1–Q16 answered
2026-12-04, its three picture questions O1–O3 the same day in `Docs/Game/Arms.md`), GM4 0 (GM4-4
answered by GP-9, the rest of GM4-1 to GM4-10 and GM4-2b on 2026-11-20 before GM4 started, GM4-11 to GM4-18
and GM4-48 to GM4-53 on 2026-12-22, the others of the detail round and what they raised on 2026-12-22 and 23), GM5 0 (15 answered 2026-12-23),
GM6 2, GM7 3, GM8 4 (GM8-4 added by WX11), GM9 6 (GM9-6 moved from GM12), GM10 2, GM11 2, GM12 dissolved (GP-9), GM13 3,
GM14 1, GM15 2, GM16 3, GM17 2, GM18 2: 32 in all (55 when the plan was written).

## Status

- **2026-11-12:** the plan written after the survey of the repo (docs only; branch `game-plan` from `29d110d`), with the
  user's GP-1–GP-4. The same day the user answered GP-5 (no early playable loop: the order made for implementation, and
  the milestones reordered for it), GP-6 (each milestone's questions asked at its start) and GP-7 (the answers recorded
  here, a pointer in `Docs/Engine-Plan.md`), then GM1's eleven questions ("Decisions for GM1": all as recommended but
  Dev Mode in the settings with the old button disabled, the user's own answer; the mod list with a check at start,
  which answers M11's G2; soft interface sounds), and after them GM1-12 and GM1-13, both as recommended (Dev Mode off
  by default; its state in `settings.json`, the same for every character): GM1's questions are all answered. No
  milestone started; GM1 starts on the user's go.
- **2026-11-13:** GM1 started on the user's go. Its design doc, `Docs/Game/Foundation.md` (docs only, the branch
  `gm1-design` from `2bd4da9`): GM1's section checked against the code (what moved is listed there, "Where the plan was
  wrong or has moved", and corrected here), the design, then the same day the user's detail round, complete (Q1–Q24 and
  Q16b, "Decisions for GM1", "GM1's detail round"; seven answers not the recommendation: the top bar trimmed to name and
  status, the ✦ always lit, no music in GM1, Quit and About on the start screen with Continue greyed, no Reload, effects
  at 60 %, the general message for an old character file; Q24, raised by the answers, as recommended: "Load Character…"
  in the slot list) and the manager's 19 decisions; the old game frozen until the recapture is on `main`; the design and
  twelve steps (1a, 1b, 2–11) in four waves final, nothing open. Nothing ticked; no step started.
- **2026-11-13, GM1 step 3 (the icons' outlines):**
  - The 28 icons are in `Assets/UI/icons/`.
  - The style is the user's pick, "Engraved", not the recommendation (Woodcut).
  - ★ and ✸ have the heavier lit line, the user's answers at stop 2. The set was approved.
  - The icon face draws its code points before any font (the manager; GM1-P10 changed in that point).
  - The details are in `Docs/Game/Foundation.md`, "How it works", step 3.
- **2026-11-13, GM1 step 4 done (the branch `gm1-step4`):** the eight interface sounds, chosen by the user by ear from
  three candidates each (`ui-press` b, `ui-toggle` c, `ui-open` c, `ui-close` c, `game-saved` a, `game-opened` c,
  `ui-refused` c, `game-deleted` c; the levels as heard), in `Assets/Audio/effects/` and `audio.pak`
  (`Docs/Game/Foundation.md`, "How it works", step 4); `Tools/Scripts/play-sounds.sh` to listen.
- **2026-11-13, GM1 step 2 done** (`Docs/Game/Foundation.md`, "How it works", step 2): the game's own program
  (`Game/Statventure.Game`, published as `stat-fick` / `Stat Fick.exe`, one instance per per-user folder) and its real
  data library (`Game/Statventure.Game.Data`) in place of the sandbox and the stand-in; the program's seams with a stub
  for every part, on which steps 5–10 build; the game's own test project (two projects, the suite their sum).
- **2026-11-13, GM1 step 5 done (the branch `gm1-step5`; `Docs/Game/Foundation.md`, "How it works", step 5):** the save
  record `save.game` v1, `settings.json` (`GameSettings`), the slots and the open character (`GameSession`, slots named
  from the characters' names) and the randomness service (`xoshiro256**` through SplitMix64); the user's Q25 ("Start
  new" with nothing readable names the character by the slot's file name, not the recommendation) and Q26 (the save left
  out of the editor's New entry) answered on the way ("GM1's detail round").
- **2026-11-13, GM1 step 1a done (the branch `gm1-step1a`):** today's stylesheet in the engine
  (`Docs/Game/Foundation.md`, "How it works", step 1a).
  - *The rules:* `@property` (registered `<color>` custom properties), `-webkit-text-fill-color` and
    `background-clip: text`, ported from Blink with Chromium fixtures at 1 and 1.65.
  - *The pack:* the port's stylesheet `Assets/UI/styles/game.css` is compiled into `ui.pak` as `ui/styles/game`.
  - *For 1b:* a text field's text sits 1 px low when its line-height is under the font's.
- **2026-11-13, GM1 step 6 done (the branch `gm1-step6`):** the mod check at start (GM1-10, Q3, Q4, Q18; GM1-P13): one
  check in the engine shared by the editor's save and the game's start, so the editor refuses exactly what the game
  leaves out; a broken mod named in the log and the list's model and left out whole, a switched-off one neither checked
  nor mounted, the switches kept for the next start (`Docs/Game/Foundation.md`, "How it works", step 6). The start time
  with it: +73 ms with one small mod, +232 ms with five, +111 ms with one of 2,056 entries (before the window opens),
  kept by the user (Q27); on step 1a's packs, the game's stylesheet checked with every mod, +494 ms, +1,440 ms and +515 ms
  (gone to the manager). The user's Q28 built: the editor's Import refuses a save.
- **2026-11-14, GM1 step 7 done (the branch `gm1-step7`):** the icons in the engine (GM1-7, Q12, GM1-P10): the engine's
  icon face takes the 28 symbols' characters before any font (◌ too) and the canvas fills their outlines in the text's
  colour where the glyph lands, laid out by each icon's box (the glyph Chromium drew); the game's table compiled from
  `Assets/UI/icons/` and `GameIcons.AddTo` for step 8's fonts (`Docs/Game/Foundation.md`, "How it works", step 7).
  Checked against Chromium filling the same outlines (the 83 uses, the 28 large, the rules; 1 and 1.65) and with the 11
  captured states laid out with the icons. For the manager: the UI's `line-height: normal` lines take a fallback's (an
  icon's) ascent but not its descent, which Chromium's take; no captured line meets it.
- **2026-11-14, GM1 step 1b done (the branch `gm1-step1b`):** the recapture (GM1-1). The 11 states at 1 and 1.65 and
  the layer traces are captured from today's old game, headless, and the tests' stylesheet copy is today's
  (`Docs/Game/Foundation.md`, "How it works", step 1b, with what changed in each picture).
  - *Two rules from Blink:* a comment is a node; a zero percentage stays a percentage, which closes the `flex: 1` item
    in the list above.
  - *The tests:* every game-screen test passes at its limits, and nothing is held.
  - *For the manager:* the engine has no `float`.
  - *The old game* can be unfrozen once this is on `main` (the manager's ok).
- **2026-11-14, GM1 step 6b done (the branch `gm1-step6b`):** the mod check's cost at start, no result changed (the
  manager's job after Q27). The game's side of the check is done once per mount: the game's records read and checked
  alone once, each checked with the game's data once with what it asked recorded, and checked again with a mod only when
  the mod touches that; a record whose check doesn't use the data walked once (`Docs/Game/Foundation.md`, "How it works",
  step 6b). Every mod gets exactly the plain check's problems (compared problem for problem). The start time with the
  check: +359 ms with one small mod, +386 ms with five, +385 ms with one of 2,056 entries (the plain check: +501, +1,666
  and +508 ms). The editor's checks after an edit take about 9 ms instead of 108; Save As unchanged.
- **2026-11-14, GM1 step 6c done (the branch `gm1-step6c`):** the checks don't walk records that can't report anything
  (the game's stylesheet's thousands of nested records), every result the same (`Docs/Game/Foundation.md`, "How it
  works", step 6c). The start time with the check: +259 ms with one small mod, +303 ms with five, +296 ms with one of
  2,056 entries (6b's: +356, +406 and +395 ms; the user accepted +73, +232 and +111 ms for Q27 before step 1a's
  stylesheet). Two more exact cuts named for the manager: the game's side kept between starts (about 300 ms of the first
  mod's cost) and ahead-of-time publishing (the code's first run, about 185 ms of it). The editor's data as edited no
  longer goes stale after entries that can't be mounted together.
- **2026-11-14, GM1 step 8 done (the branch `gm1-step8`):** the game's document, windows, dialogs and commands (GM1-P7,
  P9, P17; Q7, Q13, Q15): the one game document (the port's sheets from `ui.pak` in a fixed order, the screens' after
  them; the sheets' fonts; `html.dark-mode` and the page zoom following the settings; the page filling the window), the
  window manager as the old `.modal-layer`s, the commands and keys (Electron 44's role labels and keys read from its
  source; plain Ctrl+= too, Q30; no Reload), the confirm and prompt dialogs (Q29: the action focused) and the tooltip's,
  select list's and bubble's looks approved by the user, sounds one per action, no music; the zoom's range Electron's own
  (25 % to 500 %); the screens against Chromium (`Reference/game-screen-fixtures.json`,
  `make-game-screen-references.sh`, captured as the main frame, as the game's page is: Q31's finding, nothing held).
  Found: the old game's five prompts never showed in the desktop game (Electron makes `window.prompt` throw); the
  engine's select list zoomed its font twice (fixed); the engine's glyf cache, keyed by a FreeType face's address, gave a
  face a freed face's answer (fixed); seven of step 5's tests raced the storage writer (fixed); the port's sheets reached step 2's About stub's credits headings (one rule there)
  (`Docs/Game/Foundation.md`, "How it works", step 8).
- **2026-11-14, GM1 step 10 done (the branch `gm1-step10`):** the settings screen with the mod list, the slot list, the
  damaged-save question and the in-game file picker (GM1-3, GM1-4, GM1-10, GM1-12, GM1-13, GM1-P15; Q1, Q3, Q9, Q13, Q15,
  Q17, Q18, Q21–Q25, Q29), their looks and wordings approved by the user as captured; Q27's second answer, "Accept it"
  (the mod check's cost as it is), recorded. The three volumes, the theme, the zoom, full screen, Dev Mode and the mods'
  switches applied at once and kept in `settings.json`; the slots opened, deleted and their damaged saves answered; Save
  and Load Character through the picker (Documents, home, the roots, the recent places; only the rows near the view
  made). Against Chromium: 28 fixtures as the main frame, all within the limits but the picker's eight at 1.65, held
  with the user's word (Q34). Found: the engine's `ch` and `ex` are half an em (`Docs/Engine-Plan.md`, small tasks; mended 2026-12-23)
  (`Docs/Game/Foundation.md`, "How it works", step 10).
- **2026-11-15, GM1 step 9 done (the branch `gm1-step9`):** the start screen, the character's page and its top bar, the
  in-game menu and About (GM1-2, GM1-P12; Q2, Q5–Q8, Q10, Q11, Q16, Q16b, Q20), their looks and wordings approved by the
  user as captured; Q32 (the Field tools rail's room not kept in GM1) and Q33 ("☰ Menu") answered. Continue, New character,
  the left-out mods' line, the status lines' rule, the autosave dot, the menu's items and keys, About in the game's
  window, quit and close saving. Four engine rules ported with the manager's leave (Skia's 48 px limit for LCD text, cc's
  save layers, the root element's isolation group, a decomposited blend's merge): the old game's sheet and combat screens
  far closer to Chromium. Against Chromium: 21 fixtures as the main frame, all within the limits but the three light
  start screens at 1.65, held with the user's word (Q34). Found: the engine draws no isolation group apart; its backdrop
  blur over LCD text; an icon under a CSS scale drawn hollow (`Docs/Engine-Plan.md`, small tasks)
  (`Docs/Game/Foundation.md`, "How it works", step 9).
- **2026-11-15, GM1's engine task of Q34 done (the branch `gm1-layout-scale`):** layout units at a fractional scale, the
  user's "Fix it now". Blink's LayoutUnit arithmetic ported site by site (halves of raw 1/64 counts, shares handing the
  leftover on, intrinsic sums of truncated lengths, aspect ratios) and a control's one line of text on its inner block's
  line box; step 9's start dialog and step 10's picker where Chromium has them at 1.65, every hold lifted, nothing
  farther from Chromium save four renders by the summed difference alone (the slot list's buttons under a backdrop blur
  in three of step 10's screens, a shadow on the old map by 11 levels); four items left in the engine's small tasks
  (`Docs/Game/Foundation.md`, "How it works", "The engine task of Q34"; `Docs/Compositing-Port.md`, "Layout units").
- **2026-11-15, the start dialog drawn grey (the branch `gm1-start-grey`, an engine defect step 11 found):** in the real
  program the start screen's dialog was grey whenever Continue was greyed, and behind every window the blurred page had red
  and blue swapped, while every screen passed against Chromium. The canvas copied a layer's backdrop (an opacity layer
  keeping LCD text) and a backdrop blur's input by bytes from the window's B8G8R8A8 image into its R8G8B8A8 layers; the
  tests drew into R8G8B8A8. Now the colours are copied (Skia's rule: the prior device drawn into the layer), the screen
  comparisons draw into the window's format, and every game screen at 1 is drawn through a real window and must equal
  the harness's picture (`Docs/Game/Foundation.md`, "How it works", "The start dialog drawn grey";
  `Docs/Compositing-Port.md`, "The target's format"). No picture, fixture or sheet changed; nothing ticked.
- **2026-11-15, GM1 step 11 done (the branch `gm1-step11`):** end to end, the package check and the Windows items. The
  end-to-end flow is the game's own (`Tools/Scripts/end-to-end.sh`: a first start in the approved look, the settings
  screen, About, the crashes, a second start, the editor's mod and two broken ones, a character made in-process
  continued and loaded, a mod switched off, no music started); for it the manager's GM1-P20 (`--run <command>`, a check
  option) and GM1-P21 (the lines the flow reads: the engine's theme starts, what the start and settings screens show).
  Found: the start screen's dialog drawn grey whenever Continue is greyed (fixed by `gm1-start-grey`); the engine's audio
  warm-up plays three themes into a graph no one hears at every start. "Windows check" rewritten for the game with a new
  item for GM1's own; a list of checks by hand on Linux (`Docs/Game/Foundation.md`, "How it works", step 11, and
  "Checks by hand on Linux"). GM1 is ticked by the manager (the entry below).
- **2026-11-15, GM1 done and ticked (the manager; docs only, the branch `gm1-finish`):** every step is on `main`, each
  one commit, from the design (`52958e2`) to step 11 (`57a88f7`), with steps 6b and 6c and the five tasks beside them
  (`Docs/Engine-Plan.md`, "Current task" and Progress, "GM1 done"); the full suite on `main` 4130 + 565 = 4695 tests,
  passing on the GPU and on lavapipe, none held or skipped; the end-to-end flow 241 of 241 on both; nothing of GM1 open.
  Ticked under "Milestones". **What waits:** GM2 starts only on the user's go, its questions (GM2-1–GM2-5, "What this
  plan leaves open") asked first, when the go is given (GP-6); nothing of GM2 is begun. **Left for the user:** the eight
  checks by hand on Linux (`Docs/Game/Foundation.md`, "Checks by hand on Linux"), "Windows check" items 1–10
  (`Docs/Engine-Plan.md`), M12's by-hand list and M11's by-hand checks (a)–(e), still open (`Docs/Engine-Plan.md`,
  "How to continue"), and the first real draft release, only on the user's word. The old game was frozen for the
  recapture from 2026-11-13 until the manager's ok of 2026-11-15 ("GM1's detail round"; `Docs/Game/Foundation.md`,
  "Decisions").
- **2026-11-15, GM2 started on the user's go:** its eight questions answered the same day (GM2-1–GM2-5 and the follow-ups
  GM2-6–GM2-8, "Decisions for GM2"; six not the recommendation: a character maker with the old looks as presets and a
  random button, a live 3D figure on the sheet, a new look with colours, light, line widths and hatching all open, the
  nine seals as 3D emblems), and the user's word on the 3D models recorded as GP-8 ("Decisions for the plan"). GM2's
  section brought to the answers (what the player gets, what is new, the art, how it is checked, the weight); GM3-3,
  GM10-1 and GM11's art noted where an answer moved them. Its design doc, `Docs/Game/Hero.md` (docs only, the branch
  `gm2-design` from `8c7d07d`): GM2's section checked against the code (what moved: 17 body materials, 154 part
  styles, both screens changed, no 3D mask yet, the PC's Blender now 5.3), the design, 39 questions for the detail round
  and 16 proposals for the manager, thirteen draft steps in five waves. The detail round waits for the user; no step
  started.
- **2026-11-15, GM2's design decided:** the user's detail round (Q1–Q39 and the manager's follow-up Q40, "GM2's detail
  round"; twelve not the recommendation) and the manager's GM2-P1–GM2-P16 (all as proposed; Blender 5.2 pinned through
  `$STATVENTURE_BLENDER`). GM2's section brought to them (what the player gets, the weight: 54 bodies, about 108 faces,
  the large set of parts, 72 presets, nine emblems on new motifs); GM3-3, GM9's art, GM11's art and GM14-1 noted where an
  answer reaches them. `Docs/Game/Hero.md`'s design, counts and thirteen steps in five waves are final; the two questions
  the answers opened, Q41 and Q42, answered the same day as recommended: nothing is open. No step started; the first wave starts on the manager's go.
- **2026-11-15, GM2 step 3a done** (a worker, the branch `gm2-step3a`; step 3 split by the manager into 3a, the tooling
  and code, and 3b, the look, the manager's own): Blender 5.2.0 pinned (the references' own build) and proven, every
  reference file made again byte for byte; the `humanoid` family's frame (`Tools/Models/humanoid/`: manifest, `build.py
  --check`, `look.py` with today's look as its default, `render.py`), `make-humanoid.sh`; the sandbox's figure mode
  (`play-figure.sh`), held to Blender's renders of the same scenes. 4214 + 565 = 4779 tests (84 new) on the GPU and on lavapipe
  (`Docs/Game/Hero.md`, "How it works", step 3a).
- **2026-11-16, GM2 step 12 done (the sounds; the branch `gm2-step12`):** the seven sounds of Q38 chosen by the user's ear
  ("b c b a c b a", 2026-11-15), in `audio.pak` and `SoundNames`, each a fixture against Chromium; the wiring for steps 7
  and 8 written down (GM2-P17, `Docs/Game/Hero.md`, "How it works", step 12); and, with the manager's leave, an engine
  rule the editor's screens met at 1.65 (Chromium's `DrawingDisplayItem::TightenVisualRect`, `Docs/Compositing-Port.md`).
  4265 + 576 = 4841 tests on the GPU and on lavapipe.
- **2026-11-15, GM2 step 1 (the races, the effect records and `data.pak`; the stand-in kind removed):** the `race` kind and
  the `effect` union in the data library, the race fold matching the old game on every case of its test client, the 28
  races in `data.pak`, the stand-in kind gone (`Docs/Game/Hero.md`, "How it works", step 1); the user answered the two
  questions it raised, Q43 (the races' order as a number of each) and Q44 (the emblem as a name), as recommended ("GM2's
  detail round").
- **2026-11-16, GM2 step 2 (the actor record, its rules and the oracles):** the old game's oracle, the reference method of
  every later milestone ("How each step is finished", item 3): `Tools/OldGameOracle/` and
  `Tools/Scripts/make-old-game-references.sh`, a module per rule set (a case list and a small `run`, in Node or the old
  game's test client), its results committed in `Tests/Statventure.Game.Tests/Reference/old-game/`; step 1's race oracle
  folded into it. `actor.sheet` and `ActorRules` in the data library, matching the old game on every case
  (`Docs/Game/Hero.md`, "How it works", step 2). A later milestone adds its modules and cases there.
- **2026-11-16, GM2 step 6 (the save v2 and the maker's records):** `save.game` v2 with the hero's sheet and look (version
  1 upgrading to a new hero), a loaded character's numbers corrected silently as the old game's `normalizeCharacter` (the
  user's Q45, checked against the old game), the maker's records (`look.hero`, `look.body`, `look.part`, `look.preset`)
  with their checks, a look's models references refused when missing (the manager's GM2-P18), and the 72 old looks waiting
  in the oracle's catalogue with a one-step writer into `data.pak` for when their models land (`Docs/Game/Hero.md`, "How
  it works", step 6).
- **2026-11-17, GM2 step 4a (the first humanoid's scripts and models in the repo):** the manager's approved figures in
  `Tools/Models/humanoid/` and `Assets/Models/humanoid/` (the human man and woman with their faces, hair and plain outfit,
  the chain shirt, the sword and the shield), lighter on the user's Q54 at two detail levels (GM2-P20; the full level
  shipped) and joined per ink flag (GM2-P19); the game's look `EMBER_HEARTH`; the clip frame with its test clip;
  `models.pak`; the figures held to Blender's under `ReferenceLimits.DetailedFigure` (the user's Q55), with an engine task
  for the ink and three more for the battle's cost ("Engine items the port will meet"; `Docs/Game/Hero.md`, "How it
  works", step 4a).
- **2026-11-17, GM2's engine fixes (three of Chromium's rules, the branch `gm2-engine-fixes`):** what step 7 found on the
  sheet's screen, ported from Blink 152 before steps 7 and 8 (which rebase onto it): a word kept whole under nowrap, a
  number field's spin button keeping its room under `appearance: textfield`, a number line-height kept exactly; five
  differences found beside recorded, one an engine task before the first screen with a number field that has a min and a
  max (the combat quantity, the companions' resource fields; `Docs/Engine-Plan.md`, the small tasks;
  `Docs/Compositing-Port.md`, "Three text rules").
- **2026-11-18, GM2 step 7 (the sheet):** the character sheet on the engine (the old page's markup with the hero's name as
  its heading, the race seal, the paper doll round a dark portrait panel waiting for step 11's figure, the whole Field
  tools rail and its drawer under 840 px), every number the sheet's rules' and every control through them and saved, the
  sheet only for a hero with a race and a look (Q26), approved by the user (Q46–Q49) with the seal left out of the
  picture comparisons (Q50); three engine differences its comparisons found fixed on `gm2-engine-fixes` first
  (`Docs/Game/Hero.md`, "How it works", step 7).
- **2026-11-18, GM2 step 5 (the game's look in the engine and figures built from looks, the branch `gm2-step5`):** the
  game's look as the engine's `render.style` (`render/styles/game` in `data.pak`), the figure builder (a hero's look to one
  figure, everything missing refused), the first humanoid's bodies, parts and human presets in `data.pak` (in their models'
  own colours until step 9a's swatches: the manager's answer), Blender's assembly of looks and six samples held to it, the
  structural walk, the 3D views masked in the screen fixtures; two engine items found ("Engine items the port will
  meet"; `Docs/Game/Hero.md`, "How it works", step 5).
- **2026-11-18, GM2's engine task for step 8's race strip done (thin rounded borders, the branch `gm2-round-borders`):**
  1 px rounded borders, outlines and the theme's frames painted as Chromium paints them (Skia's hairline), the background
  shrunk under a rounded border, an opaque box's shadow cut inside it, radii constrained to the snapped box
  (`Docs/Compositing-Port.md`, "Thin rounded borders"); step 8's strip brought from 2,715 to 11 pixels past 12 levels on
  the engine's page (light at 1); of the suite's 419 comparisons with Chromium 263 moved, all nearer but one, by 14 pixels
  (a dark settings screen's light checkboxes); no limit or golden changed. 4465 + 796 = 5261 tests. Step 8 rebases onto
  it.
- **2026-11-18, GM2's engine task on the ink (the branch `gm2-ink-cover`):** "The ink's depth allowance" done ("Engine
  items the port will meet"): each sample's piece, an edge under another piece hidden as Freestyle hides it, the crease
  only within a piece, the meshes' silhouettes; the humanoid figures nearer Freestyle in every scene, and their limits
  tightened by the user's Q58 and Q60 (`Docs/Game/Hero.md`, "How it works", "The ink's cover").
- **2026-11-19, GM2 step 8 (the race carousel and the character maker):** the new hero's flow from GM1's name to the
  sheet (`open-races`, `open-maker`, then step 7's `open-sheet`), the carousel and the maker approved by the user as
  captured (Q51, Q52), a playable race with no looks shown but not choosable (Q53), the random button on GM2-P15's picks,
  the views a seam for step 11 (none shown in the program yet), the screens on test data until the real looks land
  (`Docs/Game/Hero.md`, "How it works", step 8).
- **2026-11-20, GM3's five questions answered early** (the user's request, a cloud session, before GM3 starts): GM3-1
  close-up models, GM3-2 live 3D item pictures, GM3-3 armour fitted to every body, GM3-5 the hintless masterworks and
  Exotics designed by the port for approval, all as recommended; GM3-4 the Transformer the round copper shield
  everywhere (not the recommendation); and the user's word GM3-6, the higher an item's rarity the more fantasy its look
  (common and uncommon realistic, rare and up fantastic). GM3, "Decisions for GM3". GM2 goes on; GM3 starts on the
  user's go.
- **2026-11-20, GP-9: GM12 dissolved** (the user's question whether GM4 and GM12 could be done at once, then the
  question tool, the recommended option): GM4 designs and builds the three new regions as far as the map goes (names,
  identity, bands, terrain, roads, their towns on the map, their region themes), and GM6, GM9, GM10 and GM11 fill them in
  with their systems; GM12's number kept, 17 milestones. GM4-4 answered by it; GM12-1 and GM12-3 moved to GM4 (GM4-9,
  GM4-10), GM12-2 to GM9 (GM9-6); 44 questions open. "Decisions for the plan", GP-9.
- **2026-11-20, GM4's questions answered early** (the user's request, before GM4 starts; "Decisions for GM4"): the map
  framed as the old one (GM4-1), two shared settlement models (GM4-2, not the recommendation) with the three sites each
  their own (GM4-2b), a marker for the hero (GM4-3), the old clock (GM4-5), blank parchment over unentered regions
  (GM4-6, not the recommendation), an inked gauntlet cursor (GM4-7), a small set of map sounds (GM4-8), the new regions
  drafted by the port and approved (GM4-9), two new themes each (GM4-10); 35 questions open.
- **2026-11-20, port task 15, Weather (GP-10):** the user's new task, designed the same day (WX1–WX9 in
  `Docs/Engine-Plan.md`): a climate per region as weather fronts that drift and ease, one shared set with Control
  Weather, snow, sand and heavy rain slowing travel, visibility in looks only, 22 approved events (23 since WX14; WX10–WX16 followed the same day); built across GM4,
  GM5, GM7, GM10 and GM17.
- **2026-11-20, task 15's additions (WX10, WX11):** Control Weather castable on the map too; three weather classes,
  Forecast, Cloudstrider and Natural Disaster (an upgrade of Cloudstrider with Botanomancer levels), named by the user,
  designed at GM8's start (GM8-4); 36 questions open.
- **2026-11-20, task 15's Stormwake rule and the bosses (WX15, WX16):** Stormwake Hills always rains (at least Light
  Rain, one level heavier at night, Thunderstorm at most; Control Weather overrides it for its hours); bosses whose
  mechanics do or could touch the weather are integrated with it when GM13, GM14 and GM16 port them, each asked then.
- **2026-11-20, the review before merging** (a fresh read of the branch): every milestone section's part of task 15 made
  complete (GM4's art, checks and needs, GM5's and GM7's needs, GM10's counts, GM17's numbers), the class counts at 259
  wherever task 15's three count, the new regions' battle arrangements GM4's (GM10 wires them), task 8's ids `W1`–`W35`,
  GM3-6's stray "red rarity" removed (red is a class rarity), `SITE_ICONS` with the Church's chapel; two questions it
  raised asked and answered: castle cities allowed in the new regions (GM4-9b, GM7 joining GP-9) and only battles in
  the open taking the weather (WX17).
- **2026-11-18, GM2 step 4b (the first humanoid's clip library, the branch `gm2-step4b`):** the 34 clips the user approved
  as data in `Tools/Models/humanoid/clips/`, their library in `models.pak` (`models/humanoid/clips`), held to the
  hand-over's list, the keying's rules, the ground and Blender on both bodies, six posed figures under `DetailedFigure`
  (two more back since GM2-P24's task); the figures' small state machine (`stand` looped, Q57); the figure mode's play list and
  label; the playing view for the user. The user's Q56, Q57, Q59 and the manager's GM2-P21–GM2-P24 recorded ("GM2's
  detail round"; `Docs/Game/Hero.md`); two requirements for GM3 and GM5 under their sections; three engine items
  ("Engine items the port will meet": the figure's ground, the stance loops' mask, a posed mesh's normals).
- **2026-11-20, GM2's engine task "the figure's ground" (GM2-P22, the branch `gm2-figure-ground`):** the engine item of
  that name done ("Engine items the port will meet"; `Docs/Game/Hero.md`, "How it works", "The figure's ground"): a
  clip's hips' place follows the playing body's legs and a figure stands by its soles, in the engine, the game's figure
  builder, the figure mode and Blender's side; the woman's references made again by the rule, the man's clips the same
  to the bit; the ground test bounds both bodies.
- **2026-11-21, GM2 step 9a (the shared sets and the human, the branch `gm2-step9a`):** the manager's approved art in the
  repo: the human's slender and strong builds, ten more faces, 38 hair styles, 12 beards, 16 head pieces, 72 marks (one per
  face), its 69 swatches and eight presets, in `models.pak` and `data.pak`; the user's Q65 as the faces a part's model fits
  (`look.part.model` version 2), the manager's GM2-P29 in the maker, GM2-P36 (each list in the approved order, "None"
  first) and the user's Q73 (a colour of one swatch shows no row). The user's Q61–Q65, Q73 and the approvals recorded
  ("GM2's detail round"; `Docs/Game/Hero.md`, "How it works", step 9a); one engine item ("Engine items the port will
  meet": the hair locks' seams up close, GM2-P35).
- **2026-11-22, GM2 step 10 (the branch `gm2-step10`):** the nine race emblems in the repo: the builder and the chosen
  outlines (Q66) in the humanoid family, the models in `models.pak`, their colours by one rule from the race's accent
  (GM2-P31) in the game and the scripts, their pictures in `ui.pak` (GM2-P34) on the sheet's seal and the carousel (Q71,
  Q72), held to Blender under the emblems' own limits (Q70; an engine item, "Engine items the port will meet"); Q67 (the
  live emblem rocks) for step 11. 5285 + 1084 = 6369 tests. (`Docs/Game/Hero.md`, "How it works", step 10.)
- **2026-11-22, GM2's engine task "the race packs" (the user's Q77, the branch `gm2-race-packs`):** a pack per race
  (`models.pak` and a `models-<race>.pak` per race, mounted right after it), the build's determinism (GM2-P44), before
  steps 9b–9e bring the races' models; the manager's GM2-P45 (a model races share stored once) and GM2-P46 (smaller model
  records later: "Engine items the port will meet") recorded (`Docs/Game/Hero.md`, "How it works", "The race packs").
- **2026-11-22, GM2's engine task "contacts kept" (GM2-P37, the branch `gm2-contact`):** the engine item "The figure's
  ground" widened by the manager and done ("Engine items the port will meet"; `Docs/Game/Hero.md`, "How it works",
  "Contacts kept"): a clip keeps its contacts with the ground on every body (the hobbit's toe-down feet, the Goliath's
  lying thighs, the strong builds' kneeling knees), the human's four builds now held to the man's ground bounds. 5389 + 1086 = 6475 tests.
- **2026-11-23, GM2 step 11 done** (a worker, the branch `gm2-step11`; `Docs/Game/Hero.md`, "How it works", step 11):
  the live figures of the sheet, the carousel and the maker, standing by their soles and facing the screen's left (Q68),
  and the carousel's live emblem, step 10's nine, rocking in 8 s (Q67, Q78) under their own light from the front (Q79),
  seen by the pictures' camera (Q80), held to Blender under a limit set of their own (Q81) at 640 px (the manager's
  GM2-P47); an empty panel for enemy-only races (Q69); the user's approvals of the three screens and of the live emblem
  ("GM2's detail round"); the manager's GM2-P33 (the engine item "the shadow atlas only where something receives
  shadows" done, and a view's renderer disposed with it); Q70's engine item joined by the turned live emblem ("Engine items
  the port will meet"). 5391 + 1131 = 6522 tests on the GPU and on lavapipe (47 new).
- **2026-11-23, GM2's task "the keying kit" (GM2-P23, the branch `gm2-keying-kit`):** the manager's clip keying scripts in
  the repo (`Tools/Models/humanoid/clips/kit/`; `make-humanoid.sh keys`, `measure`, `clip-video`), the 34 approved clips
  its output byte for byte, every clip measured before it is shown and held to the family's bounds (the worst the 34
  measure) (`Docs/Game/Hero.md`, "How it works", "The keying kit"). 5395 + 1131 = 6526 tests on the GPU and lavapipe (4 new).
- **2026-11-23, GM2 step 9b (the elf and the dark elf, the branch `gm2-races`):** the races' tools for all eight, the elf's
  and the dark elf's models, packs and data in the repo, both playable in the maker and live in the carousel and the
  maker; the user's Q74, Q76 and the
  approvals of 9b, the manager's GM2-P38 recorded ("GM2's detail round"; `Docs/Game/Hero.md`, "How it works", step 9b).
- **2026-12-02, GM2 step 9c (the dwarf and the hobbit, the branch `gm2-races`):** their models, packs and data in the
  repo, both playable in the maker and live in the carousel and the maker; the slot `shirt` and the manager's GM2-P49 (a
  race's titles of the maker's colour rows: the race record's version 2, `colourTitles`; the hobbit's "Waistcoat" and
  "Buttons"); the approvals of 9c recorded (`Docs/Game/Hero.md`, "Decisions", "How it works", step 9c).
- **2026-12-03, the user's Q83 built (its own commit after step 9e) and Q89:** the race carousel shows every race at its
  true size (one scale, the tallest's; one ground line), the maker's figure filling its panel as before; the carousel's
  figures held to Blender under a limit set of their own (Q89: the edges' mean 4.8, the hobbit drawn small)
  (`Docs/Game/Hero.md`, "How it works", "Q83: true sizes in the carousel"; "Questions from the steps").
- **2026-12-03, GM2 step 9e (the Half-Beast and the Goliath, the branch `gm2-races`):** their models, packs and data
  in the repo (the Half-Beast's ears and tails, its fur a colour of its own; the Goliath the tallest, its runes), both
  playable and live: all nine playable races have their looks, GM2's step 9 done (`Docs/Game/Hero.md`, "How it works",
  step 9e).
- **2026-12-03, the user's Q87 and Q88 (recorded by step 9e):** the hound's ears reworked to show above the hair
  (Q87); the manager's new shape approved, "Yes, use the new shape" (Q88), and taken into step 9e itself
  (`Docs/Game/Hero.md`, "Questions from the steps").
- **2026-12-03, the user's Q85 (recorded by step 9e):** the races' tails simulated like hair by GM3's engine part (a
  chain of bones each, resting on the ground, swinging in every clip), GM2's shipped rigid as approved; it answers step
  9d's finding on the tails in the death clip (`Docs/Game/Hero.md`, "Questions from the steps"; `Docs/Game/Style.md`).
- **2026-12-03, GM2 step 9d (the lizardman and the Merfolk, the branch `gm2-races`):** their models, packs and data in
  the repo (the lizardman without hair or beards, with crests and rigid tails, its belly a colour of its own; the
  Merfolk's hair and head pieces the human's, its scales and fins), both playable and live; open: the tails in the death
  clip, a finding for the user (`Docs/Game/Hero.md`, "How it works", step 9d).
- **2026-12-02, the user's Q83 and Q84 and the manager's GM2-P50 (recorded by step 9d):** the race carousel's live
  figures at their true sizes, the maker's filling the panel (Q83; built after 9e); "Belly", "Fur", "Fur tips" the game's
  titles of the new colour rows (Q84); the Merfolk Saltbraid's comparison owed to an engine task (GM2-P50); open: Q83's
  commit and that task (`Docs/Game/Hero.md`, "Questions from the steps", "Decisions").
- **2026-12-03, GM2-P50's task done and the user's Q86 (the branch `gm2-ink-contact`):** the Saltbraid's comparison back
  without an engine change: Blender's reference side had cancelled the join of the lizardman's and the Merfolk's
  figures for Freestyle (the glTF importer's bone shape sorted first), so their parts over the body were outlined; the
  harness fixed, their 22 ink references made again; the user chose the thin line the game draws (Q86), so those two
  races' approval sheets of 2026-11 showed those lines thicker than the game keeps (`Docs/Game/Hero.md`, "Questions from
  the steps", "How it works", "The figure joined for Freestyle").
- **2026-12-03/04, the manager's GM2-P51 and its task done (the branch `gm2-shader-build`):** a build never runs stale
  compiled shaders: the engine's build compiles them by content before it embeds them, the tests stop before any GPU
  work when the embedded ones aren't the sources'; no shader, limit or picture changed (`Docs/Game/Hero.md`, "Decisions",
  GM2-P51; "How it works", "The shaders' build").
- **2026-12-02, the user's Q82 (recorded by step 9c):** the widened limit sets `DetailedFigure`, `Emblem` and
  `LiveEmblem` tightened once after the last race step (9e), before GM2 is ticked, to the worst measured on either driver
  plus about a tenth; open until then (the sets' comments give the old measures) (`Docs/Game/Hero.md`, "Questions from
  the steps"). *Done 2026-12-04 with Q90's fix, below.*
- **2026-12-04, the user's Q90 and the manager's GM2-P52, with Q82's tightening (the branch `gm2-races`):** the cel
  shading at each sample ("Now, before the limits (Recommended)"): the line the band drew down the lizardman's legs in the
  carousel and the maker gone, every comparison of the shading nearer Blender or the same, band edges a fraction of a
  pixel crisper, the lines unchanged; a device without sample-rate shading keeps the shading as it was; terrain and water
  as they were; then the four widened limit sets tightened on the corrected pictures (`Docs/Game/Hero.md`, "Questions
  from the steps", Q90; "Decisions", GM2-P52; "How it works", "Q90 and Q82"; `Docs/Renderer-3D.md`, "Cel shading at
  each sample").
- **2026-12-04, GM2 step 13 done and the manager's GM2-P48 (the branch `gm2-step13`):** the new hero's flow end to end
  on the packaged game over the nine playable races (16 flows: both sexes, each race's own parts and the beards; Dev
  Mode's level up, Continue, the carousel through all 28 races), driven by the game's check option `--do` (GM2-P48: the
  page's own input, one step a frame, each logged) and read from its log, passing on the GPU and on lavapipe; the package
  rules for the race packs; the seal's fix; GM2's "Windows check" item and the checks by hand on Linux, for the user.
  10517 + 1375 = 11892 tests on the GPU and on lavapipe (40 new; `Docs/Game/Hero.md`, "Decisions", GM2-P48; "How it
  works", step 13; "Checks by hand on Linux"). GM2 ticked on the user's word the same day (the entry below).
- **2026-12-04, GM2 done and ticked on the user's word (docs only, the branch `gm2-tick`):** the user, asked by the
  manager with the question tool whether GM2 should be ticked now (all thirteen steps on `main`, 11892 tests passing on
  the GPU and on lavapipe, the new hero's flow 639 of 639 on both), answered "Tick it now (Recommended)": a docs round
  marks GM2 done, the user's eight checks by hand stay an open list as GM1's did, anything found becomes a task, and the
  port stops until the user's go for GM3 (`Docs/Game/Hero.md`, "Decisions", "GM2's tick"). GM2 ran from 2026-11-15 to
  2026-12-04; every step is on `main`, each one commit, from the design (`8a761b57`) to step 13 (`3c477eef`), with the
  engine tasks beside them (`Docs/Engine-Plan.md`, "Current task" and Progress, "GM2 done"); the full suite on `main`
  10517 + 1375 = 11892 tests, passing on the GPU and on lavapipe, none held; the end-to-end flow 639 of 639 on both;
  nothing of GM2 open. Recorded at the close: the user's Q75 (2026-11-21, the lizardman's front, "Paler plates, own
  colour"; built by step 9d, its answer recorded nowhere until now; "GM2's detail round"). Ticked under "Milestones".
  **What waits:** GM3 starts only on the user's go (GP-6), from GP-11 (its first work the engine part that swings hair,
  cloth, a little soft body and the races' tails, GM2's Q85) and its early answers ("Decisions for GM3"); GM3 is not
  started. **Left for the user:** the checks by hand on Linux, GM1's eight (`Docs/Game/Foundation.md`) and GM2's eight
  (`Docs/Game/Hero.md`), none run yet; "Windows check" items 1–11 (`Docs/Engine-Plan.md`; item 11 GM2's own); the older
  lists `Docs/Engine-Plan.md`'s "How to continue" names.
- **2026-12-04, GM3 started on the user's go (docs only, the branch `gm3-design`):** the user's "Go ahead" (the question
  tool, after GM2's tick) and GM3-7 (armour and items in the anime style too, the rarity ladder kept: "Decisions for
  GM3"); GM3's design doc `Docs/Game/Arms.md`, written from two surveys of the same day (the rules, the data and the
  screens; the engine and the art) checked against the code: the user's detail round Q1–Q16 (Q15 not the recommendation),
  three picture questions open for the manager to ask with samples (O1–O3), the manager's GM3-P1–GM3-P38, the design,
  the counts and 21 steps in five waves, the springs first. GM3's section above corrected where the code contradicts it
  (Exotic armour in Mythilium, 110 effect labels, 11 logos, 50 palettes, the rune slots' chances, the fifth check, the
  item rules outside 3222–4737, "each part once", the inventory's captures, armour on the fit bodies); the open items
  of GP-11 and Q59 answered ("What this plan leaves open"); the painter's long lists given the user's go (Q12, "Engine
  items the port will meet"). Step 1 (the springs) started the same day on `gm3-springs`.
- **2026-12-04, GM3's picture round (docs only, the branch `gm3-answers`):** the user's answers to O1–O3, asked by the
  manager with the question tool (four questions, O3 as two) and step 4's sample pictures (scratch on the PC), all as
  recommended: new-style items in the study's look everywhere, also in an old-style hero's hand (O1); new-style figures'
  own shadows on every view, so GM3's step 6b is made (O2); one shape per part and maker with each rarity adding finish
  and pieces, every part shaped by the item's rarity and coloured by its own material (O3); with the manager's GM3-P46
  (the mannequin's warm light grey) ("Decisions for GM3"; `Docs/Game/Arms.md`, "The picture round"). GM3's design is
  decided in full; step 4 done; wave 1 running (steps 1, 2 and 3 on their branches, none merged yet).
- **2026-12-05, GM3 step 3 done (the branch `gm3-step3`):** the forge's eleven tables (makers, materials, shapes, armour
  parts, weapon and armour types, stones, inks, runes, masterworks, natural weapons) as the game data library's records,
  220 entries written from the old game's tables and held to them, the masterworks' effects left to step 8 (GM3-P44);
  Q10's checks, a masterwork's shapes by the role in each place (Q10 corrected 2026-12-04, told to the user); an order on
  every kind as the races' (GM3-P45); `data.pak` made again; the kinds in the editor. 10519 + 1414 = 11933 tests on the GPU
  and on lavapipe (41 new; `Docs/Game/Arms.md`, "How it works", step 3).
- **2026-12-05, GM3 step 1 done (the branch `gm3-springs`):** the springs in the engine: spring chains swung by
  `VRMC_springBone` 1.0 with its cone and hinge limits (GM3-P47) and the ground, held to three-vrm 3.6.1 run in Node
  within 1e-9 m, then the engine's last pass turning a tail out of a collider or the ground (GM3-P48); a figure's
  springs at a fixed 1/60 s step (GM3-P39–GM3-P43); `ModelNode` v3 with the chains, colliders and limits from the
  joints' extras, the presets as records; the nine models packs made again for `model.node` v3 (GM3-P52); three-vrm's
  notice in the source (GM3-P53), its licence text in the packages and its credits row left to step 23 (GM3-P57). 10656
  + 1414 = 12070 tests on the GPU and on lavapipe (137 new); mutations 113, all killed; the end-to-end flow 639 of 639
  (`Docs/Animation.md`, "Spring bones"; `Docs/Game/Arms.md`, "How it works", step 1).
- **2026-12-06, GM3 step 2 done (the branch `gm3-step2`; wave 1 has landed with it):** the six fit bodies in the repo as
  mannequins and the fit woman's long hair as a part (`Tools/Models/anime/`, `Assets/Models/anime/`, not packed), each
  exactly the approved model; the lighten trial for GM3-P24 and the 34 clips' findings on the bodies recorded
  (`Docs/Game/Arms.md`, "How it works", step 2); the manager's GM3-P49, GM3-P50 and GM3-P51 (the second hand brought to
  the item, step 22), the user's Q17–Q20 (2026-12-05, with step 9's first batch) and step 23 (GM3-P57) recorded with it;
  the docs corrected where they said the repo is private (public on purpose, the user, 2026-12-05). 10686 + 1414 = 12100
  tests on the GPU and on lavapipe (30 new); mutations 35, all killed.
- **2026-12-06, GM3 step 7 done (the branch `gm3-step7`, worked on 2026-12-05):** `ForgeRules`, the old forge's rules on
  the records (the curves, the generators and `armCharacter`, every id grammar, the totals, prices, names and texts, the
  built items and templates, the natural weapons), held to seven new oracle modules case for case; a built item keeps
  its own spell effects in the forge's form and its masterwork by key, its `effect` list is step 12's (the manager's
  GM3-P54); the user's Q22 (Elven's weapons approved, 2026-12-06) recorded with it. 10686 + 1425 = 12111 tests on the
  GPU and on lavapipe (11 new); mutations 168, 156 killed, 12 that can't differ (`Docs/Game/Arms.md`, "How it works",
  step 7).
- **2026-12-06, GM3 step 8 done (the branch `gm3-step8`, worked on 2026-12-05):** the 85 artifacts and 5 key items as
  the game data library's records, written from the old files and held to them; every effect kind the old artifacts,
  weapons, armour and masterworks use, 103 new, 126 in all, each of the 110 the old label names labelled as the old one
  (GM3-P55); the forge's spell fields on `spell-cost-percent` and `spell-power-percent` (GM3-P56); the masterwork
  artifacts' levels and the artifacts' sum for the sheet (step 12 wires it); the masterworks' effects (GM3-P44);
  `data.pak` made again; the two kinds in the editor; GM2's copies of the race files following the data's record version
  (the manager's GM3-P59); the user's Q23 (Boreal Bolt's weapons approved) and Q24 (step 2's mannequins match the
  approved fit models), 2026-12-06, recorded with it. 10688 + 1489 = 12177 tests on the GPU and on lavapipe (66 new);
  mutations 115, 114 killed, 1 that can't differ (`Docs/Game/Arms.md`, "How it works", step 8).
- **2026-12-07, GM3 step 6 done (the branch `gm3-step6`, with 6b and 6c, worked on 2026-12-06):** new-style models in
  the study's look (each material's tones, band, highlight and glow; no hatching; the warm brown ink and lines where
  materials meet; O1, GM3-P14–GM3-P17), their own shadows on every view (O2) and step 9's glow screened over everything
  (Q28, GM3-P60), its spread 4.7 times the view's outline (Q30); the test item, the fit woman and a test blade with a
  glowing rune held to Blender; GM2's look and the lizardman's glow unchanged. Recorded with it: the user's Q25–Q28 (the
  ink, the old-style figures' shadows, an item in an old-style hero's hand, the glow; all as recommended), Q29 (Abyss's
  weapons approved, with step 9's batch) and Q30 (the glow's spread, as recommended), and GM3-P60 (`Docs/Game/Arms.md`,
  "How it works", step 6). 10776 + 1489 = 12265 tests on the GPU and on lavapipe (45 new); mutations 82, 76 killed,
  5 standing (three that can't differ, one the drivers make alike, one under every limit), 1 withdrawn with the rule it
  broke; the end-to-end flow 639 of 639.
- **2026-12-11, GM3 step 12 done (the branch `gm3-step12`):** the item rules (`ItemRules`: the old `getItem` for every
  family, a forged item's effects (GM3-P54), power, accuracy, crit, the equipment's defence, the equip rules with their
  messages, the labels, prices and details' rows) held to the old game on every case of the new oracle modules
  `item-rules` and `item-helpers`; the gear in the save (`actor.gear` in `actor.sheet` v2; `save.game` stays at v2, the
  gear unset meaning none: GM3-P30 amended, `Docs/Game/Arms.md`, "How it works", step 12); a GM2 save opens with no gear;
  on open the slots the race can't wear emptied and the checks GM3-P31 names; the sheet's two seams filled; the old
  checks' item and sheet halves as tests. Answered by the user on 2026-12-11 from the step's report: **Q72** (an item
  whose id the data doesn't know can't be taken off, as the old `unequipItem`, `app.js` 4116–4119: kept as the old game)
  and **Q73** (the new checks' messages after "That file is not a valid character save: ", "<id> is worn in 2 slots but
  carried once", "… in 1 slot but not carried", "the off hand holds the two-handed <id>, which the primary hand
  doesn't": kept as written); the manager's GM3-P30 amended the same day (`save.game` stays at v2, the gear field
  nullable). 10776 + 1514 = 12290 tests on the GPU and on lavapipe (25 new), tested on `ccc853ba`; mutations 101, 99
  killed, 2 that can't differ.
- **2026-12-12, GM3: the answers from the art steps (docs only, the branch `gm3-docs-answers`):** the user's Q32–Q39 and
  Q45–Q63 (step 9, 2026-12-11) and Q64–Q69 and Q74–Q81 (step 13, 2026-12-11 and 12) recorded in `Docs/Game/Arms.md` and
  in "Decisions for GM3"; step 9 done in the manager's scratch, step 13 running (the Church of Talos's approval next);
  the manager's art in scratch, its tools and what step 18 takes from it described (`Docs/Game/Arms.md`, "How it works",
  "The manager's art in scratch").
- **2026-12-12, GM3 step 11 done (the branch `gm3-step11`):** composite items: parts joined at points in the engine's
  items, a palette per item, part and garment, the race's size in the hand (`race.itemSize` v3, Q82; `data.pak` made
  again), the bow string's nock following the drawing hand by state with its arrow aimed at the grip (Q83), the rune
  glyphs on their slots glowing at 0.6 (Q84), the tones as optional fields on the forge's records (GM3-P68) and the
  palettes by step 9's rule; held to Blender's evaluation in six new gear scenes and to its render in one new scene
  (`Docs/Game/Arms.md`, "How it works", step 11); the user's Q82–Q84 and the manager's GM3-P68 and GM3-P71 with it.
  11174 + 1529 = 12703 tests on the GPU and on lavapipe (44 new), tested on `29cbdef1`; mutations 90, all killed; the
  end-to-end flow 639 of 639.
- **2026-12-12, GM3 step 15 done (the branch `gm3-step15`):** the inventory and its details as the old window, every
  text equal to the old game's (the new oracle module `inventory`), the pictures' boxes dark until the item pictures,
  the rail's Inventory enabled, 33 fixtures against Chromium (`Docs/Game/Arms.md`, "How it works", step 15). Answered by
  the user on 2026-12-12: Q89–Q95 with the step's captures (the look approved; a key item's picture box; the status line
  empty at first; the empty list's old width; three engine gaps for step 24; step 12's two texts left for later) and
  Q105 and Q106 with its report (two more gaps for step 24; the empty rune slot masked in the fixtures until then).
  11174 + 1647 = 12821 tests on the GPU and on lavapipe (118 new), tested on `f57016dc`; mutations 80, 77 killed, 3 that
  can't differ; the end-to-end flow 639 of 639.
- **2026-12-12, GM3 step 22 done (the branch `gm3-step22`):** the second hand's grip (GM3-P51): for the six clips
  holding an item in both hands (two-handed weapons, the crossbow, the bow) the second arm solved where a clip is bound
  to a body, so the second hand sits on the item as on the keyed man, the place times the item's size in the hand (Q2);
  out of reach the arm straight, counted; nothing changed on the keyed body; Blender's side the same. Answered by the
  user on 2026-12-12 from the step's report: **Q102** (the bow drawn to each body's own anchor at the cheek, across and
  along the bow as keyed), **Q103** (the string hand let go over 0.1 s after the shot) and **Q104** (the second arm
  against the body left for now; measured again at the races' sizes on 2026-12-13 and left), all as recommended
  (`Docs/Game/Arms.md`, "Questions from the steps"; "How it works", step 22; "Decisions for GM3" above). A hero's
  figure binds its clips at its race's size in the hand (Q82); step 11's two gear scenes' references made again at
  those sizes (the manager's GM3-P72, 2026-12-13). 11216 + 1647 = 12863 tests on the GPU and on lavapipe (42 new), tested on `73f18136`;
  mutations 66, 63 killed, 2 that can't differ, 1 the scenes file's writer can't see; the end-to-end flow 639 of 639.
- **2026-12-13, GM3 step 24 done (the branch `gm3-step24`):** the engine gaps steps 15 and 16 found against Chromium,
  closed as Blink 152 paints them (`Docs/Game/Arms.md`, "How it works", step 24; "Engine items the port will meet"): the
  SVG painter's fill, stroke and their kin from the cascade and its dashes (Q93), the faded rune slot's grayscale text
  and dashed borders side by side (Q105, Q111), an unused stable gutter left empty (Q94), the page clipped to the view
  less its scrollbars with the filters' clip expander (Q120); step 15's mask removed (Q106) and step 16's two (Q111,
  Q120), the fixtures passing without them (GM2's three empty-doll fixtures at 0.004–0.025 %, the narrow doll's two at
  0.011–0.030 %); 27 fixtures nearer Chromium, none further but where a mask came off. 11274 + 1704 = 12978 tests on the
  GPU and on lavapipe (57 new), tested on `98332e58`; mutations 57, 51 caught, 6 that can't differ or differ in
  anti-aliasing alone; the end-to-end flow 639 of 639 on the GPU (446 s).
- **2026-12-15, GM3: step 13's answers (docs only, the branch `gm3-docs13`):** the user's Q162–Q189 and Q197–Q209
  (2026-12-14) recorded in `Docs/Game/Arms.md` and in "Decisions for GM3", and Q85–Q88, Q107, Q112–Q118, Q122–Q128,
  Q130–Q132 and Q161 (2026-12-12 to 14, recorded with step 18's batch 2a) completed there and summarised here: step 13's
  heavy armour approved for all six makers that make it, in the repo with batch 2a, and its light armour for all seven;
  the clothing frame in progress on the Institute of Magic (Q199–Q208); step 20's "Hood up" switch (Q203) in its to-do;
  the manager's art in scratch and what step 18 takes from it brought up to date (`Docs/Game/Arms.md`, "How it works",
  "The manager's art in scratch"); GM2's Q85 named so where GM3's passages cite it.
- **2026-12-22, GM4-11 added (docs only, a cloud session):** a new open question for GM4's start, on the user's word:
  whether the regions are built as data so later map expansions need no code (GM4, "Open questions for the user"); 37 questions open.
- **2026-12-22, GM4 started; its design doc (docs only, step A0, the branch `gm4-design` from `4e4ac45e`):** the user's
  go for GM4 beside GM3's last steps, with up to six workers for both. `Docs/Game/World.md` written from four surveys
  made that day for the manager (the rules, data and save; the window, music and sounds; the engine, terrain and art;
  the weather and the new regions), each checked against the code by a second reader: the manager's GM4-P1 to GM4-P28,
  44 steps in five waves, the table of the old checks. GM4-11 to GM4-18 answered and recorded ("Decisions for GM4");
  GM4's section above corrected by what the surveys found; 65 questions open, 29 of them GM4's.
- **2026-12-22, GM4 step A6 done: the three new regions' drafts, approved (docs only, the branch `gm4-regions` from
  `e9f8a786`):** the Hollow Tors, the Starpit Plain and the Low City as a document and a data file each in
  `Docs/Game/New-Regions/`, checked by a script on the old game's own map rules; GM4-48 to GM4-53 answered and recorded
  ("Decisions for GM4"). No old journey by road gets slower; 10 of the 55 caravan trips get shorter. The old route
  planner's faults written down for step B2 (`Docs/Game/World.md`, "Faults of the old game", 9). 65 questions open, 29 of
  them GM4's, as before.
- **2026-12-23, GM4 step A3 done: the weather's rules (a cloud session, the branch `claude/eloquent-planck-snimdz` from
  `a331b902`):** a library in the game's data library and its tests, on a small made-up world; no screen and no data yet.
  GM4-22's "about 3 hours, 2 to 7 changes a day" needs larger, slower fronts than its table says (`Docs/Game/World.md`,
  "How it works", A3): to be said when GM4-22 is asked.
  Replaced by the A3 built on the PC beside it (below).
- **2026-12-25, GM3 step 18's batches 2b and 2c and the remakes done (the branch `gm3-step18e`):** the remade armour of
  every maker, the clothing of all seven that make it and Outlaw's shields in the repo (`Docs/Game/Arms.md`, "How it
  works", step 18, batches 2b and 2c and the remakes): 3,690 garments on the six fit bodies in 96 packs, 1,337 MB; the
  user's Q211–Q343 and Q383 recorded there ("Questions from the steps"; between them step 19's, still to come, Q382
  open) and summed up in "Decisions for GM3". Step 13 is done with it. 11,932 + 4,008 = 15,940 tests on the GPU and on
  lavapipe, in parts, tested on `5473ea4a` (the commit's files but the docs), and the end-to-end flow 752 of 752 on the
  GPU (1323 s). To come in GM3: step 19's artifacts, masterworks and gems and step 20, the hero wearing it.
- **2026-12-22, GM4 step A4 done: the old map's captures (the branch `gm4-captures` from `a331b902`):** the caravan's
  list, a caravan's and a boat's trip, a journey on foot under way and paused, night near and far, and the narrow window,
  from the old game in Chromium at 1 and 1.65, with a test of their own (`Docs/Game/World.md`, "How it works", A4). The 22
  captures of "The game-screen references" stay as they are.
- **2026-12-22, GM4 step A1 done: the old world's oracle (the branch `gm4-oracle` from `a331b902`):** regions, land,
  zones, routes on foot and by carriage, caravans, the boat, the clock, steps, corrected worlds and the hero's recovery
  measured on the old game's own code (nine modules, 2,314 cases), and the old 20 regions frozen as test data, for the
  rules' steps B1, B2, B3 and C1. 26 new game tests; the full runs' counts stand in the joined steps' entry.
  `Docs/Game/World.md`, "How it works", "A1".
- **2026-12-22, GM4 step A5 done: the world's records (the branch `gm4-records` on step A1's commit):** all the old
  game's map holds is data now: 27 settlements, 3 sites, 36 roads, 2 rivers, the zones, 86 painted names, 15 links and
  the land, each held to the old game (every road and river point to the last bit; zone, speed and carriage at 301,234
  points of the land). The three empty regions have their ids (`hollow-tors`, `starpit-plain`, `low-city`, GM4-48 to
  GM4-50); their content is step C8's. Stormwake's night is 20:00 to 05:00 (GM4-24). The four seasons of 30 days are data
  too (GM4-55, GM4-57), and so is what a climate has in each and how long a weather lasts (GM4-22, GM4-56). Still neutral, for
  the weather's steps A3 and B10: most of the weathers' easing, what each is elsewhere, fronts, slowdowns, the snow lines,
  winds and the climates' numbers. The full runs' counts stand in the joined steps' entry. `Docs/Game/World.md`, "How it
  works", "A5".
- **2026-12-23, GM4 step B4 done: the ground of the 17 regions, exported (the branch `gm4-ground` on step A5's
  commit):** what the old map draws its land from is in the repo as pictures and records: heights, 56 kinds of ground,
  colours, patterns, water, mist and clouds, and how thickly trees, rocks and houses stand. The look samples' answers
  GM4-32 to GM4-35 and GM4-60 recorded (upright, bright and clear, towns that grow with the land, closed crowns, the
  four seasons). The full runs' counts stand in the joined steps' entry. `Docs/Game/World.md`, "How it works", "B4".
- **2026-12-23, GM4 step B1 done: the continent's rules (the branch `gm4-continent` on step A5's commit):** what the ground
  is at any point (region, zone, levels, speed, whether the carriage may go there and why not, the nearest settlement,
  where a beaten hero is brought), the same as in the old game to the last bit, and by the same rules in the three new
  regions and in a mod's. The one difference, a point exactly on 16 of the straight lines between two zones, nobody
  can notice: a step beside the line it is gone. The full runs' counts stand in the joined steps' entry.
  `Docs/Game/World.md`, "How it works", "B1".
- **2026-12-22, GM4 step A2 done: the region crossfade in the engine's soundtrack (the branch `gm4-crossfade` from
  `a331b902`):** checked against the old `music.js` played live in Chromium. Measured first: the old game's music
  too stops dead now and then when it changes inside a fade, about 1 time in 14; GM4-19's text corrected so
  (`Docs/Game/World.md`, "Open questions"). Which theme plays where is step D3's. 65 questions open,
  29 of them GM4's, as before.
- **2026-12-22, GM4 step A8 done: the music always fades, sounds can be held, faded and stopped (the branch
  `gm4-crossfade`, on A2):** the engine's part of the map's rain, wind and waves; the editor's Stop stops sound
  effects too. GM4-19 and GM4-28 to GM4-31 answered and recorded. 60 questions open, 24 of them GM4's.
- **2026-12-22, GM4 step A3 done (the branch `gm4-weather`):** the weather's rules as a library with its tests, on a small
  made-up world; no numbers of the game's and nothing to see yet. The manager's GM4-P29. `Docs/Game/World.md`, "How it
  works", A3.
- **2026-12-23, GM4 step A3's second part and B10 done (the branch `gm4-weather`):** the user's answers on the weather built:
  four seasons, each region's weather from a real climate, random lengths by kind, fog that drifts off the water, Heavy
  Ash to 400 km; the climates', weathers' and seasons' numbers in the records, found by a script from the decided table and
  held to it by a test. Nothing to see yet. A cloud session had built A3 as well; this one stays, with that one's better
  ideas taken over. GM4's answers above recorded; 36 questions open, none of them GM4's. The full runs' counts stand in
  the joined steps' entry. `Docs/Game/World.md`, "How it works", A3.
- **2026-12-23, GM4 step B2 done: routes, the carriage's planner, caravans (the branch `gm4-routes` on step B1's
  commit):** the planner always looks for the fastest way (GM4-53), on foot and by carriage. On foot a journey is 8 %
  shorter than in the old game on average, by carriage 5 %, and none is slower; Dunecross to Nocturne Keep takes 2,895
  minutes instead of 4,234, as long as the way back. The caravans' ways, hours and fares are the old ones. Off the roads a
  way crosses only regions the hero has entered, as before (W30). The full runs' counts stand in the joined steps'
  entry. `Docs/Game/World.md`, "How it works", "B2".
- **2026-12-23, GM4 step C6 done and step C7's first part (the branch `gm4-models` on step B1's commit):** the map's trees,
  towns, castle cities, sites, ferry, wagon and landmarks as approved (GM4-64 to GM4-70) are in the game's packs, each for near,
  middle and far. Their colours by region and season are data (GM4-39, GM4-58), after the user's two lists of the same day:
  which region wears which look (GM4-71, by the kind of land) and where winter turns the land white (GM4-72, where it really
  snows). Next: the small scripted models (tufts, rocks, relics, houses), shown to the user before they go in. The full runs'
  counts stand in the joined steps' entry. `Docs/Game/World.md`, "How it works", "C7".
- **2026-12-24, GM4 step B9a done: the old themes' chords in their own key (the branch `gm4-music`, on A8):** a
  deliberate difference from the old game (GM4-78, "Correct them everywhere"), in every old region's, battle's and boss's theme
  that isn't in C (`Docs/Game/World.md`, "How it works", B9a).
- **2026-12-24, GM4 step B9 done: the title theme and the three new regions' music (the branch `gm4-music`, on B9a):**
  seven pieces of the game's own, chosen by the user by ear (GM4-77, GM4-79 to GM4-82, GM4-85 to GM4-87). When each
  plays is step D3's.
- **2026-12-24, GM4 step C9 done: the map's and the weather's sounds (the branch `gm4-sounds`, on B9):** steps, hooves,
  the boat, the caravan, rain, thunder, wind, hail, a destination set, an arrival and a region entered for the first time, chosen
  by the user by ear (GM4-109 to GM4-120). When each plays is step E2's.
- **2026-12-24, GM4 step B3 done: the world in the save (the branch `gm4-save` on step B2's commit):** a character's
  file now holds the time, the place, the journey, what they have opened, their carriage and the weather's seed.
  Characters made before open on Day 1, 08:00, in Alderkeep, otherwise as they were. A mod taken out doesn't cost a
  save: the hero stands on the nearest known ground. The other session's battle (GM5-P14) and shops (GM6-P10) can go
  into the save after this step. The full runs' counts stand in the joined steps' entry. `Docs/Game/World.md`, "How it
  works", "B3".
- **2026-12-24, GM4 step B3b done: an older character's file is kept once (the branch `gm4-save` on step B3's commit):**
  the first time the game writes a character an earlier version made, that file stays beside the new one, as
  `ser-alrik.dat.version-2`, and is never overwritten (GM4-90). Renamed back by hand it opens as before. Later changes
  to the save are covered without more work. The full runs' counts stand in the joined steps' entry.
  `Docs/Game/World.md`, "How it works", "B3", "An older character's file".
- **2026-12-24, GM4 step C1 done: time, stepping, recovery and trips (the branch `gm4-time` on step B3b's commit):** the
  rules of the clock and of travel. The hero is at the same place at the same minute at any frame rate, arrives to the
  minute, gets HP and Mana back by the hour, and a trip by boat or caravan is paid for and made in one, also when the
  player quits in the middle (GM4-28). The date reads "Summer 12 · 08:00" (GM4-63). Nothing in the game runs it yet: D1
  does. The full runs' counts stand in the joined steps' entry. `Docs/Game/World.md`, "How it works", "C1".
- **2026-12-24, GM4 step B5 done: the land that can grow, and the ground baked (the branch `gm4-land` on step B4's
  commit):** the continent's ground is 246 tiles in a pack of its own (`ground.pak`, 5.8 MB): heights, what covers the land, how
  far each shore is, one height for each lake, rivers in beds that only fall. A script lays the land of a new region into the
  sea without changing a cell of the old land. The user's GM4-75 (the grounds of neighbouring regions blend softly, up to three
  at a place) and GM4-76 (the Stoneveil's three regions are one mountain) recorded, and GM4-91: towns
  and roads that the old picture had in the water stand dry, with a little land round them. The full runs' counts stand
  in the joined steps' entry. `Docs/Game/World.md`, "How it works", "B5".
- **2026-12-24, GM4 step B8 done: the map's window (the branch `gm4-window` on step C1's commit):** the window with its
  header, date, light, places to go to, caravan's list, boat, carriage, frame, compass and scale bar, in every state and
  both themes, with the four small faults of GM4-28 that are the window's repaired. The land is one colour until the 3D
  map comes, and the sheet's Map button stays off until D1. The user's answers of 2026-12-24: in a low window the
  caravan's list takes the whole height (GM4-100), the carriage's button is coloured while the carriage is on (GM4-101).
  The full runs' counts stand in the joined steps' entry. `Docs/Game/World.md`, "How it works", "B8".
- **2026-12-24, GM4 step C7's second part (the same branch):** the map's 74 small models are in the game's packs, each group
  approved by the user the same day: relics (GM4-83, GM4-84 graves without a sign, GM4-88, GM4-89 banners red and blue mixed),
  rocks (GM4-93), grass, flowers, reeds, drifts, dunes and pool (GM4-94), and the houses, tents, fields, ruins and towers
  (GM4-99, with a darker roof in the Verdant Reach). Every region people live in has a house or tent of its own, seven of them new
  (GM4-96); the lone watchtowers are manned in seven regions and empty in four (GM4-97). Next: each region's town and castle city
  built of its own houses (GM4-95, "C: own houses inside"), shown to the user before they go in. The full runs' counts
  stand in the joined steps' entry. `Docs/Game/World.md`, "How it works", "C7".
- **2026-12-24, GM4's finished steps joined on `main` (the branch `gm4-stack`):** steps A1 to A5, A8, B1 to B5, B8,
  B9, C1, C7's first two parts and C9, one commit each, on top of GM5's and GM6's steps and GM3's armour. No decision of the
  user's changed by it. C7's third part and C8 follow on top of it, C2 when it is done. `Docs/Engine-Plan.md` says what the
  joining itself changed.
- **2026-12-24, GM4 step C7 done with its third part (the branch `gm4-models`):** each region's town and castle city is built of its own
  houses (GM4-95), 28 in all, approved by the user the same day (GM4-105, GM4-121). Seven regions have something of their own on
  the square or at the edge: Cinder Isle a fire bowl and a kiln (GM4-106), the Deep Desert a well and a great tent (GM4-107), the
  Saffron Expanse an oasis and a wind tower (GM4-122), the Crimson Divide the amber post and the council's tent (GM4-123), the High
  Stoneveil a cairn and a beacon (GM4-124), the Gloamfen Marsh the great lantern (GM4-125), the Bloodstone Coast dark red water in
  its fountain (GM4-126). The fields are green in spring, golden in summer, stubble in autumn and white in winter where it snows
  (GM4-104). The full runs' counts stand in the joined steps' entry. `Docs/Game/World.md`, "How it works", "C7".
- **2026-12-24, GM4 step C8 done: the Hollow Tors, the Starpit Plain and the Low City (the branch `gm4-regions` on
  steps B5's and B2's commits):** the three regions the old game left empty are records as approved (GM4-48 to
  GM4-52): two settlements each, zones, rivers and roads, joined to the Sunward Coast, the Alder Vale, the Verdigris
  Jungle and Duskpine by road. Ten caravan trips between old cities are shorter (Canopyhold to Ravenwatch 264 km
  instead of 1,302), no journey by road is slower. Their ground is grey until step D9; their music is step B9's, their
  climates are step B10's. The full runs' counts stand in the joined steps' entry. `Docs/Game/World.md`, "How it works",
  "C8".
- **2026-12-25, GM4 step C2 done: the map's camera, mouse, names and marks (the branch `gm4-camera` on step B8's
  commit):** the map zooms, drags and follows the hero, a click sets out and the held button steers, once D1 lets the
  hero travel. Names, marks, the flag and the hero's marker lie over the land, and the mouse has its three gauntlets.
  The user's answers of 2026-12-24: the look approved (GM4-127), over the whole continent only the regions' names
  (GM4-128), the marker larger there and without "You" (GM4-129), a caravan's road beside the list (GM4-130), the
  fingertip clicks (GM4-131), landscapes in capitals (GM4-132), "Crossing the Lostwater" (GM4-133); of 2026-12-25:
  "Entered the Verdant Reach." with a small "the" too, in every sentence of the map (GM4-134). The full runs' counts
  stand in the joined steps' entry. `Docs/Game/World.md`, "How it works", "C2".
- **2026-12-25, GM4 step B6, part 1 done (the branch `gm4-renderer` from `33d0a11d`):** the engine draws a region's thousands of
  trees, rocks and houses in one call for each material, and leaves out what the camera can't see (`Docs/Renderer-3D.md`, "Instances",
  "What a view leaves out"). The design's estimate of what trees cost held: 16,000 of 60 triangles 1.2 ms and 2.5 ms of shadows, of
  150 triangles 1.7 and 7.1. Nothing in the game uses it yet, and no picture changed. Next in B6: the continent's ground. The
  full runs' counts stand in the joined steps' entry.
- **2026-12-25, GM4 step D4 done: where trees, rocks and ruins stand (the branch `gm4-scatter` on steps C8 and C7):** 589,904
  things on the 20 regions, worked out by a tool from rules in the regions' records into a pack of their own (`scatter.pak`,
  4.6 MB), the same on every machine; a mod changes a rule and the game works its region out while it loads. As thick as on
  the old map, the woods closed. The user's answers of the day: the look approved, with the deepest forest in winter's own
  colours (GM4-135), white where it is broadleaf and green where it is pines (GM4-139); the Battlefield's weapons where the
  fighting was, 4,096 instead of 11,906 (GM4-136); the deepest forest darker and larger (GM4-137); the sea gets a bay up to
  Seabridge, made with step D2 (GM4-138). The full runs' counts stand in the joined steps' entry. `Docs/Game/World.md`,
  "How it works", "D4".
