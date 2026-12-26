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
for x_ in(-.56,-.19,.19,.56): [box('Body',(x_,-1.9+d,BZ-.004),(.075,.075,.02),'rail',.004) for d in(.62,-.62)]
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
def surf(g,plan,th,f0,f1,s0,s1,id,at,gap=.022,n=5,m=6,cant=None,dih=0):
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
surf('Wing',WP,.31,.10,.76,0,3.75,'wing',WA,n=8,m=8,**D); surf('Wing',WP,.31,.76,1,0,.55,'wing',WA,n=2,m=3,**D); surf('Wing',WP,.31,.76,1,3.35,3.75,'wing',WA,n=2,m=3,**D); surf('Wing',WP,.31,0,.10,0,.35,'edge',WA,n=2,m=3,**D)
surf('Slat',WP,.31,0,.10,.35,3.75,'edge',WA,n=6,m=3,**D); surf('Flap',WP,.31,.76,1,.55,2.0,'wing',WA,n=3,m=3,**D); surf('Aileron',WP,.31,.76,1,2.0,3.35,'wing',WA,n=3,m=3,**D)
surf('Stab',SP,.13,0,.05,0,2.25,'edge',(1.48,0,-.02),n=5,m=2); surf('Stab',SP,.13,.05,1,0,2.25,'wing',(1.48,0,-.02),gap=0,n=5,m=7)
K=dict(cant=CANT)
surf('Fin',FP,.15,0,.06,0,2.15,'edge',FA,n=4,m=2,gap=0,**K); surf('Fin',FP,.17,.06,.70,0,2.15,'fin',FA,n=4,m=6,**K); surf('Fin',FP,.15,.70,1,1.85,2.15,'fin',FA,n=1,m=3,**K); surf('Rudder',FP,.15,.70,1,.12,1.85,'fin',FA,n=4,m=3,**K)
# ---- canopy: one frameless bubble with a thin rim
def bub(y,k=1,dz=0):
    Y0,Y1=4.35,5.98; t=max(0,min(1,(y-Y0)/(Y1-Y0))); w,h=curve(CP,min(y,Y0))[:2]; r=max(.012,(1-t**2)**.62) if t else 1; w*=r; h=(h+.10)*max(.02,(1-t**1.5)); F=curve(FORE,y)
    base=section(FORE,y,min(.95,(math.asin(min(1,(w*k/F[0])**(F[5]/2)))/(math.pi/2))))[1]; return [(w*k*math.cos(a),y,base-.03+dz+h*max(0,math.sin(a))**.92) for a in [math.pi*i/16 for i in range(17)]]
    w,h,_=curve(CP,y); base=section(FORE,y,min(.95,(math.asin(min(1,(w*k/curve(FORE,y)[0])**(curve(FORE,y)[5]/2)))/(math.pi/2))))[1]; return [(w*k*math.cos(a),y,base-.03+dz+(h+.10)*max(0,math.sin(a))**.92) for a in [math.pi*i/16 for i in range(17)]]
loft('Canopy',[bub(y) for y in [5.98,5.95,5.89,5.80,5.68]+yy(5.55,1.97,20)],'glass',closed=False,sharp=60)
def strip(y0,y1,k,dz,id,n=3,a0=0,a1=16):
    "chunky band over the glass between two stations"
    ys=yy(y0,y1,n); R=[bub(y,k,dz)[a0:a1+1] for y in ys]; r=[bub(y,.985,-.02)[a0:a1+1] for y in ys]; loft('Canopy',[r[0]]+R+[r[-1]],id,closed=False,sharp=30)
strip(4.74,4.64,1.018,.016,'frame'); strip(2.30,1.95,1.03,.022,'frame',4)
for sg in(1,-1):
    R=[]
    for y in [5.98,5.95,5.89,5.80,5.68]+yy(5.55,1.93,24): x,_,z=bub(y)[0]; x+=.0; o_=max(.38,min(1,x/.22)); q=[(x-.04*o_,z-.02),(x-.03*o_,z+.035*o_+.004),(x-.004,z+.042*o_+.004),(x+.028*o_,z+.030*o_),(x+.052*o_,z-.01),(x+.048*o_,z-.07),(x-.04*o_,z-.07)]; R.append([(sg*X_,y,Z_) for X_,Z_ in q])
    loft('Nose',R,'frame',flip=sg>0,cap0=True,cap1=True,sharp=30)

