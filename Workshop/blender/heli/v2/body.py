import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..',H+'/../tank']; import importlib.util
def imp(n,p): s=importlib.util.spec_from_file_location(n,p); m=importlib.util.module_from_spec(s); sys.modules[n]=m; s.loader.exec_module(m); return m
imp('shape',H+'/shape.py'); from kit import *; from shape import *; from util import *
start(); B='Body'
at=lambda y,i:float(np.interp(y,[s[0] for s in ST],[s[i] for s in ST]))
def ring(s): q=[(s[2],s[1]),(s[4],s[3]),(s[6],s[5]),(s[8],s[7])]; return [(x,s[0],z) for x,z in q]+[(-x,s[0],z) for x,z in q[::-1]]
Y0,Y1=.25,3.62; iy=[s[0] for s in ST]; cock=(iy.index(Y0),iy.index(Y1))
loft(B,[ring(s) for s in ST],'paint',cap0=True,cap1=True,sharp=10,skip=lambda i,j:j==3 and cock[0]<=i<cock[1])
lerp=lambda a,u,v:tuple((Vector(a[0]).lerp(Vector(a[1]),u)).lerp(Vector(a[3]).lerp(Vector(a[2]),u),v))
def nrm(a): return (Vector(a[1])-Vector(a[0])).cross(Vector(a[-1])-Vector(a[0])).normalized()
def plate(g,a,uv,t,id,out,inset=.012): n=nrm(a); n=-n if n.dot(Vector(out))<0 else n; prism(g,[lerp(a,*q) for q in uv],n,t,id,inset)
R4=lambda u0,u1,v0,v1:((u0,v0),(u1,v0),(u1,v1),(u0,v1))
P=lambda s,y,i:(s*at(y,2*i+2),y,at(y,2*i+1))        # i: 0 belly 1 chine 2 shoulder 3 deck
# --- armour over the fat front end: cheeks, chin and shoulder plates
for s in(1,-1):
    f=lambda y0,y1,i:[P(s,y0,i),P(s,y1,i),P(s,y1,i+1),P(s,y0,i+1)]
    for y0,y1 in((.45,1.72),(1.78,2.68),(2.72,3.60)): plate(B,f(y0,y1,1),R4(.03,.97,.10,.92),.045,'paint2',(s,0,0),.025)
    plate(B,f(3.66,4.18,1),R4(.04,.94,.06,.90),.045,'paint2',(s,0,0),.025); plate(B,f(2.0,4.15,0),((.02,.2),(.98,.3),(.96,.94),(.02,.94)),.05,'dark2',(s,0,-1),.03)
    plate(B,f(-1.36,.16,2),R4(.05,.95,.1,.9),.02,'paint2',(s,0,1)); plate(B,f(-3.8,-2.5,1),R4(.06,.94,.12,.88),.018,'paint2',(s,0,0)); plate(B,f(-5.1,-4.0,1),R4(.06,.94,.16,.84),.015,'paint2',(s,0,0))
    # brow: long armour blades that run from the windscreen foot down over the eyes
    prism(B,[(s*.03,4.72,1.31),(s*.27,4.66,1.25),(s*.56,4.12,1.37),(s*.72,3.30,1.62),(s*.44,3.55,1.74),(s*.03,3.80,1.70)],(s*.22,.36,1),.06,'paint2',.03)
    e=(s*.80,.60,.10); prism(B,[(s*.40,4.60,1.075),(s*.635,4.12,1.10),(s*.60,4.10,1.27),(s*.41,4.52,1.165)],e,.05,'dark',.01); prism('LampF',[(s*.44,4.585,1.10),(s*.655,4.13,1.145),(s*.645,4.13,1.21),(s*.44,4.575,1.145)],e,.045,'light',.004)
    # jaw: a thick wedge each side under the sight
    prism(B,[(s*.10,4.62,.90),(s*.36,4.60,1.00),(s*.62,4.02,.94),(s*.48,3.80,.66),(s*.14,4.18,.68)],(s*.40,.62,-.66),.085,'paint2',.035)
    # haunch: one long sponson that covers the wheel and carries the ammunition
    x0=at(-.2,4)-.12; x1=1.36; sec=lambda y,k:[(s*x0,y,.50),(s*(x0+(x1-x0)*k),y,.72),(s*(x0+(x1-x0)*k),y,1.22),(s*x0,y,1.62)]
    D0,D1=-1.02,-.12
    loft(B,[sec(1.02,.62),sec(.62,1.0),sec(D1+.06,1),sec(D1,1)],'paint',closed=False,sharp=12,flip=s<0); loft(B,[sec(D0,1),sec(D0-.06,1),sec(-1.45,.85),[(s*.40,-2.30,.72),(s*.77,-2.30,1.06),(s*.77,-2.30,1.22),(s*.66,-2.30,1.72)]],'paint',closed=False,sharp=12,flip=s<0)
    loft(B,[sec(D0,1),sec(D1,1)],'paint',closed=False,sharp=12,flip=s<0,skip=lambda i,j:j==1)
    bx=[(s*x1,D0,.72),(s*x1,D1,.72),(s*x1,D1,1.22),(s*x1,D0,1.22)]; ib=[(s*1.09,y,z) for _,y,z in bx]
    bm=bmesh.new(); o=[bm.verts.new(p) for p in bx]; q=[bm.verts.new(p) for p in ib]; bm.faces.new(q)
    for k in range(4): bm.faces.new([o[k],o[(k+1)%4],q[(k+1)%4],q[k]])
    bm.normal_update(); c=Vector((s*1.22,(D0+D1)/2,.97)); [f_.normal_flip() for f_ in bm.faces if f_.normal.dot(c-f_.calc_center_median())<0]; add(B,bm,'bay',10)
    for r in range(3):
        for k in range(8): cyl(B,(s*1.11,D0+.09+.10*k,.80+.15*r),(s*1.315,D0+.09+.10*k,.80+.15*r),.034,'brass',7,r2=.026); 
        box(B,(s*1.22,(D0+D1)/2,.762+.15*r),(.19,.86,.012),'metal')
    g='bay'+('R' if s>0 else 'L'); box(g,(0,0,.25),(.035,.88,.49),'paint2',.008); box(g,(-s*.022,0,.25),(.012,.78,.39),'bay',.002); [cyl(g,(-s*.03,q,.02),(-s*.03,q,.46),.008,'metal',6) for q in(-.40,.40)]
    # mudguard over the wheel, one step
    prism(B,[(s*(x0-.08),y,z) for y,z in((1.0,.98),(1.0,1.30),(1.30,1.48),(1.95,1.38),(2.42,1.12),(2.30,1.02),(1.85,1.08),(1.55,1.14),(1.25,1.10))],(s,0,0),x1-x0+.08,'paint2',.10,.0); box(B,(s*1.02,2.62,1.30),(.12,.26,.03),'metal',.006)
    # --- engines: slab-sided pods with a round intake, and exhausts turned out and up
    ex=.88; N=[(.86,.23,2.14,2.64),(.55,.30,2.02,2.80),(-.60,.33,1.98,2.84),(-1.75,.29,2.04,2.78),(-2.25,.22,2.12,2.68)]
    def nr(y,w,b,t,d=0): c=.10; return [(s*(ex+d)+x,y,z) for x,z in((-w+c,b),(w-c,b),(w,b+c*1.4),(w,t-c*1.6),(w-c*1.5,t),(-w+c,t),(-w,t-c),(-w,b+c))]
    loft(B,[nr(*q) for q in N],'paint',sharp=12,cap1=False); [loft(B,[[(s*(ex+dx)+w*u,y+s*w*u*-.35,2.39+h*v) for u,v in((-1,-.6),(-.6,-1),(.6,-1),(1,-.6),(1,.6),(.6,1),(-.6,1),(-1,.6))] for y,w,h,dx in q],i_,sharp=25,cap1=c_) for q,i_,c_ in(([(.84,.22,.26,0),(1.06,.20,.24,0),(1.08,.165,.205,0)],'dark',False),([(1.08,.165,.205,0),(.60,.13,.16,0)],'black',True))]; [box(B,(s*ex,1.05,2.39+.09*k),(.32,.03,.018),'metal',.0,rot=('Z',-s*19)) for k in(-1,0,1)]
    plate(B,[(s*(ex+.33),-.58,2.14),(s*(ex+.30),.52,2.18),(s*(ex+.30),.52,2.60),(s*(ex+.33),-.58,2.64)],R4(.06,.94,.08,.92),.02,'paint2',(s,0,0)); [box(B,(s*(ex+.312),-1.05-.11*k,2.40),(.03,.05,.30),'dark',.004,rot=('X',18)) for k in range(5)]
    er=[(s*(ex+dx),y,2.40+dz) for dx,y,dz in((0,-2.22,0),(.06,-2.50,.05),(.22,-2.78,.14))]; ew=[(.23,.27),(.21,.24),(.17,.20)]
    loft(B,[[(c[0]+w*a,c[1]+(-s*a*.12*k),c[2]+h*b) for a,b in((-1,-.6),(-.6,-1),(.6,-1),(1,-.6),(1,.6),(.6,1),(-.6,1),(-1,.6))] for k,(c,(w,h)) in enumerate(zip(er,ew))],'burnt',sharp=25); loft(B,[[(c[0]+w*.86*a,c[1]+(-s*a*.12*k),c[2]+h*.86*b) for a,b in((-1,-.6),(-.6,-1),(.6,-1),(1,-.6),(1,.6),(.6,1),(-.6,1),(-1,.6))] for k,(c,(w,h)) in list(enumerate(zip(er,ew)))[::-1]],'black',sharp=25,cap1=True)
    c,w,h=er[2],*ew[2]; loft(B,[[(c[0]+q*w*a,c[1]-s*a*.12*2*q+.001,c[2]+q*h*b) for a,b in((-1,-.6),(-.6,-1),(.6,-1),(1,-.6),(1,.6),(.6,1),(-.6,1),(-1,.6))] for q in(.86,1)],'burnt',sharp=25,flip=False)
    # --- stub wing, thick and blunt, with two pylons
    r,t=WING['root'],WING['tip']
    def wr(x,le,te,z,h): return [(s*x,le,z),(s*x,le-.16,z+h),(s*x,te+.30,z+h*.8),(s*x,te,z+.01),(s*x,te+.30,z-h*.5),(s*x,le-.16,z-h*.7)]
    loft(B,[wr(*r,.15),wr(*t,.095)],'paint',cap0=True,cap1=True,sharp=12); prism(B,[(s*t[0],y,z) for y,z in((-.36,1.44),(-.74,1.86),(-1.62,1.92),(-1.78,1.56),(-1.40,1.34),(-.60,1.34))],(s,0,0),.045,'paint2',.015,.02)
    wz=lambda x:float(np.interp(x,(r[0],t[0]),(r[3],t[3])))
    for x,l in((P1,.95),(P2,.95)): prism(B,[(s*x-.035,y,z) for y,z in((PYL+l*.5,wz(x)-.03),(PYL-l*.45,wz(x)-.03),(PYL-l*.35,wz(x)-.235),(PYL+l*.32,wz(x)-.235))],(1,0,0),.07,'dark',.01,0)
    # four-rail missile rack on the outer pylon
    z=wz(P2)-.235; box(B,(s*P2,PYL,z-.02),(.10,.80,.05),'dark',.01); box(B,(s*P2,PYL,z-.17),(.035,.70,.30),'dark',.006)
    for q in(1,-1):
        for k in range(2): box(B,(s*P2+q*.085,PYL,z-.045-.265*k),(.16,.62,.022),'metal',.005); box(B,(s*P2+q*.155,PYL,z-.062-.265*k),(.05,.86,.026),'dark',.005)
    # sensors, blades and lamps
    cyl(B,(s*.72,3.55,1.40),(s*.86,3.64,1.40),.055,'dark',12); cyl(B,(s*.86,3.64,1.40),(s*.875,3.65,1.40),.042,'lens',12)
    box(B,(s*.36,-2.60,2.36),(.16,.20,.12),'dark',.02); cyl(B,(s*.36,-2.71,2.36),(s*.36,-2.73,2.36),.045,'lens',12); box('LampR',(s*2.40,-1.68,1.72),(.035,.10,.05),'red' if s<0 else 'green',.008)
    prism(B,[(s*.30,y,z) for y,z in((-4.10,1.52),(-4.34,1.48),(-4.34,1.40),(-4.20,1.36))],(s,0,0),.02,'dark',.004,0)
    # countermeasure boxes
    box(B,(s*.44,-3.05,1.74),(.16,.42,.26),'dark',.015); [[cyl(B,(s*.52,-3.20+.10*a,1.66+.08*b),(s*.528,-3.20+.10*a,1.66+.08*b),.030,'metal',8) for a in range(4)] for b in range(3)]
