#!/usr/bin/env bash
# gbw.sh <worktree> <filter>: builds the game's tests of a worktree and runs those of the filter.
cd "$1/engine"; source Tools/Scripts/env.sh >/dev/null 2>&1; export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
L=/tmp/claude-0/s/554588943032/scratchpad/work-battle-sounds/gbw.log
dotnet build Tests/Statventure.Game.Tests -v quiet -nologo 2>&1 | grep -E 'error|Elapsed' | sort -u | cut -c1-260 | tee $L
grep -q error $L && exit 1
export VK_DRIVER_FILES=/usr/share/vulkan/icd.d/lvp_icd.json VK_ICD_FILENAMES=/usr/share/vulkan/icd.d/lvp_icd.json ALSOFT_DRIVERS=null
dotnet test Tests/Statventure.Game.Tests --no-build --logger "console;verbosity=normal" --filter "$2" 2>&1 | grep -v 'xUnit.net 00:00:[0-9.]*\]\|VSTEST_ART\|VSTest version\|matched the spec\|Starting test exec\|  Passed \|^$' | cut -c1-${W:-700}
