"""Inside of the nose: flight deck upstairs, stairs, lobby with the crew door and the door to the hold. Nose coordinates (y=0 bulkhead)."""
import sys,os,json; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from kit import *; from shape import *; import mathutils
start(); S_='Shell'; T='Trim'; IN=-.14; Y0=.06; YF=7.25; LY=3.62; CEIL=2.35                 # lining offset, back wall, front end, lobby front wall
sx0,sx1,sy0,sy1=STAIR; dx0,dx1,dz0,dz1=DOORB; C=[]                                          # C: colliders (name, centre, size)
def grid(g,P,id,flip=False,skip=None,sharp=35):
    bm=bmesh.new(); V=[[bm.verts.new(p) for p in r] for r in P]
    for i in range(len(V)-1):
        for j in range(len(V[0])-1):
            if skip and skip(i,j): continue
            f=[V[i][j],V[i][j+1],V[i+1][j+1],V[i+1][j]]
            if len({tuple(round(c,4) for c in v.co) for v in f})<3: continue
            bm.faces.new(f[::-1] if flip else f)
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS'); return add(g,bm,id,sharp)
ys=list(np.linspace(Y0,YF,22)); an=list(np.linspace(-136,136,41))
def skp(i,j): y=(ys[i]+ys[i+1])/2; a=(an[j]+an[j+1])/2; return S(NS,y,a,IN)[2]<FD-.10
grid(S_,[[S(NS,y,a,IN) for a in an] for y in ys],lambda f:'panel' if FD<f.calc_center_median().z<.78 or f.calc_center_median().z<-1.1 else 'cream',flip=True,skip=skp)
# windows: the lining is sliced along planes that run from inside the cabin through each pane edge, then opened
Q_=Vector(VQ); lob=OBJ[S_][-1]; lbm=bmesh.new(); lbm.from_mesh(lob.data)
def onl(p):
    """Where the line from inside the cabin to p meets the lining."""
    p=Vector(p); a,b=0.,1.2
    for _ in range(40):
        m=(a+b)/2; q=Q_+(p-Q_)*m; t,bo,w=sect(NS,q.y); cz,h=(t+bo)/2,(t-bo)/2
        if math.hypot(q.x/(w+IN),(q.z-cz)/(h+IN))<1: a=m
        else: b=m
    return Q_+(p-Q_)*a
for s,q in panes(.05,.0):
    q=[Vector(p) for p in q]; mid=sum(q,Vector())/4; PL=[]
    for k in range(4):
        n=(q[k]-Q_).cross(q[(k+1)%4]-Q_).normalized(); PL.append(n if n.dot(mid-Q_)>0 else -n)
    ax=(mid-Q_).normalized(); near=lambda f:max((v.co-Q_).normalized().dot(ax) for v in f.verts)>.72
    for n in PL:
        fs=[f for f in lbm.faces if near(f)]; bmesh.ops.bisect_plane(lbm,geom=[*fs,*{e for f in fs for e in f.edges},*{v for f in fs for v in f.verts}],plane_co=Q_,plane_no=n,dist=1e-5)
    bmesh.ops.delete(lbm,geom=[f for f in lbm.faces if near(f) and all((f.calc_center_median()-Q_).dot(n)>0 for n in PL)],context='FACES')
    E=[q[k]+(q[(k+1)%4]-q[k])*t/6 for k in range(4) for t in range(6)]; E.append(E[0]); grid(T,[[tuple(onl(p)) for p in E],[tuple(p) for p in E]],'rubber',flip=s<0)
bmesh.ops.triangulate(lbm,faces=[f for f in lbm.faces if len(f.verts)>4]); lbm.to_mesh(lob.data); lbm.free()
def lw(y):
    W,c,ht,hb,p=body(y); return max(1.95,W*(1-((c-FL)/hb)**p)**(1/p)-.2)               # lobby wall: follows the outer skin at floor height
