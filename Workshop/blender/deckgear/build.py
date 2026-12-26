# deck gear for the carrier, shapes. 1 unit = 1 m, z up, deck 0, front +x. Each in its own collection.
import sys; sys.path.insert(0,'D:/KSP_Dev/blender/strato2'); from tools import *
Tr=lambda *p:Matrix.Translation(p); Rot=lambda a,ax:Matrix.Rotation(math.radians(a),4,ax); C='x'
B=mat('gear body',(.44,.455,.47),.5); B2=mat('gear panel',(.30,.31,.33),.55); K=mat('gear dark',(.045,.05,.055),.6); T=mat('gear tyre',(.03,.03,.033),.85); GL=mat('gear glass',(.03,.05,.07),.08); LP=mat('gear lamp',(.8,.8,.75),.2)
def grp(M,f,*a):
    old=set(bpy.data.objects); f(*a)
    for o in set(bpy.data.objects)-old: o.data.transform(M@o.matrix_world); o.matrix_world=Matrix.Identity(4)
def prism(n,P,y0,y1,m,bev=.03):
    """side outline (x,z) drawn across the width"""
    bm=bmesh.new(); a=[bm.verts.new((x,y0,z)) for x,z in P]; b=[bm.verts.new((x,y1,z)) for x,z in P]; k=len(P); bm.faces.new(a); bm.faces.new(b[::-1]); [bm.faces.new((a[i],b[i],b[(i+1)%k],a[(i+1)%k])) for i in range(k)]; bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
    if bev: bmesh.ops.bevel(bm,geom=bm.edges[:],offset=bev,segments=2,profile=.6,affect='EDGES',clamp_overlap=True)
    return done(bm,n,m,C,35)
def wheel(x,y,r,w):
    s=1 if y>0 else -1; turn('Tyre',[(-w/2,r*.58),(-w/2,r*.88),(-w*.36,r),(w*.36,r),(w/2,r*.88),(w/2,r*.58),(-w/2,r*.58)],(x,y,r),'y',T,C,36,40); turn('Rim',[(-w*.42,0),(-w*.42,r*.6),(w*.42,r*.6),(w*.42,r*.5),(w*.25,r*.42),(w*.28,r*.16),(w*.44,r*.13),(w*.44,0)] if s>0 else [(-w*.44,0),(-w*.44,r*.13),(-w*.28,r*.16),(-w*.25,r*.42),(-w*.42,r*.5),(-w*.42,r*.6),(w*.42,r*.6),(w*.42,0)],(x,y,r),'y',B2,C,24)
    [rod('Nut',(x+r*.27*math.cos(a),y+s*w*.2,r+r*.27*math.sin(a)),(x+r*.27*math.cos(a),y+s*w*.31,r+r*.27*math.sin(a)),r*.05,S,C,6) for a in[i*math.pi/3 for i in range(6)]]
