"""Outside of the airlifter, wide-body version. arg: nose | hold | tail | wing | misc  [pv = quick look without baking]"""
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from kit import *; from shape import *
W=sys.argv[sys.argv.index('--')+1]; start(); _l=lathe
def lathe(*a,flip=False,**k): return _l(*a,flip=not flip,**k)      # profiles listed back to front face outwards
def grid(g,P,id,flip=False,sharp=35,skip=None):
    bm=bmesh.new(); V=[[bm.verts.new(p) for p in r] for r in P]
    for i in range(len(V)-1):
        for j in range(len(V[0])-1):
            if skip and skip(i,j): continue
            f=[V[i][j],V[i][j+1],V[i+1][j+1],V[i+1][j]]
            if len({tuple(round(c,4) for c in v.co) for v in f})<3: continue
            bm.faces.new(f[::-1] if flip else f)
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS'); return add(g,bm,id,sharp)
lin=lambda a,b,n:list(np.linspace(a,b,n)); ann=lambda n,a0=0,a1=360:lin(a0,a1,n+1)
def skin(g,ys,angs,id,d=0,skip=None): return grid(g,[[O(y,a,d) for a in angs] for y in ys],id,flip=(ys[0]>ys[-1])==(angs[0]<angs[-1]),skip=skip)
def pane(g,y0,y1,a0,a1,id,d=.014,n=5):
    ys=lin(y0,y1,n); an=lin(a0,a1,n); skin(g,ys,an,id,d); e=[(y0,a) for a in an]+[(y,a1) for y in ys[1:]]+[(y1,a) for a in an[::-1][1:]]+[(y,a0) for y in ys[::-1][1:]]; grid(g,[[O(*p,d) for p in e],[O(*p,-.02) for p in e]],'black',flip=a1<a0)
AN=sorted({*ann(72),*[q for c in(45,135,225,315) for q in(c-7,c-3.5,c+3.5,c+7)]})        # denser at the corners
def ends(g,y,s):
    """Ring between skin and hold lining, facing s*y."""
    ib=hbox(); n=len(ib); a=[O(y,q) for q in lin(128,-128,n)]; grid(g,[a,[(x,y,z) for x,z in ib]],'dark',flip=s<0); lo=[O(y,q) for q in lin(128,232,16)]; grid(g,[lo,[(max(-HW,min(HW,p[0])),y,FL-.1) for p in lo]],'dark',flip=s<0)
def lining(g,y1,y0,k=3): grid(g,[[(x,y,z) for x,z in hbox()] for y in lin(y1,y0,k)],'lining')
def frames(g,ys):
    for y in ys:
        for a,b in(((0,-.06),(-.10,-.06)),((-.10,-.06),(-.10,.06)),((-.10,.06),(0,.06))): grid(g,[[(x,y+a[1],z) for x,z in hbox(a[0])],[(x,y+b[1],z) for x,z in hbox(b[0])]],'frame',flip=True)
def deck(g,y1,y0):
    L=y0-y1; m=(y0+y1)/2; box(g,(0,m,FL-.06),(2*HW,L,.12),lambda f:'tread' if f.normal.z>.9 else 'dark')
    for s in(1,-1):
        box(g,(s*(HW-.05),m,FL+.12),(.10,L,.24),'orange',.012)
        for i in range(round(L)):
            y=y1+.5+i
            for x in(3.2,LANE+.45,LANE-.45,.28): box(g,(s*x,y,FL+.006),(.16,.16,.012),'black',.004); cyl(g,(s*x-.055,y,FL+.016),(s*x+.055,y,FL+.016),.014,'orange',6)
        box(g,(s*LANE,m,FL+.004),(.10,L,.008),'cream')
