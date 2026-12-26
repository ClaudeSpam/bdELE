"""ELE Shard, buildable version of blender/shard (same outline and heights). Metres; x right, y forward, z up; the sharp edge is z=0.
One change from the drawing: nose, windscreen and spine have a narrow flat strip in the middle, so the pilot looks through a flat pane and the tanker port has a flat seat."""
import math
L=lambda t:(4.2*t,6.2-9.6*t,0); TE=.741
N=L(0); A_=L(.26); A=L(.5); T1=L(1); T2=(4.4,-4.75,0); K=(1.7,-4.75+2.7*TE,0); Q=(0,K[1]-1.7*TE,0)
W=(.20,4.02,.60); C1=(.62,2.85,.74); CB=(.64,1.55,.96); P=(.17,2.30,1.42); D=(.24,.55,1.20); S1=(1.22,1.05,.86); S2=(1.22,-1.35,.66); R=(.24,-2.45,.60)
def pz(a,b,c,x,y):
    u=[b[i]-a[i] for i in range(3)]; v=[c[i]-a[i] for i in range(3)]; n=(u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]); return a[2]-(n[0]*(x-a[0])+n[1]*(y-a[1]))/n[2]
B0=(1.78,.30,.36); B1=(4.08,-3.72); B1=(*B1,pz(A,T1,B0,*B1))
def end(z): c0=(1.78,-1.70,z); c=(4.16,-4.28); c1=(*c,pz(B0,B1,c0,*c)); return c0,c1,pz(c0,c1,K,T2[0],T2[1])
_l,_h=.02,.6
for _ in range(60):
    _m=(_l+_h)/2; _l,_h=(_m,_h) if (end(_m)[2]>0)==(end(_l)[2]>0) else (_l,_m)
C0,C1w,_=end(_m)
BF=(0,3.6,-.36); U1=(1.0,2.75,-.50); U2=(1.0,-1.70,-.46); m_=lambda p:(-p[0],p[1],p[2])
TOP=[(N,A_,W),(W,A_,C1),(W,C1,P),(C1,CB,P),(P,CB,D),(C1,S1,CB),(CB,S1,D),(A_,S1,C1),(A_,A,S1),(D,S1,S2),(D,S2,R),(S1,A,B0),(S1,B0,S2),(B0,C0,S2),(A,T1,B1,B0),(B0,B1,C1w,C0),(C0,C1w,T2,K),(T1,T2,C1w,B1),(S2,C0,K),(S2,K,Q),(S2,Q,R)]
TOPC=[(N,W,m_(W)),(W,P,m_(P),m_(W)),(P,D,m_(D),m_(P)),(D,R,m_(R),m_(D)),(R,Q,m_(R))]
BOT=[(N,BF,A_),(A_,BF,U1),(A_,U1,A),(A,K,T2,T1),(A,U1,U2),(A,U2,K),(K,U2,Q)]; BOTC=[(BF,U1,m_(U1)),(U1,U2,m_(U2),m_(U1)),(U2,Q,m_(U2))]
def _in(t,x,y):
    s=[(b[0]-a[0])*(y-a[1])-(b[1]-a[1])*(x-a[0]) for a,b in zip(t,t[1:]+t[:1])]; return all(q>-1e-7 for q in s) or all(q<1e-7 for q in s)
def _h_(F,x,y):
    x=abs(x)
    for t in F:
        if _in(t,x,y): return pz(t[0],t[1],t[2],x,y)
    raise ValueError((x,y))
top=lambda x,y:_h_(TOP+TOPC,x,y); bot=lambda x,y:_h_(BOT+BOTC,x,y)
le=lambda x:6.2-abs(x)*9.6/4.2 if abs(x)<4.2 else T1[1]+(abs(x)-4.2)/.2*(T2[1]-T1[1]); te=lambda x:K[1]-(1.7-abs(x))*TE if abs(x)<1.7 else K[1]-(abs(x)-1.7)*TE
GND=-1.35; ORG=(0,1.2,0); XJ=2.16                               # wings come off at XJ
# wheels: pivot, wheel centre, radius, fold angle, hinge-side
MP,MW,MR=(1.27,.45,.05),(1.42,.45,GND+.32),.32; NP,NW,NR=(0,3.95,-.05),(0,3.95,GND+.20),.20; MF,NF=-98,97; GZ=-.40
MWELL=[(1.17,.62),(1.56,.62),(1.56,-1.02),(1.17,-1.02)]; NWELL=[(-.13,5.28),(.13,5.28),(.13,3.82),(-.13,3.82)]
BZ=.12; KEEL,BX=.035,.955; BAYH=[(KEEL,2.72),(BX,2.62),(BX,-1.10),(KEEL,-1.00)]; BMID=.50
RAIL=[(.26,.80),(.73,.80),(-.26,.80),(-.73,.80),(.495,.80),(-.495,.80)]
SEAT=(0,2.20,.42); CAN=[W,C1,CB,m_(CB),m_(C1),m_(W)]; CHY,CHZ=1.55,1.235
STEP=[(-1.20,3.39),(-.17,3.39),(-.17,2.97),(-1.20,2.97)]; FUEL=[(1.08,2.45),(1.34,2.45),(1.34,2.17),(1.08,2.17)]; PORT=(0,-.80); PHW,PHL=.17,.40
EXH=[(.80,.40),(1.52,.40),(1.52,.10),(.80,.10)]                 # x, distance ahead of the back edge
INT=[(1.21,2.46),(1.56,2.12),(1.66,1.66),(1.33,1.45)]
# fin: plane holds the flight direction. span h, yLead, yTrail
CANT=48; FO=(.34,0,.15); FP=[(0,-2.30,-3.45),(1.80,-4.45,-5.25)]; FS=.66; FT=.10
EL=[(2.24,3.16),(3.20,4.10)]; EC=lambda x:.62-.10*(x-2.2)       # elevon span and chord
def fin(h,k,n=0):
    a=math.radians(CANT); t=h/1.80; b=FP[0][1]+(FP[1][1]-FP[0][1])*t; c=FP[0][2]+(FP[1][2]-FP[0][2])*t; return (FO[0]+h*math.sin(a)+n*math.cos(a),b+(c-b)*k,FO[2]+h*math.cos(a)-n*math.sin(a))
