# Radar trailer on the standard hitch: cabin with a turning search antenna on a mast, and a folding tracking array on a turntable.
import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..'); from kit import *
start(); T='Trailer'; F,R=.6,-5.0; AX=(-3.5,-4.42)
TT=(-3.75,1.20); HG=(0,-4.55,1.56); CB=(-3.72,1.40); RP=(-2.45,1.60); MA=(0,-.45,2.62)
# chassis: solid front deck, open slot at the back for the lifting rams
box(T,(0,(F+R)/2,1.165),(1.94,F-R,.07),lambda f:'tread' if f.normal.z>.9 else 'dark',.01)
for s in(1,-1):
    box(T,(s*.99,(F+R)/2,1.13),(.05,F-R+.04,.17),'olive',.012); box(T,(s*.40,(R-1.55)/2,1.0),(.10,-R-1.55,.28),'dark',.01); box(T,(s*.40,-.35,1.105),(.10,1.7,.05),'dark',.008)
    for y in(.2,-.8,-1.8,-2.8,-3.8,-4.7): box(T,(s*.99,y,1.225),(.045,.09,.03),'metal',.006)
    for a in AX:
        ring=lambda x,r:[(s*x,a+r*math.cos(t),.42+r*math.sin(t)) for t in [math.radians(22+136*i/8) for i in range(9)]]
        loft(T,[ring(.98,.52),ring(.62,.52)],'olive',closed=False,flip=s<0); loft(T,[ring(.62,.49),ring(.98,.49),ring(.98,.52)],'dark',closed=False,flip=s<0)
    # side lockers with handles and hinges
    for y,l in((-2.32,1.12),):      # nothing hangs below the deck ahead of y=-1.25: the truck's rear wheels swing there
        box(T,(s*.80,y,.88),(.36,l,.46),'olive',.02); box(T,(s*.985,y,.88),(.012,l-.12,.36),'panel',.004); [box(T,(s*.996,y+d,.98),(.02,.05,.03),'metal',.004) for d in(-l*.3,l*.3)]
    # legs: front pair and rear pair share one retracting mesh
    for y in(-1.45,-4.92):
        box(T,(s*.62,y,.89),(.17,.15,.46),'dark',.012); box('legs',(s*.62,y,.37),(.09,.09,.62),'metal',.008); box('legs',(s*.62,y,.065),(.30,.26,.05),'orange',.012)
    box(T,(s*.78,R-.02,1.0),(.30,.05,.12),'black',.01); box('LampR',(s*.82,R-.047,1.0),(.14,.012,.08),'red')
for y in(.3,-.6,-1.45,-2.25): box(T,(0,y,1.08),(1.9,.08,.09),'dark',.006)
box(T,(0,R-.0,1.0),(1.5,.06,.24),'olive',.012); box(T,(0,-3.96,1.0),(.8,.10,.12),'dark',.006)
box(T,(0,0,1.075),(1.0,.9,.03),'metal',.005); cyl(T,(0,0,1.07),(0,0,.95),.045,'metal',14); cyl(T,(0,0,.985),(0,0,.95),.06,'metal',14)
for a in AX: cyl(T,(-.62,a,.42),(.62,a,.42),.06,'dark',10); [box(T,(s*.40,a,.70),(.09,.5,.36),'dark',.02) for s in(1,-1)]

# ---- equipment cabin
cy,cl=-.47,1.94; y0,y1=cy-cl/2,cy+cl/2
box(T,(0,cy,1.90),(1.86,cl,1.38),lambda f:'roof' if f.normal.z>.8 else 'olive',.07)
for s in(1,-1):
    box(T,(s*.925,cy-.45,1.84),(.035,.66,1.10),'panel',.012); box(T,(s*.948,cy-.70,1.84),(.03,.05,.16),'metal',.006); [box(T,(s*.945,cy-.14,z),(.03,.06,.10),'dark',.006) for z in(1.50,2.20)]
    box(T,(s*.925,cy+.45,2.12),(.04,.62,.50),'dark',.01); [box(T,(s*.948,cy+.45,1.93+.075*i),(.03,.56,.030),'olive',.004,rot=('Y',s*28)) for i in range(6)]
    box(T,(s*.925,cy+.45,1.52),(.035,.62,.42),'panel',.012); [cyl(T,(s*.93,cy+.25+.2*i,1.52),(s*.985,cy+.25+.2*i,1.52),.055,('orange','metal','metal')[i],14) for i in range(3)]
    for y in(y0+.05,y1-.05): box(T,(s*.90,y,1.90),(.09,.09,1.36),'dark',.015)
    box(T,(s*.62,y0-.06,1.32),(.30,.12,.05),'tread',.006)
    [cyl(T,(s*.70-.0,y0-.05,1.45+.24*i),(s*.42,y0-.05,1.45+.24*i),.014,'metal',8) for i in range(5)] if s>0 else None
    if s>0: [cyl(T,(x,y0-.05,1.38),(x,y0-.05,2.72),.016,'metal',8) for x in(.42,.70)]
