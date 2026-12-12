#!/usr/bin/env bash
# A bot plays the whole level fast-forwarded and reports how it went
# (Logs/SmokeTest/balance.txt). Takes a few minutes. Close the Unity editor first.
set -u
cd "$(dirname "$0")/.."
UNITY="${UNITY:-C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe}"
OUT="Logs/SmokeTest"
mkdir -p "$OUT"
rm -f "$OUT/balance.txt" "$OUT/results-balance.xml"

"$UNITY" -batchmode -projectPath "$(pwd -W 2>/dev/null || pwd)" -runTests -testPlatform PlayMode \
  -testFilter "OurFinestTower.Tests.BalanceReport" \
  -testResults "$OUT/results-balance.xml" -logFile "$OUT/unity-balance.log"
code=$?
echo "Unity exit code: $code"
grep -h 'error CS' "$OUT/unity-balance.log" | sort -u
if [ -f "$OUT/balance.txt" ]; then cat "$OUT/balance.txt"; else
  echo "No report written."; grep -A3 '<message>' "$OUT/results-balance.xml" 2>/dev/null; fi
exit $code
