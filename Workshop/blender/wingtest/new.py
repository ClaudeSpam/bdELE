"""New way: 1 whole skin as one function, 2 look at it in grey, 3 only then cut flaps out of that same skin, 4 panels follow the spars and ribs."""
import bpy,bmesh,math,numpy as np
from mathutils import Vector
C=lambda a,b,t:a+(b-a)*t
def smooth(xs,ys,x):
    """monotone cubic through a few stations: no kinks between them"""
    xs,ys=np.array(xs,float),np.array(ys,float); d=np.diff(ys)/np.diff(xs); m=np.r_[d[0],[0 if a*b<=0 else 2*a*b/(a+b) for a,b in zip(d,d[1:])],d[-1]]
    i=int(np.clip(np.searchsorted(xs,x)-1,0,len(d)-1)); h=xs[i+1]-xs[i]; t=(x-xs[i])/h
    return float((2*t**3-3*t*t+1)*ys[i]+(t**3-2*t*t+t)*h*m[i]+(-2*t**3+3*t*t)*ys[i+1]+(t**3-t*t)*h*m[i+1])
def naca(f): f=max(0,min(1,f)); return 5*(.2969*math.sqrt(f)-.1260*f-.3516*f*f+.2843*f**3-.1036*f**4)
def obj(name,bm,mat,sharp=38):
    bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]); me=bpy.data.meshes.new(name)
    for f in bm.faces: f.smooth=True
    bm.to_mesh(me); bm.free(); me.set_sharp_from_angle(angle=math.radians(sharp)); o=bpy.data.objects.new(name,me); me.materials.append(mat); bpy.context.scene.collection.objects.link(o); return o
def skin(name,rings,mat,caps=(1,1),closed=True,sharp=38):
    bm=bmesh.new(); R=[[bm.verts.new(p) for p in r] for r in rings]; n=len(R[0])
    for p,q in zip(R,R[1:]):
        for j in range(n if closed else n-1):
            f=[p[j],p[(j+1)%n],q[(j+1)%n],q[j]]
            if len({tuple(round(c,6) for c in v.co) for v in f})>2: bm.faces.new(f)
    if caps[0]: bm.faces.new(R[0])
    if caps[1]: bm.faces.new(R[-1])
    return obj(name,bm,mat,sharp)
# ------------------------------------------------ Stormhammer
SPAN=4.95; X0,Z0=1.45,.22
def plan(s):
    """leading and trailing edge; the tip curls back in a soft rake"""
    a=C(.62,-1.45,s/4.6); b=C(-1.95,-2.62,s/4.6); t=max(0,(s-4.25)/(SPAN-4.25)); return a-1.02*(1-math.sqrt(max(0,1-t**2.4)))*.92,b-.05*t*t
def P(s,f,side):
    a,b=plan(s); c=a-b; tc=smooth((0,1.2,3,4.6,SPAN),(.125,.115,.10,.085,.05),s); y=a-c*f; z=side*naca(f)*tc*c+.018*c*4*f*(1-f)*.55; tw=math.radians(-2.2*s/SPAN); q=a-c*.3
    return Vector((X0+s,q+(y-q)*math.cos(tw)-z*math.sin(tw),Z0+(y-q)*math.sin(tw)+z*math.cos(tw)+.02*s*.4))
def cos_(a,b,n): return [C(a,b,(1-math.cos(math.pi*i/n))/2) for i in range(n+1)]
def piece(name,s0,s1,f0,f1,mat,n,m=18,nose=0,cove=0):
    """part of the finished skin between two span and two chord stations. nose: rounded front edge of a flap; cove: hollow back edge it sits in"""
    R=[]
    for s in cos_(s0,s1,n) if s1>4.4 else [C(s0,s1,i/n) for i in range(n+1)]:
        fs=[C(f0,f1,(i/m)**1.9) for i in range(m+1)] if f0==0 else [C(f0,f1,i/m) for i in range(m+1)]; top=[P(s,f,1) for f in fs]; bot=[P(s,f,-1) for f in fs]
        r=list(top)
        if cove or f1<1: a,b=top[-1],bot[-1]; h=(a-b).length; r+=[a.lerp(b,k/6)+Vector((0,cove*h*math.sin(math.pi*k/6),0)) for k in range(1,6)]
        r+=bot[::-1]
        if nose: a,b=bot[0],top[0]; h=(a-b).length; r+=[a.lerp(b,k/8)+Vector((0,nose*h*math.sin(math.pi*k/8),0)) for k in range(1,8)]
        R.append(r)
    return skin(name,R,mat)
