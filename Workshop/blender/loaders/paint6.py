import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from paintkit import *
s=open(H+'/paint2.py').read(); exec(s[s.index("O=(118"):s.index("P=Paint(")])
P=Paint(f'{H}/bigfork_maps.npz',PAL); x,y,z=P.x,P.y,P.z; main=x<3; side=np.abs(P.n[...,0])>.6; yl=P.is_('yellow'); W=(226,224,210); K=(52,54,56)
cw=yl&main&(y<-2.4); P.fill(cw&(z<1.05)&(((x*2.6+z*2.6)%1)<.5),K); P.text('ELE  18 T',(0,-3.19,1.30),(1,0,0),(0,0,1),.16,K,cw)
pt=P.is_('paint')&main; P.seam(1,-1.62,pt&(z>1.25)&(z<2)); P.rect((1,2),(-2.40,1.34),(-1.72,1.60),pt&side); [P.text('18',(s*.665,-1.10,1.70),(0,s,0),(0,0,1),.0001,W,pt) for s in(1,-1)]
[P.text('T-18',(s*1.135,-1.0,.86),(0,s,0),(0,0,1),.15,W,P.is_('olive2')&side) for s in(1,-1)]
P.rivet([(q,1.30,1.30) for q in np.arange(-.5,.51,.2)],.014)
P.glow[P.is_('light')]=(1,.95,.8); P.glow[P.is_('red')]=(.9,.12,.08); P.glow[P.is_('beacon')]=(1,.5,.08)
P.done(H+'/BigFork',dirt=np.where(main,np.clip((1.25-z)/1.1,0,1)**1.5*.45,0))
