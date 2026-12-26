"""Stealth trapezoid-wing multirole fighter (option 5). Nose +y, top +z. Written in design units, stored times S. Right side only for wings, tails and fins; the left is a mirror."""
import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; import kit; from kit import *
from shape import *; import shape; SC=[S]; _a=kit.add
def add(g,bm,id,sharp=35,xf=None): return _a(g,bm,id,sharp,Matrix.Scale(SC[0],4)@(xf or Matrix()))
kit.add=add; start()
U=[i/11 for i in range(12)]+[1+i/5 for i in range(1,6)]+[2.35,2.6,2.8,3]
def body(g,tab,ys,id,hump=lambda y:0,**k):
    rings=[]
    for y in ys:
        r=[section(tab,y,u,hump(y)) for u in U]; rings.append([(x,y,z) for x,z in r]+[(-x,y,z) for x,z in r[-2:0:-1]])
    loft(g,rings,id,flip=True,**k)
yy=lambda a,b,n:[C(a,b,i/n) for i in range(n+1)]
col=lambda f:'body'
body('Nose',FORE,yy(8.0,6.5,8),'radome',cap0=True,sharp=32); body('Nose',FORE,yy(6.5,2.6,15),'body',cap1=True,sharp=32); body('Body',FORE,yy(2.6,.55,7),'body',cap0=True,sharp=32)
TOP=lambda i,j:max(j if j<=20 else 40-j,(j+1) if j+1<=20 else 40-(j+1))>11
body('Body',FORE,yy(.55,-2.8,11),'body',skip=TOP,sharp=32)
HU=lambda y:.17*max(0,min(1,(-y-.6)/3.2))
def hole(i,j): u=max(j if j<=20 else 40-j,(j+1) if j+1<=20 else 40-(j+1)); return CY[i]<=BY0+1e-6 and CY[i+1]>=BY1-1e-6 and u>17
CY=[.55,BY0]+yy(BY0,BY1,16)[1:]+[JT]; body('Body',WIDE,CY,'body',HU,cap1=True,skip=hole,sharp=32); body('Tail',WIDE,yy(JT,-5.9,7),'body',HU,cap0=True,sharp=32)
# weapons bay: walls, roof and four rails; doors are separate
def low(x,y): return belly(x*S,y*S)/S
bm=bmesh.new()
def face(p,want):
    f=bm.faces.new([bm.verts.new(q) for q in p]); f.normal_update()
    if f.normal.dot(Vector(want))<0: f.normal_flip()
bys=yy(BY0,BY1,8)
for a_,b_ in zip(bys,bys[1:]):
    for q in(1,-1): face([(q*BX,a_,low(BX,a_)),(q*BX,b_,low(BX,b_)),(q*BX,b_,BZ),(q*BX,a_,BZ)],(-q,0,0))
    face([(-BX,a_,BZ),(BX,a_,BZ),(BX,b_,BZ),(-BX,b_,BZ)],(0,0,-1))
for y_,d in((BY0,-1),(BY1,1)): face([(-BX,y_,BZ),(BX,y_,BZ),(BX,y_,low(BX,y_)),(0,y_,low(0,y_)),(-BX,y_,low(BX,y_))],(0,d,0))
add('Body',bm,'bay',sharp=20)
for y_ in yy(BY0-.5,BY1+.5,4): box('Body',(0,y_,BZ-.02),(BX*2,.07,.05),'bayrib',.01)
for x_ in(-.56,-.19,.19,.56): box('Body',(x_,-1.9,BZ-.05),(.07,3.9,.09),'rail',.012)
for q,g in((1,'doorR'),(-1,'doorL')):
    ds=yy(BY0-.01,BY1+.01,10); xs=[BX-.008,.5,.25,.006]; R=[[(q*x_,y_,low(x_,y_)) for x_ in xs]+[(q*x_,y_,low(x_,y_)+.035) for x_ in xs[::-1]] for y_ in ds]
    loft(g,R,lambda f:'body' if f.normal.z<-.5 else 'bay',flip=q>0,cap0=True,cap1=True,sharp=25)
