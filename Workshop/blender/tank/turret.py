import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from kit import *; from shape import *; from util import *
start(); Y='body'; G='gun'; B='barrel'
lathe('base',[(0,.88),(.05,.86),(.05,.79),(-.08,.79)],lambda f:'dark',40,axis='Z')
def P(k): return [(x,y,z) for x,y,z in k]+[(-x,y,z) for x,y,z in k[::-1]]
neck=[(.34,.98,.03),(.84,.42,.03),(.88,-.92,.03),(.74,-1.36,.03),(.72,-2.05,.20)]
chin=[(.30,1.34,.07),(.98,.52,.07),(1.06,-.98,.07),(.82,-1.44,.10),(.80,-2.14,.22)]
waist=[(.24,1.86,.27),(1.31,.22,.24),(1.33,-.92,.24),(1.04,-1.50,.27),(.98,-2.34,.31)]
roof=[(.19,1.62,.55),(.86,.62,ROOF),(.92,-.90,ROOF),(.84,-1.50,ROOF),(.80,-2.26,ROOF-.05)]
o=loft(Y,[P(neck),P(chin),P(waist),P(roof)],lambda f:'dark' if f.calc_center_median().z<.075 or(f.normal.z<-.5) else 'paint',cap0=True,cap1=True,sharp=10)
hole(o,0,0,-.10,.12,.79,40)
bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm,geom=[f for f in bm.faces if all(math.hypot(v.co.x,v.co.y)<.795 and v.co.z<.125 for v in f.verts)],context='FACES'); bm.to_mesh(o.data); bm.free()
[hole(o,s*CX,0,ROOF-.07,ROOF+.2,HR) for s in(1,-1)]
lerp=lambda a,u,v:tuple((Vector(a[0]).lerp(Vector(a[1]),u)).lerp(Vector(a[3]).lerp(Vector(a[2]),u),v))
def plate(a,quad,t,id,inset=.012):
    n=(Vector(a[1])-Vector(a[0])).cross(Vector(a[3])-Vector(a[0])); n=-n if n.z<0 else n; prism(Y,[lerp(a,*q) for q in quad],n,t,id,inset)
sx=lambda s,p:(s*p[0],p[1],p[2])
for s in(1,-1):
    f=[sx(s,waist[0]),sx(s,waist[1]),sx(s,roof[1]),sx(s,roof[0])]; plate(f,((.10,.12),(.95,.10),(.93,.86),(.16,.84)),.022,'paint2')          # long front wedge
    m=[sx(s,waist[1]),sx(s,waist[2]),sx(s,roof[2]),sx(s,roof[1])]; plate(m,((.05,.12),(.45,.12),(.45,.88),(.05,.88)),.02,'hex'); plate(m,((.49,.12),(.95,.12),(.95,.88),(.49,.88)),.02,'hex')
    b=[sx(s,waist[3]),sx(s,waist[4]),sx(s,roof[4]),sx(s,roof[3])]; plate(b,((.08,.14),(.62,.14),(.62,.86),(.08,.86)),.02,'paint2'); plate(b,((.68,.2),(.94,.2),(.94,.8),(.68,.8)),.02,'hex')
    # three hanging hexagons; the front one is the smoke launcher
    n=Vector((s,0,-.10)).normalized(); r=.195; w=r*math.sqrt(3)
    for k in range(3):
        c=Vector((s*1.315,.0-w*k,.16)); q=[tuple(c+Vector((s*b*.10,a,b))) for a,b in hexagon(r-.008,30)]; prism(Y,q,n,.055,'dark' if k==0 else 'hex',.022,.10)
        if k==0:
            for a,b in hexagon(.105,0): p=c+Vector((s*b*.1,a,b)); cyl(Y,p+n*.04,p+n*.075,.036,'metal',10); cyl(Y,p+n*.074,p+n*.079,.027,'white',10)
    # hatch rims, sights and rails
    lathe(Y,[(ROOF-.01,HR+.05),(ROOF+.035,HR+.04),(ROOF+.035,HR),(ROOF-.05,HR)],lambda f:'dark',28,axis='Z',at=(s*CX,0,0))
    for q in(-.24,0,.24): box(Y,(s*CX+q,.385-abs(q)*.3,ROOF+.03),(.17,.07,.07),'dark',.012,rot=('Z',-q*110)); box(Y,(s*CX+q*1.12,.423-abs(q)*.28,ROOF+.038),(.13,.012,.04),'glass',.0,rot=('Z',-q*110))
    cyl(Y,(s*.62,-1.98,ROOF-.04),(s*.62,-1.98,ROOF+.06),.028,'dark',8); cyl(Y,(s*.62,-1.98,ROOF+.05),(s*.62,-2.06,1.75-.3*(s>0)),.007,'black',5)
    box(Y,(s*.50,-2.30,.45),(.62,.06,.17),'dark',.015); [box(Y,(s*(.26+.12*k),-2.335,.45),(.05,.02,.14),'metal',.004) for k in range(5)]
