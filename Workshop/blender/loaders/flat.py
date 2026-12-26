# ELE munitions truck: Warhaul cab, five axles, flat timber bed for pallets and crates.
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']
from dims import flat as D
s0=open(H+'/../truck/mil.py').read(); s0=s0[:s0.index('# --- fifth wheel')].replace('AX=(1.50,.30,-1.25,-2.30)',f'AX={D.AX}').replace('YE=-2.85',f'YE={D.YE}').replace("(0,-2.3,.60)","(0,-9.6,.60)").replace('(-.75,-1.75,-2.5)','(-.95,-2.1,-3.3,-4.5,-5.7,-7.5,-8.9,-10.4)').replace("box(C,(0,-.93,1.0),(1.0,.26,.03),'tread',.006)","")
exec(s0)
Y0,Y1=D.Y0,D.YE; mid=(Y0+Y1)/2; ln=Y0-Y1; W=2.40
for y in np.arange(Y0-.3,Y1,-.75): box(C,(0,y,1.08),(2.2,.08,.12),'dark',.008)
k=13; [box(C,(-W/2+.08+(i+.5)*(W-.16)/k,mid,1.215),((W-.16)/k-.012,ln-.06,.05),'wood' if i%3 else 'wood2',.005) for i in range(k)]
for s in(1,-1):
    box(C,(s*.52,mid,1.05),(.10,ln-.1,.18),'dark',.01); box(C,(s*(W/2-.04),mid,1.165),(.08,ln,.15),'paint',.012)
    for y in np.arange(Y0-.45,Y1+.2,-.98): box(C,(s*(W/2+.012),y,1.165),(.03,.12,.08),'metal',.006); lathe(C,[(-.012,.045),(-.012,.026),(.012,.026),(.012,.045),(-.012,.045)],'metal',10,'X',(s*(W/2+.034),y,1.115))
    for y,l in((-1.35,.78),(-2.30,.92),(-5.35,.95)):
        box(C,(s*.88,y,.80),(.44,l,.50),'paint',.02); box(C,(s*1.105,y,.80),(.012,l-.12,.40),'dark',.004); [box(C,(s*1.115,y+q*(l/2-.14),.92),(.02,.06,.03),'metal',.004) for q in(1,-1)]
    cyl(C,(s*.86,-2.95,.80),(s*.86,-4.70,.80),.25,'olive2',24); [cyl(C,(s*.86,y-.03,.80),(s*.86,y+.03,.80),.26,'dark',24) for y in(-3.25,-3.82,-4.4)]
    g=[(-6.02,-.02),(-6.20,.40),(-6.36,.53),(-10.04,.53),(-10.20,.40),(-10.38,-.02)]; ring=lambda x,d=0:[(s*x,y,.5+z+d) for y,z in g]
    loft(C,[ring(1.12),ring(.56)],'paint',closed=False,flip=s<0,sharp=12); loft(C,[ring(.56,-.02),ring(1.12,-.02),ring(1.12)],'dark',closed=False,flip=s<0,sharp=12)
    box(C,(s*.86,Y1-.04,.86),(.40,.03,.15),'dark',.01); box('LampR',(s*.94,Y1-.06,.86),(.18,.012,.09),'red'); box(C,(s*.76,Y1-.06,.86),(.10,.012,.09),'orange')
    # headboard posts and spare strap bins
    box(C,(s*1.08,Y0-.03,1.70),(.08,.08,1.0),'paint',.01); [box(C,(s*x,Y0-.03,1.70),(.05,.05,.98),'dark',.006) for x in(.36,.72)]
[box(C,(0,Y0-.03,z),(2.2,.06,.07),'paint',.01) for z in(1.32,1.76,2.18)]; box(C,(0,Y0-.075,1.54),(2.05,.02,.34),'tread',.004)
box(C,(0,Y1-.01,1.165),(W-.02,.06,.16),'paint',.012); box('sign',(0,Y1-.045,1.165),(1.1,.012,.11),'white',.004); box(C,(0,Y1-.10,.62),(2.0,.10,.12),'paint',.02); [box(C,(s*.6,Y1-.06,.80),(.07,.07,.42),'dark',.01) for s in(1,-1)]
finish('flat',2048,H,samples=12,scale={'sign':5})
