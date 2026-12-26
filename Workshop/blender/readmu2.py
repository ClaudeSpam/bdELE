import struct,sys
f=open(sys.argv[1],'rb')
def I(): return struct.unpack('<i',f.read(4))[0]
def F(n): return struct.unpack('<%df'%n,f.read(4*n))
def B(): return f.read(1)[0]
def S():
    n=s=0
    while 1:
        b=B(); n|=(b&127)<<s; s+=7
        if b<128: break
    return f.read(n).decode('utf8','replace')
print('magic',I()); ver=I(); print('ver',ver,S())
def mesh():
    assert I()==13; nv=I(); ns=I(); tr=0; secs=[]; ext=None
    while 1:
        t=I(); secs.append(t)
        if t==22: break
        if t==14: v=[F(3) for _ in range(nv)]; ext=[(round(min(c),3),round(max(c),3)) for c in zip(*v)]
        elif t in(15,16): F(2*nv)
        elif t==17: F(3*nv)
        elif t==18: F(4*nv)
        elif t==19: k=I(); f.read(4*k); tr+=k//3
        elif t==20: f.read(nv*32)
        elif t==21: f.read(I()*64)
        elif t==26: f.read(nv*4)
        else: raise Exception('mesh sec %d'%t)
    return f'verts {nv} tris {tr} ext {ext} secs {secs}'
def obj(d):
    p='  '*d; print(p+'*',S(),'pos',[round(x,3) for x in F(3)],'rot',[round(x,3) for x in F(4)],'scl',[round(x,3) for x in F(3)])
    while 1:
        b=f.read(4)
        if len(b)<4: return
        t=struct.unpack('<i',b)[0]
        if t==0: obj(d+1)
        elif t==1: return
        elif t==2:
            for _ in range(I()):
                print(p,' clip',S(),F(6),'wrap',I())
                for _ in range(I()):
                    print(p,'   curve',S(),S(),I(),I(),I(),[(tuple(round(x,3) for x in F(4)),I()) for _ in range(I())])
            print(p,' default',S(),B())
        elif t==7: print(p,' mesh',mesh())
        elif t==8:
            if ver>=1: sh=(B(),B())
            print(p,' renderer',sh,[I() for _ in range(I())])
        elif t==24: print(p,' tag',S(),'layer',I())
        elif t==25: print(p,' meshcol',B(),B(),mesh())
        elif t==3: print(p,' meshcol1',B(),mesh())
        elif t==6: print(p,' box?',B(),F(6))
        elif t==28: print(p,' box2',B(),F(6))
        elif t==27: print(p,' cap2',B(),F(2),I(),F(3))
        elif t==26: print(p,' sph2',B(),F(4))
        elif t==10:
            for _ in range(I()):
                print(p,' mat',S(),S(),end=' ')
                for _ in range(I()):
                    n=S(); k=I(); print(n,k,F(4) if k<2 else F(1) if k<4 else (I(),F(4)),end='; ')
                print()
        elif t==29: print(p,' WHEEL',F(1),F(1),F(1),F(3),F(3),F(5),F(5))
        elif t==12:
            for _ in range(I()): print(p,' tex',S(),I())
        else: print(p,' UNKNOWN',t,'at',f.tell()); raise SystemExit
obj(0)