# intakes: the wide body's own skin outboard of the forebody, brought forward to a raked lip
XI=lambda y:curve([(3.7,1.10),(2.4,1.10),(1.0,.80),(.2,.42)],y)[0]
def cowl(y,ins=0):
    """ring at station y, going round: top inner, chine, bottom outer, bottom inner"""
    xi=XI(y)+ins; top=[section(WIDE,y,u) for u in [i/40 for i in range(41)]]; k=[p for p in top if p[0]>xi+.03]; a=max((p for p in top if p[0]<=xi+.03),key=lambda p:p[0]); pts=[(xi,a[1])]+[k[int(i*(len(k)-1)/5)] for i in range(6)]
    W,zc,zt,zb,fw,p=curve(WIDE,y); pts+=[section(WIDE,y,1+i/4) for i in range(1,5)]+[(C(fw,xi,.5),zb-.01),(xi,zb-.012)]
    if ins:
        cx=sum(q[0] for q in pts)/len(pts); cz=(pts[0][1]+zb)/2; pts=[(cx+(x-cx)*(1-ins*3.0),cz+(z-cz)*(1-ins*2.4)) for x,z in pts]
    return pts
def lip(p,y): x,z=p; return y+.62*(z-.06)/.6*.9-.42*(x-1.10)      # top edge forward, outer edge back
for s in(1,-1):
    R=[]
    for i,y in enumerate(yy(3.35,.55,8)): k=max(0,1-i/3); R.append([(s*x,y+(lip((x,z),y)-y)*k,z) for x,z in cowl(y)])
    loft('Body',R,'body',flip=s>0,sharp=32)
    inn=[[(s*x,lip((x,z),3.35)-d,z) for x,z in cowl(3.35,i_)] for d,i_ in((0,0),(.02,.030))]; loft('Body',inn,'lip',flip=s<0,sharp=30)
    dk=[[(s*(x-.0-d*.10),(lip((x,z),3.35)-.02)*(1-min(1,d*2))+(3.3-d*2.2)*min(1,d*2),z) for x,z in cowl(3.35,.030)] for d in(0,.25,.5,1)]; loft('Body',dk,'duct',flip=s<0,sharp=30,cap1=True)
    # tail booms that carry the stabilators
    bx=[]
    for y,xo,xi,zt,zb in((-3.6,1.62,1.2,.10,-.22),(-4.8,1.60,1.2,.14,-.24),(-5.9,1.54,1.24,.13,-.20),(-6.7,1.48,1.32,.07,-.10)): bx.append([(s*xi,y,zt),(s*(xo-.05),y,zt),(s*xo,y,.0),(s*(xo-.05),y,zb),(s*xi,y,zb)])
    loft('Tail',bx,'body',flip=s>0,cap1=True,sharp=25)
# closing plate behind the engines
r=[section(WIDE,-5.9,u,HU(-5.9)) for u in U]; bm=bmesh.new(); bm.faces.new([bm.verts.new((x,-5.9,z)) for x,z in r]+[bm.verts.new((-x,-5.9,z)) for x,z in r[-2:0:-1]]); add('Tail',bm,'black')
# nozzles: flat, two flaps with a pointed edge each
for s in(1,-1):
    X=s*.60; w=.50
    for up in(1,-1):
        zz=[(-5.55,.36),(-6.0,.34),(-6.45,.285)]; o=[[(X-w,y,up*z+.0),(X,y,up*(z+.015)),(X+w,y,up*z)] for y,z in zz]; o.append([(X-w*.94,-6.62,up*.255),(X,-6.98,up*.215),(X+w*.94,-6.62,up*.255)]); i_=[[(x,y,z-up*.045) for x,y,z in q] for q in o]
        ring=[a+b[::-1] for a,b in zip(o,i_)]; loft('Nozzle',ring,'nozzle',flip=(up>0),cap0=True,cap1=True,sharp=20)
    for q in(1,-1): loft('Nozzle',[[(X+q*(w-.0),-5.55,.36),(X+q*w,-6.58,.27),(X+q*w,-6.58,-.27),(X+q*w,-5.55,-.36)],[(X+q*(w-.05),-5.55,.36),(X+q*(w-.05),-6.58,.27),(X+q*(w-.05),-6.58,-.27),(X+q*(w-.05),-5.55,-.36)]],'nozzle',cap0=True,cap1=True,sharp=20)
    box('Nozzle',(X,-5.72,0),(w*2-.06,.02,.60),'burner')
