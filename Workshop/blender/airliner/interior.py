"""Insides of the Meridian family. Flight deck in aircraft coordinates; cabin pieces in their own frames and placed by LAY. args: pv | bake"""
import sys,os,json,mathutils; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; import kit; from kit import *; from shape import *
start(); lin=lambda a,b,n:[float(v) for v in np.linspace(a,b,n)]; IN=-.10; MODE=sys.argv[sys.argv.index('--')+1]
def grid(g,P,id,flip=False,skip=None,sharp=35):
    bm=bmesh.new(); V=[[bm.verts.new(p) for p in r] for r in P]
    for i in range(len(V)-1):
        for j in range(len(V[0])-1):
            if skip and skip(i,j): continue
            f=[V[i][j],V[i][j+1],V[i+1][j+1],V[i+1][j]]
            if len({tuple(round(c,4) for c in v.co) for v in f})<3: continue
            bm.faces.new(f[::-1] if flip else f)
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS'); return add(g,bm,id,sharp)
# ---------------- lining: side walls by height, ceiling by angle
ZS=[FL,-.72,-.42,-.12,.275,.565,.76,1.0,1.2]; COL=[(1,z) for z in ZS]+[(0,u) for u in lin(0,1,11)[1:-1]]+[(-1,z) for z in ZS[::-1]]
def wp(y,c,d=IN):
    s,v=c
    if s: return SX(y,v,s,d)
    t,b,w=fus(y); cz,h=(t+b)/2,(t-b)/2+d; a=math.degrees(math.acos((1.2-cz)/h)); return O(y,a*(1-2*v),d)
tone=lambda f:(lambda c:'panel' if c.z<-.12 else 'cream' if c.z<1.0 else 'ceil')(f.calc_center_median())
def lining(g,ys,holes=(),y_=0,floor='carpet'):
    """holes: (y0,y1,z0,z1,side). y_ shifts the result, so a module can be kept at its own origin."""
    ys=sorted({*ys,*[round(v,4) for h in holes for v in h[:2]]},reverse=True)
    def skp(i,j):
        a,b=COL[j],COL[j+1]
        if a[0]==0 or a[0]!=b[0]: return False
        y,z=(ys[i]+ys[i+1])/2,(a[1]+b[1])/2; return any(h[4]==a[0] and h[0]<y<h[1] and h[2]<z<h[3] for h in holes)
    sh=lambda p:(p[0],p[1]-y_,p[2]); grid(g,[[sh(wp(y,c)) for c in COL] for y in ys],tone,skip=skp,flip=True)
    if floor: grid(g,[[sh((k*abs(wp(y,(1,FL))[0]),y,FL)) for k in lin(-1,1,5)] for y in ys],floor,flip=True)
    for y0,y1,z0,z1,s in holes:
        win=z1-z0<.5; m=[z for z in ZS if z0<=z<=z1]; e=[(y0,z) for z in m]+[(y1,z) for z in m[::-1]]; e.append(e[0]); dp=-.02 if win else -.045
        grid(g,[[sh(SX(y,z,s,IN)) for y,z in e],[sh(SX(y,z,s,dp)) for y,z in e]],'trim' if win else 'panel',flip=s>0)
        if not win: grid(g,[[sh(SX(y,z,s,IN)) for y,z in e],[sh(SX(y,z,s,dp)) for y,z in e]],'panel',flip=s<0)
        if win: q=[(y+(.022 if y<(y0+y1)/2 else -.022),z+(.022 if z<(z0+z1)/2 else -.022)) for y,z in e]; grid(g,[[sh(SX(y,z,s,IN-.012)) for y,z in [(a+(a-b)*.6,c+(c-d)*.6) for (a,c),(b,d) in zip(e,q)]],[sh(SX(y,z,s,IN+.004)) for y,z in e]],'trim',flip=s>0)
        else:
            zz=lin(z0,z1,7); grid(g,[[sh(SX(y,z,s,-.05)) for z in zz] for y in(y0,(y0+y1)/2,y1)],'door',flip=s<0); ym=(y0+y1)/2
            grid(g,[[sh(SX(y,z,s,-.056)) for z in(.10,.30)] for y in(ym-.07,ym+.07)],'glassin',flip=s<0); p=SX(ym,-.12,s,-.10); box(g,sh(p),(.05,.34,.05),'orange',.012); [box(g,sh(SX(ym+k*.14,-.12,s,-.075)),(.07,.05,.05),'metal',.008) for k in(1,-1)]
            p=SX(ym,-.62,s,-.13); box(g,sh(p),(.14,.66,.20),'panel',.03); [box(g,sh(SX(y,-.0,s,IN-.008)),(.03,.05,1.46),'orange',.006) for y in(y0-.03,y1+.03) if z1>.5 and abs(s)]
            box(g,sh(SX(ym,.86,s,IN-.02)),(.03,.42,.09),'exit',.006)
