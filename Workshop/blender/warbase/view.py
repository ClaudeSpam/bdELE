import bpy,sys,os,math; H='D:/KSP_Dev/blender/warbase'; from mathutils import Matrix,Vector
A=sys.argv[sys.argv.index('--')+1:]; q=A[0]=='quick'; bpy.ops.wm.open_mainfile(filepath=H+('/quick.blend' if q else '/warbase.blend')); sc=bpy.context.scene
COL=dict(conc=(.45,.44,.41),conc2=(.36,.35,.33),slab=(.30,.30,.29),camo=(.16,.19,.12),earth=(.14,.20,.07),inner=(.55,.55,.52),rib=(.4,.4,.38),steel=(.25,.26,.27),metal=(.45,.46,.47),dark=(.03,.03,.03),lamp=(1,.95,.8),door=(.18,.22,.16),yellow=(.8,.55,.05),red=(.6,.05,.04),white=(.75,.75,.72),glass=(.35,.23,.05),sand=(.42,.35,.22),sign=(.1,.12,.1),signX=(.8,.4,.03),flag=(.1,.4,.1),grid=(.2,.21,.2),crateG=(.12,.17,.09),crateY=(.5,.38,.08),tool=(.5,.08,.05))
if q:
    for m in bpy.data.materials:
        m.use_nodes=True; m.use_backface_culling=True; m.node_tree.nodes.clear(); o=m.node_tree.nodes.new('ShaderNodeOutputMaterial'); b=m.node_tree.nodes.new('ShaderNodeBsdfPrincipled'); m.node_tree.links.new(b.outputs[0],o.inputs[0]); n=m.name.split('.')[0]; b.inputs['Base Color'].default_value=(*COL.get(n,(1,0,1)),1); b.inputs['Roughness'].default_value=.7
        if n=='lamp': b.inputs['Emission Color'].default_value=(1,.95,.8,1); b.inputs['Emission Strength'].default_value=3
else:
    tx=H+'/WarBase'; m=bpy.data.materials.new('T'); m.use_nodes=True; m.use_backface_culling=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); i=nt.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(tx+'.png'); i.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(i.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.75
    n=nt.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(tx+'_NRM.png'); n.image.colorspace_settings.name='Non-Color'; k=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs[0],k.inputs['Color']); nt.links.new(k.outputs[0],b.inputs['Normal'])
P=dict(Shelter=(0,0,0),Command=(38,4,0),Radar=(66,-6,0),RadarSpin=(66,-6,0),Fuel=(-34,-2,0),Ammo=(-60,-2,0),Wall=(20,14,0),Tower=(-18,14,0))
for o in list(bpy.data.objects):
    if o.type!='MESH': continue
    o.location=P[o.name]
    if not q: [setattr(s,'material',m) for s in o.material_slots]
sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=16; w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.42,.55,.75,1); bg.inputs[1].default_value=.8; sc.view_settings.view_transform='Standard'
l=bpy.data.lights.new('s','SUN'); l.energy=3.2; l.angle=.01; o=bpy.data.objects.new('s',l); o.rotation_euler=(-.75,.45,.3); sc.collection.objects.link(o)
bpy.ops.mesh.primitive_plane_add(size=600,location=(0,0,0)); gm=bpy.data.materials.new('g'); gm.use_nodes=True; next(n for n in gm.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.12,.19,.07,1); bpy.context.object.data.materials.append(gm)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; sc.render.resolution_x,sc.render.resolution_y=1000,600
for nme,p,t,L in(('a',(-5,75,26),(3,0,3),26),('b',(10,30,5),(0,0,3.5),30),('c',(48,34,12),(39,2,4),32),('d',(80,20,14),(66,-6,10),32),('e',(-40,28,12),(-46,0,2),28),('f',(-3,-2,3),(0,-24,2.5),20)):
    if len(A)>1 and nme not in A[1]: continue
    p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.data.lens=L; sc.render.filepath=f'{H}/v_{nme}.png'; bpy.ops.render.render(write_still=True)