# ---- flying surfaces
def air(f): return 1.05*(1-abs(2*f-.9)**2.2/1.35)*.5 if f<.95 else .06
def surf(g,plan,th,f0,f1,s0,s1,id,at,gap=.012,n=5,m=6,cant=None,dih=0):
    """plan: [(span, yLead, yTrail)]; takes the slice f0..f1 of the chord, s0..s1 of the span"""
    def edge(sp):
        for a,b in zip(plan,plan[1:]):
            if sp<=b[0]+1e-6: t=(sp-a[0])/(b[0]-a[0]); return C(a[1],b[1],t),C(a[2],b[2],t),t
    rings=[]
    for i in range(n+1):
        sp=C(s0,s1,i/n)+(gap if i==0 and s0>plan[0][0] else 0)-(gap if i==n and s1<plan[-1][0] else 0); a,b,_=edge(sp); c=a-b; k=C(1,.45,sp/plan[-1][0]); top=[];bot=[]
        for j in range(m+1):
            f=C(f0,f1,j/m); y=a-c*f-(gap*.5 if j==0 and f0>0 else 0)+(gap*.5 if j==m and f1<1 else 0); h=max(.006,th*k*max(0,air(f))*2) if 0<f<1 else .005; top.append((y,h/2)); bot.append((y,-h/2))
        r=[]
        for y,t in top+bot[::-1]:
            if cant is None: q=math.radians(dih); r.append((at[0]+sp*math.cos(q)-t*math.sin(q),y,at[2]+sp*math.sin(q)+t*math.cos(q)))
            else: q=math.radians(cant); r.append((at[0]+sp*math.sin(q)+t*math.cos(q),y,at[2]+sp*math.cos(q)-t*math.sin(q)))
        rings.append(r)
    loft(g,rings,id,cap0=True,cap1=True,sharp=30)
D=dict(dih=-2)
surf('Wing',WP,.27,.10,.76,0,3.75,'wing',WA,n=8,m=8,**D); surf('Wing',WP,.27,.76,1,0,.55,'wing',WA,n=2,m=3,**D); surf('Wing',WP,.27,.76,1,3.35,3.75,'wing',WA,n=2,m=3,**D); surf('Wing',WP,.27,0,.10,0,.35,'edge',WA,n=2,m=3,**D)
surf('Slat',WP,.27,0,.10,.35,3.75,'edge',WA,n=6,m=3,**D); surf('Flap',WP,.27,.76,1,.55,2.0,'wing',WA,n=3,m=3,**D); surf('Aileron',WP,.27,.76,1,2.0,3.35,'wing',WA,n=3,m=3,**D)
surf('Stab',SP,.13,0,.05,0,2.25,'edge',(1.48,0,-.02),n=5,m=2); surf('Stab',SP,.13,.05,1,0,2.25,'wing',(1.48,0,-.02),gap=0,n=5,m=7)
K=dict(cant=CANT)
surf('Fin',FP,.15,0,.06,0,2.15,'edge',FA,n=4,m=2,gap=0,**K); surf('Fin',FP,.17,.06,.70,0,2.15,'fin',FA,n=4,m=6,**K); surf('Fin',FP,.15,.70,1,1.85,2.15,'fin',FA,n=1,m=3,**K); surf('Rudder',FP,.15,.70,1,.12,1.85,'fin',FA,n=4,m=3,**K)
# ---- canopy: one frameless bubble with a thin rim
def bub(y,k=1,dz=0):
    w,h,_=curve(CP,y); base=section(FORE,y,min(.95,(math.asin(min(1,(w*k/curve(FORE,y)[0])**(curve(FORE,y)[5]/2)))/(math.pi/2))))[1]; return [(w*k*math.cos(a),y,base-.03+dz+(h+.10)*max(0,math.sin(a))**.92) for a in [math.pi*i/16 for i in range(17)]]
loft('Canopy',[bub(y) for y in yy(5.72,1.97,20)],'glass',closed=False,sharp=60,flip=True)
def strip(y0,y1,k,dz,id,n=3,a0=0,a1=16):
    "chunky band over the glass between two stations"
    ys=yy(y0,y1,n); R=[bub(y,k,dz)[a0:a1+1] for y in ys]; r=[bub(y,.985,-.02)[a0:a1+1] for y in ys]; loft('Canopy',[r[0]]+R+[r[-1]],id,closed=False,sharp=30,flip=True)
