import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']
from kit import *; from dims import yard as D
start(); C='Cab'; px,py,pz=D.P
# carrier
box(C,(0,0,.92),(.80,5.7,.34),'dark',.02); loft(C,[rrect(hw,yb,yf,.10,.10,z,k=2) for z,yb,yf,hw in((1.02,-2.80,2.80,1.08),(1.08,-2.84,2.84,1.12),(1.20,-2.84,2.84,1.12),(1.24,-2.80,2.80,1.09))],'paint',cap0=True,cap1=True,sharp=25)
box(C,(0,2.05,1.36),(1.5,1.25,.24),'olive2',.04); [box(C,(x,2.05,1.485),(.06,1.0,.015),'black') for x in np.linspace(-.55,.55,9)]; box(C,(0,-2.30,1.32),(1.7,.7,.16),'olive2',.03)
box(C,(0,2.86,.98),(2.1,.14,.26),'dark',.03); box(C,(0,-2.86,.98),(2.1,.14,.26),'dark',.03)
for s in(1,-1):
    [box(C,(s*x,2.935,.98),(.17,.012,.24),'orange' if i%2 else 'white') for i,x in enumerate((.10,.28,.46))]; [box(C,(s*x,-2.935,.98),(.17,.012,.24),'orange' if i%2 else 'white') for i,x in enumerate((.10,.28,.46))]
    cyl(C,(s*.82,2.90,1.0),(s*.82,2.94,1.0),.10,'black',16); cyl('LampF',(s*.82,2.93,1.0),(s*.82,2.955,1.0),.08,'light',16); box('LampR',(s*.82,-2.94,1.0),(.26,.02,.11),'red'); box(C,(s*.98,2.94,1.12),(.07,.02,.06),'orange')
    g=[(.66,.0),(.52,.40),(.24,.60),(-.24,.60),(-.52,.40),(-.66,.0)]
    for a in D.AX:
        ring=lambda x,k=1,d=0:[(s*x,a+y*k,.52+z+d) for y,z in g]; loft(C,[ring(1.14),ring(.55)],'olive2',closed=False,flip=s<0,sharp=12); loft(C,[ring(.55,.95,-.02),ring(1.14,.95,-.02),ring(1.14)],'dark',closed=False,flip=s<0,sharp=12)
    box(C,(s*.86,0,.78),(.50,1.5,.44),'paint',.03); box(C,(s*1.118,0,.78),(.012,1.35,.32),'dark'); [box(C,(s*1.13,y,.86),(.02,.08,.03),'metal') for y in(-.45,.45)]; box(C,(s*1.02,.0,.50),(.20,.9,.05),'metal',.006)
    for y in(2.62,-2.62): box(C,(s*.95,y,.86),(.34,.24,.24),'dark',.015); box('legs',(s*1.05,y,.62),(.12,.12,.80),'metal',.008); box('legs',(s*1.05,y,.24),(.34,.34,.05),'orange',.012)
[cyl(C,(-.64,a,.50),(.64,a,.50),.08,'dark',10) for a in D.AX]; cyl(C,(0,py,1.22),(0,py,1.34),.72,'dark',36)
# superstructure turns with the boom: cab on the left, engine and counterweight behind
T='turn'; cyl(T,(0,py,1.345),(0,py,1.42),.68,'metal',36); box(T,(0,py-.10,1.50),(1.9,2.0,.16),'paint',.03); [box(T,(s*.19,py-.05,1.90),(.07,.80,.72),'yellow',.02) for s in(1,-1)]; cyl(T,(-.27,py,pz),(.27,py,pz),.08,'metal',16)
loft(T,[rrect(.95,py-1.62,py-.85,.05,.25,z,k=3) for z in(1.44,2.06)],'yellow',cap0=True,cap1=True,sharp=25); box(T,(0,py-1.20,2.08),(1.5,.5,.05),'dark',.01); box(T,(.62,py-.10,1.86),(.56,1.35,.56),'olive2',.04); [box(T,(.905,py-.10+y,1.86),(.012,.10,.34),'black') for y in np.linspace(-.45,.45,6)]; cyl(T,(.62,py-.55,2.14),(.62,py-.55,2.52),.045,'metal',12)
cx=-.62; prof=[(1.56,py-.50,py+.98,.32),(1.70,py-.52,py+1.06,.33),(2.10,py-.52,py+1.02,.33),(2.66,py-.44,py+.72,.30),(2.74,py-.38,py+.64,.27)]
loft(T,[[(x+cx,y,z) for x,y,z in rrect(hw,yb,yf,.06,.06,z,k=1)] for z,yb,yf,hw in prof],'paint',cap0=True,cap1=True,sharp=14)
I=lambda z,k:float(np.interp(z,[p[0] for p in prof],[p[k] for p in prof]))
def quad(pts,n,t,id):
    n=Vector(n).normalized(); bm=bmesh.new(); a=[bm.verts.new(Vector(p)-n*.01) for p in pts]; b=[bm.verts.new(Vector(p)+n*t) for p in pts]; bm.faces.new(b); m=len(a); [bm.faces.new([a[i],a[(i+1)%m],b[(i+1)%m],b[i]]) for i in range(m)]; bmesh.ops.recalc_face_normals(bm,faces=bm.faces); f=max(bm.faces,key=lambda f:abs(f.normal.dot(n)))
    if f.normal.dot(n)<0: bmesh.ops.reverse_faces(bm,faces=bm.faces)
    add(T,bm,id,20)
