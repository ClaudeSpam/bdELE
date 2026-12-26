"""Renders a kit model with its paint. args: folder blend texture out views... ; each view is name:px,py,pz:ax,ay,az:lens"""
import bpy,sys,math; from mathutils import Vector
a=sys.argv[sys.argv.index('--')+1:]; D,bl,tx=a[:3]; bpy.ops.wm.open_mainfile(filepath=f'{D}/{bl}.blend'); sc=bpy.context.scene
m=bpy.data.materials.new('M'); m.use_nodes=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
def img(p,nc=False):
    n=nt.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(p); n.image.alpha_mode='CHANNEL_PACKED'
    if nc: n.image.colorspace_settings.name='Non-Color'
    return n
t=img(f'{D}/{tx}.png'); nt.links.new(t.outputs[0],b.inputs['Base Color']); n=img(f'{D}/{tx}_NRM.png',True); nm=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs[0],nm.inputs['Color']); nt.links.new(nm.outputs[0],b.inputs['Normal'])
r=nt.nodes.new('ShaderNodeMath'); r.operation='MULTIPLY_ADD'; r.inputs[1].default_value=-.6; r.inputs[2].default_value=.72; nt.links.new(t.outputs[1],r.inputs[0]); nt.links.new(r.outputs[0],b.inputs['Roughness']); m.use_backface_culling=True
import json,os
place=json.load(open(f'{D}/place.json')).get(bl,{}) if os.path.exists(f'{D}/place.json') else {}
for o in [o for o in bpy.data.objects if o.type=='MESH']:
    o.data.materials.clear(); o.data.materials.append(m)
    for i,(p,rz) in enumerate(place.get(o.name,[])):
        q=o if i==0 else o.copy(); q.location=p; q.rotation_euler=(0,0,math.radians(rz)); i and sc.collection.objects.link(q)
sc.render.engine=next(e for e in('BLENDER_EEVEE','BLENDER_EEVEE_NEXT') if e in [x.identifier for x in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] or e=='BLENDER_EEVEE'); sc.eevee.taa_render_samples=24
w=bpy.data.worlds.new('sky'); w.use_nodes=True; sc.world=w; bg=next((x for x in w.node_tree.nodes if x.type=='BACKGROUND'),None); bg.inputs[0].default_value=(.60,.70,.78,1); bg.inputs[1].default_value=.8
inside='inside' in a
if not inside:
    s=bpy.data.lights.new('s','SUN'); s.energy=3.2; s.angle=.05; o=bpy.data.objects.new('s',s); o.rotation_euler=(math.radians(42),math.radians(-8),math.radians(150)); sc.collection.objects.link(o)
    g=bpy.data.meshes.new('g'); g.from_pydata([(-30,-30,-9),(30,-30,-9),(30,30,-9),(-30,30,-9)],[],[(0,1,2,3)]); o=bpy.data.objects.new('g',g); sc.collection.objects.link(o); gm=bpy.data.materials.new('g'); gm.diffuse_color=(.4,.42,.4,1); g.materials.append(gm)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_start=.02; sc.render.resolution_x,sc.render.resolution_y=960,640
for v in a[3:]:
    if ':' not in v: continue
    n,p,t,l=v.split(':'); p,t=[Vector(map(float,q.split(','))) for q in(p,t)]; c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.data.lens=float(l); sc.render.filepath=f'{D}/v_{n}.png'; bpy.ops.render.render(write_still=True)