if W=='hold':
    _O=O; O=lambda y,a,d=0:(lambda q:(q[0],y,q[2]))(_O(0,a,d)); g='hold'; skin(g,[-2.5,2.5],AN,'skin'); [skin(g,[y-.05,y+.05],AN,'band',.012) for y in(2.45,-2.45)]; lining(g,-2.5,2.5); frames(g,(-2,-1,0,1,2)); deck(g,-2.5,2.5); ends(g,2.5,1); ends(g,-2.5,-1)
    for s in(1,-1):
        for k,z in enumerate((.95,1.10,1.25)): cyl(g,(s*(HW-.13),-2.5,z),(s*(HW-.13),2.5,z),.03,('orange','metal','black')[k],8,caps=False)
        box(g,(s*(HW-.16),0,2.02),(.14,4.6,.07),'lamp',.012,rot=('Y',s*35)); box(g,(s*1.75,0,HC-.12),(.26,4.4,.07),'panel',.015); box(g,(s*1.75,0,HC-.16),(.16,4.3,.03),'lamp',.008)
        for y in(-1.25,1.25): box(g,(s*(HW-.16),y,-.95),(.12,2.1,.74),'net',.025); cyl(g,(s*(HW-.25),y-1.05,-.58),(s*(HW-.25),y+1.05,-.58),.02,'metal',8); box(g,(s*(HW-.16),y,-1.42),(.16,2.1,.10),'panel',.015)
        for y in(-.5,.5):                                                        # round windows
            for r0,r1,id in((.001,.15,'glass'),(.15,.21,'metal')):
                bm=bmesh.new(); A=[[bm.verts.new((s*(BW+.012),y+r*math.cos(t),.55+r*math.sin(t))) for t in [2*math.pi*i/20 for i in range(20)]] for r in(r0,r1)]
                for i in range(20): f=[A[0][i],A[1][i],A[1][(i+1)%20],A[0][(i+1)%20]]; bm.faces.new(f if s>0 else f[::-1])
                add(g,bm,id)
    box(g,(0,0,HC-.10),(.22,5,.12),'metal',.015)                                   # overhead crane rail
    # roof fairing for the wing section: two long blisters, scoops, aerials
    h='hump'
    for s in(1,-1):
        lathe(h,[(-3.6,.01),(-3.0,.16),(-1.5,.27),(.6,.29),(2.2,.20),(3.2,.01)],'skin',16,'Y',(s*1.75,0,BT-.06)); box(h,(s*2.35,4.3,BT+.02),(.42,1.0,.26),'skin',.05,taper=(.7,.6)); box(h,(s*2.35,4.79,BT+.05),(.34,.03,.16),'black',.01)
    box(h,(0,-1.0,BT+.16),(.05,.7,.36),'dark',.015,taper=(1,.5)); cyl(h,(0,1.6,BT-.05),(0,1.6,BT+.22),.07,'dark',10); box('beacon',(0,.4,BT+.04),(.14,.22,.12),'red',.03)
