import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..',H+'/../tank']; import importlib.util
def imp(n,p): s=importlib.util.spec_from_file_location(n,p); m=importlib.util.module_from_spec(s); sys.modules[n]=m; s.loader.exec_module(m); return m
imp('shape',H+'/shape.py'); from kit import *; from shape import *; from util import *
start(); B='Body'


# ---- one smooth surface. Everything on the outside is a patch of it, so nothing can stand proud or leave a gap.
Ys=np.array([a[0] for a in ST]); Vs=np.array([a[1:] for a in ST],float)
def pchip(y):      # monotone curve through the stations: smooth, never overshoots
    h=np.diff(Ys)[:,None]; d=np.diff(Vs,axis=0)/h; m=np.zeros_like(Vs); w1=2*h[1:]+h[:-1]; w2=h[1:]+2*h[:-1]
    with np.errstate(all='ignore'): m[1:-1]=np.where(d[:-1]*d[1:]>0,(w1+w2)/(w1/d[:-1]+w2/d[1:]),0)
    m[0]=d[0]; m[-1]=d[-1]; k=int(np.clip(np.searchsorted(Ys,y,'right')-1,0,len(Ys)-2)); H=h[k,0]; t=(y-Ys[k])/H
    return (2*t**3-3*t**2+1)*Vs[k]+(t**3-2*t**2+t)*H*m[k]+(-2*t**3+3*t**2)*Vs[k+1]+(t**3-t**2)*H*m[k+1]
bump=lambda y,a,b:max(0,math.sin(math.pi*(y-a)/(b-a)))**2 if a<y<b else 0
def half(y):       # 17 points: belly 0-2, chine 3-5, cheek 6, sill 7-9, window line 10, rail 11-13, top 14-16
    v=pchip(y); c=[Vector((0,0,v[1]))]+[Vector((v[2*i],0,v[2*i+1])) for i in range(5)]+[Vector((0,0,v[9]+.02))]; o=[]
    for i,r in zip(range(1,6),(.34,.045,.13,.34,.42)):
        a,b=c[i].lerp(c[i-1],r),c[i].lerp(c[i+1],r); o+=[a,(a+b)/4+c[i]/2,b]
    ck=(o[5]+o[6])/2; n=Vector((c[3].z-c[2].z,0,c[2].x-c[3].x)).normalized(); ck-=n*.085*bump(y,3.1,5.12)      # hollow cheek, so the brow hangs over the eye
    for q in(6,7): o[q]=o[q]+Vector((.045,0,-.012))*bump(y,3.1,5.12)
    return o[:6]+[ck]+o[6:9]+[o[8]*.38+o[9]*.62]+o[9:]
def ring(y): h=half(y); return [(p.x,y,p.z) for p in h]+[(-p.x,y,p.z) for p in h[::-1]]
def ysteps(a,b,d=.17): n=max(1,round((b-a)/d)); return [a+(b-a)*k/n for k in range(n+1)]
def span(marks): o=[]; [o.extend(ysteps(a,b)[(1 if o else 0):]) for a,b in zip(marks,marks[1:])]; return o
STEPS=[(y0,y0+.32) for y0 in(.86,2.42)]; YY=span([Ys[0],BY0,CY0,.86,1.18,2.05,2.42,2.74,CY1,Ys[-1]]); CAN=range(10,23); BAY=(5,6,26,27); inr=lambda i,a,b:a-1e-6<=YY[i] and YY[i+1]<=b+1e-6
loft(B,[ring(y) for y in YY],'paint',cap0=True,cap1=True,sharp=38,skip=lambda i,j:(j in CAN and inr(i,CY0,CY1)) or (j in BAY and inr(i,BY0,BY1)) or (j in(2,5,6,30,27,26) and any(inr(i,*q) for q in STEPS)))
def patch(g,ys,js,id,thick=0,org=(0,0,0),sharp=38,off=0,flat=False):
    """The surface itself between ys and faces js; thick gives it an inner side."""
    O=Vector(org); bm=bmesh.new(); jj=list(js)+[js[-1]+1]; V=[[bm.verts.new(Vector(ring(y)[j%34])-O) for j in jj] for y in ys]
    F_=[bm.faces.new([a[k],a[k+1],b[k+1],b[k]]) for a,b in zip(V,V[1:]) for k in range(len(jj)-1)]; bm.normal_update()
    if sum(f.normal.dot(f.calc_center_median()+O-Vector((0,f.calc_center_median().y+O.y,1.5))) for f in F_)<0: [f.normal_flip() for f in F_]; bm.normal_update()
    if thick or off:
        N={v:v.normal.copy() for v in bm.verts}
        for v in bm.verts: v.co+=N[v]*off
        if thick:
            I={v:bm.verts.new(v.co-N[v]*thick) for r in V for v in r}; [bm.faces.new([I[v] for v in reversed(f.verts)]) for f in F_]
            rim=[V[0][k] for k in range(len(jj))]+[r[-1] for r in V[1:]]+V[-1][-2::-1]+[r[0] for r in V[-2:0:-1]]
            for a,b in zip(rim,rim[1:]+rim[:1]): bm.faces.new([b,a,I[a],I[b]])
    return add(g,bm,id,sharp)
