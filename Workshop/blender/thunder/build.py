"""Model of the Thunderhead. Right wing only; the left is a mirror."""
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from kit import *; from shape import *; import kit
start(); C=lambda a,b,t:a+(b-a)*t; W=sys.argv[-1]; xs=lambda a,b,n:[a+(b-a)*i/n for i in range(n+1)]
def face(bm,p,want):
    f=bm.faces.new([bm.verts.new(q) for q in p]); f.normal_update()
    if f.normal.dot(Vector(want))<0: f.normal_flip()

def plate(g,P,fn,t,id,b=.02,n=6,m=6,s=1,sharp=28):
    """P(u,v)->x,y ; raised t over the skin fn, edges sunk."""
    U=[0,b]+[C(b,1-b,i/n) for i in range(1,n)]+[1-b,1]; V=[0,b]+[C(b,1-b,i/m) for i in range(1,m)]+[1-b,1]; sg=1 if fn is up else -1; R=[]
    for i,u in enumerate(U):
        r=[]
        for j,v in enumerate(V): x,y=P(u,v); e=i in(0,len(U)-1) or j in(0,len(V)-1); r.append((s*x,y,fn(x,y)+sg*(-.012 if e else t+.004)))
        R.append(r)
    a,b_,c=Vector(R[2][2]),Vector(R[3][2]),Vector(R[2][3]); up_=(c-a).cross(b_-a).z*sg>0; return loft(g,R,id,closed=False,flip=not up_,sharp=sharp)
quad=lambda A,B,Cc,D:(lambda u,v:tuple((1-u)*((1-v)*A[k]+v*B[k])+u*((1-v)*D[k]+v*Cc[k]) for k in(0,1)))
hexy=lambda x0,x1,y0,y1,amp:(lambda u,v:(C(x0,x1,u),C(y0+amp*(1-abs(2*u-1)),y1+amp*(1-abs(2*u-1)),v)))        # arrow-shaped hatch
def gear(g,P,Wh,R,K):
    a,b=Vector(P),Vector(Wh); d=b-a; k=a+d*.50
    cyl(g+'Leg',P,k,.085*K,'steel',16); cyl(g+'Leg',(P[0]-.24*K,P[1],P[2]),(P[0]+.24*K,P[1],P[2]),.065*K,'steel',14); cyl(g+'Leg',k-d.normalized()*.05,k+d.normalized()*.03,.10*K,'steel',16); cyl(g+'Leg',(P[0],P[1]+.55*K,P[2]+.02),a+d*.42,.040*K,'steel',12); cyl(g+'Leg',(P[0]+.10*K,P[1]-.02,P[2]),k+Vector((.10*K,-.02,.03)),.016*K,'orange',8)
    [box(g+'Leg',(P[0],P[1]-.09*K,P[2]+d.z*q),(.13*K,.05*K,.07*K),'metal',.01) for q in(.2,.38)]
    cyl(g+'Axle',k,(Wh[0],Wh[1],Wh[2]+.05),.058*K,'chrome',14); cyl(g+'Axle',(Wh[0],Wh[1],Wh[2]+.12),(Wh[0],Wh[1],Wh[2]-.03),.075*K,'steel',14); cyl(g+'Axle',(Wh[0]-.20*K,Wh[1],Wh[2]),(Wh[0]+.20*K,Wh[1],Wh[2]),.045*K,'steel',12); [box(g+'Axle',(Wh[0],Wh[1]-.12*K,Wh[2]+.12+.10*K*q),(.05,.10*K,.05),'steel',.01) for q in(0,1)]
    for x0 in(-.17*K,.17*K):
        w=.085*K; X=Wh[0]+x0; lathe(g+'Tyre',[(-w*.75,R*.60),(-w,R*.78),(-w*.9,R*.93),(-w*.5,R),(w*.5,R),(w*.9,R*.93),(w,R*.78),(w*.75,R*.60)],'tyre',30,at=(X,Wh[1],Wh[2]),flip=True)
        for q in(1,-1): lathe(g+'Tyre',[(0,.0),(0,R*.28),(q*w*.20,R*.33),(q*w*.40,R*.61)],'hub',22,at=(X+q*w*.38,Wh[1],Wh[2]),flip=q<0); [cyl(g+'Tyre',(X+q*w*.40,Wh[1]+R*.44*math.cos(a),Wh[2]+R*.44*math.sin(a)),(X+q*w*.62,Wh[1]+R*.44*math.cos(a),Wh[2]+R*.44*math.sin(a)),.018*K,'metal',6) for a in[math.pi/3*i for i in range(6)]]