if W=='nose':
    g='Nose'; ys=sorted({*lin(0,8.5,34),*[q for w in FRONT+SIDEW for q in w[:2]]}); skin(g,ys,AN,'skin'); skin(g,[0,.10],AN,'band',.012); skin(g,[8.42,8.5],ann(48),'dark',.004); lathe(g,[(8.5,.21),(8.56,.12),(8.58,.001)],'dark',20,'Y',(0,0,-1.12))
    for s in(1,-1):
        pane('LampF',7.55,7.83,s*96,s*112,'light',.012)
        cyl(g,O(7.0,s*100),O(7.25,s*102,.32),.018,'metal',8); cyl(g,O(6.8,s*108),O(7.05,s*108,.30),.018,'metal',8)
        lathe(g,[(-1.3,.01),(-.9,.12),(0,.20),(.9,.14),(1.3,.01)],'skin',12,'Y',(s*1.35,1.6,2.92))
    def face(id,q,s): bm=bmesh.new(); v=[bm.verts.new(p) for p in q]; bm.faces.new(v[::-1] if s>0 else v); add(g,bm,id,5)
    for s,q in panes(): face('black',q,s)
    for s,q in panes(.05,VD+.012): face('glass',q,s)
    for s in(1,-1):                                                               # sloped rim from the visor down to the skin
        lo=[p[0] for p in POST]; hi=[p[1] for p in POST][::-1]; ln=lo+hi; off=lambda y,a,t:(y-(.15 if t else -.13),a+(-2.0 if t else 2.6) if a else 0)
        ex=[off(*p,0) for p in lo[:-1]]+[(lo[-1][0]-.30,lo[-1][1]+2.2),(hi[0][0]-.26,hi[0][1]-1.2)]+[off(*p,1) for p in hi[1:]]; I=[];E=[];E2=[]
        for k in range(len(ln)-1):
            for t in lin(0,1,8)[:None if k==len(ln)-2 else -1]:
                A,B_=(np.array(O(y,s*a,VD)) for y,a in(ln[k],ln[k+1])); I.append(tuple(map(float,A+(B_-A)*t))); y,a=(ex[k][i]+(ex[k+1][i]-ex[k][i])*t for i in(0,1)); E.append(O(y,s*a,.016)); E2.append(O(y,s*a,-.03))
        grid(g,[I,E,E2],'dark',flip=s<0,sharp=5)
    y0,y1,z0,z1=CREWD                                                             # crew door: flat patch laid on the skin
    def sx(y,z,d): W_,c,ht,hb,p=body(y); return -(W_+d)*max(0,1-(abs(z-c)/(ht if z>c else hb))**p)**(1/p)
    zz=lin(z0+.06,z1,8); yy=lin(y0,y1,5); grid(g,[[(sx(y,z,.02),y,z) for z in zz] for y in yy],'door'); e=[(yy[0],z) for z in zz]+[(y,z1) for y in yy[1:]]+[(y1,z) for z in zz[::-1][1:]]+[(y,zz[0]) for y in yy[::-1][1:]]; grid(g,[[(sx(y,z,.02),y,z) for y,z in e],[(sx(y,z,-.02),y,z) for y,z in e]],'black',flip=True); box(g,(sx(y1-.14,-1.35,.04),y1-.14,-1.35),(.06,.05,.20),'orange',.01); y=(y0+y1)/2; grid(g,[[(sx(q,z,.03),q,z) for z in lin(-1.0,-.75,3)] for q in lin(y-.16,y+.16,3)],'glass')
    cyl(g,(0,8.35,-1.12),(0,9.3,-1.12),.03,'metal',8,r2=.012); [box(g,(0,y,3.1),(.04,.5,.26),'dark',.012,taper=(1,.6)) for y in(1.0,2.6)]; box(g,(0,3.0,-2.70),(.04,.4,.2),'dark',.012); box(g,(0,3.6,2.97),(.34,.9,.08),'dark',.02); [box(g,(s*.24,3.6,2.965),(.05,1.0,.06),'orange',.01) for s in(1,-1)]
    # bulkhead towards the hold, doorway and a dark lobby behind it
    dx0,dx1,dz0,dz1=DOORB; B='Bulk'; xs=sorted({*lin(-HW-.1,HW+.1,14),dx0,dx1}); zs=sorted({*lin(FL-.12,HC+.1,9),dz0,dz1}); grid(B,[[(x,-.004,z) for x in xs] for z in zs],'panel',skip=lambda i,j:dx0<=xs[j] and xs[j+1]<=dx1 and dz0<=zs[i] and zs[i+1]<=dz1)
    for a,b,i in(((dx0,dz0),(dx0,dz1),'dark'),((dx0,dz1),(dx1,dz1),'dark'),((dx1,dz1),(dx1,dz0),'dark'),((dx1,dz0),(dx0,dz0),'tread')): grid(B,[[(a[0],0,a[1]),(b[0],0,b[1])],[(a[0],1.0,a[1]),(b[0],1.0,b[1])]],i,flip=True)
    grid(B,[[(dx0,1.0,dz0),(dx1,1.0,dz0)],[(dx0,1.0,dz1),(dx1,1.0,dz1)]],'shutter')
    for x in(dx0-.05,dx1+.05): box(B,(x,-.02,(dz0+dz1)/2),(.10,.05,dz1-dz0+.2),'orange',.012)
    box(B,(0,-.02,dz1+.05),(dx1-dx0+.2,.05,.10),'orange',.012); box(B,(0,-.05,dz1+.32),(1.0,.08,.2),'lamp',.012)
    for s in(1,-1): box(B,(s*2.1,-.08,-.95),(1.5,.16,1.1),'dark',.02); [box(B,(s*2.1+.42*i,-.166,-.75),(.34,.012,.45),'shutter',.004) for i in(-1,0,1)]; box(B,(s*2.1,-.06,1.2),(1.8,.10,.9),'cream',.03); [cyl(B,(s*2.1+.5*i,-.12,.55),(s*2.1+.5*i,-.12,-.4),.03,'metal',8) for i in(-1,0,1)]
    ends(g,0,-1)
