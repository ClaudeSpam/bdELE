"""Solid tools: one closed hull, pockets cut out of it, doors lifted from its own skin. Nothing is ever left open behind a door."""
from kit import *; import kit; from shape import *
def bobj(name,bm,ids=None):
    bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]); me=bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); [me.materials.append(mat(i)) for i in ids or []]; o=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(o); return o
def polys(bm,F,mi=0,mirror=True):
    for t in F:
        for s in((1,-1) if mirror else(1,)): f=bm.faces.new([bm.verts.new((s*p[0],p[1],p[2])) for p in t]); f.material_index=mi
def hull():
    bm=bmesh.new(); polys(bm,TOP,0); polys(bm,TOPC,0,False); polys(bm,BOT,1); polys(bm,BOTC,1,False); o=bobj('hull',bm,['body','under']); check(o,'hull'); return o
def check(o,n):
    bm=bmesh.new(); bm.from_mesh(o.data); k=sum(not e.is_manifold for e in bm.edges); v=bm.calc_volume(); bm.free(); print('SOLID',n,'open edges',k,'volume %.2f'%v,flush=True)
def prism(P,z0,z1,id):
    """P: plan points; z0,z1: a number or one height per point."""
    n=len(P); lo=z0 if hasattr(z0,'__len__') else [z0]*n; hi=z1 if hasattr(z1,'__len__') else [z1]*n; bm=bmesh.new(); a=[bm.verts.new((*p[:2],z)) for p,z in zip(P,lo)]; b=[bm.verts.new((*p[:2],z)) for p,z in zip(P,hi)]
    bm.faces.new(a); bm.faces.new(b); [bm.faces.new((a[i],a[(i+1)%n],b[(i+1)%n],b[i])) for i in range(n)]; return bobj('cut',bm,[id])
def boo(o,c,op='DIFFERENCE',keep=False):
    m=o.modifiers.new('b','BOOLEAN'); m.object=c; m.operation=op; m.solver='EXACT'; m.material_mode='TRANSFER'; bpy.context.view_layer.objects.active=o; bpy.ops.object.modifier_apply(modifier='b')
    if not keep: bpy.data.objects.remove(c)
    return o
def dup(o): q=o.copy(); q.data=o.data.copy(); bpy.context.collection.objects.link(q); return q
def grow(P,g):
    """moves every side of a convex plan outline by g"""
    c=sum((Vector(p[:2]) for p in P),Vector((0,0)))/len(P); n=len(P); out=[]
    for i in range(n):
        a,b,d=(Vector(P[(i+j)%n][:2]) for j in(-1,0,1)); q=[]
        for s,t in((a,b),(b,d)): u=(t-s).normalized(); w=Vector((-u.y,u.x)); w=-w if w.dot(b-c)<0 and w.dot((s+t)/2-c)<0 else w; q.append(w if w.dot((s+t)/2-c)>0 else -w)
        w=q[0]+q[1]; out.append(tuple(b+w*(g/(w.length_squared/2))))
    return out
def skin(o,P,side,th,id,inner,mirror=False):
    """A door: the hull's own faces (side 1 top, -1 underside) inside outline P, th thick, inner side painted 'inner'."""
    bm=bmesh.new(); polys(bm,(TOP if side>0 else BOT)); polys(bm,(TOPC if side>0 else BOTC),0,False); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); c=sum((Vector(p[:2]) for p in P),Vector((0,0)))/len(P); n=len(P)
    for i in range(n):
        a,b=Vector(P[i][:2]),Vector(P[(i+1)%n][:2]); u=b-a; w=Vector((-u.y,u.x)); w=-w if w.dot((a+b)/2-c)<0 else w
        bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],dist=1e-6,plane_co=(*a,0),plane_no=(*w,0),clear_outer=True)
    bmesh.ops.dissolve_limit(bm,angle_limit=.002,verts=bm.verts,edges=bm.edges)
    for f in bm.faces:
        if f.normal.z*side<0: f.normal_flip()
    g=bmesh.new(); O={v:g.verts.new(v.co) for v in bm.verts}; I={v:g.verts.new(v.co-Vector((0,0,side*th))) for v in bm.verts}
    for f in bm.faces: q=g.faces.new([O[v] for v in f.verts]); q.material_index=0; q=g.faces.new([I[v] for v in reversed(f.verts)]); q.material_index=1
    for e in bm.edges:
        if e.is_boundary: a,b=e.verts; q=g.faces.new((O[a],O[b],I[b],I[a])); q.material_index=1
    bm.free(); return bobj('skin',g,[id,inner])
def put(group,o,sharp=1):
    """hands a finished solid to the kit"""
    me=o.data; bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.dissolve_degenerate(bm,dist=1e-5,edges=bm.edges); 
    for f in bm.faces: f.smooth=True
    bm.to_mesh(me); bm.free(); me.set_sharp_from_angle(angle=math.radians(sharp)); o.name=group; OBJ.setdefault(group,[]).append(o); return o