def flat(g,x0,x1,y0,y1,id,off,th,n=8,m=4,fn=None):
    fn=fn or lo; F=[[(C(x0,x1,j/m),C(y0,y1,i/n),fn(C(x0,x1,j/m),C(y0,y1,i/n))-off) for j in range(m+1)] for i in range(n+1)]
    if th: loft(g,[r+[(x,y,z+th) for x,y,z in r[::-1]] for r in F],id,cap0=True,cap1=True,sharp=25)
    else: loft(g,F,id,closed=False,flip=(x1-x0)*(y1-y0)<0,sharp=25)

U=[i/12 for i in range(13)]+[1+i/5 for i in range(1,6)]+[2.35,2.6,2.8,3]; NU=len(U)-1
_lathe=lathe
def lathe(g,prof,id,n=32,axis='X',at=(0,0,0),sharp=35,flip=False,out=None):
    if out is None: return _lathe(g,prof,id,n,axis=axis,at=at,sharp=sharp,flip=flip)
    o=_lathe(g,prof,id,n,axis=axis,at=at,sharp=sharp,flip=False); k={'X':0,'Y':1,'Z':2}[axis]; A=Vector(at); t=0
    for f in o.data.polygons:
        c=f.center-A; c[k]=0; t+=f.normal.dot(c)*f.area
    if (t<0)==out: o.data.flip_normals()
    return o
def body(ys,id,skip=None,**k):
    R=[]
    for y in ys: r=[sec(y,u) for u in U]; R.append([(x,y,z) for x,z in r]+[(-x,y,z) for x,z in r[-2:0:-1]])
    loft('Body',R,id,flip=True,skip=skip,sharp=32,**k)
body(xs(14.7,13.4,6),'radome',cap0=True); YB=xs(13.4,8,16)+xs(8,BY0,8)[1:]+xs(BY0,BY1,12)[1:]+xs(BY1,-16.6,26)[1:]
def hole(i,j): u=max(j if j<=NU else 2*NU-j,(j+1) if j+1<=NU else 2*NU-(j+1)); return YB[i]<=BY0+1e-6 and YB[i+1]>=BY1-1e-6 and u>18
body(YB,lambda f:'under' if f.normal.z<-.55 else 'body',hole,cap1=True)
bm=bmesh.new(); bys=xs(BY0,BY1,12)
for a,b in zip(bys,bys[1:]):
    for q in(1,-1): face(bm,[(q*BX,a,lo(BX,a)),(q*BX,b,lo(BX,b)),(q*BX,b,BZ),(q*BX,a,BZ)],(-q,0,0))
    face(bm,[(-BX,a,BZ),(BX,a,BZ),(BX,b,BZ),(-BX,b,BZ)],(0,0,-1))
