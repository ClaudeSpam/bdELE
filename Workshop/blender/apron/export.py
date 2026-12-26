"""Writes the apron vehicles. args: -- outdir tug|fire|helo"""
import sys,os,math; H1=os.path.dirname(os.path.abspath(__file__)); W=sys.argv[sys.argv.index('--')+2]
src=open(H1+'/../truck/export.py',encoding='utf-8-sig').read(); src=src[:src.index('# ---------------- truck body')].replace("json.load(open(H+'/dims.json'))","{}").replace("json.load(open(H+'/cabin.json'))","{}"); exec(src)
import bmesh; L=open(H1+'/../airlifter/export.py',encoding='utf-8-sig').read(); exec(L[L.index('def add(m,g'):L.index('def clip(')])
bpy.ops.wm.open_mainfile(filepath=f'{H1}/{W}.blend'); [setattr(o,'location',(0,0,0)) for o in bpy.data.objects]
FWD=look((0,1,0),(0,0,-1)); rel=lambda p:lambda v:(v[0]-p[0],v[2]-p[2],v[1]-p[1])       # node axes: x right, y up, z forward
def nd(m,name,pos,rot=(0,0,0,1),g=None,f=None,mat=0):
    m.node(name,pos,rot)
    if g: m.n+=m.mesh(M(g),f,mat)
def dn(m,k=1): [m.end() for _ in range(k)]
def door(m,n,f,s,x,y,z,low): q=look((-s,0,0),(0,0,-1)); m.caps('airlock'+n,f((s*x,y,z)),q,.30,.76,'Airlock'); m.caps('ladder'+n,f((s*(x-.12),y,(z+low)/2-.2)),q,.25,z-low+.5,'Ladder')
if W=='tug':
    f=PART((0,0,.60)); m=begin('Tug'); add(m,'Body',f); add(m,'LampF',f,1); add(m,'LampR',f,2)
    for s,n in((1,'ArmR'),(-1,'ArmL')): p=f((s*.52,-.95,0)); m.node(n,p); m.n+=m.mesh(M(n),f,0,p); m.end()
    m.boxc('col_front',(0,1.25,.66),(2.6,3.35,.70),f); [m.boxc('col_prong',(s*.98,-1.65,.66),(.68,2.5,.70),f) for s in(1,-1)]; m.boxc('col_cab',(-.67,1.15,1.28),(1.08,2.2,.56),f); m.boxc('col_engine',(.6,.65,1.12),(1.14,1.7,.22),f)
    door(m,'Left',f,-1,1.62,.9,1.25,.3); [m.light('headlight',f((s*1.0,2.98,.62)),look((s*.05,1,.05),(0,0,-1)),1.6,60,(1,.95,.82,1),65) for s in(1,-1)]; m.mats('Tug',2); m.save('Tug')
if W=='fire':
    f=PART((0,0,1.2)); m=begin('FireTruck'); add(m,'Body',f); add(m,'LampF',f,1); add(m,'LampR',f,2)
    y,p,h=(0,-2.95,2.70),(0,-2.95,3.05),(0,2.6,3.05); nd(m,'boomYaw',f(y),FWD,'boomYaw',rel(y)); nd(m,'boomPitch',rel(y)(p),g='boomPitch',f=rel(p)); nd(m,'boomExt',(0,0,0),g='boomExt',f=rel(p)); nd(m,'boomHead',rel(p)(h),g='boomHead',f=rel(h)); nd(m,'boomMouth',(0,.03,.80)); dn(m,5)
    y,p=(0,4.26,.95),(0,4.26,1.10); nd(m,'monYaw',f(y),FWD,'monYaw',rel(y)); nd(m,'monPitch',rel(y)(p),g='monPitch',f=rel(p)); nd(m,'monMouth',(0,.08,.60)); dn(m,3)
    hull(m,'col_body',['Body'],f,lambda c:abs(c.x)<1.23 and .7<c.z<2.67 and c.y<4.3); m.boxc('col_bumper',(0,4.22,.70),(2.36,.28,.30),f)
    for s,n in((-1,'Left'),(1,'Right')): door(m,n,f,s,1.55,2.13,1.7,.4)
    [m.light('headlight',f((s*.92,4.30,.92)),look((s*.04,1,.04),(0,0,-1)),2,90,(1,.96,.86,1),60) for s in(1,-1)]; m.mats('FireTruck',2); m.save('FireTruck')
