"""Writes the one-part Stratolifter 2. args: -- outdir"""
import sys,os; H1=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H1,H1+'/..']
src=open(H1+'/../truck/export.py',encoding='utf-8-sig').read(); src=src[:src.index('# ---------------- truck body')].replace("json.load(open(H+'/dims.json'))","{}").replace("json.load(open(H+'/cabin.json'))","{}"); exec(src)
import bmesh; L=open(H1+'/../airlifter/export.py',encoding='utf-8-sig').read(); exec(L[L.index('def add(m,g'):L.index('pts=lambda')])
import geo as G
bpy.ops.wm.read_factory_settings(use_empty=True)
SRC=os.environ.get('STRATO_SRC',H1)
for b in('ext','int'):
    with bpy.data.libraries.load(f'{SRC}/{b}.blend') as (a,c): c.objects=a.objects
MU=0; IN=1; f=PART(G.ORG); FWD=look((0,1,0),(0,0,-1)); Pt=G.P; K=G.K
rel=lambda p:lambda v:tuple(a-b for a,b in zip(f(v),p)); sub=lambda a,b:tuple(p-q for p,q in zip(a,b))
rdg=lambda p:lambda v:(v[0]-p[0],v[2]-p[2],v[1]-p[1])                    # local axes: right, up, forward
class two(Mu):
    pass
def mats(s,T=('Strato','StratoIn')):
    """0 outside, 1 inside; both can glow (lamps, screens)"""
    s.I(10,len(T))
    for i,tx in enumerate(T):
        s.S(tx+'0'); s.S('KSP/Emissive/Bumped Specular'); s.I(7); s.S('_MainTex'); s.I(4,3*i); s.F(1,1,0,0); s.S('_BumpMap'); s.I(4,3*i+1); s.F(1,1,0,0); s.S('_Color'); s.I(0); s.F(1,1,1,1); s.S('_SpecColor'); s.I(0); s.F(.4,.4,.41,1); s.S('_Shininess'); s.I(3); s.F(.25); s.S('_Emissive'); s.I(4,3*i+2); s.F(1,1,0,0); s.S('_EmissiveColor'); s.I(0); s.F(1,1,1,1)
    s.I(12,3*len(T)); [(s.S(tx+e+'.png'),s.I(k)) for tx in T for e,k in(('',0),('_NRM',1),('_GLOW',0))]
def g_(m,n,g,at,mat=0,src=None,rot=(0,0,0,1),parent=(0,0,0),close=True):
    """mesh g, drawn once at model point src, put at part point at"""
    s=f(src) if src else at; m.node(n,sub(at,parent),rot); m.n+=m.mesh(M(g),rel(s),mat); close and m.end()
def halves(g):
    """the front and the back of a mesh that is too big for one; the vertex normals stay as they were"""
    out=[]
    for k in(0,1):
        me=M(g).copy(); nn=[tuple(c.vector) for c in me.corner_normals]; a=me.attributes.new('keepn','FLOAT_VECTOR','CORNER'); [setattr(a.data[i],'vector',v) for i,v in enumerate(nn)]; bm=bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[q for q in bm.faces if (q.calc_center_median().y>=6)==(k==0)],context='FACES'); bm.to_mesh(me); bm.free(); me.normals_split_custom_set([tuple(d.vector) for d in me.attributes['keepn'].data]); out.append(me)
    return out
rx=lambda d:(math.sin(math.radians(d)/2),0,0,math.cos(math.radians(d)/2)); ry=lambda d:(0,math.sin(math.radians(d)/2),0,math.cos(math.radians(d)/2)); r9=.5**.5      # the model was drawn with shutters, vanes and doors open; here they rest shut
m=begin('Strato2')
for k,me in enumerate(halves('Hull')): m.node('Hull'+'AB'[k]); m.n+=m.mesh(me,f); m.end()
add(m,'Shell',f,IN)
m.node('Inside'); add(m,'Rooms',f,IN); add(m,'Hold',f,IN); m.end()
# ---- control surfaces: every hinge line runs outwards
def flap(g,a,b):
    a,b=Vector(a),Vector(b); X=(b-a).normalized(); Y=Vector((0,1,0)); Y=(Y-X*Y.dot(X)).normalized(); Z=X.cross(Y); q=Matrix((X,Y,Z)).transposed().to_quaternion(); loc=lambda v:tuple((Vector(f(v))-a).dot(k) for k in(X,Y,Z)); m.node(g+'Hinge',tuple(a),(q.x,q.y,q.z,q.w)); m.node(g); m.n+=m.mesh(M(g),loc); m.end(); m.end()