def plate(g,axis,at,us,vs,hole,id,flip):
    """Flat wall clipped to the round lining. axis 'y': (x,z) wall; 'z': floor made of (x,y)."""
    bm=bmesh.new(); us=sorted({*us,*hole[:2]}); vs=sorted({*vs,*hole[2:]})
    for a,b in zip(us,us[1:]):
        for c,d in zip(vs,vs[1:]):
            if hole[0]<=a and b<=hole[1] and hole[2]<=c and d<=hole[3]: continue
            q=[(a,c),(b,c),(b,d),(a,d)]
            if axis=='y':
                t,bo,w=sect(NS,at); cz,h=(t+bo)/2,(t-bo)/2; r=lambda p:math.hypot(p[0]/(w+IN+.05),(p[1]-cz)/(h+IN+.05)); q=[p if r(p)<=1 else (p[0]/r(p),cz+(p[1]-cz)/r(p)) for p in q]; pt=[(p[0],at,p[1]) for p in q]
            else:
                def lim(y): t,bo,w=sect(NS,y); cz,h=(t+bo)/2,(t-bo)/2; return (w+IN)*math.sqrt(max(0,1-((at-cz)/(h+IN))**2))
                pt=[(max(-lim(p[1]),min(lim(p[1]),p[0])),p[1],at) for p in q]
            if len({tuple(np.round(p,4)) for p in pt})<3: continue
            fv=[bm.verts.new(p) for p in pt]; bm.faces.new(fv[::-1] if flip else fv)
    return add(g,bm,id)
lin=lambda a,b,n:list(np.linspace(a,b,n))
up_=lambda f:'panel' if f.calc_center_median().z<-1.1 or .2<f.calc_center_median().z<.78 else 'cream'
plate(S_,'y',Y0,lin(-2.9,2.9,18),lin(FD-.12,2.9,12),(9,9,9,9),up_,True)
CZ=FD-.12; w0=lw(Y0); xs=sorted({*lin(-w0,w0,12),dx0,dx1}); zs=sorted({*lin(FL,CZ,6),dz1}); grid(S_,[[(x,Y0,q) for x in xs] for q in zs],up_,flip=True,skip=lambda i,j:dx0<=xs[j] and xs[j+1]<=dx1 and zs[i+1]<=dz1)
plate(S_,'z',FD,lin(-2.9,2.9,12),lin(Y0,6.6,14),(sx0,sx1,sy0,sy1),'carpet',False)
yl=sorted({*lin(Y0,LY,12),CREWD[0],CREWD[1],sy0,sy1}); ul=lin(-1,1,2)
grid(S_,[[(u*lw(y),y,FL) for u in lin(-1,1,9)] for y in yl],'tread')
grid(S_,[[(x,y,CZ) for x in(-lw(y),-1.2,0,sx0,sx1,lw(y))] for y in yl],'cream',flip=True,skip=lambda i,j:j==3 and sy0<=yl[i] and yl[i+1]<=sy1)
zl=sorted({*lin(FL,CZ,7),CREWD[3]})
for s in(1,-1): grid(S_,[[(s*lw(y),y,q) for q in zl] for y in yl],up_,flip=s<0,skip=lambda i,j:s<0 and CREWD[0]<=yl[i] and yl[i+1]<=CREWD[1] and zl[j+1]<=CREWD[3])
grid(S_,[[(x,LY,q) for x in lin(-lw(LY),lw(LY),6)] for q in lin(FL,CZ,5)],'panel')
e=[(sx0,sy0),(sx1,sy0),(sx1,sy1),(sx0,sy1),(sx0,sy0)]; grid(T,[[(x,y,FD) for x,y in e],[(x,y,FD-.12) for x,y in e]],'orange')
for a,b in(((dx0,dz0),(dx0,dz1)),((dx0,dz1),(dx1,dz1)),((dx1,dz1),(dx1,dz0)),((dx1,dz0),(dx0,dz0))): grid(T,[[(a[0],Y0,a[1]),(b[0],Y0,b[1])],[(a[0],-.03,a[1]),(b[0],-.03,b[1])]],'orange')
for x in(dx0-.04,dx1+.04): box(T,(x,Y0+.015,(dz0+dz1)/2),(.08,.03,dz1-dz0+.16),'orange',.008)
box(T,((dx0+dx1)/2,Y0+.015,dz1+.04),(dx1-dx0+.16,.03,.08),'orange',.008); box(T,((dx0+dx1)/2,Y0+.02,dz1+.20),(.62,.04,.14),'lamp',.01)
# --- stairs
N=9; run=(sy1-sy0)/N; rise=(FD-FL)/N
for i in range(N): box(T,((sx0+sx1)/2,sy0+(i+.5)*run,FL+(i+1)*rise-.025),(sx1-sx0-.06,run+.05,.05),lambda f:'tread' if f.normal.z>.9 else 'orange' if f.normal.y<-.9 else 'dash')
sl=math.degrees(math.atan2(FD-FL,sy1-sy0)); L=math.hypot(FD-FL,sy1-sy0)
for x in(sx0+.02,sx1-.02): box(T,(x,(sy0+sy1)/2,(FL+FD)/2-.08),(.04,L,.24),'panel',.008,rot=('X',sl)); cyl(T,(x,sy0+.1,FL+.72),(x,sy1,FD+.66),.018,'orange',8); [cyl(T,(x,sy0+(sy1-sy0)*k,FL+(FD-FL)*k),(x,sy0+(sy1-sy0)*k,FL+(FD-FL)*k+.66),.014,'metal',8) for k in(.12,.5,.9)]
xr=sx0-.05
for a,b in(((xr,sy0-.05),(xr,sy1)),((xr,sy0-.05),(sx1+.05,sy0-.05)),((sx1+.05,sy0-.05),(sx1+.05,sy1))):
    for z in(.36,.70): cyl(T,(*a,FD+z),(*b,FD+z),.018,'orange' if z>.5 else 'metal',8)
    d=Vector(b)-Vector(a); k=max(1,round(d.length/.95)); [cyl(T,(*(Vector(a)+d*i/k),FD),(*(Vector(a)+d*i/k),FD+.70),.016,'metal',8) for i in range(k+1)]
    c=(Vector(a)+Vector(b))/2; C.append(('c_rail',(c.x,c.y,FD+.38),(abs(d.x)+.04,abs(d.y)+.04,.76)))
