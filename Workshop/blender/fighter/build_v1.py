"""Stealth trapezoid-wing multirole fighter (option 5). Nose +y, top +z. Written in design units, stored times S. Right side only for wings, tails and fins; the left is a mirror."""
import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..'); import kit; from kit import *
S=.78; _a=kit.add
def add(g,bm,id,sharp=35,xf=None): return _a(g,bm,id,sharp,Matrix.Scale(S,4)@(xf or Matrix()))
kit.add=add; start(); C=lambda a,b,t:a+(b-a)*t
def curve(tab,y):
    """smooth table: [(y,values...)], y falling"""
    if y>=tab[0][0]: return tab[0][1:]
    if y<=tab[-1][0]: return tab[-1][1:]
    i=next(k for k in range(len(tab)-1) if tab[k+1][0]<=y); p=[tab[max(0,min(len(tab)-1,i+k))] for k in(-1,0,1,2)]; h=p[1][0]-p[2][0]; t=(p[1][0]-y)/h; out=[]
    for c in range(1,len(tab[0])):
        m1=0 if p[0][0]==p[1][0] else (p[2][c]-p[0][c])/(p[0][0]-p[2][0])*h; m2=0 if p[2][0]==p[3][0] else (p[3][c]-p[1][c])/(p[1][0]-p[3][0])*h; d=p[2][c]-p[1][c]
        if d*m1<=0: m1=0
        if d*m2<=0: m2=0
        m1=math.copysign(min(abs(m1),3*abs(d)),d) if d else 0; m2=math.copysign(min(abs(m2),3*abs(d)),d) if d else 0
        out.append((2*t**3-3*t*t+1)*p[1][c]+(t**3-2*t*t+t)*m1+(-2*t**3+3*t*t)*p[2][c]+(t**3-t*t)*m2)
    return out
#        y    halfW  zChine top   bottom flatW  power
FORE=[(8.0,.012,-.10,-.09,-.11,.006,1.5),(7.4,.20,-.085,.075,-.20,.10,1.6),(6.5,.44,-.06,.24,-.29,.20,1.7),(5.4,.68,-.03,.40,-.39,.30,1.75),(4.2,.88,0,.53,-.49,.40,1.8),(3.0,1.00,.03,.60,-.56,.50,1.9),(1.5,1.05,.04,.62,-.60,.55,2.0),(-.4,1.05,.04,.60,-.6,.55,2.0)]
WIDE=[(3.7,1.50,.06,.30,-.56,1.12,2.3),(2.4,1.60,.05,.42,-.60,1.16,2.3),(1.0,1.70,.04,.55,-.62,1.18,2.3),(-.8,1.74,.03,.60,-.62,1.15,2.3),(-2.8,1.70,.02,.54,-.58,1.08,2.4),(-4.6,1.52,.01,.44,-.50,1.0,2.6),(-5.9,1.36,0,.35,-.40,.95,2.9)]
def section(tab,y,u,hump=0):
    """u: 0 top middle, 1 chine, 2 bottom corner, 3 bottom middle (right half)"""
    W,zc,zt,zb,fw,p=curve(tab,y)
    if u<=1: a=u*math.pi/2; x=W*math.sin(a)**(2/p) if a>0 else 0; z=zc+(zt-zc)*max(0,math.cos(a))**(2/p*1.05); z+=hump*math.exp(-((x-.62)/.36)**2)*min(1,(1-u)*4)
    elif u<=2: t=u-1; x=C(W,fw,t)-.035*math.sin(t*math.pi); z=C(zc,zb,t)-.03*math.sin(t*math.pi)
    else: t=u-2; x=fw*(1-t); z=zb-.035*(1-(1-t)**2)
    return x,z
U=[i/11 for i in range(12)]+[1+i/5 for i in range(1,6)]+[2+i/4 for i in range(1,5)]
def body(g,tab,ys,id,hump=lambda y:0,**k):
    rings=[]
    for y in ys:
        r=[section(tab,y,u,hump(y)) for u in U]; rings.append([(x,y,z) for x,z in r]+[(-x,y,z) for x,z in r[-2:0:-1]])
    loft(g,rings,id,flip=True,**k)
