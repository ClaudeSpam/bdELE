"""Numbers shared by export, config, paint and craft. Frame: x right, y forward (0 at model x=64), z up, 0 = ground."""
import re,os; H=os.path.dirname(os.path.abspath(__file__)); X0=64.; ORG=(0,0,6.5)
_s=open(H+'/tools.py').read(); from bisect import bisect_right; import math
_g={'bisect_right':bisect_right,'math':math}; exec(_s[_s.index('def curve(P)'):_s.index('MATS={}')],_g)
top,bot,wid,le,te,th,wz,EX=[_g[k] for k in('top','bot','wid','le','te','th','wz','EX')]; FANS=_g['FANS']; FR=_g['FR']
P=lambda x,y,z:(y,X0-x,z)                     # model point -> frame
K=lambda x,y,z:(y,X0-x,ORG[2]-z)              # model point -> part space (nose +Y, top -Z)
def half(x,z,gap=0):
    t,b,w=top(x)-gap,bot(x)+gap,wid(x)-gap; q=(z-(t+b)/2)/((t-b)/2); return 0 if abs(q)>=1 or w<=0 else w*(1-abs(q)**(2/EX))**(EX/2)
MAINX=[40.6+b*7.1+2.43 for b in range(5)]; MAINY=8.8; NOSEX=14.63; NOSEY=1.6; WR=.72
SURF={'FlapIn':(20.4,28.5,5.2,4.6),'FlapOut':(28.9,37.4,4.6,3.8),'Aileron':(37.8,47.6,3.8,2.2)}
ENG=[(74.6 if y<14 else 76.,s*y,z) for s in(1,-1) for y in(12.6,16.6) for z in(6.35,11.05)]
SILL=84.7; SILLZ=2.98; RAMPL=13.9; RAMPDOWN=math.degrees(math.atan2(2.92,13.6)); GUNS=[(29,top(29)-.06,1),(79,top(79)-.06,1),(25,bot(25)+.02,-1),(81.5,bot(81.5)+.02,-1)]
finy=lambda z:7.0+4.1*(z-10.4)/12.2
