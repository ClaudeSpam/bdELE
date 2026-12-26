"""Writes the airlifter's .mu files. args: outdir group(nose|hold|tail|wing|misc|iva)"""
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); W=sys.argv[sys.argv.index('--')+2]; TX={'nose':'LiftNose','hold':'LiftHold','tail':'LiftTail','wing':'LiftWing','misc':'LiftMisc','iva':'LiftDeck'}[W]
src=open(H+'/../truck/export.py').read(); src=src[:src.index('# ---------------- truck body')].replace("json.load(open(H+'/dims.json'))","{}").replace("H+'/cabin.json'","H+'/cockpit.json'").replace("tx=='Cabin'","tx in('LiftDeck','LiftNose','LiftHold','LiftTail')"); exec(src)
sys.path.insert(0,H); from shape import *; import bmesh
if W!='iva': bpy.ops.wm.open_mainfile(filepath=f'{H}/{W}.blend')
def add(m,g,f,mat=0,piv=(0,0,0),pos=(0,0,0),rot=(0,0,0,1),close=True):
    m.node(g,pos,rot); m.n+=m.mesh(M(g),f,mat,piv); close and m.end()
def cvx(m,name,pts,f,layer=0,ang=6):
    """Convex collider round a list of points."""
    bm=bmesh.new(); [bm.verts.new(p) for p in {tuple(round(float(a),3) for a in p) for p in pts}]; r=bmesh.ops.convex_hull(bm,input=bm.verts); bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS')
    if ang: bmesh.ops.dissolve_limit(bm,angle_limit=math.radians(ang),verts=bm.verts,edges=bm.edges); pts=[v.co.copy() for v in bm.verts]; bm.free(); bm=bmesh.new(); [bm.verts.new(p) for p in pts]; bmesh.ops.convex_hull(bm,input=bm.verts); bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS')
    bmesh.ops.triangulate(bm,faces=bm.faces); bm.verts.index_update(); assert 3<len(bm.faces)<250,(name,len(bm.faces)); col(m,name,bm,f,1,layer); bm.free()
def bx(m,name,x0,x1,y0,y1,z0,z1,f,layer=0): cvx(m,name,[(x,y,z) for x in(x0,x1) for y in(y0,y1) for z in(z0,z1)],f,layer,0)
def clip(m,name,curves):
    """curves: path, property, [(time,value)], drawn with straight tangents"""
    m.I(2,1); m.S(name); m.F(*[0]*6); m.I(0,len(curves))
    for path,prop,K in curves:
        m.S(path); m.S(prop); m.I(0,8,8,len(K))
        for i,(t,v) in enumerate(K): a=K[max(0,i-1)]; b=K[min(len(K)-1,i+1)]; k=(b[1]-a[1])/(b[0]-a[0]); m.F(t,v,k,k); m.I(0)
    m.S(name); m.B(0)
def hinge(m,g,p0,p1,f,mat=0,limit=None):
    """Moving surface g turning about the line p0->p1 (blender points). Its node's local x runs along the hinge, on the same side as part x."""
    a,b=Vector(f(p0)),Vector(f(p1)); X=(b-a).normalized(); X=X if X.x>0 else -X; Zp=Vector((0,0,1)); Zp=(Zp-X*Zp.dot(X)).normalized(); Y=Zp.cross(X); q=Matrix((X,Y,Zp)).transposed().to_quaternion(); piv=a
    loc=lambda v:tuple((Vector(f(v))-piv).dot(k) for k in(X,Y,Zp)); m.node(g,tuple(a),(q.x,q.y,q.z,q.w)); m.n+=m.mesh(M(g),loc,mat); m.end()
