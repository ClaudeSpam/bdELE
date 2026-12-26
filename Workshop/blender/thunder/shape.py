"""ELE Thunderhead heavy bomber (B-52 type): every size, in metres. x right, y forward, z up."""
import math,sys,os; H_=os.path.dirname(os.path.abspath(__file__)); import importlib.util
_s=importlib.util.spec_from_file_location('ftrshape',H_+'/../fighter/shape.py'); F=importlib.util.module_from_spec(_s); _s.loader.exec_module(F)
curve=F.curve; F.BX=BX=.80; BY0,BY1,BZ=2.9,-4.9,.25
TAB=[(14.7,.02,-.36,-.32,-.42,.01,1.5),(14.3,.33,-.36,-.06,-.68,.18,1.9),(13.4,.68,-.28,.26,-.95,.44,2.2),(12.5,.90,-.18,.66,-1.07,.66,2.4),(11.6,1.04,-.05,1.20,-1.13,.86,2.6),(10.4,1.15,0,1.36,-1.17,1.02,3.0),(8,1.18,0,1.36,-1.18,1.13,3.3),(-8,1.18,0,1.36,-1.18,1.13,3.3),(-11.6,1.02,.12,1.33,-.80,.90,3.0),(-14.6,.64,.36,1.18,-.12,.5,2.5),(-16.6,.30,.52,.86,.20,.24,2.1)]
sec=lambda y,u:F.section(TAB,y,u)
GND=-3.0; ORG=(0,9.5,-.4)
RX=(-.52,0,.52); RYS=(1.54,-1.0,-3.54)                              # bay mounts
MP,MW,MR=(1.50,-2.30,-.62),(1.50,-2.30,GND+.50),.50
NP,NW,NR=(0,7.30,-.62),(0,7.30,GND+.42),.42; GZ=-1.25
TP,TW,TR=(14.4,-7.6,-.08),(14.4,-7.6,GND+.27),.24                  # outriggers, stowed in the tip tanks
def _z(x,y,a,b):
    x=abs(x); P=[sec(y,a+(b-a)*i/24) for i in range(25)]
    for p,q in zip(P,P[1:]):
        lo_,hi=sorted((p[0],q[0]))
        if lo_<=x<=hi: t=(x-p[0])/((q[0]-p[0]) or 1); return p[1]+(q[1]-p[1])*t
    return P[-1][1] if abs(P[-1][0]-x)<abs(P[0][0]-x) else P[0][1]
up=lambda x,y:_z(x,y,0,1); lo=lambda x,y:_z(x,y,1,3)
WP=[(0,5.2,-2.2),(4.5,1.70,-4.1),(16.2,-7.42,-9.6)]; WA=(1.0,0,.92); WT=.80      # wing: span, leading, trailing edge; root
def wl(s):
    for a,b in zip(WP,WP[1:]):
        if s<=b[0]+1e-9: t=(s-a[0])/(b[0]-a[0]); return a[1]+(b[1]-a[1])*t,a[2]+(b[2]-a[2])*t
PODS=(5.4,9.9); PYL=2.75; TANK=13.4                                  # along the wing: engine pods, weapon pylon, tip tank
WR=(1.6,-.95,-3.5); WZ=.92-1.02                                      # pylon mounts
FP=[(0,-10.6,-16.0),(6.0,-14.3,-16.5)]; FA=(0,0,1.10)
SP=[(0,-11.9,-15.7),(5.2,-15.0,-16.7)]; SA_=(.50,0,.62)
