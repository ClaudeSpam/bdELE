"""Outside of the airlifter. arg: nose | hold | tail | wing | misc. Each makes one atlas."""
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from kit import *; from shape import *
W=sys.argv[sys.argv.index('--')+1]; start()
_l=lathe
def lathe(*a,flip=False,**k): return _l(*a,flip=not flip,**k)      # profiles here run front-facing outwards
def grid(g,P,id,flip=False,sharp=35,skip=None):
    """P: rows of points."""
    bm=bmesh.new(); V=[[bm.verts.new(p) for p in r] for r in P]
    for i in range(len(V)-1):
        for j in range(len(V[0])-1):
            if skip and skip(i,j): continue
            f=[V[i][j],V[i][j+1],V[i+1][j+1],V[i+1][j]]
            if len({tuple(round(c,4) for c in v.co) for v in f})<3: continue
            bm.faces.new(f[::-1] if flip else f)
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS'); return add(g,bm,id,sharp)
def skin(g,tab,ys,angs,id,d=0,out=True,skip=None,sharp=35): return grid(g,[[S(tab,y,a,d) for a in angs] for y in ys],id,flip=((ys[0]<ys[-1])==(angs[0]<angs[-1]))!=out,skip=skip,sharp=sharp)
OUTR=lambda x,z,r=2.93:(x,z) if math.hypot(x,z)>=r else (x*r/math.hypot(x,z),z*r/math.hypot(x,z))      # keeps fairings out of the hold
def pane(g,tab,y0,y1,a0,a1,id,d=.014,n=5):
    ys=np.linspace(y0,y1,n); an=np.linspace(a0,a1,n); skin(g,tab,ys,an,id,d)
    e=[(y0,a) for a in an]+[(y,a1) for y in ys[1:]]+[(y1,a) for a in an[::-1][1:]]+[(y,a0) for y in ys[::-1][1:]]; s=1 if a1>a0 else -1; grid(g,[[S(tab,*p,d) for p in e],[S(tab,*p,-.02) for p in e]],'black',flip=s<0)
ann=lambda n,a0=0,a1=360:list(np.linspace(a0,a1,n+1))
CYL=[(-60,3,-3,3),(60,3,-3,3)]
AF=134.7                                                                    # where lining meets floor, degrees from the top
arc=lambda r,n=26,a=AF:[(r*math.sin(math.radians(q)),r*math.cos(math.radians(q))) for q in np.linspace(-a,a,n)]
def hold(g,y0,y1):
    """One stretch of cargo hold, open at both ends."""
    L=y0-y1; skin(g,CYL,[y1,(y0+y1)/2,y0],ann(48),'skin')
    for y in(y0-.05,y1+.05): skin(g,CYL,[y-.05,y+.05],ann(48),'band',.012); 
    grid(g,[[(x,y,z) for x,z in arc(RI)] for y in np.linspace(y1,y0,3)],'lining',flip=True)
    n=round(L/1.0)
    for i in range(n):                                                      # frames
        y=y1+(i+.5)*L/n
        for a,b,c in(((RI,y-.05),(2.76,y-.05),0),((2.76,y-.05),(2.76,y+.05),0),((2.76,y+.05),(RI,y+.05),0)): grid(g,[[(x,a[1],z) for x,z in arc(a[0],22)],[(x,b[1],z) for x,z in arc(b[0],22)]],'frame')
    box(g,(0,(y0+y1)/2,FL-.06),(2*HW,L,.12),lambda f:'tread' if f.normal.z>.9 else 'dark')
    for s in(1,-1):
        for i in range(n):
            y=y1+(i+.5)*L/n; [box(g,(s*x,y,FL+.006),(.15,.15,.012),'black',.004) or cyl(g,(s*x-.05,y,FL+.016),(s*x+.05,y,FL+.016),.014,'orange',6) for x in(1.72,.62)]
        box(g,(s*2.0,(y0+y1)/2,FL+.10),(.06,L,.20),'orange',.01)                    # wheel guide rail
        box(g,(s*2.52,(y0+y1)/2,.62),(.14,L,.07),'metal',.01); box(g,(s*2.36,(y0+y1)/2,1.30),(.14,L-.3,.05),'lamp',.01,rot=('Y',s*28))
        for k,z in enumerate((-.35,-.22,-.09)): cyl(g,(s*(2.72-.02*k),y0,z),(s*(2.72-.02*k),y1,z),.025,('orange','metal','black')[k],8,caps=False)
        for i in range(max(1,int(L/2.5))):                                          # folded side seats
            y=y1+(i+.5)*2.5; box(g,(s*2.42,y,-1.18),(.10,1.9,.62),'net',.02,rot=('Y',s*-22)); cyl(g,(s*2.30,y-.95,-.86),(s*2.30,y+.95,-.86),.02,'metal',8)
