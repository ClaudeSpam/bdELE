"""Writes the ground vehicles, one file each. args: -- outdir name"""
import sys,os,math,json; H1=os.path.dirname(os.path.abspath(__file__)); W=sys.argv[sys.argv.index('--')+2]; sys.path.insert(0,H1)
src=open(H1+'/../truck/export.py',encoding='utf-8-sig').read(); src=src[:src.index('# ---------------- truck body')].replace("json.load(open(H+'/dims.json'))","{}").replace("json.load(open(H+'/cabin.json'))","{}"); exec(src)
import bmesh; L=open(H1+'/../airlifter/export.py',encoding='utf-8-sig').read(); exec(L[L.index('def add(m,g'):L.index('def clip(')]); from sizes import RUN
bpy.ops.wm.open_mainfile(filepath=f'{H1}/{W}.blend'); [setattr(o,'location',(0,0,0)) for o in bpy.data.objects]
FWD=look((0,1,0),(0,0,-1)); rel=lambda p:lambda v:(v[0]-p[0],v[2]-p[2],v[1]-p[1])       # node axes: x right, y up, z forward
sz=RUN[W]; f=PART((0,0,sz['oz'])); m=begin(sz['name'])
def nd(name,pos,rot=(0,0,0,1),g=None,fn=None):
    m.node(name,pos,rot)
    if g: m.n+=m.mesh(M(g),fn,0)
def dn(k=1): [m.end() for _ in range(k)]
for g,i in(('Hull',0),('LampF',1),('LampR',2)): add(m,g,f,i)
for s,n in((-1,'L'),(1,'R')):
    r=look((0,s,0),(0,0,-1))
    for k,y in enumerate(sz['y']): nd(f'road{n}{k}',f((s*sz['tx'],y,sz['hub'])),r,'road',UP); dn()
    if 'idl' in sz: nd('sprocket'+n,f((s*sz['tx'],*sz['spr'][:2])),r,'sprocket',UP); dn(); nd('idler'+n,f((s*sz['tx'],*sz['idl'][:2])),r,'idler',UP); dn()
if 'idl' in sz: nd('link',(0,0,0),g='link',fn=UP); dn()
mg=json.load(open(f'{H1}/{W}_at.json'))
def rws(at,fn,rot):
    "machine gun at a Blender point, inside the frame fn"
    nd('rwsBase',fn(at),rot); nd('rwsYaw',(0,0,0),g='rwsYaw',fn=UP); p=(0,0,.36); nd('rwsPitch',UP(p),g='rwsPitch',fn=rel(p)); nd('rwsFire',(0,0,1.16)); dn(4)
def door(n,s,x,y,z,low): q=look((-s,0,0),(0,0,-1)); m.caps('airlock'+n,f((s*x,y,z)),q,.30,.76,'Airlock'); m.caps('ladder'+n,f((s*(x-.05),y,(z+low)/2-.1)),q,.25,z-low+.5,'Ladder')
sight=lambda c,fr:(nd('sight',fr(c),g='sight',fn=rel(c)),nd('camTransform',(0,0,.30)),dn(2))
mir=lambda P:[(s*x,y,z) for x,y,z in P for s in(1,-1)]
def tail(y,z): nd('cmTransform',f((0,y,z)),look((0,.6,.6),(0,0,-1))); dn(); nd('effectsTransform',f((0,y,z)),look((0,.6,.6),(0,0,-1))); dn()
if W=='ifv':
    TY=-.30; T=(0,TY,2.10); P=(0,TY+.80,2.40); t=rel(T); nd('turretBase',f(T),FWD); nd('yawTransform',(0,0,0)); nd('turret',(0,0,0),g='turret',fn=t); dn(); c=(.42,TY-.10,2.66); sight(c,t)
    cvx(m,'col_turret',mir([(.98,TY+.9,2.15),(.98,TY-1.1,2.15),(.62,TY-1.1,2.62),(.62,TY+.2,2.66)]),t,0,0)
    nd('pitchTransform',t(P)); p=rel(P); nd('gun',(0,0,0),g='gun',fn=p); dn(); nd('barrel',(0,0,0),g='barrel',fn=p); dn(); nd('fireTransform',p((0,TY+3.30,2.40))); dn(); nd('coaxTransform',p((.17,TY+1.46,2.36))); dn(); nd('launcher',(0,0,0),g='launcher',fn=p); dn(); nd('rail',(0,0,0)); dn(4)
    hg=(0,-3.44,.62); nd('ramp',f(hg),FWD,'ramp',rel(hg)); dn()
    cvx(m,'col_hull',mir([(1.0,-3.35,.45),(1.0,2.7,.45),(1.0,3.4,.95),(1.66,-3.3,.7),(1.66,2.0,.7),(1.66,-3.3,1.42),(1.66,2.05,1.42),(1.2,-3.3,2.05),(1.2,1.2,2.05),(1.1,3.2,1.2)]),f); door('Left',-1,1.95,1.0,2.0,.4); tail(-1.6,2.4); lz=1.42; ly=3.1; lx=1.18
