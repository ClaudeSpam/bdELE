"""Inside of a submarine: three decks in one sealed shell. args: A|B [pv]"""
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/../ship']; from build import *; from slines import *; H=os.path.dirname(os.path.abspath(__file__))
K=sys.argv[sys.argv.index('--')+1]; PV='pv' in sys.argv; s=Sub(K); COL.clear(); k=s.R/4.6; Y=s.Y; L_,M_,U_=s.decks; TH=.15; B=K=='B'
F,C,HA,MS,TT,RX,E=[Y[q] for q in('F','C','H','M','T','X','E')]; hw=s.hw; SEATS=[]; PROPS=[]; LIGHTS=[]; MOV=[]; BEAC=[]   # MOV: (node, mesh, position, yaw)
top=lambda z:{L_:M_-TH,M_:U_-TH,U_:s.ceil}[z]; Rm='Rooms'
def arc(z0,z1,n=7): return [(hw(z),z) for z in lin(z0,z1,n)]
def liner(y1,y0,z0,z1,id='panel',ribs=True,band=True):
    """Curved side walls of a room, with frames."""
    P=arc(z0,z1); n=max(1,round((y1-y0)/2.4)); ys=lin(y1,y0,n+1)
    for q in(1,-1):
        grid(Rm,[[(q*x,y,z) for x,z in P] for y in ys],id,flip=q>0)
        for a,b in zip(ys,ys[1:]): col(Rm,'side',[(q*(x+o),y,z) for y in(a,b) for x,z in(P[0],P[3],P[-1]) for o in(0,.45)])
        if ribs:
            for y in ys[1:-1]:
                w=.07; grid(Rm,[[(q*(x-.10),y+w*e,z) for x,z in P] for e in(1,-1)],'frame',flip=q>0); [grid(Rm,[[(q*(x-.10),y+w*e,z) for x,z in P],[(q*x,y+w*e,z) for x,z in P]],'frame',flip=(q>0)==(e<0)) for e in(1,-1)]
def floor(y1,y0,z,holes=(),id='lino',under='ceil',colid=True):
    """Deck plate; its underside is the ceiling of the room below."""
    cuts=sorted({y0,y1,*[q for h in holes for q in(h[2]-.4,h[3]+.4)]}); w=max(hw(z),hw(z-TH))+.05
    for a,b in zip(cuts,cuts[1:]):
        if b-a<.02: continue
        hs=[h for h in holes if h[2]>a-.01 and h[3]<b+.01]
        if len(hs)<2: slab(Rm,[(-w,a),(w,a),(w,b),(-w,b)],z,TH,hs[0] if hs else None,id,under,colid=colid)
        else:
            hs=sorted(hs); m=(hs[0][1]+hs[1][0])/2; slab(Rm,[(-w,a),(m,a),(m,b),(-w,b)],z,TH,hs[0],id,under,colid=colid); slab(Rm,[(m,a),(w,a),(w,b),(m,b)],z,TH,hs[1],id,under,colid=colid)
def cap(y1,y0,z,id='ceil'):
    """Flat ceiling against the hull."""
    w=hw(z)+.02; grid(Rm,[[(x,y,z) for x in lin(-w,w,5)] for y in lin(y1,y0,max(2,round((y1-y0)/2.4)+1))],id); bxc(Rm,'roof',-w,w,y0,y1,z,z+.2)
