"""Same way-finding as DeckGear.cs, on the empty deck: does every machine, crew hand and towed jet get where it must go?"""
import math,heapq,sys; sys.path.insert(0,'.'); from plan import *; NX,NY,X0,Y0=27,90,-26,-106; bad=[]
near=lambda p:(min(max(round((p[0]-X0)/2),0),NX-1),min(max(round((p[1]-Y0)/2),0),NY-1)); cell=lambda c:(X0+2*c[0],Y0+2*c[1]); D=lambda a,b:math.hypot(a[0]-b[0],a[1]-b[1])
def free(p,w,f):
    if p[0]<eL(p[1])+f or p[0]>eR(p[1])-f or p[1]<-110+f or p[1]>72: return False
    return not any(b[0]-m<p[0]<b[1]+m and b[2]-m<p[1]<b[3]+m for i,b in enumerate(GBLOCK) for m in[w if i<2 else f])
def way(a,b,w,f):
    ok=lambda c:D(cell(c),a)<=4 or D(cell(c),b)<=3 or free(cell(c),w,f); s,e=near(a),near(b); C={s:0}; Q=[(0,s)]
    while Q:
        d,c=heapq.heappop(Q)
        if c==e: return d*2
        for dx in(-1,0,1):
            for dy in(-1,0,1):
                n=(c[0]+dx,c[1]+dy); k=d+math.hypot(dx,dy)
                if n!=c and 0<=n[0]<NX and 0<=n[1]<NY and ok(n) and k<C.get(n,1e9): C[n]=k; heapq.heappush(Q,(k,n))
H={g[0]:(g[2],g[3]) for g in GEARS}; mid=[((l[0]+l[1])/2,(l[2]+l[3])/2) for l in LIFT]; cats=[]
for (x0,y0),(x1,y1) in CAT: a=math.atan2(x1-x0,y1-y0); cats.append((x0-17*math.sin(a),y0-17*math.cos(a)))
pre=[(mid[0][0],mid[0][1]-14),(7,mid[1][1]),(7,mid[2][1])]
def t(n,a,b,w,f):
    r=way(a,b,w,f); print(f'{n}: {"%.0f m"%r if r is not None else "NO WAY"}'); r is None and bad.append(n)
for i,m in enumerate(mid): t(f'tractor to lift {i+1}',H['tug'],m,1.4,1.4); [t(f'jet lift {i+1} to catapult {k+1}',m,c,6.5,2.2) for k,c in enumerate(cats)]; t(f'jet from the wires to lift {i+1}',(-2,-55),pre[i],6.5,2.2)
for y in(-90,-60,-20,20,50): t(f'crane to a wreck at {y}',H['crane'],(0,y),2.4,2.4); t(f'fire truck to {y}',H['fire'],(9,y),1.5,1.5)
t('crane to the stern',(0,20),(8,-106),2.4,2.4); t('crane home',(8,-106),H['crane'],2.4,2.4)
for h in HANDS: t(f'hand {h[0]}{h[1]} to a jet',(h[2],h[3]),(5.6,36),.5,.5) if h[0] in('fuel','arms','wire') else None
print('ROUTES',bad or 'all good')