def ends(g,y,s):                                                            # ring that closes the double wall, facing s*y
    a=[(3*math.sin(math.radians(q)),y,3*math.cos(math.radians(q))) for q in np.linspace(-AF,AF,28)]; b=[(x,y,z) for x,z in arc(RI,28)]; grid(g,[a,b],'dark',flip=s<0)
    lo=[(3*math.sin(math.radians(q)),y,3*math.cos(math.radians(q))) for q in np.linspace(AF,360-AF,14)]; grid(g,[lo,[(p[0]*.95,y,FL-.1) for p in lo]],'dark',flip=s<0)
if W=='hold':
    hold('hold',2.5,-2.5); ends('hold',2.5,1); ends('hold',-2.5,-1)
    for s in(1,-1):                                                         # small round windows
        for y in(-1.5,1.5):
            bm=bmesh.new(); c=Vector(S(CYL,y,s*74,.015)); u=Vector((0,1,0)); n=Vector((c.x,0,c.z)).normalized(); v=n.cross(u)
            for r0,r1,id in((0,.13,'glass'),(.13,.18,'metal')):
                bm=bmesh.new(); A=[[bm.verts.new(c+(u*math.cos(t)+v*math.sin(t))*r) for t in [2*math.pi*i/20 for i in range(20)]] for r in(max(r0,.001),r1)]
                for i in range(20): bm.faces.new([A[0][i],A[1][i],A[1][(i+1)%20],A[0][(i+1)%20]])
                bm.normal_update(); bm.faces.ensure_lookup_table()
                if bm.faces[0].normal.dot(n)<0: bmesh.ops.reverse_faces(bm,faces=bm.faces[:])
                add('hold',bm,id)
    # wing box fairing, lengthways -5..5 round the wing section's middle (world y=-10)
    F=[(5.0,2.98,2.2),(4.2,3.22,2.5),(3.0,3.62,2.75),(1.5,3.82,2.85),(0,3.84,2.88),(-1.8,3.72,2.85),(-3.4,3.44,2.7),(-4.4,3.16,2.45),(-5.0,2.98,2.1)]; tb=smooth(sorted(F and [(y,t,-1.0,w) for y,t,w in F]),18)
    grid('hump',[[(x,q[1],z) for q in P0 for x,z in [OUTR(q[0],q[2])]] for P0 in [ring(t,b,w,y,24,2.7,-92,92) for y,t,b,w in tb]],'skin',sharp=60)
    for y in(2.2,.4,-1.4): box('hump',(0,y,3.86 if y<2 else 3.75),(.5,.7,.05),'dark',.02)
    cyl('hump',(0,1.4,3.8),(0,1.4,4.0),.06,'dark',10); box('hump',(0,-2.6,3.75),(.05,.6,.35),'dark',.015,taper=(1,.5)); box('beacon',(0,-.6,3.89),(.12,.2,.10),'red',.03)