yy=lambda a,b,n:[C(a,b,i/n) for i in range(n+1)]
col=lambda f:'body'
body('Nose',FORE,yy(8.0,6.5,8),'radome',cap0=True,sharp=32); body('Nose',FORE,yy(6.5,2.6,15),'body',cap1=True,sharp=32); body('Body',FORE,yy(2.6,.2,8),'body',sharp=32)
HU=lambda y:.17*max(0,min(1,(-y-.6)/3.2)); body('Body',WIDE,yy(.2,-2.8,12),'body',HU,cap0=False,sharp=32); body('Tail',WIDE,yy(-2.8,-5.9,12),'body',HU,sharp=32)
# intakes: the wide body's own skin outboard of the forebody, brought forward to a raked lip
XI=lambda y:curve([(3.7,1.10),(2.4,1.10),(1.0,1.02),(.2,.80)],y)[0]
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
    for i,y in enumerate(yy(3.35,.2,9)): k=max(0,1-i/3); R.append([(s*x,y+(lip((x,z),y)-y)*k,z) for x,z in cowl(y)])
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
WP=[(0,2.55,-3.75),(.25,2.20,-3.72),(3.75,-1.35,-2.72)]; WA=(1.45,0,.02); D=dict(dih=-2)
surf('Wing',WP,.23,.10,.76,0,3.75,'wing',WA,n=8,m=8,**D); surf('Wing',WP,.23,.76,1,0,.55,'wing',WA,n=2,m=3,**D); surf('Wing',WP,.23,.76,1,3.35,3.75,'wing',WA,n=2,m=3,**D); surf('Wing',WP,.23,0,.10,0,.35,'edge',WA,n=2,m=3,**D)
surf('Slat',WP,.23,0,.10,.35,3.75,'edge',WA,n=6,m=3,**D); surf('Flap',WP,.23,.76,1,.55,2.0,'wing',WA,n=3,m=3,**D); surf('Aileron',WP,.23,.76,1,2.0,3.35,'wing',WA,n=3,m=3,**D)
SP=[(0,-3.75,-6.55),(.30,-4.05,-6.72),(2.25,-5.70,-6.95)]; surf('Stab',SP,.13,0,.05,0,2.25,'edge',(1.48,0,-.02),n=5,m=2); surf('Stab',SP,.13,.05,1,0,2.25,'wing',(1.48,0,-.02),gap=0,n=5,m=7)
FP=[(0,-2.35,-5.05),(2.15,-4.25,-5.55)]; FA=(1.18,0,.30); K=dict(cant=27)
surf('Fin',FP,.15,0,.06,0,2.15,'edge',FA,n=4,m=2,gap=0,**K); surf('Fin',FP,.15,.06,.70,0,2.15,'fin',FA,n=4,m=6,**K); surf('Fin',FP,.15,.70,1,1.85,2.15,'fin',FA,n=1,m=3,**K); surf('Rudder',FP,.15,.70,1,.12,1.85,'fin',FA,n=4,m=3,**K)
# ---- canopy: one frameless bubble with a thin rim
CP=[(5.75,.05,.02,2.0),(5.3,.27,.17,2.0),(4.7,.40,.36,2.0),(4.1,.45,.47,2.0),(3.5,.44,.46,2.0),(2.9,.37,.36,2.0),(2.35,.26,.21,2.0),(1.95,.12,.07,2.0)]
def bub(y,k=1,dz=0):
    w,h,_=curve(CP,y); base=section(FORE,y,min(.95,(math.asin(min(1,(w*k/curve(FORE,y)[0])**(curve(FORE,y)[5]/2)))/(math.pi/2))))[1]; return [(w*k*math.cos(a),y,base-.03+dz+(h+.10)*max(0,math.sin(a))**.92) for a in [math.pi*i/16 for i in range(17)]]
loft('Canopy',[bub(y) for y in yy(5.72,1.97,20)],'glass',closed=False,sharp=60,flip=True)
for a,b in((0,1),(16,15)):
    q=[bub(y,1.0) for y in yy(5.72,1.97,20)]; sg=1 if a==0 else -1; loft('Nose',[[(r[a][0]+sg*.045,r[a][1],r[a][2]-.03),(r[a][0]+sg*.035,r[a][1],r[a][2]+.035),(r[a][0]-sg*.02,r[a][1],r[a][2]+.045)] for r in q],'rim',closed=False,flip=sg<0)
box('Nose',(0,1.95,.655),(.20,.10,.05),'rim',.02)
# ---- faceted sensor window under the nose, small sensors
bm=bmesh.new(); zz=lambda y:section(FORE,y,3)[1]; T=[(0,6.35),(-.17,6.0),(-.15,5.62),(0,5.40),(.15,5.62),(.17,6.0)]; t=[bm.verts.new((x,y,zz(y)+.02)) for x,y in T]; b=[bm.verts.new((x*.62,5.88+(y-5.88)*.62,zz(5.9)-.13)) for x,y in T]
[bm.faces.new((t[i],t[(i+1)%6],b[(i+1)%6],b[i])) for i in range(6)]; bm.faces.new(b); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); add('Nose',bm,'sensor',sharp=5)
for s in(1,-1): box('Tail',(s*.0+.0,-5.96,.0),(.10,.12,.44),'body',.02) if s>0 else None
finish('fighter',4096,H,samples=14,ao=.35,bevel=.010,away={'Slat':(0,6,0),'Flap':(0,-7,0),'Aileron':(0,-9,0),'Rudder':(6,0,0),'Canopy':(0,0,5),'Nozzle':(0,-9,3)})
