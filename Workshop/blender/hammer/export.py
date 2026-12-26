"""Writes the Thunderhead's .mu files. args: -- outdir"""
import sys,os; H=os.path.dirname(os.path.abspath(__file__))
src=open(H+'/../truck/export.py',encoding='utf-8-sig').read(); src=src[:src.index('# ---------------- truck body')].replace("json.load(open(H+'/dims.json'))","{}").replace("json.load(open(H+'/cabin.json'))","{}"); exec(src)
_M=M; sys.path[:0]=[H,H+'/..']; from shape import *; M=_M; import bmesh; from mathutils import Quaternion
L=open(H+'/../airlifter/export.py',encoding='utf-8-sig').read(); exec(L[L.index('def add(m,g'):L.index('pts=lambda')]); pts=lambda g,t=lambda c:True:[tuple(v.co) for v in M(g).vertices if t(v.co)]
TX='Hammer'; bpy.ops.wm.open_mainfile(filepath=H+'/hammer.blend'); [setattr(o,'location',(0,0,0)) for o in bpy.data.objects]; OR=dict(body=ORG)
f=PART(ORG); m=begin('HamBody'); add(m,'Body',f); ring=lambda y,us:[(s*sec(y,u)[0],y,sec(y,u)[1]) for u in us for s in(1,-1)]; A_=(0,.4,.7,1,1.5,2,2.4,3)
for i,ys in enumerate(((7.3,6.0,4.6),(4.6,3.0,1.9),(1.1,-1.0),(-1.0,-3.2),(-3.2,-5.7))): cvx(m,f'col{i}',[p for y in ys for p in ring(y,A_)],f,0,8)
cvx(m,'col_canopy',[(q*w,y,z) for y in(5.0,4.2,3.4,2.6,1.9) for w,h,_ in[curve(CP,y)] for q,z in((1,up(w,y)),(-1,up(w,y)),(.6,curve(TAB,y)[2]+h*.85),(-.6,curve(TAB,y)[2]+h*.85))],f,0,6)
for s in(1,-1):
    cvx(m,'col_intake',[(s*x,y,z) for y in(2.4,1.0) for x,z in((.72,-.5),(1.33,-.5),(1.35,.46),(.75,.46))],f,0,0); cvx(m,'col_glove',[(s*x,y,WA[2]+k*.08) for x,y in GLV for k in(1,-1)],f,0,0); cvx(m,'col_boom',[(s*(1.24+a*.14),y,.12+b*.22) for y in(-3.2,-6.8) for a in(1,-1) for b in(1,-1)],f,0,0)
    cvx(m,'col_eng',[(s*EX+R*math.cos(a),y,EZ+R*math.sin(a)) for y,R in((-5.6,.44),(-6.65,.36)) for a in[math.pi*i/4 for i in range(8)]],f,0,0)