if W=='nose':
    g='Nose'; ys=sorted({*np.linspace(0,8.5,30),*[q for w in FRONT+SIDEW for q in w[:2]]}); skin(g,NS,ys,ann(56),'skin'); skin(g,NS,[.0,.10],ann(48),'band',.012)
    for s in(1,-1):
        for y0,y1,a0,a1 in FRONT+SIDEW: pane(g,NS,y0+.03,y1-.03,s*(a0+.8),s*(a1-.8),'glass')
        skin(g,NS,np.linspace(6.36,7.29,6),[s*a for a in np.linspace(0,52.5,14)],'black',.006); skin(g,NS,np.linspace(4.5,6.4,8),[s*a for a in np.linspace(49.5,69.5,6)],'black',.005)
        for y in(7.55,): pane('LampF',NS,y,y+.28,s*96,s*112,'light',.012)
        cyl(g,S(NS,7.0,s*100),S(NS,7.25,s*102,.32),.018,'metal',8); cyl(g,S(NS,6.8,s*108),S(NS,7.05,s*108,.30),.018,'metal',8)
        for a,b in((8,40),): pass
    lathe(g,[(8.5,.21),(8.56,.12),(8.58,.001)],'dark',20,'Y',(0,0,-1.12)); skin(g,NS,[8.42,8.5],ann(48),'dark',.004)
    y0,y1,z0,z1=CREWD; pane(g,NS,y0,y1,-(180-math.degrees(math.acos(min(1,2.0/3)))) ,-101,'door',.012,8)
    A=-118; box(g,S(NS,y1-.12,-112,.03),(.05,.16,.05),'orange',.01); pane(g,NS,2.3,2.6,-104,-108,'glass',.02)
    cyl(g,(0,8.35,-1.12),(0,9.3,-1.12),.03,'metal',8,r2=.012); [box(g,(0,y,2.99+.12),(.04,.5,.26),'dark',.012,taper=(1,.6)) for y in(1.0,2.6)]; box(g,(0,3.4,-3.05),(.04,.4,.2),'dark',.012)
    # refuelling port over the cockpit
    box(g,(0,3.6,2.97),(.34,.9,.08),'dark',.02); [box(g,(s*.24,3.6,2.965),(.05,1.0,.06),'orange',.01) for s in(1,-1)]
    # bulkhead towards the hold with the doorway, and a short dark lobby behind it
    dx0,dx1,dz0,dz1=DOORB; B='Bulk'; bm=bmesh.new(); xs=sorted({*np.linspace(-2.84,2.84,24),dx0,dx1}); zs=sorted({*np.linspace(FL-.14,2.84,22),dz0,dz1})
    for i in range(len(xs)-1):
        for j in range(len(zs)-1):
            a,b,c,d=xs[i],xs[i+1],zs[j],zs[j+1]
            if dx0<=a and b<=dx1 and dz0<=c and d<=dz1: continue
            q=[(a,c),(b,c),(b,d),(a,d)]; q=[(p[0],p[1]) if math.hypot(*p)<=2.9 else tuple(k*2.9/math.hypot(*p) for k in p) for p in q]
            if len({tuple(np.round(p,4)) for p in q})<3: continue
            try: bm.faces.new([bm.verts.new((x,-.004,z)) for x,z in q])
            except ValueError: pass
    add(B,bm,'panel'); 
    for s,a,b in((0,(dx0,dz0),(dx0,dz1)),(1,(dx1,dz1),(dx1,dz0)),(2,(dx0,dz1),(dx1,dz1)),(3,(dx1,dz0),(dx0,dz0))): grid(B,[[(a[0],0,a[1]),(b[0],0,b[1])],[(a[0],1.0,a[1]),(b[0],1.0,b[1])]],'dark' if s<3 else 'tread')
    grid(B,[[(dx0,1.0,dz0),(dx1,1.0,dz0)],[(dx0,1.0,dz1),(dx1,1.0,dz1)]],'shutter')
    for x in(dx0-.05,dx1+.05): box(B,(x,-.02,(dz0+dz1)/2),(.10,.05,dz1-dz0+.2),'orange',.012)
    box(B,((dx0+dx1)/2,-.02,dz1+.05),(dx1-dx0+.2,.05,.10),'orange',.012); box(B,(.8,-.05,-.9),(1.2,.10,1.0),'dark',.02); [box(B,(.45+.35*i,-.105,-.75),(.28,.012,.4),'shutter',.004) for i in range(3)]; box(B,(0,-.05,1.3),(2.2,.09,.5),'dark',.03); box(B,(0,-.10,1.3),(1.9,.012,.34),'lamp',.004)
    ends(g,0,-1)
