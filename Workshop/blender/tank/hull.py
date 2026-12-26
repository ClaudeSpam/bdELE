import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from kit import *; from shape import *; from util import *
start(); C='Hull'
# y, belly, sponson, shoulder, roof, half width, roof half width
ST=[(-3.02,.68,.92,1.04,1.20,1.16,1.02),(-2.80,.46,.92,1.07,1.28,1.30,1.14),(1.62,.36,.92,1.07,1.28,1.30,1.10),(2.62,.46,.90,.98,1.08,1.27,.98),(3.10,.76,.87,.90,.94,.96,.80)]
def ring(s):
    y,b,p,h,r,w,rw=s; q=[(.70,b),(.80,b+.10),(.80,p),(w,p),(w,h),(rw,r)]; return [(x,y,z) for x,z in q]+[(-x,y,z) for x,z in q[::-1]]
o=loft(C,[ring(s) for s in ST],'paint',cap0=True,cap1=True,sharp=12); hole(o,0,TY,1.20,1.40,.80,40); hole(o,DX,DY,1.20,1.40,HR)
at=lambda y,i:float(np.interp(y,[s[0] for s in ST],[s[i] for s in ST])); top=lambda y:at(y,4)
R=.245; W=R*math.sqrt(3)
for s in(1,-1):
    # stepped honeycomb side armour: jagged lower edge at the front, one slab at the back
    prism(C,[(s*1.27,y,z) for y,z in((-.45,.96),(-.45,.55),(2.35,.55),(2.62,.80),(2.55,.98))],(s,0,0),.03,'dark',.0,.02)
    for r,(z0,ys) in enumerate(((.865,[2.36-W*k for k in range(7)]),(.865-1.5*R,[2.36-W*.5-W*k for k in range(6)]))):
        for k,y in enumerate(ys):
            q=[(y+a,min(z0+b,1.055)) for a,b in hexagon(R-.010,30)]; prism(C,[(s*1.30,*p) for p in q],(s,0,0),.05,'hex2' if r else 'hex',.016,.03)
    prism(C,[(s*1.27,y,z) for y,z in((-2.92,1.05),(-.56,1.05),(-.56,.66),(-.34,.40),(-2.25,.40),(-2.92,.74))],(s,0,0),.055,'skirt',.02,.03); prism(C,[(s*1.325,y,z) for y,z in((-2.80,.98),(-1.55,.98),(-1.05,.50),(-2.20,.50),(-2.80,.78))],(s,0,0),.012,'paint',.01,.01)
    box(C,(s*1.03,-.1,.90),(.46,5.3,.03),'dark')
    # nose: black light recess cut into the corner
    prism(C,[(s*.66,3.115,.79),(s*.94,3.115,.79),(s*.94,3.115,.915),(s*.66,3.115,.925)],(0,1,0),.0,'dark',0,.03); prism(C,[(s*.985,3.07,.885),(s*1.24,2.70,.905),(s*1.235,2.70,1.00),(s*.975,3.06,.925)],(s*.36,.25,.0),.015,'dark',.004,.02)
    box('LampF',(s*.80,3.118,.868),(.22,.014,.030),'light',.003); [box(C,(s*(.70+.045*k),3.118,.815),(.022,.012,.030),'stripe',0) for k in range(5)]
    cyl(C,(s*.42,3.10,.74),(s*.54,3.10,.74),.035,'dark',10); box(C,(s*.48,3.05,.74),(.08,.12,.07),'metal',.01)
    box('LampR',(s*1.02,-3.02,1.00),(.18,.05,.045),'red',.008); box(C,(s*.56,-3.02,1.02),(.58,.06,.20),'dark',.015); [box(C,(s*.56,-3.055,.95+.05*k),(.54,.02,.018),'metal') for k in range(4)]
    # engine deck
    box(C,(s*.52,-2.15,1.285),(.78,.86,.025),'dark',.01); [box(C,(s*.52,-2.52+.092*k,1.302),(.72,.050,.016),'metal',.003,rot=('X',20)) for k in range(9)]
    prism(C,[(s*1.215,y,z) for y,z in((-2.5,1.13),(-1.9,1.13),(-1.9,1.20),(-2.5,1.20))],(s*.21,0,.16),.02,'dark',.005); [prism(C,[(s*1.215,y,z) for y,z in((-2.47+k*.19,1.145),(-2.31+k*.19,1.145),(-2.31+k*.19,1.185),(-2.47+k*.19,1.185))],(s*.21,0,.16),.028,'green',.003) for k in range(3)]
    for a in WY: box(C,(s*.86,a+.08,.44),(.07,.26,.08),'dark',.015,rot=('X',26))
    for y in(.2,-1.0,-2.0): cyl(C,(s*.79,y,.74),(s*1.18,y,.74),.070,'dark',12)
    for z in(.46,.70,.94): box(C,(s*1.362,.62,z),(.035,.26,.026),'metal',.006)