__import__('json').dump([half(0)[7].x,half(0)[7].z],open(H+'/hinge.json','w'))
# canopy: frameless smoked glass, one slim bow between the crew
W=.035
patch('canG',[CY1-W,CY1],range(10,23),'frame',.02); patch('canP',[CY0,CY0+W],range(10,23),'frame',.02)
patch('glassG',span([2.05+W,CY1-W]),range(10,23),'glass'); patch('glassP',span([CY0+W,2.05-W]),range(10,23),'glass')
patch('canG',[2.05,2.05+W],range(10,23),'frame',.02); patch('canP',[2.05-W,2.05],range(10,23),'frame',.02)
def eye(s,g,id,ys,top,bot,off):      # a straight hard slit: edges are straight lines in height, laid onto the skin
    bm=bmesh.new(); L=[]
    for y in ysteps(ys[0],ys[-1],.05):
        h=half(y); r=[]; a,b=float(np.interp(y,ys,bot)),float(np.interp(y,ys,top))
        for z in(a,(a+b)/2,b):
            for p,q in((h[5],h[6]),(h[6],h[7])):
                if z<=q.z or q is h[7]: m=p.lerp(q,min(1,max(0,(z-p.z)/(q.z-p.z)))); break
            n=Vector((h[7].z-h[5].z,0,h[5].x-h[7].x)).normalized(); m=m+n*off; r.append(bm.verts.new((s*m.x,y,m.z)))
        L.append(r)
    F_=[bm.faces.new([p[k],p[k+1],q[k+1],q[k]]) for p,q in zip(L,L[1:]) for k in(0,1)]; bm.normal_update()
    if sum(f.normal.x*s for f in F_)<0: [f.normal_flip() for f in F_]
    add(g,bm,id,60)
def foothold(s,y0,y1,j,box_,deep=.13):      # a pocket sunk into the skin: rim flush with the hull, tread and grip bar inside
    pt=lambda u,v:(lambda p:Vector((s*p.x,y0+(y1-y0)*u,p.z)))(half(y0+(y1-y0)*u)[j].lerp(half(y0+(y1-y0)*u)[j+1],v)); u0,u1,v0,v1=box_
    O=[pt(0,0),pt(1,0),pt(1,1),pt(0,1)]; I=[pt(u0,v0),pt(u1,v0),pt(u1,v1),pt(u0,v1)]; n=(O[1]-O[0]).cross(O[3]-O[0]).normalized(); n=n if n.x*s>0 else -n
    D=[p+Vector((-s*deep,0,.012 if k<2 else -.01)) for k,p in enumerate(I)]; m=sum(I,Vector())/4
    for A,Bq,id in((O,I,'paint'),(I,D,'black'),(D,None,'dark')):
        bm=bmesh.new(); a=[bm.verts.new(p) for p in A]
        if Bq: b=[bm.verts.new(p) for p in Bq]; [bm.faces.new([a[k],a[(k+1)%4],b[(k+1)%4],b[k]]) for k in range(4)]
        else: bm.faces.new(a)
        bm.normal_update(); [f.normal_flip() for f in bm.faces if f.normal.dot(n if id!='black' else m-Vector((s*deep/2,0,0))-f.calc_center_median())<0]; add(B,bm,id,30)
    lo0,lo1=I[0].lerp(D[0],.12),I[1].lerp(D[1],.12); q0,q1=I[0].lerp(D[0],.80),I[1].lerp(D[1],.80); up=Vector((0,0,.012)); [prism(B,[tuple(p+up) for p in(lo0,lo1,q1,q0)],(0,0,d),.006,'metal',.0,.0) for d in(1,-1)]      # tread
    cyl(B,tuple(I[3].lerp(D[3],.28)-Vector((0,0,.028))),tuple(I[2].lerp(D[2],.28)-Vector((0,0,.028))),.011,'metal',8)      # grip bar
