# Statventure engine plan

Statventure is the engine for the BRUTAL port of Stat Fick. It's built on BRUTAL (C#, Vulkan 1.3).
The engine is finished, fully tested, before the game is ported onto it.

## How to continue (read this first)

**The plan's changes of 2026-11-20 (a cloud session, docs only, while GM2 goes on; nothing built):** GM3's and GM4's
questions answered ahead of their starts at the user's request, with the user's word GM3-6 (the higher an item's rarity,
the more fantasy its look) and the follow-up GM4-2b (`Docs/Game-Plan.md`, "Decisions for GM3" and "Decisions for GM4");
GM12 dissolved, the three new regions built by GM4 and filled in by GM6, GM9, GM10 and GM11 (GP-9); port task 15,
Weather, the user's new task, designed (WX1–WX17, "Decisions for task 15, Weather" below; `Docs/Port-Tasks/15_Weather/`;
GP-10), with three weather classes for GM8 (GM8-4). 36 of the plan's questions remain open.

**Current task (2026-12-25): GM3 (Arms and armour), step 18 done; left are step 20 (the live pictures in the screens),
step 19 (masterworks, Exotics, artifacts, key items, natural weapons and glyphs) and step 21 (end to end and GM3's
close).** Beside it on the user's PC GM4: steps A1 to A8, B1 to B5, B8 to B10, C1 and C7 to C9 are done in their own
branches; of all this only the cloud's own A3 is on `main`, which ours replaces. GM5 and GM6 are built in the cloud
session; all of pull requests 25 and 26 is on `main` (`91f5b61c`). **When GM3 is ticked, stop and wait for the user's
word on what follows.**

**GM3 in short.** Started on 2026-12-04; the user's go: "Go ahead" (2026-12-04, the question tool, after GM2's tick the
same day), with GM3-7 (armour and items in the anime style too, the rarity ladder kept; `Docs/Game-Plan.md`, "Decisions
for GM3"). **The design doc `Docs/Game/Arms.md`** (docs only, the branch `gm3-design` from `2c652631`), written from two
surveys made that day for the manager (the rules, the data and the screens; the engine and the art; in
`claude-work/gm3/design/` on the PC), each checked against the code: the user's detail round Q1–Q16 (2026-12-04; Q15 not
the recommendation: the doll's slots compact), picture round O1–O3 (2026-12-04, asked by the manager with step 4's
samples, all as recommended) and questions from the steps Q17–Q343 and Q383 (2026-12-05 to 23, with step 9's and step
13's batches, step 2's comparison sheets and steps 5's, 6's, 11's, 12's, 14's to 18's and 22's reports; Q17 not the
recommendation: the fit bodies' hands modelled closed, their fingers weighted to the hand by Q20; on the art Q34, Q35,
Q47, Q58, Q60, Q61, Q66, Q67, Q75, Q79, Q84, Q86, Q88, Q107, Q112, Q115, Q117, Q123, Q127, Q128, Q175, Q179, Q183, Q205
and Q206 not the recommendation either), the manager's GM3-P1–GM3-P73 (GM3-P1–GM3-P38 with the design, GM3-P46 with the
picture round, the rest on the steps' work; GM3-P54–GM3-P56 on steps 7 and 8's branches), what exists with the plan's
errors, the boundary, the method, the design (the forge's 13 kinds and 310 entries, the `effect` union v2, `ForgeRules`
and `ItemRules` held to the oracle, `actor.gear` in `actor.sheet` v2 with `save.game` staying at v2 (GM3-P30 amended),
the screens, the spring bones, the item model families, the item pictures, the fit bodies as mannequins, the look for
new-style models), the counts and 23 steps in five waves (step 22, the second hand's grip, in wave 3, GM3-P51; step 23,
the scroller's end and the credits, in wave 2, GM3-P57), and since then step 24, the engine gaps steps 15 and 16 found
(GM3-P69). In short: armour is fitted to the six fit bodies now and to the 54 bodies at their rework; until then the
hero's figure keeps its plain outfit and holds its weapons and shield, scaled to its race (Q1, Q2); armour's large
picture is worn by a plain mannequin in a warm light grey (Q8, GM3-P46, confirmed by Q68); pictures in the rows, the
details and the doll's slots, drawn once into stills, the details' turning (Q6, Q7, GM3-P19); the painter's long lists
fixed in the engine (Q12); new-style items in the study's look everywhere, also in an old-style hero's hand (bright
tones with each material's own shadow tone, no hatching, warm brown ink, lines where materials meet; O1); new-style
figures casting shadows on themselves on every view (O2, so step 6b is made); one shape per part and maker, each rarity
adding finish and pieces, every part shaped by the item's rarity and coloured by its own material (O3); pictures on
materials and painted faces wait for the first milestone that shows a new-style face (GM3-P21). **Landed:** step 3, the
forge's tables as records (`5b29c1b5`); step 1, the springs in the engine (`d9b2146d`); step 2, the fit bodies in the
repo as mannequins (`8afef84e`); step 7, `ForgeRules` (`68a51036`); step 8, artifacts, key items and the effect kinds
(`e07f188b`); step 23, the scroller's end and the credits (`1d599a69`); step 6, the tones and the ink for new-style
models (`1606ebec`); step 12, the item rules and the gear in the save (`f0340f80`); step 10, the painter's long lists
(`88cb6ac6`); step 5, the springs on the figures (`6e186471`); step 11, composite items (`8815a5b9`); step 15, the
inventory and the details (`8fc17151`); step 22, the second hand's grip (`9c73e6f5`); step 16, the paper doll and
equipping (`45c1996c`); step 24 (`71163b39`); step 14, the item pictures (`5b010955`); step 17, the Dev catalogue and
the sounds (`67e12547`); step 18's batch 1, step 9's weapons and casters (`2042444d`), batch 2a, step 13's heavy armour
and shields (`dc7707df`), and batches 2b and 2c with the remakes (2026-12-24); step 4, the manager's samples, done
before (scratch on the PC, `claude-work/gm3/samples/`). **The manager's step 9** (weapon and caster parts, Blender) is
done in his scratch on the PC (2026-12-11; `~/.cache/stat-fick-build/claude-work/gm3/step9/`, its `RESUME.md`) and in
the repo since step 18's batch 1: all eight makers' weapon parts approved (Roundtable as the pattern, Q19; Dwarven Q21,
Elven Q22, Boreal Bolt Q23, Abyss Q29, Hellmade Q32, Hearthforge after a rework Q33–Q36, Outlaw Q37–Q39), the casters'
parts (Q45–Q55), the club and the arrows (Q56–Q62), the flail's spring chain (Q18) and the weapons in GM2 heroes' hands
(Q63). **The manager's step 13** (armour, clothing, helmets and shields, Blender; 2026-12-11 to 21,
`claude-work/gm3/step13/`) is approved in full and in the repo since step 18: all the armour in its remade form
(Q278–Q338, Q343, Q383), the clothing of seven makers, the shields of six. Where the manager's art lives, its pinned
Blender and lock, its tools and what step 18 must take from it: `Docs/Game/Arms.md`, "How it works", "The manager's art
in scratch". **Waiting on the user, none blocking:** the checks by hand on Linux, GM1's eight
(`Docs/Game/Foundation.md`) and GM2's eight (`Docs/Game/Hero.md`), none run yet; "Windows check" below, items 1–11.
**Read next:** `Docs/Game/Arms.md` ("Decisions", "Steps", "How it works"), then `Docs/Game/Style.md`; the fit bodies are
in the repo (`Tools/Models/anime/`, `Assets/Models/anime/`, packed as mannequins since step 18's batch 2a), and step 4's
samples and steps 9's and 13's work in `claude-work/gm3/` on the PC (a cloud session can't see them).

**Beside it, in cloud sessions (2026-12-23): GM4, GM5 and GM6, each on the user's go.** All of it is code, data and docs a
machine without a GPU can make; every design doc has its steps with what each needs, its open questions and a Status.
- **GM4** (`Docs/Game/World.md`): the weather's rules (step A3) and the three new regions' designs (A6) are there. Open:
  GM4-19 to GM4-47.
- **GM5** (`Docs/Game/Combat.md`): the old battle's results, a fighter's numbers, the turn, the blows, items and traps (A1 to A5), rewards and the end (A9), the figures'
  battle machine (B1), skinning once a mesh (B2: its times on the PC are owed), the old
  screen's captures (C1), statuses and reactions (A6), the classes' effect kinds (A8), the enemies' judgement (A10), the battle's screen (C2), its stage with the figures (C4), the log (C3), its settings (C5), the first
  samples of looks (D1) and all the sounds' candidates (D5), both chosen on 2026-12-24 (the drawn looks; the first sound each) and on. **Next:** what the user's answers change ("Decisions", GM5-57 to GM5-121), then the other looks (D2 to D4).
- **GM6** (`Docs/Game/Towns.md`): the old towns' results, the records of consumables, ingredients and recipes, the shops' goods,
  buying and selling, the anvil, the Apothecary (A1 to A6), the old windows' captures (B1), the shop window (B2), the anvil's tab (B3), the
  Apothecary's window (B4), Use in the pack (B5's first part), all of it checked against the old checks, faults and decisions and played end to end (D1's first part). The rest of B5, A7 and A8 wait for GM4, the rooms and models for Blender. The chosen sounds are in (C7). **Next:** what the user's answers change ("Decisions", GM6-46 to GM6-73).
  Open: GM6-15.

**Before it (2026-12-04): GM2 (The hero: the character sheet, races and looks) is done and ticked on the user's
word.** GM2 ran from 2026-11-15 (the user's go) to
2026-12-04 on its design doc `Docs/Game/Hero.md` (the branch `gm2-design` from `8c7d07d`, `8a761b57`: the design and
thirteen steps, step 9 as 9a–9e, in five waves). Its decisions: the user's GM2-1–GM2-8 and GP-8 (2026-11-15), the
detail round Q1–Q42 (2026-11-15) and the questions from the steps, Q43–Q90 (2026-11-15 to 2026-12-04), in
`Docs/Game-Plan.md` ("Decisions for GM2", "GM2's detail round", Status) and Hero.md ("Decisions"); GP-11 with
GP-11a–GP-11j (2026-12-02), the style after GM2, in `Docs/Game-Plan.md`, "Decisions for the plan"; the manager's
GM2-P1–GM2-P52 (2026-11-15 to 2026-12-04), in Hero.md, "Decisions"; nothing of GM2 is open. **The user's word for the
tick** (2026-12-04, the question tool; Hero.md, "Decisions", "GM2's tick"): asked whether GM2 should be ticked now, all
thirteen steps on `main`, 11892 tests passing on the GPU and on lavapipe and the new hero's flow 639 of 639 on both:
"Tick it now (Recommended)": a docs round marks GM2 done, the user's eight hand checks stay an open list as GM1's did,
anything found becomes a task, and the port stops until the user's go for GM3. **On `main` (`3c477eef`), each one
commit from the design to step 13** (Progress, "GM2 started" to "GM2 done"; Hero.md, "How it works" and Status): the
character sheet with the hero's live 3D figure, the actor record and its rules held to the old game by its oracle, the
28 races' records, the race carousel and the character maker, `save.game` v2, the game's look, the humanoid rig family
with its 34 clips and their keying kit, all nine playable races with their looks (a models pack per race), the nine
emblems and seven sounds, with the engine tasks the steps needed; the looks, clips and sounds approved by the user.
**The full suite on `main` (`3c477eef`) is 10517 + 1375 = 11892 tests (the engine's project and the game's), passing on
the GPU and on lavapipe, none held** (2026-12-04, step 13's runs on its final tree `f4e37c3e`, which differs from
`3c477eef` in docs only; GM2 started at 4695). **The end-to-end flow** with GM2's new hero's flow over the nine races
(the game's `--do`, GM2-P48): 639 of 639 on the GPU (425 s) and on lavapipe (784 s). **The packages at
`2026.12.4.2`:** the game's Linux archive 113.1 MB (64 files) and Windows 109.2 MB (57), the editor's Linux 41.9 MB (51)
and Windows 38.1 MB (44). **For the user, none blocking:** the checks by hand on Linux, GM1's eight
(`Docs/Game/Foundation.md`) and GM2's eight (Hero.md), each doc's "Checks by hand on Linux", none run yet; "Windows
check" below, items 1–11 (item 11 GM2's own; nothing of GM2 has run on Windows; item 1 holds the Windows side of
GM2-P51's shader build, unchecked); the older lists the paragraph "Before it (2026-11-15)" names. **Later tasks GM2
leaves:** the hair styles' zero-area triangles drawn as specks ("Small tasks left from earlier milestones");
`terrain.frag` and `water.frag` shading once per pixel, GM2-P52's known difference (`Docs/Renderer-3D.md`, "Cel shading
at each sample"); the rigid tails (GM3's step 5 gives them chains, Q85); the sound's underruns at the game's start, a
task only if a person hears something (Hero.md, "Checks by hand on Linux", item 8); the engine items GM2's steps found,
in "Small tasks left from earlier milestones" and `Docs/Game-Plan.md`, "Engine items the port will meet". GM2's record
is Hero.md. **Next was GM3** (Arms and armour: the forge, artifacts and the inventory; `Docs/Game-Plan.md`, GM3), its
five questions and GM3-6 answered early (2026-11-20): started 2026-12-04 on the user's go (the paragraph above).

**Before it (2026-11-15): GM1 (Foundation) is done and ticked.** GM1 ran from 2026-11-13 (the user's go) to 2026-11-15 on its design doc
`Docs/Game/Foundation.md` (docs only, the branch `gm1-design` from `2bd4da9`, `52958e2`: GM1's section of
`Docs/Game-Plan.md` checked against the code of the old game and the engine, the design and twelve steps, 1a, 1b and
2–11, in four waves). Its decisions: the user's GM1-1–GM1-13 (2026-11-12) and the detail round Q1–Q34 with Q16b
(2026-11-13 and 2026-11-14), in `Docs/Game-Plan.md`, "Decisions for GM1" and "GM1's detail round"; the manager's
GM1-P1–GM1-P19 (2026-11-13) and GM1-P20 and GM1-P21 (2026-11-15, raised by step 11), in Foundation.md, "Decisions";
nothing is open. **Every step is on `main`, each one commit** (Progress, "GM1 started" to "GM1 done"; Foundation.md,
"How it works" and Status), in the order merged: 3 the 28 icons' outlines in the "Engraved" style the user picked
(`d5d684d`; assets and tools, no full run due); 4 the eight interface sounds, approved by ear, in `audio.pak`
(`8acdc5a`, 3738 tests); 2 the game's program (`Game/Statventure.Game`) and its real data library
(`Game/Statventure.Game.Data`) in place of the sandbox and the stand-in, the seams, the game's own test project
(`a7390ad`, 3738 + 29 = 3767); 5 the save record `save.game` v1, `settings.json`, the session and the randomness service
(`41df6e1`, 3739 + 200 = 3939); 1a today's stylesheet in the engine and in `ui.pak` (`eec6576`, 3870 + 200 = 4070); 6
the mod check at start, shared with the editor's save (`46fc451`, 3920 + 217 = 4137); the flaky audio test, the test's
sink paced (`714be21`, 4137); 7 the icons in the engine (`f22f048`, 3984 + 223 = 4207); 1b the recapture of the 11
states at 1 and 1.65 from today's old game (`cde21a4`, 4010 + 223 = 4233); 6b the mod check's cost at start, no result
changed (`cc65fcb`, 4019 + 223 = 4242); the top layer's LCD text, the user's Q31: an iframe, not the engine, and
PaintReference's main-frame mode (`96164e7`, 4036 + 223 = 4259); 6c the checks' walk passing by what can't report
(`8077dfa`, 4040 + 223 = 4263); 8 the game's document, windows, dialogs and commands (`acffb2a`, 4047 + 300 = 4347); 10
the settings screen with the mod list, the slot list, the damaged-save question and the file picker (`5353034`, 4047 +
406 = 4453, 8 held: the picker's fixtures at 1.65, Q34); 9 the start screen, the character's page and its top bar, the
in-game menu and About (`8be4a88`, 4080 + 491 = 4571, 11 held: step 10's 8 and its own 3, the light start screens at
1.65); the engine task of Q34, layout units at a fractional scale, every hold lifted (`b357aef`, 4123 + 489 = 4612, 0
held); the start dialog drawn grey, a layer reading its target's colours (`9155a87`, 4127 + 551 = 4678); the flaky
tests, the single instance's waits off the thread pool and the slot tests flushing (`37960d4`, 4127 + 554 = 4681); 11
end to end, the package check and the Windows items (`57a88f7`, 4130 + 565 = 4695). The looks of steps 3, 8, 9 and 10
and the sounds of step 4 were approved by the user. **The full suite on `main` (`57a88f7`) is 4130 + 565 = 4695 tests
(the engine's project and the game's), passing on the GPU and on lavapipe, none held, none skipped** (2026-11-15, step
11's runs, inside a headless Wayland compositor under the shared lock; M12 ended at 3720). **The end-to-end flow** is
the game's own (`Tools/Scripts/end-to-end.sh`, with GM1-P20's `--run` and GM1-P21's lines): 241 of 241 expectations on
the GPU (with `--publish`) and on lavapipe. **The packages at `2026.11.15.11`:** the game's Linux archive 42.8 MB (54
files) and Windows 39.0 MB (47), the editor's Linux 41.8 MB (51) and Windows 38.0 MB (44) (`check-packages.sh`: its
rules and the listings unchanged). **For the user, none blocking:** the eight checks by hand on Linux (Foundation.md,
"Checks by hand on Linux"); "Windows check" below, items 1–10 (item 10 GM1's own; nothing of GM1 has run on Windows);
M12's by-hand list, still open (the paragraph below, "For the user to check by hand"); M11's by-hand checks (a)–(e),
still open ("Small tasks left from earlier milestones"); the end-to-end flow under the cloud's Xvfb (not run); the first
real draft release, only on the user's word (`Tools/Scripts/release.sh`). **The small tasks GM1 found** are in "Small
tasks left from earlier milestones": 23 open, no go yet (from "The engine's `Settings` can't make a key absent again",
step 5, to "The audio warm-up renders three themes no one hears at every start", step 11, its question for GM4; the last
five recorded there at GM1's close from their steps' entries: no `float` layout, the editor's fixture writer and a
comment, a `calc()` whose percentages come to 0, `Docs/Editor.md`'s zoom limits, the audio warm-up), and one closed by
Q34's task ("A text field's text 1 px low at 1 …", step 1a), which closed M11's "Control labels a device pixel low at
1.65" too. **The old game was frozen** for the recapture from 2026-11-13 until the manager's ok of 2026-11-15 (the user,
2026-11-13: "Old game wont be touched until you give the ok, except if you need something"; the ok given with GM1's
closing report, the recapture on `main` since 2026-11-14, `cde21a4`; nothing in `old-game/` changed during GM1). A later
change to the old game makes the game-screen references stale again (they would be captured again as step 1b did), and
later milestones check against the old game as it is then. The user also said on 2026-11-13: "I dont plan to open the
game until finished" (Foundation.md, "Decisions"). **Next was GM2** (The hero: the character sheet, races and looks;
`Docs/Game-Plan.md`), its questions (GM2-1–GM2-5) asked first when the go was given (GP-6): started 2026-11-15 (the
paragraph above).

**Before it (2026-11-12): M12 (packaging) is done and ticked; the engine waits for the user's go for the next
milestone.** M12 ran from 2026-11-08 (the user's go, "Then start with M12") to 2026-11-12 on its design doc
`Docs/Packaging.md` (decisions M12-1–M12-12 and Q1–Q30, "Decisions for M12"; every M12 choice asked, the editor's
packaging included). **Its eight steps are on `main`** (Progress, "M12 step 1" to "M12 step 8"; `Docs/Packaging.md`,
"How it works" and Status): 1 the version and invariant globalization (`m12-step1`, 3511 tests); 2 logs and crash files
(`m12-step2`, 3544); 3 publishing, the archives and their check, `editor.ps1` (`m12-step3`, scripts, 3511 at its runs);
4 the engine's embedded Lato and BRUTAL logo, the splash and the credits, with Chromium's shrunk images first
(`m12-step4`, 3625), and its follow-up crediting Chromium (`m12-step4-credits`, 3626); 5 the splash before `Load` and
the crash window (`m12-step5`, 3658); 6 the editor as a download of its own (`m12-step6`, 3719); 7 the release script
and its text (`m12-step7`, scripts, the suite unchanged); 8 end to end and the Windows items (`m12-step8`, 3720). **The
full suite on `main` is 3720 tests, passing on the GPU and on lavapipe, nothing held** (2026-11-12, inside a headless
Wayland compositor under the shared lock; "How each step is finished", item 1). **The packages at `2026.11.12.1`:** the
game's Linux archive 45.1 MB (72 files) and Windows 41.3 MB (65), the editor's Linux 41.8 MB (51) and Windows 38.0 MB
(44) (`Tools/Scripts/publish.sh`, checked by `check-packages.sh`; `end-to-end.sh` runs the two Linux ones as a player
and a modder would, 157 expectations, on the GPU and on lavapipe). **The first real draft release on GitHub is made only
on the user's word** (`Tools/Scripts/release.sh`; its dry run against the real repo works, Packaging.md, step 7). **For
the user to check by hand:** on Linux, the programs in a real window (the splash, About, the crash window's Copy and
"Open logs folder", "Where is Stat Fick?" chosen with the mouse and the keyboard, Game folder… and its restart message,
About scrolled with the wheel), and the end-to-end flow in the cloud's setup (Xvfb; not run there); on Windows, "Windows
check" below, items 1–9 (item 9 M12's: both zips from Explorer, the logs, the crash window and no Windows Error
Reporting, the editor finding the game, SmartScreen, the Visual C++ runtime, `publish.ps1` and `editor.ps1`, a mod made
and loaded). **Also open, none blocking, each waiting for the user's go:** M11's by-hand checks on Linux, (a)–(e) in
"Small tasks left from earlier milestones" (the editor in a real window, real drops and closes, the preview's sound by
ear, saving, step 14's mod by hand); and the small tasks with no go yet in the same list (among them M11's engine
findings). **Next, on the user's go: the port of the game**
(`Docs/Port-Tasks/`, read its README first; "Open questions for later milestones", "At port time"); **the open question
for the user:** whether the approved port tasks 10, 12, 13 and 14 are built while porting or after the faithful port
(left open since 2026-11-05). Before M12: M11 (editor foundation) done 2026-11-08 (3496 tests; Progress, "M11 done";
"What M11 leaves for the port" below), M10 (scene and sequencer) 2026-11-05 (the proof cutscene approved by the user),
M9 (assets and data) 2026-11-03, M8's music listened to and approved 2026-11-02 (Progress). Nothing since 2026-10-30 has
run on Windows ("Windows check"). The project is one git repo (`../`, see `../CLAUDE.md`), on the public GitHub repo
`github.com/Vatrix33/statfick` (public on purpose, the user's word of 2026-12-05); the user's tasks for the port are in
`Docs/Port-Tasks/`, read when the port starts ("Decision on the user's tasks for the port"; "Open questions for later
milestones", "At port time"); tasks 1–9 are done in the old game, task 11 in the old game for its races, and tasks 10,
12 and 13 are designed and approved for the port to build (the paragraphs below); task 14 (Dungeons) is built during
the port itself (DG1), and so is task 15 (Weather), the last (WX1).
**The game's milestone plan was written on 2026-11-12 (`Docs/Game-Plan.md`, GM1–GM18, after a survey of the whole
repo; its GP-1 answers the open question above: the reworks are built in while porting), its open questions are being
asked, and GM1 starts on the user's go.**
**Port task 14, Dungeons, is built during the port itself (the user, 2026-11-12, a cloud session; DG1):** nothing of it
is built in the old game and nothing of it is built or drafted now. Only its design questions are asked now, all of
them, and their answers recorded in "Decisions for task 14, Dungeons" below (the user: "I dont want you to do the task,
i want this done during the port itself (Please document that fact). I want you do ask me all design questions needed
and document them as well"). The port builds it from `Docs/Port-Tasks/14_Dungeons.txt` and those decisions ("At port
time"). What the old game has for it and what it lacks (checked 2026-11-12) are listed at the start of that section.
**All its design questions are answered (DG1–DG74, 2026-11-12):** the rules and main choices now, the content (enemies,
bosses, items, numbers) drafted at port time for the user's approval (DG2; the list at the section's end). **Its two
classes were then designed at the user's request and approved (DG75–DG78):** the Dungeon Delver (5 levels, blue) and
the Throwing Specialist (6 levels, no colour) are at the end of task 10's drafts, which now hold 256 classes, 252 for
players (259 and 255 once task 15's three are designed at GM8's start, WX11); `Docs/Port-Tasks/14_Dungeons/Classes.md` is their record. Among the answers: the nine dungeons' places (DG5) and three more (harpies in the rocky highlands, Nocturne Keep as the
vampire dungeon with Ravenwatch's quest opening the keep to non-vampires, dragons on the Stoneveil Summit; DG51–DG74);
the smithing materials made into items that cut reforging to them by 75% (DG26, DG29–DG32); a 3D dungeon overview
(DG69).
**Engine work goes on uninterrupted**; don't count task 14 as the engine's current task.
**Port task 13, New Classes, is designed and approved, for the port (2026-11-12, a cloud session),** like task 10:
not built in the old game (NC1). 79 new classes (NC2): the task's 37 by focus (4 melee, 4 ranged, 4 spells, 4 from the
rogue's path, 2 for each of the six pairs, 9 without a focus) and 42 more chosen to fill gaps, so that players can
acquire 250 (171 of task 10's 175 could; Raid Boss, Beast, Great Beast and Monster can't be had); with task 14's two,
252. Each focus class builds on its path, from any class on it (NC3), and each is built in its own shape (NC11). One
draft of identity, levels, requirements and rarity (NC4), approved with the user's notes (NC6–NC9), then the features
as a sample of four and seven batches (NC10–NC18), all approved (NC19). **They are now at the end of task 10's two
drafts** in `Docs/Port-Tasks/10_Class_Rework/` (254 classes there then, 250 for players; 256 with task 14's two; NC5, NC19); the drafts in
`Docs/Port-Tasks/13_New_classes/` stay as the task's record. Rarity: 51 without a colour, 22 blue, 4 purple, 1 gold,
1 red: the Limitbreaker, the second red class (NC6). For the port besides: the hooded man offers no red class while the
player is Level 99 or lower (NC7, "At port time"), and the new counts, requirement kinds and the Moonfang key item the
requirements use (listed at the end of task 13's part of the draft). Decisions NC1–NC19 in "Decisions for task 13, New
Classes" below. **Engine work goes on uninterrupted**; don't count task 13 as the engine's current task.
**Beside the engine, old game only (2026-11-06): port task 2, Guild Rework, is done in the old game**, as task 1 was
(the user's answer G1, "Decisions for task 2, Guild Rework" below; built on the cloud branch `claude/fervent-carson-f5ol9s`
and merged through a pull request). The port doesn't build it again; only its two guild interiors, placeholder art, are
remade (`Docs/Port-Tasks/README.md`). It touches only `../old-game/` (its scripts, markup, stylesheet, Courier's class file and
test client) and these docs, never the engine: the engine's tests read from the old game only its fonts,
`classes/Black Knight.json` and the image and SVG files their saved captures name, none of which changed, and use their
own copy of the stylesheet, so `Tools/Scripts/test.sh` was not run for it (the cloud session had no .NET). **Engine work
goes on uninterrupted** (M11 on the user's go, the background-layer branch); don't wait for task 2, and don't count it
as the engine's current task. How it's built, its checks and their results: `../old-game/Docs/Notes.md`, "Guild
Rework"; `Docs/Port-Tasks/README.md` lists its placeholder art.
**Beside the engine, old game only (2026-11-06): port task 3, Shop Rework, is done in the old game**, as tasks 1 and 2
were (the user: "same rules apply"; decisions R1–R29 in "Decisions for task 3, Shop Rework" below; built on the cloud
branch `claude/fervent-carson-f5ol9s`, merged through a pull request). The port doesn't build it again; only its
placeholder art is remade (`Docs/Port-Tasks/README.md` lists it). It touches only `../old-game/` (its
scripts, markup, stylesheet, consumables and test client) and these docs, never the engine (the engine's tests read
none of what changed), so `Tools/Scripts/test.sh` was not run for it. **Engine work goes on uninterrupted**; don't count
task 3 as the engine's current task. How it's built, its checks and their results: `../old-game/Docs/Notes.md`, "Shop Rework".
**Beside the engine, old game only (2026-11-06): port task 4, Artifact Rework, is done in the old game**, as tasks 1–3
were (decisions A1–A32 in "Decisions for task 4, Artifact Rework" below; built on the cloud branch
`claude/fervent-carson-f5ol9s` and merged through pull request #10, with task 6, on 2026-11-06). The port doesn't build it again; only
its placeholder looks are remade (`Docs/Port-Tasks/README.md`). It touches only `../old-game/` (its scripts, artifact
data and test client) and these docs, never the engine (the engine's tests read none of what changed), so
`Tools/Scripts/test.sh` was not run for it. **Engine work goes on uninterrupted**; don't count task 4 as the engine's
current task. How it's built, the approved list, its checks and their results: `../old-game/Docs/Notes.md`, "Artifact
Rework".
**Beside the engine, old game only (2026-11-06): port task 6, New Areas, is done in the old game**, as tasks 1–4 were
(decisions N1–N10 in "Decisions for task 6, New Areas" below; the Abyssal Rift in Gloamfen Marsh and its six enemies;
built on the cloud branch `claude/fervent-carson-f5ol9s` and merged in the same pull request as task 4, #10, on 2026-11-06, N8). The port
doesn't build it again; only its placeholder looks are remade (`Docs/Port-Tasks/README.md`). It touches only
`../old-game/` (its scripts, enemy files and test client) and these docs, never the engine (the engine's tests read
none of what changed), so `Tools/Scripts/test.sh` was not run for it. **Engine work goes on uninterrupted**; don't count
task 6 as the engine's current task. How it's built, its checks and their results: `../old-game/Docs/Notes.md`, "New
Areas".
**Beside the engine, old game only (2026-11-06): port task 5, New Masterworks, is done in the old game**, as tasks 1–4
and 6 were (decisions M1–M26 in "Decisions for task 5, New Masterworks" below: Sparkling enemies, Treasure Seeker,
Moneyshot, Lament, Noble Hero, the Hexbane Coat and the Shadow Crystal drop; built on the cloud branch
`claude/fervent-carson-f5ol9s` and merged through pull request #11, one for the whole task, on 2026-11-06, M25). The port doesn't build it
again; only its placeholder art is remade (`Docs/Port-Tasks/README.md`). It touches only `../old-game/` (its scripts,
stylesheet, artifact data, one enemy file and test client) and these docs, never the engine (the engine's tests read
none of what changed), so `Tools/Scripts/test.sh` was not run for it. **Engine work goes on uninterrupted**; don't count
task 5 as the engine's current task. How it's built, its checks and their results: `../old-game/Docs/Notes.md`, "New
Masterworks". It also makes Doctor's Orders (task 3) the white robe R11 asked for: masterwork armor now wears its
recorded colour.
**Beside the engine, old game only (2026-11-06): port task 7, New Game Plus, is done in the old game**, as tasks 1–6
were (decisions L1–L33 in "Decisions for task 7, New Game Plus" below: Limitless, the Exotic rarity, Exium and the five
Exotics; built on the cloud branch `claude/fervent-carson-f5ol9s`, one pull request, L22, merged as #12 on 2026-11-06,
`0d8e175`). The port doesn't
build it again; only its placeholder art is remade (`Docs/Port-Tasks/README.md`). It touches only `../old-game/` (its
scripts, markup, stylesheet, eleven boss files and test client) and these docs, never the engine (the engine's tests
read none of what changed), so `Tools/Scripts/test.sh` was not run for it. **Engine work goes on uninterrupted**; don't
count task 7 as the engine's current task. How it's built, its checks and their results: `../old-game/Docs/Notes.md`,
"New Game Plus: Limitless and the Exotics".
**Beside the engine, old game only (2026-11-07): port task 8, Map Rework, is done in the old game**, as tasks 1–7 were
(W1; decisions W1–W35 in "Decisions for task 8, Map Rework" below; built on the cloud branch
`claude/fervent-carson-f5ol9s`, one pull request). One continent laid out as the user's approved draft 6 (W26, kept with
its scripts and every region's place in `Docs/Port-Tasks/8_Map_Rework/`), every region whole and 1.4 times larger, a
natural coast with two inland waters and no barriers between neighbours, Cinder Isle 250 km out with the 12.6-hour boat,
fog over regions not yet entered, walks across regions (off the roads only through entered ones, W30), the music's
crossfade, the boat trip on the map, the mountain's fog and clouds, the caravan and the horse carriage. Its three new
regions are empty in the old game (walkable, no encounters, parchment marked "Uncharted") and are made in the port
(W27–W29). The port doesn't build it again; left for it: the map's placeholder looks, remade in its 3D map, and the three
new regions (`Docs/Port-Tasks/README.md`), and the region crossfade for the engine's soundtrack, which switches themes
as music.js did before task 8 (`Docs/Audio.md`, "Theme API"). It touches only `../old-game/` (its scripts, markup, stylesheet and test
client) and these docs, never the engine (the engine's tests read none of what changed: the fonts, `classes/` and the
images their captures name are untouched), so `Tools/Scripts/test.sh` was not run for it. **Engine work goes on
uninterrupted**; don't count task 8 as the engine's current task. How it's built, its checks and their results:
`../old-game/Docs/Notes.md`, "Map Rework: one continent".
**Beside the engine, old game only (2026-11-07): port task 9, Potion Rework, is done in the old game**, as tasks 1–8
were (decisions P1–P31 in "Decisions for task 9, Potion Rework" below; on the cloud branch `claude/fervent-carson-f5ol9s`,
in the same pull request as task 8, P1). The Apothecary in every settlement (potions, ingredients, brewing, recipes,
selling), 40 new potions and 12 poisons, 56 ingredients (foraged and dropped), 62 recipes, the Alchemist and the
Assimilator, and the guild's Collect quest; the approved content is `Docs/Port-Tasks/9_Potion_Rework/draft.md` (P31).
The port doesn't build it again; only its placeholder art is remade (`Docs/Port-Tasks/README.md`). It touches only
`../old-game/` (its scripts, data, two new class files, markup, stylesheet and test client) and these docs, never the
engine (the engine's tests read none of what changed: the one class file they read is untouched), so
`Tools/Scripts/test.sh` was not run for it. **Engine work goes on uninterrupted**; don't count task 9 as the engine's
current task. How it's built, its checks and their results: `../old-game/Docs/Notes.md`, "Potion Rework".
**Beside the engine, old game only (2026-11-11): port task 11, New Races, is done in the old game** for its races, and
in task 10's drafts for its classes (T1). Half-Beast (balanced feral stats, Natural Claws) and Goliath (mighty and slow,
Giant's Blood) are playable, and so are the Merfolk (the enemies' stats and passive kept); each has a placeholder seal,
four male and four female placeholder looks and recruit names (T5, T7). Their racial classes, Wildheart, Deepcaller and
Peakwarden, are at the end of both drafts in `Docs/Port-Tasks/10_Class_Rework/` (173 classes then; 175 with task 12's two, 254 with task 13's, 256 with task 14's). Decisions
T1–T17 in "Decisions for task 11, New Races" below; where each rule lives, the checks (`new-races-browser.js`, 22 rules
each shown able to fail) and the regression (148 of 162 pass; the 14 others fail on the code before it too or are the
known intermittent ones): `../old-game/Docs/Notes.md`, "New Races". The engine's tests read only the six older race
seals, which didn't change, so `Tools/Scripts/test.sh` was not run for it. **Engine work goes on uninterrupted**; don't
count task 11 as the engine's current task.
**Port task 10, Class Rework, is designed and approved, for the port (2026-11-10 to 2026-11-11, a cloud session).**
Unlike tasks 1–9 it is **not built in the old game: the port builds it** from the approved drafts (C23, which replaced
C1), now in `Docs/Port-Tasks/10_Class_Rework/` (C31; its README says what each file holds); during porting every
class is inspected for errors and inconsistencies, and after the port every class feature is tested (C32): `Class-Rework-Draft.md`,
every class's identity, levels, requirements and rarity (130 current, 40 new; 109 without a colour, 42 blue, 13
purple, 5 gold, 1 red), and `Class-Rework-Features.md`, every class's level-by-level features (a sample of four, then
eleven batches, each approved by the user, with their notes applied). The rules they follow: every class reviewed
(C3), one passive and one skill per class but the elemental mages, the item classes, the Vampire Lord, the Ki Warrior
and the Psykic (C21, C24, C26, C27), the enemy-only classes outside the rules (C25), the passive or skill at the last
level (the task's capstone rule), requirements and skills within a turn's 5 AP (C28). All answers: C1–C32 in
"Decisions for task 10, Class Rework" below. Left for the port: building the classes, the red rarity's look (C16), the
full rework of every enemy that uses classes (C2), and the "(new)" mechanics the features file marks. Nothing changes
in the old game. **Engine work goes on uninterrupted**; don't count task 10 as the engine's current task.
**Port task 12, Spell Rework, is designed and approved, for the port (2026-11-11 to 2026-11-12, a cloud session),**
like task 10: not built in the old game (SP1); the port builds it from the approved drafts in
`Docs/Port-Tasks/12_Spell_Rework/` (SP21). The spells get a system of their
own, Spell Augmentation (SP9–SP16, SP24–SP26): heroes pay at the Magic Towers (less at the Institute of Magic and the
Church of Talos) to raise a spell's attributes, up to 5 ranks each and 10 per spell, on a magic circle per element
that only the port draws; only the Spellweaver changes elements, scalings and tiers. Measured first (SP8), the curve
keeps Mana as scarce as now, puts all-enemies spells at 75% and raises the high tiers (SP17–SP22). Where it stands:
the system draft (`Spell-Augmentation.md`), the sample of four spells (`Spell-Sample.md`), the element statuses and
reactions (`Element-Statuses.md`) and all twelve element batches (`Batch-01-Basic.md` to `Batch-12-Blood.md`, every
spell players can learn, 381, reworked in the game's element order) are approved (SP27, SP31, SP32, SP35–SP47), and so are
the 168 new spells (`New-01-Basic.md` to `New-12-Blood.md`, fourteen per element, the four new summons among them;
SP3, SP33, SP34, SP48–SP59, SP62), with 28 spells borrowing another element's status (SP60, SP61). The two
classes, the Spellweaver and the Ritual Caster (`Classes.md`, SP63–SP69), are approved and added to task 10's drafts
(175 classes then; 254 with task 13's, 256 with task 14's). What the port builds besides (new creatures, the Tier 10 animations, the menu's magic circles):
`Docs/Port-Tasks/README.md`, "Designed for the port". The drafts hold the final numbers; they were generated with scratch
scripts in `~/.cache/stat-fick-build/claude-work/t12/` (the curve and a spec file per element; `Docs/Notes.md`,
2026-11-11/12), not needed to read or build them. Decisions SP1 onward in "Decisions for task 12, Spell Rework" below.
**Engine work goes on uninterrupted**; don't count task 12 as the engine's current task.
**The full run after the merges (2026-11-06, on the PC):** the paragraphs above are the cloud session's, which ran no
engine tests. With pull requests #8–#11 merged (`main` `a32c5cb`), `Tools/Scripts/test.sh` gives 2547 tests, all
passing, none skipped, on the GPU (1 min 10 s) and on lavapipe (1 min 25 s), as on `7fd3aac`; the player's real game
folder stayed missing and the Documents folder's top level unchanged. Checked in the code first: the tests read from
`../old-game/` only the five fonts in `objects/fonts/` (`UiResourcesTests`), `classes/Black Knight.json`
(`LooseRecordTests`) and the six race SVGs in `objects/` that the game-screen captures name (`GamePaintTests`,
`CompositingReferenceTests`), none of which changed in `1c71213..a32c5cb`; `test.sh` and `build.sh` read nothing there.
The game screens are tested against the old game's looks as captured (the old game has changed since; "At port time"
below).
Before each later milestone (M11 on) starts, first ask its questions under "Open questions for later milestones"
below (all at once, with the question tool), record the answers, and only then plan and write code, in the order
"Starting M9" below gives (M10 followed it too).
Merging (user decision 2026-11-02): workers in git worktrees (`.claude/worktrees/`) commit on their own branch, and a
separate, non-isolated merge worker merges into `main` and pushes, because the harness refuses git commands aimed at the
main checkout from a worktree.

**Starting M9 (done; M9 finished 2026-11-03):** it started on 2026-11-02 with the user's go, in the order M10 followed
too (2026-11-04), M11 (2026-11-06; its design doc `Docs/Editor.md`, under the user's rule for M11) and M12 (2026-11-08;
its design doc `Docs/Packaging.md`, its twelve questions asked first, the details its survey raised after): `git pull` and read; check the code against the facts and work out what each question needs deciding; ask
the questions all at once (the question tool takes 4 per call, 2–4 options each, the recommended one first); record the
answers ("Decisions for M9"); write the design doc (`Docs/Assets.md`: decisions, what exists checked against the code,
method, design, steps, how it works, status) and split the milestone into steps; do each step as "How each step is
finished" says. Its survey of what existed, the questions the survey added and its method are kept in `Docs/Assets.md`
("Decisions", "What exists", "Method").

**Small tasks left from earlier milestones (recorded 2026-11-02; done 2026-11-03 on the user's go, a cloud session, except
what needs the user's machines):**
- Window host: send `visibilitychange` and `pagehide`. **Done (2026-11-03):** it grew past a contained change once
  Chromium's behaviour was captured: the user decided (see "Decisions for the window's visibility") that a minimized
  window's document runs as Chromium runs a hidden page, so the engine now has hidden documents (no frames, Blink's timer
  throttling with its wake-up pools, the intensive throttling, the CPU-time budget and the audible exemption), the unload
  sequence on close, minimizing through GLFW's iconify and the application loop, and the sound's audibility
  (Docs/Scripting.md, "Hidden documents"; Docs/Audio.md, "Audibility"). Checked against a new Chromium harness
  (`Tools/VisibilityReference`) and in a real window under a window manager. Not checked: Wayland (GLFW never reports
  minimizing there; the user accepted that) and Windows.
- Repo housekeeping: **done (2026-11-03)**: the root `.gitignore` ignores `/.claude/worktrees/` and
  `/.claude/settings.local.json` (the user chose these over the whole `.claude/` folder).
- Windows: open; it is its own checklist now, "Windows check" below.
- Stale paths: `Docs/Notes.md` said `Stat Fick Source/Docs/Engine-Plan.md` in two places (text copied from the old memory;
  the folder is `engine/` now); fixed on 2026-11-02, and the last two (the "Asking about design choices" section and the
  2026-10-25 entry's `Compositing-Port.md`) on 2026-11-03.
- Not checked here, needs hardware or a window manager: audio on a really different device, a device lost or appearing, a
  real window minimize (`Docs/Audio.md`, Status).
- Music switch during a fade-in: **done (2026-12-22, GM4's step A8, the user's GM4-19)**. Found 2026-11-04 in M10 step 6;
  checked against Chromium by GM4's step A2: when the music changes while the old theme still fades, the old game's
  music.js cuts it dead at about 1 in 14 quanta, those whose time, multiplied by the rate, rounds below their first frame
  (`cancelAndHoldAtTime`'s hold is then taken for past and its value lost), and the port did the same. Now
  `AudioParam.Hold` keeps the value there, and the port departs from the old game only in that (`Docs/Audio.md`, "The
  region crossfade").
- The proof cutscene's three sounds by ear (open, recorded 2026-11-05): the rift (glassy crack and sub drop), the flash
  (thunderclap) and the title (deep toll), the kinds the user chose on 2026-11-05 (S7-9–S7-11), have not been judged by
  the user's ear for level, length and the thunder's delay to the flash's peak (their levels and lengths are first
  guesses). `Tools/Scripts/play-cutscene.sh jiruan [--volume 0-100]` plays it. Standing rule: when a script or a session
  plays audio, it sends only volume 0 (it is audible on the user's headset); listening is the user's, in a real terminal.
- By-hand checks for the user on Linux (open, recorded 2026-11-07, no go yet: the user decides when; no window may be
  shown on the PC from a session, so these are the user's, in a real terminal): (a) `engine/Tools/Scripts/editor.sh`:
  the editor's shell in a real window (M11 step 4): the window and its title, the zoom keys (Ctrl+= and Ctrl+-) through
  the host (`UiHost.PageZoom`), a splitter dragged with the mouse, and its cursor (`Docs/Editor.md`, "How it works",
  step 4, "Not checked"); (b) `~/.cache/stat-fick-build/claude-work/m11/drop-check.sh` (the session's window system,
  Wayland on the PC) and `drop-check.sh x11` (X11 through XWayland), a window that logs drops and closes (M11 step 3): a
  real drop of files from a file manager (the paths printed), closing by the title bar (the first close refused, the
  next ends it), and closing from the taskbar while minimized (`Docs/Editor.md`, "How it works", step 3, "Not checked
  here (by hand)"). The same on Windows: "Windows check", item 8. (c) The editor's preview (M11 step 13; `editor.sh`, in
  a real terminal, at a volume of the user's choosing: the editor's volume starts at 50 %): a sound effect played with
  its play's volume, pan and pitch, a theme played, edited while it plays (it restarts through its fades) and stopped,
  Space from the entry list; a model turned with the mouse and zoomed with the wheel, its clips played, a stage's camera
  looked through; a particle effect looping; a cutscene with stand-ins played, paused and sought (`Docs/Editor.md`, "How
  it works", step 13, "Not checked here"). (d) Saving (M11 step 11; `editor.sh --player-folder <a scratch folder>`, so the
  mods made stay out of the real mods folder): New mod (its name and file name, the mod's info in its own form), an
  entry edited and Ctrl+S (the title's "•" and the list's marks go), Save As with some entries unticked (the browser,
  the new file open after), and closing with unsaved work (Save, Discard, Cancel) by the title bar (`Docs/Editor.md`,
  "How it works", step 11). (e) Step 14's mod by hand (`editor.sh --player-folder <a scratch folder>`, the copy of
  `~/.cache/stat-fick-build/claude-work/m11/step14/ember-rite.pak` in its `mods/`): New entry by the top bar's button and
  by Ctrl+N, a reference picked from its list with the mouse, the JSON tab, the cutscene `world/cutscenes/rite` previewed
  and its chime heard at a volume of the user's choosing (`Docs/Editor.md`, "How it works", step 14). The same on
  Windows: "Windows check", item 8 (gathered in `Docs/Editor.md`, Status).
- A stop for sound effects: **done (2026-12-22, GM4's step A8, the user's GM4-19)**; recorded 2026-11-07 by M11 step 13,
  whose Stop left a sounding effect to end by itself (the manager's Q2). `SoundEffects.Start` gives a handle that fades,
  lets go and stops, and the editor's Stop uses it (`Docs/Audio.md`, "Held sounds"; `Docs/Editor.md`, "How it works",
  step 13).
- A short sound taken by a voice limit drops nearly at once instead of fading over 5 ms (open, found 2026-12-22 by GM4's step
  A8; Chromium renders the same graph the same): the fade's line starts at the sound's start, not at the cut
  (`Docs/Audio.md`, "Held sounds", "Found"). The repair is one branch less in `SoundEffects.Steal` and two references
  rendered again; left alone because A8 was to change no short sound.
- Housekeeping: **done (2026-11-12, the user's go)**: 36 worktrees removed, 75 branches deleted (the five WIP backups
  among them, their last hashes: `m11-step6-wip-backup` `c777749`, `m11-step10-wip` `33ea4ef`, `m11-step10-wip2`
  `fb2cc0e`, `m11-step13-wip-backup` `78ee58c`, `step7-unsquashed-backup` `9ac6da1`), 54 GB freed; only `main` and its
  checkout remain; worker worktrees are removed after each merge from now on.
- Control labels a device pixel low at 1.65 (found 2026-11-06 by the text-verdict fix, Progress, "Text first in a paint
  chunk"; open, no go yet: the user decides when): a select's or an input button's label sits one device pixel below
  Chromium's at a device scale of 1.65 (at 1× they match). In a 20 px tall `appearance: none` select or button with Lato
  13 px, 897 (button) and 946 (select) pixels of the control's 170 × 20 px row are past 12 levels, worst 198; the text
  is one device row off (moved up a row, the select's row differs in 157). Suspected cause: `UiPainter.SnapBaseline`
  (`UI/Paint/UiPainter.Controls.cs`; also used by the text fields and `FieldGeometry`) puts the baseline on a whole CSS
  pixel, `MathF.Floor(top + FirstBaseline + 0.5)`, and the canvas then rounds it to a device pixel, where Blink lays the
  control's inner text out in device-scaled layout units with the font's metrics rounded at the zoomed size. Where to
  start: a Chromium fixture at 1 and 1.65 with such a control (the text-verdict fixture had one while it was made, not
  committed: a `<select>` or `<input type="button">` with `appearance: none; margin: 0; border: 0; padding: 0 6px; height:
  20px; font: inherit; color: inherit; background: #e8e0d0` in a `13px/20px Lato` page), then compare the baseline Blink
  gives (`LayoutMenuList`, `LayoutButton`, `SimpleFontData`'s rounded ascent and descent) with `SnapBaseline`'s. Because
  of it, `ChunkTextLcdReferenceTests.AControlsLabelTakesItsChunksVerdict` checks a control label's verdict in the engine
  alone, not against Chromium.
  - *Closed on 2026-11-15 (GM1's engine task of Q34, `gm1-layout-scale`; `Docs/Compositing-Port.md`, "Layout units"):*
    the cause was the label's line, not `SnapBaseline` alone. Blink lays a control's one line on its inner block's line
    box (the line-height, the floored half-leading, the rounded ascent), centred by a LayoutUnit half; a themed menu list
    and push button get line-height normal (`LayoutTheme::AdjustStyle`). Ported as `ReplacedContent.LineMetrics` and
    `LineBaseline` (also for the controls' baselines in lines and the text fields). The fixture `units-controls`
    (`Ui/LayoutUnitReferenceTests`) checks it against Chromium at 1 and 1.65: `main` had 2,316 and 6,503 pixels past
    12 levels, now 18 and 86. `ChunkTextLcdReferenceTests.AControlsLabelTakesItsChunksVerdict` was tried against
    Chromium again (the manager's leave): at 1 nothing past 12 levels, at 1.65 1,634 pixels (1.67 %), none of them in
    the label's rows. All of them are in the two `will-change: transform` boxes' text, a device pixel from Chromium's
    in that iframe capture (a new item below). So it stays as it was, the engine alone.
- A composited box's text grayscale at 1.65 where Chromium's is LCD (found 2026-11-06 by the text-verdict fix; open, no go
  yet: the user decides when): a composited box (`will-change: opacity`) 56 × 16 px with an opaque background, its
  bottom on a fractional device pixel (a top at 220 px, 363 device pixels, and a bottom at 389.4), holds text the
  layerization calls grayscale where Chromium draws it with LCD (colour spread 16 against 126 in that box; the layer's
  own verdict, not the draw pass's). Suspected cause, not checked: the text's visual rect in the opaque analysis is the
  font's ascent to descent (`PaintTarget.GlyphBounds`, "a text fragment's ink rect, roughly"), 0.2 to 15.8 px in that
  line, so enclosed in device pixels it reaches row 390 while the opaque background's enclosed rect ends at 389, and the
  text isn't known to be on an opaque background; Blink takes the text fragment's ink overflow (the glyphs' ink), which
  stays inside. Where to start: the fixture's first version, not committed (`ChunkTextLcdReferenceTests` with `Pitch =
  20`, the boxes `.k`, `.w` and `.sl` 16 px tall and `line-height: 16px`: its `after-lcd-layer` case, the `.sl` box, in
  both columns), `COMPOSITING_CHUNKS=1` for the chunk's text flags, then Blink's text fragment visual rect (its ink
  overflow) against `GlyphBounds`. The text-verdict fixture was moved onto whole device pixels at 1.65 (rows 40 px apart,
  boxes 20 px tall) to stay clear of it.
  - *Looked at on 2026-11-14 (the top layer's LCD task; `Docs/Compositing-Port.md`, "The iframe and the main frame"):*
    not the iframe's effect. A `will-change: opacity` box is a layer of its own in Chromium's main frame and in its
    iframe alike. A scene rebuilt from the numbers above (56 × 16 px at 220 px, 13px/16px Lato, an opaque background)
    gives `contents-not-opaque` in both, so it doesn't reproduce the original case; the original fixture is still
    needed.
  - *Looked at on 2026-11-15 (Q34's layout units):* not that rule; it stays open. The layout units moved other parts of
    the screens nearer to Chromium (`Docs/Compositing-Port.md`, "Layout units").
- An editor dialog over a composited scroller: its text grayscale at 1.65 where Chromium's is LCD (found 2026-11-07 by M11
  step 12, Progress, "M11 step 12"; open, no go yet: the user decides when): the keep-or-take list (`div.dialog` 640 px
  wide with an opaque background, on the shell's translucent `div.dialog-layer`, `position: absolute` over the whole
  window) shown while the form pane behind it holds a model's long form (the pane a scroller with more rows than it
  shows): at 1.65 every glyph of the dialog is grayscale in the engine (colour spread 9–13) and LCD in Chromium (93–130),
  23,374 pixels past 12 levels (1.34 %); at 1× both are LCD, and with the form pane empty both are LCD at 1.65. At 1.65
  the scroller is composited and the dialog over it with it, and the engine's verdict for that layer's text differs from
  cc's. Suspected, not checked: the same rule as the item above (the text's visual rect in the opaque analysis), or the
  layer's translucent background (the dialog layer's) hiding the dialog box's opaque one from the analysis. Where to
  start: `Tests/.../Editor/Import/ImportScreens.cs`, the `import-again` fixture with `editor.Session.Select(entry)` put
  back before the import (the form shows the model), captured as the fixture is (`claude-work/m11/step12-capture.sh 1.65
  2400x2400 import-again`), then `COMPOSITING_CHUNKS=1` for the layers' text flags. The fixture shows the dialog over an
  empty form pane to stay clear of it.
  - *Looked at on 2026-11-14 (the top layer's LCD task):* not captured as a main frame (the scene needs the
    `import-again` fixture changed). It is probably not the iframe's effect: nothing in it is fixed, and the editor
    screens probed at 1.65 (`checks-problems`, `references-list`) composite the same in Chromium's main frame as in its
    iframe. The status line's cause below may well be this one's too.
  - *Looked at on 2026-11-15 (Q34's layout units):* not that rule; it stays open. The layout units moved other parts of
    the screens nearer to Chromium (`Docs/Compositing-Port.md`, "Layout units").
- A select with its own padding 6–7 px wider than Chromium's (found 2026-11-07 by M11 step 9, Progress, "M11 step 9";
  open, no go yet: the user decides when): the editor's form selects (`appearance` left auto, `height: 22px; padding: 0
  4px; border: 1px solid; border-radius: 3px`, an author background and colour, Lato 13 px; `Tools/Editor/Form/Form.css`)
  are 6–7 px wider in the engine than in Chromium at 1×: 79 against 72 px (options Pale, Dark, Golden), 67 against 61
  (Small, Big) and 80 against 73 (a, (empty), β), measured from the borders in the `form-controls` render and its golden
  (`Golden/editor-form-controls@1.png`, the Shade, Huge and Words selects); what follows a select on its line moves with
  it. Most of the form fixtures' differences (0.11–0.16 % of their pixels past 12 levels, under the 0.2 % limit). Suspected
  cause, not checked: `ReplacedContent.SelectSize` (`UI/Layout/ReplacedContent.cs`) adds the menu list's internal
  paddings (4 px at the start, 1 px and the 15 px arrow box at the end, `ArrowWidth`) on top of the author's padding,
  while an author background and border make the select a `menulist-button` in Chromium, whose inner element takes its
  paddings by other rules (`LayoutThemeDefault::PopupInternalPaddingStart`/`End` and the menu list's inner element's
  style; read before guessing). Where to start: a Chromium fixture at 1 and 1.65 with such selects (with and without the
  author padding, background and border) and PaintReference's element rects, against the engine's widths.
  - *Looked at on 2026-11-15 (Q34's layout units):* not that rule; it stays open. The layout units moved other parts of
    the screens nearer to Chromium (`Docs/Compositing-Port.md`, "Layout units").
- The painter paints every row of a scroll container, seen or not (found 2026-11-07 by M11 step 8, Progress, "M11 step
  8"; open, no go yet: the user decides when): an editor entry list of 2,021 rows, every one an element, took 109 ms a
  frame to paint on the PC's GPU (Release; 3.5 ms with 29 rows), about 0.05 ms a row, though only some 24 are in the
  pane's view; Blink paints a scroller's content within its cull rect (the visible rect and an interest margin). The
  editor's list makes only the rows near its view now (P37), so nothing waits on it; a long list or table in the game (the
  port's shops, inventories) would. **The user's go: GM3's Q12 (2026-12-04, "Fix it in the engine"), built by GM3's step
  10 (`Docs/Game/Arms.md`).** Where to start: `UI/Paint/UiPainter` with a scroll container of many rows, against
  Blink's cull rect (`CullRect`, `PaintLayerPainter`'s interest rect); `claude-work/m11/step8/ListBenchmark` times it.
  **Done 2026-12-12** (GM3 step 10, the branch `gm3-step10`; `Docs/Compositing-Port.md`, "What the painter paints";
  Progress, "GM3 step 10"): Blink 152's cull rects with their expansion; 2,021 rows 4.14 ms a frame on the GPU
  (`main` before it: 15.91).
- A status line's text grayscale at 1.65 beside a tall scroller (found 2026-11-07 by M11 step 10, Progress, "M11 step
  10"; open, no go yet: the user decides when): the editor's status line (`footer.status` in `Tools/Editor/Shell/Shell.css`:
  25 px, `overflow: hidden`, a border on top, no background of its own; Lato 13 px in `--muted`) is drawn with grayscale
  text in the engine where Chromium draws it with LCD, at a device scale of 1.65 only and only while the form pane above
  it is a scroller with content to scroll: 1,823 pixels past 12 levels in `checks-problems@1.65` (while its pack was named
  `broken-vale.pak`; the status "Opened broken-vale.pak: 1 entry"), 1,440 in `references-list@1.65`, 815 in step 9's
  `form-controls@1.65`; none at 1×, none in the fixtures whose form pane doesn't scroll (`shell`, `list-marks`,
  `form-json`). Not its top on a fractional device pixel: with the fixture 665 px tall, (665 − 25) × 1.65 = 1056, the
  difference stayed. Not looked into. Where to start: `checks-problems@1.65` (`Tests/.../Editor/Checks/ChecksScreens.cs`)
  with `COMPOSITING_CHUNKS=1` for the status line's chunk and its layer, against Chromium's layer tree for the same markup
  (the status line is LCD there, so it is in a layer known opaque under it); the 1.65 LCD preference is "Ignored"
  (`UiPainter.LcdPreference`), so the verdict is the layer's own.
  - *Looked at on 2026-11-14 (the top layer's LCD task):* not the iframe's effect.
    - *Chromium:* its main frame (the fixture's markup at its exact viewport) and its iframe composite `checks-problems`
      and `references-list` at 1.65 the same: six and eight layers, the status line in the page's opaque layer with
      LCD.
    - *The engine:* it makes the status line an `Overlap` layer of its own (`background-color-not-opaque`). The form
      pane's composited layer reaches past the pane: its bounds are the pane's scroll contents, cut by the pane's clip
      and enclosed to whole pixels, so they end at device row 1056. The status line starts at 1055.75 (the pane's box
      ends at 1055.31), so the two might overlap.
    - *Where to start:* Blink's overlap test (`PendingLayer::MightOverlap`,
      `GeometryMapper::VisualRectForCompositingOverlap`: how it clips and snaps) against `Gfx.MightOverlapForCompositing`.
  - *Looked at on 2026-11-15 (Q34's layout units):* not that rule; it stays open. The layout units moved other parts of
    the screens nearer to Chromium (`Docs/Compositing-Port.md`, "Layout units").
  - **Closed 2026-11-15 (GM2 step 12, the manager's leave):** Chromium's `DrawingDisplayItem::TightenVisualRect`: the
    status line's border-top is one plain FillRect, so its item's visual rect is that rect from 1015, not the box's from
    1014, and the line stays in the page's layer with LCD text (`Docs/Compositing-Port.md`, "Visual rects tightened to one
    plain fill"). `checks-problems@1.65` 3,677 → 2,331 pixels past 12 levels, `references-list@1.65` 3,350 → 1,910,
    `form-controls@1.65` 6,548 → 5,733, `form-controls-end@1.65` 7,458 → 6,643, `preview-model@1.65` 2,202 → 235. The
    dialog item above may share the cause; its scene isn't a fixture, so it isn't checked and stays open.
- A textarea's `line-height` (found 2026-11-08 by M11 step 11, Progress, "M11 step 11"; open, no go yet: the user decides
  when): the engine lays a textarea's lines out at the font's normal line height whatever the author's `line-height`.
  The mod info's description (`Tools/Editor/Saving/Saving.css`, Lato 13 px, `font: inherit` from a body of 24 px lines,
  then `line-height: 20px`): Chromium 152 put its lines 20 px apart, the engine 16 px (Lato's normal height) with its first
  line 2 px higher, 0.53 % of `saving-mod-info@1` and 0.43 % at 1.65 past 12 levels. The editor uses `line-height: normal`
  there now (both alike). The input fixtures (`Tests/.../Ui/InputFixtures.cs`) have textareas only at the normal height.
  Where to start: a paint or input fixture with a textarea at `line-height: 20px`, then the textarea's inner editor in
  `UI/Layout/` (`ReplacedContent`, `LayoutEngine`) against Blink's `LayoutTextControl`.
- A positioned box with a z-index inside a scroller, composited apart in Chromium (found 2026-11-07 by M11 step 10; open,
  no go yet): a box with `position: absolute; z-index: 2` inside the editor's form pane (a scroller, `overflow: auto`,
  not a stacking context) paints in the root's stacking context, after the scroller, yet must scroll with it; Chromium
  composites it into a layer of its own (a scroll-dependent box painted out of its scroller's order), its text grayscale
  there (the box had rounded corners, so no opaque layer for LCD), while the engine paints it with the scroller's
  content, its text LCD. The reference field's list was first such an overlay: `references-list` 0.21 % at 1× and 0.26 %
  at 1.65, the list's text (over the 0.2 % limit); it is now in the rows' flow instead, which both draw alike (the
  manager's decision, 2026-11-07: the overlay comes back only if the engine composites such boxes as Chromium does).
  Where to start: Blink's `CompositingReasonFinder` and the paint-order/scroll-container checks of
  `PaintArtifactCompositor` (a chunk whose scroll translation is the scroller's but whose paint order is after a
  composited layer that doesn't contain it), and the engine's layerizer (`UI/Paint/Layerizer`) with the list as an
  overlay again (`ReferenceListPart` inserting into the field's holder, `position: absolute; top: 100%; z-index: 2`).
- A stacking context on the form's rows turning the form's text grayscale at 1.65 (found 2026-11-07 by M11 step 10; open,
  no go yet; Chromium's look not captured): `.form-rows { isolation: isolate }` or `.form-rows { position: relative;
  z-index: 0 }` (a stacking context inside the form pane's scroller, tried to keep the overlay above inside it) turned the
  form's text grayscale in the engine at 1.65: `form-controls@1.65` and `form-controls-end@1.65` went from 0.14–0.16 % to
  1.12 % of their pixels past 12 levels against the goldens captured without it. Not known whether Chromium draws it
  grayscale too (no capture with the rule was made): first capture `form-controls` with the rule added at 1.65, then, if
  Chromium keeps LCD, compare the layers (`COMPOSITING_CHUNKS=1`).
  - *Chromium's look, captured on 2026-11-14 (the top layer's LCD task's probe, at 1.65):* with `.form-rows { isolation:
    isolate }` Chromium keeps LCD. The form pane's layer is opaque and allows LCD text, in its main frame and its iframe
    alike: four layers, as without the rule. So the engine's grayscale with the rule is the engine's own difference, not
    the iframe's.
- A small API item for step 1's author (found 2026-11-07 by M11 step 10): `ValueShape.TextOf` (a map key as its path
  segment writes it: a string as it is, an enum member by its JSON name, a number in decimal) is internal, so the editor's
  `EntryReferences` (`Tools/Editor/References/EntryReferences.cs`, `KeyText`) copies it to write a map key's path the way
  `RecordChecks` and the form's rows do. Making it public (or a `RecordPath.Key(ValueShape, object)`) would let callers
  use the one rule.
- The engine's `Settings` can't make a key absent again (found 2026-11-13 by GM1 step 5; open, no go yet): it has no
  `Remove`, and `Get<T>` logs a stored JSON null as a value of the wrong type ("holds null, not a …") at every start, so a
  setting that is "absent" when unset (the game's `lastCharacter`, Docs/Game/Foundation.md, "`settings.json`") can't go
  back to absent. Meanwhile the game writes nothing when it clears `lastCharacter` (in memory and its `Changed` only; the
  file keeps the deleted slot's name, which names no slot) and its session takes a `lastCharacter` naming no slot as none
  at its start (Docs/Game/Foundation.md, "How it works", step 5). To add, by the storage's owner: a
  `Settings.Remove(key)` (written by the background writer as `Set` is), or a null `Set` removing the key, and a stored
  null read as missing without a warning.
- A text field's text 1 px low at 1 when its `line-height` is under the font's (found 2026-11-13 by GM1 step 1a,
  `Docs/Game/Foundation.md`, "How it works", step 1a; open, no go yet).
  - *Where it shows:* the game's stat inputs (`font: 700 1.625rem/1.2`). For 26 px Lato bold the ascent is 26 and the
    descent 6, so the line is 31.2 px.
  - *What Blink does:* it gives the field's inner editor a line box of the field's line-height and floors the top
    half-leading (floor(−0.4) = −1), so the baseline is 25 px below the content top.
  - *What the engine does:* it lays the field's text out on a normal line (32 px, baseline 26) centred in the 31.2 px
    content box, so the text sits 1 px low at 1.
  - *How it was measured:* the same field, plain and clipped to text, against Chromium; at 1.65 it matches.
  - *Where to start:* `UiPainter.PaintFieldText` and `FieldGeometry.Of`. The `TextLayout` made with
    `InlineLayout.TextStyleFor` has no line height: give a single-line field `ReplacedContent.FieldLineHeight`, for the
    caret and the selection too. Then a paint fixture of a number field at `line-height: 1.2`. The textarea's
    `line-height` above is the multi-line side of the same rule.
  - *Closed on 2026-11-15 (Q34's task):* the inner editor's line box as Blink's (`TextControlInnerEditorElement`'s
    line-height rules, the floored half-leading, centred by `AlignBlockContent`'s LayoutUnit half), its line height a
    LayoutUnit (31.1875 for the stat input, not 31.2). The stat input's text is now 25 px under its content top, as
    Chromium's; `units-controls` has three such fields. The input fixtures' carets and selections didn't move (every
    input test passes unchanged).
- An outside list marker placed closer to its text than Chromium places it (found 2026-11-13 by GM1 step 1a; open, no go
  yet).
  - *Where it shows:* at 26 px Lato bold the engine draws `1.Marker` where Chromium draws `1. Marker`; a disc marker is
    the same. A text mask is not involved: it is the same without one.
  - *Why the tests don't see it:* the layout fixture `lists` compares boxes, not the marker's glyphs. The step's
    `background-clip-text` fixture uses an inside marker for this reason.
  - *Where to start:* a paint fixture of an `ol` and a `ul` with outside markers at 16 and 26 px, then the marker box's
    width and place in `UI/Layout/` against Blink's `LayoutOutsideListMarker`. Blink's `::marker` is `white-space: pre`,
    so the suffix's space probably counts there and not in the engine.
- Opacity on an inline box not applied (found 2026-11-13 by GM1 step 1a with a probe; open, no go yet).
  - *Why:* an inline box never makes a stacking context in `UiPainter` (`CreatesStackingContext` is false for
    `BoxType.Inline`). So `<span style="opacity: 0.3">` is drawn opaque, its text and shadows too, where Chromium paints
    it as a layer at 0.3.
  - *Where today's sheet may meet it:* `.boss-intro-top > span { opacity: .78 }`, in the boss intro, which no captured
    screen shows.
  - *Where to start:* a paint fixture with a translucent span (text, a shadow, a background), then
    `UiPainter.CreatesStackingContext` and the inline fragments' painting against Blink's self-painting `PaintLayer` of an
    inline box. Filters and blend modes on inline boxes are probably missing alike.
- A `line-height: normal` line takes a fallback run's ascent but not its descent or line gap (found 2026-11-14 by GM1
  step 7, `Docs/Game/Foundation.md`, "How it works", step 7; open, no go yet).
  - *What the engine does:* `InlineLayout` unites only a fallback run's ascent into the line (`FallbackAscent`).
  - *What Blink does:* `InlineBoxState::AccumulateUsedFonts` unites in every font the shape result used, each with its
    ascent and descent and its line gap shared out, the top half floored. Saved in
    `~/.cache/stat-fick-build/reference-src/chromium-152-source/icons/`.
  - *Where it matters:* lines with icons, which are fallback runs. Every icon but ▲ ▼ is deeper than Lato (Noto Sans
    Symbols 2's ♜ 0.63 em against Lato's 0.213), so such a line is shallower than Chromium's. The same held for the
    fallback fonts before. No captured line meets it: every captured state lays out box for box with the icons.
  - *Where to start:* a layout fixture of Lato lines holding a deep fallback glyph (or an icon) at `line-height: normal`,
    then `InlineLayout`'s line metrics against `AccumulateUsedFonts`.
- No scrollbars from a transformed box reaching past the page (found 2026-11-14 by GM1 step 7; open, no go yet).
  - *What happens:* Chromium gave the icon fixture's page scrollbars where a cell turned 30° reached past the page; the
    engine gave none. In Blink a transformed box's overflow counts in its container's scrollable overflow.
  - *Where it shows:* `Ui/IconReferenceTests`' `icon-rules` fixture hides the root's overflow to stay clear of it.
  - *Where to start:* a layout fixture with a rotated box reaching past a scroller and the page, then the scrollable
    overflow in `UI/Layout/` against Blink's `ScrollableOverflowCalculator` and `LayoutBox::AddVisualOverflowFromChild`
    for transformed children.
- The canvas's path cache keeps a transform's linear part to 1/1000 in the path's own units (found 2026-11-14 by GM1
  step 7; open, no go yet).
  - *What happens:* `Canvas/CanvasPaths.cs` quantizes the linear part of a path's transform to a thousandth, relative to
    the path's units. A path in small units drawn large is held only to about 1 %: inline SVG with a 1000-unit view box
    at 0.03 px a unit, or an outline in 1/1000 em at 20 px.
  - *Why the tests don't see it:* the icons keep their outlines in em, and the SVG fixtures' view boxes are near a pixel
    a unit.
  - *Where to start:* key the cache on the linear part relative to the path's own extent (or quantize the device-space
    result), then the `svg-transforms` and icon fixtures, which must stay as they are.
- The `ch` and `ex` units as half an em (found 2026-11-14 by GM1 step 10, `Docs/Game/Foundation.md`, "How it works", step
  10; open, no go yet).
  - *What the engine does:* `UI/Style/CssLength.cs` (`UnitContext.Resolve`, 47–48) takes `ch` and `ex` as 0.5 em, CSS's
    fallback when a font has no "0" or x-height.
  - *What Blink does:* `ch` is the advance of the font's "0" and `ex` its x-height (CSS Values 4; the resolution of the
    two in Blink's source not read yet: start there).
  - *Where it showed:* game.css's `.spell-list-empty p { max-width: 32ch }` (the old empty lists): in the slot list's empty
    line the engine wrapped at 240 px (Lato 15 px), Chromium wider (4 lines against 3). `slots.css` gives that line 16em,
    the approved look, in a unit both resolve alike; the old game's other empty lists (spells, items, companions) still
    meet it when their milestones build them. The items' list (GM3 step 15, the user's Q92, 2026-12-12): `inventory.css`
    gives it the old width, 18.56em (32 of Lato's "0", 0.58 em each), the item left open.
  - **Done 2026-12-23** (GM6 step B1, whose captures met it again: the anvil's note, 46ch, 299 px for 346.8;
    `Docs/Game/Towns.md`, "Step B1"): both come from the font, as in Blink (fixture `font-units`). `slots.css` and
    `inventory.css` keep their widths in em, the approved looks; the next empty lists can say `32ch`.
- The backdrop filter over a layer with LCD text (found 2026-11-14 by GM1 step 9, `Docs/Game/Foundation.md`, "How it
  works", step 9; accepted by the manager the same day as a finding, not a fix; open, no go yet; GM6's shop screen will
  meet it).
  - *What happens:* under the shop window, whose Gothic `.modal-layer` blurs what is behind it (`backdrop-filter:
    blur(2px)`), the Field tools rail's "FIELD TOOLS" vanished in the engine before step 9's port of cc's save-layer LCD
    rule and shows as blocky smears since; Chromium shows faint letters. The rail's own verdict didn't change (an Overlap
    layer, grayscale before and after); the page's layer beneath now has LCD text, as cc gives it. So the engine's
    backdrop blur reacts to LCD text in the layer beneath where Chromium's doesn't, and neither engine picture matches.
  - *The numbers* (pixels past 12 levels at 1 / 1.65, before → after step 9; past 24 in brackets): `game-shop` 4,688 →
    5,124 / 7,512 → 8,753 (678 → 894 / 556 → 1,535); `game-passives`, `game-settings` and `game-skills` 4 more at 1 and 12
    more at 1.65 each (past 24 unchanged); all four within their limits (24 levels, 3 %), all four with a window open over
    the page.
  - *Kept:* the crops of the rail's column (x 20–78: the engine before, the engine after, Chromium) in
    `~/.cache/stat-fick-build/claude-work/gm1/step9/shop-rail-before-after-golden.png`, and the table of every render that
    moved in `ab-measurements.txt` beside it.
  - *Where to start:* the backdrop filter's input, how the layer beneath is sampled (`Canvas.DrawBackdropBlur`, called
    from `UiPainter.PaintStackingContext`), against cc's backdrop filter over a layer whose text is LCD; the shop fixture
    (`game-shop`) shows it.
- An isolation group drawn in the page's own pixels (found 2026-11-14 by GM1 step 9, `Docs/Game/Foundation.md`, "How it
  works", step 9; open, no go yet).
  - *What happens:* a stacking context around a blending descendant (`isolation: isolate`, or any stacking context with a
    `mix-blend-mode` inside) is an effect node of its own in the property trees and in the layerization, as Blink has it,
    but `UiPainter.PaintStackingContext` pushes a canvas layer only for opacity, filters and blend modes, so the blend
    inside blends with what is beneath the group; Chromium blends it with the group's own content only (an isolated
    `SaveLayerAlphaOp`). On step 9's `lcd-blend-isolated` fixture with a transparent group: a multiply over the page's
    parchment where Chromium's sits over nothing (17,212 pixels past 12 levels at 1, 46,721 at 1.65).
  - *Where the game meets it:* nowhere yet: its isolation groups (the shop hall, the battle stage, the cinematics) have
    opaque grounds of their own, which make the two the same; the fixture's group was given one too. `.tier10-cinematic`
    is isolated over a translucent ground.
  - *Where to start:* a paint fixture with a blend in a transparent isolated group, then a canvas layer for an isolation
    effect in `PaintStackingContext` (the LCD text in it as `TextKeepsLcdInLayer` gives it).
- An icon under a CSS scale drawn hollow (found 2026-11-15 by GM1 step 9's `lcd-size` fixture; open, no go yet).
  - *What happens:* ✦ in a line under `transform: scale(2)` (Lato 24 px) is drawn as its outline with most of its inside
    left out, at 1 and at 1.65, where Chromium fills it; unscaled it is filled as Chromium fills it.
  - *Where it shows:* nowhere in the tests now: the fixture's scaled lines were left without the icon. The game scales
    boxes holding icons in its animations (hover lifts, the cinematics).
  - *Where to start:* a line of icons under `scale(2)` in `Ui/IconReferenceTests`' fixtures, then the icon's path fill
    through a transform in `Canvas.DrawGlyphs` and the canvas's path cache (`Canvas/CanvasPaths.cs`, the transform's
    linear part kept to 1/1000 in the path's units: its own item in this list).
- A 40 px menu list's label a device row low at a device scale of 1.5 (found 2026-11-15 by Q34's task; open, no go yet).
  - *What happens:* an `appearance: none` select 40 px tall, at line-height normal (Lato 16 px), has its label one device
    row lower than Chromium's at 1.5 (Chromium's ink rows 20–41 of the box, the engine's 21–42). The same at 18 and 14 px.
  - *What matches:* the same select with that line height given (19.333 px), a flex box of the same build, 59 and 61
    device px tall ones, and every case at 1, 1.65 and 1.75. Blink's inner element takes `line-height:
    Fixed(Height())` when the select's is initial; the free space is then 31 device px, half of it 15.5, and Chromium
    puts the line a row higher than Blink's rounding of 15.5 would.
  - *Where to start:* `claude-work/gm1/layout-scale/make-half-probe2.py` (the probe, eight selects), then Blink's
    `MenuListInnerElement` and how a Fixed line-height set in a style callback reaches the line box.
- A themed select squeezed below its own height: its label a device pixel lower than Chromium's (found 2026-11-15 by Q34's
  task; open, no go yet).
  - *What happens:* a themed select (no author background or border) 20 px tall at 16 px Lato (its inner block, a 19 px
    line and the 1 px themed padding above and below, taller than its 18 px content box) has its label and its baseline
    in a line a device pixel lower than Chromium's. With its own height, as the game's selects have, it matches.
  - *Why the engine does it:* it keeps the inner block at the content box's top (auto margins never negative) with the
    padding above the line. Chromium puts the line a pixel higher.
  - *Where to start:* a select of that build in a line beside text (it was `units-cases`' first version) at 1 and 1.65,
    then Blink's `MenuListInnerElement` padding and the flex algorithm's auto margins for an item taller than its line.
    `ReplacedContent.LineBaseline`'s padding can't differ in any other case (the mutation round's survivor).
- A text item's width 1/64 wider than Chromium's at 13 px Lato × 1.65 (found 2026-11-15 by Q34's task; open, no go yet).
  - *What happens:* "Middle " is 70.78125 device px in the engine (its advances summed, then rounded up to a LayoutUnit),
    70.765625 in Chromium. Whatever follows it on the line sits 1/64 to the right.
  - *Where:* the sum of the shaper's advances (`Text/`, not the layout's), probably a glyph's advance a hair larger than
    skrifa's.
  - *Where to start:* the advances of M, i, d, l, e and the space at 21.45 px against Chromium's (a text measure fixture
    with `--measure=layout`). `units-margins` puts its inline-block first to stay clear of it.
- The text of a `will-change: transform` box a device pixel from Chromium's at 1.65 in an iframe capture (found
  2026-11-15 by Q34's task, retrying `AControlsLabelTakesItsChunksVerdict` against Chromium; open, no go yet).
  - *What happens:* in that fixture (`control-label-lcd`, PaintReference's iframe), the two boxes' text ("Grayscale
    text" and the select in a `will-change: transform` box) differs from Chromium's in 1,634 pixels at 1.65 (worst
    162), grayscale in both.
  - *Where to start:* that fixture captured as the main frame too, then the layer's raster offset against the paint
    offset rules of "Decision on the paint offset of transformed boxes".
- A window whose swapchain images can't be copied from (found 2026-11-15 by the grey start dialog's task,
  `Docs/Compositing-Port.md`, "The target's format"; open, no go yet).
  - *What happens:* `Swapchain` asks for `TRANSFER_SRC` only where the surface supports it, but the canvas copies from
    its target, unchecked, for a layer started from its backdrop and a backdrop blur; on such a surface those draws
    would be invalid. The surfaces the end-to-end flow and the tests meet on the PC (wlroots' headless backend, on the
    GPU and on lavapipe) offer it; Xvfb and Windows aren't checked.
  - *Where to start:* where the target can't be copied from, draw the frame into an image of the layer format and blit
    it to the swapchain image at the end (which needs only `TRANSFER_DST`, always asked for).
- A `stat-fick.lock` that can't be opened for writing (found 2026-11-15 by the flaky tests' task, `gm1-flaky-tests`;
  recorded by GM1 step 11; open, no go yet).
  - *What happens:* `SingleInstance.Claim` opens the per-user folder's `stat-fick.lock` for writing to lock it; a lock
    file made read-only can't be opened so, and every start then runs alone without the lock, as the design says ("a
    folder that can't be locked for another reason runs alone", GM1-P14): two games can then run on one folder.
  - *Where to start:* opening the file read-only for the lock would close it; whether to is the user's to decide.
- The later start's 3 s deadline on the system clock (found 2026-11-15 by `gm1-flaky-tests`; recorded by GM1 step 11;
  open, no go yet).
  - *What happens:* `SingleInstance`'s later start tries for 3 s by `DateTime.UtcNow`, so a clock set back during the
    wait lengthens it (set forward, shortens it).
  - *Where to start:* a monotonic clock (`Stopwatch`, `Environment.TickCount64`) for the deadline.
- Windows' named-pipe path of the single instance awaits its completions on the thread pool (found 2026-11-15 by
  `gm1-flaky-tests`; recorded by GM1 step 11; open, no go yet).
  - *What happens:* on Linux both sides now wait with `poll` on sockets that don't block, on their own threads (the
    flaky tests' fix); the Windows named pipe still awaits its connection and reads on the pool, so a pool held by other
    work can delay the answer past the later start's 3 s (unchecked: "Windows check", item 10a).
  - *Where to start:* the same shape as Linux's: the pipe's waits on the listener's own thread.
- No `float` layout (found 2026-11-14 by GM1 step 1b, `Docs/Game/Foundation.md`, "How it works", step 1b, "Found";
  recorded here at GM1's close, 2026-11-15; open, no go yet).
  - *What happens:* the engine has no `float`: floated boxes stack as blocks.
  - *Where it shows:* nowhere in the tests: the game's sheet has none, so no captured screen meets it. It came up
    because a first fixture of step 1b used floats.
  - *Where to start:* a layout fixture with floats against Chromium, then `UI/Layout/` against Blink's float placement
    (its source not read yet: start there).
- The editor's fixture writer would throw on an HTML comment (found 2026-11-14 by GM1 step 1b,
  `Docs/Game/Foundation.md`, "How it works", step 1b, "Found"; recorded here at GM1's close, 2026-11-15; open, no go
  yet).
  - *What happens:* `Tests/Statventure.Tests/Editor/EditorFixtures.cs` (`Write`, 84–93) casts every node that isn't text
    to an element, so a comment, a node of its own since step 1b (`UiComment`), would make it throw.
  - *Where it shows:* nowhere: the editor's markup has no comment.
  - *Where to start:* the game's writer's case for a comment (`Tests/Statventure.Game.Tests/Ui/GameScreenFixtures.cs`,
    a `UiComment` written as `<!--…-->`), then an editor fixture holding a comment.
- A `calc()` whose percentages come to 0 read as no percentage (found 2026-11-14 by GM1 step 1b,
  `Docs/Game/Foundation.md`, "How it works", step 1b, "Not ported"; recorded here at GM1's close, 2026-11-15; open, no
  go yet).
  - *What happens:* `calc(0%)` or `calc(10% - 10% + 5px)` is read as no percentage, because `ValueReader`
    (`UI/Style/ValueReader.cs`) builds the term from its pixels and percent; Blink keeps such an expression
    percentage-dependent. Step 1b's rule (a zero percentage stays a percentage, a flag in `Length`) covers a plain `0%`.
  - *Where it shows:* nowhere: the game's sheet has none.
  - *Where to start:* a layout fixture as step 1b's `column-basis` (`Ui/FlexDefiniteFixtures.cs`) with the basis as such
    a `calc()`, then `ValueReader`'s calc term against `Length`'s percentage flag.
- `Docs/Editor.md` calls the editor's zoom range "Electron's default limits" (found 2026-11-14 by GM1 step 8,
  `Docs/Game/Foundation.md`, "Steps", step 8, "Found", and "What exists", the page zoom; recorded here at GM1's close,
  2026-11-15; open, no go yet).
  - *What it says:* `Docs/Editor.md`, "How it works", step 4: the zoom runs from 53 % (level −3.5) to 299 % (level 6),
    "Electron's default limits of 50 % and 300 %".
  - *What is so:* Electron 44's zoom roles are clamped at Blink's 0.25 and 5 (`WebContentsZoomController::SetZoomLevel`,
    `kMinimumBrowserZoomFactor` and `kMaximumBrowserZoomFactor`, `page_zoom.cc`; read by step 8, whose game takes that
    range). The editor's own range is unchanged.
  - *Where to start:* the line in `Docs/Editor.md` made true; whether the editor's range changes is a design choice,
    asked as every choice is since M12.
- The audio warm-up renders three themes no one hears at every start (found 2026-11-15 by GM1 step 11,
  `Docs/Game/Foundation.md`, "How it works", step 11, "Found"; recorded here at GM1's close, 2026-11-15; open, no go
  yet; a question for GM4).
  - *What happens:* `AudioSystem.WarmUp` (`Audio/AudioSystem.cs`; M8 step 7, `Docs/Audio.md`, "The output (step 7)"),
    started by the AudioSystem's constructor on a thread of its own ("Statventure audio warm-up", below normal
    priority), waits for the rooms to be prepared, then renders a second each of `alder-vale`, `combat` and
    `great-imp-jiruan` into a throwaway graph, so the JIT has compiled the composer before the first theme change on the
    audio thread (a cold first start cost about 60 ms there, its comment says). Every program does it at every start:
    the game, the editor, the sandbox.
  - *Its cost* (step 11's measurement, 2026-11-15, a Release build of the engine's tests, three fresh processes):
    about 655 ms of its own thread's wall time (about 695 ms of CPU) after about 420 ms of preparing the rooms, which
    the music needs anyway; 490 ms of it again when warm. Below normal priority while the splash shows, it doesn't hold
    the start up. The game plays no music in GM1 (Q15).
  - *The question for GM4,* when the game first plays music: whether the warm-up still earns its cost, and which themes
    it should warm.
  - *Where to start:* `AudioSystem.WarmUp` and the first theme change's time on the audio thread with and without it.
- The editor's save can fail without a word (found 2026-12-22 by GM3 step 18; open, no go yet).
  - *What happens:* `SavingPart.Save` (`Tools/Editor/Saving/SavingPart.cs`) runs as a task of the document's loop. Its
    check (`Session.SaveProblems`) isn't inside the `try`, and the write's `catch` takes a file's error alone, so
    anything else thrown ends the task: nothing is saved, no dialog opens and the status line keeps its last text.
  - *Where it showed:* the plain mod check ran out of memory under a test's heap limit; `DevSetupTests` waited for
    "Saved audio.pak." and found "Opened audio.pak". A person would see the same on a PC short of memory. Since
    `e851ad19` the check needs a fraction of that memory; that the failure is silent stays.
  - *Where to start:* a test whose check throws, then the failure told in the "Can't save" dialog as a file's error is;
    `SaveAs` and the other tasks started the same way (`_ = …`) looked at with it.
- Five differences found beside GM2's engine fixes (2026-11-17, `gm2-engine-fixes`; each with its Blink source and
  numbers in `Docs/Compositing-Port.md`, "Three text rules", "Left as they were"). The manager's word (2026-11-17): known
  differences, not fixed there; the fifth an engine task.
  - *A min-content word after a text item's first* 1/64 px wider than Chromium's (Blink measures it from ceiled
    positions, `ShapeResult::CachedWidth`; the engine ceils each word). Open, no go yet.
  - *The kerning to the next letter kept where a line breaks inside a word* (Blink reshapes the line's end,
    `ShapingLineBreaker::ShapeLine`): 7/64 px on such a line. Open, no go yet.
  - *A focused field's focus ring at 1.65* a fraction of a device pixel off Chromium's (615 pixels past 12 levels in one
    bordered field; at 1× it matches). Cause not sought. Open, no go yet.
  - *A percentage line-height* resolved exactly where Blink cuts it to a whole percentage (`ConvertLineHeight`'s
    `ClampTo<int>`): 150.5 % at 16 px 24.078125 px against 24. Open, no go yet; the game's sheets use none.
  - **An engine task, before the first screen with such a field (the manager's word, 2026-11-17):** *a number field's
    own width* from its min, max and step with the spin button (`NumberInputType::GetSizeWithDecoration`,
    `TextFieldIntrinsicInlineSize`); the engine gives every field 20 characters (`min="1" max="50" step="1"` at 16 px:
    Chromium 62 px, the engine 209). The old game's combat quantity (`#combat-enemy-quantity`) and the companions'
    resource fields (`companions.js`, min 0 and max the HP or Mana) are such fields.
- Differences found beside GM2's thin rounded borders (2026-11-18, `gm2-round-borders`; each with its source and numbers
  in `Docs/Compositing-Port.md`, "Thin rounded borders", "Left as they were"): known, not fixed there.
  - *Skia's curve fills* (a rounded fill, a ring wider than a pixel, a shadow's spread, an elliptical border): through
    quads within a quarter pixel, the canvas by distance; up to about 0.2 of a pixel's coverage at a curve's edge (the
    shown medallion's ring of shadow). Open, no go yet.
  - *A translucent border over a fill* (Blink's clip layer: the inverse fill of the inner rrect inside the layer). Open.
  - *A hairline under a 2D scale* a quarter pixel from Chromium's along a rounded box's straight sides (up to 28 pixels a
    box at 1), a scaled circle's extreme pixels at 1.65; cause not found. Open; no game screen scales a bordered box.
  - *SVG strokes under a device pixel* (Skia's hairline; the panels' corner brackets at 1). Open, not measured.
  - *The theme ignores `color-scheme: dark`:* the game's dark screens draw checkboxes (and the theme's other parts) light
    where Chromium draws them dark (about 500 pixels of `game-screen-settings-mods-dark@1`, 196 levels). **Done
    2026-11-22** (GM2's engine task, the branch `gm2-color-scheme`; `Docs/Compositing-Port.md`, "Colour schemes";
    Progress, "GM2's engine task: colour schemes").
- The hair styles' zero-area triangles drawn as specks (found by GM2's engine task "the posed normals", 2026-11-22 to
  12-02, `Docs/Game/Hero.md`, "How it works", "The posed normals", "For the model builders"; recorded here at GM2's
  close, 2026-12-04; a model task, not the engine's; open, no go yet).
  - *What happens:* the hair styles' models (40, as that task counted them) carry degenerate triangles from the locks'
    build: vertex pairs a float's last digit apart, of no area. Up close they draw as specks a pixel or two wide, in
    Blender and in the engine alike, but not the same specks.
  - *Where to start:* weld vertices closer than about a micrometre before export in the hair builders (or not make
    them); it changes those models' bytes and their references.
- A grid item spanning rows shares its space out past a row's growth limit (found 2026-12-12 by GM3 step 16,
  `Docs/Game/Arms.md`, "How it works", step 16; the user's Q108; open, no go yet).
  - *What happens:* `GridLayout.SizeTracks` gives the spanning items' minimum contributions to the base sizes of the
    tracks they span with every track's growth potential +∞ (`DistributeEqually(needed, intrinsic, _ =>
    float.PositiveInfinity, …)`), where Blink (`DistributeExtraSpaceToSets`) and css-grid §11.5.1 share the space up to
    each track's growth limit first, then beyond it over the tracks with an intrinsic maximum (or all). Seen where a
    single-span item's minimum is less than its height: the paper doll's compact slot, its name (the old rule's
    `overflow: hidden`, a scroll container's minimum 0) in row 1 and the meta line in row 2 beside a 64 px picture
    spanning both: the engine gave row 2 19.2 px that Chromium leaves to row 1 (Chromium's rows 44.8 and 21.6 px).
  - *Where to start:* the two `DistributeEqually` calls of the spanning items' loop (the base sizes, then the growth
    limits), with Blink's `grid_track_sizing_algorithm.cc`; a layout fixture against Chromium with the case.
  - *To remove when it's fixed:* `Assets/UI/styles/sheet.css`'s `overflow: visible` on `.is-compact >
    .equipment-slot-item-name` (the workaround of Q108), then `make-ui-pack.sh` and the doll's fixtures.
  - Beside it: the engine counts `overflow: clip` as a scroll container (`ComputedStyle.IsScrollContainer`), which css-
    overflow-3 doesn't (a box that clips is no scroll container; its automatic minimum stays its content's).
- Rounded dashed borders dashed side by side (found 2026-12-12 by GM3 step 16; the user's Q111: the engine's step 24).
  - *What happens:* Blink strokes a dashed border with rounded corners as one closed path along the border's middle
    (`BoxBorderPainter::DrawCurvedDashedDottedBoxSide`: dash and gap from `StyledStrokeData`, 3 and 2 × the width under
    3 px, the gap chosen by `SelectBestDashGap` over the whole path's length, stroked 2.2 × the width and clipped to each
    side's polygon); the canvas dashes each side apart (`canvas_fragment.glsl`'s `dashMask`). The paper doll's empty
    slots (1 px dashed, 2 px radius) differ in nearly every dash: GM2's `sheet-doll-dark`, `sheet-doll-light` and
    `sheet-narrow-doll-dark` at 0.12–0.38 % against the screens' 0.2 % (four of the six over it; only Blink's dash and
    gap lengths tried: no better). Blink's `box_border_painter.cc` is in the reference sources' cache.
  - *Until then:* those three fixtures mask the empty slots' borders (`DollScreenFixtures.EmptySlotBorders`), nothing
    else (0.002–0.022 % with it); step 24 removes the mask.
  - **Done 2026-12-13** (GM3 step 24, the branch `gm3-step24`; `Docs/Compositing-Port.md`, "Dashed borders"; Progress,
    "GM3 step 24"): the mask removed, the three at 0.004–0.025 %.
- The page's contents paint under its scrollbars (found 2026-12-12 by GM3 step 16; the user's Q120, 2026-12-13: the
  engine's step 24, its seventh gap).
  - *What happens:* Blink clips the root scroller's contents to its scrollport (the view's overflow clip, the viewport
    less its scrollbars), so a transparent track (the game's `scrollbar-color: … transparent`) shows the document's
    background; `UiPainter.Traverse` paints the root element's flow with no clip of the viewport's (the property trees'
    `viewport` clip has the right rect, `PaddingBoxWidth` × `PaddingBoxHeight`, but the painter's clip stack never
    pushes it; hit testing already leaves the bars out, `UiDocument.HitTest`). Seen where content lies under the page's
    horizontal bar: the narrow doll at 820 × 1000 (the slots' edges and shadows through the track, 0.43–0.49 % in the
    light theme; the hidden tooltips make the bar, as in Chromium).
  - *Tried and taken out:* a canvas clip of the scrollport around `PaintNormalFlow(root)` fixes the bars (a test of its
    own passed and failed without it) but cuts a filter's input at the view's edge, where Blink's clip expander clips
    only the filter's output: four page cases of `LongListReferenceTests.EachKindOfInkShowsAsWithoutCulling` (a text
    shadow's blur, a blur, a drop shadow, in a blur) failed with it, 2087 of 2091 of the engine's UI, editor and sandbox
    tests passing.
  - *Where to start:* the clip as Blink's view overflow clip with the effects' clip expansion
    (`PaintPropertyTreeBuilder`'s view clip, `ClipExpander` for filters), or the bars' area painted with the document
    background after the flow; a fixture against Chromium with a transparent track over content.
  - *Until then:* the narrow doll's two fixtures (`doll-narrow-dark`, `doll-narrow-light`) mask the bar's strip
    (`DollScreenFixtures.PageBarStrip`), nothing else; step 24 removes the mask.
  - **Done 2026-12-13** (GM3 step 24, the branch `gm3-step24`: the view's clip with the filters' clip expander;
    `Docs/Compositing-Port.md`, "The view's clip"; Progress, "GM3 step 24"): the mask removed, the two at 0.011–0.030 %.
- The "Known differences" lists (`Docs/Compositing-Port.md`, "Known differences left (SVG)"; `Docs/Scripting.md`, "Known
  differences left"; `Docs/Animation.md`, "Known differences from Blender's NLA"; M5's Progress, "Known differences left (not
  yet ported)") are accepted differences, not tasks, unless the port finds the game needs one.

**Windows check (open; needs the user's Windows PC; recorded 2026-11-03).** Nothing since the move to GitHub (2026-10-30)
has run on Windows; M6, M7, M8 and M9 never did. Only the compile-time part is checked: on 2026-11-03 every project of the
solution built for `win-x64` from Linux with 0 errors and the Windows natives copied (Progress, "Small tasks"). Run from
`engine\` in PowerShell, in this order; for each item: what to do, what passes, where it came from.
1. **Set up, build, test.** Do: `Tools\Scripts\setup.ps1` once, then `Tools\Scripts\build.ps1`, then
   `Tools\Scripts\test.ps1`. Passes: `build.ps1` ends without errors and leaves in `$STATVENTURE_GAME` the published
   game (`Statventure.Game.exe` and `Statventure.Game.dll`, framework-dependent, its data library
   `Statventure.Game.Data.dll` beside it; GM1 step 2) with `packs\` (`audio.pak`, `ui.pak`) beside it, stale packs removed
   and changed ones put in place with `File.Replace` (run it twice: the second run copies nothing); a folder where the
   sandbox was published before GM1 loses only the sandbox's program files and its `Data\Fonts`, `Data\Cutscenes`,
   `Data\Models` (and `Data\` when nothing else is in it). `test.ps1` runs both test projects one after the other,
   `Tests\Statventure.Tests` (the engine's and the editor's) then `Tests\Statventure.Game.Tests` (the game's), the second
   also when the first failed, and fails if either failed; it gives the same results as Linux, every test passing, none
   skipped, none held (the count of the `main` tested: `Docs/Game/Foundation.md`, Status, gives it at each GM1 step; GM1
   step 11's own run was 4130 + 565 = 4695, GM2 step 13's 10517 + 1375 = 11892; the goldens are platform-pinned: the tests act as Chromium on Linux with the reference
   PC's font settings, `ReferencePlatform.cs`, `SystemFonts.cs`, so Windows must not need its own). Since GM2-P51
   (2026-12-03) the engine's build compiles the shaders itself (`build.ps1` and `publish.ps1` no longer do): the first
   build's output (at the default verbosity, `dotnet build Engine\Statventure`) says `shaders: 31 built, 0 up to date, 0
   failed` and leaves `Engine\Statventure\Shaders\Bin\` with 31 `.spv` files, `manifest.txt` and `.lock`, a second
   build `shaders: 0 built, 31 up to date, 0 failed`; then a comment added at the end of
   `Engine\Statventure\Shaders\Source\mesh.vert` and `dotnet test Tests\Statventure.Tests --no-build --filter
   "FullyQualifiedName~CompiledShaders"` aborts at once with "The engine's compiled shaders aren't its sources'
   (mesh.vert changed)", and the same without `--no-build` passes (`shaders: 1 built, 30 up to date`); the same with the
   game's tests (`Tests\Statventure.Game.Tests`, a filter of one game test): aborted at once, not hung; the comment taken
   out again. Unchecked there: the build's command (the dotnet that runs MSBuild, `DOTNET_HOST_PATH`, with the repo's path
   quoted), the compiler's lock (an exclusive open) and its writes moved over the old files, and Visual Studio's or
   Rider's build of the engine. From: `build.ps1`
   never run (M9 step 9, `Docs/Assets.md`, "How it works", step 9, and Status, step 9); the game in place of the sandbox
   and the second test project (GM1 step 2, `Docs/Game/Foundation.md`, "How it works", step 2); the setup scripts from the
   move to GitHub (Progress, "Moved to one git repo for GitHub"); the shaders' build (GM2-P51, `Docs/Renderer-3D.md`, "The
   shaders' build").
2. **M9's per-step items.** (a) *Packs* (step 1): the game running from `$STATVENTURE_GAME` (its packs open); replace
   `packs\ui.pak` while it runs (`build.ps1` again after a change to a pack, or a copy renamed over it). The game has no
   Reload (GM1, the user's Q18: data and mods are read at the start only), so what the item can still test is the file
   system's side. Passes: the rename over the open pack succeeds (the pack is opened with delete sharing for this), the
   running game goes on drawing (it keeps the old file open), its next start reads the new pack, and the tests on read
   sharing pass. From: `Docs/Assets.md`, "How it works", step 1, "Not checked"; Q18 (`Docs/Game/Foundation.md`). (b)
   *Storage* (step 4), through the game's own screens (GM1 steps 5, 9, 10): start the game (`Tools\Scripts\build.ps1`
   then `$env:STATVENTURE_GAME\Statventure.Game.exe`, or the packaged `Stat Fick.exe`), New character "Ser Alrik" (OK),
   then Menu › Start screen and Continue (the slot written twice); Menu › Save Character (Ctrl+S) into Documents as
   `stat-fick-character.json`; Menu › Start screen, Load, "Load Character…" and that file; Menu › Open game folder.
   Passes: `%APPDATA%\Stat Fick\saves\ser-alrik.dat` and `ser-alrik.dat.bak` (the second save keeps the first as the
   backup: `File.Replace`, one call on Windows); the file picker opens in the Documents known folder (the folder Explorer
   calls Documents, OneDrive's when it holds Documents) and lists it; the file written there, the save's indented JSON
   form naming "Ser Alrik"; loaded, it opens as a new slot `ser-alrik-2` ("Loaded stat-fick-character.json" under the
   top bar); "Open game folder" opens Explorer on `%APPDATA%\Stat Fick` (the RoamingAppData known folder's `Stat
   Fick\`). A shortcut that saves the picker's clicks: `Stat Fick.exe --run load-character=<the file>` loads a file
   without the picker (GM1-P20; started as item 9 says, so its exit code shows). From: `Docs/Assets.md`, "How it works",
   step 4, and Status, step 4; `Docs/Game/Foundation.md`, "How it works", steps 5, 9 and 10. (c) *`textconv.sh`*
   (step 3): `git diff` or `git show` on a commit that changes a pack, in Git for Windows. Passes: the pack shows as its
   dump (git runs the script with its own bash; the script needs `env.sh` to find dotnet). From: `Docs/Assets.md`,
   "How it works", step 3. (d) *The build's game folder* (step 9): start the game from `$STATVENTURE_GAME`
   (`Statventure.Game.exe`; the sandbox isn't published there since GM1 step 2), with a mod in `%APPDATA%\Stat
   Fick\mods\` (item 8g's). Passes: its log (`%APPDATA%\Stat Fick\logs\stat-fick-<date>_<time>.log`) names `[Data]
   Pack <the folder>\packs\audio.pak` and `ui.pak`, `[Data] Mods %APPDATA%\Stat Fick\mods`, the mod's `[Mods] <file>:
   loaded (…)` and `[Data] mod …`; no `classes\` yet (GP-1: the game ships none until GM8). From: `Docs/Assets.md`, "How
   it works", step 9; GM1 step 2.
3. **FreeType's Windows DLL.** Do: check whether `FT_Library_SetLcdFilter` works there (whether the DLL the package ships
   is built with subpixel rendering; the call's error code says it), and run `Text/FreeTypeThreadingTests` and the text
   goldens (part of item 1). Passes: the tests pass whatever the answer; record the answer. The engine's text doesn't
   depend on the filter: the FreeType it loads on Linux is built without subpixel rendering, so the call changes nothing
   there, and the text goldens pass against Chromium's captures without it (the test checks only the filter each
   library was given). From: Progress, "FreeType thread safety (2026-11-03)"; "What M9 leaves for the port".
4. **M8 audio on Windows.** Do: listen to themes through OpenAL Soft (the package ships its Windows natives). No
   PowerShell equivalent of `play-theme.sh` exists yet; by hand it is what the script does: `dotnet build
   Tools\PlayTheme -c Release`, then `dotnet Tools\PlayTheme\bin\Release\net10.0\PlayTheme.dll <the script's
   arguments>`. Passes: it sounds as it did on Linux on 2026-11-02 (the math is ported, so results should match) and the
   audio tests pass in item 1. From: `Docs/Audio.md`, Status, "Heard, but not run on Windows".
5. **Hidden documents and minimizing.** Do: two runs. (1) The sandbox, which logs what a minimize does: `dotnet run
   --project Samples\Statventure.Sandbox -- --log-visibility` (it logs as `statventure-sandbox` in `%APPDATA%\Stat
   Fick\logs`); minimize it and restore it, with sound playing (`--cutscene jiruan --volume <a level of your choosing>`)
   and with none. (2) The game (the packaged `Stat Fick.exe`): resized, minimized from the taskbar and restored, quit,
   started again. Passes: (1) GLFW's iconify reports the minimize; the document goes hidden as under X11 (the window's
   blur, then the visibility change; on restore the visibility change, then the focus), its timers are throttled, and
   the sound pauses unless the page is audible. (2) the game's window comes back as it was, and its next start opens at
   the size it had before the minimize (the game keeps the window's state only while it is neither minimized nor full
   screen, Q19: `settings.json`'s `window`). The game plays no music in GM1 (Q15): its sounds are the interface's. From:
   Small tasks above, "Window host" ("Not checked: ... Windows"); `Docs/Scripting.md`, "Hidden documents";
   `Docs/Audio.md`, Status, "Not checked automatically"; GM1 step 2 (the window's state).
6. **GPU renders on a Windows GPU.** Do: item 1's `test.ps1` on the Windows PC's GPU (the M6 and M7 goldens are in it).
   Passes: every render golden passes as on this PC's AMD GPU and on lavapipe; a failure is reported as it is, its rule
   found, not given a wider margin. Since the user's Q90 (2026-12-04; `Docs/Renderer-3D.md`, "Cel shading at each
   sample") the cel shading runs at each sample where the device has `sampleRateShading`: `CelPerSampleTests`'
   `TheCelShadingFollowsTheDevice` says whether the Windows PC's GPU has it (it fails naming the GPU when not; then the
   game shades once per pixel there, the fallback, and the comparisons Q82 tightened on the per-sample pictures fail:
   report it, don't widen them); the same class's tests of the fallback (a second device run as one without the feature)
   pass there as here. From: the Small tasks' Windows bullet ("M6, M7 and M8 never did"); Q90.
7. **Do the tests' redirected folders hold on Windows?** The test process sets `APPDATA`, `LOCALAPPDATA` and
   `USERPROFILE` to a scratch folder ("Decision on test runs and the player's folders"), but this machine's game folder
   and Documents folder come from the known-folder API there (`Environment.GetFolderPath(ApplicationData)` and
   `MyDocuments`), which may not follow the process's variables. Do: in PowerShell 7 (`pwsh`, .NET as the tests),
   `[Environment]::SetEnvironmentVariable("APPDATA", "C:\x\Roaming"); [Environment]::SetEnvironmentVariable("USERPROFILE",
   "C:\x"); [Environment]::GetFolderPath("ApplicationData"); [Environment]::GetFolderPath("MyDocuments")`. Answers:
   `C:\x\…` for both: the redirect covers Windows, so drop the Windows exception from
   `Infrastructure/PerUserFoldersTests.ThisMachinesFoldersAreInTheRunsScratchFolder` and run it; the real folders: the
   Windows suite is not protected from a test that forgets its own folder (mutations never run there), so ask the user
   how to close it (for example a test-only folder override in `GameFolder` and `DocumentsFolder`). From: the 2026-11-05
   decision (Progress, "Test runs kept out of the player's folders").
8. **M11's items (recorded 2026-11-07, completed 2026-11-08 at M11's end; `Docs/Editor.md`, Status, gathers them).**
   (a) *Writing over a pack held open* (steps 2 and 11): `PackRewriteTests.ARewrittenPackKeepsEveryOtherEntryAsItWasStored` in item 1's `test.ps1` writes a pack
   over itself while it is open, as the editor saves (a save in the editor is (g)). Passes: the
   test passes: the writer's new file is moved over the open pack (`PackFile` opens it sharing read, write and delete;
   item 2a is the game's side). From: `Docs/Editor.md`, Status, step 2; `Docs/Assets.md`, "Packs for the editor", "Not
   checked". (b) *Import's default lookup on a file system that ignores case* (step 2): import one terrain description
   whose image is named in another case than the file beside it (it names `vale-height.png`, the file is
   `Vale-Height.png`): in the editor (Import, or a drop; step 12), or through `PackWriter.ImportFile` with the default
   `ImportSources`. Passes: record the answer, whether the import finds the file there; packing the folder refuses that
   name on every system, so if the import finds it, one file imported differs from the folder packed on Windows: report
   it. From: the same places. (c) *A real file drop and a real close* (steps 3, 8 and 11): in the editor's window (drops
   wired by step 8, the refused close by step 11), drop files from Explorer, close it by the title bar, and
   minimize it and close it from the taskbar. Passes: the drop reaches the window with Explorer's paths in its order (a
   dropped `.pak` opens, P27); each close is asked once (`Application.ConfirmClose`), also while minimized; a refused
   one keeps the window running and the next ends it. On Linux the check program is
   `~/.cache/stat-fick-build/claude-work/m11/drop-check.sh`, which isn't on the Windows PC. From: `Docs/Editor.md`,
   "How it works", step 3, "Not checked here (by hand)", and Status, step 3. (d) *The editor in a real window* (step
   4): `Tools\Scripts\editor.ps1` (M12 step 3, never run yet: no PowerShell on the PC or in the cloud) does what
   `editor.sh` does: `dotnet build Tools\Editor -c Release`, then `dotnet
   Tools\Editor\bin\Release\net10.0\Statventure.Editor.dll --repo <the engine folder>`, its arguments passed on
   (`--player-folder <folder>`). Passes: the script builds and starts the editor, its exit code the editor's; the shell shows as
   `editor.sh` shows it on Linux (the by-hand check in "Small tasks"): the window and its title, the zoom keys (Ctrl+=
   and Ctrl+-) through the host, a splitter dragged with the mouse and its cursor. From: `Docs/Editor.md`, "How it
   works", step 4, "Not checked", and Status, step 4. Also New entry by its button and Ctrl+N, a reference picked from
   its list, and Open, Save, Save As and New mod through the file browser (steps 8–12, 14). (e) *The file browser's places on
   Windows* (steps 3 and 8): the drive roots, Documents (the known folder) and the mods folder (`%APPDATA%\Stat Fick\mods`)
   listed, names compared ignoring case (`FileBrowser.NameComparison`), a path typed with `\` and `~\` read. Passes: as
   on Linux, with Windows' own roots and folders. From: `Docs/Editor.md`, "How it works", steps 3 and 8. (f) *The preview's
   sound* (step 13): a sound effect and a theme played in the editor through OpenAL Soft (at a volume of the user's
   choosing). Passes: as on Linux (item 4 for the music). From: `Docs/Editor.md`, "How it works", step 13, "Not checked
   here". (g) *A mod made and loaded* (steps 11 and 14; the game since GM1): a mod made in the editor (`editor.ps1`: New
   mod with its info, a Stand-in item entry, Save) into `%APPDATA%\Stat Fick\mods\`, then the game started from
   `$STATVENTURE_GAME` (`Statventure.Game.exe`), then its Settings (the start screen's button). Passes: the editor's save
   swaps the file in while it is open (8a); the game's log has `[Mods] <file>: loaded (<name> <version> by <author>)`
   and then `[Data] mod <path>` (GM1 step 6's check at the start); the settings screen's mod list shows the mod with its
   name, version, author and file, "Loaded", its switch on; switched off there, the row says "Takes effect when the
   game is next started.", and at the next start the log says `[Mods] <file>: off` and has no `[Data] mod` line for it,
   the list "Off"; switched on again, loaded again. The end-to-end tests pass in item 1's `test.ps1`. From:
   `Docs/Editor.md`, "How it works", steps 11 and 14; `Docs/Game/Foundation.md`, "How it works", steps 6 and 10.
9. **M12's items (recorded 2026-11-12 by M12 step 8; `Docs/Packaging.md`, "How it works", step 8, and Status gather
   them).** The four archives of one version: made with `Tools\Scripts\publish.ps1 -Version <v>` (9h), or the draft
   release's downloads (they carry the Mark of the Web, for 9f); both Windows zips unpacked with Explorer's Extract All
   into a folder of their own. A program without a console is started from PowerShell with `$p = Start-Process ".\Stat
   Fick.exe" -ArgumentList "<arguments>" -Wait -PassThru; $p.ExitCode` (a folder with spaces in an argument in inner
   double quotes). Linux's counterpart of these is `Tools/Scripts/end-to-end.sh` (step 8). (a) *Started from Explorer*
   (steps 3 and 5): double-click `Stat Fick.exe` in `stat-fick-<v>\` and `Statventure Editor.exe` in
   `statventure-editor-<v>\`. Passes: no console window beside either (GUI programs, Q6); the names with their spaces;
   the BRUTAL splash for 2 s first (a key or a click skips it after its first second, Q29); then the game's start screen
   (since GM1: the window titled "Stat Fick", 1440 × 950 on a first start; the dialog in the game's dark look, as its
   approved captures, with Continue greyed and New character focused, then Load, Settings, Quit, About; About, from the
   start screen and, once a character is open, from Menu › About Stat Fick, shows the credits with the version in the
   game's own window) and the editor's "Where is Stat Fick?" (its text naming `Stat Fick.exe`; titled "Statventure
   Editor <v>"); in the `.exe` files' Properties no version details and the system's generic icon (Q15, M12-5: as
   decided). From: `Docs/Packaging.md`, "How it works", steps 3 and 5; `Docs/Game/Foundation.md`, "How it works", step
   9. (b) *The logs* (step 2): `%APPDATA%\Stat Fick\logs`. Passes: one `stat-fick-<date>_<time>.log` per start of the
   game and one `statventure-editor-…` per start of the editor, each starting with the program, `<v>` and the commit, the
   start time and the system (Windows' own description); after 11 starts of one program its 10 newest are kept and the
   other's untouched. Since GM1 a second `Stat Fick.exe` on the same per-user folder doesn't run beside the first
   (GM1-P14, item 10a), so it makes no log of its own; the sandbox, no longer packaged, logs as `statventure-sandbox`
   (its own logs, kept apart). From: step 2; GM1 step 2. (c) *The crash window and the exit code* (steps 2 and 5):
   `Stat Fick.exe` started with `--crash`, then with `--crash-thread`. Passes: the crash window ("Stat Fick stopped
   because of an error", the error's line, "the game crashed on purpose (--crash)" or "… on a thread of its own
   (--crash-thread)", the crash file's path selected; Copy puts the path on the clipboard, "Open logs folder" opens
   Explorer on `logs\`, Close ends it), exit code 1, a `crash-<date>_<time>.txt` naming where ("on the main thread",
   'on the thread "Game crash"'); **no Windows Error Reporting dialog** ("… has stopped working") and no "Application
   Error" event for it in Event Viewer (Windows Logs, Application). From: step 5 (a crash rethrown at once went to WER;
   it is now kept and thrown after the window); GM1 step 2 (the game's crash words). (d) *The editor finding the game* (step 6): its first start's "Where is Stat Fick?" with Windows' places
   (the drive roots, Documents, the mods folder), the unpacked game's folder chosen with the mouse and once typed with
   `\`; the editor then on the game; started again: the remembered folder (`%APPDATA%\Stat Fick\editor\game.json`);
   started with `--game "<the game's folder>"` (each start's log naming the game's data library, its version and kinds);
   a game of another version (another release unpacked beside, or a copy of the game's folder with another release's
   `Statventure.Game.Data.dll`) named with `--game`: step 5's message window ("Statventure Editor can't start", the
   problem naming both versions, the usage naming `"Statventure Editor.exe"`) and exit code 2; the same folder
   remembered: the screen saying both versions. Passes: as `end-to-end.sh` shows on Linux, with Windows' paths. From:
   step 6, "Not checked". (e) *A wrong command line* (step 6): the editor started with `--not-an-option`. Passes: the
   message window ("'--not-an-option' isn't an option." and the usage), Close, exit code 2, no console. From: step 6.
   (f) *SmartScreen* (Q14): the first start of each `.exe` from a zip downloaded from the draft release. Passes:
   "Windows protected your PC", **More info** ("Unknown publisher"), **Run anyway** starts it, as the release's text
   says; record what Windows showed. From: step 7 (the release's text). (g) *The Visual C++ runtime* (Q9): if a Windows
   without the Visual C++ 2015–2022 redistributable is at hand (Windows Sandbox is one, though it may have no Vulkan
   driver), both programs started there. Passes: both start, the three DLLs beside them (`vcruntime140.dll`,
   `vcruntime140_1.dll`, `msvcp140.dll`); without a Vulkan driver the run gets past GLFW (its log has the window's line)
   and stops at the device with a crash file (no window can show: Q24), which still shows the DLLs loaded; record the
   machine and what it showed. From: step 3. (h) *`publish.ps1` and `editor.ps1`* (steps 3 and 6):
   `Tools\Scripts\publish.ps1 -Version <v>` (the runtime's DLLs from the redistributable's `/layout` and `expand.exe`
   into the build cache), then the four archives copied to the PC and `Tools/Scripts/check-packages.sh` run on them
   there; `editor.ps1` as item 8d (it builds the data library too since step 6). Passes: `publish.ps1` ends without
   errors and makes the four; the check passes on them (their listings the committed ones); `editor.ps1` starts the dev
   editor on the repo, its exit code passed on. From: step 3, "Not checked". (i) *A mod made and loaded, packaged* (step
   8; the game since GM1): in the packaged editor on the unpacked game, New mod, a Stand-in item (the game's own kind)
   and a sound effect, Save (into `%APPDATA%\Stat Fick\mods\`); then the packaged game started, and its Settings.
   Passes: the mod saved; the game's log checks and mounts it (`[Mods] <name>.pak: loaded (<name> <version> by
   <author>)`, then `[Data] mod …\mods\<name>.pak`); its settings screen's mod list shows it loaded (as 8g). A copy of
   the mod beside it with its last byte changed (in a hex editor; its index's hash then fails): at the next start the log
   has `[Mods] <copy>.pak: left out: the index doesn't match its hash (damaged)` (a warning), the start screen's line "1
   mod was left out: <copy>. Settings › Mods tells why.", the list "Left out: …", and the good mod still loaded. From:
   step 8 (on Linux the mod is made in-process: `GameFolderModTests`); GM1 steps 6, 9, 10 and 11 (`end-to-end.sh` does
   the same on Linux).

10. **GM1's items (recorded 2026-11-15 by GM1 step 11; `Docs/Game/Foundation.md`, "How it works", step 11, gathers
   them).** Nothing of GM1 has run on Windows. With the packaged `Stat Fick.exe` (item 9's zip) unless said. (a) *One
   instance per player* (GM1-P14, step 2): start `Stat Fick.exe`, then start it again while the first runs (Explorer,
   or item 9's `Start-Process … -Wait -PassThru` for the exit code), once, then several times quickly one after another.
   The named-pipe path is Windows' own and unchanged by the flaky tests' fix (it still awaits on the thread pool: "Small
   tasks left from earlier milestones"), so nothing of it has run. Passes: each later start shows no window and ends by
   itself within a few seconds (at most the 3 s it tries) with exit code 0, also when started several times quickly; the first comes forward (restored if minimized; Windows may only flash its taskbar button when another
   program has the focus: record what it did); the first's log has `[Game] another start asked for the window:
   focused` (`restored, focused` when it was minimized); `%APPDATA%\Stat Fick\stat-fick.lock` stays after both end, and with the first ended by Task Manager (End
   task) a new start runs (the lock went with the process). The channel is a named pipe for the current user only
   (`stat-fick-<16 hex digits>`, from the folder's path in capitals). From: `Docs/Game/Foundation.md`, "How it works",
   step 2, "Not checked". (b) *The file picker's places* (GM1-P15, step 10): Menu › Load Character (Ctrl+O), and Save
   Character (Ctrl+S) with a character open. Passes: the places "Documents" (the Documents known folder, OneDrive's when
   it holds it), "Home" (`%USERPROFILE%`), each ready drive by its letter (`C:\`, `D:\` …), then "Recent" with the
   folders a file was picked in; Up disabled at a drive's root; a path typed with `\` or `/` and a drive letter read, a
   name completed by Tab; the names sorted as the picker sorts them and compared ignoring case; a file ending in
   `.JSON` listed. From: `Docs/Game/Foundation.md`, "How it works", step 10, "Not checked". (c) *Slot file names on a
   file system that ignores case* (Q1, step 5): New character "Ser Alrik", then New character "SER ALRIK", then "Con".
   Passes: `saves\ser-alrik.dat`, then `ser-alrik-2.dat` (a name that meets another in the rule takes the next number,
   never the same file in another case), then `con-2.dat` (a Windows device name starts at `-2`); the slot list (Load)
   shows the three by their names. From: `Docs/Game/Foundation.md`, "How it works", step 5, "Not checked". (d) *The
   window between runs* (Q19, step 2): resize the window and quit (Menu › Exit: on Windows the role's label, no keys);
   start again; maximize it and quit; start again; F11 (full screen) and quit; start again; F11 again. Passes: each
   start opens as the window was left: the size, then maximized (restored to that size), then full screen (the splash
   first, then the window's state put in place after it: a jump), and F11 back to the window as it was; `%APPDATA%\Stat
   Fick\settings.json`'s `window` and `fullscreen` say so. From: `Docs/Game/Foundation.md`, "How it works", step 2 ("The
   window"), "Not checked". (e) *The PowerShell scripts edited by reading only* (GM1 step 2): `build.ps1` (the game
   published in place of the sandbox, the sandbox's leftovers removed by name), `test.ps1` (both test projects),
   `editor.ps1` (the game's data library built beside the editor, from `Game\Statventure.Game.Data`). Do: item 1, then
   `Tools\Scripts\editor.ps1`. Passes: as items 1 and 8d say; `editor.ps1` starts the dev editor on the repo with the
   real data library (its log names `Game\Statventure.Game.Data\bin\Release\net10.0\Statventure.Game.Data.dll` and
   counts its kinds), its exit code passed on. From: `Docs/Game/Foundation.md`, "How it works", step 2, "Not checked".
   (f) *The game's keys and sounds* (steps 8 and 10): on the start screen Escape opens the menu (its last item "Exit",
   no keys); Ctrl+0, Ctrl+= and Ctrl+Plus, Ctrl+- zoom the page; a button pressed, a window opening and closing, a
   character opened sound softly (the effects volume at 60 % on a first start); the settings screen's sliders dragged
   with the mouse. Passes: as on Linux (`Docs/Game/Foundation.md`, "Checks by hand on Linux"). From:
   `Docs/Game/Foundation.md`, "How it works", steps 8 and 10, "Not checked". (g) *The colours a window draws in* (the
   start dialog drawn grey, `gm1-start-grey`: the program draws into its swapchain image, B8G8R8A8 on Linux, and the
   canvas now blits a layer's backdrop between formats; the swapchain's format there and its use as a copy's source are
   unchecked on Windows): a first start of `Stat Fick.exe` on a fresh `%APPDATA%\Stat Fick` (rename the folder aside
   first), then Settings, then About. Passes: the start screen's dialog brown parchment with its leather header as its
   approved captures, not grey, Continue greyed and New character's lettering cream; behind the settings window and
   About the page darkened in its warm brown, not blue-grey (red and blue the right way round); the same with a character
   (Continue enabled). From: `Docs/Game/Foundation.md`, "How it works", "The start dialog drawn grey" and step 11;
   `Docs/Compositing-Port.md`, "The target's format".

11. **GM2's items (recorded 2026-12-02 by GM2 step 13; `Docs/Game/Hero.md`, "How it works", step 13, gathers them).**
   Nothing of GM2 has run on Windows. With the packaged `Stat Fick.exe` (item 9's zip) unless said; Linux's counterpart
   of (a)–(c) is `Tools/Scripts/end-to-end.sh`'s new hero's flow (`Docs/Game/Hero.md`, "How it works", step 13) and of
   the rest the by-hand list (Hero.md, "Checks by hand on Linux"). (a) *The race packs* (the user's Q77; "The race
   packs"): the unpacked game's `packs\` holds `models.pak` and one `models-<race>.pak` per race with models of its own
   (eight since step 9e: the dark elf, dwarf, elf, Goliath, Half-Beast, hobbit, lizardman and Merfolk; the human's are in
   `models.pak`), as `Tools/Packaging/listings/stat-fick-windows.txt` names them; and `build.ps1` (item 1) copies each into
   `$STATVENTURE_GAME\packs\` (run it twice: the second copies nothing). Passes: the game's log names `[Data] Pack
   …\packs\models.pak`, then each `models-<race>.pak` in the ordinal order of the names, then `audio.pak`, `ui.pak` and
   `data.pak` (S3-4 as Q77 changed it). Then a race's pack renamed `Models-Elf.pak` (capitals) and the game started
   again: no `[Data] Pack` line names it (a models pack's name is matched exactly, lower case, on every system;
   `Application.IsModelsPackName`); named back, it mounts at the next start. And `models.pak` renamed `MODELS.PAK`:
   record whether it mounts (Windows' file system finds an area pack by `File.Exists` whatever its case, where Linux's
   doesn't). From: `Docs/Game/Hero.md`, "How it works", "The race packs" (never run on Windows). (b) *The new hero's
   flow in a real window* (steps 8, 11):
   New character, a name, the race carousel (the arrow keys and the strip; each of the nine playable races with its
   figure and its emblem), Choose, the maker (a preset, Random look, a build, a part of the race's own where it has one:
   the lizardman's crest and tail, the Half-Beast's ears and tail, the Merfolk's crest; a colour, the arrow keys among a
   row's options), Begin as <race>, the sheet; do it for at least the human and one race with a pack of its own. Passes:
   as `end-to-end.sh` reads it on Linux (its log lines in `%APPDATA%\Stat Fick\logs\`: `[Races]`, `[Maker]`, `[Hero]`,
   `[Sheet]`, `[Figures]`), and to the eye: each live figure stands relaxed and idles facing the screen's left (Q68) on
   its dark panel, the carousel's emblem rocks about 35° each way once in 8 s (Q67, Q78) lit from the front (Q79), a
   change in the maker drawn at once with no empty frame between, no figure on an enemy-only race in Dev Mode (Q69).
   In the race carousel the nine races stand at their true sizes on one ground line (the user's Q83, `6acf026c`): the
   Goliath fills the panel's height, the elves stand a little shorter, the human, the Half-Beast, the Merfolk and the
   lizardman about three quarters of the panel, the dwarf a little over half, the hobbit well under half; in the maker
   and on the sheet every race fills its panel as before. Step through all nine and look that none is cut at the top or
   the sides and that all feet stand on one line. (c) *The live views paused and let go* (GM2-P16, P33): with a figure
   showing, open the menu (Escape) and close it; minimize the window from the taskbar and restore it; leave the sheet
   for the start screen and open another hero; browse the nine races ten times round. Passes: the figure stands still
   while the menu is over it and while minimized, and goes on from where it stopped; Task Manager's memory of
   `Stat Fick.exe` (and its GPU memory) comes back to about where it was after the browsing (no growth by tens of MB per
   round). From: `Docs/Game/Hero.md`,
   "How it works", step 11 (measured on Linux only). (d) *The emblem pictures at Windows' display scales* (step 10): the
   game at 100 %, 150 % and 175 % (Settings › Display › Scale; restart it). Passes: the carousel's strip, its medallion
   and the sheet's seal show each race's emblem sharp at each scale (a picture chosen per image by its size in device
   pixels; 1 and 1.65 were measured, 1.5 and 1.75 never), the dark theme's seal sepia (Q72). (e) *GM2's sounds by ear*
   (step 12, GM2-P17): the race chosen, a maker choice, Random look, a point spent (several quickly), Level up (Dev
   Mode), Respec, Begin as <race>, at the first start's effects volume (60 %). Passes: as on Linux (Hero.md, "Checks by
   hand on Linux", item 4): one sound per action, each the patch the user picked, nothing on hover. (f) *A hero made on
   one system and read on the other* (step 6's `save.game` v2): a hero made on Linux (race, look, a level up and a point
   spent in Dev Mode) saved as a character file (Menu › Save Character) and loaded on Windows (Menu › Load Character),
   and one made on Windows loaded on Linux; and a slot's file (`saves\<slot>.dat`) copied across into the other's
   `saves\` folder. Passes: the same name, race, look (the figure, the summary in the maker in Dev Mode), level, points
   and attributes on the sheet on both; the file's JSON form the same text but for line endings. From: `Docs/Game/Hero.md`,
   "How it works", step 6 (the save's form), step 13 (the flow's save and continue). (g) *The swapchain and the 3D views*
   (step 11; item 10g's format question): the live figures and emblem composited into the page drawn in the right
   colours (the dark panels warm brown, the skin and the emblems' gold not blue-tinted), at 1440 × 950 and full screen
   (F11). From: `Docs/Game/Hero.md`, "How it works", step 11; `Docs/Compositing-Port.md`, "The target's format". (h) *The
   sound at the start* (GM2 step 13's finding, 2026-12-02: every start on Linux logs a few `[Audio] underrun at <t> s`
   warnings with OpenAL Soft's null device, the first at about 0.16 and 0.24 s of the sound's clock; `Docs/Notes.md`):
   several starts of `Stat Fick.exe` on the real device at a comfortable level; the game plays no music before GM4
   (GM1's Q15), so listen to the output in the first seconds after the splash and press New character, Settings and its
   close at once. Passes: no click, crackle or gap; the first presses' sounds played whole; write down beside it how many
   underruns the start's log has (`%APPDATA%\Stat Fick\logs\`). A person who hears something makes it a task (the
   manager's word); nothing else is investigated. From: `Docs/Game/Hero.md`, "Checks by hand on Linux", item 8.

When done, record: a Progress entry "Windows check" (date, what ran, results, anything that failed and why), a dated line
in `Docs/Notes.md`, and the "Not checked: Windows" lines in `Docs/Assets.md`, Status (and its "How it works" notes),
and in `Docs/Editor.md`, Status and "How it works" (item 8), and in `Docs/Packaging.md`, Status and "How it works"
(item 9), and in `Docs/Game/Foundation.md`, Status and "How it works" (item 10), and in `Docs/Game/Hero.md`, Status and
"How it works" (item 11), turned into "checked on Windows <date>"; then this subsection marked done.

**How each step is finished** (the user's standing rules, for every step of every milestone):
1. Tests: `Tools/Scripts/test.sh` passes in full on the GPU and on lavapipe (the variables are in `CLAUDE.md`). Don't
   tune numbers until a test passes: find the rule. A number the user chose, or a tolerance, isn't yours to change to
   make a test pass; ask. Report failures as they are; a flaky test gets its cause found, not a wider margin. Since M11,
   with workers side by side (the manager's practice, 2026-11-06 and 2026-11-07): every full run, on either driver, and
   every `mutate.py` run takes the shared lock (`flock -o ~/.cache/stat-fick-build/claude-work/full-run.lock …`;
   `Docs/Editor.md`, "Steps"); full runs, and mutation runs whose tests open windows, run inside a headless compositor
   (`cage` on wlroots' headless backend, the user's displays unset), so no window reaches the user's screen; the
   engine's test windows are hidden since M11 step 3, all but `SwapchainTests`' (`engine/CLAUDE.md`). The wrappers use
   `flock -o` and set `MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0`, because MSBuild's reusable nodes
   otherwise outlive the run and keep the lock, and end their `cage` when its command ends
   (`claude-work/m11/step5-full-run.sh` and `step5-headless.sh` are the model).
2. New tests can fail: break each rule they cover, one at a time (`Tools/Scripts/mutate.py`), and account for every
   survivor: nothing can differ (say why) or it's a gap to close. Report the count. Mutation runs are also checked for
   writes to the player's real folders (decided 2026-11-05, "Decision on test runs and the player's folders"): `mutate.py`
   prints `!!! WROTE TO THE PLAYER'S REAL FOLDERS` (and records it in the results file) when a mutation changed this
   machine's game folder or the Documents folder's top level; any such line is a bug to find before the step is done.
   The end-to-end flow (the manager's order of 2026-12-02, from GM2 step 13): a step that changes a screen, a command, a
   log line or a pack that `Tools/Scripts/end-to-end.sh` passes through also runs it once (on the GPU, `--publish`, under
   the shared lock) and keeps it passing, its expectations brought along with the change. The flow isn't part of
   `test.sh`, so nothing else shows it failing (GM2 step 13 found it failing on `main` since GM2 step 8).
3. Docs: this file's Progress section (and "Current task"), the area's design doc, `Docs/Notes.md`, and on the user's
   PC Claude's memory file `stat-fick-port.md`.
4. Commit each finished step to `main` and push, with the commands in `../CLAUDE.md` (a cloud session pushes a branch
   instead). The repo is public on purpose (the user, 2026-12-05), so everything pushed can be read by anyone.
5. At the end of a milestone: tick it under Milestones, update the notes, report what was done and what wasn't checked,
   and stop until the user says to go on.

**What M11 leaves for the port:** the **Statventure Editor** (`Tools/Editor`, the program `Statventure.Editor`;
`Docs/Editor.md`), a separate program on the engine's UI that ships with the game for modding (M11-4; M12 packages it
as a download of its own, `statventure-editor` and `Statventure Editor.exe`: "Decisions for M12", M12-1, M12-2), in English, in the old game's dark colours and Lato. It opens one
pack at a time over the game's packs (P6): a mod in the player's `mods/` folder, or, in the dev setup only, one of the
game's packs in `engine/Assets/Packs`, saved in place. **How a modder uses it:** New mod (a pack in the mods folder
holding `mod/info`, the mod's name, author, version and description, edited in a form of its own; the game doesn't read
it yet, M11-15); then entries: New entry (the top bar or Ctrl+N: a kind and a name in its folder), Duplicate, a game entry
edited (the mod's own copy, P7; "Revert to the game's" drops it), Import (the button or a drop: `.glb` models and stages,
`.terrain.json` terrain, `.css` stylesheets, a record's `.json` form, fonts, images and texts; importing again keeps or
takes each value that differs); every record kind in one generic form made from its definition (a row per field, undo
and redo per entry, a JSON tab with copy and export); the engine's own checks as you edit, the problems at their fields,
at the form's top and in the list; references picked from lists, kept up to date on rename and remove; a live preview
(sound effects and themes, particle effects, models and stages, cutscenes with stand-ins); Save (Ctrl+S; refused while
anything has a problem, so a saved mod loads in the game, as step 14's flow shows from New mod to the game's loaders) and
Save As (a subset into a new file). **How it is started:** `Tools/Scripts/editor.sh [--player-folder <folder>]` from the
repo (Release, the dev setup); the program's options: `--repo <engine folder>` (the dev setup: the game's packs are
`<engine>/Assets/Packs` and can be saved in place), `--game <game folder>` (an installed game's `packs/`, read-only; by
default the `packs/` beside the program), `--player-folder <folder>` (the player's game folder: its mods, and the
editor's own settings in `editor/`: `shell.json`, `recent-places.json`, `volume.json`, `stand-ins.json`; by default this
machine's, so a script passes a scratch one); on Windows `Tools\Scripts\editor.ps1` (M12 step 3). **What the port's own record kinds
(items, enemies, spells, shops) must do to be editable with no editor code (M11-2):** be records as M9's are (`[Record]`,
`[Field]`, `[Subtype]`); mark the kind with `[Kind(display name, folder) { Rule }]` (the folder and name rule New entry and
references use; without a folder New takes a whole path) and their fields with `[Help]`, `[Unit]`, `[Limits]` (only
limits the game's own check already enforces: a new limit is a question for the user, G4), `[Choices]`, `[Colour]`,
`[Bulk]` and `[References(typeof(kind)) { Folder, Rule, Keys, When, Is }]`; and give their rules as a `[Check] static void
Name(T value, CheckContext check)` reporting each problem at its path (with the data, for checks across entries), which
their own loaders run too, so the game refuses what the editor refuses (G4, G5). **How those kinds reach the editor and
the packer was G3, closed by M12-9 (2026-11-08):** the port puts them in a data library of their own,
`Statventure.Game.Data`, which the game links and the editor loads from the game's folder (until then the editor and the
packer take record kinds from any assembly they are given), and G2 (a mod with parts the game can't read) is asked with the game's mod list. Left for later: special views
(a cutscene timeline, a map view, sound or particle editors; M11-2), previews of state machines, UI files and terrain
(M11-13), a stop for sound effects (Small tasks; done 2026-12-22), a mod depending on another mod (P18's known limit), the repo's
script-made packs switching to `packer update` once an editor-made entry is committed into them (P30). Not checked: the
editor in a real window and its sound by ear (Small tasks, "By-hand checks", (a)–(e)) and Windows ("Windows check", items
1 and 8).

**What M10 leaves for the port:** the scene: a tree of `SceneNode`s (local translation, rotation and scale; the world by
Blender's parenting rule as glTF carries it) shown by a `SceneView` (a frame client, its `View3D` in a `surface` element;
it replaced M7's `AnimatedView`), with attachments on the nodes: `Actor`s (figures, placed only by their node), models
(`PlacedModel`), terrain (`PlacedTerrain`: the map is a scene), cameras (`SceneCamera`), a sun (`SceneSun`) and particle
emitters (`SceneEmitter`); instancing a model (`ModelInstance`) makes a scene node per glTF node, each top-level object a
model of its own (outline, glow mask, picking), and hangs its cameras and sun on their nodes (`Cameras`, `Sun`); a hidden
node hides its subtree, and models stay opaque (things appear by visibility, scale, particles and glow; fades are UI
overlays; Q23). F-curves (`FCurve`: Blender's keys, handles, interpolations and easing, in seconds; checked against
Blender 5.2). Cameras and a sun come from glTF stages exported by `make_models.py`'s `export_stage`: the exporter's SCENE
animation mode with "Split Animation by Object" off (a stage's whole timeline one clip), cutscene cameras with sensor fit
Vertical, one white sun with its angle copied into its custom property `angle` (other lights refused), raw lighting units,
and the timeline markers as the scene's custom property `events` (`scene["events"]`, written by `export_scene_markers`);
a stage lives at `models/stages/<name>`. Sequences: the record (`Sequence`, the `scene.*` records, at
`world/cutscenes/<name>` in `world.pak`, `Sequence.Load`) or the C# `SequenceBuilder`, with every track kind (clip,
transform, visibility, animation, palette, event, camera, light, particles, audio, UI); roles bound at play time by
`SequenceBindings` (actors, each with the cutscene's own clip library resolved by name and played by bone names, S7-5;
nodes, models, UI hosts, palettes; stages and effects by path; the audio system); `SceneView.Play` gives a
`SequencePlayer`: `Skip()` to the end state (false when unskippable), `Finish()`, `Seek`, `Rate`, `Pause`/`Resume`, the
reduced variant under the system's reduced motion, cues as events (`Cue`, `Next(name)`; those a skip passes marked
skipped) and `Finished`; a stage's clips outside a sequence through `SceneView.Animate`, on the battle pace. Particle
effects are records (`ParticleEffect`, `models/effects/<name>`), their emitters on nodes by Blender's birth rule. The
audio clock and calls at a time: `AudioSystem.Time`, `Effects.PlayAt`, `Music.PlayAt`, `Music.StopAt` (each a
`ScheduledSound` with `Cancel()`). A sequence's UI tracks set text, classes and attributes in its hosts, whose CSS
animations run on the sequence's clock (`AnimationTimeline`; `Docs/Scripting.md`, "Sequences' CSS animations"). The
sandbox's cutscene mode: `Tools/Scripts/play-cutscene.sh jiruan` (`--volume`, `--dump`). The proof, Ji'ruan's intro, is
test data only (`Tests/.../Scene/JiruanIntro.cs`, `Data/Models/jiruan.glb` and `jiruan-acting.glb`, `Data/Cutscenes/`;
nothing in the packs, Q30), its figures the engine's stand-in test figure. The bar for the port's cutscenes
(`Docs/Scene.md`, "How it works", step 7, "The bar for the port's cutscenes"; S7-1, S7-2, S7-4, S7-5): the 11 other boss
intros, the 7 phase cinematics, the 12 spell vignettes and the banners are made at port time to Ji'ruan's bar: a detailed
Blender stage in the cel, ink and hatch style composed like its old SVG (light sources as layered glowing shells with
their halo as geometry, atmosphere as particles), acting clips authored in Blender on the figures' rigs (a clip library per
cutscene, shared by bone names), particles, the card, sound; the stage and the clips approved by the user through Blender
renders first, before their tests; and the user's requirement (2026-11-05): **the boss and enemy models are as detailed
and high-quality as the cutscene scenes** (the stand-in figure is not the bar; "Open questions for later milestones", "At
port time"). The checks and their limits: a stage's nodes, cameras and sun against Blender's evaluation; its renders
against Blender's, a detailed stage's under `ReferenceLimits.DetailedStage` (S7-12, approved as set on 2026-11-05, S7-13;
M6's limits for every other scene); the acting clips against Blender as M7's clips are; the card against Chromium
captures of the old game (`make-cutscene-references.sh`; the paint fixtures' 12 levels / 0.2 %). Not checked: Windows
("Windows check" above); cc's raster of composited layers (the card's animated bar's two ends, 4 pixels at 1.4 s; a
known difference); the known differences recorded on 2026-11-05 (M5's "Known differences left": slanted box edges, the
shadow's clip inset, bleed avoidance under opaque rounded borders, the square corner's coverage, Blink's effect node for a
2D-scaled box, Skia's rectangle blur on whole pixels); the particles' motion and an animated lens against Blender
(`Docs/Scene.md`, Status, step 5); the proof's sound by ear (its levels and lengths are first guesses).

**What M9 leaves for the port:** `Application.Data` is the game's data: the area packs in `packs/` beside the
executable (since GM2's Q77, 2026-11-22: and a `models-<race>.pak` per race right after `models.pak`; `Docs/Assets.md`, S3-4) (the committed `Assets/Packs/audio.pak` and `ui.pak`, copied there by `build.sh`/`build.ps1`), `classes/`
beside them, the player's `mods/` in the per-user game folder, and the development folder on top
(`ApplicationOptions.DevelopmentFolder` or `$STATVENTURE_DEV_FOLDER`); records are read with `Data.Load<T>(path)`.
`Application.Storage` is the player's game folder: save slots, settings, character files (export and import of the JSON
form, from and to the Documents folder) and "Open game folder". `Application.ReloadData()` remounts the data and
reloads the music, then the game's listeners of `Data.Reloaded` run. The importers (models `.glb`, state machines'
JSON form, terrain `.terrain.json`, stylesheets `.css`; the music through `make-music-data.sh`, the UI pack through
`make-ui-pack.sh`) and `Tools/Packer` (`pack`, `list`, `verify`, `extract`, `dump`; `textconv.sh`, git's diff driver
for `*.pak`). Left to the port: the old game's tables and classes (renamed under the path rule, Q31), the port's own
stylesheet compiled into `ui.pak`, `models.pak` and `world.pak` once there is content to pack (none committed, Q1),
the packer's "update" command once a pack holds imported and editor-made entries, the save record (what a slot holds),
the slot screen and the file picker as in-game UI, and the settings list (the volumes, the old game's display
preferences and zoom). Not checked: Windows (the checklist is "Windows check" above, under "How to continue"); and
the compiled stylesheet's load time (95–180 ms from a pack, Debug, on a loaded machine)
and its JSON form's size (12.5 MB) are recorded as facts, not judged (`Docs/Assets.md`, step 7, "Sizes and load times").

**What M8 leaves for the port:** `Application.Audio` is the sound (paused while the window is minimized):
`Audio.Music.Play("combat@alder-vale")` with music.js's fades, `Stop`, `Music.Volume` (music.js's, before its
limiter), `MasterVolume`, `EffectsVolume`; `Audio.Music.Themes` lists the 55 ids (since M9 step 6 the music is
`audio.pak`'s, read through a `MusicLibrary`; `Docs/Assets.md`, step 6). The game ports `desiredTheme`
(region theme, else `alder-vale`; in battle `combat@<region>` if it exists, else `combat`; a boss's theme, else
`combat`) and saves the volumes (M9). Effects: `Audio.Effects.Register(id, patch)`, `Play(id, volume, pan, pitch)` (since
M9 step 6 every patch in the data, `audio/effects/<name>`, is registered under its name when the sound starts),
`Actor.Sounds` (event name → effect, pan, volume); the port must give the game proper sound effects (user decision
2026-11-03, "Decisions for M8"; the first asked for: slotting a rune), which ones is asked at port time. The old game's one
slider is the music volume. `test-themes.sh` (with `make-theme-references.sh` once on a machine, 2.6 GB) whenever
the synthesizer changes; `play-theme.sh <theme>` plays a theme to listen to it.

**What M7 leaves for the port:** figures are `Actor`s on the nodes of a scene (since M10 step 1 the scene,
`SceneView`, replaces M7's `AnimatedView`: added to the document as a frame client, its `View3D` shown in a
`surface` element; `Docs/Scene.md`); their clips come from the .glb files (exported with
`make_models.py`'s `ANIMATED` settings, markers by `export_markers`), shared by bone names within a rig
family; a rig's state machine is built with `StateMachineBuilder` (pack form in M9, editor in M11); gear
is `ActorItem`s on `socket.<slot>` bones and `ActorGarment`s; the battle pace is the scene's `Rate` (since M10 step 5 also
for the particle emitters no sequence holds and the water's waves, S5-Q1).

**Design docs by area** (read the one for the area you work on): `Docs/Compositing-Port.md` (Blink
compositing, LCD vs grayscale text, inline SVG transforms), `Docs/Scripting.md` (event loop, frame
callbacks, matchMedia, ResizeObserver, Web Animations), `Docs/Renderer-3D.md` (the 3D renderer, M6:
its decisions, how each part works, the Blender reference harness and comparisons, each step's status),
`Docs/Animation.md` (animation, M7: decisions, the Blender and glTF rules it ports, steps, status),
`Docs/Audio.md` (audio, M8: decisions, the old game's audio, method, steps, status), `Docs/Assets.md` (assets and data,
M9: decisions, what exists, method, the on-disk design, steps with their dependencies, format details, status),
`Docs/Scene.md` (scene and sequencer, M10: decisions, what exists, the old game's cutscenes, method, the design, steps
with their dependencies, step details, status), `Docs/Editor.md` (the editor, M11: decisions and the user's rule for
M11, what exists, method, the design with the editor choices proposed for the manager and the questions for the user
about the game, steps with their dependencies, status), `Docs/Packaging.md` (packaging, M12: decisions, what exists,
method, the design, the questions for the user, steps with their dependencies, status). The game's milestones (GM1 on)
have theirs in `Docs/Game/`: `Docs/Game/Foundation.md` (GM1, the game program, its data library, saves and settings:
decisions, what exists in the old game and the engine, method, the design, the questions for the user and the choices
for the manager, steps with their dependencies, status); `Docs/Game/Hero.md` (GM2, the hero: the sheet and the actor
record, the races, the character maker, the live figure, the new look, the humanoid rig family, the emblems; the same
parts). The rest of M0–M5 is described in Progress below.
A new area (M6 on) gets its own design doc in `Docs/`.

**Method.** For the 3D areas (M6 on) the reference is Blender instead: the same scenes rendered by
Blender 5.2, its rule ported and the engine tested against its renders (`Docs/Renderer-3D.md`, "Method").
Everything the old game shows behaves as Chromium 152 (the game's Electron) behaves:
1. Get ground truth first: capture references with the harnesses (`Tools/Scripts/make-*-references.sh`;
   Electron apps that `Tools/Scripts/chromium.sh` runs in Chromium 152 (Electron 44.5.0 from npm, the
   old game's): `Tools/InputReference` (real input), `Tools/PaintReference` (screenshots, any scale),
   `Tools/GameReference` (the old game's screens), `Tools/ScriptReference` (script scenarios), the old
   game's test client `../old-game/test-client`, cc traces) and read the Chromium source
   (`~/.cache/stat-fick-build/reference-src/`, README there; fetch missing files into that folder; in
   a cloud session the folder is empty: fetch what you need from googlesource, which the environment
   must allow). Captures run on Linux (the PC, or the cloud under Xvfb); the 1.65 ones need X11.
   To capture one new input fixture without replaying all of them: filter
   `Tests/Statventure.Tests/Reference/input-fixtures.json` down to it in a scratch file, run
   `Tools/Scripts/chromium.sh Tools/InputReference --shots=<dir> --fixtures=<file> --out=<file> --fonts=../old-game/objects/fonts`
   (for 1.65 add `--ozone-platform=x11 --scale=1.65` instead of `--shots`), then merge its key into
   `input-results.json` (or `scaled/input-results@1.65.json`). Back up a results file before merging.
2. Port the rule from the source, don't fit numbers until a test passes. When a result differs, find the
   rule that explains it (dump the engine's intermediate data and compare). Check the capture setup
   before blaming the engine (see the capture gotchas under Zoom in Progress).
3. Write a test against the reference; `Tools/Scripts/test.sh` must pass in full before a step is done.
   Report failures as they are.

**Keep the notes current.** After each finished step: this file's Progress section, the design doc of
the area (e.g. `Docs/Compositing-Port.md`), and `Docs/Notes.md` for history and gotchas (on the user's PC
also Claude's memory file `stat-fick-port.md`; cloud sessions only see the repo). Write the state
down before a long session's context runs out, so the next chat can pick up from the notes alone.

**Stop at the end of each milestone.** When a milestone's work is done and its tests pass: tick it in
Milestones, update the notes, report to the user what was done, and stop. Don't start the next
milestone until the user says to.

**Ask the user about design choices — at once, never improvise.** The user's standing rule: "If any
questions arise, ask them instantly and do not improvise anything."
- Ask about: anything the player would see, hear or do differently; looks and styles; behaviour the
  old game or Chromium doesn't define; trade-offs between matching Chromium and something else; data
  formats, file and folder layout; scope (cutting, adding or deferring a feature); anything in the
  open questions below.
- Don't ask about what has a clear answer in the code, in Chromium's behaviour or in this file.
- How: the question tool with 2–4 concrete options, the recommended one first with its reason, as soon
  as the question comes up — don't pick a default and carry on, don't save questions for the end.
  Record each answer with its date under "User decisions" (or the milestone's decisions).
- Examples of questions asked so far: LCD vs grayscale text, how tooltips, select lists and validation
  bubbles look, spellchecking, the grabbing cursor, menu bar and OS dialogs, 3D models vs sprites.
- **The exception for M11, the editor only (the user, 2026-11-06):** "For M11, only concern me with questions that
  are meant for the game itself. The editor is at your full disgression, but do inform me of big decisions". The
  manager's reading of it (the M11 manager, 2026-11-06): design choices about the editor itself (its looks, layout,
  behaviour, its own file formats, its tests) are decided by the manager of the session and recorded with their
  reason (`Docs/Editor.md`); workers still stop and report such a choice to the manager instead of assuming; choices
  that change the game (what the game shows, does or loads, data formats the game reads, the shipped game folder,
  anything a player meets outside the editor) still go to the user with the question tool; big editor decisions are
  told to the user. Everywhere else this rule stands as written above. **The exception ended with M11:** from M12
  (2026-11-08) every design choice is asked again, the editor's packaging included ("Decisions for M12").

**Open questions for later milestones** (ask each before starting that milestone; the answers decide
the design and the tests):
- **M6 3D renderer:** answered 2026-10-30 (see "Decisions for M6" below).
- **M7 Animation:** answered 2026-10-31 (see "Decisions for M7" below).
- **M8 Audio:** answered 2026-10-31 (see "Decisions for M8" below).
- **M9 Assets and data:** answered 2026-11-02 (see "Decisions for M9" below), and its 27 format details
  the same day (`Docs/Assets.md`, "Format details"); the questions asked during the steps are in "Decisions for M9"
  and `Docs/Assets.md` (Q28–Q43, S3-1–S3-5, S5-1, S6-1–S6-5, S7-1–S7-6, S8-1, S8-2, S9-A–S9-D). M9 is done.
- **M10 Scene and sequencer:** answered 2026-11-04 (see "Decisions for M10" below), and its 33 step details the
  same day (`Docs/Scene.md`, "Step details"); the questions asked during the steps are in "Decisions for M10" and
  `Docs/Scene.md` (S2-1–S2-3, S3-1–S3-5, S4-1–S4-9, S5-Q1, S5-1–S5-5, S6-A–S6-F, S7-1–S7-14), those of the work beside
  it in the "Decision on …" entries below. M10 is done (2026-11-05).
- **M11 Editor:** answered: the four main questions and four of the detail questions on 2026-11-05, the rest of the
  detail round (M11-9–M11-21) on 2026-11-06 (see "Decisions for M11" below); M11 started on 2026-11-06. Under the
  user's rule for M11 the editor's own design is the manager's (P1–P38, decided 2026-11-06); of the questions about
  the game it raised (`Docs/Editor.md`, "The game's questions (G1–G6)"), G4 and G5 are answered by the user and G1 and
  G6 decided by the manager (2026-11-06, "Decisions for M11"); G2 and G3 are kept for the port ("At port time" below).
  M11 is done (2026-11-08).
- **M12 Packaging:** answered 2026-11-08 (see "Decisions for M12" below; M12-9 closes G3); M12 started on 2026-11-08.
  The detail round (`Docs/Packaging.md`, Q1–Q28), the M12-9 clarification and Q29–Q30 (the BRUTAL splash and the
  credits view, raised by Q11's answer) were answered the same day; nothing is open. How the editor is
  started on Windows (`editor.ps1`, "Windows check", item 8d) is in that doc's step 3.
- **Decisions for the game plan (2026-11-12):** GP-1–GP-7, the user's, asked through the manager: the reworks built in
  while porting (GP-1, which answers "whether the approved port tasks 10, 12, 13 and 14 are built while porting or after
  the faithful port"), milestones cut by aspect (GP-2), each milestone closing with its final art (GP-3), the models
  made by Blender scripts (GP-4), no early playable loop, the milestones ordered for implementation (GP-5), each
  milestone's questions asked at its start (GP-6), their answers recorded in `Docs/Game-Plan.md` under "Decisions for
  GMn" with a line here (GP-7); all in `Docs/Game-Plan.md`, "Decisions for the plan". **GP-8 (the user, 2026-11-15,
  said right after GM2's answers; for every milestone with 3D art):** "I want you to note that i want to assign a lot of
  effort into the 3D Models. I really want them to look very good" (`Docs/Game-Plan.md`, "Decisions for the plan").
- **Decisions for GM1 (2026-11-12):** `Docs/Game-Plan.md`, GM1, "Decisions for GM1" (GM1-1–GM1-13; GM1-10 answers G2;
  GM1-12 and GM1-13, from GM1-3's answer, answered the same day: Dev Mode off by default, its state in `settings.json`).
  **GM1's detail round (Q1–Q24 and Q16b; Q25 and Q26, raised by step 5) answered 2026-11-13**, Q27 and Q28 (raised by
  step 6) and Q29–Q31 (raised by step 8: the confirm's focus, Zoom In's keys, the tooltip's grayscale text) on 2026-11-14, in `Docs/Game-Plan.md`
  ("Decisions for GM1", "GM1's detail round") and `Docs/Game/Foundation.md` ("The detail round", with the manager's decisions GM1-P1–GM1-P19);
  Q32–Q34 (raised by step 9: the Field tools rail's room, "☰ Menu", the layout a hair off Chromium's at 1.65) on
  2026-11-14 too, in the same two places; the manager's GM1-P20 and GM1-P21 (raised by step 11) on 2026-11-15, in
  `Docs/Game/Foundation.md` ("The manager's decisions on the proposals"). Nothing of GM1 is open; GM1 is done
  (2026-11-15).
- **Decisions for GM2 (2026-11-15):** `Docs/Game-Plan.md`, GM2, "Decisions for GM2" (GM2-1–GM2-5 and the three
  follow-ups GM2-6–GM2-8, asked at once on the user's go; not the recommendation: a character maker with the old looks
  as presets and a random button, a live 3D figure on the sheet, a new look with colours, light, line widths and
  hatching all open, the nine seals as 3D emblems; as recommended: the Goliath and the Human left to GM17, the look
  changed only when the hero is made). **GM2's detail round (Q1–Q39, the manager's Q40, and Q41–Q42 opened by the answers) answered 2026-11-15**, in
  `Docs/Game-Plan.md` ("GM2's detail round") and `Docs/Game/Hero.md` ("The questions as asked", with the manager's
  decisions GM2-P1–GM2-P16 in its "Decisions"); nothing of GM2's design is open. **Q45 (2026-11-16, asked by the manager
  for step 6):** a save or character file whose numbers are out of range is corrected silently, as the old game's
  `normalizeCharacter`, never refused for them; in the same two places ("GM2's detail round"; Hero.md, "Questions from
  the steps"), with the manager's GM2-P18 of the same day (a look's models are references, refused when missing; bodies,
  parts and presets enter `data.pak` with their models) in Hero.md's "Decisions". **Q46–Q50 (2026-11-16, step 7's, all
  as recommended):** the sheet's captures approved, the race and level under the hero's name, the seal in full colour,
  the paper doll as shown, and the seal left out of the sheet's picture comparisons (its box masked); in the same two
  places, with the manager's decisions on step 7 (the fixtures' mask hook, the engine fixes on `gm2-engine-fixes`).
  **Q51–Q53 (2026-11-16, asked by the manager on step 8's approval stop):** the race carousel and the character maker approved as captured; a playable race
  with no looks in the data shown but not choosable; in the same two places.
  **Q54 and Q55 (2026-11-16, asked by the manager for step 4a):** the lighter figures ("Yes, use the lighter ones"; with the manager's GM2-P19, a model's
  pieces joined per ink flag, and GM2-P20, a "full" level shipped and a "battle" level for GM5) and the limits for
  detailed figures ("Approve limits now, refine the lines after": `ReferenceLimits.DetailedFigure` from the measurement
  plus about a twentieth, an engine task for the ink's depth allowance later, then the limits tightened); in the same two
  places, the engine items in `Docs/Game-Plan.md`, "Engine items the port will meet". **The manager's answer to step 5
  (2026-11-18):** the human race's swatches are step 9a's, approved there with its builds, faces and presets; until then
  the human presets draw their models' own colours (`Docs/Game/Hero.md`, "Decisions"). **Q58 (2026-11-18, asked by the
  manager with the ink's engine task's measurement):** "Tighten as proposed (Recommended)": the detailed figures' extra
  lines 3.3 % (was 8 %) and unlike ink 9.4 % (was 13.5 %), missed lines and the coverage difference back to M6's 2 % and
  0.12; in the same two places and `Docs/Renderer-3D.md`, "Detailed figures". **Q60 (2026-11-18, asked by the manager on
  the task's final rule; replaces Q58 for the extra lines and the unlike ink):** "Tighten as proposed", by the rule put to
  the user (a limit stays widened only where a scene measures past M6's, at the worst plus about a tenth): unlike ink
  8.3 % (the worst 7.56 %), extra lines back to M6's 3 % (the worst 1.82 %); in the same three places.
  **Q56, Q57 and Q59 (2026-11-16 to 18, asked by the manager with the first humanoid's clips; recorded by step 4b):** a
  ready stance per weapon kind (the six approved), the sheet's, maker's and carousel's figure standing relaxed, and (changing Q10 (a)) the clips checked on the
  smallest and largest bodies in step 9 on the real bodies; with the user's manner for every clip (not stiff, not like a
  drill: ready to fight, the whole body moving), the manager's GM2-P21 (a stance a loop of the arms, laid over by a bone
  mask in GM5), GM2-P22 (the hips' place scaled by the legs' length, and a figure placed by its soles: "the figure's
  ground", an engine task before step 11), GM2-P23 (the keying scripts into the repo later) and the clips' ease; in
  `Docs/Game-Plan.md` ("GM2's detail round") and `Docs/Game/Hero.md` ("Questions from the steps", "Decisions").
  **Q59's showing (2026-11-22, the question tool):** "Yes, both bodies move right" (eight clips on the hobbit's slender and
  the Goliath's strong body, played by GM2-P37's rule; weapons' size per race left to GM3's questions); step 9's approval
  stop for Q59 passed (`Docs/Game/Hero.md`, Q59).
  **Q61–Q65 (2026-11-18 to 20, asked by the manager with step 9a's art; recorded by step 9a):** the shared sets' lists
  (Q61: men's and women's hair 20 each, beards 12, head pieces 8, marks 6, each with "None"), the Side braid before the
  right shoulder (Q62), the human's 69 swatches (Q63), a tie's colour chosen on its own (Q64), a mark made for each face
  (Q65: a mark's model names the faces it fits); the approvals of the builds, the faces, the sets, the swatches and the
  eight presets; the manager's GM2-P25–GM2-P30 (a part made once a sex for the three builds, beards to the widest jaw,
  one-sided parts on the right, head pieces in the outfit's slots, the maker offering a colour only where it is used, the
  Blender comparisons of 9a); in `Docs/Game-Plan.md` ("GM2's detail round") and `Docs/Game/Hero.md` ("Questions from the
  steps", "Decisions"). **Q73 (2026-11-21, asked by the manager on step 9a's report):** "Hide the row": a colour row is
  shown only when its slot has two or more swatches (the human's brows and eye whites gone from the maker), the look still
  holding the swatch; with the manager's GM2-P35 (two close-ups of hair locks owed to an engine task, no limit touched) and
  GM2-P36 (a part's place in its category's list, `look.part`'s `order`, "None" first); in the same two places.
  **Step 10's, the nine emblems (recorded by step 10; `Docs/Game/Hero.md`, "Questions from the steps" and "Decisions"):**
  Q66 (2026-11-20) the nine motifs chosen from two sketches each (the keep, the great tree, the black sun, the helm and
  beard, the pipe, the crested head, the claw marks, the cairn, the shell); the nine medallions approved as renders ("Yes,
  all nine"); Q67 (2026-11-20) the live emblem rocks about 35° to each side, never showing its back (changing Q36's
  "slowly turning"); Q70 (2026-11-21) "Accept for now, fix the engine later": the emblems' own limits
  (`ReferenceLimits.Emblem`: the detailed figures' with extra lines 14.3 %, total ink 18.6 %, coverage 0.154) until an
  engine task stops the line the engine draws where one surface rises from another (`Docs/Game-Plan.md`, "Engine items
  the port will meet"); Q71 (2026-11-21) the carousel's pictures as shown (94 px in the medallion, 36 px in the strip's);
  Q72 (2026-11-21) the dark theme's sepia kept on the sheet's seal; with the manager's GM2-P31 (the emblems' colours from
  the race's accent by one rule), GM2-P32 (the medallion's make) and GM2-P34 (the pictures scaled down from the 640 px
  render).
  **Q77 (2026-11-22, asked by the manager on the races' worker's measure of the pack's size):** "A pack per race":
  `models.pak` keeps the human, the gear, the clips, the emblems and every shared model, each other race has its
  `models-<race>.pak` beside it; M9's S3-4 changed to the five area packs by name with every `models-*.pak` in `packs/`
  right after `models.pak`, in the ordinal order of the names (`Docs/Assets.md`, S3-4); with the manager's GM2-P44 (a
  model's build the same bytes every time), GM2-P45 (a model races share stored once) and GM2-P46 (no smaller model
  record now); in `Docs/Game/Hero.md` ("Questions from the steps", "Decisions").
  **Step 11's, the live views: Q68, Q69 (2026-11-20), Q78–Q81 (2026-11-22), asked by the manager:** the live
  emblem (Q67 above) one whole sway every 8 s (Q78), lit from the front by its view's own light so its face stays lit
  through the sway (Q79; built as 25° left and 30° up, measured), seen by step 10's pictures' camera, 5° up (Q80), held
  to Blender under a limit set of its own for now (Q81: `ReferenceLimits.LiveEmblem`, the emblems' with missed lines
  3.6 % and inside pixels one in 3,100, to be tightened with Q70's engine task); the portraits' figures face
  the screen's left under the game's sun (Q68, not the recommendation); an empty panel for Dev Mode's enemy-only races
  (Q69); with the manager's GM2-P33 (a view's renderer disposed with it, the shadow atlas only where a shadow pass runs)
  and GM2-P47 (the live emblems held to Blender at 640 px, step 10's approved size; their own sizes a measured record);
  **step 11's live figures approved (2026-11-22): "Yes, all three screens"**, and its live emblem under its own light
  (2026-11-22): "Yes, it is right"; in the same two places.
  **Q74–Q76 and the approvals of steps 9b–9e (2026-11-21, asked by the manager with the races' art; recorded by the
  step each concerns, 9b the first; Q75 only at GM2's close, 2026-12-04):** the races' sizes "Yes, the old sizes" (Q74:
  each race as tall beside a human as in the old battles; in the builders the manager's GM2-P38), the lizardman's front
  "Paler plates, own colour" (Q75: the throat, the chest and the belly a second colour chosen from a list, a colour row
  only lizardmen have, the slot `skin.belly`, "Belly" by Q84; built by step 9d), beards "Every race but lizardmen" (Q76),
  and each race's bodies, outfit, faces, colours and presets approved as shown; in `Docs/Game/Hero.md` ("Questions from
  the steps", "Decisions").
  **GM2-P48 (2026-11-23, the manager, on step 13's stop; recorded by step 13):** the packaged game driven by input for
  its checks: a check option of the game, `--do click=<selector>|type=<text>|key=<keys>`, gives the page input through
  the document's own input path, one step a frame after `--run`'s commands, each logged (not an in-process flow, not a
  command per action); with the manager's words on the flow since: a step that changes a screen, a command, a log line
  or a pack the flow passes through runs `end-to-end.sh` once and keeps it passing (2026-12-02; "How each step is
  finished", item 2), the null device's underrun warnings at the start a task only if a person hears something
  (2026-12-02); in `Docs/Game/Hero.md` ("Decisions") and `Docs/Game-Plan.md` (GM2's status).
  **GM2-P49 (2026-11-23, the manager, asked by the races' worker at step 9c; amended the same day):** a race's titles
  of the maker's colour rows (the hobbit's "Waistcoat" and "Buttons", the approved sheets' wordings) are a field of the
  race record, `colourTitles`, absent where a race names none; `race` version 2 as the records' guard asks (version 1
  frozen and upgraded with no titles); the game's titles gain `shirt` "Shirt"; in `Docs/Game/Hero.md` ("Decisions") and
  `Docs/Game-Plan.md` (GM2's status).
  **GM2-P51 (2026-12-03, the manager, after the trap met on 2026-12-02 and 2026-12-03):** a build must never run stale
  compiled shaders: a tooling task of its own makes it impossible to build or test the engine with shader binaries that
  aren't its sources', on Linux, in the cloud and on Windows, preferably by the build compiling them incrementally, else
  by the build refusing by content and a test proving them before any GPU work; no shader, limit or picture changes; the
  stale case proved on lavapipe or without drawing, never on the GPU; in `Docs/Game/Hero.md` ("Decisions") and
  `Docs/Game-Plan.md` (GM2's status). *Done 2026-12-04: the engine's build compiles them by content before it embeds
  them, and the tests stop before any GPU work when the embedded ones aren't the sources' (`Docs/Renderer-3D.md`, "The
  shaders' build"; its Windows side unchecked, "Windows check", item 1).*
  **Q90 (the user, 2026-12-04, the question tool, asked by the manager with the per-sample prototype's measures and the
  lizardman's legs before and after; recorded by its commit with Q82's tightening) and GM2-P52 (the manager, 2026-12-04):**
  when the cel shading's per-sample fix is made: "Now, before the limits (Recommended)": the fix goes in before the test
  limits are tightened (Q82), so they are tightened once on the corrected pictures; a graphics card without the needed
  feature keeps today's shading (the cost told: 20–35 % more frame time for 3D views on the PC's GPU, Ji'ruan's stage at
  full size 5.3 → 7.0 ms, a figure view 0.3 → 0.4 ms). GM2-P52, the build: the cel inputs per sample, the band a hard
  step per sample, the ink's surface record at the pixel's centre (no ink comparison moves); today's shader the fallback
  on a device without `sampleRateShading`, chosen at startup; terrain and water once per pixel as before; the M6 rise's
  cause found first (the hatching read at the sample's place: put right). In `Docs/Game/Hero.md` ("Questions from the
  steps", "Decisions") and `Docs/Renderer-3D.md` ("Cel shading at each sample").
  **Q89 (the user, 2026-12-03, recorded by GM2's Q83 commit):** the race carousel's figures, at their true sizes (Q83),
  held to Blender under a limit set of their own, "Own limit for carousel figures": `ReferenceLimits.CarouselFigure`, the
  detailed figures' with the edges' mean at 4.8 (the hobbit's 4.4, drawn at 42 % of the panel, plus about a tenth); the
  only limit touched; Q82's tightening keeps it (since 2026-12-04 at 4.4, on the hobbit's 4.01 at each sample); in
  `Docs/Game/Hero.md` ("Questions from the steps").
  **Q87 and Q88 (the user, 2026-12-03, recorded by GM2 step 9e):** the Half-Beast's hound ears, hidden by nearly every
  hair style, "Rework them to show" (Q87); the manager's new shape (rising a little from the top of the head, folding
  over and hanging as broad rounded flaps outside the hair to the jaw) "Yes, use the new shape" (Q88), approved before
  9e's final runs and taken into step 9e; in `Docs/Game/Hero.md` ("Questions from the steps").
  **Q85 (the user, 2026-12-03, recorded by GM2 step 9e):** tails "Simulated like hair": a chain of bones swung and
  bent by GM3's simulation (GP-11g), resting on the ground instead of passing through it; GM2 ships them rigid as
  approved, the chains before any battle; in `Docs/Game/Hero.md` ("Questions from the steps") and `Docs/Game/Style.md`.
  **Q83, Q84 (the user, 2026-12-02) and GM2-P50 (the manager, 2026-12-02), recorded by GM2 step 9d:** the race
  carousel's live figures at their true sizes (one scale for every race), the maker's filling the panel (Q83: decided,
  built after 9e in a commit of its own, done 2026-12-03); the game's titles of the new colour rows "Belly", "Fur", "Fur tips" (Q84); the
  Merfolk Saltbraid's comparison owed to an engine task on lines where a mesh lies close on another (GM2-P50); in
  `Docs/Game/Hero.md` ("Questions from the steps", "Decisions"). *GM2-P50 done 2026-12-03: the cause was Blender's
  reference side, not the engine (below, Q86).*
  **Q86 (the user, 2026-12-03, asked by the manager on GM2-P50's task):** the line where a part lies over the body on the
  lizardman's and the Merfolk's pictures is the thin inner line, as the game draws it ("Thin, as the game draws it
  (Recommended)"): the reference tool fixed so those two races are drawn like the other seven, the game unchanged; in
  `Docs/Game/Hero.md` ("Questions from the steps").
  **Q82 (the user, 2026-12-02, asked by the manager on the posed normals' task):** the three widened limit sets
  (`ReferenceLimits.DetailedFigure`, `Emblem`, `LiveEmblem`) are tightened once, after the last race step (9e) and before
  GM2 is ticked, to the worst measured on either driver plus about a tenth (Q58's and Q60's rule); until then no step
  touches them and their comments give the old measures; in `Docs/Game/Hero.md` ("Questions from the steps"). *Done
  2026-12-04 with Q90's fix, in one commit: `Docs/Game/Hero.md`, "How it works", "Q90 and Q82".*
  **GM2's tick (the user, 2026-12-04, the question tool, asked by the manager with all thirteen steps on `main`):** "Tick
  it now (Recommended)": a docs round marks GM2 done; the user's eight checks by hand stay an open list, as GM1's did;
  anything found becomes a task; then the port stops until the user's go for GM3; in `Docs/Game/Hero.md` ("Decisions",
  "GM2's tick") and `Docs/Game-Plan.md` (Status). Nothing of GM2 is open; GM2 is done (2026-12-04).
- **Decisions for GM3 (2026-11-20, asked early at the user's request, before GM3 starts):** `Docs/Game-Plan.md`, GM3,
  "Decisions for GM3": GM3-1 the item models made for close-up, GM3-2 live 3D item pictures, GM3-3 armour fitted to
  every body, GM3-5 the hintless masterworks and Exotics designed by the port for approval (all as recommended); GM3-4,
  not the recommendation, the Transformer the round copper shield everywhere; and the user's word GM3-6: the higher an
  item's rarity, the more fantasy its look (common and uncommon realistic, rare and up fantastic). GM3-1 answers "the
  level of detail of the item models" below. GM3's detail round comes with its design doc. **GM3 started on the user's
  go (2026-12-04, "Go ahead") with GM3-7** (the user's own words, then the question tool: "Rarity ladder stays, all
  anime (Recommended)": armour and items in the anime style too, common and uncommon plain and grounded instead of
  realistic), in `Docs/Game-Plan.md`, "Decisions for GM3". **GM3's detail round (Q1–Q16, answered 2026-12-04; Q15 not
  the recommendation: the doll's slots compact)**, **its picture round (O1–O3, answered 2026-12-04 with the manager's
  samples, all as recommended: the study's look for new-style items everywhere; new-style figures' own shadows on every
  view; one shape per part and maker with each rarity adding finish, every part shaped by the item's rarity)** and **the
  manager's GM3-P1–GM3-P38** (2026-12-04) and GM3-P46 (the mannequin's tone, the same day), GM3-P49 and GM3-P50 (step
  2's questions, 2026-12-05: the fit models double-sided; the spring extras step 5's and `Assets/Models/anime/` out of
  the models packs until step 18) and GM3-P51 (2026-12-05: the second hand brought to the item by a two-bone solve when
  a clip is bound to a body, step 22), with the rest of GM3-P39–GM3-P58 (steps 1 and 3's questions and the manager's on
  their work, 2026-12-04 and 05) and GM3-P59 (step 8's, 2026-12-06: GM2's copies of the race files follow the data's
  record version) and GM3-P60 (2026-12-06: the new-style glow built in step 6 as its part 6c) and GM3-P61–GM3-P66 (step
  5's, 2026-12-06 to 11: a seek's replay rising from the body's rest, a bone's colliders a list, a hung garment's top on
  the body's skin, the springs' broad phase, every step in two parts, the ties between a garment's chains) and GM3-P67
  (2026-12-11: the canvas's coverage atlas never cleared in the middle of a frame, fixed by step 10): GM3-P1–GM3-P67 in
  all, and **GM3's questions from the steps** (Q17–Q343 and Q383, the user, 2026-12-05 to 23; Q17 not the
  recommendation: the fit bodies' hands modelled closed round a grip, their fingers weighted to the hand (Q20); the
  flail's chain swinging by the springs (Q18); Roundtable's weapons approved as the pattern for the other makers (Q19);
  Dwarven's weapons approved (Q21); Elven's weapons approved, Elven making every part of them (Q22, 2026-12-06); Boreal
  Bolt's weapons approved, the hunters' maker (Q23, 2026-12-06); step 2's mannequins match the approved fit models (Q24,
  2026-12-06); from step 6's reports, all as recommended: the new-style ink `#43282a` for every new-style model (Q25),
  old-style figures without shadows of their own as GM2 approved them (Q26), an item in an old-style hand shadowed by
  its hero's whole group (Q27), a new-style glow by step 9's rule, its spread per kind of view (Q28), that spread 4.7
  times the view's outline, 14 px in the game's look (Q30, 2026-12-07); Abyss's weapons approved (Q29, 2026-12-07); from
  step 5's films and measures, all as recommended: every garment chain hinged, the one-piece skirt the form (Q31,
  2026-12-07), the skirt's soft front 4.5 cm out (Q40), the cape's hit radius 3 cm and the garments' rule "nothing
  pushed more than 10 mm at rest" (Q41), the split steps (Q42) replaced by every step in two parts (Q43), the
  neighbouring chains tied (Q44), the films made again approved (Q70) and the cape tied too (Q71), 2026-12-11; from step
  12's report, 2026-12-11: an unknown worn id kept in its slot as the old `unequipItem` (Q72) and the checks' messages
  kept as written (Q73); from step 9, 2026-12-11: Hellmade's (Q32), Hearthforge's after a rework (Q33–Q36: heavier and
  tempered, Q34, with straight double-edged blades, Q35, neither the recommendation; the temper colours then taken out
  on the user's word, Q36) and Outlaw's (Q37–Q39) weapon parts approved, so all eight makers'; the casters' looks,
  ladders, stones and inscriptions approved (Q45–Q55; the Vampiric's thorns and roses, Q47, not the recommendation); the
  club, a knotted cudgel of about 60 cm, and the arrows, in the bow maker's style, the limbs' maker's, one per maker,
  the crossbow's plain bolt kept (Q56–Q62; Q58, Q60 and Q61 not the recommendation); the weapons in GM2 heroes' hands
  approved (Q63); from step 13, 2026-12-11 to 14: Roundtable first, the whole outfit, a helmet with every heavy armour
  as the old game's and Roundtable's blue tabard from rare (Q64–Q67; Q66 and Q67 not the recommendation), Roundtable's
  armours and shields approved (Q68, Q69, confirming GM3-P46's tone), Dwarven's rejected, made bulkier with the mail
  skirt kept (Q75, not the recommendation) and angular shields, and approved (Q74–Q77), the Church of Talos's design
  (Q78–Q81: a storm templar with a cape, its cloth the Apostles' blood red, Q79, not the recommendation; a gold bolt
  crest; jagged storm shields), approved (Q85), Abyss's a creature's carapace of bare metal, made more monstrous twice
  and approved (Q86–Q88, Q107, Q112–Q114; Q86, Q88, Q107 and Q112 not the recommendation, Q113 the recommendation with
  two more picked), Hearthforge's plain perfect plate with a hearth-red surcoat from rare and arched, fluted shields
  approved (Q115–Q118, Q122; Q115 and Q117 not the recommendation), Hellmade's infernal and ornate, its shields
  flame-cut and always crimson (Q123–Q128; Q123, Q127 and Q128 not the recommendation), rejected as not royal enough
  (Q130), made royal (Q131, Q132) and approved (Q161), so all six makers' heavy armour; the light armour of all seven
  makers that make it approved (Q162–Q189, Q197, Q198, Q209; Q175, Q179 and Q183 not the recommendation); the clothing's
  first questions, the Institute of Magic first, its hood down or up by a switch per hero (Q199–Q208; Q205 and Q206 not
  the recommendation, Q201, Q202 and Q204 the user's own answers); from step 15, 2026-12-12, all as recommended: the
  inventory's look approved (Q89), a key item's picture box like an artifact's (Q90), the status line empty at first
  (Q91), the empty list's old width in the stylesheet with the engine's `ch` left open (Q92), the SVG painter's
  stylesheet fill and stroke and its `stroke-dasharray` (Q93), the scrollbar's arrows in an unused gutter (Q94) and the
  empty rune slot's text in an opacity group and its dashes per side (Q105) for an engine step of their own (step 24),
  step 12's two texts left for later (Q95), the empty rune slot masked in the inventory's fixtures until step 24 removes
  the mask (Q106); from step 11, 2026-12-12: the item's size in the hand a field on the race (Q82), a drawn bow's arrow
  with its nock on the string (Q83) and the rune glyphs glowing softer (Q84, not the recommendation); from step 22,
  2026-12-12, all as recommended: the bow drawn to the body's own anchor (Q102), the string let go over 0.1 s (Q103) and
  the second arm against the body left for now (Q104); from step 16, 2026-12-12 and 13, all as recommended: the compact
  slots approved (Q96), an id the data doesn't know kept as "Unavailable" (Q97, Q109), the tooltip scrolling (Q98), the
  narrow doll's layouts (Q99, Q110, Q119, Q121, Q129), the figure's `stand` kept (Q100), the equip messages on the
  inventory's status line (Q101), the grid's 19 px taken out in the stylesheet (Q108) and two masks until step 24 (Q111,
  Q120); from step 17, 2026-12-13: the armour types, the masterworks and Exotics and the runes in the catalogue
  (Q133–Q137, Q150) and its captures (Q149), all as recommended, and the five sounds picked by ear (Q151–Q155); from
  step 14, 2026-12-13, all as recommended: the item pictures' motion, poses, ink, light and ground (Q140–Q147), their
  limits (Q158), the bow's string left out of the stills (Q159) and the bow's details box for step 20 (Q160); from step
  18, 2026-12-13 and 14, all as recommended: a pack per family with only the packs committed (Q138, Q139), the magic
  strings glowing (Q148) but unlit as a lining (Q192), the flail's chain as filmed (Q156), the parts', the garments' and
  the shields' own limits (Q157, Q210), the armour's pieces shared, in git (Q190), step 13's tones for the cloths
  (Q191), the `bust` preset at variant B for now (Q193), the editor reading a game record only when used (Q194, Q195)
  and the mod check's game side shipped (Q196); from step 13's clothing and the armour's remakes and step 18's later
  batches, 2026-12-15 to 23, Q211–Q343 and Q383, summed up in `Docs/Game-Plan.md`, "Decisions for GM3"), in
  `Docs/Game/Arms.md` ("Decisions"; Q72 and Q73 in "How it works", step 12). Q12 gives the go for the engine item "The
  painter paints every row of a scroll container" ("Small tasks left from earlier milestones"), built by GM3's step 10
  (done 2026-12-12).
- **GP-9, GM12 dissolved (the user, 2026-11-20):** `Docs/Game-Plan.md`, "Decisions for the plan": the three new
  regions designed and built by GM4 as far as the map goes and filled in by GM6, GM9, GM10 and GM11 with their systems;
  GM4-4 answered by it, GM12's questions moved (GM4-9, GM4-10, GM9-6); 17 milestones, the numbers kept.
- **Decisions for GM4 (2026-11-20, asked early at the user's request, before GM4 starts):** `Docs/Game-Plan.md`, GM4,
  "Decisions for GM4" (with GM4-9b, castle cities allowed in the new regions, from the review the same day): the old map's frame (GM4-1), two shared settlement models, not the recommendation (GM4-2), the
  three sites each their own (GM4-2b), a marker (GM4-3), the old clock (GM4-5), blank parchment for unentered regions,
  not the recommendation (GM4-6), an inked gauntlet (GM4-7), a small set of map sounds (GM4-8), the new regions drafted
  and approved (GM4-9), two themes each (GM4-10). GM4-7 answers "the grabbing cursor's design" below.
  **GM4 started 2026-12-22;** its design doc `Docs/Game/World.md` has GM4-11 to GM4-18, answered that day (the regions as
  data that can grow, weather in mods, the three new regions), GM4-48 to GM4-53, answered the same day (the new regions'
  drafts approved, in `Docs/Game/New-Regions/`; Starfall one night in 6 over the Starpit Plain; the Iron Barrens in its
  south; the route planner always the fastest way), GM4-19 and GM4-28 to GM4-31, answered the same day (the engine's sound,
  the old window's faults, the header's weather, the map's sounds), the 24 open questions, the manager's GM4-P1 to GM4-P28
  and the steps.
- **Decisions for GM5 (2026-12-23, on the user's go):** `Docs/Game/Combat.md`, "Decisions", in short in `Docs/Game-Plan.md`,
  "Decisions for GM5": the plan's GM5-1 to GM5-4 and the detail round GM5-5 to GM5-15 on the old battle's faults and the
  weather, all answered; not the recommendation: the 3D stage only (GM5-1), actions that do nothing allowed (GM5-10), no
  change of equipment during a battle (GM5-11). The manager's GM5-P1 to GM5-P16. The same day, with GM6's questions: an
  effect lasts as many whole turns as its text says (GM5-16), the list of the next turns shows what is certain (GM5-17). And from
  the steps (GM5-18 to GM5-21, the recommendations): the Bloodmoon Chalice drinks from all damage, a greyed-out action says why in
  a tooltip, Greater Hellish Rebuke's question looks like the other pickers, a victory without loot has one "Continue". And seven
  more (GM5-22 to GM5-28): only what cures everything gives waiting Action Points back; two traps of a kind on one bearer both wait (not the
  recommendation); immunity holds against Tripwire and Gravity Well; a Purging Elixir protects an ally through their next turn; a
  battle is won the moment the last enemy falls; each hero's true EXP is shown; a first kill's certain drop counts when it is taken.
  Sixteen from step A6 (GM5-29 to GM5-44): the edges of the elements' statuses and reactions, all the recommendations but one: the
  bleeding Exsanguinate deals at once heals nobody (GM5-41). Ten from step C2 (GM5-45 to GM5-54), the battle's screen; not the recommendation: a window
  after an escape or a defeat (GM5-49), and the enemies go on while the sheet is open, up to the player's turn (GM5-51). Two before
  the night (GM5-55, GM5-56): fallen enemies lie for a moment and fade out; the Bloodmoon Chalice drinks from Exsanguinate too.
- **The night of 2026-12-23 to 24 (the question tool):** the cloud session works on, with at most two agents for each milestone. **Design questions
  of the night: "Use my pick for now"** (not the recommendation, which was to collect them): the recommended answer is built, each marked
  "for now, to be confirmed" in the milestone's document and asked in the morning. **Unfinished work: "Yes, a second branch (Recommended)":**
  `claude/eloquent-planck-snimdz-wip` holds every worktree's state (its commits' parents); it is never merged and can be deleted later.
- **The night's questions answered (2026-12-24, a page with all ninety, the answer line pasted into the chat):** "All as built, except: GM5-97 b; GM6-64 b; GM5-94 b; GM5-86 b; GM5-87 b; GM5-91 b;
  GM5-92 b; GM5-93 b; GM5-95 b; GM5-69 b; GM5-74 b; GM5-102 b; GM5-78 b; GM5-61 b; GM5-62 b; GM5-116 b; GM5-117 b; GM6-65 b; GM6-66 b; GM6-67 b; GM6-48 b; GM6-52 b; GM6-55 c; GM6-62 b; GM6-63 b;
  C7-2 b; C7-3 b; C7-4 b; C7-5 b", and for the pages with the battle's looks, its sounds and the towns' sounds: "take recommended" (`a` everywhere). What each letter means, with the options not
  taken: `Docs/Game/Combat.md` and `Docs/Game/Towns.md`, "Decisions" (C7-1 to C7-5 are GM6-69 to GM6-73 there). Of the changed ones only GM5-97 and GM6-64 to GM6-67 were what the session
  recommended. **Decided, not built yet:** both documents list what the answers change, in the order it is built.
- **The mod check and names (2026-12-23, the question tool): "Yes, for all kinds (Recommended)".** An entry whose name its kind can't hold (a weapon
  type "war-scythe") is reported by the mod check too, at the start and in the editor, with the name and the rule; until now it was silently left
  out. (Not only the forge's kinds, nor only the editor's rule.) Built the same day (`ModCheck.PathRules`, `NameRule.Names`;
  `Docs/Game/Foundation.md`, "How it works", step 6): every kind with a name rule of its own and every table under `data/`; a kind
  asked for by its whole path (a model, a stylesheet) may lie in folders of its own, as the game reads it there.
- **Decisions for GM6 (2026-12-23, on the user's go):** `Docs/Game/Towns.md`, "Decisions", in short in `Docs/Game-Plan.md`,
  "Decisions for GM6": GM6-1 to GM6-14, all answered; not the recommendation: the rooms as finished pictures (GM6-1), new
  goods every 12 hours instead of 6 and changed at once with a message (GM6-3, the user's own words), brewed potions
  straight into the pack (GM6-4). The manager's GM6-P1 to GM6-P13. From the steps, the same day (GM6-16 to GM6-21, the recommendations): rest and
  camp don't heal whom nothing can heal, a mod's artifact lies on the Blacksmith's rack, Camping Supplies stand last, and on the
  anvil two alike are told apart by the hand, a cheaper part shows its saving and the whole price, worn pieces come first. And three
  more (GM6-22 to GM6-24, the recommendations): the Apothecary's new texts, the Triage Pouch without "in battle", the true number of recipes.
  Eighteen from step B1 and the review of the rules (GM6-25 to GM6-42), all the recommendations but one: the shop's header counts down in
  whole hours (GM6-26). And three from step B2 (GM6-43 to GM6-45, the recommendations): the button "Sell all non-favorites" says itself why it is
  off, the shops' lines for one or no goods left, the room above a shop in a tiny window decided with its pictures. Open: GM6-15, how many
  pictures of each room.
- **Port task 15, Weather (2026-11-20, the user's new task):** "Decisions for task 15, Weather" below (WX1–WX17): a
  climate per region as weather fronts that drift and ease, one shared set with Control Weather, snow, sand and heavy
  rain slowing travel, visibility in looks only, 23 approved events (`Docs/Port-Tasks/15_Weather/weather-list.md`; Heavy Rain added, WX14); built
  across GM4, GM5, GM7, GM8, GM10, GM13, GM14, GM16 and GM17 (`Docs/Game-Plan.md`, GP-10); Control Weather castable on the map too (WX10); three
  weather classes, Forecast, Cloudstrider and Natural Disaster, designed at GM8's start (WX11, GM8-4); the list's battle
  effects and locations are examples, designed properly when the weather is built (WX12, WX13); Stormwake always rains
  (WX15); bosses whose mechanics touch the weather are integrated with it when ported (WX16); only battles in the open take the
  weather (WX17).
- **GP-11, the anime style for every model after GM2 (the user, 2026-12-02, two messages after the manager's look study,
  and nine answers the same day, GP-11a–GP-11i):** `Docs/Game-Plan.md`, "Decisions for the plan": GM2 finishes as
  planned with its approved models; every model from GM3 on is made in the style of the study's elf woman and human man
  (`Docs/Game/Style.md`, its sheets `Docs/Game/Style/`, its scripts `Tools/Models/anime-study/`); the old-style models
  are reworked when the game is fully ported, the old ones the reference. Six fit models (a man and a woman in three
  builds, the test models' proportions, on the game's skeleton with hair and cloth bones added, the four fingers moving
  as one block, plain underclothes) made by the manager beside GM2 for test-fitting new-style gear; hair, cloth and a
  little soft body swung by spring bones the engine simulates (not M7's keyed secondary motion), an engine part built
  first in GM3; the rest the style asks is GM3's detail round (`Docs/Game/Style.md`, "Open questions for GM3's detail
  round"; answered, decided or deferred on 2026-12-04, each marked there, `Docs/Game/Arms.md`). GP-11j (2026-12-02): the
  six fit bodies approved as shown ("Yes, all six"), in the manager's scratch until a step of GM3 brings them in (GM3's
  step 2, as six mannequins, GM3-P22).
- **At port time:** a requirement, not a question (the user, 2026-11-05, approving Ji'ruan's cutscene stage): the boss and
  enemy models are to be as detailed and high-quality as the cutscene scenes; the stand-in test figure is not the bar
  (`Docs/Scene.md`, "The bar for the port's cutscenes"). The questions: which sounds the game gets (sound effect patches; the port must add proper sound effects, user
  decision 2026-11-03 in "Decisions for M8", the rune slotting sound among them); UI symbols outside Lato and STIX (⚙ ✦ ☾ ↓ ＋ ⚔ ♟ …); how the inline SVG art and its
  transforms map to the Blender remakes; the grabbing cursor's design; the level of detail of the item
  models (these two answered on 2026-11-20: GM4-7, an inked gauntlet; GM3-1, made for close-up). **First read `Docs/Port-Tasks/`:** the user's tasks to add during the port, in their number order
  (decided 2026-11-05); ask whether they come after the faithful port or while porting (left open by the user). Tasks 1
  (Masterwork Elementals), 2 (Guild Rework), 3 (Shop Rework), 4 (Artifact Rework), 5 (New Masterworks) and 6 (New Areas)
  are already done in the old game, so the faithful port brings them over: don't build them again, only remake their
  placeholder art (the README's list: task 1's six masterwork looks, task 2's two guild interiors, task 3's scenes, icons
  and looks, task 4's artifact looks, task 5's Sparkling look and new masterwork looks, task 6's Rift enemies and map
  painting). Also to ask (recorded 2026-11-06, not decided): when to capture the game screens again and bring the tests'
  copy of the stylesheet up to the old game's: before the port starts, or screen by screen as the port reaches each. The
  facts (checked 2026-11-06): the game-screen references (the 22 captured screens, 11 states at 1× and at 1.65:
  `Golden/game-ui.json.gz`, `game-ui@1.65.json.gz`, the `game-*.png` screenshots, `Reference/scaled/game-layers@1.json`
  and `@1.65.json`) and the tests' copy of the stylesheet (`Tests/Statventure.Tests/Data/Game/styles.css`, 3915 lines)
  were made from the old game as it was when they were captured: all came in with the repo's first commit (`f45ca7a`,
  2026-10-30), and the copy is that commit's `old-game/styles.css` byte for byte. The old game's `styles.css` differs from
  it since the user's small changes (`7cdd47e`, 2026-11-03) and grew with port tasks 2, 3 and 5 (4080 lines on
  `a32c5cb`; `diff` against the copy: 3 lines removed, 168 added); its `index.html` and scripts changed too (the class
  information button, the guild room, the shop's reforging, the new map sites). So the engine's game-screen tests check
  the old looks, which is intended for now; the references are to be captured again from the current old game at port
  time, when being the question above (`Tools/Scripts/make-game-references.sh`, which also copies the stylesheet,
  `make-scaled-game-references.sh` and `make-layer-references.sh`; on the user's PC or under Xvfb in the cloud,
  `../CLAUDE.md`).
  Kept from M11 for the user (recorded 2026-11-06, not asked; `Docs/Editor.md`, "The game's questions"), to ask where
  mods and the game's mod list are asked: **G2**, what the game does with a mod that has parts it can't read (a kind it
  doesn't know, or a newer version of one, from a newer editor or made by hand): today it loads the mod and stops with
  an error naming the mod and the part only when that part is used; the alternatives are a check of every mod at start
  that stops naming the mod, or a warning in the log at start, going on as today (recommended then: as today). **G2 is
  answered (the user, 2026-11-12, GM1-10 in `Docs/Game-Plan.md`, "Decisions for GM1"):** a mod list in the settings,
  every mod checked at start, a broken one named and left out. **G3**,
  how the port's own record kinds (items, enemies, spells, shops) reach the editor and the packer, is **closed by M12-9
  (the user, 2026-11-08):** a data library of their own, `Statventure.Game.Data`, with their rules, which the game links
  and the editor loads from the game's folder (not the editor loading the game's program file; not the kinds in the
  engine). Until the port the editor and the packer take record kinds from any assembly they are given.
  From M12 (the user, 2026-11-08; "Decisions for M12"): **an in-game update check** once the game is public somewhere
  (M12-7: a check against that place; until then no check, and releases are drafts on the GitHub repo that the user
  publishes); **new icons for both programs**, the game and the editor, with the port's art pass (M12-5: none in M12, the
  system's generic icon meanwhile; a Windows `.exe` built on Linux carries no icon or version resources, NETSDK1074, so
  the icons need a Windows build or a resource step then: `Docs/Packaging.md`, "The executables' names"); **the
  BRUTAL logo before the game starts and BRUTAL's copyright with the other credits in the game's own screens** (Q11:
  M12 gives both programs a splash and a credits view now, which the port's start sequence and credits screen take
  over).
  A general port task (the user, 2026-11-11): **all enemies are revamped during the port, because their classes have
  changed (task 10) and an upcoming task will change the spell system as well (task 12, Spell Rework)** ("All enemies
  need to be revamped because their classes has been changed and an upcoming task will change the spell system as
  well"). Every enemy, not only those with class levels: the revamp takes both into account, the reworked classes and
  the reworked spells. It includes the narrower point below.
  From task 12 (SP1, SP69): **the port builds the Spell Rework from its approved drafts** (`Docs/Port-Tasks/12_Spell_Rework/`:
  Spell Augmentation and its menu's magic circles, made only in the port (SP25); the element statuses, reactions and
  borrowed statuses; the 381 reworked and 168 new spells; the two new creatures, Mana Golem and Storm Roc; the "(new)"
  mechanics), with its two classes from task 10's drafts. The old game's spells stay as they are until then, and the
  enemy revamp gives enemies the reworked spells and their augmentations (SP16). Bosses can't be defeated outright by
  instant death (SP46).
  From task 12 (the user, 2026-11-11, SP47): **the port reworks the Tier 10 spell animations** (the old game's
  full-screen cinematics, `../old-game/scripts/tier10-cinematics.js`), to go with the reworked Tier 10 spells
  (`Docs/Port-Tasks/12_Spell_Rework/`, one per element in its batch).
  From task 10 (the user, 2026-11-10, C2, C11): **every enemy that uses the old classes is fully reworked during the port**
  (the enemy files' class levels and the bosses' `BOSS_CLASSES`), once the port has built task 10's reworked classes;
  their full rework is not part of task 10's design.
  From task 10 (the user, 2026-11-11, C32), three requirements for the port: **(1) the classes are unchanged in the old
  game; during the port, the classes in the drafts are added** (`Docs/Port-Tasks/10_Class_Rework/`:
  `Class-Rework-Draft.md` and `Class-Rework-Features.md`, all 170, and the 86 tasks 11–14 added at their end: 256; 259 with task 15's three, WX11);
  **(2) during porting, every class is inspected for possible errors and inconsistencies** (in the drafts and against
  the game's rules, before or while it is built); **(3) after the port, every class feature is tested so that it works
  as intended** (every level of all 256 classes, 259 with task 15's, passives and skills included).
  From task 13 (the user, 2026-11-12, NC1, NC19): **the port builds task 13's 79 new classes** from the end of task
  10's drafts ("Classes added by task 13", "Task 13's classes"), with the three duties above, and adds the counts,
  requirement kinds and the Moonfang key item their requirements use (listed there).
  From task 14 (the user, 2026-11-12, DG1): **the port builds task 14, Dungeons, itself**, from
  `Docs/Port-Tasks/14_Dungeons.txt` and the answers in "Decisions for task 14, Dungeons" (DG1 onward); nothing of it is
  in the old game or in drafts. Where an answer leaves a draft to port time, that draft is written and approved then
  (the list ends that section). All its questions are answered (DG1–DG74, 2026-11-12); among what the answers add to
  the task's text: the smithing materials as items with a 75% reforge discount (DG26, DG29–DG32), Nocturne Keep opened
  to non-vampires by Ravenwatch's quest (DG52–DG64, DG73, DG74), the harpy dungeon in the rocky highlands (DG65).
  From task 13 (the user, 2026-11-12, NC7): **the hooded man never offers information on a red class while the player
  is Level 99 or lower;** from Level 100 the red classes (Unreality, Limitbreaker) join his class offers, the
  Limitbreaker despite needing Level 110 (his old rule leaving out classes above Level 100 doesn't apply to it).
  From task 15 (the user, 2026-11-20, WX1): **the port builds task 15, Weather, itself**, across GM4, GM5, GM7, GM8,
  GM10, GM13, GM14, GM16 and GM17 (`Docs/Game-Plan.md`, GP-10), from `Docs/Port-Tasks/15_Weather.txt`, its 23 events
  (`15_Weather/weather-list.md`) and "Decisions for task 15, Weather" (WX1–WX17); nothing of it is in the old game. Left
  to port time, drafted and approved then: each region's climate (WX13), which events move and how they ease (WX9),
  each event's battle effects (WX12), the travel amounts (WX5, WX14), Control Weather's reach and length on the map
  (WX10), each dungeon's and site's weather (WX17), the three weather classes (WX11, GM8-4) and each weather-touching
  boss's integration (WX16).

## Folders

| Path | Contents |
| --- | --- |
| The repo (on the PC: `/run/media/system/M.2_2TB/Stat Fick Repo/`; public on GitHub, the user's word of 2026-12-05) | `engine/` (this tree: engine, port, tests, tools, asset sources) and `old-game/` (the JavaScript game, the port's reference). `../CLAUDE.md` covers the machines it's worked on. |
| `$STATVENTURE_GAME` (on the PC `/run/media/system/M.2_2TB/Stat Fick/`, set in the git-ignored `Tools/Scripts/env.local.sh`; elsewhere `runtime/` in the repo) | Only what the game needs to run (the build output): since GM1 step 2 `build.sh`/`build.ps1` publish the game's program there (`Game/Statventure.Game`, framework-dependent, its data library `Statventure.Game.Data.dll` beside it; the sandbox stood in for it from M9 step 9 until then, and its leftovers are removed by name) with `packs/` beside it, a copy of exactly `Assets/Packs/*.pak` (Docs/Assets.md, S9-A). The game reads `packs/` and `classes/` beside its executable (Q2; `classes/` comes with the port, GM8). |
| The player's game folder (Linux `$XDG_DATA_HOME/stat-fick/`, else `~/.local/share/stat-fick/`; Windows `%APPDATA%\Stat Fick\`) | `settings.json`, `saves/` and `mods/` (every `.pak` directly in it, mounted above the game's packs and classes, below the development folder: Q8, S3-4); `logs/` (M12-8), the editor's own settings in `editor/` (M11), `stat-fick.lock` (one game per folder, GM1-P14); `Application.Storage` (S9-B), `ApplicationOptions.GameFolder` points it elsewhere. The development folder (`ApplicationOptions.DevelopmentFolder` or `$STATVENTURE_DEV_FOLDER`) is wherever it's named. |
| `~/.cache/stat-fick-build/` (Windows: `%LOCALAPPDATA%\stat-fick-build`) | The .NET SDK (unless the system has one), the NuGet cache, Electron 44.5.0 for the harnesses (`electron-44.5.0/`), and on the PC the BRUTAL source for reference. All re-downloadable. |
| `~/.cache/stat-fick-build/reference-src/` | Upstream sources the engine ports from (Chromium 152, Skia, skrifa, read-fonts, Blender's Freestyle) and the game's cc traces; README inside. Only on the PC, not in the repo (user decision 2026-10-30). Re-downloadable. |

Source tree:

| Folder | Contents |
| --- | --- |
| `Engine/Statventure/` | The engine library (one assembly; namespaces `Statventure.*`). |
| `Game/Statventure.Game/`, `Game/Statventure.Game.Data/` | The game's program (assembly `Statventure.Game`, published as `stat-fick` / `Stat Fick.exe`; its parts in folders of their own) and its data library (`Statventure.Game.Data`: the game's record kinds, `save.game` among them; linked by the game, loaded by the editor from the game's folder); GM1 step 2, GM1-P1 (`Docs/Game/Foundation.md`). |
| `Tests/Statventure.Tests/` | The engine's and the editor's tests: unit tests and headless GPU tests with golden images. |
| `Tests/Statventure.Game.Tests/` | The game's tests (its program and data library referenced, the shared infrastructure linked from the engine's tests); since GM1 step 2. `test.sh` runs both projects; the suite's count is their sum. |
| `Samples/Statventure.Sandbox/` | The engine's test bed (since GM1 step 2 not published, logging as `statventure-sandbox`). |
| `Tools/` | Build scripts, the shader compiler, the packer, the Statventure Editor (`Tools/Editor`, M11), packaging (`Tools/Packaging`, M12), the reference harnesses, and the icon sheet's generator (`Tools/IconSheet`, GM1 step 3). |
| `Assets/` | Asset sources: `Assets/UI/styles/` (the port's stylesheets, compiled into `ui.pak` by `make-ui-pack.sh`; GM1 step 1a on), `Assets/UI/icons/` (the 28 icons' outlines and `icons.json`, their boxes; GM1 step 3), `Assets/Audio/effects/` (the eight interface sounds' patches, packed into `audio.pak` by `make-music-data.sh`; GM1 step 4). `Assets/Packs/`: the committed packs (`audio.pak`, `ui.pak`), the game's data's source of truth (M9; `audio.pak` since step 6), copied into `$STATVENTURE_GAME/packs/` by the build. The engine's shaders are in `Engine/Statventure/Shaders/Source/`; `ui.pak`'s fonts come from `old-game/objects/fonts/`. |
| `Docs/` | Plans and notes. `Docs/Port-Tasks/`: the user's tasks to add during the port, in number order (README inside). |

## User decisions (2026-10-16)

- **Characters, enemies, items:** real-time 3D models made in Blender, drawn with cel shading and ink lines in the game's art style. They get full animation sets.
- **Battles:** the current fixed side view (orthographic) on a real-time 3D stage built in Blender.
- **Map:** real-time 3D terrain seen from above. Banners and cutscenes are remade in Blender as well.
- **UI:** a custom, responsive game UI.
  - CSS-like stylesheets compiled into the packs.
  - Screens are built in C#.
  - Text uses the game's fonts (Lato, STIX Two Text): FreeType draws the glyphs and HarfBuzzSharp shapes them.
- **Music:** the live synthesizer is ported to C#. Audio goes through OpenAL Soft.
- **Data:**
  - Classes stay `.json`.
  - Everything else is binary `.pak` files, created and edited with an editor tool.
  - Saves start fresh.
- **Platforms:** Linux and Windows.

**Decisions for M5 (2026-10-17):**
- `title` tooltips and the open list of a `<select>` are game-styled (like the leather combat tooltips; a parchment list in the game font). The engine draws them as styleable elements with a plain default style; the game's stylesheet styles them at port time.
- No native menu bar and no OS dialogs: Save/Load Character, Open game folder, Quit, Reload, Zoom, Fullscreen, About and file picking all become in-game UI.
- Form validation (2026-10-18): the engine checks fields as Chromium does (required, min/max/step, maxlength), blocks the submit, focuses the field, and shows Chromium's message in a game-styled bubble (a styleable element, like the tooltips).
- No spellchecking in text fields (2026-10-18).
- The `grabbing` cursor (map panning) is a game-styled cursor image (2026-10-18); the engine supports image cursors with hotspots.
- Inline SVG (2026-10-25): port CSS transforms for SVG children: the `transform` attribute as a presentation attribute of CSS `transform`, `transform-origin`/`transform-box` and transform animations on SVG elements, and Blink's SVG visual rects (layer bounds). Fill, stroke, opacity and filters stay attribute-only (the art becomes Blender renders); full Blink SVG styling was not chosen. (Since GM3 step 24, the user's Q93 of 2026-12-12: fill, stroke and their kin from the cascade as Blink's; `Docs/Compositing-Port.md`, "SVG paint from the cascade".)
- Game code scheduling (2026-10-25): the engine gets Chromium's event loop — SetTimeout/SetInterval, QueueMicrotask, RequestAnimationFrame, events, ResizeObserver and matchMedia listeners in Chromium's task, microtask and frame order — and C# async/await runs on it (continuations as microtasks, as JS promises; an element animation's Finished is a Task), so the port can mirror the old JavaScript closely. (Chosen over only the four frame APIs, or frame-counted awaits.)
- Web Animations (2026-10-30): port the core of `element.animate`: keyframes with offsets and per-keyframe easing; duration, delay, endDelay, iterations, direction, fill, easing; the animation object with Finished/Ready tasks, Cancel/Finish/Pause/Play, PlayState, CurrentTime, StartTime, finish and cancel events; composited after CSS animations as in Blink; each part tested against Chromium. (Not the game's subset only, not the full API: no KeyframeEffect objects, playbackRate, commitStyles, replace, composite modes or getAnimations.)
- Keyframes in C# (2026-10-30): dictionaries of CSS text with typed options, e.g. `el.Animate([new Keyframe { ["transform"] = "translateY(0)", ["opacity"] = "1" }, new Keyframe { Offset = 0.3, ["transform"] = "translateY(-6%)" }], new AnimateOptions { Duration = 620, Easing = "ease-in", Fill = FillMode.None })`; times in ms as SetTimeout. (Not @keyframes text, not anonymous objects.)
- Path antialiasing (2026-10-25): keep the canvas's own path rasterizer (quarter-pixel cached positions, polygon-flattened curves, its own stroker). Path edges may differ from Skia's by up to ~60 levels; it's a known difference, and SVG paint fixtures compare at a tolerance that covers edge antialiasing. Porting Skia's analytic AA and stroker for paths was not chosen.

**Decisions for M6 (2026-10-30):**
- Reference for the look: Blender renders of the same test models (cel shading in the game's palette, Freestyle ink lines, as in the lizardman test); the engine's renders are compared with them like the UI with Chromium: shading bands and colours closely, lines with a tolerance.
- Ink lines (outlines and inner edges) have a fixed width on screen, scaled with the display's pixel density, whatever the model's size or zoom.
- Shadows: real-time cast shadows on the battle stage and the map, drawn in the art style (shadowed areas take the darker palette tone and hatching).
- Map camera: orthographic, straight down, as the current map (labels, markers and travel lines map over 1:1; zoom 1–10× of fit); the 3D terrain gives relief, light and shadows.
  *Note, 2026-12-22:* since port task 8 the old map zooms from the whole continent to 10× one region's fit; the range
  and its numbers: `Docs/Game/World.md`, "The old window, its camera and input".
- Anti-aliasing: MSAA 4×.
- Target: Vulkan 1.3 GPUs from about 2016 on (GTX 1050, RX 470, recent Intel integrated) at 60 fps in 1080p.
- Models come out of Blender as glTF 2.0 binary (.glb); M9 converts them into the packs.
- glTF reader (step 2, corrected the same day): BRUTAL's own glTF package (`Ahwoo.BRUTAL.Gltf`, referenced since M0) parses the .glb container and its JSON; the engine decodes accessors (component types, strides, sparse), builds the node hierarchy, materials and skins itself. (First answered "own reader" from options that missed the BRUTAL package; asked again.) M9's pack converter reuses it.
- Cel shading (step 3): the lizardman test's rule. Two tones: lit is the slot's colour; shadow is that colour mixed 42% toward the ink `#130e0b` (mixed in sRGB, as the lizardman script did), unless the palette gives the slot its own shadow tone. The band edge is where a white diffuse surface lit by a sun of strength 3 falls below 0.3 (EEVEE: strength/π · N·L, so N·L 0.314, 71.7° from the light). These are the engine's defaults, settable per scene. Band edges are antialiased like Blender's render (over about a pixel, from how fast the light changes on screen), not per MSAA sample.
- Terrain (step 8): per region a 16-bit height image and a cover image on one grid (each point's cover: a palette slot), made in Blender (first versions can be generated from today's field functions); the engine builds the ground in chunks with level of detail; trees, rocks and ruins are placed Blender models. Covers blend softly over three cells around a boundary, the boundary itself warped so it doesn't follow the grid. Water is shaded: a surface at the water level in its palette tones with the light band, broken by two sine wave trains (about 1.5 m and 0.6 m long, crossing, drifting) that tilt its normal by up to about 8°.
- Particles (step 8): flat camera-facing shapes drawn in the shader (disc, ring, spark stretched along its motion, puff with a soft edge, shard), in palette colours, optionally ink-outlined, glowing through the glow pass; size and opacity follow each particle's age (grow in, shrink and fade out), blended over the scene. Asked on 2026-10-31: motion computed from age (start, velocity, gravity, drag, spin; deterministic, rewindable, no collisions); sizes in world units; each effect sets its shapes' proportions (ring thickness, spark width and stretch, shard length and width, puff softness) and its ink line's width (pixels times the device scale, centred on the shape's edge); growing in and shrinking/fading out eased (smoothstep); colour from a start to an end palette slot, mixed in sRGB evenly over the life; depth-tested, no shadows, not hatched; emitters: bursts, steady streams and trails (following a moving object), from a point, sphere or cone, with ranges drawn from a fixed seed.
- 3D views in the UI (step 9, asked 2026-10-31): every 3D view is a `surface` element, the battle and the map included (one path); a background colour or transparent per view; rendered only when its scene, camera or size changes or the game asks; picking: a view says which model and part (and how deep) is under a point.
- Ink lines, mesh feature edges (decided during step 7): where a part lies on another (an armour plate on a body, a strap, a belt) the per-pixel tests see one surface, but Freestyle inks the plate's own creases and open edges; so each mesh's feature edges are found at load and inked where they lie on the visible surface (intersections still get none).
- GPU skinning (step 7): linear blend skinning (glTF's and Blender's default), 4 influences per vertex
  (JOINTS_0/WEIGHTS_0, Blender's export default), or 8 where the file has a second set (the manager's, GM3 step 18,
  2026-12-17). A posed mesh's normals are recomputed from its bent surface as Blender does (measured: Blender's posed
  normals are the deformed mesh's own smooth normals, each vertex averaging its faces weighted by their corner angles,
  sharp edges kept), not turned with the bone matrices (up to about 4° off at a bend).
- Hatching (step 6): in every shadow-tone area (a model's shadow side and cast shadows on scenery), as the lizardman hatched: lines 6 px apart, 1 px wide, at 72°, 35% toward the ink (the old game's battle sprites in a 1080p window), at device scale 1 times the device scale. The pattern is screen-aligned and moves with its model (anchored to the model's origin on screen), so a moving character carries its hatching. A material with the custom property `hatch = 0` (glTF material extras) has none (the lizardman turned it off for its crest and blade).
- Glow (step 6): marked by the Blender shader, through glTF's standard fields: a Principled BSDF with emission is cel-shaded and glows in its emission colour (the lizardman's blade); an Emission shader alone is drawn flat in that colour and glows (its badge and emblem); a Background shader is drawn flat without glow (its pupils; KHR_materials_unlit). The glow looks like the lizardman's halo (its compose.py): the glowing parts in their glow colours blurred by 8 px (alpha boosted 2.2×) with a 2.5 px core over it, behind the whole model (it shows around the model's outline, never over its own parts), sizes at device scale 1 times the device scale.
- Shadows (step 5): everything casts shadows; only scenery (the battle stage, the map terrain and its features; the game marks scenery models) receives them. Characters, enemies and items keep the lizardman's shading (no shadows on them, not even their own). Shadow edges are softened by the sun's size (Blender's sun angle, 3° by default, settable) as Blender renders it: across a shadow's fringe the shadow tone and the lit tone blend by how much of the sun is visible (EEVEE thresholds each sample's hard shadow, then averages), sharp near the caster, softer further away; everything else stays two-tone. (First answered after my wrong description, "crisp edge moved inward"; asked again on 2026-10-30.) No ink outline on cast shadows. Shadow maps fitted to the visible area (orthographic views of bounded areas need no cascades): first decided as one 2048² map; after the soft-shadow correction (a single map can't tell "under" from "behind" for floating parts), 16 maps of 1024², one per direction over the sun's disc as Blender renders a sized sun (it uses 64), in one 4096² atlas (64 MB).
  - *Changed for new-style models (the anime look) by the user's O1 and O2 (2026-12-04; `Docs/Game/Arms.md`, "The picture
    round"), made by GM3 step 6 (`Docs/Renderer-3D.md`, "New-style models, how they're drawn", "Own shadows, how they're
    made"):* a new-style figure or item casts shadows on itself and its group on every view, from one sharp map a view;
    its materials have their own shadow tones, band edges, highlights and glows, no hatching, the warm brown ink
    `#43282a` for every new-style model (the user's Q25, 2026-12-06) and lines where they meet. Old-style figures
    (GM2's heroes, until their rework) as above, no shadows of their own (Q26); a new-style item in an old-style hero's
    hand shadowed by every caster of the hero's group (Q27). A new-style model's glow is GM3 step 9's (Q28; GM3-P60,
    made as step 6c; `Docs/Renderer-3D.md`, "New-style glow, how it's made"): screened over everything, its own model and
    the lines included, held out only by what lies in front of the glowing part, its spread per kind of view as the
    ink's widths; old-style models keep the lizardman's glow above.
- Ink lines (step 4): screen-space. After drawing, a pass finds edges per pixel from model and object IDs, depth and face normals, then draws each line centred on its edge at the set width, with soft edges and round ends (only visible lines, as Freestyle's visible-only linesets). Outline per model: each model (a character with its gear, an item, a piece of scenery) gets the thick outline wherever it meets anything else (the lizardman's external contour, which only met empty background because it was rendered alone). Inner lines, thin: the lizardman's set: silhouettes (one part over another), open mesh edges, creases where faces meet sharper than 120° (face normals more than 60° apart); no lines at colour boundaries. Widths at device scale 1: outline 3.5 px, inner 2 px (the old game's battle sprites in a 1080p window), times the device scale. Ink colour `#130e0b`. Parts without lines: a custom property on the Blender object (`ink = 0`), exported as glTF node extras (the lizardman's "nolines" collection).
- Model colours (step 2): palette slots. Each Blender material names a slot (e.g. `metal.base`, `metal.trim`, `cloth`, `skin`); the engine fills slots from a palette when it draws, so one sword model shows in every metal and one robe in every cloth, as the old game's palettes do. Materials that name no slot in the palette (glows, fixed details) keep their own colour.

**Decisions for M7 (2026-10-31, asked before the milestone started; all the recommended options):**
- Clip set: every pose the old battle stage plays, per rig, with the melee swing split into weapon families. Humanoids (players, companions, humanoid enemies): idle and stunned loops; advance and return (the lunge), flee; attacks: one-handed swing (sword, axe, mace, club, hammer), two-handed swing (greatsword, greataxe, two-handed hammer), thrust (spear, trident, rapier), dagger stab, staff/wand strike, unarmed punch, off-hand swing; shooting: bow (bow, longbow, greatbow), crossbow; cast, skill, item, drink, meditate; guard and evade (enter, then hold); hurt, critical hurt, stumble; death, victory. Quadrupeds (wolf, bear, boar, stag, ram): idle, bite/pounce, horn charge, hurt, stumble, stunned, death, victory. Griffon and dragon: the quadruped set and a wing attack. Wisp and core: idle (float), attack pulse, hurt, death. Bosses: their rig's set plus phase change, transform, an intro entrance and their specials (asked per boss at port time). (Not one attack per weapon kind, not the old game's set only.)
- Root motion: none. Clips animate in place (the model's origin stays; hips may bob, hop or fall); the game moves the whole model for lunges, knock-backs and fleeing, as the old game moves the sprite, so a lunge reaches every target whatever the distance.
- Clip events (a hit landing, a bow's release, a footstep): authored in Blender as pose markers in each action; the export script copies them into an action custom property, which Blender's glTF exporter writes as the animation's extras (it exports no markers itself: checked in its 5.2 source); the engine reads them.
- State machines: data. Per rig a graph of states (clip, speed, loop), transitions (conditions on parameters, triggers, cross-fade time) and any-state entries (hurt, death); M7 builds the format, the runtime and a C# builder; the packs carry it (M9) and the editor edits it (M11); the game sets parameters and triggers.
- Layers and cross-fades: Blender's NLA rules. Layers stack like NLA tracks: each replaces only the channels its clip keys, by its influence; additive layers combine on top as NLA's Combine mode does; a cross-fade is a linear influence ramp (an NLA strip's blend in/out); tested against Blender's NLA evaluation. Clips are exported with the exporter's "Force keeping channels for bones" off, so a clip's glTF channels are the ones its action keys (checked in the exporter's source: by default every bone is written into every clip). (Not explicit bone masks, not one clip at a time.)
- Clip data: glTF's sampled animation. Clips are animated at 60 fps in Blender (the game's frame rate) and exported sampled every frame (the exporter's default, which bakes constraints, IK and drivers into keys); the engine interpolates as glTF specifies. Checked against Blender's own evaluation of the actions: exactly at frames, within a measured tolerance between them. (Not 30 fps, not Blender's F-curves ported.)
- Clip sharing: by bone names, as Blender applies an action to another armature. One clip set per rig family (humanoid, quadruped, griffon, dragon, wisp, core); models of a family share bone names and differ in proportions (races, sexes, builds); a clip plays on any of them with each channel taken relative to that bone's rest pose. Bosses and odd enemies can add clips of their own.
- Gear: rigid items (weapons, shields, helmets, quivers) are their own models attached to socket bones in the rig (hand.R, hand.L, back, head …); armour and clothing that bends are meshes skinned to the wearer's skeleton by bone names.
- Secondary motion (capes, tails, hair, banners, wings): keyed by the animator in each clip, as the old game's loops were authored; no simulation (no spring bones).
- Shape keys: none. Everything moves by bones (a jaw or eyelids are bones); no glTF morph targets.
- Clip events (asked 2026-10-31, step 4): every acting strip fires its markers (influence above 0, also while fading in or out; held strips fire nothing); events are queued while the frame's animations update (in time order, every marker a long frame passes, each loop included) and dispatched in the same frame step as CSS animation events, also awaitable as Tasks; jumping a strip's time (seeking, restarting) fires nothing; a marker's name is the event, nothing more (the game's data decides what each does). (Not a 0.5 or full-influence threshold, not synchronous callbacks, not names with arguments.)
- Fades of rotations (asked 2026-10-31 during step 3): the engine blends the clips' unit quaternions by Blender's component rule. Blender's NLA mixes its quaternion F-curves' raw values, which aren't unit length between an action's keys (the curves interpolate each component), so mid-fade, where both clips turn the same bone, Blender's NLA preview can differ from the game by a few degrees (4° measured on the test swing's 0.15 s fade); the layer tests bake the reference actions' rotations to a unit key per frame first and check the NLA rule exactly. (Not exporting the raw lengths as extras, not slerp fades.)
- State machines in detail (asked 2026-10-31, step 5): a machine has layers, each with its own states and transitions on its own NLA tracks (Replace or Combine per layer; a layer can be empty and play nothing); changing state cross-fades within the layer and the outgoing clip fades out fully, so channels only it keyed go back to what the layers below give (Blender's NLA transition rule: both sides over the lower layers, mixed over every channel). Conditions: bool, int, float and trigger parameters (a trigger is used up by the transition that uses it, and otherwise kept until used or reset); a transition's conditions compare them (==, !=, <, >, ≤, ≥) and must all hold, optionally only after the state's clip has played to a point (its end or a share of it); any-state transitions are checked before the current state's; the first that holds wins; a transition may restart the state its layer is already in only if its "may restart" flag is set (off by default). A transition starting during another cross-fade on the same layer fades over the current blend (the unfinished fade runs on underneath until covered). A state's speed is a number or a float parameter's value, times the animator's rate. Cross-fade times are seconds of the animator's clock. The game also hears each layer's state entered (when its transition starts) and left (when the outgoing clip has faded out), delivered and awaitable like clip events. M7 defines the graph as data records built with the C# builder; M9 adds the pack form and loader, M11 the editor. (Not one-layer machines, triggers-and-clip-ends only, waiting for or cutting a running fade, fixed speeds, clip events only, a JSON form now, fades as shares of clips, restarts only with triggers or never, triggers dropped after an update.)
- Clips during state machine fades (asked 2026-10-31, step 5): both play through: the outgoing state's clip keeps playing while it fades out, the incoming starts playing as it fades in, mixed by Blender's transition rule (which Blender's transition strips apply to held poses; the rule is tested against them with held clips). (Not frozen as Blender's transitions, which would start every action later by its fade time.)
- Gear in detail (asked 2026-10-31, step 6): sockets are dedicated non-deforming bones named `socket.<slot>` (socket.hand.R, socket.hand.L, socket.back, socket.head, socket.hip.L …) parented to the bone that carries them; an item's origin is its grip and its axes line up with the socket's; clips may key a socket. Clothing on a body of other proportions deforms as Blender's Armature modifier deforms it (by the wearer's bones relative to the wearer's rest), so it fits only the body it was made on and garments are made per body type. Items may have their own bones and clips: when the wearer's state machine enters a state, the item plays its clip of the same name (if it has one) on the same clock. (Not attaching to deforming bones with per-item offsets, not glTF's bind-pose refit, not rigid items only.)
- Model approval (port time): the user approves the first model of each rig before the rest of that rig is made: first the first humanoid (with gear and its full clip set, shown as renders and a playing view), then the first quadruped, griffon, dragon, wisp and core. M7 itself animates test models only.

**Decisions for M8 (2026-10-31, asked before the milestone started):**
- Fidelity: the music matches the old game's sample for sample, within float rounding: Chromium 152's Web Audio processing is ported (the oscillators' band-limited wavetables, the biquad formulas, the AudioParam automation timeline, 128-frame render quanta, delay, convolver, compressor, stereo panner, buffer sources) and offline renders of every theme are compared with Chromium's (its OfflineAudioContext, randomness seeded), as M3–M5 did for text and layout. (Not the same graph with own DSP, not by ear.)
- API: a game synthesizer (instruments, voices, a sequencer, effects and buses shaped for the game); the old music scripts (music.js's score engine, music-composer.js, the themes) are rewritten onto it, producing the same sound. (The recommended Web Audio-like API was not chosen.) Inside, ported Blink processing nodes stay private: each instrument builds the same small graph per note as the old scripts did, so renders match Chromium exactly; the game sees only themes, cross-fades, effects and bus volumes. (Not fused per-instrument routines.)
- Music data in M8: generated C# data records (a script reads the old JavaScript data in the harness's Chromium and writes them into the engine's source); M9 adds the pack form, M11 the editor. (Not generated JSON.)
- Sound effects: synthesized from the same nodes (one-shot patches as data), on an effects bus, triggered by the game or by clip events (footsteps, hits); no audio files. Which sounds the game gets is decided at port time. (Not effects from audio files, not none.)
  - **The port adds them (user decision 2026-11-03):** the finished port has proper sound effects. The old game has
    none (music only), so they are new work in the port, not something carried over: the port plans them as part of its
    work, asks which sounds the game gets and makes them as effect patches (above). The first one asked for: a small
    sound when a rune is slotted (from the user's list of small changes to the old game, 2026-11-03).
- The old score engine (asked 2026-10-31): dropped. Every one of music.js's 24 original scores is replaced at load by a remastered theme from music-composer.js (38 themes and the regional battle arrangements); only the composer, its themes and music.js's master chain are ported. (Not ported as a fallback.)
- The FFT (asked 2026-10-31, during step 2): Chromium 152's Web Audio FFT is the RustFFT 6.4.1 crate (`WebAudioRustFft` is stable), which on this PC's CPU (AVX2 + FMA) runs its AVX/FMA algorithms. Port exactly those (AVX butterflies, mixed-radix stages, FMA where it fuses), bit for bit with this PC's Chromium; CPUs without AVX/FMA get the same bits emulated. (Not RustFFT's scalar path or pffft compared within a rounding bound.)
- The convolver's partitioning (asked 2026-11-01, during step 4): Chromium splits an impulse response differently offline (stage FFTs doubling from 128 to 32768 points, all in the render loop) and live (stages of 2048 points up to 12288 frames, the larger later ones on a background thread). The engine always runs the offline structure on the audio thread, bit for bit with the references; the cost of the big stages is measured in step 7. (Not the live structure, with or without a background thread.)
- Output: at the audio device's own rate, as Chromium's AudioContext runs (OpenAL Soft reports it), in 128-frame quanta, about 20 ms queued ahead. (Not a fixed 48 kHz, not ~60 ms.)
- Step 6's questions (asked 2026-11-01, before its code):
  - Theme data: records of the authored specs exactly as `MusicThemes.all()` returns them (55 themes: the regional battle arrangements already expanded, the loudness trims applied), read in the harness's Chromium; the composer's `compile()` and `lint()` are ported and run when the themes load, lint as a test. (Not the base specs with `arrange()` ported, not compiled themes.)
  - Instruments, percussion and rooms: generated records too (`MusicComposer.instruments`, `percussion`, `rooms`), each instrument's kind choosing the C# code that builds its per-note graph; the modes and chord qualities stay constants beside the compiler (they are notation). (Not hand-written tables.)
  - Theme checks: committed fixtures for every instrument kind, percussion voice, texture, room, the master chain and fades (exact or within the sum-order bound); the 55 full themes in an opt-in test (`STATVENTURE_THEMES=1`) against references in the build cache: four Chromium renders per theme, every engine sample inside their per-sample min/max widened by their largest spread (both rules changed later in step 6: see "Fixture sums" and "The full themes' rule" below); run at the end of step 6 and whenever the synthesizer changes. Measured first: 67 minutes of audio, 1.5 GB of float32 per render (gzip: 93 %), Chromium's own renders differing on almost every sample by up to 2e-4 (its pointer-hash summing order). (Not in every suite run, not committed excerpts; the plan's "renders committed" was dropped for the themes.)
  - exp and pow: V8 15.2's `Math.exp` is LLVM libc's correctly rounded exp (at the revision Chromium 152 pins, 3ea89f43); the engine ports it line for line, checked against V8's own results. (Not an own correctly rounded implementation.) Re-asked after checking V8's source and 2 million of its results: `Math.pow` and `**` go through V8's `math::pow`, which calls `std::pow` (flag `use_std_math_pow`, on by default), i.e. the system glibc 2.43 pow in Electron on this PC (all 2 million matched); not correctly rounded, and on this CPU its FMA variant `__pow_fma`. The engine ports glibc 2.43's `e_pow.c` as `__pow_fma` runs it (which multiply-adds GCC fuses pinned down by compiling glibc's source as glibc does and checking against the system pow), FMAs exact in software on CPUs without them; checked against V8 on millions of random arguments and every argument the composer can produce. (Not .NET's `Math.Pow`, which on Windows is UCRT's.)
  - Theme API: string ids as the old game's (`"alder-vale"`, `"combat@alder-vale"`, a boss's id): `Play(id)` with music.js's fades, `Stop()`, the list of ids; `desiredTheme`'s choice and fallbacks come with the game port. (Not typed constants, not a selection API now.)
  - Voice cleanup: a finished voice's nodes are disconnected at the end of the render quantum in which its first source ended (the earliest Chromium's main-thread `onended` can); fixtures get the same from Chromium by suspending the offline render every quantum. (Not dropping voices only once silent.)
  - Fixture sums (asked during step 6): per-note graphs that sum three or more inputs at one node (three-voice strings, the choir, mallets, glass, the metal and drum voices, rolls) differ between Chromium's own renders (its summing order), and IIR filters spread that past the float-rounding bound (a choir note: 4 Chromium renders up to 6.4e-7 apart, the engine 5.75e-7 from one; a violin note, without such sums, bit-identical). Such a fixture passes if Chromium's one committed render lies inside the per-sample min/max of 4 engine renders whose node inputs sum in shuffled orders (a seeded test hook, like Chromium's pointer hash sets), widened by their largest spread. (Not Chromium's spread committed, not exact-only fixtures.) Re-asked with data: against each of 4 Chromium runs of the 30 synthesizer fixtures, 4 orders passed 28–30 (thunder's 5 summed bursts and the gong's 6 partials undersampled, Chromium up to 35 % of the spread outside); 8 and 16 orders passed all; the user chose 16 orders (renders in parallel, about 42 s). (Not 8, not 4 with those voices left to other checks.)
  - The full themes' rule (asked during step 6, after the first run): the engine's one render inside Chromium's 4-run range widened by Chromium's spread passed 49 of 55 themes; the 6 others missed by summing order alone (on them the engine's own 4 shuffled orders spread 0.8e-4 to 2.9e-4, Chromium's 4 runs happened to agree more closely, and the two ranges came within 5–8e-6 of each other). Now both sides are sampled: the engine renders each theme in 4 shuffled orders, and at every sample its range and Chromium's must come within the larger of the two spreads. (Not the fixtures' 16-order rule, not 16 Chromium renders.)
- Step 7's questions (asked 2026-11-01, before its code):
  - Streaming: an audio thread keeps an OpenAL streaming source fed with queued buffers (4 × 5 ms of rendered quanta), refilling the played ones. (Not OpenAL Soft's callback buffer on its mixer thread.)
  - Output path untouched: direct channels (left to left, right to right), HRTF off, OpenAL's output limiter off, the device opened at its own rate, so the samples reach the system mixer as rendered. (Not OpenAL Soft's defaults: ±30° stereo panning, HRTF on headphones, its limiter.)
  - Volumes: the music volume is music.js's (`Soundtrack.Volume`, the master gain 0.58 × volume before the limiter); the effects volume a gain on the effects bus; the master volume a last gain on the mix; all ramp over 40 ms. (Not all as plain gains after their buses' processing.)
  - Headroom: nothing protects the mix; past ±1 the system clips, as Chromium's AudioContext does; effects leave room and step 8's tests catch patches that clip. (Not a master limiter.)
  - Device changes: follow the system's default device without interruption; the graph keeps its rate and OpenAL resamples if the new device's differs (as Chromium does). (Not rebuilding the graph at the new rate, not staying on the first device.)
  - No device: the graph keeps rendering in real time without output and sounds as soon as a device appears. (Not pausing.)
  - Minimized window: all audio pauses and resumes where it was when the window is restored. (Not the old game's stop-and-restart of the theme, which was recommended; not playing on.)
  - Threading: the game's calls (Play, Stop, volumes) are queued and applied by the audio thread before its next quantum, their "now" the graph's time then; no locks while rendering. (Not a graph lock.)
  - Theme starts (asked during step 7, after measuring: a theme start cost 12–23 ms in one quantum on the audio thread, 10–13 ms of it the room convolver's setup, about the whole 21 ms buffer): a worker prepares all 7 rooms' impulse responses and convolver kernels once when the audio system starts, shared by every theme in the room (each convolver keeps only its running state); a theme start then costs about 1–3 ms. (Not preparing on each Play with the switch delayed, not a 60 ms buffer.)
- Step 8's questions (asked 2026-11-02, before its code):
  - Patch form: a patch is a list of layers, each a tone (a wave or harmonics, with a frequency sweep) or a noise burst, through an optional filter, with its own delay, attack, level and decay, as the composer's percussion voices are built. (Not any node graph as data, not composer voices only.)
  - Room: effects are dry, straight to the effects bus. (Not a shared effects room, not the theme's room.)
  - Clip events: an actor has a table from event name to patch, and the engine plays the patch when the event is delivered; game code can also call `Effects.Play(id, volume, pan, pitch)`. (Not game code subscribing every time, not markers naming patches.)
  - Variation: a patch may give pitch and level ranges, drawn per play from a seeded mulberry32, so tests and replays repeat; no range means no variation. (Not none.)
  - Position: pan and volume come from the caller, through the stereo panner; an actor's table uses a pan and volume the game sets on the actor. (Not world positions with a listener.)
  - Voice limits: per patch (4 by default) and 32 overall; past a limit the oldest voice of that patch (or overall) fades out over 5 ms and the new one plays. (Not dropping new ones, not no limits.)

**Decisions for M9 (2026-11-02, asked before the milestone started):** every answer was the recommended option.
- Pack layout: one pack per area: `models.pak` (meshes, clips with their markers, state machines), `audio.pak` (themes, instruments, percussion, rooms, effect patches), `ui.pak` (compiled stylesheets, fonts, images), `world.pak` (terrain, map data), `data.pak` (the game's tables, once the port defines their records). Classes stay loose `.json` (decided 2026-10-16). (Not one game.pak, not a core pack plus packs per region.)
- Compression: Brotli per entry, from .NET's `System.IO.Compression`; an entry that doesn't shrink is stored raw (flagged). No new package. (Not Deflate, not Zstandard (a new package), not none.)
- Hashes: SHA-256 from the framework, per entry plus one over the index; used to detect damaged files and for the editor's change detection. (Not an own CRC32C or xxHash, not the System.IO.Hashing package.)
- Versioning: a version number per record type, fields by position, upgrade code on read for every past layout; fixture files of the old versions are committed and tested, so a layout change can't break old files unnoticed. The same for pack records, saves and settings. (Not tagged fields, not no versioning.)
- Overrides: the virtual file system mounts the game's packs in order, then extra packs from a mods folder, then the loose development folder on top; later mounts win per path. A mod is just another pack; the development folder gives the live-editing and Reload workflow. (Not the development folder only, not no overrides.)
- Where saves and settings live: one per-user game folder on each system, Linux `~/.local/share/stat-fick/` (honouring `$XDG_DATA_HOME`), Windows `%APPDATA%\Stat Fick\`; saves and settings side by side; it is what the in-game "Open game folder" opens. (Not XDG's data/config split, not next to the executable.)
- Save format: binary versioned records with the same serializer and versioning as the packs' data, hashed, written atomically (a temporary file, then a rename), keeping a backup of the previous save. (Not JSON text, not binary plus a JSON mirror.)
- Character export and import: kept. Save Character writes the current save as readable JSON of the new save format (versioned; not the old game's format: old saves aren't imported, decided 2026-10-16), Load Character reads one back; the default folder is Documents, as in the old game; through the in-game file picker (M5: no OS dialogs). So every record has a JSON form as well as its binary one. (Not a copy of the binary save, not dropping the feature.)
- Settings: `settings.json` in the game folder, System.Text.Json, with a version field; unknown keys are kept, missing ones take their defaults. Which settings exist is decided at port time (the old game has battlePace, combatAnimations, battleUi and battleSpeed in `scripts/settings.js` and the music volume in `music.js`; the port adds the master and effects volumes (M8), zoom, window state, display preferences). (Not a binary record, not INI.)
- Scope: M9 packs the engine's own data (models with clips and state machines; themes, instruments, percussion, rooms; effect patches; terrain; compiled stylesheets; fonts) and builds the format, the virtual file system, the serializer, the packer and importer tools, saves and settings. The old game's tables (enemies, spells, artifacts, consumables, key items, races) are converted at port time, when their C# records exist, checked against the old game in Chromium as the music is. (Not converting the tables now, as records or as JSON entries.)
- Shaders and the UI's PNGs: the SPIR-V shaders and the UI's PNGs stay embedded resources of the engine assembly: they're the engine's, not game data, and the engine and its tests work without a pack. (Not an engine.pak.)
- Music data: `MusicData.g.cs` goes. `make-music-data.sh` becomes the music importer: it reads the old scripts in Chromium as now and writes the records into `audio.pak`; the engine loads the themes from the pack; the existing checks (the exact call logs of all 55 themes against `music-logs.json`, the opt-in theme renders of `test-themes.sh`) run on the pack-loaded data. (Not keeping the .g.cs as the source or as a test reference.)
- The packs are the source of truth: committed in the repo in `engine/Assets/Packs/` (the Folders table's `Assets/`, the asset sources; the folder is made by the first step that commits a pack) and copied into the game folder (`$STATVENTURE_GAME`) by the build; importers fill them, the editor (M11) edits them. Binary diffs in git are the accepted cost, so the engine offers a text (JSON) dump of a pack for review. (Not packs built at each build from text sources, not a committed text dump beside each pack.)
- Format details, asked 2026-11-02 after the design doc (in full with reasons in `Docs/Assets.md`, "Format details"; every answer the recommended option except Q15 and Q17):
  - Packs: M9 commits only what exists, `audio.pak` (the music) and `ui.pak` (the five font faces), importers tested on the test assets in the test run (Q1); `packs/` and `classes/` beside the executable, mods in `mods/` in the per-user game folder (Q2); one file system per application, `Application.Data`, passed to loaders, tests mounting their own (Q3); paths lowercase ASCII `a–z 0–9 - _ . /` only (Q4); entry SHA-256 over the uncompressed content (Q5); index hash at mount, entry hash on every read, a mismatch an error naming pack and entry that stops the game (Q6); the development folder holds entries in their own forms (a record as `<path>.json`), mounted only with a development option, re-read on Reload (Q7); every `.pak` in the mods folder in file-name order, adding or replacing, no deletes, no in-game list (Q8); the byte layout as proposed (64-byte `SVPK` header, index at the end, Brotli quality 11 window 22, deterministic) (Q9); a `dump` command plus a git text-conversion driver in `.gitattributes`, one documented `git config` line per clone (Q14).
  - Records: `[Field(n)]` attributes read by reflection into compiled readers and writers, past versions as frozen copies plus hand-written upgrades (Q10); JSON in camelCase with a `$types` table, absent = default, unknown key = error, shortest round-trip doubles, NaN and infinities as strings, bytes base64 (Q11); unions through tagged subtypes (Q12); committed layout signatures per version plus fixtures (Q13).
  - **Saves, not the recommendation (Q15): named save slots.** Free names given by the player, each slot its own file and backup (`saves/<name>.dat` and `<name>.dat.bak`, names under the Q4 rule); the engine lists the folder, no fixed count; the slot screen is the port's; not compressed. (Not one save as the old game, not rolling backups.)
  - Saves are written on every request: serialized on the caller's thread, written by a background writer (the latest state wins), flushed on quit (Q16).
  - **A damaged or unreadable save, not the recommendation (Q17): load nothing and ask.** The engine reports the slot as damaged with its backup's state, the game asks the player (use the backup, start new), and the damaged file is kept aside, not deleted. (Not loading the backup automatically, with or without a notice.)
  - A `settings.json` that doesn't parse: defaults, kept as `settings.broken.json`, logged (Q18). The picker: M9 gives export and import functions, the Documents folder and folder listings; the picker screen is made at port time (Q19).
  - Content: one entry per `.glb` holding its `ModelData`, state machines separate (Q20); one entry per theme, instrument, percussion voice, room and effect patch plus a theme-order list (Q21), with the records' own JSON names (Q22); a compiled stylesheet is the parsed and prepared rules as tokens, checked at import, tested by comparing computed styles with the text-parsed sheet (Q23); fonts registered from `@font-face` rules as Chromium does (Q24); images stored as PNG or SVG bytes, decoded at load (Q25); terrain as 16-bit samples plus the range, converted at load as today (Q26); the class loader at port time, M9 only mounting the shipped `classes/` folder so it can be overridden (Q27).
  - Asked during step 1 (2026-11-03), every answer the recommended option (`Docs/Assets.md`, Q28–Q31): paths Windows can't hold are refused too, wherever paths are checked (a segment ending in a dot; the reserved device names `con`, `prn`, `aux`, `nul`, `com0`–`com9`, `lpt0`–`lpt9`, alone or with an extension; a segment over 255 characters) (Q28); a loose folder's file whose name breaks the rule is an error naming it, and the mount fails, as packing does (Q29); mods are the files directly in the mods folder ending in `.pak` in any case, in ordinal name order (Q30); the old game's class files are renamed under the rule (`black-knight.json`) when the port makes the shipped `classes/` folder, the old game's own files untouched: one path rule for everything (Q31).
  - Asked during step 2 (2026-11-03, `Docs/Assets.md` Q32–Q37, every answer the recommended option): enum values in JSON as the member's camelCase name, an unknown name an error (Q32); the JSON writer leaves out only a null whose default is null, and a field's default is part of its layout signature (Q33); an ordered list of pairs has the dictionary form, a JSON object in order, a repeated key an error (Q34); `$types` an object of name → version, the root's type first (Q35); vectors, quaternions and matrices as arrays of numbers in System.Numerics' order (Q36); adding a subtype to a union is a new version of the union (Q37).
  - Asked during step 3 (2026-11-03, `Docs/Assets.md` S3-1–S3-5, numbered apart since step 4 asked Q38 on; every answer the recommended option): a loose `.json` file is a record when its top-level object starts with `"$types"`, the record at its path without `.json`, by one rule for the packer's input, mounted folders and extract's output, its start read at mount, a start that isn't valid JSON failing the mount, a file entry holding a record's form refused by the writer (S3-1); the dump is one JSON document with each entry's path, kind, lengths, stored form and SHA-256, a record's JSON form, a UTF-8 text file's lines, nothing more for other files and no offsets (S3-2); importers chosen by the source file's name ending, `[Importer("models", ".glb")]` on an `IImporter`, the longest ending winning, two with one ending an error, files they read not packed themselves, found in the engine's assembly (S3-3); `Application.Data` mounts the area packs by name in the order models, audio, ui, world, data, each if present, other files ignored, no `packs/` meaning none, then `classes/`, mods (step 9) and the development folder (S3-4); the development folder is `ApplicationOptions.DevelopmentFolder`, else `$STATVENTURE_DEV_FOLDER`, a missing one an error (S3-5).
  - Asked during step 4 (2026-11-03, `Docs/Assets.md` Q38–Q43, every answer the recommended option): the save file's header is 48 bytes (`SVSV`, a u32 format version 1, the payload's u64 length and SHA-256), then exactly the payload (Q38); a damaged or unreadable save is kept aside when the slot is next written, never by loading, as `saves/<name>.dat.damaged` (`-2`, `-3` … when taken, never overwritten), the backup left as it is, and a damaged backup a write would replace likewise as `.bak.damaged` (Q39); slot names have at most 100 characters (Q40); `Delete(name)` removes a slot's save and backup, files kept aside stay (Q41); a `settings.json` of a newer version is treated as one that doesn't parse (Q42); a setting of the wrong type gives its default, logged, the others are used (Q43).
  - Asked during step 5 (2026-11-03, `Docs/Assets.md` S5-1; the recommended option): a model or state machine from the game's data that reads but breaks its rules is checked at load: `ModelData.Load(files, path)` checks what `GltfImport` checks plus the indices it leaves to BRUTAL (node, mesh, skin, material and root indices; joint indices against the skin; attribute lengths and indices against the vertex count; channel nodes, key counts, increasing key times), `StateMachineDefinition.Load(files, path)` runs `Validate()`, and a failure is a `DataFileException` naming the pack and entry or the file (not state machines only, not nothing at load). The step's own choices were accepted with it: record types `model.*` and `animation.*`, field numbers in declaration order, state machines anywhere by path.
  - Asked during step 6 (2026-11-03, `Docs/Assets.md` S6-1–S6-5, every answer the recommended option): music names outside the path rule are stored by one reversible rule, a capital as `_` and the small letter, `@` as `.` (`audio/instruments/low_spiccato`, `audio/themes/combat.alder-vale`), the library mapping paths back and a theme whose id isn't its path's an error (S6-1); `audio/theme-order` sets the order, theme entries it doesn't name following in path order, an id named twice or without an entry an error (S6-2); no music entries make a library without music (`Play` refuses every id as unknown), missing pieces when some are there are load errors (S6-3); the audio system registers every effect patch of the data under its name when it starts, `Register` still adding or replacing (S6-4); the importer's JSON sources go to a scratch folder in the build cache (`~/.cache/stat-fick-build/music-data/`), not the repo (S6-5).
  - Asked during step 8 (2026-11-03, `Docs/Assets.md` S8-1, S8-2; both the recommended option): a terrain description's name ends in `.terrain.json`, the terrain importer's ending, the committed test terrain keeping its name and the tests copying it under the ending (S8-1); the terrain record is `TerrainData` itself, `terrain` version 1: width, depth, cellSize, heightMin, heightMax, heightSamples (a uint16 list), covers (bytes), coverSlots (strings), waterLevel (float or null), the C# names unchanged and the float heights not stored (S8-2). Accepted with them: the check at load is what the description's loader checks, and a description's unknown keys are ignored as before.
  - Asked during step 9 (2026-11-03, `Docs/Assets.md` S9-A–S9-D; every answer the recommended option): the build also publishes the sandbox, the game's stand-in until the port, into `$STATVENTURE_GAME` (framework-dependent, `dotnet publish --no-build`) with `packs/` beside it holding exactly the committed packs, stale ones removed (S9-A); a public `Application.Storage`, made at the start of `Run()` for `ApplicationOptions.GameFolder` (null: this machine's folder), flushed and disposed after the game's unload on quit and after a failed start or loop (S9-B); a public `Application.ReloadData()` the game calls, no key and no file watcher; a failed Reload is logged and gives false, the old data staying (or only the old music library, when only the music fails) (S9-C); on Reload the theme playing restarts through the usual switch fades only when its music changed (its theme, or any instrument, percussion voice or room, by binary form), else plays on; later `Play` calls use the new library; the data's new and changed effect patches are registered, ones gone from the data stay until quit, patches registered in code stay (S9-D).
  - Asked during step 7 (2026-11-03, `Docs/Assets.md` S7-1–S7-6, every answer the recommended option): every url, in stylesheets and the UI's markup, is a full data path from the root under the path rule, `data:` urls as they are, a relative, `http:`, out-of-rule or missing target refused at import (S7-1); compiling refuses a selector the engine can't parse except one naming another browser's prefixed pseudo-class or pseudo-element (dropped and logged, as Chromium drops it), an at-rule it doesn't handle, an unknown property and a value it can't parse, properties it deliberately ignores staying allowed and dropped (S7-2); the compiled form is the rule structure as records with selectors, media queries and values as CSS tokens, selectors and media queries parsed at load (S7-3); `UiDocument.Files` gives a document the game's data, a @font-face font that is missing or doesn't load is an error naming the sheet that stops the game, a missing or broken image or SVG shows nothing and is logged once (S7-4); `Tools/Scripts/make-ui-pack.sh` copies the five fonts from `old-game/objects/fonts/` under names that follow the path rule into a build-cache scratch folder and packs `engine/Assets/Packs/ui.pak` (S7-5), with the two OFL licence texts as `ui/fonts/lato-ofl.txt` and `ui/fonts/stix-ofl.txt` (S7-6). Accepted with them: the importer takes `.css` only, sheets at `ui/styles/<name>`, fonts at `ui/fonts/`, images at `ui/images/`; the `ui.*` record types; fonts loaded when a sheet is added, @font-face families before the library's own, faces shared per library and given back when the sheet goes; the descriptors honoured (font-family, src with one url() and an optional truetype or opentype format, font-style normal or italic, font-weight, font-display); the tests' plan.

**Decisions for M10 (2026-11-04, asked before the milestone started):** every answer was the recommended option except
the scope (M10-2). The design doc is `Docs/Scene.md`.
- Authoring (M10-1): a cutscene is a sequence record with tracks. The 3D motion (camera moves, the motion of objects and figures) is made in Blender and exported as glTF clips (an animated camera node too), which the sequence references; timing, title cards, music cues, effects and the skip rules are sequencer tracks, authored in the editor (M11) or built in C# as the state machines are (`StateMachineBuilder`). Why: Blender already makes every model and clip and is the reference the 3D is tested against (M6, M7), while cues, the UI parts and skip rules have nothing in Blender to come from. (Not everything in Blender, with timeline markers driving the cues; not code only.)
- **Scope (M10-2), not the recommendation:** M10 builds the engine (nodes, the sequencer, every track kind, tweening, the Blender checks, a test sequence that uses every track) and also remakes one boss intro now as a proof, Ji'ruan's (M10-11). The other game cutscenes (the other 11 boss intros, the phase and special cinematics, the 12 spell vignettes, the banners) are made at port time. (Chosen over the recommended option, which left every game cutscene to port time.)
- Skipping (M10-3): sequences are skippable by default, and a sequence can be marked unskippable. A skip jumps to the end state: every track evaluated at its end (final transforms, the title card hidden, the music cue applied). Vignettes are sequences marked non-blocking. The game binds the skip button and key and decides when its combat-animations setting suppresses a sequence (the old game's `combatAnimations` off plays none and stops one playing). Why: a skipped and a watched cutscene then leave the same scene behind. (Not cutting at once where it was; not "never skippable in the engine", every skip left to the game.)
- Reduced motion (M10-4): a sequence may carry a reduced variant (a shorter duration or a cut list), which the engine plays when the system's reduced-motion setting asks for it; a sequence without one plays as it is. Why: the old game plays every cutscene shorter under reduced motion (a boss intro 2.4 s with its motion off), so the data has to say how. (Not left to the game; not ignored.)
- Nodes (M10-5): a node tree: parents and children, each node with a local translation, rotation and scale and a world matrix, by Blender's object parenting rule as the glTF importer reads it; actors, cameras, lights, particle emitters and plain models attach to nodes; the animated view (M7's `AnimatedView`) becomes a scene with a root node; bone sockets stay for gear (M7). Why: a stage exported from Blender is such a hierarchy already, and one tree places everything one way. (Not flat lists with explicit parent links.)
- Tweening (M10-6): the sequencer's own curves are Blender's F-curves: keys with Bezier interpolation (auto and vector handles), linear and constant, and Blender's easing set (sine, quad, cubic, quart, quint, expo, circ, back, bounce, elastic; ease in, out and in-out), the model the imported clips are made with in Blender; checked against Blender's evaluation with the existing harness. Why: one model for every motion, with a reference to test it against. (Not CSS easing; not both.)
- Clock (M10-7): a sequence runs in real time on the document's frame clock at its own rate (1 by default), independent of the battle pace; it pauses while the document is hidden; the figures it animates follow its rate. (Not tied to the animated view's rate, the battle pace.)
- Audio cues (M10-8): a sequence's sounds and music cues are scheduled on the audio clock from the sequence's start, sample-accurate; a skip or a pause cancels the cues still pending. Why: on the frame, a sound lands only to the frame (16.7 ms) and then to the audio thread's next quantum. (Not triggered on the frame.) Corrected 2026-11-04: the decision said "through M8's scheduling", but M8 has no public scheduling: the game's calls (`Music.Play`, `Effects.Play`) start at the audio thread's next quantum and the audio clock (`AudioGraph.CurrentTime`, `Soundtrack.Schedule`) is internal. The graph inside is sample-accurate, so M10's step 6 adds a play at a time, a clock the game can read and cancelling (`Docs/Scene.md`, "What exists", "Audio").
- Text and screen tracks (M10-9): title cards, captions, the letterbox, flashes and vignettes are UI: a track names UI elements and sets their text, classes and attributes at cue times; their look and motion stay in the game's stylesheet, animated by the UI as the old game's CSS keyframes animated them. Why: the UI already plays CSS animations as Chromium does (M4, M5), so the old title cards carry over rule by rule. (Not text drawn by the engine in the 3D view.)
- Data form (M10-10): a versioned record through the M9 serializer (binary and JSON forms), in `world.pak` under `world/cutscenes/<name>`, plus a C# builder like the state machines'; the editor (M11) edits it. (Not `data.pak`; not a builder only.)
- The proof (M10-11): Ji'ruan's intro (the rift in the Great Alderwood, his four Void Imps, the title card): the engine's test figure stands in for the boss and the imps (a placeholder until the real models), the stage and its camera are built in Blender, the rest is in the sequence. (Not the sequencer only, without a Blender scene; not another boss's intro.)
- Step details, asked 2026-11-04 after the design doc (in full with reasons in `Docs/Scene.md`, "Step details", Q1–Q33; every answer the recommended option except Q31):
  - Step 1, the node tree and the scene: the scene replaces `AnimatedView` and an actor is placed only by its node, `Actor.Transform` goes (Q1; not a wrapper with `Transform` as an alias, not both kept); instancing makes a scene node per glTF node, each top-level stage object a model of its own for the outline, glow mask and picking, as Blender's render draws a contour per object (Q2; not the whole `.glb` one model, not a `group` property); terrain attaches to a node, so the map is a scene (Q3; not left out).
  - Step 2, F-curves: times in seconds (Q4; not frames); double precision, checked against Blender within float32 rounding (Q5; not float32 bit for bit); handle types always stored, positions only for free and aligned handles, auto, auto-clamped and vector handles computed at load by Blender's rule (Q6; not every position stored); no modifiers (Q7; not Cycles, not Cycles and Noise); rotations as Euler XYZ (Q8; not quaternion components, not either by a mode). Asked during step 2 (2026-11-04, `Docs/Scene.md` S2-1–S2-3, all as recommended): the layout `scene.key` (time, value, interpolation, easing, both handle types, absolute handle positions for free and aligned sides only, back, amplitude, period in seconds; Blender's insert defaults) and `scene.curve` (keys, extrapolation, smoothing defaulting to continuous acceleration as Blender 5.2's new F-curves) (S2-1; not handle offsets from the key, not smoothing none by default); the record is the curve, immutable, `Evaluate(seconds)`, handles resolved once and cached, key helpers (S2-2; not data records with a separate evaluator); a curve with no keys, keys not increasing at least 0.01 frame apart or handle positions that don't fit their types is refused when made or loaded, naming the problem, while what Blender's update fixes in handles is fixed the same way (S2-3; not Blender's update in full with an empty curve evaluating to 0, not refusing those handles too).
  - Step 3, cameras and lights from glTF: in the model record as version 2 of `model` and `model.node`, with frozen version-1 copies and upgrades (Q9; not a separate stage record); the exporter's vertical field of view as it is, cutscene cameras with sensor fit Vertical (Q10; not lens and sensor in extras with the fov per view); field-of-view changes as a curve on the sequence's camera track, cuts as camera-track cues (Q11; not `KHR_animation_pointer` and markers, not one camera per shot); one sun per view, raw lighting units, its angle in extras, other light types refused at import (Q12; not point and spot lights, not no lights from glTF); the scene export mode, a stage's whole timeline one clip (Q13; not actions, not NLA tracks).
  - Asked during step 3 (2026-11-04), all as recommended (`Docs/Scene.md`, "Step details", S3-1–S3-5): orthographic cameras read as glTF defines them (the height twice ymag), the stage export putting the exporter's xmag and ymag right from the camera's scale and the render size's aspect, since the exporter computes them as for sensor fit Auto (S3-1; not orthographic stage cameras with sensor fit Auto, not refused); the stage export copies the sun's own angle into the light's custom property `angle` in degrees, a sun without it refused at import naming the file and the light (S3-2; not a default of 3°, not a property set by hand on the sun object); a sun that isn't white refused at import (S3-3; not ignored, not stored unused); the record in the engine's terms: `model` 2, `model.node` 2, `model.camera` 1, `model.light` 1, a perspective camera without a far plane refused (S3-4; not glTF's own fields); instancing hangs `SceneCamera`s and the `SceneSun` on their nodes, listed as `ModelInstance.Cameras` and `.Sun`, none made the scene's by itself (S3-5; not without the lists, not made the scene's when it has none).
  - Step 4, the sequence record, builder and player core: the record's layout as proposed, `scene.*`, every track kind declared in step 4, stages at `models/stages/<name>` (Q14); roles bound at play time, stage nodes by their Blender names, UI elements by id in a bound host (Q15; not global names, not roles for actors only); figures on mark nodes, their clips as NLA strips on a top layer, parameter and trigger cues, their clock the sequence's while bound (Q16; not strips only, not cues only); state tracks applied in the frame's animation timing update in track order, moments in time order, within 10⁻⁶ s in record order, after the figures' clip events (Q17; not before the clip events, not UI cues as a task); event cues delivered at a skip, marked as skipped (Q18; not undelivered, not per cue); the reduced variant a cut list of spans, equal ends holding a moment, moments cut out treated as at a skip (Q19; not a second set of tracks, not a duration only); any number play at once, `blocking` a flag for the game, unskippable meaning `Skip()` returns false while `Finish()` still ends it (Q20; not one blocking sequence at a time, not inert); the end state stays until the game changes it (Q21; not restored); timeline markers exported into the stage clip's extras, cues may sit at a marker (Q22; not times only); models stay opaque, things appear by visibility, scale, particles and glow, fades as UI overlays (Q23; not per-model opacity); Ji'ruan's reveal a palette cue from all-ink to his own (Q24; not a renderer tint, not left out).
  - Asked during step 4 (2026-11-04, `Docs/Scene.md` S4-1–S4-9, every answer the recommended option): the layout as typed track records in a union (`scene.track`, eleven kinds, each with its own cue record), `scene.sequence`, `scene.role`, `scene.span`, `scene.strip`, node references as a node role or `<stage>/<Blender name>`, `Validate()` plus the check against the stages (S4-1; not one generic cue record); markers live in the stage (the Blender scene's custom property `events`, written by the exporter's scene mode as the stage clip's extras), a cue names `<stage>/<marker>` with its time an offset, resolved at build, load and play, no marker list in the record (S4-2; not the record's own copy, not both); a palette cue is a bound palette role, a `fill` colour on every slot or the target's own (S4-3; not palettes in the record); a transform track and a clip on one node: track order decides channel by channel (S4-4; not an offset, not refused); a seek is a jump that fires nothing, seeking back re-arms (S4-5; not cues delivered as skipped); `Play` checks everything first and throws naming the problem, changing nothing (S4-6; not lenient, not optional roles); a stage's clips outside a sequence run on the scene's battle pace, `SceneView.Animate(instance, stack)` (S4-7; not real time, not left to the game); state cues apply when the cue in effect changes, curves and clips every frame, triggers not yet set are set at a skip, figures' clip events don't fire across a jump (S4-8; not every frame); moments after the reduced variant's last span arrive marked skipped, the literal reading (S4-9; not unmarked).
  - Step 5, camera, light and particle tracks: particle effects as records of their own in `models.pak` at `models/effects/<name>` (Q25; not `world.pak`, not inline); particles evaluated at the end time at a skip, running emitters playing on until their particles die (Q26; not removed, not left where they were).
  - Asked during step 5 (2026-11-04, `Docs/Scene.md` S5-Q1, S5-1–S5-5): **not the recommendation (S5-Q1):** the scene's free emitters (the game's, and a sequence's after its end) and the water's waves both run at the scene's `Rate`, the battle pace, one clock for everything the scene animates (the recommendation was the water in real time, as the old game's ambient loops weren't paced; not both in real time); the rest as recommended: the effect records `particle.effect`, `particle.range` and the unions `particle.shape` and `particle.spawn`, float32, M6's fields and defaults, refused when loaded and when an emitter starts, naming the rule (S5-1; not ranges as a vector2, not double); a sequence's effects bound as its stages are, `SequenceBindings.Effect(path, effect)`, `Play` refusing one missing, unnamed, twice or broken (S5-2; not a data source in the bindings, not one on the scene); emitters on nodes by Blender's birth rule (each particle born where the emitter is at its birth, its spawn in the emitter's space, then in world space), the node's world recorded per frame and interpolated between frames, a stretch jumped over from the world after the jump, an emitter not on a node keeping M6's world spawn, `node.Attach(new SceneEmitter(effect) { … })` for the game's, taken off once its last particle has died (S5-3; not the spawn in world space, not births at the frame's world); a cue or emitter without a palette coloured by the nearest figure or model at or above its node, its palette then its materials then M6's grey (S5-4; not grey, not refused); the field-of-view, strength and angle curves set the camera or sun cut to from the first cut on, every frame, one cut away from given its own back, an orthographic camera left alone, the end values kept (S5-5; not the last value kept after a cut away, not the view's camera whatever it is).
  - Step 6, audio and UI tracks: the audio anchor is the quantum in which the sequence's first call is applied, cues sent ahead with their times (Q27; not latency-corrected, not re-anchored each frame); a music cue at a skip applied with music.js's usual fades (Q28; not at full level at once, not dropped); the player pauses and resumes the CSS animations it started, also when the document is hidden, sequences with UI tracks play at rate 1 only, no CSS seeking (Q29; not a playback rate and seeking for CSS animations, not the UI on the document's clock).
  - Asked during step 6 (2026-11-04, `Docs/Scene.md` S6-A–S6-F, every answer the recommended option): the audio track plays on `SequenceBindings.Audio(audio)`, none (or null) playing nothing, with one `Play` checking that its effects are registered and its themes exist (S6-A; not `Play` throwing without one, not a `SceneView.Audio`); the public clock and calls at a time: `AudioSystem.Time` (the start of the next quantum the audio thread renders, standing still while paused), `Effects.PlayAt(time, id, volume, pan, pitch)`, `Music.PlayAt(time, theme)`, `Music.StopAt(time)`, each giving a handle with `Cancel()`, `State` and `Time`, a past time at once, Q27's anchoring inside the sequence's playback as one batch per quantum (S6-B; not public anchors, not `AudioTime` overloads); a scheduled effect's voice made in the quantum its time falls in, the limits and draws then (S6-C; not when the call is applied); a sequence pauses everything inside its UI tracks' hosts (hosts, descendants, pseudo-elements, running and newly started) on its own clock, transitions on the document's, nested hosts of two playing sequences refused (S6-D; not only the animations started while it plays, not transitions too); `SequencePlayer.AdvanceFrame` sets `Time` and `TimelineTime` before the playbacks apply (S6-E; not the clock from τ); step 4's test bench binds "card" and its rate test drops the UI track (S6-F; not the audio track only). The step's reading of `Docs/Scene.md` was accepted with them (UI state per element and thing set, ids found at `Play`, the cue sending, resending and cancelling rules, the skip's and the reduced variant's audio, a music switch at a time, the effect cue's defaults).
  - Step 7, the proof: its files as test data only, nothing in the packs (Q30; not the first game content, not the `.blend` too); **not the recommendation (Q31):** every element of the old scene remade simply, shown to the user as Blender renders for approval before its tests are written (the recommendation had no approval; not a minimal stage); Blender renders at sampled times for the 3D, Chromium captures of the old title card (its CSS animations seeked) for the UI (Q32; not engine goldens, not without Chromium); a sandbox mode that plays the proof (Q33; not none).
  - Asked at the approval round (2026-11-04, 22:50, after the user saw phase 1's renders: the stage too simple, the figures not moving; `Docs/Scene.md`, "Step details", S7-1–S7-4): **Q31 revised (S7-1):** the stage gets real detail while still a proof (trunks with roots, branches and foliage silhouettes; ground relief and undergrowth; the rift as layered shells with its halo as geometry; mist and embers as particles; cracks with their glow; a night sky with depth; all in the game's cel, ink and hatch style, composed like the old SVG), iterated with the user through renders until approved (not "remade simply"; not final-quality content: it stays a proof); the figures act (S7-2): cutscene clips authored in Blender on the stand-in rig (the king's rise from the light, a spread and a settle into a breathing idle; the imps' flight out of the rift, flapping, hover and landing; breathing idles), played by the sequence as NLA strips, retargetable to the real rigs by bone names (M7); content stays test data (S7-3, Q30 unchanged); no phase cutscene now, Ji'ruan's is the one proof, and the 11 other intros and the 7 phase cinematics follow at port time to the same bar (S7-4; the bar in `Docs/Scene.md`, "How it works", step 7).
  - Asked at the second approval round (2026-11-05, after the user saw phase 1b's renders; `Docs/Scene.md`, "Step details", S7-5): the stage and the acting **approved** ("The scene is perfect. I can't fully judge it because of the placeholder model, but it's very good. Note down somewhere that I want the boss model to be as detailed and high-quality as the scene."); **S7-5:** a separate clip library per cutscene (Ji'ruan's `jiruan-acting.glb`, the rig's armature alone with the cutscene's clips), bound to the figures by bone names through the bindings' clip source (not the clips added to the figure's model); accepted with it: the stage's object names beyond the kept layout are its own, and the halo is geometry with no UI halo layer; the user's requirement for the port: the boss and enemy models as detailed and high-quality as the cutscene scenes ("Open questions for later milestones", "At port time").
  - Asked after phase 2 was built (2026-11-05; `Docs/Scene.md`, "Step details", S7-6–S7-8), all three as recommended: the proof's sound, S7-6: the theme `great-imp-jiruan` as a music cue at 0 and effect cues at the markers `rift-opens`, `flash` and `title-card`, the three new patches asked of the user one by one before they are made (not the music alone, not no sound); the canvas's box antialiasing, S7-7: fixed by its own worker (a box's distance in pixels by its edge normal's own derivative), the card's three held times compared again after it (not left held); the Blender harness, S7-8: it follows the engine's halo rule per glowing model (M6's decision), the M6 glow scenes unchanged, then the stage's ink lines measured and brought to the user as a question, the six Blender comparisons held until then (not the engine's rule changed, not left held). Phase 2's stage changes and its small additions outside its list accepted by the M10 manager.
  - Asked with the sound's options and the ink study (2026-11-05; `Docs/Scene.md`, "Step details", S7-9–S7-12): **not the recommendation (S7-9):** the rift's sound the "glassy crack and sub drop" (a high-passed noise burst, a sine falling 116 → 58 Hz, a quiet triangle at F5; the recommendation was the "void tear"; not the "pressure hum"); **not the recommendation (S7-10):** the flash's sound the "thunderclap" (noise low-passed 1,200 → 200 Hz, a 58 Hz sine, a short square at A3; the recommendation was the air rush into a chord and a bell; not the reversed swell); as recommended: the title card's sound the "deep toll" (S7-11; a triangle at B♭2, sines at 233 and 291 Hz, a short noise strike; not the brass stab, not the soft shimmer), levels and lengths tuned by ear in the sandbox; the stage compared with Blender under a separate, documented limit for detailed-stage scenes set from the ink study's measurement and naming its two causes, M6's 2 % limit on missed lines kept and M6's own numbers unchanged, about 12 % for extra lines (S7-12; not the far trees without ink, not the far geometry simplified).
  - Asked with the limits set (2026-11-05; `Docs/Scene.md`, "Step details", S7-13): the detailed stages' limits (`ReferenceLimits.DetailedStage`) approved exactly as set from the measurement, each the worst measured plus about a twentieth: extra lines 12.5 %, unlike ink 8.5 %, total ink 10.5 %, the mean coverage difference 0.175, stray edge pixels one in 800; M6's for the rest (`Docs/Renderer-3D.md`, "Detailed stages").
  - Decided after the canvas fix (2026-11-05; `Docs/Scene.md`, "Step details", S7-14): the card at 1.4 s is held until the canvas blurs a shadow as Chromium does under a non-uniform scale (found 2026-11-05: the progress bar's `box-shadow` under `scaleX(0.2)`, blurred across the bar with σ ≈ 2.7 px = 6 × √0.2 in Chromium and σ 6 in the engine; numbers in `Docs/Scene.md`, step 7, "The card at 1.4 s"); the rule is ported now by a worker of its own in the canvas code, which un-holds `JiruanCardTests.TheCardPaintsAsTheOldGameDrewItAtTheTime` at 1.4 s on main; step 7 merges with it held, and M10 is ticked once it matches.

**Decisions for M11 (the main questions and four of the detail questions answered 2026-11-05, the rest of the detail
round on 2026-11-06; M11 started on 2026-11-06):** the four main questions (M11-1–M11-4) and four of the detail
questions (M11-5–M11-8) were asked late in the evening of 2026-11-05 with the question tool, ahead of time; the rest of
the detail round (M11-9–M11-21) on 2026-11-06 with the question tool, after the manager's reading of the code. Every
answer was the recommended option except the audience (M11-4), undo and redo (M11-7) and the name (M11-19); M11-21 is
in the user's words. The design doc is `Docs/Editor.md`.
- **The user's go (2026-11-06):** "Once that worker finishes you can start with M11", given after the full run on
  `a32c5cb` ("Current task", "The full run after the merges"); M11 started on 2026-11-06.
- **The user's rule for M11 (2026-11-06, verbatim):** "For M11, only concern me with questions that are meant for the
  game itself. The editor is at your full disgression, but do inform me of big decisions". The manager's reading of it
  (the M11 manager, 2026-11-06): design choices about the editor itself (its looks, layout, behaviour, its own file
  formats, its tests) are decided by the manager of the session and recorded with their reason; workers still stop and
  report such a choice to the manager instead of assuming; choices that change the game (what the game shows, does or
  loads, data formats the game reads, the shipped game folder, anything a player meets outside the editor) still go to
  the user with the question tool; big editor decisions are told to the user. Everywhere else the rule to ask about
  every design choice stands ("Ask the user about design choices" above). `Docs/Editor.md` keeps the editor's own
  choices (P1–P38) apart from the questions that touch the game (G1–G6).
- Form (M11-1): a separate editor app: its own program in `Tools/`, built on the engine's UI, opening the pack files directly; the game stays free of editor code. (Not an in-game dev mode; not a separate app that the game can also open with a dev key. The old game's Dev Mode is a switch inside the game that unlocks things like editing the purse, not a data editor.)
- What it edits at the end of M11 (M11-2): every record kind through one generic form: a list of a pack's entries plus a property grid generated from the record definitions, with undo and redo. Every record kind that exists is editable (today: music and sound effects, particle effects, cutscene sequences, animation state machines, models, UI files), and the port's items, enemies, spells and shops become editable when the port adds their records, with no new editor code. Special views (a cutscene timeline, a map view, hand-built sound or particle editors) come later, when wanted. (Not the generic form plus a cutscene timeline in M11; not the generic form plus sound and particle editors in M11.)
- Preview (M11-3): a live preview pane: select an entry and see or hear it (a sound effect or a theme, a particle effect, a model, a cutscene), updating as a value changes; it reuses the engine's scene view, sound system and sequence player. Its tests play sound only at volume 0, as everything that plays sound from a script or a session does. (Not play/show on a button only; not no preview in M11.)
- **Audience (M11-4), not the recommendation:** the editor is shipped with the game for modding: part of the shipped folder (M12 packages it), able to create a mod instead of changing the game's packs, and with player-ready looks and error handling. This adds work to M11 (mods, the looks, the error handling) and to M12 (the editor in the shipped folder). (The recommendation was a dev tool that isn't shipped; not a dev tool that can save as a mod.)
- Where the editor saves (M11-5): mods for players, the game's packs only from the repo. The shipped editor shows the game's data read-only and saves every change into a mod pack the player names (a mod is a `.pak` in the player's mods folder that adds or replaces entries and can't delete one, M9's Q8/Q30). Only when the editor is started from the repo (the dev setup) can it also save into the game's own packs in `engine/Assets/Packs`. A player can't break the installed game. (Not always asking "game packs or a mod"; not mods only for the user too, with a build step folding a work pack into the game's packs.)
- The look (M11-6): its own plain tool style: a compact dark tool layout (lists left, the form in the middle, the preview right) in the game's font, with its own small stylesheet; it doesn't depend on the game's screens. (Not the game's style; not the plain style with a light and a dark theme.)
- **Undo and redo (M11-7), not the recommendation:** per entry: each entry keeps its own history, so undo only touches the entry being looked at; adding or removing entries is not undoable, the editor asks first instead. (The recommendation was one history per open pack for the whole session, across saves; not a history kept across restarts.)
- Importing (M11-8): in the editor: an Import button and drag-and-drop that run the same importers the packer has, so a modder can add a model or a UI file without a command line; the packer stays for builds and scripts. (Not the packer only in M11; not import with re-import when the source file changes.)
- Picking files (M11-9): the editor's own file browser, built with the engine's UI (folders, files, a path field, recent places), plus files dropped from the desktop onto the window, which the window learns (the engine has no OS file drop yet). The same rule as the game's "no OS dialogs"; the game can reuse the browser later for Load Character. (Not the system's file dialog; not a path field and drop only.)
- The form's rows (M11-10): a row's name is made from the field's code name ("Max voices" from `MaxVoices`); fields can also declare a short help text, a unit and allowed limits in the record's definition, shown as a tooltip, a suffix and slider ends; added to the existing kinds bit by bit, where players need them. (Not names only; not a separate description file per kind.)
- References (M11-11): fields that name another entry by its path are marked in the record's definition with the kind they point at; the form offers a list of matching entries instead of free text and flags a path that doesn't exist; renaming or removing an entry lists who refers to it and offers to update them. (Not a picker and a warning only; not plain text.)
- Invalid values (M11-12): the engine's own check runs as you edit; the problem is shown at the field and in the entry list, the preview keeps the last valid state, and saving refuses and names the invalid entries, so a mod made by the editor always loads in the game. (Not saving allowed with a warning; not refusing the edit at once.)
- What gets a live preview in M11 (M11-13): sound effects and music themes (play, stop, volume), particle effects (looping), models (their clips, a camera you can turn), cutscenes (play, pause, a time slider). State machines, UI files and terrain show their form without a preview until later. (Not also UI files and state machines; not every kind.)
- Imported entries (M11-14; models, terrain, stylesheets): the form shows them; single values (names, colours) are editable, bulk data shows as a one-line summary ("2,431 vertices") and changes only by importing the file again; import replaces the bulk data and asks before overwriting edits made in the form. (Not view only; not everything editable.)
- Mod info (M11-15): a mod made by the editor carries an info entry inside its pack: name, author, version, description, edited in the editor; the game ignores it for now (a mod list in the game can use it later); mods without it still load. (Not "the file name is the mod"; not also a mod list in the game now.)
- A pack it can't fully read (M11-16; damaged, made for a newer version, unknown kinds): open what is readable, read-only, with each unreadable entry listed with its reason; the pack can't be saved over; Save As to a new file keeps only what the user chooses. (Not refusing the whole pack; not opening for editing and dropping unreadable entries on save.)
- Saving (M11-17): on command (Ctrl+S or a button); changed entries are marked in the list, the title shows unsaved work, closing asks first; a save writes the whole pack safely (a new file swapped in), as the packer does. (Not saving on every change; not also a recovery copy.)
- JSON (M11-18): a read-only JSON view of the entry beside the form, with copy and export to a file; a JSON file comes back in through Import. (Not no JSON; not an editable JSON view.)
- **The name (M11-19), not the recommendation:** "Statventure Editor", named after the engine; in the repo `Tools/Editor`. Where it sits in the shipped folder and its executable's file name are asked with M12's packaging questions ("Open questions for later milestones"). (The recommendation was "Stat Fick Editor"; not a working name until M12.)
- How the editor's screens are tested (M11-20): a few editor screens (list, form, file browser, dialogs) are rendered in Chromium from the same markup and compared, at both scales; everything the editor does (editing, undo, saving, import, references) is tested through its data and UI events; the preview pane's content is left out of the picture comparison. (Not behaviour tests only; not every screen against Chromium.)
- Language (M11-21): the editor's texts are English, like the game (the user: "English is fine").
- The "still to ask" list of 2026-11-05 is answered by these: what a mod holds and how it is named, opened and listed (M11-15, M11-9, M11-5), what the preview shows (M11-13), references to a renamed or removed entry (M11-11), what import takes (M11-14, M11-18), damaged or foreign packs (M11-16, M11-12), the language (M11-21); whether undo reaches a rename is now an editor choice under the user's rule (`Docs/Editor.md`, P14), and the M12 side (the editor's place in the shipped folder and its executable's name, M11-19) moved to M12's open questions.
- **The editor's design, P1–P38 (decided by the manager, 2026-11-06, under the user's rule for M11):** every choice as
  recommended, each with its options and reason in `Docs/Editor.md`, "Decided by the manager (P1–P38)" (among them: one
  pack open at a time over the game's packs only, P6; drafts as typed trees of field values, P10; a reference that
  doesn't resolve refuses saving, P18, with its known limit: a mod that refers to another mod's entries can't be saved by
  the editor in M11, which opening over the installed mods would lift later; the old game's dark-mode colours, P4).
- **The mod's info entry (G1, decided by the manager as following from M11-15, 2026-11-06):** the user chose an info
  entry inside the mod's pack that a mod list in the game can use later, so it is a `mod/info` entry of a record kind
  the engine knows (`mod.info`: name, author, version, description, as text); the game never reads it for now. (Not a
  kind only the editor knows; not the pack's header, a pack format change.) Not a user answer.
- **Declared limits (G4, the user's answer, 2026-11-06, the question tool): the game enforces them too.** One truth for
  the editor and the game: a mod made by hand with a value outside a limit is refused by the game with a message naming
  the entry, as the editor refuses it; in M11 only limits that the game's checks already enforce today are declared, so
  nothing that loads today stops loading. (Not the editor only; not slider ends only.) The recommended option.
- **Checks that today run only when something plays (G5, the user's answer, 2026-11-06): they also run when the data
  loads, with the cost measured first.** A broken theme or cutscene is reported when the game starts or reloads its
  data, naming the entry; the step measures the added loading time first, and if it is noticeable the manager goes back
  to the user before it goes in (`Docs/Editor.md`, steps 5 and 6: measure, report the numbers, stop for the manager's
  word). (Not the editor only, with the game as today.) The recommended option.
  **The music's check wired (the user's decision, 2026-11-07, the question tool):** after step 5 measured it and
  stopped, the user chose to wire the theme check into `MusicLibrary.Load`, with the numbers shown (a cold start's
  loading 48.9 → 69.6 ms on the game's thread, the compile of all 55 themes moving there from the warm-up thread, 3.5
  ms more work in all; warm about 3 ms more; a Reload about 5 ms more) and accepting both consequences: a layer that
  never sounds naming an instrument that isn't there is refused too, and the tests' sample libraries whose theme
  doesn't compile are refused (the tests given a playable theme). Progress, "M11 step 5"; `Docs/Editor.md`, step 5.
- **Cutscenes' checks in loading (the user, 2026-11-07, the question tool, M11 step 6's measurement shown: the proof's
  `Sequence.Load` cold 137 → 159 → 192 ms, +12 ms once the music is loaded, warm +0.2 ms):** (1) the declared limits
  and the sequence's effects-and-sounds check against the data go into loading (`Sequence.Load`); (2) the loaders that
  built the proof's data without `audio.pak` get the sound pack, as the game mounts it: the sandbox's cutscene mode
  and `JiruanIntroTests` (and any test loading `Data/Cutscenes`), so the proof still loads and the check holds
  everywhere. (Not checking a theme only when the data holds music; not the editor only.) `Docs/Editor.md`, "How it
  works", step 6.
- **The editor's own settings (G6, decided by the manager, 2026-11-06):** an `editor/` folder in the player's per-user
  game folder, beside `settings.json`, `saves/` and `mods/`; the game ignores it. Tests and tools redirect it like the
  other per-user folders (`Tests/Statventure.Tests/Infrastructure/PerUserFolders.cs`) and never write the player's real
  one. (Not a folder of the editor's own; not nothing remembered.)
- **G2 and G3, not asked now** (no M11 step waits for them): kept as open questions for the user under "Open questions
  for later milestones", "At port time". The game treats a mod with parts it can't read as today (G2); the editor and
  the packer take record kinds from any assembly they are given, so every option of G3 stays open. (G3 was closed by
  M12-9 on 2026-11-08: "Decisions for M12".)

**Decisions for M12 (answered 2026-11-08, asked before the milestone's design):** the twelve questions M12-1–M12-12
were asked on 2026-11-08 with the question tool by the manager, after reading the plan and the code, on the user's go.
Every answer was the recommended option except the shipped folders (M12-1), icons (M12-5) and versioning (M12-6); M12-7
is an in-game update check later with the first option's way meanwhile. The design doc is `Docs/Packaging.md`; the
details these answers left open, its Q1–Q28, were answered the same day (the detail round below), and so were Q29 and
Q30, which Q11's answer raised.
- **The user's go (2026-11-08):** "Then start with M12"; M12 started on 2026-11-08.
- **The rule to ask stands in full again (2026-11-08):** every design choice of M12 is asked, the editor's packaging
  included; the M11 discretion rule ("Decisions for M11", the user's rule for M11) was for M11's editor only.
- **The shipped folders (M12-1), not the recommendation: two separate downloads,** the game and the editor packaged
  apart; a modder downloads both, and the editor must be told where the game is. (The recommendation was one flat
  folder with the editor beside the game; not the editor in an `editor/` subfolder.)
- Executable names (M12-2): the game `stat-fick` on Linux and `Stat Fick.exe` on Windows (the old game's names); the
  editor `statventure-editor` and `Statventure Editor.exe`. (Not the same lower-case names on both; not display names on
  both.)
- The runtime (M12-3): self-contained .NET per platform, no trimming (the record system uses reflection). (Not
  framework-dependent; not trimmed.)
- The package form (M12-4): an archive per platform, `.tar.gz` for Linux and `.zip` for Windows; no installer, no
  AppImage (either can come later as its own step). (Not an AppImage and a portable .exe like the old game; not archives
  plus a Windows installer.)
- **Icons (M12-5), not the recommendation: none in M12;** new icons for both programs come with the port's art pass
  ("At port time"); the executables show the system's generic icon meanwhile. (The recommendation was the old game's
  icon for both for now; not a new editor icon now.)
- **Versioning (M12-6), not the recommendation: date-based versions** (in the style of 2026.11.8). The exact format
  (same-day builds, how it shows in the editor's title and the log, the git commit) is still to ask (`Docs/Packaging.md`,
  Q1–Q3). (The recommendation was 0.x.y semantic versions until the port is done; not continuing from the old game's
  1.0.0.)
- Updates (M12-7): an in-game update check, later, a port-time item (once the game is public somewhere, a check against
  that place; "At port time"); meanwhile M12 does what the first option said: no update check, and a release script
  builds both platforms' archives and uploads them as a draft GitHub Release on the repo with the version's tag,
  which the user publishes. (Not "no check, packages only built locally".)
- Logs (M12-8): `logs/` in the player's per-user folder (`~/.local/share/stat-fick/logs`, `%APPDATA%\Stat Fick\logs`),
  one file per run, `logs/<program>-<date-time>.log`, the last 10 kept; on a crash the exception and the log's end also
  go to `logs/crash-<date-time>.txt`; the editor logs the same way. (Not beside the executable; not only on a crash.)
- The data library (M12-9; closes G3, "At port time"): a shared data library used by the game and the editor: the port
  puts its record kinds in a library, `Statventure.Game.Data`, that the game links and the editor loads from the game's
  folder; one file in each download. (Not the editor loading the game's program; not the kinds in the engine.)
- On a crash (M12-10): a plain window drawn by the engine (no OS dialog, per the game's rule) naming what went wrong and
  the crash file's path, shown for copying; then the program ends. (Not exiting quietly with the crash file only; not
  trying to go on.)
- No portable mode (M12-11): the player's folder is always the per-user one. (Not a marker file switching to a `data/`
  folder beside the program; not deciding at port time.)
- The first packages (M12-12): the sandbox as the game's stand-in, plus the editor: the whole pipeline (publish,
  archives, versions, logs, crash handling, releases) is built and proven now with the sandbox where the game will be;
  the port later replaces the stand-in. (Not the editor only; not building the pipeline without publishing.)
- **M12-9 clarified (the user, 2026-11-08, with the detail round):** the editor's download carries no copy of the data
  library; the editor loads the game's (the "one file" is the game's download's).
- **The detail round (Q1–Q28 of `Docs/Packaging.md`, answered 2026-11-08 with the question tool, after the design
  doc):** every answer the recommended option except Q1, Q11 and Q12; in full, with each option, in
  `Docs/Packaging.md`, "Decided (Q1–Q28)".
  - **Q1, the version's form, not the recommendation: always four numbers,** `2026.11.8.1`, a second release the same
    day `2026.11.8.2`; a build from the repo that isn't a release says `dev` (its commit in the log). (The
    recommendation was `2026.11.8` with `.2` only for a same-day second; not `2026.11.08` as text.) Q2: the date is the
    released commit's UTC date, the fourth number counting that date's releases (not the day the script runs). Q3: the
    version in the editor's title; the version and commit in the first lines of every log and crash file; the game's
    title stays its name (not both titles; not logs only; not the commit in the title).
  - The downloads: Q4 `stat-fick-2026.11.8.1-linux.tar.gz`, `-windows.zip`, `statventure-editor-…` likewise, each
    holding a folder named with the version, so a new version unpacks beside the old (not `Stat Fick/` unpacked over
    the old; not no folder). Q5 single-file executables with the native libraries beside them, the data library a
    file of its own (not the usual folder of about 200 files; not the natives inside). Q6 no console window on
    Windows for either (not console programs; not the editor with one). Q7 symbols embedded, stacks with file and
    line (not `.pdb` files; not none). Q8 .NET's invariant globalization for the programs and the tests (not the
    system's ICU; not ICU shipped). Q9 the Visual C++ runtime's three DLLs beside the Windows programs, local
    deployment, kept in the build cache (not required of the player; not Microsoft's installer in the zip). Q10
    `NOTICE.txt` and a `licenses/` folder (not one joined file).
  - **Q11, BRUTAL's logo and credits, not the recommendation: a BRUTAL logo splash and an About/credits view in both
    programs now** (the sandbox stand-in and the editor; the ported game gets them again in its own screens, "At port
    time"). (The recommendation was `NOTICE.txt` now and the logo and credits at port time, the packages not shared
    meanwhile; not asking Ahwoo for written permission.) Its details are Q29 and Q30 below.
  - **Q12, a readme, not the recommendation: none in the downloads;** the release's text on GitHub carries what it
    would have said. (The recommendation was a short `README.txt` in each; not nothing at all.) Q13: the stand-in keeps
    its title "Statventure Sandbox" and the release's text says it stands in for the game (not a line on its page;
    not nothing). Q14: unsigned for now (not a certificate now). Q15: the Windows archives built on Linux, so their
    `.exe` files carry no version resources for now (NETSDK1074; not on the Windows PC; not GitHub's runners).
  - The editor: Q16 a "Where is Stat Fick?" screen with its file browser on its first start (and when the remembered
    folder no longer holds the game), remembered in `editor/`; `--game` and `--repo` stay (not the usual places
    first; not the command line only). Q17 Lato regular and bold embedded (not an `editor.pak`; not only for the first
    screen), with Q23 one engine resource every single-file program carries. Q18 a game of another version refused,
    naming both (not a warning; not no check). Q19 the data library's loading now, through a stand-in
    `Statventure.Game.Data` library with a test kind in `Samples/`, carried by the packaged sandbox (not at port
    time). Q20 `--capture <png> --frames N` for the editor (not an environment variable; not no option).
  - Logs and crashes: Q21 `stat-fick-2026-11-08_14-03-22.log` in local time, the last 10 runs per program and the last
    10 crash files (not 10 in all; not crash files kept for ever). Q22 the crash window: a heading, one line naming the
    error, the crash file's path with Copy, "Open logs folder" (the system's file manager, not a dialog) and Close
    (not without the folder button; not with the stack). Q23 the editor's dark look for both, Lato embedded in the
    engine (not the game's parchment; not `ui.pak`'s Lato). Q24 with no window possible, the crash file and a
    terminal message (not a Windows message box). Q25 a crash .NET can't catch: the log only (not a crash file at the
    next start; not the crash window then).
  - Releases and checks: Q26 tag `v2026.11.8.1`, title "Stat Fick 2026.11.8.1", a fixed text the user can edit in the
    draft (not `stat-fick-2026.11.8.1`; not the commits listed). Q27 the release script refuses unless the tree is
    clean and its commit is on GitHub's `main`, and runs no tests (not the full suite; not no checks). Q28 the package
    checks in `Tools/Scripts/check-packages.sh`, run by the packaging steps and before a release, not in `test.sh`
    (not all in `test.sh`; not the Linux packages in it).
- **Q29 and Q30, raised by Q11's answer (the user, 2026-11-08, the question tool; both the recommended option;
  `Docs/Packaging.md`, "Decided (Q29–Q30)"):** Q29, the splash: the white logo (`LOGO_BRUTAL_WHT.png`) centred on the
  dark ground (Q23's look) at its own size, for 2 seconds at every start of both programs, skippable by a key or a
  click after the first second (not never skippable; not the black logo on the game's parchment). Q30, the credits:
  one engine credits view for both programs, opened by an "About" button in the editor's top bar (its 19 screens
  captured again) and one on the sandbox's page; it lists the program's name and version, "Built with BRUTAL" with
  BRUTAL's copyright line and `NOTICE.txt` verbatim, every component with its licence and copyright line (FreeType's
  credit line, OpenAL Soft under the LGPL with where its source is, the OFL fonts, the rest) and a pointer to
  `licenses/` (not F1 instead of buttons; not the sandbox's credits as a section of its page).
- **The logo's file (the user, 2026-11-08, the question tool, asked by M12 step 4 when its check found the files
  differ; `Docs/Packaging.md`, "Decided (the logo's file)"):** ahwoo.com/brutal-branding (a 301 to
  github.com/ahwootech/brutal-branding) has offered 4096 × 896 logos since 2026-10-21 (commit `5d38373a24`), while
  BRUTAL's source and README keep the page's first 712 × 168 version (`69ef8a855e`). **(a), the recommendation:** the
  page's current white logo embedded byte for byte, drawn at the size Q29 was decided with (the earlier file's
  artwork, 696 × 152 CSS px) and scaled down further only to fit the window, Chromium's mipmapped downscaling of images
  ported into the engine first (step 4's prerequisite). (Not the 712 × 168 file at its own size, soft at 1.65; not the
  4096 file at its own size, filling the window; not asking Ahwoo.)
- **Two points from step 3 (the user, 2026-11-08, the question tool; `Docs/Packaging.md`, "How it works", step 3):**
  the Visual C++ runtime's three DLLs **ship** in the Windows archives (Q9): the redistributable's own licence doesn't
  allow shipping it with a program, Visual Studio's does for its licensed users, and the user states they are (or will
  be) a licensed Visual Studio user and ships them under Visual Studio's Distributable Code terms (recorded in
  `Tools/Packaging/vc-runtime.txt`); and **the repo's address stays out of the shipped programs**: the SDK's Source
  Link wrote the private repo's address into the embedded symbols, now left out (`-p:EnableSourceLink=false`) with a
  check rule (the recommended option; not keeping the SDK's default).

**Decisions for the window's visibility (2026-11-03, the small task "send `visibilitychange` and `pagehide`"; asked after
probing Chromium 152 under Xvfb with and without a window manager; every answer the recommended option):**
- While the window is minimized, the document runs as Chromium 152 runs a hidden page: timers and tasks keep running, but
  timers wake at most once a second (Blink's aligned wake-ups, and its longer limit after five minutes hidden, as
  captured), with no frames, painting or frame callbacks. A battle's timers keep coming slowly, as in the old game. The
  sound still pauses (M8's decision). (Not everything paused while minimized.)
- When the window closes, the document gets Chromium's unload sequence without `beforeunload`: `pagehide` (persisted
  false), `visibilitychange` to hidden (with `webkitvisibilitychange`), `unload`, with Chromium's event properties; nothing
  in the document can keep the window open. (Not also a cancellable `beforeunload`, not `pagehide` only.)
- Wayland: GLFW 3.5.1 (BRUTAL's) can't tell that a window is minimized on Wayland (its `_glfwWindowIconifiedWayland`
  always answers no), so the engine takes GLFW's report as it is: on Wayland a minimized window stays visible to the
  document (and the sound doesn't pause), a known difference to check on the PC. X11 and Windows report it. (Not forcing
  XWayland, not a patched GLFW now.)
- Asked the same day after reading Blink's scheduler (`page_scheduler_impl.cc`, `frame_scheduler_impl.cc`,
  `wake_up_budget_pool.cc`, `cpu_time_budget_pool.cc`, `dom_timer.cc`, `audio_stream_monitor.cc`):
  - Audible pages: ported, by the output's level. Blink doesn't throttle a hidden page that is audible or was in the last
    30 s; the engine's `AudioSystem` measures its output as Chromium's audio service does (a power monitor, audible
    above about −72 dBFS, polled 15 times a second), and the document counts as audible while it is and for 30 s after.
    Minimizing with music on gives full-speed timers for 30 s, then throttling, as in the old game. (Not "a theme or
    effect is playing" as the proxy, not always silent.)
  - The CPU-time budget: ported, charging the engine's own measured task times (tests inject the costs): 10 s after the
    page is hidden, throttled timer tasks spend a budget (1 s at the start, refilling at 1% of the time, at most 3 s)
    and wait while it is below zero, as Blink's background CPU-time budget pool. (Not left out.)

**Decision on the speed tests (2026-11-03):** the tests that measure wall-clock speed against a bound
(`AnimatedViewTests.Speed.TheCostOfAFigureIsMeasured`, since M10 step 1 `SceneViewTests.Speed.TheCostOfAFigureIsMeasured`; `CanvasScaleTests.Speed.TwentyThousandPrimitivesRecordAndRenderQuickly`)
run alone, in the "Speed" collection (`Infrastructure/GpuFixture.cs`: never in parallel with other tests, its own GPU
device); their bounds stay. Asked because both failed now and then in the cloud's full run, also on the commit before that
day's work (the animation cost 0.89–1.06 ms per figure against 0.5 ms in the parallel run, 0.12–0.26 ms alone): the other
tests, lavapipe's rendering among them, took the 4 cores. (Not looser bounds on a CPU Vulkan, not leaving them flaky.)

**Decision on FreeType's library-level gaps (2026-11-03):** while fixing the flaky map compositing test (FreeType faces
used by two threads at once; Progress, "FreeType thread safety"), two library-level gaps were found, and the user decided
to fix them too, each with a test that fails without the fix: `FontLibrary.Add` made FreeType faces outside any lock
(FreeType wants a library's faces made and destroyed one at a time), and the LCD filter was kept in a process-wide static
though FreeType keeps one per library. (Not leaving them as noted gaps.)

**Decision on the audio output's follow-ups (2026-11-05):** while finding the flaky `OutputTests.TheDefaultDevicePacesTheGraph`
(OpenAL's process-wide current context; Progress, "OpenAL outputs in one process"), two more faults of the output were found,
and the user decided both as recommended, each fixed with a test that fails without the fix: (1) after an underrun the output
goes on with new audio: when the source is first seen stopped, before anything new is written, the buffers it already played
are taken back (they were played again from its queue's head, the last 20 ms over; not left as it was); (2) OpenAL's
default-device events get one registration shared by every live output, turned off when the last one goes (each output had
registered its own callback, so only the last one made followed the default device and the first disposed turned the events
off for all; not left as a noted gap).

**Decision on test runs and the player's folders (2026-11-05):** the test process points its own view of the per-user
folders at a scratch folder of the run, so neither a test that forgets to pass its own folder nor a mutated engine can
write into the player's real ones. Asked because the real game folder on the PC (`~/.local/share/stat-fick/saves/`)
held a test save and its backup, written on 2026-11-03 at 22:15 by M9 step 9's mutation "storage folder: the option
ignored" (`Application` ignoring `ApplicationOptions.GameFolder`) while `mutate.py` ran
`ApplicationStorageTests.WhatTheGameSavedIsWrittenBeforeRunEnds` (Progress, "Test runs kept out of the player's
folders"). What was chosen: a `[ModuleInitializer]` of the test assembly (`Infrastructure/PerUserFolders.cs`) sets
.NET's `XDG_DATA_HOME`, `XDG_CONFIG_HOME` and `HOME` (on Windows also `APPDATA`, `LOCALAPPDATA`, `USERPROFILE`) to
folders inside a per-run scratch folder in the temporary folder, removed when the process ends; fontconfig's children
(`SystemFonts`, when recording) get the real values back; a test checks that this machine's game folder and Documents
folder resolve inside the scratch folder; `mutate.py` compares the real game folder and the Documents folder's top level
before and after each mutation and flags any change loudly. Only .NET's view changes: on Linux the C library's
environment stays as it was (the Vulkan loader, Mesa and GLFW see the real one). Not known yet: whether Windows' known-folder
lookup follows the redirected variables ("Windows check", item 7). (Not making the engine's `GameFolder.ForThisMachine()`
refuse inside the test host, which would put test-only logic in shipped code; not only rewording the one mutation.)

**Decision on box antialiasing under non-uniform transforms (2026-11-05):** the cutscene proof (M10 step 7 phase 2) found that
the canvas antialiased a box's edges by one isotropic scale (`canvas_fragment.glsl`, `boxCoverage`: `sqrt(|det|)` of the local
coordinates' derivatives), so under `scaleX(0.2)` the title card's 2 px progress bar spread over about four rows where Chromium
keeps it crisp; the user decided it is fixed now, against Chromium 152 references (Progress, "Canvas: box antialiasing under
non-uniform transforms"). (Not left as a known difference.) The fix's two questions, answered the same day, both as
recommended: (1) slanted box edges (rotations, skews; Chromium fills such a box as a path, by area with its points snapped to a
quarter pixel down the screen) keep the canvas's one-pixel ramp, recorded as a known difference (M5's "Known differences left"),
the `box-slant` fixture held at the looser rotated-box tolerance (12 levels, 1 %) as a guard and the rule by `BoxTransformTests`
(not porting Skia's path coverage for boxes; not dropping the fixture); (2) of the painter differences found on the way, two are
ported, each its own small step with a Chromium fixture after this fix is merged: a transformed box's paint offset rounded with
its fraction kept only along the axes the transform doesn't scale (Blink's `CanPropagateSubpixelAccumulation`), and
background-image layers antialiased once at a fractional edge (the layer clip and each tile antialias it now); the shadow's
clip-out inset, the bleed avoidance under opaque rounded borders and the square corner's product coverage are recorded as known
differences, with the unchecked blurred shadow under a non-uniform scale (not porting all five; not recording all five).

**Decision on background layers (2026-11-05 and 2026-11-06; decided; ported, on `main` since its merge):**
for the background-image layers' double edge above, the user chose to port **the whole Blink background-layer rule,
seamless tiling included** (not only the single fractional edge), approved the small addition to the canvas's API for
tiles (`Canvas.PushTile`/`PopTile`, the `premultiplied` flag on `DrawImage`; no shader or batching change), and decided
that `background-clip` and `background-origin` **stay unsupported** for now (parsed and ignored; the game uses neither;
M5's known differences). The port: Progress, "Background layers as Blink paints them" (2026-11-06). **Clip-layer bleed
avoidance: recorded as a known difference (the user, 2026-11-06, the recommended option).** Blink's clip-layer bleed
avoidance (`kBackgroundBleedClipLayer`: a rounded box without an opaque border whose background has an image over a
colour, or two layers) paints the whole background into a layer and clips it once by the rounded rect; the painter clips
each draw by the same rounded rect, so a corner's edge pixels show the colour under the image's edge where Chromium
doesn't. No game screen has such a box (none of the 22 screens at 1× and 1.65, nor any paint fixture, paints one); in the
background fixture's `two` box the corner pixels are up to 59 levels off at 1× and 85 at 1.65, and painting the layer
exactly (measured with the tile API) brings that to 37 and 56 and 2 pixels fewer past 12 levels. Not chosen: painting it
exactly with the tile API (the background into a texture of the box's pixels, drawn once through the rounded rect: no
canvas change, one texture per such box and frame, exact for untransformed boxes), and giving the canvas a layer whose
composite alone is clipped (most general; a canvas change). The surviving mutation "the clip-layer bleed avoidance not
clipping (as no bleed avoidance)" rests on this decision (the approximation draws exactly that). M5's known differences
list it.

**Decision on the paint offset of transformed boxes (2026-11-05):** porting the first of those two rules showed it wider than the
box: Blink rounds a transformed box's paint offset (its paint offset translation), keeps the fraction only along the axes it
can propagate along (`CanPropagateSubpixelAccumulation`), measures the transform's origin from the rounded place, and snaps
the box and everything inside it from there, so children, text and the rest move too (at 1× a chip inside a `scale(0.8)` card
at 20.5 px sat 0.9 px off), and the boxes Chromium composites (`will-change: transform`, transform animations) differ besides
by cc rastering their layer by itself. The user chose option (a): the full rule for the transforms Chromium paints with the page
(every snapped position under a transformed box measured from the rounded origin, through the painter's shared snapping: the
box, its children, text, decorations, clips, scrollbars, outlines, controls, SVG roots; the transform's origin from the rounded
place) and the which-fraction-is-kept rules for `will-change` and transform animations; glyph placement stays in device space
as Skia's does; cc's composited-layer raster is not ported, recorded as a known difference (M5's "Known differences left"),
those cards compared by measured geometry rather than pixels (Progress, "Paint offset of transformed boxes"). (Not the box's own
geometry only; not cc's layer raster too.) The user approved the same day the measured edges' tolerance as set: within 0.1 px of
Chromium's.

**Decision on blurred shadows under non-uniform transforms (2026-11-05):** the cutscene proof's title card (S7-14) found the
progress bar's glow (`box-shadow: 0 0 12px`) under `scaleX(0.2)` blurred across the bar with σ 6 where Chromium's is about
2.7 (6 × √0.2); the user decided the rule is ported now (not left as M5's unchecked known difference). Ported (Progress,
"Canvas: blurred shadows under non-uniform transforms"): Blink's shadows respect the transform, so Skia's blur mask filter
takes the sigma to the device with one factor, `SkMatrix::mapRadius`, at most 128, and blurs the shape as placed there,
the same in every direction; the canvas computes that blur in the box's units as a correlated Gaussian. Three more rules
found on the way and measured, asked the same day through the managing session and answered by the user, all as
recommended: (1) Blink gives a box whose transform is a 2D scale an effect node of its own (`NeedsEffectFor2DScaleTransform`,
crbug.com/40084005), drawn as a layer bounded by what the box and its descendants paint in their own units, which cuts a
shadow blurred wider than that on the device: **recorded as a known difference** (M5's "Known differences left"; not ported
in the painter); (2) Blink casts an inset shadow from a frame the blur radius wide around the padding box
(`AreaCastingShadowInHole`), the canvas from everything outside the hole: **ported**, as its own step after this one is
merged, on a fresh branch (the canvas shader and the unit test's inset expectation; every existing reference re-checked: the
user was told at most 4 levels, `css-shadows` nearer Chromium, the game screens 1–3 levels, and anything moving more is
reported first); (3) Skia blurs a rectangle with its edges rounded to whole pixels (`SkBlurMask::BlurRect`, the nine-patch):
**recorded as a known difference**. And `shadow-rotate`'s limit: **the same as `box-slant`'s, 12 levels / 1 %** (slanted box
edges). The fixtures `shadow-scale-x`, `shadow-scale-y` and `shadow-rotate` stay held until that step: it un-holds
`shadow-rotate` at 12 / 1 % and reports `shadow-scale-x` and `shadow-scale-y` after the inset port (if they still exceed the
paint fixtures' 0.2 %, by how much and from which of the two known differences, as a tolerance question for the user). (Not
porting the 2D-scale effect node or Skia's rect rounding; not leaving the inset caster as a difference.) Done (Progress,
"Canvas: inset shadows cast from Blink's frame"): `shadow-rotate` passes at 12 / 1 %, `shadow-scale-x` and `shadow-scale-y`
at 1.65 at the paint fixtures' 12 / 0.2 %; `shadow-scale-y` at 1× keeps 0.214 % (1,059 pixels against 992). The user's
answers on it (2026-11-05), told plainly that every game screen moves slightly away from Chromium: **the inset port is kept
as it is** (the frame in eight rows; not four rows with the unit test's limit raised, not Skia's kernel ported now), and the
blur kernel's shape is **a known difference and a candidate for a later step**: the canvas blurs with a true Gaussian,
Skia's mask blur (`SkMaskBlurFilter`) with three box passes of about 1.88σ, whose support ends near 2.8σ, so the frame
takes away the Gaussian's tail beyond 2σ (up to 2.3 % of the colour) where Chromium's barely has one; the 22 game screens'
blurred inset shadows move by 1 level, `game-sheet` by up to 3 (1×) and 4 (1.65, 2 pixels), each a little further from
Chromium (pixels beyond 12 levels: `game-sheet@1.65` 174,193 → 175,652, `game-settings@1.65` 51,628 → 51,670, the rest by
0–18), all within their tolerances. **`shadow-scale-y` at 1× is held to 12 levels / 0.25 %** (at 1× only; 1.65 keeps the
paint fixtures' 0.2 %) for three causes: the 2D-scale effect node's cut, Skia's rect-blur rounding and the rounded-corner
blur (Skia blurs a round rect's mask, the canvas Wallace's closed form). (Not a wider limit for every shadow fixture.)

**Text first in a paint chunk (2026-11-06; a bug fixed as Chromium behaves, nothing to decide):** M11 step 4 found the
editor's status line (`overflow: hidden`) drawn grayscale where Chromium draws it with LCD text; the manager gave it a
worker of its own on the painter (branch `lcd-first-text`, made on `8c06f86` and rebased on `42fdd90`; Progress, "Text first in a paint chunk"). The
cause: in the draw pass `PaintTarget` set `Canvas.TextLcd` only when it made a chunk, and a display item joins (and
makes) its chunk only when it ends, after its text was drawn, so text that is the first drawing of a chunk took the
previous chunk's verdict. Chromium rasters every item with the verdict of the cc layer its chunk went to (cc's tiles,
`use_lcd_text`), and an item joins the chunk current when it ends (`PaintChunker::IncrementDisplayItemIndex`); the port
gives each text drawing the verdict of that chunk, made or not yet (`PaintChunker::WillCreateNewChunk`). It went both
ways (grayscale where Chromium has LCD after a chunk without text, LCD where it has grayscale after a layer with LCD text)
and reached no game screen, paint fixture, card or compositing reference: of the existing references only the editor's
two screens moved, nearer Chromium. No limit or tolerance changed; no golden but the new fixture's. Found on the way and
left as they are (reported, not this fix's; both open in "Small tasks left from earlier milestones", no go yet): a select's or input button's label sits a device pixel below Chromium's at
1.65 (`UiPainter.SnapBaseline` rounds the baseline to a whole CSS pixel, Blink in device pixels); and at 1.65 the text of
a composited 56 × 16 px box with an opaque background (its bottom on a fractional device pixel) is grayscale in the engine,
LCD in Chromium, the layerization's verdict itself (seen with the new fixture's first version, not looked into further):
likely the text's visual rect in the opaque analysis, the font's ascent to descent (`PaintTarget.GlyphBounds`) where
Blink takes the glyphs' ink, reaching one device pixel past the enclosed opaque rect.

**Decision for the repo housekeeping task (2026-11-03):** the root `.gitignore` ignores `/.claude/worktrees/` (the worker
worktrees) and `/.claude/settings.local.json` (one machine's settings), not the whole `.claude/` folder, so shared Claude
Code files (`.claude/settings.json`, hooks, skills) can still be committed. (Not ignoring all of `.claude/`.)

**Decisions for the old game's small changes (2026-11-03, the user's list; asked before the code):** the details and
what was done are in `../old-game/Docs/Notes.md`, "Small changes (2026-11-03)". Checked first against the engine work:
none of them gets in its way (the tests use a copy of the stylesheet and frozen captures; the game's tables are converted
at port time). The rune slotting sound was left out of the old game; the port adds proper sound effects instead
("Decisions for M8").
- Levelling: a fast start, then a steeper curve: 3–6 same-level kills per level up to 12 (51 to reach 12), rising to 24
  per level at 99 (186 to reach 30, 388 to 50, 1265 to 100; today 83, 251, 475, 1075). EXP targets stay (level+1)×100.
  (Not ending at 18 or 14 per level.)
- Vial of Dragonblood: every dragon-race enemy drops it at 0.5% (Mountain Wyrm's chance), Anatemis included; Nygheir
  keeps 1%. (Not 1% for all, not ordinary dragons only.)
- Matching weapons (all parts by one maker; masterworks' Flawless included, not armour, shields, staffs or wands) get a
  bonus of their own per maker, different from its usual one: Roundtable +3% final power, Dwarven +5% armor pierce,
  Elven +5 Accuracy, Boreal Bolt +5% base power, Abyss +5 Crit Rating, Hellmade +5% secondary scaling, Hearthforge +3
  Accuracy and +3 Crit Rating, Outlaw nothing. (Not half or all of its usual bonus again, not doubled.)
- The selected target: stage, a larger, brighter marker, a pulsing gold ring at its feet and a gold edge on its name
  tag; classic, a thicker border with a soft glow. (Not a "Target" label, not dimming the others.)
- Temporary boost fields: removed from the player's sheet and the companions'; saved temporary values stop counting.
- Dev Mode: the "Dev-mode · On/Off" text is hidden; "Stat Fick" and the ✦ button stay. (Not hiding the name too.)
- Equipment slots: the item or empty-slot button fills its whole field in every slot. (Not the off-hand only.)
- Money (the purse) can be edited only in Dev Mode.

**Decision on the user's tasks for the port (2026-11-05):** the task files the user wrote are kept unchanged in
`Docs/Port-Tasks/` (named by their order: 1 Masterwork Elementals, 2 Guild, 3 Shop Rework, 4 Artifact Rework, 5 New
Masterworks, 6 New Areas, 7 New Game Plus, 8 Map Rework, 9 Potion Rework, 10 Class Rework, 11 New Races, 12 Spell
Rework, 13 New Classes, 14 Dungeons, and since 2026-11-20 15 Weather; its README sums them up and notes what the order means for them). The text is
kept as written except three names in task 7 the user confirmed the same day (Laila → Juila, Zik → Zik Lun, Mythium →
Mythilium); task 7's Limitless scaling is meant to cover every later kind of enemy too (task 14's dungeon enemies), and
the class count going past 250 with task 14's two classes is intended. A general port task added on 2026-11-11 (the
user): every enemy is revamped during the port, since task 10 changed the classes and task 12 will change the spells
("Open questions for later milestones", "At port time"). They are added to the game during the port, in that order, and read when the port
starts. (Not a top-level folder, not in `../old-game/Docs/`.) Still open: whether they come after the faithful port or
while porting (the user will answer later).
- **Task 1 is done in the old game now (user decision 2026-11-05):** before the port, with placeholder looks for the six
  masterworks (each type's normal forged look plus simple hints); the user wants them fully remade visually in the port.
  The other tasks are decided one at a time (not yet the same approach for all 14). Its design answers are in
  `../old-game/Docs/Notes.md`, "Masterwork Elementals"; `Docs/Port-Tasks/README.md` lists the placeholder art. The port
  brings task 1 over with the rest of the game and doesn't redo it from the task file; its only port work is that art.
- **Task 2 is done in the old game too (user decision 2026-11-06, G1):** before the port, old game only (the engine
  untouched), with placeholder art for the two guild interiors (G2) that the user wants fully remade in the port. Its
  design answers are G1–G34 just below; where each rule lives is in `../old-game/Docs/Notes.md`, "Guild Rework";
  `Docs/Port-Tasks/README.md` lists the placeholder art and what the remake keeps. The port brings task 2 over with the
  rest of the game and doesn't redo it from the task file; its only port work is that art.
- **Task 3 is done in the old game too (2026-11-06, the user: "same rules apply"; R1):** old game only, placeholder art
  (the Tailor's, Institute's and Hearth Home's scenes, their map icons, Doctor's Orders' look, the reforge anvil, the
  traps). Decisions R1–R29 below; `../old-game/Docs/Notes.md`, "Shop Rework". Merged through a pull request.
- **Task 4 is done in the old game too (2026-11-06; A1):** old game only, placeholder looks for every artifact and the
  four masterwork artifacts. Decisions A1–A32 below; `../old-game/Docs/Notes.md`, "Artifact Rework". Merged through pull
  request #10 with task 6 on 2026-11-06.
- **Task 6 is done in the old game too (2026-11-06; N4):** old game only, placeholder looks for the six Abyssal Rift
  enemies and the Rift on Gloamfen's map. Decisions N1–N10 below; `../old-game/Docs/Notes.md`, "New Areas". Merged through pull
  request #10 with task 4 on 2026-11-06.
- **Task 5 is done in the old game too (2026-11-06; M1):** old game only, placeholder art (the Sparkling look,
  Treasure Seeker's drawing, the new weapons' and the Hexbane Coat's forged looks). Decisions M1–M26 below;
  `../old-game/Docs/Notes.md`, "New Masterworks". Merged through pull request #11 on 2026-11-06.
  For all six done tasks the port brings them over with the rest of the game, doesn't redo them from the task files,
  and only remakes the art `Docs/Port-Tasks/README.md` lists.

**Decisions for task 2, Guild Rework (2026-11-06, a cloud session; the user asked for task 2 that day; the task is
`Docs/Port-Tasks/2_Guild.txt`).** Old game only: it doesn't touch the engine, and engine work continues beside it (the
user, 2026-11-06; "How to continue"). Asked before any code, four at a time, after reading the old game's guild, quests,
recruiting, information, encounters and class menu:
- G1 **Where:** in the old game now, as task 1 was (checked with its test client, one check per rule); the faithful port
  brings it over. (Not only recorded for the port.)
- G2 **Art:** the two interiors (castle-city guild, town guild) are placeholder art for the port's full remake
  ("Placeholder, so don't put much effort into it"): simple ink scenes in the game's style, marked PLACEHOLDER ART in
  `scene-banners.js` and listed in its `PLACEHOLDER_ART`, and in `Docs/Port-Tasks/README.md` with what the remake keeps.
- G3 **Town guilds** (Cairnrest, Emberhaven, Lastlight, Amberpost): no hooded man (no information there); only a few
  adventurers, so their recruit selection is much smaller than a castle city's (G5). They keep quests, artifacts and
  Great Hunts.
- G4 **Active quests:** one standard quest at a time, as today; Great Hunts are the exception and can always be accepted
  next to it, but only one Great Hunt at a time (G6). The artifact challenge stays separate.
- G5 **Recruits offered:** castle-city guild 5, town guild 2 (today 3 everywhere).
- G6 **Great Hunts:** one active Great Hunt at a time (not any number).
- G7 **Daily board:** per guild, per in-game day: drawn on the first visit of each day (the day turns at midnight) and kept
  all day, also when the player's level changes; accepted quests are never touched by it.
- G8 **Offers per day:** castle-city guild 4 standard quests, town guild 3, each a different type; Bounty Broker adds one in
  both; a Great Hunt is added when eligible, as today.
- G9 **Reach** (Deliver, Escort, Travel): any adjacent region (one road or boat away), whatever its level; the quest's
  description names the destination region's recommended level. Settlements the player can't enter are skipped.
- G10 **Destinations:** Escort and Travel both pick any settlement other than the guild's own, preferring other regions
  (no town/castle-city split). Deliver goes to an adjacent region's guild.
- G11 **Cull count:** 5, plus 1 per 20 levels of the quest, at most 10.
- G12 **Cull area:** a marked circle about 6 km across inside a zone where the target lives; only kills inside it count.
- G13 **Cull spawns:** inside the circle half of all encounters (travel and Force encounter) are the target in one of its
  usual groups; the encounter chance itself is unchanged.
- G14 **Escape reductions** (Search −50%, Escort bandits −70%): only the pre-fight escape (its final chance, after the
  +25 bonus); Run in battle stays normal.
- G15 **Dealt with:** winning or fleeing counts for both Search and Escort encounters; a defeat leaves it open (search
  again; the bandits strike again later on the way) and applies the usual defeat rules.
- G16 **Ambush timing:** the 80/10/10 outcome is rolled once on accepting; each ambush gets a random point between 25% and
  75% of the outbound trip's travel time (a second at least 20% later) and strikes there, on roads too; arriving first
  makes it strike on arrival.
- G17 **Bandits:** the nearest existing bandit group, unchanged (bandits exist at levels 4, 10, 15, 36, 44). (Not raised
  to the level, not new bandit enemies.)
- G18 **Rewards:** quest level = the player's level clamped to the guild region's level range (the destination doesn't
  count); today's formulas (silver 100 + 35 × level, Reputation (8 + 1.5 × level) / 2) times Hunt 1.8, Cull 1.55,
  Deliver 1.35, Search 1.2, Escort 1.1, Travel 1.0; Great Hunts keep ×2.4 (Reputation ×3 on top) at the boss's level or
  the quest level, whichever is higher.
- G19 **Map marker in another region:** until the player is in the destination's region, the road exit (or harbour)
  leading there carries the quest marker; in its region the settlement itself is marked.
- G20 **Search spot:** in the guild's region, in a zone suited to the player's level (as today), away from settlements,
  sites, region exits and other markers.
- G21 **Layout:** the guild on the left (the bulletin board on the wall beside the counter and its clerk), the tavern on the
  right (a hearth, a table of adventurers, and in castle cities the hooded man alone at a corner table), hunting trophies
  on the back wall. (Not mirrored.)
- G22 **Menus:** a panel docked along the bottom of the window, the scene above it. (Not a card beside the object, not a
  centered card.)
- G23 **Hover:** the object's outline lights up in a soft candle-gold glow with a small name label (Bulletin board,
  Counter, Adventurers, Hooded man, Trophies), fading in and out quickly.
- G24 **Completion feedback:** a small parchment note rises from the counter with a coin and the gold, a seal and the
  Reputation (and any items), stays about 3 seconds and fades; clicks pass through it.
- G25 **Great Hunts completed** (rematch markers): the trophy wall opens it, clickable once a Great Hunt of that guild is
  done.
- G26 **Viewing and giving up quests:** the active quests are viewable and can be given up at all times, not only in
  the guild (the user's answer to "on the board or at the counter?"); G29 says where.
- G27 **Board look:** the day's quests as pinned parchment notices with short generated titles; clicking one shows its
  type, objective, place, enemy or kill count, gold, Reputation and special rules beside it, with Accept.
- G28 **Recruit level:** the middle of the guild region's level range, never above the player's level.
- G29 **Quest view:** a Quests button among the map's buttons (with a key) opens a small card with the standard quest and
  the Great Hunt: objective, place, progress, reward and Give up (with a confirmation). (Not in the sidebar.)
- G30 **Recruit cost:** 30 + 2 × the recruit's level, plus 25 per companion already in the party (level 10: 50, level 50:
  130, level 90: 210 with an empty party).
- G31 **Recruit gear:** one melee weapon and one body armor their race can wear, both rolling rarity like the
  Blacksmith's stock at the region's level (not common-only, not shields).
- G32 **Class information button:** shows what was bought at the guild, the revealed requirements page, nothing more.
- G33 **Old saves:** an active quest of an old kind (Clear, Escort to a map point, Travel within the region) is dropped
  with a note in the guild. (Not kept.)
- G34 **Courier:** Deliver counts as a travel quest for Courier's requirement and its Dispatch Guard, like Travel and
  Escort.

**Decisions for task 3, Shop Rework (2026-11-06, a cloud session; the user asked for task 3 that day, "same rules
apply" as task 2: built in the old game, old game only, engine work continues beside it; the task is
`Docs/Port-Tasks/3_Shop_Rework.txt`).** Asked before any code, four at a time (R24–R29 while building, as they came
up):
- R1 **Art:** placeholder, as task 2 (the Tailor's shop, the Institute of Magic and Hearth Home on the map and inside, the
  Doctor's Orders look, the reforge anvil, the five traps): simple ink art marked placeholder in the code and listed in
  `Docs/Port-Tasks/README.md` for the port's full remake.
- R2 **Reforge part pool:** every shop-made part (every maker and material that can make that part, as the shops forge
  them), never above the main part's rarity; not Outlaw parts (loot only) and not Vampiric parts.
- R3 **Reforge cost:** 3× the base part price per changed part, by the new part's rarity (common 360, uncommon 1,800, rare
  7,200, epic 18,000, legendary 36,000, masterwork 72,000 silver); unchanged parts cost nothing.
- R4 **Items on the anvil:** forged items in the player's pack, equipped ones included, and the gear the companions wear.
- R5 **Masterworks** (Hearth Home only): the main part and a fixed main maker never change; the two other parts can be any
  shop-made part up to masterwork rarity, Mythilium included; fixed runes stay; never Outlaw.
- R6 **Staffs and wands:** the handle's rarity is capped by the jewel's or gem's tier: Lesser up to uncommon, Regular up
  to epic, Greater up to legendary; the inscription can be any ink. (Not "handle up to its current rarity", not no limit.)
- R7 **Tailor:** beside every Blacksmith (castle cities and towns), castle cities stocking 6 clothing pieces, towns 4,
  turning over with the other shops.
- R8 **Blacksmith after the move:** no clothing bought or sold there; its armor shelves shrink to castle 4, town 3 (heavy,
  light armor and shields), so the offer across both shops stays similar. (Not the same count.)
- R9 **Institute of Magic, runes:** fitting and removing runes both 20% off; runes themselves are still bought at a Magic
  Tower. (Not fitting only, not selling runes.)
- R10 **Institute of Magic, place:** an island in the middle of Mirrormere's lake, a bridge of about 37 km running west
  from the ring road on Lakespire's side. (Not nearer the east shore.)
- R11 **Doctor's Orders:** a white Robe with an Institute of Magic main part, forged at the buyer's level when bought (like
  the Stormhide Cuirass), always on offer at the Institute, 30 Platinum.
- R12 **Doctor's Orders, healing given:** every heal the wearer gives to anyone on their side, themselves included, is
  50% stronger. (Not others only.)
- R13 **Doctor's Orders, healing received:** +25% on every HP restored to the wearer in battle (spells, skills, potions,
  regeneration, lifesteal, item effects), whoever gives it; resting and camping are not raised.
- R14 **Hearth Home:** on the volcano's south-west edge where Cinder Isle's road ends (the road extended a little). Ornn
  (Level 48, his Vulcanic Ram, mechanics and drops unchanged) is fought there; his defeat opens Hearth Home, and he can be
  challenged again, like Tankina.
- R15 **Ornn in old saves:** Hearth Home opens only by beating Ornn there (a completed Ornn Great Hunt does not count); an
  active Ornn Great Hunt is withdrawn with a note (no reward, no cost); his rematch markers are removed.
- R16 **Staff and wand reforge cost:** a changed handle costs 3× its rarity's part price; a changed inscription 3× the
  part price of the handle's rarity.
- R17–R21 **Five new traps,** one per rarity: Tripwire (common, about 250 silver: when an enemy uses a melee attack on you,
  it loses 1 AP on its next turn), Smoke Trap (uncommon, about 900: when an enemy attacks you, you and your allies gain
  +20% Evasion until your next turn), Frost Glyph (rare, about 2,800: when an enemy damages you with a spell, its Speed
  drops 25% for 2 turns), Weighted Net (epic, about 6,500: when an enemy uses a melee attack on you, it is stunned for 1
  turn), Gravity Well (legendary, about 16,000: when an enemy attacks you, every enemy loses 2 AP on its next turn).
- R22 **Trap sales:** in the General Store's stock like the existing traps, rarer ones more often at higher levels.
- R23 **Map keys:** Tailor U, Institute of Magic I, Hearth Home H.
- R24 **Doctor's Orders, which heals are given (2026-11-06):** everything the wearer causes: their spells, skills and
  items (potions too), each tick of a heal-over-time they cast, team-healing passives they own, and their own lifesteal
  and regeneration. (Not actions only, not spells and skills only.)
- R25 **Doctor's Orders, self-heals:** a heal the wearer gives themselves gets only the larger bonus, ×1.5 (given), not
  given and received together. (Not ×1.875, not ×1.75.)
- R26 **AP losses add up:** Tripwire's and Gravity Well's AP losses add to each other and to any other AP loss the enemy
  carries into its next turn (a boss stagger, roots). (Not the largest only.)
- R27 **Doctor's Orders, one wearer healing another:** both bonuses apply, multiplied: ×1.5 × 1.25 = ×1.875. (Not the
  larger only, not added.)
- R28 **Smoke Trap, a fallen owner:** if the trap's owner falls before their next turn, each ally keeps the smoke until
  that ally's own next turn begins. (Not lifted at once, not kept for the battle.)
- R29 **Frost Glyph, an absorbed spell:** any spell hit triggers it, even one a barrier soaks entirely (0 damage). (Not
  only spells that take HP.)

**Decisions for task 4, Artifact Rework (2026-11-06, a cloud session; the user asked for task 4 that day after task 3
was merged; built in the old game like tasks 1–3, old game only; the task is `Docs/Port-Tasks/4_Artifact_Rework.txt`).**
Asked before any code, four at a time (A16 is the user's approval of the drafted list; A17–A32 came up while building):
- A1 **Art:** placeholder, like tasks 2 and 3: simple distinct looks, marked placeholder in the code and listed in
  `Docs/Port-Tasks/README.md` for the port's full remake. (Not proper art.)
- A2 **A rarity's shared look:** each rarity has its own metal, gem cut and setting style; each artifact keeps its own
  object (ring, amulet, charm…) with a few details of its own. Masterwork artifacts each look completely their own.
  (Not one object per rarity.)
- A3 **The old artifacts:** the whole non-masterwork set is replaced by new artifacts with new names (at least 32
  uncommon, 24 rare, 16 epic, 8 legendary). (Not keeping the old ones with new effects.)
- A4 **Designing the effects:** I draft the full list (names, effects, numbers, prices, the masterworks' numbers along
  the ramp) for the user to review; nothing is built before they approve or adjust it.
- A5 **A masterwork artifact's level:** fixed when obtained, like masterwork weapons and armor (it drops at your level and
  keeps it, shown on its card). (Not following the wearer.)
- A6 **The ramp:** a steady line from Level 1 (about uncommon strength) to Level 80 (about legendary), rising at the same
  rate after, through 100 and on into task 7's Limitless levels. (Not slow-then-fast, not flattening past 80.)
- A7 **The masterwork artifacts' effects:** Second Wind, Wraithguard, Arrowtip Rain and Titanfall keep their mechanics;
  their numbers follow the ramp (the draft lists them at Levels 1, 40, 80 and 100). (Not redesigned.)
- A8 **Old artifacts in saves:** removed from the inventory (the user's own answer), everywhere they are (pack, worn
  slots, companions' gear). (Not converted to new ones.)
- A9 **Telling the player:** silently, no note. (Not a note on load.)
- A10 **An active Guild artifact challenge whose prize was removed:** withdrawn with a note, its 70 Reputation refunded.
  (Not a new prize, not withdrawn without a refund.)
- A11 **Old saves' masterwork artifacts** (no level yet): Level 80. (Not the owner's level, not Level 1.)
- A12 **Sources:** the Guild's artifact challenges as today, and also rare enemy drops (A13, A14). Masterwork artifacts
  keep dropping where they do. (Not shops.)
- A13 **Drop chance:** 1% for every defeated enemy; bosses drop none (the user's own answer). In the code: every enemy
  the battle's loot roll covers (not summons), except the 12 `unique` enemies. (Not 1% with bosses at 10%, not 0.5% or
  2%.)
- A14 **Drop rarity:** any rarity from uncommon up, weighted by the enemy's level the way shop stock is
  (`ShopRules.rarityWeight`). (Not strictly the enemy's or the player's level band.)
- A15 **Reviewing the draft:** in the chat, rarity by rarity. (Not a page, not a repo file.)
- A16 **The draft, approved as drafted** (2026-11-06, "no changes needed"): 32 uncommon, 24 rare, 16 epic and 8 legendary
  artifacts with their effects, prices and looks, and the four masterwork artifacts' numbers at Levels 1, 40, 80 and 100
  (Second Wind 3/6/9/10.5% heal; Wraithguard hit +10/30/50/60 and guard 2/6/10/12%; Arrowtip Rain 6/15/25/30% splash;
  Titanfall's golem at 40/84/130/153% strength; prices 2,000/18,800/36,000/44,600 silver). The list itself lives in
  `../old-game/objects/artifacts.json` and `../old-game/Docs/Notes.md`, "Artifact Rework".
- A17 **Triage Pouch and Mender's Thimble with Doctor's Orders:** each item's bonus multiplies separately (received
  ×1.25 × 1.10, given ×1.5 × 1.08). (Not added into one bonus.)
- A18 **Phoenix Plume and Warden's Bell:** heroes only (you and your companions), not summoned creatures.
- A19 **Starfall Orb's star:** like a Holy spell hit: the target's Holy resistance applies and it counts as spell damage
  (spell traps and wards react), but spell power doesn't raise it. (Not fixed true damage, not a full spell.)
- A20 **The "+X% damage" artifacts** (Greenskin Tooth, Silver Nail, Dragonbane Scale, Spirit Lantern, Executioner's Mark,
  Giantslayer Torc, First Light Pin, Tide-turner Compass, Banner of Kings): everything the wearer deals: weapons, spells,
  traps, thorns and item damage. (Not weapons and spells only, not weapons only.)
- A21 **Self-heals with several healing items:** every bonus multiplies (all given × all received); only Doctor's Orders
  with itself keeps R25 (its larger bonus on a self-heal), times the other items' bonuses. (Not the larger total only.)
- A22 **Battle Hymn Chime and Soulharvest Sickle:** they trigger whenever an enemy falls to your side, whoever defeated
  it. (Not only the wearer's killing blow.)
- A23 **Rallying Banner Pin and Banner of Kings:** summoned creatures count as allies too. (Not heroes only; Phoenix
  Plume and Warden's Bell stay heroes only, A18.)
- A24 **Forked Lightning Rod:** the strike is 25% of the damage the first target took, dealt as the same element to the
  second enemy as a spell hit; its resistance and wards apply. (Not an exact 25%.)
- A25 **Bandit's Coin and Studious Quill on a companion:** the Coin raises the party's silver whoever wears it (two add
  up); the Quill raises only its wearer's EXP. (Not both party-wide, not only on you.)
- A26 **First Light Pin:** the bonus waits for your first attack or spell that deals damage. (Not spent on a miss.)
- A27 **What counts as a hit** (Warding Cord, Second Chance Locket): any damage an enemy causes: attacks, spells, traps,
  thorns and damage over time. (Not attacks and spells only.)
- A28 **Phantom Step Pin:** the +25% goes to your next melee or ranged weapon attack. (Not a spell.)
- A29 **Phoenix Plume, the wearer falling first:** they rise at 30% HP when their next turn would have started in the
  turn order, and take that turn. (Not others only.)
- A30 **Phantom Step Pin on a miss:** the bonus is spent on the next weapon attack, hit or miss. (Not kept until it
  lands.)
- A31 **Forked Lightning Rod and spells that hit several enemies:** one extra strike per cast, on a random enemy the
  spell didn't hit, for 25% of the largest damage it dealt; none if it hit every enemy. (Not one per enemy hit.)
- A32 **Banner of Kings while its wearer is down:** the bonus lasts the whole battle once it starts. (Not paused.)

**Decisions for task 6, New Areas (2026-11-06, a cloud session; the user asked for task 6 that day while task 4's last
checks ran, "That task is very small"; built in the old game like tasks 1–4, old game only; the task is
`Docs/Port-Tasks/6_New_Areas.txt`).** Asked before any code, four at a time:
- N1 **Kind of area:** a new zone on Gloamfen Marsh's own map, with its own encounter table and level range. (Not a new
  region.)
- N2 **Place:** the marsh's empty south-west, between the Rocky Rise and Reedcross; nothing existing moves. (Not inside
  the Deep Mire, not the north-east.)
- N3 **Levels:** 45–55, a little above the marsh's hardest zone. (Not 40–50, not 50–60.)
- N4 **Art:** placeholder, like tasks 2–4: the enemies' looks from the existing sprite kits (darkened, corrupted,
  glowing eyes) and a simple abyss painting on the map, marked placeholder for the port's full remake.
- N5 **Designing the enemies:** I draft each enemy (name, race, level, classes and stats in short, spells or trait,
  look), the zone's name and its encounter groups in the chat for the user's review; nothing is built before approval.
- N6 **The corrupted ones:** corrupted versions of Gloamfen's own creatures (e.g. Bog Troll, Mire Stalker, Mossback
  Lamia). (Not Alder Vale's at a higher level, not a mix.)
- N7 **Loot:** like other enemies: their gear, the usual chances and task 4's 1% artifact drop; no special item.
- N8 **Delivery:** one pull request for tasks 4 and 6, each described separately. (Not task 4 first.)
- N9 **The draft, approved as drafted** (2026-11-06, "Enemies look good"): the zone is the Abyssal Rift in the marsh's
  south-west (Levels 45–55, a 50% encounter chance, a dark violet-black scar with a red-glowing heart on the map); the
  corrupted creatures are Corrupted Bog Troll (47), Corrupted Mire Stalker (50, its strikes Dark) and Corrupted Mossback
  Lamia (53, Dark spells instead of her nature ones), all `demon` race (Holy hurts more, Dark not at all) with darkened
  looks and red eyes; the demons are Abyssal Imp (impid, 46, a rogue-warlock in pairs), Rift Fiend (demon, 50, a clawed
  brute) and Abyss Witch (demon, 54, a caster); nine encounter groups from Level 45 to 55.
- N10 **The marsh's level range** (2026-11-06, asked while writing the checks): raised from 35–50 to 35–55 to take in
  the Rift: the map header reads "LEVEL 35–55" and guild quests in the marsh go up to Level 55. (Not kept at 35–50.)

**Decisions for task 5, New Masterworks (2026-11-06, a cloud session; the user asked for task 5 that day after tasks 4
and 6 were merged; the task is `Docs/Port-Tasks/5_New_Masterworks.txt`).** Asked before any code, four at a time:
- M1 **Where and art:** in the old game like tasks 1–4 and 6, with placeholder art listed for the port's full remake.
  (Not finished art now, not only noted for the port.)
- M2 **Who can be Sparkling:** any regular enemy at the start of any battle (travel, forced, guild Hunt, Cull, Search and
  Escort fights); never a summon, and nobody in a battle that has a boss (a boss's aids: Saffron's Servants, Zik Lun's
  warband, Tankina's Apostles and the like). (Not travel and forced only; the Empowered Hunt target can be Sparkling.)
- M3 **Luck:** the 0.1% chance is multiplied by (1 + the player's Luck / 500), at most 0.2% (Luck 50: 0.11%, 100: 0.12%,
  300: 0.16%, 500 or more: 0.2%). (Not ×(1 + Luck/1000) uncapped, not ×(1 + Luck/200) up to 0.3%.)
- M4 **The Cull's hidden 2%:** only for the Cull's target enemy met inside the Cull circle, where its kills count. (Not
  anywhere while the Cull is active.)
- M5 **Highlight:** on the encounter screen "Sparkling" before its name in gold with a shimmer; in battle it is named
  "Sparkling X", with a placeholder sparkle around its sprite and on its card. (Not the encounter screen only, no map
  status line.)
- M6 **Strength:** all eight attributes ×1.4 (HP already rises with Vitality), then its maximum HP doubled on top. (Not
  HP exactly twice a normal one's, not Vitality left out.)
- M7 **Rewards:** "1000% more EXP" is 11 times the EXP, on top of Empowered and other bonuses; silver as a normal enemy.
  (Not ×10, not ×11 silver.)
- M8 **Drop rolls:** two separate rolls, 70% and 5%; each that hits drops one masterwork (one 68%, two 3.5%, none
  28.5%). (Not the 5% only after the 70%, not exactly 5% for two.)
- M9 **The Cull's 2% and Luck:** Luck raises it like the 0.1%: 2% × (1 + Luck/500), at most 4% (Luck 100: 2.4%). (Not
  a flat 2%.)
- M10 **The drop pool:** every masterwork weapon, armor and artifact (35, counting Lament, Noble Hero and the new armor),
  boss-only and bought ones included; not the masterwork-rarity key items. (Not leaving out the boss-only ones, not
  adding the key items.)
- M11 **Treasure Seeker and Moneyshot's share:** each 5 times as likely as any other masterwork in the pool (about 11%
  of Sparkling masterwork drops each). (Not 3×, not 10×.)
- M12 **Luck on the drop rolls:** the game's masterwork Luck bonus (+0.05 × Luck percentage points) applies to both
  rolls (Luck 100: 75% and 10%). (Not fixed 70% and 5%.)
- M13 **Treasure Seeker's money:** battle silver, guild quest rewards and sales all doubled, but a sale never pays more
  than the item's shop price (buying and reselling can't make money); two worn in the party still double once. (Not
  battles and quests only, not uncapped sales.)
- M14 **Treasure Seeker's Luck:** +1 Luck per Platinum (10,000 silver) held, no cap. (Not at most +100, not +5 per
  Platinum up to +200.)
- M15 **Treasure Seeker on the level ramp:** like task 4's masterwork artifacts, the user's numbers at Level 80, weaker
  when it drops lower and stronger above. (Not fixed at every level.)
- M16 **Moneyshot's count:** every attack with it counts, hits and misses; the 5th, 10th, 15th… of each battle are
  boosted, and the count starts over each battle. (Not hits only, not kept between battles.)
- M17 **Treasure Seeker at Level 1:** uncommon strength: +15% money and +0.15 Luck per Platinum, rising on task 4's
  straight line to +100% and +1 at Level 80 (about +122% and +1.2 at Level 100). (Not half at Level 1, not the money
  alone on the ramp.)
- M18 **Moneyshot's boosted attack:** a boosted critical deals +200% instead of +50% (on top of the normal critical
  damage); the echo is 5% of what the hit dealt, and each other enemy's defenses reduce it (like Kugelblitz's cleave).
  (Not an echo that ignores defenses.)
- M19 **Lament's choice:** in the spell list each single-target spell gets a "Lament: +1 target (+50% Mana)" choice;
  then you click the second target. (Not picked automatically, not always on.)
- M20 **Lament's spells:** any spell aimed at one combatant: damage and curses on enemies, heals and buffs on allies.
  (Not damage spells only.)
- M21 **Noble Hero's effect (reworded at the user's request):** "Deals 25% less damage, but each hit strikes the target
  again for the same amount. The second strike counts as a weapon attack." The second strike makes no new hit or
  critical roll and triggers what a weapon hit triggers (on-hit effects, lifesteal, burns, the target's thorns). (Not
  two attacks at 75% with their own rolls.)
- M22 **Noble Hero's drop:** 1% from every demon and devil enemy except the two bosses (Great Imp Ji'ruan, Archdevil
  Saffron); Saffron's Great Devil Servants can drop it. (Not the bosses too.)
- M23 **The new masterwork armor:** I draft it (type, maker, effect, story, source) in the chat for the user's review and
  build it after approval. (Not built at my discretion unseen.)
- M24 **The Shadow Crystal:** 0.05% from every enemy that gives loot, bosses included; not summons or objects. (Not
  regular enemies only.)
- M25 **Delivery:** all three parts (Sparkling with Treasure Seeker and Moneyshot; Lament and Noble Hero; the new armor
  and the Shadow Crystal) in one pull request at the end; the only stop on the way is the new armor's draft (M23).
  (Not a stop after each part, not a pull request per part.)
- M26 **The new armor, the Hexbane Coat** (the draft reviewed 2026-11-06; the user changed only its source, "It only
  drops from one enemy? That seems a bit too rare"): a masterwork coat (clothing), Boreal Bolt its main maker; spell damage
  you take −10%, and when an enemy's spell damages you, 25% of that damage strikes the caster back in the spell's element,
  its defenses applying. Story: "A Boreal Bolt hunter's long coat, lined with silvered thread. Witches who curse its
  wearer feel their own spells come home." It drops at 1% from every non-boss undead, demon and devil (not objects),
  forged at your level, and is in the Sparkling pool; placeholder look: the normal forged coat in silver-grey. (Not 5%
  from the Abyss Witch only, as drafted; not 3% from undead and demon casters of Level 45 and up, not 2% from every
  caster from Level 40, not sold in Ravenwatch.)

**Decisions for task 9, Potion Rework (2026-11-07, a cloud session; the user asked for task 9 while task 8's pull request,
#14, waited to be merged; the task is `Docs/Port-Tasks/9_Potion_Rework.txt`).**
- P1 **Where:** "Since i cant merge right now, you can start the next task and put it in the same push request": built
  in the old game like tasks 1–8, on the same branch, in the same pull request as task 8 (#14).
- P2 **Art:** placeholder like tasks 1–8: the two Apothecary banners, the cauldron and its brewing animation, and the
  potions', poisons' and ingredients' icons are simple versions from the existing drawing kits, marked PLACEHOLDER ART
  and listed for the port's remake. Every potion, poison and ingredient is real and complete. (Not finished art now.)
- P3 **The ten Health and Mana Potions at the Apothecary** (Lesser, plain, Greater, Superior, Ultimate of each): always on
  sale in unlimited quantity, outside the random stock: the pair of your level band and every weaker pair (the General
  Store's bands today: up to Level 15 common, 30 uncommon, 60 rare, 90 epic, then legendary). (Not all ten always, the
  recommendation; not your band's pair only.)
- P4 **Recipes known from the start:** the Potion of Lesser Health's and Lesser Mana's, from easy-to-find ingredients; the
  other eight Health and Mana recipes are bought like the new potions'. (Not the four common and uncommon ones, not all ten.)
- P5 **The content** (40 potions, 12 poisons, 50+ ingredients with their sources and drop tables, every recipe): drafted
  as a full list and shown for review before anything is built. (Not built directly.)
- P6 **Potions outside battle:** Health, Mana and cure potions can be used anytime from the inventory, on yourself or a
  companion (a cure only when there is something to cure); buff potions only in battle, where their durations count the
  drinker's turns. (Not buffs drunk on the map carried into the next battle; not battle only, as today.)
- P7 **Stacking:** each potion's buff is held once; the same potion again only refreshes its duration; different potions
  add up, even on the same stat (the game's timed effects today). (Not "the strongest wins", not one potion buff at a time.)
- P8 **Poisons and bosses:** every poison works on the 12 bosses, at half strength: its damage, reductions and durations
  halved. (Not "no stuns or AP loss on bosses", the recommendation; not a 50% resist chance; not fully.)
- P9 **Who a buff potion reaches:** any ally, like Health and Mana Potions today: the user drinks it or hands it to a
  companion or summon, 1 AP. (Not the drinker only.)
- P10 **What a forage costs:** one hour of game time, with the zone's encounter chance rolled as for an hour of travel
  there. (Not 30 minutes without encounters, not 2 hours with a full roll.)
- P11 **Where Forage works:** every wild zone of every region, rivers and lake shores included; not in towns, on roads, at
  sites, or in the three uncharted regions (empty until the port, W27). (Not also on roads and near towns.)
- P12 **Ingredient drops:** each enemy has its own fitting ingredients, about a 25% chance a kill drops one (common ones
  more often, rare ones less); bosses and Empowered enemies drop more and rarer ones. (Not 1 in 2, not 1 in 10.)
- P13 (its six hours replaced by GM6-3) **The Apothecary's ingredient menu:** every common ingredient always, plus a random selection of the region's own
  uncommon and rarer ingredients, a few of each, re-rolled with the other shops' stock every 6 game hours. (Not a random
  selection from all, not every ingredient everywhere.)
- P14 **A recipe's price:** ten times its potion's (Lesser Health's 4,500 silver). (Not 5×, not 20×.)
- P15 (its six hours replaced by GM6-3) **When an Apothecary's three recipes change:** every 6 game hours, with the rest of the shops' stock; each
  Apothecary has its own three, the same however often the menu is opened. (Not once a game day, the recommendation; not
  every 3 game days.)
- P16 **Which recipes are offered:** any recipe not yet known, weighted toward your level band's rarity as the General
  Store weights its goods. (Not only up to your band's rarity, not evenly.)
- P17 **Poisons are brewed too:** each has a three-ingredient recipe bought like the potions' (62 recipes: the ten Health
  and Mana, the 40 new potions, the 12 poisons); poisons are also sold ready-made. (Not bought only.)
- P18 **The Alchemist's way in:** character Level 20 and 10 potions brewed. (Not Level 10 and 25 ingredients foraged, the
  recommendation; not open from Level 1.)
- P19 **The Assimilator's way in:** character Level 10 and 25 ingredients found by foraging. (Not Level 15 and 20 potions
  drunk, the recommendation; not Level 15 and three Alchemist levels.)
- P20 **A raw ingredient's strength:** at the first Assimilator level its combined buff is about a third of its potions'
  effects, rising to about two-thirds at the last; rarer ingredients last longer; potions stay the stronger choice. (Not
  half rising to full, not a quarter rising to half.)
- P21 **Ingredient buffs stack like potions:** the same ingredient refreshes its buff, different ingredients add up.
  (Not one at a time, the recommendation; not more slots as the class levels.)
- P22 **What a Collect quest pays:** by its ingredient's rarity: common like Travel (×1.0), uncommon like Escort (×1.1), rare
  like Search (×1.2), epic or legendary like Deliver (×1.35); the quantity asked is set so each rarity takes similar effort;
  never as much as Cull or Hunt. (Not one rate of ×1.15, not always like Deliver.)
- P23 **Where a Collect quest is handed in:** the guild that offered it. (Not any guild.)
- P24 **Which copies count:** any copies in the pack when handed in at the counter: foraged, dropped or bought. (Not only
  those found after taking the quest.)
- P25 **Which ingredient a Collect quest asks for:** one found in the guild's own region or a neighbouring one, of a
  rarity fitting your level band. (Not any from a region already entered.)
- P26 **Keys:** the Apothecary button O (among every settlement's services, beside the General Store), Forage D (with
  Camp and Rest). (Not M and S, not O and S.)
- P27 **Ingredients in the inventory:** their own Ingredients tab; potions and poisons stay in Consumables. (Not with the
  consumables.)
- P28 **Selling back:** the Apothecary buys potions, poisons and ingredients at half price; the General Store keeps buying
  its other goods but no longer potions. (Not both, not nobody.)
- P29 **When an Assimilator eats:** in battle, 1 AP, from the battle's item menu like a potion. (Not also on the map.)
- P30 **The two classes in the usual shape** (the user's review of the content draft: "My only complaint are the classes.
  Compared to other classes, they seem very different. Bring them more in line"): one gain per level, small fixed
  bonuses on most levels, a skill as the capstone. The Assimilator (the user's own answer): "Give the Assimilator 7
  levels. Its captstone will be a skill, since at Level 1 it should gain the Passive that allows ingrediant-eating":
  Raw Assimilation at Level 1 (a third of its potions' strength), half at Level 4, two-thirds at Level 6 (P20's
  "two-thirds at the last level" now at Level 6, before the capstone), the skill Devour at Level 7. The Alchemist likewise
  gains its identity, Ingredient Lore, at Level 1, in 5 levels with the skill Keen Harvest as its capstone.
  (Not a skill at Level 5 with eating capped at half; not two-thirds for all eating at Level 5 without a skill.)
- P31 **The content approved** (2026-11-07, "Now i am satisfied"): `Docs/Port-Tasks/9_Potion_Rework/draft.md` as it
  stands after P30 (made by `draft.py` there): the 40 potions, 12 poisons, 56 ingredients, 62 recipes, forage and drop
  rules, the Apothecary, the two classes and Collect quests.

**Decisions for task 8, Map Rework (2026-11-06, a cloud session; the user asked for task 8 after task 7 was merged, while
M11's engine work goes on on the PC; the task is `Docs/Port-Tasks/8_Map_Rework.txt`).** Asked before any code:
- W1 **Where:** in the old game, like tasks 1–7: the continent, its rules and every system built and playable there; its
  2D looks (terrain, fog, clouds, the boat and caravan animations) are placeholder art the port remakes in its 3D map.
  (Not in the port only, not split between the two.)
- W2 **The layout:** drafted first (a layout map and a table: regions, levels, roads, barriers, proposed new areas) and
  shown for review before it is built. (Not built directly.)
- W3 **"About 40% larger":** distances: travel between places takes about 40% longer; the land area roughly doubles.
  (Not the area +40%.)
- W4 **Encounters on the longer roads:** the same number per trip as today: their spacing stretches with the world.
  (Not the same per distance.)
- W5 **The continent's climate** (asked after the first layout draft, whose "southern-hemisphere" reading didn't hold: a
  tropical Jungle in the temperate north and a cold fog forest at the hot southern tip): a cold north and a hot south.
  The Verdigris Jungle moves south of Gloamfen, onto the wet west coast beside the deserts behind a rain-shadow ridge,
  its one road still only to Gloamfen (leaving it southward now); Duskpine becomes a cold highland plateau that the
  Ancient Battlefield climbs to from the Bloodstone coast. The road network and level order are unchanged. (Not the
  first draft kept as it was.)
- W6 **The layout:** draft 2 approved as drawn (2026-11-06): the regions whole at 1.4× on their roads' compass (the
  Verdigris Jungle turned round and placed south of Gloamfen, whose road to it now leaves southward from Reedcross),
  joined by border strips about 22 km wide; the Western Stoneveil spurs, the Rainwall, the Verdigris Range, the Glass
  Escarpment and the Stoneveil's cliffs seal the neighbours no road joins; the Western and Eastern Gulfs; no new areas.
  The picture and table are made by `claude-work/continent/draft.py` in the cloud session.
- W7 **The caravan's fare:** 2 silver per km of road between the two castle cities (neighbours, 120–230 km apart, cost
  240–460 silver; Alderkeep–Lakespire 870; Alderkeep–Ravenwatch about 2,450; the longest, Westport–Ravenwatch, about
  3,070). (Not 1 or 3 silver per km.)
- W8 **The caravan's time:** three times walking pace on roads, 21 km/h of road (neighbours 6–11 hours,
  Alderkeep–Ravenwatch about 2.4 days). (Not twice walking pace, the recommendation, nor walking pace.)
- W9 **The horse carriage's price:** 50,000 silver (5 platinum) at the General Store, bought once. (Not 25,000 or
  100,000.)
- W10 **Where the carriage can't go:** every road but the steep mountain roads of High Stoneveil and the Summit; off-road
  only open land (plains, hills, downs, steppe, flats, beaches, fields), never forest, jungle, marsh or bog, dunes, rock or
  cliffs, lava or rivers; it stays on the mainland when you sail to Cinder Isle. (Not roads only, not nearly anywhere.)
- W11 **The boat's time:** 12.6 hours (today's 9 ×1.4, like every trip, W3). (Not today's 9 hours.)
- W12 **Regions never entered:** under fog until first entered: the coastline and the regions you have entered show; an
  unentered region shows no towns, roads or names. (Not the whole continent visible from the start.)
- W13 **How far a click takes you:** to any town or site you know, walking along the roads across regions without
  stopping (encounters on the way as usual); the numbered destinations list the current region's places and its roads
  out. (Not the current region only.)
- W14 **Lengths:** the boat animation about 5 seconds; a caravan trip's 4 seconds for neighbours up to 8 for the longest;
  the music crossfades over 4 seconds at a region border. (Not all about 3 seconds, not all about 10.)
- W15 **Saves from before task 8:** everything open: the whole continent counts as entered (no fog) and every castle
  city's caravan as unlocked. (Not only where the player stands, the recommendation; not guessed from their level.)
- W16 **Where the caravan is offered:** a Caravan button among a castle city's service buttons under the map (beside the
  General Store and Travel by boat); it opens the list of the player's other unlocked castle cities with each fare and
  time, and a preview of the route on the map. (Not a tab of the General Store.)
- W17 **A natural continent** (asked after the user saw the first renders, 2026-11-06: "the continent seems very blocky
  … i want a natural looking continent"): one irregular, noise-shaped coastline (capes, bays) and irregular mountain
  ranges between the neighbours no road joins, in place of the regions' rectangles; the walkable land follows that
  outline both ways: in places it reaches past a region's old edge (wild ground with that edge's terrain, danger and
  encounters), elsewhere the sea or the mountains bite in. Roads, settlements, sites and the ground near them are never
  cut. (Not "bite in only", the recommendation; not the looks only with the old rectangles walkable.)
- W18 **How far the natural edge moves:** up to about 30 km (400 continent units) from a region's old straight edge, in
  or out. (Not about 15 km, the recommendation, nor about 7 km.)
- W19 **The arms and bays** (asked after the user reviewed the natural shape, 2026-11-06: "the deep desert and the
  Duskpine Forest with the Ancient Battlefield stick out way too much … you can fill out some ocean area with land to
  connect the old areas better … Or you could restructure the continent better"): restructure first (Duskpine and the
  Battlefield fold up into the bay below the Jungle, the Deep Desert tucks in; roads re-routed, every connection kept),
  and a new, fully built region (its own terrain, enemies, level band, connections) wherever a big gap still remains;
  drawn as a layout draft for review before it is built. (Not new regions with today's layout, not restructuring only.)
- W20 **Impassable rock** (the user's own answer): "Dont force-seperate regions. Just place one rocky terrain as a new
  passable region and thats it": no impassable rock parts any two regions any more (this replaces W17's mountain core
  between neighbours no road joins); the continent's only rocky terrain is one new region, which can be walked. (Not
  thin ranges only where needed, the recommendation; not water between them; not today's ranges without their bites.)
- W21 **Cinder Isle:** about 250 km offshore; the boat keeps its 12.6 hours (W11). (Not about 150 km, the
  recommendation, nor about 100 km.)
- W22 **Draft 3's review** (2026-11-07; draft 3 placed Duskpine north of the Battlefield, the Deep Desert up beside
  Saffron, three new regions: rocky highlands south of the Alder Vale, an east-coast steppe, a west-coast delta): not
  approved as drawn. The user's changes: the Stoneveil Summit must not look cut off from the High Stoneveil (one
  mountain); Cinder Isle further south, about level with the Verdant Reach; the Sunward Coast joined to the mainland; the
  water north-west of Mirrormere (it read as a second, bigger lake beside the basin's own) filled with land to the Marsh
  by enlarging Gloamfen, the Jungle and Stormwake; the Crimson Divide joined to the Saffron Expanse by land by enlarging
  the Expanse. So: regions grow into the ground between them (no sea or rock between neighbours; capes and bays only on
  the outer coast). Drawn as draft 4.
- W23 **Keeping low levels out where regions touch:** no barrier and no prompt; "the current recommended level should be
  displayed in the map view, that is warning enough": the map's header names the region you stand in and its levels
  ("STORMWAKE HILLS · LEVEL 15–35") and changes as you cross. (Not a warning the first time you step into a region 10+
  levels above you, the recommendation; not a warning every time.)
- W24 **Draft 4's review** (2026-11-07; draft 4: draft 3 with W22's changes, the rocky highlands moved east of the Alder
  Vale to join the Sunward Coast to the mainland, the steppe south of the Alder Vale, the Deep Desert a little further
  up, Cinder Isle level with the Verdant Reach): too smooth; the coasts of draft 3 were better. Kept from draft 3: an
  inland water between the Alder Vale and the highlands, one between Duskpine and the Crimson Divide, and the Deep
  Desert's little island. Drawn as draft 5.
- W25 **Draft 5's review** (2026-11-07): the Deep Desert's island must look as it did in draft 3, and the water between
  Duskpine and the Crimson Divide be as large as it was there. Drawn as draft 6 (draft 3's coast taken over at both
  places).
- W26 **The layout:** draft 6 approved (2026-11-07, after its legend was made smaller and moved to the bottom right):
  `Docs/Port-Tasks/8_Map_Rework/` (the picture, the scripts that make it, every region's place in continent units).
- W27 **The three new regions** (the rocky highlands, the steppe, the west-coast delta): "they will be empty for now,
  because everything for these regions will be done during the port": in the old game they are only ground on the
  continent; their names, identity, terrain, enemies, level bands, towns and connections are made in the port. The user
  asked to document this and to keep draft 6 as the reference for the port's visual redesign of the map (kept in
  `Docs/Port-Tasks/8_Map_Rework/`, pointed to from `Docs/Port-Tasks/README.md`).
- W28 **Walking the empty regions in the old game:** their ground can be walked like any other, with no encounters,
  towns or quests; the map's header reads "Uncharted land" with no level range; the music of the region you came from
  keeps playing; they are fogged until first entered like every region (W12). (Not closed until the port; not the
  nearest old region's wild ground with its enemies.)
- W29 **How the empty regions look on the old game's map:** blank parchment marked "Uncharted", so they read as
  unfinished. (Not plain placeholder ground in fitting colours, the recommendation.)
- W30 **Long walks across open land** (asked when W20 let the planner cut across country between regions: Alderkeep to
  Lakespire became a straight 284 km through the empty steppe instead of 432 km of road): the fastest way, but off the
  roads only through regions already entered; through any other region a click follows the roads (leaving them only in
  the regions where the trip starts and ends). Refines W13. (Not always along the roads, the recommendation; not the
  fastest way across any land.)
- W31 **The boat trip** (about 5 seconds, W14): on the map itself: the camera pulls out to show both coasts, a small boat
  leaves Seabridge and sails across the real sea to Emberhaven while the waves drift and the clock runs on 12.6 hours,
  then the camera settles on the island; Esc or a click skips to the end. (Not a separate scene card.)
- W32 **The mountain's height on the map:** the height rises smoothly as you go north through the Foothills, the High
  Stoneveil and the Summit; from the High Stoneveil on, everything lower than you (the Foothills, the Alder Vale and
  beyond) fades under a soft fog that thickens as you climb; on the Summit slow-drifting cloud banks lie below and around
  you; a wide clear circle round you, and markers and towns always stay readable. (Not a ring of fog only near you; not
  just dimming the lowlands.)
- W33 **The carriage's ground where W10 left it open:** open sand that is not dunes (the Deep Desert's Outer Wastes, the
  Crimson Divide's Open Desert, the Bloodstone Coast's Sanguine Wastes and Blood Coast) and the uncharted land may be
  crossed; the Mountainfoot, Stormcrest, Floodplain and Desert Fringe, and all of the Ancient Battlefield off its roads,
  may not. (Not hills and edges, the recommendation; not the Battlefield's open ground.)
- W34 **Planning with the carriage on:** a click plans a way the carriage can drive (roads and its open land) and says
  so if there is none; the carriage switches itself off only when you steer it into rough ground yourself. (Not
  planning as on foot and switching off on the way.)
- W35 **Where the carriage is after a journey:** it comes along with the caravan; by boat it stays at Seabridge (W10)
  and is there again when you sail back. (Not left where you boarded the caravan.)

**Decisions for task 7, New Game Plus: Limitless, Exotic and Exium (2026-11-06, a cloud session; the user asked for task 7
after task 5 was merged, while M11's engine work goes on on the PC; the task is `Docs/Port-Tasks/7_New_Game_Plus.txt`).**
Asked before any code, four at a time:
- L1 **Where and art:** in the old game like tasks 1–6, with placeholder looks from the existing kits (Winged Hussar with a
  simple winged crossguard, as the task asks); the green and purple wave is real CSS; all listed for the port's remake.
  (Not finished art, not only noted for the port.)
- L2 **Turning Limitless off** (section 3.1 says both "set back to 100" and "do not reset to 100"): while it's off you are
  Level 100 with your Level-100 stats; your Limitless level, the stat points gained above 100 and your EXP toward the
  next level are kept aside and all come back when it's turned on again. (Not keeping the level and stats, frozen.)
- L3 **Enemy scaling:** per level of difference from yours, +1 to each of the enemy's attributes; the 5 free points a
  hero gets per level are not applied. (The user's own answer; not hero-like growth with the points, not proportional,
  not only upward.)
- L4 **Companions:** like you: up to Level 200 while Limitless is on, back to their Level-100 values while it's off.
- L5 **Scaling direction:** only up: enemies below your level rise to it (+1 per attribute per level); enemies above it
  keep their own level and stats. (Not both ways.)
- L6 **Bosses' Level-100 classes:** I draft, for each boss whose class levels add up to less than 100, the classes that
  fit its role and mechanics up to 100 levels, show the list, and build after the user's approval. (Not an automatic
  rule.)
- L7 **The +25%:** the eight attributes ×1.25, once at battle start like Empowered and Sparkling; HP, Armor, Evasion and
  damage follow from them. (Not Armor and Evasion ×1.25 on top.)
- L8 **Masterwork drops ×2:** every masterwork in an enemy's drop table ×2 before the Luck bonus, and Sparkling's two rolls
  too (70% → 100%, 5% → 10%). (Not drop tables only; not the Luck bonus too.)
- L9 **Gear above Level 100:** past Level 100 forged weapons and armor keep rising at the average pace of Levels 1–100
  (a lance, 12 power at Level 1 and 140 at 100, reaches 204 at 150 and 268 at 200; their scaling ratios likewise). (Not
  half or a quarter of that pace.)
- L10 **That gear while Limitless is off:** turning Limitless off takes anything above Level 100 off (into the pack), and
  it can't be worn until Limitless is on again. (Not left on, greyed and inactive.)
- L11 **Exium:** Mythilium's material values +3 each: +8% final power, +8 Accuracy, +8 Crit Rating and +8% armor pierce
  per part (16 on the main part). (Not ×1.03.)
- L12 **Exotic level:** forged at your level when they drop (up to 200), like masterwork drops. (Not always Level 200.)
- L13 **Exotics while Limitless is off:** taken off like other gear above Level 100 (L10); one at Level 100 or below stays
  on (L25: active, not greyed). (Not every Exotic kept on and greyed.)
- L14 **Winged Hussar's damage:** +1% damage per 4 Evasion (with its own +15% Evasion counted), a configurable number.
  (Not 25% or 40% of Evasion added to base power.)
- L15 **Anatemis's Level-200 reward:** from all five Exotics (section 8), armor and shield included. (Not weapons only,
  as section 10 says.)
- L16 **Item types:** Tough-Out is a Hearthforge tower shield, Connected Balancer a Boreal Bolt brigandine. (Not a kite
  shield and scale armor, not a buckler and leather armor.)
- L17 **Old saves:** every old save starts locked, also one that beat Anatemis before; beating her again (a rematch)
  unlocks it. (Not unlocked on load.)
- L18 **EXP at Level 100:** none is gained at Level 100 without Limitless on (also while it's still locked); EXP an old
  save banked at Level 100 is cleared when it loads. (Not keeping the old pile.)
- L19 **Connected Balancer's allies:** every living ally on the wearer's side, summons included. (Not heroes only.)
- L20 **In battle:** Limitless cannot be turned off during a battle (the user's own answer), nor on (L21): the button is
  disabled in battle, so every battle runs with one Limitless state throughout.
- L21 **Turning it on in battle:** no, only between battles. (Not from the next battle, not at once.)
- L22 **Delivery:** one pull request at the end; the only stop on the way is the bosses' class draft (L6). (Not two pull
  requests.)
Asked while building the Exotics (2026-11-06):
- L23 **Cherubim's +12% per rune:** +12% final power and +12 points of armor pierce per attached rune (four runes: +48
  and +48), part of the weapon's own totals like any rune's. (Not ×1.12 of the current values.)
- L24 **Elemental runes on Cherubim:** Holy is its base element; an elemental rune mixes in its own element at 50%, as on
  every other weapon. (Not Holy only.)
- L25 **Exotics at Level 100 or below while Limitless is off** (the user's own answer; replaces L13's "greyed and
  inactive"): they stay active, worn or put on, like any other gear; the rule that a piece can't be worn while Limitless
  is off applies only to pieces of Level 101 and above.
- L26 **Fletcher's armor break** (the user's own answer): it stacks: every hit adds its own −20% Armor (−40% on a
  critical hit) for 1 turn. (Not one renewed effect per wielder, not the latest replacing it.)
- L27 **Gear above Level 100 while Limitless is off** (the user's own answer): any such piece, Exotic or not, has a red
  border and the note "Level N required" (N its level) in the pack and item panels. (Not greyed.)
- L28 **Exotic weapons' other parts:** Exium a quarter of the time, otherwise any fitting material; the main part is
  always Exium. (Not Mythilium as on masterworks, not all Exium.)
The bosses' class draft (L6), reviewed 2026-11-06:
- L29 **The draft:** approved as drafted: the eleven bosses' `BOSS_CLASSES` in `../old-game/scripts/limitless-engine.js`,
  each at exactly 100 class levels, none over its class's maximum, no hero, raid-boss or item-locked class.
- L30 **One strike a turn:** a boss's damaging skill (Final Blow, Worldshaker, Chain Overload, Pestilent Cloud, Psychic
  Lance, Rampage and any other) uses up its one strike that turn, like an attack or a spell. (Not on top of it.)
- L31 **Burst and gamble skills** (Arcane Chorus, Arcane Echo, Doubled Spell, Wild Thesis, Magnum Opus, All or Nothing,
  Champion's Challenge): bosses may use them; they are not added to the bosses' don't-use lists. (Not kept from them.)
- L32 **Guard-only levels** (Bulwark 2/4/6, General 2, Strategist 4) on bosses that never Guard: kept; they count toward
  the 100. (Not swapped for other classes.)
Asked after the regression run (2026-11-06):
- L33 **The victory screen's EXP at your level cap** (Level 100 without Limitless, 200 with it), where you gain none
  (L18): it reads 0 EXP; companions below their cap still gain the battle's EXP. (Not the number with a note, not left
  showing the battle's EXP.)

**Decisions for task 15, Weather (2026-11-20, a cloud session; the user asked for it that day, "I want to add a dynamic
weather- and environment system that affects both travel (visibility decreases during rain/fog, slower travel during
snow) and combat (rain powers up water spells and weakens fire or desert heat powers up fire spells and weakens ice).
Would this be easily possible and if so, how?"; the task is `Docs/Port-Tasks/15_Weather.txt`, the approved list
`Docs/Port-Tasks/15_Weather/weather-list.md`).** Asked with the question tool after a look at what the old game has:
fixed weather only (Stormwake always rains, thunder from 18:00 to 06:00, `map.js` `renderClock`; the battle biomes'
fixed rain, snow, sand, embers and mist, `battle-scenery.js`), and the battle spell Control Weather (task 12 keeps it:
Torrential Rain, Blizzard, Drought, Sunny Day, Thunderstorm for 15 turns, `combat.js` `applyWeather`, `objects/spells.json`;
`12_Spell_Rework/Batch-05-Wind.md`). Built during the port, nothing in the old game.
- WX1 **Where it goes:** (a) a new port task, 15, designed with the user and built where its parts live: the world's
  weather, its fronts, the travel effects and the map's looks in GM4; the battle effects and a battle starting in the
  current weather in GM5; Control Weather offering the set in GM7; the stages showing it in GM10; its numbers in GM17's
  balance pass (`Docs/Game-Plan.md`, GP-10). (Not (b) a milestone of its own after GM10; not (c) after the port.)
- WX2 **How the weather is decided:** (a) a climate per region (which events, how often), changing every few game
  hours, rolled from the save's seed so a reload changes nothing, shown in the map's header; WX9 makes it fronts. (Not
  (b) per zone; not (c) one fixed weather per region.)
- WX3 **Visibility, not the recommendation: looks only.** Rain and fog are shown on the map and change nothing in play.
  (Not less warning before a fight, the recommendation; not shorter sight on the map; not more ambushes.)
- WX4 **The natural weather and Control Weather:** (a) one shared set: a battle starts in the weather where it starts,
  using the same weather definitions as Control Weather, retuned to the user's rules (rain powers up water and weakens
  fire, heat powers up fire and weakens ice, and so on); the spell overrides it for its 15 turns, then the natural
  weather returns. This changes task 12's "Control Weather stays as it is" (its five definitions are retuned and it
  offers every event of the list, WX6; noted in `Batch-05-Wind.md`). (Not (b) a milder natural set beside the spell's;
  not (c) the two separate and stacking.)
- WX5 **What slows travel, not the recommendation: snow, sand and heavy rain**: Snowfall and Blizzard (Blizzard more),
  Sandstorm, and Torrential Rain and Thunderstorm off the roads (mud); the amounts drafted and approved. (Not snow and
  sandstorms only, the recommendation; not snow only.)
- WX6 **Which weathers exist, the user's own answer:** "The spells five, plus make a short list of all possible weather
  events that can occur. I'll look it over and approve it." Every event can occur naturally and be cast with Control
  Weather (WX4).
- WX7 **The list, approved after two drafts:** draft 1 (13 events); the user: "Can you make a proper list, its hard to
  read the answers list" (so drafts are documents from then on), then "Can you add some more weather phenomena? Also,
  make Ashfall also rarely possible on coast regions facing Cinder Isle"; draft 2 (26 events), approved "except 14, 16
  and 18 and 21" (Heatwave, Sleet, Heat Haze, Grave Mist) with "Change Mana Storm to be a rare weather event that can
  appear anywhere. Chance Eruption to Heavy Ash, an even rarer version of Ashfall that blankets a huge area around
  cinder isle"; the result, 22 events, approved with Heavy Ash read as Ashfall stronger, no effect on travel, the regions
  it reaches drafted with the climates. The battle effects are directions; their numbers, the climates and the travel
  amounts are drafted and approved when the task is built.
- WX8 **The user's word on how weather behaves** (said with WX7's approval): "i want weather to behave properly. For
  example, if a region has Torrential Rain, make it so it travels in a realistic direction and becomes Light Rain. I want
  this behaviour for all weather events where it makes sense."
- WX9 **Moving weather:** (a) weather fronts on the map: fronts form from each region's climate and drift across the
  continent with a prevailing wind, weakening over time (Torrential Rain to Light Rain to Overcast; Blizzard to
  Snowfall; Heavy Ash to Ashfall), changed by mountains (rain turning to snow on the Stoneveil heights); a front can
  cover part of a region, the 3D map shows it moving, and a battle takes the weather where it starts; seeded. Which
  events move (the local ones such as Abyssal Gloom, Marsh Miasma or the night skies need not) and each one's easing
  are drafted and approved. (Not (b) region by region, one weather per region stepping along a chain and passing to
  the downwind neighbour.)
- WX10 **Control Weather expanded to the new system** (the user: "Make a note that Control Weather should be expanded to
  encompass the new system"; then the question tool): (a) battle and the map: in battle as WX4 has it (every event of
  the list, retuned, overriding the natural weather for 15 turns), and castable outside battle on the map, setting the
  weather around the hero for a few game hours (a blizzard cleared to travel faster), after which the natural fronts
  take over again; how long and how far it reaches are drafted and approved with GM7. (Not (b) also pushing or steering
  fronts; not (c) battle only.)
- WX11 **Three new classes for the weather** (the user, 2026-11-20: "i want to add 3 new classes which are to be designed
  and implemented along all other classes"), the user's identities word for word: **Forecast**, "a travel based class
  that predicts weather and reduces the debuffs suffered from weather events"; **Cloudstrider**, "a mage based class
  that enhances spells further depending on weather"; **Natural Disaster**, "a direct upgrade to Cloudstrider that
  requires some sort of nature-element based requirements". Asked: **designed at GM8's start, not the
  recommendation** (their levels, requirements, rarity and features asked then, under task 10's rules, and added to the
  end of the class drafts, 259 classes, 255 for players; not designed now like task 14's two, the recommendation); built
  in GM8 with every other class. **Natural Disaster's requirement:** Cloudstrider at its top level and levels in
  Botanomancer, the Nature mage (how many asked at GM8's start). (Not Nature spells known, the recommendation; not
  spells across the weather's elements.) In `Docs/Game-Plan.md` as GM8-4.
- WX12 **The weather's buffs and debuffs are examples** (the user, 2026-11-20): "Also note down that the current weather
  buffs and debuffs are only example-buffs. I want them to be properly designed when weather is implemented." The
  battle effects in `weather-list.md` (and the old Control Weather's five, which WX4 retunes) are not a design: what
  each event does in battle is designed properly when the weather is built (GM5; Control Weather in GM7), asked and
  approved then. WX7's list stands for the events and the travel effects (WX5); where they occur, see WX13.
- WX13 **The locations are examples too** (the user, 2026-11-20: "Do the same for the locations"): where each event
  occurs in `weather-list.md` is an example; each region's climate (which events, how often, by time of day) is
  designed properly when the weather is built (GM4), asked and approved then.
- WX14 **Heavy Rain added** (the user, 2026-11-20: "add a new weather event called Heavy Rain, which is a step above
  Light Rain but below Torrential Rain"): 23 events; Torrential Rain eases through Heavy Rain to Light Rain (WX9). Asked:
  (a) it slows travel a little off the roads, less than Torrential Rain (WX5's heavy rain), Light Rain still not. (Not
  (b) no effect on travel.)
- WX15 **Stormwake Hills always rains** (the user, 2026-11-20, after asking which region always rains in the old game:
  only Stormwake, `weather: "rainstorm"`, "Rain" by day and "Thunderstorm" from 18:00 to 06:00): "Stormwake Hills should
  always have at least one kind of rain, with the minimum being Light Rain. During night, the rain intensifies one
  level, with the cap being Thunderstorm." So its weather is always one of the rains, in order Light Rain, Heavy Rain,
  Torrential Rain, Thunderstorm; whatever its climate or a front brings, at least Light Rain; at night (the old game's
  18:00–06:00; the user, 2026-12-22, GM4-24: 20:00–05:00, while the map says "Night") one level heavier, never past
  Thunderstorm. A fixed rule beside WX13's example locations. Asked: **Control Weather overrides it, not the
  recommendation**: cast on the map in Stormwake it sets any weather for its few hours, clear skies too, and the rain
  returns afterwards. (Not the spell choosing only among the rains there, the recommendation.)
- WX16 **Bosses that influence the weather** (the user, 2026-11-20): "some bosses (Like Tankina with the Storm mechanic
  or Leila with the seasons mechanic) directly influence weather/environment. Make a note during the boss port that
  bosses with similar mechanic than can or could influence weather should be touched upon to integrate it." ("Leila" is
  Juila, the Grand Forest Matriarch, whose cycle of seasons it is; task 7's names, 2026-11-05.) When a boss is ported
  (GM13, GM14, GM16), every boss whose mechanic does or could touch the weather or the environment is looked at and its
  mechanic integrated with task 15's weather, each such integration asked and approved then. Today's candidates, for
  that look and nothing decided: Tankina's gathering storm (GM13), Juila's seasons (GM14), and possibly Ornn's eruption
  at the volcano (GM13; Heavy Ash and Ashfall), the Deep Sea King, Gaian, Avatar of the Land, Anatemis's Sunfall (GM14),
  and task 14's dungeon bosses (GM16).
- WX17 **Which battles take the world's weather** (raised by the review of 2026-11-20; the question tool): (a) outdoors
  only: a battle in the open takes the weather where it starts; a battle indoors or underground (a dungeon's interior,
  Hearth Home's forge) has no weather unless its dungeon or boss gives its own; each dungeon's and site's case listed
  and approved when GM13 and GM16 build them; Control Weather still works in every battle. (Not (b) every battle taking
  its region's weather; not (c) each place decided later with nothing assumed.)

**Decisions for task 14, Dungeons (2026-11-12, a cloud session; the task is `Docs/Port-Tasks/14_Dungeons.txt`).**
Asked after reading the task, the earlier tasks' decisions and the old game's systems it touches (below). The port
builds the task from its text and these answers; where an answer leaves something to a draft at port time, it says so.
- DG1 **Task 14 is built during the port itself** (the user: "I dont want you to do the task, i want this done during
  the port itself (Please document that fact). I want you do ask me all design questions needed and document them as
  well"): nothing in the old game, nothing built or drafted now; every design question is asked now and its answer
  recorded here. (Not in the old game, as tasks 1–9 were; not drafts now, as tasks 10, 12 and 13 were.)
- Given before (not asked again): Limitless scales the dungeon enemies as it does every enemy (the user, 2026-11-05,
  `Docs/Port-Tasks/README.md`, "The order"); task 14's two classes bring the classes players can acquire to 252 (the
  same day; NC2); task 13's classes were kept clear of the Dungeon Delver and the Throwing Specialist (NC2,
  `13_New_classes/New-Classes-Draft.md`); the port doesn't import the old game's saves (2026-10-16, `Docs/Assets.md`),
  so moving Saffron and Ool concerns only the port's own saves.

What the old game has for task 14 and what it lacks (checked 2026-11-12, `../old-game/`; the port starts from it):
- **No dungeons, no battles in stages:** `finish` ends the whole battle (`scripts/combat.js`). A defeat costs nothing
  today: `returnDefeatedPartyToTown` (`combat.js`) moves the party to the nearest settlement (along the regions'
  `safeRetreatRegionId`), HP stays at 0 until a paid Rest or potions; no money or item is lost anywhere in the game.
- **Camping Supplies exist** (`objects/consumables.json`, common, 80 silver, `mapAction: "camp"`): on the map, 8 hours,
  full HP and Mana for the player and every companion (`camp` in `scripts/map.js`, `Companions.restoreAll`); a class
  chance to keep them (`campingSupplyRetentionChance`: Traveler, Pilgrim, Cartographer); the Scavenger's Field Scrounge
  and Salvage Sense make them. Not usable in battle.
- **The party:** the player and up to 3 companions, each with their own HP, Mana, AP, inventory and gear; companions are
  player-controlled in battle. Inventories are arrays of item ids, one entry per copy; equipped gear stays in the array
  (`equipment` maps slot → id). The five key items (`objects/key-items.json`) are the only items marked as never sold.
- **Consumables** have a rarity (common to legendary) and a `priceSilver`; 71 today (Camping Supplies, 8 traps, 10
  Health and Mana Potions, 40 alchemy potions, 12 thrown poisons). An item costs 1 AP and doesn't end the turn; its
  target is one enemy (`target`), an ally or self, or all enemies (`all-enemies`); a failed check before spending keeps
  it, a used one is gone whatever its roll (retention chances aside). Thrown poisons never roll to hit; bosses (`unique`)
  take them at half strength (`AlchemyRules.halved`). Traps fire when an enemy attacks.
- **Stun:** `{type: "stun"}` for 1 turn, a new one replaces the old (no stacking); resisted only by debuff or control
  immunity (potions, a race, the Stonebreaker); **bosses have no stun resistance or immunity.** Timed effects count the
  recipient's own turns and end when its next turn starts (turn order by Speed, no rounds); the same source refreshes,
  different sources add up. Status icons (stun, mark, debuff, buff…) with turns left, and a combat log, exist.
- **Hit chance:** Accuracy / (Accuracy + Evasion); marks and Blinding Powder change Accuracy by a percentage. Spells
  always hit unless a spell miss chance applies (`spellMissChanceAgainst`: the caster's `spell-miss-chance`, the
  target's `incoming-spell-miss-chance`); spells' effects say whether they are single-target or all enemies.
- **Escape:** Run, 1 AP, max(5, 50 + 0.5·Speed + 0.2·Luck − 0.4·the fastest enemy's Speed) (`combat-engine.js`); no
  block for bosses; on the map a +25 bonus before a battle. No item escapes, teleports or skips encounters.
- **General Store:** random stock only, a rarity-weighted pick by the player's level band from 9 items (Camping
  Supplies and the 8 traps), 3–6 of each in castle cities, 2–4 in towns, restocked every 6 game hours; Camping
  Supplies can be sold out. (The Apothecary's standing potions are always in stock.)
- **Great Hunts** (`greatHunts` in `scripts/guild.js`): ten, one random eligible hunt added to each daily board, never
  offered again once completed (rematch markers instead). Saffron (Level 66, Deep Desert, the Pyramid Sanctum, with his
  three Great Devil Servants) and Ool (Level 78, offered at Ravenwatch, fought in the Ancient Battlefield's Mass Graves,
  with his Legionnaires and Phylactery) are among them. Task 3's Ornn is the precedent for taking a boss out of the
  hunts (R14, R15: `RETIRED_HUNTS`, an active hunt withdrawn with a note, rematch markers dropped; fought at a site).
  Guild quests have no failed state (giving up empties the slot); one standard quest and one Great Hunt at a time.
- **Map sites** (the Church of Talos, the Institute of Magic, Hearth Home): a point with a radius in the region data,
  safe, their own button; a site boss starts without the escape prompt and never rolls Sparkling.
- **Enemies the dungeons name:** none of the eight new bosses exists (Hobgoblin Leader, Deep Sea Apparition, Imp Lord
  Ru'manon, Goblin Paladin, Great Mountain Mole, Goblin King, Goblin Champion, Void Lord Firadialin). Goblins go up to
  Level 17 (Goblin Warlord); Water and Earth Elementals are Level 25 (water spirits 3–17, Greater Earth Spirit 18);
  impids (a race of its own) and demons: Lesser Imp 1, Void Imp 12 and Void Stalker 16 (summons), Ji'ruan 18 (demon),
  Abyssal Imp 46, Rift Fiend 50, Abyss Witch 54; the only devils are Saffron and his Servants (56); undead: Tomb Guardian
  50, Dust Revenant 52, Sand Wraith 47, Gravebound Legionnaire 68, Duskpine Wraith 69 (Thrall and Hulk are summons).
- **Bosses** are `unique` enemies with `maxHpPercent`, an `aiProfile`, an intro (`boss-intros.js`) and a music theme;
  balanced by simulation (Ji'ruan and Zik Lun about 90% for a prepared party; Saffron and Ool about 20% for a prepared
  party three levels above them; `../old-game/Docs/Notes.md`). Masterworks drop from bosses at about 5–12%; the five
  Exotics at 4–5% from named bosses, only with Limitless on, never doubled.
- Task 13's Huntmaster needs 5 completed Great Hunts; with Saffron and Ool gone (and Ornn before them), eight remain.

The questions (2026-11-12, four at a time, the recommended option first):
- DG2 **How far the questions go now:** every rule and main choice now (places, themes, level ranges, what kind each
  thing is); the names, numbers, boss mechanics, item effects and the classes' features are drafted at port time and
  approved by the user then. (Not everything by questions now; not one-line outlines now.)
- DG3 **The two classes follow task 10's rules** (C21, C28: one passive and one skill, the last level giving one of
  them; within a turn's 5 AP; a rarity colour), designed at port time as task 13's were (identity, levels,
  requirements and rarity in one draft, then the features; NC4) and added to task 10's drafts. The Dungeon Delver has
  exactly 5 levels (the task); the Throwing Specialist's count is set in its draft. (Not both fixed at 5; not outside
  task 10's rules.)
- DG4 **The Throwing Specialist's "throwing items" are the eleven new ones and task 9's twelve thrown poisons**, so its
  bonuses reach the poisons too and it shares them with the Poisoner (task 10's class, which throws them; the two
  drafts are kept apart at port time). Traps are not throwing items. (Not the eleven alone, the recommendation; not
  traps too.)
- DG5 **The nine named dungeons' places** (each in a region whose zone level and theme fit; the exact spot on the
  port's 3D map at port time):

  | Dungeon (levels) | Region, zone (the zone's levels) |
  |---|---|
  | Goblin Cave (4–8) | Alder Vale, Forest (5–11), goblin land |
  | River Portal (10–14) | Stoneveil Foothills, River (12–17) |
  | Abandoned City (20–24) | Mirrormere Basin, Lake Shore (20–26) |
  | Ruined Castle (25–30) | Stormwake Hills, Thunder Hills (23–29) |
  | Mountain Portal (38–40) | Cinder Isle, Lava Fields (36–39): the volcano, home of the Earth Elementals |
  | Ancient Prison Ruin (42–46) | Crimson Divide, Sunscorched Escarpment (44–47) |
  | Great Void Rift (62–68) | Bloodstone Coast, Giant Rock Spires (62–67) |
  | Ancient Pyramid (65–70) | Deep Desert, Pyramid Sanctum (Saffron's place today) |
  | Shattered Castle (74–78) | Ancient Battlefield, Silent Westfield (72–75), beside the Mass Graves (Ool's place today) |

  (Not each asked one by one; not left to port time.)
- DG6 **Entry needs nothing:** any party can enter at any level; the warning before entry shows the recommended level
  range and says plainly when the player's level is below it. (Not the range's lowest level; not 5 below it.)
- DG7 **Stage battles from designed pools:** each stage has a few designed enemy groups, one drawn at random on each
  run, so replays differ; later stages have harder groups, with Empowered enemies (the game's ×1.3 kind) as their
  elites. The pools are drafted per dungeon at port time. (Not one fixed group per stage; not groups drawn at random
  from the dungeon's enemy list.)
- DG8 **Enemy levels rise by stage:** the regular enemies are at the range's lowest level in stage 1 and at its highest
  in the last stage before the boss; the boss is at the top. With Limitless on they rise to the player's level as every
  enemy does (task 7). (Not the player's level held inside the range, as the map's zones do.)
- DG9 **The enemy types:** each dungeon gets types of its own (dungeon-only, drafted at port time with the general
  enemy revamp), and existing types join where their level fits. (Not only new types; not mostly existing ones raised.)
- DG10 **Between stages** the player can do everything they can outside a battle except travel, towns and shops:
  potions, gear, inventory, the character sheet, Camping Supplies, items such as the Emergency Rope. (Not only Camping
  Supplies and potions.)
- DG11 **Camping Supplies in a dungeon:** at most one after each cleared stage; it restores 20% of maximum HP and Mana to
  every party member, fallen companions too (as camping on the map raises them; a race that can't heal stays as camping
  treats it); the class chances to keep them (Traveler, Pilgrim, Cartographer and the reworked classes') apply. (Not any
  number per stage; not without the keep chances.)
- DG12 **Time passes inside a dungeon:** each stage and each use of Camping Supplies takes a set time, the amounts set at
  port time, so the day's guild boards, the shops' restock, night-time things (the Moonfang) and once-a-day skills go
  on. (Not a stopped clock.)
- DG13 **Fleeing:** the party can Run from any dungeon battle, the boss's too, as the game allows today; it is back on
  the dungeon's overview with the stage not cleared, fights it again with a newly drawn group, and has no Camping
  Supplies until it clears it. (Not regular stages only; not never.)
- DG14 **The items a defeat can take:** every unequipped item of the player and the companions, except key items and
  the items an active guild quest needs (a Collect quest's ingredients); favourites can be lost. Equipped gear is never
  taken. (Not favourites kept safe; not only consumables and materials.)
- DG15 **Counting and rounding the losses:** each copy is one item; the share (50% or 10%) of the eligible count is
  rounded down and the items are picked at random; money loses the share (75% or 35%) of the purse's whole value
  (silver, gold and platinum together), rounded down to whole silver. A summary after the defeat lists the money and
  every item lost. (Not rounded up; not by stack.)
- DG16 **A defeat with an active Delve quest:** the party wakes in the settlement nearest the dungeon (the defeat
  rule's own pick, `returnDefeatedPartyToTown`), at 1% HP and 0% Mana; the Delve ends as failed with a note, no reward
  and no further cost. (Not the town whose guild gave it; no Reputation lost.)
- DG17 **Replays have no limit:** a dungeon can be entered again right after it is finished, as often as the player
  likes. (Not once a day.)
- DG18 **How Delves appear:** like the Great Hunt slot, each daily board has a chance (set at port time) to add one
  Delve, drawn from the dungeons whose lowest level the player has reached, on top of the board's normal count; so
  reaching the level makes it possible, never certain. (Not one of the shuffled types; not a roll per dungeon.)
- DG19 **Where Delves are offered:** the guilds of the dungeon's region, as Great Hunts are offered by region (a nearby
  guild stands in where the region has none, as Ravenwatch does for Ool). (Not any guild; not castle cities only.)
- DG20 **A Delve pays like a Great Hunt:** ×2.4 silver and 3× Reputation, at the dungeon's top level, on top of the
  dungeon's own rewards. (Not more; not less.)
- DG21 **A Delve takes the standard quest's slot and can be offered again** (the user's own answer: "It takes the
  standart quest slot and the quest can appear again"): holding a Delve means holding no other standard quest (Hunt,
  Cull, Deliver, Search, Escort, Travel, Collect), the Great Hunt slot stays free; a dungeon's Delve can come back on the
  boards after it is completed. (Not a slot of its own, the recommendation; not the Great Hunt's slot; not once per
  dungeon.)
- DG22 **The Emergency Rope works between stages only,** on the overview: the party leaves at the dungeon's entrance with
  its HP and Mana as they are, with no defeat penalty; an active Delve stays active, so the player can try again. (Not
  in regular battles; not any time.)
- DG23 **The Waylight is a choice on the entry warning:** offered there ("Use a Waylight") when the player carries one,
  used up only once entry is confirmed; the overview then shows stage 1 as skipped. The skipped stage gives no rewards.
  It never skips the boss's stage. (Not used on the map beforehand; no rewards from the skipped stage.)
- DG24 **Regular stages give their enemies' normal EXP, money and drops plus dungeon materials** (the user chose them
  over normal rewards alone, the recommendation); what the materials are for is DG26.
- DG25 **Finishing a dungeon gives only the boss's drops,** as a site boss does: no completion chest, first time or
  later. (Not a first-clear reward, the recommendation; not a chest every clear.)
- DG26 **The dungeon materials are the smithing materials, made into items** (the user's own answer: "I want to add the
  weapon/armor materials as ingredients as well. Some of them can be dungeon-specific drops, all others need to be
  distributed so it makes sense. Having a smithing material in the inventory gives a huge discount on reforging a
  weapon/armor if that material is chosen (a visual indicator needs to be added to the reforging menu if a material is
  available in the inventory)"; asked how many kinds: "See former anwser"). Today the materials (`MATERIAL_ROWS` and
  `ARMOR_MATERIAL_LIST` in `../old-game/scripts/forge-engine.js`: metals, woods, threads, fabrics…) are only choices on
  the anvils (task 3's reforging, a changed part costing 3 × its rarity's `RARITY_PRICE`). They become inventory items
  like task 9's ingredients: some drop only in dungeons, the others are spread over the world where they make sense;
  carrying one makes reforging a part to that material much cheaper, and the reforge menu marks every option whose
  material the player carries. The details are DG29–DG32. (Not trades at the guild, the recommendation; not a new
  upgrade system; not brewing ingredients; not trade goods only.)
- DG27 **Boss difficulty like the Great Hunts:** each dungeon boss on the Great Hunts' curve for its level (the early
  ones about 90% won by a prepared party, falling to about 20% for the late ones, as Saffron and Ool), measured by
  simulation as the boss reworks were. (Not harder than a Great Hunt of its level; not one rate for all.)
- DG28 **Every new dungeon boss gets what the Great Hunt bosses have:** an intro cinematic, a music theme of its own and
  its own detailed model (the port's bar, "At port time": as detailed as the cutscene scenes). (Not a shared boss
  theme; not without intros.)
- DG29 **Every natural material on every anvil becomes an item:** the weapon and armor materials (metals, woods,
  threads, fabrics) and the staff and wand parts (handle woods, jewels and gems, inks). **The masterwork and Exotic
  materials, Mythilium and Exium, never drop** (the user, while this round was asked: "The Masterwork and Exotic specific
  material is undroppable"); they stay what they are, the masterworks' and Exotics' own. (Not weapons and armor only.)
- DG30 **Reforging with a carried material uses it up:** one copy for each changed part made of it; without one, the
  full price is paid as today. (Not kept, carrying one being enough.)
- DG31 **The discount is 75%:** a part reforged to a carried material costs a quarter of its price (3 × its rarity's
  part price today, 360 silver for common to 36,000 for legendary). (Not 90%, 50% or free.)
- DG32 **Where the materials come from:** each dungeon has one or two of its theme that drop only there; the rest drop
  from the enemies they fit (metals from armoured foes and golems, woods from treants, threads and fabrics from
  bandits…), and the map's Forage (task 9) also finds them (woods, ores and the like). The spread is drafted at port
  time. (Not sold at the Blacksmith and Tailor.)
- DG33 **Saffron and Ool move unchanged,** as Ornn did (R14): their levels (66, 78), mechanics, retinues (the three
  Great Devil Servants; the Legionnaires and the Phylactery) and drops stay, revamped with every enemy in the port. In
  the port's own saves an active Saffron or Ool hunt is withdrawn with a note (R15's way), and hunts already completed
  still count where completed Great Hunts count (the Huntmaster's 5). (Not reworked for their dungeons.)
- DG34 **Each dungeon has a music theme of its own,** as each region does; the boss battle plays the boss's theme
  (DG28). (Not one shared dungeon theme; not the region's music.)
- DG35 **Only the task's three masterworks are new:** the other new bosses drop rare gear, consumables, materials and
  money; Saffron and Ool keep their masterworks and Exotics (Hellish Rebuke, Seventh Cycle, Fletcher; Staff of the
  Guild, Heartless Enricher, Tough-Out). (Not a masterwork for every new boss.)
- DG36 **The new Exotic drops as the five Exotics do** (task 7): only with Limitless on, never doubled, at their rate
  (4–5% from each of the Great Mountain Mole, Void Lord Firadialin and the Goblin King). (Not also without Limitless.)
- DG37 **The three masterworks' kinds are chosen in the port-time draft,** per boss, any kind (weapon, armor or artifact)
  that fits it and serves a different build from the other two. (Not one weapon, one armor and one artifact, the
  recommendation; not three weapons.)
- DG38 **The new Exotic is a kind none of the five is** (they are a dagger, a tower shield, a longsword, a lance and a
  brigandine): a bow, a staff or wand, an artifact or another, chosen in the port-time draft. (Not an artifact by rule;
  not any kind.)
- DG39 **The four extra throwing items cover four tactics:** damage over time (an elemental burn or the like), lowered
  defences (Armor or a resistance), disrupted abilities (no spells or skills for a turn, or the like) and a party buff;
  one item each, their names, effects, rarities and prices drafted at port time.
- DG40 **Sparkling enemies appear in regular dungeon stages** at the normal chance, never in the boss stage (the game
  keeps them out of boss fights already). (Not never in dungeons; not more often.)
- DG41 (its six hours replaced by GM6-3, its Camping Supplies by GM6-8, 2026-12-23) **The General Store sells the new items through its random stock:** the eleven (and the four of DG39) join the
  rarity-weighted pool with the traps and Camping Supplies (`ShopEngine`: the level band's rarity weighted 60, lower ones
  less, higher ones far less; 3–6 of each in castle cities, 2–4 in towns; restocked every 6 game hours), so the rare
  and epic ones (the Waylight) are scarcer at low levels, and Camping Supplies stay as they are, sometimes sold out.
  (Not always in stock, the recommendation; not the cheap ones always and the rest at random.)
- DG42 **To hit:** the knives roll like a ranged attack (Accuracy against Evasion, the target's Evasion halved as for
  ranged attacks); the bombs and status throws always land, their stun and other chances still rolling; the thrown
  poisons stay as they are (no roll). (Not nothing rolling; not everything.)
- DG43 **The knives' damage comes from the thrower:** a ranged physical hit from the thrower's own stats and level,
  smaller than a weapon attack (the size drafted at port time), so it keeps its use from Level 1 to 200 and the
  Throwing Specialist can raise it. (Not a fixed amount per knife; not a share of the target's HP.)
- DG44 **A throw costs 1 AP** and doesn't end the turn, as every consumable does. (Not 2 AP for the bombs.)
- DG45 **"For one turn" is the turn the effect is for:** a debuff on enemies (the Dust Bomb) lasts through each
  enemy's next turn; a bonus for the party (the Marked Knife's mark, the Flash Bomb's escape bonus) lasts until the
  thrower's next turn starts, so every turn of the party in between has it. (Today's timed effects end when the affected
  one's next turn starts, which would end a Dust Bomb before the enemy acts.) (Not one full round.)
- DG46 **The hit chances are points on the final hit chance:** the Marked Knife adds 20 points to the hit chance of
  everyone on the party's side attacking the marked target (60% becomes 80%), the Dust Bomb takes 40 points off the
  enemies' (60% becomes 20%), after Accuracy against Evasion and inside the game's 1–100 limits; only attacks that roll
  to hit (weapon attacks, melee and ranged) are affected. The Dust Bomb's 20% miss chance is for the enemies'
  single-target hostile spells only (the task's words), not heals, buffs or area spells. (Not a percentage of Accuracy,
  the recommendation, which the game's marks and Blinding Powder use.)
- DG47 **Bomb stuns at half chance on bosses,** as the thrown poisons are at half strength (`AlchemyRules.halved`):
  the Sparkle Bomb stuns a boss on a 50% roll, the Flash Bomb on 20%. (Not immune; not full effect.)
- DG48 **The stun limits are separate and count only stuns that land:** one Sparkle Bomb stun and one Flash Bomb stun
  per enemy per battle, as written; a missed roll or an immune enemy doesn't use the chance up; a Sparkle Bomb thrown at
  an enemy that has had its Sparkle stun is refused, so the item is kept ("not consumed if the action cannot be
  completed"); a Flash Bomb still lands its escape bonus and skips the stun roll for enemies that have had theirs.
  (Not one shared limit; not every throw counting.)
- DG49 **The same item's effect refreshes, never adds up,** on a target, whoever threw it (two Marked Knives from two
  heroes: one +20); different items' effects coexist (a mark and an acid together). (Not per thrower, as the game's
  timed effects are keyed today.)
- DG50 **The Flash Bomb's escape bonus is +50 points** on the Run chance (40% becomes 90%), as the hit chances are
  points (DG46). (Not ×1.5.)
- DG51 **The three extra dungeons sit in the level gaps** (the nine cover 4–30, 38–46 and 62–78): about 15–19, 50–56
  and 85–92, one early, one in the large mid-game gap, one in the endgame before Anatemis (DG54 places the vampire one).
  (Not all in the endgame; not tied to the three new regions.)
- DG52 **Two of the extra dungeons' themes: vampires and dragons**, and **the vampire dungeon is Nocturne Keep, the
  vampire city** (the user's own answer: "Vampires, but make the Vampire City the dungeon with a special quest given by
  the city in the Boreal Forest. Defeating the dungeon and completing the quest unlocks the city for use by
  non-vampires"). Nocturne Keep is the Bloodstone Coast's castle city (55–70), open today only to a player with the
  Vampire class ("outsiders find a hostile fortress instead"); the city in the Boreal Forest is Ravenwatch (Duskpine
  Forest, 60–75, the only castle city there). Ravenwatch gives the special quest; finishing the dungeon and the quest
  opens Nocturne Keep to players who aren't vampires. The details are DG54–DG56 and after. The third theme: DG53.
- DG53 **The third extra dungeon's theme is harpies:** a roost of fast, evasive flyers (harpies today: Level 12–46).
  (Not trolls and giants, the recommendation; not merfolk and sirens; not orcs.)
- DG54 **Nocturne Keep's dungeon is about Level 66–70,** the Vampire Citadel zone's level beside it (67–70), overlapping
  the Great Void Rift (62–68) and the Ancient Pyramid (65–70); so it doesn't take DG51's mid-game slot. (Not about
  56–62, the recommendation; not 50–56.)
- DG55 **Ravenwatch's quest is unique and always offered:** a one-time quest of its own at Ravenwatch's guild, offered
  from the dungeon's lowest level until it is done (never random), giving the Delve's lighter defeat penalties while
  held; its text and reward are drafted at port time. Finishing the dungeon while holding it completes it and opens the
  keep. (Not the keep's Delve; not a chain of quests.)
- DG56 **Once opened, Nocturne Keep offers a player who isn't a vampire everything it offers a vampire,** its Vampiric
  gear included (sold only there; `requiresClass: "vampire"` in `../old-game/scripts/world-region-data.js` no longer
  shuts them out). (Not all but the Vampiric gear.)
- DG57 **The harpy dungeon is about Level 50–56 and the dragon dungeon about 85–92:** the harpies fill the mid-game
  gap with stronger harpies drafted for it (today's go up to the Harpy Sentinel, 46); the dragons are an endgame lair
  before Anatemis, beside the great dragons (Ancient Frost 88, Tempest 92, Crownfire 95). So the twelve cover 4–30,
  38–56, 62–78 and 85–92. (Not harpies at 15–19, the recommendation; not dragons at 50–56.)
- DG58 **Nocturne Keep's boss is a new vampire lord,** the keep's ruler, drafted at port time like the other new
  bosses (DG27, DG28). (Not the Pale Monarch made a boss.)
- DG59 **Ravenwatch's unique quest is Nocturne Keep's Delve, and replays start from a button in the keep** (the
  user's own answer: "That unique quest is the Delve Quest for Nocturne Keep. To replay the dungeon, a new button in
  Nocture Keep will be offered, allowing the player to replay the dungeon (pressing the button follows the regular
  dungeon procedure and this dungeon is played as if a Delve quest is active, even if another quest is active at the
  time)"): the keep has no random Delve (DG18 doesn't apply to it); once the quest is done, the opened keep offers a
  replay button that runs the regular procedure (the warning, the Waylight choice, the stages) with the Delve's lighter
  penalties always, whatever quest the player holds. DG62 says what such a replay pays. (Not a random Delve after the
  quest, the recommendation; not no Delve.)
- DG60 **A vampire player meets the keep's dungeon like anyone:** Ravenwatch offers them the quest and they can enter;
  the keep stays open to them throughout. (Not the dungeon without the quest.)
- DG61 **The dragon lair is on the mountain, the harpy dungeon in one of the port's new regions** (the user: "The
  Dragons on the mountain, the Harpies dungeon will go to one of the new regions created in the port"): the dragon lair
  on the Stoneveil Summit's Cloudbreak Ridge (88–92), below the Dragon Eyries; the harpy dungeon in one of task 8's three
  regions the port makes (W27), which one in DG65. Nocturne Keep's dungeon is the keep itself. (Not both on the
  mountain, the harpies in High Stoneveil's High Pass, the recommendation.)
- DG62 **The keep's replay button gives only the lighter penalties:** a replay finished from it pays the boss's drops
  and no guild reward; Ravenwatch's quest pays once. (Not the Delve's pay on every replay.)
- DG63 **Before Ravenwatch's quest is done, the keep's dungeon can be entered without it,** as every dungeon can: the
  hostile fortress outsiders find is its entrance, and without the quest the full penalties apply; finishing it
  without the quest doesn't open the keep. (Not only with the quest.)
- DG64 **A defeat in the keep's dungeon with the lighter penalties wakes the party in Ravenwatch,** always, the town
  that gives the quest (not DG16's nearest settlement, which is the keep itself). (Not the nearest settlement the
  player may enter, the recommendation.)
- DG65 **The harpy dungeon is in the rocky highlands** east of the Alder Vale (task 8's `uncharted-highlands`, made in the
  port, W27): their cliffs and crags hold the roost; the dungeon stays 50–56 whatever band the region is given. (Not the
  steppe; not the delta; not left to the regions' design.)
- DG66 **Ravenwatch's unique quest takes the Great Hunt slot** (the user's own answer: "It takes the Great Hunt slot"):
  holding it means holding no Great Hunt, and the standard quest slot stays free. The other dungeons' Delves keep the
  standard slot (DG21). (Not the standard slot, the recommendation; not a slot of its own.)
- DG67 **The Dungeon Delver's "dungeon enemies" are every enemy fought inside a dungeon,** the bosses included, wherever
  else that type lives; outside dungeons its bonuses against them are off. (Not only the dungeon-only types.)
- DG68 **The boss is hidden on the overview until met:** its stage is marked as the boss's with a dark silhouette and
  "???", named once the party has met it, and named on every later run. (Not named from the start; not always hidden.)
- DG69 **The dungeon overview is a 3D scene:** the dungeon in the port's 3D renderer, the party moving from stage to
  stage, with the task's information over it (the dungeon's name, the stage and the stages left, whether it is cleared,
  the recommended levels, the party's HP and Mana, the Camping Supplies and other consumables, whether Camping
  Supplies can be used now, whether the next stage is the boss's; DG68). (Not a 2D screen, the recommendation; not left
  to the art pass.)
- DG70 **The warning before every entry shows only the case that applies now** (without or with a Delve quest, or the
  keep's button, DG59), in full and in large text, with a line that a Delve quest would lighten it when none is held,
  the recommended levels, the Waylight choice (DG23) and a confirm button. (Not both cases with the applying one
  marked, the recommendation.)
- DG71 **Guild quests keep their places:** Hunt and Cull count only battles in their own zone, as today; dungeon
  battles count only for the dungeon and its Delve. Collect quests' ingredients are items, so any found in a dungeon
  count. (Not dungeon kills counting for Hunt and Cull.)
- DG72 **A dungeon entrance is a site,** like the Church of Talos, the Institute of Magic and Hearth Home: a marked point
  with a small safe radius (no encounters right there) and an Enter button. (Not a point with the zone's encounters
  around it.)
- DG73 **A vampire player can't enter the keep's dungeon unless Ravenwatch's quest is active** (the user's own answer:
  "The dungeon cannot be accessed for player vampires, unless the Ravenwatch quest is active"): for them there is no
  entry without the quest (DG63's full-penalty entry is for players who aren't vampires); after the quest, see DG74.
  (Not a button in the keep, the recommendation; not the outsiders' entrance.)
- DG74 **Vampires replay the keep's dungeon like anyone once the quest is done:** while holding Ravenwatch's quest they
  enter where outsiders do (the hostile fortress's entrance); once it is done the keep's replay button (DG59) is theirs
  too, with the lighter penalties. (Not shut out for good after the quest.)
- DG75 **The two classes are designed now, not at port time** (the user, after DG1–DG74: "Can you create both classes
  as well and put them into the Task 10 draft, just like task 13 did"): this replaces DG3's "designed at port time";
  task 10's rules still apply (DG3), and DG4's throwing items. The rest of task 14 stays with the port (DG1, DG2).
- DG76 **One draft with both parts:** with only two classes, their identity, levels, requirements and rarity and their
  features level by level are in one draft, reviewed at once. (Not two steps, as task 13's were, NC4 and NC10.)
- DG77 **Drafted in `Docs/Port-Tasks/14_Dungeons/Classes.md`,** kept as the task's record as task 12's `Classes.md`
  and task 13's folder are; once approved, added to the end of task 10's two drafts (`10_Class_Rework/`), which the
  port reads. (Not written straight into task 10's drafts.) Written for review the same day: the Dungeon Delver (5
  levels, blue; Level 15, 2 different dungeons finished) and the Throwing Specialist (6 levels, no colour; Level 12, 30
  throwing items thrown in battle).
- DG78 **The two classes are approved as drafted** (the user: "Approved") and added to the end of task 10's two drafts
  (`Class-Rework-Draft.md`, "Classes added by task 14", with the two new counts after them; `Class-Rework-Features.md`,
  "Task 14's classes"): the drafts hold 256 classes, 252 for players (NC2). `14_Dungeons/Classes.md` stays as the
  task's record. Task 10's three duties for the port (C32) cover them too.

Following from the answers (not asked): a Delve failed by a defeat in the keep's dungeon (DG16, DG64) is offered again
at Ravenwatch, since it is offered until done (DG55); the game's own save goes on inside a dungeon (the world, the
battle and the stage are saved and a loaded game resumes there, as the old game saves its battles), and the save
holds the dungeon, the stage, the stages cleared, the bomb stuns used (DG48), whether a Waylight was used and whether
each boss has been met (DG68); the new bosses gain a Level-100 character's class levels under Limitless, as every boss
does (task 7), their class sets drafted with them.

**Where task 14 stands (2026-11-12): every design question is answered (DG1–DG74); nothing is built or drafted.** Left
for the drafts the port writes and the user approves then (DG2), in the task's order:
- The twelve dungeons: their stages (counts given by the task for the nine; for the three extra ones, in their drafts),
  each stage's pool of groups (DG7) and the dungeon-only enemy types (DG9) with the general enemy revamp; the three extra
  dungeons' names and identities (harpies at 50–56 in the rocky highlands, Nocturne Keep at 66–70, dragons at 85–92 on
  Cloudbreak Ridge; DG51–DG57, DG61, DG65); the exact spots on the 3D map (DG5); the music themes (DG34) and the 3D
  overview scenes (DG69).
- The eleven new bosses (the eight the task names, the keep's vampire lord, the harpy and dragon bosses): mechanics,
  intros, themes, models (DG27, DG28, DG58), balanced by simulation; their drops (DG35).
- The three masterworks (kinds per boss, DG37) and the Exotic (a kind none of the five is, DG38), with drop chances.
- The eleven throwing items' numbers (prices, the knives' damage, DG43) and the four extra ones (DG39).
- The smithing materials as items: which drop where and in which dungeons, their Forage odds and prices (DG29–DG32);
  the reforge menu's mark for a carried material (DG26).
- Not the two classes any more: the Dungeon Delver and the Throwing Specialist are designed and approved (DG75–DG78)
  and in task 10's drafts, built with the other classes; only the two new counts their requirements use are left.
- The numbers left open: the Delve chance per board (DG18), the time a stage and a camp take (DG12), Ravenwatch's
  quest text and reward (DG55).

**Decisions for task 13, New Classes (2026-11-12, a cloud session; the user: "Start with Task 13. For the new classes,
the same rules apply as in Task 10"; the task is `Docs/Port-Tasks/13_New_classes.txt`).** Asked before any work, after
reading task 10's decisions and drafts:
- NC1 **Task 10's rules apply** (the user's words when starting it): the classes are drafts for the port, not built
  in the old game (C23); identities are a short playstyle without skills, passives or stat gains (C15); a class has one
  passive and one skill, and its last level gives one of them (C21, the capstone rule); every level worth taking, power
  by rarity, no self-defeating penalties (C20, C21); requirements a turn's 5 AP allows (C28); the four questions
  (identity, levels, requirements, rarity) asked through one draft (C14), then the features in batches (C22).
- NC2 **The count to 250 is of classes players can acquire:** 171 of task 10's 175 (not Raid Boss, Beast, Great Beast
  or Monster), so 79 new: the task's 37 by focus and 42 more, their kinds my choice as the task says. With task 14's
  two, players end with 252 (as the user meant, `Docs/Port-Tasks/README.md`). (Not all 175, which would make 75.)
- NC3 **A focus class builds on its path in its requirements and its playstyle,** from any class on that path, not
  only the starting class (the user: "A new melee focused class could branch off from Knight and a mage focused one
  could branch off from Mage or Sorcerer ... they don't need to immediately branch off from a starting class"). The
  pairs build on both their paths. (Not the rogue classes alone, not playstyle only.)
- NC4 **One draft with all 79** (identity, levels, requirements, rarity), then the features in batches. (Not the 37
  first and the 42 after, not a draft per focus group.)
- NC5 **Where:** drafted in `Docs/Port-Tasks/13_New_classes/` while under review; once approved, added to the end of
  task 10's two drafts, as tasks 11 and 12 did, so the port has every class in one place. (Not a folder of its own for
  good, not straight into task 10's files.)
Where it stands (2026-11-12): the draft, `Docs/Port-Tasks/13_New_classes/New-Classes-Draft.md`, written for the user's
review: the 37 by focus and 42 more (8 next steps for the new classes, 7 melee, 3 fighters with an element, 5 ranged,
3 rogue, 7 spells, 9 without a focus), 51 without a colour, 22 blue, 4 purple, 2 gold; every identity checked against
task 10's 175 and task 14's two, every required class checked to exist at that level, every requirement within a
turn's 5 AP, the new counts listed at its end.
The user's review of the draft (2026-11-12; their notes on two classes, everything else approved as drafted):
- NC6 **Limitbreaker is red** (the user: "Limitbreaker is a bit unreachable, since you cannot gain perk points above
  Level 100, except if you save them up. Make it a red rarity class"): gold → red; its Level 110 kept (points saved up
  before Level 100 pay for it). Unreality is no longer the only red class (C16's "only red class"); the red rarity's
  look, still to ask when the port builds the classes, covers both.
- NC7 **The hooded man and red classes** (the user: "add a feature that the hooded man cannot reveal information on red
  rarity classes while the player is Level 99 or lower"): while the player is Level 99 or lower he never offers a red
  class; **from Level 100 the red classes join his offers, the Limitbreaker too** (asked: his rule leaving out every
  class that needs above Level 100, `playerClasses` in `../old-game/scripts/guild-information-engine.js`, no longer
  leaves it out). (Not Unreality only.) For the port, where the red classes are built ("At port time").
- NC8 **Paragon's requirement:** Level 85 · Jack of all Trades 4 · **Knight 5 · Sharpshooter 5 · Spellcaster 5 ·
  Assassin 5** (the user: the starting classes were redundant beside Jack of all Trades, so a direct upgrade of each
  at Level 5 instead; asked whether one class may count for two starting classes, the answer "Make it 4 set classes
  instead of all direct upgrades. For example, for the Warrior path, it needs only Knight at Level 5"; the other three
  asked after). (Not Hunter, Scholar and Thief; not Hunter, Wizard and Shadow.) Jack of all Trades itself needs the
  starting classes at Level 3.
- NC9 **The draft is approved** with NC6–NC8 applied ("Everything else is good"): 79 classes, 51 without a colour, 22
  blue, 4 purple, 1 gold, 1 red. Next: their features, in batches (C22).
- NC10 **The features start with a sample of four**, one class from each focus drawn at random, as task 10's began
  (C20); then the rest in batches. (Not seven batches in the draft's order at once, not four batches of about 20.)
  Drawn: Bladebound (melee), Harrier (ranged), Catalyst (spells), Mimic (the rogue's path); written for review in
  `Docs/Port-Tasks/13_New_classes/New-Classes-Features.md` (2026-11-12), under task 10's rules.
- NC11 **The sample is approved, and the classes aren't all built the same way** (the user: "The four of them are quite
  similarily build (Pure stat buff at Level 1 and a skill/passive at Level 2). It is fine for the four classes, but mix
  it up a bit for all other classes so they dont appear too equally build"): for the other 75, where the passive or the
  skill comes, which of the two is the capstone and where the stat levels fall vary from class to class. Batch 1, the
  other twelve single-focus classes of the task (Twinblade, Avenger, Crusher, Arbalest, Fletcher, Deadeye, Enchanter,
  Riftmage, Glyphmage, Cutthroat, Opportunist, Con Artist), written for review the same day; the batches follow the
  draft's order a few groups at a time (C22): next the six pairs, then the nine without a focus, then the 42 more.
- NC12 **Batch 1 is approved, the Con Artist's Bribe never on bosses** (the user: "Make it so the Bribe of the Con
  Artist does not work on bosses at all. Approved otherwise"; the batch had a boss lose its next turn instead). Batch 2,
  the six pairs (Warcaster, Cinderblade, Wandslinger, Prism Archer, Spellthief, Illusionist, Corsair, Thug, Ranger,
  Skirmisher, Sniper, Poacher), written for review the same day.
- NC13 **Batch 2 is approved** as written ("Approved"). Batch 3, the nine without a focus (Prodigy, Steadfast,
  Equilibrist, Fateweaver, Conqueror, Martyr, Financier, Collector, Chameleon), written for review the same day; with
  it all 37 of the task's own classes have features. Next: the 42 more, a few groups at a time.
- NC14 **Batch 3 is approved, the Conqueror's Winning Streak up to 50 wins** (the user: "The Conquerors Winning Streak
  is too weak. Increase it to a cap of 50 wins. All else is approved"): +1% damage and Armor per win in a row, now up to
  +50% at 50 (the batch had +10% at 10); with the class's requirement of 50 wins in a row, a Conqueror whose streak
  holds starts at the full bonus. Batch 4, the first of the 42 more (the next steps Bladestorm, Transmuter,
  Phantasmist, Voidwalker, Doppelganger, Kingpin, Artificer, Warlord, the Warlord sharing a quarter of the streak; the
  fighters with an element Frostwarden, Stormblade, Thornguard), written for review the same day.
- NC15 **Batch 4 is approved** as written ("Approved"). Batch 5, the melee extras (Lancer, Scourge, Shieldmaster,
  Grappler, Drunken Master, Skald, Knight-Errant) and the ranged extras (Trickshot, Huntmaster, Bowmaster, Giantslayer,
  Lightbearer), written for review the same day. Found while writing it: shields give Armor only (no block chance in
  the old game), so the Shieldmaster's blocks are attacks taken while Guarding; Escort quests fight as bandit ambushes
  on the road (`../old-game/scripts/guild-quest-engine.js`, G16).
- NC16 **Batch 5 is approved** as written ("Approved"). Batch 6, the rogue extras (Saboteur, Accomplice, Vigilante)
  and the spell extras (Soulbinder, Beguiler, Astromancer, Golemancer, Hedge Witch, Dirgesinger, Abjurer), written for
  review the same day. The last batch, the nine extras without a focus, follows.
- NC17 **Batch 6 is approved** as written ("Approved"). Batch 7, the last (Guildmaster, Limitbreaker, Treasure Hunter,
  Daredevil, Surgeon, Ascetic, Lycanthrope, Paragon, Schemer), written for review the same day: with it all 79 classes
  have features. Proposed in it: the Moonfang as a 1% drop from a wolf defeated at night; the Lycanthrope, a class from
  a rare item, with two skills as the item classes may have (C21). Once it is approved, the classes go to the end of
  task 10's drafts (NC5).
- NC18 **Batch 7 revised on the user's notes** (2026-11-12): **the Limitbreaker's passive no longer weakens the
  enemies** (the user: "Remake the Limitbreaker Passive to not debuff the enemies. Instead it should help you close the
  gap"; asked how, the answer: while Limitless is on, all your stats +25%, the margin Limitless gives every enemy
  after lifting it to your level, `scaleEnemy` in `../old-game/scripts/limitless-engine.js`; not matching the strongest
  enemy stat by stat, not growing 2.5% per 10 levels); **the Ascetic's Nothing to Lose is +14% to all stats per empty
  slot, up to +56%** ("since taking away Artifacts is a huge debuff"; the batch had 4%, up to +16%); **the Paragon of
  Paths is +3% to all stats per class at its final level, without a limit** (the batch had 1%, up to +20%). The rest
  of batch 7 awaits the user's word.
- NC19 **Batch 7 is approved as revised, and with it task 13's design** (the user: "Approved", then "Also properly
  update all documentation"): all 79 classes are approved and **added to the end of task 10's two drafts** (NC5):
  `Class-Rework-Draft.md` ("Classes added by task 13", 254 classes, 250 for players; the new counts and requirement
  kinds after them) and `Class-Rework-Features.md` ("Task 13's classes", the sample and seven batches; the Lycanthrope
  among the item classes in its rules). The drafts in `Docs/Port-Tasks/13_New_classes/` stay as the task's record, as
  task 12's `Classes.md` does. Task 10's words "red ... for Unreality alone" now name the Limitbreaker too (NC6), and
  the hooded man's rule (NC7) and the port's work on the new classes are under "At port time". **Task 13's design is
  complete.**

**Decisions for task 12, Spell Rework (2026-11-11, a cloud session; the user: "Go ahead with Task 12"; the task is
`Docs/Port-Tasks/12_Spell_Rework.txt`).** Asked before any work, after reading the old game's spells
(`objects/spells.json`: 388 spells in 12 elements, Basic among them; Tiers 1–10, 4–6 per element in Tiers 1–5, 3 in
Tiers 6–7, 2 in Tiers 8–9, 1 in Tier 10; power = base power + a primary and a secondary stat × their multipliers; a
Mana cost; 3 AP unless the spell says otherwise; 29 summon spells) and how they are cast (`calculateSpellValue`,
`calculateSpellManaCost`, `calculateSpellActionPoints` in `scripts/app.js`, `cast` in `scripts/combat.js`):
- SP1 **Where:** drafts for the port, as task 10: the spells are designed in draft files the user reviews and
  approves; the old game stays unchanged and the port builds them, so the old game's enemies and classes stay
  balanced until they are revamped together at the port. (Not built in the old game, not split with the classes in
  drafts.)
- SP2 **The review:** a sample of four reworked spells first, to settle the style; then one batch per element (about
  32 spells each); then the new spells, element by element; then the two classes. (Not by tier, not one full draft.)
- SP3 **Basic counts as an element** for the new spells: 12 elements, so 168 new spells (two per element in each of
  Tiers 1–5, 120; one per element in each of Tiers 6–9, 48). (Not the other 11 only.)
- SP4 **The boss and enemy-only spells are left out:** War Horn, Call the Storm, Thunderbolt of Talos, Stonecrust,
  Wheel of the Year, Vulcanic Charge and Summon Imp Retinue stay exactly as they are; the rework covers the spells
  players can learn. (Not reviewed with their mechanics kept, not reworked like the others.)
- SP5 **Not just an effect on every spell** (the user: "I dont mean small effects just to flesh spells out. The
  weapon/armor system is very detailed and complex, and i want spells to have a similar detailed and fitting unique
  system. Just adding effects to every spell wont bring them in line with weapons/armors"): spells get a system of
  their own, as detailed as forging is for weapons and armor; its design is asked next.
- SP6 **New mechanics are allowed**, each marked "(new)" in the draft so the port knows to build it, as task 10's
  features file does. (Not only mechanics the game already has, not only the spells' own effect types.)
- SP7 **AP cost** (the user: "Most spells need 3 AP with other specialized faster spells using 2 AP, but 1 AP, 4 AP and
  5 AP spells may be added (or reworked into) if a spells powerlevel needs it"): 3 AP is the norm, 2 AP for
  specialised faster spells, and 1, 4 or 5 AP where a spell's power calls for it.
- SP8 **Power level:** measured first (spells against weapon attacks and the enemies' HP at several levels), then a
  power and Mana curve per tier is proposed with the sample, for the user to approve. (Not today's curve kept, not
  spells made generally stronger.)
- SP9 **The spells' system is Spell Augmentation** (the user, answering SP5's question, which offered scribed spells
  made like forged gear, spell mastery by casting, glyph slots, or scribed spells with mastery: "Something like the
  mastery system, but its called Spell Augmentation. Add a new menu to each Magic Tower that allows selecting known
  spells to further boost certain attributes of them (Enhanced power, resistance penetration and effect duration
  increase may be some examples, but further can be added). That costs money, but augmenting in the Institute of Magic
  or the Church of Talos has a discount. Also change the Spellweaver class to be able to augment anywhere at reduced
  cost and make that class generally focus on this augmentation. If any further design or system questions appear,
  ask me about it"): a new Augmentation menu in every Magic Tower; you pick a spell you know and pay to boost its
  attributes (enhanced power, resistance penetration, longer effects and others); the Institute of Magic and the
  Church of Talos augment for less; the Spellweaver augments anywhere, for less, and the class is built around
  augmentation. Its details are asked one by one (SP10 on).
- SP10 **Augmentation's limits:** each attribute is raised in ranks, up to 5, but a spell holds at most 10 ranks in
  all, so each spell gets a build of its own; a rank costs more than the one before it and more for a higher tier.
  (Not 5 ranks of everything with only money as the limit, not a total that grows with the caster's level.)
- SP11 **Element, scaling and tier changes are the Spellweaver's alone:** everyone can buy the plain boosts (power,
  resistance penetration, effect duration, Mana cost and the others); changing a spell's element, its scaling stats or
  raising its tier only a Spellweaver can do. (Not open to everyone, not element and scaling for everyone with only the
  tier the Spellweaver's.)
- SP12 (the Church's part replaced by SP24) **The discounts:** the Institute of Magic takes 25% off every spell's augmentation; the Church of Talos takes 40%
  off, on Lightning spells only. (Not 25% at both with the Church on Lightning only, not 25% on every spell at both.)
- SP13 **Undoing it:** at any Magic Tower a spell's augmentation can be reset, for half of what was paid back;
  unlearning a spell resets it the same way. Augmentation belongs to each hero (the player and every companion). (Not
  permanent, not a free reset.)
- SP14 **One common list of attributes:** every spell uses the same list, showing only the attributes that apply to
  it (no effect duration on a spell without a lasting effect, summon attributes only on summons). (Not the common list
  plus a signature augmentation per spell, not a list of its own for each spell.)
- SP15 **A system draft comes first:** before the sample of four spells (SP2), a short draft of the system for the
  user's approval: the Augmentation menu, the attributes and what a rank does, the costs, and the measured power and
  Mana curve per tier (SP8). Then the sample using it, then the elements. (Not shown together with the sample.)
- SP16 **Enemies' spells** may carry augmentations, chosen per enemy in the port's enemy revamp (the general port
  task), stronger and later enemies more. (Not bosses only, not never.)
Asked after the measurement (SP8; a hero of the old game without classes or gear, levels 1–100, against the 174 enemy
definitions; the script and its data are in `~/.cache/stat-fick-build/claude-work/t12/`): a pure caster's Mana covers
2–3 casts of the best spell they can learn and heroes regain none in battle; all-enemies spells deal 90–97% of a
same-tier single-target spell's power for about the same Mana; at Level 100 a Tier 1 spell gives about 11 power per
Mana and a Tier 9 spell about 2 (3.6× as strong per cast); a spell's damage per turn is about a fighter's two weapon
attacks against same-level enemies (spells ignore armor and Evasion, so they pull ahead against armored ones).
- SP17 **Mana stays as scarce as now:** no regeneration in battle and no flatter Mana curve; gear, classes, potions and
  Mana-cost augmentation are what stretch it. (Not a flatter curve, not regeneration, not both milder.)
- SP18 **All-enemies spells deal about 75%** of a same-tier single-target spell's power for the same Mana (the user's
  own number; offered: about 60%, the same power for about 50% more Mana, or kept as now).
- SP19 **A narrower gap between tiers:** higher tiers stay stronger per cast and less efficient per Mana, but the gap
  shrinks, to about 2.5–3× power per Mana from Tier 1 to Tier 9 instead of about 5×; low tiers stay the cheap filler.
  (Not equal per Mana, not today's gap.)
- SP20 **Spells never critically hit:** critical chance stays a weapon attribute and is not in the augmentation list.
  (Not spell crits.)
- SP21 **Where the drafts live:** `Docs/Port-Tasks/12_Spell_Rework/` from the start, since task 12 is for the port only
  and nothing moves later. (Not `../old-game/Docs/` during the review, as task 10's were.)
- SP22 **The gap closes by raising the high tiers:** with Mana kept (SP17), Tiers 1–3 keep about today's power, so the
  early game is unchanged, and higher tiers gain power step by step for the same Mana: for a raw caster at the level
  each tier unlocks, Tier 5 about 235 (174 now), Tier 7 about 500 (281), Tier 9 about 940 (430), Tier 10 about 1,600
  (740); all-enemies spells 75% of that (SP18). Tier 1 to Tier 9 power per Mana: 2.75× instead of 5.4×. (Not split
  with dearer Tiers 1–3, not the low tiers lowered.)
- SP23 **The Augmentation menu's look is asked later** (the user, while the system draft was being written: "When it
  comes to how the augmentation menu should look, ask me later. Prepare everything else first"): the system draft says
  only what the menu does; its look is asked once everything else is prepared.
The user's notes on the system draft (2026-11-11):
- SP24 **The Church of Talos's discount** (replaces SP12's part on the Church): 10% off every spell's augmentation, 40%
  off Lightning and Wind spells. (The draft had proposed Lightning spells only.)
- SP25 **The Augmentation menu's look** (the user gave it with the notes, ahead of SP23's "later"; built only in the
  port, the old game gets no menu): an empty circle with one open slot, into which a known spell is placed, picked
  from two separate lists, the player's spells and the companions'. With a spell placed, the empty circle becomes a
  lit-up magic circle, with a small animation and a fitting sound. Each element has its own magic circle, shared by
  all of its spells, with a symbol of its own for offensive, summon and defensive spells. Each attribute is a separate
  spot on the circle; clicking one shows the attribute's details and its upgrade button. An upgraded attribute's spot
  is visibly reinforced (more symbols, more connections, or just a small outline around it).
- SP26 **Summons' attributes:** the effect-based attributes (effect strength, duration and chance) don't apply to
  summon spells; in their place summons have Summon Vitality, Summon Might and a third, new one, Summon Speed.
- SP27 **The system draft is approved** ("Everything else is approved"), with SP24–SP26 applied: its proposals stand,
  among them Effect duration stopping at 3 ranks, the k-th rank on a spell costing k × 10% of the spell's Magic Tower
  price, each attribute's value per rank, the weavings' prices (an element 100% of the spell's price, a scaling stat
  50%, a tier 200%; how many a Spellweaver may weave is settled with the class), and the reference spell per tier.
- SP28 **The sample's four spells: one of each kind,** from four elements: a low-tier single-target attack (Fire Bolt,
  Tier 1 Fire), a mid-tier all-enemies attack (Chain Resonance, Tier 5 Lightning), a defensive spell (Greater Heal,
  Tier 3 Holy) and a summon (Summon - Stone Giant, Tier 7 Earth). (Not four at random, not four Fire spells.)
- SP29 **Summons scale with spell power:** the summoned creature keeps its level, but its HP and damage grow with the
  caster's spell power, like a damage spell's power (the summon spell's own scaling). Summon Vitality, Might and Speed
  add on top. (Not following the caster's level, not fixed as now.)
- SP30 **Element statuses and reactions:** each element gets a signature status (new) its spells apply and build on,
  and the elements react with each other (Lightning on Soaked targets, Fire melting Frozen ones, Wind spreading
  Burning, …), so mixing elements in a party pays off. Drafted in `Docs/Port-Tasks/12_Spell_Rework/Element-Statuses.md`.
  (Not statuses without reactions, not no element statuses.)
- SP31 **The sample is approved** ("Spell samples are approved"): Fire Bolt, Chain Resonance, Greater Heal and
  Summon - Stone Giant as drafted in `Docs/Port-Tasks/12_Spell_Rework/Spell-Sample.md`, the style the element batches
  follow; among its choices, summons don't offer the Power attribute (Vitality and Might raise what it drives), a
  creature resisting an element by 100 or more is immune to its status, Chain Resonance's Speed loss goes to Water and
  Ice.
- SP32 **The statuses and reactions are approved, with each spell setting its own chance and duration** (the user: "I
  approve the general choice for statuses and reactions. However, each spell should only have a set chance of applying
  that status. For example, a simple fire bolt with a goal of damage should have a low chance of applying burning, but a
  fire spell making a wall of fire should have a high chance of it. Also, the duration of the status should be spell
  dependend as well"): the statuses' fixed durations went (only Shocked and Frozen keep theirs); the sample followed it,
  Fire Bolt burning on a 20% chance with its hit raised from about 85% to about 95% of the reference (the burn's
  expected share counted, SP22), the Stone Giant Cracking on a 40% chance per hit; Greater Heal's Blessed stays
  certain, as Blessing is half of what that spell is for.
Asked while batch 1 (Basic) waited for review (the user: "Does basic not have a summon spell?"; its one summon, War
Horn, is Zik Lun's and left out, SP4):
- SP33 **Every element has at least one summon and at least one Dragonbreath spell** among the spells players can learn
  (the user: "Make sure that each element has at least 1 Summon spell. Same applies for Dragonbreaths"). Checked: every
  element already has a Dragonbreath spell (23 in all: Fire 5, Lightning and Ice 3, Water, Wind and Death 2, the rest
  1), and every element but Basic a learnable summon (Nature 5; Water, Fire, Death, Earth and Dark 3; Holy and Lightning
  2; Blood, Wind and Ice 1).
- SP34 **Basic's summon is one of its new spells,** counting as one of the task's two extra new summons (Basic has the
  fewest, none); the other extra goes to Blood, Ice or Wind (one each), asked when the new spells are written. Batch 1
  stays as it is. (Not a Basic spell reworked into a summon now, not both.)
- SP35 **Batch 1, Basic, is approved** ("Approved"), as drafted in `Docs/Port-Tasks/12_Spell_Rework/Batch-01-Basic.md`.
- SP36 **Batch 2, Fire, is approved** ("Approved"), as drafted in `Docs/Port-Tasks/12_Spell_Rework/Batch-02-Fire.md`.
- SP37 **Batch 3, Water, is approved** ("Approved"), as drafted in `Docs/Port-Tasks/12_Spell_Rework/Batch-03-Water.md`
  (from it on, a Wisdom spell's [X] is shown for a Wisdom-first caster).
- SP38 **Batch 4, Earth, is approved** ("Approved"), as drafted in `Docs/Port-Tasks/12_Spell_Rework/Batch-04-Earth.md`;
  the spell Mountain Shelter and the Peakwarden's skill Mountain's Shelter (task 11) keep their names.
- SP39 **Batch 5, Wind, is approved** ("Approved"), as drafted in `Docs/Port-Tasks/12_Spell_Rework/Batch-05-Wind.md`.
- SP40 **Electrocute keeps both its uses** (asked before batch 6: the Tier 1 Lightning spell Electrocute and the reaction
  Electrocute share a name; the user: "keep both, no reason to rename either"). (Not the reaction renamed, not the spell.)
- SP41 **Batch 6, Lightning, is approved** ("Approved"), as drafted in
  `Docs/Port-Tasks/12_Spell_Rework/Batch-06-Lightning.md`.
- SP42 **Batch 7, Ice, is approved** ("Approved"), as drafted in `Docs/Port-Tasks/12_Spell_Rework/Batch-07-Ice.md`.
- SP43 **Batch 8, Holy, is approved** ("Approved"), as drafted in `Docs/Port-Tasks/12_Spell_Rework/Batch-08-Holy.md`
  (Dawn's Shelter and Dawn Shelter keep their near-twin names).
- SP44 **Batch 9, Dark, is approved** ("Approved"), as drafted in `Docs/Port-Tasks/12_Spell_Rework/Batch-09-Dark.md`.
- SP45 **Batch 10, Nature, is approved** ("Approved"), as drafted in
  `Docs/Port-Tasks/12_Spell_Rework/Batch-10-Nature.md`.
- SP46 **Batch 11, Death, is approved** ("Approved"), as drafted in `Docs/Port-Tasks/12_Spell_Rework/Batch-11-Death.md`;
  with it, bosses can't be defeated outright by any instant-death effect (today they can; Basic's Axiom Lance already
  followed the rule).
- SP47 **Batch 12, Blood, is approved** ("Approved"), as drafted in `Docs/Port-Tasks/12_Spell_Rework/Batch-12-Blood.md`:
  every spell players can learn is now reworked (381, in twelve batches). With it the user asked to note for the port:
  **the port reworks the Tier 10 spell animations** ("Please also note for the port that it should rework the Tier 10
  spell animations"; "At port time" above).
- SP48 **The fourth new summon goes to Wind** (asked before the new spells: Blood, Ice and Wind tied with one learnable
  summon each). The four new summons: one each for Nature and Death (the task), Basic (the fewest, none; SP34) and Wind.
  (Not Blood, which was recommended, not Ice.)
- SP49 **New spells 1, Basic, are approved** ("Approved"): the fourteen in `Docs/Port-Tasks/12_Spell_Rework/New-01-Basic.md`,
  Basic's summon (the Mana Golem, a new creature) among them.
- SP50 **New spells 2, Fire, are approved** ("Approved"), as drafted in `Docs/Port-Tasks/12_Spell_Rework/New-02-Fire.md`.
- SP51 **New spells 3, Water, are approved** ("Approved"), as drafted in `Docs/Port-Tasks/12_Spell_Rework/New-03-Water.md`.
- SP52 **New spells 4, Earth, are approved** ("Approved"), as drafted in `Docs/Port-Tasks/12_Spell_Rework/New-04-Earth.md`.
- SP53 **New spells 5, Wind, are approved** ("Approved"), as drafted in `Docs/Port-Tasks/12_Spell_Rework/New-05-Wind.md`.
- SP54 **New spells 6, Lightning, are approved** ("Approved"), as drafted in `Docs/Port-Tasks/12_Spell_Rework/New-06-Lightning.md`.
- SP55 **New spells 7, Ice, are approved** ("Approved"), as drafted in `Docs/Port-Tasks/12_Spell_Rework/New-07-Ice.md`.
- SP56 **New spells 8, Holy, are approved** ("Approved"), as drafted in `Docs/Port-Tasks/12_Spell_Rework/New-08-Holy.md`.
- SP57 **New spells 9, Dark, are approved** ("Approved"), as drafted in `Docs/Port-Tasks/12_Spell_Rework/New-09-Dark.md`.
- SP58 **New spells 10, Nature, are approved** ("Approved"), as drafted in `Docs/Port-Tasks/12_Spell_Rework/New-10-Nature.md`.
- SP59 **New spells 11, Death, are approved** ("Approved"), as drafted in `Docs/Port-Tasks/12_Spell_Rework/New-11-Death.md`.
Asked while the Blood new spells waited for review (2026-11-12; the user: "Is it possible to apply some element-specific
status-effects outside of their element? Like for example Boiling Blood that burns the target? Are there more spells
like that where it would be possible?"):
- SP60 **Borrowed statuses:** a spell may apply another element's status where it fits; the status keeps its own
  element (damage type, immunities), reactions follow the spell's element, augmentation treats it as the spell's own,
  and it costs a little power. Fourteen spells borrow, the list proposed and approved as it stood (the user: "If this
  draft would be the same as your list above, i already approve it"): Boiling Blood and Sacred Flame Burn, Freezing
  Spray and Mudslide Soak, Riptide, Boulder and Thunderclap put Off-Balance, Grave Chill Chills, Shadow Rend, Razor
  Squall, Crystal Shards and Briar Volley make Bleed, Hellfire Wave Hexes, Spore Cloud Withers. Their batches (approved
  or not) were updated to match; the rules and the list are in `Docs/Port-Tasks/12_Spell_Rework/Element-Statuses.md`,
  "Borrowed statuses". (Offered too: only Boiling Blood, or keeping statuses to their element.)
- SP61 **Fourteen more borrow** (the user: "Are there any more spells out of all existing ones that an other status could
  apply to?"; asked with the list, the answer "Add all 14"): Prismatic Bolt (the status of the element it strikes as),
  Ashfall, Sandblast, Tsunami and Umbral Hook (Off-Balance), Meteor Spire and Dawnbringer (Burning), Avalanche and Pale
  Requiem (Chilled), Sky Scythe, Icicle Volley and Thorn Tyrant (Bleeding), Raging Storm and Crimson Rain (Soaked):
  twenty-eight of the 549 spells in all. (Not none of them.)
- SP62 **New spells 12, Blood, and the borrowed-status lists are approved** (the user: "Otherwise both drafts are
  approved", then the fourteen more added): all 168 new spells are approved (`Docs/Port-Tasks/12_Spell_Rework/New-01-Basic.md`
  to `New-12-Blood.md`, SP49–SP59, SP62).
Asked before the two classes (2026-11-12):
- SP63 **Weavings sit outside the 10 ranks:** at most one element weaving, one per scaling stat and one tier raise per
  spell, unlocked by Spellweaver levels, costing only money (SP27's prices). (Not 2 ranks each, not one weaving of any
  kind per spell.)
- SP64 **The Ritual Caster's delay:** 1, 2 or 3 turns, each cutting the spell's Mana cost by 30% (30%, 60%, 90%); the
  spell goes off at the start of the caster's turn that many turns later. (Not 1–2 turns at 40%, not 1–4 at 20%.)
- SP65 **Only a stun breaks a ritual** (or anything else that stops casting); damage alone doesn't. A broken ritual's
  Mana is lost. (Not a stun or a heavy blow, not never.)
- SP66 **A ritual's AP is paid when it begins;** when it goes off it costs no AP, and if its target has fallen it
  strikes another random enemy (a heal or buff another random ally). (Not AP when it fires, not a fizzle.)
- SP67 **The classes give stat bonuses, and their mechanics sit in the one passive and the one skill** (the user, on the
  first class draft: "Classes should also give appropriate stat bonuses. Most of the class features for both classes
  are things that would classify as their own skill/passive"): the second draft gives the levels between them stat
  bonuses (Intelligence, Wisdom, Mind, spell power, maximum Mana, Mana cost), and folds each class's mechanics into its
  passive (Spellweaving, Rituals: both growing with the class level, which keeps SP63's weavings "unlocked by
  Spellweaver levels") and its capstone skill (Weave in Battle, Grand Rite).
- SP68 **A passive applies in full when it is gained** (the user, on the second draft: "Both passives are too weird. A
  passives effect always apply immediatly, not after another class level has been reached"; then asked where): the
  Spellweaver's **Spellweaving at Level 2** with everything at once (augmenting and resetting anywhere for 20% less,
  element, scaling and tier weaving, woven spells +10% power; the user's own level, offered Level 1, 4 or 7), which
  replaces SP63's "unlocked by Spellweaver levels"; the Ritual Caster's **Rituals at Level 1** in full (delays of 1–3
  turns, +10% power per turn waited) with **one ritual** waiting at a time (not two, not at the capstone). Grand Rite,
  with one ritual, sets it off at once with the power of a full 3-turn wait.
- SP69 **The two classes are approved** ("Approved"): the Spellweaver (7 levels, purple) and the Ritual Caster (5 levels,
  blue) as in `Docs/Port-Tasks/12_Spell_Rework/Classes.md`, with its proposals (the Spellweaver's discount adding to
  the Institute's and the Church's, up to 50%; a ritual augmented like any spell, Augmentation's Mana cost first); added
  to the end of task 10's drafts (175 classes). **Task 12's design is complete.**

**Decisions for task 11, New Races (2026-11-11, a cloud session; the user: "You can now start Task 11"; the task is
`Docs/Port-Tasks/11_New_races.txt`).** Asked before any work, after reading the old game's races (`objects/races.json`:
stat modifiers adding up to about 0, one passive, a seal icon; four male and four female looks each in
`scripts/sprite-catalog.js`; recruit names in `scripts/companions.js`; an accent colour) and its racial classes:
- T1 **Where:** the races, their icons and looks go into the old game now; the three racial classes are added to task
  10's drafts for the port (`Docs/Port-Tasks/10_Class_Rework/`), since they follow task 10's reworked race classes,
  which exist only there. (Not all in drafts for the port, not all in the old game.)
- T2 **Half-Beast's looks:** one race whose looks vary by beast, one shared racial trait. (Not wolf-kin only, not a
  beast chosen at creation with its own trait.)
- T3 **Merfolk's look:** legs on land, with fin ears, scales and webbed hands, so armour and boots fit as everyone's.
  (Not the enemies' fishtail.)
- T4 **Goliath's size:** a head taller than humans and heavy-built, with giant-blooded marks (stone-grey skin,
  rune-like markings), using the same gear. (Not giant-size.)
- T5 **Art:** simple placeholders, the icons (seals) and the looks alike, to be remade in the port, as the guild
  interiors were. (Not in the six seals' finished style.)
- T6 **Review:** question by question, not through a draft file.
- T7 **Recruits:** the new races appear among the tavern recruits too, with their own names.
- T8 **Merfolk's passive:** kept (Fishman Physiology: 20% less Water spell damage, 10% more Fire), shared with the
  merfolk enemies. (Not a new trait for both.)
- T9 **Half-Beast's stats:** "balanced feral": Strength, Vitality, Dexterity, Wisdom and Speed +1; Mind −1,
  Intelligence −2, Luck −2. (Not the agile hunter, not the brute.)
- T10 **Half-Beast's passive: Natural Claws:** its unarmed attacks are claws that grow with its level. (Not Feral
  Instinct, not Keen Senses.)
- T11 **Goliath's stats:** "mighty and slow": Strength and Vitality +3, Luck +1; Mind, Dexterity and Speed −2,
  Intelligence −1. (Not the steadier-minded spread.)
- T12 **Goliath's passive: Giant's Blood:** maximum HP +10%, Armor +5%, Evasion −10%, a lighter Large Form. (Not
  Mighty Frame, not Stone Hide.)
- T13 **The claws count as unarmed:** 1 AP, every unarmed bonus applies (Monk, Brawler, Martial Artist), a little
  stronger than fists and growing with level. (Not a 2-AP natural weapon like the Beast class's, without unarmed
  bonuses.)
- T14 **Half-Beast's beasts:** wolf, fox, bear and lynx, two looks each. (Not wolf, bear and a griffon-feathered kin;
  not wolf, fox, lynx and boar.)
- T15 **Merfolk's stats:** kept as the enemies' (Strength +1, Vitality +3, Mind +1, Dexterity +2; Intelligence −2,
  Speed −1, Luck −2). (Not brought to 0.)
- T16 **Recruit names:** written by me in each race's style. (Not given by the user.)
- T17 **The racial classes** (for task 10's drafts; Level 30 and the race, 3 levels, no colour, a passive at level 1
  and a skill at level 3, like the five existing ones): Half-Beast **Wildheart** (Wild Blood: claws +10% damage, Speed
  +5%; Strength and Dexterity +5%; Unleash the Beast: 3 turns of +20% claw damage and +15% Speed, once per battle);
  Merfolk **Deepcaller** (Call of the Deep: Water spell power +15% and no more Fire weakness; Vitality and Mind +5%;
  Maelstrom: Water damage to every enemy and 15% less Speed for 2 turns, once per battle); Goliath **Peakwarden**
  (Unmoving: 10% less damage while Guarding, can't be slowed; Armor +10%, Vitality +5%; Mountain's Shelter: every other
  ally takes 15% less damage for 2 turns, once per battle). (Not Packblood, Tideborn or Giantkin.)

**Decisions for task 10, Class Rework (2026-11-10, a cloud session; the task is `Docs/Port-Tasks/10_Class_Rework.txt`).**
The user had the task read but not started ("Inform yourself of this task, don't start it yet"), then gave C1–C5 as
notes to keep; C6–C8 were asked the same day to settle them, and C9–C12 answer what was still open. Nothing is built
yet.
- C1 (replaced by C23: the port builds them, not the old game) **Where:** the classes are built in the old game, as
  tasks 1–9 were; the faithful port brings them over.
- C2 **Enemies with classes:** the current enemies that use the old classes (enemy files with class levels, the
  bosses' `BOSS_CLASSES` of task 7, L29) need a full rework, but that happens during the game port, not in this task
  ("Open questions for later milestones", "At port time").
- C3 **Every class is reviewed:** all 130 current classes and every new one are gone through and listed, even where
  nothing changes.
- C4 **`../old-game/classes/newc/`:** its files are ignored, except seven, which are added as new classes too:
  Chronicler, Shaman, Elder Shaman, Trickster, Awakened, Warden and Scout. They count toward the task's 15 classes of
  my own. Ignored: the drafts there for classes on the task's list (Acrobat, Blade Dancer, Bruiser, Hotshot,
  Infiltrator, Mastersmith, Smith; the empty Juggernaut, Tinkerer and Vanguard; Explorer and Spell Sparkler in
  `newc/IGNORE/`), which still come from the list, and Runesmith, Temperer and the template.
- C5 (replaced by C14: one draft) **The review is done in draft files, in two rounds, both with every class, the current ones and the new ones of
  this task:** first draft, every class with its identity and its number of levels; when that is done, a second draft,
  every class with its requirements and its rarity (colour). For the new classes this is how the task's four
  questions (identity, levels, then requirements, rarity) are asked.
- C6 **Classes of my own:** 8 more besides the seven of C4, so 15 in all, as the task says. (The user's note said 9;
  asked: 8.) The new classes are then 40 (41 before C9): the task's 25 other names, the seven of C4 and 8 of my own.
- C7 **The seven of C4 are names only:** everything about them is proposed fresh. Awakened's and Warden's filled-in
  drafts are not used. (Not their files' identity, levels, requirements and colour.)
- C8 **Where the drafts go:** `../old-game/Docs/`, beside the old game's notes, while under review (moved to
  `Docs/Port-Tasks/10_Class_Rework/` once approved, C23, C31). (Not `Docs/Port-Tasks/10_Class_Rework/`
  as task 9's draft was.)
Asked the same day about what reading the old game turned up:
- C9 **Poisoner** already exists (`classes/Poisoner.json`, from the earlier batch of 32 new classes that
  `newc-browser.js` checks): it is dropped from the task's list of new classes and reworked like every other current
  class.
- C10 **"Ascendend"** in the task's list is a misspelling: the class is **Ascended** (like Enlightened and Awakened; not
  Ascendant). The task's text is corrected to it, as task 7's names were (`Docs/Port-Tasks/README.md`).
- C11 **No class is removed** in this task, so every enemy keeps naming classes that exist until the port reworks them
  (C2; the old game refuses an enemy file naming a class it doesn't have, `validateEnemy` in
  `../old-game/scripts/combat.js`).
- C12 **Saved characters are ignored:** no one will play the pre-port version of the game, so nothing is done for saves
  with more levels in a class than its new maximum.
Said while draft 1 was written (the user's go for it, 2026-11-10):
- C13 **The draft's form:** each current class's identity is drawn from all its features, its passives and skills
  included, but the draft doesn't list the passives and skills.
- C14 **One draft, not two** (the user, after seeing draft 1: "With the draft being structured like this, I see no
  reason to do a second draft"): identity, levels, requirements and rarity of every class in one file, which the user
  then reviews properly. (Replaces C5's two rounds; draft 1 was folded into it.) It is
  `Class-Rework-Draft.md` (now in `Docs/Port-Tasks/10_Class_Rework/`, C31; made by `~/.cache/stat-fick-build/claude-work/class-rework/make_draft.py`,
  which checks that every class file appears once and that the new classes' required classes exist; the file is the
  source now, edit it directly). Proposed there, for the user to approve: Scavenger 7 → 5 levels (the only change of
  levels); eight identities sharpened where two classes do the same thing (Champion, Bulwark, Cleric, Paladin,
  Oathsworn, Templar, Assassin, Archivist); every current requirement kept (none needs changing); nine rarities raised
  (Avatar, Cardinal Priest, Great Mage, Chaos Cultist, Joker, Dragonkin and Vampire to blue; Madman and Sharmat to
  purple), as the task lets me ask; 40 new classes with identity, levels, requirements and rarity, among them my eight
  (Field Medic, Sentinel, Beast Tamer, Sunderer, Camp Cook, Leywalker, Nightwalker, Mentor). Rarity across the 170:
  116 without a colour, 38 blue, 13 purple, 3 gold.
- C15 **Identities: a short playstyle** (the user, the same day, first "a proper small explanation of what the class
  does", then, after seeing it: "I don't need a description that detailed ... a short description of this class's
  playstyle without mentioning its skills/passives and not mentioning specific stat gains"): one or two sentences on
  how the class plays; never its skills or passives (they can change), never specific stat gains. They live in
  `~/.cache/stat-fick-build/claude-work/class-rework/identities.py` beside `make_draft.py`; the draft is the source now.
The user's review of the draft (2026-11-10; their notes, "E-Notes", on 17 classes, everything else accepted as drafted):
- C16 **The notes, applied:** rarity raised: Death Paladin, Nullblade, Plaguebinder, Jester and Jack of all Trades to
  blue; Vampire Lord and Joker to purple; Avatar to purple (not blue as I proposed); Madman and Sharmat to gold (not
  purple). Element Siphon renamed **Elemental Siphon** (its id `element-siphon` stays, as Juila's did when her name was
  corrected). Poisoner remade to use the game's poisons (task 9). Bruiser's identity: hits harder the higher its
  maximum HP. Spell Sparkler blue, its requirement a little easier (3 spells in one turn 5 times, not 10). Juggernaut's
  identity also: its turns come sooner. Beast Tamer's requirement counts every Beast-class enemy (in case more are
  added). **Unreality: the only red class, a new rarity above gold**, needs Sharmat and Madman at their maximum level,
  rewrites the rules of reality, 3 levels. Rarity across the 170 now: 109 without a colour, 42 blue, 13 purple, 5 gold,
  1 red. Each note stands word for word under its class in the draft.
Asked about the notes the same day:
- C17 **Unreality's requirement:** Sharmat 3 and Madman 3 only, no level or other class of its own (Ur-Mat's gem and the
  0.05% Shadow Crystal make it late anyway). (Not also Level 60, not also Dreamweaver 5.)
- C18 **Bruiser's requirement:** Level 15, Warrior 5, Vitality is your highest stat (the old "win 10 battles in which you
  fell below half HP" fitted the old identity). (Not kept, not the most maximum HP in the party.)
- C19 **Beast Tamer tames animals only** (wolves, bears, griffons and animal kinds added later), though its requirement
  counts every Beast-class enemy: 49 enemies carry the Beast class, every dragon (Anatemis too), the treants and others
  among them. (Not every non-boss Beast-class enemy.)
The features round (2026-11-10):
- C20 **It starts with a sample of four** (the user: remake one random starting class, one random item-acquired class,
  one random elemental mage and one random class overall, with the old class as the reference and the capstone rule in
  mind). Drawn at random: Warrior, Vampire, Hierophant, Reaver. Proposed in `Class-Rework-Features.md` (now in `Docs/Port-Tasks/10_Class_Rework/`, C31)
  (old and remade level by level, with why); not built until approved. It also tries out rules for the rest, for the
  user to judge: no filler levels, once-a-day skills once per battle unless they are big bursts, no self-defeating
  penalties, power by rarity, and Hierophant's shape as the template for all twelve elemental mages.
- C21 **The sample is approved** ("Otherwise, this draft is good"), its rules with it, and one more the user forgot:
  **a class has exactly one passive and one skill.** Exceptions: the twelve elemental mages and the classes acquired
  by an item (Dragonkin, Lich, Madman, Sharmat, Vampire), and the Vampire Lord (C24). Today's classes with more
  (Druid, Ki Warrior, Paladin, Psykic, Sharpshooter, Summoner) or with none of one (Jack of all Trades, Trap Layer,
  Trap Master) are brought to one of each in their remakes.
- C22 **The rest, group by group:** a few of the draft's groups at a time, added to the features file for the user's
  review, the new classes last; the user's notes on one batch shape the next. (Not all current then all new, not all at
  once.) Batch 1 (the four starting classes but Warrior, the melee fighters but Reaver) approved as written
  (2026-11-10, "Approved. Continue with the next"). Batch 2 (the knights and defenders, the holy warriors, the unarmed
  fighters) approved the same day but the Ki Warrior (C26); the revised Ki Warrior taken as approved when the user went
  on without notes ("Go ahead"). Batch 3 (the archer's path, the rogue's path, weapons and spells together) approved the
  same day, but the Thief's Grand Theft still triggers on a critical hit, as before (the user's note; the draft had let
  any hit steal); its new share of the enemy's money stays. Batch 4 (the mage's path) approved the same day. Batch 5
  (the eleven other elemental mages on the Hierophant's template, the masters of elements) approved the same day, but
  the Stormcaller peaks at +100% spell power as before (the user's note): Storm Rhythm up to 25 charges of 4% (the
  draft had 10 of 3%). Batch 6 (priests and healers, summoners and dark pacts, leaders and minds) approved the same day,
  but the Summoner's Overprotective becomes a chance (35%) that a random summon of its intercepts a single-target attack
  aimed at it, "that way enemies can use it too" (the user's note; the draft had made enemies far less likely to attack
  it). Batch 7 (luck, the road, trade and the guild) approved the same day, but the Jester's 6-sided Luck rolls once a
  battle and pays only on a six (the user's note; the old game, and the draft, let it reroll for free until a six).
  Batch 8 (the race classes, the classes from rare items, the legends and the rest), the last of the current classes,
  approved the same day, but the Dragonkin's Dragon's Breath makes better use of the 23 Dragonbreath spells (the user's
  note): it makes the next one free, 40% stronger and its weakening a turn longer (the draft had a fire attack of its
  own). Every current class is through. Batch 9, the new classes part 1 (the first twelve of the task's list), written
  for review.
- C28 **Requirements that a turn's Action Points must allow** (the user asked whether Hotshot's and Spell Sparkler's
  requirements are achievable; checked in the code: a turn has 5 AP, a weapon attack costs 2 (unarmed 1), most spells 3
  and eight Tier 1–2 spells 2; only the Draught of Haste, +1 AP a turn for 3 turns at 9,000 silver, adds AP).
  Hotshot: "make 3 ranged attacks in one turn" needed 6 AP; it now requires hitting 2 different enemies with ranged
  attacks in one turn, 25 times (not defeating 3 with ranged attacks in a battle, not 2 ranged attacks in a turn).
  Spell Sparkler: three spells in a turn are possible only through Spellcaster 5's Quickened Spell (2 + 2 + 1 AP) or a
  Haste draught; Spellcaster 5 joins its requirement so the way is clear (not kept as it was, not 2 spells in a turn).
  The same check found Hotshot's Quick Draw too strong (every shot at 1 AP and 75%, five a turn); revised before review
  to one full shot and then 1-AP half shots. The other 38 new classes' requirements checked the same way: all within
  reach. Batch 9 approved after it (2026-11-10). Batch 10, the other thirteen of the task's list, written for review.
- C29 **The Mastersmith's level 1** (the user asked what "reforging gives you two results to choose from" means; it
  meant nothing: reforging isn't random, the player picks the second and third parts, up to the main part's rarity, and
  the main part, level, slots and runes stay; `reforgeOptions` in `../old-game/scripts/forge-engine.js`): when the
  Mastersmith reforges, the new parts can be one rarity above the main part's. (Not changing the main part too, not
  half-price reforging.) The Smith's Field Forge follows the rules of the anvil the item would need.
- C30 **The Seeker's level 4** (the user asked whether it was redundant; it was: the hit chance is Accuracy ÷ (Accuracy +
  Evasion), `weaponHitChance` in `../old-game/scripts/combat-engine.js`, so 15% less enemy Evasion is just more Accuracy
  in a class that already has it and can't-miss features, and a Search quest's fight starts at its marked spot with no
  search time, G20): the guild's Search quests give the Seeker 25% more money and Reputation. (Not ignoring evasion
  buffs, not more damage after a miss.) Batch 10 approved after it (2026-11-10). Batch 11, the last (the seven newc
  classes and my eight), approved as written (2026-11-11); with it every class has its approved features.
- C31 **The drafts moved, task 10's design done** (2026-11-11, after the last batch's approval, as C23 set): both drafts
  went from `../old-game/Docs/` to `Docs/Port-Tasks/10_Class_Rework/`, with a README there as task 9's folder has;
  `Docs/Port-Tasks/README.md` lists task 10 as designed for the port. The scripts that first made the draft
  (`~/.cache/stat-fick-build/claude-work/class-rework/`) are not kept: the two files are the source.
- C32 **What the port must do with them** (the user, 2026-11-11: "I want the port to note the following: Classes are
  unchanged in the old game. During the port, the classes in the draft are added. During porting, every class needs to
  be inspected for possible errors and inconsistencies. After the port, every class feature needs to be tested so it
  works as intended."): recorded under "Open questions for later milestones", "At port time", in
  `Docs/Port-Tasks/README.md` and in `Docs/Port-Tasks/10_Class_Rework/README.md`.
- C27 **The Psykic is an exception to the one-skill rule too**, like the Ki Warrior (asked before batch 4): its four
  skills stand in for the spells it doesn't know, with one passive. (Not folded into one skill.)
- C26 **The Ki Warrior is an exception to the one-skill rule** (the user: "I wanted it to have many skills to simulate a
  spell replacement. Overflowing Ki can stay, but add 2 more skills to that class that use Ki points"): Ki Focus, plus
  Ki Blast (2 Ki, one enemy) and Ki Wave (3 Ki, every enemy) at levels 5 and 8, its own attacks paid with Ki and scaling
  on Strength and Intelligence; Overflowing Ki stays its one passive. The automatic Ki-to-Mana of the first version
  gives level 5 to Ki Blast. Revised for the user's review.
- C23 **Not built in the old game** (the user: "The newly approved classes should not be implemented into the old game.
  They are added only on game port, so after I approved all classes, keep the drafts in a good location and note this
  down somewhere"): the old game's classes stay as they are; the port builds the reworked set from the approved
  drafts. Replaces C1. When every class is approved, `Class-Rework-Draft.md` and `Class-Rework-Features.md` move from
  `../old-game/Docs/` to `Docs/Port-Tasks/10_Class_Rework/`, beside the task, as task 9's approved draft sits in
  `Docs/Port-Tasks/9_Potion_Rework/` (and `Docs/Port-Tasks/README.md` lists task 10 as left for the port). (Not after
  each batch, not at the end in the old game.)
- C24 **The Vampire Lord is an exception** to the one-passive-one-skill rule, like the Vampire it grows from (it needs
  Vampire 4, not an item). (Not following the rule.)
- C25 **The enemy-only classes stay outside the rule:** Raid Boss (unobtainable), and Beast, Great Beast and Monster
  (for races players can't pick); the enemies' classes are reworked in the port anyway (C2). (Not given a passive and a
  skill each.)
Still to ask (nothing assumed):
- The red rarity's look (Unreality's colour in the class list and details, and the Limitbreaker's since task 13, NC6),
  when the port builds the classes (C16, C23).
Kept in mind:
- (Moot since C23: the old game's class files don't change.) `classes/Black Knight.json` is read by the engine's tests
  (`LooseRecordTests`); if it changes, `Tools/Scripts/test.sh`
  must run. The class files are hand-formatted: edit them keeping their layout, never through `json.dump`
  (`../old-game/Docs/Notes.md`).
Facts found (2026-11-10): 130 class files (104 without a colour, 18 blue, 6 purple, 2 gold: Hero and Demon Lord; Raid
Boss unobtainable; Beast, Monster and Great Beast need a race players can't pick). Ten break the task's capstone rule:
Assassin, Barbarian, Cleric, Cultist, Jack of all Trades and Vampire have their passive or skill before the last level;
Beast, Monster, Trap Layer and Trap Master have neither. 18 have more than one (the twelve element mages two skills
each, Druid, Ki Warrior, Paladin, Psykic, Sharpshooter, Summoner). 174 enemy files carry class levels.

**Decisions for the move to GitHub (2026-10-30):**
- One private GitHub repo with two folders: `engine/` (the engine and port, formerly `Stat Fick Source/`) and `old-game/` (the JavaScript game, formerly `Stats/`).
- On this PC both move into one repo folder, `/run/media/system/M.2_2TB/Stat Fick Repo/`, which becomes the only working copy (scripts, docs and notes follow the new paths).
- Remote work: Claude Code cloud sessions (also from the phone app) and a Windows PC. The cloud gets a setup script (no GPU: software Vulkan). Windows must build, run and test (PowerShell scripts, test fonts from the repo); Chromium reference captures stay Linux/cloud only.
- The project notes kept in Claude's local memory move into the repo docs (cloud sessions don't see that memory). The reference source cache stays out (re-downloadable).
- Git workflow: cloud sessions push their own branch and open a pull request that the user merges on GitHub; sessions on the PC commit to `main` and push. The repo goes into the user's existing, empty private GitHub repo `github.com/Vatrix33/statfick`; commits carry `meistervatrix@gmail.com`; this PC logs in with the GitHub CLI (`gh`).
- Downloads (2026-10-30): everything on GitHub stays private. The old game goes up as a release in the private repo (Linux and Windows zips: the executable with the game files it reads); for others, the user shares the same zips through another site with a secret link.
- *Note (2026-12-05):* the repo was recorded as private here on 2026-10-30; on 2026-12-05 the manager found it public
  (GitHub's event list shows no change of visibility since 2026-11-03, the oldest event it keeps, so it was public at
  least since then, likely since it was made on 2026-10-23), and the user, asked by the question tool, answered "Public is
  intended": it is public on purpose (`../CLAUDE.md`, "Git"). Its one published release, `old-game-2026-10-16`
  (published 2026-10-30, two assets), is public with it.

## Progress

- **M0 is done** (2026-10-16):
  - `Statventure.slnx`, `Directory.Build.props`.
  - `Tools/Scripts/env.sh`, `build.sh` (shaders, then the solution), `test.sh` and `accept-golden.sh`.
  - `Tools/ShaderCompiler`: `Engine/Statventure/Shaders/Source/*.vert|frag|comp` become `Shaders/Bin/*.spv`, embedded. `*.glsl` files are includes. (Since GM2-P51, 2026-12-03, run by the engine's own build, by content: `Docs/Renderer-3D.md`, "The shaders' build".)
  - `Core/Log`, `Core/NativeLibraries`, xUnit tests.
- **M1 is done** (2026-10-16):
  - **Platform:** `Platform/Window` (GLFW; logical units versus pixels; cursors, clipboard, fullscreen) and `Platform/Input` (an event queue plus state).
  - **Device:** `Graphics/GpuDevice`.
    - Vulkan 1.3: dynamic rendering, sync2, descriptor indexing, buffer device address, a timeline semaphore.
    - VMA memory.
    - Deferred release scopes: anything released while recording waits for that recording's submission.
    - `Immediate`, and frames in flight with a per-frame upload buffer.
  - **Resources:**
    - `GpuBuffer`: Device, Upload or Readback memory, all with device addresses.
    - `GpuImage`: tracks its layout; upload, mipmaps by blitting, readback.
  - **Pipelines and textures:** `Bindless` (16384 textures, 6 samplers, white texture at index 0), `ShaderLibrary` and `PipelineCache` (one shared layout: bindless set 0 plus 128 bytes of push constants; blend modes; vertices pulled from buffers).
  - **Drawing and presenting:** `CommandList` (barriers, dynamic rendering, copies) and `Swapchain` (UNORM, rebuilds itself).
  - **Loop:** `Core/Application` (main loop, minimize handling, frame capture to PNG).
  - **Images:** `Imaging/ImageFile` (stb load, PNG save).
  - **Sandbox:** `Samples/Statventure.Sandbox` (`--capture file.png`).
  - **Tests (13):** a headless GPU fixture; golden images in `Tests/Statventure.Tests/Golden` (renders that don't match go to `Actual/` for review); a real window and swapchain test.
  - **Display scale:** the engine follows the scale GLFW reports. It reported 1 for this display at first; since 2026-10-23 it reports 1.65 (KDE Wayland, fractional scaling).
- **M2 is done** (2026-10-16), in `Canvas/`. 36 tests.
  - **Canvas:** records in logical units at any scale and renders through one instanced pipeline (`canvas.vert`/`.frag`).
    - Rounded boxes: per-corner elliptical radii, per-side border widths, dashes as Chromium draws them (2w dash, w gap, spread evenly).
    - Linear, radial and repeating gradients.
    - Outer and inset box shadows (σ = blur / 2).
    - Images, coverage (glyphs, paths), rounded clips, 2D transforms, per-draw colour filters, multiply and screen blending.
    - Layers: opacity, the CSS filter chain (blur, drop-shadow with σ = value, colour matrices) and backdrop blur (mirrored edges).
  - **Paths:** `Path` (SVG path-data parser, arcs, flattening to 0.1 px), `PathRasterizer` (exact area coverage, nonzero/even-odd, stroker with joins and caps), and a path cache in `TextureAtlas` (R8 shelf-packed pages, which the glyphs will share).
  - **Browser references:** `Tests/.../Canvas/ReferenceScenes.cs` defines scenes in CSS/SVG plus canvas calls. `Tools/Scripts/make-css-references.sh` renders them in the old game's test client into `Golden/css-*.png`. All five scenes match within tolerance 12 / 1%.
  - **Review tools:** `Tools/Scripts/diff-images.py` shows reference, render and difference; `STATVENTURE_KEEP_RENDERS=1` keeps renders.
  - **Performance:** 20,000 primitives record in 4 ms; the whole frame takes 6 ms.
- **M3 is done** (2026-10-16), in `Text/` plus `Canvas/CanvasText.cs`. 42 tests.
  - **FreeType:** own bindings (`Text/FreeType.cs`, FreeType 2.14.3 layouts; `CLong` for C long; the glyph slot has `glyph_index` after `next`).
  - **Fonts:** `FontFace` (FreeType plus HarfBuzzSharp) and `FontLibrary` (CSS font matching, synthetic bold when 600+ is asked of a ≤500 face, synthetic oblique, per-character fallback families).
  - **Rasterizing:** `GlyphRasterizer` follows the system's hinting; fake bold is ppem/24, fake italic a 1/4 shear; quarter-pixel offsets.
  - **System settings:** `FontRenderSettings.System` reads fontconfig through `FcFontMatch` (here: RGB subpixel, slight hinting, default LCD filter) or Windows font smoothing.
  - **Layout:** `TextLayout` handles white-space modes, text-transform, HarfBuzz shaping with fractional advances (as Blink), and wrapping at spaces and dashes with hanging spaces. It also does `overflow-wrap: anywhere`, Blink line boxes (rounded ascent, descent and gap; top half-leading floored), alignment, ellipsis that keeps the preceding space, line clamp, and min/max-content widths.
  - **Canvas text:** glyphs are cached in the atlas. LCD subpixel text uses dual-source blending (`canvas_lcd.frag`, `BlendMode.DualSourceLcd`), only straight on the target with no layer, filter, blend or rotation; otherwise grayscale.
  - **Mask gamma:** Skia's mask-gamma formula with fitted gamma 1.4 / contrast 0.64. Glyphs are placed at quarter pixels (as the game's Chromium does).
  - **Browser reference:** the css-text scene matches Chromium (0.28% of pixels beyond 40 levels).
  - **Not covered yet:** rotated text draws axis-aligned glyph quads; carets and hit testing come with M5.
- **M4 is done** (2026-10-17). Styles, the box tree, layout, painting, transitions and animations, and incremental updates. 129 tests.
  - **CSS:** `UI/Css` (tokenizer, parser, selectors and matching) and `UI/Style`:
    - `Properties` (+ `.Shorthands`): every property the game's stylesheet uses, with parsing, shorthands, aliases and logical properties. The game's sheet has no unknown properties (a test checks this).
    - `Stylesheet` prepares declarations once: shorthands expanded, invalid values dropped, var() kept for later.
    - `StyleEngine`: a rule index per media environment; the cascade (UA, author, style attribute, !important, presentational hints); custom properties with cycles; var() substitution, also in shorthands; CSS-wide keywords; blockification; pseudo-elements (::before, ::after, ::placeholder, ::selection); keyframes.
    - `UserAgentStyles`: the parts of Chromium's html.css the UI uses.
  - **DOM:** `UI/Dom/UiDocument` (invalidation and the update: styles, boxes, layout, paint) and `Markup` (an HTML fragment parser and serializer, as innerHTML). Elements have sibling links and version counters (attributes; anything in the subtree) for caches.
  - **Layout:** `UI/Layout`:
    - `BoxBuilder` builds the box tree: anonymous blocks and items, ::before/::after, list markers (outside and inside), closed details, containing blocks.
    - `LayoutEngine`: block flow with margin collapsing, widths and heights (box-sizing, min/max, aspect-ratio), scroll containers and scrollbars (15 px, thin 10 px, gutter), viewport scrollbars with overflow propagation, positioned boxes (static positions aligned in flex and grid), relative offsets, intrinsic sizes, centred button content.
    - `InlineLayout`: white space, shaping (ligatures off under letter-spacing, tabular-nums), break opportunities, inline box fragments, atomic inlines, vertical-align (sub/super in LayoutUnits), text-align (overflowing lines start-align), justify, ellipsis (keeps the space before it), line clamp (hidden lines still laid out), hanging preserved spaces, br and newline fragments.
    - `FlexLayout` (CSS Flexbox §9, automatic minimum sizes from content, wrap-reverse) and `GridLayout` (placement, auto-fill/fit, named lines and areas, the track sizing algorithm with definite, indefinite and min/max-content modes).
    - `ReplacedContent`: images, canvases, inline svg (viewBox ratio), and form controls sized as Chromium does (text fields fitted for Lato and STIX at 10–30 px, selects measured word by word, checkbox/radio/range baselines).
  - **Font rounding:** ascent, descent and line gap round halves up, as Skia does (it was banker's rounding before).
  - **Browser comparisons:**
    - `Tests/.../Ui/LayoutFixtures.cs` has 36 fixture pages. `Tools/Scripts/make-layout-references.sh` measures them in the old game's Chromium (152) into `Golden/layout-reference.json`. Every element box and text fragment matches within 0.5 px.
    - `Tools/Scripts/make-game-references.sh` drives the old game through 11 screens (sheet, seven modals, shop, map, combat; transforms and animations frozen). It stores the markup and the measured boxes in `Golden/game-ui.json.gz`, and the stylesheet in `Data/Game/styles.css`. All 11 screens match box for box.
    - Symbols missing from Lato and STIX come from system fonts in Chromium. The test emulates that: fontconfig, plus a table of the fonts Chromium picked for the game's 20 symbols.
  - **LayoutUnits:** Blink lays out in 1/64 px fixed point. The engine truncates as Blink does: resolved lengths, number line-heights, flexed sizes, grid fr and distributions, and text item widths rounded up. Pixel snapping then rounds box edges the same way. At 0.02 px tolerance, 37 of 49 comparisons match exactly.
  - **Painting:** `UI/Paint/UiPainter` (+ `.Content`, `.Controls`, `.Svg`):
    - Appendix E paint order with stacking contexts (z-index, flex/grid item z-index), positioned layers and atomic inlines as pseudo-contexts.
    - Scroll-container clips (also for out-of-order layers), transforms (transform, translate, rotate, scale), opacity/filter/blend layers, backdrop blur, clip-path inset and clip rect.
    - Backgrounds: colours, gradients (stop resolution, radial ending shapes), url and SVG images, size/position (3/4-value syntax)/repeat, background-attachment fixed, root/body propagation to the canvas.
    - Borders with per-side colours and styles (new canvas `DrawBox(BorderSides)`; sides meet on the corner diagonals), box shadows, outlines that follow radii.
    - Text: glyph runs (new `Canvas.DrawGlyphs`), text-shadow (blurred via layers), decorations propagated from ancestors, hidden clamp lines.
    - Images with object-fit, inline SVG and SVG images: a vector subset with gradients, transforms, use, viewBox and preserveAspectRatio. SVG images whose rect uses feTurbulence (+ feColorMatrix) render through `Imaging/Turbulence` (the spec's reference algorithm, linearRGB to sRGB).
    - Form controls (checkbox, radio, range, progress, text fields with value/placeholder and the 15 px number spinner, select with chevron), outside/inside list markers and disclosure triangles, classic scrollbars with scrollbar-color.
  - **Screenshot comparisons:** `make-game-references.sh` also stores Chromium's screenshot of every state (`Golden/game-*.png`). `GamePaintTests` paints each state and compares (tolerance 24, at most 3% of pixels; inline SVG art is masked because Blender renders replace it). All 11 pass. Beyond 12 levels: 0.1–1.3% of pixels, mostly glyph edges.
  - **Known approximations:**
    - At fractional font sizes (e.g. 18.72 px), Chromium's text is up to 0.2% narrower. The cause isn't found yet: integer and quarter sizes match exactly, and FreeType's linear and hinted advances both disagree. The game uses mostly integer sizes.
    - Variable fonts' weight axes aren't applied (only system symbol fallbacks are variable).
    - Inside disc/circle/square markers are text-based (the game has none).
    - The inside disclosure marker's width is fitted (1.0593em).
    - Content of closed details isn't laid out. Chromium lays it out invisibly, so the tests skip it.
    - A block inside an inline box makes the inline a block; the game has none, and `UiDocument.LayoutDiagnostics` reports any.
  - **Animations:** `Style/AnimationEngine` and `Style/Interpolation`.
    - @keyframes with per-keyframe easing; iteration count, direction, fill mode, delay (also negative), play state.
    - Transitions start from the value shown and stop when no longer listed.
    - Interpolation: premultiplied colours; transform lists pairwise or through 2D matrix decomposition; filter and shadow lists; clip-path inset; visibility.
    - Paint-only values are written into the shown style in place; layout values relayout the element; inherited values restyle the children.
    - `AnimationReferenceTests`: 6 fixtures sampled at 10 times match Chromium's getComputedStyle (`make-animation-references.sh`).
  - **Incremental updates:** an update redoes only what a change needs.
    - **Invalidation sets** (`Style/RuleFeatures`): every class, id, attribute and state the selectors name, with how far a change reaches (the element, its descendants, its following siblings). Changes to what :has() arguments look at restyle the ancestors. Attributes decide :checked, :disabled, :placeholder-shown and :any-link. A class, attribute or state no selector names restyles nothing.
    - **Matching:** rules are bucketed by id, class, tag, attribute, root, and the alternatives of :is()/:where(). A counting Bloom filter of the ancestors (as WebKit's) skips selectors whose ancestors can't be there. Structural pseudo-classes and attribute words don't allocate.
    - **Shared styles:** elements with the same matched rules, style attribute and parent style share one computed style. A recomputed style identical to the old one keeps the old instance (so the children's shared styles still apply). Computed styles are never changed after computing; animated elements show a private copy.
    - **Pseudo-elements:** ::before/::after are computed only when a `content` value wins; ::placeholder and ::selection when first asked for.
    - **Style differences** (`Style/StyleDifference`): compiled structural comparisons classify a new style as no change, paint only, layout, or box tree (display, position, content, markers, white-space, becoming a containing block).
    - **Boxes read their element's current style** (anonymous boxes and markers derive theirs again when it changes), so paint-only changes need no box work. Elements keep their boxes: a box-tree change rebuilds that element's boxes and has its parent collect its child boxes again; containing blocks are reassigned in one pass.
    - **Layout cache:** a box laid out again in the space of its last layout, with nothing changed in it, keeps that layout. Changes mark the box and its ancestors; intrinsic sizes and collected inline content stay until then. Flex and grid measure items through a separate cache of measurements, so measuring doesn't undo the final layout.
    - **Scrollbars** of overflow: auto scrollers stay from one layout to the next until the content fits without them, as in Blink (they no longer flip each layout). Positioned boxes are laid out inside their containing block's frame, before its overflow and scrollbars are measured; positioned boxes inside inline containing blocks are laid out too.
    - **Fonts:** glyph coverage per face and character fallbacks are cached; font lookups don't lock on hits.
    - **Painting:** SVG shapes, transforms, id maps and inherited paints are kept until the SVG changes. Layer images of a recording that is never rendered go back to the pool.
    - **Tests:** `IncrementalUpdateTests` changes every game screen at random (classes, text, inline styles, attributes, states, removed, copied and inserted elements) and compares each update with a fresh document of the same tree: every computed style and every box with its lines and items, exactly. `STATVENTURE_INCREMENTAL_ROUNDS` and `STATVENTURE_INCREMENTAL_SEED` widen the search (seeds 0–15 pass). `IncrementalWorkTests` checks the work done through `StyleEngine.StylesComputed` and `LayoutEngine.BoxesLaidOut`.
    - **Benchmark:** `Tools/Scripts/benchmark.sh [state ...]` (`Tools/UiBenchmark`) times the captured screens. Release, this machine:

      | | sheet | combat | shop |
      |---|---|---|---|
      | Cold first update (styles, boxes, layout) | 37 ms | 38 ms | 21 ms |
      | Restyle everything | 4.8 ms | 0.9 ms | 1.4 ms |
      | Relayout everything | 6.8 ms | 0.6 ms | 2.5 ms |
      | Class toggle, paint-only style, unused attribute | < 0.03 ms | < 0.01 ms | < 0.01 ms |
      | Text edit, padding change | 0.15 ms | 0.03 ms | 0.03 ms |
      | Paint and render a frame | 3.3 ms | 2.5 ms | 6.6 ms |

      Before this work, one attribute change took 20 ms on the sheet and a full restyle and layout 130–150 ms.
    - **Known cost:** a box that is measured and then laid out at another size (stretched flex and grid items) is laid out twice when something inside it changes.
  - **Open question for the port:** symbols such as ⚙ ✦ ☾ ↓ ＋ ⚔ ♟ in UI text aren't in Lato or STIX. The decision so far covers ♜ ♡ ◈ ▣ ◌ ◫ ◆ (vector icons). Ask about the rest when porting.
- **M5 is done** (2026-10-17 to 10-30). 496 tests.
  - **Hit testing** (`UiDocument.HitTest`): the painter's traversal records hit regions in paint order (Blink's 1×1 square test for boxes, pixel-snapped rects for text, rounded and overflow clips, opacity 0 still hit, pointer-events, visibility, SVG shapes). `GameHitTests` checks a 10 px grid of `elementFromPoint` on all 11 captured screens.
  - **Events** (`UiEvents`, `UiInput`): DOM dispatch (capture, target, bubble), Chromium's pointer and mouse order, boundary events, :hover and :active chains, clicks, double clicks, auxclick, contextmenu, pointer capture, focus and blur events, :focus-visible, Tab order, Enter and Space activation, fake mouse moves after visual changes.
  - **Scrolling** (`UiDocument.Scrolling`, `UiInput.Scrolling`), from Chromium 152's source (`cc/`, `ui/native_theme`, Blink `scroll/`):
    - Scrollbars are Fluent scrollbars: 15 px (thin 10 px), 18 px arrow buttons, a pill thumb at least 17 px long, `#FCFCFC`/`#8B8B8B`, hovered and pressed `#636363`, scrollbar-color with Chromium's contrast blending. Arrows are triangles filled without antialiasing. `ui-scrollbars` matches Chromium to the pixel except two thumb-corner pixels.
    - Scroll API: offsets clamp (also after layout), the root's are the document's, `ScrollTo`/`ScrollBy`/`ScrollIntoView` (block/inline alignment, scroll-margin, scroll-padding, every scroller out to the document), `ScrollMode` (auto follows scroll-behavior).
    - Animations as cc's: programmatic √distance frames on cubic-bezier(0.4, 0, 0, 1) up to 1.5 s, keyboard 0.15 s, wheel 6–12 frames ease-in-out, retargeted with the current speed, linear autoscroll.
    - Wheel: 500 ms latching, chaining only when a turn starts, overscroll-behavior, Shift turns it horizontal, Ctrl zooms (`ZoomWheel`), only the first event of a turn cancelable. The host converts notches: Chromium 152 scrolls 120 px per notch on Linux and 100 px (3 lines of 33⅓) on Windows.
    - Keyboard: arrows 40 px, Page Up/Down and Space 87.5% of the scrollport, Home/End, from the focused element (else the last pressed one) outwards; text fields keep their keys.
    - Scrollbars: thumb drags, Shift+click jumps, buttons and track scroll and repeat after 250 ms at 20 steps a second, snap-back on Windows only; the page sees mousedown/mouseup but no click; focus only moves to a focusable element.
    - `scroll` events once per frame, `scrollend` when input and animations stop.
    - position: sticky as Blink's StickyPositionScrollingConstraints (against the scroller's content box; the containing block less the sticky box's margins). `ui-sticky` and `ui-sticky-viewport` match Chromium.
    - Scrollable overflow follows Blink's ScrollableOverflowCalculator (end padding after in-flow margin boxes, not after negative-margin children or out-of-flow boxes).
    - CSSOM geometry: clientWidth/Height/Left/Top, scrollWidth/Height, offsetWidth/Height/Left/Top, offsetParent, getBoundingClientRect, getClientRects.
  - **Paint references** (`PaintFixtures`, `make-paint-references.sh`): fixtures screenshotted in the game's Chromium.
  - **Canvas:** box coverage now converts distances to pixels through the affine local coordinates (the distance's own derivatives were wrong on 1 px boxes). Pages get a white base background, as in a browser (`UiDocument.BaseBackground`).
  - **Forms and text editing (#27, done 2026-10-23):** activation, spin buttons, range, search cancel, selects with the game-styled popup, Blink's editing commands, undo, ICU word breaks, mouse and page selection. Painting is matched to Chromium screenshots (`InputPaintReferenceTests`, captured by the input harness):
    - Caret: Blink's caret rect (x = round(x − 0.5) inside the line and editor, as tall as the font; an empty editor's at its start, centred on the line).
    - Selections: Blink's fast selection painting (unselected glyphs, highlight, selected glyphs clipped to it), a space's width more when the line's end is selected (also for `<br>` and preserved newlines), inactive-window colours; decorated text takes Blink's highlight overlay path.
    - Focus rings (`outline: auto`, `UiPainter.Outlines.cs`): OutlinePainter's two strokes (2 px white outside, 2 px outline colour inside, 1 px over a border), corner radii (a themed control's own, author radii, else 3 px), around the union of the outline rects including block ink overflow (children, text, anchors' out-of-flow boxes), right-angle region paths rounded like SkCornerPathEffect.
    - Text decorations (`UiPainter.Decorations.cs`): applied decorations propagated in style (stopped by atomic inlines and out-of-flow boxes), decorating boxes (the line's or an inline box's font), thickness, `text-underline-offset`, `text-underline-position`, solid/double/dotted/dashed/wavy lines as DecorationLinePainter draws them, `text-decoration-skip-ink` from unhinted glyph outlines (`Text/GlyphOutlines.cs`) with Blink's CJK exceptions (a generated table), decoration shadows; fields and placeholders use the same painter. `ui-decorations` matches Chromium.
    - Text fields' theme border and background are drawn without antialiasing (as with Skia's default paint flags).
  - **Text fields scroll (2026-10-23):** a textarea is a scroll container (wrapped text sets its overflow, auto scrollbars); the caret is revealed only for user moves, typing and mouse selection, through every scroller out to the document (Blink's RevealSelection: ToEdgeIfNeeded, TopAlways after a page move); Page Up/Down follow ModifyWithPageGranularity (a one-line field leaves them to the page); up/down keep their x; inner-editor scrolls fire scroll/scrollend at the input; scroll and scrollend share Blink's per-frame queue; selectionchange runs after the frame's scroll events. `field-scroll` events, states and screenshots match Chromium.
  - **Resizers (2026-10-23):** `resize` (a textarea's `-internal-textarea-auto` is both ways) on scroll containers; Blink's corner rect and scroll corner (bars shortened by it), the diagonal grip lines drawn without antialiasing; dragging sets the inline width and height (at least the corner's size) with the resize cursors. Scrollbars paint with the box's background and its own outline after its content (Blink's order). The `resize` fixture matches Chromium.
  - **Animation and transition events (2026-10-23):** Blink's event delegates: each animation and transition keeps the phase its events last saw; the frame's timing update queues animationstart/iteration/end and transitionrun/start/end (transitions first, then each in composite order), a cancel queues its event at once (removed animation, transition replaced or no longer listed, display: none, removal, a pseudo-element going away); the queue is dispatched after the frame's scroll events. With it the transition update follows Blink: a running transition to another value is cancelled first, the before-change style samples the running transitions now, a reversal is shortened (CSS Transitions' reversing shortening factor), `transition: none` cancels all; finished animations stay matched by name (a restyle no longer restarts them) and an element shown again starts its animations. The `animation-events` fixture (events and elapsed times, to a tenth) matches Chromium; `UiAnimationTests` covers restyles, display: none and reversal.
  - **Title tooltips (#28, 2026-10-23, `UiInput.Tooltips.cs`):** Chromium's two halves ported from source (the browser draws them in a window of its own, which the harness can't capture): Blink's text under the pointer (nearest title, an SVG element's first `<title>`, else an invalid control's validation message unless its form is `novalidate`; passed on when the point or text changes, cleared first when the same text comes from another node, nothing over scrollbars) and views' TooltipController (shown 500 ms after the pointer rests, no hiding by time; a press hides it until the text under the pointer changes, a key press until the next text change; the wheel and leaving the window hide it; text cut at 2048 characters, trimmed, tabs as 8 spaces). `<sv-tooltip>` in the top layer, placed as TooltipAura does with the window as its screen (10 px right and 15 px below the pointer, max width min(800, (width + 1) / 2), shifted left, above the pointer when it doesn't fit). Select lists carry their options' and groups' titles (a page of their own). `UiTooltipTests`. The game parts from Chromium on purpose (GM6-66, 2026-12-24): `UiDocument.TooltipsNeedMoves`, what comes under a resting pointer waits for a move (`Docs/Game/Towns.md`, "The answers of 2026-12-24 in the windows and the pack").
  - **Window host (#28, 2026-10-23, `UI/UiHost.cs`, `UI/UiHostInput.cs`, `Platform/SystemSettings.cs`):** runs a document in a GLFW window: key values from GLFW's char events (else named keys, the keypad's navigation keys without Num Lock, the layout's character with Shift/Caps Lock for letters), codes by US position, a modifier key held while it goes down, wheel notches as 120 px (Linux) or 100 px (Windows), focus and leave events; the cursor as a system shape or a cursor image (`cursor: url() x y, keyword` parsed as Blink does; the first loaded image ≤ 128 px, one over 32 px only where it fits in the viewport; scaled to the pixel density); the system clipboard; the caret blink interval and reduced motion as Chromium reads them (GTK's gtk-cursor-blink/-time and gtk-enable-animations via GNOME's settings or settings.ini; GetCaretBlinkTime and client-area animations on Windows); painting at the window's density. The sandbox is now a UI demo (`--capture` works through the swapchain). `UiHostInputTests`, `UiCursorTests`.
  - **Selector fix:** the ancestor filter required compounds before a sibling combinator to be ancestors (`#a:focus ~ #b > #c` never matched `#c` in styles); now only compounds followed by a descendant or child combinator count, as in Blink's SelectorFilter.
  - **Known differences left (not yet ported):** a non-auto outline on an inline box that wraps lines is drawn per line box (Blink unites them with ComplexOutlinePainter); `::selection`'s own text decorations aren't drawn; a list box's focused option ring; Blink drops the ellipsis of editable text holding the selection focus (TextOverflowClipWithSelection); rounded-corner antialiasing differs from Skia by a few pixels at small radii (a ring one device pixel wide is Skia's hairline since 2026-11-18, `Docs/Compositing-Port.md`, "Thin rounded borders"; filled curves and wider rings stay); box edges that slant under a transform (rotations, skews) are antialiased by the canvas's ramp one pixel wide across the edge, where Chromium's CPU raster fills the box as a path (Skia's analytic scan converter: area coverage, its points snapped to a quarter pixel down the screen), up to about 18 levels apart at 1× and 27 at 1.65 even under a uniform rotation (user decision 2026-11-05, "Decision on box antialiasing under non-uniform transforms"; the `box-slant` fixture is held at 12 levels / 1 % as a guard); an opaque box's outer shadow is cut at the box's edge, where Blink insets the clip-out by one pixel (`ClipToBorderEdge`), so a fractional edge shows the shadow at half (same decision; ported on 2026-11-18 with the thin rounded borders, whose hairline no longer covers the seam it left: `Docs/Compositing-Port.md`, "Thin rounded borders"); Blink's background bleed avoidance under an opaque rounded border is done for a box with background images (since 2026-11-06, Progress, "Background layers as Blink paints them") but not for one with a colour alone (its fill and border are one primitive), so that fill shows in the border's outer edge pixels (same decision; ported on 2026-11-18 with the thin rounded borders: a colour shrinks too, `Docs/Compositing-Port.md`, "Thin rounded borders"); background layers ("Decision on background layers", 2026-11-05/06): `background-clip` and `background-origin` are parsed and ignored (the border box and the padding box, their initial values; the game uses neither), Blink's clip-layer bleed avoidance is painted as a rounded clip on each draw, where Blink clips the whole background once as a layer (the user's decision of 2026-11-06 in that paragraph; no game screen or paint fixture has such a box; the fixture's `two` box corners up to 59 levels off at 1× and 85 at 1.65), a raster image repeating along one axis only is sampled with repeat along both (Skia clamps the other; the game has no raster backgrounds), a composited fixed background (`CanCompositeBackgroundAttachmentFixed`) is painted as Blink paints it but not given its own cc layer (nothing on screen differs; LCD text is off at a device scale of 1.5 and up, where it applies), and SVG shapes in a background tile are drawn with the canvas's path antialiasing (the fixture's ratio-only SVG circle, up to 61 levels at its edge); a dashed border's dash ends at a device scale of 1.65 sit on whole pixels where Chromium's are fractional (found on 2026-11-06 by the background fixture's `d3` box, a 3 px dashed border: 128 pixels past 12 levels, worst 51, none at 1×; the background through the gaps matches within a level; the border painter's, not the background's, and not looked into; for whoever picks it up: the canvas draws the dashes in `Shaders/Source/canvas_fragment.glsl`'s `dashMask` (dashes twice the width, gaps the width, spread so each side starts and ends with a dash), Blink's are `BoxBorderPainter` with `StrokeData`'s dash path effect, and `ui-bg-layers@1.65.png` with `BackgroundLayerReferenceTests`' element list shows the case); two found on 2026-11-06 by the text-verdict fix, open, not accepted (the user decides when; "Small tasks left from earlier milestones" has the numbers and where to start): a select's or input button's label sits one device pixel below Chromium's at 1.65 (`UiPainter.SnapBaseline` rounds the baseline to a whole CSS pixel) (closed on 2026-11-15 by Q34's task: the label on its inner block's line box, `Docs/Compositing-Port.md`, "Layout units"), and at 1.65 a composited box's text on its own opaque background is grayscale where Chromium's is LCD when the box's bottom falls on a fractional device pixel (likely `PaintTarget.GlyphBounds`, ascent to descent, against Blink's glyph ink); one found on 2026-11-07 by M11 step 9, open in the same list, no go yet: a select with an author background, border and padding is 6–7 px wider than Chromium's (`ReplacedContent.SelectSize`'s internal paddings on top of the author's, suspected); three found on 2026-11-07 by M11 step 10, open in the same list, no go yet: at 1.65 a status line's text (no background of its own) is grayscale beside a tall scroller where Chromium's is LCD (up to 1,823 pixels of an editor screen), a positioned box with a z-index inside a scroller (painted from an outer stacking context) is composited apart by Chromium, its text grayscale, and not by the engine, its text LCD (the editor's reference list was moved into the flow for it), and a stacking context on the editor's form rows turned their text grayscale in the engine at 1.65 (Chromium's look with it not captured); a square corner's pixel takes the distance to the corner point where Skia's area coverage is the product of the two edges' (same decision); a blurred box shadow under a transform has Skia's one device sigma since 2026-11-05, but Blink gives a box whose transform is a 2D scale an effect node of its own (`NeedsEffectFor2DScaleTransform`), a layer bounded by what the box paints in its own units, which cuts a shadow blurred wider on the device at that rect rounded out to whole pixels (up to about 12 levels for a 12 px blur under `scaleX(0.2)`, 1–3 at the cutscene card's bar ends); the painter makes no such node (user decision 2026-11-05, "Decision on blurred shadows under non-uniform transforms"); Skia blurs a rectangle with its edges rounded to whole pixels (`SkBlurMask::BlurRect` and its nine-patch), the canvas at the exact fractional edges, so a glow around a fractional edge sits up to half a pixel apart (same decision); the canvas blurs shadows with a true Gaussian where Skia's mask blur (`SkMaskBlurFilter`) takes three box passes of about 1.88σ (support near 2.8σ), so since the inset shadow is cast from Blink's frame the game screens' blurred inset shadows sit a level lighter than Chromium's in places (`game-sheet` up to 4 levels in 2 pixels at 1.65; a candidate for a later step; user decision 2026-11-05, same decision); a transformed box Chromium composites into a layer of its own (`will-change: transform`, a transform animation) is rastered there by itself and drawn through its transform by cc, where the canvas draws through the transform directly: the same place (the `offset-measured` fixture's composited cards' left and top edges within 0.08 px of Chromium's; tested within 0.1 px, the tolerance the user approved on 2026-11-05), but under `will-change: transform` with a scale the far edges land on whole pixels in Chromium (0.2 px off at 1×, 0.4 px at 1.65) and the pixels differ (93 past 12 levels at 1×, worst 42; 196 at 1.65, worst 85), a little at the edges of the others (a translation animation and `will-change` on a translation 8 pixels, a scale animation 1), and with text more (a card with a border and text under a scale animation, 76 pixels at 1×, worst 75: its text grayscale where Chromium keeps LCD) (user decision 2026-11-05, "Decision on the paint offset of transformed boxes"); text drag and drop isn't implemented; animation events of different elements in the same frame come in tree order (Blink's timeline sorts them by the elements' addresses, which follow creation); `transition-behavior: allow-discrete` isn't parsed. Host: GLFW doesn't say whether scrolling comes from a wheel or a touchpad (all are notches); the wait, help, cell, alias, copy, zoom and grab cursors show the arrow unless the page gives an image (the game uses none of them; its grabbing cursor will be an image); a non-letter key with Ctrl and Shift reports its unshifted character; AltGr is reported as Alt; SVG cursor images and .cur hotspots aren't supported.
  - **Zoom (#29 + #30), done 2026-10-24 (418 tests).** Measured 2026-10-23: painting the paint fixtures with the canvas scaled by 1.65 differs from Chromium at a 1.65 device scale in 0.1–3% of pixels (1× matches within 0.2%): Chromium lays the page out in device pixels (zoom-for-DSF), so 1 px borders stay one device pixel and text baselines and edges snap to device pixels. Plan (Blink's effective zoom; device scale and page zoom are one zoom):
    - Document: `DeviceScale` (the window's), `PageZoom` (Electron's View menu: level ±0.5, factor 1.2^level), `Zoom` = both. The viewport is given in window units (DIPs); layout works in device pixels (DIP × DeviceScale); the CSS viewport (media queries, vw/vh) is device px / Zoom.
    - Style: every length is its CSS px value × Zoom (CSSLengthResolver::ZoomedComputedPixels: px, absolute units, em/rem from specified sizes, viewport units); font sizes zoomed; border and outline widths floored after zooming (ClampLineWidth: (0, 1) → 1); images' natural sizes × Zoom; SVG content scaled.
    - Hard-coded sizes in layout and painting follow Blink: theme parts with the element's zoom, scrollbars (15 px, arrows, thumb) and scroll steps (40 px lines) with the device scale only (Chromium's scale_from_dip, WindowToViewportScalar), focus rings, caret.
    - DOM in CSS px: event coordinates, geometry (getBoundingClientRect, offset*, client*, scroll*) and scroll setters converted as Blink's AdjustForAbsoluteZoom does; input from the host in DIPs.
    - Painting at canvas scale 1 (device pixels).
    - References: `Tools/PaintReference` (DevTools device metrics override, `--scale=1.65`; `--mode=zoom` for page zoom) for paint fixtures; layout fixtures and the game screens at 1.65 too. Everything at zoom 1 must stay as it is.
    - **Done (2026-10-24):** document zoom API, zoomed style lengths, theme parts, scrollbars, DOM geometry in CSS px, whole-pixel scroll offsets, text metrics at zoom; the paint fixtures at a 1.65 device scale (references from X11 Chromium with `--force-device-scale-factor`, CPU raster) match in paint and layout. Text: Chromium 152 on Linux loads every web font with Fontations and Skia draws its glyphs from the outline, not with FreeType's renderer. The engine now does the same (`Text/Skia`: Skia's analytic anti-aliasing scan converter, its 4× LCD FIR filter and RGB565 masks, SkMaskGamma with Linux's contrast 0.2 / gamma 1.2, the CPU blitter's 5-bit LCD blend, SkGlyphPositionRoundingSpec placement); the fitted shader gamma is only left for FreeType's fake bold. Field, select and button text are painted from the unsnapped content box (Blink paints them at fractional positions).
    - **Hinting (2026-10-24):** at a device scale of 1 Chromium hints with Fontations: skrifa 0.44's autohinter in light mode for TrueType fonts (Skia forces it for glyf fonts at slight hinting). Ported as `Text/Autohint` (font access through FreeType's unscaled outlines, the GSUB coverage walk of `autohint_shaping`, style classes generated from skrifa's tables by `Tools/Autohint/generate.py`, outline topology, widths and blue zones, segments and edges, edge and point hinting). `TextHintingReferenceTests` compares glyph sheets (every letter, digit and sign the game writes, 9–28 px, Lato regular and bold) with Chromium at scale 1 (`make-scaled-paint-references.sh 1 1 text-fixtures.json`): every hinted outline matches. Advances now follow skrifa too (the hmtx advance through a 16.16 FreeType scale and FT_MulDiv, kerning linear), which moved glyphs that sat at quarter-pixel boundaries onto Chromium's quarter.
    - **Text differences left:** LCD blending: Skia's CPU blitter (the references) floors `(src − dst)·m >> 5`, the GPU rounds (one level); Blink sums glyph positions in another float order, so a glyph within a float ulp of a quarter pixel can land on the next (about one in 2,500); CFF (STIX) outlines and their light hinting come from FreeType rather than skrifa (the STIX glyph sheets match Chromium exactly at 1× and 1.65 all the same); text-decoration ink skipping of synthetic bold text takes FreeType's emboldened outline (Skia's path strike strokes it; no game text does this); system fallback fonts are drawn like web fonts (Chromium draws them with its FreeType backend, whose fake bold emboldens and widens advances); medium and full hinting (not this system's setting) use FreeType's autohinter where Chromium runs skrifa's TrueType interpreter for fonts with instructions.
    - **Done (2026-10-24, later):** input in window units (DIPs) scaled to device pixels for hit testing and scrolling, DOM event coordinates in CSS px (MouseEvent floored, PointerEvent fractional except click/auxclick/contextmenu, movement from truncated screen positions), wheel deltas over devicePixelRatio, 40 px × device scale line steps; caret width max(1, device scale); focus ring widths and offsets by Blink's zoom rules; tooltip, select popup and validation bubble placed in DIPs; the host's `SetZoom(window content scale, page zoom)` with the canvas in device pixels. Font sizes resolve from the unzoomed specified size (em/rem lengths are specified × zoom), number line heights round as Blink, fixed lengths truncate to LayoutUnits, line tops round before the baseline, decoration lines snap before their shift, inline max-content sums text items without float error (a 1/64 px short sum wrapped a `<summary>` at zoom 1.98). References at 1.65 and at 1.65 with page zoom 1.2: paint fixtures (`make-scaled-paint-references.sh SCALE [PAGE_ZOOM]`), layout fixtures (`make-scaled-layout-references.sh`), the 11 game screens (`Tools/GameReference`, `make-scaled-game-references.sh`), the input fixtures (`make-input-references.sh 1.65`: an X11 window at the scale instead of offscreen rendering, which ignores it). Input fixes the 1.65 input references showed: the document's programmatic and scroll-into-view scrolls compare unrounded offsets (Blink's RootFrameViewport never rounds: one that rounds back to where it is fires scrollend without scroll), while elements round first; a press inside a field's selection is decided by the position under it (FrameSelection::Contains, both ends included), not the painted highlight; a field's inner editor scrolls to rounded offsets within its pixel-snapped content (text plus caret width) and reports CSS px; resizing works in CSS px (box size, pointer and resizer over the zoom, LayoutUnit truncation) from floored pointer positions. Capture rules learnt: the window must be whole device pixels (capturePage scales the surface to ceil(DIPs × scale): 884 DIPs at 1.65 blurred every page-zoom golden), the page zoom is set before the fixture loads (a later zoom scales scroll offsets already set), frames are sized to whole device pixels; an X11 window out of sight gets a frame only every 2 s, so the scaled input harness runs with `--disable-frame-rate-limit`, and the window manager adds a few pixels to X11 windows, so each scaled input result records the page's viewport and the replay uses it.
  - **LCD text and compositing (2026-10-24 to 10-25, done: all 22 game screens exact):** opacity layers start from their backdrop and keep LCD text unless the frame has a filter or blend layer; isolation groups around blending elements turn their text grayscale (`TextHintingReferenceTests` text-opacity fixtures). cc traces of the game (`lcd_text_disallowed_reason` per layer, from `contentTracing` with disabled-by-default-cc.debug) show the rest: Chromium composites the fixed side menu, modal layers, their scrolling panels and what overlaps them into separate cc layers, and text in a layer that isn't opaque (contents_opaque, or text known to be on an opaque background) is grayscale. **User decision (2026-10-24): match Chromium exactly** — port Blink's compositing reasons, layerization (overlap, merging) and opaque-area tracking, tested against per-screen layer lists from traces. Done: property trees, paint chunks, layerizer and per-chunk LCD verdicts drive the canvas (two paint passes); `CompositingReferenceTests` compares every game screen's layers with Chromium's. **Details, rules, file map, debugging and the SVG differences left: `Docs/Compositing-Port.md`.**
  - **Shop compositing and inline SVG (2026-10-25, 467 tests):** all 22 game screens now composite like Chromium. The shop's references were inconsistent (random stock; `game-capture.js` now seeds it). Ported Blink's svg.css (inline svg clips its overflow; SVG elements transform about 0 0), replaced elements never being scroll containers, flex/grid automatic minimums by the axis's overflow value, and (user decision) CSS transforms for SVG children: the `transform` attribute as a presentation attribute, `transform-box`, TransformHelper's reference boxes and zoom, CSS `matrix()` translations zoomed, Blink's SVG bounding boxes, one display item per shape with Blink's visual rect, SVG elements' client rects. New `svg-transforms` paint fixture (1×, 1.65, 1.65×1.2; geometry exact through element boxes, edges at tolerance 60 by the path antialiasing decision) and `SvgTransformTests`. Details: `Docs/Compositing-Port.md`.
  - **Synthetic bold and font sizes (2026-10-25, 472 tests):** fake bold is Skia's: the glyph outline stroked and filled (SkScalerContextRec::useStrokeForFakeBold: width text size × 1/24 at 9 px to 1/32 at 36 px, miter joins, limit 4) by a port of SkStroke/SkPathStroker with its joiners, cappers, quad approximation of curves, rect special case and stroke-and-fill direction (`Text/Skia/SkiaStroke.cs`, `SkiaGeometry.cs`, `SkiaPathBuilder.cs`); conics reach the scan converter as quads (SkAutoConicToQuads, tolerance 0.25). FreeType no longer draws any text (the fitted shader text gamma is gone). Glyph images are now made at Blink's font cache size, truncated to 0.01 px (FontDescription::EffectiveFontSize: 12 px at 1.65 is 19.79), as advances already were. New glyph sheets: STIX regular and synthetic bold at 1× and 1.65, Lato at 1.65 (`TextHintingReferenceTests`, tolerance 1); all match Chromium. The PaintReference harness now loads the game's STIX faces in paint mode too (the system's STIX Two Text has a real bold face and stood in before).
  - **Script APIs, part 1 (2026-10-30, 481 tests, `Docs/Scripting.md`):** the document's event loop (`UiEventLoop`: timers with DOMTimer's nesting clamp, tasks, microtask checkpoints after tasks and after every callback the engine calls, C# async/await continuations as microtasks), frame callbacks, matchMedia lists with change events, the window's resize event, ResizeObserver (Blink's depth rounds, loop-limit error event, entries with LayoutUnit sizes and the snapped device pixel box), in Blink's frame order. `UiDocument.Update` now runs the frame's steps once per frame (a nested Update only does style and layout; before, a hover restyle could run the frame steps twice). New harness `Tools/ScriptReference` (`make-script-references.sh`): scenarios in JavaScript and their C# twins (`ScriptFixtures`) log callbacks tagged with frames; all 8 match Chromium.
  - **Web Animations (2026-10-30, 491 tests, `Docs/Scripting.md`):** `element.Animate` with Blink's Animation procedures (hold/start time, pending play and pause committed after the frame, finish/cancel, seeking, the finished state per frame with its microtask, Ready/Finished tasks reset as promise properties, finish and cancel events), Timing::CalculateTimings, KeyframeEffectModel's offsets, neutral keyframes and interpolation records, composited after CSS animations in creation order; Blink's animation clock between frames; gfx's CubicBezier solver (unclamped, extrapolating by the end gradients) and steps with the before flag. `GetComputedStyle()` samples animations at the frame's time in frame callbacks. Fixtures `animate-playback`, `animate-sampling` (including the game's battle keyframes), `animate-control`, `animate-composite` match Chromium; `ScriptApiTests` covers C#-only behaviour. **#31 is done.**
  - **inert, hover and focus fixup (2026-10-30, 493 tests):** the game's compact menu is `inert`. Ported Chromium 152's rule: the UA sheet's `[inert] { interactivity: inert !important }`, `interactivity` with Blink's IsCSSInert (inherited, never undone below), used pointer-events and user-select none, not focusable, an inert field's selection has no caret position (getSelection is empty); the attribute only restyles. Two general rules came with the reference: Blink recomputes :hover under a still pointer only after layout or a scroll (a fake mouse move), not after paint-only changes (the cursor still follows any change, as its update timer does); and the focus fixup blurs a focused element that can no longer take focus in a task, with blur and focusout (it was silent). New input fixture `inert` (1× and 1.65) matches Chromium; all earlier fixtures still match.
  - **M5 checklist (2026-10-30):** hit testing, event routing, hover/active/focus, keyboard navigation, text input, scroll views, tooltips, modals (the game's are `aria-modal` divs and `inert`) and drag and drop (the game drags with pointer capture only; no HTML drag and drop) are done. **M5 is finished.**
  - **Moved to one git repo for GitHub (2026-10-30, 494 tests):** `engine/` + `old-game/` in `/run/media/system/M.2_2TB/Stat Fick Repo/` (user decisions above). Paths come from the repo (`Tools/Scripts/env.sh`, `env.ps1`; a git-ignored `env.local.sh` keeps this PC's runtime folder); the harnesses and the old game's test client (its source unpacked into `old-game/test-client`) run on Electron 44.5.0 from npm (`Tools/Scripts/chromium.sh`, Xvfb without a display); the tests act as Chromium on Linux with this PC's font settings (`Infrastructure/ReferencePlatform.cs`, `Platform/PlatformBehaviour.cs`) and take system fonts from `Data/SystemFonts` (fontconfig's answers recorded here, `Infrastructure/SystemFonts.cs`); native libraries load from the portable runtime folder (Ubuntu's .NET reports `ubuntu.24.04-x64`); the frame speed check and two opacity-text tolerances allow for a CPU Vulkan. Checked: 494 pass on the GPU and on Mesa's lavapipe; a fresh clone in a clean Ubuntu 24.04 container prepared only by `Tools/Scripts/cloud-setup.sh` builds, passes all tests, runs the old game's smoke suite and reproduces the script references byte for byte; a win-x64 build carries every native library; the PowerShell scripts parse (Windows itself untested here). Found on the way: media query lists with listeners were only weakly held, so a garbage collection could lose their change events (a flaky `resize-observer-window`); they're now kept alive as in Blink (`ScriptApiTests.ListenersKeepWhatTheyListenToAlive`).
  - **Border-style changes repaint (2026-10-30, 496 tests):** a change to border styles or widths now lays out only when a used width (0 for none and hidden) changes, otherwise it only repaints, as Blink's ComputedStyle::DiffNeedsFullLayout treats its kBorderWidth group (`StyleDifference.BorderFields`). The UA style's button :active (outset to inset) no longer lays out, so :hover isn't recomputed after it either. `IncrementalWorkTests`: outset to inset, none to hidden (also with another width) don't lay out; a width change and none to solid do.
  - **M6 step 1, 3D core (2026-10-30, 501 tests, `Docs/Renderer-3D.md`):** cameras (orthographic, perspective; reversed depth, Vulkan's Y flip), GPU meshes pulled by address, MSAA 4× sRGB targets with D32 depth and a resolve, a flat-colour pipeline. First Blender reference harness: the tests write `Reference/r3d-scenes.json`, `Tools/Scripts/make-blender-references.sh` renders it with EEVEE (`Tools/BlenderReference/render_scenes.py`) into `Golden/r3d-*.png`, and `Render3DReferenceTests` compares (interiors within 2 levels, edges by the MSAA tolerance). Three scenes match Blender, interiors exactly. The reference found a culling bug: with the projection's Y flip glTF's front faces stay counter-clockwise on screen, and culling clockwise had drawn the back faces.
  - **M6 step 2, glTF import (2026-10-30, 515 tests, `Docs/Renderer-3D.md`):** user decisions: BRUTAL's glTF package parses (asked twice: the first question missed that BRUTAL has one), and materials name palette slots. `GltfImport` decodes accessors per the specification into `ModelData` (hierarchy, meshes, materials, skins); `Palette` fills slots; `Model` draws the hierarchy on the GPU, skinned meshes posed by their joints at rest; the renderer draws double-sided materials unculled and mirrored nodes with the other winding. Blender builds the test models (`Tools/BlenderReference/make_models.py` → `Data/Models/*.glb`) and renders them through its own importer; `model-blocks` and `model-rigged` match, and `GltfImportTests` covers the models and a hand-written file with what Blender doesn't export. Blender's renders are now byte-reproducible (PNG stamps off).
  - **M6 step 3, cel shading (2026-10-30, 521 tests, `Docs/Renderer-3D.md`):** user decisions: the lizardman test's rule (two tones, shadow mixed 42% toward the ink in sRGB unless the palette gives one, band edge at 0.3 of a strength-3 sun's diffuse = N·L 0.314) and band edges antialiased like Blender's render. Recovered the lizardman script from an old session transcript (its files were deleted) to port its exact node chain. `mesh_cel.frag` (Lambert as EEVEE computes it, measured: strength/π · N·L; back faces flipped; fwidth band antialiasing), `SunLight`, `CelStyle`, palette shadow tones. The Blender reference uses the same toon chain, a camera-only world and no ray tracing. Five cel scenes match Blender, interiors exact; breaking the back-face flip, the normal matrix or the band edge by 2% fails them.
  - **M6 step 4, ink lines (2026-10-30, 530 tests, `Docs/Renderer-3D.md`):** user decisions: outline per model, 3.5/2 px times the device scale, the lizardman's inner set, `ink = 0` object property, screen space. The 3D pass writes per-sample surface records (model, part, ink, face normal, depth); `ink_edges.frag` finds outline and inner-line boundaries (ownership by depth, surface breaks by depth continuation, creases by face normals) and places them to a quarter pixel from all four samples; `ink_lines.frag` draws them centred with round ends. Freestyle references per model scene (models baked to one object each so "Contour" outlines a model; line coverage from a holdout render); `CompareInk` checks presence, extras, total ink, coverage and local width; missing creases, thin lines, lines on inkless parts and per-scene outlines each fail. Blender's model exports are made byte-reproducible (triangle order).
  - **M6 step 5, shadows (2026-10-30, 538 tests, `Docs/Renderer-3D.md`):** user decisions: scenery receives (everything casts), soft edges from a 3° sun as Blender renders them (a gradient across the fringe), no ink on shadows, maps fitted to the view, 16 maps of 1024² (two answers were asked again after I found my first description and design wrong). 16 sheared maps over the sun's disc in a 4096² atlas, bilinear lookups, the tone blended toward the shadow tone by the hidden share of the sun. Blender references with jittered sun shadows; `CompareShadowed` (geometry edges as before, fringe rules inside surfaces, normalised by the shadows' own difference); the `shadow-fringe` scene catches a sun 30% off; hard shadows, shadows on characters and none also fail.
  - **M6 step 6, hatching and glow (2026-10-30, 543 tests, `Docs/Renderer-3D.md`):** user decisions: hatching 6 px apart, 1 px, 72°, 35% ink, in all shadow areas, moving with each model, `hatch = 0` per material; glow marked by the Blender shader (Principled with emission glows, Emission alone is flat and glows, Background is flat), the lizardman's halo behind the model. Hatching in `mesh_cel.frag` (exact box-filtered line share, mixed by the shadow share); glow in four passes (sources, Pillow's extended box blur, owner, compose.py's sRGB composite behind the model). Blender hatching nodes and glow renders, `compose_glow.py` (Pillow) for the halo. Mutation checks catch every hatching and glow mistake tried.
  - **M6 step 7, GPU skinning (2026-10-30, 547 tests, `Docs/Renderer-3D.md`):** user decisions: normals recomputed like Blender, linear blend, 4 influences, and mesh feature edges for the ink lines (a gap found by the posed tests: plate edges lying on a body). `ModelPose`/`SkinJob`, skin.comp + normals.comp into a per-frame device arena, flat faces split apart (Blender keeps all-flat faces flat), feature edges drawn per frame and kept where visible. Posed Blender references from skin-independent joint deformations (Blender's posed vertices match to 3e-7). Mutation checks catch wrong normals, averaged flat faces, swapped matrices, one influence and missing feature edges.
  - **M6 step 8, terrain (2026-10-31, 555 tests, `Docs/Renderer-3D.md`):** user decisions: height and cover maps, covers blended softly over three cells (a warped boundary), shaded water with two wave trains; particles decided too (shapes in the shader, shrinking and fading), still to build. `TerrainData`/`Terrain` (32-cell chunks at strides 1, 2, 4, 8 with full-resolution borders, so neighbours share vertices), terrain.frag (warped tent blend of the covers' palette tones), water.frag (two sine trains at the scene's clock), the toon chain shared in mesh_lighting.glsl. Blender rebuilds the grid, the blend and the waves in nodes (`make_terrain.py`, `add_terrain`); scenes `terrain-map`, `terrain-oblique`, `terrain-water` and a chunk-crack test. Found: Freestyle's outline-or-not vote misfires over big triangles (the reference water is now the terrain's cells, inset 1 mm); the ink's edge-on exception swallowed terrain folds (now bounded by twice a pixel's run of depth); views past the map's open edge show the water under the land (cameras stay inside); T-junctions at level-of-detail seams left pixel gaps; the waves needed a low sun to be tested at all; centroid world positions matched Blender worse than the pixel centre.
  - **M6 step 8, particles (2026-10-31, 566 tests, `Docs/Renderer-3D.md`):** user decisions (asked in three rounds): motion computed from age, sizes in metres, per-effect proportions and ink width (centred on the edge), smoothstep growth and fading, start/end palette colours mixed in sRGB evenly, depth-tested without shadows or hatching, emitters with bursts, streams and trails from a point, ball or cone with seeded ranges. `Particles.cs`, particle shaders, a premultiplied 16-bit particle layer drawn after the ink lines against the scene's depth and laid over the view; glowing particles feed the glow. Blender lays a node-built quad per particle, rendered alone with the scene held out and laid on in linear light after the halo. Mutations of every rule fail the `particles` scene; frame-border pixels are no longer compared (EEVEE's samples reach past the frame).
  - **M6 step 9, 3D views in the UI (2026-10-31, 573 tests, `Docs/Renderer-3D.md`):** user decisions: every 3D view is a `surface` element (battle and map too), background colour or transparent per view, redraw only on change, picking now. `View3D` (renders on a set property, a moved camera, a new size or scale, or `Invalidate`; a straight-alpha sRGB picture for the canvas; picking from kept surface records), `SurfaceViews` in `UiHost.Views`, the glow composite over transparent views. Tested against the direct render, an `<img>` of the same picture inside a turned, translucent, rounded frame at scales 1 and 2, and picking through CSS transforms; mutations of each rule fail.
  - **M6 done (2026-10-31, 573 tests):** ticked. Not measured on a 2016-class GPU (this PC's RX 9070 takes 0.8-1.4 ms a 1080p frame for the test scenes).
  - **M7 started (2026-10-31):** the user's go; the eleven open questions asked and answered ("Decisions for M7"); design doc, the Blender and glTF rules to port (NLA blending, strip time, pose channels, Appendix C) and the seven steps in `Docs/Animation.md`. Blender 5.2.0's animation sources are in `~/.cache/stat-fick-build/reference-src/blender-anim/`, the glTF specification in `reference-src/gltf/`.
  - **M7 step 1, clips from glTF (2026-10-31, 584 tests, `Docs/Animation.md`):** `GltfImport` reads animations (`ModelAnimation`); `Animation/AnimationClip.cs` samples them by glTF's Appendix C (STEP, slerp the short way, CUBICSPLINE with tangents times the segment's duration, clamping), bone channels turned rest-relative at load (Blender's pose channels); `Animation/Skeleton.cs` binds clips by node name and builds `ModelPose`s. Test models `figure.glb` (a humanoid rig with idle, swing and twist actions) and `reach.glb` (an IK arm), Blender's evaluation of the actions (`Tools/BlenderReference/evaluate_animations.py` → `Golden/anim-*.json`): on frames within 0.0006 mm, between frames within the interpolation bound (h²/8 · f'' per bone in its parent's frame). Mutations of every rule fail a test.
  - **M7 step 2, clips shared by bone names (2026-10-31, 586 tests):** a stockier test model of the same rig family (`stocky.glb`: other proportions, rolled upper arms, no neck, an extra beard bone); Blender plays the figure's actions on its armature, and the engine's clips (bound by name, applied on each bone's own rest as Blender applies an action to another armature) match on frames within 0.0005 mm. Naive absolute playback by names fails the scenes.
  - **M7 step 3, layers and cross-fades (2026-10-31, 592 tests):** `Animation/AnimationStack.cs` ports Blender's NLA (strip lookup with extrapolation, linear blend ramps with Blender's limits, strip time with parts, scale, repeats and reversal, Replace and Combine on the keyed channels only); a cross-fade is a strip blending in on a new top layer. User decision: fades blend unit samples (Blender mixes raw quaternion curve values, a few degrees apart mid-fade). Four layered Blender scenes match (Replace within 0.001 mm, Combine within Blender's float32 quantum); 14 mutations of the rules each fail a scene.
  - **M7 step 4, events (2026-10-31, 609 tests):** user decisions: every acting strip fires its markers, queued like CSS animation events (awaitable), names only. Pose markers exported as animation extras (`events`), read into clips; `AnimationStack.CollectEvents`, `Animator` (clock, rate, seek, `Event`, `Next(name)`), `IUiFrameClient` run by `UiDocument` (advanced after the CSS timing update, dispatched after the CSS animation events, before frame callbacks). Blender's markers checked against the clips; every firing rule mutation-checked.
  - **M7 step 5, state machines (2026-10-31, 622 tests):** user decisions recorded above ("State machines in detail", "Clips during state machine fades"). `FadeLayer` (Blender's NLA transition rule applied to fading entries), `StateMachineDefinition` + `StateMachineBuilder` (data records), `StateMachine` (parameters, transitions by exit time or conditions, triggers, any-state priority, restarts, speed parameters, interrupted fades, entered/left notices) and the `Animator` delivering notices with clip events. The mixing rule matches Blender's transition strips (made headless through the NLA editor's operator); 15 mutations each fail a test.
  - **M7 step 6, gear (2026-10-31, 631 tests):** user decisions ("Gear in detail"): `socket.<slot>` bones, clothing as Blender's Armature modifier deforms it, items with their own clips played with the wearer's states. `Socket` (C⁻¹ then the socket's world: the exporter converts objects' axes, not bones'), `Garment`, `ItemAnimation`, `Model.Draw` world and anchor parameters; gear is one model with its wearer (owner, hatch anchor). Blender references: item placement and garment vertices on the figure and the stocky figure, and a rendered geared figure; mutations of each rule fail a test.
  - **M7 step 7, animated views (2026-10-31, 635 tests):** `Actor` (a model, its animator, transform, palette, items and garments; refreshed and drawn as one model) and `AnimatedView` (a frame client advancing its actors on the document's clock at its rate, giving its `View3D` new items only when something changed, dispatching their events). The picture matches a direct render of the pose at the clock's time; the clock matches an element animation's. Cost on this PC: 45-75 µs of animation work per geared figure per frame, a 1080p frame of 24 figures 1.5 ms on the GPU.
  - **M7 done (2026-10-31, 635 tests):** ticked. Fifteen user decisions in all (the eleven up front, then fades of rotations, clip events, state machine details and fades, gear), each rule checked against Blender 5.2 where Blender defines it (clips, retargeting, NLA layers and transitions, markers, sockets, garments, renders) and mutation-checked.
  - **M8 started (2026-10-31):** the user's go; the questions asked and answered in two rounds plus one found on the way (the old score engine, dropped) ("Decisions for M8"); design doc `Docs/Audio.md`. Chromium 152's Web Audio sources (Blink's `modules/webaudio`, `platform/audio`, the x86 vector math, pffft) are in `~/.cache/stat-fick-build/reference-src/chromium-152-source/webaudio/`.
  - **M8 step 1, harness and render core (2026-10-31, 681 tests):** `Tools/AudioReference` renders fixtures in Chromium 152's OfflineAudioContext (planar float32, gzipped, in `Golden/audio`); `Engine/Statventure/Audio/` ports Blink's graph (128-frame quanta, pulling, silence, channel mixing), AudioParam's automation timeline with its x86 SSE paths, gain and buffer sources, offline rendering, and fdlibm's exp and pow (checked bit for bit against Blink's own fdlibm built natively, `Tools/NativeReference`, so named since step 2). 39 fixtures match Chromium bit for bit, except two multi-input mixes within a summing-order bound: Chromium's summing order changes from run to run. 51 of 62 mutations fail a test; the rest change nothing a render shows (Docs/Audio.md, Status).
  - **M8 step 2, oscillators and periodic waves (2026-10-31, 707 tests):** user decision on the way: Chromium 152's Web Audio FFT is RustFFT 6.4.1 (the `WebAudioRustFft` feature is stable), ported as its AVX/FMA path runs on this PC (`Audio/RustFft.cs`: an emulated AVX register, Butterfly128/256/512Avx, MixedRadix4/8xn, Blink's real-FFT packing); glibc 2.43's exp2f and log2f (`Audio/Libm.cs`, checked on all 2³² floats; `Tools/NativeReference`, formerly FdlibmReference, also hashes them); `PeriodicWave` and `OscillatorNode` with Blink's SSE2 kernels. 18 fixtures match Chromium bit for bit, among them the wave tables read out directly at three rates (each FFT plan). 31 of 36 mutations fail a test; the rest are exact identities.
  - **M8 step 3, biquad filters (2026-11-01, 733 tests):** `Audio/Biquad.cs` ports Blink's Biquad (all eight types, fdlibm sin/cos/expf coefficients, per-frame coefficients, the tail analysis deciding when a silent filter stops) and BiquadFilterHandler (in-place pull, change detection, resets on type and channel changes), with Chromium's denormal flush (FTZ/DAZ) mirrored in the recursion; fdlibm sin, cos, log, expf added (checked natively). 23 fixtures match Chromium bit for bit; 24 of 31 mutations fail a test, the rest are below float precision or optimizations. Found: Chromium's run-to-run summing order, carried through low filters, reaches 2·10⁻⁵ (the theme comparisons need a bound from Chromium's own spread).
  - **M8 step 4, convolver and stereo panner (2026-11-01, 742 tests):** user decision: the offline partitioning of the convolver always. `Audio/Convolver.cs` (Reverb with its stages, FFT and direct convolvers, normalization with Vsvesq's AVX summing order), `Audio/StereoPanner.cs`, Butterfly64Avx; and Blink's connection counting with disabled outputs and the tail-processing list in `AudioGraph.cs` (it changes the sound: a stereo room rings on in mono once its stereo source has finished). 12 fixtures match Chromium bit for bit; 19 of 23 mutations fail a test, the rest change no sample.
  - **M8 step 5, dynamics compressor (2026-11-01, 750 tests):** `Audio/DynamicsCompressor.cs` ports Blink's compressor (look-ahead, adaptive release, soft knee, makeup gain, metering); glibc 2.43's powf and log10f added to `Audio/Libm.cs` (checked on all 2³² floats), fdlibm's asin; the C library's exp and sin there are replaced by fdlibm's, which give the same floats on every float input (checked natively). 5 fixtures match Chromium (one within the summing-order bound); 15 of 18 mutations fail a test.
  - **M8 step 6, the game synthesizer (2026-11-01, 974 tests):** user decisions recorded above ("Step 6's questions"; pow, fixture sums, the order count and the full themes' rule re-asked with data). `Audio/Music/`: `ThemeData.cs` (records), `MusicData.g.cs` (generated by `make-music-data.sh` from the old JavaScript in Chromium: 55 themes, 34 instruments, 21 percussion voices, 7 rooms), `Score.cs` (compile, lint), `GraphBuilder.cs` (every Web Audio call of the composer, optionally logged; the per-context kit), `Composer.cs` (`Performance`: rooms, channels, every instrument kind, percussion, textures, the sequencer), `Soundtrack.cs` (public: music.js's master chain, `Play(id)` with its fades, `Stop`, `Volume`, `Schedule` per quantum, `RenderOffline`); `Audio/JsMath.cs`, `Audio/LlvmLibc.cs` (V8's `Math.exp`: LLVM libc's correctly rounded exp with its double-double and 128-bit passes), `Audio/Libm.Pow.cs` (glibc 2.43's pow as its FMA variant runs, the fused steps read from libm.so.6's machine code). Checked: math hashes against the system pow and Electron's V8 (`make-v8-math-reference.sh`); every theme's compiled score, lint and whole performance (2.7 million calls) equal to the old composer's on a recording stand-in context (`make-music-references.sh`); 30 rendered fixtures (12 exact, 18 by the shuffled-sums rule: a seeded test hook sums node inputs in shuffled orders, 16 orders); all 55 full themes opt-in (`make-theme-references.sh` → 2.6 GB in the build cache, `test-themes.sh`) with both sides' summing orders sampled. 39 of 47 mutations fail a test, the rest are equivalent, speed-only or below observable precision.
  - **M8 step 7, the output (2026-11-02, 990 tests):** user decisions recorded above ("Step 7's questions"; theme starts asked after measuring). `Audio/AudioSystem.cs` (public, `Application.Audio`: the graph at the device's rate, master and effects buses, the soundtrack, the audio thread, game calls queued and applied before the next quantum, paused while the window is minimized), `Audio/Output/AudioOutput.cs` (OpenAL Soft: 4 queued buffers of about 5 ms, direct channels, HRTF and limiter off; follows the default device, renders silently at the real-time pace without one); rooms' responses and convolver kernels prepared at start by a worker and shared (`Reverb.Prepared`, `PreparedRoom`), a warm-up render for the JIT, the FFT's scratch arrays from a pool. Measured by `Tools/AudioBenchmark` (`audio-benchmark.sh`): 71 minutes of music live at 48 kHz, mean 0.23 ms of the 2.67 ms budget, 99.9th percentile 2.08 ms, worst 12.9 ms; no underruns in repeated runs on this PC's headset with theme switches. Checked: a loopback device gives samples back bit for bit; the buses' fixture matches Chromium; the opt-in themes still pass (55 of 55); 17 of 19 mutations fail a test, the other 2 change no defined behaviour. Not checked automatically: moving to a really different device, a device lost or appearing, a real window minimize.
  - **M8 step 8, sound effects (2026-11-02, 1013 tests):** user decisions recorded above ("Step 8's questions"). `Audio/Effects/`: `EffectPatch` records (layers of tones and noise, filters, envelopes as the composer's percussion, optional ranges, voice limits), `SoundEffects` (`Register`, `Play`, `Seed`; voices dry on the effects bus, the oldest stolen with a 5 ms fade past a patch's limit or 32 overall, cleaned up at the end of their last quantum), `ActorSounds` (`Actor.Sounds`: clip event name → effect). 12 fixtures against Chromium, unit tests, and 32 mutations that all fail a test; 32 voices add 0.13 ms to a quantum's mean. **M8 done (all 8 steps).**
  - **M9 started (2026-11-02):** the user's go; the thirteen questions asked and answered, all with the recommended options ("Decisions for M9"); design doc `Docs/Assets.md`: the present loaders and data checked against the code (three details of the plan's survey corrected), the method, a proposed on-disk design (packs, records in binary and JSON, the virtual file system, the game folder with saves, settings and character files, the importers), nine proposed steps with the files each touches and which can run side by side, and 27 open questions with recommendations. The 27 were asked the same evening and answered, all as recommended except named save slots (Q15) and asking the player about a damaged save (Q17) ("Decisions for M9", "Format details"; `Docs/Assets.md` updated to match). No code yet.
  - **Left for the port, not M5:** the game listens for `visibilitychange` and `pagehide` (map.js pauses travel); the window host doesn't send them yet. (Done 2026-11-03, see "Small tasks" below.)
  - **Small tasks (2026-11-03, 1046 tests, a cloud session):** the user's go on the small tasks left from earlier milestones.
    *Hidden documents* (Docs/Scripting.md, "Hidden documents"; user decisions "Decisions for the window's visibility"):
    Chromium 152 probed first (minimize under openbox, hide, close, 7-minute hidden captures), then Blink's scheduler read
    (fetched from GitHub's Chromium mirror: googlesource isn't allowed in the cloud). `UiDocument.Visibility.cs`
    (`Hidden`, `VisibilityState`, `SetHidden` with visibilitychange and webkitvisibilitychange, `Audible`, `Unload` with
    pagehide, visibilitychange and unload, `NextWakeUp`, `FirstContentfulPaint`; no frames while hidden),
    `UiTimerThrottling.cs` (timer kinds by nesting, the hidden and intensive wake-up pools, the grace period of 60 s after a
    contentful paint else 5 minutes, the CPU-time budget, 30 s of recent audio), `UiEventLoop` (throttled timers, a late
    interval skipping missed beats as TimerBase does), `Window` (GLFW's iconify as `Minimized`/`Restored` input,
    `IsMinimized` from it, `RequestWakeUp`, `WaitEvents(seconds)`, `PostEmptyEvent`), `Application` (keeps updating while
    minimized, without drawing, sleeping until the next wake-up), `UiHost` (visibility from input at the update's time,
    `Audio` → `Document.Audible`, wake-up requests, `Unload`, unloading on `Dispose`), the painter reporting contentful
    paints, `Audio/Output/Audibility.cs` (Chromium's power monitor and audibility polling) with `AudioSystem.Audible`. Found
    on the way: the window's own focus and blur were FocusEvents; Chromium sends plain Events (fixed). New harness
    `Tools/VisibilityReference` (`make-visibility-references.sh`, about six minutes): `events`, `timers`, `cpu`, `audible`
    → `Reference/visibility-results.json`; `VisibilityReferenceTests` (4), `HiddenDocumentTests` (23),
    `AudibilityTests` (6). Checked in a real window too (Xvfb with openbox, the sandbox's new `--log-visibility`), which
    found that showing must happen at the window system's moment, not the hidden document's last wake-up (a late interval
    replayed its missed beats; fixed and tested). Mutations: see Docs/Notes.md, 2026-11-03. Not checked: Wayland (GLFW
    can't tell), Windows, the GPU (this was a cloud session: lavapipe only).
    *Housekeeping:* `.gitignore` (worker worktrees, local settings), the last stale `Stat Fick Source` paths in Notes.md.
    *Windows:* every project of the solution (engine, sandbox, tests, shader compiler, UI and audio benchmarks, PlayTheme)
    builds for `win-x64` from Linux with 0 errors (per project: a solution can't take a RuntimeIdentifier), the Windows
    natives copied; running there still needs the user's Windows PC.
  - **FreeType thread safety (2026-11-03, 1668 tests, +10, a worker worktree):** the cause of the flaky
    `CompositingReferenceTests(map, 1.65)` (seen once in step 3's full GPU run). The layer analysis loads glyph outlines for
    underlines that skip ink (`GlyphOutlines`; of the captured screens only the map's), and the tests' shared fonts were used
    by several threads at once while FreeType allows one thread at a time per face: a `NullReferenceException` reading an
    outline another thread's glyph load was replacing. Reproduced without forcing on the unfixed build (5 of 48 runs of the
    four screen test classes on a busy machine: four times that test, once `ScaledGameTests(passives)` from the other side
    of the race), the fixed build 40 of 40 alongside; forced, 25 of 60 against 0 of 200. Fix: `FontFace.FreeTypeLock`,
    held by every use of a face's FreeType state (`GlyphOutlines`, `SkiaGlyphs`, `GlyphRasterizer`, `AutohintFont`). The
    user's decision (2026-11-03, "Decision on FreeType's library-level gaps" above): the two library-level gaps found on the
    way were fixed too: `FontLibrary.FreeTypeLock` serializes making and destroying a library's faces and setting and using
    its LCD filter, and each library records its own filter (it was a process-wide static). Found: the FreeType the engine
    loads is built without subpixel rendering, so `FT_Library_SetLcdFilter` changes nothing (its test checks the filter each
    library was given). `Text/FreeTypeThreadingTests` (10). The full suite (1668) passes on the GPU and on lavapipe.
    Mutations: 10 (`mutate.py`, `~/.cache/stat-fick-build/claude-work/flaky-compositing/mutations.json`: each of the nine
    locks removed, and the filter made process-wide again), 10 killed.
    Details: Docs/Notes.md, 2026-11-03; Docs/Compositing-Port.md, "Threads".
  - **OpenAL outputs in one process (2026-11-05, 2317 tests, +4, a worker worktree):** the cause of the flaky
    `OutputTests.TheDefaultDevicePacesTheGraph` (seen once in M10 step 6's full GPU run, a Blender render beside it).
    `OpenAlOutput` made its context OpenAL's process-wide current one, and its AL calls went to whichever context was
    current (a source is a name within its context, a buffer within its device, the first ones the same numbers in
    each): a second output in the process took over the first's calls, and once closed left it none, so the first
    graph stopped for good with no underrun or error logged. In the full suite's parallel phase the only other output
    is `ApplicationMusicTests`' application, so the pacing test failed only when the two overlapped, at its 30 s wait
    (`OutputTests.cs:321`). Reproduced with the unchanged tests started together: 10 of 10 failed there; load alone
    didn't (100 of 100 probe runs under 16 busy loops on the 8 cores: a device-paced graph only falls behind; load only
    made the overlap likelier). Fix: `OpenAlOutput.Use()`, the output's context set on the calling thread for each
    method's AL calls and the thread's own put back (`ALC_EXT_thread_local_context`); test
    `EachOutputPlaysItsOwnStream` (two loopback outputs; fails on the old code). The user's two follow-ups, the same day
    ("Decision on the audio output's follow-ups"): after an underrun the output goes on with new audio
    (`TakeBackAfterUnderrun`: the played buffers taken back when the source is first seen stopped, before each write,
    the restart and resuming; they were played again from the queue's head; test `AfterAnUnderrunTheOutputGoesOnWithNewAudio`),
    and the default-device events shared (`DefaultDeviceEvents`: one registration for every live output, off with the
    last; each output had registered its own, so only the last made heard a change and the first disposed turned them
    off; tests `EveryOutputHearsTheDefaultDeviceChange`, `AnOutputFollowsTheDefaultDeviceUntilItIsDisposed`; the pacing
    test reopens through the callback OpenAL holds). Each new test fails with the old behaviour put back. After the fix:
    the two tests started together 20 of 20 unloaded and 30 of 30 under 16 busy loops; the full suite (2317) passes on
    the GPU and on lavapipe. Mutations: 30 (`mutate.py`, `~/.cache/stat-fick-build/claude-work/flaky-pacing/mutations.json`),
    28 killed; the 2 survivors can't differ (the context scope in `Dispose`, whose calls the device's closing right
    after makes moot; the guard on a refused thread context, unreachable). The opt-in theme check wasn't run: it renders
    offline through the synthesizer, and only the output changed. Details: Docs/Notes.md, 2026-11-05; Docs/Audio.md,
    "The output" and Status.
  - **Canvas: box antialiasing under non-uniform transforms (2026-11-05, 2380 tests, +61, a worker worktree):** the user's decision
    ("Decision on box antialiasing under non-uniform transforms"). The bug: `boxCoverage` turned a box's distance into pixels
    with one scale for the whole box, `sqrt(|det|)` of `dFdx(p)`/`dFdy(p)`, and chose the nearest edge in local units, so
    under `scaleX(s)` the edges across the unscaled axis ramped over `1/sqrt(s)` px (a 2 px bar under `scaleX(0.1)`: six
    rows, its core 66 % covered, where Chromium paints two full rows). Ground truth: two new paint fixtures in Chromium 152
    (`Tests/.../Ui/TransformPaintReferenceTests.cs`, list `Reference/transform-fixtures.json`, `Golden/ui-box-{scale,slant}@{1,1.65}.png`,
    made by `make-scaled-paint-references.sh 1 1 transform-fixtures.json` and `1.65 1 ...`; two captures identical):
    `box-scale` (2 px and 1 px bars under scaleX/scaleY 0.1–3 from the end and about the centre, mirrored; circular and
    elliptical radii, borders, a radius with a border, crisp shadows and the game's meter look under one-axis scales; the same
    boxes untransformed and uniformly scaled) and `box-slant` (a rotation after a one-axis scale, a scale after a rotation,
    skews, a rounded box and bordered boxes so, beside a uniformly scaled rotation). The rule (ported from the geometry: Skia
    fills an axis-aligned rect by exact area, which a one-pixel ramp across each edge reproduces): every distance is taken to
    device pixels before distances are compared: across an edge x = c local x changes by the length of its gradient in
    pixels (|(dFdx(p).x, dFdy(p).x)|), so the edge is (x − c)/|∇x| px away, likewise y, the nearest edge the largest in
    pixels; beyond a square corner the local way to the corner point carried to pixels whole (the derivatives' inverse); in
    an elliptical corner its distance over its gradient's length in pixels (the gradient m(e/r)/k, along the ellipse's
    normal). Only `canvas_fragment.glsl` changed (`cornerRadii` shared with the clips' `boxDistance`, which is unchanged); no
    vertex data. Against Chromium, pixels beyond 12 levels, before → after (GPU; lavapipe within 1 level of it):
    `box-scale@1` 4183 (1.62 %, worst 77) → 315 (0.12 %, worst 56); `@1.65` 6708 (0.95 %) → 790 (0.11 %, worst 56); its bars
    1336 + 540 → 0 at 1× and 2235 + 882 → 0 at 1.65 (worst 1–2 levels); `box-slant@1` 1281 (0.63 %, worst 91) → 823 (0.40 %);
    `@1.65` 2049 (0.37 %) → 1176 (0.21 %). What `box-scale` keeps is not this rule: the rounded corners' known difference (the
    untransformed control box alike), Blink's shadow clip inset and the background layers' double edge below. On slanted
    edges Chromium's CPU raster fills the box as a path (Skia's analytic scan converter: area coverage, the points snapped to a
    quarter pixel down the screen), the canvas by the ramp: the uniformly scaled rotation, which this rule doesn't touch,
    keeps 49 pixels beyond 12 at 1× (worst 18) and 124 at 1.65 (worst 27). So `box-scale` is held at the paint fixtures'
    12 levels / 0.2 % (fails before at both scales), `box-slant` at `CanvasReferenceTests`' rotated-box 12 / 1 % (passes
    before too: a guard against a misplaced or misshapen box), and the rule itself on every transform by
    `Tests/.../Canvas/BoxTransformTests.cs`: each pixel against the box's distance on the target (48 cases: 12 transforms ×
    1, 1.65 × square and elliptical corners; every pixel, a rounded corner's by its ellipse's first-order distance with the
    gradient carried to pixels by the transform itself; within 2 levels) and a scale before a rotation drawn like the
    box scaled in size, radii and border instead and only rotated (8 cases, within 2 levels). On the old shader 44 + 8 of
    them fail (the 4 uniform cases pass), and `box-scale` at both scales; all pass after, on the GPU and lavapipe. Existing
    references: the filtered suite (`Canvas|Paint|GamePaint|Scaled|Compositing|TextHinting|View3D|HiddenDocument|UiResources`,
    364 tests with the new ones) passes with the tolerances unchanged; its 98 kept renders compared with the old shader's: GPU 79 identical,
    19 differ by one level in 1–69 pixels each (largest 0.0018 %, `game-settings@1.65`); lavapipe 93 identical, 5 by one level
    in 1–3 pixels. Not identical to the bit because the old rule averaged both axes' derivative noise (`sqrt(dx.x·dy.y)`) where
    the new one takes each edge's own (`|dx.x|`, `|dy.y|`); the derivatives of interpolated coordinates carry float noise far
    from the origin. Found on the way, and the user's answers the same day ("Decision on box antialiasing under non-uniform
    transforms"): to be ported after this fix is merged, each its own step with a Chromium fixture (the first since ported,
    wider than first thought: Progress, "Paint offset of transformed boxes"): Blink rounds a
    transformed box's paint offset and keeps its fraction only along the axes the transform doesn't scale
    (`PaintPropertyTreeBuilder::UpdateForPaintOffsetTranslation`, `CanPropagateSubpixelAccumulation`), the painter
    transforms about the unrounded origin (at 1.65 a box at 250 CSS px under `scale(0.8)` ends a device pixel short; the
    fixtures put transformed boxes on multiples of 20 CSS px to keep it out); a background image layer is clipped with
    antialiasing and its tiles drawn with it too, so a fractional edge gets coverage squared (0.4 → 0.16; the meter's
    gradient under `scaleX`). Recorded as known differences (M5's "Known differences left"): slanted box edges (Skia's path
    coverage against the ramp); Blink insets an opaque box's shadow clip by one pixel (`ClipToBorderEdge`), the canvas cuts
    the shadow at the box's edge (a fractional edge shows the shadow at half); Blink's background bleed avoidance under an
    opaque rounded border isn't done (the fill shows in the border's outer edge pixels); Skia's area coverage at a square
    corner is the product of the two edges' (the canvas: the distance to the corner point); and, not checked, a blurred
    shadow under a non-uniform scale (Skia blurs with one sigma, `mapRadius`; the canvas blurs in the box's units).
    `Tools/Scripts/mutate.py` compiles the shaders (build.sh's step, forced) before building when a mutation's file is a
    shader source, and again once it is put back (until GM2-P51, 2026-12-03, when the engine's build began to compile
    them): it built only the test project, which leaves the embedded SPIR-V as it was,
    so a shader mutation ran the unmutated shader and read as a survivor (checked: a syntax error is "BUILD FAILED", the
    isotropic rule changes `canvas.frag.spv`, the restored source gives the same bytes back). The full suite (2380) passes on the GPU
    (1 min 16 s) and on lavapipe (1 min 26 s), run again with the final tests. Mutations: 10 (`mutate.py`,
    `~/.cache/stat-fick-build/claude-work/canvas-aa/mutations.json`: the isotropic scale back, the nearer edge chosen in local
    units, an edge's scale from the columns or from the axis' own derivative, three for the square corner, three for the
    elliptical corner's gradient), 10 killed. The first run left one survivor, the elliptical corner's gradient without its
    quadrant's signs: a scale before a rotation leaves the box's units a diagonal metric, where the signs can't matter, and the
    distance test then left rounded corners out; it now checks them (elliptical radii, so a circle's radius and an ellipse's
    normal part ways) and the shears kill it. Details: Docs/Notes.md, 2026-11-05 (canvas).
  - **Paint offset of transformed boxes (2026-11-05, 2435 tests, +12, a worker worktree):** the user's decision ("Decision on
    the paint offset of transformed boxes", option (a)). Blink's rule (`paint_property_tree_builder.cc`,
    `UpdateForPaintOffsetTranslation`, `CanPropagateSubpixelAccumulation`; `ElementAnimations::IsIdentityOrTranslation`,
    `KeyframeEffect::IsIdentityOrTranslation`; in `reference-src/chromium-152-source/offset/`): a box with a transform
    (`transform`, `translate`/`rotate`/`scale`, or a current animation of them; `will-change` alone makes none) gets a paint offset
    translation, its offset in the space around it rounded half up (`LayoutUnit::Round`: -40.5 to -40), and keeps the fraction
    left (the subpixel accumulation) along both axes for no transform or a translation, along the axes with scale 1 for a scale
    and translation, along none for anything else; along none under `will-change: transform`, `scale` or `rotate`; under a
    current animation or transition of `transform`, `rotate` or `scale`, along both if every keyframe of its transform animations
    is an identity or a translation, else none. The transform's origin is measured from the rounded place, the box and all
    inside it are snapped from there, and hit testing follows (Blink hit tests through the paint property trees:
    `PaintLayer::CreateLocalTransformState`); DOM geometry (getBoundingClientRect) stays layout's. Ported in the painter as a
    shift (`UiPainter._shift`): `PushTransformOf`/`RoundedTransform` move a transformed box and its contents by the dropped
    fraction (to the rounded place) and push its transform about the origin from there, `SubpixelAxes` is the which-fraction
    rule, and every position the painter reads from layout goes through `Placed`/`PlacedAt` or a shift argument of the static
    helpers it shares with input (`FieldGeometry.Of`/`EditorRects`, `RangeThumb`, `SpinButtonOf`, `CancelButtonOf`; input passes
    none), so the existing snapping measures from the rounded origin; an inline SVG's hit region is recorded at layout's place
    with the shift in its transform, since `HitSvg` (called by the document later) measures from layout's place (UiPainter.cs,
    .Content, .Controls, .Outlines, .Scrollbars, .Svg, FieldGeometry.cs); `AnimationEngine.TransformAnimationsAre` (accepted
    outside the painter) answers the keyframe question (CSS animations' tracks, transitions, script animations). Glyph
    placement stays in device space. Not touched: the compositing property trees (their geometry stays layout's; a fraction of
    a pixel). Tests (`Tests/.../Ui/TransformOffsetReferenceTests.cs`, list `Reference/offset-fixtures.json`,
    `Golden/ui-offset-{boxes,measured}@{1,1.65}.png`, made by `make-scaled-paint-references.sh 1 1 offset-fixtures.json` and
    `1.65 1 ...`, two captures identical): `offset-boxes` against Chromium's pixels at the paint fixtures' 12 levels / 0.2 %
    (cards with a border, a positioned chip and text under `scale(0.8)`, `scaleX`, `scaleY`, a translation, a scaled card in a
    scaled box, the game's meters and the boss intro's bar inside boxes at fractional places, an untransformed card, a scaled
    card at -40.5 px); `offset-measured` by geometry, the left and top edges of each card and its chip measured as summed
    coverage between two colours, within 0.1 px of Chromium's (the user approved 0.1 px on 2026-11-05) (the composited cards,
    `will-change` on a scale and on a translation, a scale animation, a translation animation and one from a translation to a
    scale paused on the translation, whose pixels differ by cc's raster; a rotated card, whose slanted edges differ by Skia's
    area coverage; the card at -40.5 px): measured, everything within 0.01 px but the `will-change` scale's chip, 0.073–0.076 px
    (cc rasters that layer itself); a rule broken puts an edge 0.3–1 px off. Engine only:
    `AScaledBoxPaintsTheSameFromPlacesThatRoundAlike`, a card with every kind of content (decorations and shadow, text and its
    decorations, a disclosure marker, a checkbox, a range, a select, number, search and text fields with the number field's spin
    button or the search field's cancel button and the caret shown, one focused then the other, an inline SVG, a clipped box, a
    scroller's scrollbars, an outline) under `scale(0.8)` at 19.72, 19.9, 20.1 and 20.28 px, which round alike at 1 and 1.65 and
    span most of the pixel (so a position snapped from layout's place crosses a half pixel between two of them whatever its
    fraction), every pixel equal; `AScaledBoxHitTestsTheSameFromPlacesThatRoundAlike`, the same card hit-tested on a half-pixel
    grid from three of those places, every point the same element (its SVG's shapes included); and
    `ABoxInATransitionToAScaleDropsTheFraction` (Chromium's harness can't hold a transition), a box at the start of a transform
    transition from a translation to a scale painting the same from places that round alike. Before the port (the painter on
    `main`): `offset-boxes` 1725 pixels past 12 levels at 1× (1.04 %, worst 189) and 2509 at 1.65 (0.55 %); 10 measured edges
    past 0.1 px at 1× (the cards' own edges 0.1 px, their chips 0.9–1 px) and 1 at 1.65; the rich card thousands of pixels apart
    (5510 and 14100 between 20.1 and 20.25 px); after: 47 and 43 pixels (square-corner coverage, a known difference), every
    measured edge within 0.08 px, the rich card equal and hit alike. Existing references: the filtered suite
    (`Canvas|Paint|GamePaint|Scaled|Compositing|TextHinting|View3D|HiddenDocument|UiResources|JiruanCard|GameHit|Transform`) passes
    with the tolerances unchanged and its 107 kept renders (the cutscene card's five passing moments among them) are identical to
    the painter's before the port, on the GPU and on lavapipe. The full suite (2435 passed, 1 held: the cutscene card at 1.4 s)
    passes on the GPU (1 min 16 s) and on lavapipe (1 min 39 s). Mutations: 29 (`mutate.py`, `~/.cache/stat-fick-build/claude-work/canvas-aa/offset-mutations.json`: the rule kept or dropped everywhere, its rounding floored or away from zero, the origin from the unrounded place, the contents not moved, the move not undone, the `will-change` rule, the animation rule by the value shown, always, never, without transitions or by the first keyframe, the scale's axes swapped or both kept, and every routed read at layout's place: decorations, overflow clips, text lines, the disclosure marker, replaced content, scrollbars, outlines, the range thumb, a select's text, the spin and cancel buttons, field text, the caret, the SVG's hit region), 29 killed. The first run, with the rich card at two places 0.15 px apart, left three survivors (scrollbars, spin button, an SVG content read used only for DOM geometry): the places now span most of the pixel, and the DOM-geometry read takes layout's place outright.
    Details: Docs/Notes.md, 2026-11-05 (paint offset).
  - **Canvas: blurred shadows under non-uniform transforms (2026-11-05, 2516 tests and 6 held, +81, a worker worktree, rebased on `0731233`):** the user's
    decision ("Decision on blurred shadows under non-uniform transforms"). The rule, from the source: Blink paints a box
    shadow (`BoxPainterBase::PaintNormalBoxShadow`, `PaintInsetBoxShadow`) with a draw looper whose blur respects the
    transform (`DrawLooperBuilder::kShadowRespectsTransforms`, sigma = blur / 2, `ShadowData::BlurAsSigma`), which cc applies
    as `SkMaskFilter::MakeBlur(kNormal, sigma, respectCTM = true)` (`cc::DrawLooper::Layer::Apply`); Chromium's CPU raster
    (SkBitmapDevice, the mask filter not turned into an image filter there) blurs the shape's device mask with
    `SkBlurMaskFilterImpl::computeXformedSigma` = min(`SkMatrix::mapRadius`(sigma), 128), the geometric mean of the lengths the
    matrix gives a step along x and along y: one sigma on the device, the same in every direction (`SkDraw::drawPath`,
    `SkMaskFilterBase::filterPath`, `SkBlurMask::BlurRect`/`BoxBlur`). The canvas blurred in the box's units instead (σ 6 across
    the card's bar under `scaleX(0.2)`, Chromium's 2.68). Now `canvas_common.glsl`'s `shadowBlur` gives that device blur in the
    box's units as a Gaussian of covariance device² (M⁻¹)(M⁻¹)ᵀ (M the columns x0, x1): sigma x = device |x1| / |det|, sigma y =
    device |x0| / |det|, correlation −(x0 · x1) / (|x0| |x1|) (zero unless the transform shears the box's axes), and
    `blurredBox` (Wallace's closed form) integrates each sampled row across x with the x blur given that row (mean moved by
    correlation × σx/σy × the row's offset, sigma by √(1 − correlation²)); `canvas.vert` reaches 3 sigma along each axis. Ground
    truth: `Tests/.../Ui/ShadowTransformPaintReferenceTests.cs`, list `Reference/shadow-fixtures.json`, `Golden/ui-shadow-*@{1,1.65}.png`
    (`make-scaled-paint-references.sh 1 1 shadow-fixtures.json` and `1.65 1 ...`; only this list captured): `shadow-scale-x` and
    `shadow-scale-y` (outer, offset and spread, inset, inset offset and spread, rounded, around a box with no background, blur
    12, under none, `scale(0.6)`, scaleX/scaleY 0.2, 0.6 and 2), `shadow-blurs` (blur 4 and 24, outer with and without spread
    and offset, inset), `shadow-rotate` (a uniform rotation, `rotate(30deg) scaleX(0.4)`, `scale(2, 0.5) rotate(30deg)`,
    `skewX(25deg)`), `shadow-card` (the card's track and bar, `scaleX(0.2)` and 0.6) and `shadow-card-animated` (the same under
    the card's CSS animation, paused). Static and animated: the glow identical; at 1× the animated bar's two ends softer (the
    composited layer resampled: x = 83, 84 give 65, 161 where the static bar gives 29, 197, as the card at 1.4 s shows), at 1.65
    no pixel differs. Pixels beyond 12 levels, before → after (GPU; lavapipe within a few pixels): `shadow-blurs` 4.53 % /
    4.59 % (1× / 1.65) → 0.09 % / 0.15 %; `shadow-card` 0.86 % / 0.83 % → 0 / 0 (worst 7 / 6 levels; before the rebase on the
    paint offset's rounding, 12 pixels at the bar's left end at 1.65); `shadow-card-animated` 0.86 % / 0.83 % → 0.003 % / 0; `shadow-scale-x` 5.9 % / 6.1 % →
    0.33 % / 0.26 %; `shadow-scale-y` 5.8 % / 6.0 % → 0.33 % / 0.26 %; `shadow-rotate` 3.4 % / 3.3 % → 0.59 % / 0.47 % (1.48 % /
    1.35 % with the axes' blurs taken as independent: the shear's corners). The cutscene card (`JiruanCardTests`, Chromium's
    `cutscene-card-*.png`): 1.4 s 2,133 → 60 (0.007 %; 56 of them the overture's italic glyph, 4 the bar's composited left end,
    worst 46), so it is un-held and passes at its 12 levels / 0.2 %; 2.5 s 1,226 → 61; 3.4 s 6 → 4; 4.6 s 25 → 25. Held (the
    user's answers the same day, "Decision on blurred shadows under non-uniform transforms": (2) is ported as the next step,
    which un-holds them, (1) and (3) are known differences): `shadow-scale-x`, `shadow-scale-y` and `shadow-rotate`, for three
    more rules: (1) Blink's
    `PaintPropertyTreeBuilder` gives a box whose transform is a 2D scale (`NeedsEffectFor2DScaleTransform`: not
    will-change, not a running compositor animation, no backdrop filter around, not preserve-3d, not replaced) an effect node of
    opacity 1, which `PaintChunksToCcLayer` emits as a `SaveLayerAlphaOp` bounded by its chunks' drawable bounds in the box's
    units, so a shadow blurred past its own ink overflow on the device (σ√s against 3σ·s along a shrunk axis) is cut at that
    rect rounded out to whole pixels (seen in cc's display item trace; a rotation after the scale makes no node and no cut; the
    card's bar ends cut 3.6 px out, by 1–3 levels); the painter makes no such node; (2) `AreaCastingShadowInHole`: the inset
    shadow's caster is the padding box outset by the blur radius (and the spread's size if negative) with its offset copy,
    minus the hole, so along an axis the transform shrinks the frame is thinner than the device blur (Chromium lighter by up
    to 15 levels inside a `scaleX(2)` box's long edges); measured as an experiment (box × (blur(frame rect) − blur(hole))):
    `shadow-scale-x` 0.33 → 0.17 %, `shadow-scale-y` 0.33 → 0.21 %, `shadow-rotate` 0.59 → 0.35 %, `shadow-blurs` 0.09 →
    0.02 %, and existing references move by at most 4 levels (`css-shadows`, `scale2-shadows`; the game screens 1–3);
    (3) `SkBlurMask::BlurRect` rounds the blurred rectangle's edges to whole pixels and the nine-patch stretches its middle,
    so a fractional edge's glow sits up to half a pixel off (an asymmetric glow around a box whose spread or offset scales to a
    fraction). Tests: `Tests/.../Canvas/ShadowTransformTests.cs`: each pixel (every other one each way) within the shadow's reach
    against the shape blurred on the target in the target's own axes (its rows' extents integrated across x in closed form,
    weighted down y piece by piece between the corners' heights), 72 cases (12 transforms, shears included, × outer, outer
    with spread and offset, inset with spread and offset × 1, 1.65) within 4 levels (the canvas's four rows and error
    function: 3.2 at most, the untransformed box alike), and a 300 px blur past the cap of 128; on `main`'s shader every
    non-uniform case and the cap fail (12 uniform ones pass, as they must). Existing references: the filtered suite
    (`Canvas|Paint|GamePaint|Scaled|Compositing|TextHinting|View3D|HiddenDocument|UiResources|JiruanCard`, 465 with the new
    tests: 459 pass, the 6 held cases skipped) passes on the GPU and on lavapipe; its 104 kept renders other than the card's
    and the new fixtures' are identical to `main`'s to the bit (checked before and after the rebase on `0731233`) (untransformed and uniformly scaled shadows unchanged); only the card at
    2.5, 3.4 and 4.6 s changed, nearer Chromium. The full suite passes: 2516 tests and 6 held (the three
    fixtures at both scales) on the GPU (1 min 13 s) and on lavapipe (1 min 32 s). Mutations: 15 (`mutate.py`,
    `~/.cache/stat-fick-build/claude-work/shadow-blur/mutations.json`, made by `make-mutations.py` beside it: the old rule back,
    √|det| for mapRadius, no cap, the axes swapped, the correlation dropped or its sign flipped, the row's shift dropped or
    reversed, its sigma not narrowed, the rows weighted or sampled with the x sigma, the quad's reach in the box's units or the
    smaller axis's, the outer shadow and the inset hole with the old sigma), 15 killed; nothing written to the player's real
    folders.
    The source files are saved in `reference-src/chromium-152-source/shadow/` and `reference-src/skia/`. Details: Docs/Notes.md,
    2026-11-05 (shadow blur).
  - **Canvas: inset shadows cast from Blink's frame (2026-11-05, 2547 tests, +31, none held, a worker worktree, branch `shadow-inset-caster` on `5c11c06`):**
    the user's answer (2) in "Decision on blurred shadows under non-uniform transforms". Blink paints an inset shadow
    (`BoxPainterBase::PaintInsetBoxShadow`) by filling, with the blurring draw looper, a rect with the hole cut out
    (`FillRectWithContouredHole`, clipped to the padding box): the rect is `AreaCastingShadowInHole` (the padding box outset
    by the blur radius, and by the spread's size when it is negative, joined with that moved back by the offset), the hole the
    padding box shrunk by the spread, and the looper moves both by the offset. The canvas cast it from everything outside the
    hole. Now `canvas.frag` takes the frame's blur less the hole's (blur is linear; the frame blurred whole in eight rows,
    `blurredBoxRows`, the hole in the usual four, since the errors of the two add), unblurred inset shadows unchanged, and an
    empty hole fills the box as Blink does. Along an axis a transform shrinks the frame is thinner than the device blur (under
    `scaleX(0.2)` 2.4 px against σ 2.68), and Chromium's shadow is lighter there by up to 15 levels. Pixels beyond 12 levels
    against Chromium, before → after (GPU, 1× / 1.65; lavapipe within 0.03 %): `shadow-scale-x` 0.33 % / 0.26 % → 0.17 % /
    0.16 % (un-held); `shadow-scale-y` 0.33 % / 0.26 % → 0.214 % / 0.17 % (1.65 un-held, 0.19 % on lavapipe); `shadow-rotate`
    0.59 % / 0.47 % → 0.35 % / 0.21 % (un-held at `box-slant`'s 12 / 1 %, as the user decided); `shadow-blurs` 0.09 % / 0.15 % →
    0.02 % / 0.05 %. `shadow-scale-y` at 1×, held to the user's 0.25 % (2026-11-05): 1,059 pixels against the 0.2 % limit's 992,
    598 of them at its two `scaleY(0.2)` boxes with a spread (Blink's 2D-scale effect cutting the glow at their own ink
    overflow, 3.6 px out, and Skia's rect blur rounding the shape's fractional edges: 29 levels on the offset box's lower
    edge), 276 at the offset and spread box under `scale(0.6)` (the rounding) and 178 at the rounded box's corners (untransformed
    alike: Skia blurs a round rect's mask, the canvas Wallace's closed form). Tests: `ShadowTransformTests`' inset cases expect
    the frame's blur less the hole's (a new inset case with a negative spread and offset; 97 cases, worst 3.8 levels against
    4, 4.3 with the frame in four rows); on the previous shader 42 of the 48 inset cases fail (the 6 that pass: the negative
    spread untransformed and uniformly scaled at both scales, and under `scaleX(-0.4)` and `scaleX(0.6)` at 1×); and
    `AnInsetShadowWithNoHoleLeftFillsTheBox` (a 25 px spread leaves no hole: Blink fills the padding box unblurred).
    Existing references (GPU and lavapipe alike): 88 renders identical; `css-shadows` and `scale2-shadows` by up to 4 levels
    (`css-shadows` nearer Chromium: its moved pixels' summed difference 3,545 → 2,170); the 22 game screens mostly by 1 level,
    `game-sheet` by up to 3 (1×) and 4 (1.65, 2 pixels), every one a little further from Chromium (e.g. `game-sheet@1.65`'s
    pixels beyond 12 levels 174,193 → 175,652, `game-settings@1.65` 51,628 → 51,670, the rest by 0–18): their blurred inset
    shadows (the cards' `inset 0 0 42px var(--inner-shade)`, `inset 0 0 22px #000c`) lose the frame's Gaussian tail beyond 2σ,
    up to 2.3 % of the colour, where Skia's triple box blur (`SkMaskBlurFilter`) has almost no tail there, so the frame barely
    changes Chromium's. All within their tolerances; the user kept the port so and recorded the kernel's shape as a known
    difference (2026-11-05). The full suite passes, 2547 tests and none held, on the GPU (1 min 12 s)
    and on lavapipe (1 min 38 s). Mutations: 8 (`mutate.py`, `~/.cache/stat-fick-build/claude-work/shadow-blur/inset-mutations.json`,
    made by `make-inset-mutations.py` beside it: the old caster, the frame without the blur radius or by σ, a negative spread
    not widening it, without its offset copy, not moved by the offset, in four rows, an empty hole left empty), 8 killed;
    nothing written to the player's real folders.
  - **Background layers as Blink paints them (2026-11-06, 2597 tests, +17, none held, a worker worktree, branch `background-layers-aa` on `5af923e`):**
    the user's decision of 2026-11-05 ("Decision on background layers"): the whole layer rule, seamless tiling included.
    New `UI/Paint/UiPainter.Backgrounds.cs` ports `BoxPainterBase::PaintFillLayer` and `BackgroundImageGeometry` in device
    pixels with LayoutUnit arithmetic: the dest snapped, edges a border hides ending at the snapped inner border
    (`ObscuredBorderOutsets`), the positioning area snapped to the inner border, tile sizes (lengths, percentages, auto from
    the natural size or ratio, contain and cover with their rounding, generated images against the snapped area), repeat,
    space, round and no-repeat (a no-repeat tile's place rounded to a whole pixel), the phase (`ComputeTilePhase`,
    `IntMod` truncating), the dest cut to the box and snapped again; `background-attachment: fixed` against the viewport,
    composited when Blink composites it (`CanCompositeBackgroundAttachmentFixed`: not with LCD text strongly preferred, a
    single layer, no shadow, appearance or radius, at most 8 such boxes) and painted over the viewport clipped to the box,
    and scrolling under a transformed box (`HasBackgroundFixedToViewport`); bleed avoidance (`ComputeBleedAvoidance`:
    shrinking under an opaque rounded border; the clip layer approximated by a rounded clip on each draw, a known
    difference by the user's decision of 2026-11-06, "Decision on background layers"). Drawing:
    the bottom layer as the box's (rounded) rect when one tile covers it (`PaintFastBottomLayer`, square boxes too,
    `ContouredRect::HasRoundCurvature` holding without radii), else one draw per layer over the snapped dest, square boxes
    unclipped and rounded ones under the antialiased rounded clip: a single tile drawn from its source rect
    (`OptimizeToSingleTileDraw`; a gradient's rect cut to the tile, `GradientGeneratedImage::Draw`), repeated tiles as a
    pattern: a raster image through the repeat sampler, a gradient, an SVG or spaced tiles drawn once into a tile texture of
    Skia's picture-shader size (`PaintRecord::GetFixedScaleBounds`: the step through the transform's column lengths, rounded
    up) and repeated from it, so tiles have no seams (a spaced SVG tile clipped to whole texture pixels,
    `SVGImage::DrawPatternForContainer`). SVG images are drawn at the box's zoom, and one with a natural size is scaled like
    any image. The canvas's tile API (approved the same day): `Canvas.PushTile`/`PopTile` (draws in the tile's pixels, no
    colour filter or blend, grayscale text; an exact-size target from `CanvasRender.AcquireExactTarget`'s pool, rendered as a
    child command before the pass that samples it) and `DrawImage`'s `premultiplied` flag (`KIND_COMPOSITE`); no shader or
    batching change; `PaintTarget.PushTile`/`PopTile`/`DrawTile` keep a tile's content out of display items and hit regions.
    Found against Chromium on the way (probes in `claude-work/canvas-aa/probe/`: game screens with the header's background
    varied, traced with `make-layer-references.sh`'s tool, and a hidden Electron app reading `LayerTree.snapshotCommandLog`):
    the fast path for square boxes (`CompositingReferenceTests` `settings` and `companions` at 1× failed without it: the
    dialog header's gradient, 101.296875 px tall with a 1 px border, is one tile only by the snapped size the fast path
    tests, and only one tile is opaque); and at 1.65 the composited fixed background and the spaced SVG's pixel-snapped clip
    (the dashed border's 128 pixels there are the border painter's dash ends, a known difference). Tests:
    `Canvas/CanvasTileTests` (9: a tile repeated equals its content drawn at each place, at 1× and 2×; no seams at fractional
    places, at 1.65 and under `scaleX(0.4)`; a half-transparent tile premultiplied once; filtered and blended once where it is
    drawn, with and without multiply; exact and recycled textures) and `Ui/BackgroundLayerReferenceTests` (8: the fixture
    `bg-layers`, 37 boxes, Chromium 152 at 1× and 1.65 captured twice identically into `Golden/ui-bg-layers@*.png` from
    `Reference/background-fixtures.json`, its own list, so no other reference was recaptured; the image within 12 levels /
    0.2 % (0.157 % at both scales); each box outside its rounded corners at most 2 pixels past 12; no colour bleeding through
    an opaque rounded border; a pattern its box's drawing). Main fails it: 0.36 % at 1× and 3.1 % at 1.65 on the first
    version. Every UI, canvas and card reference before → after (`claude-work/canvas-aa/moved.py`, summed difference against Chromium): 99 renders unchanged on the GPU, 97 on lavapipe; the 22 game screens nearer on 16 / 19 (GPU / lavapipe) and farther on 6 / 3 (`game-combat`, `game-companions@1.65`, `game-map` and `@1.65`, `game-sheet`, `game-shop@1.65`; by 0.06–2.8 %), all well inside their 24 levels / 3 %; past 24 levels `game-sheet@1.65` 104,723 → 100,554, `game-settings@1.65` 33,276 → 33,242, `game-shop@1.65` 5,105 → 4,875 (past 12 levels 12,156 → 13,918, in its blurred backdrop), the most added 19 (`game-inventory@1.65`); `box-scale` nearer at both scales. The user was shown these numbers (2026-11-06) and chose to merge (not to merge with
    the six farther screens looked into first, nor to wait). Mutations: 38 (`claude-work/canvas-aa/background-mutations.json`,
    made by `make-background-mutations.py`): 35 killed (9 of them after the tests the first run asked for: the per-element check,
    the filter and blend test, the pattern's drawing, the no-repeat, round, inside and coloured-border cases), 3 survivors
    accounted for: a tile's content recorded as display items (the analysis pass draws no tile content, and in the draw
    pass its items join the box's chunk), `IntMod` floored (the first tile one whole step later: a repeated tile draws the
    same pixels, only the single draw becomes a pattern), the clip layer painted as no bleed avoidance (the approximation
    draws exactly that; kept by the user's decision of 2026-11-06). The full suite passes, 2597 tests and none held, on the GPU (1 min 15 s) and on
    lavapipe (1 min 30 s); nothing written to the player's real folders.
  - **Text first in a paint chunk (2026-11-06, 2803 tests, +7, none held, a worker worktree, branch `lcd-first-text`, rebased on `42fdd90`):**
    found by M11 step 4 (the editor's status line, in a box with `overflow: hidden`, grayscale where Chromium's is LCD);
    "Text first in a paint chunk" above. The cause, in `UI/Paint/PaintTarget.cs`: the draw pass set `Canvas.TextLcd` from a
    chunk's verdict only in `CurrentChunk`, when it made a chunk, and a display item (`BeginItem` … `EndItem`) joins, and
    makes, its chunk in `AddItem` when it ends, after its text was drawn; so text drawn in an item whose chunk didn't exist
    yet took the verdict of the chunk made last. That happens when the text is the first thing recorded in a new chunk: in
    the contents of an `overflow: hidden` or `clip` box (also a scrolled `overflow: hidden` one, after its scroll hit test),
    and the parent's text after a stacked layer's subsequence (or after a drawn canvas's foreign chunk). Only text reads the
    verdict (`Canvas.UseLcd`); an opacity layer's start from the backdrop comes from the analysis by effect, not by order;
    a drawing outside an item makes its chunk before it draws. Reached: text fragments (glyph runs, their shadows, selected
    slices) and a replaced control's label or value (`DrawText` and `DrawGlyphs` in the control's item). Both ways: a chunk
    without text has a grayscale verdict, so text first after one went grayscale where Chromium has LCD (the common case);
    after a layer with LCD text, text first in a grayscale layer went LCD. Not reached: `auto` and `scroll` scrollers (the
    scrolling contents' hit test makes their chunk first), clip-path and CSS clip (in the box's own state: its hit test
    makes the chunk), text after a drawing or a hit test in its chunk. A probe (each text drawing's verdict against its
    chunk's; `claude-work/lcd-first-text/with-probe.diff`) over every UI, canvas, card and editor reference found only the
    editor's status line (both screens, both scales) and a space after the rich card's inline SVG
    (`TransformOffsetReferenceTests`; a space draws nothing): no game screen. Chromium (Blink's `drawing_recorder.cc/.h`
    and `paint_controller.h` fetched into `reference-src/chromium-152-source/lcd/`; `paint_chunker.cc`, `tile_manager.cc`,
    `raster_buffer_provider.cc` and `picture_layer_impl.cc` already there): cc rasters a layer's tiles with or without LCD text as
    a whole (`TileManager`: `use_lcd_text = tile->can_use_lcd_text()`; `RasterBufferProvider`), so every display item takes
    its layer's verdict, and an item joins the chunk current when it ends (`DrawingRecorder`'s destructor →
    `PaintController::CreateAndAppend` → `PaintChunker::IncrementDisplayItemIndex` → `EnsureCurrentChunk`, a new chunk when
    `WillCreateNewChunk`). The fix: `PaintTarget.UseChunkTextVerdict` before each text drawing (`DrawGlyphs`, `DrawText`)
    takes the verdict of the last chunk or, when one will start, of the next (`WillCreateNewChunk`, shared with
    `CurrentChunk`); `CurrentChunk` no longer sets it. The analysis pass is untouched (chunks, layers and verdicts as
    before). Test `Ui/ChunkTextLcdReferenceTests` (7): the fixture `chunk-text-lcd`, 13 cases each on the page's opaque
    background and in a transparent composited layer of its own (text first in an `overflow: hidden`, `clip` and hidden
    box with its own background, in a clip-path box, under a CSS clip, in a scroller, in a `will-change: transform` box,
    grayscale by rule, in an opacity box, after a drawing in its chunk, after a stacked layer's subsequence in other
    properties and in the same ones (a subsequence made for its hit testing), after a layer with LCD text in a layer
    without, the editor's status line), Chromium 152 at 1 and 1.65 captured twice identically into
    `Golden/ui-chunk-text-lcd@*.png` from its own list `Reference/chunk-text-fixtures.json` (no other reference
    recaptured): the image within 12 levels / 0.2 %, and every case's box with no pixel past 12 levels (all within 2
    levels; the scroller's bar left to the scrollbar fixtures: two arrow pixels at 14 levels at 1.65); and a control's
    label taking its own chunk's verdict after text of the other one, both ways (the engine alone: a select's label sits
    a device pixel below Chromium's at 1.65, "Text first in a paint chunk" above). Main fails the fixture: 6,170 pixels
    past 12 levels at 1× (2.6 %), 11,769 at 1.65 (1.8 %); after the fix 0 and 4. Every other UI, canvas, card and editor
    reference before → after (`claude-work/lcd-first-text/moved.py`, against Chromium): 126 renders identical on the GPU
    and on lavapipe (all 22 game screens at both scales, the paint, text, transform, offset, shadow, background and canvas
    fixtures, the card; the compositing references compare layers, which the fix doesn't touch), the editor's four nearer,
    none farther: pixels past 12 levels `shell` 435 → 0 (1×) and 843 → 28 (1.65), `dialog` 389 → 57 and 598 → 110 (GPU;
    lavapipe 436 → 0, 843 → 28, 388 → 57, 601 → 109); what is left there is rounded corners' antialiasing. Mutations: 13
    (`claude-work/lcd-first-text/mutations.json`, made by `make-mutations.py` beside it; run headless under the lock): 8
    killed (no verdict for glyph runs, none for a control's laid-out label, main's rule of the last chunk made, always the
    next chunk, a forced new chunk or other properties not seen, LCD or grayscale everywhere), 5 survivors that can't
    differ: a chunk of another kind not seen (scroll hit test, scrollbar and foreign chunks always force the next chunk
    anyway), no chunk yet not seen (the root's background or hit test data always makes the first chunk before any text),
    a chunk past the analysis's taken as LCD (the draw pass makes the analysis's chunks exactly), suppressed drawings
    given a verdict (no text is drawn while chunks are suppressed: scrollbars, a canvas's image, a background tile, where
    SVG text isn't drawn), and a glyph run's verdict taken before it is recorded (outside an item the record makes the
    chunk the verdict named; inside one it makes none); nothing written to the player's real folders. The full suite
    passes on `8c06f86` (2683 tests: 2676 and 7 new; the GPU 1 min 9 s, lavapipe 1 min 34 s) and, rebased, on `42fdd90`:
    2803 tests (`main`'s 2796 and 7 new), none held or skipped, on the GPU (1 min 12 s) and on lavapipe (1 min 34 s), run
    inside a headless Wayland compositor (`claude-work/lcd-first-text/full-run.sh`: cage on wlroots' headless backend, so
    no test window reaches the screen); the player's real game folder stayed missing and the Documents folder's top level
    unchanged. On `42fdd90` the 22 game screens' renders with the fix equal `main`'s pixel for pixel, on the GPU and on
    lavapipe. Found and left (not this fix's; open in "Small tasks left from earlier milestones", no go yet): a control
    label's baseline at 1.65, and a composited box's text judged off its opaque background at 1.65.
  - **M9 step 1, pack container and virtual file system (2026-11-03, 1184 tests):** four questions asked on the way, all answered as recommended (Q28–Q31 in `Docs/Assets.md`: names Windows can't hold refused too; a misnamed loose file stops the mount; mods are `.pak` in any case in ordinal name order; the old game's class files renamed at port time). `Engine/Statventure/Packs/`: `PackPath` (the rule), `PackFile` (the 64-byte `SVPK` header and the index checked at open, every entry's SHA-256 on every read, positional reads from several threads, `Verify`, `ExtractTo`), `PackWriter` (Brotli quality 11, window 22, entries in parallel, raw unless strictly shorter, re-pack reuse of unchanged entries by content hash after checking them, written to a temporary file then renamed), `VirtualFileSystem` with `Mount.Pack`, `Mount.Folder` (optionally below a place, e.g. `classes`) and `Mount.Mods` (topmost wins, union listing, `Origin`, an atomic `Reload` with `Reloaded`), `DataFileException` naming the file and entry. `Tools/Packer` (`pack`, `list`, `verify`, `extract`), in the solution. `../.gitattributes`: `*.pak` and step 2's `*.rec` binary. 138 tests in `Tests/Statventure.Tests/Packs/`; the full suite passes on the GPU and on lavapipe. 95 mutations, 93 fail a test after four gaps were closed; the 2 survivors can't differ here (read sharing only: Linux's `FileShare` is advisory; no flush to disk: a crash only). Not checked: Windows (sharing, renaming over an open pack).
  - **M9 step 2, the record serializer (2026-11-03, 1229 tests):** six format details asked on the way, all as recommended (Q32–Q37 in `Docs/Assets.md`; "Decisions for M9"). `Engine/Statventure/Records/`: `[Record(name, version)]`, `[Field(n)]`, `[Subtype(tag, type)]`; `RecordFamily` (a type's versions, frozen copies nested in it, upgrades), `RecordLayout` (compiled getters and factories, unions), the codecs of every field kind the later steps' records use (numbers, strings, bytes, enums, vectors and matrices, nullables, lists, dictionaries, ordered pair lists, records, unions), the binary form (type table, LEB128 counts, little-endian numbers, floats bit for bit, presence bytes, blocks) and the JSON form (`$types`, camelCase, shortest numbers, NaN as strings, base64, `$type`), `RecordSerializer` (the API), `RecordFormatException` (reason and path). Tests `Tests/Statventure.Tests/Records/` (45): both forms of every kind, exact bytes and text, damage of every kind, versions and upgrades from committed fixtures of past versions (`Tests/Statventure.Tests/Data/Records/Fixtures`, binary ones `.rec`), and the layout guard (`Data/Records/Layouts/<type>.txt`, recorded with `STATVENTURE_RECORD_FIXTURES=1`). The full suite passes on the GPU and on lavapipe; mutations: 103, all fail a test after one gap was closed (a nullable positional parameter without a default must be given, as a state's clip). The engine's own records come with steps 5–8.
  - **M9 step 3, records in packs, the packer's JSON input and dump, `Application.Data` (2026-11-03, 1358 tests):** five questions asked on the way, all as recommended (S3-1–S3-5 in `Docs/Assets.md`; "Decisions for M9"). `Engine/Statventure/Packs/`: record entries (flag bit 1; `PackWriter.AddRecord`, `PackEntry.IsRecord`; a record beside its loose file refused), `VirtualFileSystem.Load<T>` and `IsRecord` (a pack's binary form or a loose folder's `<path>.json`, every misuse and damage a `DataFileException` naming the pack and entry or the file), the loose rule (`LooseRecord`, `LooseFolder`: a `.json` starting with `"$types"` is a record, a start that isn't JSON fails the mount), `PackWriter.AddFolder` with records' JSON forms and importers (`Importers.cs`: `[Importer(name, endings)]`, `IImporter`, `ImportContext`), `PackFile.ExtractTo` in the loose form and `RecordJson`, `PackDump`, `RecordTypes`. `Core/Application.cs`: `Data` (the area packs by name, `classes/`, the development folder from `ApplicationOptions.DevelopmentFolder` or `$STATVENTURE_DEV_FOLDER`), mounted before the window. `Tools/Packer`: `dump`, records in `pack`, `list` and `extract`; `textconv.sh`, git's driver (`../.gitattributes` `*.pak binary diff=pak`; one `git config` line per clone, in `engine/CLAUDE.md`). `TestPaths.Packs`. 129 new tests in `Tests/Statventure.Tests/Packs/` (267 there). The full suite passes on the GPU and on lavapipe; mutations: 101, all fail a test after three gaps were closed (an escape lost from a test case, a folder listing that happened to be sorted on tmpfs, a cut byte order mark only short reads show); one failed its tests only as seen by hand (`mutate.py`'s `grep` took its output for binary). Later need noted in `Docs/Assets.md`: an "update" command once a pack holds imported and editor-made entries.
  - **M9 step 4, the game folder, saves, settings and character files (2026-11-03, 1535 tests):** six format details asked on the way, all as recommended (Q38–Q43 in `Docs/Assets.md`; "Decisions for M9"). `Engine/Statventure/Storage/`: `GameFolder` (the per-user folder by system and environment, a pure function), `GameStorage` (settings, `saves/`, `mods/`; one background writer, `Flush`, `WriteFailed`, "Open game folder" as Electron's `shell.openPath`), `SaveFile` (the 48-byte `SVSV` header, `SaveState`: missing, readable, damaged, unreadable), `SaveSlots` (named slots, the backup through `File.Replace`, damaged and unreadable files kept aside on the next write, `Delete`), `Settings` (a JSON object keeping every key, typed get and set, upgrades, unusable files kept as `settings.broken.json`), `CharacterFile` (export and import of the JSON form, the old game's 10 MiB limit), `DocumentsFolder` (Chromium 152's XDG lookup and its making of the folder), `FolderListing`. `Tools/DocumentsReference` and `Tools/Scripts/make-documents-reference.sh` capture Electron's `app.getPath("documents")` in 46 environments (and .NET's `MyDocuments`, which differs in 31) into `Tests/Statventure.Tests/Data/Storage/documents-reference.json`. 177 tests in `Tests/Statventure.Tests/Storage/`, with old-version saves, character files and settings in `Data/Storage/`. Calling `GameStorage.Flush` when the application quits (`Application.cs`) is left to step 9 or the port; until then the writer's foreground thread keeps the process alive until pending files are written. The full suite passes on the GPU and on lavapipe; mutations: 137, 135 fail a test after one gap was closed (a 46th Documents case: a backslash just before the end of an unclosed value) and a redundant line was removed; the 2 survivors can't differ (no flush to disk: a crash only; settings' `AllowDuplicateProperties = false`, which `JsonObject` enforces anyway). Not checked: Windows.
  - **M9 step 5, models and state machines in packs (2026-11-03, 1600 tests):** one question asked on the way, answered as recommended (S5-1 in `Docs/Assets.md`: a model or state machine that reads but breaks its rules is checked at load; "Decisions for M9"); the step's record type names, field numbers and machines anywhere by path accepted with it. `Render3D/ModelData.cs`: the model's record types (`model`, `model.node`, `.mesh`, `.primitive`, `.joints`, `.material`, `.skin`, `.animation`, `.channel`, `.event`, all version 1: `ModelData` as `GltfImport` gives it), `ModelData.Load(files, path)` and `Validate()` (what `GltfImport` checks plus the node, mesh, skin, material, root and joint indices it leaves to BRUTAL); `Render3D/ModelImporter.cs` (`[Importer("models", ".glb")]`: one checked record per `.glb` at its path without the ending); `Model.Load(device, files, path)`; `Animation/StateMachineDefinition.cs`: the state machine's record types (`animation.state-machine`, `.parameter`, `.condition`, `.state`, `.transition`, `.layer`), packed from their JSON form, `StateMachineDefinition.Load(files, path)` validating; `Packs/VirtualFileSystem.Problem(path, problem, inner)` (a path's place named as the file system's own errors name it, for every loader that checks what it read). 65 new tests: `Render3D/ModelPackTests.cs` (the 12 test models from a pack and from their JSON form equal `GltfImport`'s bit for bit; four Blender scenes drawn from pack-loaded models match their goldens), `Render3D/ModelValidationTests.cs` (each rule broken once, 39 cases at their limits; the problems' naming from packs and loose folders; the importer's check; `Problem`), `Animation/StateMachineRecordTests.cs` (the M7 machines through both forms, one written by hand, machines packed beside a model, a figure and its machine from a pack playing as the built ones, frame by frame; a machine that doesn't validate); layouts and fixtures of the 16 new types in `Tests/Statventure.Tests/Data/Records/`. No pack committed (Q1). `StateMachineTests.Humanoid` made internal for the new tests. The full suite passes on the GPU and on lavapipe; mutations: 96, all fail a test. Checked by hand: the packer's commands on `.glb` files and a machine's JSON form. Not checked: Windows.
  - **M9 step 6, the music and effects in `audio.pak`, `MusicData.g.cs` removed (2026-11-03, 1658 tests):** five questions asked on the way, all as recommended (S6-1–S6-5 in `Docs/Assets.md`; "Decisions for M9"). Records declared (`audio.theme`, `audio.section`, `audio.layer` … `audio.room`, `audio.theme-order`, `audio.effect` and its parts; layouts and fixtures in `Tests/Statventure.Tests/Data/Records/`). `Audio/Music/MusicLibrary.cs`: `MusicNames` (the folders and the reversible name rule) and `MusicLibrary` (`Load(data)` with the order, id, room and patch checks, `Empty`); `AudioSystem(MusicLibrary)`, `Soundtrack`, the composer, `GraphBuilder`, the prepared rooms (keyed by name, values and rate), `PlayTheme` and `AudioBenchmark` instance-based on it; effect patches of the data registered by name; `Core/Application.cs`: `Audio = new AudioSystem(MusicLibrary.Load(Data))`. `make-music-data.sh` is the importer: `music.cjs` writes the records' JSON forms (as the serializer writes them) into `~/.cache/stat-fick-build/music-data/`, the packer packs them into the committed `engine/Assets/Packs/audio.pak` (118 entries, 57 KB). Checked once before deleting `MusicData.g.cs`: every pack-loaded record equal to it bit for bit. Every music test passes unchanged on the pack (61 exact call logs, scores, fixtures); 58 new tests (`MusicLibraryTests`, `ApplicationMusicTests`). The full suite passes on the GPU and on lavapipe; `test-themes.sh`: all 55 themes pass on the pack-loaded data (21 minutes); mutations: 62, 61 fail a test; the one survivor, the rooms not prepared ahead, changes no sample (`Play` prepares a missing room on the caller's thread, so only when the work is done changes: step 7's speed decision, measured by `audio-benchmark.sh --start`).
  - **M9 step 8, terrain into `world.pak` (2026-11-03, 1686 tests):** two questions asked on the way, both as recommended (S8-1, S8-2 in `Docs/Assets.md`; "Decisions for M9"). `Render3D/Terrain.cs`: `TerrainData` is the record `terrain` (width, depth, cell size, the height range, the height image's 16-bit samples, the covers, the slots, the water level), its float heights worked out from the samples when first read by M6's formula, so the test terrain's heights are bit for bit what M6's loader gave (their SHA-256 taken before the change is pinned by a test) and the Blender comparisons hold; one description parser for `TerrainData.Load(path)` and the importer (the images decoded from memory by the same Stb decoder, problems named: a missing or mistyped key, a size that isn't whole, an image of another size or none); `TerrainData.Load(files, path)` and `Validate()` (a sample and a cover for each of the grid's points, as the loader checks its images; a `DataFileException` naming the pack and entry or the loose file), `Terrain.Load(device, files, path)`. `Render3D/TerrainImporter.cs`: `[Importer("world", ".terrain.json")]`, the record at the description's path without the ending, its images taken (not packed). Tests: 18 in `Tests/Statventure.Tests/Render3D/TerrainPackTests.cs` and `TerrainPackRenderTests.cs` (the description-loaded terrain against M6's hashes, the pack-loaded and JSON-form-loaded terrain equal to it, the importer's rules with 23 unusable descriptions, broken records refused at load, the three terrain scenes from the pack against Blender's renders and pixel for pixel against the description-loaded terrain's), the `terrain` layout and fixture. No pack committed (Q1). `Docs/Assets.md`'s "16-bit height PNG" corrected: Stb's `Load16` takes 8-bit (v · 257) and colour PNGs too. The full suite passes on the GPU and on lavapipe (1686 tests); mutations: 52, all fail a test. Not checked: Windows.
  - **M9 step 9, the game's data at run time (2026-11-03, 1716 tests):** four questions asked on the way, all as recommended (S9-A–S9-D in `Docs/Assets.md`; "Decisions for M9"). `Tools/Scripts/build.sh` and `build.ps1`: after the solution, the sandbox (the game's stand-in until the port) published into `$STATVENTURE_GAME` (`dotnet publish --no-build`, framework-dependent) and `packs/` beside it made exactly `Assets/Packs/*.pak` (stale packs removed, unchanged ones left, changed ones copied beside and renamed over, so a running game keeps its open pack). `Core/Application.cs`: `ApplicationOptions.GameFolder`; `Application.Storage` (the player's `GameStorage`, made first in `Run()`, disposed (flushed) in `Dispose()` after the window: after the game's `Unload()` and after a failed start or loop); `DataMounts` with the player's `mods/` between `classes/` and the development folder (mounted even when missing, so Reload sees mods added later); `Application.ReloadData()` (the data remounted, the music reloaded by the application's own first listener of `Data.Reloaded`, then the game's listeners; a failed mount or music logged, giving false). `Audio/AudioSystem.cs` `Reload` (rooms prepared on a worker, the music switched, new and changed effect patches registered), `Audio/Music/Soundtrack.cs` `Use` (a new builder for the library; the theme the game last asked for restarted through the switch when its music changed), `Audio/Music/MusicLibrary.cs` `SameMusic` (binary forms). 30 new tests: `Packs/ApplicationModsTests.cs`, `Core/ApplicationStorageTests.cs`, `Core/ApplicationReloadTests.cs`, `Core/AudioReloadTests.cs` (with `Core/TestApplication.cs`); `Audio/ApplicationMusicTests` points its application at a game folder of its own. Checked by hand: the build script's copy rules; the published sandbox run from the laid-out folder with a mod in a per-user folder of its own and a development folder (mounts in order, the mod's music loaded), with a damaged mod (stops before the window, naming it) and with a mod's theme of the wrong id (stops when the sound starts, naming mod and entry). Known limit (noted in `Docs/Assets.md`): Reload re-reads the mounts found at the start. The full suite passes on the GPU and on lavapipe (1716 tests); mutations: 54, 49 fail a test (one malformed mutation replaced); the 5 survivors change no sample, only when and on which thread work is done (as step 6's survivor): the restart's room not prepared on the game's thread ahead of it, `Play` preparing rooms through the old library's preparer, the new builder's composer kit made on the audio thread at its first performance (the same fixed-seed noise), the new builder without the prepared rooms (the composer makes the room's response and kernels itself, sample for sample the same, as the exact restart test shows), and the new library's rooms not prepared on a worker (the process-wide cache is filled on demand instead); the build script's 7 rules broken by hand each fail its check script. Not checked: Windows (`build.ps1` not run).
  - **M9 step 7, stylesheets, fonts and images into `ui.pak` (2026-11-03, 1907 tests):** six questions asked on the way, all as recommended (S7-1–S7-6 in `Docs/Assets.md`; "Decisions for M9"). `UI/Css/StylesheetRecords.cs`: the compiled stylesheet's records (`ui.stylesheet`, `ui.style-rule`, `ui.declaration`, `ui.keyframes`, `ui.keyframe`, `ui.font-face`, `ui.token`: the rule structure, everything inside as CSS tokens, a token's kind folding in its integer and id flags). `UI/Style/Stylesheet.cs`: `Compile(text, fileExists)` (parsed and prepared as `Parse`, then checked: selectors that don't parse except other browsers', unhandled at-rules, declarations and keyframe selectors that don't parse, unknown properties, bad values, @font-face rules the engine can't honour, urls that aren't `data:` or data paths of files there), `ToRecord`, `FromRecord` and `Load(files, path)` (selectors and media queries parsed from their tokens, everything checked again, problems named through `VirtualFileSystem.Problem`); `UI/Css/CssParser.cs`: `CssParseDiagnostics` (what parsing leaves out), the rules' selector and media tokens kept. `UI/Css/FontFaceDescriptors.cs`: a @font-face as the engine honours it. `UI/StylesheetImporter.cs`: `[Importer("ui", ".css")]`. `Text/FontLibrary.cs`: faces from @font-face rules (`AcquireSheetFace`, `ReleaseSheetFace`, `SheetFaces`: shared by data and descriptors, matched before the library's own faces of the family, the later first). `UI/Dom/UiDocument.cs`: `Files`, the author sheets' @font-face fonts read from it and given back, a font that can't be had an error naming the sheet. `UI/UiHost.cs`: `UiResources` (images and SVG text from the document's data after the callbacks, what can't be shown logged once). `Tools/Scripts/make-ui-pack.sh` and the committed `engine/Assets/Packs/ui.pak` (the five faces and two licence texts, 999 KB). Tests (`Tests/Statventure.Tests/Ui/`): `CompiledGameStylesTests` (the old stylesheet compiled by the importer gives the parsed one's computed styles on the 22 captured screens; the same rules part for part), `StylesheetCompileTests` (every token kind and both record forms, the importer, every refusal of compiling and of loading), `FontFaceRuleTests` (the descriptors, the committed pack's faces equal `TestFonts`' with the same matching and layout, sharing, hiding, errors, `Files`), `UiResourcesTests` and `UiHostResourceTests` (a real window), the committed pack's contents and repacking; layouts and the fixture in `Tests/Statventure.Tests/Data/Records/`. `GameLayoutTests.Build` takes the compiled sheet, so every test of the game's screens runs on it. The full suite passes on the GPU and on lavapipe (1907 tests); mutations: 175 (`~/.cache/stat-fick-build/claude-work/m9/step7-mutations.json`, made by `make-step7-mutations.py` beside it): 162 fail a test; one was malformed (renaming a token kind's member breaks the code naming it; the layout guard is covered by two kinds' numbers swapped); 12 survived, all accounted for. Seven were gaps, closed and then killed (`step7-rerun.json`): keyframes under @media and an !important keyframe declaration were missing from the sample sheet (three mutations; added, its fixture recorded again), a malformed declaration inside an otherwise valid @font-face, family names joined by a comma without a space, a face of another weight with the same range end, and setting `Files` failing at a second sheet after the first's faces were taken. Three were redundant code, removed: the `::` branch of the other-browsers check (the loop meets a pseudo-element's second colon, whose next token is the name), the problems' de-duplication (nothing makes one twice; each is now listed as found) and the `IsShorthand` test of a pending shorthand (a name that isn't one has no longhands). Two can't differ in results, only in work: acquiring a sheet face looks for an existing one before making one (without it the face is made and retired as a duplicate, kept until the library goes: memory and time only), and setting `Files` to the file system it already has returns at once (otherwise its faces are taken again, the old ones given back and the layout redone). Not checked: Windows.
  - **M9 done (2026-11-03, 1907 tests):** all nine steps merged on `main` (with the FreeType thread-safety fix on the way); the full suite passes on the GPU and on lavapipe. Mutations over the nine steps: 875, 852 fail a test; 22 survivors, all accounted for (gaps closed and killed, redundant code removed, or no difference in results, only in work or on Windows), and 1 malformed (step 7). Ticked under Milestones; M10 waits for the user's go.
  - **M10 started (2026-11-04):** the user's go; the eleven questions asked and answered, all with the recommended options except the scope (M10-2: Ji'ruan's boss intro remade now as a proof, M10-11) ("Decisions for M10"); design doc `Docs/Scene.md`: what exists checked against the code (the flat `AnimatedView` with one matrix per actor; glTF cameras and lights not read, though BRUTAL's schema has them; one sun and no model opacity in the renderer; particle effects not records; frame clients advanced by the whole hidden time after a minimize; the audio API playing only "now", with no readable clock), the old game's four kinds of cutscene and Ji'ruan's CSS timeline element by element, the method, a proposed design (the node tree and scene, F-curves, the sequence record with its track kinds, the builder, the player, audio and UI cues, the Blender export of a cutscene stage, the proof), seven proposed steps with the files each touches and which can run side by side, and 33 open questions with recommendations. Blender 5.2's `fcurve.cc` is in `reference-src/blender-anim/`; `curve.cc` (auto handles) and `easing.cc` are still to fetch. No code yet.
  - **M10 step details (2026-11-04):** the 33 questions asked and answered the same day, all as recommended except Q31 (the proof's stage shown to the user as Blender renders for approval before its tests) ("Decisions for M10", "Step details"; `Docs/Scene.md` updated: "Open questions" became "Step details", the design states the answers, the step list follows them). M10-8's wording corrected: M8 has no public scheduling, step 6 adds it. No code yet.
  - **M10 step 1, the node tree and the scene (2026-11-04, 1930 tests, on its worker branch):** Q1–Q3 answered as recommended (the scene replaces `AnimatedView`, `Actor.Transform` goes; each top-level object of an instanced model is its own model; terrain on a node). `Engine/Statventure/Scene/`: `SceneNode` (local translation, rotation and scale; world = local × parent's world, worked out again only after a change above; paths), attachments `Actor` (moved from `Animation/AnimatedView.cs`, which is gone), `PlacedModel`, `ModelInstance` (a model's hierarchy as scene nodes, per-object outline, glow mask, hatch anchor and picking; its clips and NLA stacks applied to its nodes by name), `PlacedTerrain`, `SceneCamera`, `SceneSun` (glTF's conventions); `SceneView` (the frame client: figures at the scene's rate, new draw items only on change, the view's camera and sun from nodes). Tests: `Tests/Scene/` (`SceneNodeTests`, `SceneReferenceTests`, `SceneViewTests` with M7's view tests moved in, `SceneRenderTests`); Blender: the hierarchy test model (`make_models.py`: parent inverses, a bone parent, non-uniform scale above a turned child, a mirrored branch, an animated parent) evaluated by `evaluate_animations.py` (node scenes, `Reference/node-scenes.json`, `Golden/nodes-hierarchy.json`): within 0.0007 mm on frames, at most 0.68 of M7's allowance between; the render scene `scene-objects` (instanced, per-object ink; `render_scenes.py`'s objects mode) and `gear-swing` and `terrain-map` drawn through the scene match their goldens. Also hiding (Q23: a hidden node hides its subtree). The full suite passes on the GPU and on lavapipe (1930). Mutations: 65 (`~/.cache/stat-fick-build/claude-work/m10/step1-mutations.json`, made by `make-step1-mutations.py` beside it): 62 fail a test (two of them after gaps were closed: a node re-added after its world was read with no parent, and something new attached to a node already shown); one, a node allowed under itself, hangs the test (walking up to the root never ends; `mutate.py` reads the timeout's missing result line as a survivor); two survive and can't differ in results, only in work: marking a subtree stale without stopping at nodes already stale, and marking an already stale node again. Details in `Docs/Scene.md`, "How it works", step 1.
  - **M10 step 2, F-curves and easing (2026-11-04, 1975 tests, on its worker branch):** three details asked on the way, all as recommended (S2-1–S2-3 in `Docs/Scene.md`; "Decisions for M10", "Step details"). `Engine/Statventure/Scene/FCurve.cs` (the records `scene.curve` and `scene.key`, version 1, which are the curve: immutable, `Evaluate(seconds)`, `Handles`, key helpers, `Load`; the rules a curve keeps, refused when made, copied or read), `FCurveHandles.cs` (Blender's update: crossed and stray handles fixed, the 0.001-frame clearance, `calchandleNurb_intern` for every handle type, held ends, continuous acceleration's tridiagonal solve with its limits), `FCurveEvaluation.cs` (extrapolation by the end keys' interpolation, the key search with its 0.0001-frame threshold, constant, linear, Bezier with `correct_bezpart`), `FCurveEasing.cs` (`easing.cc`); in double and in frames inside, seconds outside. One departure from Blender's code, not its results: a Bezier segment's parameter by Newton's method in a bracket, as `solve_cubic` from double coefficients loses the root where the time runs linearly. Checked against Blender 5.2 (`Tools/BlenderReference/evaluate_curves.py`, one line in `make-blender-references.sh`): 134 curves, 595 keys, 21,068 times, values within an allowance of 16 float32 roundings of the sizes involved (at most 0.66 of it), every key's handles (at most 0.28). Layouts and fixtures for both types. Blender facts: its new F-curves smooth with continuous acceleration; the end keys' interpolation decides the extrapolation; thresholds are frames and aligned handles depend on the time unit; the Python API's `keyframe_points.add` zeroes back, amplitude and period. The full suite passes on the GPU and on lavapipe (1975, step 1's 1930 and 45 new). Mutations: 157, 145 killed; 12 survive, none able to differ beyond float32 rounding: equivalent, the clearance's one-ulp step (one double ulp of a clamped handle's time), the both-free early return (nothing below it changes a free side), the second 5× limit (it can only act when the first didn't), an interior auto-clamped peak's lock and runs ending at locked keys (its clamps hold its offset at 0 either way; only a zero's sign changes), a two-key run's early return (solving gives the chord the handle rule gave), the output's guard for computed sides (without cycles every caller passes one), elastic's amplitude-0 branch (f·0 is 0 either way) and its end test (a segment is never evaluated at its own end: that frame is the next key's); below float32's resolution, the flat-segment shortcut (values within FLT_EPSILON); and two of the solver's heuristics no curve among 40,000 random auto-clamped ones tells apart: locking the overshooting handles that go the right way first (only a zero's sign changes) and releasing a handle at most twice (none is released twice) (`Docs/Scene.md`, Status).
  - **M10 step 3, cameras and lights from glTF (2026-11-04, 2027 tests, on its worker branch):** Q9–Q13 as answered; S3-1–S3-5 asked on the way, all as recommended ("Decisions for M10", "Step details"). `Render3D/ModelData.cs`: `model` and `model.node` version 2 (cameras and lights; a node's camera and light) with frozen version-1 copies and upgrades, `model.camera` and `model.light` (layouts and fixtures; M9's version-1 model fixture kept, its upgrade tested). `Render3D/GltfImport.cs`: `KHR_lights_punctual` taken as a required extension (Blender lists it so); perspective cameras by yfov, orthographic by twice ymag; one white directional light with its angle from its extras; refused, naming the file and the camera or light: point and spot lights, a coloured sun, a sun without its angle, more than one sun, an infinite perspective, values that make no projection or sun, indices that don't exist (through the models importer a `DataFileException`); `ModelData.Validate` checks the same. `Scene/ModelInstance.cs`: instancing hangs `SceneCamera`s and the `SceneSun` on their nodes (`Cameras`, `Sun`). Blender 5.2's exporter read and probed: no timeline-marker support (step 4's Q22 goes through a custom property of the scene, which the scene mode's one clip takes as its extras), "Split Animation by Object" must be off for one clip, cameras and lights turned Rx(−90°) after their world, the raw lighting mode labelled deprecated, hemi and area lights not exported, orthographic magnifications computed as for sensor fit Auto. `make_models.py`: the stage export (scene mode, raw units, the sun's angle copied, orthographic magnifications put right after export) and the stage `dolly`; `evaluate_animations.py` (stage scenes, `Golden/stage-dolly.json`): every node within 0.00053 mm of Blender on frames, at most 0.67 of M7's allowance between, the cameras' settings and projections at two aspects and the sun's direction, strength and angle within 1.2·10⁻⁷; the render scene `scene-dolly` through the imported camera and sun matches Blender's render (`render_scenes.py`'s objects mode drops the file's cameras and lights). Tests: `Scene/SceneStageTests.cs`, `Render3D/ModelCameraLightTests.cs`, `GltfImportTests`; `ModelPackTests`' test-model count 14; one `Scenes3D` entry. The full suite passes on the GPU and on lavapipe (2027). Mutations: 68 (`~/.cache/stat-fick-build/claude-work/m10/step3-mutations.json`, made by `make-step3-mutations.py` beside it), all killed; one gap was closed while writing them (the test sun's strength and angle had been `SceneSun`'s defaults, so instancing's copy went untested). Details in `Docs/Scene.md`, "How it works", step 3.
  - **M10 step 4, the sequence record, builder and player core (2026-11-04, 2190 tests, on its worker branch, rebased on step 3):** nine details asked on the way, all as recommended (S4-1–S4-9 in `Docs/Scene.md`; "Decisions for M10", "Step details"). `Engine/Statventure/Scene/Sequence.cs` (the `scene.*` records, version 1: the sequence, roles, spans, strips, the union of the eleven track kinds and their cues; `Validate()` alone and with the stages; `Load(files, path)` with the stages from the same data, errors through `VirtualFileSystem.Problem`; marker times), `SequenceBuilder.cs`, `SequenceBindings.cs`, `SequencePlayer.cs` (the clock on the frame clock at its own rate, pause, the hidden time dropped, seek, skip, finish, the end state, the reduced variant's cut list, cue delivery as game code), `SequencePlayback.cs` and a `SequencePlayback.<Kind>.cs` per kind (clip, transform, visibility, animation, palette and event played; camera, light, particles, audio and UI placeholders for steps 5 and 6); `SceneView` gains `Play`, `Playing` and `Animate` and drives its players in its frame step (players, then the other figures, then the animated models, one refresh; in the events step the figures' events, then the cues). The marker convention for step 7's export: the Blender scene's custom property `events` = `[{name, time}]`, seconds from its first frame (Blender 5.2's scene mode writes the scene's custom properties as the animation's extras; `GltfImport` already reads `events`). Euler XYZ checked against Blender 5.2's mathutils. Tests: `Tests/Scene/Sequence*Tests.cs`, `TestSequence.Core.cs`, `SequenceBench.cs`; layouts and the fixture for the 25 new types. Three behaviours settled while writing it, accepted by the M10 manager (a clip's channel back to rest unless an earlier track set it in that frame; state cues within 10⁻⁶ s one moment, the later in record order in effect; game code in the end's frame before its events step finds the end pending). Also fixed: `Animator` calls each event and state handler apart, so a throwing one no longer leaves the others and the `Next`, `Entered` and `Left` tasks without the event (a test that fails without the fix). The full suite passes on the GPU and on lavapipe (2190: step 3's 2027 and 163 new). Mutations: 259 (`~/.cache/stat-fick-build/claude-work/m10/step4-mutations.json`, made by `make-step4-mutations.py` beside it; the four for the `Animator` fix among them), all killed: 257 in the run, two after closing the gaps they showed: a stage path with two slashes outside `models/stages/` (only the depth check had been tried; a case added) and the scene's player step removed, which made the tests' frame loops spin until `mutate.py`'s timeout (read as a survivor; the loops are bounded now, `SequenceBench.FrameUntil`, so a player that stops fails the test). Four candidates were left out of the list: two lines of code removed while writing it (a second check of the stages given, which `Validate(stages)` makes with the same words, and a hidden-at-play branch no frame could reach), and two that can't change a result (a frame's early return when nothing changed, and forcing the first frame, which state cues get anyway as they start with no cue in effect).
  - **M10 step 5, camera, light and particle tracks (2026-11-04, 2267 tests, on its worker branch):** six details asked on the way (S5-Q1 not the recommendation: the free emitters and the water both on the scene's rate; S5-1–S5-5 as recommended; "Decisions for M10", "Step details"). `Render3D/Particles.cs`: `ParticleEffect`, `ParticleRange`, `ParticleShape` and `ParticleSpawn` as the records `particle.effect`, `particle.range` and the unions `particle.shape`, `particle.spawn` (version 1, float32, M6's defaults; layouts and five fixtures), `ParticleEffect.Problem` and `Load` (`models/effects/<name>`, Q25), emitters on a frame (`ParticleEmitter.Frame`: the spawn in the emitter's space at each birth, Blender's `psys_get_birth_coords`), `Count`, `End`. `Scene/SceneEmitter.cs`: emitters on nodes (the node's world recorded per frame, births between frames interpolated, jumps from the world after; its own clock; colours from its palette or what its node belongs to). The camera, light and particle playback (`SequencePlayback.Camera.cs`, `.Light.cs`, `.Particles.cs`): cuts and sun cues by the cue in effect, the curves on the camera or sun cut to, the particle track a state (each emitter at τ less its cue's time; seeks, skips and frames across a cut jumps; released to the scene's clock at the end). Bounded changes approved by the M10 manager: `SceneView` (emitters advanced at `Rate`, recorded and drawn, finished ones taken off; the water's clock at `Rate` while it holds water), `SequenceBindings.Effect`, `SequencePlayer.Start` (the effects' checks), `PlaybackContext.Effect`; the test bench's pivot carries a camera and a sun. Blender 5.2's `particle_system.cc` read (fetched into `reference-src/blender-anim/`): `reset_particle` evaluates the emitter's animation at each particle's birth and `psys_get_birth_coords` places it through the emitter's world. Tests: `ParticleTests` (records, rules, loading, frames), `SequenceCameraTests` (cuts against Blender's evaluation of the dolly stage through the player, the curve, refusals), `SequenceLightTests`, `SequenceParticleTests` (scene emitters, the track, the particle reference scene replayed through a sequence against `Golden/r3d-particles`, the water's clock), `TestSequence.Camera.cs`. The design text listed particle starts among the moments; corrected (a particle track is a state). The full suite passes on the GPU and on lavapipe (2267: step 4's 2190 and 77 new). Mutations: 151 (`~/.cache/stat-fick-build/claude-work/m10/step5-mutations.json`, made by `make-step5-mutations.py` beside it), all killed: 149 in the run, two after fixing them: one a gap (a drag of +∞ was never tried: the mutation dropping the drag's finiteness check still refuses NaN, as NaN ≥ 0 is false; a case added) and one malformed (removing a check left a `foreach` with a declaration as its body; rewritten as `if (false && …)`); seven candidates left out that can't change a result (`Docs/Scene.md`, Status).
  - **M10 step 6, audio and UI tracks (2026-11-04, 2312 tests, on its worker branch, rebased on step 5):** six details asked on the way, all as recommended (S6-A–S6-F in `Docs/Scene.md`; "Decisions for M10", "Step details"). `Audio/AudioSystem.cs` (`Time`, the audio clock; `ScheduledSound`; `AudioSchedule`, each player's calls at a time applied in the quantum they fall in, at their time), `Audio/Effects/SoundEffects.cs` (`PlayAt`, the voice made in its quantum), `Audio/Music/Soundtrack.cs` (`PlayAt`, `StopAt`, music.js's fades from their time), `Scene/SequencePlayback.Audio.cs` (cues sent in the first frame anchored to the quantum the call is applied in, cancelled by a pause, the hidden document, a seek or a rate change and sent again in the next frame the clock moves in; at a skip the pending cancelled and the end's music cue applied if it hadn't happened; the reduced variant's cut parts as at a skip; the decisions on the audio thread), `Scene/SequencePlayback.Ui.cs` (text, classes and attributes per element and thing set, restores with the text's nodes, ids found at `Play`, nested hosts refused; `UiClock`), `UI/Style/AnimationEngine.cs` (`AnimationTimeline`: the CSS animations inside a sequence's hosts on its clock, held from the last frame of a pause and exactly through the hidden time), `Scene/SequenceBindings.cs` (`Audio`), `Scene/SequencePlayback.cs` (`PlaybackContext.Bindings`), `Scene/SequencePlayer.cs` (the clock set before the playbacks apply, S6-E). Tests: `Audio/ScheduledSoundTests.cs`, `Scene/SequenceAudioTests.cs`, `Scene/SequenceUiTests.cs`, `Ui/AnimationTimelineTests.cs`, `Scene/TestSequence.Sound.cs`; step 4's bench and rate test (S6-F). Found: music.js's switch at a quantum's start while the old theme is still fading in cuts it (Blink's `cancelAndHoldAtTime` at the current time, as ported in M8; not checked against Chromium, not changed). The full suite passes on the GPU and on lavapipe (2312: step 5's 2267 and 45 new; `OutputTests.TheDefaultDevicePacesTheGraph`, the real device's pacing test, failed once in one GPU run and passed alone and in the next full run). Mutations: 101 (`~/.cache/stat-fick-build/claude-work/m10/step6-mutations.json`, made by `make-step6-mutations.py` beside it): 99 killed, 93 in the run and 6 after closing the gaps they showed (five survivors and one that didn't build: the mutation itself, rewritten): only the last music cue of a cut part (two at one cut only differ when the later names the theme playing; a test added), the hold released at the end at the last frame (a skip from a timer before a frame's steps; the end test skips so now), a play-state pause on a timeline whose time is behind the document's (the test holds and releases first), the last frame's time (a pause from a timer resumed between frames), an animation's pause time moved at a detach (the test detaches one paused by its play-state). Two survive and can't differ: sending at rate 0 (no frame moves the clock then; a forced one would schedule cues at infinite times, cancelled at the next rate change before any could be due) and the end's frame sending in its `Apply` (the guard keeps the audio thread from starting cues a skip cancels right after; offline both calls are taken in the same quantum before any is applied, and the end as played sends the same call in the same frame). Six candidates left out of the list: only work or memory (a held animation counted settled, the detach's move back, the restore's guard for an unchanged text, the rooms prepared on the game's thread) or unreachable (the clock's guards against a repeated pause or visibility change, the nesting check's own-player exception). Details in `Docs/Scene.md`, "How it works", step 6; `Docs/Audio.md`, "The clock and scheduled calls"; `Docs/Scripting.md`, "Sequences' CSS animations".
  - **Test runs kept out of the player's folders (2026-11-05, 2319 tests, +2, a worker worktree):** the PC's real game folder
    `~/.local/share/stat-fick/saves/` held `slot.dat` (74 bytes) and `slot.dat.bak` (76), a `test.part` record named
    "load" and its backup, both folders made on 2026-11-03 at 22:15:35 (mode 0700, as the engine makes them), between
    the end of M9 step 9's lavapipe run (22:14:37) and the end of its mutation run (22:20:00). The writer: the step's
    mutation "storage folder: the option ignored" (`Application.StorageFolder` without `options.GameFolder`), the 7th of
    54, under which `ApplicationStorageTests.WhatTheGameSavedIsWrittenBeforeRunEnds` (cases update, unload, load) saved
    its slot into `GameFolder.ForThisMachine()`; the mutation was reported killed, as it should be, and nothing looked
    at the folder. Proof: the mutation applied by hand with `XDG_DATA_HOME` and `HOME` pointed at a scratch folder gave
    the same result line (5 failed of 5) and left there a `slot.dat` identical byte for byte to the one found (its
    backup "unload"). No test or tool reaches the real folders unmutated: the 215 storage, core and application tests
    left the scratch data folder empty; the other callers of `ForThisMachine()` only compare paths; no tool makes an
    `Application` or `GameStorage`; the sandbox saves nothing. The user's decision ("Decision on test runs and the
    player's folders"): `Tests/Statventure.Tests/Infrastructure/PerUserFolders.cs` (the module initializer: .NET's
    `XDG_DATA_HOME`, `XDG_CONFIG_HOME`, `HOME`, on Windows also `APPDATA`, `LOCALAPPDATA`, `USERPROFILE`, inside a
    per-run `statventure-tests-*` folder in the temporary folder, removed at exit; `STATVENTURE_CACHE`, when unset,
    named as `ThemeRenderTests` found it before, so the build cache isn't looked for in the scratch home;
    `GiveOriginals` for child processes), `SystemFonts.Run` giving fontconfig the real folders,
    `Infrastructure/PerUserFoldersTests.cs` (2: this machine's game folder, the application's default storage folder and
    the Documents folder inside the scratch folder, the variables too; fontconfig's child sees the C library's
    environment while any other child sees the scratch folders), `Tools/Scripts/mutate.py` (watches the real game folder
    whole and the Documents folder's top level, missing counting as a state; a change prints `!!! WROTE TO THE PLAYER'S
    REAL FOLDERS` and goes into the results file and a count at the end). Checked: step 9's mutation run through the new
    `mutate.py` with the redirect writes its saves into the run's scratch folder and is still killed (5 of 5), and with
    the redirect taken out by hand it writes into the watched folder (a stand-in `XDG_DATA_HOME`) and `mutate.py`
    flags it (`made +saves +saves/slot.dat +saves/slot.dat.bak`). Mutations: 11 (`~/.cache/stat-fick-build/claude-work/
    stray-saves/perfolders-mutations.json`, made by `make-mutations.py` beside it), 10 killed; the survivor, the build
    cache not kept, can't differ under `mutate.py` (it sources `env.sh`, which sets `STATVENTURE_CACHE`) and was killed
    by hand without the variable; the removal at exit, which no test sees, was checked by hand (without it the run left
    its folder in `/tmp`); the Windows variables can't differ on Linux. Also fixed: `Core/LogTests` reads the log but ran
    in parallel, and on lavapipe its sink caught a settings test's Warning in 2 of 5 filtered runs; it is in the "Storage
    log" collection now (6 of 6 then). Filtered runs (Storage, Core, Application*, Infrastructure, `UiHostResourceTests`:
    218) pass on the GPU and on lavapipe. The full suite (rebased on the audio output fixes, bfa17e8): 2319 on the GPU
    (72 s) and on lavapipe (82 s), all passing; after each run the real game folder was still missing and no scratch
    folder was left in `/tmp`. Not checked: Windows ("Windows check", item 7).
    Details: Docs/Notes.md, 2026-11-05.
  - **M10 step 7, Ji'ruan's intro (2026-11-05, on its worker branch):** phase 1 (the stage, approval renders) and phase 1b (the detailed stage and the acting clips in `jiruan-acting.glb`) approved by the user on 2026-11-05 (S7-1–S7-5, "Decisions for M10"); phase 2 built: `Tests/Statventure.Tests/Scene/JiruanIntro.cs` (the sequence over the stage: its clip, camera and sun, the five stand-ins on their marks playing the clip library on the approved schedule, the reveal as a palette cue at the stage's marker, mist and ember particle cues, event cues, the old card's UI track, the still card as the reduced variant; its JSON fixture and effects under `Data/Cutscenes`), `JiruanIntroTests`, `JiruanCardTests` (the card against the live old game in Chromium, `Tools/GameReference/cutscene-card.js`, `make-cutscene-references.sh`), `JiruanStage` and `JiruanRenderTests` (render scenes and Blender's renders; `Scenes3D` gains a clip time and per-model palettes, `render_scenes.py` both), the sandbox's `--cutscene jiruan` (`play-cutscene.sh`; `--dump`), engine approval media. Found and reported, not changed: the canvas's isotropic box antialiasing spreads a `scaleX`-ed bar (three card times held; S7-7, fixed by its own worker); the engine's glow and the Blender harness part ways on overlapping glowing models, and Freestyle on fine scenery. Then, with the user's answers: the harness follows the engine's halo rule (S7-8; `render_scenes.py`, `hold_by_owner`; M6's goldens unchanged), the ink study, the audio track with the user's three sounds (S7-6, S7-9–S7-11; `Data/Cutscenes/audio/effects`, played by the sandbox from `audio.pak`, Release, `--volume`), and the detailed stages' limits (S7-12; `ReferenceLimits.DetailedStage`), under which the six Blender comparisons run and pass. The limits approved as set (S7-13). Rebased on main (aac5523, the audio output fixes and the test-folder redirect): the full suite passes, 2360 tests and the card's three times held, on the GPU (1 min 32 s) and on lavapipe (1 min 30 s); mutations: 53 (`~/.cache/stat-fick-build/claude-work/m10/step7-mutations.json`, made by `make-step7-mutations.py` beside it), 52 killed; the survivor, the reference scenes' hold after a one-shot strip taken out, can't differ at the six sampled times (none falls after a one-shot clip's end before the next strip: the king's gaps are 3.5–3.6 s and 4.8–5.0 s, an imp's fly-out ends as its hover starts); nothing written to the player's real folders. Rebased on main again (e9568b8, the canvas fix, S7-7): the card matches Chromium at 0, 2.5 (1,226 pixels off, 0.15 %), 3.4 (6), 4.6 (25) and 7 s; at 1.4 s 2,133 pixels (0.26 %, over the 0.2 %) differ, nearly all the progress bar's glow under `scaleX(0.2)` (Chromium's blur across the bar about σ 2.7 px, 6 × √0.2, the engine's σ 6) and its two ends (Chromium's spread over two pixels): reported, nothing adjusted, 1.4 s held (S7-14: until the canvas blurs a shadow as Chromium does under a non-uniform scale, ported by its own worker, who un-holds it; M10 ticked once it matches). The full suite passes, 2423 tests and 1 held, on the GPU (1 min 13 s) and on lavapipe (1 min 30 s); the card's mutations re-run, 7 of 7 killed (two new), so 55 mutations, 54 killed (`Docs/Scene.md`, step 7, "Phase 2", "The card at 1.4 s", and Status).
  - **M10 done (2026-11-05, 2516 tests):** all seven steps merged on `main`; since the shadow blur port (`515c128`) the proof's title card matches Chromium at all six moments, so nothing of M10 is held; the proof (Ji'ruan's intro) approved by the user on 2026-11-05. The full suite passes on the GPU and on lavapipe: 2516 tests and 6 held, none of them M10's (the paint fixtures `shadow-scale-x`, `shadow-scale-y` and `shadow-rotate` at both scales, waiting for the inset shadow's port). Mutations over the seven steps: 856, 838 killed (10 of them after closing the gaps their first runs showed, 2 after rewriting a malformed mutation: one in step 5, one in step 6); 1 hangs its test (step 1: a node allowed under itself; `mutate.py` reads the timeout as a survivor); 17 survivors, all accounted for, none able to change a result the checks see (step 1 2 and step 6 2: only work or calls nothing can tell apart; step 2 12: within float32 rounding; step 7 1: at no sampled time). The work beside it has its own entries above: "OpenAL outputs in one process", "Test runs kept out of the player's folders", "Canvas: box antialiasing under non-uniform transforms", "Paint offset of transformed boxes", "Canvas: blurred shadows under non-uniform transforms". Ticked under Milestones; M11 waits for the user's go.
  - **M11 started (2026-11-06):** the user's go ("Once that worker finishes you can start with M11", after the full run on `a32c5cb`); the rest of the detail round asked and answered the same day, M11-9–M11-21, all with the recommended options except the name (M11-19: "Statventure Editor", not "Stat Fick Editor"; its place in the shipped folder and its executable's name left to M12), and the user's rule for M11 (questions about the game to the user, the editor the manager's, big decisions told) ("Decisions for M11"); design doc `Docs/Editor.md`: what exists checked against the code (a record's fields, getters and factories exist but are internal, and `FCurve` can't hold a broken value, so the form edits drafts; the checks are four styles of message without field paths, and a theme's score and the instruments it names are checked only when it plays; references are plain strings; `PackWriter` can't add a record from its binary form, so no pack can yet be rewritten keeping its other entries byte for byte, and no mount holds unsaved data; `ImportContext` works only inside `AddFolder`; no file drop (BRUTAL's `OnDrop` unused) and no close the application can refuse; the audio system's library swap is internal; the listbox and colour input don't work, there is no dialog element or HTML drag and drop), the method, a proposed design with 38 editor choices for the manager (P1–P38) and six questions for the user about the game (G1–G6: the mod info entry's place and kind, mods the game can't fully read, how the port's kinds reach the editor, whether declared limits and the checks run today only at play bind the game, where the editor keeps its settings), and fourteen proposed steps (engine: record shapes, drafts and marks; packs for the editor; window and sound hooks; audio kinds' checks and marks; the other kinds' checks and marks; the mod info entry; editor: the shell; opening packs; the form; checks and references; saving and mods; import; the preview; end to end) with the files each touches and which can run side by side (four waves). Also corrected the same day: `Docs/Assets.md`'s "byte-identical copy" of the old stylesheet (the tests' copy is the stylesheet as captured, `f45ca7a`) and `../old-game/CLAUDE.md`'s list of what the engine's tests read; port tasks 4–6's pull requests (#10, #11) worded as merged here and in `Docs/Port-Tasks/README.md`. No code yet.
  - **M11's design decided (2026-11-06, docs only):** the editor's own choices P1–P38 decided by the manager, all as recommended (`Docs/Editor.md`, "Decided by the manager (P1–P38)"; P18 gains its known limit: a mod that refers to another mod's entries can't be saved by the editor in M11); of the game's questions, G4 and G5 answered by the user with the question tool (the game enforces declared limits too, and only limits it already enforces are declared in M11; the checks that today run only when something plays also run when the data loads, steps 5 and 6 measuring the added loading time first and stopping for the manager's word), G1 and G6 decided by the manager (`mod/info` of the engine's kind `mod.info`, following from M11-15; the editor's settings in an `editor/` folder of the player's game folder, redirected in tests like the other per-user folders), G2 and G3 kept for the port ("Open questions for later milestones", "At port time") ("Decisions for M11"). Full runs across workers are serialized by `flock` on `~/.cache/stat-fick-build/claude-work/full-run.lock` (`Docs/Editor.md`, "Method" and "Steps"). The fourteen steps are the plan; none started. No code yet.
  - **M11 step 1, record shapes, drafts and marks (2026-11-06, 2782 tests, on its worker branch `m11-step1`, rebased on `0d8e175`):** no question came up that the design doesn't answer; the step's own choices (the names, drafts immutable, `Missing` in a field that isn't required meaning its default as an absent JSON key does, limits with exclusive ends, a reference naming its kind by type with its folder and rule from the kind's mark and a condition on one string or enum field, name rules as types, checks on any record type run wherever its values are held, the generic checks on built values) are listed in `Docs/Editor.md`, "How it works", step 1. `Engine/Statventure/Records/`: `RecordShape.cs` (`RecordShape`, `FieldShape`, `FieldLimits`, `ReferenceShape`, display names from code names), `ValueShape.cs` (`ValueShape`, `ValueKind`, `EnumMember`), `RecordMarks.cs` (`Kind`, `Help`, `Unit`, `Limits`, `Choices`, `Colour`, `Bulk`, `References`, `Check`), `NameRule.cs` (`NameRule`, `PlainNames`, `PathNames`), `RecordDraft.cs` (`DraftValue` with `Missing` and `Null`, `DraftLeaf`, `DraftList`, `DraftMap`, `RecordDraft`, `DraftBuild`), `RecordPath.cs` (`RecordPath`, `RecordProblem`), `RecordChecks.cs` (`RecordChecks.Check`, `CheckContext`, `IReferenceLookup`); `RecordLayout.cs` and `RecordCodecs.cs` only expose what they hold (fields, subtypes, the compiled factory and getters, the codecs' parts; `MapCodec.Make` public); no form, layout signature or declaration outside the tests changed. Tests: `Tests/Records/RecordShapeTests.cs`, `RecordDraftTests.cs`, `RecordCheckTests.cs`, marks and checks on the `test.*` kinds in `TestRecords.cs`, misdeclared ones and shapes the guarded kinds lack in `MarkVariants.cs`: all 50 fixtures and audio.pak's 118 records built back to the same binary form, a blank draft of each of the 78 engine record types, every build failure at its path (an `FCurve` refusing its keys at the curve). The full suite passes on the GPU and on lavapipe (2782 on `0d8e175`: main's 2676 and 106 new; 2686 earlier on step 2's `5af923e`), run inside a headless Wayland compositor (`cage` on wlroots' headless backend) so no test window showed on the user's screen. Mutations: 277 (`~/.cache/stat-fick-build/claude-work/m11/step1-mutations.json`, made by `make-step1-mutations.py` beside it, run in four chunks), 266 killed; of the 11 survivors 7 were gaps, closed, 3 redundant code, removed, 1 a gap in code then rewritten; the rerun (`step1-rerun.json`, 16) killed all, so the list as it stands (276) is all killed (`Docs/Editor.md`, Status); nothing written to the player's real folders. For steps 5, 6 and 10: `Docs/Editor.md`, "How it works", step 1, "For later steps".
  - **M11 step 2, packs for the editor (2026-11-06, 2580 tests, on its worker branch `m11-step2`):** no question came up that the design doesn't answer; the step's own choices (names, defaults, refusals) are listed in `Docs/Editor.md`, "How it works", step 2. `Engine/Statventure/Packs/`: `PackWriter.AddFrom(pack, entry, path?)` and `AddFrom(pack, include?)` (an open pack's entry added as it is, read and checked first: content, record flag, a record's binary form in its own version, and its stored bytes and compression carried into whatever pack is written, so Save As keeps them too; `PackWriteResult.Reused` counts them), `Remove`, `Contains`, `AddRecordBinary`; `PackFile.IndexHash`/`IndexHashHex` (P23); the custom mount (P38: `IMountEntries`, `Mount.Custom(name, entries)`, `MountKind.Custom`: paths and kinds taken at mount and Reload, bytes at each read, checked as a pack's index with its words, errors naming the mount's name and the entry); one file imported (P28: `PackWriter.ImportFile(file, sourcePath, ImportSources?, types?, importers?)` giving `ImportedEntry`s, `ImportSources.FileOf` for the files an importer reads besides, by default beside the file on disk, and `Exists` for the data paths, by default none; `ImportContext.Exists`, which `UI/StylesheetImporter.cs` now checks its urls through); `PackWriter.Update` and `packer update <folder> <file.pak>` (the folder's entries added or replacing, the rest kept as stored, urls checked against the folder and the pack, a missing pack, a damaged kept entry or a clash refused with the pack untouched; the other commands' output unchanged). Tests: `Tests/Statventure.Tests/Packs/` `PackRewriteTests` (9), `CustomMountTests` (13), `ImportFileTests` (7), `PackUpdateTests` (4). Found against `Docs/Editor.md`'s design: the writer's existing reuse keeps stored bytes only of the file being replaced, not on Save As to a new file (so kept entries carry theirs). Checked by hand: the packer's commands in a scratch folder (`claude-work/m11/step2-packer-smoke.sh`). The full suite passes on the GPU (1 min 13 s) and on lavapipe (1 min 39 s): 2580 tests (`main`'s 2547 and 33 new), none skipped; the player's real game folder stayed missing and the Documents folder's top level unchanged. Mutations: 68 (`~/.cache/stat-fick-build/claude-work/m11/step2-mutations.json`, made by `make-step2-mutations.py` beside it), all killed, nothing written to the player's real folders; two lines were taken out while writing the list, as nothing could tell them apart (`AddRecordBinary`'s own path check before the writer's, and the default lookup's separator replacement: `Path.Combine` takes `/` on Linux and Windows), and one candidate left out as unable to differ (an importer's own source file looked up like the others: the lookup gives the source itself). Not checked: Windows (writing over a pack held open; a case-insensitive file system under the import's default lookup). Details: `Docs/Editor.md`, "How it works", step 2; `Docs/Assets.md`, "Packs for the editor".
  - **M11 step 4, the editor's shell (2026-11-06, 2676 tests, on its worker branch `m11-step4`):** the Statventure Editor's program and shell in `Tools/Editor` (`Editor.csproj`, assembly `Statventure.Editor`, in `Statventure.slnx`, referenced by the test project; P1): the command line (`EditorArguments`: `--repo <engine folder>` the dev setup on the repo's packs, `--game <folder>` or `packs/` beside the program read-only, `--player-folder`; P5; no `ui.pak`, no start), the window (`EditorApplication`: 1280 × 800, at least 800 × 500, no sound until step 13, the view's title and page zoom through `UiHost`), the session's skeleton (`EditorSession`, a partial class later steps add files to: the game's data, the open pack's name, sources of unsaved work, change notices, what it owns), the view (`EditorView`: the top bar with New mod, Open, Save, Save As, Import, Undo, Redo, the three panes with splitters dragged by the pointer under its capture in whole CSS px, the status line; the old game's dark-mode colours with the ember accent, Lato 13 px from `ui.pak` through `@font-face`, rows 24 px; P4), parts found in the editor's assembly with no list (`EditorPart`: a pane or none, an order, an element of its own; P2), commands (`EditorCommands`: handlers in order until one acts, the top bar's buttons enabled while one can run) and the shell's keys (Ctrl+S, Ctrl+Shift+S, Ctrl+O, Ctrl+Z, Ctrl+Y and Ctrl+Shift+Z, Ctrl+F, F2, Delete, Ctrl+= and Ctrl+-; Delete in a text field is the field's, Undo from a text field says so for P13), the zoom (half a zoom level a step as the old game's View menu, 53–299 %), dialogs (`EditorDialogs`: over the shell, the rest `inert`, the focus as Chromium's modal dialog gives it and kept inside, Escape cancels, the focus given back), the title ("Statventure Editor — <pack>", "• " first while there is unsaved work). Chromium fixtures per part (`IEditorFixtures`, found in the test assembly; the run writes `Reference/editor-fixtures.json`; `Tools/Scripts/make-editor-references.sh [names]` captures with PaintReference at 1 and 1.65 into `Golden/editor-<name>@<scale>.png`; the writer puts the document's state into attributes and a surface as an empty box, P36); `Tools/Scripts/editor.sh` runs it. The empty shell and a dialog match Chromium at both scales at the paint fixtures' limits (shell 0.068 % at 1×, 0.048 % at 1.65; dialog 0.061 %, 0.034 %; the limit 0.2 %). The conventions steps 8–13 follow, and the choices the design left to the step, are in `Docs/Editor.md`, "How it works", step 4. Found, reported to the manager, the engine not changed: text that is the first drawing of a paint chunk is drawn with the previous chunk's LCD verdict (`PaintTarget` makes the chunk and sets `Canvas.TextLcd` only when the item ends, after its text is drawn), so the status line's text (in a box with `overflow: hidden`) is grayscale where Chromium's is LCD (within the limits); and Chromium's captures are made in an iframe, whose root isn't composited as the editor's main frame is, so a fixed box over the root is a layer of its own only in the engine (the shell's first, fixed, version failed at 1× on its top bar's text): the editor's stylesheet keeps out of layers of their own (convention 2). Also found: `Application.Run` mounts the player's mods for every application, so a damaged mod stops the editor's start. Both engine points are handled outside this step (the manager, 2026-11-06): the LCD bug by a worker of its own on the painter (repro `claude-work/m11/step4/ScratchLcdRepro.cs.txt`), a start without the player's mods by step 3 (`Core/Application.cs`), which `EditorApplication` takes up in a later step. Tests: 79 in `Tests/Statventure.Tests/Editor/`. The full suite passes on the GPU (1 min 14 s) and on lavapipe (1 min 27 s): 2676 tests (`main`'s 2597 at `2323779` and 79 new; the four screens compare with Chromium as they did on `5af923e`, the background-layer port changing none of their pixels), none skipped; the player's real game folder stayed missing and the Documents folder's top level unchanged. Mutations: 189 (`~/.cache/stat-fick-build/claude-work/m11/step4-mutations.json`, made by `step4/make-mutations.py` beside it), 183 killed (3 of them after closing the gaps the first run showed: a test reading a dialog's value that a broken rule never gave hung the run, the splitter's own width at the limit, a relative player folder; `step4-mutations-rerun.json`), nothing written to the player's real folders; 6 survivors, none able to change what the checks see: the other stylesheets' order and the editor's own parts (none exist before step 8), and four looks under the screens' limits (the focus ring 1 px narrower, about 0.02 % of the pixels; the dialog layer 10 % lighter, 3–4 levels; the dialog title 2 px smaller on its fixed 24 px line, under 0.2 %; the dialog layer fixed, whose text lies on the box's own opaque background and keeps LCD). Remembering the zoom and the window's size (P4, G6): step 8, with the other `editor/` settings (the manager's decision (a), 2026-11-06; `Docs/Editor.md`, "Steps", step 8). Not checked: the program in a real window (no window may be shown on the PC: to check by hand), Windows.
  - **M11 step 7, the mod's info entry (2026-11-06, 2796 tests, on its worker branch `m11-step7`, rebased on `65ee082`):** no question came up that the design doesn't answer; the step's own choices (names, each field's default) are listed in `Docs/Editor.md`, "How it works", step 7. `Engine/Statventure/Packs/ModInfo.cs`: the record `ModInfo`, the engine's kind `mod.info` version 1 (G1, M11-15), `Name`, `Author`, `Version`, `Description` (fields 1–4), each a `string` defaulting to empty text (any may be empty, a key left out of a hand-written JSON form is empty text), no check and no loader; `ModInfo.Path` = `mod/info`. Registered as every kind is, by its `[Record]` attribute (`RecordTypes.Engine` finds the engine's kinds by reflection; there is no list of kinds), so the dump, `extract`, `AddFolder` and the packer read it as any record. Its layout `Data/Records/Layouts/mod.info.txt` and fixtures `Data/Records/Fixtures/mod.info/` (`every-field`, `empty`) under the layout guard. **A mod carrying it changes nothing the game does:** mounting reads a pack's index, not its records; the game reads data by its own paths and lists only the music's folders under `audio/`; the log names a mod by its file; the committed packs hold nothing in `mod/`. Tests: `Tests/Statventure.Tests/Packs/ModInfoTests.cs`, `ModInfoTests` (6: the kind and path, both forms, the exact JSON, keys left out, the dump, extract and pack again, loading from a pack and a loose folder) and `ModInfoModsTests` (7, run alone as they read the log: the game's mounts from `Application.DataMounts` over copies of the committed `audio.pak` and `ui.pak`, `classes/` and two mods give the same logged "Data" lines, paths, kinds, origins, contents and music with the entry in both mods, in one, in neither; an entry the engine can't read, five ways, changes nothing until read and is then an error naming the mod and the entry, G2 as today; nothing in `mod/` in the committed packs). The full suite passes on the GPU (1 min 12 s) and on lavapipe (1 min 32 s), both run inside a headless Wayland compositor (`cage`, `WLR_BACKENDS=headless`, the user's displays unset; `claude-work/m11/step7-headless.sh`, `step7-full-run.sh`) so no window reaches the user's screen: 2796 tests (`main`'s 2782, 13 new, and one more case of step 1's blank-draft test over every engine kind, `mod.info`'s), none skipped; step 1's tests over every engine kind and fixture pass on `mod.info` (no marks, no `[Kind]`: its display name "Mod info" comes from the code name, and it has no folder, being one entry at a fixed path); the manager confirmed the fields' empty-text defaults, the names and "no helper" (2026-11-06); the player's real game folder stayed missing and the Documents folder's top level unchanged. Mutations: 54 run (`~/.cache/stat-fick-build/claude-work/m11/step7-mutations.json` and `step7-mutations-2.json`, made by `make-step7-mutations.py` and `make-step7-mutations-2.py` beside them), 43 killed, none survived, nothing written to the player's real folders: the kind's name, version, attribute and visibility, five paths, each field's number, attribute, name, nullability, required flag and default, and four ways of mounting reading or checking a mod's info; 11 of the first list didn't build (they broke the tests' own code) and the 8 renames and `required` were rewritten to build, all killed; the three type changes (`string[]`, `int`) have no form the record's users still compile against. Not checked: Windows (nothing of the step depends on the system). Details: `Docs/Editor.md`, "How it works", step 7; `Docs/Assets.md`, "The virtual file system".
  - **M11 step 9, the form, undo and the JSON view (2026-11-07, 3089 tests, on its worker branch `m11-step9`, rebased on `6a8cd78`, its full runs on `3e6df0f`):** the session's entries and the form over them (`Docs/Editor.md`, "How it works", step 9, with the API step 8 calls): `Tools/Editor/Session/EditorEntry.cs` (a working entry: path and saved path, source Pack, Game or New, a record, file or unreadable entry, its draft with its own history of drafts, the current build, the last value that built, its problems, changed meaning a different binary form) and `EditorSession.Drafts.cs` (the set shown with the pack's entries over the game's, `Writable`, the selection, commits, undo and redo per entry (M11-7), a hook for step 10's checks, New, Duplicate, Rename, Remove and "Revert to the game's" (P7, the manager's decision of 2026-11-06), each reported); `Tools/Editor/Form/` (`FormPart`: the head with the entry's path, kind and actions, the Form and JSON tabs, Undo and Redo with a field's own typing undone and redone first, P13; `FormView`, `ValueEditors`, `Slot`, `ValueText`: a row per field of every value shape (P11), rebuilt in place, numbers committed on Enter, leaving the field, a spin or an arrow key, a slider's drag one step, text that doesn't read kept, marked and not committed (P12), problems under their rows (P16); `EntryActions`: the dialogs asking first, F2 and Delete, a hook for step 10's referrers; the JSON tab with copy and export through an `IExportFilePicker` step 8's file browser implements (M11-18, P22)). The manager's decisions of 2026-11-06 recorded in `Docs/Editor.md` (the revert; New offering every plain kind until kinds have folder marks; Export disabled until the browser exists; the JSON tab at most 2,000 lines; Delete only from outside the form's rows; list elements from 0; a red of the editor's own for problems). Screens against Chromium (P36, the paint fixtures' limits, 12 levels and 0.2 %): `form-controls` and `form-controls-end` (the form in two halves, the second scrolled) 0.108 % and 0.139 %, 0.115 % and 0.155 % at 1 and 1.65, `form-json` 0 and 0.001 %, captured inside a headless `cage` (one fixture per run at 1.65: a run stalls after its first there; `Docs/Editor.md`, "Method"). Found, reported, the engine not changed: a select with its own padding is 6–7 px wider in the engine than in Chromium (most of the form screens' differences; open in "Small tasks left from earlier milestones", no go yet). Two of step 4's tests that assumed the editor had no parts of its own now look at their own. Tests: 149 in `Tests/Statventure.Tests/Editor/Form/`. The full suite passes on the GPU (1 min 16 s) and on lavapipe (1 min 37 s), inside a headless Wayland compositor: 3089 tests (`main`'s 2940 on `3e6df0f` and 149 new), none skipped; the player's real game folder stayed missing and the Documents folder's top level unchanged. Mutations: 231 run (`~/.cache/stat-fick-build/claude-work/m11/step9-mutations.json`, made by `make-step9-mutations.py` beside it; four chunks, then two reruns, `step9-rerun.json` and `step9-mutations-rerun2.json`): 207 killed at first; of the 22 that survived, 16 were gaps closed by new tests or assertions (a new entry shown, the removed list on a new set, a removal and a rename alone as unsaved work, an untouched entry whose record can't be written, an alpha typed into a Vector3, a new integer key above the largest, a colour text that isn't one in the swatch (two), a member's display name of two words, a union's switch between fields of one name and two kinds, a map entry removing itself, Undo and Revert once the pack takes no changes (two), a rename to the same name, a cancelled dialog's additions: with it, a same-name rename no longer runs them), 3 were redundant code, removed (a game entry's history cleared on a revert, though it was never shown; a field's mark cleared twice; the read-only guards no event reaches), and 3 are looks under the screens' limits (the problems' red, the selected tab's underline, the head's bold path: a few hundred pixels each where the form screens are at 0.11–0.16 % of the 0.2 %); 2 didn't build and were rewritten; the reruns (24) killed all, so the list as it stands (228) is all killed but those 3 looks; nothing written to the player's real folders. Renders for the user: `claude-work/m11/step9/render-*.png`. Not checked: the editor in a real window (to check by hand), Windows.
  - **M11 step 6, the scene, model, particle, terrain, state machine and stylesheet kinds' checks and marks (2026-11-07, 3156 tests, on its worker branch `m11-step6`, rebased on `3ee8d7b`):** each kind's existing rules are its `[Check]` (P20) with the path of what they name and their words unchanged (`Scene/Sequence.cs`, `Scene/FCurve.cs`, `Render3D/Particles.cs`, `Render3D/ModelData.cs`, `Render3D/Terrain.cs`, `Animation/StateMachineDefinition.cs`, `UI/Css/StylesheetRecords.cs`, `UI/Style/Stylesheet.cs`): `Validate()`/`Problem()` give the first problem of `RecordChecks.Check` (the kind's own rules, then the declared limits), so every logged message is as it was; a check goes on past a problem (a sequence's role, stage, track field, strip, cue and span each a part; a model's, a machine's and a terrain's rules skipping what an earlier one found unreadable); an `FCurve`'s rules for edited keys are `FCurve.ProblemsOf` and a compiled stylesheet's are `Stylesheet.FromRecord` read in a reporting mode. Marks: kind names and folders (the folder the data is read from today: `world/cutscenes`, `models/effects`, `models`, `world/terrain`, `ui/styles`; none for state machines and curves; the manager's rule, 2026-11-06), help texts and units on every particle effect and cutscene field, 34 limits each held by the kind's own rule already (G4; a test puts a value just outside each into a valid sample and sees the kind's own words first), bulk (a model's meshes, skins, roots, channels and hierarchy, a terrain's samples and covers, a sheet's rules), colours (a material's base colour and emission, a palette cue's fill), references (a sequence's stages, a particle cue's effect, and, once rebased on step 5, an audio cue's name: an effect patch or a theme by its kind, by step 5's music rule); the marks recorded per kind in `Tests/.../Data/Records/Marks/` and guarded as layouts are. The sequence against the data (G5): its stages read from it, the names in them, its particle effects, effect patches and themes (by the music's names) as `Play` checks them. **Measured, then decided by the user (2026-11-07, the question tool):** the proof's `Sequence.Load` (its stage's pack, `Data/Cutscenes`, `audio.pak`; Release; the branch's base, the limits only, the limits and the data check):

    | | base `42fdd90` | limits | limits and data check |
    | --- | --- | --- | --- |
    | cold, fresh process (30 runs, median) | 137.1 ms | 159.0 ms (+21.9) | 191.6 ms (+54.5) |
    | cold after the music library and effects | 110.3 ms | 122.0 ms (+11.7) | 122.7 ms (+12.4) |
    | warm (500 loads, median) | 12.06 ms | 12.15 ms (+0.08) | 12.24 ms (+0.17) |

    The user wired both into loading and gave the loaders that built the proof's data without `audio.pak` the sound pack (the sandbox's cutscene mode, `JiruanIntroTests`; the test sequence's load test gets its effect, sounds and the sound pack): `Sequence.Load` refuses a sequence naming an effect, patch or theme the data hasn't, in the sequence's words, and a broken one is its own error naming its entry. The sandbox's cutscene mode, run headless at volume 0 with a scratch player folder, loads the proof with its sound bound ("Decisions for M11", "Cutscenes' checks in loading"). Decided by the manager on the report (2026-11-06): a broken value reported twice (a limit and the kind's own rule; a reference and a data check) stays so, the editor showing the first problem per field (step 10); `AudioCue.Name` marked with step 5's rule once both are merged (done here after the rebase, being trivial); `RecordChecks` walking every nested record (61 ms on the compiled game stylesheet, Debug) left as an API gap for step 1's author, so `Stylesheet.Load` runs none. Tests: `Scene/EngineKindMarksTests.cs`, `Scene/SequenceDataCheckTests.cs`, every existing rule's test with its path, robustness tests per kind; step 1's `RecordShapeTests` (the F-curve's name now "F-curve") and `RecordDraftTests` and step 9's `EngineKindsFormTests` (their fillers give a bulk field its object; a kind of bulk fields only is not edited) adjusted. The full suite passes on `3ee8d7b` on the GPU (1 min 17 s) and on lavapipe (1 min 38 s), headless (`cage`; `claude-work/m11/step6-full-run.sh`, which ends its own cage if it lingers after `test.sh`): 3156 tests (`main`'s 3089 and 67 new), none skipped; the player's real game folder stayed missing and the Documents folder's top level unchanged. The first GPU run had one failure outside this step, `Ui/ScriptApiTests.WorkFromAnotherThreadComesBackAsATaskOfTheLoop` (a continuation from a pool thread must reach the document's loop within its 200 frames of 5 ms; other workers' builds and tests ran beside it), passing in the second GPU run and on lavapipe: reported, its cause not found. Mutations: 347 (`~/.cache/stat-fick-build/claude-work/m11/step6-mutations.json`, made by `make-step6-mutations.py` beside it; five chunks and a rerun): 344 in the first run, 333 killed; of the 11 survivors 7 were gaps, closed by new tests (a visibility track's node at its path, a curve made with several problems refused with the first, a terrain without a grid not compared with its counts, a stylesheet's value token, unquoted url, keyframe url and a keyframe's refused second declaration at their paths), 1 was code rewritten (the stylesheet's url check scanned @font-faces too, reporting a face refused for its src url twice: it now leaves them to `FontFaceDescriptors.Of`), and 3 can't change what any check sees (`Sequence.Validate()` and `Validate(stages)` without the declared limits: every declared limit is one the kind's own rule holds first, as the G4 test shows; each data entry read once per check, a cache); the rerun (11: the 7, the url check's new mutation and the audio cue's three reference marks) all killed. Nothing written to the player's real folders. Not checked: Windows. Details: `Docs/Editor.md`, "How it works", step 6; `Docs/Scene.md`, "M11 step 6"; `Docs/Assets.md`, "Checks with paths and marks".
  - **M11 step 3, the window, the sound and the file browser's model (2026-11-06, 2825 tests, on its worker branch `m11-step3`, rebased on `d5b8b39`):** no question came up that the design doesn't answer; the step's own choices (names, the drop as a window event, the browser's rules, `classes/` left out by `GamePacksOnly`) are listed in `Docs/Editor.md`, "How it works", step 3, all confirmed by the manager the same day. `Platform/Window.cs`: `Window.PathsDropped` (`event Action<IReadOnlyList<string>>`, raised from `PollEvents` in GLFW's drop callback, the paths as GLFW gives them, in its order; not an input event, so `Input` and the UI never see a drop; nothing in the game or the sandbox listens) and the test hook `MinimizedForTests` (internal). `Core/Application.cs`: `protected virtual bool ConfirmClose()` (true by default, ending the loop exactly where it always ended), asked once per close request before the next frame and, while minimized, after the update; false clears GLFW's flag and keeps the loop running; `Quit()` doesn't ask; and, added on the manager's word the same day, `ApplicationOptions.GamePacksOnly` (`Application.Data` the area packs only: no `classes/`, mods or development folder, so a damaged mod can't stop the editor's start; Reload the same; off by default). `Audio/AudioSystem.cs`: `Reload(MusicLibrary)`, S9-D's swap, public (for the preview's edited themes). `Storage/FileBrowser.cs`, `RecentPlaces.cs` (P26): `FileBrowser.Places` (mods folder, Documents, home, roots, recent places that are there), `List` (folders first, names ignoring case with an ordinal tie-break, files by endings in any case, hidden when asked), `ReadPath` (`TypedPath`: folder, file, new, missing, invalid; relative to the folder shown, `~` the home folder), `Complete` (`PathCompletion`: the matches' shared start, a separator after a single folder), `RecentPlaces` (ten, most recent first, kept by the caller). Tests: `Platform/WindowDropTests` (3: GLFW's own drop callback taken from GLFW and called as on a drop, on a hidden window), `Core/ApplicationCloseTests` (6) and `ApplicationGamePacksTests` (2) on real applications in hidden windows counted as minimized (nothing shown, nothing presented), `Core/AudioReloadTests.TheSwapIsPublic`, `Storage/FileBrowserTests` (9) and `FileBrowserDocumentsTests` (1) on scratch folders and the run's redirected per-user folders. Found and handled on the manager's word: the tests that made windows before opened visible ones for a moment (`WindowOptions.Visible` is true by default, the game's window, unchanged); **tests make their windows hidden now** (`engine/CLAUDE.md`): `TestApplication` (`ApplicationReloadTests`, `ApplicationStorageTests`), `ApplicationMusicTests` and `UiResourcesTests`, besides this step's; checked on the GPU and on lavapipe under Wayland and X11 with a read-only KWin script logging no window added on the real desktop, and in a headless wlroots compositor (`cage`). **The swapchain test stays visible**: its five vsync frames on a hidden surface pass on KWin but hang in wlroots, which never lets the second through (hiding it would test a compositor's leniency; no vsync would test less); and a hidden window presenting beside it stalled it too (under wlroots, with `ApplicationMusicTests`' window hidden and the two in parallel: 5 hangs in 10 runs, none with that window visible; GLFW is one for the process and not thread-safe), so `SwapchainTests` and `ApplicationMusicTests` joined the non-parallel "Window" collection and every test that presents to a window runs alone (10 of 10 runs of the window tests passed in cage). `FolderListing` lists a folder it can't read as empty (`IgnoreInaccessible`): its comment, which named an `UnauthorizedAccessException`, is corrected. GLFW 3.4, the system library the engine loads on Linux, implements drops on Wayland too (BRUTAL's comment is GLFW 3.3's). The full suite passes on the GPU (1 min 20 s) and on lavapipe (1 min 34 s), each inside a headless Wayland compositor (`cage`, as step 1's worker found: nothing reaches the screen): 2825 tests (`main`'s 2803 at `d5b8b39` and 22 new), none skipped; the player's real game folder stayed missing and the Documents folder's top level unchanged. Mutations: 84 (`~/.cache/stat-fick-build/claude-work/m11/step3-mutations.json` and `step3-mutations-2.json`, made by `make-step3-mutations.py` and `-2.py` beside them), 83 killed, nothing written to the player's real folders; in the first run "the default refuses" only timed out (its test's watchdog then woke the loop but didn't end it: mended, killed in the second run) and "Quit asked before the next frame" survived until a test met a close request and `Quit` at that check (another thread making both while the loop sleeps); one accounted for: a folder removed between a completion's reading and its listing (only a race reaches that catch). One equivalent candidate was taken out while writing the list (`Path.Join` adds no separator before one). Not checked: a real drop and a real close (title bar, taskbar while minimized) by hand under X11, Wayland and Windows (`claude-work/m11/drop-check.sh` runs a window that logs both); Windows. Details: `Docs/Editor.md`, "How it works", step 3.
  - **M11 step 5, audio kinds: checks and marks (2026-11-07, 2940 tests, on its worker branch `m11-step5`, rebased on `1f598ec`):** one question came up, the step's condition: wiring the theme check into loading was measured first and the step stopped; **the user decided on 2026-11-07 (the question tool) to wire it** ("Decisions for M11", G5), with the numbers shown and both consequences accepted (below). `Engine/Statventure/Audio/`: `Music/ThemeCheck.cs` (new: `ThemeCheck`, a theme against the composer without playing it, each problem at the path of what it names in the score's and composer's words: the room, the score compiled once and walked part by part only where it fails, each section the form plays and its layers by the composer's rules for their type; `MusicParts`, a library's parts or the data's by the music's rule), `Music/ThemeData.cs` (kinds with folders and `MusicNameRule`, help on every field, units, choices, references, `[Check]`s on `ThemeSpec` and `ThemeOrder`), `Effects/EffectPatch.cs` (kinds, help, units, the four limits its check held, G4; its `[Check]` with the old words at paths; `Problem()` the first of `RecordChecks.Check`), `Music/MusicLibrary.cs` (`MusicNameRule`; the room's and the order's rules shared with loading, `RoomProblem`, `OrderProblems`; **`Load` checks each theme after its older checks, the first problem naming the pack, entry and field, and keeps the themes it compiled**; `ThemesCompiled`), `Score.cs` and `Composer.cs` only exposing (three of the score's functions internal; `ComposerNames`). The measurement the user saw (Release, the committed packs mounted as the game mounts them, `MusicLibrary.Load` alone, no sound device, this PC):

    | | Before | With the check |
    | --- | --- | --- |
    | Cold start (15 fresh processes, medians) | 48.9 ms, and 17.2 ms of compiling all 55 themes a moment later (the warm-up thread, or the first theme played) | 69.6 ms, the compile included, none later |
    | Warm (200 loads in one process, each from a collected heap, medians) | 1.4 ms (3.4 ms of compiling later) | 4.5 ms |
    | Reload (remount and load, medians) | 3.8 ms (3.4 ms of compiling again when the theme playing changed) | 8.6 ms |

    So 20.7 ms more on the game's thread at the start and 3.5 ms more work in all, about 3 ms more warm, about 5 ms more on a Reload. The consequences the user accepted: a layer that never sounds (no bar of its cycle, a pattern of rests) naming an instrument that isn't there is refused; and four of `MusicLibraryTests`' libraries, whose sample theme doesn't compile (its melody's bars hold 3 of the meter's 12 steps), are given a playable theme with every field still set (the record fixtures keep the sample; a test shows its refusal at load). Before, a theme that didn't compile failed the audio system's warm-up thread at the start (an exception on a background thread ends the process); now loading stops naming its entry. Everything that loaded before still loads: the committed `audio.pak` (55 themes, 118 records), the tests' other data, the proof cutscene's three patches; every music test is unchanged (no line of the score's or the composer's logic changed). Tests: `Tests/Statventure.Tests/Audio/ThemeCheckTests.cs` (93), `AudioMarksTests.cs` (19), `MusicLibraryTests` (3 new). The full suite passes on the GPU (1 min 13 s) and on lavapipe (1 min 36 s), both inside a headless compositor whose wrapper ends its own `cage` when its command does (`claude-work/m11/step5-headless.sh`, `step5-full-run.sh`; a `cage` that outlived its command once held the shared lock): 2940 tests (`main`'s 2825 and 115 new), none skipped; the player's real game folder stayed missing and the Documents folder's top level unchanged. Mutations: 124 (`~/.cache/stat-fick-build/claude-work/m11/step5-mutations.json`, made by `make-step5-mutations.py` beside it), all killed, nothing written to the player's real folders. Found: step 1's `CheckContext` gives a check no entry path, so the theme's id rule stays in `Load`; the editor will see one mistake reported twice where a declared limit, a choice or a reference covers a kind's own rule (step 10). The step's own choices are listed in `Docs/Editor.md`, "How it works", step 5. Not checked: Windows.
  - **M11 step 8, opening packs: the browser, drops and the entry list (2026-11-07, 3250 tests, on its worker branch `m11-step8`, rebased on `22ee667`):** the manager's decisions of 2026-11-07 at the step's questions recorded in `Docs/Editor.md`, "How it works", step 8 (the `editor/` settings as one small JSON file per concern, `shell.json` and `recent-places.json`, read tolerantly and written whole; the file browser a dialog over the shell; the window's last normal size remembered, at least 800 × 500); the step's other choices listed there. `Tools/Editor/Session/EditorSession.Opening.cs`: one pack opened over the game's packs (P6; `Session.Open`, `OpenPack` with the index hash as opened, `PackFile` kept for saving, `Base` of the game's other packs, `GamePacks` in the game's order, `PlayerFolder`, `ModsFolder`, `SettingsFolder`), every entry read and classified by `EditorSession.ReadEntry` into step 9's `EditorEntry` (a record, a file, or unreadable with its reason in the pack dump's words: damaged, not a record, a kind not known, a newer version, values its type refuses), read-only when any can't be read (M11-16) or when it is one of the game's packs outside the dev setup (M11-5), a game pack that can't be read left out and named, and the import queue (`QueueImports`, `TakeImports`, `ImportsQueued`) step 12 takes. `Tools/Editor/Settings/EditorSettings.cs` (`EditorSettings`, `ShellSettings`, `RecentPlacesFile`). `Tools/Editor/Browser/`: the file browser (`FileBrowserPart`, `FileBrowserDialog`: places with the game's packs, a folder's listing with sizes and dates, Up, "Hidden", the path field with Tab completion, the endings of what is picked, recent places written at each pick, an export's replace question; it is step 9's `IExportFilePicker`) and `Opener` (Ctrl+O, a refused pack said with why, the unsaved-work question when opening and closing with `SaveFirst` for step 11, drops: the first `.pak` opens, other files queued for import, P27). `Tools/Editor/Entries/`: the entry list (P8: a tree by path, the kinds' names, the marks ↑ + • ! ×, the game's dimmed, the filter, the keys and type-ahead, an active item apart from the selection), its rows made only where seen (P37: measured first on 2,000 entries, Release; painting a frame of an open tree took 109 ms with every row an element, 1.4 ms now; the filter and an added entry 99–106 ms, now 3–4 ms). Step 4's two hooks: `EditorView.ZoomLevel` settable at start, and `EditorApplication` (the window's size from `shell.json` before `Run`, `GamePacksOnly = true`, `ConfirmClose`, drops, `shell.json` written at close). The screens against Chromium (P36) at 1 and 1.65 (pixels past 12 levels, the limit 0.2 %): `list-marks` 0 % and 0.002 %, `list-unreadable` 0 % and 0.001 %, `browser` 0.004 % and 0.008 %; every editor fixture shows the entry pane, so the shell's, the dialog's and step 9's screens were captured again too, as close as before (`shell` 0 and 0.002 %, `dialog` 0.009 % and 0.006 %, `form-json` 0 and 0.001 %, `form-controls` 0.108 % and 0.139 %, `form-controls-end` 0.115 % and 0.155 %), inside a headless cage with its own Xwayland (`claude-work/m11/step8-capture.sh`; no window on the user's screen). Found and fixed: `Tools/PaintReference` put its window at -20000 DIPs, out of X11's 16-bit positions at a scale of 1.65 (-33000 px), so under a cage's Xwayland the window never got the focus and the 1.65 captures had no focus rings; -10000 now (the dialog's box at 1.65 then pixel for pixel step 4's capture). Found, the engine not changed: the painter paints every row of a scroll container, seen or not (what made P37's list slow). Step 4's and step 9's tests that assumed no Open handler, no file browser, or the dialog first in the fixture list now see this step's parts. Tests: 94 in `Tests/Statventure.Tests/Editor/Opening/`. The full suite passes on the GPU (1 min 15 s) and on lavapipe (1 min 41 s), inside a headless Wayland compositor: 3250 tests, none skipped; the player's real game folder stayed missing and the Documents folder's top level unchanged. Mutations: 251 in the first run (`~/.cache/stat-fick-build/claude-work/m11/step8-mutations.json`, its chunks `-1` to `-4` and `-window`, the editor application's wiring run inside a headless cage; made by `step8/make-mutations.py`): 229 killed, 18 survived, 4 didn't build; 3 survivors were redundant code, removed (the tree's press handler: a press focuses the tree anyway; Right's check that an open folder's next item is inside it, which it always is; a `[hidden]` rule the browser's own stylesheet has), 12 were gaps closed by tests (a game pack's problem named without its folder, a compressed file's size, a settings file that isn't an object, the "Hidden" box kept when going to a folder, the selection kept when listing again, a size between 1,000 and 1,024 of a unit, a dialog's task read only once done (one survivor was a test waiting on a question a broken rule left open), a refused drop's own task, a relative name dropped, the status line's capital, the overscan's number, and the window's options in the settings tests' filter), and the 4 that didn't build were rewritten to build; the rerun (`step8-mutations-rerun.json`, 16) killed all 16. The list as it stands, 248, has 245 killed and 3 accounted for: looks under the screens' limits (the marks not ember, the active row's 1 px outline, an open folder's triangle closed: a few hundred pixels of 640,000). Nothing written to the player's real folders. Renders for the user: `claude-work/m11/step8/render-{list,browser}-audio@{1,1.65}.png` (the committed `audio.pak` open). Not checked: a real drop from a file manager and a real close by the title bar (by hand), the editor in a real window, Windows. Details: `Docs/Editor.md`, "How it works", step 8.
  - **The flaky ScriptApiTests: work stuck in a blocked pool thread's queue (2026-11-07, 3250 tests, none new, a worker
    worktree, branch `flaky-script-api-task` on `ac2306e`):** the cause of
    `Ui/ScriptApiTests.WorkFromAnotherThreadComesBackAsATaskOfTheLoop` failing once in M11 step 6's first full GPU run
    (other workers' builds and tests beside it) was the test's, not the engine's. xunit 2.9.3 (its default "conservative"
    parallel algorithm) runs test methods on .NET's thread pool, so the test's thread, the document's loop thread, is a
    pool worker; `Task.Run` called on a pool worker puts the work into that worker's own local queue
    (`ThreadPoolWorkQueue.Enqueue`), and the test then blocked that worker (`started.Wait(10 s)`, then 200 frames, each
    after a `Thread.Sleep(5)`). A worker's local items run only when another worker steals them, which a worker does only
    after finding its own queue and the global queue empty. In a busy full run every worker is inside a test that blocks
    (the pool's own counters, read every 100 ms while the work waited: as many threads processing as the goal, 5 to 101
    more items queued), so the work waited until the pool added a thread for starvation, one at a time and only after
    500 ms without any dequeue (goal × 1 s, 11–21 s, while the test process uses 80 % of the CPU or more, as lavapipe's runs
    did, 71–90 %; `PortableThreadPool.GateThread.cs`; only `Task.Wait` tells the pool a worker is blocked, not
    `ManualResetEventSlim.Wait` or `Thread.Sleep`), and every item queued before it had been taken. The test ignored the
    10 s wait's result and then gave the continuation the 200 frames (at least 1 s), so work started about 11 s late or
    more failed it ("Collections differ": only "before"). The engine marshals it correctly and was not changed:
    `UiEventLoop.Post` from another thread queues a task under a lock and wakes the host, and each turn of the loop runs
    every task posted before it. Measured with the test's steps instrumented (550 runs spread through three full runs):
    from `Task.Run` to the pool starting the work median 0.03 ms, over 1 s in 12 runs, at most 1.36 s on the GPU, 4.8 s
    on lavapipe and 5.3 s on the GPU with 16 busy loops; from the work's end to the post at most 0.13 ms; the
    continuation always ran in the first frame after the post. Natural runs, the test as it was and as it is in turn
    through a full run on lavapipe with 16 busy loops (150 each): the old one took up to 6.2 s, the new one at most
    0.38 s, none failed. Forced, the state the counters showed made certain (12 blocking pool items queued ahead of each
    run, in one test host): the old test failed 20 of 20, each after 11.0 s; the new one passed 20 of 20 in 0–2 ms, and 5
    of 5 with 40 queued ahead. Fix, in the test only: the work runs on a thread of its own
    (`TaskCreationOptions.LongRunning`), held until the script's await has handed its continuation to the loop; the test
    waits for the post itself through `UiEventLoop.Wake` (the signal an application's loop sleeps on), with a 30 s
    timeout and a message, then checks that the continuation hasn't run before the loop's next turn and runs in that turn
    on the loop's thread (stricter than before: the next frame, not within 200). Mutations: 6 (`mutate.py`,
    `~/.cache/stat-fick-build/claude-work/flaky-script-api/mutations.json`, made by `make-mutations.py` beside it), 6
    killed, each by this test alone: a post from another thread run there at once (91 ms), made a microtask, not waking
    the host, the thread check inverted (each the 30 s timeout), the loop's turn not running posted tasks (92 ms), and the
    fix undone (the work back on the pool: under 40 blocking items queued ahead, "the work's continuation was neither
    posted to the loop nor run within 30 s", 2 of 2; the reproduction's own test class, kept out of the repo as
    `TempScriptApiRepro.cs.txt` there). Nothing written to the player's real folders. The full suite passes on the GPU
    (1 min 25 s) and on lavapipe (1 min 54 s), headless (`claude-work/flaky-script-api/full-run.sh`): 3250 tests, none
    skipped; the real game folder stayed missing and the Documents folder's top level unchanged. The same pattern elsewhere (listed, not changed): `Core/ApplicationCloseTests.
    QuitWithACloseRequestedEndsTheLoopBeforeTheNextFrameWithoutAsking` queues `Task.Run` from the application's loop (the
    test's pool thread), which then sleeps up to 60 s; it runs in the non-parallel "Window" collection, with the pool
    idle. `Storage/SaveSlotTests` (`ListingAndLoadingWaitForPendingSaves`, `DisposingFlushesAndThenRefusesSaves`,
    `DeletingDropsAPendingSave`) and `Storage/SettingsTests.LoadingWaitsForAPendingChange` queue `Task.Run`, block their
    pool thread 100–200 ms and assert the work hasn't finished, then await it: they can't fail from this, but in a busy
    run that check can pass with the work not yet started. Details: Docs/Notes.md, 2026-11-07.
  - **M11 step 12, import (2026-11-07, 3311 tests, on its worker branch `m11-step12`, rebased on `c26a6ed`, its full runs on `ac2306e`):** four questions came up and the step stopped before writing code; **the manager's decisions of 2026-11-07** (each the recommended option) are recorded in `Docs/Editor.md`, "How it works", step 12: P29's values matched by path along the kind's shape (a list holding bulk data by index with the file's length, other structure differences as one value; the known limit: a node inserted in the file shifts the names after it, Take all covers it), the folder suggested by ending for files (`ui/fonts`, `ui/images`, texts and folderless kinds at the top, `mod.info` at `mod/info`), a re-import of the same kind one undoable step and anything else a new entry or a replacement asked first and not undoable, and one file at a time (the import dialog, then the replace question or the keep-or-take list only when the path is taken, Cancel skipping that file); the step's own choices confirmed. `Tools/Editor/Session/EditorSession.Import.cs` (what a file imports as, by its ending in any case; the path suggested from what one import at its fitted name makes; the path's problems; the import planned at the chosen path with `PackWriter.ImportFile`, a stylesheet's urls checked against the entries shown, P28; the entries joining the session as unsaved work, the pack file untouched: new entries, a re-import as a commit, a replacement listing the pack's entry as removed or keeping a game entry under the new one; `EditorEntry.ImportedFile`, an imported file's bytes, for step 11's save and the custom mount) and `Tools/Editor/Import/` (`ImportNames`, `ImportComparison` and `ImportDifference`, `ImportPart` with the Import button through the file browser, the drop queue, the import dialog, the replace question and the keep-or-take list, `Import.css`). Every kind imported by the button and by a drop is the packer's entry of the same file at the same path (`.glb`, `.terrain.json` with its images, `.css` with urls in the game's packs, the mod and the session, a record's `.json`, `.ttf`, `.otf`, `.png`, `.svg`, `.txt`); a record's JSON form exported from the JSON tab comes back in (M11-18). The screens against Chromium at 1 and 1.65 (pixels past 12 levels, the limit 0.2 %): `import-path` 0.009 % and 0.010 %, `import-replace` 0.009 % and 0.006 %, `import-again` 0.055 % and 0.094 %. Found, reported, the engine not changed: an editor dialog over a composited scroller has grayscale text at 1.65 where Chromium's is LCD (an open item in "Small tasks left from earlier milestones"; the fixture shows its dialog over an empty form pane). Step 8's drop test and its application test (with a display) now see step 12's part take the queue. Tests: 61 in `Tests/Statventure.Tests/Editor/Import/` (55, and the three screens at both scales). The full suite passes on the GPU (1 min 24 s) and on lavapipe (1 min 49 s), inside a headless Wayland compositor: 3311 tests (`main`'s 3250 on `ac2306e` and 61 new), none skipped; the player's real game folder stayed missing and the Documents folder's top level unchanged. Mutations: 221 (`~/.cache/stat-fick-build/claude-work/m11/step12-mutations.json`, made by `step12/make-mutations.py`): 195 killed; of the 26 survivors 17 were gaps closed by new tests, 3 redundant lines removed, 2 killed in fact (the test run crashed on a stack overflow, which `mutate.py` reads as passing: checked by hand), 1 a cache, 3 looks under the screens' limits; the reruns (17, then 1) killed all; nothing written to the player's real folders. Renders for the user: `claude-work/m11/step12/render-import-{path,replace,again}@{1,1.65}.png`. Not checked: the editor in a real window (a real drop, by hand), Windows (`ImportSources`' default lookup on a file system that ignores case, "Windows check", item 8b). Details: `Docs/Editor.md`, "How it works", step 12.
  - **M11 step 13, the preview (2026-11-07, 3377 tests, on its worker branch `m11-step13`, rebased on `fa56257`):** six questions came up and went to the manager, all answered (a) the same day and recorded in `Docs/Editor.md`, "How it works", step 13: the program's wiring (two lines in `EditorApplication.Load` besides the sound switched on), Stop and a sounding effect (the engine's effects have no stop: a small task above, "A stop for sound effects"), the editor's volume at 50 % when none is remembered, the data as edited owned by this step and used by step 10, element roles' hosts without a stylesheet, a preview palette per palette role. `Tools/Editor/Session/EditorSession.EditedData.cs`: `Session.EditedData`, the game's packs the open pack is seen over with a custom mount of the session's entries as edited on top (P38; an entry that doesn't build given as its last built value), taken again on every read. `Tools/Editor/Preview/`: the preview pane (`PreviewPart`, connected by the program to the window's GPU, the host's surface views and the application's sound): sound effects (Play, Stop, Space, the editor's volume remembered in `editor/volume.json`, the play's volume, pan and pitch; each valid edit registered at once; renders equal to registering and playing by hand), themes (the library from the data as edited swapped in, `AudioSystem.Reload`; the theme following valid edits of itself and of its instruments, percussion and rooms while it plays, the last library that loaded kept; renders equal to the swap and play by hand), particle effects (a looping emitter at the origin, 20 at once and 20 a second for two longest lives, started again once done; a seed and Restart; the preview's distinct colour per slot, editable), models (their clips played, paused, looped and moved on a time slider as applying them by hand; the turnable camera; a stage's cameras and sun), cutscenes (`Sequence.Load` on the data as edited, a preview copy with stand-ins chosen per cutscene and remembered in `editor/stand-ins.json`, the tracks that can't be bound left out and listed; Play, Pause, a time slider; its picture equal to playing the copy by hand); an invalid edit keeps the last valid state, saying why (M11-12, P35). The screens against Chromium (the 3D view left out): `preview-effect` 448 and 1,556 pixels (0.070 % at 1×, 0.089 % at 1.65), `preview-model` 27 and 2,190 (0.004 %, 0.126 %), `preview-cutscene` 81 and 361 (0.010 %, 0.017 %) (GPU; the limit 0.2 %). 60 new tests in `Tests/Statventure.Tests/Editor/Preview/` and the screens' six cases; step 8's options test expects the sound on. Silence: every sound test renders an offline audio system (no device, no thread); the two application tests open the default device and play nothing. The full suite passes on the GPU and on lavapipe, inside a headless Wayland compositor (`claude-work/m11/step13-full-run.sh`): 3377 tests (`main`'s 3311 at `fa56257` and 66 new), none skipped (the GPU 1 min 48 s, lavapipe 1 min 31 s; the screens on lavapipe within a few pixels of the GPU's: `preview-effect` 0.071 % and 0.093 %, `preview-model` 0.004 % and 0.126 %, `preview-cutscene` 0.010 % and 0.017 %); the player's real game folder stayed missing and the Documents folder's top level unchanged (also on `ac2306e` before the rebase, 3310 tests). Mutations: 183 in the first run (`~/.cache/stat-fick-build/claude-work/m11/step13-mutations-{1,2,3,4,window}.json`, made by `make-step13-mutations.py` beside them; the program's wiring inside a headless cage): 154 killed, 24 survived, 5 didn't build. Of the survivors, 17 were gaps closed by new tests (an old emitter left on its node at Restart; a clip chosen keeping the time, played again from its end, looping from 0 instead of on, no rest pose without one; the note never hidden again; the drag without the pointer's capture and never ending; a slider's value not written; a library that doesn't load dropping the last; the framing on a skinned mesh's node and on the box's corner; a cutscene's view not ended when it goes, a refused play keeping its stand-ins; an unchanged record of an older version written again in the current one; Space with a dialog open, and Space the list typed ahead), 4 were redundant code, removed (the loop's own end check: the scene takes a done emitter off its node in the frame its clock got there; the sliders' change listeners: a range's change always follows its input; the cutscene registering the data's patches again: the swap registers those new or changed, and the effect preview only what the data holds; a `[hidden]` rule the UA's already holds), and 3 can't change what the checks see (two assignments swapped with nothing between them; the note's colour, in no screen: the fixtures show valid entries; the host's sound, which only gives the document its audibility, seen only with sound on a device). The rerun (`step13-mutations-rerun.json`, made by `make-step13-rerun.py`: the 17, the 5 rewritten to build, and 5 for the imported files the data as edited serves and the loop's restart as it is now) killed all 27: the list as it stands, 183, has 180 killed and 3 accounted for. Nothing written to the player's real folders. Renders for the user: `claude-work/m11/step13/render-{model,particles,cutscene}@{1,1.65}.png`. Not checked: the preview in a real window and its sound by ear ("By-hand checks", (c)); Windows.
  - **M11 step 10, checks and references in the editor (2026-11-07 and 08, 3423 tests, on its worker branch `m11-step10`, rebased on step 13's merge `034b83c`):** two questions came up and the manager decided them (2026-11-07; `Docs/Editor.md`, "How it works", step 10): Q-A, a removal's referrers are offered "Point them at:" another entry of the kind, "Leave them" by default, a rename's "Update them to the new name" ticked by default; Q-B, after a commit the entry's own problems are fresh at once and the cross-entry problems of the last run stay until the next replaces them; and confirmed the step's other choices (every record entry checked across entries, the game's too; the first problem per path; the theme's id against its path as the editor's own rule, `MusicLibrary.Load` on the data as edited as the last check; the reference list attached to the form's markup, open while the field has the focus). The data as edited is step 13's (the manager's decision of 2026-11-07); this step reads it. `Tools/Editor/Checks/` (`EntryChecks`: each entry's own check at every change of its draft and at a rename, the checks across entries over every record entry with `Session.EditedData` and the session's references, then the game's music loading while no music entry has a problem, a check that throws shown as the entry's problem, only the first problem per path, `Pending`, `Due`, `RunPending`, `DataProblem`; `ChecksPart`: the 200 ms pause on the document's clock, P17), `Tools/Editor/Session/EditorSession.Checks.cs` (`Session.Checks`, `Session.EntriesWithProblems`: what step 11's save reads, after `Checks.RunPending()`), `Tools/Editor/References/` (`SessionReferences`, the lookup from the session's own entries; `EntryReferences`: the references in a draft, at a form row's path, the entries naming one, pointing names at another entry, the entries a mark can name; `ReferenceListPart`: the reference field's list in the row under the field, filtered as typed, the flag, keys and clicks, M11-11; `ReferrersPart`: the referrers in the rename and remove dialogs, updated in the same step, P19). Measured (Debug): the checks across entries over a mod opened over the repo's packs (126 entries) 53 ms the first time, 23–28 ms after; a theme's commit with its own check 0.3 ms. The screens against Chromium (P36; pixels past 12 levels, the limit 0.2 %, the GPU): `checks-problems` 0.050 % at 1× and 0.187 % at 1.65, `references-list` 0.046 % and 0.152 % (captured again after the rebase: the preview pane shows content), captured in a headless cage with the large output mode at 1.65 too (a fixture wider than the output is otherwise cut). Found, the engine not changed (`Docs/Editor.md`, step 10, "Found"): at 1.65 the status line's text is grayscale in the engine while the form pane is a tall scroller (Chromium LCD; already in step 9's `form-controls@1.65`); a positioned box inside the form pane's scroller is composited apart by Chromium (grayscale text) and not by the engine (LCD), so the list is in the rows' flow; a stacking context on the form's rows (isolation, or a z-index) turned the form's text grayscale in the engine at 1.65 (Chromium's look not captured). Tests: 46 (42 in `Tests/Statventure.Tests/Editor/Checks/`, the two screens at two scales). The full suite passes on the GPU (1 min 28 s) and on lavapipe (1 min 55 s), inside a headless Wayland compositor, rebased on step 13's merge (`034b83c`): 3423 tests (`main`'s 3377 and 46 new), none skipped (before the rebase, on `ac2306e` with step 13's `Session.EditedData`: 3296, 1 min 24 s and 1 min 52 s). With step 13's preview, an invalid entry's note is now its first problem, so six of step 13's test expectations take the problems' words (`Docs/Editor.md`, step 10, "With step 13"); nothing of the preview's code changed; the player's real game folder stayed missing and the Documents folder's top level unchanged. Mutations (`~/.cache/stat-fick-build/claude-work/m11/step10-mutations.json` and `step10-mutations-rerun.json`, made by `make-step10-mutations.py` and `make-step10-rerun.py` beside them): 176 in the first run (146 killed, 4 didn't build and were rewritten, 26 survived: 11 gaps closed by tests, 7 redundant code removed, 2 equivalent, 6 looks: 3 under the screens' limits and 3 of the dialogs no fixture shows), then a rerun of 20 (the gaps, the rewritten, the code changed since): 19 killed, 1 equivalent (an entry that doesn't build has no value to check); nothing written to the player's real folders. Renders for the user: `claude-work/m11/step10/render-{checks-problems,references-list}@{1,1.65}.png`. Not checked: the editor in a real window (the list and the dialogs by hand), Windows. Details: `Docs/Editor.md`, "How it works", step 10.
  - **M11 step 11, saving and mods (2026-11-08, 3485 tests, on its worker branch `m11-step11`, rebased on step 10's merge `7e3ff8d`):** six questions came up and the step stopped before writing code; **the manager's decisions of 2026-11-08** (each (a)) are recorded in `Docs/Editor.md`, "How it works", step 11: Q1, the mod's info in a form of its own in the form pane through a small documented hook in step 9's `FormPart` (`IEntryForm`; no existing screen changed by it); Q2, New mod writes the mod at once with `mod/info` holding its name; Q3, Save As's ticks first, then the file browser, then the new file open in place of the old, unticked entries with unsaved changes named as let go; Q4, a pack it can't fully read offers its readable entries ticked, the intact entries it can't read unticked (kept byte for byte when ticked), the damaged ones not offered; Q5, Save As checks the entries ticked as the game would see them (step 10's checks against the game's packs with only them on top, then the music's loading), a problem refusing it; Q6, histories kept across a save; the step's smaller choices confirmed. `Tools/Editor/Session/EditorSession.Saving.cs` (`CanSave`, `CanSaveAs`, `SaveEntries`, `SaveProblems` after step 10's `RunPending`, `ChangedOnDisk` by the index hash, P23; `Save`: unchanged entries as stored (older versions, renamed ones at their paths), edited, new and copied records in the current versions, imported files with their bytes, removed and reverted ones left out, the file swapped in, then the pack read again and the entries saved in place; `SaveAsChoices`, `SaveAsFileProblem`, `SaveAsData`, `SaveAsProblems`, `SaveAs`; `NewModFileName`, `NewModProblem`, `NewMod`; `EditorEntry.MarkSaved`) and `Tools/Editor/Saving/` (`SavingPart`: Save, Save As and New mod from the keys and buttons, the refusal naming the entries, the changed-file question, `Opener.SaveFirst`; `SaveAsDialog`; `NewModDialog`; `ModInfoForm`; `Saving.css`). A new mod saved is mounted by `Application.DataMounts` as the game mounts mods and read back equal; the dev setup's game pack saves in place (tested on a scratch copy of the repo's packs). The screens against Chromium (pixels past 12 levels, the limit 0.2 %, the GPU): `saving-save-as` 0.010 % at 1× and 0.021 % at 1.65, `saving-new-mod` 0.009 % and 0.061 %, `saving-mod-info` 0 and 0.002 %; **all 16 earlier editor screens captured again** (their top bar changed: New mod always enabled, Save and Save As with a pack open; before, `checks-problems`, `references-list` and `preview-model` at 1.65 were past the limit), each giving the counts it gave before. Found, the engine not changed: the engine's textarea ignores the author's `line-height` (an open item above, "A textarea's `line-height`"); a dialog over a composited scroller at 1.65 met again (the fixture closes the game's audio, as `list-unreadable` does); a key whose listener closes a dialog sends its keypress to what has the focus after (Chromium too: the New mod dialog's Enter cancels its default action). Changed in earlier steps' tests: step 4's `ShellTests` (New mod always enabled) and step 8's `OpenerTests` (its Discard-and-Cancel part sets `SaveFirst` to null). Tests: 62 (56 in `Tests/Statventure.Tests/Editor/Saving/`, the three screens at two scales). The full suite passes on the GPU (1 min 33 s) and on lavapipe (2 min 2 s), inside a headless Wayland compositor: 3485 tests (`main`'s 3423 and 62 new), none skipped; the player's real game folder stayed missing, the Documents folder's top level and the repo's packs unchanged. Mutations (`~/.cache/stat-fick-build/claude-work/m11/step11-mutations.json`, `-rerun.json` and `-standing.json`, made by `step11/make-mutations.py` and `make-rerun.py`): 232 in the first run, 205 killed, 27 survived (14 gaps closed by tests, 6 redundant lines removed, 7 accounted for: 1 equivalent, 1 the engine's textarea line height, 5 looks under the screens' limits or in no fixture); the rerun of 20 killed all; the list as it stands, 228, has 221 killed and 7 accounted for; nothing written to the player's real folders. Renders for the user: `claude-work/m11/step11/render-saving-{save-as,new-mod,mod-info}@{1,1.65}.png`. Not checked: the editor in a real window ("By-hand checks", (d)), Windows (writing over the open pack, "Windows check", item 8a). Details: `Docs/Editor.md`, "How it works", step 11.
  - **M11 fixes after step 14 (2026-11-08, 3493 tests, on the branch `m11-fixes-1` from `4f6120e`):** step 14's end-to-end flow found two faults in the editor and one look; **the manager's decisions of 2026-11-08** are recorded in `Docs/Editor.md`, "How it works", "Fixes after step 14". (1) Nothing in the UI started New entry (P15: `EntryActions.New` had no caller): decision (a), a "New entry" button in the top bar between Save As and Import, a command of its own (`EditorCommand.NewEntry`) with Ctrl+N, enabled while `Session.CanAdd`, opening step 9's dialog, also from a field of the mod info's own form. (2) Enter in the import dialog's path field closed it without cancelling the key's default action, so its keypress pressed the top bar's Import button and opened the file browser again: the listener now cancels it, as the New mod and entry dialogs do; the other dialogs' Enter handlers checked again (none else closes a dialog from a text field without cancelling it). (3) The cutscene preview's "Stand-ins" heading showed with nothing under it for a cutscene without roles: hidden until a cutscene with roles is taken. The top bar changed, so **all 19 editor screens were captured again** at 1 and 1.65 (`claude-work/m11/step11-capture.sh`, a headless cage, one fixture per run): each gives step 11's counts again (within 4 pixels at 1.65), from 0.16–0.70 % with the new button against the old goldens (`claude-work/m11/fixes-1/table.md`); one 1× capture (`list-marks`) lacked the focused tree's outline (Chromium's window unfocused in that run) and was captured again. Tests: 8 new (`Editor/Form/NewEntryCommandTests.cs` 2, `Editor/Import/ImportEnterTests.cs` 2, `Editor/Preview/StandInsHeadingTests.cs` 2, step 4's `CommandTests` Ctrl+N and Ctrl+Shift+N), step 4's `ShellTests` with the new button. The full suite passes on the GPU (1 min 34 s) and on lavapipe (2 min 1 s), inside a headless Wayland compositor: 3493 tests (`main`'s 3485 and 8 new), none skipped; the player's real game folder stayed missing, the Documents folder's top level and the repo's packs unchanged. Mutations (`~/.cache/stat-fick-build/claude-work/m11/fixes-1-mutations.json`, made by `fixes-1/make-mutations.py`): 13, all killed (the command's handler, its availability, the button, its tooltip and place, the key, the import dialog's Enter, the heading's four rules); nothing written to the player's real folders. Not checked: the editor in a real window ("By-hand checks", (d)), Windows.
  - **M11 step 14, the whole editor, end to end (2026-11-08, 3496 tests, on its worker branch `m11-step14`, rebased on `00e5bd4`):** tests only (`Tests/Statventure.Tests/Editor/EndToEnd/`: `EndToEndTesting.cs`, `ModFromScratchTests.cs`, `DevSetupTests.cs`, `FoundTests.cs`); details in `Docs/Editor.md`, "How it works", step 14. **A mod made from scratch through the UI**, driven as a modder drives it (the top bar, New entry by its button and by Ctrl+N, the form's fields, selects, Add, Make and set boxes, the reference lists, the list's filter, Import and Open through the file browser's path field, the JSON tab, the mod info's own form): New mod "Ember Rite" and its info; the game's hall changed in the mod (its copy, P7); a sound effect, a particle effect, a stage imported from the tests' `dolly.glb` (the packer's entry of the same file), a readme imported as a file, and a cutscene using the three, its stage, effect and sound picked from the reference lists; Save refused for a camera node typed wrong ("… cue 0's camera dolly/Lens: the stage models/stages/dolly has no node Lens", under the field and in the refusal), fixed, saved; then mounted as the game mounts mods over its packs (`Application.DataMounts`) and read by `Sequence.Load`, `ParticleEffect.Load`, `MusicLibrary.Load` and `ModelData.Load`, each the value the editor showed (binary form and JSON tab), the mod's hall over the game's, the game's 55 themes all there; opened again (Open, the browser), the same seven entries. **The dev setup:** `--repo` (the program's own `EditorArguments.Parse`) on a scratch copy of `engine/Assets/Packs`: the game's `audio.pak` opened writable, the harp's level typed and Ctrl+S: saved in place, every other entry's stored bytes kept, the dump changed only at the harp; the manager's decision of 2026-11-08: the test reads the dump in-process, and `textconv.sh` itself was run by hand once on the test's saved pack (the diff: the harp's `level` 0.22 → 0.375, its `storedLength` and `sha256`; `claude-work/m11/step14/textconv.diff`). **Found, and fixed apart before the step went on** ("M11 fixes after step 14" above): nothing in the UI started New entry (the flow first started it as step 9's tests do, then stopped and reported it); Enter in the import dialog opened the file browser again (a probe of every key and click event showed the keypress pressing the Import button the focus went back to; `FoundTests` keeps it as the end-to-end witness); the empty "Stand-ins" heading. **Every editor screen against Chromium** at 1 and 1.65 on the GPU and on lavapipe with `m11-fixes-1`'s goldens: all 19 within the limit (pixels past 12 levels, 0.2 %; the worst `checks-problems@1.65`, 0.187 % on the GPU and 0.188 % on lavapipe; the table in `Docs/Editor.md`, step 14), nothing captured again; P36's six screens are all there, so no fixture remained to add. Tests: 3 new. The full suite passes on the GPU (1 min 33 s) and on lavapipe (1 min 57 s), inside a headless Wayland compositor: 3496 tests (`main`'s 3493 and 3 new), none skipped; the player's real game folder stayed missing, the Documents folder's top level and the repo's packs (this worktree's and the main checkout's) unchanged. Mutations (`~/.cache/stat-fick-build/claude-work/m11/step14-mutations.json` and `-rerun.json`, made by `step14/make-mutations.py` and `make-rerun.py`; each a rule of the editor or the engine the flow goes through, only this step's tests run against it): 30 in the first run, 25 killed, 5 survived: 1 gap closed (no loose file was imported, so imported files left out of a save went unseen: the readme now), 1 malformed mutation rewritten (the mods also still mounted above the packs), 3 that can't differ on what the flow saves (a kept entry re-added from its record: the writer keeps a content's stored bytes by its hash; `Sequence.Load`'s and `ParticleEffect.Load`'s own checks: a mod the editor saved passes them by construction); the rerun of 3 (the gap, the rewritten one, a kept entry left out) killed all; the list as it stands, 31, has 28 killed and 3 accounted for; nothing written to the player's real folders. Renders for the user: `claude-work/m11/step14/render-cutscene@{1,1.65}.png` (the whole editor with the finished cutscene selected, its preview paused at 0.8 s) and the saved mod, `ember-rite.pak`. Not checked: the editor in a real window ("By-hand checks", (e)), Windows ("Windows check", item 8).
  - **M11 done (2026-11-08, 3496 tests):** all fourteen steps merged on `main`, with the fixes step 14's flow called for (`00e5bd4`); M11 ran from 2026-11-06 to 2026-11-08 under the user's rule for M11 (the editor's design the manager's: P1–P38 and every step's questions; the game's questions G4 and G5 the user's, G1 and G6 the manager's, G2 and G3 kept for the port). The Statventure Editor (`Tools/Editor`) opens one pack over the game's packs, edits every record kind through one form made from the kinds' definitions with undo per entry, checks as you edit with the engine's own checks (the game runs them at load too, G4, G5), references, import, a live preview, and saves mods (and, in the dev setup, the game's packs); a mod made from nothing through its UI loads in the game as the editor showed it (step 14). The full suite passes on the GPU and on lavapipe, inside a headless Wayland compositor under the shared lock: 3496 tests, none held (M11 started at 2547 on `a32c5cb`; the work beside it, the background-layer port and the first-text LCD fix among it, is in its own entries). Every one of the editor's 19 screens matches Chromium 152 at 1 and 1.65 within the paint fixtures' limits on both devices. Mutations: every step's list killed or accounted for (each step's entry; about 2,460 in the lists as they stand, 42 accounted for, none writing to the player's real folders). Found on the way and recorded as small tasks (open, no go yet): control labels a device pixel low at 1.65; text grayscale at 1.65 in a composited box, under a dialog over a composited scroller and in a status line beside a tall scroller; a select with its own padding wider than Chromium's; the painter painting every row of a scroll container; a textarea's `line-height`; a positioned box with a z-index inside a scroller; a stacking context on the form's rows; `ValueShape.TextOf`; a stop for sound effects. Fixed on the way: text first in a paint chunk (`lcd-first-text`), the capture harness's window out of X11's range at 1.65 (step 8), the flaky `ScriptApiTests` (a test's own fault). Not checked: the editor in a real window and by ear (the by-hand checks (a)–(e) in "Small tasks left from earlier milestones"), Windows ("Windows check", item 8). What it leaves for the port: "What M11 leaves for the port" under "How to continue". Ticked under Milestones; M12 waits for the user's go, its questions first.
  - **M12 started (2026-11-08, docs only, on the branch `m12-design` from `bb2e443`):** the user's go ("Then start with M12"); the twelve questions asked and answered the same day, all with the recommended options except the shipped folders (M12-1: two separate downloads, the editor told where the game is), icons (M12-5: none in M12) and versioning (M12-6: date-based); M12-7 an in-game update check later, draft GitHub releases meanwhile; M12-9 closes G3 (the `Statventure.Game.Data` library); the rule to ask stands in full again ("Decisions for M12"). Design doc `Docs/Packaging.md`: what exists checked against the code (the build publishes only the sandbox, framework-dependent, with every runtime's natives, 159 MB; nothing publishes the editor; the executable takes the assembly's name, so M12-2's names come from renaming it at publish or naming the assembly per platform; no program version anywhere, only the engine's own `EngineInfo.Version` 0.1.0; no program sets `ApplicationOptions.LogFile`; a crash is logged and rethrown after the window, device and sound are disposed, so a crash window needs a window, device and loop of its own, and the engine embeds no font; the editor's fonts are the game's `ui.pak`'s, so an editor downloaded apart can't draw before it knows the game; BRUTAL's Windows libraries need the Visual C++ runtime, `VCRUNTIME140.dll` and for some `MSVCP140.dll`, which nothing ships; a Windows `.exe` built on Linux gets no version resources, NETSDK1074; the Linux libraries need glibc 2.34 and carry `RUNPATH $ORIGIN`, each up to three times as copies; the BRUTAL licence asks for `NOTICE.txt`, the copyright in the credits and the logo before the program's primary function, the README waiving the logo for non-profit projects while the licence text names written permission), the method, a proposed design, 28 questions for the user (Q1–Q28, not asked yet) and seven proposed steps (the version; logs and crash files; publishing and the archives with their check and `editor.ps1`; the crash window; the editor as a download of its own; the release script; end to end with the Windows items) in three waves. No code yet.
  - **M12's detail round answered (2026-11-08, docs only, the branch `m12-design`):** the user answered Q1–Q28 of `Docs/Packaging.md` and clarified M12-9 with the question tool, all as recommended except Q1 (versions always of four numbers, `2026.11.8.1`), Q11 (a BRUTAL logo splash and a credits view in both programs now) and Q12 (no readme in the downloads, the release's text instead); M12-9: no copy of the data library in the editor's download ("Decisions for M12", "The detail round"). `Docs/Packaging.md`'s questions became "Decided (Q1–Q28)", its design and steps follow them: an eighth step (4, the engine's embedded Lato, one resource the crash window, the splash, the credits and the editor share, and the BRUTAL logo, with the splash and the credits as engine pieces), the splash and the crash window together in step 5 (both `Application.Run`'s own screens), the release's text carrying what a readme would have said (step 7). The logo: BRUTAL's own `docs/branding/LOGO_BRUTAL_WHT.png` and `LOGO_BRUTAL_BLK.png` (712 × 168) in the BRUTAL source in the build cache, not in any package; step 4 checks them against ahwoo.com/brutal-branding. Two new questions from Q11's answer, Q29 (the splash's look, length and skipping) and Q30 (where each program opens the credits, what they list), still to ask; step 4 waits for them. The eight steps are the plan; none started. No code yet.
  - **M12's Q29 and Q30 answered (2026-11-08, docs only, the branch `m12-design`):** both as recommended ("Decisions for M12"; `Docs/Packaging.md`, "Decided (Q29–Q30)"): the BRUTAL splash is the white logo centred on the dark ground at its own size, 2 s at every start of both programs, skippable by a key or click after the first second; one engine credits view for both programs, opened by an "About" button in the editor's top bar (its 19 screens captured again) and on the sandbox's page, listing the program and version, "Built with BRUTAL" with the copyright line and `NOTICE.txt` verbatim, every component with its licence and copyright line, and a pointer to `licenses/`. Nothing of M12's design is open; step 4 no longer waits; the eight steps are the plan, none started. No code yet.
  - **M12 step 1, the version and invariant globalization (2026-11-08, 3511 tests, on its worker branch `m12-step1` from `a895e5f`):** details in `Docs/Packaging.md`, "How it works", step 1. **The version:** `Directory.Build.props` gives a build with no `Version` the informational version `dev` (the dev default); a release is built with `-p:Version=2026.11.8.1` (step 7's script), its assemblies' versions too. **The commit (left to the step):** from git at build time by the .NET SDK's own Source Link (`SourceRevisionId`, "+<full hash>"; worktrees work; a script may pass `-p:SourceRevisionId`); a build from a source archive without git (`git archive` of `engine/`, its own `build.sh`) builds with 0 errors and the same 141 warnings and says `dev` with no commit. **`Core/ProgramInfo.cs`:** `record ProgramInfo(Name, Version, Commit)`, `Of(Assembly)` (the program's own assembly, not the entry assembly: the test host in tests), `Parse`, `Dev`, `IsDev`; for step 2's first lines, the credits and step 6's version check (`Of` works on a loaded assembly; the single-file bundle would need parsing). `EngineInfo.Version` stays 0.1.0 (confirmed by the manager: Vulkan's version field holds at most 1023 as its major number). **The editor's title (Q3):** `EditorView.TitleOf(version, pack, unsaved)` and `EditorView.Version`: "Statventure Editor 2026.11.8.1 — ember-rite.pak", the dev build's "Statventure Editor dev …"; no screen captured again; for step 5/6: the window's title before `Load` (`EditorApplication.OptionsFor`'s `EditorView.Name`) should become `TitleOf(Version, null, false)` once the splash comes before `Load`. **Invariant globalization (Q8)** for every project: the full suite in invariant mode found one rule needing ICU, `ImportNames.Fit`'s accents (`string.Normalize(FormD)` does nothing without ICU; three tests failed: "Ünïcode Tales!", "Icône.SVG", "Ärger über Öl"); the step stopped and reported it; **the manager's decision (2026-11-08, (a), Q8 and the editor's rule unchanged):** `Fit` takes accents off through HarfBuzz's canonical decompositions (`UnicodeFunctions.Default.TryDecompose`, repeated, non-spacing marks left out), the three tests as they were; same results as ICU's FormD on every sample checked (ǖ two levels down to u; ß, æ, ﬁ, Ǆ kept as FormD keeps them). Tests: 15 new (`Core/ProgramInfoTests.cs` 13, `Core/ProgramBuildTests.cs` 1: a scratch program built with the repo's props as a release, a dev build and without git; `ShellTests` 1 more), the title's text in `ShellTests` and five other editor tests. The full suite passes on the GPU (1 min 31 s) and on lavapipe (2 min 8 s), in invariant mode, inside a headless Wayland compositor under the shared lock: 3511 tests (`main`'s 3496 and 15 new), none skipped; the player's real game folder stayed missing, the Documents folder's top level unchanged. Mutations (`~/.cache/stat-fick-build/claude-work/m12/step1-mutations.json`, made by `step1-make-mutations.py`): 36, 34 killed, 2 accounted for (in the tests' dev build the editor's version is `dev`, so the title given the literal `dev` can't differ; every assembly of one build carries the same version, so the editor's version read from the engine's assembly can't differ); nothing written to the player's real folders. Not checked: Windows (the tests' scratch build there, "Windows check").
  - **M12 step 2, logs and crash files (2026-11-08, 3544 tests, on its worker branch `m12-step2`, rebased on step 1's `345388f`):** details in `Docs/Packaging.md`, "How it works", step 2. **The option:** `ApplicationOptions.LogName` (in place of the unused `LogFile`): `stat-fick` for the sandbox and its cutscene player, `statventure-editor` from the editor's public constructor only; null, the default: no files, so tests' applications write none unless they ask (**the manager's decisions, 2026-11-08**, recorded in `Docs/Packaging.md`, Steps, step 2: (1) the name only on the program's own path, the tests' construction leaving it unset; (2) the cutscene player logs as the game, its one line step 2's). **The run's log** (`Core/LogFiles.cs`): `<game folder>/logs/<name>-yyyy-MM-dd_HH-mm-ss.log`, local time, made new (a taken name `-2` …), folders 0700 and files 0600 on Linux, UTF-8, every line flushed; its first lines the program with its version and commit (`ProgramInfo.Of` of the application class's assembly), the start time with its offset, the system (`Bazzite (Unix 7.2.15.1) X64, .NET 10.0.13`); a log that can't be made or written never stops the program. **Kept:** at each start the program's own run and its 9 newest others, the 10 newest crash files, newest by the names' stamps, only those exact name forms. **Crashes:** an exception out of the start, `Load`, `Update`, `Render`, `Unload` or the teardown, or unhandled on any other thread; the crash file `logs/crash-<stamp>.txt` first (the program line, the time and where, the system, the log's path, the exception with its stack, the log's last 100 lines), then the teardown as before (the pending saves, S9-B), then the terminal message (Q24, the crash window's words), then the exception leaves `Run()`. **Other threads:** .NET 10's `ExceptionHandling.SetUnhandledExceptionHandler` (true lets the thread end, the process go on; checked in a scratch program first): the crash file at once, then the crash handed to the main loop, which throws it at its next iteration and so ends the run in order (a minimized loop woken with `Window.PostEmptyEvent`); a loop that doesn't answer within 10 s: the terminal message, and .NET ends the process with the crash file written. This hand-over is listed under step 5; it is done here because the ordered end needs it (step 5 adds the window after the teardown). **For step 5:** `Application.Crash` (`CrashReport`: `Exception`, `Where`, `Time`, `File`, `Message`, `TerminalText`), printed once in `Ended`; `Terminal` and `CrashAnswerTime` injectable. Tests: 33 new (`Core/LogFilesTests.cs` 12, `Core/ApplicationCrashTests.cs` 21, hidden windows; those running many updates minimized with immediate wake-ups, as wlroots hangs a hidden window's presents after a few frames). The full suite passes on the GPU (1 min 39 s) and on lavapipe (1 min 55 s) inside a headless Wayland compositor under the shared lock: 3544 tests (`main`'s 3511 and 33 new), none skipped; the player's real game folder stayed missing, the Documents folder's top level unchanged. Mutations (`~/.cache/stat-fick-build/claude-work/m12/step2-mutations.json`, made by `make-step2-mutations.py`): 100, 93 killed by mutate.py's reading, 6 killed by crashing the test host (a real thread's exception with no handler taking it ends the host; mutate.py reads only the summary line, which an aborted run prints as "Passed!" with fewer tests; each run again by hand and shown aborted, `step2-abort-check.py`), 1 accounted for (the crash file's flush to the disk can't be seen by a test); nothing written to the player's real folders. Not checked: Windows.
  - **M12 step 4, the engine's embedded Lato and BRUTAL logo, the splash and the credits as engine pieces, with Chromium's shrunk images first (2026-11-08, 3625 tests, on its worker branch `m12-step4`, rebased on `2911b84`; two commits, the prerequisite's and the step's):** details in `Docs/Packaging.md`, "How it works", step 4, and "Decided (the logo's file)". **The logo check stopped the step:** ahwoo.com/brutal-branding (a 301 to github.com/ahwootech/brutal-branding) has offered 4096 × 896 logos since 2026-10-21 (`5d38373a24`), BRUTAL's source keeps the page's first 712 × 168 version; **the user's decision (a), 2026-11-08** ("Decisions for M12"): the page's white logo byte for byte, drawn 696 CSS px wide, after porting Chromium's mipmapped downscaling. **The prerequisite (its own commit):** a raster image drawn as Chromium's CPU raster draws it: Blink's medium quality for decoded images; cc's software decode cache (the target size, its mip level, each half the last rounded up, a copy of the source part when the draw shrinks to half or less, nothing for an empty target; `Canvas/ImageDecodeScale.cs`); Skia's `scalePixels` with the HQ downsampler's levels (rounded down, 2 × 2 or 1 2 1, truncated) and its accessor's level (the geometric mean, less a half, rounded; `Canvas/SkiaMipmap.cs`); premultiplied decode (`Canvas/CanvasImage.cs`, the UI's images now); the draw through Skia's legacy shader context, weights in sixteenths, truncated (`canvas.frag`, `skiaBilerp`); an `<img>` drawn into its pixel-snapped fitted rect, a cover image cut to its box (ImagePainter::PaintIntoRect). Found: on RADV a `texelFetch` through a `sampler2D` built from the bindless arrays lost its non-uniform index (lanes drawing different images read one's texels); samplerless fetches are right. Two image fixtures (`image-shrink`, `image-shrink-backgrounds`, at 1 and 1.65) within the paint limits (0.006–0.06 % beyond 12 levels); every existing render pixel for pixel the same (210 on the GPU: no existing reference draws a raster image; the game screens' images are SVGs), one test changed (`View3DTests`' surface against image, now opaque and unturned). **The pieces:** `UI/EngineFonts.cs` (Lato regular and bold and their OFL text from the old game's files, equal to ui.pak's; `AddTo(FontLibrary)` as `Lato` 400/700, `Mount()` at ui.pak's paths); `UI/Splash.cs` (the logo centred on `#1a1c1a`, 696 px, `max-width`/`max-height` 100 %, `object-fit: contain`; `Advance(time)`, 2 s, a `keydown` or `mousedown` from 1 s skips; its own data, so a `UiHost` shows it unwired); `UI/Credits.cs` (title, "Version …", "Built with BRUTAL" with `NOTICE.txt` verbatim, 36 components with licences, copyright lines, FreeType's credit and OpenAL Soft's source, the pointer to `licenses/`; `Markup`/`Css` for a dialog, an instance a scrolling document). Five fixtures (`splash`, `splash-narrow`, `splash-short`, `credits`, `credits-end`) at 1 and 1.65 within the limits (the splashes 0 pixels beyond 12 levels, the credits at most 0.035 %). Tests: 81 new (`Canvas/ImageScalingTests` 42, `Ui/ImageScalingPaintReferenceTests` 5, `Ui/EngineScreensTests` 23, `Ui/EngineScreensPaintReferenceTests` 11, one `View3DTests` changed). The full suite passes on the GPU (1 min 55 s) and on lavapipe (2 min 27 s), inside a headless Wayland compositor under the shared lock: 3625 tests (`main`'s 3544 and 81 new), none skipped; the player's real game folder stayed missing, the Documents folder's top level unchanged. Mutations (`~/.cache/stat-fick-build/claude-work/m12/step4-mutations.json`, made by `step4-make-mutations-pre.py` and `step4-make-mutations.py`): 96, 94 killed; the 2 survivors were gaps (the canvas's own scale in a draw's matrix, which the UI's scale-1 canvas never shows; the cover cut, which an even start and a small box hid), closed and killed when run again; nothing written to the player's real folders. Not checked: Windows; the splash and the credits in a real window (steps 5 and 6).
  - **M12 step 3, publishing, the archives and their check; `editor.ps1` (2026-11-08, on its worker branch `m12-step3`, rebased on `7f09e9c`, step 4's merge; its full runs at 3511 tests on `4565aae`, before steps 2 and 4):** details in `Docs/Packaging.md`, "How it works", step 3. **The publish:** `Tools/Scripts/publish.sh [--version <v>] [--no-check] [<package> ...]` (Windows: `publish.ps1`) compiles the shaders, takes the Visual C++ runtime's DLLs into the build cache when needed, and runs `Tools/Packaging/Publish.cs` (a .NET 10 file-based program both scripts share): per package a self-contained single-file `dotnet publish` for `linux-x64` or `win-x64` (the programs' projects set `SelfContained`, `PublishSingleFile` with the natives beside, `PublishTrimmed` false and `WinExe` for Windows, only for a runtime publish, so the dev layout and the tests are unchanged), `DebugType=embedded`, `ContinuousIntegrationBuild=true` and `EnableSourceLink=false` for every assembly, `-p:Version` for a release, the work folder `release/.publish` inside the repo (**found:** outside it the build's generated files kept machine paths in the symbols), the executable renamed (`stat-fick`, `Stat Fick.exe`, `statventure-editor`, `Statventure Editor.exe`), `.pdb` files left out, `packs/` the committed packs (the game's), `NOTICE.txt` and 28 texts in `licenses/` from `Tools/Packaging/` (checked against the packages they came from at the versions restored), the three DLLs on Windows, then the archive (a `.tar.gz` with numeric owner 0 and mode 755 for ELF files, a `.zip`; both dated at the commit's time; one folder `<program>-<version>/`); about 20 s for the four. **Sizes (2026.11.8.1, rebased on step 4):** the game's Linux archive 45.1 MB (71 files), Windows 41.3 MB (64 files), the editor's Linux 41.8 MB (51), Windows 38.0 MB (44); the single-file program about 80 MB unpacked, 210 files inside it, .NET's own natives linked into its host. **Choices left to the step:** renaming at publish; the soname copies kept (8.1 MiB unpacked, 1.8 MB packed); the archives made by .NET (no `zip` or Python needed to make them); one licence set for all four packages; no `classes/` until the port (the design's; the brief named it). **The licences:** BRUTAL's `NOTICE.txt` and licence, each BRUTAL package's `LICENSES/` (FreeType's FTL and notices with libpng, GLFW, OpenAL Soft's LGPL 2.0 text, its four parts and where its source is, gli, KTX, stb, VMA, zlib, Vulkan, Vulkan Abstractions, glTF), HarfBuzzSharp's licence and notices, .NET's licence and notices (also the `Microsoft.Extensions.*` 10.0 packages'), `Microsoft.Extensions.ObjectPool`'s (11.0 preview, which BRUTAL's logging pulls), CommunityToolkit's, Lato's and STIX's OFL, Chromium 152's BSD licence (**found** on the rebase on step 4: the engine has embedded Chromium's two search-field cancel images since before M12; step 4's credits view doesn't list Chromium yet); kept byte for byte (`Tools/Packaging/.gitattributes`); `licenses.txt` names each text's source and what covers each file. **The Visual C++ runtime (Q9):** `Tools/Packaging/vc-runtime.txt` pins `VC_redist.x64.exe` 14.44.35211 and the three DLLs' SHA-256; `publish.sh` takes them out with `curl` and `cabextract` into `$STATVENTURE_CACHE/vc-runtime/14.44.35211/`, `publish.ps1` with the redistributable's `/layout` and `expand.exe` (not run); never in git. **Its licence:** the redistributable's own terms forbid shipping it "combined with any of your applications for others to use"; Microsoft's Visual Studio 2022 redistribution list lets licensed Visual Studio users ship the runtime's DLLs with their program under Visual Studio's licence; **the user's answer (2026-11-08): they ship**, the user a licensed Visual Studio user under its Distributable Code terms ("Decisions for M12"). **The check:** `Tools/Scripts/check-packages.sh` (`Tools/Packaging/check_packages.py`): the name and folder (Q1, Q4), every path and the executable bit against `Tools/Packaging/listings/`, modes, owner 0, no links, the packs byte for byte, the texts, the runtime DLLs' SHA-256, ELF x86-64 or PE32+ x86-64 with the GUI subsystem (Q6), single-file with exactly the files inside the listing names (Q5, M12-3: a trimmed or framework-dependent publish fails), embedded symbols under `/_/` (Q7), the program's version the archive's, every native library's needs met (in the folder through `$ORIGIN`, or the system's; at most `GLIBC_2.34` and `GLIBCXX_3.4.30`; the DLLs' imports), every file's licence covered; the Linux programs run in a headless cage (`xvfb-run` without it) on a scratch `XDG_DATA_HOME` with OpenAL Soft's null device: the stand-in draws (`--capture`, its page in about 1.3 s) and ends with 0, the editor given a wrong argument prints its usage and ends with 2; the real folders compared. **Found:** libKtx and libopenal need `GLIBCXX_3.4.30` (GCC 12's libstdc++), so the release's text should say Ubuntu 22.04, Debian 12 or Fedora 36 and later (not Fedora 35, not RHEL 9); `libHarfBuzzSharp.so` has no RUNPATH (it needs only the system's); Source Link wrote the git remote into the embedded symbols, from a clone of the GitHub repo the private repo's address (`raw.githubusercontent.com/Vatrix33/statfick/<commit>/*`): **the user's answer (2026-11-08): left out**, `-p:EnableSourceLink=false` (the commit stays in the version, the paths `/_/`), and the check fails on the repo's own assemblies or their symbols naming `github` or holding a Source Link entry. **From a clean tree:** a fresh clone's `publish.sh` compiles the shaders and makes and checks the four (25 s), byte for byte the worktree's; two publishes of one commit give the same archives. **`editor.ps1`** (the Windows counterpart of `editor.sh`; "Windows check", item 8d updated). `cloud-setup.sh` installs `binutils` and `cabextract`. **Tests:** the check's self-test (`check-packages.sh --self-test`) breaks each archive one rule at a time: on the four 2026.11.8.1 archives, rebased on step 2, 118 breaks, all caught (about 2 minutes); the archives packed again unbroken pass. No C# test (Q28: the package checks are a script of their own; a publish inside the suite would build for two platforms). The full suite passes on the GPU (1 min 40 s) and on lavapipe (1 min 53 s), inside a headless Wayland compositor under the shared lock, on `4565aae` (rebased on step 1): 3511 tests (`main`'s then, none new), none skipped (not run again after the rebases on steps 2 and 4: what the step changes in the solution, the two program projects' runtime-publish settings, is as it was in those runs, and steps 2 and 4 were tested by their own runs); the player's real game folder stayed missing, the Documents folder's top level and the repo's packs unchanged. **Mutations** (the publish's rules, `~/.cache/stat-fick-build/claude-work/m12/step3-mutations.json`, made by `step3-make-mutations.py`, run by `step3-mutate.py`: each change applied, `publish.sh` and the check run, the change undone; run again after the rebase with Source Link left on added): 45, 44 killed (2 of them by another rule than expected: with the project's runtime settings off the publish has no runtime pack, and the publish's licence check refuses it), 1 accounted for (the publish's own refusal of a version not of Q1's form, off: the check still refuses the archive's name); 5 tests of the publish's guards pass (a licence text not its package's, a text `licenses.txt` doesn't name, a text from a package the program hasn't, a version not of Q1's form, a tree without compiled shaders publishing); nothing written to the player's real folders. Not checked: Windows (`publish.ps1`, `editor.ps1`, the zips: step 8's items), the cloud (whether Ubuntu's own .NET SDK publishes for `win-x64`).
  - **M12 step 4 follow-up, Chromium credited and the credits read the shipped set (2026-11-08, 3626 tests, on its worker branch `m12-step4-credits` from `77854d4`):** details in `Docs/Packaging.md`, "How it works", step 4 ("The follow-up"). Step 3 found the engine has embedded Chromium 152's two search field cancel images (`UI/Resources/search_cancel*.png`) since before M12 and ships `licenses/Chromium-LICENSE.txt` (BSD-3-Clause); `UI/Credits.cs` now lists "Chromium 152 (the search field's cancel button images, in the engine)", BSD 3-Clause License, "Copyright 2015 The Chromium Authors" (the shipped text's line), last, with the fonts: 37 components. The credits' tests (`Ui/EngineScreensTests`) read the shipped set from `Tools/Packaging/licenses.txt` (its `text` lines) and the texts kept beside it, no longer from NuGet and the old game's fonts: the list and the folder agree (every text listed kept, every text kept listed), every shipped text is named by the credits, every text the credits name is shipped, `NOTICE.txt` and the Lato OFL text equal the engine's own copies; one test new. `credits` and `credits-end` captured again at 1 and 1.65 (the new lines; the top's scrollbar thumb shorter): pixels beyond 12 levels, credits 2 (1×) and 324 (0.021 %, 1.65), credits-end 199 (0.035 %) and 151 (0.010 %), as before. Mutations (`~/.cache/stat-fick-build/claude-work/m12/step4-mutations-followup.json`, made by `step4-make-mutations-followup.py`): 8 (Chromium left out, its copyright line and its text wrong, a component's text and a note's text not shipped, the closing line's text wrong, Chromium's `text` line taken out of `licenses.txt`, a text listed that isn't kept), all killed; nothing written to the player's real folders. The full suite passes on the GPU (1 min 39 s) and on lavapipe (2 min 15 s), inside a headless Wayland compositor under the shared lock: 3626 tests (`main`'s 3625 and 1 new), none skipped; the player's real game folder stayed missing, the Documents folder's top level unchanged. Not checked: Windows.
  - **M12 step 7, the release script and its text (2026-11-08, on its worker branch `m12-step7` from `77854d4`; scripts and data only, nothing the solution builds):** details in `Docs/Packaging.md`, "How it works", step 7. **The script:** `Tools/Scripts/release.sh [--dry-run]` (on the PC, `gh` logged in) refuses a work tree that isn't clean (`git status --porcelain`: changes staged or not and untracked files; git-ignored ones don't count) or a commit not on GitHub's `main` (fetched now, forced; any commit of its history), and runs no tests (Q27); the version is the commit's UTC committer date and one more than the highest `v<date>.<n>` among GitHub's tags (`git ls-remote`) and its releases' tags, drafts included (`gh release list`, read-only: a draft holds its number until it is published) (Q1, Q2); then `publish.sh --version <v> --no-check` and `check-packages.sh --version <v>` for the four; the text from `Tools/Packaging/release-text.md` (placeholders `{{version}}` and the four archives' names; one nothing fills refused) into `release/release-text-<v>.md`; and `gh release create v<v> --draft --target <commit> --title "Stat Fick <v>" --notes-file … <the four>` from the repo's root (Q26), `gh` printing the draft's address; `--dry-run` does all but the upload and prints the command and the text. git reaches GitHub with no prompt and no askpass (`GIT_TERMINAL_PROMPT=0 GIT_ASKPASS=/bin/false SSH_ASKPASS=`). **The text** (Q12–Q15): what each download is, "Statventure Sandbox stands in for the game until the port" (Q13), the versioned folders, starting each on Linux and Windows, unsigned with SmartScreen's More info and Run anyway (Q14), no version details in the programs' Properties (Q15), the editor's "Where is Stat Fick?" and its version rule, the player's folders and what they hold, the system needs (step 3's: Vulkan 1.3; x86-64 with glibc 2.34 and GCC 12's libstdc++, Ubuntu 22.04, Debian 12, Fedora 36 or later, not RHEL 9; Windows 10 or 11, 64-bit, the Visual C++ runtime shipped), the licences. **Choices left to the step:** the committer date (the archives' time; a rebased commit's author date is older); drafts counted with the tags; one more than the highest number, not the count; any commit of `main`'s history; untracked files make the tree dirty; the text's wording; the dry run's output; and, the manager's decision (a), a commit released twice gets the next number (Q2's count; the same commit gives the same date). **Tests:** `release.sh --self-test` (`Tools/Packaging/release_test.py`; not in `test.sh`, like Q28's package checks): 31 tests in about 3 s, each in a scratch repository with a bare one as its GitHub, stand-ins for `gh` (first on `PATH`), `publish.sh`, `check-packages.sh` and `test.sh` recording their calls: the version for a first and a same-day second release (`.1`, `.2`), the highest by number, drafts, the UTC committer date, no padding; each refusal (a changed, staged or untracked file; a commit not pushed, on another branch or off a moved-back `main`; GitHub, its tags or its releases unreadable; no `gh`); a failed publish, check or upload and a missing archive stopping it; the `gh` call with the tag, `--draft`, the commit, the title, the filled text and the four archives; the text's placeholders and required parts; no prompt and no askpass (a 401 server and a terminal of its own; an ssh stand-in); no tests run. **Mutations** (`~/.cache/stat-fick-build/claude-work/m12/step7-mutations.json`, made by `step7-make-mutations.py`, run by `step7-mutate.py` under the shared lock in a headless cage; `mutate.py` runs only `dotnet test`): 100, 97 killed at first, the 3 survivors gaps closed (ssh's askpass, a failed tag read after a good fetch, the Windows start line's program name) and all 100 killed when run again; nothing written to the player's real folders. **Against the real repo (read-only):** `2026.11.8.1` for `77854d4`, the four published and checked, the upload printed, GitHub's tags and releases unchanged; the publish fails when the repo is reached through a symbolic link (`/home` → `/var/home`), reported, the repo's own path holding none (`Docs/Packaging.md`, step 7). Nothing the solution builds changed, so the full suite wasn't run: the editor's and core tests filtered (652) pass on the GPU inside a headless cage; the player's real game folder stayed missing. Not checked: a real draft (the first is made only on the user's word); Windows (nothing of it runs there).
  - **M12 step 5, the application's own screens: the splash before `Load`, the crash window after a crash; the sandbox's credits (2026-11-08, 3658 tests, on its worker branch `m12-step5`, rebased on `b08013b`):** details in `Docs/Packaging.md`, "How it works", step 5. **The splash** (Q29): `Application.Run` shows step 4's `Splash` in the application's window once the window, device and swapchain are made, before the sound and `Load`, on a program's own run (a `LogName`; `ApplicationOptions.Splash`, on by default, so the editor's program, the sandbox and the cutscene player show it with no change; tests' applications, the editor's tests included, show none); a close during it ends the run unloaded, a crash in it is the start's, another thread's crash is taken there; the application's own loop and frame numbers start after it. **The crash window** (Q22–Q24; `Core/CrashWindow.cs`): after the teardown, for a crash on the main thread or another: a window, device, swapchain and loop of its own (640 × 240, fixed; the editor's dark look; the engine's Lato): "Statventure Sandbox stopped because of an error", the error's line, the crash file's path in a read-only field focused and selected, Copy (the clipboard), "Open logs folder" (the file manager on `logs/`, caught), Close; when it can't be shown, step 2's terminal message; then exit 1 (`Application.CrashExitCode`). The crash is now kept and thrown only after the run's end: rethrown at once, .NET reported it unhandled (its print, on Windows WER) before the teardown and the window ran. `Application.CrashCapture` makes a scripted run's window save its first frame and close. `MessageWindow` (Q6), the same look, for step 6's command-line problems. **The sandbox:** an About button opening the engine's credits (a Close and Escape back), `--capture` counting the page's frames after the splash, `--capture-splash`, `--about`, `--crash` and `--crash-thread` for step 8. Fixtures `crash-window`, `crash-window-long`, `crash-window-no-file`, `message-window` at 1 and 1.65 within the limits (at most 0.143 % beyond 12 levels; the same on lavapipe). Tests: 32 new in `Tests/Statventure.Tests/Core/` (`ApplicationScreensTests` 11, `CrashWindowTests` 12, `CrashWindowPaintReferenceTests` 9), `ApplicationCrashTests` adjusted (no splash, no crash window, its exit caught and checked). The full suite passes on the GPU and on lavapipe inside a headless Wayland compositor under the shared lock: 3658 tests, none skipped; the player's real game folder stayed missing, the Documents folder's top level unchanged. Mutations (`~/.cache/stat-fick-build/claude-work/m12/step5-mutations.json`, made by `step5-make-mutations.py`): 67, 66 killed, the other killed by hanging the next test (shown by hand: a window closed while minimized sleeping in `WaitEvents()`); the rules only a real process shows (the crash not rethrown at once, the application's capture, the sandbox's options) by `step5-sandbox-mutate.py` against the sandbox's own check: 9, all killed; nothing written to the player's real folders. Found (for the UI's owner): a focused text field reveals its caret end where Blink reveals a range selection's bounds (an overflowing path shows its end, Chromium its start); "Copy" grayscale beside the long error's scroller where Chromium draws LCD. Not checked: Windows; the splash, the crash window, Copy and "Open logs folder" in a real window on a desktop.
  - **M12 step 6, the editor as a download of its own (2026-11-08, 3719 tests, on its worker branch `m12-step6`, rebased on `60ee79b`, after step 5's merge `04dd980`):** details in `Docs/Packaging.md`, "How it works", step 6, and `Docs/Editor.md`, "How it works", "M12 step 6". **The manager's decisions (2026-11-08; asked before the step's code, each (a)):** Q-A under `--repo` the data library comes from its project's own build in the repo (`Samples/Statventure.Game.Data/bin/<the editor's configuration>/net10.0/`), `editor.sh` building it, no reference from the editor; Q-B the packer references the library's project (`pack`, `update`, `extract`, `dump`, `textconv.sh` know the game's kinds); Q-C one build of the library per run (the engine's one record kind per name, `RecordFamily`): Game folder… switches at once for the run's build, else "Start the editor again to work on the game in <folder>", remembered. **Built:** the editor finds the game: `--repo`, `--game`, the folder remembered in `editor/game.json`, else "Where is Stat Fick?" (a page of its own with step 8's file browser built in, now a `FileBrowserView` with a folder mode; the remembered folder's problem said; Q16); no `packs/` beside the program any more; a game's folder holds `packs/` and `Statventure.Game.Data.dll`, the library's version read from its metadata (never loaded when refused) and equal to the editor's (Q18: both named when not; dev matches dev); loaded into a load context of its own on the editor's engine, its kinds and importers joining the engine's (Q19); the UI in the engine's embedded Lato (`EngineFonts.Mount()`, Q17; `ui.pak` no longer read); Game folder… and About at the top bar's right end (About: the engine's `Credits.Markup` and `Credits.Css` in a dialog, Q30); `--capture <png> --frames N` (Q20; `CrashCapture` too, step 5's); the usage naming `statventure-editor` (`"Statventure Editor.exe"` on Windows); a game the command line names that can't be used refused before any window (exit 2), on Windows also in step 5's message window (Q6); the window titled "Statventure Editor <version>" from the start (Q3). The stand-in library `Samples/Statventure.Game.Data` (one kind, `stand-in.item`, "Stand-in item"), linked by the sandbox and kept beside its single-file program (`ExcludeFromSingleFile`), its line in the game's two listings and a `cover` line. **Screens:** five new fixtures (`game-where`, `game-where-gone`, `game-folder`, `about`, `about-end`) and the 19 earlier ones captured again for the top bar: at 1× each gives the count it gave before, at 1.65 those with the top bar shown 8 more pixels (the new buttons' corners); the new ones 0.004–0.036 %. **Packages:** the four archives pass `check-packages.sh` after one change to step 3's check, which the step reported (the game's Windows archive failed on the data library's import of `mscoree.dll`, which every managed assembly has and .NET doesn't use): **the manager's decision (a), 2026-11-08:** the native-import rule skips IL-only .NET assemblies (`is_il_only`: the CLI header's IL-only flag), with a self-test break for it; the packaged single-file editor, unpacked and run headless, drew the screen on its first start and, with `--game` the unpacked game, loaded its library (2026.11.8.1 against its own) and drew the editor. **Tests:** 61 new (`Editor/Game/`: the lookup 12, the screen 6, Game folder… 4, the program's start 4, the application 5, the stand-in kind and the packer 3; `Editor/About/` 3; the command line's rewritten; 10 screen comparisons). The full suite passes on the GPU (1 min 54 s) and on lavapipe (2 min 12 s), inside a headless Wayland compositor under the shared lock, on `60ee79b` (as on `04dd980`): 3719 tests (`main`'s 3658 and 61 new), none skipped; the player's real game folder stayed missing, the Documents folder's top level unchanged. **Mutations** (`~/.cache/stat-fick-build/claude-work/m12/step6-mutations.json`, made by `step6-make-mutations.py`): 157, 146 killed, 10 survived, 1 failed to build; 5 gaps closed by tests, 2 redundant pieces removed, the rewritten one killed (`step6-rerun.json`, 7 of 7 killed); standing 155, 152 killed, 3 accounted for (the library's importers left out, twice: the stand-in has none; the usage naming Linux's program on any system: only Windows differs); the packaging's 5 rules (`step6-publish-mutate.py`) and the check rule's 3 (`step6-rule-mutate.py`: the rule dropped, every PE counted IL-only, the flag not read) all killed; nothing written to the player's real folders. **Found:** a hidden window's second present hangs under wlroots (known): the in-process `--capture` test takes the first frame; the engine's `flex: 1` (0 % basis) in a column flexbox of indefinite height gave no height (the About dialog's content; not checked against Chromium, the dialog uses `flex: 0 1 auto`); fixtures over 720 px tall cut at 1× at the headless cage's default output. Not checked: Windows; the editor by hand in a real window (the first start's screen, choosing the game's folder with the mouse, Game folder… and its restart message, About).
  - **M12 step 8, end to end, and the Windows items (2026-11-12, 3720 tests, on its worker branch `m12-step8` on `9bea4e0`):** details in `Docs/Packaging.md`, "How it works", step 8. **The flow:** `Tools/Scripts/end-to-end.sh [--publish] --version <v>` (or the two Linux archives named; `Tools/Packaging/end_to_end.py`) unpacks the two Linux archives and starts both programs as a player and a modder would, each start in a headless display of its own (cage on wlroots' headless backend at 2400 × 2400, else Xvfb; the user's displays unset), on one scratch per-user folder for both, OpenAL Soft's null output; 157 expectations, each a line "ok" or "FAIL", in about 90 s: the stand-in's splash and page, its credits (`--about`), `--crash` and `--crash-thread` (a crash file naming where, the crash window's picture, exit 1, nothing of .NET's own), the mod mounted (its log names it); the editor's first start ("Where is Stat Fick?"), `--game` (its data library loaded, the versions one), the remembered folder, a game of another version (a copy of the unpacked game with the library built as the day's next release) refused on the command line (exit 2, both versions named, no log) and on the screen; the mod made in-process with `--game` against the unpacked game by the suite's new `Editor/EndToEnd/GameFolderModTests` (step 14's flow and an entry of the game's own kind; built from the tree with the packages' version, its own artifacts, since the editor accepts only a game of its own version), which also draws the editor's About (the program has no scripted way to open it); every start's log (one each, the program, version and commit first, the splash before the program's own lines; after 11 starts of each 10 kept, the first gone, the other's and the crash files untouched); one commit everywhere; the player's real folders unchanged. **Choices (the step's, none visible to players; recorded in Packaging.md):** a script, not a test project; not run by `release.sh` (Q27: the release runs no tests); the mod and the editor's About made in-process; the other version's library built with `-p:Version`, not a second publish; the remembered folder written by the flow; one per-user folder for both programs; pictures judged by their colours (the fixtures judge the looks against Chromium). **Results:** `2026.11.12.1` published (the game's Linux archive 45.1 MB, 72 files; Windows 41.3 MB, 65; the editor's Linux 41.8 MB, 51; Windows 38.0 MB, 44) and checked by `check-packages.sh` (all four ok, the Linux two run); the flow 157 of 157 on the GPU (92 s) and on lavapipe (94 s), and with `--publish` (111 s; the archives byte for byte the first publish's). **Breaks** (`claude-work/m12/step8/step8-mutations.json` and `step8-rerun.json`, made by `make-mutations.py` and `make-rerun.py`, run by `step8-mutate.py` under the shared lock: the packages it touches published again or a good archive broken and packed again, the flow run, undone): 31 in the first run, all killed (29 on every line the list expected, 2 on their own lines only: a crash rethrown at once still showed the crash window and gave 1, only .NET's print telling; without the version check another release's library can't load against this engine at all, so the start still ended with 2, in the loader's words), then 4 (those two, the other version's library not built again now that the refused start has `--capture`, the test ignoring the flow's game folder), all killed, then 1 (the given game's library not logged once the log is open), killed; nothing written to the player's real folders. **The new test** (`GameFolderModTests`, 1; `MakeMod`'s title assertion now takes the editor's version, `EditorScreenTests.Render` internal): `mutate.py`, 10, all killed (`claude-work/m12/step8/step8-test-mutations.json`). **Found:** with `--game` the editor's log didn't name the game's data library (loaded before the run's log opens, so that a game it can't use is refused before any window; the remembered folder's line was in the log); **the manager's decision (a), 2026-11-12:** `EditorApplication.LogGivenLibrary` logs a given game's (`--game`, `--repo`) library line once the log is open, in the loader's words, so both starts log alike, and the flow reads it from the log; its break (the line left out) killed; MSBuild takes `SourceRevisionId` from the environment (a break uses it); `Reference/editor-fixtures.json` on `main` was stale (step 6 removed a redundant rule after writing it; every run rewrote it): committed as the tests write it. **The Windows items** added to "Windows check" as item 9 (a)–(i). The full suite passes on the GPU (1 min 57 s) and on lavapipe (2 min 7 s) on the final tree (the editor's log line and the fixtures' list in; the flow's last runs on it: 157 of 157 on the GPU with `--publish` and on lavapipe), inside a headless Wayland compositor under the shared lock: 3720 tests (`main`'s 3719 and 1 new), none skipped; the player's real game folder stayed missing, the Documents folder's top level unchanged. Not checked: Windows ("Windows check", item 9), the cloud (Xvfb), the programs by hand in a real window. **M12 ticked (the manager, 2026-11-12)**: done, all eight steps on `main`.
  - **GM1 started: the design doc, decided (2026-11-13, docs only, on the branch `gm1-design` from `2bd4da9`):** the user's go for GM1 (`Docs/Game-Plan.md`; its questions GM1-1–GM1-13 answered on 2026-11-12). `Docs/Game/Foundation.md` written after checking the old game and the engine: what exists, the method, the design, 23 questions for the user and 19 choices for the manager; the same day the user answered the detail round (Q1–Q23 and Q16b; not the recommendation: the top bar trimmed to name and status (Q6), the ✦ always lit (Q11), no music in GM1 (Q15), Quit and About on the start screen with Continue greyed (Q16, Q16b), no Reload (Q18), effects at 60 % (Q22), the general message for an old character file (Q23)), the manager decided the proposals (all as proposed but the generator, `xoshiro256**` through SplitMix64, and the rule for generated files at merges), and the user froze the old game until the recapture is on `main`. Q24, which the answers raised (Load Character from the start screen), answered the same day as recommended: "Load Character…" in the slot list. The design and twelve steps (1a, 1b, 2–11) in four waves are final; nothing is open. Found: no symbol is drawn as a vector icon yet (the 2026-10-16 decision was never built; 30 icons in all); today's old stylesheet doesn't compile in the engine (`@property`, `-webkit-text-fill-color`; `background-clip: text` ignored), and the capture script needs changes for today's old game (`Shop.open` needs a settlement); slot names follow the path rule, so a player's own names need a rule (Q1); Force encounter isn't Dev Mode's; the report of `build.sh` going on after a failed shader isn't confirmed by its probe. No code, no tests run.
  - **GM1 step 3, the icons' outlines and their approval (2026-11-13, assets, tools and a script; on its worker branch `gm1-step3` from `52958e2`):** details in `Docs/Game/Foundation.md`, "How it works", step 3.
    - **Decided:**
      - The user picked the "Engraved" style over the recommended Woodcut (Hatched was the third option), from a sample of six icons in three styles. It is an ink contour; a filled shape's shadow half is solid and its lit half open, as the map's compass rose; an open shape's line is heavier on its shadow side.
      - At stop 2 the user gave ★ and ✸ the heavier lit line, the recommended (b), and approved the set of 28.
      - The manager decided that the icon face draws its code points before any font (◌ is in Lato and STIX; GM1-P10 changed in that point), that the generator is committed, that symbols with two meanings carry over unchanged, and that the smallest uses keep the style.
    - **Files:** `Assets/UI/icons/` holds the 28 SVG outlines (filled paths only, 1/1000 em, y down from the baseline, the `viewBox` the box) and `icons.json` (advance, ascent, descent, line gap, and the font each was measured from). They are written by `Tools/IconSheet/gen/build.py`, which needs Python with shapely and fonttools; `--check` compares the committed files byte for byte.
    - **The sheet:** `Tools/Scripts/make-icon-sheet.sh` draws every icon in Chromium (Tools/PaintReference, inside a cage of its own when cage exists) beside Chromium's glyph. It covers the old game's 83 uses at their sizes, colours and grounds in both themes (`Tools/IconSheet/uses.json`, measured by `old-game-uses.js` in the old game's test client with `--uses`), the uses at 13 px and under enlarged, and every icon at 96 px.
    - **The boxes:** each is the glyph Chromium drew on the reference PC, from the repo's copies of the fonts. Chromium's advance equals the icon's in every use. Ascent and descent are taken as Skia takes them: OS/2 typo metrics when USE_TYPO_METRICS is set, else hhea.
      - The fonts that `TestFonts.SymbolFonts` doesn't list were identified by advance, ink box and pixels: ⇧ ⌄ ◆ ★ Adwaita Sans, ◎ Noto Sans Math, ✸ Adwaita Mono, ♛ Noto Sans Symbols 2.
      - ▲ ▼ come from Liberation Sans Bold through `--font-ui`'s Arial, and ◌ from Liberation Serif through "Georgia, serif"; neither is a fallback.
    - **Found:** the engine's `FontFace` reads hhea metrics while Chromium reads typo metrics when USE_TYPO_METRICS is set (Adwaita Mono's descent 0.285 against 0.215); for step 7, the table carries Chromium's values. ◆ and ★ are also SVG `<text>` on the map's markers. The smallest real uses are 9 px (the battle statuses) and 10 px (the map's ⇧ hints).
    - **Not run:** nothing the solution builds or the tests read changed, so no full runs or mutations were due. The player's real folders are unchanged.
  - **GM1 step 4, the sounds and their approval (2026-11-13, 3738 tests, on its worker branch `gm1-step4` from `52958e2`):** details in `Docs/Game/Foundation.md`, "How it works", step 4, and `Docs/Audio.md`, "The game's sound effects". **The candidates:** three a sound (a, b, c: brighter or duller, shorter or longer, more noise or more tone; for `game-deleted` three images, torn, struck through, crumpled), each an effect patch of the engine's existing nodes (nothing changed in `Engine/Statventure/Audio/`), each voice under 0.3 s, rendered in Chromium's OfflineAudioContext from the effect fixtures' own script at 48 kHz, measured at the first start's effects 60 % (envelope, octave bands, peak, the loudest 100 ms K- and A-weighted) and levelled to the mean of the two at −31.5 dB, `ui-press` −34.5; the user listened through `Tools/Scripts/play-sounds.sh --candidates` (`Tools/PlayTheme --effect`, the public API) and the renders' WAV files. **The user's picks (by ear, 2026-11-13, no changes, the levels as heard):** `ui-press` b, `ui-toggle` c, `ui-open` c, `ui-close` c, `game-saved` a, `game-opened` c, `ui-refused` c, `game-deleted` c. **Made:** the eight sources `Assets/Audio/effects/<name>.json` (the record's exact JSON form); `make-music-data.sh` (GM1-P16's rule: it reruns in about a second, headless, and gives the committed pack back byte for byte) now copies them in as `audio/effects/<name>` and refuses an importer that writes that folder; `audio.pak` 126 entries; a fixture per sound (`AudioFixtures.GameSound`, named as the sound, 48 kHz; the engine plays the patch registered from the pack by name; exact up to two layers, shuffled sums with more; the renders are the ones the user heard); `GameSoundsTests` (the sources, the pack, each registered under its name and over within 0.3 s); `play-sounds.sh [name …] [--volume 0-100] [--candidates <folder>]` final (every effect in the pack with no names; the effects volume, 60 by default). **Brought to the pack's new content** (the manager's leave): `MusicLibraryTests`, `AudioMarksTests` (126), four `EntryListTests` (the game's `audio` folder lists `effects` first), the ten editor screens showing that folder (`Reference/editor-fixtures.json` and 20 goldens captured again headless). **Breaks:** `mutate.py`, 5 (a source and the pack apart, a source not in its JSON form, the pack's effects registered under other names, a layer stopping late, the library reading no effects), all killed; the two scripts' rules by runners of the step's own (`claude-work/gm1/step4/runner/`: `play-sounds.sh` and `--effect` through OpenAL Soft's wave-file writer as the device, nothing heard; `make-music-data.sh` in the headless cage), 22, 21 killed, the survivor the silent warm-up plays (they only move the code's first compile off the first sound heard); the 0.3 s rule by hand (a source and the pack lengthened past it: both checks fail). **Found:** an underrun under load makes OpenAL declick a few samples of a capture (a peak 2 % off); cage's exit code isn't its command's (the step's wrapper passes it on through a file). The full suite passes on the GPU (1 min 55 s) and on lavapipe (2 min 23 s) on the final tree, inside a headless Wayland compositor under the shared lock: 3738 tests (`main`'s 3720 and 18 new), none skipped; the player's real game folder and the Documents folder's top level unchanged. Not checked: the sounds in the game (step 8 wires them), Windows, the cloud (Xvfb).
  - **GM1 step 2, the game program and the real data library in place of the stand-ins; the seams (2026-11-13, 3738 + 29 = 3767 tests, on its worker branch `gm1-step2`, rebased on step 4's `8acdc5a`):** details in `Docs/Game/Foundation.md`, "How it works", step 2. **The probe first (GM1-P4):** a direct reference to the data library and the editor's loader in one process each list the kinds, but whichever uses `stand-in.item` second is refused ("… both named stand-in.item"): the game's tests are a project of their own. **Built:** `Game/Statventure.Game` (the application class `StatFickGame`, `Program`, `GameParts`, `IGameScreen`, `GameOptions`, `SingleInstance`, the window and sound adapters, `Sounds/SoundNames`, and a stub for every part in its folder: `Settings/`, `Session/`, `Random/`, `Mods/`, `Icons/`, `Ui/`, `Screens/{Start,Sheet,Menu,About,Settings,Slots,Picker}`) and `Game/Statventure.Game.Data` (moved from `Samples/`, `StandIn/StandInItem.cs` development-only, the `Saves/SaveGame` stub), a `/Game/` solution folder, files by wildcards; the start sequence and the wiring as "The seams" says (the deviations, each the nearest shape, listed in Foundation.md: static `Load` factories, `WindowState?`, `GameMods.Attach`, the session's result records, `GameCommands`' shape, `IGameScreen`, the About stub showing the engine's credits until step 9, `Session.Leave()` in `Unload`, `--open <screen>` running `open-<screen>`); the window titled "Stat Fick", 1440 × 950 the first time, at least 820 × 600, as the player left it (maximized and full screen put in place at `Load`: the engine's `WindowOptions` have neither; the engine unchanged); logging as `stat-fick`; the command line `--capture [--frames]`, `--capture-splash`, `--about`, `--open`, `--crash`, `--crash-thread` (no usage text, a wrong argument logged and ignored); one instance per per-user folder (an `flock`ed `stat-fick.lock` and a Unix socket in Linux's abstract namespace, a named pipe on Windows, named by the folder's real path's hash; a later start asks the first forward and ends with 0; Wayland's attention request). The sandbox is the engine's test bed (not published, no data library, logging as `statventure-sandbox`); `build.sh`/`build.ps1` publish the game and remove the sandbox's leftovers; `test.sh`/`test.ps1` run both test projects; `mutate.py` takes a mutation's project; `Publish.cs`, `check_packages.py`, the game's listings, `licenses.txt`, `release-text.md` (reworded: "The game is being ported to the Statventure engine: its download holds Stat Fick's own program as far as the port has come, and there is nothing to play yet.") and `end_to_end.py` follow. **GM1-P18:** `env.sh` (`pwd -P`) and `Publish.cs` (`--engine` resolved) make the publish through `/home/…` work (shown on a clone; both off, it fails as M12 step 7 found); the shader repro: `build.sh` ends with exit code 1 at the failed shader, so it is unchanged. **Results:** the game's own tests 29 (`Tests/Statventure.Game.Tests`: the options, the single instance, the start sequence on the stubs in memory, a real run in a hidden window, the sounds' names and `audio.pak` holding their patches); the engine's project gains or loses none (3738 on `main`; nothing moved); The full suite passes on the GPU (the engine's tests 1 min 59 s) and on lavapipe (2 min 18 s), inside a headless Wayland compositor under the shared lock, on the step's commit rebased on `8acdc5a`: 3738 + 29 = 3767 tests, none skipped; the player's real folders unchanged (this machine's game folder, which the user's own runs of 2026-11-12 made, and the Documents folder's top level). The packages at `2026.11.13.1`: the game's Linux archive 42.7 MB (54 files; was 45.1 MB, 72), Windows 38.8 MB (47; was 41.3 MB, 65), on the rebased commit, the editor's unchanged; `check-packages.sh` ok on all four, its self-test 119 breaks, 119 caught (a new rule: the program's own assembly must be in its bundle, found by this step's breaks: a wrong name skipped the version rule); the packaged game headless (`--capture`; a second start on the same per-user folder ended with 0 and the first logged the request); `end-to-end.sh` 157 of 157 on the GPU (91 s) and on lavapipe (96 s); the sandbox's cutscene dump and `--log-visibility` as before (logs `statventure-sandbox-…`); `editor.sh`, the editor's `--game` and the packer on the real library. **Mutations:** the program's rules 100 (`mutate.py`, the game's project): 98 killed, 2 accounted for (the settings peeked and the options passed through the mods can't differ while those parts are stubs); in the first run a hang (the run test then put on a thread of its own with a time limit) and a redundant guard (removed); the scripts' rules 25 of 25 killed (a runner of the step's own with a stand-in `dotnet`); the sound pack test 3 of 3; the packaging for real (the sandbox packaged, the old release text, the check's assembly) 3 killed, the last after the new rule; the flow's changed expectations 5 of 5; nothing written to the player's real folders. **Not checked:** Windows (the named pipe, `build.ps1`, `test.ps1`, `editor.ps1`), the single instance and the window's states on a real desktop.
  - **GM1 step 5, saves, settings and the randomness service (2026-11-13, 3739 + 200 = 3939 tests, on its worker branch `gm1-step5` from `a7390ad`):** details in `Docs/Game/Foundation.md`, "How it works", step 5. **Decided on the way:** the user's Q25 ("Start new" on a slot whose save and backup both can't be read names the new character by the slot's file name; not the recommendation, a prompt) and Q26 (the editor's New entry leaves the save out; recommended), asked by the manager the same day and recorded in Foundation.md and `Docs/Game-Plan.md`; the manager's readings (a damaged slot with a readable backup carries the backup's name, still damaged; a refused character file's words) and leaves (`GameLookupTests`' kinds count, the engine's + 2; the mark and `NewKinds()` for Q26). **Built:** the record `save.game` v1 (`Game/Statventure.Game.Data/Saves/SaveGame.cs`: `name` with its help and its check, not empty once trimmed, at most 80 characters, no control characters; `[NotAPackKind]`, a new engine mark in `Records/RecordMarks.cs` read as `RecordShape.IsPackKind`, which the editor's `NewKinds()` now leaves out), its layout signature and version-1 fixture committed with a layout guard of the library's own in the game's tests; `GameSettings` (`settings.json` v1 through the engine's `Settings`: the eleven keys with their defaults, wrong types and out-of-range values defaulted and logged, a key written only when its value changes and `Changed` then only, the setters refusing what can't be kept, a set window held within 820 × 600 and 16384 × 16384, `Peek` reading by the same rules and writing nothing); `GameSession` (slots named from the characters' names by `SlotNames`, the slot list with names and damage, `NextDefaultName`, New, Open with the damaged-save question's facts, UseBackup, StartNew, Delete, Change, Leave, Save and Load Character with Q23's words, `ContinueSlot`, `lastCharacter`); `GameRandom` (`xoshiro256**` seeded through SplitMix64, the top 53 bits, against rand_xoshiro's published reference outputs; `FromSystem`; `ScriptedRandom`). **Found:** the engine's `Settings` can't make a key absent again and logs a stored null at every start ("Small tasks left from earlier milestones"; the game clears `lastCharacter` in memory only meanwhile); the editor's Import and Duplicate take a `save.game` like any kind (told to the manager, nothing changed). **Results:** the game's tests 200 (29 before: the record and the library's layout guard 16, the settings 66, the naming rule 41, the session 40, the randomness 8), the engine's 3739 (one new, the New entry list leaving a marked kind out; `GameLookupTests`' count of the library's kinds changed); the full suite passes on the GPU (the engine's tests 1 min 57 s) and on lavapipe (2 min 12 s), inside a headless Wayland compositor under the shared lock: 3739 + 200 = 3939 tests, none skipped; the editor's screens unchanged; the player's real folders unchanged. **Mutations:** 169 (`mutate.py`, both projects; the randomness service 32, the save 13, the mark 3, the settings 58, the session 46, the naming rule 17): 166 killed, 3 that can't differ (two checks `Peek` keeps as the engine's `Settings` has them, which `System.Text.Json` already makes; a canonical decomposition's second part, never a letter or digit); nothing written to the player's real folders. **Not checked:** Windows (slot names on a case-insensitive file system).
  - **GM1 step 1a, today's stylesheet in the engine and in `ui.pak` (2026-11-13, 3870 + 200 = 4070 tests, on its worker branch `gm1-step1a`, rebased on step 5's `41df6e1`):** details in `Docs/Game/Foundation.md`, "How it works", step 1a. **The three rules, from Blink 152's source:** `@property` (`CssPropertyRule`; `PropertyRegistration` validates as `ConsumePropertyRule`, the descriptor parser and `ConvertSyntax`/`ConvertInherits`/`ConvertInitial` do, with `SyntaxDefinition` a port of `CSSSyntaxStringParser`; `<color>` registered, its computed value the tokens of Chromium's serialization; the registry over the sheets, a later valid rule winning; the cascade's keywords, the non-inherited reset, invalid at computed-value time giving the unset value; keyframes and transitions as `CSSColorInterpolationType` and `CSSDefaultInterpolationType`, the animated values applied by computing the style again, `Tick` queueing those restyles; compiling refuses a rule Chromium ignores, another syntax and one inside `@media`; the record `ui.stylesheet` 2 with `ui.property-rule` 1, version 1 frozen with its upgrade), `-webkit-text-fill-color` (inherited, `currentcolor` kept; glyphs, the unselected glyphs beside a selection, controls' text; a decoration's `currentcolor` the fill) and `background-clip` (per layer with the `-webkit-` alias and the `background` shorthand; a layer clipped to text painted as `PaintFillLayerTextFillBox` does, through `PaintTarget.PushTextClipLayer` and `PushTextMask`, the mask the box's text in black from `UiPainter.PaintTextClip`, composited with a new `BlendMode.DestinationIn` in `Graphics/PipelineCache.cs`, the manager's leave; the view's background always the border box). **Found and ported:** a text's y is rounded against its parent inline box's offset when that box has a fragment (`ComputeBoxGeometry`; `UiPainter.ParentTop`), which the background-clip fixture showed at 1.65 (1070 px, 0.22 %). **Fixtures:** five in their own list, `Reference/stylesheet-rule-fixtures.json`, captured headless at 1 and 1.65 with `Tools/PaintReference` (which gained `trigger`, `computed` and a field's and the page's selections): property-rule 0/0, text-fill-color 49/165, background-clip-text 229/606, the view 0/0, text-parent-rounding 0/0 (differing pixels at 1 and 1.65); computed values against `getComputedStyle`; two engine-only checks (an outside marker's text in the mask; a text clip makes nothing known opaque). **The stylesheet:** `Assets/UI/styles/game.css` (today's sheet, font paths as data paths) compiled with no problems into `ui/styles/game` by `make-ui-pack.sh`; `ui.pak` 998,882 → 1,082,802 bytes, reproducible; the record 1,980,754 bytes (83,844 stored), 3159 rules, 245 `@keyframes`, 1 `@property`; loading it about 0.2 s (Debug). **Brought to the new entry:** four `EntryListTests` and twelve editor screens (their markup and 24 goldens captured again headless). **Breaks:** `mutate.py` 146 on the final tree, 144 killed, 2 that can't differ (a colour with no alpha left; an obscuring border's dest), the first runs' survivors closed with tests and fixture cases; `make-ui-pack.sh`'s 3 by a runner of the step's own, killed; nothing written to the player's real folders. **Found for later:** a field's text 1 px low at 1 when its line-height is under the font's (1b); an outside list marker placed closer to its text than Chromium; opacity on an inline box not applied (no stacking context). The full suite passes on the GPU (the engine's tests 2 min 30 s) and on lavapipe (2 min 48 s) inside a headless Wayland compositor under the shared lock: 3870 + 200 = 4070 tests (`main`'s 3739 + 200 and 131 new in the engine's project), none skipped (the first lavapipe run had one failure outside the step, `Audio/ScheduledSoundTests.TheClockStandsStillWhileTheSoundIsPaused` (passing alone and in the run made again; the likely cause is the test's sink, which stops taking buffers after 200 and isn't reset by a pause: when the audio thread writes 200 before the pause is taken, under load, nothing renders after the resume)); the player's real game folder and the Documents folder's top level unchanged. Not checked: Windows, the cloud (Xvfb), the game's screens with the sheet (step 8 loads it).
  - **GM1 step 6, the mod check at start (2026-11-13 and 2026-11-14, 3920 + 217 = 4137 tests, on its worker branch `gm1-step6` rebased on `eec6576`):** details in `Docs/Game/Foundation.md`, "How it works", step 6 (and `Docs/Editor.md`, "GM1 step 6"; `Docs/Assets.md`, "The mod check and the mods' filter"). **The shared check** `Engine/Statventure/Packs/ModCheck.cs` (GM1-P13; the user's Q4: broken is what the editor refuses to save): `ModCheck.Check(file, game, kinds)` checks a mod alone over the game's mounts, in stages each ending the check: the pack opens (one problem, the editor's Open's words); every entry reads, every record a kind known at a version read (`ModCheck.Read`, the editor's reasons); every record the data with the mod shows, the mod's and the game's, checked as the editor's form shows it (its own check, then what the data and the references add, the first at each path), then the game's music loading while no music record has a problem (G5); `mod/info`, when there, a `mod.info` that reads; problems "entry: problem" in path order, the data's last, never an exception. **The editor moved onto it:** `ReadEntry`, `EntryChecks`' own and cross-entry checks, Save's and Save As's checks call the shared pieces (`Read`, `Problems`, `PathRules`, `FirstPerPath`, `CheckRecords`, `Music`); one rule is new to it, the shared check's: a `mod/info` that isn't a `mod.info` (a record of another kind: its own problem; a file: Save and Save As refused); no editor test or screen changed; `ModCheckAgreementTests` opens 25 mods in the editor and checks them as the game does, one for one. **The hook:** `ApplicationOptions.ModFilter` (`ModFilter`: the mods found and the mounts below → the mods to mount) given to the mods folder's `Mount.Mods(folder, filter)`, asked at every mount, the accepted mods mounting in their order with their `[Data] mod` line; without it every mod mounts as before; `VirtualFileSystem.Load(RecordTypes, path)`. **`GameMods`** fills step 2's seam: `ApplyTo` sets the filter with the start's switches (a mod switched off neither checked nor mounted), `Entries` (named from `mod/info`, else the file's name; loaded, off or left out with the first problem and how many more; `SwitchedSinceStart`), `LeftOut`, `Switch` (kept through `GameSettings.SetModOn`); the log `[Mods] <file>: loaded (<name> <version> by <author>)`, `: off`, `: left out: <problem> (and n more)`. `InternalsVisibleTo("Statventure.Game.Tests")` in the engine's project; step 2's `StartSequenceTests` compares the options with the filter in them. **The start time** (Release, the built game started headless on scratch per-user folders, against `a7390ad` built the same way, 9 starts each, medians): +8 ms with no mods, +73 ms with one small mod (its check about 130 ms, the later music loading faster), +232 ms with five, +111 ms with one of 2,056 entries; all before the window opens; the user kept the full check on these (Q27, 2026-11-14). **Measured again on step 1a's packs** (the game's stylesheet in `ui.pak` checked with every mod, against `eec6576`): +494 ms, +1,440 ms and +515 ms; gone to the manager. **The user's Q28 (2026-11-14), built here:** the editor's Import refuses a record of a kind marked `[NotAPackKind]` (the save): "Ser Alrik.json can't be imported: a save game (save.game) isn't something a mod can hold." (before, it imported it as a `save.game` entry); the shared check and the packer unchanged. **Results:** the engine's project 50 new (`Packs/ModCheckTests` 16, `Packs/ModFilterTests` 4, `Editor/Checks/ModCheckAgreementTests` 28, `Editor/Import/ImportNotAPackKindTests` 2), the game's 17 (`Mods/GameModsTests.cs`, in the root namespace); the full suite passes on the GPU (2 min 28 s) and on lavapipe (2 min 51 s) on the step rebased on `eec6576`, inside a headless Wayland compositor under the shared lock: 3920 + 217 = 4137 tests (`main`'s 3870 + 200 and 50 + 17 new), none skipped, `editor-fixtures.json` unchanged; `end-to-end.sh --publish` 157 of 157 on the GPU and on lavapipe (the editor's mod checked and mounted, `[Mods] ember-rite.pak: loaded (Ember Rite 1.0 by Vatrix)`), no expectation changed. **Mutations:** 91 (88 killed, 2 that can't differ: the mod's entries read again from the data, a cache; a game file read as a record, which the catch makes null too; 1 that didn't build, rewritten, survived as a gap and killed by a new test), then 36 after the rebase on step 5 (all killed) and Q28's 5 (all killed); nothing written to the player's real folders. Not checked: Windows; a cold disk's start time.
  - **The flaky audio test (2026-11-14, 3920 + 217 = 4137 tests, on its worker branch `gm1-audio-test`, rebased on step 6's `46fc451`):** `Audio/ScheduledSoundTests.TheClockStandsStillWhileTheSoundIsPaused` failed once in GM1 step 1a's first lavapipe run. **The cause, in the test:** its sink stopped taking buffers after 201 (and refused them while paused); under load the audio thread could write all 201 before the test's pause was taken, and after the resume nothing rendered, so the 10 s wait for the clock failed. **Shown on purpose** (a probe, removed): with the pause taken 500 ms late the sink held 201 and the clock didn't move in 3 s after the resume; with the count lowered to 12, the same with no delay; normally 28 were written at the pause. **Also found:** with that sink the audio thread rendering on while paused went unnoticed (`mutate.py` on `main`'s test: SURVIVED), since the sink refused buffers while paused. **The fix (the test only; `Engine/Statventure/Audio/` unchanged):** the sink takes a buffer at most every millisecond, paused or not, and never fills up; the test also checks that nothing is written while paused. **Breaks** (`mutate.py`, `claude-work/gm1/audio-test/`): the engine's pause, 4 (the audio thread rendering on while paused, the pause never requested, the resume never taking, the output not told), and the test's own guard, 2 (the sink never taking a buffer; the sink full when the test pauses, the old cap at the test's 10), all 6 killed. The race forced on the fixed test (the pause taken 500 ms late) passes. **The other test outputs:** `AudibilityTests.Sink` is paced with no cap; `OutputTests.RecordingOutput`'s cap in `PausingFreezesTheGraphAndResumingGoesOn` is 100,000 buffers (about nine minutes of a theme), which the thread can't render before that test pauses after 20. **Also in this commit:** three engine findings of GM1 step 1a in "Small tasks left from earlier milestones" (a field's text with a short line-height, outside list markers, opacity on an inline box). The full suite passes on the GPU (the engine's tests 2 min 36 s) and twice on lavapipe (3 min 6 s and 3 min 20 s; no extra load beyond the suite itself, the race being forced on purpose instead) on the commit rebased on `46fc451`, inside a headless Wayland compositor under the shared lock: 3920 + 217 = 4137 tests, as on `main` (the test changed, none added), none skipped; the player's real game folder and the Documents folder's top level unchanged.
  - **GM1 step 7, the icons in the engine (2026-11-14, 3984 + 223 = 4207 tests, on its worker branch `gm1-step7`, rebased on `714be21`):** details in `Docs/Game/Foundation.md`, "How it works", step 7 (and `Docs/Compositing-Port.md` on the LCD verdict). **The icon face** (`Text/IconFace.cs`): `IconGlyph(CodePoint, Outline, Advance, Ascent, Descent, LineGap)` (the outline SVG path data in 1/1000 em, y down from the baseline, nonzero; the box in em), `FontLibrary.AddIcons(icons)`, after which `ResolveFor` takes an icon's character before any font (◌ too, which Lato and STIX have: the manager's change of GM1-P10). An icon face is a `FontFace` with no file (`IsIconFace`, `IconOf`): HarfBuzz font functions of its own, one face per box (a font's icons in one run) and per parent font, whose space it takes (Blink shapes a space in the primary font; the engine keeps it in the run before it: "↻ Refresh file"). No synthetic bold or oblique. **Its numbers:** the advance the box's times the size through the font path's truncations (0.01 px, 26.6) to 1/65536 px; the ascent, descent and line gap the box's at the size, rounded as a font's (the Linux subpixel rule too). **Its line metrics:** the canvas layout takes an icon run's whole box; the UI's `InlineLayout` (unchanged) takes a fallback run's ascent into a `line-height: normal` line but not its descent or line gap, which Blink unites in (`AccumulateUsedFonts`): every icon but ▲ ▼ is deeper than Lato, so such a line is shallower than Chromium's; no captured line meets it (an engine finding for `UI/Layout/`). **The drawing** (`Canvas/CanvasText.cs`): an icon face's run is filled by the path fill (nonzero) in the run's colour at its size where its glyph lands (the baseline on a pixel, the pen on a quarter pixel; exact under a rotation), grayscale with no mask gamma whatever the chunk's LCD verdict (Chromium's inline SVG path is the reference); recorded as text by the painter, so it takes part in the layerization as the fallback glyph did; the outline kept in em because the path cache keeps a transform's linear part to 1/1000. Nothing in `UI/` changed: fill colour, selection, the `background-clip: text` mask, shadows, opacity, transforms and ink-skipping decorations reach it as they reach glyphs. **The game:** `Game/Statventure.Game/Icons/GameIconTable.cs` is generated from `Assets/UI/icons/` by the game's tests (`STATVENTURE_ICON_TABLE=write`) and checked against the files; `GameIcons.AddTo(fonts)` once per library; the seam's `GameIcon` gained `LineGap`. **Checks:** `Ui/IconReferenceTests` (Chromium filling the same outlines as inline SVG where the engine's glyphs land: the old game's 83 uses, the 28 at 96 px, the rules; 1 and 1.65; the inline SVG fixture's limits, 60 levels and 0.2 %: no pixel past 60, worst 53; `Tools/Scripts/make-icon-references.sh`, `Reference/icon-fixtures.json`), `Ui/IconLayoutTests` (the 11 captured states at 1 and 1.65 laid out box for box with the icons in place of Chromium's fallback fonts), `Text/IconFaceTests`, `Canvas/IconDrawingTests`, the game's `GameIconTableTests` and `GameIconsTests`: 64 + 6 new tests. **Breaks** (`mutate.py`, `claude-work/gm1/step7/`): 48 rules (the place before the fonts, the faces, the space, each metric, the outline, the fill rule, the colour, the place and size, LCD, the painter's rules shown on the run, `AddTo`, the table and its making): 45 killed; forgetting the resolved when icons are added can't differ (the icons are asked before the caches: the call removed); two gaps closed (the 0.01 px truncation at 19.8 px, a pen on an eighth) and killed; the standing 47 all killed. **Also found:** Chromium scrolls a page where a transformed box reaches past it, the engine doesn't; ◆ ★ on the map are SVG `<text>`, left to GM4. The full suite passes on the GPU (the engine's tests 2 min 30 s) and on lavapipe (3 min 20 s) inside a headless Wayland compositor under the shared lock: 3984 + 223 = 4207 tests (`main`'s 3920 + 217 and 62 + 6 new), none skipped; the player's real game folder and the Documents folder's top level unchanged.
  - **GM1 step 1b, the recapture (2026-11-14, 4010 + 223 = 4233 tests, on its worker branch `gm1-step1b`, on `f22f048`):** details in `Docs/Game/Foundation.md`, "How it works", step 1b (what changed in each picture there too), and `Docs/Compositing-Port.md`, "The recapture". **The captures** from today's old game (frozen), all inside a headless cage: the 11 states at 1 and 1.65 (`Golden/game-*.png`, `game-ui.json.gz`, `game-ui@1.65.json.gz`) and the layer traces (`Reference/scaled/game-layers@1.json` at a 1440 × 950 output, since cage maximises the window; `@1.65` at 2400 × 2400); `Data/Game/styles.css` is `old-game/styles.css` byte for byte (3159 rules, 2941 before); `game-capture.js` drops `startEncounter`'s third argument (now the guild objective) and waits for the map's charting (`#map-charting` hidden), the shop unchanged (the hero starts in Alderkeep); the three capture scripts' comments corrected. **The first run on them:** 44 of 915 UI tests failed (layout 22: the equipment slots and combat's text nodes; compositing 20: the height that follows; the sheet's rule count). **Two rules, from Blink 152:** a comment is a node (`UiComment`: no box, the text either side two nodes; the tokenizer's comment, bogus-comment and DOCTYPE forms; serialized; ignored by `:empty`, the structural selectors and `textContent`; no restyle or layout when one comes or goes); a zero percentage stays a percentage (`Length` carries it: `0%` was `0px`, so `flex: 1`'s basis in a column flexbox of indefinite height was a definite 0 and the item took its min-height, where Blink's percentage basis against an indefinite size is the content's; `FlexLayout`'s definiteness was Blink's already). This closes the known item from M12 step 6 (`Docs/Packaging.md`, Status). **Tests:** `Ui/CommentNodeTests` 16, `Ui/FlexDefinitenessReferenceTests` 7 (three fixtures of their own, `Ui/FlexDefiniteFixtures.cs`, measured in Chromium with `Tools/PaintReference --measure=layout` at 1 and 1.65, every element within 0.02 px), `Ui/ZeroPercentTests` 3; `IncrementalUpdateTests` copy comments; every game-screen test passes at its limits (layout, layers, paint, hits, incremental, computed styles; step 7's `IconLayoutTests` too); nothing masked further; no existing reference moved; nothing held. **Not ported:** a `calc()` whose percentages come to 0 is read as no percentage (none in the game's sheet). **Breaks:** `mutate.py`, 21 (the comment rules 11, the zero percentage 10), all killed; nothing written to the player's real folders. **Found for the manager:** the engine has no `float` (floated boxes stack); `EditorFixtures.Write` would throw on a comment (the editor's markup has none). The full suite passes on the GPU (the engine's tests 2 min 31 s) and on lavapipe (2 min 59 s) inside a headless Wayland compositor under the shared lock: 4010 + 223 = 4233 tests (`main`'s 3984 + 223 and 26 new), none skipped; the player's real game folder and the Documents folder's top level unchanged. Not checked: Windows, the cloud (Xvfb).
  - **GM1 step 6b, the mod check's cost at start (2026-11-14, 4019 + 223 = 4242 tests, on its worker branch `gm1-step6b`, rebased on `cde21a4`):** details in `Docs/Game/Foundation.md`, "How it works", step 6b (and `Docs/Editor.md`, "GM1 step 6b"; `Docs/Assets.md`, "The mod check and the mods' filter"). The manager's job after the user's Q27 and step 1a's stylesheet: the full check kept, made cheaper only where no result can change. **The rule:** a record's check is a function of its value and of what it asks the data and the lookup, so a game record checked once over the game's data alone, with what it asked recorded, has the same problems under a mod that holds none of those paths and none below a folder it listed (and when it didn't ask for the mounts). **Built:** `Packs/DataReads.cs` (recording the questions on the flow that runs a check: the paths, the folders listed, the mounts, whether the check asked for its data or its lookup; `Touches`, `UsedTheData`), a note in each of the file system's questions, `ModCheck.KindLookup` noting the kinds asked about; **the hook in `Records/`** (the manager's leave for a small recording hook): `CheckContext.Data` and `References` note that they were asked for, `CheckContext.Lookup` (internal) gives the lookup without that, and `RecordChecks`' marks resolve references through it; `Packs/ModChecker.cs` (several mods over the same game, each report exactly `ModCheck.Check`'s: the game's records read and checked alone once, each checked with the game's data once and again with a mod only when the mod touches what it asked, the music's loading the same, a record whose check didn't use the data walked once), used by `GameMods.Filter`, one per mount; the editor's checks across entries take the game's side the same way (`EntryChecks.GameSideShortcut`). **The start time** (Release, on `cde21a4`, six builds from exports, 9 starts each, medians): with the check +359 ms with one small mod, +386 ms with five, +385 ms with one of 2,056 entries (the plain check on the same tree +501, +1,666, +508 ms); each way alone saves nothing for the first mod, all three together −142 ms for it; each further mod about 9 ms. The rest of the first mod's cost is mostly `RecordChecks` walking the stylesheet's nested records, a change in `Records/` proposed to the manager. **The editor:** the checks after an edit (and Save's check) about 9 ms instead of 108 ms for a small mod; the first Save and Save As unchanged. **Tests:** 9 new (`Packs/ModCheckerTests` 5, `Editor/Checks/EntryChecksGameSideTests` 4; the variant kinds in `Packs/DataCheckVariants.cs`), the plain and the fast checks compared problem for problem over 27 mods on three games and over sessions' changes. **Breaks:** `mutate.py` 46 (34 killed; the gaps closed: each file-system question on a path of its own, nested recordings, the mounts touched by a mod with no entries, which was wrong in the code and fixed, the fallback for a game that can't be mounted reached), then 46 on the rebased tree, 43 killed, one closed by a test (killed on the rerun), 2 that can't differ. **Found:** the editor's `EditedData` returns the data mounted before on its third read after entries that can't be mounted together (step 13's; for the manager). The full suite passes on the GPU (the engine's tests 2 min 47 s) and on lavapipe (3 min 8 s) inside a headless Wayland compositor under the shared lock: 4019 + 223 = 4242 tests (`main`'s 4010 + 223 and 9 new), none skipped, `editor-fixtures.json` unchanged; `end-to-end.sh --publish` 157 of 157 on the GPU and on lavapipe (the editor's mod checked and mounted), no expectation changed; the player's real game folder and the Documents folder's top level unchanged. Not checked: Windows, the cloud (Xvfb).
  - **The top layer's LCD text: an iframe, not the engine (2026-11-14, 4036 + 223 = 4259 tests, on its worker branch `gm1-lcd-top-layer` rebased on `cc65fcb`; the user's Q31 ordered it as an engine task):** GM1 step 8's tooltip (`sv-tooltip` in `sv-top-layer`: an opaque leather gradient, a 2 px radius, a deep shadow, Lato) was drawn with grayscale text by the engine and LCD in its Chromium fixture. **Found first (`claude-work/gm1/lcd/`, a probe recording Chromium 152's cc layers for the same markup as a page's own main frame and in `Tools/PaintReference`'s iframe):** in the main frame Chromium too makes `SV-TOP-LAYER` a layer of its own, not opaque, its LCD text refused (`background-color-not-opaque`) at 1 and 1.65, as the engine does; in the iframe everything merges into one opaque layer with LCD text. Chromium against itself, main frame against iframe: 2,777 pixels past 12 levels at 1 (0.58 %) and 5,234 at 1.65 (0.40 %), where step 8 measured 2,830 and 5,515 between the engine and its fixture. **The rule, from the source:** `CompositingReasonFinder::RequiresCompositingForRootScroller` gives `kRootScroller` only to the global root scroller (the main frame's LayoutView), and `kFixedPosition` comes only with a frame that overflows; so in the main frame the fixed box sits outside the composited scroll translation's boundary, can't merge into the page's layer, overlaps it and is a layer whose own verdict is cc's `ComputeLCDTextDisallowedReason` (the radius's rounded clip, the shadow's save, clip and restore, and the gradient drawn as a pattern at the box's fractional height each end the tooltip's opaque analysis); in a non-overflowing iframe nothing is directly composited and it merges. The engine models every document as a main frame and is right for the game (the manager's decision, (a): no engine change). **What changed:** `Tools/PaintReference` takes `mainFrame: true` (the fixture's page the own document of a `WebContentsView` of its size; everything else the same; a fixture without it captured as before: the `stylesheet-rule` and `chunk-text` lists recaptured byte for byte, rectangles and computed values too); `Ui/TopLayerReferenceTests` with `Reference/top-layer-fixtures.json`, main-frame, at 1 and 1.65: the tooltip in the top layer over a page, two lines and one (8 and 48 pixels past 12 levels, limits 230 and 627; the iframe capture of the same markup, recorded only: 3,385 and 6,564), and the variations that decide its verdict, one box each: neither radius nor shadow (LCD; 0 and 0), the radius alone, its box of whole pixels so that its gradient is one tile (4 and 24), the shadow alone (0 and 0); each fixture's layers as the main frame's trace has them (Chromium's verdicts probed for all four at both scales; with two boxes even the plain one is grayscale in both, a layer having one rect known to be opaque); `Docs/Compositing-Port.md`, "The iframe and the main frame". **The older LCD findings** ("Small tasks left from earlier milestones"): none is the iframe's effect (the editor's screens and the scenes rebuilt composite the same in both); the status line's cause found (the form pane's composited layer, enclosed to whole pixels, reaches the status line's top: an overlap test to compare with Blink's); the form rows' stacking context: Chromium keeps LCD with it; the composited box's rebuilt scene doesn't reproduce its case; the editor dialog not captured. Also the three bullets for GM1 step 7's findings. **Breaks** (`mutate.py`): 11 rules the new tests rest on, the engine's code unchanged by this task (the root scroller, the fixed box's transform node, the merge's compositing boundary and its property states, the overlap, a layer's text taken as on an opaque background, the rounded clip and the shadow ending the opaque analysis, a chunk's text on its opaque rect, the top layer's fixed position and z-index): 7 killed (the shadow, the rounded clip, the merge's states and the chunk's text after the variations were added; the radius alone has a box of whole pixels, since at the tooltip's own height its gradient is a pattern, not known to be opaque either, as in Blink's `DrawTiledBackground`); 4 can't differ here, each a second guard over a rule that still holds: without `kRootScroller` the view's scrolling is composited anyway (always user-scrollable in the engine), so the top layer stays apart; without its fixed transform node the top layer is still outside the scroll translation; a merge across the boundary is still refused by the scroll translation's coverage check; without its z-index the top layer, the root's last child, still has nothing above it. Step 8 captures its game-screen fixtures in main-frame mode and lifts its hold once this is merged. The full suite passes on the GPU (the engine's tests 2 min 55 s) and on lavapipe (3 min 11 s) inside a headless Wayland compositor under the shared lock: 4036 + 223 = 4259 tests (`main`'s 4019 + 223 and 17 new), none skipped; the player's real game folder and the Documents folder's top level unchanged.
  - **GM1 step 6c, the checks' walk passes by what can't report; the data as edited after a refused mount (2026-11-14, 4040 + 223 = 4263 tests, on its worker branch `gm1-step6c`, on `96164e7`):** details in `Docs/Game/Foundation.md`, "How it works", step 6c (and `Docs/Editor.md`, "GM1 step 6c"). The manager's job after 6b. **The walk** (`Records/RecordChecks.cs`, with `RecordShape.ChecksAnything` and `IsClosed` and `ValueShape.ChecksBelow`, the leave for `Records/`; no layout or signature changed): a record whose type can't report anything (no check of its own or a union's, no limits, choices or references, and no record it may hold that can, at any depth, through nullables, lists, maps and pairs, recursive types included; found once per type) isn't walked, and a field whose records are of a closed type (a sealed plain record) that can't isn't walked into; unions and types that aren't sealed are open, so each value's own type decides; a type the shapes can't read counts as one that can, so the walk throws as before. The walk into everything is kept as the tests' reference (`RecordChecks.CheckEveryRecord`). The game's stylesheet is now checked by its own rules alone. **The start time** (Release, on `96164e7`, four builds from exports, 9 starts each, medians): +259 ms with one small mod, +303 ms with five, +296 ms with one of 2,056 entries (6b's +356, +406, +395 ms; the plain check's +498, +1,669, +527 ms). **What is left of the first mod's cost** (a probe, the parts timed apart): the game's records read about 110 ms (the stylesheet 74), the stylesheet's own rules about 172 ms, the other records' checks up to 48 ms, the music 13 ms, the packs' mount 10 ms; about 185 ms of it the code's first run. **Exact cuts named, not built:** the game's side kept between starts or made with the packs, keyed by their hashes (about 300 ms of the first mod's cost); ahead-of-time publishing (the code's first run); once step 8 reads the stylesheet at the start, one reading for both (about 110 ms). **The editor's `EditedData`** (`Tools/Editor/Session/EditorSession.EditedData.cs`): after entries that can't be mounted together, the early return for entries that failed before now puts the mount's entries back as the failed mount does; before, the third read gave the data mounted before them with no problem, and then the checks across entries lost the data's problem after an edit elsewhere and Save stopped refusing. **Tests:** 4 new (`Records/RecordChecksPruningTests` 3: every committed record by both walks, alone and with the data and a lookup; shapes of the tests' own with checks only deep down, `Records/PruningVariants.cs`; a mark that doesn't fit below; `Editor/Preview/EditedDataTests` 1). **Breaks:** `mutate.py` 19, all killed; nothing written to the player's real folders. The full suite passes on the GPU (the engine's tests 2 min 42 s) and on lavapipe (3 min 18 s) inside a headless Wayland compositor under the shared lock: 4040 + 223 = 4263 tests (`main`'s 4036 + 223 and 4 new), none skipped, `editor-fixtures.json` unchanged; `end-to-end.sh --publish` 157 of 157 on the GPU and on lavapipe, no expectation changed; the player's real game folder and the Documents folder's top level unchanged. Not checked: Windows, the cloud (Xvfb).
  - **GM1 step 8, the game's document, windows, dialogs and commands (2026-11-14, 4047 + 300 = 4347 tests, on its worker branch `gm1-step8` rebased on `8077dfa`):** details in `Docs/Game/Foundation.md`, "How it works", step 8. **The user:** the dialogs' and controls' looks approved as captured (both themes); Q29 (the confirm's focus on its action), Q30 (plain Ctrl+= zooms in beside Ctrl+Plus), Q31 (the tooltip's grayscale text fixed as an engine task of its own, its comparison held until then; that task found the engine right: in a main frame Chromium draws that text grayscale too, only the harness's srcdoc iframe drew it in LCD, so the game's screens are captured as the main frame and nothing is held). **The document** (`Game/Statventure.Game/Ui/GameUi.cs`): `ui/styles/game`, `document`, `dialogs`, `controls` from `ui.pak`, then the screens' (`UseStylesheet`); the sheets' fonts, `serif` STIX and `sans-serif` Lato, each the other's fallback, no system font, `GameIcons.AddTo`; `html.dark-mode` and the page zoom following the settings. **The window manager** (`GameWindows`) as the old `.modal-layer`s: `body.modal-open`, the focus moved to the element asked for, else `.modal-close`, else the first control, Tab kept among the window's controls (the old settings window's trap, and into it from outside), Escape closing the topmost (or its own Escape) else `open-menu`, the focus given back, `ui-open` and `ui-close`. **The commands and keys** (`GameCommands`, `KeyChord`, `MenuRoles`): the part's `fullscreen`, `zoom-in`, `zoom-out`, `zoom-reset`, `open-game-folder`, `quit`; Ctrl+S, Ctrl+O, the roles' keys as Electron 44.5.0 gives them (read from `menu-item-roles.ts`, `accelerator_util.cc`, `keyboard_util.cc`, saved in `reference-src/electron-44.5.0/`: Actual Size Ctrl+0, Zoom In Ctrl+Plus = Ctrl+Shift+=, Zoom Out Ctrl+-, Toggle Full Screen F11, Quit Ctrl+Q on Linux, "Exit" with no keys on Windows), plain Ctrl+=, no Reload; a key matched exactly, after the page's listeners. **The zoom's range** Electron's own (the manager): half steps clamped at Blink's 25 % and 500 % (`page_zoom.cc`; `GameSettings.MinZoom` 0.25, `MaxZoom` 5, `IsZoomLevel` taking the steps back from a clamped end). **The dialogs** (`GameDialogs`) in the old alert dialogs' markup; `dialogs.css`, `controls.css` (the leather tooltip, the parchment list, the leather bubble with a blood stripe) and `document.css` (the page filling the window). **The sounds:** one per action, the one that says most. **Found:** Electron 44 makes `window.prompt` throw, so the old game's five prompts never showed in the desktop game; the engine's select list zoomed its font twice (fixed: `UiInput.Select.cs` writes the specified size; `Tests/Statventure.Tests/Ui/UiSelectListZoomTests`, 4); the engine's glyf cache (`Text/Skia/SkiaGlyphs.cs`) keyed by the FreeType face's address, which FreeType gives a later face once one is freed, so a CFF face could take a freed TrueType face's answer and be autohinted (a game screen flaked, 87 or 1,609 pixels; fixed: keyed by `FontFace.Id`; `Tests/Statventure.Tests/Text/GlyfCacheTests`, 3, the address reuse made certain by a FreeType memory of the test's own that gives a freed block to the next request of its size); seven of step 5's tests raced the storage writer (an earlier save expected as the backup with no wait, a hand write while a write was pending; fixed in the tests, shown by forcing the order, `claude-work/gm1/step8/force-order.py`). **GM1-P17:** `Reference/game-screen-fixtures.json` written by the game's tests (`Ui/GameScreenFixtures.cs`), `Tools/Scripts/make-game-screen-references.sh` (one Chromium run per fixture and scale), `Golden/game-screen-*.png` (13 fixtures, 26 goldens, captured as the main frame, `mainFrame: true`, PaintReference's main-frame mode: every one within the unchanged limits, the tooltips 4 pixels at 1 and 21 and 22 at 1.65), `Tools/PaintReference` with four additive fields (`htmlClass`, `bodyClass`, `bodyStyle`, `gameFonts`), the icons' boxes masked. **`ui.pak`** 11 entries; the editor unchanged (`ui/styles` collapsed). **Results:** the full suite twice on the GPU and twice on lavapipe (4047 + 299 = 4346 each, none skipped, nothing else running), then step 2's About stub given one rule after `end-to-end.sh --publish` found the port's sheets reaching its credits' headings (the flow's credits expectation unchanged; `StartSequenceTests` one more, 4347), a run of what it reaches on both drivers, and `end-to-end.sh --publish` 157 of 157 on the GPU and on lavapipe; mutations: the code's 123 all killed (and all again without the screens), the sheets' 6, the fixtures' 2, the glyf cache's 1, the About rule's 4 killed, the script's and PaintReference's 4 of 8 (the other 4 can't show in step 8's screens; the fields checked directly), step 5's 119 of the session and settings run again as before (113 killed, its 2 survivors, 4 no longer applying); the player's real folders unchanged.
  - **GM1 step 10, the settings screen with the mod list, the slot list, the damaged-save question, the file picker (2026-11-14, 4047 + 406 = 4453 tests, on its worker branch `gm1-step10` on `acffb2a`):** details in `Docs/Game/Foundation.md`, "How it works", step 10. **The user:** the looks and wordings approved as captured (28 captures, both themes); Q27's second answer, "Accept it" (the mod check's cost as it is: +259, +303 and +296 ms; the ideas left for later: ready-to-run publishing at GM18, the game sharing the check's reading of its stylesheet); Q34 (step 9's finding: at 1.65 the engine lays boxes out a hair off Chromium's; fixed as an engine task of its own, `gm1-layout-scale`, a comparison failing on it held until then). **The manager:** the step's eight choices; one rule for the status lines (a line shows a status only while its owner is the topmost surface); step 9's page plays `game-opened` and runs `open-slot` for a damaged slot. **The settings screen** (`Game/Statventure.Game/Screens/Settings/`, `settings.css`; `open-settings`): the old settings window grown: three volumes in its "Sound volume" row's look (applied while a slider moves, `ui-press` when it is let go), the music row's "Current theme: none playing", the theme's select, the zoom (three buttons on the menu's commands, disabled where they would do nothing), full screen, Dev Mode with what it unlocks, the mods (`GameMods.Entries`: each in mounting order, its name, version, author, description, file, state in the editor's words, its switch, and "Takes effect when the game is next started." beside a switch changed since the start); every change applied at once and written to `settings.json`, changes made elsewhere shown. **The slot list and the damaged-save question** (`Screens/Slots/`, `slots.css`; `open-slots`, `open-slot <slot>`): every slot the last played first ("13 November 2026, 14:03" in the player's zone, "Damaged"), Open, Delete (asked once, the action focused), "Load Character…", a status line of its own; the question in the confirm dialog's look with Back, Start new and "Use the backup (saved <time>)" only when the backup reads. **The file picker** (`Screens/Picker/`, `picker.css`; `save-character`, `load-character`, Ctrl+S and Ctrl+O): the game's own view on `FileBrowser`: Documents, home, the roots, the recent places; folders and `.json` files, only the rows near the view made (30 px rows between spacers, 10 beyond the view each side); Save in Documents with `stat-fick-character.json`, a file there replaced after a question, "Character saved" / "Character could not be saved"; Load into a new slot, "Loaded <file>" or the session's problem. **Screens against Chromium:** 28 fixtures (`Tests/Statventure.Game.Tests/Screens/StepTenScreenFixtures.cs`, 14 scenes in both themes at 1000 × 860, the same on every machine), captured as the main frame; all within 12 levels / 0.2 % but the picker's eight at 1.65, held with the user's word (Q34: its dialog at 148.4937 device px against Chromium's 148.5, the borders a device column apart; `Ui/HeldScreens.cs`, still checked with a pixel's leeway along the row). **Found:** the engine's `ch` and `ex` are half an em (Blink measures the font): "Small tasks left from earlier milestones". **Outside the step's folders, with the manager's leave:** `GameUiHarness` (`PlayerFolder`, `Storage`, `Game`), step 2's `StartSequenceTests` (one test), the engine's `UiResourcesTests.Stylesheets`, `GameScreenTests`' hook for the holds. **Results:** the full suite on the GPU and on lavapipe, 4047 + 406 = 4453 (`main`'s 4047 + 300 and 106 new), none skipped; `end-to-end.sh --publish` 157 of 157 on both; mutations: the code's 150 all killed (144 at the first run; 4 gaps closed with new cases, 2 that didn't build rewritten), the sheets' 16: 15 killed (3 of them by computed-style checks added for rules whose pixels stay under the limits), 1 that can't differ in the engine (the empty line's 16em, which the engine's `32ch` already is); `ui.pak` reproducible (14 entries); the player's real folders unchanged.
  - **GM1 step 9, the start screen, the character's page and its top bar, the in-game menu, About (2026-11-14 and 2026-11-15, 4080 + 491 = 4571 tests, 3 held, on its worker branch `gm1-step9` rebased on `5353034`):** details in `Docs/Game/Foundation.md`, "How it works", step 9. **The user:** the looks and wordings approved as captured (16 scenes, both themes); Q32 (the room for GM2's Field tools rail not kept: the page's frame centred), Q33 ("☰ Menu"); Q34 (this step's finding (C): at 1.65 the engine lays boxes out a hair off Chromium's; fixed as an engine task of its own, `gm1-layout-scale`, the comparisons failing on it held until then). **The manager:** the step's behaviour choices; one rule for the status lines (a line shows a status only while its owner is the topmost surface); the engine rules (A) and (B) with the root element's isolation group; the four old-game screens slightly worse under the backdrop blur accepted as a finding. **The screens** (`Game/Statventure.Game/Screens/Start/`, `Sheet/`, `Menu/`, `About/`; `start.css`, `sheet.css`, `menu.css`, `about.css`): the start screen (`start-screen`, `continue`, `new-character`; Continue greyed while there is nothing to continue, a damaged slot through step 10's `open-slot`, New character's prompt with the next default name and its refusals' words, the left-out mods' line, a status line), the character's page with the old top bar ("☰ Menu", the autosave dot lit 350 ms after each save, its status line) and ⚙ Settings, `game-opened` on every open; the in-game menu (`open-menu`: the items in Q8's groups with their keys, Save Character and Start screen only with a character, the arrows); About (`about`: the engine's credits in the game's window, at its top); quit and the window's close saving the open character. **The engine** (with the manager's leave): (A) Skia's 48 px limit for LCD text (`Canvas/CanvasText.cs`, `TooBigForLcd`); (B) cc's save layers (`Layerizer.TextKeepsLcdInLayer`: text in no save layer keeps its layer's verdict; in save layers grayscale only when the layer's record holds a `SaveLayerOp`), which brings `game-sheet` from 24,983 to 2,833 pixels past 12 levels at 1 and from 43,030 to 6,485 at 1.65, `game-combat` from 7,678 to 178 and 11,992 to 905, `ui-decorations` at zoom 1.2 from 2,740 to 1,402, and makes `game-shop` (4,688 → 5,124; 7,512 → 8,753), `game-passives`, `game-settings` and `game-skills` (+4; +12) slightly worse under their window's backdrop blur (a finding: "Small tasks left from earlier milestones"); the root element always a stacking context, the isolation group of the root's blends, its background painted in the Root Element Group and the base apart (`PropertyTreeBuilder.cs`, `UiPainter.PaintCanvasBackground`: `text-opacity-blend` back to 0); a decomposited blend's merge knowing no text on an opaque ground (`Layerizer.Merge`). Their fixtures: `Tests/Statventure.Tests/Ui/LcdTextRuleReferenceTests.cs` (5 main-frame fixtures at 1 and 1.65, each case's verdict read from Chromium's pixels, the layers from its cc trace). No existing reference moved. **Held (Q34, the user, 2026-11-14):** `start-first-light`, `start-continue-light` and `start-left-out-one-light` at 1.65 (4,011, 4,077 and 3,550 pixels against 2,962: the buttons' border columns a device pixel left, the dialog's ring), in `Ui/HeldScreens.cs` beside step 10's eight, still checked with a pixel's leeway along the row (1,914, 1,986, 1,445). **Found:** the engine draws no isolation group apart (a blend in `isolation: isolate` sees what is beneath the group); the backdrop blur over LCD text; an icon under a CSS scale drawn hollow (all three in "Small tasks left from earlier milestones"). **Outside the step's folders, with the manager's leave:** step 2's `StartSequenceTests` and `GameRunTests`, step 8's `GameDocumentTests` (one name), the engine's `UiResourcesTests.Stylesheets`, `GameUiHarness` (`Scratch`), `HeldScreens.cs`, `end_to_end.py`'s credits expectation, `UiPainter.cs` (the Root Element Group, following from the root's isolation group). **Results:** the full suite on the GPU (the engine's tests 2 min 47 s, the game's 1 min 15 s) and on lavapipe (2 min 54 s and 1 min 18 s) on `3be1bf9` rebased on `5353034`: 4080 + 491 = 4571 tests (`main`'s 4047 + 406 and 33 + 85 new), 3 held (step 9's, beside step 10's 8: 11 held in all, each still checked under its rule), none skipped; `end-to-end.sh --publish` 157 of 157 on the GPU (101 s) and on lavapipe (155 s); mutations: the code's 109 (the engine's 22: (A) 10, (B) 12; the start screen 35, the page 18, the menu 23, About 7, the holds 4) all killed but 1 that can't differ (a pseudo-element of the root taken as the document element: it never has a blending descendant, so it is never an isolation group); the first round's 114, 97 killed: of its 17 survivors 11 gaps closed (a scale's matrix through the size fixture's scaled lines; the Root Element Group's base and transform through a check of its chunks; the start-screen command on the start screen; the prompt's words; the dot going out with the page; the menu asked again while open, closing before its command, taking its keys, its log line; About's log line once) and 5 redundant lines removed (the save-layer rule's two checks of the chunk's own effects, which the layer's record already covers and a backdrop filter never reaches; Continue's subscription to the slots, each change of it a change of `lastCharacter` too; the menu's empty-group check; About's scroll to its top, the window being taken out of the document when it closes); the sheets' 30 all killed (5 by computed-style checks added for rules under the comparisons' limits); `end_to_end.py`'s credits expectation broken (About never opening): both its checks failed, 155 of 157; the player's real folders unchanged (the game folder; the Documents folder's top level changed once by the user's own folder on 2026-11-14 at 23:58, nothing of the game's, its hash `cf73041b…` the before since).
  - **GM1's engine task of Q34, layout units at a fractional scale (2026-11-15, 4123 + 489 = 4612 tests, 0 held, on its worker branch `gm1-layout-scale` rebased on ``8be4a88``; the user's Q34 of 2026-11-14, "Fix it now"):** details in `Docs/Compositing-Port.md`, "Layout units", and `Docs/Game/Foundation.md`, "How it works", "The engine task of Q34". **Found:** the engine already laid out in device pixels with the zoom in every length (2026-10-24); what differed from Blink was the LayoutUnit arithmetic: floats where Blink truncates, `free / 2` where Blink divides the raw 1/64 count as an integer, shares that dropped the leftover Blink hands on, intrinsic sums of untruncated lengths. Step 9's start dialog sat at 263.9969 device px for 264.0 through a flex row's untruncated gap in its max-content, and step 10's picker at 148.4937 for 148.5. **Ported, site by site from Chromium 152:** every centring and half, block, out-of-flow and grid auto margins, the static position, grid and flex distributions (`LayoutUnitDiffuser`), `LineFlexer`'s flexible lengths, grid fr tracks and free space, the intrinsic truncations, aspect ratios by `MulDiv`, `vertical-align: middle` and the half-leading. **And a control's one line of text on its inner block's line box:** input buttons, menu lists (themed ones at line-height normal, `LayoutTheme::AdjustStyle`) and text fields (the inner editor's line-height rules). That closes "Control labels a device pixel low at 1.65" and "A text field's text 1 px low at 1". **The manager (2026-11-14):** the rule at every scale; nothing farther from Chromium at 1 or 1.65, every limit unchanged, nothing captured again; the holds lifted. **Tests:** `Ui/LayoutUnitReferenceTests` (five main-frame fixtures, the fifth the cases the mutation rounds found missing; every box to 0.002 device px at 1, 1.25, 1.5, 1.65, 1.75 and 1.65 × 1.2, the paint at 1 and 1.65, each control of `units-controls` within 60 pixels past 12 levels (a label a device row off moves about a thousand; the overflowing button's label at 1.65 has 34 on the GPU and 44 on lavapipe, a glyph a subpixel aside); `main` fails 29 of the 30 box cases, four of the ten paintings and both per-control checks). The holds of steps 9 and 10 are gone with their mechanism (`HeldScreens`, its tests and `GameScreenTests`' hook; a future hold needs the user's word and can bring it back): all eleven comparisons pass at the unchanged limits, pixels past 12 levels on `main` unheld → on the branch: the picker's eight at 1.65 from 5,002–9,744 to 97–1,112 (the limit 4,682), the three light start screens at 1.65 from 3,550–4,077 to 1,003–1,033 (the limit 2,962). **Before and after** (`main` at `8be4a88` against the branch, every reference the suite compares): 97 renders changed, 93 nearer Chromium by the summed difference at 1 and 1.65 (the dark start screens at 1.65 from 2,216–2,467 pixels past 12 levels to 83–293; step 9's `LcdTextRuleReferenceTests` fixtures unchanged); four farther by the sum alone, their counts and worst unchanged: three of step 10's at 1 (+0.04 to +0.07 %, the slot list's buttons under a backdrop blur, which unblurred came out nearer) and `game-map` at 1.65 (33 pixels of a shadow a level each); `game-settings` at 1 nearer by the sum with one pixel more past 12 levels (175 → 176); all 57 layout references that changed nearer (`combat@1.65` 101 → 5 boxes past the game capture's own 1/64 CSS px rounding, its one more box past 0.001 CSS px inside it). No input fixture's caret or selection moved. `AControlsLabelTakesItsChunksVerdict` failed against Chromium again (a `will-change` box's text in the iframe, the labels matched), so it stays as it was. **Breaks:** `mutate.py` 37, 22 killed; after `units-cases` and the per-control check 14 again, 11 killed; the last three with three more cases (capped fixed `minmax` tracks, a 3.3 px gap in an inline-flex, controls with an odd free space), killed; 2 that can't differ (a label's baseline off a whole pixel, which the canvas rounds; a themed menu list's padding, which differs only in the squeezed select left open); all 38 again on the final tree: 36 killed, the same 2 (the field's text on its inner editor's line after `units-cases`' focused field was moved 0.25 px to a height where the line box's baseline and the glyphs' centre round apart). The full suite passes on the GPU (the engine's tests 2 min 37 s) and on lavapipe (2 min 53 s) inside a headless Wayland compositor under the shared lock: 4123 + 489 = 4612 tests (`main`'s 4080 + 491, 43 new, `HeldScreensTests`' 2 gone), 0 held, none skipped; the player's real game folder and the Documents folder's top level unchanged. The first pair of runs had three failures: lavapipe's per-control check (the overflowing button's label 44 pixels against the first limit of 40, now 60), and two tests outside the layout that passed alone (3 of 3) and in the second pair, `SingleInstanceTests.TheSameFolderReachedThroughALinkIsTheSame` on the GPU (its forward has 400 ms) and `SlotsScreenTests.WithoutABackupThatReadsStartNewIsTheActionAndKeepsTheFilesName` on lavapipe. Not checked: Windows, the cloud (Xvfb). **Left:** four items in "Small tasks left from earlier milestones" (a 40 px menu list at 1.5, a themed select squeezed below its own height, a text width 1/64 wide at 21.45 px Lato, a `will-change: transform` box's text in an iframe capture at 1.65).
  - **The start dialog drawn grey: the target's format (2026-11-15, 4127 + 551 = 4678 tests, on its worker branch `gm1-start-grey` rebased on `b357aef`; a defect GM1 step 11 found):** details in `Docs/Compositing-Port.md`, "The target's format", and `Docs/Game/Foundation.md`, "How it works", "The start dialog drawn grey". **The defect:** in the real program the start screen's whole dialog was grey whenever Continue was greyed (its ground (29, 28, 29) for the approved (37, 28, 22), the left-out line's gold light grey), at every window size, since step 9, while its fixture passed against Chromium; behind every window's darkened ground the blurred page had red and blue swapped. **The cause (the engine):** a program draws into its window's swapchain image, B8G8R8A8_UNORM (on the PC on the GPU and on lavapipe), every test into R8G8B8A8, the canvas's layer format; a layer that starts from its backdrop (Continue's `opacity: .5` keeping LCD text: cc's `kInitWithPrevious`) and a backdrop blur copied the target with `vkCmdCopyImage`, a byte copy, which between the two formats trades red and blue; composited back at 0.5 over the dialog's clip that gave R = B = (R + B) / 2. Ruled out by probes, each drawn both ways: the canvas reused from frame to frame, the window's host and its painter's resources, the seven screens attached; not the game's code. **The fix (Skia's rule: a layer of its parent's colour type, the prior device drawn into it, `SkCanvas::internalSaveLayer`):** `Canvas/CanvasRender.cs` `CopyColours` (the same formats copy bytes as before, others blit) and `Graphics/CommandList.cs` `BlitImage` (one to one, nearest, each texel's colour converted; exact between 8-bit UNORM formats); `Graphics/Swapchain.cs` names its first choice `PreferredFormat`. **The gap closed:** the comparisons of the documents a program shows (the game's screens, the editor's, the splash, the credits, the crash window) draw into `Swapchain.PreferredFormat` (190 of 190 renders byte for byte `main`'s R8G8B8A8 ones: no comparison moved; no cost); the game's `Ui/ProgramPathScreenTests` draws every game-screen fixture at 1 through a real application's hidden window, its `UiHost` and swapchain image, saved by its capture, and requires `GameScreenTests.Render`'s picture exactly (62 windows: about 24 s on the GPU, 34 s on lavapipe); the engine's `Ui/ProgramPathTests` (a box with a greyed button, a blurred window ground, each through a real window against the R8G8B8A8 harness) and `Ui/TargetFormatTests` (the canvas's two copies in both formats). **Also changed in the programs before the fix** (`main` at `b357aef`): 110 of the 124 game-screen renders (all but the page, the tooltips and `start-continue-*`; up to 79 levels on the start screens, 5–7 under the dark theme's windows, 14–35 under the light theme's); the editor's 48, the splash, the credits, the crash window and the sandbox's page none; the old game's states (shown by no program) 20 of 22 in a window. **Results:** the full suite on the GPU (the engine's tests 2 min 34 s, the game's 1 min 31 s) and on lavapipe (3 min 12 s and 1 min 55 s) inside a headless Wayland compositor under the shared lock: 4127 + 551 = 4678 tests (`main`'s 4123 + 489, 4 + 62 new), none skipped; three lavapipe runs before that one failed only on the known flaky `SlotsScreenTests.WithoutABackupThatReadsStartNewIsTheActionAndKeepsTheFilesName` and `SingleInstanceTests.TheSameFolderReachedThroughALinkIsTheSame` under the flaky-test task's `stress-ng` load (each passing alone 3 of 3; left to `gm1-flaky-tests`); `end-to-end.sh --publish` 157 of 157 on the GPU (106 s) and on lavapipe (212 s); mutations 13 on the final tree, 10 killed, 3 that can't differ (the blit's destination offset, always 0 for a copy from the root target; linear filtering at one to one; the game's comparisons in R8G8B8A8 again, shown by hand with the byte copy: `GameScreenTests` 126 of 126 pass as on `main` while `ProgramPathScreenTests` fails 55 of 62), the first round's stretched source region closed by a line a pixel wide; the player's real game folder and the Documents folder's top level unchanged. **Found (small tasks):** a swapchain image that can't be copied from would make those draws invalid; the canvas doesn't check. Not checked: Windows, the cloud (Xvfb).
  - **GM1's flaky tests (2026-11-15, 4127 + 554 = 4681 tests, on its worker branch `gm1-flaky-tests` rebased on `9155a87`):** the
    two tests that failed once each in the layout task's first pair of full runs, a machine busy with other workers'
    builds, and passed alone. Details in `Docs/Game/Foundation.md`, "How it works", step 2 and step 10, each "Corrected
    2026-11-15"; `Docs/Notes.md`, 2026-11-15. **`SingleInstanceTests.TheSameFolderReachedThroughALinkIsTheSame` (GPU):**
    the single instance's waits (`AcceptAsync`, `ReadAsync` and a cancellation timer, awaited on their threads) completed
    on .NET's thread pool, which the test host's tests kept busy at a run's start: the first's answer and the later
    start's own timer came after its 400 ms (one of three whole runs of the game's tests on `main` failed so, the later
    start back after 711 ms; forced by holding the pool's threads: 2.7 s with 8 held, 10 s with 16). Reading it, a defect
    the design doesn't allow: the later start's blocking connect waited without end when the first took no more calls
    (the real program on `main`, headless, its first stopped with `SIGSTOP`: later starts 1–5 ended with 0 after 3.08 s
    with "… but it didn't answer.", 6 and 7 were still waiting when `timeout` ended them at 20 s). A later start never
    ran a second game on the folder (the lock decides that). **The program's fix** (`Game/Statventure.Game/
    SingleInstance.cs`, Linux; nothing a player sees changed: the same words, 3 s and exit code): both sides wait with
    `poll` on sockets that don't block, on their own threads; a full queue is refused at once and tried again until the
    time is over (the stopped first's later starts 1–7 now each end after 3.04–3.08 s; forwarded in 0.03 s otherwise).
    Windows' named pipe unchanged (not checked there). **The tests:** the link test has the program's own 3 s, as every
    later start here that should be answered; the waits that could hang run on a thread of their own with a 30 s limit;
    new: the full queue, a call that hangs up and one that says nothing (the first waits a second), a first that takes
    the call but never answers, and `SingleInstanceHeldPoolTests` (the pool's every thread held, in a collection run alone
    after the others; `main` fails it and the full-queue test). **`SlotsScreenTests.WithoutABackupThatReadsStartNewIsThe
    ActionAndKeepsTheFilesName` (lavapipe):** the test read `mira-of-the-vale.dat.damaged` right after Start new, before
    the storage's background writer, which keeps the damaged save aside, had run (forced with the writer slowed 300 ms
    through `BeforeWork`, and 4 of 5 runs with the test host on one CPU beside four `stress-ng` workers). The program is
    right; the test, Use the backup's (safe only because the open list's refresh flushes) and Back's folder comparison
    flush the storage first. **The same two failed again** in the grey-dialog task's lavapipe full runs while this task's
    stress ran (`claude-work/gm1/start-grey/full-lavapipe1–3.log`: the slot test in all three, the link test in two, at
    2–3 s into the game's tests; nothing else). **Runs** (the stress pinned to one CPU, or to four of the eight, only while
    measuring: 14:55–14:58, 15:27–16:00, 16:04–16:12): both classes 50 of 50 alone; 10 of 10 on one CPU beside four
    `stress-ng` workers on the GPU and 10 of 10 on lavapipe; the whole game project beside `stress-ng` on four CPUs, 10 of
    10 on the GPU (before the last two test-only edits, `ACallThatSays…`'s margin and `OnlyTheGames…` put back); the
    forced causes pass (the writer slowed 300 ms: 10 of 10; up to 64 pool threads held: forwarded in 4–5 ms). **Breaks**
    (`claude-work/gm1/flaky/mutations.json`, made by `make-mutations.py`): 32, 28 killed (step 2's 17 single-instance
    rules on the new code, the 11 new ones, the slot rules the flushed reads cover); 3 that can't differ (the listener's
    socket and a taken call blocking: every accept, receive and send comes after `poll` says it can go; the listener's
    `poll` without its 250 ms slice: .NET's dispose shuts the socket down, which wakes it); 1 that was no break ("Back
    writes the slot" through `parts.Game.Storage`, null in the harness until `Run`), written again through the session's
    own storage (`mutations-rerun.json`): killed by Back's flushed folder comparison alone. Nothing written to the player's
    real folders. The full suite passes on the GPU (the engine's tests 2 min 38 s, the game's 1 min 34 s) and on lavapipe
    (3 min 8 s and 1 min 54 s) inside a headless Wayland compositor under the shared lock: 4127 + 554 = 4681 tests
    (`main`'s 4127 + 551, 3 new), none held or skipped; the player's real game folder and the Documents folder's top level
    unchanged. Not checked: Windows (the named pipe unchanged), the cloud.
  - **GM1 step 11, end to end, the package check and the Windows items (2026-11-15, 4130 + 565 = 4695 tests, on its worker
    branch `gm1-step11` rebased on `37960d4`):** details in `Docs/Game/Foundation.md`, "How it works", step 11, and
    "Checks by hand on Linux"; `Docs/Packaging.md`, "GM1 step 11". **The stop and the manager's decisions:** the step
    stopped before writing code (the packaged game, headless, couldn't press Continue or pick a file; nothing logged a
    theme start; a picture judged by colour can't read a name); the manager (2026-11-15) decided GM1-P20 (`--run
    <command>[=<argument>]`, a checks-only option; `load-character` given a file loads it with no picker) and GM1-P21
    (the lines the flow reads), and gave leave for `GameOptions.cs`, `StatFickGame.cs`, `StartScreen.cs`,
    `PickerScreen.cs`, `SettingsScreen.cs` and the engine's `Audio/Music/Soundtrack.cs`. **Built:** `--run` (run after
    `start-screen`, `--open` and `--about`, through `GameCommands.Run`, the commands' own rules kept); `load-character
    <file>` through the picker's own `LoadFile`; the start screen's `[Game] Continue greyed` / `Continue opens <slot>` and
    `the left-out line: <text>`, the settings screen's values line and mod rows read from its window; the soundtrack's
    `[Audio] theme <id> started` / `scheduled at <t> s` for the music an AudioSystem plays (a line only: no timing
    changed, so no `test-themes.sh`); `Tools/Packaging/end_to_end.py` the game's flow (241 expectations, 157 before: a first
    start, the settings screen, About, the crashes, a second start while the first runs, the editor's mod and two broken
    ones (an index byte flipped, a kind the game doesn't know), a character, a setting and a character file made by the
    game's new in-process `PlayerFolderTests` built with the packages' version, `--run continue` with the slot written
    back on quit, `--run load-character`, a mod switched off; the pictures by the approved look's colours read from the
    Chromium goldens: the start dialog, the windows' grounds and the page behind them, the mod rows' stripes).
    **Found:** the packaged game drew the start dialog grey whenever Continue was greyed and the page behind every window
    with red and blue swapped (since step 9; reported, fixed by `gm1-start-grey`); the engine's audio warm-up
    (`AudioSystem.WarmUp`, M8) plays three themes into a graph no one hears at every start of every program, about 655 ms
    of its own thread in Release (the first theme line logged it; its gate now leaves it out; a note, no change). **The
    package check:** rules and listings unchanged (no file of the game's added, removed or renamed since GM1 step 2), ok
    on every publish of the step, its self-test 119 of 119; the release's text read and unchanged. **The Windows check**
    rewritten for the game (items 1, 2a, 2b, 2d, 5, 8g, 9a–9c, 9i) with a new item 10 for GM1's own (a). **Results:** the
    full suite on the GPU (the engine's tests 2 min 40 s, the game's 1 min 34 s) and on lavapipe (3 min 9 s and 1 min 54 s) inside a headless
    Wayland compositor under the shared lock: 4130 + 565 = 4695 tests (`main`'s 4127 + 554, 3 + 11 new), none held or
    skipped; `end-to-end.sh --publish --version 2026.11.15.11` 241 of 241 on the GPU (114 s, 138 s with the publish) and
    `end-to-end.sh --version 2026.11.15.11` 241 of 241 on lavapipe (215 s); the archives 42.8 MB (54 files), 39.0 MB (47),
    41.8 MB (51), 38.0 MB (44); mutations 42 standing, all killed (a first round's survivor a redundant line, taken out);
    the flow's breaks 27, all killed; the player's real folders unchanged. Not checked: Windows (item 10), the cloud's
    Xvfb, a real window ("Checks by hand on Linux").
  - **GM1 done (2026-11-15, 4130 + 565 = 4695 tests):** GM1 ran from 2026-11-13 (the user's go) to 2026-11-15 on
    `Docs/Game/Foundation.md` (the user's GM1-1–GM1-13 and the detail round Q1–Q34 with Q16b; the manager's
    GM1-P1–GM1-P21; nothing open). On `main`, each one commit, 20 in all: the design (`52958e2`), the twelve steps (1a,
    1b, 2–11), steps 6b and 6c, and five tasks beside them (the flaky audio test `714be21`, the top layer's LCD text
    `96164e7`, the engine task of Q34 `b357aef`, the start dialog drawn grey `9155a87`, the flaky tests `37960d4`), the
    last step 11's `57a88f7` (the entries above, "GM1 started" to "GM1 step 11"). What it gives: the game's own program
    and its real data library in place of the sandbox and the stand-in, one instance per per-user folder; saves in named
    slots, character files and `settings.json`; the start screen, the character's page with its top bar, the in-game
    menu, About, the settings screen with Dev Mode's switch and the mod list, the slot list, the damaged-save question,
    the file picker, the confirm and prompt dialogs; every mod checked at start, a broken one named and left out;
    today's stylesheet in `ui.pak` and the game-screen references captured again from today's old game; the 28 symbols
    as the engine's icons; the randomness service; the eight interface sounds, no music (Q15); its looks and sounds
    approved by the user (steps 3, 4, 8, 9, 10). The full suite passes on the GPU and on lavapipe, inside a headless
    Wayland compositor under the shared lock: 4130 + 565 = 4695 tests, none held or skipped (GM1 started at 3720); the
    end-to-end flow, the game's own, 241 of 241 on both; the packages at `2026.11.15.11`: the game's Linux archive 42.8
    MB (54 files) and Windows 39.0 MB (47), the editor's Linux 41.8 MB (51) and Windows 38.0 MB (44); mutations: every
    list killed or its survivors accounted for (each entry above; step 3 had none due); the player's real folders
    unchanged (each entry above). Found on the way and recorded as small tasks (open, no go yet): 23, in "Small tasks
    left from earlier milestones" (five of them added there at GM1's close from their steps' entries); closed by Q34's
    task: a text field's text 1 px low (step 1a's) and the control labels a device pixel low at 1.65 (M11's). Not
    checked: Windows ("Windows check", item 10 and the items GM1 rewrote), the cloud's Xvfb, a real window
    (Foundation.md, "Checks by hand on Linux"). Ticked under `Docs/Game-Plan.md`, "Milestones" (the manager, 2026-11-15,
    the branch `gm1-finish`, docs only); GM2 waits for the user's go, its questions first. The old game was frozen for
    the recapture from 2026-11-13 until the manager's ok of 2026-11-15 (`Docs/Game/Foundation.md`, "Decisions"; nothing
    in `old-game/` changed during GM1).
  - **GM2 started: the design doc, decided (2026-11-15, docs only, on the branch `gm2-design` from `8c7d07d`):** the user's go for GM2 and the eight answers the same day (GM2-1–GM2-8, `Docs/Game-Plan.md`,
    "Decisions for GM2": a character maker with the old looks as presets and a random button, a live 3D figure on the
    sheet, a new look with everything open, the nine seals as 3D emblems, the Goliath and the Human left to GM17, the look
    changed only when the hero is made), and the user's word on the 3D models recorded as GP-8. `Docs/Game/Hero.md`
    written after checking the old game and the engine (the old sheet's rules, the races and their 22 effect types, the
    picker and the look step, the 72 looks' parts, the seals; the renderer's look, palettes, figures, the Blender harness;
    what GM1 left): the method, the design, 39 questions for the user's detail round and 16 proposals for the manager,
    thirteen draft steps in five waves. Found: the PC's Flatpak Blender is now 5.3 (every reference is 5.2's; GM2-P10);
    the rig has 17 body materials, not 15, and draws 154 part styles, 55 used by the 72 looks; the game's screen tests mask
    no 3D view yet; gear on an actor has no palette of its own (for GM3). The same day the user answered the detail round
    (Q1–Q39 and the manager's Q40; twelve not the recommendation: heroic proportions, stylised faces and mitten hands, a
    sword and shield with a chain shirt, one outfit per race and sex, a large set of parts, presets as a list with random
    and no locks, the Half-Beast's parts free, optional marks, a race carousel, the sheet's figure idle in a fixed view in
    a dark portrait panel, nine new emblem motifs) and the manager decided GM2-P1–P16 (all as proposed; Blender 5.2 pinned
    and verified first). The design, the counts (54 bodies, about 108 faces, 72 presets, nine emblems) and thirteen steps
    in five waves are final; Q41 and Q42, opened by the answers, answered the same day as recommended: nothing is open.
    No code, no tests run.
  - **GM2 step 3a, Blender 5.2 pinned and proven, the art's tooling, the sandbox's figure mode (2026-11-15, a worker,
    the branch `gm2-step3a`; `Docs/Game/Hero.md`, "How it works", step 3a):** step 3 split by the manager into 3a (tooling
    and code) and 3b (the look, the manager's). The official Blender 5.2.0, checksum checked, in
    `~/.cache/stat-fick-build/blender-5.2/` (the references' own build: the Flatpak's 5.2.0 from 2026-07-14 until its
    update to 5.3 on 2026-11-14; the test models' "glTF Blender I/O v5.2.39"), found by `env.sh`, any other version
    refused by `Tools/Scripts/blender.sh`; `make-blender-references.sh --out` and `Tools/BlenderReference/
    compare_references.py` prove a build: 109 of 109 files byte-equal (16 models, 4 terrain, 56 renders, 33
    evaluations), and at the step's end 117 of 117 with the figure mode's 8 references among them. `Tools/Models/humanoid/` (GM2-P9): the manifest and `build.py` (`check`:
    byte for byte, the export deterministic), `look.py` (every number of `CelStyle`, the sun, the background and the
    palette; today's look the default, unchanged; the look file both sides read), `render.py` and `compose.py` (a figure
    or a scene file in a look and views, drawn by `render_scenes.py` itself), a sample cube figure, the layout's stubs;
    `Tools/Scripts/make-humanoid.sh`. The sandbox's figure mode (GM2-P14, `Samples/Statventure.Sandbox/Figure/`,
    `Tools/Scripts/play-figure.sh`): a figure in a look playing its clips in turn in the engine's view, keys to step, turn
    and change views, `--dump` frames headless with `playing.mp4` (ffmpeg 9.0.2); its picture held to Blender's renders
    of the same scenes within `ReferenceLimits.M6` (8 new references) and the window's own picture to the view's. Tests:
    4214 + 565 = 4779 on the GPU and on lavapipe (84 new), none held. Mutations: 125, 120 killed, 5 accounted for
    (three equivalent, two that hidden windows and rigid items can't show); look.py's rules 19 breaks, all killed. Found: a worktree has no
    `env.local.sh`; Blender's glTF importer leaves an animated armature at its first clip a frame in; cage's Wayland
    windows lose 37 pixels to libdecor's title bar; a hidden window's second vsync present never returns under cage.
  - **GM2 step 12, the sounds (2026-11-16, 4265 + 576 = 4841 tests, on its worker branch `gm2-step12`, on `3a238cc`):**
    details in `Docs/Game/Hero.md`, "How it works", step 12, `Docs/Audio.md`, "The game's sound effects", and
    `Docs/Compositing-Port.md`, "Visual rects tightened to one plain fill". **The sounds:** three candidates for each of Q38's
    seven, each its own paper-and-ink image, levelled as GM1's eight (the mean of the K- and A-weighted loudness over the
    loudest 100 ms at 60 %: −31.5 dB, the two heard often −34.5), every voice within 0.3 s, rendered in Chromium and
    measured offline (peak, RMS, length; a band-and-envelope distance from every other sound); the user's picks by ear
    (2026-11-15, "b c b a c b a", no changes): `race-chosen` the emblem stamped firmly, `maker-choice` a pattern book's
    page flicked, `maker-random` the pounce pot shaken, `point-spent` an ink drop (±3 % pitch a play), `level-up` gold
    leaf, `respec` the wax tablet smoothed, `hero-confirmed` the book clapped shut. **Made:** the sources in
    `Assets/Audio/effects/`, `audio.pak` again by `make-music-data.sh` (133 entries; the same bytes reused or fresh),
    `SoundNames` (the seven, `Hero`, `All` 15), a fixture per sound (five of the renders the user heard sample for sample,
    two within Chromium's summing order); with the manager's leave the seven weigh 5 in `Ui/GameSounds.cs` (GM2-P17, the
    wiring for steps 7 and 8 written in Hero.md), the tests that pin the pack's content brought to it (`MusicLibraryTests`,
    `AudioMarksTests`, the editor's `preview-effect` markup and goldens). **The engine rule** (the manager's leave in
    `UI/Paint/`): the seven new rows made `preview-effect`'s list overflow and composite at 1.65, and its status line
    became an overlap layer with grayscale text in the engine (3,489 pixels past 12 levels, over the limit), where
    Chromium keeps it in the page's layer: Chromium's `DrawingDisplayItem::TightenVisualRect` (an item whose record is one
    plain fill of a rect or rounded rect takes that rect as its visual rect) ported in `PaintTarget.cs` (each item counts
    Blink's ops and keeps a plain first fill; `DrawBox` counts a background and a border as `BoxBorderPainter` draws them),
    with `Ui/VisualRectTighteningReferenceTests` (nine pages, cases on both sides, Chromium's layers from the probe and
    its pictures at 1 and 1.65). **What moved** (the suite's 379 picture comparisons with the rule and without): seven, all
    nearer, none farther, limits unchanged: `preview-effect@1.65` 3,489 → 1,576 pixels (the old screen 1,568),
    `checks-problems@1.65` 3,677 → 2,331, `references-list@1.65` 3,350 → 1,910, `form-controls@1.65` 6,548 → 5,733,
    `form-controls-end@1.65` 7,458 → 6,643, `preview-model@1.65` 2,202 → 235, the new `tight-border@1.65` 1,581 → 28; it
    closes the known item "A status line's text grayscale at 1.65 beside a tall scroller" (Small tasks). **Breaks:**
    `mutate.py`, the sound side 14 (the names, the hero's list, the weights, a source and the pack apart, a source's form,
    the 0.3 s rule, each of the seven fixtures) all killed; the rule 9, 6 killed, 3 accounted for (the side's own rect
    against the box's: the box's snapped hit test rect is in the same chunk, so its bounds can't differ; FillRect's
    plainness and the non-drawing ops' count: no item in the suite holds a lone FillRect given a box's ink overflow, or a
    save, clip or restore beside a single plain fill). The full suite passes on the GPU and on lavapipe inside a headless
    compositor under the shared lock, none held; the player's real folders unchanged. Not checked: the sounds in the game
    (steps 7 and 8 wire them), Windows, the cloud (Xvfb).
  - **GM2 step 1, the races, the effect records and `data.pak`; the stand-in kind removed (2026-11-15, a worker on the
    branch `gm2-step1`; `Docs/Game/Hero.md`, "How it works", step 1):** the data library's first real kinds: `race` v1 at
    `data/races/<id>` (the fields `normalizeRaceDefinition` keeps, the accent as data, `order` and `emblem` as the user
    answered Q43 and Q44 the same day, an empty swatches list for the approved look to fill) with checks refusing what the
    old loader refused, in the editor's words; the `effect` union, one subtype per old type string (the 22 the races use
    and `trap-limit-flat`); `RaceTotals`, the old race fold field for field, and the attributes' race modifiers, matching
    the old game on all 3,696 cases of a case list run in its test client (`make-race-references.sh`: the 28 races and
    five crafted ones at levels 0–101, 150 and 200, enemy counts −1 to 3); the converter from `races.json` (the game's
    tests), the committed JSON forms in `Assets/Data`, `make-data-pack.sh` and `Assets/Packs/data.pak` (in the game's
    listings and licences; no rule of `check_packages.py` changed). `stand-in.item` is gone: the editor's tests,
    `GameFolderModTests` (the end-to-end mod) and the game's mod and screen tests use races; the user-approved
    `settings-mods` goldens changed only in the refusal's text (accepted by the manager), and 12 editor goldens over the
    repo's packs show the new `data/races` folder. Found: a race's `spell-power-percent` is read by nothing in the old
    game, and the folded `spellcastingDisabled` and `debuffImmune` by nothing either; Chromium's `focus()` scrolls the
    focused element into view, the engine's doesn't (`list-marks` made taller). 4266 + 610 = 4876 tests on the GPU and on
    lavapipe, none held; mutations 113 standing (110 killed, 3 that can't differ) and the pack script's 14 (killed);
    `check-packages.sh` and its self-test (119 of 119) and `end-to-end.sh` (241 of 241) on the GPU and on lavapipe.
  - **GM2 step 2, the actor record, its rules and the oracles (2026-11-15 and 16, a worker on the branch `gm2-step2`,
    rebased on `bf59d0d`; `Docs/Game/Hero.md`, "How it works", step 2):** the old game's oracle (GM2-P13):
    `Tools/OldGameOracle/` (modules of a case list and a `run` each, in Node for the pure modules or in the old game's
    headless test client for `app.js`'s rules, the results through the test preload's save hook) and
    `Tools/Scripts/make-old-game-references.sh [module …]` (in a headless cage of its own on the PC), the results committed
    in `Tests/Statventure.Game.Tests/Reference/old-game/` one case a line, reproduced byte for byte, a test failing when
    the old game changed under them; seven modules: the levelling curves and the cap, the new hero, the races' fold and
    loading rules (step 1's oracle folded in, its `make-race-references.sh` gone, the same values), the sheet's values and
    actions (on the 28 races, crafted races and hand-made totals for the artifacts, equipment, classes and battle GM2
    lacks). `actor.sheet` v1 and its parts in `Game/Statventure.Game.Data/Actors/` and `ActorRules` (GM2-P1, GM2-P2):
    every value the sheet shows and every action (spend, Dev Mode's "−", respec, level up, HP and Mana by hand and to the
    full, Dev Mode's fields, choosing a race) as the old functions' arithmetic, on step 1's races, keys, value types and
    `JsValues`, with seams for GM3, GM5, GM8 and GM15 (`SheetContext`), matching the old game on every case. Found: a new
    hero's HP is 31, not the design's 30 (corrected). 4266 + 630 = 4896 tests on the GPU and on lavapipe, none held;
    mutations 220 standing (212 killed, 8 that can't differ) and the tooling's 20 (17 killed, 3 that can't differ).
  - **GM2 step 6, the save v2 and the maker's records (2026-11-16, a worker on the branch `gm2-step6`;
    `Docs/Game/Hero.md`, "How it works", step 6):** `save.game` v2 (GM2-P5: the hero's `actor.sheet` and its `look.hero`;
    version 1 frozen as `SaveGame.V1`, upgrading to the old game's new hero with no race and no look, its fixtures kept);
    a loaded character corrected silently as the old game's `normalizeCharacter` (the user's Q45: the level, the EXP at and
    below the cap, the race's id through `slugify`, points, coins, HP and Mana, bonuses that aren't finite; matching the old
    game on 102 cases of a new oracle module, `save-correction`), applied by the session on opening a slot, a backup or a
    character file; the maker's records in `Game/Statventure.Game.Data/Looks/` (GM2-P6, GM2-P7): `look.hero`, `look.body`,
    `look.part` with `look.part.model` (one model for several bodies) and `look.preset`, their checks refusing what the
    maker couldn't make (G4) and a missing model (the manager's GM2-P18: a look's models are references; bodies, parts and
    presets enter `data.pak` with their models), the session checking a loaded file's look against the game's data; the
    race's swatches checked and kept by the converter; the 72 old looks as the oracle's `look-catalogue` (Node over
    `sprite-catalog.js`) with a one-step writer (`STATVENTURE_LOOK_DATA=write`, then `make-data-pack.sh`) for when the
    models land. 4266 + 659 = 4925 tests on the GPU and on lavapipe, none held; mutations 114 standing (109 killed, 5
    that can't differ) and the oracle modules' 18 (killed); no pack or golden changed.
  - **GM2 step 4a, the first humanoid's scripts and models in the repo (2026-11-16/17, a worker on the branch
    `gm2-step4a`; `Docs/Game/Hero.md`, "How it works", step 4a):** the manager's approved scratch scripts ported into
    `Tools/Models/humanoid/` without changing the art (kit, forms, lighten, levels, rig, outfit, gear, materials, bodies,
    parts, the clip library; the manifest naming each model's level), proven against his models within micrometres with
    equal counts; ten models in `Assets/Models/humanoid/` at the full level (the human man and woman with their plain
    outfit, their faces and hair, the chain shirts, the sword and the shield), the geared man at the battle level in the
    tests' data, every model's pieces joined per ink flag (the user's Q54 and the manager's GM2-P19, GM2-P20); the same
    bytes every build (8 Blender threads, cut lists in the mesh's order); the game's look `EMBER_HEARTH`; the clip frame
    (`clips/library.py`, `make-humanoid.sh clips`, the test clip `rest-sway` in the tests' data, three evaluated scenes);
    `models.pak` (`make-models-pack.sh`, in both games' listings); the tests (structure, skeleton, weights, materials,
    one primitive per material and ink flag, the battle level's bounds, the outfit under the mail in a lean, the pack, the
    cost as a measurement) and the 14 humanoid scenes against Blender under `ReferenceLimits.DetailedFigure` (the user's
    Q55); four engine tasks recorded for later (the ink's depth allowance, figures in the shadow pass, skinning once per
    mesh, a 2016-class card). 4364 + 659 = 5023 tests on the GPU and on lavapipe; mutations 22 of 22 killed, the scripts' breaks 26 of 26 (and the look's and the clip library's 43 of 43); 18 editor goldens captured
    again for `models.pak`.
  - **GM2's engine fixes, three of Chromium's rules (2026-11-16 and 17, a worker on the branch `gm2-engine-fixes`;
    `Docs/Compositing-Port.md`, "Three text rules"; `Docs/Game/Hero.md`, "How it works", "The engine fixes"):** found by
    step 7 on the sheet's screen, ported from Blink 152 with their neighbours: words broken inside only on a line that can
    wrap (`LineBreaker::SetCurrentStyleForce`; `overflow-wrap: break-word` not for the min-content size; `word-break` a
    property of its own, its break-all with `kBreakAllLineBreakClassTable` for the game's scripts); a number field's spin
    button kept whatever the field's appearance, its room its margin box (`TextFieldInputType::CreateShadowSubtree`,
    `LayoutTheme`); a number line-height kept as Blink's percentage from the parsed double, every reader following
    (`StyleBuilderConverter::ConvertLineHeight`, `MinimumValueForLength`). `Ui/TextRulesReferenceTests`: three Chromium
    pages at six scales and zooms. Only the old game's screens moved, all nearer to Chromium (the sheet's defence
    bonus fields given the spin button's room); five differences found beside recorded as known, not fixed, one an
    engine task ("Small tasks left": a number field's own width from its min and max). 4392 + 659 = 5051 tests on the GPU
    and on lavapipe, none held; breaks 79 (78 killed, one that can't differ).
  - **GM2 step 7, the sheet (2026-11-16 to 18, a worker on the branch `gm2-step7`; `Docs/Game/Hero.md`, "How it works",
    step 7):** `Game/Statventure.Game/Screens/Sheet/` on GM1's page: the old page's markup (`SheetMarkup`) with the hero's
    name as the heading and the race and level under it (Q30, Q47), the race seal in full colour (Q48) with a placeholder
    emblem (`EmblemPictures`, step 10's to replace), the paper doll round the dark portrait panel holding step 11's empty
    `surface#hero-view` (Q29, Q32, Q49), the whole Field tools rail with its drawer under 840 px (`FieldTools`, the old
    `interface.js`); `SheetScreen` showing `ActorRules.Evaluate` as the old page writes it (`SheetTexts`: JavaScript's
    `String(n)`, `formatValue`) and calling a rule for every control, saved through `GameSession.Change` with GM2-P17's
    sounds; Q26's rule (`SheetScreen.Ready`, `open-races` asked for a hero without a race or a look; step 8's
    `HeroFlow.Needs` to be made one with it), `open-sheet`; `Assets/UI/styles/sheet.css`. The fixtures' mask hook (a
    fixture names boxes by selector; the seal masked, Q50; step 5's for the views) and the fixture list's page scroll; 13
    sheet fixtures, all passing on the engine fixes; GM1's tests and `end_to_end.py` restated for Q26; `data.pak` in the
    game's test harness. 4392 + 748 = 5140 tests on the GPU and on lavapipe, none held; mutations 167 standing (165
    killed, 2 that can't differ) and the stylesheet's 25 (all killed); `end_to_end.py` 243 of 243 on both drivers.
  - **GM2 step 5, the game's look in the engine and figures built from looks (2026-11-17/18, a worker on the branch
    `gm2-step5`; `Docs/Game/Hero.md`, "How it works", step 5):** the engine's `render.style` record (`Render3D/
    RenderStyle.cs`: CelStyle's numbers and the sun under a look file's names, the look file's rules; the user's Q12,
    GM2-P11) and the game's entry `render/styles/game` in `data.pak`, written from `ember-hearth.json`; the game's figure
    builder (`Game/Statventure.Game/Figures/HeroFigure.cs`, GM2-P8: a `look.hero` to one `Actor`, the parts as garments,
    the gear's items on sockets, the palette from the race's swatches; every missing thing a look names refused, GM2-P18);
    the first humanoid's two bodies, four parts and eight human presets in `data.pak` (the presets in their models' own
    colours until step 9a gives the human its swatches: the manager's answer, 2026-11-18); `Tools/Models/humanoid/
    assemble.py` (a look read against the data in Blender; `make-blender-references.sh` step 6, `make-humanoid.sh
    assemble`) and six sample looks held to it on both drivers under `ReferenceLimits.DetailedFigure` (unchanged); the
    structural walk over every combination by pairs; every `surface` box masked in the game's screen fixtures (GM2-P12,
    through step 7's hook), with a fixture that needs it. Measured: a view with no scenery runs no shadow pass
    but allocates the 64 MiB atlas (an engine task); found: the engine's `surface` is a replaced element (300 × 150, its
    children not drawn) where Chromium's is an unknown inline one. 18 editor goldens captured again for `data.pak`'s new
    folders (`list-marks` 840 px tall). 4425 + 796 = 5221 tests on the GPU and on lavapipe, none held; mutations 78 (77
    killed, one that can't show on this branch), `assemble.py`'s breaks 16 of 16.
  - **GM2's engine task: thin rounded borders as Chromium paints them (2026-11-18, a worker on the branch
    `gm2-round-borders`; `Docs/Compositing-Port.md`, "Thin rounded borders"):** found by step 8's race strip (28 small
    medallions with 1 px round borders, Dev Mode's light fixture at 1 past its limit). Ported from Blink 152 and Skia: a
    border Blink draws as one ring (`PaintBorderFastPath`, `FillDRRect`'s simple case) is one stroked rrect, which Skia draws
    as an antialiased hairline when it is one device pixel wide (`DrawTreatAAStrokeAsHairline`, `SkScan::AntiHairPath`,
    `do_anti_hairline`; `Canvas/SkiaHairline.cs`, `Canvas.StrokeRoundRect` with an atlas of its own, straight sides as plain
    runs); the colour under a rounded border that hides its edge shrinks by half the border (bleed avoidance, a known
    difference until now); an opaque box's outer shadow is cut a device pixel inside it (`ClipToBorderEdge`, a known
    difference until now: the shown medallion's ring showed a seam without it); a box's radii are constrained to its
    snapped border box; a thin double border's background shrinks by half (its effective style). Its neighbours: rounded
    outlines and the theme's rounded frames. `Ui/RoundBorderReferenceTests` (four Chromium pages at five scales, the strip
    of 28 among them) and `Canvas/HairlineAtlasTests`. The strip on its page, light at 1: 2,715 pixels past 12 levels → 11
    (step 8's band: 2,746). Of the suite's 419 comparisons with Chromium 263 moved, 262 nearer and one farther (14 pixels
    of a dark settings screen, over the theme's light checkboxes: `color-scheme` is ignored, a known difference now
    listed); no limit or golden changed. Found beside it and listed ("Small tasks left"): Skia's curve fills, a translucent
    border over a fill, a hairline under a scale, SVG strokes under a pixel, the theme's `color-scheme`; and the shared
    coverage atlas spoils a frame's earlier draws when it fills (the hairlines have their own; fixed 2026-12-12 by GM3
    step 10, GM3-P67). 4465 + 796 = 5261 tests on
    the GPU and on lavapipe (`main`: 4425 + 796 = 5221; 40 new); breaks 46, 38 killed, 7 that can't show (a 1/64 px at
    most, or not on a rounded rect), one gap left (an elliptical border drawn as a ring stays within its guard's limit).
  - **GM2's engine task on the ink, "The ink's depth allowance" (2026-11-17/18, a worker on the branch `gm2-ink-cover`,
    rebased on steps 7 and 5 and the round borders; `Docs/Game/Hero.md`, "How it works", "The ink's cover";
    `Docs/Renderer-3D.md`, Status):**
    each sample's sheet (`RenderTarget3D.Sheets`: the mesh drawn and the triangle's island, `Model`'s islands), the
    per-pixel crease only within one sheet, feature edges that know their two faces and draw the meshes' silhouettes,
    and a point under another sheet hidden as Freestyle hides it, within only its cover's normal's precision (a cover seen
    nearly edge-on within about a pixel is the case it can't hide). The 14 humanoid scenes and step 5's six looks nearer
    Freestyle in every scene on both drivers; every other comparison under its own limits; no golden changed;
    `ReferenceLimits.DetailedFigure` tightened by the user's Q58 and Q60. The frame's cost on the RX 9070 (under the
    lock): 16 geared figures at 1080p 1.61 → 1.72 ms (+7 %), with the stage 5.02 → 5.13 ms. 4472 + 796 = 5268 tests on
    the GPU and on lavapipe (`main` `0eca9e5`: 4465 + 796 = 5261; 10 new, 3 bite rows fewer). Mutations 25, 20 killed, 5
    that no test tells apart (accounted for in `Docs/Renderer-3D.md`, Status).
  - **GM2 step 8, the race carousel and the character maker (2026-11-16 to 19, a worker on the branch `gm2-step8`;
    `Docs/Game/Hero.md`, "How it works", step 8):** the new hero's flow from GM1's name to the sheet: the race carousel
    (`Game/Statventure.Game/Screens/Races/`, `open-races [race]`: one race at a time with the old list's content, the
    figure's dark panel and the emblem's medallion, browsing by buttons, keys and a strip of medallions, Dev Mode's
    enemy-only races taken at once, another race "Race locked" outside Dev Mode, a playable race with no looks shown but
    not choosable, Q53) and the character maker (`Screens/Maker/`, `open-maker <race>`: the presets as a list, the choices
    by rows that open, the random button with no locks, "Begin as" saving the race and the look together and asking for
    step 7's `open-sheet`), approved by the user as captured (Q51, Q52); `HeroFlow` (who needs the flow, Q26; the one
    save; where it is left to); GM2-P15's `RandomPicks` (the uniform and the weighted pick, the old code's form); the
    views a seam for step 11 (`IHeroViews`, none in the program yet); the sheets `races.css`, `maker.css` in `ui.pak`
    (20 entries); the screens on test data over `data.pak` without its looks (step 5's human looks left out, so the
    tests don't move as steps 9 and 9a fill them). 15 fixtures against Chromium of the port's markup, the views'
    `surface` boxes masked since step 5, each through the real hidden window. Found (for the manager): the headless
    compositor's pointer rests at its output's middle and can light a hover at 1.65; a script's focus after a mouse press
    shows no ring (as Chromium) while PaintReference's does; the strip's approved 1 px round borders differed past the
    limit at 1 in Dev Mode's light fixture (the canvas's antialiasing of thin round borders: fixed first on
    `gm2-round-borders`, the manager's word of 2026-11-18, 2,949 pixels → 160); the root scrollbar's thumb is about 15 px shorter in the engine than in Chromium (listed
    there, not fixed). Rebased onto step 7: Q26's rule one (`HeroFlow.Needs`, in step 7's words, the sheet asking it),
    the whole flow tested on the real start screen and sheet. 4472 + 948 = 5420 tests on the GPU and on lavapipe, none
    held (`main` `01d256d`: 4472 + 796 = 5268; 152 new); mutations: the code's 174, all killed (every
    survivor of the first runs a gap, closed), Q26's one rule 10 of 10 (on `c043ad3`), and the sheets' 17, all killed
    (on the border fix, `0eca9e5`). The manager's reading of Q26 (2026-11-19): a hero with a race but no look needs the
    flow even when the race has no looks in the data (Q26 and Q53; the old `needsAppearanceChoice` differs).
  - **GM2 step 4b, the first humanoid's clip library in the repo (2026-11-18, a worker on the branch `gm2-step4b`;
    `Docs/Game/Hero.md`, "How it works", step 4b):** the 34 clips the manager keyed and the user approved, as data in
    `Tools/Models/humanoid/clips/` (byte for byte the hand-over's), built by the manifest's `clips` into
    `Assets/Models/humanoid/clips.glb` and `models.pak` (`models/humanoid/clips`); held to the hand-over's list (a table in
    the tests), a loop's end its start, the stance loops the arms alone, guard and evade ending where their holds begin
    (within 0.4°), the man's lowest point at most 3 mm under the ground (the soles' rest level, found 24 mm under the
    origin: GM2-P22 becomes "the figure's ground"), and Blender's evaluation of every clip on both bodies (68 scenes, on
    frames within 0.005 mm); the first set's ground and in-betweens sent back and re-keyed by the manager (a foot raised by
    its boot's dip, a real kneel, death lying on the ground, clips keyed at every frame linear), death and meditate
    approved again. Six posed figures under `DetailedFigure` (Q60's, after the ink's task) on both drivers; two (the
    swing's hit) owed to GM2-P24's task (a posed mesh's normals the whole object's). The figures' small state machine
    `models/humanoid/machines/figure` (`stand` looped, Q57). The figure mode's `--play` (clips in turn, repeated, one laid
    over another: a stance over the idle needs no engine code) and `--label`; the playing view (12 videos), approved by the
    user on 2026-11-19 ("Yes, it plays right"). Decisions recorded: the user's Q56, Q57, Q59, the manager's
    GM2-P21–GM2-P24. 4645 + 948 = 5593 tests (`main` `1768286`: 4472 + 948 = 5420; 173 new, the engine's); mutations 54
    of 54 killed.
  - **GM2's engine task "the figure's ground" (GM2-P22; 2026-11-20, a worker on the branch `gm2-figure-ground`;
    `Docs/Game/Hero.md`, "How it works", "The figure's ground"; `Docs/Animation.md`):** a clip's bone places scaled by
    the playing body's measure over the body it was keyed on (`ClipBinding.Scale`; the measure a chain of joints in
    `model.animation` version 2, from the animation's extras: the humanoid clips' the left leg, thigh and shin; the woman
    0.968 of the man), exactly 1 on the man (his 35 evaluations the same files), unscaled for a clip without one (M7's,
    Ji'ruan's); Blender's side the same (`Tools/BlenderReference/clip_measure.py`: the reference evaluation,
    `render.py --clip`, `assemble.py`); made-up legs of 0.6 and 1.2 of the man's keep every leg joint at that ratio of
    his place within 0.3 µm. A figure stands by its soles (`Actor.Ground`, the lowest point at rest of its body and
    garments, −23.997 mm on both human bodies; `Actor.Placement`), set by the game's `HeroFigure` and the figure mode,
    Blender's renders and assemblies alike. The woman's lowest point at most 2.43 mm under her ground in any clip (was
    24.11, death's end), held to the man's bounds; her 30 evaluations and the figure scenes made again (the pictures that
    only moved up 24 mm with their camera at most 25 pixels apart, by Blender's rounding: the same picture); a
    seventh assembled sample, the woman kneeling. 4660 + 951 = 5611 tests (`main` `d2752e5`: 4645 + 948 = 5593; 18 new);
    mutations 32 of 32 killed, Blender's side broken 7 ways, 7 killed; the Blender references 242 of 242 byte-equal when
    made again into scratch.
  - **GM2 step 9a, the shared sets and the human in the repo (2026-11-20/21, a worker on the branch `gm2-step9a`, rebased
    on the figure's ground; `Docs/Game/Hero.md`, "How it works", step 9a):** the manager's approved art from his hand-over:
    the twelve files of `Tools/Models/humanoid/` (`as_build` and the four builds, ten faces, 38 hair styles, the beards,
    head pieces and marks; one word changed, the hair beads in the outfit's trim, GM2-P28, agreed), 152 models built (171
    in the manifest, the same bytes twice; `models.pak` 2,170,661 → 10,425,256 bytes), the human's 69 swatches, six bodies,
    82 parts under the approved names in the approved order and the eight presets in `data.pak` (10,653 → 29,642 bytes);
    the user's Q65 as `look.part.model` version 2 (`faces`: a mark's model by face, in the checks, the offers,
    `HeroFigure`, `assemble.py` and the maker), the manager's GM2-P29 in the maker (a colour offered only where the body
    or a chosen part uses it; the body's slots read from its model), GM2-P36 (`look.part` version 2's `order`, "None"
    first) and the user's Q73 (a colour of one swatch shows no row; `maker-half-beast-light` captured again); the presets
    held to the old looks by a table of names; the structural walk over every body, option and face, the human coloured;
    18 samples against Blender (GM2-P30), two close-ups owed to an engine task (GM2-P35, the hair locks' seams up close);
    the ground test over the six bodies (the builds measured: the strong ones lie and kneel under the man's bounds, for
    the manager). Recorded: the user's Q61–Q65, Q73 and the approvals of 9a, the manager's GM2-P25–GM2-P30, GM2-P35,
    GM2-P36. 4660 + 951 → 5266 + 1000 = 6266 tests, on the GPU and lavapipe.
  - **GM2 step 10, the nine race emblems in the repo (2026-11-20 to 22, a worker on the branch `gm2-step10`, rebased on
    step 9a; `Docs/Game/Hero.md`, "How it works", step 10):** the manager's approved art brought in: the builder
    (`Tools/Models/humanoid/emblems/medallion.py`) and the chosen outlines (`chosen.json`, Q66), the nine models byte for byte
    his, in `models.pak` (`models/humanoid/emblems/<name>`); the emblems' colours from the race's accent by one rule
    (GM2-P31) in the game (`Figures/Emblems.cs`, with `Emblems.PaletteOf(data, race)` for step 11's live emblem) and in the
    scripts (`emblems/palette.py`), held alike; their pictures (ten sizes, as the screens lay an emblem out at 1 and 1.65,
    from Blender's 640 px renders scaled down, GM2-P34; `make-emblem-pictures.sh`) in `ui.pak`, chosen per image by a resize
    observer on its device-pixel box, shown by the sheet's seal and the carousel's medallion and strip where the ✦ stood
    (Q71; the dark seal's sepia kept, Q72); the engine's emblems held to Blender's under `ReferenceLimits.Emblem` (Q70; an
    engine item: the line the engine draws where one surface rises from another). Found: the seal's picture is 72 % of the
    button's content box (113.76 px, not 124: step 7's note corrected); a square picture in a round button takes the pointer
    at its corners (`pointer-events: none`). 5266 + 1000 → 5285 + 1084 = 6369 tests, on the GPU and lavapipe.
  - **GM2's engine task "the race packs" (the user's Q77, the manager's GM2-P44; 2026-11-22, the races' worker on the branch
    `gm2-race-packs`; `Docs/Game/Hero.md`, "How it works", "The race packs"; `Docs/Assets.md`, S3-4):** the eight races
    measured as step 9a's method would pack them (about 84 MB in one `models.pak`, 1,592 entries), and on the user's "a pack
    per race": `models.pak` and a `models-<race>.pak` per race, mounted right after `models.pak` in the ordinal order of
    their names (`Application.GamePackFiles`; S3-4 changed with a dated note, `DataMounts`, the editor's game packs),
    `make-models-pack.sh` choosing a model's pack by its file's name (the human's in `models.pak`), `licenses.txt`'s cover
    line, the tests (the pack test packing over a copy of the committed pack, 14 s to 0.6 s). GM2-P44: the hair caps' and
    beards' rims extruded in one order (`kit.extrude_edges`), so a model's build gives the same bytes every time (Blender's
    extrusion ordered its faces by address, the exporter's four-decimal rounding of normals showed it now and then), the
    171 committed models unchanged. Recorded: Q77, GM2-P44–GM2-P46 (GM2-P46 an engine item for GM3). 5289 + 1084 = 6373 tests on the GPU and lavapipe (`main` `b8b2e28`: 5285 + 1084 = 6369; 4 new, the engine's).
  - **GM2's engine task: colour schemes (2026-11-21 and 22, a worker on the branch `gm2-color-scheme`;
    `Docs/Compositing-Port.md`, "Colour schemes"):** the engine honours `color-scheme` as Chromium 152 does (listed by the
    round borders' task as "the theme ignores `color-scheme: dark`": the game's dark screens drew their checkboxes and the
    theme's other parts light). The property (its grammar, inheritance, `only`, the used scheme; `normal` light: the
    engine's documents have no `<meta name="color-scheme">`); the preferred scheme (`prefers-color-scheme` and `light
    dark`), `PlatformBehaviour.PrefersDarkColorScheme`, light unless set, the tests acting as the reference PC, whose
    Chromium prefers dark; system colours, `light-dark()` and Blink's link and focus ring colours resolved at
    computed-value time against the element's own scheme (every value measured on the reference PC: ButtonBorder black and
    white, as Chromium's colour provider gives it, where the engine had `DefaultSystemColor`'s grey); the root's colour and
    `color: initial` white in dark; the user agent's colours from `html.css` and `linux.css`; every native control, the
    spin button, the scrollbars, the focus ring's outer stroke, the search field's cancel images and the canvas (#121212
    under a dark root) in the used scheme; an accent flipping the scheme both ways; the select's list in the select's
    scheme. `ui.pak` made again (`ui/styles/game` keeps `color-scheme` now). Eleven Chromium pages at 1 and 1.65 with
    their computed values, a dark input fixture of pressed states, ten engine tests. Of the suite's 451 comparisons with
    Chromium 6 moved, all nearer (the dark settings screens: `settings-mods-dark` at 1, 677 pixels past 12 levels → 29),
    every other render the same bytes. Found and left (each the same in both schemes): a read-only field painted as
    disabled, inset and outset borders painted solid, Linux's drop-down select background, the search cancel button's
    place and filtering, a text area's and text field's width from `cols` and `size`. Breaks 77, 71 killed and the 4 gaps
    closed and killed, 2 unable to differ. 5347 + 1084 = 6431 tests on the GPU and lavapipe (`main` `e92a634`: 5289 + 1084 =
    6373; 58 new, the engine's).
  - **GM2's engine task "contacts kept" (GM2-P37; 2026-11-21/22, a worker on the branch `gm2-contact`;
    `Docs/Game/Hero.md`, "How it works", "Contacts kept"; `Docs/Animation.md`, "A clip keeps its contacts"):** a clip keeps
    its contacts with the ground on a body other than the one it was keyed on: the clip library names them
    (`model.animation` version 3's `contacts`: the man as the keyed body, the hips, the legs and the arms), and when a clip
    is bound to a skeleton (its body and what it wears, `Skeleton(body, worn)`) its root's place and its chains' turns are
    made again at its key times (`ClipBinding.Contacts`: the hips by the rest of the body, each end by a two-bone solve, then
    rounds where what no end can lift raises the hips and a straight leg that can't reach brings them down; up wins),
    nothing on the man (his 35 evaluations the same files). Blender's side the same (`Tools/BlenderReference/
    clip_contacts.py`: the evaluation, `render.py --clip`, `assemble.py`). Every human body, three made-up ones and the races'
    five scratch bodies within the man's ground bounds (at most 2.23 mm under; were up to 56.29). The worker's stop on the
    rule as written and the manager's answer (the legs' shortfall, the reach pass, the hands): `Docs/Game/Hero.md`,
    "Decisions", GM2-P37. 5347 + 1084 → 5389 + 1086 = 6475 tests, on the GPU and lavapipe.
  - **GM2 step 11, the live figures and the live emblem (2026-11-20 to 23, a worker on the branch `gm2-step11`, rebased
    last on `8e583b6`; `Docs/Game/Hero.md`, "How it works", step 11):** the game's `IHeroViews`, `LiveHeroViews`
    (`Game/Statventure.Game/Figures/LiveViews.cs`), one per screen on the window's `SurfaceViews`: the hero's figure in the
    sheet's portrait panel, the carousel's race and the maker's look, each standing by its soles (`stand`, the figures'
    machine, Q57; the clip library loaded with its keyed body, the contacts kept) in the portraits' view (the user's Q68:
    the front turned to the screen's left, `Portraits.Light`; render.py's framing, `Portraits.CameraFor`), in the game's
    look on its surface's ground; the maker's every change drawn at once in the same view; paused under a window and while
    the game's window is hidden; let go with its screen, its memory given back to the byte; a look the data can't build
    logged once and shown as the panel's ground. The carousel's live emblem: step 10's nine models in their races' colours
    (`Emblems.PaletteOf`), rocking ±35° in 8 s (Q67, Q78), under its own light from the front (`LiveEmblems.SunOf`, 25° left
    and 30° up, measured: Q79), seen by step 10's pictures' camera (Q80); the medallion showing it, step 10's picture or
    the ✦, one at a time. The user's Q69: an empty panel for Dev Mode's enemy-only races. **The engine (the manager's
    GM2-P33):** `Renderer3D` disposable, disposed by `View3D.Dispose` (its skinning arenas, about 3.7 MiB a figure, had
    been kept by every view let go), and `RenderTarget3D`'s 64 MiB shadow atlas made at a view's first shadow pass
    (`Docs/Renderer-3D.md`, "A view's memory"); `View3DMemoryTests`. Against Blender: each screen's figure at 1 and 1.65
    (`make-blender-references.sh` step 8, `assemble.py` assembling the live views' list) under `DetailedFigure`; the nine
    live emblems at 640 px (GM2-P47) under `ReferenceLimits.LiveEmblem` (Q81; the emblems' with missed lines 3.6 % and
    inside pixels one in 3,100, to be tightened with Q70's engine task), their own sizes a measured record. A screen with
    its views: 24–71 MiB and 0.3–0.6 ms a frame on the GPU, 27–34 ms on lavapipe. 5391 + 1131 = 6522 tests on the GPU and
    on lavapipe (`main` `8e583b6`: 5389 + 1086 = 6475; 47 new: 2 the engine's, 45 the game's), none held; mutations 78
    (77 killed, the far plane can't differ), 81 after 9a (80), 29 for the second round (29), 1 after the last rebase (1);
    `assemble.py`'s list rules 4 of 4. Approved by the user 2026-11-22: the three screens and the live emblem.
  - **GM2's task "the keying kit" (GM2-P23; 2026-11-22/23, a worker on the branch `gm2-keying-kit`; `Docs/Game/Hero.md`, "How
    it works", "The keying kit"):** the manager's scratch keying scripts as the repo's kit, `Tools/Models/humanoid/clips/
    kit/`: the clips' keying sources written by plain Python (the ready stance, dense keys, grips from an arm's ways, the
    weapon stances; a module per family of the clip table), baked in Blender 5.2 on the human man built by the family's own
    builders (his skeleton's rest and his boots' every vertex and weight bit for bit the figure the clips were keyed on): the
    legs solved for the feet, the boots kept on the ground, the arms solved for their grips; the 34 approved
    `clips/<name>.json` its output byte for byte (all 34 in about 9 s), held by their sha256 (`keyed.json`). The manager's
    measures as tools (`make-humanoid.sh measure`: wrist bends, forearm turns, jumps, grips out of reach or in the trunk,
    every frame against the ground; `measures.json`) with the family's bounds, the worst the 34 measure (`bounds.json`), and
    `clip-video` (a clip on a floor in the game's look). `HumanoidKeyingKitTests` holds the records and the bounds without
    Blender; `make-humanoid.sh check` runs `keys --check` and `measure --check`. The kit's
    rules broken 35 times, 32 killed, 3 unable to differ; the test's 29 mutations, 29 killed. 5395 + 1131 = 6526 tests on the
    GPU and lavapipe (`main` `76f64a22`: 5391 + 1131 = 6522; 4 new, the engine's).
  - **GM2 step 9b, the races' tools, the elf and the dark elf in the repo (2026-11-22/23, the races' worker on the branch
    `gm2-races`; `Docs/Game/Hero.md`, "How it works", step 9b):** the manager's approved art of 9b–9e: the races' tools
    for all eight (every committed model the same bytes), the elf's 158 models and the dark elf's 102 (its hair and head
    pieces the elf's, the manager's GM2-P45: compared byte for byte but the race's name, then named by its data) in
    `models-elf.pak` and `models-dark-elf.pak`, their swatches, faces, bodies and presets in `data.pak`; both playable in
    the maker, their figures live in the carousel and the maker (step 11's views); the presets and the carousel's live
    figures held to the old looks and to Blender; the user's Q74, Q76 and the approvals, the manager's GM2-P38 recorded.
    6440 + 1177 = 7617 tests on the GPU and lavapipe (`main` `50a749fb`: 5395 + 1131 = 6526; 1091 new: the engine's 1045, each new model's skeleton, rest and weights (780) and each new part of the head following the head alone (248), a build's bones per race and sex (4), each race's body's contacts (12), GM2-P45's (1); the game's 46, the races' Blender samples shaded and inked (40), the live figures against Blender (2) and on the shipped data (3), the maker (1)).
  - **GM2's engine task "the posed normals" (GM2-P24, GM2-P35; 2026-11-22 to 12-02, a worker on the branch `gm2-normals`,
    rebased on `3ec1ac6`; `Docs/Game/Hero.md`, "How it works", "The posed normals"; `Docs/Renderer-3D.md`, "GPU skinning,
    how it's done" and "Cel shading, the band's ramp"):** the four comparison samples left out back under `DetailedFigure`
    as it is, each cause proven first. A skinned mesh's normals by Blender's rule: its glTF importer's custom normals,
    kept in each smooth fan's space and turned with it (`CornerFans` at load, `normals.comp` each frame; ported from
    Blender 5.2.0's `mesh_normals.cc`); the man's posed normals within 0.23° of Blender's (mean 1.31° before). The band's
    ramp left off a triangle lit at its three corners (mesh.vert's `vLit`, `litThroughout`; no device feature). The geared
    man's and woman's swing at its hit (edge pixels 179 → 83 / 85, 166 / 169 → 64 / 68 on the GPU / lavapipe, the limit
    157), step 5's red woman up close with the Ranger's long hair again and the twin braids up close (inside pixels 31 / 39
    → 6 / 6, 26 / 22 → 10 / 9, the limit 24); every other 3D comparison nearer Blender or the same but five by a hair.
    `CornerNormalsTests` (the test model `normals.glb` against Blender's evaluated corners, `evaluate_normals.py`).
    6454 + 1179 = 7633 tests on the GPU and lavapipe (`main` `3ec1ac63`: 6440 + 1177 = 7617; 16 new: the engine's 14,
    `CornerNormalsTests`' 10 and the two swings at their hit shaded and inked, the game's 2, the twin braids up close
    shaded and inked), none held; the full suite on lavapipe 615 → 651 s (`main`'s and the branch's, one after the
    other); mutations 27 + 22 + 4 (28 killed, 4 whose text had gone, 4 left, each accounted for); `make-humanoid.sh
    check` 474 models, 34 clips and their measures the same; the real folders untouched.
  - **GM2 step 9c, the dwarf and the hobbit in the repo (2026-11-23 and 2026-12-02, the races' worker on the branch
    `gm2-races`; `Docs/Game/Hero.md`, "How it works", step 9c):** the dwarf's and the hobbit's 158 models each in
    `models-dwarf.pak` and `models-hobbit.pak` (none shared: GM2-P45's comparison), their swatches, faces, bodies and
    presets in `data.pak`; both playable and live; the presets and the carousel's live figures held to the old looks and
    to Blender; the slot `shirt` (GM2-P40) and the manager's GM2-P49 (a race's titles of its colour rows, `colourTitles`,
    `race` version 2 with version 1 frozen). 7722 + 1227 = 8949 tests on the GPU and lavapipe (`main` `7c343cb4`: 6454 + 1179 = 7633; 1316 new: the engine's 1268, each new model's skeleton, rest and weights (948) and each new part of the head following the head alone (304), a build's bones per race and sex (4), each new body's contacts (12); the game's 48, the races' Blender samples shaded and inked (40), the live figures against Blender (2) and on the shipped data (2), GM2-P49's (4: a version-1 race read, the titles' checks, the shipped races' titles, the maker's rows)).
  - **GM2 step 9d, the lizardman and the Merfolk in the repo (2026-12-02 and 03, the races' worker on the branch
    `gm2-races`; `Docs/Game/Hero.md`, "How it works", step 9d):** the lizardman's 126 models and the Merfolk's 182 (its
    hair and head pieces the human's, GM2-P45) in `models-lizardman.pak` and `models-merfolk.pak`, their data in
    `data.pak`; the slot `skin.belly`, the races' own crests, tails and scales; both playable and live, held to the old
    looks and to Blender, the Merfolk Saltbraid's comparison owed to an engine task (GM2-P50); the user's Q83, Q84 and
    GP-11j recorded. 8958 + 1270 = 10228 tests on the GPU and lavapipe (`main` `56bd03c7`: 7722 + 1227 = 8949; 1279 new: the engine's 1236, each new model's skeleton, rest and weights (924), each new part of the head following the head alone (260), each tail following the hips alone (36), a build's bones per race and sex (4), each new body's contacts (12); the game's 43, the races' Blender samples shaded and inked (38: the Saltbraid's two owed), the live figures against Blender (2) and on the shipped data (2), the owed comparisons counted (1)). Open: the tails in `death`, Q83's commit, the Saltbraid's engine task.
  - **GM2 step 9e, the Half-Beast and the Goliath in the repo (2026-12-03, the races' worker on the branch `gm2-races`;
    `Docs/Game/Hero.md`, "How it works", step 9e):** the Half-Beast's 150 models (its hair and head pieces the human's,
    GM2-P45) and the Goliath's 230 in `models-half-beast.pak` and `models-goliath.pak`, their data in `data.pak`; the
    slots `fur` and `fur.tip`, the Half-Beast's ears and tails; both playable and live, held to the old looks and to
    Blender; the user's Q85, Q87 and Q88 recorded (the hound's ears reworked after approval, in this step). All nine
    playable races in: GM2 step 9 done. 10482 + 1314 = 11796 tests on the GPU and lavapipe (`main` `cd50639f`: 8958 + 1270 = 10228; 1568 new: the engine's 1524, each new model's skeleton, rest and weights (1140), each new part of the head following the head alone (332), each tail following the hips alone (36), a build's bones per race and sex (4), each new body's contacts (12); the game's 44, the races' Blender samples shaded and inked (40), the live figures against Blender (2) and on the shipped data (2)). Open: Q83's commit, the Saltbraid's engine task (GM2-P50), Q82's
    tightening.
  - **GM2-P50's task, the figure joined for Freestyle (2026-12-03, a worker on the branch `gm2-ink-contact`;
    `Docs/Game/Hero.md`, "How it works", "The figure joined for Freestyle"):** the Saltbraid's owed comparison back with
    no engine change. The cause, proven before anything changed: the reference harness (`render_scenes.py`, `bake_model`)
    joins a figure's parts into one object for Freestyle, and for bodies whose names sort after the glTF importer's
    bone shape ("Icosphere", which can't be selected; Blender sorts names case-insensitively: the lizardman's and the
    Merfolk's) the join was cancelled with a warning alone, so each part was a Freestyle shape of its own and a part over
    another was outlined (3 px against the engine's 1.8 px inner line). The harness fixed (a cancelled join an error);
    the two races' 22 ink references made again, everything else of the references byte-equal (467; on the tree rebased on step 9e all 533, its races never affected); the Saltbraid's
    unlike ink 9.66 → 0.68 % on both drivers, the two races' worst now 0.87 %; `AssemblyTests.Owed` removed. The user's
    Q86: the thin line. 10482 + 1315 = 11797 tests on the GPU and lavapipe (`main` `5b6907d1`: 10482 + 1314 = 11796; the
    Saltbraid's two comparisons back, the owed count's test gone).
  - **GM2's Q83, true sizes in the race carousel (2026-12-03, the races' worker on the branch `gm2-races`;
    `Docs/Game/Hero.md`, "How it works", "Q83: true sizes in the carousel"):** every race's figure in the carousel at one
    scale, the tallest's (the Goliath's) framed as a figure alone, on one ground line; the maker's and the sheet's figure
    filling its panel as before; `assemble.py` frames the same from the data (`among`); the carousel's ten live
    comparisons rendered again, under their own limits (the user's Q89: `ReferenceLimits.CarouselFigure`, the edges' mean
    4.8). 10482 + 1318 = 11800 tests on the GPU and lavapipe (`main` `5abb0fc2`: 10482 + 1315 = 11797; 3 new, the game's: the carousel's true sizes on the shipped data (1), the carousel's limit set and the ten samples it holds (1), its widened limit's bite (1)). Open: Q82's tightening, step 13's final pass.
  - **GM2-P51's task, a build never runs stale compiled shaders (2026-12-03/04, a worker on the branch `gm2-shader-build`;
    `Docs/Renderer-3D.md`, "The shaders' build"; `Docs/Game/Hero.md`, "How it works", "The shaders' build"):** the trap
    met on 2026-12-02 and 03 (a worktree's older `Shaders/Bin` embedded by a plain build: every 3D test faulted the PC's
    GPU, the test host crashed on lavapipe) closed. Every build of the engine compiles its shaders before it embeds them
    (the compiler a `ProjectReference` for the build's order only, the target `CompileShaders` first in
    `PrepareResources`), by content (a manifest beside the binaries, embedded with them: each binary's hash with its
    source's, the includes', the compiler's settings; file times don't count), one compile of the folder at a time, a
    stage that doesn't compile failing the build; the tests stop before any GPU work when the embedded shaders aren't the
    sources' (a module initializer in both test projects). The scripts' compile steps gone (`build.sh`, `build.ps1`,
    `publish.sh`, `publish.ps1`, `end-to-end.sh`, `play-figure.sh`, `mutate.py`), their commands unchanged; nothing new
    to install. No shader, limit or picture changed: the compiled bytes are main's in `Shaders/Bin`, in the engine and in
    the four packages. 10503 + 1318 = 11821 tests on the GPU and lavapipe (`main` `6acf026c`: 10482 + 1318 = 11800; 21 new, the engine's: the compiler's rules and the tests' check, `CompiledShadersTests`).
  - **GM2's Q90 and Q82, the cel shading at each sample and the limits tightened (2026-12-04, the races' worker on the
    branch `gm2-races`; `Docs/Renderer-3D.md`, "Cel shading at each sample", "Reference harness", "Q82's tightening";
    `Docs/Game/Hero.md`, "How it works", "Q90 and Q82"):** the cel-shaded meshes are shaded at each MSAA sample where the
    device has sample-rate shading (the inputs per sample, the band a hard step there as each of Blender's samples has
    it; the ink's surface record and the hatching read at the pixel's centre), once per pixel as before where it hasn't
    (`mesh_cel_pixel.frag`, chosen at startup; the tests' second device runs as one); terrain and water as they were.
    The line the band drew down the lizardman's legs is gone, every shading comparison against Blender is nearer it or
    the same, no line comparison moved; the frame's cost on the PC's GPU 20–30 % on a cel view. Then the user's Q82 on
    the corrected pictures: `DetailedFigure`, `CarouselFigure`, `Emblem` and `LiveEmblem` tightened, each value by the
    rule (M6's where no sample measures past it). 10517 + 1335 = 11852 tests on the GPU and lavapipe (`main` `93f97c3a`: 10503 + 1318 = 11821; 31 new: the engine's 14, `CelPerSampleTests`; the game's 17, `BandLineTests` (9) and the bite tests' new rows (the emblems' three, the live emblems' five)).
  - **GM2 step 13, end to end, the packages and the Windows items (2026-11-23 to 12-04, a worker on the branch
    `gm2-step13`, rebased last on `61290b2f`; `Docs/Game/Hero.md`, "How it works", step 13):** the game's check option
    `--do click=<selector>|type=<text>|key=<keys>` (the manager's GM2-P48, `Game/Statventure.Game/CheckInput.cs`): input
    given to the page through the document's own input path, one step a frame after `--run`, each logged, a click waiting
    up to 15 s for its element to be there, laid out, visible, enabled and not covered. The log lines the flow reads
    (`HeroLines`: a look and a hero's numbers in one form each; `[Maker]`, `[Sheet]`, `[Ui]`, `[Figures]`).
    `end-to-end.sh`'s new hero's flow over the nine playable races, planned from the shipped packs by the game's
    `HeroFlowPlanTests` (16 flows: the human's eight presets, the other eight alternately a man and a woman with the dwarf
    and the lizardman men, each race's own parts and every beard offered changed; made, levelled in Dev Mode, continued;
    Dev Mode's carousel through all 28 races; the maker's refusals) and read from the log: 639 of 639 on the GPU (425 s)
    and on lavapipe (784 s) on `2026.12.4.2`. Found and fixed on the way: the flow failing on `main` since GM2 step 8 (two
    of GM1's runs) and the sheet's seal opening Dev Mode's carousel below the sheet (`DevModeSealTests`). The package
    check's rules for the game's packs (mounted by their names, opened as the engine opens them, an entry, at most
    100 MiB; the self-test 119 → 145 breaks); "Windows check" item 11 (GM2's, (a)–(h)) and `Docs/Game/Hero.md`'s "Checks
    by hand on Linux" (eight items). 10517 + 1375 = 11892 tests on the GPU and lavapipe (`main` `61290b2f`: 10517 + 1335 =
    11852; 40 new, the game's: `CheckInputTests` (18), `GameOptionsTests`' `--do` (14), `HeroLinesTests` (5) and
    `HeroLinesFigureTests` (1), `HeroFlowPlanTests` (1), `DevModeSealTests` (1)), none held; mutations 77 + 11 + 6 on
    the final tree, 93 killed, one that can't differ (the `--do` steps given after the page's update); the package
    check's rules 14 of 14 killed; the flow's 57 breaks caught on each driver's logs; the real folders untouched.
  - **GM2 done (2026-12-04, 10517 + 1375 = 11892 tests):** GM2 ran from 2026-11-15 (the user's go) to 2026-12-04 on
    `Docs/Game/Hero.md` (the user's GM2-1–GM2-8, GP-8, the detail round Q1–Q42 and the questions from the steps,
    Q43–Q90; GP-11 with GP-11a–GP-11j for the models after GM2; the manager's GM2-P1–GM2-P52; nothing open).
    On `main`, each one commit, from the design (`8a761b57`) to step 13 (`3c477eef`): the thirteen steps (9 as 9a–9e),
    the keying kit (GM2-P23), the engine tasks beside them (the engine fixes, thin rounded borders, the ink's depth
    allowance, the figure's ground, colour schemes, the race packs, contacts kept, the posed normals, GM2-P50's join,
    GM2-P51's shader build, Q90's cel shading at each sample with Q82's limits) and Q83's true sizes (the entries above,
    "GM2 started" to "GM2 step 13"), and GP-11's docs with the look study (`56bd03c7`; `Docs/Game/Style.md`). What it
    gives: the character sheet with the hero's live 3D figure, the actor
    record and its rules matching the old game through its oracle, the 28 races' records, the race carousel and the
    character maker, `save.game` v2, the game's look, the humanoid rig family with its 34 clips, all nine playable races
    with their looks in a models pack each, the nine emblems and GM2's seven sounds; its looks, clips and sounds approved
    by the user. The full suite passes on the GPU and on lavapipe: 10517 + 1375 = 11892 tests, none held (GM2 started at
    4695; step 13's runs on its final tree `f4e37c3e`, which differs from `3c477eef` in docs only); the end-to-end flow,
    with GM2's new hero's flow over the nine races, 639 of 639 on both; the packages at `2026.12.4.2`: the game's Linux
    archive 113.1 MB (64 files) and Windows 109.2 MB (57), the editor's Linux 41.9 MB (51) and Windows 38.1 MB (44);
    mutations: every list killed or its survivors accounted for (each entry above); the player's real folders unchanged
    (each entry above). Recorded at GM2's close: as a small task, the hair styles' zero-area triangles ("Small tasks left
    from earlier milestones"); the user's Q75 (2026-11-21), built by step 9d but recorded nowhere until then, and the
    manager's GM2-P48 and GM2-P51 in the decisions index above. Not checked: Windows ("Windows check", item 11, GM2's
    own, and item 1's shader build), a real window (`Docs/Game/Hero.md`, "Checks by hand on Linux", eight items, none
    run). Ticked under `Docs/Game-Plan.md`, "Milestones", on the user's word (2026-12-04, the question tool: "Tick it
    now (Recommended)"; `Docs/Game/Hero.md`, "Decisions", "GM2's tick"; docs only, the branch `gm2-tick`); GM3 waits for
    the user's go.
  - **GM3 started: the design doc (2026-12-04, docs only, on the branch `gm3-design` from `2c652631`):** the user's go for
    GM3 ("Go ahead") and GM3-7 (armour and items in the anime style too, the rarity ladder kept; `Docs/Game-Plan.md`,
    "Decisions for GM3"). `Docs/Game/Arms.md` written from two surveys made that day for the manager (the rules, the data
    and the screens; the engine and the art), checked against the code of the old game and the port: the user's detail
    round Q1–Q16 the same day (Q15 not the recommendation), three picture questions open (O1–O3), the manager's
    GM3-P1–GM3-P38, the boundary, the method, the design and 21 steps in five waves, the springs first. Found: Exotic
    armour is Mythilium, not Exium; `artifactEffectLabel` labels 110 kinds, 96 in GM3's data and 89 new to the port;
    `LOGOS` 11, `PALETTES` 50; extra rune slots by chance; a fifth old check (`masterwork-rarity-browser.js`); the item
    rules outside `app.js` 3222–4737; about 5.2 million weapon part combinations a level (so the oracle covers each part
    once); `save.game`'s layout signature holds its `hero` field's default as JSON, so `actor.sheet` v2's gear raises
    `save.game` to v3 (GM3-P30). `Docs/Game-Plan.md`'s GM3 section corrected, its open items of Q59 and GP-11 answered,
    `Docs/Game/Style.md`'s ten questions marked. No code changed, nothing run. Step 1 (the springs) started the same day
    on `gm3-springs`.
  - **GM3 step 3, the forge's tables as records (2026-12-04 to 12-05, a worker on the branch `gm3-step3`):** the old
    `forge-engine.js` tables as the game data library's records (`Game/Statventure.Game.Data/Forge/`: the eleven kinds,
    their parts and three helpers, 21 record types at v1 under the layout guard; `ForgeTables` reads them in the old
    orders), 220 entries in `Assets/Data/data/forge/` written by the game's tests' converter
    (`STATVENTURE_FORGE_DATA=write`) from the new oracle module `forge-tables` and each held to its old table entries, the
    masterworks but their effects (the manager's GM3-P44: step 8's); Q10's checks, the masterworks' shapes by the role in
    each place (Q10 corrected 2026-12-04, told to the user: the literal reading refuses four old masterworks); an `order`
    on every kind (GM3-P45), held to the old id lists; `data.pak` made again (596 entries); the editor's eleven kinds (the
    entry list's goldens with `data/forge` recaptured, list-marks 860 px tall). 10519 + 1414 = 11933 tests on the GPU and
    on lavapipe (41 new); mutations 72 killed of 73, one equivalent; the end-to-end flow 639 of 639 on the GPU (428 s)
    (`Docs/Game/Arms.md`, "How it works", step 3).
  - **GM3 step 1: the springs in the engine (2026-12-05, on the branch `gm3-springs`):** spring chains swung by
    `VRMC_springBone` 1.0 with its cone and hinge limits (GM3-P47) and the ground's plane, held to three-vrm 3.6.1 run
    in Node within 1e-9 m (8.4e-14 m measured; its bone length the specification's, GM3-P39), then the engine's last
    pass turning a tail left inside a collider or under the ground out of it (GM3-P48); a figure's springs at a fixed
    1/60 s step with the carry, the blend and the body between frames, the seek's and a new chain's replay
    (GM3-P40–GM3-P43); `ModelNode` v3 with the chains, colliders and limits from the joints' extras, the presets as
    `spring.preset` records; the ground, the contacts and the clips leaving the chains out (GM3-P7); the sandbox's
    `--springs`; the nine models packs made again for `model.node` v3 (GM3-P52); three-vrm's MIT notice in the source
    (GM3-P53), its licence text in the packages and the credits row left to step 23 with the scroller's end (GM3-P57).
    10656 + 1414 = 12070 tests on the GPU and on lavapipe (137 new); mutations 113, all killed; the end-to-end flow 639
    of 639 on the GPU (433 s) (`Docs/Animation.md`, "Spring bones"; `Docs/Game/Arms.md`, "How it works", step 1).
  - **GM3 step 2, the fit bodies in the repo as mannequins (2026-12-04 to 06, a worker on the branch `gm3-step2`; paused
    overnight on the user's word):** the Blender family `Tools/Models/anime/` (`Docs/Game/Arms.md`, "How it works", step
    2; its README) from the manager's approved builders, with its manifest and `Tools/Scripts/make-anime.sh build |
    check | render`: the six fit bodies as mannequins (one tone through the palette slot `mannequin`, GM3-P46's warm
    light grey; no face or hair; the game's skeleton, the women's bust bones) and the fit woman's long hair
    (`parts/hair/long/human-female-average`, its 26 chain bones) in `Assets/Models/anime/`, each piece exactly the
    approved `.blend`'s and every model built twice to the same bytes; the women 102,768 triangles, the men 103,568, the
    hair 45,368. The lighten trial for GM3-P24 (the woman with her hair about 18.7k and 24.9k triangles at two battle
    levels, nothing shipped) and the 34 clips measured on the bodies in the engine (the women's right shoe 10.6–11.7 mm
    under the ground in `meditate`; the right hand into the top in `bow`, `swing` and `thrust`; the locks through a
    forearm; the "hand in the bust" and "shoes 5 cm off" not seen) recorded as findings, the clips unchanged. The
    manager's GM3-P49 (the fit models double-sided) and GM3-P50 (the spring extras step 5's; `anime/` left out of the
    models packs by `HumanoidPackTests` and `make-models-pack.sh`, `models.pak` unchanged). Recorded with it: the
    manager's GM3-P51 (the second hand's grip, step 22) and step 23's entry (GM3-P57), the user's Q17–Q21, the docs'
    "private" corrected (the repo public on purpose, 2026-12-05). 10686 + 1414 = 12100 tests on the GPU and on lavapipe
    (30 new); mutations 35, all killed; the end-to-end flow not run (nothing it passes through changed: every models
    pack the same bytes as `main`'s).
  - **GM3 step 7, `ForgeRules` (2026-12-05 and 06, a worker on `gm3-step7`):** the old `forge-engine.js` without
    reforge, the legacy items and the tower's id edits as plain functions of the forge's records and a draw source
    (`Game/Statventure.Game.Data/Forge/ForgeRules*.cs`): the curves and odds, the part options and picks, the four
    generators and `armCharacter`, every id grammar both ways, the totals and prices, the names and texts, the built
    items (their own spell effects in the forge's form and their masterwork by key, the `effect` list left to step 12:
    the manager's GM3-P54), the templates and the natural weapons. Held to seven new oracle modules (Node over FE,
    13,568 cases, 7.8 MB committed, each file under 3 MB, made twice byte for byte); the generators replay each case's
    recorded draws and take every one. No data, record layout or pack changed, no screen, so no end-to-end run.
    10686 + 1425 = 12111 tests on the GPU and on lavapipe (11 new); mutations 156 killed of 168, 12 that can't differ
    (`Docs/Game/Arms.md`, "How it works", step 7, with the old game's oddities ported as they are). Recorded with it:
    the user's Q22 (Elven's weapons approved, 2026-12-06).
  - **GM3 step 8, artifacts, key items and the effect kinds (2026-12-05 and 06, a worker on `gm3-step8`):** the old
    `artifacts.json` and `key-items.json` as the records `item.artifact` and `item.key-item`
    (`Game/Statventure.Game.Data/Items/`), 85 and 5 entries in `Assets/Data/data/items/` written by the game's tests'
    converter (`STATVENTURE_ITEM_DATA=write`) and each held to its old entry; the `effect` union at v2 with 103 new
    subtypes, 126 in all, every one of the 110 kinds `artifactEffectLabel` names labelled as the old one (GM3-P55),
    `spell-cost-percent` and `spell-power-percent` v2 with the forge's fields (GM3-P56; the cost's Help corrected: the
    amount is taken off); the masterwork artifacts' levels, the artifact fold (`ArtifactSheetTotals`; step 12 wires it),
    the masterworks' `effects` (GM3-P44, v1 in place); the oracle's new module `artifact-rules` (0.99 MB); `data.pak` made
    again (686 entries); the two kinds in the editor (the entry list's goldens with `data/items` recaptured); GM2's
    copies of the race files written again with GM2's switches (the manager's GM3-P59). 10688 + 1489 = 12177 tests on
    the GPU and on lavapipe (66 new); mutations 114 killed of 115, one equivalent; the end-to-end flow 639 of 639
    (`Docs/Game/Arms.md`, "How it works", step 8). Recorded with it: the manager's GM3-P55 and GM3-P56 (2026-12-05) and
    GM3-P59 (2026-12-06), the user's Q23 (Boreal Bolt's weapons approved) and Q24 (step 2's mannequins match the
    approved fit models), 2026-12-06.
  - **GM3 step 23: the scroller's end as Chromium's; three-vrm and three.js credited (2026-12-06, on the branch
    `gm3-step23`):** a scroller and the page stop at Chromium 152's largest offset, its contents and its visible size
    each a whole number of device pixels before the one is taken from the other
    (`PaintLayerScrollableArea::MaximumScrollOffsetInt`; `LayoutBox.MaxScrollOffset`), held to Chromium on three new
    pages at six scales (`ScrollEndReferenceTests`, 43); no other comparison moved. three-vrm 3.6.1 and three.js 0.187.0
    credited after Chromium (GM3-P53, GM3-P57, GM3-P58: three.js's MIT licence at the head of `SpringMath.cs`), their
    licence texts in all four packages, the listings, the credits' and the Abouts' captures made again (39 components).
    10731 + 1489 = 12220 tests on the GPU and on lavapipe (43 new); mutations 26, 21 killed, 5 standing (four that
    can't differ, one no game screen shows today); the end-to-end flow 639 of 639 on the GPU (454 s)
    (`Docs/Compositing-Port.md`, "Where a scroller ends"; `Docs/Game/Arms.md`, "How it works", step 23).
  - **GM3 step 6, the tones and the ink for new-style models, their own shadows (6b) and their glow (6c) (2026-12-06 and
    07, a worker on the branch `gm3-step6`):** new-style models (a palette marked new-style) draw in the study's look (GM3-P14–GM3-P17, O1):
    each material's lit and shadow tones, its band edge in each draw, a hard highlight following the view (GGX, built in
    the harness's shader nodes from the same formula) and its glow; no hatching by the material flag; the warm brown ink
    `#43282a` (`render.style` v2's `newStyleInk`; the game's look written again, `data.pak` made again) and lines where
    materials meet (`Model.FeaturesOf`'s boundary bit; the harness's Freestyle material boundaries); ink widths per view
    as each view's style has them. Their own shadows on every view (O2, 6b): one sharp 2048² map a view (16 MiB, only
    when something receives them) round the new-style items' groups, the lookup moved by EEVEE 5.2's rule and Blender's
    shadow texel radius, at least 0.6 of the map's texel (thin locks). Their glow (6c, the user's Q28, GM3-P60): step
    9's `compose.py` in the engine, the glowing parts drawn again over black (held out only by what lies in front),
    taken as sRGB and blurred as Pillow at the view's `newStyleGlow` (`render.style` field 16; 4.7 times the view's
    outline, the user's Q30: 14 px in the game's look) and 0.3 of it, screened in 8-bit levels over the whole view after
    the lines; the harness lays its references on by the same rule; the lizardman's glow unchanged.
    M6's decisions amended for new-style models ("Decisions for M6"). The test item `new-style-item.glb` in three views
    and beside GM2's shapes, the fit woman with her hair from the front and from behind, and the test blade
    `new-style-blade.glb` with its glowing rune (perspective, partly hidden by an old-style sword, orthographic), held to
    Blender under M6's limits, none changed; GM2's references unchanged. The user's Q25–Q28 answered step 6's report
    and Q30 its glow's spread, all as recommended; Q29 (Abyss's weapons approved, step 9's) recorded with it.
    10776 + 1489 = 12265 tests on the GPU and on lavapipe (45 new); mutations 82, 76 killed, 5 standing (three that
    can't differ, one the drivers make alike, one under every limit), 1 withdrawn with the rule it broke; the end-to-end
    flow 639 of 639 on the GPU (447 s) (`Docs/Renderer-3D.md`; `Docs/Game/Arms.md`, "How it works", step 6).
  - **GM3 step 12, the item rules and the gear in the save (2026-12-11, a worker on `gm3-step12`):** `ItemRules`
    (`Game/Statventure.Game.Data/Items/ItemRules*.cs`): the old `getItem` and `unavailableItem` for every family, a
    forged item's `effect` list (its masterwork's, then its own spell effects as v2 subtypes, GM3-P54) with the forge's
    label branch, power, accuracy, crit, the equipment's defence, caps, HP percent and Speed lock, the equip rules with
    their messages, the favourites, the labels, prices, availability and details' rows; the helpers of `shop-engine.js`
    and `combat-engine.js` (GM3-P34, `ShopRules`, `CritRules`). Held to two new oracle modules, `item-rules` (in the old
    page, 609 cases, 3.08 MB) and `item-helpers` (Node, 1,345 cases), equal on every case. The gear: `actor.gear` and
    `actor.equipment` v1 as field 12 of `actor.sheet` v2 (v1 frozen), unset meaning none, so `save.game` stays at v2 and
    its layout and fixtures unchanged (GM3-P30 amended: a frozen version's nested fields are the current types); fixtures
    of both; a GM2 save opens with no gear; on open the favourites each once and the slots the race can't wear emptied
    (GM3-P31, a log line of its own), the checks refusing worn ids not carried and a two-handed off hand. The sheet's two
    seams (`ItemRules.Context`). The old checks' item and sheet halves as twelve tests. The editor's `LibraryKinds` 170.
    10776 + 1514 = 12290 tests on the GPU and on lavapipe (25 new), tested on `ccc853ba`; mutations 101, 99 killed, 2
    that can't differ (`Docs/Game/Arms.md`, "How it works", step 12).
  - **GM3 step 10, the painter's long lists (2026-12-11 and 12, a worker on the branch `gm3-step10`):** the engine
    item "The painter paints every row of a scroll container" (Q12). The painter culls as Blink 152 (`UI/Paint/CullRect.cs`,
    `UI/Paint/UiPainter.Culling.cs`): a scroller's contents within its view grown by 4000 device px × the expansion
    ratio along the axes it scrolls (the user's scroller whose contents overflow; a small one by 1024; the page
    itself), a clip cutting it, a fast layer (will-change, sticky) growing it, a transform mapping it, none under a
    pixel-moving filter or a running transform animation; a layer, a box in flow, a line and an item whose ink misses
    it left out, the ink bounded by the painter itself. Blink's expansion kept (without it Chromium's layer bounds
    aren't the engine's). 2,021 rows 4.14 ms a frame on the GPU (`main`: 15.91), 10,000 19.39 (154.32).
    With it the manager's GM3-P67: the canvas's coverage atlas, cleared in the middle of a frame when full (spoiling
    the frame's earlier draws: the old game's shop lost glyphs, 889 pixels past 24 levels at 1), now takes pages past
    its budget and is cleared at the next `Canvas.Begin` (`Canvas/TextureAtlas.cs`); the shop has none past 24 levels.
    Every picture both test projects read back hashed on `main` and with the change: 685 of 687 the same bytes on each
    driver, the shop at 1 and 1.65 the two that moved; no golden, limit or tolerance changed. Three engine differences
    found beside it left open (`Docs/Notes.md`). 10838 + 1514 = 12352 tests on the GPU and on lavapipe (62 new),
    tested on `64923c1b`; 93 breaks, 87 caught and 6 accounted for (`Docs/Compositing-Port.md`, "What the painter
    paints"; `Docs/Game/Arms.md`, "How it works", step 10).
  - **GM3 step 5, the springs on the figures (2026-12-06 to 12, a worker on the branch `gm3-step5`):** step 1's springs
    on the game's figures and the fit bodies. The models: one writer for the extras
    (`Tools/Models/humanoid/springs.py`); the colliders fitted from each body's own mesh, a node's colliders a list
    (GM3-P62, `model.node` 4); the fit bodies built again with the hands closed round the grip, the bust's two chains
    and the long hair's seven; the test skirt and cape on the average woman, every joint hinged (Q31), the skirt's soft
    front 4.5 cm out and the cape 3 cm (Q40, Q41), the yoke on the body's skin (GM3-P63), the neighbouring chains tied
    (Q44, Q71, GM3-P66); GM2's 72 tails on chains with their bodies' colliders (Q3, Q85: death without the lift), the
    nine models packs made again. The data: the tails' five presets in `data.pak` (`data/springs`). The engine: every
    1/60 s step in two solver parts (Q43, GM3-P65), a seek's replay rising from the body's rest (GM3-P61), the broad
    phase (GM3-P64), a held item's own chains, `Actor.Drawn()`; the sheet's, the carousel's and the maker's figures
    swing their tails. Measured: the cover, the hinges, the cost, the body through the cloth (`FigureMeasure`); held to
    Blender once with the springs on (`humanoid-lizardman-tail-swung`, GM3-P6). The user's Q31, Q40–Q44, Q70 and Q71. At
    the finals the references were brought up to the step on the manager's word (the editor's tree with `data/springs`:
    `EntryListTests`' lists, 16 editor goldens, `list-marks` 900 px tall; step 6's fit woman's four Blender goldens from
    this step's models); no limit or tolerance changed. 11144 + 1515 = 12659 tests on the GPU and on lavapipe (307 new),
    tested on `2dbe3a6d`; breaks: 81 mutations, 79 killed and 2 that can't differ; 22 model and data breaks, all killed
    (`Docs/Game/Arms.md`, "How it works", step 5; `Docs/Animation.md`, "Spring bones").
  - **GM3: the answers from the art steps and the manager's scratch tools (2026-12-12, docs only, on the branch
    `gm3-docs-answers` from `6e186471`):** the user's answers to the manager's art steps recorded in `Docs/Game/Arms.md`
    ("Questions from the steps"), grouped by where they came from: step 9's (2026-12-11) Q32–Q39 (Hellmade's weapon
    parts approved; Hearthforge's rejected as first drawn, made heavier with straight double-edged blades and approved
    without the temper colours; Outlaw's look, ladder and approval), Q45–Q55 (the casters' parts) and Q56–Q63 (the club,
    the arrows, the weapons in GM2 heroes' hands), and step 13's (2026-12-11 and 12) Q64–Q69 (Roundtable first, the
    whole outfit, helmets as the old game's, Roundtable's blue tabard from rare; its armours and shields approved) and
    Q74–Q81 (Dwarven's rejected, reworked and approved; the Church of Talos's design). Step 9 marked done in the
    manager's scratch (2026-12-11; into the repo by step 18) and step 13 running (the Church's approval next); a new
    section, "How it works", "The manager's art in scratch": where it lives (only on the PC, out of a cloud session's
    reach), the pinned Blender 5.2.0 under `claude-work/blender.lock`, the manager's tools one a line, the approved
    sheets in the `for-user/` folders and what step 18 must take from them (also in step 18's entry). The decisions' and
    questions' ranges brought to GM3-P67 and Q81 (this file's "Current task", brought up to date on the manager's order,
    and its decisions index, `engine/CLAUDE.md`, `Docs/Game-Plan.md`, "Decisions for GM3"). No code changed, nothing
    run.
  - **GM3 step 11, composite items (2026-12-12, a worker on the branch `gm3-step11`; done):** the engine's items made of
    parts (`ItemPart`, `ItemAssembly`: each part joined at a named node of the item or an earlier part, as an object
    parented to it in Blender), a palette per item, part and garment, an item's size about its grip
    (`Socket.ItemTransform(..., scale)`, its parts and chains with it), a node following a socket of the wearer by
    state (`ItemFollow`: Blender's Copy Location by a weight the stack mixes as a channel, `AnimationStack.MixAt`) and a
    part aimed at another's node (`ItemAim`, Blender's Damped Track) drawn while followed. The game: `race.itemSize`
    (v3; the user's Q82; the nine playable races' numbers; `data.pak` made again), the tones on `forge.material`,
    `forge.maker` and `forge.rune` v2 (GM3-P68), the palettes by step 9's rule (`ItemPalettes`; the glyphs at 0.6,
    Q84), a forged weapon's figure from the records through a seam for step 18's part models (`ItemFigures`; a bow's
    nock and arrow, Q83), the hero's figure taking such items at its race's size. Held to Blender: six new gear scenes
    (a sword of three makers' parts, a bow in `hold-bow`, `bow` and fades, a sword and shield on the hobbit and the
    Goliath) and one rendered scene (two metals on the fit woman). The editor's `LibraryKinds` 172. Mutations 90, all
    killed (4 by tests added for them). The user's Q82–Q84 and the manager's GM3-P68 and GM3-P71. 11174 + 1529 =
    12703 tests on the GPU and on lavapipe (44 new), tested on `29cbdef1`; the end-to-end flow 639 of 639 on the GPU
    (521 s) (`Docs/Animation.md`,
    "Composite items"; `Docs/Game/Arms.md`, "How it works", step 11).
  - **GM3 step 15, the inventory and the details (2026-12-12, a worker on the branch `gm3-step15`; done):** the old
    inventory window (`Game/Statventure.Game/Screens/Inventory/`, `Assets/UI/styles/inventory.css`) as a game window:
    the rows in pack order with their copies, the seven filters, a slot's items when opened for one (`open-inventory
    [slot]`), ★/☆ through `ItemRules`, the equip buttons running step 16's `equip-item`, Dev Mode's "+" step 17's
    `open-item-catalogue`, and the details of every family, each written as the old functions write it with step 12's
    texts; the pictures' boxes (a row's 64 px still, the details' in the old art's sizes, a key item's too: Q6, Q90)
    through `IItemViews` (`ShowStill`, `ShowLarge`, `Hide`; `NoItemViews` until steps 14 and 20); the status line
    `#inventory-status` for step 16's messages (`InventoryScreen.SetStatus`); the rail's Inventory enabled. Held to the
    old game by the new oracle module `inventory` (52 cases: 35 lists, 383 items' details, 6 favourites, as canonical
    texts) and to Chromium by 33 fixtures at 1 and 1.65 (the sheet's ten the enabled Inventory changes captured again;
    the empty rune slot masked until step 24, the user's Q106; a fixture's mask now cut to what its scrollers show);
    only the rows in view painted (step 10's culling, 2,021 rows). The user's Q89–Q95, Q105 and Q106; the engine's gaps
    it met (the SVG painter's stylesheet fill and stroke and `stroke-dasharray`, the scrollbar's arrows in an unused
    gutter, text in an opacity group, a dashed border's per-side dashes) left to step 24, the `ch` unit open (Q92).
    `Tools/GameReference` places its hidden window at -10000 (`Docs/Notes.md`). Mutations 80: 77 killed (5 of them by
    cases added for them), 3 that can't differ. 11174 + 1647 = 12821 tests on the GPU and on lavapipe (118 new), tested
    on `f57016dc`; the end-to-end flow 639 of 639 on the GPU (449 s) (`Docs/Game/Arms.md`, "How it works", step 15).
  - **GM3 step 22, the second hand's grip (2026-12-12, a worker on the branch `gm3-step22`):** GM3-P51's solve. The six
    clips holding an item in both hands carry their grip (the clip library's `GRIPS`, `clips.glb` and `models.pak` made
    again; `model.grip` v1 in `model.animation` v4, with the model's checks); when such a clip is bound to a body, after
    the contacts, once per skeleton, clip and item size, the second arm (upper arm, forearm) is solved at every key time
    so the second hand's socket takes the place and turn it has in the main socket's frame on the keyed man, the place
    times the item's size in the hand (Q2; `ClipBinding(clip, skeleton, itemSize)`; the game's figures at their race's,
    Q82, `LiveViews`); out of reach the arm straight toward it, counted (at size 1 the Goliath's swing 13 keys up to
    32.9 mm short, his draw 3 up to 5.3; at his race's 11 up to 22.7, none). The user's Q102 (the bow drawn to the body's
    own anchor) and Q103 (the string let go over 0.1 s after the shot), and Q104 (the arm against the body left for now;
    measured again at the races' sizes on 2026-12-13: 23 mm into the Goliath, 17 and 96 into the hobbit, left). On the
    keyed man nothing changes, to the bit; elsewhere the hand lands (it missed by up to 137 mm before). Blender's side
    `clip_grips.py`; the woman's six gripped animation references made again with the pinned 5.2.0, the engine within
    0.004 mm of them on frames, and step 11's `gear-hobbit` and `gear-goliath` at their races' sizes (the scenes'
    `ItemSize`; the manager's GM3-P72), within 0.0012 mm. Mutations 66: 63 killed, 2 that can't differ, 1 the scenes
    file's writer can't see. 11216 + 1647 = 12863 tests on the GPU and on lavapipe (42 new), tested on `73f18136`; the end-to-end flow 639
    of 639 on the GPU (443 s) (`Docs/Game/Arms.md`, "How it works", step 22; `Docs/Animation.md`, "The second hand's
    grip").
  - **GM3 step 16, the paper doll and equipping (2026-12-12 and 13, a worker on the branch `gm3-step16`):** the sheet's
    slots as the user's compact slots (Q96) in the old markup (`Screens/Sheet/DollSlots.cs` on step 15's
    `InventoryMarkup` and `MakerMarks`, held to the new oracle module `equipment-slots`; the slots' pictures through
    step 15's `IItemViews`), the old forged tooltip placed as the old `placeForgedTooltip`, `equip-item=<slot> <id>`
    (run by the inventory's buttons) and `unequip-item=<slot>` by `ItemRules` with the messages on the inventory's
    status line through its one writer, `InventoryMarkup.SetStatus` (Q101), the sheet's numbers with the gear, the figure holding its weapons and shield
    (`Figures/WornGear.cs`, GM2's stand-ins) and built again in its view on a change (a median of 257 ms on the GPU; the
    swap without a rebuild is step 18's, GM3-P70), the narrow doll by the slot's width as media widths (Q99, Q110: 1012
    px, 1272 px with the Field tools rail; the engine has no container queries; one column where the rail leaves too
    little room for two, Q119; the picture above the name where it leaves too little beside it, Q121; the slot's
    padding 4 px where the slot is narrower than a rarity tag, Q129). An engine fix: a forced layout
    (`UiDocument.UpdateLayout`) leaves the hover under a still pointer to the next frame, as Blink
    (`MayUpdateHoverWhenContentUnderMouseChanged`); a `pointerenter` handler that measured its element had recursed
    until the stack overflowed
    (`UiInputTests.AForcedLayoutLeavesTheHoverToTheFrame`; the engine's UI, editor, sandbox and input tests 2095 of 2095
    with it). Three engine items found and written in the small tasks: a grid item spanning rows (Q108, worked round in
    `sheet.css`), rounded dashed borders (Q111, step 24; GM2's three empty-doll fixtures masked at those borders until
    then, `GameScreenFixtures.BorderOnly`), the page painted under its scrollbars (Q120, step 24; the narrow doll's two
    fixtures masked at the bar until then, `GameScreenFixtures.PageHorizontalBar`). Rebased onto steps 11, 15 and 22
    and merged with step 15's code (one set of old item helpers, one `open-inventory`, one status writer; the sheet's
    ten goldens captured again). Breaks: 121 mutations (90 of the code, 13 of them the merge's; 31 of `sheet.css` with
    `ui.pak` made again for each), 117 caught and 4 that can't differ. 11217 + 1706 = 12923 tests on the GPU and on lavapipe
    (60 new), tested on `e90b37b6`; the end-to-end flow 639 of 639 on the GPU (445 s) (`Docs/Game/Arms.md`, "How it
    works", step 16).
  - **GM3 step 24, SVG colours and dashes, faded text, per-side dashes, the empty gutter, the view's clip (2026-12-12 and
    13, a worker on the branch `gm3-step24`; done):** the seven engine gaps against Chromium 152 that GM3 steps 15 and
    16 found (the user's Q93, Q94, Q105, Q111 and Q120; GM3-P69), each ported from Blink's source:
    - the SVG painting properties from the cascade, author rules and the style attribute above the presentation
      attributes (`UI/Style/Properties.Svg.cs`, `ComputedStyle.SvgDeclared`, `UiPainter.Svg.cs`; `ui.pak` made again);
    - SVG dashes as Skia's dash path effect (`Canvas/StrokeDash.cs`, `StrokeStyle.Dash`);
    - the clip-layer bleed avoidance's rounded clip recorded, so text in a faded rounded slot is grayscale as
      Chromium's (`PaintTarget.RecordClipLayer`);
    - borders whose visible sides are all dashed painted side by side as `BoxBorderPainter`, each side by its own width,
      rounded sides round the centreline and clipped to their quads (`UI/Paint/DashedBorderPainter.cs`,
      `Canvas/MeasuredContour.cs`, `Canvas.FillMasked`);
    - an unused `scrollbar-gutter: stable` left empty, the overflow clip and the horizontal thumb taking it in
      (`LayoutBox.VerticalGutterOnly`, `OverflowClipWidth`);
    - the page clipped to the view less its scrollbars, a blur's or a drop shadow's input not (the clip expander,
      `Canvas.PushLayer`), which also closes step 10's filter item.
    Held to Chromium by four new suites, 57 tests (`SvgPaintReferenceTests`, `DashedBorderReferenceTests`,
    `ScrollbarGutterReferenceTests`, `ViewClipReferenceTests`). Every screen comparison of both projects compared with
    `main`'s (step 16's, `45c1996c`): 27 fixtures nearer Chromium, five changed within the tolerance at the same counts,
    none further but where a mask came off. Step 15's empty-slot mask removed (Q106: `inventory-exotic-end-light` 182
    pixels past 12 levels at 1, 6,951 on `main` without the mask); step 16's two removed with the mask entries they
    alone used (`GameScreenFixtures.BorderOnly`, `PageHorizontalBar`): Q111's, GM2's three empty-doll fixtures,
    `sheet-doll-dark` 0.020 % at 1 and 0.014 % at 1.65 (0.205 % and 0.124 % on `main` without the mask),
    `sheet-doll-light` 0.022 % and 0.025 % (0.204 %, 0.134 %), `sheet-narrow-doll-dark` 0.016 % and 0.004 % (0.375 %,
    0.220 %); Q120's, `doll-narrow-light` 0.022 % and 0.027 % (0.427 %, 0.488 %), `doll-narrow-dark` 0.030 % and 0.011 %
    (the share past 12 levels, the limit 0.2 %). Found beside it and left for the manager: eight items
    (`Docs/Game-Plan.md`, "Engine items the port will meet"). 11274 + 1704 = 12978 tests on the GPU and on lavapipe (57
    new; step 16's two tests of its masks gone with them), tested on `98332e58`; mutations 57, 51 caught, 4 that can't
    differ and 2 that differ in anti-aliasing alone; the end-to-end flow 639 of 639 on the GPU (446 s)
    (`Docs/Compositing-Port.md`, "SVG colours and dashes, faded text, dashed sides, the empty gutter, the view's clip";
    `Docs/Game/Arms.md`, "How it works", step 24).
  - **GM3 step 14, the item pictures, done** (2026-12-13, the branch `gm3-step14`; `Docs/Game/Arms.md`, "How it works",
    step 14; `Docs/Renderer-3D.md`, "Still pictures" and "The item pictures against Blender"): the engine's still pictures
    and the game's item pictures, shown to the user at the approval stop (GM3-P20) and set by the user's Q140–Q147, all
    the recommended option:
      - a `surface` shows any `ISurfacePicture`, told whether its box is in view (`SurfaceViews.InView`: the viewport and
        every scroller's clip, the page's scroll, the CSS transforms);
      - `StillPictures`: one renderer, a target per size, one own shadow map they share (`RenderTarget3D`'s new
        constructor), drawn only in view, six a frame, each once, cached to 8 MiB by the least recently seen, everything
        given back with the last still; a still is drawn by its view's own render and picture pass (`View3D.RenderInto`),
        so it is its view's picture pixel for pixel;
      - the game's `ItemPictures` (each kind's pose at each size, the study's lens and light, margins, ink and glow; the
        scenes from the models' shelf; the mannequin of the hero's sex and build) and `ItemPictureViews` (stills and the
        details' rocking live view, drawn only in view, paused while hidden), not wired yet: step 20 writes `IItemViews`
        for `GameItem` (the manager's Q2);
      - held to Blender: the five stand-ins' stills (at four times their size) and details' pictures, ten scenes rendered
        by `make-blender-references.sh` (8b), under `ReferenceLimits.ItemPicture` (M6's with the edges' mean, the stray
        pixels and the shadows' left over widened where measured; the left over judged above a floor, `ShadowFloor`, new,
        0 for every other set); `CompareShadowed` takes the floor.
    Measured on the GPU and on lavapipe: a still 0.16–0.56 ms (2.5–10.5 on lavapipe), six in a frame at most 2.7 ms; the
    first still 18.6 MiB with the renderer, its target and the own shadow map, each more 64 KiB; a details' view 27.6–54.8
    MiB and 0.16–0.74 ms a frame. The report's open questions settled by the user's Q158–Q160 (2026-12-13): the limits
    against Blender accepted as measured, the bow's string in the stills accepted, the bow's details box 420 × 112 for
    step 20. 11282 + 1734 = 13016 tests on the GPU and on lavapipe (38 new), tested on `1ebbd537`; mutations 75, all
    caught (six after tests closed their gaps); the end-to-end flow 639 of 639 on the GPU (460 s).
  - **GM3 step 17, the Dev catalogue and the sounds (2026-12-13, a worker on the branch `gm3-step17`):** Dev Mode's item
    catalogue (`Screens/Catalogue/`; `catalogue.css`), the old `#item-picker` and `renderAvailableItems` with Q5's
    additions as the user answered them: the armour types' forge rows (Q133), the masterworks and Exotics as items under
    their own names (Q134, Q150), the runes in the inventory's words (Q135) under a sixth filter, Runes (Q136), each
    row's picture a fixed sample through `IItemViews` (Q137); Forge with the run's randomness and the old forge rows'
    options (a masterwork at the hero's level, at most 100 while Limitless is off), Add, the piece in the pack, its
    details through the inventory's new `show-item-details <id>`, the old messages on the inventory's status line and in
    the log. Held to the new oracle module `item-catalogue` (157 cases: the list and Q5's form of it, the forges with
    the same draws, the Adds); fifteen fixtures approved (Q149) and held to Chromium (their goldens captured with the
    cage's output at 3200 × 3200, where its resting pointer lies outside the page). The five sounds picked by ear
    (Q151–Q155: `weapon-equipped`, `armor-equipped`, `artifact-equipped`, `item-unequipped`, `item-forged`), each
    fixture against Chromium, `SoundNames.Gear` weighing 5, wired: an equip by the item's category (a shield's as
    armour's), an unequip, a refusal `ui-refused`, the star `ui-toggle`, Forge `item-forged`; `audio.pak` 138 entries;
    with the manager's leave `MusicLibraryTests` 15 → 20 effects, `AudioMarksTests` 133 → 138 entries and the editor's
    `preview-effect` markup and goldens again. The end-to-end flow's forge and equip (`end_to_end.py`'s `gear_runs`: a
    longsword forged and put in the hand, its slot judged by the approved rarity colours, still worn when opened again,
    a full plate forged and put on). 11292 + 1804 = 13096 tests on the GPU and on lavapipe (80 new), tested on
    `7e7b9ef0`; breaks 62, 61 caught, 1 that can't differ; the end-to-end flow 669 of 669 on the GPU (491 s)
    (`Docs/Game/Arms.md`, "How it works", step 17).
  - **GM3 step 18, the families in the repo, batch 1: step 9's weapons and casters (2026-12-13 and 14, a worker on the
    branch `gm3-step18`):** the manager's approved step 9 builders brought in as two Blender families:
    - `Tools/Models/weapon-parts/` and `Tools/Models/caster-parts/`, the builders copied as they were but three lines and
      the faces that lay in one plane: such a face now stands 0.2 mm out of the other (the manager's art call; 205
      models, among them Hearthforge's crossguard sheaths, which showed steel in the engine).
    - `Tools/Scripts/make-parts.sh build | check | glb` builds them in the pinned 5.2.0.
    - A pack per family (the user's Q138): `models-weapons.pak`, 2102 models, 70.0 MB; `models-casters.pak`, 1112
      models, 51.6 MB. Only the packs are committed (Q139). `check` proves each pack the same bytes.
    - The game names each model by its path (`PartModelPaths`).
    - Step 11's hook is changed as the manager ruled: the type in the name, the club by kind, the arrow by the limbs'
      maker, the crossbow's plain bolt, the casters' stone at `join.stone`.
    - Staffs and wands are figures of their own (`ItemFigures.Caster`), with step 9's caster palettes.
    - `forge.stone` v2 and `forge.ink` v2 carry tones.
    - Every material, maker, stone and ink the families draw has its tones. That includes the 15 materials step 9 never
      drew, approved by the manager from the old game's colours.
    - The six magic strings glow in their old colour at 0.8 (the user's Q148).
    - The flail's chain swings by a preset per maker, approved as filmed (the user's Q156, GM3-P9).

    Held to Blender:
    - Alone, on 235 sheets (`PartReferenceTests`; every model of both packs on one). The scene file is git-ignored, its
      hash committed. Under `ReferenceLimits.Part` (the user's Q157): M6's with seven limits widened to the worst of
      the GPU and lavapipe plus about a tenth (inside pixels one in 11,000, edges one in 490, the edges' mean 4.7, extra
      lines 13.1 %, total ink 13.1 %, coverage 0.183, unlike ink 16.6 %; the missed lines M6's 2 %).
    - Worn by GM2's hobbit and Goliath, ten forged items (`ForgedAssemblyTests`). `assemble.py` and `render.py` place
      composite items, with a scene's framing margin. Under the detailed figures' limits, with no new ones; the swings
      and the stab taken on clip keys (internal).

    The editor over the two packs (by step 5's precedent, the manager's leave of 2026-12-14): its tests name them and
    the tree's two new folders, its library's new kind; the eight fixtures that show the tree captured again in
    Chromium (16 goldens; `list-marks` 960 px tall). A cutscene role's selects leave the 3,214 part models out (the
    manager's ruling, 2026-12-14: `Docs/Editor.md`, P34).

    Results:
    - Mutations: 76, 64 caught at first. Seven stood for want of a test and were caught once tests closed them (the
      bow's arrow by its limbs' maker, the arrow's wood, a setting's and a handle's palette by rarity, the ink's glow
      strength, the stone's tones' field number; the editor's part filter matching a family's name anywhere in a path);
      three glow strengths the worn sheets are too small to show were caught by the palette tests; one can't change
      anything (a record's cut by default: every record writes its cut); one was code that couldn't differ (the clips
      select's part filter: no part has clips), taken out.
    - 11293 + 2309 = 13602 tests on the GPU and on lavapipe (506 new), tested on `7667b645`; a first lavapipe run lost
      one of step 17's tests to `GameTesting.CaptureLog`'s race (`Docs/Notes.md`, "Found elsewhere"); run again, it
      passed.
    - The end-to-end flow: 669 of 669 on the GPU (542 s).

    Left out:
    - the hero's figure holding the forged weapons (`WornGear`) and GM3-P70's swap, moved to step 20 (the manager's GM3-P73);
    - batch 2 (step 13's armour and shields, the mannequins packed);
    - step 19's glyphs and their slots.

    (`Docs/Game/Arms.md`, "How it works", step 18.)
- **GM3 fix: the game's tests' log capture under parallel tests** (2026-12-14, a worker on the branch `gm3-lograce`;
  the manager's ruling, an internal testing choice):
  `CatalogueScreenTests.ForgePutsThePieceInThePackShowsItAndKeepsTheList` failed once in a full lavapipe run, its log
  line missing. `GameTesting.CaptureLog` swapped the process's `Log.Sink` and `Log.Level` and put them back, so two
  captures in parallel took each other's sink (lines lost or crossed), and the linked `GpuFixture` lowered the level
  to Warning when the GPU collection started, dropping a capture's Info lines then. Now one sink for the game's test
  process (a module initializer), each capture an `AsyncLocal` value of its flow (the tasks and threads it starts take
  it along), the level Info once; `GpuFixture`'s lowering guarded by `#if !STATVENTURE_GAME_TESTS`, the constant
  defined only in the game's tests' csproj, so the engine's tests behave as before (approved by the manager); the ~75
  callers unchanged. `LogCaptureTests` (4) hold it. 11293 + 2313 = 13606 tests on the GPU and on lavapipe (4 new);
  breaks 15, 11 caught (the old swap-and-restore among them), 3 that can't differ and 1 race not forced
  (`Docs/Notes.md`, 2026-12-14).
- **GM3 step 18: the families in the repo, batch 2a (step 13's heavy armour and shields)** (2026-12-14 and 15, a worker
  on the branch `gm3-step18b`; the user's Q190–Q196 and Q210, the manager's choices of the 14th): step 13's approved
  heavy armour (full plate, splint mail, chainmail, each with its helmet) by its six makers on the six fit bodies, and
  the shields of the five makers step 13 made them for, as two Blender families of the manager's builders
  (`Tools/Models/garments/`, `Tools/Models/shields/`), and the six mannequins packed.
    - The garments: 540, each a `forge.garment` record listing its pieces' models, each piece stored once per maker and
      body (the user's Q190); a garments pack per maker and sex, `models-garments-<maker>-<female|male>.pak`; the
      shields 150 models, `models-shields.pak`; the mannequins `models-mannequins.pak`; every file under 50 MB: 410.2 MB
      in all (the garments 391.1 MB, 21.1–39.7 MB a pack; the shields 14.3 MB; the mannequins 4.8 MB), against about 1
      GB before Q190. GM2-P46's record measured again (GM3-P23): about 60 MB less lossless, about 125 MB less quantised;
      still not now.
    - The tones: step 13's for the ten cloths, the leathers, silk and velvet (Q191); a magic thread worn unlit (Q192);
      the makers' design colours in their tones. The 48 bow and crossbow part sheets and two forged looks rendered
      again.
    - The fit woman's `bust` preset in the game's data at step 5's variant B (Q193); the mannequins offered as figures
      in a cutscene role's selects (the manager's).
    - The cloth on the approved weight rules (the manager's: chains when armour is first worn on a moving figure); the
      chainmail's seat fix in `rt13.chainmail` for all five makers on it and Hellmade's gem fix (the manager's).
    - The game: `ItemFigures.Armour` and `Shield`, `ItemPalettes.Worn`, `PartModelPaths.Garment` and `Shield`,
      `ItemModels.Of`.
    - The editor's open (Q194, corrected by Q195): the game's records listed from the packs' indexes, kind and version
      from each record's first bytes, each read in full only when used (shown, previewed, copied, a check);
      `PackFile.ReadStart` and `RecordSerializer.RootType` (the manager's, additions only). Listing the 28 packs takes
      about 0.5 s and 60 MB (reading them took 22.4 s and 23.0 GB with ten garments packs).
    - The mod check's game side shipped (Q196): `data/mods/game-results` in `data.pak`, written by `make-data-pack.sh`
      over every pack (`--check` and `GameCheckResultsTests` fail when it is stale); at start the check reads a game
      record only when the mod touches what it read, and falls back to the full check when the record is missing,
      doesn't match or doesn't read. A start with a mod over the 28 packs: 15.0 s (12.0 s in the check) with the
      full check, 3.5 s (0.32 s) with the record shipped.
    - Held to Blender: a sample of the garments (each heavy type by each maker on one body, rotated: 18 sheets, the
      manager's choice) and all 15 shield sheets, under limit sets of their own (the user's Q210:
      `ReferenceLimits.Garment` and `Shield`, each the worst of both drivers plus about a tenth); every garment's
      structure and every pack's bytes checked in full; two shields worn by GM2's figures.
    - The editor: the new packs and folders in its tests, its library's `forge.garment`, twelve fixtures captured again
      (`list-marks` 1040 px tall), the armour's pieces and the shields left out of a cutscene role's selects.
    - Mutations: 122, 112 caught at first; four stood for want of a test and four until a test named what they broke,
      all caught once tests closed them; one taken as the better rule; one invalid as written, caught when made valid.
    - 11317 + 2394 = 13711 tests on the GPU and on lavapipe (105 new), tested on `e0e75e26` with the batch's changes
      (the commit's files byte for byte, the docs apart); a first pair of runs failed `LookDataTests`' list of what
      `Assets/Data` holds, which hadn't Q196's record; added there, both passed.
    - The end-to-end flow: 669 of 669 on the GPU (721 s).

    Left out:
    - batch 2b: the light armour and the clothing (Q162–Q188, being made);
    - Outlaw's shields (later art);
    - the hero wearing the armour and GM3-P70's swap (step 20, GM3-P73).

    (`Docs/Game/Arms.md`, "How it works", step 18, batch 2a.)
- **GM3: step 13's answers, the light armour and the clothing frame (2026-12-15, docs only, on the branch `gm3-docs13`,
  on `dc7707df`):** the user's answers to the manager's step 13 recorded in `Docs/Game/Arms.md` ("Questions from the
  steps", now Q17–Q210 without a gap): Q162–Q189 and Q197–Q209 (2026-12-14: the light armour's frame and the seven
  makers' light armour, all approved; the clothing frame's first questions, the Institute of Magic first), a group of
  their own after the heavy armour's; and the heavy makers' Q85–Q88, Q107, Q112–Q118, Q122–Q128, Q130–Q132 and Q161,
  recorded with step 18's batch 2a, moved next to step 13's first and completed from the questions as asked (the options
  not taken, what was shown). All of them summarised in `Docs/Game-Plan.md`, "Decisions for GM3". Q203's "Hood up"
  switch put in step 20's to-do; step 13's entry in "Steps", step 18's takes (batch 2b's and the clothing's), "The
  manager's art in scratch" (the approved sheets, the tools) and the Status brought up to date: the heavy armour
  approved for all six makers that make it and in the repo, the light armour approved for all seven, the clothing frame
  in progress on the Institute (Q199–Q208). GM2's Q85 named so where `Docs/Game/Arms.md` and GM3's passages of
  `Docs/Game-Plan.md` cite it. This file's "Current task" brought up to date on the manager's order, and its decisions
  index brought to Q210. No code changed, nothing run.
- **GM4 step A6: the three new regions' drafts, approved (2026-12-22, docs only, on the branch `gm4-regions`, on
  `e9f8a786`):** the Hollow Tors (Level 15–30), the Starpit Plain (20–35) and the Low City (75–85), each a document with
  its drawn map and the same as data for steps C8 and B10, in `Docs/Game/New-Regions/`; the user's GM4-48 to GM4-53
  recorded in `Docs/Game/World.md` and in `Docs/Game-Plan.md`, "Decisions for GM4". Checked with a script on the old
  game's own modules in Node: every place, road and exit on land inside its region, every town reached on foot, by road
  and by carriage, an open way for the carriage through each region, eight broken copies refused; of the 435 journeys
  between old places none by road gets slower, 26 on foot and 24 by carriage get quicker, and 10 of the 55 caravan
  trips. World.md's climates, regions, the planner's rule, B2's and C8's checks and the old planner's faults brought to
  it. No code changed; no build and no tests run.
- **GM4 step A3: the weather's rules (2026-12-23, a cloud session, on the branch `claude/eloquent-planck-snimdz`, on
  `a331b902`):** `Game/Statventure.Game.Data/World/Weather/`: the kind of weather at a place and minute, its intensity and
  source, the fronts for the map and the slowdown, all from the seed and the clock, without sines, powers or logarithms;
  the checks that refuse data the rules can't use; `SplitMix64` moved into the data library (GM4-P8), `GameRandom`'s
  numbers unchanged. No step of weather is ever skipped, in time or over a border: the state is a point on a tree of steps
  and every rule moves it without a jump. The blend over borders tried and kept at 30 km (GM4-P26). The types are plain
  data: the records are step A5's and the numbers B10's. No screen shows it yet. A second reader's ten findings are fixed.
  What differs from the design, the measurements and what B10 must know: `Docs/Game/World.md`, "How it works", A3.
  The weather's own tests pass and 249 broken rules were tried on them. The full suite on lavapipe: 13,966 tests, 13,959
  passed, 7 failed, none by this step. Three write into a read-only folder, which this container's root user may do
  (`SavingViewTests.AWriteThatFailsIsSaid`, `PickerScreenTests.ASaveThatCantBeWrittenSaysSo`,
  `ApplicationCrashTests.ACrashFileThatCantBeWrittenLeavesTheLogAndTheTerminal`; they pass without that right). Three fail
  the same way on `main` as it was in this container: `SpringReferenceTests.TheScenesAreWhatTheTestsMake` (one number written
  with another last digit), `HumanoidReferenceTests.EachWidenedLimitBites` (`humanoid-female-close-up`, inside) and
  `GarmentReferenceTests.TheEngineShadesTheArmourAsBlenderDid` (`shield-buckler-roundtable`, two pixels).
  `ProgramInfoTests.TheTestsBuildIsADevBuildOfTheReposCommit` only saw a commit made after the build. Not run: the user's PC
  on the GPU, and Windows.
  **Replaced** by the A3 built on the PC beside it (the branch `gm4-weather`), which step A3b gave this one's better ideas.
- **GM5 started: the old battle surveyed, the design written (2026-12-23, docs and tools only, a cloud session, on the branch
  `claude/eloquent-planck-snimdz`).** The user's go: "Do A3, then we can start with GM5". `Docs/Game/Combat.md` is the
  design: the old battle's 32 faults, the user's GM5-1 to GM5-15, the weather's battle effects, 24 steps in four waves
  before the close. The old rules, formula by formula, are in `Docs/Game/Survey/combat-rules-a.md` and `combat-rules-b.md`.
  The old battle now runs in plain Node, its scripts unchanged (`Tools/OldGameOracle/shared/battle/`); `faults.cjs` there
  shows 29 of the 32 faults happening. **Step A1 done the same day**: eight modules of the old battle's results with their
  draws (2,796 cases), and the old game's battle checks given to steps function by function.
- **GM5 step A2: a fighter's numbers in battle (2026-12-23, the same cloud session).** The first code of GM5, in
  `Game/Statventure.Game.Data/Battles/`: the battle's formulas, a battle's fighters, and the numbers each fights with.
  All 1,469 fighters of the old game's 400 random battles have the old numbers in the port; so do 1,196 cases of the
  formulas.
  One rule is the user's (GM5-5): a held weapon counts every bonus. `Docs/Game/Combat.md`, "How it works", "Step A2".
- **GM5 step A3: the turn (2026-12-23, the same cloud session).** A battle goes from turn to turn: who is next, a turn's
  start, stuns, lasting effects, barriers, healing and loss, the list of the next ten turns; each action returns what
  happened. Held to 142 old battles turn by turn, with the user's GM5-7, GM5-8, GM5-16 and GM5-17 where the port is meant to differ.
  `Docs/Game/Combat.md`, "How it works", "Step A3".
- **GM5 step A4: the blows (2026-12-23, the same cloud session).** A fighter attacks, and all that a blow sets off happens: the
  chances and damage by the same functions the numbers shown before it come from, what is worn, what saves a life, one rule
  for every fall, a hero's answer to damage that waits for the player's word. Held to 270 old fights, blow by blow; 12 part
  where the user's GM5-5, GM5-7 and GM5-16 say so. `Docs/Game/Combat.md`, "How it works", "Step A4".
- **GM5 step B2: skinning once a mesh, fewer shadow draws (2026-12-23, the same cloud session, lavapipe).** A mesh in a pose is
  skinned once a frame for all its materials, shadow maps and views (sixteen figures: 160 dispatches, 528 before), and each
  of the sun's maps draws a mesh once and only if it can fall there. The engine's tests' 344 pictures are the same, byte for
  byte. Owed: its times on the PC (`Tools/Scripts/figure-benchmark.sh`). `Docs/Renderer-3D.md`, "Skinned meshes and shadow
  maps, what they cost".
- **GM6 started beside GM5 (2026-12-23, docs only, the same cloud session).** The user's go: "Take 2 more agents and start with GM6
  while GM5 works". `Docs/Game/Towns.md` is the design: the user's GM6-1 to GM6-14, 49 faults of the old towns, 22 steps in
  four waves. The old rules are in `Docs/Game/Survey/towns-trade.md` and `towns-alchemy.md`. Step A1 done
  the same day: ten modules of the old towns' results with their draws (2,679 cases).
- **GM6 step A3: the shops' goods (2026-12-23, the same cloud session).** What lies in a settlement's shops and an Apothecary,
  made anew every 12 game hours and kept until then, rules only: 107 settlements' and 109 Apothecaries' goods are the old
  game's, draw by draw. Built before A2, whose records will fill the lists it draws from. `Docs/Game/Towns.md`, "Step A3".
- **GM5 step B1 (2026-12-23, the same cloud session).** A clip's layer can be told which bones it plays on (`BoneMask`,
  `animation.layer` 2), a fighter's figure has its machine (`models/humanoid/machines/battle`) and its class (`BattleFigure`),
  and `evade` leaps 0.85 m back. No stage shows it yet. How the changes from one move to the next look, and the moves of the
  weapons the clip table doesn't name, are for step D1's sample. `Docs/Animation.md`, "Bone masks"; `Docs/Game/Combat.md`, "Step B1".
- **GM6 steps A2, A4 and A5 (2026-12-23, the same cloud session).** The 71 consumables, 56 ingredients and 62 recipes are records of
  the game's data and show in the inventory and Dev Mode's catalogue (A2). Buying and selling, rules only, held to the old
  shops' 106 visits (A4), and the anvil's, held to 802 cases of the old forge and 71 visits (A5). `Docs/Game/Towns.md`,
  "How it works".
- **GM5 step C1 (2026-12-23, the same cloud session).** The old battle screen captured in 40 states at both scales. Its pages showed that
  the engine laid out some grids, flex boxes and lines otherwise than Chromium; mended after Blink's source, with 280 drawn
  boxes measured in Chromium beside the hand-made fixtures. `Docs/Game/Combat.md`, "Step C1".
- **GM5 steps A5 and A9 (2026-12-23, the same cloud session).** A fighter can use every consumable, lay the eight traps, guard, evade,
  meditate and run (A5, held to 216 old fights action by action); the fallen pay EXP, silver and loot, and a battle ends in victory,
  defeat or escape (A9, held to 140 old battles). The user's GM5-22 to GM5-28 built in where they are rules. `Docs/Game/Combat.md`,
  "How it works".
- **GM6 step A6 (2026-12-23, the same cloud session).** The Apothecary's shelves, recipes and cauldron, and potions outside a battle, rules
  only: held to 92 old visits and 330 cases of potions, and to every way of putting two or three ingredients together.
  `Docs/Game/Towns.md`, "Step A6".
- **GM6 step B1 (2026-12-23, the same cloud session).** The old shops' windows captured in 58 states at both scales. Their pages showed
  more places where the engine laid text out otherwise than Chromium: letters' widths and line breaks to the last 1/64 px, `ch` and
  `ex`, scroll ends, texts cut by "…"; mended after Blink's source, with six new layout fixtures. `Docs/Game/Towns.md`, "Step B1".
- **GM6's rules reviewed (2026-12-23).** A star goes with the last copy used up in battle; help texts and step list put right. What only a
  mod's data can trigger is mended the same day (`Towns.md`, "A mod's faults in the shops"); what is the user's to decide is asked, and answered the same day (GM6-25 to GM6-42).
- **GM5 step A6 (2026-12-23, the same cloud session).** The elements' twelve statuses and twelve reactions, as records a mod can change, and their
  rules, rules only: no spell brings them before GM7. `Docs/Game/Combat.md`, "Step A6".
- **GM6 step B2 (2026-12-23, the same cloud session).** The shop window: Buy and Sell for the Blacksmith, the Tailor and the General Store, held to
  the old one's 23 captured states within half a pixel. Opened in Dev Mode until GM4's map does. The engine paints the layers of flex and grid
  items by their CSS `order` now, as Chromium. GM6-43 to GM6-45 answered. `Docs/Game/Towns.md`, "Step B2".
- **GM5 step A8 (2026-12-24, the same cloud session, at night).** What classes are made of, as records: passives, skills, guards, duels, foretelling, and the
  battle's side of each; GM8 fills them. `Docs/Game/Combat.md`, "Step A8".
- **GM5 step C2 (2026-12-24, the same cloud session, at night).** The battle's screen: playable from start to end without figures, log and sound, held to the
  old screen's captures; Dev Mode's combat test. Two engine mends with it: transparent border sides keep their width, no transition to or
  from a keyword. `Docs/Game/Combat.md`, "Step C2".
- **GM6 steps B3 and B4 (2026-12-24, the same cloud session, at night).** The anvil's tab at the Blacksmith's and the Tailor's (12 captured states), and the
  Apothecary's window with the cauldron (22 of her 23). `Docs/Game/Towns.md`, "Step B3", "Step B4".
- **GM6 step B5, its first part (2026-12-24, the same cloud session, at night).** Use in the pack: a potion drunk from the inventory. In the engine an element a click
  took out of the page isn't entered by the pointer any more. `Docs/Game/Towns.md`, "Step B5, first part".
- **GM5 step C4 (2026-12-24, the same cloud session, at night).** The battle's stage: the fighters' figures at their places, what the rules report played as beats, bars, numbers, banners,
  the turn list with faces. Held to the old stage as numbers and to its captures. A battle's beginning takes a moment in one frame (1.7 s for 16 fighters here): to be measured on the PC.
  `Docs/Game/Combat.md`, "Step C4".
- **GM5 step C3 (2026-12-24, the same cloud session, at night).** The battle's log: a sentence for every event of the rules, in correct English (GM5-14), its line coming as the stage
  shows what happened; toasts, the history that opens and pins. 51,355 of the 53,095 lines recorded of the old game are the same but for grammar. `Docs/Game/Combat.md`, "Step C3";
  every sentence beside the old one: `Docs/Game/Combat-Log.md`.
- **GM5 step C5 (2026-12-24, the same cloud session, at night).** The battle's settings, as the old game had them: "Battle pace" and "Combat animations" in the settings window, "Speed up"
  on the stage. `Docs/Game/Combat.md`, "Step C5".
- **GM5 steps D1 and D5 (2026-12-24, the same cloud session, at night).** The first looks of a battle in two manners (`StageEffects`, entries and drawings as data) and the battle's 33 sounds in 87
  candidates with their wiring (`BattleSounds`). Both chosen the same day and on. `Docs/Game/Combat.md`, "Step D1", "Step D5".
- **GM6 step D1, its first part (2026-12-24, the same cloud session, at night).** The towns checked rule by rule (`Docs/Game/Survey/towns-checks.md`): 16 of the old checks' rules had
  no test and have one, one fault had come over (GM6-64). A day in a town in `end-to-end.sh`. `Docs/Game/Towns.md`, "Step D1, first part".
- **GM5 step A10 (2026-12-24, the same cloud session, at night).** The enemies' judgement: every action tried on copies by the real rules, every way its draws can go; of the old
  game's 1,414 choices in 60 fights 1,318 are the same, the others named by what is mended. `Docs/Game/Combat.md`, "Step A10".
- **The engine's suite but for the 3D renderer (2026-12-24, the same cloud session, on lavapipe, at `4e19e907`; written down as whole at first: a wrong filter left out `Render3D`'s
  419 tests, found the same morning):** 11,364 tests, eight failed. Four are this machine's known ones (`SpringReferenceTests`'
  scenes, one of `HumanoidReferenceTests`' limits, two that need a file root can't write). Mended: the pack's list of stylesheets; the editor's capture test, which asked for two updates
  where one is enough. Two of `Application…Tests` failed on the busy machine only (four of four passed after it). Not run on a GPU or on Windows.
- **The game's whole suite (2026-12-24, the same cloud session, on lavapipe, at `f531d806`):** 3,682 tests, two failed, both this machine's known ones (`PickerScreenTests`' file root can write
  anyway, two pixels of `GarmentReferenceTests`' `shield-buckler-roundtable`). Not run on a GPU or on Windows.
- **Both whole suites (2026-12-24, the same cloud session, on lavapipe, at `f50795ab`, GM5's steps D1 and D5 in):** the engine's 11,811 tests, four failed; the game's 3,844, two failed. All six are
  this machine's known ones: `SpringReferenceTests`' scenes, one of `HumanoidReferenceTests`' limits, two pixels of `GarmentReferenceTests`' `shield-buckler-roundtable`, and three that need a file
  root can't write (`SavingViewTests`, `ApplicationCrashTests`, `PickerScreenTests`). Run in parts made from the assemblies' own lists of tests and checked against them at the end: every class
  ran. (That commit's message speaks of an earlier run, which left out `Render3D` and 17 of the game's newer classes.) Not run on a GPU or on Windows.
  The battles', the towns' and the game's parts of `end-to-end.sh` on a development build of it: all checks held. The packaged program not (publishing needs a download the network refuses).
- **Both whole suites with the user's answers in (2026-12-24, the same cloud session, on lavapipe):** the engine's 11,832 tests at `23067a00`, five failed: four of this machine's known ones, and `WindowDropTests`
  once ("GLFW could not start": Xvfb started itself anew, `Docs/Notes.md`; three of three passed after it). The game's 3,925 at `2fb2f1d5` (the list has 3,913: one line of it is 13 cases), two failed, both known. After
  them, on their own: the engine's tests that read the packs and show the game in the editor (402), and those of GM6-77 to GM6-79 (373), all passed. The battles', the towns' and the game's parts of `end-to-end.sh` on a
  development build at `78d0df1b`: 114 of 114. Not run on a GPU or on Windows; the packaged program not.
- **The chosen looks and sounds on: GM5 steps D1 and D5, GM6 step C7 (2026-12-24, the same cloud session).** A battle's blows, Burning, Steam and falls are drawn on paper, its 33 sounds and the towns' five are in
  `audio.pak`; a reforge has the forge's sound, a shop is entered and left by its door. `Docs/Game/Combat.md`, "Step D1", "Step D5"; `Docs/Game/Towns.md`, "Step C7"; `Docs/Audio.md`, "The game's sound effects".
- **Three more words (2026-12-24, asked at once, each as recommended):** the shops' rows call a consumable what the pack does (GM6-77), a trap's line begins with "Trap" (GM6-78), an artifact's badge once in the pack too (GM6-79).
- **The statuses and the reactions, seen (2026-12-24, a page with all twenty-four): "All good & recommended".** GM5's D3 and D4 are approved as drawn; each stack adds to its drawing (GM5-136), fire and lightning
  that reach others fly to both sides (GM5-137), a frozen fighter goes on breathing (GM5-138). `Docs/Game/Combat.md`, "Steps D3 and D4".
- **Fifteen small questions (2026-12-24, a page): "All as built, except: GM5-124 b; GM5-133 b; GM6-74 b; GM6-75 b."** The faces in the turn list look as both sides stand on the stage, everybody of one name is
  numbered, the pack's rows say a word once, the details say "Trap" and "Supplies". The tables are in `Docs/Game/Combat.md` and `Docs/Game/Towns.md`, "Decisions" (GM5-124 to GM5-135, GM6-74 to GM6-76).
- **Seven new sounds chosen (2026-12-24, a page to listen to): "Take all recommended":** `a` each for selling, a recipe learnt, a potion drunk from the pack, the knock of a guard, and traps by
  cord, rune and smoke; Gravity Well sounds as the runes; a guarded blow stays a little louder by its knock (GM5-116, GM5-117, GM5-122, GM5-123, GM6-63, GM6-70, GM6-72). In the game the same day: 65 sounds;
  `StrikeLanded.Guarded` says where a guard took something. `Docs/Game/Combat.md`, "Step D5"; `Docs/Game/Towns.md`, "Step C7".
- **What the user's answers change, built (2026-12-24, the same cloud session).** GM5: the log with the enemies' names and every number, the button words, two rules, the stage in a pure side view with
  mannequins (`Docs/Game/Combat.md`, "The answers in the log, the words and the rules", "The answers for the stage"). GM6: texts, a faint Use that says why, tooltips after a move, the potion over the pot
  (`Docs/Game/Towns.md`, "The answers of 2026-12-24 in the windows and the pack"). Left of them: a Sparkling enemy's glow (GM5-93, with D2) and the raised fighter's clip (GM5-92, on the PC).
- **How the night's questions were handled:** each is built as recommended and stands in a table "For now, to be confirmed" (GM5-57 and after in `Combat.md`,
  GM6-46 and after in `Towns.md`) until the user answered it, all of them on 2026-12-24.
- **GM3 step 18: the families in the repo, batches 2b and 2c and the remakes** (2026-12-16 to 25, a worker on the branch
  `gm3-step18e`; the user's Q236, Q276, Q277, Q320, Q321, Q330, Q339–Q343 and Q383, the manager's choices): step 13's
  light armour, clothing and Outlaw's shields, and all its armour as remade (Q278–Q338).
    - 3,690 garments (heavy armour by six makers, light armour and clothing by seven, the clothing with each kind of
      trim and the hood down and up) on the six fit bodies; each shape on a body stored once whoever wears it (Q276):
      11,260 models in 96 packs, 1,337 MB, the light armour and the clothing a pack per maker and body (Q321, Q339),
      none past 50 MB. Outlaw's 30 shields in `models-shields.pak`.
    - `forge.garment` 3: a piece's own slots, and the body's pieces the garment hides (the mannequins keep the top and
      the shorts as nodes of their own); of the armour only Hearthforge's light may hide (Q341).
    - The engine: `model.primitive` 2, a vertex with up to eight joints (`JOINTS_1`, `WEIGHTS_1`), skinned on the GPU
      and followed by the ground contacts; the exporter writes up to eight for every garment.
    - The women's bodies with the bust as Q275 has it, and everything made on them; the stand-in breastplate now records
      the body it was fitted on, and a test holds it.
    - Held to Blender: 65 sheets (18 heavy, 8 light, 21 clothing, 18 shields), a check of their own for the hidden
      pieces, Blender's renders a figure at a time (1.75 to 2.94 GB a clothing sheet; 9 to 15.7 before); Q342's four
      limits, Q330's narrowed back.
    - Q211–Q343 and Q383 recorded in `Docs/Game/Arms.md`, "Questions from the steps", and summed up in
      `Docs/Game-Plan.md`.
    - 11,932 + 4,008 = 15,940 tests on the GPU and on lavapipe, in parts, tested on `5473ea4a` (the commit's files but
      the docs), and the end-to-end flow 752 of 752 on the GPU (1323 s). Breaks 19, 18 caught; one that the committed
      packs can't show, shown on packs made in scratch; and Elven's shoulder guard on the wrong shoulder, which its
      light sheet alone notices.
    - Found: with these packs the plain mod check held 6.8 GB of decoded records at once (mended on `main` before this
      step, `e851ad19`), and the editor's save that fails without a word ("Small tasks left from earlier milestones").

    (`Docs/Game/Arms.md`, "How it works", step 18, batches 2b and 2c and the remakes.)
- **GM4 step A4: the old map's captures (2026-12-22, on the branch `gm4-captures`, on `a331b902`):** nine states of the
  old map window in Chromium, each at 1 and 1.65 with its layers: the caravan's list, a caravan's and a boat's trip held
  at 60 %, a journey on foot under way and paused, night at the closest zoom and over the continent, and the window just
  above and just below its break at 650 px (`Golden/game-map-*.png`, `Golden/game-ui-map*.json.gz`,
  `Reference/scaled/game-layers-map@*.json`), made by a second set in `Reference/game-capture.js`
  (`make-game-references.sh map` and its two siblings; `--out` for a comparison). `GameMapCaptureTests` (110 tests) holds
  what each shows and the engine's layout, paint, layers and hits of them. The first set's captures stay as they are and
  still come out the same. No code of the engine or the game changed (`Docs/Game/World.md`, "How it works", A4).
- **GM4 step A1: the old world's oracle (2026-12-22, on the branch `gm4-oracle`, on `a331b902`):** the old world's rules
  measured on the old game's own code by nine new oracle modules (`world-regions`, `-land`, `-zones`, `-routes`,
  `-caravans`, `-clock`, `-steps`, `-correction` in Node, `world-hero-clock` in the old game's client; 2,314 cases,
  1.52 MB, the same bytes on every run), and the old 20 regions, their links, zones and land frozen as test data that the
  tests read without the game's records (`World/OldWorld.cs`, `World/WorldOracle.cs`). No rule of the port yet: B1, B2,
  B3 and C1 are held to these, a planned way to at most the oracle's minutes (GM4-53). 26 new game tests, 45 mutations,
  all killed; the full runs' counts follow (A1-COUNTS). `Docs/Game/World.md`, "How it works", "A1".
- **GM4 step A5: the world as data (2026-12-22, on the branch `gm4-records`, on step A1's `014e5328`):** every region,
  link, land, climate, kind of weather and season is a record or a picture of the new `world.pak` (GM4-11, GM4-12,
  GM4-55), no code names a region, a weather or a season, and a mod or an expansion adds one by adding files. 48 record
  types, seven kinds in the editor; the 20 regions (three of them empty, with their final ids), 15 links, the continent
  and its land written by a converter from the old game's modules (the oracle's `world-sources`), 23 weathers, 17
  climates and the four seasons' snow lines still at neutral numbers; the checks across the data;
  `Tools/Scripts/make-world-pack.sh`. `Docs/Assets.md`, "The world's records"; `Docs/Game/World.md`, "How it works",
  "A5". 86 new tests (81 of the game, 5 of the editor), 164 mutations, all killed; the full runs' counts follow
  (A5-COUNTS).
- **GM4 step B4, the ground of the old game's 17 regions exported** (2026-12-23, the branch `gm4-ground`): heights,
  covers, tones and water as pictures with a description each (`Assets/Ground/`, 10.9 MB, sources for step B5's bake),
  made and checked cell by cell by `Tools/Scripts/make-old-ground.sh`; 56 ground covers as records a mod can add to
  (`world.cover`); the patterns' numbers, the scatter's densities, the single things and the banks in the regions'
  records. `Docs/Assets.md`, "The regions' ground"; `Docs/Game/World.md`, "How it works", "B4". 111 new game tests, the
  editor's extended by the new kind, 48 mutations, all killed; the full runs' counts follow (B4-COUNTS).
- **GM4 step B1: the continent's rules (2026-12-23, on the branch `gm4-continent`, on step A5's `509fb254`):** region,
  land, terrain, zone with its levels, speed, the carriage's ground, the nearest settlement and a beaten hero's
  retreat at any point, from the records alone (`Continent` and its parts in `Game/Statventure.Game.Data/World/`), and
  `JsMath.Hypot`, V8's to the last bit. Equal to the old game's answers to the last bit at about 227,000 points and
  over the whole stamped land; the one difference is a point exactly on 16 of the straight lines between zones, where
  a box now owns its edge. A road to a mod's region is cut at the real border and carries over the open sea. A point's
  whole ground takes about 0.2 µs and no memory. `Docs/Game/World.md`, "How it works", "B1". 38 new tests (35 of the
  game, 3 of the engine), 130 mutations, all killed; the full runs' counts follow (B1-COUNTS).
- **GM4 step A2: the region crossfade in the soundtrack (2026-12-22, a worker on the branch `gm4-crossfade`, on `a331b902`,
  A2-COUNTS):** `Soundtrack` keeps the themes crossed over from in a list, each with its own step, next time and end; `Play`
  and `PlayAt` take the crossfade's length, 0 the plain switch as before. 18 new tests: six fixtures against the old
  music.js played live in Chromium's offline render (`Tools/AudioReference/old-music.js`), `CrossfadeTests`, the by-hand
  twin in `ScheduledSoundTests`, the log's lines; `audio-benchmark.sh --crossfade`. Each new test broken on its own; 32 of 34
  mutations killed, the other two change nothing that can be tested. Measured on the way: where a theme's fade is cut
  short, in the old game too ("Small tasks", "Music switch during a fade-in"). `Docs/Audio.md`, "The region crossfade";
  `Docs/Game/World.md`, "How it works", A2.
- **GM4 step A8: the music always fades, sounds can be held, faded and stopped (2026-12-22, the same worker and branch, on A2,
  A8-COUNTS):** `AudioParam.Hold` in `Soundtrack.Fade` (the user's GM4-19); `SoundEffects.Start` and `PlayingSound` (`FadeTo`,
  `Release`, `Stop`); `held` on the patch, `audio.effect` version 2 with its upgrade; a held patch refused by `Play`,
  `PlayAt` and the cutscenes; the editor's Stop and its preview of a held sound; `play-sounds.sh`; `audio-benchmark.sh --held`;
  `audio.pak` and `data.pak` made again. 40 new tests, 67 mutations, all killed. Every short
  sound's render byte for byte as before, from version 1 and version 2 data. The user's GM4-19 and GM4-28 to GM4-31
  recorded. `Docs/Audio.md`, "Held sounds"; `Docs/Game/World.md`, "How it works", A8.
- **GM4 step A3: the weather's rules (2026-12-22, 49 tests, on the branch `gm4-weather`, on `e9f8a786`):**
  `Game/Statventure.Game.Data/World/Weather/`, a pure library over plain inputs: fronts worked out from hashes of the
  save's seed, the kinds' easing as a tree on which nothing skips a step, letting in, the snow line, standing weather,
  spells, sources, a climate's fixed rule, overrides, and the blend over borders (GM4-P26) with its effect measured on
  the real 20 regions; GM4-P29 decided from it: the approved shares hold more than 30 km inside a region. No kind and no
  region named in code. Details, what is certain and what is only rare, costs and notes for the later steps:
  `Docs/Game/World.md`, "How it works", A3. The game's numbers come with B10, A5's records are joined at the rebase.

## Milestones

Each milestone is finished only when its tests pass.

- [x] **M0 Setup:**
  - Solution, shared build settings, environment and build scripts.
  - Native library resolution, logging.
  - Test project, sandbox.
- [x] **M1 Platform and GPU:**
  - Window and input (GLFW).
  - Vulkan 1.3 device: dynamic rendering, synchronization2, descriptor indexing.
  - VMA memory, buffers, images, uploads, bindless textures.
  - Samplers, SPIR-V shaders compiled at build time, pipelines.
  - Swapchain with resize, offscreen targets, readback, frames in flight with deferred deletion.
  - A headless GPU test fixture with golden-image comparison.
- [x] **M2 2D canvas:**
  - Batched rectangles with per-corner radii, borders and box shadows.
  - Linear and radial gradients, images.
  - Vector paths (fill and stroke).
  - Clip stack (rectangles and rounded rectangles), 2D transforms.
  - Opacity layers and filters (blur, drop-shadow, brightness, contrast, saturate, grayscale, sepia, hue-rotate).
  - Blend modes.
- [x] **M3 Text:**
  - FreeType bindings, HarfBuzz shaping, a dynamic glyph atlas.
  - Font families and styles, fallback.
  - Layout: line breaking, alignment, ellipsis, letter-spacing, text-transform, rich spans.
  - Measurement for the layout engine.
- [x] **M4 UI:**
  - Element tree, a stylesheet language (selectors, pseudo-classes, variables, calc, media queries, keyframes, transitions).
  - Box, flex, grid and absolute layout, overflow and scrolling, stacking.
  - Painting through the canvas.
- [x] **M5 UI interaction:**
  - Hit testing, event routing, hover, active and focus states, keyboard navigation.
  - Text input, scroll views, tooltips, modals, drag and drop.
- [x] **M6 3D renderer:**
  - glTF import, meshes and materials, GPU skinning.
  - Cel shading in palette colours, ink lines (silhouette and inner edges), hatching, glow.
  - Orthographic and perspective cameras, terrain, particles.
  - 3D views inside the UI (portraits, previews).
- [x] **M7 Animation:**
  - Skeletons and clips from glTF, sampling, cross-fades, layers.
  - Events, state machines.
- [x] **M8 Audio:**
  - OpenAL Soft streaming, a mixer with buses and fades.
  - Synthesizer: oscillators, noise, envelopes, biquad filters, convolution reverb, panning, sample-accurate scheduling.
  - Offline rendering for tests.
- [x] **M9 Assets and data:**
  - The `.pak` format: writer, reader, compression, hashes.
  - A virtual file system (packs plus loose development folders).
  - Asset loaders, data serialization with versioning (each record in a binary and a JSON form), the shipped `classes/`
    folder mounted as loose files (the class record and its loader come with the port: `Docs/Assets.md`, Q27).
  - Saves and settings.
- [x] **M10 Scene and sequencer:**
  - Nodes and transforms.
  - A timeline sequencer for cutscenes: tracks for transforms, animations, camera, text, audio and effects. Tweening.
- [x] **M11 Editor foundation** (done 2026-11-08):
  - An editor app shell on the engine UI: property grid, lists, undo and redo.
  - Pack editing.
- [x] **M12 Packaging** (done 2026-11-12):
  - Linux and Windows publish into the shipped folder layout, crash logs.
- The game's milestones (GM1–GM18; GM12 dissolved by GP-9, 2026-11-20) are in `Docs/Game-Plan.md`, ticked there: GM1
  done 2026-11-15 (4130 + 565 = 4695 tests), GM2 done 2026-12-04 (10517 + 1375 = 11892 tests), GM3 started 2026-12-04.
