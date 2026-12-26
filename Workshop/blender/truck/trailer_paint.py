import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..'); from paintkit import *
PAL={'deck':((150,122,88),.05,.1),'panel':((236,236,230),.25,.5),'black':((52,54,58),.16,.7),'dark':((66,68,72),.12,.5),'metal':((156,159,162),.42,.6),'red':((188,44,34),.6,0),'orange':((218,120,34),.3,.6)}
P=Paint(H+'/trailer_maps.npz',PAL); x,y,z=P.x,P.y,P.z; d=P.is_('deck'); P.line=np.maximum(P.line,(d&((np.abs(x)*5.2%1)<.05)).astype(np.float32)); pl=np.floor(x*5.2+30); P.c[d]*=(1+.16*(np.sin(pl*12.9)*43758%1-.5)+P.noise((30,1.5,1),4)*.5)[d][:,None]
P.rivet([(xx,yy,1.2) for xx in np.arange(-.86,.9,.19) for yy in(.45,-.6,-1.75,-3.2,-4.85)],.011,d); o=P.is_('orange')&(z>1); P.fill(o&((y*2.5%1)<.5),(232,230,222)); P.glow[P.is_('red')]=(.9,.12,.08)
P.done(H+'/Trailer',dirt=np.clip((1-z)/.95,0,1)**2*.4)