if W=='tail':
    g='Tail'; YD=DOOR[1]; ys=[*np.linspace(0,YD,24)]
    def half(k,d,id,out,ys): 
        for s in(1,-1): grid(g,[[S(TS,y,s*a,d) for a in np.linspace(0,cut(y,XO(y)),26)] for y in ys],id,flip=(s>0)==out)
    half(1,0,'skin',True,ys); half(1,-.16,'lining',False,ys)
    for s in(1,-1):                                                       # sill between skin and lining
        grid(g,[[S(TS,y,s*cut(y,XO(y)),0) for y in ys],[S(TS,y,s*cut(y,XO(y)),-.16) for y in ys]],'orange',flip=s>0)
        for y in np.arange(-.6,-10.6,-1.0): 
            for d0,d1,o0,o1 in((-.16,-.24,.05,.05),(-.24,-.24,.05,-.05),(-.24,-.16,-.05,-.05)): grid(g,[[S(TS,y+o0,s*a,d0) for a in np.linspace(0,cut(y,XO(y))-2,16)],[S(TS,y+o1,s*a,d1) for a in np.linspace(0,cut(y,XO(y))-2,16)]],'frame',flip=s>0)
        box(g,(s*2.28,-3.4,1.45),(.14,5.6,.05),'lamp',.01,rot=('Y',s*28))
        # ramp jacks
        cyl(g,(s*2.12,-1.2,.3),(s*2.12,-2.6,-1.0),.07,'dark',12); cyl(g,(s*2.12,-2.5,-.9),(s*2.12,-3.3,-1.65),.045,'chrome',10)
    skin(g,TS,[*np.linspace(-14.8,YD,14)],ann(48),'skin'); skin(g,TS,[-.10,0],ann(48),'band',.012,skip=lambda i,j:130<(j+.5)*7.5<230)
    a=[S(TS,YD+.01,q,-.05) for q in np.linspace(0,360,40)]; c=S(TS,YD,0,0); grid(g,[a,[(0,YD+.01,1.9)]*40],'dark',flip=True); ends(g,0,1)
    # fin root fairing, tail lamp
    fr=[(-2.6,.05,3.0),(-4.0,.30,3.18),(-6.5,.42,3.40),(-10.5,.42,3.40),(-12.6,.20,3.15),(-13.6,.04,2.85)]
    grid(g,[[(x,y,z) for x,z in [(w*math.sin(q),2.6+(t-2.6)*max(0,math.cos(q))**.6) for q in np.linspace(-math.pi/2,math.pi/2,13)]] for y,w,t in reversed(fr)],'skin',sharp=60); cyl('LampR',(0,-14.7,2.35),(0,-14.95,2.35),.10,'red',14,r2=.04)
    # ramp, modelled shut
    r='ramp'; up=math.tan(math.radians(RUP)); top=lambda y:FL-y*up; n=14; yr=np.linspace(-.02,-RAMP*math.cos(math.radians(RUP)),n); X=1.94
    under=lambda y,x:min(top(y)-.06,S(TS,y,cut(y,XO(y)),0)[2] if abs(x)>=1.9 else S(TS,y,180-math.degrees(math.asin(min(1,abs(x)/sect(TS,y)[2]))),0)[2])
    grid(r,[[(x,y,top(y)) for x in(-X,-1.2,-.4,.4,1.2,X)] for y in yr],'tread',flip=False); xs=np.linspace(-X,X,13); grid(r,[[(x,y,under(y,x)) for x in xs] for y in yr],'skin',flip=True)
    for s in(1,-1): grid(r,[[(s*X,y,top(y)) for y in yr],[(s*X,y,under(y,s*X)) for y in yr]],'dark',flip=s<0); box(r,(s*1.88,yr[-1]/2,top(yr[-1]/2)+.05),(.08,RAMP-.3,.10),'orange',.01,rot=('X',-RUP))
    grid(r,[[(x,yr[0],top(yr[0])) for x in xs],[(x,yr[0],under(yr[0],x)) for x in xs]],'dark',flip=False); y=yr[-1]; grid(r,[[(x,y,top(y)) for x in xs],[(x,y,under(y,x)) for x in xs]],'orange',flip=True)
    for i in range(7): y=-.6-.9*i; box(r,(0,y,top(y)+.01),(3.5,.05,.025),'metal',.004,rot=('X',-RUP))
    # upper cargo door, shut
    d='cdoor'; yd=np.linspace(DOOR[0]-.02,DOOR[1]+.02,12); xf=np.linspace(-1,1,15); pt=lambda y,u,o:S(TS,y,180-math.degrees(math.asin(u*(XO(y)-.02)/sect(TS,y)[2])),o)
    grid(d,[[pt(y,u,0) for u in xf] for y in yd],'skin',flip=True); grid(d,[[pt(y,u,-.12) for u in xf] for y in yd],'lining',flip=False)
    e=[(yd[0],u) for u in xf]+[(y,1) for y in yd[1:]]+[(yd[-1],u) for u in xf[::-1][1:]]+[(y,-1) for y in yd[::-1][1:]]; grid(d,[[pt(y,u,0) for y,u in e],[pt(y,u,-.12) for y,u in e]],'orange')
