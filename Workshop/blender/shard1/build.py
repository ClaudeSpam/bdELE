"""Model of the Shard. Right wing and fin only; the left ones are mirrors, so nothing written goes on them."""
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..',H+'/../tank']; from solid import *
start(); C=lambda a,b,t:a+(b-a)*t; QUICK=sys.argv[-1]=='quick'
h=hull(); MIR=lambda P:[(-p[0],p[1]) for p in P]; mid=lambda P:(sum(p[0] for p in P)/len(P),sum(p[1] for p in P)/len(P))
# ================= pockets
cb=[W[2]-.012,C1[2]-.012,CB[2]-.012,CB[2]-.012,C1[2]-.012,W[2]-.012]
for a,b in((0,1),(1,2)): P4=[CAN[a],CAN[b],CAN[5-b],CAN[5-a]]; z=[cb[a],cb[b],cb[b],cb[a]]; boo(h,prism([(p[0],p[1]+(1e-3 if p[1]<1.6 else 0)) for p in P4],z,3,'frame'))
def width(y): return C(W[0],C1[0],(4.02-y)/(4.02-2.85)) if y>2.85 else C(C1[0],CB[0],(2.85-y)/1.30)
ins=.045; tub=lambda y0,y1,zf:[boo(h,prism([(width(a)-ins,a),(width(b)-ins,b),(-width(b)+ins,b),(-width(a)+ins,a)],zf,1.0,'tub')) for a,b in(((y0,2.85),(2.85,y1)) if y0<2.85<y1 else ((y0,y1),))]
tub(1.60,2.70,.17); tub(2.699,3.70,-.27); tub(3.699,3.96,.44)
for q in(1,-1):
    b=BAYH if q>0 else MIR(BAYH); boo(h,prism(b,-2,BZ,'bay')); w=MWELL if q>0 else MIR(MWELL); boo(h,prism(w,-2,[.46,.40,.42,.50],'bay'))
    e=[(q*x,te(x)+d) for x,d in EXH]; boo(h,prism(e,[top(*p)-(.15 if d>.2 else .02) for p,(x,d) in zip(e,EXH)],2,'burner'))
    i=[(q*x,y) for x,y in INT]; boo(h,prism(i,[max(bot(*p)+.05,top(*p)-.20) for p in i],2,'duct'))
boo(h,prism(NWELL,-2,[WCEIL(x,y) for x,y in NWELL],'bay'))
full=hull(); boo(h,prism(LDO,-2,[min(.07,top(-x,y)-.03) for x,y in LDO],'bay')); boo(h,prism(FUEL,-2,-.15,'bay'))
PP=[(PHW,PORT[1]+PHL),(PHW,PORT[1]-PHL),(-PHW,PORT[1]-PHL),(-PHW,PORT[1]+PHL)]; boo(h,prism(PP,[top(*p)-.20 for p in PP],2,'dark'))
zc=lambda p:WCEIL(0,p[1])+.03
boo(h,prism(NLID,[zc(p) for p in NLID],2,'bay'))                                     # radar bay: a hump over the wheel well, deeper on both sides
for q in(1,-1): DP=[(q*.17,4.16),(q*.41,4.345),(q*.345,4.71),(q*.17,4.97)]; boo(h,prism(DP,[max(.035,bot(*p)+.05) for p in DP],.34,'bay'))
check(h,'hull with pockets')
# ================= wing off, elevons off
big=lambda x0,x1:prism([(x0,8),(x1,8),(x1,-8),(x0,-8)],-3,3,'joint')
wing=boo(dup(h),big(XJ,6),'INTERSECT'); body=boo(h,big(-XJ,XJ),'INTERSECT'); check(body,'body'); check(wing,'wing')
for (a,b),g in zip(EL,('Elevon','Aileron')):
    e=[(a,te(a)+EC(a)),(b,te(b)+EC(b)),(b,te(b)-.3),(a,te(a)-.3)]; s=boo(dup(wing),prism(e,-2,2,'hinge'),'INTERSECT'); boo(wing,prism([(a-.012,te(a)+EC(a)+.014),(b+.012,te(b)+EC(b)+.014),(b+.012,te(b)-.31),(a-.012,te(a)-.31)],-2,2,'hinge')); put(g,s)