if W=='tail':
    g='Tail'; up=math.tan(math.radians(RUP)); YR=-(HC-FL)/up; low=lambda y:FL-y*up              # line of the shut ramp's top
    UT=.24; ys=[*lin(0,YR,16),*lin(YR,TY,3)[1:]]; top=lambda y:.12*sm((-y-1.5)/4.5)              # roof dips slightly aft
    def acut(y,z):
        lo,hi=0,180
        for _ in range(30): m=(lo+hi)/2; (lo,hi)=(m,hi) if O(0,m)[2]>z else (lo,m)
        return lo
    zc=lambda y:min(HC+.02,low(y)-UT*(1 if y<-.2 else -y/.2)) if y>YR else HC+.02
    def P(y,a,d=0): q=O(0,a,d); return (q[0]*tk(y),y,q[2]-(top(y) if q[2]>HC+.1 else 0))
    for s in(1,-1):
        grid(g,[[P(y,s*a) for a in lin(0,1,40) for a in [a*acut(y,max(BB+.001,zc(y)))]] for y in ys],'skin',flip=s>0)
        # inner side wall, from the ceiling down to the ramp line
        def wall(y): f=max(FL,low(y)-.02); r=[(x,z) for x,z in hbox()][:6]; pts=[(HW,FL)]+r[1:]; return [(s*x,y,max(z,min(f,HC-.001))) for x,z in pts]+[(0,y,HC)]
        yw=lin(0,YR+.02,12); grid(g,[wall(y) for y in yw],'lining',flip=s>0)
        jo=[P(y,s*acut(y,max(BB+.001,zc(y)))) for y in yw]; ji=[(s*HW,y,min(HC-.001,max(FL,low(y)-.02))) for y in yw]; jm=[tuple(i[k]+(o[k]-i[k])*min(1,.10/max(.11,abs(o[0]-i[0]))) for k in range(3)) for o,i in zip(jo,ji)]
        grid(g,[jo,jm],'dark',flip=s<0); grid(g,[jm,ji],'orange',flip=s<0)
        cyl(g,(s*(HW-.12),-.5,1.75),(s*(HW-.12),-1.35,.75),.09,'dark',12); cyl(g,(s*(HW-.12),-1.25,.87),(s*(HW-.12),-1.75,.28),.055,'chrome',10); box(g,(s*(HW-.16),-1.6,2.02),(.14,2.6,.07),'lamp',.012,rot=('Y',s*35)); box(g,(s*1.75,-2.2,HC-.03),(.26,3.6,.07),'lamp',.012)
    grid(g,[[(x,YR,HC) for x in lin(-HW,HW,7)],[(x,TY,HC+.02) for x in lin(-HW,HW,7)]],'dark'); e=[P(TY,a) for a in lin(-1,1,30) for a in [a*acut(TY,HC+.02)]]; grid(g,[e,[(p[0],TY,HC+.02) for p in e]],'dark',flip=True)
    for y in(0,): skin(g,[-.10,0],[a for a in AN if a<=128],'band',.012); skin(g,[-.10,0],[a for a in AN if a>=232],'band',.012)
    ends(g,0,1); cyl(g,(0,-4.6,HC+.3),(0,-6.6,HC+.32),.10,'metal',10,r2=.03); box(g,(0,-4.2,HC+.35),(.5,1.2,.24),'dark',.05)
    # rear deck between the booms: carries the roof on to a thin pointed edge
    W0=BW*tk(TY); ye=lambda x:-11.6+.92*abs(x); zr=lambda x:max(HC+.10,.2+(BT-.2)*(1-min(.999,abs(x)/W0)**BP)**(1/BP)-.12); XD=sorted({*lin(-3.55,3.55,15),0.0}); T=lin(0,1,9)
    dt=lambda x,t:(x,TY+.02+(ye(x)-TY)*t,zr(x)+(2.60-zr(x))*sm(t)); db=lambda x,t:(x,TY+.02+(ye(x)-TY)*t,HC+.02+.02*t)
    grid(g,[[dt(x,t) for x in XD] for t in T],'skin',flip=True); grid(g,[[db(x,t) for x in XD] for t in T],'dark'); grid(g,[[dt(x,1) for x in XD],[db(x,1) for x in XD]],'orange',flip=True)
    for s in(1,-1): box(g,(s*1.55,-7.6,2.72),(.07,3.2,.09),'dark',.012); box('LampR',(s*1.9,ye(1.9)+.02,2.57),(.42,.07,.05),'red',.01,rot=('Z',s*42.6)); lathe(g,[(-1.0,.01),(-.7,.10),(.2,.15),(.8,.08),(1.0,.01)],'skin',12,'Y',(s*2.45,-7.2,2.66))
    lo=[O(0,q) for q in lin(128,232,16)]; grid(g,[[(p[0],-.012,p[2]) for p in lo],[(max(-HW,min(HW,p[0])),-.012,FL-.004) for p in lo]],'dark',flip=True)      # sill under the ramp hinge, facing aft
    # the ramp, modelled shut
    r='ramp'; n=12; C_,S_a=math.cos(math.radians(RUP)),math.sin(math.radians(RUP)); X=HW-.03; Q=lambda x,l,d:(x,-l*C_-d*S_a*-1*-1,FL+l*S_a-d*C_); th=lambda l,x=9:UT*min(1,.25+l*1.4)*min(1,.12+(RAMP-l)/1.1)+max(0,min(1,(X-.10-abs(x))/1.55))*min(.58*sm((l-.35)/2.2),max(0,.80*(1.6-.2286*l)-UT)*sm((RAMP-.15-l)/2.0)); xs=[-X,-X+.10,-2.95,-2.2,-1.1,0,1.1,2.2,2.95,X-.10,X]; ls=lin(.02,RAMP,n); ls=sorted({*ls,.5,RAMP-.5,RAMP-1.0})
    grid(r,[[Q(x,l,0) for x in xs] for l in ls],'tread',flip=True); ls=sorted({*ls,*lin(.4,3.4,7)}); grid(r,[[Q(x,l,th(l,x)) for x in xs] for l in ls],'skin',sharp=12)
    for x in(-3,-1.5,0,1.5,3): cyl(r,Q(x-.28,.05,.03),Q(x+.28,.05,.03),.075,'metal',12)
    for s in(1,-1): box(r,Q(s*1.95,2.1,th(2.1,1.95)+.01),(.5,.7,.03),'dark',.01,rot=('X',-RUP)); box(r,Q(s*2.95,5.0,th(5.0,2.95)+.02),(.10,1.5,.05),'dark',.01,rot=('X',-RUP))
    for s in(1,-1): grid(r,[[Q(s*X,l,0) for l in ls],[Q(s*X,l,th(l)) for l in ls]],'dark',flip=s<0); box(r,Q(s*(X-.06),RAMP/2,-.06),(.10,RAMP-.8,.12),'orange',.012,rot=('X',-RUP))
    for l,fl in((ls[0],False),(ls[-1],True)): grid(r,[[Q(x,l,0) for x in xs],[Q(x,l,th(l)) for x in xs]],'orange',flip=fl)
    for i in range(12): box(r,Q(0,.45+.55*i,-.012),(2*X-.4,.05,.028),'metal',.004,rot=('X',-RUP))
    for s in(1,-1): [box(r,Q(s*x,RAMP/2,-.004),(.10,RAMP-.6,.008),'cream',rot=('X',-RUP)) for x in(LANE,)]
