# ELE fuel tanker: Warhaul cab, four axles, oval tank, open hose cabinet at the back.
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']
from dims import fuel as D
s0=open(H+'/../truck/mil.py').read(); s0=s0[:s0.index('# --- fifth wheel')].replace('AX=(1.50,.30,-1.25,-2.30)',f'AX={D.AX}').replace('YE=-2.85',f'YE={D.YE}').replace("(0,-2.3,.60)","(0,-4.55,.60)").replace('(-.75,-1.75,-2.5)','(-.95,-2.1,-3.95,-5.4)').replace("box(C,(0,-.93,1.0),(1.0,.26,.03),'tread',.006)","")
exec(s0)
Y0,YE,Z=D.Y0,D.YE,D.TZ; N=40; TW,TH=1.13,.80; T0,T1=Y0,-5.02
def oval(y,k=1,z=Z,p=2.5):
    out=[]
    for i in range(N): a=2*math.pi*i/N; c,q=math.cos(a),math.sin(a); out.append((TW*k*math.copysign(abs(c)**(2/p),c),y,z+TH*k*math.copysign(abs(q)**(2/p),q)))
    return out
loft(C,[oval(T0+.0,.70),oval(T0-.05,.90),oval(T0-.14,1),oval(T1+.14,1),oval(T1+.05,.90),oval(T1,.70)],'paint',cap0=True,cap1=True,sharp=30,flip=False)
for y in(T0-.32,-1.95,-3.15,-4.30,T1+.32):                              # straps with buckles
    loft(C,[oval(y+.05,1.0),oval(y+.045,1.022),oval(y-.045,1.022),oval(y-.05,1.0)],'olive2',sharp=20)
    for s in(1,-1): box(C,(s*1.145,y,Z-.10),(.05,.11,.16),'metal',.012); box(C,(s*.62,y,Z-TH+.0),(.30,.16,.20),'dark',.015)
for s in(1,-1):
    box(C,(s*.40,(T0+T1)/2,1.14),(.12,T0-T1-.2,.30),'dark',.012)
    # side skirts with lockers, valves and pipes
    for y,l in((-1.05,.70),(-1.95,.95)):
        box(C,(s*.88,y,.80),(.44,l,.46),'paint',.025); box(C,(s*1.105,y,.80),(.012,l-.12,.36),'dark',.004); [box(C,(s*1.115,y+q*(l/2-.14),.92),(.02,.06,.03),'metal',.004) for q in(1,-1)]
    g=[(-2.60,-.02),(-2.76,.40),(-2.92,.53),(-4.98,.53),(-5.14,.40),(-5.30,-.02)]; ring=lambda x,d=0:[(s*x,y,.5+z+d) for y,z in g]
    loft(C,[ring(1.10),ring(.56)],'paint',closed=False,flip=s<0,sharp=12); loft(C,[ring(.56,-.02),ring(1.10,-.02),ring(1.10)],'dark',closed=False,flip=s<0,sharp=12)
    cyl(C,(s*1.02,T0-.2,1.24),(s*1.02,T1+.1,1.24),.045,'metal',10); [box(C,(s*1.0,y,1.24),(.10,.05,.13),'dark',.008) for y in(-1.2,-2.4,-3.6,-4.7)]
    # rail round the walkway
    for y in np.linspace(T0-.25,T1+.25,5): cyl(C,(s*.50,y,Z+TH-.04),(s*.50,y,Z+TH+.34),.018,'orange',6)
    cyl(C,(s*.50,T0-.23,Z+TH+.34),(s*.50,T1+.23,Z+TH+.34),.022,'orange',8); cyl(C,(s*.50,T0-.23,Z+TH+.17),(s*.50,T1+.23,Z+TH+.17),.014,'orange',6)
box(C,(0,(T0+T1)/2,Z+TH+.005),(.92,T0-T1-.42,.04),'tread',.006)
for y in(-1.35,-2.75,-4.10):                                             # filler lids
    cyl(C,(0,y,Z+TH),(0,y,Z+TH+.09),.27,'metal',24); cyl(C,(0,y,Z+TH+.09),(0,y,Z+TH+.13),.23,'olive2',24); box(C,(0,y+.24,Z+TH+.11),(.12,.08,.06),'dark',.012); box(C,(0,y-.18,Z+TH+.15),(.16,.04,.05),'black',.01)