put('Body',body); put('Wing',wing)
# ================= doors, all lifted from the same skin
gp=-.007
for q,s in((1,'R'),(-1,'L')):
    M_=lambda P:P if q>0 else MIR(P); yf=lambda x:C(2.72,2.62,(x-KEEL)/(BX-KEEL)); yb=lambda x:C(-1.00,-1.10,(x-KEEL)/(BX-KEEL))
    for g,a,b in(('doorI',KEEL,BMID),('doorO',BMID,BX)):
        put(g+s,skin(h,grow(M_([(a,yf(a)),(b,yf(b)),(b,yb(b)),(a,yb(a))]),gp),-1,.022,'under','bay')); [box(g+s,(q*(a+b)/2,y,bot((a+b)/2,y)+.034),(.36,.03,.024),'bayrib',.004) for y in(2.2,1.4,.6,-.2,-.8)]
    put(f'M{s}Door',skin(h,grow(M_(MWELL),gp),-1,.022,'under','bay'))
for q,s in((1,'R'),(-1,'L')): put(f'NDoor{s}',skin(h,grow([(q*.002,5.28),(q*.13,5.28),(q*.13,3.82),(q*.002,3.82)],-.004),-1,.016,'under','bay'))
put('FuelDoor',skin(h,grow(FUEL,gp),-1,.016,'under','bay'))
# ladder door: only the lowest 18 mm of the hull inside the toothed outline, so the outside is exactly the old skin
up_=dup(full); up_.data.transform(Matrix.Translation((0,0,.018))); cx,cy=[sum(p[k] for p in LDO)/len(LDO) for k in(0,1)]; NI=[(cx+(x-cx)*.965,cy+(y-cy)*.985) for x,y in LDO]
door=boo(full,prism(NI,-2,[(top(-x,y)+bot(-x,y))/2 for x,y in NI],'bay'),'INTERSECT')
for m_i in range(len(up_.data.materials)): up_.data.materials[m_i]=mat('bay')
boo(door,up_); check(door,'ladder door'); put('LadderDoor',door)
ud=lambda x,y,d:(x,y,bot(-x,y)+.018+d); D_='LadderDoor'
for a,b in(((-1.11,3.13),(-1.12,2.56)),((-1.23,3.13),(-1.24,2.58)),((-1.11,3.13),(-1.24,2.58))): cyl(D_,ud(*a,.012),ud(*b,.012),.007,'steel',8)
for x,y in((-1.11,3.13),(-1.12,2.56),(-1.23,3.13),(-1.24,2.58),(-1.175,2.85)): box(D_,ud(x,y,.010),(.034,.034,.022),'metal',.005)
for y,x0,x1 in((3.16,-1.075,-1.24),(2.92,-1.09,-1.29),(2.66,-1.075,-1.36),(2.52,-1.08,-1.34)): cyl(D_,ud(x0,y,.004),ud(x1,y,.004),.006,'bayrib',6)
# the bracket the mast hangs on, ribs, and the two curved arms the door swings on
box('Body',(-1.085,3.065,-.065),(.06,.10,.09),'steel',.010); cyl('Body',(-1.06,3.065,-.065),(-1.235,3.065,-.05),.017,'metal',14); [box('Body',(-1.06,y,-.06),(.02,.025,.16),'bayrib',.004) for y in(2.62,2.90)]; box('Body',(-1.062,2.76,-.03),(.018,.10,.045),'orange',.006)
a0,a1=[Vector(p) for p in HINGE['LadderDoor'][:2]]; ax=(a1-a0).normalized()
for t in(.10,.90):
    q=a0.lerp(a1,t); arm=[q+Vector((0,-.10,.030)),q+Vector((0,-.055,.055)),q+Vector((0,-.018,.050)),q+Vector((0,-.004,.022)),q+Vector((0,0,.004))]
    loft(D_,[[tuple(p+ax*dx+(u*w_)) for dx,w_ in((-.010,-.010),(-.010,.010),(.010,.010),(.010,-.010))] for p,u in zip(arm,(Vector((0,0,1)),Vector((0,.4,.9)),Vector((0,.9,.4)),Vector((0,1,0)),Vector((0,1,0))))],'steel',cap0=True,cap1=True,sharp=30)
    cyl(D_,tuple(q-ax*.020),tuple(q+ax*.020),.009,'metal',10)
def lb(g,u0,u1,s0,s1,t0,t1,id,b=0): loft(g,[[lad(u,s_,t) for s_,t in((s0,t0),(s1,t0),(s1,t1),(s0,t1))] for u in(u0,u1)],id,cap0=True,cap1=True,sharp=20)
for n,(u0,u1,w_) in enumerate(LSEG):
    g=f'Mast{n+1}'; lb(g,u0,u1,-w_,w_,-w_,w_,'mast'); lb(g,u1-.075,u1-.005,-w_-.010,w_+.010,-w_-.010,w_+.010,'gearw')
    for q in(1,-1): lb(g,u0+.06,u1-.11,-w_*.45,w_*.45,q*w_-.0015,q*w_+.0015,'mastin'); lb(g,u0+.06,u1-.11,q*w_-.0015,q*w_+.0015,-w_*.45,w_*.45,'mastin')