# --- seats
SEAT=[]
def seat(x,y,yaw,fl,name,arms=True):
    k=[]; B=lambda *a,**q:k.append(box(T,*a,**q)); B((0,0,.10),(.28,.30,.20),'black',.02); B((0,.02,.235),(.38,.38,.09),'seat',.03); B((0,-.20,.50),(.38,.09,.52),'seat',.03,rot=('X',8)); B((0,-.235,.81),(.24,.07,.14),'seat',.025,rot=('X',8))
    for s in(1,-1):
        B((s*.20,0,.245),(.04,.38,.09),'orange',.015); B((s*.20,-.20,.48),(.035,.11,.48),'orange',.015,rot=('X',8))
        if arms: B((s*.235,.02,.40),(.05,.30,.035),'black',.012)
    M=Matrix.Translation((x,y,fl))@Matrix.Rotation(math.radians(yaw),4,'Z'); [o.data.transform(M) for o in k]; SEAT.append((name,x,y,yaw,fl)); q=Matrix.Rotation(math.radians(yaw),3,'Z')
    for n,c,s in(('c_seat',(0,0,.14),(.42,.38,.27)),('c_seatBack',(0,-.21,.5),(.40,.12,.56))): w=q@Vector(c); C.append((n,(x+w.x,y+w.y,fl+w.z),s if yaw%180==0 else(s[1],s[0],s[2])))
