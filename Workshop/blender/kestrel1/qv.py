"""quick look at the unbaked shape: port from above, bay from below"""
import bpy,sys,math; H='D:/KSP_Dev/blender/kestrel1'; sys.path.insert(0,H); from shape import *; from mathutils import Matrix,Vector
bpy.ops.wm.open_mainfile(filepath=H+'/quick.blend'); sc=bpy.context.scene
for n in('RailBeam','RailLug','RailPost'):
    o=bpy.data.objects[n]; x0=RAILS[0][0]
    for i,(x,y) in enumerate(RAILS): c=o.copy(); c.location=(x-x0,0,-RDROP if i<2 else 0); sc.collection.objects.link(c)
    o.hide_render=True
for g,q in(('doorR',1),('doorL',-1)): p=Vector((q*BX*S,0,belly(BX*S,-1.5))); bpy.data.objects[g].matrix_world=Matrix.Translation(p)@Matrix.Rotation(math.radians(-q*95),4,'Y')@Matrix.Translation(-p)
a,b,d=HINGE['PortDoor']; p=Vector(a); bpy.data.objects['PortDoor'].matrix_world=Matrix.Translation(p)@Matrix.Rotation(math.radians(d),4,'X')@Matrix.Translation(-p)
a,b,d=HINGE['PortLid']; p=Vector(a); bpy.data.objects['PortLid'].matrix_world=Matrix.Translation(p)@Matrix.Rotation(math.radians(d),4,(Vector(b)-p).normalized())@Matrix.Translation(-p)
sc.render.engine='BLENDER_WORKBENCH'; sc.display.shading.light='STUDIO'; sc.display.shading.color_type='MATERIAL'; sc.display.shading.show_cavity=True; sc.render.resolution_x,sc.render.resolution_y=800,520
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_start=.02
for n,p,t,L in(('p',(1.0,-.6,1.5),(0,.5,.45),50),('r',(1.8,1.4,-2.6),(0,-1.5,-.2),32)):
    p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.data.lens=L; sc.render.filepath=f'{H}/q_{n}.png'; bpy.ops.render.render(write_still=True)
