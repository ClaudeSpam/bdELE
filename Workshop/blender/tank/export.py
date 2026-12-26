import sys,os; H=os.path.dirname(os.path.abspath(__file__)); TR=H+'/../truck'; sys.path[:0]=[H,H+'/..',TR]
src=open(TR+'/export.py').read(); src=src[:src.index('# ---------------- truck body')].replace("dim=json.load(open(H+'/dims.json')); cab=json.load(open(H+'/cabin.json'))","").replace("sys.path.insert(0,H+'/..'); ","").replace("tx=='Cabin'","tx in('TankDriver','TankBasket')"); exec(src); from shape import *
WHAT=sys.argv[sys.argv.index('--')+2]; op=lambda n:bpy.ops.wm.open_mainfile(filepath=f'{H}/{n}.blend')
def rel(p,s=1): return lambda v:(s*(v[0]-p[0]),v[2]-p[2],s*(v[1]-p[1]))        # upright frame: x right, y up, z forward, round p
def frame(m,name,p,f,yaw=0,layer=0):
    """Node at Blender point p of space f whose own axes are x right, y up, z forward."""
    z=f((0,0,0)); d=lambda v:tuple(a-b for a,b in zip(f(v),z)); s=-1 if yaw else 1; m.node(name,f(p),look(d((0,s,0)),d((0,0,1))),layer=layer)
def put(m,name,mesh,p,f,mat=0,yaw=0,layer=0): frame(m,name,p,f,yaw,layer); m.n+=m.mesh(M(mesh),UP,mat); m.end()     # mesh drawn round its own origin
def trig(m,name,c,size,f,rot,tag):
    m.node(name,f(c),rot,tag,21); m.I(28); m.B(1); m.F(*size); m.F(0,0,0); m.end()
def capx(m,name,c,r,h,ax,f): m.node(name); m.I(27); m.B(0); m.F(r,h); m.I(ax); m.F(*f(c)); m.end()
def convex(m,name,pts,f):
    import bmesh
    bm=bmesh.new(); [bm.verts.new(p) for p in pts]; bmesh.ops.convex_hull(bm,input=bm.verts); bmesh.ops.triangulate(bm,faces=bm.faces); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.verts.index_update(); col(m,name,bm,f,1,0); bm.free()
mir=lambda P:[(s*x,y,z) for x,y,z in P for s in(1,-1)]
if WHAT=='hull':
    op('hull'); f=PART((0,0,OZ)); m=begin('TankHull')
    for g,i in(('Hull',0),('LampF',1),('LampR',2)): m.node(g); m.n+=m.mesh(M(g),f,i); m.end()
    m.node('wellD'); m.n+=m.mesh(M('wellD'),f); m.end(); put(m,'lidD','lidD',(DX,DY-HR-.03,1.32),f)
    for s,n in((-1,'L'),(1,'R')):
        for k,y in enumerate(WY): put(m,f'road{n}{k}','road',(s*TX,y,HUB),f,yaw=s<0)
        put(m,'sprocket'+n,'sprocket',(s*TX,SPR[0],SPR[1]),f,yaw=s<0); put(m,'idler'+n,'idler',(s*TX,IDL[0],IDL[1]),f,yaw=s<0)
    m.node('link'); m.n+=m.mesh(M('link'),UP); m.end()
    convex(m,'col_hull',mir([(.78,-2.9,.50),(.78,1.7,.42),(.78,3.0,.76),(1.30,-2.8,.94),(1.30,1.6,.94),(1.26,2.6,.92),(.95,3.08,.88),(1.12,-2.8,1.27),(1.08,1.6,1.27),(.95,2.62,1.07)]),f)
    for s in(1,-1): convex(m,'col_track',[(s*(TX+a),y,z) for a in(-.2,.2) for y,z in((-1.9,.14),(1.85,.14),(2.60,.52),(2.60,.80),(-2.70,.80),(-2.70,.46))],f)
    q=look((0,-1,0),(0,0,-1)); trig(m,'airlockD',(DX-.45,DY+.10,1.62),(1.4,1.0,.9),f,q,'Airlock')
    for s,n in((-1,'Left'),(1,'Right')): m.caps('ladder'+n,f((s*1.50,.62,1.10)),look((-s,0,0),(0,0,-1)),.25,2.1,'Ladder')
    for s in(1,-1): m.light('headlight',f((s*.80,3.16,.87)),look((0,1,.06),(0,0,-1)),1.6,70,(1,.95,.82,1),62)
    m.mats('TankHull',2); m.save('TankHull')
