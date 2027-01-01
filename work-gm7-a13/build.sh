#!/usr/bin/env bash
# builds the game's tests; the log says how it ended
S=/tmp/claude-0/s/554588943032/scratchpad
cd $S/wt/gm7a/engine; source Tools/Scripts/env.sh >/dev/null 2>&1
export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
dotnet build Tests/Statventure.Game.Tests -v q -nologo -clp:NoSummary > $S/work-gm7-a13/build.log 2>&1; echo "BUILDENDED $?" >> $S/work-gm7-a13/build.log
