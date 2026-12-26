"""Outside of the Meridian family. Every version's pieces are built; the viewer and exporter pick what each needs. args after --: quick | bake"""
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from kit import *; from shape import *
start(); lin=lambda a,b,n:[float(v) for v in np.linspace(a,b,n)]
def grid(g,P,id,flip=False,skip=None,sharp=35):
    bm=bmesh.new(); V=[[bm.verts.new(p) for p in r] for r in P]
    for i in range(len(V)-1):
        for j in range(len(V[0])-1):
            if skip and skip(i,j): continue
            f=[V[i][j],V[i][j+1],V[i+1][j+1],V[i+1][j]]
            if len({tuple(round(c,4) for c in v.co) for v in f})<3: continue
            bm.faces.new(f[::-1] if flip else f)
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS'); return add(g,bm,id,sharp)
def out(g,P,id,s,**k): return grid(g,P,id,flip=s<0,**k)
# ================= fuselage
N=64; AN=lin(0,360,N+1)
def tube(g,ys,id='skin',a=AN,skip=None): grid(g,[[O(y,q) for q in a] for y in ys],id,flip=ys[0]>ys[-1],skip=skip)
tube('Nose',[19.75,19.71]+lin(19.62,18.6,7)+lin(18.4,J[0],22)); tube('Front',lin(J[0],J[1],5)); tube('Centre',lin(J[1],J[2],6))
RA=62                                        # half angle of the cargo ramp, measured from the bottom
ty=sorted({*lin(J[2],-21.6,26),RY1},reverse=True); tube('Tail',ty,a=[q for q in AN if q<=180-RA or q>=180+RA] and AN,skip=lambda i,j:ty[i+1]>=RY1-1e-6 and 180-RA<=(AN[j]+AN[j+1])/2<=180+RA)
ry=[y for y in ty if y>=RY1-1e-6]; ra=[AN[j] for j in range(N+1) if 180-RA<=(AN[min(j,N-1)]+AN[min(j+1,N)])/2<=180+RA]; ra=sorted({*ra,ra[-1]+360/N}); 
grid('TailBelly',[[O(y,q) for q in ra] for y in ry],'skin',flip=True); grid('Ramp',[[O(y,q) for q in ra] for y in ry],'skin',flip=True)
grid('Ramp',[[(x*.99,y,max(FL if y>-9 else -99,O(y,180)[2]+.16)) for x in lin(-1,1,7) for x in [x*abs(O(y,ra[0])[0])]] for y in ry],'tread')
# tail end: exhaust of the small engine
t,b,w=fus(-21.6); R=lambda k,y:[(w*k*math.sin(math.radians(q)),y,(t+b)/2+(t-b)/2*k*math.cos(math.radians(q))) for q in lin(0,360,33)]
grid('Tail',[R(1,-21.6),R(.8,-21.66),R(.72,-21.5),R(.6,-21.1),R(.01,-21.1)],lambda f:'metal' if f.calc_center_median().y<-21.55 else 'black',flip=True)
def bil(q,n=6,m=8):
    "patch between four (y, angle) corners"
    (a,b,c,d)=q; return [[tuple((1-u)*((1-v)*a[k]+v*b[k])+u*((1-v)*d[k]+v*c[k]) for k in(0,1)) for v in lin(0,1,m)] for u in lin(0,1,n)]
def pane(g,q,s,id,d,edge='black'):
    P=[[O(y,s*a,d) for y,a in r] for r in bil(q)]; out(g,P,id,s); 
    e=bil(q); e=e[0]+[r[-1] for r in e[1:]]+e[-1][::-1][1:]+[r[0] for r in e[::-1][1:]]; out(g,[[O(y,s*a,-.02) for y,a in e],[O(y,s*a,d) for y,a in e]],edge,s)
def inset(q,k):
    c=[sum(p[i] for p in q)/4 for i in(0,1)]; return [tuple(p[i]+(c[i]-p[i])*k[i] for i in(0,1)) for p in q]
# windscreen: four big flush panes, mask round them
W1=[(17.98,1.6),(17.42,50),(16.52,39),(16.86,1.6)]; W2=[(17.36,53.5),(15.72,70),(15.55,55),(16.46,42)]
for s in(1,-1):
    pane('Nose',[(18.10,0),(17.48,53),(16.42,39.5),(16.74,0)],s,'mask',.006); pane('Nose',[(17.50,51),(15.46,73),(15.34,53),(16.36,38)],s,'mask',.005)
    pane('Nose',W1,s,'glass',.014); pane('Nose',W2,s,'glass',.014)
    cyl('Nose',O(17.93,s*8,.03),O(17.18,s*24,.03),.011,'black',6); box('Nose',O(17.95,s*8,.02),(.07,.07,.05),'black',.01)
