"""Furniture and fittings both new warships use, on top of the Halberd's wall and floor tools. Import your own lines.py first."""
import sys,os; import lines; from lines import *
sys.path.insert(0,'D:/KSP_Dev/blender/ship'); from build import *; import build
_l=lathe
def lathe(*a,**k): k['flip']=not k.get('flip',False); return _l(*a,**k)
def solid(g,pts,id,sharp=20,c=None):
    "convex block round the points; c: also a collider with that name"
    bm=bmesh.new(); [bm.verts.new(p) for p in {tuple(round(float(a),4) for a in p) for p in pts}]; bmesh.ops.convex_hull(bm,input=bm.verts); bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS'); bmesh.ops.dissolve_limit(bm,angle_limit=.02,verts=bm.verts,edges=bm.edges); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); add(g,bm,id,sharp); c and col(g,c,pts)
def at_(x,y,z,a): R=Matrix.Translation((x,y,z))@Matrix.Rotation(math.radians(a),4,'Z'); return lambda *p:tuple(R@Vector(p)),R
def cube(g,R,c,s,id,t=0): bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); add(g,bm,id,xf=R@Matrix.Translation(c)@Matrix.Rotation(math.radians(t),4,'X')@Matrix.Diagonal((*s,1)))
def console(g,x,y,F,a,stool=True):
    q,R=at_(x,y,F,a); cube(g,R,(0,0,.30),(1.05,.55,.60),'panel'); cube(g,R,(0,.16,.86),(1.05,.16,.62),'panel',-18); cube(g,R,(0,-.10,.62),(1.02,.40,.05),'dark',12); [cube(g,R,(k,.065,.88),(.46,.02,.40),'screen',-18) for k in(-.26,.26)]
    col(g,'console',[q(i,j,k) for i in(-.52,.52) for j in(-.28,.28) for k in(0,1.)])
    if stool: cyl(g,q(0,-.62,0),q(0,-.62,.30),.05,'dark',8); cyl(g,q(0,-.62,.30),q(0,-.62,.36),.20,'seat',14)
def plot(g,y,F): cyl(g,(0,y,F),(0,y,F+.55),.35,'panel',16); cyl(g,(0,y,F+.55),(0,y,F+.62),.75,'dark',24); cyl(g,(0,y,F+.62),(0,y,F+.635),.68,'screen',24); bxc(g,'table',-.55,.55,y-.55,y+.55,F,F+.62)
def mess(g,x,y,F,L=1.5): box(g,(x,y,F+.52),(L,.70,.05),'cream',.01); cyl(g,(x,y,F),(x,y,F+.5),.06,'metal',8); bxc(g,'table',x-L/2,x+L/2,y-.35,y+.35,F,F+.55); [box(g,(x,y+q,F+.28),(L,.28,.08),'seat',.02) for q in(-.62,.62)]
def bunks(g,x,y,F,s):
    for z in(.35,1.15): box(g,(x,y,F+z),(.80,1.8,.14),'bunk',.03); box(g,(x,y+.78,F+z+.10),(.6,.3,.10),'cream',.03); box(g,(x-s*.41,y,F+z+.02),(.04,1.8,.22),'orange',.01)
    bxc(g,'bunk',x-.42,x+.42,y-.95,y+.95,F,F+1.35); [box(g,(x-s*.41,y+k,F+.75),(.05,.05,1.5),'metal') for k in(-.92,.92)]
def helm(g,y,F,hw,n=5):
    box(g,(0,y,F+.30),(2*hw,.45,.60),'panel',.02); box(g,(0,y-.08,F+.62),(2*hw+.06,.62,.05),'dark',.01,rot=('X',8)); [box(g,((i-(n-1)/2)*.7,y+.02,F+.69),(.56,.30,.03),'screen',.006,rot=('X',30)) for i in range(n)]; bxc(g,'helm',-hw,hw,y-.32,y+.24,F,F+.66)
    cyl(g,(0,y-.5,F),(0,y-.5,F+.62),.05,'metal',8); lathe(g,[(y-.6,.20),(y-.625,.175),(y-.65,.20),(y-.625,.225),(y-.6,.20)],'dark',20,'Y',(0,0,F+.70)); [cyl(g,(0,y-.625,F+.70),(.2*math.cos(k*2.09+.5),y-.625,F+.70+.2*math.sin(k*2.09+.5)),.012,'metal',6) for k in range(3)]
def chair(g,x,y,F): cyl(g,(x,y,F),(x,y,F+.36),.07,'dark',10); box(g,(x,y,F+.40),(.52,.50,.10),'seat',.03); box(g,(x,y-.24,F+.76),(.50,.10,.66),'seat',.03,rot=('X',8)); [box(g,(x+q,y,F+.60),(.06,.40,.05),'orange',.01) for q in(-.28,.28)]; bxc(g,'chair',x-.26,x+.26,y-.28,y+.25,F,F+.45)
def bulkhead(g,y,hw,F,top,doors):
    "cross wall between leaning side walls: hw(z) is the half width at height z; doorways given as (a,b)"
    X=[None]+[k for d in doors for k in d]+[None]; h=F+1.72
    for a,b in zip(X[::2],X[1::2]): solid(g,[((-hw(z) if a is None else a) if e==0 else (hw(z) if b is None else b),y+q,z) for e in(0,1) for z in(F,top) for q in(-.05,.05)],'panel',c='part')
    for a,b in doors: solid(g,[(x,y+q,z) for x in(a,b) for z in(h,top) for q in(-.05,.05)],'panel',c='part'); [box(g,(q,y,(F+h)/2),(.06,.14,h-F),'orange',.01) for q in(a,b)]
def edge(P,i): return math.dist(P[i],P[(i+1)%len(P)])
def on(P,e,u,n=0.):
    "point on edge e of an outline, u metres along and n outwards"
    a,b=P[e],P[(e+1)%len(P)]; L=edge(P,e); d=((b[0]-a[0])/L,(b[1]-a[1])/L); return a[0]+d[0]*u+d[1]*n,a[1]+d[1]*u-d[0]*n
def plate(g,P,z0,lean,e,u,z,su,sz,d,id,o=0.):
    "flat plate lying on a leaning wall"
    def q(du,zz,n): k=(zz-z0)*lean; return (*on(P,e,u+du,o-k+n),zz)
    solid(g,[q(a,z+b,n) for a in(-su/2,su/2) for b in(-sz/2,sz/2) for n in(-.03,d)],id)
def finish_pv(name,here,**k):
    json.dump(COL,open(f'{here}/col_{name}.json','w'))
    for g,l in OBJ.items(): print('SHIP',g,sum(len(o.data.polygons) for o in l),'faces',len(COL.get(g,[])),'colliders')
    if 'pv' in sys.argv:
        for g,l in OBJ.items():
            bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]; len(l)>1 and bpy.ops.object.join(); l[0].name=g
        bpy.ops.wm.save_as_mainfile(filepath=f'{here}/pv_{name}.blend'); sys.exit()
    finish(name,here=here,samples=6,bevel=.02,soft=2,**k)