def lamp(x,y,z,d=1,r=.07): turn('Lamp',[(-.05,0),(-.05,r*1.15),(.02,r*1.15),(.02,r),(.0,0)] if d>0 else [(0,0),(-.02,r),(-.02,r*1.15),(.05,r*1.15),(.05,0)],(x,y,z),'x',B2,C,20); turn('Lens',[(.001*d,0),(.02*d,r*.95),(.035*d,0)],(x,y,z),'x',LP,C,20)
def seat(x,y,z): box('Seat',x-.24,x+.24,y-.24,y+.24,z,z+.12,K,C,.04); box('Seat back',x-.30,x-.20,y-.24,y+.24,z+.10,z+.62,K,C,.04); [rod('Seat post',(x,y+q,z-.16),(x,y+q,z),.03,S,C,8) for q in(-.12,.12)]
def steer(x,y,z): rod('Column',(x+.16,y,z-.45),(x,y,z),.025,K,C,10); grp(Tr(x,y,z)@Rot(-22,'Y'),lambda:(turn('Wheel rim',[(-.014,.165),(0,.18),(.014,.165),(0,.15),(-.014,.165)],(0,0,0),'z',K,C,28),[rod('Spoke',(0,0,0),(.165*math.cos(a),.165*math.sin(a),0),.011,K,C,8) for a in(0,2.1,4.2)]))
def louvre(x0,x1,y,z0,z1,n,s): [box('Louvre',x0,x1,*sorted((y,y+s*.02)),z0+(z1-z0)*i/n,z0+(z1-z0)*(i+.55)/n,K,C) for i in range(n)]
def tug():
    """low tow tractor"""
    prism('Body',[(-1.62,.30),(-1.70,.42),(-1.70,.78),(-1.55,.86),(.10,.86),(.22,.98),(1.45,.94),(1.66,.80),(1.66,.38),(1.55,.28)],-.86,.86,B,.045); [box('Arch',x-.44,x+.44,s*.64 if s>0 else -.90,.90 if s>0 else -.64,.0,.70,K,'cut') and boo(bpy.data.objects['Body'],bpy.data.objects['Arch']) for x in(1.02,-1.02) for s in(1,-1)]
    [wheel(x,s*.74,.33,.27) for x in(1.02,-1.02) for s in(1,-1)]; box('Cockpit well',-.72,.10,-.62,.62,.62,.90,K,'cut'); boo(bpy.data.objects['Body'],bpy.data.objects['Cockpit well']); seat(-.45,.30,.66); box('Dash',.06,.16,-.02,.62,.84,1.06,K,C,.02); steer(-.06,.30,1.08); box('Tool locker',-1.60,-.80,-.70,.70,.85,1.04,B2,C,.03); [box('Locker lid line',-1.21,-1.19,-.70,.70,1.035,1.045,K,C)]
    [louvre(.45,1.25,s*.858,.52+.22,.86,4,s) for s in(1,-1)]; box('Grille',1.655,1.68,-.45,.45,.45,.74,K,C); [lamp(1.675,s*.64,.62) for s in(1,-1)]; box('Front bumper',1.66,1.78,-.80,.80,.30,.42,K,C,.03); box('Rear plate',-1.80,-1.68,-.55,.55,.34,.66,S,C,.02); rod('Hitch pin',(-1.92,0,.36),(-1.92,0,.68),.035,S,C,14); [box('Hitch jaw',-1.98,-1.78,-.12,.12,z,z+.05,S,C,.012) for z in(.42,.56)]; rod('Beacon post',(-1.4,.55,1.03),(-1.4,.55,1.35),.018,S,C,8); turn('Beacon',[(1.35,0),(1.35,.06),(1.45,.055),(1.48,0)],(-1.4,.55,0),'z',LP,C,16); [box('Tread plate',.35,1.35,s*.35-.22,s*.35+.22,.965,.985,B2,C) for s in(1,-1)]
