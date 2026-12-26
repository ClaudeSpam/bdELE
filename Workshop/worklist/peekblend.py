import bpy,sys
for f in sys.argv[sys.argv.index('--')+1:]:
    bpy.ops.wm.open_mainfile(filepath=f); print('FILE',f)
    for o in bpy.data.objects:
        if o.type=='MESH': print('  ',o.name,len(o.data.vertices),[round(x,1) for x in o.dimensions],[round(x,1) for x in o.matrix_world.translation],[m.name for m in o.data.materials if m][:2])
