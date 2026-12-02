# The anime look study (2026-12-02)

Two figures in an anime style, an elf woman and a human man, made in Blender by script by the manager on the user's
request ("i just want to see what it would look like"), and corrected six times on the user's word while they were made.
After seeing them the user decided that every model after GM2 is made in their style (GP-11, `Docs/Game-Plan.md`,
"Decisions for the plan"). These scripts are that style's reference: they build the two figures exactly as the user
saw them (the elf's close-up sheet was rebuilt on 2026-12-02 from the final scripts, after it was found stale). What
the style is, as built, what the user said while it was
made and the questions it leaves for GM3: `Docs/Game/Style.md`; the sheets the user saw: `Docs/Game/Style/`.

**What this is not.** Not the humanoid family's builders (`Tools/Models/humanoid/`, GM2's figures): no skeleton, no
export, no palette slots, no detail levels, nothing the game loads. No script of the build runs them, no test reads
them, nothing here is checked against anything. They are kept as they were when the user approved the look by eye: a
changed number changes the look, so they are not to be tidied or redesigned here (a GM3 model in this style is made by
GM3's own scripts, from what GM3's detail round decides).

## Running them (on the PC; Blender only headless)

Into a scratch folder, never the repo (`<out>` below; the run scripts make it). Paths relative to this folder.

1. The faces' pictures, with the system's Python and Pillow: `python3 -B face_tex.py <out>/face.png` and
   `python3 -B man_face_tex.py <out>/man-facetex.png` (2048 × 2048 each, about a second; the same bytes on every run).
2. The figures, in the pinned Blender 5.2 through the repo's own `Tools/Scripts/blender.sh` (`$STATVENTURE_BLENDER`, 5.2
   only, `-b`, no display, 8 threads as the study was rendered): `./run.sh <out> <parts> <views> [scale] [save]` (the
   elf) and `./run-man.sh <out> <parts> <views> [scale] [save]` (the man). `<parts>`: `all`, or some of
   `head,hair,body,outfit` (`head` the head, neck and ears; `hair` the hair and the elf's clips; `body` the bare trunk
   and limbs; `outfit` the clothes and the man's sword). `<views>`: comma-separated names from `VIEWS` in `elf.py` or
   `man.py` (the sheets use `front,three-quarter,side,back,back-quarter,face,face-quarter,face-side,bust`; working
   views: `bust-front`, `bust-other`, `legs`, `chest-*`, `nape` (the elf), `trunk-*`, `hip`, `hip-left`, `legs`,
   `shoulders`, `shoulders-back`, `bust-other` (the man)). `[scale]` multiplies the pixel size and the ink's widths (1:
   1000 pixels to the metre on the whole-figure views). `save` writes `<out>/elf.blend` or `<out>/man.blend`. Each view
   is `<out>/elf-<view>.png` or `<out>/man-<view>.png`, RGBA on a transparent ground, about 4 to 6 s a view on the PC's
   GPU.
