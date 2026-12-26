# Warhaul heavy missile loader: 8x8 cab, six axles, sliding rails for one to four missiles, three-section crane behind the cab.
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']
from dims import heavy as D
s0=open(H+'/../truck/mil.py').read(); s0=s0[:s0.index('# --- fifth wheel')].replace('AX=(1.50,.30,-1.25,-2.30)',f'AX={D.AX}').replace('YE=-2.85',f'YE={D.YE}').replace("(0,-2.3,.60)","(0,-11.2,.60)").replace('(-.75,-1.75,-2.5)','(-.75,-1.75,-2.7,-3.7,-4.7,-5.7,-7.7,-9.1,-10.5,-12.2)').replace("box(C,(0,-.93,1.0),(1.0,.26,.03),'tread',.006)","")
exec(s0)
Y0,Y1=-2.05,D.YE; mid=(Y0+Y1)/2; box(C,(0,mid,1.205),(2.24,Y0-Y1,.07),lambda f:'tread' if f.normal.z>.9 else 'dark',.01)
for s in(1,-1):
    box(C,(s*.52,mid,1.08),(.10,Y0-Y1-.1,.18),'dark',.01); box(C,(s*1.13,mid,1.165),(.06,Y0-Y1+.03,.17),'paint',.012)
    for y in np.arange(-2.6,-13,-1.1): box(C,(s*1.165,y,1.165),(.03,.10,.05),'metal',.006)
    # between cab and bogie: lockers, a long tank, a step
    for y,l in((-2.75,.72),(-3.62,.90)):
        box(C,(s*.86,y,.80),(.46,l,.52),'paint',.02); box(C,(s*1.095,y,.80),(.012,l-.12,.42),'dark',.004); [box(C,(s*1.105,y+q*(l/2-.14),.92),(.02,.06,.03),'metal',.004) for q in(1,-1)]
    cyl(C,(s*.84,-4.25,.80),(s*.84,-5.95,.80),.26,'olive2',24); [cyl(C,(s*.84,y-.03,.80),(s*.84,y+.03,.80),.27,'dark',24) for y in(-4.55,-5.1,-5.65)]
    # one long fender over the four rear axles, flaps at both ends
    g=[(-6.22,-.02),(-6.40,.40),(-6.56,.53),(-11.64,.53),(-11.80,.40),(-11.98,-.02)]; ring=lambda x,d=0:[(s*x,y,.5+z+d) for y,z in g]
    loft(C,[ring(1.12),ring(.56)],'paint',closed=False,flip=s<0,sharp=12); loft(C,[ring(.56,-.02),ring(1.12,-.02),ring(1.12)],'dark',closed=False,flip=s<0,sharp=12)
    # jacks
    for y in(-2.22,-12.55): box(C,(s*.93,y,.90),(.24,.24,.46),'dark',.012); box('legs',(s*.93,y,.40),(.13,.13,.62),'metal',.008); box('legs',(s*.93,y,.09),(.42,.40,.06),'orange',.012)
    box(C,(s*.86,D.YE-.03,1.165),(.34,.03,.10),'red' if 0 else 'dark',.004); box(C,(s*.86,D.YE-.04,.80),(.36,.03,.14),'dark',.01); box('LampR',(s*.92,D.YE-.06,.80),(.18,.012,.09),'red'); box(C,(s*.76,D.YE-.06,.80),(.09,.012,.09),'orange')
box(C,(0,D.YE-.02,1.0),(1.9,.08,.24),'paint',.02)
# cross tracks the rails slide on
for y in D.TRACK:
    box(C,(0,y,1.27),(2.36,.30,.06),'dark',.008); [box(C,(0,y+q,1.305),(2.30,.05,.02),'metal',.004) for q in(-.09,.09)]; [box(C,(s*1.17,y,1.27),(.05,.34,.10),'orange',.008) for s in(1,-1)]
