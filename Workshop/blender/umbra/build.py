"""Model of the Umbra. Right wing only; the left is a mirror."""
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from kit import *; from shape import *; import kit
start(); C=lambda a,b,t:a+(b-a)*t; W=sys.argv[-1]
def ys(x,cut=False,n=(9,14,9)):
    a,b=le(x),te(x); r=[]
    if cut: r=[C(a,BY0,(i/n[0])**1.7) for i in range(n[0])]+[C(BY0,BY1,i/n[1]) for i in range(n[1])]+[C(BY1,b,i/n[2]) for i in range(n[2]+1)]
    else: r=[C(a,b,(1-math.cos(math.pi*i/26))/2) for i in range(27)]
    return r
def skin(g,X,fn,Y,id,flip,skip=None,sharp=30): return loft(g,[[(x,y,fn(x,y)) for y in Y(x)] for x in X],id,closed=False,flip=flip,skip=skip,sharp=sharp)
# ---- body
XB=[0,BX0,.35,.62,.90,BX1,1.45,1.75,2.1,2.4,2.6,2.85,3.2,3.6,4.1,XJ]; XF=[-x for x in XB[:0:-1]]+XB; Yb=lambda x:ys(x,True)
hoodskip=lambda i,j:False
skin('Body',XF,up,Yb,'body',False)
def bay(i,j): a,b=sorted((abs(XF[i]),abs(XF[i+1]))); return a>=BX0-1e-6 and b<=BX1+1e-6 and 9<=j<23
skin('Body',XF,lo,Yb,'under',True,skip=bay)
for s in(1,-1): loft('Body',[[(s*XJ,y,up(XJ,y)) for y in Yb(XJ)],[(s*XJ,y,lo(XJ,y)) for y in Yb(XJ)]],'dark',closed=False,flip=s>0)
bys=xs(BY0,BY1,10)
def face(bm,p,want):
    f=bm.faces.new([bm.verts.new(q) for q in p]); f.normal_update()
    if f.normal.dot(Vector(want))<0: f.normal_flip()
for s in(1,-1):
    bm=bmesh.new()
    for a,b in zip(bys,bys[1:]):
        for x,d in((BX0,1),(BX1,-1)): face(bm,[(s*x,a,lo(x,a)),(s*x,b,lo(x,b)),(s*x,b,BZ),(s*x,a,BZ)],(s*d,0,0))
        face(bm,[(s*BX0,a,BZ),(s*BX1,a,BZ),(s*BX1,b,BZ),(s*BX0,b,BZ)],(0,0,-1))
    for y,d in((BY0,-1),(BY1,1)): face(bm,[(s*BX0,y,BZ),(s*BX1,y,BZ),(s*BX1,y,lo(BX1,y)),(s*BX0,y,lo(BX0,y))],(0,d,0))
    add('Body',bm,'bay',sharp=20); m=(BX0+BX1)/2
    for y in xs(BY0-.4,BY1+.4,5): box('Body',(s*m,y,BZ-.025),(BX1-BX0,.08,.05),'bayrib',.01); box('Body',(s*(BX1-.02),y,-.12),(.04,.07,.72),'bayrib',.008); box('Body',(s*(BX0+.02),y,-.12),(.04,.07,.72),'bayrib',.008)
    for x in RX: box('Body',(s*x,-.15,BZ-.06),(.08,BY0-BY1-.2,.11),'rail',.014); [box('Body',(s*x,y+q,BZ-.13),(.11,.10,.05),'metal',.012) for y in RYS for q in(.32,-.32)]
    [cyl('Body',(s*(BX1-.06),BY0-.05,z),(s*(BX1-.06),BY1+.05,z),.018,'orange' if k else 'metal',8) for k,z in enumerate((.12,.20))]
    for q,(a,b) in(('O',(BX1-.006,m+.004)),('I',(BX0+.006,m-.004))):
        X=xs(a,b,3); R=[[(s*x,y,lo(x,y)-.004) for x in X]+[(s*x,y,lo(x,y)+.035) for x in X[::-1]] for y in xs(BY0-.012,BY1+.012,12)]
        loft('door'+q+('R' if s>0 else 'L'),R,lambda f:'under' if f.normal.z<-.5 else 'bay',cap0=True,cap1=True,sharp=25)
