import bpy,sys,math,os; from mathutils import Vector; H='D:/KSP_Dev/blender/fighter'; bpy.ops.wm.open_mainfile(filepath=H+'/fighter.blend'); sc=bpy.context.scene
def M(n,glass=False):
    m=bpy.data.materials.new(n); m.use_nodes=True; nt=m.node_tree; b=next(q for q in nt.nodes if q.type=='BSDF_PRINCIPLED')
    t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(H+'/Fighter.png'); t.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(t.outputs[0],b.inputs['Base Color'])
    q=nt.nodes.new('ShaderNodeTexImage'); q.image=bpy.data.images.load(H+'/Fighter_NRM.png'); q.image.colorspace_settings.name='Non-Color'; k=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(q.outputs[0],k.inputs['Color']); nt.links.new(k.outputs[0],b.inputs['Normal'])
    b.inputs['Roughness'].default_value=.12 if glass else .5; b.inputs['Metallic'].default_value=.55 if glass else .15; return m
m,g=M('M'),M('G',True)
for o in [o for o in bpy.data.objects if o.type=='MESH']:
    o.location=(0,0,0); o.data.materials.clear(); o.data.materials.append(g if o.name=='Canopy' else m)
    if o.name in('Wing','Slat','Flap','Aileron','Stab','Fin','Rudder'):
        q=o.copy(); q.data=o.data.copy(); sc.collection.objects.link(q); q.scale=(-1,1,1)
sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=32
w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.62,.70,.78,1); bg.inputs[1].default_value=.9
l=bpy.data.lights.new('s','SUN'); l.energy=3.5; l.angle=.05; o=bpy.data.objects.new('s',l); o.rotation_euler=(math.radians(38),math.radians(-15),math.radians(150)); sc.collection.objects.link(o)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; sc.render.resolution_x,sc.render.resolution_y=1100,700
for n,p,t,L in(('a',(9,13,5.5),(0,.3,0),42),('b',(-10,-13,5),(0,-.5,0),42),('c',(0,.2,21),(0,.2,0),42),('d',(16,.2,.6),(0,.2,.2),42),('e',(0,17,1.2),(0,0,.1),50),('f',(8,9,-6),(0,.2,0),42)):
    p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.data.lens=L
    if n=='c': c.rotation_euler=(0,0,math.radians(-90))
    sc.render.filepath=f'{H}/v_{n}.png'; bpy.ops.render.render(write_still=True)
