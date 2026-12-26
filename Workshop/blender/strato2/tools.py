# Stratolifter 2, shape and helpers. 1 unit = 1 m. x: nose 0 to tail 104, y: span, z: up, ground 0.
import bpy,math,bmesh; from mathutils import Vector,Matrix; from bisect import bisect_right
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; sc.unit_settings.system='METRIC'
def curve(P):
    """smooth curve through points that never overshoots"""
    X=[p[0] for p in P]; Y=[p[1] for p in P]; n=len(P); d=[(Y[i+1]-Y[i])/(X[i+1]-X[i]) for i in range(n-1)]; m=[d[0]]+[0 if d[i-1]*d[i]<=0 else 2*d[i-1]*d[i]/(d[i-1]+d[i]) for i in range(1,n-1)]+[d[-1]]
    def f(x):
        if x<=X[0]: return Y[0]
        if x>=X[-1]: return Y[-1]
        i=bisect_right(X,x)-1; h=X[i+1]-X[i]; t=(x-X[i])/h; return Y[i]*(1+2*t)*(1-t)**2+h*m[i]*t*(1-t)**2+Y[i+1]*t*t*(3-2*t)+h*m[i+1]*t*t*(t-1)
    return f
# nose rounds off through a square-root start
top=curve([(0,5.02),(.15,5.35),(.6,5.75),(1.5,6.25),(3,6.95),(4.4,7.75),(6,8.75),(8,9.75),(11,10.8),(16,12.0),(24,12.9),(36,13.4),(56,13.4),(74,13.0),(88,12.2),(104,10.9)]); bot=curve([(0,4.78),(.15,4.5),(.6,4.2),(1.5,3.85),(3,3.5),(6,3.0),(10,2.5),(15,2.25),(20,2.2),(84,2.2),(88,3.1),(98,8.2),(104,10.0)])
wid=curve([(0,.12),(.15,.45),(.6,.95),(1.5,1.65),(3,2.6),(6,4.2),(10,6.0),(16,7.9),(24,9),(80,9.2),(92,8.6),(104,5.2)]); EX=.64
LE=[(0,24),(9.2,27),(15,43),(22,53),(50,82)]; TE=[(0,95),(9,95.5),(20,86),(50,90.5)]; TH=[(0,5.2),(9,5.0),(20,4.3),(34,2.7),(50,.8)]
def lin(T,x):
    for (a,p),(b,q) in zip(T,T[1:]):
        if x<=b: t=max(0,(x-a)/(b-a)); return p+(q-p)*t
    return T[-1][1]