if W=='helo':
    O=(0,0,2.2); f=PART(O); m=begin('HeavyLift'); add(m,'Hull',f); a=math.radians(10.5); c,s_=math.cos(a),math.sin(a); hg=(0,-3.55,.75)
    lev=lambda v:(v[0],(v[1]-hg[1])*c+(v[2]-hg[2])*s_,-(-(v[1]-hg[1])*s_+(v[2]-hg[2])*c)); m.node('Ramp',f(hg)); m.n+=m.mesh(M('ramp'),lev); bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); [setattr(v,'co',Vector((v.co.x*2.4,-2+v.co.y*3.9,-.03+v.co.z*.1))) for v in bm.verts]; bmesh.ops.triangulate(bm,faces=bm.faces); bm.verts.index_update(); col(m,'col_ramp',bm,lambda v:(v[0],v[1],-v[2]),1,0); bm.free(); m.end()
    R=(0,1,6.5); r0=.40; N=7; m.node('rotorMount',f(R),FWD); nd(m,'rotor',(0,0,0),g='rotor',f=rel(R))
    for i in range(N): t=-2*math.pi*i/N; m.node(f'blade{i}',(r0*math.sin(t),0,r0*math.cos(t)),(0,math.sin(t/2),0,math.cos(t/2))); m.n+=m.mesh(M('blade'),lambda v:(-(v[1]-R[1]),v[2]-R[2],v[0]-r0)); m.end()
    dn(m,2)
    T=(-.42,-14.0,7.45); X=Vector((-1,0,-.36)).normalized(); Z=Vector((0,1,0)); Y=Z.cross(X); q=Matrix((X,Y,Z)).transposed().to_quaternion(); tp=Vector(f(T)); m.node('fan',tuple(tp),(q.x,q.y,q.z,q.w)); m.n+=m.mesh(M('tailRotor'),lambda v:tuple((Vector(f(v))-tp).dot(k) for k in(X,Y,Z))); m.end()
    for s,n in((1,'R'),(-1,'L')): p=(2.2,-1.75,1.05); w=(2.2,-1.75,.42); nd(m,'leg'+n,f((s*2.2,-1.75,1.05)),FWD,'legR',rel(p)); nd(m,'wheel'+n,rel(p)(w),g='wheelR',f=rel(w)); dn(m,2)
    p=(0,6.75,1.1); w=(0,6.75,.34); nd(m,'legT',f(p),FWD,'legT',rel(p)); nd(m,'wheelT',rel(p)(w),g='wheelT',f=rel(w)); dn(m,2)
    for i,(p,o) in enumerate((((1.62,-1.5,2.62),(1,0,0)),((-1.62,-1.5,2.62),(-1,0,0)),((1.22,-3.35,1.50),(0,-1,0)))): nd(m,f'gunYaw{i}',f(p),look(o,(0,0,-1)),'gunYaw',rel((0,0,0))); nd(m,f'gunPitch{i}',(0,0,0),g='gunPitch',f=rel((0,0,0))); nd(m,f'gunFire{i}',(0,.02,1.36)); dn(m); nd(m,f'gunEject{i}',(.12,0,.1),(0,.7071,0,.7071)); dn(m,3)
    m.node('camTransform',f((0,8.86,.80)),FWD); m.end(); m.node('cmTransform',f((0,-10.5,3.7)),look((0,-1,.6),(0,0,-1))); m.end(); m.node('effectsTransform',f((0,-10.5,3.7)),look((0,-1,.6),(0,0,-1))); m.end()
    bx(m,'col_floor',-1.42,1.42,-3.6,5.3,.66,.83,f); bx(m,'col_roof',-1.6,1.6,-6.6,5.3,4.08,4.45,f); bx(m,'col_engine',-1.55,1.55,-2.2,3.6,4.45,5.25,f)
    for s in(1,-1): bx(m,'col_side',*sorted((s*1.43,s*1.70)),-3.6,5.3,.80,4.08,f); cvx(m,'col_rear',[(s*x,y,z) for x in(1.36,1.66) for y,z in((-3.6,.80),(-3.6,4.1),(-6.9,2.8),(-6.9,4.4))],f,0,0); bx(m,'col_sponson',*sorted((s*1.7,s*2.70)),-3.7,3.6,.80,1.70,f)
    HV=[tuple(v.co) for v in M('Hull').vertices]; coarse=lambda t,g=.35:list({tuple(round(a/g) for a in c):c for c in HV if t(*c)}.values())
    cvx(m,'col_nose',coarse(lambda x,y,z:5.3<y<9.65 and z<4.5 and (abs(x)>.6 or z>2.2 or z<1.2)),f,0,16); cvx(m,'col_boom',coarse(lambda x,y,z:-12.9<y<-7.0 and z<5.3 and abs(x)<1.5),f,0,16); bx(m,'col_fin',-.17,.17,-14.2,-12.2,5.0,7.9,f); bx(m,'col_tailplane',.1,2.9,-14.6,-13.4,7.6,8.2,f)
    door(m,'Right',f,1,2.02,4.35,2.0,.3); door(m,'Left',f,-1,2.02,4.35,2.0,.3)
    [m.light('headlight',f((s*.55,8.2,1.0)),look((s*.03,1,.22),(0,0,-1)),2.4,160,(1,.96,.88,1),55) for s in(1,-1)]; [m.light('headlight',f((0,y,3.8)),(0,0,0,1),.8,7,(1,.93,.80,1),0) for y in(2.8,-1.6)]
    m.mats('HeavyLift',0); m.save('HeavyLift')
