import sys,os; H=os.path.dirname(os.path.abspath(__file__)); T=H+'/../truck'; sys.path[:0]=[H,H+'/..']
import dims
src=open(T+'/export.py').read(); src=src[:src.index('# ---------------- truck body')].replace("H=os.path.dirname(os.path.abspath(__file__));",f"H=r'{T}';"); exec(src)
L=os.path.dirname(os.path.abspath(__file__))
def cabcaps(m,f,x,y,z):
    for s,n in((-1,'Left'),(1,'Right')): q=look((-s,0,0),(0,0,-1)); m.caps('airlock'+n,f((s*x,y,z)),q,.30,.76,'Airlock'); m.caps('ladder'+n,f((s*(x-.15),y,z-.35)),q,.25,1.4,'Ladder')
D=dims.bigfork; bpy.ops.wm.open_mainfile(filepath=L+'/bigfork.blend'); f=PART(D.O); m=begin('HeavyForklift')
for g,i in(('Cab',0),('LampF',1),('LampR',2)): m.node(g); m.n+=m.mesh(M(g),f,i); m.end()
for g in('mastInner','carriage'): m.node(g); m.n+=m.mesh(M(g),f); m.end()
W=D.WHEEL; m.node('steer',f(W),look((0,1,.53),(0,-.53,1))); m.n+=m.mesh(M('steer'),lambda v:(v[0],v[2],v[1])); m.end()
m.boxc('col_frame',(0,-.6,.90),(1.1,4.9,.44),f); m.boxc('col_weight',(0,-2.86,1.08),(2.2,.62,1.08),f); m.boxc('col_engine',(0,-1.70,1.50),(1.26,1.65,.62),f); m.boxc('col_cage',(0,-.14,2.2),(1.24,1.35,1.75),f); m.boxc('col_mast',(0,D.FACE-.42,1.66),(1.34,.24,2.9),f)
cabcaps(m,f,1.45,-.3,1.7)
for s in(1,-1): m.light('headlight',f((s*.44,.66,2.98)),look((0,1,-.25*-1),(0,0,-1)),1.6,55,(1,.95,.82,1),70)
m.mats('BigFork',2); m.save('HeavyForklift')