box(Y,(0,1.60,.42),(.40,.42,.26),'dark',.03)
prism(Y,[(-.13,.95,ROOF-.065),(.13,.95,ROOF-.065),(.10,1.45,.585),(-.10,1.45,.585)],(0,.1,1),.02,'dark',.01) if 0 else None
box(Y,(0,-1.98,ROOF-.02),(.34,.30,.03),'dark',.008); box('flap',(0,.13,.012),(.29,.26,.022),'paint2',.006); cyl(Y,(-.34,-2.02,ROOF-.02),(-.34,-2.02,ROOF+.05),.075,'metal',14,r2=.05)
[prism(Y,[(q*.42+a,-1.30+b,ROOF) for a,b in hexagon(.20)],(0,0,1),.016,'hex',.012) for q in(1,-1)]
# --- low armoured sight station: ring, yoke that turns, head that tilts
cyl(Y,(0,-.92,ROOF-.01),(0,-.92,ROOF+.03),.20,'dark',20)
S='sight'; cyl(S,(0,0,0),(0,0,.04),.17,'metal',20); [prism(S,[(q*.125,y,z) for y,z in((-.14,.03),(.12,.03),(.06,.24),(-.05,.27),(-.12,.20))],(q,0,0),.05,'paint2',.015,.0) for q in(1,-1)]
E_='eye'; loft(E_,[[(q*w,y,z+h) for q,z in((-1,-.075),(1,-.075),(1,.045),(.6,.085),(-.6,.085),(-1,.045))] for y,w,h in((-.24,.06,0),(-.10,.11,0),(.17,.11,0),(.21,.10,0))],'paint',cap0=True,cap1=True,sharp=12); box(E_,(0,.212,0),(.17,.012,.11),'dark',.003); cyl(E_,(-.035,.215,0),(-.035,.226,0),.045,'lens',18); cyl(E_,(.045,.215,.025),(.045,.224,.025),.020,'lens',12); cyl(E_,(.045,.215,-.03),(.045,.224,-.03),.015,'orange',10)
# --- gun: one long wedge that carries the roof line forward, black underneath
tr=lambda y:y-GY
def sec(y,hw,b,t,s=0): return [(hw*.7,tr(y),b),(hw,tr(y)+s*.3,b+.05),(hw,tr(y)+s*.7,t-.05),(hw*.55,tr(y)+s,t),(-hw*.55,tr(y)+s,t),(-hw,tr(y)+s*.7,t-.05),(-hw,tr(y)+s*.3,b+.05),(-hw*.7,tr(y),b)]
loft(G,[sec(1.35,.165,-.10,.20),sec(1.95,.165,-.13,.185),sec(2.35,.15,-.07,.165),sec(3.30,.115,-.07,.115,.22)],lambda f:'dark' if f.normal.z<-.75 else 'paint',cap0=True,cap1=True,sharp=12)
for s in(1,-1):
    for k in range(3): y=2.92+k*.13; w=lambda y:.150-.035*(y-2.35)/.95+.001; prism(G,[(s*w(yy),tr(yy),z) for yy,z in((y,-.02),(y+.06,-.02),(y+.13,.07),(y+.07,.07))],(s,0,0),.004,'black',0,.01)
cyl(G,(.215,tr(1.50),-.02),(.215,tr(2.15),-.02),.016,'gun',10); box(G,(.205,tr(1.62),-.02),(.09,.34,.08),'dark',.015)
rb=.062; lathe(B,[(tr(2.9),rb+.010),(tr(3.75),rb+.010),(tr(3.75),rb),(tr(4.08),rb),(tr(4.08),rb+.016),(tr(MUZ)-.01,rb+.016),(tr(MUZ),rb+.006),(tr(MUZ),.040),(tr(MUZ)-.35,.040),(tr(MUZ)-.35,0)],lambda f:'gun',20,axis='Y',flip=True)
[box(B,(0,tr(4.13)+.055*k,rb+.012),(.10,.026,.022),'black') for k in range(5)]; [box(B,(q*(rb+.012),tr(4.13)+.055*k,0),(.022,.026,.08),'black') for k in range(5) for q in(1,-1)]
lid('lid',HR); well('wellT',0,0,.60,.85,1.4)
finish('turret',2048,H,samples=8,scale={'sight':1.3,'eye':1.6,'flap':1.2,'wellT':.2},away={'base':(-6,0,0),'gun':(6,0,0),'barrel':(8,0,0),'sight':(-6,4,0),'eye':(-6,6,0),'flap':(-6,8,0),'lid':(-6,10,0),'wellT':(0,0,-6)})