3. The sheets: `python3 -B compose.py <out> <sheets>` (the elf's turnaround, close-ups and hero) and
   `python3 -B compose_man.py <out> <sheets>` (the man's three and the pair; it needs the elf's `front` and
   `three-quarter` renders in `<out>` too).

Blender's Python leaves a `__pycache__/` here (git ignores it); the modules are kept byte for byte, so they don't turn
it off as the humanoid family's scripts do.

Proven on 2026-12-02 (the branch `gm2-anime-style`): the face pictures come out byte for byte the manager's; the sheet
scripts make the seven sheets the user saw byte for byte from the manager's renders; both figures rendered from this
copy have the same pixels as the manager's renders in all 18 views the sheets use (`Docs/Game/Style.md`, "The study in
the repo").

## The files

| File | What it holds |
| --- | --- |
| `kit2.py` | The shared kit: sRGB colours; `Curve1` (a smooth curve through knots, cubic Hermite with Catmull-Rom tangents, numbers or vectors), paths along anchors; `MB`, a mesh being made (rings bridged, fans, merging, mirroring, UVs; `build` puts every height through `lifted`); `sweep` (rings along a path), `oval` (superellipse sections), `ellipsoid`; `toon`, the cel material (below). The height stretch: `STRETCH`, `NECK`, `SPLIT`, `CHIN` and `lifted(z)`: the figure is modelled with its chin at 1.392 m and built longer below the chin (legs, trunk and arms by `STRETCH` up to `SPLIT`, the neck by `NECK`), the head carried up unchanged (`HEAD_LIFT`). |
| `face_tex.py` | The elf's face as a picture (Pillow, drawn at 4096 px, saved at 2048): eyes (the white, a tall gradient iris with its rim, the lid's shadow, pupil, glow and highlights, lashes heavy toward a winged outer corner, the lid's fold, the lower lash), brows, blush, the nose (a line down its shadow side and a wedge of shadow under its tip), the mouth and the lower lip's shadow. Its frame: x −0.14…0.14 m, z 1.36…1.64 m, the head as modelled. |
| `man_face_tex.py` | The man's face the same way (its helpers from `face_tex.py`): narrower blue eyes under a heavy straight lid, no lashes, thick low brows, a larger nose, a wider mouth; no blush. |
| `head.py` | The elf's head: skull and face as one surface of rings by height over the chin (`W`, `YF`, `YB`, `YC`, `NF`: half width, front and back depth, centre, roundness), the nose and lips raised out of it (`nose`), grown by `K` = 1.03 about the chin; the face picture's UVs (a front projection); the neck; the long ears with their darker hollow; the hair's ground coat (`cap_mesh`, along the `HAIRLINE`); the locks (`strand`: a lens in section, swelling at its root, pointed at its end) laid on the skull and over the capelet (`hair_mesh`); the gold clips with green stones. |
| `man_head.py` | The man's head on the same construction with his own tables (a squarer jaw, a stronger brow, a larger nose, `K` = 1.10), small human ears, a thicker neck, short hair in spikes (`strand` from `head.py`). |
| `body.py` | The elf's body and outfit: the trunk as rings by height (`TORSO`), the bust as a round form of its own (`bust`), arms with modelled hands (four curled fingers and a thumb; `HAND` their size), legs (`LEG`, `LEG_RADII`), feet (`FOOT`); the capelet (`cape_mesh`, and `cape` for what lies on it), bodice, belt, pleated skirt and underskirt, collar, brooch, bell sleeves, stockings, knee boots. |
| `man_body.py` | The man's body made by setting `body.py`'s tables (a broad trunk, no bust, thicker and longer arms and legs, `HAND` 1.22, larger feet, the tunic's skirt), then his outfit: shirt sleeves, cap sleeves and bracers along the arm, the tunic, belt and buckle, a red scarf with two ends, a sword in its scabbard, trousers, the boots. |
| `elf.py` | The elf's scene: her materials (each its lit and shadow colour), the face's normals leaned toward a ball's (`soften_face`), EEVEE's settings, the Freestyle ink (`setup_ink`), the camera and the sun per view (`VIEWS`, `place`). Entry point (`run.sh`). |
| `man.py` | The man's scene the same way; it sets `kit2.STRETCH` and `kit2.NECK` (taller, a shorter neck) before importing his modules. Entry point (`run-man.sh`). |
| `run.sh`, `run-man.sh` | Run `elf.py` or `man.py` in the pinned Blender, headless, into the folder given. |
| `compose.py`, `compose_man.py` | The sheets: the renders scaled to one height over a blue-grey gradient, a soft ground shadow under each standing figure; the pair at one scale on one ground line. |
| `show.py` | A working tool: `python3 -B show.py <out.png> <height> <in.png> ...` puts renders side by side over a backdrop. |
| `scan.py` | A working tool the manager ran on the elf's saved scene while fitting her skirt to her hips: which pieces have faces just under the skirt's top toward the sides and the back (z 0.97–1.04 m as built, \|x\| > 0.06, y > 0.02; the front is −y), counted by material. In Blender on a saved `.blend`: `env -u DISPLAY -u WAYLAND_DISPLAY "$STATVENTURE_BLENDER" -b --factory-startup <out>/elf.blend --python-exit-code 1 --python scan.py`. |

**The cel material** (`kit2.toon`): a white Diffuse BSDF through Shader to RGB (so the sun's cast shadows count), its
brightness through a constant colour ramp at `band` (0.30 by default) choosing between the material's own shadow and lit
colour, drawn by an Emission shader; with `texture` the lit tone is the face's picture (front of the head only: behind y
0.012 m the plain lit colour) and the shadow the picture times `tint`; `inside` colours back faces; `shine` lays a hard
highlight (a Glossy BSDF over a threshold, only where lit) in its own colour, on the hair only in a zigzag band around
the crown (the ring of light).

## Changes from the manager's scratch copy

The Python modules that build and render the figures (`kit2.py`, `face_tex.py`, `man_face_tex.py`, `head.py`,
`man_head.py`, `body.py`, `man_body.py`, `elf.py`, `man.py`) and `show.py`, `scan.py` are byte for byte the manager's
(`claude-work/gm2/anime-elf/` on the PC, 2026-12-02, as the approved sheets were made); their comments still say
"scratch". Changed only where they named the scratch folder: `run.sh` and `run-man.sh` take the output folder as their
first argument and run Blender through `Tools/Scripts/blender.sh` (they had the cache's paths built in), `compose.py`
and `compose_man.py` take the renders' and the sheets' folders as arguments.

## Known rough points

- A symmetric model-sheet pose (an A-pose, arms hanging a little away from the body), not a pose of the game's.
- No skeleton, no weights: nothing can play a clip; the long hair, the capelet and the skirt are single shells with
  nothing to move them.
- Simple hands (four curled fingers and a thumb on a palm, the same curl on both), simple ears and boots.
- The man's body is the woman's construction with her module's tables set over (`man_body.py`); his head the same
  construction with his own tables; nothing is shared as data.
- The sun turns with the camera (every view lit the same way from its front left and above), and every material has its
  own band, shine and shadow colour: the study's look, not a rule of the game's renderer (`Docs/Game/Style.md`).
- Not lightened: about 196,000 triangles for the elf and 135,000 for the man (measured on the saved scenes).