def bulk(y,z,doors=(),z1=None,wide=1.0,high=1.62,t=.12,id='panel',lite=()):
    """Cross wall on one deck with watertight doors (x centres) and windows (x0,x1,z0,z1 above the deck)."""
    z1=z1 or top(z); RB=s.Ri+.2; w=math.sqrt(RB**2-min(max(0,z),z1)**2)-.001; lw=lambda x:max(z,-math.sqrt(max(0,RB**2-x*x))); X=sorted({-w,w,*[q for d in doors for q in(d-wide/2,d+wide/2)],*[q for l in lite for q in l[:2]],*[w*math.sin(t) for t in lin(-math.pi/2,math.pi/2,27)]}); X=[x for i,x in enumerate(X) if i==0 or x-X[i-1]>1e-3]
    h=lambda x:min(z1,math.sqrt(max(.01,RB**2-x*x)))
    for f,o in((False,t/2),(True,-t/2)):
        for a,b in zip(X,X[1:]):
            m=(a+b)/2; d=any(abs(m-q)<wide/2 for q in doors); l=[q for q in lite if q[0]<m<q[1]]; ha,hb=h(a),h(b)
            if max(ha,hb)<z+.02: continue
            if min(ha,hb)<=max(lw(a),lw(b)) and max(ha,hb)<=min(lw(a),lw(b)): continue
            zs=[(z,None)] if not d else [(z+high,None)]
            if l: zs=[(z,z+l[0][2]),(z+l[0][3],None)]
            for lo,hi in zs:
                if min(ha,hb)<=lo+1e-3 and hi is None and max(ha,hb)<=lo+1e-3: continue
                grid(Rm,[[(b,y+o,max(lo,lw(b))),(a,y+o,max(lo,lw(a)))],[(b,y+o,max(lo,hb) if hi is None else hi),(a,y+o,max(lo,ha) if hi is None else hi)]],id,flip=f)
    for d in doors:                                                           # orange rim, coaming, the door leaf swung back
        x0,x1=d-wide/2,d+wide/2; [box(Rm,(q,y,z+high/2),(.09,t+.14,high),'orange',.015) for q in(x0,x1)]; box(Rm,(d,y,z+high),(wide+.18,t+.14,.09),'orange',.015); grid(Rm,[[(x0,y+t/2+.05,z+.012),(x1,y+t/2+.05,z+.012)],[(x0,y-t/2-.05,z+.012),(x1,y-t/2-.05,z+.012)]],'tread',flip=True)
        q=1 if d<=0 else -1; MOV.append(('wdoor%d'%len([m for m in MOV if m[1]=='mDoor']),'mDoor',(x0-.03 if q>0 else x1+.03,y-t/2-.115,z),0 if q>0 else 180)); cyl(Rm,(MOV[-1][2][0],y-t/2-.115,z+.03),(MOV[-1][2][0],y-t/2-.115,z+high-.03),.028,'metal',8)
    for l in lite:
        c=[(l[0],z+l[2]),(l[1],z+l[2]),(l[1],z+l[3]),(l[0],z+l[3]),(l[0],z+l[2])]; grid(Rm,[[(a,y+t/2,b) for a,b in c],[(a,y-t/2,b) for a,b in c]],'dark'); grid(Rm+'Glass',[[(l[0],y,z+l[2]),(l[1],y,z+l[2])],[(l[0],y,z+l[3]),(l[1],y,z+l[3])]],'glass'); grid(Rm+'Glass',[[(l[0],y,z+l[2]),(l[1],y,z+l[2])],[(l[0],y,z+l[3]),(l[1],y,z+l[3])]],'glass',flip=True)
    e=[-w-.3,*[q for d in sorted(doors) for q in(d-wide/2,d+wide/2)],w+.3]
    for a,b in zip(e[::2],e[1::2]): bxc(Rm,'bulk',a,b,y-t/2,y+t/2,z,z1)
    for d in doors: bxc(Rm,'bulk',d-wide/2,d+wide/2,y-t/2,y+t/2,z+high,z1)
def lamps(y1,y0,z,xs=(0,),step=2.6,light=True,L=1.2):
    n=max(1,round((y1-y0)/step)); d=(y1-y0)/n
    for i in range(n):
        for x in xs: box(Rm,(x,y1-d*(i+.5),z-.03),(.26,L,.06),'lamp',.01)
    if light: BEAC.append((xs[-1]+.42,(y1+y0)/2,z))
    if light: m=max(1,round((y1-y0)/7)); [LIGHTS.append((0,y1-(y1-y0)*(i+.5)/m,z-.35,(y1-y0)/m)) for i in range(m)]
def chair(x,y,z,a,name=None,arms=True):
    R=Matrix.Translation((x,y,z))@Matrix.Rotation(math.radians(a),4,'Z'); p=lambda c,q,i,b=.02,rx=0:(lambda bm:(bmesh.ops.create_cube(bm,size=1),add(Rm,bm,i,xf=R@Matrix.Translation(c)@Matrix.Rotation(math.radians(rx),4,'X')@Matrix.Diagonal((*q,1)))))(bmesh.new())
    cyl(Rm,(x,y,z),(x,y,z+.32),.07,'dark',10); p((0,0,.37),(.54,.52,.10),'seat'); p((0,-.27,.72),(.50,.10,.66),'seat',rx=8)
    if arms: [p((q,.02,.56),(.07,.40,.05),'orange') for q in(-.29,.29)]
    col(Rm,'chair',[tuple(R@Vector(q)) for q in((i,j,h) for i in(-.27,.27) for j in(-.3,.27) for h in(0,.42))])
    if name: q=R@Vector((0,.02,.44)); SEATS.append((name,tuple(q),a))
def desk(x,y,z,a,name=None,kinds=('ELE_MFD','ELE_MFD_WALL_RDR'),seat=True):
    """Console with two live screens and a seat, facing +y before turning by a degrees."""
    R=Matrix.Translation((x,y,z))@Matrix.Rotation(math.radians(a),4,'Z'); q=lambda *p:tuple(R@Vector(p))
    for c,d,i,t in(((0,.02,.30),(1.16,.50,.60),'panel',0),((0,.20,.90),(1.16,.16,.70),'panel',-18),((0,-.12,.62),(1.14,.42,.05),'dark',12),((0,.14,1.34),(1.16,.34,.10),'frame',-10)): bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); add(Rm,bm,i,xf=R@Matrix.Translation(c)@Matrix.Rotation(math.radians(t),4,'X')@Matrix.Diagonal((*d,1)))
    for u in(-.28,.28): bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); add(Rm,bm,'screen',xf=R@Matrix.Translation((u,.105,.93))@Matrix.Rotation(math.radians(-18),4,'X')@Matrix.Diagonal((.48,.02,.42,1)))
    for i in range(7):
        bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); add(Rm,bm,('orange','green','red','white')[i%4],xf=R@Matrix.Translation((-.45+.15*i,-.17,.655))@Matrix.Rotation(math.radians(12),4,'X')@Matrix.Diagonal((.07,.06,.02,1)))
    col(Rm,'console',[q(i,j,h) for i in(-.58,.58) for j in(-.30,.30) for h in(0,1.1)])
    for u,n in zip((-.28,.28),kinds):
        if n: PROPS.append((n,q(u,.085,.95),-a,1.0,75))
    if seat: cx=R@Vector((0,-.80,0)); chair(cx.x,cx.y,z,a,name)
