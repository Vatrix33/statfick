#!/usr/bin/env bash
# go.sh <name> <classes> [fix]: in.sh in the background, when a slot is free
W=/tmp/claude-0/s/554588943032/scratchpad/work-gm7-join; rm -f $W/$1.end $W/$1.at $W/$1.log
( setsid bash $W/../heavy.sh bash $W/in.sh "$@" > /dev/null 2>&1 & )