lb('Mast1',-.03,.03,-.055,.055,-.055,.055,'steel'); lb('Mast3',.545,.575,-.020,.020,-.020,.020,'rubber')
for g,(u,q,w_,b_) in FEET.items():
    a,b=sorted((q*(w_+.012),q*(w_+.026))); l=.135*b_; lb(g,u-l,u+.006,a,b,-.036*b_,.036*b_,'gearw'); a-=.002; b+=.002; n=int(3*b_+.5); [lb(g,u-.120*b_+.034*k,u-.100*b_+.034*k,a,b,t-.008,t+.008,'mastin') for k in range(n) for t in((-.018,.018) if b_==1 else (-.034,0,.034))]

# ================= canopy: every pane its own plate, thick frames between them
CG=0.0; cz=lambda y:max(0,1)
panes=[(W,P,m_(P),m_(W))]+[tuple(p if s>0 else m_(p) for p in t) for t in((W,C1,P),(C1,CB,P)) for s in(1,-1)]
def cutback(F,y0):
    """part of the skin ahead of y0"""
    out=[]
    for f in F:
        r=[]
        for p,q in zip(f,f[1:]+f[:1]):
            if p[1]>=y0-1e-9: r.append(p)
            if (p[1]-y0)*(q[1]-y0)<-1e-12: t=(y0-p[1])/(q[1]-p[1]); r.append(tuple(C(p[i],q[i],t) for i in range(3)))
        if len(r)>2: out.append(tuple(r))
    return out
rear=cutback([(P,CB,D),(m_(P),m_(CB),m_(D)),(P,D,m_(D),m_(P))],CB[1]); shell=panes+rear
bm=bmesh.new(); inside=Vector((0,2.6,.7)); gl=len(panes)
for i,f in enumerate(shell): q=bm.faces.new([bm.verts.new(p) for p in f]); q.material_index=0 if i<gl else 1
bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
if sum(f.normal.dot(f.calc_center_median()-inside) for f in bm.faces)<0: bmesh.ops.reverse_faces(bm,faces=bm.faces[:])
for v in bm.verts: v.co+=Vector((0,.004,.002))
co=bobj('can',bm,['glass','frame','cream']); sm=co.modifiers.new('s','SOLIDIFY'); sm.thickness=.028; sm.offset=-1; sm.use_even_offset=True; sm.material_offset=0; sm.use_rim=True; sm.material_offset_rim=2; bpy.context.view_layer.objects.active=co; bpy.ops.object.modifier_apply(modifier='s'); gl_=dup(co)
for o_,keep in((gl_,True),(co,False)):
    b_=bmesh.new(); b_.from_mesh(o_.data); bmesh.ops.delete(b_,geom=[f for f in b_.faces if (f.material_index==0)!=keep],context='FACES'); b_.to_mesh(o_.data); b_.free()
put('Canopy',co); put('CanGlass',gl_)
def bar(g,a,b,w,t,id,up):
    a,b=Vector(a),Vector(b); d=(b-a).normalized(); u=Vector(up); u=(u-d*u.dot(d)).normalized(); r=d.cross(u); R=[[p+r*x*w+u*z for x,z in((-1,-.034),(1,-.034),(1,.004),(.72,t),(-.72,t),(-1,.004))] for p in(a,b)]; loft(g,[[tuple(v) for v in r_] for r_ in R],id,cap0=True,cap1=True,sharp=20)
out=lambda p:(p[0]*.8,.15,1)
EDG=[(W,P,.026),(C1,P,.030),(CB,P,.030),(W,C1,.030),(C1,CB,.030)]
for a,b,w in EDG:
    for f in(lambda p:p,m_): bar('Canopy',f(a),f(b),w,.011,'frame',f(out(Vector(a).lerp(Vector(b),.5))) if a not in(W,C1) or b is P else f((.8,.1,.7)))