# hose cabinet, open to the back and the sides
c0,c1=T1+.02,YE; cm=(c0+c1)/2; box(C,(0,cm,1.02),(2.24,c0-c1,.10),'tread',.012); box(C,(0,cm,2.52),(2.24,c0-c1,.08),'paint',.02); box(C,(0,c0-.02,1.76),(2.2,.05,1.48),'dark',.01)
for s in(1,-1):
    box(C,(s*1.07,c1+.05,1.77),(.09,.09,1.44),'paint',.014); box(C,(s*1.07,c0-.09,1.77),(.09,.09,1.44),'paint',.014); box(C,(s*1.075,cm,2.36),(.05,c0-c1-.1,.24),'paint',.01)
cyl(C,(-.98,cm,2.58),(-.98,cm,2.64),.09,'dark',14); cyl('LampF',(-.98,cm,2.64),(-.98,cm,2.75),.07,'beacon',14,r2=.055)
rx,ry,rz=D.REEL                                                          # the reel stands across the truck
[box(C,(s*.52,ry,1.24),(.07,.34,.40),'yellow',.015) for s in(1,-1)]; cyl(C,(-.60,ry,rz),(.60,ry,rz),.05,'metal',12)
R='reel'; [lathe(R,[(s*.44-.02,.16),(s*.44-.02,.37),(s*.44+.02,.37),(s*.44+.02,.16),(s*.44-.02,.16)],'yellow',28,'X',(0,0,0)) for s in(1,-1)]
for s in(1,-1): [box(R,(s*.44,.24*math.cos(a),.24*math.sin(a)),(.05,.05,.05),'dark',.008) for a in np.arange(0,6.2,math.pi/3)]
for i in range(9): x=-.36+i*.09; lathe(R,[(-.045,.22),(-.03,.285),(0,.305),(.03,.285),(.045,.22)],'black',28,'X',(x,0,0))
cyl(R,(-.42,0,0),(.42,0,0),.20,'dark',20)
box(C,(.86,ry+.02,1.72),(.34,.42,.62),'dark',.02); box(C,(.86,ry-.20,1.80),(.26,.03,.36),'white',.006)     # pump and gauges
for i,z in enumerate((1.90,1.72)): cyl(C,(.86,ry-.205,z),(.86,ry-.235,z),.065,'metal',16); cyl(C,(.86,ry-.234,z),(.86,ry-.24,z),.052,'chrome',16)
cyl(C,(.86,ry-.02,1.42),(.86,ry-.02,1.10),.055,'metal',10); cyl(C,(.86,ry-.02,1.44),(.50,ry-.02,1.44),.045,'metal',10); cyl(C,(-.86,ry,1.10),(-.86,ry,1.42),.10,'red',14); cyl(C,(-.86,ry,1.42),(-.86,ry,1.50),.04,'dark',8); box(C,(-.86,ry+.02,1.54),(.05,.16,.03),'dark',.006)
box(C,(-.80,c0-.10,1.95),(.36,.10,.40),'orange',.02)
# ladder on the back left
for x in(-1.02,-.72): cyl(C,(x,c1-.07,.72),(x,c1-.07,Z+TH+.34),.020,'orange',8)
for z in np.arange(.80,3.0,.235): cyl(C,(-1.02,c1-.07,z),(-.72,c1-.07,z),.015,'metal',6)
box(C,(0,c1-.03,.96),(2.24,.05,.14),'paint',.012); box('sign',(.18,c1-.02,2.52),(1.40,.05,.15),'white',.004); box(C,(0,c1-.10,.60),(2.1,.12,.14),'paint',.02); [box(C,(s*.6,c1-.05,.78),(.07,.07,.42),'dark',.01) for s in(1,-1)]
for s in(1,-1): box(C,(s*.90,c1-.05,.80),(.36,.03,.15),'dark',.01); box('LampR',(s*.96,c1-.07,.80),(.18,.012,.09),'red'); box(C,(s*.78,c1-.07,.80),(.10,.012,.09),'orange')
finish('fuel',2048,H,samples=12,scale={'sign':4,'reel':1.2},away={'reel':(5,0,0)})
