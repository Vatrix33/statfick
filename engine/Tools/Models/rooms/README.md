# The shops' rooms (GM6 steps C1 and C2, 2026-12-24 and 25)

The rooms behind the shops' windows (GM6-1: finished pictures from Blender, by day, dusk and night) in the game's anime style (GP-11). The
rooms are approved (2026-12-25), but each hour gets a scene of its own (GM6-164, `Docs/Game/Towns.md`); no picture is in the repo until the user has
seen them all. The game shows them from `rooms.pak` (`Tools/Scripts/make-rooms-pack.sh`). All seven rooms of the old game are here:

| Room | The shop | The old room (`SceneBanners`) |
| --- | --- | --- |
| `smithy`, `store`, `apothecary` | the town's Blacksmith, General Store, Apothecary | `countrySmithy`, `countryStore`, `apothecaryShop` |
| `armshall`, `emporium`, `laboratory` | the castle city's | `armsHall`, `grandEmporium`, `apothecaryHall` |
| `tailor` | the Tailor (one room for both kinds of place) | `tailorShop` |

And the two of the magic towers (GM7 step D8; **samples by day only, not yet seen by the user**, so in no pack; `Docs/Game/Magic.md`):

| Room | The place | The old room |
| --- | --- | --- |
| `sanctum` | the Magic Tower's round chamber of dark stone, in all four families | `archmageSanctum` |
| `hall` | the Institute of Magic's white hall on its island (one place, so its stone, wood and cloth are its own and `--region` stays `oak`) | `mageHall` |

    Tools/Scripts/make-room.sh <room> --out <folder> [--region oak|sandstone|granite|basalt] [--hours day,dusk,night] [--size 2] [--samples 64]

Needs Blender 5.2 (`blender.sh`) and the system's Python with numpy, scipy and Pillow. All but the smithy and the arms hall also need the things
family, `Tools/Models/things/` (what the shops sell, the cauldron, the tailor's table): beside this folder, or where `ROOM_THINGS` points. The arms
hall takes arms and armour from `Tools/Models/weapon-parts/` and `garments/`. A picture is 1280 x 900 times `--size`.

For a look: `--size 0.75 --samples 12`, a minute in all. Finished: `--size 2 --samples 32`, on the four shared cores of the cloud machine a quarter of
an hour for the room, then some 15 seconds an hour of the day; another region after it at the same size some 4 minutes. At `--size 1.5`, with the
machine shared by others: 6 minutes, another region after it 2½, by itself 6. The room's render needs about 5 GB of memory at size 2 (4.9 to 5.1 GB
measured, the arms hall with its 1.6 million triangles 5.6 GB), 1.6 to 2.3 GB at 0.75, and 700 MB of disk for what is measured. The same machine gives
the same passes byte for byte (tried at size 0.3).

## How a picture is made

1. **Blender measures** (`make.py`, `stage.py`): the room is built from scripts and rendered once by Cycles, but not as a picture: as what a
   painter needs to know. Every thing's two tones (in the light, in the shadow: GP-11's cel material); how much light each *group* of lamps
   throws on every point (the sky at door and window, the sun by day and at dusk, the moon, the fire, the iron on the anvil, the
   lanterns, a soft light from the front); where each point lies and which way it looks; and, at twice the size, which thing and which
   part of it stands there.
2. **`paint.py` paints an hour** from that, in seconds: each group in the hour's colour, shadows cut clean, fading in soft steps, the shadow
   tone where no light comes; the country and the sky before the door; the ink (a thick line round a thing, a thin one inside it, thinner
   with distance, none on what glows); shafts of light with dust, steam, sparks, the glow about flames, the corners a little darker.

So the hours fit each other to the pixel, a new hour is a row of `HOURS`, and a region is a row of `tones.REGIONS`.

## The four families (GM6-111, GM6-157)

The same room, the same people, the same scene and camera in another land's materials. `--region`:

| Family | The land | The room | Out of doors |
| --- | --- | --- | --- |
| `oak` | the green lands | brown field stones, oak, cream lime, red cloth | broad trees, timbered houses, green hills |
| `sandstone` | the desert | yellow dressed stones, acacia, burnt orange cloth | palms, agaves, flat clay houses with domes and painted shutters, dunes and table hills, a dusty sky |
| `granite` | the mountains | blue granite, grey lime, blue cloth | firs, slate roofs, peaks with snow |
| `basalt` | the dark lands | dark basalt and here and there a bloodstone, charred timber with worn warm edges, ash in the lime, ember red cloth, the gold kept | pines on a heath of ash, a burning mountain with its smoke, small fires on the hills that tell by night, a red evening |