bar('Canopy',W,m_(W),.028,.011,'frame',(0,.6,1)); bar('Canopy',P,m_(P),.034,.011,'frame',(0,0,1))
[box('Canopy',(s*.13,CHY+.10,CHZ-.05),(.05,.24,.05),'steel',.01) for s in(1,-1)]; [cyl('Canopy',(s*.50,2.45,.93),(s*.50,2.75,.90),.012,'orange',8) for s in(1,-1)]
# mirrors on the frame
[box('Canopy',(s*.34,2.74,.955),(.11,.015,.045),'steel',.006,rot=('Z',s*-20)) for s in(1,-1)]
[cyl('Body',(s*.13,1.60,.70),(s*.13,1.62,1.02),.022,'steel',12) for s in(1,-1)]         # canopy jacks
# ================= seen when the canopy is up
exec(open(H+'/cabparts.py').read()); chair('EjSeat',simple=True); dash('Body',None,simple=True)
# ================= bays, wells, ports
for q in(1,-1):
    for y in(2.3,1.55,.05,-.75): box('Body',(q*.495,y,BZ-.02),(.86,.05,.04),'bayrib',.006)
    [lathe('Body',[(0,.020),(0,.034),(-.016,.034),(-.016,.020)],'steel',16,axis='Z',at=(q*x,.80+d,BZ+.002)) for x in(.26,.73) for d in(.36,-.36)]
    [cyl('Body',(q*(BX-.03),y0,.04),(q*(BX-.03),y1,.04),.016,id,8) for y0,y1,id in((2.5,-1.0,'orange'),(2.4,-.9,'steel'))]; box('Body',(q*.10,1.9,.02),(.10,.5,.12),'panel',.02)
    for y in(.35,-.15,-.6): box('Body',(q*1.545,y,.18),(.02,.05,.34),'bayrib',.004)
    box('Body',(q*1.19,-.3,.25),(.035,.9,.03),'steel',.006); cyl('Body',(q*1.18,.45,.05),(q*1.36,.45,.05),.05,'steel',14)
    # exhaust: vanes across the slot; intake: slanted grid
    for k in range(6): x=C(.86,1.46,k/5); y0,y1=te(x)+.385,te(x)+.115; loft('Body',[[(q*(x+d),y,z) for d,z in((-.008,top(x,y)-(.13 if y==y0 else .018)),(.008,top(x,y)-(.13 if y==y0 else .018)),(.008,top(x,y)-.006),(-.008,top(x,y)-.006))] for y in(y0,y1)],'nozzle',cap0=True,cap1=True,flip=q<0)
    I=[Vector((q*x,y,top(x,y))) for x,y in INT]; n=(I[1]-I[0]).cross(I[3]-I[0]).normalized(); n=n if n.z>0 else -n
    for k in range(1,12):
        t=k/12; a,b=I[0].lerp(I[3],t),I[1].lerp(I[2],t); d=(I[3]-I[0]).normalized()*.018; loft('Body',[[tuple(p+o) for o in(n*-.004-d*.35,n*-.004+d*.35,n*-.06+d*1.6,n*-.06+d*.9)] for p in(a,b)],'lip',cap0=True,cap1=True,sharp=20)
    for t in(.33,.67): a,b=I[0].lerp(I[1],t),I[3].lerp(I[2],t); cyl('Body',tuple(a-n*.012),tuple(b-n*.012),.008,'lip',6)
    E_=[I[0],I[1],I[2],I[3]]; [bar('Body',E_[k],E_[(k+1)%4],.017,.006,'lip',tuple(n)) for k in range(4)]
    # air data probes: four-sided needles out of the front edge
    for t in(.035,.10): p=Vector(L(t)); p.x*=q; loft('Body',[[tuple(p+Vector((dx,e,dz))) for dx,dz in((r_,0),(0,r_),(-r_,0),(0,-r_))] for e,r_ in((-.10,.030),(.02,.022),(.30,.003))],'metal',cap0=True,cap1=True,sharp=20)
box('Body',(0,3.95,.0),(.24,.09,.07),'steel',.01); [box('Body',(s*.118,y,.050),(.014,.05,.13),'bayrib',.003) for s in(1,-1) for y in(4.3,4.7)]
# ground fuel socket
fx,fy=mid(FUEL); cyl('Body',(fx,fy,-.15),(fx,fy,-.21),.092,'yellow',24); cyl('Body',(fx,fy,-.20),(fx,fy,-.265),.060,'metal',20); cyl('Body',(fx,fy,-.262),(fx,fy,-.268),.040,'black',18); [box('Body',(fx+.075*math.cos(a),fy+.075*math.sin(a),-.225),(.022,.022,.04),'metal',.004) for a in(.5,2.6,4.7)]; box('Body',(1.12,2.40,-.17),(.04,.04,.04),'lamp',.004)
# ================= radar: a flat array leaning back, its boxes behind it, foam cones in front
put('NoseLid',skin(h,grow(NLID,-.006),1,.024,'body','bay')); LZ=lambda x,y:top(x,y)-.026
[box('NoseLid',(s*.10,4.47,LZ(.10,4.47)-.012),(.025,.62,.022),'bayrib',.004,rot=('X',-15.3)) for s in(1,-1)]
TILT=math.radians(24); AY=4.56; Ar=lambda u,v,d=0:(u,AY-v*math.sin(TILT)+d*math.cos(TILT),.050+v*math.cos(TILT)+d*math.sin(TILT))
def vtop(u):
    v=0
    while Ar(u,v)[2]<top(u,Ar(u,v)[1])-.075: v+=.002
    return v
