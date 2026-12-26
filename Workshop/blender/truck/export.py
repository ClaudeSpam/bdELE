import bpy,sys,os,math,json; from mathutils import Vector,Matrix
H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..'); from write_mu import Mu as Base
OUT=sys.argv[sys.argv.index('--')+1]; dim=json.load(open(H+'/dims.json')); cab=json.load(open(H+'/cabin.json'))
PART=lambda o:lambda v:(v[0]-o[0],v[1]-o[1],-(v[2]-o[2]))        # nose +Y, top -Z
UP=lambda v:(v[0],v[2],v[1])                                     # wheels: y up, z forward
IVA=lambda v:(-v[0],v[2]-.9,-v[1])                               # KSP interior space for a nose +Y part
def look(f,u):
    f=Vector(f).normalized(); r=Vector(u).cross(f).normalized(); u=f.cross(r); q=Matrix((r,u,f)).transposed().to_quaternion(); return(q.x,q.y,q.z,q.w)
class Mu(Base):
    def mesh(s,me,f,mat=0,piv=(0,0,0)):
        """f maps a Blender point; directions use the same map without its offset. piv is already in KSP space."""
        z=f((0,0,0)); d=lambda v:tuple(a-b for a,b in zip(f(v),z)); me.calc_loop_triangles(); me.calc_tangents(); uv=me.uv_layers.active.data; idx={};v=[];tri=[]
        for t in me.loop_triangles:
            q=[]
            for li in t.loops:
                l=me.loops[li]; w=uv[li].uv; k=(l.vertex_index,)+tuple(round(a,4) for a in(*w,*l.normal,*l.tangent,l.bitangent_sign))
                if k not in idx: idx[k]=len(v); v.append((tuple(a-b for a,b in zip(f(me.vertices[l.vertex_index].co),piv)),tuple(w),d(l.normal),(*d(l.tangent),-l.bitangent_sign)))
                q.append(idx[k])
            tri+=[q[0],q[2],q[1]]
        assert len(v)<65000; s.I(7,13,len(v),1)
        for sec,i in((14,0),(15,1),(17,2),(18,3)): s.I(sec); [s.F(*a[i]) for a in v]
        s.I(19,len(tri)); s.I(*tri); s.I(22); s.I(8); s.B(1,1); s.I(1,mat); return len(tri)//3
    def node(s,name,pos=(0,0,0),rot=(0,0,0,1),tag=None,layer=0):
        s.I(0); s.S(name); s.F(*pos); s.F(*rot); s.F(1,1,1); s.I(24); s.S(tag or 'Untagged'); s.I(layer)
    def boxc(s,name,c,size,f,layer=0,tag=None):
        s.node(name,layer=layer,tag=tag); s.I(28); s.B(0); a=f(tuple(p-q/2 for p,q in zip(c,size))); b=f(tuple(p+q/2 for p,q in zip(c,size))); s.F(*[abs(p-q) for p,q in zip(a,b)]); s.F(*[(p+q)/2 for p,q in zip(a,b)]); s.end()
    def caps(s,name,pos,rot,r,h,tag): s.node(name,pos,rot,tag,21); s.I(27); s.B(1); s.F(r,h); s.I(1); s.F(0,0,0); s.end()
    def light(s,name,pos,rot,inten,rng,col,spot): s.node(name,pos,rot); s.I(23); s.I(0 if spot else 2); s.F(inten,rng,*col); s.I(-1); s.F(spot or 30); s.end()
    def mats(s,tx,n):
        """0 body, then n lamp materials that can glow."""
        s.I(10,1+n)
        for i in range(1+n):
            em=i>0 or tx=='Cabin'; s.S(f'{tx}{i}'); s.S('KSP/Emissive/Bumped Specular' if em else 'KSP/Bumped Specular'); s.I(7 if em else 5); s.S('_MainTex'); s.I(4,0); s.F(1,1,0,0); s.S('_BumpMap'); s.I(4,1); s.F(1,1,0,0); s.S('_Color'); s.I(0); s.F(1,1,1,1); s.S('_SpecColor'); s.I(0); s.F(.4,.4,.41,1); s.S('_Shininess'); s.I(3); s.F(.25)
            if em: s.S('_Emissive'); s.I(4,2); s.F(1,1,0,0); s.S('_EmissiveColor'); s.I(0); s.F(*((1,1,1,1) if tx=='Cabin' else (0,0,0,1)))
        g=n>0 or tx=='Cabin'; s.I(12,3 if g else 2); s.S(tx+'.png'); s.I(0); s.S(tx+'_NRM.png'); s.I(1); g and (s.S(tx+'_GLOW.png'),s.I(0))      # KSP skips the list if a texture in it is unused
    def save(s,name): s.end(); open(f'{OUT}/{name}.mu','wb').write(s.b); print('MU',name,s.n,'triangles',len(s.b),'bytes')