pts=lambda g,t=lambda c:True:[tuple(v.co) for v in M(g).vertices if t(v.co)]
if W=='hold':
    f=PART((0,0,0)); m=begin('LiftHold'); add(m,'hold',f)
    bx(m,'col_floor',-HW-.05,HW+.05,-2.5,2.5,BB,FL,f); bx(m,'col_roof',-3.9,3.9,-2.5,2.5,HC,BT,f)
    for s in(1,-1): bx(m,'col_side',s*HW,s*BW,-2.5,2.5,-1.9,2.1,f); bx(m,'col_kerb',s*(HW-.10),s*HW,-2.5,2.5,FL-.1,FL+.24,f); bx(m,'col_low',s*HW,s*(BW-.5),-2.5,2.5,BB+.1,-1.8,f); bx(m,'col_high',s*(HW-.25),s*(BW-.6),-2.5,2.5,2.0,2.7,f)
    m.light('holdLight0',f((0,0,HC-.35)),(0,0,0,1),.75,11,(1,.96,.86,1),0); m.mats(TX,0); m.save('LiftHold')
    f=PART((0,0,BT)); m=begin('LiftHump'); add(m,'hump',f); add(m,'beacon',f)
    for s in(1,-1): bx(m,'col',s*1.45,s*2.05,-3.2,2.8,BT-.05,BT+.2,f)
    m.mats(TX,0); m.save('LiftHump')
if W=='nose':
    f=PART((0,3,0)); m=begin('LiftNose'); add(m,'Nose',f); add(m,'Bulk',f); add(m,'LampF',f,1)
    ys=(1.0,2.2,3.6,5.0); 
    for a,b in zip(ys,ys[1:]): cvx(m,'col_body',[O(y,q) for y in(a,b) for q in range(0,360,20)],f)
    cvx(m,'col_front',[O(y,q) for y in(5.0,6,7,7.8,8.5) for q in range(0,360,30)],f,0,9)
    x0,x1,z0,z1=DOORB
    for s,e in((-1,x0),(1,x1)): cvx(m,'col_wall',[(s*max(.7,abs(O(0,q)[0])) if abs(O(0,q)[0])>.5 else e,y,O(0,q)[2]) for y in(0,1.0) for q in range(0,181,20)]+[(e,y,z) for y in(0,1.0) for z in(BB+.05,BT-.05)],f)
    bx(m,'col_sill',x0,x1,0,1.0,BB+.05,z0,f); bx(m,'col_lintel',x0,x1,0,1.0,z1,BT-.05,f)
    d=look((0,-1,0),(0,0,-1)); m.caps('airlockHold',f((0,.42,-1.35)),d,.34,.9,'Airlock')
    q=look((-1,0,0),(0,0,-1)); y=2.38; xo=O(y,264)[0]; m.caps('airlockCrew',f((xo-.25,y,-1.42)),q,.32,.8,'Airlock'); m.caps('ladderCrew',f((xo-.16,y,-2.55)),q,.26,2.1,'Ladder')
    for s in(1,-1): m.light('headlight',f((s*1.0,8.0,-1.9)),look((s*.03,1,.06),(0,0,-1)),2.2,140,(1,.96,.86,1),48)
    m.mats(TX,1); m.save('LiftNose')
if W=='tail':
    f=PART((0,0,0)); m=begin('LiftTail'); add(m,'Tail',f); add(m,'LampR',f,1); YR=-(HC-FL)/math.tan(math.radians(RUP)); up=-math.tan(math.radians(RUP)); P=(0,0,FL)
    g=lambda v:(v[0],v[1]-P[1],-(v[2]-P[2])); m.node('ramp',f(P)); m.n+=m.mesh(M('ramp'),g)
    C_,S_=math.cos(math.radians(RUP)),math.sin(math.radians(RUP)); Q=lambda x,l,d:(x,-l*C_-d*S_,FL+l*S_-d*C_)        # along the ramp, and down through it
    X=HW-.03; cvx(m,'col_ramp',[Q(x,l,d) for x in(-X,X) for l,d in((.02,0),(.02,.03),(.6,.22),(RAMP-1.2,.22),(RAMP,.02),(RAMP,0))],g,0,0)
    for s in(1,-1): cvx(m,'col_rkerb',[Q(s*a,l,d) for a in(X-.10,X) for l in(.6,RAMP-.6) for d in(0,-.12)],g,0,0)
    m.node('rampToe',g(Q(0,RAMP,.015))); m.end(); m.end()
    for s in(1,-1): cvx(m,'col_side',[(s*x,y,z) for x,zt in((HW,HC),(BW-.02,1.9)) for y,z in((0,FL if x<4 else -1.7),(0,zt),(YR,zt),(YR,min(zt,FL-YR*-up*-1 if 0 else HC-.35)))],f)
    bx(m,'col_roof',-3.9,3.9,TY,0,HC,BT-.12,f)
    m.light('holdLight0',f((0,-2.6,HC-.3)),(0,0,0,1),.7,10,(1,.96,.86,1),0); m.caps('airlockRamp',f((0,.75,FL+.45)),look((0,-1,0),(0,0,-1)),.30,.8,'Airlock'); m.mats(TX,1); m.save('LiftTail')