vbot=lambda u:.0 if abs(u)>.185 else .150
US=[-.345,-.30,-.20,-.185,-.17,0,.17,.185,.20,.30,.345]; OUTL=[(u,vtop(u)) for u in(-.345,-.17,0,.17,.345)]; OUTL=OUTL+[(.345,.0),(.185,.0),(.185,.150),(-.185,.150),(-.185,.0),(-.345,.0)]
def slab(g,P,d0,d1,id): bm=bmesh.new(); a=[bm.verts.new(Ar(*p,d0)) for p in P]; c=[bm.verts.new(Ar(*p,d1)) for p in P]; n=len(P); [bm.faces.new((a[i],a[(i+1)%n],c[(i+1)%n],c[i])) for i in range(n)]; bmesh.ops.triangulate(bm,faces=[bm.faces.new(a),bm.faces.new(c)]); put(g,bobj('slab',bm,[id]))
slab('Radar',OUTL,-.035,.0,'aplate'); cu,cv=0,.14
rim=lambda k:[(u*k[0],v*k[1]+k[2]) for u,v in OUTL]
for (u0,v0),(u1,v1) in zip(OUTL,OUTL[1:]+OUTL[:1]):
    A3,B3=Vector(Ar(u0,v0,-.012)),Vector(Ar(u1,v1,-.012)); cyl('Radar',tuple(A3),tuple(B3),.0105,'steel',8)
PU,PV=.0345,.0285; nel=0
for i in range(-10,11):
    for k in range(0,16):
        u=i*PU+(PU/2 if k%2 else 0); v=.022+k*PV
        if abs(u)+PU*.42>.335 or v+PV*.42>min(vtop(max(-.345,min(.345,u-PU*.4))),vtop(max(-.345,min(.345,u+PU*.4))))-.010 or (abs(u)-PU*.42<.195 and v-PV*.42<.160): continue
        r_=[[Ar(u+a*PU*w_,v+c*PV*w_,d) for a,c in((-1,1),(1,1),(1,-1),(-1,-1))] for w_,d in((.40,-.002),(.36,.007))]; loft('Radar',r_,'aesa',cap1=True,sharp=10); nel+=1
print('array elements',nel)
for u in(-.265,.265):
    for v in(.05,.13,.21): p=Vector(Ar(u,v,-.055)); box('Radar',tuple(p),(.11,.045,.062),'panel',.005,rot=('X',24)); [box('Radar',tuple(p+Vector((d,-.026,0))),(.008,.014,.055),'metal',0) for d in(-.040,-.020,0,.020,.040)]
box('Radar',Ar(0,.215,-.060),(.27,.050,.075),'panel',.006,rot=('X',24)); box('Radar',(0,4.235,WCEIL(0,4.235)+.115),(.26,.13,.15),'dark2',.010); [box('Radar',(x_,4.235,WCEIL(0,4.235)+.195),(.030,.10,.010),'metal',.002) for x_ in(-.09,-.045,0,.045,.09)]
for s in(1,-1):
    P5=[Vector(p) for p in((s*.09,4.17,.23),(s*.215,4.215,.22),(s*.275,4.32,.12),(s*.275,4.42,.10))]; [cyl('Radar',tuple(a),tuple(c),.0095,'cool' if s>0 else 'orange',10) for a,c in zip(P5,P5[1:])]; [cyl('Radar',tuple(p-Vector((0,.007,0))),tuple(p+Vector((0,.007,0))),.0135,'metal',10) for p in P5[1:3]]
    cyl('Radar',(s*.315,4.36,.05),Ar(s*.315,.20,-.030),.009,'steel',8); box('Radar',(s*.305,4.345,.055),(.05,.05,.035),'steel',.005)
    # foam cones on the floor ahead of the array
    for i in range(3):
        for k in range(3):
            x_,y_=s*(.195+.045*i),4.665+.050*k
            if abs(x_)>.36-(y_-4.72)*.73-.02 and y_>4.70: continue
            z_=max(.035,bot(x_,y_)+.05); hh=min(.055,top(x_,y_)-.04-z_)
            if hh>.02: loft('Radar',[[(x_+a*.021,y_+c*.023,z_) for a,c in((-1,-1),(1,-1),(1,1),(-1,1))],[(x_+a*.002,y_+c*.002,z_+hh) for a,c in((-1,-1),(1,-1),(1,1),(-1,1))]],'foam',cap1=True,sharp=10)
    # lid struts and latches
    cyl('NoseLid',(s*.36,4.36,LZ(.36,4.36)-.012),(s*.31,4.62,LZ(.31,4.62)-.012),.007,'chrome',8); box('Body',(s*.135,4.985,LZ(.13,4.985)-.030),(.03,.03,.03),'orange',.004)
