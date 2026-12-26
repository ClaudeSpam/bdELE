"""Finished swept-wing fighter: runs the approved grey build, then adds folding gear, cockpit, port, rails. Args: -- quick | bake"""
import sys; sys.path[:0]=['D:/KSP_Dev/blender/jets','D:/KSP_Dev/blender/strato2']; H='D:/KSP_Dev/blender/swept/'
s=open(H+'build.py').read(); s=s[:s.index('\nbuild()\n')]
a,b=s.index('    # gear\n'),s.index('    # small things that make it real'); s=s[:a]+s[b:]
a=s.index("    boo(k,rings('tub'"); b=s.index('    c0,c1=1.92,4.45'); s=s[:a]+s[b:]
s=s.replace('for x,z in((5.2,2.66),(6.4,2.63))','for x,z in((6.7,2.62),(7.7,2.59))'); GB={'__name__':'grey'}; exec(s,GB)
from common import *
body,chin,build,wte,wle,wth,wzz,tail,curve,top_=[GB[k] for k in('body','chin','build','wte','wle','wth','wzz','tail','curve','top_')]
rb=body(); RB=ringsof(rb); bpy.data.objects.remove(rb); rn=chin(); CV=[v.co.copy() for v in rn.data.vertices]; RN=[CV[i*48:(i+1)*48] for i in range(29)]; bpy.data.objects.remove(rn)
build()
def g_(n,o):
    if n in('Canopy','Canopy frame','Rudder'): return n
    if n[:-2] in('Flap','Aileron','Slat'): return n.replace(' ','')
    if n.startswith('Tailplane'): return 'Stab'+n[-1]
    return 'Noz' if n in('Nozzle petal','Nozzle inner') else 'Body'
conv(g_); skin=next(o for o in OBJ['Body'] if o.name.startswith('Skin')); begin(skin)
glass=OBJ.pop('Canopy')[0]; frames=OBJ.pop('Canopy frame'); canopy(1.92+2.53*.235,4.40,frames,glass)
# ---- moving surfaces: hinge lines run from the body outwards
w=lambda x,y,s:KP((x,s*y,wzz(y)))
for s_,t in((1,'R'),(-1,'L')):
    for n,y0,y1,c0_,c1_ in(('Flap',.95,2.3,.62,.50),('Aileron',2.36,3.7,.48,.32)): HINGE[n+t]=(tuple(w(wte(y0)-c0_+.02,y0,s_)),tuple(w(wte(y1)-c1_+.02,y1,s_)),20)
    HINGE['Slat'+t]=(tuple(w(wle(3.75)+.14,3.75,s_)),tuple(w(wle(1.5)+.25,1.5,s_)),20); HINGE['Stab'+t]=(tuple(KP((10.85,s_*.50,1.92))),tuple(KP((10.85,s_*1.5,1.86))),7)
HINGE['Rudder']=(tuple(KP((10.14,0,2.78))),tuple(KP((11.04,0,4.35))),20)
# ---- main gear: swings aft into the belly; the wheel stands upright beside the middle
P,B,W=(.40,-.9,-.30),(1.01,-1.29,-1.38),(1.22,-1.35,-1.45); R,wd=.29,.085; J.tyre=(R,wd); Y0,Y1,ZS=-2.70,-.74,-.33; xi,xm,xo=.012,.36,.80
fold=fold_of(P,W,(.26,-2.34,.02),(.02,.53,-2.88,Y1,-2,.36)); RIG['gear']={}
def tyrewell(q):
    """the space the folded wheel takes, open downwards"""
    M=rot((fold[0],fold[1],fold[2])); pts=[M@(V(W)+V((x,(R+.018)*math.cos(t),(R+.018)*math.sin(t)))) for x in(-wd-.012,wd+.012) for t in[2*math.pi*i/28 for i in range(28)]]; pts=[V((q*max(.012,p.x),p.y,p.z)) for p in pts]; pts+=[V((p.x,p.y,-1.2)) for p in pts if abs(p.x)<.34]
    bm=bmesh.new(); [bm.verts.new(p) for p in pts]; bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-4); bmesh.ops.convex_hull(bm,input=bm.verts); bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS'); return bobj('tw',bm,'bay')