# ---- raised pieces that follow the skin
def plate(g,P,fn,t,id,b=.02,n=6,m=6,s=1,sharp=28):
    """P(u,v)->x,y ; raised t over the skin fn, edges sunk."""
    U=[0,b]+[C(b,1-b,i/n) for i in range(1,n)]+[1-b,1]; V=[0,b]+[C(b,1-b,i/m) for i in range(1,m)]+[1-b,1]; sg=1 if fn is up else -1; R=[]
    for i,u in enumerate(U):
        r=[]
        for j,v in enumerate(V): x,y=P(u,v); e=i in(0,len(U)-1) or j in(0,len(V)-1); r.append((s*x,y,fn(x,y)+sg*(-.012 if e else t+.012)))
        R.append(r)
    a,b_,c=Vector(R[2][2]),Vector(R[3][2]),Vector(R[2][3]); up_=(c-a).cross(b_-a).z*sg>0; return loft(g,R,id,closed=False,flip=not up_,sharp=sharp)
quad=lambda A,B,Cc,D:(lambda u,v:tuple((1-u)*((1-v)*A[k]+v*B[k])+u*((1-v)*D[k]+v*Cc[k]) for k in(0,1)))
hexy=lambda x0,x1,y0,y1,amp:(lambda u,v:(C(x0,x1,u),C(y0+amp*(1-abs(2*u-1)),y1+amp*(1-abs(2*u-1)),v)))        # arrow-shaped hatch
# windscreen: four panes in thick frames, wrapped round the hump
def wy(x,k): return (4.62-.62*abs(x)**1.35) if k==0 else (3.92-.60*abs(x)**1.35)
for s in(1,-1):
    for x0,x1 in((.035,.44),(.51,.88)):
        plate('Body',quad((x0-.045,wy(x0,0)+.06),(x0-.045,wy(x0,1)-.06),(x1+.045,wy(x1,1)-.06),(x1+.045,wy(x1,0)+.06)),up,.022,'frame',s=s,b=.05); plate('Body',quad((x0,wy(x0,0)),(x0,wy(x0,1)),(x1,wy(x1,1)),(x1,wy(x1,0))),up,.034,'glass',s=s,b=.03)
    plate('Body',quad((.96,3.92),(.99,3.38),(1.12,3.20),(1.09,3.72)),up,.026,'glass',s=s,b=.05)
    # engine hood: scalloped mouth, smooth back, flat slot at the end
    N=16; R=[]
    prof=lambda a:(math.copysign(abs(math.sin(a))**.62,math.sin(a)),max(0,math.cos(a))**.55)
    lip=lambda q:HY0+.52*(1-2*abs(abs(q)-.5))-.30*abs(q)*0
    for i,y in enumerate(xs(HY0,HY1,14)):
        r=[]
        for k in range(N+1):
            q,h=prof(math.pi*(k/N-.5)); yy=y+(lip(q)-HY0)*max(0,1-i/4); x=EN+q*hw(y); r.append((s*x,yy,up(x,yy)-.03+h*(hood(y)+.03)))
        R.append(r)
    loft('Body',R,'body',closed=False,flip=s>0,sharp=30)
    # rolled lip and duct
    def mouth(ins,back,y0=0): 
        r=[]
        for k in range(N+1):
            q,h=prof(math.pi*(k/N-.5)); yy=lip(q)-back; x=EN+q*(HW-ins); r.append((s*x,yy,up(x,lip(q))-.03+h*(hood(HY0)+.03-ins)))
        return r
    loft('Body',[mouth(0,0),mouth(-.012,.02),mouth(.03,.0),mouth(.045,.06)],'lip',closed=False,flip=s>0,sharp=60); loft('Body',[mouth(.045,.06),mouth(.07,.5),mouth(.10,1.1)],'duct',closed=False,flip=s<0,sharp=40)
    d=mouth(.10,1.1); bm=bmesh.new(); face(bm,d,(0,1,0)); add('Body',bm,'black'); plate('Body',lambda u,v:(EN+C(-HW+.05,HW-.05,u),C(2.02,.62,v)),up,.006,'duct',s=s)
    plate('Body',quad((EN-.80,2.62),(EN-.80,2.08),(EN+.80,2.08),(EN+.80,2.62)),up,.014,'lip',s=s)
    # slot, trough and heat tiles
    w=hw(HY1); r=[(s*(EN+q*w),HY1+.004,up(EN+q*w,HY1)-.03+h*(hood(HY1)+.03)) for q,h in[prof(math.pi*(k/N-.5)) for k in range(N+1)]]; bm=bmesh.new(); face(bm,r,(0,-1,0)); add('Body',bm,'black')
    plate('Body',quad((EN-.84,HY1+.05),(EN-.84,-3.02),(EN+.84,-3.02),(EN+.84,HY1+.05)),up,.012,'nozzle',s=s)
    for k in range(6): x=EN-.65+.26*k; box('Body',(s*x,-2.70,up(x,-2.70)+.022),(.035,.62,.05),'burner',.008,rot=('X',4))
    for k in range(3): box('Body',(s*(EN-.42+.42*k),HY1-.03,up(EN,HY1)+.06),(.03,.10,.12),'burner',.004)
    # hatches and details on the back
    plate('Body',hexy(1.05,1.62,.75,-.35,.25),up,.012,'panel',s=s); plate('Body',hexy(.30,.95,-1.75,-3.0,.28),up,.012,'panel',s=s); plate('Body',hexy(3.78,4.42,1.6,.2,.28),up,.012,'panel',s=s); plate('Body',hexy(3.78,4.42,-.9,-2.6,.28),up,.012,'panel',s=s)
    plate('Body',hexy(1.40,2.15,3.0,2.45,.28),lo,.012,'panel',s=s); plate('Body',hexy(2.7,3.6,.9,-.7,.32),lo,.012,'panel',s=s); plate('Body',hexy(2.7,3.6,-1.5,-2.5,.32),lo,.012,'panel',s=s)
    # flush radar panels under the leading edge, formation strips
    plate('Body',quad((.55,5.45),(.75,4.72),(2.35,3.68),(2.15,4.41)),lo,.014,'radome',s=s); plate('Body',quad((4.05,2.9),(4.05,2.45),(4.15,2.45),(4.15,2.85)),up,.014,'strip',s=s,b=.12)
