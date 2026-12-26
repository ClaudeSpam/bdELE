"""Puts the pieces together: every part as a tree of nodes with placed pieces, colliders and marks. Local axes: x right, y forward, z up; origin = the part's origin. Used by the preview and by the exporter."""
import math,json,random; from plan import *
class N:
    def __init__(s,name,pos=(0,0,0)): s.name,s.pos,s.inst,s.kids,s.cols,s.caps,s.lights=name,pos,[],[],[],[],[]
    def I(s,g,x=0,y=0,z=0,rz=0,s_=1,rx=0,mat=0,ry=0): s.inst.append((g,(x,y,z),(rx,ry,rz),s_ if isinstance(s_,tuple) else (s_,)*3,mat)); return s
    def K(s,name,x=0,y=0,z=0): k=N(name,(x,y,z)); s.kids.append(k); return k
    def bx(s,n,x0,x1,y0,y1,z0,z1): s.cols.append((n,[(x,y,z) for x in(x0,x1) for y in(y0,y1) for z in(z0,z1)])); return s
    def cv(s,n,p): s.cols.append((n,[tuple(q) for q in p])); return s
lin=lambda a,b,n:[float(q) for q in np.linspace(a,b,n)]
PARTS={}
def along(n,F,o,ys,s,dz=0,inset=.12):
    "rail pieces along the deck edge between stations ys (forward to aft)"
    for a,b in zip(ys,ys[1:]):
        p,q=(s*(F.w(b)-inset),b,F.deck(b)),(s*(F.w(a)-inset),a,F.deck(a)); d=math.hypot(q[0]-p[0],q[1]-p[1]); n.I('Rail',p[0],p[1]-o,p[2]+dz,-math.degrees(math.atan2(q[0]-p[0],q[1]-p[1])),(1,d/2,1),rx=math.degrees(math.atan2(q[2]-p[2],d)))
    m=N('x'); n.cols+=[('rail',[(s*(F.w(y)-inset+k),y-o,F.deck(y)+z) for y in(a,b) for k in(-.03,.03) for z in(0,1.05)]) for a,b in zip(ys[::3],ys[3::3]+([ys[-1]] if (len(ys)-1)%3 else []))]
