"""Quick look at the assembled ship. args: views"""
import bpy,sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H]; from lines import *; from mathutils import Matrix,Vector
bpy.ops.wm.read_factory_settings(use_empty=True); T=Matrix.Translation; D={}
for f in('hull','house','top','hangar'):
    if os.path.exists(f'{H}/pv_{f}.blend'):
        with bpy.data.libraries.load(f'{H}/pv_{f}.blend') as (a,b): b.objects=list(a.objects)
        for o in b.objects: D[o.name.split('.')[0]]=o
AT=dict(propR=(2.35,-37.7,-2.6),propL=(-2.35,-37.7,-2.6),rudder=(0,-40.0,0),Dome=(0,35.6,-3.7),radar=(0,1.15,15.57),hdoor=(0,-25.45,3.9))
for n,o in D.items():
    if n=='hdoor' and 'open' in sys.argv: continue
    bpy.context.collection.objects.link(o); o.matrix_world=T(AT.get(n,(0,0,0)))
def mt(n): return bpy.data.materials.get(n) or bpy.data.materials.new(n)
def ker(x,y,z):
    bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=.17,depth=.5,location=(x,y,z+.27)); bpy.context.object.data.materials.append(mt('suit')); bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=10,radius=.25,location=(x,y,z+.75)); bpy.context.object.data.materials.append(mt('suit'))
[ker(*p) for p in((3.6,12,deck(12)),(-3,20,deck(20)),(0,3.2,D1),(1.9,1.0,D1),(-4.5,1,D1),(4.4,-5,D1),(1.9,4.4,4.06),(-1.8,-5.6,4.06),(2,-19,3.9),(-2,-31,3.8),(0,-38,3.8),(0,-1.2,5.2))]
C=dict(hull=(.62,.64,.66),deck=(.30,.31,.33),bulk=(.4,.4,.42),white=(.85,.85,.85),grey=(.5,.52,.54),dark=(.16,.17,.18),black=(.05,.05,.05),bronze=(.72,.52,.24),dome=(.35,.10,.08),net=(.45,.45,.45),skin=(.74,.75,.76),panel=(.55,.58,.6),glass=(.12,.28,.38),lino=(.32,.36,.4),ceil=(.85,.85,.82),door=(.6,.62,.64),orange=(.85,.42,.12),lamp=(1,.96,.8),tread=(.28,.29,.3),metal=(.6,.6,.62),screen=(.05,.35,.4),seat=(.15,.17,.2),cream=(.85,.83,.76),bunk=(.4,.25,.2),frame=(.6,.6,.58),array=(.68,.69,.68),suit=(.95,.62,.2),lid=(.76,.77,.78))
for m in bpy.data.materials: m.diffuse_color=(*C.get(m.name.split('.')[0],(1,0,1)),1); m.use_backface_culling=True
sc=bpy.context.scene; sc.render.engine='BLENDER_WORKBENCH'; sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='MATERIAL'; sh.show_cavity=True; sh.cavity_type='BOTH'; sh.show_backface_culling=True; sh.show_shadows=True
wd=bpy.data.worlds.new('w'); wd.color=(.80,.84,.88); sc.world=wd; c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_end=900; c.data.clip_start=.03
V=dict(tran=((-7,-62,5.5),(0,-41,1.8),45),tranlow=((6,-55,1.2),(0,-41,1.8),32),midside=((30,-14,9),(0,-4,4.6),36),foreq=((24,38,9),(0,14,3.5),36),bow=((52,78,26),(0,2,3),42),stern=((-46,-82,24),(0,-4,3),42),side=((120,0,3),(0,0,4),0),bridge=((13,26,12),(0,3,7),35),helm=((0,-1.6,D1+1.0),(0,8,D1+.7),16),helm2=((2.9,5.0,D1+1.3),(-2,-2,D1+.4),15),ops=((0,2.3,4.06+1.2),(0,8,4.5),15),mess=((-1.8,-8.4,5.4),(1.5,-2,4.6),15),hangar=((0,-32,5.6),(0,-14,5.2),22),under=((26,-62,-9),(0,-32,-1),40),walk=((4.6,20,deck(20)+1.0),(2.4,6,5.6),20))
for v in sys.argv[sys.argv.index('--')+1].split(','):
    p,t,l=V[v]; c.location=p; c.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler(); c.data.type='ORTHO' if not l else 'PERSP'; c.data.ortho_scale=90; c.data.lens=l or 35; sc.render.resolution_x,sc.render.resolution_y=1000,620; sc.render.filepath=f'{H}/look_{v}.png'; bpy.ops.render.render(write_still=True)
