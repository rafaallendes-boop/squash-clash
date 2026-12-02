#!/usr/bin/env bash
# Matched DEV mobility trial, separate from the official regression assemblies.
set -euo pipefail
source "$(dirname "$0")/unity-env.sh"
if pgrep -f '[U]nity.app/Contents/MacOS/Unity( |$)' >/dev/null; then
    echo 'Ya hay un Editor Unity en uso.' >&2
    exit 1
fi
mkdir -p "$ROOT/Logs/experiments/mobility"
export SC_MOBILITY_DIR
SC_MOBILITY_DIR="$(mktemp -d "$ROOT/Logs/experiments/mobility/run-XXXXXXXX")"
git -C "$ROOT" rev-parse HEAD > "$SC_MOBILITY_DIR/head.txt"
echo "EVIDENCE: $SC_MOBILITY_DIR"
"$UNITY" -batchmode -nographics -projectPath "$ROOT" -runTests -testPlatform EditMode \
    -assemblyNames SquashClash.EditMode.Experiments -testFilter DevMobilityExperiment.MeasurePairedReceptionsAndMatches \
    -testResults "$SC_MOBILITY_DIR/results.xml" -logFile "$SC_MOBILITY_DIR/unity.log" \
    > "$SC_MOBILITY_DIR/console.log" 2>&1
python3 - "$SC_MOBILITY_DIR" <<'PY'
import csv, re, sys
from pathlib import Path
from xml.etree import ElementTree
root = Path(sys.argv[1])
result = ElementTree.parse(root / 'results.xml').getroot()
if not (result.get('result') == 'Passed' and result.get('passed') == result.get('total') == '1'):
    sys.exit('Experimento incompleto o fallido.')
if re.search(r'error CS\d+|Scripts have compiler errors', (root / 'unity.log').read_text(errors='replace')):
    sys.exit('Error de compilación.')
for filename, expected in [('receptions.tsv', 8), ('matches.tsv', 16)]:
    with (root / filename).open() as table:
        count = sum(1 for _ in csv.DictReader(table, delimiter='\t'))
    if count != expected:
        sys.exit(f'{filename}: {count}/{expected}')
    print(f'{filename}: {count}/{expected}')
PY
