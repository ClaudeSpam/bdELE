# Warhaul reload crane: the 8x8 cab on a long frame, four munitions on a spine, telescopic crane behind the cab.
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']
from dims import crane as D
s0=open(H+'/../truck/mil.py').read(); s0=s0[:s0.index('# --- fifth wheel')].replace('AX=(1.50,.30,-1.25,-2.30)',f'AX={D.AX}').replace('YE=-2.85',f'YE={D.YE}').replace("(0,-2.3,.60)","(0,-5.2,.60)").replace('(-.75,-1.75,-2.5)','(-.75,-1.75,-2.7,-3.5,-4.7,-6.2)').replace("box(C,(0,-.93,1.0),(1.0,.26,.03),'tread',.006)","")
exec(s0)
# deck and lockers
Y0,Y1=-1.35,D.YE; box(C,(0,(Y0+Y1)/2,1.20),(1.96,Y0-Y1,.07),lambda f:'tread' if f.normal.z>.9 else 'dark',.01)
for s in(1,-1):
    box(C,(s*.99,(Y0+Y1)/2,1.17),(.05,Y0-Y1+.03,.15),'paint',.012)
    for y in np.arange(-1.7,-7.2,-.9): box(C,(s*.99,y,1.26),(.045,.09,.03),'metal',.006)
    for y,l in((-2.35,1.05),(-3.25,.50),(-6.35,.95)):
        box(C,(s*.78,y,.90),(.38,l,.46),'paint',.02); box(C,(s*.975,y,.90),(.012,l-.12,.36),'dark',.004); [box(C,(s*.985,y+q*(l/2-.14),1.0),(.02,.05,.03),'metal',.004) for q in(1,-1)]
    for y in(-1.58,-7.0): box(C,(s*.84,y,.92),(.20,.20,.44),'dark',.012); box('legs',(s*.84,y,.40),(.11,.11,.62),'metal',.008); box('legs',(s*.84,y,.09),(.36,.32,.05),'orange',.012)
# spine rack: arms reach outwards, so a munition lifts straight up or slides out sideways
for y in(-2.1,-3.9,-5.7):
    box(C,(0,y,1.80),(.12,.20,1.14),'olive2',.014)
    for z in(1.62,2.38):
        box(C,(0,y,z-.275),(1.36,.13,.07),'paint',.012)
        for s in(1,-1): [box(C,(s*.5+q*.16,y,z-.205),(.13,.16,.05),'black',.01,rot=('Y',-q*28)) for q in(1,-1)]; box(C,(s*.70,y,z-.19),(.04,.13,.12),'orange',.008)
box(C,(0,-3.9,2.32),(.07,3.8,.06),'olive2',.01)
box(C,(0,D.RY-.10,1.98),(.14,.10,1.5),'olive2',.014)
for x,z in D.RACK: box(C,(x/2,D.RY-.10,z),(.5,.07,.10),'paint',.01); cyl(C,(x,D.RY-.14,z),(x,D.RY-.005,z),.13,'dark',20); cyl(C,(x,D.RY-.02,z),(x,D.RY,z),.09,'orange',20)
# crane pedestal
px,py,pz=D.P; box(C,(0,py,1.12),(1.30,.86,.20),'paint',.02); cyl(C,(0,py,1.2),(0,py,1.42),.40,'dark',28); [cyl(C,(.33*math.cos(a),py+.33*math.sin(a),1.42),(.33*math.cos(a),py+.33*math.sin(a),1.445),.022,'metal',6) for a in np.arange(0,6.28,.523)]
T='turn'; cyl(T,(0,py,1.43),(0,py,1.52),.38,'metal',28); box(T,(0,py-.02,2.12),(.42,.44,1.24),'yellow',.03,taper=(.8,.85)); [box(T,(s*.20,py,2.94),(.07,.42,.56),'yellow',.02) for s in(1,-1)]; cyl(T,(-.27,py,pz),(.27,py,pz),.075,'metal',16)
box(T,(-.30,py-.02,1.95),(.20,.34,.50),'dark',.02); box(T,(-.405,py-.02,2.02),(.012,.26,.26),'black',.004); cyl(T,(.24,py+.05,1.72),(.24,py+.05,2.55),.035,'black',8); box(T,(0,py+.23,1.9),(.26,.03,.5),'black',.006)
B='boom'
def section(g,y0,y1,w,h,id,tip=True):
    box(g,(0,py+(y0+y1)/2,pz),(w,y1-y0,h),id,.022)
    if tip: box(g,(0,py+y1-.05,pz),(w+.045,.12,h+.045),'dark',.012)
section(B,-.62,2.95,.30,.38,'yellow'); [box(B,(s*.155,py+1.2,pz),(.012,2.6,.05),'black',.003) for s in(1,-1)]; cyl(B,(0,py-.35,pz+.29),(0,py-.05,pz+.29),.10,'dark',16); box(B,(0,py-.20,pz+.22),(.26,.42,.06),'dark',.01); box(B,(0,py-.66,pz),(.36,.10,.42),'black',.02)
for s in(1,-1): cyl(B,(s*.07,py+.1,pz-.24),(s*.07,py+1.3,pz-.24),.035,'chrome',10)
section('ext1',-.20,3.20,.24,.31,'olive2'); section('ext2',-.10,3.42,.18,.24,'metal')
box('ext2',(0,py+3.55,pz),(.20,.26,.28),'yellow',.02); cyl('ext2',(-.06,py+D.L0,pz-.05),(.06,py+D.L0,pz-.05),.11,'dark',18); box('ext2',(0,py+3.68,pz+.06),(.10,.05,.10),'orange',.01)
# spreader bar, modelled at its own origin
S='head'; box(S,(0,0,0),(.11,1.60,.10),'yellow',.014)
for y in(-.75,.75): box(S,(0,y,0),(.15,.12,.15),'dark',.012); cyl(S,(0,y,.06),(0,y,.13),.035,'metal',10); cyl(S,(0,y,-.12),(0,y,-.06),.03,'metal',8)
for y in(-.45,0,.45): box(S,(0,y,0),(.114,.10,.104),'black')
finish('crane',2048,H,samples=12,away={'boom':(6,0,0),'ext1':(8,0,0),'ext2':(10,0,0),'head':(12,0,2),'turn':(4,0,0)})
