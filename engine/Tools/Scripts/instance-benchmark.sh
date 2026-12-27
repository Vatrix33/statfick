#!/usr/bin/env bash
# Times instances (Release build): 16,000 trees of 60 and of 150 triangles from the map's camera, with and without shadows,
# at 1400 × 800 and at a display scale of 1.65, and what the size of the buckets they are culled by does (Docs/Renderer-3D.md,
# "Instances, what they cost"). On the GPU: nothing else busy; on a CPU Vulkan with --rounds 1 --frames 3 (minutes).
#   Tools/Scripts/instance-benchmark.sh [--rounds N] [--frames N] [--trees N] [--picture <folder>]
set -euo pipefail
source "$(dirname "$0")/env.sh"
cd "$STATVENTURE_SOURCE"
dotnet build Tools/InstanceBenchmark -c Release -v quiet -nologo -clp:ErrorsOnly
dotnet Tools/InstanceBenchmark/bin/Release/net10.0/InstanceBenchmark.dll "$@"
