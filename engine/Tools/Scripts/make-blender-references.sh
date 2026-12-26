#!/usr/bin/env bash
# Makes the 3D test models and references with Blender 5.2 (Docs/Renderer-3D.md):
# 1. Tools/BlenderReference/make_terrain.py writes the test terrain (Data/Terrain) and make_models.py
#    builds the test models and exports them as .glb into Tests/Statventure.Tests/Data/Models (the
#    scripts are their source);
# 2. Tools/BlenderReference/render_scenes.py renders the test scenes with EEVEE into
#    Tests/Statventure.Tests/Golden/r3d-*.png (and r3d-*-ink.png, Freestyle's lines), and into
#    Actual/blender-glow the glowing parts, their models' coverage and the particles alone;
# 3. Tools/BlenderReference/compose_glow.py lays the glow's halo into them (Pillow, as the lizardman's
#    compose.py), then the particles over all (in linear light), using those files up;
# 4. Tools/BlenderReference/evaluate_animations.py evaluates the animated models' actions at the
#    animation scenes' times (Docs/Animation.md) into Tests/Statventure.Tests/Golden/anim-*.json.
# 5. The sandbox's figure mode's scenes (Reference/figure-scenes.json, GM2 step 3a: the frame's sample in looks, as
#    the figure mode draws it) are rendered as the test scenes are, into Golden/r3d-figure-*.png; so are the humanoid
#    family's (Reference/humanoid-scenes.json, GM2 step 4a: the game's committed models, engine/Assets/Models, assembled
#    and in the game's look), into Golden/r3d-humanoid-*.png.
# 6. The looks the game builds into figures (Reference/assembly-looks.json, GM2 step 5: looks against the game's data and
#    the tests' own beside it, written by the game's tests, AssemblyTests) are assembled by the humanoid scripts'
#    assemble.py from the data on its own (Reference/assembly-scenes.json) and rendered so, into Golden/r3d-assembly-*.png.
# 7. The race emblems (Reference/emblem-scenes.json, GM2 step 10: the game's committed emblems, engine/Assets/Models, in
#    their races' colours and the game's look from the pictures' camera, over black and over white; written by the game's
#    tests, EmblemReferenceTests) into Golden/r3d-emblem-*.png, from which the game's tests make the emblems' pictures.
# 8. The game's live views (GM2 step 11): the figures the sheet, the race carousel and the maker show (Reference/
#    live-view-looks.json, written by the game's tests, LiveViewReferenceTests: each look with its screen's view size,
#    ground, scale, sun and its stand's moment) assembled as in 6 (Reference/live-view-scenes.json) and rendered into
#    Golden/r3d-live-*.png; and the carousel's rocking emblems as their views hold them (Reference/live-emblem-scenes.json,
#    written by the same tests) rendered into Golden/r3d-live-emblem-*.png.
# 8b. The item pictures (GM3 step 14): each sample's still and details' picture as its scene holds it (Reference/
#    item-picture-scenes.json, written by the game's tests, ItemPictureReferenceTests: the stand-ins and the fit bodies by
#    their files, their tones, the pictures' camera, light and style) rendered into Golden/r3d-item-*.png.
# 9. The posed models' normals (Reference/normal-scenes.json, the GM2 normals task: the test model normals.glb in poses,
#    written by the tests, CornerNormalsTests): Tools/BlenderReference/evaluate_normals.py writes Blender's evaluated
#    corner normals into Golden/normals-*.json.
# 10. The forged items' parts alone (Reference/part-scenes.json, GM3 step 18: the two part families' models on sheets as
#    the game assembles and colours them, written by the game's tests, PartReferenceTests, with
#    STATVENTURE_PART_SCENES=write; git-ignored, its hash committed): the families' models built afresh by
#    make-parts.sh glb into a scratch folder of the run's own (about 470 MB under $TMPDIR, removed after; the packs alone
#    are committed, the user's Q139), rendered into Golden/r3d-part-*.png; and the forged items worn (Reference/
#    forged-looks.json, written by ForgedAssemblyTests: an assembly list whose gear holds composite items) assembled by
#    assemble.py with the families' build beside Assets/Models' humanoid models (Reference/forged-scenes.json, its model
#    folder named "parts") and rendered into Golden/r3d-forged-*.png. Only when no names are given or one starts with
#    "part-" or "forged-". The forged looks hold shields too (batch 2a): the shields' family is built beside the two.
# 10b. The armour and the shields (Reference/garment-scenes.json, GM3 step 18, batch 2a: every garment worn by its fit
#    body and every shield on sheets as the game makes their figures, written by the game's tests, GarmentReferenceTests,
#    with STATVENTURE_GARMENT_SCENES=write; git-ignored, its hash committed): the garments' and shields' families built by
#    make-parts.sh glb into the run's scratch (hours of Blender for the garments), the fit bodies beside them, rendered
#    into Golden/r3d-garment-*.png and r3d-shield-*.png. Only when no names are given or one starts with "garment-" or
#    "shield-".
# Run the tests once first: they write Tests/Statventure.Tests/Reference/r3d-scenes.json,
# anim-scenes.json, figure-scenes.json, humanoid-scenes.json and normal-scenes.json (and the game's tests
# assembly-looks.json, emblem-scenes.json, live-view-looks.json, live-emblem-scenes.json, item-picture-scenes.json,
# forged-looks.json and, when asked to, part-scenes.json and garment-scenes.json). Extra arguments name the scenes to render or evaluate (all by
# default).
#
# --parts <folder> (GM3 step 18, batch 2a; before --out): the families' .glb files are taken from <folder> (a
# make-parts.sh glb build of the four families, as 10 and 10b would build them) instead of being built (hours for the
# garments).
#
# --out <folder> (GM2 step 3a): everything is made into <folder> instead, laid out as the test project
# (<folder>/Data/Models, Data/Terrain, Golden, Actual/blender-glow, with the scene files copied into
# <folder>/Reference so the models' and terrain's folders resolve there); nothing committed is
# written. Tools/BlenderReference/compare_references.py <folder> then compares it with what is
# committed (how a new Blender is proven: Docs/Renderer-3D.md, "Reference harness").
#
# Blender: Tools/Scripts/blender.sh (Blender 5.2 only, headless; $STATVENTURE_BLENDER, the pinned 5.2.0 by default).
set -euo pipefail
source "$(dirname "$0")/env.sh"
TESTS="$STATVENTURE_SOURCE/Tests/Statventure.Tests"
OUT="$TESTS"
PARTS_BUILT=""
if [ "${1:-}" = "--parts" ]; then
  [ -d "${2:-}" ] || { echo "--parts needs the folder make-parts.sh glb built into" >&2; exit 2; }
  PARTS_BUILT="$(cd "$2" && pwd)"
  shift 2