def decal(s,g,id,y0,y1,j,v0,v1,off=.005,rake=0):      # a flush patch lying on the skin between profile points j and j+1
    bm=bmesh.new(); L=[]
    for y in ysteps(y0,y1,.10):
        q=[]
        for v in(v0,v1):
            yy=y+rake*(v-v0); h=half(yy); p=h[j].lerp(h[j+1],v); e=h[j+1]-h[j]; n=Vector((e.z,0,-e.x)).normalized(); p=p+n*off; q.append(bm.verts.new((s*p.x,yy,p.z)))
        L.append(q)
    F_=[bm.faces.new([a[0],a[1],b[1],b[0]]) for a,b in zip(L,L[1:])]; bm.normal_update(); [f.normal_flip() for f in F_ if f.normal.x*s*(1 if j<14 else 0)+f.normal.z*(.3 if j>6 else -.3)<0]; add(g,bm,id,60)
for s in(1,-1):
    for a_,b_ in STEPS:
        for j_,bx_ in((2,(.08,.70,.42,.72)),(5,(.30,.92,.42,.82)),(6,(.08,.70,.42,.84))): foothold(s,a_,b_,j_,bx_)
    decal(s,B,'dark',CY0-.03,CY1+.03,9,.90,1.0,.004)                    # canopy seal
    for a,b in((1.24,1.98),(-3.95,-3.15)): decal(s,'LampF','form',a,b,6,.70,.80,.005)     # formation light strips
    for y0,j,v0,v1 in((3.12,6,.40,.80),(-2.35,6,.30,.66),(-3.7,1,.5,.9)): decal(s,B,'dark',y0-.02,y0+.22,j,v0-.08,v1+.08,.004,.10); decal(s,B,'lens',y0,y0+.20,j,v0,v1,.007,.08)      # flush all-round cameras
    decal(s,B,'dark',-3.05,-2.62,9,.15,.85,.004)                       # flare ports
    for k in range(4): decal(s,B,'metal',-3.02+.10*k,-2.95+.10*k,9,.28,.72,.007)
    cyl(B,(s*.30,4.72,1.335),(s*.33,5.30,1.33),.011,'metal',8,r2=.006)          # air data probe
    # compressor face in the intake, vanes in the exhaust
    for k in range(9): a=2*math.pi*k/9; box(B,(s*(.62+.11*math.cos(a)),.12,2.22+.11*math.sin(a)),(.05,.02,.16),'metal',.0,rot=('Y',90-math.degrees(a)*(1)))
    cyl(B,(s*.62,.08,2.22),(s*.62,.22,2.22),.055,'metal',14,r2=.02)
    for k in(-1,0,1): box(B,(s*(.53+.10*k),-2.50,2.13-.03*k),(.012,.18,.22),'burnt')
    # flush laser warning and approach windows under the brow, static ports, belly lights and aerials
    for y0,y1,j_,v0,v1,m in((4.36,4.52,6,.10,.34,'lens'),(3.62,3.70,6,.62,.80,'lens'),(-4.05,-3.93,6,.35,.55,'lens'),(1.05,1.22,1,.55,.80,'lens'),(-1.95,-1.80,1,.40,.70,'lens')): decal(s,B,'dark',y0-.02,y1+.02,j_,v0-.05,v1+.05,.004,.05); decal(s,B,m,y0,y1,j_,v0,v1,.007,.04)
    for q in range(3): decal(s,B,'metal',3.30+.05*q,3.325+.05*q,6,.12,.18,.004)
    decal(s,'LampF','light',4.30,4.46,1,.25,.55,.006); decal(s,B,'dark',-.95,-.25,1,.30,.62,.004)
    for q in range(6): decal(s,B,'metal',-.93+.11*q,-.87+.11*q,1,.33,.59,.006)      # belly heat exchanger
    for q in range(5): decal(s,B,'black',-2.52-.07*q,-2.49-.07*q,9,.15,.75,.004)       # avionics vents
    for q in range(4): decal(s,B,'black',-4.62-.07*q,-4.59-.07*q,6,.30,.70,.004)       # tail gearbox vents
    # weapon bay and its door, the door being the very piece of skin that is missing there
    h=half(0); o4=[(s*h[5].x,BY0,h[5].z),(s*h[5].x,BY1,h[5].z),(s*h[7].x,BY1,h[7].z),(s*h[7].x,BY0,h[7].z)]; i4=[(s*.42,p[1],p[2]) for p in o4]; bm=bmesh.new(); u=[bm.verts.new(p) for p in o4]; v=[bm.verts.new(p) for p in i4]; bm.faces.new(v); [bm.faces.new([u[k],u[(k+1)%4],v[(k+1)%4],v[k]]) for k in range(4)]
    bm.normal_update(); cc=Vector((s*.7,-.4,1.45)); [f_.normal_flip() for f_ in bm.faces if f_.normal.dot(cc-f_.calc_center_median())<0]; add(B,bm,'bay',10)
    [box(B,(s*.44,-1.15+.30*k,1.46),(.03,.04,.60),'metal',.004) for k in range(6)]; cyl(B,(s*.46,-1.28,1.68),(s*.46,.48,1.68),.018,'metal',8)
    g='bay'+('R' if s>0 else 'L'); org=(o4[2][0],0,o4[2][2]); patch(g,[y for y in YY if BY0-1e-6<=y<=BY1+1e-6],[5,6] if s>0 else [26,27],'paint',.03,org)
    d=Vector(o4[1])-Vector(o4[2]); n=Vector((s*(o4[2][2]-o4[1][2]),0,abs(o4[1][0])-abs(o4[2][0]))).normalized()
    for k in(.20,.50,.80): p=d*k-n*.045; prism(g,[tuple(p+Vector((0,yy,0))+d.normalized()*w) for yy,w in((-1.0,-.03),(.15,-.03),(.15,.03),(-1.0,.03))],tuple(-n),.03,'dark',.005,0)
    # engines: smooth swellings on the shoulders, raked intake lip in front, flat slot behind
    def ps(y,k,dx=0,dz=0,rk=0,fl=1,n=22):
        o=[]
        for q in range(n): a=2*math.pi*q/n; ca,sa=math.cos(a),math.sin(a); e=lambda t:math.copysign(abs(t)**.78,t); x=.66+.36*k*e(ca)+dx; z=2.20+.36*k*fl*e(sa)-.30*(x-.66)+dz; o.append((s*x,y-rk*(x-.36),z))
        return o
    bd=lambda t:math.sin(math.pi*t/2)
    loft(B,[ps(.63,.80,0,0,.62),ps(.60,.86,0,0,.62)]+[ps(.60-3.2*t,.86+.14*bd(min(1,t*3))-.42*max(0,(t-.30)/.70)**1.5,-.13*max(0,(t-.3)/.7)**1.4,-.10*max(0,(t-.3)/.7)**1.4,.62*(1-min(1,t*4)),1-.35*max(0,(t-.4)/.6)) for t in np.linspace(.05,1,16)],'paint',sharp=50,flip=s<0)
    loft(B,[ps(.63,.80,0,0,.62),ps(.60,.74,0,0,.62),ps(.05,.60,-.06,0,.3)],'black',sharp=50,cap1=True,flip=s>0)
    e_=(.58,-.13,-.10,0,.65); loft(B,[ps(-2.60,*e_),ps(-2.61,.50,*e_[1:]),ps(-2.2,.42,-.12,-.08,0,.6)],lambda f:'burnt' if f.calc_center_median().y<-2.595 else 'black',sharp=50,cap1=True,flip=s<0)
    # tail surfaces: thin swept aerofoils
    af=((0,0),(.05,.6),(.25,1),(.6,.7),(1,0),(.6,-.7),(.25,-1),(.05,-.6))
    for (x0,z0,l0,t0),(x1,z1,l1,t1),kx,kz in(((.05,FZ+FR+.04,-5.36,-6.26),(.80,FZ+1.44,-6.28,-6.78),.028,-.014),((.10,FZ-.30,-5.36,-6.16),(1.12,FZ-.42,-6.06,-6.42),.004,.026)):
        loft(B,[[(s*(x0+(x1-x0)*t+q*kx*m),l0+(l1-l0)*t-u*((l0-t0)+((l1-t1)-(l0-t0))*t)*c_,z0+(z1-z0)*t+q*kz*m) for u,q in af] for t,m,c_ in((0,1,1),(.5,.8,1),(.96,.5,1),(1,.2,.9))],'paint',cap0=True,cap1=True,sharp=50)
    box('LampR',(s*.80,-6.56,FZ+1.44),(.02,.12,.02),'red' if s<0 else 'green',.006)
