import sys,os; H=os.path.dirname(os.path.abspath(__file__)); src=open(H+'/export.py').read(); exec(src[:src.index('# ---------------- truck body')])
# ---------------- truck body
bpy.ops.wm.open_mainfile(filepath=H+'/mil.blend'); f=PART((0,0,1.1)); m=begin('TruckMil')
for g,i in(('Cab',0),('LampF',1),('LampR',2)): m.node(g); m.n+=m.mesh(M(g),f,i); m.end()
hull(m,'col_cab',['Cab'],f,lambda c:c.y>-.105 and 1.11<c.z<2.93 and abs(c.x)<.985 and c.y<2.08)
m.boxc('col_front',(0,2.05,.84),(1.9,.24,.40),f); m.boxc('col_frame',(0,-.5,.89),(.76,4.7,.19),f); m.boxc('col_engine',(0,1.2,.92),(.9,1.45,.40),f)
[m.boxc('col_box',(s*.74,-.475,.86),(.42,.40,.52),f) for s in(1,-1)]; [m.boxc('col_step',(s*.93,.90,.74),(.16,.36,.27),f) for s in(1,-1)]
FW=json.load(open(H+'/mil.json'))['FW']; m.boxc('col_plate',(FW[0],FW[1],1.0),(.6,.7,.10),f); m.node('hitchNode',f(FW),look((0,0,-1),(0,1,0))); m.end()
for s,n in((-1,'Left'),(1,'Right')):
    q=look((-s,0,0),(0,0,-1)); m.caps('airlock'+n,f((s*1.36,1.12,1.62)),q,.30,.76,'Airlock'); m.caps('ladder'+n,f((s*1.16,.90,1.15)),q,.25,1.9,'Ladder')
for s in(1,-1): m.light('headlight',f((s*.71,2.2,1.36)),look((0,1,.07),(0,0,-1)),1.6,60,(1,.95,.82,1),62)
m.light('cabGlow',f((0,1.75,3.03)),look((0,1,0),(0,0,-1)),.5,4,(1,.8,.5,1),0); m.mats('Mil',2); m.save('TruckMil')
# ---------------- wheel
m=begin('MilWheel'); m.node('hub'); m.n+=m.mesh(M('hub'),UP); m.boxc('hubCollider',(.10,0,0),(.12,.12,.12),UP,26); m.end()
m.node('suspensionPivot'); m.node('SteeringPivot'); m.node('WheelPivot'); m.node('wheel'); m.n+=m.mesh(M('wheel'),UP); m.end(); m.end(); m.end(); m.end()
m.node('WheelCollider',layer=27); m.I(29); m.F(5,.50,0,0,0,0,3,.5,.05,.4,1,.8,.5,1,.2,1,.5,.75,1); m.end(); m.mats('Mil',0); m.save('MilWheel')