# seams and antennae
for y,g in((18.95,'Nose'),):
    grid(g,[[O(y+d,q,.003) for q in AN] for d in(.012,-.012)],'seam',flip=True)
for y,z,g in((8.4,1,'Front'),(1.0,1,'Centre'),(-4.6,1,'Centre'),(9.8,-1,'Front')):
    tt,bb,_=fus(y); zz=tt if z>0 else bb; loft(g,[[(-.02,y+.24,zz-z*.02),(.02,y+.24,zz-z*.02),(.02,y-.24,zz-z*.02),(-.02,y-.24,zz-z*.02)],[(-.008,y+.02,zz+z*.34),(.008,y+.02,zz+z*.34),(.008,y-.24,zz+z*.34),(-.008,y-.24,zz+z*.34)]],'trim',cap0=True,cap1=True,flip=z>0)
for y,z in((3.9,1),(-3.0,1)): lathe('Centre' if y<3 else 'Front',[(-.10,.12),(-.02,.12),(.05,.07),(.07,.001)],'red' ,12,'Z',(0,y,fus(y)[0]+.02))
lathe('Front',[(-1.35,.001),(-1.1,.16),(-.4,.27),(.5,.25),(1.1,.12),(1.3,.001)],'skin',14,'Y',(0,10.2,2.02),flip=True)       # satellite aerial hump
for s in(1,-1):
    for y,a in((18.55,86),(18.35,97)): p=O(y,s*a,0); q=O(y,s*a,.13); cyl('Nose',p,q,.012,'metal',6); cyl('Nose',q,(q[0],q[1]+.2,q[2]),.012,'metal',6)
    pane('Nose',[(14.3,88),(14.3,93),(13.95,93),(13.95,88)],s,'metal',.006)
# doors and windows: flat patches laid on the skin, the same for left and right
DOORS=[(13.05,'Nose'),(6.7,'Front'),(-6.55,'Centre'),(-13.0,'Tail')]
def patch(g,y,z,w,h,s,id,d,r=.0,n=6,m=5):
    "rounded rectangle on the skin"
    P=[]; k=5
    for cy,cz,a0 in((w/2-r,h/2-r,0),(-w/2+r,h/2-r,90),(-w/2+r,-h/2+r,180),(w/2-r,-h/2+r,270)): P+=[(y+cy+r*math.cos(math.radians(a0+90*i/k)),z+cz+r*math.sin(math.radians(a0+90*i/k))) for i in range(k+1)] if r else [(y+cy,z+cz)]
    P.append(P[0]); rings=[[SX(y+(a-y)*q,z+(c-z)*q,s,d) for a,c in P] for q in((0.001,.35,.7,1) if h>.6 else (.001,1))]; rings.append([SX(a,c,s,-.02) for a,c in P]); grid(g,rings,id,flip=s<0,sharp=50)
def door(g,y,z,w,h,s):
    patch(g,y,z,w+.07,h+.07,s,'seam',.004,.12); patch(g,y,z,w,h,s,'door',.012,.10); patch(g,y,z+.27,.13,.20,s,'glass',.017,.05); p=SX(y-.24*0-.22,z-.02,s,.02); box(g,p,(.03,.16,.045),'metal',.008)
for y,g in DOORS:
    for s in(1,-1): door(g,y,FL+.78 if y>-12 else FL+1.02,.78,1.46,s)
WINZ=.42; WIN=[]
for a,b in((12.35,7.35),(6.05,-5.85),(-7.25,-12.35)): n=int((a-b)/.40)+1; WIN+=[a-(a-b)*i/(n-1) for i in range(n)]
part_at=lambda y:'Nose' if y>J[0] else 'Front' if y>J[1] else 'Centre' if y>J[2] else 'Tail'
for y in WIN:
    for s in(1,-1): g='Win'+part_at(y); patch(g,y,WINZ,.235,.355,s,'seam',.003,.10); patch(g,y,WINZ,.175,.290,s,'glass',.008,.082)