# honeycomb over the deck and nose
sl=(top(2.62)-top(1.62)); 
for i in range(-3,4):
    for j in range(-1,6):
        r=.235; u=i*1.5*r; v=1.55+j*r*math.sqrt(3)*.5*2*.5*2+(r*math.sqrt(3)/2 if i%2 else 0)
        for q in[[(u+a,v+b) for a,b in hexagon(r-.012)]]:
            ok=all(abs(x)<at(y,6)-.03 and y<2.95 for x,y in q) and all(math.hypot(x,y-TY)>1.02 for x,y in q) and all(math.hypot(x-DX,y-DY)>HR+.07 for x,y in q) and all((y<1.62)==(q[0][1]<1.62) and (y<2.62)==(q[0][1]<2.62) for x,y in q)
            if ok: y0=q[0][1]; n=(0,0,1) if y0<1.62 else (0,-sl,1) if y0<2.62 else (0,.30,1); prism(C,[(x,y,top(y)) for x,y in q],(n[0],-n[1],1) if n[1]<0 else n,.018,'hex',.012)
s2=lambda y:top(y)+.0
prism(C,[(-.86,2.66,top(2.66)),(.86,2.66,top(2.66)),(.70,3.02,top(3.02)),(-.70,3.02,top(3.02))],(0,.29,1),.02,'paint2',.015)
# driver: raised rim, periscopes, lid
lathe(C,[(1.27,HR+.05),(1.315,HR+.04),(1.315,HR),(1.23,HR)],lambda f:'dark',28,axis='Z',at=(DX,DY,0),flip=False)
for q in(-.24,0,.24): box(C,(DX+q,DY+.385-abs(q)*.3,1.31),(.17,.07,.07),'dark',.012,rot=('Z',-q*110)); box(C,(DX+q*1.12,DY+.423-abs(q)*.28,1.318),(.13,.012,.04),'glass',.0,rot=('Z',-q*110))
lid('lidD',HR); well('wellD',DX,DY,1.24,HR+.12,.7)
lathe(C,[(1.27,.90),(1.30,.88),(1.30,.80),(1.20,.80)],lambda f:'dark',40,axis='Z',at=(0,TY,0),flip=False)
box(C,(0,-3.03,.84),(.34,.05,.18),'paint2',.02); box(C,(0,-3.07,.84),(.14,.06,.09),'metal',.02)
# --- running gear, each around its own middle
def wheel(g,r,w,tyre=True):
    lathe(g,[(-w/2,r*.30),(-w/2,r*.82),(-w/2,r-.02),(-w/2+.015,r),(-.025,r),(-.025,r*.80),(.025,r*.80),(.025,r),(w/2-.015,r),(w/2,r-.02),(w/2,r*.82),(w/2-.05,r*.76),(w/2-.055,r*.40),(w/2-.015,r*.34),(w/2+.005,r*.24),(w/2+.005,0)],lambda f:'rubber' if tyre and math.hypot(f.calc_center_median().y,f.calc_center_median().z)>r*.86 else 'wheel',20,flip=True)
    [cyl(g,(w/2-.02,r*.29*math.cos(a),r*.29*math.sin(a)),(w/2+.012,r*.29*math.cos(a),r*.29*math.sin(a)),.012,'metal',6) for a in[math.radians(45*k) for k in range(8)]]
wheel('road',WR,.32)
def cog(g,r):
    for x in(-.15,.15):
        pts=[]; n=11
        for k in range(n):
            for d,q in((-.32,r),(-.12,r+.055),(.12,r+.055),(.32,r)): a=2*math.pi*(k+d)/n; pts.append((q*math.cos(a),q*math.sin(a)))
        loft(g,[[(x-.02,y,z) for y,z in pts],[(x+.02,y,z) for y,z in pts]],'metal',cap0=True,cap1=True)
    cyl(g,(-.16,0,0),(.16,0,0),r*.72,'wheel',20); cyl(g,(.16,0,0),(.19,0,0),r*.4,'metal',16)
cog('sprocket',SPR[2]-.02); wheel('idler',IDL[2],.30,False)
L='link'; box(L,(0,0,0),(TW,.112,.030),'track',.006); [box(L,(q*.11,0,-.026),(.17,.074,.026),'pad',.004,open_=('+z',)) for q in(1,-1)]; box(L,(0,0,.036),(.035,.06,.046),'track',.0,taper=(.6,.5),open_=('-z',)); [box(L,(q*(TW/2-.01),.056,0),(.05,.036,.040),'track') for q in(1,-1)]
finish('hull',2048,H,samples=8,scale={'link':1.6,'road':1.2,'sprocket':1.2,'idler':1.1,'wellD':.3},away={'road':(8,0,0),'sprocket':(8,3,0),'idler':(8,-3,0),'link':(8,6,0),'lidD':(8,9,0),'wellD':(0,0,-5)})