# ---- raised plates, hatches and vents that follow the skin
def plate(g,tab,y0,y1,u0,u1,t,id,hump=lambda y:0,sides=(1,-1),n=6,m=8,b=.018,teeth=2,amp=.13):
    saw=lambda c:amp*(1-abs(((c*teeth)%1)*2-1)) if 0<c<1 else 0
    for sg in sides:
        def pt(y,u,h):
            e=.004; p=section(tab,y,u,hump(y)); q0=section(tab,y,max(0,u-e),hump(y)); q1=section(tab,y,u+e,hump(y)); dx,dz=q1[0]-q0[0],q1[1]-q0[1]; l=math.hypot(dx,dz) or 1; return (sg*(p[0]-dz/l*h),y,p[1]+dx/l*h)
        L=abs(y0-y1); W=max(.05,math.dist(pt(y0,u0,0),pt(y0,u1,0))); fy=b/L; fu=b/W; U_=[0,fu]+[i/m for i in range(1,m)]+[1-fu,1]; Y_=[0,fy]+[C(fy,1-fy,i/n) for i in range(1,n)]+[1-fy,1]; R=[]
        for i,a in enumerate(Y_): R.append([pt(C(y0,y1,a)+saw(c),C(u0,u1,c),-.012 if(i in(0,len(Y_)-1) or j in(0,len(U_)-1)) else t) for j,c in enumerate(U_)])
        loft(g,R,id,closed=False,flip=sg>0,sharp=28)
def vent(g,tab,y0,y1,u0,u1,k,hump=lambda y:0):
    plate(g,tab,y0,y1,u0,u1,.020,'dark',hump)
    for i in range(k): a=C(y0,y1,(i+.5)/k); w=abs(y0-y1)/k*.30; plate(g,tab,a+w,a-w,C(u0,u1,.10),C(u0,u1,.90),.045,'frame',hump,n=1,m=3,b=.012)
loft('Canopy',[bub(1.955,1.03,.022),bub(1.70,.45,-.12)],'frame',closed=False,sharp=30)
# ---- faceted sensor window under the nose, small sensors
bm=bmesh.new(); zz=lambda y:section(FORE,y,3)[1]; T=[(0,6.35),(-.17,6.0),(-.15,5.62),(0,5.40),(.15,5.62),(.17,6.0)]; t=[bm.verts.new((x,y,zz(y)+.02)) for x,y in T]; b=[bm.verts.new((x*.62,5.88+(y-5.88)*.62,zz(5.9)-.13)) for x,y in T]
[bm.faces.new((t[i],t[(i+1)%6],b[(i+1)%6],b[i])) for i in range(6)]; bm.faces.new(b); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); add('Nose',bm,'sensor',sharp=5)
for s in(1,-1): box('Tail',(s*.0+.0,-5.96,.0),(.10,.12,.44),'body',.02) if s>0 else None

# ---- v7 detail: raised access plates, vents, fairings, probes, lights
P_=dict(t=.010,b=.016,teeth=1,amp=.12)
plate('Body',WIDE,-.25,-1.75,.26,.60,id='panel',hump=HU,**P_); plate('Tail',WIDE,-4.60,-5.55,.24,.60,id='panel',hump=HU,**P_)
vent('Body',WIDE,-2.05,-2.75,.34,.54,6,HU); vent('Body',FORE,.35,-.35,.36,.52,5)
plate('Nose',FORE,4.6,3.5,1.25,1.75,id='panel',**P_)
# spine behind the canopy, low and tapered; the refuelling port sits on it
sz=lambda y:section(FORE,y,0)[1] if y>-1.6 else max(section(FORE,y,0)[1],section(WIDE,y,0,HU(y))[1])
R=[]
for y,w_,h_ in((1.66,.02,.0),(1.35,.16,.035),(.9,.20,.05),(-.2,.20,.055),(-1.2,.17,.05),(-1.9,.10,.03),(-2.3,.02,.0)): zz_=sz(y); R.append([(-w_*1.5,y,zz_-.05),(-w_,y,zz_+h_),(w_,y,zz_+h_),(w_*1.5,y,zz_-.05)])
loft('Body',R,'body',closed=False,flip=True,sharp=25)
def blade(g,x,y,z,h,c,id='panel',down=False,t=.03):
    q=-1 if down else 1; loft(g,[[(x-t*k*.5,y+o_,z_),(x,y+c*k*.5+o_,z_),(x+t*k*.5,y+o_,z_),(x,y-c*k*.5+o_,z_)] for k,o_,z_ in((1,0,z-q*.03),(.62,-c*.28,z+q*h))],id,cap0=True,cap1=True,sharp=20)
blade('Body',0,-.75,sz(-.75)+.05,.17,.34); blade('Nose',0,4.55,section(FORE,4.55,3)[1],.14,.30,down=True); blade('Body',.30,1.75,section(FORE,1.75,2.9)[1],.10,.22,down=True)
cyl('Nose',(0,7.92,-.10),(0,8.45,-.10),.016,'metal',10); cyl('Nose',(0,8.40,-.10),(0,8.72,-.10),.008,'metal',8)
for q in(1,-1):
    X_,Z_=section(FORE,6.75,.86); cyl('Nose',(q*(X_-.02),6.75,Z_),(q*(X_+.10),6.79,Z_),.012,'metal',8); box('Nose',(q*(section(FORE,5.35,1)[0]+.0),5.35,section(FORE,5.35,1)[1]),(.05,.20,.05),'sensor',.012)