def foil(g,st,id,hinge=None,sharp=40,cap=(True,True),part='all'):
    """st: list of (le point, chord, thickness scale, up vector sign) as functions -> stations [(x,y,z,c,t)]. hinge: chord fraction where the movable part starts."""
    A=[(1,0),(.88,.018),(.74,.040),(.55,.066),(.38,.079),(.2,.076),(.08,.055),(.02,.03),(0,0),(.02,-.02),(.08,-.034),(.2,-.044),(.38,-.046),(.55,-.040),(.74,-.022),(.88,-.010)]
    if part=='fix' and hinge: A=[(u,t) for u,t in A if u<=hinge+1e-6]
    if part=='mov': A=[(u,t) for u,t in A if u>=hinge-1e-6]
    return A
def loftfoil(g,rows,A,id,vert=False,fl=False):
    R=[[((x,y-u*c,z+t*c*k) if not vert else (x+(t+.0)*c*k,y-u*c,z)) for u,t in A] for x,y,z,c,k in rows]; o=loft(g,R,id,cap0=True,cap1=True,sharp=40); return o
SYM=[(1,0),(.88,.016),(.72,.036),(.5,.052),(.3,.056),(.12,.045),(.03,.024),(0,0),(.03,-.024),(.12,-.045),(.3,-.056),(.5,-.052),(.72,-.036),(.88,-.016)]
if W=='wing':
    ident=lambda f:'skin'
    def panel(g,x0,x1,hx0,hx1,mv,h=.74):
        """A length of wing whose trailing edge between hx0 and hx1 is a separate moving surface."""
        full=foil(g,0,0); fix=foil(g,0,0,h,part='fix'); mov=foil(g,0,0,h,part='mov'); st=lambda xs:[(x,wing(x)[0],wing(x)[2],wing(x)[1],1.08) for x in xs]
        for a,b,A in((x0,hx0,full),(hx0,hx1,fix),(hx1,x1,full)):
            if b-a>.02: loftfoil(g,st(np.linspace(a,b,max(2,int((b-a)/1.5)+1))),A,'skin')
        loftfoil(mv,st(np.linspace(hx0+.02,hx1-.02,6)),mov,'move')
    panel('wingIn',2.0,10.6,2.9,10.3,'flap'); panel('wingOut',10.6,20.0,11.0,18.6,'aileron')
    for x in(4.2,6.6,9.4): le,c,z=wing(x); lathe('wingIn',[(-c*.42,.02),(-c*.30,.10),(-c*.05,.17),(c*.12,.12),(c*.2,.02)],'skin',14,'Y',(x,le-c*.70,z-.05*c-.02))
    for x in(12.4,15.4): le,c,z=wing(x); lathe('wingOut',[(-c*.42,.02),(-c*.30,.08),(-c*.05,.13),(c*.12,.09),(c*.2,.02)],'skin',14,'Y',(x,le-c*.70,z-.05*c-.02))
    # raked winglet
    le,c,z=wing(20.0); rows=[(20.0,le,z,c,1.08),(20.35,le-.35,z+.10,c*.9,1.0),(20.62,le-.85,z+.45,c*.74,.9),(20.85,le-1.65,z+1.25,c*.52,.9),(21.0,le-2.5,z+2.1,c*.30,.9)]
    R=[]
    for i,(x,y,zz,cc,k) in enumerate(rows):
        t=[0,25,55,72,78][i]; n=Vector((-math.sin(math.radians(t)),0,math.cos(math.radians(t)))); R.append([tuple(Vector((x,y-u*cc,zz))+n*(q*cc*k)) for u,q in foil(0,0,0)])
    loft('wingOut',R,'orange',cap0=False,cap1=True,sharp=50)
    # fin (own frame: root at z=0, y=0 at root leading edge) and tailplane
    fr=lambda z:(-.50*z,7.0-.45*z); 
    def fin(g,z0,z1,A,id,n=4): loft(g,[[(t*fr(z)[1]*1.05,fr(z)[0]-u*fr(z)[1],z) for u,t in A] for z in np.linspace(z0,z1,n)],id,cap0=True,cap1=True,sharp=40)
    sf=[p for p in SYM if p[0]<=.72]; sm=[p for p in SYM if p[0]>=.72]; fin('fin',-.35,.4,SYM,'skin',2); fin('fin',.4,5.7,sf,'skin'); fin('rudder',.43,5.67,sm,'move'); fin('fin',5.7,6.25,SYM,'skin',2)
    y0,c=fr(6.25); lathe('fin',[(-c-1.0,.02),(-c-.3,.20),(-c*.55,.40),(-.6,.42),(.2,.30),(.75,.02)],'skin',18,'Y',(0,y0,6.25))
    st=lambda x:(x,-.42*x,-.03*x,3.7-.30*x); sf2=[(u,t) for u,t in SYM if u<=.72]
    for s in(1,-1):
        rw=lambda A,g,a,b,id:loft(g,[[(s*x,st(x)[1]-u*st(x)[3],st(x)[2]+t*st(x)[3]) for u,t in A] for x in np.linspace(a,b,4)],id,cap0=True,cap1=True,sharp=40)
        rw(sf2,'stab',0,6.7,'skin'); rw([p for p in SYM if p[0]>=.72],'elev',.35,6.4,'move'); rw([p for p in SYM if p[0]>=.72],'stab',0,.33,'skin'); rw([p for p in SYM if p[0]>=.72],'stab',6.42,6.7,'skin')
