#!/usr/bin/env bash
# Records both clips in the editor (needs graphics) and encodes them to Recordings/reel-nick-baile/.
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
source "$here/../../../scripts/unity-env.sh"
results="$ROOT/Logs/reel-results.xml"
log="$ROOT/Logs/reel.log"
out="$ROOT/Recordings/reel-nick-baile"
mkdir -p "$ROOT/Logs" "$out"
lock="$HOME/sc-unity.lock"
until mkdir "$lock" 2>/dev/null; do sleep 20; done
trap 'rmdir "$lock" 2>/dev/null || true' EXIT
rm -f "$results"
"$UNITY" -batchmode -projectPath "$ROOT" -runTests -testPlatform PlayMode -assemblyNames SquashClash.ReelCapture -testFilter "SquashClash.ReelCapture.(${REEL_FILTER:-${1:-NickClip|DanceClip}})" \
    -testResults "$results" -logFile "$log" >/dev/null 2>&1 || true
if ! grep -q 'result="Passed"' "$results" 2>/dev/null || grep -q 'result="Failed' "$results" || grep -Eq 'error CS[0-9]+' "$log"; then
    printf 'FAIL: ver %s\n' "$log" >&2
    exit 1
fi
swiftc -O "$here/encode.swift" -o "$ROOT/Logs/reel/encode"
if [[ "${1:-}" == HumorClips ]]; then
    out="$ROOT/Recordings/reel-humor"; mkdir -p "$out"
    "$ROOT/Logs/reel/encode" "$ROOT/Logs/reel/tin" "$out/03-tin.mp4"
    "$ROOT/Logs/reel/encode" "$ROOT/Logs/reel/boast" "$out/04-boast.mp4"
elif [[ "${1:-}" == GagClips ]]; then
    out="$ROOT/Recordings/reel-humor"; mkdir -p "$out"
    "$ROOT/Logs/reel/encode" "$ROOT/Logs/reel/warmup" "$out/05-calentamiento.mp4"
    "$ROOT/Logs/reel/encode" "$ROOT/Logs/reel/trip" "$out/06-zancadilla.mp4"
else
    "$ROOT/Logs/reel/encode" "$ROOT/Logs/reel/nick" "$out/01-nick.mp4"
    "$ROOT/Logs/reel/encode" "$ROOT/Logs/reel/baile" "$out/02-baile.mp4"
fi
