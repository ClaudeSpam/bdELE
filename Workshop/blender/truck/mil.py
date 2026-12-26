# "Warhaul" 8x8 off-road tractor. Same cabin volume as the Longhaul, 0.2 m higher; hitch at the standard 1.06 m.
import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..'); from kit import *
start(); C='Cab'; AX=(1.50,.30,-1.25,-2.30); WR=.50; YB=-.1; ZF=1.18; FW=(0,-1.75,1.06); YE=-2.85
# --- faceted armoured cab
prof=[(1.12,1.95,.92),(1.24,2.05,.98),(1.74,2.07,.98),(1.78,2.05,.978),(2.42,1.84,.945),(2.48,1.83,.94),(2.78,1.73,.92),(2.90,1.58,.87),(2.92,1.45,.80)]
loft(C,[rrect(hw,YB,yf,.17,.06,z,k=1) for z,yf,hw in prof],'paint',cap0=True,cap1=True,sharp=12)
yf=lambda z:float(np.interp(z,[p[0] for p in prof],[p[1] for p in prof])); xw=lambda z:float(np.interp(z,[p[0] for p in prof],[p[2] for p in prof]))
def slab(pts,n,t,id,inset=.0):
    n=Vector(n); bm=bmesh.new(); P=[Vector(p) for p in pts]; c=sum(P,Vector())/len(P); a=[bm.verts.new(p-n*.02) for p in P]; b=[bm.verts.new(p+n*t+(c-p)*inset) for p in P]; bm.faces.new(b); m=len(a)
    for i in range(m): bm.faces.new([a[i],a[(i+1)%m],b[(i+1)%m],b[i]])
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); f=max(bm.faces,key=lambda f:f.calc_center_median().dot(n)); 
    if f.normal.dot(n)<0: bmesh.ops.reverse_faces(bm,faces=bm.faces)
    return add(C,bm,id,20)
fn=Vector((0,.64,.21)).normalized()
for s in(1,-1):
    F=lambda x,z:(s*x,yf(z),z); q=[F(.05,1.84),F(.79,1.84),F(.76,2.36),F(.05,2.36)]; slab(q,fn,.022,'dark',.03); q=[F(.10,1.89),F(.74,1.89),F(.715,2.31),F(.10,2.31)]; slab(q,fn,.034,'glass',.02)
    S=lambda y,z:(s*xw(z),y,z); sn=(s,0,.05)
    slab([S(.74,1.80),S(1.60,1.80),S(1.50,2.36),S(.74,2.36)],sn,.022,'dark',.03); slab([S(.80,1.86),S(1.52,1.86),S(1.44,2.30),S(.80,2.30)],sn,.034,'glass',.02)
    slab([S(.16,1.92),S(.54,1.92),S(.54,2.30),S(.16,2.30)],sn,.022,'dark',.03); slab([S(.21,1.97),S(.49,1.97),S(.49,2.25),S(.21,2.25)],sn,.034,'glass',.02)
    # armour plate on the door, hinges, handle
    slab([S(.74,1.27),S(1.64,1.27),S(1.64,1.70),S(.74,1.70)],sn,.028,'paint',.02); [box(C,(s*1.0,1.665,z),(.05,.07,.10),'dark',.012) for z in(1.36,1.60,2.05)]; box(C,(s*1.02,.86,1.62),(.03,.17,.045),'black',.01)
    # mirrors: tube frames
    for z in(1.98,2.34): cyl(C,(s*.94,1.76,z),(s*1.15,1.84,z),.014,'black',6)
    box(C,(s*1.14,1.84,2.16),(.17,.06,.44),'black',.02); box(C,(s*1.14,1.806,2.16),(.14,.012,.39),'chrome')
    # steps
    for z in(.62,.86): box(C,(s*.93,.90,z),(.16,.36,.03),'metal',.006)
    for y in(.73,1.07): box(C,(s*.95,y,.86),(.03,.03,.54),'dark',.006)
    # headlights in steel cages, indicators
    box(C,(s*.71,2.07,1.36),(.30,.10,.28),'dark',.02); cyl('LampF',(s*.71,2.10,1.36),(s*.71,2.135,1.36),.10,'light',16); [box(C,(s*.71+dx,2.165,1.36),(.016,.02,.28),'black') for dx in(-.10,0,.10)]; [box(C,(s*.71,2.165,1.36+dz),(.30,.02,.016),'black') for dz in(-.13,0,.13)]
    box(C,(s*.71,2.07,1.60),(.22,.06,.07),'orange',.012)
    # angular fenders over both front axles
    for a in AX[:2]:
        g=[(.60,-.02),(.42,.40),(.24,.575),(-.24,.575),(-.42,.40),(-.60,-.02)]; ring=lambda x,k=1,d=0:[(s*x,a+y*k,WR+z+d) for y,z in g]
        loft(C,[ring(1.02),ring(.58)],'paint',closed=False,flip=s<0,sharp=12); loft(C,[ring(.58,.95,-.02),ring(1.02,.95,-.02),ring(1.02)],'dark',closed=False,flip=s<0,sharp=12)
    # between the axles: lockers right, jerrycans left; frame rails; springs and shock absorbers
    box(C,(s*.74,-.475,.78),(.42,.40,.40),'paint',.02); box(C,(s*.955,-.475,.78),(.012,.32,.32),'dark',.004)
    if s<0:
        for dy in(-.13,.13): box(C,(-.76,-.475+dy,1.12),(.32,.17,.32),'olive2',.03); cyl(C,(-.68,-.475+dy,1.27),(-.68,-.475+dy,1.31),.03,'dark',8)
    else: box(C,(.76,-.475,1.06),(.34,.36,.14),'olive2',.03)
    box(C,(s*.33,(1.9+YE)/2,.89),(.10,1.9-YE,.19),'dark',.01)
    for a in AX:
        box(C,(s*.47,a,.68),(.10,.62,.05),'metal',.01); box(C,(s*.47,a,.735),(.09,.40,.05),'dark',.01); cyl(C,(s*.52,a+.16,.52),(s*.44,a+.10,.92),.035,'orange',10); cyl(C,(s*.44,a-.18,.92),(s*.50,a-.18,.55),.028,'dark',8)
    # tail lamps and mud flaps
    box(C,(s*.66,YE+.02,.92),(.34,.05,.15),'dark',.012); box('LampR',(s*.74,YE-.01,.92),(.13,.012,.09),'red'); box(C,(s*.59,YE-.01,.92),(.08,.012,.09),'orange'); box(C,(s*.80,YE+.03,.58),(.34,.018,.44),'black',.003)
    # tow hooks and lifting eyes
    box(C,(s*.52,2.20,.86),(.07,.14,.12),'orange',.02); cyl(C,(s*.72,1.52,2.86),(s*.72,1.52,2.95),.03,'metal',8)