# lower deck cargo doors, right side; and the cargo version's big left door
for y,g in((9.3,'Front'),(-9.6,'Tail')): patch(g,y,-1.25,1.75,1.05,1,'seam',.004,.10); patch(g,y,-1.25,1.69,.99,1,'door',.010,.08)
patch('CargoDoor',7.6,.42,3.35,2.30,-1,'seam',.006,.14); patch('CargoDoor',7.6,.42,3.27,2.22,-1,'door',.016,.12)
for y in lin(6.4,8.8,5): box('CargoDoor',SX(y,1.52,-1,.02),(.06,.22,.07),'metal',.012)
# belly fairing: blends wing root into the body
def bf(y,q):
    k=sm((7.4-y)/3.2)*sm((y+7.6)/3.6); a=math.radians(q); w=RW+.0; x,z=w*math.sin(a),RH*math.cos(a); e=max(0,-math.cos(a)); X=2.36*math.copysign(abs(math.sin(a))**.62,math.sin(a)); Z=-2.52*abs(math.cos(a))**.55; m=k*sm((q if q<180 else 360-q)/14-6.6+.0); return (x*.992+(X-x)*m,y,z*.992+(Z-z)*m) if m>0 else (x*.985,y,z*.985)
qs=lin(92,268,41); grid('Belly',[[bf(y,q) for q in qs] for y in lin(7.4,-7.6,34)],'belly',flip=True)
for s in(1,-1): box('Belly',(s*.95,4.35,-2.36),(.62,1.1,.22),'black',.05,rot=('X',-9)); [box('Belly',(s*.95+k*.15,4.55,-2.40),(.02,.8,.22),'metal',.004,rot=('X',-9)) for k in(-1,0,1)]
# ================= wings
def sect(x,f0,f1,n,drop=0):
    U=[f0+(f1-f0)*(1-math.cos(math.pi*i/n))/2 if f0==0 else f0+(f1-f0)*i/n for i in range(n+1)]; le,c,z,t=wing(x); T=[(x,le-u*c,z+c*af(u,t)[0]) for u in U]; B=[(x,le-u*c,z+c*af(u,t)[1]) for u in U]
    if f1==1: B[-1]=(x,B[-1][1],B[-1][2]-.012)
    return T[::-1]+(B[1:] if f0==0 else B)
def slab(g,xs,f0,f1,n,id='skin',ends=True): loft(g,[sect(x,f0,f1,n) for x in xs],id,cap0=ends,cap1=ends,sharp=32)
xs=lambda a,b,d=.8:lin(a,b,max(2,int((b-a)/d)+1)); SF,FF=.115,.73
FLAPS=[(2.35,6.0),(7.85,13.45)]; FLON=(6.05,7.8); AIL=(13.95,17.6); SLATS=[(2.9,5.7)]+[(7.75+2.12*i,7.75+2.12*(i+1)) for i in range(5)]; SPO=[(2.7,3.75),(3.8,4.9),(8.0,9.25),(9.3,10.55),(10.6,11.85),(11.9,13.15)]
def span(g,a,b,cut,f0,f1,n):
    "fixed wing between a and b, leaving out the spans in cut"
    e=sorted({a,b,*[v for c in cut for v in c if a<v<b]})
    for p,q in zip(e,e[1:]):
        if not any(c[0]<=(p+q)/2<=c[1] for c in cut): slab(g,xs(p,q),f0,f1,n)
slab('WingIn',xs(XR,XJ),SF,FF,12); span('WingIn',XR,XJ,SLATS,0,SF+.001,5); span('WingIn',XR,XJ,FLAPS+[FLON],FF-.001,1,4)
slab('WingOut',xs(XJ,XT),SF,FF,12); span('WingOut',XJ,XT,SLATS,0,SF+.001,5); span('WingOut',XJ,XT,[AIL,(XJ,AIL[0])][:1],FF-.001,1,4)
loft('WingOut',[sect(XT+(XE-XT)*math.sin(math.pi/2*i/16),0,1,11) for i in range(17)],'skin',cap0=True,cap1=True,sharp=32)
for a,b in SLATS:
    m=XJ
    for p,q in((a,min(b,m)),(max(a,m),b)):
        if q-p>.05: slab('SlatIn' if q<=m else 'SlatOut',xs(p+.02,q-.02),0,SF-.003,6,'slat')
