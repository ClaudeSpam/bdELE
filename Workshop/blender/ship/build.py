"""Shared building tools for the ship: leaning walls with real door and window holes, floors with stair holes, colliders to match."""
import sys,os,json; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from kit import *; from lines import *
start(); COL={}                                                                    # group -> list of convex point clouds
lin=lambda a,b,n:[float(q) for q in np.linspace(a,b,n)]
def col(g,name,pts,layer=0): COL.setdefault(g,[]).append((name,[tuple(round(float(a),3) for a in p) for p in pts],layer))
def bxc(g,name,x0,x1,y0,y1,z0,z1): col(g,name,[(x,y,z) for x in(x0,x1) for y in(y0,y1) for z in(z0,z1)])
def grid(g,P,id,flip=False,skip=None,sharp=35):
    bm=bmesh.new(); V=[[bm.verts.new(p) for p in r] for r in P]
    for i in range(len(V)-1):
        for j in range(len(V[0])-1):
            if skip and skip(i,j): continue
            f=[V[i][j],V[i][j+1],V[i+1][j+1],V[i+1][j]]; k=[]
            for v in f:
                if all((v.co-w.co).length>1e-4 for w in k): k.append(v)
            if len(k)>2: bm.faces.new(k[::-1] if flip else k)
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS'); return add(g,bm,id,sharp)
def inset(poly,t):
    """Moves every edge of a counter-clockwise (seen from above) outline inwards by t (number or one per edge)."""
    n=len(poly); L=[]
    for i in range(n):
        (x0,y0),(x1,y1)=poly[i],poly[(i+1)%n]; d=math.hypot(x1-x0,y1-y0); nx,ny=-(y1-y0)/d,(x1-x0)/d; k=t[i] if hasattr(t,'__len__') else t; L.append((nx,ny,nx*x0+ny*y0+k))
    out=[]
    for i in range(n):
        a,b,c=L[i-1]; d,e,f=L[i]; D=a*e-b*d; out.append(((c*e-b*f)/D,(a*f-c*d)/D))
    return out
def walls(g,poly,z0,z1,lean=TUMB,t=.14,holes={},out='skin',inn='panel',split=1.6,top=True):
    """Storey with leaning walls. poly: outline at z0. holes: edge -> [(u0,u1,v0,v1,kind)], metres along the edge from its start and up from z0. Returns the outline at z1."""
    h=z1-z0; lean=lean if hasattr(lean,'__len__') else [lean]*len(poly); P1=inset(poly,[a*h for a in lean]); I0,I1=inset(poly,t),inset(P1,t); n=len(poly)
    for e in range(n):
        a,b=poly[e],poly[(e+1)%n]; L=math.hypot(b[0]-a[0],b[1]-a[1]); hs=holes.get(e,[]); us=sorted({0,1,*[q/L for w in hs for q in w[:2]]}); vs=sorted({0,1,*[q/h for w in hs for q in w[2:4]]})
        while any(q-p>split/L for p,q in zip(us,us[1:])): us=sorted({*us,*[(p+q)/2 for p,q in zip(us,us[1:]) if q-p>split/L]})
        def pt(B,T,u,v): i,j=B[e],B[(e+1)%n]; k,l=T[e],T[(e+1)%n]; p=[i[c]+(j[c]-i[c])*u for c in(0,1)]; q=[k[c]+(l[c]-k[c])*u for c in(0,1)]; return (p[0]+(q[0]-p[0])*v,p[1]+(q[1]-p[1])*v,z0+h*v)
        ho=lambda u,v:any(w[0]/L-1e-6<u<w[1]/L+1e-6 and w[2]/h-1e-6<v<w[3]/h+1e-6 for w in hs); sk=lambda i,j:ho((us[j]+us[j+1])/2,(vs[i]+vs[i+1])/2)
        o=lambda u,v:pt(poly,P1,u,v); q=lambda u,v:pt(I0,I1,u,v)
        if out: grid(g,[[o(u,v) for u in us] for v in vs],out,skip=sk)
        if inn: grid(g,[[q(u,v) for u in us] for v in vs],inn,flip=True,skip=sk)
        for w in hs:
            c=[(w[0]/L,w[2]/h),(w[1]/L,w[2]/h),(w[1]/L,w[3]/h),(w[0]/L,w[3]/h),(w[0]/L,w[2]/h)]; grid(g,[[o(*k) for k in c],[q(*k) for k in c]],'dark')
            if w[4]=='win':                                                            # glass set back in the frame, seen from both sides
                m=lambda k,d:tuple(o(*k)[i]+(q(*k)[i]-o(*k)[i])*d for i in range(3)); grid(g+'Glass',[[m(c[0],.3),m(c[1],.3)],[m(c[3],.3),m(c[2],.3)]],'glass'); grid(g+'Glass',[[m(c[0],.36),m(c[1],.36)],[m(c[3],.36),m(c[2],.36)]],'glass',flip=True)
        # colliders: one block per solid patch; windows count as solid, doors do not
        dr=[w for w in hs if w[4]!='win']; U=sorted({0,1,*[k/L for w in dr for k in w[:2]]})
        for p,r in zip(U,U[1:]):
            d=[w for w in dr if w[0]/L-1e-6<(p+r)/2<w[1]/L+1e-6]; V=[(0,1)] if not d else [(d[0][3]/h,1)]+([(0,d[0][2]/h)] if d[0][2]>.05 else [])
            for v0,v1 in V:
                if v1-v0>.01: col(g,'wall',[f(u,v) for f in(o,q) for u in(p,r) for v in(v0,v1)])
    return P1
