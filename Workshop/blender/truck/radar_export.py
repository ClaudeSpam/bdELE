import sys,os; H=os.path.dirname(os.path.abspath(__file__)); src=open(H+'/export.py').read(); exec(src[:src.index('# ---------------- truck body')])
J=json.load(open(H+'/radar.json')); TT=(0,*J['TT']); HG=tuple(J['HG']); CB=J['CB']; RP=J['RP']; MA=tuple(J['MA']); out='TrailerRadar'
bpy.ops.wm.open_mainfile(filepath=H+'/radar.blend'); f=PART((0,-2.2,1.15)); m=begin(out); d3=lambda a,b:tuple(p-q for p,q in zip(a,b)); L=lambda v:(-v[0],v[1],v[2])
at=lambda o:(lambda v:(v[0]-o[0],v[2]-o[2],v[1]-o[1]))                 # y up, z towards the front, about o
m.I(2,1); m.S('TrailerLegs'); m.F(*[0]*6); m.I(0,1); m.S('legs'); m.S('m_LocalPosition.z'); m.I(0,8,8,13)
for i in range(13): u=i/12; m.F(1.2*u,-.42*u*u*(3-2*u),-.42*6*u*(1-u)/1.2,-.42*6*u*(1-u)/1.2); m.I(0)
m.S('TrailerLegs'); m.B(0)
for g,i in(('Trailer',0),('LampR',1)): m.node(g); m.n+=m.mesh(M(g),f,i); m.end()
m.node('legs'); m.n+=m.mesh(M('legs'),f); [m.boxc('col_leg',(s*.62,y,.23),(.28,.26,.38),f) for s in(1,-1) for y in(-1.45,-4.92)]; m.end()
m.boxc('col_deck',(0,-2.2,1.165),(1.98,5.6,.07),f); m.boxc('col_frame',(0,-3.05,1.0),(.9,3.7,.2),f); [m.boxc('col_locker',(s*.8,-2.32,.88),(.36,1.12,.44),f) for s in(1,-1)]; m.boxc('col_cabin',(0,-.47,1.90),(1.86,1.94,1.38),f)
m.node('hitchNode',f((0,0,1.06)),look((0,0,1),(0,1,0))); m.end()
U=look((0,1,0),(0,0,-1))
m.node('radarBase',f(MA),U); m.node('mastSlide'); e=at(MA); m.node('mast'); m.n+=m.mesh(M('mast'),e); m.end(); m.node('scanTransform'); m.n+=m.mesh(M('scan'),e); m.end(); m.end(); m.end()
m.node('radarEye',f((0,-.45,3.6))); m.end()          # what the radars look from: above the cabin, up along the nose as BDArmory expects
m.node('arrayBase',f(TT),U); m.node('arrayYaw'); e=at(TT); m.n+=m.mesh(M('yaw'),e)
for s,n in((-1,'L'),(1,'R')): m.node('ram'+n,e((s*.20,*CB)),look(d3(e((0,*RP)),e((0,*CB))),(1,0,0))); m.n+=m.mesh(M('ram'),L); m.end()
m.node('arrayTilt',e(HG)); h=at(HG); m.n+=m.mesh(M('array'),h)
for s,n in((-1,'L'),(1,'R')): m.node('rod'+n,h((s*.20,*RP)),look(d3(h((0,*CB)),h((0,*RP))),(1,0,0))); m.n+=m.mesh(M('rod'),L); m.end()
m.boxc('col_array',(0,-3.29,1.80),(1.86,2.66,.26),h); m.end(); m.end(); m.end(); m.mats('Radar',1); m.save(out)
