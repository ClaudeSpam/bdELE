"""ELE Stormhammer strike jet: swing wing, twin engine. Metres. x right, y forward, z up."""
import math,sys,os; H_=os.path.dirname(os.path.abspath(__file__)); import importlib.util
_s=importlib.util.spec_from_file_location('ftrshape',H_+'/../fighter/shape.py'); F=importlib.util.module_from_spec(_s); _s.loader.exec_module(F)
curve=F.curve; F.BX=BX=.50
TAB=[(7.4,.02,.02,.04,0,.01,2),(6.9,.17,.02,.18,-.15,.08,2),(6.0,.36,.03,.36,-.33,.18,2.1),(5.0,.50,.04,.50,-.46,.28,2.3),(4.0,.58,.05,.56,-.52,.36,2.4),(3.0,.62,.05,.60,-.55,.42,2.6),(2.0,.64,.05,.60,-.56,.45,2.8),(1.1,1.34,.08,.58,-.56,1.10,3.6),(-1.0,1.36,.08,.56,-.56,1.14,3.8),(-3.2,1.32,.08,.50,-.50,1.10,3.6),(-5.0,1.16,.06,.42,-.38,.95,3.2),(-5.7,1.08,.05,.40,-.34,.90,3.0)]
sec=lambda y,u:F.section(TAB,y,u)
GND=-1.55; ORG=(0,3.28,.05)
MP,MW,MR=(1.02,-1.75,-.25),(1.02,-1.75,GND+.36),.36
NP,NW,NR=(0,3.10,-.25),(0,3.10,GND+.26),.26; GZ=-.55
def _z(x,y,a,b):
    x=abs(x); P=[sec(y,a+(b-a)*i/24) for i in range(25)]
    for p,q in zip(P,P[1:]):
        lo_,hi=sorted((p[0],q[0]))
        if lo_<=x<=hi: t=(x-p[0])/((q[0]-p[0]) or 1); return p[1]+(q[1]-p[1])*t
    return P[-1][1] if abs(P[-1][0]-x)<abs(P[0][0]-x) else P[0][1]
up=lambda x,y:_z(x,y,0,1); lo=lambda x,y:_z(x,y,1,3)
WP=[(0,.55,-1.75),(4.8,-1.55,-2.55)]; WA=(1.45,0,.22); WT=.20; PIV=(1.70,-.45,.22); SWEEP=42    # moving wing, spread
GLV=[(1.20,2.70),(1.52,2.05),(2.02,.72),(2.12,-.25),(2.02,-1.85),(1.20,-2.25)]                    # fixed root glove
FP=[(0,-3.35,-5.45),(2.15,-4.95,-5.95)]; FA=(1.24,0,.34); CANT=4
SP=[(0,-4.45,-6.45),(2.05,-5.95,-6.95)]; SA_=(1.40,0,.02); SPIV=-5.65
CP=[(5.45,.02,.0,2),(5.0,.27,.17,2),(4.4,.39,.37,2),(3.6,.43,.46,2),(2.8,.41,.42,2),(2.0,.30,.27,2),(1.2,.10,.05,2)]
EX,EZ=.55,.03
MNT=[(1.86,.0,-.20),(-1.86,.0,-.20),(.62,1.75,-.68),(-.62,1.75,-.68),(.62,-1.35,-.68),(-.62,-1.35,-.68),(0,.35,-.68)]  # glove pylons, belly, middle
