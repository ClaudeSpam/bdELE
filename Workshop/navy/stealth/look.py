"""Quick shaded views of the assembled ship. args: views"""
import bpy,sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H]; from lines import *; from mathutils import Matrix,Vector
bpy.ops.wm.read_factory_settings(use_empty=True); D={}
for f in('hull','house','arms'):
    with bpy.data.libraries.load(f'{H}/pv_{f}.blend') as (a,b): b.objects=list(a.objects)
    for o in b.objects: D[o.name.split('.')[0]]=o
def put(n,p,r=0,ax='X'):
    o=D[n]; o=o if not o.users_collection else o.copy(); bpy.context.collection.objects.link(o); o.matrix_world=Matrix.Translation(p)@Matrix.Rotation(math.radians(r),4,ax); return o
OPEN='open' in sys.argv
for n in NAMES+['House','Bridge','HouseGlass','BridgeGlass','Mast','Hangar','Bay']: n in D and put(n,(0,0,0))
if not OPEN: put('gate',(0,0,0)); put('hdoor',(0,0,FH)); put('fdoor',(0,0,0)); [put(f'odoor{i}',(0,0,0)) for i in range(1,5)]
else: o=put('gate',(0,0,0)); o.matrix_world=Matrix.Translation((0,-55,BAY[5]))@Matrix.Rotation(math.radians(-95),4,'X')@Matrix.Translation((0,55,-BAY[5]))
for s,n in((1,'propR'),(-1,'propL')): put(n,(s*2.7,-52,-3.0))
put('rudder',(0,-53.3,0))
for k,y in enumerate(VY):
    put('VLS',(0,y,ZD))
    for j,(yy,s) in enumerate(((-.56,1),(.56,-1))):
        for i in range(4): o=put('lid',(0,0,0)); up=OPEN and k==0 and i in(1,3); o.matrix_world=Matrix.Translation((.78*(i-1.5),y+yy-s*.335,ZD+.03))@Matrix.Rotation(0 if s>0 else math.pi,4,'Z')@Matrix.Rotation(math.radians(100 if up else 0),4,'X')
for k,y in enumerate(GY):
    put('gbase',(0,y,ZD)); a=-38 if OPEN else 0; T=Matrix.Translation((0,y,ZD))@Matrix.Rotation(math.radians(a),4,'Z')
    for n in('gturret','shutR','shutL','gbarrel'):
        o=put(n,(0,0,0)); s=.27 if OPEN else 0; o.matrix_world=T@(Matrix.Translation((s if n=='shutR' else -s if n=='shutL' else 0,0,0)) if n!='gbarrel' else Matrix.Translation((0,.1,.95))@Matrix.Rotation(math.radians(14 if OPEN else 0),4,'X')@Matrix.Translation((0,0 if OPEN else -2.4,0)))
put('Boat',(0,-49.2,1.15),5)
def mt(n): return bpy.data.materials.get(n) or bpy.data.materials.new(n)
def ker(x,y,z): bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=.17,depth=.5,location=(x,y,z+.27)); bpy.context.object.data.materials.append(mt('suit')); bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=10,radius=.25,location=(x,y,z+.75)); bpy.context.object.data.materials.append(mt('suit'))
[ker(*p) for p in((3.6,18,ZD),(5.2,0,ZD),(-3.5,-40,ZD),(1.05,4.2,D1),(1.3,1.0,D1),(1.5,4.2,F1),(-1.6,-7.6,F1),(1.5,-24,FH),(-1.6,-45.5,1.1))]
C=dict(hull=(.52,.55,.58),deck=(.30,.31,.33),bulk=(.4,.4,.42),hatch=(.34,.35,.37),grey=(.45,.47,.49),dark=(.16,.17,.18),black=(.05,.05,.05),bronze=(.72,.52,.24),skin=(.58,.61,.64),panel=(.55,.58,.6),glass=(.10,.2,.28),lino=(.32,.36,.4),ceil=(.85,.85,.82),orange=(.85,.42,.12),lamp=(1,.96,.8),tread=(.28,.29,.3),metal=(.6,.6,.62),screen=(.05,.35,.4),seat=(.15,.17,.2),cream=(.85,.83,.76),bunk=(.4,.25,.2),frame=(.40,.42,.44),array=(.48,.51,.54),suit=(.95,.62,.2),white=(.8,.8,.8))
for m in bpy.data.materials: m.diffuse_color=(*C.get(m.name.split('.')[0],(1,0,1)),1); m.use_backface_culling=True
sc=bpy.context.scene; sc.render.engine='BLENDER_WORKBENCH'; sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='MATERIAL'; sh.show_cavity=True; sh.cavity_type='BOTH'; sh.show_backface_culling=True; sh.show_shadows=True
wd=bpy.data.worlds.new('w'); wd.color=(.80,.84,.88); sc.world=wd; c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_end=900; c.data.clip_start=.03
bpy.ops.mesh.primitive_plane_add(size=1500,location=(0,0,0)); sea=bpy.context.object; sea.data.materials.append(mt('sea')); mt('sea').diffuse_color=(.16,.30,.40,1)
V=dict(door=((13,8,6.2),(4,1,5.3),40),gun=((9,40,9),(0,30,6),40),bow=((52,92,24),(0,6,2),42),stern=((-40,-104,26),(0,-8,2),42),side=((160,0,5),(0,0,6),0),fore=((22,48,13),(0,20,6),32),aft=((-15,-76,8),(0,-46,4),36),top=((0,0,200),(0,0,0),0),bridge=((0,-3.4,D1+1.1),(0,8,D1+.6),16),ops=((0,1.3,F1+1.3),(0,7,F1+.4),15),mess=((-3.2,-11,F1+1.4),(1.5,-5,F1+.5),15),hangar=((0,-41,ZD+2),(0,-22,7),24),bay=((0,-63,2.6),(0,-46,2.2),26),under=((40,-80,-16),(0,-20,0),40))
for v in sys.argv[sys.argv.index('--')+1].split(','):
    p,t,l=V[v]; c.location=p; c.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler(); c.data.type='ORTHO' if not l else 'PERSP'; c.data.ortho_scale=116; c.data.lens=l or 35; sea.hide_render=v=='under'
    sc.render.resolution_x,sc.render.resolution_y=(1000,300) if v=='side' else (1000,620); sc.render.filepath=f'{H}/look_{v}.png'; bpy.ops.render.render(write_still=True)
