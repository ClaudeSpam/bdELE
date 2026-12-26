# Walk-in cabin. Same axes as the truck; driver sits on the left (x<0).
import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..'); from kit import *
start(); S='Shell'; T='Trim'
X,Y0,Z0,Z1=.90,-.04,1.0,2.60
yf=lambda z:float(np.interp(z,[1.0,1.55,2.2,2.6],[1.92,1.92,1.76,1.60]))      # front wall follows the windscreen
def wall(pt,us,vs,holes,id,flip=False,depth=.07,frame='rubber'):
    """Panelled wall; pt(u,v,d) gives a point d metres outside the wall. holes: (u0,u1,v0,v1)."""
    us=sorted(set(us+[q for h in holes for q in h[:2]])); vs=sorted(set(vs+[q for h in holes for q in h[2:]])); bm=bmesh.new()
    for u0,u1 in zip(us,us[1:]):
        for v0,v1 in zip(vs,vs[1:]):
            if any(h[0]<=u0 and u1<=h[1] and h[2]<=v0 and v1<=h[3] for h in holes): continue
            f=[bm.verts.new(pt(*q,0)) for q in((u0,v0),(u1,v0),(u1,v1),(u0,v1))]; bm.faces.new(f[::-1] if flip else f)
    add(S,bm,id); bm=bmesh.new()
    for h in holes:
        c=[(h[0],h[2]),(h[1],h[2]),(h[1],h[3]),(h[0],h[3])]
        for a,b in zip(c,c[1:]+c[:1]): f=[bm.verts.new(q) for q in(pt(*a,0),pt(*a,depth),pt(*b,depth),pt(*b,0))]; bm.faces.new(f if flip else f[::-1])
    if holes: add(S,bm,frame)
    else: bm.free()
# side walls (seen from inside), front wall with windscreen, back wall, floor, ceiling
for s in(1,-1): wall(lambda u,v,d,s=s:(s*(X+d),min(u,yf(v)) if u>1.65 else u,v),[Y0,1.92],[Z0,1.5,1.55,1.58,2.18,2.2,Z1],[(.70,1.60,1.62,2.16),(.22,.60,1.64,2.14)],lambda f:'panel' if f.calc_center_median().z<1.56 else 'cream',flip=s>0)
wall(lambda u,v,d:(u,yf(v)+d,v),[-X,X],[Z0,1.55,2.2,Z1],[(-.86,.86,1.58,2.18)],'panel',flip=False)
wall(lambda u,v,d:(u,Y0-d,v),[-X,X],[Z0,Z1],[],'cream',flip=True)
wall(lambda u,v,d:(u,v,Z0-d),[-X,X],[Y0,1.0,1.92],[],'carpet'); wall(lambda u,v,d:(u,v,Z1+d),[-X,X],[Y0,1.60],[],'cream',flip=True)
for o in OBJ[S]:
    pass
# --- dash: one profile across the cab, plus the driver's binnacle and the angled centre console
def extr(pts,x0,x1,id,g=T): loft(g,[[(x0,y,z) for y,z in pts],[(x1,y,z) for y,z in pts]],id,cap0=True,cap1=True,sharp=25)
D=[(1.92,1.18),(1.62,1.20),(1.52,1.30),(1.46,1.44),(1.50,1.50),(1.64,1.585),(1.92,1.585)]
extr(D,-.90,.90,'dash'); extr([(1.485,1.395),(1.462,1.435),(1.452,1.435),(1.475,1.39)],-.88,.88,'orange')
B=[(1.66,1.44),(1.44,1.44),(1.49,1.625),(1.54,1.655),(1.72,1.60)]; extr(B,-.80,-.30,'dash')          # hood round the driver's screen
CON=[(1.60,1.02),(1.38,1.08),(1.32,1.34),(1.42,1.60),(1.50,1.625),(1.72,1.59)]; extr(CON,-.17,.27,'dash')
box(T,(.05,1.40,1.10),(.42,.24,.18),'dash',.02); box(T,(.58,1.58,1.592),(.42,.22,.014),'rubber',.005)    # tray
for x in(.40,.68): box(T,(x,1.492,1.335),(.18,.02,.05),'black',.006,rot=('X',-22))                         # vents
# mugs in the console
for x in(.16,.23): cyl(T,(x,1.335,1.20),(x,1.335,1.27),.028,'orange' if x<.2 else 'cream',14)
box(T,(.195,1.35,1.185),(.18,.10,.03),'black',.005)
# steering column and wheel (wheel is its own object, spinning round its local z)
SW=Vector((-.55,1.30,1.415)); ax=Vector((0,-.62,.785)).normalized()
cyl(T,SW-ax*.02,(-.55,1.52,1.18),.035,'black',12)
import mathutils
rot=ax.to_track_quat('Z','Y').to_matrix().to_4x4()
bm=bmesh.new(); n,m=28,8; R=[[bm.verts.new(((.165+.015*math.cos(b))*math.cos(a),(.165+.015*math.cos(b))*math.sin(a),.015*math.sin(b))) for b in[2*math.pi*j/m for j in range(m)]] for a in[2*math.pi*i/n for i in range(n)]]
for i in range(n):
    for j in range(m): bm.faces.new([R[i][j],R[(i+1)%n][j],R[(i+1)%n][(j+1)%m],R[i][(j+1)%m]])