for y,d in((BY0,-1),(BY1,1)): face(bm,[(-BX,y,BZ),(BX,y,BZ),(BX,y,lo(BX,y)),(0,y,lo(0,y)),(-BX,y,lo(BX,y))],(0,d,0))
add('Body',bm,'bay',sharp=20)
for y in xs(BY0-.4,BY1+.4,8): box('Body',(0,y,BZ-.03),(BX*2,.09,.06),'bayrib',.01); [box('Body',(q*(BX-.025),y,-.45),(.05,.09,1.2),'bayrib',.01) for q in(1,-1)]
for x in RX: box('Body',(x,-1,BZ-.07),(.09,7.4,.13),'rail',.014); [box('Body',(x,y+q,BZ-.14),(.12,.10,.06),'metal',.012) for y in RYS for q in(.32,-.32)]
[cyl('Body',(q*(BX-.07),BY0-.05,z),(q*(BX-.07),BY1+.05,z),.022,'orange' if k else 'metal',8) for q in(1,-1) for k,z in enumerate((.02,.12))]
for q,g in((1,'doorR'),(-1,'doorL')): X=[BX-.005,.52,.26,.005]; loft(g,[[(q*x,y,lo(x,y)-.004) for x in X]+[(q*x,y,lo(x,y)+.045) for x in X[::-1]] for y in xs(BY0-.01,BY1+.01,12)],lambda f:'under' if f.normal.z<-.5 else 'bay',cap0=True,cap1=True,sharp=25)
# ---- flight deck: a band of six flat panes, eyebrow windows above, two small ones on the side
def side(y,u): x,z=sec(y,u); return x,z
def pane(g,y0,y1,u0,u1,s,id,t,b):
    n=5; R=[]
    def nrm(y,u): a=Vector((*[side(y,u)[0]],y,side(y,u)[1])); p=Vector((side(y,u+.02)[0],y,side(y,u+.02)[1])); q=Vector((side(y+.05,u)[0],y+.05,side(y+.05,u)[1])); v=(p-a).cross(q-a).normalized(); return a,(v if v.x*max(.05,a.x)+v.z>0 else -v)
    I=[0,b]+[C(b,1-b,i/n) for i in range(1,n)]+[1-b,1]
    for i,p in enumerate(I):
        r=[]
        for j,q in enumerate(I): e=i in(0,len(I)-1) or j in(0,len(I)-1); a,v=nrm(C(y0,y1,p),C(u0,u1,q)); w=a+v*(-.012 if e else t); r.append((s*w.x,w.y,w.z))
        R.append(r)
    k=len(R)//2; a,b_,c=Vector(R[k][k]),Vector(R[k+1][k]),Vector(R[k][k+1]); _,v=nrm(C(y0,y1,.5),C(u0,u1,.5)); v=Vector((s*v.x,v.y,v.z)); loft(g,R,id,closed=False,flip=(c-a).cross(b_-a).dot(v)<0,sharp=26)
for s in(1,-1):
    for u0,u1,y0,y1 in((.02,.30,12.42,11.78),(.33,.60,12.36,11.72),(.63,.84,12.20,11.50)): pane('Body',y0+.08,y1-.08,u0-.02 if u0>.05 else 0,u1+.02,s,'frame',.020,.05); pane('Body',y0,y1,u0,u1,s,'glass',.036,.03)
    pane('Body',11.40,11.02,.30,.48,s,'glass',.022,.06); pane('Body',10.7,10.25,.80,.95,s,'glass',.02,.07)
    # sensor blisters under the chin, side aerials, panels
    lathe('Body',[(0,0),(.05,.10),(.18,.18),(.42,.23),(.75,.21),(1.05,.10),(1.15,0)],'sensor',18,axis='Y',at=(s*.42,12.55,-1.0),out=True)
    for y0,y1,u0,u1 in((9.4,8.3,.62,.86),(6.6,5.9,.55,.8),(-6.2,-7.6,.5,.8),(-9.0,-10.0,.55,.8),(9.6,8.8,1.25,1.7),(4.6,3.6,1.2,1.7),(-6.4,-7.3,1.2,1.7),(-8.6,-9.8,1.2,1.7)): pane('Body',y0,y1,u0,u1,s,'panel',.014,.04)
    pane('Body',7.8,7.55,.80,.92,s,'strip',.014,.1); pane('Body',-10.6,-10.85,.80,.92,s,'strip',.014,.1)
    cyl('Body',(s*.62,13.2,.0),(s*.80,13.75,.02),.014,'metal',8)
    # wheel blister on the body side
    R=[]
    for i,t in enumerate(xs(0,1,18)): y=C(1.3,-5.6,t); k=math.sin(math.pi*min(1,max(0,t)))**.42; b=.95*k+.02; R.append([(s*(1.05+b*math.cos(a)**.55 if math.cos(a)>1e-6 else 1.05),y,-.52+(.64*k+.02)*math.copysign(abs(math.sin(a))**.62,math.sin(a))) for a in[math.pi*(j/12-.5) for j in range(13)]])
    loft('Body',R,lambda f:'under' if f.normal.z<-.55 else 'body',closed=False,flip=s<0,sharp=32)