le,te,th=curve(LE),curve(TE),curve(TH); wz=lambda y:8.5+abs(y)*.024
FANS=[(58,17.2),(72.5,28.8)]; FR=5.5
MATS={}
def mat(n,c,r=.6,metal=0,glow=0,lines=None):
    if n in MATS: return MATS[n]
    m=bpy.data.materials.new(n); m.use_nodes=True; nt=m.node_tree; b=next(q for q in nt.nodes if q.type=='BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=r; b.inputs['Metallic'].default_value=metal; m.diffuse_color=(*c,1)
    if glow: b.inputs['Emission Color'].default_value=(*c,1); b.inputs['Emission Strength'].default_value=glow
    if lines:
        # panel joints for the grey preview: thin dark lines on the frames (x) and stringers, broken up per panel
        co=nt.nodes.new('ShaderNodeTexCoord'); se=nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(co.outputs['Object'],se.inputs[0])
        def M(op,a,b_=None):
            k=nt.nodes.new('ShaderNodeMath'); k.operation=op
            for i,v in enumerate((a,b_)):
                if v is None: continue
                if isinstance(v,(int,float)): k.inputs[i].default_value=v
                else: nt.links.new(v,k.inputs[i])
            return k.outputs[0]
        def line(s,p,o,w): return M('LESS_THAN',M('PINGPONG',M('ADD',s,o),p/2),w)
        l=line(se.outputs[0],lines[0],0,.022); l=M('MAXIMUM',l,line(se.outputs[1],lines[1],lines[1]/2,.02)); vo=nt.nodes.new('ShaderNodeTexWhiteNoise'); fl=nt.nodes.new('ShaderNodeVectorMath'); fl.operation='SNAP'; fl.inputs[1].default_value=(lines[0],lines[1],50); of=nt.nodes.new('ShaderNodeVectorMath'); of.inputs[1].default_value=(500,500+lines[1]/2,500); nt.links.new(co.outputs['Object'],of.inputs[0]); nt.links.new(of.outputs[0],fl.inputs[0]); nt.links.new(fl.outputs[0],vo.inputs[0])
        v=M('ADD',M('MULTIPLY',vo.outputs[0],.09),.955); v=M('MULTIPLY',v,M('SUBTRACT',1,M('MULTIPLY',l,.55))); hs=nt.nodes.new('ShaderNodeHueSaturation'); hs.inputs['Color'].default_value=(*c,1); nt.links.new(v,hs.inputs['Value']); nt.links.new(hs.outputs[0],b.inputs['Base Color'])
    MATS[n]=m; return m
G=mat('hull grey',(.36,.38,.40),.55,lines=(4,2.6)); G2=mat('panel grey',(.29,.31,.33),.55); D=mat('dark',(.035,.04,.045),.6); S=mat('steel',(.5,.51,.52),.35,.8); BS=mat('bright steel',(.75,.76,.77),.2,.9); I=mat('inside',(.50,.52,.50),.7); I2=mat('inside dark',(.20,.22,.23),.7); R=mat('rubber',(.025,.025,.027),.85); F=mat('floor',(.17,.18,.19),.8); O=mat('yellow',(.75,.42,.03),.5); GL=mat('glass',(.03,.06,.09),.08); SC=mat('screen',(.05,.55,.40),.3,0,1.6); LA=mat('lamp',(1,.93,.78),.4,0,9); RED=mat('lamp red',(1,.04,.02),.4,0,6); GRN=mat('lamp green',(.04,1,.15),.4,0,6); SE=mat('seat',(.10,.13,.15),.85); BL=mat('blanket',(.12,.2,.28),.9); W=mat('white',(.75,.76,.76),.5)
COL={}
def coll(n):
    if n not in COL: COL[n]=bpy.data.collections.new(n); sc.collection.children.link(COL[n])
    return COL[n]
def done(bm,n,m,c,smooth=0,recalc=True):
    if recalc: bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
    me=bpy.data.meshes.new(n); bm.to_mesh(me); bm.free(); [me.materials.append(q) for q in (m if isinstance(m,(list,tuple)) else [m])]; o=bpy.data.objects.new(n,me); coll(c).objects.link(o)
    if smooth: [setattr(p,'use_smooth',True) for p in me.polygons]; me.set_sharp_from_angle(angle=math.radians(smooth))
    return o
def mesh(n,v,f,m,c,smooth=0): bm=bmesh.new(); V=[bm.verts.new(p) for p in v]; [bm.faces.new([V[i] for i in q]) for q in f]; return done(bm,n,m,c,smooth)
def rings(n,R_,m,c,smooth=30,close=True):
    k=len(R_[0]); v=[p for r in R_ for p in r]; f=[(j*k+i,j*k+(i+1)%k,(j+1)*k+(i+1)%k,(j+1)*k+i) for j in range(len(R_)-1) for i in range(k)]
    if close: f+=[tuple(range(k))[::-1],tuple((len(R_)-1)*k+i for i in range(k))]
    return mesh(n,v,f,m,c,smooth)
def box(n,x0,x1,y0,y1,z0,z1,m,c,bev=0,tf=None):
    bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1,matrix=Matrix.Translation(((x0+x1)/2,(y0+y1)/2,(z0+z1)/2))@Matrix.Diagonal((abs(x1-x0),abs(y1-y0),abs(z1-z0),1)))
    if bev: bmesh.ops.bevel(bm,geom=bm.edges[:],offset=bev,segments=2,profile=.5,affect='EDGES')
    if tf: bm.transform(tf)
    return done(bm,n,m,c,40 if bev else 0)
def rod(n,a,b,r,m,c,s=16,r2=None):
    a,b=Vector(a),Vector(b); bm=bmesh.new(); bmesh.ops.create_cone(bm,cap_ends=True,segments=s,radius1=r,radius2=r if r2 is None else r2,depth=(b-a).length); bm.transform(Matrix.Translation((a+b)/2)@(b-a).to_track_quat('Z','Y').to_matrix().to_4x4()); return done(bm,n,m,c,40)
def turn(n,P,at,ax,m,c,s=64,smooth=35):
    """P: (along, radius) outline turned round an axis"""
    q={'x':Matrix(((0,0,1),(1,0,0),(0,1,0))),'y':Matrix(((1,0,0),(0,0,1),(0,-1,0))),'z':Matrix.Identity(3)}[ax]; at=Vector(at); R_=[[at+q@Vector((r*math.cos(i*2*math.pi/s),r*math.sin(i*2*math.pi/s),h)) for i in range(s)] for h,r in P]; k=s; closed=P[0]==P[-1]
    if closed: R_=R_[:-1]
    v=[p for r in R_ for p in r]; L=len(R_); f=[(j*k+i,j*k+(i+1)%k,((j+1)%L)*k+(i+1)%k,((j+1)%L)*k+i) for j in range(L if closed else L-1) for i in range(k)]
    if not closed: f+=[tuple(range(k)),tuple((L-1)*k+i for i in range(k))]
    return mesh(n,v,f,m,c,smooth)
