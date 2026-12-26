"""Writes the Shard as one .mu file. args: -- outdir"""
import sys,os; H=os.path.dirname(os.path.abspath(__file__))
src=open(H+'/../truck/export.py',encoding='utf-8-sig').read(); src=src[:src.index('# ---------------- truck body')].replace("json.load(open(H+'/dims.json'))","{}").replace("json.load(open(H+'/cabin.json'))","{}").replace("tx=='Cabin'","tx=='ShardCab'"); exec(src)
_M=M; sys.path[:0]=[H,H+'/..']; import shape as S_; from shape import *; M=_M; import bmesh; from mathutils import Quaternion
def _tri(o):
    b=bmesh.new(); b.from_mesh(o.data); bmesh.ops.triangulate(b,faces=b.faces); b.to_mesh(o.data); b.free(); o.data.uv_layers or o.data.uv_layers.new()
L_=open(H+'/../airlifter/export.py',encoding='utf-8-sig').read(); exec(L_[L_.index('def add(m,g'):L_.index('pts=lambda')])
TX='ShardJet'; bpy.ops.wm.open_mainfile(filepath=H+'/quick.blend'); [(setattr(o,'location',(0,0,0)),o.type=='MESH' and _tri(o)) for o in bpy.data.objects]; OR=dict(body=ORG); ee=lambda u:(lambda u:u*u*(3-2*u))(min(1,max(0,u)))
def swing(g,f,T,t0=0,t1=1,n=16):
    """curves that turn g round its own hinge; the frame flips handedness, so the angle changes sign"""
    a,b,d=HINGE[g]; k=(Vector(f(b))-Vector(f(a))).normalized(); K=[(T*i/n,-math.radians(d)/2*ee((i/n-t0)/(t1-t0))) for i in range(n+1)]
    return [(g,'m_LocalRotation.'+c,[(t,v*math.sin(h)) for t,h in K]) for c,v in zip('xyz',k)]+[(g,'m_LocalRotation.w',[(t,math.cos(h)) for t,h in K])]
def leaf(m,g,f): p=f(HINGE[g][0]); add(m,g,f,0,p,p)
def group(m,node,name,parts,f,T,when=None): m.node(node); clip(m,name,sum((swing(g,f,T,*(when or{}).get(g,(0,1))) for g in parts),[])); [leaf(m,g,f) for g in parts]; m.end()
f=FB=PART(ORG); m=begin('ShardJet'); add(m,'Body',f); add(m,'Radar',f)
def flip(n): me=_M(n).copy(); me.transform(Matrix.Diagonal((-1,1,1,1))); me.flip_normals(); return me
def M(n): return flip(n[:-2]) if n.endswith('_L') else _M(n)
group(m,'noseAnim','NoseLid',('NoseLid',),f,1.6)
group(m,'bays','BayDoors',('doorOR','doorIR','doorOL','doorIL'),f,1.2); m.node('canopyAnim'); clip(m,'Canopy',swing('Canopy',f,3.0)); p_=f(HINGE['Canopy'][0]); m.node('Canopy',p_); m.n+=m.mesh(M('Canopy'),f,0,p_); m.node('CanGlass'); m.n+=m.mesh(M('CanGlass'),f,0,p_); m.end(); m.end(); m.end()
sx=(SEAT[0],SEAT[1],SEAT[2]); m.node('EjSeat',f(sx)); m.n+=m.mesh(M('EjSeat'),f,0,f(sx)); m.end()
# the ladder: door, then a mast that swings down and slides out, with steps that fold off it
TL=3.4; full=lambda g:(full(PAR[g])+'/' if g in PAR else '')+g; cv=[]
for g in LWHEN:
    if g in SLIDE: a_,b_=LWHEN[g]; cv.append((full(g),'m_LocalPosition.y',[(TL*i/20,SLIDE[g]*ee((i/20-a_)/(b_-a_))) for i in range(21)]))
    else: cv+=[(full(g),pr,K) for _,pr,K in swing(g,f,TL,*LWHEN[g],24)]
m.node('stepsAnim'); clip(m,'Steps',cv); leaf(m,'LadderDoor',f)
def nest(g,par):
    p=f(HINGE[g][0]) if g in HINGE else par; m.node(g,tuple(a-b for a,b in zip(p,par))); m.n+=m.mesh(M(g),f,0,p); [nest(k,p) for k in PAR if PAR[k]==g]; m.end()