def begin(name,layer=0): m=Mu(name); m.begin(name,root=True,layer=layer); m.n=0; return m
M=lambda n:bpy.data.objects[n].data
def hull(m,name,groups,f,test,n=60,layer=0):
    import bmesh
    bm=bmesh.new(); [bm.verts.new(v) for v in {tuple(round(a,3) for a in v.co) for g in groups for v in M(g).vertices if test(v.co)}]
    bmesh.ops.convex_hull(bm,input=bm.verts); bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS'); bmesh.ops.dissolve_limit(bm,angle_limit=math.radians(9),verts=bm.verts,edges=bm.edges); 
    pts=[v.co.copy() for v in bm.verts]; bm.free(); bm=bmesh.new(); [bm.verts.new(p) for p in pts]; bmesh.ops.convex_hull(bm,input=bm.verts); bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS'); bmesh.ops.triangulate(bm,faces=bm.faces); bm.verts.index_update(); assert len(bm.faces)<255,(name,len(bm.faces)); col(m,name,bm,f,1,layer)
def col(m,name,bm,f,convex,layer):
    m.node(name,layer=layer); m.I(25); m.B(0,convex); m.I(13,len(bm.verts),1); m.I(14); [m.F(*f(v.co)) for v in bm.verts]; m.I(19,3*len(bm.faces)); [m.I(q.verts[0].index,q.verts[2].index,q.verts[1].index) for q in bm.faces]; m.I(22); m.end()
# ---------------- truck body
bpy.ops.wm.open_mainfile(filepath=H+'/truck.blend'); f=PART((0,0,.9)); m=begin('TruckCab')
for g,i in(('Cab',0),('LampF',1),('LampR',2)): m.node(g); m.n+=m.mesh(M(g),f,i); m.end()
hull(m,'col_cab',['Cab'],f,lambda c:c.y>-.105 and c.z>.92 and abs(c.x)<.985 and not(c.z>2.70 and c.y>.9) and c.y<2.035)
m.boxc('col_front',(0,1.86,.62),(1.9,.40,.6),f); m.boxc('col_frame',(0,-.6,.80),(.76,3.9,.20),f); m.boxc('col_engine',(0,.95,.72),(1.0,1.5,.44),f)
m.boxc('col_tank',(.72,-.67,.62),(.44,1.0,.46),f); m.boxc('col_box',(-.72,-.65,.62),(.44,1.0,.46),f); [m.boxc('col_step',(s*.86,.42,.55),(.24,.42,.30),f) for s in(1,-1)]
FW=dim['FW']; m.boxc('col_plate',(FW[0],FW[1],1.0),(.6,.7,.10),f); m.node('hitchNode',f(FW),look((0,0,-1),(0,1,0))); m.end()
for s,n in((-1,'Left'),(1,'Right')):
    q=look((-s,0,0),(0,0,-1)); m.caps('airlock'+n,f((s*1.32,1.12,1.42)),q,.30,.76,'Airlock'); m.caps('ladder'+n,f((s*1.16,.45,1.05)),q,.25,1.9,'Ladder')