dr=lambda y,s:(y-.39,y+.39,-.72,.76,s)
win=lambda y,s:(y-.0875,y+.0875,.275,.565,s)
lining('LinW',lin(0,-.8,3),[win(y,s) for y in(-.2,-.6) for s in(1,-1)]); lining('LinP',lin(0,-.8,2)); lining('LinD',lin(0,-.8,2),[dr(-.4,s) for s in(1,-1)])
for g in('LinW','LinP','LinD'):
    for s in(1,-1): box(g,(s*.62,-.4,1.83),(.20,.8,.02),'lamp',open_=('+y','-y')); box(g,(s*.62,-.4,1.85),(.26,.8,.03),'trim',open_=('+y','-y'))
# tail cabin, -8 to -13.75, tapering
for g,w in(('TailW',1),('TailP',0)):
    lining(g,lin(-8,-13.75,9),[dr(-13.0,s) for s in(1,-1)]+[win(y,s) for y in WINT if w for s in(1,-1)],-8)
    zz=[FL+(fus(-13.75)[0]+IN-FL)*math.sin(math.pi/2*i/22) for i in range(23)]; hw=lambda z:abs(SX(-13.75,min(z,fus(-13.75)[0]+IN-.001),1,IN)[0])+.02; grid(g,[[(k*hw(z),-5.75,z) for k in lin(-1,1,5)] for z in zz],tone,flip=True); box(g,(0,-5.73,.0),(.62,.03,1.45),'door',.01); box(g,(0,-5.71,-.02),(.10,.03,.24),'orange',.01); box(g,(.0,-5.71,.86),(.42,.03,.09),'exit',.006)
    for s in(1,-1): box(g,(s*.55,-2.7,1.79),(.18,5.0,.02),'lamp',rot=('X',1.0))
# overhead bins, .8 long, both sides
for s in(1,-1):
    prof=[(1.05,1.42),(1.06,1.08),(1.16,.93),(1.62,.93),(1.74,1.05),(1.55,1.55)]; loft('Bins',[[(s*x,y,z) for x,z in prof] for y in(-.005,-.795)],lambda f:'cream' if f.calc_center_median().x*s<1.12 else 'trim',cap0=True,cap1=True,sharp=25); box('Bins',(s*1.05,-.4,1.12),(.02,.20,.035),'metal',.004); box('Bins',(s*1.38,-.4,.922),(.24,.30,.02),'black',.004); [box('Bins',(s*1.38+k*.07,-.4,.910),(.035,.035,.012),'lamp') for k in(-1,1)]
    box('Bins',(s*1.60,-.4,.915),(.10,.8,.02),'lamp',open_=('+y','-y'))
# ---------------- seats (occupant faces +y, floor at 0)
def seat(g,x,w,c,arm='black',leg=.0,hr='cream'):
    B=lambda a,s,id,b=.02,r=None:box(g,(x+a[0],a[1],a[2]),s,id,b,rot=r)
    B((0,.02,.245),(w,.40,.10),c,.03); B((0,-.20,.50),(w,.09,.50),c,.03,('X',9)); B((0,-.245,.79),(w*.66,.075,.17),hr,.025,('X',9)); B((0,-.262,.50),(w*.94,.02,.44),'black',.006,('X',9)); B((0,-.250,.37),(w*.8,.05,.12),'panel',.01,('X',9))
