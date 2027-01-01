#!/usr/bin/env bash
# e2e-in.sh <part ...>: inside one slot: the game laid out in a folder of this work's own, then end_to_end.py's parts on it
S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm6-save; cd $S/wt/c1/engine
export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
source Tools/Scripts/env.sh >/dev/null 2>&1
dotnet publish Game/Statventure.Game -c Debug -o $W/game -v quiet -nologo > $W/publish.log 2>&1 || { tail -5 $W/publish.log; echo E2EENDED; exit 1; }
mkdir -p $W/game/packs; for p in Assets/Packs/*.pak; do ln -f $p $W/game/packs/; done
export VK_DRIVER_FILES=/usr/share/vulkan/icd.d/lvp_icd.json VK_ICD_FILENAMES=/usr/share/vulkan/icd.d/lvp_icd.json
mkdir -p $W/e2e; cd $W/e2e
for p in "$@"; do echo "== $p $(date -u +%T)"; python3 -B $W/try.py $p 2>&1 | tail -400; done; echo E2EENDED