# --- front: heavy angled bumper, winch, slatted grille
bm=bmesh.new(); pr=[(2.02,.62),(2.17,.74),(2.17,.96),(2.05,1.04),(1.92,1.04),(1.92,.62)]; w=lambda y:.99 if y<2.1 else .86; L=[bm.verts.new((-w(y),y,z)) for y,z in pr]; R=[bm.verts.new((w(y),y,z)) for y,z in pr]; bm.faces.new(L); bm.faces.new(R)
for i in range(6): bm.faces.new([L[i],L[(i+1)%6],R[(i+1)%6],R[i]])
bmesh.ops.recalc_face_normals(bm,faces=bm.faces); add(C,bm,'paint',12)
box(C,(0,2.17,.85),(.62,.06,.17),'black',.01); cyl(C,(-.24,2.19,.85),(.24,2.19,.85),.055,'metal',14); box(C,(0,2.225,.85),(.10,.03,.08),'orange',.01)
box(C,(0,2.06,1.40),(1.02,.06,.44),'black',.01); [box(C,(x,2.098,1.40),(.045,.05,.42),'paint',.008) for x in np.linspace(-.44,.44,9)]; box(C,(0,2.09,1.65),(1.06,.05,.05),'dark',.01); box(C,(0,2.09,1.16),(1.06,.05,.05),'dark',.01)
for x in(-.42,.42): box(C,(x,2.055,1.875),(.42,.02,.02),'black',rot=('Y',-10))
# --- roof: hatch, light bar, rack, aerials
cyl(C,(-.42,.72,2.91),(-.42,.72,2.96),.30,'dark',20); cyl(C,(-.42,.72,2.95),(-.42,.72,2.985),.26,'paint',20); box(C,(-.42,.48,2.99),(.18,.05,.03),'metal',.008); box(C,(-.42,.88,2.995),(.12,.03,.03),'black',.006)
box(C,(0,1.50,2.955),(1.24,.10,.05),'dark',.01)
for x in(-.48,-.16,.16,.48): box(C,(x,1.52,3.03),(.20,.10,.13),'black',.02); box('LampF',(x,1.576,3.03),(.16,.014,.095),'light')
for x in(.08,.80): cyl(C,(x,.0,3.02),(x,1.2,3.02),.016,'black',6); [cyl(C,(x,y,2.90),(x,y,3.02),.014,'black',6) for y in(.02,.6,1.18)]
for y in(.02,.41,.80,1.18): cyl(C,(.08,y,3.02),(.80,y,3.02),.014,'black',6)
box(C,(.44,.38,3.09),(.52,.52,.13),'olive2',.03); [box(C,(.44,y,3.09),(.535,.03,.14),'dark',.004) for y in(.24,.52)]
for x in(-.80,): cyl(C,(x,.05,2.86),(x,.05,3.02),.03,'black',8); cyl(C,(x,.05,3.0),(x,-.02,3.9),.009,'black',5,r2=.005)
# --- snorkel, exhaust with heat shield, spare wheel on the back wall
cyl(C,(1.02,.06,1.45),(1.02,.06,2.86),.055,'black',12); box(C,(1.02,.06,1.42),(.14,.18,.18),'black',.03); cyl(C,(1.02,.06,2.84),(1.02,.06,3.0),.095,'black',12); box(C,(.99,.06,2.1),(.06,.14,.04),'metal',.006)
cyl(C,(.74,-.21,1.1),(.74,-.21,2.92),.05,'metal',12); cyl(C,(.74,-.21,1.55),(.74,-.21,2.45),.085,'dark',12); cyl(C,(.74,-.21,2.90),(.74,-.28,3.04),.05,'metal',12)
at=(-.36,-.235,1.90); lathe(C,[(-.10,.28),(-.10,.42),(-.06,.47),(.06,.47),(.10,.42),(.10,.28)],'rubber',28,axis='Y',at=at,flip=True); cyl(C,(at[0],-.27,at[2]),(at[0],-.20,at[2]),.29,'olive2',20); cyl(C,(at[0],-.30,at[2]),(at[0],-.20,at[2]),.08,'metal',10)
box(C,(.28,-.18,1.75),(.44,.14,.62),'olive2',.02); box(C,(.28,-.255,1.75),(.38,.012,.54),'dark',.004)
# shovel and axe on the left wall
cyl(C,(-1.0,-.02,1.32),(-1.0,.62,1.32),.014,'wood',6); box(C,(-1.0,.62,1.32),(.02,.17,.13),'metal',.01); cyl(C,(-1.0,.0,1.48),(-1.0,.55,1.48),.013,'wood',6); box(C,(-1.0,.50,1.46),(.02,.07,.13),'orange',.006)
# --- belly: engine, skid plate, transfer case, prop shaft, axles with diffs
box(C,(0,1.2,.90),(.9,1.45,.44),'dark',.02); box(C,(0,1.75,.64),(1.1,.42,.03),'metal',.006,rot=('X',18)); box(C,(0,-.40,.82),(.46,.5,.30),'dark',.03); cyl(C,(0,1.5,.60),(0,-2.3,.60),.035,'metal',8)
box(C,(0,YE,.89),(1.5,.06,.20),'dark',.012); box(C,(0,YE-.04,.80),(.16,.10,.10),'orange',.02)
for y in(-.75,-1.75,-2.5): box(C,(0,y,.86),(.62,.12,.12),'dark',.01)
for a in AX: cyl(C,(-.64,a,WR),(.64,a,WR),.075,'dark',10); lathe(C,[(-.18,.0001),(-.17,.12),(-.06,.19),(.06,.19),(.17,.12),(.18,.0001)],'dark',14,at=(0,a,WR))
box(C,(0,-.93,1.0),(1.0,.26,.03),'tread',.006)
# --- fifth wheel
y0=FW[1]
for s in(1,-1):
    pts=[(s*.055,y0-.42),(s*.055,y0+.05),(0,y0+.075),(0,y0+.30),(s*.24,y0+.27),(s*.34,y0+.12),(s*.34,y0-.18),(s*.20,y0-.46)]; bm=bmesh.new(); t=[bm.verts.new((x,y,1.06)) for x,y in pts]; b=[bm.verts.new((x,y,1.0)) for x,y in pts]; bm.faces.new(t); bm.faces.new(b); n=len(t)
    for i in range(n): bm.faces.new([t[(i+1)%n],t[i],b[i],b[(i+1)%n]])
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); add(C,bm,lambda f:'grease' if f.normal.z>.9 else 'metal'); box(C,(s*.26,y0,.96),(.08,.3,.10),'orange',.01)
# --- chunky wheel
W='wheel'; hw=.17; R0=.455
lathe(W,[(hw-.01,.27),(hw,.36),(hw-.03,.43),(hw-.06,R0),(-hw+.06,R0),(-hw+.03,.43),(-hw,.36),(-hw+.01,.27)],'rubber',32)
for i in range(16):
    for s in(1,-1):
        a=360*(i+(.5 if s>0 else 0))/16; t=math.radians(a); box(W,(s*.088,.472*math.cos(t),.472*math.sin(t)),(.165,.085,.056),'rubber',rot=('X',a-90),taper=(1,.8)); box(W,(s*(hw-.004),.425*math.cos(t),.425*math.sin(t)),(.03,.08,.09),'rubber',rot=('X',a-90))
lathe(W,[(-hw+.01,.27),(-.14,.25),(-.05,.23),(-.03,.15),(-.10,.125),(-.16,.11),(-.175,.09),(-.18,.0001)],'olive2',32); lathe(W,[(.04,.0001),(.04,.22),(.14,.25),(hw-.01,.27)],'dark',32)
for i in range(10): a=2*math.pi*i/10; cyl(W,(-.03,.19*math.cos(a),.19*math.sin(a)),(-.065,.19*math.cos(a),.19*math.sin(a)),.017,'metal',6)
cyl('hub',(.02,0,0),(.17,0,0),.08,'dark',12)
import json; json.dump(dict(FW=FW,AX=AX,WR=WR,YE=YE,prof=prof),open(H+'/mil.json','w'))
P=json.load(open(H+'/place.json')); P['mil']={'wheel':[[[s*.8,a,WR],0 if s<0 else 180] for a in AX for s in(-1,1)]}; json.dump(P,open(H+'/place.json','w'))
finish('mil',2048,H,samples=16,scale={'wheel':.85},away={'wheel':(6,0,0),'hub':(6,3,0)})
