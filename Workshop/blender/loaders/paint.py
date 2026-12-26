import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from paintkit import *; import dims
K=sys.argv[1]; D=getattr(dims,K); O=(118,126,92)
PAL={'paint':(O,.16,.45),'olive2':((100,108,78),.16,.45),'glass':((34,44,50),.95,0),'black':((52,54,56),.14,.6),'dark':((64,67,66),.10,.5),'metal':((150,153,152),.4,.6),'chrome':((214,217,220),.45,.2),'light':((242,238,214),.8,0),'red':((188,44,34),.6,0),'orange':((218,120,34),.3,.5),'rubber':((46,46,46),.05,.25),'grease':((92,88,82),.6,.4),'wood':((150,116,76),.1,.3),'tread':((92,96,92),.2,.6),'yellow':((214,170,52),.25,.55),'white':((232,230,222),.25,.4),'beacon':((236,150,40),.8,0)}
P=Paint(f'{H}/{K}_maps.npz',PAL); x,y,z=P.x,P.y,P.z; pt=P.is_('paint')&(x<3); side=np.abs(P.n[...,0])>.6
if K=='crane':
    cab=pt&(z>1.1)&(y>-.15); n1=P.noise((1.5,1.15,1.7),21,1); n2=P.noise((1.3,1.0,1.5),57,1); cm=pt|(P.is_('olive2')&(x<3)&(z<2.95)&(y<-1.4)); P.fill(cm&(n1>.12),(78,90,64)); P.fill(cm&(n2>.17)&(n1<.10),(158,146,108))
    P.rect((1,2),(.68,1.20),(1.72,2.42),cab&side); P.seam(1,.62,cab&side); P.seam(2,1.76,cab); P.seam(2,2.46,cab); P.seam(0,.0,cab&(z>2.5)); P.seam(1,.98,cab&(z>2.85))
    for s in(-1,1): P.text('24',(s*1.008,1.20,1.485),(0,s*1.,0),(0,0,1),.17,(226,224,210),cab); P.rivet([(s*1.006,yy,zz) for zz in(1.31,1.66) for yy in np.arange(.80,1.62,.13)],.013,cab)
    e=P.is_('paint')&(np.abs(x)>.95)&(z>1.0)&(y<-1.2)&(x<3); ends=(y<-6.6)|(y>-1.9)
else:
    cab=pt&(y>.9)&(z>.5); P.seam(1,1.05,cab&side); P.seam(2,1.18,cab); P.seam(2,1.72,cab); P.rect((1,2),(1.10,.70),(2.12,1.68),cab&side)
    for s in(-1,1): P.text('17',(s*1.01,1.72,1.075),(0,s*1.,0),(0,0,1),.13,(226,224,210),cab); P.rivet([(s*1.01,yy,zz) for zz in(.995,) for yy in np.arange(1.15,2.1,.13)],.011,cab)
    e=P.is_('paint')&(np.abs(x)>.95)&(z>.66)&(z<.82)&(y<.86)&(x<3); ends=(y<-2.7)|(y>.3)
P.fill(e&ends&((y*2.5%1)<.5),(218,120,34)); P.fill(e&ends&((y*2.5%1)>=.5),(232,230,222))
yl=P.is_('yellow')&(x>11); P.fill(yl&(((y*3+z*2)%1)<.4),(52,54,56))
g=P.is_('glass'); d=(z-(1.7 if K=='crane' else 1.2))/.7+.35*y*side-.25*x*(~side); k=np.clip(d,0,1)*.30+.14*((d%.9)>.62); P.c[g]+=(np.array((.42,.52,.52))*k[...,None])[g]
t=P.is_('tread'); P.line=np.maximum(P.line,(t&(((x+y)*9%1<.12)^((x-y)*9%1<.12))).astype(np.float32)*.6)
P.glow[P.is_('light')]=(1,.95,.8); P.glow[P.is_('red')]=(.9,.12,.08); P.glow[P.is_('beacon')]=(1,.5,.08)
P.done(f"{H}/{'Crane' if K=='crane' else 'Lift'}",dirt=np.where(x>3,0,np.clip((1.15-z)/1.1,0,1)**1.5*.45)*(~g))
