"""Finds see-through spots. A ray that meets the BACK of a face first (the game draws nothing there) or, from inside, meets nothing, is a leak.
args: out | in | <both>. Uses pv_*.blend (outside, ramp shut) and cockpit.blend (inside)."""
import bpy,sys,os,math,random; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H]; from shape import *; from mathutils import Matrix,Vector; from mathutils.bvhtree import BVHTree
T=Matrix.Translation; random.seed(4)
def load(f):
    with bpy.data.libraries.load(f'{H}/{f}.blend') as (a,b): b.objects=list(a.objects)
    return {o.name.split('.')[0]:o for o in b.objects if o and o.type=='MESH'}
class Soup:
    def __init__(s): s.v=[];s.f=[];s.n=[]
    def put(s,o,name,M=Matrix()):
        b=len(s.v); s.v+=[M@v.co for v in o.data.vertices]; neg=M.determinant()<0
        for p in o.data.polygons: q=[b+i for i in p.vertices]; s.f.append(q[::-1] if neg else q); s.n.append((name,o.data.materials[p.material_index].name.split('.')[0] if o.data.materials else ''))
    def tree(s): return BVHTree.FromPolygons(s.v,s.f)
def report(t,L,total):
    print(f'LEAK {t}: {len(L)} of {total} rays'); C={}
    for p,n in L: C.setdefault((n,round(p.x),round(p.y),round(p.z)),0); C[(n,round(p.x),round(p.y),round(p.z))]+=1
    by={}
    for (n,*_),c in C.items(): by[n]=by.get(n,0)+c
    print('  LEAK by surface',sorted(by.items(),key=lambda q:-q[1])[:16])
    for k,c in sorted(C.items(),key=lambda q:-q[1])[:14]: print('  LEAK at x %d y %d z %d'%k[1:],k[0],c)
bpy.ops.wm.read_factory_settings(use_empty=True)
if 'out' in sys.argv:
    D={}; [D.update(load('pv_'+f)) for f in('nose','hold','tail','wing','misc')]; s=Soup(); Z=T((0,-20,0)); X=Matrix.Scale(-1,4,(1,0,0))
    [s.put(D[n],n) for n in('Nose','LampF','Bulk')]; [s.put(D['hold'],'hold',T((0,-2.5-5*i,0))) for i in range(4)]; s.put(D['hump'],'hump',T((0,-8,0))); [s.put(D[n],n,Z) for n in('Tail','LampR','ramp')]
    for M in(Matrix(),X):
        [s.put(D[n],n,M) for n in('wingIn','flap','wingOut','aileron')]; [s.put(D[n],n,M@Z) for n in('boom','fin','rudder','stab','elev')]; s.put(D['sponson'],'sponson',M@T((0,-13.6,0)))
        for (x,) in ENG: le,c,z=wing(x); E=M@T((x,le+.5,z-2.02)); s.put(D['engine'],'engine',E); s.put(D['fan'],'fan',E)
    t=s.tree(); L=[]; N=120000
    for i in range(N):
        d=Vector([random.gauss(0,1) for _ in range(3)]).normalized(); tgt=Vector((random.uniform(-6,6),random.uniform(-34,8.6),random.uniform(-2.6,4))) if i%3 else Vector((random.uniform(-26,26),random.uniform(-32,0),random.uniform(-2,7)))
        o=tgt+d*70; h,n,k,_=t.ray_cast(o,-d,140)
        if h and n.dot(-d)>.02: L.append((h,'/'.join(s.n[k])))
    report('outside',L,N)
if 'in' in sys.argv:
    s=Soup(); [s.put(o,n) for n,o in load('cockpit').items()]; t=s.tree(); L=[]; N=60000; eyes=[(-.5,1.2,FD+.8),(.3,3.0,FD+.9),(-.2,4.6,FD+.8),(0,1.2,FL+.8),(-1.8,2.3,FL+.8),(-1.4,1.2,FL+.7),(1.3,.8,FL+.9),(1.3,2.6,FL+1.8),(0,5.4,FD+.9)]
    gl=[(sg,[Vector(p) for p in q]) for sg,q in panes(0,VD)]
    for i in range(N):
        d=Vector([random.gauss(0,1) for _ in range(3)]).normalized(); e=Vector(eyes[i%len(eyes)]); h,n,k,_=t.ray_cast(e,d,40)
        if h and n.dot(d)<.02: continue
        far=h or e+d*6
        if any((mid:=sum(q,Vector())/4) and (nn:=(q[1]-q[0]).cross(q[3]-q[0]).normalized()) and abs(nn.dot(d))>1e-6 and (u:=(q[0]-e).dot(nn)/nn.dot(d))>0 and ((e+d*u)-mid).length<1.05*max((p-mid).length for p in q) for _,q in gl): continue      # through a window
        if e.z<FD and abs(d.y)>1e-6 and d.y<0 and (u:=(Y0-e.y)/d.y if (Y0:=-.03) else 0)>0 and DOORB[0]<(e+d*u).x<DOORB[1] and DOORB[2]<(e+d*u).z<DOORB[3]: continue                                  # through the open doorway to the hold
        L.append((far,('/'.join(s.n[k]) if h else 'NOTHING')))
    report('inside',L,N)
