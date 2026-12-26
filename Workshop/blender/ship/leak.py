"""Shoots rays at the assembled ship from outside and from inside each room; a ray that first meets the back of a face is a see-through hole."""
import bpy,sys,os,math,random; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H]; from collections import Counter; from mathutils import Vector,Matrix; from mathutils.bvhtree import BVHTree; from lines import *
bpy.ops.wm.read_factory_settings(use_empty=True); V=[];F=[];T=[]
AT=dict(propR=(2.35,-37.7,-2.6),propL=(-2.35,-37.7,-2.6),rudder=(0,-40.0,0),Dome=(0,35.6,-3.7),radar=(0,1.15,15.57),hdoor=(0,-25.45,3.9))
for f in('hull','house','top','hangar'):
    with bpy.data.libraries.load(f'{H}/pv_{f}.blend') as (a,b): b.objects=list(a.objects)
    for o in b.objects:
        n=o.name.split('.')[0]; p=Vector(AT.get(n,(0,0,0))); k=len(V); V+=[v.co+p for v in o.data.vertices]
        for q in o.data.polygons: F.append([k+i for i in q.vertices]); T.append(n+'/'+(o.data.materials[q.material_index].name.split('.')[0]))
B=BVHTree.FromPolygons(V,F,all_triangles=False); random.seed(4)
def shoot(name,src,N):
    bad=Counter(); at=Counter(); m=0
    for _ in range(N):
        s,d=src(); h=B.ray_cast(s,d)
        if h[0] is None: continue
        m+=1
        if h[1].dot(d)>1e-3: bad[T[h[2]]]+=1; at[(T[h[2]],*[round(c) for c in h[0]])]+=1
    print('LEAK',name,sum(bad.values()),'of',m,bad.most_common(8)); [print('  LEAK',*k,c) for k,c in at.most_common(6)]
def out():
    d=Vector([random.gauss(0,1) for _ in range(3)]).normalized(); t=Vector((random.uniform(-6,6),random.uniform(-42,42),random.uniform(-5,14))); return t-d*150,d
shoot('outside',out,120000)
R=dict(bridge=(0,1.0,D1+1),ops=(0,5.3,5.3),mess=(1.8,-5.4,5.3),bunks=(1.8,-1,5.2),hangar=(0,-19,5.6),deckmid=(4,-11.5,5))
for n,p in R.items(): shoot(n,lambda:(Vector(p)+Vector([random.uniform(-.2,.2) for _ in range(3)]),Vector([random.gauss(0,1) for _ in range(3)]).normalized()),20000)