strip(4.86,4.66,1.035,.030,'frame'); strip(3.02,2.90,1.03,.024,'frame'); strip(2.42,1.95,1.05,.035,'frame',4); strip(5.76,5.44,1.10,.030,'frame',4)
for sg in(1,-1):
    R=[]
    for y in yy(5.76,1.93,24): x,_,z=bub(y)[0]; x+=.0; q=[(x-.055,z-.02),(x-.05,z+.085),(x-.01,z+.105),(x+.05,z+.075),(x+.105,z-.01),(x+.10,z-.10),(x-.05,z-.10)]; R.append([(sg*X_,y,Z_) for X_,Z_ in q])
    loft('Nose',R,'frame',flip=sg>0,cap0=True,cap1=True,sharp=30)
box('Nose',(0,1.90,.655),(.30,.16,.09),'frame',.03)
# ---- raised plates, hatches and vents that follow the skin
def plate(g,tab,y0,y1,u0,u1,t,id,hump=lambda y:0,sides=(1,-1),n=6,m=5,b=.022):
    for sg in sides:
        def pt(y,u,h):
            e=.004; p=section(tab,y,u,hump(y)); q0=section(tab,y,max(0,u-e),hump(y)); q1=section(tab,y,u+e,hump(y)); dx,dz=q1[0]-q0[0],q1[1]-q0[1]; l=math.hypot(dx,dz) or 1; return (sg*(p[0]-dz/l*h),y,p[1]+dx/l*h)
        L=abs(y0-y1); W=max(.05,math.dist(pt(y0,u0,0),pt(y0,u1,0))); fy=b/L; fu=b/W; U_=[0,fu]+[C(fu,1-fu,i/m) for i in range(1,m)]+[1-fu,1]; Y_=[0,fy]+[C(fy,1-fy,i/n) for i in range(1,n)]+[1-fy,1]; R=[]
        for i,a in enumerate(Y_): R.append([pt(C(y0,y1,a),C(u0,u1,c),-.02 if(i in(0,len(Y_)-1) or j in(0,len(U_)-1)) else t) for j,c in enumerate(U_)])
        loft(g,R,id,closed=False,flip=sg>0,sharp=28)
def vent(g,tab,y0,y1,u0,u1,k,hump=lambda y:0):
    plate(g,tab,y0,y1,u0,u1,.020,'dark',hump)
    for i in range(k): a=C(y0,y1,(i+.5)/k); w=abs(y0-y1)/k*.30; plate(g,tab,a+w,a-w,C(u0,u1,.10),C(u0,u1,.90),.045,'frame',hump,n=1,m=3,b=.012)
plate('Nose',FORE,6.62,6.42,0,1,.026,'trim',n=2,m=8); plate('Nose',FORE,6.62,6.42,1,2.99,.026,'trim',n=2,m=8)
plate('Nose',FORE,5.95,5.05,1.15,1.80,.026,'panel'); plate('Nose',FORE,4.55,3.60,1.15,1.80,.026,'panel'); plate('Nose',FORE,6.15,5.95,.15,.60,.02,'panel',n=2)
plate('Nose',FORE,3.45,3.20,1.25,1.7,.03,'dark',n=2)
plate('Body',FORE,1.75,.75,0,.34,.030,'panel'); vent('Body',WIDE,1.35,.45,.68,.88,5)
plate('Body',WIDE,-.10,-1.55,0,.22,.034,'dark',HU); plate('Body',WIDE,-.35,-1.45,.40,.62,.028,'panel',HU); plate('Body',WIDE,-1.95,-3.00,.30,.60,.028,'panel',HU); plate('Body',WIDE,-1.95,-4.10,0,.16,.034,'dark',HU); vent('Body',WIDE,-3.25,-4.05,.36,.60,5,HU)
plate('Tail',WIDE,-4.70,-5.60,.30,.62,.030,'metal',HU); plate('Tail',WIDE,-4.62,-5.75,0,.16,.034,'dark',HU)
# nozzle ribs, wingtip rails, flap track fairings, aerials
for s in(1,-1):
    for up in(1,-1):
        for q in(-.34,-.115,.115,.34): box('Nozzle',(s*.60+q,-6.14,up*.340),(.055,.80,.05),'dark',.014,rot=('X',up*5.5))
        box('Nozzle',(s*.60,-5.70,up*.375),(1.06,.16,.05),'metal',.016)