# spine, star tracker, crew hatch, aerials
plate('Body',lambda u,v:(C(-.17,.17,u),C(2.35,-1.45,v)),up,.045,'body',b=.16,m=12); cyl('Body',(0,.35,up(0,.35)+.03),(0,.35,up(0,.35)+.062),.10,'glass',20); cyl('Body',(0,.35,up(0,.35)+.02),(0,.35,up(0,.35)+.055),.13,'frame',20)
plate('Body',lambda u,v:(C(.34,.80,u),C(2.95,2.38,v)),up,.018,'panel',b=.06); [box('Body',(.57+q*.17,2.66,up(.57,2.66)+.024),(.03,.30,.012),'orange',.004) for q in(1,-1)]
def blade(x,y,fn,h,c):
    q=1 if fn is up else -1; z=fn(x,y); loft('Body',[[(x-.02*k,y+o,z_),(x,y+c*k*.5+o,z_),(x+.02*k,y+o,z_),(x,y-c*k*.5+o,z_)] for k,o,z_ in((1,0,z-q*.03),(.6,-c*.3,z+q*h))],'panel',cap0=True,cap1=True,sharp=20)
blade(0,-2.25,up,.20,.42); blade(.0,4.35,lo,.16,.34); blade(-.0,-3.1,lo,.18,.40)
# sensor window under the nose
T=[(0,5.35),(-.20,4.98),(-.17,4.62),(0,4.42+.2),(.17,4.62),(.20,4.98)]; bm=bmesh.new(); t=[bm.verts.new((x,y,lo(x,y)+.02)) for x,y in T]; b=[bm.verts.new((x*.6,4.92+(y-4.92)*.6,lo(0,4.9)-.12)) for x,y in T]; [bm.faces.new((t[i],t[(i+1)%6],b[(i+1)%6],b[i])) for i in range(6)]; bm.faces.new(b); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); add('Body',bm,'sensor',sharp=5)
[cyl('Body',(s*(.95+.0),4.9-.0,up(.95,4.9)-.01),(s*1.02,4.98,up(.95,4.9)+.10),.012,'metal',8) for s in(1,-1)]
# ---- wing, right side
hinge=lambda x:te(x)+CC*(1 if x<XC else max(.0,1))
def wing(g,x0,x1,part,id='body',n=10,gap=.0,sharp=30):
    X=xs(x0,x1,n)
    def Y(x):
        a,b=le(x),te(x); h=b+CC
        if part=='main': return [C(a,b,(1-math.cos(math.pi*i/24))/2) for i in range(25)]
        if part=='front': return [C(a,h,(1-math.cos(math.pi*i/18))/2) for i in range(19)]
        return [C(h-.018,b,i/6) for i in range(7)]
    for fn,q in((up,1),(lo,-1)):
        if part in('U','L') and ((part=='U')!=(fn is up)):
            skin(g,X,lambda x,y,q=q:(up(x,y)+lo(x,y))/2+(-.003 if fn is lo else .003),Y,'hinge',flip=q<0,sharp=sharp); continue
        skin(g,X,fn,Y,id if q>0 or id!='body' else 'under',flip=q<0,sharp=sharp)
    for x,f in((X[0],True),(X[-1],False)):
        A=[(x,y,(up if part!='L' else lambda x,y:(up(x,y)+lo(x,y))/2)(x,y)) for y in Y(x)]; B=[(x,y,(lo if part!='U' else lambda x,y:(up(x,y)+lo(x,y))/2)(x,y)) for y in Y(x)]; loft(g,[A,B],'dark',closed=False,flip=not f,sharp=60)
    if part!='main':
        yy=(lambda x:te(x)+CC) if part=='front' else (lambda x:te(x)+CC-.018); A=[(x,yy(x),up(x,yy(x))) for x in X]; B=[(x,yy(x),lo(x,yy(x))) for x in X]; loft(g,[A,B],'hinge',closed=False,flip=part!='front',sharp=60)
