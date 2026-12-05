# The anime style (GP-11)

The style every model after GM2 is made in: the user's decision of 2026-12-02 (GP-11, `Docs/Game-Plan.md`, "Decisions
for the plan"), taken after seeing a look study the manager had made on the user's request, an elf woman and a human man
in an anime style. This doc is for whoever plans GM3's art: what the style is as the study built it (facts from its
scripts and sheets), what the user said while it was made, what GP-11's nine answers settle, and what is still open for
GM3's detail round, with what the engine and the data can and can't do today. It decides nothing itself.

Paths are relative to `engine/`. The study: its scripts in `Tools/Models/anime-study/` (README there: how to run them,
what each file holds, the rough points), its sheets in `Docs/Game/Style/`. Measures in metres are the figures' as built
unless they say "as modelled" (the scripts model a figure with its chin at 1.392 m and then stretch it: below).

## The decision, in short

The user's words, two messages of 2026-12-02 (in full with the manager's reading and the nine answers in GP-11): "Now
that the anime models are done, i like them way more that the current player models. For now, finish GM2 as planned,
then i want you to make a note: All future models will have this anime style the test models have, same applies for the
weapons, armors and everything else not mentioned. The current models that are still in the old style will be reworked
when the game is fully ported", and "These old models can be used as reference for when the new models will be made. To
test-fit the new-style weapons and armors, create a single model for each body-style".