def onw(sp,f): q=math.radians(-2); a=next((a,b) for a,b in zip(WP,WP[1:]) if sp<=b[0]+1e-6); t=(sp-a[0][0])/(a[1][0]-a[0][0]); y0,y1=C(a[0][1],a[1][1],t),C(a[0][2],a[1][2],t); return Vector((WA[0]+sp*math.cos(q),C(y0,y1,f),WA[2]+sp*math.sin(q)))
for sp in(1.0,1.9,3.0):
    p=onw(sp,.70); r=[(0,.42,.012),(0,.22,.05),(0,-.10,.06),(0,-.48,.016)]; loft('Wing',[[(p.x+w*c,p.y+dy,p.z-.045+w*1.25*d-.02) for c,d in((1,1),(1,-.5),(.5,-1),(-.5,-1),(-1,-.5),(-1,1))] for _,dy,w in r],'panel',cap0=True,cap1=True,sharp=25)
a_,b_=onw(3.72,-.03),onw(3.72,1.03); loft('Wing',[[(a_.x+w*c+.02,C(a_.y,b_.y,t),a_.z+w*d) for c,d in((1,.45),(.45,1),(-.45,1),(-1,.45),(-1,-.45),(-.45,-1),(.45,-1),(1,-.45))] for t,w in((0,.012),(.12,.045),(.88,.05),(1,.018))],'trim',cap0=True,cap1=True,sharp=30)
for y,h,g in((1.15,.20,'Body'),(-1.75,.17,'Body')):
    zt=section(WIDE if y<.5 else FORE,y,0,0)[1]; loft(g,[[(-.022,y+.13,zt-.02),(.022,y+.13,zt-.02),(.022,y-.15,zt-.02),(-.022,y-.15,zt-.02)],[(-.010,y-.04,zt+h),(.010,y-.04,zt+h),(.010,y-.16,zt+h),(-.010,y-.16,zt+h)]],'frame',cap0=True,cap1=True,sharp=20)
for s in(1,-1): x_,z_=section(FORE,6.9,.95); cyl('Nose',(s*(x_-.02),6.75,z_),(s*(x_+.03),7.12,z_+.01),.016,'metal',8)
# ---- faceted sensor window under the nose, small sensors
bm=bmesh.new(); zz=lambda y:section(FORE,y,3)[1]; T=[(0,6.35),(-.17,6.0),(-.15,5.62),(0,5.40),(.15,5.62),(.17,6.0)]; t=[bm.verts.new((x,y,zz(y)+.02)) for x,y in T]; b=[bm.verts.new((x*.62,5.88+(y-5.88)*.62,zz(5.9)-.13)) for x,y in T]
[bm.faces.new((t[i],t[(i+1)%6],b[(i+1)%6],b[i])) for i in range(6)]; bm.faces.new(b); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); add('Nose',bm,'sensor',sharp=5)
for s in(1,-1): box('Tail',(s*.0+.0,-5.96,.0),(.10,.12,.44),'body',.02) if s>0 else None

