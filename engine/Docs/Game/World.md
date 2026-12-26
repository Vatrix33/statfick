# The continent and travel (GM4)

The game's fourth milestone (`Docs/Game-Plan.md`, GM4): the map window over the sheet with one continent of 20 regions
in 3D, seen from straight above; travel on it with a running clock, the boat, caravans and the carriage's rules; day,
dusk and night; moving weather (port task 15); music that crosses over at the borders; and the three regions the old
game left empty, drafted, approved and built as far as the map goes (GP-9).

Written on 2026-12-22 (docs only, the branch `gm4-design` from `4e4ac45e`) from four surveys made that day for the
manager: the rules, the data and the save; the window, the input, the music and the sounds; the engine, the terrain and
the art; the weather and the new regions. Each was checked against the code by a second reader. The surveys aren't in
the repo: what a step needs of them is here.

Paths are relative to `engine/` unless they start with `old-game/`. A script named alone (`map.js`) is in
`old-game/scripts/`; the old game's last commit is still `63aeeeda`, so its line numbers hold. **C** is a continent
unit: 40/3 C make a kilometre, so 1 C is 75 m. A region has its own **local** units, 1600 × 1000 of them;
C = the region's origin + local × 1.4 (`continent-engine.js` 14 and 43).

**Where the numbers come from.** "Measured" means computed from the old game's own code in Node: its pure modules load
with `require` in this order, `world-region-data.js`, `continent-shape.js`, `continent-engine.js`, `world-engine.js`,
and put `ContinentRules` and `WorldRules` on the global object. Every such number was computed twice, by the survey and
by its second reader. An *estimate* is arithmetic, not a measurement. A **draft** isn't decided.

## Decisions

### The go, and working beside GM3 (the user, 2026-12-22)

- **GM4 starts while GM3 is being finished,** on the user's word. GM3's open work keeps its files: GM4's steps wait
  for them where "Steps" says so.
- **Up to six workers at once** for GM3 and GM4 together, in place of the plan's four; two are GM3's until it is done.
  One full test run at a time and one Blender at a time still hold, and the user is told before anything heavy on memory
  starts.

### The user's decisions of 2026-11-20

In full, with the options not taken, in `Docs/Game-Plan.md`, GM4, "Decisions for GM4". In short: **GM4-1** the 3D terrain
in the game's look with the old map's parchment frame, compass, scale bar and inked labels; **GM4-2** two shared models,
one for castle cities and one for towns; **GM4-2b** each of the three sites its own small model after the old icons;
**GM4-3** a marker for the hero; **GM4-4** the new regions' land made here (GP-9); **GM4-5** the clock as in the old
game; **GM4-6** unentered regions as blank parchment; **GM4-7** an inked gauntlet as the cursor, open over the map,
closed while dragging; **GM4-8** a small set of map sounds; **GM4-9** the new regions drafted by the port and approved;
**GM4-9b** castle cities allowed in them, with their caravan stop; **GM4-10** a region theme and a battle arrangement
for each.

### The user's decisions since the go (2026-12-22, the question tool)

- **GM4-11 How the regions are built: "All data, can grow (Recommended)".** Every region (its place, roads, zones,
  settlements, exits, levels, climate, terrain) is records and images in the game's data; no region is named in code;
  the land, the borders and the map's frame are rebuilt by a script, so the continent can grow past today's coast; an
  expansion is content work only. (Not data with draft 6's size kept; not partly in code, as the old game.)
- **GM4-12 Weather in mods: "Yes, like everything else (Recommended)".** Asked as: "Can mods add weather of their own?
  Regions and their climates are data that a mod can change. The 23 kinds of weather could be too: name, when each comes
  and eases, how much it slows travel, its look and its sound." So a mod can add kinds of weather of its own or change
  one of the 23. (Not the climates only.)
- **GM4-13 The rocky highlands: "The Hollow Tors (Recommended)".** A grey stone tableland full of great round
  sinkholes with gardens in them, and a castle city built down the walls of the largest. (Not the Unhewn Kings, giants'
  quarries with a row of colossal half-carved figures; not the Kitewind Cliffs, terraced sea cliffs with signal kites.)
- **GM4-14 The steppe: "The Starpit Plain (Recommended)".** Grassland pocked by fallen stars, with iron miners in the
  pits. The Starfall sky comes more often here than elsewhere, which changes the approved weather list's "rare clear
  nights anywhere" for this one region. (Not the Greatherd, the road of giant grazing beasts; not the Drumgrass, riders'
  clans who speak by drum.)
- **GM4-15 The west-coast delta: "The Low City (Recommended)".** The drowned capital of an older realm, streets under
  clear shallow water, its bells still ringing. (Not the Thousand Mouths, a bright country of channels and stilt towns;
  not the Kiln Flats, a potters' land with an army of clay soldiers.)
- **GM4-16 The delta's levels: "75–85 (Recommended)".** It fills the gap between Duskpine (60–75) and the Summit (85 and
  up): no region had a fight between Levels 76 and 84. The Jungle (45–65) and Saffron (35–50) beside it are far lower, so
  the level in the header is the warning (W23). The highlands keep 15–30 and the steppe 20–35. (Not 50–65 as on the
  approved map; not 65–80.)
- **GM4-17 Roads of the new regions: "Where the new towns need them (Recommended)".** Highlands to the Sunward Coast and
  to the steppe; steppe to the Alder Vale; delta to Canopyhold and to Ravenwatch. 10 of the 55 caravan trips get
  shorter, all through the delta. (Not the same without Ravenwatch; not a road to every neighbour, which shortens 26.)
- **GM4-18 The carriage in the new regions: "By the ground, with a way through (Recommended)".** Not over rock, marsh or
  water (W10), but every new region has an open way through besides its roads. This settles W10 against W33's "the
  uncharted land may be crossed". (Not everywhere, rock and shallows included; not on roads only.)
- **GM4-24 When night begins for Stormwake's heavier rain (WX15): "20:00 to 05:00".** Not the recommendation: the rain is
  one step heavier only while the map's header says "Night". (Not 18:00 to 06:00, as the old game, while the lanterns
  burn.)
