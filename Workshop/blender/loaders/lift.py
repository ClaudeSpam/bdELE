# Low munitions loader: small cab, deck with an open-centred rack for six, telescopic lift arm that works from below.
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']
from kit import *; from dims import lift as D
start(); C='Cab'; YE=D.YE
def slab(pts,n,t,id,inset=.0):
    n=Vector(n).normalized(); bm=bmesh.new(); P=[Vector(p) for p in pts]; c=sum(P,Vector())/len(P); a=[bm.verts.new(p-n*.02) for p in P]; b=[bm.verts.new(p+n*t+(c-p)*inset) for p in P]; bm.faces.new(b); m=len(a)
    for i in range(m): bm.faces.new([a[i],a[(i+1)%m],b[(i+1)%m],b[i]])
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); f=max(bm.faces,key=lambda f:f.calc_center_median().dot(n))
    if f.normal.dot(n)<0: bmesh.ops.reverse_faces(bm,faces=bm.faces)
    return add(C,bm,id,20)
AR=.50                                             # wheel arch radius
def arches(o,ax):
    """Cuts round wheel openings out of a body."""
    names=[m.name for m in o.data.materials]
    if 'dark' not in names: o.data.materials.append(mat('dark')); names.append('dark')
    for a in ax:
        for s in(1,-1):
            c=cyl('_cut',(s*.60,a,.42),(s*1.3,a,.42),AR,'dark',36); OBJ.pop('_cut'); c.data.materials.clear(); [c.data.materials.append(mat(n)) for n in names]
            for p in c.data.polygons: p.material_index=names.index('dark')
            m=o.modifiers.new('cut','BOOLEAN'); m.object=c; m.operation='DIFFERENCE'; m.solver='EXACT'; bpy.context.view_layer.objects.active=o; bpy.ops.object.modifier_apply(modifier='cut'); bpy.data.objects.remove(c)
    o.data.set_sharp_from_angle(angle=math.radians(20))
# cab
prof=[(.56,2.36,.94),(.66,2.46,.99),(1.12,2.48,.99),(1.18,2.44,.985),(1.72,2.02,.93),(1.80,1.90,.90)]
arches(loft(C,[rrect(hw,.92,yf,.14,.06,z,k=1) for z,yf,hw in prof],'paint',cap0=True,cap1=True,sharp=12),D.AX[:1])
I=lambda z,k:float(np.interp(z,[p[0] for p in prof],[p[k] for p in prof])); fn=(0,.54,.42)
for s in(1,-1):
    F=lambda x,z:(s*x,I(z,1),z); slab([F(.05,1.22),F(.82,1.22),F(.78,1.68),F(.05,1.68)],fn,.018,'dark',.03); slab([F(.10,1.27),F(.77,1.27),F(.735,1.63),F(.10,1.63)],fn,.030,'glass',.02)
    W=lambda y,z:(s*I(z,2),y,z); n=(s,0,.1); slab([W(1.12,1.22),W(2.10,1.22),W(1.84,1.66),W(1.12,1.66)],n,.018,'dark',.03); slab([W(1.17,1.27),W(2.02,1.27),W(1.80,1.61),W(1.17,1.61)],n,.030,'glass',.02)
    slab([W(1.10,.97),W(2.12,.97),W(2.12,1.18),W(1.10,1.18)],n,.02,'paint',.02); box(C,(s*1.015,1.24,1.10),(.03,.16,.04),'black',.008); [box(C,(s*1.0,2.13,z),(.04,.06,.08),'dark',.01) for z in(1.02,1.14)]
    box(C,(s*.97,2.17,.46),(.14,.32,.035),'metal',.006); box(C,(s*.93,2.17,.53),(.03,.26,.14),'dark',.006)
    cyl(C,(s*.95,2.22,1.20),(s*1.12,2.26,1.32),.014,'black',6); box(C,(s*1.12,2.27,1.40),(.15,.05,.24),'black',.015); box(C,(s*1.12,2.242,1.40),(.12,.010,.20),'chrome')
    box(C,(s*.70,2.47,.88),(.30,.06,.20),'dark',.02); cyl('LampF',(s*.70,2.49,.88),(s*.70,2.515,.88),.075,'light',16); box(C,(s*.45,2.485,.88),(.12,.02,.07),'orange',.008)
    N=18; g=[(math.cos(math.pi*i/N),math.sin(math.pi*i/N)) for i in range(N+1)]
    for a in D.AX:
        ring=lambda x,r:[(s*x,a+y*r,.42+z*r) for y,z in g]; loft(C,[ring(1.045,AR+.03),ring(.60,AR+.03)],'olive2',closed=False,flip=s<0,sharp=25); loft(C,[ring(.60,AR-.004),ring(1.045,AR-.004),ring(1.045,AR+.03)],'dark',closed=False,flip=s<0,sharp=25)
        for x,f in((.60,1),(.598,0)):
            bm=bmesh.new(); vs=[bm.verts.new(p) for p in ring(x,AR+.03)]; q=bm.faces.new(vs); bm.normal_update()
            if (q.normal.x*s>0)!=bool(f): bmesh.ops.reverse_faces(bm,faces=[q])
            add(C,bm,'dark' if f else 'olive2')
    # frame rails, side lockers
    box(C,(s*.33,(2.2+YE)/2,.62),(.10,2.2-YE,.16),'dark',.01); box(C,(s*.80,-.32,.52),(.34,1.45,.34),'paint',.02); box(C,(s*.975,-.32,.52),(.012,1.3,.25),'dark',.004); [box(C,(s*.985,y,.58),(.02,.06,.03),'metal',.004) for y in(-.80,.16)]
    rb=D.AX[1]; [box(C,(s*1.0,(p+q)/2,.735),(.05,p-q,.13),'paint',.012) for p,q in((.85,rb+.44),(rb-.44,YE))]; [box(C,(s*1.0,y,.815),(.045,.08,.03),'metal',.006) for y in(.55,-.85,-2.50,-3.0)]
    box(C,(s*.72,YE-.02,.62),(.30,.05,.12),'black',.01); box('LampR',(s*.76,YE-.047,.62),(.14,.012,.08),'red')
    # rack: outer posts with arms reaching in; the middle stays open for the lift arm
    for y in(-.62,-2.30):
        box(C,(s*.985,y,1.52),(.09,.12,1.46),'olive2',.014); box(C,(s*.93,y,.83),(.24,.22,.07),'dark',.012)
        for z in(1.24,1.71,2.18): box(C,(s*.82,y,z+.045),(.42,.08,.05),'paint',.01); box(C,(s*.62,y,z+.012),(.10,.15,.024),'black',.004); box(C,(s*.66,y,z+.075),(.10,.05,.03),'orange',.006)
    box(C,(s*.985,-1.46,2.28),(.06,1.70,.06),'olive2',.01); cyl(C,(s*.985,-.70,.95),(s*.985,-2.22,2.18),.018,'metal',8); cyl(C,(s*.985,-2.22,.95),(s*.985,-.70,2.18),.018,'metal',8)
