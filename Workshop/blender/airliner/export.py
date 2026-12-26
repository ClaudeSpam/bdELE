"""Writes the Meridian's .mu files. args: outdir group(body|bits|iva)"""
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); W=sys.argv[sys.argv.index('--')+2]
src=open(H+'/../truck/export.py').read(); src=src[:src.index('# ---------------- truck body')].replace("json.load(open(H+'/dims.json'))","{}").replace("H+'/cabin.json'","H+'/interior.json'"); exec(src)
sys.path.insert(0,H); from shape import *; import bmesh
_s=open(H+'/../airlifter/export.py').read(); exec(_s[_s.index('def add('):_s.index("if W=='hold':")])
def look_(f,u): return look(f,u)
class Mu2(Mu):
    def mats(s,*L):
        """L: (material name, texture set, glows: 0 none, 1 lamp driven by code, 2 always)"""
        T=[]; 
        for n,t,e in L:
            for q in(t+'.png',t+'_NRM.png')+((t+'_GLOW.png',) if e else ()): q in T or T.append(q)
        s.I(10,len(L))
        for n,t,e in L:
            s.S(n); s.S('KSP/Emissive/Bumped Specular' if e else 'KSP/Bumped Specular'); s.I(7 if e else 5); s.S('_MainTex'); s.I(4,T.index(t+'.png')); s.F(1,1,0,0); s.S('_BumpMap'); s.I(4,T.index(t+'_NRM.png')); s.F(1,1,0,0); s.S('_Color'); s.I(0); s.F(1,1,1,1); s.S('_SpecColor'); s.I(0); s.F(.4,.4,.41,1); s.S('_Shininess'); s.I(3); s.F(.25)
            if e: s.S('_Emissive'); s.I(4,T.index(t+'_GLOW.png')); s.F(1,1,0,0); s.S('_EmissiveColor'); s.I(0); s.F(*((1,1,1,1) if e==2 else (0,0,0,1)))
        s.I(12,len(T)); [(s.S(q),s.I(1 if q.endswith('_NRM.png') else 0)) for q in T]
def hinge(m,g,p0,p1,f,mat=0,limit=None):
    """As the shared one, but the slanted axis sits on a mount: KSP turns spoilers about their parent's x, so the moving node itself must start unturned."""
    a,b=Vector(f(p0)),Vector(f(p1)); X=(b-a).normalized(); X=X if X.x>0 else -X; Zp=Vector((0,0,1)); Zp=(Zp-X*Zp.dot(X)).normalized(); Y=Zp.cross(X); q=Matrix((X,Y,Zp)).transposed().to_quaternion(); piv=a
    loc=lambda v:tuple((Vector(f(v))-piv).dot(k) for k in(X,Y,Zp)); m.node(g+'Mount',tuple(a),(q.x,q.y,q.z,q.w)); m.node(g,(0,0,0),(0,0,0,1)); m.n+=m.mesh(M(g),loc,mat); m.end(); m.end()
def begin(name,layer=0): m=Mu2(name); m.begin(name,root=True,layer=layer); m.n=0; return m
def ring(y,n=18,k=1.0,lo=0,hi=360): return [tuple(O(y,lo+(hi-lo)*i/n)) for i in range(n+1)]
def swing(name,path,ax_,deg,T=2.5,n=16,ease=True):
    e=(lambda u:u*u*(3-2*u)) if ease else (lambda u:u); K=[(T*i/n,math.radians(deg)*e(i/n)) for i in range(n+1)]; return [(path,f'm_LocalRotation.{ax_}',[(t,math.sin(a/2)) for t,a in K]),(path,'m_LocalRotation.w',[(t,math.cos(a/2)) for t,a in K])]
def framed(m,g,o,X,f,mat=0,close=True,name=None,child=False):
    """node at blender point o whose local x is the blender direction X; the rest pose shows the mesh unmoved"""
    a=Vector(f(o)); b=Vector(f(tuple(p+q for p,q in zip(o,X)))); X=(b-a).normalized(); Z=Vector((0,0,1)); Z=(Z-X*Z.dot(X)).normalized(); Y=Z.cross(X); q=Matrix((X,Y,Z)).transposed().to_quaternion()
    loc=lambda v:tuple((Vector(f(v))-a).dot(k) for k in(X,Y,Z)); m.node('doorMount' if child else name or g,tuple(a),(q.x,q.y,q.z,q.w)); child and m.node(g); m.n+=m.mesh(M(g),loc,mat); close and m.end(); return loc
