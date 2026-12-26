import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..'); from paintkit import *
O=(118,126,92)
PAL={'paint':(O,.16,.45),'olive2':((100,108,78),.16,.45),'glass':((34,44,50),.95,0),'dark':((64,67,66),.10,.5),'metal':((150,153,152),.4,.6),'orange':((218,120,34),.3,.5),'dome':((206,204,190),.2,.2),'gun':((70,72,76),.4,.6),'inner':((26,27,29),.04,0),'white':((222,222,214),.25,.3)}
P=Paint(H+'/turret_maps.npz',PAL); x,y,z=P.x,P.y,P.z; ms=x>4; pt=P.is_('paint')&~ms
n1=P.noise((1.5,1.15,1.7),21,1); n2=P.noise((1.3,1.0,1.5),57,1); P.fill(pt&(n1>.12),(78,90,64)); P.fill(pt&(n2>.17)&(n1<.10),(158,146,108))
P.seam(2,1.20,pt&(np.abs(x)<.72)); P.seam(1,-.30,pt&(np.abs(x)<.72)&(z<1.6)); d=P.is_('dome'); P.seam(0,0,d&(z>2)); P.seam(0,.25,d&(z>2)); P.seam(0,-.25,d&(z>2)); P.seam(2,1.02,d&(z<2))
P.rivet([(s*.66,yy,1.14) for s in(-1,1) for yy in np.arange(-.6,.5,.12)]+[(s*.70,yy,.38) for s in(-1,1) for yy in np.arange(-.6,.5,.12)],.012,pt)
for s in(-1,1): P.text('31',(s*.66,.36,.95),(0,s*1.,0),(0,0,1),.20,(226,224,210),pt)
P.done(H+'/Turret',dirt=np.clip((.6-z)/.6,0,1)*.25*(np.abs(x)<4))
