import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from kit import *; from shape import *; from util import *
start(); Y='body'; G='gun'; B='barrel'
lathe('base',[(0,.94),(.05,.92),(.05,.79),(-.08,.79)],lambda f:'dark',40,axis='Z')
def P(k): return [(x,y,z) for x,y,z in k]+[(-x,y,z) for x,y,z in k[::-1]]
neck=[(.36,1.05,.03),(.96,.45,.03),(1.02,-1.02,.03),(.92,-1.52,.03),(.90,-2.55,.22)]
chin=[(.34,1.50,.07),(1.22,.52,.07),(1.36,-1.10,.07),(1.20,-1.62,.10),(1.16,-2.90,.24)]
waist=[(.30,2.02,.30),(1.50,.40,.28),(1.56,-1.10,.28),(1.42,-1.70,.30),(1.36,-3.10,.34)]
roof=[(.26,1.66,.58),(1.12,.56,ROOF),(1.28,-1.05,ROOF),(1.22,-1.70,ROOF),(1.18,-3.0,ROOF-.02)]
o=loft(Y,[P(neck),P(chin),P(waist),P(roof)],lambda f:'dark' if f.calc_center_median().z<.075 or(f.normal.z<-.5) else 'paint',cap0=True,cap1=True,sharp=10)
hole(o,0,0,-.10,.12,.79,40)
bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm,geom=[f for f in bm.faces if all(math.hypot(v.co.x,v.co.y)<.795 and v.co.z<.125 for v in f.verts)],context='FACES'); bm.to_mesh(o.data); bm.free()
[hole(o,s*CX,0,ROOF-.07,ROOF+.2,HR) for s in(1,-1)]
def slab6(a,b,id,b2=0): 
    """Armour module between an inner outline a and an outer outline b (4 points each)."""
    bm=bmesh.new(); va=[bm.verts.new(p) for p in a]; vb=[bm.verts.new(p) for p in b]; bm.faces.new(va); bm.faces.new(vb); [bm.faces.new([va[i],va[(i+1)%4],vb[(i+1)%4],vb[i]]) for i in range(4)]; bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bmesh.ops.bevel(bm,geom=bm.edges[:],offset=.016,segments=1,affect='EDGES',profile=.5); return add(Y,bm,id,20)
