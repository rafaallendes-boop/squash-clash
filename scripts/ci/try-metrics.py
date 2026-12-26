# TEMPORARY: the points of the match as the game recorded them.
import glob
import json
for path in sorted(glob.glob('/tmp/metrics/**/*', recursive=True)):
    print('[metrics] file', path)
    if not path.endswith(('.jsonl', '.json', '.ndjson', '.log')):
        continue
    seen = {}
    for line in open(path, errors='replace'):
        kind = next((k for k in ('rally-point', 'rally-causal', 'frames', '"shot"', 'shot-opportunity', 'shot-plan', 'fatigue', 'launch') if k in line), '?')
        seen[kind] = seen.get(kind, 0) + 1
        if seen[kind] <= (20 if kind in ('rally-point', 'frames') else 2):
            print('[metrics]', kind, line.strip()[:1500])
    print('[metrics] counts', json.dumps(seen))
