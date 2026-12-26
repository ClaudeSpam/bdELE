"""Finished twin-engine fighter: runs the approved grey build, then adds folding gear, cockpit, port, rails. Args: -- quick | bake"""
import sys; sys.path[:0]=['D:/KSP_Dev/blender/jets','D:/KSP_Dev/blender/strato2']; H='D:/KSP_Dev/blender/twin45/'
s=open(H+'build.py').read(); s=s[:s.index('\nbuild()\n')]
a,b=s.index('    # gear\n'),s.index('    # small things that make it real'); s=s[:a]+s[b:]
a=s.index("    boo(k,rings('tub'"); b=s.index('    c0,c1=1.92,5.0'); s=s[:a]+s[b:]
a=s.index("    [box('Belly rail'"); b=s.index('pylon(5.8,0,1.53,1.5,.12)'); s=s[:a]+'    '+s[b:]
s=s.replace('''c0,c1=1.92,5.0; ct=curve([(0,0),(.06,.13),(.18,.29),(.36,.43),(.55,.44),(.8,.26),(1,0)]); cw=curve([(0,.06),(.08,.24),(.25,.37),(.5,.42),(.75,.36),(1,.10)])''','''c0,c1=1.92,5.6; ct=curve([(0,0),(.05,.14),(.15,.31),(.30,.44),(.55,.47),(.72,.41),(.87,.23),(1,0)]); cw=curve([(0,.06),(.06,.24),(.15,.355),(.40,.42),(.70,.39),(.86,.28),(1,.10)])''').replace('hoop(.235); hoop(.60,.022); hoop(.93,.05)','hoop(.20); hoop(.49,.022); hoop(.93,.05)'); assert 'c0,c1=1.92,5.6' in s and 'hoop(.49' in s     # two seats: a longer bubble
s=s.replace('((1.18,10.02,11.75,.07)','((1.25,10.08,11.77,.068)').replace('for x,z in((5.6,2.78),(6.6,2.74))','for x,z in((7.0,2.70),(8.6,2.58))'); GB={'__name__':'grey'}; exec(s,GB)
from common import *
body,nacelle,build,wte,wle,wth,wzz,tail,curve,top_=[GB[k] for k in('body','nacelle','build','wte','wle','wth','wzz','tail','curve','top_')]
rb=body(); RB=ringsof(rb); bpy.data.objects.remove(rb); rn=nacelle(1); NV=[v.co.copy() for v in rn.data.vertices]; NR_=[NV[i*48:(i+1)*48] for i in range(33)]; bpy.data.objects.remove(rn)
build()
def g_(n,o):
    if n in('Canopy','Canopy frame'): return n
    if n[:-2] in('Flap','Aileron','Slat','Rudder'): return n.replace(' ','')
    if n.startswith('Tailplane'): return 'Stab'+n[-1]
    if n in('Nozzle petal','Nozzle inner'): return 'Noz'+('R' if sum(v.co.y for v in o.data.vertices)>0 else 'L')
    if n=='Air data probe': return 'Nose'
    return 'Body'
conv(g_); skin=next(o for o in OBJ['Body'] if o.name.startswith('Skin')); begin(skin); nosecone(5.55)
glass=OBJ.pop('Canopy')[0]; frames=OBJ.pop('Canopy frame'); canopy(1.92+3.68*.20,5.52,frames,glass)
# ---- moving surfaces: hinge lines run from the body outwards
w=lambda x,y,s:KP((x,s*y,wzz(y)))
for s_,t in((1,'R'),(-1,'L')):
    for n,y0,y1,c0,c1 in(('Flap',1.42,2.72,.62,.52),('Aileron',2.78,4.05,.50,.36)): HINGE[n+t]=(tuple(w(wte(y0)-c0+.02,y0,s_)),tuple(w(wte(y1)-c1+.02,y1,s_)),20)
    HINGE['Slat'+t]=(tuple(w(wle(4.15)+.16,4.15,s_)),tuple(w(wle(1.95)+.25,1.95,s_)),20)
    f=lambda x,z:tuple(KP((x,s_*(1.02+.30*(z-2.25)/2.15),z))); HINGE['Rudder'+t]=(f(10.34,2.62),f(10.84,3.98),20); HINGE['Stab'+t]=(tuple(KP((10.95,s_*1.25,1.955))),tuple(KP((10.95,s_*2.25,1.935))),7)