PX=.82; PY=5.25
UPS=.15; seat(-PX,PY,0,FD+UPS,'SeatPilot'); seat(PX,PY,0,FD+UPS,'SeatCopilot'); [box(T,(q*PX,PY,FD+UPS/2),(.5,.62,UPS),'panel',.02) for q in(1,-1)]; seat(-1.62,3.05,90,FD,'SeatLoad'); seat(1.35,4.42,0,FD,'SeatRelief',False)
# --- main panel: a wide desk under the windscreen
def extr(pts,x0,x1,id,g=T): loft(g,[[(x0,y,z) for y,z in pts],[(x1,y,z) for y,z in pts]],id,cap0=True,cap1=True,sharp=25)
z=lambda v:FD+v; D=[(6.75,z(.02)),(6.20,z(.10)),(5.98,z(.33)),(5.88,z(.66)),(5.86,z(.70)),(5.96,z(.74)),(6.95,z(.60))]; extr(D,-1.95,1.95,'dash'); extr([(5.965,z(.325)),(5.94,z(.375)),(5.952,z(.39)),(5.982,z(.345))],-1.93,1.93,'orange')
extr([(5.82,z(.705)),(5.86,z(.765)),(6.10,z(.76)),(6.05,z(.705))],-1.55,1.55,'black')                              # glare shield
for s in(1,-1): box(T,(s*1.98,5.35,z(.24)),(.34,1.5,.48),'panel',.03); box(T,(s*1.96,5.35,z(.49)),(.30,1.4,.03),'black',.01); cyl(T,(s*1.93,5.0,z(.50)),(s*1.93,5.0,z(.57)),.035,'orange' if s>0 else 'cream',14); C.append(('c_side',(s*1.98,5.35,z(.24)),(.34,1.5,.5)))
box(T,(0,6.65,z(.66)),(3.4,1.0,.05),'rubber',.01); C+=[('c_dash',(0,6.45,z(.38)),(4.4,1.1,.78))]
# pedestal between the pilots with the button block and throttles
P=[(5.95,z(.02)),(4.95,z(.02)),(4.95,z(.40)),(5.05,z(.46)),(5.55,z(.50)),(5.92,z(.62))]; extr(P,-.27,.27,'dash'); extr([(4.945,z(.36)),(4.935,z(.385)),(4.985,z(.42)),(5.0,z(.40))],-.26,.26,'orange'); C.append(('c_ped',(0,5.45,z(.27)),(.54,1.04,.54)))
box(T,(0,5.66,z(.545)),(.40,.30,.02),'black',.004,rot=('X',18))
place={}
def yoke(n,x):
    c=Vector((x,5.70,z(.50))); ax=Vector((0,-.94,.34)).normalized(); cyl(T,(x,5.98,z(.30)),c,.03,'black',10); place[n]=[tuple(c),[*ax.to_track_quat('Z','Y').to_quaternion()] if 0 else [*ax.to_track_quat('Z','Y')]]
    box(n,(0,0,.0),(.09,.08,.05),'black',.015); cyl(n,(0,0,.026),(0,0,.032),.022,'orange',14)
    for s in(1,-1): cyl(n,(0,0,0),(s*.13,.0,0),.015,'metal',8); cyl(n,(s*.13,-.02,0),(s*.145,.10,0),.018,'rubber',10); cyl(n,(s*.145,.09,0),(s*.12,.125,0),.018,'rubber',10)
yoke('yokeL',-PX); yoke('yokeR',PX)
c=(0,5.62,z(.50)); place['throttle']=[c,[1,0,0,0]]
for i in range(4): x=(-1.5+i)*.075; box('throttle',(x,0,.09),(.016,.022,.16),'metal',.004); box('throttle',(x,0,.175),(.05,.045,.035),'cream' if i in(1,2) else 'orange',.01)
for s in(1,-1):
    for x in(-.10,.10): box(T,(s*PX+x,6.02,z(.10)),(.09,.02,.14),'metal',.006,rot=('X',-30))
# buttons, own frames: u reading direction, v up
def btn(k,c,u,v): u,v=Vector(u).normalized(),Vector(v).normalized(); n=u.cross(v); g='btn_'+k; box(g,(0,0,0),(.082,.050,.018),'button',.006); place[g]=[tuple(c),[*Matrix((u,v,n)).transposed().to_quaternion()]]; UV[k]=[tuple(u),tuple(v)]
UV={}; PILOT=(('gear','flaps','brake','light'),('engine','reverse','sas','ramp')); LOAD=(('ramp2','latch','release','drop'),('hold','auto','bell','exit'))
for r,row in enumerate(PILOT):
    for i,k in enumerate(row): btn(k,((i-1.5)*.105,5.245-r*.095,z(.4945)-r*.0114),(1,0,0),(0,.993,.12))
# overhead panel
box(T,(0,5.15,z(1.95)),(1.1,.8,.10),'black',.02,rot=('X',-6)); [box(T,(x,y,z(1.888)+(y-5.15)*-.105),(.15,.10,.012),'panel',.004) for x in(-.4,-.2,0,.2,.4) for y in(4.92,5.10,5.28,5.46)]
[cyl(T,(x,y,z(1.885)+(y-5.15)*-.105),(x,y,z(1.862)+(y-5.15)*-.105),.012,'lamp' if (i+j)%3 else 'orange',8) for i,x in enumerate((-.43,-.37,-.23,-.17,.17,.23,.37,.43)) for j,y in enumerate((4.92,5.10,5.28,5.46))]
# --- loadmaster desk on the left wall (operator faces -x)
yc=3.05
def ext_y(pts,y0,y1,id): loft(T,[[(x,y0,zz) for x,zz in pts],[(x,y1,zz) for x,zz in pts]],id,cap0=True,cap1=True,sharp=25)
ext_y([(-2.66,z(.02)),(-2.30,z(.02)),(-2.06,z(.30)),(-2.03,z(.34)),(-2.05,z(.38)),(-2.20,z(.41)),(-2.28,z(.74)),(-2.34,z(.77)),(-2.66,z(.77))],yc-.72,yc+.72,'dash'); ext_y([(-2.032,z(.328)),(-2.018,z(.34)),(-2.028,z(.362)),(-2.042,z(.355))],yc-.70,yc+.70,'orange'); C.append(('c_load',(-2.40,yc,z(.4)),(.62,1.48,.8)))
for r,row in enumerate(LOAD):
    for i,k in enumerate(row): btn(k,(-2.112,yc+(r-.5)*-.62+(i-1.5)*.105*1,z(.4015)),(0,1,0),(-.98,0,.196))
