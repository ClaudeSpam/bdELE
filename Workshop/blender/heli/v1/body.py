import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..',H+'/../tank']; import importlib.util
def imp(n,p): s=importlib.util.spec_from_file_location(n,p); m=importlib.util.module_from_spec(s); sys.modules[n]=m; s.loader.exec_module(m); return m
imp('shape',H+'/shape.py'); from kit import *; from shape import *; from util import *
start(); B='Body'
at=lambda y,i:float(np.interp(y,[s[0] for s in ST],[s[i] for s in ST]))
def ring(s): q=[(s[2],s[1]),(s[4],s[3]),(s[6],s[5]),(s[8],s[7])]; return [(x,s[0],z) for x,z in q]+[(-x,s[0],z) for x,z in q[::-1]]
Y0,Y1=.25,3.40; iy=[s[0] for s in ST]; cock=(iy.index(Y0),iy.index(Y1))
loft(B,[ring(s) for s in ST],'paint',cap0=True,cap1=True,sharp=10,skip=lambda i,j:j==3 and cock[0]<=i<cock[1])
lerp=lambda a,u,v:tuple((Vector(a[0]).lerp(Vector(a[1]),u)).lerp(Vector(a[3]).lerp(Vector(a[2]),u),v))
def nrm(a): return (Vector(a[1])-Vector(a[0])).cross(Vector(a[-1])-Vector(a[0])).normalized()
def plate(g,a,uv,t,id,out,inset=.012): n=nrm(a); n=-n if n.dot(Vector(out))<0 else n; prism(g,[lerp(a,*q) for q in uv],n,t,id,inset)
R4=lambda u0,u1,v0,v1:((u0,v0),(u1,v0),(u1,v1),(u0,v1))
P=lambda s,y,i:(s*at(y,2*i+2),y,at(y,2*i+1))        # i: 0 belly 1 chine 2 shoulder 3 deck
# --- armour over the fat front end: cheeks, chin and shoulder plates
for s in(1,-1):
    f=lambda y0,y1,i:[P(s,y0,i),P(s,y1,i),P(s,y1,i+1),P(s,y0,i+1)]
    plate(B,f(1.80,3.36,1),R4(.03,.97,.06,.94),.05,'paint2',(s,0,0),.03); plate(B,f(.30,1.74,1),R4(.03,.97,.06,.94),.05,'paint2',(s,0,0),.03)
    plate(B,f(3.44,4.10,1),((.05,.08),(.92,.16),(.90,.88),(.05,.92)),.045,'paint2',(s,0,0),.03); plate(B,f(1.9,3.95,0),((.04,.12),(.96,.25),(.94,.92),(.04,.92)),.045,'dark2',(s,0,-1),.03)
    plate(B,f(-1.36,.16,2),R4(.05,.95,.1,.9),.02,'paint2',(s,0,1)); plate(B,f(-3.8,-2.5,1),R4(.06,.94,.12,.88),.018,'paint2',(s,0,0)); plate(B,f(-5.1,-4.0,1),R4(.06,.94,.16,.84),.015,'paint2',(s,0,0))
    # brow plate each side of the nose, lamp slits
    prism(B,[(s*.16,4.44,1.76),(s*.50,4.40,1.70),(s*.70,4.04,1.80),(s*.58,3.50,1.98),(s*.16,3.50,1.99)],(s*.12,.30,1),.05,'paint2',.025)
    e=(s*.46,.88,.05); prism(B,[(s*.27,4.475,1.43),(s*.70,4.255,1.555),(s*.73,4.235,1.73),(s*.27,4.475,1.60)],e,.035,'dark',.012); prism('LampF',[(s*.33,4.485,1.485),(s*.655,4.315,1.585),(s*.675,4.305,1.655),(s*.33,4.485,1.535)],e,.022,'light',.004)
    prism(B,[(s*.25,4.50,1.63),(s*.74,4.25,1.79),(s*.80,3.98,1.83),(s*.30,4.30,1.80)],(s*.25,.45,1),.055,'paint2',.02)      # frowning brow
    prism(B,[(s*.36,4.47,1.24),(s*.62,4.34,1.24),(s*.55,4.32,1.00),(s*.40,4.40,.93),(s*.30,4.45,1.00)],(s*.42,.90,-.15),.075,'paint2',.03); prism(B,[(s*.60,4.36,1.25),(s*.83,3.92,1.20),(s*.72,3.80,.88),(s*.52,4.25,.92)],(s*.88,.42,-.25),.075,'paint2',.03)      # jaw
    [box(B,(s*(.335+.055*k),4.505-.03*k,1.355),(.03,.05,.13),'dark',.004,rot=('Y',s*14)) for k in range(4)]
    # ammunition fairing with a door that drops open
    x0=at(-.2,4)-.10; x1=1.26; sec=lambda y,k:[(s*x0,y,.62),(s*(x0+(x1-x0)*k),y,.80),(s*(x0+(x1-x0)*k),y,1.34),(s*x0,y,1.62)]
    D0,D1=-1.02,-.12
    loft(B,[sec(1.05,.0),sec(.55,.92),sec(D1+.06,1),sec(D1,1)],'paint',closed=False,sharp=12,flip=s<0); loft(B,[sec(D0,1),sec(D0-.06,1),sec(-1.45,.85),[(s*.62,-2.10,.80),(s*.735,-2.10,1.16),(s*.735,-2.10,1.36),(s*.68,-2.10,1.72)]],'paint',closed=False,sharp=12,flip=s<0)
    loft(B,[sec(D0,1),sec(D1,1)],'paint',closed=False,sharp=12,flip=s<0,skip=lambda i,j:j==1)
    bx=[(s*x1,D0,.80),(s*x1,D1,.80),(s*x1,D1,1.34),(s*x1,D0,1.34)]; ib=[(s*.99,y,z) for _,y,z in bx]
    bm=bmesh.new(); o=[bm.verts.new(p) for p in bx]; q=[bm.verts.new(p) for p in ib]; bm.faces.new(q)
    for k in range(4): bm.faces.new([o[k],o[(k+1)%4],q[(k+1)%4],q[k]])
    bm.normal_update(); c=Vector((s*1.12,(D0+D1)/2,1.07)); [f_.normal_flip() for f_ in bm.faces if f_.normal.dot(c-f_.calc_center_median())<0]; add(B,bm,'bay',10)
    for r in range(3):
        for k in range(8): cyl(B,(s*1.02,D0+.09+.10*k,.88+.155*r),(s*1.215,D0+.09+.10*k,.88+.155*r),.034,'brass',7,r2=.026); 
        box(B,(s*1.12,(D0+D1)/2,.842+.155*r),(.19,.86,.012),'metal')
    g='bay'+('R' if s>0 else 'L'); box(g,(0,0,.27),(.035,.88,.53),'paint2',.008); box(g,(-s*.022,0,.27),(.012,.78,.43),'bay',.002); [cyl(g,(-s*.03,q,.02),(-s*.03,q,.50),.008,'metal',6) for q in(-.40,.40)]
    # steps up to the cockpits
    for y,z in((2.05,.80),(2.05,1.18),(2.05,1.55)): box(B,(s*(at(y,4)-(.12 if z<1 else -.02)-(.03 if z>1.4 else 0)),y,z),(.10,.26,.03),'metal',.006)
    # --- engines: slab-sided pods with a round intake, and exhausts turned out and up
    ex=.93; N=[(.98,.20,2.22,2.62),(.72,.255,2.12,2.74),(-.60,.275,2.08,2.78),(-1.75,.25,2.14,2.74),(-2.25,.20,2.22,2.68)]
    def nr(y,w,b,t,d=0): c=.10; return [(s*(ex+d)+x,y,z) for x,z in((-w+c,b),(w-c,b),(w,b+c*1.4),(w,t-c*1.6),(w-c*1.5,t),(-w+c,t),(-w,t-c),(-w,b+c))]
    loft(B,[nr(*q) for q in N],'paint',sharp=12,cap1=False); lathe(B,[(.98,.20),(1.06,.215),(1.10,.195),(1.08,.165),(.80,.135),(.80,0)],lambda f_:'dark' if f_.calc_center_median().y<1.05 else 'metal',20,axis='Y',at=(s*ex,0,2.42)); lathe(B,[(.80,.12),(.98,.09),(1.14,.0)],lambda f_:'dark2',16,axis='Y',at=(s*ex,0,2.42),flip=False)
    prism(B,[(s*(ex-.20),.985,2.22),(s*(ex+.20),.985,2.22),(s*(ex+.20),.985,2.62),(s*(ex-.20),.985,2.62)],(0,1,0),.012,'dark',.02)
    plate(B,[(s*(ex+.275),-.58,2.22),(s*(ex+.255),.70,2.26),(s*(ex+.255),.70,2.58),(s*(ex+.275),-.58,2.62)],R4(.06,.94,.08,.92),.02,'paint2',(s,0,0)); [box(B,(s*(ex+.262),-1.05-.11*k,2.44),(.03,.05,.30),'dark',.004,rot=('X',18)) for k in range(5)]
    er=[(s*(ex+dx),y,2.45+dz) for dx,y,dz in((0,-2.22,0),(.06,-2.50,.05),(.22,-2.78,.14))]; ew=[(.20,.23),(.18,.20),(.15,.17)]
    loft(B,[[(c[0]+w*a,c[1]+(-s*a*.12*k),c[2]+h*b) for a,b in((-1,-.6),(-.6,-1),(.6,-1),(1,-.6),(1,.6),(.6,1),(-.6,1),(-1,.6))] for k,(c,(w,h)) in enumerate(zip(er,ew))],'burnt',sharp=25); loft(B,[[(c[0]+w*.86*a,c[1]+(-s*a*.12*k),c[2]+h*.86*b) for a,b in((-1,-.6),(-.6,-1),(.6,-1),(1,-.6),(1,.6),(.6,1),(-.6,1),(-1,.6))] for k,(c,(w,h)) in list(enumerate(zip(er,ew)))[::-1]],'black',sharp=25,cap1=True)
    c,w,h=er[2],*ew[2]; loft(B,[[(c[0]+q*w*a,c[1]-s*a*.12*2*q+.001,c[2]+q*h*b) for a,b in((-1,-.6),(-.6,-1),(.6,-1),(1,-.6),(1,.6),(.6,1),(-.6,1),(-1,.6))] for q in(.86,1)],'burnt',sharp=25,flip=False)
    # --- stub wing, thick and blunt, with two pylons
    r,t=WING['root'],WING['tip']
    def wr(x,le,te,z,h): return [(s*x,le,z),(s*x,le-.16,z+h),(s*x,te+.30,z+h*.8),(s*x,te,z+.01),(s*x,te+.30,z-h*.5),(s*x,le-.16,z-h*.7)]
    loft(B,[wr(*r,.12),wr(*t,.075)],'paint',cap0=True,cap1=True,sharp=12); prism(B,[(s*t[0],y,z) for y,z in((-.30,1.60),(-.62,1.96),(-1.40,1.98),(-1.52,1.70),(-1.20,1.52),(-.50,1.52))],(s,0,0),.045,'paint2',.015,.02)
    wz=lambda x:float(np.interp(x,(r[0],t[0]),(r[3],t[3])))
    for x,l in((P1,.95),(P2,.95)): prism(B,[(s*x-.035,y,z) for y,z in((PYL+l*.5,wz(x)-.03),(PYL-l*.45,wz(x)-.03),(PYL-l*.35,wz(x)-.235),(PYL+l*.32,wz(x)-.235))],(1,0,0),.07,'dark',.01,0)
    # four-rail missile rack on the outer pylon
    z=wz(P2)-.235; box(B,(s*P2,PYL,z-.02),(.10,.80,.05),'dark',.01); box(B,(s*P2,PYL,z-.17),(.035,.70,.30),'dark',.006)
    for q in(1,-1):
        for k in range(2): box(B,(s*P2+q*.085,PYL,z-.045-.265*k),(.16,.62,.022),'metal',.005); box(B,(s*P2+q*.155,PYL,z-.062-.265*k),(.05,.86,.026),'dark',.005)
    # sensors, blades and lamps
    cyl(B,(s*.78,3.98,1.44),(s*.90,4.04,1.44),.055,'dark',12); cyl(B,(s*.90,4.04,1.44),(s*.915,4.048,1.44),.042,'lens',12)
    box(B,(s*.40,-2.55,2.42),(.16,.20,.12),'dark',.02); cyl(B,(s*.40,-2.66,2.42),(s*.40,-2.68,2.42),.045,'lens',12); box('LampR',(s*2.135,-1.44,1.84),(.035,.10,.05),'red' if s<0 else 'green',.008)
    prism(B,[(s*.30,y,z) for y,z in((-4.10,1.72),(-4.34,1.66),(-4.34,1.56),(-4.20,1.52))],(s,0,0),.02,'dark',.004,0)
    # countermeasure boxes
    box(B,(s*.44,-3.05,1.98),(.16,.42,.26),'dark',.015); [[cyl(B,(s*.52,-3.20+.10*a,1.90+.08*b),(s*.528,-3.20+.10*a,1.90+.08*b),.030,'metal',8) for a in range(4)] for b in range(3)]
