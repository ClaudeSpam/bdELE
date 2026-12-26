# pilot helmet with visor and oxygen mask, survival vest, crew cap with headset, crew vest. Fitted to the game's slim-suit kerbal.
import sys,json; sys.path[:0]=['D:/KSP_Dev/blender','D:/KSP_Dev/blender/uniforms']; from kit import *; import kit; from load import load; from mathutils.bvhtree import BVHTree
W=sys.argv[sys.argv.index('--')+1]; start(); d,o=load('kerbalEVASlimSuit'); B=o['model01/body01'].data; T=BVHTree.FromPolygons([v.co for v in B.vertices],[tuple(p.vertices) for p in B.polygons])
[bpy.data.objects.remove(x) for x in list(bpy.data.objects)]
S=math.sin; C=math.cos; R=math.radians
def se(a,hx,hf,hb,n=2.6):
    """squarish oval round the head; a=0 is forward, positive to the right"""
    x,y=S(a),C(a); h=hf if y>0 else hb; r=(abs(x/hx)**n+abs(y/h)**n)**(-1/n); return r*x,r*y
def tube(g,pts,r,id,n=8,rad=None):
    pts=[Vector(p) for p in pts]; rings=[]; up=Vector((.3,.2,1)).normalized()
    for i,p in enumerate(pts):
        t=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized(); u=(up-t*up.dot(t)).normalized(); up=u; w=t.cross(u); q=rad(i) if rad else r; rings.append([p+u*q*C(2*math.pi*k/n)+w*q*S(2*math.pi*k/n) for k in range(n)])
    loft(g,rings,id,cap0=True,cap1=True)
def bez(p,n): 
    p=[Vector(q) for q in p]
    def at(t): 
        q=p[:]
        while len(q)>1: q=[a.lerp(b,t) for a,b in zip(q,q[1:])]
        return q[0]
    return [at(i/n) for i in range(n+1)]
YC=-.022
def dome(z,z0,z1,p=2.5): return 1 if z<=z0 else max(0,1-((z-z0)/(z1-z0))**p)**(1/p)
def sm(t): t=min(1,max(0,t)); return t*t*(3-2*t)
if W=='pilot':
    HX,HF,HB,Z0,Z1=.178,.162,.172,.415,.628
    rim=lambda a:.408-(.408-.185)*sm((abs(math.degrees(a))-52)/34)-.02*sm((abs(math.degrees(a))-120)/40)
    pt=lambda a,z,k=1:(lambda f,q:(q[0]*f*k,q[1]*f*k+YC,z))(dome(z,Z0,Z1),se(a,HX,HF,HB))
    N=48; A=[math.pi*2*i/N-math.pi for i in range(N)]; K=[0,.08,.2,.34,.5,.62,.74,.83,.9,.95,.985,1]
    def shell(k,id,flip): loft('Shell',[[(lambda z:pt(a,z,k) if k==1 else pt(a,z*1-(.008 if z>.6 else 0),k))(rim(a)+(Z1-rim(a)-.0004)*t) for a in A] for t in K],id,flip=not flip,sharp=50)
    shell(1,'shell',False); shell(.955,'liner',True)
    tube('Shell',[pt(a,rim(a),.98) for a in A]+[pt(A[0],rim(A[0]),.98)],.0085,'rubber')
    for s in(1,-1): cyl('Shell',(s*.172,-.025,.285),(s*.197,-.025,.285),.047,'dark',20,.040); cyl('Shell',(s*.197,-.025,.285),(s*.202,-.025,.285),.024,'metal',16)
    AV=[R(-76+152*i/22) for i in range(23)]
    vis=lambda a,z,k:pt(a,z,k)
    zv=[.392,.412,.434,.456,.474,.486]; loft('Shell',[[vis(a,z+.012*C(a),1.055+(.0 if 0<i<5 else -.035)) for a in AV] for i,z in enumerate(zv)],'cover',closed=False,flip=True)
    cyl('Shell',(0,.140,.450),(0,.168,.452),.014,'metal',12)
    for s in(1,-1): box('Shell',(s*.185,.018,.415),(.018,.05,.03),'metal',.004)
    lo=lambda a:.262-.03*sm((abs(math.degrees(a))-22)/45); loft('Lens',[[vis(a,lo(a)+(.412-lo(a))*t,1.035) for a in AV] for t in(0,.25,.5,.75,1)],'lens',closed=False,flip=True)
    tube('Shell',[vis(a,lo(a),1.035) for a in AV],.0045,'rubber',6)
    def ring(hw,zb,zt,y,k=28,n=2.6,cz=0):
        out=[]
        for i in range(k): a=2*math.pi*i/k; x,z=C(a),S(a); r=(abs(x)**n+abs(z)**n)**(-1/n); zz=(zb+zt)/2+r*z*(zt-zb)/2; w=hw*(1-.22*max(0,z*r)); out.append((r*x*w,y-(.9*(abs(r*x*w))**2/.12 if y<.17 else 0),zz))
        return out
    loft('Mask',[ring(.118,.105,.262,.112),ring(.124,.10,.262,.128),ring(.112,.106,.258,.150),ring(.085,.115,.247,.172),ring(.058,.122,.226,.190),ring(.046,.128,.216,.196)],lambda f:'rubber' if f.calc_center_median().y<.138 else 'mask',cap1=True,flip=True,sharp=55)
    cyl('Mask',(0,.19,.176),(0,.213,.176),.034,'dark',18,.030); cyl('Mask',(0,.213,.176),(0,.217,.176),.018,'metal',14)
    for s in(1,-1): cyl('Mask',(s*.060,.168,.158),(s*.071,.186,.155),.016,'dark',12); tube('Mask',bez([(s*.10,.128,.205),(s*.15,.11,.215),(s*.185,.05,.235)],6),.008,'strap',6); box('Mask',(s*.183,.045,.236),(.012,.036,.024),'metal',.003)
    H=bez([(0,.178,.128),(0,.205,.07),(-.05,.20,.035),(-.085,.15,.01),(-.088,.125,-.012)],30); tube('Hose',H,.013,'hose',10,lambda i:.0165 if i%2 else .0125)