fi
if [ "${1:-}" = "--out" ]; then
  [ -n "${2:-}" ] || { echo "--out needs a folder" >&2; exit 2; }
  mkdir -p "$2"
  OUT="$(cd "$2" && pwd)"
  shift 2
  mkdir -p "$OUT/Reference" "$OUT/Data/Models/humanoid" "$OUT/Data/Terrain" "$OUT/Golden"
  for scenes in r3d-scenes anim-scenes node-scenes stage-scenes curve-scenes figure-scenes humanoid-scenes assembly-looks emblem-scenes live-view-looks live-emblem-scenes item-picture-scenes normal-scenes part-scenes forged-looks garment-scenes; do
    [ -f "$TESTS/Reference/$scenes.json" ] && cp "$TESTS/Reference/$scenes.json" "$OUT/Reference/"
  done
  # The figure scenes' model is the humanoid frame's sample (Tools/Models/humanoid, make-humanoid.sh), not made here.
  cp "$TESTS/Data/Models/humanoid/"*.glb "$OUT/Data/Models/humanoid/" 2>/dev/null || true
  # The humanoid scenes' and the emblems' models are the committed ones (made by make-humanoid.sh, not here): the copied
  # files name them by their folder, engine/Assets/Models.
  for scenes in humanoid-scenes emblem-scenes; do
    [ -f "$OUT/Reference/$scenes.json" ] || continue
    python3 - "$OUT/Reference/$scenes.json" "$STATVENTURE_SOURCE/Assets/Models" <<'PY'