add('steering',bm,'rubber',60); box('steering',(0,-.005,.0),(.13,.10,.035),'black',.015); box('steering',(0,0,-.002),(.31,.035,.016),'metal',.004); box('steering',(0,-.09,-.002),(.035,.14,.016),'metal',.004); cyl('steering',(0,0,.017),(0,0,.022),.024,'orange',14)
# pedals, gear lever
for x in(-.64,-.54): box(T,(x,1.58,1.09),(.07,.02,.12),'metal',.006,rot=('X',-30))
cyl(T,(-.215,1.42,1.16),(-.215,1.33,1.36),.012,'metal',8); box(T,(-.215,1.325,1.38),(.045,.06,.05),'black',.012)
# --- seats: dark cushions with orange sides
for s in(1,-1):
    x=s*.55; box(T,(x,1.0,1.10),(.26,.28,.20),'black',.02); box(T,(x,1.02,1.235),(.36,.36,.09),'seat',.03); box(T,(x-.19,1.0,1.245),(.04,.36,.09),'orange',.015); box(T,(x+.19,1.0,1.245),(.04,.36,.09),'orange',.015)
    box(T,(x,.80,1.50),(.36,.09,.50),'seat',.03,rot=('X',8)); [box(T,(x+k*.19,.80,1.48),(.035,.11,.46),'orange',.015,rot=('X',8)) for k in(1,-1)]; box(T,(x,.765,1.80),(.22,.07,.13),'seat',.025,rot=('X',8))
# --- bunk across the back, with a drawer front, pillow and blanket
box(T,(0,.17,2.09),(1.78,.42,.05),'panel',.012); box(T,(0,.17,2.15),(1.76,.40,.08),'bunk',.025); box(T,(.68,.17,2.215),(.30,.32,.07),'cream',.03); box(T,(-.30,.17,2.195),(1.05,.415,.025),'blanket',.01); cyl(T,(-.80,.375,2.27),(.40,.375,2.27),.010,'metal',8); [cyl(T,(x,.375,2.10),(x,.375,2.27),.010,'metal',8) for x in(-.80,-.2,.40)]
for x in(-.80,.80): box(T,(x,.02,1.96),(.04,.10,.24),'metal',.006)      # brackets
for x in(-.52,.52): box(T,(x,.005,1.35),(.56,.09,.56),'panel',.012); box(T,(x,.054,1.45),(.16,.012,.03),'black',.004)    # shallow lockers on the back wall
# --- overhead lockers, middle shelf, radio, reading lights, grab handles, curtain rails
for x,w in((-.60,.56),(.60,.56),(0,.60)):
    box(T,(x,1.56,2.44),(w,.30,.30),'cream',.02); box(T,(x,1.405,2.45),(w*.86,.012,.20),'shutter',.004); box(T,(x,1.395,2.335),(w*.5,.02,.018),'metal',.004)
box(T,(-.60,1.47,2.265),(.50,.12,.055),'black',.01); box(T,(0,1.50,2.27),(.52,.14,.05),'black',.01)
for x in(-.5,.5): cyl(T,(x,.60,2.598),(x,.60,2.575),.06,'lamp',16)
for s in(1,-1):
    box(T,(s*.885,1.66,1.95),(.03,.03,.40),'black',.008); box(T,(s*.875,1.15,1.40),(.05,.56,.05),'black',.015); box(T,(s*.862,1.32,1.445),(.03,.10,.02),'metal',.004); box(T,(s*.875,.65,1.88),(.04,.06,.60),'blanket',.015)
    cyl(T,(s*.87,.62,2.22),(s*.87,1.62,2.22),.010,'metal',8)
# --- buttons: two rows of four on the centre console face, each its own object
o=Vector((.05,1.345,1.40)); face=Vector((0,.10,.26)).normalized(); nrm=Vector((0,-.26,.10)).normalized(); BT=[]
for i,k in enumerate(['light','brake','hitch','legs','horn','engine','sas','exit']):
    c=Vector((.05+(i%4-1.5)*.095,0,0))+Vector((0,1.32,1.34))+face*(.095-.075*(i//4)-.02)+nrm*.004; g='btn_'+k
    box(g,(0,0,0),(.066,.046,.018),'button',.006); BT.append((g,tuple(c)))
M=Matrix((Vector((1,0,0)),face,nrm)).transposed().to_4x4()
import json
place={'steering':[tuple(SW),[*rot.to_quaternion()]]}
for g,c in BT: place[g]=[c,[*M.to_quaternion()]]
json.dump(dict(place=place,face=tuple(face),nrm=tuple(nrm)),open(H+'/cabin.json','w'))
_f=finish
def fin(*a,**k):
    for g,(c,q) in place.items():
        for ob in OBJ[g]: ob.data.transform(mathutils.Matrix.Translation(c)@mathutils.Quaternion(q).to_matrix().to_4x4())
    _f(*a,**k)
fin('cabin',2048,H,samples=12,ao=.35,bevel=.008,scale={'btn_'+k:2.2 for k in['light','brake','hitch','legs','horn','engine','sas','exit']})