if W=='wing':
    o=(BW,-9.0,1.72); f=PART(o); m=begin('LiftWingIn'); add(m,'wingIn',f); wz=lambda x,u,c0=0:(x,wing(x)[0]-u*wing(x)[1],wing(x)[2]+c0)
    hinge(m,'flap',wz(7.6,.74),wz(14.4,.74),f)
    for a,b in((4.5,6.4),(6.4,9.5),(9.5,14.6)): cvx(m,'col',pts('wingIn',lambda c:a-.05<=c.x<=b+.05 and c.y>-15.5),f,0,14)
    m.mats(TX,0); m.save('LiftWingIn')
    le,c,z=wing(14.6); o2=(14.6,le-.45*c,z); f=PART(o2); m=begin('LiftWingOut'); add(m,'wingOut',f); hinge(m,'aileron',wz(15.0,.74),wz(22.8,.74),f); add(m,'TipLamp',f,1); cvx(m,'col',pts('wingOut',lambda c:c.x<24.1),f,0,14); cvx(m,'col_tip',pts('wingOut',lambda c:c.x>23.9),f,0,20); m.mats(TX,1); m.save('LiftWingOut')
    o3=(BX,-3.0,2.7); f=PART(o3); m=begin('LiftBoom'); add(m,'boom',f); cvx(m,'col_a',pts('boom',lambda c:c.y<-5.9),f,0,16); cvx(m,'col_b',pts('boom',lambda c:-6.6<c.y<1.0 and c.z>2.7),f,0,16); m.mats(TX,0); m.save('LiftBoom')
    ct=math.radians(22); FN=lambda h,y:(BX+.30+h*math.sin(ct),y,3.10+h*math.cos(ct)); ch=lambda h:(-5.6-.62*h,5.2-.56*h); hp=lambda h:FN(h,ch(h)[0]-.72*ch(h)[1])
    # the fin's own frame: local x runs up the fin, so the stock surface module steers with it as it would with a wing
    o4=Vector(FN(0,-8.4)); X=Vector((math.sin(ct),0,math.cos(ct))); N=Vector((math.cos(ct),0,-math.sin(ct))); f=lambda v,o=o4:((Vector(v)-o).dot(X),(Vector(v)-o).y,(Vector(v)-o).dot(N))
    m=begin('LiftFin'); add(m,'fin',f); hinge(m,'rudder',hp(.53),hp(4.97),f); cvx(m,'col',pts('fin'),f,0,14); m.mats(TX,0); m.save('LiftFin')
    st=lambda d:(-8.0-.60*d,4.7-.36*d,2.52+.02*d); hs=lambda d:(BX+.5+d,st(d)[0]-.72*st(d)[1],st(d)[2]); o5=(BX+.5,-10.2,2.55); f=PART(o5); m=begin('LiftStab'); add(m,'stab',f); hinge(m,'elev',hs(.73),hs(7.27),f); cvx(m,'col',pts('stab'),f,0,14); m.mats(TX,0); m.save('LiftStab')
    json.dump(dict(wingIn=o,wingOut=o2,boom=o3,fin=[*o4],stab=o5),open(H+'/origins.json','w'))
