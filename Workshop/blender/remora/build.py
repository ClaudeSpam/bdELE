"""Model of the Remora. Right wing only; the left is a mirror. Helpers for plates and gear come from the Umbra and Kestrel builds."""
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
def flat(g,x0,x1,y0,y1,id,off,th,n=8,m=4):
    F=[[(C(x0,x1,j/m),C(y0,y1,i/n),lo(C(x0,x1,j/m),C(y0,y1,i/n))-off) for j in range(m+1)] for i in range(n+1)]
    if th: loft(g,[r+[(x,y,z+th) for x,y,z in r[::-1]] for r in F],id,cap0=True,cap1=True,sharp=25)
    else: loft(g,F,id,closed=False,flip=(x1-x0)*(y1-y0)<0,sharp=25)
dk=lambda f:'under' if f.normal.z<-.3 else 'bay'

U=[i/11 for i in range(12)]+[1+i/5 for i in range(1,6)]+[2.35,2.6,2.8,3]
def body(ys,id,skip=None,**k):
    R=[]
    for y in ys: r=[sec(y,u) for u in U]; R.append([(x,y,z) for x,z in r]+[(-x,y,z) for x,z in r[-2:0:-1]])
    loft('Body',R,id,flip=True,skip=skip,sharp=32,**k)
body(xs(3.6,2.85,6),'radome',cap0=True); YB=xs(2.85,BY0,6)+xs(BY0,BY1,14)[1:]+xs(BY1,-3.1,8)[1:]
def hole(i,j): u=max(j if j<=20 else 40-j,(j+1) if j+1<=20 else 40-(j+1)); return YB[i]<=BY0+1e-6 and YB[i+1]>=BY1-1e-6 and u>17
body(YB,lambda f:'under' if f.normal.z<-.35 else 'body',hole)
bm=bmesh.new(); bys=xs(BY0,BY1,8)
for a,b in zip(bys,bys[1:]):
    for q in(1,-1): face(bm,[(q*BX,a,lo(BX,a)),(q*BX,b,lo(BX,b)),(q*BX,b,BZ),(q*BX,a,BZ)],(-q,0,0))
    face(bm,[(-BX,a,BZ),(BX,a,BZ),(BX,b,BZ),(-BX,b,BZ)],(0,0,-1))
for y,d in((BY0,-1),(BY1,1)): face(bm,[(-BX,y,BZ),(BX,y,BZ),(BX,y,lo(BX,y)),(0,y,lo(0,y)),(-BX,y,lo(BX,y))],(0,d,0))
add('Body',bm,'bay',sharp=20); [box('Body',(0,y,BZ-.015),(BX*2,.05,.03),'bayrib',.006) for y in xs(BY0-.3,BY1+.3,4)]; [box('Body',(x,-.1,BZ-.035),(.06,2.9,.07),'rail',.01) for x in RX]
for q,g in((1,'doorR'),(-1,'doorL')): X=[BX-.005,.24,.12,.005]; loft(g,[[(q*x,y,lo(x,y)-.003) for x in X]+[(q*x,y,lo(x,y)+.026) for x in X[::-1]] for y in xs(BY0-.01,BY1+.01,10)],lambda f:'under' if f.normal.z<-.5 else 'bay',cap0=True,cap1=True,sharp=25)
# ---- intake on the back: a raked trapezoid mouth that melts into the tail
def ring(y,hw,h,ins=0):
    z=up(0,y)-.05; return [(-hw+ins,y,min(z,up(hw,y))-.02+ins),(-hw*.62+ins,y,z+h-ins),(hw*.62-ins,y,z+h-ins),(hw-ins,y,min(z,up(hw,y))-.02+ins)]
rk=lambda r,k:[(x,y+k*(.45-1.9*max(0,z-.30)),z) for x,y,z in r]
Y=xs(.95,-3.0,16); hwf=lambda y:.40-.10*max(0,(-y-1)/2); hh=lambda y:.34*(1-max(0,min(1,(-y-.6)/2.4))**1.8*.80)
loft('Body',[rk(ring(y,hwf(y),hh(y)),max(0,1-i/3)) for i,y in enumerate(Y)],'body',closed=False,flip=True,sharp=24)
r0=rk(ring(.95,.40,.34),1); r1=rk(ring(.95,.40,.34,.03),1); loft('Body',[r0,r1],'lip',closed=False,flip=True,sharp=10); r2=[(x*.9,y-1.2,z-.05) for x,y,z in r1]; loft('Body',[r1,r2],'duct',closed=False,flip=False,sharp=10); bm=bmesh.new(); face(bm,r2,(0,1,0)); add('Body',bm,'black')
plate('Body',quad((-.36,1.62),(-.30,.10),(.30,.10),(.36,1.62)),up,.004,'duct')
# flat nozzle
o=[[(-.36*k,y,.16*k+.02),(.36*k,y,.16*k+.02),(.36*k,y,-.13*k+.02),(-.36*k,y,-.13*k+.02)] for y,k in((-3.02,1.02),(-3.38,.86))]; loft('Body',o,'nozzle',flip=True,sharp=10); i_=[[(x*.88,y,(z-.02)*.82+.02) for x,y,z in r] for r in o]; loft('Body',i_,'burner',flip=False,sharp=10); loft('Body',[o[1],i_[1]],'nozzle',flip=True,sharp=10)
bm=bmesh.new(); face(bm,[(x,-3.06,z) for x,y,z in i_[0]],(0,-1,0)); add('Body',bm,'black'); r=[sec(-3.1,u) for u in U]; bm=bmesh.new(); face(bm,[(x,-3.099,z) for x,z in r]+[(-x,-3.099,z) for x,z in r[-2:0:-1]],(0,-1,0)); add('Body',bm,'dark')
# one-eyed sensor nose, face stripe, panels, aerials
S=(0,2.62,lo(0,2.62)); lathe('Body',[(.06,.17),(-.02,.165),(-.06,.155),(-.12,.12),(-.155,.07),(-.165,0)],lambda f:'frame' if f.calc_center_median().z>S[2]-.03 else 'sensor',20,axis='Z',at=S,flip=True); cyl('Body',(0,2.70,S[2]-.075),(0,2.785,S[2]-.095),.052,'lens',16)
for s in(1,-1):
    plate('Body',quad((.10,3.05),(.05,2.62),(.30,2.42),(.27,2.78)),up,.012,'sensor',s=s,b=.07)
    plate('Body',hexy(.44,.66,1.15,.35,.12),up,.010,'panel',s=s); plate('Body',hexy(.46,.68,-.45,-1.35,.12),up,.010,'panel',s=s); plate('Body',hexy(.30,.50,-1.75,-2.45,.10),lo,.010,'panel',s=s); plate('Body',quad((.72,.30),(.72,-.10),(.77,-.10),(.77,.30)),up,.010,'strip',s=s,b=.12)
    cyl('Body',(s*.20,3.15,.02),(s*.24,3.42,.03),.008,'metal',8)
