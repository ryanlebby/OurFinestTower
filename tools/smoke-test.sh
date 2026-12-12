#!/usr/bin/env bash
# Run all tests in batch mode (no editor window): edit-mode tests first, then
# play-mode tests (the 30 s scene smoke test, defeat, waves...).
# Close the Unity editor first: it locks the project.
# Output: Logs/SmokeTest/ (summary.txt, *.png, results-*.xml, unity-*.log)
set -u
cd "$(dirname "$0")/.."
UNITY="${UNITY:-C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe}"
OUT="Logs/SmokeTest"
PROJECT="$(pwd -W 2>/dev/null || pwd)"
mkdir -p "$OUT"
rm -f "$OUT"/results*.xml "$OUT/summary.txt"

run_tests() { # $1 = EditMode | PlayMode
  local platform=$1 lower
  lower=$(echo "$platform" | tr 'A-Z' 'a-z')
  "$UNITY" -batchmode -projectPath "$PROJECT" -runTests -testPlatform "$platform" \
    -testResults "$OUT/results-$lower.xml" -logFile "$OUT/unity-$lower.log"
  local code=$?
  echo "== $platform: Unity exit code $code (0 = passed, 2 = tests failed, other = run error)"
  grep -h 'error CS' "$OUT/unity-$lower.log" 2>/dev/null | sort -u
  if [ -f "$OUT/results-$lower.xml" ]; then
    grep -o '<test-case [^>]*' "$OUT/results-$lower.xml" | sed -E 's/.* name="([^"]*)".* result="([^"]*)".*/  \2  \1/'
    grep -A2 '<message>' "$OUT/results-$lower.xml" | grep -v '^--$' | sed 's/^/    /'
  fi
  return $code
}

run_tests EditMode; edit=$?
run_tests PlayMode; play=$?
[ -f "$OUT/summary.txt" ] && { echo "== Scene smoke test summary"; head -12 "$OUT/summary.txt"; }

[ $edit -eq 0 ] && [ $play -eq 0 ]
