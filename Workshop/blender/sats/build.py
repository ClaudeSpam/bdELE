# Satellite family, shapes. 1 unit = 1 m. z: launcher ring at 0, payload up. Arrays along y. args: -- open | shut
import sys; sys.path.insert(0,'D:/KSP_Dev/blender/strato2'); from tools import *; import random
op=sys.argv[sys.argv.index('--')+1]=='open'; Tr=lambda *p:Matrix.Translation(p); Rot=lambda a,ax:Matrix.Rotation(math.radians(a),4,ax)
F=mat('sat foil',(.46,.46,.44),.42,.35); P=mat('sat white',(.66,.67,.67),.5); D_=mat('dark',(.035,.04,.045),.6); SO=mat('sat cells',(.035,.045,.075),.18,.3); GL=mat('sat lens',(.01,.012,.02),.04); C='S'
def grp(M,f,*a,**k):
    old=set(bpy.data.objects); f(*a,**k)
    for o in set(bpy.data.objects)-old: o.data.transform(M@o.matrix_world); o.matrix_world=Matrix.Identity(4)
def blanket(x,y,z0,z1,m=F,amp=.012):
    """body in crinkled foil: a finely divided box whose faces wander a little and whose edges stay straight"""
    bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1,matrix=Tr(0,0,(z0+z1)/2)@Matrix.Diagonal((2*x,2*y,z1-z0,1))); bmesh.ops.subdivide_edges(bm,edges=bm.edges[:],cuts=11,use_grid_fill=True); random.seed(4)
    for v in bm.verts:
        e=[abs(abs(v.co.x)-x)<1e-4,abs(abs(v.co.y)-y)<1e-4,abs(v.co.z-z0)<1e-4 or abs(v.co.z-z1)<1e-4]
        if sum(e)==1: v.co+=Vector([(1 if q>0 else -1)*random.uniform(-amp,amp) if k else 0 for q,k in zip((v.co.x,v.co.y,v.co.z-(z0+z1)/2),e)])
    return done(bm,'Body',m,C)
def cubes(n,L,m):
    bm=bmesh.new()
    for x0,x1,y0,y1,z0,z1 in L: bmesh.ops.create_cube(bm,size=1,matrix=Tr((x0+x1)/2,(y0+y1)/2,(z0+z1)/2)@Matrix.Diagonal((x1-x0,y1-y0,z1-z0,1)))
    return done(bm,n,m,C)
def panel(w,l,nx,ny,back=False):
    """solar panel lying in xy from y 0 to l: honeycomb board, separate cells, edge hinges, stiffeners below"""
    box('Board',-w/2,w/2,0,l,-.014,.012,P,C,.004); g=.012; cw,cl=(w-.06)/nx,(l-.06)/ny; cubes('Cells',[(-w/2+.03+i*cw+g/2,-w/2+.03+(i+1)*cw-g/2,.03+j*cl+g/2,.03+(j+1)*cl-g/2,.012,.016) for i in range(nx) for j in range(ny)],SO)
    cubes('Stiffener',[(-w/2+.05,w/2-.05,y-.012,y+.012,-.034,-.014) for y in(l*.2,l*.5,l*.8)]+[(x-.012,x+.012,.04,l-.04,-.034,-.014) for x in(-w*.3,w*.3)],G2); [rod('Hinge',(x-.05,l,-.002),(x+.05,l,-.002),.018,S,C,10) for x in(-w*.32,w*.32)]