[box('Body',(s*.12,4.135,top(.12,4.135)-.045),(.05,.03,.05),'steel',.006) for s in(1,-1)]
# ================= sensor window under the chin: flat panes, thin frames
R0=[(x,y,bot(x,y)+.004) for x,y in ELOOK]; R0=R0+[m_(p) for p in R0[::-1]]; R1=[(x*.60,5.50+(y-5.50)*.62,EOTS[2]-.030) for x,y in ELOOK]; R1=R1+[m_(p) for p in R1[::-1]]
loft('Body',[R0,R1],'sensor',cap1=True,sharp=5)
for i in range(6): cyl('Body',R0[i],R1[i],.0045,'lip',6); cyl('Body',R1[i],R1[(i+1)%6],.0045,'lip',6); cyl('Body',R0[i],R0[(i+1)%6],.0060,'lip',6)
# lights
[box('Body',(s*.20,-2.95,top(.2,-2.95)+.0),(.05,.10,.02),'lamp',.004) for s in(1,)]; box('Body',(0,1.0,top(0,1.0)+.004),(.05,.09,.03),'lamp',.006)
# wingtip light sits in the tip itself, small hinge blisters under the wing
t=Vector(T1).lerp(Vector(T2),.18); box('Wing',(t.x-.035,t.y-.02,t.z+.004),(.05,.16,.035),'lamp',.008)
for a,b in EL:
    for x in(C(a,b,.22),C(a,b,.78)): y=te(x)+EC(x); loft('Wing',[[(x-w,yy,bot(x,yy)+.004),(x,yy,bot(x,yy)-d),(x+w,yy,bot(x,yy)+.004)] for yy,w,d in((y+.22,.004,.002),(y+.08,.022,.032),(y+.02,.020,.030))],'under',cap0=True,cap1=True,sharp=15)
[box('Wing',(XJ+.004,y,z),(.05,.10,.05),'steel',.006) for y,z in((-.2,.14),(-1.4,.18))]
# ================= bay rail, drawn at the first station, stowed: beam, launch lugs, two pistons that hide in the roof
rx,ry=RAILS[0]; loft('RailBeam',[[(rx+a,y,z_) for a,z_ in((-.024,.052),(.024,.052),(.034,.066),(.034,.090),(.020,.099),(-.020,.099),(-.034,.090),(-.034,.066))] for y in(ry-RLEN/2,ry-RLEN/2+.05,ry+RLEN/2-.05,ry+RLEN/2)],'rail',cap0=True,cap1=True,sharp=20)
[box('RailBeam',(rx+s*.031,ry,.078),(.010,RLEN*.86,.012),'metal',.002) for s in(1,-1)]
for d in(.32,-.32): box('RailLug',(rx,ry+d,.052),(.082,.11,.022),'metal',.005); [box('RailLug',(rx+s*.036,ry+d,.040),(.012,.05,.024),'orange',.003) for s in(1,-1)]
for d in(.36,-.36): cyl('RailPost',(rx,ry+d,.096),(rx,ry+d,.096+RDROP+.03),.013,'chrome',14); cyl('RailPost',(rx,ry+d,.092),(rx,ry+d,.114),.024,'steel',14)
# ================= fin: fixed root, all-moving blade
def blade(g,h0,h1,id):
    ks=((0,0),(.42,1),(1,0)); 
    sec=lambda h_:[fin(h_,k,n*FT/2*C(1,.5,h_/1.8)) for k,n in((0,0),(.42,1),(1,0),(.42,-1))]
    loft(g,[sec(h0),sec(h1)],id,cap0=True,cap1=True,sharp=2)