# --- spine: doghouse behind the pilot, mast fairing, slab down to the boom
def sp(y,wb,zb,wm,zm,wt,zt): q=[(wb,zb),(wm,zm),(wt,zt)]; return [(x,y,z) for x,z in q]+[(-x,y,z) for x,z in q[::-1]]
loft(B,[sp(.27,.68,2.09,.56,2.76,.36,3.02),sp(-.60,.70,2.08,.60,2.80,.42,3.04),sp(-1.75,.62,2.10,.54,2.72,.34,2.94),sp(-3.10,.40,2.18,.30,2.52,.16,2.64),sp(-4.30,.24,2.22,.18,2.42,.08,2.50)],lambda f:'paint',cap0=True,cap1=True,sharp=12)
loft(B,[[(hw*a,RY+cy+l*b,z) for a,b in((-.5,1),(.5,1),(1,.35),(1,-.45),(.4,-1.25),(-.4,-1.25),(-1,-.45),(-1,.35))] for hw,cy,l,z in((.40,-.02,.80,2.98),(.31,0,.55,3.10),(.25,0,.30,RZ-.02))],'paint2',cap1=True,sharp=14)
for q in range(4): box(B,(0,-1.52-.13*q,2.955-.012*q-.02),(.44,.06,.03),'dark',.006,rot=('X',22))
# --- tail: ring fan, two canted fins, a ventral keel that carries the tail wheel
n=36; prof=[(-.17,FR),(-.15,FR+.05),(-.10,FR+.13),(.0,FR+.17),(.10,FR+.13),(.15,FR+.05),(.17,FR),(.05,FR-.035),(-.05,FR-.035),(-.17,FR)]
lathe(B,prof,lambda f:'dark' if math.hypot(f.calc_center_median().y,f.calc_center_median().z)<FR else 'paint',n,axis='X',at=(0,FY,FZ),flip=True)
for k in range(3): a=math.radians(90+120*k+30); prism(B,[(.10,FY+r*math.cos(a+d),FZ+r*math.sin(a+d)) for r,d in((.12,-.18),(FR,-.05),(FR,.05),(.12,.18))],(1,0,0),.03,'dark',.004,0)
cyl(B,(.02,FY,FZ),(.16,FY,FZ),.13,'dark',18,r2=.09)
loft(B,[[(a*w,y,FZ+z) for a,z in((1,-.10),(1,.12),(.5,.20),(-.5,.20),(-1,.12),(-1,-.10),(-.5,-.24),(.5,-.24))] for y,w in((-4.90,.20),(-5.24,.16))],'paint',cap0=True,cap1=True,sharp=14)
for s in(1,-1):
    b=(s*.06,0,FZ+FR+.10); tip=(s*.98,0,3.72); loft(B,[[(x+s*t*.045*k*.8,y,z+t*.045*k*-.55) for y,t in((le,0),(le-.18,1),(te+.2,1),(te,0),(te+.2,-1),(le-.18,-1))] for x,z,le,te,k in((b[0],b[2]-.06,-5.32,-6.36,1),(tip[0],tip[2],-6.12,-6.78,.6))],'paint',cap0=True,cap1=True,sharp=12)
    loft(B,[[(x,y,z+t*.03) for y,t in((le,0),(le-.15,1),(te,0),(le-.15,-1))] for x,z,le,te in((s*.10,FZ-FR-.05,-5.55,-6.15),(s*.95,FZ-FR-.24,-5.90,-6.22))],'paint',cap0=True,cap1=True,sharp=12)