def fire():
    """deck fire truck: tank, two nozzles, hose reels"""
    prism('Body',[(-1.95,.42),(-1.95,.95),(1.75,.95),(2.05,.72),(2.05,.42)],-.88,.88,B,.04); [box('Arch',x-.46,x+.46,*((.62,.92) if s>0 else (-.92,-.62)),0,.74,K,'cut') and boo(bpy.data.objects['Body.001'] if 'Body.001' in bpy.data.objects else bpy.data.objects['Body'],bpy.data.objects['Arch']) for x in(1.18,-1.22) for s in(1,-1)]
    [wheel(x,s*.76,.36,.28) for x in(1.18,-1.22) for s in(1,-1)]; turn('Foam tank',[(-1.85,0),(-1.85,.34),(-1.72,.46),(-.38,.46),(-.25,.34),(-.25,0)],(0,0,1.34),'x',B,C,48); [turn('Tank band',[(x,.455),(x,.478),(x+.06,.478),(x+.06,.455),(x,.455)],(0,0,1.34),'x',S,C,48) for x in(-1.5,-.68)]; [box('Tank cradle',x,x+.10,-.46,.46,.94,1.14,B2,C,.015) for x in(-1.52,-.70)]; rod('Filler',(-1.05,0,1.78),(-1.05,0,1.90),.13,S,C,20)
    for s in(1,-1): turn('Hose reel',[(-.10,.0),(-.10,.27),(-.07,.27),(-.07,.13),(.07,.13),(.07,.27),(.10,.27),(.10,0)],(-1.05,s*.72,1.22),'y',B2,C,32); [turn('Hose',[(q-.022,.20),(q,.222),(q+.022,.20),(q,.178),(q-.022,.20)],(-1.05,s*.72,1.22),'y',K,C,32) for q in(-.045,0,.045)]
    seat(.12,.36,.96); seat(.12,-.36,.96); steer(.52,.36,1.36); prism('Cowl',[(.55,.94),(.62,1.26),(.80,1.30),(1.70,1.06),(1.74,.94)],-.72,.72,B,.03); [rod('Roll bar',(-.12,s*.72,.95),(-.12,s*.66,2.0),.035,S,C,12) for s in(1,-1)]; rod('Roll bar top',(-.12,-.68,2.0),(-.12,.68,2.0),.035,S,C,12)
    def gun(): turn('Turret foot',[(0,0),(0,.14),(.06,.14),(.10,.08),(.18,.08),(.18,0)],(0,0,0),'z',S,C,24); rod('Nozzle',(-.12,0,.24),(.62,0,.34),.05,S,C,18,.035); turn('Muzzle',[(.60,0),(.60,.045),(.74,.07),(.74,.055),(.62,0)],(0,0,.32),'x',K,C,20)
    grp(Tr(1.30,0,1.14),gun); grp(Tr(-.12,0,2.02)@Rot(-8,'Y'),gun); [lamp(2.06,s*.62,.66) for s in(1,-1)]; box('Bumper',2.04,2.18,-.86,.86,.34,.50,K,C,.03); [rod('Extinguisher',(-.02,s*.80,.98),(-.02,s*.80,1.45),.075,B2,C,18) for s in(1,-1)]
