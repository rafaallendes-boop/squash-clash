#!/usr/bin/env python3
"""Desechable (SP-58 ronda 2, solo diagnostico). Cifras de la ronda 2 sobre la misma replica (lobsim.py) y grid.tsv.
Uso, desde esta carpeta: python3 -I r2.py > r2.tsv"""
import csv, math, os, statistics as st, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lobsim import typed, fly, L, W, R
here=os.path.dirname(os.path.abspath(__file__))
def vn(c): return abs(c[3][{'floor':1,'front':2,'back':2,'left':0,'right':0}[c[1]]])
def fmt(cs): return '; '.join('%.3f %s (%.4f,%.3f,%.4f) vin %.2f vout(%.2f,%.2f,%.2f)'%((c[0],c[1])+c[2]+(vn(c),)+c[4]) for c in cs)
def t_height(cs):
    fr=cs[0]; p=fr[2]; v=fr[4]; t=5.47/v[2]; return p[1]+v[1]*t-4.905*t*t
def closest(box,frm,vel,cs,top=1.82):
    """Distancia horizontal minima entre el centro de la pelota y el centro del restador (ReceiverPosition) mientras la pelota va bajo top, hasta el primer bote."""
    rx=W-1.6 if box=='Right' else 1.6; rz=L-2.1
    bounce=[c for c in cs if c[1]=='floor'][0][0]
    best=float('inf'); dt=1/1200
    # vuelo exacto entre contactos usando las velocidades de salida de la traza
    segs=[(0.0,frm,vel)]+[(c[0],tuple(c[2][i]+(R if (c[1]=='floor' and i==1) else 0)*1 for i in range(3)),c[4]) for c in cs]
    for k,(t0,p0,v0) in enumerate(segs):
        t1=segs[k+1][0] if k+1<len(segs) else bounce
        if t0>=bounce: break
        # punto de contacto -> centro aproximado: suficiente para una distancia horizontal
        t=t0
        while t<min(t1,bounce):
            d=t-t0; y=p0[1]+v0[1]*d-4.905*d*d; x=p0[0]+v0[0]*d; z=p0[2]+v0[2]*d
            if y<top: best=min(best,math.hypot(x-rx,z-rz))
            t+=dt
    return best
print('# 1. Barrido (grid.tsv)')
rows=list(csv.DictReader(open(os.path.join(here,'grid.tsv')),delimiter='\t')); f=lambda r,k:float(r[k])
print('legales\t%d\tvelocidad horizontal %.1f-%.1f m/s cada 0,5; mira x 0,5-5,9 e y 1,9-4,5 cada 0,1'%(len(rows),min(f(r,'speed') for r in rows),max(f(r,'speed') for r in rows)))
z8=[r for r in rows if f(r,'bounce_z')>=8]; print('bote z>=8\t%d\tvidrio antes del 2.o bote %d'%(len(z8),sum(int(r['glass']) for r in z8)))
lob=[r for r in rows if f(r,'front_y')>=3.4 and r['side_before']=='1' and f(r,'bounce_z')>=9 and f(r,'bounce_from_side')<.5]
v=[f(r,'glass_vin') for r in lob]; o=[f(r,'comes_out') for r in lob]
print('aserciones de globo (ServeTests:39-41)\t%d\tvidrio %d (antes del bote %d)\tv normal al vidrio min/mediana/max %.2f/%.2f/%.2f\tsale min/mediana/max %.2f/%.2f/%.2f'%(
    len(lob),sum(int(r['glass']) for r in lob),sum(int(r['glass_before_bounce']) for r in lob),min(v),st.median(v),max(v),min(o),st.median(o),max(o)))
drv={}
for box,ax,ay,sp in (('Right',2.8,2.55,22),('Left',3.6,2.4,22)):
    frm,vel=typed(box,ax,ay,sp); cs=fly(frm,vel,6); drv[box]=[c for c in cs if c[1]=='floor'][0][2][2]
strict=[r for r in lob if drv[r['box']]<f(r,'bounce_z')-.4 and f(r,'speed')<22]
v=[f(r,'glass_vin') for r in strict]
print('+ drive actual estrictamente 0,4 m mas corto y mas rapido (ServeTests:50,52)\t%d\tvidrio %d\tv normal min/mediana/max %.2f/%.2f/%.2f\tdrive bote z der %.4f izq %.4f'%(len(strict),sum(int(r['glass']) for r in strict),min(v),st.median(v),max(v),drv['Right'],drv['Left']))
print('# 2. Globo de hoy, traza por cuadro, origen actual (BoxPosition, ServePlanner.cs:20-24) y origen anterior a #124')
old={'Right':(0.8,L-4.26+0.8),'Left':(W-0.8,L-4.26+0.8)}
for box,ax,ay in (('Right',3.55,3.5),('Left',2.8,3.4)):
    for name,at in (('actual',None),('antes-124',old[box])):
        frm,vel=typed(box,ax,ay,18,at=at); cs=fly(frm,vel,6)
        print('%s\t%s\tdesde (%.2f,%.2f)\t%s'%(box,name,frm[0],frm[2],fmt(cs)))
for box,ax,ay in (('Right',3.6,3.6),('Left',2.8,3.45)):
    frm,vel=typed(box,ax,ay,18,at=old[box]); cs=fly(frm,vel,6)
    print('%s\tmiras-y-origen-antes-124\tdesde (%.2f,%.2f)\t%s'%(box,frm[0],frm[2],fmt(cs)))
print('# 3. P1 (13,5 m/s) frente a las mismas miras a 13,0 m/s')
for sp in (13.5,13.0):
    for box,ax in (('Right',3.6),('Left',2.8)):
        frm,vel=typed(box,ax,4.4,sp); cs=fly(frm,vel,6); b=[c for c in cs if c[1]=='floor'][0]
        side=W-b[2][0] if box=='Right' else b[2][0]
        print('%.1f\t%s\taltura en T %.2f\tbote z %.3f a %.3f de la lateral\tpaso mas cercano al restador bajo 1,82 m %.2f\t%s'%(sp,box,t_height(cs),b[2][2],side,closest(box,frm,vel,cs),fmt(cs)))
def robust(box,ax,ay,sp):
    idx={(r['box'],round(f(r,'aim_x'),2),round(f(r,'aim_y'),2),f(r,'speed')):r for r in rows}
    ok=n=0
    for dx in(-.1,0,.1):
        for dy in(-.1,0,.1):
            for ds in(-.5,0,.5):
                if dx==dy==ds==0: continue
                n+=1; r=idx.get((box,round(ax+dx,2),round(ay+dy,2),sp+ds))
                if r and not math.isnan(f(r,'comes_out')) and f(r,'comes_out')<=.5: ok+=1
    return ok,n
for sp in (13.5,13.0):
    print('vecinos (+-0,1 m, +-0,5 m/s) legales y con 2.o bote a <=0,5 m del fondo\t%.1f\tder %d/%d\tizq %d/%d'%((sp,)+robust('Right',3.6,4.4,sp)+robust('Left',2.8,4.4,sp)))
print('vecinos P2 (3,70/2,70; 3,50; 15,0)\tder %d/%d\tizq %d/%d'%(robust('Right',3.7,3.5,15.0)+robust('Left',2.7,3.5,15.0)))
