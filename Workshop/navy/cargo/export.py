"""Writes the .mu models. args: -- outdir [quick]"""
import sys,os; H='D:/KSP_Dev/navy/cargo'; BL='D:/KSP_Dev/blender'; Q='quick' in sys.argv
src=open(BL+'/truck/export.py',encoding='utf-8-sig').read(); src=src[:src.index('# ---------------- truck body')].replace("json.load(open(H+'/dims.json'))","{}").replace("json.load(open(H+'/cabin.json'))","{}").replace("H+'/..","BL+'"); src=src.replace("H=os.path.dirname(os.path.abspath(__file__))","H='D:/KSP_Dev/navy/cargo'"); exec(src)
import bmesh; L_=open(BL+'/airlifter/export.py',encoding='utf-8-sig').read(); exec(L_[L_.index('def add(m,g'):L_.index('pts=lambda')])
import numpy as np; sys.path.insert(0,H); import assemble as A; from mathutils import Euler
bpy.ops.wm.read_factory_settings(use_empty=True)
for w in('hull','kit'):
    with bpy.data.libraries.load(f"{H}/{'quick_' if Q else ''}{w}.blend") as (a,b): b.meshes=a.meshes; b.objects=a.objects
ME={o.name:o.data for o in b.objects if o and o.type=='MESH'}
ME={o.name:o.data for o in bpy.data.objects if o.type=='MESH'}
HULLS={n for F in A.FORMS.values() for n in F.names}; RAW={}
def raw(g):
    "unique corners of a piece as arrays"
    if g not in RAW:
        me=ME[g]; 
        if Q: bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.triangulate(bm,faces=bm.faces); bm.to_mesh(me); bm.free()
        if not me.uv_layers: me.uv_layers.new()
        me.calc_loop_triangles(); me.calc_tangents(); uv=me.uv_layers.active.data; idx={}; v=[]; T=[]
        for t in me.loop_triangles:
            for li in t.loops:
                l=me.loops[li]; w=uv[li].uv; k=(l.vertex_index,)+tuple(round(a,3) for a in(w[0]*8,w[1]*8,*l.normal,*l.tangent,l.bitangent_sign))
                if k not in idx: idx[k]=len(v); v.append((*me.vertices[l.vertex_index].co,*w,*l.normal,*l.tangent,l.bitangent_sign))
                T.append(idx[k])
        RAW[g]=(np.array(v,float),np.array(T).reshape(-1,3))
    return RAW[g]
FID=np.diag([1.,1.,-1.])
def put(m,items,mat,F=FID,o=(0,0,0)):
    "merges placed pieces into one mesh on the current node"
    V=[];T=[];k=0
    for g,p,r,s in items:
        v,t=raw(g); R=np.array(Euler([math.radians(a) for a in r],'XYZ').to_matrix()); s=np.array(s,float); P=(v[:,:3]*s)@R.T+np.array(p)-np.array(o); n=(v[:,5:8]/s)@R.T; q=(v[:,8:11]*s)@R.T; n/=np.linalg.norm(n,axis=1)[:,None]+1e-9; q/=np.linalg.norm(q,axis=1)[:,None]+1e-9
        V.append(np.hstack([P@F.T,v[:,3:5],n@F.T,q@F.T,-v[:,11:12]])); T.append(t[:,[0,2,1]]+k); k+=len(v)
    V=np.vstack(V).astype('<f4'); T=np.vstack(T).astype('<i4'); assert len(V)<65000,(items[0][0],len(V)); m.I(7,13,len(V),1)
    for sec,a,b in((14,0,3),(15,3,5),(17,5,8),(18,8,12)): m.I(sec); m.b+=np.ascontiguousarray(V[:,a:b]).tobytes()
    m.I(19,T.size); m.b+=T.tobytes(); m.I(22); m.I(8); m.B(1,1); m.I(1,mat); m.n+=len(T)
ID=lambda v:(v[0],v[1],-v[2])
def materials(m,used):
    tx=sorted({('CargoHull' if k=='hull' else 'CargoKit') for k in used if k!='glass'} or {'CargoKit'}); T=[]
    for t in tx: T+=[(t+'.png',0),(t+'_NRM.png',1)]+([(t+'_GLOW.png',0)] if t=='CargoKit' else [])
    ix=lambda n:[a for a,_ in T].index(n+'.png'); m.I(10,len(used))
    for k in used:
        if k=='glass': m.S('CargoGlass'); m.S('KSP/Alpha/Translucent Specular'); m.I(4); m.S('_MainTex'); m.I(4,ix('CargoKit')); m.F(1,1,0,0); m.S('_Color'); m.I(0); m.F(.55,.75,.85,.42); m.S('_SpecColor'); m.I(0); m.F(.6,.65,.7,1); m.S('_Shininess'); m.I(3); m.F(.4); continue
        t='CargoHull' if k=='hull' else 'CargoKit'; e=k!='hull'; m.S('Cargo_'+k); m.S('KSP/Emissive/Bumped Specular' if e else 'KSP/Bumped Specular'); m.I(7 if e else 5); m.S('_MainTex'); m.I(4,ix(t)); m.F(1,1,0,0); m.S('_BumpMap'); m.I(4,ix(t+'_NRM')); m.F(1,1,0,0); m.S('_Color'); m.I(0); m.F(1,1,1,1); m.S('_SpecColor'); m.I(0); m.F(.4,.4,.41,1); m.S('_Shininess'); m.I(3); m.F(.25)
        if e: m.S('_Emissive'); m.I(4,ix(t+'_GLOW')); m.F(1,1,0,0); m.S('_EmissiveColor'); m.I(0); m.F(*((0,0,0,1) if k=='lamp' else (1,1,1,1)))
    m.I(12,len(T)); [(m.S(n),m.I(k)) for n,k in T]