# --- spine: doghouse behind the pilot, mast fairing, slab down to the boom
def sp(y,wb,zb,wm,zm,wt,zt): q=[(wb,zb),(wm,zm),(wt,zt)]; return [(x,y,z) for x,z in q]+[(-x,y,z) for x,z in q[::-1]]
loft(B,[sp(.27,.68,2.10,.58,2.66,.34,2.96),sp(-.60,.70,2.08,.62,2.72,.42,2.98),sp(-1.75,.62,2.06,.54,2.62,.32,2.86),sp(-3.10,.38,1.96,.30,2.34,.15,2.48),sp(-4.50,.22,1.90,.17,2.12,.07,2.20)],'paint',cap0=True,cap1=True,sharp=12)
loft(B,[[(hw*a,RY+cy+l*b,z) for a,b in((-.5,1),(.5,1),(1,.35),(1,-.45),(.4,-1.25),(-.4,-1.25),(-1,-.45),(-1,.35))] for hw,cy,l,z in((.42,-.02,.85,2.90),(.33,0,.58,3.02),(.26,0,.30,RZ-.02))],'paint2',cap1=True,sharp=14)
for q in range(4): box(B,(0,-1.52-.13*q,2.885-.012*q-.02),(.44,.06,.03),'dark',.006,rot=('X',22))
# --- tail: ring fan, two canted fins, a ventral keel that carries the tail wheel
n=36; prof=[(-.17,FR),(-.15,FR+.05),(-.10,FR+.13),(.0,FR+.17),(.10,FR+.13),(.15,FR+.05),(.17,FR),(.05,FR-.035),(-.05,FR-.035),(-.17,FR)]
lathe(B,prof,lambda f:'dark' if math.hypot(f.calc_center_median().y,f.calc_center_median().z)<FR else 'paint',n,axis='X',at=(0,FY,FZ),flip=True)
for k in range(3): a=math.radians(90+120*k+30); prism(B,[(.10,FY+r*math.cos(a+d),FZ+r*math.sin(a+d)) for r,d in((.12,-.18),(FR,-.05),(FR,.05),(.12,.18))],(1,0,0),.03,'dark',.004,0)
cyl(B,(.02,FY,FZ),(.16,FY,FZ),.13,'dark',18,r2=.09)
loft(B,[[(a*w,y,FZ+z) for a,z in((1,-.10),(1,.12),(.5,.20),(-.5,.20),(-1,.12),(-1,-.10),(-.5,-.24),(.5,-.24))] for y,w in((-4.90,.20),(-5.24,.16))],'paint',cap0=True,cap1=True,sharp=14)
for s in(1,-1):
    b=(s*.06,0,FZ+FR+.10); tip=(s*1.02,0,3.42); loft(B,[[(x+s*t*.045*k*.8,y,z+t*.045*k*-.55) for y,t in((le,0),(le-.18,1),(te+.2,1),(te,0),(te+.2,-1),(le-.18,-1))] for x,z,le,te,k in((b[0],b[2]-.06,-5.32,-6.36,1),(tip[0],tip[2],-6.12,-6.78,.6))],'paint',cap0=True,cap1=True,sharp=12)
    loft(B,[[(x,y,z+t*.03) for y,t in((le,0),(le-.15,1),(te,0),(le-.15,-1))] for x,z,le,te in((s*.10,FZ-FR-.05,-5.55,-6.15),(s*.95,FZ-FR-.10,-5.90,-6.22))],'paint',cap0=True,cap1=True,sharp=12)