for s,d in((1,'R'),(-1,'L')):
    for n,(y0,y1,c0,c1) in G.SURF.items(): flap(n+d,K(G.te(y0)-c0+.2,s*y0,G.wz(y0)),K(G.te(y1)-c1+.15,s*y1,G.wz(y1)))
    flap('Rudder'+d,K(94.9,s*G.finy(12.6),12.6),K(99.55,s*G.finy(21.6),21.6))
    p=K(8.83,s*G.half(8.83,5.7),5.7); g_(m,'CrewDoor'+d,'CrewDoor'+d,p); p=K(82.3,s*G.half(82.3,4.4),4.4); g_(m,'JumpDoor'+d,'JumpDoor'+d,p)
    st=(G.half(8.83,4.7),64-8.83,4.6); g_(m,'Stair'+d,'Stair',(s*st[0],st[1],f(st)[2]),0,st,(0,0,0,1) if s>0 else (0,0,1,0))
# ---- engines
e0=G.ENG[0]; E0=Pt(e0[0],e0[1],e0[2])
for i,(x,y,z) in enumerate(G.ENG):
    at=K(x,y,z); m.node(f'Engine{i}',at); m.n+=m.mesh(M('Eng'),rel(f(E0))); fc=(E0[0],E0[1]-2.75,E0[2]); m.node(f'engFan{i}',(0,-2.75,0)); m.n+=m.mesh(M('EngFan'),rel(f(fc))); m.end()
    m.node('thrustTransform',(0,-21.6,0),look((0,-1,0),(0,0,-1))); m.end(); m.end()
# ---- lift fans: duct, rotor, eleven shutters, nine vanes
x0,y0=G.FANS[0]; C0=Pt(x0,y0,G.wz(y0)); zt=G.th(y0)*.40; zb=-G.th(y0)*.42; k=0
for x,y in G.FANS:
    for s in(1,-1):
        at=K(x,s*y,G.wz(y)); m.node(f'Fan{k}',at); m.n+=m.mesh(M('LiftFan'),rel(f(C0))); m.node(f'fanRotor{k}'); m.n+=m.mesh(M('LiftRotor'),rel(f(C0))); m.end(); m.node(f'fanThrust{k}',(0,0,1.5),look((0,0,1),(0,1,0))); m.end()
        for i in range(11): yy=-G.FR+.5+i*(2*G.FR-1)/10; p=(C0[0]+yy,C0[1],C0[2]+zt-.12); m.node(f'shut{k}_{i}',sub(f(p),f(C0)),ry(-76)); m.n+=m.mesh(M(f'Shut{i}'),rel(f(p))); m.end()
        for i in range(9): xx=-G.FR+.8+i*(2*G.FR-1.6)/8; p=(C0[0],C0[1]-xx,C0[2]+zb+.1); m.node(f'vane{k}_{i}',sub(f(p),f(C0)),rx(82)); m.n+=m.mesh(M(f'Vane{i}'),rel(f(p))); m.end()
        m.end(); k+=1
# ---- gear: leg, bogie on its piston, four axles, two doors
B0=Pt(G.MAINX[0],G.MAINY,0); r=G.WR; W0=(B0[0],G.X0-40.6,r); D0=(8.8+1.62,B0[1],1.72)
spots=[(G.MAINX[b],s*G.MAINY) for b in range(5) for s in(1,-1)]+[(G.NOSEX,s*G.NOSEY) for s in(1,-1)]
def short(o,top=4.2):
    z=f((0,0,top))[2]; return lambda v:(lambda q:(q[0]-o[0],q[1]-o[1],max(q[2],z)-o[2]))(f(v))       # the nose legs end lower, under the cockpit floor
for i,(x,y) in enumerate(spots):
    nose=i>=10; at=K(x,y,0); m.node(f'Gear{i}',at); m.node('leg'); o=f(B0); m.n+=m.mesh(M('Leg'),short(o) if nose else rel(o)); m.end(); m.node(f'bogie{i}'); m.n+=m.mesh(M('Bogie'),short(o,2.1) if nose else rel(o))
    for j in range(4): p=(0,2.43-1.62*j,-r); m.node(f'wheel{i}_{j}',p); m.n+=m.mesh(M('Wheels'),rel(f(W0))); m.end()
    m.end(); m.end()
    if not nose:
        for q in(1,-1): m.node(f'door{i}_{"R" if q>0 else "L"}',K(x,y+q*1.62,1.72),(0,-r9,0,r9) if q>0 else (r9,0,r9,0)); m.n+=m.mesh(M('MainDoor'),rel(f(D0))); m.end()