# crane pedestal and tower
px,py,pz=D.P; box(C,(0,py,1.10),(1.90,1.34,.26),'paint',.03); cyl(C,(0,py,1.2),(0,py,1.44),.60,'dark',36); [cyl(C,(.52*math.cos(a),py+.52*math.sin(a),1.44),(.52*math.cos(a),py+.52*math.sin(a),1.47),.026,'metal',6) for a in np.arange(0,6.28,.3927)]
T='turn'; cyl(T,(0,py,1.45),(0,py,1.56),.57,'metal',36); box(T,(0,py-.02,2.36),(.74,.78,1.62),'yellow',.05,taper=(.82,.80)); [box(T,(s*.33,py,3.52),(.09,.62,.92),'yellow',.03) for s in(1,-1)]; cyl(T,(-.42,py,pz),(.42,py,pz),.12,'metal',20); [cyl(T,(s*.40,py,pz),(s*.46,py,pz),.17,'dark',20) for s in(1,-1)]
box(T,(-.47,py-.02,2.05),(.24,.52,.80),'dark',.03); box(T,(-.595,py-.02,2.16),(.012,.40,.42),'black',.004); [box(T,(-.60,py-.02,2.02+.09*i),(.012,.36,.03),'dark',.003) for i in range(4)]
cyl(T,(.42,py-.26,2.30),(.42,py+.26,2.30),.19,'metal',20); [cyl(T,(.42,py+s*.27,2.30),(.42,py+s*.31,2.30),.25,'dark',20) for s in(1,-1)]
for x in(-.12,0,.12): cyl(T,(x,py+.36,1.62),(x*.8,py+.32,3.1),.028,'black',8)
[box(T,(0,py-.40+.0*i,1.8+.26*i),(.36,.04,.03),'metal',.006) for i in range(5)]
B='boom'
def section(g,y0,y1,w,h,id):
    box(g,(0,py+(y0+y1)/2,pz),(w,y1-y0,h),id,.035); box(g,(0,py+y1-.07,pz),(w+.06,.16,h+.06),'dark',.015); box(g,(0,py+y1-.9,pz),(w+.03,.07,h+.03),'dark',.01)
section(B,-.62,7.35,.46,.56,'yellow'); [box(B,(s*.234,py+3.6,pz),(.012,6.0,.06),'black',.003) for s in(1,-1)]; box(B,(0,py-.66,pz),(.54,.12,.62),'black',.03)
cyl(B,(0,py-.25,pz+.42),(0,py+.15,pz+.42),.16,'dark',20); box(B,(0,py-.05,pz+.32),(.36,.62,.08),'dark',.01); [box(B,(0,py+y,pz-.33),(.20,.30,.10),'dark',.02) for y in(1.6,5.2)]
for s in(1,-1): cyl(B,(s*.12,py+.25,pz-.34),(s*.12,py+1.5,pz-.34),.06,'chrome',12)
section('ext1',.3,7.62,.38,.47,'olive2'); section('ext2',.5,7.80,.30,.38,'metal')
box('ext2',(0,py+7.92,pz),(.32,.34,.42),'yellow',.03); [cyl('ext2',(x-.03,py+D.L0,pz-.08),(x+.03,py+D.L0,pz-.08),.19,'dark',22) for x in(-.08,.08)]; box('ext2',(0,py+8.10,pz+.12),(.14,.06,.12),'orange',.01)
# long spreader bar, modelled at its own origin
S='head'; box(S,(0,0,0),(.15,4.0,.16),'yellow',.02)
for y in(-1.9,1.9): box(S,(0,y,0),(.21,.17,.24),'dark',.015); cyl(S,(0,y,.10),(0,y,.20),.05,'metal',10); cyl(S,(0,y,-.20),(0,y,-.10),.045,'metal',10)
for y in(-1.2,-.4,.4,1.2): box(S,(0,y,0),(.156,.16,.166),'black')
# one rail beam, modelled at x=0; the game sets it out in pairs
R='rail'; y0,y1=-2.75,-12.45; box(R,(0,(y0+y1)/2,1.375),(.06,y0-y1,.10),'olive2',.006); box(R,(0,(y0+y1)/2,1.445),(.10,y0-y1,.04),'metal',.006); box(R,(0,(y0+y1)/2,1.485),(.085,y0-y1-.1,.03),'black',.006)
for y in D.TRACK: box(R,(0,y,1.325),(.13,.24,.05),'dark',.008); box(R,(0,y,1.375),(.09,.12,.08),'orange',.008)
for y in(y0+.03,y1-.03): box(R,(0,y,1.42),(.11,.06,.17),'orange',.01)
finish('heavy',2048,H,samples=12,away={'boom':(6,0,0),'ext1':(8,0,0),'ext2':(10,0,0),'head':(12,0,2),'turn':(4,0,0),'rail':(14,0,0)})
