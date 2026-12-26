import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']
from kit import *; from dims import bigfork as D
start(); C='Cab'; F=D.FACE
# frame, body and counterweight
box(C,(0,-.55,.84),(.86,4.5,.44),'dark',.03)
loft(C,[rrect(hw,-2.35,.95,.08,.10,z,k=3) for z,hw in((1.05,.60),(1.10,.64),(1.26,.64),(1.30,.60))],'paint',cap0=True,cap1=True,sharp=25)
loft(C,[rrect(hw,yb,-.84,.05,.22,z,k=4) for z,yb,hw in((1.28,-2.55,.66),(1.62,-2.55,.66),(1.78,-2.46,.62),(1.84,-2.36,.56))],'paint',cap0=True,cap1=True,sharp=22)
loft(C,[rrect(hw,yb,yf,.05,.34,z,k=5) for z,yb,yf,hw in((.50,-3.02,-2.62,1.02),(.60,-3.14,-2.60,1.12),(1.30,-3.20,-2.52,1.12),(1.58,-3.12,-2.50,1.04),(1.66,-3.00,-2.50,.92))],'yellow',cap0=True,cap1=True,sharp=22)
for x in(-.32,0,.32): box(C,(x,-1.66,1.85),(.20,.95,.02),'black',.004)
[box(C,(s*.665,-1.60,1.46),(.012,.95,.20),'black') for s in(1,-1)]; [box(C,(s*.674,-1.60,z),(.012,.93,.018),'metal') for s in(1,-1) for z in(1.40,1.46,1.52)]
cyl(C,(.42,-1.02,1.80),(.42,-1.02,2.62),.045,'metal',12); cyl(C,(.42,-1.02,2.05),(.42,-1.02,2.42),.075,'dark',14); cyl(C,(-.40,-1.05,1.82),(-.40,-1.05,1.96),.10,'dark',16)
cyl(C,(0,-3.15,.78),(0,-3.32,.78),.05,'metal',12); box(C,(0,-3.17,.78),(.30,.05,.22),'dark',.02)
for s in(1,-1):
    g=[(.62,-.02),(.50,.36),(.24,.56),(-.24,.56),(-.50,.36),(-.62,-.02)]
    def arch(ys,z=.52):
        ring=lambda x,k=1,d=0:[(s*x,y*k+0,z+d+h) for y,h in ys]
        loft(C,[ring(1.17),ring(.58)],'paint',closed=False,flip=s>0,sharp=12); loft(C,[ring(.58,1,-.025),ring(1.17,1,-.025),ring(1.17)],'dark',closed=False,flip=s>0,sharp=12)
    arch([(1.15+.60,-.02),(1.15+.50,.38),(1.15+.24,.57),(.05-.24,.57),(.05-.50,.38),(.05-.62,-.02)]); arch([(-2.05+y,h) for y,h in g])
    # side tank with steps up to the cab
    box(C,(s*.88,-1.00,.80),(.50,.72,.44),'olive2',.04); box(C,(s*1.135,-1.00,.62),(.03,.56,.07),'tread',.004); box(C,(s*.98,-.92,1.06),(.32,.50,.03),'tread',.004); cyl(C,(s*.88,-1.22,1.02),(s*.88,-1.22,1.07),.06,'metal',14)
    box(C,(s*.88,-.30,1.105),(.50,.62,.03),'tread',.004)
    # cage
    a,b=(s*.62,.62,1.30),(s*.58,.40,3.02); cyl(C,a,b,.045,'dark',10); a,b=(s*.62,-.80,1.40),(s*.58,-.70,3.02); cyl(C,a,b,.045,'dark',10)
    cyl(C,(s*.615,.58,1.74),(s*.612,-.02,1.74),.022,'yellow',8); cyl(C,(s*.612,-.02,1.74),(s*.612,-.02,1.32),.022,'yellow',8); cyl(C,(s*.66,.60,1.42),(s*.64,.50,2.20),.018,'yellow',8)
    cyl(C,(s*.61,.50,2.35),(s*.94,.60,2.45),.014,'black',6); box(C,(s*.97,.60,2.46),(.18,.045,.30),'black',.014); box(C,(s*.97,.574,2.46),(.15,.008,.26),'chrome')
    cyl(C,(s*.44,.50,2.98),(s*.44,.58,2.98),.09,'dark',16); cyl('LampF',(s*.44,.575,2.98),(s*.44,.60,2.98),.075,'light',16); cyl(C,(s*.92,1.72,1.16),(s*.92,1.80,1.16),.085,'dark',16); cyl('LampF',(s*.92,1.795,1.16),(s*.92,1.815,1.16),.07,'light',16)
    box(C,(s*.92,1.70,1.10),(.14,.10,.10),'dark',.01); box(C,(s*.86,-3.075,1.42),(.24,.12,.13),'dark',.012); box('LampR',(s*.86,-3.14,1.42),(.20,.02,.09),'red')
    box(C,(s*.60,1.85,1.25),(.10,.50,.34),'dark',.02)
