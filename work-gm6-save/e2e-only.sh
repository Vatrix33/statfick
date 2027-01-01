#!/usr/bin/env bash
# e2e-only.sh <part ...>: as e2e-in.sh, on the game laid out already
S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm6-save; cd $S/wt/c1/engine
source Tools/Scripts/env.sh >/dev/null 2>&1
export VK_DRIVER_FILES=/usr/share/vulkan/icd.d/lvp_icd.json VK_ICD_FILENAMES=/usr/share/vulkan/icd.d/lvp_icd.json
cd $W/e2e
for p in "$@"; do echo "== $p $(date -u +%T)"; python3 -B $W/try.py $p 2>&1 | tail -400; done; echo E2EENDED