def wallscreen(x,y,z,w,h,n=None,a=0):
    box(Rm,(x,y,z),(w+.10,.07,h+.10),'dark',.015); box(Rm,(x,y-.04,z),(w,.02,h),'screen',.004)
    if n: PROPS.append((n,(x,y-.075,z),-a,2.1 if w>1 else 1.4,90))
def bunk3(x,y,z,q,L=1.7,n=2):
    """Bunks against the side; q=+1 starboard."""
    for i in range(n): h=.34+.78*i; box(Rm,(x,y,z+h),(.78,L,.12),'bunk',.03); box(Rm,(x,y+L*.38,z+h+.10),(.55,.30,.10),'cream',.03); box(Rm,(x-q*.40,y,z+h+.03),(.04,L,.20),'wood',.01)
    [box(Rm,(x-q*.40,y+o*L/2,z+.60),(.06,.06,1.2),'metal') for o in(1,-1)]; bxc(Rm,'bunk',x-.42,x+.42,y-L/2,y+L/2,z,z+1.25)
def pipes(y1,y0,z,xs,ids=('pipe','red','pipe','green')): [cyl(Rm,(x,y0+.07,z),(x,y1-.07,z),r,ids[i%4],10) for i,(x,r) in enumerate(xs)]
# ---------------- shell
back=E; decksY={L_:(F,TT if not B else MS),M_:(F,MS if B else RX),U_:(F,MS)}
midT=(MS,TT)                                                                  # B: missile hall between
SX=1.6*k; run=3.45*(1.17 if B else 1); sy1=C-1.05; sy0=sy1-run                # both flights side by side, going up towards the stern
UH=(-SX-.58,-SX+.58,sy0-.05,sy1-.55); MH=(SX-.58,SX+.58,sy0-.05,sy1-.55)
floor(F,HA,L_,under=None); floor(F,C,M_); floor(C,HA,M_,[MH]); floor(HA,MS,M_); floor(HA,MS,L_,under=None); floor(F,C,U_); floor(C,HA,U_,[UH]); floor(HA,MS,U_)
liner(F,MS,L_,M_-TH); liner(F,MS,M_,U_-TH); liner(F,MS,U_,s.ceil); cap(F,MS,s.ceil)
bulk(F,L_,z1=M_-TH); bulk(F,M_); bulk(F,U_)
stairs(Rm,-SX-.52,-SX+.52,sy1,M_,sy0,U_,n=12); stairs(Rm,SX-.52,SX+.52,sy1,L_,sy0,M_,n=12)
for (x0,x1,y0,y1),z in((UH,U_),(MH,M_)): rail(Rm,[(x0-.08,y0,z),(x0-.08,y1+.06,z),(x1+.08,y1+.06,z),(x1+.08,y0,z)],gap=1.1)
# ---------------- control room
bulk(C,M_,(0,)); lamps(F,C,U_-TH,(-1.1*k,1.1*k),2.4,L=.9); n=0
for q,nm in((-1,'SeatHelm'),(1,'SeatDive')): desk(q*.95,F-1.75,M_,0,nm,('ELE_MFD','ELE_MFD_WALL_CAM') if q<0 else ('ELE_MFD','ELE_MFD_WALL_RDR'))
for i,x in enumerate((-1.75*k,0,1.75*k)): wallscreen(x,F-.12,M_+1.42*(1.12 if B else 1),1.45*k,.80,('ELE_MFD_WALL_RDR','ELE_MFD_WALL_CAM','ELE_MFD_WALL_RDR')[i])
dx=hw(M_)-.72
for i in range(3):
    y=F-3.0-1.62*i; desk(-dx,y,M_,90,'SeatSonar%d'%(i+1) if i<2 else None,('ELE_MFD_WALL_RDR','ELE_MFD_WALL_RDR')); desk(dx,y,M_,-90,'SeatWeapon%d'%(i+1) if i<2 else None,('ELE_MFD','ELE_MFD_WALL_RDR'))
yc=F-4.35; box(Rm,(0,yc,M_+.09),(2.0,1.9,.18),'dark',.03); box(Rm,(0,yc,M_+.185),(1.9,1.8,.01),'tread'); bxc(Rm,'dais',-1,1,yc-.95,yc+.95,M_,M_+.18); col(Rm,'step',[(x,y,z) for x in(-1,1) for y,z in((yc-.95,M_+.18),(yc-1.35,M_),(yc-.95,M_))]); chair(0,yc-.1,M_+.18,0,'SeatCaptain'); rail(Rm,[(-1,yc+.9,M_+.18),(1,yc+.9,M_+.18)],h=.55,gap=1)
for q in(1,-1): box(Rm,(q*.62,yc+.2,M_+.70),(.30,.36,.05),'dark',.01); box(Rm,(q*.62,yc+.22,M_+.73),(.24,.28,.02),'screen'); cyl(Rm,(q*.62,yc+.2,M_+.18),(q*.62,yc+.2,M_+.68),.04,'metal',8)
yp=yc-2.35
for q in(1,-1):                                                               # periscopes
    x=q*.95; cyl(Rm,(x,yp,M_),(x,yp,U_-TH),.13,'metal',18); MOV.append(('scope%d'%(1 if q>0 else 2),'mScope',(x,yp,M_),0)); cyl(Rm,(x,yp,U_-TH-.10),(x,yp,U_-TH),.26,'frame',18); bxc(Rm,'scope',x-.18,x+.18,yp-.18,yp+.18,M_,U_-TH)