A0=[(1,0),(.88,.018),(.74,.040),(.55,.066),(.38,.079),(.2,.076),(.08,.055),(.02,.03),(0,0),(.02,-.02),(.08,-.034),(.2,-.044),(.38,-.046),(.55,-.040),(.74,-.022),(.88,-.010)]
SYM=[(1,0),(.88,.016),(.72,.036),(.5,.052),(.3,.056),(.12,.045),(.03,.024),(0,0),(.03,-.024),(.12,-.045),(.3,-.056),(.5,-.052),(.72,-.036),(.88,-.016)]
part=lambda A,h,m:[p for p in A if (p[0]>=h-1e-6 if m else p[0]<=h+1e-6)]
if W=='wing':
    def lf(g,xs,A,id,keep=False): loft(g,[[(lambda le,c,z,k:(out(x,le-u*c,z+t*c*k) if keep else (x,le-u*c,z+t*c*k)))(*wing(x),thick(x)*1.15) for u,t in A] for x in xs],id,cap0=True,cap1=True,sharp=40)
    def panel(g,x0,x1,h0,h1,mv,keep=False):
        for a,b,A in((x0,h0,A0),(h0,h1,part(A0,.74,0)),(h1,x1,A0)):
            if b-a>.02: lf(g,sorted({*lin(a,b,max(2,int((b-a)/(.35 if a<8 else 1.4))+1))}),A,'skin',keep and a<6)
        lf(mv,lin(h0+.03,h1-.03,8),part(A0,.74,1),'move')
    panel('wingIn',BW-.35,14.6,7.6,14.4,'flap',True); panel('wingOut',14.6,24.0,15.0,22.8,'aileron')
    for g,xs in(('wingIn',(8.2,11.4)),('wingOut',(16.2,19.4))):
        for x in xs: le,c,z=wing(x); q=.16+.02*c; lathe(g,[(-c*.44,.02),(-c*.32,q*.6),(-c*.08,q),(c*.10,q*.75),(c*.2,.02)],'skin',14,'Y',(x,le-c*.70,z-.045*c))
    # tips curl up in one smooth sweep
    x0=24.0; le,c,z=wing(x0); R=[]
    for i in range(11):
        u=i/10; t=u*82; r=2.0; px=x0+r*math.sin(math.radians(t)); pz=z+r*(1-math.cos(math.radians(t))); ex=max(0,u-.55)*2.6; px+=ex*math.cos(math.radians(t)); pz+=ex*math.sin(math.radians(t)); cc=c*(1-.72*u); y=le-.62*2.2*u-1.5*u*u; n=Vector((-math.sin(math.radians(t)),0,math.cos(math.radians(t)))); R.append([tuple(Vector((px,y-a*cc,pz))+n*(b*cc*thick(x0)*1.1)) for a,b in A0])
    loft('wingOut',R,'skin',cap1=True,sharp=50,flip=True); box('TipLamp',(x0+2.25,le-3.1,z+2.4),(.06,.35,.10),'lamp',.01)
    # twin boom (right side), own frame: x from the boom centre, y world from the end of the hold, z world
    bz=2.62; prof=[(9.6,.02,2.75),(9.0,.22,2.78),(7.6,.50,2.80),(5.0,.74,2.80),(1.0,.84,2.76),(-5.0,.86,2.62),(-9.0,.78,2.55),(-11.6,.52,2.55),(-13.2,.20,2.58),(-13.9,.02,2.60)]; pr=sorted(prof); Y=lin(-13.9,9.6,34); f=lambda i,y:float(np.interp(y,[p[0] for p in pr],[p[i] for p in pr])); R=[]
    for y in Y:
        q=[]
        for i in range(28):
            t=2*math.pi*i/28; x=BX+f(1,y)*1.15*math.sin(t); zz=f(2,y)+f(1,y)*math.cos(t); 
            if y>TY: k=tk(min(y,0)); x,_,zz=out(x/k,-1,zz,-.06); x*=k
            q.append((x,y,zz))
        R.append(q)
    loft('boom',R,'skin',cap0=True,cap1=True,sharp=60)
    # fin: canted 22 degrees outwards; tailplane further out. Both in the boom's frame
    ct=math.radians(22); FN=lambda h,y,t:(BX+.30+h*math.sin(ct)+t*math.cos(ct),y,3.10+h*math.cos(ct)-t*math.sin(ct)); ch=lambda h:(-5.6-.62*h,5.2-.56*h)
    def fin(g,hs,A,id): loft(g,[[FN(h,ch(h)[0]-u*ch(h)[1],t*ch(h)[1]*1.05) for u,t in A] for h in hs],id,cap0=True,cap1=True,sharp=40)
    fin('fin',lin(-.55,.5,2),SYM,'skin'); fin('fin',lin(.5,5.0,4),part(SYM,.72,0),'skin'); fin('rudder',lin(.53,4.97,4),part(SYM,.72,1),'move'); fin('fin',lin(5.0,5.9,3),SYM,'skin')
    st=lambda d:(-8.0-.60*d,4.7-.36*d,2.52+.02*d)
    def stab(g,ds,A,id): loft(g,[[(BX+.5+d,st(d)[0]-u*st(d)[1],st(d)[2]+t*st(d)[1]*.9) for u,t in A] for d in ds],id,cap0=True,cap1=True,sharp=40)
    stab('stab',lin(-.2,.7,2),SYM,'skin'); stab('stab',lin(.7,7.3,4),part(SYM,.72,0),'skin'); stab('elev',lin(.73,7.27,4),part(SYM,.72,1),'move'); stab('stab',lin(7.3,7.9,3),SYM,'skin')
