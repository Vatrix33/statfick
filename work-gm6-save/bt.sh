#!/usr/bin/env bash
# bt.sh <log name> <filter> [record]: starts bt-in.sh in the background; its output in <log name>.out
S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm6-save; rm -f $W/$1.out
[ -n "$3" ] && export RECORD=1
nohup $S/heavy.sh bash $W/bt-in.sh "$1" "$2" > $W/$1.out 2>&1 &