def crane():
    """crash crane: lifts a wrecked jet off the deck"""
    prism('Frame',[(-3.3,.75),(-3.3,1.45),(3.2,1.45),(3.3,1.2),(3.3,.75)],-1.0,1.0,B,.05); [wheel(x,s*1.32,.78,.58) for x in(2.15,-2.15) for s in(1,-1)]; [rod('Axle',(x,-1.1,.78),(x,1.1,.78),.16,K,C,18) for x in(2.15,-2.15)]; prism('Engine house',[(-3.2,1.44),(-3.2,2.35),(-3.0,2.5),(-1.35,2.5),(-1.25,2.35),(-1.25,1.44)],-.92,.92,B,.05); [louvre(-3.0,-1.5,s*.918,1.65,2.25,7,s) for s in(1,-1)]; rod('Exhaust',(-2.6,.6,2.45),(-2.6,.6,3.15),.07,K,C,16)
    prism('Cab',[(-.95,1.44),(-.95,2.95),(-.75,3.05),(.25,3.05),(.62,2.25),(.62,1.44)],.25,1.0,B,.035); box('Side glass',-.72,.18,.995,1.012,2.2,2.88,GL,C); grp(Tr(.445,.625,2.66)@Rot(-25,'Y'),lambda:box('Front glass',-.01,.012,-.31,.31,-.36,.36,GL,C)); box('Inner glass',-.72,.18,.238,.255,2.2,2.88,GL,C)
    [box('Boom post',-1.15,-.65,s*.45-.12-.1,s*.45+.12-.1,1.44,3.35,B2,C,.04) for s in(-1,.45)]; M=Tr(-.9,-.25,3.2)@Rot(-24,'Y')
    def boom():
        L,w0,w1,h0,h1=8.2,.34,.16,.42,.17; P=lambda t,a,b:Vector((L*t,a*(w0+(w1-w0)*t),b*(h0+(h1-h0)*t)))
        for a in(1,-1):
            for b in(1,-1): rod('Chord',P(0,a,b),P(1,a,b),.055,B,C,10)
        n=9
        for i in range(n):
            for a,b,c,d in((1,1,1,-1),(-1,1,-1,-1),(1,1,-1,1),(1,-1,-1,-1)): rod('Lattice',P(i/n,a,b),P((i+1)/n,c,d),.026,B2,C,8); rod('Lattice',P((i+1)/n,a,b),P((i+1)/n,c,d),.022,B2,C,8)
        turn('Head wheel',[(-.05,0),(-.05,.24),(0,.20),(.05,.24),(.05,0)],(L+.12,0,.0),'y',S,C,32); [box('Head cheek',L-.15,L+.28,s*.09-.015,s*.09+.015,-.2,.2,B2,C,.01) for s in(1,-1)]
    grp(M,boom); tip=M@Vector((8.34+.22,0,0)); rod('Cable',tip,(tip.x,tip.y,2.6),.022,K,C,8); box('Hook block',tip.x-.16,tip.x+.16,tip.y-.10,tip.y+.10,2.12,2.6,B2,C,.04); h=[(tip.x+.17*math.sin(a),tip.y,1.92+.17*math.cos(a)) for a in[i*math.pi/8 for i in range(12)]]; [rod('Hook',a,b,.035,S,C,10) for a,b in zip(h,h[1:])]; rod('Hook shank',(tip.x,tip.y,2.08),(tip.x,tip.y,2.14),.04,S,C,10)
    for s in(1,-1): a=Vector((1.9,-.25+s*.42,1.4)); b=M@Vector((3.6,s*.28,-.30)); rod('Ram',a,a.lerp(b,.58),.10,B2,C,18); rod('Ram rod',a.lerp(b,.5),b,.055,BS,C,14)
    box('Counterweight',-3.75,-3.25,-.95,.95,.80,1.75,B2,C,.06); [lamp(3.31,s*.75,1.05,1,.10) for s in(1,-1)]; [box('Step',-.7,.3,1.0,1.18,z,z+.04,S,C) for z in(1.02,1.40)]
def cart():
    """bomb trolley with four stores... shapes only"""
    [rod('Rail',(-1.25,s*.36,.42),(1.25,s*.36,.42),.045,B,C,12) for s in(1,-1)]; [rod('Cross',(x,-.36,.42),(x,.36,.42),.035,B,C,10) for x in(-1.1,-.4,.4,1.1)]; [wheel(x,s*.50,.19,.13) for x in(-.95,.95) for s in(1,-1)]; [rod('Axle',(x,-.45,.19),(x,.45,.19),.03,S,C,10) for x in(-.95,.95)]; [rod('Leg',(x,s*.36,.2),(x,s*.36,.42),.03,S,C,8) for x in(-.95,.95) for s in(1,-1)]
    for y in(-.25,.25):
        turn('Store',[(-1.15,0),(-1.15,.06),(-.7,.13),(.55,.14),(.95,.09),(1.18,0)],(0,y,.64),'x',B2,C,32); [grp(Tr(-.98,y,.64)@Rot(45+90*k,'X'),lambda:box('Fin',-.16,.14,-.008,.008,.05,.21,B2,C)) for k in range(4)]; [box('Saddle',x-.04,x+.04,y-.13,y+.13,.44,.53,K,C,.01) for x in(-.5,.45)]
    rod('Draw bar',(1.25,0,.42),(2.0,0,.34),.028,S,C,10); turn('Draw ring',[(-.02,.05),(0,.07),(.02,.05),(0,.03),(-.02,.05)],(2.06,0,.34),'z',S,C,20)