yt=(yp+C)/2-.15
if yp-C>2.6: cyl(Rm,(0,yt,M_),(0,yt,M_+.55),.40,'panel',18); cyl(Rm,(0,yt,M_+.55),(0,yt,M_+.63),.85,'dark',28); cyl(Rm,(0,yt,M_+.63),(0,yt,M_+.645),.78,'screen',28); bxc(Rm,'table',-.62,.62,yt-.62,yt+.62,M_,M_+.63); PLOT=(0,yt,M_+.645)
else: PLOT=None
if PLOT: MOV.append(('sweep1','mSweep',(0,yt,M_+.648),0))
for q,nm in((-1,'Helm'),(1,'Dive')): MOV.append(('yoke'+nm,'mYoke',(q*.95,F-1.75-.30,M_+.80),0))
cyl(Rm,(0,F-1.75,M_),(0,F-1.75,M_+.84),.05,'metal',10); box(Rm,(0,F-1.75,M_+1.0),(.70,.14,.36),'dark',.03); bxc(Rm,'dials',-.35,.35,F-1.85,F-1.65,M_,M_+1.18)
for q,nm in((-1,'Depth'),(1,'Speed')):
    x=q*.17; yf=F-1.75-.072; cyl(Rm,(x,yf,M_+1.0),(x,yf-.012,M_+1.0),.150,'white',28); cyl(Rm,(x,yf-.012,M_+1.0),(x,yf-.016,M_+1.0),.138,'black',28); MOV.append(('needle'+nm,'mNeedle',(x,yf-.024,M_+1.0),0))
    for j in range(11): a=math.radians(225-27*j); c,s_=math.cos(a),math.sin(a); bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); add(Rm,bm,'orange' if j>8 else 'white',xf=Matrix.Translation((x+.120*c,yf-.018,M_+1.0+.120*s_))@Matrix.Rotation(-a,4,'Y')@Matrix.Diagonal((.026,.004,.007,1)))
for q in(1,-1):                                                               # racks at the back wall
    for i in range(2): x=q*(1.35+.95*i)*min(1.25,k); box(Rm,(x,C+.36,M_+.78),(.86,.50,1.55),'cream',.02); [box(Rm,(x,C+.62,M_+.35+.28*j),(.76,.03,.20),('dark','screen','grey','screen')[j%4],.005) for j in range(5)]; bxc(Rm,'rack',x-.43,x+.43,C+.1,C+.62,M_,M_+1.55)
pipes(F,C,U_-TH-.09,[(q*(2.15*k+.13*i),.045) for q in(1,-1) for i in range(3)])
# ---------------- torpedo room
bulk(C,L_,(0,),z1=M_-TH); lamps(F,C,M_-TH,(0,),2.4); tr=.27*k; T=s.tubes()
tz=lambda z:L_+.78*min(1,k*.9)+(.95*k if z>0 else 0)*.78
for x,z in T:
    X=x*(1.02); zc=tz(z); lathe(Rm,[(F-.05,tr*1.5),(F-.55,tr*1.5),(F-.60,tr*1.32),(F-.60,tr*1.02)],'grey',26,'Y',(X,0,zc),flip=False); lathe(Rm,[(F-.60,tr*1.02),(F-.09,tr*1.02),(F-.09,.01)],'dark',26,'Y',(X,0,zc),flip=False); [box(Rm,(X+tr*1.42*math.cos(a),F-.56,zc+tr*1.42*math.sin(a)),(.10,.14,.10),'orange',.02) for a in lin(.4,6.68,7)[:-1]]
    n=len([m for m in MOV if m[0].startswith('breech')])+1; e=1 if x>0 else -1; MOV.append((f'breech{n}','mBreech'+'RL'[e<0],(X+e*tr*1.15,F-.63,zc),0))
