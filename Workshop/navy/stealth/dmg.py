"""Damage model of OneHull.cs in numbers, outside the game: holes, flooding time and what is left afloat (level ship, no trim)."""
import math; from plan import *
R=[]
for k in range(6):
    for h in(0,1): a=CUT[k]-h*(CUT[k]-CUT[k+1])/2; b=a-(CUT[k]-CUT[k+1])/2; ys=np.linspace(b,a,30); R.append(dict(n=NAMES[k],y0=b,y1=a,v=float(np.mean([area(y,ZD)[0] for y in ys])*(a-b)),w=0.,s=1.,h=[]))
T=sum(r['v'] for r in R); D=displacement(0)[0]; print(f'whole hull {T:.0f} m3, ship {D:.0f} t, reserve {T-D:.0f} t; rooms '+' '.join(f"{r['v']:.0f}" for r in R))
burst=lambda t:min(20,math.pi*(.25*t**(1/3)*min(1,max(.25,math.sqrt(.02/.015))))**2)
def run(name,hits,crew=True):
    for r in R: r.update(w=0.,s=1.,h=[])
    for y,z,a in hits: r=min(R,key=lambda r:max(0,r['y0']-y,y-r['y1'])); r['h'].append([z,a]); r['s']=max(0,r['s']-a/14)
    t=0; dt=.1; out=None; brk=None
    while t<1800:
        W=sum(r['w'] for r in R); sink=np.interp(D+W,TV,TT); wet=max(1,sum(r['w']>.1 for r in R)); work=.010*dt if crew else 0
        if D+W>=T: out=t; break
        for r in R:
            for h in r['h']:
                d=sink-h[0]
                if d>0 and h[1]>1e-4: r['w']+=.6*h[1]*math.sqrt(2*9.81*d)*dt*(1-r['w']/r['v']*.8)
                if h[1]<1.5: k=min(work,h[1]); h[1]-=k; work-=k
            r['w']=min(max(0,r['w']-(T*.0012 if crew else 0)/wet*dt),r['v']*.92)
            if brk is None and r['s']<.12+.35*r['w']/r['v']: brk=(t,r['n'])
        t+=dt
        if brk: break
    W=sum(r['w'] for r in R); print(f"{name}: hole {sum(a for _,_,a in hits):.2f} m2, strength left {min(r['s'] for r in R):.2f}; "+(f'breaks at {brk[1]} after {brk[0]:.0f} s' if brk else f'sinks after {out:.0f} s' if out else f'afloat after 30 min with {W:.0f} t inside'))
TT=np.linspace(-1,ZD,40); TV=[displacement(q,60)[0] for q in TT]
sh=.127**2*2
run('one 127 mm shell at the waterline',[(0,-.5,sh)]); run('twenty 127 mm shells along the side',[(y,-.5,sh) for y in np.linspace(-45,45,20)])
run('anti-ship missile, 150 kg, above water',[(5,1.5,burst(150))]); run('anti-ship missile, 150 kg, at the waterline',[(5,-.5,burst(150))])
run('torpedo, 300 kg, amidships',[(5,-3,burst(300))]); run('two torpedoes, same place',[(5,-3,2*burst(300))]); run('two torpedoes, bow and stern',[(40,-3,burst(300)),(-40,-1.5,burst(300))]); run('three missiles 150 kg at the waterline, spread',[(y,-.5,burst(150)) for y in(-30,0,30)])
