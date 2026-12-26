import bpy,math,sys,os
from mathutils import Vector
H=os.path.dirname(os.path.abspath(__file__)); bpy.ops.wm.open_mainfile(filepath=H+'/stormshadow.blend')
sc=bpy.context.scene; m=bpy.data.materials['StormShadow']; m.use_backface_culling=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(H+'/StormShadow.png'); t.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(t.outputs[0],b.inputs['Base Color'])
n=nt.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(H+'/StormShadow_NRM.png'); n.image.colorspace_settings.name='Non-Color'
nm=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs[0],nm.inputs['Color']); nt.links.new(nm.outputs[0],b.inputs['Normal']); b.inputs['Roughness'].default_value=.48
sc.render.engine=next(e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items if 'EEVEE' in e.identifier) if any('EEVEE' in e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items) else 'BLENDER_EEVEE'
w=sc.world; w.use_nodes=True; bg=next(x for x in w.node_tree.nodes if x.type=='BACKGROUND') if any(x.type=='BACKGROUND' for x in w.node_tree.nodes) else None
if bg: bg.inputs[0].default_value=(.62,.72,.68,1); bg.inputs[1].default_value=.75
else: w.color=(.5,.58,.55)
for loc,e,s in(((-4,5,7),500,4),((-6,2,-3),160,5),((5,-4,4),250,4)):
    l=bpy.data.lights.new('a','AREA'); l.energy=e; l.size=s; o=bpy.data.objects.new('a',l); o.location=loc; o.rotation_euler=(-Vector(loc)).to_track_quat('-Z','Y').to_euler(); sc.collection.objects.link(o)
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam
def shot(name,pos,at,lens,res=(1400,933)):
    cam.location=pos; cam.rotation_euler=(Vector(at)-Vector(pos)).to_track_quat('-Z','Y').to_euler(); cam.data.lens=lens; sc.render.resolution_x,sc.render.resolution_y=res; sc.render.filepath=H+f'/r_{name}.png'; bpy.ops.render.render(write_still=True)
sc.eevee.taa_render_samples=32
V={'photo':((-6.6,3.4,-1.5),(0,.05,0),58),'top':((4,3.5,3.6),(0,0,0),36),'intake':((-1.9,1.9,-1.1),(0,-.1,-.1),40),'tail':((-2.6,-4.6,1.0),(0,-1.7,0),45)}
for k in (sys.argv[sys.argv.index('--')+1:] or V): shot(k,*V[k])
