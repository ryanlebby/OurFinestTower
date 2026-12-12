#!/usr/bin/env bash
# Build a level scene from its text layout, e.g. "bash tools/build-level.sh Level_02".
# Writes Assets/Scenes/<name>.unity and adds it to the build. Close the Unity editor first.
set -u
cd "$(dirname "$0")/.."
UNITY="${UNITY:-C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe}"
NAME="${1:?usage: build-level.sh <LevelName>}"
LAYOUT="Assets/Levels/$NAME.json"
mkdir -p Logs/Setup

"$UNITY" -batchmode -projectPath "$(pwd -W 2>/dev/null || pwd)" \
  -executeMethod LevelBuilder.BuildFromCommandLine -levelLayout "$LAYOUT" \
  -logFile "Logs/Setup/build-$NAME.log"
code=$?

grep -hE '\[LevelBuilder\]' "Logs/Setup/build-$NAME.log" | sort -u
grep -h 'error CS' "Logs/Setup/build-$NAME.log" | sort -u
echo "Unity exit code: $code (0 = built)"
exit $code