box('LampR',(0,FY-FR-.19,FZ),(.05,.05,.10),'red',.01)
prism(B,[(-.05,y,z) for y,z in((-4.25,1.60),(-5.35,1.92),(-5.45,1.66),(-5.10,1.46),(-4.35,1.36))],(1,0,0),.10,'paint',.02,0)
# --- cockpit surround
for s in(1,-1): prism(B,[(s*at(y,8)+s*d,y,at(y,7)) for y,d in((Y0,-.05),(Y1,-.05),(Y1,.02),(Y0,.02))],(0,0,1),.025,'dark',.004)
box(B,(0,1.76,2.11),(1.30,.06,.12),'dark',.01)
# canopies: frames round thick flat panes, solid armoured roof
C=[(3.42,.585,2.00,.585,2.005,.30,2.01),(2.80,.655,2.045,.585,2.42,.36,2.58),(1.80,.68,2.07,.60,2.50,.38,2.70)]; Q=[(1.74,.68,2.08,.60,2.52,.38,2.72),(1.28,.68,2.09,.58,2.78,.38,3.01),(.30,.68,2.12,.565,2.80,.38,3.04)]
def pane(g,q,out,fr=.055,glass=True,k=.022):
    n=nrm(q); n=-n if n.dot(Vector(out))<0 else n; V=[Vector(p) for p in q]; c=sum(V,Vector())/len(V); m=len(V)
    if not glass: prism(g,q,n,.02,'paint2',.01,.02); return
    I=[]
    for i in range(m):
        a,b=(V[i-1]-V[i]).normalized(),(V[(i+1)%m]-V[i]).normalized(); sn=max(.25,a.cross(b).length); I.append(V[i]+(a+b)*fr/sn)
    bm=bmesh.new(); L=[[bm.verts.new(p+n*d) for p in W] for W,d in((V,-k),(V,.0),(I,.0),(I,-k))]
    for a,b in((0,1),(1,2),(2,3),(3,0)):
        for i in range(m): bm.faces.new([L[a][i],L[a][(i+1)%m],L[b][(i+1)%m],L[b][i]])
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); add(g,bm,'frame',20)
    bm=bmesh.new(); bm.faces.new([bm.verts.new(p-n*.006) for p in I]); bm.normal_update()
    if list(bm.faces)[0].normal.dot(n)<0: bmesh.ops.reverse_faces(bm,faces=bm.faces)
    add(g.replace('can','glass'),bm,'glass')
