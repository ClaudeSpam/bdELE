import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']
from paintkit import *
CO,CO2,OL,LET=(150,146,136),(128,124,116),(82,88,64),(226,222,206)
PAL=dict(conc=(CO,.05,.25),conc2=(CO2,.05,.25),slab=((122,120,114),.05,.15),camo=(OL,.08,.35),earth=((74,96,42),.02,0),inner=((178,176,166),.06,.1),rib=((150,148,140),.08,.2),steel=((96,100,104),.35,.4),metal=((150,153,156),.45,.4),dark=((34,35,37),.1,.1),lamp=((255,246,220),.4,0),door=((70,84,62),.18,.5),yellow=((216,164,34),.15,.45),red=((166,38,30),.2,.4),white=((214,212,204),.2,.35),glass=((206,146,46),1.,0),sand=((150,130,90),.02,.1),sign=((40,46,38),.1,.2),signX=((226,126,24),.15,.3),flag=((52,120,58),.05,0),grid=((64,68,62),.25,.3),crateG=((62,76,46),.08,.5),crateY=((186,146,44),.1,.5),tool=((158,36,30),.2,.5),fuelband=((214,212,204),.2,.3))
P=Paint(H+'/warbase_maps.npz',PAL); x,y,z=P.x.copy(),P.y.copy(),P.z.copy()
cx=np.array([0,45,75,105,135,155,165]); which=np.argmin(np.abs(x[...,None]-cx)-np.array([17,16,6,12,11,7,3]),axis=2); X=x-cx[which]; w=.02
L=lambda d,m,k=1.:setattr(P,'line',np.maximum(P.line,np.clip(1.3-np.abs(d)/(w*k),0,1)*m*P.valid)); n=np.abs(P.n)
G_=lambda *k:P.is_(*k); per=lambda v,p:((v/p+.5)%1-.5)*p
C=G_('conc','conc2'); L(per(z-.1,1.25),C&(n[...,2]<.7),.7); L(per(X,2.4),C&(n[...,1]>.6),.7); L(per(y,2.4),C&(n[...,0]>.6),.7); L(per(X,3.),G_('slab')&(n[...,2]>.7)); L(per(y,3.),G_('slab')&(n[...,2]>.7))
IN=G_('inner'); L(per(y,1.39),IN&(which==0)&(n[...,1]<.7),.6); L(per(z,1.2),IN,.5)
cam=G_('camo'); a=P.noise((.22,.2,.25),3,2)*2; P.fill(cam&(a>.08),(116,100,70)); P.fill(cam&(P.noise((.25,.22,.2),9,2)*2>.2),(52,60,46)); L(per(y,.42),cam&(which==0)&(y<-.5)&(n[...,1]<.7),.45)
g=P.noise((.8,.8,.8),4,3); e=G_('earth'); P.c[e]*=(1+g[e]*.7)[...,None]
s=G_('slab')&(n[...,2]>.7); P.c[s]*=(1+P.noise((.5,.5,.5),6,3)[s]*.35)[...,None]
hz=G_('conc')&(which==0)&(np.abs(y-.2)<1.3)&(z<2.0)&(np.abs(X)>8.2)&(np.abs(X)<10.8); P.fill(hz,(214,166,40)); P.fill(hz&((((z+np.abs(X)*.8)/.8)%1)<.5),(30,30,32))
T=lambda t,at,h,col,**k:P.text(t,at,(-1,0,0),(0,0,1),h,col,P.n[...,1]>.5,**k)
T('1st KERBIN AIR WING',(0,.9,8.65),.62,LET); T('COMMAND POST',(45,9.66,1.95),.28,LET); T('KERBIN AIR COMMAND',(45,9.66,1.52),.14,LET); T('EXPLOSIVES',(135,1.03,5.05),.26,(30,30,30)); T('KEEP 300 m',(135,1.03,4.68),.20,(30,30,30))
f=G_('flag'); P.fill(f&(z>9.05)&(z<9.65),(232,228,214)); r=np.hypot(X-11.2,z-9.35); P.fill(f&(r<.52),(232,228,214)); P.fill(f&(r<.44),(120,180,66)); [P.fill(f&(np.hypot(X-11.2-q,z-9.44)<.14),(250,250,246)) for q in(-.17,.17)]; [P.fill(f&(np.hypot(X-11.2-q,z-9.44)<.055),(20,20,22)) for q in(-.17,.17)]
P.glow[G_('lamp')]=(1,.95,.82); P.glow[G_('glass')&(which==1)]=(.55,.36,.10); P.glow[IN]=np.array((.17,.17,.155)); P.glow[G_('rib')]=(.13,.13,.12); m=G_('slab')&(which==0)&(y<0)&(n[...,2]>.7); P.glow[m]=(.10,.10,.09); r_=G_('red')&(which==1); P.glow[r_]=(1,.1,.06)
runs=np.clip(P.noise((2.2,2.2,.25),12,3)*2.2-.25,0,1); low=np.clip(1-z/1.4,0,1)*(n[...,2]<.7); dirt=np.where(C|cam|G_('door'),runs*.38+low*.30,0)+np.where(G_('white','metal','steel'),runs*.22,0)+np.where(s,.12,0)
P.done(H+'/WarBase',ao=.65,brush=.05,dirt=dirt); print('PAINT ok')