def power():
    """starting cart: feeds a parked jet with current and air"""
    prism('Case',[(-1.05,.34),(-1.05,1.18),(-.92,1.30),(.85,1.30),(1.05,1.05),(1.05,.34)],-.62,.62,B,.04); [wheel(x,s*.56,.24,.18) for x in(-.68,.68) for s in(1,-1)]; [louvre(-.85,.0,s*.62,.62,1.1,6,s) for s in(1,-1)]; box('Control panel',.15,.72,.615,.64,.72,1.12,K,C); [rod('Dial',(.26+.17*i,.635,.98),(.26+.17*i,.655,.98),.055,S,C,18) for i in range(3)]; rod('Exhaust',(-.6,0,1.28),(-.6,0,1.52),.09,K,C,18); p=[(1.05+.0,.2,.62),(1.25,.2,.5),(1.4,.22,.2),(1.7,.3,.08),(2.3,.2,.08),(2.7,-.2,.08),(2.4,-.45,.08),(1.8,-.35,.08),(1.45,-.45,.09)]; [rod('Cable',a,b,.045,K,C,10) for a,b in zip(p,p[1:])]; rod('Tow bar',(-1.05,0,.38),(-1.7,0,.3),.03,S,C,10)
def edge():
    """deck edge: walkway, net frames, raft barrels, whip aerial, hose box"""
    box('Walkway',-3,3,-.05,-1.15,-1.0,-.94,B2,C); [box('Grating',-3+i*.25,-2.985+i*.25,-1.13,-.07,-.94,-.925,K,C) for i in range(25)]; [rod('Post',(x,-1.12,-.95),(x,-1.12,.10),.022,S,C,8) for x in(-3,-1.8,-.6,.6,1.8,3)]; [rod('Hand rail',(-3,-1.12,z),(3,-1.12,z),.018,S,C,8) for z in(-.6,-.25,.10)]
    [rod('Bracket',(x,-.05,-1.7),(x,-1.1,-1.0),.04,B2,C,8) for x in(-2.4,0,2.4)]
    for x in(-2.35,-1.25): turn('Raft barrel',[(-.48,0),(-.48,.20),(-.42,.26),(-.02,.26),(0,.275),(.02,.26),(.42,.26),(.48,.20),(.48,0)],(x,-.42,-.62),'x',LP,C,32); [box('Raft cradle',x+q-.03,x+q+.03,-.66,-.18,-.94,-.80,B2,C,.01) for q in(-.25,.25)]
    box('Hose box',.35,1.05,-.42,-.10,-.94,-.05,B,C,.03); turn('Hose wheel',[(-.05,0),(-.05,.24),(.05,.24),(.05,0)],(.70,-.44,-.45),'y',K,C,32); rod('Aerial foot',(2.2,-.7,-.94),(2.2,-.7,-.45),.07,B2,C,14); rod('Whip aerial',(2.2,-.7,-.45),(2.2,-1.0,5.2),.028,K,C,8,.008)
    for i in range(6): x=-3+i*1.0; rod('Net arm',(x+.5,-1.15,-1.02),(x+.5,-2.35,-.72),.028,S,C,8)
    rod('Net rail',(-3,-2.35,-.72),(3,-2.35,-.72),.024,S,C,8); [rod('Net',(-3+i*.3,-1.16,-1.0),(-3+i*.3,-2.35,-.72),.007,K,C,5) for i in range(21)]; [rod('Net',(-3,-1.16-1.19*k/5,-1.0+.28*k/5),(3,-1.16-1.19*k/5,-1.0+.28*k/5),.007,K,C,5) for k in range(5)]
for n,f in(('Tug',tug),('Fire',fire),('Crane',crane),('Cart',cart),('Power',power),('Edge',edge)):
    C=n; f(); O=list(COL[n].objects); V=[v.co for o in O for v in o.data.vertices]; bad=0
    for o in O: bm=bmesh.new(); bm.from_mesh(o.data); bad+=sum(not e.is_manifold for e in bm.edges); bm.free()
    print('GEAR',n,'size',' x '.join('%.1f'%(max(v[i] for v in V)-min(v[i] for v in V)) for i in range(3)),'faces',sum(len(o.data.polygons) for o in O),'open',bad,flush=True)
bpy.ops.wm.save_as_mainfile(filepath='D:/KSP_Dev/blender/deckgear/quick.blend')
