#!/usr/bin/env bash
# build.sh [project]: builds the game's tests (or Statventure.Tests) in my tree; errors and the end in build.log
S=/tmp/claude-0/s/554588943032/scratchpad; P=${1:-Statventure.Game.Tests}; cd $S/wt/magic/engine
export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
source Tools/Scripts/env.sh >/dev/null 2>&1
rm -f $S/work-gm7-join/build.log
bash $S/heavy.sh dotnet build Tests/$P/$P.csproj -c Debug -v q -nologo -clp:NoSummary 2>&1 | grep -E "error|Elapsed" | grep -v "warning " | sort -u > $S/work-gm7-join/build.tmp; echo BUILT >> $S/work-gm7-join/build.tmp; mv $S/work-gm7-join/build.tmp $S/work-gm7-join/build.log
