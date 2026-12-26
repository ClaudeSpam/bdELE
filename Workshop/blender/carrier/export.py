import sys,os; H0=os.path.dirname(os.path.abspath(__file__)); T=H0+'/../truck'; sys.path[:0]=[H0,H0+'/..']
src=open(T+'/export.py').read(); src=src[:src.index('# ---------------- truck body')].replace("H=os.path.dirname(os.path.abspath(__file__));",f"H=r'{T}';"); exec(src)
bpy.ops.wm.open_mainfile(filepath=H0+'/carrier.blend'); f=PART((0,0,1.1)); m=begin('MissileCarrier'); LK=look((0,1,0),(0,0,-1))
for g,i in(('Cab',0),('LampF',1)): m.node(g); m.n+=m.mesh(M(g),f,i); m.end()
hull(m,'col_cab',['Cab'],f,lambda c:c.y>-.105 and 1.11<c.z<2.93 and abs(c.x)<.985 and c.y<2.08)
m.boxc('col_front',(0,2.05,.84),(1.9,.24,.40),f); m.boxc('col_engine',(0,1.2,.92),(.9,1.45,.40),f); m.boxc('col_rail',(0,.4,.89),(.76,3.2,.19),f); m.boxc('col_cabinet',(0,-.77,1.86),(1.96,.56,1.25),f); m.boxc('col_plate',(0,-.40,1.205),(2.24,.50,.07),f)
for s,n in((-1,'Left'),(1,'Right')):
    q=look((-s,0,0),(0,0,-1)); m.caps('airlock'+n,f((s*1.36,1.12,1.62)),q,.30,.76,'Airlock'); m.caps('ladder'+n,f((s*1.16,.90,1.15)),q,.25,1.9,'Ladder')
for s in(1,-1): m.light('headlight',f((s*.71,2.2,1.36)),look((0,1,.07),(0,0,-1)),1.6,60,(1,.95,.82,1),62)
bed=lambda v:(v[0],v[2]-1.1,v[1]); tb=lambda v:(v[0],v[2],v[1])
m.node('bedRoot',(0,0,0),LK); m.node('LampR'); m.n+=m.mesh(M('LampR'),bed,2); m.end(); m.node('templates'); names={'bed':'bed','tail':'bed','axle':'bed','locker':'bed','tank':'bed','jackbox':'bed','jackleg':'bed'}
for g in('bed','tail','axle','locker','tank','jackbox','jackleg','beam','hinge','tip','cross','chock','tbase','tseg','tmouth','hatch','petal','ramA','ramB','ramC'): m.node('tpl_'+g); m.n+=m.mesh(M(g),bed if g in names else tb); m.end()
m.end(); m.end(); m.node('launchBase',(0,0,0),LK); m.node('yawTransform'); m.node('restPose',(0,.4,-11.7)); m.end(); m.node('pitchTransform',(0,.4,-11.7)); m.end(); m.end(); m.end(); m.mats('Carrier',2); m.save('MissileCarrier')
