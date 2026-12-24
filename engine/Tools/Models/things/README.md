# The things a town sells, as models (GM6 steps C4 to C6)

Samples until the user has chosen: nothing here goes into a pack, and the game shows none of it. All 62 flasks are made (they
come out of one system), five ingredients, two traps and Camping Supplies.

- `Tools/Scripts/make-things.sh <folder> [name | flasks | ingredients | supplies | variants ...]` builds them in Blender 5.2,
  headless: a `.glb` each, and `things.json` with each one's tones by slot, pose, rarity and number of triangles. The names are
  the items' ids without their first word.
- `STATVENTURE_THING_MODELS=<that folder> STATVENTURE_THING_SAMPLES=<folder for pictures>` and the test
  `Statventure.Game.Tests.ThingSamples` draw them as the game would: the rows' boxes, the details at every second degree of their
  rocking, and the shops' and the inventory's own windows. `STATVENTURE_THING_LOOK="<names>"` draws those in every box on sheets.
- `picture.py` makes one flask as a finished picture with clear glass, the other way the page asks about.

## The files

| File | What it has |
| --- | --- |
| `kit.py` | a thing of pieces and tones; bodies a mark can be laid on (`Revolved`, `Blown`, `Puffed`); marks; glass |
| `emblems.py` | the signs on the labels, as paths in a box of 24 |
| `flasks.py` | the table of the 62 flasks (`FLASKS`: shape, rarity, colour, sign), their shapes and finish |
| `ingredients.py`, `supplies.py` | the other samples |
| `build.py` | writes the models and `things.json` |

## The flasks' system

Each thing a flask says is said without its colour, and the colour says it once more:

- **Shape: what it does.** Heart: life. Drop: Mana. Square bottle: strength in arms. Cone: magic. Shield: protection. Cut
  stone: a ward against an element. Leaning: quickness. Globe: a cure. Dark glass with horns: a poison.
- **Sign on the label: exactly what.** The Health and Mana Potions have none.
- **Finish: its rarity.** Cork and twine; wax and copper (iron on a poison); silver and a glass ball; gold, scrolls and a cut
  stone; a crown of rays on top of that. From rare on it glows.

## Glass

The engine's cel materials are opaque. So the glass is a shell of which only the far side is drawn: its faces are turned inward
and its material (a slot ending in `.far`) is culled from behind. What is inside stands before the pale far wall, which shows as
a rim round it, and the glints on the near side are marks of their own (an object with `ink` 0).

Such a shell must cast no shadow, or it keeps the sun from what is inside: the tones of the slots ending in `.far` say
`castsNoShadow`, which the palette takes over (`PaletteTone.CastsNoShadow`; Docs/Renderer-3D.md, "Glass").

## How finely a thing is made

`kit.EVEN` is how far a flat face may lie off the round it stands for: half a pixel in the details' picture. The faces round a
body (`around`), the points along its curves (`thinned`) and small balls (`bead`) come from it. A flask is about 6,000 triangles.