So (the manager's reading, GP-11): GM2 finishes as planned with its approved models, parts, emblems and looks; every new
model from GM3 on (figures, weapons, armour, everything else) is made in the study's style; the old-style models are
reworked when the game is fully ported (after the last game milestone), each with its old model as the reference for
what it shows; six fit models (GP-11a–GP-11c, below) carry the new style's gear tests until then.

## The sheets (`Docs/Game/Style/`)

The seven sheets the user saw, scaled to at most 2400 pixels wide (Lanczos) and saved as optimised PNG:

| File | Shows | Size |
| --- | --- | --- |
| `anime-elf-turnaround.png` | the elf: front, three-quarter, side, back | 2400 × 1287, 924 KiB |
| `anime-elf-closeups.png` | her face from the front, three-quarter and side; her bust (three-quarter) | 2400 × 630, 589 KiB |
| `anime-elf-hero.png` | her three-quarter and back three-quarter views | 1608 × 1720, 682 KiB |
| `anime-man-turnaround.png` | the man: front, three-quarter, side, back | 2400 × 1264, 756 KiB |
| `anime-man-closeups.png` | his face from the front, three-quarter and side; his bust | 2400 × 620, 526 KiB |
| `anime-man-hero.png` | his three-quarter and back three-quarter views | 1636 × 1720, 591 KiB |
| `anime-pair.png` | both at one scale on one ground line, front and three-quarter | 2400 × 1331, 949 KiB |

4.9 MiB together. The sheets' blue-grey gradient and the soft ground shadows are the sheets' (`compose.py`), not the
figures'. The elf's close-up sheet was rebuilt on 2026-12-02 from the final scripts, after this task found it stale
("The study in the repo"). The working pictures (before and after each change, the bare head, crops) stay in the
manager's scratch.

## The style as built

### Proportions

| | the elf woman | the human man |
| --- | --- | --- |
| Height, soles to the top of the hair | 1.72 m | 1.80 m |
| The head, chin to crown (bare) | 0.207 m | 0.230 m |
| The head with its hair, chin to the hair's top | 0.231 m | 0.253 m |
| Heads tall, the hair counted (bare head) | 7.5 (8.2) | 7.1 (7.7) |
| Triangles (objects, materials), as the study left them | 195,616 (25, 11) | 134,688 (22, 11) |

Measured on the saved scenes (`approval/anime-elf.blend`, `anime-man.blend` in the manager's scratch, which the scripts
make again with `save`). These measures are the reference for GP-11d: its question's text gave "about 7.5 heads (the
woman 1.72 m, the man 1.81 m)" for both, the user's answer was "As the test models", and the models as built are the
reference: the woman 7.5 heads and 1.72 m, the man 7.1 heads and 1.80 m, both to the top of the hair (1.81 m is the
height his views are framed for, `man.py`'s `TALL`). The manager tells the user the man's measure.

How they are set (`kit2.py`, `head.py`, `man_head.py`):
- **The head larger than life:** the head is modelled at life size and grown about its chin by `K`, 1.03 for the elf and
  1.10 for the man ("larger than life, as drawn heads are"). Over the chin (as modelled): the elf's mouth at 0.028 m,
  the nose's tip 0.047, the eyes 0.084, the brows 0.116, the crown 0.200; the man's 0.030, 0.050, 0.090, 0.110, 0.208.
- **Longer limbs and neck:** the body is modelled with its chin at 1.392 m and built longer below it (`lifted`): every
  height under 1.33 m (the shoulders' level) times `STRETCH`, the neck between 1.33 m and the chin times `NECK`, the
  head carried up unchanged. The elf 1.065 and 1.22 (legs, trunk and arms 6.5 % longer, the neck 22 %); the man 1.115
  and 1.10. Widths are not stretched.
- **The trunk by rings:** half width, depth to the front and to the back and the centre's place by height (`TORSO`, a
  superellipse of power 2.3 between them). As modelled, the elf: waist 0.078 half width, hips 0.156 (0.110 to the back),
  chest 0.114, shoulders 0.118; her bust a round form of its own (`body.bust`: 0.066 m to each side of its middle, 0.082
  up and 0.062 down, 0.066 deep, flat across its front, 1 − r^2.5). The man (`man_body.py`): waist 0.120, chest 0.154,
  shoulders 0.162, hips 0.136, no bust; arms about half as thick again as hers, hands 1.22 times hers, larger feet.
- **The pose:** a symmetric model-sheet pose, an A-pose with the arms hanging a little away from the trunk; no skeleton.

### The face: a painted picture laid on from the front

- **A picture, not geometry** (`face_tex.py`, `man_face_tex.py`; Pillow, drawn at 4096 px and saved at 2048 × 2048): its
  frame x −0.14…0.14 m and z 1.36…1.64 m of the head as modelled, laid on from the front (the head's UVs are a front
  projection, `head_mesh`); behind y 0.012 m the head takes the plain skin colour, so the picture is the face only. In
  shadow the picture is multiplied by a tint (the elf `#f3bfbb`, the man `#eeb9aa`); the face's band is 0.16.
- **The elf's eyes:** large openings about 38 mm wide, a white shaded under the lid, a tall oval iris (25 × 28 mm) in a
  green gradient dark at the top and bright at the bottom, its dark rim, the lid's shadow across its top, a pupil, a
  soft glow at its bottom, a large highlight toward the light (the viewer's left on both eyes) and two small ones
  across; the upper lash thin at the nose and heavy toward the outer corner, ending in a wing and a spike; the lid's
  fold above; the lower lash on its outer part; thin light-brown brows. **The man's:** narrower openings (about 34 mm),
  a smaller blue iris (18 × 20 mm), a heavy straight lid line and no lashes; thick brows, low over the eyes, falling
  toward the nose.
- **The nose** in two parts: raised in the mesh (`nose`: 13.2 mm at its tip on the elf, 16.5 mm on the man, as modelled,
  so it shows in profile) and drawn in the picture as drawn faces have it, a line down its side on the shadow's side and
  a small wedge of shadow under its tip.
- **The mouth:** a small line of a smile, a touch of lip colour and the lower lip's shadow (the elf); a wider, flatter
  line with a slight smile to one side (the man). **Blush:** soft rose ovals on the elf's cheeks; none on the man.
- **The face's normals leaned toward a ball's** (`soften_face` in `elf.py` and `man.py`): each vertex's normal mixed
  with the direction from a centre in the head (0, 0, 1.497 m as modelled, heights squashed by 0.9), by 0.40 over the
  whole head and up to fully on and around the nose (0.40 + 0.60 × the nose's height over 2 mm, on the front), set as
  Blender's custom normals. So the face shades as one round form and the nose casts no shading of its own: the drawn
  nose does that.

### The ears

The elf's: long blades (about 0.13 m) out, back and a little up from the side of the head, their broad side to the
front, tapering to a point that lifts about 12 mm, a darker hollow on the front (`ear-inner`). The man's: small human
ears (about 33 × 63 mm) standing about 32° off the skull, a darker hollow in each. (Both grown with the head by `K`.)

### The hair: pointed locks over a ground coat, a ring of light

- **The ground coat** (`cap_mesh`): a shell over the scalp along a hairline curve, 5 mm off the skull and rising to
  about 23 mm at the crown, so no skin shows between the locks.
- **The locks** (`strand`): each a lens in section (rounder on its outer side), swelling at its root, pointed at its
  end, swept along anchors laid on the skull (and for the elf over the capelet). The elf: seven fringe locks, the middle
  one between the eyes; a lock framing each side of the face to the jaw; a long lock before each ear lying forward over
  the capelet and hanging past its edge; eleven long locks down the back to the hips, every second one lying over its
  neighbours, their ends at different heights, and ten more under them; a gold clip with a green stone over each temple.
  The man: six fringe locks swept to his left, ten locks around the top standing off the head, eight shorter ones over
  the ears and the nape flicking out, three over the crown's back, sideburns.
- **The ring of light** (`kit2.toon`'s `shine` with a band): a hard highlight (Blender's Glossy BSDF, roughness 0.55,
  shown where it passes 0.30 and the surface is lit) only inside a band around the crown, 0.150 × `K` over the chin on
  the elf (0.158 × `K` on the man), 13 mm wide each way (11 on the man), its lower edge a zigzag of 13 teeth 16 mm deep
  and its upper edge one of 21 teeth 10 mm deep (14 and 9 on the man). Pale cream `#fffbe6` on her blonde hair, light
  brown `#c79a68` on his.

### Shading: two tones, coloured shadows, each material its own

Every material is a cel material of two tones (`kit2.toon`): the sun's diffuse light on a white surface, cast shadows
included (Shader to RGB), through a constant ramp at the material's band, chooses its own shadow colour or its own lit
colour, drawn flat (Emission). The shadows are coloured per material, not mixed toward the ink: rose on the skin, warm
orange-brown on the blonde hair, blue-green on the green cloth, lilac-grey on the white. The bands differ: 0.16 for the
skin and the face, 0.22 for the hair, 0.30 for the rest. Gold, the gems (and the man's unused steel) carry a hard
highlight (thresholds 0.8 to 0.9). Cloth seen from inside (the skirt, the capelet, the sleeves) takes a darker `inside`
colour. No hatching. The figures shade with their own cast shadows (the sun casts them and the diffuse shader sees
them): the hair's locks fall as pointed shadows on the face, the ears' on the cheeks, the jaw's on the neck (the man's
`face-side` view shows all three).

### The ink

Blender's Freestyle, visible lines only, round caps (`setup_ink`): an outline of 2.3 px (the contour) and inner lines of
1.25 px (silhouettes, open borders and material boundaries; no creases), at 1000 pixels to the metre on the whole-figure
views (the widths scale with the render's scale). A dark warm ink, not black: `#4a2a2c` for the elf, `#43282a` for the
man. The face's features are painted, not inked.

### The light and the render (the study's)

One sun of strength π (a white surface facing it shows white), 0.8° across, soft shadows (jittered); it turns with each
view's camera, from the viewer's front left and about 28° above (toward −0.20, −0.86, 0.47 before the view's turn), so
every view is lit the same way. EEVEE, 64 samples, a 1.2 px filter, the Standard view transform, a transparent ground,
8-bit PNG; a 110 mm lens on a 24 mm vertical sensor (the views' heights in metres).

### The palettes (sRGB; lit / shadow, and inside where there is one)

| Material | The elf | The man |
| --- | --- | --- |
| skin, face | `#ffe9dc` / `#f1b8b0` (the face's tint `#f3bfbb`) | `#fbdec6` / `#e8ab98` (tint `#eeb9aa`) |
| ear's hollow | `#f6c2b6` / `#e39d98` | `#eeb9a6` / `#d6978a` |
| hair | `#f7e6b1` / `#e0b582`, shine `#fffbe6` | `#8a5d3c` / `#57352a`, shine `#c79a68` |
| main cloth | green `#2f7d57` / `#1c5149`, inside `#184840`; dark green `#256548` / `#16423f`, inside `#123a36` | blue `#2f5fae` / `#1c3a7c`, inside `#172f66` |
| white | `#fdf6ea` / `#d6cbd9`, inside `#c9bdcf` | the same |
| gold | `#f0c75e` / `#b98237`, shine `#fff3c2` | the same |
| leather | `#8f5b3d` / `#5c3530`, inside `#4a2a28`; dark `#5a3528` / `#3a2020` | the same |
| others | gem `#48dba4` / `#178a6a`, shine `#e9fff4` | red `#cc3b30` / `#8c2434`, inside `#7a1f2e`; slate `#53566e` / `#33354a`; steel `#dfe6ee` / `#8f9db3` (made, not used) |
| ink | `#4a2a2c` | `#43282a` |

The painted faces' own colours: the elf's skin (255, 233, 220), green irises from (9, 58, 56) to (176, 244, 178), brows
(176, 132, 84), lashes (44, 26, 32), blush (255, 150, 150); the man's skin (251, 222, 198), blue irises from (14, 36,
84) to (140, 204, 244), brows (78, 50, 38).

### The outfits' construction

Every piece is a shell of its own built by script over the body (the skin under it is modelled too), its forms from
smooth curves through tables of numbers (`Curve1`), rings swept along paths (`sweep`) with superellipse sections
(`oval`), and ellipsoids; smooth shading; trims as separate rows of faces in gold.
- **The elf** (`body.py`): a white bodice (the trunk's rings 5 mm out) with a gold seam down its front; a leather belt
  with two gold rims and an oval gold buckle with a green gem; a green skirt widening downward in 16 soft pleats with a
  gold hem and a white underskirt of 32 pleats under it; a dark green capelet (its line from the collar out and down,
  blended between front, side and back, 11 folds rippling at its hem, gold trim rows); a white stand-up collar; a gold
  brooch with a gem; bell sleeves from above the elbow widening to the wrist, worn apart from the dress, with a gold
  band and cuff; white stockings over the knee with a green band and a gold edge; knee boots with a turned cuff, a gold
  rim, a small heel and a pointed toe turned out 9°.
- **The man** (`man_body.py`): a white shirt's sleeves along the arm, short blue cap sleeves with gold trim over them,
  leather bracers with gold rims; a blue tunic (the trunk's rings 7 mm out) with a gold seam and collar trim and a skirt
  to the upper thigh in eight soft folds with a gold hem; a leather belt with gold rims and a round gold buckle; a red
  scarf (a thick ring round the neck, a knot behind the right shoulder, two wide blunt ends down the back); a sword in
  its scabbard at the left hip, the grip forward (dark leather scabbard, gold throat, chape, guard and pommel, a leather
  grip); slate trousers; knee boots as hers on his tables.
- **The hands:** four modelled fingers, each in three parts curled toward the palm, and a thumb, on a palm; the same on
  both hands.

## What the user said while it was made (2026-12-02)

The user's words as said to the manager, in the order said, with what the manager did (from the manager's log). Each is
a rule for the next model in this style.

1. **"The head is shaped very weirdly. Whats up with that? And she is not slim enough for an elf"** (on the first
   sheets). The manager had looked at the head only with its hair on; bare, the faults were plain: the skull far too
   tall (the eyes at a third of its height), the nose's tip level with the eyes' lower edge, the chin as far forward as
   the lips, the cheeks a straight V. The head was rebuilt (the crown lowered from 0.228 to 0.200 m over the chin, the
   eyes at 0.084, the nose at 0.047, the chin falling back, rounder cheeks, the head's scale 1.07 → 1.03), the body made
   slimmer twice over (waist 0.100 → 0.078 half width, hips 0.158 → 0.127, the limbs about a fifth thinner, the capelet,
   skirt and sleeves narrower) and taller (legs, trunk and arms 6.5 % longer, the neck 22 %: about 7.5 heads). *The
   rule:* a head is judged bare, from the front and the side, before the hair goes on; a race's build is checked against
   what the race is (an elf tall and slender).
2. **"She has no nose, at least not a visible one".** The nose was made taller in the mesh (0.0100 → 0.0132 m, clear in
   profile) and drawn in the face's picture: a line down its side on the shadow's side and a wedge of shadow under its
   tip (the small mark there before could not be seen from the front). *The rule:* a nose that shows from every side.
3. **"Increase the size of her bust, thighs and hips by a bit".** The bust 0.019 → 0.027 m deep, the hips 0.127 → 0.139
   half width (0.088 → 0.097 to the back), the thighs about a tenth thicker; fitting the skirt to it showed three flaws,
   fixed: the skirt came through the belt, a hip showed through it as a speck, skin showed under the belt at the back.
4. **"I dont see any difference. Increase it more".** The first step had been too small and sat under the capelet and
   the skirt. The bust 0.042 m deep with the capelet's front pushed out over it, the hips 0.156 and 0.110, the thighs
   0.075 at the top; the skirt and the arms' hang refitted, the waist unchanged; a picture of before and now (front,
   three-quarter, side). *The rule:* a change of size is shown beside the state before, and its first step is one that
   can be seen.
5. **"Increase the size of the bust some more".** 0.042 → 0.058 m deep, a little wider and taller, the capelet's front
   let out over it, the front locks' ends kept clear; before and now shown.
6. **"The bust just got pointier, not bigger".** Only a narrow bump's height had been raised. The bust was rebuilt as a
   round form of its own (as under "Proportions"), the trunk and the bodice meshed finer for it, judged first on the
   bare trunk from the side, three-quarter and front. *The rule:* bigger means more volume (wider, taller, rounder), not
   a higher peak.

Then "Now create a Male Human using the same style": the man, made the same way and checked bare (head front,
three-quarter, side) before the hair; four flaws were found and fixed before he was shown (upright locks that read as
horns, a sleeve twisted half a turn over the shoulder, the scarf's end reading as a tie, a sword too thin). After both:
the decision (GP-11).

## What GP-11's answers settle (the user, 2026-12-02)

In full in `Docs/Game-Plan.md`, GP-11a–GP-11j; decisions for GM3's art and engine work, not GM2's.
- **The six fit bodies approved** (GP-11j, 2026-12-02, "Yes, all six"): the basis for test-fitting new-style weapons and
  armour, in the manager's scratch until a step of GM3 brings them in; kept for GM3: the men's plain shoulders, the hair
  stiff until simulated, the left hand touching the bust in the ready stance, no "contacts kept" data for them yet.
- **The fit models** (the user's "create a single model for each body-style"): six, a man and a woman in each of the
  slender, average and strong builds, with human proportions; the other races fitted later through their size ratios
  (GP-11a). Made now, beside GM2, by the manager (Blender work), GM2's steps unchanged (GP-11b, not the recommendation,
  which was at GM3's start): in the manager's scratch until a step brings them into the repo. Each on the game's
  skeleton (the one the 34 clips play on), weighted to it, in plain close-fitting underclothes, so gear attaches as in
  the game and is checked standing, walking and swinging (GP-11c).
- **Proportions:** "As the test models" (GP-11d), GM2's Q1; slender and strong differ in girth and muscle, not in height
  or head size. The question's text gave "about 7.5 heads (the woman 1.72 m, the man 1.81 m)" for both; the models as
  built are the reference: the woman 7.5 heads and 1.72 m, the man 7.1 heads and 1.80 m, to the top of the hair
  ("Proportions" above).
- **The skeleton:** the new-style models carry extra bones so long hair, skirts and capes can swing (GP-11e, not the
  recommendation, which was the game's bones as they are). **The hands:** five fingers modelled, the four moving as one
  block and the thumb on its own, no finger bones (GP-11f, as GM2's Q2; the game's skeleton has these two bones a hand,
  `fingers` and `thumb`, `Tools/Models/humanoid/rig.py`). The keying kit's bounds for the 34 clips
  (`Tools/Models/humanoid/clips/kit/bounds.json`: wrist bends, grips in reach, the ground) have not been measured on
  these proportions; the fit models are the first figures that play the clips in this style (GP-11i).
- **The swinging:** simulated by the engine, spring bones swinging from the body's own movement in every clip, with no
  keying; a new engine part (springs, simple collision with the body), tested by its rules rather than against Blender
  (GP-11g). It swings long hair, skirts, capes and capelets, wide sleeves, scarf ends and similar hanging pieces, and a
  little soft movement of the bust on female bodies (GP-11h, not the recommendation, which was hair and cloth). This
  differs from M7's rule for secondary motion, keyed in each clip with no simulation and no spring bones
  (`Docs/Engine-Plan.md`, "Decisions for M7"; `Docs/Animation.md`). **Tails too** (the user's Q85, 2026-12-03, "Simulated
  like hair", `Docs/Game/Hero.md`): each race's tail gets a chain of bones the same simulation swings and bends, resting
  on the ground instead of passing through it; GM2's tails stay rigid as approved until then, before any battle.
- **When:** the fit models are made now with the extra bones in them (they play the 34 clips with hair and cloth still
  stiff); the engine part is planned and asked about in GM3's detail round and built first in GM3 (GP-11i).
- **The fit models as found (2026-12-02, the manager's work since the answers, in the manager's scratch):** they stand
  on the game's own rig (`Tools/Models/humanoid/rig.py`'s `build_rig` on their joints: the 23 moving bones and 7
  sockets, the limbs along the game's human rest directions), and the game's clips play on them by bone names, the
  locations scaled by the leg's measure; the woman's carry `bust.L` and `bust.R` and chains of bones down the long hair
  (26 on the first build of it), all without motion until the engine part exists. Later the same day: the six fit bodies
  exist in the manager's scratch as builders and `.blend` files; on them the game's sword and shield sit on
  `socket.hand.R` and `socket.shield.L` and follow the clips; the woman's long hair is weighted to seven chains of bones
  under the head (five down the back of four links each, one of three at each side of the face: 26 bones) and her bust
  to `bust.L` and `bust.R`; turning those bones moves the hair and the bust, and nothing moves them yet. What their
  first poses showed is open question 10 below.

## Open questions for GM3's detail round

Questions only, for the manager to put to the user with the question tool; each with what the engine and the data do
today (read from the code and the docs on 2026-12-02, `main` at `7c343cb4`). None is answered here. **Since 2026-12-04**
GM3's detail round, its picture round (O1–O3) and the manager's decisions have answered, decided or deferred each; the
line *Since 2026-12-04* under each says which and where (`Docs/Game/Arms.md`, "Decisions"); the text above it is kept
as written.

1. **The spring bones in the engine and its data** (GP-11g–GP-11i leave the design open): where a part's or a garment's
   extra bones live and how they join a figure's skeleton; their parameters (stiffness, damping, limits, gravity, how a
   modder sets them); the collision shapes against the body; how the part is tested by its rules; what the old-style
   models do meanwhile. *Today:* the humanoid skeleton is 23 deforming bones (hips, spine, chest, neck, head; per side
   shoulder, upper arm, forearm, hand, fingers, thumb, thigh, shin, foot) and seven sockets, every body having every
   bone (`rig.py`); GM2's hair is bound rigidly to the head and its tails to the hips (`rig.bind_rigid`), its outfits
   skinned to the body's bones. A garment is skinned to its wearer by bone names (`Animation/Gear.cs`, `Garment`): a
   garment joint the wearer has moves as the wearer's bone of its name; one the wearer lacks moves only with its parent
   in the garment's own hierarchy, and nothing else drives it. Clips are shared by bone names and keyed on the human man
   (the keying kit, `Tools/Models/humanoid/clips/kit/`); a clip's hips are placed by the body's legs ("the figure's
   ground", GM2-P22) and its contacts kept on every body (GM2-P37). The engine has no simulation of any kind for
   figures; everything a figure does is evaluated from clips, comparable with Blender's evaluation
   (`Docs/Animation.md`), which the springs won't be.
   *Since 2026-12-04: decided.* The reference, the step, the data path, the seek, the references and the ground
   (GM3-P2–GM3-P7), each piece bringing its own chain (GM3-P8), the videos (GM3-P9), the test models (GM3-P10); the tails
   keep their shape (Q3); collision with the body and the ground only (Q16). Built by Arms.md's steps 1 and 5.
2. **The painted face.** It needs a picture on a figure's material. *Today:* a model's material
   (`Render3D/ModelData.cs`, `ModelMaterial`) holds a name (its palette slot), a base colour, double-sidedness,
   emission, unlit and hatching, and no picture; the importer keeps a primitive's first UV set (`TexCoords`, glTF's
   `TEXCOORD_0`) and the vertex buffer carries it (`MeshVertex.uv`), but no mesh shader samples a picture
   (`mesh_cel.frag`) and `GltfImport` reads no images; the exports write none (`export_image_format="NONE"`,
   `Tools/BlenderReference/make_models.py`). GM2's design says it: one colour per material, no textures or vertex
   colours, the eyes, brows and lips geometry with their own materials (`Docs/Game/Hero.md`, "The humanoid rig family",
   "What the engine limits today"). The only pictures the 3D side reads are the terrain's height and cover images. The
   study's face also needs its shadow (the picture times a tint), the plain colour behind the face (a test on the
   surface's place), and its filtering (Blender's Cubic, 2048 px); a face picture can't blink or change expression (GM2
   has no face bones and no expression clips, Q2), unless pictures are swapped, which nothing does today.
   *Since 2026-12-04: deferred* to the first milestone that shows a new-style face in the game (GM3-P21: after GM3's Q1
   and Q8 none is shown in GM3), with the picture's size and the Blender reference (point 8).
3. **The face's leaned normals.** *Today:* the engine draws a model's own normals (the file's, `ModelPrimitive.Normals`)
   and, since the posed-normals task (2026-12-02, GM2-P24), keeps them as Blender keeps a glTF file's normals, custom
   normals in each smooth fan's space turned with the pose (`CornerFans`, `normals.comp`; `Docs/Renderer-3D.md`, "GPU
   skinning, how it's done"), measured on GM2's figures within 0.23° of Blender's. Whether a glTF export of the study's
   head carries its custom normals as the file's and the engine then shades the face as Blender does has not been tried
   (no model with normals leaned like the face's is among the engine's tests). The ink doesn't use them: the engine's
   crease test takes each triangle's own face normal.
   *Since 2026-12-04: settled by a trial* (GM3's engine and art survey, lavapipe): the export carries the leaned normals
   exactly and the engine shades them as Blender does; nothing more is needed (Arms.md, "What exists", "The engine").
4. **The look's tones against the game's look** (`render.style`, the game's "Ember, hearth",
   `Tools/Models/humanoid/looks/ember-hearth.json`). *Today:* a material's two tones come from its palette slot: the lit
   colour from the palette, the shadow from the palette's own shadow tone for that slot when it has one
   (`Render3D/Palette.cs`, `PaletteTone`), else the lit colour mixed toward the ink by the style's `shadowMix` (0.58 in
   the game's look); a material whose slot the palette lacks keeps its own base colour with the mixed shadow, so a fixed
   material can't carry its own shadow colour. The look files can give slots shadow tones (`"shadows"`, empty in the
   game's look); a race's swatches give one colour each (`race.swatch`) and the game's figure builder fills the palette
   with colours only (`Figures/HeroFigure.cs`). One band edge for a whole view (`bandEdge`, 0.36), no highlight or shine
   of any kind, no band clipped to a region, no colour for back faces; hatching in every shadow area unless a material
   turns it off (`hatch = 0`; the game's look hatches at 0.5 toward the ink, the study not at all); one white sun fixed
   in the world per look (the game's from the screen's left, Q68), not one turning with the camera; and figures receive
   no shadows, not even their own (Decisions for M6, `Docs/Renderer-3D.md`, "Shadows"), where the study's figures shade
   with their own cast shadows. The game's look is a record a mod can restyle (Q12); the study's colours (bright,
   saturated) are not the game's (dark, muted, on a dark warm ground). Q7 of GM2's detail round: a new renderer rule
   only when the user asks for one.
   *Since 2026-12-04: decided for GM3's new-style models* (gear and the mannequins): their own lit, shadow, shine and
   glow tones, a band each, a hard highlight following the view, no hatching, flat two tones (GM3-P14–GM3-P16,
   GM3-P18). *Answered* in the picture round (Arms.md, "The picture round"): the study's colours everywhere, also beside
   the old-style heroes (O1, "The study's look"); new-style figures cast shadows on themselves on every view (O2, "Yes,
   on every view"; Arms.md's step 6b). *Not decided:* the swatches' shadow tints and the hair's ring, which no GM3
   figure needs (Arms.md, "The look for new-style models").
5. **The ink.** *Today:* the outline's and the inner lines' widths, the ink's colour and the crease angle are the look's
   (the game's: 3.0 and 1.8 px at a device scale of 1, `#080605`, 120°), drawn at a fixed width on screen whatever the
   model's size; lines from silhouettes, open edges, creases and breaks in a surface, and none at colour boundaries
   (`Docs/Renderer-3D.md`, "Ink lines"). The study's: 2.3 and 1.25 px at 1000 pixels to the metre, a warm dark ink,
   lines at material boundaries, no creases. The game's figures are drawn far smaller on screen than the study's views
   (the sheet's portrait panel is 480 px, Q49), so the same pixel widths sit heavier on them.
   *Since 2026-12-04:* widths per kind of view, decided (GM3-P17); the ink's colour and lines at material boundaries
   *answered* by O1 ("The study's look"): the study's warm brown ink and lines where materials meet for new-style models
   (Arms.md, "The picture round"; step 6 confirms the ink's colour against "The ink" and "The palettes" above).
6. **Gear in the new style on the old-style bodies until they are reworked.** *Today and decided:* garments are made per
   body and skinned (Decisions for M7), each armour piece fitted to each of the maker's 54 bodies and the humanoid enemy
   bodies that wear forged armour (GM3-3), fitted by script so a rebuild runs the fit again (`Docs/Game/Hero.md`, "The
   Blender script family"); weapons are rigid items on the skeleton's sockets; the higher the rarity, the more fantastic
   (GM3-6). GP-11 has new-style gear test-fitted on the six fit models while the game's heroes keep GM2's 54 old-style
   bodies until the rework after the port. Open: whether GM3's gear is also fitted to the 54 old bodies for the game
   until then, in which look it is shown on them, and what is fitted again when the bodies are reworked.
   *Since 2026-12-04: answered* by GM3's Q1 ("Fit models only"): armour on the six fit bodies now and on the reworked
   bodies later, the heroes in their plain outfits holding weapons and shields; armour's large picture on a plain
   mannequin (Q8); the look of the weapons and shields beside the old-style heroes *answered* by O1 ("The study's
   look": the study's look in their hands too; Arms.md, "The picture round").
7. **The maker's parts and swatches on such figures.** *Today:* GM2's maker offers about six modelled faces per race and
   sex (Q16, Q40), hair, beards, head pieces and marks as models (Q61: 20 and 20 hair styles, 12 beards, 8 head pieces,
   6 marks; a mark made for each face, Q65), and per race a list of swatches per palette slot (Q17, Q63: the human's
   skin 8, hair 10, eyes 8, lips 4 …), a swatch recolouring every material of its slot. A painted face carries its
   colours in its picture (the irises, brows, lips, blush), which a slot's swatch doesn't reach; marks on a painted face
   would be painted too. GP-11 reworks GM2's parts with the rest after the port; what the maker offers on a new-style
   figure (faces as pictures, eye and lip colours, marks, hair) is open.
   *Since 2026-12-04: deferred* to the rework (GM3-P21: how a painted face takes the maker's colours with it).
8. **The Blender reference for textured figures.** *Today:* every figure is held to Blender's render of the same model
   in the same look (`ReferenceLimits.DetailedFigure`, GM2's Q55, Q58, Q60), Blender's side built from the look file's
   slots and style by the family's `render.py` and `assemble.py` with the ink laid over the shading as the engine lays
   it; no reference has a picture on a model (the harness's only image textures are the terrain's covers,
   `Tools/BlenderReference/render_scenes.py`). The study's own material (`kit2.toon`: Shader to RGB, a Glossy highlight,
   a mask by position, Cubic filtering) is EEVEE's and has no counterpart in the engine. How a picture is filtered on
   both sides, and at what limits a painted face is compared, is open; the spring bones are tested by their rules
   (GP-11g).
   *Since 2026-12-04: deferred* with the pictures on materials (GM3-P21); the springs off in the figure comparisons with
   one skinning check on a simulated pose (GM3-P6).
9. **Detail levels and model sizes.** *Today:* two levels from one sculpt, "full" for the sheet, the maker and the
   carousel and "battle" for the stage (GM2-P20); a geared man 57,546 triangles in 23 primitives at the full level,
   16,686 in 22 at the battle level (Q54, one primitive per material and ink flag, GM2-P19); a pack per race (Q77):
   `models.pak` 10.9 MB, `models-elf.pak` 9.6 MB, `models-dark-elf.pak` 5.3 MB on `main`; a smaller model record waits
   for GM3's armour (GM2-P46); those sizes are `main`'s at `7c343cb4`. Pictures can be pack entries as files (`ui.pak`
   holds the emblems' PNGs), but no model record names one. The study, not lightened: 195,616 triangles for the elf and
   134,688 for the man, and a 2048 × 2048 picture a face (130 KB and 76 KB as PNG; 16 MiB each as 8-bit RGBA in memory,
   before any mip levels).
   *Since 2026-12-04: decided:* the budgets set after a lighten trial on a fit body (GM3-P24, Arms.md's step 2); the
   smaller model record still not now, measured again with the first armour batch (GM3-P23); a face picture's size
   deferred with the painted face (GM3-P21).
10. **What the fit bodies' first poses showed** (the manager, 2026-12-02; open points for GM3's questions, as found):
    without the engine's "contacts kept" data for these bodies the shoes stand up to 5 cm off the ground's level in some
    clips (GM2-P37's contact groups are data the clip library names with the body it was keyed on, the man in his
    outfit, `Docs/Game/Hero.md`, "Contacts kept"); in the ready stance the left hand's fingers enter the woman's bust;
    long front locks pass through a raised forearm or a shield until they are simulated with collision.
    *Since 2026-12-04:* the locks collide with the arms but not with shields (Q16); the shoes and the hand measured on
    the bodies in the engine by Arms.md's step 2 and reported. *Measured 2026-12-05* (Arms.md, "How it works", step 2):
    in the engine the shoes stay within 2 mm of the ground (but the women's right shoe 10.6–11.7 mm under it in
    `meditate`) and no left hand enters the bust; the right hand enters the top in `bow`, `swing` and `thrust`, and the
    locks pass through a forearm 10–20 mm in nine clips.

## The study in the repo

The scripts are the manager's, copied on 2026-12-02 (the branch `gm2-anime-style`): the modules that build and render
the figures byte for byte, only the run and sheet scripts given their folders as arguments (`Tools/Models/anime-study/`,
README). Proven the same day, headless, into scratch (`claude-work/gm2/anime-style/` on the PC):
- the two face pictures from the copy are the manager's byte for byte;
- the two sheet scripts make the seven approved sheets byte for byte from the manager's renders;
- both figures rendered from the copy (the pinned Blender 5.2.0, 8 threads), every view the sheets use, against the
  manager's renders: all 18 views have the same pixels (their files differ only in the date and render time Blender
  writes into a PNG). The elf's three face views had been rendered before the capelet and the front locks were changed
  for the user's corrections 4 and 5 above (1.3–2.0 % of their pixels differed, along those outlines); this task found
  it, the manager rendered them again from the final scripts and rebuilt her close-up sheet the same day, and the copy's
  renders equal those.
