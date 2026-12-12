#!/usr/bin/env bash
# Build the biome doodads - cacti, boulders, obsidian, burnt trunks, reeds, stumps.
# Close the Unity editor first: it locks the project.
# Output: Assets/Prefabs 2.0/Map Stuff/Decorations/Generated/Mesh_/Prefab_Doodad_*
set -u
cd "$(dirname "$0")/.."
UNITY="${UNITY:-C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe}"
mkdir -p Logs/Setup

"$UNITY" -batchmode -projectPath "$(pwd -W 2>/dev/null || pwd)" \
  -executeMethod DoodadMaker.MakeAll -logFile Logs/Setup/make-doodads.log
code=$?

grep -hE '\[DoodadMaker\]' Logs/Setup/make-doodads.log | sort -u
grep -h 'error CS' Logs/Setup/make-doodads.log | sort -u
echo "Unity exit code: $code (0 = made)"
exit $code