N0=(2.95,G.X0-14.9,2.45)
for q in(1,-1): m.node(f'door{10 if q>0 else 11}_{"R" if q>0 else "L"}',(q*2.95,)+f(N0)[1:],(0,-r9,0,r9) if q>0 else (r9,0,r9,0)); m.n+=m.mesh(M('NoseDoor'),rel(f(N0))); m.end()
# ---- ramp and its jacks
hg=Pt(G.SILL,0,G.SILLZ); at=f(hg); a=math.radians(G.RAMPDOWN); SH=math.radians(G.RAMPDOWN+22)/2; m.node('Ramp',at,(math.sin(SH),0,0,math.cos(SH))); m.n+=m.mesh(M('Ramp'),rel(at)); bm=bmesh.new(); a=math.radians(G.RAMPDOWN)
def slab(n,x0,x1,l0,l1,h0,h1):
    bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1)
    for v in bm.verts: X=(x0+x1)/2+v.co.x*(x1-x0); l=(l0+l1)/2+v.co.y*(l1-l0); h=(h0+h1)/2+v.co.z*(h1-h0); v.co=Vector((X,hg[1]-l*math.cos(a)+h*math.sin(a)*-1,hg[2]-l*math.sin(a)+h*math.cos(a)))
    bmesh.ops.triangulate(bm,faces=bm.faces); bm.verts.index_update(); col(m,n,bm,rel(at),1,0); bm.free()
slab('col_ramp',-6.75,6.75,0,13.9,-.35,0.); m.node('rampToe',(0,-13.75*math.cos(a),13.75*math.sin(a))); m.end()
for s,d in((1,'R'),(-1,'L')): m.node('jackFoot'+d,(s*6.55,-6.4*math.cos(a)-.1*math.sin(a),6.4*math.sin(a)-.1*math.cos(a))); m.end()
m.end()
for s,d in((1,'R'),(-1,'L')):
    a0=Pt(85.6,6.72,8.6); rp=(6.55,)+tuple(Pt(G.SILL+6.4*math.cos(a)+.1*math.sin(a),0,G.SILLZ-6.4*math.sin(a)+.1*math.cos(a))[1:]); m.node('jackTop'+d,(s*a0[0],)+f(a0)[1:]); m.end(); m.node('jackRest'+d,(s*rp[0],)+f(rp)[1:]); m.end()
    fw=(Vector(f(rp))-Vector(f(a0))).normalized()
    for g,src,node in(('JackOut',a0,'jackOut'),('JackRod',rp,'jackRod')): m.node(node+d,(s*src[0],)+f(src)[1:]); m.n+=m.mesh(M(g),(lambda s_:lambda v:(lambda q:(s*q[0]-s*s_[0],q[1]-s_[1],q[2]-s_[2]))(f(v)))(f(src)) if s>0 else rel(f(src))); m.end()
# ---- cranes: bridge along the hold, trolley across, hook on a cable
C1=Pt(38,0,8.7); T1=Pt(38,-2.2,8.72); Hk=Pt(38,-2.2,6.72)
for i in range(2): m.node(f'crane{i}',f(C1)); m.n+=m.mesh(M('Crane'),rel(f(C1)),IN); m.node(f'trolley{i}'); m.n+=m.mesh(M('Trolley'),rel(f(T1)),IN); m.end(); m.node(f'hook{i}'); m.n+=m.mesh(M('Hook'),rel(f(Hk)),IN); m.end(); m.end()
# ---- turrets
x,z=G.GUNS[0][:2]; Y0=Pt(x,0,z); U0=Pt(x-.7,0,z+.55); T_=lambda p:(p[0],p[2]-Y0[2],p[1]-Y0[1])
for i,(x,z,u) in enumerate(G.GUNS):
    m.node(f'gunMount{i}',K(x,0,z),look((0,1,0),(0,0,-u))); m.node(f'gunYaw{i}'); m.n+=m.mesh(M('gunYaw'),T_); m.node(f'gunPitch{i}',(0,.55,.7)); m.n+=m.mesh(M('gunPitch'),lambda v:(T_(v)[0],T_(v)[1]-.55,T_(v)[2]-.7)); tp=math.atan2(.17,2.4)
    m.node(f'gunFire{i}',(0,.184,2.62),(0,0,0,1)); m.end(); m.node(f'gunEject{i}',(.3,0,.2),(0,.7071,0,.7071)); m.end(); m.end(); m.end(); m.end()