F=lambda x,z:(cx+x,I(z,2),z); quad([F(-.24,1.84),F(.24,1.84),F(.22,2.60),F(-.22,2.60)],(0,1,.4),.014,'glass')
for s in(1,-1): S=lambda y,z:(cx+s*I(z,3),y,z); quad([S(py-.38,1.90),S(py+.88,1.90),S(py+.66,2.58),S(py-.36,2.58)],(s,0,.06),.014,'glass')
quad([(cx-.22,I(1.95,1),1.95),(cx+.22,I(1.95,1),1.95),(cx+.20,I(2.55,1),2.55),(cx-.20,I(2.55,1),2.55)],(0,-1,.1),.014,'glass'); cyl(T,(cx,py+.1,2.74),(cx,py+.1,2.79),.07,'dark',14); cyl('LampF',(cx+.0,2.955,1.12),(cx+.0,2.96,1.12),.01,'light',6)
cyl(T,(cx,py+.1,2.79),(cx,py+.1,2.89),.055,'orange',14,r2=.043); cyl(T,(0,py+.42,1.62),(0,py+1.0,1.90),.075,'yellow',14)
def sec(g,y0,y1,w,h,id): box(g,(0,py+(y0+y1)/2,pz),(w,y1-y0,h),id,.018); box(g,(0,py+y1-.05,pz),(w+.045,.11,h+.045),'dark',.012)
sec('boom',-.40,4.55,.32,.40,'yellow'); [box('boom',(s*.164,py+2.0,pz),(.008,3.4,.05),'black') for s in(1,-1)]; box('boom',(0,py-.42,pz+.10),(.36,.34,.40),'dark',.03); cyl('boom',(-.22,py-.42,pz+.26),(.22,py-.42,pz+.26),.17,'metal',18); box('boom',(0,py+1.05,pz-.25),(.14,.24,.14),'dark',.01)
sec('ext1',-.05,4.72,.255,.325,'olive2'); sec('ext2',0,4.86,.195,.255,'metal'); box('ext2',(0,py+4.95,pz+.01),(.28,.26,.34),'yellow',.03); cyl('ext2',(-.13,py+4.99,pz-.02),(.13,py+4.99,pz-.02),.13,'dark',18)
K='hook'; box(K,(0,0,.17),(.24,.10,.28),'yellow',.03); cyl(K,(-.075,0,.22),(.075,0,.22),.13,'dark',18); [box(K,(0,s*.052,.12),(.16,.006,.10),'black') for s in(1,-1)]; cyl(K,(0,0,-.05),(0,0,.05),.03,'metal',10)
a=[(.075*math.cos(t),-.12+.075*math.sin(t)) for t in np.linspace(math.radians(100),math.radians(-190),12)]; [cyl(K,(p[0],0,p[1]),(q[0],0,q[1]),.022,'metal',8) for p,q in zip(a,a[1:])]
finish('yard',2048,H,samples=12,away={'turn':(4,0,0),'boom':(7,0,0),'ext1':(9,0,0),'ext2':(11,0,0),'hook':(13,0,2)})