q=look((1,0,0),(0,0,-1)); m.caps('airlock',f((-.95,4.2,-.05)),q,.28,.7,'Airlock'); m.caps('ladder',f((-.80,4.2,-.45)),q,.26,1.4,'Ladder')
d=look((0,1,0),(0,0,-1)); r=look((0,-1,0),(0,0,-1))
for s in(1,-1): m.node('Gimbal',f((s*EX,-5.9,EZ))); m.node('thrustTransform',(0,-.75,0),r); m.end(); m.end(); m.node('smokePoint',f((s*EX,-6.7,EZ)),r); m.end()
m.node('Intake',f((1.04,2.5,0)),d); m.end(); m.mats(TX,0); m.save('HamBody')
# ---- wing: everything hangs on a node at the pivot
o=(1.40,-.45,.22); OR['wing']=o; f0=PART(o); pv=f0(PIV); f=lambda v:tuple(a-b for a,b in zip(f0(v),pv)); m=begin('HamWing'); m.node('Swing',pv)
hp=lambda s,k=.75:(WA[0]+s,(lambda a,b:a-k*(a-b))(WP[0][1]+(WP[1][1]-WP[0][1])*s/4.8,WP[0][2]+(WP[1][2]-WP[0][2])*s/4.8),WA[2])
add(m,'Wing',f); hinge(m,'Flap',hp(.75),hp(4.4),f)
for a,b in((.6,2.6),(2.6,4.8)): cvx(m,'col',[(WA[0]+s,hp(s,t)[1],WA[2]+k*h*(1-.12*s)) for s in(a,b) for t,h in((.01,.03),(.3,.09),(.75,.05),(.99,.015)) for k in(1,-1)],f,0,6)
m.end(); m.mats(TX,0); m.save('HamWing')
o=(1.24,-4.55,.34); OR['fin']=o; ct=math.radians(CANT); X=Vector((math.sin(ct),0,math.cos(ct))); N_=Vector((math.cos(ct),0,-math.sin(ct))); o4=Vector(o); f=lambda v,o=o4:((Vector(v)-o).dot(X),(Vector(v)-o).y,(Vector(v)-o).dot(N_))
fp=lambda h:(FA[0]+h*math.sin(ct),(lambda a,b:a-.71*(a-b))(FP[0][1]+(FP[1][1]-FP[0][1])*h/2.15,FP[0][2]+(FP[1][2]-FP[0][2])*h/2.15),FA[2]+h*math.cos(ct)); m=begin('HamFin'); add(m,'Fin',f); hinge(m,'Rudder',fp(.25),fp(1.75),f); cvx(m,'col',pts('Fin',lambda c:c.z>.42),f,0,14); m.mats(TX,0); m.save('HamFin')
o=(1.40,SPIV,.02); OR['stab']=o; f=PART(o); m=begin('HamStab'); hinge(m,'Stab',o,(o[0]+1,o[1],o[2]),f); cvx(m,'col',pts('Stab',lambda c:c.x>1.5),f,0,14); m.mats(TX,0); m.save('HamStab')
def gear(name,g,P,W_,R,doors,lamp=False,dz=None):
    P=Vector(P); W_=Vector(W_); oz=GZ ; f=lambda v:(v[0]-W_.x,v[2]-oz,v[1]-W_.y); p=f(P); g2=lambda v:tuple(a-b for a,b in zip(f(v),p)); m=begin(name); m.node('gearAnim')
    e=lambda u:u*u*(3-2*u); fold=[(i/24,-math.radians(90)/2*(1-e(min(1,max(0,(i/24-.22)/.78))))) for i in range(25)]; dr=[(i/24,math.radians(95)/2*e(min(1,(i/24)/.25))) for i in range(25)]
    cv=[('move','m_LocalRotation.x',[(3.2*t,math.sin(a)) for t,a in fold]),('move','m_LocalRotation.w',[(3.2*t,math.cos(a)) for t,a in fold])]
    for d_,s_,_ in doors: cv+=[(d_,'m_LocalRotation.z',[(3.2*t,s_*math.sin(a)) for t,a in dr]),(d_,'m_LocalRotation.w',[(3.2*t,math.cos(a)) for t,a in dr])]
    clip(m,'GearMove',cv)
    for d_,s_,x in doors: h=f((x,P.y+.4,dz if dz is not None else lo(x,P.y+.4))); m.node(d_,h); m.n+=m.mesh(M(d_),f,0,h); m.end()
    m.node('move',p); m.node('deployTgt',g2(W_)); m.end(); m.node(g+'Leg'); m.n+=m.mesh(M(g+'Leg'),g2); m.end()
    if lamp: m.node('LampF'); m.n+=m.mesh(M('LampF'),g2,1); m.end(); m.light('headlight',g2((0,P.y+.13,-.86)),(0,0,0,1),2.0,160,(1,.96,.86,1),46)
    w0=f(W_); fw=lambda v:tuple(a-b for a,b in zip(f(v),w0)); m.node('suspensionPivot',g2(W_)); m.node('SteeringPivot'); m.node(g+'Axle'); m.n+=m.mesh(M(g+'Axle'),fw); m.end(); m.node('WheelPivot'); m.node('tyre'); m.n+=m.mesh(M(g+'Tyre'),fw); m.end(); m.end(); m.end(); m.end(); m.end(); m.end()
    m.node(g+'Well'); m.n+=m.mesh(M(g+'Well'),f); m.end()
    m.boxc('legCollider',(P.x,P.y,P.z-.15),(.2,.2,.2),f,26); m.node('WheelCollider',f(W_),layer=27); m.I(29); m.F(20,R,0,0,0,0,3,.5,.05,.4,1,.8,.5,1,.2,1,.5,.75,1); m.end(); m.mats(TX,1 if lamp else 0); m.save(name)
gear('HamGearR','MR',MP,MW,MR,[('MRDoor',1,1.12)]); gear('HamGearL','ML',(-MP[0],*MP[1:]),(-MW[0],*MW[1:]),MR,[('MLDoor',-1,-1.12)]); gear('HamGearN','N',NP,NW,NR,[('NDoorR',1,.21),('NDoorL',-1,-.21)],True)
OR['gear']=dict(R=(*MW[:2],GZ),L=(-MW[0],MW[1],GZ),N=(*NW[:2],GZ)); json.dump(OR,open(H+'/origins.json','w')); print('EXPORT ok')
