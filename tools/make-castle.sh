#!/usr/bin/env bash
# Build the hex castle: a keep sized to one map tile, with its gate on a flat face.
# Close the Unity editor first: it locks the project.
# Output: Assets/Prefabs 2.0/Map Stuff/Decorations/Generated/Prefab_Castle_Hex.prefab
set -u
cd "$(dirname "$0")/.."
UNITY="${UNITY:-C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe}"
mkdir -p Logs/Setup

"$UNITY" -batchmode -projectPath "$(pwd -W 2>/dev/null || pwd)" \
  -executeMethod CastleMaker.Make -logFile Logs/Setup/make-castle.log
code=$?

grep -hE '\[CastleMaker\]' Logs/Setup/make-castle.log | sort -u
grep -h 'error CS' Logs/Setup/make-castle.log | sort -u
echo "Unity exit code: $code (0 = made)"
exit $code