box(C,(0,-.14,1.315),(1.20,1.42,.05),'tread',.01)
box(C,(0,-.15,3.06),(1.30,1.36,.08),'paint',.03); [box(C,(0,y,3.112),(1.10,.06,.03),'olive2',.006) for y in(-.60,-.30,0,.30)]
cyl(C,(-.42,-.62,3.10),(-.42,-.62,3.15),.08,'dark',14); cyl('LampF',(-.42,-.62,3.15),(-.42,-.62,3.27),.062,'beacon',14,r2=.048)
[cyl(C,(-.60,y,z),(.60,y,z),.022,'dark',8) for y,z in((-.78,1.95),(-.74,2.45))]
# seat, dash, wheel and levers, sized for a kerbal
sx,sy,sz=D.SEAT; wx,wy,wz=D.WHEEL
box(C,(0,sy-.02,1.52),(.40,.36,.36),'dark',.03); box(C,(0,sy,sz-.05),(.48,.44,.10),'black',.03); box(C,(0,sy-.21,sz+.20),(.46,.09,.46),'black',.03,rot=('X',8)); [box(C,(s*.27,sy+.02,sz+.10),(.06,.30,.05),'black',.015) for s in(1,-1)]
box(C,(0,.45,1.62),(1.06,.22,.58),'olive2',.04); box(C,(0,.36,1.94),(.62,.16,.10),'dark',.02,rot=('X',-18)); [cyl(C,(x,.285,1.955),(x,.275,1.962),.035,'white',14) for x in(-.20,0,.20)]
cyl(C,(0,.34,1.70),(0,wy+.03,wz-.02),.024,'dark',8); box(C,(.40,sy+.10,1.62),(.18,.50,.58),'dark',.02); [cyl(C,(x,sy+.24,1.90),(x,sy+.23,2.04),.011,'metal',6) for x in(.35,.41,.47)]; [cyl(C,(x,sy+.23,2.03),(x,sy+.228,2.075),.021,'red' if i==0 else 'black',8) for i,x in enumerate((.35,.41,.47))]
bm=None
W='steer'; lathe(W,[(-.016,.15),(0,.166),(.016,.15),(0,.134),(-.016,.15)],'black',20,'Z',(0,0,0)); cyl(W,(0,0,-.02),(0,0,.02),.035,'black',12); [cyl(W,(0,0,0),(.145*math.cos(a),.145*math.sin(a),0),.010,'metal',6) for a in(math.pi/2,math.pi*7/6,math.pi*11/6)]; cyl(W,(.12,-.07,.01),(.12,-.07,.055),.018,'black',10)
[cyl(C,(-.66,a,.50),(.66,a,.50),.085,'dark',10) for a in D.AX]
# mast: outer rails, inner stage, carriage with two forks
Y=F-.42
for s in(1,-1):
    box(C,(s*.62,Y,1.66),(.11,.20,2.96),'dark',.01); cyl(C,(s*.70,.95,1.18),(s*.66,Y-.12,1.95),.055,'yellow',12); cyl(C,(s*.68,1.35,1.50),(s*.66,Y-.12,1.95),.032,'chrome',10)
    box('mastInner',(s*.50,Y+.03,1.68),(.08,.17,2.92),'metal',.008); cyl('mastInner',(s*.37,Y-.05,.35),(s*.37,Y-.05,2.95),.045,'chrome',12)
[box(C,(0,Y-.06,z),(1.24,.06,.16),'dark',.01) for z in(.26,3.06)]; [box('mastInner',(0,Y+.03,z),(.98,.07,.11),'metal',.008) for z in(.26,3.08)]
G='carriage'; [box(G,(0,F-.13,z),(1.70,.08,.14),'dark',.01) for z in(.32,.92)]; [box(G,(s*.44,F-.22,.62),(.08,.14,.76),'dark',.008) for s in(1,-1)]
[box(G,(0,F-.11,z),(1.74,.045,.05),'yellow',.006) for z in(1.10,1.72)]; [box(G,(x,F-.11,1.41),(.045,.045,.60),'yellow',.006) for x in np.linspace(-.84,.84,7)]
for s in(1,-1):
    x=s*.46; box(G,(x,F-.05,.56),(.16,.085,.92),'black',.01); bm=bmesh.new(); prof=[(F-.09,.040),(F-.09,.12),(F+1.95,.12),(F+1.95,.105),(F+.75,.040)]; V=[bm.verts.new((q,p,z)) for q in(x-.08,x+.08) for p,z in prof]; bm.faces.new(V[:5]); bm.faces.new(V[5:][::-1]); [bm.faces.new((V[i],V[(i+1)%5],V[5+(i+1)%5],V[5+i])) for i in range(5)]; bmesh.ops.recalc_face_normals(bm,faces=bm.faces); add(G,bm,'black',20)
finish('bigfork',2048,H,samples=10,away={'mastInner':(5,0,0),'carriage':(8,0,0),'steer':(11,0,0)})
