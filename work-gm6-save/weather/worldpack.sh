#!/usr/bin/env bash
# the world's pack (and data.pak after it), one pack-maker at a time on this machine
S=/tmp/claude-0/s/554588943032/scratchpad; cd $S/wt/c1/engine; export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
flock -o $S/locks/pack Tools/Scripts/make-world-pack.sh 2>&1 | grep -v agent-proxy | tail -30
echo PACKSENDED