def hullpart(F,i):
    n=F.names[i]; o=F.org[n]; y1,y0=F.cuts[i],F.cuts[i+1]; r=N(n); r.I(n,0,-o,0); big=F.k!='S'; bow,stern=i==0,i==len(F.names)-1; hold=n in HOLD; k=F.B/11
    if hold:
        e=.5; H=[F.half(y) for y in(y0,y1)]; Y=(y0-o,y1-o)
        r.cv('bottom',[(s*x,y,z) for h,y in zip(H,Y) for x,z in h if z<=F.tank for s in(1,-1)]+[(s*F.side(y+o,F.tank),y,F.tank) for y in Y for s in(1,-1)])
        for s in(1,-1): r.cv('side',[(s*x,y,z) for h,y in zip(H,Y) for x,z in h if z>F.tank]+[(s*F.hw,y,z) for y in Y for z in(F.tank,F.D)]+[(s*F.side(y+o,F.tank),y,F.tank) for y in Y])
        for a,b in((Y[1]-e,Y[1]),(Y[0],Y[0]+e)): r.bx('end',-F.hw,F.hw,a,b,F.tank,F.D)
    else:
        Q=lin(y1-.02,y0,5 if bow else 4)
        for a,b in zip(Q,Q[1:]):
            for lo in(0,1): r.cv('hull',[(s*x,y-o,z) for y in(a,(a+b)/2,b) for x,z in F.half(y) for s in(1,-1) if (z>=-.01)==bool(lo) or len(set(q[1] for q in F.half(y) if q[1]<0))<2])
    for s in(1,-1): 
        ys=lin(y1-(.03*F.L if bow else 0),y0+(.15 if stern else 0),max(3,round((y1-y0)/(2.4 if not hold else 3)))); along(r,F,o,ys,s)
    if bow:
        d=lambda y:F.deck(y); a=y1-.085*F.L; r.I('ForeMast',0,y1-.075*F.L-o,d(y1-.075*F.L),0,.95 if big else .62); hm=9*(.95 if big else .62); r.kids.append(L:=N('lamps')); L.I('LampW',0,y1-.075*F.L-o,d(y1-.075*F.L)+hm+.15,mat=1)
        for s in(1,-1): r.I('Winch',s*2.3*k,a-o,d(a),90,k**.5); r.I('Boll',s*(F.w(a-2)-1),a-2-o,d(a-2),0,k**.5); r.I('Boll',s*(F.w(a-8*k)-1),a-8*k-o,d(a-8*k),0,k**.5)
        ah=y1-.10*F.L; zh=1.9*k+1.2
        for s in(1,-1): r.I('Hawse',s*(F.side(ah,zh)+.02),ah-o,zh,0,k)
        r.I('Anchor',-(F.side(ah,zh)+.28),ah-o,zh+.1,90,k*.9); A=r.K('anchor',F.side(ah,zh)+.28,ah-o,zh+.1); A.I('Anchor',0,0,0,90,k*.9); r.anchor=(F.side(ah,zh)+.28,ah-o,zh+.1)
    if stern:
        a=y0+.03*F.L; d=F.D
        for s in(1,-1): r.I('Boll',s*(F.w(a)-1.1),a-o,d,0,k**.5); r.I('Winch',s*2.6*k,a+1.2*k-o,d,90,k**.5)
        P=r.K('propR',0,y0+.052*F.L-o,-F.T*.60); P.I('Prop',0,0,0,0,F.T*.335); R=r.K('rudder',0,y0+.030*F.L-o,-F.T*.12); R.I('Rudder',0,0,0,0,(1.8*k,.034*F.L,F.T*.80)); r.shaft=P.pos; r.rud=(0,y0+.02*F.L-o,-F.T*.5)
        L=r.K('lamps'); L.I('LampW',0,y0+.25-o,d+1.1,mat=1,s_=.8)
        w=F.w(y0+.2)-.12; q=lin(-w,w,max(3,round(w)))
        for x0,x1 in zip(q,q[1:]): r.I('Rail',x0,y0+.15-o,d,-90,(1,(x1-x0)/2,1))
        r.bx('rail',-w,w,y0+.12-o,y0+.18-o,d,d+1.05)
        if big:                                                                     # orange lifeboat on its slide
            if F.k=='T': r.I('Ramp',0,y0+4.4-o,d+3.2,0,1,rx=-0+28); r.I('Boat',0,y0+4.2-o,d+3.2,180,.95,rx=0-28 if 0 else 0) if 0 else r.I('Boat',0,y0+4.4-o,d+3.35,180,.95,rx=-28)
        else: r.I('FunnelS',0,-24.4-o,d,0,1); r.bx('funnel',-1,1,-25.5-o,-23.3-o,d,d+4); r.I('Boat',3.7,-27-o,d+.5,0,.62); r.bx('boat',2.9,4.5,-29.3-o,-24.8-o,d,d+2.2); [r.I('Rail',s*5.86,-19+0-o,d+2.55,0,(1,1.5,1)) for s in(1,-1)]
    return r
for F in FORMS.values():
    for i,n in enumerate(F.names): PARTS[n]=hullpart(F,i)
def folds(r,hy,wx,z,len_):
    "four hatch panels: a folding pair at each end"
    sx,sy=wx/18.,len_/7.4
    for s,nm in((1,'F'),(-1,'A')):
        a=r.K('fold'+nm,0,s*hy,z); a.I('Panel',0,0,0,180 if s>0 else 0,(sx,sy,1)); a.bx('cover',-wx/2,wx/2,-s*len_ if s>0 else 0,0 if s>0 else len_,.02,.4); b=a.K('fold%s2'%nm,0,-s*len_,0); b.I('Panel',0,0,0,180 if s>0 else 0,(sx,sy,1)); b.bx('cover',-wx/2,wx/2,-s*len_ if s>0 else 0,0 if s>0 else len_,.02,.4)
def coaming(r,hx,hy,h=1.2,out=0):
    n=max(1,round(2*hy/8)); m=max(1,round(2*hx/8)); k=h/1.2
    for s in(1,-1):
        for i in range(n): r.I('Coam',s*hx,-hy+(i+.5)*2*hy/n,0,-90 if s>0 else 90,(2*hy/n/8,1,k))
        for i in range(m): r.I('Coam',-hx+(i+.5)*2*hx/m,s*hy,0,0 if s>0 else 180,(2*hx/m/8,1,k))
        r.bx('coam',s*hx-.1,s*hx+.25,-hy,hy,0,h); r.bx('coam',-hx,hx,s*hy-.12,s*hy+.25,0,h)
def tier(r,nm,z,nx,px,ny,py,seed,drop=0):
    t=r.K(nm,0,0,z); q=random.Random(seed); xs=[(i-(nx-1)/2)*px for i in range(nx)]; ys=[(i-(ny-1)/2)*py for i in range(ny)]
    for y in ys:
        for x in xs: t.I('Box%d'%q.choice((0,0,1,1,1,2,3,3,4,4)),x,y,0,0 if q.random()<.5 else 180)
    t.bx('tier',xs[0]-1.2,xs[-1]+1.2,ys[0]-3,ys[-1]+3,0,2.45); return t
