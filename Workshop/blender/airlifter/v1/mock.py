"""Grey-block layout: hull cut open, the real truck models and a Pantsir inside, an oversized kerbal, printed clearances."""
import bpy,sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from kit import *; from shape import *; T=H+'/../truck'
start(); 
def shell(g,tab,n,off,k,id,a0,a1): loft(g,[ring(t,b,w,y+off,40,2,a0,a1,k) for y,t,b,w in smooth(tab,n)],id,closed=False,sharp=40)
for a0,a1,g in((180,360,'hullL'),(0,180,'hullR')):
    shell(g,NOSE,16,0,1,'hull',a0,a1); shell(g,[(0,3,-3,3),(-20,3,-3,3)],9,0,1,'hull',a0,a1); shell(g,TAIL,18,-20,1,'hull',a0,a1)
box('floor',(0,-10,FL-.08),(2*HW,20,.16),'floor'); 
a=math.radians(RDOWN); box('ramp',(0,-20-RAMP/2*math.cos(a),FL-RAMP/2*math.sin(a)-.07),(3.9,RAMP,.14),'ramp',rot=('X',RDOWN))
FD=-.45; box('floor',(0,3.2,FD-.05),(4.2,6.0,.1),'deck'); box('floor',(0,1.7,FL-.05),(4.0,3.4,.1),'deck'); box('bulk',(-1.0,0,.2),(3.0,.08,4.4),'deck')
def flat(g,x0,x1,f,id):
    for s in(1,-1):
        r=[[(s*x,f(x)[0]-u*f(x)[1],f(x)[2]+t*f(x)[1]*1.1) for u,t in AIR] for x in np.linspace(x0,x1,5)]; loft(g,r,id,cap0=True,cap1=True,flip=s<0)
flat('wing',0,20,wing,'wing'); flat('wing',0,6.6,lambda x:(-31.6-.45*x,4-.3*x,9.6),'wing')
loft('wing',[[(t*c*.9,y-u*c,z) for u,t in AIR] for y,c,z in((-25.8,7.2,2.7),(-31,4.4,9.7))],'wing',cap0=True,cap1=True)
for s in(1,-1):
    for (x,) in ENG: le,c,z=wing(x); lathe('eng',[(-3.2,.45),(-2.2,.9),(-.4,1.18),(1.0,1.12),(1.3,1.0),(1.2,.9),(.9,.88)],'eng',28,'Y',(s*x,le+1.0,z-1.75))
    box('eng',(s*3.15,-13.9,-2.25),(1.5,8.2,1.9),'hull',.5)
    for y in(-12.7,-15.3):
        for d in(-.42,0,.42): cyl('wheel',(s*3.15+d-.14,y,GND+.55),(s*3.15+d+.14,y,GND+.55),.55,'tyre',24)
    cyl('wheel',(s*.3-.13,4.2,GND+.42),(s*.3+.13,4.2,GND+.42),.42,'tyre',24)
for g,l in OBJ.items():
    for o in l: o['g']=g
# --- real vehicles
def bring(f,names,M):
    with bpy.data.libraries.load(f'{T}/{f}.blend') as (a,b): b.objects=[n for n in a.objects if n in names]
    out=[]
    for o in b.objects: bpy.context.collection.objects.link(o); o.location=(0,0,0); o.data.materials.clear(); o.data.materials.append(mat('truck')); o.matrix_world=M; out.append(o)
    return out
def wheels(f,pts,M,n='wheel'):
    for p in pts:
        for o in bring(f,[n],M@Matrix.Translation(p)): pass
W8=[(s*.8,y,.5) for s in(1,-1) for y in(1.5,.3,-1.25,-2.3)]
def rig(M,tr):
    bring('mil',['Cab'],M); wheels('mil',W8,M); K=M@Matrix.Translation((0,-1.75,0)); bring(tr,['Trailer','erector'],K); wheels('truck',[(s*.8,y,.42) for s in(1,-1) for y in(-3.5,-4.42)],K)
def pan(M): bring('pantsir',['Cab'],M); wheels('mil',[(s*.8,y,.5) for s in(1,-1) for y in(1.5,.3,-2.3,-3.35)],M); [bring('turret',[n],M@Matrix.Translation((0,-3.2,1.25))) for n in('body','guns','radar')]
Mv=lambda y,x=0,z=FL:Matrix.Translation((x,y,z))
MODE=sys.argv[sys.argv.index('--')+1]
if MODE=='load': rig(Mv(-2.9),'launch_sam'); rig(Mv(-12.55),'launch_rail')
else: pan(Mv(-2.9)); pan(Mv(-10.4)); rig(Matrix.Translation((0,-20,FL))@Matrix.Rotation(a,4,'X')@Matrix.Translation((0,-4.6,0)),'launch_sam')
def ker(x,y,z): cyl('ker',(x,y,z+.02),(x,y,z+.5),.17,'suit',12); lathe('ker',[(-.25,.001),(-.17,.18),(0,.25),(.17,.18),(.25,.001)],'suit',14,'Z',(x,y,z+.75))
for p in((-1.65,-8,FL),(1.65,-16,FL),(-1.2,1.0,FL),(-.8,4.9,FD),(.8,4.9,FD),(0,3.0,FD),(1.66,-3,FL)): ker(*p)
C=dict(hull=(.72,.74,.76),floor=(.42,.45,.48),ramp=(.85,.5,.16),deck=(.35,.5,.62),wing=(.66,.68,.71),eng=(.5,.52,.55),tyre=(.08,.08,.09),truck=(.36,.42,.25),suit=(.95,.62,.2))
for m in bpy.data.materials:
    if m.name in C: m.diffuse_color=(*C[m.name],1)
sc=bpy.context.scene; sc.render.engine='BLENDER_WORKBENCH'; sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='MATERIAL'; sh.show_cavity=True; sh.cavity_type='BOTH'; sh.show_shadows=True; sh.show_backface_culling=False
w=bpy.data.worlds.new('w'); w.color=(.80,.84,.88); sc.world=w; c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_end=400
def shot(n,p,t,ortho=None,lens=35,hide=(),res=(1600,800)):
    for o in bpy.data.objects:
        if 'g' in o: o.hide_render=o['g'] in hide
    c.location=p; c.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler(); c.data.type='ORTHO' if ortho else 'PERSP'; c.data.ortho_scale=ortho or 1; c.data.lens=lens; sc.render.resolution_x,sc.render.resolution_y=res; sc.render.filepath=f'{H}/mock_{MODE}_{n}.png'; bpy.ops.render.render(write_still=True)
shot('side',(60,-13,2.6),(0,-13,2.6),46,hide=('hullR',)); shot('three',(34,28,16),(0,-13,0),lens=38); shot('rear',(-9,-43,3.0),(0,-20,-.6),lens=34,hide=())
shot('top',(0,-13,80),(0,-13.01,0),48,hide=()) if MODE=='load' else shot('hold',(0,.6,-.2),(0,-20,-1.2),lens=22,hide=('bulk',))
print('MOCK length',8.5+34.8,'span',40,'height',round(9.9-GND,1),'ramp angle',round(RDOWN,1))