B0=('MerBody','MerBodyAir',0); BL_=('MerLamp','MerBodyAir',1); T0=('MerBits','MerBitsCiv',0); TL=('MerBitsLamp','MerBitsCiv',1); H0=('MerHold','MerHold',2)
def load(*fs):
    """body and hold pieces come from separate files"""
    bpy.ops.wm.open_mainfile(filepath=f'{H}/{fs[0]}.blend')
    for q in fs[1:]:
        with bpy.data.libraries.load(f'{H}/{q}.blend') as(a,b): b.objects=list(a.objects)
def hullseg(m,a,b,f,name='col_body',lo=0,hi=360,n=18): cvx(m,name,[p for y in(a,b) for p in ring(y,n,1,lo,hi)],f)
if W=='body':
    load('body','hold')
    # nose
    f=PART((0,12,0)); m=begin('MerNose'); add(m,'Nose',f)
    for a,b in((12,14),(14,16),(16,18)): hullseg(m,a,b,f)
    cvx(m,'col_front',[p for y in(18,18.6,19.25,19.75) for p in ring(y,12)],f,0,9)
    xo=SX(13.05,-.1,-1)[0]; q=look((-1,0,0),(0,0,-1)); m.caps('airlockCrew',f((xo-.25,13.05,.0)),q,.34,.9,'Airlock'); m.caps('ladderCrew',f((xo-.12,13.05,-2.3)),q,.26,3.4,'Ladder')
    m.light('headlight',f((0,17.6,-1.9)),look((0,1,.05),(0,0,-1)),2.0,160,(1,.96,.86,1),40); m.mats(B0); m.save('MerNose')
    # cabins
    f=PART(CAB0)
    def doors(m,ys,side=(1,-1)):
        for y in ys:
            for s in side: x=SX(y,-.1,s)[0]; m.caps(f'airlock{"R" if s>0 else "L"}{"F" if y>0 else "A" if y>-9 else "T"}',f((x+s*.25,y,.0)),look((s,0,0),(0,0,-1)),.34,.9,'Airlock')
    def solid(m,cut=None):
        for a,b in((12,7),(7,2),(2,-3),(-3,-8)): hullseg(m,a,b,f)
        cvx(m,'col_belly',pts('Belly',lambda c:c.z<-1.6),f,0,14)
    for n,g in(('MerCabinA',('Cabin','MidA','WinC','Belly')),('MerCabinB',('Cabin','MidA','Belly'))):
        m=begin(n); [add(m,k,f) for k in g]; solid(m); doors(m,(6.8,-6.8)); m.mats(B0); m.save(n)
    m=begin('MerCabinC'); [add(m,k,f) for k in('Cabin','MidC','Belly')]; add(m,'Hold',f,1)
    m.node('doorAnim'); clip(m,'CargoDoor',swing('CargoDoor','doorMount/CargoDoor','x',-125,3.0)); hz=HATCH[3]; loc=framed(m,'CargoDoor',SX(7.6,hz,-1,0),(0,1,0),f,0,False,child=True); cvx(m,'col_door',[SX(y,z,-1,d) for y in(HATCH[0]+.05,HATCH[1]-.05) for z in(HATCH[2]+.05,0,HATCH[3]-.05) for d in(0,-.1)],loc,0,0); m.end(); m.end(); m.end()
    RI=RH-.12; fw_=lambda z:math.sqrt(max(0,(RW-.12)**2*(1-(z/RI)**2)))
    bx(m,'col_floor',-FW-.12,FW+.12,-8,11.1,-2.1,FC,f); bx(m,'col_step',-2.0,2.0,11.1,12,-1.9,FL,f)
    for i in range(3): bx(m,'col_steps',-.55,.55,11.1-.25-.24*i,11.1-.24*i,FC,FC+(3-i)*.1375,f)
    cvx(m,'col_belly',pts('Belly',lambda c:c.z<-1.9),f,0,14)
    def wall(name,y0,y1,z0,z1,s): cvx(m,name,[SX(y,z,s,d) for y in(y0,y1) for z in(z0,(z0+z1)/2,z1) for d in(0,-.12)],f,0,0)
    for s in(1,-1):
        for a,b in((12,HATCH[1]),(HATCH[0],-1),(-1,-8)): wall('col_side',b,a,FC-.1,.3,s); wall('col_side',b,a,.3,1.45,s)
        if s>0: wall('col_side',HATCH[0],HATCH[1],FC-.1,.3,s); wall('col_side',HATCH[0],HATCH[1],.3,1.45,s)
        wall('col_side',-8,12,1.45,1.85,s)
    bx(m,'col_roof',-1.1,1.1,-8,12,RH-.24,RH,f)
    for s in(1,-1): bx(m,'col_bulk',s*.46,s*1.9,11.95,12,FL,1.4,f)
    bx(m,'col_lintel',-1.7,1.7,11.95,12,.86,1.9,f)
    for i,y in enumerate((8,2,-4)): m.light(f'holdLight{i}',f((0,y,1.5)),(0,0,0,1),.6,8,(1,.96,.86,1),0)
    doors(m,(-6.8,)); m.caps('airlockHold',f((0,11.6,-.05)),look((0,-1,0),(0,0,-1)),.32,.9,'Airlock'); m.mats(B0,H0); m.save('MerCabinC')
    # tails; own origin at the joint
    f=PART((0,-8,0))
    def apu(m): 
        for a,b in((-15.6,-18.5),(-18.5,-21.6)): hullseg(m,a,b,f)
    for n,g in(('MerTailA',('Tail','TailBelly','WinT')),('MerTailB',('Tail','TailBelly')),('MerTailT',('Tail','TailBelly','TankerBits'))):
        m=begin(n); [add(m,k,f) for k in g]
        for a,b in((-8,-10.5),(-10.5,-13),(-13,-15.6)): hullseg(m,a,b,f)
        apu(m); 
        if n=='MerTailT': cvx(m,'col_pod',pts('TankerBits',lambda c:c.y<-9 and c.y>-15.5),f,0,16); m.node('boomEye',f((0,-14.6,O(-14.6,180)[2]-.35)),look((0,-1,-.42),(0,0,-1))); m.end()
        m.node('cmTransform',f((0,-12.2,O(-12.2,180)[2]-.15)),look((0,-.45,-.89),(0,-.89,.45))); m.end(); doors(m,(-13.0,)); m.mats(B0); m.save(n)
    m=begin('MerTailC'); add(m,'Tail',f); add(m,'HoldT',f,1); y0,y1=-8.0,RY1
    for s,g in((1,'PetalR'),(-1,'PetalL')):
        a,b=O(y0,s*(180-RA)),O(y1,s*(180-RA)); d=tuple((p-q)*s for p,q in zip(b,a)); framed(m,g,b if s>0 else a,d,f)     # x runs aft on the right, forward on the left, so both open outward
    P=(0,-8,FC); g=lambda v:(v[0],v[1]-P[1],-(v[2]-P[2])); m.node('ramp',f(P)); m.n+=m.mesh(M('RampPlate'),g,1); C_,S_=math.cos(math.radians(RUP)),math.sin(math.radians(RUP)); Q=lambda x,l,d:(x,-8-l*C_-d*S_,FC+l*S_-d*C_)
    cvx(m,'col_ramp',[Q(x,l,d) for x in(-RHW,RHW) for l,d in((.02,0),(.02,.04),(.5,.12),(RLEN-.5,.12),(RLEN,.02),(RLEN,0))],g,0,0)
    for s in(1,-1): cvx(m,'col_rkerb',[Q(s*a,l,d) for a in(RHW-.05,RHW) for l in(.4,RLEN-.6) for d in(0,-.10)],g,0,0)
    m.node('rampToe',g(Q(0,RLEN,.015))); m.end(); m.end()
    for s in(1,-1):
        for a,b in((-8,-11.5),(-11.5,-15.6)): cvx(m,'col_side',[O(y,s*q,d) for y in(a,b) for q in(60,90,180-RA-2) for d in(0,-.12)],f,0,0)
    for a,b in((-8,-11.5),(-11.5,-15.6)): [cvx(m,'col_roof',[O(y,q,d) for y in(a,b) for q in(q0,q0+30) for d in(0,-.12)],f,0,0) for q0 in(-60,-30,0,30)]
    m.node('cmTransform',f((0,-16.4,O(-16.4,180)[2]-.15)),look((0,-.45,-.89),(0,-.89,.45))); m.end(); apu(m); m.light('holdLight3',f((0,-11.5,1.4)),(0,0,0,1),.6,8,(1,.96,.86,1),0); m.caps('airlockRamp',f((0,-7.6,FC+.55)),look((0,-1,0),(0,0,-1)),.32,.9,'Airlock'); m.mats(B0,H0); m.save('MerTailC')
    # fin: its own x runs up the fin
    o=Vector((0,-16.6,1.85)); f=lambda v,o=o:((Vector(v)-o).z,(Vector(v)-o).y,(Vector(v)-o).x); fp=lambda h:(0,fin(h)[0]-.703*fin(h)[1],1.80+h); m=begin('MerFin'); add(m,'Fin',f); hinge(m,'Rudder',fp(.32),fp(FINH-.47),f); cvx(m,'col',pts('Fin',lambda c:c.z>1.9),f,0,14); m.mats(B0); m.save('MerFin')
    # dome struts and tail pieces of the watch version
    o=(0,DOME[0],RH); f=PART(o); 
    # flush port
    yp=14.1; o=(0,yp,fus(yp)[0]); f=PART(o); m=begin('MerPort'); add(m,'Port',f); m.node('portAnim'); P0=f((0,yp+.64,o[2])); ss=lambda u:(lambda u:u*u*(3-2*u))(min(1,max(0,u))); K=[1.0*i/10 for i in range(11)]; drop=fus(yp+.64)[0]-fus(yp+1.25)[0]+.03; clip(m,'PortDoor',[('PortDoor','m_LocalPosition.y',[(t,P0[1]+.60*ss((t-.2)/.8)) for t in K]),('PortDoor','m_LocalPosition.z',[(t,P0[2]+.04*ss(t/.3)+drop*ss((t-.2)/.8)) for t in K])]); piv=f((0,yp+.64,o[2])); m.node('PortDoor',piv); m.n+=m.mesh(M('PortDoor'),f,0,piv); m.end(); m.end()
    # the hook-up point lies on the skin; its z looks up the boom
    m.node('ProbeTransform',f((0,yp,o[2]+.05)),look((0,-.35,.94),(0,1,0))); m.I(27); m.B(1); m.F(.10,.30); m.I(2); m.F(0,0,0); m.end(); bx(m,'col',-.12,.12,yp-.15,yp+.15,o[2]-.05,o[2]+.012,f); m.mats(B0); m.save('MerPort')