def wing(s,y,z,w,l,n,nx=6,ny=8,yoke=.7,tilt=0,zs=None):
    """n panels on a yoke; folded they stand flat against the side of the body from height zs"""
    if op:
        def f():
            rod('Array drive',(0,-.02,0),(0,.13,0),.075,S,C,24); rod('Yoke',(0,.1,0),(0,.3,0),.028,S,C,12); [rod('Yoke',(0,.28,0),(q*w*.32,yoke,0),.022,S,C,12) for q in(1,-1)]; rod('Yoke bar',(-w*.36,yoke,0),(w*.36,yoke,0),.02,S,C,12)
            for i in range(n): grp(Tr(0,yoke+.02+i*(l+.035),0),panel,w,l,nx,ny)
        grp(Tr(0,s*y,z)@(Rot(180,'Z') if s<0 else Rot(0,'Z'))@Rot(tilt*s,'Y'),f)
    else:
        for i in range(n): grp(Tr(0,s*(y+.06+i*.062),zs)@(Rot(180,'Z') if s<0 else Rot(0,'Z'))@Rot(90,'X'),panel,w,l,nx,ny)
        [rod('Hold down',(q*w*.36,s*y,zs+l*h),(q*w*.36,s*(y+.09+n*.062),zs+l*h),.03,S,C,12) for q in(1,-1) for h in(.18,.82)]
def dish(r,f,ribs=12):
    """solid dish, mouth up, with back ribs, feed on three legs"""
    pr=[(q*q*r*r/(4*f),q*r) for q in[i/10 for i in range(11)]]; turn('Dish',pr+[(h-.012,x+.006) for h,x in pr[::-1]]+[pr[0]],(0,0,0),'z',P,C,72,40); turn('Rim',[(pr[-1][0]-.03,r),(pr[-1][0]-.03,r+.018),(pr[-1][0]+.008,r+.018),(pr[-1][0]+.008,r),(pr[-1][0]-.03,r)],(0,0,0),'z',S,C,72)
    for i in range(ribs):
        a=i*2*math.pi/ribs; k=Vector((math.cos(a),math.sin(a),0)); [rod('Rib',k*x0+Vector((0,0,h0-.03)),k*x1+Vector((0,0,h1-.03)),.012,S,C,8) for (h0,x0),(h1,x1) in zip(pr[1::3],pr[4::3])]
    [rod('Feed leg',(r*.72*math.cos(a),r*.72*math.sin(a),.52*r*r/(4*f)),(.05*math.cos(a),.05*math.sin(a),f),.011,D_,C,8) for a in(.5,2.6,4.7)]; turn('Feed',[(f-.1,0),(f-.1,.05),(f+.02,.075),(f+.1,.05),(f+.1,0)],(0,0,0),'z',S,C,24); turn('Hub',[(-.14,0),(-.14,.09),(-.03,.16),(.0,.0)],(0,0,0),'z',S,C,24)
def umbrella(r,f,n=20):
    """mesh reflector on ribs; folded the ribs stand up round the feed mast"""
    K=8; q=lambda t:Vector((t*r,0,t*t*r*r/(4*f))) if op else Vector((.13+.20*t-.10*t*t,0,t*r*1.04)); pts=[[Rot(360*i/n,'Z')@q(.06+.94*k/K) for k in range(K+1)] for i in range(n)]; v=[];fc=[]
    for i in range(n):
        for h in range(4):
            for k in range(K+1): p=pts[i][k].lerp(pts[(i+1)%n][k],h/4); s=math.sin(math.pi*h/4)*(.045*k/K); v.append(p+(Vector((0,0,s)) if op else -Vector((p.x,p.y,0)).normalized()*s*1.4))
    N=4*n; fc=[(i*(K+1)+k,((i+1)%N)*(K+1)+k,((i+1)%N)*(K+1)+k+1,i*(K+1)+k+1) for i in range(N) for k in range(K)]; o=mesh('Mesh reflector',v,fc,P,C,60); m=o.modifiers.new('t','SOLIDIFY'); m.thickness=.006; bpy.context.view_layer.objects.active=o; bpy.ops.object.modifier_apply(modifier='t')
    for p in pts: [rod('Reflector rib',a-Vector((0,0,.02)) if op else a*1.0,b-Vector((0,0,.02)) if op else b,.014,S,C,8) for a,b in zip(p,p[1:])]
    turn('Hub',[(-.2,0),(-.2,.16),(.0,.2),(.06,.2),(.06,0)],(0,0,0),'z',S,C,36); turn('Mast',[(0,0),(0,.055),(f-.12,.045),(f-.12,.1),(f+.1,.12),(f+.16,.07),(f+.16,0)],(0,0,0),'z',S,C,24)
