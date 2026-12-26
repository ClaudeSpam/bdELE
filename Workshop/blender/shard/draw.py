import bpy,bmesh,math,sys; sys.path.insert(0,'D:/KSP_Dev/blender/shard'); from shape import *; from mathutils import Vector as V
mode=sys.argv[sys.argv.index('--')+1]; ortho=mode!='hero'
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
def mat(n,c,r=.5,m=0,bump=0):
    q=bpy.data.materials.new(n); q.use_nodes=True; nt=q.node_tree; b=next(x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=r; b.inputs['Metallic'].default_value=m
    if bump: t=nt.nodes.new('ShaderNodeTexNoise'); t.inputs['Scale'].default_value=1.3; a=nt.nodes.new('ShaderNodeMapRange'); a.inputs[3].default_value=r-.07; a.inputs[4].default_value=r+.1; nt.links.new(t.outputs[0],a.inputs[0]); nt.links.new(a.outputs[0],b.inputs['Roughness'])
    return q
M=dict(skin=mat('skin',(.21,.29,.38) if ortho else (.034,.036,.041),.55,0,1),glass=mat('glass',(.75,.48,.12) if ortho else (.50,.27,.04),.12,.75),dark=mat('dark',(.05,.07,.10) if ortho else (.006,.006,.007),.6),line=mat('line',(.10,.14,.19) if ortho else (.012,.012,.014),.7),metal=mat('metal',(.45,.45,.46),.35,.8),tyre=mat('tyre',(.02,.02,.02),.8),mark=mat('mark',(.13,.135,.145),.6),edge=mat('edge',(.85,.93,1.)))
def mesh(name,polys,m,bev=0,mirror=True):
    bm=bmesh.new(); mats=[]
    for id,*pts in polys:
        for s in((1,-1) if mirror else(1,)):
            f=bm.faces.new([bm.verts.new((s*p[0],p[1],p[2])) for p in pts]); f.material_index=mats.index(id) if id in mats else (mats.append(id) or len(mats)-1)
    bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-4); bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]); print(name,'open edges',sum(not e.is_manifold for e in bm.edges)); me=bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); [me.materials.append(M[i]) for i in mats]; o=bpy.data.objects.new(name,me); sc.collection.objects.link(o)
    if bev: b=o.modifiers.new('b','BEVEL'); b.width=bev; b.segments=1; b.limit_method='ANGLE'; b.angle_limit=math.radians(1.5)
    return o
body=mesh('body',TOP+BOT,None,.012)
# butterfly tail: thin diamond section
def tail():
    r0,r1,t1,t0=[V(p) for p in TAIL]; n=((t0-r0).cross(r1-r0)).normalized(); mr,mt=r0.lerp(r1,.42),t0.lerp(t1,.42); P=[]
    for g in(1,-1): a,b=mr+n*.055*g,mt+n*.03*g; P+=[('skin',r0,a,b,t0),('skin',a,r1,t1,b)]
    a,b,c,d=mt+n*.03,mt-n*.03,mr+n*.055,mr-n*.055; return P+[('skin',t0,a,t1,b),('skin',r0,c,r1,d)]
mesh('tail',tail(),None,.006)
def patch(a,b,c,uv,m,off=.012,mirror=True):
    a,b,c=V(a),V(b),V(c); n=(b-a).cross(c-a).normalized(); n=n if n.z>0 else -n
    mesh('patch',[(m,*[a+(b-a)*u+(c-a)*v+n*off for u,v in uv])],None,0,mirror)
def seam(p,q,n,w=.016,m='line',off=.010): p,q,n=V(p),V(q),V(n).normalized(); n=n if n.z>0 else -n; d=(q-p).normalized().cross(n)*w/2; mesh('seam',[(m,p+d+n*off,q+d+n*off,q-d+n*off,p-d+n*off)],None)
nor=lambda a,b,c:(V(b)-V(a)).cross(V(c)-V(a)); lerp=lambda a,b,t:V(a).lerp(V(b),t)
# intakes: slanted grids on the shoulder plate behind the cockpit
a,b,c=A_,A,S1; IN=[(.50,.36),(.84,.13),(.70,.27+.0),(.36,.55)]; IN=[(.30,.32),(.80,.13),(.42,.52),(.07,.72)]
patch(a,b,c,IN,'dark',.012)
for i in range(1,10): t=i/10; p0=[C*(1-t) for C in IN[0]]; u0=[IN[0][k]*(1-t)+IN[1][k]*t for k in(0,1)]; u1=[IN[3][k]*(1-t)+IN[2][k]*t for k in(0,1)]; g=lambda u:V(a)+(V(b)-V(a))*u[0]+(V(c)-V(a))*u[1]; seam(g(u0),g(u1),nor(a,b,c),.022,'skin',.022)
# exhaust slit along the back edge
patch(S2,K,Q,[(.80,.10),(.12,.80),(.16,.62-.0),(.64,.12)],'dark',.012)
# elevons
nn=nor(C0,C1w,K); te=lambda t:lerp(K,T2,t); hi_=lambda t:te(t)+(lerp(C0,C1w,t)-te(t))*.62
for x0,x1 in((.05,.47),(.50,.90)): seam(hi_(x0),hi_(x1),nn,.022); seam(hi_(x0),te(x0),nn,.022); seam(hi_(x1),te(x1),nn,.022)
# saw-tooth panel seams on the main plate, canopy frames
nw=nor(B0,B1,C0)
for t in(.22,.55):
    p,q=lerp(B0,B1,t),lerp(C0,C1w,t); k=5; u=(q-p)/k; s_=u.cross(nw).normalized()*.07; pts=[p]
    for i in range(k): pts+=[p+u*(i+.5)+s_,p+u*(i+1)]
    [seam(x,y,nw,.012) for x,y in zip(pts,pts[1:])]