# ---- sensors, lights, tanker port, doors for the crew, decoys
cb=Pt(7.3,0,G.bot(7.3)-.05); m.node('Cam',f(cb)); m.n+=m.mesh(M('Cam'),rel(f(cb))); m.end(); m.node('eotsBase',f((0,cb[1]+.55,cb[2]-.35)),FWD); m.node('camTransform'); m.end(); m.node('eyeHolderTransform'); m.end(); m.end()
m.node('ProbeTransform',K(22.1,0,G.top(22)+.12),look((0,-.35,-.94),(0,1,0))); m.I(27); m.B(1); m.F(.30,.60); m.I(2); m.F(0,0,0); m.end()
m.node('Intake',K(74,0,11),FWD); m.end(); m.node('GroundFuelPort',K(60,11.0,2.2),look((1,0,0),(0,0,-1))); m.end()
for s in(1,-1):
    for x,y,z in((102.8,3.6,10.4),(83,9.2,3.2)): m.node('cmTransform',K(x,s*y,z),look((s*.5,-.7,.5),(0,1,0))); m.end(); m.node('effectsTransform',K(x,s*y,z),look((s*.5,-.7,.5),(0,1,0))); m.end()
    m.node('towPoint'+('R' if s>0 else 'L'),K(104.3,s*3.6,10.45),look((0,-1,0),(0,0,-1))); m.end()
    m.light('headlight',K(11.8,s*1.6,2.0),look((0,1,.08),(0,0,-1)),3.0,260,(1,.96,.88,1),50)
for x in(26,40,54,68,82): m.light('holdlight',K(x,0,8.2),(0,0,0,1),.8,15,(1,.94,.82,1),0)
q=look((-1,0,0),(0,0,-1)); 
for s,n in((1,'R'),(-1,'L')):
    w=G.half(8.83,5.6); q=look((-s,0,0),(0,0,-1)); m.caps('airlock'+n,K(8.83,s*(w+.25),5.6),q,.35,1.0,'Airlock'); m.caps('ladder'+n,K(8.83,s*(w+.55),2.9),q,.35,5.6,'Ladder')
# ---- solid shell: floors, walls and roofs so that vehicles and kerbals can move inside
def bx3(n,x0,x1,y0,y1,z0,z1,layer=0): cvx(m,n,[Pt(x,y,z) for x in(x0,x1) for y in(y0,y1) for z in(z0,z1)],f,layer,0)
bx3('col_floor',20,84.7,-9,9,2.2,3.0); bx3('col_roof',20,86,-7,7,9.6,12.6); bx3('col_front',19.5,20.0,-7,2.3,3.0,9.3); bx3('col_frontR',19.5,20.0,3.3,7,3.0,9.3)
for s in(1,-1):
    bx3('col_wall',20,81.3,*sorted((s*7.0,s*8.9)),3.0,9.6); bx3('col_wallAft',83.3,86,*sorted((s*7.0,s*8.9)),3.0,9.6); bx3('col_wallTop',81.3,83.3,*sorted((s*7.0,s*8.9)),5.8,9.6); bx3('col_door'+('R' if s>0 else 'L'),81.3,83.3,*sorted((s*8.2,s*8.8)),3.0,5.8)
    bx3('col_sponson',36,77,*sorted((s*9,s*11.0)),1.8,5.6)
    cvx(m,'col_tailside',[Pt(x,s*y,z) for x,z0,z1 in((86,2.8,12.0),(99.5,8.9,11.2)) for z in(z0,z1) for y in(6.95,8.4 if x<90 else 7.2)],f,0,0)
    cvx(m,'col_wingRoot',[Pt(x,s*y,G.wz(y)+q*G.th(y)*.35) for y,x0,x1 in((9,30,94),(22.6,54,85)) for x in(x0,x1) for q in(1,-1)],f,0,0)
    cvx(m,'col_wingMid',[Pt(x,s*y,G.wz(y)+q*G.th(y)*.35) for y,x0,x1 in((22.6,55,85),(35,68,87)) for x in(x0,x1) for q in(1,-1)],f,0,0)
    cvx(m,'col_wingTip',[Pt(x,s*y,G.wz(y)+q*G.th(y)*.35) for y,x0,x1 in((35,68,87),(49.8,83,90)) for x in(x0,x1) for q in(1,-1)],f,0,0)
    cvx(m,'col_fin',[Pt(x,s*(G.finy(z)+q),z) for z,x0,x1 in((11,83,99.6),(22.5,94,103.7)) for x in(x0,x1) for q in(.2,-.2)],f,0,0)
    for y,x in((12.6,74.6),(16.6,76.)): bx3('col_engine',x,x+20,*sorted((s*(y-1.7),s*(y+1.7))),4.8,12.6)