if W=='misc':
    f=PART((0,0,0)); m=begin('LiftEngine')
    n=24; turn=[(i/n,2*math.pi*i/n) for i in range(n+1)]
    clip(m,'FanSpin',[('fan','m_LocalRotation.y',[(t,math.sin(a/2)) for t,a in turn]),('fan','m_LocalRotation.w',[(t,math.cos(a/2)) for t,a in turn])])
    add(m,'engine',f); add(m,'fan',f); r=math.sqrt(.5)
    cvx(m,'col_pod',[(a*math.cos(t),y,a*math.sin(t)) for y,a in((-1.05,1.0),(.2,1.22),(1.5,1.08)) for t in [2*math.pi*i/14 for i in range(14)]],f,0,0); cvx(m,'col_core',[(a*math.cos(t),y,a*math.sin(t)) for y,a in((-2.4,.4),(-1.0,.76)) for t in [2*math.pi*i/10 for i in range(10)]],f,0,0); bx(m,'col_pylon',-.18,.18,-3.0,.6,1.0,1.9,f)
    # reverser: the clip swings the thrust line forward and outward
    m.node('reverse',f((0,-1.2,0))); A=[(i/12,math.radians(145)*(lambda u:u*u*(3-2*u))(i/12)) for i in range(13)]; clip(m,'Reverser',[('swing','m_LocalRotation.x',[(t,math.sin(a/2)) for t,a in A]),('swing','m_LocalRotation.w',[(t,math.cos(a/2)) for t,a in A])])
    m.node('swing'); rot=look((0,-1,0),(0,0,-1)); m.node('thrustTransform',(0,-1.2,0),rot); m.end(); m.node('smokePoint',(0,-1.8,0),rot); m.end(); m.end(); m.end(); m.node('Intake',f((0,1.6,0)),look((0,1,0),(0,0,-1))); m.end(); m.mats(TX,0); m.save('LiftEngine')
    o=(4.5,0,-2.0); f=PART(o); m=begin('LiftSponson'); add(m,'sponson',f); cvx(m,'col',pts('sponson',lambda c:c.x>4.9 or c.z<-2.55),f,0,18); m.mats(TX,0); m.save('LiftSponson')
    def gear(name,ax,lg,tx,up,lamp=False):
        m=begin(name); m.node('gearAnim'); K=[(i/20,up*(1-(lambda u:u*u*(3-2*u))(i/20))) for i in range(21)]; clip(m,'GearMove',[('move','m_LocalPosition.y',[(2.5*t,v) for t,v in K])])
        m.node('move'); m.node('deployTgt'); m.end(); add(m,lg,UP); 
        if lamp: add(m,'LampF',UP,1)
        m.node('suspensionPivot'); m.node('SteeringPivot'); add(m,ax,UP); m.node('WheelPivot')
        for d in tx: m.node('tyre',UP((d,0,0))); m.n+=m.mesh(M('tyre'),UP); m.end()
        m.end(); m.end(); m.end(); m.end(); m.end()
        m.boxc('legCollider',(0,0,1.12),(.3,.3,.2),UP,26); m.node('WheelCollider',layer=27); m.I(29); m.F(20,.55,0,0,0,0,3,.5,.05,.4,1,.8,.5,1,.2,1,.5,.75,1); m.end()
        if lamp: m.light('headlight',UP((0,.2,.62)),(0,0,0,1),1.5,90,(1,.96,.86,1),50)
        m.mats(TX,1 if lamp else 0); m.save(name)
    gear('LiftGearMain','axle','leg',(-.4,0,.4),.85); gear('LiftGearNose','naxle','nleg',(-.22,.22),.90,True)
