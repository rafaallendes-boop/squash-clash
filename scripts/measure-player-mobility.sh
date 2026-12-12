#!/usr/bin/env bash
# Matched DEV mobility trial, separate from the official regression assemblies.
set -euo pipefail
source "$(dirname "$0")/unity-env.sh"
mode="${1:-editor}"
if [[ $# -gt 1 || ( "$mode" != editor && "$mode" != dev-core ) ]]; then
    echo 'Uso: scripts/measure-player-mobility.sh [editor|dev-core]' >&2
    exit 1
fi
if pgrep -f '[U]nity.app/Contents/MacOS/Unity( |$)' >/dev/null; then
    echo 'Ya hay un Editor Unity en uso.' >&2
    exit 1
fi
mkdir -p "$ROOT/Logs/experiments/mobility"
export SC_MOBILITY_DIR
SC_MOBILITY_DIR="$(mktemp -d "$ROOT/Logs/experiments/mobility/run-XXXXXXXX")"
git -C "$ROOT" rev-parse HEAD > "$SC_MOBILITY_DIR/head.txt"
echo "EVIDENCE: $SC_MOBILITY_DIR"
project="$ROOT"
if [[ "$mode" == dev-core ]]; then
    # BuildScript applies SQUASH_DEV only to player compilation. Run its managed Core on
    # the Mac in an empty Unity project so the editor's same-named Core cannot be loaded.
    BUILD_PROFILE=dev "$UNITY" -batchmode -quit -buildTarget iOS -projectPath "$ROOT" \
        -executeMethod SquashClash.EditorTools.BuildScript.BuildMobilityTrialIos -logFile "$SC_MOBILITY_DIR/export.log" \
        > "$SC_MOBILITY_DIR/export-console.log" 2>&1
    project="$SC_MOBILITY_DIR/host"
    assets="$project/Assets"
    mkdir -p "$assets/Plugins" "$assets/Resources" "$assets/Study" "$assets/SquashClash/Editor/PlayerSelection" \
        "$project/Packages" "$project/ProjectSettings"
    cp "$ROOT/ProjectSettings/"{ProjectVersion.txt,DynamicsManager.asset} "$project/ProjectSettings/"
    cp "$ROOT/Library/Bee/PlayerScriptAssemblies/SquashClash.Core.dll" "$assets/Plugins/"
    roster="$(find "$ROOT/Builds/iOS-mobility-dev" -type f -name Players.v1.json -print)"
    cmp "$ROOT/Assets/SquashClash/Editor/PlayerSelection/Players.v1.json" "$roster"
    cp "$roster" "$assets/SquashClash/Editor/PlayerSelection/"
    cp "$ROOT/Assets/SquashClash/Runtime/Resources/DefaultPreset.json" "$assets/Resources/"
    cp "$ROOT/Assets/SquashClash/Tests/Experiments/EditMode/"{DevMobilityExperiment,MobilityTrace}.cs "$assets/Study/"
    python3 - "$ROOT" "$project" "$SC_MOBILITY_DIR" <<'HOST'
import hashlib, json, sys
from pathlib import Path
root, host, evidence = map(Path, sys.argv[1:])
deps = json.loads((root / 'Packages/manifest.json').read_text())['dependencies']
(host / 'Packages/manifest.json').write_text(json.dumps({'dependencies': {k: deps[k] for k in (
    'com.unity.test-framework', 'com.unity.modules.jsonserialize', 'com.unity.modules.physics')}}))
asm = {'name': 'SquashClash.EditMode.Experiments', 'includePlatforms': ['Editor'],
       'optionalUnityReferences': ['TestAssemblies'], 'overrideReferences': True,
       'precompiledReferences': ['SquashClash.Core.dll', 'nunit.framework.dll']}
(host / 'Assets/Study/Experiment.asmdef').write_text(json.dumps(asm))
library = root / 'Library/Bee'
dll = (host / 'Assets/Plugins/SquashClash.Core.dll').read_bytes()
# Check the response file for this exact player assembly, never the editor assembly.
for rsp in library.glob('artifacts/*P.dag/SquashClash.Core.rsp'):
    defines = rsp.read_text().splitlines()
    emitted = [rsp.with_suffix('.dll'), rsp.parent / 'post-processed/SquashClash.Core.dll']
    if ('-define:SQUASH_DEV' in defines and '-define:UNITY_EDITOR' not in defines and
            any(p.is_file() and p.read_bytes() == dll for p in emitted)):
        break
else:
    sys.exit('Missing exact player assembly compiled with SQUASH_DEV.')
(evidence / 'dev-core.sha256').write_text(hashlib.sha256(dll).hexdigest() + '\n')
HOST
fi
"$UNITY" -batchmode -nographics -projectPath "$project" -runTests -testPlatform EditMode \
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
for filename, expected in [('receptions.tsv', 480), ('matches.tsv', 240)]:
    with (root / filename).open() as table:
        count = sum(1 for _ in csv.DictReader(table, delimiter='\t'))
    if count != expected:
        sys.exit(f'{filename}: {count}/{expected}')
    print(f'{filename}: {count}/{expected}')
PY
