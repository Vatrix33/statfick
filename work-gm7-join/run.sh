#!/usr/bin/env bash
# run.sh <log name> <class,class,...> [project]: tests already built, by class
S=/tmp/claude-0/s/554588943032/scratchpad; P=${3:-Statventure.Game.Tests}
F=$(echo "$2" | tr ',' '\n' | sed 's/^/FullyQualifiedName~./' | paste -sd'|')
rm -f $S/work-gm7-join/$1.log
bash $S/heavy.sh bash $S/run1.sh $S/wt/magic $P $S/work-gm7-join/$1.log "$F"