blade('Fin',0,FS-.008,'fin'); blade('Blade',FS+.008,1.80,'fin'); cyl('Blade',fin(FS-.05,.42),fin(FS+.05,.42),.035,'steel',14)
# ================= gear
def wheel(g,W_,R,w,sides=1):
    X,Y,Z=W_; lathe(g,[(-w*.72,R*.60),(-w,R*.76),(-w*.96,R*.92),(-w*.62,R),(-w*.12,R),(-.006,R*.975),(.006,R*.975),(w*.12,R),(w*.62,R),(w*.96,R*.92),(w,R*.76),(w*.72,R*.60)],'tyre',36,at=W_,flip=True)
    for q in(1,-1):
        lathe(g,[(q*w*.30,.0),(q*w*.34,R*.20),(q*w*.62,R*.24),(q*w*.40,R*.30),(q*w*.44,R*.50),(q*w*.76,R*.61)],'hub',28,at=W_,flip=q<0,sharp=25)
        for i in range(7): a=2*math.pi*i/7; cyl(g,(X+q*w*.40,Y+R*.40*math.cos(a),Z+R*.40*math.sin(a)),(X+q*w*.47,Y+R*.40*math.cos(a),Z+R*.40*math.sin(a)),R*.055,'black',10)
        cyl(g,(X+q*w*.6,Y,Z),(X+q*w*.72,Y,Z),R*.12,'metal',6)
def link(g,p,q,r,id,n=12): cyl(g,p,q,r,id,n)
def main(s,q):
    g='M'+s; P_=Vector((q*MP[0],*MP[1:])); W_=Vector((q*MW[0],*MW[1:])); sx=q*1.255; k=Vector((sx,MP[1],-.62))
    link(g+'Leg',(q*1.18,P_.y,P_.z),(q*1.36,P_.y,P_.z),.055,'steel',18); link(g+'Leg',(sx,P_.y,P_.z),k,.058,'gearw',20); link(g+'Leg',k+Vector((0,0,.10)),k-Vector((0,0,.02)),.070,'steel',20); link(g+'Leg',(sx,P_.y+.26,.02),(sx,P_.y+.03,-.38),.024,'gearw',12); link(g+'Leg',(sx,P_.y+.14,-.175),(sx,P_.y+.015,-.42),.032,'steel',12)
    link(g+'Leg',(sx+q*.05,P_.y-.045,-.02),(sx+q*.05,P_.y-.045,-.58),.010,'orange',6); link(g+'Leg',(sx-q*.03,P_.y-.055,-.02),(sx-q*.03,P_.y-.055,-.58),.010,'black',6); [box(g+'Leg',(sx,P_.y-.05,z),(.15,.03,.03),'steel',.005) for z in(-.16,-.40)]; box(g+'Leg',(sx,P_.y+.075,-.30),(.09,.02,.13),'yellow',.004)
    # sliding part: chrome, scissor, trailing arm, brake
    link(g+'Axle',(sx,P_.y,-.50),(sx,P_.y,-.86),.042,'chrome',18); link(g+'Axle',(sx,P_.y,-.84),(sx,P_.y,-1.08),.056,'steel',18); link(g+'Axle',(sx,W_.y,W_.z),(W_.x-q*.02,W_.y,W_.z),.040,'steel',16); lathe(g+'Axle',[(-.018,0),(-.018,.15),(.018,.15),(.018,0)],'brake',24,at=(W_.x-q*.085,W_.y,W_.z),flip=True)
    a,b,c=Vector((sx,P_.y-.06,-.63)),Vector((sx,P_.y-.20,-.76)),Vector((sx,P_.y-.05,-.90)); [link(g+'Axle',tuple(b+Vector((d,0,0))),tuple(c+Vector((d*.5,0,0))),.014,'steel',8) for d in(.035,-.035)]; [link(g+'Leg',tuple(a+Vector((d*.5,0,0))),tuple(b+Vector((d,0,0))),.014,'steel',8) for d in(.035,-.035)]; link(g+'Leg',(b.x-.05,b.y,b.z),(b.x+.05,b.y,b.z),.016,'metal',10); wheel(g+'Tyre',tuple(W_),MR,.098)
