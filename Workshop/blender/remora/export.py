"""Writes the Remora's .mu files. args: -- outdir"""
import sys,os; H=os.path.dirname(os.path.abspath(__file__))
src=open(H+'/../truck/export.py',encoding='utf-8-sig').read(); src=src[:src.index('# ---------------- truck body')].replace("json.load(open(H+'/dims.json'))","{}").replace("json.load(open(H+'/cabin.json'))","{}"); exec(src)
_M=M; sys.path[:0]=[H,H+'/..']; from shape import *; M=_M; import bmesh; from mathutils import Quaternion
L=open(H+'/../airlifter/export.py',encoding='utf-8-sig').read(); exec(L[L.index('def add(m,g'):L.index('pts=lambda')])
TX='Remora'; bpy.ops.wm.open_mainfile(filepath=H+'/remora.blend'); [setattr(o,'location',(0,0,0)) for o in bpy.data.objects]; ORG=(0,0,.05); OR=dict(body=ORG)
f=PART(ORG); m=begin('RemBody'); add(m,'Body',f)
Kd=[(i/12,(lambda u:u*u*(3-2*u))(i/12)*math.radians(92)/2) for i in range(13)]; cv=[]
D=(('doorR',1,BX),('doorL',-1,-BX))
for g,q,x in D: cv+=[(g,'m_LocalRotation.y',[(1.4*t,-q*math.sin(a)) for t,a in Kd]),(g,'m_LocalRotation.w',[(1.4*t,math.cos(a)) for t,a in Kd])]
m.node('bays'); clip(m,'BayDoors',cv)
for g,q,x in D: p=f((x,0,lo(x,0))); add(m,g,f,0,p,p)
m.end(); c_,s_=math.cos(math.radians(CANT)),math.sin(math.radians(CANT)); at=lambda h,y:(FA[0]+h*s_,y,FA[2]+h*c_)
fin=lambda h:(FP[0][1]+(FP[1][1]-FP[0][1])*h/1.3,FP[0][2]+(FP[1][2]-FP[0][2])*h/1.3); hg=lambda h:at(h,fin(h)[0]+(fin(h)[1]-fin(h)[0])*.62)
R=lambda ys,us:[(s*sec(y,u)[0],y,sec(y,u)[1]) for y in ys for u in us for s in(1,-1)]
cvx(m,'col_nose',R((3.58,3.1,2.4,BY0+.02),(0,.4,.8,1,1.4,2,2.6,3)),f,0,8)
cvx(m,'col_roof',R((BY0,.5,-.8,BY1),(0,.4,.8,1))+[(s*.72,y,BZ+.02) for s in(1,-1) for y in(BY0-.2,BY1+.2)],f,0,8)
for s in(1,-1): cvx(m,'col_side',[(s*x,y,z) for x,z in((BX+.02,BZ),(.76,BZ),(BX+.02,lo(BX,0)),(.62,lo(.62,0))) for y in(1.2,BY1)],f,0,0)
cvx(m,'col_tail',R((BY1-.02,-2.3,-3.08),(0,.4,.8,1,1.4,2,2.6,3)),f,0,8)
cvx(m,'col_hood',[(s*x,y,up(0,y)+h) for s in(1,-1) for x,y,h in((.40,.8,0),(.25,.5,.28),(.38,-1,0),(.22,-1,.27),(.30,-2.4,0))],f,0,8)
for s in(1,-1): cvx(m,'col_fin',[(s*(p[0]+e*c_),p[1],p[2]-e*s_) for h in(0,1.3) for y in(fin(h)) for p in[at(h,y)] for e in(-.03,.03)],f,0,0)
d=look((0,1,0),(0,0,-1)); r=look((0,-1,0),(0,0,-1)); m.node('Intake',f((0,.8,.45)),d); m.end(); m.node('thrustTransform',f((0,-3.42,.02)),r); m.end(); m.node('smokePoint',f((0,-3.3,.02)),r); m.end()
m.mats(TX,0); m.save('RemBody')
o=WA; OR['wing']=o; f=PART(o); m=begin('RemWing'); add(m,'Wing',f)
def ch(x):
    for a,b in zip(WP,WP[1:]):
        if x<=b[0]+1e-9: t=(x-a[0])/(b[0]-a[0]); return a[1]+(b[1]-a[1])*t,a[2]+(b[2]-a[2])*t
