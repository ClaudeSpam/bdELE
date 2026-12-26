"""Fast look at the assembled plane from the pv_*.blend files, no textures. args: views [open] [cargo]"""
import bpy,sys,os,math,json; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H]; from shape import *; from mathutils import Matrix,Vector
bpy.ops.wm.read_factory_settings(use_empty=True); T=Matrix.Translation; D={}; OPEN='open' in sys.argv; views=sys.argv[sys.argv.index('--')+1].split(','); TR=H+'/../truck'
def mat(n): return bpy.data.materials.get(n) or bpy.data.materials.new(n)
def lib(f):
    with bpy.data.libraries.load(f'{H}/pv_{f}.blend') as (a,b): b.objects=list(a.objects)
    for o in b.objects: D[o.name.split('.')[0]]=o
[lib(f) for f in('nose','hold','tail','wing','misc')]
def put(n,M=Matrix(),mir=False):
    o=D[n].copy(); bpy.context.collection.objects.link(o); o.matrix_world=(Matrix.Scale(-1,4,(1,0,0)) if mir else Matrix())@M; o['g']=n; return o
[put(n) for n in('Nose','LampF','Bulk')]; [put('hold',T((0,-2.5-5*i,0))) for i in range(4)]; [put(n,T((0,-8,0))) for n in('hump','beacon')]
Z=T((0,-20,0)); put('Tail',Z); put('LampR',Z); piv=lambda y,z,a:T((0,y,z))@Matrix.Rotation(math.radians(a),4,'X')@T((0,-y,-z)); put('ramp',Z@piv(0,FL,RDOWN+RUP if OPEN else 0))
for m in(0,1):
    [put(n,Matrix(),m) for n in('wingIn','flap','wingOut','aileron','TipLamp')]; [put(n,Z,m) for n in('boom','fin','rudder','stab','elev')]
    for (x,) in ENG: le,c,z=wing(x); E=T((x,le+.5,z-2.02)); put('engine',E,m); put('fan',E,m)
    put('sponson',T((0,-13.6,0)),m)
    for y in(-12.1,-15.1):
        G=T((4.5,y,GND+.55)); put('axle',G,m); put('leg',G,m); [put('tyre',G@T((d,0,0)),m) for d in(-.4,0,.4)]
    put('tyre',T((.22,4.2,GND+.55)),m)
[put(n,T((0,4.2,GND+.55))) for n in('naxle','nleg')]
def bring(f,names,M):
    with bpy.data.libraries.load(f'{TR}/{f}.blend') as (a,b): b.objects=[n for n in a.objects if n in names]
    for o in b.objects: bpy.context.collection.objects.link(o); o.location=(0,0,0); o.data.materials.clear(); o.data.materials.append(mat('truck')); o.matrix_world=M
def rig(M,tr):
    bring('mil',['Cab'],M); [bring('mil',['wheel'],M@T((s*.8,y,.5))) for s in(1,-1) for y in(1.5,.3,-1.25,-2.3)]; K=M@T((0,-1.75,0)); bring(tr,['Trailer','erector'],K); [bring('truck',['wheel'],K@T((s*.8,y,.42))) for s in(1,-1) for y in(-3.5,-4.42)]
def pan(M): bring('pantsir',['Cab'],M); [bring('mil',['wheel'],M@T((s*.8,y,.5))) for s in(1,-1) for y in(1.5,.3,-2.3,-3.35)]; [bring('turret',[n],M@T((0,-3.2,1.25))) for n in('body','guns','radar')]
def ker(x,y,z):
    for r,h,c,n in((.17,.5,.27,'suit'),): bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=r,depth=h,location=(x,y,z+c)); bpy.context.object.data.materials.append(mat(n))
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=10,radius=.25,location=(x,y,z+.75)); bpy.context.object.data.materials.append(mat('suit'))
if 'cargo' in sys.argv:
    rig(T((LANE,-10.4,FL)),'launch_sam'); rig(T((-LANE,-10.4,FL)),'launch_rail'); pan(T((LANE,-2.9,FL))); 
    a=math.radians(RDOWN); pan(T((-LANE,-20,FL))@Matrix.Rotation(a,4,'X')@T((0,-4.2,0))); [ker(*p,FL) for p in((0,-1.2),(0,-9),(-2.2,-3.5),(-3.35,-12),(3.35,-14.5),(0,-17))]
C=dict(skin=(.50,.52,.55),band=(.42,.44,.47),lining=(.62,.66,.6),frame=(.5,.54,.5),tread=(.35,.36,.38),dark=(.22,.23,.25),black=(.06,.06,.07),orange=(.85,.42,.12),metal=(.6,.6,.62),lamp=(1,.95,.8),net=(.55,.3,.2),glass=(.1,.2,.3),door=(.56,.58,.6),light=(1,1,.9),red=(.8,.1,.1),panel=(.5,.52,.54),shutter=(.7,.7,.66),move=(.44,.46,.50),rubber=(.07,.07,.08),chrome=(.85,.85,.88),glowy=(1,.5,.1),cream=(.8,.77,.7),truck=(.36,.42,.25),suit=(.95,.62,.2))
for m in bpy.data.materials: m.diffuse_color=(*C.get(m.name.split('.')[0],(1,0,1)),1); m.use_backface_culling=True
sc=bpy.context.scene; sc.render.engine='BLENDER_WORKBENCH'; sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='MATERIAL'; sh.show_cavity=True; sh.cavity_type='BOTH'; sh.show_backface_culling=True; sh.show_shadows='cargo' not in sys.argv
w=bpy.data.worlds.new('w'); w.color=(.80,.84,.88); sc.world=w; c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_end=600
V=dict(u1=((-1,-58,8),(0,-20,1),42),u2=((14,-44,1.5),(0,-20,.6),42),u3=((-9,-46,13),(0,-20,1),42),u4=((60,-20,2),(0,-20,1),60),w1=((7,17,3.2),(0,5.6,.6),50),w2=((0,20,2.2),(0,6,.6),60),w3=((13,7,2.6),(0,5.6,.6),50),front=((24,30,9),(0,-8,0),30),face=((0,60,2),(0,0,2),0),plan=((0,-13,90),(0,-13.01,0),0),side=((70,-13,2),(0,-13,2),0),rear=((-22,-52,8),(0,-16,0),30),hold=((-.2,-.9,-.3),(0,-20,-.8),18),aft=((0,-19.6,-.2),(0,-1,-.3),18),low=((17,8,-3.0),(0,-14,0),24),top=((28,-46,26),(0,-14,0),30),ramp=((0,-37,-.9),(0,-10,.2),30),inside=((3.3,-19.5,.9),(-1.6,-6,-1.2),18),lane=((0,-.8,-.7),(0,-20,-1.0),16))
OR=dict(face=56,plan=60,side=52)
for v in views:
    p,t,l=V[v]; c.location=p; c.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler(); c.data.type='ORTHO' if v in OR else 'PERSP'; c.data.ortho_scale=OR.get(v,1); c.data.lens=l or 35; sc.render.resolution_x,sc.render.resolution_y=1000,1000 if v=='plan' else 620; sc.render.filepath=f'{H}/pv_{v}.png'; bpy.ops.render.render(write_still=True)