Where a family is said:

- `tones.REGIONS`: a row for each material the family has in its own tones. It goes before what a room or `country.py` gives a material of that name
  with `add`, so a family can also change the houses' walls or the castle's caps. `other=(share, lit, shade)`: so many stones of a wall or floor are
  of another stone; `worn=(lit, shade)`: the tone of a timber's worn edges. `tones.OTHER`: the same for the castle cities' dressed stones.
- The rooms' own tables: `store.FLOORS`; `apothecary.LIME`, `TILES`; `tailor.WALLS`, `ROSE`, `FLOORS`; `armshall.STONE`, `FLOOR`; `emporium.BOARD`,
  `PLANK`; `laboratory.STONE`, `FLOOR`.
- `country.LAND`: what the family puts in the place of the green lands' tree, bush, wood, house and hills, each with as many objects as theirs, so
  that whatever comes into the room later keeps its number. A material only one family has is made with `add(..., apart=True)`, for the same reason.
- `paint.SKIES`: its sky, its haze and its light out of doors, over HOURS.
- `make-room.sh`'s usage. The game knows a family only by the pictures' names.

A family is made **after** the oak room of the same scene and size (`make-room.sh` sees its passes in the same folder and gives `make.py --after`):
only the tones are made anew and, inside the rectangle where the land is seen, the light and the lines; the rest is the oak room's. So the sun that
falls into the room is the green lands' (what stands before the window there throws its shadow here too); nobody will see that.

What to look at in a new family: dark things before dark walls (the black cat, the anvil, a dark beard), red things before red ones (the hearts
among the flasks), the ink on dark wood (it is `#43282a`: a wood's shadow tone near it swallows the lines between the boards), and by night the
corners.

## The files

- `kit.py`: how a timber, a stone, a wall of rough stones, bricks, a rope, a turned thing, a chain is made (`Shape`: the anime family's mesh
  builder with parts, so that ink can run between two boards of one wall; a part with `line=False` carries none).
- `things.py`: what stands and hangs in a room: anvil, hammers, tongs, barrel, bucket, lantern, candle, bellows, shields, swords, rack, herbs,
  scythe, logs, block and axe, jugs, basket, wheel, crate, straw, flames.
- `wares.py`: a shop's furniture and what lies about in it: shelves, counter, chest of drawers, stove, still, jars, crocks, tins, blankets, ropes,
  books, scrolls, trunk, kettle, pan, sacks, ham, sausages, garlic, scales, hourglass, mortar, stool, broom, rug, plants in pots.
- `goods.py`: what the shops sell, as itself: the models of `Tools/Models/things/` (flasks, ingredients, traps, Camping Supplies, the carriage, the
  cauldron and its brew) taken over with their colours and put on a shelf, so that room and rows show the same flask.
- `arms.py`: the game's own arms, shields and suits of armour, built by their approved scripts and hung on a wall, held in a hand, worn or put on a
  stand.
- `masonry.py`: walls with round or pointed arches, dressed stones in courses, pillars with leafy capitals and ribs, stained glass, chandeliers,
  banners.
- `clothes.py`: bolts of cloth in all colours, garments on hangers, dress forms, a mirror, paper patterns, reels, shears, hat boxes.
- `magic.py`: what the magic towers' two rooms share: the elements' lights (`light(element)`) and signs, rune stones, the game's own spell staffs
  (`Tools/Models/caster-parts/`), candles and books in the air, rows of old books. Its colours are the same in every land.
- `country.py`: what is seen through a door or a window: trees and bushes in leaf, timbered houses with windows that are lit by night (`panes`), a
  street lamp, beds of herbs, a hive, a picket fence, a wood, hills.
- `animals.py`: the shepherd's dog (its head up, or `asleep` with it on its paws), the black cat, and how a coat is drawn (tufts at the edge,
  strokes on the flank).
- `room.py`: a room's shell (walls with their openings, joists, floor, flags) and putting things into it.
- `tones.py`: every material's two tones; `REGIONS`: stone, mortar, brick, wood, beam, plaster, boards, paint, floor, cloth, trim and the land by
  region.