def join(objs,n):
    objs=[o for o in objs if o]; bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in objs]; bpy.context.view_layer.objects.active=objs[0]; bpy.ops.object.join(); objs[0].name=n; return objs[0]
def boo(o,c,op='DIFFERENCE',keep=False):
    m=o.modifiers.new('b','BOOLEAN'); m.object=c; m.operation=op; m.solver='EXACT'; m.material_mode='TRANSFER'; bpy.context.view_layer.objects.active=o; bpy.ops.object.modifier_apply(modifier='b')
    if not keep: bpy.data.objects.remove(c)
    return o
def dup(o,c): q=o.copy(); q.data=o.data.copy(); coll(c).objects.link(q); return q
def check(o):
    bm=bmesh.new(); bm.from_mesh(o.data); print('SOLID',o.name,'open edges',sum(not e.is_manifold for e in bm.edges),'faces',len(bm.faces),'volume %.0f'%bm.calc_volume(),flush=True); bm.free()
def smooth(o,a=28): [setattr(p,'use_smooth',True) for p in o.data.polygons]; o.data.set_sharp_from_angle(angle=math.radians(a))
sg=lambda q,e=EX:math.copysign(abs(q)**e,q)
def skinpt(x,a,off=0): t,b,w=top(x)+off,bot(x)-off,wid(x)+off; return Vector((x,w*sg(math.cos(a)),(t+b)/2+(t-b)/2*sg(math.sin(a))))
def angz(x,z,s): t,b=top(x),bot(x); q=max(-1,min(1,(z-(t+b)/2)/((t-b)/2))); a=math.asin(math.copysign(abs(q)**(1/EX),q)); return a if s>0 else math.pi-a
def half(x,z,gap=.35):
    t,b,w=top(x)-gap,bot(x)+gap,wid(x)-gap; q=(z-(t+b)/2)/((t-b)/2); return 0 if abs(q)>=1 or w<=0 else w*(1-abs(q)**(2/EX))**(EX/2)
def pane(n,x0,x1,edge,s,out,inn,m,c,nx=5,ny=5):
    """front windscreen half: the hull's top skin from the centre post out to the side pane's upper edge"""
    P=[]
    for off in(out,inn):
        g=[]
        for i in range(nx+1):
            x=x0+(x1-x0)*i/nx; z=edge(x); y1=half(x,z,0)-.09; r=[]
            for j in range(ny+1): y=.05+(y1-.05)*j/ny; t,b,w=top(x),bot(x),wid(x); zz=(t+b)/2+(t-b)/2*(1-(y/w)**(2/EX))**(EX/2); r.append(Vector((x-off*.45,s*y,zz+off*.9)))
            g.append(r)
        P.append(g)
    v=[p for a in P for r in a for p in r]; k=ny+1; N=(nx+1)*k; f=[]
    for i in range(nx):
        for j in range(ny): q=(i*k+j,i*k+j+1,(i+1)*k+j+1,(i+1)*k+j); f+=[q,tuple(N+t for t in q[::-1])]
    e=[i*k for i in range(nx+1)]+[nx*k+j for j in range(1,ny+1)]+[i*k+ny for i in range(nx-1,-1,-1)]+[j for j in range(ny-1,0,-1)]; f+=[(e[i],e[(i+1)%len(e)],N+e[(i+1)%len(e)],N+e[i]) for i in range(len(e))]; return mesh(n,v,f,m,c,25)
def patch(n,x0,x1,z0,z1,s,out,inn,m,c,nx=4,nz=4,slope=(0,0)):
    """a piece of the hull's own skin between two stations and two heights; heights can run up along x"""
    P=[]
    for off in(out,inn): P.append([[skinpt(x0+(x1-x0)*i/nx,angz(x0+(x1-x0)*i/nx,(z0+slope[0]*i/nx)+((z1+slope[1]*i/nx)-(z0+slope[0]*i/nx))*j/nz,s),off) for j in range(nz+1)] for i in range(nx+1)])
    v=[p for a in P for r in a for p in r]; k=nz+1; N=(nx+1)*k; f=[]
    for i in range(nx):
        for j in range(nz): q=(i*k+j,i*k+j+1,(i+1)*k+j+1,(i+1)*k+j); f+=[q,tuple(N+t for t in q[::-1])]
    e=[(i*k) for i in range(nx+1)]+[nx*k+j for j in range(1,nz+1)]+[i*k+nz for i in range(nx-1,-1,-1)]+[j for j in range(nz-1,0,-1)]; f+=[(e[i],e[(i+1)%len(e)],N+e[(i+1)%len(e)],N+e[i]) for i in range(len(e))]; return mesh(n,v,f,m,c,25)
def foil(t): return 2.6*(.2969*math.sqrt(t)-.126*t-.3516*t*t+.2843*t**3-.1036*t**4)*1.92   # half thickness, 1 at its thickest
