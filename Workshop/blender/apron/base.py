import bpy,bmesh,math,sys,os
from mathutils import Vector as V,Matrix
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; MATS={}
COL=dict(body=(.40,.42,.44),dark=(.10,.105,.115),glass=(.03,.05,.08),metal=(.55,.56,.58),tyre=(.035,.035,.04),inner=(.60,.62,.60),mark=(.72,.34,.05),light=(.9,.88,.8))
def mat(n):
    if n not in MATS:
        m=bpy.data.materials.new(n); m.use_nodes=True; b=next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value=(*COL[n],1); b.inputs['Roughness'].default_value=.15 if n=='glass' else .55; MATS[n]=m
    return MATS[n]
def obj(bm,name,id,smooth=35,bev=0,seg=2):
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); me=bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o=bpy.data.objects.new(name,me); sc.collection.objects.link(o); me.materials.append(mat(id))
    if bev: m=o.modifiers.new('b','BEVEL'); m.width=bev; m.segments=seg; m.limit_method='ANGLE'; m.angle_limit=math.radians(32)
    if smooth:
        for p in me.polygons: p.use_smooth=True
        bpy.context.view_layer.objects.active=o; o.select_set(True); bpy.ops.object.shade_auto_smooth(angle=math.radians(smooth)); o.select_set(False)
    return o
def prism(pts,ax,a,b,name='p',id='body',bev=.03,seg=2,smooth=35):
    """outline in the plane across axis ax, from a to b"""
    bm=bmesh.new(); f=lambda p,h:{'x':(h,p[0],p[1]),'y':(p[0],h,p[1]),'z':(p[0],p[1],h)}[ax]; A=[bm.verts.new(f(p,a)) for p in pts]; B=[bm.verts.new(f(p,b)) for p in pts]; n=len(pts); bm.faces.new(A[::-1]); bm.faces.new(B); [bm.faces.new((A[i],A[(i+1)%n],B[(i+1)%n],B[i])) for i in range(n)]; return obj(bm,name,id,smooth,bev,seg)
def box(c,s,id='body',bev=.02,rot=None,name='box'):
    x,y,z=[q/2 for q in s]; o=prism([(-x,-y),(x,-y),(x,y),(-x,y)],'z',-z,z,name,id,min(bev,min(s)*.3)); o.location=c; 
    if rot: o.rotation_euler=[math.radians(q) for q in rot]
    return o
def cyl(a,b,r,id='metal',n=24,r2=None,bev=0,name='cyl'):
    a,b=V(a),V(b); bm=bmesh.new(); bmesh.ops.create_cone(bm,cap_ends=True,segments=n,radius1=r,radius2=r if r2 is None else r2,depth=(b-a).length); o=obj(bm,name,id,40,bev); o.matrix_world=Matrix.Translation((a+b)/2)@(b-a).to_track_quat('Z','Y').to_matrix().to_4x4(); return o
def ring(y,cx,cz,w,ht,hb,e=2.6,n=40,x0=None):
    """superellipse section at y: half width w, height above and below cz"""
    r=[]
    for i in range(n):
        t=2*math.pi*i/n; c,s=math.cos(t),math.sin(t); r.append((cx+w*abs(c)**(2/e)*(1 if c>=0 else -1),y,cz+(ht if s>=0 else hb)*abs(s)**(2/e)*(1 if s>=0 else -1)))
    return r
def loft(rings,name,id='body',smooth=40,caps=True):
    bm=bmesh.new(); R=[[bm.verts.new(p) for p in r] for r in rings]; n=len(rings[0])
    for a,b in zip(R,R[1:]): [bm.faces.new((a[i],a[(i+1)%n],b[(i+1)%n],b[i])) for i in range(n)]
    if caps: bm.faces.new(R[0][::-1]); bm.faces.new(R[-1])
    return obj(bm,name,id,smooth)
def spline(K,n):
    """Catmull-Rom through rows of numbers, n steps per gap"""
    out=[]
    for i in range(len(K)-1):
        p0,p1,p2,p3=K[max(0,i-1)],K[i],K[i+1],K[min(len(K)-1,i+2)]
        for j in range(n): t=j/n; out.append([.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3) for a,b,c,d in zip(p0,p1,p2,p3)])
    return out+[list(K[-1])]
