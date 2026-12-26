"""One place for the destroyer's sizes. Blender axes: x right, y forward, z up. z=0 is the design waterline, y=0 amidships. Metres, sized for kerbals."""
import math,numpy as np
LOA=84.; BEAM=12.; CUT=[42,18,6,-10,-26,-42]; NAMES=['Bow','Fore','Mid','Aft','Stern']       # hull parts, bow to stern
#      y    deck z  deck half  water half  keel z  bilge squareness
TAB=[( 42.0, 5.70,  .03,  .00, 5.40, 1.2),
     ( 40.5, 5.62,  .85,  .00, 1.60, 1.2),
     ( 39.2, 5.55, 1.45,  .02, -.30, 1.3),
     ( 37.0, 5.42, 2.25,  .48,-2.10, 1.35),
     ( 34.0, 5.26, 3.15, 1.15,-2.90, 1.45),
     ( 28.0, 4.95, 4.45, 2.55,-3.30, 1.7),
     ( 20.0, 4.55, 5.45, 4.10,-3.40, 2.0),
     ( 10.0, 4.10, 5.95, 5.35,-3.40, 2.5),
     (  0.0, 3.85, 6.00, 5.75,-3.40, 2.8),
     (-14.0, 3.80, 6.00, 5.70,-3.30, 2.8),
     (-26.0, 3.80, 5.90, 5.35,-2.35, 2.5),
     (-36.0, 3.80, 5.65, 4.90,-1.25, 2.3),
     (-42.0, 3.80, 5.45, 4.55, -.75, 2.3)]
_t=sorted(TAB); _Y=np.array([q[0] for q in _t])
def _mono(i,y):
    v=np.array([q[i] for q in _t]); h=np.diff(_Y); d=np.diff(v)/h; m=np.zeros(len(v)); m[0],m[-1]=d[0],d[-1]
    for j in range(1,len(v)-1): m[j]=0 if d[j-1]*d[j]<=0 else 2*d[j-1]*d[j]/(d[j-1]+d[j])
    k=int(np.clip(np.searchsorted(_Y,y,side='right')-1,0,len(h)-1)); u=(y-_Y[k])/h[k]; return float((1+2*u)*(1-u)**2*v[k]+u*(1-u)**2*h[k]*m[k]+u*u*(3-2*u)*v[k+1]+u*u*(u-1)*h[k]*m[k+1])
def st(y): return [_mono(i,y) for i in range(1,6)]
def deck(y): return _mono(1,y)
def half(y,nb=14,nt=6):
    """Right half of the section at y, from the keel centre up to the deck edge."""
    zd,bd,bw,zk,p=st(y); P=[]
    if zk>=-.02: return [(bd*((i/(nb+nt))**.8),zk+(zd-zk)*(i/(nb+nt))) for i in range(nb+nt+1)]     # overhang: a plain wedge
    for i in range(nb+1): a=math.pi/2*i/nb; e=2/p; P.append((bw*math.sin(a)**e,zk*math.cos(a)**e))
    for i in range(1,nt+1): t=i/nt; P.append((bw+(bd-bw)*(t**.85),zd*t))
    return P
def side(y,z):
    """Half breadth of the hull at height z above water."""
    H=half(y); return float(np.interp(z,[q[1] for q in H],[q[0] for q in H]))
# superstructure, all in the ship frame
D1=6.45; D2=9.05                             # floor of the bridge deck and its ceiling (roof of the bridge)
FWD=(-9.0,8.6); HANG=(-26.0,-13.5); FD=(-42.0,-26.0)       # forward deckhouse, hangar block, flight deck (y ranges)
TUMB=math.tan(math.radians(8))               # all walls lean in by 8 degrees
VLSF=(9.6,16.4,2.35); VLSA=(-13.2,-9.4,2.35) # forward and aft launcher wells: y0,y1,half width
GUN=(24.0,)
def displacement(t=0.,n=160):
    """Volume below z=t, its centre along the ship and height."""
    V=My=Mz=0; ys=np.linspace(-LOA/2,LOA/2,n)
    def area(y):
        H=half(y,30,12); a=mz=0
        for (x0,z0),(x1,z1) in zip(H,H[1:]):
            if z0>=t: break
            zb=min(z1,t); xb=x0+(x1-x0)*((zb-z0)/(z1-z0) if z1>z0 else 0); d=(x0+xb)/2*(zb-z0)*2; a+=d; mz+=d*(z0+zb)/2
        return a,mz
    A=[area(y) for y in ys]
    for i in range(n-1): dy=ys[i+1]-ys[i]; v=(A[i][0]+A[i+1][0])/2*dy; V+=v; My+=v*(ys[i]+ys[i+1])/2; Mz+=(A[i][1]+A[i+1][1])/2*dy
    I=sum(2/3*side(y,t)**3*(ys[1]-ys[0]) for y in ys); return V,My/V,Mz/V,I/V
if __name__=='__main__':
    for t in(-.5,0,.5): V,y,z,bm=displacement(t); print(f'waterline {t:+.1f}: {V:.0f} t, centre of buoyancy y {y:.2f} z {z:.2f}, metacentre height above it {bm:.2f}')