def tri(q): o=[]; [o.append(p) for p in q if all((Vector(p)-Vector(r)).length>.02 for r in o)]; return o
for g,T in(('canG',C),('canP',Q)):
    for a,b in zip(T,T[1:]):
        for s in(1,-1):
            f=lambda t,i:(s*t[1+2*i],t[0],t[2+2*i]); lo=tri([f(a,0),f(b,0),f(b,1),f(a,1)]); up=tri([f(a,1),f(b,1),f(b,2),f(a,2)]); pane(g,lo,(s,0,.2)); pane(g,up,(s,.3,1))
        roof=[(-a[5],a[0],a[6]),(a[5],a[0],a[6]),(b[5],b[0],b[6]),(-b[5],b[0],b[6])]; pane(g,roof,(0,.2,1),glass=b[0]>1.9 or b[0]>1.2 and g=='canP')
    b=T[-1]; prism(g,[(s*b[1+2*i],b[0]+.0,b[2+2*i]) for s,i in((1,0),(1,1),(1,2),(-1,2),(-1,1),(-1,0))],(0,-1,0),.012,'frame',.0,.0) if g=='canP' else 0
# dark tub seen when nobody is aboard
bm=bmesh.new(); T0=[(-.64,Y0,2.1),(.64,Y0,2.1),(.57,3.38,1.97),(-.57,3.38,1.97)]; T1=[(x*.9,y,1.45) for x,y,z in T0]; a=[bm.verts.new(p) for p in T0]; b=[bm.verts.new(p) for p in T1]; bm.faces.new(b); [bm.faces.new([a[i],a[(i+1)%4],b[(i+1)%4],b[i]]) for i in range(4)]; bm.normal_update(); [f.normal_flip() for f in bm.faces if f.normal.dot(Vector((0,1.8,1.9))-f.calc_center_median())<0]; add('wellC',bm,'well',10)
for p in(G_P,P_P): box('wellC',(0,p[1],p[2]),(.42,.42,.10),'dark',.02); box('wellC',(0,p[1]-.24,p[2]+.30),(.40,.10,.62),'dark',.03,rot=('X',8)); box('wellC',(0,p[1]+.62,p[2]+.32),(.56,.10,.42),'dark',.02,rot=('X',-15))
# nose: chin step, sight cradle and gun ring
box(B,(0,4.42,1.36),(.44,.20,.46),'dark',.05); [prism(B,[(q*.235,y,z) for y,z in((4.34,1.10),(4.62,1.14),(4.72,1.30),(4.66,1.58),(4.34,1.66))],(q,0,0),.07,'paint2',.02,0) for q in(1,-1)]
lathe(B,[(GZ-.0,.36),(GZ+.06,.40),(GZ+.20,.42)],'dark',24,axis='Z',at=(0,GY,0),flip=True); cyl(B,(0,GY,GZ-.01),(0,GY,GZ+.02),.36,'dark',24)
cyl(B,(.10,3.72,1.95),(.10,3.72,2.16),.012,'black',6); [box(B,(.03+x,3.55,1.99),(.09,.20,.05),'dark',.01) for x in(-.2,.14)]
prism(B,[(-.012,y,z) for y,z in((-.1+.9,3.02),(.70,3.30),(.62,3.30),(.45,3.02))],(1,0,0),.024,'dark',.0,0)
prism(B,[(-.012,y,z) for y,z in((2.6,.56),(2.45,.30),(2.32,.30),(2.25,.56))],(1,0,0),.024,'dark',.0,0)
# --- nose sight: head turns in the cradle, two big eyes over three small ones
S='sight'; lathe(S,[(-.225,0),(-.225,.15),(-.16,.20),(.16,.20),(.225,.15),(.225,0)],'paint2',24,axis='X'); loft(S,[[(x,y,z) for x,z in((-.19,-.17),(.19,-.17),(.19,.17),(-.19,.17))] for y in(.05,.205)],'dark',cap0=True,cap1=True,sharp=20)
for x,z,r in((-.095,.055,.080),(.095,.055,.080),(-.11,-.095,.04),(.0,-.095,.045),(.11,-.095,.04)): cyl(S,(x,.20,z),(x,.225,z),r+.012,'black',18); cyl(S,(x,.224,z),(x,.230,z),r,'lens' if x<=0 else 'lensr',18)
# --- chin gun: yaw base, cradle with a three-barrel cluster
g='gunyaw'; lathe(g,[(0,.34),(-.06,.34),(-.17,.25),(-.17,0)],'paint2',24,axis='Z',flip=True); [prism(g,[(q*.13,y,z) for y,z in((-.16,-.05),(.20,-.05),(.16,-.28),(-.06,-.30))],(q,0,0),.05,'dark',.01,0) for q in(1,-1)]
g='gunpit'; box(g,(0,-.02,0),(.22,.62,.20),'dark',.03); box(g,(0,.33,.0),(.17,.14,.17),'gun',.03); box(g,(.16,-.10,.03),(.10,.26,.14),'dark',.02)
g='barrels'; [cyl(g,(.043*math.cos(a),0,.043*math.sin(a)),(.043*math.cos(a),1.02,.043*math.sin(a)),.021,'gun',10) for a in(math.pi/2,math.pi*7/6,math.pi*11/6)]; [cyl(g,(0,y,0),(0,y+.035,0),.078,'black',14) for y in(.30,.66,.94)]
# --- landing gear, each leg round its own pivot, drawn standing
def wheel(g,r,w): lathe(g,[(-w/2,r*.3),(-w/2,r*.6),(-w/2+.01,r*.66),(-w/2,r*.9),(-w/2+.03,r),(w/2-.03,r),(w/2,r*.9),(w/2-.01,r*.66),(w/2,r*.6),(w/2,r*.3),(w/2+.015,0)],lambda f:'rubber' if math.hypot(f.calc_center_median().y,f.calc_center_median().z)>r*.64 else 'metal',22); cyl(g,(-w/2-.01,0,0),(-w/2,0,0),r*.3,'metal',12)
x,y,z,r=MG; a=Vector((0,0,0)); b=Vector((MW[0]-x,MW[1]-y,r-z)); g='leg'; cyl(g,(-.12,0,0),(.07,0,0),.12,'dark',14); cyl(g,a,b*.60,.085,'paint2',12); cyl(g,b*.5,b,.055,'metal',12); cyl(g,b,b+Vector((.16,0,0)),.04,'metal',10); prism(g,[tuple(q) for q in(a+Vector((.05,.17,.02)),a+Vector((.05,-.17,.02)),b*.72+Vector((.05,-.09,0)),b*.72+Vector((.05,.09,0)))],(1,0,0),.05,'paint2',.01,0); wheel('wheel',r,.27)
x,y,z,r=TG; b=Vector((0,TW-y,r-z)); g='legT'; cyl(g,(-.06,0,0),(.06,0,0),.05,'dark',12); cyl(g,a,b*.7,.065,'paint2',10); [cyl(g,b*.62+Vector((q*.095,0,0)),b+Vector((q*.095,0,0)),.028,'metal',8) for q in(1,-1)]; cyl(g,b*.65-Vector((.12,0,0)),b*.65+Vector((.12,0,0)),.045,'metal',10); wheel('wheelT',r,.15)
g='fan'; cyl(g,(-.10,0,0),(.03,0,0),.115,'metal',18)
for k in range(10): a=math.radians(36*k); u=Vector((0,math.cos(a),math.sin(a))); v=Vector((0,-math.sin(a),math.cos(a))); X=Vector((1,0,0)); loft(g,[[tuple(u*rr+(v*c0+X*c1)*w+X*-.04) for c0,c1 in((-1,-.55),(0,.10),(1,.55),(0,-.10))] for rr,w in((.10,.05),(FR-.055,.062))],'black',cap0=True,cap1=True)
Q=os.environ.get('QUICK'); finish('body',768 if Q else 2048,H,samples=2 if Q else 8,scale={'Body':1.0,'sight':1.4,'gunyaw':1.1,'gunpit':1.1,'barrels':1.1,'wellC':.3,'glassG':.2,'glassP':.2},away={'bayR':(9,0,0),'bayL':(-9,0,0),'sight':(9,3,0),'gunyaw':(9,5,0),'gunpit':(9,7,0),'barrels':(9,9,0),'leg':(-9,3,0),'wheel':(-9,5,0),'legT':(-9,7,0),'wheelT':(-9,9,0),'fan':(9,-4,0),'wellC':(0,0,-6),'canG':(0,14,0),'glassG':(0,14,0),'canP':(0,14,3),'glassP':(0,14,3)})