def boo(o,c,op='DIFFERENCE',id=None):
    if id: 
        c.data.materials.clear(); c.data.materials.append(mat(id))
    m=o.modifiers.new('x','BOOLEAN'); m.object=c; m.operation=op; m.solver='EXACT'; m.material_mode='TRANSFER'; bpy.context.view_layer.objects.active=o
    while o.modifiers[0]!=m: bpy.ops.object.modifier_apply(modifier=o.modifiers[0].name)
    bpy.ops.object.modifier_apply(modifier=m.name); bpy.data.objects.remove(c); return o
def smooth(o,a=35):
    for p in o.data.polygons: p.use_smooth=True
    bpy.context.view_layer.objects.active=o; o.select_set(True); bpy.ops.object.shade_auto_smooth(angle=math.radians(a)); o.select_set(False)
def edges(o): bm=bmesh.new(); bm.from_mesh(o.data); n=sum(1 for e in bm.edges if len(e.link_faces)!=2); v=bm.calc_volume(); bm.free(); return f'{o.name}: open edges {n}, volume {v:.1f}'
def wheel(c,r,w,hub='metal'):
    x,y,z=c; P=[(-w/2,r*.62),(-w/2,r*.93),(-w*.36,r),(w*.36,r),(w/2,r*.93),(w/2,r*.62)]; bm=bmesh.new(); n=36; R=[[bm.verts.new((px,pr*math.cos(2*math.pi*i/n),pr*math.sin(2*math.pi*i/n))) for px,pr in P] for i in range(n)]
    for i in range(n):
        for k in range(5): bm.faces.new((R[i][k],R[i][k+1],R[(i+1)%n][k+1],R[(i+1)%n][k]))
    o=obj(bm,'tyre','tyre',40); o.location=c; s=1 if x>0 else -1; cyl((x-w*.42,y,z),(x+w*.42,y,z),r*.63,'dark'); cyl((x+s*w*.30,y,z),(x+s*w*.46,y,z),r*.42,hub); cyl((x+s*w*.46,y,z),(x+s*w*.56,y,z),r*.18,'dark',16)
    for i in range(18): a=2*math.pi*i/18; box((x,y+r*.985*math.cos(a),z+r*.985*math.sin(a)),(w*.96,r*.10,r*.07),'tyre',.004,(math.degrees(a)-90,0,0))
def kerbal(x,y,z=0): cyl((x,y,z),(x,y,z+.42),.13,'light',16,.15); bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=20,v_segments=12,radius=.2); o=obj(bm,'k','mark'); o.location=(x,y,z+.6)
def shoot(tag,views,size=(900,540)):
    sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=24; w=bpy.data.worlds.new('w'); w.use_nodes=True; sc.world=w; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.62,.69,.80,1); bg.inputs[1].default_value=.8; sc.view_settings.view_transform='Standard'; sc.render.resolution_x,sc.render.resolution_y=size
    bpy.ops.mesh.primitive_plane_add(size=400); g=bpy.data.materials.new('g'); g.use_nodes=True; next(n for n in g.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.23,.24,.24,1); bpy.context.object.data.materials.append(g)
    for d,e in((V((-.5,.6,1.1)),3.2),(V((.8,.2,.6)),1.0)): l=bpy.data.lights.new('s','SUN'); l.energy=e; l.angle=.04; o=bpy.data.objects.new('s',l); o.rotation_euler=d.to_track_quat('Z','Y').to_euler(); sc.collection.objects.link(o)
    c=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',c); sc.collection.objects.link(co); sc.camera=co
    for i,(p,t,L) in enumerate(views): co.location=p; co.rotation_euler=(V(t)-V(p)).to_track_quat('-Z','Y').to_euler(); c.lens=L; c.clip_end=500; sc.render.filepath=f'{H}/g_{tag}{i}.png'; bpy.ops.render.render(write_still=True)
H=os.path.dirname(os.path.abspath(__file__))
