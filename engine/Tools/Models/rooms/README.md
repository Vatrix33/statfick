# The shops' rooms (GM6 step C1, 2026-12-24)

The rooms behind the shops' windows (GM6-1: finished pictures from Blender, by day, dusk and night) in the game's anime style (GP-11).
**A sample until the user has chosen (GM6-15):** the town's Blacksmith is here, no picture is in the repo, nothing is wired into the game.

    Tools/Scripts/make-room.sh smithy --out <folder> [--region oak|sandstone|granite] [--hours day,dusk,night] [--size 2] [--samples 64]

Needs Blender 5.2 (`blender.sh`) and the system's Python with numpy, scipy and Pillow. A picture is 1280 x 900 times `--size`.

For a look: `--size 0.75 --samples 12`, a minute in all. Finished: `--size 2 --samples 32`, on the four shared cores of the cloud machine a quarter of an
hour for the room, then some 15 seconds an hour of the day; another region after it at the same size 4 minutes (its tones alone). Keep several GB of memory
free (its need wasn't measured) and 700 MB of disk for what is measured. The same machine gives the same passes byte for byte (tried at size 0.3).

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

## The files

- `kit.py`: how a timber, a stone, a wall of rough stones, bricks, a rope, a turned thing, a chain is made (`Shape`: the anime family's mesh
  builder with parts, so that ink can run between two boards of one wall).
- `things.py`: what stands and hangs in a room: anvil, hammers, tongs, barrel, bucket, lantern, candle, bellows, shields, swords, rack, herbs,
  scythe, logs, block and axe, jugs, basket, wheel, crate, straw, flames.
- `room.py`: a room's shell (walls with their openings, joists, floor, flags) and putting things into it.
- `tones.py`: every material's two tones; `REGIONS`: stone, mortar, brick, wood, beam, plaster, floor, cloth and trim by region.
- `stage.py`: the camera all rooms share (1280 x 900 points, the eye at 1.42 m, the vanishing point at (690, 232)), the materials' nodes, the
  lamps, the passes. `spot(x, y, depth)`: the place in the room behind a point of the picture.
- `people.py`: the approved bodies of `Tools/Models/anime/` dressed and posed (trunk leaning, arms and legs reaching a place), the study's heads
  and hair; `faces.py` draws their faces (Pillow), bolder than the study's, for a head forty points high.
- `smithy.py`, `smithy_people.py`: the town's Blacksmith.

## For the next room

A script with `build(region, people)` and `facts()` like `smithy.py`'s. The layout rule: the window's panels cover the picture from y 350 down, its title
the top 150; so faces, fires, shelves and lights stand at y 130 to 350 (at a depth d a metre is 1460/d points). `shell`, `openings` and the lights are the
smithy's own; a room with other openings lists them in `facts()` and the shafts follow. A person before a light lies in its shadow: the
farmer's wife stands beside the door's middle for that.
