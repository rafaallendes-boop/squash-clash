#!/usr/bin/env python3
"""Desechable (SP-58, solo diagnostico). Barre miras (x, y del frontis) y velocidad horizontal del
saque tipado desde BoxPosition y mide que pasa con el vidrio (pared del fondo). Usa la replica de
P2-Analytic de lobsim.py. Uso: python3 -I lobgrid.py > grid.tsv"""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lobsim import typed, fly, L, W, R

def out_side(z):  # linea lateral de fuera, de 4,57 en el frontis a 2,13 en el fondo
    return 4.57+(2.13-4.57)*z/L

def judge(box, cs, margin=.05, inside=.3):
    """Reglas del saque con margen (aprox. de PointRules.ServeFrontWallGood/ServeLandsInQuarter/Judge)."""
    if not cs or cs[0][1]!='front': return None
    fy=cs[0][2][1]
    if not (1.78+.05+margin <= fy <= 4.57-margin) or cs[0][2][0]<.48: return None
    side=False; back_before=None; bounce=None; idx=None
    for i,c in enumerate(cs[1:],1):
        s=c[1]; pt=c[2]
        if s=='floor': bounce=c; idx=i; break
        if s in('left','right'):
            if pt[1] > out_side(pt[2])-margin: return None
            side=True
        if s=='back':
            if pt[1] > 2.13-margin: return None
            back_before=c
        if s=='front': return None
    if bounce is None: return None
    bx,_,bz=bounce[2]
    if bz < 5.49+inside: return None
    if box=='Right' and bx < 3.2+inside: return None
    if box=='Left' and bx > 3.2-inside: return None
    return dict(front_y=fy, side=side, back_before=back_before, bounce=bounce, idx=idx)

def metrics(box, ax, ay, sp):
    frm,vel=typed(box,ax,ay,sp); cs=fly(frm,vel,seconds=6)
    j=judge(box,cs)
    if j is None: return None
    b=j['bounce']; after=cs[j['idx']+1:]
    floors=[c for c in after if c[1]=='floor']
    second=floors[0] if floors else None
    glass=[c for c in after if c[1]=='back' and (second is None or c[0]<=second[0])]
    g=j['back_before'] or (glass[0] if glass else None)
    sidewall=W-b[2][0] if box=='Right' else b[2][0]
    return dict(box=box,aim_x=ax,aim_y=ay,speed=sp,front_y=j['front_y'],side_before=int(j['side']),
        bounce_x=b[2][0],bounce_z=b[2][2],bounce_from_side=sidewall,bounce_vz=b[3][2],bounce_t=b[0],
        glass_before_bounce=int(j['back_before'] is not None),glass=int(g is not None),
        glass_y=(g[2][1] if g else float('nan')),glass_vin=(g[3][2] if g else float('nan')),
        glass_t=(g[0] if g else float('nan')),
        second_z=(second[2][2] if second else float('nan')),
        comes_out=(L-second[2][2] if second else float('nan')))

COLS=['box','aim_x','aim_y','speed','front_y','side_before','bounce_x','bounce_z','bounce_from_side','bounce_vz','bounce_t',
      'glass_before_bounce','glass','glass_y','glass_vin','glass_t','second_z','comes_out']
if __name__=='__main__':
    print('\t'.join(COLS))
    for box in('Right','Left'):
        xs=[round(.5+.1*i,2) for i in range(55)]
        for ax in xs:
            for ay in [round(1.9+.1*i,2) for i in range(27)]:
                for sp in [8+.5*i for i in range(29)]:
                    m=metrics(box,ax,ay,sp)
                    if m: print('\t'.join(('%.3f'%m[c]) if isinstance(m[c],float) else str(m[c]) for c in COLS))