box('LampR',(0,FY-FR-.19,FZ),(.05,.05,.10),'red',.01)
prism(B,[(-.05,y,z) for y,z in((-4.30,1.20),(-5.20,1.46),(-5.26,1.24),(-5.00,1.02),(-4.42,.94))],(1,0,0),.10,'paint',.02,0)
# --- cockpit surround
for s in(1,-1): prism(B,[(s*at(y,8)+s*d,y,at(y,7)) for y,d in((Y0,-.05),(1.75,-.05),(2.7,-.05),(Y1-.05,-.05),(Y1-.05,.02),(2.7,.02),(1.75,.02),(Y0,.02))],(0,0,1),.025,'dark',.004)
box(B,(0,1.78,2.06),(1.20,.06,.12),'dark',.01)
# canopies: frames round thick flat panes, solid armoured roof
C=[(3.64,.40,1.70,.40,1.705,.26,1.71),(2.72,.545,1.905,.47,2.26,.30,2.42),(1.84,.62,2.035,.52,2.36,.31,2.56)]; Q=[(1.80,.62,2.04,.53,2.40,.31,2.58),(1.36,.64,2.085,.53,2.70,.31,2.90),(.28,.665,2.165,.55,2.74,.33,2.97)]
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
            f=lambda t,i:(s*t[1+2*i],t[0],t[2+2*i]); lo=tri([f(a,0),f(b,0),f(b,1),f(a,1)]); up=tri([f(a,1),f(b,1),f(b,2),f(a,2)]); pane(g,lo,(s,0,.2)); pane(g,up,(s,.3,1),glass=a is T[0],fr=.045)
        roof=[(-a[5],a[0],a[6]),(a[5],a[0],a[6]),(b[5],b[0],b[6]),(-b[5],b[0],b[6])]; pane(g,roof,(0,.2,1),glass=a is T[0])
    b=T[-1]; prism(g,[(s*b[1+2*i],b[0]+.0,b[2+2*i]) for s,i in((1,0),(1,1),(1,2),(-1,2),(-1,1),(-1,0))],(0,-1,0),.012,'frame',.0,.0) if g=='canP' else 0
