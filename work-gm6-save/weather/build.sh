#!/usr/bin/env bash
# build.sh <project ...>: Debug builds of this tree
cd /tmp/claude-0/s/554588943032/scratchpad/wt/c1/engine; source Tools/Scripts/env.sh >/dev/null 2>&1
export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
for p in "$@"; do dotnet build "$p" -v quiet -nologo -clp:ErrorsOnly 2>&1 | sort -u | head -40; echo "built $p ${PIPESTATUS[0]}"; done; echo BUILDENDED
