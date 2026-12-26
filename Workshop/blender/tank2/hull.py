import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from kit import *; from shape import *; from util import *
start(); C='Hull'
ST=[(-4.10,.84,1.14,1.28,1.44,1.54,1.36),(-3.85,.54,1.14,1.32,1.55,1.70,1.52),(1.95,.44,1.14,1.32,1.55,1.70,1.46),(3.25,.54,1.10,1.18,1.29,1.67,1.24),(3.78,.92,1.02,1.06,1.10,1.24,1.02)]
def ring(s):
    y,b,p,h,r,w,rw=s; q=[(.90,b),(1.0,b+.10),(1.0,p),(w,p),(w,h),(rw,r)]; return [(x,y,z) for x,z in q]+[(-x,y,z) for x,z in q[::-1]]
o=loft(C,[ring(s) for s in ST],'paint',cap0=True,cap1=True,sharp=12); hole(o,0,TY,1.45,1.70,.80,40); hole(o,DX,DY,1.45,1.70,HR)
at=lambda y,i:float(np.interp(y,[s[0] for s in ST],[s[i] for s in ST])); top=lambda y:at(y,4)
def brick(c,u,v,n,w,h,t,id='hex'):
    """Bolted armour block: c centre on the surface, u and v its sides, n outward."""
    c,u,v,n=[Vector(q) for q in(c,u,v,n)]; u.normalize(); v.normalize(); n.normalize(); prism(C,[tuple(c+u*a*w/2+v*b*h/2) for a,b in((-1,-1),(1,-1),(1,1),(-1,1))],n,t,id,.022,.03); [cyl(C,c+u*a*(w/2-.05)+v*b*(h/2-.05)+n*(t-.01),c+u*a*(w/2-.05)+v*b*(h/2-.05)+n*(t+.012),.016,'metal',6) for a,b in((-1,-1),(1,-1),(1,1),(-1,1))]
