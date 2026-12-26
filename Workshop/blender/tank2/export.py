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
    op('hull'); f=PART((0,0,OZ)); m=begin('HeavyHull')
    for g,i in(('Hull',0),('LampF',1),('LampR',2)): m.node(g); m.n+=m.mesh(M(g),f,i); m.end()
    m.node('wellD'); m.n+=m.mesh(M('wellD'),f); m.end(); put(m,'lidD','lidD',(DX,DY-HR-.03,1.59),f)
    for s,n in((-1,'L'),(1,'R')):
        for k,y in enumerate(WY): put(m,f'road{n}{k}','road',(s*TX,y,HUB),f,yaw=s<0)
        put(m,'sprocket'+n,'sprocket',(s*TX,SPR[0],SPR[1]),f,yaw=s<0); put(m,'idler'+n,'idler',(s*TX,IDL[0],IDL[1]),f,yaw=s<0)
    m.node('link'); m.n+=m.mesh(M('link'),UP); m.end()
    convex(m,'col_hull',mir([(1.0,-3.95,.58),(1.0,1.95,.52),(1.0,3.6,.90),(1.86,-3.8,1.16),(1.86,1.9,1.16),(1.70,3.2,1.12),(1.24,3.75,1.05),(1.50,-3.95,1.53),(1.44,1.95,1.55),(1.22,3.25,1.33)]),f)
    for s in(1,-1): convex(m,'col_track',[(s*(TX+a),y,z) for a in(-.28,.28) for y,z in((-2.8,.18),(2.35,.18),(3.3,.62),(3.3,1.05),(-3.75,1.05),(-3.75,.60))],f)
    m.boxc('col_drums',(0,-4.40,1.50),(2.0,.44,.44),f)
    q=look((0,-1,0),(0,0,-1)); trig(m,'airlockD',(DX-.45,DY+.10,1.89),(1.4,1.0,.9),f,q,'Airlock')
    for s,n in((-1,'Left'),(1,'Right')): m.caps('ladder'+n,f((s*2.08,.62,1.25)),look((-s,0,0),(0,0,-1)),.25,2.1,'Ladder')
    for s in(1,-1): m.light('headlight',f((s*1.30,3.70,1.26)),look((0,1,.06),(0,0,-1)),1.6,70,(1,.95,.82,1),62)
    m.mats('HeavyHull',2); m.save('HeavyHull')
if WHAT=='turret':
    op('turret'); f=UP; m=begin('HeavyTurret'); m.node('base'); m.n+=m.mesh(M('base'),f); m.end()
    m.node('turretBase'); m.node('yawTransform'); m.node('body'); m.n+=m.mesh(M('body'),f); m.end(); m.node('wellT'); m.n+=m.mesh(M('wellT'),f); m.end()
    for s,n in((-1,'C'),(1,'G')): put(m,'lid'+n,'lid',(s*CX,-HR-.03,ROOF+.04),f); trig(m,'airlock'+n,(s*.95,.10,ROOF+.32),(1.5,.9,1.0),f,look((0,0,-1),(0,1,0)),'Airlock')
    m.node('rwsYaw',f((-.62,-1.62,ROOF+.05))); m.n+=m.mesh(M('rws'),UP); m.node('rwsPitch',(0,.30,0)); m.n+=m.mesh(M('rwsGun'),UP); m.node('rwsFire',(0,.01,1.06)); m.end(); m.end(); m.end()
    put(m,'flap','flap',(0,-2.11,ROOF-.005),f); m.node('shellEject',f((0,-1.98,ROOF+.05)),look((0,1,-.5),(0,.5,1))); m.end(); m.node('radarScan',f((0,-.92,ROOF+.33))); m.end()
    m.node('sight',f((0,-.92,ROOF+.16))); m.n+=m.mesh(M('sight'),UP); m.node('eye',(0,.155,0)); m.n+=m.mesh(M('eye'),UP); m.node('camTransform',(0,0,.24)); m.end(); m.end(); m.end()
    for s in(1,-1): m.node('cmTransform',f((s*1.30,-1.20,ROOF+.12)),look((s*.8,.45,.5),(0,1,0))); m.end()
    m.node('effectsTransform',f((0,.3,ROOF+.2))); m.end()
    convex(m,'col_house',mir([(.34,1.2,.07),(1.2,.45,.07),(1.36,-1.1,.07),(1.2,-2.9,.24),(.34,2.55,.34),(1.80,.28,.32),(1.80,-1.0,.30),(1.56,-3.04,.34),(.30,1.95,.64),(1.55,.3,ROOF),(1.66,-1.0,ROOF),(1.40,-3.0,ROOF)]),f)
    m.boxc('col_basket',(0,-3.32,.46),(2.5,.5,.34),f)
    P=(0,GY,GZ); m.node('pitchTransform',f(P)); m.node('gun'); m.n+=m.mesh(M('gun'),UP); m.end(); m.node('barrel'); m.n+=m.mesh(M('barrel'),UP); m.end()
    g=lambda v:UP((v[0]-P[0],v[1]-P[1],v[2]-P[2])); m.boxc('col_gun',(0,2.0,GZ+.01),(.56,1.4,.44),g); m.boxc('col_barrel',(0,4.4,GZ),(.24,3.3,.24),g)
    m.node('fireTransform',g((0,MUZ+.05,GZ))); m.end(); m.node('coaxTransform',g((.215,2.76,GZ-.02))); m.end(); m.end(); m.end(); m.end(); m.mats('HeavyTurret',0); m.save('HeavyTurret')