import json, sys
path, models = sys.argv[1], sys.argv[2]
data = json.load(open(path))
data["modelFolder"] = models
json.dump(data, open(path, "w"), indent=2)
PY
  done
  # The assembly lists' data and models are the committed ones (and the tests' own data beside the lists): by their folders.
  for list in assembly-looks live-view-looks; do
    [ -f "$OUT/Reference/$list.json" ] || continue
    python3 - "$OUT/Reference/$list.json" "$TESTS/Reference" <<'PY'
import json, os, sys
path, reference = sys.argv[1], sys.argv[2]
data = json.load(open(path))
data["data"] = [os.path.normpath(os.path.join(reference, folder)) for folder in data["data"]]
data["models"] = os.path.normpath(os.path.join(reference, data["models"]))
for scene in data["scenes"]:
    if scene.get("clips"):
        scene["clips"] = os.path.normpath(os.path.join(reference, scene["clips"]))
    if scene.get("data"):
        scene["data"] = [os.path.normpath(os.path.join(reference, folder)) for folder in scene["data"]]
json.dump(data, open(path, "w"), indent=2)
PY
  done
  # The live emblem's and the item pictures' scenes name their models from the engine's folder (the tests' stand-ins, the
  # emblems' and the fit bodies' own).
  for scenes in live-emblem-scenes item-picture-scenes; do
    [ -f "$OUT/Reference/$scenes.json" ] || continue
    python3 - "$OUT/Reference/$scenes.json" "$TESTS/Reference" <<'PY'
import json, os, sys
path, reference = sys.argv[1], sys.argv[2]
data = json.load(open(path))
data["modelFolder"] = os.path.normpath(os.path.join(reference, data["modelFolder"]))
json.dump(data, open(path, "w"), indent=2)
PY
  done
fi
source "$STATVENTURE_SCRIPTS/blender.sh"
python3 "$STATVENTURE_SOURCE/Tools/BlenderReference/make_terrain.py" "$OUT/Data/Terrain" >/dev/null
blender_run "$STATVENTURE_SOURCE/Tools/BlenderReference/make_models.py" -- "$OUT/Data/Models"
blender_run "$STATVENTURE_SOURCE/Tools/BlenderReference/render_scenes.py" -- "$OUT/Reference/r3d-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow" "$@"
python3 "$STATVENTURE_SOURCE/Tools/BlenderReference/compose_glow.py" "$OUT/Reference/r3d-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow"
if [ -f "$OUT/Reference/figure-scenes.json" ]; then
  blender_run "$STATVENTURE_SOURCE/Tools/BlenderReference/render_scenes.py" -- "$OUT/Reference/figure-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow" "$@"
  python3 "$STATVENTURE_SOURCE/Tools/BlenderReference/compose_glow.py" "$OUT/Reference/figure-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow"
fi
if [ -f "$OUT/Reference/humanoid-scenes.json" ]; then
  blender_run "$STATVENTURE_SOURCE/Tools/BlenderReference/render_scenes.py" -- "$OUT/Reference/humanoid-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow" "$@"
  python3 "$STATVENTURE_SOURCE/Tools/BlenderReference/compose_glow.py" "$OUT/Reference/humanoid-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow"
fi
if [ -f "$OUT/Reference/emblem-scenes.json" ]; then
  blender_run "$STATVENTURE_SOURCE/Tools/BlenderReference/render_scenes.py" -- "$OUT/Reference/emblem-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow" "$@"
  python3 "$STATVENTURE_SOURCE/Tools/BlenderReference/compose_glow.py" "$OUT/Reference/emblem-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow"
fi
if [ -f "$OUT/Reference/assembly-looks.json" ]; then
  blender_run "$STATVENTURE_SOURCE/Tools/Models/humanoid/assemble.py" -- --list "$OUT/Reference/assembly-looks.json" --scenes "$OUT/Reference/assembly-scenes.json"
  blender_run "$STATVENTURE_SOURCE/Tools/BlenderReference/render_scenes.py" -- "$OUT/Reference/assembly-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow" "$@"
  python3 "$STATVENTURE_SOURCE/Tools/BlenderReference/compose_glow.py" "$OUT/Reference/assembly-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow"