def helix(r,h,turns=5):
    L=[Vector((r*math.cos(t),r*math.sin(t),.05+h*t/(turns*2*math.pi))) for t in[i*math.pi/8 for i in range(turns*16+1)]]; rr=.009; v=[];f=[]; k=6
    for i,p in enumerate(L):
        d=(L[min(i+1,len(L)-1)]-L[max(i-1,0)]).normalized(); a=d.cross(Vector((0,0,1))).normalized(); b=d.cross(a); v+=[p+rr*(a*math.cos(j*math.pi/3)+b*math.sin(j*math.pi/3)) for j in range(k)]
    f=[(i*k+j,i*k+(j+1)%k,(i+1)*k+(j+1)%k,(i+1)*k+j) for i in range(len(L)-1) for j in range(k)]+[tuple(range(k))[::-1],tuple((len(L)-1)*k+j for j in range(k))]; mesh('Helix',v,f,S,C,60); rod('Helix core',(0,0,0),(0,0,h+.08),.018,P,C,10); turn('Helix cup',[(0,0),(0,r*1.25),(.07,r*1.35),(.07,r*1.29),(.015,r*1.18),(.015,0)],(0,0,0),'z',S,C,28)
def tracker(): turn('Star tracker',[(0,0),(0,.05),(.12,.05),(.13,.075),(.26,.095),(.26,.085),(.13,.06),(.12,0)],(0,0,0),'z',P,C,24); turn('Lens',[(.121,0),(.121,.055),(.128,0)],(0,0,0),'z',GL,C,20)
def jet(r=.035): turn('Thruster',[(0,0),(0,r*.8),(r*.9,r*.8),(r*1.2,r*.35),(r*2.8,r),(r*2.7,r*.8),(r*1.4,r*.2),(r*1.4,0)],(0,0,0),'z',S,C,20)
def bus(x,y,z0,z1,jets=True):
    """body with everything any of them needs: ring, main nozzle, frame, radiators, trackers, thrusters, boxes"""
    blanket(x,y,z0,z1); k=min(1,y/.70); turn('Launcher ring',[(h,r*k) for h,r in((0,.52),(0,.60),(.04,.60),(.05,.565),(z0-.03,.565),(z0-.01,.62),(z0+.01,.62),(z0+.01,.52),(0,.52))],(0,0,0),'z',S,C,64)
    turn('Main nozzle',[(z0,.0),(z0,.07),(z0-.06,.045),(z0-.2,.13),(z0-.205,.12),(z0-.07,.035),(z0-.05,0)],(0,0,0),'z',S,C,36); cubes('Frame',[(sx*x-.018,sx*x+.018,sy*y-.018,sy*y+.018,z0-.01,z1+.01) for sx in(1,-1) for sy in(1,-1)]+[(-x,x,sy*y-.016,sy*y+.016,z-.016,z+.016) for sy in(1,-1) for z in(z0,z1)]+[(sx*x-.016,sx*x+.016,-y,y,z-.016,z+.016) for sx in(1,-1) for z in(z0,z1)],G2)
    h=z1-z0; [box('Radiator',*sorted((s*(x+.008),s*(x+.034))),-y*.78,y*.78,z0+h*.42,z1-h*.07,P,C,.006) for s in(1,-1)]; cubes('Radiator seam',[(*sorted((s*(x+.034),s*(x+.038))),yy-.004,yy+.004,z0+h*.44,z1-h*.09) for s in(1,-1) for yy in(-y*.39,0,y*.39)],G2)
    [box('Equipment box',*sorted((s*(x+.0),s*(x+.09))),yy-.11,yy+.11,z0+h*.10,z0+h*.10+.2,G2,C,.012) for s in(1,-1) for yy in(-y*.5,y*.35)]
    if jets:
        for sx in(1,-1):
            for sy in(1,-1): box('Thruster block',*sorted((sx*(x-.02),sx*(x+.07))),*sorted((sy*(y-.09),sy*(y+.03))),z0+.03,z0+.13,G2,C,.01); grp(Tr(sx*(x+.02),sy*(y-.03),z0+.03)@Rot(180,'X'),jet); grp(Tr(sx*(x+.06),sy*(y-.03),z0+.08)@Rot(90*sx,'Y'),jet)
    [grp(Tr(-x*.55,s*(y-.09),z1-.02)@Rot(-28*s,'X')@Rot(-20,'Y'),tracker) for s in(1,-1)]