def blade(x,y,fn,h,c):
    q=1 if fn is up else -1; z=fn(x,y); loft('Body',[[(x-.02*k,y+o_,z_),(x,y+c*k*.5+o_,z_),(x+.02*k,y+o_,z_),(x,y-c*k*.5+o_,z_)] for k,o_,z_ in((1,0,z-q*.03),(.6,-c*.3,z+q*h))],'panel',cap0=True,cap1=True,sharp=20)
blade(0,9.2,up,.26,.5); blade(0,-7,up,.30,.6); blade(0,9.9,lo,.22,.42); blade(0,-8.2,lo,.24,.5)
lathe('Body',[(-.35,.02),(-.30,.42),(0,.50),(.35,.44),(.60,.22),(.70,0)],'radome',24,axis='Z',at=(0,3.9,1.24),flip=True)       # satellite dome
box('Body',(0,3.2,1.40),(.85,3.6,.16),'body',.06)
r_=sec(-16.6,.5); lathe('Body',[(0,.27),(-.25,.24),(-.42,.12),(-.46,0)],'sensor',18,axis='Y',at=(0,-16.55,.52),out=True)       # tail warning ball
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

D=dict(dih=-1.2); wz=lambda s:WA[2]-math.tan(math.radians(1.2))*s; WX=lambda s:WA[0]+s
surf('Wing',WP,WT,0,.07,0,16.2,'edge',WA,n=16,m=3,**D); surf('Wing',WP,WT,.07,.76,0,16.2,'wing',WA,n=16,m=8,gap=0,**D)
for a,b,g in((0,1.2,'Wing'),(1.2,4.6,'Wing'),(4.6,6.3,'Wing'),(6.3,9.2,'Wing'),(9.2,10.7,'Wing'),(10.7,15.2,'Aileron'),(15.2,16.2,'Wing')): surf(g,WP,WT,.76,1,a,b,'flap' if g=='Wing' and b-a>2.5 else 'wing',WA,n=5,m=3,**D)
th=lambda s:WT*C(1,.45,s/16.2)*.5
def pylon(s,y0,y1,z1,w=.10,id='body'):
    l,t=wl(s); a=min(l-.25,y0); loft('Wing',[[(WX(s)+w*q*k_,y,z) for q,y,k_ in((0,ya,1),(.8,ya-.3,1),(1,C(ya,yb,.5),1),(.7,yb+.25,1),(0,yb,1),(-.7,yb+.25,1),(-1,C(ya,yb,.5),1),(-.8,ya-.3,1))] for ya,yb,z in((a,max(t+.9,y1),wz(s)-.02),(y0,y1,z1))],id,cap0=True,cap1=True,sharp=30,flip=True)