def storm(M):
    g=.007
    piece('main_in',0,.62,0,1,M['skin'],3); piece('main',.62,4.02,.115,.735,M['skin'],16,cove=.42); piece('main_nose',.62,4.02,.0,.004,M['skin'],2) if 0 else None
    piece('main_out',4.02,SPAN,0,1,M['skin'],16,m=22)
    for i,(a,b) in enumerate(((.62,1.72),(1.72,2.87),(2.87,4.02))): piece(f'slat{i}',a+g,b-g,0,.110,M['lead'],6,m=10,cove=.12)
    for i,(a,b) in enumerate(((.62,2.32),(2.32,4.02))): piece(f'flap{i}',a+g,b-g,.752,1,M['skin'],8,m=8,nose=.45)
    # hinge fairings: slim drops hanging from the skin
    for s in (.95,2.05,3.1,3.8):
        R=[]
        for i in range(15):
            t=i/14; f=C(.50,1.0,t); r=.055*math.sin(math.pi*min(1,t**.7))**.75+.001; p=P(s,min(f,.995),-1); a,b=plan(s); y=a-(a-b)*f; R.append([(p.x+r*.75*math.cos(q),y,p.z-.012+r*1.15*math.sin(q)) for q in [2*math.pi*k/14 for k in range(14)]])
        skin('fair',R,M['skin'])
    # wingtip light: a piece of the tip itself
    # shoulder: the body side flows out into the glove in one skin
    R=[]; ys=[C(2.9,-2.9,i/44) for i in range(45)]
    for y in ys:
        e=smooth((-3.2,-2.5,-1.6,-.4,.75,1.7,2.7,3.6),(1.34,1.52,1.93,2.10,1.98,1.70,1.42,1.33),y); h=smooth((-3.2,-2.2,-.6,.8,2.2,3.6),(.06,.19,.262,.245,.12,.035),y); top=smooth((-3.2,0,3.6),(.50,.56,.60),y); r=[]
        for i in range(17): t=i/16; r.append((C(.95,e-.03,t**.85),y,Z0+h*.80+(top-Z0-h*.80)*(1-t)**2.6-(.012*t)))
        r+=[(e-.03+.045*math.sin(q),y,Z0+h*.80*math.cos(q)-.0) for q in [math.pi*k/10 for k in range(1,10)]]
        for i in range(17): t=1-i/16; r.append((C(.95,e-.03,t**.85),y,Z0-h*.80-(Z0-h*.80+.46)*(1-t)**2.2))
        R.append(r)
    skin('glove',R,M['skin'],caps=(0,0),closed=False,sharp=60)
    px,py=1.72,-.35
    for r,z,m in((.17,.004,'panel'),(.045,.012,'metal')):
        bm=bmesh.new(); bmesh.ops.create_cone(bm,cap_ends=True,segments=36,radius1=r,radius2=r*.97,depth=.02); bm.transform(__import__('mathutils').Matrix.Translation((px,py,Z0+.212+z))); obj('pivot',bm,M[m])
# ------------------------------------------------ faceted wing
def plane_z(a,b,c,x,y): n=(b-a).cross(c-a); return a.z-(n.x*(x-a.x)+n.y*(y-a.y))/n.z
def facet_pts(k=1.0):
    V=Vector; A0,A1=V((0,3.0,0)),V((3.9,-3.05,0)); D0,D1=V((0,-2.05,0)),V((4.12,-4.75,0)); B0=V((0,1.15,.40*k)); B1=V((3.72,-3.28,0)); B1.z=plane_z(A0,A1,B0,B1.x,B1.y)
    def end(z): c0=V((0,-1.0,z)); c1=V((3.83,-4.17,0)); c1.z=plane_z(B0,B1,c0,c1.x,c1.y); return c0,c1,plane_z(c0,c1,D0,D1.x,D1.y)
    lo,hi=.02,.6
    for _ in range(50):
        m=(lo+hi)/2; lo,hi=(m,hi) if (end(m)[2]>0)==(end(lo)[2]>0) else (lo,m)
    C0,C1,z=end(m); return A0,A1,B0,B1,C0,C1,D0,D1
