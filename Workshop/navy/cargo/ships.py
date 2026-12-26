"""Every ship as one part: takes the pieces of assemble.py in ship coordinates (x right, y forward, z up, z=0 loaded waterline, y=0 amidships)."""
import math,numpy as np; from assemble import *
def eul(r): a,b,c=[math.radians(q) for q in r]; X=np.array([[1,0,0],[0,math.cos(a),-math.sin(a)],[0,math.sin(a),math.cos(a)]]); Y=np.array([[math.cos(b),0,math.sin(b)],[0,1,0],[-math.sin(b),0,math.cos(b)]]); Z=np.array([[math.cos(c),-math.sin(c),0],[math.sin(c),math.cos(c),0],[0,0,1]]); return Z@Y@X
MOVES=('propR','rudder','radarSpin'); GONE=('hook','rope','ore','hold0','hold1','lampsX'); POSE={'jib':(4,0,0)}; HIDE=dict(ShortF=('deck3',),ShortA=('deck3',),BayCF=('deck3',))
DROP=('Anchor',)                                                                     # the second, free one
def one(sh):
    "fixed pieces [(piece, 3x3, offset, lamp, group)], moving nodes {name:(pos, pieces)}, glass, solid boxes, place of the fire"
    F=FORMS[sh[0]]; fix=[]; mov={}; glass=[]
    def walk(n,R,t,g,key):
        if n.name in GONE or n.name in HIDE.get(key,()): return
        t=t+R@np.array(n.pos,float); R=R@eul(POSE.get(n.name,(0,0,0))); put=[(q[0],R@eul(q[2])@np.diag(q[3]),t+R@np.array(q[1],float),q[4]) for q in n.inst]
        if n.name in MOVES: mov[n.name]=(t,[(a,b,c-t,d) for a,b,c,d in put])
        else: fix.extend((*q,g) for q in put)
        if hasattr(n,'glass'): glass.append((n.glass,R,t,0))
        for k in n.kids: walk(k,R,t,g,key)
    for i,n in enumerate(F.names): walk(PARTS[n],np.eye(3),np.array((0,F.org[n],0.)),i,n)
    for key,p,at,nd,x,y,z in on(sh): walk(PARTS[p],np.eye(3),np.array((x,y,z),float),min(range(len(F.names)),key=lambda i:abs(F.org[F.names[i]]-y)),key)
    big=sh[0]!='S'; col=[]; bx=lambda n,x,y0,y1,z0,z1:col.append((n,[(a,b,c) for a in(-x,x) for b in(y0,y1) for c in(z0,z1)]))
    ys=[F.L/2-.1,F.L*.46,F.L*.40,F.L*.30,F.L*.1,-F.L*.1,-F.L*.3,-F.L*.42,-F.L/2]
    for a,b in zip(ys,ys[1:]): col.append(('hull',[(s*x,y,z) for y in(a,b) for x,z in F.half(y) for s in(1,-1)]))
    D=F.D
    if big: bx('house',8.5,HY-5.5,HY+5.5,D,D+10.4); bx('funnel',4.2,HY-11,HY-5.6,D,D+13); bx('bridge',6.,HY-3,HY+5,D+10.4,D+16)
    else: bx('house',5,-24.,-14.,D,D+5.5); col.append(('crane',[(-4.95+a,1+b,c) for a in(-1,1) for b in(-1.5,1.5) for c in(D,D+6)])); bx('boxes',1.,-8.4,10.4,D+1,D+3.4)
    for key,p,at,nd,x,y,z in on(sh):
        if p=='Bay': h=1.6+2.46*(3 if key in HIDE else 4); bx('stack',11.2,y-15,y+15,z,z+h)
        elif p=='ShortBay': bx('stack',8.7,y-6,y+6,z,z+7.8)
        elif p=='GasTank': col.append(('dome',[(9.4*math.cos(e)*math.cos(a),y+9.4*math.cos(e)*math.sin(a),z+7.6*math.sin(e)+(3 if e else 0)) for a in np.linspace(0,2*math.pi,13)[:-1] for e in(0,.5,1.,1.4)]))
        elif p=='TankDeck': bx('mani',9.6,y-2.8,y+2.8,z,z+1.6); bx('walk',2.4,y-15,y+15,z,z+2.3)
        elif p=='BulkHatch': bx('hatch',6.9,y-13.3,y+13.3,z,z+1.6)
        elif p=='HatchS': bx('hatch',4.2,y-11.5,y+11.5,z,z+1.3)
    return dict(fix=fix,mov=mov,glass=glass,col=col,fire=(0,HY-8.6,D+13) if big else (0,-20.,D+5))
if __name__=='__main__':
    for s in SHIPS: o=one(s); print(s,len(o['fix']),list(o['mov']),len(o['glass']),len(o['col']),o['fire'])
