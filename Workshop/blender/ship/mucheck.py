"""Reads the material and texture block of .mu files the way the game does; it must end exactly at the end of the file."""
import sys,struct
def chk(fn):
    b=open(fn,'rb').read(); best='no material block'
    i=-1
    while True:
        i=b.find(struct.pack('<i',10),i+1)
        if i<0: return best
        p=[i+4]
        def I(): v=struct.unpack_from('<i',b,p[0])[0]; p[0]+=4; return v
        def S():
            n=b[p[0]]; p[0]+=1; assert n<128; v=b[p[0]:p[0]+n].decode('ascii'); p[0]+=n; return v
        try:
            n=I(); assert 0<n<6; o=[]
            for _ in range(n):
                nm,sh=S(),S(); assert sh.startswith('KSP/'); k=I(); assert 0<k<12
                for _ in range(k):
                    q=S(); assert q[0]=='_',q; t=I(); assert 0<=t<=4; p[0]+=(4 if t==4 else 0)+(16 if t in(0,1,4) else 4)
                o.append(sh.split('/')[-1])
            assert I()==12; n=I(); tx=[(S(),I())[0] for _ in range(n)]
            while p[0]<len(b): assert I()==1
            return 'ok '+str(o)+' '+tx[0]
        except Exception as e: best='BAD '+str(e)[:60]
for f in sys.argv[1:]: print(f.split('/')[-1].split(chr(92))[-1],chk(f))
