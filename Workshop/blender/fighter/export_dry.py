"""Writes the fighter's .mu files. args: outdir ext|iva"""
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); W=sys.argv[sys.argv.index('--')+2]
src=open(H+'/../truck/export.py',encoding='utf-8-sig').read(); src=src[:src.index('# ---------------- truck body')].replace("json.load(open(H+'/dims.json'))","{}").replace("json.load(open(H+'/cabin.json'))","{}").replace("tx=='Cabin'","tx=='FtrCab'"); exec(src)
sys.path[:0]=[H,H+'/..']; from shape import *; import bmesh; from mathutils import Quaternion
L=open(H+'/../airlifter/export.py',encoding='utf-8-sig').read(); exec(L[L.index('def add(m,g'):L.index('pts=lambda')])
pts=lambda g,t=lambda c:True:[tuple(v.co) for v in M(g).vertices if t(v.co)]
if W=='ext':
    TX='Fighter'; bpy.ops.wm.open_mainfile(filepath=H+'/quick.blend'); [o.data.uv_layers.new(name='u') for o in bpy.data.objects if o.type=='MESH' and not o.data.uv_layers]
    for o in bpy.data.objects:
        if o.type=='MESH': b_=bmesh.new(); b_.from_mesh(o.data); bmesh.ops.triangulate(b_,faces=b_.faces); b_.to_mesh(o.data); b_.free()
    [setattr(o,'location',(0,0,0)) for o in bpy.data.objects]; OR={}
    ON=(0,JN*S,0); OB=(0,-.70,0); OT=(0,JT*S,0); OR.update(nose=ON,body=OB,tail=OT)
    f=PART(ON); m=begin('FtrNose'); add(m,'Nose',f); add(m,'Canopy',f)
    for a,b in((2.6,4.2),(4.2,5.8),(5.8,7.95)): cvx(m,'col',[(q*x*S,y*S,z*S) for y in(a,b) for u in(0,.3,.6,1,2,3) for x,z in(section(FORE,y,u),) for q in(1,-1)],f,0,8)
    cvx(m,'col_can',pts('Canopy'),f,0,16)
    q=look((1,0,0),(0,0,-1)); m.caps('airlock',f((-.95,2.75,.35)),q,.30,.8,'Airlock'); m.caps('ladder',f((-.80,2.75,-.45)),q,.28,2.0,'Ladder')
    m.mats(TX,0); m.save('FtrNose')
    f=PART(OB); m=begin('FtrBody'); add(m,'Body',f)
    # both doors swing on their outer edges
    Kd=[(i/12,(lambda u:u*u*(3-2*u))(i/12)*math.radians(97)/2) for i in range(13)]; cv=[]
    for g,q in(('doorR',1),('doorL',-1)): cv+=[(g,'m_LocalRotation.y',[(1.6*t,-q*math.sin(a)) for t,a in Kd]),(g,'m_LocalRotation.w',[(1.6*t,math.cos(a)) for t,a in Kd])]
    m.node('bays'); clip(m,'BayDoors',cv)
    for g,q in(('doorR',1),('doorL',-1)): p=f((q*BX*S,0,belly(BX*S,-1.5))); add(m,g,f,0,p,p)
    m.end()
    zr=BZ*S; zb=-.50
    sec=lambda y,us,t:[(q*x*S,y*S,z*S) for u in us for x,z in(section(t,y,u),) for q in(1,-1)]
    cvx(m,'col_top',[p for y in(2.6,.2) for p in sec(y,(0,.3,.6,1,2,3),FORE)],f,0,8); cvx(m,'col_front',[p for y in(2.6,.2) for p in sec(y,(.8,1,2),WIDE)]+[(q*.5,y*S,zr) for q in(1,-1) for y in(2.6,.2)],f,0,8)
    cvx(m,'col_roof',[p for y in(.2,-2,JT) for p in sec(y,(0,.3,.6,1),WIDE)]+[(q*1.2,y*S,zr+.01) for q in(1,-1) for y in(.2,JT)],f,0,8)
    for q in(1,-1): cvx(m,'col_side',[(q*a,y,z) for y in(BY0*S,BY1*S) for a,z in((BX*S+.01,zr),(BX*S+.01,-.47),(.86,-.44),(1.25,zr))],f,0,0)
    for x in(-.56,-.19,.19,.56): bx(m,'col_rail',x*S-.03,x*S+.03,-3.0,-.30,zr-.075,zr,f)
    d=look((0,1,0),(0,0,-1)); m.node('Intake',f((0,2.6,0)),d); m.end(); m.mats(TX,0); m.save('FtrBody')
    f=PART(OT); m=begin('FtrTail'); add(m,'Tail',f); cvx(m,'col',[p for y in(JT,-5.2,-5.9) for p in sec(y,(0,.3,.6,1,2,3),WIDE)],f,0,8)
    for q in(1,-1): cvx(m,'col_boom',[(q*x*S,y*S,z*S) for x,y,z in((1.2,-4.5,.1),(1.6,-4.5,0),(1.2,-4.5,-.22),(1.32,-6.7,.07),(1.48,-6.7,0),(1.32,-6.7,-.1))],f,0,0)
    m.mats(TX,0); m.save('FtrTail')
    # engine: the baked nozzle pair is split, the right one is used for both sides
    me=M('Nozzle'); bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.x<0],context='VERTS'); n1=bpy.data.meshes.new('Noz1'); 
    bm.to_mesh(n1); bm.free(); n1.set_sharp_from_angle(angle=math.radians(25)); o=bpy.data.objects.new('Noz1',n1); bpy.context.collection.objects.link(o)
    OE=(.60*S,-5.55*S,0); OR['engine']=OE; f=PART(OE); m=begin('FtrEngine'); add(m,'Noz1',f); bx(m,'col',OE[0]-.36,OE[0]+.36,-6.7*S,-5.6*S,-.24,.24,f); r=look((0,-1,0),(0,0,-1))
    m.node('Gimbal',(0,-.85,0)); m.node('thrustTransform',(0,-.1,0),r); m.end(); m.end(); m.node('smokePoint',(0,-.75,0),r); m.end(); m.mats(TX,0); m.save('FtrEngine')
    o=tuple(S*q for q in WA); OR['wing']=o; f=PART(o); m=begin('FtrWing'); add(m,'Wing',f); wp=lambda s,c:on(WP,WA,s,c,None,DIH)
    hinge(m,'Flap',wp(.56,.765),wp(1.99,.765),f); hinge(m,'Aileron',wp(2.01,.765),wp(3.34,.765),f)
    # the slat's axis is turned round, so the same command droops it nose down
    a,b=Vector(f(wp(.36,.10))),Vector(f(wp(3.74,.10))); X=(a-b).normalized(); Zp=Vector((0,0,1)); Zp=(Zp-X*Zp.dot(X)).normalized(); Yy=Zp.cross(X); qq=Matrix((X,Yy,Zp)).transposed().to_quaternion(); loc=lambda v:tuple((Vector(f(v))-a).dot(k) for k in(X,Yy,Zp)); m.node('Slat',tuple(a),(qq.x,qq.y,qq.z,qq.w)); m.n+=m.mesh(M('Slat'),loc); m.end()
    cvx(m,'col',pts('Wing'),f,0,14); m.mats(TX,0); m.save('FtrWing')
    ct=math.radians(CANT); o4=Vector([S*q for q in FA])+Vector((0,-3.7*S,0)); X=Vector((math.sin(ct),0,math.cos(ct))); N=Vector((math.cos(ct),0,-math.sin(ct))); f=lambda v,o=o4:((Vector(v)-o).dot(X),(Vector(v)-o).y,(Vector(v)-o).dot(N)); OR['fin']=tuple(o4)
    m=begin('FtrFin'); add(m,'Fin',f); hinge(m,'Rudder',on(FP,FA,.13,.71,CANT),on(FP,FA,1.84,.71,CANT),f); cvx(m,'col',pts('Fin'),f,0,14); m.mats(TX,0); m.save('FtrFin')
    o=(S*SA_[0],-5.25*S,S*SA_[2]); OR['stab']=o; f=PART(o); m=begin('FtrStab'); hinge(m,'Stab',o,(o[0]+1,o[1],o[2]),f); cvx(m,'col',pts('Stab'),f,0,14); m.mats(TX,0); m.save('FtrStab')
    def gear(name,g,P,W_,R,doors,lamp=False):
        P=Vector(P); W_=Vector(W_); f=lambda v:(v[0]-W_.x,v[2]-W_.z,v[1]-W_.y); p=f(P); g2=lambda v:tuple(a-b for a,b in zip(f(v),p)); m=begin(name); m.node('gearAnim')
        e=lambda u:u*u*(3-2*u); fold=[(i/24,-math.radians(90)/2*(1-e(min(1,max(0,(i/24-.22)/.78))))) for i in range(25)]; dr=[(i/24,math.radians(95)/2*e(min(1,(i/24)/.25))) for i in range(25)]
        cv=[('move','m_LocalRotation.x',[(2.5*t,math.sin(a)) for t,a in fold]),('move','m_LocalRotation.w',[(2.5*t,math.cos(a)) for t,a in fold])]
        for d_,s_,_ in doors: cv+=[(d_,'m_LocalRotation.z',[(2.5*t,s_*math.sin(a)) for t,a in dr]),(d_,'m_LocalRotation.w',[(2.5*t,math.cos(a)) for t,a in dr])]
        clip(m,'GearMove',cv)
        for d_,s_,x in doors: h=f((x,P.y+.6,belly(x,P.y+.6))); m.node(d_,h); m.n+=m.mesh(M(d_),f,0,h); m.end()
        m.node('move',p); m.node('deployTgt',g2(W_)); m.end(); m.node(g+'Leg'); m.n+=m.mesh(M(g+'Leg'),g2); m.end()
        if lamp: m.node('LampF'); m.n+=m.mesh(M('LampF'),g2,1); m.end(); m.light('headlight',g2((0,P.y+.12,-.62)),(0,0,0,1),1.8,120,(1,.96,.86,1),46)
        m.node('suspensionPivot',g2(W_)); m.node('SteeringPivot'); m.node(g+'Axle'); m.n+=m.mesh(M(g+'Axle'),f); m.end(); m.node('WheelPivot'); m.node('tyre'); m.n+=m.mesh(M(g+'Tyre'),f); m.end(); m.end(); m.end(); m.end(); m.end(); m.end()
        m.node(g+'Well'); m.n+=m.mesh(M(g+'Well'),f); m.end()
        m.boxc('legCollider',(P.x,P.y,-.55),(.16,.16,.16),f,26); m.node('WheelCollider',layer=27); m.I(29); m.F(20,R,0,0,0,0,3,.5,.05,.4,1,.8,.5,1,.2,1,.5,.75,1); m.end(); m.mats(TX,1 if lamp else 0); m.save(name)
    gear('FtrGearR','MR',MP,MW,MR,[('MRDoor',1,1.03)]); gear('FtrGearL','ML',(-MP[0],*MP[1:]),(-MW[0],*MW[1:]),MR,[('MLDoor',-1,-1.03)]); gear('FtrGearN','N',NP,NW,NR,[('NDoorR',1,.18),('NDoorL',-1,-.18)],True)
    OR['gear']=dict(R=MW,L=(-MW[0],*MW[1:]),N=NW); json.dump(OR,open(H+'/origins.json','w'))
