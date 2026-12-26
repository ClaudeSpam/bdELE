"""Shows the exported part as the game builds it. args: -- mu outprefix textures(0|1) state(park|fly|hover)"""
import bpy,sys,struct,math,os; from mathutils import Vector,Matrix,Quaternion; a=sys.argv[sys.argv.index('--')+1:]; F_=open(a[0],'rb'); H=os.path.dirname(os.path.abspath(__file__)); tex=a[2]=='1'; ST=a[3]
rd=lambda n:F_.read(n); I=lambda:struct.unpack('<i',rd(4))[0]; F=lambda n:struct.unpack('<%df'%n,rd(4*n)); B=lambda:rd(1)[0]
def S():
    n=s=0
    while 1:
        b=B(); n|=(b&127)<<s; s+=7
        if b<128: return rd(n).decode()
I(); ver=I(); S(); N=[]
def mesh():
    I(); nv=I(); I(); d={}
    while 1:
        t=I()
        if t==22: return d
        if t==14: v=F(3*nv); d['v']=[v[i:i+3] for i in range(0,3*nv,3)]
        elif t in(15,16): v=F(2*nv); d['uv']=[v[i:i+2] for i in range(0,2*nv,2)]
        elif t==17: v=F(3*nv); d['n']=[v[i:i+3] for i in range(0,3*nv,3)]
        elif t==18: F(4*nv)
        elif t==19: k=I(); q=struct.unpack('<%di'%k,rd(4*k)); d['t']=[q[i:i+3] for i in range(0,k,3)]
def obj(par):
    o=dict(name=S(),pos=F(3),rot=F(4),scl=F(3),par=par,mat=0); N.append(o); me=len(N)-1
    while 1:
        b=rd(4)
        if len(b)<4: return
        t=struct.unpack('<i',b)[0]
        if t==0: obj(me)
        elif t==1: return
        elif t==7: o['mesh']=mesh()
        elif t==8: B(); B(); o['mat']=[I() for _ in range(I())][0]
        elif t==24: S(); I()
        elif t==25: B(); B(); o['col']=mesh()
        elif t==3: B(); o['col']=mesh()
        elif t==28: B(); F(6)
        elif t==27: B(); F(2); I(); F(3)
        elif t==26: B(); F(4)
        elif t==23: I(); F(6); I(); (ver>1 and F(1))
        elif t==10: return
        else: raise Exception(t)
obj(None); print('NODES',len(N))
c=[o['name'] for o in N if o.get('col')]; print('COL mesh',len(c),'max tris',max(len(o['col']['t']) for o in N if o.get('col'))); b=[o['name'] for o in N if o['name'].startswith('col_')]; print('COL named',len(b),b)