for s in PODS:
    l,t=wl(s); yb=l+2.7; zc=wz(s)-1.42; pylon(s,yb-1.0,yb-3.1,zc+.30,.11)
    for q in(1,-1):
        X=WX(s)+q*.52; at=(X,yb,zc)
        lathe('Wing',[(-.10,.40),(0,.455),(-.12,.50),(-.7,.555),(-1.7,.555),(-2.6,.48),(-3.05,.385)],lambda f:'lip' if f.calc_center_median().y>yb-.12 else 'panel' if abs(f.calc_center_median().y-yb+.95)<.30 else 'body',28,axis='Y',at=at,out=True)
        lathe('Wing',[(-.10,.40),(-.5,.385),(-.9,.395)],'duct',28,axis='Y',at=at,out=False); lathe('Wing',[(-.62,.0),(-.72,.09),(-.88,.14)],'steel',16,axis='Y',at=at,out=True)
        for i in range(18):                                                                       # fan
            a=2*math.pi*i/18; c,s_=math.cos(a),math.sin(a); d,e=math.cos(a+.26),math.sin(a+.26); bm=bmesh.new(); face(bm,[(X+c*.13,yb-.84,zc+s_*.13),(X+c*.39,yb-.80,zc+s_*.39),(X+d*.39,yb-.90,zc+e*.39),(X+d*.13,yb-.90,zc+e*.13)],(0,1,0)); add('Wing',bm,'metal',sharp=30)
        bm=bmesh.new(); face(bm,[(X+.40*math.cos(a),yb-.92,zc+.40*math.sin(a)) for a in[2*math.pi*i/24 for i in range(24)]],(0,1,0)); add('Wing',bm,'black')
        lathe('Wing',[(-3.05,.385),(-3.05,.35),(-2.7,.36)],'nozzle',28,axis='Y',at=at,out=False); lathe('Wing',[(-2.72,.36),(-2.74,0)],'burner',28,axis='Y',at=at,flip=False); lathe('Wing',[(-2.7,.17),(-3.1,.15),(-3.45,.02),(-3.46,0)],'nozzle',18,axis='Y',at=at,out=True)
    box('Wing',(WX(s),yb-1.6,zc),(.32,2.2,.52),'body',.06)
# weapon pylon with a long beam
l,t=wl(PYL); pylon(PYL,1.9,-3.4,WZ+.24,.10); box('Wing',(WX(PYL),(WR[0]+WR[2])/2,WZ+.14),(.24,WR[0]-WR[2]+1.7,.24),'body',.05); [box('Wing',(WX(PYL),y+q,WZ+.02),(.16,.12,.07),'metal',.012) for y in WR for q in(.32,-.32)]
l,t=wl(TANK); pylon(TANK,l-.2,l-1.7,wz(TANK)-.42,.06); lathe('Wing',[(1.9,0),(1.7,.10),(1.2,.24),(.4,.33),(-1.2,.33),(-2.2,.22),(-2.9,.06),(-3.0,0)],'tank',22,axis='Y',at=(WX(TANK),l-.6,wz(TANK)-.72),out=True)
for s in(3.4,7.6,12.2):                                                                          # flap track fairings
    l,t=wl(s); c=l-t; R=[]
    for k in xs(0,1,8): r=max(.08,math.sin(math.pi*min(1,k*.88+.08))**.7); R.append([(WX(s)+a*.085*r,t+.95-1.45*k,wz(s)-.04-e*.22*r) for a,e in((-1,0),(-.85,.6),(-.35,1),(.35,1),(.85,.6),(1,0))])
    loft('Wing',R,'panel',cap0=True,cap1=True,sharp=35)
box('Wing',(WX(16.2),-8.3,wz(16.2)),(.10,.40,.07),'lamp',.02)
for s,a,b in((1.9,.18,.40),(6.9,.2,.42),(8.3,.45,.66),(11.6,.2,.42)):
    l,t=wl(s); c=l-t; Y=lambda q:l-c*q; zt=lambda q:wz(s)+th(s)*2*air(q)+.012; loft('Wing',[[(WX(s)-.5,Y(q)+.39,zt(q)-.01+.0105*.5),(WX(s)+.5,Y(q)-.39,zt(q)-.01-.0105*.5)] for q in(a,(a+b)/2,b)],'panel',closed=False,flip=True)
