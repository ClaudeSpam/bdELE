"""Assault ship: sizes. x right, y forward, z up; z=0 waterline with dry tanks, y=0 amidships, metres."""
import math,numpy as np
LOA=160.; CUT=[80,53,26,-2,-30,-55,-80]; NAMES=['Bow','Fore','Mid','Waist','Dock','Stern']; ZD=9.0; TUMB=math.tan(math.radians(6))
#      y  deck half knuckle water half keel z
TAB=[( 80., 9.5, 1.6, .00, 4.0),( 75.,11.0, 3.4, .50,-1.4),( 66.,12.8, 6.2, 3.4,-4.3),( 50.,14.6, 9.8, 8.4,-4.7),( 30.,15.0,11.2,10.8,-4.7),(-55.,15.0,11.3,11.0,-4.7),(-80.,15.0,11.2,10.7,-2.7)]
_t=sorted(TAB); _Y=[q[0] for q in _t]
def st(y): return [float(np.interp(y,_Y,[q[i] for q in _t])) for i in range(1,5)]
def w(y): return st(y)[0]
def deck(y): return ZD
def half(y,*_):
    bd,bk,bw,zk=st(y); a=min(zk*.5,zk+2) if zk<0 else zk; return [(0,zk),(.80*bw,zk),(bw,a),(bw+(bk-bw)*.1,max(zk,.3)),(bk,max(zk,4.0)),(bd,7.4),(bd,ZD)]
def side(y,z): H=half(y); return float(np.interp(z,[q[1] for q in H],[q[0] for q in H]))
def stations(a,b): return sorted({a,b,*[q for q in _Y if b<q<a]},reverse=True)
def mirror(P): return [(-x,y) for x,y in P[::-1]]
FW,XW,YR0,YR1=.6,6.0,-30.,-18.               # well floor height, half width; ramp up to the vehicle deck
FV,XV,YV=3.0,9.0,50.                         # vehicle deck height, half width, forward end
ZC=8.2                                       # ceiling under the flight deck
LIFT=((-2.5,39.5),(-2.5,9.5)); LX,LY=4.6,5.5  # deck lifts: middle (x,y), half sizes
STAIR=(7.55,8.75,-14.3,-5.4)                 # hole in the flight deck over the stairs
def floor(y): return FW if y<=YR0 else FV if y>=YR1 else FW+(FV-FW)*(y-YR0)/(YR1-YR0)
def inner(y): return XW if y<YR1 else XV
# island, in its own frame: origin on the flight deck
ISL=(11.7,12.0); Z0,F1,D1,D2,ZM=-.1,.30,2.85,5.45,13.0
_h=[(2.45,-12.),(2.45,9.),(1.5,12.)]; HO=_h+mirror(_h); LH=[TUMB,TUMB,.2,TUMB,TUMB,TUMB]
CONS=((-.6,6.9,8),(.6,6.9,-8),(1.7,2.6,-90))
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
# landing craft, own frame: z=0 is its waterline when loaded
BH={11.5:[(0,.9),(2.6,.9),(3.3,1.6),(3.4,2.3)],9.0:[(0,-.45),(2.9,-.45),(3.45,.2),(3.5,2.1)],6.0:[(0,-.95),(3.0,-.95),(3.5,-.3),(3.55,1.9)],-9.0:[(0,-.95),(3.0,-.95),(3.5,-.3),(3.55,1.9)],-11.5:[(0,-.35),(2.9,-.35),(3.4,.2),(3.5,1.9)]}
def boat_vol(z=0.,n=120):
    Y=sorted(BH); ys=np.linspace(Y[0],Y[-1],n); P=[[(np.interp(y,Y,[BH[q][i][0] for q in Y]),np.interp(y,Y,[BH[q][i][1] for q in Y])) for i in range(4)] for y in ys]; A=[]
    for H in P:
        s=0
        for (x0,z0),(x1,z1) in zip(H,H[1:]):
            if z0>=z: break
            if z1<=z0: continue
            t=min(1,(z-z0)/(z1-z0)); s+=(2*x0+(x1-x0)*t)*(z1-z0)*t
        A.append(s)
    d=ys[1]-ys[0]; V=sum(A)*d; return V,sum(a*y for a,y in zip(A,ys))*d/V
if __name__=='__main__':
    for t in(0,2.4): print(t,['%.2f'%q for q in displacement(t)])
    for i,n in enumerate(NAMES): print(n,['%.1f'%q for q in vol(CUT[i+1],CUT[i])])
    for z in(-.5,-.4,-.3,0,.1): print('boat',z,['%.1f'%q for q in boat_vol(z)])
