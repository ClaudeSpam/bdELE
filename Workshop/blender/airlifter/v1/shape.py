"""One place for the airlifter's sizes. Blender axes: x right, y forward, z up; z=0 is the fuselage centreline, y=0 the bulkhead between nose and hold."""
import math,numpy as np
R=3.0; RI=2.84; FL=-2.0; GND=-3.6; HOLD=20.0; HW=2.02                      # skin, lining, hold floor, ground, hold length, floor half width
NOSE=[(0,3,-3,3),(2.4,3,-3,3),(3.8,2.93,-2.99,2.95),(5.0,2.68,-2.93,2.76),(5.9,2.3,-2.82,2.5),(6.7,1.5,-2.65,2.17),(7.4,.72,-2.42,1.74),(8.0,.02,-2.1,1.2),(8.35,-.5,-1.75,.72),(8.5,-1.0,-1.25,.2)]     # y,top,bottom,half width
TAIL=[(0,3,-3,3),(-1.2,3,-2.74,3),(-3,3,-2.2,2.97),(-5,3,-1.42,2.86),(-7,2.98,-.62,2.62),(-9,2.95,.22,2.25),(-11,2.9,.95,1.75),(-13,2.8,1.55,1.15),(-14.4,2.66,1.95,.55),(-14.8,2.55,2.15,.2)]        # measured from the end of the hold
RAMP=7.0; RDOWN=math.degrees(math.asin((FL-GND)/RAMP)); RUP=12.0; DOOR=(-6.87,-11.0)     # ramp length, its angle down, its angle shut, cargo door from-to
RT=dict(root=8.0,tip=2.7,semi=20.0,sweep=.50,anh=3.0,le=-6.2,z=3.05)              # wing: leading edge of the root at the centreline
ENG=[(7.2,),(12.8,)]
def ring(t,b,w,y,n=48,p=2.0,a0=0,a1=360,k=1.0):
    c=(t+b)/2; h=(t-b)/2; o=[]
    for i in range(n+(a1-a0<360)):
        a=math.radians(a0+(a1-a0)*i/n); x,z=math.sin(a),math.cos(a); e=2/p; o.append((w*k*math.copysign(abs(x)**e,x),y,c+h*k*math.copysign(abs(z)**e,z)))
    return o                                                                       # starts at the top, goes round by the right side
def at(tab,y): t=sorted(tab); return [float(np.interp(y,[q[0] for q in t],[q[i] for q in t])) for i in(1,2,3)]
def smooth(tab,n):
    """More rings, on a monotone cubic through the table."""
    t=sorted(tab); Y=np.array([q[0] for q in t],float); out=[]
    ys=np.interp(np.linspace(0,1,n),np.linspace(0,1,len(Y)),Y); V=[]
    for i in(1,2,3):
        v=np.array([q[i] for q in t],float); h=np.diff(Y); d=np.diff(v)/h; m=np.zeros(len(v)); m[0],m[-1]=d[0],d[-1]
        for j in range(1,len(v)-1): m[j]=0 if d[j-1]*d[j]<=0 else 2*d[j-1]*d[j]/(d[j-1]+d[j])
        k=np.clip(np.searchsorted(Y,ys,side='right')-1,0,len(h)-1); u=(ys-Y[k])/h[k]
        V.append((1+2*u)*(1-u)**2*v[k]+u*(1-u)**2*h[k]*m[k]+u*u*(3-2*u)*v[k+1]+u*u*(u-1)*h[k]*m[k+1])
    return [(float(y),*(float(v[i]) for v in V)) for i,y in enumerate(ys)]
def wing(x):
    """leading edge y, chord and height at span station x"""
    r=RT; u=x/r['semi']; return r['le']-r['sweep']*x, r['root']+(r['tip']-r['root'])*u, r['z']-x*math.tan(math.radians(r['anh']))
AIR=[(1,0),(.7,.045),(.4,.078),(.2,.078),(.08,.056),(.02,.03),(0,0),(.02,-.02),(.08,-.034),(.2,-.044),(.4,-.045),(.7,-.026)]     # fraction of chord from the leading edge, thickness

FD=.2                                       # flight deck floor
STAIR=(.85,1.75,.70,3.52)                   # x0,x1, foot y, head y
DOORB=(-1.62,-.78,FL,-.62)                  # bulkhead doorway x0,x1,z0,z1
CREWD=(2.0,2.9,FL,-.62)                     # crew door on the left: y0,y1,z0,z1
FRONT=[(6.45,7.2,3,26),(6.45,7.2,29,50)]; SIDEW=[(5.5,6.3,51,68),(4.6,5.35,51,66)]        # windows: y0,y1 and angle from the top
NS=sorted(smooth(NOSE,60)); TS=sorted(smooth(TAIL,60))
def sect(tab,y): Y=[q[0] for q in tab]; return [float(np.interp(y,Y,[q[i] for q in tab])) for i in(1,2,3)]
def S(tab,y,a,d=0):
    """Point on a lofted skin at station y, a degrees round from the top (right side positive), d metres outside it."""
    t,b,w=sect(tab,y); c,h=(t+b)/2,(t-b)/2; a=math.radians(a); return ((w+d)*math.sin(a),y,c+(h+d)*math.cos(a))
XO=lambda y:min(1.98,.86*sect(TS,y)[2])     # half width of the cargo opening in the tail
def cut(y,x):
    """Angle at which the tail skin's underside reaches half width x."""
    return 180-math.degrees(math.asin(min(1,x/sect(TS,y)[2])))