def clip(poly,axis,at,keep):
    """Part of a flat outline on one side of a line; keep=1 the larger side."""
    out=[]; n=len(poly); s=lambda p:(p[axis]-at)*keep
    for i in range(n):
        a,b=poly[i],poly[(i+1)%n]
        if s(a)>=0: out.append(a)
        if (s(a)>0)!=(s(b)>0) and s(a)!=s(b): k=s(a)/(s(a)-s(b)); out.append((a[0]+(b[0]-a[0])*k,a[1]+(b[1]-a[1])*k))
    return out
def slab(g,poly,z,th,hole=None,top='deck',bot='panel',cell=2.4,colid=True,edge=None):
    """Floor: top face at z, th thick, with an optional rectangular hole (x0,x1,y0,y1). Its collider is cut the same way."""
    R=[poly]
    if hole: x0,x1,y0,y1=hole; R=[clip(poly,1,y0,-1),clip(poly,1,y1,1)]; m=clip(clip(poly,1,y0,1),1,y1,-1); R+=[clip(m,0,x0,-1),clip(m,0,x1,1)]
    for r in R:
        if len(r)<3 or abs(sum(a[0]*b[1]-b[0]*a[1] for a,b in zip(r,r[1:]+r[:1])))<.02: continue
        if colid: col(g,'deck',[(x,y,q) for x,y in r for q in(z,z-th)])
        for id,q,f in((top,z,False),(bot,z-th,True)):
            if not id: continue
            ys=[p[1] for p in r]; xs=[p[0] for p in r]; n=max(1,round((max(ys)-min(ys))/cell)); k=max(1,round((max(xs)-min(xs))/cell)); bm=bmesh.new(); Y=lin(min(ys),max(ys),n+1); X=lin(min(xs),max(xs),k+1)
            for a,b in zip(Y,Y[1:]):
                for c,d in zip(X,X[1:]):
                    s=clip(clip(clip(clip(r,1,a,1),1,b,-1),0,c,1),0,d,-1); s=[p for i,p in enumerate(s) if math.hypot(p[0]-s[i-1][0],p[1]-s[i-1][1])>1e-4]
                    if len(s)>2: v=[bm.verts.new((*p,q)) for p in s]; bm.faces.new(v[::-1] if f else v)
            bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-4); add(g,bm,id)
    if hole: e=[(x0,y0),(x1,y0),(x1,y1),(x0,y1),(x0,y0)]; grid(g,[[(*p,z) for p in e],[(*p,z-th) for p in e]],'orange')
def stairs(g,x0,x1,ya,za,yb,zb,n=11):
    """Flight from (ya,za) up to (yb,zb); kerbals walk on a smooth hidden slope."""
    s=1 if yb>ya else -1; run=(yb-ya)/n; rise=(zb-za)/n; xm=(x0+x1)/2
    for i in range(n): box(g,(xm,ya+(i+.5)*run,za+(i+1)*rise-.02),(x1-x0-.06,abs(run)+.04,.04),lambda f:'tread' if f.normal.z>.9 else 'dark')
    L=math.hypot(yb-ya,zb-za); a=math.degrees(math.atan2(zb-za,yb-ya)) if s>0 else -math.degrees(math.atan2(zb-za,ya-yb))
    for x in(x0+.02,x1-.02):
        box(g,(x,(ya+yb)/2,(za+zb)/2-.06),(.04,L,.24),'panel',.006,rot=('X',a)); cyl(g,(x,ya,za+.75),(x,yb,zb+.75),.018,'orange',8); [cyl(g,(x,ya+(yb-ya)*k,za+(zb-za)*k),(x,ya+(yb-ya)*k,za+(zb-za)*k+.75),.014,'metal',8) for k in(.05,.35,.65,.95)]
    col(g,'stairs',[(x,ya-s*.18,za-.02) for x in(x0,x1)]+[(x,yb,zb) for x in(x0,x1)]+[(x,yb,zb-.25) for x in(x0,x1)]+[(x,ya+s*.2,za-.1) for x in(x0,x1)])
def rail(g,P,h=.78,gap=1.5,solid=True):
    """Guard rail along a line of points on a deck: posts, three wires, and a thin wall kerbals cannot fall through."""
    for a,b in zip(P,P[1:]):
        L=math.dist(a,b); n=max(1,round(L/gap)); at=lambda k,z:(a[0]+(b[0]-a[0])*k,a[1]+(b[1]-a[1])*k,a[2]+(b[2]-a[2])*k+z)
        for i in range(n+1): cyl(g,at(i/n,0),at(i/n,h),.018,'white',6)
        for z in(h,h*.66,h*.33): cyl(g,at(0,z),at(1,z),.010 if z<h else .016,'white',5)
        if solid and L>.05:
            nx,ny=-(b[1]-a[1])/L*.02,(b[0]-a[0])/L*.02; col(g,'rail',[(p[0]+s*nx,p[1]+s*ny,p[2]+z) for p in(a,b) for s in(1,-1) for z in(0,h)])
