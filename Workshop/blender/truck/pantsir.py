# "Warhaul" 8x8 off-road tractor. Same cabin volume as the Longhaul, 0.2 m higher; hitch at the standard 1.06 m.
import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..'); from kit import *
start(); C='Cab'; AX=(1.50,.30,-2.30,-3.35); WR=.50; YB=-1.95; ZF=1.18; FW=(0,-1.75,1.06); YE=-4.30; TR=(0,-3.2,1.25)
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
    # lockers and jacks between the axle pairs
    for y,l in((-.50,.46),(-1.06,.50)): box(C,(s*.76,y,.78),(.42,l,.44),'paint',.02); box(C,(s*.975,y,.78),(.012,l-.08,.36),'dark',.004); [box(C,(s*.985,y+q*(l/2-.10),.90),(.02,.05,.03),'metal',.004) for q in(1,-1)]
    for y in(-1.58,-4.12): box(C,(s*.80,y,.92),(.18,.18,.42),'dark',.012); box('legs',(s*.80,y,.40),(.10,.10,.62),'metal',.008); box('legs',(s*.80,y,.09),(.34,.30,.05),'orange',.012)
    # crew compartment: rivet strakes, side lamp, rear deck edge
    box(C,(s*.985,-1.02,1.76),(.03,1.75,.05),'dark',.008); box(C,(s*.95,(YB+YE)/2-.03,1.16),(.06,YB-YE,.16),'paint',.012); box(C,(s*.965,-1.85,2.60),(.05,.10,.05),'orange',.01)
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
# --- snorkel, exhaust, crew door on the left, roof gear, turret deck
cyl(C,(1.02,.62,1.45),(1.02,.62,2.86),.055,'black',12); box(C,(1.02,.62,1.42),(.14,.18,.18),'black',.03); cyl(C,(1.02,.62,2.84),(1.02,.62,3.0),.095,'black',12)
cyl(C,(1.03,-.10,1.05),(1.03,-.10,2.75),.045,'metal',12); cyl(C,(1.03,-.10,1.45),(1.03,-.10,2.35),.075,'dark',12); cyl(C,(1.03,-.10,2.73),(1.03,-.20,2.88),.045,'metal',12)
S=lambda y,z:(-xw(z),y,z)
slab([S(-1.78,1.26),S(-1.14,1.26),S(-1.14,2.44),S(-1.78,2.44)],(-1,0,.05),.030,'paint',.03)
slab([S(-1.60,1.98),S(-1.32,1.98),S(-1.32,2.26),S(-1.60,2.26)],(-1,0,.05),.05,'dark',.03); slab([S(-1.56,2.02),S(-1.36,2.02),S(-1.36,2.22),S(-1.56,2.22)],(-1,0,.05),.06,'glass',.02); box(C,(-1.03,-1.24,1.72),(.03,.045,.18),'black',.01); [box(C,(-1.0,-1.80,z),(.05,.06,.10),'dark',.01) for z in(1.45,2.2)]
for z in(.62,.86,1.08): box(C,(-1.0,-1.46,z),(.10,.40,.03),'metal',.006)
for y in(-1.26,-1.66): box(C,(-1.0,y,.88),(.03,.03,.52),'dark',.006)
box(C,(.38,-.62,2.99),(.72,.80,.16),'olive2',.03); [cyl(C,(.38+q*.17,-.62,3.06),(.38+q*.17,-.62,3.085),.14,'dark',18) for q in(1,-1)]; box(C,(-.40,-1.45,2.96),(.56,.56,.07),'paint',.02); box(C,(-.40,-1.70,2.99),(.20,.05,.03),'metal',.006); cyl(C,(.62,-1.70,2.90),(.62,-1.70,3.02),.03,'black',8)
box(C,(0,(YB+YE)/2,1.215),(1.92,YB-YE,.07),lambda f:'tread' if f.normal.z>.9 else 'dark',.008); cyl(C,(0,TR[1],1.20),(0,TR[1],1.25),.66,'dark',32)
# --- belly: engine, skid plate, transfer case, prop shaft, axles with diffs
box(C,(0,1.2,.90),(.9,1.45,.44),'dark',.02); box(C,(0,1.75,.64),(1.1,.42,.03),'metal',.006,rot=('X',18)); box(C,(0,-.40,.82),(.46,.5,.30),'dark',.03); cyl(C,(0,1.5,.60),(0,-3.3,.60),.035,'metal',8)
box(C,(0,YE,.89),(1.5,.06,.20),'dark',.012); box(C,(0,YE-.04,.80),(.16,.10,.10),'orange',.02)
for y in(-.75,-1.75,-2.8,-3.9): box(C,(0,y,.86),(.62,.12,.12),'dark',.01)
for a in AX: cyl(C,(-.64,a,WR),(.64,a,WR),.075,'dark',10); lathe(C,[(-.18,.0001),(-.17,.12),(-.06,.19),(.06,.19),(.17,.12),(.18,.0001)],'dark',14,at=(0,a,WR))
import json; json.dump(dict(TR=TR,AX=AX,WR=WR,YE=YE,prof=prof),open(H+'/pantsir.json','w'))
P=json.load(open(H+'/place.json')); P['pantsir']={'wheel':[[[s*.8,a,WR],0 if s<0 else 180] for a in AX for s in(-1,1)]}; json.dump(P,open(H+'/place.json','w'))
finish('pantsir',2048,H,samples=16)
