# Layout of the missile carrier in world metres (y forward, z up, ground 0). Same sums as ModuleELECarrier.Plan.
import math
O=(0,0,1.1); WR=.50; YF=-1.15; YM=-1.50; WALL=.07; PZ=1.50; R0=.50; SEG=1.5; TSEG=3.0
class Plan:
    def __init__(s,D,L,T):
        s.D,s.L,s.T=D,L,T; s.Ro=D/2+WALL; s.W=max(2.24,2*T*s.Ro+(T-1)*.08); s.yb=YM-L; s.yp=s.yb+.30; s.YE=s.yp-.10; s.h=s.Ro+.14; s.az=PZ+s.h
        s.x=[0] if T==1 else [-(s.Ro+.04),s.Ro+.04]; s.bed=YF-s.YE; s.load=.65*math.pi/4*D*D*L*T
        s.tubes=T*(math.pi*(D+.07)*L*.045+.5*D*D); m=7.2+.42*s.bed*s.W/2.24+s.tubes+.08*L
        s.nr=int(max(2,min(7,math.floor((s.bed-.5)/1.3),math.ceil((m+s.load)/9.4)-2))); s.mass=m+.33*s.nr
        s.ax=[1.50,.30]+[s.YE+1.10+1.3*k for k in range(s.nr)]; s.dx=(s.W-2.24)/2
        s.nodes=[(f'wheel{i}{q}',(sg*(.63+(s.dx if i>2 else 0)),y,.6)) for i,y in enumerate(s.ax,1) for sg,q in((-1,'L'),(1,'R'))]
        s.tn=[(x,s.yb+.14,-(s.az-1.1)) for x in s.x]; s.rn=[(x,s.yb+L/2,-(s.az+D/2-.02-1.1)) for x in s.x]
if __name__=='__main__':
    for a in((.6,3,1),(1.1,10.5,1),(1.2,10.5,2),(1.4,6,2),(2.2,16.75,1),(2.3,18,1),(1.5,18,2)): p=Plan(*a); print(a,f'W {p.W:.2f} YE {p.YE:.2f} axles {2+p.nr} mass {p.mass:.1f} load~{p.load:.1f} top {p.az+p.Ro:.2f}')
