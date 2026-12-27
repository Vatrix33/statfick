#!/usr/bin/env bash
# The ground of the old game's 17 regions (GM4 step B4; Docs/Assets.md, "The regions' ground"): exports each region's
# finished world (the old map's createWorld, run in Node) into engine/Assets/Ground/: heights, ground and own water as
# pictures and a description each. The old game is only read. The same old game gives the same files, byte for byte, with
# the same Node (its zlib packs the pictures; another one may pack the same cells otherwise, and --check says so).
#   Tools/Scripts/make-old-ground.sh [--check] [region ...]     (default: every region; about half a minute and 240 MB each)
# --check writes nothing: it makes the files again, compares every byte, and holds what they say against the old finished
# grids cell by cell (about a minute and 380 MB a region).
# The bake reads these sources (step B5); a region the old game never had brings files of the same form, made otherwise (C8).
set -euo pipefail
source "$(dirname "$0")/env.sh"
tools="$STATVENTURE_SOURCE/Tools/OldGround"
out="$STATVENTURE_SOURCE/Assets/Ground"
check=""
if [ "${1:-}" = "--check" ]; then check="--check"; shift; fi
command -v node >/dev/null || { echo "make-old-ground.sh: no node (the cache's node-v*-linux-x64, or the system's)" >&2; exit 1; }
known="$(node -e 'console.log(Object.keys(require(process.argv[1]).COVERS).join("\n"))' "$tools/covers.cjs")"
all=""
if [ $# -eq 0 ]; then all=1; set -- $known; fi
failed=0
for region in "$@"; do
  grep -qx -- "$region" <<< "$known" || { echo "make-old-ground.sh: the old game has no region $region" >&2; exit 2; }
  # A process of its own each: a region's grids are large, and the old module keeps them.
  node --max-old-space-size=250 "$tools/export.cjs" "$STATVENTURE_OLD_GAME" "$out" $check "$region" || failed=1
done
if [ -n "$all" ] && [ -n "$check" ]; then
  # Nothing may lie there that no script makes (step C8's regions will be named here).
  strays="$(cd "$out" && ls | sed 's/\..*//' | sort -u | grep -vxF -- "$known" || true)"
  [ -z "$strays" ] || { echo "make-old-ground.sh: Assets/Ground holds files of no old region: $strays" >&2; failed=1; }
fi
exit $failed
