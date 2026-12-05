#!/usr/bin/env bash
# The springs' reference (GM3-P2, GM3-P39; Docs/Animation.md, "Spring bones", "The reference"): the tests write the test
# scenes (Tests/Statventure.Tests/Reference/spring-scenes.json, from the test models and their scripted motions), then
# pixiv's three-vrm runs them in Node (Tools/SpringReference/harness.mjs, its bone length the specification's) and
# writes every joint's tail after each step to Reference/spring-reference.json. The packages (three-vrm-springbone
# 3.6.1 and three 0.187.0, both MIT, pinned by Tools/SpringReference/package-lock.json) are installed once into the
# build cache ($STATVENTURE_CACHE/spring-reference), as Node is. A minute.
#   Tools/Scripts/make-spring-references.sh
set -euo pipefail
source "$(dirname "$0")/env.sh"
command -v node >/dev/null || { echo "Node is needed (the build cache's node-v*-linux-x64, or the system's)" >&2; exit 1; }
HARNESS="$STATVENTURE_SOURCE/Tools/SpringReference"
PACKAGES="$STATVENTURE_CACHE/spring-reference"
TESTS="$STATVENTURE_SOURCE/Tests/Statventure.Tests"
mkdir -p "$PACKAGES"
if [ ! -d "$PACKAGES/node_modules" ] || ! cmp -s "$HARNESS/package-lock.json" "$PACKAGES/package-lock.json"; then
  cp "$HARNESS/package.json" "$HARNESS/package-lock.json" "$PACKAGES/"
  (cd "$PACKAGES" && npm ci --no-audit --no-fund --ignore-scripts --loglevel=error)
fi
STATVENTURE_SPRING_SCENES=write dotnet test "$TESTS" -v quiet -nologo --filter "FullyQualifiedName~SpringReferenceTests.TheScenesAreWhatTheTestsMake"
node "$HARNESS/harness.mjs" "$PACKAGES" "$TESTS/Reference/spring-scenes.json" "$TESTS/Reference/spring-reference.json"