# dark tub seen when nobody is aboard
bm=bmesh.new(); T0=[(-.64,Y0,2.14),(.64,Y0,2.14),(.38,3.58,1.68),(-.38,3.58,1.68)]; T1=[(x*.9,y,1.32) for x,y,z in T0]; a=[bm.verts.new(p) for p in T0]; b=[bm.verts.new(p) for p in T1]; bm.faces.new(b); [bm.faces.new([a[i],a[(i+1)%4],b[(i+1)%4],b[i]]) for i in range(4)]; bm.normal_update(); [f.normal_flip() for f in bm.faces if f.normal.dot(Vector((0,1.8,1.7))-f.calc_center_median())<0]; add('wellC',bm,'well',10)
for p in(G_P,P_P): box('wellC',(0,p[1],p[2]),(.42,.42,.10),'dark',.02); box('wellC',(0,p[1]-.24,p[2]+.30),(.40,.10,.62),'dark',.03,rot=('X',8)); box('wellC',(0,p[1]+.62,p[2]+.32),(.56,.10,.42),'dark',.02,rot=('X',-15))
# nose: chin step, sight cradle and gun ring
box(B,(0,4.55,1.10),(.40,.20,.34),'dark',.05)
lathe(B,[(GZ-.0,.36),(GZ+.06,.40),(GZ+.20,.42)],'dark',24,axis='Z',at=(0,GY,0),flip=True); cyl(B,(0,GY,GZ-.01),(0,GY,GZ+.02),.36,'dark',24)
cyl(B,(.10,3.72,1.70),(.10,3.72,1.92),.012,'black',6); [box(B,(x,3.78,1.72),(.07,.16,.05),'dark',.01) for x in(-.14,.14)]
prism(B,[(-.012,y,z) for y,z in((.95,2.92),(.80,3.14),(.72,3.14),(.62,2.94))],(1,0,0),.024,'dark',.0,0)
prism(B,[(-.012,y,z) for y,z in((2.5,.46),(2.36,.24),(2.24,.24),(2.16,.46))],(1,0,0),.024,'dark',.0,0)
# --- nose sight: head turns in the cradle, two big eyes over three small ones
S='sight'; lathe(S,[(-.27,0),(-.27,.13),(-.21,.185),(.21,.185),(.27,.13),(.27,0)],'paint2',24,axis='X'); loft(S,[[(x,y,z) for x,z in((-.20,-.12),(.20,-.12),(.20,.12),(-.20,.12))] for y in(.05,.195)],'dark',cap0=True,cap1=True,sharp=20)
for x,z,r in((-.105,.0,.072),(.095,.035,.05),(.06,-.06,.028),(.13,-.06,.028)): cyl(S,(x,.19,z),(x,.212,z),r+.012,'black',18); cyl(S,(x,.211,z),(x,.217,z),r,'lens' if x<=0 else 'lensr',18)
# --- chin gun: yaw base, cradle with a three-barrel cluster
g='gunyaw'; lathe(g,[(0,.34),(-.06,.34),(-.17,.25),(-.17,0)],'paint2',24,axis='Z',flip=True); [prism(g,[(q*.13,y,z) for y,z in((-.16,-.05),(.20,-.05),(.16,-.28),(-.06,-.30))],(q,0,0),.05,'dark',.01,0) for q in(1,-1)]
g='gunpit'; box(g,(0,-.02,0),(.22,.62,.20),'dark',.03); box(g,(0,.33,.0),(.17,.14,.17),'gun',.03); box(g,(.16,-.10,.03),(.10,.26,.14),'dark',.02)
g='barrels'; [cyl(g,(.043*math.cos(a),0,.043*math.sin(a)),(.043*math.cos(a),1.02,.043*math.sin(a)),.021,'gun',10) for a in(math.pi/2,math.pi*7/6,math.pi*11/6)]; [cyl(g,(0,y,0),(0,y+.035,0),.078,'black',14) for y in(.30,.66,.94)]
# --- landing gear, each leg round its own pivot, drawn standing
def wheel(g,r,w): lathe(g,[(-w/2,r*.3),(-w/2,r*.6),(-w/2+.01,r*.66),(-w/2,r*.9),(-w/2+.03,r),(w/2-.03,r),(w/2,r*.9),(w/2-.01,r*.66),(w/2,r*.6),(w/2,r*.3),(w/2+.015,0)],lambda f:'rubber' if math.hypot(f.calc_center_median().y,f.calc_center_median().z)>r*.64 else 'metal',22); cyl(g,(-w/2-.01,0,0),(-w/2,0,0),r*.3,'metal',12)
x,y,z,r=MG; a=Vector((0,0,0)); b=Vector((MW[0]-x,MW[1]-y,r-z)); g='leg'; cyl(g,(-.12,0,0),(.07,0,0),.12,'dark',14); cyl(g,a,b*.60,.085,'paint2',12); cyl(g,b*.5,b,.055,'metal',12); cyl(g,b,b+Vector((.16,0,0)),.04,'metal',10); prism(g,[tuple(q) for q in(a+Vector((.05,.17,.02)),a+Vector((.05,-.17,.02)),b*.72+Vector((.05,-.09,0)),b*.72+Vector((.05,.09,0)))],(1,0,0),.05,'paint2',.01,0); wheel('wheel',r,.32)
x,y,z,r=TG; b=Vector((0,TW-y,r-z)); g='legT'; cyl(g,(-.06,0,0),(.06,0,0),.05,'dark',12); cyl(g,a,b*.7,.065,'paint2',10); [cyl(g,b*.62+Vector((q*.095,0,0)),b+Vector((q*.095,0,0)),.028,'metal',8) for q in(1,-1)]; cyl(g,b*.65-Vector((.12,0,0)),b*.65+Vector((.12,0,0)),.045,'metal',10); wheel('wheelT',r,.17)
g='fan'; cyl(g,(-.10,0,0),(.03,0,0),.115,'metal',18)
for k in range(10): a=math.radians(36*k); u=Vector((0,math.cos(a),math.sin(a))); v=Vector((0,-math.sin(a),math.cos(a))); X=Vector((1,0,0)); loft(g,[[tuple(u*rr+(v*c0+X*c1)*w+X*-.04) for c0,c1 in((-1,-.55),(0,.10),(1,.55),(0,-.10))] for rr,w in((.10,.05),(FR-.055,.062))],'black',cap0=True,cap1=True)
Q=os.environ.get('QUICK'); finish('body',768 if Q else 2048,H,samples=2 if Q else 8,scale={'Body':1.0,'sight':1.4,'gunyaw':1.1,'gunpit':1.1,'barrels':1.1,'wellC':.3,'glassG':.2,'glassP':.2},away={'bayR':(9,0,0),'bayL':(-9,0,0),'sight':(9,3,0),'gunyaw':(9,5,0),'gunpit':(9,7,0),'barrels':(9,9,0),'leg':(-9,3,0),'wheel':(-9,5,0),'legT':(-9,7,0),'wheelT':(-9,9,0),'fan':(9,-4,0),'wellC':(0,0,-6),'canG':(0,14,0),'glassG':(0,14,0),'canP':(0,14,3),'glassP':(0,14,3)})