cvx(m,'col_tailroof',[Pt(x,s*y,z) for s in(1,-1) for x,y,z0,z1 in((86,7,9.7,12.3),(104,4.6,10.0,10.9)) for z in(z0,z1)],f,0,0)
# front section: nose, three floors, side walls with a gap at the crew doors, roof
cvx(m,'col_nose',[Pt(x,s*G.half(x,z)*.98,z) for s in(1,-1) for x in(.3,1.2,2.4) for z in(G.bot(x)+.1,G.bot(x)+.5,(G.bot(x)+G.top(x))/2,G.top(x)-.4,G.top(x)-.1)],f,0,14)
cvx(m,'col_belly',[Pt(x,s*y,z) for s in(1,-1) for x,y,z in((2.4,1.6,3.75),(2.4,2.0,4.6),(10.8,4.5,2.5),(10.8,6.2,4.6))],f,0,0); bx3('col_belly2',19,20,-7,7,2.3,4.6)
[bx3('col_bellySide',10.8,19,*sorted((s*3.0,s*6.4)),2.5,4.62) for s in(1,-1)]; bx3('col_deck1',2.4,19.5,-6.6,6.6,4.45,4.70); bx3('col_deck2',12.3,19.5,-7.6,7.6,6.68,6.82); bx3('col_deck2f',6.4,10.3,-6,6,6.68,6.82); bx3('col_deck3',10.6,16.2,-6.6,6.6,8.88,9.02); bx3('col_deck3a',18.2,19.5,-7,7,8.88,9.02)
for s in(1,-1):
    for a_,b_ in((2.4,5),(5,8.25),(9.4,13),(13,20)): cvx(m,'col_side',[Pt(x,s*(G.half(x,z)-d),z) for x in(a_,b_) for z in(4.6,6.4,min(8.6,G.top(b_)-1.4)) if G.half(x,z)>.5 for d in(.02,.35)],f,0,0)
    cvx(m,'col_sideHigh',[Pt(x,s*(G.half(x,z)-d),z) for x in(9.4,20) for z in(8.5,G.top(x)-.5) for d in(.02,.35)],f,0,0); bx3('col_lintel',8.25,9.4,*sorted((s*(G.half(8.8,7)-.35),s*G.half(8.8,7))),6.65,7.6)
    bx3('col_crew'+('R' if s>0 else 'L'),8.25,9.4,*sorted((s*(G.half(8.8,5.6)-.25),s*G.half(8.8,5.6))),4.6,6.65)
cvx(m,'col_canopy',[Pt(x,s*y,z) for s in(1,-1) for x,y,d in((2.6,1.6,.02),(5,2.6,.02),(9.4,3.4,.02)) for z in(G.top(x)-d-.05,G.top(x)-.4)],f,0,0); cvx(m,'col_roofFront',[Pt(x,s*y,z) for s in(1,-1) for x in(9.4,20) for y,z in((4.2,G.top(x)-.15),(4.2,G.top(x)-.5))],f,0,0)
mats(m); m.save('Strato2'); m2=m
# ---- the cabin seen from the seats
f=IVA; m=begin('StratoCabin'); ofs=G.ORG[2]; f=lambda v:(-v[0],v[2]-ofs,-v[1]); m.n=0; add(m,'Rooms',f); add(m,'Shell',f)
E0_=[(3.85,-.68,5.95),(3.85,.68,5.95),(6.6,-1.6,5.8),(6.6,1.6,5.8)]+[(12.9+1.25*k,y,7.9) for k in range(3) for y in(-5.2,-3.9,3.9,5.2)]
for i,(x,y,z) in enumerate(E0_): p=f(Pt(x,y,z-.62)); m.node(f'Seat{i}',p,look((0,0,1),(0,1,0))); m.end()
m.light('cabinlight',f(Pt(6,0,6.3)),(0,0,0,1),.8,9,(1,.95,.86,1),0); m.light('cabinlight',f(Pt(15,0,6.3)),(0,0,0,1),.8,9,(1,.95,.86,1),0); mats(m,('StratoIn',)); m.save('StratoCabin'); print('EXPORT ok')
