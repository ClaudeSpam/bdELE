"""Writes the Thunderhead's .mu files. args: -- outdir"""
import sys,os; H=os.path.dirname(os.path.abspath(__file__))
src=open(H+'/../truck/export.py',encoding='utf-8-sig').read(); src=src[:src.index('# ---------------- truck body')].replace("json.load(open(H+'/dims.json'))","{}").replace("json.load(open(H+'/cabin.json'))","{}"); exec(src)
_M=M; sys.path[:0]=[H,H+'/..']; from shape import *; M=_M; import bmesh; from mathutils import Quaternion
L=open(H+'/../airlifter/export.py',encoding='utf-8-sig').read(); exec(L[L.index('def add(m,g'):L.index('pts=lambda')]); pts=lambda g,t=lambda c:True:[tuple(v.co) for v in M(g).vertices if t(v.co)]
TX='Thunder'; bpy.ops.wm.open_mainfile(filepath=H+'/thunder.blend'); [setattr(o,'location',(0,0,0)) for o in bpy.data.objects]; OR=dict(body=ORG)
f=PART(ORG); m=begin('ThuBody'); add(m,'Body',f); ss=lambda u:u*u*(3-2*u)
cv=[]
for n,q in(('doorR',1),('doorL',-1)): K=[(i/12,ss(i/12)*math.radians(92)/2) for i in range(13)]; cv+=[(n,'m_LocalRotation.y',[(2.6*t,-q*math.sin(a)) for t,a in K]),(n,'m_LocalRotation.w',[(2.6*t,math.cos(a)) for t,a in K])]
m.node('bays'); clip(m,'BayDoors',cv)
for n,q in(('doorR',1),('doorL',-1)): p=f((q*BX,0,lo(BX,0))); add(m,n,f,0,p,p)
m.end()
ring=lambda y,us:[(s*sec(y,u)[0],y,sec(y,u)[1]) for u in us for s in(1,-1)]
A_=(0,.4,.7,1,1.5,2,2.4,3)
for i,ys in enumerate(((14.6,13.4,12.5,11.6),(11.6,10.4,8,BY0),(BY1,-8),(-8,-11.6),(-11.6,-14.6,-16.6))): cvx(m,f'col{i}',[p for y in ys for p in ring(y,A_)],f,0,8)
cvx(m,'col_roof',[p for y in(BY0,BY1) for p in ring(y,(0,.4,.7,1)) if p[2]>BZ]+[(s*1.15,y,BZ+.03) for s in(1,-1) for y in(BY0,BY1)],f,0,8)
for s in(1,-1): cvx(m,'col_side',[(s*x,y,z) for y in(BY0,BY1) for x,z in((BX+.01,BZ),(BX+.01,lo(BX+.01,y)),(sec(y,1)[0],0),(sec(y,1.5)[0],sec(y,1.5)[1]),(sec(y,1)[0],BZ))],f,0,8)
for s in(1,-1): cvx(m,'col_fair',[(s*x,y,z) for y,k in((.9,.5),(-.5,1),(-3.6,1),(-5.2,.5)) for x,z in((1.05,-.52+.6*k),(1.05,-.52-.6*k),(1.05+.8*k,-.52+.4*k),(1.05+.8*k,-.52-.4*k))],f,0,8)
q=look((1,0,0),(0,0,-1)); m.caps('airlockCrew',f((-1.35,10.6,-.75)),q,.30,.8,'Airlock'); m.caps('ladder',f((-1.25,10.6,-1.0)),q,.28,1.3,'Ladder')
m.mats(TX,0); m.save('ThuBody')
d=look((0,1,0),(0,0,-1)); r=look((0,-1,0),(0,0,-1))
o=(1.12,-.4,.90); OR['wing']=o; f=PART(o); m=begin('ThuWing'); add(m,'Wing',f); zt=lambda s:WA[2]-math.tan(math.radians(1.2))*s; hp=lambda s:(1+s,wl(s)[0]-.765*(wl(s)[0]-wl(s)[1]),zt(s)); hinge(m,'Aileron',hp(10.7),hp(15.2),f)
for a,b in((.15,4.5),(4.5,10.4),(10.4,16.15)): cvx(m,'col',[(1+s,wl(s)[0]-(wl(s)[0]-wl(s)[1])*t,zt(s)+k*h*(.4 if s<10 else .22)) for s in(a,b) for t,h in((.01,.1),(.3,1),(.75,.5),(.99,.05)) for k in(1,-1)],f,0,6)
for s in PODS:
    yb=wl(s)[0]+2.7; zc=zt(s)-1.42
    for q in(1,-1): cvx(m,'col_pod',[(1+s+q*.52+R*math.cos(a),y,zc+R*math.sin(a)) for y,R in((yb-.05,.46),(yb-1.2,.54),(yb-3.0,.38)) for a in[math.pi*i/4 for i in range(8)]],f,0,8); m.node('thrustTransform',f((1+s+q*.52,yb-3.2,zc)),r); m.end(); m.node('smokePoint',f((1+s+q*.52,yb-3.4,zc)),r); m.end()