# hinge fairings under the wing
def wz(sp): return WA[2]+sp*math.tan(math.radians(-2))
for sp in(.75,1.85,3.15):
    a,b=[C(p0,p1,(sp-.25)/3.5) for p0,p1 in((2.2,-1.35),(-3.72,-2.72))]; c_=a-b; k=C(1,.5,sp/3.75); y0,y1=a-c_*.50,a-c_*.97; R=[]
    for t in(0,.12,.35,.65,.88,1): r_=max(.06,math.sin(math.pi*min(1,t*.8+.12))**.6)*k; y=C(y0,y1,t); R.append([(WA[0]+sp+x_*.055*r_,y,wz(sp)-.02-z_*.17*r_) for x_,z_ in((-1,0),(-.9,.55),(-.4,1),(.4,1),(.9,.55),(1,0))])
    loft('Wing',R,'panel',cap0=True,cap1=True,sharp=35)
# wing tip and fin lights, formation strips
def onw(sp,f,up): 
    a,b=[C(p0,p1,(sp-.25)/3.5) for p0,p1 in((2.2,-1.35),(-3.72,-2.72))]; return (WA[0]+sp,a-(a-b)*f,wz(sp)+up)
c0=onw(3.72,.12,0); box('Wing',c0,(.09,.22,.05),'lamp',.015)
box('Wing',onw(3.42,.45,.042),(.10,.44,.016),'strip',.006)
for q in(1,-1): X_,Z_=section(FORE,3.05,.93); box('Nose',(q*(X_-.0),3.05,Z_),(.05,.46,.075),'strip',.01)
# petals on the flat nozzles and a deeper heat shield between them
for s in(1,-1):
    for up in(1,-1):
        for x_ in(-.33,-.11,.11,.33): box('Nozzle',(s*.60+x_,-6.02,up*.352),(.030,.80,.022),'burner',.005,rot=('X',up*4.5))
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
        w=.045 if twin else .072; X=W[0]+x0; lathe(g+'Tyre',[(-w*.75,R*.60),(-w,R*.78),(-w*.9,R*.93),(-w*.5,R),(w*.5,R),(w*.9,R*.93),(w,R*.78),(w*.75,R*.60)],'tyre',28,at=(X,W[1],W[2]),flip=True)
        for q in(1,-1): lathe(g+'Tyre',[(0,.0),(0,R*.30),(q*w*.17,R*.34),(q*w*.34,R*.61)],'hub',20,at=(X+q*w*.4,W[1],W[2]),flip=q<0)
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
# ================= bay rail at the first station, in metres: beam, launch lugs, pistons that hide in the roof
rx,ry=RAILS[0]; ZR=BZ*S; loft('RailBeam',[[(rx+a,y,ZR-z_) for a,z_ in((-.024,.068),(.024,.068),(.034,.054),(.034,.030),(.020,.021),(-.020,.021),(-.034,.030),(-.034,.054))] for y in(ry-RLEN/2,ry-RLEN/2+.05,ry+RLEN/2-.05,ry+RLEN/2)],'rail',cap0=True,cap1=True,sharp=20,flip=False)
[box('RailBeam',(rx+s*.031,ry,ZR-.042),(.010,RLEN*.86,.012),'metal',.002) for s in(1,-1)]
for d in(.32,-.32): box('RailLug',(rx,ry+d,ZR-.068),(.082,.11,.022),'metal',.005); [box('RailLug',(rx+s*.036,ry+d,ZR-.078),(.012,.05,.022),'orange',.003) for s in(1,-1)]
for d in(.48,-.48): cyl('RailPost',(rx,ry+d,ZR-.024),(rx,ry+d,ZR-.024+RDROP+.02),.013,'chrome',14); cyl('RailPost',(rx,ry+d,ZR-.028),(rx,ry+d,ZR-.006),.024,'steel',14)
# ================= flush tanker port: a rectangle cut out of the spine and the skin under it
py=PORT[1]; hw,hl=PHW-.004,PHL-.004; RX=[PHW/S,-PHW/S]; RY_=[(py+PHL)/S,(py-PHL)/S]
for o_ in OBJ['Body']:
    bm=bmesh.new(); bm.from_mesh(o_.data); k=1/S
    near=lambda f:f.calc_center_median().z*k>.35 and any(abs(v.co.x)*k<PHW/S+.4 for v in f.verts) and min(v.co.y for v in f.verts)*k<RY_[0] and max(v.co.y for v in f.verts)*k>RY_[1]
    if not any(near(f) for f in bm.faces): bm.free(); continue
    for co,no in(((PHW,0,0),(1,0,0)),((-PHW,0,0),(1,0,0)),((0,py+PHL,0),(0,1,0)),((0,py-PHL,0),(0,1,0))):
        F=[f for f in bm.faces if near(f)]; g=set(F)|{e for f in F for e in f.edges}|{v for f in F for v in f.verts}; bmesh.ops.bisect_plane(bm,geom=list(g),dist=1e-6,plane_co=co,plane_no=no)
    D_=[f for f in bm.faces if f.calc_center_median().z*k>.35 and abs(f.calc_center_median().x)<PHW and abs(f.calc_center_median().y-py)<PHL]; print('port cut',o_.name,len(D_)); bmesh.ops.delete(bm,geom=D_,context='FACES'); bm.to_mesh(o_.data); bm.free()
