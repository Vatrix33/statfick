#!/usr/bin/env bash
# build.sh <log> [filter]: builds the game's tests (Debug) and runs those of the filter.
S=/tmp/claude-0/s/554588943032/scratchpad; cd $S/wt/gm7b/engine; source Tools/Scripts/env.sh >/dev/null 2>&1
export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
L=$S/work-gm7-a6/holy/$1
$S/heavy.sh dotnet build Tests/Statventure.Game.Tests -v q --nologo > $L.build 2>&1
{ grep -E "error|Warn|Error" $L.build | sort -u | head -20; echo BUILDENDED; } > $L.out
if [ "$2" ] && ! grep -q "error" $L.out; then $S/heavy.sh bash $S/run1.sh $S/wt/gm7b Statventure.Game.Tests $L.log "$2"; fi
echo ALLENDED >> $L.out
