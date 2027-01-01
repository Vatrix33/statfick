#!/usr/bin/env bash
# the broken rules: built into the tree, driven, and taken out again
S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm6-save
python3 $W/mut2.py write $ONLY && bash $W/bt-in.sh r8 "FullyQualifiedName~.MutDriver"
echo R8ENDED
