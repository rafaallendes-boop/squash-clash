#!/usr/bin/env python3
"""Verdict for the Unity test jobs in .github/workflows/unity-tests.yml.

Mirrors the checks of scripts/test.sh (XML present, total > 0, no failures,
no compiler errors) and lists known CI environment failures separately:
the Linux PlayMode classes from AGENTS.md §3 and the root-in-container
EditMode test below. Those are reported, never hidden, and do not replace
the official gate on the PO's Mac.

Usage:
  summarize-unity-results.py job <artifacts-dir> <job-id>
  summarize-unity-results.py all <downloaded-artifacts-dir> <expected-job-ids>
    (expected-job-ids: comma-separated ids from the plan job; artifact
    folders are named unity-<id>)
"""
import os
import re
import sys
from pathlib import Path
from xml.etree import ElementTree

# AGENTS.md §3: on Linux these PlayMode classes fail for environment reasons
# when the Mac gives the full count.
KNOWN_LINUX_ENV = {'GesturePreviewTests', 'ReticleVisibilityTests', 'ShotRollbackTests'}
# GameCI runs Unity as root inside its container, so chmod 555 does not stop
# writes and this test cannot fail the save it expects to fail. CI-only
# environment failure (decision of 22 Dec 2026; see docs/ci/github-actions-unity.md).
KNOWN_CI_ENV_TESTS = {
    'SquashClash.Core.Tests.Config.PresetStoreTests.ReadOnlyDirectory_ReturnsErrorsAndKeepsSavedFiles',
}
COMPILE_ERROR = re.compile(r'error CS\d+|Scripts have compiler errors')


def class_name(case):
    return case.get('classname', '').rsplit('.', 1)[-1]


def read_job(folder):
    """Returns (stats dict, list of problems)."""
    folder = Path(folder)
    problems = []
    xmls = sorted(folder.rglob('*-results.xml')) or sorted(folder.rglob('*.xml'))
    stats = {'total': 0, 'passed': 0, 'skipped': 0, 'known': [], 'failed': [], 'other': [], 'names': []}
    if not xmls:
        problems.append('Unity no generó el XML de resultados (revisar el log: licencia, importación o caída).')
    for xml in xmls:
        try:
            root = ElementTree.parse(xml).getroot()
        except ElementTree.ParseError as error:
            problems.append(f'XML ilegible {xml.name}: {error} (corrida incompleta).')
            continue
        for case in root.iter('test-case'):
            stats['total'] += 1
            stats['names'].append(case.get('fullname', ''))
            result = case.get('result', '')
            name = case.get('fullname', '')
            if result == 'Passed':
                stats['passed'] += 1
            elif result == 'Skipped':
                stats['skipped'] += 1
            elif result == 'Failed':
                known = class_name(case) in KNOWN_LINUX_ENV or name in KNOWN_CI_ENV_TESTS
                (stats['known'] if known else stats['failed']).append(name)
            else:
                # Inconclusive / NotEvaluated / anything else is never a pass.
                stats['other'].append(f'{name} ({result or "sin resultado"})')
    if xmls and stats['total'] < 1:
        problems.append('No se ejecutaron tests (total=0).')
    elif xmls and stats['passed'] < 1:
        problems.append('Ningún test pasó (todos omitidos o sin aprobar).')
    for log in folder.rglob('*.log'):
        if COMPILE_ERROR.search(log.read_text(errors='replace')):
            problems.append(f'El log {log.name} contiene errores de compilación.')
    if stats['failed']:
        problems.append(f'{len(stats["failed"])} tests fallidos fuera de la lista de entorno Linux.')
    if stats['other']:
        problems.append(f'{len(stats["other"])} tests sin aprobar (Inconclusive/NotEvaluated).')
    return stats, problems


def listing(title, items, limit=40):
    if not items:
        return []
    lines = [f'**{title}** ({len(items)})', '']
    lines += [f'- `{item}`' for item in items[:limit]]
    if len(items) > limit:
        lines.append(f'- … y {len(items) - limit} más (ver el XML en los artefactos)')
    return lines + ['']


def write_summary(lines):
    text = '\n'.join(lines) + '\n'
    print(text)
    path = os.environ.get('GITHUB_STEP_SUMMARY')
    if path:
        with open(path, 'a') as out:
            out.write(text)


def job_mode(folder, job_id):
    stats, problems = read_job(folder)
    verdict = 'FAIL' if problems else 'OK'
    lines = [f'### {job_id}: {verdict}', '',
             f'RESULT: total={stats["total"]} passed={stats["passed"]} '
             f'failed={len(stats["failed"])} known_ci_env={len(stats["known"])} '
             f'skipped={stats["skipped"]} not_evaluated={len(stats["other"])}', '']
    lines += [f'- {p}' for p in problems] + ([''] if problems else [])
    lines += listing('Fallidos', stats['failed'])
    lines += listing('Sin aprobar', stats['other'])
    lines += listing('Fallas de entorno conocidas de CI (no cuentan aquí; el Mac debe dar el recuento completo)',
                     stats['known'])
    write_summary(lines)
    return 1 if problems else 0


def all_mode(root, expected_ids):
    root = Path(root)
    folders = sorted(p for p in root.iterdir() if p.is_dir()) if root.is_dir() else []
    present = {p.name for p in folders}
    missing = [job for job in expected_ids if f'unity-{job}' not in present]
    lines = ['## Unity tests en Linux: resumen', '',
             '| Job | Total | Pasan | Fallan | Entorno CI | Veredicto |', '|---|---|---|---|---|---|']
    seen, duplicates, failing, grand = {}, [], 0, 0
    for folder in folders:
        stats, problems = read_job(folder)
        grand += stats['total']
        failing += bool(problems)
        for name in stats['names']:
            if name in seen and seen[name] != folder.name:
                duplicates.append(f'{name} ({seen[name]} y {folder.name})')
            seen.setdefault(name, folder.name)
        lines.append(f'| {folder.name} | {stats["total"]} | {stats["passed"]} | {len(stats["failed"])} '
                     f'| {len(stats["known"])} | {"FAIL" if problems else "OK"} |')
    for job in missing:
        lines.append(f'| unity-{job} | 0 | 0 | 0 | 0 | FAIL (sin artefacto) |')
        failing += 1
    if not expected_ids:
        lines.append('| (el plan no entregó jobs) | 0 | 0 | 0 | 0 | FAIL |')
        failing += 1
    lines += ['', f'Total de tests ejecutados: {grand}.', '']
    lines += listing('Tests repetidos entre grupos de PlayMode', duplicates)
    lines.append('La puerta oficial de PlayMode sigue siendo el Mac del PO (AGENTS §3).')
    write_summary(lines)
    return 1 if failing or duplicates else 0


if __name__ == '__main__':
    if len(sys.argv) == 4 and sys.argv[1] == 'job':
        sys.exit(job_mode(sys.argv[2], sys.argv[3]))
    if len(sys.argv) == 4 and sys.argv[1] == 'all':
        ids = [job.strip() for job in sys.argv[3].split(',') if job.strip()]
        sys.exit(all_mode(sys.argv[2], ids))
    sys.exit(__doc__)
