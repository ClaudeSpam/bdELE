import bpy; from mathutils import Vector
for w in('ext','int'):
    bpy.ops.wm.open_mainfile(filepath=f'D:/KSP_Dev/blender/strato2/{w}.blend')
    for o in bpy.data.objects:
        if o.type!='MESH' or o.name not in('Hull','Shell','Rooms','Hold'): continue
        i=o.matrix_world.inverted()
        for n,x,y in(('nose',14.63,1.6),('nose fwd',12.2,1.6),('nose aft',17.1,1.6),('nose leg',14.63,1.6),('main',43.03,8.8),('main aft',45.8,8.0)):
            z=2.0; hits=[]
            while len(hits)<6:
                h,p,_,_=o.ray_cast(i@Vector((x,y,z)),Vector((0,0,1)))
                if not h: break
                hits.append(round(p.z,2)); z=p.z+.01
            print('RAY',o.name,n,hits)
