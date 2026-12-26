"""Laser scan of the closed aircraft, gear up. Looks for: rays that reach the inside, back faces, and small steps (cracks and raised edges)."""
import bpy,sys,os,math,json,numpy as np; from mathutils import Vector; from mathutils.bvhtree import BVHTree; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H]; from shape import *
HX,HZ=json.load(open(H+'/hinge.json')); at={'bayR':(HX,0,HZ),'bayL':(-HX,0,HZ),'sight':(0,SY,SZ),'gunyaw':(0,GY,GZ)}
with bpy.data.libraries.load(H+'/body.blend') as (s,d): d.objects=list(s.objects)
V=[];F=[];T=[]; inside={'bay','well','metal'}
for o in d.objects:
    if not o or o.type!='MESH' or o.name.split('.')[0] not in('Body','LampF','LampR','canG','canP','glassG','glassP','wellC',*at): continue
    n=o.name.split('.')[0]; off=Vector(at.get(n,(0,0,0))); b=len(V); V+=[v.co+off for v in o.data.vertices]
    for p in o.data.polygons: F.append([b+i for i in p.vertices]); T.append(n)
t=BVHTree.FromPolygons(V,F); hits=0; leak={}; back={}; steps=[]
N=260; X,Z,Y=2.6,2.6,12.4
for vi in range(18):                                   # eighteen directions all round, a 260x90 grid of rays each, about 4 cm apart
    az=math.radians(20*vi+7); el=math.radians((-25,0,30)[vi%3]); d_=-Vector((math.cos(el)*math.cos(az),math.cos(el)*math.sin(az),math.sin(el))); r=d_.cross(Vector((0,0,1))).normalized(); u=r.cross(d_)
    D=np.full((N,90),np.nan); I=np.full((N,90),-1)
    for a in range(N):
        for b in range(90):
            o=Vector((0,-.8,1.7))+r*((a/N-.5)*13)+u*((b/90-.5)*4.4)-d_*20; h=t.ray_cast(o,d_)
            if h[0] is None: continue
            hits+=1; D[a,b]=h[3]; I[a,b]=h[2]; n=T[h[2]]
            if n.startswith('glass') : continue
            if n=='wellC' : leak.setdefault(n,[]).append(tuple(round(c,2) for c in h[0]))
            if h[1].dot(d_)>.02: back.setdefault(n,[]).append(tuple(round(c,2) for c in h[0]))
            if n=='Body' and abs(h[0].x)<.95 and BY0<h[0].y<BY1 and 1.10<h[0].z<1.78 and abs(h[0].x)<HX-.06 and h[0].z>1.1: leak.setdefault('bay',[]).append(tuple(round(c,2) for c in h[0]))
print('SCAN rays that hit',hits); [print('SCAN',k,{n:(len(v),v[:4]) for n,v in q.items()}) for k,q in(('inside seen',leak),('back faces',back))]
# how far the closed door stands off the surface just outside it, all round its edge
worst=0
for s in(1,-1):
    for y in [BY0+q for q in(-.02,.02)]+[BY1+q for q in(-.02,.02)]: pass
    for z in np.linspace(1.14,1.76,12):
        for e in(BY0,BY1):
            a,b=[t.ray_cast(Vector((s*3,e+q,z)),Vector((-s,0,0))) for q in(-.015,.015)]; worst=max(worst,abs(a[3]-b[3]))
print('SCAN biggest step across the door edge, mm',round(worst*1000,1))
print('SCAN step at',[(e,round((t.ray_cast(Vector((3,e-.015,1.5)),Vector((-1,0,0)))[3]-t.ray_cast(Vector((3,e+.015,1.5)),Vector((-1,0,0)))[3])*1000,1)) for e in(BY0,BY1)])
