import sys,os; H=os.path.dirname(os.path.abspath(__file__)); T=H+'/../truck'; sys.path[:0]=[H,H+'/..']
import dims
src=open(T+'/export.py').read(); src=src[:src.index('# ---------------- truck body')].replace("H=os.path.dirname(os.path.abspath(__file__));",f"H=r'{T}';"); exec(src)
L=os.path.dirname(os.path.abspath(__file__))
bpy.ops.wm.open_mainfile(filepath=L+'/pallets.blend'); f=PART(dims.pallets.O)
for g in 'SMLB':
    _,(W,LL,TT)=getattr(dims.pallets,g); m=begin('Pallet'+g); m.node('body'); m.n+=m.mesh(M(g),f); m.end(); m.node('sign'); m.n+=m.mesh(M('sign'+g),f); m.end(); m.boxc('col',(0,0,.115),(W,LL,.23),f); m.mats('Pallets',0); m.save('Pallet'+g)
D=dims.flat; bpy.ops.wm.open_mainfile(filepath=L+'/flat.blend'); f=PART(D.O); m=begin('MunitionsTruck')
for g,i in(('Cab',0),('sign',0),('LampF',1),('LampR',2)): m.node(g); m.n+=m.mesh(M(g),f,i); m.end()
hull(m,'col_cab',['Cab'],f,lambda c:c.y>-.105 and 1.11<c.z<2.93 and abs(c.x)<.985 and c.y<2.08)
m.boxc('col_front',(0,2.05,.84),(1.9,.24,.40),f); m.boxc('col_frame',(0,-4.6,.89),(.76,13.0,.19),f); m.boxc('col_engine',(0,1.2,.92),(.9,1.45,.40),f); m.boxc('col_deck',(0,(D.Y0+D.YE)/2,1.165),(2.40,D.Y0-D.YE,.15),f); m.boxc('col_head',(0,D.Y0-.03,1.70),(2.24,.08,1.0),f); [m.boxc('col_side',(s*.86,-3.4,.80),(.5,4.8,.5),f) for s in(1,-1)]
for s,n in((-1,'Left'),(1,'Right')): q=look((-s,0,0),(0,0,-1)); m.caps('airlock'+n,f((s*1.36,1.12,1.62)),q,.30,.76,'Airlock'); m.caps('ladder'+n,f((s*1.16,.90,1.15)),q,.25,1.9,'Ladder')
for s in(1,-1): m.light('headlight',f((s*.71,2.2,1.36)),look((0,1,.07),(0,0,-1)),1.6,60,(1,.95,.82,1),62)
m.mats('Flat',2); m.save('MunitionsTruck')
