"""Stealth destroyer: sizes. x right, y forward, z up; z=0 waterline, y=0 amidships, metres. Flat facets everywhere."""
import math,numpy as np
LOA=110.; ZD=4.3; CUT=[55,36,18,0,-18,-36,-55]; NAMES=['Bow','Fore','Mid','Waist','Aft','Stern']
#      y    deck z deck half water half keel z
TAB=[( 55., 1.0,  .00,  .02,-1.0),( 51.,ZD, .06,1.10,-3.3),( 36.,ZD,2.80,4.80,-4.3),( 18.,ZD,4.80,7.05,-4.5),( 6.,ZD,5.20,7.50,-4.5),(-36.,ZD,5.20,7.50,-4.2),(-55.,ZD,4.70,6.90,-1.8)]
_t=sorted(TAB); _Y=[q[0] for q in _t]
def st(y): return [float(np.interp(y,_Y,[q[i] for q in _t])) for i in range(1,5)]
def deck(y): return st(y)[0]
def w(y): return st(y)[1]
def half(y,*_):
    zd,bd,bw,zk=st(y); zw=.25; b0=.24*bw; zc=max(-.02,zk*.5); return [(0,zk),(b0,zk),(b0+(bw-b0)*(zc-zk)/(zw-zk),zc),(bw,zw),(bd,zd)]
def side(y,z): H=half(y); return float(np.interp(z,[q[1] for q in H],[q[0] for q in H]))
def stations(a,b): return sorted({a,b,*[q for q in _Y if b<q<a]},reverse=True)
TUMB=.47                                     # walls of the deckhouse lean in 25 degrees
Z0,F1,D1,D2,ZM=4.2,4.56,7.00,9.60,14.6      # deckhouse foot, lower floor, bridge floor, roof, top of the mast
def mirror(P): return [(-x,y) for x,y in P[::-1]]
_h=[(4.3,-12.),(4.3,3.),(1.1,12.)]; HO=_h+mirror(_h); LH=[TUMB,.40,.85,.40,TUMB,.2]
_m=[(1.6,-6.8),(1.6,-.4),(.85,2.6)]; MP=_m+mirror(_m); LM=[.22,.22,.5,.22,.22,.34]
_g=[(4.75,-33.),(4.75,-18.8)]; HG=_g+mirror(_g); LG=[TUMB,.4,TUMB,.04]; ZH=8.5; FH=4.5    # hangar outline, roof, floor
VY=(15.3,-15.0); GY=(30.5,22.8)              # launchers, guns (y)
BAY=(-55.,-43.5,2.45,.10,1.05,3.55)          # boat bay: y aft, y fwd, half width, floor aft, floor fwd, ceiling
def area(y,t=0.):
    H=half(y); a=mz=0
    for (x0,z0),(x1,z1) in zip(H,H[1:]):
        if z0>=t: break
        if z1<=z0: continue
        zb=min(z1,t); xb=x0+(x1-x0)*(zb-z0)/(z1-z0); d=(x0+xb)*(zb-z0); a+=d; mz+=d*(z0+zb)/2
    return a,mz
def vol(y0,y1,n=60):
    ys=np.linspace(y0,y1,n); A=[area(y) for y in ys]; v=[(A[i][0]+A[i+1][0])/2*(ys[1]-ys[0]) for i in range(n-1)]; V=sum(v); return V,sum(q*(ys[i]+ys[i+1])/2 for i,q in enumerate(v))/V
def displacement(t=0.,n=240):
    ys=np.linspace(-LOA/2,LOA/2,n); d=ys[1]-ys[0]; A=[area(y,t) for y in ys]; V=sum(a for a,_ in A)*d; return V,sum(a*y for (a,_),y in zip(A,ys))*d/V,sum(m for _,m in A)*d/V,sum(2/3*side(y,t)**3 for y in ys)*d/V
if __name__=='__main__':
    for t in(-.5,0,.5): print(t,['%.2f'%q for q in displacement(t)])
