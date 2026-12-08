#!/usr/bin/env python3
"""Summaries for the SP-58 P1b measurement. Reads the raw experiment TSVs, writes tables. No thresholds invented."""
import csv, sys
from pathlib import Path
from collections import defaultdict

H = Path('/Users/rafaallendes/orca/workspaces/squash-clash/sc-saque-globo-p1b/Logs/experiments')
B = Path('/Users/rafaallendes/orca/workspaces/squash-clash/tmp-base-p1b/Logs/experiments')
OUT = Path(sys.argv[1]); OUT.mkdir(parents=True, exist_ok=True)

def rows(p):
    with open(p, newline='') as f:
        return list(csv.DictReader(f, delimiter='\t'))

def m1(path):
    # rival serves -> the human (newcomer) receives; returnPV = share of serves whose first receiver result is Contact (same as diag/new01 summaries)
    out = {}
    pts = rows(path)
    for style in ['Fondista', 'Definidor', 'Completo', 'ALL']:
        for typ in ['*', 'Lob', 'Drive']:
            sel = [r for r in pts if r['server'] == 'Rival' and (style == 'ALL' or r['style'] == style) and (typ == '*' or r['serveType'] == typ)]
            n = len(sel); c = sum(r['receiverResult'] == 'Contact' for r in sel)
            out[(style, typ)] = (c, n)
    return out

with open(OUT / 'm1-before-after.tsv', 'w') as f:
    f.write('file\tstyle\ttype\tbeforeContact\tbeforeN\tbeforePct\tafterContact\tafterN\tafterPct\tdeltaPp\n')
    for fn in ['points.tsv']:
        b = m1(B / 'serve/p1b-before' / fn); a = m1(H / 'serve/p1b-after' / fn)
        for k in b:
            (bc, bn), (ac, an) = b[k], a[k]
            if bn == 0 and an == 0: continue
            bp = 100 * bc / bn if bn else float('nan'); ap = 100 * ac / an if an else float('nan')
            f.write(f'{fn}\t{k[0]}\t{k[1]}\t{bc}\t{bn}\t{bp:.2f}\t{ac}\t{an}\t{ap:.2f}\t{ap-bp:+.2f}\n')

# Reception (ServePositionsExperiment)
with open(OUT / 'reception-before-after.tsv', 'w') as f:
    f.write('receiver\tstyle\tbeforeContact\tbeforeServes\tbeforePct\tafterContact\tafterServes\tafterPct\tdeltaPp\n')
    b = {(r['receiver'], r['style']): r for r in rows(B / 'serve-positions/before/reception.tsv')}
    a = {(r['receiver'], r['style']): r for r in rows(H / 'serve-positions/after/reception.tsv')}
    for k in b:
        bp, ap = float(b[k]['rate']), float(a[k]['rate'])
        f.write(f"{k[0]}\t{k[1]}\t{b[k]['contact']}\t{b[k]['serves']}\t{bp:.2f}\t{a[k]['contact']}\t{a[k]['serves']}\t{ap:.2f}\t{ap-bp:+.2f}\n")

# N2 (ConfirmPerStyleNewServe): per (phase, level, style, reference) share, head vs base
def n2(path):
    return {(r['phase'], r['level'], r['style'], r['reference']): r for r in rows(path / 'cells.tsv')}
nb = H.parent  # unused
pb, pa = B / 'rival-styles-calibration/p1b-n2-before', H / 'rival-styles-calibration/p1b-n2-after'
if (pb / 'cells.tsv').exists() and (pa / 'cells.tsv').exists():
    b, a = n2(pb), n2(pa)
    stop = []
    with open(OUT / 'n2-before-after.tsv', 'w') as f:
        f.write('phase\tlevel\tstyle\treference\tbeforeK\tafterK\tbeforePoints\tafterPoints\tbeforeSharePct\tafterSharePct\tdeltaPp\texceeds5Pp\n')
        for k in b:
            if k not in a: continue
            bs, as_ = 100 * float(b[k]['share']), 100 * float(a[k]['share']); d = as_ - bs
            ex = abs(d) > 5
            if ex and k[3] == 'newcomer': stop.append((k, d))
            f.write(f"{k[0]}\t{k[1]}\t{k[2]}\t{k[3]}\t{b[k]['k']}\t{a[k]['k']}\t{b[k]['points']}\t{a[k]['points']}\t{bs:.2f}\t{as_:.2f}\t{d:+.2f}\t{ex}\n")
    print('N2 newcomer cells > 5 pp:', stop if stop else 'none')
else:
    print('N2 not available yet')