r=PARTS['Bay']=N('Bay'); F=C; coaming(r,9.05,14.95); folds(r,14.95,18.4,1.2,7.45); [r.I('Post',s*11.2,y,0) for s in(1,-1) for y in(-15,-9,-3,3,9,15)]; [r.I('Guide',s*x,y,.0) for s in(1,-1) for x in(8.75,) for y in lin(-12.3,12.3,5)]
for i in range(BAY['hold']): tier(r,f'hold{i}',F.tank-F.D+.02+2.46*i,7,2.46,4,6.06,10+i)
for i in range(4): tier(r,f'deck{i}',1.66+2.46*i,9,2.5,5,6.06,30+i)
for s in(1,-1): r.bx('strip',-8.9,8.9,s*15.2,s*16,-.3,0)
r=PARTS['ShortBay']=N('ShortBay'); r.I('Strip',0,-5.4,0,0,(2.2,1,.28)); r.I('Strip',0,5.4,0,0,(2.2,1,.28)); r.I('Strip',0,0,0,0,(2.2,1,.28)); r.bx('base',-8.8,8.8,-5.9,5.9,0,.33)
for i in range(4): tier(r,f'deck{i}',.35+2.46*i,7,2.5,2,6.06,50+i)
def lid(r):                                                                         # red plating that closes the trough
    for i in range(2):
        for j in range(4): r.I('Plate',-4+8*i,-11.25+7.5*j,.03,0,(1.002,.94,1))
    r.bx('deck',-8,8,-14.6,14.6,-.3,.03)
r=PARTS['TankDeck']=N('TankDeck'); lid(r); [r.I('Pipes',-1.9,y,0) for y in(-10,0,10)]; [r.I('Walk',1.6,y,0) for y in(-10,0,10)]; r.bx('walk',.95,2.25,-15,15,2.2,2.34); r.bx('pipes',-3.7,-.1,-15,15,0,1); r.I('Manifold',0,0,0); r.bx('mani',-9.6,-3.8,-2.8,2.8,0,1.6); r.bx('mani',2.4,9.6,-2.8,2.8,0,1.6); [r.I('Vent',s*5.6,y,0) for s in(1,-1) for y in(-12,-6,6,12)]; r.I('Hose',5.2,3.8,0,-90); r.bx('hose',4.8,5.6,3.4,4.2,0,5.2)
r=PARTS['GasTank']=N('GasTank'); lid(r); r.I('Dome',0,0,0); r.cv('dome',[(9.55*math.cos(a),9.55*math.sin(a),z) for a in lin(0,2*math.pi,17)[:-1] for z in(0,3.1)]+[(9*math.cos(e)*math.cos(a),9*math.cos(e)*math.sin(a),3+7.6*math.sin(e)) for a in lin(0,2*math.pi,13)[:-1] for e in(.5,1.0,1.4)]); [r.I('Vent',s*6.5,y,0) for s in(1,-1) for y in(-13,12)]; [r.I('Pipes',-1.9,y,0,0,(1,.5,1)) for y in(-12.4,12.4)]
r=PARTS['BulkHatch']=N('BulkHatch')
for s in(1,-1):
    for j in range(4): r.I('Plate',s*7.35,-11.25+7.5*j,.03,0,(.17,.94,1))
    r.I('Plate',-3.4,s*14.0,.03,0,(.86,.2,1)); r.I('Plate',3.4,s*14.0,.03,0,(.86,.2,1)); r.bx('deck',s*6.6,s*8.0,-14.6,14.6,-.3,.03); r.bx('deck',-6.6,6.6,s*13.2,s*15,-.3,.03)
