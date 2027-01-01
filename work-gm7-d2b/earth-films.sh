#!/bin/bash
# earth-films.sh: Earth's films beside Wind's, in small batches
S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm7-d2b; cd $W
batch() { LOG=$W/tmp/fq-earth.log bash films-queue.sh 2 "^($(echo "$*" | tr ' ' '|'))$"; bash after-w.sh "$@"; }
e=earth
batch $e-strong-one $e-weak-one $e-strong-misses
batch $e-strong-all $e-weak-all $e-weak-misses
batch $e-call-strong $e-call-weak $e-help-strong
batch $e-strong-all-misses $e-weak-all-misses $e-strong-night
batch $e-strong-twice $e-strong-sixteen $e-weak-sixteen $e-help-strong-all
echo EARTHDONE
