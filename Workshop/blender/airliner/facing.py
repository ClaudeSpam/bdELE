import bpy,sys,os; from collections import defaultdict; from mathutils import Vector
H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H]; from shape import *
for f in('body','inter'):
    bpy.ops.wm.open_mainfile(filepath=f'{H}/{f}.blend'); R=defaultdict(lambda:[0,0,0,0])
    for o in bpy.data.objects:
        if o.type!='MESH': continue
        M=o.matrix_world
        for p in o.data.polygons:
            c=M@p.center; n=p.normal; m=o.data.materials[p.material_index].name if o.data.materials else '-'; r=R[(o.name,m)]; 
            out=n.x*c.x+n.z*c.z; r[0 if out>0 else 1]+=p.area; r[2 if n.z>0 else 3]+=p.area
    print('==',f)
    for k,(a,b,u,d) in sorted(R.items()): print(f"FACE {k[0]:12s}{k[1]:10s} out {a:8.2f} in {b:8.2f} | up {u:8.2f} down {d:8.2f}")