if W=='bits':
    load('bits','body'); OR={}
    wz=lambda x,u:(x,wing(x)[0]-u*wing(x)[1],wing(x)[2]+wing(x)[1]*sum(af(u,wing(x)[3]))/2)
    o=(XR+.30,-.4,wing(2)[2]); OR['wingIn']=o; f=PART(o); m=begin('MerWingIn'); add(m,'WingIn',f); hinge(m,'FlapA',wz(2.44,.73),wz(5.98,.73),f); hinge(m,'FlapB',wz(7.87,.73),wz(13.43,.73),f); hinge(m,'Flaperon',wz(6.06,.73),wz(7.79,.73),f); hinge(m,'SlatIn',wz(2.92,.10),wz(13.6,.10),f)
    for g,a,b in(('SpoilA',2.73,4.87),('SpoilB',8.03,13.12)): hinge(m,g,WPt(a,.60),WPt(b,.60),f)
    for a,b in((XR,4.6),(4.6,7.6),(7.6,10.7),(10.7,XJ)): cvx(m,'col',[WPt(x,u,q) for x in(a,b) for u in(0,.03,.15,.35,.6,.8,1) for q in(True,False)],f,0,0)
    m.mats(T0); m.save('MerWingIn')
    le,c,z,t=wing(XJ); o2=(XJ,le-.45*c,z); OR['wingOut']=o2; f=PART(o2); m=begin('MerWingOut'); add(m,'WingOut',f); hinge(m,'Aileron',wz(13.97,.73),wz(17.58,.73),f); hinge(m,'SlatOut',wz(13.8,.10),wz(18.3,.10),f); add(m,'TipLamp',f,1)
    for a,b in((XJ,16.2),(16.2,18.3),(18.3,20.2),(20.2,21.4)): cvx(m,'col',[WPt(x,u,q) for x in(a,b) for u in(0,.03,.15,.35,.6,.8,1) for q in(True,False)],f,0,0)
    m.mats(T0,TL); m.save('MerWingOut')
    # engine: own frame, lip at y=0
    f=PART((0,0,0)); m=begin('MerEngine'); n=24; turn=[(i/n,2*math.pi*i/n) for i in range(n+1)]; clip(m,'FanSpin',[('Fan','m_LocalRotation.y',[(t,math.sin(a/2)) for t,a in turn]),('Fan','m_LocalRotation.w',[(t,math.cos(a/2)) for t,a in turn])]); add(m,'Engine',f); add(m,'Fan',f)
    cvx(m,'col_pod',[(r*math.cos(t),y,r*math.sin(t)) for y,r in((0,1.16),(-.9,NR),(-2.5,1.24),(-3.7,1.04)) for t in [2*math.pi*i/14 for i in range(14)]],f,0,0); cvx(m,'col_core',[(r*math.cos(t),y,r*math.sin(t)) for y,r in((-3.6,.72),(-4.5,.48),(-5.1,.1)) for t in [2*math.pi*i/10 for i in range(10)]],f,0,0)
    m.node('reverse',f((0,-3.8,0))); A=[(i/12,math.radians(145)*(lambda u:u*u*(3-2*u))(i/12)) for i in range(13)]; clip(m,'Reverser',[('swing','m_LocalRotation.x',[(t,math.sin(a/2)) for t,a in A]),('swing','m_LocalRotation.w',[(t,math.cos(a/2)) for t,a in A])])
    m.node('swing'); rot=look((0,-1,0),(0,0,-1)); m.node('thrustTransform',(0,-1.2,0),rot); m.end(); m.node('smokePoint',(0,-1.6,0),rot); m.end(); m.end(); m.end(); m.node('Intake',f((0,-.1,0)),look((0,1,0),(0,0,-1))); m.end(); m.mats(T0); m.save('MerEngine')
    # tailplane
    o5=(1.0,-17.9,stab(1.0)[2]); OR['stab']=o5; f=PART(o5); hs=lambda x:(x,stab(x)[0]-.703*stab(x)[1],stab(x)[2]); m=begin('MerStab'); add(m,'Stab',f); hinge(m,'Elevator',hs(1.54),hs(STX-.37),f); cvx(m,'col',pts('Stab'),f,0,14); m.mats(T0); m.save('MerStab')
    # landing gear. y up, z forward, origin at the wheels
    e=lambda u:u*u*(3-2*u); N_=24; T_=3.0; ph=lambda t,a,b:e(min(1,max(0,(t-a)/(b-a))))
    def flipx(me):
        n=me.copy(); n.transform(Matrix.Scale(-1,4,(1,0,0))); n.flip_normals(); return n
    def gear(name,g,P,W_,R,axis,fold,left=False,lamp=False,doors=()):
        sg=-1 if left else 1; P=Vector((sg*P[0],*P[1:])); W_=Vector((sg*W_[0],*W_[1:])); f=lambda v:(v[0]-W_.x,v[2]-W_.z,v[1]-W_.y); p=f(P); g2=lambda v:tuple(a-b for a,b in zip(f(v),p)); me=lambda n:flipx(M(n)) if left else M(n); m=begin(name); m.node('gearAnim')
        F=[(T_*i/N_,math.radians(fold*sg if axis=='z' else fold)*(1-ph(i/N_,.15,.9))) for i in range(N_+1)]; cv=[('move','m_LocalRotation.'+axis,[(t,math.sin(a/2)) for t,a in F]),('move','m_LocalRotation.w',[(t,math.cos(a/2)) for t,a in F])]
        wup=.50 if g=='M' else .35; cv+=[('well','m_LocalPosition.y',[(T_*i/N_,wup*(1-ph(i/N_,0,.12))) for i in range(N_+1)])]
        for d in doors: cv+=[(d,'m_LocalPosition.y',[(T_*i/N_,.60*(1-ph(i/N_,.02,.3))) for i in range(N_+1)])]
        clip(m,'GearMove',cv); m.node('well'); m.n+=m.mesh(me(g+'Well'),f); m.end()
        for d in doors: m.node(d); m.n+=m.mesh(M(d),f); m.end()
        m.node('move',p); m.node('deployTgt',g2(W_)); m.end(); m.node(g+'Leg'); m.n+=m.mesh(me(g+'Leg'),g2); m.end()
        if g=='M': m.node('MDoor'); m.n+=m.mesh(me('MDoor'),g2); m.end()
        if lamp: m.node('LampG'); m.n+=m.mesh(M('LampG'),g2,1); m.end(); m.light('headlight',g2((0,W_.y+.25,W_.z+1.0)),(0,0,0,1),1.8,120,(1,.96,.86,1),46)
        w0=f(W_); fw=lambda v:tuple(a-b for a,b in zip(f(v),w0)); m.node('suspensionPivot',g2(W_)); m.node('SteeringPivot'); m.node('axle'); m.n+=m.mesh(me(g+'Axle'),fw); m.end()
        if g=='M':                                 # two axles: each pair turns about its own hub, both follow the one simulated wheel
            m.node('WheelPivot'); m.end()
            for k,yy in enumerate((.56,-.56)):
                c=tuple(a+b for a,b in zip(fw(W_),(0,0,yy))); h=me('MTyre').copy(); bm=bmesh.new(); bm.from_mesh(h); bmesh.ops.delete(bm,geom=[v for v in bm.verts if (v.co.y-W_.y)*yy<0],context='VERTS'); bm.to_mesh(h); bm.free(); m.node(f'pair{k}',c); m.n+=m.mesh(h,lambda v,c=c:tuple(a-b for a,b in zip(fw(v),c))); m.end()
        else: m.node('WheelPivot'); m.node('tyre'); m.n+=m.mesh(me(g+'Tyre'),fw); m.end(); m.end()
        m.end(); m.end(); m.end(); m.end()
        m.boxc('legCollider',(P.x,P.y,P.z-.2),(.2,.2,.2),f,26); m.node('WheelCollider',f(W_),layer=27); m.I(29); m.F(20,R,0,0,0,0,3,.5,.05,.4,1,.8,.5,1,.2,1,.5,.75,1); m.end(); m.mats(*((T0,TL) if lamp else (T0,))); m.save(name)
    zM,zN=GND+MG[2],GND+NG[2]; MP=(3.6,MG[1],-1.35); NP=(0,NG[1]-.1,-1.7)
    gear('MerGearR','M',MP,(MG[0],MG[1],zM),MG[2],'z',-80); gear('MerGearL','M',MP,(MG[0],MG[1],zM),MG[2],'z',-80,left=True); gear('MerGearN','N',NP,(0,NG[1],zN),NG[2],'x',-97,lamp=True,doors=('NDoor',))
    OR['gear']=dict(R=(MG[0],MG[1],zM),L=(-MG[0],MG[1],zM),N=(0,NG[1],zN)); OR['gearUp']=dict(R=(MP[0]-MG[0],-1.55-zM),N=(0,-1.9-zN))
    # radar dome with struts, one part: strut feet on the crown
    o=(0,DOME[0],RH); OR['dome']=o; f=PART(o); m=begin('MerDome'); add(m,'DomeStrut',f,1); c=(0,DOME[0],DOME[1]); m.node('domeMount',f(c),look((0,1,0),(0,0,-1))); m.node('rotationTransform'); X=Vector(f(c)); ro=Matrix(((1,0,0),(0,1,0),(0,0,1)))
    from mathutils import Quaternion
    q=look((0,0,1),(0,1,0)); m.n+=m.mesh(M('Dome'),lambda v:(v[0]-c[0],v[2]-c[2],v[1]-c[1]),0); m.end(); m.end(); dy,dz,dr,dh=DOME
    cvx(m,'col_dome',[(dr*k*math.cos(t),dy+dr*k*math.sin(t),dz+h*dh) for k,h in((1,0),(.7,.7),(.7,-.63),(.2,1),(.2,-.9)) for t in [2*math.pi*i/14 for i in range(14)]],f,0,0); [cvx(m,'col_strut',pts('DomeStrut',lambda c:c.x*s>0),f,0,14) for s in(1,-1)]
    m.mats(('MerBits','MerBitsMil',0),B0); m.save('MerDome')
    o=(0,4.0,RH); OR['sentry']=o; f=PART(o); m=begin('MerSentryKit'); add(m,'SentryBits',f); [cvx(m,'col',pts('SentryBits',lambda c:c.x*s>1.5),f,0,14) for s in(1,-1)]; m.mats(B0); m.save('MerSentryKit')
    # refuelling boom: the frame the refuelling mod turns is called Hinge
    yb,zb=BP; o=(0,yb,O(yb,180)[2]); OR['boom']=o; f=PART((0,0,0)); m=begin('MerBoom'); m.node('Hinge',(0,0,0)); m.n+=m.mesh(M('Boom'),f); m.node('BoomFins'); m.n+=m.mesh(M('BoomFins'),f); m.end()
    ext=2.2; m.node('tubeAnim'); clip(m,'BoomOut',[('BoomTube','m_LocalPosition.y',[(1.5*i/12,-ext*e(i/12)) for i in range(13)])]); m.node('BoomTube'); m.n+=m.mesh(M('BoomTube'),f); m.node('Trigger',f((0,-BL-.85,0)),look((0,-1,0),(0,0,-1))); m.I(26 if 0 else 28); m.B(1); m.F(.22,.22,.32); m.F(0,0,0); m.end(); m.end(); m.end(); m.end(); m.boxc('col_hinge',(0,.05,-.02),(.3,.4,.2),f); m.mats(T0); m.save('MerBoom')
    json.dump(OR,open(H+'/origins.json','w'))
