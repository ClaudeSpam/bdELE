"""Supercarrier sizes. Blender axes: x right, y forward, z up; z=0 design waterline, y=0 amidships. Metres."""
import math,numpy as np
LOA=220.; BEAM=26.; ZT=11.3; F=5.0; FD=12.5                  # hull top, hangar floor, flight deck
CUT=[110,74,37,0,-37,-74,-110]; NAMES=['Bow','Fore','Fwd','Mid','Aft','Stern']
TUMB=.05
#     y    top   half top  half water  keel  squareness
TAB=[(110,ZT,10.2,.05,9.0,1.2),(106,ZT,10.6,.05,3.0,1.2),(102,ZT,11.0,.10,-.5,1.3),(98,ZT,11.3,1.2,-4.6,1.5),(90,ZT,11.8,3.4,-6.4,1.9),(74,ZT,12.5,7.6,-6.5,2.6),
     (50,ZT,13.0,11.6,-6.5,3.5),(20,ZT,13.2,13.0,-6.5,4.5),(-40,ZT,13.2,13.0,-6.5,4.5),(-74,ZT,13.2,12.6,-6.0,3.6),(-92,ZT,13.0,11.4,-3.6,2.8),(-106,ZT,12.6,10.0,-1.6,2.5),(-110,ZT,12.4,9.6,-1.2,2.5)]
_t=sorted(TAB); _Y=np.array([q[0] for q in _t],float)
def _mono(i,y):
    v=np.array([q[i] for q in _t],float); h=np.diff(_Y); d=np.diff(v)/h; m=np.zeros(len(v)); m[0],m[-1]=d[0],d[-1]
    for j in range(1,len(v)-1): m[j]=0 if d[j-1]*d[j]<=0 else 2*d[j-1]*d[j]/(d[j-1]+d[j])
    k=int(np.clip(np.searchsorted(_Y,y,side='right')-1,0,len(h)-1)); u=(y-_Y[k])/h[k]; return float((1+2*u)*(1-u)**2*v[k]+u*(1-u)**2*h[k]*m[k]+u*u*(3-2*u)*v[k+1]+u*u*(u-1)*h[k]*m[k+1])
def st(y): return [_mono(i,y) for i in range(1,6)]
def deck(y): return FD
RISE=[1.0,2.2,F,8.0,11.0,ZT]                                 # rows above the water; F and 11 are the edges of the hangar openings
def half(y,nb=12,nt=None):
    """Right half of the section, keel to hull top."""
    zd,bd,bw,zk,p=st(y); P=[]; R=RISE if nt is None else [F,ZT]
    if zk>=-.02: n=nb+len(R); return [(bd*((i/n)**.8),zk+(zd-zk)*(i/n)) for i in range(n+1)]
    for i in range(nb+1): a=math.pi/2*i/nb; e=2/p; P.append((bw*math.sin(a)**e,zk*math.cos(a)**e))
    return P+[(bw+(bd-bw)*((z/zd)**.85),z) for z in R]
def side(y,z):
    H=half(y)
    for (x0,z0),(x1,z1) in zip(H,H[1:]):
        if z0<=z<=z1: return x0+(x1-x0)*((z-z0)/(z1-z0) if z1>z0 else 0)
    return H[-1][0] if z>H[-1][1] else 0
def vol(y0,y1,t=0.,n=60):
    """Water pushed aside between two stations, its centre along the ship and height."""
    ys=np.linspace(y0,y1,n); A=[]
    for y in ys:
        H=half(y,30); a=mz=0
        for (x0,z0),(x1,z1) in zip(H,H[1:]):
            if z0>=t: break
            zb=min(z1,t); xb=x0+(x1-x0)*((zb-z0)/(z1-z0) if z1>z0 else 0); d=(x0+xb)*(zb-z0); a+=d; mz+=d*(z0+zb)/2
        A.append((a,mz))
    V=My=Mz=0
    for i in range(n-1): dy=ys[i+1]-ys[i]; v=(A[i][0]+A[i+1][0])/2*dy; V+=v; My+=v*(ys[i]+ys[i+1])/2; Mz+=(A[i][1]+A[i+1][1])/2*dy
    return V,My/V,Mz/V
def waterplane(t=0.,n=200): ys=np.linspace(-110,110,n); return sum(2/3*side(y,t)**3*(ys[1]-ys[0]) for y in ys)
