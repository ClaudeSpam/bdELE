"""Quick grey pictures of everything, folded pieces shown open and shut."""
import bpy,sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); from mathutils import Matrix as M,Vector as V
bpy.ops.wm.read_factory_settings(use_empty=True); D={}
for s in('big','small'):
    if not os.path.exists(f'{H}/pv_{s}.blend'): continue
    with bpy.data.libraries.load(f'{H}/pv_{s}.blend') as (a,b): b.objects=list(a.objects)
    for o in b.objects: D[o.name]=o
def put(n,m): o=D[n].copy(); bpy.context.collection.objects.link(o); o.matrix_world=m
T=M.Translation; r=lambda d,a:M.Rotation(math.radians(d),4,a)
def pet(n,base,R,y,deg):
    for i in range(4): put(n,base@r(-(0+90*i) if n=='petalK' else -(45+90*i),'Y')@T((0,y,R))@r(-deg,'X'))
def kerb(x,y,z=0):
    for a in((bpy.ops.mesh.primitive_cylinder_add,dict(vertices=12,radius=.17,depth=.5,location=(x,y,z+.27))),(bpy.ops.mesh.primitive_uv_sphere_add,dict(segments=16,ring_count=10,radius=.25,location=(x,y,z+.75)))): a[0](**a[1]); bpy.context.object.data.materials.append(bpy.data.materials.get('suit') or bpy.data.materials.new('suit'))
def night(b,fold): put('Night',b); put('wingR',b@T((.15,-.35,.255))@r(-fold,'Z')); put('wingL',b@T((-.15,-.35,.262))@r(fold,'Z'))
_m=T((0,0,1.9+8.02))@r(90,'X'); put('ICBM',_m); put('Stage1',_m); _m=T((10,0,1.9+8.02))@r(90,'X'); put('Stage1',_m); put('ICBM',T((10,0,3+8.02))@r(90,'X')); put('Stand',M()); kerb(-2.6,-2.4)
b=T((30,0,1.3)); put('King',b); pet('petalK',b,1.0,.35,8); b=T((34,0,1.3)); put('King',b); pet('petalK',b,1.0,.35,62); kerb(32,4)
night(T((60,0,1)),0); night(T((62.6,0,1)),84); put('Fire',T((64.6,0,1))); put('Ember',T((66.0,0,1))); b=T((67.4,0,1)); put('Anvil',b); pet('petalA',b,.30,.18,0); b=T((69.2,0,1)); put('Anvil',b); pet('petalA',b,.30,.18,65); kerb(65.3,3.0)
C=dict(olive=(.34,.37,.27),cream=(.80,.79,.72),dark=(.13,.14,.15),black=(.02,.02,.02),grey=(.45,.47,.49),metal=(.62,.62,.63),orange=(.82,.40,.12),steel=(.38,.42,.46),red=(.65,.12,.08),char=(.17,.18,.20),glass=(.1,.3,.4),suit=(.95,.75,.2))
for m in bpy.data.materials: m.diffuse_color=(*C.get(m.name.split('.')[0],(1,0,1)),1)
sc=bpy.context.scene; sc.render.engine='BLENDER_WORKBENCH'; sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='MATERIAL'; sh.show_cavity=True; sh.cavity_type='BOTH'; sh.show_backface_culling=True; sh.show_shadows=True
w=bpy.data.worlds.new('w'); w.color=(.80,.84,.88); sc.world=w; c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c
for n,p,t,l in(('icbm',(-13,-17,9),(1,0,9),27),('stand',(-5.5,-6.5,3.4),(.6,0,2.2),35),('split',(5.5,-6.5,11.5),(10,0,9.7),32),('nose',(-4,-6,17.5),(0,0,15.3),35),('king',(24,-9.5,5.2),(32,0,1.2),36),('small',(58,-8.5,5.6),(64.6,0,.9),34),('front',(71.5,8.5,4.2),(64.4,0,.9),34)):
    c.location=p; c.rotation_euler=(V(t)-V(p)).to_track_quat('-Z','Y').to_euler(); c.data.lens=l; sc.render.resolution_x,sc.render.resolution_y=1000,620; sc.render.filepath=f'{H}/l_{n}.png'; bpy.ops.render.render(write_still=True)