# ---- the six
def eye():
    """picture satellite: big telescope with an open lid"""
    bus(.78,.72,.36,1.25); turn('Collar',[(1.24,.0),(1.24,.80),(1.36,.80),(1.42,.72),(1.42,0)],(0,0,0),'z',G2,C,72); turn('Telescope',[(1.40,.50),(1.40,.72),(3.95,.72),(3.95,.66),(1.75,.66),(1.75,.50),(1.40,.50)],(0,0,0),'z',F,C,96)
    [turn('Tube ring',[(z,.71),(z,.75),(z+.05,.75),(z+.05,.71),(z,.71)],(0,0,0),'z',S,C,96) for z in(1.95,2.6,3.25,3.90)]; turn('Main mirror',[(1.76,.18),(1.76,.655),(1.93,.65),(1.84,.40),(1.79,.18),(1.76,.18)],(0,0,0),'z',BS,C,72); turn('Baffle',[(1.76,.10),(1.76,.17),(2.35,.13),(2.35,.10),(1.76,.10)],(0,0,0),'z',D_,C,40); turn('Second mirror',[(3.45,0),(3.45,.15),(3.62,.15),(3.62,0)],(0,0,0),'z',D_,C,36); [rod('Vane',(.13*math.cos(a),.13*math.sin(a),3.55),(.67*math.cos(a),.67*math.sin(a),3.55),.012,D_,C,8) for a in(.8,2.37,3.94,5.51)]
    grp(Tr(-.73,0,3.98)@(Rot(-118,'Y') if op else Rot(0,'Y'))@Tr(.73,0,0),lambda:(turn('Lid',[(0,0),(0,.75),(.045,.75),(.06,.70),(.06,0)],(0,0,0),'z',P,C,72),[box('Lid rib',-.6,.6,q-.012,q+.012,.05,.085,G2,C) for q in(-.3,0,.3)])); rod('Lid hinge',(-.76,-.2,3.97),(-.76,.2,3.97),.03,S,C,14)
    [wing(s,.72,.95,1.15,1.35,2,6,7,tilt=25,zs=.42) for s in(1,-1)]; grp(Tr(.98,0,.72)@Rot(105,'Y') if op else Tr(.80,0,1.55)@Rot(90,'Y'),dish,.30 if op else .30,.2,8); rod('Dish arm',(.78,0,.62),(.90,0,.70),.03,S,C,12) if op else None
