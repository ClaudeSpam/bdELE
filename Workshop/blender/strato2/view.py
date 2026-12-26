import sys; sys.path.insert(0,'D:/KSP_Dev/blender/strato2'); from tools import *; from mathutils import Vector
A=sys.argv[sys.argv.index('--')+1:]; want=A[0]; N=int(A[1]) if len(A)>1 else 24
bpy.ops.wm.open_mainfile(filepath='D:/KSP_Dev/blender/strato2/quick.blend'); sc=bpy.context.scene; H='D:/KSP_Dev/blender/strato2/'
g=bpy.data.materials.new('gr'); g.use_nodes=True; b=next(q for q in g.node_tree.nodes if q.type=='BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value=(.42,.43,.43,1); b.inputs['Roughness'].default_value=.95
me=bpy.data.meshes.new('gr'); me.from_pydata([(-900,-900,0),(900,-900,0),(900,900,0),(-900,900,0)],[],[(0,1,2,3)]); me.materials.append(g); sc.collection.objects.link(bpy.data.objects.new('gr',me))
w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; b=next(q for q in w.node_tree.nodes if q.type=='BACKGROUND'); b.inputs[0].default_value=(.55,.66,.80,1); b.inputs[1].default_value=.7
l=bpy.data.lights.new('sun','SUN'); l.energy=3.2; l.angle=.02; o=bpy.data.objects.new('sun',l); o.rotation_euler=(.85,-.4,.15); sc.collection.objects.link(o)
sc.render.engine='CYCLES'; sc.cycles.samples=N; sc.cycles.use_denoising=True; sc.cycles.max_bounces=5; pr=bpy.context.preferences.addons['cycles'].preferences
for k in('OPTIX','CUDA'):
    try: pr.compute_device_type=k; pr.get_devices(); [setattr(d,'use',d.type==k) for d in pr.devices]; sc.cycles.device='GPU'; break
    except Exception: pass
sc.view_settings.view_transform='AgX'; sc.view_settings.look='AgX - Medium High Contrast'; c=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_end=4000; c.data.clip_start=.05; sc.render.resolution_x,sc.render.resolution_y=1200,675
V=dict(a=((-46,-56,20),(46,0,4.5),38),b=((150,-58,26),(76,0,6),36),c=((-22,-16,5),(12,0,6.8),34),d=((58,-52,30),(64,-20,8),34),e=((112,-11,3.2),(84,0,5.6),26),f=((34,-26,3.2),(56,-7,3),30),t=((52,0,190),(52,0,0),50),
 h=((26,-5.6,5.6),(70,1,4.8),20),k=((36,-3,5.4),(20,1.2,6.6),24),g=((17.3,0,10.25),(40,0,5),20),p=((4.55,0,6.42),(1.5,0,5.98),17),z=((3.75,-.68,6.12),(1.2,-.3,6.25),18),q=((18.6,3.4,6.35),(10,-1.2,5.2),17),r=((15.5,-.2,8.35),(8.5,-1.2,7.4),17),l=((16.1,3.0,8.3),(19,-3.5,7.2),18),s=((14.6,-.9,10.55),(18.6,2.6,9.5),17),x=((50,-300,8.5),(50,0,8.5),50),y=((11,-300,7.6),(11,0,7.6),50),
 u=((78,-24,8),(90,-13,9),30))
for x,y,zz,e in((6.5,0,6.45,25),(12,-2.5,6.4,35),(16,2.5,6.4,35),(10,0,8.6,30),(14,0,8.6,30),(17.4,-2.5,8.6,25),(17.4,2.5,8.6,25),(13,0,10.4,30),(17,0,10.5,30))+tuple((24+i*8,0,8.1,320) for i in range(8)): q=bpy.data.lights.new('fill','POINT'); q.energy=e; q.color=(1,.95,.88); q.shadow_soft_size=.4; k=bpy.data.objects.new('fill',q); k.location=(x,y,zz); sc.collection.objects.link(k)
m=bpy.data.materials['glass']; nt=m.node_tree; ou=next(q for q in nt.nodes if q.type=='OUTPUT_MATERIAL'); b=next(q for q in nt.nodes if q.type=='BSDF_PRINCIPLED'); t=nt.nodes.new('ShaderNodeBsdfTransparent'); t.inputs[0].default_value=(.62,.74,.78,1); x=nt.nodes.new('ShaderNodeMixShader'); x.inputs[0].default_value=.32; nt.links.new(t.outputs[0],x.inputs[1]); nt.links.new(b.outputs[0],x.inputs[2]); nt.links.new(x.outputs[0],ou.inputs[0])
for n in want:
    p,t,L=V[n]; p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler() if n!='t' else (0,0,0); c.data.lens=L; c.data.type='ORTHO' if n in 'txy' else 'PERSP'; c.data.ortho_scale=dict(x=112,y=21).get(n,188); c.data.clip_start=299.98 if n in 'xy' else .05
    sc.view_settings.exposure=.9 if n in 'hkpqrslzgxy' else 0; sc.render.filepath=f'{H}v_{n}.png'; bpy.ops.render.render(write_still=True)
print('DONE')
