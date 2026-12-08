#!/usr/bin/env python3
"""Desechable (SP-58). Traza completa de contactos de los saques de hoy y de las propuestas. Uso: python3 -I cases.py > cases.tsv"""
import os,sys;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lobsim import typed, fly
cases=[('hoy-globo','Right',3.55,3.5,18),('hoy-globo','Left',2.8,3.4,18),('hoy-drive','Right',2.8,2.55,22),('hoy-drive','Left',3.6,2.4,22),
       ('P1','Right',3.60,4.40,13.5),('P1','Left',2.80,4.40,13.5),
       ('P2','Right',3.70,3.50,15.0),('P2','Left',2.70,3.50,15.0),("P2-14.5",'Right',3.70,3.50,14.5),("P2-14.5",'Left',2.70,3.50,14.5),
       ('P3','Right',3.5,4.4,14.5),('P3','Left',2.9,4.4,14.5),
       ('control-miras-26nov','Right',3.6,3.6,18),('control-miras-26nov','Left',2.8,3.45,18)]
print('caso\tcuadro\tmira_x\tmira_y\tvel_h\taltura_en_T\tapice\tcontactos (t s, superficie, punto x/y/z, |v normal de entrada| m/s)')
for name,box,ax,ay,sp in cases:
    frm,vel=typed(box,ax,ay,sp); cs=fly(frm,vel,6)
    fr=cs[0]; p=fr[2]; v=fr[4]; t=5.47/v[2]; hT=p[1]+v[1]*t-4.905*t*t; apex=p[1]+max(0,v[1])**2/(2*9.81)
    vn=lambda c: abs(c[3][{'floor':1,'front':2,'back':2,'left':0,'right':0}[c[1]]])
    print('%s\t%s\t%.2f\t%.2f\t%.1f\t%.2f\t%.2f\t%s'%(name,box,ax,ay,sp,hT,apex,'; '.join('%.3f %s (%.2f,%.2f,%.2f) %.2f'%(c[0],c[1],c[2][0],c[2][1],c[2][2],vn(c)) for c in cs)))