def ray(a,z,off): # from inside the chest out to the suit
    v=Vector((S(a),C(a),0)); c=Vector((0,-.03,z)); h=T.ray_cast(c,v); r=h[3] if h[0] else .1; return r
def prof(zs,off,lim):
    out=[]
    for z in zs:
        r=[min(ray(R(-180+360*i/40),z,off),lim/max(.05,abs(S(R(-180+360*i/40))))) for i in range(40)]; r=[(r[i-1]+2*r[i]+r[(i+1)%40])/4 for i in range(40)]
        out.append([((q+off)*S(R(-180+360*i/40)),(q+off)*C(R(-180+360*i/40))-.03,z) for i,q in enumerate(r)])
    return out
if W in('pilot','crew'):
    G='Vest'; base='vest'; ZS=[-.088,-.070,-.045,-.02,.002,.020,.036] if W=='pilot' else [-.080,-.06,-.035,-.012,.008,.026,.040]
    P=prof(ZS,.012,.104); I=prof(ZS,.003,.100); loft(G,P,base,flip=True,sharp=60,skip=None); loft(G,[I[0],P[0]],base,flip=True); loft(G,[P[-1],I[-1]],base,flip=True)
    def spot(a,z,off=.012): r=min(ray(R(a),z,0),.104/max(.05,abs(S(R(a))))); return Vector(((r+off)*S(R(a)),(r+off)*C(R(a))-.03,z))
    def pocket(a,z,w,h,t,id,flap=None,bev=.004):
        p=spot(a,z); e=(spot(a+6,z)-spot(a-6,z)).normalized(); u=(spot(a,z+.012)-spot(a,z-.012)).normalized(); n=u.cross(e).normalized(); n=n if n.dot(Vector((S(R(a)),C(R(a)),0)))>0 else -n; e=u.cross(n)
        def bx(c,s,i,b): 
            bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); [setattr(v,'co',Vector(v.co[k]*s[k] for k in range(3))) for v in bm.verts]; bmesh.ops.bevel(bm,geom=bm.edges[:],offset=b,segments=1,affect='EDGES'); M=Matrix((e,n,u)).transposed()
            if M.determinant()<0: M=Matrix((-e,n,u)).transposed()
            add(G,bm,i,xf=Matrix.Translation(p+M@Vector(c))@M.to_4x4())
        bx((0,t/2-.002,0),(w,t,h),id,bev)
        if flap: bx((0,t/2,h/2-h*.16),(w*1.06,t*1.12,h*.34),flap,bev*.8)
    def strap(x,w,off,id,z0,k=18):
        """from the vest's front edge up over the shoulder to its back edge"""
        rows=[]; O=lambda e:Vector((x+e*w/2,-.03,.0))
        def hit(e,a): h=T.ray_cast(O(e),Vector((0,C(a),S(a)))); return h[3] if h[0] else .08
        f=[math.atan2(z0,.075),math.pi-math.atan2(z0,.075)]; an=[f[0]+(f[1]-f[0])*i/k for i in range(k+1)]
        rad=[min(.098,max(hit(-1,q),hit(1,q))) for q in an]
        for _ in range(3): rad=[rad[0]]+[(p+2*q+t)/4 for p,q,t in zip(rad,rad[1:],rad[2:])]+[rad[-1]]
        for i,q in enumerate(an): rows.append([O(e)+Vector((0,C(q),S(q)))*(rad[i]+off+j) for e,j in((-1,0),(1,0),(1,-.009),(-1,-.009))])
        loft(G,rows,id,cap0=True,cap1=True,sharp=50)
    for s in(1,-1): strap(s*.062,.040,.015,base,.022)