sx=lambda s,q:[(s*x,y,z) for x,y,z in q]
for s in(1,-1):
    # arrow cheeks: a sharp wedge standing off the turret, cut in three modules, blade edge at half height
    A=Vector((.34,2.62,.34)); E=Vector((1.86,.30,.32)); iA=Vector((.34,1.72,.32)); iE=Vector((1.50,.30,.30))
    for k in range(3):
        u0,u1=k/3+.012,(k+1)/3-.012; f=lambda P,Q,u:P.lerp(Q,u); up=lambda v,z,b:Vector((v.x*(1-.0),v.y,z)); 
        tip0,tip1=f(A,E,u0),f(A,E,u1); in0,in1=f(iA,iE,u0),f(iA,iE,u1); t0,t1=f(tip0,in0,.72),f(tip1,in1,.72)
        bm=bmesh.new(); q=[tip0,tip1,Vector((t1.x,t1.y,ROOF+.015)),Vector((t0.x,t0.y,ROOF+.005)),Vector((in0.x,in0.y,ROOF-.02)),Vector((in1.x,in1.y,ROOF-.02)),Vector((t0.x,t0.y,.02)),Vector((t1.x,t1.y,.02)),Vector((in0.x,in0.y,.06)),Vector((in1.x,in1.y,.06))]
        [bm.verts.new((s*p.x,p.y,p.z)) for p in q]; bmesh.ops.convex_hull(bm,input=bm.verts); bmesh.ops.dissolve_limit(bm,angle_limit=.03,verts=bm.verts[:],edges=bm.edges[:]); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bmesh.ops.bevel(bm,geom=bm.edges[:],offset=.014,segments=1,affect='EDGES',profile=.5); add(Y,bm,'paint' if k!=1 else 'paint2',20)
        m=(t0+t1+tip0+tip1)/4; n=(tip1-tip0).cross(Vector((t0.x,t0.y,ROOF))-tip0); n=-n if n.z<0 else n; n.normalize(); M=(tip0+tip1+Vector((t1.x,t1.y,ROOF+.01))+Vector((t0.x,t0.y,ROOF+.005)))/4; 
        for a in(-.16,.16): c=M+(tip1-tip0).normalized()*a; c=Vector((s*c.x,c.y,c.z)); nn=Vector((s*n.x,n.y,n.z)); cyl(Y,c-nn*.02,c+nn*.022,.035,'metal',8)
    # side modules: five thick blocks, the bustle ones hollow bins
    for k,(y0,y1,x0,x1) in enumerate(((.24,-.36,1.84,1.86),(-.40,-1.00,1.86,1.84),(-1.04,-1.66,1.84,1.76),(-1.70,-2.36,1.72,1.66),(-2.40,-3.06,1.66,1.60))):
        z0,z1=(.10,.60) if k<3 else (.22,.60); slab6(sx(s,[(1.30,y0,z0+.04),(1.30,y1,z0+.04),(1.16,y1,z1+.03),(1.16,y0,z1+.03)]),sx(s,[(x0,y0,z0+.08),(x1,y1,z0+.08),(x1-.12,y1,z1),(x0-.12,y0,z1)]),'paint2' if k%2 else 'paint')
        n=Vector((s,0,.28)).normalized(); c=Vector((s*((x0+x1)/2-.055),(y0+y1)/2,(z0+z1)/2+.04)); w=(y0-y1)*.38; h=(z1-z0)*.27; prism(Y,[tuple(c+Vector((-s*b*h*.27,a*w,b*h))) for a,b in((-1,-1),(1,-1),(1,1),(-1,1))],n,.045,'hex',.016,.02)
    # hatch rims, periscopes
    lathe(Y,[(ROOF-.01,HR+.05),(ROOF+.035,HR+.04),(ROOF+.035,HR),(ROOF-.05,HR)],lambda f:'dark',28,axis='Z',at=(s*CX,0,0))
    for q in(-.24,0,.24): box(Y,(s*CX+q,.385-abs(q)*.3,ROOF+.03),(.17,.07,.07),'dark',.012,rot=('Z',-q*110)); box(Y,(s*CX+q*1.12,.423-abs(q)*.28,ROOF+.038),(.13,.012,.04),'glass',.0,rot=('Z',-q*110))
    # roof bricks
    for i in range(2):
        for j in range(3): c=(s*(.98+.0*j),.30-.40*j-.0*i,ROOF); 
    for j,y in enumerate((.36,-.06,-.48,-.90)): prism(Y,[(s*(.98+a*.12),y+b*.18,ROOF) for a,b in((-1,-1),(1,-1),(1,1),(-1,1))],(0,0,1),.05,'hex' if j%2 else 'hex2',.016,.02)
    # smoke dischargers: two banks of four
    for k in range(4): a=math.radians(18+k*17); d=Vector((s*math.sin(a),math.cos(a),.55)).normalized(); c=Vector((s*(1.18+.075*k),-1.20-.05*k,ROOF+.07)); cyl(Y,c-d*.10,c+d*.15,.048,'dark',12); cyl(Y,c+d*.148,c+d*.153,.036,'white',12)
    box(Y,(s*1.28,-1.30,ROOF+.03),(.36,.30,.06),'dark',.012)
    # active defence: launcher box with four tubes and a flat radar panel at each rear corner
    box(Y,(s*1.10,-2.62,ROOF+.13),(.34,.42,.24),'paint2',.03); [cyl(Y,(s*1.26,-2.72+.2*a,ROOF+.09+.10*b),(s*1.30,-2.72+.2*a,ROOF+.10+.10*b),.038,'black',10) for a in(0,1) for b in(0,1)]; box(Y,(s*1.10,-2.40,ROOF+.14),(.24,.02,.16),'glass',.004); box(Y,(s*1.40,.02,ROOF-.02),(.0+.05,.26,.18),'glass',.006)
    cyl(Y,(s*.70,-2.86,ROOF-.04),(s*.70,-2.86,ROOF+.08),.032,'dark',8); cyl(Y,(s*.70,-2.86,ROOF+.06),(s*.70,-3.0,2.15-.4*(s>0)),.008,'black',5)
    # rear basket
    for z in(.30,.46,.62): cyl(Y,(s*.02,-3.58,z),(s*1.26,-3.58,z),.018,'dark',6); cyl(Y,(s*1.26,-3.58,z),(s*1.32,-3.02,z),.018,'dark',6)
    for x in(.42,.84,1.26): cyl(Y,(s*x,-3.58,.28),(s*x,-3.58,.64),.018,'dark',6)
    cyl(Y,(s*.06,-3.32,.44),(s*.62,-3.32,.44),.17,'wood2' if s>0 else 'olive2',16); box(Y,(s*.95,-3.32,.40),(.50,.36,.28),'olive2' if s>0 else 'wood2',.03); [cyl(Y,(s*x-.015,-3.32,.44),(s*x+.015,-3.32,.44),.178,'dark',16) for x in(.18,.50)]