box(T,(-.42,y0-.02,1.84),(.60,.035,1.08),'panel',.012); box(T,(-.18,y0-.045,1.84),(.05,.03,.16),'metal',.006)
box(T,(0,y0-.02,2.40),(1.5,.05,.10),'orange',.01)
box(T,(0,y1+.02,1.95),(1.0,.05,.62),'panel',.014); [box(T,(0,y1+.05,1.74+.085*i),(.90,.03,.034),'dark',.004,rot=('X',-28)) for i in range(6)]; [box(T,(q,y1+.02,1.90),(.10,.05,.9),'dark',.01) for q in(-.70,.70)]
# roof: cooler with fans, exhaust, mast collar
for x in(-.56,.56):
    box(T,(x,.18,2.70),(.56,.50,.22),'dark',.02); lathe(T,[(0,.20),(.035,.20),(.035,.175),(.012,.175),(.012,.0)],'black',22,axis='Z',at=(x,.18,2.80)); [box(T,(x,.18,2.822),(.36,.02,.012),'metal',.002,rot=('Z',a)) for a in(0,60,120)]
    box(T,(x,-1.12,2.66),(.44,.34,.14),'olive',.03)
cyl(T,(0,MA[1],2.56),(0,MA[1],2.74),.21,'dark',20); cyl(T,(0,MA[1],2.72),(0,MA[1],2.76),.17,'metal',20)
cyl(T,(.78,-.55,2.55),(.78,-.55,2.92),.05,'black',14); cyl(T,(.78,-.55,2.90),(.78,-.62,2.99),.05,'black',14)
# cable drums and power box between cabin and turntable
for x in(-.50,.50):
    cyl(T,(x-.20,-1.78,1.46),(x+.20,-1.78,1.46),.17,'black',18); [cyl(T,(x+q*.20,-1.78,1.46),(x+q*.235,-1.78,1.46),.235,'orange',20) for q in(1,-1)]; [box(T,(x+q*.19,-1.78,1.30),(.05,.12,.20),'dark',.006) for q in(1,-1)]