for a,b in FLAPS: slab('Flap',xs(a+.02,b-.02),FF+.006,1,5,'move')
slab('Flaperon',xs(FLON[0]+.01,FLON[1]-.01),FF+.006,1,5,'move'); slab('Aileron',xs(AIL[0]+.02,AIL[1]-.02),FF+.006,1,5,'move')
for i,(a,b) in enumerate(SPO): grid('Spoiler',[[WPt(x,f,True,.010) for x in xs(a+.03,b-.03,.4)] for f in lin(.60,.725,4)],'move',flip=False); e=[(x,f) for x,f in((a+.03,.60),(b-.03,.60),(b-.03,.725),(a+.03,.725),(a+.03,.60))]; grid('Spoiler',[[WPt(x,f,True,.010) for x,f in e],[WPt(x,f,True,-.02) for x,f in e]],'seam')
for x in(4.6,8.9,12.3):                       # flap track fairings
    le,c,z,t=wing(x); r=.13+.028*c; lathe('WingIn',[(-c*.40,.004),(-c*.30,r*.45),(-c*.10,r*.95),(c*.06,r),(c*.20,r*.62),(c*.30,.01)],'skin',16,'Y',(x,le-.80*c,z-.052*c),flip=True)
loft('TipLamp',[[(x+.0,wing(x)[0]+.02,wing(x)[2]+k) for k in(.03,-.02)]+[(x,wing(x)[0]-.10,wing(x)[2]+k) for k in(-.035,.045)] for x in(18.7,19.1,19.5)],'lamp',cap0=True,cap1=True)
# ================= engine: scalloped nacelle, fan, core, pylon (own frame: centre line at 0, lip at y=0)
g='Engine'; n=96; K=16
def ringE(prof,i,ch=0): y,r=prof; return [(r*math.sin(2*math.pi*j/n),y+(ch*(.5+.5*math.cos(2*math.pi*j*K/n))**1.3 if ch else 0),r*math.cos(2*math.pi*j/n)*(1.0 if r<1 else 1)) for j in range(n+1)]
def rev(g,P,id,flip=False,last=0,sharp=35): grid(g,[ringE(p,i,last if i==len(P)-1 else 0) for i,p in enumerate(P)],id,flip=not flip,sharp=sharp)
rev(g,[(-.42,NR*.985),(-.9,NR),(-1.7,NR*.995),(-2.5,NR*.955),(-3.1,NR*.89),(-3.35,NR*.855),(-3.72,NR*.80)],'skin',last=.26)
rev(g,[(-.40,NR*.80),(-.22,NR*.795),(-.07,NR*.82),(-.012,NR*.86),(0,NR*.89),(-.02,NR*.922),(-.10,NR*.952),(-.24,NR*.972),(-.42,NR*.985)],'chrome')
rev(g,[(-1.15,NR*.835),(-.75,NR*.825),(-.40,NR*.80)],'duct'); rev(g,[(-3.72,NR*.785),(-3.35,NR*.83),(-2.7,NR*.86),(-1.5,NR*.85)],'dark',last=0)
grid(g,[ringE((-3.72,NR*.80),0,.26),ringE((-3.70,NR*.785),0,.24)],'metal',flip=True)
rev(g,[(-1.5,.60),(-2.6,.80),(-3.3,.78),(-3.9,.66),(-4.45,.50)],'metal',last=.10); rev(g,[(-4.45,.485),(-3.9,.55),(-3.8,.40)],'dark'); rev(g,[(-3.8,.42),(-4.3,.34),(-4.9,.16),(-5.15,.01)],'metal'); rev(g,[(-1.42,.02),(-1.42,NR*.86)],'black',flip=True)
for j in range(24): a=2*math.pi*j/24; box(g,(.94*math.sin(a),-1.72,.94*math.cos(a)),(.03,.45,.34),'dark',0,rot=('Y',math.degrees(a)))
f='Fan'; lathe(f,[(-1.15,.30),(-.95,.29),(-.72,.20),(-.55,.09),(-.50,.001)],'dark',28,'Y',flip=True)
for i in range(18):                            # wide curved blades
    a=2*math.pi*i/18; P=[]
    for r in lin(.24,NR*.82,7):
        q=(r-.24)/(NR*.82-.24); tw=math.radians(28+36*q); sw=.22*math.sin(q*math.pi*.9)-.16*q; hw=.12+.17*q-.05*q*q; row=[]
        for e in(-1,0,1): tt=e*hw; ang=a+(tt*math.sin(tw)/r)+.04*(1-e*e); row.append((r*math.sin(ang),-1.0+sw-tt*math.cos(tw)*-1,r*math.cos(ang)))
        P.append(row)
    grid(f,P,'fan'); grid(f,[[(x,y-.006,z) for x,y,z in r] for r in P],'fan',flip=True)
