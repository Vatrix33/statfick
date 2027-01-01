#!/usr/bin/env bash
# t.sh <log name> <filter> [record]: runs the built game tests in the background's place; prints the failures shortly
S=/tmp/claude-0/s/554588943032/scratchpad; L=$S/work-gm6-save/$1.log
[ -n "$3" ] && export STATVENTURE_RECORD_FIXTURES=1
$S/heavy.sh bash $S/run1.sh $S/wt/c1 Statventure.Game.Tests $L "$2"
grep -E "^\s+Failed |Total tests|^\s+Passed:|^\s+Failed:|^\s+Skipped:|RUNENDED" $L | cut -c1-220
