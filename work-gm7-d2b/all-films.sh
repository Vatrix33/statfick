#!/bin/bash
# all-films.sh: builds, runs the sample records' own tests, then films everything of Earth and Wind in small batches; raw frames go as soon as a film is made
S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm7-d2b; cd $S/wt/town/engine; source Tools/Scripts/env.sh >/dev/null 2>&1
export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
$S/heavy.sh dotnet build Tests/Statventure.Game.Tests -v quiet -nologo > $W/tmp/build.log 2>&1 || { echo BUILDFAILED; exit 1; }
echo "$(date +%H:%M) built"
$S/heavy.sh bash $S/run1.sh $S/wt/town Statventure.Game.Tests $W/tmp/records.log "FullyQualifiedName~SpellSampleRecordTests"; grep -E "^  Failed|^Passed!|^Failed!|Total tests|Passed:|Failed:" $W/tmp/records.log
cd $W
batch() { LOG=$W/tmp/fq-all.log bash films-queue.sh 2 "^($(echo "$*" | tr ' ' '|'))$"; bash after-w.sh "$@"; df -h /tmp | tail -1 | awk '{print $4" free"}'; }
apart() { LOG=$W/tmp/fq-all.log bash films-queue.sh 2 "^(earth|wind)-apart$"; }
rm -rf raw/earth-apart raw/wind-apart; apart
for e in wind earth; do
batch $e-strong-one $e-weak-one $e-strong-misses $e-weak-misses
batch $e-strong-all $e-weak-all $e-strong-all-misses $e-weak-all-misses
batch $e-help-strong $e-help-weak $e-help-strong-all $e-call-strong $e-call-weak
batch $e-strong-night $e-strong-twice $e-strong-sixteen $e-weak-sixteen
done
echo ALLDONE
