"""Sizes of both submarines. x right, y forward, z up, z=0 on the hull axis. Metres, sized for kerbals."""
import math,numpy as np
S=dict(
 A=dict(name='Stiletto',L=72.,R=4.6,cut=(36.,22.,-16.,-36.),cw=1.55,top=1.075,decks=(-2.65,-.35,1.95),ceil=3.95,y=dict(F=21.6,C=9.,H=2.,M=-5.,T=-5.,X=-9.,E=-15.6),sail=(3.6,13.4,1.0,4.0),cells=[(x,y) for y in(28.2,27.1,26.0,24.9) for x in(.5,-.5)],cell_part='Bow',cell_r=.36,cell_d=5.1,jet=1.45),
 B=dict(name='Leviathan',L=110.,R=6.2,cut=(55.,38.,-28.,-55.),cw=3.25,top=1.075,decks=(-3.6,-.9,1.8),ceil=4.5,y=dict(F=37.6,C=28.5,H=21.,M=14.5,T=-14.,X=-18.5,E=-27.6),sail=(20.5,33.,1.25,4.6),cells=[(x,12.4-3.55*i) for i in range(8) for x in(2.1,-2.1)],cell_part='Hull',cell_r=.92,cell_d=10.9,jet=1.95))
sm=lambda t:(lambda u:u*u*(3-2*u))(max(0.,min(1.,t)))
class Sub:
    def __init__(s,k):
        s.k=k; s.__dict__.update(S[k]); s.Y=s.y; s.Ri=s.R-.30; s.dy=s.sail[0]-1.9*s.R/4.6; s.org=dict(Bow=(0,(s.cut[0]+s.cut[1])/2,0),Hull=(0,(s.cut[1]+s.cut[2])/2,0),Stern=(0,(s.cut[2]+s.cut[3])/2,0),Sail=(0,(s.sail[0]+s.sail[1])/2,s.R*s.top))
    def r(s,y):
        a,b,c,d=s.cut
        if y>b: u=(y-b)/(a-b); return s.R*max(0.,1-min(1,u)**2.5)**.56
        if y<c: u=(c-y)/(c-d); return s.R*(1-.76*(sm(u*.93)*.55+.45*u**1.5))
        return s.R
    def cas(s,y):
        a,b,c,d=s.cut; return sm((a-1.5-y)/((a-b)*.55))*sm((y-d-(c-d)*.35)/((c-d)*.5))
    def half(s,y):
        """Right half from the keel to the edge of the walkway on top."""
        r=s.r(y); c=s.cas(y); f0=math.radians(28); P=[(r*math.cos(a),r*math.sin(a)) for a in np.linspace(-math.pi/2,f0,13)]; e=P[-1]; w=min(s.cw,r*.7); zt=r*s.top
        for t in(.25,.5,.75,1.):
            a=f0+(math.pi/2-f0)*t; o=(r*math.cos(a),r*math.sin(a)); q=(e[0]+(w-e[0])*t,e[1]+(zt-e[1])*t); P.append((o[0]+(q[0]-o[0])*c,o[1]+(q[1]-o[1])*c))
        P[0]=(0.,-r); return [(max(0.,float(x)),float(z)) for x,z in P]
    def ztop(s,y): return s.half(y)[-1][1]
    def area(s,y,z=99):
        H=s.half(y); H=H+[(0,H[-1][1])]; a=m=0
        for (x0,z0),(x1,z1) in zip(H,H[1:]):
            if z0>=z: break
            zb=min(z1,z); xb=x0+(x1-x0)*((zb-z0)/(z1-z0) if z1>z0 else 0); d=(x0+xb)*(zb-z0); a+=d; m+=d*(z0+zb)/2
        return a,m
    def vol(s,y0,y1,z=99,n=60):
        ys=np.linspace(y0,y1,n+1); A=[s.area(y,z) for y in ys]; V=My=Mz=0
        for i in range(n): d=ys[i+1]-ys[i]; v=(A[i][0]+A[i+1][0])/2*d; V+=v; My+=v*(ys[i]+ys[i+1])/2; Mz+=(A[i][1]+A[i+1][1])/2*d
        return V,My/max(V,1e-9),Mz/max(V,1e-9)
    def bowy(s,rho):
        """y of the bow skin at this distance from the axis."""
        ys=np.linspace(s.cut[1],s.cut[0],600); return float(np.interp(-rho,[-s.r(y) for y in ys],ys))
    def hw(s,z): return math.sqrt(max(0,s.Ri**2-z*z))
    def tubes(s): k=s.R/4.6; return [(q*1.25*k,z*k) for z in(.55,-.95) for q in(1,-1)]
    def float_(s,share):
        V=s.vol(s.cut[3],s.cut[0])[0]; lo,hi=-s.R,s.R*1.1
        for _ in range(40): m=(lo+hi)/2; lo,hi=(m,hi) if s.vol(s.cut[3],s.cut[0],m)[0]<share*V else (lo,m)
        return lo,V
if __name__=='__main__':
    for k in S: s=Sub(k); z,V=s.float_(.86); print(k,s.name,f'closed volume {V:.0f} t, floats with {s.ztop(0)-z:.2f} m of casing dry (waterline z {z:.2f}), sections',[f'{s.vol(b,a)[0]:.0f}' for a,b in zip(s.cut,s.cut[1:])],'middle',f'{s.vol(s.cut[3],s.cut[0])[1]:.2f}')
def tuby(s,x,z):
    """y of the tail end of a torpedo lying in this tube, nose just behind the door."""
    return s.bowy(math.hypot(x,z)+.36*s.R/4.6)-.12-4.62
