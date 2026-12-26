"""Where everything on the carrier sits and what it weighs. Ship frame: x right, y forward, z up."""
from lines import *
ORG=dict(Bow=(0,92,0),Fore=(0,55.5,0),Fwd=(0,18.5,0),Mid=(0,-18.5,0),Aft=(0,-55.5,0),Stern=(0,-92,0),Deck=(0,0,FD),Island=(19.25,-30,FD))
HANG=(-74,37); IW=11.3                                       # hangar ends, half width inside
# flight deck edges: starboard and port half breadth by station
ER=[(-110,15.5),(-104,20),(-66,25.2),(42,25.2),(58,16),(74,12.6),(110,10.8)]; EL=[(-110,-15.5),(-104,-19),(-74,-20.5),(-40,-23.5),(8,-27),(38,-27),(50,-17),(62,-13.2),(110,-10.8)]
eR=lambda y:float(np.interp(y,*zip(*ER))); eL=lambda y:float(np.interp(y,*zip(*EL)))
# lifts: x0,x1,y0,y1 ; the first in the middle of the hangar, two on the starboard edge
LIFT=[(-2.5,11.0,8.0,27.0),(13.3,25.2,-62.0,-45.0),(13.3,25.2,-17.5,-1.0)]
STAIR=(9.9,11.1,-33.0,-29.6); FLIGHT=(-24.6,-33.0)           # hatch in the deck; foot and top of the stairs
AX=lambda y:3.0-(y+110)*21/148.; ANG=math.degrees(math.atan(21/148.)); SW=8.5       # landing strip centre line, angle to port, half width
DIR=(-math.sin(math.radians(ANG)),math.cos(math.radians(ANG)))
CAT=[((5.6,42.),(5.6,106.)),((-5.6,42.),(-5.6,106.)),((AX(-28)-1.5,-28.),(AX(34)-1.5,34.))]
JBD=11.5                                                     # distance of the deflector behind the start
WIRE=[-86.,-78.,-70.,-62.]; WW=9.2; BALL=(-24.6,-50.,FD+.9)
# island outline and storeys
IS=[(23.0,-40.0),(23.0,-22.0),(21.0,-19.5),(17.5,-19.5),(15.5,-22.0),(15.5,-40.0)]; L1,L2,L3,L4=FD+.10,FD+2.6,FD+5.1,FD+7.7
STEPS=[(21.2,22.2,-38.0,-35.1),(21.2,22.2,-33.6,-30.7)]      # x0,x1,foot,top of the two inside stairs
VLS=[(19.6,47.0),(16.6,-100.0)]; CIWS=[(-15.0,56.0,11.2),(-22.0,-88.0,11.2),(22.9,-88.0,11.2)]; RAD=(19.25,-33.0,31.0)
PROP=[(3.2,-93.,-4.3),(-3.2,-93.,-4.3),(7.6,-86.,-4.2),(-7.6,-86.,-4.2)]; RUD=[(3.2,-98.5,-1.9),(-3.2,-98.5,-1.9)]
MASS=dict(Deck=2600.,Island=420.); STORES=dict(LiquidFuel=30000,MonoPropellant=2000); MVLS,MSAM,MCIWS=14.,.7,4.
SECV={n:vol(CUT[i+1],CUT[i]) for i,n in enumerate(NAMES)}; V0,YB,ZB=vol(-110,110,n=220)
AVGAS=STORES['LiquidFuel']*.005+STORES['MonoPropellant']*.004
DECKY=-18.5                                                  # the flight deck's weight sits over the midship section that carries it
_top=[(MASS['Deck'],DECKY,FD-.6),(MASS['Island'],-30.,FD+5),(AVGAS,-18.5,0.),(8.,-88,12)]+[(MVLS+8*MSAM,y,FD-1.5) for _,y in VLS]+[(MCIWS,y,12.) for _,y,_ in CIWS]
_tm=sum(q[0] for q in _top); _ty=sum(q[0]*q[1] for q in _top)/_tm
# every section weighs the water it pushes aside; the midship one is lighter by what stands on it, so the joints carry little
HM=V0-_tm; _raw={n:SECV[n][0]-(_tm if n=='Mid' else 0) for n in NAMES}; _k=HM/sum(_raw.values()); _raw={n:v*_k for n,v in _raw.items()}
_want=(V0*YB-_tm*_ty)/HM; _now=sum(_raw[n]*SECV[n][1] for n in NAMES)/HM; DCOM=_want-_now
HULL={n:dict(mass=round(float(_raw[n]),1),com=float(SECV[n][1]+DCOM-ORG[n][1])) for n in NAMES}; HCOM=1.2
BALX=-.339*25748/sum(h['mass'] for h in HULL.values())  # port ballast against the island's weight
SEATS=[('SeatHelm','Helm',(17.9,-22.6,L3+.47),0),('SeatCaptain','Captain',(20.6,-22.6,L3+.47),0),('SeatBoss','Air boss',(17.75,-33.0,L3+.47),90),('SeatPlot1','Flag officer',(18.9,-22.45,L2+.47),0),('SeatPlot2','Air plot',(17.6,-22.45,L2+.47),0),('SeatPlot3','Surface plot',(20.2,-22.45,L2+.47),0),('SeatPlot4','Weapons',(17.35,-30.6,L2+.47),90)]
# ---- one-part ship: guns, cells, people
CWP=[(x+(.9 if x>0 else -.9),y,z) for x,y,z in CIWS]; CWZ=2.0                                    # tub floor points; height of the gun's pitch axis
CELL=[(q*.78,y) for y in(-.62,.62) for q in(-1.5,-.5,.5,1.5)]; CIDX=((1,2,3,4,9,10,11,12),(5,6,7,8,13,14,15,16)); VZ=FD+.02
sect=lambda y:next((n for i,n in enumerate(NAMES) if CUT[i]>=y>CUT[i+1]),'Bow' if y>0 else 'Stern')
# lean, left arm forward, left arm out, right arm forward, right arm out, arm swing, leg swing, swings a second
POSES=dict(Stand=(0,5,8,5,8,2,0,.2),Walk=(3,0,8,0,8,28,28,1.6),Run=(12,25,10,25,10,45,42,2.6),Come=(0,125,12,125,12,28,0,1.1),Hold=(0,172,8,172,8,3,0,.4),Tension=(0,0,90,170,18,8,0,.9),Launch=(38,0,12,115,4,0,0,0),Halt=(0,0,90,0,90,3,0,.4),Work=(26,75,8,75,8,18,0,1.3),Level=(0,0,90,0,90,4,0,.5),High=(0,0,135,0,135,4,0,.5),Low=(0,0,48,0,48,4,0,.5),WaveOff=(0,165,25,165,25,35,0,2))
HANDS=[('cat',0,9.8,47,270),('cat',0,10.6,43.2,270),('cat',1,-9.8,47,90),('cat',1,-10.6,43.2,90),('cat',2,3.4,-20,270),('cat',2,4.0,-23.5,270),('lift',0,12.2,17.5,270),('lift',1,12.3,-53.5,90),('lift',2,12.3,-9,90),('fuel',0,14.3,-34,270),('fuel',1,14.3,-35.3,270),('arms',0,14.3,-26,270),('arms',1,14.3,-27.3,270),('wire',0,13.2,-68.5,270),('wire',1,13.2,-70,270),('lso',0,-17.5,-69,172)]
AMMO=12000; _use=[(AVGAS,-18.5)]+[(8*MSAM,y) for _,y in VLS]+[(AMMO*.000741,0)]; DRY=V0-sum(q[0] for q in _use); ZG=(HM*HCOM+sum(q[0]*q[2] for q in _top))/(HM+_tm)
SEC={n:(DRY*SECV[n][0]/sum(q[0] for q in SECV.values()),SECV[n][1]) for n in NAMES}; YG=sum(m*y for m,y in SEC.values())/DRY; SEC={n:(m,y+YB-YG) for n,(m,y) in SEC.items()}
if __name__=='__main__':
    M=HM+_tm; zg=(HM*HCOM+sum(q[0]*q[2] for q in _top))/M; bm=waterplane()/V0; print(f'displacement {V0:.0f} t, lift centre y {YB:.2f} z {ZB:.2f}; weight centre z {zg:.2f}; righting height {ZB+bm-zg:.2f}; hull trim shift {DCOM:.2f}'); print(HULL)

# deck gear: kind, model, x, y, heading, half width, top speed; blocks are what nothing drives through (first two: wings neither)
GEARS=[('tug','CarTug',22.4,6.4,270,1.4,3.2),('fire','CarFire',22.4,3.1,270,1.5,4.0),('crane','CarCrane',20.6,-75.5,0,2.4,1.4),('trolley','CarTrolley',22.8,9.4,270,.9,1.8),('power','CarPower',22.8,12.0,270,1.0,2.4)]
PARK=(20.2,25.2,1.4,13.6); GBLOCK=[(15.5,23,-40.6,-19.4),PARK,(9.7,11.3,-33.4,-29.2),(17.3,21.9,44.6,49.4),(14.3,18.9,-102.4,-97.6)]
EDGES=[(1,-41,0),(1,-35,1),(1,-29,0),(1,-23,0),(1,-68.2,1),(1,6.5,0),(1,70,0),(1,77.2,0),(-1,13,0),(-1,19.3,1),(-1,25.6,0),(-1,31.9,0),(-1,70,0),(-1,77.2,0)]   # side, station, with aerial
