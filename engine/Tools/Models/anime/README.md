# The anime family (GM3 step 2, 2026-12-05)

The six fit bodies the user approved (GP-11j) as mannequins, and the fit woman's long hair as a part of its own, made in
Blender by script into `engine/Assets/Models/anime/`. Everything in `Docs/Game/Arms.md`: "The fit bodies in the repo",
the decisions GM3-P46, GM3-P49 and GM3-P50, and "How it works", step 2 (the counts, the lighten trial, the clips'
findings).

**Where it comes from.** A port of the manager's approved builders (`claude-work/gm2/anime-fit/` on the PC, which this
family never changes or needs): the same shapes, vertex for vertex (every piece of the six bodies and the women's hair
was compared with the approved `.blend` files). What changed is the form: one tone through one palette slot instead of
the study's colours, no face picture, no UVs, every piece joined into one mesh, a manifest, and a byte-for-byte build.
The game's skeleton comes from `Tools/Models/humanoid/rig.py`, read and never changed.

## The files

- `manifest.json`: every model, its builder (`module:function` here), its args, its level and its `.glb`.
- `figure.py`: the builders, `mannequin_model` and `hair_model`, and the slot material.
- `fitbody.py`: the six builds. `configure(sex, build)` puts the shared tables back from a snapshot first, so models build the same in any order in one Blender.
- `body.py`, `head.py` (the woman's head, ears and hair), `man_head.py`, `kit2.py`: the manager's shapes. `kit2.py` is his kit, unchanged but its header.
- `skeleton.py`: the game's skeleton on the fit body's joints, the bust's bones, the hair's chains, every piece's weights.
- `detail.py`: every piece's rings and points in one table. `FULL` holds the approved counts, and the only level built.
- `tones.json`: the slots' tones: `mannequin` (GM3-P46's warm light grey) and `hair` (the approved blonde).
- `rest/`: the game's average bodies' rest directions, which the limbs follow.
- `build.py`: the manifest's runner, run inside Blender.
- `study.py`: renders a model the way the approved sheets were made (toon bands, Freestyle ink, a clip laid on the figure, gear on its sockets), for comparisons.

## Running it (on the PC; Blender 5.2 only, headless)

- `Tools/Scripts/make-anime.sh build [name ...]`: builds the manifest's models (or those named) into `Assets/Models/anime/`. It takes about 20 s for all seven, with 8 threads.
- `Tools/Scripts/make-anime.sh check [name ...]`: builds them into a scratch folder and compares each with what is committed, byte for byte.
- `Tools/Scripts/make-anime.sh render --out <folder> --name <stem> --model <glb> [--hair <glb>] [--views front,three-quarter,side,back | pose,pose-front,pose-side,pose-other] [--clip <clip>@<s>] [--gear <item>@<socket>+...] [--sway <degrees>] [--scale <x>]`: renders into scratch, never the repo.

The tests (`Tests/Statventure.Tests/Anime/`) read the committed models and need no Blender.

## On purpose unlike the humanoid family

- **Double-sided materials** (GM3-P49). `make_models.material` makes one-sided ones. Here Blender's backface culling stays off, as in the approved renders, so a lock or a hem swung by its chain shows its inside.
- **Not packed** (GM3-P50). `make-models-pack.sh` prunes `Assets/Models/anime/`, and `HumanoidPackTests` leaves it out, until step 18 packs the mannequins with the first armour batch.
- **No spring extras yet** (GM3-P50). The hair's 26 chain bones and the bust's two are plain bones. Their extras, and the colliders, are step 5's, in the form step 1 settles.