if W=='iva':
    J=cab; OY=3; IV=lambda oy:(lambda v:(-v[0],v[2],-(v[1]-oy))); L16=16
    bpy.ops.wm.open_mainfile(filepath=H+'/cockpit.blend'); [(lambda bm:(bm.from_mesh(o.data),bmesh.ops.triangulate(bm,faces=bm.faces),bm.to_mesh(o.data),o.data.uv_layers.new()))(bmesh.new()) for o in bpy.data.objects if o.type=='MESH' and not o.data.uv_layers]; f=IV(OY); m=begin('LiftDeckIVA',20); from mathutils import Quaternion
    for g in('Shell','Trim'): m.node(g,layer=20); m.n+=m.mesh(M(g),f); m.end()
    for g,(c,q) in J['place'].items():
        R=Quaternion(q).to_matrix(); z=f((0,0,0)); d=lambda v:tuple(a-b for a,b in zip(f(v),z)); fw,up=d(R.col[2]),d(R.col[1]); piv=Vector(f(c)); r=Vector(up).cross(Vector(fw)); B=(r,Vector(up),Vector(fw)); loc=lambda v,B=B,piv=piv:tuple((Vector(f(v))-piv).dot(b) for b in B)
        m.node(g,tuple(piv),look(fw,up),layer=20); m.n+=m.mesh(M(g),loc)
        if g.startswith('btn_'): m.I(28); m.B(0); m.F(.082,.052,.03); m.F(0,0,0)
        m.end()
    bm=bmesh.new(); bm.from_mesh(M('Shell')); bmesh.ops.triangulate(bm,faces=bm.faces); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.001); bm.verts.index_update(); col(m,'shellCollider',bm,f,0,16); bm.free()
    for n,c,s in J['col']: m.boxc(n,c,s,f,16)
    sx0,sx1,sy0,sy1=STAIR; ex=.25          # stairs as one smooth slope
    cvx(m,'c_stairs',[(x,y,z) for x in(sx0,sx1) for y,z in((sy0-.28,FL),(sy1,FD),(sy1,FD-.35),(sy0+.3,FL-.05))],f,16,0)
    y0,y1,z0,z1=CREWD; W_=O((y0+y1)/2,264)[0]
    for a,b,c,d,e,g in((W_-.3,-2.2,y0-.12,y0,z0,z1),(W_-.3,-2.2,y1,y1+.12,z0,z1),(W_-.3,W_+.12,y0,y1,z0,z1+.1),(W_-.3,-2.2,y0,y1,z0-.12,z0)): bx(m,'c_crewway',a,b,c,d,e,g,f,16)
    x0,x1,dz0,dz1=DOORB
    for a,b,c,e in((-3.9,x0,FL,HC),(x1,3.9,FL,HC),(x0,x1,dz1,HC)): bx(m,'c_bulk',a,b,-.02,.07,c,e,f,16)
    bx(m,'c_sill',x0,x1,-.06,.12,FL-.15,FL,f,16); bx(m,'c_front',-2.5,2.5,6.9,7.2,FD,2.6,f,16)
    for n,x,y,yaw,fl in J['seats']: a=math.radians(yaw); m.node(n,f((x,y,fl+.22)),look(tuple(p-q for p,q in zip(f((-math.sin(a),math.cos(a),0)),f((0,0,0)))),(0,1,0)),layer=16); m.end()
    for p,i,r in(((0,5.0,1.75),.55,3.6),((-.6,3.4,1.9),.6,3.8),((-.6,1.4,1.9),.5,3.6),((-.6,1.7,-.25),.65,4.2),((-2.6,2.3,-.35),.4,2.6)): m.light('cabinLight',f(p),(0,0,0,1),i,r,(1,.95,.86,1),0)
    m.mats('LiftDeck',0); m.save('LiftDeckIVA')
    # hold: invisible walls only; the real hold and vehicles are seen through it
    def inv(name,y1,y0,end):
        m=begin(name,20); f=IV(0); 
        bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); [setattr(v,'co',Vector((v.co.x*2*HW,(y1+y0)/2+v.co.y*(y1-y0),(FL+HC)/2+v.co.z*(HC-FL)))) for v in bm.verts]
        bmesh.ops.delete(bm,geom=[q for q in bm.faces if abs(q.normal.y)>.5],context='FACES_ONLY'); bmesh.ops.reverse_faces(bm,faces=bm.faces); bmesh.ops.triangulate(bm,faces=bm.faces); bm.verts.index_update(); col(m,'shellCollider',bm,f,0,16); bm.free()
        bx(m,'c_floor',-4,4,y0,y1,FL-.4,FL,f,16); bx(m,'c_roof',-4,4,y0,y1,HC,HC+.3,f,16)
        for s in(1,-1): bx(m,'c_side',s*(HW-.30),s*(HW+.3),y0,y1,FL,HC,f,16)
        if end: bx(m,'c_end',-4,4,y0-.3,y0,FL,HC,f,16)
        m.save(name)
    inv('LiftHoldIVA',2.5,-2.5,False); inv('LiftTailIVA',0,-.7,True)
