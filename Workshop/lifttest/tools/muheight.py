# bounds of every mesh and collider in .mu files
import struct,sys,numpy as np,os
def verts(fn):
    b=open(fn,'rb').read(); out=[]; p=[0]
    def I(): v=struct.unpack_from('<i',b,p[0])[0]; p[0]+=4; return v
    def B(): p[0]+=1; return b[p[0]-1]
    def F(n): v=struct.unpack_from('<%df'%n,b,p[0]); p[0]+=4*n; return v
    def S():
        n=0;s=0
        while True:
            c=B(); n|=(c&127)<<s; s+=7
            if c<128: break
        v=b[p[0]:p[0]+n].decode('utf8','replace'); p[0]+=n; return v
    def rot(q,v): x,y,z,w=q; u=np.array([x,y,z]); return v+2*np.cross(u,np.cross(u,v)+w*v)
    def tr(T,w):
        for pos,q,sc in reversed(T): w=rot(q,np.asarray(w,float)*sc)+pos
        return w
    def mesh(T):
        assert I()==13; nv=I(); I(); V=None
        while True:
            t=I()
            if t==22: break
            if t==14: V=np.frombuffer(b,'<f4',nv*3,p[0]).reshape(-1,3); p[0]+=nv*12
            elif t in(15,16): p[0]+=nv*8
            elif t==17: p[0]+=nv*12
            elif t==18: p[0]+=nv*16
            elif t==19: n=I(); p[0]+=n*4
            elif t==20: p[0]+=nv*32
            elif t==21: n=I(); p[0]+=n*64
            elif t==23: p[0]+=nv*4
            else: raise Exception('mesh %d'%t)
        return tr(T,V)
    def box(c,s): return [(c[0]+x*s[0]/2,c[1]+y*s[1]/2,c[2]+z*s[2]/2) for x in(-1,1) for y in(-1,1) for z in(-1,1)]
    def child(T):
        nm=S(); T=T+[(np.array(F(3)),F(4),np.array(F(3)))]
        while p[0]<len(b):
            t=I()
            if t==0: child(T)
            elif t==1: return
            elif t==2:
                for _ in range(I()):
                    S(); F(6); I()
                    for _ in range(I()):
                        S(); S(); I(); I(); I()
                        for _ in range(I()): F(4); I()
                S(); B()
            elif t==3: B(); out.append(('C '+nm,mesh(T)))
            elif t==7: out.append((nm,mesh(T)))
            elif t==8: B(); B(); [I() for _ in range(I())]
            elif t==24: S(); I()
            elif t==25: tg=B(); B(); w=mesh(T); tg or out.append(('C '+nm,w))
            elif t==26: tg=B(); r=F(1)[0]; c=F(3); tg or out.append(('C '+nm,tr(T,box(c,(2*r,)*3))))
            elif t==27: tg=B(); r,h=F(2); d=I(); c=F(3); s=[2*r]*3; s[d]=h; tg or out.append(('C '+nm,tr(T,box(c,s))))
            elif t==28: tg=B(); s=F(3); c=F(3); tg or out.append(('C '+nm,tr(T,box(c,s))))
            elif t==29: F(18)
            elif t==23: I(); F(6); I(); F(1)
            else: raise StopIteration(t)
    assert I()==76543; I(); S()
    try: child([])
    except Exception as e: out.append(('stopped at '+repr(e),np.zeros((0,3))))
    return out
if __name__=='__main__':
    for f in sys.argv[1:]:
        for nm,w in verts(f):
            print(os.path.basename(f),nm[:24],*([np.round(w.min(0),2),np.round(w.max(0),2)] if len(w) else []))
