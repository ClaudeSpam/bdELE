"""Lays the track round its wheels (side view: y forward, z up). The C# module does the same."""
import math
def path(cs):
    """cs: (y,z,r) front idler, road wheels front to back, sprocket. Returns closed list of points."""
    n=len(cs); D=[]
    for i in range(n):
        (y1,z1,r1),(y2,z2,r2)=cs[i],cs[(i+1)%n]; dy,dz=y2-y1,z2-z1; L=math.hypot(dy,dz); D.append(math.atan2(dz,dy)+math.asin(max(-1,min(1,(r2-r1)/L))))
    out=[]
    for i in range(n):
        y,z,r=cs[i]; a,b=D[i-1],D[i]; d=(b-a+math.pi)%(2*math.pi)-math.pi
        if i in(0,n-1) and d>.5: d-=2*math.pi
        k=max(1,int(abs(d)/.2)) if d<0 else 0
        for j in range(k+1): t=a+d*j/k if k else (a+d/2); out.append((y-math.sin(t)*r,z+math.cos(t)*r)) if 0 else out.append((y-math.sin(t)*r*1,z-(-math.cos(t))*r))
    return out
def links(cs,n,s=0):
    p=path(cs); m=len(p); L=[math.dist(p[i],p[(i+1)%m]) for i in range(m)]; T=sum(L); step=T/n; out=[]; i=0; acc=0
    for k in range(n):
        t=(s%step)+k*step
        while acc+L[i]<t and i<m-1: acc+=L[i]; i+=1
        a,b=p[i],p[(i+1)%m]; f=(t-acc)/max(L[i],1e-6); out.append((a[0]+(b[0]-a[0])*f,a[1]+(b[1]-a[1])*f,math.atan2(b[1]-a[1],b[0]-a[0])))
    return out,T
