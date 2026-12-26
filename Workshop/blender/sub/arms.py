"""Heavy torpedo, submarine-launched missile. arg X [pv]. y forward, each round its own middle."""
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/../ship']; from build import *; H=os.path.dirname(os.path.abspath(__file__)); PV='pv' in sys.argv; COL.clear(); _l=lathe
def lathe(*a,**k): k['flip']=not k.get('flip',False); return _l(*a,**k)
body=lambda g,p,i,n=28,c=(0,0,0):lathe(g,p,i,n,'Y',c)
def fin(g,yr,yt,r0,r1,th,id,rot):
    a=math.radians(rot); c,s=math.cos(a),math.sin(a); bm=bmesh.new()
    for k in(-1,1):
        for r,y in((r0,yr[0]),(r0,yr[1]),(r1,yt[1]),(r1,yt[0])): t=k*th*(1 if r==r0 else .45); bm.verts.new((r*c-t*s,y,r*s+t*c))
    bmesh.ops.convex_hull(bm,input=bm.verts); bm.normal_update(); add(g,bm,id)
# Riptide: 4.6 m, flat sonar nose, long body, shrouded propeller
g='Torp'; body(g,[(-1.95,.10),(-1.85,.17),(-1.35,.24),(1.55,.24),(1.95,.225),(2.18,.17),(2.28,.10),(2.30,.001)],'torp'); body(g,[(1.60,.2405),(1.601,.2425),(1.72,.2425),(1.721,.2405)],'orange'); body(g,[(2.02,.217),(2.19,.171),(2.283,.102),(2.303,.001)],'black')
for y in(.9,-.2,-1.0): body(g,[(y,.2405),(y+.001,.2415),(y+.03,.2415),(y+.031,.2405)],'dark')
body(g,[(-2.22,.20),(-2.20,.215),(-1.92,.225),(-1.90,.21),(-1.92,.20),(-2.22,.19),(-2.22,.20)],'dark'); [fin(g,(-2.0,-1.45),(-2.05,-1.75),.12,.23,.010,'grey',r) for r in(45,135,225,315)]; body(g,[(-2.30,.001),(-2.28,.05),(-1.95,.10)],'dark')
[box(g,(q*.243,.35,0),(.006,.5,.05),'grey',.002) for q in(1,-1)]
g='torpProp'
for i in range(7):
    a=2*math.pi*i/7; bm=bmesh.new(); P=[[bm.verts.new((r*math.cos(a)-q*c*math.sin(a),q*c*.7,r*math.sin(a)+q*c*math.cos(a))) for q in(-.5,.5)] for r,c in((.07,.10),(.185,.13))]; bm.faces.new((P[0][0],P[0][1],P[1][1],P[1][0])); b2=bm.copy(); bmesh.ops.reverse_faces(b2,faces=b2.faces); add(g,bm,'bronze'); add(g,b2,'bronze')
# Judgement: 9.6 m, two stages, blunt nose with a thin spike
g='SLBM'; R=.75; body(g,[(-4.60,.50),(-4.60,.72),(-4.50,R),(.55,R),(.62,R*.985),(.70,R*.985),(.77,R),(2.55,R),(2.62,R*.985),(2.70,R*.985),(2.75,R*.98),(3.3,.70),(3.85,.57),(4.30,.38),(4.58,.17),(4.62,.07),(4.63,.045),(4.80,.04),(4.82,.001)],lambda f:'white',36)
for y,i in((-4.2,'orange'),(-1.9,'dark'),(1.5,'orange')): body(g,[(y,R+.001),(y+.001,R+.004),(y+.10,R+.004),(y+.101,R+.001)],i,36)
body(g,[(.60,R*.987),(.61,R*.99),(.71,R*.99),(.72,R*.987)],'dark',36); body(g,[(2.60,R*.987),(2.61,R*.99),(2.71,R*.99),(2.72,R*.987)],'dark',36); [box(g,(q*(R+.02),-1.6,0),(.05,4.8,.16),'grey',.012) for q in(1,-1)]
body(g,[(-4.60,.50),(-4.45,.46),(-4.35,.001)],'black',30); body(g,[(-4.80,.40),(-4.62,.33),(-4.40,.18)],'dark',30); body(g,[(-4.40,.175),(-4.62,.32),(-4.795,.385),(-4.80,.40)],'black',30)
print('SUB arms',{g:sum(len(o.data.polygons) for o in l) for g,l in OBJ.items()})
if PV:
    for g,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]; len(l)>1 and bpy.ops.object.join(); l[0].name=g
    bpy.ops.wm.save_as_mainfile(filepath=f'{H}/pv_arms.blend'); sys.exit()
finish(('fast_' if 'fast' in sys.argv else '')+'arms_X',64 if 'fast' in sys.argv else 2048,H,samples=6,ao=.4,bevel=.014,away={'SLBM':(5,0,0),'torpProp':(9,0,0)})
