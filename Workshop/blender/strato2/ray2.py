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
rotx=lambda d:Quaternion((1,0,0),math.radians(d)); roty=lambda d:Quaternion((0,1,0),math.radians(d))
W=[]; U=Matrix(((1,0,0,0),(0,1,0,0),(0,0,-1,0),(0,0,0,1)))         # part space back to a right-handed picture: up = -z
for o in N:
    q=Quaternion((o['rot'][3],*o['rot'][:3])); p=Vector(o['pos']); n=o['name']
    if n=='Ramp': q=q@rotx(-37 if ST=='park' else 0) if ST!='hover' else q
    if n.startswith('shut') and ST=='hover': q=q@roty(76)
    if n.startswith('vane') and ST=='hover': q=q@rotx(-82)
    if n.startswith('bogie') and ST=='fly': p=p-Vector((0,0,2.6 if int(n[5:])<10 else 2.08))
    if n.startswith('door') and '_' in n: q=q@roty(0 if ST=='fly' else 140)
    m=Matrix.Translation(p)@q.to_matrix().to_4x4(); W.append((W[o['par']] if o['par'] is not None else Matrix())@m)
import numpy as np
for n,x,y in(('nose',1.6,49.37),('nose fwd',1.6,51.8),('nose aft',1.6,46.9),('nose side',2.55,50),('main',8.8,20.97),('main2',8.1,18.6)):
    out=[]
    for o,w in zip(N,W):
        d=o.get('mesh'); nm=o['name']
        if not d or nm.startswith(('wheel','bogie','leg')): continue
        v=np.array([(w@Vector(q))[:] for q in d['v']]); t=np.array(d['t']); a,b,c=v[t[:,0]],v[t[:,1]],v[t[:,2]]
        D=(b[:,1]-c[:,1])*(a[:,0]-c[:,0])+(c[:,0]-b[:,0])*(a[:,1]-c[:,1]); ok=np.abs(D)>1e-9; D=np.where(ok,D,1)
        l=((b[:,1]-c[:,1])*(x-c[:,0])+(c[:,0]-b[:,0])*(y-c[:,1]))/D; m=((c[:,1]-a[:,1])*(x-c[:,0])+(a[:,0]-c[:,0])*(y-c[:,1]))/D; k=1-l-m; h=ok&(l>=0)&(m>=0)&(k>=0)
        out+=[(round(float(6.5-z),2),nm) for z in (l*a[:,2]+m*b[:,2]+k*c[:,2])[h]]
    print('RAY',n,sorted(q for q in out if q[0]<9))