for q,t in((1,'R'),(-1,'L')):
    g='M'+t; door(g+'DoorA',(q*xi,q*xm,Y0,Y1,-1.1,-.45),(0,0,1)); door(g+'DoorB',(q*xm,q*xo,Y0,Y1,-1.1,ZS),(-q*1,0,.7))
    z=[zb(q*(xi+.01),y) for y in(Y0,Y1)]; hinge(g+'DoorA',(q*xi,Y0,z[0]),(q*xi,Y1,z[1]),86,(0,0,-1)); e=[abs(xs(y,ZS-.01,q)) for y in(Y0,Y1)]; hinge(g+'DoorB',(q*e[0],Y0,ZS),(q*e[1],Y1,ZS),92,(q,0,.4))
    m=lambda p:(q*p[0],p[1],p[2]); a_,b_,an=fold; HINGE[g+'Leg']=(m(a_),m(b_),an*q); RIG['gear'][g]=dict(P=m(P),W=m(W),R=R,doors=[g+'DoorA',g+'DoorB'])
for q in(1,-1):
    a_=sorted((q*xi,q*xo)); cut(block(a_[0],a_[1],Y0,Y1,-1.3,ZS)); a_=sorted((q*xi,q*.46)); cut(block(a_[0],a_[1],-2.15,Y1,ZS-.02,.10)); cut(tyrewell(q))
    for y in(-1.15,-1.45,-1.75): kb('Body',(q*.24,y,.088),(.40,.035,.02),'bayrib',.004)
    [cyl('Body',(q*x,Y1-.02,.075),(q*x,-1.95,.075),.010,id,8) for x,id in((.08,'orange'),(.11,'steel'))]; kb('Body',(q*.37,P[1],P[2]+.07),(.12,.14,.08),'steel',.01)
    mainleg('MR' if q>0 else 'ML',q,P,B,W,R,wd)
