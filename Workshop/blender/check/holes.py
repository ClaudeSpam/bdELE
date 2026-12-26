# holes.py <mu>...: from every seat, look in all directions. "back" = nearest surface is seen from behind (KSP draws nothing there), "open" = nothing at all
import struct,sys,os,numpy as np
def load(path):
    f=open(path,'rb'); I=lambda:struct.unpack('<i',f.read(4))[0]; F=lambda n:struct.unpack('<%df'%n,f.read(4*n)); B=lambda:f.read(1)[0]
    def S():
        n=s=0
        while 1:
            b=B(); n|=(b&127)<<s; s+=7
            if b<128: break
        return f.read(n).decode('utf8','replace')
    I(); ver=I(); S(); tris=[]; pts={}
    def mesh():
        assert I()==13; nv=I(); I(); v=None; t=[]
        while 1:
            k=I()
            if k==22: break
            if k==14: v=np.frombuffer(f.read(12*nv),'<f4').reshape(-1,3).astype(float)
            elif k in(15,16): f.read(8*nv)
            elif k==17: f.read(12*nv)
            elif k==18: f.read(16*nv)
            elif k==19: n=I(); t.append(np.frombuffer(f.read(4*n),'<i4').reshape(-1,3))
            elif k==20: f.read(nv*32)
            elif k==21: f.read(I()*64)
            elif k==26: f.read(nv*4)
            else: raise Exception(k)
        return v,t
    def M(p,q,s):
        x,y,z,w=q; R=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]]); m=np.eye(4); m[:3,:3]=R*np.array(s); m[:3,3]=p; return m
    def obj(P):
        name=S(); m=P@M(F(3),F(4),F(3)); pts[name]=m
        while 1:
            b=f.read(4)
            if len(b)<4: return
            t=struct.unpack('<i',b)[0]
            if t==0: obj(m)
            elif t==1: return
            elif t==2:
                for _ in range(I()):
                    S(); F(6); I()
                    for _ in range(I()):
                        S();S();I();I();I()
                        for _ in range(I()): F(4); I()
                S(); B()
            elif t==7:
                v,ts=mesh(); w=v@m[:3,:3].T+m[:3,3]
                for q in ts: tris.append((name,w[q]))
            elif t==8: B();B(); [I() for _ in range(I())]
            elif t==24: S(); I()
            elif t==25: B();B();mesh()
            elif t==3: B();mesh()
            elif t in(6,28): B();F(6)
            elif t==27: B();F(2);I();F(3)
            elif t==26: B();F(4)
            elif t==23: I();F(2);F(4);I();(F(1) if ver>1 else 0)
            elif t==10: return
            else: raise Exception('sec %d'%t)
    obj(np.eye(4)); return tris,pts
def cast(o,D,T):
    a=T[:,0]; e1=T[:,1]-a; e2=T[:,2]-a; n=np.cross(e1,e2); near=np.full(len(D),1e9); idx=np.full(len(D),-1); side=np.zeros(len(D))
    s=o-a; q=np.cross(s,e1)
    for i,d in enumerate(D):
        p=np.cross(d,e2); det=(e1*p).sum(1); ok=np.abs(det)>1e-12; inv=np.where(ok,1/np.where(ok,det,1),0); u=(s*p).sum(1)*inv; v=(q@d)*inv; t=(e2*q).sum(1)*inv; h=ok&(u>=0)&(v>=0)&(u+v<=1)&(t>.02)
        if h.any(): j=np.where(h,t,1e9).argmin(); near[i]=t[j]; idx[i]=j; side[i]=n[j]@d
    return near,idx,side
if __name__=='__main__':
    n=700; k=np.arange(n)+.5; ph=np.arccos(1-2*k/n); th=np.pi*(1+5**.5)*k; D=np.stack([np.cos(th)*np.sin(ph),np.sin(th)*np.sin(ph),np.cos(ph)],1)
    for path in sys.argv[1:]:
        try: tr,pts=load(path)
        except Exception as e: print(os.path.basename(path),'cannot read:',e); continue
        if not tr: print(os.path.basename(path),'empty model'); continue
        T=np.concatenate([t for _,t in tr]) if tr else np.zeros((0,3,3)); own=np.concatenate([[i]*len(t) for i,(_,t) in enumerate(tr)]) if tr else []
        seats=[p for p in pts if 'seat' in p.lower() or 'eye' in p.lower()][:60:12] or [None]
        print('==',os.path.basename(path),len(T),'tris, seats',len(seats))
        for s in seats:
            if s: m=pts[s]; o=m[:3,3]
            else: o=(T.reshape(-1,3).min(0)+T.reshape(-1,3).max(0))/2
            res=[]
            for up in ((0,.0,-.65),(0,.65,0)): 
                e=o+np.array(up) if s else o; near,idx,side=cast(e,D,T); res.append((( (idx<0).mean(),((idx>=0)&(side>0)).mean()),e,idx,side))
            best=min(res,key=lambda r:sum(r[0])); (op,bk),e,idx,side=best
            if bk>.5: op,bk,side=op,1-op-bk,-side   # winding the other way round
            nm={}; 
            for j in idx[(idx>=0)&(side>0)]: nm[tr[own[j]][0]]=nm.get(tr[own[j]][0],0)+1
            od=D[idx<0].mean(0).round(2) if (idx<0).any() else ''
            print(f'  {str(s):16} open {op:5.1%} mean dir {od}  seen from behind {bk:5.1%}',sorted(nm.items(),key=lambda x:-x[1])[:4])