if W=='iva':
    from mathutils import Quaternion
    J=cab; bpy.ops.wm.open_mainfile(filepath=H+'/inter.blend'); IV=lambda oy:(lambda v:(-v[0],v[2],-(v[1]-oy))); CB=('MerCab','MerCab',2); L16=16
    def moving(m,g,c,q,f,close=True):
        R=Quaternion(q).to_matrix(); z=f((0,0,0)); d=lambda v:tuple(a-b for a,b in zip(f(v),z)); fw,up=d(R.col[2]),d(R.col[1]); piv=Vector(f(c)); r=Vector(up).cross(Vector(fw)); B=(r,Vector(up),Vector(fw)); loc=lambda v,B=B,piv=piv:tuple((Vector(f(v))-piv).dot(b) for b in B)
        # each moving piece was drawn round its own zero, so shift it to where it stands first
        me=M(g).copy(); me.transform(Matrix.Translation(c)@Quaternion(q).to_matrix().to_4x4()); m.node(g,tuple(piv),look(fw,up),layer=20); m.n+=m.mesh(me,loc)
        if g.startswith('btn_'): m.I(28); m.B(0); m.F(.082,.052,.03); m.F(0,0,0)
        close and m.end()
    def shell(m,ys,f,ends=()):
        """walking wall: a tube of the lining's shape, open where the next cabin follows"""
        bm=bmesh.new(); A=[]; an=np.linspace(-100,100,15)
        for y in ys:
            fl=FL; r=[O(y,a,-.12) for a in an]; r=[(x,yy,max(z,fl)) for x,yy,z in r]; A.append([bm.verts.new(p) for p in r+[(r[-1][0],y,fl),(r[0][0],y,fl)]])
        n=len(A[0])
        for a,b in zip(A,A[1:]):
            for i in range(n): 
                q=[a[i],a[(i+1)%n],b[(i+1)%n],b[i]]
                try: bm.faces.new(q)
                except ValueError: pass
        for k,e_ in ends: bm.faces.new(A[k] if e_ else A[k][::-1])
        bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.0005); bmesh.ops.triangulate(bm,faces=bm.faces); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bmesh.ops.reverse_faces(bm,faces=bm.faces); bm.verts.index_update(); col(m,'shellCollider',bm,f,0,16); bm.free()
    def seats(m,L,f):
        for n,x,y,yaw,fl in L: a=math.radians(yaw); m.node(n,f((x,y,fl+.30)),look(tuple(p-q for p,q in zip(f((-math.sin(a),math.cos(a),0)),f((0,0,0)))),(0,1,0)),layer=16); m.end()
    def endwall(m,name,y,face,f):
        """wall with a closed door for an open joint, made from the tail's finished end wall. face 1: seen from the front, -1: from behind. Code hides it while the next cabin is shown."""
        me=M('TailP').copy(); bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.delete(bm,geom=[q for q in bm.faces if any(v.co.y>-5.60 for v in q.verts) or abs(q.calc_center_median().x)>.5 and any(v.co.y>-5.74 for v in q.verts)],context='FACES')
        top=lambda yy:fus(yy)[0]-.10; hw=lambda yy,z:abs(SX(yy,min(z,top(yy)-.001),1,-.10)[0])+.02; a,b=top(-13.75),top(y); assert len(bm.faces)>60,len(bm.faces)
        for v in bm.verts:
            x,yy,z=v.co
            if yy<-5.7495: t=(z-FL)/(a-FL); z2=FL+t*(b-FL); x=x/hw(-13.75,z)*hw(y,z2); z=z2
            v.co=(x*face,y+face*(.02+(yy+5.75)),z)
        bm.to_mesh(me); bm.free(); m.node(name,layer=20); m.n+=m.mesh(me,f); bx(m,'c_end',-2.2,2.2,min(y,y+face*.05),max(y,y+face*.05),FL,1.9,f,16); m.end()
    # flight deck
    f=IV(12); m=begin('MerDeckIVA',20)
    for g in('Shell','Trim','Led'): m.node(g,layer=20); m.n+=m.mesh(M(g),f); m.end()
    for g,(c,q) in J['place'].items():
        if not g.endswith('2'): moving(m,g,c,q,f)
    shell(m,(12,13,14,15,16,17,17.7),f,((-1,True),))
    for n,c,s in J['col']: m.boxc(n,c,s,f,16)
    bx(m,'c_floor',-2.2,2.2,12,15.22,FL-.3,FL,f,16); bx(m,'c_deck',-1.9,1.9,15.22,17.7,FDK-.3,FDK,f,16); cvx(m,'c_stairs',[(x,y,z) for x in(-.47,.47) for y,z in((13.45,FL),(15.22,FDK),(15.22,FDK-.35),(13.7,FL-.05))],f,16,0)
    seats(m,J['seats'],f); endwall(m,'endAft',12,1,f)
    for i,(p,k,r) in enumerate((((0,16.2,1.05),.42,3.0),((0,14.4,1.4),.5,3.0),((0,12.8,1.4),.6,3.6))): m.light(f'cabinLight{i}',f(p),(0,0,0,1),k,r,(1,.95,.86,1),0)
    m.mats(CB); m.save('MerDeckIVA')
    # the cabins: pieces are placed once each and merged, so the game sees few objects
    def cabin(name,oy,ys,ends,lights,boom=False):
        f=IV(oy); m=begin(name+'IVA',20); src=[(g,x,y,z,yaw) for g,x,y,z,yaw in J['lay'][name]]; run=[]; tot=0; k=0
        def flush():
            nonlocal run,tot,k
            if not run: return
            bm=None; obs=[]
            for g,x,y,z,yaw in run:
                me=M(g).copy(); me.transform(Matrix.Translation((x,y,z))@Matrix.Rotation(math.radians(yaw),4,'Z')); o=bpy.data.objects.new('t',me); bpy.context.collection.objects.link(o); obs.append(o)
            bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in obs]; bpy.context.view_layer.objects.active=obs[0]; len(obs)>1 and bpy.ops.object.join(); m.node(f'fit{k}',layer=20); m.n+=m.mesh(obs[0].data,f); m.end(); bpy.data.objects.remove(obs[0]); run=[]; tot=0; k+=1
        for q in src:
            t=sum(len(p.vertices)-2 for p in M(q[0]).polygons)
            if tot+t>15000: flush()
            run.append(q); tot+=t
        flush(); shell(m,ys,f,ends)
        a,b=max(ys),min(ys); bx(m,'c_floor',-2.2,2.2,b,a,FL-.3,FL,f,16)
        for x,y,z,sx,sy,sz in J['cols'][name]: m.boxc('c_block',(x,y,z),(sx,sy,sz),f,16)
        seats(m,[(f'Seat{i}',x,y,yaw,z) for i,(x,y,z,yaw) in enumerate(J['sit'][name])],f)
        for i,y in enumerate(lights): m.light(f'cabinLight{i}',f((0,y,1.25)),(0,0,0,1),.62,5.2,(1,.96,.90,1),0)
        if boom:
            Rz=Matrix.Translation((0,-13.25,FL))@Matrix.Rotation(math.pi,4,'Z')
            for g,(c,q) in J['place'].items():
                if g.endswith('2'): v=Rz@Vector(c); moving(m,g,tuple(v),tuple(Rz.to_3x3().to_quaternion()@Quaternion(q)),f)
            s=J['scr']; c=Rz@Vector(s['p']); m.node('screenBoom',f(tuple(c)),look(tuple(a-b for a,b in zip(f((0,-1,0)),f((0,0,0)))),(0,1,0)),layer=20); m.end()
        endwall(m,'endFore',a,-1,f)
        if not name.endswith('Tail'): endwall(m,'endAft',b,1,f)
        m.mats(CB); m.save(name+'IVA')
    for n in('Air','Tank','Watch'):
        cabin(n+'Cabin',CAB0[1],(12,8,4,0,-4,-8),(),(10,6,2,-2,-6)); cabin(n+'Tail',-8,(-8,-9.5,-11,-12.4,-13.72),((-1,True),),(-9.5,-12.3),n=='Tank')
    # freighter: invisible walls, the real hold shows through
    def inv(name,oy,y1,y0,end):
        f=IV(oy); m=begin(name,20); bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); hi=1.85; [setattr(v,'co',Vector((v.co.x*3.9,(y1+y0)/2+v.co.y*(y1-y0),(FC+hi)/2+v.co.z*(hi-FC)))) for v in bm.verts]
        bmesh.ops.delete(bm,geom=[q for q in bm.faces if abs(q.normal.y)>.5],context='FACES_ONLY'); bmesh.ops.reverse_faces(bm,faces=bm.faces); bmesh.ops.triangulate(bm,faces=bm.faces); bm.verts.index_update(); col(m,'shellCollider',bm,f,0,16); bm.free()
        bx(m,'c_floor',-3,3,y0,min(y1,11.1),FC-.4,FC,f,16); bx(m,'c_roof',-3,3,y0,y1,hi,hi+.3,f,16)
        for s in(1,-1): bx(m,'c_side',s*(FW+.15),s*2.6,y0,y1,FC,hi,f,16)
        if y1>11: bx(m,'c_step',-3,3,11.1,12,FL-.4,FL,f,16); cvx(m,'c_stairs',[(x,y,z) for x in(-.6,.6) for y,z in((10.1,FC),(11.1,FL),(11.1,FC))],f,16,0); [bx(m,'c_bulk',s*.46,s*2.4,11.92,12.0,FL,hi,f,16) for s in(1,-1)]
        if end: bx(m,'c_end',-3,3,y0-.3,y0,FC,hi,f,16)
        m.save(name)
    inv('MerHoldIVA',CAB0[1],12,-8,False); inv('MerHoldTailIVA',-8,-8,-8.6,True)
