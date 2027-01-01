#!/usr/bin/env bash
# bt-in.sh <log name> <filter>: inside one heavy.sh slot: builds the game's tests, then runs them
S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm6-save; cd $S/wt/c1/engine
export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
timeout 1500 dotnet build Tests/Statventure.Game.Tests -v q --nologo > $W/build.log 2>&1; R=$?
grep -E "error|Elapsed" $W/build.log | sed -E 's#/tmp/claude-0/s/[0-9]+/scratchpad/wt/c1/engine/##g; s# \[.*csproj\]##' | sort -u | cut -c1-260
[ $R = 0 ] && [ -n "$RECORD" ] && { STATVENTURE_RECORD_FIXTURES=1 bash $S/run1.sh $S/wt/c1 Statventure.Game.Tests $W/record.log "FullyQualifiedName~.LibraryRecordLayoutTests"; grep -E "^\s+Failed |Total tests|^\s+Passed:|^\s+Failed:" $W/record.log | cut -c1-220; }
[ $R = 0 ] && [ -n "$2" ] && { bash $S/run1.sh $S/wt/c1 Statventure.Game.Tests $W/$1.log "$2"; grep -E "^\s+Failed |Total tests|^\s+Passed:|^\s+Failed:|^\s+Skipped:|RUNENDED" $W/$1.log | cut -c1-220; }
echo BTENDED