for s in(1,-1): m.light('headlight',f((s*.845,2.12,.87)),look((0,1,.07),(0,0,-1)),1.6,60,(1,.95,.82,1),62)
m.light('cabGlow',f((0,2.0,2.62)),look((0,1,0),(0,0,-1)),.5,4,(1,.8,.5,1),0); m.mats('Truck',2); m.save('TruckCab')
# ---------------- wheel
m=begin('TruckWheel'); m.node('hub'); m.n+=m.mesh(M('hub'),UP); m.boxc('hubCollider',(.10,0,0),(.12,.12,.12),UP,26); m.end()
m.node('suspensionPivot'); m.node('SteeringPivot'); m.node('WheelPivot'); m.node('wheel'); m.n+=m.mesh(M('wheel'),UP); m.end(); m.end(); m.end(); m.end()
m.node('WheelCollider',layer=27); m.I(29); m.F(5,.42,0,0,0,0,3,.5,.05,.4,1,.8,.5,1,.2,1,.5,.75,1); m.end(); m.mats('Truck',0); m.save('TruckWheel')
# ---------------- trailer
bpy.ops.wm.open_mainfile(filepath=H+'/trailer.blend'); f=PART((0,-2.2,1.15)); m=begin('TrailerFlat')
m.I(2,1); m.S('TrailerLegs'); m.F(*[0]*6); m.I(0,1); m.S('legs'); m.S('m_LocalPosition.z'); m.I(0,8,8,13)
for i in range(13): u=i/12; m.F(1.2*u,-.42*u*u*(3-2*u),-.42*6*u*(1-u)/1.2,-.42*6*u*(1-u)/1.2); m.I(0)
m.S('TrailerLegs'); m.B(0)
for g,i in(('Trailer',0),('LampR',1)): m.node(g); m.n+=m.mesh(M(g),f,i); m.end()
m.node('legs'); m.n+=m.mesh(M('legs'),f); [m.boxc('col_leg',(s*.55,-1.75,.23),(.26,.30,.38),f) for s in(1,-1)]; m.end()
m.boxc('col_deck',(0,-2.2,1.165),(1.98,5.6,.07),f); m.boxc('col_frame',(0,-3.05,1.0),(.8,3.7,.2),f); m.boxc('col_head',(0,.57,1.42),(1.94,.08,.46),f)
m.node('hitchNode',f((0,0,1.06)),look((0,0,1),(0,1,0))); m.end(); m.mats('Trailer',1); m.save('TrailerFlat')
# ---------------- interior
bpy.ops.wm.open_mainfile(filepath=H+'/cabin.blend'); f=IVA; m=begin('TruckIVA',20)
for g in('Shell','Trim'): m.node(g,layer=20); m.n+=m.mesh(M(g),f); m.end()
for g,(c,q) in cab['place'].items():
    R=Matrix.Rotation(0,3,'X') if 0 else __import__('mathutils').Quaternion(q).to_matrix(); z=f((0,0,0)); d=lambda v:tuple(a-b for a,b in zip(f(v),z)); fw,up=d(R.col[2]),d(R.col[1]); piv=f(c); rot=look(fw,up)
    # geometry goes into the pivot's own frame so the wheel can spin round its column
    r=Vector(up).cross(Vector(fw)); B=(r,Vector(up),Vector(fw)); loc=lambda v,B=B,piv=piv:tuple((Vector(f(v))-Vector(piv)).dot(b) for b in B)
    m.node(g,piv,rot,layer=20); m.n+=m.mesh(M(g),loc)
    if g.startswith('btn_'): m.I(28); m.B(0); m.F(.074,.054,.03); m.F(0,0,0)
    m.end()
import bmesh
bm=bmesh.new(); pr=[(-.04,1.0),(1.92,1.0),(1.92,1.55),(1.76,2.2),(1.60,2.6),(-.04,2.6)]; a=[bm.verts.new((-.9,*p)) for p in pr]; b=[bm.verts.new((.9,*p)) for p in pr]; bm.faces.new(a); bm.faces.new(b)
for i in range(6): j=(i+1)%6; bm.faces.new([a[i],a[j],b[j],b[i]])
bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bmesh.ops.reverse_faces(bm,faces=bm.faces); bmesh.ops.triangulate(bm,faces=bm.faces); bm.verts.index_update(); col(m,'shellCollider',bm,f,0,16)
for n,c,s in(('c_dash',(0,1.75,1.30),(1.8,.34,.58)),('c_console',(.05,1.60,1.30),(.44,.36,.6)),('c_seatL',(-.55,.98,1.14),(.42,.36,.27)),('c_seatR',(.55,.98,1.14),(.42,.36,.27)),('c_backL',(-.55,.80,1.5),(.40,.10,.55)),('c_backR',(.55,.80,1.5),(.40,.10,.55)),('c_bunk',(0,.17,2.13),(1.8,.42,.14)),('c_backbox',(0,.0,1.35),(1.6,.10,.56)),('c_lockers',(0,1.56,2.45),(1.8,.30,.30))): m.boxc(n,c,s,f,16)
for s,n in((-1,'SeatL'),(1,'SeatR')): m.node(n,f((s*.55,.99,1.19)),look((0,0,-1),(0,1,0)),layer=16); m.end()
for y,i in((.6,.75),(1.35,.45)): m.light('cabinLight',f((0,y,2.45)),(0,0,0,1),i,3.2,(1,.94,.82,1),0)
m.mats('Cabin',0); m.save('TruckIVA')