if W=='misc':
    g='engine'      # axis along y, intake forward, pylon up to z=1.75
    lathe(g,[(-1.05,1.0),(-.6,1.16),(.2,1.22),(1.0,1.20),(1.45,1.10),(1.58,1.02),(1.60,.96),(1.52,.90),(1.2,.92),(.7,.95),(-.1,.95)],'skin',36,'Y'); lathe(g,[(1.60,.955),(1.585,1.03),(1.42,1.115)],'chrome',36,'Y',flip=True)
    lathe(g,[(-.1,.95),(-.1,.25)],'black',36,'Y'); lathe(g,[(-1.05,1.0),(-1.05,.93),(-.4,.92)],'dark',36,'Y',flip=True); lathe(g,[(-2.35,.40),(-1.9,.58),(-1.0,.76),(-.4,.78)],'metal',30,'Y'); lathe(g,[(-2.35,.40),(-2.35,.36),(-1.7,.36)],'dark',30,'Y',flip=True); lathe(g,[(-2.9,.02),(-2.5,.18),(-2.0,.28),(-1.7,.30)],'dark',24,'Y'); lathe(g,[(-1.7,.30),(-1.7,.37)],'glowy',30,'Y')
    lathe(g,[(-.4,.78),(-.4,.92)],'black',30,'Y')
    for i in range(12): a=2*math.pi*i/12; box(g,(1.005*math.cos(a),-1.10,1.005*math.sin(a)),(.05,.16,.05),'dark',.01)
    st=[(-1.5,.9,1.0),(-.4,1.05,1.0),(.6,1.2,.8),(1.3,1.45,.2)]
    loft(g,[[(.0,a,z),(.17,a-.6,z),(.20,-1.2,z),(.12,-2.8,z),(0,-3.4,z),(-.12,-2.8,z),(-.20,-1.2,z),(-.17,a-.6,z)] for z,a in((1.0,1.0),(1.5,.75),(1.85,.05))],'skin',cap0=True,cap1=True,sharp=40)
    f='fan'; lathe(f,[(.05,.30),(.35,.22),(.55,.02)],'dark',24,'Y'); 
    for i in range(22):
        a=2*math.pi*i/22; bm=bmesh.new(); P=[]
        for r,tw in((.26,.16),(.6,.11),(.93,.05)):
            for s in(1,-1): P.append(bm.verts.new((r*math.cos(a)-s*.085*math.sin(a),s*tw,r*math.sin(a)+s*.085*math.cos(a))))
        for k in(0,2): bm.faces.new([P[k],P[k+1],P[k+3],P[k+2]]); 
        bmesh.ops.duplicate(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:]); bmesh.ops.reverse_faces(bm,faces=bm.faces[2:]); 
        for v in bm.verts[len(P):]: v.co.y-=.004
        add(f,bm,'metal')
    # sponson for the right side: x measured from the fuselage centreline, y round its own middle
    sp='sponson'; Q=[(4.4,2.62,2.9,-2.3,-1.7),(3.9,2.4,3.3,-2.75,-1.35),(3.0,2.2,3.75,-3.1,-1.0),(1.8,2.2,3.98,-3.18,-.85),(-2.2,2.2,3.98,-3.18,-.85),(-3.2,2.2,3.7,-3.05,-1.05),(-4.1,2.4,3.2,-2.7,-1.4),(-4.5,2.6,2.9,-2.35,-1.75)]
    R=[]
    for y,xa,xb,za,zb in Q: cx,cz,hx,hz=(xa+xb)/2,(za+zb)/2,(xb-xa)/2,(zb-za)/2; R.append([(q[0],y,q[1]) for t in [2*math.pi*i/28 for i in range(28)] for q in [OUTR(cx+hx*math.copysign(abs(math.sin(t))**.55,math.sin(t)),cz+hz*math.copysign(abs(math.cos(t))**.55,math.cos(t)))]])
    loft(sp,R,'skin',cap0=True,cap1=True,sharp=40); cyl(sp,(3.5,3.2,-1.75),(3.62,4.05,-1.9),.18,'black',14); box(sp,(3.97,.0,-1.5),(.03,1.2,.5),'dark',.01); [box(sp,(3.985,-.35+.35*i,-1.5),(.02,.25,.4),'panel',.004) for i in range(3)]
    for y in(1.3,-1.3): [box(sp,(3.15+k*.45,y,-3.195),(.42,1.55,.03),'black',.006) for k in(-1,0,1)]
    # gear, wheel centre at the origin; the leg runs up to the mount
    lathe('tyre',[(-.15,.30),(-.16,.46),(-.12,.53),(-.05,.55),(.05,.55),(.12,.53),(.16,.46),(.15,.30)],'rubber',30,flip=False); lathe('tyre',[(-.15,.30),(-.10,.27),(-.06,.12),(-.10,.001)],'chrome',30,flip=True); lathe('tyre',[(.10,.001),(.06,.12),(.10,.27),(.15,.30)],'chrome',30,flip=True)
    cyl('axle',(-.52,0,0),(.52,0,0),.07,'dark',12); cyl('axle',(0,0,0),(0,0,.55),.09,'chrome',14); cyl('leg',(0,0,.45),(0,0,1.25),.13,'orange',16); box('leg',(0,0,1.22),(.5,.4,.12),'dark',.02); cyl('leg',(0,.0,.75),(0,.55,1.2),.05,'metal',10)
    cyl('naxle',(-.34,0,0),(.34,0,0),.06,'dark',12); cyl('naxle',(0,0,0),(0,0,.5),.075,'chrome',14); cyl('nleg',(0,0,.40),(0,0,1.0),.11,'orange',16); box('nleg',(0,0,1.0),(.45,.5,.10),'dark',.02); cyl('nleg',(0,.02,.6),(0,.5,.98),.045,'metal',10); box('LampF',(0,.13,.62),(.26,.05,.14),'light',.02)
