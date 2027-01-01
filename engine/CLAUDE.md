# engine/ (Statventure engine + the BRUTAL port of Stat Fick)

Read `Docs/Engine-Plan.md`, section "How to continue", before doing anything here. It has the current
task, the method (Chromium 152 references and source first, tests against them), the rule to keep the
docs and notes current, and the open design questions.

**Ask the user about design choices as soon as they come up — never improvise.** Use the question tool
with 2–4 concrete options (recommended first, with the reason), then record the answer with its date in
`Docs/Engine-Plan.md`. This covers anything the player would see, hear or do differently, looks,
behaviour the old game doesn't define, data formats, folder layout and scope. Don't ask what the code,
Chromium or the docs already answer. The one exception, M11's editor (the user, 2026-11-06): its own design is
the manager's, only choices that change the game go to the user (Engine-Plan.md, "Decisions for M11"; `Docs/Editor.md`).

**Stop when a milestone is finished** (tests pass, ticked in Engine-Plan.md, notes updated): report to
the user and wait for their go-ahead before starting the next one.

- The repo root is one folder up (`../CLAUDE.md`: the machines, git, the old game). Don't delete or
  overwrite without looking first.
- Build and test: `Tools/Scripts/test.sh` (Windows: `Tools\Scripts\test.ps1`); all tests must pass
  before a step counts as done. They pass the same on the PC's GPU, on a CPU Vulkan (the cloud) and
  on Windows: they act as Chromium on Linux with the reference PC's fonts and font settings.
  Since GM1 step 2 two test projects: `Tests/Statventure.Tests` (the engine's and the editor's) and
  `Tests/Statventure.Game.Tests` (the game's: its program `Game/Statventure.Game` and its data library
  `Game/Statventure.Game.Data` referenced; the shared infrastructure linked from the engine's tests); `test.sh` runs
  both, and the suite's count is their sum. `mutate.py` takes a mutation's `"project"` (the engine's tests without one).
  The game's tests read the log with `GameTesting.CaptureLog` side by side (2026-12-14): one sink for the process, put
  there before any test, each capture's lines kept for its own flow (an `AsyncLocal`, which the tasks and threads it
  starts take along), the level Info for the whole run (the linked `GpuFixture` lowers it to Warning, which drops captured
  Info lines, only where `STATVENTURE_GAME_TESTS` isn't defined: the constant is the game's tests' csproj's alone); a
  capture that swapped the process's sink and put it back lost a parallel test's lines. The engine's tests' captures
  still swap it, so their tests stay in non-parallel collections.
  `build.sh` lays out the game (`stat-fick` once published; `Statventure.Game` in `$STATVENTURE_GAME`), not the sandbox.
  Every build of the engine compiles its shaders before it embeds them (GM2-P51, 2026-12-03; `Docs/Renderer-3D.md`, "The
  shaders' build"): `Engine/Statventure/Shaders/Source/` into the git-ignored `Shaders/Bin/` with a manifest, each stage
  compiled again when its source, an include or its binary differs from what the manifest records (by content, never by
  file times; a stage that doesn't compile fails the build), so a plain `dotnet build` or a filtered `dotnet test` in a
  clean clone or after a rebase has the sources' shaders with no step before. A test run with `--no-build` after a shader
  source changed stops before any test with one message ("The engine's compiled shaders aren't its sources' (…)"):
  build again.
  Tests make their windows hidden (`WindowOptions.Visible = false`: a surface and a swapchain all the same, nothing
  shown; the default stays visible for the game). The one exception is `SwapchainTests`: a hidden surface isn't paced
  by every compositor, and wlroots hangs its five vsync frames (`Docs/Editor.md`, "How it works", step 3).
- Packs (`.pak`, `Docs/Assets.md`) in `git diff` as their dumps: once per clone, from the repo's root,
  `git config diff.pak.textconv engine/Tools/Packer/textconv.sh`.
  `Tools/Scripts/make-ui-pack.sh` makes `Assets/Packs/ui.pak` (the old game's five fonts and their licences, and the
  port's stylesheets from `Assets/UI/styles/*.css`, compiled as `ui/styles/<name>`; GM1 step 1a; since GM2 step 10 the race
  emblems' pictures `Assets/UI/emblems/<emblem>-<size>.png` at `ui/emblems/`, made from Blender's renders of the emblems
  by `Tools/Scripts/make-emblem-pictures.sh`: `Docs/Game/Hero.md`, "How it works", step 10).
  `Tools/Scripts/make-rooms-pack.sh [--moves] <folder>` makes `Assets/Packs/rooms.pak` (the shops' painted rooms, GM6 step C2;
  `--moves`: with what moves in them, GM6-115; without `--fresh` the pack's other pictures stay).
  `Tools/Scripts/make-spells.sh` writes the new and reworked spells from their approved drafts (`Tools/Spells/README.md`; `--check` says what isn't as it writes it; GM7 steps A4 to A6), then `make-data-pack.sh`;
  `Tools/Scripts/make-data-pack.sh` makes `Assets/Packs/data.pak` afresh from `Assets/Data/` (the game's records as JSON
  forms at their paths: the 28 races, `data/races/<id>.json`, written from the old `races.json` by the game's tests'
  converter with `STATVENTURE_RACE_DATA=write`, each race's swatches, colour titles and size in the hand (`itemSize`, GM3 step
  11) kept from its file; GM2 step 1, `Docs/Game/Hero.md`,
  "How it works", step 1). The maker's records (`data/looks/bodies|parts|presets`, GM2 step 6) enter it only with their
  models (GM2-P18): `STATVENTURE_LOOK_DATA=write` (the game's tests, `LookDataTests`) writes a body for each
  `models/humanoid/bodies/<race>-<sex>-<build>` in `models.pak` and the old game's preset of each race and sex with its
  average body (`Docs/Game/Hero.md`, "How it works", step 6), then `make-data-pack.sh`. Since GM2 step 5 `data.pak` also
  holds the first humanoid's bodies, parts and human presets and the game's look, `render/styles/game` (the engine's
  `render.style`, written from `Tools/Models/humanoid/looks/ember-hearth.json` with `STATVENTURE_STYLE_DATA=write`,
  `GameStyleTests`). Since GM3 step 3 also the forge's eleven tables (`data/forge/<kind>/<id>.json`, 220 entries,
  written from the old `forge-engine.js` tables by the game's tests' converter with `STATVENTURE_FORGE_DATA=write`, the
  materials', makers', stones' and inks' tones and the runes' glyph colours kept from the files (GM3-P68),
  `ForgeDataTests`; `Docs/Game/Arms.md`, "How it works", step 3), and since GM3 step 8 the 85 artifacts and 5 key items
  (`data/items/artifacts|key-items/<id>.json`, written from the old `objects/artifacts.json` and `key-items.json` with
  `STATVENTURE_ITEM_DATA=write`, `ItemDataTests`; "How it works", step 8), since GM6 step A2 the 71 consumables, 56
  ingredients and 62 recipes (`data/items/consumables|ingredients/<id>.json`, `data/alchemy/recipes/<id>.json`, by the same
  switch, the ingredients and recipes from the oracle's `town-data.json`; `Docs/Game/Towns.md`, step A2), since GM5 step A6 the 13 statuses
  and 12 reactions of the elements (`data/battle/statuses|reactions/<id>.json`, written by hand; `Docs/Game/Combat.md`, step A6). Since GM3 step 18's batch 2a it also holds the
  mod check's game side (the user's Q196; `Docs/Assets.md`, "The mod check's game side, shipped"):
  `make-data-pack.sh` writes `Assets/Data/data/mods/game-results.json` over every pack in `Assets/Packs` and packs again,
  so **run it after any pack changes** (the game's `GameCheckResultsTests` and `make-data-pack.sh --check` fail when it is
  stale; about three minutes with all the packs).
  `Tools/Scripts/make-world-pack.sh` makes `Assets/Packs/world.pak` afresh from `Assets/World/` (GM4 step A5: the world's
  records as JSON and the land's picture; `Docs/Assets.md`, "The world's records"), then runs `make-data-pack.sh`. The
  regions, links, continent and land are written by the converter (`STATVENTURE_WORLD_DATA=write` with the game's
  `WorldDataTests`), which keeps the fields the old game has nothing for; the other files are kept by hand, but the
  climates' numbers are never typed: change `Tools/ClimateFit/shares.json`, run `Tools/Scripts/make-climates.sh` (about two
  minutes, the packs too), then `ClimateTests`; so too after a change of the weather's rules.
  `Tools/Scripts/make-old-ground.sh [--check] [region …]` (step B4; Node, `old-game/` only read) exports the old game's 17
  regions' ground into `Assets/Ground/`, sources that aren't packed. `Tools/Scripts/make-ground-pack.sh [--check]` (step B5)
  bakes `Assets/Packs/ground.pak`, the continent's 246 tiles, out of `world.pak` and `Assets/Ground/`, then `data.pak`'s
  game results: run it after `make-world-pack.sh` whenever the land, a region's place, roads, rivers, settlements or sites,
  the borders, `world/tiling` or `Assets/Ground` change (`GroundPackTests` looks at seven tiles, `--check` at all).
  `Tools/Scripts/grow-land.sh <region> <seed>` lays a new region's land into the sea; then both packs again.
  The three new regions (step C8) are converted from the approved files in `Docs/Game/New-Regions/` by the game's tests'
  `NewRegionConverter`, over the old game's world (`OldWorldConverter`), by the same write; then both packs again. A text,
  road or zone of theirs is changed in the approved file (on the user's word), not in the record.
  `Tools/Scripts/make-scatter-pack.sh [--check]` (step D4) works out where the map's trees, rocks, ruins and houses stand from
  the regions' rules (`scatter`, `features`), the things' stances (`world.model`'s `stance`) and `ground.pak` into
  `Assets/Packs/scatter.pak` (`world/placed/<region>`), then makes `data.pak` again (10 s, 0.8 GB). Run it after
  `make-world-pack.sh` whenever a region's rules, single things, zones, roads or places or a stance changed, and after
  `make-ground-pack.sh`. A change of the way things are placed (`ThingPlacer`) raises its `Way` by one, or packs and mods
  keep the old places (`Docs/Assets.md`, "Where things stand"; `Docs/Game/World.md`, "How it works", "D4").
  `Tools/Scripts/make-map-models.sh build | check | glb | sheets` (step C7) makes `Assets/Packs/models-map.pak` from the
  user-approved builders in `Tools/Models/map/`: never change their shapes or colours.
- The old game's oracle (GM2-P13, GM2 step 2; `Docs/Game/Hero.md`, "How it works", step 2):
  `Tools/Scripts/make-old-game-references.sh [module ...]` runs the old game's own code on each module's case list
  (`Tools/OldGameOracle/modules/<module>.cjs`: its pure modules in Node, the cache's; the rules inside `app.js` in its
  headless test client, inside a headless cage of its own on the PC) into `Tests/Statventure.Game.Tests/Reference/
  old-game/<module>.json`, committed, the same bytes on every run (a test fails when the old game changed under them).
  The modules now: the levelling curves and the cap, the races' fold and loading rules (step 1's oracle, folded in), the
  new hero, the sheet's values and actions, a loaded character's correction (`save-correction`, Q45) and the old game's
  72 looks (`look-catalogue`, Node over `sprite-catalog.js`; GM2 step 6), the forge's tables (`forge-tables`, Node
  over `forge-engine.js`; GM3 step 3) and its rules (GM3 step 7, Node over `forge-engine.js`, their helpers in
  `shared/forge-cases.cjs`: `forge-ids`, `forge-items-weapons`, `forge-items-armour`, `forge-items-casters`,
  `forge-items-masterworks`, `forge-curves`, `forge-generate`; `Docs/Game/Arms.md`, "How it works", step 7), and the
  artifacts' and key items' rules (`artifact-rules`, in the test client: the loaders, the effects' labels, the masterwork
  artifacts' levels, the fold; its crafted inputs in `Tools/OldGameOracle/cases/artifact-cases.json`; GM3 step 8), and
  the inventory's texts (`inventory`, in the test client: the list, the details and the favourites as canonical texts of
  their markup; GM3 step 15), the paper doll's slots (`equipment-slots`, GM3 step 16) and Dev Mode's item catalogue
  (`item-catalogue`, in the test client: the list and Q5's form of it, the forges with the same draws, the Adds; GM3 step
  17), the old world's rules (`world-regions`, `-land`, `-zones`, `-routes`, `-caravans`, `-clock`, `-steps`, `-correction`
  and `-ground`, Node over `world-engine.js`, `continent-engine.js` and the map's painter; `world-hero-clock`,
  `map-window` and `map-camera`, in the test client; the old regions frozen for the tests, `World/OldWorld.cs`; GM4 steps
  A1, B4, B8 and C2, `Docs/Game/World.md`, "How it works"), and the towns' (GM6 step A1, Node over the old game's own page scripts, `shared/town/`, with the draws each result
  took: `town-wallet`, `town-stock`, `town-trade`, `town-reforge`, `town-anvil`, `town-apothecary`, `town-brewing`,
  `town-potions`, `town-rest`, `town-data`; a whole visit to a town as plain data in `shared/town/visit.cjs`). A later
  milestone adds a module (a case list and a small `run`) and its test.
- The old map window's captures (GM4 step A4): `make-game-references.sh map`, `make-scaled-game-references.sh 1.65 map` and
  `make-layer-references.sh <scale> map` (on the PC inside a headless cage; `--out <folder>` to compare), held by
  `GameMapCaptureTests`.
- Chromium 152 for references: `Tools/Scripts/chromium.sh` (Electron 44.5.0 from npm). `Tools/PaintReference` renders a
  fixture in an iframe; a fixture with `mainFrame: true` is rendered as a page's own document, as the game's and the
  editor's documents are. Use it where a fixed box or a box composited apart sits over the page (the top layer's
  tooltips, lists and bubbles; fixed dialogs): an iframe merges it into the page's layer and keeps LCD text where the main
  frame doesn't (`Docs/Compositing-Port.md`, "The iframe and the main frame"). Its size must be whole device pixels at
  1.65 (multiples of 20 px).
- A minimized window's document (hidden documents: visibility, unloading, Blink's timer throttling; `Docs/Scripting.md`,
  "Hidden documents"): references from `Tools/Scripts/make-visibility-references.sh` (about six minutes);
  `Samples/Statventure.Sandbox` with `--log-visibility` logs what a real minimize, restore and close do. (The sandbox is
  the engine's test bed since GM1 step 2: not published, logging as `statventure-sandbox`; from a script give it a
  scratch `XDG_DATA_HOME`.)
