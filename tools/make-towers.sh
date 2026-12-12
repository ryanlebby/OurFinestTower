#!/usr/bin/env bash
# Build the three towers from the generated low-poly kit. Close the Unity editor first.
# Output: Assets/Prefabs 2.0/Towers/Generated/Prefab_Tower_*_Gen.prefab
set -u
cd "$(dirname "$0")/.."
UNITY="${UNITY:-C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe}"
mkdir -p Logs/Setup

"$UNITY" -batchmode -projectPath "$(pwd -W 2>/dev/null || pwd)" \
  -executeMethod TowerMaker.MakeAll -logFile Logs/Setup/make-towers.log
code=$?

grep -hE '\[TowerMaker\]' Logs/Setup/make-towers.log | sort -u
grep -h 'error CS' Logs/Setup/make-towers.log | sort -u
echo "Unity exit code: $code (0 = made)"
exit $code
