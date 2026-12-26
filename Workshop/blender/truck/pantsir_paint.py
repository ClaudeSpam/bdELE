import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..'); from paintkit import *
O=(118,126,92)
PAL={'paint':(O,.16,.45),'olive2':((100,108,78),.16,.45),'glass':((34,44,50),.95,0),'black':((52,54,56),.14,.6),'dark':((64,67,66),.10,.5),'metal':((150,153,152),.4,.6),'chrome':((214,217,220),.45,.2),'light':((242,238,214),.8,0),'red':((188,44,34),.6,0),'orange':((218,120,34),.3,.5),'rubber':((46,46,46),.05,.25),'grease':((92,88,82),.6,.4),'wood':((150,116,76),.1,.3),'tread':((92,96,92),.2,.6)}
P=Paint(H+'/pantsir_maps.npz',PAL); x,y,z=P.x,P.y,P.z; pt=P.is_('paint')&(x<3); side=np.abs(P.n[...,0])>.6; cab=pt&(z>1.1)
# three-colour camouflage
n1=P.noise((1.5,1.15,1.7),21,1); n2=P.noise((1.3,1.0,1.5),57,1); P.fill(pt&(n1>.12),(78,90,64)); P.fill(pt&(n2>.17)&(n1<.10),(158,146,108))
P.rect((1,2),(.68,1.20),(1.72,2.42),cab&side); [P.seam(1,q,cab&side) for q in(.62,-.18,-1.04)]; P.seam(2,1.76,cab); P.seam(2,2.46,cab); P.seam(0,.0,cab&(z>2.5)); P.seam(1,.98,cab&(z>2.85))
for s in(-1,1):
    P.rivet([(s*.985,yy,1.215+.0) for yy in np.arange(.0,.66,.11)]+[(s*.945,yy,2.44) for yy in np.arange(-1.9,1.7,.13)]+[(s*.975,-1.89,zz) for zz in np.arange(1.3,2.4,.13)],.013,cab)
    P.rivet([(s*1.006,yy,zz) for zz in(1.31,1.66) for yy in np.arange(.80,1.62,.13)],.013,cab)
    P.text('31',(s*.99,-.62,1.52),(0,s*1.,0),(0,0,1),.26,(226,224,210),cab); 
P.rivet([(xx,yf,zz) for xx in np.arange(-.8,.81,.16) for yf,zz in((2.17,.79),(2.17,.93))],.013,pt); P.rivet([(xx,1.835,2.45) for xx in np.arange(-.72,.73,.12)],.013,cab)
rl=P.is_('dark')&(np.abs(x)<.42); P.rivet([(s*.381,yy,.89) for s in(-1,1) for yy in np.arange(-4.1,.9,.2)],.013,rl)
g=P.is_('glass'); d=(z-1.7)/.7+.35*y*side-.25*x*(~side); k=np.clip(d,0,1)*.30+.14*((d%.9)>.62); P.c[g]+=(np.array((.42,.52,.52))*k[...,None])[g]
t=P.is_('tread'); P.line=np.maximum(P.line,(t&(((x+y)*9%1<.12)^((x-y)*9%1<.12))).astype(np.float32)*.6)
P.glow[P.is_('light')]=(1,.95,.8); P.glow[P.is_('red')]=(.9,.12,.08)
w=x>3; mud=np.where(w,np.clip((np.hypot(y,z)-.30)/.2,0,1)*.30,np.clip((1.25-z)/1.1,0,1)**1.5*.55)*(~g); P.done(H+'/Pantsir',dirt=mud)
