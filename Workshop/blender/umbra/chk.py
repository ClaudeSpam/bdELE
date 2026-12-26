import bpy,collections; bpy.ops.wm.open_mainfile(filepath='D:/KSP_Dev/blender/umbra/quick.blend')
for g in('Body','Wing'):
    me=bpy.data.objects[g].data; T=collections.defaultdict(lambda:[0,0])
    for p in me.polygons:
        k=me.materials[p.material_index].name; T[k][0 if p.normal.z>0 else 1]+=p.area
    print('CHK',g,{k:(round(a,2),round(b,2)) for k,(a,b) in T.items()})
