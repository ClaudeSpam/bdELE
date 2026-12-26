"""Writes the Umbra's .mu files. args: -- outdir"""
import sys,os; H=os.path.dirname(os.path.abspath(__file__))
src=open(H+'/../truck/export.py',encoding='utf-8-sig').read(); src=src[:src.index('# ---------------- truck body')].replace("json.load(open(H+'/dims.json'))","{}").replace("json.load(open(H+'/cabin.json'))","{}"); exec(src)
_M=M; sys.path[:0]=[H,H+'/..']; from shape import *; M=_M; import bmesh; from mathutils import Quaternion
L=open(H+'/../airlifter/export.py',encoding='utf-8-sig').read(); exec(L[L.index('def add(m,g'):L.index('pts=lambda')])
TX='Umbra'; bpy.ops.wm.open_mainfile(filepath=H+'/umbra.blend'); [setattr(o,'location',(0,0,0)) for o in bpy.data.objects]; OR=dict(body=ORG)
f=PART(ORG); m=begin('UmbBody'); add(m,'Body',f)
Kd=[(i/12,(lambda u:u*u*(3-2*u))(i/12)*math.radians(92)/2) for i in range(13)]; cv=[]
D=(('doorOR',1,BX1),('doorIR',-1,BX0),('doorOL',-1,-BX1),('doorIL',1,-BX0))
for g,q,x in D: cv+=[(g,'m_LocalRotation.y',[(2.2*t,-q*math.sin(a)) for t,a in Kd]),(g,'m_LocalRotation.w',[(2.2*t,math.cos(a)) for t,a in Kd])]
m.node('bays'); clip(m,'BayDoors',cv)
for g,q,x in D: p=f((x,0,lo(x,0))); add(m,g,f,0,p,p)
m.end()
pt=lambda xs_,ys_,fn:[(s*x,y,fn(x,y)) for s in(1,-1) for x in xs_ for y in ys_ if le(x)+.01>=y>=te(x)-.01]
both=lambda X,Y:pt(X,Y,up)+pt(X,Y,lo)
one=lambda X,Y,s:[(s*x,y,fn(x,y)) for fn in(up,lo) for x in X for y in Y(x)]
cvx(m,'col_nose',[(0,NOSE,0)]+both((0,.5,1.2,2.0),(5.4,4.8,3.9,3.0,2.45)),f,0,8)
cvx(m,'col_roof',pt((0,.5,1.2),(2.5,1,-1,-2.7),up)+[(s*1.25,y,BZ+.04) for s in(1,-1) for y in(2.5,-2.7)],f,0,8)
cvx(m,'col_keel',[(s*(BX0-.01),y,z) for s in(1,-1) for y in(BY0,BY1) for z in(BZ,lo(0,y))],f,0,0)
cvx(m,'col_tail',both((0,1.0,2.0),(-2.75,-3.4,-4.2,-4.9)),f,0,8)
for s in(1,-1):
    cvx(m,'col_side',one((BX1+.02,2.6,XJ),lambda x:(min(le(x),2.45),.8,-1,-2.6,max(te(x),-4.5)),s),f,0,8)
    cvx(m,'col_hood',[(s*(EN+q),y,up(EN,y)+z) for q,z in((-.8,0),(-.6,.38),(.6,.38),(.8,0)) for y in(1.6,.2,-1.0)]+[(s*(EN+q),-2.3,up(EN,-2.3)+.05) for q in(-.7,.7)],f,0,8)
