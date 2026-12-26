import sys; sys.path.insert(0,'D:/KSP_Dev/blender/strato2'); from tools import *; from mathutils import Vector
A=sys.argv[sys.argv.index('--')+1:]; want=A[0]; N=int(A[1]) if len(A)>1 else 24
bpy.ops.wm.open_mainfile(filepath='D:/KSP_Dev/blender/atlas2/quick.blend'); sc=bpy.context.scene; H='D:/KSP_Dev/blender/atlas2/'
g=bpy.data.materials.new('gr'); g.use_nodes=True; b=next(q for q in g.node_tree.nodes if q.type=='BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value=(.42,.43,.43,1); b.inputs['Roughness'].default_value=.95
me=bpy.data.meshes.new('gr'); me.from_pydata([(-900,-900,0),(900,-900,0),(900,900,0),(-900,900,0)],[],[(0,1,2,3)]); me.materials.append(g); sc.collection.objects.link(bpy.data.objects.new('gr',me))
w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; b=next(q for q in w.node_tree.nodes if q.type=='BACKGROUND'); b.inputs[0].default_value=(.55,.66,.80,1); b.inputs[1].default_value=.7
l=bpy.data.lights.new('sun','SUN'); l.energy=3.2; l.angle=.02; o=bpy.data.objects.new('sun',l); o.rotation_euler=(.85,-.4,.15); sc.collection.objects.link(o)
sc.render.engine='CYCLES'; sc.cycles.samples=N; sc.cycles.use_denoising=True; sc.cycles.max_bounces=5; pr=bpy.context.preferences.addons['cycles'].preferences
for k in('OPTIX','CUDA'):
    try: pr.compute_device_type=k; pr.get_devices(); [setattr(d,'use',d.type==k) for d in pr.devices]; sc.cycles.device='GPU'; break
    except Exception: pass
sc.view_settings.view_transform='AgX'; sc.view_settings.look='AgX - Medium High Contrast'; c=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_end=4000; c.data.clip_start=.05; sc.render.resolution_x,sc.render.resolution_y=1200,675
V=dict(a=((13,17,5.0),(0,-1.4,3.3),38),b=((-13,-19,6),(0,-1.6,3.3),38),c=((5.2,13.2,2.9),(0,6.6,2.2),42),d=((6.5,6.5,7.6),(0,.9,5.4),36),h=((.55,-3.4,2.7),(-.1,5,1.9),22),k=((0,5.62,2.75),(0,8.4,1.95),17))
for n in want:
    p,t,L=V[n]; p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler() if n!='t' else (0,0,0); c.data.lens=L; c.data.type='ORTHO' if n in 'txy' else 'PERSP'; c.data.ortho_scale=dict(x=112,y=21).get(n,188); c.data.clip_start=299.98 if n in 'xy' else .05
    sc.view_settings.exposure=.9 if n in 'hkpqrslzgxy' else 0; sc.render.filepath=f'{H}v_{n}.png'; bpy.ops.render.render(write_still=True)
print('DONE')
