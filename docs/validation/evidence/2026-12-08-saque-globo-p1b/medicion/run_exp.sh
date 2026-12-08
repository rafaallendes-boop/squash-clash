#!/usr/bin/env bash
# usage: run_exp.sh <worktree> <label before|after> <positions|m1|n2>
# One Unity at a time (global lock), one run each, never retried, never overwrites evidence.
set -uo pipefail
WT="$1"; LABEL="$2"; KIND="$3"
source "$WT/scripts/unity-env.sh"
case "$KIND" in
  positions) FILTER="SquashClash.Experiments.EditMode.ServePositionsExperiment.MeasureServePositions"
             export SC_POSITIONS_RUN="$LABEL" SC_POSITIONS_MATCHES=100
             OUT="$WT/Logs/experiments/serve-positions/$LABEL" ;;
  m1)        FILTER="SquashClash.Experiments.EditMode.ServeDiagnosisExperiment.MeasureNewServe"
             export SC_SERVE_RUN="p1b-$LABEL"
             OUT="$WT/Logs/experiments/serve/p1b-$LABEL" ;;
  n2)        FILTER="SquashClash.Experiments.EditMode.RivalStylesCalibrationExperiment.ConfirmPerStyleNewServe"
             export SC_RS_RUN="p1b-n2-$LABEL"
             OUT="$WT/Logs/experiments/rival-styles-calibration/p1b-n2-$LABEL" ;;
  *) echo bad kind; exit 2 ;;
esac
EV="$WT/Logs/p1b-medicion/$KIND-$LABEL"
if [[ -e "$EV" || -e "$OUT" ]]; then echo "Evidence exists: $EV or $OUT" >&2; exit 1; fi
LOCK=/Users/rafaallendes/sc-unity.lock
until mkdir "$LOCK" 2>/dev/null; do sleep 20; done
trap 'rmdir "$LOCK" 2>/dev/null' EXIT
mkdir -p "$EV"
if pgrep -f "[U]nity.app/Contents/MacOS/Unity" >/dev/null; then echo 'STOP: another Unity running' >&2; exit 1; fi
git -C "$WT" rev-parse HEAD > "$EV/head.txt"; git -C "$WT" status --porcelain > "$EV/status.txt"
date -u +%FT%TZ > "$EV/started.txt"
status=0
"$UNITY" -batchmode -nographics -projectPath "$WT" -runTests -testPlatform EditMode \
  -assemblyNames SquashClash.EditMode.Experiments -testFilter "$FILTER" \
  -testResults "$EV/results.xml" -logFile "$EV/unity.log" > "$EV/console.log" 2>&1 || status=$?
date -u +%FT%TZ > "$EV/finished.txt"
echo "$status" > "$EV/unity-exit.txt"
python3 - "$EV" "$status" <<'PY'
import sys
from pathlib import Path
from xml.etree import ElementTree as ET
ev=Path(sys.argv[1]); x=ev/'results.xml'
if not x.exists(): print('RESULT: NO XML'); sys.exit(1)
a=ET.parse(x).getroot().attrib
print('RESULT:',{k:a.get(k) for k in ('result','total','passed','failed')},'exit',sys.argv[2])
PY
