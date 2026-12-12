#!/usr/bin/env bash
# Paint the biome map tiles and make their materials and prefabs.
# Close the Unity editor first: it locks the project.
# Output: Assets/Prefabs 2.0/Map Stuff/Tiles/Img_<Biome>.png, Mat_<Biome>.mat, Prefab_MapTile_<Biome>.prefab
set -u
cd "$(dirname "$0")/.."
UNITY="${UNITY:-C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe}"
mkdir -p Logs/Setup

"$UNITY" -batchmode -projectPath "$(pwd -W 2>/dev/null || pwd)" \
  -executeMethod BiomeTileMaker.MakeAll -logFile Logs/Setup/make-tiles.log
code=$?

grep -hE '\[BiomeTileMaker\]' Logs/Setup/make-tiles.log | sort -u
grep -h 'error CS' Logs/Setup/make-tiles.log | sort -u
echo "Unity exit code: $code (0 = made)"
exit $code