nest('Mast1',(0,0,0)); m.end(); group(m,'fuelAnim','FuelDoor',('FuelDoor',),f,1.0)
both=lambda P:[(s*x,y,fn(x,y)) for s in(1,-1) for x,y in P for fn in(top,bot)]
cvx(m,'col_nose',[(0,6.2,0)]+both([(0,5),(.5,5),(0,4.05),(.93,4.05),(1.5,2.74),(.62,2.85),(0,2.80)]),f,0,8)
cvx(m,'col_can',[v for p in(W,C1,CB,P,D) for v in(p,(-p[0],p[1],p[2]))],f,0,8)
cvx(m,'col_mid',[(s*x,y,top(x,y)) for s in(1,-1) for x,y in((.62,2.7),(1.2,1.05),(1.2,-1.0),(.2,-1.0),(.2,.5))]+[(s*x,y,BZ+.05) for s in(1,-1) for x in(0,1.0) for y in(2.7,-1.0)],f,0,8)
cvx(m,'col_keel',[(s*.03,y,z) for s in(1,-1) for y in(2.7,-1.0) for z in(BZ,-.47)],f,0,0)
cvx(m,'col_tail',both([(0,-1.12),(1.2,-1.12),(2.15,-1.12),(2.15,-2.9),(1.7,-2.72),(.8,-3.3),(0,-3.7)]),f,0,8)
for s in(1,-1): cvx(m,'col_side',[(s*x,y,fn(x,y)) for x,y in((1.60,2.45),(1.60,1.2),(1.60,-1.0),(2.15,1.22),(2.15,-1.0)) for fn in(top,bot)],f,0,8); cvx(m,'col_hip',[(s*x,y,z) for x,y in((1.0,2.6),(1.55,2.5),(1.0,.70),(1.55,.70)) for z in(top(x,y),bot(x,y))],f,0,8)
q=look((1,0,0),(0,0,-1)); m.caps('airlock',f((-1.66,3.06,GND+.52)),q,.42,1.0,'Airlock')
d=look((0,1,0),(0,0,-1)); r=look((0,-1,0),(0,0,-1)); m.node('Intake',f((0,2,.4)),d); m.end()
for s in(1,-1):
    x=1.16; y=te(x); m.node('thrustTransform',f((s*x,y+.10,top(x,y+.10)+.02)),r); m.end(); m.node('smokePoint',f((s*x,y+.05,top(x,y+.05)+.04)),r); m.end()
    m.node('cmTransform',f((s*1.0,-2.6,bot(1.0,-2.6)-.04)),look((s*.35,-.55,.75),(0,1,0))); m.end()
m.node('GroundFuelPort',f((1.21,2.31,-.27)),look((1,0,0),(0,0,-1))); m.end()
# wings and fins: the left ones are the right ones mirrored; every hinge line runs from the body outwards
md=lambda x,y:(top(x,y)+bot(x,y))/2; hp=lambda x:(x,te(x)+EC(x)-.03,md(x,te(x)+EC(x)-.03)); mx=lambda p,q:(q*p[0],p[1],p[2])
def flap(node,g,p0,p1):
    a,b=Vector(f(p0)),Vector(f(p1)); X=(b-a).normalized(); Y=Vector((0,1,0)); Y=(Y-X*Y.dot(X)).normalized(); Z=X.cross(Y); q=Matrix((X,Y,Z)).transposed().to_quaternion(); loc=lambda v:tuple((Vector(f(v))-a).dot(k) for k in(X,Y,Z)); m.node(node+'Hinge',tuple(a),(q.x,q.y,q.z,q.w)); m.node(node); m.n+=m.mesh(M(g),loc); m.end(); m.end()
WC=[(x,y,fn(x,y)) for x in(XJ+.01,3.2,4.15) for y in(S_.le(x)-.02,S_.le(x)-.6,te(x)+.9,te(x)+.03) if te(x)<y<S_.le(x) for fn in(top,bot)]+[T1,T2]; FC=[fin(h,k,n*.05) for h in(.05,1.8) for k,n in((0,0),(.42,1),(1,0),(.42,-1))]
for q,sd,sf in((1,'R',''),(-1,'L','_L')):
    m.node('Wing'+sd); m.n+=m.mesh(M('Wing'+sf),f); m.end(); m.node('Fin'+sd); m.n+=m.mesh(M('Fin'+sf),f); m.end()
    for (a,b),g in zip(EL,('Elevon','Aileron')): flap(g+sd,g+sf,mx(hp(a),q),mx(hp(b),q))
    flap('Blade'+sd,'Blade'+sf,mx(fin(FS,.42),q),mx(fin(1.78,.42),q)); cvx(m,'col_wing'+sd,[mx(p,q) for p in WC],f,0,6); cvx(m,'col_fin'+sd,[mx(p,q) for p in FC],f,0,0)
