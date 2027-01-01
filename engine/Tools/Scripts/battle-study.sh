#!/usr/bin/env bash
# What each weather, status and reaction is worth in a battle: plays the same even fights with it and without it by the game's
# rules, both sides led by the AI, and prints the tables (Release build; Docs/Game/Combat.md, "The balance study", says how to
# read them).
#   Tools/Scripts/battle-study.sh [weathers|statuses|reactions ...] [name ...] [--seeds N] [--threads N] [--with <folder>]
# With no table all three, 85,000 fights: half an hour on two threads (it takes all there are without --threads). --seeds is
# how often each fight is played, 10 by default: 3 for a first look, 40 halves the errors. Names are ids of the data (steam, shocked,
# torrential-rain): only their rows. --with lays a folder of changed entries over the game's, as a mod does
# (<folder>/data/battle/statuses/shocked.json, <folder>/world/weather/fog.json), and prints each row again with them: a
# proposal is tried by copying the entry there and changing it. The fights are made of the old game's encounters by
# Tools/BattleStudy/cases.cjs, into the cache.
set -euo pipefail
source "$(dirname "$0")/env.sh"
arguments=()
while [ $# -gt 0 ]; do
  if [ "$1" = --with ] && [ $# -ge 2 ]; then
    [ -d "$2" ] || { echo "--with takes a folder of changed entries: $2 isn't one" >&2; exit 1; }
    arguments+=(--with "$(realpath -- "$2")")
    shift 2
  else
    arguments+=("$1")
    shift
  fi
done
cd "$STATVENTURE_SOURCE"
cases="$STATVENTURE_CACHE/battle-study"
mkdir -p "$cases"
node Tools/BattleStudy/cases.cjs "$STATVENTURE_OLD_GAME" "$cases/cases.json"
# Only the tables go to the output.
dotnet build Tools/BattleStudy -c Release -v quiet -nologo -clp:ErrorsOnly >&2
dotnet Tools/BattleStudy/bin/Release/net10.0/BattleStudy.dll --assets Assets --cases "$cases/cases.json" "${arguments[@]}"