for p,q,f in((W,P,(W,C1,P)),(C1,P,(W,C1,P)),(C1,CB,(C1,CB,P)),(CB,P,(P,CB,D)),(W,C1,(W,C1,P))): seam(p,q,nor(*f),.055,'skin',.012)
def cyl(a,b,r,m,n=24):
    a,b=V(a),V(b); d=b-a; bm=bmesh.new(); bmesh.ops.create_cone(bm,cap_ends=True,segments=n,radius1=r,radius2=r,depth=d.length); bm.transform(__import__('mathutils').Matrix.Translation((a+b)/2)@d.to_track_quat('Z','Y').to_matrix().to_4x4()); me=bpy.data.meshes.new('c'); bm.to_mesh(me); bm.free(); me.materials.append(M[m]); o=bpy.data.objects.new('c',me); sc.collection.objects.link(o)
for s in(1,-1):
    x,y,r=MW; z=GND+r; cyl((s*x,y,z),(s*x,y,-.05),.055,'metal'); cyl((s*(x+.02),y,z),(s*(x+.24),y,z),r,'tyre'); cyl((s*(x+.0),y,z),(s*(x+.25),y,z),r*.5,'metal'); cyl((s*x,y-.05,-.75),(s*x,y-.75,-.1),.035,'metal'); mesh('door',[('skin',(x+.06,y+.55,-.12),(x+.06,y-.62,-.12),(x+.16,y-.50,-.68),(x+.16,y+.40,-.68))],None)
x,y,r=NW; z=GND+r; cyl((0,y,z+.02),(0,y,-.1),.045,'metal'); [cyl((s*.05,y,z),(s*.17,y,z),r,'tyre') for s in(1,-1)]; [cyl((s*.03,y,z),(s*.175,y,z),r*.5,'metal') for s in(1,-1)]
if not ortho:
    M['suit']=mat('suit',(.62,.27,.06),.7); M['face']=mat('face',(.27,.55,.12),.6); kx,ky=1.9,5.0
    for a,b,r,m in(((-.09,0),(-.09,.22),.075,'suit'),((.09,0),(.09,.22),.075,'suit'),((0,.20),(0,.52),.17,'suit')): cyl((kx+a[0],ky,GND+a[1]),(kx+b[0],ky,GND+b[1]),r,m)
    for q in(1,-1): cyl((kx+q*.17,ky,GND+.48),(kx+q*.27,ky,GND+.24),.05,'suit')
    bpy.ops.mesh.primitive_uv_sphere_add(radius=.19,location=(kx,ky,GND+.68)); bpy.context.object.data.materials.append(M['face']); bpy.ops.object.shade_smooth()
sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=48; w=bpy.data.worlds.new('w'); w.use_nodes=True; sc.world=w; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND')
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam
l=bpy.data.lights.new('s','SUN'); l.angle=.06; so=bpy.data.objects.new('s',l); sc.collection.objects.link(so)
def look(p,t): cam.location=p; cam.rotation_euler=(V(t)-V(p)).to_track_quat('-Z','Y').to_euler()
H='D:/KSP_Dev/blender/shard/'
if ortho:
    cam.data.type='ORTHO'; sc.render.film_transparent=True; bg.inputs[1].default_value=.55; bg.inputs[0].default_value=(.8,.9,1,1); l.energy=2.6; sc.view_settings.view_transform='Standard'; PX=100
    for nme,p,t,wd,hg,sun in(('top',(0,0,30),(0,0,0),9.6,13.2,(.6,.5,.62)),('side',(30,0,.2),(0,0,.2),13.2,3.6,(.75,.35,.6)),('front',(0,30,.2),(0,0,.2),9.6,3.6,(.5,.7,.5))):
        look(p,t)
        if nme=='top': cam.rotation_euler=(0,0,0)
        so.rotation_euler=V(sun).to_track_quat('Z','Y').to_euler(); sc.render.resolution_x,sc.render.resolution_y=int(wd*PX),int(hg*PX); cam.data.ortho_scale=max(wd,hg); sc.render.filepath=H+f'o_{nme}.png'; bpy.ops.render.render(write_still=True)
else:
    bg.inputs[1].default_value=.55; bg.inputs[0].default_value=(.36,.42,.52,1); l.energy=6; sc.view_settings.view_transform='AgX'; sc.view_settings.look='AgX - Medium High Contrast'; bpy.ops.mesh.primitive_plane_add(size=400,location=(0,0,GND)); bpy.context.object.data.materials.append(mat('g',(.17,.17,.175),.85))
    for nme,p,t,L,sun in(('front',(9.0,12.2,3.7),(.35,.75,-.05),45,(.80,-.25,.50)),('rear',(8.8,-12.4,6.0),(-.3,.0,-.1),37,(.85,.35,.5))):
        look(p,t); so.rotation_euler=V(sun).to_track_quat('Z','Y').to_euler(); cam.data.lens=L; sc.render.resolution_x,sc.render.resolution_y=1500,800; sc.render.filepath=H+f'h_{nme}.png'; bpy.ops.render.render(write_still=True)
