import sys,os; H=os.path.dirname(os.path.abspath(__file__)); T=H+'/../truck'; sys.path[:0]=[H,H+'/..']
import dims
src=open(T+'/export.py').read(); src=src[:src.index('# ---------------- truck body')].replace("H=os.path.dirname(os.path.abspath(__file__));",f"H=r'{T}';"); exec(src)
L=os.path.dirname(os.path.abspath(__file__)); D=dims.fuel; bpy.ops.wm.open_mainfile(filepath=L+'/fuel.blend'); f=PART(D.O); m=begin('FuelTruck')
for g,i in(('Cab',0),('sign',0),('LampF',1),('LampR',2)): m.node(g); m.n+=m.mesh(M(g),f,i); m.end()
R=D.REEL; e=lambda v:(v[0],v[2],v[1])
m.node('fuelReel',f(R),look((0,1,0),(0,0,-1))); m.n+=m.mesh(M('reel'),e); m.end()
hull(m,'col_cab',['Cab'],f,lambda c:c.y>-.105 and 1.11<c.z<2.93 and abs(c.x)<.985 and c.y<2.08)
m.boxc('col_front',(0,2.05,.84),(1.9,.24,.40),f); m.boxc('col_frame',(0,-2.0,.89),(.76,7.8,.19),f); m.boxc('col_engine',(0,1.2,.92),(.9,1.45,.40),f); m.boxc('col_tank',(0,-2.8,2.02),(1.7,4.4,1.58),f); m.boxc('col_tankw',(0,-2.8,2.02),(2.2,4.3,.95),f); m.boxc('col_back',(0,-5.55,1.0),(2.2,1.0,.14),f); m.boxc('col_roof',(0,-5.55,2.52),(2.2,1.0,.08),f); [m.boxc('col_side',(s*.86,-1.5,.80),(.5,2.0,.46),f) for s in(1,-1)]
for s,n in((-1,'Left'),(1,'Right')): q=look((-s,0,0),(0,0,-1)); m.caps('airlock'+n,f((s*1.36,1.12,1.62)),q,.30,.76,'Airlock'); m.caps('ladder'+n,f((s*1.16,.90,1.15)),q,.25,1.9,'Ladder')
for s in(1,-1): m.light('headlight',f((s*.71,2.2,1.36)),look((0,1,.07),(0,0,-1)),1.6,60,(1,.95,.82,1),62)
m.mats('Fuel',2); m.save('FuelTruck')
