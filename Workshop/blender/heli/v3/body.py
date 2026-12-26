import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..',H+'/../tank']; import importlib.util
def imp(n,p): s=importlib.util.spec_from_file_location(n,p); m=importlib.util.module_from_spec(s); sys.modules[n]=m; s.loader.exec_module(m); return m
imp('shape',H+'/shape.py'); from kit import *; from shape import *; from util import *
start(); B='Body'

at=lambda y,i:float(np.interp(y,[a[0] for a in ST],[a[i] for a in ST])); iy=[a[0] for a in ST]; K=lambda y:iy.index(y)
P=lambda s,y,i:(s*at(y,1+2*i),y,at(y,2+2*i))      # 0 belly 1 chine 2 sill 3 rail 4 top
def ring(y): return [P(1,y,i) for i in range(5)]+[P(-1,y,i) for i in range(4,-1,-1)]
lerp=lambda a,u,v:tuple((Vector(a[0]).lerp(Vector(a[1]),u)).lerp(Vector(a[3]).lerp(Vector(a[2]),u),v))
def nrm(a): return (Vector(a[1])-Vector(a[0])).cross(Vector(a[-1])-Vector(a[0])).normalized()
def plate(g,a,uv,t,id,out,inset=.01): n=nrm(a); n=-n if n.dot(Vector(out))<0 else n; prism(g,[lerp(a,*q) for q in uv],n,t,id,inset)
F=lambda s,y0,y1,i:[P(s,y0,i),P(s,y1,i),P(s,y1,i+1),P(s,y0,i+1)]
saw=((0,.06),(.03,.5),(0,.94),(.97,.94),(1.0,.5),(.97,.06))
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

# --- one skin from nose to tail; canopy and bays are openings in it
loft(B,[ring(y) for y in iy],lambda f:'dark2' if f.normal.z<-.6 else 'paint',cap0=True,cap1=True,sharp=8,skip=lambda i,j:(2<=j<=6 and K(CY0)<=i<K(CY1)) or (j in(1,7) and K(BY0)<=i<K(BY1)))
for g,ys in(('canG',(3.95,3.00,2.05)),('canP',(2.05,1.20,.50))):
    for a,b in zip(ys,ys[1:]):
        w=a==3.95
        for s in(1,-1):
            q=F(s,b,a,2); lo,hi=(.62,.50) if a==2.05 else (.50,.50); lo,hi={(3.95):(.50,.10),(3.00):(.50,.50),(2.05):(.62,.52),(1.20):(.70,.62)}[a]
            l0,l1=lerp(q,0,lo),lerp(q,1,hi); prism(g,[q[0],q[1],l1,l0],(s,0,.45),.02,'paint2',.006,.02)
            pane(g,[l0,l1,q[2],q[3]],(s,.1,.4),fr=.022,k=.016); pane(g,F(s,b,a,3),(s,.1,.4),fr=.022,k=.016)
        pane(g,[P(-1,a,4),P(1,a,4),P(1,b,4),P(-1,b,4)],(0,.2,1),fr=.026,k=.016)
