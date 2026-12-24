#!/usr/bin/env bash
# Puts the chosen sounds of GM5 step D5 into a checkout and does all that follows from it: the packs, the tests that count the sounds, the renders in
# Chromium, the editor's picture that lists them; then runs the tests concerned. Commits nothing. Read the test totals it prints: a failed test does not stop it.
#   choose.sh <checkout> 1a 2c 3a … 33a      (the page's answer as it is; "17 none" is silent; "all=a" for those not named)
set -euo pipefail
W=/tmp/claude-0/s/554588943032/scratchpad; S=$W/work-battle-sounds; T=$1; shift
E=$T/engine
export MSBUILDDISABLENODEREUSE=1 T
quiet() { grep -v "ERROR:\|agent-proxy\|ALSA\| INFO \| WARN \|redirector\|If a host\|Use the Read" || true; }
python3 "$S/choose.py" "$E" "$@"
read -ra chosen < "$S/chosen.txt"
$W/heavy.sh flock -o $W/locks/pack bash -c '"$T/engine/Tools/Scripts/make-music-data.sh" && "$T/engine/Tools/Scripts/make-data-pack.sh"' 2>&1 | quiet
echo "--- the fixture lists"
$W/heavy.sh "$S/ebw.sh" "$T" "FullyQualifiedName~AudioReferenceTests.TheFixtureFileIsUpToDate|FullyQualifiedName~EditorScreenTests.TheFixtureListIsUpToDate" 2>&1 | quiet
echo "--- Chromium"
$W/heavy.sh "$E/Tools/Scripts/make-audio-references.sh" "${chosen[@]}" 2>&1 | quiet
# The reference PC's font settings, as make-battle-references.sh writes them: without them letters lose their subpixel antialiasing.
F=$(mktemp -d); trap 'rm -rf "$F"' EXIT
( TESTS=$E/Tests/Statventure.Tests; WORK=$F; eval "$(sed -n '/^cat > "$WORK\/fonts.conf"/,/^XML$/p' "$E/Tools/Scripts/make-battle-references.sh")" )
FONTCONFIG_FILE=$F/fonts.conf $W/heavy.sh xvfb-run -a -s "-screen 0 2560x2400x24" "$E/Tools/Scripts/make-editor-references.sh" preview-effect 2>&1 | quiet
echo "--- the tests"
$W/heavy.sh "$S/ebw.sh" "$T" "FullyQualifiedName~AudioReferenceTests|FullyQualifiedName~Audio.GameSoundsTests|FullyQualifiedName~MusicLibraryTests|FullyQualifiedName~AudioMarksTests|DisplayName~preview-effect" 2>&1 | quiet
$W/heavy-rules.sh "$S/gbw.sh" "$T" "FullyQualifiedName~BattleSoundsTests|FullyQualifiedName~SoundNamesTests|FullyQualifiedName~GameSoundsTests|FullyQualifiedName~GameCheckResultsTests" 2>&1 | quiet
git -C "$T" status --short
