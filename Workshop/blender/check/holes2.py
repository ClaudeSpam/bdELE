import sys,os,numpy as np; sys.path.insert(0,os.path.dirname(__file__)); from holes import load,cast
n=400; k=np.arange(n)+.5; ph=np.arccos(1-2*k/n); th=np.pi*(1+5**.5)*k; D=np.stack([np.cos(th)*np.sin(ph),np.sin(th)*np.sin(ph),np.cos(ph)],1)
for path in sys.argv[1:]:
    tr,pts=load(path); T=np.concatenate([t for _,t in tr]); own=np.concatenate([[i]*len(t) for i,(_,t) in enumerate(tr)]); lo,hi=T.reshape(-1,3).min(0),T.reshape(-1,3).max(0); print('==',os.path.basename(path),len(T),'tris, box',lo.round(1),hi.round(1),'seats',[(p,pts[p][:3,3].round(2).tolist()) for p in pts if 'seat' in p.lower()][:4])
    s=[p for p in pts if 'seat' in p.lower()]; P=[('seat %+.2f'%h,pts[q][:3,3]+[0,0,0]+np.array(u)*h) for q in s[:2] for u in ((0,1,0),(0,0,-1)) for h in(.5,.8)] or [('mid',(lo+hi)/2)]+[('z%.1f'%z,np.array([0,(lo+hi)[1]/2,z])) for z in np.linspace(lo[2],hi[2],5)[1:-1]]
    for nm,e in P:
        near,idx,side=cast(e,D,T); h=idx>=0; b=h&(side>0); f=h&(side<0); names={}
        for j in idx[b]: names[tr[own[j]][0]]=names.get(tr[own[j]][0],0)+1
        o=~h; dirs={a:f"{(o&(D[:,'xyz'.index(a[1])]*(1 if a[0]=='+' else -1)>.7)).sum()/max(1,(D[:,'xyz'.index(a[1])]*(1 if a[0]=='+' else -1)>.7).sum()):.0%}" for a in('+x','-x','+y','-y','+z','-z')}
        print(f'  {nm:10} {np.array(e).round(2)} open {o.mean():.0%} by side {dirs} behind {b.mean():.0%} median dist {np.median(near[b]) if b.any() else 0:.2f}',names)
