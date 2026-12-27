#!/usr/bin/env bash
# Times the audio engine live (Release build): every theme played as the game plays it at 48 kHz,
# each render quantum timed against the real-time budget (Docs/Audio.md, step 7).
#   Tools/Scripts/audio-benchmark.sh [theme ...]              each theme's quanta, GCs (add --split: scheduling apart from rendering)
#   Tools/Scripts/audio-benchmark.sh --start [--warm] theme   what starting a theme costs, cold or after the warm-up
#   Tools/Scripts/audio-benchmark.sh --live theme [seconds] [other themes]   on the real device, silently, counting underruns
#   Tools/Scripts/audio-benchmark.sh --effects theme          a theme alone, then with 32 effect voices
#   Tools/Scripts/audio-benchmark.sh --held [theme]           a theme alone, then with eight held sounds followed by distance, then with them silent
#   Tools/Scripts/audio-benchmark.sh --crossfade [theme ...]  crossing from theme to theme (the regions' by default), by how many play at once
set -euo pipefail
source "$(dirname "$0")/env.sh"
cd "$STATVENTURE_SOURCE"
dotnet build Tools/AudioBenchmark -c Release -v quiet -nologo -clp:ErrorsOnly
dotnet Tools/AudioBenchmark/bin/Release/net10.0/AudioBenchmark.dll "$@"
