import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']
from kit import *; from dims import fork as D
start(); C='Cab'
# chassis and counterweight
loft(C,[rrect(hw,yb,.62,.05,r,z,k=3) for z,yb,hw,r in((.34,-1.55,.52,.16),(.42,-1.72,.56,.22),(.80,-1.80,.57,.26),(1.02,-1.78,.57,.26),(1.12,-1.68,.52,.24))],'paint',cap0=True,cap1=True,sharp=22)
loft(C,[rrect(hw,yb,-1.40,.03,.26,z,k=3) for z,yb,hw in((.44,-1.76,.585),(.52,-1.80,.60),(.88,-1.84,.60),(.96,-1.80,.585))],'yellow',cap0=True,cap1=True,sharp=22)
box(C,(0,.55,.62),(1.12,.95,.44),'paint',.03); box(C,(0,1.15,.52),(1.0,.45,.34),'dark',.03); box(C,(0,-.55,1.20),(.94,1.10,.20),'olive2',.03); [box(C,(x,-.62,1.305),(.05,.80,.015),'black',.002) for x in np.linspace(-.30,.30,7)]
box(C,(0,-1.855,.70),(.5,.03,.16),'black',.01); [box(C,(0,-1.875,z),(.46,.012,.02),'metal') for z in(.655,.70,.745)]; cyl(C,(0,-1.80,.56),(0,-1.93,.56),.04,'metal',12)
for s in(1,-1):
    g=[(.54,.0),(.42,.34),(.20,.50),(-.20,.50),(-.42,.34),(-.54,.0)]
    for a in D.AX:
        ring=lambda x,k=1,d=0:[(s*x,a+y*k,.42+z+d) for y,z in g]; loft(C,[ring(1.0),ring(.55)],'paint',closed=False,flip=s<0,sharp=12); loft(C,[ring(.55,.95,-.02),ring(1.0,.95,-.02),ring(1.0)],'dark',closed=False,flip=s<0,sharp=12)
    box(C,(s*.68,-.02,.50),(.34,.52,.10),'dark',.02); box(C,(s*.72,-.02,.558),(.24,.46,.012),'tread'); box(C,(s*.60,-.02,.78),(.10,.7,.34),'olive2',.02)
    # cage
    T=[(s*.50,.62,1.02),(s*.47,.40,2.18)]; cyl(C,T[0],T[1],.035,'dark',10); B=[(s*.50,-.98,1.20),(s*.47,-.72,2.18)]; cyl(C,B[0],B[1],.035,'dark',10); cyl(C,(s*.50,-.20,1.0),(s*.48,-.16,2.18),.025,'dark',10)
    cyl(C,(s*.52,.60,1.35),(s*.74,.66,1.45),.012,'black',6); box(C,(s*.76,.66,1.52),(.14,.04,.20),'black',.012); box(C,(s*.76,.637,1.52),(.11,.008,.16),'chrome')
    cyl('LampF',(s*.40,.52,2.10),(s*.40,.555,2.10),.065,'light',14); cyl(C,(s*.40,.44,2.10),(s*.40,.525,2.10),.075,'dark',14); box('LampR',(s*.42,-1.80,1.02),(.12,.03,.08),'red')
box(C,(0,-.16,2.215),(1.08,1.28,.07),'paint',.025); [box(C,(0,y,2.262),(.94,.05,.03),'olive2',.006) for y in(-.55,-.25,.05,.28)]; cyl(C,(-.34,-.60,2.25),(-.34,-.60,2.30),.07,'dark',14); cyl('LampF',(-.34,-.60,2.30),(-.34,-.60,2.40),.055,'beacon',14,r2=.043)
[cyl(C,(-.475,y,z),(.475,y,z),.020,'dark',8) for y,z in((.505,1.62),(-.85,1.66))]; [cyl(C,(s*.485,.51,1.60),(s*.485,-.85,1.66),.020,'dark',8) for s in(1,-1)]
# seat, column, wheel, levers
box(C,(0,-.42,1.20),(.46,.46,.12),'black',.03); box(C,(0,-.64,1.50),(.44,.10,.56),'black',.03,rot=('X',10)); box(C,(0,.44,1.10),(.70,.16,.30),'dark',.02); cyl(C,(0,.40,1.18),(0,.16,1.46),.022,'dark',8); lathe(C,[(-.016,.17),(0,.186),(.016,.17),(0,.154),(-.016,.17)],'black',18,'Z',(0,.155,1.47)); [cyl(C,(x,.32,1.24),(x,.28,1.44),.010,'metal',6) for x in(.22,.28,.34)]; [cyl(C,(x,.28,1.44),(x,.275,1.48),.020,'red' if i==0 else 'black',8) for i,x in enumerate((.22,.28,.34))]
[cyl(C,(-.60,a,.42),(.60,a,.42),.07,'dark',10) for a in D.AX]
# mast: fixed outer rails, inner stage, carriage with forks
for s in(1,-1):
    box(C,(s*.40,1.50,1.28),(.07,.14,2.32),'dark',.008); box(C,(s*.44,1.43,.62),(.05,.30,.20),'dark',.01); cyl(C,(s*.52,.62,1.0),(s*.42,1.42,1.62),.030,'metal',10); cyl(C,(s*.53,.55,.95),(s*.475,.98,1.28),.045,'yellow',12)
    box('mastInner',(s*.33,1.53,1.29),(.05,.12,2.30),'metal',.006); cyl('mastInner',(s*.25,1.47,.30),(s*.25,1.47,2.30),.028,'chrome',10)
[box(C,(0,1.44,z),(.80,.04,.10),'dark',.008) for z in(.25,2.38)]; [box('mastInner',(0,1.53,z),(.66,.05,.08),'metal',.006) for z in(.22,2.40)]
G='carriage'; F=D.FACE
[box(G,(0,F-.10,z),(1.10,.05,.10),'dark',.008) for z in(.28,.66)]; [box(G,(s*.30,F-.16,.47),(.05,.10,.52),'dark',.006) for s in(1,-1)]
[box(G,(0,F-.09,z),(1.16,.03,.035),'yellow',.005) for z in(.80,1.16)]; [box(G,(x,F-.09,.98),(.03,.03,.36),'yellow',.005) for x in np.linspace(-.565,.565,6)]
for s in(1,-1):
    box(G,(s*.40,F-.045,.42),(.13,.05,.66),'black',.008); bm=bmesh.new(); V=[bm.verts.new(p) for x in(s*.40-.065,s*.40+.065) for p in((x,F-.07,.065),(x,F-.07,.12),(x,F+1.25,.12),(x,F+1.25,.105),(x,F+.35,.065))]; bm.faces.new(V[:5]); bm.faces.new(V[5:][::-1]); [bm.faces.new((V[i],V[(i+1)%5],V[5+(i+1)%5],V[5+i])) for i in range(5)]; bmesh.ops.recalc_face_normals(bm,faces=bm.faces); add(G,bm,'black',20)
finish('fork',2048,H,samples=12,away={'mastInner':(4,0,0),'carriage':(6,0,0)})