ex,ez,ey=ENG; le,c,z,t=wing(ex)
def pyl(y,h0,h1,w): return [(-w,y,h0),(-w*.9,y,h1),(w*.9,y,h1),(w,y,h0)]
top=lambda y:(lambda f:z+c*(af(min(1,max(0,f)),t)[1]+.02)-ez)((le-(y+ey))/c)
loft(g,[[(0,-.95,1.27)]*4,pyl(-1.35,1.20,1.42,.12),pyl(-2.0,1.15,1.62,.19),pyl(le-ey-.05,1.0,top(-9)+.0 if 0 else z-ez+.02,.22),pyl(le-ey-.5,.95,top(le-ey-.5),.22),pyl(-4.6,.55,top(-4.6),.20),pyl(-6.2,.95,top(-6.2),.10),pyl(-7.0,1.12,top(-7.0),.02)],'skin',cap1=True,flip=True,sharp=40)
for s in(1,-1): grid(g,[[(s*.98,-1.0,.86),(s*.98,-1.9,.86)],[(s*1.22,-1.35,1.08),(s*1.22,-1.9,1.08)]],'skin'); grid(g,[[(s*.98,-1.0,.86),(s*.98,-1.9,.86)],[(s*1.22,-1.35,1.08),(s*1.22,-1.9,1.08)]],'skin',flip=True)
# ================= tail surfaces
SY=lambda f0,f1,n:[f0+(f1-f0)*(1-math.cos(math.pi*i/n))/2 if f0==0 else f0+(f1-f0)*i/n for i in range(n+1)]
def sym(g,st,P,f0,f1,n,t,id):
    R=[]
    for s in st:
        U=SY(f0,f1,n); h=[af(u,t,0)[0] for u in U]; R.append([P(s,u,k) for u,k in zip(U,h)][::-1]+[P(s,u,-k) for u,k in zip(U,h)][1 if f0==0 else 0:])
    loft(g,R,id,cap0=True,cap1=True,sharp=32,flip=False)
def FP(h,u,k): a,c=fin(h); a+=(1.9*max(0,1-h/1.15)**2.2 if h<1.15 else 0)*(1-u); return (k*c*1.0,a-u*c,1.80+h)
def SP(x,u,k): a,c,z=stab(x); return (x,a-u*c,z+k*c)
HF=lin(-.1,.3,2)+lin(.45,FINH-.45,7); sym('Fin',HF,FP,0,.70,11,.105,'skin'); sym('Fin',lin(-.1,.3,2),FP,.699,1,3,.105,'skin')
def FT(s,u,k): h=FINH-.45+.45*math.sin(s*math.pi/2); a,c=fin(h); q=1-math.cos(s*math.pi/2); return (k*c*(1-.55*q),a-1.0*q*(1-u)-u*c,1.80+h)
sym('Fin',lin(0,1,7),FT,0,1,11,.105,'skin'); sym('Rudder',lin(.32,FINH-.47,7),FP,.706,1,4,.105,'move')
XS=lin(.3,1.5,2)+lin(1.52,STX-.35,6); sym('Stab',XS,SP,0,.70,11,.10,'skin'); sym('Stab',lin(.3,1.5,2),SP,.699,1,3,.10,'skin'); sym('Elevator',lin(1.54,STX-.37,6),SP,.706,1,4,.10,'move')
def ST(s,u,k): x=STX-.35+.35*math.sin(s*math.pi/2); a,c,z=stab(x); q=1-math.cos(s*math.pi/2); return (x,a-.8*q*(1-u)-u*c,z+k*c*(1-.5*q))
sym('Stab',lin(0,1,6),ST,0,1,11,.10,'skin')
# ================= landing gear (own positions, wheels down)
def wheel(g,x,y,z,r,w):
    lathe(g+'Tyre',[(-w*.8,r*.60),(-w,r*.76),(-w*.93,r*.92),(-w*.6,r),(w*.6,r),(w*.93,r*.92),(w,r*.76),(w*.8,r*.60)],'tyre',28,'X',(x,y,z)); 
    for q in(1,-1): lathe(g+'Tyre',[(0,.001),(q*.02,r*.18),(-q*.02,r*.30),(-q*.01,r*.45),(q*w*.35,r*.60)],'hub',20,'X',(x+q*w*.45,y,z),flip=q<0)
