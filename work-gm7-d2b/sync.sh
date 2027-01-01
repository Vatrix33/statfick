#!/bin/bash
# sync.sh [lines]: a copy of the scripts beside the game's drawings, written and checked there, so that nothing in the tree changes while tests run
S=/tmp/claude-0/s/554588943032/scratchpad; M=$S/work-gm7-d2b; mkdir -p $M/eng/Tools/Models $M/eng/Assets/Data/data; ln -sfn $S/wt/town/engine/Assets/Data/data/battle $M/eng/Assets/Data/data/battle
rm -rf $M/eng/Tools/Models/stage-drawings; mkdir $M/eng/Tools/Models/stage-drawings; cp $S/wt/town/engine/Tools/Models/stage-drawings/*.py $M/eng/Tools/Models/stage-drawings/
cd $M/eng/Tools/Models/stage-drawings && python3 -B spells.py && python3 -B spells.py --check | head -${1:-20}