def blade(x,y,fn,h,c):
    q=1 if fn is up else -1; z=fn(x,y); loft('Body',[[(x-.014*k,y+o_,z_),(x,y+c*k*.5+o_,z_),(x+.014*k,y+o_,z_),(x,y-c*k*.5+o_,z_)] for k,o_,z_ in((1,0,z-q*.03),(.6,-c*.3,z+q*h))],'panel',cap0=True,cap1=True,sharp=20)
blade(0,1.95,up,.12,.24); blade(.0,2.12,lo,.0,.0) if 0 else None; blade(.2,-2.7,lo,.11,.22)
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

K=dict(cant=CANT)
surf('Wing',WP,.17,0,.08,0,2.55,'edge',WA,n=6,m=2); surf('Wing',WP,.17,.08,.74,0,2.55,'wing',WA,n=6,m=6,gap=0); surf('Wing',WP,.17,.74,1,0,.40,'wing',WA,n=1,m=3); surf('Wing',WP,.17,.74,1,2.15,2.55,'wing',WA,n=1,m=3); surf('Elevon',WP,.17,.74,1,.40,2.15,'wing',WA,n=5,m=3)
for s,g in((1,'TailR'),(-1,'TailL')):
    keep=dict(OBJ); surf('_'+g,FP,.10,0,.10,0,1.30,'edge',FA,n=3,m=2,gap=0,**K); surf('_'+g,FP,.10,.10,.62,0,1.30,'fin',FA,n=3,m=4,gap=0,**K); surf('_'+g+'m',FP,.10,.62,1,.12,1.22,'fin',FA,n=3,m=3,**K)
    for a,b in(('_'+g,'Body'),('_'+g+'m',g)):
        for ob in OBJ.pop(a):
            if s<0:
                for v in ob.data.vertices: v.co.x=-v.co.x
                ob.data.flip_normals()
            OBJ.setdefault(b,[]).append(ob)
box('Wing',(WA[0]+2.5,-1.22,WA[2]),(.06,.16,.04),'lamp',.01); 
for sp in(.75,1.75): R=[]; y0=C(-1.24,-1.78,sp/2.55); [R.append([(WA[0]+sp+a*.035*r,y0+.55-.60*t,WA[2]-.02-c*.09*r) for a,c in((-1,0),(-.8,.7),(-.3,1),(.3,1),(.8,.7),(1,0))]) for t in xs(0,1,5) for r in[max(.1,math.sin(math.pi*min(1,t*.85+.08))**.7)]]; loft('Wing',R,'panel',cap0=True,cap1=True,sharp=35)
dk=lambda f:'under' if f.normal.z<-.3 else 'bay'
for s,n in((1,'R'),(-1,'L')): g='M'+n; gear(g,(s*MP[0],*MP[1:]),(s*MW[0],*MW[1:]),MR,.46); flat(g+'Well',s*.44,s*.70,-.92,.22,'black',.003,0); flat(g+'Door',s*.435,s*.705,-.93,.23,dk,.014,.011)
gear('N',NP,NW,NR,.34); flat('NWell',-.13,.13,1.90,2.62,'black',.003,0)
for s,n in((1,'R'),(-1,'L')): flat('NDoor'+n,s*.003,s*.135,1.89,2.63,dk,.014,.011)
cyl('NLeg',(0,NP[1]+.04,-.44),(0,NP[1]+.07,-.44),.045,'steel',14); cyl('LampF',(0,NP[1]+.069,-.44),(0,NP[1]+.073,-.44),.037,'lamp',14)
AW={'doorR':(4,0,-3),'doorL':(-4,0,-3),'Wing':(5,0,0),'Elevon':(5,-3,0),'TailR':(3,-4,0),'TailL':(-3,-4,0)}
for i,g in enumerate(k for k in OBJ if k[:2] in('ML','MR') or k=='LampF' or k[0]=='N'): AW[g]=(-10-2*(i%4),8+3*(i//4),0)
if W=='quick':
    for g,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]
        if len(l)>1: bpy.ops.object.join()
        l[0].name=g
    print('KITQ',sum(len(o.data.polygons) for o in bpy.data.objects)); bpy.ops.wm.save_as_mainfile(filepath=H+'/quick.blend')
else: finish('remora',2048,H,samples=8,ao=.3,soft=1,bevel=.008,away=AW,island=.002,scale={'NLeg':1.5,'NAxle':1.5,'NTyre':1.4,'MRLeg':1.3,'MLLeg':1.3,'MRWell':.3,'MLWell':.3,'NWell':.3})
