import sys,os; exec(open(os.path.dirname(os.path.abspath(__file__))+'/base.py').read())
# hull: y, centre z, half width, height up, height down, squareness. Hold 2.7 m wide, 2.7 m high, 8.5 m long
K=[(9.6,1.55,.10,.10,.10,2.2),(9.3,1.56,.55,.42,.40,2.3),(8.6,1.66,1.02,.80,.72,2.5),(7.6,1.95,1.42,1.32,1.12,2.8),(6.6,2.15,1.62,1.72,1.42,3.4),(5.2,2.25,1.68,1.80,1.58,4.4),(1,2.25,1.68,1.80,1.58,4.6),(-3.2,2.25,1.68,1.80,1.58,4.6),(-5.0,2.55,1.60,1.55,1.45,3.8),(-7.0,3.10,1.18,1.08,1.05,2.9),(-9.2,3.55,.70,.72,.68,2.5),(-11.4,3.88,.48,.55,.52,2.4),(-12.8,4.05,.38,.46,.44,2.3)]
R=[ring(r[0],0,r[1],max(.05,r[2]),max(.05,r[3]),max(.05,r[4]),r[5],48) for r in spline(K,5)]; h=loft(R,'hull')
# sponsons, engine deck and pylon belong to the same skin
for s in(1,-1):
    boo(h,loft([ring(y,s*x,z,w,a,b,2.8,28) for y,x,z,w,a,b in spline([(4.3,1.55,1.18,.10,.12,.12),(3.7,1.72,1.18,.62,.44,.42),(2.6,1.80,1.20,.92,.56,.54),(-2.4,1.80,1.20,.92,.56,.54),(-3.9,1.72,1.24,.62,.42,.40),(-4.9,1.5,1.30,.12,.12,.12)],4)],'sp'),'UNION')
    boo(h,loft([ring(y,s*x,z,w,a,b,2.4,28) for y,x,z,w,a,b in spline([(3.6,1.05,4.28,.50,.50,.52),(2.6,1.12,4.32,.62,.60,.62),(.2,1.12,4.32,.60,.58,.62),(-1.6,1.16,4.28,.46,.46,.5),(-2.4,1.22,4.24,.36,.36,.38)],4)],'en'),'UNION')
boo(h,loft([ring(y,0,z,w,a,b,2.7,28) for y,z,w,a,b in spline([(5.0,3.95,.30,.10,.3),(4.0,4.15,.80,.42,.5),(2.2,4.35,.95,.80,.7),(-.2,4.35,.92,.82,.7),(-2.6,4.2,.72,.62,.6),(-5.0,3.95,.30,.20,.4)],4)],'deck'),'UNION')
fin=[(-10.9,4.1),(-12.0,4.35),(-14.35,7.55),(-13.15,7.65),(-12.6,7.35)]; boo(h,prism([(y,z) for y,z in[(-10.6,4.15),(-13.0,3.75),(-14.7,7.35),(-13.35,7.6)]],'x',-.17,.17,'fin',bev=.10,seg=3),'UNION')
print(edges(h))
# cuts: hold, ramp opening, crew doors, gun windows, wheel wells, intakes, exhausts
boo(h,box((0,.55,2.18),(2.72,9.4,2.72),bev=.12),id='inner')
boo(h,loft([[(-w,y,b),(w,y,b),(w,y,t),(-w,y,t)] for y,w,b,t in((-3.6,1.30,.70,3.54),(-5.4,1.05,1.0,3.50),(-6.4,.80,1.35,3.40),(-7.1,.62,1.70,2.75))],'cut',smooth=0),id='inner')
for s in(1,-1):
    boo(h,box((s*1.6,4.35,2.35),(.8,1.15,1.75),bev=.10),id='inner'); boo(h,box((s*1.6,-1.5,2.62),(.8,.95,.85),bev=.10),id='inner')
    boo(h,box((s*2.2,-1.75,.85),(.62,1.75,.75),bev=.05),id='dark'); boo(h,cyl((s*1.05,3.75,4.28),(s*1.08,2.9,4.30),.36,'dark'),id='dark'); boo(h,cyl((s*1.25,-2.7,4.24),(s*1.18,-1.5,4.27),.28,'dark'),id='dark')
boo(h,box((0,6.75,.75),(.74,1.3,.7),bev=.05),id='dark')
# glazing: panes let into the nose, following the skin
g=loft([ring(r[0],0,r[1],max(.05,r[2])+.012,max(.05,r[3])+.012,max(.05,r[4])+.012,r[5],48) for r in spline(K,5)],'glass','glass')
def panes(cuts):
    c=None
    for q in cuts: c=q if c is None else boo(c,q,'UNION')
    return c
A=[prism([(7.05,2.62),(8.62,1.95),(9.0,2.02),(7.75,3.18),(6.95,3.52)],'x',a,b,bev=.03) for a,b in((.05,1.02),(-1.02,-.05))]
B=[prism([(5.72,2.42),(6.88,2.42),(6.78,3.30),(5.72,3.40)],'x',a,b,bev=.03) for a,b in((1.0,2.2),(-2.2,-1.0))]+[prism([(6.98,2.42),(7.9,1.98),(8.35,1.92),(7.2,2.92),(6.90,3.18)],'x',a,b,bev=.03) for a,b in((1.08,2.2),(-2.2,-1.08))]+[prism([(7.7,1.25),(8.5,1.32),(8.45,1.72),(7.7,1.80)],'x',a,b,bev=.03) for a,b in((.72,2.2),(-2.2,-.72))]
boo(g,panes(A+B),'INTERSECT'); smooth(g,40); smooth(h,38)
for s in(1,-1):
    for y in(2.6,1.2,-.2): cyl((s*1.62,y,2.95),(s*1.70,y,2.95),.23,'dark',28); cyl((s*1.62,y,2.95),(s*1.712,y,2.95),.18,'glass',28)