[prism(B,[(0,y,z) for y,z in((-3.02,2.46),(-3.16,2.46),(-3.12,2.24),(-2.75,2.30))],(d,0,0),.01,'dark',.004,0) for d in(1,-1)]; [cyl(B,(0,y,z),(0,y,z+.03),.07,'dark',20,r2=.05) for y,z in((-3.75,2.13),)]
# mast fairing flows out of the spine
def oval(hw,cy,lf,la,z,n=28): return [(hw*math.cos(2*math.pi*q/n),RY+cy+(lf if math.sin(2*math.pi*q/n)>0 else la)*math.sin(2*math.pi*q/n),z) for q in range(n)]
loft(B,[oval(.44-.22*t**.6,0,.80-.52*t**.6,1.35-1.05*t**.6,2.58+(RZ-.01-2.58)*t) for t in(0,.12,.27,.45,.65,.85,1)],'paint',cap1=True,sharp=45)
lathe(B,[(-.19,FR),(-.18,FR+.05),(-.13,FR+.115),(-.05,FR+.155),(.05,FR+.155),(.13,FR+.115),(.18,FR+.05),(.19,FR),(.05,FR-.03),(-.05,FR-.03),(-.19,FR)],lambda f:'dark' if math.hypot(f.calc_center_median().y,f.calc_center_median().z)<FR else 'paint',44,axis='X',at=(0,FY,FZ),flip=True,sharp=50)
for k in range(3): a=math.radians(90+120*k+30); prism(B,[(.10,FY+r*math.cos(a+d),FZ+r*math.sin(a+d)) for r,d in((.12,.18),(FR,.05),(FR,-.05),(.12,-.18))],(1,0,0),.03,'dark',.004,0)
cyl(B,(.02,FY,FZ),(.16,FY,FZ),.12,'dark',18,r2=.07); box('LampR',(0,FY-FR-.155,FZ),(.03,.02,.10),'red',.006)
# dark tub, seats, screens
T0=[(-.62,CY0,1.80),(.62,CY0,1.80),(.24,3.70,1.36),(-.24,3.70,1.36)]; T1=[(-.60,CY0,1.10),(.60,CY0,1.10),(.24,3.66,.92),(-.24,3.66,.92)]; bm=bmesh.new(); a=[bm.verts.new(p) for p in T0]; b=[bm.verts.new(p) for p in T1]; bm.faces.new(b); [bm.faces.new([a[i],a[(i+1)%4],b[(i+1)%4],b[i]]) for i in range(4)]; bm.normal_update(); [f.normal_flip() for f in bm.faces if f.normal.dot(Vector((0,2.0,1.4))-f.calc_center_median())<0]; add('wellC',bm,'well',10)
for p in(G_P,P_P):
    y,z=p[1],p[2]; box('wellC',(0,y,z),(.40,.42,.09),'seat',.03); box('wellC',(0,y-.24,z+.30),(.40,.09,.60),'seat',.03,rot=('X',8)); box('wellC',(0,y-.30,z+.68),(.24,.10,.18),'dark',.03,rot=('X',8)); [box('wellC',(q*.09,y-.18,z+.32),(.04,.02,.50),'orange',.0,rot=('X',8)) for q in(1,-1)]
    w=.62 if p is P_P else .50; box('wellC',(0,y+.60,z+.26),(w,.10,.36),'dark',.02,rot=('X',-15)); [box('wellC',(q*w*.25,y+.545,z+.28),(w*.40,.012,.20),'screen',.0,rot=('X',-15)) for q in(1,-1)]; box('wellC',(0,y+.62,z+.47),(w*.9,.22,.03),'dark',.01)
    for q in(1,-1): box('wellC',(q*(w/2+.02),y+.10,z+.10),(.12,.62,.12),'dark',.01); [box('wellC',(q*(w/2+.02),y+.30-.09*k,z+.165),(.07,.04,.012),('red','screen','orange','metal')[k%4]) for k in range(6)]; cyl('wellC',(q*(w/2-.02),y+.22,z+.10),(q*(w/2-.03),y+.26,z+.28),.018,'black',8)