box(T,(-2.36,yc,z(1.42)),(.34,1.40,.26),'cream',.02); box(T,(-2.185,yc,z(1.42)),(.012,1.28,.17),'shutter',.004); box(T,(-2.26,yc,z(1.275)),(.10,1.1,.02),'lamp',.006)
# --- crew rest behind: two bunks on the left wall, lockers and galley on the back wall
for zz in(.18,.92):
    box(T,(-2.18,1.20,z(zz)),(.86,1.75,.12),'panel',.02); box(T,(-2.18,1.20,z(zz+.10)),(.80,1.68,.10),'bunk',.03); box(T,(-2.18,1.86,z(zz+.18)),(.56,.26,.08),'cream',.03); box(T,(-2.17,.95,z(zz+.165)),(.82,1.0,.03),'blanket',.012); cyl(T,(-1.77,.40,z(zz+.24)),(-1.77,1.6,z(zz+.24)),.014,'orange',8)
for y in(.33,2.07): box(T,(-1.77,y,z(.62)),(.05,.05,1.24),'metal',.008)
C.append(('c_bunks',(-2.2,1.2,z(.6)),(.92,1.80,1.24)))
box(T,(-.30,.30,z(.75)),(1.5,.46,1.5),'cream',.02); [box(T,(-.80+.5*i,.537,z(zz)),(.46,.012,h),'shutter',.006) for i in range(3) for zz,h in((.38,.66),(1.24,.44))]; box(T,(-.30,.54,z(.86)),(1.44,.03,.22),'black',.01); [box(T,(-.62+.5*i,.55,z(zz)),(.02,.02,.12),'metal',.004) for i in range(3) for zz in(.42,1.2)]; C.append(('c_galley',(-.30,.30,z(.75)),(1.52,.50,1.5)))
cyl(T,(-.62,.555,z(.80)),(-.62,.555,z(.89)),.03,'orange',12); cyl(T,(-.45,.555,z(.80)),(-.45,.555,z(.89)),.03,'cream',12)
# electronics rack on the right wall
box(T,(2.40,2.35,z(.72)),(.46,1.9,1.4),'panel',.015); C.append(('c_rack',(2.42,2.35,z(.72)),(.50,1.9,1.44)))
for i,(zz,h) in enumerate(((.16,.18),(.40,.22),(.66,.22),(.92,.22),(1.18,.20))):
    for k in range(3): yy=1.75+.6*k; box(T,(2.163,yy,z(zz)),(.014,.56,h),'black' if (i+k)%2 else 'dash',.006); [box(T,(2.153,yy+q*.25,z(zz)),(.02,.015,h*.7),'metal',.003) for q in(1,-1)]; [cyl(T,(2.155,yy-.16+.05*n,z(zz)+.02),(2.147,yy-.16+.05*n,z(zz)+.02),.008,'lamp' if (n+i+k)%3 else 'orange',8) for n in range(4)]
# --- lobby: crew door, lockers under the stairs, extinguisher
y0,y1,z0,z1=CREWD
def sk(y,q,d):
    W,c,ht,hb,p=body(y); return -(W+d)*max(0,1-(abs(q-c)/(ht if q>c else hb))**p)**(1/p)