def cutter(poly,grow=0):
    c=sum((Vector(p) for p in poly),Vector((0,0)))/len(poly); bm=bmesh.new(); q=[]
    n=len(poly)
    for i in range(n):
        a,b,d=(Vector(poly[(i+j)%n]) for j in(-1,0,1)); u,v=(b-a).normalized(),(d-b).normalized(); w=(Vector((-u.y,u.x))+Vector((-v.y,v.x)));
        if w.dot(c-b)>0: w=-w
        q.append(b+w/max(.3,w.length_squared/2)*grow)
    lo=[bm.verts.new((*p,-1)) for p in q]; hi=[bm.verts.new((*p,1)) for p in q]; bm.faces.new(lo[::-1]); bm.faces.new(hi); [bm.faces.new((lo[i],lo[(i+1)%n],hi[(i+1)%n],hi[i])) for i in range(n)]; bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]); me=bpy.data.meshes.new('cut'); bm.to_mesh(me); bm.free(); o=bpy.data.objects.new('cut',me); bpy.context.scene.collection.objects.link(o); return o
def boolean(o,c,op):
    m=o.modifiers.new('b','BOOLEAN'); m.object=c; m.operation=op; m.solver='EXACT'; bpy.context.view_layer.objects.active=o; bpy.ops.object.modifier_apply(modifier='b'); bpy.data.objects.remove(c)
def faceted(M):
    A0,A1,B0,B1,C0,C1,D0,D1=facet_pts(); V=Vector; N,E,F_,G=V((-1.35,4.7,.02)),V((-1.35,1.75,1.25)),V((-1.35,-.75,1.12)),V((-1.35,-2.75,.05)); low=lambda p,k=.55:V((p.x,p.y,-p.z*k))
    T=[(A0,A1,B1,B0),(B0,B1,C1,C0),(C0,C1,D1,D0),(A1,D1,C1,B1),(N,A0,E),(A0,B0,E),(B0,F_,E),(B0,C0,F_),(C0,G,F_),(C0,D0,G)]; bm=bmesh.new(); vs={}
    def v(p): k=tuple(round(c,5) for c in p); vs[k]=vs.get(k) or bm.verts.new(p); return vs[k]
    for f in T: bm.faces.new([v(p) for p in f]); bm.faces.new([v(low(p) if p.z>1e-4 else V(p)) if 1 else 0 for p in f][::-1]) if any(p.z>1e-4 for p in f) else None
    bm.faces.new([v(p) for p in(N,E,F_,G,low(G),low(F_),low(E),low(N))]); o=obj('wing',bm,M['skin'],1)
    te=lambda t,b=0:(C(D0.x,D1.x,t),C(D0.y,D1.y,t)); hin=lambda t:(C(D0.x,D1.x,t),C(D0.y,D1.y,t)+C(.72,.50,t))
    polys=[]
    for a,b in((.06,.47),(.50,.90)): p,q,r,s=te(a),te(b),hin(b),hin(a); polys.append([(p[0],p[1]-.6),(q[0],q[1]-.6),q,r,s,p])
    for i,p in enumerate(polys):
        e=o.copy(); e.data=o.data.copy(); e.name=f'elevon{i}'; bpy.context.scene.collection.objects.link(e); boolean(e,cutter(p),'INTERSECT'); e.data.materials.clear(); e.data.materials.append(M['skin'])
    for p in polys: boolean(o,cutter(p,.014),'DIFFERENCE')
    for q in [x for x in bpy.data.objects if x.name[:4]=='wing' or x.name[:6]=='elevon']:
        for f in q.data.polygons: f.use_smooth=False
        m=q.modifiers.new('bev','BEVEL'); m.width=.009; m.segments=1; m.limit_method='ANGLE'; m.angle_limit=math.radians(2.5); m.harden_normals=False
