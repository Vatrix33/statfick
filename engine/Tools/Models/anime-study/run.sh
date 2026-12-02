#!/usr/bin/env bash
# run.sh <out folder> <parts> <views> [scale] [save]   the anime elf woman (elf.py), headless, the pinned Blender 5.2
#   <out folder>  where the renders go (elf-<view>.png, and elf.blend with "save"); it must hold the face's picture
#                 face.png first (python3 -B face_tex.py <out folder>/face.png). A scratch folder, never the repo.
#   <parts>       all, or some of head,hair,body,outfit;  <views> elf.py's VIEWS, comma-separated;  [scale] 1 by default
# Blender through the repo's own way (Tools/Scripts/blender.sh: $STATVENTURE_BLENDER, 5.2 only, -b, no display), with
# 8 threads as the study was rendered. README.md beside this file.
set -euo pipefail
source "$(dirname "$0")/../../Scripts/env.sh"
source "$STATVENTURE_SCRIPTS/blender.sh"
HERE="$(cd "$(dirname "$0")" && pwd -P)"
[ $# -ge 3 ] || { echo "usage: run.sh <out folder> <parts> <views> [scale] [save]" >&2; exit 2; }
mkdir -p "$1"
OUT="$(cd "$1" && pwd -P)"
shift
[ -f "$OUT/face.png" ] || { echo "no $OUT/face.png: run python3 -B $HERE/face_tex.py $OUT/face.png first" >&2; exit 1; }
BLENDER_THREADS=8 blender_run "$HERE/elf.py" -- "$OUT" "$@"