bxc(Rm,'tubes',-1.25*k-tr*1.5,1.25*k+tr*1.5,F-.72,F,L_,M_-TH)
def torp(x,y,z,L=4.3): lathe(Rm,[(y+L/2,.02),(y+L/2-.10,tr*.55),(y+L/2-.45,tr*.86),(y+L/2-.8,tr*.88),(y-L/2+.7,tr*.88),(y-L/2+.15,tr*.45),(y-L/2+.10,.02)],lambda f:'orange' if f.calc_center_median()[0]>L/2-.85 and False else 'torp',18,'Y',(x,0,z)); cyl(Rm,(x,y+L/2-1.05,z),(x,y+L/2-.95,z),tr*.90,'orange',18)
rl=4.4; r0=F-1.75; nr=int((r0-C-1.0)//(rl+.25)) or 1
for i in range(nr):
    y=r0-rl/2-i*(rl+.25)
    for q in(1,-1):
        xs=[q*(1.35*k),q*(1.35*k+tr*2.25)] if True else []
        for h in(.42*k,1.06*k):
            for x in xs:
                if math.hypot(abs(x)+tr,L_+h-tr)<s.Ri-.12: MOV.append(('stow%d'%len([m for m in MOV if m[1]=='mTorp']),'mTorp',(x,y,L_+h),0))
        X0=q*(1.35*k-tr*1.15); X1=q*min(1.35*k+tr*3.4,hw(L_)-.05)
        for o in(-1.5,0,1.5): [box(Rm,((X0+X1)/2,y+o,L_+h),(abs(X1-X0),.14,.07),'frame',.01) for h in(.42*k-tr*1.02,1.06*k-tr*1.02)]; box(Rm,(X0,y+o,L_+.72*k),(.08,.14,1.44*k),'frame',.01)
        bxc(Rm,'racks',X0,X1,y-rl/2,y+rl/2,L_,L_+1.40*k)
box(Rm,(0,(F+C)/2,M_-TH-.14),(.16,F-C-1.2,.16),'orange',.02); box(Rm,(0,F-3.6,M_-TH-.34),(.5,.8,.24),'orange',.03)
# ---------------- crew deck above the control room
bulk(C,U_,(0,)); lamps(F,C,s.ceil,(0,),2.4); n=int((F-C-1.0)//1.95)
for i in range(n):
    y=F-1.15-1.95*i
    for q in(1,-1):
        x=q*(hw(U_+1.15)-.44); bunk3(x,y,U_,q); box(Rm,(q*(hw(U_)-.30),y-.98,U_+.72),(1.1,.07,1.44),'wood',.01); bxc(Rm,'part',q*(hw(U_)-.85),q*(hw(U_)),y-1.02,y-.94,U_,U_+1.44); box(Rm,(q*(abs(x)-.62),y+.55,U_+.18),(.40,.55,.34),'cream',.03)
# ---------------- stair hall: the way up on every deck
for z in(L_,M_,U_): bulk(HA,z,(0,),z1=top(z)); lamps(C,HA,top(z),(0,),3)
hy=HA+1.02; box(Rm,(0,hy,U_+.42),(2.3,1.0,.84),'panel',.02); box(Rm,(0,hy,U_+.845),(2.26,.96,.01),'tread'); bxc(Rm,'plat',-1.15,1.15,hy-.5,hy+.5,U_,U_+.84); [box(Rm,(0,hy+.5+.17*(5-i),U_+.14*(i+.5)),(1.0,.18,.14*1),'tread' if i%2 else 'dark',.004) for i in range(6)]; col(Rm,'stairs',[(x,y,z) for x in(-.5,.5) for y,z in((hy+1.45,U_),(hy+.5,U_+.84),(hy+.5,U_))])
ex=[('Bridge',(.62,hy,s.ceil-.02)),('Deck',(-.62,hy,s.ceil-.02))]
def hatch(x,y): cyl(Rm,(x,y,s.ceil-.10),(x,y,s.ceil+.0),.50,'orange',28); cyl(Rm,(x,y,s.ceil-.13),(x,y,s.ceil-.10),.41,'white',28); [box(Rm,(x+.30*math.cos(a),y+.30*math.sin(a),s.ceil-.15),(.09,.09,.05),'dark',.01) for a in lin(0,2*math.pi,7)[:-1]]; cyl(Rm,(x,y,s.ceil-.13),(x,y,s.ceil-.20),.12,'red',14)
hatch(.62,hy); hatch(-.62,hy)
for q in(1,-1): x=q*(hw(M_)-.42); box(Rm,(x,C-1.4,M_+.75),(.60,1.1,1.5),'cream',.02); bxc(Rm,'locker',x-.3,x+.3,C-1.95,C-.85,M_,M_+1.5); [box(Rm,(x-q*.305,C-1.4+o,M_+.8),(.015,.03,.24),'dark') for o in(-.06,.06)]; x=q*(hw(L_)-.35); [cyl(Rm,(x,HA+.8+.75*i,L_+.02),(x,HA+.8+.75*i,L_+1.15),.27,('green','pipe','red')[i%3],16) for i in range(4)]; bxc(Rm,'bottles',x-.3,x+.3,HA+.5,HA+3.35,L_,L_+1.15)
# ---------------- mess and galley on the main deck, wardroom above, stores below
Lm=HA-MS; lamps(HA,MS,U_-TH,(-1.2*k,1.2*k),2.6); lamps(HA,MS,s.ceil,(0,),2.6); lamps(HA,MS,M_-TH,(0,),2.6)
for i in range(max(2,int(Lm//2.2))):
    y=HA-1.35-2.05*i
    if y-1<MS: break
    for q in(1,-1):
        x=q*(hw(M_)*.55)
        if q>0 and i==0: continue
        box(Rm,(x,y,M_+.54),(1.7,.72,.05),'wood',.012); cyl(Rm,(x,y,M_),(x,y,M_+.52),.06,'metal',8); bxc(Rm,'table',x-.85,x+.85,y-.36,y+.36,M_,M_+.56); [box(Rm,(x,y+o,M_+.30),(1.7,.30,.09),'red',.02) or box(Rm,(x,y+o,M_+.13),(1.5,.08,.26),'dark') for o in(-.64,.64)]; [cyl(Rm,(x+o,y+.1,M_+.565),(x+o,y+.1,M_+.64),.045,'white',12) for o in(-.5,.1,.55)]
gx=hw(M_)-.45; gy=HA-1.3; box(Rm,(gx,gy,M_+.45),(.80,2.0,.90),'cream',.02); box(Rm,(gx-.02,gy,M_+.92),(.86,2.04,.04),'metal',.01); box(Rm,(gx+.02,gy,M_+1.55),(.55,2.0,.42),'cream',.02); [cyl(Rm,(gx-.05,gy+o,M_+.94),(gx-.05,gy+o,M_+.965),.15,'black',18) for o in(-.6,-.2)]; box(Rm,(gx-.05,gy+.5,M_+.95),(.45,.55,.02),'dark'); bxc(Rm,'galley',gx-.45,gx+.4,gy-1.02,gy+1.02,M_,M_+1.75)
box(Rm,(0,(HA+MS)/2,U_+.52),(1.0,min(3.6,Lm*.55),.06),'wood',.02); bxc(Rm,'table',-.5,.5,(HA+MS)/2-min(1.8,Lm*.275),(HA+MS)/2+min(1.8,Lm*.275),U_,U_+.55); [cyl(Rm,(0,(HA+MS)/2+o,U_),(0,(HA+MS)/2+o,U_+.5),.08,'metal',10) for o in(-1,1)]
for q in(1,-1):
    for o in(-1.0,0,1.0): chair(q*1.0,(HA+MS)/2+o*min(1,Lm/6.5),U_,90*q,arms=False)
    x=q*(hw(U_+1.0)-.34); box(Rm,(x,(HA+MS)/2,U_+.45),(.55,Lm*.6,.9),'wood',.02); bxc(Rm,'side',x-.28,x+.28,(HA+MS)/2-Lm*.3,(HA+MS)/2+Lm*.3,U_,U_+.9)
wallscreen(0,MS+.12,U_+1.25,1.3,.75,'ELE_MFD_WALL_CAM',180) if 0 else None
for q in(1,-1):
    x=q*(hw(L_)-.75); [box(Rm,(x+q*.05*(j%2),HA-1.0-1.05*j,L_+.42),(.95,.90,.84),('green','cream','orange')[j%3],.03) for j in range(int((Lm-1.0)//1.05))]; bxc(Rm,'crates',x-.5,x+.55,MS+.5,HA-.5,L_,L_+.85); pipes(HA,MS,M_-TH-.10,[(q*(1.2+.16*i),.055) for i in range(4)])
bulk(MS,U_); bulk(MS,L_,(0,) if B else (),z1=M_-TH)
# ---------------- missile hall
if B:
    bulk(MS,M_,(0,)); [None]; floor(MS,TT,L_,under=None); floor(MS,TT,M_); liner(MS,TT,L_,M_-TH); P0=M_; zc=6.05*s.R/6.2*.97; zc=min(5.55,s.Ri-.3); 
    liner(MS,TT,M_,zc); cap(MS,TT,zc); r=1.02; grid(Rm,[[(b,MS-.061,z) for b in(-hw(U_),hw(U_))] for z in(U_-TH,U_)],'panel'); 
    for i,(x,y) in enumerate(s.cells):
        for z0,z1 in((L_,M_-TH),(M_,zc)):
            cyl(Rm,(x,y,z0),(x,y,z1),r,'tube',32,caps=False); [cyl(Rm,(x,y,z0+h),(x,y,z0+h+.12),r+.05,'frame',32) for h in((.05,1.9) if z0==L_ else (.05,2.35,4.6))]; col(Rm,'tube',[(x+(r+.04)*math.cos(a),y+(r+.04)*math.sin(a),z) for a in lin(0,2*math.pi,13)[:-1] for z in(z0,z1)])
        q=1 if x>0 else -1; box(Rm,(x-q*(r+.06),y,M_+1.0),(.16,.55,.70),'cream',.02); box(Rm,(x-q*(r+.145),y,M_+1.12),(.02,.40,.26),'screen'); [box(Rm,(x-q*(r+.15),y+o,M_+.82),(.03,.08,.08),c,.01) for o,c in((-.14,'red'),(0,'green'),(.14,'orange'))]; box(Rm,(x-q*(r+.04),y,L_+.9),(.12,.5,.5),'dark',.02); cyl(Rm,(x-q*.6,y+.9,M_),(x-q*.6,y+.9,zc),.05,'red',8)
    lamps(MS,TT,zc,(0,),3.55,L=2.2); lamps(MS,TT,M_-TH,(0,),3.55,L=1.6); pipes(MS,TT,zc-.12,[(q*(.45+.16*i),.06) for q in(1,-1) for i in range(3)]); pipes(MS,TT,M_-TH-.10,[(q*(.5+.16*i),.055) for q in(1,-1) for i in range(3)])
    for i in range(7):                                                        # bunks between the tubes, by the hull
        y=s.cells[2*i][1]-1.775
        for q in(1,-1): x=q*(hw(M_+1.2)-.5); bunk3(x,y,M_,q,1.6); 
    bulk(TT,L_,z1=M_-TH); bulk(TT,M_,(0,),z1=zc); 
    grid(Rm,[[(-.9,TT+.07,M_+2.6),(.9,TT+.07,M_+2.6)],[(-.9,TT+.07,M_+3.1),(.9,TT+.07,M_+3.1)]],'orange') if 0 else None
# ---------------- past the reactor: a shielded passage with thick windows
if not B: bulk(MS,M_,(0,))
zr=U_-TH; floor(TT,RX,M_,under=None); xw=.95
for q in(1,-1):
    ys=lin(TT,RX,4); 
    for i,(a,b) in enumerate(zip(ys,ys[1:])):
        o=i==1; f=q>0
        for z0,z1 in(((M_,M_+.55),(M_+1.30,zr)) if o else ((M_,zr),)): grid(Rm,[[(q*xw,a,z0),(q*xw,b,z0)],[(q*xw,a,z1),(q*xw,b,z1)]],'cream',flip=q<0)
        if o:
            c=[(a,M_+.55),(b,M_+.55),(b,M_+1.30),(a,M_+1.30),(a,M_+.55)]; grid(Rm,[[(q*xw,y,z) for y,z in c],[(q*(xw+.45),y,z) for y,z in c]],'orange',flip=q<0); grid(Rm,[[(q*(xw+.45),a,M_+.55),(q*(xw+.45),b,M_+.55)],[(q*(xw+.45),a,M_+1.30),(q*(xw+.45),b,M_+1.30)]],'glow',flip=q<0)
            for d in(.12,): grid(Rm+'Glass',[[(q*(xw+d),a,M_+.55),(q*(xw+d),b,M_+.55)],[(q*(xw+d),a,M_+1.30),(q*(xw+d),b,M_+1.30)]],'glass',flip=q<0)
    bxc(Rm,'shield',q*xw,q*(xw+.6),RX,TT,M_,zr); [box(Rm,(q*(xw-.02),y,M_+.16),(.05,.9,.10),'orange',.01) for y in lin(TT-.6,RX+.6,3)]
grid(Rm,[[(x,y,zr) for x in(-xw,xw)] for y in lin(TT,RX,4)],'ceil'); bxc(Rm,'roof',-xw,xw,RX,TT,zr,zr+.2); lamps(TT,RX,zr,(0,),2.2); pipes(TT,RX,zr-.10,[(q*(.62+.14*i),.05) for q in(1,-1) for i in range(2)])
# ---------------- engine hall, full height, with a catwalk
ze=min(s.ceil,s.Ri-.3); liner(RX,E,L_,ze); cap(RX,E,ze); floor(RX,E,L_,under=None); bulk(E,L_,z1=ze); cw=1.25
bulk(RX,L_,z1=M_-TH); bulk(RX,M_,(0,),z1=ze); grid(Rm,[[(b,RX-.061,z) for b in(-hw(M_),hw(M_))] for z in(M_-TH,M_)],'panel') if 0 else None
yb=E+3.7*min(1.3,k); slab(Rm,[(-cw,yb),(cw,yb),(cw,RX),(-cw,RX)],M_,.10,None,'tread','dark'); w=hw(M_)+.05; slab(Rm,[(-w,E),(w,E),(w,yb),(-w,yb)],M_,.12,None,'lino','dark'); [rail(Rm,[(q*cw,RX-.05,M_),(q*cw,yb,M_)],gap=1.2) for q in(1,-1)]; [rail(Rm,[(q*cw,yb,M_),(q*(w-.15),yb,M_)],gap=1.2) for q in(1,-1)]
for q in(1,-1):                                                               # turbines and gearing either side
    xt=q*(cw+(hw(M_)-cw)*.5); y1,y0=RX-.5,yb+.35; rt=min(.95*k,(hw(M_)-cw)*.46); zt=L_+rt+.35; m=y1-y0
    lathe(Rm,[(y1,.25),(y1-.05,rt*.55),(y1-m*.18,rt*.62),(y1-m*.22,rt),(y1-m*.62,rt),(y1-m*.66,rt*.75),(y1-m*.66,rt*.2)],lambda f:'green',28,'Y',(xt,0,zt)); lathe(Rm,[(y1-m*.90,rt*.2),(y1-m*.90,rt*.75),(y0+.1,rt*.75),(y0,.2)],lambda f:'green',28,'Y',(xt,0,zt)); MOV.append(('rotor%d'%(1 if q>0 else 2),'mRotor',(xt,y1-m*.78,zt),0)); RT,RM=rt,m*.24; [cyl(Rm,(xt+rt*.72*math.cos(a),y1-m*.66,zt+rt*.72*math.sin(a)),(xt+rt*.72*math.cos(a),y1-m*.90,zt+rt*.72*math.sin(a)),.035,'orange',8) for a in lin(.3,6.583,7)[:-1]]; [cyl(Rm,(xt,y1-m*f,zt),(xt,y1-m*f-.10,zt),rt*1.07,'frame',28) for f in(.24,.40,.58)]; box(Rm,(xt,(y1+y0)/2,L_+.22),(rt*1.7,m,.44),'dark',.03); cyl(Rm,(xt,y1-m*.42,zt+rt*.8),(xt,y1-m*.42,ze*.72),.20*k,'pipe',16); cyl(Rm,(xt,y1-m*.42,ze*.72-.01),(xt*.8,RX-.1,ze*.72),.20*k,'pipe',16); bxc(Rm,'turbine',xt-rt,xt+rt,y0,y1,L_,zt+rt)
for i,x in enumerate((-1.75*k*.8,0,1.75*k*.8)): desk(x,E+.62,M_,180,('SeatEngine1',None,'SeatEngine2')[i],('ELE_MFD','ELE_MFD')) 
lamps(RX,E,ze,(-.8*k,.8*k),2.4)
# ---------------- pieces that move, each built round its own pivot
cyl('mDoor',(.53,-.03,.83),(.53,.03,.83),.01,'grey',6); box('mDoor',(.56,0,.83),(1.08,.055,1.56),'grey',.05); box('mDoor',(.56,0,.83),(.80,.075,1.24),'cream',.02)
for e in(1,-1): cyl('mDoor',(.56,e*.03,.90),(.56,e*.10,.90),.03,'metal',10); lathe('mDoor',[(e*.10,.17),(e*.125,.17),(e*.125,.14),(e*.10,.14),(e*.10,.17)],'orange',20,'Y',(.56,0,.90),flip=e<0); [box('mDoor',(.56,e*.112,.90),d,'orange',.004) for d in((.30,.02,.03),(.03,.02,.30))]
cyl('mScope',(0,0,.62),(0,0,1.22),.21,'dark',18); box('mScope',(0,-.24,.98),(.30,.22,.20),'dark',.03); [cyl('mScope',(o,-.33,.99),(o,-.40,.99),.05,'black',12) for o in(-.075,.075)]; [cyl('mScope',(o*.2,-.05,.82),(o*.48,-.05,.74),.028,'orange',10) for o in(1,-1)]
if PLOT: box('mSweep',(0,.37,0),(.02,.74,.006),'glow',.0); [box('mSweep',(.37*math.sin(a),.37*math.cos(a),-.001),(.012,.012,.004),'glow',.0) for a in(.1,.2,.3)]
cyl('mYoke',(0,.0,0),(0,.42,-.06),.028,'metal',10); box('mYoke',(0,0,0),(.13,.05,.09),'dark',.015); box('mYoke',(0,0,-.03),(.36,.035,.035),'dark',.01); [box('mYoke',(o*.18,-.005,.035),(.04,.045,.16),'orange',.012) for o in(1,-1)]
box('mNeedle',(.045,0,0),(.13,.006,.010),'orange',.0); cyl('mNeedle',(0,.004,0),(0,-.008,0),.016,'metal',12)
for e,g in((1,'mBreechR'),(-1,'mBreechL')):
    c=-e*tr*1.15; lathe(g,[(.03,.01),(.03,tr*1.06),(-.03,tr*1.0),(-.05,tr*.5),(-.05,.01)],'white',24,'Y',(c,0,0),flip=False); cyl(g,(c,-.05,0),(c,-.11,0),.07,'red',12); box(g,(c,-.08,0),(tr*1.3,.04,.05),'red',.01); cyl(g,(0,0,-.12),(0,0,.12),.035,'metal',10); box(g,(c*.35,-.01,0),(abs(c)*.7,.045,.14),'metal',.01)
def torpm(g,L=4.3): lathe(g,[(L/2,.02),(L/2-.10,tr*.55),(L/2-.45,tr*.86),(L/2-.8,tr*.88),(-L/2+.7,tr*.88),(-L/2+.15,tr*.45),(-L/2+.10,.02)],'torp',18,'Y'); cyl(g,(0,L/2-1.05,0),(0,L/2-.95,0),tr*.90,'orange',18)
torpm('mTorp')
cyl('mRotor',(0,RM/2,0),(0,-RM/2,0),RT*.20,'metal',16); [cyl('mRotor',(0,o*RM+.05,0),(0,o*RM-.05,0),RT*.30,'orange',18) for o in(-.3,0,.3)]
for j in range(12):
    a=j*math.pi/6
    for o in(-.15,.15): bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); add('mRotor',bm,'metal',xf=Matrix.Rotation(a,4,'Y')@Matrix.Translation((RT*.42,o*RM,0))@Matrix.Rotation(.6,4,'X')@Matrix.Diagonal((RT*.46,RM*.20,.02,1)))
lathe('mBeacon',[(0,.085),(-.02,.085),(-.02,.065),(-.11,.055),(-.14,.03),(-.14,.005)],'red',14,'Z',(0,0,0),flip=False); box('mBeacon',(0,.052,-.07),(.07,.03,.08),'lamp',.004)
for i,b in enumerate(BEAC): MOV.append((f'beacon{i}','mBeacon',b,0))
AW={g:(40+6*i,0,0) for i,g in enumerate(sorted({m[1] for m in MOV}))}
json.dump(dict(col=COL,seats=SEATS,props=PROPS,lights=LIGHTS,hatch=ex,plot=PLOT,mov=MOV),open(f'{H}/int_{K}.json','w')); print('SUB',K,{g:sum(len(o.data.polygons) for o in l) for g,l in OBJ.items()},'colliders',len(COL[Rm]),'seats',[q[0] for q in SEATS],'props',len(PROPS),'lights',len(LIGHTS))
if PV:
    for g,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]; len(l)>1 and bpy.ops.object.join(); l[0].name=g; l[0].location=AW.get(g,(0,0,0))
    bpy.ops.wm.save_as_mainfile(filepath=f'{H}/pv_int_{K}.blend'); sys.exit()
finish(('fast_' if 'fast' in sys.argv else '')+f'int_{K}',64 if 'fast' in sys.argv else 4096,H,soft=1 if "fast" in sys.argv else 2,samples=5,ao=.6,bevel=.015,island=.0004,away=AW)
