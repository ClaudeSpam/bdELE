"""ELE Meridian widebody family: every shared size lives here. Blender axes, metres: x right, y forward, z up; z=0 is the fuselage centreline."""
import math,numpy as np
J=(12.0,3.0,-8.0)                            # joints: nose|front cabin|centre|tail
GND=-3.95; FL=-.80                           # ground, main deck floor
RW,RH=2.10,2.16
#      y     top   bottom  halfW
FUS=[(19.75,-.58,-.68,.04),(19.62,-.38,-.86,.22),(19.25,-.10,-1.08,.48),(18.6,.26,-1.33,.82),(17.9,.63,-1.56,1.13),(17.0,1.10,-1.79,1.45),(16.0,1.53,-1.97,1.73),(15.0,1.84,-2.08,1.93),(14.0,2.03,-2.14,2.04),(13.0,2.13,-2.16,2.09),(12.0,2.16,-2.16,2.10),(-7.0,2.16,-2.16,2.10),(-8.0,2.16,-2.15,2.10),(-10.0,2.15,-1.98,2.07),(-12.5,2.10,-1.56,1.92),(-15.0,1.98,-.98,1.62),(-17.5,1.80,-.30,1.20),(-19.5,1.60,.28,.80),(-21.0,1.42,.72,.46),(-21.6,1.32,.88,.28)]
def _mono(tab):
    t=sorted(tab); Y=np.array([q[0] for q in t]); h=np.diff(Y); M=[]
    for i in(1,2,3):
        v=np.array([q[i] for q in t]); d=np.diff(v)/h; m=np.zeros(len(v)); m[0],m[-1]=d[0],d[-1]
        for j in range(1,len(v)-1): m[j]=0 if d[j-1]*d[j]<=0 else 2*d[j-1]*d[j]/(d[j-1]+d[j])
        M.append((v,m))
    return Y,h,M
_F=_mono(FUS)
def fus(y):
    Y,h,M=_F; y=min(max(y,Y[0]),Y[-1]); k=int(np.clip(np.searchsorted(Y,y,side='right')-1,0,len(h)-1)); u=(y-Y[k])/h[k]
    return [float((1+2*u)*(1-u)**2*v[k]+u*(1-u)**2*h[k]*m[k]+u*u*(3-2*u)*v[k+1]+u*u*(u-1)*h[k]*m[k+1]) for v,m in M]
def O(y,a,d=0):
    "point on the skin, a degrees from the top, right side positive"
    t,b,w=fus(y); a=math.radians(a); return ((w+d)*math.sin(a),y,(t+b)/2+((t-b)/2+d)*math.cos(a))
def SX(y,z,s=1,d=0):
    "point on the skin at height z"
    t,b,w=fus(y); q=(z-(t+b)/2)/((t-b)/2+d); return (s*(w+d)*math.sqrt(max(0,1-q*q)),y,z)
sm=lambda u:(lambda u:u*u*(3-2*u))(max(0,min(1,u)))
# ---- wing
XR,XK,XT,XE=1.62,7.6,18.3,21.5; XJ=13.7        # inside root, trailing-edge kink, start of the raked tip, tip, joint inner|outer wing
def wing(x):
    "leading edge y, chord, height, thickness ratio"
    le=5.2-.70*(x-2); te=-4.15-.08*(x-2) if x<XK else -4.598-.335*(x-XK); c=le-te
    if x>XT: s=(x-XT)/(XE-XT); c=1.97*(1-s**1.7)+.20*s; le-=.17*(x-XT)**2
    return le,c,-1.42+.095*(x-2)+.0042*max(0,x-2)**2,float(np.interp(x,[1.3,3,7.6,18,21.5],[.135,.125,.11,.095,.08]))
def af(u,t,cam=.018):
    "upper and lower height at chord fraction u (fractions of chord)"
    yt=5*t*(.2969*math.sqrt(u)-.126*u-.3516*u*u+.2843*u**3-.1036*u**4); p=.45; yc=cam/p**2*(2*p*u-u*u) if u<p else cam/(1-p)**2*(1-2*p+2*p*u-u*u); return yc+yt,yc-yt
def WPt(x,f,up=True,d=0):
    le,c,z,t=wing(x); a,b=af(f,t); return (x,le-f*c,z+c*(a if up else b)+(d if up else -d))
ENG=(6.7,-2.22,4.55)                          # engine: x, centre height, lip y
NR=1.30
MG=(3.25,-2.55,.46); NG=(0,14.7,.36)          # wheel sets: x, y, tyre radius
fin=lambda h:(-12.9-1.02*h,6.7-.68*h)         # leading edge y and chord at height h above z=1.85
FINH=6.3
stab=lambda x:(-15.6-.78*(x-.6),4.7-.485*(x-.6),1.05+.10*(x-.6)); STX=7.3
DOME=(-6.6,4.75,3.55,.62)                     # radar dome: y, height, radius, half thickness
BP=(-14.6,-1.35); BL=7.4                      # boom pivot y,z and length pulled in
RY0,RY1=-8.0,-15.6                            # cargo opening
FC,FW=-1.35,1.51; RUP=7.9; RLEN=7.4; RHW=1.38  # freighter: hold floor, half width at the floor; ramp angle when shut, length, half width
RA=62; HATCH=(5.97,9.23,-1.25,1.45)           # belly opening half angle; side cargo door y0,y1,z0,z1
FDK=0.0; EYE=(0,16.25,.75)                   # flight deck floor, pilots' eye point
DOORS=[13.05,6.8,-6.8,-13.0]; WINY=[round(11.8-.4*i,2) for i in range(int(20/.4))]; WINY=[y for y in WINY if min(abs(y-d) for d in DOORS)>.75]; WINT=[-8.2-.4*i for i in range(10)]
CAB0=(0,2.0,0)                                # origin of the cabin part
