"""ELE Remora wingman drone: every size, in metres. x right, y forward, z up."""
import math,sys,os; H_=os.path.dirname(os.path.abspath(__file__)); import importlib.util
_s=importlib.util.spec_from_file_location('ftrshape',H_+'/../fighter/shape.py'); F=importlib.util.module_from_spec(_s); _s.loader.exec_module(F)
curve=F.curve; F.BX=BX=.37; BY0,BY1,BZ=1.75,-1.55,.05
TAB=[(3.6,.012,-.04,-.03,-.05,.006,1.5),(3.1,.24,-.03,.10,-.13,.12,1.6),(2.3,.49,-.01,.23,-.25,.33,1.8),(1.3,.73,0,.32,-.33,.59,1.9),(0,.86,.01,.36,-.36,.72,2.0),(-1.3,.86,.01,.36,-.36,.72,2.0),(-2.3,.72,.01,.30,-.28,.58,2.2),(-3.1,.48,.01,.22,-.17,.38,2.4)]
sec=lambda y,u:F.section(TAB,y,u)
GND=-1.02; RX=(-.185,.185); RY=.10
MP,MW,MR=(.57,-.72,-.02),(.60,-.72,GND+.17),.17
NP,NW,NR=(0,2.02,-.02),(0,2.02,GND+.12),.13; GZ=-.42
def _z(x,y,a,b):
    x=abs(x); P=[sec(y,a+(b-a)*i/24) for i in range(25)]
    for p,q in zip(P,P[1:]):
        lo_,hi=sorted((p[0],q[0]))
        if lo_<=x<=hi: t=(x-p[0])/((q[0]-p[0]) or 1); return p[1]+(q[1]-p[1])*t
    return P[-1][1] if abs(P[-1][0]-x)<abs(P[0][0]-x) else P[0][1]
up=lambda x,y:_z(x,y,0,1); lo=lambda x,y:_z(x,y,1,3)
WP=[(0,.75,-1.25),(.22,.42,-1.24),(2.55,-1.10,-1.78)]; WA=(.74,0,.03)       # wing: span, leading, trailing edge; root
FP=[(0,-1.75,-3.05),(1.30,-2.72,-3.40)]; FA=(.42,0,.12); CANT=42                # leaning tail
ORG=(0,0,.05)                                                              # body part origin