hp=lambda s:(WA[0]+s,ch(s)[0]+(ch(s)[1]-ch(s)[0])*.74,WA[2]); hinge(m,'Elevon',hp(.40),hp(2.15),f)
cvx(m,'col',[(WA[0]+s,ch(s)[0]+(ch(s)[1]-ch(s)[0])*t,WA[2]+q*h) for s,h0 in((0,.07),(1.2,.05),(2.55,.025)) for t,h in((0,0),(.25,h0),(.7,h0*.8),(1,0)) for q in(1,-1)],f,0,6)
m.mats(TX,0); m.save('RemWing')
ct=math.radians(CANT); o4=Vector(hg(.67)); OR['tail']=tuple(o4); X=Vector((math.sin(ct),0,math.cos(ct))); N_=Vector((math.cos(ct),0,-math.sin(ct))); f=lambda v,o=o4:((Vector(v)-o).dot(X),(Vector(v)-o).y,(Vector(v)-o).dot(N_)); m=begin('RemTail'); hinge(m,'TailR',hg(.12),hg(1.22),f)
cvx(m,'col',[(p[0]+q*c_*.02,p[1],p[2]-q*s_*.02) for h in(.12,1.22) for y in(hg(h)[1],fin(h)[1]) for p in[at(h,y)] for q in(1,-1)],f,0,0); m.mats(TX,0); m.save('RemTail')
def gear(name,g,P,W_,R,doors,lamp=False):
    P=Vector(P); W_=Vector(W_); f=lambda v:(v[0]-W_.x,v[2]-GZ,v[1]-W_.y); p=f(P); g2=lambda v:tuple(a-b for a,b in zip(f(v),p)); m=begin(name); m.node('gearAnim')
    e=lambda u:u*u*(3-2*u); fold=[(i/24,-math.radians(90)/2*(1-e(min(1,max(0,(i/24-.22)/.78))))) for i in range(25)]; dr=[(i/24,math.radians(95)/2*e(min(1,(i/24)/.25))) for i in range(25)]
    cv=[('move','m_LocalRotation.x',[(3.2*t,math.sin(a)) for t,a in fold]),('move','m_LocalRotation.w',[(3.2*t,math.cos(a)) for t,a in fold])]
    for d_,s_,_ in doors: cv+=[(d_,'m_LocalRotation.z',[(3.2*t,s_*math.sin(a)) for t,a in dr]),(d_,'m_LocalRotation.w',[(3.2*t,math.cos(a)) for t,a in dr])]
    clip(m,'GearMove',cv)
    for d_,s_,x in doors: h=f((x,P.y+.3,lo(x,P.y+.3))); m.node(d_,h); m.n+=m.mesh(M(d_),f,0,h); m.end()
    m.node('move',p); m.node('deployTgt',g2(W_)); m.end(); m.node(g+'Leg'); m.n+=m.mesh(M(g+'Leg'),g2); m.end()
    if lamp: m.node('LampF'); m.n+=m.mesh(M('LampF'),g2,1); m.end(); m.light('headlight',g2((0,P.y+.09,-.44)),(0,0,0,1),2.0,160,(1,.96,.86,1),46)
    w0=f(W_); fw=lambda v:tuple(a-b for a,b in zip(f(v),w0)); m.node('suspensionPivot',g2(W_)); m.node('SteeringPivot'); m.node(g+'Axle'); m.n+=m.mesh(M(g+'Axle'),fw); m.end(); m.node('WheelPivot'); m.node('tyre'); m.n+=m.mesh(M(g+'Tyre'),fw); m.end(); m.end(); m.end(); m.end(); m.end(); m.end()
    m.node(g+'Well'); m.n+=m.mesh(M(g+'Well'),f); m.end()
    m.boxc('legCollider',(P.x,P.y,-.45),(.12,.12,.12),f,26); m.node('WheelCollider',f(W_),layer=27); m.I(29); m.F(20,R,0,0,0,0,3,.5,.05,.4,1,.8,.5,1,.2,1,.5,.75,1); m.end(); m.mats(TX,1 if lamp else 0); m.save(name)
gear('RemGearR','MR',MP,MW,MR,[('MRDoor',1,.705)]); gear('RemGearL','ML',(-MP[0],*MP[1:]),(-MW[0],*MW[1:]),MR,[('MLDoor',-1,-.705)]); gear('RemGearN','N',NP,NW,NR,[('NDoorR',1,.135),('NDoorL',-1,-.135)],True)
OR['gear']=dict(R=(*MW[:2],GZ),L=(-MW[0],MW[1],GZ),N=(*NW[:2],GZ)); json.dump(OR,open(H+'/origins.json','w'))