# sight: smooth smoked head closing off the beak
S='sight'; el=lambda y,w,h,n=24:[(w*math.cos(2*math.pi*q/n),y,h*math.sin(2*math.pi*q/n)) for q in range(n)]
loft(S,[el(.36*math.sin(t)-.06,.205*math.cos(t)+.002,.150*math.cos(t)+.002) for t in np.linspace(-.25,1.565,10)],lambda f:'lens' if f.calc_center_median().y>.17 else 'black',cap0=True,cap1=True,sharp=60)
cyl(B,(0,GY,GZ-.05),(0,GY,GZ+.10),.31,'paint',32)
g='gunyaw'; lathe(g,[(-.05,.31),(-.09,.31),(-.15,.28),(-.20,.21),(-.22,.12),(-.22,0)],'paint',32,axis='Z',flip=False,sharp=50); lathe(g,[(-.05,.31),(-.05,0)],'dark',32,axis='Z'); [prism(g,[(q*.13,y,z) for y,z in((-.18,-.10),(.20,-.10),(.15,-.27),(-.08,-.29))],(d*q,0,0),t,'dark',.01 if d>0 else 0,.0) for q in(1,-1) for d,t in((1,.045),(-1,.002))]
g='gunpit'; box(g,(0,-.02,0),(.22,.62,.20),'dark',.03); box(g,(0,.33,.0),(.17,.14,.17),'gun',.03); box(g,(.16,-.10,.03),(.10,.26,.14),'dark',.02)
g='barrels'; [cyl(g,(.043*math.cos(a),0,.043*math.sin(a)),(.043*math.cos(a),1.02,.043*math.sin(a)),.021,'gun',10) for a in(math.pi/2,math.pi*7/6,math.pi*11/6)]; [cyl(g,(0,y,0),(0,y+.035,0),.078,'black',14) for y in(.30,.66,.94)]
g='gunpit'; [box(g,(.17+.012*k,-.12-.055*k,.03+.020*k),(.115,.045,.15),'metal' if k%2 else 'dark',.006,rot=('X',18)) for k in range(5)]; [cyl(g,(q*.075,.30,.055),(q*.075,.44,.055),.020,'metal',10) for q in(1,-1)]; cyl(g,(0,.41,0),(0,.45,0),.092,'metal',18); [box(g,(q*.113,-.02,-.02+.05*k),(.008,.44,.018),'metal') for q in(1,-1) for k in(-1,0,1)]; box(g,(-.13,.05,.05),(.05,.16,.07),'dark',.012); cyl(g,(-.13,.13,.05),(-.13,.138,.05),.024,'lens',12)
g='barrels'; [cyl(g,(.043*math.cos(a),.98,.043*math.sin(a)),(.043*math.cos(a),1.08,.043*math.sin(a)),.027,'black',10) for a in(math.pi/2,math.pi*7/6,math.pi*11/6)]; cyl(g,(0,.02,0),(0,.98,0),.014,'metal',8)
def wheel(g,r,w): lathe(g,[(-w/2,r*.3),(-w/2,r*.6),(-w/2+.01,r*.66),(-w/2,r*.9),(-w/2+.03,r),(w/2-.03,r),(w/2,r*.9),(w/2-.01,r*.66),(w/2,r*.6),(w/2,r*.3),(w/2+.015,0)],lambda f:'rubber' if math.hypot(f.calc_center_median().y,f.calc_center_median().z)>r*.64 else 'metal',22); cyl(g,(-w/2-.01,0,0),(-w/2,0,0),r*.3,'metal',12)
x,y,z,r=MG; a=Vector((0,0,0)); b=Vector((MW[0]-x,MW[1]-y,r-z)); g='leg'; cyl(g,(-.12,0,0),(.07,0,0),.12,'dark',14); cyl(g,a,b*.60,.085,'paint2',12); cyl(g,b*.5,b,.055,'metal',12); cyl(g,b,b+Vector((.16,0,0)),.04,'metal',10); prism(g,[tuple(q) for q in(a+Vector((.05,.17,.02)),a+Vector((.05,-.17,.02)),b*.72+Vector((.05,-.09,0)),b*.72+Vector((.05,.09,0)))],(1,0,0),.05,'paint2',.01,0); wheel('wheel',r,.24)
x,y,z,r=TG; b=Vector((0,TW-y,r-z)); g='legT'; cyl(g,(-.06,0,0),(.06,0,0),.05,'dark',12); cyl(g,a,b*.7,.065,'paint2',10); [cyl(g,b*.62+Vector((q*.095,0,0)),b+Vector((q*.095,0,0)),.028,'metal',8) for q in(1,-1)]; cyl(g,b*.65-Vector((.12,0,0)),b*.65+Vector((.12,0,0)),.045,'metal',10); wheel('wheelT',r,.17)
g='leg'; b=Vector((MW[0]-MG[0],MW[1]-MG[1],MG[3]-MG[2])); cyl(g,b+Vector((.015,0,0)),b+Vector((.035,0,0)),.15,'metal',20); cyl(g,Vector((-.05,.06,0)),b*.9+Vector((-.05,.05,0)),.012,'black',6); [box(g,tuple(b*t+Vector((0,-.09,0))),(.05,.10,.03),'metal',.006) for t in(.55,.72)]
g='fan'; cyl(g,(-.10,0,0),(.03,0,0),.115,'metal',18)
for k in range(10): a=math.radians(36*k); u=Vector((0,math.cos(a),math.sin(a))); v=Vector((0,-math.sin(a),math.cos(a))); X=Vector((1,0,0)); loft(g,[[tuple(u*rr+(v*c0+X*c1)*w+X*-.04) for c0,c1 in((-1,-.55),(0,.10),(1,.55),(0,-.10))] for rr,w in((.10,.05),(FR-.055,.062))],'black',cap0=True,cap1=True)
Q=os.environ.get('QUICK'); finish('body',int(os.environ.get('RES','2048')),H,samples=int(os.environ.get('SPP','8')),scale={'Body':1.0,'sight':1.4,'gunyaw':1.1,'gunpit':1.1,'barrels':1.1,'wellC':.3,'glassG':.2,'glassP':.2},away={'bayR':(9,0,0),'bayL':(-9,0,0),'sight':(9,3,0),'gunyaw':(9,5,0),'gunpit':(9,7,0),'barrels':(9,9,0),'leg':(-9,3,0),'wheel':(-9,5,0),'legT':(-9,7,0),'wheelT':(-9,9,0),'fan':(9,-4,0),'wellC':(0,0,-6),'canG':(0,14,0),'glassG':(0,14,0),'canP':(0,14,3),'glassP':(0,14,3)})
