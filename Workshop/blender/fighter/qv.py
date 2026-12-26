import bpy,math,sys; from mathutils import Vector; H='D:/KSP_Dev/blender/fighter'; bpy.ops.wm.open_mainfile(filepath=H+'/quick.blend'); sc=bpy.context.scene
C={'black':(.02,.02,.02),'glass':(.45,.3,.06),'tyre':(.03,.03,.03),'bay':(.75,.75,.7),'bayrib':(.6,.6,.55),'rail':(.15,.15,.16),'duct':(.03,.03,.03),'nozzle':(.2,.19,.18),'steel':(.5,.5,.52),'chrome':(.8,.8,.8),'hub':(.55,.55,.55),'edge':(.2,.22,.25)}
for m in bpy.data.materials: m.use_nodes=True; b=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value=(*C.get(m.name,(.28,.31,.35)),1); b.inputs['Roughness'].default_value=.5
S=.78
for n in('Wing','Slat','Flap','Aileron','Stab','Fin','Rudder'): o=bpy.data.objects[n]; q=o.copy(); q.data=o.data.copy(); q.scale=(-1,1,1); sc.collection.objects.link(q)
sys.path.insert(0,H); from shape import *
from mathutils import Matrix
for g,q in(('doorR',1),('doorL',-1)): p=Vector((q*BX*S,0,belly(BX*S,-1.5))); bpy.data.objects[g].matrix_world=Matrix.Translation(p)@Matrix.Rotation(math.radians(q*95),4,'Y')@Matrix.Translation(-p)
for g,x,q in(('MRDoor',1.03,1),('MLDoor',-1.03,-1),('NDoorR',.18,1),('NDoorL',-.18,-1)): p=Vector((x,0,belly(x,-1 if g[0]=='M' else 2.8))); bpy.data.objects[g].matrix_world=Matrix.Translation(p)@Matrix.Rotation(math.radians(q*95),4,'Y')@Matrix.Translation(-p)
sc.render.engine='BLENDER_EEVEE'; w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; next(n for n in w.node_tree.nodes if n.type=='BACKGROUND').inputs[0].default_value=(.65,.7,.78,1)
l=bpy.data.lights.new('s','SUN'); l.energy=3; o=bpy.data.objects.new('s',l); o.rotation_euler=(.7,-.3,2.6); sc.collection.objects.link(o)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; sc.render.resolution_x,sc.render.resolution_y=1000,640
for n,p,t,L in(('a',(8,10,4),(0,0,-.2),42),('b',(5,5,-4),(0,-.8,-.4),42),('c',(-2.5,3.5,4.5),(0,-.3,.3),40),('d',(3.2,5.5,-1.0),(0,1,-.6),36)):
    p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.data.lens=L; sc.render.filepath=f'{H}/q_{n}.png'; bpy.ops.render.render(write_still=True)