# ---- main gear: swings aft and up beside the engine tube
P,B,W=(1.24,-.95,-.18),(1.47,-1.30,-1.36),(1.70,-1.35,-1.41); R,wd=.33,.10; J.tyre=(R,wd); Y0,Y1,ZS=-2.72,-.82,-.30; box_=(.79,1.30,Y0+.02,Y1-.02,-.70,.09)
fold=fold_of(P,W,(1.035,-2.31,-.27),box_); RIG['gear']={}
xi,xo,xm=.775,1.60,1.12
for q,t in((1,'R'),(-1,'L')):
    g='M'+t; door(g+'DoorA',(q*xi,q*xm,Y0,Y1,-.95,-.45),(0,0,1)); door(g+'DoorB',(q*xm,q*xo,Y0,Y1,-.95,ZS),(-q*1,0,.7))
    z=[zb(q*(xi+.01),y) for y in(Y0,Y1)]; hinge(g+'DoorA',(q*xi,Y0,z[0]),(q*xi,Y1,z[1]),88,(0,0,-1)); e=[abs(xs(y,ZS-.01,q)) for y in(Y0,Y1)]; hinge(g+'DoorB',(q*e[0],Y0,ZS),(q*e[1],Y1,ZS),96,(q,0,.4))
    m=lambda p:(q*p[0],p[1],p[2]); a_,b_,an=fold; HINGE[g+'Leg']=(m(a_),m(b_),an*q)
    RIG['gear'][g]=dict(P=m(P),W=m(W),R=R,doors=[g+'DoorA',g+'DoorB'])
for q in(1,-1):
    a_=sorted((q*xi,q*xo)); cut(block(a_[0],a_[1],Y0,Y1,-1.2,ZS)); a_=sorted((q*.775,q*1.295)); cut(block(a_[0],a_[1],Y0,Y1,ZS-.02,.10))
    for y in(-1.25,-1.75,-2.25): kb('Body',(q*.787,y,-.12),(.02,.035,.36),'bayrib',.004); kb('Body',(q*1.05,y,.088),(.44,.035,.02),'bayrib',.004)
    [cyl('Body',(q*.81,Y1-.04,z),(q*.81,Y0+.04,z),.011,id,8) for z,id in((-.02,'orange'),(-.055,'steel'))]; kb("Body",(q*1.19,P[1]+.0,P[2]+.07),(.14,.14,.08),'steel',.01)
    mainleg('MR' if q>0 else 'ML',q,P,B,W,R,wd)
# ---- nose gear: folds back under the cockpit floor
NP,NW,NR=(0,3.62,-.44),(0,3.83,-1.50),.24; WX,N0,N1=.205,2.20,3.80
for q,t in((1,'R'),(-1,'L')): n='NDoor'+t; door(n,(0,q*WX,N0,N1,-1,-.45),(0,0,1),gap=.004); hinge(n,(q*WX,N0,zb(q*WX,N0)),(q*WX,N1,zb(q*WX,N1)),92,(q,0,-1))
cut(block(-WX,WX,N0,N1,-1.2,-.155)); ribs(-WX,WX,(2.5,2.9,3.3),-.155); L=(V(NW)-V(NP)).length; an=math.degrees(math.atan2(NW[2]-NP[2],NW[1]-NP[1])); HINGE['NLeg']=(NP,(1,NP[1],NP[2]),-(180+an)-3); RIG['gear']['N']=dict(P=NP,W=NW,R=NR,doors=['NDoorR','NDoorL'])
print('nose folds to',rot(HINGE['NLeg'])@V(NW)); noseleg(NP,NW,NR,.06,True); kb('Body',(0,NP[1],NP[2]+.0),(.02,.02,.02),'steel'); [kb('Body',(q*.17,NP[1],NP[2]+.02),(.06,.12,.12),'steel',.01) for q in(1,-1)]
# ---- cockpit, port, fuel cap, sensors
c0,c1=1.92,5.6; ct=curve([(0,0),(.05,.14),(.15,.31),(.30,.44),(.55,.47),(.72,.41),(.87,.23),(1,0)]); cw=curve([(0,.06),(.06,.24),(.15,.355),(.40,.42),(.70,.39),(.86,.28),(1,.10)])
cockpit(3.35,.02,2.93,1.47,-.13,(3.84,4.30,-.32),'hornet',lambda y:cw(min(1,max(0,(6.4-y-c0)/(c1-c0)))),(2.15,.10)); port(.28); fuelpoint(1.31,1.75,-.40,-1); glassball(0,4.45)
# ---- rails: tips, two under each wing, two pairs under the engines, one on the middle line
RIG['nodes']+=[(s_*4.445,6.4-8.45,2.14-Z0-.004) for s_ in(1,-1)]+[(s_*3.1,6.4-7.79,2.15-.17-.05-Z0-.004) for s_ in(1,-1)]+[(s_*2.15,6.4-7.42,2.13-.2-.05-Z0-.004) for s_ in(1,-1)]
for y,x in((1.05,.58),(-2.95,.52)): [rail('b',s_*x,y) for s_ in(1,-1)]
RIG['nodes'].append((0,6.4-5.8-.75,1.53-.12-.05-Z0-.004))
# engine faces: blades in front of the fan, spokes on the flame holder
for q in(1,-1):
    for i in range(22): a=2*math.pi*i/22; c=V((q*.80,-.045,-.22)); u=V((math.cos(a),0,math.sin(a))); t_=V((-math.sin(a),0,math.cos(a))); loft('Body',[[tuple(c+u*r+t_*e*r*.13+V((0,d,0))) for e,d in((-1,.0),(1,.05),(1,.044),(-1,-.006))] for r in(.09,.355)],'blade',cap0=True,cap1=True,sharp=20)
    lathe('Body',[(-.06,.10),(.02,.095),(.09,.06),(.13,.0005)],'steel',20,axis='Y',at=(q*.80,-.05,-.22)); [cyl('Body',(q*.80,-3.78,-.04),(q*.80+.36*math.cos(a),-3.78,-.04+.36*math.sin(a)),.012,'burner',6) for a in[2*math.pi*i/8 for i in range(8)]]; [lathe('Body',[(-.012,r),(-.012,r+.016),(.012,r+.016),(.012,r)],'burner',28,axis='Y',at=(q*.80,-3.79,-.04),flip=True) for r in(.13,.24)]