fi
if [ -f "$OUT/Reference/live-view-looks.json" ]; then
  blender_run "$STATVENTURE_SOURCE/Tools/Models/humanoid/assemble.py" -- --list "$OUT/Reference/live-view-looks.json" --scenes "$OUT/Reference/live-view-scenes.json"
  blender_run "$STATVENTURE_SOURCE/Tools/BlenderReference/render_scenes.py" -- "$OUT/Reference/live-view-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow" "$@"
  python3 "$STATVENTURE_SOURCE/Tools/BlenderReference/compose_glow.py" "$OUT/Reference/live-view-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow"
fi
if [ -f "$OUT/Reference/live-emblem-scenes.json" ]; then
  blender_run "$STATVENTURE_SOURCE/Tools/BlenderReference/render_scenes.py" -- "$OUT/Reference/live-emblem-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow" "$@"
  python3 "$STATVENTURE_SOURCE/Tools/BlenderReference/compose_glow.py" "$OUT/Reference/live-emblem-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow"
fi
if [ -f "$OUT/Reference/item-picture-scenes.json" ]; then
  blender_run "$STATVENTURE_SOURCE/Tools/BlenderReference/render_scenes.py" -- "$OUT/Reference/item-picture-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow" "$@"
  python3 "$STATVENTURE_SOURCE/Tools/BlenderReference/compose_glow.py" "$OUT/Reference/item-picture-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow"