for s in(1,-1):
    # armour skins laid flush, with pointed ends
    for y0,y1 in((.62,1.95),(2.10,3.40)): plate(B,F(s,y0,y1,1),saw,.022,'paint2',(s,0,0))
    for y0,y1 in((-3.95,-2.2),): plate(B,F(s,y0,y1,1),saw,.016,'paint2',(s,0,0))
    plate(B,F(s,-1.2,.4,0),saw,.022,'paint2',(s,0,-1)); plate(B,F(s,2.2,3.3,0),saw,.022,'paint2',(s,0,-1))
    # brow: a blade over each eye, running from the beak back along the sill
    a,b,c=P(s,5.10,2),P(s,4.45,2),P(s,3.30,2); up=Vector((s*.35,.10,1)); q=[P(s,5.10,3),(s*(a[0]*s+.075),5.14,a[2]-.01),(s*(b[0]*s+.155),4.45,b[2]-.02),(s*(c[0]*s+.05),3.30,c[2]+.0),(s*(c[0]*s-.05),3.42,c[2]+.09),P(s,4.45,3)]; prism(B,q,up,.035,'paint2',.012,.03)
    # eyes: thin raked slits in the dark under the brow
    f=F(s,3.95,5.0,1); plate(B,f,((.0,.42),(.90,.30),(.97,.86),(.0,.94)),.034,'black',(s,0,0)); plate('LampF',f,((.22,.74),(.90,.40),(.93,.60),(.22,.86)),.050,'light',(s,0,0),.003)
    # jaw line
    prism(B,[P(s,5.05,1),P(s,3.60,1),(s*(at(3.6,3)-.10),3.60,at(3.6,4)-.13),(s*(at(4.8,3)-.10),4.80,at(4.8,4)-.07)],(s*.6,.2,-.75),.05,'paint2',.02,.02)
    # weapon bay: recess, and a door that carries three missiles and lifts to become the wing
    o4=[P(s,BY0,1),P(s,BY1,1),P(s,BY1,2),P(s,BY0,2)]; i4=[(s*.42,p[1],p[2]) for p in o4]; bm=bmesh.new(); u=[bm.verts.new(p) for p in o4]; v=[bm.verts.new(p) for p in i4]; bm.faces.new(v); [bm.faces.new([u[k],u[(k+1)%4],v[(k+1)%4],v[k]]) for k in range(4)]
    bm.normal_update(); cc=Vector((s*.7,-.4,1.45)); [f_.normal_flip() for f_ in bm.faces if f_.normal.dot(cc-f_.calc_center_median())<0]; add(B,bm,'bay',10)
    [box(B,(s*.44,-1.15+.30*k,1.46),(.03,.04,.66),'metal',.004) for k in range(6)]; cyl(B,(s*.46,-1.28,1.70),(s*.46,.48,1.70),.018,'metal',8); cyl(B,(s*.46,-1.28,1.24),(s*.46,.48,1.24),.014,'orange',8)
    g='bay'+('R' if s>0 else 'L'); hx,hz=at(0,5),at(0,6); L=[(x-s*hx,y,z-hz) for x,y,z in o4]; n=nrm(o4); n=n if n.x*s>0 else -n
    prism(g,[lerp(L,*q) for q in((0,0),(-.035,.5),(0,1),(1,1),(1.035,.5),(1,0))],n,.022,'paint2',.012,.02); d=(Vector(L[0])-Vector(L[3])); d.y=0
    for k in(.20,.50,.80): p=d*k-n*.035; prism(g,[tuple(p+Vector((0,yy,0))+d.normalized()*w) for yy,w in((-1.0,-.03),(.55-.4,-.03),(.15,.03),(-1.0,.03))],tuple(-n),.03,'dark',.005,0)
    # engines sunk into the shoulders: slit intakes raked back, exhaust as a slot along the flank
    pod=[(.56,1.86),(.90,1.88),(1.09,2.06),(.95,2.42),(.62,2.64),(.34,2.66)]
    def ps(y,k,dx=0,dz=0,rk=.0,ins=0): cx,cz=.62,2.18; return [(s*(cx+(x-cx)*k*(1-ins)+dx),y-rk*(x-.36),cz+(z-cz)*k*(1-ins)+dz) for x,z in pod]
    loft(B,[ps(.66,.86,-.01,-.02,.75),ps(.30,.98,0,0,.35),ps(-.50,1.0),ps(-1.40,.95,-.02,-.01),ps(-2.20,.70,-.10,-.09),ps(-3.05,.34,-.26,-.17)],'paint',sharp=8,cap1=True,flip=s<0)
    loft(B,[ps(.66,.86,-.01,-.02,.75),ps(.665,.86,-.01,-.02,.75,.13)],'dark',sharp=8,flip=s<0); loft(B,[ps(.665,.86,-.01,-.02,.75,.13),ps(.10,.86,-.03,-.02,.3,.25)],'black',sharp=8,cap1=True,flip=s<0)
    sl=[(s*1.0,-1.25,2.14),(s*.655,-2.60,2.0),(s*.60,-2.60,2.12),(s*.94,-1.25,2.30)]; plate(B,sl,((0,0),(1,0),(1,1),(0,1)),.022,'burnt',(s,0,.4),.004); plate(B,sl,((.03,.2),(.97,.2),(.97,.8),(.03,.8)),.026,'black',(s,0,.4),.002)
    # tail: thin swept fins canted out of the fan ring, small stabs below
    for (x0,z0,l0,t0),(x1,z1,l1,t1),h in(((.05,FZ+FR+.06,-5.36,-6.26),(.80,FZ+1.44,-6.28,-6.78),.030),((.10,FZ-.30,-5.36,-6.16),(1.12,FZ-.42,-6.06,-6.42),.024)):
        loft(B,[[(s*(x+q*kx),y,z+q*kz) for y,q in((le,0),(le-.30*(le-te),1),(te,0),(le-.30*(le-te),-1))] for x,z,le,te,kx,kz in((x0,z0,l0,t0,h*.8,-h*.4 if h>.025 else h),(x1,z1,l1,t1,h*.35,-h*.2 if h>.025 else h*.5))],'paint',cap0=True,cap1=True,sharp=8)
    box('LampR',(s*.80,-6.60,FZ+1.45),(.03,.16,.03),'red' if s<0 else 'green',.006)
