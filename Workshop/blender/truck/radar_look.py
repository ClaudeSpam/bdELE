import bpy,sys,math,json; from mathutils import Vector,Matrix
H='D:/KSP_Dev/blender/truck'; src=open(H+'/../look.py').read(); J=json.load(open(H+'/radar.json')); a=sys.argv; up='up' in a; i=src.index("sc.render.engine=")
pose='''
O=bpy.data.objects; HG,CB,RP,TT,MA=[Vector(J[k]) for k in('HG',)]+[Vector((0,*J[k])) for k in('CB','RP','TT')]+[Vector(J['MA'])]; ang=math.radians(72 if up else 0); yaw=math.radians(28 if up else 0)
Y=Matrix.Translation(TT)@Matrix.Rotation(yaw,4,'Z')@Matrix.Translation(-TT); A=Y@Matrix.Translation(HG)@Matrix.Rotation(ang,4,'X')@Matrix.Translation(-HG)
O['yaw'].matrix_world=Y; O['array'].matrix_world=A
if up:
    O['mast'].location.z=.95; O['scan'].matrix_world=Matrix.Translation(MA+Vector((0,0,.95)))@Matrix.Rotation(math.radians(35),4,'Z')@Matrix.Translation(-MA); O['legs'].location.z=0
else: O['legs'].location.z=.42
for n,p,q,M1,M2 in(('ram',CB,RP,Y,A),('rod',RP,CB,A,Y)):
    for k,s in enumerate((-.20,.20)):
        o=O[n] if k==0 else O[n].copy(); k and sc.collection.objects.link(o); p1=M1@(p+Vector((s,0,0))); q1=M2@(q+Vector((s,0,0))); o.matrix_world=Matrix.Translation(p1)@(q1-p1).to_track_quat('Z','Y').to_matrix().to_4x4()
'''
exec(compile(src[:i]+pose+src[i:],'look','exec'))