sz={'nose':2048,'hold':4096,'tail':2048,'wing':2048,'misc':2048}[W]
aw={'hump':(0,0,12),'beacon':(0,0,12)} if W=='hold' else {'flap':(0,-3,0),'aileron':(0,-3,0),'fin':(-12,0,0),'rudder':(-12,-3,0),'stab':(-30,0,0),'elev':(-30,-3,0)} if W=='wing' else {'fan':(0,8,0),'sponson':(10,0,0),'tyre':(0,-12,0),'axle':(0,-14,0),'leg':(0,-16,0),'naxle':(0,-18,0),'nleg':(0,-20,0),'LampF':(0,-22,0)} if W=='misc' else {'ramp':(0,0,-8),'cdoor':(0,0,-14)} if W=='tail' else {'Bulk':(0,-6,0)}
if 'pv' in sys.argv:
    for g,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]; len(l)>1 and bpy.ops.object.join(); l[0].name=g
    bpy.ops.wm.save_as_mainfile(filepath=H+f'/pv_{W}.blend'); print('PV',W,{g:len(l[0].data.polygons) for g,l in OBJ.items()}); sys.exit()
finish(W,sz,H,samples=8,ao=.7,bevel=.015,away=aw,scale={'tyre':1.2,'fan':.8} if W=='misc' else None)