def radar():
    """all-weather satellite: long flat radar face"""
    bus(.62,.70,.36,2.7); W=[(-1.0)]
    def face(n):
        box('Radar panel',-.62,.62,0,1.55,-.03,.03,P,C,.006); cubes('Radar tile',[(-.60+i*.2+.006,-.60+(i+1)*.2-.006,.03+j*.149+.005,.03+(j+1)*.149-.005,.03,.037) for i in range(6) for j in range(10)],G2); cubes('Radar rib',[(-.6,.6,y-.015,y+.015,-.09,-.03) for y in(.2,.78,1.35)]+[(x-.015,x+.015,.05,1.5,-.07,-.03) for x in(-.35,.35)],S); [rod('Hinge',(x-.05,1.56,-.02),(x+.05,1.56,-.02),.022,S,C,10) for x in(-.4,.4)]
    if op:
        for s in(1,-1):
            for i in range(3): grp(Tr(.86,0,1.75)@Rot(90,'Y')@(Rot(180,'Z') if s<0 else Rot(0,'Z'))@Tr(0,.02+i*1.58,0),face,i)
            for q in(1,-1): rod('Strut',(.55,s*.68,1.75+q*.5),(.80,s*3.1,1.75+q*.45),.022,S,C,10)
        [rod('Mount',(.6,yy,1.75+q*.4),(.83,yy,1.75+q*.4),.03,S,C,12) for yy in(-.45,.45) for q in(1,-1)]
    else:
        for s in(1,-1):
            for i in range(3): grp(Tr(s*(.72+i*.14),0,.75)@(Rot(180,'Z') if s<0 else Rot(0,'Z'))@Rot(90,'Z')@Rot(90,'X'),face,i)
    [grp(Tr(0,s*.55,2.7)@(Rot(s*-0,'X')),lambda:rod('Mast foot',(0,0,0),(0,0,.18),.05,S,C,16)) for s in(1,-1)]
    [wing(s,.70,2.45 if op else 0,1.0,1.7,2,5,8,yoke=.6,tilt=-35,zs=.6) for s in(1,-1)]; grp(Tr(-.25,0,2.84)@Rot(-25,'Y'),dish,.27,.17,8)
def relay():
    """link satellite: umbrella dish, two smaller ones, long arrays"""
    bus(.70,.70,.36,1.75); grp(Tr(0,0,1.95),umbrella,2.6 if op else 2.6,1.7); [wing(s,.70,1.05,1.15,1.3,4 if op else 4,6,7,tilt=15,zs=.42) for s in(1,-1)]
    for s in(1,-1): grp(Tr(s*1.35,0,1.35)@Rot(s*62,'Y') if op else Tr(s*.80,0,1.05)@Rot(s*90,'Y'),dish,.50 if op else .50,.33,10); rod('Dish arm',(s*.70,0,1.2),(s*(1.26 if op else .74),0,1.31 if op else 1.05),.035,S,C,14)
def nav():
    """position satellite: a bed of spiral aerials"""
    bus(.78,.72,.36,1.55); box('Aerial deck',-.80,.80,-.74,.74,1.55,1.60,P,C,.01); [grp(Tr(r*math.cos(a),r*math.sin(a),1.60),helix,.085,.62) for r,n,o in((.20,4,.785),(.56,8,.39)) for a in[o+i*2*math.pi/n for i in range(n)]]; [wing(s,.72,1.0,1.1,1.05,3,6,6,tilt=20,zs=.45) for s in(1,-1)]
    [box('Clock housing',-.30+i*.32,-.05+i*.32,.735,.80,1.22,1.45,G2,C,.01) for i in range(2)]; rod('UHF mast',(-.70,.62,1.6),(-.70,.62,2.35),.012,S,C,8); grp(Tr(.88,0,.72)@Rot(90,'Y'),dish,.22,.15,6)