if W=='arty':
    TY=-1.55; T=(0,TY,1.60); P=(0,TY+1.42,2.16); t=rel(T); nd('turretBase',f(T),FWD); nd('yawTransform',(0,0,0)); nd('turret',(0,0,0),g='turret',fn=t); dn(); c=(.70,TY+.35,2.85); sight(c,t); rws(mg['mg'][0],t,(0,0,0,1))
    cvx(m,'col_turret',mir([(1.42,TY+1.9,1.70),(1.6,TY-2.0,1.80),(1.6,TY+1.8,2.1),(1.18,TY-2.0,2.84),(1.18,TY+.8,2.84)]),t,0,0)
    nd('pitchTransform',t(P)); p=rel(P); nd('gun',(0,0,0),g='gun',fn=p); dn(); nd('barrel',(0,0,0),g='barrel',fn=p); dn(); nd('fireTransform',p((0,P[1]+6.75,2.16))); dn(); m.boxc('col_barrel',(0,P[1]+2.4,2.16),(.3,3.0,.3),p); dn(3)
    hg=(0,-3.55,.62); nd('spade',f(hg),FWD,'spade',rel(hg)); dn()
    cvx(m,'col_hull',mir([(1.0,-3.6,.5),(1.0,3.0,.47),(1.0,3.75,.95),(1.68,-3.4,.75),(1.68,2.2,.75),(1.68,-3.4,1.35),(1.68,2.2,1.35),(1.46,-3.6,1.58),(1.46,1.7,1.58),(1.1,3.5,1.15)]),f); door('Left',-1,2.0,2.0,1.6,.4); tail(-1.4,2.8); lz=1.40; ly=3.3; lx=1.22
if W=='rockets':
    T=(0,-2.35,1.16); P=(0,-2.90,1.94); t=rel(T); nd('turretBase',f(T),FWD); nd('yawTransform',(0,0,0)); nd('turn',(0,0,0),g='turn',fn=t); dn(); [(nd(f'ram{n}',t((s*.44,T[1]-.10,T[2]+.25)),g='ram',fn=UP),dn()) for s,n in((1,'R'),(-1,'L'))]
    nd('pitchTransform',t(P)); p=rel(P); nd('pods',(0,0,0),g='pods',fn=p); dn()
    nd('rockets',(0,0,0))
    for i,q in enumerate([tuple(a+b for a,b in zip(q,P)) for q in mg['noses']]): nd(f'rocket_{i+1}',p(q),g=f'nose{i}',fn=rel(q)); dn()
    dn(); [(nd(f'rod{n}',(s*.44,.02,1.35),g='rod',fn=UP),dn()) for s,n in((1,'R'),(-1,'L'))]; m.boxc('col_pods',(0,P[1]+.85,P[2]+.57),(2.05,3.2,.78),p); dn(3)
    nd('legs',f((0,0,0)),FWD,'legs',rel((0,0,0))); dn()
    cvx(m,'col_cab',mir([(.98,-.1,1.0),(.98,2.05,1.0),(.98,2.05,1.7),(.9,1.6,2.9),(.9,-.1,2.9)]),f,0,0); bx(m,'col_frame',-.95,.95,-3.35,-.1,.75,1.16,f); bx(m,'col_bumper',-.9,.9,1.9,2.17,.62,1.04,f)
    door('Left',-1,1.35,.9,1.75,.45); door('Right',1,1.35,.9,1.75,.45); tail(.2,2.95); lz=1.36; ly=2.2; lx=.71