# hold: floor rollers, ramp down
for x in(-.95,-.35,.35,.95): box((x,.5,.845),(.10,8.6,.03),'metal',.004)
box((0,-5.05,.36),(1.96,3.35,.12),'body',.03,(-15.5,0,0)); [box((x,-5.05,.44),(.10,3.2,.03),'metal',.004,(-15.5,0,0)) for x in(-.75,-.3,.3,.75)]
# landing gear: twin wheels, nose and sponsons
for s in(1,-1):
    cyl((s*2.2,-1.75,1.05),(s*2.2,-1.75,.42),.085); cyl((s*1.97,-1.75,.42),(s*2.43,-1.75,.42),.06); [wheel((s*2.2+q*.17,-1.75,.42),.42,.22) for q in(1,-1)]
    wheel((s*.16,6.75,.34),.34,.18)
cyl((0,6.75,.34),(0,6.75,1.1),.075)
# probe, sling hooks, sensor ball, lamps
cyl((.95,7.6,1.30),(1.02,12.2,1.42),.065,'body'); cyl((1.02,12.2,1.42),(1.02,12.75,1.43),.10,'metal',20,.05)
for y in(3.2,.4,-2.4): cyl((0,y,.68),(0,y,.42),.05); bm=bmesh.new(); bmesh.ops.create_cone(bm,cap_ends=True,segments=4,radius1=.02,radius2=.13,depth=.2); o=obj(bm,'hook','mark',0); o.location=(0,y,.34)
bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=24,v_segments=16,radius=.27); o=obj(bm,'eye','dark'); o.location=(0,8.55,.80); cyl((0,8.72,.80),(0,8.84,.80),.12,'glass')
# main rotor: seven blades with swept tips, seven arms
Z=6.05; Y=1.0; cyl((0,Y,5.0),(0,Y,Z),.26,'metal'); cyl((0,Y,Z-.18),(0,Y,Z+.16),.55,'dark',28,.46); cyl((0,Y,Z+.16),(0,Y,Z+.42),.34,'body',28,.14)
for k in range(7):
    a=2*math.pi*k/7+.24; M=Matrix.Translation((0,Y,Z))@Matrix.Rotation(a,4,'Z'); o=box((0,0,0),(.9,.22,.16),'dark',.03); o.matrix_world=M@Matrix.Translation((.85,0,0)); bm=bmesh.new(); S=[]
    for r,c,off,dr in((1.25,.34,0,0),(1.9,.72,0,0),(5.5,.72,0,-.10),(8.6,.72,0,-.24),(9.4,.62,-.16,-.30),(9.9,.34,-.42,-.36)): S.append([bm.verts.new((r,off+c*u,dr+c*w)) for u,w in((.30,0),(.12,.055),(-.25,.045),(-.70,.004),(-.25,-.025),(.12,-.045))])
    for p,q in zip(S,S[1:]): [bm.faces.new((p[i],p[(i+1)%6],q[(i+1)%6],q[i])) for i in range(6)]
    bm.faces.new(S[0]); bm.faces.new(S[-1]); o=obj(bm,'blade','dark',30); o.matrix_world=M
# canted tail rotor on the left, tailplane on the right
T=V((-.42,-14.0,7.0)); ax=V((-1,0,.36)).normalized(); cyl((0,-13.95,6.9),T,.16,'metal'); cyl(T-ax*.12,T+ax*.12,.24,'dark')
for k in range(4): o=box((0,0,0),(1.9,.30,.05),'dark',.02); o.matrix_world=Matrix.Translation(T)@ax.to_track_quat('Z','Y').to_matrix().to_4x4()@Matrix.Rotation(math.pi/2*k+.4,4,'Z')@Matrix.Translation((1.15,0,0))
o=loft([[(x,y0+c*u,z+c*w) for u,w in((.5,0),(.25,.06),(-.2,.05),(-.5,0),(-.2,-.05),(.25,-.06))] for x,y0,c,z in((.05,-13.9,1.25,7.15),(1.2,-14.0,1.1,7.4),(2.9,-14.2,.85,7.75))],'tail')
# door guns: both windows and the ramp
def gun(p,yaw):
    M=Matrix.Translation(p)@Matrix.Rotation(math.radians(yaw),4,'Z'); n0=set(bpy.data.objects); box((0,.0,.0),(.16,.62,.18),'dark',.02); cyl((0,.3,.02),(0,1.25,.02),.045,'metal',14); cyl((0,1.16,.02),(0,1.34,.02),.062,'dark',14); box((.17,.02,-.02),(.18,.26,.26),'body',.02); cyl((0,0,-.1),(0,0,-.5),.05,'metal'); [cyl((s*.05,-.3,.03),(s*.05,-.46,.03),.018,'metal',8) for s in(1,-1)]
    bpy.context.view_layer.update(); [setattr(o,'matrix_world',M@o.matrix_world) for o in set(bpy.data.objects)-n0]
gun((1.62,-1.5,2.62),-90); gun((-1.62,-1.5,2.62),90); gun((.62,-6.15,.78),180)
kerbal(1.9,8.9); kerbal(2.6,-6.5); kerbal(-.4,-4.4,.62)
shoot('helo',[((15,17,5.5),(0,-1.6,3.0),38),((-15,-19,6.5),(0,-1.2,2.9),38),((2.2,-12.5,1.1),(0,-4,1.9),44),((32,-1.8,3.2),(0,-1.8,3.4),42)])