# ================= landing gear, in metres =================
SC[0]=1
def gear(g,P,W,R,twin,out):
    a,b=Vector(P),Vector(W); d=(b-a); k=a+d*.52
    cyl(g+'Leg',P,k,.052,'steel',14); cyl(g+'Leg',(P[0]-.13,P[1],P[2]),(P[0]+.13,P[1],P[2]),.045,'steel',12); cyl(g+'Leg',k-d.normalized()*.03,k+d.normalized()*.02,.062,'steel',14)
    cyl(g+'Leg',(P[0],P[1]+.30,P[2]+.02),a+d*.42,.026,'steel',10)
    ex=.0 if twin else out*.10; cyl(g+'Axle',k,(W[0]-ex,W[1],W[2]+.05),.034,'chrome',12)
    if twin: cyl(g+'Axle',(W[0]-.10,W[1],W[2]),(W[0]+.10,W[1],W[2]),.026,'steel',10); cyl(g+'Axle',(W[0],W[1],W[2]+.10),(W[0],W[1],W[2]-.01),.036,'steel',12)
    else: cyl(g+'Axle',(W[0]-ex,W[1],W[2]+.08),(W[0]-ex,W[1],W[2]-.02),.040,'steel',12); cyl(g+'Axle',(W[0]-ex*1.2,W[1],W[2]),W,.030,'steel',10)
    for x0 in((-.085,.085) if twin else (0,)):
        w=.045 if twin else .072; X=W[0]+x0; lathe(g+'Tyre',[(-w*.75,R*.60),(-w,R*.78),(-w*.9,R*.93),(-w*.5,R),(w*.5,R),(w*.9,R*.93),(w,R*.78),(w*.75,R*.60)],'tyre',28,at=(X,W[1],W[2]),flip=False)
        for q in(1,-1): lathe(g+'Tyre',[(0,.0),(0,R*.30),(q*.015,R*.34),(q*.03,R*.60)],'hub',20,at=(X+q*w*.4,W[1],W[2]),flip=q<0)
def panel(g,x0,x1,y0,y1,id,off,th,n=6,m=4):
    "curved plate that follows the belly, off below it"
    F=[[(C(x0,x1,j/m),C(y0,y1,i/n),belly(C(x0,x1,j/m),C(y0,y1,i/n))-off) for j in range(m+1)] for i in range(n+1)]; o=1 if (x1-x0)*(y1-y0)>0 else 0
    if th: loft(g,[r+[(x,y,z+th) for x,y,z in r[::-1]] for r in F],id,cap0=True,cap1=True,sharp=25)
    else: loft(g,F,id,closed=False,flip=not o,sharp=25)
for s_,n_ in((1,'R'),(-1,'L')):
    P=(s_*MP[0],MP[1],MP[2]); W=(s_*MW[0],MW[1],MW[2]); g='M'+n_; gear(g,P,W,MR,False,s_)
    panel(g+'Well',s_*.66,s_*1.02,-1.86,-.30,'black',.003,0); panel(g+'Door',s_*.655,s_*1.03,-1.88,-.28,lambda f:'body' if f.normal.z<-.3 else 'bay',.018,.014)
gear('N',NP,NW,NR,True,1); panel('NWell',-.17,.17,2.06,3.42,'black',.003,0)
for s_,n_ in((1,'R'),(-1,'L')): panel('NDoor'+n_,s_*.003,s_*.18,2.05,3.44,lambda f:'body' if f.normal.z<-.3 else 'bay',.018,.014)
cyl('NLeg',(0,NP[1]+.07,-.62),(0,NP[1]+.10,-.62),.055,'steel',16); cyl('LampF',(0,NP[1]+.099,-.62),(0,NP[1]+.104,-.62),.047,'lamp',16)
SC[0]=S

AW={'Slat':(0,6,0),'Flap':(0,-7,0),'Aileron':(0,-9,0),'Rudder':(6,0,0),'Canopy':(0,0,5),'Nozzle':(0,-9,3),'doorR':(5,0,-4),'doorL':(-5,0,-4)}
for i,g_ in enumerate(k for k in OBJ if k[:2] in('ML','MR') or k in('LampF',) or (k[0]=='N' and k not in('Nose','Nozzle'))): AW[g_]=(-8-2*(i%4),12+4*(i//4),0)
AW['Stab']=(8,0,0); AW['Fin']=(6,0,3)
if len(sys.argv)>1 and sys.argv[-1]=='quick':
    for g_,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]
        if len(l)>1: bpy.ops.object.join()
        l[0].name=g_
    print('KITQ',{o.name:len(o.data.polygons) for o in bpy.data.objects},sum(len(o.data.polygons) for o in bpy.data.objects)); bpy.ops.wm.save_as_mainfile(filepath=H+'/quick.blend'); sys.exit()
MINI=sys.argv[-1]=='mini'
finish('fighter_p' if MINI else 'fighter',1024 if MINI else 2048,H,samples=4 if MINI else 12,ao=.35,bevel=.010,away=AW,island=.0022,scale={'NLeg':1.6,'NAxle':1.6,'NTyre':1.5,'MRLeg':1.4,'MLLeg':1.4,'MRWell':.3,'MLWell':.3,'NWell':.3})