x,y,r=MG; zc=GND+r; top_=(x+.35,y+.05,wing(x)[2]-.15)
cyl('MLeg',top_,(x+.06,y,zc+.95),.13,'steel',18); cyl('MLeg',(x+.12,y,zc+1.04),(x+.06,y,zc+.90),.155,'steel',18); cyl('MLeg',(x-.95,y+.1,-2.2),(x+.12,y,zc+1.15),.055,'steel',10); cyl('MLeg',(x+.3,y+1.1,wing(x)[2]-.2),(x+.10,y+.05,zc+1.1),.06,'steel',10); cyl('MLeg',(x+.09,y-.14,zc+1.3),(x+.05,y-.36,zc+.62),.035,'steel',8)
cyl('MAxle',(x+.06,y,zc+1.0),(x,y,zc),.085,'chrome',14); cyl('MAxle',(x,y+.60,zc),(x,y-.60,zc),.075,'steel',12); cyl('MAxle',(x+.05,y-.36,zc+.62),(x,y-.22,zc+.05),.030,'steel',8)
for q in(1,-1): cyl('MAxle',(x-.40,y+q*.56,zc),(x+.40,y+q*.56,zc),.055,'steel',10); [wheel('M',x+k*.33,y+q*.56,zc,r,.15) for k in(1,-1)]
cyl('MLeg',(x+.11,y+.02,zc+1.35),(x+.17,y+.02,zc+1.35),.16,'steel',12); loft('MDoor',[[(x+.62-.16*q,y+a,-1.35-1.15*q) for a,q in((.62,0),(-.62,0))]+[(x+.65-.16*q,y+a,-1.35-1.15*q) for a,q in((-.62,0),(.62,0))],[(x+.40,y+a,-2.55) for a in(.5,-.5)]+[(x+.43,y+a,-2.55) for a in(-.5,.5)]],'belly',cap0=True,cap1=True)
x,y,r=NG; zc=GND+r; cyl('NLeg',(0,y-.1,-1.7),(0,y,zc+.62),.095,'steel',16); cyl('NLeg',(0,y,zc+.70),(0,y,zc+.58),.115,'steel',16); cyl('NLeg',(0,y+1.05,-1.75),(0,y,zc+.85),.045,'steel',10); cyl('NAxle',(0,y,zc+.7),(0,y,zc),.062,'chrome',12); cyl('NAxle',(-.24,y,zc),(.24,y,zc),.045,'steel',10); [wheel('N',s*.20,y,zc,r,.11) for s in(1,-1)]
for s in(1,-1): cyl('NLeg',(s*.13,y+.10,zc+1.0),(s*.13,y+.16,zc+1.0),.075,'steel',14); cyl('LampG',(s*.13,y+.158,zc+1.0),(s*.13,y+.170,zc+1.0),.065,'lamp',14); loft('NDoor',[[(s*(.36+d),y+a,-2.02) for d,a in((0,.85),(0,-.9),(.025,-.9),(.025,.85))],[(s*(.42+d),y+a,-2.48) for d,a in((0,.8),(0,-.85),(.025,-.85),(.025,.8))]],'belly',cap0=True,cap1=True)
# ================= radar dome on two struts
dy,dz,dr,dh=DOME; prof=[(math.cos(a)*dr,math.sin(a)*dh*(1 if a>0 else .9)) for a in lin(-math.pi/2,math.pi/2,21)]; lathe('Dome',[(h,max(r,.001)) for r,h in prof],'dome',72,'Z',(0,dy,dz))
for s in(1,-1):
    R=[]
    for q in lin(0,1,6): xx=s*(1.30-.62*q); yy=dy-.1-.35*(1-q); cc=2.6-1.0*q; zz=1.45+(dz-.40-1.45)*q; R.append([(xx+k*cc,yy+cc*.5-u*cc,zz) for u,k in [(u,af(u,.13,0)[0]) for u in SY(0,1,9)][::-1]]+[(xx-af(u,.13,0)[0]*cc,yy+cc*.5-u*cc,zz) for u in SY(0,1,9)[1:]])
    loft('DomeStrut',R,'skin',cap0=True,cap1=True,sharp=32)
