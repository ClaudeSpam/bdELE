import bpy,sys,os,math
H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..'); from write_mu import Mu
bpy.ops.wm.open_mainfile(filepath=H+'/stormshadow.blend')
q=lambda d:(0,math.sin(math.radians(d)/2),0,math.cos(math.radians(d)/2))
m=Mu('StormShadow'); m.begin('StormShadow',root=True); P='rotationTransform/StormShadowModel/'
FOLD={'wingStbd':(90,6),'wingPort':(-90,-6)}
m.spin('StormShadowDeploy',{P+k:v for k,v in FOLD.items()},.8)
m.begin('rotationTransform'); m.begin('StormShadowModel'); n=0
for o in sorted(bpy.data.objects,key=lambda o:o.name):
    if o.type!='MESH': continue
    l=o.location; m.begin(o.name,(l.x,l.z,l.y),q(FOLD[o.name][0]) if o.name in FOLD else (0,0,0,1)); n+=m.mesh(o.data); m.end()
m.end()
import bmesh
for i,(lo,hi) in enumerate(((.09,9),(-9,.11))):              # two convex shapes that hug the body, so mounted parts sit flush
    bm=bmesh.new(); seen={}
    for n_ in('Body','Fairing'):
        for v in bpy.data.objects[n_].data.vertices:
            if lo<=v.co.y<=hi: seen.setdefault(round(v.co.y/.32),[]).append(v.co)
    ks=sorted(seen); pts=[]
    for k in ks:
        r=seen[k]; ext=max(r,key=lambda c:abs(c.x)).y; r=[c for c in r if abs(c.y-ext)<.02]
        for j in range(10): t=2*math.pi*(j+.5)/10; pts.append(max(r,key=lambda c:c.x*math.cos(t)+c.z*math.sin(t)))
    pts+=[max((c for r in seen.values() for c in r),key=lambda c:c.y*(1 if i==0 else -1))]
    for p in {tuple(round(q,4) for q in p) for p in pts}: bm.verts.new(p)
    bmesh.ops.convex_hull(bm,input=bm.verts); bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS'); bmesh.ops.triangulate(bm,faces=bm.faces); bm.verts.index_update()
    assert len(bm.faces)<255,len(bm.faces)
    m.begin('collider%d'%i); m.I(25); m.B(0,1); m.I(13,len(bm.verts),1); m.I(14); [m.F(v.co.x,v.co.z,v.co.y) for v in bm.verts]
    m.I(19,3*len(bm.faces)); [m.I(f.verts[0].index,f.verts[2].index,f.verts[1].index) for f in bm.faces]; m.I(22); m.end(); print('MU collider',len(bm.faces))
s=math.sqrt(.5); m.begin('exhaustTransform',(0,0,-2.5),(-s,0,0,s)); m.end(); m.end()
m.I(10,1); m.S('StormShadow'); m.S('KSP/Bumped Specular'); m.I(5)
m.S('_MainTex'); m.I(4,0); m.F(1,1,0,0); m.S('_BumpMap'); m.I(4,1); m.F(1,1,0,0)
m.S('_Color'); m.I(0); m.F(1,1,1,1); m.S('_SpecColor'); m.I(0); m.F(.35,.35,.36,1); m.S('_Shininess'); m.I(3); m.F(.22)
m.I(12,2); m.S('StormShadow.png'); m.I(0); m.S('StormShadow_NRM.png'); m.I(1)
m.end()
open(H+'/StormShadow.mu','wb').write(m.b); print('MU',n,'triangles',len(m.b),'bytes')
