#!/usr/bin/env bash
# Captures windows of the old game in Chromium 152 in the states a script brings about, at a device scale of 1 and of 1.65:
# Tools/GameReference (a real X11 window with a forced device scale) driven by Reference/window-capture.js and
# Reference/<name>-capture.js. Called by make-town-references.sh and make-magic-references.sh, which say what comes out.
#   capture-windows.sh <name> <sources> <large> [<folder> [<state> ...]]
#     <sources>  the old game's files that make the windows, apart by spaces: their hashes go into the archive
#     <large>    the states whose picture is kept at 1.65 as well
# CAPTURE_SCALES names the scales wanted ("1", "1.65"), both if it isn't there.
set -euo pipefail
source "$(dirname "$0")/env.sh"
TESTS="$STATVENTURE_SOURCE/Tests/Statventure.Tests"
NAME="$1" SOURCES="$2" LARGE="$3"
shift 3
FOLDER="${1:-}"
[ $# -gt 0 ] && shift
[ -z "$FOLDER" ] || mkdir -p "$FOLDER"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT
{ python3 -c 'import json, sys; print("window.CAPTURE = " + json.dumps({"name": sys.argv[1], "whole": sys.argv[2] != "", "states": sys.argv[3:]}) + ";")' "$NAME" "$FOLDER" "$@"
  cat "$TESTS/Reference/window-capture.js" "$TESTS/Reference/$NAME-capture.js"; } > "$WORK/capture.js"
# The reference PC's fonts and font settings, the ones the tests act with (SystemFonts.cs, ReferencePlatform.cs), so that every
# machine captures the same: its answers to the generic names, its order for symbols the game's fonts lack, subpixel
# antialiasing and slight hinting.
cat > "$WORK/fonts.conf" <<XML
<?xml version="1.0"?>
<!DOCTYPE fontconfig SYSTEM "urn:fontconfig:fonts.dtd">
<fontconfig>
  <dir>$TESTS/Data/SystemFonts</dir>
  <cachedir>$WORK/fonts</cachedir>
  <match target="pattern"><test name="family"><string>Arial</string></test><edit name="family" mode="assign" binding="same"><string>Liberation Sans</string></edit></match>
  <match target="pattern"><test name="family"><string>Helvetica</string></test><edit name="family" mode="assign" binding="same"><string>Liberation Sans</string></edit></match>
  <match target="pattern"><test name="family"><string>Times New Roman</string></test><edit name="family" mode="assign" binding="same"><string>Liberation Serif</string></edit></match>
  <match target="pattern"><test name="family"><string>serif</string></test><edit name="family" mode="assign" binding="same"><string>Liberation Serif</string></edit></match>
  <match target="pattern"><test name="family"><string>monospace</string></test><edit name="family" mode="assign" binding="same"><string>Noto Sans Mono</string></edit></match>
  <match target="pattern">
    <edit name="family" mode="append_last" binding="strong">
      <string>Adwaita Sans</string>
      <string>Noto Sans Math</string>
      <string>Adwaita Mono</string>
      <string>Noto Emoji</string>
      <string>Noto Sans Symbols 2</string>
      <string>Noto Sans CJK JP</string>
    </edit>
    <edit name="antialias"><bool>true</bool></edit>
    <edit name="hinting"><bool>true</bool></edit>
    <edit name="hintstyle"><const>hintslight</const></edit>
    <edit name="rgba"><const>rgb</const></edit>
    <edit name="lcdfilter"><const>lcddefault</const></edit>
  </match>
</fontconfig>
XML
export FONTCONFIG_FILE="$WORK/fonts.conf"
BAD=0
for SCALE in ${CAPTURE_SCALES:-1 1.65}; do
  rm -f "$WORK/report.json"
  timeout 3600 "$STATVENTURE_SCRIPTS/chromium.sh" "$STATVENTURE_SOURCE/Tools/GameReference" --ozone-platform=x11 --disable-backgrounding-occluded-windows --focused --scale="$SCALE" --game-folder="$STATVENTURE_OLD_GAME" \
    --script="$WORK/capture.js" --call="${NAME}Capture" --report="$WORK/report.json" --timeout=3500 >/dev/null 2>&1 || true
  python3 - "$WORK/report.json" "$SCALE" "${FOLDER:-$TESTS/Golden}" "${FOLDER:+whole}" "$STATVENTURE_OLD_GAME" "$NAME" "$SOURCES" "$LARGE" <<'PY' || BAD=1
import gzip, hashlib, json, os, shutil, struct, sys, zlib
from PIL import Image, ImageChops
report_file, scale, folder, whole, old_game, name, sources, large = sys.argv[1:]
if not os.path.exists(report_file):
    sys.exit(f"Chromium ended without a report at {scale} (killed for want of memory?)")
report = json.load(open(report_file))
error = report.get("error") or ""
start = error.find("OUT{")
if start < 0:
    sys.exit("the capture failed: " + error[:2000])
data, _ = json.JSONDecoder().raw_decode(error[start + 3:])
failed = data.pop("failed")
# The old game's files that make the windows, as they were (the tests hold them to today's).
data["sources"] = {source: hashlib.sha256(open(os.path.join(old_game, source), "rb").read()).hexdigest() for source in sources.split()}
at = "" if scale == "1" else "@" + scale
data["pictures"] = [state["name"] for state in data["states"] if whole or scale == "1" or state["name"] in large.split()]
# (No time in the archive: the same capture is the same file.)
with open(os.path.join(folder, f"{name}-ui{at}.json.gz"), "wb") as out, gzip.GzipFile(filename="", fileobj=out, mode="wb", mtime=0) as packed:
    packed.write(json.dumps(data, separators=(",", ":"), ensure_ascii=False).encode())
# A PNG with one filter for all its rows, none or the difference to the pixel on the left, whichever is smaller: a fifth
# less for these flat pictures than what Pillow makes of them.
def save(picture, file):
    width, height = picture.size
    beside = Image.new("RGB", picture.size)
    beside.paste(picture, (1, 0))
    def packed(number, pixels):
        return zlib.compress(b"".join(bytes([number]) + pixels[y * width * 3:(y + 1) * width * 3] for y in range(height)), 9)
    rows = min(packed(0, picture.tobytes()), packed(1, ImageChops.subtract_modulo(picture, beside).tobytes()), key=len)
    chunks = [(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0)), (b"IDAT", rows), (b"IEND", b"")]
    with open(file, "wb") as out:
        out.write(b"\x89PNG\r\n\x1a\n" + b"".join(struct.pack(">I", len(body)) + kind + body + struct.pack(">I", zlib.crc32(kind + body)) for kind, body in chunks))
for state in data["states"]:
    if state["name"] not in data["pictures"]:
        continue
    size = (0, 0, round(state["width"] * float(scale)), round(state["height"] * float(scale)))
    for taken, kept in [("-flat", ""), ("", "-whole")] if whole else [("-flat", "")]:
        picture = Image.open(os.path.join(report["profile"], f"{name}-{state['name']}{taken}.png")).convert("RGB")
        save(picture.crop(size), os.path.join(folder, f"{name}-{state['name']}{kept}{at}.png"))
shutil.rmtree(report["profile"], ignore_errors=True)
print(f"captured {len(data['states'])} states at {scale} with {data['userAgent']}")
if failed:
    sys.exit("FAILED: " + "\n".join(failed))
PY
done
exit $BAD