coaming(r,6.7,13.1,1.2); folds(r,13.1,13.6,1.2,6.53); o_=r.K('ore',0,0,T.tank-T.D+.1); o_.I('Ore',0,0,0,0,(1.27,1.17,1)); [r.I('Vent',s*7.4,y,.03,0,.7) for s in(1,-1) for y in(-14,13)]
r=PARTS['HatchS']=N('HatchS'); coaming(r,4.0,11.3,.9); folds(r,11.3,8.3,.9,5.62); o_=r.K('ore',0,0,S.tank-S.D+.05); o_.I('Ore',0,0,0,0,(.62,.90,.55))
r=PARTS['Container']=N('Container'); r.I('Box1',0,0,0,0,tuple(b/a for a,b in zip((2.4,6,2.45),(BOX[1],BOX[0],BOX[2])))); r.bx('box',-BOX[1]/2,BOX[1]/2,-BOX[0]/2,BOX[0]/2,0,BOX[2])
r=PARTS['House']=N('House'); r.I('House',0,0,0); r.bx('tower',-8.5,8.5,-5.5,5.5,0,10.44); r.bx('casing',-4.2,4.2,-11,-5.6,0,8.4); r.bx('funnel',-2.2,2.2,-10.6,-6.6,8.4,13.7)
for s in(1,-1): r.bx('wing',s*5.9,s*11.4,1,4,12.65,12.79); r.bx('rail',s*5.9,s*11.44,3.96,4.04,12.8,13.75); r.bx('rail',s*11.36,s*11.44,1,4,12.8,13.75); r.bx('rail',s*5.95,s*11.4,1.02,1.08,12.8,13.75)
r.caps.append(('ladder1',(6.6,-5.85,5.4),(0,1,0),.28,11.2,'Ladder')); L=r.K('lamps'); L.I('LampR',-11.55,2.5,13.4,mat=1); L.I('LampG',11.55,2.5,13.4,mat=1); [r.I('Flood',x,-5.7,8.7,180) for x in(-7,7)]; [r.I('Flood',x,5.7,9.7) for x in(-7,7)]
r=PARTS['Wheelhouse']=N('Wheelhouse'); r.I('Wheel',0,0,0); r.glass='WheelGlass'
CK=json.load(open('D:/KSP_Dev/navy/cargo/col_kit.json')); r.cols+=[(n,p) for n,p,_ in CK['Wheel']]; r.bx('mast',-.2,.2,-.8,-.4,5,9); L=r.K('lamps'); L.I('LampW',0,-.6,9.75,mat=1,s_=.8); L.I('LampR',-5.95,2.85,2.95,mat=1,s_=.7); L.I('LampG',5.95,2.85,2.95,mat=1,s_=.7); R=r.K('radarSpin',0,.5,7.6); R.I('Radar',0,0,0)
r.lights=[('holdLight0',(1.2,0,2.0)),('holdLight1',(-2.2,-.5,2.0)),('holdLight2',(0,1.4,4.4))]; r.caps+=[('airlockWingR',(5.15,1.4,3.45),(-1,0,0),.3,.8,'Airlock'),('airlockWingL',(-5.15,1.4,3.45),(1,0,0),.3,.8,'Airlock'),('airlockAft',(1.62,-4.95,.9),(0,1,0),.3,.8,'Airlock')]
SEATS=[('SeatHelm',(-1.1,2.2,2.55+.53),0,'Helm'),('SeatCaptain',(1.1,2.2,2.55+.53),0,'Captain'),('SeatMess1',(.35,1.45,.12+.43),-90,'Mess'),('SeatMess2',(2.05,.55,.12+.43),90,'Mess')]
r=PARTS['Crane']=N('Crane'); r.I('CraneBase',0,0,0); r.cv('base',[(.82*math.cos(a),.82*math.sin(a),z) for a in lin(0,2*math.pi,9)[:-1] for z in(0,3.9)]); s_=r.K('slew',0,0,4); s_.I('CraneTop',0,0,0); s_.bx('cab',-.95,1.8,-2.5,1.15,.1,2.1); j=s_.K('jib',0,1.05,1.05); j.I('Jib',0,0,0); j.kids.append(N('tip',(0,15,-.3))); h=r.K('hook',0,16,2); h.I('Hook',0,0,0); rp=r.K('rope',0,16,2); rp.I('Rope',0,0,0)
NODE={}                                                                             # stack nodes: part -> name -> (x,y,z, direction, size)
for F in FORMS.values():
    for i,n in enumerate(F.names):
        o=F.org[n]; d=NODE[n]={}; i and d.__setitem__('top',(0,F.cuts[i]-o,0,(0,1,0),8)); i<len(F.names)-1 and d.__setitem__('bottom',(0,F.cuts[i+1]-o,0,(0,-1,0),8))
for sh in SHIPS:
    F=FORMS[sh[0]]
    for key,p,at,nd,x,y,z in on(sh):
        if at in F.names: NODE[at][nd]=(x,y-F.org[at],z,(0,0,1),4)
        NODE.setdefault(p,{})['bottom']=(0,0,0,(0,0,-1),4)
NODE['House']['top']=(0,1,10.4,(0,0,1),4); NODE['Container']['bottom']=(0,0,0,(0,0,-1),1); NODE['Container']['top']=(0,0,BOX[2],(0,0,1),1); [NODE['HatchS'].__setitem__(f'box{i+1}',(0,6.6*(1-i),1.32,(0,0,1),1)) for i in range(3)]
if __name__=='__main__': print(len(PARTS),{k:sorted(v) for k,v in NODE.items()})
