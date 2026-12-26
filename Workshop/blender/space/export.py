"""Writes the models and the pose table. args: -- names..."""
import sys,os; sys.path[:0]=['D:/KSP_Dev/blender/space','D:/KSP_Dev/blender']; H='D:/KSP_Dev/blender/space'; O='D:/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/Space'; os.makedirs(O+'/PluginData',exist_ok=True)
import bpy,bmesh,math,struct,numpy as np; from write_mu import Mu as Base; import rig; from rig import *
S=np.array([[1,0,0],[0,0,1],[0,1,0]],float); S4=Matrix(((1,0,0,0),(0,0,1,0),(0,1,0,0),(0,0,0,1)))
P=lambda v:(v[0],v[2],v[1])
def uq(m): q=(S4@m@S4).to_quaternion(); return(q.x,q.y,q.z,q.w)
def look(d,u=(0,0,1)):      # Unity: z along d (given in Blender axes)
    f=Vector(P(d)).normalized(); r=Vector(P(u)).cross(f); r=(r if r.length>1e-4 else Vector((1,0,0)).cross(f)).normalized(); w=f.cross(r); q=Matrix((r,w,f)).transposed().to_quaternion(); return(q.x,q.y,q.z,q.w)
def upq(d):                 # Unity: y along d
    q=Vector((0,1,0)).rotation_difference(Vector(P(d))); return(q.x,q.y,q.z,q.w)
RAW={}
def raw(n,co=None):
    me=bpy.data.objects[n].data
    if co is not None: me=me.copy(); me.vertices.foreach_set('co',np.asarray(co,float).ravel()); me.update()
    if n in RAW and co is None: return RAW[n]
    me.calc_loop_triangles(); me.calc_tangents(); uv=me.uv_layers.active.data; L=me.loops; nl=len(L); vi=np.empty(nl,int); L.foreach_get('vertex_index',vi); nr=np.empty(nl*3); L.foreach_get('normal',nr); tg=np.empty(nl*3); L.foreach_get('tangent',tg); bs=np.empty(nl); L.foreach_get('bitangent_sign',bs); w=np.empty(nl*2); uv.foreach_get('uv',w); c=np.empty(len(me.vertices)*3); me.vertices.foreach_get('co',c)
    A=np.hstack([c.reshape(-1,3)[vi],w.reshape(-1,2),nr.reshape(-1,3),tg.reshape(-1,3),bs[:,None]]); T=np.empty(len(me.loop_triangles)*3,int); me.loop_triangles.foreach_get('loops',T)
    if co is not None: return A,T
    if n=='umbrella': RAW[n]=(A,T.reshape(-1,3),vi,None); return RAW[n]
    key=np.round(np.hstack([vi[:,None],A[:,3:]*[8000,8000]+[0]*0 if False else np.hstack([A[:,3:5]*8000,A[:,5:]*1000])]),0); _,ix,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); RAW[n]=(A[ix],inv.ravel()[T].reshape(-1,3),vi[ix],None); return RAW[n]
