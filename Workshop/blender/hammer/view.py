import bpy,sys,os,math; H='D:/KSP_Dev/blender/hammer'; sys.path.insert(0,H); from shape import *; from mathutils import Matrix,Vector
A=sys.argv[sys.argv.index('--')+1:]; q=A[0]=='quick'; bpy.ops.wm.open_mainfile(filepath=H+('/quick.blend' if q else '/hammer.blend')); sc=bpy.context.scene
COL=dict(edge=(.25,.27,.30),wing=(.13,.145,.17),fin=(.13,.145,.17),lens=(.1,.4,.9),body=(.13,.145,.17),under=(.10,.11,.13),panel=(.18,.20,.23),frame=(.05,.05,.06),glass=(.45,.30,.06),lip=(.25,.27,.30),duct=(.03,.03,.03),black=(.01,.01,.01),nozzle=(.22,.21,.20),burner=(.04,.04,.04),bay=(.7,.7,.65),bayrib=(.5,.5,.45),rail=(.05,.05,.06),orange=(.8,.3,.04),metal=(.5,.5,.5),steel=(.45,.46,.48),chrome=(.7,.7,.7),tyre=(.02,.02,.02),hub=(.5,.5,.5),strip=(.5,.6,.25),radome=(.08,.09,.10),lamp=(.9,.9,.8),dark=(.04,.04,.05),hinge=(.05,.05,.06),sensor=(.02,.04,.09))
if q:
    for m in bpy.data.materials:
        m.use_nodes=True; m.use_backface_culling=True; m.node_tree.nodes.clear(); o=m.node_tree.nodes.new('ShaderNodeOutputMaterial'); b=m.node_tree.nodes.new('ShaderNodeBsdfPrincipled'); m.node_tree.links.new(b.outputs[0],o.inputs[0]); b.inputs['Base Color'].default_value=(*COL.get(m.name.split('.')[0],(1,0,1)),1); b.inputs['Roughness'].default_value=.12 if m.name[:5]=='glass' else .55
else:
    tx=H+'/Hammer'; m=bpy.data.materials.new('T'); m.use_nodes=True; m.use_backface_culling=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); i=nt.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(tx+'.png'); i.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(i.outputs[0],b.inputs['Base Color']); r=nt.nodes.new('ShaderNodeMath'); r.operation='MULTIPLY_ADD'; r.inputs[1].default_value=-.6; r.inputs[2].default_value=.72; nt.links.new(i.outputs[1],r.inputs[0]); nt.links.new(r.outputs[0],b.inputs['Roughness'])
    n=nt.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(tx+'_NRM.png'); n.image.colorspace_settings.name='Non-Color'; k=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs[0],k.inputs['Color']); nt.links.new(k.outputs[0],b.inputs['Normal'])
for o in list(bpy.data.objects):
    if o.type!='MESH': continue
    o.location=(0,0,0)
    if not q: [setattr(s,'material',m) for s in o.material_slots]
bpy.context.view_layer.update(); O=bpy.data.objects
def turn(g,x,z,a): p=Vector((x,0,z)); O[g].matrix_world=Matrix.Translation(p)@Matrix.Rotation(math.radians(a),4,'Y')@Matrix.Translation(-p)
def swing(a): p=Vector(PIV); M=Matrix.Translation(p)@Matrix.Rotation(math.radians(-a),4,'Z')@Matrix.Translation(-p); [setattr(O[g+k],'matrix_world',(Matrix.Diagonal((-1,1,1,1)) if k else Matrix())@M) for g in('Wing','Flap') for k in('','_m')]
for g in('Wing','Flap','Fin','Rudder','Stab'): c=O[g].copy(); c.name=g+'_m'; sc.collection.objects.link(c); c.matrix_world=Matrix.Diagonal((-1,1,1,1))
turn('MRDoor',1.12,-.50,-95); turn('MLDoor',-1.12,-.50,95); turn('NDoorR',.21,-.52,-92); turn('NDoorL',-.21,-.52,92)
sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=16; w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.42,.55,.75,1); bg.inputs[1].default_value=.8; sc.view_settings.view_transform='Standard'
l=bpy.data.lights.new('s','SUN'); l.energy=3.4; l.angle=.01; o=bpy.data.objects.new('s',l); o.rotation_euler=(.75,.35,.5); sc.collection.objects.link(o)
bpy.ops.mesh.primitive_plane_add(size=300,location=(0,0,GND)); gm=bpy.data.materials.new('g'); gm.use_nodes=True; next(n for n in gm.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.16,.16,.16,1); pl=bpy.context.object; pl.data.materials.append(gm)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; sc.render.resolution_x,sc.render.resolution_y=1000,600
for nme,p,t,L,sw in(('a',(9,13,4.2),(0,-.2,0),34,0),('b',(-4.2,12.5,1.1),(0,2,.1),40,0),('c',(9.5,-13,5),(0,-1.5,.2),34,42),('d',(6.5,9,-7),(0,.2,-.2),32,42),('e',(0,.2,22),(0,0,0),34,0),('f',(0,.2,22),(0,0,0),34,42)):
    if len(A)>1 and nme not in A[1]: continue
    pl.hide_render=nme in 'def'; swing(sw); p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.data.lens=L; sc.render.filepath=f'{H}/v_{nme}.png'; bpy.ops.render.render(write_still=True)
