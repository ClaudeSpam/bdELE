# Gun and missile turret for the Warhaul Pantsir, plus its missile. z=0 is the deck, y forward, elevation axis at z=AX.
import sys,os,math,json; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..'); from kit import *
start(); AX=2.15; Y='body'; G='guns'; R='radar'; TX=(.735,.965); TZ=(-.225,0,.225); TB,TF=-.92,1.70
cyl('base',(0,0,0),(0,0,.10),.62,'dark',32); cyl('base',(0,0,.10),(0,0,.13),.56,'metal',32)
cyl(Y,(0,0,.13),(0,0,.20),.60,'dark',32)
# faceted house
pr=[(.20,.62,-.70,.50),(.34,.70,-.76,.60),(1.20,.62,-.74,.58),(1.52,.46,-.66,.44),(1.66,.42,-.60,.38)]
loft(Y,[rrect(hw,yb,yf,.16,.12,z,k=1) for z,hw,yb,yf in pr],'paint',cap0=True,cap1=True,sharp=12)
for s in(1,-1):
    box(Y,(s*.36,0,1.90),(.12,.44,.74),'paint',.03,taper=(1,.6)); cyl(Y,(s*.28,0,AX),(s*.44,0,AX),.15,'metal',20); box(Y,(s*.655,-.10,.78),(.03,.70,.50),'dark',.01); [box(Y,(s*.672,-.10+q*.20,.78),(.012,.03,.42),'metal') for q in(-1,0,1)]
    box(Y,(s*.40,.50,.42),(.16,.10,.14),'orange',.02); [cyl(Y,(s*(.56+.05*k),-.70,1.28),(s*(.62+.05*k),-.80,1.42),.035,'dark',8) for k in range(3)]
box(Y,(0,-.77,.80),(.56,.06,.80),'olive2',.02); [box(Y,(q*.14,-.805,.80),(.24,.012,.70),'paint',.006) for q in(1,-1)]
# tracking radar on the front, sight beside it
box(Y,(0,.60,1.02),(.54,.16,.74),'olive2',.04); loft(Y,[[(q*w,y,1.02+p*h) for q,p in((-1,-.5),(-.5,-1),(.5,-1),(1,-.5),(1,.5),(.5,1),(-.5,1),(-1,.5))] for w,h,y in((.23,.32,.66),(.23,.32,.72),(.17,.25,.79))],'dome',cap0=True,cap1=True,sharp=12)
box(Y,(.40,.50,1.50),(.22,.26,.22),'dark',.03); cyl(Y,(.40,.62,1.52),(.40,.645,1.52),.075,'glass',16); cyl(Y,(.40,.62,1.44),(.40,.64,1.44),.02,'orange',8)
# search radar on its mast (spins)
cyl(Y,(0,-.44,1.60),(0,-.44,2.42),.085,'olive2',16); cyl(Y,(0,-.44,2.38),(0,-.44,2.46),.12,'metal',16)
cyl(R,(0,-.44,2.46),(0,-.44,2.54),.10,'dark',16); box(R,(0,-.44,2.62),(.34,.16,.18),'olive2',.02); box(R,(0,-.40,2.86),(1.08,.10,.46),'paint',.03); box(R,(0,-.342,2.86),(.98,.02,.38),'dome',.006); [box(R,(q*.33,-.47,2.86),(.05,.07,.42),'dark',.01) for q in(-1,0,1)]
# --- elevating part
cyl(G,(-.62,0,AX),(.62,0,AX),.075,'metal',16)
for s in(1,-1):
    box(G,(s*.545,-.12,AX),(.15,.86,.26),'dark',.02); box(G,(s*.545,-.40,AX+.16),(.13,.34,.10),'olive2',.015)
    for z in(-.06,.06):
        cyl(G,(s*.545,.28,AX+z),(s*.545,.62,AX+z),.036,'metal',12); cyl(G,(s*.545,.60,AX+z),(s*.545,1.78,AX+z),.021,'gun',12); cyl(G,(s*.545,1.72,AX+z),(s*.545,1.92,AX+z),.033,'gun',12); [box(G,(s*.545,1.78+.05*k,AX+z),(.075,.014,.03),'dark') for k in range(3)]
    box(G,(s*.545,1.10,AX),(.05,.05,.19),'metal',.006)
    for y in(-.62,.10,1.10): box(G,(s*.85,y,AX),(.50,.07,.72),'olive2',.015)
    box(G,(s*.85,.35,AX+.352),(.36,1.9,.02),'paint',.006)
    for x in TX:
        for z in TZ:
            at=(s*x,0,AX+z); ro,ri=.103,.090
            lathe(G,[(TB,0),(TB,.07),(TB+.03,ro),(TF-.01,ro),(TF,ro-.006),(TF,ri)],lambda f:'paint',16,axis='Y',at=at,flip=True); lathe(G,[(TF,ri),(TB+.06,ri),(TB+.06,0)],'inner',16,axis='Y',at=at,flip=True)
            lathe(G,[(TF-.08,ro),(TF-.08,ro+.010),(TF+.004,ro+.010),(TF+.004,ri)],'orange',16,axis='Y',at=at,flip=True)
# --- missile: slim dart on a fat booster, 2.4 m, nose +y, middle at the origin
M='missile'
lathe(M,[(-1.20,0),(-1.20,.050),(-1.17,.062),(-.12,.062),(-.02,.040)],'white',20,axis='Y',flip=True); lathe(M,[(-.02,.040),(.80,.040)],'paint',20,axis='Y',flip=True); lathe(M,[(.80,.041),(.86,.041),(1.02,.028),(1.14,.014),(1.20,0)],'orange',20,axis='Y',flip=True); lathe(M,[(-1.0,.0635),(-.92,.0635)],'orange',20,axis='Y',flip=True)
for k in range(4):
    a=math.radians(45+90*k); c,s_=math.cos(a),math.sin(a); 
    for y0,l,h,r0 in((-1.08,.20,.024,.060),(.02,.13,.044,.038),(.70,.07,.040,.038)): box(M,(c*(r0+h/2),y0,s_*(r0+h/2)),(h,l,.006),'dark',rot=('Y',-math.degrees(a)))
json.dump(dict(AX=AX,TX=TX,TZ=TZ,TB=TB,TF=TF),open(H+'/turret.json','w'))
finish('turret',2048,H,samples=16,scale={'missile':1.5},away={'missile':(6,0,0),'base':(-6,0,0)})