arches(box(C,(0,(.85+YE)/2,.755),(1.96,.85-YE,.07),lambda f:'tread' if f.normal.z>.9 else 'dark',.01),D.AX[1:]); box(C,(0,YE,.62),(1.5,.06,.20),'dark',.012)
box(C,(0,2.47,.62),(1.80,.12,.22),'dark',.03); box(C,(0,2.49,.90),(.62,.04,.20),'black',.01); [box(C,(x,2.512,.90),(.03,.02,.19),'paint',.004) for x in np.linspace(-.25,.25,6)]
for s in(1,-1): [box(C,(s*x,2.535,.62),(.16,.012,.20),'orange' if i%2 else 'white') for i,x in enumerate((.12,.30,.48,.66,.82))]
cyl(C,(.45,1.35,1.80),(.45,1.35,1.86),.09,'dark',14); cyl('LampF',(.45,1.35,1.86),(.45,1.35,1.97),.07,'beacon',14,r2=.055); box(C,(-.35,1.40,1.83),(.60,.55,.05),'olive2',.01)
box(C,(0,1.5,.56),(.8,1.3,.30),'dark',.02); [cyl(C,(-.64,a,.42),(.64,a,.42),.06,'dark',10) for a in D.AX]; cyl(C,(0,D.AX[0],.45),(0,D.AX[1],.45),.03,'metal',8)
# lift arm
px,py,pz=D.P; cyl(C,(0,py,.78),(0,py,.90),.34,'dark',28); T='turn'; cyl(T,(0,py,.905),(0,py,.97),.31,'metal',28); [box(T,(s*.155,py,1.16),(.06,.36,.44),'yellow',.016) for s in(1,-1)]; box(T,(0,py-.12,1.06),(.27,.14,.22),'yellow',.014); cyl(T,(-.21,py,pz),(.21,py,pz),.055,'metal',14); box(T,(.27,py-.02,1.08),(.14,.30,.24),'dark',.014)
def section(g,y0,y1,w,h,id): box(g,(0,py+(y0+y1)/2,pz),(w,y1-y0,h),id,.014); box(g,(0,py+y1-.03,pz),(w+.03,.07,h+.03),'dark',.008)
section('boom',-.26,1.52,.20,.22,'yellow'); [box('boom',(s*.103,py+.7,pz),(.008,1.2,.035),'black',.002) for s in(1,-1)]; section('ext1',-.12,1.62,.155,.165,'olive2'); section('ext2',-.05,1.76,.115,.12,'metal'); box('ext2',(0,py+1.86,pz),(.15,.16,.16),'yellow',.012)
S='head'; cyl(S,(0,0,-.04),(0,0,.13),.06,'metal',14); box(S,(0,0,.14),(.24,.86,.05),'yellow',.012)
for y in(-.36,.36):
    for s in(1,-1): box(S,(s*.115,y,.20),(.16,.10,.035),'black',.008,rot=('Y',-s*32)); box(S,(s*.17,y,.235),(.03,.10,.09),'orange',.006)
finish('lift',2048,H,samples=12,away={'boom':(6,0,0),'ext1':(8,0,0),'ext2':(10,0,0),'head':(12,0,2),'turn':(4,0,0)})
