"""Launcher, missiles, gun, torpedo tubes and towed array. arg: [pv]. Every group is modelled round its own origin: x right, y forward, z up."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from build import *
HERE=os.path.dirname(os.path.abspath(__file__)); PV='pv' in sys.argv; _l=lathe
def lathe(*a,**k): k['flip']=not k.get('flip',False); return _l(*a,**k)
P=.78; O=.31; TOP=.34; XS=(-1.5*P,-.5*P,.5*P,1.5*P); YS=(-.62,.62)                    # cells, with the exhaust strip between the two rows
# ---- launcher block
g='VLS'; X=sorted([q+s*O for q in XS for s in(1,-1)]+[-1.62,1.62]); Y=sorted([q+s*O for q in YS for s in(1,-1)]+[-1.05,1.05])
cell=lambda i,j:any(abs((Y[i]+Y[i+1])/2-y)<.05 for y in YS) and any(abs((X[j]+X[j+1])/2-x)<.05 for x in XS)
grid(g,[[(x,y,TOP) for x in X] for y in Y],'frame',skip=cell)
B=[(-1.62,-1.05),(1.62,-1.05),(1.62,1.05),(-1.62,1.05),(-1.62,-1.05)]; grid(g,[[(x*1.03,y*1.05,-.6) for x,y in B],[(x*1.03,y*1.05,TOP-.06) for x,y in B],[(x,y,TOP) for x,y in B]],'grey')
for x in XS:
    for y in YS:
        c=[(x-O,y-O),(x+O,y-O),(x+O,y+O),(x-O,y+O),(x-O,y-O)]; grid(g,[[(*p,TOP) for p in c],[(*p,-.55) for p in c]],'black'); grid(g,[[(x-O,y-O,-.55),(x+O,y-O,-.55)],[(x-O,y+O,-.55),(x+O,y+O,-.55)]],'black')
for i in range(12): box(g,(-1.43+.26*i,0,TOP+.012),(.20,.44,.024),'dark',.006)
[cyl(g,(sx*1.52,sy*.95,TOP-.02),(sx*1.52,sy*.95,TOP+.05),.045,'orange',10) for sx in(1,-1) for sy in(1,-1)]
bxc(g,'c',-1.62,1.62,-1.05,1.05,-.6,TOP); g='lid'                                            # hinge at y=0, lid lies along +y
box(g,(0,.345,.035),(.69,.69,.07),'lid',.018); box(g,(0,.345,.078),(.46,.46,.02),'lid',.008); [cyl(g,(q-.06,0,.02),(q+.06,0,.02),.032,'metal',8) for q in(-.22,.22)]; box(g,(0,.33,-.02),(.56,.56,.04),'black',.01)
# ---- air-defence missile
def body(g,prof,id,n=20): lathe(g,prof,id,n,'Y')
g='SAM'; body(g,[(-2.05,.001),(-2.05,.155),(-.65,.155),(-.60,.135),(1.10,.135),(1.45,.115),(1.80,.072),(2.02,.022),(2.05,.001)],'white')
def fin(g,yr,yt,r0,r1,th,id,rot):
    a=math.radians(rot); c,s=math.cos(a),math.sin(a); R=[]
    for k in(-1,1): R.append([bm_p(r,y,k*th*(1 if r==r0 else .4),c,s) for r,y in((r0,yr[0]),(r0,yr[1]),(r1,yt[1]),(r1,yt[0]))])
    bm=bmesh.new(); [bm.verts.new(p) for r in R for p in r]; bmesh.ops.convex_hull(bm,input=bm.verts); bm.normal_update(); add(g,bm,id)
bm_p=lambda r,y,t,c,s:(r*c-t*s,y,r*s+t*c)
for r in(45,135,225,315): fin(g,(-1.95,-1.55),(-1.95,-1.70),.13,.29,.012,'grey',r); fin(g,(-.55,.75),(-.50,.55),.12,.20,.010,'grey',r)
[body(g,[(y,.137+.001),(y+.001,.1385),(y+.05,.1385),(y+.051,.137)],i) for y,i in((.92,'orange'),(.55,'dark'))]; body(g,[(-2.055,.10),(-1.95,.06),(-1.95,.001)],'black')
# ---- cruise missile, wings folded back along the body
g='Cruise'; S=lambda k,e=.72:[(k*.235*abs(math.cos(a))**e*(1 if math.cos(a)>0 else -1),k*.235*abs(math.sin(a))**e*(1 if math.sin(a)>0 else -1)) for a in lin(math.pi/4*.5,math.pi*2+math.pi/8,21)[:-1]]
loft(g,[[(x,y,z) for x,z in S(k)] for y,k in((-2.0,.80),(-1.75,.96),(-1.4,1),(1.3,1),(1.7,.84),(1.95,.52),(2.12,.12))],'white',cap0=True,cap1=True); box(g,(0,-1.0,-.255),(.22,.55,.09),'dark',.02)
for r in(40,140,220,320): fin(g,(-1.95,-1.55),(-2.0,-1.75),.16,.42,.012,'grey',r)
body(g,[(-2.02,.13),(-1.92,.10),(-1.92,.001)],'black'); [box(g,(s*.236,.5,0),(.008,.30,.10),'orange',.002) for s in(1,-1)]
box(g,(0,.15,.225),(.34,.5,.05),'grey',.012)
for s,g in((1,'wingR'),(-1,'wingL')): bm=bmesh.new(); [bm.verts.new((s*x,y,z)) for x,y in((0,.13),(0,-.15),(1.25,-.36),(1.25,-.20)) for z in((-.013,.013) if x==0 else(-.005,.005))]; bmesh.ops.convex_hull(bm,input=bm.verts); bm.normal_update(); add(g,bm,'grey')     # drawn spread, pivot at 0
g='Booster'; body(g,[(-.85,.001),(-.85,.13),(-.74,.20),(0,.20),(.02,.17)],'white'); body(g,[(-.852,.105),(-.78,.05),(-.78,.001)],'black'); [fin(g,(-.72,-.35),(-.72,-.52),.19,.33,.012,'grey',r) for r in(45,135,225,315)]
# ---- the gun: low faceted stealth housing
g='gbase'; lathe(g,[(0,1.32),(.22,1.28),(.22,1.12),(.30,1.10)],'grey',36,'Z'); lathe(g,[(.30,1.1),(.30,.001)],'dark',36,'Z')
g='gturret'
A=[(-.95,-1.55),(.95,-1.55),(1.22,-.55),(1.12,1.05),(.52,1.62),(-.52,1.62),(-1.12,1.05),(-1.22,-.55)]; M_=[(x*1.04,y*1.03) for x,y in A]; C=[(-.62,-1.10),(.62,-1.10),(.80,-.45),(.66,.25),(.34,.42),(-.34,.42),(-.66,.25),(-.80,-.45)]
loft(g,[[(x,y,.30) for x,y in A],[(x,y,.72) for x,y in M_],[(x,y,1.62) for x,y in C]],'skin',cap0=True,cap1=True,sharp=20)
box(g,(0,1.02,1.05),(.40,.72,.62),'dark',.04,rot=('X',-38)); box(g,(.42,-.72,1.70),(.30,.36,.18),'grey',.03); box(g,(.42,-.53,1.71),(.20,.02,.11),'glass'); box(g,(-.35,-.75,1.63),(.52,.62,.04),'grey',.012); box(g,(0,-1.36,.98),(.62,.05,.74),'door',.012,rot=('X',-27))
col(g,'c',[(x,y,z) for Q,z in((A,.30),(M_,.72),(C,1.62)) for x,y in Q]); g='gbase'; col(g,'c',[(1.3*math.cos(a),1.3*math.sin(a),z) for a in lin(0,6.283,17) for z in(0,.29)])
g='gbarrel'; cyl(g,(-.18,0,0),(.18,0,0),.20,'dark',18); lathe(g,[(0,.17),(.75,.17),(.80,.135),(2.2,.115),(2.25,.128),(2.85,.128),(2.90,.092),(5.10,.080),(5.12,.105),(5.42,.105),(5.44,.068)],'skin',20,'Y'); lathe(g,[(5.44,.068),(5.44,.055),(5.0,.052),(5.0,.001)],'black',20,'Y')
# ---- triple torpedo tubes on a swivel
g='Tubes'; cyl(g,(0,0,0),(0,0,.30),.34,'grey',18); box(g,(0,0,.36),(.95,1.2,.10),'dark',.02)
for x,z in((-.27,.66),(.27,.66),(0,1.11)):
    lathe(g,[(-1.35,.215),(-1.30,.235),(1.15,.235),(1.20,.25),(1.38,.25),(1.38,.205)],'white',22,'Y',(x,0,z)); lathe(g,[(1.38,.205),(-1.1,.205),(-1.1,.001)],'black',22,'Y',(x,0,z)); lathe(g,[(-1.42,.001),(-1.42,.17),(-1.35,.215)],'grey',22,'Y',(x,0,z)); lathe(g,[(.60,.236),(.60,.242),(.68,.242),(.68,.236)],'orange',22,'Y',(x,0,z))
[box(g,(0,y,.72),(1.12,.09,.80),'grey',.02) for y in(-.75,.35)]; bxc(g,'c',-.5,.5,-1.4,1.35,.3,.45); bxc(g,'c',-.52,-.50,-1.4,1.35,.4,.9); bxc(g,'c',.50,.52,-1.4,1.35,.4,.9)
# ---- towed array: winch housing, one metre of cable, and the listening body
g='Winch'; box(g,(0,.55,.45),(1.5,1.1,.90),'grey',.05,taper=(.86,.88)); box(g,(0,-.02,.42),(.62,.12,.5),'black',.01); cyl(g,(-.34,-.10,.62),(.34,-.10,.62),.10,'dark',14); [box(g,(s*.36,-.08,.5),(.06,.28,.56),'dark',.01) for s in(1,-1)]; box(g,(.45,.45,.905),(.26,.3,.04),'orange',.01); bxc(g,'c',-.72,.72,0,1.1,0,.9)
g='cable'; cyl(g,(0,-1,0),(0,0,0),.022,'dark',8); g='fish'; lathe(g,[(-1.9,.01),(-1.5,.09),(.4,.13),(.8,.10),(1.0,.02)],'orange',14,'Y'); [fin(g,(-1.7,-1.35),(-1.75,-1.55),.06,.26,.01,'dark',r) for r in(0,90,180,270)]
json.dump(COL,open(f'{HERE}/col_arms.json','w'))
for g,l in OBJ.items(): print('SHIP',g,sum(len(o.data.polygons) for o in l),'faces')
AW={'lid':(4,0,0),'SAM':(6,0,0),'Cruise':(7.5,0,0),'wingR':(9,0,0),'wingL':(12,0,0),'Booster':(7.5,-4,0),'gbase':(16,0,0),'gturret':(16,0,.02),'gbarrel':(20,0,0),'Tubes':(24,0,0),'Winch':(28,0,0),'cable':(30,0,0),'fish':(32,0,0)}
if PV:
    for i,(g,l) in enumerate(OBJ.items()):
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]; len(l)>1 and bpy.ops.object.join(); l[0].name=g
    bpy.ops.wm.save_as_mainfile(filepath=f'{HERE}/pv_arms.blend'); sys.exit()
finish('arms',2048,HERE,samples=6,ao=.4,bevel=.012,away=AW)
