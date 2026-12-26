"""textured look at the assembled plane. pv.py -- mini|full light|dark out"""
import bpy,sys,os,math; H='D:/KSP_Dev/blender/kestrel1'; sys.path.insert(0,H); from shape import *; from mathutils import Matrix,Vector
A=sys.argv[sys.argv.index('--')+1:]; mini=A[0]=='mini'; bpy.ops.wm.open_mainfile(filepath=H+('/kestrel_p.blend' if mini else '/kestrel1.blend')); sc=bpy.context.scene
tx=H+(f'/Prev_{A[1]}' if mini else '/Kestrel'); m=bpy.data.materials.new('T'); m.use_nodes=True; m.use_backface_culling=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); i=nt.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(tx+'.png'); i.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(i.outputs[0],b.inputs['Base Color']); r=nt.nodes.new('ShaderNodeMath'); r.operation='MULTIPLY_ADD'; r.inputs[1].default_value=-.5; r.inputs[2].default_value=.72; nt.links.new(i.outputs[1],r.inputs[0]); nt.links.new(r.outputs[0],b.inputs['Roughness'])
n=nt.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(tx+'_NRM.png'); n.image.colorspace_settings.name='Non-Color'; k=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs[0],k.inputs['Color']); nt.links.new(k.outputs[0],b.inputs['Normal'])
for o in list(bpy.data.objects):
    if o.type!='MESH': continue
    o.location=(0,0,0); [setattr(sl,'material',m) for sl in o.material_slots]
for q in('Wing','Slat','Flap','Aileron','Stab','Fin','Rudder'): o=bpy.data.objects[q]; c=o.copy(); c.scale=(-1,1,1); sc.collection.objects.link(c)
for g,x,q in(('MRDoor',1.03,1),('MLDoor',-1.03,-1),('NDoorR',.18,1),('NDoorL',-.18,-1)): p=Vector((x,0,belly(x,-1 if g[0]=='M' else 2.8))); bpy.data.objects[g].matrix_world=Matrix.Translation(p)@Matrix.Rotation(math.radians(q*95),4,'Y')@Matrix.Translation(-p)
for n in('RailBeam','RailLug','RailPost'):
    o=bpy.data.objects[n]
    for x,y in RAILS[1:]: c=o.copy(); c.location=(x-RAILS[0][0],0,-RDROP*.8); sc.collection.objects.link(c)
    o.location=(0,0,-RDROP*.8)
for g,q in(('doorR',1),('doorL',-1)): p=Vector((q*BX*S,0,belly(BX*S,-1.5))); bpy.data.objects[g].matrix_world=Matrix.Translation(p)@Matrix.Rotation(math.radians(-q*95),4,'Y')@Matrix.Translation(-p)
for g in('PortDoor','PortLid'): a,b,d=HINGE[g]; p=Vector(a); bpy.data.objects[g].matrix_world=Matrix.Translation(p)@Matrix.Rotation(math.radians(d),4,(Vector(b)-p).normalized())@Matrix.Translation(-p)
sc.render.engine='BLENDER_EEVEE'; w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.42,.55,.75,1); bg.inputs[1].default_value=.75; sc.view_settings.view_transform='Standard'
l=bpy.data.lights.new('s','SUN'); l.energy=3.2; l.angle=.01; o=bpy.data.objects.new('s',l); o.rotation_euler=(.75,.35,.5); sc.collection.objects.link(o)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,GND)); gm=bpy.data.materials.new('g'); gm.use_nodes=True; next(n for n in gm.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.10,.10,.10,1); pl=bpy.context.object; pl.data.materials.append(gm)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; sc.render.resolution_x,sc.render.resolution_y=1100,680
for nme,p,t,L in(('p',(1.1,-.7,1.6),(0,.5,.45),48),('r',(1.7,2.0,-2.2),(0,-1.5,-.2),32),('e',(1.6,6.6,1.9),(0,3.9,.35),50),('a',(7.5,10,3.6),(0,.2,-.2),42),('b',(-3.0,7.6,2.2),(0,2.6,.1),40),('c',(7,-9.5,4.2),(0,-1,0),42),('d',(4.5,5.5,-3.6),(0,.2,-.3),32)):
    pl.hide_render=nme in 'dr'; p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.data.lens=L; sc.render.filepath=f'{H}/{A[2]}_{nme}.png'; bpy.ops.render.render(write_still=True)
