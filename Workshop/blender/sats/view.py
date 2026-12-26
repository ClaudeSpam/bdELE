import sys; sys.path.insert(0,'D:/KSP_Dev/blender/strato2'); from tools import *
A=sys.argv[sys.argv.index('--')+1:]; H='D:/KSP_Dev/blender/sats/'; bpy.ops.wm.open_mainfile(filepath=H+A[0]+'.blend'); sc=bpy.context.scene
w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; b=next(q for q in w.node_tree.nodes if q.type=='BACKGROUND'); b.inputs[0].default_value=(.34,.38,.43,1); b.inputs[1].default_value=.8
for e,r in((3.4,(.75,.35,.9)),(.9,(1.1,-.5,-2.2))): l=bpy.data.lights.new('sun','SUN'); l.energy=e; l.angle=.02; o=bpy.data.objects.new('sun',l); o.rotation_euler=r; sc.collection.objects.link(o)
sc.render.engine='CYCLES'; sc.cycles.samples=24; sc.cycles.use_denoising=True; sc.cycles.max_bounces=4; pr=bpy.context.preferences.addons['cycles'].preferences
for k in('OPTIX','CUDA'):
    try: pr.compute_device_type=k; pr.get_devices(); [setattr(d,'use',d.type==k) for d in pr.devices]; sc.cycles.device='GPU'; break
    except Exception: pass
sc.view_settings.view_transform='AgX'; sc.view_settings.look='AgX - Medium High Contrast'; c=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); sc.collection.objects.link(c); sc.camera=c; N=['Eye','Radar','Relay','Nav','Watch','Scout']; sc.render.resolution_x,sc.render.resolution_y=900,620
if A[0]=='open':
    for n in N:
        for m in N: bpy.data.collections[m].hide_render=m!=n
        V=[v.co for o in bpy.data.collections[n].objects for v in o.data.vertices]; t=sum(((max(v[i] for v in V)+min(v[i] for v in V))/2*Vector([j==i for j in range(3)]) for i in range(3)),Vector()); s=max(v.y for v in V)-min(v.y for v in V); d=Vector((.80,-.52,.46)).normalized(); c.location=t+d*s*1.55; c.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler(); c.data.lens=36 if n=='Eye' else 46; sc.render.filepath=H+'v_'+n+'.png'; bpy.ops.render.render(write_still=True)
else:
    for i,n in enumerate(N):
        for o in bpy.data.collections[n].objects: o.location.y=(i-2.5)*2.7
    c.data.lens=66; c.location=(29,-5,7); c.rotation_euler=(Vector((0,0,2.2))-c.location).to_track_quat('-Z','Y').to_euler(); sc.render.resolution_x,sc.render.resolution_y=1800,640; sc.render.filepath=H+'v_shut.png'; bpy.ops.render.render(write_still=True)
