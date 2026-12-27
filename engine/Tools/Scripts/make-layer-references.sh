#!/usr/bin/env bash
# Records how Chromium 152 composites the game's screens on a screen of a device scale (default 1.65):
# each screen's cc layers (name, compositing reasons, screen quad, opaque, why LCD text is disallowed)
# from cc's debug trace, into Tests/Statventure.Tests/Reference/scaled/game-layers@<scale>.json
# (Tools/GameReference --layers), driven by the committed capture script Reference/game-capture.js. On the PC run
# it inside a headless compositor with its own Xwayland (it needs X11).
#   make-layer-references.sh [scale] [ui|map] [--out <folder>]
# map: the old map window's states, as game-layers-map@<scale>.json (make-game-references.sh).
set -euo pipefail
source "$(dirname "$0")/env.sh"
TESTS="$STATVENTURE_SOURCE/Tests/Statventure.Tests"
GAME="$STATVENTURE_OLD_GAME"
SCALE=1.65 SET=ui OUT="$TESTS/Reference/scaled"
while [ $# -gt 0 ]; do
  case "$1" in
    ui | map) SET="$1"; shift ;;
    --out) OUT="$2"; shift 2 ;;
    [0-9]*) SCALE="$1"; shift ;;
    *) echo "usage: make-layer-references.sh [scale] [ui|map] [--out <folder>]" >&2; exit 2 ;;
  esac
done
STEM=game-layers; [ "$SET" = ui ] || STEM="game-layers-$SET"
REPORT="$(mktemp -d)/report.json"
timeout 900 "$STATVENTURE_SCRIPTS/chromium.sh" "$STATVENTURE_SOURCE/Tools/GameReference" --ozone-platform=x11 --scale="$SCALE" --game-folder="$GAME" \
  --script="$TESTS/Reference/game-capture.js" --call="${SET}Capture" --report="$REPORT" --timeout=850 --layers 2>&1 | grep -v "radv is not a conformant" || true
mkdir -p "$OUT"
python3 - "$REPORT" "$OUT/$STEM@$SCALE.json" <<'PY'
import json, os, sys, glob
report = json.load(open(sys.argv[1]))
profile = report.get("profile", "")
screens = {}
for path in sorted(glob.glob(os.path.join(profile, "layers-ui-*.json"))):
    screens[os.path.basename(path)[len("layers-ui-"):-len(".json")]] = json.load(open(path))
if not screens:
    sys.exit("no layers recorded: " + (report.get("error") or "")[:2000])
json.dump(screens, open(sys.argv[2], "w"), indent=1)
print("layers of", list(screens), "->", sys.argv[2])
PY