- `stage.py`: the camera all rooms share (1280 x 900 points, the eye at 1.42 m, the vanishing point at (690, 232)), the materials' nodes, the
  lamps, the passes. `spot(x, y, depth)`: the place in the room behind a point of the picture.
- `people.py`: the approved bodies of `Tools/Models/anime/` dressed and posed (trunk leaning, arms and legs reaching a place, hands closed, open or
  pointing, a child's build, folds painted on the cloth), the study's heads; `hair.py` their hair and beards; `faces.py` draws their faces (Pillow),
  bolder than the study's, for a head forty points high.
- `acting.py`: what a scene's people do, said in the room's places: `Actor` puts a person somewhere, brings a hand to a place, closes it round a
  stick, turns the head toward what they look at, brings an eye to a spyglass; `settle` lays a cloth over what is under it; `LowHead` is a pose with
  a shorter neck.
- The rooms, each with its `..._people.py` (who is who, the kept hour's scene) and, the town's three, `..._scenes.py` (the other two hours).

## A scene for each hour (GM6-164, 2026-12-25)

Of each room one hour's picture stays as the user judged it, the other two hours show other people at other things in the same room. What hangs on the
hour hangs on `hour` in `build(region, people, hour)`, `<room>_people.build(room, hour)` and `facts(hour)`. The kept hour must stay the same to the
pixel: its lamps, things and materials keep their order (Cycles' sampling and the numbers of the ink follow it), so whatever is new comes only in the
other hours, or last: compare its passes at size 0.3 byte for byte before and after a change. The house's people are the same persons at every hour:
one function dresses them, another says what they do.

| Room | Day | Dusk | Night |
| --- | --- | --- | --- |
| `smithy` | the smith sets a glowing iron ring on a farmer's cart wheel, the dog begs from the apprentice at the door | kept: the smith at the anvil, the apprentice at the bellows, a farmer's wife waits | the smith grinds a sword alone, the apprentice sleeps on the wood pile, the dog on the floor |
| `store` | kept: the keeper shows a traveller a lantern, a girl and the cat | a wayfarer warms his hands at the stove, the keeper lights the lanterns on the counter | the keeper counts coins by one lantern, the cat sleeps on the blankets, the dog on the rug |
| `apothecary` | kept: she stirs, the patient holds his flask | a child brings a basket of herbs, she hangs bundles on a cord before the window | she brews alone behind the cauldron, the patient sleeps in a wing chair |
| `tailor` | kept: the fitting, the customer on the stool (her neck shorter than in the first picture) | the gown on a form, the master cuts cloth, the apprentice sweeps | the master sews by a candle, the apprentice sleeps over the crimson cloak |
| `armshall` | kept: the knight buys, the smith strikes, the dwarf looks along a blade | two guards back from their watch with dented shields, the dwarf at a dent, the smith rests | the smith quenches a blade in steam, the dwarf polishes a helm |
| `emporium` | a captain tries the spyglass, the porter brings crates, the merchant watches | kept: the merchant shows a wizard a well of gravity | the merchant writes in his ledger, the boy sleeps on the crates |
| `laboratory` | the master teaches his apprentice at the mortar, a messenger waits | the master reads from a great book, the apprentice stirs the cauldron | kept: the master alone, one drop from a glass rod |
| `sanctum` | the archmage reads to a young woman and a boy, the runecarver cuts a stone | to come: until then the room without people | to come |
| `hall` | the teacher draws a sign in light for two pupils, one of them tries it over his palm; the healer ties the girdle of a new boy's first white robe | to come | to come |

How the town's three are built: `<room>_people.py` dresses the house's people (`smith_dressed`, `keeper_dressed`, `apothecary_dressed`, ...: a face
and how the hands are, nothing else differs by the hour), `<room>_scenes.py` has one function for each hour's people and things, `lights(hour)` (lamps
beside the room's: a face lamp for everybody who has a window or a fire behind them) and what the painter takes of the hour (`MORE` or `facts(hour)`).
`people.Stand` puts a figure on a spot of the room and turns the room's places into its own: `stand.at(point)`, `stand.grip(side, point, axis,
fingers, elbow)` closes a hand round a stick there, `stand.open(point, fingers, palm, elbow)` lays an open one there; `p.held(bones, side)` says
where a closed hand really came to be (the scripts print how far it misses: 0 mm). Sleepers have a face with `closed=True`; `low` and `down` lower a
lid and a look. Only one thing gives light where a scene is lit by it: at night the hanging lanterns of store and apothecary are out
(`things.unlit`), so that the coins' lantern and the brew tell the hour. A scene at `--size 1.5 --samples 32` takes 4 to 8 minutes and 3.2 GB.

## For the next room

A script with `build(region, people, hour)` and `facts(hour)` like `store.py`'s. The layout rule: the window's panels cover the picture from y 350
down, its title the top 150; so faces, fires, shelves and lights stand at y 130 to 350 (at a depth d a metre is 1460/d points). A person before a
light lies in its shadow: give the face a lamp of its own or stand them beside it. Two pieces whose faces lie in one plane fight for the picture
and come out as black dots: shift one a little or make them one piece. Behind boards with joints put a plain face, or the sky shows through. A
wall round a bend goes in short steps everywhere, under its openings too: a long flat piece stands before its stones.

`facts(hour)` is what the painter must know besides the passes:

- `wall`, `sides`: the back wall's distance, the side walls' x: what lies beyond them and is of a country material is out of doors.
- `openings`: `rect` (along the wall, z, along, z), `side` ("back", "left", "right") or, for one in a sloping roof, `frame` (`at`: where its own (0,
  0) lies, `u` and `v`: its two directions, `into`: the way into the room), `stain` (a grid of colours, its foot last, that the sun takes on in it,
  `much`), `sky` and `air` (how much light, how strong its shafts), `bars` (the shares of its width and height where bars stand, and how wide).
  `suns`: the way the light runs by day, at dusk and by night.
- `lights`: a room's own lamp groups by name (the name given to `stage.lamp`): where they are, each with its share, `size`, `power`. A group HOURS
  doesn't know gets its colour and strength from `hours`, which overrides any row of HOURS for this room; `floor` there darkens the floor alone,
  `beam` is what the sun adds where it lies itself (on white stone or white cloth little: more leaves a hole in the picture).
- `fine`: places (x, y, z, radius, share) where the ink is drawn at a share of its width: a small child's hand, whose fingers a full line would eat.
- `halos` (glows in the air), `steam`, `motes` (sparks, or bubbles' glints), `work` (sparks off an anvil), `dust` (where it is seen in the shafts).
- The sky: `moon`, `moon_from` (from which x on its light falls into the room), `stars`, `clouds`; `panes`: the lit windows outside.

## What moves (GM6-115)

`moves.py`, which `make-room.sh` runs after the painter, cuts out of each finished picture what moves in it, from the same passes and facts, and lays it
beside the picture: `<picture>-moves.png` (one sheet of cut-outs and a small map of light) and `<picture>-moves.json` (the record `ui.picture-moves`:
where each piece lies, in the picture's pixels). The picture itself stays whole. The game bends the painted flames, lets steam and sparks rise and the
light breathe a little (`UI/MovingPicture.cs`). So a new scene brings its own places, and nothing has to be measured by hand, if it is built so:

- **What burns** is painted with the materials `flame-out`, `flame-mid`, `flame-in` (`things.flame`, `candle`, `lantern` do), in a thing whose name doesn't
  end in `glow` or `embers`: those glow and stand still. `make.py` writes what it finds to `facts.json`, `burning`. A lamp that is out has no flame.
- **Its light** is in the group `fire` (it breathes by up to 24 %) or `lamp` (22 %; the room's lamps waver in up to three groups that take no notice of each other).
  Hot iron, brews and flasks shine steadily.
- **Steam, sparks, the anvil** are the facts' `steam`, `motes` and `work`, as the painter has them. What stands nearer than the steam covers it.
- **Magic's light** (the circle, the sign on the slate) is in the group `fire` too, so that it breathes; `hours` in the room's facts gives it its colour, which
  the cut-out takes from the picture. What hangs in the air stands still: a book that bobs would need its place behind it painted, a second picture.
- A flame in the colour of what is round it, as in a bright lantern's glass, is left as it is: only its light moves.

`make-rooms-pack.sh --moves <folder>` takes these files into the pack; without `--moves` the pictures stand still.
