#!/usr/bin/env bash
S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm6-save
bash $W/bt-in.sh r4 "$1"
cd $S/wt/c1/engine; export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
timeout 2400 dotnet build Tests/Statventure.Tests -v q --nologo > $W/build-e.log 2>&1; R=$?
grep -E "error|Elapsed" $W/build-e.log | sort -u | cut -c1-260
[ $R = 0 ] && { bash $S/run1.sh $S/wt/c1 Statventure.Tests $W/r4e.log "$2"; grep -a -E "^\s+Failed |Total tests|^\s+Passed:|^\s+Failed:|RUNENDED" $W/r4e.log | cut -c1-220; }
echo R4ENDED