for s in(1,-1):
    # heavy side armour: seven slabs hanging from the shoulder, each with a second layer, rubber below
    box(C,(s*1.38,-.35,1.13),(.64,7.3,.04),'dark')
    for k in range(7):
        y0=3.02-k*.95; y1=y0-.90; lo=.56 if 0<k<6 else .70; front=k==0
        pts=[(y0-(.30 if front else 0),lo),(y0,1.0 if front else lo),(y0,1.27),(y1,1.27),(y1,lo)]; prism(C,[(s*1.72,y,z) for y,z in pts],(s,0,0),.13,'skirt' if k%2 else 'paint2',.03,.04)
        ym=(y0+y1)/2-(.03 if front else 0); prism(C,[(s*1.85,ym+a,z) for a,z in((-.33,.74),(.33 if not front else .20,.74),(.33,1.18),(-.33,1.18))],(s,0,0),.055,'hex',.02,.01)
        for a in(-.36,.36): box(C,(s*1.79,(y0+y1)/2+a,1.295),(.16,.10,.06),'dark',.012)
        if 0<k<6: box(C,(s*1.765,(y0+y1)/2,.47),(.035,.88,.22),'rubber',.008)
        cyl(C,(s*1.90,ym-.25,.83),(s*1.925,ym-.25,.83),.022,'metal',8); cyl(C,(s*1.90,ym+.25,1.10),(s*1.925,ym+.25,1.10),.022,'metal',8)
    # front mudguard and lamps
    loft(C,[[(s*x,y,z) for y,z in((3.10,1.20),(3.55,1.14),(3.78,.92),(3.84,.72))] for x in(1.00,1.72)],'paint',closed=False,flip=s>0,sharp=12); loft(C,[[(s*x,y,z-.03) for y,z in((3.10,1.20),(3.55,1.14),(3.78,.92),(3.84,.72))] for x in(1.00,1.72)],'dark',closed=False,flip=s<0,sharp=12); box(C,(s*1.36,3.85,.60),(.70,.03,.26),'rubber',.008)
    box(C,(s*1.30,3.52,1.26),(.42,.16,.20),'dark',.02); cyl('LampF',(s*1.21,3.60,1.26),(s*1.21,3.612,1.26),.070,'light',16); cyl('LampF',(s*1.38,3.60,1.26),(s*1.38,3.612,1.26),.050,'light',14); [cyl(C,(s*(1.09+.14*k),3.50,1.38),(s*(1.09+.14*k),3.68,1.30),.014,'metal',6) for k in range(4)]; cyl(C,(s*1.09,3.68,1.30),(s*1.51,3.68,1.30),.014,'metal',6); [cyl(C,(s*x,3.68,1.30),(s*x,3.62,1.12),.014,'metal',6) for x in(1.09,1.51)]
    # tow hooks, tail
    box(C,(s*.62,3.80,.92),(.16,.12,.20),'metal',.02); cyl(C,(s*.62,3.86,.80),(s*.62,3.86,.98),.045,'dark',10)
    box('LampR',(s*1.38,-4.085,1.22),(.20,.05,.05),'red',.008); box(C,(s*.70,-4.10,1.22),(.86,.07,.26),'dark',.02); [box(C,(s*.70,-4.145,1.12+.05*k),(.80,.02,.02),'metal') for k in range(5)]
    box(C,(s*.62,-4.12,.86),(.16,.12,.20),'metal',.02); box(C,(s*1.36,-4.02,.62),(.66,.03,.40),'rubber',.008)
    # external fuel drums on brackets
    cyl(C,(s*.10,-4.40,1.50),(s*1.02,-4.40,1.50),.235,'paint2',22); [cyl(C,(s*x-.02,-4.40,1.50),(s*x+.02,-4.40,1.50),.248,'dark',22) for x in(.30,.82)]; [box(C,(s*x,-4.22,1.36),(.05,.40,.10),'dark',.01) for x in(.30,.82)]; cyl(C,(s*.56,-4.40,1.72),(s*.56,-4.40,1.76),.05,'metal',10)
    # engine deck
    box(C,(s*.66,-3.10,1.555),(1.02,1.10,.03),'dark',.01); [box(C,(s*.66,-3.56+.092*k,1.575),(.94,.055,.020),'metal',.003,rot=('X',20)) for k in range(11)]
    box(C,(s*1.32,-2.95,1.50),(.34,1.65,.26),'paint',.02); box(C,(s*1.32,-2.95,1.635),(.30,.10,.02),'metal',.004); [box(C,(s*1.497,-2.95+q,1.50),(.02,.08,.10),'metal',.006) for q in(-.55,.55)]
    box(C,(s*1.34,-1.35,1.48),(.30,1.25,.22),'paint2',.02); [box(C,(s*1.34,-1.35+q,1.595),(.32,.05,.02),'dark',.004) for q in(-.4,.4)]
    for a in WY: box(C,(s*1.10,a+.10,.55),(.09,.34,.11),'dark',.02,rot=('X',26))
    for y in(1.0,-.6,-2.2): cyl(C,(s*.99,y,.95),(s*1.50,y,.95),.075,'dark',12)
    box(C,(s*1.12,1.45,1.30),(.26,.9,.03),'tread',.004)
# explosive bricks on the nose
u=lambda y:(1.55-(y-1.95)*(1.55-1.29)/1.30); nz=(0,.196,.98)
for r,y in enumerate((2.24,2.70,3.10)):
    for i in range(6-(r==2)):
        w=.42-.02*r; x=(i-(5-(r==2))/2)*(w+.015); brick((x,y,u(y)),(1,0,0),(0,1,-.2),nz,w,.42 if r<2 else .30,.075,'hex' if (i+r)%2 else 'hex2')
