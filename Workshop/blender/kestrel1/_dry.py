"""Writes the Kestrel as one .mu file, and its cockpit. args: -- outdir ext|iva"""
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); W=sys.argv[sys.argv.index('--')+2]
src=open(H+'/../truck/export.py',encoding='utf-8-sig').read(); src=src[:src.index('# ---------------- truck body')].replace("json.load(open(H+'/dims.json'))","{}").replace("json.load(open(H+'/cabin.json'))","{}").replace("tx=='Cabin'","tx=='FtrCab'"); exec(src)
_M=M; sys.path[:0]=[H,H+'/..']; from shape import *; M=_M; import bmesh; from mathutils import Quaternion
def _tri(o):
    b=bmesh.new(); b.from_mesh(o.data); bmesh.ops.triangulate(b,faces=b.faces); b.to_mesh(o.data); b.free(); o.data.uv_layers or o.data.uv_layers.new()
L=open(H+'/../airlifter/export.py',encoding='utf-8-sig').read(); exec(L[L.index('def add(m,g'):L.index('pts=lambda')])
def flip(n): me=_M(n).copy(); me.transform(Matrix.Diagonal((-1,1,1,1))); me.flip_normals(); return me
def M(n): return flip(n[:-2]) if n.endswith('_L') else _M(n)
pts=lambda g:[tuple(v.co) for v in M(g).vertices]; ee=lambda u:(lambda u:u*u*(3-2*u))(min(1,max(0,u))); mx=lambda p,q:(q*p[0],p[1],p[2])
if W=='ext':
    TX='Kestrel'; bpy.ops.wm.open_mainfile(filepath=H+'/quick.blend'); [(setattr(o,'location',(0,0,0)),o.type=='MESH' and _tri(o)) for o in bpy.data.objects]; f=FB=PART(ORG); m=begin('Kestrel')
    for g in('Nose','Canopy','Body','Tail','Port'): add(m,g,f)
    def swing(g,T,t0,t1,n=16):
        a,b,d=HINGE[g]; k=(Vector(f(b))-Vector(f(a))).normalized(); K=[(T*i/n,-math.radians(d)/2*ee((i/n-t0)/(t1-t0))) for i in range(n+1)]
        return [(g,'m_LocalRotation.'+c,[(t,v*math.sin(h)) for t,h in K]) for c,v in zip('xyz',k)]+[(g,'m_LocalRotation.w',[(t,math.cos(h)) for t,h in K])]
    # weapons bay doors swing on their outer edges
    Kd=[(i/12,ee(i/12)*math.radians(97)/2) for i in range(13)]; cv=[]
    for g,q in(('doorR',1),('doorL',-1)): cv+=[(g,'m_LocalRotation.y',[(1.2*t,-q*math.sin(a)) for t,a in Kd]),(g,'m_LocalRotation.w',[(1.2*t,math.cos(a)) for t,a in Kd])]
    m.node('bays'); clip(m,'BayDoors',cv)
    for g,q in(('doorR',1),('doorL',-1)): p=f((q*BX*S,0,belly(BX*S,-1.5))); add(m,g,f,0,p,p)
    m.end()
    # tanker port
    m.node('portAnim'); clip(m,'PortDoor',swing('PortLid',1.6,0,.55)+swing('PortDoor',1.6,.35,1))
    for g in('PortLid','PortDoor'): p=f(HINGE[g][0]); add(m,g,f,0,p,p)
    m.end(); ry=PORT[1]-.225; m.node('ProbeTransform',f((0,ry,PTOP(ry)+.05)),look((0,-.35,.94),(0,1,0))); m.I(27); m.B(1); m.F(.10,.30); m.I(2); m.F(0,0,0); m.end()
    # colliders
    sec=lambda y,us,t:[(q*x*S,y*S,z*S) for u in us for x,z in(section(t,y,u),) for q in(1,-1)]; al=(0,.3,.6,1,2,3); zr=BZ*S
    for a,b in((2.6,4.2),(4.2,5.8),(5.8,7.95)): cvx(m,'col',[p for y in(a,b) for p in sec(y,al,FORE)],f,0,8)
    cvx(m,'col_can',pts('Canopy'),f,0,16); cvx(m,'col_top',[p for y in(2.6,.52) for p in sec(y,al,FORE)],f,0,8); cvx(m,'col_front',[p for y in(2.6,.52) for p in sec(y,(.8,1,2),WIDE)]+[(q*.5,y*S,zr+.05) for q in(1,-1) for y in(2.6,.52)],f,0,8)
    cvx(m,'col_roof',[p for y in(.55,-2,JT) for p in sec(y,(0,.3,.6,1),WIDE)]+[(q*1.2,y*S,zr+.07) for q in(1,-1) for y in(.55,JT)],f,0,8)
    for q in(1,-1): cvx(m,'col_side',[(q*a,y,z) for y in(BY0*S,BY1*S) for a,z in((BX*S+.01,zr),(BX*S+.01,-.47),(.86,-.44),(1.25,zr))],f,0,0); cvx(m,'col_boom',[(q*x*S,y*S,z*S) for x,y,z in((1.2,-4.5,.1),(1.6,-4.5,0),(1.2,-4.5,-.22),(1.32,-6.7,.07),(1.48,-6.7,0),(1.32,-6.7,-.1))],f,0,0)
    cvx(m,'col_tail',[p for y in(JT,-5.2,-5.9) for p in sec(y,al,WIDE)],f,0,8)
    q=look((1,0,0),(0,0,-1)); m.caps('airlock',f((-.95,2.75,.35)),q,.30,.8,'Airlock'); m.caps('ladder',f((-.80,2.75,-.45)),q,.28,2.0,'Ladder')
    d=look((0,1,0),(0,0,-1)); r=look((0,-1,0),(0,0,-1)); m.node('Intake',f((0,2.6,0)),d); m.end()
    # engines: the pair of nozzles is split so each one swivels on its own
    for s,sd in((1,'R'),(-1,'L')):
        bm=bmesh.new(); bm.from_mesh(_M('Nozzle')); bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.x*s<0],context='VERTS'); n1=bpy.data.meshes.new('Noz'+sd); bm.to_mesh(n1); bm.free(); n1.set_sharp_from_angle(angle=math.radians(25)); o=bpy.data.objects.new('Noz'+sd,n1); bpy.context.collection.objects.link(o)
        OE=(s*.60*S,-5.55*S,0); p=f(OE); add(m,'Noz'+sd,f); bx(m,'col_noz',OE[0]-.36,OE[0]+.36,-6.7*S,-5.6*S,-.24,.24,f); m.node('Gimbal',(p[0],p[1]-.85,p[2])); m.node('thrustTransform',(0,-.1,0),r); m.end(); m.end(); m.node('smokePoint',(p[0],p[1]-.75,p[2]),r); m.end()
        m.node('cmTransform',f((s*.95,-3.9,-.42)),look((s*.35,-.55,.75),(0,1,0))); m.end()
    # wings, tail: left side mirrored; every moving part sits in a hinge node whose x runs outwards (the slat's inwards, so it droops)
    def flap(node,g,p0,p1):
        a,b=Vector(f(p0)),Vector(f(p1)); X=(b-a).normalized(); Y=Vector((0,1,0)); Y=(Y-X*Y.dot(X)).normalized(); Z=X.cross(Y); q=Matrix((X,Y,Z)).transposed().to_quaternion(); loc=lambda v:tuple((Vector(f(v))-a).dot(k) for k in(X,Y,Z)); m.node(node+'Hinge',tuple(a),(q.x,q.y,q.z,q.w)); m.node(node); m.n+=m.mesh(M(g),loc); m.end(); m.end()
    wp=lambda s,c:on(WP,WA,s,c,None,DIH); fp=lambda s,c:on(FP,FA,s,c,CANT); so=(S*SA_[0],-5.25*S,S*SA_[2])
    for q,sd,sf in((1,'R',''),(-1,'L','_L')):
        for g in('Wing','Fin'): m.node(g+sd); m.n+=m.mesh(M(g+sf),f); m.end(); cvx(m,'col_'+g+sd,pts(g+sf),f,0,14)
        for g,a,b in(('Flap',wp(.56,.765),wp(1.99,.765)),('Aileron',wp(2.01,.765),wp(3.34,.765)),('Slat',wp(3.74,.10),wp(.36,.10)),('Rudder',fp(.13,.71),fp(1.84,.71)),('Stab',so,(so[0]+1,so[1],so[2]))): flap(g+sd,g+sf,mx(a,q),mx(b,q))
        cvx(m,'col_Stab'+sd,pts('Stab'+sf),f,0,14)
    # sensor window under the nose: camera and housing side by side
    m.node('eotsBase',f(EOTS),d); m.node('camTransform'); m.end(); m.node('eyeHolderTransform'); m.end(); m.end()
    # bay rails
    m.node('railDrive'); clip(m,'RailsOut',[('drv','m_LocalPosition.z',[(1.7*i/10,i/10) for i in range(11)])]); m.node('drv'); m.end(); m.end(); m.node('railCarrier'); c=f((*RAILS[0],zr))
    for i,(x,y) in enumerate(RAILS):
        for g in('RailBeam','RailLug','RailPost'): m.node(g+str(i+1),(c[0]+x-RAILS[0][0],c[1],c[2])); m.n+=m.mesh(M(g),f,0,c); m.end()
    m.end()
    def gear(g,P,W_,R,doors,lamp=False):
        P=Vector(P); W_=Vector(W_); f=lambda v:(v[0]-W_.x,v[2]-GZ,v[1]-W_.y); p=f(P); g2=lambda v:tuple(a-b for a,b in zip(f(v),p)); m.node('Gear'+g,FB((W_.x,W_.y,GZ)),look((0,1,0),(0,0,-1))); m.node('gearAnim'+g)
        fold=[(i/24,-math.radians(90)/2*(1-ee((i/24-.22)/.78))) for i in range(25)]; dr=[(i/24,math.radians(95)/2*ee((i/24)/.25)) for i in range(25)]
        cv=[('move','m_LocalRotation.x',[(2.5*t,math.sin(a)) for t,a in fold]),('move','m_LocalRotation.w',[(2.5*t,math.cos(a)) for t,a in fold])]
        for d_,s_,_ in doors: cv+=[(d_,'m_LocalRotation.z',[(2.5*t,s_*math.sin(a)) for t,a in dr]),(d_,'m_LocalRotation.w',[(2.5*t,math.cos(a)) for t,a in dr])]
        clip(m,'GearMove'+g,cv)
        for d_,s_,x in doors: h=f((x,P.y+.6,belly(x,P.y+.6))); m.node(d_,h); m.n+=m.mesh(M(d_),f,0,h); m.end()
        m.node('move',p); m.node('deployTgt'+g,g2(W_)); m.end(); m.node(g+'Leg'); m.n+=m.mesh(M(g+'Leg'),g2); m.end()
        if lamp: m.node('LampF'); m.n+=m.mesh(M('LampF'),g2,1); m.end(); m.light('headlight',g2((0,P.y+.12,-.62)),(0,0,0,1),1.8,120,(1,.96,.86,1),46)
        w0=f(W_); fw=lambda v:tuple(a-b for a,b in zip(f(v),w0)); m.node('suspensionPivot'+g,g2(W_)); m.node('SteeringPivot'+g); m.node(g+'Axle'); m.n+=m.mesh(M(g+'Axle'),fw); m.end(); m.node('WheelPivot'+g); m.node('tyre'); m.n+=m.mesh(M(g+'Tyre'),fw); m.end(); m.end(); m.end(); m.end(); m.end(); m.end()
        m.node(g+'Well'); m.n+=m.mesh(M(g+'Well'),f); m.end()
        m.boxc('legCollider'+g,(P.x,P.y,-.55),(.16,.16,.16),f,26); m.node('WheelCollider'+g,f(W_),layer=27); m.I(29); m.F(20,R,0,0,0,0,3,.5,.05,.4,1,.8,.5,1,.2,1,.5,.75,1); m.end(); m.end()
    neg=lambda p:(-p[0],*p[1:]); gear('MR',MP,MW,MR,[('MRDoor',1,1.03)]); gear('ML',neg(MP),neg(MW),MR,[('MLDoor',-1,-1.03)]); gear('N',NP,NW,NR,[('NDoorR',1,.18),('NDoorL',-1,-.18)],True)
    m.mats(TX,1); m.save('Kestrel'); json.dump(dict(body=ORG),open(H+'/origins.json','w')); print('EXPORT ok')
