"""Fighter sizes, shared by model, cockpit, exporter and craft. Design units; metres = units*S. y forward, z up."""
import math
S=.78; C=lambda a,b,t:a+(b-a)*t
JN,JT=2.6,-4.4                       # joints: nose|centre, centre|tail
BX,BY0,BY1,BZ=.75,.45,-4.25,-.06
RY=-1.56                             # where the bay's missile mounts sit along the body, metres       # weapons bay: half width, front, back, roof
GND=-1.28                            # ground, metres
MP,MW,MR=(.80,-1.56,-.08),(.90,-1.56,GND+.26),.26     # main gear pivot, axle, radius (metres)
NP,NW,NR=(0,2.20,-.12),(0,2.20,GND+.19),.19
GZ=-.50                              # height of the gear parts' own centre: high, so a hard landing never puts it in the ground
SEAT=(0,2.75,-.05)
def curve(tab,y):
    """smooth table: [(y,values...)], y falling"""
    if y>=tab[0][0]: return tab[0][1:]
    if y<=tab[-1][0]: return tab[-1][1:]
    i=next(k for k in range(len(tab)-1) if tab[k+1][0]<=y); p=[tab[max(0,min(len(tab)-1,i+k))] for k in(-1,0,1,2)]; h=p[1][0]-p[2][0]; t=(p[1][0]-y)/h; out=[]
    for c in range(1,len(tab[0])):
        m1=0 if p[0][0]==p[1][0] else (p[2][c]-p[0][c])/(p[0][0]-p[2][0])*h; m2=0 if p[2][0]==p[3][0] else (p[3][c]-p[1][c])/(p[1][0]-p[3][0])*h; d=p[2][c]-p[1][c]
        if d*m1<=0: m1=0
        if d*m2<=0: m2=0
        m1=math.copysign(min(abs(m1),3*abs(d)),d) if d else 0; m2=math.copysign(min(abs(m2),3*abs(d)),d) if d else 0
        out.append((2*t**3-3*t*t+1)*p[1][c]+(t**3-2*t*t+t)*m1+(-2*t**3+3*t*t)*p[2][c]+(t**3-t*t)*m2)
    return out
#        y    halfW  zChine top   bottom flatW  power
FORE=[(8.0,.012,-.10,-.09,-.11,.006,1.5),(7.4,.20,-.085,.075,-.20,.10,1.6),(6.5,.44,-.06,.24,-.29,.20,1.7),(5.4,.68,-.03,.40,-.39,.30,1.75),(4.2,.88,0,.53,-.49,.40,1.8),(3.0,1.00,.03,.60,-.56,.50,1.9),(1.5,1.05,.04,.62,-.60,.55,2.0),(-.4,1.05,.04,.60,-.6,.55,2.0),(-1.6,1.0,.03,.53,-.5,.5,2.0),(-2.8,.9,.02,.30,-.4,.5,2.0)]
WIDE=[(3.7,1.50,.06,.30,-.56,1.12,2.3),(2.4,1.60,.05,.42,-.60,1.16,2.3),(1.0,1.70,.04,.55,-.62,1.18,2.3),(-.8,1.74,.03,.60,-.62,1.15,2.3),(-2.8,1.70,.02,.54,-.58,1.08,2.4),(-4.6,1.52,.01,.44,-.50,1.0,2.6),(-5.9,1.36,0,.35,-.40,.95,2.9)]
def section(tab,y,u,hump=0):
    """u: 0 top middle, 1 chine, 2 bottom corner, 3 bottom middle (right half)"""
    W,zc,zt,zb,fw,p=curve(tab,y)
    if u<=1: a=u*math.pi/2; x=W*math.sin(a)**(2/p) if a>0 else 0; z=zc+(zt-zc)*max(0,math.cos(a))**(2/p*1.05); z+=hump*math.exp(-((x-.62)/.36)**2)*min(1,(1-u)*4)
    elif u<=2: t=u-1; x=C(W,fw,t)-.035*math.sin(t*math.pi); z=C(zc,zb,t)-.03*math.sin(t*math.pi)
    else:
        t=u-2; xb=min(BX,fw*.72); x=C(fw,xb,t/.35) if t<=.35 else C(xb,0,(t-.35)/.65); z=zb-.035*(1-(x/fw)**2)
    return x,z

CP=[(5.75,.05,.02,2.0),(5.3,.27,.17,2.0),(4.7,.40,.36,2.0),(4.1,.45,.47,2.0),(3.5,.44,.46,2.0),(2.9,.37,.36,2.0),(2.35,.26,.21,2.0),(1.95,.12,.07,2.0)]
def rail(y,k=1):
    "canopy edge: half width and height"
    w,h,_=curve(CP,y); F=curve(FORE,y); return w*k,section(FORE,y,min(.95,math.asin(min(1,(w*k/F[0])**(F[5]/2)))/(math.pi/2)))[1]-.03
def belly(x,y):
    "skin height under the wide body, metres in and out"
    x,y=abs(x)/S,y/S; T=WIDE if y<2.0 else FORE; P=[section(T,y,u/20) for u in range(20,61)]
    for p,q in zip(P,P[1:]):
        if q[0]<=x<=p[0]: return S*C(p[1],q[1],(p[0]-x)/max(1e-6,p[0]-q[0]))
    return S*P[-1][1]
WP=[(0,2.55,-3.75),(.25,2.20,-3.72),(3.75,-1.35,-2.72)]; WA=(1.45,0,.02); SP=[(0,-3.75,-6.55),(.30,-4.05,-6.72),(2.25,-5.70,-6.95)]; SA_=(1.48,0,-.02); FP=[(0,-2.35,-5.05),(2.15,-4.25,-5.55)]; FA=(1.18,0,.30); CANT=27; DIH=-2
def on(plan,at,sp,f,cant=None,dih=0):
    "point on a surface's chord plane at span sp, chord fraction f, in metres"
    for a,b in zip(plan,plan[1:]):
        if sp<=b[0]+1e-6: t=(sp-a[0])/(b[0]-a[0]); y0,y1=C(a[1],b[1],t),C(a[2],b[2],t); break
    q=math.radians(cant if cant is not None else dih); d=(math.sin(q),math.cos(q)) if cant is not None else (math.cos(q),math.sin(q)); return (S*(at[0]+sp*d[0]),S*C(y0,y1,f),S*(at[2]+sp*d[1]))

# ---- one-piece version, metres
RAILS=[(x*S,RY+.0) for x in(-.56,-.19,.19,.56)]; RLEN=2.0; RDROP=.42; PORT=(0,.55); PHW,PHL=.135,.34; ORG=(0,-.70,0); EOTS=(0,5.88*S,(section(FORE,5.9,3)[1]-.075)*S)
def PTOP(y):
    y/=S; R=[(1.35,.035),(.9,.05),(-.2,.055)]
    for a,b in zip(R,R[1:]):
        if b[0]<=y<=a[0]: t=(a[0]-y)/(a[0]-b[0]); return S*C(section(FORE,a[0],0)[1]+a[1],section(FORE,b[0],0)[1]+b[1],t)
_y=PORT[1]+PHL-.016; HINGE={'PortDoor':((-1,_y,PTOP(_y)),(1,_y,PTOP(_y)),13),'PortLid':((-PHW+.02,PORT[1]-.31,PTOP(PORT[1]-.31)),(-PHW+.02,PORT[1]-.16,PTOP(PORT[1]-.16)),-105)}
