#!/usr/bin/env bash
# A shop's room as finished pictures (GM6 steps C1 and C2; Tools/Models/rooms/, its README): Blender (Tools/Scripts/blender.sh, 5.2) builds the
# room and measures its light once, then the system's Python (numpy, scipy, Pillow) paints every hour from that.
#   make-room.sh <room> --out <folder> [--region oak|sandstone|granite] [--hours day,dusk,night] [--size 2] [--samples 64] [--paint-only]
# <room>: smithy, store, apothecary (the town's), armshall, emporium, laboratory (the castle city's Blacksmith, General Store and Apothecary) or
# tailor (scripts of Tools/Models/rooms). All but smithy and armshall need the things family, Tools/Models/things/ or ROOM_THINGS.
# The pictures: <folder>/<room>[-<region>]-<hour>.png, 1280 x 900 times --size; what Blender measured stays in <folder>/passes-<room>-<region>/
# (some 700 MB at size 2; --paint-only paints it again without Blender).
# A sample until the user has chosen: nothing here goes into Assets/ or the packs.
set -euo pipefail
source "$(dirname "$0")/env.sh"
ROOMS="$STATVENTURE_SOURCE/Tools/Models/rooms"
usage() { sed -n 's/^#   //p' "$0" >&2; exit 2; }
[ $# -gt 0 ] || usage
room="$1" out="" region=oak hours=day,dusk,night size=2 samples=64 paint_only=""
shift
while [ $# -gt 0 ]; do
  case "$1" in
    --out) out="$2"; shift 2 ;;
    --region) region="$2"; shift 2 ;;
    --hours) hours="$2"; shift 2 ;;
    --size) size="$2"; shift 2 ;;
    --samples) samples="$2"; shift 2 ;;
    --paint-only) paint_only=1; shift ;;
    *) usage ;;
  esac
done
[ -n "$out" ] && [ -f "$ROOMS/$room.py" ] || usage
passes="$out/passes-$room-$region"
mkdir -p "$passes"
passes="$(cd "$passes" && pwd)"
export PYTHONDONTWRITEBYTECODE=1
if [ -z "$paint_only" ]; then
  source "$STATVENTURE_SCRIPTS/blender.sh"
  python3 "$ROOMS/faces.py" "$passes"
  # Another region after the oak one at the same size: only its tones are rendered, in a fifth of the time.
  after=() oak="$out/passes-$room-oak"
  if [ "$region" != oak ] && grep -q "\"size\": $size\b" "$oak/facts.json" 2>/dev/null; then after=(--after "$oak"); fi
  find "$passes" -name '*.npy' -delete
  blender_run "$ROOMS/make.py" -- "$room" "$passes" --region "$region" --size "$size" --samples "$samples" "${after[@]}"
fi
name="$room"
[ "$region" = oak ] || name="$room-$region"
python3 "$ROOMS/paint.py" "$passes" "$out" --hours "$hours" --name "$name"