# ---- facts for the exporter and the config
hulls(RB,[(-.25,1.35),(1.3,2.65),(2.6,4.65),(4.6,7.05),(7.0,9.45),(9.4,11.8)],'body'); 
for s_ in(1,-1): hulls([[V((p.x,s_*p.y,p.z)) for p in r] for r in NR_],[(4.0,5.6),(5.5,7.1),(7.05,9.1),(9.05,11.5)],'nac')
RIG['plan']=dict(wing=[(y,C0-wle(y),C0-wte(y)) for y in[.62+3.8*i/20 for i in range(21)]],stab=[(y,C0-a,C0-b) for y,z,a,b,h in tail(1)],fin=[(2.15*t,C0-(8.55+1.55*t),C0-(10.85+.42*t)) for t in(0,.5,1)],finroot=(1.02,.15),cant=8,stabz=-.14,wingz=.12)
RIG['wingcol']=[[tuple(KP((x,s_*y,wzz(y)+d))) for y in(1.3,2.8,4.4) for x in(wle(y)+.04,(wle(y)+wte(y))/2,wte(y)-.04) for d in(-wth(y)*.45,wth(y)*.45)] for s_ in(1,-1)]
RIG['fincol']=[[tuple(KP((x,s_*(1.02+.30*t+d),2.25+2.15*t))) for t in(.1,1) for x in(8.55+1.55*t,10.8+.42*t) for d in(-.03,.03)] for s_ in(1,-1)]
RIG['eng']=[(q*.80,6.4-11.42,2.06-Z0) for q in(1,-1)]; RIG['engend']=6.4-12.15; RIG['intake']=(0,2.2,-.35); RIG['cm']=[(q*1.29,-3.45,-.09) for q in(1,-1)]; RIG['gun']=(-.70,2.75,.22); RIG['org']=(0,0,0); RIG['muzzle']=(-.62,3.66,.20); RIG['nose']=C0+.20; RIG['gnd']=.36-Z0
RIG['arcs']=[(arc(t,c0,c1,ct,cw,top_,-.012),w_) for t,w_ in((.20,.03),(.49,.018),(.9,.03))]; RIG['side']=[arc(t,c0,c1,ct,cw,top_,.0)[k] for k in(0,24) for t in[.03+.9*i/14 for i in range(15)]]
cut(cylc((-.72,2.30,.20),(-.52,3.45,.20),.035,'dark')); finish_all('twin45',H,{'EjSeat':1.3,'MRLeg':1.3,'MLLeg':1.3,'MRAxle':1.3,'MLAxle':1.3,'NLeg':1.5,'NAxle':1.5,'NTyre':1.3,'Canopy':1.2,'Windscreen':1.2,'Radar':1.5})