- **GM4-25 Thunder in Stormwake at night: "A third of the hours (Recommended)".** By day about one hour in twelve. (Not
  most of the night's hours, as the old game.)
- **GM4-27 Does the planned route look at the weather: "Only the arrival time (Recommended)".** The planned way is the
  fastest in clear weather; the arrival time counts the weather as it stands now. The planner never asks the weather.
  (Not both; not neither. Foreseeing the weather is the Forecast class's, WX11.)

The five about the sound and the window, answered in the evening:
- **GM4-19 Two repairs in the engine's sound: "Both (Recommended)".** The music always fades, also when it changes while a
  piece is still fading in or out, where about 1 time in 14 the old game stops that piece dead; and a sound that has
  started can be held, faded and stopped, which rain and waves need. (Not only the sounds; not only the music, with rain
  and waves made of short repeats.) Built by A8.
- **GM4-28 The old window's six small faults: "All six (Recommended)".** Faults 3 to 8 of "Faults of the old game" are
  repaired: the button says "Whole map", the scale bar goes to 500 km, the arrow keys always work, Space does nothing
  there, a trip is finished when you quit, and during a trip the only thing to do is to skip it. (Not only 4, 6, 7 and 8;
  not none.)
- **GM4-29 The weather in the header: "Both (Recommended)".** "Dusk · Light Rain", and in clear weather only "Dusk". (Not the
  weather in place of the light's word.)
- **GM4-30 The map's sounds: "Eleven (Recommended)".** Steps, hooves, the boat's waves, the caravan's wheels, rain,
  thunder, wind, hail, a destination set, an arrival, a region entered for the first time; each approved by ear later,
  from two or three candidates. (Not eight, without the last three; not fifteen, with steps that change with the ground.)
- **GM4-31 Where rain, hail, thunder and wind are heard: "Only on the open map (Recommended)".** (Not also on the sheet,
  softer.)

The weather's answers and those about the start screen, Dev Mode, the sheet and the towns' colours (2026-12-22, step A3):
- **GM4-20 Which weather moves over the land: "Fog drifts too".** Not the recommendation: as drafted (table "Which events
  move"), but fog also drifts, for some hours, off the coast, the lakes and the marsh.
- **GM4-21 How often each weather comes: "It should be realistic"** (own words), made precise by **GM4-54: "Real climates
  (Recommended)".** Each region takes its shares of time from a real place like it; the magical weather (ash, spores,
  miasma, the Rift, the skies) and Stormwake's rain stay as drafted. **GM4-62 The table that came of it, by region and
  season: "As real (Recommended)"** (under "Climates"). (Not more wild weather, with thunder, gales, hail, blizzards and
  sandstorms about three times as often; not clear skies about a third more often.)
- **GM4-22 How long one weather lasts: "Random, with weighted for realism"** (own words), made precise by **GM4-56: "Real
  lengths by type (Recommended)".** Each weather has a range of its own, mostly near its usual length, seldom extreme.
- **GM4-23 How much bad weather slows travel: "As drafted (Recommended)"** (table "Slowdowns"). (Not half as much; not
  half as much again.)
- **GM4-26 How far Heavy Ash reaches: "400 km".** Not the recommendation (500 km); not 650.
- **GM4-39 The towns in their region's colours: "Yes, stone and tile (Recommended)".**
- **GM4-45 What plays on the start screen: "A title theme of its own".** Not the recommendation (the Alder Vale's theme).
  **GM4-59 Its mood: "Calm, then grand (Recommended)"**: quiet like embers in a hearth, growing into a broad melody. The
  user hears two or three drafts before one is chosen.
- **GM4-46 Dev Mode's map tools: "Yes (Recommended)"**: own the carriage, open every region and caravan, set the hour,
  the season and the weather.
- **GM4-47 The weather on the character sheet: "Yes, beside the time (Recommended)".**
- **GM4-58 The land's look by season: "Yes, colours and snow (Recommended)"**: fresh green in spring, golden fields in
  summer, red and yellow woods in autumn, snow on the ground in winter where it gets cold; deserts, jungle and Cinder Isle
  nearly the same. **GM4-60 The four seasons as pictures: "Approve (Recommended)".**
- **GM4-73 The Stoneveil Summit, Frost against the Aurora, which need the same clear nights: "Keep the Aurora
  (Recommended)"** (2026-12-23). The clear nights belong to the Aurora, 5 % of the time as in the table; Frost comes to
  about 3 % over the year in place of 10.
- **GM4-74 The Saffron Expanse, a Gale round every sandstorm: "Yes, leave it (Recommended)"** (2026-12-23). The wind rises
  before a sandstorm and drops after it: Gale about 6 % of the time in spring and summer, 1 to 3 % in autumn and winter,
  though the table has none.

One about the old music, asked during B9 with three old themes to compare by ear:
- **GM4-78 The old themes' background chords: "Correct them everywhere (Recommended)"** (2026-12-24). In 46 of the 55
  old themes they play in a different key from the rest, a fault in the old game's code. (Not left as they are.) Built
  by B9a.

The new music, chosen by ear on 2026-12-24 from offline renders. Built by B9:
- **GM4-77 The start screen's title theme: "C: What the Fire Remembers"**, not the recommended draft: a lone clarinet, then the
  whole orchestra and a choir with the same tune. (Not A, "Embers and the Open Road", a cello over a lute, steady and
  unhurried; not B, "A Lantern in the Hills", a light, swaying flute.)
- **GM4-79 The Hollow Tors: "1: harp as an echo (Recommended)".** The harp gives back the lute's phrase before the lute has
  finished. (Not 2, where it answers after the lute, over low strings that run like the river.)
- **GM4-80 The Starpit Plain: "1: falling notes, clarinet (Recommended)".** (Not 2, with an oboe's long tune and striding
  cellos.)
- **GM4-81 The Low City: "2: the evening hymn"**, not the recommended piece: a choir's hymn, given back from below. (Not 1, eight
  bells and the cellos' lament.)
- **GM4-82 The Starpit Plain's key: "A semitone higher (Recommended)".** E instead of the approved draft's E flat, in which the
  held notes clash almost all the way through the crossfade to the Alder Vale; the region's battle music too.
- **GM4-85, GM4-86 and GM4-87 The battle music of the Hollow Tors, the Starpit Plain and the Low City: "Take it
  (Recommended)"**, each as heard: the region's own tune at a run.

One about a check, asked on 2026-12-24 after the full themes were compared with Chromium again:
- **GM4-98 The Verdant Reach's battle music just misses the check: "Better reference (Recommended)".** For 18 ms Chromium itself
  comes out one of two ways by chance, and the four renders of the reference had only the one. The reference of
  `combat@verdant-reach` is made from 28 renders; the distance allowed for this piece goes from 0.000137 to 0.000172, and the
  rule stays for all. (Not 16 variants in the test for a piece that fails; not leaving it.) `Docs/Audio.md`, "The old themes'
  chords", has the command.

The map's and the weather's sounds, chosen by ear on 2026-12-24 from a page with three of each, alone and over a region's music. The
user's answer to all twelve, in their own words: "All good", which takes each as recommended. Built by C9:
- **GM4-109 Steps: boots on a dirt road.** (Not a swish through grass; not a pen that draws the way on the map.)
- **GM4-110 Hooves: a hard road, a clear clip-clop.** (Not dull thuds on soft ground; not softer hooves with a harness bell.)
- **GM4-111 The boat: under sail, the bow cuts the water and the wood creaks.** (Not one slow, big wave after another; not small
  waves slapping the hull.)
- **GM4-112 The caravan: the wagon rolls softly, harness and goods clink.** (Not wheels on a stony road; not an axle that creaks.)
- **GM4-113 Rain: drops on leaves**, single ones in light rain, close together in heavy. (Not an even rush; not drops into puddles.)
- **GM4-114 Thunder: a long, rolling rumble.** (Not a sharp crack first; not one boom and its echoes.)
- **GM4-115 Wind: broad and low.** (Not howling round rocks and masts; not in dry grass and leaves.)
- **GM4-116 Hail: hard grains on stone.** (Not dull knocks on a roof; not glassy little grains.)
- **GM4-117 A destination set: two quick pen strokes that make a cross.** (Not a pin; not two plucked notes.)
- **GM4-118 An arrival: the pack set down**, a thud, a buckle, the cloth. (Not three plucked notes; not a village bell.)
- **GM4-119 A region entered for the first time: the parchment pulled back and laid flat.** (Not a far horn; not high, clear notes.)
- **GM4-120 Rain in the Stormwake Hills, whose music has rain and thunder: the game's as loud as everywhere.** (Not the music alone;
  not the game's at half.)

One about the mix, from B9's measurements, answered on 2026-12-24:
- **GM4-102 A sound effect on the loudest moment of the music can pass full scale for an instant: "Leave it, measure again
  (Recommended)".** Nothing changes; it is measured again once the battle's and the map's sounds are in the game (D3, E2).

GM4-32 to GM4-35 are answered below; GM4-36 to GM4-38, GM4-40 to GM4-44 and GM4-61 are answered too, the last of them on
2026-12-23; the steps that carry them out record them. No question of GM4 is open. Six more came with A6's drafts and were answered
at once:
- **GM4-48 The Hollow Tors' draft: "Approve (Recommended)".** As drafted: names, zones, Deepgarden and Skywell, roads,
  weather, outlines, music, and the harpy dungeon's place at Featherfall Head, the southern cape
  (`New-Regions/hollow-tors.html`).
- **GM4-49 The Starpit Plain's draft: "Approve (Recommended)"**, with Ironfall and Rimwatch
  (`New-Regions/starpit-plain.html`).
- **GM4-50 The Low City's draft: "Approve (Recommended)"**, with Ebbgate and Saltstair, and with its road making 10 of
  the 55 caravan trips shorter and cheaper (`New-Regions/low-city.html`).
- **GM4-51 Starfall over the Starpit Plain: "One night in 6 (Recommended)".** Elsewhere it stays about one in 30.
- **GM4-52 The Starpit Plain's south: "Iron Barrens, carriage yes (Recommended)".** The Iron Barrens (Level 28–33) fill
  the whole south, 39 % of the region, and the carriage may drive there, down to the Deep Desert's edge.
- **GM4-53 The route planner: "Always the fastest way (Recommended)".** On foot and by carriage, over any distance, never
  over ground the carriage can't drive. Some old journeys get quicker; none may get slower than the old planner's way
  over the same land ("Faults of the old game", 1 and 9; "The rules").

The seasons came with the weather's answers the same day (the records: "How it works", "A5"):
- **GM4-55 Seasons: "Yes, four seasons".** Not the recommendation. More snow and frost in winter, more thunder in summer,
  more fog in autumn; the game gets a calendar with seasons.
- **GM4-57 A season's length: "30 days (Recommended)".** A year of 120 game days; every new hero begins in spring.
- **GM4-63 How the date is shown: "Day of the season (Recommended)".** "Summer 12 · 08:00", from the second year on
  "Summer 12, Year 2 · 08:00", and in shops "Stock refreshes at Summer 13 · 06:00". The count of all days goes.

The look samples (A7) were answered the same day, each chosen from pictures of the choices:
- **GM4-32 How towns and trees stand: "Upright (Recommended)".** As on an old map, while the ground, distances and clicks
  stay exact. (Not truly from above, roofs and crowns only.)
- **GM4-33 How the land looks: "Bright and clear (Recommended)".** Flat colours like the new weapons and armour, soft
  shading on hills, ink only at coasts, roads and ridges: no hatching and no height lines, so the old map's aren't taken
  over (B4). (Not dark and hatched, "Ember, hearth"; not bright with the old map's height lines.)
- **GM4-34 How large towns are: "Grow with the land (Recommended)".** Never smaller than today's picture. (Not always the
  same size on the screen; not true to the land, a dot when zoomed out.)
- **GM4-35 How dense the forests are: "Closed crowns (Recommended)".** Single trees at the edge, about as dense as today.
  (Not fewer, larger trees; not exactly as today, closed crowns in four regions only.)
- **GM4-60 The four seasons' look: "Approve (Recommended)".** Spring, summer, autumn and winter as shown in the farmland
  and in the forest.

One came with B3, asked on 2026-12-24 (built as B3b: "How it works", "B3", "An older character's file"):
- **GM4-90 An older character's file: "Keep it once (Recommended)".** An earlier version of the game can't read a save a
  later one wrote. So the first time a later one writes a character, the file as it was stays beside the new one under
  a name of its own and is never overwritten. To go back to the earlier version the player renames it by hand. It holds
  for every later change to the save as well.

Three came with the bake (B5), answered on 2026-12-24 from pictures painted out of the real ground:
- **GM4-75 How the grounds of two neighbouring regions meet: "C: a soft blend".** Not the recommendation. As in the
  pictures: over the old map's own width, 70 C to each side of the wandering line, one region's ground goes over into
  the other's. (Not A, interlocking patches with clear edges; not B, a sharp line.) Where three regions meet, all three
  are mixed, so no edge is left there (the manager, the same day, from pictures of those places).
- **GM4-76 May the slopes of the three Stoneveil regions be joined into one mountain: "Joined (Recommended)".** Coast,
  roads and towns stay exactly where they are. (Not as in the old game, where the slopes end at each border and start
  again.)
- **GM4-91 How much dry ground the town of Rainford gets, which the old map paints over the water of its flooded plain: "A: a
  little (Recommended)".** As in the picture: 50 to 70 C round the town (every settlement, site and start), 6 to 14 C to
  each side of a road, with a shore that wanders. (Not B, 100 to 120 C.)

Two came with B8, asked on 2026-12-24 (with pictures of each choice; "How it works", "B8"):
- **GM4-100 The caravan's list in a low window: "1: Full height (Recommended)".** The map is so low in the smallest
  window that not one city has room in the list. In windows up to 820 px high it lies over the map window's whole
  height, so five cities show at once; it covers part of the header and the buttons while it is open, and its × closes
  it. Higher windows stay as they are. (Not over the frame alone, with or without the line below the cities.)
- **GM4-101 The "Carriage" button while the carriage is on: "1: Color and background (Recommended)".** Gold on a warm
  ground in the dark theme, dark red in the light one, as the old stylesheet meant it ("Faults of the old game", 16).
  (Not the colour alone; not as in the old game, where on looks like off.)

Eight came with C2, asked on 2026-12-24, the last one on 2026-12-25 (with pictures where there was something to see;
"How it works", "C2"):
- **GM4-127 The names, the hero's marker and the flag: "Approve (Recommended)".**
- **GM4-128 Names over the whole continent: "B: Only regions".** Not the recommendation. A castle city's name shows
  there while the city is pointed at or in focus. (Not both, with the cities' names readable; not as on the old map.)
- **GM4-129 The hero's marker far out: "A: Larger, without "You" (Recommended)".** It and the flag shrink to 60 % of
  their size at the most, where the other marks go down to 30 %.
- **GM4-130 The road of a city pointed at in the caravan's list: "A: Beside the list (Recommended)".** It is fitted into
  the part of the view the list leaves free.
- **GM4-131 The pointing gauntlet: "A: The fingertip (Recommended)"** clicks, not the picture's middle.
- **GM4-132 The landscapes' names on the ground: "All in capitals (Recommended)",** in spaced letters, in all 20
  regions. Everywhere else they stand as they are written.
- **GM4-133 A river called The Lostwater: "Crossing the Lostwater" (Recommended).** A name that begins with "The" gets a
  small one in the middle of a sentence.
- **GM4-134 The old game's two sentences with a capital one in the middle, "Entered The Verdant Reach." and "Along the
  road into The Verdant Reach to Greenwatch": "Small "the" there too (Recommended)"** (2026-12-25). One rule for every
  sentence of the map; where a name begins one or stands alone it keeps its capital.

Five came with where things stand (D4), answered on 2026-12-25 from pictures; the whole of each in "How it works", "D4":
- **GM4-135 Where trees, rocks and ruins stand: "Approve (Recommended)"**, with one change: in winter the deepest forest has no colour of
  its own.
- **GM4-139 The Alder Vale's deepest forest, which is of pines, in winter: "Pines stay green (Recommended)"**, as all pines do.
- **GM4-136 How many weapons lie on the Ancient Battlefield: "B: Where the fighting was (Recommended)".** (Not A, as many as on the old map.)
- **GM4-137 Whether the deepest part of a forest looks different: "A: Darker and larger (Recommended)".** (Not B, larger only; not C, the same.)
- **GM4-138 Seabridge, whose harbour lies almost 30 km from the sea: "A: A bay (Recommended)".** D2 makes it.

### Told to the user, not asked (2026-12-22)

These follow from earlier answers:
- **The carriage's planner is repaired,** as W30 ("the fastest way") and W34 decide ("What exists", "Faults of the old
  game", 1).
- **Ravenwatch is out of the carriage's reach by road** (W33 closes the Battlefield off its roads, and its road has three
  gaps of 11 to 15 km). The delta's new road (GM4-17) opens another way: with it 24 of the 29 other old places have a way
  for the carriage to Ravenwatch, all of it by road on Duskpine's side (A6, measured; the Low City's document says it).
- **The Alder Vale's header shows "Level 1–15",** which the old one leaves out (W23).

### The manager's decisions (GM4-P1–GM4-P29, 2026-12-22)

Internal: no player sees them, or an earlier decision already fixes what is seen.

- **GM4-P1 The save.** `save.game` goes to version 3 with one new field, `world`, null by default (null means a new
  world); the weather's seed is a field of the world's record from its first version. One step (B3), not two. A field on
  `save.game` itself needs a new version, because the layout's signature lists the fields.
- **GM4-P2 Rest, camp and forage aren't GM4's.** Rest and camp are GM6's, forage is GM10's, as the plan has them. The
  arrival text loses its second sentence ("You can rest here.", `map.js` 891) until GM6.
- **GM4-P3 No field for the last region with music.** W28 and W29 end once the three regions have content. A region
  without a theme of its own (a mod's) plays `alder-vale`.
- **GM4-P4 More fights when the weather slows you** is GM10's question: the encounter timer moves on only in
  `checkTravelEncounter` (`map.js` 839–858), which GM10 ports.
- **GM4-P5 What isn't modelled:** the carriage (GM4 makes the switch's icon; the model belongs to the General Store,
  GM6), the Vampire Citadel (it is Nocturne Keep's zone name for anyone who can't enter, `world-engine.js` 442, so it
  takes the castle-city model), exits and waymarkers (today's map draws none).
- **GM4-P6 The land's source.** Draft 6's approved field stays one continent-wide grey picture. A later region past
  today's coast brings a land image of its own. Joining, stamping and borders are one C# implementation in
  `Statventure.Game.Data`, used at load by the rules and by the bake. The rules need no bake; the picture does: a moved
  town needs the tiles, the shore distances and the owners baked again.
- **GM4-P7 The languages.** The one-time export from the old game is Node, because it has to load the old modules. The
  bake is C# through the packer, which already references the data library. So there is one border and land code, and a
  modder needs nothing installed.
- **GM4-P8 The weather's hash.** A small public SplitMix64 in the data library; `GameRandom` stays where it is and calls
  it. The weather stays apart from the game's random draws (GM1-5).
- **GM4-P9 Night, dusk and weather tints** are one wash inside `View3D`, laid on before the glow, so lit windows, lava
  and lightning stay bright. Until D5 a half-transparent box over the view stands in.
- **GM4-P10 Fronts are calculated, not simulated.** Their state is the seed and the clock; nothing else is saved. The
  price, accepted: a changed climate changes the weather of a running save.
- **GM4-P11 The slowdown is a function** of place, minute and "on a road", not one factor: a single frame can cover up to
  14 game minutes.
- **GM4-P12 One height field** in the region's record (its south and its north edge) drives both the snow line and the
  mountain's fog. The painted height drives no rule.
- **GM4-P13 The records' first version holds what every part needs,** not only the rules: "The records" below lists it.
- **GM4-P14 Two packs.** `world.pak` for the records and the land, small and often changed; the tiles in a pack of their
  own, about 8–10 MB (*estimate*), changed only by a bake.
- **GM4-P15 Two borders, as in the old game.** The rules' border is straight (the nearest rectangle), the painted one
  wanders. They differ on 11–12 % of the land (measured), and the header can change up to about 36 km from the painted
  line.
- **GM4-P16 One trip, one change.** That a boat or caravan trip should be a single change of the save, and that quitting
  in the middle of one loses the fare today, are the same matter. It was asked with the window's small faults, because the
  plan has such cases asked, not fixed in silence; GM4-28 repairs it.
- **GM4-P17 The painted mist stays.** Six regions have standing banks of cloud, mist or smoke; task 15 adds a Fog event
  over the same marshes. Both live in one layer. Whether they are too much together is judged on the pictures of D7 and
  E1.
- **GM4-P18 A link between two regions is a record of its own,** so an expansion or a mod joins a new region to an old
  one by adding a file.
- **GM4-P19 `JsMath.Pow` becomes public** (it is internal to the audio): the rivers' and roads' cubic curves need V8's
  power to come out as the old game's.
- **GM4-P20 Zone levels in GM4's records,** the encounter chances and tables in GM10's. The zone readout needs the levels
  now.
- **GM4-P21 New region ids from the approved names,** not `uncharted-…`, before any save holds one.
- **GM4-P22 A new renderer part beside `Terrain`,** which stays as it is for small stages. The map is drawn live; tiles
  drawn once and kept are the way out if E3's costs ask for it.
- **GM4-P23 The window keeps its old layout** and is shown to the user, who can ask for a larger map (at the first
  window's size the map gets 497 of 950 px).
- **GM4-P24 While a window covers the sheet only its clock is drawn.** The sheet draws itself on every save, which travel
  causes every 0.7 s.
- **GM4-P25 The climates' tolerance:** each share within ±3 points or ±30 % of it, whichever is larger, with Overcast and
  Clear counted together, because Overcast is the edge of every front. Season by season since GM4-55.
- **GM4-P26 Climates blend over borders** within about 30 km, tried in A3 with the shares measured again (kept: GM4-P29;
  the measurements with the final rules: "How it works", A3).
- **GM4-P27 No "Charting" note** unless loading the map takes over half a second.
- **GM4-P28 The old 20 regions are frozen as test data** (A1): once the new regions have roads, the live records no
  longer give the oracle's routes.
- **GM4-P29 The climates' shares hold inside a region,** more than 30 km from a border; the blend stays at 30 km, and the
  ring of lighter rain round Stormwake comes on top of its neighbours' shares. Whole regions, in percent of the time (A3,
  draft climates, 1,000 days, the same fronts without and with the blend; the climates' rows in brackets):

  | Region | Clear and Overcast | Light Rain | Heavy Rain | Torrential Rain |
  | --- | --- | --- | --- | --- |
  | Mirrormere Basin | 60.3 → 55.9 (70) | 9.1 → 14.7 (9) | 4.6 → 7.3 (4) | 0 → 1.0 (–) |
  | Steppe | 60.1 → 57.9 (65) | 6.6 → 10.8 (7) | 3.9 → 5.5 (4) | 1.1 → 1.5 (1) |
  | Verdant Reach | 63.5 → 58.1 (64) | 13.9 → 18.6 (15) | 5.8 → 8.2 (6) | 0.5 → 1.8 (1) |
  | Gloamfen Marsh | 42.0 → 41.7 (45) | 16.3 → 18.5 (15) | 8.7 → 9.8 (8) | 5.1 → 5.3 (4) |

  Not taken: finding the fronts with the blend on, over whole regions (as many shares fit, but the ring uses up
  Mirrormere's rain and its middle has Light Rain 0.2 % of the time); a ring of 15 km (more jumps at Stormwake's edge).

### Earlier decisions that bind GM4

In full in `Docs/Engine-Plan.md` and `Docs/Game-Plan.md`; what each means here:
- **Port task 8 (W1–W35, 2026-11-06 and 07).** W1: every 2D look of the continent is placeholder art. W3, W4: distances
  1.4×, encounters per trip as before. W5: a cold north, a hot south, the deserts behind a rain shadow. W7, W8: the
  caravan 2 silver a km and 21 km/h. W9, W10, W33–W35: the carriage, 50,000 silver, where it may drive, how it plans,
  where it stays. W11, W14, W31: the boat 12.6 hours, about 5 seconds, on the map. W12: unentered regions show the coast
  only. W13, W30: how far a click takes you, and the fastest way, off the roads only through entered regions. W14: 4
  seconds of crossfade, 4 to 8 for a caravan. W16: where the caravan is offered. W17–W26: the natural coast and draft 6,
  no rock or sea between neighbours. W23: levels in the header, no prompt at a border. W32: the mountain's fog and
  clouds. W15 falls away (old saves aren't imported), W28 and W29 end with the new regions (GM4-P3). Task 8's text allows
  new roads only where new towns need them (`Docs/Port-Tasks/8_Map_Rework.txt`, section 3).
- **Port task 15 (WX1–WX17, 2026-11-20).** WX2, WX9: a climate a region, fronts that drift and ease, from the save's
  seed. WX3: rain and fog are looks only. WX5, WX14: what slows travel. WX7: the 23 events. WX8: realistic easing. WX10:
  Control Weather on the map (GM7). WX11: Forecast predicts (GM8). WX12, WX13: the list's battle effects and places are
  examples. WX15: Stormwake's rain. WX17: battles in the open take the weather.
- **The plan's:** GP-3 (a milestone closes with its final art), GP-4 (every model from its Blender script), GP-8 (a lot
  of effort in the 3D models), GP-9, GP-10, GP-11 (every model after GM2 in the anime style). GM4-1's "Ember, hearth" is
  older than GP-11: GM4-33 asked which the land takes (bright and clear).
- **The engine's:** Decisions for M6: the map's camera orthographic and straight down, real-time shadows on the map,
  trees, rocks and ruins as placed Blender models, only scenery receives shadows, hatching in the shadow tone, one
  `surface` a view. M5: image cursors. M8: the music matches the old game's sample for sample; a minimized window pauses
  it.
- **GM1's and GM2's:** GM1-5 (fresh randomness on every load), GM1-6 (each milestone's sounds asked and approved by
  ear), GM1's Q13 (a refusal has its sound), Q15 ("No music until GM4"), GM1-P17 and GM2-P13 (the screens' Chromium
  fixtures, the oracle), GM2's Q45 (a loaded character corrected silently).
- **Port task 14:** DG5, DG72 (a dungeon's entrance is a site on the map, GM16); DG65 (the harpy dungeon, Levels 50–56,
  in the rocky highlands): A6 keeps its place free.
- **Old saves are never imported** (2026-10-16).

## Open questions

None is open: the questions below are answered (2026-12-22 and 23), and the step that carries one out records its answer
and takes it from here. No step carries on with an assumed answer; the recommended option comes first. Lists and tables
are shown as a page, not inside an answer (WX7).

| Id | Question and options | Waits for it |
| --- | --- | --- |
| GM4-36 | **Dusk and night on the land** (pictures). **The old tints and lit windows**, now in every entered region, shadows staying where they are / a real sun, shadows turning with the hour | D5 |
| GM4-37 | **What moves on the land** (pictures). **Small things when zoomed in**: windmill sails, smoke, the forge's flame, slow water / as today, only the waves on a boat trip / always, at every zoom, which has the whole map drawn again all the time | C3, D5 |
| GM4-38 | **How unexplored land ends** (pictures). **A soft fade**, as today / a dotted ink border / a burnt or torn edge | C5 |
| GM4-40 | **Where the parchment frame sits** (B7's pictures). **Round the view**, a strip of about 18 px with the double ink line and the corners / round the continent, the burned edge of one great sheet / both | C2 |
| GM4-41 | **What the hero's marker shows** (B7's pictures). **The race's emblem** / the hero's face, a small picture of the 3D figure / the old plain bust | C2 |
| GM4-42 | **Which cursor shows what can be clicked** (B7's pictures). **A third, pointing gauntlet** / the open gauntlet everywhere / the system's pointing hand | C2 |
| GM4-43 | **What happens when a region is first entered** (B7's pictures). **The land is inked in** over about a second and a half, spreading from the hero, at once for players who turned animations off / at once | D5 |
| GM4-44 | **How weather fronts look** (pictures). **Drawn clouds, banks and walls** in the ink style, thin round the marker, never over names, not over unentered regions / the same, also over unexplored land. It is also told here that rain may fall over town models, where the old rain fell over the names too | D7, E1 |

## What exists (checked against the code, 2026-12-22)

### The old world in numbers (measured)

| What | Count |
| --- | --- |
| Regions | 20: 17 with content, 3 empty (`uncharted-highlands`, `-steppe`, `-delta`, `world-region-data.js` 399–411) |
| Settlements, sites | 27: 11 castle cities, 16 towns; 3 sites (Church of Talos, Institute of Magic, Hearth Home) |
| Roads, rivers | 36 roads, 1,816 points, 2,663 km; 2 rivers (Alder Vale, Foothills), 127 points each |
| Exits, links | 30 exits that pair into 15 links (`continent-engine.js` 72–91) |
| Road graph | 1,844 nodes, 1,904 edges (`world-engine.js` 780–822) |
| Zones | 83 in the 17 regions, plus "Uncharted land"; with Road, Town, the sites and the sea 146 region and zone pairs, 91 names |
| Level bands | 128 encounter profiles, one a zone (`encounter-engine.js` 882 on) |
| Land | 1150 × 1069 cells of 16 C (1.2 km); 304,673 of them land, about 439,000 km²; 301,261 can be stood on; the mainland, Cinder Isle, 52 islets |
| The map's world | the land's rectangles and 900 C of margin: 16,278 × 17,010 C, about 1,221 × 1,276 km |

Settlements, sites, roads and exits by region: Alder Vale 4/0/5/2, Foothills 3/0/3/3, High Stoneveil 1/0/1/2, Summit
0/0/1/1, Verdant Reach 2/0/2/2, Sunward Coast 3/0/2/1, Cinder Isle 1/1/1/0, Stormwake 3/1/2/3, Gloamfen 2/0/2/2,
Verdigris 1/0/1/1, Mirrormere 1/1/5/2, Saffron 2/0/3/3, Deep Desert 1/0/1/1, Crimson Divide 1/0/1/2, Bloodstone
1/0/1/2, Battlefield 0/0/4/2, Duskpine 1/0/1/1.

**Exact copies.** Most paths are straight pieces, quadratic curves of 28 steps and cubic curves of 42. Mirrormere's ring
road is 49 points of an ellipse by `Math.cos` and `Math.sin` (`world-region-data.js` 216), its bridge a quadratic of 20
steps, the last piece of Cinder Isle's road one of 6. V8's `** 3` differs from `t * t * t` in the last bit for 22 of the
86 factors. `Math.hypot` differs from a plain square root in 37 % of random pairs; its algorithm (scaling by the larger,
Kahan's sum) written out agreed on 2,000,000 of them.

**Roads from Alderkeep, on foot** (only the Alder Vale entered; hours of the game's clock, real seconds at 1×):

| To | km | Hours | Seconds |
| --- | --- | --- | --- |
| Greenwatch | 120 | 17.1 | 29 |
| Crownspire | 174 | 24.8 | 41 |
| Stormhold | 232 | 33.2 | 55 |
| Lakespire | 435 | 62.1 | 103 |
| Mirewatch | 450 | 64.3 | 107 |
| Miragehold | 592 | 84.6 | 141 |
| Ravenwatch | 1,239 | 178.8 | 298 |

With the steppe and Stormwake both entered, Lakespire is 284 km straight across, 58.0 hours. The longest walk between two
places is Seabridge–Ravenwatch, 1,627 km, 234 hours, 390 seconds. The longest route has 926 points: 39 KB as JSON, 15 KB
as doubles. Of the 870 ordered pairs of the 30 places, 112 have no way on land, all to or from Cinder Isle. The
Institute's bridge is 446 local units long, 47 km on the continent (the old check divides local units without the 1.4
and calls it about 37).

**Caravans:** 55 pairs of castle cities, 112–1,550 km, 225–3,099 silver, 5.3–73.8 hours, the same both ways. A new hero's
5 gold (500 silver) pays the 9 shortest. Alderkeep–Lakespire 869 silver, Alderkeep–Ravenwatch 2,479,
Canopyhold–Ravenwatch 2,603, Westport–Ravenwatch 3,099.

**Planning in Node,** all 870 pairs: on foot 5 ms on average, 95 % under 26 ms, 55 ms at worst; with the carriage 17 ms
and 232 ms at worst. Holding the mouse button plans again every 150 ms, so the carriage's worst case is felt. A step
costs 0.01 ms, decoding and stamping the land 19 ms, the graph 2 ms. Nothing was measured in C#.

### The old rules, and where they live

`WorldRules` exports 64 names (`world-engine.js` 1124–1125), `ContinentRules` 36. The ones GM4 ports:

| Rule | Where in `world-engine.js` | Notes |
| --- | --- | --- |
| `realTimeMinutes` | 24 | × 36 travelling, × 0.5 idle, times the speed 0.5, 1, 1.5 or 2 |
| `day`, `time`, `lighting` | 251–252, 1071–1081 | day 6–18, dusk 18–20, night 20–5, dawn 5–6; the darkness reaches 0.66, dusk's warmth is a sine |
| `toContinent`, `regionAt` | 731–736 | the nearest region rectangle; a tie goes to the first in `ContinentRules.IDS` (`continent-engine.js` 21–42) |
| `isLand`, `passableAt` | 415–435, 738 | the land grid less a region's lake, plus its island and bridges |
| `terrainAt` | 396–402 | sea; road within 13 local units in the Alder Vale and 16 elsewhere; river within 27; land |
| `zoneAt` | 436–568 | a chain of tests by region id |
| `speedAt` | 569–585 | road 7 km/h, river 2, else 2–5 by the zone's name |
| `carriageGround` | 592–610 | yes or no with a reason; × 2 on roads, × 1.5 on open ground |
| `continentTravelMinutes` | 762–779 | sampled every 5 C; Infinity over blocked ground |
| `continentRoute` | 893–969 | a straight line, else Dijkstra over the graph, else A* (`landPath`, 843–891) |
| `caravanTrip`, `caravanTrips` | 983–1008 | 21 km/h, 2 silver a km |
| `step`, `placeAt`, `noteVisit` | 1010–1070 | walks 5 C at a time; notes entered regions and castle caravans |
| `normalize` | 64–250 | corrects a loaded world; most of it serves the guild and old saves |

Travel rules that live in `map.js`:
- At 0 HP there is no travel, boat or caravan.
- Closing the map or hiding the page pauses the journey and keeps the destination. A click within 0.5 of the present
  destination resumes it. A click near a settlement snaps to it only in a region already entered (922–928).
- A change of speed settles the idle time first; the speed buttons are locked in a battle or an encounter (484–500).
- The carriage switches itself off on rough ground with the reason (877–880); a journey is planned again when it is
  switched (W34).
- The Caravan button needs a second open castle city. A trip clears the destination and the route and sets the travel
  time since the last encounter roll to 0 (1097–1112).
- A loaded journey keeps its saved route while every leg can still be walked, else it is planned again (1436–1444).
- Nocturne Keep may be entered by Vampires only (`requiresClass`, `world-region-data.js` 312). For anyone else it isn't a
  settlement, no caravan goes there, and the neighbours show no button for the road into the Bloodstone Coast, whose only
  settlement it is (`map.js` 439–443). Walking in forces a fight (882).

**The clock.** `advanceWorldTime` (`app.js` 5541) refuses in a battle, resets the daily skills on a new day, gives for
each hour line crossed max(1, floor(5 % of the maximum)) HP and Mana (no HP to a hero who can't be healed) and tells the
shops. Idle time runs everywhere, not only on the map: every 250 ms, in whole minutes (`map.js` 1419–1435). It stops for
travel, a pending encounter, a battle and a hidden page. A new game starts on Day 1 at 08:00 in Alderkeep (local 420,
490) at 1×.

**Regions named in code** that become data (GM4-11): the Alder Vale whole (`world-engine.js` 3–8 and 279–309; it has no
level range and no description); every region's origin and the order that settles ties; every region's zones, speeds and
carriage ground; the mountain's three ids (`map.js` 251); Stormwake's storm (508–517); the lake's refusal (917); the
carriage's port (1120); the Citadel's fight (882); two descriptions (476–478); the surveyor's outlines (557–559); names
on the location line such as "River Aster", "Great Alderwood" and "Grassy plains" (578).

Checked while surveying: all 20 regions' zones written as ordered lists of three shapes (46 ellipses, 27 boxes, 2 "on the
river") and a last zone without a shape give the old zone, speed and carriage answer at all 301,234 land points of the
grid. The points lie off whole units: exactly on a straight line the old rules mix "<" and "≤", which the data form
doesn't copy.

### Faults of the old game

1. **The carriage's planner.** `continentRoute` drops roads by a bound that assumes 7 km/h (`world-engine.js` 908–909),
   but the carriage does 14 on a road. Of the 276 pairs it can drive, 131 get a slower way than exists, 27 % slower on
   average, at worst 1.85 times (Stormhold–Brackenrise 7.7 hours instead of 4.1). The right bound is (7 + the flat
   travel bonus) × 2. The old code's own option `maxSpeed` gives it, so the repaired rule can be held to the oracle.
2. **The idle clock runs on during a boat or caravan trip,** which adds 2 to 4 minutes, and the fare is taken at the
   start while hours and place change at the end (`map.js` 1096–1113, 1213–1216).
3. "Fit region" shows the whole continent (1265).
4. The scale bar ends at 50 km (133), 19 px wide at the whole continent. 200 km would be 78 px there.
5. The arrow keys pan only while the viewport has the focus (1298–1303); opening the map puts it on the × button.
6. Space right after opening, with no destination, presses the focused × and closes the map.
7. Quitting during a caravan trip saves the fare gone and the hero still in the old city.
8. Holding the mouse during a trip starts the hero walking; the rest and shop buttons stay usable too.

9. **The route planner misses faster ways** (found by A1 and A6; GM4-53 repairs it), for three reasons:
   - From the roads to the end it tries a way across country only when there is no other (951–953). So Dunecross–Nocturne
     Keep on foot takes 4,234 minutes where the way back takes 3,116; from Miragehold (4,353 against 3,538) and Amberpost
     (2,767 against 2,240) it is about 23 % too long.
   - Its search across country (`landPath`, 843) looks for the shortest way, not the fastest (875), and checks the cells
     of its grid but not the steps between them. A way with one step the carriage can't drive is dropped whole, and no
     other is looked for. With the new regions this shows on Canopyhold–Lastlight: the search finds 446 km through the
     Low City with a 2.4 km step over Mirrormere's closed Desert Fringe, and the planner falls back to the roads, 62.2
     hours, though the old way of 49.7 hours is still open.
   - It searches only between points up to 4,800 C (360 km) apart (`LAND_SEARCH`, 842 and 902). Southwatch and Lastlight
     are 387 km apart: once the pits block the straight line the carriage takes the roads, 67.5 hours instead of 49.8.

Found by A4 while the old map was captured. The user's decision for 10 to 14 (GM4-61, 2026-12-22, over the question tool):
**repair all five**; the new map does.

10. **No road is shown during a trip.** The caravan's dashed road goes when the trip starts, and the boat never has one.
11. **Lit windows show only for a region painted before the map opened:** none on the first opening at night, 61 on the
    second, and by the code none in a region the hero walks into at night.
12. **The view of a boat's trip frames its two ports, not its bent way:** at 40 % of the trip out the sail touches the
    view's top edge.
13. **The × of the caravan's list is almost invisible:** dark brown (85, 65, 45) on near black.
14. **At the whole continent castle names are 6 px high and partly covered:** the regions' names lie over some of them
    (Stormhold's under "Stormwake Hills"), and the parchment ends in a straight vertical edge.
15. **The map can chart for ever.** It keeps three regions' worlds (`KEEP_WORLDS`, `map.js` 313 and 331). Zoomed in with a
    fourth entered region near the view it charts the fourth, lets the first go, charts that again and so on: "Charting…"
    stays and the processor is busy as long as the map is open. The new map draws baked tiles, so it can't happen there.

Found by B8:

16. **The "Carriage" button looks the same on and off.** The old sheet has a look for it (`styles.css` 684), but a later
    rule for all such buttons (3615) counts for as much and draws over it. Repaired (GM4-101).
17. **The line under the caravan's list shrinks when the list is long** (676: `min-height: 1.2em` in a column), so its
    text slides towards the panel's edge and, in a low window, out of it. Repaired: it keeps its height.

2, 7 and 8 are repaired by C1's rules; 3 to 6, 13, 16 and 17 by B8's window. 6 to 8 were read in the code, not run. The
carriage also can't reach Cairnrest, Cinder Isle, the Church of Talos and, until the hero is a Vampire, Nocturne Keep;
these are rules (W10, W33), not faults.

### The old map's picture

- **Ground.** Each region has a field function in code (`map-regions.js` 136–1045) sampled into 14 channels, one cell
  every 2 local units = 2.8 C (`map-terrain.js` 11, 104): colour, height in metres, water, forest, pine, rock, wet, sand,
  snow, farm, glow, mask. The 17 regions' grids hold 18.1 million cells and overlap at the borders. The colour is a free
  RGB value in every cell. The three Stoneveil regions set theirs in a second pass over the finished heights
  (`colorize`, `map-terrain.js` 156), so the finished grids of `createWorld` are the source, not the functions alone.
- **Finer than the grid, painted per pixel:** the dense forests' crowns (296), the farmland's patchwork (474), grain,
  hatching on shaded slopes, contour lines in five regions, and in ten regions patterns of their own: Cinder Isle's lava
  crust, cracks and black sand; Saffron's salt plates, hardpan and glass; the Deep Desert's obsidian, gravel and paving;
  the Crimson Divide's bloodglass; the Battlefield's craters and trenches; Duskpine's rime; sand ripples. Much of what
  tells these regions apart is here.
- **Water** has its own colours in nine regions, the Bloodstone Coast's wine-red sea the strongest (`map-regions.js`
  886). A cell with land ≤ 0 is sea, the two inland waters (W24) among them. The coast is the land grid's zero line in
  straight pieces (`map-continent.js` 62); at the closest zoom a cell is 57–91 px wide.
- **Six regions have standing banks** of cloud, mist or smoke: High Stoneveil, the Summit, Cinder Isle, Gloamfen, the
  Battlefield, Duskpine. Cinder Isle's lava glows (3,868 cells).
- **Borders** wander up to 480 C from the rectangles and blend over 70 C each way; a region keeps its own look beyond
  340 C inside its rectangle and within 70 C of its roads and places (`continent-engine.js` 186, 229–251). **Heights
  never met:** at the same border point two neighbours differ by 20–250 m in the lowlands (median) and by 479–756 m
  around the Stoneveil, 1,579 m at most. The three Stoneveil regions were drawn as one mountain in frames 1,000 local
  units apart (`map-regions.js` 27–34); on the continent they stand 1,700 C apart, not 1,400, so the frames miss by 300
  C.
- **Features:** 430,588 of 41 kinds. Trees 171,850 (pine 84,966, broad 40,094, jungle 18,177, dead 9,226, ember 6,350,
  palm 5,082, frost 3,804, dusk 3,226, scrub 925); ground cover 205,358 (tuft 136,199, flowers 35,652, reeds 17,188,
  snowdrift 16,319); rock and ice 26,351 (rock 19,431, shard 5,192, crystal 1,116, crevasse 244, cliff 240, spire 128);
  battlefield and bones 24,734 (weapon 11,906, bones 7,784, grave 4,749, crater 110, mound 101, banner 45, ribcage 39);
  built 838 (hedge 204, house 198, stones 81, statue 68, ruin 62, boat 48, obelisk 48, column 29, cart 24, tent 16,
  wreck 14, camp 12, tower 11, pier 11, windmill 7, bridge 3, lighthouse 1, pyramid 1); ground or air, no models, 1,457
  (pool 1,338, dune 40, smoke 29, farmfield 25, wisp 25). They carry 107 pairs of kind and colour. The Foothills have the
  most, 70,968, the Crimson Divide the fewest, 2,898.
- **The most in one view** after the old thinning by zoom (`KEEP`, `map-terrain.js` 213: 16, 38, 75 and 100 %), measured
  over the whole continent for map views of 1390 × 497 and 1400 × 800 px: 15,316 and 10,261 at the opening zoom, 18,182
  and 28,051 where the third level begins, 2,654 and 1,837 at the closest. Where the second level begins the number more
  than doubles at one step (10,322 to 24,522).
- **Rivers and roads** are strokes: rivers about 10 C wide, roads 3.6 C, 40,200 C of roads and links in all; eight
  regions have road colours of their own.
- **Settlements** are drawn twice: in plan on the ground and as an upright picture of constant size (a castle about 86 px
  wide, 26 with the whole continent in view) that fades out from 2.1 px a C on. Trees, rocks and towers stand upright on
  ground seen from above.
- **Parchment** already covers unentered regions: a soft cover (214, 202, 176) blurred over about 250 C, the coastline
  drawn through it (`map-continent.js` 142–167, `map.js` 234–241).
- **The mountain's fog and clouds** (`map.js` 246–302): height rises over the three Stoneveil regions with noise from the
  painter; a clear circle of about 520 to 1,220 C stays round the hero.
- **Dusk and night** are two washes over the whole view, `#da7839` up to 24 % and `#08152f` up to 66 %, with halos and
  lit windows only in the region the hero stands in (400–405).

### The old window, its camera and input

- **Parts** (`old-game/index.html` 728–796): the header (region and levels, title with one emphasised part, day, time,
  light, four speeds, ×); the toolbar (location line, current zone with its level pill, the carriage switch, −, Fit,
  Follow, +); the viewport with the compass, the scale bar, the charting note and the caravan panel; the footer
  (instructions, actions, numbered destinations, status). The dialog is at most 1400 × 1050 px (`old-game/styles.css`
  638). In the first window, 1440 × 950, the map itself gets about 1390 × 497 px.
- **Zoom** (`map.js` 91–95) in px a C at 1390 × 497: the whole continent 0.029, a region's fit 0.355, the first opening
  1.065 (98 × 35 km in view), the most 3.55 (29 × 10.5 km), 10 × a region's fit. From least to most 121.5 times. At the
  whole continent the land is about 423 px wide of 1390. The first opening is 3 × a region's fit; later ones keep the
  zoom and follow the hero again (964–967).
- **What shows by zoom** (117–119): from 2.1 px a C the settlement pictures fade; below 0.9 of a region's fit the region
  names come in and towns, kinds and the land's lettering go. Marks keep their size and shrink to 30 % when zoomed out
  (108–110). Follow eases 18 % of the way each frame, so it depends on the frame rate (362–368).
- **Lettering:** 86 area names in 17 regions, 27 settlements with name and kind, 3 sites, 17 region names. Bone letters
  with a dark ink stroke behind them.
- **Order over the land:** dusk, night, lanterns, region names, the land's lettering, settlements and sites, the route
  (dashed 10 8, `#f0dfb4`, 3.5 px), the surveyor's outlines, the guild's areas and markers, the destination flag, the
  boat, the caravan's route (dashed 12 8, `#ffd98a`, 4 px), the wagon, the hero's marker; over all of it rain and
  lightning, then compass and scale bar.
- **Mouse:** a click travels; held 180 ms it steers, planning again every 150 ms when the pointer's place on the land has
  moved 6 C, so a still pointer keeps the hero walking while the camera follows (954–960); right or middle drag pans; the
  wheel zooms round the pointer by exp(−delta × 0.0016), sideways or with Shift it pans (1267–1296); a click on the hero
  pauses or resumes; a click during a trip skips it after 120 ms.
- **Keys:** the table (`map.js` 13–23) holds 31. 13 have a button in GM4: Shift+1 to 4 (speeds, by the key's place, so on
  any layout), Space (pause), X (clear), K (caravan), N (carriage), V (boat), + or =, −, 0 (Fit), Y (follow). C, R, B, G,
  U and O come with GM6, W and I with GM7, Q with GM8 and GM10, D and E with GM10, A, F and J with GM11, T, H, L and P
  with GM13. Beside the table: M opens and closes the map, 1 to 9 the numbered destinations (at most 7 in one region),
  Escape skips a trip, then closes the caravan list, then the map; the arrows pan 90 px; Enter or Space presses a
  focused town. All are ignored with Ctrl, Alt or Meta, on repeats, in fields and with another window open.
- **Trips:** the boat 5 seconds along a line that stays on water (1041–1051), the caravan 4 to 8 seconds by distance from
  110 to 1,550 km (1172, 1218–1220). Pointing at a row of the caravan's list frames and draws its road.
- **The frame.** Today's map has none: a thin compass and a plain scale bar only. `MapInk.frame` and `MapInk.compass`
  (`map-ink.js` 284–318) still hold a double ink line with an ornament in each corner and an engraved rose, called only
  by `finish` (328), which nothing calls. Until task 8 each region's sheet had a burned paper edge.

### The old music and weather

- `desiredTheme` (`music.js` 333–344): in a battle `combat@<region>`, a boss's or `combat`; else the region's theme, else
  `alder-vale`. `sync` (1104–1137, every 500 ms and at a border): from one region theme to another both cross over 4
  seconds (`CROSSFADE`, 989), the old one playing on in its own score, the new one's first step 60 ms later; everything
  else is the short switch, 0.55 s out and 0.8 s in. A theme always starts from its beginning, also when the hero turns
  back. A battle during a crossfade gives only the newer theme the short switch.
- 17 region themes, `combat` with 17 arrangements, 20 boss themes. A region theme is a full score of 32 bars; a battle
  arrangement about ten lines over the common battle theme. The 17 region themes use neither the ionian, locrian nor
  hungarian mode, nor the tonics 49, 51, 54, 56, 58 and 63. Region themes already carry textures of wind (10), surf (3),
  leaves (2), rain (1) and embers (1).
- **Weather** in the old game is one region's fixed rain (`world-region-data.js` 141): 230 streaks, a white flash on a 9
  second loop, "Rain" or "Thunderstorm" in place of the light's word. All of task 15's world part is new.
- The encounter timer rolls once every 126 minutes of travel, never on roads or in towns.

### The port and the engine

- **The save:** `save.game` version 2 (`Game/Statventure.Game.Data/Saves/SaveGame.cs`): name, hero, look. `V1` is frozen;
  each version's `Upgrade()` must return the next version's type (`RecordFamily.UpgradeOf`). `Corrected()` corrects on
  opening and takes no data today. `GameSession.Change` writes the slot on every call; every write moves the last save to
  `.bak`.
- **The hero:** `ActorRules` has what the hourly recovery needs. `ShopRules` has the purse's worth and price texts but no
  `spend` (`shop-engine.js` 21–25).
- **Waiting for GM4, inert:** the sheet's clock, a fixed "Day 1 · 08:00", its `day-status` and its disabled Map button
  (`Screens/Sheet/SheetMarkup.cs`); the settings' "Current theme: none playing" (`SettingsScreen.cs`).
- **Screens:** `IGameScreen.Attach`, `GameWindows.Open(layer, focus, escape)` and the engine's Tab order fit the old
  window. Bound commands run even while the player types, so the map's letter keys need the old listener's own
  conditions.
- **3D views:** a `surface` shows a `View3D`, which draws only when something changed; HTML placed over it is drawn over
  it. `Terrain` cuts a grid into chunks of 32 cells and keeps every chunk at four strides in buffers of its own, about 56
  bytes a cell at stride 1; at most 16 covers; water is one flat quad. `Renderer3D` draws one indexed draw an item, with
  1,022 model ids a view, no culling and 16 sun maps of 1,024² (`MaxModels`, `ShadowSize`). `GpuImage` has one layer; the
  bindless table holds 16,384 textures and is open to every shader stage.
- **Costs measured on an RX 9070 XT:** a stage at 2376 × 1568 7.8 ms (`Docs/Renderer-3D.md`); 0.06–0.10 µs a primitive,
  0.89 ns a triangle, about 0.9 µs of CPU a draw (`Docs/Game/Hero.md`). The target class (GTX 1050) was never measured.
- **Blender's terrain references** blend only three covers (`Tools/BlenderReference/make_terrain.py`,
  `render_scenes.py`).
- **Music:** `Soundtrack.Play` has only the short switch. `make-music-data.sh` reads the themes from the old scripts, so
  the port's own themes need a source folder. `Docs/Audio.md`: a theme the order doesn't name is taken all the same; one
  theme takes 0.23 ms of each 2.67 ms on average, 2.08 ms at the 99.9th percentile.
- **Sounds:** `SoundEffects` plays one-shot patches, 4 voices a patch and 32 in all, no loop and no stop (held, faded and
  stopped since A8).
- **Packs on `main`:** 28, 607 MB, two over 50 MB (`models-weapons` 70.0, `models-casters` 51.6).

### What the engine lacks for the map

| Id | Gap | Step | Its test |
| --- | --- | --- | --- |
| G1 | Instanced draws in every pass | B6 | the same scene as separate models and as instances, pixel for pixel; past 1,022 instances |
| G2 | Culling of items and shadow casters | B6 | the picture equal with and without it; counted draws; a caster outside the view whose shadow is in it |
| G3 | The continent's ground: patches, levels, tiles, a table of tones | B6 | a small terrain equal to `Terrain`'s picture; no cracks at any level; a Blender scene of five or more covers |
| G4 | Water in the ground in its region's tones, and the shore line | C3 | a Blender scene; the shore against the distance field; the rules' coast within its bound |
| G5 | Ribbons for rivers and roads | C3 | a Blender scene over a slope; ends, joins, a river crossing |
| G6 | A relief term and a style record for the map | C4 | a Blender scene; chosen on A7's samples |
| G7 | Upright models under a camera from above (only with GM4-32's first option) | C4 | a Blender scene with a sheared camera; a click unmoved |
| G8 | The parchment mask | C5 | no ink, feature or road under it; the edge at two zooms |
| G9 | One layer over the ground for fog, clouds, painted banks and fronts | C5 | the clear circle and the drift measured on pixels |
| G10 | The wash for night, dusk and weather; lit windows and halos | D5 | pixels at chosen hours against the old lighting's numbers |
| G11 | Loading in the background, the last picture kept until ready | D5 | the frame time while loading; a map closed meanwhile |
| G12 | Patterned covers and glowing ground | C4 | a Blender scene a pattern, or the pattern's numbers against the old functions |
| G13 | Bounds for the shadow fit of instances and displaced ground | B6 | a tall instance and a peak at the view's rim keep their whole shadow |
| G14 | The layer drawn over a kept picture of the land | C5 | the land not drawn again while only the layer moves; the same pixels as drawn whole |

Beside these: a held voice with fade and stop (A8, done); falling particles over the whole view (D8); a ground tint by place
for snow, frost and ash (D8, with C4's shader). And in the UI: inline SVG draws no text (`UiPainter.Svg.cs`); a path
larger than an atlas page, 2,046 device px, isn't drawn at all (`CanvasPaths.cs`), so the route can't be one SVG path;
HTML text has no `paint-order` (`Properties.cs`), so the letters' ink edge comes from `text-shadow`. Image cursors need
nothing: up to 128 px a side, but one over 32 px falls back near the window's edge (`UI/Dom/UiInput.cs`).

### Where the plan was wrong or has moved

Corrected in `Docs/Game-Plan.md` with this doc:
- The zoom isn't "1–10× of the fit" (also in `Docs/Renderer-3D.md` and Decisions for M6, both from before task 8): it
  runs from the whole continent to 10 × a *region's* fit, 121.5 times.
- "Its parchment frame" (GM4-1): today's map has none. The drawing survives in `map-ink.js`; where it sits is GM4-40.
- "The 41 feature kinds as placed models": five are ground or air, and there are 430,000, so it is a scatter drawn with
  instances.
- "Terrain for 20 regions, a height and a cover image each" can't be drawn as such: territories wander and blend past the
  rectangles and neighbours' heights don't meet. The images are sources; what is drawn is baked from all of them.
- "Fog" over unentered regions is blank parchment (GM4-6). "The empty regions keep the last theme" (W28) ends.
- The shops' stock is GM6's and the daily skills GM8's; GM4 raises the clock's events.
- "Exits and waymarkers", the carriage and the Vampire Citadel aren't GM4's models (GM4-P5).
- The zones' levels sit in the encounter tables the plan gives to GM10; the zone readout needs them now (GM4-P20).
- The old checks aren't only `map-rework-browser.js`: see "The old checks".
- The `game-map` comparison masks every inline SVG, so it checks the frame round the map only; captures of the caravan
  panel, a trip, night and a narrow window are missing (A4).
- `map-speed`'s cause is found: a frame counts at most 0.2 seconds, the check's own time all of it ("How it works", C1).
- The save's world part also holds the destination and route, the opened caravans and the trips' counts; the fronts'
  state is the seed and the clock (GM4-P10).
- W7's sample fares moved a few silver with draft 6 (above). The rule is the same.
- `Docs/Port-Tasks/8_Map_Rework/README.md` says draft 6 is made by `python3 draft6.py`. It needs numpy, and its noise and
  its coast depend on the whole grid's size, so a wider grid would move every approved coast. It stays as history.
- Stormwake's rain at night (WX15) changes the old game more than the plan says: thunder came every night there.

## The boundary

| Part | GM4 | Later |
| --- | --- | --- |
| Regions, places, roads, links, zones, land | all of it | GM6, GM7, GM9, GM10 and GM11 fill the new regions (GP-9) |
| Zone levels and "Safe" | in the zone's record, for the readout | encounter chances, tables, the prompt: GM10 |
| Routes, stepping, boat, caravan | all | the one-region planner for quest times: GM11 |
| Carriage | rules, switch, saved state | bought in GM6, its model GM6 |
| Class bonuses to travel | an input of the rules, 0 until then | the travel classes, the surveyor's outlines: GM8 |
| Nocturne Keep | closed to every hero | opens with the Vampire class: GM8; its forced fight: GM10 |
| Hourly HP and Mana | the hero's | companions': GM11 |
| New day, the shops' 12-hour windows (GM6-3) | the events and the day count | daily skills GM8; boards and offers GM11; stock GM6 |
| Rest, camp, forage | nothing (GM4-P2); the hours heal nobody whom nothing heals, companions too (GM6-99) | GM6, GM6, GM10 |
| The shops' painted rooms | a field in the region's record, the rooms' family (GM6-151; which region has which: GM6-157, `Towns.md`); the world's check names a family without pictures | GM6 |
| Paying | `spend`, for the caravan's fare | the shops: GM6 |
| Defeat carrying the party to a settlement | the nearest settlement, the retreat region in the data | the defeat: GM5 |
| Battle stopping the clock and travel | the refusal as an input, never true yet | GM5 |
| Encounter timer, pending encounter | not in the save yet | GM10 |
| Guild services, the Church's price, forage tables | not in the records; keyed later by region, place and zone id | GM11, GM13, GM10 |
| Weather | events (name, easing, slowdown, look, sound), climates, fronts, Stormwake's rule, the header, the seed | in battle GM5; Control Weather GM7; the three classes GM8; stages GM10; bosses GM13, GM14, GM16; balance GM17 |
| Battle music | which arrangement belongs to a region, in its record; three new arrangements written | chosen in battle GM5; wired GM10 |
| Map models | at the map's two or three detail levels | a close-up level for the battle stages from the same builders: GM10 |
| Dungeon entrances, quest markers | features and sites can be added by data | GM16, GM11 |

Not ported: `routeBetween`, `roadGraph` and `routeTravelMinutes` before GM11 (their only caller is
`guild-quest-engine.js` 117); `exitAt` (no caller); the region transition prompt (legacy, W23); every branch of
`normalize` that serves old saves; the "Uncharted" lettering and the last theme in empty regions.

## How the parts fit together

`world.pak`'s records are the only place a region exists. The **rules** (`Statventure.Game.Data`, pure) read them and
answer every question about a place: region, zone, speed, route, weather. The **clock** (`WorldClock`, in the game) is
the only thing that advances time; it steps the hero, gives the hourly recovery, raises events and writes the **save**.
The **window** shows what the rules and the clock say and turns clicks into destinations; it holds an `IMapView`, a flat
stand-in first and the **3D map** from D5 on. The 3D map draws baked **tiles**, made from the same records by the
**bake**. The **weather** is a function of the seed, the place and the minute, asked by the travel step, the header, the
map's fog layer and the sounds alike. The **music** is asked for a theme when the region changes. The **new regions** are
records and images like the others, so they add no code.

### The records (A5; `Game/Statventure.Game.Data/World/`, `Assets/Packs/world.pak`)

This is the design A5 starts from; where A5's own forms differ, its entry under "How it works" wins.

- **`world.region`** at `world/regions/<id>`. For the rules: name, title with its emphasised part, description, levels
  (none allowed), order, origin, size (local, 1600 × 1000 by default), start, retreat region, base speed, near-town
  distance, road half-width (13 or 16), whether the roads are open to the carriage and whether it is barred altogether,
  the height at the south and the north edge, water (lake, island, bridges). Lists of **places** (id, name, castle city
  or town, position, class needed, boat with its region, place and minutes), **sites** (id, name, kind, position,
  radius), **roads** and **rivers** (pieces: a line, a quadratic or a cubic curve with its own number of steps, or a
  list of points; a river has a name; several rivers a region, which the delta needs), and **zones** in order (id, name,
  shapes, speed, open to the carriage, levels, near-town variant). A shape is an ellipse, a box with its edges included,
  or "on the river"; the last zone has none; a shape may carry a place name of its own, as Foxglove Copse does.
  For the other parts: climate; theme and battle theme; the lettering (text, place, turn, river or land); each zone's
  kind of land, which GM8's Leywalker reads (its list: `Docs/Port-Tasks/10_Class_Rework/Class-Rework-Features.md`, "Ley
  Lines"; deserts aren't in it, which is GM8's to ask); colour tones, water tones, road style; pattern kinds; painted
  banks; glowing ground; scatter rules.
- **`world.link`** at `world/links/<name>`: an order and two ends, each a region, a point, a name and an id. The crossing
  between them is worked out as the old `build` does. The order numbers the road graph's nodes, so it decides ties: Alder
  Vale–Foothills, Alder Vale–Verdant, Foothills–High Stoneveil, Foothills–Sunward, High Stoneveil–Summit,
  Verdant–Stormwake, Stormwake–Mirrormere, Stormwake–Gloamfen, Gloamfen–Verdigris, Mirrormere–Saffron, Saffron–Crimson,
  Saffron–Deep Desert, Crimson–Bloodstone, Bloodstone–Battlefield, Battlefield–Duskpine. The regions' order is
  `WorldRules.regions`' (`world-engine.js` 326–346); used for a point between two regions too, it gives the same region
  at all 4,912,963 points of an 8-unit grid (measured), so one order is enough.
- **`world.land`** at `world/land`: origin, step, columns, rows, unit, one byte a cell, imported from a small description
  and an 8-bit grey picture, as the terrain's is.
- **`world.continent`** at `world/continent`: scale, units a kilometre, reach, stamping radii (`continent-engine.js` 100:
  road 55, castle 150, town 110, site 60, exit 80, start 80), road gap (200 local units), road and river speeds, the
  caravan's speed and fare, the carriage's factors, the starting place and hour.
- **`world.climate`** and **`world.weather`** (GM4-12): "The weather" below.
- **Checks across the data,** each naming file and field in words a modder understands: every place, road, link end and
  start on land after stamping; a link's regions exist; a zone list ends with a zone without a shape; ids unique, one
  start; land within reach of a region (positions are held to 600 local units past a rectangle, so 840 C); every
  settlement reachable from the start by land or boat; at most nine numbered destinations a region, since the keys are 1
  to 9; a climate that has a step also has the one below it.
- **The editor** gets the kinds with help texts, limits, references and picture fields. Mods replace whole entries, so
  what a mod may want to add alone (a link, a kind of weather) is an entry of its own.

### The land and the bake (B4, B5, D9)

- Draft 6's field is exported once from `continent-shape.js` to the grey picture and is the source from then on. The
  export of the 17 regions' ground comes from `createWorld`'s finished grids (after `colorize`): heights (16-bit,
  metres), covers, tones, patterns, water and road colours, banks, glow and lettering.
- **Growing.** A script adds land for a region outside today's coast: it widens the grid as needed, keeps every existing
  land cell byte for byte (water cells near the new region may rise, or no coast could join another), and joins the new ground with noise read by world position, never by the grid's size. The seed and
  the regions already added are kept beside the picture, so the same input gives the same bytes.
- **At load** the rules stamp ground under roads, crossings, places, sites, exits and starts, and work out borders,
  bounds and frame from the records (about 20 ms in Node), so a moved town always stands on land.
- **The bake** reads every region's record and source, joins the land, computes the distance to the water's edge and who
  owns each point (`cover`'s rule with its numbers as data; the parchment uses the same owners, where the old game used a
  second rule that differs on 1.2 % of the land), mixes the regions' grounds over ±70 C (GM4-75) and their heights over a
  wider band of about ±300 C, puts the Stoneveil back into one frame (GM4-76; no coast, road or town moves), carves river
  beds, and writes the tiles. (The placements are D4's; an index isn't needed, the tiles' names say where they lie.)
- **Tiles:** a sample every 2.8 C, the old grid's own step; 256 × 256 samples, 717 C a side, counted from a fixed origin
  so the continent grows by whole tiles in any direction. 246 of today's tiles hold land or sea within 198 C of it. A
  sample is a height (2 bytes), a ground (1) and the distance to the water's edge (1); beside a painted border a second
  ground and its share (2), where three regions meet a third (2). A tile takes its far edge from its neighbours at every
  level, or cracks open.
- **Size:** 5.8 MB for all tiles, 0.36 bytes a sample (B5; the estimate was 0.6). Whole metres would be too coarse, they turn
  a lowland's normals by up to 2.6° when exaggerated 14 times, so a height is a step of 1/7 m. Placements at most 3.4 MB
  in all (*estimate*). About 82 MB on the GPU with the smaller levels, 19 more for the second grounds and 2 for the third, so everything loads
  once and nothing is streamed.
- **Tones** belong to a region, each tile listing the grounds it has by region, cover and tone: 32 tones a region leave the old colours off by 0.9–2.6 of 255
  on average (four regions measured).
- Every bake adds its tiles again to a public repo's history, so bakes come in batches.

### The rules (B1, B2, C1)

`Continent` (built once from the records): the region at a point, land, terrain, zone, speed, carriage ground, the
nearest settlement. `WorldRoutes`: the graph, the planner, the land path, the caravans. `WorldTravel`: stepping.
`WorldTime`: day, time, light, the hours and days crossed. All pure, on doubles, in the old order of operations, with
one `Hypot` written out as V8's and `JsMath.Pow` (GM4-P19), so a way's minutes can match to the last bit.

- Ties: the planner looks at the more northern, then the more western of two points as good first and keeps the first of
  two ways as fast, so its answer is the same for any order of the records. Only the old search across country, which the
  caravans' trips to and from Nocturne Keep go by, keeps the old game's queue, whose order decides there (B2).
- The travel bonus is a small value (flat km/h, river, carriage); the weather comes as a function (GM4-P11).
- **The planner finds the fastest way (GM4-53),** on foot and by carriage. One search goes over the whole land and the
  roads together, by the ground's minutes instead of the distance, refuses every step that can't be walked or driven,
  has no limit of distance and may leave and join the roads anywhere ("Faults of the old game", 1 and 9). The old
  planner's own ways are weighed against what it finds, so no journey takes longer than in the old game. The caravans
  keep to the roads, so theirs stay equal to the old ones.
- The land's net the search goes over is made once, off the game's thread, when the world's data is loaded (B2: about
  half a second); a road's minutes for a new bonus are worked out as they are asked for.

### The save (B3)

`world.state` version 1 holds: the minute; the time speed; region id and local position; destination and route in
continent points; regions entered; castle cities whose caravan is open; the carriage (owned, on, where it is parked);
kilometres walked; trips by caravan and trips by boat (new, for GM8); the weather's 64-bit seed. The position is kept in
its region's own units, so a region that moves takes the hero along; since B3 the same place is kept in the continent's
units beside it, for a region that is gone.

- Later milestones add nullable fields: the kilometres at the last rest GM6, a Control Weather's overrides GM7,
  encounters GM10, the guild GM11, the sites' bosses GM13.
- The seed is drawn from the system's source when the world is made, and logged; a null world is made and written as soon
  as its character opens, not at the first step. A test can set the seed and the minute.
- `SaveGame.V2` is frozen; `V1.Upgrade()` returns a `V2` and `V2.Upgrade()` leaves the world null, so a character made in
  GM1–GM3 opens on Day 1 at 08:00 in Alderkeep, otherwise as it was.
- On opening it is corrected silently, as `normalize` does (GM2's Q45): unknown regions and caravans dropped, the minute
  held to 0–10⁹, a wrong speed set to 1×, the carriage off unless owned and not parked, a hero in the sea moved to the
  nearest ground (rings of 10 C out to 1,200, `world-engine.js` 745–754), else to the region's start. The same rule
  covers an expansion that changes the coast. `Corrected()` therefore takes the continent.

### The clock (C1, D1)

One `WorldClock` holds what is under way (a journey, a trip) beside the open character, not in the window, because time
also passes on the sheet (GM4-5). Its rules are C1's ("How it works", C1), the running clock in the game is D1's: it
takes real time from the event loop, every frame while travelling, at most 0.2 s a frame, else every frame or every 250
ms, in whole minutes. It raises DayChanged, HourPassed, StockWindow (every 12 hours, at 00:00 and 12:00: GM6-3; the old
game's were 6) and RegionEntered; later milestones listen. It writes through `GameSession.Change` at the old pace: every
700 ms while travelling, each idle minute, at once on arrival, a trip and leaving, and before it raises anything. It
stops for a battle and a hidden window. Tests drive it by hand, never by real time, which is what made the old
`map-speed` check flaky.

### The weather (A3, B10, D6)

A pure library beside the world's rules (`World/Weather/`): `WeatherAt(seed, place, minute, overrides)` gives the event,
its intensity and its source; `FrontsAt(seed, minute)` gives the map its shapes; `Slowdown(event, onRoad)`; `Year` the
date. What it needs from the world is only "which region", "how far to another", "how high" and "how deep in a zone".
`WeatherRecords` fills it from the records and `WeatherWorld` answers those four from the regions' records.

**The year** (GM4-55, GM4-57). The seasons are records in their order, 30 days each, and the year begins with the first.
The date is worked out from the hero's minute alone, so nothing of it is saved: minute 0 is spring's first day. The
numbers of two seasons mix over a third of the shorter one, half of it on each side of the turn, so for 30 days over 10.

**A front.** For each region, each 6-hour stretch of the clock and each kind of front a hash of the seed says how many
form, and for each its birth minute, place, size, heading and how long it is to last. How many there are on average is
the climate's number for the season, mixed at the stretch's start. Its middle is the birth place + wind × age. Its
strength rises over the first fifth of its life, holds, then falls to nothing. Strength × (1 − (distance / radius)²)
picks the step of the front's chain, so a storm is ringed by lighter rain and eases both as it passes and as it ages
(WX8, WX9).

**How weather eases.** The kinds' "eases to" makes a tree with the clear sky at its root, and the weather at a place is a
spot on it: step n of a chain has its middle at the depth n and holds the depths from n − ½ to n + ½. Two chains part in
the middle of the last step they share, so between snow and rain the clouds always show. Every rule moves the spot
without a jump, so no step can be left out, in time or over a border.

**How long one lasts** (GM4-22, GM4-56) is a range by kind (`lasts`: least, usual, most hours), drawn a front with most
of them near the usual and few at either end. It is the time the front's heaviest step stays over a place its middle
passes; from that and its size its speed follows, held to the fastest the kind may go. A spell draws its hours the same
way. Ashfall, Heavy Ash and the Mana Storm keep a speed and a life of their own.

| Kind | Radius, km | Fastest, km/h | Least / usual / most, hours |
| --- | --- | --- | --- |
| Overcast | 50–140 | 45 | 3 / 14 / 48 |
| Light Rain | 35–110 | 55 | 1 / 4 / 10 |
| Heavy Rain | 30–90 | 55 | 0.5 / 1.5 / 5 |
| Torrential Rain | 25–80 | 55 | 0.25 / 0.75 / 2 |
| Thunderstorm | 35–90 | 60 | 0.5 / 1.5 / 3 |
| Fog, drifting | 12–40 | 12 | 2 / 5 / 10 |
| Gale | 50–130 | 70 | 2 / 7 / 24 |
| Snowfall | 40–120 | 45 | 1.5 / 6 / 20 |
| Blizzard | 45–110 | 50 | 3 / 7 / 24 |
| Sandstorm | 40–130 | 60 | 1 / 5 / 20 |
| Hail | 15–35 | 60 | 0.15 / 0.4 / 1 |
| Mana Storm | 40–80 | 10–25 | lives 6–12 |
| Ashfall | 75–135 | 8–17 | lives 24–51 |
| Heavy Ash | 400 | 0–1 | lives 24–48 |

| Spell | Begins | Least / usual / most, hours |
| --- | --- | --- |
| Fog, lying | from 20:00 | 2 / 6 / 15 |
| Marsh Miasma | from 20:00 | 9 / 11.5 / 15 |
| Frost, under a clear sky | from 20:00 | 6 / 10 / 12 |
| Aurora | from 20:00 | 6 / 7.5 / 9 |
| Blood Moon, Starfall | from 20:00 | 9 |
| Drought, under a clear sky | any time | 48 / 120 / 480 |
| Spore Bloom | any time | 12 |

**Sources** are for what comes from a place: the volcano's ash, and the banks of fog off the water (GM4-20). A source has
a list of places, of which each of its clouds takes one, a wind for each place, and the hours in which they are born.
The banks form between 18:00 and 06:00 at places on the sea's and the lakes' shores and in the marsh, worked out from the
map, and go inland.

**At a place and minute, in this order:**
1. an override covering the place (GM7's Control Weather; the list is empty in GM4);
2. what ranks highest of the fronts over the place, the region's standing weather and its spells (Fog, Frost, Drought,
   Spore Bloom, Miasma, the Rift's gloom, the night's skies), each changed by the ground: rain is snow above the snow
   line; an event the region's climate doesn't have steps down its chain until one fits, or ends (the deserts' rain
   shadow, W5); else Clear;
3. a climate's fixed rule: "always rain, at least Light Rain, one step heavier at night, at most Thunderstorm" (WX15; the
   night is 20:00 to 05:00, GM4-24, and the step comes and goes over the half hour inside it), as fields any region could
   use.

**The snow line** goes up and down with the seasons: a season's `snowLine` is added to the height from which a kind is
another higher up. It uses the mountains' height without the painter's noise: 0.10 at the Foothills' Mountainfoot, 0.21
at their north edge, 0.29–0.71 over the High Stoneveil, 0.79–1 over the Summit (measured). From these heights rain is
Snowfall, and Torrential Rain and Thunderstorms are Blizzards: in spring 0.35 and 0.50, in summer 0.85 and 1.00, in
autumn 0.43 and 0.58, in winter 0.12 and 0.27. A front keeps the line it was born with, so nothing turns while it passes.

**Fields the prototype showed to be needed.** *Standing weather:* Stormwake's rain doesn't drift; its strength wanders
between values drawn every 8 hours, and only now and then does a storm leave as a front. It has no season. Made of
drifting fronts, it gave the steppe Heavy Rain 58 % of the time. *Letting in:* a factor from 0 to 1 for rain, snow, sand
and wind from another region: the part of a front's steps that comes over. *Blending* over borders (GM4-P26, GM4-P29).

**Rules for the code.** Hash by the region's id, never its place in a list, so a region added later leaves the others'
weather alone. No `Math.Sin` or `Cos`, no powers or logarithms: their last digit may differ between Linux and Windows.
Use directions from a normalized random vector, and square roots. Minutes are a double up to 10⁹. The digest of a long
simulation is committed and tested on all platforms.

**The records and the script.** The records hold how often a front, a spell or a source's cloud comes in 30 days, by
season. The decided shares of time sit in `Tools/ClimateFit/shares.json`, and a test holds the records to them. The tool
beside it (`Tools/Scripts/make-climates.sh`) finds the numbers by simulating all regions at once and correcting, since
fronts drift into neighbours, and writes them into the climates' files. So other shares mean: change the table, run the
script. It goes on from the numbers that are there. What a climate is made of (its spells, places, winds) is kept by hand.
A modder's region just states its numbers.

**In travel.** The step reads the weather every 5 C at the clock plus the time already walked, or the result would depend
on the frame rate. Three places read the speed: the step, `continentTravelMinutes` behind the arrival time, and the
location line ("On the road · 7 km/h"). The planned way is the fastest in clear weather; the arrival time counts the
weather as it stands now (GM4-27). Boat and caravan keep their fixed times. Three game hours pass in 5 real seconds of
travel, so falling rain runs on real time and only the fronts run on the game's clock. During a trip the fronts and the
header follow the shown clock and lightning stays off.

#### Which events move (GM4-20)

Wind: from the west, up to 30° either way, over the whole continent. It fits W5. The volcano lies 323 km east of the
nearest mainland, so one ash front in three rides an east wind. Fog's banks have winds of their own, inland.

| Event | Moves | Comes as | Eases into |
| --- | --- | --- | --- |
| Clear | – | the rest of the time | – |
| Overcast | yes | the edge of every rain or snow front, or a cloud front | Clear |
| Light Rain | yes | rain front | Overcast |
| Heavy Rain | yes | rain front | Light Rain |
| Torrential Rain | yes | rain front | Heavy Rain (decided, WX14) |
| Thunderstorm | yes, faster | rain front | Torrential Rain, then the same steps |
| Fog | both | lying, over water, marsh and valleys from 20:00; drifting, as banks off a shore or the marsh | Clear |
| Gale | yes, fastest | wind front | Clear |
| Snowfall | yes | snow front, or rain above the snow line | Overcast; Light Rain when it leaves the cold regions |
| Blizzard | yes | snow front, or torrential rain or thunder above the snow line | Snowfall (decided, WX9) |
| Drought | no | a spell of 2 to 20 days over a desert | Clear; ends under a sandstorm |
| Sandstorm | yes, fast | sand front, deserts only | Gale, then Clear |
| Hail | yes, small | hail front | Light Rain, then Overcast |
| Frost | no | clear nights in cold regions and seasons | melts in the morning |
| Ashfall | yes, slowly | from the volcano | Clear |
| Heavy Ash | hardly; it spreads | a rare eruption cloud, 1–2 days | Ashfall (decided, WX9), then Clear |
| Abyssal Gloom | no | the Rift | always there |
| Spore Bloom | no | half a day over a forest | Clear |
| Marsh Miasma | no | the marsh, from 20:00 | Fog, then Clear by mid-morning |
| Mana Storm | yes, slowly | anywhere | Overcast at its edge, then Clear |
| Aurora, Blood Moon, Starfall | no | the night sky, from 20:00, only where it would be Clear | end at dawn |

#### Climates (GM4-21, GM4-54, GM4-62)

Shares of the time in percent, day and night together, **spring, summer, autumn, winter**; "–" is under 0.05 %. From
hourly records of weather stations. The full table, each rain and snow by itself, is `Tools/ClimateFit/shares.json`; it is
what counts. "Like" names the place and its class after Köppen and Geiger.

| Region | Like | Clear | Overcast | Rain, all kinds | of it Thunder | Fog | Gale, Sandstorm | Snow, Blizzard | Frost | Drought |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Alder Vale | the English lowlands (Brize Norton, Oxfordshire), Cfb | 39 43 35 26 | 47 47 49 49 | 11 9.7 13 16 | 0.1 0.2 – – | 0.9 0.3 2.0 3.1 | 0.1 – – 0.2 | 0.5 – – 0.8 | 0.9 – 0.7 4.2 | – |
| Verdant Reach | the rainforest of the Olympic Peninsula (Quillayute, Washington), Cfb | 25 30 30 18 | 48 54 40 43 | 17 5.4 17 24 | – | 0.8 1.8 1.8 1.1 | – – – 0.1 | 0.1 – – 0.8 | 1.5 – 1.7 4.3 | – |
| Stoneveil Foothills | the northern foot of the Alps (Salzburg), Dfb | 35 46 37 21 | 42 38 43 47 | 15 13 13 11 | 0.2 1.0 – – | – – 1.9 2.5 | – – – 0.1 | 2.1 – 0.9 8.5 | 3.0 – 1.1 7.2 | – |
| High Stoneveil | the high Alps at 1,800 m (Wendelstein, Bavaria), Dfc | 25 28 29 21 | 49 54 47 39 | 4.2 12 7.0 1.1 | 0.3 1.2 0.1 – | – | 1.9 0.7 2.6 5.2 | 14 1.1 9.6 20 | 3.7 – 2.0 10 | – |
| Stoneveil Summit | an Alpine summit at 2,960 m (the Zugspitze), ET | 9.3 16 18 14 | 39 53 37 24 | 0.5 7.1 1.5 – | 0.3 1.6 0.1 – | – | 1.9 0.4 3.4 5.7 | 33 16 20 36 | 11 1.4 14 14 | – |
| Sunward Coast | the Camargue, salt marsh and dunes on the Mediterranean (Montpellier), Csa | 67 82 64 54 | 27 14 30 36 | 4.2 1.6 3.9 4.7 | 0.2 0.5 0.4 – | 0.3 0.2 0.3 0.6 | 0.6 0.1 0.4 0.5 | – – – 0.2 | – – – 2.6 | – |
| Hollow Tors | the Burren, Ireland's limestone tableland (Shannon), Cfb | 29 22 25 20 | 54 61 55 52 | 13 15 17 21 | – | 0.8 0.3 1.7 1.8 | 0.6 0.1 0.4 1.7 | 0.3 – – 0.3 | 0.6 – 0.2 1.5 | – |
| Cinder Isle | the foot of Etna in Sicily (Catania), Csa | 56 70 56 52 | 15 3.2 14 17 | 2.7 0.4 4.0 3.7 | 0.1 0.1 0.6 – | – – – 0.1 | 0.1 – – 0.2 | – | – – – 0.3 | – |
| Starpit Plain | the High Plains of Kansas (Dodge City), BSk | 60 79 70 48 | 26 15 19 24 | 4.4 4.0 2.7 1.3 | 0.5 1.0 0.2 – | 0.9 0.4 0.8 1.8 | 4.8 1.0 2.2 2.4 | 0.6 – 0.5 2.9 | 3.8 – 4.1 19 | – |
| Gloamfen Marsh | the swamps of Louisiana (New Iberia), Cfa | 48 65 59 38 | 32 16 22 38 | 6.0 6.4 4.6 7.3 | 0.9 1.6 0.4 0.2 | 1.1 0.1 1.1 2.9 | 0.2 – – – | – – – 0.3 | – – 0.1 1.3 | – |
| Verdigris Jungle | the rainforest of Borneo (Kuching, Sarawak), Af | 24 24 21 17 | 53 56 55 53 | 13 11 15 21 | 5.8 4.4 5.6 4.3 | 0.4 0.1 0.4 0.4 | – | – | – | – |
| Mirrormere Basin | Lake Geneva (Geneva), Cfb | 51 64 43 22 | 36 29 44 53 | 11 6.7 11 13 | 0.1 0.8 0.2 – | 0.2 – 1.0 2.8 | 0.2 – – 0.3 | 0.5 – 0.4 3.2 | 1.6 – 0.7 6.0 | – |
| Deep Desert | the heart of the Sahara (In Salah, Algeria), BWh | 73 2.2 63 94 | 2.9 3.0 2.4 3.9 | 0.2 0.2 0.2 0.1 | – 0.2 0.1 – | – | 3.7 2.5 1.0 1.6 | – | – – – 0.1 | 20 92 33 – |
| Saffron Expanse | the oasis of Al-Ahsa at the edge of Arabia's sand sea (Hofuf), BWh | 53 0.4 56 84 | 7.7 1.4 3.0 8.4 | 1.3 – 0.6 1.4 | 1.0 – 0.2 0.4 | – – 0.2 0.5 | 9.1 8.0 1.4 5.2 | – | – | 28 90 39 – |
| Crimson Divide | Australia's Red Centre (Alice Springs), BWh | 82 62 85 86 | 14 18 12 11 | 2.5 4.9 1.5 0.9 | 0.2 0.2 – – | – – – 0.1 | – | – | – – – 2.0 | 1.4 14 1.2 – |
| Bloodstone Coast | Namibia's Skeleton Coast (Walvis Bay), BWk | 75 71 83 83 | 23 28 14 12 | – | – | 1.1 0.5 2.2 3.0 | 1.3 0.2 0.3 1.1 | – | – | – |
| Ancient Battlefield | the fields of Flanders (Lille), Cfb | 48 53 41 24 | 43 41 48 56 | 6.3 4.7 7.9 10 | 0.2 0.3 – – | 0.7 0.2 2.0 3.5 | 0.5 0.1 0.2 0.9 | – – – 0.6 | 0.7 – 0.3 4.0 | – |
| Duskpine Forest | the forests of central Finland (Jyväskylä), Dfc | 33 53 17 7.7 | 37 34 55 43 | 7.9 11 15 6.0 | – 0.4 – – | 0.8 1.1 2.9 1.2 | – | 9.1 – 7.9 38 | 11 – 2.7 4.2 | – |
| Low City | the lagoon of Venice, Cfa | 66 88 64 41 | 25 8.2 26 38 | 6.6 3.5 6.2 7.6 | 0.2 0.6 0.2 – | 1.3 – 3.1 7.7 | – | – – – 0.2 | 0.2 – 0.2 5.3 | – |

- **The magical weather, as drafted, in every season alike** unless said: Mana Storm 0.5 % everywhere but Stormwake;
  Spore Bloom in the Verdant Reach and the Jungle; Marsh Miasma in Gloamfen; Ashfall on Cinder Isle and the eastern
  shores (numbers in `shares.json`). Aurora over the Foothills, the High Stoneveil and the Summit, if clear. Heavy Ash
  about once in 60 days, the outer part of its reach as Ashfall. Blood Moon one night in 12 over the Bloodstone Coast, the
  Crimson Divide and the Battlefield, one in 60 elsewhere; Starfall one night in 30, over the Starpit Plain one in 6
  (GM4-51). A Blood Moon or a Starfall is the same night for every region; the Starpit Plain has more Starfalls, its own.
- **The Stormwake Hills keep their rain all year** (WX15), in percent of the time Light 40, Heavy 30, Torrential 22,
  Thunder 8 by day, and one step heavier by night. They have none of the rare skies.
- **Heavy Ash** covers from the volcano at C (9342, 1127) within its 400 km (GM4-26, measured): Cinder Isle, a third of
  the Hollow Tors, a tenth of the Sunward Coast.

**What the rules can't reach.** The records hold the table within GM4-P25 but for the places below, where the reason is
an easing chain or a share that is decided. None of them was bent for it, and the user has said that both stay so. In
percent of the time, spring, summer, autumn, winter, what comes out against the table:

| Where | Comes out | Table | Why |
| --- | --- | --- | --- |
| Stoneveil Summit, Frost | 2.1 1.3 5.3 3.6 | 11 1.4 14 14 | the Aurora shows before Frost, and the clear nights aren't enough for both: the user's GM4-73 |
| Saffron Expanse, Gale | 6.4 5.9 1.4 3.0 | – 0.1 – – | every Sandstorm comes and goes through Gale: the user's GM4-74 |

Five shares are aimed at a little lower than the table, inside the same tolerance, to make room for others: the Aurora in
the High Stoneveil's winter (1.5 % for 3.0), the Miasma in the marsh's summer (10 for 12), the Sandstorms in the Saffron
Expanse's winter (4.0 for 5.2), and in both deserts the droughts that begin in autumn, since they last into the winter.

#### Slowdowns (GM4-23)

| Event | Speed on roads | Speed off roads |
| --- | --- | --- |
| Heavy Rain | unchanged | 85 % |
| Torrential Rain, Thunderstorm | unchanged | 70 % |
| Snowfall | 85 % | 75 % |
| Sandstorm | 75 % | 65 % |
| Blizzard | 60 % | 50 % |

On whole trips on foot, longer on average (from the mildest to the hardest season) and at worst (prototype, the decided
climates): Alderkeep–Crownspire 0–0.4 and 8 %; Alderkeep–Ravenwatch 0.2–0.6 and 3 %; Crownspire–Cairnrest 0–3.7 and 26 %;
Cairnrest to the Summit's crown 3.1–9.4 and 40 %; Miragehold–Lastlight 0.3–1.9 and 16 %; Stormhold–Lakespire 12.3–12.8 and
28 %; deep into the Jungle 2.9–3.9 and 13 %.

#### The seasons on the land (GM4-58, GM4-60)

The user approved the four seasons as shown on the page of the map's look (GM4-60). For the steps that build them:
- **As data** (C4, C7): a record type of its own by region and season, not a field of the climates or the seasons: the
  ground's, the fields' and the crowns' colours, and how much snow lies and from which height. What it doesn't name keeps
  the year's look, so a season or a region added by a mod still draws. Deserts, jungle and Cinder Isle say little or nothing.
- **The turn** follows the same mix as the weather (`WeatherYear.MixAt`): two palettes and one part, over 10 days, so the
  land never jumps between two frames, and a trip across a turn shows it move.
- **The snow cover** hangs on the season and the height, not on whether it snowed: a pure function of the minute, like all
  the weather. Fresh Snowfall and Blizzards whiten the ground on top of it (D8).
- **What it costs to draw** (*estimate*; C4 measures it): a second palette and the snow are a few more reads and mixes in
  the ground's shader, no second set of tiles; the crowns take their colour from the instance or the palette, so no model
  is made four times. Bare winter trees, if the look needs them, are one more shape a kind (C6).

#### The 23 events on the map (draft, GM4-44, shown in pictures)

"Far" is the front from outside or zoomed out, "near" the view with the middle of the screen under it. Needs: **A** the
layer over the ground (C5), **B** falling particles (D8), **C** the ground's tint (D8), **D** the wash (D5).

| Event | Far | Near | Needs |
| --- | --- | --- | --- |
| Clear | nothing | nothing | – |
| Overcast | broken grey cloud, drifting | a soft dimming | A, D |
| Light Rain | cloud with thin slanted ink strokes under it | sparse streaks | A, B, D |
| Heavy Rain | darker cloud, denser strokes | dense streaks, small rings on water | A, B, D |
| Torrential Rain | near-black cloud | sheets of rain, wet darker ground | A, B, C, D |
| Thunderstorm | the same with lightning inside | the old map's flash, rarer | A, B, D |
| Fog | a pale bank in the low ground | thin veils, clear round the hero | A |
| Gale | long curved wind lines, as on old charts | the same lines racing, leaves | A, B |
| Snowfall | white-grey cloud | flakes, the ground whitening | A, B, C |
| Blizzard | a white wall | driven snow, little to see beyond the clear circle | A, B, C, D |
| Drought | nothing | a bleached, warm tint | D |
| Sandstorm | an ochre wall with a hard front edge | grains and streaks | A, B, D |
| Hail | small dark cloud | white bouncing grains | A, B |
| Frost | a pale sheen on the ground | the same | C |
| Ashfall | a brown-grey plume from the volcano | slow flakes, the ground greying | A, B, C |
| Heavy Ash | the plume over a whole coast | dusk at midday, embers | A, B, C, D |
| Abyssal Gloom | a violet-black stain over the Rift | dark wisps rising | A |
| Spore Bloom | green-gold motes over the forest | drifting motes, some glowing | B |
| Marsh Miasma | sickly green low fog | the same, slow bubbles | A, B |
| Mana Storm | a blue-violet cloud | thin arcs of light | A, B, D |
| Aurora | curtains of light over the snow | the same, slow | A |
| Blood Moon | nothing | the whole picture red-tinted | D |
| Starfall | short bright streaks | the same, with a glow | B |

Where a season matters: Snowfall, a Blizzard and Frost whiten the ground on top of the winter's own snow, and what fell
melts back to the season's look; a Drought bleaches the season's colours, not one fixed picture; leaves in a Gale only from
spring to autumn; rain and fog look the same all year.

Streaks and flashes stop under reduced motion, as in the old map. Streaks are sized by the screen, so rain looks alike at
every zoom: a fixed number of particles wrapping round a box about the view.

### The window (B7, B8, C2, D1, D2; `Game/Statventure.Game/Screens/Map/`)

- `MapScreen`: the window, its command `open-map` and its keys, opened by the sheet's Map button and M. The old markup
  without the canvas, the SVGs and the legacy prompt, with a `surface` in the viewport.
- `MapCamera`: pure: place, scale, limits from the continent's bounds, zoom round a point, follow, framing a way. Follow
  as 1 − 0.82^(60 · seconds): the old ease at 60 frames a second, the same at any rate.
- `MapInput`: the mouse and the wheel as a small state machine (idle, held, steering, panning).
- `MapOverlay`: the marks over the view, placed from the camera; marks out of view hidden.
- `MapTexts`: the old texts word for word, with region names, water names and refusals from the data.
- Three seams, which the window asks and never goes round: `IMapTravel` (time and travel: D1, D2), `IMapCamera` (C2) and
  `IMapView` (the 3D map: C3 on). "How it works", "B8".

**Over or in the view.** In the 3D view: land, sea, settlements, parchment, weather, boat, wagon, waves, the mountain's
fog, the route. Over it as HTML, from below: the land's lettering, settlement names, guild areas and markers (GM11), the
destination flag, the hero's marker, the frame, compass, scale bar, the caravan's list. So names, marker, compass and
frame lie over all weather; fog and clouds thin out round the hero and the towns.

**Places and clicks.** The camera looks straight down, so a mark's place depends on its map place only, never on the
ground's height, and a click is `centre + (pixel − middle) / scale`, with no picking and no wait for the GPU. Towns,
sites and quest markers are focusable elements. If models stand upright (GM4-32), their foot stays on that place and
only their tops reach up the screen, so a town's name goes below it.

**The route** is drawn in the 3D view as dashes laid on the ground, their phase counted from the start of the way so they
don't crawl. A day's trial with the existing particles (`Spark`, a capsule in the view's plane) comes first. As a UI
drawing it would have to be cut into pieces under 1,000 px.

**Letters:** eight unblurred `text-shadow`s round each letter stand for the old ink stroke. Their cost is measured ("How
it works", "C2").

**The gauntlet:** pictures in `ui.pak`, each at 48 and at 32 px, given as a list (`url(48 px), url(32 px), keyword`),
because the 48 px one falls back near the window's edge. The hotspot is in the middle of the open and the closed one and
at the fingertip of the pointing one (GM4-131). Closed while panning and while steering.

**Changed on purpose:** the "Charting" note goes (GM4-P27); the light's word gains the weather (GM4-29); the arrival
text is shorter (GM4-P2); the Alder Vale shows its levels; the six faults GM4-28 repairs. If the marker carries the race's
emblem (GM4-41), a mod's race without one shows the ✦ the sheet shows (`EmblemPictures.cs`). During a trip only skipping
and closing work, if its last item is taken.

**States to draw and check:** no destination; destination set, travelling, paused; steering; a castle city with one and
with several caravans; the caravan's list empty, with rows, too poor; at a port; a trip under way; carriage owned, on,
off, refused; 0 HP; dawn, dusk, night; a town under the pointer and with the focus; Nocturne Keep from outside; the
smallest window (820 × 600) and, by page zoom, the narrow layout under 650 px.

### The 3D map (B6, C3–C7, D4, D5)

One C is one engine unit, x east and z south. Heights are metres; the peak is 9,334 m, 124 C at true scale. The
exaggeration is fixed before the camera's depth, the shadow fit and the mountain's shadows.

- **Ground:** a new renderer part, `Continent`: one shared patch of 32 × 32 cells drawn once with an instance a patch;
  patches chosen by a quad-tree so a cell covers about 4 device px; heights read in the vertex shader from the tile's
  texture at the matching level; levels matched by morphing toward the coarser one, up to stride 32. At 1400 × 800 and a
  display scale of 1.65 about 230 patches, up to 470,000 triangles in one draw (*estimate*). Tones come from the tile's
  table per texel, which lifts the 16-cover limit. The blend between two covers is sized by the screen, 2–4 px with a
  noise-broken edge: three cells would be a smear of 50–80 px at the closest zoom.
- **Patterns:** some covers carry a pattern worked out in the shader from the place, as the old map does per pixel: the
  crops' patchwork, forest crowns, lava crust and cracks, salt plates, sand ripples, craters and trenches, rime. About
  eight kinds with their numbers as data. Cinder Isle's lava needs a glow by cover; today a glow belongs to a draw item.
- **Relief is the largest risk to the look.** Shading in two tones shows a slope only when it turns past the band edge.
  Share of the land in shadow with a sun 30° up from the north-west (measured, band edge 0.314):

  | Regions | × 1 | × 8 | × 25 |
  | --- | --- | --- | --- |
  | Alder Vale, Verdant Reach | 0 % | 0 % | 0 % |
  | Sunward, Gloamfen, Jungle, Battlefield, Duskpine | 0 % | 0 % | 1–13 % |
  | Stormwake, Mirrormere, Saffron, Deep Desert, Crimson, Bloodstone | 0 % | 2–5 % | 14–21 % |
  | Foothills, Cinder Isle | 0 % | 15 % | 28–52 % |
  | High Stoneveil, Summit | 3–12 % | 51–53 % | 61–67 % |

  No single exaggeration works. Three ways: a factor a region, an edge that follows the region's relief, or a drawn
  relief term beside the two tones (a soft slope tone or ink by slope). A7's samples decide with GM4-33. The game's look
  lights from the south-west seen from above, which turns relief inside out, so the map gets a style record of its own.
- **Water is part of the ground:** where the distance says water, the ground takes a water tone of its region, fading
  into the open sea over 200 C. One rule serves the sea, inland waters, lakes, pools and the oasis. The inked shore
  follows the distance's zero line, refined by at most about ±8 C, and is tested against the rules' coast. Waves are
  sized by the screen.
- **Rivers and roads are ribbons** along the records' paths, draped by the vertex shader and inked; a road is 3.6 C wide,
  little over one cell, so it can't be a cover. All of them come to about 20,000 triangles and are always drawn.
- **Features** are placed by data: scatter rules (kind, density by cover, spacing, size, distance from roads and towns)
  and single items, baked into 8-byte placements (place, kind, size, turn, thinning rank, tone). For the old regions the
  rules give today's densities, not each old position. Drawn as instances, culled in buckets of 45 C, thinned by zoom
  with a fade instead of the old jump, two or three levels a model. About 90 models make 60–100 draws. Measured on the
  RX 9070 XT at 1400 × 800 (B6): 16,000 trees of 60 triangles 1.2 ms and 2.5 ms of shadows; of 150 triangles 1.7 and
  7.1 ms. At a display scale of 1.65: 2.6 and 2.6, 3.3 and 7.2. So far levels
  stay at 60 triangles or fewer and small features cast no shadow far out.
- **Outlines:** one model id a batch gives a tree its thick outline against the ground and a thin line where it stands
  clearly in front of its neighbour; two trees touching at the same depth have none. The bare ground needs another id.
- **Settlements:** the nearest two are 503 C apart, 15–24 px at the farthest zoom, so pictures of constant size must
  shrink there, as the old ones do. Lit windows are a material that comes on at night.
- **Upright models** (if GM4-32 takes the first option) use an oblique projection: each unit of height also moves a point
  up the screen, for models only, so the ground, distances and clicks stay exact. The vertical places are one number in
  the camera.
- **Parchment** is a mask of 32 C cells made again when a region is entered; ink off and features left out under it, the
  coast drawn through (W12).
- **One layer over the ground** for the mountain's fog and clouds, the painted banks and the fronts: a few soft,
  world-placed density images with drift, after the ink and under the marks. It changes all the time while the clock
  runs, so it is redrawn alone over a kept picture of the land (G14).
- **Shadows:** the sun's maps fit the visible area; with the whole continent in view a texel is 16 C, at the opening zoom
  1.3 C. If the budget fails, they are kept while neither the camera nor the sun moves.
- **Picking** isn't needed on the map; `View3D` copies its records out after every picture, about 15 MB a frame while
  panning, so a switch to leave that out is taken in D5 if the timings ask for it.

### The music (A2, A8, B9, D3)

`Soundtrack` holds a list of fading performances, each with its own step, next time and end; `Play` takes a fade length,
0 for today's switch. A region crossing holds the old bus and ramps it to 0 over 4 s and the new one from 0 to 1 over 4
s, its first step 60 ms later. `Stop` retires them all. A battle during a crossfade retires only the newer theme.

Which theme plays is one small rule in the game, asked when the region changes and not on a timer: the region's own; in a
battle its arrangement (GM5 and GM10 use it); without a region the start screen's title theme (GM4-45, GM4-59). A
minimized window pauses the music (M8), where the old game started the theme again. The settings show the theme's title.

- **The new pieces** (two a region, GM4-10) are records in a source folder of their own, `Assets/Audio/themes/`, which
  `make-music-data.sh` copies in as it does the effects; GM16's 23 themes need the same. Each is written, run through the
  theme check, levelled to the old trims (regions near −17.5 LUFS, battles near −17), rendered and approved by ear.
- **D3 also settles the audio warm-up,** a question `Docs/Engine-Plan.md` left to GM4 ("Small tasks left from earlier
  milestones"): `AudioSystem.WarmUp` renders `alder-vale`, `combat` and `great-imp-jiruan` at every start, about 655 ms
  of a thread of its own. Measure the first theme's start with and without it and say which themes it should warm.

### The sounds (A8, C9, E2)

Two kinds. Short ones play as patches do today; a refused click keeps GM1's sound (Q13). Going sounds are held: they
start, follow a volume, are let go or stopped (`Effects.Start`, A8): rain, waves and wind. Steps, hooves and wheels are
short grains started by a timer while travelling, because their rhythm is the sound. The thunder hangs on the flash's
time. The eleven are GM4-30's, heard only on the open map (GM4-31). Region themes already carry wind, rain and surf, and
Stormwake's has rain and thunder, so whether the two together are too much is judged by ear.

**The patches are C9's, the playing is E2's.** The user chose each by ear on 2026-12-24 (GM4-109 to GM4-120), from scenes played with
the numbers below, so E2 takes them as they are. A held patch goes on evenly and has no swell of its own (A8); what swells is
the game's doing. Names: `MapSoundNames`. s is the clock's speed (0.5 to 2).

| Sound | Patches | How the game plays it |
| --- | --- | --- |
| Steps | `travel-step` | one every 0.52 · s^−0.6 s (0.79, 0.52, 0.41 and 0.34 s at 0.5×, 1×, 1.5× and 2×). Left foot: volume 1, pan −0.07, pitch 1; right foot 0.88, +0.07, 0.95 |
| Hooves | `travel-hoof` | up to 1× a walk of four beats, 0.27 · s^−0.6 s apart (0.41 s at 0.5×), times 1, 0.94, 1.05, 1.01. Volume, pan, pitch: hind left 0.80, −0.10, 0.92; fore left 1, −0.05, 1.05; hind right 0.76, +0.10, 0.88; fore right 0.94, +0.05, 1. From 1.5× a trot: a pair every 0.53 · s^−0.6 s (0.42 s at 1.5×, 0.35 at 2×), fore right with hind left, then fore left with hind right, the hind one 18–26 ms later at 0.85 of its volume |
| The boat | `boat-waves` held, `boat-swell`, `boat-creak` | the bed all the crossing, let go 0.6 s before its end; a swell at 0.2 s and then every 2.3–3.1 s (volume 0.7–1, pan ±0.2); a creak at 1.7 s and then every 3–5 s (pan ±0.25) |
| The caravan | `caravan-wheels` held, `caravan-goods` | the bed all the trip, its volume up to 0.94–1.1 and back to 0.75–0.94 in 0.4–0.8 s each way, up to 0.3 s between, let go 0.5 s before the end; the goods after 0.2–0.32 s or 0.45–0.85 s, by a toss (volume 0.55–1, pan ±0.2) |
| Rain | `rain` and `rain-heavy` held, `rain-drop` | light: `rain` 0.6, 9 drops a second. Heavy: `rain` 1, `rain-heavy` 0.45, 20 drops. The heaviest: both 1, 28 drops. Changes over 2 s; drops at pan ±0.7 |
| Thunder | `thunder` | on the flash's time, with `Start`, so that closing the map can fade it. Near: volume 1. Far: 0.55, pitch 0.86, pan aside |
| Wind | `wind` and `wind-gale` held | only in gales, blizzards and sandstorms, never in clear weather. It begins as a breeze: `wind` 0.5, gusts up to 0.77–0.9 in 1.5–3 s and back to 0.45–0.56 in 3–5 s, 1–2.5 s between them. The gale: `wind` 1 and `wind-gale` 0.7 over 2 s, its gusts up to 0.85–1 in 0.9–1.6 s and back to 0.55–0.69 in 1.4–2.4 s, 0.2–0.8 s between |
| Hail | `hail` held, `hail-grain` | the bed from 0.5 to 1 as it thickens, with 7 to 20 grains a second (pan ±0.7) |
| A destination set, an arrival, a region entered for the first time | `destination-set`, `arrival`, `region-entered` | once, as they are; the last as the border is crossed, while the music changes |

- **Every bed twice**, at pan −p and +p, each at 0.71 of its volume: p is 0.8 for rain, wind and hail, 0.6 for the boat, 0.4 for the
  caravan. So it is wide in a headset and no louder (`Docs/Audio.md`, "The map's and the weather's sounds").
- **No drumming:** steps vary by 2.5 % of their interval, hooves by 2.2 % (normally distributed, at most twice that). Drops and grains
  have no beat at all: each gap is drawn anew from an exponential distribution.
- Rain and thunder in the Stormwake Hills are as loud as everywhere (GM4-120).
- When the map closes, every going sound and a thunder still rolling: `Stop(0.5)`. A sound for each kind may stay started at
  volume 0, which costs nothing; E2 then only sets volumes.
- Shuffle the timers with the game's own random numbers for looks and sounds, never the save's (GM4-P8).
- **To do in E2 (GM4-102):** measure the mix over the music again, now with the map's sounds: at first-start volumes the loudest
  comes to about +1.1 dBFS on the loudest moment of Stormwake's music, by arithmetic.

### The three new regions (A6, B9, B10, C8, D9)

**Fixed for all three:** the place and size of draft 6 (W26); no barrier, no sea or rock towards a neighbour (W20, W22);
blank parchment until entered; settlements on the two shared models (GM4-2), a castle city's caravan stop here and its
Magic Tower in GM7; a theme and a battle arrangement each; the anime style. Few zones, four or five a region, because
each may cost GM10 a stage.

| Measured | Rocky highlands | Steppe | West-coast delta |
| --- | --- | --- | --- |
| Origin (C) | (2484, −56) | (672, 1644) | (−4296, 5422) |
| Land (the average region: 21,900 km²) | 20,800 km² | 32,400 km², the largest | 23,600 km² |
| Shared land border, km | Sunward Coast 168, steppe 67, Alder Vale 5 | Stormwake 180, Deep Desert 173, Alder Vale 158, highlands 67, Mirrormere 22 | Verdigris 199, Duskpine 134, Saffron 89, Mirrormere 2 |
| Water | inland water along the west side (W24), open sea east | sea in the north-east corner and far east | open sea west, inland water south-east (W25) |

**The approved drafts** (GM4-48 to GM4-50) are in `Docs/Game/New-Regions/`: a document a region with its drawn map
(`hollow-tors.html`, `starpit-plain.html`, `low-city.html`), and beside each the same as data (`<id>.json`). They win
over this summary. What the data holds, how it was checked and what it changes: "How it works", A6.

| | The Hollow Tors (15–30) | The Starpit Plain (20–35) | The Low City (75–85) |
| --- | --- | --- | --- |
| Zones: level, km/h, share; * closed to the carriage | Stone Pavement 15–20, 4, 40 %; Tor Field* 18–24, 3, 19 %; The Swallows*, round sinkholes with green floors, 22–28, 3, 17 %; Sea Caves* 26–30, 3, 24 % | Ring Grass 20–25, 5, 44 %; Pit Field* 23–29, 4, 14 %; Iron Barrens 28–33, 4, 39 % (GM4-52); The First Pit* 32–35, 3, 3 % | Salt Meadows 75–78, 5, 61 %; Roof Shallows* 77–81, 3, 26 %; The Long Avenue* 80–83, 4, 3 %; The Sea Gate* 82–85, 2, 10 % |
| Settlements | Deepgarden (castle city on the rim and down the walls of the largest sinkhole), Skywell (town round a deep well) | Ironfall (castle city on the First Pit's edge), Rimwatch (town by an old crater) | Ebbgate (castle city on the roofs of the old one), Saltstair (town at the head of a stair into the water) |
| Water | the Lostwater, which falls into the Gulp and comes out again near the sea | no river; ponds in the old pits | three canals from the old cistern: the Lanternwater, the Tollwater, the Kingswater |
| Mood | wide, quiet, echoing; something moves below | night-loving, curious, a little uncanny | still, grand, mournful, clear light |
| Enemies in outline (GM9) | harpies, trolls, earth spirits, corsairs and Tide Sirens; new: Tor Walker, Pale Hearkener, Echo Swarm | Dire Wolves, bandits, Earth Elementals; new: Iron-Maned Wolf, Claim Jumper, Orehorn Bull, Drift Core, Starcore | Water Elementals and merfolk of higher level; new: Salt Kelpie, Shellclad Guard, Merfolk Chorister, Avenue Serpent, Bell Warden |
| Forage in outline (GM10) | Stonebloom Lichen, Harpy Feather, Clearwater Moss; new: Ledge Thyme, Palefinger | Starfall Dust, Meadowmint; new: Starwort, Rustwort | Saltcrust, Merfolk Scale, Siren Pearl; new: Samphire, Sea Lavender, Bellwort |
| Guild work in outline (GM11) | Pears for Westport, Down the Gulp, Walk on Wool, The Stone That Moved | Before the Diggers, A Page from the Night Book, Iron in the Herd, The Late Shift | Street by Street, Changing of the Guard, Out Before Dark, Out of Time |
| The weather's stamp | fog lying in the sinkholes in the morning; Ashfall on the eastern shore (WX7) | Starfall one night in 6, Frost, Gale | fog over the water at dawn, thunderstorms from the sea |
| Music brief | "What the Stone Gives Back": 3/4, 70, tonic 56, dorian, cavern; a lute answered by a far harp, low choir. Battle 126, aeolian | "Night Shift": 4/4, 76, tonic 64 (GM4-82), hungarian, open; glass, celesta, low strings, a far anvil. Battle 132 | "Evensong": 3/2, 58, tonic 54, locrian, cathedral; eight bells and a ninth out of time, choir, cellos. Battle 122, hungarian |
| From above | round green holes in grey stone, a river that stops | rings and pits across the whole plain, one great stepped pit | a street grid under clear water |
| To mind | sinkholes need steep walls in the height grid; the harpy dungeon's place (DG65), Featherfall Head at local (830, 1185), kept free and unmarked until GM16; GM9-3 still decides on the earth spirits | the approved list's Starfall changes here only (GM4-51) | shallow water one can wade is new ground, no river; the Battlefield's dead and GM16's Abandoned City (20–24) stand near in kind; tides are looks only |

**Roads** (GM4-17), measured from place to place: Westport–Deepgarden 132 km, Deepgarden–Skywell 57, Deepgarden–Ironfall
184; Willowford–Rimwatch 66, Rimwatch–Ironfall 45; Canopyhold–Saltstair 100, Saltstair–Ebbgate 42, Ebbgate–Ravenwatch
122. None goes to Saffron or into the Deep Desert. The roads of the Hollow Tors and the Starpit Plain change no journey
by road between old places. The Low City's joins Canopyhold and Ravenwatch: 264 km instead of 1,302 (fare 528 silver
instead of 2,603, 12.6 hours instead of 62); the ten caravan trips it shortens are under "How it works", A6. On foot
across country that way is open anyway once the delta is entered (W30). The Tors barely touch the Alder Vale, about 5 km
at C (2350, −130). Every place in the regions must lie within 840 C of its rectangle.

**The carriage** (GM4-18): by the ground, with an open way through every region besides its roads, drawn on each map.
Speeds follow the old kinds: 5 km/h on open grass, 4 on bluffs and a plain stone pavement, 3 on crags, salt pans and
marsh, 2 in the deepest mud.

### What GM4 leaves ready for later milestones

- **GM5:** the nearest settlement and the retreat region; the weather a battle starts in, through one function; the place
  where a battle stops the clock.
- **GM6:** the clock's 12-hour event (GM6-3; how the shops take it: "How it works", C1); `spend`; the carriage's state;
  the buttons' places in the window.
- **GM7:** the list of weather overrides. **GM8:** counts of caravan trips, boat trips, regions entered and kilometres;
  the weather at any later minute; the slowdown as a number a class can lessen; each zone's kind of land.
- **GM9–GM11:** the approved outlines of enemies, forage and guild work (`New-Regions/`, `outline` in the data); zone ids
  to key their tables on.
- **GM10:** one builder for the nature models, with a close-up level left to it. Also open for it: more fights when
  slowed (GM4-P4), and one set of hours for day and dusk, which the map and the old battle scenery count differently
  (dusk 18:00–20:00 against 17:30–20:00). Escort ambushes (GM11) go by travel minutes, so slow weather brings them
  earlier.
- **GM5 and GM10:** Stormwake's Floodplain battles show no rain in the old game (`battle-scenery.js` 61); WX15 and WX17
  make them rain.
- **GM16:** entrances and sites by data; a source for its themes.

## How it is checked

- **The rules** against the old game in Node through the oracle (A1): regions and links; region and passability on a 64 C
  grid; terrain, zone, speed and carriage ground every 20 local units and 200 past each edge; all 870 pairs of places on
  foot with everything entered, with the ends only, and by carriage, and 300 random points; the 110 caravan trips and
  the list by state; the clock over a day; 80 journeys in uneven steps; 116 saved worlds, sound and broken; the hourly
  recovery in the headless client. Carriage routes come from the old planner with its option `maxSpeed` at 14, plus the
  flat bonus where there is one (the planner adds the bonus once more itself). They run on the frozen 20 regions
  (GM4-P28). Since GM4-53 a planned way isn't held equal to the oracle's but to at most its minutes, every step of it
  allowed; the caravans' trips and the minutes of a given way stay equal.
- **The weather** against its approved tables: the same seed in any order and after a reload; another region leaves the
  rest alone; easing never skips a step in time, and the two sides of a border have the same weather; Stormwake's rule
  at every hour; rain is snow above the line; deserts dry out; a long simulation within the tolerance (GM4-P25).
- **The bake:** the same bytes on every run; the land equal to `continent-shape.js`'s for today's regions; the owners
  equal to `cover`'s winner in the old code.
- **Texts, camera, input and keys** through new oracle modules in the headless client. **The window** against Chromium
  in each of its states and both themes, **and a second set with a flat coloured box in place of the `surface`**: the
  screens' fixtures mask every `surface` whole, and with it every label, the compass, the frame and the caravan's list.
- **The marks** within a pixel of the 3D settlements' places.
- **The crossfade** against `music.js` rendered in Chromium; the sounds and the pieces by the user's ear.
- **The 3D map** against small Blender scenes a gap ("What the engine lacks"), one scene a region from the baked tiles,
  and models on sheets as GM3's parts. The reference limits for terrain with features are set on the first real region.
- **The user** approves what no reference can: "What the user approves" below.
- **Costs** by measurements without a bound on the GPU and lavapipe, and on one weak card (E3).
- **Rules without an old check,** each with its test: nothing but skip and close during a trip; the fare kept or the trip
  finished on leaving; Space without a destination; a still, held pointer that keeps the hero walking.
- **Every new test is shown able to fail,** as always (`Docs/Engine-Plan.md`, "How each step is finished").

## What GM4 makes, with counts

- **Records:** 20 regions, 15 links and the new roads' links, the land, the continent, 20 climates, 23 kinds of weather.
- **Terrain:** the ground of 17 old regions exported and 3 new ones made; 235 tiles today.
- **Models, about 100** (*estimate* well under 10 MB in a pack of their own):

  | Family | Models, each at two or three levels | Who |
  | --- | --- | --- |
  | `map-trees` | 9 kinds in 2–3 shapes, about 24, and 4 crowns for closed forest | the manager |
  | `map-ground` | tufts, flowers, reeds, snowdrifts: about 8 | a worker, by script |
  | `map-rocks` | rock, shard, crystal, spire, cliff, crevasse: about 14 | a worker, by script |
  | `map-relics` | weapons, bones, graves, banner, mound, ribcage, crater: about 14 | a worker, after one sample |
  | `map-buildings` | about 26, from houses, hedges and tents to the lighthouse, the pyramid and the wreck | the manager the landmarks, a worker the rest |
  | `settlements`, `sites` | 2 and 3 | the manager |
  | `vehicles` | boat and caravan wagon | the manager |
  | the ground's landmarks | the Rift, the volcano's lake, Mirrormere's island and bridge, what the new regions need (sinkholes, pits, drowned streets) | the manager |

- **Pictures:** the frame, compass, scale bar, marker, flag and the gauntlets; the carriage switch's icon.
- **Music:** 3 region themes, 3 battle arrangements. **Sounds:** GM4-30's list, two or three candidates each.
- **The window:** one screen with its states, 13 of the 31 shortcuts with a button.

## Steps

Sizes for one worker: **S** under a day, **M** two to three days, **L** more. "After" names steps, or GM3's work, that
must be on `main` first. A step that waits for a question names it; it doesn't start on an assumed answer.

**The order:** the old world is measured and turned into records; the rules are ported onto them; the land is baked into
tiles; the engine learns to draw a continent; the window is built over a stand-in and gets the real 3D map when that is
ready; the weather, the new regions and the sounds come on top; then the cost, the end-to-end run and the close.

**The longest chain:** A5 → B4, B5 → B6 → C3, C4, C5 → D5 → D7 → E1 → E3, E4, E5. The other long one: A6 → C8 → D9.

**At once, with GM3 open:** A1, A2, A3, A4, A5, A6 and A7.

### Wave A, beside GM3

- **A0 The design doc** (a worker, M). This file, and GM4's section of the plan.
- **A1 The world's oracle** (a worker, M), 1.5 MB of results: `world-regions`, `-land`, `-zones`, `-routes`,
  `-caravans`, `-clock`, `-steps`, `-correction` in Node, `world-hero-clock` in the headless client. *Owns:*
  `Tools/OldGameOracle/modules/world-*.cjs`, their results, the frozen 20 regions and the C# side that reads them.
  *Checked by:* two runs with the same bytes; the old files' hashes; counts, order and a few values by hand. **Done
  2026-12-22.**
- **A2 The region crossfade** (a worker, M). First a Chromium render of a switch inside a fade-in, which GM4-19 needed.
  *Owns:* `Soundtrack.cs` and its fixtures. *Checked by:* renders of the old game's own crossfade (plain, two quick ones,
  back to the first, a battle in the middle, a stop in the middle); today's switch unchanged sample for sample; two
  themes at once against the 2.67 ms quantum.
- **A3 The weather's rules** on a small made-up world (a worker, M). *Owns:* `Game.Data/World/Weather/`. *Checked by:*
  "How it is checked". Its numbers come with B10; the border's blend is tried in its first commit. **Done 2026-12-23**,
  with the seasons, the lengths, the drifting fog and B10's climates.
- **A4 Captures of the old map** (a worker, S): the caravan's list, a boat and a caravan trip, night, a narrow window.
  *Owns:* the additions to `Reference/game-capture.js` and their goldens. *Checked by:* two captures alike. A small
  overlap to watch: the captures belong to GM1's recapture (`Docs/Game-Plan.md`, "The game-screen references").
- **A5 The world's records** (a worker, L). *Owns:* `Game.Data/World/`'s records, the converter, `make-world-pack.sh`,
  `world.pak`, the checks across the data, the editor's kinds, layouts and fixtures. *Checked by:* every region, road
  point, zone, place and link equal to the old game's; each check broken once; a test mod that adds a region with a link
  and a kind of weather. **Done 2026-12-22.**
- **A6 The three new regions' drafts** (a worker, M, then the user). One document a region, with a drawn map on draft 6's
  coast: header texts, zones with levels, ground and speed, settlements, roads, climate row, outlines for GM9–GM11, the
  music brief, what shows from above, the harpy dungeon's kept place, the carriage's way through. *Checked by:* a script
  on the real map data (every place and road on land and inside the region, everything reachable, no old route changed
  but those the approved roads shorten, no name already in use), then the user's approval. **Done 2026-12-22** (GM4-48
  to GM4-50).
- **A7 Look samples** (the manager, M; shares Blender with GM3): a lowland with farmland, a coast, a mountain, Cinder
  Isle, one town, one forest. They answer GM4-32 to GM4-35 and settle the relief.
- **A8 The switch inside a fade-in, and sounds that are held, faded and stopped** (a worker, M). *After:* A2. *Owns:*
  `Soundtrack.cs`, `SoundEffects.cs`, `EffectPatch.cs`, the editor's Stop. *Checked by:* Chromium renders and unit
  tests. **Done 2026-12-22** (GM4-19).

### Wave B

- **B1 The continent's rules** (a worker, M): region, land, zones, speeds, carriage ground, nearest settlement. *After:*
  A1, A5. *Owns:* `Continent*.cs`, `Hypot`. *Checked by:* the oracle's grids. **Done 2026-12-23.**
- **B2 Routes, the carriage's planner, caravans** (a worker, L). *After:* B1. *Owns:* `WorldRoutes*.cs`. Always the
  fastest way (GM4-53; "The rules"). *Checked by:* every journey of the oracle, both ways, on foot and by carriage, at
  most as long as the oracle's and over allowed ground all the way; Dunecross, Miragehold and Amberpost to Nocturne Keep
  no longer than their ways back; the caravans' trips equal; the planning time measured in C#, now that a search has no
  limit of distance. **Done 2026-12-23.**
- **B3 The world in the save** (a worker, M): `world.state` and `save.game` version 3 with the seed. *After:* A5, B1.
  *Checked by:* the broken worlds; GM1–GM3's fixtures open; an older save draws a seed once; a reload shows the same
  weather. **Done 2026-12-24.**
- **B4 The 17 regions' ground exported** into sources (a worker, M). *After:* A5. *Owns:* the export script, the region
  sources. *Checked by:* the exported grids equal to `createWorld`'s finished ones; patterns, tones, banks, glow and
  lettering all there. **Done 2026-12-23.**
- **B5 The land that can grow, and the bake** (a worker, L). *After:* B1, B4. *Owns:* the land's script, the bake in the
  packer, the tiles' pack. *Checked by:* old cells unchanged; a trial region added in a test; `--check` byte for byte.
  **Done 2026-12-24.**
- **B6 Instances and culling, then the continent's ground** (a worker, L): G1, G2, G13, then G3. *After:* GM3's open
  step 18 branch (it changes `Renderer3D.cs`, the glTF importer and the Blender harness); the ground after B5's form.
  *Owns:* `Renderer3D.cs`, `mesh*.vert`, the new `Continent` part and its shaders, `make_terrain.py`, `render_scenes.py`.
- **B7 The window's pictures** (the manager or a worker, M): frame, compass, scale bar, names, marker, flag, route,
  gauntlets; the window's layout shown with them. *After:* A7. They answer GM4-40 to GM4-43.
- **B8 The window** (a worker, L): markup, texts, states, keys; the Map button stays disabled until D1. *After:* A4 and
  B3's form. *Owns:* `Screens/Map/`, `styles/map.css`. *Checked by:* the oracle's texts, the
  Chromium fixtures, both sets. **Done 2026-12-24.**
- **B9 Six pieces of music** (a worker, L, then the user by ear): two or three candidates a region theme. *After:* A6
  approved. *Owns:* `Assets/Audio/themes/`, `make-music-data.sh`. *Checked by:* the theme check, the level, renders of
  the old composer.
- **B10 The 20 climates as data** (a worker, S). **Done 2026-12-23 with A3** ("How it works", A3): the 20 climates, the
  weathers' numbers and the snow lines in the records, `make-climates.sh`, the shares held by a test at places more than
  30 km inside their region (GM4-P29). What C8 adds: a zone's name for a spell, once the three regions have zones.
  The battle's side of it: `Docs/Game/Combat.md`, step A7's seams (the battle's weather, `BattleRules.Weather`, the choice in
  Dev Mode's combat test); the 23 kinds' numbers in battle aren't in the records yet.

### Wave C

- **C1 Time, stepping, recovery, trips** (a worker, M), and `map-speed`'s cause. *After:* B2, B3.
  *Owns:* `WorldTime`, `WorldTravel`, `WorldClock`'s rules, `ShopRules.Spend`. *Checked by:* the oracle's clock,
  journeys and recovery.
- **C2 Camera, mouse, names and marks** over the stand-in (a worker, L). *After:* B7, B8. *Waits for* GM4-40 to GM4-42.
  *Owns:* `MapCamera`, `MapInput`, `MapOverlay`, `IMapView`. *Checked by:* the oracle, the flat-box fixtures; labels'
  cost measured.
- **C3 Water, shore, rivers, roads** (a worker, M): G4, G5. *After:* B6. *Waits for* GM4-37 (the water's movement).
- **C4 The map's look, the patterns, upright models** (C3's worker, M): G6, G7, G12. *After:* C3. *Waits for* GM4-32,
  GM4-33. The land's look by season with it (GM4-58; "The seasons on the land"): a palette and a snow cover by region and
  season as records, mixed by `Year.MixAt`, and what they cost to draw.
- **C5 Parchment and the layer over the ground** (the same or a second worker, M): G8, G9, G14, for fog, clouds, banks
  and fronts together. *After:* B6. *Waits for* GM4-38.
- **C6 Models by hand** (the manager, L, then the user in batches): trees, two settlements, three sites, boat, wagon,
  landmarks. *After:* A7. *Waits for* GM4-32 to GM4-35; the towns take their region's stone and tile
  (GM4-39).
- **C7 The scripted families, and every family into the repo** (a worker, L). *After:* C6's first batch. *Waits for*
  GM4-35. The crowns' colours follow the season (GM4-58), by the instance or the palette, not by models made four times.
  *Owns:* `Tools/Models/map-*`, the models' pack. *Checked by:* sheets against Blender, `check` byte for byte.
- **C8 The new regions' records and roads** (a worker, M). *After:* A6 approved, B2, B5. *Checked by:* A5's checks;
  A6's rules as a test ("How it works", A6: which, and which two are easy to get wrong); no journey by road between old
  places changed but those the delta's road shortens; across country none slower but where it crosses the new ground.
- **C9 The map's and the weather's sounds** (a worker, M, then the user by ear). *After:* A8. *Owns:*
  `Assets/Audio/effects/`. *Done 2026-12-24:* "How it works", C9.

### Wave D

- **D1 The running clock and travel** in the window and on the sheet (a worker, M). *After:* C1, C2 and GM3's step 20 (it
  changes the sheet). The header and the sheet show the day of the season (GM4-63), from
  `WeatherRules.Year.DateAt` and the season's `name`: "Summer 12 · 08:00", from the second year on "Summer 12, Year 2 ·
  08:00". *Owns:* the clock in the game, the sheet's clock, the pace of saving, the Map button. *Checked by:* tests that
  drive it by hand: hidden, battle, speeds, saves.
- **D2 Boat, the caravan's list, the carriage's switch** (a worker, M). *After:* D1. *Checked by:* the old checks' rules
  ("The old checks"). Since GM4-138 (2026-12-25) also Seabridge's bay ("How it works", "D2").
- **D3 Which theme plays, the settings' line, the audio warm-up** (a worker, S). *After:* A2, A8, B3. The start
  screen gets a title theme of its own (GM4-45), calm, then grand (GM4-59): two or three drafts are made first, with B9's
  pieces, and the user hears them and chooses.
  *Also:* the mix with the effects over the new themes measured again (GM4-102).
- **D4 Where trees, rocks and ruins stand** (a worker, M): scatter rules and placements. *After:* B5, C7. *Waits for*
  GM4-35. *Checked by:* counts by region and by view against "The old map's picture".
- **D5 The real 3D map in the window** (a worker, L): parchment lifting, the wash, lit windows, loading in the
  background, the route: G10, G11. *After:* C2 to C5, D4. *Waits for* GM4-34, GM4-36, GM4-37, GM4-43. *Owns:*
  `IMapView`'s real side. *Checked by:* the marks against the models' places, pixels at chosen hours, frame times, the
  tiles' loading time.
- **D6 Weather in travel, the header and the arrival time** (a worker, S). *After:* D1. The slowdowns are the records' (GM4-23); the sheet shows the weather beside the time (GM4-47), next to the date
  of D1. *Checked by:* old times unchanged under Clear; the same trip at any frame rate; each factor on and off
  the roads; boat and caravan untouched.
- **D7 The fronts on the map** (a worker, M). *After:* A3, C5, D5. *Waits for* GM4-44. *Checked by:* fronts at the right
  place and size at two zooms; an empty sky changes no pixel.
- **D8 Falling rain, snow and sand; the ground's tint** (a worker, M). *After:* A3; the tint after C4. *Checked by:* the
  same picture at the same time from any start; the cost of thousands of particles.
- **D9 The three new regions' land** (the manager and a worker, L, then the user). *After:* C8, D4. *Checked by:* the
  bake's checks, borders without steps, the user.
- **D10 The user approves the whole continent** against draft 6 (W26) (S). *After:* D5, D9.
- **D11 Dev Mode's map tools** (a worker, S; GM4-46: yes). Own the carriage, open every region and caravan,
  set the hour, the season and its day (both only move the hero's minute, so nothing new is saved) and the weather (an
  override laid over the hero's place). *After:* D2, D6.

### Wave E

- **E1 The looks of the 23 events** (the manager and a worker, L, then the user), in four batches: rain; snow and wind;
  sand and ash; magic and night. *After:* D7, D8. *Waits for* GM4-44.
- **E2 The sounds wired** (a worker, S), with the numbers of "The sounds". *After:* C9, D2, D6. *Checked by:* when each plays; the mix
  measured again (GM4-102).
- **E3 The cost on a weak card, and the repairs it asks for** (a worker, M). *After:* D5, D9, E1. *Checked by:* frame
  times on the PC, lavapipe and one weak GPU; the packs' loading and the start-up.
- **E4 End to end** (a worker, M), and the table of old checks complete. *After:* all before, and GM3's own end-to-end
  step. The flow gains: the Map button and M; the first region's theme started, in place of "no run starts a theme"
  (`Tools/Packaging/end_to_end.py`); a numbered destination; travel to Briarfield (39 km, 4.6 real seconds at 2×); the
  clock moved; the map closed and travel paused; quit and continued with place, time and way kept; a border crossed
  (Alderkeep to Greenwatch, 14 s at 2×) with the crossfade logged; a boat trip skipped. `--do` clicks an element's
  middle only and has no step that waits for a log line, so the flow travels by the numbered buttons and needs that step
  added.
- **E5 The close** (the manager and the merge worker, S): the hand checks on Linux and Windows, package listings,
  `make-data-pack.sh`, credits, docs, the tick in the plan. Then GM4 stops for the user's go.

### Files that take turns

- The ground's shaders: B6, then C3, C4 and C5 one after another, or two workers with a clear split.
- `save.game`: one branch at a time. `StatFickGame.cs` and `SheetScreen.cs`: GM3's step 20, then B8, D1.
- `render_scenes.py`, `make_models.py`, `compose_glow.py`, `ReferenceLimits.cs`, `Renderer3D.cs`, `Model.cs`,
  `ModelData.cs`, `GltfImport.cs` and the package listings: after GM3's open step 18 branch.
- `data.pak`: the merge worker runs `make-data-pack.sh` after every merge that changes a pack, GM3's and GM4's alike.
- Blender: one run at a time on the PC, shared with GM3's art; look samples first, since C4 and C6 wait for them.

### What the user approves, beside the questions

The three drafts (A6; approved 2026-12-22), the look samples (A7), the window's pictures (B7), the music (B9), the models
in batches (C6), the sounds (C9), the new land (D9), the continent against draft 6 (D10), the weather's looks (E1).

## The old checks

Every check of the old test client that touches the map, travel, the weather, the clock or the music's region switch, by
its function, with the step that takes its rule over or the reason none does. Read on 2026-12-22 in all 49 `*-browser.js`
files of `old-game/test-client/tests/` and in `old-game/test-client/smoke.cjs`. E4 shows that nothing here is left open.

**Reasons used below.** *Later:* the rule belongs to another milestone, named. *Old saves:* it checks saves the port
never imports. *Ended:* a decision removed what it checks.

### The map's own checks

| File and function | What it holds | Step or reason |
| --- | --- | --- |
| `map-browser.js` `runMapChecks` | the window, header, zone pill, removed controls | B8 |
| | a new game at 08:00 in Alderkeep; save and load, a malformed world | B3 |
| | zones at given spots, the road's edge between 1138 and 1139, river, speeds | B1 |
| | the zones' level bands | A5 |
| | hourly recovery, midnight, light, arrival without overshoot, kilometres counted | C1 |
| | fit, zoom, a click that starts travel | C2 (`MapCameraTests`, `MapMouseTests`) |
| | pausing; closing pauses; a load keeps a paused journey | D1 |
| | the level icon and Dev Mode's EXP | done in GM2 |
| | encounters; daily skills; rest and camp; a battle stopping the clock; the guild | *later:* GM10; GM8; GM6; GM5 (the refusal is C1's); GM11 |
| | an old skill cooldown carried over | *old saves* |
| `map-browser.js` `runForcedEncounterChecks` | Force encounter | *later:* GM10 |
| `map-browser.js` `runForcedRematchChecks` | rematches met on the map | *later:* GM11, GM14 |
| `map-rework-browser.js` `checkContinentLayout` | origins, links, land, roads on land | A5, B1, B5; its empty regions *ended* (GP-9), their content C8 |
| `map-rework-browser.js` `checkContinentRoutes` | ways across borders, off the roads only through entered regions | B2 |
| `map-rework-browser.js` `checkContinentSaves` | a new game's start; a hero in water moved to land; a saved way kept, or planned again if it can't be walked | B3, D1 |
| | the parchment follows the regions entered | C5 |
| | everything open for saves from before task 8 (W15) | *old saves* |
| | uncharted land's header and music (W28, W29) | *ended* (GP-9) |
| | guild information across regions | *later:* GM11 |
| `map-rework-browser.js` `checkRegionCrossfade` | 4 seconds between regions, the short switch for battles | A2, D3 |
| `map-rework-browser.js` `checkBoatTrip` | 756 minutes, once; skipping; the picture's length | C1, D2 |
| `map-rework-browser.js` `checkMountainAtmosphere` | the height by place; fog and clouds as you climb; the clear circle | A5, C5 |
| `map-rework-browser.js` `checkCaravan` | who may travel where, km, fare, time, the list | B2, C1, D2 |
| `map-rework-browser.js` `checkCarriage` | speeds, ground, planning, parking, switching itself off | B1, B2, D2; buying it *later:* GM6 |
| `map-rework-browser.js` `checkContinentPainting` | owners, wandering border, roads keep their region's picture | B5 |
| | coast and links drawn | C3 |
| | parchment over unentered regions | C5 |
| `map-speed-browser.js` `runMapSpeedChecks` | the speed saved | B3 |
| | four buttons under the clock, Shift+1 to 4 on any layout, the narrow window | B8 |
| | the four rates travelling and idle, whole minutes, a change in mid-journey, the sheet's clock; driven by hand in the port; its flaky timing's cause | C1, D1 |
| | the boat's time fixed at any speed | D2 |
| | rest and camp; the encounter and the battle that lock it | *later:* GM6; GM10, GM5 |
| `coast-island-browser.js` `runCoastIslandChecks` | level ranges, towns, exits | A5 |
| | the sea can't be crossed on foot | B2 |
| | the boat both ways, 756 minutes each | D2 |
| | each region's theme | D3 |
| | encounters; the town guild | *later:* GM10; GM11 |
| `adventure-improvements-browser.js` `runMapImprovementChecks` | every shortcut, disabled and hidden buttons, M, Ctrl, repeats, fields. It fails in the old game: it presses S for the Spell Shop task 3 removed | B8 |
| | marks that keep their target while the clock draws; plus, zero | C2 (`MapOverlayTests`); B8 (the keys) |
| | Space, X, the number keys | D1 |
| | V, the boat | D2 |
| | quest markers; shops, rest, camp; encounters | *later:* GM11; GM6; GM10 |
| | Enter and Backspace at a border | *ended* (W23) |
| `smoke.cjs` `run` | the map opens | B8, E4 |
| | the clock saved and kept over a restart | B3 |
| | Force encounter | *later:* GM10 |

### Places and zones in other files

| File and function | What it holds | Step or reason |
| --- | --- | --- |
| `new-areas-browser.js` `checkRiftZone` | the Rift's ellipse, only open mire taken, 3 km/h, Levels 45–55, the marsh 35–55 | A5, B1; its encounter chance GM10, quest levels GM11 |
| `new-areas-browser.js` `checkRiftMap` | the Rift's name inside it; dark red-violet ground, no pools or scrub; the panel's texts | A5, C2; C4, C6; B8 |
| `new-areas-browser.js` `checkRiftEncounters`, `checkRiftEnemies`, `checkRiftLooks`, `checkRiftDarkStrikes`, `checkRiftGuild` | the Rift's fights and hunts | *later:* GM10, GM9, GM9, GM5 and GM9, GM11 |
| `shop-rework-browser.js` `checkInstituteOfMagic` | the island in the lake, the bridge, no other way over the water | A5, B1; its model and bridge C6; its button and window *later:* GM7 |
| `shop-rework-browser.js` `checkHearthHome` | the site at the road's end, safe | A5, B1; the rest *later:* GM13 |
| `shop-rework-browser.js` `checkShopsAndTailor`, `checkDoctorsOrdersHealing`, `checkDoctorsOrdersSources`, `checkNewTraps`, `checkReforgeRules` | they only stand the hero in a town | *later:* GM6, GM5 |
| `shop-rework-browser.js` `checkOrnnInOldSaves` | | *old saves* |
| `shop-rework-browser.js` `checkOrnnInGuildInformation` | opens the guild from the map | *later:* GM11, GM13 |
| `music-browser.js` `runMusicChecks` | the theme by region, the volume kept over a change, the settings' line | D3 |
| | the settings over an open map | B8 |
| | the volume and the settings window | done in GM1 |
| | battle and boss music | *later:* GM5, GM13, GM14 |
| | the old mute setting carried over | *old saves* |

### The guild, companions, shops and classes

They use the map or the clock as a means. GM4 gives them the zones, the events and the marks' places.

| File and function | Why it touches GM4 | Step or reason |
| --- | --- | --- |
| `guild-rework-browser.js` `runGuildBoardChecks` | a new day brings a new board | the day's event C1; the board GM11 |
| `guild-rework-browser.js` `runGuildHuntChecks`, `runGuildCullChecks`, `runGuildDeliverChecks`, `runGuildSearchChecks`, `runGuildEscortChecks`, `runGuildTravelChecks`, `runGuildMarkerChecks`, `runGuildQuestCardChecks`, `runGuildSaveChecks`, `runGuildReworkChecks` | goals and markers in zones, travel minutes, the J key | *later:* GM11 |
| `guild-rework-browser.js` `runGuildQuestLimitChecks`, `runGuildRewardChecks`, `runGuildCounterChecks`, `runGuildInteriorChecks`, `runGuildRecruitChecks`, `runGuildClassInformationChecks` | they stand the hero in a town; quests and recruits take their level from the region's range | *later:* GM11 (the ranges A5) |
| `guild-browser.js` `runGuildChecks` | a marker's click sets the destination; days counted | *later:* GM11 |
| `guild-rematches-browser.js` `runGuildRematchChecks` | rematches cleared on a region change, the boat included | the event C1; the rest GM11 |
| `guild-information-browser.js` `runGuildInformationChecks`, `runGuildInformationDetailChecks`; `regional-guild-browser.js` `runRegionalGuildChecks` | opened from the map in several regions | *later:* GM11 |
| `adventure-improvements-browser.js` `runCompanionImportChecks`, `runGreatHuntRewardChecks`, `runCombatRewardChecks`, `runAdventureImprovementsChecks` | the world is set up; the last only runs the others | *later:* GM11, GM11, GM5, none |
| `companions-browser.js` `runCompanionChecks`; `settings-companions-browser.js` `runSettingsCompanionChecks`; `companion-class-features-browser.js` `runCompanionClassFeatureChecks` | an hour passes while their windows are open | the hour's event C1; companions GM11 |
| `potion-rework-browser.js` `checkApothecaryShop`, `checkRecipeOffers` | the O key; the 6-hour stock | the event C1; the rest GM6 |
| `potion-rework-browser.js` `checkForaging`, `checkCollectQuests` | zones, an hour a search | *later:* GM10, GM11 |
| `potion-rework-browser.js` `checkAlchemyContent` | every zone of the forage tables is a zone of its region | *later:* GM10 (the zones' ids A5) |
| `shop-browser.js` `runShopChecks`; `bloody-mary-browser.js` `runBloodyMaryChecks` | buttons in settlements, rest, the 6-hour stock | the event C1; the rest GM6 |
| `new-masterworks-browser.js` `checkSparklingChance`, `checkSparklingEnemies`, `checkSparklingEncounterScreen`, `checkTreasureSeeker` | travel encounters | *later:* GM10; the last GM11 |
| `newc-browser.js` `runNewClassChecks` | the surveyor's outlines, guild classes | *later:* GM8, GM11 |

### Bosses

They stand the hero in a region, and some check that a hunt's marker lies in its zone (B1's `zoneAt` serves them). The
rules are *later*.

| File and function | Milestone |
| --- | --- |
| `anatemis-browser.js` `runAnatemisChecks`, `runAnatemisReworkChecks`; `zik-lun-browser.js` `runZikLunChecks`; `nygheir-browser.js` `runNygheirChecks`; `juila-browser.js` `runJuilaChecks`; `gaian-boss-browser.js` `runGaianBossChecks`, `runGaianReworkChecks`; `cinder-bosses-browser.js` `runCinderBossChecks`, `runUrMatChecks`; `coast-lich-bosses-browser.js` `runCoastLichBossChecks`, `runDeepSeaKingChecks` | GM14 |
| `saffron-boss-browser.js` `runSaffronBossChecks`, `runSaffronReworkChecks`; `coast-lich-bosses-browser.js` `runOolChecks` | GM16 (Saffron and Ool move to dungeons, DG33) |
| `cinder-bosses-browser.js` `runOrnnChecks`; `talos-boss-browser.js` `runTalosBossChecks`, `runTankinaChecks`; `talos-edge-browser.js` `runTalosEdgeChecks`; `talos-cinematic-browser.js` `previewTalosCinematic` | GM13; the Church as a place on the map A5, C2, C6 |

### No rule of GM4's inside

- They only switch the idle clock off or use a constant: `combat-lifecycle-browser.js` `runLifecycleMeasurements`,
  `runLifecycleChecks`; `limitless-browser.js` `checkVictoryScreenAtCap`; `artifact-rework-browser.js`
  `checkArtifactsInOldSaves`, `checkArtifactCatalogue`.
- The other checks of files named above stand the hero in a town at most: `artifact-rework-browser.js`
  `checkArtifactWeaponHits`, `checkArtifactDamageAndDefense`, `checkArtifactTurnsAndBattleStart`,
  `checkArtifactSpellsAndHealing`, `checkArtifactFallsAndRewards`, `checkArtifactStrikes`, `checkArtifactSheetEffects`,
  `checkArtifactDrops`, `checkArtifactLooks`; `limitless-browser.js` `checkExoticForging`, `checkFletcher`,
  `checkToughOut`, `checkWingedHussar`, `checkConnectedBalancer`, `checkExoticDrops`, `checkLimitlessLooks`,
  `checkLimitlessUnlock`, `checkLimitlessLevels`, `checkEnemyScaling`, `checkMasterworkDropsDoubled`,
  `checkBossStrikeLimit`, `checkCompanionGear`; `new-masterworks-browser.js` `checkSparklingRewards`, `checkMoneyshot`,
  `checkLament`, `checkNobleHero`, `checkHexbaneCoat`, `checkShadowCrystal`; `potion-rework-browser.js` `checkBrewing`,
  `checkPotionsInBattle`, `checkPoisons`, `checkAssimilator`, `checkIngredientDrops`, `checkAlchemyClasses`,
  `checkAlchemySaves`.
- A word in common only: `artifact-rework-browser.js` `checkMasterworkArtifacts` (an item named "Arrowtip Rain");
  `enemy-healing-browser.js`.
- Tools that render music, no checks: `talos-music-export-browser.js` `exportTalosBossMusic`,
  `cinder-music-export-browser.js` `exportCinderBossMusic`.
- No word of the map, travel, weather, clock or region music: `anatemis-drops`, `cinder-cinematic`, `class-revisions`,
  `critical`, `jiruan-rework`, `masterwork-elementals`, `masterwork-rarity`, `new-races`, `party-loot`, `small-changes`
  and `trap` (each `-browser.js`).

## Not verified by anyone

- Every speed in C# and every cost on a weak card. The rendering costs are arithmetic or from one fast card.
- That shading in two tones shows anything on land this flat, and that models can stand upright under a camera from above
  in every pass (ink, edges, shadows). A7 and C4 show it.
- That dusk's warmth, a sine, is the old one to the last bit, as the ground's rules (B1; `Hypot` is held to Chromium
  152's own V8) and a given way's minutes (B2) are. That Node's V8 and Chromium 152's agree on every other number used
  here.
- How land grown past today's coast looks at the seam. Nothing was tried.
- Weather names flashing by in the header at double speed: every change of a 3-hour weather is 5 seconds of travel, and
  every step on a weather's way in and out is a change (at a standing place 7.8 a day; half of the stretches are under
  an hour, 16 % under 10 minutes). The header may have to hold a name for a moment (D6); the rules must not.
- The weather's digest on Windows and on an ARM processor: so far the same on the PC (x64, Linux) with and without the
  processor's vector instructions, and with the compiler's optimizing on and off.
- Faults 6 to 8 of the old window: read in the code, not run.
- That four regions' packed sizes stand for all twenty; the tiles' loading time; the size of the models' pack.
- That a vertex shader may read 16-bit height textures on every target GPU.
- Whether soft puffs pass for clouds, what thousands of particles cost, what saving every 0.7 s costs as the save grows.
- Windows' cursor sizes, and text that may shimmer when names move by parts of a pixel.
- The new regions' names against other games.

## How it works

Each step writes its entry when it is done: what was built and where, what differs from the design above and why, the
measured numbers, what the tests cover, what later steps need to know.

### A1: the world's oracle

Done 2026-12-22. The old world's rules are measured on the old game's own code and committed as results the port's rules
are held to, and the old world itself is frozen beside them. No rule of the port yet: B1, B2, B3 and C1 write theirs
against these.

**The modules** (`Tools/OldGameOracle/modules/world-*.cjs`, run by `Tools/Scripts/make-old-game-references.sh`; each
one's head says what its cases hold; the results in `Tests/Statventure.Game.Tests/Reference/old-game/`):

| Module | Cases | Size | What |
| --- | --- | --- | --- |
| `world-regions` | 36 | 138 KB | the old world frozen: the constants with both orders of the regions, the 20 regions whole, the 15 links |
| `world-land` | 318 | 339 KB | the land frozen (the old file's own bytes, 260 KB of it); digests of the stamped land, whole and by row; region and passability every 64 C (270 × 290 points); 276 points on and beside ties between regions; 265 at the shore, past the grid and round Mirrormere's lake |
| `world-zones` | 75 | 195 KB | terrain, zone, speed and carriage ground at 143,420 points; 4,652 points on either side of the lines between zones; each of the 160 kinds of ground with 11 travel bonuses; round every settlement and site |
| `world-routes` | 1,245 | 480 KB | the road graph (1,844 nodes, 1,904 edges); the 870 ordered pairs of places, five ways each; 300 routes in open country; 35 named edges; 33 routes with every point; straight lines |
| `world-caravans` | 152 | 34 KB | the 110 trips and 5 that are none, 21 lists, 16 payments |
| `world-clock` | 143 | 22 KB | every minute of a day, moments at the edges and out of range, real time at each speed |
| `world-steps` | 80 | 148 KB | 80 journeys, 1,036 states |
| `world-correction` | 116 | 62 KB | saved worlds, sound and broken |
| `world-hero-clock` | 149 | 99 KB | in the headless client: 110 passings of time (recovery, a new day, refusals), 15 journeys as they are loaded, the caravan's list and trips, the boat |

2,314 cases, 1.52 MB: more than the 1.2 MB planned, for the frozen land. They take about 100 s to make, nearly all of it
`world-routes`, and give the same bytes on every run.

**The forms that keep them small** (`shared/world-cases.cjs` writes them, `World/WorldOracle.cs` reads them): run-length
texts for grids (`a12b`), a legend with a letter a point for zones, and for a route's points the first 16 hex digits of
the SHA-256 of their doubles (the same digest is the same doubles; the 33 whole routes show where one differs). The old
answers are never rounded.

**The frozen world in C#:** the game's tests' `World/OldWorld.cs` reads the regions, links, constants and land into plain
records, without the game's own data (`Region.Raw` is the old object whole, for A5's comparison). In the old game a
zone's place, speed and carriage ground are code by region id; `shared/world-zones.cjs` writes them down as data, and
every run of `world-regions` compares that data with the old code at 320,722 points and stops at one difference (shown
with an ellipse a unit wider, a speed off by 1 and two zones in the other order). `WorldOracle` gives the grids back
point by point (`Grids`, `Lines`, `Territory`) and a route's measures as one value (`Route`).

**What the next steps need to know:**

- **Two orders of the regions** (B1, B2). `Constants.Order` numbers the road graph and the links; `Constants.TieOrder`
  settles a point as near to two regions, and there the Sunward Coast and Cinder Isle come before the Verdant Reach.
- **The planned routes are upper bounds** (B2, GM4-53): a way the port plans takes at most the oracle's minutes on the
  same land with the same regions entered, and every step of it is allowed. The points and digests of `places`, `wild`,
  `edge` and `whole` say what the old planner did, not what the port must do. Held equal are the minutes of a way that is
  given (`straight`, and a whole route's), the road graph and the caravans' trips.
- **The carriage has two answers:** `carriageAsOldGame`, for the record, and `carriageRepaired`, the old planner with
  the bound of fault 1, never the slower one and so the bound to hold the port to. The old answer is slower on 258 of
  the 552 ordered pairs a carriage can drive, on 199 by more than 5 %.
- **On foot** (`foot`, `footEnds`) only Nocturne Keep shows fault 9 clearly between the 30 places, on the three ways
  named there. Between all others the ways there and back are within 5 %.
- **The old planner remembers an edge's minutes** by the direction it met first, so an answer could depend on what was
  planned before. The oracle starts every search from an empty table; time an edge in the direction of travel. Between
  the 30 places, in five modes, it made no difference.
- **Exactly on a straight line between two zones** the old code mixes < and ≤, the records include their edges
  everywhere. One point of the oracle is on such a line, the middle of the Crimson Divide's map ("B1" below names the
  lines).
- **A hero saved in the water** (B3) is put on the first ground on rings of 10 to 1,200 C, by `Math.cos` and `Math.sin`:
  about 30 cases of `world-correction` carry those doubles. .NET may differ from V8 in the last bit there: compare them
  within 1e-9.
- **Time** (C1): each full hour crossed gives a twentieth of the maximum, at least 1, of HP and Mana; a race that can't
  be healed gets Mana only; no time passes in a battle. A trip's hours count the same; a trip adds no kilometres and sets
  the minutes since the last encounter roll to 0.
- The ways `world-steps` walks are given, written with two decimals, so its results don't depend on a planner.

**Not covered, on purpose:** resting and camping (GM6), encounter rolls and `nearRiver` (GM10), the guild and the planner
inside one region (GM11), the map loop's own real-time frames (its condition for the carriage on rough ground is
covered), saves from before the continent (never imported), the drawn borders and the mountain's height (`cover`,
`altitudeAt`: B1 adds a case if its fog needs one). Every other branch of the ported rules in `world-engine.js` and
`continent-engine.js` is run by a case, but for the defaults of fields every region has (measured with V8's coverage).

**Tests** (game, 26 new): `OldWorldTests` (the order and the count of everything, values looked up by hand in the old
source, links whose exits lead to each other, the land cell by cell) and `WorldOracleTests` (the cases of every part
counted, each form, results that say the same thing twice held against each other). 45 mutations of the two readers, all
killed; one, a line's points read against the wrong letters, only after a test was added for it. The full runs' counts
follow (A1-COUNTS).

### A2: the region crossfade

`Music.Play(themeId, crossfade)` and `Music.PlayAt(time, themeId, crossfade)`: with a length above 0 the theme playing
plays on in its own score while it fades out over it, and the new one fades in over the same (music.js's 4 s at a border,
W14). Built as designed ("The music").
- **Several changes:** borders crossed in a row fade side by side, each theme to its own end. A battle's plain switch ends
  only the newer theme and leaves the older fading. `Stop` ends them all.
- **For step D3:** with nothing playing a crossfade is a plain start, so the game may ask for 4 s at every change of
  region. The log says "[Audio] theme verdant-reach started, crossing over in 4 s"; the end-to-end flow's check that no run
  starts a theme still reads it, and E4 changes that check.
- **Measured first:** the old game's music cuts too when it changes inside a fade, but only at about 1 in 14 quanta, by a
  rounding, and the port cut at the same ones until A8.
- **Two themes at once:** mean 0.33 ms a quantum, 99.9th percentile 3.0 ms of the 2.67 ms it lasts, at most 9.2 ms behind
  real time of about 21 ms queued (the audio thread's own processor time; a run on a quiet PC is still to come).

`Docs/Audio.md`, "The region crossfade", has the rest: the rules, the check against music.js itself, the numbers.

### A3: the weather's rules

Done 2026-12-22, and its second part, A3b (real climates, the seasons, random lengths, drifting fog, the easing in the
middle of a step), 2026-12-23 on A5's records. It holds B10's work too. `Game/Statventure.Game.Data/World/Weather/`, no
drawing and no saved state. Its tests: `Tests/Statventure.Game.Tests/World/Weather/`.

A cloud session built A3 as well on 2026-12-23 (the branch `claude/eloquent-planck-snimdz`), without the user's answers
GM4-19 to GM4-63. This one stays, because it holds them. The other was read and its tests were run on these rules; what is
its own below says so.

**What is there.**
- `WeatherRules` is made once from plain inputs (`WeatherInputs.cs`) and then answers from any thread:
  - `WeatherAt(seed, place, minute, overrides)`: the kind (never null; the clear sky is a kind), how far into its step it
    is (0–1, 1 from the step's middle on) and where it comes from (front, standing, spell, rule, override, none).
  - `FrontsAt(seed, minute, into)`: every front alive with its kind, region, middle, radius, strength and speed;
    `Reach(step)` gives the ring where each step begins. These are the clouds as they drift. What a climate, the height or
    a border makes of them only `WeatherAt` knows.
  - `Year`: `DateAt(minute)` gives the season, its day from 1 and the year from 1; `MixAt(minute)` the two seasons mixed
    and how much of the second. The land's look asks the same (C4, C7).
  - `Slowdown(kind, onRoad)` and `Chain(kind)`.
- `WeatherRecords.Rules(world)` makes them from A5's records, field by field; `WeatherWorld` answers the region, the way
  to a border, the height and the depth in a zone from the regions' records. A place at sea counts to the nearest region
  (B1 knows land).
- `SplitMix64` in the data library is the hash (GM4-P8), `GameRandom` calls it with its numbers unchanged: both taken from
  the cloud session's work. `WeatherHash` beside the rules makes the keys from names.
- No kind, region or season is named in the code; a test adds each.

**How it eases.** A weather is a spot on the tree of the kinds' easing. Step n of a chain has its middle at the depth n and
holds the depths from n − ½ to n + ½; the last ends at its middle; up to ½ the sky is clear. Two chains part in the middle
of the last step they share. That is the cloud session's idea: before, they parted at a step's end, and Light Rain could
turn into Snowfall with no cloud between.
- *A front's* depth is ½ + steps × strength × (1 − (distance ÷ radius)²) × 1.25, held to its steps: at full strength the
  heaviest of five steps fills 0.6 of the radius. It gathers over the first fifth of its life, holds to two fifths, then
  fades. Past its radius it is there a little longer, too faint to show, so that nothing else changes at once at its edge. It
  is born so far upwind that it lies where it was drawn at 0.35 of its life. A source's cloud is born at its place and
  spreads as it gathers.
- *Letting in* takes steps off, not strength: at 0.5 a storm of four steps comes over two steps lighter. As a factor it
  left full Overcast behind (the Saffron Expanse 40 % against 4). What is cut off and too faint to show goes five times as
  fast, or a cloud that never shows would keep the clear sky's weather away.
- *The ground:* each step is what the height makes of it, and where the climate doesn't have that, what it is elsewhere
  (`elsewhere`: snow is rain), else the same of the next step down. A front keeps the snow line of the minute it was born in.
- *Which shows:* the higher rank, whether front, standing weather or spell. A kind always ranks above what it eases to.
  Every weather over a place is held down by each other of a different chain, the more the smaller its lead over it, to
  where the two chains part when neither leads. So one eases down before the other comes up, and nothing jumps where two
  trade places under a third.
- *What needs a clear sky* (Frost, Drought, the night's skies) fades while something else comes near to showing, and is
  gone before that shows.
- *A spell* gathers in an hour and a half and fades in as much, a short one in a third of its hours. In parts of its
  life, as a front does it, Fog filled as much of the marsh as two thirds of its Miasma (6 to 9 % of the time against 0
  to 3). In a zone it comes up a step in every 2 km from the zone's edge.
- *Standing weather* goes smoothly between values drawn every so many hours, made even again by its exact distribution:
  each step holds its share at every moment. Its shares may not leave out a step.
- *The fixed rule* raises the weather a quarter into its lightest step and holds it to the heaviest. The night's steps come
  over the first 30 minutes of the night and go over its last 30.

**The seasons.** The numbers of two seasons mix over 10 days. A front's number is mixed at the start of its 6-hour stretch,
its snow line at its birth. A spell's chance is that of the day it begins on, so a drought can run on into the next season.
Standing weather has no season.

**The lengths.** A front's hours are drawn as the mean of two draws between least and most, with the usual in the middle and
the long ones ever rarer. From them and its size follows its speed; what would have to go faster than its kind may is
smaller instead.

**The borders.** Each region within 30 km gives its own answer for the place, and the place has their mean along the easing,
each counted by the third power of its nearness: with its nearness alone, the clear step between two chains filled most of
the 30 km. The mean is the same on both sides of a border. A region with a fixed rule keeps its answer to its very edge
(WX15), and its open neighbours come up to it; two with a rule side by side blend with each other. The whole mean and the
ruled neighbours are the cloud session's; before, the two sides of a border could be a step apart.

**What is certain.** At a place no step is left out as time passes, whatever fronts, spells and regions meet; the two sides
of a border have the same weather. The sharp edges left: the snow line, for one who climbs over it, and an override's.
Worlds whose regions overlap can jump inside the overlap; A5's checks refuse them. *Rare:* steps gone through in under a
minute, so that two questions a minute apart miss one: about 1 in 1,000 changes.

**The climates** (B10's work). `Assets/World/world/climates/` holds all 20, the three regions' without content too,
since weather drifts over them. `Tools/ClimateFit/shares.json` is the decided table; `Tools/Scripts/make-climates.sh`
finds the numbers (30 rounds, two minutes, 400 MB) and writes only numbers; `--check` prints what comes out beside the
table. Where one share keeps another out, the table's `aims` say what the fit goes for in its place, never outside the
tolerance (a test holds them to it), and `closed` names what a region lets none of in. A climate's `fronts` lists every
step of a chain, with 0 for what only passes. The fog's places, 24 for each region that has a shore and 40 in the marsh,
each with its wind inland, are data worked out once from the land's picture.

**Measured** on the game's records:

- *Changes* at a standing place, a year each of five seeds at three places a region: 7.8 a day on average, from 2.2 on the
  Bloodstone Coast to 21 in the Jungle. Half the stretches last under an hour, 16 % under 10 minutes: they are the steps on
  the way in and out. The longest of one weather is 11 days, in the Deep Desert.
- *Two places 5 km apart* that are two steps or more from each other, of 2.4 million pairs, without the blend and with
  it: inside a region 0.12 % and 0.09 %, over a border 7.6 % and 0.05 %, over Stormwake's 86 % and 0.
- *What the blend moves:* a weather's share of a whole region by 0.3 points on average, of its outermost 12 km by 0.7. Most
  beside Stormwake's lasting rain: the Mirrormere Basin has Light Rain 12.5 % of the time in place of 7.2, on that edge
  21 in place of 6.3; the Verdant Reach 17.8 in place of 13.2. The decided shares hold further inside (GM4-P29).
- *Fronts alive* over the whole continent: 28 on average.
- *From the cloud session, still true:* a blend of 15 km leaves many jumps (on its made-up world, points 5 km apart and
  two steps or more between them: 1.4 % over a border and 15 % at a ruled one's, against 0.35 and 0.56 with 30 km and
  9.2 and 98 without); 45 km brings little more. The regions lie 18 to 22 km apart, so most of the 30 km falls into the
  gaps. Every step on the way in and out shows, and each is a change of the header: names can flash by at double speed.
- Cost (C#, Release, the PC): 0.43 µs a question far from borders and 0.55 near one, over many places and days; the
  whole list of fronts 1.0 µs; the first question of a new seed 30 to 75 µs; the rules made from the records in about 40
  ms. No garbage, but when a new stretch of six hours is first worked out.

**The tests** (93 tests): the hash against its published outputs; every rule above on a made-up world of eight regions and 18
kinds; the same weather in any order, anew and from eight threads; a region added, a weather added; the easing followed
down to about a thousandth of a second wherever two answers lie more than a step apart; both sides of borders and corners;
nothing jumps in 200 worlds made at random (the way of asking is the cloud session's `NothingJumpsInAnyWorld`); mistakes in
the data named; a digest of 108,000 answers and their fronts from the minutes 0, 10⁶ and 10⁹ on. `WeatherRecordsTests` hold
the records' way into the rules, `ClimateTests` the game's own climates: every share within GM4-P25 but the two weathers
named under "Climates", the decided lengths, slowdowns, the Hills' thunder, the fog's hours, no step left out in a year
nor over a border. 281 deliberate breaks: 279 found, and two that change no answer (they only save work).

**The cloud session's tests on these rules.** Its 65 were run through an adapter. At first 43 failed, and they found real
faults, all repaired: Light Rain directly beside Snowfall, a starry sky beside clouds, borders that jumped by up to a step,
a jump at a zone's edge and at the night's step of a rule, a jump where two weathers handed over under a third, and an answer
that hung on which of two names a shared step had. Now both tests that no step is skipped pass, and 38 fail for differences
of design: digests, other blend widths, other shapes of strength, the order of the list in place of the rank, spells over the
sea.
- *Taken over:* the parting in the middle of a step, the whole mean over borders, the clear sky giving way, ruled neighbours
  blending, zones and night steps that ease, the test of random worlds, `SplitMix64` in the data library, the measurements
  above.
- *Left:* the stronger front showing instead of the higher rank (rain and a gale of like strength would leave a clear sky
  between them; by rank one of them shows); its fronts' edges and rings, since the lengths here fix how long the
  heaviest step stays; its checks (`WeatherChecks`), since A5's records have theirs; one entry a kind, since a region
  here has two kinds of fog; its digests, which hold its own numbers.

**For later steps.**
- *B1* can give the world to ask in place of `WeatherWorld`. The distance to another region has to go to 0 at the common
  border and change without a jump, and so has the depth in a zone, or what is certain above is gone.
- *B3* keeps the seed (a `ulong`) and passes no overrides until GM7.
- *C8* gives the three regions zones; a spell can then name one.
- *D1, D6:* the date is `Year.DateAt`. The step multiplies its speed by `Slowdown` of `WeatherAt` at the place and the
  clock's minute. The arrival time asks `WeatherAt` for the places of the planned way, all at the minute that is now
  (GM4-27); the planner asks nothing here.
- *D7* draws `FrontsAt`; where a front is cut by a climate or a border, a grid of `WeatherAt` is cheap enough.
- A weather added by a mod can shift the minutes in which two others hand over, since ranks are counted anew; the fronts
  stay.

### A4: captures of the old map

Done 2026-12-22, the two journeys 2026-12-23. Nine states of the old map window, each at 1 and 1.65, beside the one the
captures had (`game-map`, the open map by day). They are what B8, C1, D1, D2 and D5 are held to.

**The states** (`Golden/game-<state>[@1.65].png`; markup, boxes and hits in `Golden/game-ui-map[@1.65].json.gz`; layers in
`Reference/scaled/game-layers-map@<scale>.json`). All in the light theme, 960 px high and 1440 wide unless named:

| State | What it shows |
| --- | --- |
| `map-caravan-list` | Alderkeep's list of six cities, so long that it scrolls; Stormhold's row chosen and its road drawn; the last three too dear for 5 gold; the carriage's switch in the toolbar |
| `map-caravan-trip` | the wagon at 60 % of that trip's time, the clock at 15:37, the way framed |
| `map-boat-trip` | the boat at 60 % of the trip from Seabridge to Emberhaven, the waves, Cinder Isle, 16:33 |
| `map-night-town` | Alderkeep at 23:00 at the closest zoom: lit windows, the halo, the marker, "Night"; + switched off |
| `map-night` | the same night over the whole continent: names, castles, parchment over what wasn't entered; − switched off |
| `map-journey` | on foot from Alderkeep to Millhaven at 10:40, both ends in view: the way's dashes, the flag at its end, the hero's gold ring, "Pause travel", 67.5 km and 9 hours 39 left |
| `map-journey-paused` | the same moment paused: the ring pale, "Resume travel", "Travel paused" |
| `map-width-660`, `map-width-640` | the window just above and just below its break, by day |

**The window's widths,** measured from 1440 px down to 360: the break is at 650 px (`max-width: 650px`): at 651 the header
is 127 px high and the time stands right of the title, at 650 it is 186 px high and the time, the light and the speeds have
rows of their own under it, and the toolbar's buttons go below the location line. The margin left and right is 24 px down
to 841, 14 px down to 651, 7 px below. The captures are at 660 and 640, not at 651 and 650, because multiples of 20 px are
whole device pixels at 1.65 as well, which the new window's own fixtures need.

**How they are made.** `Reference/game-capture.js` has two sets now: `uiCapture` (the 11 states, as before) and
`mapCapture`. `make-game-references.sh map`, `make-scaled-game-references.sh 1.65 map` and `make-layer-references.sh
<scale> map` run the second; `--out <folder>` writes into a folder instead, to compare. What differs from the first set:
- The map's clock is held: `performance.now` and the frames' times move only when the script moves them. So a trip stays
  at its moment, the waves lie still, and the land is painted whole before the picture is taken.
- The freeze leaves transforms inside inline SVG alone. In `game-map` every mark of the map (names, castles, the hero)
  is missing, because its freeze removes the attributes that place them.
- Nothing has the focus. The old window puts it on ×, and its ring shows only where the harness's window has it.
- The scripts' addresses in the markup leave out the time the game started (`?v=…`), so two runs give the same bytes.
- `Tools/GameReference` makes a headless cage's output the size the script asks for. Cage gives a window the whole
  output, so before a window couldn't change its size there. The map set stops when its window isn't the size asked for:
  a window that comes up before the cage's window manager keeps the size it was made with (seen once, on a
  busy PC). Run it again then, or start any X11 program in the cage first and wait for `_NET_SUPPORTING_WM_CHECK`.
- The two journeys have three regions entered, the other states eight: with more near the view the old map charts for ever
  ("Faults of the old game", 15).
- Chromium paints every tile whole (`--disable-partial-raster`, in the two scripts that take pictures). Else it reuses an old
  tile and paints only what changed into it, or doesn't, by how its threads meet: the edges of the marks on the two journeys came
  out differently by run, up to 217 pixels of a picture and 46 of 255 at worst, while the page's own data was the same every
  time. Hiding the whole drawing and showing it again didn't cure it. The seven other states are the same bytes with
  the switch and without.

**The first set still comes out as before:** run beside the committed scripts, the changed ones gave the same pictures and
layers byte for byte, but for the battle, whose random draws differ in every run. Against the committed set two things
differ with both: each screen's `?v=…`, and at 1.65 the ring of the focused field, which that harness shows since its
window is managed (GM3 step 15). Nothing committed was captured again.

**What the tests hold** (`Ui/GameMapCaptureTests`, 110 tests):
- The list of states, both scales, and every picture's size.
- What each state is there to show, read from its markup: the rows, fares and the chosen row, the trip's moment and clock,
  the lit windows, which zoom button is off, where the time stands, the journey's way, flag, ring and words. A later
  capture that lost it fails.
- That each picture shows the map's mark at its captured place (the hero, the ring, the road, the way, the flag, the wagon,
  the boat, the lit windows, the names, the night), because the paint test takes the browser's pixels for the land.
- The engine's layout, paint, layers and hits of the old window against Chromium. The caravan's list, which lies over
  the land, is compared too. At most 0.2 % of a picture's pixels may differ (measured: 0.04 %).

Three differences are named in the test: the ☰ of the page's button behind the narrow window, whose font the tests don't
have; Chromium's layer of the page behind the window, 7 px wider than the window at 640; and at scale 1 the layers of
their own that Chromium gives some of the map's names and marks on the boat's trip and at night in the town.

**What later steps should know:**
- **The pictures show five faults the new map repairs** ("Faults of the old game", 10 to 14): the trips without their
  road, the boat's way partly out of view, the caravan list's dark ×, and over the whole continent the castles' small,
  partly covered names and the parchment's straight edge. Where a step compares with these pictures, that part differs.
- The caravan's list lies over the land with a ground nine tenths opaque, so the land shows through a little.
- The new set's `marks` give the box of each part of the map with an id and of each name that shows, so a step can hold
  its own marks to them.
- `game-map@1.65.png` was taken while the region was still being painted (its markup says "Charting The Alder Vale… 2%";
  the first set's wait runs out there): it shows a green blur, not the land. Its comparison masks the land, so no test
  noticed. It stays as it is (the manager, 2026-12-22); the nine states here show the land.

### A5: the world's records

Done 2026-12-22. All the old game's map holds is data, and a mod or an expansion adds a region, a link, a land, a climate,
a weather or a season by adding files. No code names a region, a weather or a season.

**Where:** the records in `Game/Statventure.Game.Data/World/`, their sources in `Assets/World/`, packed by
`Tools/Scripts/make-world-pack.sh` into `Assets/Packs/world.pak` (186 KB, 84 entries). The full account, with every check
in a table, is in `Docs/Assets.md`, "The world's records". The regions, the links, the continent and the land come from the
converter (`World/OldWorldConverter.cs` in the game's tests, `STATVENTURE_WORLD_DATA=write` with `WorldDataTests`), which
reads the old modules through the oracle's `world-sources`; the weathers, climates and seasons are files kept by hand.

**Two oracle modules hold the old regions,** for two uses. `world-regions` (A1) is the old world frozen, for the rules'
tests, whatever the live records become. `world-sources` (A5) is what the records are made from: the roads as the lines and
curves they were written as, the painted names and the sentences that stood in the old code.

**What differs from the design above:**

- A climate is an entry of its own that a region names, and a land has a name (`world/land/<name>`), so a region past
  today's coast can bring its own.
- "Roads closed to the carriage" and "barred altogether" are one field, the sentence the map says (`carriageBarred`): in
  the old code both bar the whole region.
- `world.continent` also holds the painted borders' numbers (`world.borders`), the music where a region has none, and
  which weather is the clear sky (`clear`). `world.weather` has `elsewhere`: what it is over a region whose climate
  doesn't have it.
- **The seasons** (GM4-55, GM4-57; the form after A3's prototype was fitted against it): a kind of its own, `world.season`
  (name, order, `days`, `snowLine`). A climate's fronts, a spell and a source each have a map by season of plain numbers in
  the place of the year's. How long a weather or a spell lasts is one form, `world.lasts` (`least`, `usual`, `most`; GM4-22,
  GM4-56). A front has its weather's `lasts` or a speed and life of its own. A source has a list of places, each with a wind
  of its own if it needs one, and the hours of the day its fronts are born in (fog off a coast or a marsh, GM4-20).
- Checks beyond the design's: a region that takes no beaten hero in names a retreat, and the retreats end at a
  settlement; an uncharted region holds nothing; a climate's spells lie over zones its region has; no easing and no
  `elsewhere` leads round.

**Measured:** `WorldTables.Load` takes 3 to 20 ms (Release; the first time 0.15 s, with the code compiled on the way).

**What the next steps need to know:**

- **Reading it:** `WorldTables.Load(data)` gives `Regions`, `Links`, `Weather` and `Seasons` in their order, `Climates` and
  `Land` by id, and `Continent`.
- **B1:** local = (C − origin) / scale. A place's ground is within its radius of 32, an exit's within 34, both numbers of
  the old code, not of the records; a site keeps radius × 1.4 + 60 C. A point is clamped to its region's map before its
  zones are asked; in settlements and at sites the region's own speed holds. The Vampire Citadel (a place with `access`)
  is closed to the carriage, the other places and the sites aren't. In the old game an uncharted region's start keeps no
  ground. A box's edges belong to it. The one `order` of the regions also settles a point as near to two (the old
  game's second order gives the same region everywhere: `TheNearestRegionIsTheOldGames`). `WorldReach` and
  `WorldFooting` are coarse checks for modders, not the rules.
- **B2:** the regions' order, then the links', numbers the road graph; `roadGap` is 280 C. `arrival` on a link's end is
  the old `targetPoint` (GM11).
- **B4, B5:** `WorldLand.At(column, row)` is the signed distance to the shore; the grid begins at −7200, −6100 C, 16 C a
  step, 1150 × 1069 points. `world.borders` holds blend, bend, inside and corridor; the bake's further numbers make it
  version 2. Where a region has land of its own, the greater of the two holds. More packs named `world-*.pak` need a
  change in the engine's list of packs.
- **A3, B10:** `WorldTables.EasesInto(id)` is a weather's next step down: its `easesTo`, else the clear sky, and null
  for the clear sky itself. A front's speed may be 0 and a spell's hours over 24; `rank` decides between any two
  weathers over a place. A climate's `fronts` lists every weather a front can bring there, with 0 for one that is only
  another's edge; a spell's or a standing weather needn't be in it, a season's front has to: what `fronts` lists the
  climate has all year, also with 0 in a season. Stormwake's fixed rule is in its climate: at least Light Rain, at most
  a Thunderstorm, a step more from 20:00 to 05:00 (GM4-24). A3 has filled all this since: the weathers' easing, ranks,
  `elsewhere`, fronts, lengths, heights and slowdowns, the seasons' snow lines, the continent's wind and all 20 climates.
- **B3, C1:** the season and the date are worked out from the hero's minute and the seasons' days alone, and a save holds only
  the minute. So a mod that adds a season, or changes how long one is, moves the date in a save already there: day 100 is in
  winter in a year of four seasons of 30 days, and in autumn when a fifth of 10 days comes before it.
- **B8, D1:** the date is the day of the season, with the year from the second one on (GM4-63): the season's `name`, and the
  day counted from 1 within its `days`.
- **C4, C7:** how the land looks in a season (GM4-58) is a record type of its own, not a field of these: C7's `world.look`
  for the models; the ground's tones by season are C4's.
- **What a later step decides** is a record type of its own, held as null or in an empty list, so `world.region` stays at
  version 1.

**Tests:** 86 new, 81 of the game and 5 of the editor; 164 mutations, all killed, 14 of them only after tests were
added for them. `WorldDataTests` holds the records to the old game apart from the converter, `WorldRecordTests` breaks
each check, `WorldModTests` loads a mod with a region on land of its own, its link, climate, a new weather and a fifth
season, and leaves eight wrong ones out; `WorldKindTests` are the editor's. Step A1's frozen answers hold them too:
zone, speed and carriage ground at 111,634 points of its grid and 2,811 close to the lines between zones, and the
region at 78,576 points. The full runs' counts follow (A5-COUNTS). The 301,234 points of the land were compared by a
script, each asked a little off its grid point.

### A6: the three new regions' drafts

Done 2026-12-22, approved the same day as drafted (GM4-48 to GM4-50, with GM4-51 to GM4-53). Documents and data, no code.

**The files,** in `Docs/Game/New-Regions/`. A document a region (`hollow-tors.html`, `starpit-plain.html`,
`low-city.html`; each complete in itself, opened in a browser): the map, drawn on draft 6's coast with the zones, roads,
borders and the carriage's way; then every text and number. Beside each its data, `<id>.json`, which C8 and B10 take
over; its first field still calls itself a draft, because the approved bytes were kept. A data file holds:
- `id`, `replaces` (the old `uncharted-…`; GM4-P21), the header's texts, `levelRange`, `origin` (C) and `start`.
- `settlements`; `roads` and `rivers` as pieces that join end to end (a line, a quadratic of 28 steps, a cubic of 42, as
  the old ones); `exits`; `labels`; `kept` (the harpy dungeon's place, a circle 6 km across, the Tors only).
- `zones` in order, the last without a shape: ellipses and boxes, km/h, carriage, levels, kind of land, the ground in
  words. `openWay`: lines the carriage can drive without a road.
- `climate` (percent, adds up to 100), `rare` (Starfall, Blood Moon), `music` (for each piece: title, tempo, tonic, mode
  and room; `meter` is beats and steps a beat, so [3, 4] is 3/2).
- `elsewhere`: the road and exit the region adds to an old one: Sunward Coast 55 km from Westport, Alder Vale 24 from
  Willowford, Verdigris Jungle 65 from Canopyhold, Duskpine 55 from Ravenwatch. (C8 corrected the last two, which came
  from an earlier draft's measuring; the approved files are as they were.)
- `features` for D9: the Tors' 48 sinkholes, the Plain's 70 pits and 46 rings, the City's 9 bells and 13 milestones.
  `outline` for GM9 to GM11.

**Units** are the old regions': local, 1600 × 1000, C = origin + local × 1.4, 9.52 local units a kilometre. A position
past the box has the zone of the box's nearest point, as in the old game. The regions' real land goes past their boxes.

**How it was checked:** a script (scratch, not in the repo) put the three regions into the old game's own modules in Node
and compared before and after. C8's test should keep its rules:
- Every settlement, road point (as walked, not only the given ones), exit, retreat, start and kept place is on land,
  inside its region by `regionAt`, and within 840 C of the box. No new ground was needed.
- Every zone has land; its levels lie in the region's; together the zones span the region's band; only the last zone has
  no shape; the climate adds up to 100.
- Every town is reached from Alderkeep on foot, by road without leaving it, and by carriage.
- The carriage's open way, with a road's ground counted as the zone it runs through, or a road would pass for a way. At
  the narrowest: the Tors 22 km (Sunward Coast to the Plain), the Plain 29 (77 from the Alder Vale to the Deep Desert),
  the City 38 (Saffron to Duskpine).
- The dungeon's place is 61 km from the nearest road and 67 from the nearest town.
- Shown able to fail with eight broken copies. Two slipped through at first and are the easy ones to get wrong: a road
  point past the box was dropped from the list instead of failing, and a missing open way was printed but not failed.

**What it changes for old journeys,** all 435 pairs of old places, compared in both directions:

| | Same | Quicker | Slower |
| --- | --- | --- | --- |
| Caravans (55 pairs of castle cities) | 45 | 10 | 0 |
| On foot, only the two ends' regions entered | 409 | 26 | 0 |
| By carriage, the same | 411 | 24, Ravenwatch reachable for the first time | 0 |
| On foot, everything entered | 388 | 32 | 15 |
| By carriage, everything entered | 399 | 28 | 8 |

- The ten caravan trips, in km: Canopyhold–Ravenwatch 1,302 → 264, Mirewatch–Ravenwatch 1,225 → 442, Stormhold–Ravenwatch
  1,007 → 559, Greenwatch–Ravenwatch 1,120 → 671, Alderkeep–Ravenwatch 1,239 → 791, Crownspire–Ravenwatch 1,413 → 965,
  Westport–Ravenwatch 1,549 → 1,101, Canopyhold–Nocturne Keep 1,014 → 712, Lakespire–Ravenwatch 811 → 761,
  Mirewatch–Nocturne Keep 937 → 890.
- The slower ones go across country where the empty regions were flat ground at 5 km/h before (Willowford–Lastlight on
  foot 54 → 60 hours). Two of the eight by carriage are the old planner's faults instead: Canopyhold–Lastlight and
  Southwatch–Lastlight ("Faults of the old game", 9). GM4-53 settles them in B2.

**Later steps:** each new region has 4 numbered destinations; with the new roads the Sunward Coast has 5, the Alder Vale
7, the Jungle 3 and Duskpine 3, all within the nine keys. The dungeon's place isn't marked on the map until GM16.

### A7: look samples

*Not done yet.*

### A8: the switch inside a fade-in, held sounds

**The music always fades** (GM4-19): a switch, a border or a stop inside another fade goes on from where the theme is, also when
two changes fall into one frame. One of the two places where the port's music departs from the old game's (the other:
B9a).

**A sound can be held, faded and stopped:** `Effects.Start(id, volume, pan, pitch)` gives a handle with `FadeTo(volume,
seconds)`, `Release()` and `Stop(seconds)`. A patch with `"held": true` goes on until then (`audio.effect` version 2; older
patches, a mod's too, come in as they were).
- **For C9:** a held patch is even; its layers rise over their attack, stay, and die away over their length when let go. Its
  noise repeats after twelve seconds, not two. Listen with `play-sounds.sh`, which holds one for eight seconds, or in the
  editor, whose Play goes on until Stop. The numbers to start from are in "The sounds".
- **For E2:** `FadeTo` may be called every frame with the volume wanted; asked again for the same one it changes nothing. A
  held sound at volume 0 costs nothing. Several at once are fine: eight add about 0.02 ms to a quantum's 2.67. A click
  never ends one (the limit of 32 voices takes held ones last). Mute, the volume setting, a minimized window and a lost
  device: it goes on by itself, nothing to do.
- **Not possible:** a held sound in a cutscene (nothing would end it: the check says so), and a pan that moves while it sounds.
- **The editor:** Stop now stops sound effects too.

Differs from the design above in nothing. `Docs/Audio.md`, "Held sounds" and "The region crossfade", has the rest.

### B1: the continent's rules

Done 2026-12-23. What the ground is at any point of the continent, by the records alone: a region a mod adds follows the
same rules as the game's, and no region, zone or place is named in code.

**Where:** `Game/Statventure.Game.Data/World/`: `Continent` (made once from `WorldTables`; asked by a point in C or by a
region and a local point), `ContinentRegion` (a region made ready: its lines, zones and map), `ContinentLand` (the land
with the ground kept on it) and `ContinentGround` (the answer). `JsMath.Hypot` in the engine is V8's `Math.hypot` of two
numbers, held to Electron's own over 3 families of pairs (`v8-math.json`; `Docs/Audio.md`, step 6).

**Asking it:**

- `GroundAt(point, bonus, classes)`: region, local point, terrain (water, land, river, road), zone, settlement, site,
  the zone's part with its own name (Foxglove Copse), river, km/h with the bonus, and why the carriage can't go there in
  the old game's words (null: it can). `classes` are the traveller's, for the Vampire Citadel. The zones are made once
  with their levels, speed and refusal, so a zone "near Town" is an object of its own beside the plain one.
- `RegionAt`, `LandAt`, `Region(id)`, and on a region `ToLocal`, `ToContinent`, `NearestPlace`, `HeightAt` (the climb, 0
  to 1, W32's smooth step) and `WildAt` (the zone a road or a town lies in).
- `RetreatFrom(region, local, classes)`: where a beaten hero is brought (GM5), from retreat to retreat until a
  settlement lets the hero in. From the Battlefield a vampire comes to Nocturne Keep, everyone else to Amberpost.
- `DistanceTo(other, home, point)`: km to another region's ground, 0 on the border and without a jump there, never more
  than the true distance (A3's blend, GM4-P26). `DepthAt(point)`: km to the nearest border (B10).

**Held to the old game to the last bit:** the stamped land float for float (1,229,350 points), the region and whether
one can stand there at 78,300 points of the whole map and 276 round the borders, land and local point at 265 more,
terrain, zone, speed and carriage at 143,420 points of the regions' grids and 4,652 beside every line, the speeds with
every bonus and the refusals' words at 160, the settlements at 609, and the halves of the 15 roads between regions. No
tolerance.

**The one difference: exactly on a straight line between two zones.** In the records a box's edge is the box's; the old
code took it now in and now out. On 11 of the 27 lines both agree. On these 16 a point with exactly that coordinate has
the other side's zone: High Stoneveil x 430 and 1190, y 295, 335 and 745; Summit x 440 and 1160, y 330 and 735;
Mirrormere x 425; Crimson Divide y 250 and 500; Bloodstone y 430; Battlefield x 420 and 1170; Duskpine x 1130. A step to
either side of the line nothing differs. One of the oracle's points lies on such a line, the middle of the Crimson
Divide's map.

**What the old game had no rule for:**

- **The road between two regions** is cut where the ground changes hands. The old game cut it in the middle, which is
  the border only when two maps lie straight across from each other, as all 15 pairs do; there the halves are the old
  ones exactly. For a mod's region that lies askew the border is looked for on the way, and a third region whose ground
  the road crosses gets its part.
- **Land past the continent's picture.** A region's own land lies beside it, and where both reach the higher value
  holds. Past every picture is sea, but for the ground kept under roads and places, so a road over the open sea to a new
  land is one, as wide as any.

**Measured** (Release, this PC, one thread): a point's whole ground takes 0.14 µs on average over the map and 0.20 µs on
land, on foot or with the carriage; the region alone 0.09, the land 0.04, the wild's zone 0.10, the depth 0.23, the
nearest settlement 0.15. No question takes memory. Making the continent takes 5 to 15 ms, the first time 32.

**What the next steps need to know:**

- **B2:** a region's `Roads` are its own, then its parts of the roads between regions in the links' order, each from the
  link's end outwards, as the old graph had them. `GroundAt(region, local, …)` asks by one region's rules wherever the
  point lies, as the old steps did. `Continent` never changes and may be asked from several threads.
- **A3:** `RegionAt`, `DistanceTo`, `HeightAt` and `WildAt` are what `IWeatherWorld` asks; `WildAt(…).Id` is the zone's
  id under roads and towns too, and whether the point is water is `GroundAt(…).Terrain`.
- **C7:** `HeightAt` is the ground's height by the region alone. The old fog's wandering line (noise of 12 %) and its
  fall-off over 700 C past the mountain are drawing and stay with the fog.
- **C8** (done): the three new regions were empty in the records until then, their ground the one zone "Uncharted land".

**Tests:** 38 new, 35 of the game and 3 of the engine (`HypotIsV8s`); 130 mutations, all killed, 27 of them only after
tests were added for them. `ContinentOracleTests` holds the rules to the old game, `ContinentNewRegionTests`
(`NewRegionTests` since C8) to A6's data files (zone, levels, speed and carriage at 12,000 points, towns, roads,
rivers, the carriage's open ways), and `ContinentTests` has what the old game had no answer to, much of it with one
region changed: Cinder Isle moved into the open sea shows what ground each kind of place, each road's end and each gap
in the roads keeps, which the game's own land hides, because it is land there anyway. The full runs' counts follow
(B1-COUNTS).

### B2: routes, the carriage's planner, caravans

Done 2026-12-23. The fastest way between any two points, on foot and by carriage (GM4-53), from the records alone: a
region, road or link a mod adds joins by itself.

**Where:** `Game/Statventure.Game.Data/World/`: `WorldRoutes` (the planner, made once from the `Continent`; the
caravans), `WorldRoutesWay` (`WorldRoute`, a way with its times; `WorldTraveller`), `WorldRoutesCaravan` (a trip).
Inside the library: `WorldRoutesRoads` (the roads' graph), `WorldRoutesNet` (the points and steps a search goes over),
`WorldRoutesSearch`, `WorldRoutesGoing` (a traveller's minutes), `WorldRoutesLines` (pulling a way straight) and
`WorldRoutesShortest` (the old game's search across country).

**Asking it:**

- `Plan(start, end, traveller)`: the fastest way, null when there is none. A `WorldTraveller` is a travel bonus (the
  carriage is one), the hero's classes (Nocturne Keep) and the regions entered; null for those is every region.
- `Replan(way, minutes, traveller)`: on from where the hero is on a way, for the carriage taken or left, a new bonus or
  a region entered. It begins at the very point they stand on, in the middle of a road too, and keeps the rest of the way
  unless another is faster by a hundredth or more, which is about what the planner can err by; so the line on the map
  doesn't change for nothing.
- `Along(start, points, traveller)`: a way whose points are known (from a save); null when it can't be gone any more.
- A `WorldRoute` never changes. `Points` (its start isn't one), `Km`, `Minutes`; `At(minutes)`: where the hero is after
  so many minutes, the point they walk to next and the km so far; `PieceAt(minutes)`: the 5-unit piece they are on, its
  middle, whether it is a road, and its first and last minute.
- `Caravan(from, to)`: a trip with its way, km, minutes and fare. `Caravans(open, from, classes)`: what the caravan
  offers at a castle city, nearest first.

**How a way is found.** The planner weighs up to four ways in exact minutes and takes the fastest:

1. the straight line;
2. where that is blocked and the two are at most 4,800 C apart, the old game's shortest way across country;
3. the fastest along the roads alone, on and off them at one of the 24 nearest points of the start's and the end's
   region, as the old game did but with nothing left out;
4. the fastest over land and roads together. The land is cells of 32 C (2.4 km), each with steps to 16 others, about
   75,000 of them; every step was walked both ways when the net was made, so none leads over water, and those the
   carriage can drive are marked. A road's points are joined to the cells beside them, so a way leaves and joins a road
   wherever that is faster. The way found is then pulled straight, and its corners are moved off the cells' middles
   where that is faster.

Of two ways as fast it keeps the one it finds first, and of two points as good it looks at the more northern, then the
more western first, so the answer doesn't hang on the records' order. The first three are the old planner's own, so no
journey can be slower than its. Where the ground round the two points
doesn't hang together (an island; the carriage and a wood) the answer is "no way" at once, without a search. Off the
roads a way crosses only regions entered and the two ends' own (W30), along the roads any.

**Held to the old game:** the road graph (1,844 points, 1,904 lines), the minutes of 146 straight lines and 33 whole
ways and all 110 caravan trips with their points, km, hours and fares, to the last bit. All 870 journeys between the 30
places, on foot and by carriage, with every region entered and with the two ends' alone, and 335 more over the country:
**none slower, every piece over allowed ground,** a way wherever the old game had one. With every region entered:

| | on foot | by carriage |
| --- | --- | --- |
| Pairs with a way, of 870 | 758 | 552 |
| Shorter than the old planner's, on average (the median; at most) | 7.9 % (6.2 %; 44 %) | 4.8 % (2.7 %; 33 %) |
| Slower than back, at most | 1.0 % | 1.1 % |
| Slower than with cells half the size, on average (at most) | 0.12 % (0.8 %) | 0.17 % (1.2 %) |

(The carriage's are against the old planner with the right bound; the table's first row counts both directions.)

- Dunecross–Nocturne Keep takes 2,895 minutes (4,234 before), Miragehold 3,269 (4,353), Amberpost 2,031 (2,767), none
  longer than its way back. With the three new regions as drafted Canopyhold–Lastlight takes the carriage at most 49.7
  hours again and Southwatch–Lastlight 49.8.
- 27 of the 300 random journeys had no way in the old game and have one now: it searched only so far. One had a way the
  carriage can't drive; it has none.
- There and back differ a little because a line is walked in pieces of 5 C from where it begins, as in the old game, each
  with the ground of its middle, and because the way is pulled straight from its start. For the same reasons a bonus can
  bring a way that is a hair longer (0.02 % at a river's, in the tests). Looking for every way from its northern end was
  tried: there and back came closer together by carriage, all ways together grew 0.1 % longer and the slowest plan
  took half as long again.
- The old search across country is the old game's point for point: 1,500 random ways, asked of its own code, are the same.

**Measured** (Release, this PC, one thread's own time while other work ran beside it), over all 870 pairs:

| A plan | Median | 95 % under | Worst | Memory, median (worst) |
| --- | --- | --- | --- | --- |
| On foot, every region entered | 3.9 ms | 11.6 ms | 20 ms (Cairnrest–Nocturne Keep) | 0.15 MB (1.3 MB) |
| By carriage, every region entered | 2.2 ms | 9.3 ms | 15 ms (Amberpost–Canopyhold) | 0.23 MB (1.2 MB) |
| On foot, the two ends' regions alone | 2.4 ms | 3.7 ms | 5.5 ms | 0.53 MB (1.5 MB) |
| By carriage, the two ends' regions alone | 1.6 ms | 3.0 ms | 5.4 ms | 0.48 MB (1.4 MB) |

The worst are the median of 21 plans of that pair. The 335 journeys over the country take 21 ms at worst, all 110
caravan trips together 33 ms, once. The planner is made in about half a second (on eight threads) and keeps 15 MB. Cells
of 16 C would take 64 ms at worst for the 0.1 % they save.

**What the next steps need to know:**

- **C1:** walk a `WorldRoute` by its own minutes instead of stepping from where the hero stands: `At` gives the place,
  so nothing is lost or gained at a frame's edge, and a check holds it to the old steps. For the weather's slowdown
  (GM4-P11) go piece by piece: `PieceAt` gives the middle to ask the weather for and whether it is a road; a piece takes
  its minutes divided by the share of the speed the weather leaves. `ShopRules.Spend` and its 16 oracle cases are C1's.
- **C2:** a click plans at once, on the game's thread. The end's `GroundAt(…).CarriageRefusal` says why there is no way
  by carriage; a way that is null though the ground is open has none for another reason.
- **B3:** a way is saved as its points; `Along` gives it back, or null when the ground has changed. The planner isn't
  asked for that.
- **Whoever wires the map:** make one `WorldRoutes` beside the `Continent`, on a thread of its own; it keeps 15 MB. It
  may be asked from any thread; two questions at once wait for each other.
- **C8:** the roads' ends join another road of their region within 280 C. A road's end farther from any other is reached
  only across country, so only once its region is entered. When a region's ground or roads change, the sums in
  `NewRegionJourneyTests` are measured again; those of `WorldRoutesOracleTests` are of the old game's world and stay (C8).

**Changed in step B1's files,** with the same answers: `Continent.RegionAt` looks at the maps' boxes first, and
`ContinentRegion` passes over a road or river whose box is far off, which brings a point's ground down to about 0.12 µs;
the gaps in the roads are worked out once and kept for the graph, and of two points as near the more northern, then the
more western is taken instead of the first; the speed on a ground is one function that the planner shares.

**Tests:** `World/WorldRoutesOracleTests` (14: the graph, the lines, the ways, the trips and lists to the last bit; every
journey) and `World/WorldRoutesTests` (41: along a way, planning again, who may go where, the same answer in any order,
regions added, the net step by step against the ground, the search against the plainest one there is, pulling straight,
the old search). Some rules show only on ground made for them: a test region with its own land and roads far out at sea.
149 mutations, 144 noticed (one by never ending). The other five change no answer: three only save time, one asks again
which regions a line crosses that its parts were asked for, one is a first look a slower rule repeats.

### B3: the world in the save

Done 2026-12-24. A character's file holds their world: `save.game` version 3 has the new field `world`. An open
character always has one; what shows it, moves it and runs its clock comes with B8, C1 and D1.

**Where:** `Game/Statventure.Game.Data/World/WorldState.cs` (`world.state` and `world.carriage`, both version 1),
`Saves/SaveGame.cs` (version 3; `V2` frozen), `Continent` (`Find`, `Place`, `NearestGround`), and the game's
`Session/GameSession.cs` (`Continent`, `PrepareWorld`, the making and correcting on opening).

**What is saved** (`world.state`; everything has a default, so a field a file leaves out is a new hero's):

| | Field | What |
|---|---|---|
| 1 | `seed` | the weather's seed, 64 bits |
| 2 | `minute` | from the first midnight; 480 is 08:00 on day 1; 0 to 10⁹ |
| 3 | `timeSpeed` | 0.5, 1, 1.5 or 2 |
| 4, 5 | `region`, `position` | the region's id and the place in its own units |
| 6 | `onContinent` | the same place in C, for when the region is gone |
| 7, 8 | `destination`, `route` | the journey in C, the route's last point the destination; both or neither |
| 9, 10 | `entered`, `caravans` | regions entered and castle cities whose caravan is open, ids in the order they came there |
| 11 | `carriage` | `on`, `parkedAt` (a port's id); not set: they own none |
| 12 to 14 | `km`, `caravanTrips`, `boatTrips` | on foot and by their own carriage; trips |

The season, the date, the light and the weather follow from the minute and the seed and are never saved.

**Making it.** A character without a world gets one as soon as it is opened, by whatever way: New, Start New, the backup
used, a character file, a save of GM1 to GM3. It is Day 1, 08:00, in Alderkeep (`world/continent` says so), the seed
from the system's source and logged (`[Session] <slot>: a new world, its weather's seed <n>`). For an older save it is
written at once, so the seed is drawn once even when the game ends there and then; the save as it was becomes the slot's
backup. The session makes the `Continent` on another thread while the game starts (`PrepareWorld`; 5 to 15 ms). Without
a world in the data, or with one that can't be read (a line in the log), a character opens as before, its world
untouched. A test sets `GameSession.WorldSeed`, and the minute through `Change`.

**An older character's file** is kept once (GM4-90, "Keep it once"). Any new version of the save is one an earlier game
can't read; that was so for versions 1 and 2 as well. The engine keeps the file (`SaveSlots.Write`), for every record a
save holds, so a later version needs no code for it:

- **When:** the first time a slot is written whose file an earlier version wrote, before the new file takes its place,
  whatever asks for the write: the opening (B3 writes the new world at once), a change, the backup used. An earlier
  version is one in which the save's own record or any record inside it is older than this game's, as a GM3 character's
  sheet can be while `save.game` is the same. Reading a file, as the list of characters does, keeps nothing.
- **Its name:** the slot's file with `.version-` and the version of `save.game` in it: `ser-alrik.dat.version-2`. It is
  the old file byte for byte, with its date. It doesn't end in `.dat` or `.dat.bak`, so nothing takes it for a
  character, a backup or a damaged file, and it takes no name from a new one.
- **One for each version,** never overwritten. When two versions of the game share `save.game`'s version and differ in a
  record inside it, the second file gets `-2` (`ser-alrik.dat.version-2-2`); so does one whose name something else has.
- **The backup too:** when the slot's backup is an older one and no file of its version is kept yet, it is kept before
  it is replaced or used: a save that is missing or damaged, or a character written by a build between B3 and B3b.
- **When the copy can't be made** (a full disk, no rights) the character isn't written over: the save and its backup
  stay as they were, the log has the error, and the next write tries again. That is what every failed write does
  (`GameStorage.WriteFailed`). The game shows nothing of it, for no screen listens to that yet; the topbar's dot lights
  up as for any save.
- **Going back by hand:** put `ser-alrik.dat` somewhere else and rename `ser-alrik.dat.version-2` to `ser-alrik.dat`.
  The earlier game opens it, and so does this one, which then keeps it again.
- **Deleting the character** leaves it, as it leaves `ser-alrik.dat.damaged` (M9's Q41).
- **It belongs to the slot, not to the character.** Kept files stay when a character is deleted. When another character
  later gets the same slot name and their file is of a version already kept there, theirs isn't kept.

Without that file an earlier game shows such a character as damaged and offers its backup only while that is still the
older file: B3 writes at the opening and the next write replaces the backup, once the clock runs (C1) seconds later. The
newer file is never overwritten there either: "Back" leaves it, "Use the backup" and "Start new" keep it aside as
`ser-alrik.dat.damaged`.

**Correcting it** (`WorldState.Corrected(continent, classes)`), silently, on every opening, as the old `normalize`:

- the minute held to 0 to 10⁹, no number the first minute; a wrong speed 1×; km and trips 0 or more;
- regions and castle cities there aren't, and any twice, left out; the region the hero stands in and its castle city,
  when they are in it, added;
- the carriage off while it is parked;
- a destination that is no point dropped with its way; the way's points that are none dropped, 2,048 kept, the
  destination added when the way ends elsewhere;
- the place held to the region's map and its reach (600 of its units), then: on firm ground it stays; else the nearest
  there is (rings of 10 C out to 1,200); else the region's start; else the first region's.

Nothing to correct gives the very same world, so a sound save reads and writes back byte for byte. A corrected one is
logged and written at the next save, as the hero's numbers are.

**A region that moved or is gone.** The place is in the region's own units, so an update that moves a region takes the
hero along. When the region isn't there any more (its mod taken out), `onContinent` says where they were, and they are
put on the nearest known ground: within 1,200 C, else at the start of the region whose map is nearest.

**Otherwise than the old game, on purpose:**

- A hero whose ground belongs to another region than the saved one is in the ground's region at once; there it changed
  with the first step.
- A carriage waiting at a port that is gone is with the hero again, not driven; there it was lost for good.
- A journey no way leads to any more ends; there the destination stayed and the hero walked straight at it until
  something was in the way.
- A value of another kind (text for a number, null) makes the file no character save, as in the hero's sheet; there it
  became the default.
- An unknown region goes by `onContinent`; there it became the Alder Vale with the same numbers. A save without
  `onContinent` still does that.

Not carried over: the last region with music (GM4-P3), the kilometres at the last rest (GM6), the encounters' minutes
(GM10), the guild (GM11) and the saves from before the continent, which no save of the port is.

**Using it (B8, C1, D1):**

- `Session.Continent` is the one continent; the planner is made from it. `World.Standing()` is the place in C.
- `World.At(continent, point, classes)` puts the hero somewhere: the region follows, counts as entered, and a castle
  city that lets them in opens its caravan. The journey isn't touched, nor the km; whoever moves the hero sets those
  with it.
- `World.Resumed(routes, bonus, classes)` once when the map takes up a saved journey: the saved way while every line of
  it can still be walked, else the fastest now, else no journey. The session doesn't do this itself, for it has no
  planner.
- Save through `GameSession.Change`. The checks refuse what no rule can make: another speed, a way without a destination
  or the other way round, a carriage driven while it is parked, numbers out of range.

**What a later milestone does to put its part into the save.** `save.game` is changed by one branch at a time; take the
next free version and field number of what is on `main` then. Two ways:

*A part of its own beside the world* (GM5's battle, GM5-P14 and its step A11; GM6's stocks, learned recipes and counts,
GM6-P10 and its step A8), a field on `save.game`:

1. `Saves/SaveGame.cs`: today's fields copied into a frozen `V3` marked `[Record("save.game", 3)]`, as `V2` is;
   `V2.Upgrade()` gives a `V3` now, `V3.Upgrade()` a `SaveGame` with the new field null. (The version 3 files players
   have are kept by themselves: "An older character's file".) The record itself becomes version 4 with `[Field(5)]
   [Help("…")] public BattleState? Battle { get; init; }` (its record's name is GM5's to choose).
2. The part is a record of its own, `[NotAPackKind]` and `[Record("…", 1)]`. When it holds a list it needs its own
   `Equals`, as `WorldState` has, or a correction that changes nothing counts as one.
3. What a removed mod or a changed rule can break in it is mended in `SaveGame.Corrected`; `GameSession.Corrected` calls
   that and has the rules to hand over. A `[Check]` refuses only what no rule can make.
4. Tests: `Saves/LibraryRecordLayoutTests.cs` (the types' list, the new version's block, a labelled save in the
   fixtures' test), `Saves/SaveGameTests.cs` (the version, the fields' names, version 3's upgrade).
   `Session/GameSessionTests.cs` reads the version from the record by itself. The new layout and fixture files are
   written by one run of those tests with `STATVENTURE_RECORD_FIXTURES=1`; none that exists may change.

For GM5's battle besides:

- `GameSession.Battle` (GM5 step C2, `Session/GameSession.Battle.cs`) lives beside `Current`, while the world is in
  `Current`. Leaving and deleting a character clear both (`Leave`, `Delete`), and every opening leaves the character
  before it first, so none comes into another's battle or world. With A11 `Enter`, the one way every opening goes, makes
  `Battle` from the saved one, and `SaveBattle` writes hero and battle in one change.
- `SaveBattle` changes only the hero in the save it is given (`save with { Hero = … }`), and the clock only the world,
  so neither undoes the other. Keep to that: never put back a `SaveGame` that was read before.
- The clock stands while there is a battle (C1 asks `Session.Battle`), so nothing of the battle is in the world. A
  defeat that puts the hero elsewhere uses `World.At`, in the same change as the defeat.

For GM6's shops besides (`Screens/Shops/TownShops.cs`), whose seams the world fills now:

- **Buying the carriage is one change of the save.** `BuyCarriage` pays with `Keep(hero)`, which saves, and then calls
  `ICarriage.Own()`, which would save again: a game that ends between the two, or a second change that is refused,
  leaves a hero who paid and owns nothing. `Change` keeps all of its change or none and writes the file once, so both
  belong into one:

```csharp
_parts!.Session.Change(save => save with
{
    Hero = state.Hero with { Purse = ShopRules.Spend(state.Hero.Purse, TradeRules.CarriagePrice)! },
    World = save.World! with { Carriage = new() },
});
```

  `new()` is the old game's new carriage: owned, not driven, not parked. `CarriageNow` asks the save: no `World` is
  `NotSoldYet`, a `World.Carriage` is `Owned`. `ICarriage`, `TownShops.Carriage` and the tests' `ShopWindow.Horse` go. A
  test counts one `Saved` for the purchase and reads both from the file, and has a refused change leave purse and world
  as they were.
- The same holds for the goods, the recipes and the counts once they are saved (A8): what is paid and what is got in one
  change.
- `Place` is the settlement whose ground the hero stands on (`Continent.GroundAt(World.Standing())` with its zone a
  town), none while the clock is `Busy`; `Minutes` is `World.Minute`; `Busy` is a battle or the clock's `Busy` (a
  journey under way or a trip; a paused journey isn't). "How it works", C1, "For the shops", says when each is set.

*A part of the world* (GM6's kilometres at the last rest, GM7's Control Weather, GM10's encounters, GM11's guild, GM13's
bosses), a nullable field on `world.state`: `WorldState.V1` frozen with today's 14 fields and its `Upgrade()`, the
record version 2 with `[Field(15)]`, the field in `Equals`, its bounds in `Corrected`; the same tests' layout file and a
new fixture. `save.game` keeps its version, for the records inside it are versioned on their own. GM6's rest is then a
nullable number of km, null for never, held to at most `km`.

**Checked by:** `WorldStateOracleTests` (the oracle's 116 broken worlds, 91 as the old game had them, the others the
ones named above; its 15 saved journeys), `WorldStateTests` (each field left out and out of range, moved and removed
regions, two mods in either order, heroes put on a grid over the whole land), `GameSessionTests` (every way to open a
character; the fixtures of GM1 to GM3), `AnEarlierGameOffersTheBackupOfALaterOnesSave`, the end-to-end flow (a new hero
gets one world, an older one too, and neither a second). The same weather after a reload is held as the same seed and
minute and, with A3's rules, as the weather itself over the next 24 hours (`AReloadHasTheSameSeedAndMinute`). A character
left in a battle opens without it, in the same world.

### B4: the 17 regions' ground exported

Done on 2026-12-23 (the branch `gm4-ground`, on A5). What the files hold, the covers' rules and the old painter's list
are in `Docs/Assets.md`, "The regions' ground"; here is what the next steps need.

- **Sources, not a pack.** `Assets/Ground/<region>.*`: heights in steps of 1/7 m, covers and tones as one picture, water
  where a region has its own, and a description. 10.9 MB for all 17. The game never opens them: B5's bake does.
- **A cover is a record** (`world.cover`, 56 of them, `Assets/World/world/covers/`), so a mod can add one (GM4-11). It
  says what the ground *is* (its patterns' kinds, its glow, whether it is water); the region says how it looks there.
- **The look** is in the regions' records, in the kinds A5 made for it; none of their layouts changed. A name followed by
  "." and a cover's id holds on that cover alone ("plates.salt").

**What the next steps need to know:**

- **B5:** the grid is a sample every 2 local units (2.8 C), as `createWorld`'s, and begins at the description's `x0`,
  `y0`. It goes 320 past the painted line in the old blend's measure (70), so that heights can be blended over about
  ±300 C, wherever there is land (round Cinder Isle there is none). Outside it the picture is black: no ground. The sea
  isn't in the covers: ask the land. In the sources the seabed keeps the cover the old field had there. The Jungle's
  sinks lie under sea level (`lowest` −37).
- **B5, D4:** densities count over **free cells on the region's own side of the painted line**: `fromRoads` from the
  roads, `fromPlaces` from settlements and sites. They give the old counts by thing and cover (within 2 %; in the
  Foothills 98 rocks instead of 90), not the old places. Trees are strewn only where the old map drew single ones;
  closed forests have the pattern `crowns` with its `from` and `to`. GM4-35 wants closed crowns with single trees at the
  edge everywhere, so D4 sets the edge from these numbers.
- **D4** (done): the old map's hamlets are rows and rings of houses; here they are single houses strewn by cover, in the
  old number.
- **B6, C4:** the patterns' numbers are the old painter's, `closer` the zoom from which it drew one. The tones are the
  old map's too, to be brightened by the new look (GM4-33). `hillshade` is kept as a number a region: the relief's
  measure is C4's.
- **C5:** `banks` hold the mist, cloud and smoke with centre, radius, colour and strength.
- **C8:** a new region brings the same files, made any way at all; nothing in the reader asks for an old one.

**Tests** (111 new of the game; the editor's take the eighth kind in): `WorldGroundTests` holds the sources against the
old grids, which the oracle module `world-ground` gives as digests and samples: every cell's height (to the seventh of a
metre), cover and water, the borders' cells among them; the tones; the look, the banks and the single things; the table
of what the old painter reads, with nothing left out; the scatter's numbers, counted again. `WorldRecordTests` and
`WorldModTests`: a cover's own rules, a region that names none, a mod that adds one. 48 mutations, all killed: 23 of the
code, 25 of the sources and the old results (a height a step off, a cell of another cover, a pattern gone, 3 % more
trees). `make-old-ground.sh --check` over all 17: no cell wrong, every file the same bytes. Beside the old map's own
pictures, all 17 painted from the sources alone show the same land.

### B5: the land that can grow, the bake

Done on 2026-12-24 (the branch `gm4-land`, on B4). The tiles' form, the commands and the sizes are in `Docs/Assets.md`,
"The map's tiles"; here is what the bake does and what the next steps need.

**Where:** `Game/Statventure.Game.Data/World/`: `ContinentPainting` (which regions' grounds are at a point, and how much of
each), `ContinentBake` with `ShoreLines` (the tiles out of the rules and the regions' sources), `GroundMix` (at most three
grounds a sample), `WorldTile` and `ContinentTiles` (a tile, its smaller levels and its neighbours' edges), `LandGrowth` with
`SeaWay` (new land). The commands are the packer's (`bake`, `land`), the scripts `make-ground-pack.sh` and `grow-land.sh`.

**The land grows.** `grow-land.sh <region> <seed>` lays a new region's rectangle into the sea with a coast that wanders by
the place and the seed, and joins it to a coast within 400 C.
- Every existing *land* cell stays byte for byte. Water cells near the new region may rise, or the two coasts couldn't join.
- It refuses, with the place named, when water within 60 C of a boat's way, a pier or a river's mouth, or of a harbour's
  own ground, would become land. It names every stretch of shore that is inland afterwards.
- The seed and the region are kept in the picture's description. A mod's region gets a land picture of its own.

**The bake,** each rule asked by the place on the continent, so a tile is the same whichever others are baked:
- *Land* is the rules', less the lakes and pools of the regions' own pictures. A tile lies wherever land is or a distance to a
  shore is told: 246 today.
- *Dry ground* (GM4-91). A region's own water leaves dry what a hero comes to: at least 50 C round a settlement, a site and
  the start, and 6 C to each side of a road, about as the old picture's causeways through the marsh (`world/tiling`'s
  `dryRound`, `dryRoad`). Its shore wanders like any other, up to 20 and 8 C farther out, and is round where two pieces
  meet. A water that comes within 8 C of it and is smaller than 800 square units (28 by 28 C) goes, so no scraps are left. The
  ground there is what lies beside the water. The old map drew Rainford and its road on top of the Floodplain's water; a model would stand in it. A road with a
  bridge goes over the water as before and ends on dry ground.
- *Water.* What touches the sea lies at 0. Every other water is one lake with **one height**, worked out for the whole of
  it, however many tiles and regions it goes over: the lowest ground of its shore. The ground comes down to each water near
  it, to all of them together where there are several.
- *Rivers* lie 8 m deep in a bed that never rises on its way down; the higher end is the source.
- *Heights* of two regions blend over ±300 C, their grounds over ±70 C (GM4-75).
- *Holes.* Where a region's picture has no ground for a place on land, the place takes the picture's nearest, and **the
  bake says so**: how many places, where, in which tiles. On 2026-12-24 the Summit had 3,685 and seven others between 2 and
  230. A new region with a hole in its picture shows there.
- *The Stoneveil* (GM4-76): the three pictures are laid into one frame by `lies` in their descriptions: High Stoneveil and
  Summit evenly over their whole height, the Foothills only in their northern third. The typical jump of the heights at the
  two seams falls from 586 and 831 m to 127 and 227 m, which the blend evens out. No coast cell, road point or town moves
  (`TheStoneveilIsJoinedAndNothingElseMoves`).
- *Where there is no tile* lies the sea's floor (`ContinentTiles.SeaHeight`, `SeaShore`, said nowhere else), and every tile
  beside a missing one ends in just that.

**How grounds are mixed** (GM4-75, "C: a soft blend"). A sample has the grounds of the three regions with the greatest
weights and how much of each is seen, in 255ths that come to 255.
- With three regions or fewer each is seen as its weight is of them all. Where a fourth has weight, as much as it has is
  taken from each of the three, so one goes out before another takes its place and no line is left. That happens at
  two corners of four regions, at −2,019, 3,749 and −1,971, 5,368 C.
- How fast one goes over into the other is the painted border's: most of it within 140 C, and where the line they meet at
  wanders quickly, within 20. The steepest place, between High Stoneveil and the Summit, changes by 55 of 255 parts from a
  sample to the next; where three meet it is 42 at most, but for the two points where four do. That is a slope, not a step:
  with the way from each sample to the next walked in 64 pieces, over the whole continent, no piece changes by more than 0.9
  of the 255 parts, where a step would stay whole in one (again but for the points of four).
- So a tile has one, two or three grounds a sample: of the 246 tiles 106 have a second and 11 a third (`GroundPackTests`).
- Under deep water (over 12 C from the shore) a sample has the heaviest region alone.

**The smaller levels** (six, 256 to 8 samples a side) are made when the game loads. Heights, distances and *weights* of a
sample come out of the nine round it, the middle counted four times, the sides twice, the weights only of those on its
side of the shore; then the same rule picks the three. A region's ground is its most frequent among the four samples it takes
the place of. So a border neither jumps nor moves: from one level to the next a region's weight changes at a place by less
than 0.04, 0.08, 0.16, 0.24 and 0.4, and over a whole border not at all (`ABorderStaysWhereItIsFromLevelToLevel`). The last
two are levels whose step (45 and 90 C) is as wide as the border: **B6 blends the weights of two levels** as it morphs their
heights, and nothing flickers.

**What the next steps need to know:**

- **B6, the mix in the shader,** just as the pictures the user approved were painted. The order of a sample's grounds is that
  of the regions' ids and says nothing; everything goes by region. For each pixel:
  1. *Each region's weight:* its shares at the four samples round the pixel, 0 where it isn't among a sample's grounds,
     evenly between them (bilinear).
  2. *Each region's colour, for itself:* its ground is voted by the nine samples round the pixel (weights of a quadratic
     spline, the place bent by about one sample of noise, a little noise on the votes), but only by samples that have a
     ground of this region; then the ground's tone in the look's colours; then what is painted on it by kind, the fields
     among them, each field whole or not at all by the region's own ground in the field's middle.
  3. *The mix:* the sum of colour times weight over the sum of the weights, **in the sRGB values as they are, not in linear
     light**.
  4. *After it, on the mixed colour, in this order:* the broad flat patches (± 3.5 %), tufts and flowers by the weight of the
     green ground under them, the hills' light and shadow, water with its lines, rivers, roads.
  So a field at a border fades out, half seen where both regions are, as in the picture beside the road. In a tile
  without second grounds step 1 and 3 fall away.
- **D2, D4, whose ground a place is.** Speeds, zones and names go by the rules' `RegionAt`, never by the tiles. Trees, rocks
  and other small things take their region by the weights: a number between 0 and 1 by the place alone, held against the
  weights of the two or three regions one after another. So the woods of one region thin out into the other's
  instead of stopping at a line. The chosen region's own rules and density then hold.
- **C4, D8, winter:** where a region turns white (GM4-72), the white is part of its own colour in step 2, so it follows the same
  weight and fades out over the border.
- **D4, hamlets** stay as B4 left them, single houses by cover. D4 decides from which zoom houses are seen on the new map.
- **When the land grows,** three tests that hold today's land say so: `TheLandsPictureIsTheOldLandCellForCell`,
  the number of tiles, and the old map's oracle where the new land lies. Change them to the new land with the region.
- **A mod** that moves land, a town or a road, or adds a region, must be baked (`packer bake --mod`); the pack then gets only the
  tiles that differ. Land without a tile isn't a hole: the game makes a plain one while it loads.

**Open points:**

- **The editor's download can't bake:** `Assets/Ground` (10.9 MB) isn't in it, so a modder with only the editor has no
  sources for the game's regions beside theirs. Shipping them with the editor would solve it. A question for the user later;
  nothing is built for it.
- **C3:** between the River Aster's end in the Foothills and its beginning in the Alder Vale lie 216 C without a river, as in the
  old game.
- **C3, C6:** Seabridge's harbour lies about 390 C from the nearest water, in the old game as well. Decided since: the sea gets a
  bay up to it (GM4-138), which D2 makes.
- The straight edge of the dunes in the Saffron Expanse is in the old game's own picture (D9 or D10, if it disturbs).

**Tests** (74 new of the game; the editor's take the two new kinds and the pack in): `ContinentBakeTests` holds a dozen tiles
of the real continent against the rules, the regions' sources and a second, slow reckoning without tiles (`OnePieceGround`),
and small worlds with lakes, rivers, holes and frames of their own; `ShoreLinesTests` the distances against every piece of
the shore; `ContinentTilesTests` the edges, the smaller levels and the slopes; `LandGrowthTests` that no cell of the old
land changes and what is refused; `GroundPackerTests` the commands, `GroundPackTests` the committed pack: nothing a hero comes
to lies in the water. 106 mutations, all killed, 4 of them only after tests were mended or added: a hole under water, two
waters that touch by a corner inside a tile, a river's bed where it meets a lake, a frame laid upside down.
`make-ground-pack.sh --check`: all 246 tiles the same bytes. The bake's tests go over 3,000 MB when `ContinentBakeTests` runs
beside `ContinentTilesTests` and `LandGrowthTests`; by itself it needs up to 2,830.

### B6: instances, culling, the continent's ground

**Part 1 done (2026-12-25, the branch `gm4-renderer`): G1, G2 and G13, in the engine alone.** `Docs/Renderer-3D.md`, "Instances",
"What a view leaves out" and "Instances, what they cost", says how it works; for the steps that build on it:

- **C3, D4, C4: things that stand in many places** are an `InstanceBatch` a thing, made once from the baked placements
  (place, turn, size, tone, rank), and `Model.Draw(items, batch, palettes, shown:, fade:)` each frame: one draw a material. The
  tones a batch's instances count to are whole palettes (`MapPalettes.Of` for each of the region's looks), so one tree stands
  there in seven blossoms. A batch is one region's: its palettes are.
- **The levels** of a model are drawn from one batch, by the level's own `Model`: the placements are the same.
- **Buckets** hold about 32 instances, not a fixed 45 C: that follows the density. Between 16 and 256 a bucket it makes no
  difference worth naming.
- **Thinning by zoom** is `shown` (the share drawn, by rank) and `fade`: a tree grows from nothing while the share passes over its
  rank. It can't be blended in: the ink would line every sample of it. (To be shown to the user with C4 or D4.)
- **What a turning part needs** (a mill's sails): the same batch with the sails' node turned; its boxes are worked out anew each
  frame, for every mill, so sails go in a batch of mills alone.
- **The ground's patches (part 2)** must be given the bounds of their displaced ground (`DrawItem.PosedBounds`); the shadow maps' fit, the
  casters and the camera's culling go by them.
- **The estimate held:** 16,000 trees of 60 triangles take 1.2 ms and 2.5 ms of shadows at 1400 × 800, of 150 triangles 1.7 and 7.1 (estimated: 0.9 and 2.8,
  2.1 and 7.1); at a display scale of 1.65 2.6 and 2.6, 3.3 and 7.2.

*Part 2, the ground (G3), not done yet.*

### B7: the window's pictures

*Not done yet.*

### B8: the window

Done 2026-12-24. The map's window in all its states, over a flat stand-in for the land. It shows the hero's saved world
and moves nothing yet: the sheet's Map button stays disabled until D1. The command `open-map` opens it
(`--run open-map` from the command line).

**Where:** `Game/Statventure.Game/Screens/Map/`: `MapScreen` (the window, the mouse, the keys; `MapScreen.Show.cs`: what
it shows), `MapMarkup` (the old markup with its ids and classes, so `game.css` draws it as the old one), `MapTexts`
(every text), `MapKeys` (which key presses which button), and the three seams `IMapTravel.cs` and `IMapView.cs`.
`Assets/UI/styles/map.css` has only what the port changes.

**The three seams.** The window asks them and changes nothing itself. Each is a property of `MapScreen`, set before
`Attach`; what stands there until then does nothing, and whatever can't be done is off, not only without effect.

| Seam | What it is | Filled by |
| --- | --- | --- |
| `IMapTravel` | the world now, the minute shown, travelling or not, the trip under way; set out, go on, stop, clear, speed, carriage, board; `Changed` and `Said(text)` | D1, D2; until then `StandingTravel`: the saved world, `Works` is false |
| `IMapCamera` | where the view is, following, what zooms still go; zoom, whole map, follow, pan, frame a way | `MapCamera` (C2) |
| `IMapView` | draws the land in the window's `surface`: open, show a `MapSight` (world, minute, trip, its share), point at a caravan's road, close | C3 to D5; until then `FlatMapView` |

`MapScreen.Weather` gives the weather's name, null for a clear sky (D6).

**For D1 and D2.** `WorldClock` fits behind `IMapTravel` as it is: `World` is its `Now`, `Travelling` whether it has a
`Travel`, `Trip`, `Shown` and `ShownMinute` are its own. The tests do it so (`ClockTravel` in
`Tests/Statventure.Game.Tests/Screens/MapStage.cs`), and nearly every test of the window runs on it. What the game's own
still needs beside that: `Traveller` with the hero's own travel bonus and classes, the refusals from `MapTexts`
(`NoGround`, `NoWay`, `CarriageStopped`, `CarriageStaysOff`, `CaravanUnpaid`), `Said` with `RouteSet`, `Entered`,
`Arrived` and the trips' lines, and `Changed` on every frame that moved something and when a trip begins (the caravan's
list closes on it). `Works` becomes true and the sheet's button is enabled. M then opens the map by itself: it clicks
that button.

**What it shows** is the old window's, but for these, on purpose:
- the date and the light from `WorldTime` (GM4-63), the light with the weather (GM4-29), the Alder Vale's levels (W23);
- "Whole map" (GM4-28), the scale bar up to 500 km, the frame of 18 px round the view, with the compass, the bar and the
  list as far inside it as they stood inside the view (GM4-40), the light × of the caravan's list (GM4-61), the
  carriage's switch coloured while it is on (GM4-101);
- **words of later milestones are left out, each with its milestone:** resting at 0 HP and "You can rest here." (GM6),
  quest markers (GM11), the pill "Boss · Lv 44" at the Church of Talos, which says "Safe" (GM13), the chance of an
  encounter in the zone's tooltip (GM10). So are 18 buttons (`MapKeys.All` names them).
- The compass's N is a letter over the drawing: the engine draws no text inside an SVG.

**It writes only what is different.** `Show` looks through everything at each save and each `Changed`, many times a
second on a journey, and writes a text or an attribute only when it has another value (`Writes` counts for the tests).
The caravan's rows are made anew only when they read otherwise. So the open list keeps its scrolling, its focus and the
row pointed at through every save, and nothing is drawn again for nothing. The view is told of a new `MapSight` only. The
destinations are made anew when the region changes and at each opening, since who is let in where goes by the classes.

**The keys** have the old listener's conditions: not with Ctrl, Alt or Meta, not in a field, not under another window,
not while held (but the arrows). A key does what its button would, so nothing for one that is off, away or covered.
- The speeds go by the key's place (`Digit1` to `Digit4` with Shift), so they work on every layout; the destinations'
  1 to 9 go by the character, as before.
- The arrows always move the view, wherever the focus is. Space only pauses the journey and takes it up again and never
  presses the button that has the focus; Enter does (GM4-28).
- Escape ends one thing at a time: the trip, the caravan's list, the map.
- During a trip only skipping it and closing the map work; the other buttons stay where they are, off. A click skips it
  once 0.12 seconds of it were shown, so the click that began it doesn't.

**The caravan's list in a low window** (GM4-100). Up to 820 px of height (`map.css`, the one place with the number) it is
a fixed box over the window's whole height. While it lies over more than the map (measured, not by the number):
- a click on what it covers goes to the list, and a key doesn't press a button whose middle it covers;
- Tab goes round in the list, and comes back into it from outside; made low with the list open, the window moves the
  focus into it. Buttons that still show work by click and key.
- In a higher window it lies in the map and all is as in the old game, where Tab goes on from the list into the rest of
  the window.

**How it is checked:**
- **The texts** by the oracle's module `map-window` (96 cases in the old game's own client): each region's header and
  numbered destinations; the location, zone and pill at a net of points in every region, on foot and with the carriage;
  42 states with every line and button; the refusals; the scale bar (`MapTextsTests`, `MapWindowOracleTests`).
- **The window at work** by `MapScreenTests`: the old browser checks' rows for B8, the seams, the keys, the list in a low
  window, and where frame, compass, bar and list lie (a comparison lets a frame 2 px thinner through).
- **The look** against Chromium: 18 states in both themes at 1 and 1.65 (`MapScreenFixtures`). A comparison masks a
  `surface` whole, and nearly everything lies on it, so 17 of the states have a plain box of the land's colour in its
  place and are compared everywhere (but the sheet's seal); "as it is" keeps the true surface, as the game has it today.

The four states of the list to look at when `map.css` changes: `map-caravans`, `-none`, `-poor`, `map-small-caravans`.

### B9a: the old themes' chords in their own key

**A deliberate difference from the old game** (the user, 2026-12-24, GM4-78): **"Correct them everywhere"**. In 46 of
the 55 old themes the background chords (strings, choir, organ) played in another key than the rest: the old composer
counts them from C, whatever key the theme is in. They now lie on the theme's own key, in every region's theme, every
battle's and every boss's. Melodies, basses, drums and tempo are as they were, the loudness within half a decibel.
`old-game/` still has the fault; the references take it out as they load the old composer, so the port is held to the
old game's music with this one place put right.

**For the merge:** the full themes' renders in the build cache (`audio-themes`, not in the repo) still hold the old chords. For the
46 corrected themes they have to be replaced by ones made with this step's harness (`make-theme-references.sh`, about an
hour), or `test-themes.sh` fails on `main` for those 46.

Differs from the design above in nothing: the question came up in B9, whose new pieces don't use such chords.
`Docs/Audio.md`, "The old themes' chords", has the rest.

### B9: six pieces of music

**What plays:** "What the Fire Remembers" on the start screen, a theme for each new region and one for the battles in each, all
seven written for this game and chosen by the user by ear (GM4-77, GM4-79 to GM4-82, GM4-85 to GM4-87). Which plays when is D3's:
`title`, `hollow-tors`, `starpit-plain`, `low-city`, and `combat@<region>` for the battles, as the old game names its own.

- They are records in `Assets/Audio/themes/`, packed into `audio.pak` by `make-music-data.sh` beside the old game's 55, and the
  library lists them after those. GM16's themes go the same way.
- `audio.theme` is at version 2: a theme may have a `seed`, which draws its chances anew. It is there so that a piece keeps the
  sound it was approved with when its draft's id becomes the region's.
- The Starpit Plain's two pieces are in E, a semitone above the region's draft (GM4-82): in E flat the held notes clash almost
  all through the four seconds of the crossfade to the Alder Vale. `New-Regions/starpit-plain.json` and `.html` say so now.
- **For D3:** the crossfade, the start screen's switch and which themes the audio warm-up renders are still to be set. After it each of
  the seven starts in 1 to 6 ms (`combat` 2 to 4), the title theme in 10 ms as the first piece of all.
- **For GM5:** the battle sounds go past the music's limiter. `Docs/Audio.md`, "The game's own themes", has the room there is.

**For the merge:** `audio.pak` and `data.pak` hold every theme and a check over every pack: make them again on the merged tree
(`make-music-data.sh`, then `make-data-pack.sh`). One test run then writes `editor-fixtures.json` again: two of the editor's
screens list the themes. The build cache's `audio-themes` needs the seven new themes' renders beside the
46 corrected ones (B9a), `combat@verdant-reach` from 28 renders (GM4-98), or `test-themes.sh` fails for them.

Differs from the design above in two things: the title theme is a seventh piece, and the records have the seed.
`Docs/Audio.md`, "The game's own themes", has the rest.

### B10: the climates as data

Done with A3 (its section above).

### C1: time, stepping, recovery, trips

Done 2026-12-24. What real time makes of a character's world, as pure rules: the clock, the hero on the way, the hourly
HP and Mana, the boat's and the caravans' trips. Nothing in the game runs them yet: that is D1's (the clock, the sheet,
saving) and D2's (the trips).

**Where:** `Game/Statventure.Game.Data/World/`: `WorldTime` (day, date, time, light, what lies between two minutes, real
time into the game's), `WorldTravel` (a journey), `WorldTrip` (a boat's or caravan's trip), `WorldRecovery` (what an
hour gives back), `WorldClock` (the running clock's rules, with `WorldStep` and `WorldEvent`). `ShopRules.Spend` is
`main`'s (GM6's step A5), word for word.

**The date** (`WorldTime`, made from `WorldTables.Seasons`): `Text(minute)` is "Summer 12 · 08:00", from the second year
on "Summer 12, Year 2 · 08:00" (GM4-63); `DateOf` has the year, the season with its id and the day. A new hero begins on
"Spring 1 · 08:00". The rest needs no seasons and is static: `DayOf`, `ClockOf`, `LightOf`, `HoursBetween`,
`DaysBetween`, `StockWindowsBetween`, `MinutesIn`.

**A journey** (`WorldTravel`) is made once, where the hero sets out, from the world and a `WorldRoute` that begins
there. `GoTo(minutes)` takes them to where they are so many minutes after that and gives the regions they came into;
`World` is the world then: minute, place, km, the points still to go, regions and caravans opened.

- **The same place and minute at any frame rate.** Everything follows from the time since the start, never from the
  frame before, and that time from all the real time since the speed last changed. So one step, 144, 60 or 5 pictures a
  second and uneven ones give the same world to the last bit: 79 journeys, in clear and in bad weather. The old game
  stepped from where the hero stood, each frame cutting the way into new pieces, so its times hung on the frames (by up
  to 2 minutes in 814).
- **It ends exactly at its end:** the clock shows the start's minute and the way's minutes, and what is left of the last
  frame is no time.
- **What isn't the same to the last bit:** a journey saved and taken up again (its ground is taken by pieces of 5 C from
  where the hero stands: within 2 minutes on 3,700), and a region's corner shorter than such a piece, which is noted
  only when a frame ends in it.
- **Bad weather** (GM4-P11) is a function, `WorldSlowdown(place, minute, onRoad)`: the share of the speed that is left,
  asked once for each piece at the minute the hero comes to it. None is given until D6; A3's
  `WeatherRules.Slowdown(kind, onRoad)` has that form already. `Walked` is the time without what the weather cost: what
  `WorldRoutes.Replan` and `WorldRoute.At` want.

**A trip** (`WorldTrip.ByBoat`, `ByCaravan`; null where there is none) has its hours, fare, the length of its picture (5
seconds; a caravan's 4 to 8 by its km) and `Made`, the world after it. Nothing changes until its picture ends; then the
fare, the hours with what they give back, the place, the count, the end of the old journey and the waiting carriage come
in one change (GM4-28). So a game that ends hard in the middle has lost neither fare nor time.

**The clock** (`WorldClock`, one for each open character). It is driven by hand and changes nothing itself: it is given
the open save and answers with a `WorldStep`.

| Asked | What it does |
| --- | --- |
| `Pass(save, real)` | time passes: on the way 36 minutes a second, at most 0.2 seconds at once; standing one minute in 2 seconds, whole minutes only; both times the speed 0.5, 1, 1.5 or 2; on a trip only its picture goes on |
| `SetOut(save, way, …)` | a journey begins, is taken up again or takes another way; null when it can't |
| `Board(save, trip)` | a trip's picture begins; false when it can't: on the way, in a battle, without HP, without the fare |
| `Stop(save)` | a trip is made at once, a journey pauses: for Esc and a click during a trip, for closing the map, leaving the character and quitting |
| `ChangeSpeed(save, speed)` | keeps the part of a minute that has passed; null when it can't |

- **It stands** while the function it was made with says so (a battle, a hidden window): a journey then stops where it
  is, and the part of an idle minute is gone, as in the old game. With no HP left a journey stops too; standing the hero
  gets better.
- **During a trip** `SetOut`, `Board` and `ChangeSpeed` refuse (GM4-28), no idle time passes, and `ShownMinute` runs on
  with the picture.
- **What it tells** (`WorldStep.Events`), in this order: `DayChanged`, `HourPassed`, `StockWindow` (each once a step,
  with how many: a trip crosses many) and `RegionEntered` for every region.
- **When to save** (`SaveDue`): every 0.7 seconds on the way, on arrival, after a trip, at each idle minute, and
  whenever there is something to tell. `step.Into(save, context)` is the change: the world, the fare, and HP and Mana
  for the hours between the save's minute and the step's, so no hour can be given twice or forgotten.

**For D1.** Each frame, and before anything is asked of the clock (a click, another speed, closing the map), give it the
time since the last call, as the difference of two `TimeSpan` readings of the event loop's time. Then:

```csharp
var step = clock.Pass(session.Current!, now - last);
if (step.SaveDue)
{
    session.Change(save => step.Into(save, context));
    foreach (var e in step.Events) …   // told after the save: who listens finds the new time in it
}
```

- The map draws `clock.Now(save)`; it is ahead of the save by at most 0.7 seconds.
- A saved journey is taken up with `World.Resumed`, then `routes.Along(World.Standing(), World.Route, traveller)` and
  `SetOut`. Another bonus on the way: `Replan(travel.Way, travel.Walked, traveller)` and `SetOut`. The held mouse:
  `steered: true`, so its many ways aren't each saved.
- **`Session.Saved` comes every idle minute once the clock runs,** every 2 seconds (at double speed every second). The
  sheet, the inventory, the catalogue and PR 25's two shop windows draw themselves anew on it: they should do so only
  when the hero has changed, or an open list loses its scrolling and its focus.

**For the shops** (pull request 25, `Screens/Shops/TownShops.cs`):

- `Minutes` is the save's `World.Minute`, set after every step that was saved, and once when a character opens. Its
  setter makes an open window look again, and that is what the event is for: at 00:00 and 12:00 a step with
  `StockWindow` is due, the save has the new minute, `Minutes` gets it, and `StockUp` finds the new window. Nobody has
  to listen to the event itself.
- `Busy` is `() => clock.Busy || session.Battle != null` (and GM10's waiting encounter), and it is set anew, which tells
  the windows, when a journey or a trip begins or ends. A paused journey isn't busy: as in the old game a hero who stops
  in a town trades there. `Place` is then the town they stand in, and none while `clock.Busy`.
- The length is the data's: `new WorldClock(continent, stands, goods.WindowMinutes)`. Without it 720
  (`WorldTime.StockWindow`, the same number as `StockRules.WindowMinutes`).
- Rest (GM6) is one change of its own: the world 600 minutes on, `WorldRecovery` for its hours, the fare. It needs an
  event for the hours it crosses, so it goes through the clock; the method for it comes with it.

**Otherwise than the old game, on purpose:**

- A journey's minutes don't hang on the frames, and what lies between two frames is noted: one long step past Alderkeep
  opens its caravan, one over the Verdant Reach's corner enters it.
- A journey no way leads to never begins. There the hero walked to the shore, and "The way is blocked." A `WorldRoute`
  has no such piece, and the ground doesn't change under way, so nothing can block one.
- For the same reason the carriage never stands on ground it can't drive, so nothing switches it off on the way: every
  piece of its way was looked at. The old check asked at the hero's very place, where the last units before a wood could
  switch it off on a way that was allowed. **For D2:** W34 wants it switched off "only when you steer it into rough
  ground yourself". That is a held mouse over a point no way for it leads to; the old game answered "No way a carriage
  can drive leads there" there too and never did what W34 says. With the clock it is `Stop`, the carriage off in one
  `Change`, the way on foot, `SetOut`; the carriage's switch on the way is the same with the way for it.
- The fare is taken at the trip's end; quitting makes the trip; the idle clock stands meanwhile (faults 2, 7 and 8).
- New goods every 12 hours instead of 6 (GM6-3).
- An hour, a day, new goods and another region are saved at once, not up to 0.7 seconds later.
- A carriage that waits at another port isn't brought along by the boat. There it would have jumped to this one, but the
  world has only one such port.
- The clock stops at the last minute there is (10⁹), which there was only held to when a save was opened.

**The flaky `map-speed` check: its cause.** It lets the hero travel for half a second of real time and wants the game's
minutes within 25 % of 36 a second. But the clock counts less than that half second, always, and on a busy computer much
less:

- The time from the click to the first frame, the first frame itself (it counts 0) and the time after the last one are
  in the check's half second and not in the clock's: 20 to 70 milliseconds, 4 to 13 %, on this PC with nothing in the
  way.
- A frame counts at most 0.2 seconds, by the old rule. What a hitch takes longer is lost to the clock and not to the
  check.

Measured in the old game with one hitch put into each run: none 0.88 to 0.97 of the time, 200 ms 0.87, **300 ms 0.70**,
400 ms 0.58. So one hitch of about 0.3 seconds (another program, a garbage collection) fails it, and run alone it
passes. Nothing is wrong with the clock. The port's tests give the time by hand and have no such limit; the capped step
is tested as a rule of its own.

**Checked by:** `WorldTimeTests` (143 cases of the old clock: every minute of a day, moments out of range, real time at
the four speeds; 108 of the 110 heroes of its recovery, the other two have half an HP, which the port's sheet can't
hold; the date), `WorldTravelTests` (974 steps of the 80 old journeys, each from where the one before ended: the same
minutes, places and km within 10⁻⁸, the same regions, caravans and points left; three journeys into water have no way
now; steps of any size), `WorldTripTests` (the 11 trips of the oracle with hero, purse, carriage and clock after them;
the 16 cases of paying), `WorldClockTests` (each rule above; a trip over midnight, over new goods and into summer; a
trip over a border and a journey paused before one with the map closed). 41 tests, 115 mutations, all noticed.

### C2: camera, mouse, names and marks

Done 2026-12-25. The view of the map moves, the mouse works on it, and the names and marks lie over the land. The land
itself is still B8's flat stand-in, and nothing travels by itself before D1.

**Where:** in `Game/Statventure.Game/Screens/Map/`: `MapCamera` (`IMapView.cs` has the seam's other parts) and
`MapInput`, both without a document; `MapOverlay` with `MapNames` (where names go far out); `MapScreen.Mouse.cs`, which
ties them to the window. `WorldTrip.Course` (`Game.Data`) is the way a trip's picture takes. `Assets/UI/styles/map.css`
has the marks' look, `Assets/UI/cursors/` the gauntlets.

**The camera** has the old one's rules and numbers, held to them by the oracle. What to know:
- `MapLook` is all a mark's place and a click hang on: the point in the middle, the scale, the size, and the scales at
  which a region and the whole continent fill the view. A click is `ToLand`, a mark's place `ToView`.
- The limits are the regions' own bounds with 900 C of sea, so they grow with the data. "A region" is the middle one by
  size, so one that is much larger or smaller doesn't change every zoom.
- The zoom is kept as a multiple of a region that fills the view, so a window of another size shows as much land as
  before.
- Following goes by the time passed (`1 − 0.82^(60 · seconds)`): the same at 30, 60 and 144 frames a second.
- **For C3: the view can lie past the continent's edge,** but only with the part the caravan's list covers (`Frame`'s
  `covered`, GM4-130). Without that 44 to 84 of the roads, by the window's size, went under the list.

**The mouse.** A click sets out. The left button held 180 ms steers: the hero gets a new way every 150 ms, if the
pointer's place on the land is another by 6 C. The right or the middle button drags the view, the wheel zooms round the
pointer, and with Shift or sideways it moves the view. A click into a town leads to its middle once the hero has been in
its region. Water, and ground no way leads to, is refused in the line below the map. Otherwise than in the old game, the
wheel over the caravan's list scrolls the list. While steering, `IMapTravel.SetOut` is told so (`steered`), and the save
waits until the button is let go.

**The marks** lie in one box that moves with the land, so panning writes one line; they are placed again only when the
zoom changes. Everything is put on whole device px. What is out of view is hidden, and Tab reaches only what has its
middle in view. Enter on a mark does what a click does. When a region is entered the marks are made anew, and the focus
goes on to the same settlement's.

| Zoom | What has a name |
| --- | --- |
| from 0.9 of a region that fills the view | the landscapes in capitals (GM4-132), waters as written, settlements with their kind, sites, "You" |
| farther out | regions and castle cities |
| over the whole continent | regions; a castle city while it is pointed at or in focus (GM4-128) |

**From which zoom on the cities' names stand there by themselves.** The old map has no step for it: there they always
show. Here they show from one step of the zoom's buttons (1.5 times) nearer than the whole continent, as soon as all of
them and all the regions' names have room at once, and at every nearer zoom. In the first window (1440 × 960) and larger
that is the first step, in windows 1000 × 700 and 1280 × 720 the second.

**Where the names go far out** (`MapNames`). Each region's name has 357 places round its point, in two lines and in one.
It takes the cheapest: near its point, on its own region's ground, on no other name and, where possible, on no city's
model. The places are found once for each step of the zoom and kept, so names don't jump about while the wheel turns: a
region's name keeps its place on the land, a city's its place at the model. Where the cities' names wait, the name of
the one pointed at stands below its model, or above or beside it, wherever no region's name and no frame is. All 20
regions' names have room, but for 3 or 4 of them over the whole continent in windows about 700 px high or lower.

**The hero's marker** shows the race's emblem (GM4-41, pictures at 29 and 48 px); a mod's race without one shows ✦.
During a trip it is away.

**"The" in a sentence** (GM4-133, GM4-134): `WorldNames.Within`, for every name in the middle of one: "Entered the
Verdant Reach.", "Along the road into the Verdant Reach to Greenwatch", "Rough ground for a carriage: the Swallows." At
a sentence's beginning and alone (the header, the lists, the ground) a name keeps its capital. The old game had such
names only for regions and wrote the first two with a capital: the one difference from its texts here, which the
comparison asks for by name (`MapTextsTests`).

**Otherwise than in the old game, on purpose:** GM4-128 to GM4-130; GM4-134; a far city's name is at least 11.5 px
(GM4-61); a boat's course is tried at the old map's 88 points, and its trip is framed by its two ports, as before; the
three gauntlets (GM4-42).

**What it costs** (Release, 1440 × 960 at 1, the most names in view: 23 marks, 385 letters): 1.1 ms of the processor's
time a frame while the view pans, 0.2 ms of it for the ink round the letters, and nothing measurable on the card. The
first time the zoom reaches a step the names' places take 2 to 5 ms, any other zoom 0.1 to 0.3 ms, a frame of the same
zoom 0.01 ms.

**Turned names in the engine.** Three names run along their water (River Aster in two regions, The Azure Sea). The
engine drew their letters upright along the slanting line. Before, only signs like a window's × had been turned, where
it hardly showed. It now makes each glyph with the matrix, as Skia does (`Docs/Compositing-Port.md`, "Turned text").

**How it is checked:**
- **Beside the old map** by the oracle's module `map-camera` (65 cases in the old game's own client): the camera after
  buttons, wheel, dragging, following and framing; which kinds of names there are at each zoom, how large they are and
  where; the mouse's timing; the courses of the boats (`MapCameraTests`, `MapMouseTests`, `MapOverlayTests`).
- **Names far out** with all 20 regions in seven sizes of the view, and with two neighbours alone, in thirds of a step
  from the whole continent on: none lies on another, and the approved places of GM4-128 are held to the px. One is
  another: Gloamfen Marsh stands in two lines there, since Canopyhold's name, which it made room for, is gone.
- **Clicks:** the middle of every settlement and site at 24 zooms is its own. **At work:** marks keep their element and
  their focus while the clock draws, and nothing is written when nothing changes.
- **The look** against Chromium: `MapScreenFixtures` has seven more states (nearest, a mark in focus, between, the whole
  continent with and without a city in focus and in the smallest window, no emblem), and all 25 states were captured
  again with the names in them. The engine's `TransformPaintReferenceTests` has two fixtures of turned text.

### C3: water, shore, rivers, roads

*Not done yet.*

### C4: the map's look, patterns, upright models

*Not done yet.*

### C5: parchment and the layer over the ground

*Not done yet.*

### C6: models by hand

Done 2026-12-23, outside the repo: the builders of 55 models, looked at by the user in batches. Approved with the question
tool, each time the recommended option: the trees (GM4-64: nine kinds in three shapes, four closed crowns, four seasons), the
castle city and the town with the regions' colours and winter (GM4-65), the three sites (GM4-66), the ferry and the caravan's
wagon (GM4-67), the built landmarks (GM4-68), the Abyssal Rift and the lake of fire (GM4-69), and the new regions' landmarks
(GM4-70). C7 brought them in as they are.

### C7: the map's models and their colours

**Done 2026-12-24.** Part 1, step C6's models, 2026-12-23; part 2, the small scripted ones, and part 3, the regions' towns,
2026-12-24.

**The models.** `Tools/Models/map/` holds the approved builders unchanged (step C6's `maptrees.py`, `mapplaces.py`,
`maplandmarks.py`; part 2's `maprelics.py`, `maprocks.py`, `mapground.py`, `mapbuildings.py`; part 3's `maptowns.py`; the tones of
parts 2 and 3 by region and season in `maptones.py`) and `build.py`, which exports them; `Tools/Scripts/make-map-models.sh build | check | glb | sheets`
makes them into one pack, `Assets/Packs/models-map.pak`: `models/map/<family>/<name>-<near|mid|far>`, 157 models at three
levels, 471 entries, 3,151,366 bytes; the families are trees (31), towns (28), buildings (19), houses (18), landmarks, relics
and rocks (17 each) and ground (10). A level is a model of its own, not a part of one: the map draws thousands as instances, all of one
model and one level in one call, and a mod may bring a thing with a single level.

- **As approved, but upright.** The approved pictures leaned the models for the map's camera (50° down, heights at 0.85). The
  models are upright and unscaled, in a region's own units, the foot at the origin, the front to the south; the lean is the
  camera's (GM4-32), `diag(1, 0.85 / cos 50°, 1 / sin 50°)` in the engine's axes. The normals and the cut of bent faces into
  triangles are taken from the leaned model, so leaned again it is shaded as the user saw it: against the approved builders'
  own pictures, every model at every level, at most 85 pixels of a picture differ by more than 16 of 255, and by more than 58
  none (part 2's, 15 pictures of 1890 × 1020: at most 133 and 70; only names of slots differ from the approved builders, no
  corner and no colour; part 3's, 97 pictures of 900 × 828: at most 32 and 50, corners and colours the approved ones).
- **A settlement's garden has slots of its own** (`garden1` to `garden3`, `lawn`, on every castle city and town). A regional
  look changes the hedges between a town's houses and not the woods outside it, as in the approved pictures, where both had
  one name. The seasons change both.
- **A mill's sails are a part of their own** (the node `sails`, its middle at the hub; the towns' and the windmill), so that D5
  can turn them (GM4-37). Five towns have something else at their edge and no such node (GM4-106, GM4-107, GM4-122 to GM4-124).
- **What has no ink lines says so itself** (the node's `ink`): grass, flowers, reeds, snowdrifts, dunes and the fields as a whole;
  as a part of its own, the node `plain`, the light on a pool, the rows and beds at four houses and tents and in the Hollow Tors'
  settlements, the floor of a ruin, a pier's seams, a claim's rope. The approved pictures drew them so: at true size a line is as wide as a blade of grass.
- **A slot's name is its colour, for every model there is.** A look that colours `stone2` colours it on the castle and on a rock
  alike, so each name is one builder's alone. `build.py` stops when two builders name one slot (`check_slots`), and `MapModelTests`
  hold the same without Blender. The names of part 2's drafts that were taken already were changed, no colour was.

**The colours are data** (`world.look`, `Assets/World/world/looks/`; `Docs/Assets.md`, "The world's records"). A model's
materials are named slots (297 of them), and records say what a slot looks like. A look may name regions and seasons, and what
it names says what it lies over: everywhere (`trees`, `buildings`, `landmarks`, `relics`, `rocks`, `ground`, `houses`, `towns`), then a
region's (its kind of land: `lowlands`, `mountains`, `forests`, `deserts`, `coasts`, `dark`; its ground, which stone, grass, sand
and earth it has: fifteen from `alpine` and `snow` to `cinder-isle`), then a season's (`spring`, `autumn`, `winter`), then one for
both (none yet). So the season lies over the region's look (GM4-58), and the spires keep their region's colour in winter.
`WorldLooks.In(region, season)` puts them together, `MapPalettes.Of` makes the renderer's palette of it, and a look's `some`
is what only some of a thing's places have: spring's blossom, one broadleaf tree in seven (GM4-60), and one banner in two in the
other army's blue (GM4-89).

- **GM4-71 Which region wears which look: "A: by the kind of land (Recommended)"** (the user, 2026-12-23, the question tool).
  Lowlands: the Alder Vale, the Stormwake Hills, the Mirrormere Basin, the Starpit Plain. Mountains: the Stoneveil Foothills,
  the High Stoneveil, the Stoneveil Summit, the Hollow Tors. Forests: the Verdant Reach, the Verdigris Jungle. Deserts: the
  Saffron Expanse, the Deep Desert, the Crimson Divide. Coasts: the Sunward Coast, the Low City. Dark: the Gloamfen Marsh, the
  Bloodstone Coast, the Ancient Battlefield, the Duskpine Forest, Cinder Isle.
- **GM4-72 Where winter turns land and roofs white: "A: where it really snows (Recommended)"** (the same day). White: the
  Stoneveil Summit, the Duskpine Forest, the High Stoneveil, the Starpit Plain, the Stoneveil Foothills, the Mirrormere Basin,
  the Low City, the Verdant Reach, the Alder Vale, the Ancient Battlefield. The Sunward Coast, the Hollow Tors, the Gloamfen
  Marsh and the Stormwake Hills keep their summer colours in winter. Spring and autumn change every region but the deserts, the
  Bloodstone Coast, the Verdigris Jungle and Cinder Isle, which look the same all year.
- **That list is data and is never worked out from the climates:** `follows` in the looks `without-snow` and
  `without-seasons` names the seasons that change those regions. A region no such look names follows every season, one a mod
  adds too. A later change to a climate leaves the land's look alone (`AChangedClimateDoesNotChangeTheLand`).
- **Two looks at odds** (the same step, region and season, the same slot) are reported by the check in both files' words, and
  the drawing takes the later by its entry's name, so a mod never makes it depend on chance.

**What stands on the map** (`world.model`, `Assets/World/world/models/`, 121; 125 since D4): a thing by the name a region gives it
(`tree-broad`, `castle-city`, `lighthouse`, `house-alder-vale`, `town-low-city`), its shapes, each shape's models from near to far, how far apart
copies are laid where it is a piece (the causeway every 16, the drowned quarter every 30 by 30, a dry-stone wall every 8, a pier
every 4), and where the ground opens under it.

- **The openings** are the ones the approved pictures cut: 1.04 times the radius the builders' `HOLES` gives, so the numbers
  in the records are already the larger ones and nothing is added to them again. The Rift's is its line of 37 points, open to
  the north and south by 1.22 and 1.05 of its half width; its farther levels keep every second and fourth point, and the
  opening does the same (`every`), or the ground would end up to 9.3 units short of the simpler model's rim. Two slivers are
  left as they were in the approved pictures: 0.2 units at two places of the far sinkholes' rim, 0.12 at the near Rift's
  eastern tip.

**Part 2, the small models** (74 in 56 things; the user saw every one large, from every side and at its true size on the map):

- **GM4-83 The three samples** (the notched sword, the old grave, the ribcage): **"Approve (Recommended)"** (the user, 2026-12-24,
  the question tool, as all of the following).
- **GM4-84 Which sign the graves of the Battlefield and the Bloodstone Coast bear: "No sign".** Their stones are plain.
- **GM4-88 The other 14 relics and the grave without a sign: "Approve (Recommended)".**
- **GM4-89 The torn banners' colours: "Red and blue mixed (Recommended)"**: half of them each.
- **GM4-93 The 17 rocks: "Approve (Recommended)"**, with these choices: dark splinters violet on Cinder Isle and in the Deep
  Desert, red in the Crimson Divide, steel blue on the Starpit Plain; salt crystals pale green-white, so that they aren't taken
  for Starfall's blue shards; no harpy nests on the tors.
- **GM4-94 The ten ground models: "Approve (Recommended)"**, with these: only the pool has ink lines; flowers white, yellow and
  pink in the lowlands, violet, blue-violet and white in the mountains; pools teal, on the Bloodstone Coast dark red.
- **GM4-95 Whether the towns differ from region to region: "C: own houses inside (Recommended)".** Each town is built of its
  region's own houses; church, windmill and fountain stay; no houses in a ring round the towns. Part 3 is that.
- **GM4-96 A house for seven more regions: "Yes, seven more (Recommended)"**: the High Stoneveil, the Hollow Tors, the Starpit
  Plain, the Low City, the Verdigris Jungle, the Bloodstone Coast and Cinder Isle, which had none on the old map.
- **GM4-97 Whether the lone watchtowers are manned: "Depends on region (Recommended)".** Manned (`watchtower`) in the Alder Vale,
  the Foothills, the Stormwake Hills, the Verdant Reach, the Mirrormere Basin, the Gloamfen and the Duskpine Forest; empty
  (`watchtower-empty`) on the Ancient Battlefield and Cinder Isle, in the Crimson Divide and the Verdigris Jungle.
- **GM4-99 The houses, tents and other small buildings: "Approve, darker Verdant roof (Recommended)"**: the green hall of the
  Verdant Reach has a darker roof, so that it stands out from the ground.
- **GM4-104 The fields through the year: "A: With the seasons (Recommended)"** (the user, 2026-12-24): the corn green in spring,
  golden in summer, stubble in autumn; the greens young in spring, brown rows in autumn; snow in winter where the land turns
  white. Only the colours change, so the sheaves lie in spring as small heaps of earth. In the user's picture the Verdant
  Reach's ground in spring and autumn was the worker's estimate, moved as the Alder Vale's is.
- **GM4-105 The first three towns (the Alder Vale, the Low City, Cinder Isle) and the first two's castle cities: "Approve
  (Recommended)"** (the same day). The other regions' are made the same way (GM4-121).
- **GM4-106 Cinder Isle's square and edge: "A: Fire bowl and kiln (Recommended)"**, in place of the fountain and the windmill.
- **GM4-107 The Deep Desert's square and edge: "A: Well and great tent (Recommended)".** The question was about these two only;
  its tents were a draft.
- **GM4-108 The ground behind the reference sheet of snowdrifts, dune and pool: "Medium background (Recommended)"** (the same
  day): #8c8578 for this one sheet, near black for all others, the limit of 4.7 as it was. Measured, the edges' mean
  difference and mean contrast on near black and on the mid tone: snowdrift-1 5.87 / 121 and 3.13 / 75, snowdrift-2 6.10 / 126
  and 3.32 / 78, dune 5.44 / 102 and 3.17 / 57, pool 3.08 / 67 and 1.93 / 43, the sheet 4.96 / 99 and 2.86 / 58; the plants'
  sheet 4.04 / 78 and 2.13 / 41. So the difference is about 5 % of the contrast on either ground. On near black no layout of
  the sheet's own passes (larger items 5.0, the snow alone 5.7, the rows apart 4.75). The user was told that the test gets
  about 1.7 times more lenient for these four models and still notices a shift of half a pixel (6.72).
- **Not pictured, taken from what was:** the grass of the Battlefield, Cinder Isle and the Duskpine Forest has the tones of the
  plants at that region's rocks and stones; the High Stoneveil's rocks and cliffs are the Summit's; grass is brown in autumn (as
  pictured), and in winter, where the land turns white, grass, plants at rocks and graves, flat tops of rocks and ruins, turf and
  the fields take the snow's tones of the approved pictures (the grass GM4-58's own).

**Part 3, the regions' towns** (GM4-95; 14 towns and 14 castle cities, `models/map/towns/town-<region>` and
`castle-city-<region>`): built by script (`maptowns.py`) from the approved plans of the town and the castle city, streets,
church, trees, walls and castle as they were, and in them the region's own houses. A house has three forms, each in three shades
and either way round, chosen so that neighbours differ as far as they can. No settlement has more triangles at any level than the
approved one whose place it takes. The user saw all of them, at true size and from near to far, and the towns of six of the regions
winter turns white in the snow.

What a town shares with its region's lone house: its colours (the slots have the same names, so a changed tone changes both; the
roofs' further shades are `maptowns.py`'s) and four parts of `mapbuildings.py` (the chimney, the Alder Vale's wing, the Low City's dome, the Duskpine Forest's roof). The other
shapes are simpler ones made for 25 pixels, in `maptowns.py`: a change of a lone house's shape has to be made there too, once for a
region, and then holds in its town and its castle city.

- **GM4-121 The towns and castle cities of the other 15 regions: "Approve (Recommended)"** (the user, 2026-12-24, the question
  tool, as all of the following). The Saffron Expanse has low clay houses between its striped tents, so that its castle city isn't
  a camp inside a wall.
- **GM4-122 The Saffron Expanse's square and edge: "A: Oasis and wind tower (Recommended)".** Its castle city has the pool too.
- **GM4-123 The Crimson Divide's (Amberpost): "A: Amber post and great tent (Recommended)".**
- **GM4-124 The High Stoneveil's (Cairnrest): "A: Cairn and beacon (Recommended)".** In winter the cairn and the beacon stay bare
  stone between white roofs (not in the user's pictures; their slots' tones as approved).
- **GM4-125 The Gloamfen Marsh's square: "A: Great lantern (Recommended)"**, in the town and the castle city; the windmill stays.
- **GM4-126 The water in the Bloodstone Coast's fountain: "A: Dark red (Recommended)"**, the colour of the region's pools and
  of their slot (`pool2`).
- **Which thing a region has:** `WorldTables.ModelIn(region, thing)` gives `<thing>-<region>` where the world has it, else
  `<thing>`. So a mod's region has the plain town until the mod brings a `town-<its id>`, and the plain `town` and `castle-city`
  stay in the pack for that. No code names a region.
- **What grows at a house keeps its colour while the fields change** (GM4-104): the herbs on the Hollow Tors' house and the bush on the
  Sunward Coast's had the greens' slot and have one of their own now, `herbs`, of the same colour, white in winter as the greens.

**For the next steps:**

- **D4, which way a thing may turn,** as tried in the pictures: a grave a few degrees to the east and freely to the west (turned
  farther east its face lies in shadow); snowdrifts at most about 20°, the dune 15°, long grass 20° (their shaded side stays in the
  east); plumed reeds 60° either way; everything else freely.
- **D4, where a thing may stand:** a crevasse, split ground and a pool only on level, even ground (their floors lie 0.03 to 0.05
  over it, and the ground isn't opened for them; D4 has them follow the ground instead, so a crevasse may lie on a slope); a pier runs from the shore along its own x, a piece every 4, a wall likewise, a
  piece every 8 (the Stormwake Hills' `hedge` of the old map); flowers in spring and summer only (GM4-58).
- **D4, what must stay clear round a town.** Numbers in a region's units from the settlement's middle, x east; a height h covers
  0.85 h of the ground north of it on the map (GM4-32's lean).
  - A **town** stands on an oval 13.2 to the east and west by 10.8 to the north and south, its outermost trees and houses reach
    1.12 times that (14.8 by 12.1). A **castle city**'s walls reach 21.2 by 18.5, with its towers 1.06 times that (22.4 by 19.6).
    Nothing that is strewn stands in there, its own half width added.
  - **To the south** a thing needs 0.85 of its own height more, as it is scaled, or it covers the first houses: at scale 1 a
    tree (up to 6.1 high) 5.2, a spire (8.6) 7.3, a tor (6.2) 5.3. That is worth most at a castle city, whose gate is in the south.
  - **To the north** a town covers the ground up to 13.4 from its middle and a castle city up to 23.0: what stands closer behind is
    half hidden, so nothing small (graves, bones, flowers) there.
  - **Roads** come into a town from the east and the west (its street lies at 0.3 south of the middle) and into a castle city through
    the south gate (x 0): no thing on them, nor beside them where it would cover them from the south. `continent.json`'s
    `keep.town` and `keep.castleCity` don't serve for this: they hold the land (water, mountains) off a settlement. The old map
    kept trees 2 units off a town's own circle, fields 14, hamlets 30, and thinned the closed forest over the 20 to 50 round it
    (`map-terrain.js` 227, `map-regions.js` 108, 123, 321).
  - What stands at a town's edge is part of its model, in the north-east at 9.6 east, 5.2 north (windmill, kiln, wind tower, great
    tent, council's tent, beacon; up to 6.4 high): no lone windmill or watchtower near it, or the town seems to have two.
  - Lone houses stay well away: the user chose "own houses inside" and no ring round the towns (GM4-95).
- **D4, how a thing is drawn:** grass and flowers cast no shadow; ground cover has no ink, so its batch takes the ground's id.
  `swell`, the ground round a crevasse, is to have the tone of the ground it lies on (the two regions with crevasses are white,
  and `snow` gives it their tone).
- **D4, a region names its own:** `town-<region>`, `castle-city-<region>`, `house-<region>`, `tent-<region>` (`WorldTables.ModelIn`), `watchtower` or `watchtower-empty`, `statue-bowl` in the
  Verdigris Jungle, `statue-seated` in the Deep Desert, `crevasse` in the High Stoneveil and on the Summit, `split-ground` in
  the Hollow Tors (the Stone Pavement's cracks, in its paler stone: the look's `some`). Which shape and which of two banners a place gets follows from the place's own number, so that it
  is the same each time.
- **D4:** the closed crowns have the most triangles far away: 80 for the broadleaf and the jungle crown, 20 for the pine and the
  duskpine one, against 16 to 48 for a single tree; near they have 301 and 336. Part 2's small models have at most 60 from afar.
  All models of the map together: 147,388 triangles near, 66,370 mid, 36,879 far; the largest are the castle cities (at most
  5,541, 2,454 and 1,615, a town at most 1,698, 889 and 649).
- **D4:** the Great Pyramid stands in the **Deep Desert**. It is built at its full size (166 units wide, 66 high), so B4's
  factor of 2.4 isn't applied to it again.
- **D4:** a `tree-*` has three shapes: which one a place gets is D4's to choose, and so is which places are the one in seven that
  blossoms; both have to stay the same each time the map is drawn. `world.scatter` and `world.feature` name a thing by plain
  text so far: a reference to `world.model` can be asked of them once the names are all there.
- **D5:** a mill's sails turn about the node `sails`, in nine of the 14 towns. The fires of Cinder Isle's square and the High Stoneveil's
  beacon glow (`fire`) and stand still: flames, if wanted, are effects. The smoke over Cinder Isle and the wisps of the Gloamfen are effects like the
  chimneys' smoke of GM4-37, not models, and D5's to make.
- **B6, D9:** `WorldOpening.Holds(point, level)` says where the ground is left out under a model.

**Checked by:** `make-map-models.sh check` (the pack byte for byte, on the PC); `MapModelTests` (what is in the pack, the
triangles, the colours of every slot in all 20 regions and four seasons against the approved builders' tables, the user's two
lists, the openings with no gap at any level); `WorldLookTests` (the rules and every check); `WorldModTests` (a mod with a tree
made in Blender, its looks and a season; six wrong ones left out); `MapModelReferenceTests` (every model at every level on
43 sheets against Blender's renders, the plain castle city and town in all six looks and in winter, the regions' own in their
region and eight in the snow, the fields in all four seasons, a rock, the grass and a ruin on all fifteen grounds, in autumn and
in winter). Two sheets are laid out otherwise than the rest: the towers lean 2° and not 3°,
where the far windmill's front lies on the very step between light and shade (0.315 against 0.314; upright, as the map shows it, it
is lit), and the snowdrifts, dune and pool lie on a mid-toned ground (GM4-108) with their rows apart, as a dune's shadow fell on
the dune in the row below. The limits are the parts' (Q157), unchanged. **Tests:** part 1: 76 new, all of the
game; 62 mutations, all killed, one of them only after its test was mended. Part 2: 29 new (28 of them the 14 new sheets');
20 mutations of the builders, tones and records' names and 11 breaks inside the packs, all caught, one only after its test was
mended (the new regions have no places in the records yet, so the Low City's missing house went unnoticed); `build.py` stops at
two builders' one name, at an approved slot drawn without ink and at a tone for no slot. Part 3: 17 new (16 of them the 8 new
sheets'); 20 mutations and 13 breaks inside the packs, all caught (one mutation, a colour a single step off, passes the models' test,
whose colours hold within 0.002, and is caught by the exact one). C7-COUNTS

### C8: the new regions' records and roads

Done on 2026-12-24 (the branch `gm4-regions`, on B5 and B2). The Hollow Tors, the Starpit Plain and the Low City are
records like the other 17 regions, exactly as approved (GM4-48 to GM4-52); no region is empty any more.

**What is in the records:**

- `world/regions/hollow-tors|starpit-plain|low-city`: name, texts, levels, start, two settlements each, roads, rivers,
  zones, painted names. Their retreat isn't set: each has a town that lets everyone in, so a beaten hero wakes there.
- A road more in the Sunward Coast, the Alder Vale, the Verdigris Jungle and Duskpine, the last of each. Nothing else of
  the 17 old regions or the 15 old links is changed (`TheOldRegionsAndLinksAreWhatTheyWere`).
- Five links more, with the orders 160 to 200: `alder-vale--starpit-plain`, `sunward-coast--hollow-tors`,
  `verdigris-jungle--low-city`, `duskpine-forest--low-city`, `hollow-tors--starpit-plain`. So the old roads keep their
  numbers on the map and the new ones come after them.
- `world/guides/<region>`, a kind of its own (`world.guide`, "Region guide"): the settlements and the ground in words, the
  carriage's drawn ways, and Featherfall Head as a place kept free (`world.free-place`). The layouts of a region, a place
  and a zone are frozen since A5 and have no field for these. Nothing in the game reads them yet.

**Where they come from.** `NewRegionConverter` (the game's tests) reads the approved files in `Docs/Game/New-Regions/`
over `OldWorldConverter`'s old world; `STATVENTURE_WORLD_DATA=write` writes both, and what later steps put into the
files stays. Three things in the files needed a decision:
- `landKind` "coast" is "water" in the records: the classes that read the land count the coast as Water
  (`Class-Rework-Features.md`, "Ley Lines").
- Four painted names (The Gulp, The Lostwater, the old cistern, The Kingswater) begin at their point on the approved
  maps; all names in the records stand by their middle, so these are moved by half their width.
- A straight piece of a road is one line, as it was when A6 measured it; cut into twelve, as the old modules did, five of
  the caravans' trips would be 0.1 km longer and one silver dearer.

**The old world is frozen for the tests** (GM4-P28): `OldWorldConverter.World` is the committed world with the old game's
regions and links in place of today's. The oracle's comparisons ask it, with all their numbers as they were. What today's
world does is held by the tests named below.

**The ground.** 14 of the 246 tiles changed. In the Jungle the new road runs between pools, which leave it dry (GM4-91);
the new regions' five rivers have their beds. The coast is the same everywhere: no point of water became land or land
water. The three regions stay plain grey until D9 brings their pictures.

**Journeys,** asked of B2's planner over the old world and today's; the 435 pairs of A6's table:

| | Same | Beside a new road (under 0.1 % less) | Quicker | Slower | A6, with the old planner |
| --- | --- | --- | --- | --- | --- |
| Caravans (55 pairs) | 45 | 0 | 10 | 0 | 45, 10, 0 |
| On foot, only the two ends' regions entered | 391 | 18 | 26 | 0 | 409, 26, 0 |
| By carriage, the same | 396 | 15 | 24 | 0 | 411, 24, 0 |
| On foot, everything entered | 340 | 13 | 58 | 24 | 388, 32, 15 |
| By carriage, everything entered | 369 | 18 | 46 | 2 | 399, 28, 8 |

- The caravans' ten trips have A6's km and fares to the last one. By road the same journeys are quicker as in A6, all
  through a new region, Ravenwatch by carriage for the first time among them.
- *Beside a new road:* B2's planner joins a road anywhere, so a way that crosses the first steps of a new road at Westport
  or Canopyhold gains up to two and a half minutes. The old planner knew only a road's points.
- *With everything entered* the numbers differ from A6's because B2's planner is another one (GM4-53): over the old
  world it already found better ways through the empty regions, and today it uses their roads together with the
  country. Every slower journey went over the once empty ground, flat and open then. The most is 2.5 % on foot
  (Millhaven–Lastlight 65.8 → 67.5 hours) and 1.3 % by carriage (Alderkeep–Lastlight 38.7 → 39.2). A6's worst are
  gone: Seabridge–Lastlight takes 92.6 hours on foot (A6: 97 → 119), Canopyhold and Southwatch to Lastlight by
  carriage are no slower.
- All six new settlements are reached from every place on foot, and by carriage from everywhere a carriage goes; only
  Cinder Isle needs its boat.

**The old working ids.** `uncharted-…` stands in `old-game/`, the oracle's references, the approved files (`replaces`,
`targetRegionId`) and the tests' converter, and nowhere in the game's data or code (`NoUnchartedIdIsLeft`). The port's
save (B3) holds only final ids, which the records have had since A5.
Saves of the old game can name one, and the port doesn't read those. A mod that names one is refused by the reference
check, as with any id there isn't.

**Joined with the other steps** (the branch `gm4-stack`, 2026-12-25):

- *B9's music:* the three regions play their own themes, `hollow-tors`, `starpit-plain`, `low-city` and `combat@…` of the
  same names.
- *A3's and B10's weather:* each has the climate of its name. A climate's spells can name the new regions' zones; none
  does yet.
- *B3, C1 and B8:* `ContinentOracleTests.World` and `WorldRoutesOracleTests.Routes` are the old game's world, for what is
  held to its answers, and for the clock's own tests, whose numbers are of its trips (Westport to Ravenwatch takes about 53 hours
  now, not 74). The tests of what today's game does (the session, the hero's world in the save, the map's window) ask `WorldDataTests.Continent` and `WorldRoutesTests.Routes`. The window lists one place to go to more
  where a road was added.
- *C7's towns:* the three regions' towns and castle cities have their own houses (`WorldTables.ModelIn`).

**What the next steps need to know:**

- **B8, C2:** the old names on the ground are written in capitals in the data ("COASTAL PLAINS"), the new ones as
  approved ("Stone Pavement"). C2 decides how they are lettered. The new rivers' names begin with "The", so a line
  made of "Crossing " and the name reads "Crossing The Lostwater".
- **C2:** numbered destinations: 4 in each new region, the Alder Vale 7, the Sunward Coast 5, the Jungle and Duskpine 3.
- **D4:** the camp in the Verdigris Jungle at local (760, 700) lies 15.9 units (1.7 km) from the middle of the new road;
  nothing else that stands alone is within 100. What is strewn keeps clear of the new roads by itself. Nothing is put
  within a free place's `radius`.
- **D9:** the regions have no `terrain`, `ground`, `scatter` or `features`. The approved files' `features` (sinkholes,
  pits, rings, bells, milestones) are not in the records; they are D9's source. Each zone's ground in words is in the
  guide.
- **GM16:** Featherfall Head is `world/guides/hollow-tors`, `freePlaces`: 61 km from the nearest road, 67 from the
  nearest town. The map doesn't show it.

**Tests:** `NewRegionTests` holds the records to the approved files, read there a second time, and A6's rules, each
shown to notice a copy of the world that breaks it (20 copies, A6's own among them: a road point past the map fails
instead of being dropped, a missing open way fails instead of being told). `NewRegionJourneyTests` has the table
above, the caravans' trips and every way to the new towns. `WorldModTests`: a mod changes the new regions like any
other. 41 new tests for four that are gone; 71 mutations, all killed. The full runs' counts follow (C8-COUNTS).

### C9: the sounds made

**The eleven sounds of the open map** (GM4-30), 18 patches in all, chosen by the user by ear (GM4-109 to GM4-120):

| Sound | Patches |
| --- | --- |
| Steps, hooves | `travel-step`, `travel-hoof` |
| The boat | `boat-waves` (held), `boat-swell`, `boat-creak` |
| The caravan | `caravan-wheels` (held), `caravan-goods` |
| Rain | `rain` and `rain-heavy` (held), `rain-drop` |
| Thunder | `thunder` |
| Wind | `wind` and `wind-gale` (held) |
| Hail | `hail` (held), `hail-grain` |
| A destination set, an arrival, a region entered for the first time | `destination-set`, `arrival`, `region-entered` |

- They are records in `Assets/Audio/effects/`, packed into `audio.pak` by `make-music-data.sh`; a mod replaces one with an entry of
  its name. The game's names for them are in `MapSoundNames`, apart from `SoundNames`: those are sounds of an action, played by
  `GameUi.Sound`, which skips a held one.
- **For E2:** nothing plays them yet. "The sounds" has every number the user heard them with. The map calls `SoundEffects` itself:
  `Start` for the seven held ones and thunder, `Play` for the rest.
- They are as loud beside the music as the user heard them at the first start's volumes. Change a volume in the table, not a
  patch: the patches are the ones approved, byte for byte.

**For the merge:** `audio.pak`, `data.pak` and `game-results.json` are made, never merged: run `make-music-data.sh`, then
`make-data-pack.sh` on the merged tree. The counts in `MusicLibraryTests` and `AudioMarksTests` add up from both sides. The
editor's screen `preview-effect` lists every sound by name, so its two pictures are captured again
(`make-editor-references.sh preview-effect`).

Differs from the design above in this: the waves, the caravan, rain, wind and hail are made of two or three patches each, and
every bed is started twice. `Docs/Audio.md`, "The map's and the weather's sounds", has the rest.

### D1: the running clock and travel

*Not done yet.*

### D2: boat, caravan, carriage

*Not done yet.* One more thing is D2's since 2026-12-25:

- **Seabridge's bay** (GM4-138, "A: A bay (Recommended)"; the user saw it as a painted preview on D4's page). Today the town at
  local (1270, 690) lies almost 30 km from the sea, with two piers and four boats on dry ground. The land's picture gets a bay that ends
  at the town's east side; the piers and boats lie in it, and the crossing to Cinder Isle starts there.
  - *The preview's outline:* rounds along a line, in the continent's units (x, y, radius), each going over evenly into the next:
    (4320, −729, 25), (4346, −731, 41), (4385, −730, 49), (4450, −733, 54), (4560, −752, 66), (4700, −780, 97). In the Sunward Coast's own units
    (x − 2484 and y + 1700, over 1.4) the first is (1311, 694, 18).
  - *Its shore* wanders by 5 · sin(x / 23 + 1.3 · sin(y / 31)) + 4 · sin(y / 17 + x / 47) C, up to 9.
  - *Its width* is so about 50 C at its head and 195 C where it opens into the sea.
  - *Its depth was never shown:* the preview had only the distance from the shore and painted the water by it, as the sea's.
  - *What hangs on it:* the land's picture (`Assets/World/world/land/continent.png`; `grow-land.sh` only adds land, so a bay needs a script of its own), the ground's tiles and the things
    (`make-ground-pack.sh`, `make-scatter-pack.sh`), the way and the time of the crossing, the roads into the town, which must stay dry, and the tests
    that hold the old land (`TheLandsPictureIsTheOldLandCellForCell`, the oracle's land).
  - *D2 removes `AwaitingTheBay`* in `ScatterPackTests`. The list names the two piers and four boats as standing on wrong ground; as soon as
    one of them lies right, the test fails until it is off the list. The piers and boats themselves stay where they are.

### D3: which theme plays

*Not done yet.*

### D4: where trees, rocks and ruins stand

Done on 2026-12-25 (the branch `gm4-scatter`, on C8 with C7's models). The records' fields, the pack and the commands are in
`Docs/Assets.md`, "Where things stand"; here is what the user chose, how the places are found and what the next steps need.

**The user's answers** (2026-12-25, the question tool, from a page with ten places beside the old map):

- **GM4-135 Where trees, rocks and ruins stand: "Approve (Recommended)"**, with what the page named: nine single things moved a
  little (below), some counts up to about a sixth off the old map's, the Foothills' 90 rocks gone. **One change came with it: in
  winter the deepest forest has no colour of its own** and turns white like the forest round it; its larger crowns stay. In autumn it
  is deep orange and red.
- **GM4-139 The Alder Vale's deepest forest in winter: "Pines stay green (Recommended)"** (the same day, from a picture of it). It is made of
  pines, as on the old map, and stands green in the white forest round it. So GM4-135's "white like the rest" holds for broadleaf; every
  pine on the map keeps its winter green.
- **GM4-136 How many weapons lie on the Ancient Battlefield: "B: Where the fighting was (Recommended)".** 4,096 in the trenches and
  round the banners and carts, with open ground between. (Not A, as many as on the old map and all over: 11,542 here, 11,906 there.)
- **GM4-137 Whether the deepest part of a forest looks different: "A: Darker and larger (Recommended)"**, in the Verdant Reach, the
  Alder Vale, Duskpine and the Jungle. (Not B, larger only; not C, no difference.)
- **GM4-138 Seabridge, whose harbour lies almost 30 km from the sea: "A: A bay (Recommended)".** The sea reaches the town, its
  piers and boats lie in the water, and the crossing to Cinder Isle starts there. **D2 makes it** (see there).

**Where:** `Game/Statventure.Game.Data/World/`: `ThingPlacer` (works out where a region's things stand), `Placement` (8 bytes a
thing, in buckets of 44.8 C), `WorldPlaced` (the record of a region's), `ContinentThings` (what the map asks: which are seen in a
view, at a zoom, in a season), `WorldStance` (how a thing stands, wherever it does), `WorldScatter` and `WorldFeature` (the
regions' rules and single things). The command is the packer's (`strew`), the script `make-scatter-pack.sh`.

**How the places are found,** region by region, from its rules and the baked tiles alone:

- *Whose a place is* at a border: by the weights (B5), one number for a patch some ten units across. So one region's wood ends in
  groups of trees among the other's, not at a line. A thing's whole room lies in its own region's patches, so no region has to know its
  neighbour's things.
- *How many:* the density times the cover's free places of 2 × 2 units. Free is what keeps the rule's distances from roads,
  rivers, settlements, water and the ground's edge.
- *Which:* the places are tried in an order of chance that hangs on the place alone. First a sixteenth of the things is set with wide
  room between them, then an eighth, a quarter, a half and all: the first are the ones seen from afar, evenly spread. That order is a
  thing's rank.
- *What needs the most room goes first;* single things before all, what lies round others (the weapons) last.
- *What keeps clear:* nothing stands on a road or in a river, in a town's or castle city's oval, on another's room or over an opening,
  and nothing tall before a road or a town, whose picture it would cover (C7's list). Split ground and pools lie on even ground only, crevasses
  on slopes that aren't steep.
- *The same bytes* on every machine, in any order, with any number of threads: whole numbers, sums, products and roots.

**The woods** (GM4-35, GM4-137). Crowns stand 4.2 units apart where the wood is closed, in its deepest part 5.9, there a third to a half
larger and darker. Closed are the covers `forest`, `old-forest`, `frosted-forest`, the three jungles, and `pine-forest`.
- *At a wood's edge* the crowns end unevenly (`ragged`, up to 5 units), and single trees go on into the meadow, fewer the farther out
  (`strays`, 16 to 18 units).
- *Two woods go over into each other* over 100 units, in groups of a few crowns and not tree by tree: by single trees the kind that is
  strewn first finds a place nearly everywhere, and the edge is a line again.
- *From afar* a thinned wood stays closed: the crowns left are drawn larger (`covers`, `WorldStance.SizeAt`), and none jumps up or away.
- *Pines* are closed only where the old map had one on every third place or more (`pine-forest`); round that they stand singly
  (`pine-woodland`, `open-pine-woodland`). In the Foothills that is 40 % of the old pine woodland. The Stormwake Hills' and the Foothills'
  thickest broadleaf woods became `forest` by the same measure.
- *Colours:* the deep crowns are things of their own (`crown-<kind>-deep`) with the light ones' shapes; their darker tones are records
  (`some` in the looks `trees`, `spring` and `autumn`). `winter` has none, so they take the winter's colours of their kind: broadleaf
  white, Duskpine's frosted, the Alder Vale's pines green as all pines (GM4-139). The Jungle, which no season changes (GM4-72), keeps its darker green all year.

**Against the old map** (589,904 things in all). Each thing stands on each cover as thick as the old map had it (within 2 %, or chance
where they are few). Their number differs where there is more or less of the cover, and that is named one by one in `ScatterPackTests`:
- *The land is another:* borders wander, shores and roads are the new land's. Up to 17 % (High Stoneveil's rocks, 1,518 for 1,293);
  the Foothills' 90 rocks are gone, as their rocky ground is High Stoneveil's now, which has 225 more.
- *Closed woods* replace the old single trees and what grew between them: crowns and more single trees round them.
- *The Battlefield's weapons* (GM4-136), a wall's pieces (354 for 204 walls), 12 wrecks for 7 (all the sea round Cinder Isle is its
  ground), nothing on the lake of fire, which is a thing of its own (GM4-69).
- *Nine single things moved,* as they stood in what is water now, or piers and boats on what is land: the Alder Vale's tower (1480, 300)
  and camp (1290, 470), Cinder Isle's pier and two boats, the Stormwake's windmill, a ruin of the Crimson Divide, Duskpine's tower, one
  pier of the Mirrormere (`OldThings.Moved` has the places).
- *New* in old regions: the Mirrormere's seven piers one by one and the causeway to its isle, the Abyssal Rift, the lake of fire.
- *Hamlets* stay single houses by cover, in the old number, each region's own house (GM4-95).

**The three new regions** have rules by zone on ground without a cover, until D9 paints it: the Hollow Tors' tors, split ground,
sinkholes and arches; the Starpit Plain's pits, claims and splinters; the Low City's 163 drowned quarters, each turned a little,
missing toward the edge, with streets and squares, and its bells, milestones, gate and bridges. The First Pit lies 15 units east and 11
south of the draft's point, so that its rim is beside Ironfall's walls and not under them.

**A mod.** A region's entry keeps a mark of all it was worked out from. While the game loads it compares the marks and works out anew,
in memory, only the regions whose rules, things, roads, settlements or ground a mod changed: 0.2 to 1.3 s a region on one core of the PC,
several at a time. A mod brings no places of its own and needs no tool. A changed rule moves nothing in another region.

**What it costs** (the budget of "The 3D map"), counted at 1390 × 552 CSS px and a display scale of 1.65, by the levels of detail that a
thing's size on the screen gives:

  | Zoom (CSS px a C) | Things | Triangles | Where |
  |---|---|---|---|
  | .0325, the whole continent | 283 | 50,000 | the Low City's quarters |
  | .355, a region | 12,700 | 650,000 | the Jungle |
  | .9, the most anywhere | 32,400 | 1,810,000 | the Jungle |
  | 1.065, as the map opens | 24,900 | 1,620,000 | the Jungle |
  | 3.55, the closest | 3,800 | 1,060,000 | the Verdant Reach |

  That lies between the plan's two estimates for the RX 9070 XT (1 and 2.4 million triangles), so about 1.6 ms and 5.4 ms of shadows at the
  most (*estimate*; nothing is drawn by the game's renderer yet). Nearly all of it casts a shadow, crowns first: closed crowns that throw none
  from afar are the first thing to save (B6, E3).

**Tests** (37 new of the game; the editor's take the new kinds, the folder and the pack in): `ThingPlacerTests` holds the
placer against small worlds of its own (`ThingWorld`): numbers, distances, rooms, edges, turns, rows, ranks, the same bytes
with any number of threads and in any order, and that a change moves only what it is about. `ContinentThingsTests` holds
what a view is given, a wood seen from afar, and the marks: a changed rule works out its own region and no other.
`ScatterPackTests` holds the committed pack against the rules, the ground and the old map's numbers, and what the user chose
(GM4-135 to GM4-139); its list `AwaitingTheBay` names Seabridge's two piers and four boats until D2, and it fails as well
when one of them needs it no more. `WorldGroundTests` has a rule's mistakes, `MapModelTests` each model's stance,
`StrewingTests` the commands. 73 mutations of the placer and the reader and 15 breaks in the data, packed as the scripts
pack them; all caught, five of them only after a test was mended or added. Two more changed nothing at all, and what they
were about is out of the code: a second look at the water where woods stray, and a rule of its own for how single things are
seen (their rank is 0, so they are there with the first). `make-scatter-pack.sh --check`: every region stands as its rules
put it.

**What the next steps need to know:**

- **B6, drawing:**
  - `ContinentThings.In(view, zoom, season)` gives runs: one kind in one bucket, a slice of the region's placements, already culled and
    thinned. A copy's size is `Placement.SizeOf` times `WorldStance.SizeAt(zoom, rank)`; the second is 0 for one that isn't seen.
  - The level of detail goes by a copy's size on the screen, `SizeAt` included, not by the zoom: a crown drawn larger from afar needs a finer one.
  - What `Lies` goes with the ground's rise and fall as a road does and isn't set upright: small craters, crevasses, dunes, fields, pools,
    snowdrifts, split ground, walls. **The crevasses need it:** their two regions have hardly any level ground, so they stand on slopes of up to
    90 m across their room (C7 asked for level ground; pools and split ground keep to 8 m). Drawn upright half of one would be under the snow.
  - `Shadow` is off for grass and flowers. `Tone` picks the shape, one tree in seven that blossoms, a banner's side.
- **C4:** the pattern `crowns` on the ground lies under the closed woods still. Where they are thinned it shows between the crowns, so its
  tones have to be near theirs.
- **D5:** smoke over Cinder Isle (29 on the old map) and the Gloamfen's wisps (25) aren't strewn: they move, and are D5's.
- **D9:**
  - With covers on the three regions' ground, turn the rules' `bare` and `zones` into densities by cover.
  - A drowned quarter is a square plate of water with an inked edge, which shows as a thin square until the ground there is water of the
    same tone and the plate loses its ink (C7's piece).
  - "Sunk" quarters would need a height in the placement; there is none.
  - The draft's largest sinkhole, 148 units across with Deepgarden in it (`city`), isn't set: no model is that wide, it is the ground's to make.
- **C7:** `ferry` and `wagon` have no stance: they move and are never strewn. At the middle level the pyramid's temple has a blue roof, near a
  golden one.

### D5: the real 3D map in the window

*Not done yet.*

### D6: weather in travel and header

*Not done yet.*

### D7: the fronts on the map

*Not done yet.*

### D8: falling weather, the ground's tint

*Not done yet.*

### D9: the new regions' land

*Not done yet.* The special features of the new regions' towns belong here with the land, not to C7's towns: Saltstair's white
stair, Ebbgate's piers, Skywell's well-head.

### D10: the continent approved

*Not done yet.*

### D11: Dev Mode's map tools

*Not done yet.*

### E1: the 23 events' looks

*Not done yet.*

### E2: the sounds wired

*Not done yet.*

### E3: the cost on a weak card

*Not done yet.*

### E4: end to end

*Not done yet.*

### E5: the close

*Not done yet.*

## Checks by hand on Linux

What only a person at a real window can check, gathered by the steps as they land and by E5.

*None yet.*

## Status

- **2026-12-22, A0 done (docs only, the branch `gm4-design`):** this design doc; GM4's section of `Docs/Game-Plan.md`
  corrected; GM4-11 to GM4-18 answered, GM4-19 to GM4-47 open. Nothing of GM4 is built yet. A1 (`gm4-oracle`), A2
  (`gm4-crossfade`) and A5 (`gm4-records`) started the same day beside it.
- **2026-12-22, A6 done (docs only, the branch `gm4-regions`):** the three new regions' drafts, approved as drafted, in
  `Docs/Game/New-Regions/`; GM4-48 to GM4-53 answered; the regions, the climate rows, the planner's rule and B2's and
  C8's checks brought to them. GM4-19 to GM4-47 stay open.
- **2026-12-23, A3 done (a cloud session, the branch `claude/eloquent-planck-snimdz`):** the weather's rules in
  `Game.Data/World/Weather/`, on a small made-up world; the blend over borders tried and kept at 30 km; "How it works",
  A3, has what B10 must know. The full suite ran on lavapipe only (its seven failures, none by A3:
  `Docs/Engine-Plan.md`, "GM4 step A3"): the GPU's and Windows' runs are still to do. Replaced by the A3 built on
  the PC beside it (below).
- **2026-12-22, A4 done (tests and captures, no code of the engine or the game; the branch `gm4-captures`):** nine
  states of the old map window at 1 and 1.65 with their layers, and `GameMapCaptureTests`, which holds the engine to
  them ("How it works", A4). Five faults it found are repaired by the new map (GM4-61, the user).
- **2026-12-22, A1 done (the branch `gm4-oracle`):** the old world's rules measured on the old game's own code (nine
  oracle modules, 2,314 cases) and the old 20 regions frozen for the tests, with the C# side that reads both.
- **2026-12-22, A5 done (the branch `gm4-records`):** the world's records, their pack `world.pak`, the converter, the
  checks across the data and the editor's seven kinds, the seasons among them. The three empty regions have their final ids.
- **2026-12-23, B4 done (the branch `gm4-ground`):** the ground of the old game's 17 regions exported into sources
  (`Assets/Ground/`, 10.9 MB), 56 ground covers as records, and the look, the scatter, the single things and the banks
  in the regions' records. GM4-32 to GM4-35 and GM4-60 answered and recorded. Next on this ground: B5, the bake. The
  full runs' counts follow (B4-COUNTS).
- **2026-12-23, B1 done (the branch `gm4-continent`):** the continent's rules, held to the oracle to the last bit; the one
  difference is a point exactly on one of 16 lines between zones.
- **2026-12-22, A2 done (the branch `gm4-crossfade`, A2-COUNTS):** the region crossfade in the engine. Six renders of the old
  `music.js` itself in Chromium matched: a border, two in a row, back and across again, a battle inside, a stop inside, two
  of the quanta that cut. GM4-19's text corrected by what was measured.
- **2026-12-22, A8 done (the branch `gm4-crossfade`, on A2; A8-COUNTS):** the music always fades, sounds can be held, faded and
  stopped. GM4-19, GM4-28, GM4-29, GM4-30 and GM4-31 answered and moved to the decisions; GM4-20 to GM4-27 and GM4-32 to
  GM4-47 stay open, 24.
- **2026-12-22, A3 done (the branch `gm4-weather`):** the weather's rules, a pure library over plain inputs, tested on a
  small made-up world: fronts, easing, letting in, standing weather, spells, sources, the snow line, the fixed rule,
  overrides, the blend over borders. GM4-P29 decided; GM4-24, GM4-25 and GM4-27 answered. No numbers of the game's yet.
- **2026-12-23, A3's second part and B10 done (the branch `gm4-weather`, on A5):** the user's answers built: four
  seasons, climates taken from real places, random lengths by kind, fog that drifts off the water, Heavy Ash to 400 km.
  The 20 climates, the weathers' numbers and the snow lines are in the records, found by `make-climates.sh` from the
  decided table; 743 of 748 shares within the tolerance, the other five, two weathers in two regions, left so by the
  user (GM4-73, GM4-74). Steps now part in their middle and the blend is whole on both sides of a border, taken from the
  cloud session's A3, whose tests were run on these rules. GM4-20 to GM4-23, GM4-26, GM4-39, GM4-45 to GM4-47, GM4-54,
  GM4-56, GM4-58 to GM4-60, GM4-62, GM4-73 and GM4-74 answered; none of GM4's is open. The full runs' counts follow
  (A3-COUNTS).
- **2026-12-23, B2 done (the branch `gm4-routes`):** the planner and the caravans. No journey of the oracle's is slower
  than in the old game, on foot they are 8 % shorter on average; faults 1 and 9 of the old game are repaired.
- **2026-12-23, C6 done and C7's first part (the branch `gm4-models` on B1's commit):** the 55 approved models at three levels
  in `models-map.pak`, their colours by region and season as records (GM4-71 and GM4-72 answered), and what stands on the map
  with the openings in the ground. The small scripted models follow, looks first. C7-COUNTS
- **2026-12-24, B9a done (the branch `gm4-music`, B9A-COUNTS):** the old themes' background chords in their own key
  (GM4-78), in the port and in what its references play; a deliberate difference from the old game.
- **2026-12-24, B9 done (the branch `gm4-music`, on B9a; B9-COUNTS):** the title theme and the three new regions' music, seven
  pieces, chosen by the user (GM4-77, GM4-79 to GM4-82, GM4-85 to GM4-87 among the decisions). Which plays when is D3's.
  With it GM4-98: 28 Chromium renders for the check of `combat@verdant-reach`.
- **2026-12-24, C9 done (the branch `gm4-sounds`, on B9; C9-COUNTS):** the map's and the weather's eleven sounds, 18 patches, chosen
  by the user (GM4-109 to GM4-120 among the decisions). With it GM4-102: the mix stays as it is and is measured again at D3 and
  E2. When each plays is E2's.
- **2026-12-24, B3 done (the branch `gm4-save`):** the world in the save, `save.game` version 3. The characters of GM1
  to GM3 open as they were, on Day 1 in Alderkeep. GM5's battle and GM6's shops can go into the save now ("How it
  works", B3, says how).
- **2026-12-24, B3b done (the branch `gm4-save`):** the file of a character an earlier version made is kept once beside
  the new one, as `<slot>.dat.version-<n>` (GM4-90; "How it works", B3, "An older character's file").
- **2026-12-24, C1 done (the branch `gm4-time`):** time, the date, journeys, trips, the hourly recovery and the running
  clock's rules, driven by hand. A journey leads to the same place and minute at any frame rate; a trip's fare, hours
  and place change together; the old `map-speed` check's cause is found. D1 runs the clock in the game.
- **2026-12-24, B5 done (the branch `gm4-land`):** the land can grow by a script, and the whole continent is baked into 246
  tiles in a pack of its own (`ground.pak`, 5.8 MB) out of the records and B4's sources; the grounds of neighbouring regions go
  over softly, up to three at a place (GM4-75), the Stoneveil is one mountain (GM4-76), and Rainford and the roads that the
  old map paints over pools stand on dry ground (GM4-91). Next on this ground: B6 draws the
  tiles, D4 sets the trees. The full runs' counts follow (B5-COUNTS).
- **2026-12-24, B8 done (the branch `gm4-window`):** the map's window in every state, its texts held to the old game's and
  its look to Chromium, over a flat stand-in for the land. Nothing in it moves yet; three seams wait for C2, C3 and D1.
  The caravan's list takes a low window's whole height and the carriage's switch shows that it is on (GM4-100, GM4-101).
- **2026-12-24, C7's second part (the same branch):** the 74 small models (relics, rocks, ground, houses and other small
  buildings), approved group by group (GM4-83, GM4-84, GM4-88, GM4-89, GM4-93 to GM4-97, GM4-99), in the pack with their colours by
  region and season as records. The regions' towns follow as part 3. C7-COUNTS
- **2026-12-24, the finished steps joined on `main` (the branch `gm4-stack`):** A1 to A5, A8, B1 to B5, B8, B9, C1, C7's first two
  parts and C9, one commit each. The branches the entries above name are where each step was built. What the joining itself
  changed: `Docs/Engine-Plan.md`, "GM4: the finished steps joined on `main`". JOINED-COUNTS
- **2026-12-24, C7 done with its third part (the branch `gm4-models`):** 14 towns and 14 castle cities, each of its region's own houses
  (GM4-95, GM4-105 to GM4-107, GM4-121 to GM4-126), the fields through the year (GM4-104). C7-COUNTS
- **2026-12-24, C8 done (the branch `gm4-regions`):** the Hollow Tors, the Starpit Plain and the Low City are records with
  settlements, zones, rivers and roads, joined to four old regions by road; no region is empty any more. Ten of the old
  caravan trips are shorter, no journey by road is slower. Their ground stays grey until D9; their music is B9's,
  their climates are B10's. The full runs' counts follow (C8-COUNTS).
- **2026-12-25, C2 done (the branch `gm4-camera`):** the view moves: zoom, dragging, clicks that set out, steering, the
  view that follows the hero. Names, marks, the flag and the hero's marker lie over the land, still a flat stand-in, and
  the three gauntlets are the mouse's pictures. The user's answers GM4-127 to GM4-134 are built in.
- **2026-12-25, B6 part 1 done** (`gm4-renderer`): instances in every pass, culling, the shadow maps' bounds; no picture
  of the game changed. B6-COUNTS
- **2026-12-25, D4 done (the branch `gm4-scatter` on C8 and C7):** where the 589,904 trees, rocks, ruins and houses of the map stand is worked out
  from the regions' rules by a tool and packed (`scatter.pak`, 4.6 MB), the game works a mod's changed region out while it loads. Closed woods that go over
  into each other in groups and stay closed from afar, the Battlefield's weapons where the fighting was; GM4-135 to GM4-139 answered.
  The game's renderer draws them with B6 and D5; Seabridge's bay is D2's. D4-COUNTS