m.node('Intake',f((1+PODS[0],wl(PODS[0])[0]+2.7,zt(PODS[0])-1.42)),d); m.end()
yt=wl(TANK)[0]-.6; cvx(m,'col_tank',[(1+TANK+R*math.cos(a),yt+y,zt(TANK)-.72+R*math.sin(a)) for y,R in((1.8,.08),(.4,.32),(-1.2,.32),(-2.9,.05)) for a in[math.pi*i/3 for i in range(6)]],f,0,8)
m.mats(TX,0); m.save('ThuWing')
o=Vector((0,-13.3,1.15)); OR['fin']=tuple(o); f=lambda v,o=o:((Vector(v)-o).z,(Vector(v)-o).y,(Vector(v)-o).x); fp=lambda h:(0,(lambda a,b:a-.705*(a-b))(FP[0][1]+(FP[1][1]-FP[0][1])*h/6,FP[0][2]+(FP[1][2]-FP[0][2])*h/6),FA[2]+h); m=begin('ThuFin'); add(m,'Tail',f); hinge(m,'Rudder',fp(.35),fp(5.5),f); cvx(m,'col',pts('Tail',lambda c:c.z>1.35),f,0,14); m.mats(TX,0); m.save('ThuFin')
o=(.55,-13.8,.62); OR['stab']=o; f=PART(o); hs=lambda s:(SA_[0]+s,(lambda a,b:a-.665*(a-b))(SP[0][1]+(SP[1][1]-SP[0][1])*s/5.2,SP[0][2]+(SP[1][2]-SP[0][2])*s/5.2),SA_[2]+math.sin(math.radians(2))*s); m=begin('ThuStab'); add(m,'Stab',f); hinge(m,'Elevator',hs(.15),hs(5.2),f); cvx(m,'col',pts('Stab'),f,0,14); m.mats(TX,0); m.save('ThuStab')
def gear(name,g,P,W_,R,doors,lamp=False,dz=None):
    P=Vector(P); W_=Vector(W_); oz=GZ if name[-1]!='T' else TP[2]; f=lambda v:(v[0]-W_.x,v[2]-oz,v[1]-W_.y); p=f(P); g2=lambda v:tuple(a-b for a,b in zip(f(v),p)); m=begin(name); m.node('gearAnim')
    e=lambda u:u*u*(3-2*u); fold=[(i/24,-math.radians(90)/2*(1-e(min(1,max(0,(i/24-.22)/.78))))) for i in range(25)]; dr=[(i/24,math.radians(95)/2*e(min(1,(i/24)/.25))) for i in range(25)]
    cv=[('move','m_LocalRotation.x',[(3.2*t,math.sin(a)) for t,a in fold]),('move','m_LocalRotation.w',[(3.2*t,math.cos(a)) for t,a in fold])]
    for d_,s_,_ in doors: cv+=[(d_,'m_LocalRotation.z',[(3.2*t,s_*math.sin(a)) for t,a in dr]),(d_,'m_LocalRotation.w',[(3.2*t,math.cos(a)) for t,a in dr])]
    clip(m,'GearMove',cv)
    for d_,s_,x in doors: h=f((x,P.y+.6,dz if dz is not None else lo(x,P.y+.6))); m.node(d_,h); m.n+=m.mesh(M(d_),f,0,h); m.end()
    m.node('move',p); m.node('deployTgt',g2(W_)); m.end(); m.node(g+'Leg'); m.n+=m.mesh(M(g+'Leg'),g2); m.end()
    if lamp: m.node('LampF'); m.n+=m.mesh(M('LampF'),g2,1); m.end(); m.light('headlight',g2((0,P.y+.20,-1.5)),(0,0,0,1),2.0,160,(1,.96,.86,1),46)
    w0=f(W_); fw=lambda v:tuple(a-b for a,b in zip(f(v),w0)); m.node('suspensionPivot',g2(W_)); m.node('SteeringPivot'); m.node(g+'Axle'); m.n+=m.mesh(M(g+'Axle'),fw); m.end(); m.node('WheelPivot'); m.node('tyre'); m.n+=m.mesh(M(g+'Tyre'),fw); m.end(); m.end(); m.end(); m.end(); m.end(); m.end()
    m.node(g+'Well'); m.n+=m.mesh(M(g+'Well'),f); m.end()
    m.boxc('legCollider',(P.x,P.y,P.z-.15),(.2,.2,.2),f,26); m.node('WheelCollider',f(W_),layer=27); m.I(29); m.F(20,R,0,0,0,0,3,.5,.05,.4,1,.8,.5,1,.2,1,.5,.75,1); m.end(); m.mats(TX,1 if lamp else 0); m.save(name)
gear('ThuGearR','MR',MP,MW,MR,[('MRDoor',1,1.85)],dz=-1.17); gear('ThuGearL','ML',(-MP[0],*MP[1:]),(-MW[0],*MW[1:]),MR,[('MLDoor',-1,-1.85)],dz=-1.17); gear('ThuGearN','N',NP,NW,NR,[('NDoorR',1,.41),('NDoorL',-1,-.41)],True); gear('ThuGearT','T',TP,TW,TR,[('TDoor',1,14.53)],dz=-.40)
OR['gear']=dict(R=(*MW[:2],GZ),L=(-MW[0],MW[1],GZ),N=(*NW[:2],GZ),T=(TW[0],TW[1],TP[2])); json.dump(OR,open(H+'/origins.json','w')); print('EXPORT ok')