for (ya,za),(yb,zb),i in(((y0,z0),(y0,z1),'panel'),((y0,z1),(y1,z1),'cream'),((y1,z1),(y1,z0),'panel'),((y1,z0),(y0,z0),'tread')):
    e=[(ya+(yb-ya)*t,za+(zb-za)*t) for t in lin(0,1,9)]; grid(T,[[(-lw(a)+.012,a,b) for a,b in e],[(sk(a,max(b,z0+.02),-.03),a,b) for a,b in e]],i,flip=True)
grid(T,[[(sk(y,max(q,z0+.02),-.10),y,q) for q in lin(z0-.01,z1+.03,9)] for y in lin(y0-.03,y1+.03,6)],'shutter',flip=True); grid(T,[[(sk(y,q,-.12),y,q) for q in lin(-1.05,-.72,3)] for y in lin(y0+.25,y1-.25,3)],'orange',flip=True)
for q in(y0-.04,y1+.04): box(T,(-lw(q)+.015,q,(z0+z1)/2),(.03,.08,z1-z0+.1),'orange',.008)
box(T,(sk(y1-.14,-1.35,-.16),y1-.14,-1.35),(.05,.05,.22),'orange',.01); box(T,(-lw((y0+y1)/2)+.03,(y0+y1)/2,z1+.16),(.05,.6,.14),'lamp',.01)
box(T,(-.10,LY-.17,FL+.80),(1.3,.32,1.6),'cream',.02); [box(T,(-.52+.42*i,LY-.336,FL+.80),(.39,.012,1.46),'shutter',.006) for i in range(3)]; [box(T,(-.38+.42*i,LY-.35,FL+.85),(.02,.02,.16),'metal',.004) for i in range(3)]; C.append(('c_lock',(-.10,LY-.17,FL+.80),(1.32,.36,1.6)))
EX=-lw(1.3)+.08; cyl(T,(EX,1.2,FL+.40),(EX,1.2,FL+.72),.05,'orange',12); cyl(T,(EX,1.2,FL+.72),(EX,1.2,FL+.78),.022,'black',8)
box(T,(-1.5,Y0+.03,FL+1.0),(.9,.05,.5),'black',.01); box(T,(-1.5,Y0+.058,FL+1.0),(.84,.01,.44),'cream',.003)
for i in range(3): box(T,(2.55+.55*i,.32,FL+.80),(.52,.44,1.6),'cream',.02); box(T,(2.55+.55*i,.545,FL+.80),(.45,.012,1.44),'shutter',.006); box(T,(2.72+.55*i,.56,FL+.85),(.02,.02,.16),'metal',.004)
C.append(('c_lock2',(3.1,.32,FL+.80),(1.66,.46,1.6)))
for i in range(3): box(T,(-lw(.95)+.16,.55+.42*i,FL+.24),(.30,.36,.08),'seat',.02); box(T,(-lw(.95)+.05,.55+.42*i,FL+.52),(.07,.36,.44),'orange',.02)
for p in((-.5,1.7,FD-.125),(-1.2,.9,FD-.125),(-.6,2.9,FD-.125)): cyl(T,p,(p[0],p[1],p[2]-.03),.09,'lamp',16)
for y in(.95,2.3,3.7): t=sect(NS,y)[0]; box(T,(-.6,y,t-.30),(.16,.9,.05),'lamp',.01); box(T,(-.6,y,t-.25),(.26,1.0,.06),'panel',.01)
for s in(1,-1): cyl(T,(s*.55,4.1,z(2.0)),(s*.55,5.6,z(1.86)),.014,'metal',8)
json.dump(dict(place=place,uv=UV,seats=SEAT,col=C,pilot=PILOT,load=LOAD,Y0=Y0,LY=LY,YF=YF),open(H+'/cockpit.json','w'))
if 'pv' in sys.argv:
    for g,(c,q) in place.items():
        for ob in OBJ[g]: ob.data.transform(Matrix.Translation(c)@mathutils.Quaternion(q).to_matrix().to_4x4())
    for g,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]; len(l)>1 and bpy.ops.object.join(); l[0].name=g
    bpy.ops.wm.save_as_mainfile(filepath=H+'/cockpit.blend'); print('PV',{g:len(l[0].data.polygons) for g,l in OBJ.items()}); sys.exit()
for g,(c,q) in place.items():
    for ob in OBJ[g]: ob.data.transform(Matrix.Translation(c)@mathutils.Quaternion(q).to_matrix().to_4x4())
finish('cockpit',4096,H,samples=8,ao=.4,bevel=.010,scale={g:2.2 for g in place})
