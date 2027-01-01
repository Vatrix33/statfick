#!/usr/bin/env bash
# the affected tests of the game; the random player for ten minutes; the editor's tests of the game's library
S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm6-save
bash $W/bt-in.sh r13 "$(cat $W/f13.txt)"
rm -f $W/play.txt
STATVENTURE_RANDOM_PLAY="910000,2000,60,10,battle" STATVENTURE_RANDOM_PLAY_OUT=$W/play.txt bash $S/run1.sh $S/wt/c1 Statventure.Game.Tests $W/r13p.log "FullyQualifiedName~.RandomPlayTests.PlaysForLong"
tail -5 $W/play.txt
cd $S/wt/c1/engine; export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
timeout 2400 dotnet build Tests/Statventure.Tests -v q --nologo > $W/build-e.log 2>&1; R=$?
grep -E "error|Elapsed" $W/build-e.log | sort -u | cut -c1-260
[ $R = 0 ] && { bash $S/run1.sh $S/wt/c1 Statventure.Tests $W/r13e.log "FullyQualifiedName~.Editor.Game."; grep -a -E "^\s+Failed |Total tests|^\s+Passed:|^\s+Failed:|RUNENDED" $W/r13e.log | cut -c1-220; }
echo R13ENDED
