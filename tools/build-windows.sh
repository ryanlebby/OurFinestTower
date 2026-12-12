#!/usr/bin/env bash
# Build the Windows 64-bit player in batch mode (no editor window).
# Close the Unity editor first: it locks the project.
# Output: Build/Windows/OurFinestTower.exe; log: Logs/Build/unity.log
set -u
cd "$(dirname "$0")/.."
UNITY="${UNITY:-C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe}"
OUT="${1:-Build/Windows}"
mkdir -p Logs/Build

"$UNITY" -batchmode -quit -projectPath "$(pwd -W 2>/dev/null || pwd)" \
  -executeMethod BuildScript.BuildWindows -buildOutput "$OUT" \
  -logFile Logs/Build/unity.log
code=$?

grep -h '\[BuildScript\]' Logs/Build/unity.log | sort -u
grep 'error CS' Logs/Build/unity.log | sort -u
echo "Unity exit code: $code (0 = build succeeded)"
exit $code