q=look((1,0,0),(0,0,-1)); m.caps('airlock',f((-.95,3.95,-1.15)),q,.30,.8,'Airlock'); m.caps('ladder',f((-.80,3.95,-1.20)),q,.28,1.1,'Ladder')
d=look((0,1,0),(0,0,-1)); r=look((0,-1,0),(0,0,-1)); m.node('Intake',f((0,3,.3)),d); m.end()
for s in(1,-1): m.node('thrustTransform',f((s*EN,HY1-.2,.10)),r); m.end(); m.node('smokePoint',f((s*EN,HY1-.1,up(EN,HY1)+.08)),r); m.end()
m.mats(TX,0); m.save('UmbBody')
o=(XJ,-1.0,(up(XJ,-1)+lo(XJ,-1))/2); OR['wing']=o; f=PART(o); m=begin('UmbWing'); add(m,'Wing',f); md=lambda x,y:(up(x,y)+lo(x,y))/2
hp=lambda x:(x,te(x)+CC,md(x,te(x)+CC))
hinge(m,'Elevon',hp(S1[0]),hp(S1[1]),f); hinge(m,'Aileron',hp(S2[0]),hp(S2[1]),f); hinge(m,'RudU',hp(S3[0]),hp(S3[1]),f)
a,b=Vector(f(hp(S3[0]))),Vector(f(hp(S3[1]))); X=(a-b).normalized(); Zp=Vector((0,0,1)); Zp=(Zp-X*Zp.dot(X)).normalized(); Yy=Zp.cross(X); qq=Matrix((X,Yy,Zp)).transposed().to_quaternion(); loc=lambda v:tuple((Vector(f(v))-a).dot(k) for k in(X,Yy,Zp)); m.node('RudL',tuple(a),(qq.x,qq.y,qq.z,qq.w)); m.n+=m.mesh(M('RudL'),loc); m.end()
Yc=lambda x:[le(x)+(te(x)-le(x))*t for t in(0,.08,.35,.7,1)]
for A,B in((XJ,8.2),(8.2,XC),(XC,TIPX-.05)): cvx(m,'col',one((A,(A+B)/2,B),Yc,1),f,0,6)
m.mats(TX,0); m.save('UmbWing')
def gear(name,g,P,W_,R,doors,lamp=False):
    P=Vector(P); W_=Vector(W_); f=lambda v:(v[0]-W_.x,v[2]-GZ,v[1]-W_.y); p=f(P); g2=lambda v:tuple(a-b for a,b in zip(f(v),p)); m=begin(name); m.node('gearAnim')
    e=lambda u:u*u*(3-2*u); fold=[(i/24,-math.radians(90)/2*(1-e(min(1,max(0,(i/24-.22)/.78))))) for i in range(25)]; dr=[(i/24,math.radians(95)/2*e(min(1,(i/24)/.25))) for i in range(25)]
    cv=[('move','m_LocalRotation.x',[(3.2*t,math.sin(a)) for t,a in fold]),('move','m_LocalRotation.w',[(3.2*t,math.cos(a)) for t,a in fold])]
    for d_,s_,_ in doors: cv+=[(d_,'m_LocalRotation.z',[(3.2*t,s_*math.sin(a)) for t,a in dr]),(d_,'m_LocalRotation.w',[(3.2*t,math.cos(a)) for t,a in dr])]
    clip(m,'GearMove',cv)
    for d_,s_,x in doors: h=f((x,P.y+.6,lo(x,P.y+.6))); m.node(d_,h); m.n+=m.mesh(M(d_),f,0,h); m.end()
    m.node('move',p); m.node('deployTgt',g2(W_)); m.end(); m.node(g+'Leg'); m.n+=m.mesh(M(g+'Leg'),g2); m.end()
    if lamp: m.node('LampF'); m.n+=m.mesh(M('LampF'),g2,1); m.end(); m.light('headlight',g2((0,P.y+.16,-.80)),(0,0,0,1),2.0,160,(1,.96,.86,1),46)
    w0=f(W_); fw=lambda v:tuple(a-b for a,b in zip(f(v),w0)); m.node('suspensionPivot',g2(W_)); m.node('SteeringPivot'); m.node(g+'Axle'); m.n+=m.mesh(M(g+'Axle'),fw); m.end(); m.node('WheelPivot'); m.node('tyre'); m.n+=m.mesh(M(g+'Tyre'),fw); m.end(); m.end(); m.end(); m.end(); m.end(); m.end()
    m.node(g+'Well'); m.n+=m.mesh(M(g+'Well'),f); m.end()
    m.boxc('legCollider',(P.x,P.y,-.80),(.2,.2,.2),f,26); m.node('WheelCollider',f(W_),layer=27); m.I(29); m.F(20,R,0,0,0,0,3,.5,.05,.4,1,.8,.5,1,.2,1,.5,.75,1); m.end(); m.mats(TX,1 if lamp else 0); m.save(name)
gear('UmbGearR','MR',MP,MW,MR,[('MRDoor',1,2.25)]); gear('UmbGearL','ML',(-MP[0],*MP[1:]),(-MW[0],*MW[1:]),MR,[('MLDoor',-1,-2.25)]); gear('UmbGearN','N',NP,NW,NR,[('NDoorR',1,.28),('NDoorL',-1,-.28)],True)
OR['gear']=dict(R=(*MW[:2],GZ),L=(-MW[0],MW[1],GZ),N=(*NW[:2],GZ)); json.dump(OR,open(H+'/origins.json','w'))