box(Y,(0,-3.32,.285),(2.5,.52,.02),'dark',.004); box(Y,(0,1.52,.38),(.60,.62,.34),'dark',.03)
box(Y,(0,-1.98,ROOF-.02),(.34,.30,.03),'dark',.008); box('flap',(0,.13,.012),(.29,.26,.022),'paint2',.006); cyl(Y,(-.34,-2.30,ROOF-.02),(-.34,-2.30,ROOF+.09),.085,'metal',14,r2=.06)
[box(Y,(q*.38,-1.62,ROOF+.004),(.52,.62,.016),'hex',.006) for q in(1,-1)]
cyl(Y,(0,-.92,ROOF-.01),(0,-.92,ROOF+.16),.21,'paint2',12,r2=.18)
S='sight'; cyl(S,(0,0,0),(0,0,.04),.17,'metal',20); [prism(S,[(q*.125,y,z) for y,z in((-.14,.03),(.12,.03),(.06,.24),(-.05,.27),(-.12,.20))],(q,0,0),.05,'paint2',.015,.0) for q in(1,-1)]
E_='eye'; loft(E_,[[(q*w,y,z+h) for q,z in((-1,-.075),(1,-.075),(1,.045),(.6,.085),(-.6,.085),(-1,.045))] for y,w,h in((-.24,.06,0),(-.10,.11,0),(.17,.11,0),(.21,.10,0))],'paint',cap0=True,cap1=True,sharp=12); box(E_,(0,.212,0),(.17,.012,.11),'dark',.003); cyl(E_,(-.035,.215,0),(-.035,.226,0),.045,'lens',18); cyl(E_,(.045,.215,.025),(.045,.224,.025),.020,'lens',12); cyl(E_,(.045,.215,-.03),(.045,.224,-.03),.015,'orange',10)
# roof gun: ring, yoke, twin heavy machine guns with a shield (each round its own pivot)
R='rws'; cyl(Y,(-.62,-1.62,ROOF),(-.62,-1.62,ROOF+.05),.23,'dark',20); cyl(R,(0,0,0),(0,0,.05),.20,'metal',20); [prism(R,[(q*.17,y,z) for y,z in((-.13,.04),(.13,.04),(.07,.34),(-.07,.34))],(q,0,0),.05,'paint2',.012,0) for q in(1,-1)]; box(R,(.30,-.02,.22),(.16,.34,.24),'olive2',.02)
Q='rwsGun'; box(Q,(0,-.06,0),(.28,.44,.16),'dark',.02); [(cyl(Q,(q*.075,.12,.01),(q*.075,.95,.01),.022,'gun',10),cyl(Q,(q*.075,.12,.01),(q*.075,.50,.01),.036,'gun',10),cyl(Q,(q*.075,.93,.01),(q*.075,1.02,.01),.032,'gun',10)) for q in(1,-1)]
[prism(Q,[(q*.02,.20,-.14),(q*.36,.14,-.12),(q*.33,.10,.24),(q*.02,.16,.30)],(q*.12,1,0),.022,'paint',.01,0) for q in(1,-1)]; box(Q,(0,.13,.14),(.13,.12,.10),'dark',.012); cyl(Q,(0,.215,.14),(0,.23,.14),.035,'lens',14)
# --- main gun
tr=lambda y:y-GY
def sec(y,hw,b,t,s=0): return [(hw*.7,tr(y),b),(hw,tr(y)+s*.3,b+.06),(hw,tr(y)+s*.7,t-.06),(hw*.6,tr(y)+s,t),(-hw*.6,tr(y)+s,t),(-hw,tr(y)+s*.7,t-.06),(-hw,tr(y)+s*.3,b+.06),(-hw*.7,tr(y),b)]
loft(G,[sec(1.30,.29,-.22,.25),sec(2.00,.29,-.22,.25),sec(2.42,.26,-.17,.21),sec(2.66,.18,-.13,.14)],lambda f:'dark' if f.normal.z<-.75 else 'paint',cap0=True,cap1=True,sharp=12)
for s in(1,-1): prism(G,[(s*.29,tr(y),z) for y,z in((1.40,-.10),(1.96,-.10),(1.96,.14),(1.40,.14))],(s,0,0),.035,'hex',.014,.01); [cyl(G,(s*.18,tr(1.5+.42*k),.245),(s*.18,tr(1.5+.42*k),.262),.022,'metal',6) for k in range(2)]
cyl(G,(.215,tr(2.40),-.02),(.215,tr(2.72),-.02),.022,'gun',10)
rb=.094
lathe(B,[(tr(2.5),rb+.040),(tr(2.95),rb+.034),(tr(3.0),rb+.018),(tr(3.75),rb+.012),(tr(3.78),rb+.055),(tr(4.32),rb+.055),(tr(4.38),rb+.008),(tr(5.42),rb),(tr(5.42),rb+.040),(tr(MUZ)-.04,rb+.040),(tr(MUZ),rb+.022),(tr(MUZ),.068),(tr(MUZ)-.40,.068),(tr(MUZ)-.40,0)],lambda f:'gun',24,axis='Y',flip=True)
[cyl(B,(0,tr(y)-.02,0),(0,tr(y)+.02,0),rb+.024,'dark',24) for y in(3.25,3.55,4.75,5.10)]
[box(B,(q*(rb+.034),tr(5.55)+.11*k,0),(.03,.065,.10),'black') for k in range(4) for q in(1,-1)]; box(B,(0,tr(5.36),rb+.03),(.06,.08,.05),'dark',.01)
lid('lid',HR); well('wellT',0,0,.60,.85,1.4)
finish('turret',2048,H,samples=8,scale={'sight':1.3,'eye':1.6,'flap':1.2,'wellT':.2,'rws':1.2,'rwsGun':1.3},away={'base':(-6,0,0),'gun':(6,0,0),'barrel':(8,0,0),'sight':(-6,4,0),'eye':(-6,6,0),'flap':(-6,8,0),'lid':(-6,10,0),'rws':(-9,0,0),'rwsGun':(-9,4,0),'wellT':(0,0,-6)})
