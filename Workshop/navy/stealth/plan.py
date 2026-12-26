"""Where every part sits, what it weighs. Ship frame: x right, y forward, z up, z=0 waterline."""
from lines import *
ORG={'Bow':(0,45,0),'Fore':(0,27,0),'Mid':(0,9,0),'Waist':(0,-9,0),'Aft':(0,-27,0),'Stern':(0,-45.5,0),'House':(0,0,Z0),'Mast':(0,-2.5,D2),'Hangar':(0,-26,Z0),'Bay':(0,-49.2,1.15),'Dome':(0,42,-3.4)}
LOAD_={'House':95,'Mast':16,'Hangar':60,'Dome':9,'Bay':12,'Boat':2.3}; MV,MG,MS,MC=14.,24.,.7,1.4; FUEL=8000; HZ=.3      # HZ: height of the hull sections' own weight
ON={'Bow':LOAD_['Dome'],'Fore':2*MG,'Mid':LOAD_['House']+LOAD_['Mast']+MV+8*MS+FUEL*.005+.1,'Waist':MV+8*MC,'Aft':LOAD_['Hangar'],'Stern':LOAD_['Bay']+LOAD_['Boat']+.05}
HULL={}
for k,n in enumerate(NAMES): v,c=vol(CUT[k+1],CUT[k]); HULL[n]=dict(mass=round(float(v)-ON[n],2),com=float(c)-ORG[n][1],vol=float(v))
CONS=((-.62,5.9,8),(.62,5.9,-8),(-1.75,5.35,20),(1.75,5.35,-20))
SEATS=[('SeatHelm',(-1.05,5.07,D1+.47),0),('SeatCaptain',(1.05,5.07,D1+.47),0)]+[(f'SeatOps{i+1}',(x+math.sin(math.radians(a))*.62,y-math.cos(math.radians(a))*.62,F1+.38),a) for i,(x,y,a) in enumerate(CONS)]
SHAFT=(2.7,-52,3.0); RUD=(0,-53.3,2.9); BOATMASS=2.3
CELLS=[(x*.78,y) for y in(-.56,.56) for x in(-1.5,-.5,.5,1.5)]
FOLD={'Bow':[('Dome',LOAD_['Dome'],ORG['Dome'],ORG['Dome'])],'Mid':[('VLS',MV,(0,VY[0],ZD),(0,VY[0],ZD-1))],'Waist':[('VLS',MV,(0,VY[1],ZD),(0,VY[1],ZD-1))],
 'Aft':[('Hangar',LOAD_['Hangar'],ORG['Hangar'],(0,ORG['Hangar'][1],Z0+1.8))],'Stern':[('Bay',LOAD_['Bay'],ORG['Bay'],ORG['Bay'])],'House':[('Mast',LOAD_['Mast']+.1,ORG['Mast'],(0,-2.5,D2+2))]}
def whole(n):
    "mass and weight centre (from the part's origin) of a part with everything built into it"
    o=ORG[n]; L=[(HULL[n]['mass'],(0,o[1]+HULL[n]['com'],HZ)) if n in HULL else (LOAD_[n],(o[0],o[1],o[2]+2.4))]+[(m,c) for _,m,_,c in FOLD.get(n,[])]; M=sum(m for m,_ in L); return M,tuple(sum(m*c[i] for m,c in L)/M-o[i] for i in range(3))
def rel(n,p): o=ORG[n]; return(p[0]-o[0],p[1]-o[1],-(p[2]-o[2]))