class Mu(Base):
    def node(s,name,pos=(0,0,0),rot=(0,0,0,1),sc=(1,1,1),layer=0): s.I(0); s.S(name); s.F(*pos); s.F(*rot); s.F(*sc); s.I(24); s.S('Untagged'); s.I(layer)
    def put(s,items,over=None):
        V=[];T=[];k=0
        for n,m in items:
            v,t=raw(n)[:2] if over is None else over; R=np.array(m.to_3x3()); I_=np.linalg.inv(R).T; p=v[:,:3]@R.T+np.array(m.translation); nn=v[:,5:8]@I_.T; g=v[:,8:11]@R.T; nn/=np.linalg.norm(nn,axis=1)[:,None]+1e-9; g/=np.linalg.norm(g,axis=1)[:,None]+1e-9; V.append(np.hstack([p@S,v[:,3:5],nn@S,g@S,-v[:,11:12]])); T.append(t[:,[0,2,1]]+k); k+=len(v)
        V=np.vstack(V).astype('<f4'); T=np.vstack(T).astype('<i4'); assert len(V)<65000,len(V); s.I(7,13,len(V),1)
        for sec,a,b in((14,0,3),(15,3,5),(17,5,8),(18,8,12)): s.I(sec); s.b+=np.ascontiguousarray(V[:,a:b]).tobytes()
        s.I(19,T.size); s.b+=T.tobytes(); s.I(22); s.I(8); s.B(1,1); s.I(1,0); s.n+=len(T); s.big=max(s.big,len(V)); return V
    def hull(s,name,pts):
        bm=bmesh.new(); [bm.verts.new(p) for p in pts]; bmesh.ops.convex_hull(bm,input=bm.verts); bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS'); bmesh.ops.triangulate(bm,faces=bm.faces); bm.verts.index_update(); assert len(bm.faces)<250; s.node(name); s.I(25); s.B(0,1); s.I(13,len(bm.verts),1); s.I(14); [s.F(*P(v.co)) for v in bm.verts]; s.I(19,3*len(bm.faces)); [s.I(q.verts[0].index,q.verts[2].index,q.verts[1].index) for q in bm.faces]; s.I(22); s.end(); bm.free()
    def mats(s,tx): s.I(10,1); s.S(tx); s.S('KSP/Bumped Specular'); s.I(5); s.S('_MainTex'); s.I(4,0); s.F(1,1,0,0); s.S('_BumpMap'); s.I(4,1); s.F(1,1,0,0); s.S('_Color'); s.I(0); s.F(1,1,1,1); s.S('_SpecColor'); s.I(0); s.F(.9,.9,.9,1); s.S('_Shininess'); s.I(3); s.F(.42); s.I(12,2); s.S(tx+'.png'); s.I(0); s.S(tx+'_NRM.png'); s.I(1)
