import bpy
for f in('body','rotor'):
    bpy.ops.wm.open_mainfile(filepath=f'D:/KSP_Dev/blender/heli/{f}.blend')
    for o in bpy.data.objects:
        if o.type=='MESH':
            c=[v.co for v in o.data.vertices]; print('Q',f,o.name,len(o.data.polygons),[tuple(round(g(v[i] for v in c),2) for i in range(3)) for g in(min,max)],tuple(o.location))
