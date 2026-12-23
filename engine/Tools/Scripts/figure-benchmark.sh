#!/usr/bin/env bash
# Times the battle's figures (Release build): one, four and sixteen geared figures at 1080p, at the full level and the
# battle's, alone, on a plain ground that receives their shadows and in a wood (Docs/Renderer-3D.md, "Skinned meshes and
# shadow maps, what they cost"). On the GPU: nothing else busy; on a CPU Vulkan with --runs 3 --frames 2 (minutes).
#   Tools/Scripts/figure-benchmark.sh [--runs N] [--frames N] [--figures N[,N ...]] [--picture <folder>]
set -euo pipefail
source "$(dirname "$0")/env.sh"
cd "$STATVENTURE_SOURCE"
dotnet build Tools/FigureBenchmark -c Release -v quiet -nologo -clp:ErrorsOnly
dotnet Tools/FigureBenchmark/bin/Release/net10.0/FigureBenchmark.dll "$@"