# mast fairing: a low swept blade growing out of the spine
loft(B,[[(hw*a,RY+cy+l*b,z) for a,b in((-.35,1),(.35,1),(1,.25),(1,-.40),(.25,-1.5),(-.25,-1.5),(-1,-.40),(-1,.25))] for hw,cy,l,z in((.42,0,.85,2.60),(.30,0,.55,2.78),(.22,0,.30,RZ-.01))],'paint2',cap1=True,sharp=8)
# fan in a faceted ring that the boom runs into
lathe(B,[(-.19,FR),(-.17,FR+.05),(-.06,FR+.17),(.06,FR+.17),(.17,FR+.05),(.19,FR),(.05,FR-.03),(-.05,FR-.03),(-.19,FR)],lambda f:'dark' if math.hypot(f.calc_center_median().y,f.calc_center_median().z)<FR else 'paint',20,axis='X',at=(0,FY,FZ),flip=True,sharp=8)
for k in range(3): a=math.radians(90+120*k+30); prism(B,[(.10,FY+r*math.cos(a+d),FZ+r*math.sin(a+d)) for r,d in((.12,-.18),(FR,-.05),(FR,.05),(.12,.18))],(1,0,0),.03,'dark',.004,0)
cyl(B,(.02,FY,FZ),(.16,FY,FZ),.12,'dark',14,r2=.07); box('LampR',(0,FY-FR-.175,FZ),(.05,.03,.12),'red',.006)
# dark tub, seats, screens
T0=[(-.64,CY0,1.80),(.64,CY0,1.80),(.42,3.85,1.42),(-.42,3.85,1.42)]; T1=[(-.60,CY0,1.10),(.60,CY0,1.10),(.40,3.80,.92),(-.40,3.80,.92)]; bm=bmesh.new(); a=[bm.verts.new(p) for p in T0]; b=[bm.verts.new(p) for p in T1]; bm.faces.new(b); [bm.faces.new([a[i],a[(i+1)%4],b[(i+1)%4],b[i]]) for i in range(4)]; bm.normal_update(); [f.normal_flip() for f in bm.faces if f.normal.dot(Vector((0,2.0,1.4))-f.calc_center_median())<0]; add('wellC',bm,'well',10)
for p in(G_P,P_P): box('wellC',(0,p[1],p[2]),(.42,.42,.10),'dark',.02); box('wellC',(0,p[1]-.24,p[2]+.30),(.40,.10,.62),'dark',.03,rot=('X',8)); box('wellC',(0,p[1]+.60,p[2]+.30),(.56,.10,.38),'dark',.02,rot=('X',-15))
# sight: a cut gem in the beak, one wide window
S='sight'; oc=((-1,-.35),(-.6,-1),(.6,-1),(1,-.35),(1,.35),(.6,1),(-.6,1),(-1,.35)); loft(S,[[(w*a,y,h*b) for a,b in oc] for y,w,h in((-.10,.20,.125),(.10,.215,.135),(.24,.15,.09))],'dark',cap0=True,cap1=True,sharp=8)
for x,w in((-.045,.075),(.075,.035)): box(S,(x,.243,0),(w*2-.02,.012,.105),'lens' if x<0 else 'lensr',.004)
cyl(B,(0,GY,GZ-.04),(0,GY,GZ+.06),.33,'dark',12)
g='gunyaw'; loft(g,[[(w*a,y0+l*b,z) for a,b in((-.5,1),(.5,1),(1,.3),(1,-.5),(.45,-1.2),(-.45,-1.2),(-1,-.5),(-1,.3))] for z,w,l,y0 in((-.03,.30,.34,0),(-.12,.28,.36,0),(-.22,.17,.26,0))],'paint2',cap0=True,cap1=True,sharp=8); [prism(g,[(q*.13,y,z) for y,z in((-.20,-.05),(.24,-.05),(.18,-.27),(-.10,-.29))],(q,0,0),.045,'dark',.01,0) for q in(1,-1)]
g='gunpit'; box(g,(0,-.02,0),(.22,.62,.20),'dark',.03); box(g,(0,.33,.0),(.17,.14,.17),'gun',.03); box(g,(.16,-.10,.03),(.10,.26,.14),'dark',.02)
g='barrels'; [cyl(g,(.043*math.cos(a),0,.043*math.sin(a)),(.043*math.cos(a),1.02,.043*math.sin(a)),.021,'gun',10) for a in(math.pi/2,math.pi*7/6,math.pi*11/6)]; [cyl(g,(0,y,0),(0,y+.035,0),.078,'black',14) for y in(.30,.66,.94)]
def wheel(g,r,w): lathe(g,[(-w/2,r*.3),(-w/2,r*.6),(-w/2+.01,r*.66),(-w/2,r*.9),(-w/2+.03,r),(w/2-.03,r),(w/2,r*.9),(w/2-.01,r*.66),(w/2,r*.6),(w/2,r*.3),(w/2+.015,0)],lambda f:'rubber' if math.hypot(f.calc_center_median().y,f.calc_center_median().z)>r*.64 else 'metal',22); cyl(g,(-w/2-.01,0,0),(-w/2,0,0),r*.3,'metal',12)
x,y,z,r=MG; a=Vector((0,0,0)); b=Vector((MW[0]-x,MW[1]-y,r-z)); g='leg'; cyl(g,(-.12,0,0),(.07,0,0),.12,'dark',14); cyl(g,a,b*.60,.085,'paint2',12); cyl(g,b*.5,b,.055,'metal',12); cyl(g,b,b+Vector((.16,0,0)),.04,'metal',10); prism(g,[tuple(q) for q in(a+Vector((.05,.17,.02)),a+Vector((.05,-.17,.02)),b*.72+Vector((.05,-.09,0)),b*.72+Vector((.05,.09,0)))],(1,0,0),.05,'paint2',.01,0); wheel('wheel',r,.24)
x,y,z,r=TG; b=Vector((0,TW-y,r-z)); g='legT'; cyl(g,(-.06,0,0),(.06,0,0),.05,'dark',12); cyl(g,a,b*.7,.065,'paint2',10); [cyl(g,b*.62+Vector((q*.095,0,0)),b+Vector((q*.095,0,0)),.028,'metal',8) for q in(1,-1)]; cyl(g,b*.65-Vector((.12,0,0)),b*.65+Vector((.12,0,0)),.045,'metal',10); wheel('wheelT',r,.17)
g='fan'; cyl(g,(-.10,0,0),(.03,0,0),.115,'metal',18)
for k in range(10): a=math.radians(36*k); u=Vector((0,math.cos(a),math.sin(a))); v=Vector((0,-math.sin(a),math.cos(a))); X=Vector((1,0,0)); loft(g,[[tuple(u*rr+(v*c0+X*c1)*w+X*-.04) for c0,c1 in((-1,-.55),(0,.10),(1,.55),(0,-.10))] for rr,w in((.10,.05),(FR-.055,.062))],'black',cap0=True,cap1=True)
Q=os.environ.get('QUICK'); finish('body',768 if os.environ.get('QUICK') else 2048,H,samples=2 if os.environ.get('QUICK') else 8,scale={'Body':1.0,'sight':1.4,'gunyaw':1.1,'gunpit':1.1,'barrels':1.1,'wellC':.3,'glassG':.2,'glassP':.2},away={'bayR':(9,0,0),'bayL':(-9,0,0),'sight':(9,3,0),'gunyaw':(9,5,0),'gunpit':(9,7,0),'barrels':(9,9,0),'leg':(-9,3,0),'wheel':(-9,5,0),'legT':(-9,7,0),'wheelT':(-9,9,0),'fan':(9,-4,0),'wellC':(0,0,-6),'canG':(0,14,0),'glassG':(0,14,0),'canP':(0,14,3),'glassP':(0,14,3)})
