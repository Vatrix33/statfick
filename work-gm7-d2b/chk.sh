#!/bin/bash
# chk.sh <folder of scripts> : writes and checks them on a copy
S=/tmp/claude-0/s/554588943032/scratchpad; M=$S/work-gm7-d2b; C=$(mktemp -d $M/tmp/chkXXXX); mkdir -p $C/Tools/Models/stage-drawings $C/Assets/Data/data; ln -s $S/wt/town/engine/Assets/Data/data/battle $C/Assets/Data/data/battle
cp $1/*.py $C/Tools/Models/stage-drawings/; cd $C/Tools/Models/stage-drawings; python3 -B spells.py && python3 -B spells.py --check; rm -rf $C