surf('Tail',FP,.50,0,.07,0,6.0,'edge',FA,n=8,m=3,gap=0,cant=0); surf('Tail',FP,.50,.07,.70,0,6.0,'fin',FA,n=8,m=7,gap=0,cant=0); surf('Tail',FP,.50,.70,1,5.5,6.0,'fin',FA,n=1,m=3,cant=0); surf('Tail',FP,.50,.70,1,0,.35,'fin',FA,n=1,m=3,cant=0); surf('Rudder',FP,.50,.70,1,.35,5.5,'fin',FA,n=7,m=3,cant=0)
box('Tail',(0,-15.2,7.14),(.16,2.3,.16),'radome',.05); box('Tail',(0,-14.02,7.14),(.10,.10,.10),'lamp',.02)
surf('Stab',SP,.34,0,.08,0,5.2,'edge',SA_,n=6,m=2,gap=0,dih=2); surf('Stab',SP,.34,.08,.66,0,5.2,'wing',SA_,n=6,m=6,gap=0,dih=2); surf('Elevator',SP,.34,.66,1,.15,5.2,'wing',SA_,n=6,m=3,dih=2)
# ---- wheels: two big twins in the side blisters, a wide nose pair, small outriggers
dk=lambda f:'under' if f.normal.z<-.3 else 'bay'; bl=lambda x,y:-1.17
for s,n in((1,'R'),(-1,'L')): g='M'+n; gear(g,(s*MP[0],*MP[1:]),(s*MW[0],*MW[1:]),MR,1.35); flat(g+'Well',s*1.16,s*1.84,-2.75,.35,'black',.006,0,fn=bl); flat(g+'Door',s*1.15,s*1.85,-2.77,.37,dk,.030,.02,fn=bl)
gear('N',NP,NW,NR,1.25); flat('NWell',-.40,.40,6.95,9.2,'black',.004,0); [flat('NDoor'+n,s*.004,s*.41,6.93,9.22,dk,.022,.017) for s,n in((1,'R'),(-1,'L'))]
cyl('NLeg',(0,NP[1]+.10,-1.5),(0,NP[1]+.17,-1.5),.10,'steel',16); cyl('LampF',(0,NP[1]+.168,-1.5),(0,NP[1]+.176,-1.5),.085,'lamp',16)
gear('T',TP,TW,TR,.62); tk=lambda x,y:-.40; flat('TWell',14.28,14.52,-7.85,-4.75,'black',.006,0,fn=tk); flat('TDoor',14.27,14.53,-7.87,-4.73,'tank',.022,.016,fn=tk)
AW={'doorR':(9,0,-6),'doorL':(-9,0,-6),'Wing':(8,0,0),'Aileron':(8,-4,0),'Tail':(0,-6,3),'Rudder':(0,-12,3),'Stab':(3,-7,0),'Elevator':(3,-13,0)}
for i,g in enumerate(k for k in OBJ if k[:2] in('ML','MR') or k=='LampF' or k[0] in 'N' or (k[0]=='T' and k!='Tail' and k!='Tank')): AW[g]=(-26-4*(i%4),16+5*(i//4),0)
if W=='quick':
    for g,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]
        if len(l)>1: bpy.ops.object.join()
        l[0].name=g
    print('KITQ',sum(len(o.data.polygons) for o in bpy.data.objects)); bpy.ops.wm.save_as_mainfile(filepath=H+'/quick.blend')
else: finish('thunder',4096,H,samples=8,ao=.5,soft=2,bevel=.014,away=AW,island=.002,scale={'NLeg':1.5,'NAxle':1.5,'NTyre':1.4,'MRLeg':1.3,'MLLeg':1.3,'MRWell':.3,'MLWell':.3,'NWell':.3,'TWell':.3})