if W=='misc':
    g='engine'; lathe(g,[(-1.05,1.0),(-.6,1.16),(.2,1.22),(1.0,1.20),(1.45,1.10),(1.58,1.02),(1.60,.96),(1.52,.90),(1.2,.92),(.7,.95),(-.1,.95)],'skin',36,'Y'); lathe(g,[(1.60,.955),(1.585,1.03),(1.42,1.115)],'chrome',36,'Y',flip=True)
    lathe(g,[(-.1,.95),(-.1,.25)],'black',36,'Y'); lathe(g,[(-1.05,1.0),(-1.05,.93),(-.4,.92)],'dark',36,'Y',flip=True); lathe(g,[(-2.35,.40),(-1.9,.58),(-1.0,.76),(-.4,.78)],'metal',30,'Y'); lathe(g,[(-2.35,.40),(-2.35,.36),(-1.7,.36)],'dark',30,'Y',flip=True); lathe(g,[(-2.9,.02),(-2.5,.18),(-2.0,.28),(-1.7,.30)],'dark',24,'Y'); lathe(g,[(-1.7,.30),(-1.7,.37)],'glowy',30,'Y'); lathe(g,[(-.4,.78),(-.4,.92)],'black',30,'Y')
    for i in range(12): a=2*math.pi*i/12; box(g,(1.005*math.cos(a),-1.10,1.005*math.sin(a)),(.05,.16,.05),'dark',.01)
    for s in(1,-1): grid(g,[[(s*1.18,.9,.25),(s*1.18,-.3,.25)],[(s*1.62,.35,.50),(s*1.62,-.3,.50)]],'skin',flip=s>0); grid(g,[[(s*1.18,.9,.25),(s*1.18,-.3,.25)],[(s*1.62,.35,.50),(s*1.62,-.3,.50)]],'skin',flip=s<0)      # nacelle strakes
    loft(g,[[(.0,a,z),(.17,a-.6,z),(.20,-1.2,z),(.12,-2.8,z),(0,-3.4,z),(-.12,-2.8,z),(-.20,-1.2,z),(-.17,a-.6,z)] for z,a in((1.0,1.0),(1.5,.75),(1.9,-.15))],'skin',cap0=True,cap1=True,sharp=40)
    f='fan'; lathe(f,[(.05,.30),(.35,.22),(.55,.02)],'dark',24,'Y')
    for i in range(22):
        a=2*math.pi*i/22; bm=bmesh.new(); P=[]
        for r,tw in((.26,.16),(.6,.11),(.93,.05)):
            for s in(1,-1): P.append(bm.verts.new((r*math.cos(a)-s*.085*math.sin(a),s*tw,r*math.sin(a)+s*.085*math.cos(a))))
        for k in(0,2): bm.faces.new([P[k],P[k+1],P[k+3],P[k+2]])
        bmesh.ops.duplicate(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:]); bm.faces.ensure_lookup_table(); bmesh.ops.reverse_faces(bm,faces=bm.faces[2:]); bm.verts.ensure_lookup_table()
        for v in bm.verts[len(P):]: v.co.y-=.004
        add(f,bm,'metal')
    # gear pod along the lower edge of the body (right side): x from the centreline, y from its own middle
    sp='sponson'; Q=[(5.2,4.05,4.75,-2.45,-1.7),(4.5,3.75,5.15,-2.8,-1.35),(3.4,3.5,5.45,-3.05,-1.05),(2.0,3.4,5.58,-3.14,-.9),(-2.4,3.4,5.58,-3.14,-.9),(-3.8,3.5,5.42,-3.02,-1.1),(-5.0,3.8,5.1,-2.75,-1.4),(-5.8,4.1,4.75,-2.45,-1.75)]; R=[]
    for y,xa,xb,za,zb in Q: cx,cz,hx,hz=(xa+xb)/2,(za+zb)/2,(xb-xa)/2,(zb-za)/2; R.append([(q[0],y,q[2]) for t in [2*math.pi*i/32 for i in range(32)] for q in [out(cx+hx*math.copysign(abs(math.sin(t))**.6,math.sin(t)),-1,cz+hz*math.copysign(abs(math.cos(t))**.6,math.cos(t)),-.06)]])
    loft(sp,R,'skin',cap0=True,cap1=True,sharp=45); cyl(sp,(5.0,3.6,-1.8),(5.05,4.75,-1.95),.2,'black',14); box(sp,(5.565,.0,-1.7),(.03,1.3,.5),'dark',.01); [box(sp,(5.58,-.38+.38*i,-1.7),(.02,.28,.4),'panel',.004) for i in range(3)]
    for y in(1.5,-1.5): [box(sp,(4.5+k*.45,y,-3.155),(.42,1.55,.03),'black',.006) for k in(-1,0,1)]
    lathe('tyre',[(-.15,.30),(-.16,.46),(-.12,.53),(-.05,.55),(.05,.55),(.12,.53),(.16,.46),(.15,.30)],'rubber',30); lathe('tyre',[(-.15,.30),(-.10,.27),(-.06,.12),(-.10,.001)],'chrome',30,flip=True); lathe('tyre',[(.10,.001),(.06,.12),(.10,.27),(.15,.30)],'chrome',30,flip=True)
    cyl('axle',(-.52,0,0),(.52,0,0),.07,'dark',12); cyl('axle',(0,0,0),(0,0,.55),.09,'chrome',14); cyl('leg',(0,0,.45),(0,0,1.25),.13,'orange',16); box('leg',(0,0,1.22),(.5,.4,.12),'dark',.02); cyl('leg',(0,.0,.75),(0,.55,1.2),.05,'metal',10)
    cyl('naxle',(-.34,0,0),(.34,0,0),.06,'dark',12); cyl('naxle',(0,0,0),(0,0,.5),.075,'chrome',14); cyl('nleg',(0,0,.40),(0,0,1.0),.11,'orange',16); box('nleg',(0,0,1.0),(.45,.5,.10),'dark',.02); cyl('nleg',(0,.02,.6),(0,.5,.98),.045,'metal',10); box('LampF',(0,.13,.62),(.26,.05,.14),'light',.02)
aw={'hold':{'hump':(0,0,12),'beacon':(0,0,12)},'wing':{'flap':(0,-3,0),'aileron':(0,-3,0),'boom':(-14,0,20),'fin':(-14,0,30),'rudder':(-14,-3,30),'stab':(-14,0,45),'elev':(-14,-3,45)},'misc':{'fan':(0,8,0),'sponson':(12,0,0),'tyre':(0,-12,0),'axle':(0,-14,0),'leg':(0,-16,0),'naxle':(0,-18,0),'nleg':(0,-20,0),'LampF':(0,-22,0)},'tail':{'ramp':(0,0,-12)},'nose':{'Bulk':(0,-6,0)}}[W]
if 'pv' in sys.argv:
    for g,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]; len(l)>1 and bpy.ops.object.join(); l[0].name=g
    bpy.ops.wm.save_as_mainfile(filepath=H+f'/pv_{W}.blend'); print('PV',W,{g:len(l[0].data.polygons) for g,l in OBJ.items()}); sys.exit()
finish(W,{'hold':4096,'nose':4096}.get(W,2048),H,samples=8,ao=.7,bevel=.015,away=aw,scale={'tyre':1.2,'fan':.8} if W=='misc' else None)
