"""BDArmory's own radar formula (rcsShader: strength = cos of twice the angle, scaled so a 1 m2 sphere gives 1 m2) on a ship's model. args: stealth|halberd"""
import bpy,sys,os,math; from mathutils import Vector,Matrix; from mathutils.bvhtree import BVHTree
K=sys.argv[sys.argv.index('--')+1]; bpy.ops.wm.read_factory_settings(use_empty=True); V=[];F=[]
H,fs=('D:/KSP_Dev/navy/stealth',('hull','house','arms')) if K=='stealth' else ('D:/KSP_Dev/blender/ship',('hull','house','top','hangar','arms'))
G=[(0,30.5,4.3),(0,22.8,4.3)]; AT=dict(propR=[(2.7,-52,-3)],propL=[(-2.7,-52,-3)],rudder=[(0,-53.3,0)],hdoor=[(0,0,4.5)],gturret=G,shutR=G,shutL=G,gbase=G,gbarrel=[],Boat=[],lid=[],VLS=[]) if K=='stealth' else dict(propR=[(2.35,-37.7,-2.6)],propL=[(-2.35,-37.7,-2.6)],rudder=[(0,-40,0)],Dome=[(0,35.6,-3.7)],radar=[(0,1.15,15.57)],hdoor=[(0,-25.45,3.9)],gturret=[(0,24,4.7)],gbase=[(0,24,4.7)],gbarrel=[(0,24.55,5.7)],Tubes=[(4.35,-11.4,3.8),(-4.35,-11.4,3.8)],VLS=[(0,14.9,4.35),(0,12.3,4.25),(0,-11.3,3.85)],Winch=[(0,-41.75,3.78)],lid=[],SAM=[],Cruise=[],wingR=[],wingL=[],Booster=[],cable=[],fish=[])
for f in fs:
    with bpy.data.libraries.load(f'{H}/pv_{f}.blend') as (a,b): b.objects=list(a.objects)
    for o in b.objects:
        n=o.name.split('.')[0]
        if 'Glass' in n: continue
        for p in AT.get(n,[(0,0,0)]): p=Vector(p); k=len(V); V+=[v.co+p for v in o.data.vertices]; F+=[[k+i for i in q.vertices] for q in o.data.polygons]
B=BVHTree.FromPolygons(V,F); st=.4; out=[]
def cast(s,d):
    for _ in range(12):                                   # the game does not draw backs of faces, so go on through them
        h=B.ray_cast(s,d)
        if h[0] is None or h[1].dot(d)<0: return h
        s=h[0]+d*1e-3
    return (None,)
for el in(0,15):
    for az in(0,15,30,45,60,75,90,120,150,180):
        a,e=math.radians(az),math.radians(el); c=Vector((math.sin(a)*math.cos(e),math.cos(a)*math.cos(e),math.sin(e))); r=c.cross(Vector((0,0,1))).normalized(); u=r.cross(c); s=0
        P=[(v.dot(r),v.dot(u)) for v in V]; x0,x1=min(p[0] for p in P),max(p[0] for p in P); y0,y1=min(p[1] for p in P),max(p[1] for p in P); x=x0+st/2
        while x<x1:
            y=y0+st/2
            while y<y1:
                h=cast(r*x+u*y+c*200,-c)
                if h[0] is not None: s+=max(0,2*h[1].dot(c)**2-1)
                y+=st
            x+=st
        out.append((el,az,s*st*st*4))
for el in(0,15): print('RCS',K,'elevation',el,' '.join(f'{a}:{v:.0f}' for e,a,v in out if e==el))
f=[v for e,a,v in out if a<=45]; print('RCS',K,'front sector mean',round(sum(f)/len(f)),'m2; all round mean',round(sum(v for *_,v in out)/len(out)))
