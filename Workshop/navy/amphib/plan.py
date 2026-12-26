"""Where every part sits, what it weighs. Ship frame: x right, y forward, z up, z=0 waterline."""
from lines import *
ORG={n:(0,(CUT[k]+CUT[k+1])/2,0) for k,n in enumerate(NAMES)}; ORG['House']=(ISL[0],ISL[1],ZD); [ORG.__setitem__(f'Lift{i}',(x,y,ZD)) for i,(x,y) in enumerate(LIFT)]
LC=(0,-56,FW+.98); LCM=60.; HZ=.5; FUEL=20000; MHOUSE,MLIFT,MV,MS,MG=190.,22.,14.,.7,4.
VLS={'V0':((9.9,-65,ZD+.34),'Stern'),'V1':((6,58,ZD+.34),'Bow')}; CIWS={'G0':((11.5,-75,ZD+.80),'Stern'),'G1':((-9.5,71,ZD+.80),'Bow')}
MVF=MV+8*MS; ON={'Bow':MVF+MG,'Fore':MLIFT,'Mid':MLIFT+MHOUSE+FUEL*.005+.1,'Waist':0,'Dock':0,'Stern':MVF+MG+LCM}
HULL={}
for k,n in enumerate(NAMES): v,c=vol(CUT[k+1],CUT[k]); HULL[n]=dict(mass=round(float(v)-ON[n],2),com=float(c)-ORG[n][1],vol=float(v),x=0.)
# weights off the centre line are balanced by the middle section
_m=MHOUSE*ISL[0]+MLIFT*sum(x for x,_ in LIFT)+MVF*sum(p[0] for p,_ in VLS.values())+MG*sum(p[0] for p,_ in CIWS.values()); HULL['Mid']['x']=-_m/HULL['Mid']['mass']
SEATS=[('SeatHelm',(-.75,8.1,D1+.47),0),('SeatCaptain',(.75,8.1,D1+.47),0)]+[(f'SeatOps{i+1}',(x+math.sin(math.radians(a))*.62,y-math.cos(math.radians(a))*.62,F1+.38),a) for i,(x,y,a) in enumerate(CONS)]
SHAFT=(7.4,-77.05,3.7); RUD=(7.4,-79,0)

CELLS=[(x*.78,y) for y in(-.62,.62) for x in(-1.5,-.5,.5,1.5)]
FOLD={'Fore':[('Lift',MLIFT,ORG['Lift0'],-2)],'Mid':[('Lift',MLIFT,ORG['Lift1'],-2)],'Stern':[('VLS',MV,VLS['V0'][0],-1)],'Bow':[('VLS',MV,VLS['V1'][0],-1)]}
def rel(n,p): o=ORG[n]; return(p[0]-o[0],p[1]-o[1],-(p[2]-o[2]))
def whole(n,full=False):
    "mass and weight centre from the section's origin (ship's axes) with what is built into it; full: with missiles and fuel"
    o=ORG[n]; L=[(HULL[n]['mass'],(HULL[n]['x'],HULL[n]['com'],HZ))]+[(MVF if full and q=='VLS' else m,(p[0]-o[0],p[1]-o[1],p[2]-o[2]+dz)) for q,m,p,dz in FOLD.get(n,[])]; M=sum(m for m,_ in L); return M,tuple(sum(m*c[i] for m,c in L)/M for i in range(3))
