#!/usr/bin/env bash
# Build a picture out of hex tiles: one tile per "pixel", painted in the style of the map tiles.
# Close the Unity editor first: it locks the project.
#
#   tools/make-mosaic.sh <image> [cells across] [colours] [name]
#
# Output: Logs/Art/<name>.png (the picture) and Logs/Art/<name>-palette.png (the tiles it used).
# The painted tiles themselves land in Assets/Mosaics/<name>/.
set -u
cd "$(dirname "$0")/.."
UNITY="${UNITY:-C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe}"

IMAGE="${1:?usage: tools/make-mosaic.sh <image> [cells across] [colours] [name]}"
ACROSS="${2:-60}"
COLOURS="${3:-20}"
NAME="${4:-mosaic}"
SCENE="${MOSAIC_SCENE:-false}"   # true also saves Assets/Scenes/Mosaic_<name>.unity and puts it in the build
DITHER="${MOSAIC_DITHER:-0.75}"
PUNCH="${MOSAIC_PUNCH:-0.5}"

# Unity wants a Windows path for a file outside the project. Two steps on purpose: folded into
# one, the && and || bind so that the file name is left off the end.
IMAGE_DIR="$(cd "$(dirname "$IMAGE")" && { pwd -W 2>/dev/null || pwd; })"
IMAGE_WIN="$IMAGE_DIR/$(basename "$IMAGE")"

mkdir -p Logs/Art
"$UNITY" -batchmode -quit -projectPath "$(pwd -W 2>/dev/null || pwd)" \
  -executeMethod MosaicMaker.Make \
  -mosaicImage "$IMAGE_WIN" -mosaicWidth "$ACROSS" -mosaicColours "$COLOURS" \
  -mosaicDither "$DITHER" -mosaicPunch "$PUNCH" -mosaicName "$NAME" -mosaicScene "$SCENE" \
  -logFile Logs/Art/mosaic.log
code=$?

grep -h '\[MosaicMaker\]' Logs/Art/mosaic.log | sort -u
grep -h 'error CS' Logs/Art/mosaic.log | sort -u
echo "Unity exit code: $code (0 = built)"
exit $code