# ---- nose gear: folds forward, ahead of the intake
NP,NW,NR=(0,4.05,-.43),(0,4.20,-1.50),.24; WX,N0,N1=.165,3.90,5.44
for q,t in((1,'R'),(-1,'L')): n='NDoor'+t; door(n,(0,q*WX,N0,N1,-1,-.20),(0,0,1),gap=.004); hinge(n,(q*WX,N0,zb(q*WX,N0)),(q*WX,N1,zb(q*WX,N1)),92,(q,0,-1))
cut(block(-WX,WX,N0,4.44,-1.2,-.355)); cut(block(-WX,WX,4.42,N1,-1.2,.10)); an=math.degrees(math.atan2(NW[1]-NP[1],-(NW[2]-NP[2]))); HINGE['NLeg']=(NP,(1,NP[1],NP[2]),104-an); RIG['gear']['N']=dict(P=NP,W=NW,R=NR,doors=['NDoorR','NDoorL'])
print('nose folds to',rot(HINGE['NLeg'])@V(NW)); noseleg(NP,NW,NR,.065,False); [kb('Body',(q*.135,NP[1],NP[2]+.02),(.05,.10,.10),'steel',.01) for q in(1,-1)]; [kb('Body',(q*(WX-.006),y,-.10),(.012,.03,.26),'bayrib',.003) for q in(1,-1) for y in(4.6,4.9,5.2)]
# ---- cockpit, port, fuel cap, sensors
c0,c1=1.92,4.45; ct=curve([(0,0),(.06,.13),(.18,.29),(.36,.42),(.55,.39),(.8,.26),(1,0)]); cw=curve([(0,.06),(.08,.24),(.25,.37),(.5,.42),(.75,.36),(1,.10)])
cockpit(3.10,.02,3.28,1.13,-.15,(3.90,4.25,-.15),'classic',lambda y:cw((6.4-y-c0)/(c1-c0))); port(1.15); fuelpoint(.55,1.75,-.12,-1); glassball(0,2.30)
RIG['nodes']+=[(s_*4.035,6.4-9.07,2.02-Z0-.004) for s_ in(1,-1)]+[(s_*2.75,6.4-8.31,2.08-.16-.05-Z0-.004) for s_ in(1,-1)]+[(s_*1.75,6.4-7.55,2.10-.18-.05-Z0-.004) for s_ in(1,-1)]+[(0,6.4-6.35,1.20-.10-.05-Z0-.004)]
# engine: blades in front of the fan, spokes on the flame holder
for i in range(22): a=2*math.pi*i/22; c=V((0,-.045,-.10)); u=V((math.cos(a),0,math.sin(a))); t_=V((-math.sin(a),0,math.cos(a))); loft('Body',[[tuple(c+u*r+t_*e*r*.13+V((0,d,0))) for e,d in((-1,.0),(1,.05),(1,.044),(-1,-.006))] for r in(.09,.345)],'blade',cap0=True,cap1=True,sharp=20)
lathe('Body',[(-.06,.10),(.02,.095),(.09,.06),(.13,.0005)],'steel',20,axis='Y',at=(0,-.05,-.10)); [cyl('Body',(0,-3.78,-.04),(.37*math.cos(a),-3.78,-.04+.37*math.sin(a)),.012,'burner',6) for a in[2*math.pi*i/8 for i in range(8)]]; [lathe('Body',[(-.012,r),(-.012,r+.016),(.012,r+.016),(.012,r)],'burner',28,axis='Y',at=(0,-3.79,-.04),flip=True) for r in(.13,.24)]
# ---- facts for the exporter and the config
hulls(RB,[(-.25,1.35),(1.3,2.65),(2.6,4.65),(4.6,7.05),(7.0,9.45),(9.4,11.4)],'body'); hulls(RN,[(2.6,4.4),(4.3,6.7),(6.6,9.7)],'chin')
RIG['plan']=dict(wing=[(y,C0-wle(y),C0-wte(y)) for y in[.50+3.5*i/20 for i in range(21)]],stab=[(y,C0-a,C0-b) for y,z,a,b,h in tail(1)],fin=[(2.35*t,C0-(7.9+2.35*t),C0-(10.75+.85*t)) for t in(0,.5,1)],finroot=(0,.30),cant=0,stabz=-.22,wingz=.08)
RIG['wingcol']=[[tuple(KP((x,s_*y,wzz(y)+d))) for y in(.7,2.4,3.96) for x in(wle(y)+.04,(wle(y)+wte(y))/2,wte(y)-.04) for d in(-wth(y)*.45,wth(y)*.45)] for s_ in(1,-1)]
RIG['fincol']=[[tuple(KP((x,d,2.4+2.35*t))) for t in(.1,1) for x in(7.95+2.35*t,10.7+.85*t) for d in(-.03,.03)]]
RIG['eng']=[(0,6.4-11.30,2.06-Z0)]; RIG['engend']=6.4-12.05; RIG['intake']=(0,3.2,-.80); RIG['cm']=[(q*.36,-3.1,zb(q*.36,-3.1)-.02) for q in(1,-1)]; RIG['muzzle']=(-.62,3.25,.135); RIG['nose']=C0+.20; RIG['org']=(0,0,0); RIG['gnd']=.36-Z0
RIG['arcs']=[(arc(t,c0,c1,ct,cw,top_,-.012),w_) for t,w_ in((.235,.03),(.60,.018),(.9,.03))]; RIG['side']=[arc(t,c0,c1,ct,cw,top_,.0)[k] for k in(0,24) for t in[.03+.9*i/14 for i in range(15)]]
finish_all('swept',H,{'EjSeat':1.3,'MRLeg':1.3,'MLLeg':1.3,'MRAxle':1.3,'MLAxle':1.3,'NLeg':1.5,'NAxle':1.5,'NTyre':1.3,'Canopy':1.2,'Windscreen':1.2})
