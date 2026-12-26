"""One place for the airlifter's sizes. Blender axes: x right, y forward, z up; z=0 is the fuselage centreline, y=0 the bulkhead between nose and hold."""
import math,numpy as np
R=3.0; RI=2.84; FL=-2.0; GND=-3.6; HOLD=20.0; HW=2.02                      # skin, lining, hold floor, ground, hold length, floor half width
NOSE=[(0,3,-3,3),(2.4,3,-3,3),(3.8,2.93,-2.99,2.95),(5.0,2.68,-2.93,2.76),(5.9,2.3,-2.82,2.5),(6.7,1.5,-2.65,2.17),(7.4,.72,-2.42,1.74),(8.0,.02,-2.1,1.2),(8.35,-.5,-1.75,.72),(8.5,-1.0,-1.25,.2)]     # y,top,bottom,half width
# --- wide body (v2, after the user's reference): flat blended fuselage, twin booms, canted fins, full-width rear door
BW,BT,BB,BP=4.8,2.9,-2.5,4.4                 # hold body: half width, top, bottom, squareness
HW=3.8; HC=2.5; HR=.45                       # hold inside: half width, ceiling, corner radius
RAMP=7.0; RDOWN=math.degrees(math.asin((FL-GND)/RAMP)); RUP=39.5; TY=-6.0      # one ramp closes the whole back; TY is the end of the roof
LANE=1.75                                    # centre of each vehicle lane
ENG=[(9.6,),(13.9,)]; SEMI=26.0; BX=3.95     # engines, half span, boom centre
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
    """leading edge y, chord and height at span station x (measured from the centreline)"""
    d=x-BW; le=-5.2-.62*d+4.9*math.exp(-max(d,-.2)/1.5); te=-15.4-.255*d-2.2*math.exp(-max(d,-.2)/1.0); return le,le-te,1.72-.012*d
def thick(x): return float(np.interp(x,[4.4,6,8,14,24,26],[.98,.90,.76,.58,.27,.2]))/(.0909*wing(x)[1])      # upper bulge in metres, whatever the chord
AIR=[(1,0),(.7,.045),(.4,.078),(.2,.078),(.08,.056),(.02,.03),(0,0),(.02,-.02),(.08,-.034),(.2,-.044),(.4,-.045),(.7,-.026)]     # fraction of chord from the leading edge, thickness

FD=.2                                       # flight deck floor
STAIR=(.85,1.75,.70,3.52)                   # x0,x1, foot y, head y
DOORB=(-.62,.62,FL,-.40)                    # bulkhead doorway x0,x1,z0,z1
CREWD=(1.9,2.85,FL,-.55)                    # crew door on the left: y0,y1,z0,z1
FRONT=[(6.45,7.2,3,26),(6.45,7.2,29,50)]; SIDEW=[(5.5,6.3,51,68),(4.6,5.35,51,66)]        # windows: y0,y1 and angle from the top
NS=sorted(smooth(NOSE,60))
def sect(tab,y): Y=[q[0] for q in tab]; return [float(np.interp(y,Y,[q[i] for q in tab])) for i in(1,2,3)]
def S(tab,y,a,d=0):
    """Point on the round cockpit lining at station y, a degrees from the top (right side positive), d metres outside it."""
    t,b,w=sect(tab,y); c,h=(t+b)/2,(t-b)/2; a=math.radians(a); return ((w+d)*math.sin(a),y,c+(h+d)*math.cos(a))
sm=lambda u:(lambda u:u*u*(3-2*u))(max(0,min(1,u)))
def body(y):
    """Outer skin at station y: half width, middle height, height above it, depth below it, squareness. y<=0 is the hold body."""
    if y<=0: c=.2; return BW,c,BT-c,c-BB,BP
    t,b,w=sect(NS,y); c=(t+b)/2; k=sm(y/4.4); W=w+(BW-w)*(1-k)**1.15; bo=max(b,-2.62) if y<6 else b; bo=BB+(bo-BB)*sm(y/3.5)
    return W,.2+(c-.2)*k,(BT-.2)+((t-c)-(BT-.2))*k,(.2-BB)+((c-bo)-(.2-BB))*k,BP+(2.0-BP)*sm(y/4.0)
def O(y,a,d=0):
    """Point on the outer skin; a is the same angle the lining uses, so windows line up."""
    W,c,ht,hb,p=body(y); a=math.radians(a); x,z=math.sin(a),math.cos(a); e=2/p; f=lambda v:math.copysign(abs(v)**e,v); return ((W+d)*f(x),y,c+((ht if z>=0 else hb)+d)*f(z))
def inside(x,z,y=0,d=0):
    W,c,ht,hb,p=body(y); return (abs(x)/(W+d))**p+(abs(z-c)/((ht if z>=c else hb)+d))**p
def out(x,y,z,d=-.05):
    """Pushes a point that would sit inside the body out to just under its skin."""
    if y>4 or y<-26: return x,y,z
    v=inside(x,z,min(y,0) if y<0 else y,d); W,c,ht,hb,p=body(max(y,0)); 
    if v>=1: return x,y,z
    k=max(v,1e-6)**(-1/p); return x*k,y,c+(z-c)*k
def hbox(d=0,n=5):
    """Hold inner section as a list of points from the floor on the right, over the ceiling, to the floor on the left."""
    w,c,r=HW+d,HC+d,HR; P=[(w,FL)]+[(w-r+r*math.cos(q),c-r+r*math.sin(q)) for q in np.linspace(0,math.pi/2,n)]; return P+[(-x,z) for x,z in P[::-1]]
# --- windshield: one faceted visor. Posts from the centre line back to the tip, each (y, angle) at the bottom and at the top
FRONT=SIDEW=[]
POST=[((7.28,0),(6.48,0)),((7.16,29),(6.36,23)),((6.76,53),(5.98,45)),((5.98,70),(5.30,60)),((4.70,77),(4.98,67))]
VQ=(0.,5.15,.95); VD=.10                     # point the pane edges aim at, and how far the visor stands off the skin
def panes(inset=0,d=VD):
    """Corner points of every pane: bottom front, bottom back, top back, top front, on both sides."""
    out=[]
    for s in(1,-1):
        for (b0,t0),(b1,t1) in zip(POST,POST[1:]):
            q=[np.array(O(y,s*a,d)) for y,a in(b0,b1,t1,t0)]
            if inset:
                n=np.cross(q[1]-q[0],q[3]-q[0]); n/=np.linalg.norm(n); c=sum(q)/4; L=[]
                for i in range(4):
                    e=q[(i+1)%4]-q[i]; m=np.cross(n,e/np.linalg.norm(e)); m=m if np.dot(m,c-q[i])>0 else -m; L.append((m,np.dot(m,q[i])+inset))
                q=[np.linalg.solve(np.array([L[i-1][0],L[i][0],n]),np.array([L[i-1][1],L[i][1],np.dot(n,q[i])])) for i in range(4)]
            out.append((s,[tuple(map(float,p)) for p in q]))
    return out
tk=lambda y:1-.12*sm(-y/5.6)                                    # the body narrows towards the tail; y from the end of the hold
