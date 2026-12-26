import sys; sys.path.insert(0,'D:/KSP_Dev/blender/strato2'); from tools import *; from mathutils import Vector
A=sys.argv[sys.argv.index('--')+1:]; want=A[0]; N=int(A[1]) if len(A)>1 else 24
bpy.ops.wm.open_mainfile(filepath='D:/KSP_Dev/blender/twin45/quick.blend'); sc=bpy.context.scene; H='D:/KSP_Dev/blender/twin45/'
g=bpy.data.materials.new('gr'); g.use_nodes=True; b=next(q for q in g.node_tree.nodes if q.type=='BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value=(.42,.43,.43,1); b.inputs['Roughness'].default_value=.95
me=bpy.data.meshes.new('gr'); me.from_pydata([(-900,-900,.36),(900,-900,.36),(900,900,.36),(-900,900,.36)],[],[(0,1,2,3)]); me.materials.append(g); sc.collection.objects.link(bpy.data.objects.new('gr',me))
w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; b=next(q for q in w.node_tree.nodes if q.type=='BACKGROUND'); b.inputs[0].default_value=(.55,.66,.80,1); b.inputs[1].default_value=.7
l=bpy.data.lights.new('sun','SUN'); l.energy=3.2; l.angle=.02; o=bpy.data.objects.new('sun',l); o.rotation_euler=(.85,-.4,.15); sc.collection.objects.link(o); l=bpy.data.lights.new('sun2','SUN'); l.energy=.8; o=bpy.data.objects.new('sun2',l); o.rotation_euler=(1.2,0,-.3); sc.collection.objects.link(o)
sc.render.engine='CYCLES'; sc.cycles.samples=N; sc.cycles.use_denoising=True; sc.cycles.max_bounces=5; pr=bpy.context.preferences.addons['cycles'].preferences
for k in('OPTIX','CUDA'):
    try: pr.compute_device_type=k; pr.get_devices(); [setattr(d,'use',d.type==k) for d in pr.devices]; sc.cycles.device='GPU'; break
    except Exception: pass
sc.view_settings.view_transform='AgX'; sc.view_settings.look='AgX - Medium High Contrast'; c=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_end=4000; c.data.clip_start=.05; sc.render.resolution_x,sc.render.resolution_y=1200,675
V=dict(a=((-7,-9,4.2),(6,0,2.1),42),b=((20,-9,4.6),(7.4,0,2.1),42),c=((-6,-3.2,1.5),(5,0,2.2),42),d=((3,-13,9),(6.6,0,2),42),e=((17,2.5,1.6),(8,0,2.2),40),f=((-1,-4,.7),(6,-.4,1.8),32),t=((6.2,0,90),(6.2,0,0),50),x=((5.6,-300,2.4),(5.6,0,2.4),50))

for n in want:
    p,t,L=V[n]; p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler() if n!='t' else (0,0,0); c.data.lens=L; c.data.type='ORTHO' if n in 'txy' else 'PERSP'; c.data.ortho_scale=dict(x=14.5).get(n,17.5); c.data.clip_start=299.98 if n in 'xy' else .05
    sc.view_settings.exposure=.9 if n in 'hkpqrslzgxy' else -.25; sc.render.filepath=f'{H}v_{n}.png'; bpy.ops.render.render(write_still=True)
print('DONE')
