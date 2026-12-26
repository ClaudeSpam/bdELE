"""textured ship on water. pvs.py -- prefix view,view"""
import bpy,sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H]; from lines import *; from mathutils import Matrix,Vector
bpy.ops.wm.read_factory_settings(use_empty=True); A=sys.argv[sys.argv.index('--')+1:]; sc=bpy.context.scene
AT=dict(propR=(2.35,-37.7,-2.6),propL=(-2.35,-37.7,-2.6),rudder=(0,-40.0,0),Dome=(0,35.6,-3.7),radar=(0,1.15,15.57),hdoor=(0,-25.45,3.9))
for f,t in(('hull','ShipHull'),('house','ShipHouse'),('top','ShipTop'),('hangar','ShipHangar')):
    with bpy.data.libraries.load(f'{H}/{f}.blend') as (a,b): b.objects=list(a.objects)
    m=bpy.data.materials.new(t); m.use_nodes=True; m.use_backface_culling=True; nt=m.node_tree; b_=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); b_.inputs['Roughness'].default_value=.6
    i=nt.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(f'{H}/{t}.png'); i.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(i.outputs[0],b_.inputs['Base Color']); n=nt.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(f'{H}/{t}_NRM.png'); n.image.colorspace_settings.name='Non-Color'; k=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs[0],k.inputs['Color']); nt.links.new(k.outputs[0],b_.inputs['Normal'])
    for o in b.objects:
        if o.type!='MESH': continue
        sc.collection.objects.link(o); o.location=AT.get(o.name.split('.')[0],(0,0,0))
        for sl in o.material_slots: sl.material=m
sc.render.engine='BLENDER_EEVEE'; w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.50,.62,.78,1); bg.inputs[1].default_value=.8; sc.view_settings.view_transform='Standard'
l=bpy.data.lights.new('s','SUN'); l.energy=3.0; l.angle=.01; o=bpy.data.objects.new('s',l); o.rotation_euler=(.9,.25,2.3 if 0 else -.35); sc.collection.objects.link(o)
bpy.ops.mesh.primitive_plane_add(size=1500,location=(0,0,-.05)); gm=bpy.data.materials.new('g'); gm.use_nodes=True; q=next(n for n in gm.node_tree.nodes if n.type=='BSDF_PRINCIPLED'); q.inputs['Base Color'].default_value=(.03,.09,.13,1); q.inputs['Roughness'].default_value=.35; bpy.context.object.data.materials.append(gm)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_end=2000; sc.render.resolution_x,sc.render.resolution_y=1100,680
V=dict(tran=((-8,-64,7),(0,-41,2.4),48),all=((44,-74,20),(0,-4,3),40),mid=((30,-16,9),(0,-3,4.8),36),bow=((30,62,12),(0,12,4),42))
for v in A[1].split(','): p,t,L=V[v]; p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.data.lens=L; sc.render.filepath=f'{H}/{A[0]}_{v}.png'; bpy.ops.render.render(write_still=True)
