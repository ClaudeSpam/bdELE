import math
R=6e5; rho=lambda h:1.225*math.exp(-h/5600) if h<7e4 else 0
def run(T1,t1,T2,t2,A1,A2,rng,alt,loft=55,top=30000,M=1.1,bd=.16,bf=.50,cf=.20,vt=0,show=0):
    v=20.;h=80.;x=0.;g=math.radians(85);m=M;t=0;dt=.02;pk=0;log=[];nx=0;minv=9e9
    while t<400:
        b=t<t1; c=t1<=t<t1+t2; T=T1 if b else T2 if c else 0; A=A1 if b else A2
        if b: m-=bf/t1*dt
        if c: m-=cf/t2*dt
        if abs(t-t1)<dt/2: m-=bd
        L=rng+vt*t-x
        if L<=0: break
        want=math.radians(loft)*max(-1,min(1,(top-h)/9000)); los=math.atan2(alt-h-L*L/2/R*0,L)
        if L<max(40000,2.0*(h-alt)) : want=los
        q=.5*rho(h)*v*v; amax=min(25*9.81,(q*A*.25*1.5+T*.5)/m); need=9.81*math.cos(g)-v*v/(R+h)*math.cos(g)
        a=max(-amax,min(amax,(want-g)*v*1.0+need)); aoa=min(30,abs(a)*m/(q*A*.25*.05+T*.0175+1e-6)); cd=.00215+.0000075*aoa**2
        D=q*A*6*cd; v+=((T*math.cos(math.radians(aoa))-D)/m-9.81*math.sin(g))*dt; g+=(a-need)/v*dt; h+=v*math.sin(g)*dt; x+=v*math.cos(g)*R/(R+h)*dt; pk=max(pk,v); t+=dt
        if t>=nx: log.append((round(t),round(x/1000),round(h/1000,1),round(v))); nx+=10
        if h<0: break
    if show: print(log)
    return f'hit t {t:.0f}s at x {x/1000:.0f} km h {h/1000:.1f} | peak {pk:.0f} m/s M{pk/340:.1f} | end {v:.0f} m/s M{v/340:.1f}'
for T1,t1,T2,t2,A2 in((240,8,60,14,.002),(200,10,60,16,.002),(170,12,60,20,.0025),(200,11,45,25,.0025)):
    print(T1,t1,T2,t2,A2); [print('   ',r//1000,a,run(T1,t1,T2,t2,.004,A2,r,a)) for r,a in((20000,8000),(60000,8000),(120000,10000),(240000,10000),(240000,25000))]
print(run(200,10,60,16,.004,.002,240000,10000,show=1))