# every hinge once: two points on the axis and the opening angle (right hand round first->second point)
def _hl(x,y0,y1,fn): return ((x,y0,fn(x,y0)),(x,y1,fn(x,y1)))
HINGE={}
for _q,_s in((1,'R'),(-1,'L')):
    HINGE[f'M{_s}Door']=(*_hl(_q*1.56,-1.02,.62,bot),-_q*84); HINGE[f'NDoor{_s}']=(*_hl(_q*.13,3.82,5.28,bot),-_q*92); HINGE['doorO'+_s]=(*_hl(_q*BX,-1.10,2.62,bot),-_q*94); HINGE['doorI'+_s]=(*_hl(_q*KEEL,-1.0,2.72,bot),_q*88)
HINGE['Canopy']=((-1,CHY,CHZ),(1,CHY,CHZ),40); HINGE['FuelDoor']=(*_hl(1.34,2.17,2.45,bot),-105)
_y=PORT[1]+PHL-.006; HINGE['PortDoor']=((-1,_y,top(0,_y)),(1,_y,top(0,_y)),13); HINGE['PortLid']=(*_hl(-.15,PORT[1]-.36,PORT[1]-.19,top),-105)
RZ=BZ-.075
# F-35 style ladder: a thin toothed panel in the lower side skin, a square telescoping mast behind it. Drawn stowed: the mast lies along -y.
LDO=[(-1.055,3.20),(-1.255,3.20),(-1.345,2.99),(-1.275,2.85),(-1.40,2.70),(-1.36,2.47),(-1.25,2.53),(-1.14,2.43),(-1.055,2.50),(-1.045,2.68),(-1.09,2.83),(-1.045,2.98)]
LP=(-1.17,3.065,-.065); _n=math.hypot(.17,1); LD=(-.17/_n,0,-1/_n); LS=LD; LA=(LD[2],0,-LD[0])    # pivot, way down when out, aft side when stowed, outward
def lad(u,s,t): return tuple(LP[i]+(0,-u,0)[i]+s*LS[i]+t*LA[i] for i in range(3))
LSEG=[(.0,.52,.043),(.05,.535,.034),(.10,.55,.026)]; LEXT=[.38,.36]                       # start, end, half width; how far 2 and 3 slide out
_h=lambda x:(x,3.20,bot(-x,3.20))
HINGE['LadderDoor']=(_h(-1.055),_h(-1.255),-104); HINGE['Mast1']=(LP,tuple(LP[i]+LA[i] for i in range(3)),-90)
FEET={'Foot0':(.215,-1,.043,1.5),'Foot1':(.48,1,.043,1),'Foot2':(.50,-1,.034,1),'Foot3':(.525,1,.026,1)}
for _k,(_u,_s,_w,_b) in FEET.items(): HINGE[_k]=(lad(_u,_s*(_w+.012),0),lad(_u,_s*(_w+.012),1),90*_s)
PAR={'Mast2':'Mast1','Mast3':'Mast2','Foot0':'Mast1','Foot1':'Mast1','Foot2':'Mast2','Foot3':'Mast3'}; SLIDE={'Mast2':-LEXT[0],'Mast3':-LEXT[1]}
LWHEN={'LadderDoor':(0,.32),'Mast1':(.24,.62),'Mast2':(.55,.86),'Mast3':(.60,.90),'Foot0':(.60,.76),'Foot1':(.62,.80),'Foot2':(.78,.94),'Foot3':(.84,1)}
HINGE['CanGlass']=HINGE['Canopy']

# ---- one-piece version: radar bay in the nose under a lid, sensor window under the chin, bay rails on pistons
WCEIL=lambda x,y:.10+(y-3.82)/1.46*(top(.13,5.28)-.035-.10)                   # roof of the nose wheel well, slopes with the folded leg
NLID=[(.17,4.12),(.43,4.34),(.36,4.72),(.14,5.02),(-.14,5.02),(-.36,4.72),(-.43,4.34),(-.17,4.12)]
_z=top(0,4.12); HINGE['NoseLid']=((-1,4.12,_z),(1,4.12,_z),64)
EOTS=(0,5.50,bot(0,5.50)-.040); ELOOK=[(.125,5.70),(.150,5.52),(.105,5.315)]
RAILS=[(.26,.80),(.73,.80),(-.26,.80),(-.73,.80)]; RLEN=1.35; RDROP=.42
