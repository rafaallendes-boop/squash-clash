#!/usr/bin/env python3
"""Desechable (SP-58, solo diagnostico). Reimplementacion en Python de P2-Analytic
(Assets/SquashClash/Core/Simulation/AnalyticBallSimulation.cs) y de ServePlanner.Typed,
para medir el saque globo sin Unity. No es codigo del producto ni se usa en el juego.
Diferencia conocida: Python usa double en todo; el C# guarda posicion y velocidad en float
(error esperado < 1 mm en la trayectoria de un saque)."""
import math, sys

G=9.81; R=0.020; HZ=120; MAXIMP=4; BT=0.1          # preset 207da8f2c636 + DynamicsManager
REST={'floor':.45,'front':.55,'side':.55,'back':.55}; FRIC={'floor':.3,'front':.2,'side':.2,'back':.2}
L=9.75; W=6.40; H=6.0; SHORT_FROM_BACK=4.26; BOX_INNER=1.60
NORMAL={'floor':(0,1,0),'front':(0,0,1),'back':(0,0,-1),'right':(1,0,0),'left':(-1,0,0)}
MAT={'floor':'floor','front':'front','back':'back','right':'side','left':'side'}

def box_position(box, from_inner=.7, behind_short=.3):
    x=BOX_INNER-from_inner; z=L-SHORT_FROM_BACK+behind_short
    return (x if box=='Right' else W-x, z)

def solve_center_to(frm, center, hs):
    dx=center[0]-frm[0]; dz=center[2]-frm[2]; dist=math.hypot(dx,dz); t=dist/hs
    return (dx/t, (center[1]-frm[1]+.5*G*t*t)/t, dz/t)

def typed(box, aimx, aimy, speed, hand=1.1, at=None):
    at=at or box_position(box); frm=(at[0],hand,at[1])
    center=(aimx,aimy,R)  # CenterForContact(FrontWall): +R en z
    return frm, solve_center_to(frm,center,speed)

def dot(a,b): return a[0]*b[0]+a[1]*b[1]+a[2]*b[2]

def fly(pos, vel, seconds=8.0):
    """Devuelve la lista de contactos no persistentes: (t, superficie, punto, v_entrada, v_salida)."""
    p=list(pos); v=list(vel); t=0.0; out=[]
    dt=1.0/HZ
    def supported(): return p[1]==R and v[1]==0
    for step in range(int(seconds*HZ)):
        remaining=dt; impacts=0
        while remaining>0:
            hits={}
            if not supported():
                h=p[1]-R; disc=v[1]*v[1]+2*G*h
                if disc>=0: hits['floor']=(v[1]+math.sqrt(disc))/G
            for s,cond,delta,comp in (('right',v[0]<0,R-p[0],v[0]),('left',v[0]>0,W-R-p[0],v[0]),
                                      ('front',v[2]<0,R-p[2],v[2]),('back',v[2]>0,L-R-p[2],v[2])):
                if cond and not supported(): hits[s]=delta/comp
            valid={}
            for s,ht in hits.items():
                if ht<0 or ht>remaining or math.isnan(ht): continue
                hp=(p[0]+v[0]*ht, p[1]+v[1]*ht-.5*G*ht*ht, p[2]+v[2]*ht); hv=(v[0],v[1]-G*ht,v[2])
                if dot(hv,NORMAL[s])>=0: continue
                if s!='floor' and not (0<=hp[1]<=H): continue
                valid[s]=ht
            if not valid:
                if supported():  # rodando: friccion del piso (solo lo necesario para el informe)
                    sp=math.hypot(v[0],v[2]); a=FRIC['floor']*G
                    if sp>0:
                        dur=min(remaining,sp/a); dist=sp*dur-.5*a*dur*dur; after=max(0,sp-a*remaining)
                        p=[p[0]+v[0]/sp*dist,R,p[2]+v[2]/sp*dist]; v=[v[0]/sp*after,0,v[2]/sp*after]
                else:
                    p=[p[0]+v[0]*remaining,p[1]+v[1]*remaining-.5*G*remaining**2,p[2]+v[2]*remaining]; v[1]-=G*remaining
                t+=remaining; break
            ht=min(valid.values())
            p=[p[0]+v[0]*ht,p[1]+v[1]*ht-.5*G*ht*ht,p[2]+v[2]*ht]; v[1]-=G*ht; t+=ht; remaining-=ht
            inc=tuple(v); outv=list(v); tang=list(v); fi=0.0; set_=[s for s,x in valid.items() if x<=ht+1e-6]
            for s in set_:
                n=NORMAL[s]
                if s=='floor':p[1]=R
                elif s=='front':p[2]=R
                elif s=='back':p[2]=L-R
                elif s=='right':p[0]=R
                elif s=='left':p[0]=W-R
                vn=dot(inc,n); refl=0 if -vn<BT else -REST[MAT[s]]*vn
                outv=[outv[i]+(refl-vn)*n[i] for i in range(3)]; tang=[tang[i]-vn*n[i] for i in range(3)]
                fi+=FRIC[MAT[s]]*(1+REST[MAT[s]])*-vn
            ts=math.sqrt(sum(x*x for x in tang))
            if ts>0: outv=[outv[i]-tang[i]*min(1,fi/ts) for i in range(3)]
            v=outv
            for s in set_:
                pt=list(p); n=NORMAL[s]; pt=[pt[i]-n[i]*R for i in range(3)]
                out.append((t,s,tuple(pt),inc,tuple(v)))
            impacts+=1
            if impacts>=MAXIMP: break
        floors=[c for c in out if c[1]=='floor']
        if len(floors)>=2: break
    return out

def trace(box, aimx, aimy, speed, **kw):
    frm,vel=typed(box,aimx,aimy,speed,**kw)
    return frm,vel,fly(frm,vel)

if __name__=='__main__':
    for box,ax,ay,sp in (('Right',3.55,3.5,18),('Left',2.8,3.4,18),('Right',3.6,3.6,18),('Left',2.8,3.45,18)):
        frm,vel,cs=trace(box,ax,ay,sp)
        print(box,ax,ay,sp,'from',frm,'vel',tuple(round(x,3) for x in vel))
        for c in cs: print('  t=%.3f %-5s pt=(%.3f,%.3f,%.3f) vin=(%.2f,%.2f,%.2f) vout=(%.2f,%.2f,%.2f)'%((c[0],c[1])+c[2]+c[3]+c[4]))