# ---- mast (slides up) and search antenna (turns); modelled in place, stowed
for a,b,r in((1.55,2.80,.115),): cyl('mast',(0,MA[1],a),(0,MA[1],b),r,'metal',18)
cyl('mast',(0,MA[1],2.77),(0,MA[1],2.86),.20,'olive',20); cyl('mast',(0,MA[1],2.86),(0,MA[1],2.90),.15,'metal',18)
y=MA[1]; Z=3.27
cyl('scan',(0,y,2.90),(0,y,3.04),.15,'dark',18); box('scan',(0,y-.02,3.10),(.40,.34,.16),'olive',.03)
n=14; W=.98; bend=lambda x:-.13*(x/W)**2
ring=lambda x:[(x,y+.20+bend(x)*-1,Z-.33),(x,y+.20-bend(x),Z+.33),(x,y+.10-bend(x),Z+.30),(x,y+.10-bend(x),Z-.30)]
loft('scan',[ring(W*(2*i/n-1)) for i in range(n+1)],lambda f:'face' if f.normal.y>.8 else 'olive',cap0=True,cap1=True)
for x in(-.66,-.33,0,.33,.66): box('scan',(x,y+.065-bend(x),Z),(.045,.07,.60),'dark',.008)
box('scan',(0,y+.055,Z),(1.45,.05,.07),'dark',.008); [box('scan',(s*.17,y+.0,Z-.10),(.06,.20,.30),'dark',.01) for s in(1,-1)]
box('scan',(0,y+.17,Z+.40),(1.30,.10,.11),lambda f:'face2' if f.normal.y>.8 else 'panel',.015); [box('scan',(q,y+.15,Z+.33),(.05,.05,.08),'dark') for q in(-.45,.45)]
box('scan',(0,y-.26,3.12),(.34,.20,.20),'dark',.02)           # counterweight
# ---- turntable
lathe(T,[(0,.62),(.05,.62),(.07,.58),(.07,0)],'dark',36,axis='Z',at=(0,TT[0],1.195))
lathe('yaw',[(0,.0),(0,.54),(.09,.54),(.11,.50),(.11,0)],'olive',36,axis='Z',at=(0,TT[0],1.27),flip=True)
for s in(1,-1):
    box('yaw',(s*.34,(TT[0]+HG[1])/2+.05,1.40),(.10,1.02,.10),'olive',.012); box('yaw',(s*.34,HG[1],1.47),(.10,.22,.24),'olive',.02); cyl('yaw',(s*.27,HG[1],HG[2]),(s*.42,HG[1],HG[2]),.075,'metal',16)
    box('yaw',(s*.20,CB[0],1.40),(.05,.18,.12),'dark',.01)
box('yaw',(0,HG[1]+.12,1.40),(.62,.10,.08),'dark',.01)
# ---- tracking array: lies face up, hinge at its rear end
P='panel'; L0,L1=-4.62,-1.96; zc=1.83; hw=.93; c=.17
oct=lambda k,z:[(hw-k,L0+c,z),(hw-k,L1-c,z),(hw-k-c+.0,L1-k,z),(-hw+k+c,L1-k,z),(-hw+k,L1-c,z),(-hw+k,L0+c,z),(-hw+k+c,L0+k,z),(hw-k-c,L0+k,z)]
loft('array',[oct(.06,1.68),oct(0,1.73),oct(0,1.90),oct(.03,1.93)],'olive',cap0=True)
loft('array',[oct(.03,1.93),oct(.10,1.93),oct(.12,1.905)],'dark'); loft('array',[oct(.12,1.905),oct(.121,1.905)],'face',cap1=True)
for s in(1,-1):
    box('array',(s*.34,(L0+L1)/2-.02,1.63),(.09,2.45,.12),'dark',.012); box('array',(s*.27,HG[1],1.60),(.05,.20,.20),'olive',.014); box('array',(s*.20,RP[0],1.61),(.05,.16,.12),'metal',.01)
    for y in(-4.0,-2.6): box('array',(s*(hw+.012),y,1.82),(.03,.34,.12),'panel',.006)
    box('array',(s*(hw+.012),-3.3,1.82),(.03,.12,.17),'orange',.006)
for y in(-4.2,-3.4,-2.05): box('array',(0,y,1.64),(1.5,.09,.09),'dark',.01)
# small auxiliary arrays along the bottom edge
[box('array',(q,L0+.20,1.93),(.24,.17,.05),lambda f:'face2' if f.normal.z>.8 else 'dark',.01) for q in(-.45,-.15,.15,.45)]
# rams, pointing up at the origin of their own pivot
cyl('ram',(0,0,-.05),(0,0,1.02),.050,'olive',16); cyl('ram',(0,0,.98),(0,0,1.05),.058,'metal',16); cyl('ram',(-.06,0,0),(.06,0,0),.06,'metal',12)
cyl('rod',(0,0,0),(0,0,1.10),.030,'chrome',14); cyl('rod',(-.06,0,0),(.06,0,0),.052,'metal',12)
if 'fast' in sys.argv: finish('radar',1024,H,samples=4,scale={'legs':.7},away={'ram':(20,0,2),'rod':(22,0,2)})
else: finish('radar',2048,H,samples=16,scale={'legs':.7},away={'ram':(20,0,2),'rod':(22,0,2)})
import json; json.dump(dict(TT=TT,HG=HG,CB=CB,RP=RP,MA=MA),open(H+'/radar.json','w'))
