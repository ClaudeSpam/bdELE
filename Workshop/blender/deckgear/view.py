import re
s=open('D:/KSP_Dev/blender/sats/view.py').read().replace("bpy.ops.wm.open_mainfile(filepath=H+A[0]+'.blend')","bpy.ops.wm.open_mainfile(filepath='D:/KSP_Dev/blender/deckgear/quick.blend')").split("N=['Eye'")[0]
import sys; sys.argv=['x','--','open']; exec(s); H='D:/KSP_Dev/blender/deckgear/'; N=['Tug','Fire','Crane','Cart','Power','Edge']; sc.render.resolution_x,sc.render.resolution_y=900,560
g=mat('deck',(.16,.165,.17),.9); me=bpy.data.meshes.new('d'); me.from_pydata([(-60,-60,0),(60,-60,0),(60,60,0),(-60,60,0)],[],[(0,1,2,3)]); me.materials.append(g); d=bpy.data.objects.new('d',me); sc.collection.objects.link(d)
for n in N:
    for m in N: bpy.data.collections[m].hide_render=m!=n
    d.hide_render=n=='Edge'; V=[v.co for o in bpy.data.collections[n].objects for v in o.data.vertices]; lo,hi=[Vector([f(v[i] for v in V) for i in range(3)]) for f in(min,max)]; t=(lo+hi)/2
    if n=='Edge': t.z=-.5; hi.z=1.6
    q=Vector((.72,-.62,.42)).normalized() if n!='Power' else Vector((.6,.72,.42)).normalized(); c.location=t+q*(hi-lo).length*1.55; c.rotation_euler=(-q).to_track_quat('-Z','Y').to_euler(); c.data.lens=50; sc.render.filepath=H+'v_'+n+'.png'; bpy.ops.render.render(write_still=True)
