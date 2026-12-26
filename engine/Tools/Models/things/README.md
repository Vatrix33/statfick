# The things a town sells and works with, as models (GM6 steps C3 to C6)

All that a town sells and works with: the 62 flasks, the 56 ingredients, the eight traps, Camping Supplies and the horse carriage;
the cauldron with its brew, ladle, fire, bubble, ring and steam, the anvil with its hammer and a spark, and the Tailor's table.

- `Tools/Scripts/make-parts.sh build things` builds them in Blender 5.2, headless, and packs them into
  `Assets/Packs/models-things.pak`; `make-parts.sh check things` proves the committed pack the same bytes.
  `make-parts.sh glb <folder> things [things/<name> ...]` only builds, all or those whose path begins so.
- Each thing is a model, `models/things/<name>/model`, and beside it its look, `models/things/<name>/look` (record `thing.look`,
  `Game/Statventure.Game.Data/Things/ThingLook.cs`): how it stands, its colours, and the colour of its brew. An item's name is
  its id. A mod changes one, or gives its own item one, by files at the same paths.
- The game shows them in the rows and the details (`Game/Statventure.Game/Figures/ThingLooks.cs`, `LiveItemViews.cs`), the
  cauldron (`PotView.cs`) and the anvil (`AnvilView.cs`). `ThingGoldenTests` holds every one to a picture.
- What the other answers to the questions about the looks (GM6-80 to GM6-94, GM6-120) want of a thing is built only when asked for by its path
  (`glb <folder> things other-things/<name>`), and never packed.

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
| `brews.py` | the colour each ingredient gives the cauldron's water |
| `build.py` | writes each model and its look, and checks that there is one for every item |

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
  comes from. No two look alike in a row's box, in grey neither.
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
