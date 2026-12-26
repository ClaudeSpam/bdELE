import bpy,sys; from mathutils import Vector; H='D:/KSP_Dev/blender/fighter'; bpy.ops.wm.open_mainfile(filepath=H+'/quick.blend'); sc=bpy.context.scene
C={'glass':(.05,.12,.2,1),'frame':(.12,.12,.13,1)}
for m in bpy.data.materials: m.diffuse_color=C.get(m.name,(.4,.44,.5,1)); m.use_backface_culling=True
for q in('Wing','Slat','Flap','Aileron','Stab','Fin','Rudder'):
    o=bpy.data.objects[q].copy(); o.data=o.data.copy(); o.scale=(-1,1,1); sc.collection.objects.link(o); o.data.flip_normals() if False else None
sc.render.engine='BLENDER_WORKBENCH'; h=sc.display.shading; h.light='STUDIO'; h.color_type='MATERIAL'; h.show_cavity=True; h.show_backface_culling=True
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; sc.render.resolution_x,sc.render.resolution_y=900,560
for n,p,t in(('8',(1.6,4.6,-.9),(0,3.0,-1.15)),('9',(3.6,.6,-.8),(1,-1.6,-1.1))):
    p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.data.lens=48 if n in'01237' else 40; sc.render.filepath=f'{H}/n{n}.png'; bpy.ops.render.render(write_still=True)