if W=='iva':
    J=json.load(open(H+'/../fighter/cockpit.json')); bpy.ops.wm.open_mainfile(filepath=H+'/../fighter/cockpit.blend'); f=lambda v:(-v[0],v[2],-(v[1]-ORG[1])); m=begin('KesIVA',20)
    for g in('Shell','Trim','seatP'): m.node(g,layer=20); m.n+=m.mesh(M(g),f); m.end()
    m.node('SeatP',f(SEAT),look((0,0,-1),(0,1,0)),layer=16); m.end()
    for g,(c,q) in J['place'].items():
        if g in('stick','throttle'): p=f(c); m.node(g,p,layer=20); m.n+=m.mesh(M(g),f,0,p); m.end(); continue
        R=Quaternion(q).to_matrix(); d=lambda v:Vector((-v[0],v[2],-v[1])); fw,up=d(R.col[2]),d(R.col[1]); piv=Vector(f(c)); r=up.cross(fw); B=(r,up,fw); loc=lambda v,B=B,piv=piv:tuple((Vector(f(v))-piv).dot(k) for k in B)
        m.node(g,tuple(piv),look(fw,up),layer=20); m.n+=m.mesh(M(g),loc); m.I(28); m.B(0); m.F(.085,.052,.03); m.F(0,0,0); m.end()
    m.light('cabinLight',f((0,3.0,.60)),(0,0,0,1),.8,1.6,(1,.95,.86,1),0); m.mats('FtrCab',0); m.save('KesIVA'); print('IVA ok')