tz=lambda y:PTOP(y)
def pbox(y0,y1,d0,d1,x0,x1,id): loft('Port',[[(x0,y,tz(y)-d1),(x1,y,tz(y)-d1),(x1,y,tz(y)-d0),(x0,y,tz(y)-d0)] for y in(y0,y1)],id,cap0=True,cap1=True)
[pbox(py-hl-.01,py+hl+.01,-.004,.17,s*hw-.012,s*hw+.012,'portrim') for s in(1,-1)]; pbox(py-hl-.01,py-hl+.03,-.004,.17,-hw,hw,'portrim'); pbox(py+hl-.012,py+hl+.01,-.004,.17,-hw,hw,'portrim'); pbox(py-hl,py+hl,.17,.19,-hw,hw,'portin'); pbox(py-hl+.03,py-.17,.05,.17,-hw+.012,hw-.012,'portin')
a=Vector((0,py-.225,tz(py-.225)-.05)); cyl('Port',tuple(a+Vector((0,0,-.05))),tuple(a+Vector((0,.012,.020))),.078,'yellow',28); cyl('Port',tuple(a),tuple(a+Vector((0,.014,.026))),.058,'black',24)
[pbox(py-.13,py+hl-.05,.06,.075,s*(hw-.026)-.009,s*(hw-.026)+.009,'lamp') for s in(1,-1)]
yd0,yd1=py-.155,py+hl-.016; x=hw-.016; loft('PortDoor',[[(-x,y,tz(y)-.020),(x,y,tz(y)-.020),(x,y,tz(y)+.001),(-x,y,tz(y)+.001)] for y in(yd0,yd1)],'portdoor',cap0=True,cap1=True)
yd0-=.004; loft('PortLid',[[(-x,y,tz(y)-.018),(x,y,tz(y)-.018),(x,y,tz(y)+.001),(-x,y,tz(y)+.001)] for y in(py-hl+.034,yd0)],'panel',cap0=True,cap1=True)
SC[0]=S

AW={'Slat':(0,6,0),'Flap':(0,-7,0),'Aileron':(0,-9,0),'Rudder':(6,0,0),'Canopy':(0,0,5),'Nozzle':(0,-9,3),'doorR':(5,0,-4),'doorL':(-5,0,-4)}
for i,g_ in enumerate(k for k in OBJ if k[:2] in('ML','MR') or k in('LampF',) or (k[0]=='N' and k not in('Nose','Nozzle'))): AW[g_]=(-8-2*(i%4),12+4*(i//4),0)
AW.update({'RailBeam':(12,0,0),'RailLug':(12,3,0),'RailPost':(12,6,0),'Port':(-12,-6,0),'PortDoor':(-12,-8,0),'PortLid':(-12,-10,0)}); AW['Stab']=(8,0,0); AW['Fin']=(6,0,3)
if len(sys.argv)>1 and sys.argv[-1]=='quick':
    for g_,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]
        if len(l)>1: bpy.ops.object.join()
        l[0].name=g_
    print('KITQ',{o.name:len(o.data.polygons) for o in bpy.data.objects},sum(len(o.data.polygons) for o in bpy.data.objects)); bpy.ops.wm.save_as_mainfile(filepath=H+'/quick.blend'); sys.exit()
MINI=sys.argv[-1]=='mini'
finish('kestrel_p' if MINI else 'kestrel1',1024 if MINI else 4096,H,samples=4 if MINI else 8,ao=.35,soft=1 if MINI else 2,bevel=.010,away=AW,island=.0022,scale={'Port':1.5,'PortDoor':1.5,'RailBeam':1.2,'RailLug':1.2,'NLeg':1.6,'NAxle':1.6,'NTyre':1.5,'MRLeg':1.4,'MLLeg':1.4,'MRWell':.3,'MLWell':.3,'NWell':.3})
