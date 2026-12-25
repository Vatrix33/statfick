# The things a town sells and works with, as models (GM6 steps C3 to C6)

Samples until the user has chosen: nothing here goes into a pack, and the game shows none of it. All the wares are made: the 62
flasks, the 56 ingredients, the eight traps, Camping Supplies and the horse carriage; and the cauldron, the anvil and the Tailor's
table.

- `Tools/Scripts/make-things.sh <folder> [name | flasks | ingredients | supplies | vehicles | fixtures | variants ...]`
  builds them in Blender 5.2, headless: a `.glb` each, and `things.json` with each one's tones by slot, pose, rarity and
  number of triangles. The names are the items' ids without their first word.
- `STATVENTURE_THING_MODELS=<that folder> STATVENTURE_THING_SAMPLES=<folder for pictures>` and the test
  `Statventure.Game.Tests.ThingSamples` draw them as the game would: the rows' boxes, the details at every second degree of their
  rocking, and the shops' and the inventory's own windows; the pot at work, the anvil with a piece on it and the hammer's blows
  (`FixtureSamples.cs`, which puts them together from their parts). `STATVENTURE_THING_LOOK="<names>"` draws those in every box
  on sheets, `STATVENTURE_THING_ONLY=<pattern>` only the files it matches. `STATVENTURE_THING_MEASURE=<file>` writes what they
  cost to show, beside weapons (`ThingMeasures.cs`).
- `picture.py` makes one flask as a finished picture with clear glass, the other way the page asks about.

## The files

| File | What it has |
| --- | --- |
| `kit.py` | a thing of pieces and tones; bodies a mark can be laid on (`Revolved`, `Blown`, `Puffed`); marks; glass |
| `emblems.py` | the signs on the labels, as paths in a box of 24 |
| `flasks.py` | the table of the 62 flasks (`FLASKS`: shape, rarity, colour, sign), their shapes and finish |
| `growths.py` | pieces that several ingredients want: leaves and petals, feathers, rocks, shards, heaps, drops, marks on balls and on flesh, signs in the air |
| `ingredients.py` | the five ingredients made first; what holds for all of them stands at its top |
| `plants.py`, `blooms.py`, `beasts.py`, `minerals.py` | the other 51: what grows; flowers, mushrooms, mosses and fruits; what comes from beasts, giants and the dead; stone, salt, glass, fire and light |
| `supplies.py`, `traps.py` | the two traps made first and Camping Supplies; the other six traps |
| `vehicles.py`, `flesh.py` | the horse carriage; bodies grown round bones (the horse) |
| `fixtures.py` | the cauldron and what moves in it, the anvil and its hammer, a spark, the Tailor's table |
| `build.py` | writes the models and `things.json` |

## The flasks' system

Each thing a flask says is said without its colour, and the colour says it once more:

- **Shape: what it does.** Heart: life. Drop: Mana. Square bottle: strength in arms. Cone: magic. Shield: protection. Cut
  stone: a ward against an element. Leaning: quickness. Globe: a cure. Dark glass with horns: a poison.
- **Sign on the label: exactly what.** The Health and Mana Potions have none.
- **Finish: its rarity.** Cork and twine; wax and copper (iron on a poison); silver and a glass ball; gold, scrolls and a cut
  stone; a crown of rays on top of that. From rare on it glows.

## The ingredients and the traps

- **An ingredient is the thing its name and text say, whole, as it was found:** never in a flask. A liquid stands in an open
  vessel, each in another (a bowl, a hollowed branch, a dish, a cup, a leaf). What is a heap of something fine shows what it
  comes from. No two have the same outline or stand at the same slant with the same colours, so they can be told apart in grey.
- **A trap lies on the ground, open, seen from above, what sets it off in the middle.** A common one is wood, rope and iron; a
  rarer one carries more magic on the same round ground.
- What is rare has a light of its own; there is no finish as the flasks have it, since nobody made these.

## Glass

The engine's cel materials are opaque. So the glass is a shell of which only the far side is drawn: its faces are turned inward
and its material (a slot ending in `.far`) is culled from behind. What is inside stands before the pale far wall, which shows as
a rim round it, and the glints on the near side are marks of their own (an object with `ink` 0).

Such a shell must cast no shadow, or it keeps the sun from what is inside: the tones of the slots ending in `.far` say
`castsNoShadow`, which the palette takes over (`PaletteTone.CastsNoShadow`; Docs/Renderer-3D.md, "Glass"). So do steam and
sparks and every sign in the air (`airy`).

## How finely a thing is made

`kit.EVEN` is how far a flat face may lie off the round it stands for: half a pixel in the details' picture. The faces round a
body (`around`), the points along its curves (`thinned`) and small balls (`bead`) come from it. A flask is about 6,000 triangles,
an ingredient about 2,000 (the amber, 9,800, the most), a trap 1,000 to 8,000, the carriage 26,500.
Round rods keep eight sides: with fewer their edges are sharp enough for the ink to draw them.
