"""Painted pictures. args: shots (comma list)"""
import bpy,sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); from mathutils import Matrix as M,Vector as V
SH=sys.argv[sys.argv.index('--')+1].split(','); bpy.ops.wm.read_factory_settings(use_empty=True); D={}; T=M.Translation; r=lambda d,a:M.Rotation(math.radians(d),4,a)
for s in('big','small'):
    with bpy.data.libraries.load(f'{H}/{s}.blend') as (a,b): b.objects=[o for o in a.objects]
    m=bpy.data.materials.new('T'+s); m.use_nodes=True; n=m.node_tree; b_=n.nodes['Principled BSDF']; i=n.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(f'{H}/Nuke{s.title()}.png'); i.image.alpha_mode='CHANNEL_PACKED'; n.links.new(i.outputs[0],b_.inputs['Base Color'])
    k=n.nodes.new('ShaderNodeTexImage'); k.image=bpy.data.images.load(f'{H}/Nuke{s.title()}_NRM.png'); k.image.colorspace_settings.name='Non-Color'; q=n.nodes.new('ShaderNodeNormalMap'); n.links.new(k.outputs[0],q.inputs['Color']); n.links.new(q.outputs[0],b_.inputs['Normal']); mr=n.nodes.new('ShaderNodeMapRange'); mr.inputs[3].default_value=.75; mr.inputs[4].default_value=.3; n.links.new(i.outputs[1],mr.inputs[0]); n.links.new(mr.outputs[0],b_.inputs['Roughness'])
    for o in b.objects:
        if o and o.type=='MESH': o.data.materials.clear(); o.data.materials.append(m); D[o.name]=o; [setattr(p,'material_index',0) for p in o.data.polygons]
def flat(n,c,ro=.7):
    m=bpy.data.materials.new(n); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=ro; return m
suit=flat('s',(.85,.42,.10)); head=flat('h',(.32,.55,.14)); floor=flat('f',(.30,.31,.32),.9)
def put(n,m): o=D[n].copy(); bpy.context.collection.objects.link(o); o.matrix_world=m
def pet(n,b,R,y,d):
    for i in range(4): put(n,b@r(-(90*i+(0 if n=='petalK' else 45)),'Y')@r(90,'Y')@T((0,y,R))@r(-d,'X'))
def ker(x,y,z=0):
    bpy.ops.mesh.primitive_cylinder_add(vertices=24,radius=.17,depth=.5,location=(x,y,z+.27)); bpy.context.object.data.materials.append(suit); bpy.ops.mesh.primitive_uv_sphere_add(segments=32,ring_count=20,radius=.25,location=(x,y,z+.75)); bpy.context.object.data.materials.append(head); bpy.ops.object.shade_smooth()
def night(b,f): put('Night',b); put('wingR',b@T((.15,-.35,.246))@r(-f,'Z')); put('wingL',b@T((-.15,-.35,.290))@r(f,'Z'))
def king(b,d): put('King',b); pet('petalK',b,1.0,.35,d)
def anvil(b,d): put('Anvil',b); pet('petalA',b,.30,.18,d)
sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.samples=20; sc.cycles.use_denoising=True; sc.render.resolution_x,sc.render.resolution_y=1280,800
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.55,.68,.85,1); w.node_tree.nodes['Background'].inputs[1].default_value=.75
su=bpy.data.objects.new('sun',bpy.data.lights.new('sun','SUN')); sc.collection.objects.link(su); su.data.energy=3.6; su.data.angle=.02; su.rotation_euler=(math.radians(48),0,math.radians(-38)); c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c
sc.view_settings.view_transform='AgX'
bpy.ops.mesh.primitive_plane_add(size=600); bpy.context.object.data.materials.append(floor)
m=T((0,0,9.92))@r(90,'X'); put('ICBM',m); put('Stage1',m); put('Stand',M()); ker(-2.9,-1.5)
m=T((100,0,40))@r(90,'X')@T((0,1.6,0)); put('ICBM',m@T((0,1.4,0))); put('Stage1',m)
king(T((30,0,1.35)),0); king(T((34.2,.4,1.35)),64); ker(32.1,3.4)
b=(60,62.6,64.7,66.2,67.8,69.9); night(T((b[0],0,1)),0); night(T((b[1],0,1)),88); put('Fire',T((b[2],0,1))); put('Ember',T((b[3],0,1))); anvil(T((b[4],0,1)),0); anvil(T((b[5],0,1)),66); ker(65.5,3.0)
V_=dict(icbm=((-12,-23,6),(1.0,0,9.3),32),base=((-4.6,-6.2,3.0),(.5,0,2.9),32),nose=((-4.4,-5.4,17.2),(0,0,14.6),34),split=((107,-9,42.5),(100,0,39.4),36),king=((25.2,-8.8,4.2),(32.2,0,1.2),36),kingf=((26.5,10,3.6),(32.2,0,1.3),38),cruise=((57.6,-6.2,3.9),(62.4,.1,.8),34),cruisef=((67.5,6.6,3.0),(63.2,.4,.8),36),bombs=((71.8,-5.4,3.2),(68,0,.9),36),bombsf=((71.6,5.6,2.6),(67.6,.4,.9),38))
for n in SH:
    p,t,l=V_[n]; c.location=p; c.rotation_euler=(V(t)-V(p)).to_track_quat('-Z','Y').to_euler(); c.data.lens=l; sc.render.filepath=f'{H}/h_{n}.png'; bpy.ops.render.render(write_still=True)