if W=='scout':
    nd('mast',f((-.42,-1.62,2.0)),FWD,'mast',rel((-.42,-1.62,2.0))); c=(-.42,-1.62,3.48); fr=rel((-.42,-1.62,2.0)); nd('mastHead',fr(c)); nd('sight',(0,0,0),g='mastHead',fn=rel(c)); nd('radarScan',(0,.5,0)); dn(); nd('camTransform',(0,.31,.30)); dn(4)
    rws(mg['mg'][0],f,FWD); cvx(m,'col_body',mir([(.9,-2.2,.7),(.9,2.05,.7),(1.06,-2.2,1.3),(1.06,2.0,1.2),(.80,-1.9,2.03),(.80,.4,2.03),(1.0,1.0,1.36),(.9,2.12,1.15)]),f,0,0); door('Left',-1,1.40,.35,1.45,.4); door('Right',1,1.40,.35,1.45,.4); tail(.1,2.1); lz=1.02; ly=2.3; lx=.72
if W=='engineer':
    rws(mg['mg'][0],f,FWD); hg=(0,2.80,.77); nd('blade',f(hg),FWD,'blade',rel(hg)); m.boxc('col_blade',(0,4.15,.60),(3.7,.35,1.0),rel(hg)); dn()
    C=(.95,1.35,1.52); B=(.95,1.35,2.60); fr=rel(C); nd('craneYaw',f(C),FWD,'craneYaw',fr); nd('ramC',fr((.95,1.35+.36,1.90)),g='ram',fn=UP); dn(); nd('craneBoom',fr(B),g='craneBoom',fn=rel(B)); nd('rodC',rel(B)((.95,1.35+1.15,2.32)),g='rod',fn=UP); dn()
    nd('craneExt',(0,0,0),g='craneExt',fn=rel(B)); tip=(.95,1.35+4.05,2.60); nd('craneTip',rel(B)(tip)); nd('cable',(0,0,0),g='cable',fn=rel(tip)); dn(); nd('hook',(0,0,0),g='hook',fn=rel(tip)); dn(5)
    cvx(m,'col_hull',mir([(1.0,-3.6,.5),(1.0,2.8,.47),(1.0,3.5,1.0),(1.69,-3.5,.78),(1.69,2.0,.78),(1.69,-3.5,1.34),(1.69,2.0,1.34),(1.5,-3.6,1.5),(1.5,2.4,1.5),(1.1,3.4,1.24)]),f); cvx(m,'col_cab',[(-1.5,2.2,1.5),(-1.5,-.85,1.5),(.28,2.2,1.5),(.28,-.85,1.5),(-1.24,1.55,2.4),(-1.24,-.7,2.4),(.2,1.55,2.4),(.2,-.7,2.4)],f,0,0); bx(m,'col_box',.0,1.42,-3.3,-2.38,1.5,1.98,f)
    door('Left',-1,1.95,.7,2.1,.4); tail(-.6,2.5); lz=1.44; ly=3.2; lx=1.28
for s in(1,-1): m.light('headlight',f((s*lx,ly,lz)),look((s*.03,1,.06),(0,0,-1)),1.7,70,(1,.95,.82,1),62)
m.mats(sz['name'],2); m.save(sz['name'])
if W=='rockets': m=begin('Rocket240'); m.node('body'); m.n+=m.mesh(M('rocket'),UP); m.end(); m.mats('Rockets',0); m.save('Rocket240')