def watch():
    """launch warning satellite: heat telescope on a gimbal under a sunshade"""
    bus(.72,.70,.36,1.5); turn('Turntable',[(1.5,0),(1.5,.50),(1.60,.50),(1.60,.42),(1.66,.42),(1.66,0)],(0,0,0),'z',S,C,60); [box('Fork',-.16,.16,*sorted((s*.47,s*.53)),1.62,2.35,G2,C,.02) for s in(1,-1)]; [rod('Trunnion',(0,s*.40,2.2),(0,s*.58,2.2),.09,S,C,24) for s in(1,-1)]
    def eyeb():
        turn('Heat telescope',[(-.55,0),(-.55,.30),(-.45,.40),(.55,.42),(1.25,.52),(1.25,.49),(.55,.385),(.1,.36),(.1,0)],(0,0,0),'z',F,C,72); turn('Heat mirror',[(.11,0),(.11,.355),(.2,.35),(.15,.0)],(0,0,0),'z',BS,C,48); [turn('Shade ring',[(z,r),(z,r+.03),(z+.035,r+.03),(z+.035,r),(z,r)],(0,0,0),'z',S,C,72) for z,r in((.52,.41),(.86,.455),(1.2,.505))]; [box('Cold plate',-.32,.32,*sorted((s*.0,s*.02)),-.95,-.5,P,C) for s in(1,)]; [rod('Cooler',(.12*s,.1,-.8),(.12*s,.1,-.5),.05,S,C,16) for s in(1,-1)]
    grp(Tr(0,0,2.45)@(Rot(38,'Y') if op else Rot(0,'Y')),eyeb); [wing(s,.70,.95,1.1,1.25,3,6,7,tilt=20,zs=.4) for s in(1,-1)]; grp(Tr(-1.1,0,1.3)@Rot(-70,'Y') if op else Tr(-.80,0,1.0)@Rot(-90,'Y'),dish,.38 if op else .38,.25,8); rod('Dish arm',(-.7,0,1.15),(-1.0,0,1.27),.03,S,C,12) if op else None
def scout():
    """small inspector: cameras, a grapple-free nose, many little jets"""
    bus(.42,.42,.30,1.15); box('Camera shelf',-.36,.36,-.36,.36,1.15,1.20,P,C,.01)
    for x,y,r in((.17,.12,.13),(-.17,.12,.075),(.17,-.19,.06)): turn('Camera',[(1.2,0),(1.2,r),(1.2+r*2.6,r),(1.2+r*2.6,r*.86),(1.2+r*1.9,r*.8),(1.2+r*1.9,0)],(x,y,0),'z',F,C,36); turn('Lens',[(1.2+r*1.9,0),(1.2+r*1.9,r*.8),(1.2+r*2.15,0)],(x,y,0),'z',GL,C,36)
    box('Range finder',-.26,-.08,-.28,-.10,1.2,1.36,G2,C,.015); [turn('Range lens',[(1.36,0),(1.36,.03),(1.375,.03),(1.375,0)],(-.17+q,-.19,0),'z',GL,C,20) for q in(-.04,.04)]; [turn('Lamp',[(1.2,0),(1.2,.045),(1.27,.06),(1.27,0)],(x,y,0),'z',BS,C,20) for x,y in((-.3,.3),(.31,-.31))]
    [wing(s,.42,.75,.72,.72,2,4,4,yoke=.4,tilt=0,zs=.36) for s in(1,-1)]
    for sx in(1,-1):
        for sy in(1,-1): grp(Tr(sx*.44,sy*.36,1.05)@Rot(90*sx,'Y'),jet,.026); grp(Tr(sx*.36,sy*.44,1.05)@Rot(-90*sy,'X'),jet,.026)
    rod('Aerial',(-.33,0,1.2),(-.33,0,1.75),.008,S,C,8)
if __name__=='__main__':
    for i,(n,f) in enumerate((('Eye',eye),('Radar',radar),('Relay',relay),('Nav',nav),('Watch',watch),('Scout',scout))):
        C=n; f(); O=[o for o in COL[n].objects]; V=[v.co for o in O for v in o.data.vertices]; bad=0
        for o in O:
            bm=bmesh.new(); bm.from_mesh(o.data); bad+=sum(not e.is_manifold for e in bm.edges); bm.free()
        print('SAT',n,'radius %.2f height %.2f span %.1f'%(max(math.hypot(v.x,v.y) for v in V),max(v.z for v in V),max(v.y for v in V)-min(v.y for v in V)),'low %.2f'%min(v.z for v in V),'faces',sum(len(o.data.polygons) for o in O),'open',bad,flush=True)
    bpy.ops.wm.save_as_mainfile(filepath='D:/KSP_Dev/blender/sats/'+('open' if op else 'shut')+'.blend')
