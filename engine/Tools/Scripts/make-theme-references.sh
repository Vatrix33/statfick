#!/usr/bin/env bash
# The full themes' references (Docs/Audio.md, step 6), too big for the repo: every theme, the old game's
# and the game's own (Assets/Audio/themes), rendered 4 times by the old game's music.js renderOffline in
# Chromium 152 (Tools/AudioReference/themes.cjs), kept as per-sample min/max in the build cache
# ($STATVENTURE_CACHE/audio-themes, about 3 GB; one to two minutes a theme, so an hour or two for all).
# combat@verdant-reach needs 28 renders, not 4 (GM4-98): made after this by the command in Docs/Audio.md, "The old
# themes' chords".
# STATVENTURE_THEMES=1 Tools/Scripts/test.sh --filter ThemeRenderTests compares the engine.
# Extra arguments name the themes to render (all by default).
set -euo pipefail
source "$(dirname "$0")/env.sh"
ONLY=()
if [ $# -gt 0 ]; then ONLY=("--only=$(IFS=,; echo "$*")"); fi
timeout 14400 "$STATVENTURE_SCRIPTS/chromium.sh" "$STATVENTURE_SOURCE/Tools/AudioReference" \
  --old-game="$STATVENTURE_SOURCE/../old-game/scripts" --themes-out="$STATVENTURE_CACHE/audio-themes" --new-themes="$STATVENTURE_SOURCE/Assets/Audio/themes" --runs=4 "${ONLY[@]}" \
  2> >(grep -v "radv is not a conformant\|dbus\|Fontconfig" >&2)
