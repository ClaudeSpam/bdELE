"""Quick shaded views of the assembled ship. args: views"""
import bpy,sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H]; from lines import *;  from mathutils import Matrix,Vector
bpy.ops.wm.read_factory_settings(use_empty=True); D={}
for f in('hull','house','arms'):
    with bpy.data.libraries.load(f'{H}/pv_{f}.blend') as (a,b): b.objects=list(a.objects)
    for o in b.objects: D[o.name.split('.')[0]]=o
def put(n,p,r=0,ax='X'):
    o=D[n]; o=o if not o.users_collection else o.copy(); bpy.context.collection.objects.link(o); o.matrix_world=Matrix.Translation(p)@Matrix.Rotation(math.radians(r),4,ax); return o
OPEN='open' in sys.argv; IX,IY=ISL
def pose(n,M): o=put(n,(0,0,0)); o.matrix_world=M; return o
R=lambda a,ax='X': Matrix.Rotation(math.radians(a),4,ax); T=Matrix.Translation
for n in NAMES+['HullGlass']: n in D and put(n,(0,0,0))
for n in('House','HouseGlass','Bridge','BridgeGlass','Mast'): n in D and put(n,(IX,IY,ZD))
[put(f'odoor{i}',(IX,IY+(1.1 if OPEN and i<3 else 0),ZD)) for i in(1,2,3)]; put('radar',(IX,IY+1.0,ZD+ZM+.35),25,'Z')
pose('gate',T((0,-80,ZC-.03))@R(-100 if OPEN else 0)@T((0,80,-ZC+.03)))
for s,n in((1,'propR'),(-1,'propL')): put(n,(s*7.4,-77.05,-3.7)); put('rudder',(s*7.4,-79,0))
for k,(x,y) in enumerate(LIFT): put('Guides',(x,y,ZD)); put('Platform',(x,y,ZD-(6-.0 if OPEN and k==1 else 0)))
def lc(x,y,z,a): M=T((x,y,z)); pose('Craft',M); 'CraftGlass' in D and pose('CraftGlass',M); pose('bowramp',M@T((0,11.5,.92))@R(-a))
lc(0,-56,FW+.98,0); lc(0,-118,0,100) if OPEN else lc(-34,-60,0,0)
def mt(n): return bpy.data.materials.get(n) or bpy.data.materials.new(n)
def ker(x,y,z): bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=.17,depth=.5,location=(x,y,z+.27)); bpy.context.object.data.materials.append(mt('suit')); bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=10,radius=.25,location=(x,y,z+.75)); bpy.context.object.data.materials.append(mt('suit'))
[ker(*p) for p in((9,30,ZD),(-6,0,ZD),(4,-50,ZD),(IX+.9,IY+8.3,ZD+D1),(IX-.9,IY-7,ZD+F1),(5,0,FV),(-6,-10,FV),(4.8,-31,FW))]
C=dict(hull=(.52,.55,.58),deck=(.30,.31,.33),bulk=(.4,.4,.42),hatch=(.34,.35,.37),grey=(.45,.47,.49),dark=(.16,.17,.18),black=(.05,.05,.05),bronze=(.72,.52,.24),skin=(.58,.61,.64),panel=(.55,.58,.6),glass=(.10,.2,.28),lino=(.32,.36,.4),ceil=(.85,.85,.82),orange=(.85,.42,.12),lamp=(1,.96,.8),tread=(.28,.29,.3),metal=(.6,.6,.62),screen=(.05,.35,.4),seat=(.15,.17,.2),cream=(.85,.83,.76),bunk=(.4,.25,.2),frame=(.40,.42,.44),array=(.48,.51,.54),net=(.35,.36,.37),yellow=(.85,.68,.15),door=(.5,.53,.56),win=(.1,.2,.28),suit=(.95,.62,.2),white=(.8,.8,.8))
for m in bpy.data.materials: m.diffuse_color=(*C.get(m.name.split('.')[0],(1,0,1)),1); m.use_backface_culling=True
sc=bpy.context.scene; sc.render.engine='BLENDER_WORKBENCH'; sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='MATERIAL'; sh.show_cavity=True; sh.cavity_type='BOTH'; sh.show_backface_culling=True; sh.show_shadows=True
wd=bpy.data.worlds.new('w'); wd.color=(.80,.84,.88); sc.world=wd; c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_end=900; c.data.clip_start=.03
bpy.ops.mesh.primitive_plane_add(size=1500,location=(0,0,0)); sea=bpy.context.object; sea.data.materials.append(mt('sea')); mt('sea').diffuse_color=(.16,.30,.40,1)
V=dict(bow=((70,130,42),(0,4,3),42),stern=((-62,-150,40),(0,-12,3),42),side=((230,0,6),(0,0,6),0),top=((0,0,200),(0,0,0),0),isl=((-22,40,20),(11,10,13),36),aft=((-16,-122,9),(0,-70,4),34),well=((0,-79,5.6),(0,-30,2.5),20),veh=((-7,-16,6.2),(1,30,4),20),vaft=((3,44,6.5),(0,-20,3),20),bridge=((IX,IY-4,ZD+D1+1.2),(IX,IY+8,ZD+D1+.6),16),room=((IX,IY-11,ZD+F1+1.4),(IX,IY,ZD+F1+.6),16),stairs=((-4,-26,7),(8,-9,5),24),lift=((-22,22,22),(-2,6,6),34),lcraft=((18,-92,12),(0,-116,1),40),under=((60,-120,-24),(0,-30,0),40))
for v in sys.argv[sys.argv.index('--')+1].split(','):
    p,t,l=V[v]; c.location=p; c.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler(); c.data.type='ORTHO' if not l else 'PERSP'; c.data.ortho_scale=168; c.data.lens=l or 35; sea.hide_render=v=='under'
    sc.render.resolution_x,sc.render.resolution_y=(1000,300) if v=='side' else (1000,620); sc.render.filepath=f'{H}/look_{v}.png'; bpy.ops.render.render(write_still=True)