kind=lambda i:'hull' if i[0] in HULLS else 'lamp' if i[4] else 'kit'
def tree(m,n,used):
    by={}; [by.setdefault(kind(i),[]).append(i[:4]) for i in n.inst]
    if hasattr(n,'glass'): by['glass']=[(n.glass,(0,0,0),(0,0,0),(1,1,1))]
    for k,l in by.items(): m.node('mesh_'+k); put(m,l,used.index(k)); m.end()
    for c,p in n.cols: cvx(m,'col_'+c,p,ID,0,3)
    for nm,p,d,r,h,tag in n.caps: m.caps(nm,ID(p),look(ID(d),(0,0,-1)),r,h,tag)
    for nm,p in n.lights: m.light(nm,ID(p),(0,0,0,1),.65,7,(1,.95,.86,1),0)
    for k in n.kids: m.node(k.name,ID(k.pos)); tree(m,k,used); m.end()
def kinds(n): s={kind(i) for i in n.inst}|({'glass'} if hasattr(n,'glass') else set()); [s.update(kinds(k)) for k in n.kids]; return s
import ships
def putm(m,items,mat):
    "merges placed pieces (piece, 3x3, offset) into one mesh on the current node"
    V=[];T=[];k=0
    for g,R,t0,*_ in items:
        v,t=raw(g); I_=np.linalg.inv(R).T; P=v[:,:3]@R.T+t0; n=v[:,5:8]@I_.T; q=v[:,8:11]@R.T; n/=np.linalg.norm(n,axis=1)[:,None]+1e-9; q/=np.linalg.norm(q,axis=1)[:,None]+1e-9
        V.append(np.hstack([P@FID.T,v[:,3:5],n@FID.T,q@FID.T,-v[:,11:12]])); T.append(t[:,[0,2,1]]+k); k+=len(v)
    V=np.vstack(V).astype('<f4'); T=np.vstack(T).astype('<i4'); assert len(V)<40000,(items[0][0],len(V)); m.I(7,13,len(V),1)      # above 40000 corners BDArmoryAvionics does not dent a mesh
    for sec,a,b in((14,0,3),(15,3,5),(17,5,8),(18,8,12)): m.I(sec); m.b+=np.ascontiguousarray(V[:,a:b]).tobytes()
    m.I(19,T.size); m.b+=T.tobytes(); m.I(22); m.I(8); m.B(1,1); m.I(1,mat); m.n+=len(T)
kd=lambda q:'hull' if q[0] in HULLS else 'lamp' if q[3] else 'kit'
for sh in A.SHIPS:
    o=ships.one(sh); nm='CargoShip'+sh; m=begin(nm); used=['hull','kit','lamp','glass']; by={}
    for q in o['fix']: by.setdefault((kd(q),0 if kd(q)=='lamp' else q[4]),[]).append(q)
    c=0
    for (k,g),l in sorted(by.items()):                                              # near pieces together, 24000 corners at most, so that a hit works on a small mesh
        l.sort(key=lambda q:-q[2][1]); lot=[]; n=0
        for q in l+[None]:
            w=len(raw(q[0])[0]) if q else 0
            if lot and (q is None or n+w>24000): m.node(f'mesh_{k}{c}'); putm(m,lot,used.index(k)); m.end(); c+=1; lot=[]; n=0
            if q: lot.append(q); n+=w
    for g in o['glass']: m.node('mesh_glass'); putm(m,[g],used.index('glass')); m.end()
    for n,(p,l) in o['mov'].items(): m.node(n,ID(p)); m.node('mesh_'+n); putm(m,l,used.index('kit')); m.end(); m.end()
    for n,p in o['col']: cvx(m,'col_'+n,p,ID,0,2)
    materials(m,used); print(nm,m.n,'triangles',c,'meshes'); m.save(nm)
n=A.PARTS['Container']; m=begin('CargoContainer'); used=['kit']; tree(m,n,used); materials(m,used); m.save('CargoContainer'); print('EXPORT ok')
