from kit import *
def prism(g,pts,n,t,id,inset=.0,sink=.015):
    n=Vector(n).normalized(); P=[Vector(p) for p in pts]; c=sum(P,Vector())/len(P); bm=bmesh.new(); m=len(P); a=[bm.verts.new(p-n*sink) for p in P]; b=[bm.verts.new(p+n*(t-inset*.5)) for p in P]; d=[bm.verts.new(p+n*t+(c-p).normalized()*inset) for p in P]; bm.faces.new(d)
    for u,v in((a,b),(b,d)):
        for i in range(m): bm.faces.new([u[i],u[(i+1)%m],v[(i+1)%m],v[i]])
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); f=max(bm.faces,key=lambda f:(f.calc_center_median()-c).dot(n))
    if f.normal.dot(n)<0: bmesh.ops.reverse_faces(bm,faces=bm.faces)
    return add(g,bm,id,20)
def hexagon(R,a0=0): return [(R*math.cos(math.radians(60*k+a0)),R*math.sin(math.radians(60*k+a0))) for k in range(6)]
def hole(o,x,y,z0,z1,r,n=28,rim=None):
    """Cuts a round opening through the skin of one object and leaves the hole's side as a rim."""
    bpy.ops.mesh.primitive_cylinder_add(vertices=n,radius=r,depth=z1-z0,location=(x,y,(z0+z1)/2)); c=bpy.context.object; m=o.modifiers.new('h','BOOLEAN'); m.object=c; m.operation='DIFFERENCE'; m.solver='EXACT'
    bpy.context.view_layer.objects.active=o; bpy.ops.object.modifier_apply(modifier='h'); bpy.data.objects.remove(c)
    bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm,geom=[f for f in bm.faces if all(abs(v.co.z-z0)<1e-3 for v in f.verts)],context='FACES'); bm.to_mesh(o.data); bm.free()
def lid(g,r,id='paint2'):
    """Hatch lid, origin on its hinge at the back edge (y=0), lying forward."""
    cyl(g,(0,r+.03,.0),(0,r+.03,.045),r+.035,id,12,r2=r+.005); cyl(g,(0,r+.03,-.035),(0,r+.03,.0),r-.01,'dark',20); box(g,(0,.0,.02),(.26,.06,.05),'metal',.01); [cyl(g,(q*.07,r+.12,.04),(q*.07,r+.12,.085),.010,'metal',6) for q in(1,-1)]; cyl(g,(-.08,r+.12,.085),(.08,r+.12,.085),.010,'metal',6)
def well(g,x,y,z1,r,d):
    lathe(g,[(z1-d,0),(z1-d,r),(z1,r)],lambda f:'well',20,axis='Z',at=(x,y,0),flip=False)
def inward(o,c):
    bm=bmesh.new(); bm.from_mesh(o.data); bm.normal_update()
    if sum((Vector(c)-f.calc_center_median()).dot(f.normal)*f.calc_area() for f in bm.faces)<0: bmesh.ops.reverse_faces(bm,faces=bm.faces); bm.to_mesh(o.data)
    bm.free()