def scr(g,p,s,id,rx=0,rz=0): box(g,p,s,'black',.008,rot=('X',rx)) if not rz else box(g,p,s,'black',.008,rot=('Z',rz))
for k in(-1,1): seat('SeatEco',k*.21,.385,'seat')
for x in(-.415,0,.415): box('SeatEco',(x,.0,.40),(.045,.32,.035),'black',.01); box('SeatEco',(x,-.10,.30),(.03,.06,.20),'metal',.006)
for x in(-.25,.25): box('SeatEco',(x,.0,.10),(.04,.36,.20),'metal',.008)
for k in(-1,1): box('SeatEco',(k*.21,-.300,.585),(.235,.018,.145),'scrM',.006,rot=('X',9)); box('SeatEco',(k*.21,-.305,.43),(.31,.02,.12),'trim',.008,rot=('X',9))
seat('SeatBiz',0,.46,'seatb'); box('SeatBiz',(0,.31,.18),(.42,.20,.07),'seatb',.02); box('SeatBiz',(0,.0,.10),(.40,.44,.20),'panel',.02)
for s in(1,-1): box('SeatBiz',(s*.29,-.02,.30),(.09,.62,.58),'trim',.025); box('SeatBiz',(s*.29,.05,.60),(.07,.36,.03),'wood',.008)
box('SeatBiz',(0,-.335,.52),(.66,.06,1.02),'trim',.03); box('SeatBiz',(0,-.372,.74),(.36,.02,.22),'scrM',.008); box('SeatBiz',(0,-.375,.46),(.44,.03,.05),'wood',.008)
# crew seat used at every work place; turns with the work place
seat('SeatCrew',0,.42,'seatc',hr='seatc'); cyl('SeatCrew',(0,0,.0),(0,0,.20),.06,'metal',12); cyl('SeatCrew',(0,0,0),(0,0,.03),.17,'black',16)
for s in(1,-1): box('SeatCrew',(s*.235,.0,.40),(.05,.30,.035),'black',.012); box('SeatCrew',(s*.235,-.13,.32),(.03,.05,.15),'metal',.006)
[box('SeatCrew',(s*.09,-.15,.55),(.035,.02,.42),'orange',.004,rot=('X',9)) for s in(1,-1)]
# ---------------- cabin furniture (floor at 0)
def cab(g,c,s,id='cream',b=.02): return box(g,c,s,id,b)
cab('Galley',(0,0,.85),(.90,.62,1.70)); cab('Galley',(0,0,1.95),(.92,.60,.52),'trim')
for y,f in((.315,1),(-.315,-1)):
    for i in(-1,0,1):
        cab('Galley',(i*.29,y,.36),(.26,.015,.62),'shutter',.006); cab('Galley',(i*.29,y*1.03,.62),(.14,.02,.02),'metal',.004); cab('Galley',(i*.29,y,1.38),(.26,.015,.44),'shutter',.006)
    cab('Galley',(0,y,.92),(.84,.03,.36),'black',.01); cab('Galley',(0,y*1.05,.76),(.86,.10,.03),'metal',.008); [cab('Galley',(x,y*1.06,.90),(.16,.05,.22),'metal',.012) for x in(-.27,.0)]; cyl('Galley',(.27,y*1.08,.775),(.27,y*1.08,.90),.05,'orange',12)
cab('Lav',(0,0,.95),(.90,.78,1.90)); cab('Lav',(0,.395,.78),(.60,.02,1.44),'shutter',.008); cab('Lav',(.22,.41,.78),(.03,.03,.12),'metal',.004); cab('Lav',(0,.41,1.60),(.30,.02,.09),'exit',.006); cab('Lav',(-.455,0,.55),(.02,.62,.8),'panel',.008); cab('Lav',(.455,0,.55),(.02,.62,.8),'panel',.008); cab('Lav',(0,0,2.1),(.92,.76,.42),'trim')
for s in(1,-1): cab('Part',(s*1.42,0,.75),(.92,.05,1.50),'cream',.012); cab('Part',(s*1.42,0,.30),(.88,.062,.50),'panel',.012); cab('Part',(s*.965,0,.80),(.03,.07,1.60),'wood',.008)
cab('Table',(0,0,.42),(.62,.9,.045),'wood',.012); cab('Table',(0,0,.20),(.14,.5,.40),'metal',.012); cab('Table',(0,0,.448),(.42,.36,.012),'scrT',.003); [cyl('Table',(.24*k,.38*k,.44),(.32*k,.38*k,.52),.03,'orange',12) for k in(1,-1)]
for z in(.24,.92): cab('Bunk',(0,0,z),(.80,1.80,.12),'panel'); cab('Bunk',(0,0,z+.10),(.74,1.72,.10),'bunk',.03); cab('Bunk',(0,.66,z+.18),(.52,.26,.08),'cream',.03); cab('Bunk',(0,-.25,z+.165),(.76,1.0,.03),'blanket',.012)
[cab('Bunk',(-.38,y,.70),(.05,.05,1.40),'metal',.008) for y in(-.88,.88)]; cyl('Bunk',(-.39,-.6,1.15),(-.39,.6,1.15),.014,'orange',8)
# fuel tank on cradles, pipes
lathe('Tank',[(-1.10,.001),(-1.06,.24),(-.94,.44),(-.78,.55),(.78,.55),(.94,.44),(1.06,.24),(1.10,.001)],'tank',28,'Y',(0,0,.68)); 
for y in(-.6,.6): lathe('Tank',[(-.05,.553),(-.05,.572),(.05,.572),(.05,.553)],'orange',28,'Y',(0,y,.68)); cab('Tank',(0,y,.10),(.90,.12,.22),'panel',.01)
cyl('Tank',(-.48,-1.25,.12),(-.48,1.25,.12),.05,'metal',10); cyl('Tank',(-.48,0,.12),(-.40,0,.42),.04,'metal',10); cyl('Tank',(-.60,0,.20),(-.60,0,.24),.09,'orange',14); cyl('Tank',(-.52,0,.12),(-.60,0,.22),.02,'metal',8); cab('Tank',(-.56,.35,.72),(.03,.34,.24),'black',.01); cyl('Tank',(-.572,.27,.74),(-.59,.27,.74),.06,'gauge',18); cyl('Tank',(-.572,.43,.74),(-.59,.43,.74),.06,'gauge',18)
# equipment rack (front faces -x)
cab('Rack',(0,0,.85),(.60,1.10,1.70),'panel')
for i,(z,h) in enumerate(((.20,.24),(.50,.28),(.82,.28),(1.14,.28),(1.45,.24))):
    for k in(-1,1): y=k*.265; cab('Rack',(-.303,y,z),(.014,.50,h),'black' if (i+k)%4 else 'dash',.006); [cab('Rack',(-.315,y+q*.225,z),(.02,.015,h*.7),'metal',.003) for q in(1,-1)]; [cyl('Rack',(-.311,y-.13+.05*n,z+.03),(-.319,y-.13+.05*n,z+.03),.008,'led' if (n+i+k)%3 else 'ledo',6) for n in range(5)]