wing('Wing',XJ,S1[0]-.02,'main',n=1); wing('Wing',S1[0]-.02,8.2,'front',n=8); wing('Wing',8.2,XC,'front',n=8)
for a,b in((S1[1]+.02,8.2),(8.2,S2[0]-.02),(S2[1]+.02,S3[0]-.02),(S3[1]+.02,XC)): 
    X=xs(a,b,1); Yr=lambda x:xs(te(x)+CC,te(x),6); skin('Wing',X,up,Yr,'body',False); skin('Wing',X,lo,Yr,'under',True); [loft('Wing',[[(x,y,up(x,y)) for y in Yr(x)],[(x,y,lo(x,y)) for y in Yr(x)]],'dark',closed=False,flip=not f) for x,f in((a,True),(b,False))]
wing('Wing',XC,TIPX-.03,'main',n=7); wing('Elevon',*S1,'E',n=7); wing('Aileron',*S2,'E',n=4); wing('RudU',*S3,'U',n=3); wing('RudL',*S3,'L',n=3)
plate('Wing',hexy(5.2,6.1,.9,-.8,.30),up,.010,'panel'); plate('Wing',hexy(6.7,7.4,.2,-1.0,.30),up,.010,'panel'); plate('Wing',hexy(5.6,6.5,.6,-1.0,.30),lo,.010,'panel'); plate('Wing',hexy(9.0,9.8,-1.0,-2.2,-.26),lo,.008,'panel')
for x in(5.6,7.4,9.2): 
    R=[]; y0=te(x)+CC+.55
    for t in xs(0,1,6): r=max(.10,math.sin(math.pi*min(1,t*.85+.08))**.7); y=y0-1.15*t; y=max(y,te(x)+.10); R.append([(x+a*.06*r,y0-1.15*t,lo(x,y)+.03-c*.17*r) for a,c in((-1,0),(-.8,.7),(-.3,1),(.3,1),(.8,.7),(1,0))])
    loft('Wing',R,'panel',cap0=True,cap1=True,sharp=35)
box('Wing',(12.75,le(12.75)-.16,(up(12.75,le(12.75)-.2)+lo(12.75,le(12.75)-.2))/2),(.24,.14,.07),'lamp',.015,rot=('Z',-33)); plate('Wing',quad((10.6,-1.35),(10.6,-1.55),(11.3,-2.0),(11.3,-1.8)),up,.012,'strip',b=.12)
# ---- landing gear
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
for s,n in((1,'R'),(-1,'L')): g='M'+n; gear(g,(s*MP[0],*MP[1:]),(s*MW[0],*MW[1:]),MR,1); flat(g+'Well',s*1.42,s*2.24,-1.75,.67,'black',.004,0); flat(g+'Door',s*1.41,s*2.25,-1.77,.69,dk,.020,.015)
gear('N',NP,NW,NR,.72); flat('NWell',-.27,.27,2.82,4.50,'black',.004,0)
for s,n in((1,'R'),(-1,'L')): flat('NDoor'+n,s*.004,s*.28,2.81,4.52,dk,.020,.015)
cyl('NLeg',(0,NP[1]+.08,-.80),(0,NP[1]+.13,-.80),.085,'steel',18); cyl('LampF',(0,NP[1]+.129,-.80),(0,NP[1]+.136,-.80),.072,'lamp',18)
AW={'doorOR':(8,0,-4),'doorIR':(8,0,-7),'doorOL':(-8,0,-4),'doorIL':(-8,0,-7),'Wing':(6,0,0),'Elevon':(6,-5,0),'Aileron':(6,-5,0),'RudU':(6,-7,0),'RudL':(6,-9,0)}
for i,g in enumerate(k for k in OBJ if k[:2] in('ML','MR') or k=='LampF' or k[0]=='N'): AW[g]=(-14-3*(i%4),14+4*(i//4),0)
if W=='quick':
    for g,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]
        if len(l)>1: bpy.ops.object.join()
        l[0].name=g
    print('KITQ',sum(len(o.data.polygons) for o in bpy.data.objects)); bpy.ops.wm.save_as_mainfile(filepath=H+'/quick.blend')
else: finish('umbra',4096,H,samples=8,ao=.5,soft=2,bevel=.014,away=AW,island=.002,scale={'NLeg':1.5,'NAxle':1.5,'NTyre':1.4,'MRLeg':1.3,'MLLeg':1.3,'MRWell':.3,'MLWell':.3,'NWell':.3})
