#!/usr/bin/env bash
W=/tmp/claude-0/s/554588943032/scratchpad/work-gm6-save
bash $W/bt-in.sh r5 "FullyQualifiedName~.GameSessionBattleTests"
bash $W/e2e-in.sh town_runs battle_runs
echo R5ENDED