cyl=lambda r0,z0,r1,z1,n=14,cx=0,cy=0:[(cx+r*math.cos(2*math.pi*i/n),cy+r*math.sin(2*math.pi*i/n),z) for r,z in((r0,z0),(r1,z1)) for i in range(n)]
bx=lambda x0,x1,y0,y1,z0,z1:[(x,y,z) for x in(x0,x1) for y in(y0,y1) for z in(z0,z1)]
cfg=lambda k:'%g,%s,%s,%s'%(round(k[0],4),','.join('%.4f'%a for a in P(k[1].translation)),','.join('%.5f'%a for a in uq(k[1].to_3x3().normalized().to_4x4())),','.join('%.4f'%a for a in P(k[2])))
for W in sys.argv[sys.argv.index('--')+1:]:
    bpy.ops.wm.open_mainfile(filepath=f'{H}/{W}.blend'); RAW.clear(); tx='Space'+W; m=Mu(tx); m.begin(tx,root=True); m.n=0; m.big=0; z0=13.0 if W=='Lifter' else .7 if W=='Scout' else 1.0; off=(0,0,-z0)
    for o in bpy.data.objects:
        if o.type=='MESH': o.location=(0,0,0)
    if W=='Lifter': fix,mv,eng=rig.lifter()
    else: fix,mv=rig.sat(W); eng=[]
    m.node('Whole',P(off)); m.node('Body'); big=[f for f in fix if f[0]=='skin']; m.put(big); m.end(); rest=[f for f in fix if f[0]!='skin']
    if rest: m.node('Fittings'); m.put(rest); m.end()
    def mover(n):
        g,p,K,pre=mv[n][:4]; k=K[0]; m.node(n,P(k[1].translation),uq(k[1].to_3x3().normalized().to_4x4()),P(k[2]))
        if p=='umbrella':
            A,T,vi,_=raw(p); sid=np.empty(len(bpy.data.objects[p].data.vertices),int); bpy.data.objects[p].data.attributes['sid'].data.foreach_get('value',sid); shut=np.load(H+'/umbrella_shut.npy')[sid]; a2,_=raw(p,shut)
            key=np.round(np.hstack([vi[:,None],A[:,3:5]*8000,A[:,5:8]*200,a2[:,5:8]*200])); _,ix,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); t=inv.ravel()[T]; B=a2.copy(); B[:,3:5]=A[:,3:5]; V=m.put([(p,I4)],(B[ix],t)); q=np.hstack([A[ix][:,:3]@S,A[ix][:,5:8]@S]).astype('<f4'); open(O+'/PluginData/umbrella.bin','wb').write(q.tobytes()); print('CLOTH',len(q),'height folded %.2f, radius open %.2f'%(V[:,1].max(),np.hypot(q[:,0],q[:,2]).max()))
        elif p: m.put([(p,pre)])
        if p=='leg': m.hull('col_leg',[pre@Vector(v) for v in(( 1.8,.3,3.2),(1.8,-.3,3.2),(1.95,.3,3.5),(1.95,-.3,3.5),(5.2,.13,.35),(5.2,-.13,.35),(5.3,.13,.5),(5.3,-.13,.5))])
        if p=='foot': m.hull('col_foot',cyl(.46,-.22,.46,-.05,10))
        for c in mv:
            if len(mv[c])>4 and mv[c][4]==n: mover(c)
        m.end()
    for n in mv:
        if len(mv[n])<5: mover(n)
    if W=='Lifter':
        for i,e in enumerate(eng):
            c=e.translation; g='Centre' if i==0 else 'Pair' if i in(1,4) else 'Four'; q=look((0,0,-1)); m.node('gimbal'+g,(c.x,2.9,c.y),q); iq=Quaternion((q[3],q[0],q[1],q[2])).inverted(); m.node('bell',(0,0,0),(iq.x,iq.y,iq.z,iq.w)); m.put([('engine',Tr(0,0,-2.9))]); m.end(); m.node('thrust'+g,(0,0,1.75)); m.end(); m.end()
        for i in range(4):
            a=Rot(45+90*i,'Z')
            for d,p in(((.75,.66,0),(2.04,.17,16.70)),((.75,-.66,0),(2.04,-.17,16.70)),((0,0,1),(1.955,0,16.92)),((.5,0,-.86),(2.0,0,16.52))): m.node('coldgas',P(a@Vector(p)),upq(a.to_3x3()@Vector(d))); m.end()
        m.hull('col_tail',cyl(1.62,1.05,2.02,2.35)); m.hull('col_body',cyl(1.95,2.35,1.89,17.2,16)); m.hull('col_nose',cyl(1.88,22.6,.35,25.8,14)); [m.hull('col_post',bx(-.62,.62,*sorted((s*1.62,s*1.84)),17.2,22.6)) for s in(1,-1)]
    else:
        x,y,a,b={'Eye':(.78,.72,.36,1.25),'Radar':(.62,.70,.36,2.7),'Relay':(.70,.70,.36,1.75),'Nav':(.78,.72,.36,1.55),'Watch':(.72,.70,.36,1.5),'Scout':(.42,.42,.30,1.15)}[W]; m.hull('col_body',bx(-x,x,-y,y,a,b)); m.hull('col_ring',cyl(.6*min(1,y/.7),0,.6*min(1,y/.7),a,12)); top={'Eye':(.75,4.0),'Relay':(.33,4.6),'Nav':(.75,2.3),'Watch':(.52,3.65),'Radar':(.3,3.05),'Scout':(.33,1.6)}[W]; m.hull('col_top',cyl(top[0],b,top[0],top[1],12))
        m.node('motor',P((0,0,a-.2)),look((0,0,-1))); m.end(); J=[((sx*(x+.02),sy*(y-.03),a+.03),(0,0,-1)) for sx in(1,-1) for sy in(1,-1)]+[((sx*(x+.06),sy*(y-.03),z),(sx,0,0)) for sx in(1,-1) for sy in(1,-1) for z in(a+.08,b-.1)]+[((sx*(x-.05),sy*(y+.02),z),(0,sy,0)) for sx in(1,-1) for sy in(1,-1) for z in(a+.08,b-.1)]+[((sx*(x-.05),sy*(y-.05),b+.02),(0,0,1)) for sx in(1,-1) for sy in(1,-1)]
        for p,d in J: m.node('coldgas',P(p),upq(d)); m.end()
    m.end(); m.mats(tx); m.end(); open(f'{O}/{tx}.mu','wb').write(m.b)
    G={}; [G.setdefault(v[0],[]).append((n,v)) for n,v in mv.items()]; o=f'// written by blender/space/export.py: time, place, rotation, size\nELE_POSES\n{{\n\tname = {tx}\n'
    for g,l in G.items(): o+=f'\tGROUP\n\t{{\n\t\tname = {g}\n'+''.join(f'\t\tMOVER\n\t\t{{\n\t\t\tnode = {n}\n'+''.join(f'\t\t\tkey = {cfg(k)}\n' for k in v[2])+'\t\t}\n' for n,v in l)+'\t}\n'
    open(f'{O}/{tx}_poses.cfg','w',newline='\n').write(o+'}\n'); print('EXPORT',W,m.n,'triangles, largest mesh',m.big,'corners, movers',len(mv),len(m.b)//1024,'KB',flush=True)