if W=='pilot':
    for s in(1,-1):                                             # life-preserver rolls down the chest, harness, pockets
        tube(G,[spot(s*a,z,.017) for a,z in((40,.050),(36,.034),(33,.012),(32,-.012),(33,-.034))],.019,'roll',10)
        pocket(s*66,-.004,.046,.040,.016,'pocket','flap'); pocket(s*42,-.062,.056,.034,.016,'pocket','flap'); pocket(s*92,-.055,.045,.038,.012,'pocket','flap')
    pocket(0,-.005,.026,.026,.012,'metal',None,.005); pocket(0,-.03,.022,.055,.007,'web'); pocket(14,-.066,.022,.026,.012,'orange'); pocket(20,-.004,.03,.010,.008,'web'); pocket(-20,-.004,.03,.010,.008,'web')
if W=='crew':
    CX,CF,CB,Z0,Z1=.160,.146,.160,.50,.596; low=lambda a:.440-.030*sm((abs(math.degrees(a))-40)/90)
    pt=lambda a,z,k=1:(lambda f,q:(q[0]*f*k,q[1]*f*k+YC,z))(dome(z,Z0,Z1,2.8),se(a,CX,CF,CB)); N=40; A=[math.pi*2*i/N-math.pi for i in range(N)]
    loft('Cap',[[pt(a,low(a)+(Z1-low(a)-.0004)*t) for a in A] for t in(0,.09,.16,.35,.55,.7,.8,.88,.94,.98,1)],lambda f:'band' if f.calc_center_median().z<low(math.atan2(f.calc_center_median().x,f.calc_center_median().y))+.028 else 'cap',flip=True,sharp=60)
    loft('Cap',[[pt(a,low(a),k) for a in A] for k in(.95,1)],'band',flip=True); cyl('Cap',(0,YC,.593),(0,YC,.602),.011,'band',10)
    AB=[R(-60+120*i/20) for i in range(21)]; q=lambda a,t,dz:(pt(a,low(a))[0]*(1-.10*t),pt(a,low(a))[1]+t*.098*max(0,C(a*1.49))**.6,low(a)+.010-.030*t-.35*abs(pt(a,.44)[0])**2*4*t+dz)
    up=[[q(a,t,0) for a in AB] for t in(0,.35,.7,1)]; dn=[[q(a,t,-.007) for a in AB] for t in(0,.35,.7,1)]; loft('Cap',up,'brim',closed=False,flip=True); loft('Cap',dn,'under',closed=False); loft('Cap',[up[-1],dn[-1]],'brim',closed=False,flip=True)
    arc=[(.180*C(R(a)),-.03,.36+.252*S(R(a))) for a in range(-4,185,8)]; loft('Set',[[ (x,-.045,z),(x,-.015,z),(x*.965,-.015,.36+(z-.36)*.965),(x*.965,-.045,.36+(z-.36)*.965)] for x,_,z in arc],'dark',cap0=True,cap1=True)
    for s in(1,-1): cyl('Set',(s*.140,-.03,.305),(s*.160,-.03,.305),.050,'pad',20,.054); cyl('Set',(s*.160,-.03,.305),(s*.190,-.03,.305),.052,'cup',20,.036); cyl('Set',(s*.190,-.03,.305),(s*.193,-.03,.305),.020,'metal',14)
    tube('Set',bez([(-.178,-.01,.285),(-.185,.09,.24),(-.15,.16,.185),(-.085,.158,.178)],14),.0055,'dark',7); tube('Set',[(-.10,.157,.178),(-.095,.158,.178),(-.07,.160,.178),(-.064,.160,.178)],.013,'foam',10,lambda i:(.008,.014,.014,.008)[i])
    for s in(1,-1): pocket(s*36,-.054,.046,.040,.017,'pocket','flap'); pocket(s*74,-.052,.046,.038,.015,'pocket','flap'); pocket(s*40,.014,.042,.028,.010,'pocket','flap')
    pocket(0,-.022,.007,.11,.005,'zip',None,.001); pocket(-58,.018,.022,.044,.017,'radio'); p=spot(-61,.04,.022); cyl('Vest',p,p+Vector((-.004,0,.055)),.0035,'radio',8)
    pocket(180,-.01,.09,.036,.004,'panel')
finish(W,1024,H if False else 'D:/KSP_Dev/blender/uniforms',samples=16,ao=.08,bevel=.0025,island=.003,away={'Vest':(0,0,-1),'Hose':(.6,0,0),'Mask':(1.2,0,0),'Lens':(1.8,0,0),'Set':(-.8,0,0)},scale={'Lens':.25,'Shell':1,'Mask':1.2,'Cap':1,'Vest':1.25})