if W=='iva':
    J=json.load(open(H+'/cockpit.json')); bpy.ops.wm.open_mainfile(filepath=H+'/cockpit.blend'); f=lambda v:(-v[0],v[2],-(v[1]-JN*S)); m=begin('FtrIVA',20)
    for g in('Shell','Trim','seatP'): m.node(g,layer=20); m.n+=m.mesh(M(g),f); m.end()
    m.node('SeatP',f(SEAT),look((0,0,-1),(0,1,0)),layer=16); m.end()
    for g,(c,q) in J['place'].items():
        if g in('stick','throttle'): p=f(c); m.node(g,p,layer=20); m.n+=m.mesh(M(g),f,0,p); m.end(); continue
        R=Quaternion(q).to_matrix(); d=lambda v:Vector((-v[0],v[2],-v[1])); fw,up=d(R.col[2]),d(R.col[1]); piv=Vector(f(c)); r=up.cross(fw); B=(r,up,fw); loc=lambda v,B=B,piv=piv:tuple((Vector(f(v))-piv).dot(k) for k in B)
        m.node(g,tuple(piv),look(fw,up),layer=20); m.n+=m.mesh(M(g),loc); m.I(28); m.B(0); m.F(.085,.052,.03); m.F(0,0,0); m.end()
    m.light('cabinLight',f((0,3.0,.60)),(0,0,0,1),.8,1.6,(1,.95,.86,1),0); m.mats('FtrCab',0); m.save('FtrIVA')