main('R',1); main('L',-1)
P_,W_=Vector(NP),Vector(NW); link('NLeg',(-.11,P_.y,P_.z),(.11,P_.y,P_.z),.042,'steel',16); link('NLeg',tuple(P_),(0,P_.y,-.66),.046,'gearw',18); link('NLeg',(0,P_.y,-.60),(0,P_.y,-.70),.058,'steel',18); link('NLeg',(0,P_.y+.26,-.09),(0,P_.y+.03,-.42),.020,'gearw',12); link('NLeg',(.045,P_.y-.035,-.12),(.045,P_.y-.035,-.64),.008,'orange',6); box('NLeg',(0,P_.y+.05,-.52),(.15,.05,.09),'steel',.01); cyl('LampF',(0,P_.y+.072,-.52),(0,P_.y+.080,-.52),.038,'lamp',16); lathe('NLeg',[(.03,.045),(.085,.045),(.085,.038),(.075,.036)],'chrome',18,axis='Y',at=(0,P_.y,-.52),flip=True)
link('NAxle',(0,P_.y,-.56),(0,P_.y,-.86),.034,'chrome',16); box('NAxle',(0,P_.y,-.89),(.19,.08,.07),'steel',.014); [box('NAxle',(s*.082,P_.y,-1.02),(.024,.06,.30),'steel',.008) for s in(1,-1)]; link('NAxle',(-.095,W_.y,W_.z),(.095,W_.y,W_.z),.022,'metal',12); wheel('NTyre',tuple(W_),NR,.058)
# ================= tanker port: ramp that sinks at the back, socket behind it
py=PORT[1]; tz=lambda y:top(0,y); hw,hl=PHW-.004,PHL-.004
def pbox(y0,y1,d0,d1,x0,x1,id): loft('Port',[[(x0,y,tz(y)-d1),(x1,y,tz(y)-d1),(x1,y,tz(y)-d0),(x0,y,tz(y)-d0)] for y in(y0,y1)],id,cap0=True,cap1=True)
[pbox(py-hl,py+hl,-.004,.17,s*hw-.012,s*hw+.012,'portrim') for s in(1,-1)]; pbox(py-hl,py-hl+.03,-.004,.17,-hw,hw,'portrim'); pbox(py-hl,py+hl,.17,.19,-hw,hw,'portin'); pbox(py-hl+.03,py-.20,.05,.17,-hw+.012,hw-.012,'portin')
a=Vector((0,py-.255,tz(py-.255)-.05)); cyl('Port',tuple(a+Vector((0,0,-.05))),tuple(a+Vector((0,.012,.020))),.085,'yellow',28); cyl('Port',tuple(a),tuple(a+Vector((0,.014,.026))),.062,'black',24)
[pbox(py-.16,py+hl-.05,.06,.075,s*(hw-.030)-.010,s*(hw-.030)+.010,'lamp') for s in(1,-1)]
yd0,yd1=py-.185,py+hl-.006; x=hw-.016; loft('PortDoor',[[(-x,y,tz(y)-.020),(x,y,tz(y)-.020),(x,y,tz(y)+.001),(-x,y,tz(y)+.001)] for y in(yd0,yd1)],'portdoor',cap0=True,cap1=True)
yd0-=.004; loft('PortLid',[[(-x,y,tz(y)-.018),(x,y,tz(y)-.018),(x,y,tz(y)+.001),(-x,y,tz(y)+.001)] for y in(py-hl+.034,yd0)],'body',cap0=True,cap1=True)
# ================= bake layout
AW={'Wing':(5,0,0),'Elevon':(5,-3,0),'Aileron':(5,-3,0),'Fin':(0,0,5),'Blade':(0,-5,5),'Canopy':(0,0,4),'CanGlass':(0,0,6),'EjSeat':(0,0,14),'Port':(-7,-6,0),'PortDoor':(-7,-8,0),'PortLid':(-7,-10,0)}
for i,g in enumerate(k for k in OBJ if k[:2] in('ML','MR','ND','NL','NA','NT','do','La') or k=='FuelDoor'): AW[g]=(-14-3*(i%5),10-5*(i//5),0)
AW['LadderDoor']=(0,0,9)
for i,g in enumerate(('Mast1','Mast2','Mast3','Foot0','Foot1','Foot2','Foot3')): AW[g]=(8+1.2*i,8,0)
if QUICK:
    for g,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]
        if len(l)>1: bpy.ops.object.join()
        l[0].name=g
    print('KITQ',{g:sum(len(p.vertices)-2 for p in l[0].data.polygons) for g,l in OBJ.items()}); bpy.ops.wm.save_as_mainfile(filepath=H+'/quick.blend')
else:
    import json; json.dump(AW,open(H+'/away.json','w')); AW.update({'NoseLid':(0,0,7),'Radar':(0,6,9),'RailBeam':(12,0,0),'RailLug':(12,3,0),'RailPost':(12,6,0)}); finish('shard1',4096,H,samples=10,ao=.4,soft=2,bevel=.007,away=AW,island=.002,scale={'Radar':1.5,'RailBeam':1.3,'RailLug':1.3,'NLeg':1.5,'NAxle':1.5,'NTyre':1.4,'MRLeg':1.3,'MLLeg':1.3,'Port':1.6,'PortDoor':1.6,'Canopy':1.2,**{g:1.6 for g in('Mast1','Mast2','Mast3','Foot0','Foot1','Foot2','Foot3','LadderDoor')}})