# tanker port
py=PORT[1]; add(m,'Port',f); group(m,'portAnim','PortDoor',('PortLid','PortDoor'),f,1.6,dict(PortLid=(0,.55),PortDoor=(.35,1)))
ry=py-.255; m.node('ProbeTransform',f((0,ry,top(0,ry)+.05)),look((0,-.35,.94),(0,1,0))); m.I(27); m.B(1); m.F(.10,.30); m.I(2); m.F(0,0,0); m.end()
# sensor window: the camera and its housing hang side by side, looking ahead
m.node('eotsBase',f(EOTS),look((0,1,0),(0,0,-1))); m.node('camTransform'); m.end(); m.node('eyeHolderTransform'); m.end(); m.end()
# bay rails: a dummy that BDArmory's animation moves, and the carrier with four rails that follows it
m.node('railDrive'); clip(m,'RailsOut',[('drv','m_LocalPosition.z',[(1.7*i/10,i/10) for i in range(11)])]); m.node('drv'); m.end(); m.end(); m.node('railCarrier')
for i,(x,y) in enumerate(RAILS):
    d=f((x-RAILS[0][0]+ORG[0],y-RAILS[0][1]+ORG[1],ORG[2])); c=f((RAILS[0][0],RAILS[0][1],.075))
    for g in('RailBeam','RailLug','RailPost'): m.node(g+str(i+1),tuple(a+b for a,b in zip(c,d))); m.n+=m.mesh(M(g),f,0,c); m.end()
m.end()
def gear(name,g,P_,W_,R,doors,deg,lamp=False):
    P_=Vector(P_); W_=Vector(W_); f=lambda v:(v[0]-W_.x,v[2]-GZ,v[1]-W_.y); p=f(P_); g2=lambda v:tuple(a-b for a,b in zip(f(v),p)); m.node(name,FB((W_.x,W_.y,GZ)),look((0,1,0),(0,0,-1))); m.node('gearAnim'+g); T=3.0
    fold=[(i/24,-math.radians(deg)/2*(1-ee((i/24-.24)/.76))) for i in range(25)]; cv=[('move','m_LocalRotation.x',[(T*t,math.sin(a)) for t,a in fold]),('move','m_LocalRotation.w',[(T*t,math.cos(a)) for t,a in fold])]
    for d_ in doors: cv+=swing(d_,f,T,0,.26,24)
    clip(m,'GearMove'+g,cv); [leaf(m,d_,f) for d_ in doors]
    m.node('move',p); m.node('deployTgt'+g,g2(W_)); m.end(); m.node(g+'Leg'); m.n+=m.mesh(M(g+'Leg'),g2); m.end()
    if lamp: m.node('LampF'); m.n+=m.mesh(M('LampF'),g2,1); m.end(); m.light('headlight',g2((0,P_.y+.12,-.52)),(0,0,0,1),2.0,160,(1,.96,.86,1),46)
    w0=f(W_); fw=lambda v:tuple(a-b for a,b in zip(f(v),w0)); m.node('suspensionPivot'+g,g2(W_)); m.node('SteeringPivot'+g); m.node(g+'Axle'); m.n+=m.mesh(M(g+'Axle'),fw); m.end(); m.node('WheelPivot'+g); m.node('tyre'); m.n+=m.mesh(M(g+'Tyre'),fw); m.end(); m.end(); m.end(); m.end(); m.end(); m.end()
    m.boxc('legCollider'+g,(P_.x,P_.y,-.55),(.14,.14,.2),f,26); m.node('WheelCollider'+g,f(W_),layer=27); m.I(29); m.F(20,R,0,0,0,0,3,.5,.05,.4,1,.8,.5,1,.2,1,.5,.75,1); m.end(); m.end()
neg=lambda p:(-p[0],*p[1:]); gear('ShardGearR','MR',MP,MW,MR,['MRDoor'],MF); gear('ShardGearL','ML',neg(MP),neg(MW),MR,['MLDoor'],MF); gear('ShardGearN','N',NP,NW,NR,['NDoorR','NDoorL'],NF,True)
m.mats(TX,1); m.save('ShardJet'); json.dump(OR,open(H+'/origins.json','w')); print('EXPORT ok')