fi
# The part scenes and the forged looks (10) when no names are given or one names one of them.
wants_parts=$([ $# -eq 0 ] && echo yes || { for name in "$@"; do case "$name" in part-*|forged-*) echo yes; break;; esac; done; })
if { [ -f "$OUT/Reference/part-scenes.json" ] || [ -f "$OUT/Reference/forged-looks.json" ]; } && [ -n "$wants_parts" ]; then
  PARTS="$(mktemp -d "${TMPDIR:-/tmp}/part-models.XXXXXX")"
  trap 'rm -rf "$PARTS"' EXIT
  mkdir -p "$PARTS/models"
  # The weapons', the casters' and the shields' (the forged looks hold shields too, since batch 2a).
  for family in weapon-parts caster-parts shields; do
    if [ -n "$PARTS_BUILT" ]; then
      ln -s "$PARTS_BUILT/$family" "$PARTS/models/$family"
    else
      "$STATVENTURE_SCRIPTS/make-parts.sh" glb "$PARTS/models" "$family" >/dev/null
    fi
  done
  if [ -f "$OUT/Reference/part-scenes.json" ]; then
    python3 - "$OUT/Reference/part-scenes.json" "$PARTS/models" "$PARTS/part-scenes.json" <<'PY'
import json, sys
source, models, copy = sys.argv[1:4]
data = json.load(open(source))
data["modelFolder"] = models
json.dump(data, open(copy, "w"))
PY
    blender_run "$STATVENTURE_SOURCE/Tools/BlenderReference/render_scenes.py" -- "$PARTS/part-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow" "$@"
    python3 "$STATVENTURE_SOURCE/Tools/BlenderReference/compose_glow.py" "$PARTS/part-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow"
  fi
  if [ -f "$OUT/Reference/forged-looks.json" ]; then
    # The humanoid models beside the families' build: one models folder, each model by its path as the game names it.
    ln -s "$STATVENTURE_SOURCE/Assets/Models/humanoid" "$PARTS/models/humanoid"
    python3 - "$OUT/Reference/forged-looks.json" "$TESTS/Reference" "$PARTS/models" "$PARTS/forged-looks.json" <<'PY'
import json, os, sys
path, reference, models, copy = sys.argv[1:5]
data = json.load(open(path))
data["data"] = [os.path.normpath(os.path.join(reference, folder)) for folder in data["data"]]
data["models"] = models
for scene in data["scenes"]:
    if scene.get("clips"):
        scene["clips"] = os.path.normpath(os.path.join(reference, scene["clips"]))
json.dump(data, open(copy, "w"), indent=2)
PY
    blender_run "$STATVENTURE_SOURCE/Tools/Models/humanoid/assemble.py" -- --list "$PARTS/forged-looks.json" --scenes "$PARTS/forged-scenes.json"
    # The scenes as committed name their model folder "parts" (the build is a run's own); they are rendered from the build.
    python3 - "$PARTS/forged-scenes.json" "$OUT/Reference/forged-scenes.json" <<'PY'
import json, sys
source, committed = sys.argv[1:3]
data = json.load(open(source))
data["modelFolder"] = "parts"
with open(committed, "w") as f:
    json.dump(data, f, indent=2)
    f.write("\n")
PY
    blender_run "$STATVENTURE_SOURCE/Tools/BlenderReference/render_scenes.py" -- "$PARTS/forged-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow" "$@"
    python3 "$STATVENTURE_SOURCE/Tools/BlenderReference/compose_glow.py" "$PARTS/forged-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow"
  fi
fi
# The armour and the shields (10b) when no names are given or one names one of their sheets.
wants_garments=$([ $# -eq 0 ] && echo yes || { for name in "$@"; do case "$name" in garment-*|shield-*) echo yes; break;; esac; done; })
if [ -f "$OUT/Reference/garment-scenes.json" ] && [ -n "$wants_garments" ]; then
  GARMENTS="$(mktemp -d "${TMPDIR:-/tmp}/garment-models.XXXXXX")"
  trap 'rm -rf "${PARTS:-}" "$GARMENTS"' EXIT
  mkdir -p "$GARMENTS/models/anime"
  for family in garments shields; do
    if [ -n "$PARTS_BUILT" ]; then
      ln -s "$PARTS_BUILT/$family" "$GARMENTS/models/$family"
    else
      "$STATVENTURE_SCRIPTS/make-parts.sh" glb "$GARMENTS/models" "$family" >/dev/null
    fi
  done
  # The fit bodies the garments are worn by, as the game names them (models/anime/mannequins/…).
  ln -s "$STATVENTURE_SOURCE/Assets/Models/anime/mannequins" "$GARMENTS/models/anime/mannequins"
  # Blender is handed only the scenes asked for (the whole file is 175 MB of JSON, about 1.2 GB read), and draws each
  # sheet a figure at a time (render_scenes.py --by-group: a clothing sheet at once took up to 16 GB; the manager's
  # choice of 2026-12-19).
  python3 - "$OUT/Reference/garment-scenes.json" "$GARMENTS/models" "$GARMENTS/garment-scenes.json" "$@" <<'PY'
import json, sys
source, models, copy = sys.argv[1:4]
names = set(sys.argv[4:])
data = json.load(open(source))
data["modelFolder"] = models
if names:
    data["scenes"] = [scene for scene in data["scenes"] if scene["name"] in names]
json.dump(data, open(copy, "w"))
PY
  blender_run "$STATVENTURE_SOURCE/Tools/BlenderReference/render_scenes.py" -- "$GARMENTS/garment-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow" --by-group "$@"
  python3 "$STATVENTURE_SOURCE/Tools/BlenderReference/compose_glow.py" "$GARMENTS/garment-scenes.json" "$OUT/Golden" "$OUT/Actual/blender-glow"
fi
blender_run "$STATVENTURE_SOURCE/Tools/BlenderReference/evaluate_animations.py" -- "$OUT/Reference/anim-scenes.json" "$OUT/Golden" "$@"
if [ -f "$OUT/Reference/normal-scenes.json" ]; then
  blender_run "$STATVENTURE_SOURCE/Tools/BlenderReference/evaluate_normals.py" -- "$OUT/Reference/normal-scenes.json" "$OUT/Golden" "$@"
fi
blender_run "$STATVENTURE_SOURCE/Tools/BlenderReference/evaluate_curves.py" -- "$OUT/Reference/curve-scenes.json" "$OUT/Golden" "$@"
