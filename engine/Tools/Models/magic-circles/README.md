# The Augmentation menu's circles: samples (GM7 step D4)

What a spell's lit circle could look like in each of the twelve elements, with a sign in the middle for damage, support and
summon and a spot for each thing that can be reinforced; and the empty circle with its one open slot. They are **samples for
the user to judge**: nothing here is in a pack, no program loads it, no test reads it. What is decided goes into the game in
the step that builds the menu (`Docs/Game/Magic.md`).

Everything is drawn by script as vectors, in the way of the stage drawings (`Tools/Models/stage-drawings/`): the same numbers
in, the same picture out, no picture file by hand.

## The files

| File | What it holds |
|---|---|
| `draw.py` | The pen: places on a circle, curves, discs, arcs, and `Layer`, one drawing. Nothing of any element. |
| `elements.py` | The twelve circles, a function each, their tones (`TONES`) and what of them moves. |
| `parts.py` | What stands on a circle: the three signs, the nine small signs of what a spot raises, the spots in every state, the lines to them, the empty circle and its slot, the seal of a list's row. |
| `circle.css` | How the parts lie over each other, move, light up and stand still; the panel and the lists of the mock-ups. |
| `pages.py` | The pages that are photographed: sheets, mock-ups in the game's own stylesheets, films. |
| `samples.py` | The command. |
| `camera/` | The small Electron app that photographs the pages (Chromium 152, as the other references). |

## Running it

From `engine/`; the pictures go to a folder outside the repo.

- `python3 Tools/Models/magic-circles/samples.py --check`: every drawing holds only what the interface's painter reads (see
  below) and stays in its box; a spot's rim, its sign and the gems of missing ranks stand off from their ground in every element
  (3 to 1, what can't be had 2.2 to 1); the beads on a line are as many as the ranks, apart, and clear of the medallion and of
  the mark round a chosen spot; the spells in the mock-ups have the tier, kind and attributes of their approved drafts
  (`Docs/Port-Tasks/12_Spell_Rework/`). It makes nothing. The other commands run it first.
- `python3 Tools/Models/magic-circles/samples.py --svg <folder>`: every drawing as an SVG file.
- `python3 Tools/Models/magic-circles/samples.py --out <folder> [--only <part of a name>] [--scale 1.65]`: the sheets and
  mock-ups as PNG, the films as AVIF. At 1.65 only what fits on a screen of 2560 × 1600 (the small mock-ups, the sheet with
  one to six spots). It needs Pillow with AVIF, and Electron through `Tools/Scripts/chromium.sh`.

It stops if a mock-up's circle isn't as wide as the sheets say (`LARGE`, `SMALL` in `pages.py`), if a row's small line breaks in
the lists, or if a film jumps when it starts over. The parts turn too slowly to come round in a film (one to five minutes), so a
film's end fades into its beginning; the fade isn't part of the design.

## How a circle is put together

A circle is a square of 400 units, its middle at 0, 0. Its ring lies at 140, 22 wide; the crown stands outside of it, the
heart's figure inside, the sign on a disc of 46 in the middle, the spots on the ring. The parts, from below: the light, the
crown's back, the crown, sparks, the ring, the heart (a circle has those it needs), the lines to the spots, the sign, the
spots. Each part is a drawing of its own with one motion for the whole of it (`circle.css`), so nothing has to be drawn anew
when it moves.

- **Shape before colour.** Each element's crown is a shape of its own: gems, flames, breakers, stones, gusts, bolts, crystals,
  rays, moons, leaves, skulls and ribs, hanging drops. The marks on the ring and the figure in the heart are its own too.
- **Manner.** "ink": flat tones lined with ink, as the battle's drawings (the way the sheets show). "light": the same shapes as
  lines of light (the other way; the sheet of the two manners).
- **Ranks.** A gem on the spot's lower edge for each rank, a rim that grows a little with each, and a round bead on the line to
  the middle for each. All ranks close the rim in points.
- **Tones.** `TONES` in `elements.py`, near those of the element's approved status in battle. For Basic and Death the old game's
  spells had other colours: `STAGE_TONES`, shown on the sheet of the two tones until the user has chosen.

## What the painter reads

`Engine/UI/Paint/UiPainter.Svg.cs` draws paths, circles, groups, gradients, dashes and an opacity given as an attribute. It
leaves out filters, masks, clips, patterns, text and markers. So a glow is a radial gradient or a few wide faint strokes, never
a blur. `samples.py --check` knows the tags and attributes used here (`TAGS`, `ATTRIBUTES`); one that is not in its lists has to
be looked up in the painter first.