for y in(11.0,4.6,-2.0): lathe('SentryBits',[(-.28,.22),(-.06,.22),(.05,.14),(.08,.001)],'trim',16,'Z',(0,y,fus(y)[0]+.18))
for s in(1,-1): loft('SentryBits',[[(s*(2.02+k*.32),yy,-.95+q*.27) for k,q in((0,1),(1,.7),(1,-.7),(0,-1))] for yy in lin(11.2,8.2,4)],'trim',cap0=True,cap1=True)
# ================= boom (own frame: hinge at 0, pointing back along -y) and the operator's window blister
lathe('Boom',[(-BL,.10),(-BL+.2,.125),(-3.2,.155),(-1.2,.17),(-.25,.20),(.18,.16),(.25,.001)],'boom',18,'Y',flip=True); lathe('BoomTube',[(-BL-.85,.030),(-BL-.82,.062),(-BL-.55,.066),(-BL-.50,.050),(-2.4,.050)],'chrome',14,'Y',flip=True); lathe('Boom',[(-BL-.0,.125),(-BL+.16,.14),(-BL+.3,.125)],'orange',18,'Y',flip=True)
for s in(1,-1):
    R=[]
    for q in lin(0,1,4): d=.08+1.35*q; cc=.95-.35*q; X=s*d*math.cos(math.radians(38)); Z=d*math.sin(math.radians(38)); nn=(-s*math.sin(math.radians(38)),math.cos(math.radians(38))); R.append([(X+nn[0]*k*cc,-BL+1.55-.45*q-u*cc,Z+nn[1]*k*cc) for u,k in [(u,af(u,.11,0)[0]) for u in SY(0,1,7)][::-1]]+[(X-nn[0]*af(u,.11,0)[0]*cc,-BL+1.55-.45*q-u*cc,Z-nn[1]*af(u,.11,0)[0]*cc) for u in SY(0,1,7)[1:]])
    loft('BoomFins',R,'orange',cap0=True,cap1=True,sharp=32,flip=s<0)
py,pz=BP; lathe('TankerBits',[(-2.6,.001),(-2.2,.16),(-1.2,.40),(0,.52),(1.1,.46),(2.0,.24),(2.5,.001)],'skin',24,'Y',(0,py+2.4,O(py+2.4,180)[2]+.20),flip=True)
zz=O(py+.6,180)[2]; loft('TankerBits',[[(x*w,yy,z0+q) for x,q in((-1,.25),(-1,-.10),(-.6,-.24),(.6,-.24),(1,-.10),(1,.25))] for yy,w,z0 in((py+1.1,.36,O(py+1.1,180)[2]-.10),(py+.35,.34,O(py+.35,180)[2]-.05))],lambda f:'glass' if abs(f.normal.y)<.5 and f.normal.z<.1 else 'skin',cap0=True,cap1=True,flip=True,sharp=10)
for s in(1,-1): lathe('TankerBits',[(-.9,.001),(-.6,.07),(.3,.10),(.9,.05),(1.0,.001)],'lamp' if 0 else 'trim',12,'Y',(s*.75,1.0,-2.50),flip=True); [box('TankerBits',(s*.62,yy,-2.545),(.10,.42,.02),'green' if yy<0 else 'red') for yy in(2.6,-1.6)]
# flush refuelling port: slipway with a small door, sits in the crown behind the flight deck
def port(g,y):
    zt=lambda yy:fus(yy)[0]+.010; e=[(-.20,.62),(.20,.62),(.20,-.62),(-.20,-.62)]; grid(g,[[(x,y+v,zt(y+v)) for x in(-.24,.24)] for v in(.70,-.62)],'seam'); grid(g,[[(x,y+v,zt(y+v)+.004) for x in(-.19,.19)] for v in(.64,.02)],'mask'); [grid(g,[[(s*.215+x,y+v,zt(y+v)+.006) for x in(-.012,.012)] for v in(.66,-.58)],'orange') for s in(1,-1)]; cyl(g,(0,y+.02,zt(y)-.02),(0,y-.02,zt(y)+.012),.085,'chrome',18); cyl(g,(0,y,zt(y)),(0,y-.0,zt(y)+.018),.055,'black',18)
port('Port',14.1)
for g_,l in OBJ.items():
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]; len(l)>1 and bpy.ops.object.join(); l[0].name=g_
print('KIT',{o.name:len(o.data.polygons) for o in bpy.data.objects},sum(len(o.data.polygons) for o in bpy.data.objects)); bpy.ops.wm.save_as_mainfile(filepath=H+'/quick.blend')
