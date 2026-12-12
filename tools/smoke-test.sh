#!/usr/bin/env bash
# Run the play-mode smoke test in batch mode (no editor window).
# Close the Unity editor first: it locks the project.
# Output: Logs/SmokeTest/ (summary.txt, shot_*.png, results.xml, unity.log)
set -u
cd "$(dirname "$0")/.."
UNITY="${UNITY:-C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe}"
OUT="Logs/SmokeTest"
mkdir -p "$OUT"
rm -f "$OUT/results.xml" "$OUT/summary.txt"

"$UNITY" -batchmode -projectPath "$(pwd -W 2>/dev/null || pwd)" \
  -runTests -testPlatform PlayMode \
  -testResults "$OUT/results.xml" \
  -logFile "$OUT/unity.log"
code=$?

echo "Unity exit code: $code (0 = passed, 2 = tests failed, other = run error)"
if grep -q 'error CS' "$OUT/unity.log" 2>/dev/null; then
  echo "Compile errors:"; grep 'error CS' "$OUT/unity.log" | sort -u
fi
if [ -f "$OUT/results.xml" ]; then
  echo "Tests:"
  grep -o '<test-case [^>]*' "$OUT/results.xml" | sed -E 's/.* name="([^"]*)".* result="([^"]*)".*/  \2  \1/'
  grep -A2 '<message>' "$OUT/results.xml" | grep -v '^--$' | sed 's/^/    /'
fi
[ -f "$OUT/summary.txt" ] && head -40 "$OUT/summary.txt"
exit $code