for i in range(5): brick(((i-2)*.41,3.52,1.18),(1,0,0),(0,1,-.36),(0,.34,.94),.38,.34,.05,'hex')
box(C,(0,3.80,.99),(.95,.05,.12),'paint2',.015); cyl(C,(-.42,3.50,1.27),(.42,3.50,1.27),.022,'metal',8)
# tow cable along the deck, spare track links
[cyl(C,(1.05,a,1.575),(1.05,b,1.575),.020,'metal',8) for a,b in((.55,1.70),)]
# driver
lathe(C,[(1.54,HR+.05),(1.585,HR+.04),(1.585,HR),(1.50,HR)],lambda f:'dark',28,axis='Z',at=(DX,DY,0),flip=False)
for q in(-.24,0,.24): box(C,(DX+q,DY+.385-abs(q)*.3,1.58),(.17,.07,.07),'dark',.012,rot=('Z',-q*110)); box(C,(DX+q*1.12,DY+.423-abs(q)*.28,1.588),(.13,.012,.04),'glass',.0,rot=('Z',-q*110))
lid('lidD',HR); well('wellD',DX,DY,1.51,HR+.12,.7)
lathe(C,[(1.54,.96),(1.575,.94),(1.575,.80),(1.47,.80)],lambda f:'dark',40,axis='Z',at=(0,TY,0),flip=False)
box(C,(0,-4.12,.98),(.40,.06,.20),'paint2',.02); box(C,(0,-4.17,.98),(.16,.07,.10),'metal',.02); cyl(C,(-1.0,-4.17,1.05),(1.0,-4.17,1.05),.075,'wood',12)
def wheel(g,r,w,tyre=True):
    lathe(g,[(-w/2,r*.30),(-w/2,r*.82),(-w/2,r-.02),(-w/2+.015,r),(-.035,r),(-.035,r*.80),(.035,r*.80),(.035,r),(w/2-.015,r),(w/2,r-.02),(w/2,r*.82),(w/2-.06,r*.76),(w/2-.065,r*.40),(w/2-.015,r*.34),(w/2+.005,r*.24),(w/2+.005,0)],lambda f:'rubber' if tyre and math.hypot(f.calc_center_median().y,f.calc_center_median().z)>r*.86 else 'wheel',20,flip=True)
    [cyl(g,(w/2-.02,r*.29*math.cos(a),r*.29*math.sin(a)),(w/2+.012,r*.29*math.cos(a),r*.29*math.sin(a)),.015,'metal',6) for a in[math.radians(45*k) for k in range(8)]]
wheel('road',WR,.46)
def cog(g,r):
    for x in(-.21,.21):
        pts=[]; n=12
        for k in range(n):
            for d,q in((-.32,r),(-.12,r+.06),(.12,r+.06),(.32,r)): a=2*math.pi*(k+d)/n; pts.append((q*math.cos(a),q*math.sin(a)))
        loft(g,[[(x-.025,y,z) for y,z in pts],[(x+.025,y,z) for y,z in pts]],'metal',cap0=True,cap1=True)
    cyl(g,(-.23,0,0),(.23,0,0),r*.72,'wheel',20); cyl(g,(.23,0,0),(.26,0,0),r*.4,'metal',16)
cog('sprocket',SPR[2]-.02); wheel('idler',IDL[2],.42,False)
L='link'; box(L,(0,0,0),(TW,.135,.036),'track',.006); [box(L,(q*.155,0,-.032),(.25,.090,.032),'pad',.004,open_=('+z',)) for q in(1,-1)]; box(L,(0,0,.044),(.045,.07,.056),'track',.0,taper=(.6,.5),open_=('-z',)); [box(L,(q*(TW/2-.012),.068,0),(.06,.042,.046),'track') for q in(1,-1)]
finish('hull',2048,H,samples=8,scale={'link':1.6,'road':1.2,'sprocket':1.2,'idler':1.1,'wellD':.3},away={'road':(8,0,0),'sprocket':(8,3,0),'idler':(8,-3,0),'link':(8,6,0),'lidD':(8,9,0),'wellD':(0,0,-5)})