# console: one operator facing +y, seat at y=-.62. top screen is a prop or a painted one
def desk(g,w,P,id='dash',ed=True): loft(g,[[(-w,y,z) for y,z in P],[(w,y,z) for y,z in P]],id,cap0=True,cap1=True,sharp=25)
DP=[(.42,.02),(.06,.02),(-.10,.33),(-.12,.36),(-.10,.40),(.10,.44),(.21,.80),(.26,.86),(.42,.86)]
desk('Console',.54,DP); desk('Console',.52,[(-.118,.348),(-.135,.36),(-.128,.385),(-.105,.375)],'orange'); cab('Console',(0,.30,1.30),(1.06,.24,.30),'cream'); cab('Console',(0,.178,1.30),(.98,.012,.20),'scrB',.004); [cab('Console',(s*.52,.34,1.0),(.04,.10,.36),'metal',.006) for s in(1,-1)]
cab('Console',(0,-.02,.425),(.34,.13,.018),'keys',.004,) ; [cyl('Console',(.30,.0,.42),(.30,.0,.47),.035,'black',14)]; cyl('Console',(.38,.02,.42),(.38,.02,.45),.018,'orange',10)
cab('ConsoleScr',(0,.135,.63),(.46,.03,.36),'black',.01); OBJ['ConsoleScr'][-1].data.transform(Matrix.Translation((0,.135,.63))@Matrix.Rotation(math.radians(-16),4,'X')@Matrix.Translation((0,-.135,-.63))); cab('ConsoleScr',(0,.118,.63),(.42,.012,.32),'scrR',.004); OBJ['ConsoleScr'][-1].data.transform(Matrix.Translation((0,.135,.63))@Matrix.Rotation(math.radians(-16),4,'X')@Matrix.Translation((0,-.135,-.63)))
[cab('Console',(s*.40,.142,.63),(.20,.02,.30),'panel',.006) for s in(1,-1)]; [cyl('Console',(s*(.35+.09*(i%2)),.135,.54+.06*(i//2)),(s*(.35+.09*(i%2)),.115,.54+.06*(i//2)),.016,'led' if i%3 else 'ledo',8) for s in(1,-1) for i in range(6)]
# boom operator's desk: two places, one very wide picture. Faces +y like the console
desk('BoomDesk',1.02,DP); desk('BoomDesk',1.0,[(-.118,.348),(-.135,.36),(-.128,.385),(-.105,.375)],'orange'); cab('BoomDesk',(0,.36,1.27),(1.60,.14,.72),'black'); cab('BoomDesk',(0,.27,1.68),(1.70,.30,.10),'cream'); [cab('BoomDesk',(s*.92,.33,1.0),(.10,.20,1.3),'panel') for s in(1,-1)]
[cyl('BoomDesk',(x,-.0,.42),(x,-.02,.58),.022,'black',10) for x in(-.30,.70)]; [cyl('BoomDesk',(x,-.02,.57),(x,-.02,.62),.032,'orange',12) for x in(-.30,.70)]; cab('BoomDesk',(-.82,-.0,.43),(.22,.13,.018),'keys',.004)
SCR=dict(p=(0,.286,1.27),w=1.48,h=.62)
# folding benches along a wall (backs to +x)
for i in range(4): cab('Bench',(0,-.66+.44*i,.24),(.34,.40,.08),'seatc'); cab('Bench',(.17,-.66+.44*i,.52),(.07,.40,.46),'orange'); cab('Bench',(.0,-.66+.44*i,.11),(.03,.03,.20),'metal',.004)
# ================= flight deck and entry, aircraft coordinates
S_='Shell'; T='Trim'; C=[]; Y0,YS,YE,YF=12.0,13.62,15.22,17.72
lining(S_,lin(Y0,13.62,4),[dr(13.05,s) for s in(1,-1)])
an=lin(-140,140,43); ys=lin(13.62,YF,18); 
def lz(i,j): y=(ys[i]+ys[i+1])/2; return O(y,(an[j]+an[j+1])/2,IN)[2]<(FL if y<YE else FDK)-.10
grid(S_,[[O(y,a,IN) for a in an] for y in ys],lambda f:'panel' if f.calc_center_median().z<.42 else 'cream',skip=lz,flip=True)
sg=OBJ[S_][-1]
grid(S_,[[(k*abs(SX(y,FDK,1,IN)[0]),y,FDK) for k in lin(-1,1,5)] for y in lin(YE,YF,7)],'carpet')
grid(S_,[[(k*O(YF,90,IN)[0]*1.02,YF,z) for k in(-1,0,1)] for z in(FDK-.05,.3,.58)],'dash',flip=True); grid(S_,[[(k*O(YF,90,IN)[0]*1.02,YF,z) for k in(-1,0,1)] for z in(FDK-.05,.3,.58)],'dash')
# windscreen openings: cut the lining along planes from the pilots' eyes through the pane edges
W1=[(17.98,1.6),(17.42,50),(16.52,39),(16.86,1.6)]; W2=[(17.36,53.5),(15.72,70),(15.55,55),(16.46,42)]; Q_=Vector(EYE); lbm=bmesh.new(); lbm.from_mesh(sg.data)
def onl(p):
    p=Vector(p); a,b=0.,1.2
    for _ in range(40):
        m=(a+b)/2; q=Q_+(p-Q_)*m; t,bo,w=fus(q.y); cz,h=(t+bo)/2,(t-bo)/2
        if math.hypot(q.x/max(.01,w+IN),(q.z-cz)/max(.01,h+IN))<1: a=m
        else: b=m
    return Q_+(p-Q_)*a
for s in(1,-1):
    for W in(W1,W2):
        q=[Vector(O(y,s*a,.01)) for y,a in W]; mid=sum(q,Vector())/4; PL=[]
        for k in range(4): n=(q[k]-Q_).cross(q[(k+1)%4]-Q_).normalized(); PL.append(n if n.dot(mid-Q_)>0 else -n)
        ax=(mid-Q_).normalized(); near=lambda f:max((v.co-Q_).normalized().dot(ax) for v in f.verts)>.60
        for n in PL:
            fs=[f for f in lbm.faces if near(f)]; bmesh.ops.bisect_plane(lbm,geom=[*fs,*{e for f in fs for e in f.edges},*{v for f in fs for v in f.verts}],plane_co=Q_,plane_no=n,dist=1e-5)
        bmesh.ops.delete(lbm,geom=[f for f in lbm.faces if near(f) and all((f.calc_center_median()-Q_).dot(n)>0 for n in PL)],context='FACES')
        E=[q[k]+(q[(k+1)%4]-q[k])*t/6 for k in range(4) for t in range(6)]; E.append(E[0]); grid(T,[[tuple(onl(p)) for p in E],[tuple(p) for p in E]],'black',flip=s<0)
bmesh.ops.triangulate(lbm,faces=[f for f in lbm.faces if len(f.verts)>4]); lbm.to_mesh(sg.data); lbm.free()
# blocks either side of the steps: washroom left, wardrobe and galley right
for s in(1,-1):
    box(S_,(s*1.27,(YS+YE)/2,.55),(1.60,YE-YS,2.7),lambda f:'cream' if f.calc_center_median().z>-.12 else 'panel'); 
    box(T,(s*.93,YS-.012,-.02),(.66,.02,1.46),'shutter',.008); box(T,(s*.70,YS-.03,-.05),(.03,.03,.14),'metal',.004); box(T,(s*1.62,YS-.012,-.02),(.52,.02,1.46),'shutter',.008); box(T,(s*.93,YS-.02,.80),(.34,.02,.10),'exit',.006)
    box(T,(s*.93,YE+.012,.72),(.72,.02,1.1),'black',.01); [box(T,(s*(.70+.23*i),YE+.026,.42+.24*j),(.20,.012,.20),'panel',.005) for i in range(3) for j in range(4)]; [cyl(T,(s*(.70+.23*i)-.04+.04*k,YE+.030,.42+.24*j),(s*(.70+.23*i)-.04+.04*k,YE+.040,.42+.24*j),.011,'led' if (i+j+k)%3 else 'ledo',8) for i in range(3) for j in range(4) for k in range(3)]
    cyl(T,(s*.44,YS+.05,-.16),(s*.44,YE-.05,.62),.018,'orange',8); C.append(('c_block',(s*1.27,(YS+YE)/2,.55),(1.60,YE-YS-.02,2.7)))
box(S_,(0,(YS+YE)/2,1.78),(.95,YE-YS,.06),'ceil'); box(T,(0,(YS+YE)/2,1.74),(.30,1.2,.03),'lamp',.006)
for i in range(5): box(T,(0,YS+.32*(i+.5),FL+.16*(i+1)-.09),(.94,.33,.18),lambda f:'carpet' if f.normal.z>.9 else 'orange' if f.normal.y<-.9 else 'panel')
for s in(1,-1): box(T,(s*.62,12.8,fus(12.8)[0]-.32),(.20,1.5,.03),'lamp',.006)
SEAT=[]
def crew(x,y,yaw,fl,name):
    n0=len(OBJ[T]); 
    for o in OBJ['SeatCrew']: me=o.data.copy(); me.transform(Matrix.Translation((x,y,fl))@Matrix.Rotation(math.radians(yaw),4,'Z')); n=bpy.data.objects.new(T,me); bpy.context.collection.objects.link(n); OBJ[T].append(n)
    SEAT.append((name,x,y,yaw,fl)); C.extend([('c_seat',(x,y,fl+.14),(.42,.40,.28)),('c_seatBack',(x,y-.22*math.cos(math.radians(yaw)),fl+.5),(.40,.12,.56))])
PX,PY,UPS=.52,16.22,.15; crew(-PX,PY,0,FDK+UPS,'SeatPilot'); crew(PX,PY,0,FDK+UPS,'SeatCopilot'); crew(1.12,15.52,0,FDK,'SeatObserver'); [box(T,(q*PX,PY,FDK+UPS/2),(.46,.60,UPS),'panel',.02) for q in(1,-1)]
def extr(pts,X,id): 
    lim=lambda y,z:min(X,abs(SX(y,min(z,fus(y)[0]+IN-.02),1,IN)[0])+.01); loft(T,[[(s*lim(y,z),y,z) for y,z in pts] for s in(-1,1)],id,cap0=True,cap1=True,sharp=25)
o=11.0; zf=FDK; extr([(17.6,zf+.02),(o+6.20,zf+.10),(o+5.98,zf+.33),(o+5.88,zf+.66),(o+5.86,zf+.70),(o+5.96,zf+.74),(17.6,zf+.62)],1.35,'dash'); extr([(o+5.965,zf+.325),(o+5.94,zf+.375),(o+5.952,zf+.39),(o+5.982,zf+.345)],1.3,'orange'); extr([(o+5.80,zf+.705),(o+5.84,zf+.775),(o+6.12,zf+.75),(o+6.05,zf+.705)],1.02,'black'); C.append(('c_dash',(0,17.35,.38),(2.6,1.0,.78)))
box(T,(0,o+5.815,zf+.745),(.92,.05,.075),'dash',.008); [box('Led',(x,o+5.785,zf+.748),(.12,.012,.045),'scrN',.003) for x in(-.34,-.17,0,.17,.34)]
P=[(o+5.95,.02),(o+4.62,.02),(o+4.62,.38),(o+4.72,.436),(o+5.55,.50),(o+5.92,.62)]; loft(T,[[(-.215,y,z) for y,z in P],[(.215,y,z) for y,z in P]],'dash',cap0=True,cap1=True,sharp=25); C.append(('c_ped',(0,o+5.28,.27),(.43,1.30,.54))); box(T,(0,o+4.612,.37),(.42,.012,.03),'orange',.004); box(T,(0,o+5.68,.545),(.36,.28,.02),'black',.004,rot=('X',18))
for s in(1,-1): box(T,(s*1.22,16.2,.18),(.30,1.2,.36),'panel',.03); box(T,(s*1.20,16.2,.37),(.24,1.1,.03),'black',.01); cyl(T,(s*1.16,16.4,.38),(s*1.16,16.4,.46),.035,'orange' if s>0 else 'cream',14); C.append(('c_side',(s*1.22,16.2,.18),(.30,1.2,.38)))
place={}
def yoke(n,x):
    c=Vector((x,o+5.70,.50)); ax=Vector((0,-.94,.34)).normalized(); cyl(T,(x,o+5.98,.30),c,.03,'black',10); place[n]=[tuple(c),[*ax.to_track_quat('Z','Y')]]; box(n,(0,0,0),(.09,.08,.05),'black',.015); cyl(n,(0,0,.026),(0,0,.032),.022,'orange',14)
    for s in(1,-1): cyl(n,(0,0,0),(s*.13,0,0),.015,'metal',8); cyl(n,(s*.13,-.02,0),(s*.145,.10,0),.018,'black',10); cyl(n,(s*.145,.09,0),(s*.12,.125,0),.018,'black',10)
yoke('yokeL',-PX); yoke('yokeR',PX); place['throttle']=[(0,o+5.62,.50),[1,0,0,0]]
for i in range(2): x=(-.5+i)*.09; box('throttle',(x,0,.09),(.018,.024,.16),'metal',.004); box('throttle',(x,0,.175),(.075,.05,.04),'cream',.012); box('throttle',(x,-.01,.20),(.04,.03,.02),'orange',.005)
for s in(1,-1): [box(T,(s*PX+x,o+6.02,.10),(.09,.02,.14),'metal',.006,rot=('X',-30)) for x in(-.10,.10)]
UV={}
def btn(k,c,u,v,g=None): u,v=Vector(u).normalized(),Vector(v).normalized(); n=u.cross(v); g='btn_'+k; box(g,(0,0,0),(.082,.050,.018),'button',.006); place[g]=[tuple(c),[*Matrix((u,v,n)).transposed().to_quaternion()]]; UV[k]=[tuple(u),tuple(v)]
ROWS=(('gear','flaps','brake','light'),('engine','reverse','sas','trim'),('ramp','door','boom','radar'),('cabin','chime','spoil','exit'))
for r,row in enumerate(ROWS):
    for i,k in enumerate(row): y=o+5.33-r*.13; btn(k,((i-1.5)*.095,y,.436+.0771*(y-o-4.72)+.006),(1,0,0),(0,.997,.077))
# boom operator's buttons, in the desk's own frame
SW=(('boom2','lamp2','cabin2','chime2'),)
for r,row in enumerate(SW):
    for i,k in enumerate(row): btn(k,(.20+(i-1.5)*.098,.02,.434),(1,0,0),(0,.98,.196))
zt=1.27; box(T,(0,16.0,zt),(.9,.75,.08),'black',.02,rot=('X',-9)); [box(T,(x,y,zt-.048+(y-16.0)*-.158),(.13,.10,.012),'panel',.004) for x in(-.34,-.17,0,.17,.34) for y in(15.76,15.93,16.10,16.27)]; [cyl(T,(x,y,zt-.05+(y-16.0)*-.158),(x,y,zt-.074+(y-16.0)*-.158),.012,'led' if (i+j)%3 else 'ledo',8) for i,x in enumerate((-.37,-.31,-.20,-.14,.14,.20,.31,.37)) for j,y in enumerate((15.76,15.93,16.10,16.27))]
# ================= where everything stands. y is the piece's origin
FA=[]; LAY={}; COLS={}; SEATS={}
def new(n): LAY[n]=[]; COLS[n]=[]; SEATS[n]=[]
def at(n,g,x,y,yaw=0,z=FL): LAY[n].append((g,x,y,z,yaw))
def blk(n,x,y,sx,sy,sz,z=FL): COLS[n].append((x,y,z+sz/2,sx,sy,sz))
def sit(n,x,y,yaw=0,z=FL+.0): SEATS[n].append((x,y,z,yaw))
def shell(n,win,bins=()):
    for k in range(25):
        y=12-.8*k; d=k in(6,23); at(n,'LinD' if d else 'LinW' if win else 'LinP',0,y,0,0)
        if bins and not d and bins[0]>=y-.4>=bins[1]: at(n,'Bins',0,y,0,0)
def biz(n,xs,y,real=True): [(at(n,'SeatBiz',x,y),blk(n,x,y-.05,.66,.60,1.0),real and sit(n,x,y)) for x in xs]
def crewseat(n,x,y,yaw=0): at(n,'SeatCrew',x,y,yaw); blk(n,x,y,.42,.42,.55); sit(n,x,y,yaw)
new('AirCabin'); shell('AirCabin',1,(12,-8))
for y in(11.0,9.9,8.8): biz('AirCabin',(-1.42,-.34,.34,1.42),y)
for y in(8.22,6.32,-6.33): at('AirCabin','Part',0,y); [blk('AirCabin',s*1.42,y,.92,.08,1.5) for s in(1,-1)]
at('AirCabin','Galley',0,7.66); blk('AirCabin',0,7.66,.9,.62,2.3)
for i in range(15):
    y=5.65-.8*i
    for x in(-1.37,0,1.37): at('AirCabin','SeatEco',x,y); blk('AirCabin',x,y-.06,.84,.42,.9); (i in(0,1,2,3)) and [sit('AirCabin',x+k*.21,y) for k in(-1,1)]
at('AirCabin','Lav',0,-7.62); blk('AirCabin',0,-7.62,.9,.78,2.3)
new('AirTail'); at('AirTail','TailW',0,-8,0,0)
for i in range(4):
    y=-8.55-.8*i; k=.05*i+.02
    for x in(-1.35+k,0,1.35-k): at('AirTail','SeatEco',x,y); blk('AirTail',x,y-.06,.84,.42,.9); i==0 and [sit('AirTail',x+q*.21,y) for q in(-1,1)]
at('AirTail','Galley',0,-11.85); blk('AirTail',0,-11.85,.9,.62,2.3)
new('TankCabin'); shell('TankCabin',0)
for x in(-1.42,1.42): biz('TankCabin',(x,),11.1); biz('TankCabin',(x,),10.0); at('TankCabin','Bunk',x,8.35,0 if x>0 else 180); blk('TankCabin',x,8.35,.84,1.8,1.4)
at('TankCabin','Table',0,10.55); blk('TankCabin',0,10.55,.8,1.0,.5)
for y in(5.0,2.55,.10,-2.35,-4.8): [(at('TankCabin','Tank',s*1.18,y,0 if s>0 else 180),blk('TankCabin',s*1.2,y,1.1,2.3,1.3)) for s in(1,-1)]
at('TankCabin','Lav',-1.35,-7.62,-90); blk('TankCabin',-1.35,-7.62,.78,.8,2.3); at('TankCabin','Rack',1.52,-7.55); blk('TankCabin',1.5,-7.55,.6,.85,1.7)
new('TankTail'); at('TankTail','TailP',0,-8,0,0)
for s in(1,-1): at('TankTail','Bench',s*1.42,-9.3,0 if s>0 else 180); blk('TankTail',s*1.45,-9.3,.4,1.8,.8)
at('TankTail','Rack',-1.22,-11.2,180); blk('TankTail',-1.22,-11.2,.6,1.1,1.7); at('TankTail','BoomDesk',0,-13.25,180); blk('TankTail',0,-13.42,2.0,.55,1.9); [crewseat('TankTail',s*.5,-12.5,180) for s in(1,-1)]
new('WatchCabin'); shell('WatchCabin',0); PR=[]
for s in(-1,1):
    for i,y in enumerate((5.6,4.0,2.4,.8,-.8,-2.4)):
        at('WatchCabin','Console',s*1.22,y); blk('WatchCabin',s*1.22,y+.15,1.08,.55,.9); crewseat('WatchCabin',s*1.22,y-.55)
        if i<2: PR.append(('ELE_MFD_WALL_RDR' if i==0 else 'ELE_MFD',s*1.22,y+.105,FL+.63))
        else: at('WatchCabin','ConsoleScr',s*1.22,y)
    for y in(-4.1,-5.3): at('WatchCabin','Rack',s*1.45,y,0 if s>0 else 180); blk('WatchCabin',s*1.45,y,.62,1.1,1.7)
    at('WatchCabin','Rack',s*1.45,8.1,0 if s>0 else 180); blk('WatchCabin',s*1.45,8.1,.62,1.1,1.7)
at('WatchCabin','Table',0,10.3); blk('WatchCabin',0,10.3,.8,1.0,.5); biz('WatchCabin',(-1.42,1.42),10.4); biz('WatchCabin',(-1.42,1.42),11.4,False); at('WatchCabin','Galley',0,-7.6); blk('WatchCabin',0,-7.6,.9,.62,2.3)
new('WatchTail'); at('WatchTail','TailP',0,-8,0,0); biz('WatchTail',(-1.32,1.32),-8.9); biz('WatchTail',(-1.28,1.28),-10.0); at('WatchTail','Bunk',1.15,-11.4); blk('WatchTail',1.15,-11.4,.84,1.8,1.4); at('WatchTail','Lav',-1.05,-11.5,-90); blk('WatchTail',-1.05,-11.5,.8,.9,2.3); at('WatchTail','Table',0,-9.4); blk('WatchTail',0,-9.4,.8,1.0,.5)
json.dump(dict(place=place,uv=UV,seats=SEAT,col=C,lay=LAY,cols=COLS,sit=SEATS,props=PR,scr=SCR),open(H+'/interior.json','w'))
if MODE=='pv':
    for g,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [ob.select_set(True) for ob in l]; bpy.context.view_layer.objects.active=l[0]; len(l)>1 and bpy.ops.object.join(); l[0].name=g
    tri=lambda g:sum(len(p.vertices)-2 for p in bpy.data.objects[g].data.polygons); bpy.ops.wm.save_as_mainfile(filepath=H+'/interior_pv.blend'); print('PV',{g:tri(g) for g in OBJ if not g.startswith('btn')},{n:sum(tri(q[0]) for q in v) for n,v in LAY.items()}); sys.exit()
from fastbake import finish
bpy.context.scene.render.threads_mode='FIXED'; bpy.context.scene.render.threads=2
sm_={g:2.4 for g in place}; sm_.update({'SeatCrew':1.6,'SeatEco':1.7,'SeatBiz':1.5,'Console':1.4,'ConsoleScr':1.8,'Trim':1.6,'BoomDesk':2.3,'Led':8,'Tank':1.0,'TailW':.75,'TailP':.75,'Shell':.9})
finish('inter',4096,H,samples=10,ao=.4,bevel=.010,soft=2,away={g:(0,60*(i+1),0) for i,g in enumerate(g for g in OBJ if g not in('Shell','Trim'))},scale=sm_); print('BAKE done inter')