- The Documents folder (M9, character files; `Docs/Assets.md`): `Tools/Scripts/make-documents-reference.sh` captures
  Electron's `app.getPath("documents")` (and .NET's `MyDocuments` beside it) in 46 environments (about a minute).
- Blender 5.2 for the 3D references (M6 on): `Tools/Scripts/make-blender-references.sh [--out <folder>] [scene ...]`
  (`Docs/Renderer-3D.md`, "Reference harness"). On the PC the pinned official Blender 5.2.0 in
  `~/.cache/stat-fick-build/blender-5.2/` (GM2-P10, GM2 step 3a: the references' own build; `env.sh` sets
  `$STATVENTURE_BLENDER` to it; `Tools/Scripts/blender.sh` refuses any Blender but 5.2.x, the Flatpak's 5.3 among them,
  and runs it headless only). It also evaluates
  the animation scenes (`Docs/Animation.md`, "Reference harness": poses, NLA stacks, gear) and the F-curve scenes
  (`Tools/BlenderReference/evaluate_curves.py`, `Docs/Scene.md`, "How it works", step 2) and a posed test model's normals
  (`evaluate_normals.py`, `Reference/normal-scenes.json`: Blender's custom normals, `Docs/Renderer-3D.md`, "GPU skinning,
  how it's done"), and renders the sandbox's
  figure scenes. Its renders, evaluations and test models are committed, so the tests run where there's no Blender (the
  cloud). `--out <folder>` makes everything into a scratch folder and `Tools/BlenderReference/compare_references.py
  <folder>` compares it with what is committed (how a Blender build is proven: 5.2.0's, byte for byte).
- The game's humanoid models (GM2, `Docs/Game/Hero.md`, "How it works", step 3a): the Blender script family
  `Tools/Models/humanoid/` (`manifest.json`, `look.py` and its look files in `looks/`, `render.py`) through
  `Tools/Scripts/make-humanoid.sh build|check [name ...]` (builds the manifest's models; `check` rebuilds them into
  scratch and compares byte for byte), `render --out <folder> --name <stem> --model <glb> --look <look> --views
  front,three-quarter,side,back,close-up [...]` (a figure or a scene file in a look, drawn by the references' own
  Blender side, the ink laid over the shading as the engine lays it), `look list|write|check`, `framing`. The engine's
  playing view of a figure in a look: the sandbox's figure mode, `Tools/Scripts/play-figure.sh <body.glb> [--clips
  <glb>] [--play <clip>[+<clip>][:times],...] [--look <look>] [--view ...] [--size WxH] [--springs <data folder>]
  [--dump <folder> [--label]]` (keys: Space, Right/Left, Down/Up, A/D, 1-5, Escape; `--dump` writes frames and, with
  ffmpeg, `playing.mp4`, headless in a cage of its own; `--play` plays the named clips in turn, `idle+hold-bow` one laid
  over another, `--label` names the clip on a dump's frames: GM2 step 4b; `--springs` swings the figure's spring chains
  by a data folder's presets, `data/springs/<name>.json`: GM3 step 1).
  Since step 4a (`Docs/Game/Hero.md`, "How it works", step 4a) the first humanoid's models are built by the family's
  scripts (`manifest.json`: each model's builder, arguments and detail level, `levels.py`'s "full", which the game
  ships, or "battle", the geared man's in the tests' data) into `Assets/Models/humanoid/`, always with 8 Blender threads
  (QuadriFlow follows the count), every model's pieces joined per ink flag; `make-humanoid.sh clips <folder>
  <library.glb>` keys a folder of clip files (`clips/library.py` gives their form; the frame's test clip `rest-sway` is the
  tests' data); `Tools/Scripts/make-models-pack.sh` makes `Assets/Packs/models.pak` afresh from `Assets/Models/`. Since step 4b
  (`Docs/Game/Hero.md`, "How it works", step 4b) the family's 34 approved clips are data in `Tools/Models/humanoid/clips/`
  (the manager's, as keyed), built by the manifest's `clips` into
  `Assets/Models/humanoid/clips.glb` (`models.pak`'s `models/humanoid/clips`), held to Blender on both bodies
  (`AnimationScenes`' `humanoid-<clip>-male|female`). Since GM2-P23's task (`Docs/Game/Hero.md`, "How it works", "The
  keying kit") they are the output of the keying kit `Tools/Models/humanoid/clips/kit/`, byte for byte:
  `make-humanoid.sh keys [--check | --out <folder>] [clip ...]` writes the clips' keying sources (the clip modules, plain
  Python) and bakes them on the man built by the family's builders (Blender) into `clips/<clip>.json` with their hashes in
  `clips/kit/keyed.json` (`--check`: into scratch, compared byte for byte; about 11 s), `measure [--record | --check |
  --series <clip> <L|R> <from> <to> | --parts <clip> <frames>] [clip ...]` measures a clip before anyone sees it (each arm's
  wrist bend and forearm turn, jumps between keys, grips out of reach or in the trunk, every frame against the ground; the
  family's bounds `clips/kit/bounds.json`, the worst the 34 measure; `measures.json`), `clip-video --out <folder> <clip>
  [--every N] [--hold <stance>] [--gear <list>] [--plain]` renders it on a floor in the game's look (a video and a strip);
  `check` with no names runs `keys --check` and `measure --check` too; `HumanoidKeyingKitTests` holds the records and the
  bounds without Blender. The figures' small state machine is
  `Assets/Models/humanoid/machines/figure.json` (`models/humanoid/machines/figure`: `stand` looped, Q57). The
  figures are held to Blender's under `ReferenceLimits.DetailedFigure` (the user's Q55, tightened by Q58 and Q60 after
  GM2's ink task: each sample's sheet, a covered edge hidden as Freestyle hides it and the meshes' silhouettes,
  `Docs/Renderer-3D.md`, "Feature edges, how they're drawn"; a limit stays widened only where a scene measures past M6's,
  at the worst plus about a tenth; tightened once more by Q82 on the cel shading at each sample, the user's Q90 of
  2026-12-04: `Docs/Renderer-3D.md`, "Cel shading at each sample", where a device without sample-rate shading keeps
  shading once per pixel and the tests' `GpuFixture.PixelRateDevice` runs as one).
  Since step 5 (`Docs/Game/Hero.md`, "How it works", step 5) the game builds a hero's figure from its look
  (`Game/Statventure.Game/Figures/HeroFigure.cs`), and `Tools/Models/humanoid/assemble.py` assembles the same look in
  Blender from the data: `make-humanoid.sh assemble --out <folder> --name <stem> --look-hero <look.json> --data <folder>
  [...]` for pictures; `make-blender-references.sh` assembles and renders the game's tests' samples
  (`Reference/assembly-looks.json`, written with `STATVENTURE_ASSEMBLY_LOOKS=write`, `AssemblyTests`).
  Since step 10 (`Docs/Game/Hero.md`, "How it works", step 10) the nine race emblems: medallions in relief built by
  `Tools/Models/humanoid/emblems/medallion.py` from the chosen outlines `emblems/chosen.json` (the manifest's
  `emblems/<name>`, the races' `emblem` values; `models.pak`'s `models/humanoid/emblems/<name>`), coloured from the race's
  accent by one rule (`Game/Statventure.Game/Figures/Emblems.cs`, `emblems/palette.py`), held to Blender under
  `ReferenceLimits.Emblem` (the user's Q70); their pictures in `ui.pak` made by `Tools/Scripts/make-emblem-pictures.sh`
  (the game's tests write the scenes, Blender renders them, the tests make the pictures, `make-ui-pack.sh` packs them).
- The style of every model after GM2 (GP-11, the user, 2026-12-02; `Docs/Game-Plan.md`, "Decisions for the plan"): the
  anime look study's, described in `Docs/Game/Style.md` with its sheets in `Docs/Game/Style/` and its Blender scripts in
  `Tools/Models/anime-study/` (README there: a reference, not the humanoid family; no build or test runs them). GM2's
  models stay as approved; the old-style ones are reworked after the port.
- The fit bodies (GM3 step 2, `Docs/Game/Arms.md`, "How it works", step 2): the Blender family `Tools/Models/anime/`
  (its README; a port of the manager's approved builders) through `Tools/Scripts/make-anime.sh build | check | render`
  (the manifest's seven models, built with 8 Blender threads into `Assets/Models/anime/`; `check` builds them into
  scratch and compares byte for byte): the six fit bodies as mannequins and the fit woman's long hair as a part, left
  out of the models packs until step 18 (GM3-P50); since step 18's batch 2a the six are `models-mannequins.pak`
  (`make-models-pack.sh`), the hair still out.
- The forged items' part families (GM3 step 18, `Docs/Game/Arms.md`, "How it works", step 18): the Blender families
  `Tools/Models/weapon-parts/` and `Tools/Models/caster-parts/` (the manager's approved step 9 builders, copied as they
  were but for faces that lay in one plane, which now stand 0.2 mm apart) through `Tools/Scripts/make-parts.sh build |
  check | glb <folder> [family [path prefix ...]]`: each model built in the pinned 5.2.0 with 8 threads into scratch and
  packed, a pack per family (the user's Q138), `Assets/Packs/models-weapons.pak` and `models-casters.pak`, only the
  packs committed (Q139; `check` builds afresh and compares byte for byte; `glb` keeps the files). The game names each model by its path (`Game/Statventure.Game/Figures/PartModelPaths.cs`);
  the parts are held to Blender alone on sheets (`PartReferenceTests`, `Reference/part-scenes.json` written with
  `STATVENTURE_PART_SCENES=write`, git-ignored, its hash committed) and worn (`ForgedAssemblyTests`,
  `Reference/forged-looks.json` written with `STATVENTURE_FORGED_LOOKS=write`); `make-blender-references.sh` builds the
  `.glb` files into its own scratch to render both. Since its batch 2a (2026-12-14) also step 13's heavy armour and
  shields: `Tools/Models/garments/` (each heavy armour, the whole outfit with its helmet, by its maker on each of the six
  fit bodies: a `forge.garment` record listing its pieces' models, each piece stored once per maker and body, the user's
  Q190; built a Blender run per maker and body, `build.py --units`, about three hours in all, a unit two to ten minutes;
  since 2026-12-22 the remade heavy and light armour and the clothing, a run per maker, category and body) and
  `Tools/Models/shields/` (by the kind of the face), packed by `make-parts.sh` as `models-garments-<maker>-<sex>.pak`
  (the light armour and the clothing, since 2026-12-22, `models-garments-light-<maker>-<body>.pak` and `-clothing-`) and
  `models-shields.pak` (every pack file under 50 MB), and `make-parts.sh share <folder>` stores each shape on a body
  once whoever wears it, `make-parts.sh pack [--check] <folder> [family ...]` packs what `glb` built apart from Blender;
  the six mannequins are `models-mannequins.pak` (`make-models-pack.sh`). Since GM6 steps C3 to C6 also what a town sells
  and works with, `Tools/Models/things/` (its README), as `models-things.pak`: a model and its look for every consumable and
  ingredient (the build fails when one is missing), the carriage, the cauldron's and the anvil's parts; shown through
  `Figures/ScreenPictures.cs`, each held by `ThingGoldenTests` to a picture that was looked at. The game wears the armour through
  `ItemFigures.Armour` and `Shield`; a sample of them (each type by each maker on one body, the manager's choice) and
  every shield are held to Blender on sheets (`GarmentReferenceTests`, `Reference/garment-scenes.json` written with
  `STATVENTURE_GARMENT_SCENES=write`, git-ignored, its hash committed; `make-blender-references.sh [--parts <glb
  build>]`, which takes a build given instead of making one).
- The shops' rooms as pictures (GM6 steps C1 and C2, `Docs/Game/Towns.md`, "How it works"): `Tools/Models/rooms/` (its README) through
  `Tools/Scripts/make-room.sh <room> --out <folder>`: Blender measures a room, `paint.py` paints it, `moves.py` cuts out what
  moves in it. `Tools/Scripts/make-rooms.sh --out <folder>`: all rooms, hours and families, and on again where it was cut off.
- The spring bones (GM3 step 1, `Docs/Animation.md`, "Spring bones"): `Tools/Scripts/make-spring-references.sh` writes
  the test scenes (`Reference/spring-scenes.json`, from the test models `make_models.py` makes: `springs`,
  `springs-cape`, `springs-pendulum`, `springs-limits`) and runs pixiv's three-vrm on them in Node
  (`Tools/SpringReference/`, its bone length the specification's, `length.mjs`; the packages pinned, installed once into
  the build cache's `spring-reference`) into `Reference/spring-reference.json`; a minute.
- Cutscenes (M10, `Docs/Scene.md`, step 7): `Tools/Scripts/play-cutscene.sh jiruan [--volume 0-100]` plays Ji'ruan's intro, the proof, with its sound in
  the sandbox's window (Escape or its Skip button skips, R replays; `--dump <folder>` writes its frames instead);
  `Tools/Scripts/make-cutscene-references.sh` captures the old game's card in Chromium at the sampled times.
- The editor (M11, `Docs/Editor.md`): `Tools/Scripts/editor.sh [--player-folder <folder>] [--capture <file.png>
  [--frames N]]` runs the Statventure Editor from the repo (the dev setup, `--repo`, with the game's data library
  `Game/Statventure.Game.Data` built beside it; Release; from a script, pass a scratch player folder; `--capture` draws N frames, 30 by default, after the
  splash, saves the last and quits). The program's own command line (M12 step 6, `Docs/Packaging.md`): `statventure-editor
  [--repo <engine folder> | --game <game folder>] [--player-folder <folder>] [--capture <file.png> [--frames N]]`;
  without `--repo` or `--game` it takes the game's folder it remembers (`editor/game.json`), else asks "Where is Stat
  Fick?". Its screens against Chromium: run the tests once (they write `Reference/editor-fixtures.json`), then
  `Tools/Scripts/make-editor-references.sh [fixture ...]` (PaintReference at 1 and 1.65, an invisible window; only the
  named fixtures when given; from a headless compositor, make its output large, 2400 × 2400, at both scales; in a cloud session with
  `FONTCONFIG_FILE` on the settings `make-battle-references.sh` writes and `xvfb-run -s "-screen 0 2560x2400x24"`, or letters lose their
  subpixel antialiasing and tall pictures are cut off).
- Packaging (M12, `Docs/Packaging.md`): the decisions (two downloads, the game and the editor; the detail round Q1–Q28
  and Q29–Q30, the BRUTAL splash and credits, answered 2026-11-08), what exists, the method, the design and
  the eight steps. `Tools/Scripts/publish.sh [--version <v>]` (Windows: `publish.ps1`) makes the four archives
  (`stat-fick-<v>-linux.tar.gz`, `-windows.zip`, `statventure-editor-…`) into `release/` and checks them with
  `Tools/Scripts/check-packages.sh` (`--self-test` breaks each one rule at a time); `Tools/Scripts/end-to-end.sh
  [--publish] --version <v>` runs the two Linux packages as a player and a modder would, headless (since GM1 step 11 the
  game's own flow: its first start, settings, About, crashes, a second start, the editor's mod and two broken ones, a
  character made in-process by the game's `PlayerFolderTests` continued and loaded with `--run`, a mod switched off;
  the start screen and the windows judged by the approved look's colours read from their Chromium goldens; since GM2
  step 13 also the new hero's flow, driven by the game's `--do` and read from its log, for each playable race with looks
  the shipped data has, and since GM3 step 17 the forge and equip in Dev Mode's catalogue (a longsword and a full plate
  forged and put on, the slots judged by the approved rarity colours): about 425 s on the GPU and 780–840 s on lavapipe with the nine races (2026-12-04); not in
  `test.sh`, so a step that changes a screen, a command, a log line or a pack the flow passes through runs it once and
  keeps it passing: `Docs/Engine-Plan.md`, "How each step is finished", item 2); the listings, licence texts and the
  Visual C++ runtime's pin are in `Tools/Packaging/`;
  `Tools/Scripts/editor.ps1` is `editor.sh` for Windows. Every M12 choice is asked, the editor's packaging too (M11's
  exception ended with M11).
  `Tools/Scripts/release.sh [--dry-run | --self-test]` makes a release, a draft on GitHub (a real one only on the user's word).
- 3D figures' cost (GM5 step B2, `Docs/Renderer-3D.md`, "Skinned meshes and shadow maps, what they cost"):
  `Tools/Scripts/figure-benchmark.sh [--runs N] [--frames N] [--figures N[,N ...]] [--picture <folder>]` times a battle's
  figures at 1080p (Release; on the GPU with nothing else busy).
- Many of one thing in a 3D view (GM4 step B6, `Docs/Renderer-3D.md`, "Instances"): an `InstanceBatch` of placements and
  `Model.Draw(items, batch, palettes, ...)`, one draw a material for thousands; never a model item each (a view has 1,022
  model ids). What the camera can't see is left out by its bounds (`Renderer3D.SeenItems`), so an item whose vertices a
  shader moves must be given bounds that hold them (`DrawItem.PosedBounds`), or it vanishes at the picture's edge and its
  shadow is cut. A change to `mesh.vert`, `feature.vert` or `mesh_*.frag` goes into the shared `*_vertex.glsl` /
  `*_fragment.glsl`, which the plain and the instanced stage both include. `Tools/Scripts/instance-benchmark.sh
  [--rounds N] [--frames N] [--trees N] [--picture <folder>]` times 16,000 trees on the GPU.
- What a number of the battle is worth (GM5 step E1, `Docs/Game/Combat.md`, "The balance study"):
  `Tools/Scripts/battle-study.sh [weathers|statuses|reactions ...] [name ...] [--seeds N] [--threads N] [--with <folder>]` plays the
  same battles with and without each weather, status and reaction and prints the difference (Linux only, needs Node; half an hour for everything).
- Audio (M8, `Docs/Audio.md`): `Tools/Scripts/play-theme.sh [theme] [--volume 0-100]` plays the music on the real
  device, to listen to it (in a real terminal; testing it from a script, send only volume 0).
  `Tools/Scripts/play-sounds.sh [name ...] [--volume 0-100] [--candidates <folder>]` plays the game's sound effects the
  same way (GM1 step 4, `Docs/Audio.md`, "The game's sound effects": every effect in `audio.pak` with no names; the
  effects volume, 60 by default as the game's first start; `--candidates` a folder of patches to have approved by ear).
  The map's and the weather's 18 (GM4 step C9; "The map's and the weather's sounds" there) lie beside them, seven of them
  held; the user approved them as they are: change a volume where the game plays one, not a patch. A held one is started
  twice, left and right at 0.71 each, so that it is wide in a headset.
  The game's own themes (GM4 step B9; "The game's own themes" there): their sources are the JSON forms in
  `Assets/Audio/themes/`, copied into `audio.pak` after the old game's 55; `audio.theme`'s `seed` keeps an approved draft's
  draws under its final id. After a change: `make-music-data.sh`, `make-data-pack.sh`, `make-music-references.sh`,
  `make-theme-references.sh <theme>`. The old themes' background chords are corrected against the old game (GM4-78): the
  references load the old composer through `Tools/AudioReference/old-composer.cjs`, which puts the one term right;
  `old-game/` keeps the fault.
  `Tools/Scripts/audio-benchmark.sh [--split | --start [--warm] | --live | --effects] [theme ...]` times it (Release).
  References: `make-audio-references.sh [names]` (fixtures), `make-music-data.sh` (the music importer: the old
  JavaScript's themes, instruments, percussion and rooms, the game's sound effects and its own themes from `Assets/Audio/`,
  into `Assets/Packs/audio.pak`; on the PC from a script inside a headless compositor), `make-music-references.sh`,
  `make-native-references.sh`, `make-v8-math-reference.sh`. After changing the synthesizer also run `test-themes.sh`
  (62 themes: 20 minutes, up to 50 beside other work; `make-theme-references.sh` once per machine first, 3.1 GB in the
  build cache, one to two hours, then `combat@verdant-reach` with 28 renders by the command in `Docs/Audio.md`, "The old
  themes' chords", GM4-98); the normal suite doesn't need those.
- Tests must be able to fail: `Tools/Scripts/mutate.py <list.json>` breaks one rule at a time and reports what no test
  noticed (`Docs/Engine-Plan.md`, "How each step is finished"). Keep working files in
  `~/.cache/stat-fick-build/claude-work/`: a session's scratch folder is lost when the session restarts.
- On the PC a step is also checked on the CPU Vulkan the cloud uses (Mesa's lavapipe):
  `VK_DRIVER_FILES=/usr/share/vulkan/icd.d/lvp_icd.x86_64.json VK_ICD_FILENAMES=$VK_DRIVER_FILES Tools/Scripts/test.sh`.
- Reference sources: `~/.cache/stat-fick-build/reference-src/` (save new downloads there).
- The port of the game (after M12): `Docs/Game-Plan.md`, the game's milestones GM1–GM18, GM12 dissolved into GM4, GM6, GM9, GM10 and GM11 by the user's GP-9 (what each builds, its art,
  its checks against the old game, Blender and Chromium, its questions for the user); read its "How to use this plan"
  first.
- GM1 (Foundation), done 2026-11-15 (started 2026-11-13; 4130 + 565 = 4695 tests): its design doc
  `Docs/Game/Foundation.md` (the user's and the manager's decisions, what exists, the design with the program's seams,
  the steps, how each works, the user's "Checks by hand on Linux"). The next, GM2, started on the user's go (below).
  The old game was frozen for the recapture from 2026-11-13 until the manager's ok of 2026-11-15; a later change to it
  makes the game-screen references stale again (`Docs/Game/Foundation.md`, "Decisions").
- GM2 (The hero: the sheet, races and looks), done 2026-12-04, ticked on the user's word (started 2026-11-15; 10517 +
  1375 = 11892 tests): its design doc `Docs/Game/Hero.md` (the user's GM2-1–GM2-8, detail round Q1–Q42 and questions
  from the steps Q43–Q90, GP-8 the user's word on the 3D models, the manager's GM2-P1–GM2-P52; what exists, the method,
  the design, what GM2 makes with its counts, the steps, how each works, the user's "Checks by hand on Linux"). Its 3D
  work ran in Blender 5.2 through `$STATVENTURE_BLENDER` (the PC's Flatpak is 5.3; GM2-P10): the pinned 5.2.0 since step
  3a. The next, GM3, started on the user's go (below).
- GM3 (Arms and armour: the forge, artifacts and the inventory), started 2026-12-04 on the user's go: its design doc
  `Docs/Game/Arms.md` (the user's GM3-1–GM3-7, detail round Q1–Q16, picture round O1–O3 (answered with the manager's
  samples) and questions from the steps Q17–Q343 and Q383, the manager's GM3-P1–GM3-P73; what exists, the
  boundary, the method, the design, what GM3 makes with its counts, 23 steps in five waves, how each works, the user's
  "Checks by hand on Linux"). Its first work is the spring bones (step 1, `VRMC_springBone` 1.0 held to three-vrm run in
  Node, GM3-P2;
  `Docs/Animation.md`, "Spring bones"); armour is fitted to the six fit bodies (step 2 brings them in as mannequins) and
  the hero's figure holds only weapons and shields until the bodies' rework (Q1); its 3D design work is the manager's,
  in Blender 5.2 as GM2's (`$STATVENTURE_BLENDER`), in his scratch on the PC, out of a cloud session's reach (where,
  its tools and what step 18 takes from it: `Docs/Game/Arms.md`, "How it works", "The manager's art in scratch").
  Where it stands: `Docs/Engine-Plan.md`, "Current task".
- GM4 (The continent and travel), started 2026-12-22 on the user's go, beside GM3's last steps: its design doc
  `Docs/Game/World.md` (the user's answers GM4-1 to GM4-120, those of the last steps in their entries; the manager's
  GM4-P1–GM4-P29; what exists, the old game's faults, the design, what GM4 makes with its counts, 44 steps in five waves,
  how each works, the old checks): read a step's part of "How it works" before touching what it made. The three new regions,
  approved 2026-12-22 (step A6), are in `Docs/Game/New-Regions/`: a document with its map and a data file each, for step C8.
  The world is data (step A5): `Game/Statventure.Game.Data/World/` holds the records and their checks, `WorldTables.Load(data)`
  reads them; the oracle's tests ask the old game's world (`ContinentOracleTests.World`, GM4-P28), tests of today's game
  today's (`WorldDataTests.Continent`); no code names a region, a weather, a season or a model's slot (GM4-11, GM4-12, GM4-55).
  What the ground is at a point (region, land, zone, levels, speed, the carriage, the nearest settlement, a beaten hero's
  retreat) is asked of `Continent` (step B1; `GroundAt`), a way between two points, its minutes, where a hero is on it and a
  caravan's trip of `WorldRoutes` (step B2, made off the game's thread; no journey may be slower than the old game's,
  `WorldRoutesOracleTests`): never worked out again elsewhere. Distances in ported rules go through `JsMath.Hypot`, V8's to
  the last bit; a plain square root differs.
  The weather (step A3, `World/Weather/`): a pure library, the same on every machine, nothing saved but the seed.
  Time and travel (step C1): `WorldTime` (date, clock, light), `WorldTravel` (a journey: everything follows from the time
  since its start, never from the frame before), `WorldTrip` (boat, caravan), `WorldRecovery`, `WorldClock` (the running
  clock's rules, driven by hand). A step that is due is saved by `step.Into(save, context)` in one `GameSession.Change`, its
  events are told after that.
  An open character always has a world (step B3; `Session.Current.World`, the record `world.state`); `save.game` is at
  version 4 (the battle and the towns, 2027-01-01), and whoever adds a part to the save follows the list in "B3" ("What a later milestone does"). The hero is put
  somewhere only through `WorldState.At`; `GameSession.Continent` is the one `Continent`. What is paid and what is got for it
  goes into one `GameSession.Change`.
  The map's models (step C7): their colours are records, `Assets/World/world/looks/`, put together by
  `WorldLooks.In(region, season)` and made a palette by `MapPalettes.Of`; what stands on the map and where the ground opens
  under it is `Assets/World/world/models/`. Which regions winter turns white is the user's list (GM4-72). A slot's name is
  its colour for every model there is, so a new builder's names must be nobody else's. After a change of these files: the
  game's tests with `STATVENTURE_WORLD_DATA=write`, `make-world-pack.sh`, `STATVENTURE_MAP_SCENES=write` with
  `MapModelReferenceTests`, then `make-map-models.sh sheets`.
  Each region's town and castle city (part 3) is built of its own houses by `maptowns.py`, from the plans in `mapplaces.py`,
  with parts of `mapbuildings.py`: a changed tone or shared part changes the towns too, so they are the user's to see again.
  A region's own thing is `<thing>-<region>` in `Assets/World/world/models/` (`WorldTables.ModelIn`); the plain `town` and
  `castle-city` are for a region that has none.
  The map's window (step B8, `Game/Statventure.Game/Screens/Map/`, its sheet `Assets/UI/styles/map.css`), opened by
  `--run open-map`; the sheet's Map button stays off until D1. It changes nothing itself: `IMapTravel` (D1, D2), `IMapCamera`
  (C2) and `IMapView` (the 3D map) are set on `MapScreen` before `Attach`. Its fixtures put a plain box in the `surface`'s
  place (`MapScreenFixtures`), since a comparison masks a `surface` whole.
  The map's camera, mouse, names and marks (step C2, the same folder: `MapCamera` and `MapInput` without a document,
  `MapOverlay` and `MapNames`, `MapScreen.Mouse.cs`). `MapLook` is all a mark's place and a click hang on. Names and marks
  come from the data, so a new region needs no code. Names far out are placed once for each step of the zoom. The view may
  lie past the continent's edge under the caravan's list (GM4-130). The gauntlets are `Assets/UI/cursors/`; after a change to
  them or to `map.css` run `make-ui-pack.sh`, then `make-data-pack.sh`.
  The new regions' music and the title theme (step B9) are `hollow-tors`, `starpit-plain`, `low-city`, `combat@<region>` and
  `title`; which plays when is step D3's. The map's and the weather's sounds (step C9) are named in `MapSoundNames`; when
  each plays is step E2's, with the numbers of "The sounds".
- GM5 (Combat core), started 2026-12-23 on the user's go: its design doc `Docs/Game/Combat.md` (the user's GM5-1 to
  GM5-191, the manager's GM5-P1 to GM5-P17, the old battle's 32 faults, the weather in battle, the steps); the old
  rules in full in `Docs/Game/Survey/combat-rules-a.md` and `-b.md`. The old battle runs in plain Node, no Electron:
  `Tools/OldGameOracle/shared/battle/` (`kit.cjs`: a hero, a battle, scripted draws, the log; `node faults.cjs` there shows
  29 of the faults, about a second); step A1's eight modules `battle-*` play whole scenes in it (`scene.cjs`: fighters and
  actions as data, each action's draws and changes written), for the port's rules to be held to. The port's rules are
  `Game/Statventure.Game.Data/Battles/` (step A2: the formulas, a battle's fighters and their numbers; step A3: the
  turn, lasting effects, healing and loss, each action's list of events; step A4: attacks, what is worn, falls; step A5: items, traps,
  stances, Run; step A6: the elements' statuses and reactions, `battle.status` and `battle.reaction`, which `BattleElements.Load` gives to
  `BattleRules`; step A9: rewards and the end; step A10, `Mind/`: how enemies choose, by trying each action on copies of the battle; step A7: the weather,
  `Battle.Weather.cs`, `WeatherInBattle`; step A11: a battle as a save holds it, `State/`), without clock,
  screen or sound; the tests' `OldScenes` turns a scene into a `Battle`, `OldBlowsTests` names each place the port parts from
  the old game on purpose. How long an effect lasts is counted in one place, `Battle.EndsAfter` (GM5-16).
  The battle's screen (step C2) is `Game/Statventure.Game/Screens/Battle/`, opened in Dev Mode by the sheet's Combat tool or the
  command `open-battle-setup`.
  Its stage (step C4) plays what the rules reported as beats (`BattleStage`, `BattleShow`; all times in `BeatTimes`; the effects' and sounds' entrance is `BattleShow.Cued`).
  Its log (step C3): the sentences in `BattleStory` (a new event of the rules needs one, or a reason why not; each beside the old line in `Docs/Game/Combat-Log.md`), shown by `BattleLog`.
  Its looks (step D1): `StageEffects` plays the entries `data/battle/stage-effects/<name>` with the drawings of `Tools/Models/stage-drawings/draw.py`; one more status, reaction or blow is a file more, drawn on paper (GM5-105).
  Its sounds (step D5): `BattleSounds.Of`; what each patch is: `Docs/Audio.md`, "The game's sound effects".
  Its figures (step B1): the machine `Assets/Models/humanoid/machines/battle.json`, played by `Figures/BattleFigure.cs`, on the stage by `StageFigures`.
- GM6 (Towns), started 2026-12-23 on the user's go, beside GM5: its design doc `Docs/Game/Towns.md` (the user's GM6-1 to
  GM6-165, the manager's GM6-P1 to GM6-P13, the faults mended, the steps); the old rules in full in
  `Docs/Game/Survey/towns-trade.md` and `towns-alchemy.md`. New goods come every 12 game hours, not 6 (GM6-3). The rules are
  `Game/Statventure.Game.Data/Shops/` (step A3: the goods and how long they stay; `StockMaker` is given its lists and draws;
  step A4: buying and selling, `TradeRules`; step A5: the anvil at work, `Anvil`, over `Forge/ForgeRules.Reforge.cs`; step A6: the Apothecary, `AlchemyRules`, `Cauldron`,
  and `Items/PotionRules`) and the
  records of step A2 in `Items/` (`item.consumable`, `item.ingredient`, `alchemy.recipe`; what they do: `effect.applied`).
  The shops' windows (steps B2 to B4) are `Game/Statventure.Game/Screens/Shops/`, opened in Dev Mode by the commands
  `open-shop <blacksmith|tailor|general>` and `open-apothecary`. Behind them the painted rooms (step C2: `ShopRooms`, `TownRooms`, the sheet `shop-rooms.css`);
  the cauldron and the anvil are models (step C3: `Figures/PotView.cs`, `AnvilView.cs`).
  The old windows (step B1): `Tools/Scripts/make-town-references.sh [<folder> [state ...]]` captures them in 62 states (the pack's four among them), which
  `TownReferenceTests` reads (`Golden/town-*`). The old windows of magic (GM7's step C1): `Tools/Scripts/make-magic-references.sh [<folder> [state ...]]`, 76 states, read by
  `MagicWindowReferenceTests` (`Golden/magic-*`); what both share is in `capture-windows.sh` and `Reference/window-capture.js`.
- The symbols' icons (GM1-7, `Docs/Game/Foundation.md`, "How it works", step 3): the outlines and their box table in
  `Assets/UI/icons/`, written by `Tools/IconSheet/gen/build.py` (Python with shapely and fonttools; its README; `--check`
  after any change). `Tools/Scripts/make-icon-sheet.sh [--out <folder>] [--icons label=folder ...] [--symbols …]` draws
  every icon in Chromium beside the old glyph at each of the old game's uses (`Tools/IconSheet/uses.json`), both themes,
  the small ones enlarged, and at 96 px over its box (PaintReference; inside a headless cage of its own when cage
  exists); `--uses` measures the old game's uses again. Since step 7 the engine draws them: `FontLibrary.AddIcons`
  (`Text/IconFace.cs`) takes the icons' characters before any font, the canvas fills their outlines; the game's table
  `Game/Statventure.Game/Icons/GameIconTable.cs` is written from `Assets/UI/icons/` by the game's tests
  (`STATVENTURE_ICON_TABLE=write`, then rebuild) and given to a library by `GameIcons.AddTo`;
  `Tools/Scripts/make-icon-references.sh [scale …]` captures the icon fixtures (`Reference/icon-fixtures.json`, written
  by the tests) in Chromium (on the PC inside a headless cage with a 2400 × 2400 output).
- The game's program (GM1 step 2, `Docs/Game/Foundation.md`, "How it works", step 2): `Game/Statventure.Game`
  (`StatFickGame`, its parts in folders of their own, each a later step's; one instance per per-user folder), and its
  data library `Game/Statventure.Game.Data`; its command line for checks only (`--capture <png> [--frames N]`,
  `--capture-splash <png>`, `--about`, `--open <screen>`, `--run <command>[=<argument>]` (GM1-P20: any command as a
  click runs it, e.g. `--run continue`, `--run load-character=<file>`; never `open-game-folder` from a script, it opens
  a file manager), `--do click=<selector>|type=<text>|key=<keys>` (GM2-P48, GM2 step 13: input given to the page as a
  mouse and a keyboard give it, one step a frame after `--run`, each logged; a click waits up to 15 s for its element to
  be there, laid out, visible, enabled and not covered; a step that can't be done leaves the ones after it; `--capture`
  then counts from the last step: `Docs/Game/Hero.md`, "How it works", step 13), `--crash`, `--crash-thread`); run it from a script as
  `build.sh` lays it out (`$STATVENTURE_GAME/Statventure.Game`) with a scratch `XDG_DATA_HOME` and `ALSOFT_DRIVERS=null`,
  inside a headless cage.
- The game's screens against Chromium (GM1-P17, `Docs/Game/Foundation.md`, "How it works", step 8): the game's tests
  write `Reference/game-screen-fixtures.json` (`Tests/Statventure.Game.Tests/Ui/GameScreenFixtures.cs`; a part's fixtures
  in a class of its own implementing `IGameScreenFixtures`); `Tools/Scripts/make-game-screen-references.sh [fixture ...]`
  captures them as main frames (`mainFrame`, sizes in multiples of 20 px) at 1 and 1.65 into `Golden/game-screen-*.png`
  (on the PC inside a headless cage with a 2400 × 2400 output).
- The survey the game plan was written from (2026-11-12, `29d110d`; a snapshot): `Docs/Game/Survey/`, its README first.
- Notes kept from earlier sessions (history, gotchas, recipes): `Docs/Notes.md`.