if WHAT=='turret':
    op('turret'); f=UP; m=begin('TankTurret'); m.node('base'); m.n+=m.mesh(M('base'),f); m.end()
    m.node('turretBase'); m.node('yawTransform'); m.node('body'); m.n+=m.mesh(M('body'),f); m.end(); m.node('wellT'); m.n+=m.mesh(M('wellT'),f); m.end()
    for s,n in((-1,'C'),(1,'G')): put(m,'lid'+n,'lid',(s*CX,-HR-.03,ROOF+.04),f); trig(m,'airlock'+n,(s*.95,.10,ROOF+.32),(1.5,.9,1.0),f,look((0,0,-1),(0,1,0)),'Airlock')
    put(m,'flap','flap',(0,-2.11,ROOF-.005),f); m.node('shellEject',f((0,-1.98,ROOF+.05)),look((0,1,-.5),(0,.5,1))); m.end(); m.node('radarScan',f((0,-.92,ROOF+.2))); m.end()
    m.node('sight',f((0,-.92,ROOF+.03))); m.n+=m.mesh(M('sight'),UP); m.node('eye',(0,.155,0)); m.n+=m.mesh(M('eye'),UP); m.node('camTransform',(0,0,.24)); m.end(); m.end(); m.end()
    for s in(1,-1): m.node('cmTransform',f((s*1.42,.0,.18)),look((s*.8,.45,.5),(0,1,0))); m.end()
    m.node('effectsTransform',f((0,.3,ROOF+.2))); m.end()
    convex(m,'col_house',mir([(.30,1.2,.07),(.95,.50,.07),(1.0,-1.0,.07),(.8,-2.1,.22),(.24,1.82,.27),(1.31,.2,.24),(1.33,-.92,.24),(.98,-2.32,.31),(.19,1.6,.55),(.86,.6,ROOF),(.92,-.9,ROOF),(.80,-2.24,ROOF-.05)]),f)
    P=(0,GY,GZ); m.node('pitchTransform',f(P)); m.node('gun'); m.n+=m.mesh(M('gun'),UP); m.end(); m.node('barrel'); m.n+=m.mesh(M('barrel'),UP); m.end()
    g=lambda v:UP((v[0]-P[0],v[1]-P[1],v[2]-P[2])); m.boxc('col_gun',(0,2.3,GZ+.03),(.28,1.95,.24),g); m.boxc('col_barrel',(0,3.85,GZ),(.15,1.15,.15),g)
    m.node('fireTransform',g((0,MUZ+.05,GZ))); m.end(); m.node('coaxTransform',g((.215,2.2,GZ-.02))); m.end(); m.end(); m.end(); m.end(); m.mats('TankTurret',0); m.save('TankTurret')
if WHAT=='driver':
    J=json.load(open(H+'/driver.json')); op('driver'); f=lambda v:(-v[0],v[2]-OZ,-v[1]); m=begin('TankDriverIVA',20); frame(m,'cab',(0,0,OZ),f,layer=20); g=rel((0,0,OZ))
    for n in('Shell','Trim'): m.node(n,layer=20); m.n+=m.mesh(M(n),g); m.end()
    P=J['P']; m.node('seatD',g(P),layer=20); m.n+=m.mesh(M('seatD'),rel(P)); m.node('SeatD',(0,0,0),layer=16); m.end(); m.end()
    c=(DX,DY-HR-.03,1.29); m.node('inlidD',g(c),layer=20); m.n+=m.mesh(M('lidD'),UP); m.end(); seats=J
    def controls(J,only=None):
        import mathutils
        for n,(c,q) in J['place'].items():
            R=mathutils.Quaternion(q).to_matrix(); piv=g(c); fw,up=UP(R.col[2]),UP(R.col[1]); r=Vector(up).cross(Vector(fw)); B=(r,Vector(up),Vector(fw)); loc=lambda v,B=B,piv=piv:tuple((Vector(g(v))-Vector(piv)).dot(b) for b in B)
            m.node(n,piv,look(fw,up),layer=20); m.n+=m.mesh(M(n),loc)
            if n.startswith('btn_'): m.I(28); m.B(0); m.F(.094,.056,.03); m.F(0,0,0)
            m.end()
    controls(J)
    m.light('cabinLight',g((DX,1.15,1.15)),(0,0,0,1),1.7,2.6,(1,.94,.82,1),0); m.end(); m.mats('TankDriver',0); m.save('TankDriverIVA'); open(H+'/controls.txt','w').write('')
if WHAT=='basket':
    J=json.load(open(H+'/basket.json')); op('basket'); f=lambda v:(-v[0],-v[1],-v[2]); m=begin('TankBasketIVA',20); frame(m,'basket',(0,0,0),f,layer=20); g=UP
    s_=open(H+'/export.py').read(); a=s_.index('    def controls(J'); b=s_.index('    controls(J)\n'); exec(__import__('textwrap').dedent(s_[a:b]))
    for n in('Shell','Trim'): m.node(n,layer=20); m.n+=m.mesh(M(n),g); m.end()
    for n,P in(('C',J['PC']),('G',J['PG'])): m.node('seat'+n,g(P),layer=20); m.n+=m.mesh(M('seat'+n),rel(P)); m.node('Seat'+n,(0,0,0),layer=16); m.end(); m.end()
    for s,n in((-1,'C'),(1,'G')): m.node('inlid'+n,g((s*CX,-HR-.03,.645)),layer=20); m.n+=m.mesh(M('lidin'),UP); m.end()
    controls(J); P=(0,GY,GZ); m.node('trunnion',g(P),layer=20); m.node('breech',(0,0,-GY),layer=20); m.n+=m.mesh(M('breech'),UP); m.node('block',layer=20); m.n+=m.mesh(M('block'),UP); m.end(); m.end(); m.end()
    m.node('shield',g((0,0,GZ)),layer=20); m.n+=m.mesh(M('shield'),UP); m.end(); m.node('door',g((0,-.735,.40)),layer=20); m.n+=m.mesh(M('door'),UP); m.end(); m.node('ram',g((0,-1.45,GZ)),layer=20); m.n+=m.mesh(M('ram'),UP); m.end(); m.node('stub',g((0,-.1,GZ)),layer=20); m.n+=m.mesh(M('stub'),UP); m.end()
    for k in range(16): m.node(f'round{k}',g((0,-1.15,GZ)),layer=20); m.n+=m.mesh(M('round'),UP); m.end()
    for c,i in(((-.47,-.30,.50),1.2),((.47,-.30,.50),1.2),((0,.2,-.35),.8),((0,-1.15,.58),1.5)): m.light('cabinLight',g(c),(0,0,0,1),i,1.7,(1,.94,.82,1),0)
    m.end(); m.mats('TankBasket',0); m.save('TankBasketIVA')
