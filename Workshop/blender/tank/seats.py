from kit import *; from util import *; from shape import *; import mathutils
"""One crew station, built round a seat point p (x,y,z = top of the cushion), facing +y. Buttons and screen sit in front."""
def shell(g,rings,id,c,closed=True):
    o=loft(g,rings,id,closed=closed); inward(o,c); return o
def rect_ring(x0,x1,y0,y1,z,cx,cy,n): 
    out=[]
    for k in range(n):
        a=2*math.pi*k/n; d=(math.cos(a),math.sin(a)); t=min(((x1-cx) if d[0]>0 else (x0-cx))/d[0] if abs(d[0])>1e-6 else 1e9,((y1-cy) if d[1]>0 else (y0-cy))/d[1] if abs(d[1])>1e-6 else 1e9); out.append((cx+d[0]*t,cy+d[1]*t,z(cx+d[0]*t,cy+d[1]*t) if callable(z) else z))
    return out
def corner_fill(g,x0,x1,y0,y1,z,cx,cy,n,id,want):
    """Sheet with a round hole: rays to the edge miss the corners, so add them as extra points."""
    ang=sorted(set([2*math.pi*k/n for k in range(n)]+[math.atan2(y-cy,x-cx)%(2*math.pi) for x in(x0,x1) for y in(y0,y1)])); bm=bmesh.new(); A=[];B=[]
    for a in ang:
        d=(math.cos(a),math.sin(a)); t=min(((x1-cx) if d[0]>0 else (x0-cx))/d[0] if abs(d[0])>1e-6 else 1e9,((y1-cy) if d[1]>0 else (y0-cy))/d[1] if abs(d[1])>1e-6 else 1e9); p=(cx+d[0]*t,cy+d[1]*t); q=(cx+d[0]*want[3],cy+d[1]*want[3]); zf=z if callable(z) else (lambda x,y:z); A.append(bm.verts.new((*q,zf(*q)))); B.append(bm.verts.new((*p,zf(*p))))
    for i in range(len(ang)):
        j=(i+1)%len(ang); f=bm.faces.new([A[i],B[i],B[j],A[j]]); f.normal_update()
        if f.normal.dot(Vector(want[:3]))<0: f.normal_flip()
    return add(g,bm,id)
def quad(g,pts,id,want):
    bm=bmesh.new(); f=bm.faces.new([bm.verts.new(p) for p in pts]); bm.normal_update()
    if f.normal.dot(Vector(want))<0: bmesh.ops.reverse_faces(bm,faces=[f])
    add(g,bm,id)
def seat(g,p,post):
    x,y,z=p; box(g,(x,y+.02,z-.045),(.36,.36,.09),'seat',.03); [box(g,(x+q*.185,y,z-.035),(.04,.34,.09),'orange',.015) for q in(1,-1)]
    box(g,(x,y-.19,z+.22),(.34,.08,.50),'seat',.03,rot=('X',8)); [box(g,(x+q*.18,y-.19,z+.20),(.035,.09,.46),'orange',.015,rot=('X',8)) for q in(1,-1)]
    cyl(g,(x,y,z-post),(x,y,z-.09),.045,'metal',12); box(g,(x,y-.02,z-.11),(.24,.24,.04),'black',.01)
def desk(T,p,hw,names,place,back=.40,off=0):
    """Console in front of a seat. Returns nothing; screens go at p+(0,.505,.375) tilted like the slope."""
    x,y,z=p; o=lambda a,b:(y+a,z+b); pr=[(back,.09),(.34,.11),(.30,.15),(.32,.19),(.47,.225),(.54,.53),(.60,.57),(max(back,.62),.57)] if back>.60 else [(.60,.09),(.34,.11),(.30,.15),(.32,.19),(.47,.225),(.54,.53),(.58,.56),(.60,.56)]
    loft(T,[[(x+s*hw+off,*o(a,b)) for a,b in pr] for s in(-1,1)],'dash',cap0=True,cap1=True,sharp=25)
    loft(T,[[(x+s*(hw-.01)+off,*o(a,b)) for a,b in((.302,.138),(.288,.15),(.298,.172),(.312,.165))] for s in(-1,1)],'orange',cap0=True,cap1=True)
    [cyl(T,(x+s*(hw-.045)+off,*o(.35,.18)),(x+s*(hw-.045)+off,*o(.33,.31)),.016,'black',10) for s in(1,-1)]
    u=Vector((1,0,0)); v=Vector((0,.15,.035)).normalized(); n=u.cross(v); M=Matrix((u,v,n)).transposed().to_4x4()
    for i,k in enumerate(names):
        c=Vector((x+off,*o(.395,.2075)))+u*((i%4-1.5)*.105)+v*(.036-.070*(i//4))+n*.004; g='btn_'+k; box(g,(0,0,0),(.090,.052,.018),'button',.006); place[g]=[tuple(c),[*M.to_quaternion()]]
    return u,v
def finishplace(place):
    for g,(c,q) in place.items():
        for ob in OBJ[g]: ob.data.transform(Matrix.Translation(c)@mathutils.Quaternion(q).to_matrix().to_4x4())
def inlid(g,r): cyl(g,(0,r+.03,-.01),(0,r+.03,.012),r-.004,'shutter',24); box(g,(0,r+.03,-.02),(.24,.03,.03),'orange',.008); box(g,(0,.03,0),(.16,.06,.03),'metal',.008)
