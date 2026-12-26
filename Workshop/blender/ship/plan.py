"""Where every ship part sits, what it weighs and what it is called. Ship frame: x right, y forward, z up, z=0 waterline."""
import math; from lines import *
ORG={'Bow':(0,30,0),'Fore':(0,12,0),'Mid':(0,-2,0),'Aft':(0,-18,0),'Stern':(0,-34,0),'House':(0,0,3.7),'Mast':(0,0,D2),'Stack':(0,-6.5,D1),'Hangar':(0,-19.6,3.7),'Dome':(0,35.6,-3.7)}
LOAD_={'House':58,'Mast':11,'Stack':7,'Hangar':42,'Dome':9}
VLS=[(14.9,deck(14.9)+.02),(12.3,deck(12.3)+.02),(-11.3,deck(-11.3)+.02)]; GUNY=24.0; MV,MG,MT,MW,MS,MC=14.,17.,1.6,3.,.7,1.4
def vol(y0,y1,n=40):
    V=0; ys=np.linspace(y0,y1,n)
    def a(y):
        H=half(y,30,12); s=0
        for (x0,z0),(x1,z1) in zip(H,H[1:]):
            if z0>=0: break
            zb=min(z1,0); xb=x0+(x1-x0)*((zb-z0)/(z1-z0) if z1>z0 else 0); s+=(x0+xb)*(zb-z0)
        return s
    A=[a(y) for y in ys]; v=[(A[i]+A[i+1])/2*(ys[1]-ys[0]) for i in range(n-1)]; V=sum(v); return V,sum(q*(ys[i]+ys[i+1])/2 for i,q in enumerate(v))/V
# what stands on each hull section; the section itself weighs what is left of the water it pushes aside
ON={'Bow':MG+LOAD_['Dome'],'Fore':2*MV+12*MS+4*MC,'Mid':LOAD_['House']+LOAD_['Mast']+LOAD_['Stack']+25+.1,'Aft':LOAD_['Hangar']+MV+8*MC+2*MT+1.6,'Stern':MW}
HULL={}
for k,n in enumerate(NAMES): v,c=vol(CUT[k+1],CUT[k]); HULL[n]=dict(mass=round(v-ON[n],2),com=c-ORG[n][1],vol=v)
SEATS=[('SeatHelm',(-1.05,4.72,D1+.47),0),('SeatCaptain',(1.05,4.72,D1+.47),0)]+[(f'SeatOps{i+1}',(x+math.sin(math.radians(a))*.62,y-math.cos(math.radians(a))*.62,4.06+.38),a) for i,(x,y,a) in enumerate(((-.65,7.1,8),(.65,7.1,-8),(-1.9,6.6,20),(1.9,6.6,-20)))]
if __name__=='__main__':
    for n,h in HULL.items(): print(n,h)
